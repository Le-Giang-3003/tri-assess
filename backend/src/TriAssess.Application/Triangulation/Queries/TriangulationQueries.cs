using MediatR;
using Microsoft.EntityFrameworkCore;
using TriAssess.Application.AiAssessment.Common;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Common.Errors;
using TriAssess.Application.Triangulation.Commands;
using TriAssess.Application.Triangulation.Common;
using TriAssess.Domain.Academic;
using TriAssess.Domain.Framework;
using TriAssess.Domain.Observations;
using TriAssess.Domain.Triangulation;

namespace TriAssess.Application.Triangulation.Queries;

/// <summary>
/// FR-TRI-03 · Ma trận truy vết của một lượt review: nhận định × nguồn — <c>docs/api/tri.md</c>.
/// </summary>
/// <remarks>
/// <para>
/// <b>Cột Industry bị CHE với thành viên hội đồng cho tới khi lượt khoá đánh giá</b> (BR-31). Ô bị
/// che vẫn được trả ra với <c>masked = true</c> và mọi field giá trị rỗng — bỏ hẳn nó sẽ làm hội
/// đồng tưởng nhận định chỉ có hai nguồn. Cột Internal bị che theo cùng cách với PM không hướng dẫn
/// nhóm và không ngồi hội đồng của lượt (SCR-35).
/// </para>
/// <para>
/// <b>Mỗi ô mang sẵn tham chiếu minh chứng</b> (<c>evidenceRefs</c>): NFR-14 cho người dùng tối đa
/// ba lần bấm để mở minh chứng của một ô, và một endpoint riêng cho mỗi ô sẽ làm một ma trận
/// 25 × 3 thành 75 request.
/// </para>
/// </remarks>
/// <param name="ReviewSessionId">Lượt review.</param>
public sealed record GetTriangulationMatrixQuery(int ReviewSessionId)
    : IRequest<TriangulationMatrixDto>;

