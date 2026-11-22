using Microsoft.EntityFrameworkCore;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Common.Errors;
using TriAssess.Domain.Evidence;
using TriAssess.Domain.Framework;

namespace TriAssess.Application.Reporting.Common;

/// <summary>
/// FR-RPT-05 · Dựng bộ dữ liệu nghiên cứu đã ẩn danh, và đếm những dòng bị loại.
/// </summary>
/// <remarks>
/// <para>
/// <b>Đây là chỗ DUY NHẤT ép điều kiện đồng ý nghiên cứu khi xuất dữ liệu</b> (quy tắc <i>(app)</i>
/// số 43 ở Report 4 §2.4). Đừng thêm một đường xuất thứ hai: điều kiện là <i>"chỉ dữ liệu của những
/// người ĐÃ ĐỀU đồng ý"</i>, và "đều" là phép AND trên một tập người thay đổi theo từng dòng — viết
/// lại ở chỗ khác gần như chắc chắn sẽ thành phép OR hoặc bỏ sót một nhóm người liên quan.
/// </para>
/// <para>
/// <b>"Mọi người liên quan" của một dòng</b> được định nghĩa ở đây là: mọi THÀNH VIÊN NHÓM của nhóm
/// đó, cộng mọi NGƯỜI ĐÃ GHI một quan sát cho chính nhận định đó. Hai nhóm người này là những người
/// mà dòng dữ liệu nói về hoặc nói hộ — giá trị từng trụ là đánh giá của người ghi, nên một giảng
/// viên chưa đồng ý cũng đủ để loại dòng. Nhận định mức cá nhân còn cần chính sinh viên đó đồng ý,
/// nhưng điều đó đã nằm trong "mọi thành viên nhóm".
/// </para>
/// <para>
/// <b>Bản xác nhận có hiệu lực là bản <c>AcknowledgedAt</c> MỚI NHẤT</b> của mỗi người (Database
/// Design §12.4): người dùng đổi ý được, và lần đổi gần nhất là ý của họ.
/// </para>
/// </remarks>
public sealed class ResearchDatasetBuilder(IApplicationDbContext db)
{
    /// <summary>Kiểm phạm vi lọc có tồn tại, để lỗi ra 404 thay vì thành một job <c>Failed</c>.</summary>
    public async Task EnsureScopeExistsAsync(
        ResearchDatasetParameters parameters, CancellationToken cancellationToken)
    {
        if (parameters.TermId is { } termId
            && !await db.Terms.AnyAsync(t => t.Id == termId, cancellationToken))
        {
            throw new NotFoundException("kỳ", termId);
        }

        if (parameters.RoundId is { } roundId
            && !await db.AssessmentRounds.AnyAsync(r => r.Id == roundId, cancellationToken))
        {
            throw new NotFoundException("mốc đánh giá", roundId);
        }
    }