/// <summary>FR-TRI-03 · Dựng ma trận từ nhận định của khung, quan sát và kết quả đã gộp.</summary>
/// <remarks>
/// <para>Quy tắc: BR-31 · BR-23 · NFR-03 (một nhóm trong 2 giây) · NFR-05 (lớp 2 và lớp 3) ·
/// NFR-14. Sinh viên không đọc được (SCR-42).
/// Lỗi: NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT.</para>
/// <para>
/// <b>KHÔNG tính lại trước khi đọc.</b> Kết quả được tính bởi FR-TRI-02 khi dữ liệu gốc đổi; tính
/// lại ở đường đọc sẽ biến một query thành một command (CLAUDE.md §2.1) và làm NFR-03 không đạt
/// được — một lần tính lại đọc hàng chục bảng.
/// </para>
/// </remarks>
public sealed class GetTriangulationMatrixQueryHandler(
    IApplicationDbContext db,
    TriangulationAccess access)
    : IRequestHandler<GetTriangulationMatrixQuery, TriangulationMatrixDto>
{
    public async Task<TriangulationMatrixDto> Handle(
        GetTriangulationMatrixQuery request,
        CancellationToken cancellationToken)
    {
        var session = await access.RequireSessionAsync(request.ReviewSessionId, cancellationToken);
        var caller = await access.ResolveMatrixReaderAsync(
            session.TeamId, session.RoundId, cancellationToken);

        var header = await db.AssessmentRounds
            .AsNoTracking()
            .Where(r => r.Id == session.RoundId)
            .Select(r => new { r.Name, r.OutcomeMode, r.FrameworkId })
            .FirstAsync(cancellationToken);

        var teamCode = await db.Teams
            .AsNoTracking()
            .Where(t => t.Id == session.TeamId)
            .Select(t => t.ProjectCode)
            .FirstAsync(cancellationToken);

        var claims = await ReadClaimsAsync(header.FrameworkId, cancellationToken);
        var students = await ReadStudentsAsync(session.TeamId, cancellationToken);

        var observations = await db.ClaimObservations
            .AsNoTracking()
            .Where(o => o.TeamId == session.TeamId && o.RoundId == session.RoundId)
            .ToListAsync(cancellationToken);

        var results = await db.ClaimResults
            .AsNoTracking()
            .Where(r => r.TeamId == session.TeamId && r.RoundId == session.RoundId)
            .ToListAsync(cancellationToken);

        var observationsByKey = observations
            .ToDictionary(o => (o.ClaimDefinitionId, o.StudentId, o.Source));

        var resultsByKey = results.ToDictionary(r => (r.ClaimDefinitionId, r.StudentId));

        var provenance = await ReadProvenanceAsync(observations, cancellationToken);

        var rows = new List<TriangulationRowDto>();

        foreach (var claim in claims)
        {
            var scopes = claim.Scope == ClaimScopes.Individual
                ? students.Select(s => (int?)s.StudentId).ToList()
                : [null];

            foreach (var studentId in scopes)
            {
                resultsByKey.TryGetValue((claim.ClaimDefinitionId, studentId), out var result);

                var cells = claim.Sources
                    .Select(source =>
                    {
                        observationsByKey.TryGetValue(
                            (claim.ClaimDefinitionId, studentId, source), out var observation);

                        // BR-31 che Industry với hội đồng chưa khoá đánh giá; SCR-35 che Internal
                        // với PM không phụ trách nhóm — xem TriangulationReader.
                        var masked = (source == ClaimSourcePillars.Industry && caller.IndustryMasked)
                            || (source == ClaimSourcePillars.Internal && caller.InternalMasked);

                        return TriangulationMapper.ToCellDto(
                            source,
                            observation,
                            claim.ValueType,
                            masked,
                            observation is null
                                ? null
                                : provenance.For(observation, claim.CheckKeys.GetValueOrDefault(source)));
                    })
                    .ToList();

                rows.Add(new TriangulationRowDto
                {
                    ClaimDefinitionId = claim.ClaimDefinitionId,
                    ClaimCode = claim.Code,
                    Title = claim.Title,
                    Category = claim.Category,
                    ValueType = claim.ValueType,
                    Scope = claim.Scope,
                    ConsequenceScope = claim.ConsequenceScope,
                    Comparator = claim.Comparator,
                    Threshold = claim.Threshold,
                    Tolerance = claim.Tolerance,
                    IsCritical = claim.IsCritical,
                    RequiredSources = claim.RequiredSources,
                    StudentId = studentId,
                    StudentName = studentId is { } id
                        ? students.First(s => s.StudentId == id).FullName
                        : null,
                    Result = result is null
                        ? null
                        : TriangulationMapper.ToDto(
                            result, claim.Code, claim.ValueType, caller.InternalMasked),
                    Cells = cells,
                });
            }
        }

        return new TriangulationMatrixDto
        {
            ReviewSessionId = session.Id,
            TeamId = session.TeamId,
            TeamCode = teamCode,
            RoundId = session.RoundId,
            RoundName = header.Name,
            OutcomeMode = header.OutcomeMode,
            JudgmentLockedAt = session.JudgmentLockedAt,
            IndustryMasked = caller.IndustryMasked,
            InternalMasked = caller.InternalMasked,
            AlgorithmVersion = TriangulationAlgorithm.Version,
            ConflictCount = results.Count(r => r.Status == ClaimResultStatuses.Conflict),
            PendingCount = results.Count(r => r.Status == ClaimResultStatuses.Pending),
            Rows = rows,
        };
    }

    /// <summary>NFR-14 · Đọc một lần tên người ghi, lý do AI và commit của mọi ô.</summary>
    private async Task<MatrixProvenance> ReadProvenanceAsync(
        IReadOnlyList<ClaimObservation> observations,
        CancellationToken cancellationToken)
    {
        var userIds = observations.Select(o => o.RecordedByUserId).OfType<int>().Distinct().ToList();
        var runIds = observations.Select(o => o.AiRunId).OfType<int>().Distinct().ToList();
        var snapshotIds = observations.Select(o => o.SnapshotId).OfType<int>().Distinct().ToList();

        return new MatrixProvenance(
            await db.Users
                .AsNoTracking()
                .Where(u => userIds.Contains(u.Id))
                .ToDictionaryAsync(u => u.Id, u => u.FullName, cancellationToken),
            await db.AiClaimResults
                .AsNoTracking()
                .Where(r => runIds.Contains(r.RunId))
                .ToDictionaryAsync(r => (r.RunId, r.ClaimDefinitionId), cancellationToken),
            await db.AnalyticsSnapshots
                .AsNoTracking()
                .Where(s => snapshotIds.Contains(s.Id))
                .ToDictionaryAsync(s => s.Id, s => s.CommitSha, cancellationToken));
    }

    /// <summary>Nhận định của khung kèm các trụ mà khung khai cho từng nhận định.</summary>
    /// <remarks>
    /// Danh sách TRỤ đến từ <c>ClaimSources</c>, không từ ba trụ cố định: một nhận định chỉ có
    /// Internal và External thì ma trận của nó có hai ô, không phải ba ô với một ô vĩnh viễn trống.
    /// </remarks>
    private async Task<IReadOnlyList<MatrixClaim>> ReadClaimsAsync(
        int? frameworkId,
        CancellationToken cancellationToken)
    {
        if (frameworkId is null) return [];

        var definitions = await db.ClaimDefinitions
            .AsNoTracking()
            .Where(c => c.FrameworkId == frameworkId)
            .OrderBy(c => c.SortOrder)
            .ThenBy(c => c.Code)
            .Select(c => new
            {
                c.Id,
                c.Code,
                c.Title,
                c.Category,
                c.ValueType,
                c.Scope,
                c.ConsequenceScope,
                c.Comparator,
                c.Threshold,
                c.Tolerance,
                c.IsCritical,
            })
            .ToListAsync(cancellationToken);

        var claimIds = definitions.Select(d => d.Id).ToList();

        var sources = await db.ClaimSources
            .AsNoTracking()
            .Where(s => claimIds.Contains(s.ClaimDefinitionId))
            .Select(s => new { s.ClaimDefinitionId, s.Source, s.IsRequired, s.CheckKey })
            .ToListAsync(cancellationToken);

        var sourcesByClaim = sources
            .GroupBy(s => s.ClaimDefinitionId)
            .ToDictionary(g => g.Key, g => g.ToList());

        return definitions
            .Select(d =>
            {
                var claimSources = sourcesByClaim.GetValueOrDefault(d.Id, []);

                return new MatrixClaim(
                    d.Id,
                    d.Code,
                    d.Title,
                    d.Category,
                    d.ValueType,
                    d.Scope,
                    d.ConsequenceScope,
                    d.Comparator,
                    d.Threshold,
                    d.Tolerance,
                    d.IsCritical,

                    // Sắp theo thứ tự ba trụ của Domain, không theo thứ tự database trả về: cột
                    // của ma trận phải cố định giữa các nhận định, nếu không người đọc sẽ so sai
                    // cột.
                    ClaimSourcePillars.All
                        .Where(pillar => claimSources.Any(s => s.Source == pillar))
                        .ToList(),
                    claimSources.Where(s => s.IsRequired).Select(s => s.Source).ToList(),
                    claimSources
                        .GroupBy(s => s.Source)
                        .ToDictionary(g => g.Key, g => g.First().CheckKey));
            })
            .ToList();
    }

    private async Task<IReadOnlyList<MatrixStudent>> ReadStudentsAsync(
        int teamId,
        CancellationToken cancellationToken) =>
        await db.TeamMembers
            .AsNoTracking()
            .Where(m => m.TeamId == teamId)
            .OrderBy(m => m.Student.StudentCode)
            .Select(m => new MatrixStudent(
                m.StudentId, m.Student.User.FullName, m.Student.StudentCode))
            .ToListAsync(cancellationToken);
}

/// <summary>Một nhận định của khung ở dạng ma trận cần.</summary>
internal sealed record MatrixClaim(
    int ClaimDefinitionId,
    string Code,
    string Title,
    string Category,
    string ValueType,
    string Scope,
    string ConsequenceScope,
    string? Comparator,
    decimal? Threshold,
    decimal Tolerance,
    bool IsCritical,
    IReadOnlyList<string> Sources,
    IReadOnlyList<string> RequiredSources,
    IReadOnlyDictionary<string, string?> CheckKeys);

/// <summary>Dữ liệu nguồn gốc của mọi ô trong một ma trận (NFR-14).</summary>
internal sealed record MatrixProvenance(
    IReadOnlyDictionary<int, string> Names,
    IReadOnlyDictionary<(int RunId, int ClaimDefinitionId), Domain.Ai.AiClaimResult> AiResults,
    IReadOnlyDictionary<int, string> Commits)
{
    public CellProvenanceDto For(ClaimObservation observation, string? checkKey)
    {
        var ai = observation.AiRunId is { } runId
            ? AiResults.GetValueOrDefault((runId, observation.ClaimDefinitionId))
            : null;

        return new CellProvenanceDto
        {
            RecordedByName = observation.RecordedByUserId is { } userId ? Names.GetValueOrDefault(userId) : null,
            CheckKey = checkKey,
            AiRationale = ai?.Rationale,
            AiEvidenceLocations = ai is null ? [] : AiRunMapper.DeserialiseEvidence(ai.EvidenceLocations),
            CommitSha = observation.SnapshotId is { } snapshotId ? Commits.GetValueOrDefault(snapshotId) : null,
        };
    }
}