    /// <summary>Dựng bộ dữ liệu và báo cáo loại trừ.</summary>
    /// <param name="seed">
    /// Hạt giống của bút danh. Người gọi truyền một giá trị khác nhau mỗi lần xuất (ví dụ
    /// <c>GeneratedReports.Id</c>) để hai lần xuất không ghép lại được với nhau.
    /// </param>
    public async Task<ResearchDatasetDto> BuildAsync(
        ResearchDatasetParameters parameters,
        DateTime generatedAt,
        int seed,
        CancellationToken cancellationToken)
    {
        var candidates = await db.ClaimResults
            .AsNoTracking()
            .Where(c => parameters.RoundId == null || c.RoundId == parameters.RoundId)
            .Where(c => parameters.TermId == null || c.Round.TermId == parameters.TermId)
            .Select(c => new CandidateRow
            {
                TeamId = c.TeamId,
                RoundId = c.RoundId,
                StudentId = c.StudentId,
                ClaimDefinitionId = c.ClaimDefinitionId,
                MilestoneType = c.Round.MilestoneType,
                ClaimCode = c.ClaimDefinition.Code,
                ClaimCategory = c.ClaimDefinition.Category,
                SortOrder = c.ClaimDefinition.SortOrder,
                SourceCount = c.SourceCount,
                AgreementStatus = c.Status,
                Spread = c.Spread,
                FinalValue = c.FinalValue,
                FinalValueSource = c.FinalValueSource,
                Verdict = c.Verdict,
                InsufficientEvidence = c.InsufficientEvidence,
                AlgorithmVersion = c.AlgorithmVersion,
                // Khung của CHÍNH NHẬN ĐỊNH, không của mốc: `AssessmentRounds.FrameworkId` là
                // nullable — một mốc có thể kế thừa khung qua `SourceRoundId` (CHECK
                // `CK_AssessmentRounds_FrameworkOrSourceRound`) — nên đọc qua mốc sẽ cho
                // `frameworkVersion` rỗng đúng ở những mốc kế thừa. Nhận định thì luôn thuộc đúng
                // một khung, và đó cũng là khung đã dùng để tính dòng này.
                FrameworkCode = c.ClaimDefinition.Framework.Code,
                FrameworkVersion = c.ClaimDefinition.Framework.Version,
            })
            .ToListAsync(cancellationToken);

        if (candidates.Count == 0)
        {
            return Empty(parameters, generatedAt, await ScopeLabelsAsync(parameters, cancellationToken));
        }

        var teamIds = candidates.Select(c => c.TeamId).Distinct().ToList();
        var roundIds = candidates.Select(c => c.RoundId).Distinct().ToList();

        var consent = await ReadConsentAsync(teamIds, roundIds, cancellationToken);
        var observations = await ReadObservationsAsync(teamIds, roundIds, cancellationToken);
        var sealedCommits = await ReadSealedCommitsAsync(teamIds, roundIds, cancellationToken);
        var aiResults = await ReadAiResultsAsync(teamIds, roundIds, cancellationToken);

        var kept = new List<CandidateRow>();
        var excludedTeams = new HashSet<int>();
        var peopleWithoutConsent = new HashSet<int>();

        foreach (var row in candidates)
        {
            var involved = new HashSet<int>(consent.MembersByTeam.GetValueOrDefault(row.TeamId, []));

            // Người đã ghi quan sát cho chính nhận định này cũng là người liên quan.
            foreach (var observation in observations.For(row))
            {
                if (observation.RecordedByUserId is { } recordedBy) involved.Add(recordedBy);
            }

            var missing = involved.Where(id => !consent.Consented.Contains(id)).ToList();

            if (missing.Count > 0)
            {
                foreach (var id in missing) peopleWithoutConsent.Add(id);
                excludedTeams.Add(row.TeamId);
                continue;
            }

            kept.Add(row);
        }

        // Nhóm chỉ tính "bị bỏ hoàn toàn" khi KHÔNG còn dòng nào được giữ — một nhóm có vài dòng bị
        // bỏ vì một giảng viên chưa đồng ý vẫn còn mặt trong bộ dữ liệu.
        var keptTeams = kept.Select(k => k.TeamId).ToHashSet();
        excludedTeams.RemoveWhere(keptTeams.Contains);

        var teamMap = new ResearchPseudonymMap("T", seed);
        teamMap.Seed(kept.Select(k => k.TeamId));

        var studentMap = new ResearchPseudonymMap("S", seed + 1);
        studentMap.Seed(kept.Where(k => k.StudentId is not null).Select(k => k.StudentId!.Value));

        var labels = await ScopeLabelsAsync(parameters, cancellationToken);

        var rows = kept
            .OrderBy(k => teamMap.Of(k.TeamId))
            .ThenBy(k => k.SortOrder)
            .Select(k =>
            {
                var pillars = observations.PillarValues(k);
                var ai = aiResults.For(k);

                return new ResearchDatasetRow
                {
                    TeamPseudonym = teamMap.Of(k.TeamId),
                    StudentPseudonym = k.StudentId is { } sid ? studentMap.Of(sid) : null,
                    MilestoneType = k.MilestoneType,
                    ClaimCode = k.ClaimCode,
                    ClaimCategory = k.ClaimCategory,
                    InternalValue = pillars.Internal,
                    IndustryValue = pillars.Industry,
                    ExternalValue = pillars.External,
                    ExternalInitialValue = pillars.ExternalInitial,
                    ExternalChangedAfterReveal =
                        pillars.ExternalInitial is not null
                        && pillars.ExternalInitial != pillars.External,
                    SourceCount = k.SourceCount,
                    AgreementStatus = k.AgreementStatus,
                    Spread = k.Spread,
                    FinalValue = k.FinalValue,
                    FinalValueSource = k.FinalValueSource,
                    Verdict = k.Verdict,
                    InsufficientEvidence = k.InsufficientEvidence,
                    AiConfirmed = ai is null || k.FinalValue is null || ai.Value is null
                        ? null
                        : ai.Value == k.FinalValue,
                    AiConfidence = ai?.Confidence,
                    FrameworkCode = k.FrameworkCode,
                    FrameworkVersion = k.FrameworkVersion,
                    SealedCommitSha = sealedCommits.GetValueOrDefault((k.TeamId, k.RoundId)),
                    AiPromptVersion = ai?.PromptVersion,
                    AiModel = ai?.Model,
                    AlgorithmVersion = k.AlgorithmVersion,
                };
            })
            .ToList();

        return new ResearchDatasetDto
        {
            GeneratedAt = generatedAt,
            TermCode = labels.TermCode,
            RoundName = labels.RoundName,
            Rows = rows,
            Excluded = new ResearchDatasetExclusionReport
            {
                CandidateRows = candidates.Count,
                ExportedRows = rows.Count,
                ExcludedMissingConsent = candidates.Count - rows.Count,
                PeopleWithoutConsent = peopleWithoutConsent.Count,
                TeamsFullyExcluded = excludedTeams.Count,
            },
        };
    }