/// <summary>Một sinh viên trong ma trận.</summary>
internal sealed record MatrixStudent(int StudentId, string FullName, string? StudentCode);

/// <summary>
/// FR-TRI-02 · Kết quả nhận định đã gộp của một lượt — <c>docs/api/tri.md</c>.
/// </summary>
/// <remarks>
/// Endpoint riêng cạnh ma trận vì nó rẻ hơn nhiều: giao diện cần biết <i>còn bao nhiêu xung đột</i>
/// ở nhiều chỗ (dashboard, nút gửi duyệt), và nạp cả ma trận cho câu hỏi đó là nạp hàng trăm ô.
/// </remarks>
/// <param name="ReviewSessionId">Lượt review.</param>
/// <param name="Status">Lọc theo trạng thái kết quả; <c>null</c> = mọi trạng thái.</param>
public sealed record GetClaimResultsQuery(int ReviewSessionId, string? Status)
    : IRequest<IReadOnlyList<ClaimResultDto>>;

/// <summary>FR-TRI-02 · Đọc kết quả nhận định của một lượt.</summary>
/// <remarks>
/// <para>Quy tắc: BR-23 (sinh viên không đọc được) · NFR-05 (lớp 2).
/// Lỗi: NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT.</para>
/// <para>
/// KHÔNG che gì theo BR-31: kết quả đã gộp không nói trụ nào cho giá trị nào ngoài
/// <c>finalValueSource</c>, và việc biết "có xung đột" là thứ hội đồng cần để làm việc. Thứ bị che
/// là GIÁ TRỊ của trụ Industry, và nó chỉ xuất hiện ở ma trận. Với PM không phụ trách nhóm thì kết quả
/// lấy từ trụ Internal bị che như ở ma trận (SCR-35).
/// </para>
/// </remarks>
public sealed class GetClaimResultsQueryHandler(
    IApplicationDbContext db,
    TriangulationAccess access)
    : IRequestHandler<GetClaimResultsQuery, IReadOnlyList<ClaimResultDto>>
{
    public async Task<IReadOnlyList<ClaimResultDto>> Handle(
        GetClaimResultsQuery request,
        CancellationToken cancellationToken)
    {
        var session = await access.RequireSessionAsync(request.ReviewSessionId, cancellationToken);

        var caller = await access.ResolveMatrixReaderAsync(
            session.TeamId, session.RoundId, cancellationToken);

        var query = db.ClaimResults
            .AsNoTracking()
            .Where(r => r.TeamId == session.TeamId && r.RoundId == session.RoundId);

        if (ClaimResultStatuses.IsValid(request.Status))
        {
            query = query.Where(r => r.Status == request.Status);
        }

        var rows = await query
            .OrderBy(r => r.ClaimDefinition.SortOrder)
            .ThenBy(r => r.ClaimDefinition.Code)
            .Select(r => new
            {
                Result = r,
                r.ClaimDefinition.Code,
                r.ClaimDefinition.ValueType,
            })
            .ToListAsync(cancellationToken);

        return rows
            .Select(r => TriangulationMapper.ToDto(
                r.Result, r.Code, r.ValueType, caller.InternalMasked))
            .ToList();
    }
}

/// <summary>
/// FR-TRI-05 · Kết luận GỢI Ý của nhóm và từng sinh viên — <c>docs/api/tri.md</c>.
/// </summary>
/// <remarks>
/// Chỉ mốc <c>OutcomeMode = ClaimCeiling</c> (BR-27). Mốc không ra kết luận và mốc ma trận điểm
/// trả <c>409</c> với hai thông điệp khác nhau — hai lý do khác nhau thì người đọc phải phân biệt
/// được.
/// </remarks>
/// <param name="ReviewSessionId">Lượt review.</param>
public sealed record GetSuggestedOutcomeQuery(int ReviewSessionId) : IRequest<SuggestedOutcomeDto>;

/// <summary>FR-TRI-05 · Tính gợi ý từ mức trần của các nhận định đã chốt.</summary>
/// <remarks>
/// <para>Quy tắc: BR-27 · BR-28 · BR-32 · BR-35 · NFR-05 (lớp 2).
/// Lỗi: OUTCOME_MODE_NOT_CLAIM_CEILING · NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT.</para>
/// <para>
/// Cửa là cửa HỘI ĐỒNG, không phải cửa đọc chung: gợi ý là thứ hội đồng dùng để chọn kết luận, và
/// nó nói trước kết quả của nhóm — sinh viên không được thấy nó trước khi công bố (BR-23).
/// </para>
/// </remarks>
public sealed class GetSuggestedOutcomeQueryHandler(
    IApplicationDbContext db,
    TriangulationAccess access,
    SuggestedOutcomeReader suggestedOutcomes)
    : IRequestHandler<GetSuggestedOutcomeQuery, SuggestedOutcomeDto>
{
    public async Task<SuggestedOutcomeDto> Handle(
        GetSuggestedOutcomeQuery request,
        CancellationToken cancellationToken)
    {
        var session = await access.RequireSessionAsync(request.ReviewSessionId, cancellationToken);

        await access.EnsureCouncilMemberAsync(session.Id, cancellationToken);

        var outcomeMode = await db.AssessmentRounds
            .AsNoTracking()
            .Where(r => r.Id == session.RoundId)
            .Select(r => r.OutcomeMode)
            .FirstAsync(cancellationToken);

        if (outcomeMode != OutcomeModes.ClaimCeiling)
        {
            throw TriangulationErrors.OutcomeModeNotClaimCeiling(session.RoundId, outcomeMode);
        }

        var facts = await suggestedOutcomes.ReadAsync(
            session.TeamId, session.RoundId, cancellationToken);

        return new SuggestedOutcomeDto
        {
            ReviewSessionId = session.Id,
            TeamId = session.TeamId,
            RoundId = session.RoundId,
            TeamOutcome = facts.TeamOutcome,
            TeamReasonClaimCodes = facts.TeamReasonClaimCodes,
            Students = facts.Students,
            UnsettledMandatoryClaimCodes = facts.UnsettledMandatoryClaimCodes,
            UnsettledBlocksApproval = SuggestedOutcomeReader.UnsettledBlocksApproval(outcomeMode),
        };
    }
}

/// <summary>
/// FR-TRI-13 · Ma trận điểm của một lượt, đã lọc theo người gọi — <c>docs/api/tri.md</c>.
/// </summary>
/// <param name="ReviewSessionId">Lượt review ở mốc ma trận điểm.</param>
public sealed record GetDefenseScoresQuery(int ReviewSessionId) : IRequest<DefenseScoreMatrixDto>;

/// <summary>FR-TRI-13 · Đọc ma trận điểm; mỗi người chỉ thấy điểm của mình trừ Chủ tịch.</summary>
/// <remarks>
/// <para>Quy tắc: BR-23 · BR-31 · NFR-05 (lớp 2 và lớp 3).
/// Lỗi: OUTCOME_MODE_NOT_SCORE_MATRIX · NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT ·
/// FORBIDDEN_BEFORE_JUDGMENT_LOCK.</para>
/// </remarks>
public sealed class GetDefenseScoresQueryHandler(
    IApplicationDbContext db,
    TriangulationAccess access,
    DefenseScoreAggregator aggregator)
    : IRequestHandler<GetDefenseScoresQuery, DefenseScoreMatrixDto>
{
    public async Task<DefenseScoreMatrixDto> Handle(
        GetDefenseScoresQuery request,
        CancellationToken cancellationToken)
    {
        var session = await access.RequireSessionAsync(request.ReviewSessionId, cancellationToken);
        var (userId, councilRole) = await access.EnsureCouncilMemberAsync(
            session.Id, cancellationToken);

        var outcomeMode = await db.AssessmentRounds
            .AsNoTracking()
            .Where(r => r.Id == session.RoundId)
            .Select(r => r.OutcomeMode)
            .FirstAsync(cancellationToken);

        if (outcomeMode != OutcomeModes.ScoreMatrix)
        {
            throw TriangulationErrors.OutcomeModeNotScoreMatrix(session.RoundId, outcomeMode);
        }

        if (session.JudgmentLockedAt is null)
        {
            throw ObservationErrors.ForbiddenBeforeJudgmentLock(session.Id);
        }

        return await DefenseScoreMatrixReader.ReadAsync(
            db, aggregator, session, councilRole, userId, cancellationToken);
    }
}