    /// <summary>Thành viên từng nhóm, và tập người đã đồng ý ở bản xác nhận mới nhất của họ.</summary>
    private async Task<ConsentData> ReadConsentAsync(
        List<int> teamIds, List<int> roundIds, CancellationToken cancellationToken)
    {
        var members = await db.TeamMembers
            .AsNoTracking()
            .Where(m => teamIds.Contains(m.TeamId))
            .Select(m => new { m.TeamId, m.StudentId })
            .ToListAsync(cancellationToken);

        var membersByTeam = members
            .GroupBy(m => m.TeamId)
            .ToDictionary(g => g.Key, g => g.Select(m => m.StudentId).ToList());

        // Bản xác nhận MỚI NHẤT của mỗi người là bản có hiệu lực (DB doc §12.4). Nạp cả bảng rồi
        // nhóm trong bộ nhớ: số dòng là số người dùng của hệ thống, và một `GroupBy` có `OrderBy`
        // lồng bên trong không dịch được sang SQL trên cả hai provider.
        var acknowledgements = await db.PrivacyNoticeAcknowledgements
            .AsNoTracking()
            .Select(a => new { a.UserId, a.AcknowledgedAt, a.ResearchConsent })
            .ToListAsync(cancellationToken);

        var consented = acknowledgements
            .GroupBy(a => a.UserId)
            .Select(g => g.OrderByDescending(a => a.AcknowledgedAt).First())
            .Where(a => a.ResearchConsent)
            .Select(a => a.UserId)
            .ToHashSet();

        return new ConsentData(membersByTeam, consented);
    }

    private async Task<ObservationIndex> ReadObservationsAsync(
        List<int> teamIds, List<int> roundIds, CancellationToken cancellationToken)
    {
        var rows = await db.ClaimObservations
            .AsNoTracking()
            .Where(o => teamIds.Contains(o.TeamId) && roundIds.Contains(o.RoundId))
            .Select(o => new ObservationRow(
                o.TeamId,
                o.RoundId,
                o.ClaimDefinitionId,
                o.StudentId,
                o.Source,
                o.Value,
                o.InitialValue,
                o.RecordedByUserId,
                o.RecordedAt))
            .ToListAsync(cancellationToken);

        return new ObservationIndex(rows);
    }

    /// <summary>Commit đã niêm phong của từng (nhóm, mốc) — bắt buộc trên mỗi dòng theo đặc tả.</summary>
    private async Task<Dictionary<(int, int), string?>> ReadSealedCommitsAsync(
        List<int> teamIds, List<int> roundIds, CancellationToken cancellationToken)
    {
        var rows = await db.Submissions
            .AsNoTracking()
            .Where(s => teamIds.Contains(s.TeamId)
                && roundIds.Contains(s.RoundId)
                && s.Status == SubmissionStatuses.Sealed)
            .Select(s => new { s.TeamId, s.RoundId, s.CommitSha })
            .ToListAsync(cancellationToken);

        return rows.ToDictionary(r => (r.TeamId, r.RoundId), r => r.CommitSha);
    }

    /// <summary>Kết quả AI của lần chạy THÀNH CÔNG mới nhất cho mỗi (nhóm, mốc, nhận định).</summary>
    private async Task<AiIndex> ReadAiResultsAsync(
        List<int> teamIds, List<int> roundIds, CancellationToken cancellationToken)
    {
        var rows = await db.AiClaimResults
            .AsNoTracking()
            .Where(r => teamIds.Contains(r.Run.Submission.TeamId)
                && roundIds.Contains(r.Run.Submission.RoundId))
            .Select(r => new AiRow(
                r.Run.Submission.TeamId,
                r.Run.Submission.RoundId,
                r.ClaimDefinitionId,
                r.Value,
                r.Confidence,
                r.Run.PromptVersion,
                r.Run.Model,
                r.Run.StartedAt))
            .ToListAsync(cancellationToken);

        return new AiIndex(rows);
    }