/// <summary>
/// FR-TRI-13 · Điểm TỔNG HỢP của một lượt — <c>docs/api/tri.md</c>.
/// </summary>
/// <remarks>
/// Cửa hẹp hơn đọc ma trận: chỉ <c>Chair</c> và Program Manager. Lý do: tổng hợp cho thấy kết quả
/// cuối của từng sinh viên trước khi quyết định được công bố, nên nó là thông tin của người điều
/// khiển buổi và của chương trình — FR-TRI-13 cột Actor ghi <i>PM views</i>.
/// </remarks>
/// <param name="ReviewSessionId">Lượt review ở mốc ma trận điểm.</param>
public sealed record GetDefenseScoreAggregateQuery(int ReviewSessionId)
    : IRequest<DefenseScoreAggregateDto>;

/// <summary>FR-TRI-13 · Tổng hợp ma trận điểm theo công thức của khung.</summary>
/// <remarks>
/// <para>Quy tắc: BR-23 · BR-31 · BR-35 · NFR-05 (lớp 2 và lớp 3).
/// Lỗi: OUTCOME_MODE_NOT_SCORE_MATRIX · NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT ·
/// FORBIDDEN_BEFORE_JUDGMENT_LOCK.</para>
/// </remarks>
public sealed class GetDefenseScoreAggregateQueryHandler(
    IApplicationDbContext db,
    TriangulationAccess access,
    DefenseScoreAggregator aggregator)
    : IRequestHandler<GetDefenseScoreAggregateQuery, DefenseScoreAggregateDto>
{
    public async Task<DefenseScoreAggregateDto> Handle(
        GetDefenseScoreAggregateQuery request,
        CancellationToken cancellationToken)
    {
        var session = await access.RequireSessionAsync(request.ReviewSessionId, cancellationToken);
        var caller = await access.ResolveReaderAsync(
            session.TeamId, session.RoundId, cancellationToken);

        // Chỉ Chủ tịch và PM — xem ghi chú của query.
        if (!caller.IsProgramManager && caller.CouncilRole != CouncilRoles.Chair)
        {
            throw new ForbiddenException(
                ErrorCodes.ForbiddenAssignment,
                "Chỉ Chủ tịch hội đồng và Program Manager xem được tổng hợp điểm",
                "Tổng hợp điểm cho thấy kết quả cuối của từng sinh viên trước khi quyết định được "
                + "công bố, nên nó là thông tin của người điều khiển buổi và của chương trình "
                + "(FR-TRI-13). Thành viên hội đồng xem điểm của chính mình ở ma trận điểm.",
                internalReason: $"CouncilRole={caller.CouncilRole ?? "(không có)"}");
        }

        var outcomeMode = await db.AssessmentRounds
            .AsNoTracking()
            .Where(r => r.Id == session.RoundId)
            .Select(r => r.OutcomeMode)
            .FirstAsync(cancellationToken);

        if (outcomeMode != OutcomeModes.ScoreMatrix)
        {
            throw TriangulationErrors.OutcomeModeNotScoreMatrix(session.RoundId, outcomeMode);
        }

        if (session.JudgmentLockedAt is null && caller.IsCouncilMember)
        {
            throw ObservationErrors.ForbiddenBeforeJudgmentLock(session.Id);
        }

        var facts = await aggregator.ReadAsync(
            session.Id, session.TeamId, session.RoundId, cancellationToken);

        return new DefenseScoreAggregateDto
        {
            ReviewSessionId = session.Id,
            TeamId = session.TeamId,
            PassScoreThreshold = facts.PassScoreThreshold,
            ScoreFormulaVersion = DefenseScoreFormula.Version,
            CouncilMemberCount = facts.CouncilMemberIds.Count,
            MissingCellCount = facts.MissingCellCount,
            Students = DefenseScoreAggregator.Aggregate(facts),
        };
    }
}

/// <summary>
/// FR-TRI-13 · Bảng điểm của một quyết định đã công bố — <c>docs/api/tri.md</c>.
/// </summary>
/// <remarks>
/// <b>Sinh viên chỉ thấy điểm của CHÍNH MÌNH, và không thấy từng thành viên hội đồng đã cho bao
/// nhiêu</b> (BR-23). Bảng điểm đọc từ <c>DefenseScoreAggregates</c> đã chụp lúc công bố, không
/// tính lại — nhờ vậy con số trên tay sinh viên và con số trong hệ thống là một.
/// </remarks>
/// <param name="DecisionId">Quyết định đã công bố ở mốc ma trận điểm.</param>
public sealed record GetScoreSheetQuery(int DecisionId) : IRequest<DefenseScoreAggregateDto>;

/// <summary>FR-TRI-13 · Đọc bảng điểm đã chụp, lọc theo người gọi.</summary>
/// <remarks>
/// <para>Quy tắc: BR-23 · BR-35 · NFR-05 (lớp 2).
/// Lỗi: DECISION_STATUS_INVALID · NOT_FOUND · FORBIDDEN_ROLE.</para>
/// </remarks>
public sealed class GetScoreSheetQueryHandler(ScoreSheetReader reader)
    : IRequestHandler<GetScoreSheetQuery, DefenseScoreAggregateDto>
{
    public Task<DefenseScoreAggregateDto> Handle(
        GetScoreSheetQuery request,
        CancellationToken cancellationToken) =>
        reader.ReadAsync(request.DecisionId, cancellationToken);
}

/// <summary>FR-TRI-09, FR-TRI-13 · Tải phiếu điểm của một quyết định đã công bố ra <c>.xlsx</c>.</summary>
/// <param name="DecisionId">Quyết định đã công bố ở mốc ma trận điểm.</param>
public sealed record ExportScoreSheetQuery(int DecisionId) : IRequest<ExportedFile>;

/// <summary>FR-TRI-13 · Đọc đúng bảng điểm mà màn hình hiện rồi kết xuất ra tệp.</summary>
/// <remarks>
/// Quy tắc: BR-23 (tệp của sinh viên chỉ có dòng của chính họ) · NFR-05 (lớp 2).
/// Lỗi: DECISION_STATUS_INVALID · NOT_FOUND · FORBIDDEN_ROLE.
/// </remarks>
public sealed class ExportScoreSheetQueryHandler(
    IApplicationDbContext db,
    ScoreSheetReader reader,
    IDecisionDocumentExporter exporter)
    : IRequestHandler<ExportScoreSheetQuery, ExportedFile>
{
    public async Task<ExportedFile> Handle(
        ExportScoreSheetQuery request,
        CancellationToken cancellationToken)
    {
        // Đọc qua reader TRƯỚC: nó là chỗ kiểm quyền.
        var sheet = await reader.ReadAsync(request.DecisionId, cancellationToken);

        var header = await db.MilestoneDecisions
            .AsNoTracking()
            .Where(d => d.Id == request.DecisionId)
            .Select(d => new { TeamCode = d.Team.ProjectCode, RoundName = d.Round.Name, d.PublishedAt })
            .FirstAsync(cancellationToken);

        return exporter.ExportScoreSheet(header.TeamCode, header.RoundName, header.PublishedAt, sheet);
    }
}