    private async Task<(string? TermCode, string? RoundName)> ScopeLabelsAsync(
        ResearchDatasetParameters parameters, CancellationToken cancellationToken)
    {
        string? termCode = null;
        string? roundName = null;

        if (parameters.TermId is { } termId)
        {
            termCode = await db.Terms
                .AsNoTracking()
                .Where(t => t.Id == termId)
                .Select(t => t.Code)
                .FirstOrDefaultAsync(cancellationToken);
        }

        if (parameters.RoundId is { } roundId)
        {
            roundName = await db.AssessmentRounds
                .AsNoTracking()
                .Where(r => r.Id == roundId)
                .Select(r => r.Name)
                .FirstOrDefaultAsync(cancellationToken);
        }

        return (termCode, roundName);
    }

    private static ResearchDatasetDto Empty(
        ResearchDatasetParameters parameters,
        DateTime generatedAt,
        (string? TermCode, string? RoundName) labels) => new()
    {
        GeneratedAt = generatedAt,
        TermCode = labels.TermCode,
        RoundName = labels.RoundName,
        Rows = [],
        Excluded = new ResearchDatasetExclusionReport
        {
            CandidateRows = 0,
            ExportedRows = 0,
            ExcludedMissingConsent = 0,
            PeopleWithoutConsent = 0,
            TeamsFullyExcluded = 0,
        },
    };

    /// <summary>Một nhận định trong phạm vi lọc, trước khi áp điều kiện đồng ý.</summary>
    private sealed class CandidateRow
    {
        public required int TeamId { get; init; }
        public required int RoundId { get; init; }
        public required int? StudentId { get; init; }
        public required int ClaimDefinitionId { get; init; }
        public required string MilestoneType { get; init; }
        public required string ClaimCode { get; init; }
        public required string ClaimCategory { get; init; }
        public required int SortOrder { get; init; }
        public required int SourceCount { get; init; }
        public required string AgreementStatus { get; init; }
        public required decimal? Spread { get; init; }
        public required decimal? FinalValue { get; init; }
        public required string? FinalValueSource { get; init; }
        public required string? Verdict { get; init; }
        public required bool InsufficientEvidence { get; init; }
        public required string AlgorithmVersion { get; init; }
        public required string FrameworkCode { get; init; }
        public required int FrameworkVersion { get; init; }
    }

    private sealed record ConsentData(
        Dictionary<int, List<int>> MembersByTeam, HashSet<int> Consented);

    private sealed record ObservationRow(
        int TeamId,
        int RoundId,
        int ClaimDefinitionId,
        int? StudentId,
        string Source,
        decimal? Value,
        decimal? InitialValue,
        int? RecordedByUserId,
        DateTime RecordedAt);

    /// <summary>Quan sát, tra được theo (nhóm, mốc, nhận định, sinh viên).</summary>
    private sealed class ObservationIndex(List<ObservationRow> rows)
    {
        public IEnumerable<ObservationRow> For(CandidateRow row) =>
            rows.Where(o => o.TeamId == row.TeamId
                && o.RoundId == row.RoundId
                && o.ClaimDefinitionId == row.ClaimDefinitionId
                && o.StudentId == row.StudentId);

        /// <summary>
        /// Giá trị từng trụ, lấy quan sát MỚI NHẤT của mỗi trụ; <c>ExternalInitial</c> lấy
        /// <c>InitialValue</c> của chính quan sát External đó.
        /// </summary>
        public PillarValues PillarValues(CandidateRow row)
        {
            var mine = For(row).ToList();

            ObservationRow? Latest(string pillar) =>
                mine.Where(o => o.Source == pillar)
                    .OrderByDescending(o => o.RecordedAt)
                    .FirstOrDefault();

            var external = Latest(ClaimSourcePillars.External);

            return new PillarValues(
                Latest(ClaimSourcePillars.Internal)?.Value,
                Latest(ClaimSourcePillars.Industry)?.Value,
                external?.Value,
                external?.InitialValue);
        }
    }

    private sealed record PillarValues(
        decimal? Internal, decimal? Industry, decimal? External, decimal? ExternalInitial);

    private sealed record AiRow(
        int TeamId,
        int RoundId,
        int ClaimDefinitionId,
        decimal? Value,
        decimal? Confidence,
        string PromptVersion,
        string Model,
        DateTime StartedAt);

    /// <summary>Kết quả AI, tra theo (nhóm, mốc, nhận định); lần chạy mới nhất thắng.</summary>
    private sealed class AiIndex(List<AiRow> rows)
    {
        public AiRow? For(CandidateRow row) =>
            rows.Where(r => r.TeamId == row.TeamId
                    && r.RoundId == row.RoundId
                    && r.ClaimDefinitionId == row.ClaimDefinitionId)
                .OrderByDescending(r => r.StartedAt)
                .FirstOrDefault();
    }
}