/// <summary>
/// FR-TRI-13 · Đọc bảng điểm đã chụp, kèm phép kiểm quyền và phép lọc theo người gọi — dùng chung bởi
/// endpoint xem và endpoint tải.
/// </summary>
public sealed class ScoreSheetReader(IApplicationDbContext db, TriangulationAccess access)
{
    public async Task<DefenseScoreAggregateDto> ReadAsync(
        int decisionId,
        CancellationToken cancellationToken)
    {
        var decision = await db.MilestoneDecisions
            .AsNoTracking()
            .FirstOrDefaultAsync(d => d.Id == decisionId, cancellationToken)
            ?? throw new NotFoundException("quyết định", decisionId);

        var caller = await access.ResolveReaderAsync(
            decision.TeamId, decision.RoundId, cancellationToken);

        if (caller.CanSeePublishedOnly && !decision.IsPublished)
        {
            throw new NotFoundException("quyết định", decisionId);
        }

        if (!decision.IsPublished)
        {
            throw TriangulationErrors.DecisionStatusInvalid(
                decision.Id, decision.Status, DecisionStatuses.Published);
        }

        var aggregates = await db.DefenseScoreAggregates
            .AsNoTracking()
            .Where(a => a.DecisionId == decision.Id)
            .Select(a => new
            {
                a.StudentId,
                a.ScoreComponentId,
                a.AverageScore,
                a.MinScore,
                a.MaxScore,
                a.ScorerCount,
                ComponentCode = a.ScoreComponent.Code,
                a.ScoreComponent.WeightPercent,
                a.ScoreComponent.PassFloor,
                a.ScoreComponent.ScoreScope,
                a.ScoreComponent.DisplayOrder,
            })
            .ToListAsync(cancellationToken);

        var studentOutcomes = await db.DecisionStudentOutcomes
            .AsNoTracking()
            .Where(o => o.DecisionId == decision.Id)
            .OrderBy(o => o.Student.StudentCode)
            .Select(o => new
            {
                o.StudentId,
                o.Student.User.FullName,
                o.Student.StudentCode,
                o.TotalScore,
                o.FinalOutcome,
                o.ScoreFormulaVersion,
            })
            .ToListAsync(cancellationToken);

        // BR-23 · Sinh viên chỉ thấy phần của chính mình.
        var visibleStudents = caller.CanSeePublishedOnly
            ? studentOutcomes.Where(o => o.StudentId == caller.UserId).ToList()
            : studentOutcomes;

        var passThreshold = await db.AssessmentFrameworks
            .AsNoTracking()
            .Where(f => f.Id == decision.FrameworkId)
            .Select(f => f.PassScoreThreshold)
            .FirstOrDefaultAsync(cancellationToken);

        var students = visibleStudents
            .Select(o =>
            {
                // Thành phần cấp nhóm có StudentId = null nên nó vào bảng điểm của MỌI sinh viên —
                // đúng ngữ nghĩa của ScoreComponentScopes.Team (FR-TRI-13).
                var components = aggregates
                    .Where(a => a.StudentId == o.StudentId || a.StudentId == null)
                    .OrderBy(a => a.DisplayOrder)
                    .ThenBy(a => a.ComponentCode)
                    .Select(a => new DefenseScoreComponentAverageDto
                    {
                        ScoreComponentId = a.ScoreComponentId,
                        Code = a.ComponentCode,
                        WeightPercent = a.WeightPercent,
                        PassFloor = a.PassFloor,
                        AverageScore = a.AverageScore,
                        MinScore = a.MinScore,
                        MaxScore = a.MaxScore,
                        ScorerCount = a.ScorerCount,
                    })
                    .ToList();

                var belowFloor = DefenseScoreFormula.ComponentsBelowFloor(
                    components
                        .Select(c => new ComponentScore(
                            c.ScoreComponentId, c.Code, c.WeightPercent, c.PassFloor, c.AverageScore))
                        .ToList());

                return new DefenseScoreAggregateStudentDto
                {
                    StudentId = o.StudentId,
                    FullName = o.FullName,
                    StudentCode = o.StudentCode,
                    TotalScore = o.TotalScore,
                    FinalResult = o.FinalOutcome,
                    ComponentsBelowFloor = belowFloor,
                    Components = components,
                };
            })
            .ToList();

        return new DefenseScoreAggregateDto
        {
            ReviewSessionId = 0,
            TeamId = decision.TeamId,
            PassScoreThreshold = passThreshold,
            ScoreFormulaVersion = studentOutcomes.FirstOrDefault()?.ScoreFormulaVersion
                ?? DefenseScoreFormula.Version,
            CouncilMemberCount = aggregates.Count == 0
                ? 0
                : aggregates.Max(a => a.ScorerCount),
            MissingCellCount = 0,
            Students = students,
        };
    }
}
