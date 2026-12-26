using Microsoft.EntityFrameworkCore;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Domain.Ai;
using TriAssess.Domain.Analytics;
using TriAssess.Domain.Evidence;
using TriAssess.Domain.Framework;
using TriAssess.Domain.Observations;
using TriAssess.Domain.Registration;
using TriAssess.Domain.Scheduling;

namespace TriAssess.Application.Triangulation.Common;

/// <summary>
/// FR-TRI-01 · Dẫn xuất quan sát từ dữ liệu có cấu trúc và từ đầu ra của công cụ, theo bảng dẫn
/// xuất của khung.
/// </summary>
/// <remarks>
/// <para>
/// Phục vụ: FR-TRI-01 · Quy tắc: BR-22 · BR-34 (nguồn không có số liệu là <i>Unavailable</i>,
/// không phải 0) · NFR-13.
/// </para>
/// <para>
/// <b>Đây là chủ sở hữu DUY NHẤT của các dòng <c>ClaimObservations</c> có
/// <c>Origin = Derived</c></b> (SRS §3.1.5: mọi chuyển trạng thái phải có một FR làm chủ). Module
/// AI và module ANL chỉ ghi bảng của chính chúng; lớp này ĐỌC ba nguồn đó và quy chúng về một
/// dòng quan sát trên thang chung. Hai đường ghi vào cùng một bảng là hai bộ luật sẽ lệch nhau —
/// và ở đây chúng sẽ lệch về đúng thứ nguy hiểm nhất: khi nào một nguồn là <i>Unavailable</i>.
/// </para>
/// <para>
/// <b>Ba họ khoá, ba nguồn dữ liệu</b> (xem <see cref="FrameworkCheckKeys"/>): rule key đọc dữ
/// liệu có cấu trúc của chính hệ thống, metric key đọc <c>MetricValues</c> của snapshot gần nhất,
/// AI check key đọc <c>AiClaimResults</c> của lần chạy <c>Succeeded</c> gần nhất. Khoá không tính
/// được thì quan sát là <i>Unavailable</i> kèm lý do — <b>không</b> bị bỏ qua: một nguồn bắt buộc
/// biến mất khỏi bảng sẽ làm TRI-2 tưởng nhận định chỉ có hai trụ, thay vì đứng ở <c>Pending</c>
/// như BR-34 yêu cầu.
/// </para>
/// <para>
/// <b>Idempotent</b>: chạy lại trên cùng dữ liệu cho cùng kết quả, vì nó <i>upsert</i> theo khoá
/// nghiệp vụ của quan sát. Nhờ vậy job tính lại chạy bao nhiêu lần cũng được, và một lần chạy dở
/// không để lại dòng trùng.
/// </para>
/// </remarks>
public sealed class DerivedObservationEngine(IApplicationDbContext db, IDateTimeProvider clock)
{
    /// <summary>
    /// Tính lại mọi quan sát dẫn xuất của một nhóm ở một mốc.
    /// </summary>
    /// <param name="teamId">Nhóm.</param>
    /// <param name="roundId">Mốc.</param>
    /// <param name="cancellationToken">Token huỷ.</param>
    /// <remarks>
    /// KHÔNG gọi <c>SaveChangesAsync</c>: người gọi gom nó với việc tính kết quả nhận định
    /// (FR-TRI-02) vào MỘT lần lưu, nên một lỗi ở giữa không để lại quan sát mới mà kết quả cũ
    /// (CLAUDE.md §2.5).
    /// </remarks>
    public async Task<int> DeriveAsync(int teamId, int roundId, CancellationToken cancellationToken)
    {
        var sources = await ReadDerivedSourcesAsync(teamId, roundId, cancellationToken);
        if (sources.Count == 0) return 0;

        var facts = await ReadFactsAsync(teamId, roundId, cancellationToken);

        var existing = await db.ClaimObservations
            .Where(o => o.TeamId == teamId
                && o.RoundId == roundId
                && o.Origin == ClaimSourceOrigins.Derived)
            .ToListAsync(cancellationToken);

        var byKey = existing.ToDictionary(o => (o.ClaimDefinitionId, o.StudentId, o.Source));
        var written = 0;

        foreach (var source in sources)
        {
            // Nhận định cấp cá nhân nở thành MỘT dòng cho mỗi thành viên; cấp nhóm thành một dòng
            // với StudentId = null. Cùng quy ước với ClaimSlotReader của OBS.
            var scopes = source.Scope == ClaimScopes.Individual
                ? facts.StudentIds.Select(id => (int?)id).ToList()
                : [null];

            foreach (var studentId in scopes)
            {
                var value = Evaluate(source, studentId, facts);

                Upsert(byKey, source, studentId, value, teamId, roundId);
                written++;
            }
        }

        return written;
    }

    /// <summary>
    /// Tính giá trị của MỘT khoá dẫn xuất cho MỘT phạm vi.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>Hàm thuần trên <see cref="DerivationFacts"/></b> — không truy vấn gì — nên unit test
    /// dựng được một ca bằng vài dòng và không phải dựng cả một kỳ. Đây cũng là chỗ quyết định
    /// <i>khoá nào có số liệu</i>, tức là chỗ BR-34 được hiện thực.
    /// </para>
    /// <para>
    /// Trả <c>null</c> nghĩa là <i>Unavailable</i>: nguồn đã chạy nhưng không có số liệu. KHÔNG
    /// trả 0 — quy "chưa có" thành 0 là phạt nhóm vì một công cụ chưa đồng bộ.
    /// </para>
    /// </remarks>
    public static decimal? Evaluate(DerivedSource source, int? studentId, DerivationFacts facts) =>
        source.CheckKey switch
        {
            // ── Rule key · tag tài liệu của bộ minh chứng đã niêm phong ─────────
            FrameworkCheckKeys.ArtifactTagsPresentReview1
                or FrameworkCheckKeys.ArtifactTagsPresentReview2
                or FrameworkCheckKeys.ArtifactTagsPresentCommitteeReports
                or FrameworkCheckKeys.ArtifactTagsPresentCommitteeDemo =>
                facts.RequiredArtifactTypeCodes.Count == 0
                    // Mốc chưa khai tag bắt buộc nào (Report 3 §5.4 #6 còn mở) → không kết luận
                    // được, chứ không phải "đủ tag". Nói đủ khi chưa biết phải đủ gì là một lời
                    // xác nhận không có căn cứ.
                    ? null
                    : ClaimValueCoding.EncodeYesNo(
                        facts.RequiredArtifactTypeCodes.All(facts.PresentArtifactTypeCodes.Contains)),

            // ── Rule key · phiếu đăng ký và baseline ────────────────────────────
            FrameworkCheckKeys.RegistrationVersionReviewed =>
                ClaimValueCoding.EncodeYesNo(facts.HasReviewedRegistrationVersion),

            FrameworkCheckKeys.RegistrationBaselineBeforeDeadline => facts.BaselineDeadline is null
                // Kỳ chưa khai hạn baseline → không có gì để so. Hạn nằm sau Review 2, nên ở mốc đó
                // nhóm chưa chốt vẫn còn thời gian: kết luận "không" là phạt nhóm sớm.
                || (facts.BaselineAt is null && facts.Now <= facts.BaselineDeadline)
                ? null
                : ClaimValueCoding.EncodeYesNo(
                    facts.BaselineAt is { } baselineAt && baselineAt <= facts.BaselineDeadline),

            FrameworkCheckKeys.WorkflowRegistrationValid =>
                ClaimValueCoding.EncodeYesNo(
                    facts.DemoWorkflowCount >= DemoWorkflowRules.MinWorkflows
                    && facts.DemoWorkflowCount <= DemoWorkflowRules.MaxWorkflows),

            FrameworkCheckKeys.RepositoryDeclaredWithUsernames =>
                ClaimValueCoding.EncodeYesNo(
                    facts.HasActiveRepository && facts.StudentsWithoutGitHubUsername == 0),

            // ── Rule key · OGA (cấp cá nhân) ────────────────────────────────────
            FrameworkCheckKeys.OgaMinPartScoreMet => studentId is { } ogaFloorStudent
                && facts.OgaPartsBelowFloor.TryGetValue(ogaFloorStudent, out var partsBelowFloor)
                    ? ClaimValueCoding.EncodeYesNo(partsBelowFloor == 0)
                    : null,

            // Cấp nhóm (B5) lấy OGA CAO NHẤT trong nhóm — chỉ cần một người đạt là nhóm qua. Trước đây
            // nhánh này trả null nên B5 luôn là Unavailable và kẹt ở Pending sau niêm phong.
            FrameworkCheckKeys.OgaCurrentAverage => studentId is { } ogaAverageStudent
                ? facts.OgaCurrentAverage.GetValueOrDefault(ogaAverageStudent)
                : source.Scope == ClaimScopes.Team ? facts.OgaCurrentAverage.Values.Max() : null,

            // ── Rule key · use case ─────────────────────────────────────────────
            FrameworkCheckKeys.UseCaseCompletionRate => facts.RegisteredUseCaseCount == 0
                // Nhóm chưa đăng ký use case nào → tỉ lệ không có mẫu số. Trả 0 ở đây nghĩa là
                // "đã hoàn thành 0%", một kết luận khác hẳn "chưa có gì để đo".
                ? null
                : Math.Round(
                    (decimal)facts.CompletedUseCaseCount / facts.RegisteredUseCaseCount,
                    4,
                    MidpointRounding.AwayFromZero),

            FrameworkCheckKeys.UseCaseMediumCompletedCount => facts.MediumCompletedUseCaseCount,

            // ── Rule key · buổi demo và điểm danh ───────────────────────────────
            // Chưa có buổi review nào thì KHÔNG kết luận: "0 lỗi" vì chưa demo khác hẳn "0 lỗi"
            // sau khi đã demo, và nhận định B3/B4 là nhận định về buổi demo.
            FrameworkCheckKeys.DemoLogicErrorCount => facts.HasReviewSession
                ? facts.DemoLogicErrorCount
                : null,

            FrameworkCheckKeys.DemoShowStopperCount => facts.HasReviewSession
                ? facts.DemoShowStopperCount
                : null,

            FrameworkCheckKeys.AttendanceAllPresent => facts.AttendanceRecordedCount == 0
                ? null
                : ClaimValueCoding.EncodeYesNo(
                    facts.AttendanceRecordedCount >= facts.StudentIds.Count
                    && facts.AttendanceUnexcusedAbsentCount == 0),

            // ── Metric key · Analytics Engine ───────────────────────────────────
            _ when FrameworkCheckKeys.MetricKeys.Contains(source.CheckKey) =>
                facts.MetricValues.GetValueOrDefault((source.CheckKey, studentId)),

            // ── AI check key · lần chạy Succeeded gần nhất ──────────────────────
            _ when FrameworkCheckKeys.IsAiCheckKey(source.CheckKey) =>
                facts.AiValues.GetValueOrDefault(source.ClaimCode),

            // Khoá lạ: không đoán. FR-FWK-02 đã chặn việc lưu một CheckKey ngoài danh mục, nên tới
            // đây là dữ liệu của một phiên bản danh mục khác — và một giá trị đoán ra sẽ đi vào
            // quyết định của hội đồng mà không ai biết nó dựa trên gì.
            _ => null,
        };

    /// <summary>
    /// Thêm hoặc sửa dòng quan sát dẫn xuất tương ứng, theo khoá nghiệp vụ của
    /// <c>ClaimObservations</c>.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Upsert chứ không xoá-rồi-ghi: xoá-rồi-ghi sẽ sinh hai dòng audit cho mỗi lần tính lại
    /// (NFR-13), và nó cũng mất <c>CreatedAt</c> — thứ trả lời <i>"lần đầu công cụ nói điều này
    /// là khi nào"</i>.
    /// </para>
    /// <para>
    /// <c>RecordedAt</c> được dời mỗi lần tính lại vì nó là <i>lần đo gần nhất</i>; cột
    /// <c>Value</c> không đổi thì EF cũng không sinh UPDATE nào cho nó.
    /// </para>
    /// </remarks>
    private void Upsert(
        Dictionary<(int ClaimDefinitionId, int? StudentId, string Source), ClaimObservation> byKey,
        DerivedSource source,
        int? studentId,
        decimal? value,
        int teamId,
        int roundId)
    {
        var status = value is null
            ? ClaimObservationStatuses.Unavailable
            : ClaimObservationStatuses.Recorded;

        if (byKey.TryGetValue((source.ClaimDefinitionId, studentId, source.Source), out var existing))
        {
            existing.Status = status;
            existing.Value = value;
            existing.RecordedAt = clock.UtcNow;

            if (source.IsAiCheck) existing.AiRunId = source.AiRunId;
            if (source.IsMetric) existing.SnapshotId = source.SnapshotId;

            return;
        }

        var observation = new ClaimObservation
        {
            TeamId = teamId,
            RoundId = roundId,
            ClaimDefinitionId = source.ClaimDefinitionId,
            StudentId = studentId,
            Source = source.Source,
            Origin = ClaimSourceOrigins.Derived,
            Status = status,
            Value = value,

            // Dòng dẫn xuất KHÔNG có người ghi: nó là kết quả của một phép tính, và gán một userId
            // vào đây sẽ làm audit log nói một người đã ghi thứ họ không ghi.
            RecordedByUserId = null,
            RecordedAt = clock.UtcNow,
            AiRunId = source.IsAiCheck ? source.AiRunId : null,
            SnapshotId = source.IsMetric ? source.SnapshotId : null,
        };

        db.ClaimObservations.Add(observation);
        byKey[(source.ClaimDefinitionId, studentId, source.Source)] = observation;
    }

    /// <summary>
    /// Các nguồn DẪN XUẤT của khung đã gắn vào mốc, kèm id của lần chạy AI và snapshot đã cho giá
    /// trị.
    /// </summary>
    private async Task<IReadOnlyList<DerivedSource>> ReadDerivedSourcesAsync(
        int teamId,
        int roundId,
        CancellationToken cancellationToken)
    {
        var frameworkId = await db.AssessmentRounds
            .AsNoTracking()
            .Where(r => r.Id == roundId)
            .Select(r => r.FrameworkId)
            .FirstOrDefaultAsync(cancellationToken);

        if (frameworkId is null) return [];

        // JOIN tường minh chứ không SelectMany qua navigation: SelectMany kèm điều kiện dịch thành
        // SQL APPLY, mà SQLite — provider của cả hai bộ test — không hỗ trợ.
        var rows = await db.ClaimDefinitions
            .AsNoTracking()
            .Where(c => c.FrameworkId == frameworkId)
            .Join(
                db.ClaimSources.Where(s =>
                    s.Origin == ClaimSourceOrigins.Derived && s.CheckKey != null),
                claim => claim.Id,
                claimSource => claimSource.ClaimDefinitionId,
                (claim, claimSource) => new
                {
                    claim.Id,
                    claim.Code,
                    claim.Scope,
                    claimSource.Source,
                    claimSource.CheckKey,
                    claim.SortOrder,
                })
            .OrderBy(c => c.SortOrder)
            .ThenBy(c => c.Code)
            .ToListAsync(cancellationToken);

        var submissionId = await db.Submissions
            .AsNoTracking()
            .Where(s => s.TeamId == teamId && s.RoundId == roundId)
            .Select(s => (int?)s.Id)
            .FirstOrDefaultAsync(cancellationToken);

        var aiRunId = await ReadLatestAiRunIdAsync(submissionId, cancellationToken);
        var snapshotId = await ReadLatestSnapshotIdAsync(teamId, submissionId, cancellationToken);

        return rows
            .Select(r => new DerivedSource(
                r.Id, r.Code, r.Scope, r.Source, r.CheckKey!, aiRunId, snapshotId))
            .ToList();
    }

    /// <summary>
    /// Đọc MỘT LẦN mọi dữ liệu mà các khoá dẫn xuất cần.
    /// </summary>
    /// <remarks>
    /// Một lần đọc gom cho cả bộ khoá thay vì một truy vấn cho mỗi khoá: khung 1.1 có 25 nhận
    /// định, và một truy vấn cho mỗi nhận định × mỗi sinh viên là hàng trăm vòng tới database cho
    /// một nhóm — NFR-03 cho việc tính lại của một nhóm 2 giây.
    /// </remarks>
    private async Task<DerivationFacts> ReadFactsAsync(
        int teamId,
        int roundId,
        CancellationToken cancellationToken)
    {
        var round = await db.AssessmentRounds
            .AsNoTracking()
            .Where(r => r.Id == roundId)
            .Select(r => new { r.TermId, r.Term.BaselineDeadline })
            .FirstAsync(cancellationToken);

        var studentIds = await db.TeamMembers
            .AsNoTracking()
            .Where(m => m.TeamId == teamId)
            .Select(m => m.StudentId)
            .ToListAsync(cancellationToken);

        var requiredArtifactTypeCodes = await db.RoundRequiredArtifactTypes
            .AsNoTracking()
            .Where(r => r.RoundId == roundId)
            .Select(r => r.ArtifactTypeCode)
            .ToListAsync(cancellationToken);

        var submission = await db.Submissions
            .AsNoTracking()
            .Where(s => s.TeamId == teamId && s.RoundId == roundId)
            .Select(s => new { s.Id, s.Status })
            .FirstOrDefaultAsync(cancellationToken);

        // Chỉ tag của bộ ĐÃ NIÊM PHONG tính cho nhận định tài liệu: niêm phong là thứ bảo đảm mọi
        // nguồn nhìn cùng một bộ (BR-19), nên đếm tag của một bộ còn đang đổi là đo một thứ sẽ đổi.
        var presentArtifactTypeCodes = submission is { Status: SubmissionStatuses.Sealed }
            ? await db.SubmissionArtifacts
                .AsNoTracking()
                .Where(a => a.SubmissionId == submission.Id)
                .Select(a => a.ArtifactTypeCode)
                .Distinct()
                .ToListAsync(cancellationToken)
            : [];

        var registrationVersions = await db.RegistrationFormVersions
            .AsNoTracking()
            .Where(v => v.TeamId == teamId)
            .Select(v => new { v.Id, v.Status, v.BaselineAt })
            .ToListAsync(cancellationToken);

        var reviewedVersionIds = registrationVersions
            .Where(v => v.Status != RegistrationVersionStatuses.Draft)
            .Select(v => v.Id)
            .ToList();

        var hasRecordOfChanges = reviewedVersionIds.Count > 0
            && await db.RegistrationFormChanges
                .AsNoTracking()
                .AnyAsync(c => reviewedVersionIds.Contains(c.FormVersionId), cancellationToken);

        var useCases = await db.UseCases
            .AsNoTracking()
            .Where(u => u.TeamId == teamId
                && u.RegisteredInReport3
                && u.TeamStatus != UseCaseTeamStatuses.Dropped)
            .Select(u => new { u.TeamStatus, u.TransactionCount })
            .ToListAsync(cancellationToken);

        var session = await db.ReviewSessions
            .AsNoTracking()
            .Where(s => s.TeamId == teamId
                && s.RoundId == roundId
                && s.Status != ReviewSessionStatuses.Cancelled)
            .Select(s => new { s.Id })
            .FirstOrDefaultAsync(cancellationToken);

        var demoIssueSeverities = session is null
            ? []
            : await db.DemoIssues
                .AsNoTracking()
                .Where(i => i.ReviewSessionId == session.Id)
                .Select(i => i.Severity)
                .ToListAsync(cancellationToken);

        var attendance = session is null
            ? []
            : await db.AttendanceRecords
                .AsNoTracking()
                .Where(a => a.ReviewSessionId == session.Id)
                .Select(a => new { a.IsPresent, a.AbsenceReason })
                .ToListAsync(cancellationToken);

        var ogaRows = await ReadOgaRowsAsync(teamId, round.TermId, cancellationToken);

        return new DerivationFacts
        {
            StudentIds = studentIds,
            RequiredArtifactTypeCodes = requiredArtifactTypeCodes,
            PresentArtifactTypeCodes = presentArtifactTypeCodes,
            HasReviewedRegistrationVersion = hasRecordOfChanges,

            // Lần đặt baseline SỚM NHẤT, không phải lần gần nhất: R2-01 hỏi nhóm có chốt baseline
            // trước hạn hay không, và một bản baseline muộn hơn không xoá việc họ đã chốt đúng hạn.
            BaselineAt = registrationVersions
                .Where(v => v.BaselineAt is not null)
                .Select(v => v.BaselineAt)
                .Min(),
            BaselineDeadline = round.BaselineDeadline,
            Now = clock.UtcNow,
            DemoWorkflowCount = await db.DemoWorkflows
                .AsNoTracking()
                .CountAsync(w => w.TeamId == teamId, cancellationToken),
            HasActiveRepository = await db.TeamRepositories
                .AsNoTracking()
                .AnyAsync(r => r.TeamId == teamId && r.IsActive, cancellationToken),
            StudentsWithoutGitHubUsername = await db.Students
                .AsNoTracking()
                .CountAsync(
                    s => studentIds.Contains(s.UserId) && s.GitHubUsername == null,
                    cancellationToken),
            RegisteredUseCaseCount = useCases.Count,
            CompletedUseCaseCount = useCases.Count(u => u.TeamStatus == UseCaseTeamStatuses.Completed),
            MediumCompletedUseCaseCount = useCases.Count(u =>
                u.TeamStatus == UseCaseTeamStatuses.Completed
                && UseCaseSizes.IsMedium(u.TransactionCount)),
            HasReviewSession = session is not null,
            DemoLogicErrorCount = demoIssueSeverities.Count(s => s == DemoIssueSeverities.LogicError),
            DemoShowStopperCount = demoIssueSeverities.Count(s => s == DemoIssueSeverities.ShowStopper),
            AttendanceRecordedCount = attendance.Count,
            AttendanceUnexcusedAbsentCount = attendance.Count(a =>
                !a.IsPresent && string.IsNullOrWhiteSpace(a.AbsenceReason)),

            // Dùng công thức của Domain, không viết lại: FR-OBS-03 hiện cùng con số đó cho GVHD, và
            // hai công thức chép tay là hai con số sẽ lệch (BR-36).
            OgaCurrentAverage = ogaRows
                .GroupBy(r => r.StudentId)
                .ToDictionary(
                    g => g.Key,
                    g => OgaSyllabus.WeightedAverage(g.Select(r => (r.WeightPercent, r.Score)))),
            OgaPartsBelowFloor = ogaRows
                .GroupBy(r => r.StudentId)
                .ToDictionary(
                    g => g.Key,
                    g => OgaSyllabus
                        .PartsBelowMinimum(g.Select(r => (r.ReportNo, r.Score, r.MinPartScore)))
                        .Count),
            MetricValues = await ReadMetricValuesAsync(teamId, submission?.Id, cancellationToken),
            AiValues = await ReadAiValuesAsync(submission?.Id, cancellationToken),
        };
    }

    /// <summary>Điểm OGA đã chấm, ghép với trọng số và điểm sàn của phần tương ứng.</summary>
    private async Task<List<OgaFactRow>> ReadOgaRowsAsync(
        int teamId,
        int termId,
        CancellationToken cancellationToken) =>
        await db.OgaScores
            .AsNoTracking()
            .Where(s => s.TeamId == teamId)
            .Join(
                db.OgaComponents.Where(c => c.TermId == termId),
                score => score.ReportNo,
                component => component.ReportNo,
                (score, component) => new OgaFactRow(
                    score.StudentId,
                    score.ReportNo,
                    score.Score,
                    component.WeightPercent,
                    component.MinPartScore))
            .ToListAsync(cancellationToken);

    /// <summary>
    /// Snapshot Analytics dùng để chấm mốc này; <c>null</c> khi nhóm chưa có snapshot nào.
    /// </summary>
    /// <remarks>
    /// Ưu tiên snapshot của CHÍNH bộ minh chứng (chụp lúc niêm phong — FR-ANL-02), nếu không có
    /// thì lấy snapshot gần nhất của nhóm. Thứ tự đó có lý do: số đo dùng để chấm một mốc phải là
    /// số đo tại commit đã niêm phong, không phải số đo của hôm nay.
    /// </remarks>
    private async Task<int?> ReadLatestSnapshotIdAsync(
        int teamId,
        int? submissionId,
        CancellationToken cancellationToken)
    {
        var repositoryIds = await db.TeamRepositories
            .AsNoTracking()
            .Where(r => r.TeamId == teamId)
            .Select(r => r.Id)
            .ToListAsync(cancellationToken);

        if (repositoryIds.Count == 0) return null;

        return await db.AnalyticsSnapshots
            .AsNoTracking()
            .Where(s => repositoryIds.Contains(s.RepositoryId)
                && s.Status == AnalyticsSnapshotStatuses.Succeeded)
            .OrderByDescending(s => s.SubmissionId == submissionId)
            .ThenByDescending(s => s.CollectedAt)
            .Select(s => (int?)s.Id)
            .FirstOrDefaultAsync(cancellationToken);
    }

    /// <summary>Giá trị metric của snapshot đã chọn, tra theo (khoá, sinh viên).</summary>
    private async Task<Dictionary<(string MetricKey, int? StudentId), decimal?>> ReadMetricValuesAsync(
        int teamId,
        int? submissionId,
        CancellationToken cancellationToken)
    {
        var snapshotId = await ReadLatestSnapshotIdAsync(teamId, submissionId, cancellationToken);
        if (snapshotId is null) return [];

        var values = await db.MetricValues
            .AsNoTracking()
            .Where(v => v.SnapshotId == snapshotId)
            .Select(v => new { v.MetricKey, v.StudentId, v.Value })
            .ToListAsync(cancellationToken);

        return values.ToDictionary(v => (v.MetricKey, v.StudentId), v => (decimal?)v.Value);
    }

    /// <summary>Lần chạy AI <c>Succeeded</c> gần nhất của bộ minh chứng.</summary>
    private async Task<int?> ReadLatestAiRunIdAsync(
        int? submissionId,
        CancellationToken cancellationToken)
    {
        if (submissionId is null) return null;

        return await db.AiAssessmentRuns
            .AsNoTracking()
            .Where(r => r.SubmissionId == submissionId && r.Status == AiRunStatuses.Succeeded)
            .OrderByDescending(r => r.StartedAt)
            .Select(r => (int?)r.Id)
            .FirstOrDefaultAsync(cancellationToken);
    }

    /// <summary>
    /// Giá trị AI của lần chạy <c>Succeeded</c> gần nhất, tra theo MÃ NHẬN ĐỊNH.
    /// </summary>
    /// <remarks>
    /// Tra theo mã nhận định chứ không theo <c>CheckKey</c>: <c>AiClaimResults</c> gắn với nhận
    /// định, và một nhận định chỉ có một nguồn AI (khoá nghiệp vụ của <c>ClaimSources</c> là nhận
    /// định + trụ). Tra theo khoá sẽ cần một phép join nữa mà không thêm thông tin gì.
    /// </remarks>
    private async Task<Dictionary<string, decimal?>> ReadAiValuesAsync(
        int? submissionId,
        CancellationToken cancellationToken)
    {
        var runId = await ReadLatestAiRunIdAsync(submissionId, cancellationToken);
        if (runId is null) return [];

        var rows = await db.AiClaimResults
            .AsNoTracking()
            .Where(r => r.RunId == runId)
            .Select(r => new { r.ClaimDefinition.Code, r.Value })
            .ToListAsync(cancellationToken);

        return rows.ToDictionary(r => r.Code, r => r.Value, StringComparer.Ordinal);
    }
}

/// <summary>Một nguồn DẪN XUẤT của khung: nhận định nào, trụ nào, khoá nào.</summary>
/// <param name="ClaimDefinitionId">Nhận định.</param>
/// <param name="ClaimCode">Mã nhận định — khoá tra kết quả AI.</param>
/// <param name="Scope"><c>Team</c> · <c>Individual</c> — quyết định nở thành bao nhiêu dòng.</param>
/// <param name="Source"><c>ClaimSourcePillars</c> — trụ nào sẽ mang giá trị này.</param>
/// <param name="CheckKey">Rule key, metric key hoặc AI check key.</param>
/// <param name="AiRunId">Lần chạy AI đã sinh giá trị; chỉ có nghĩa với AI check key.</param>
/// <param name="SnapshotId">Snapshot đã sinh giá trị; chỉ có nghĩa với metric key.</param>
public sealed record DerivedSource(
    int ClaimDefinitionId,
    string ClaimCode,
    string Scope,
    string Source,
    string CheckKey,
    int? AiRunId,
    int? SnapshotId)
{
    /// <summary>Khoá này đến từ AI (FR-AI-02).</summary>
    public bool IsAiCheck => FrameworkCheckKeys.IsAiCheckKey(CheckKey);

    /// <summary>Khoá này đến từ Analytics Engine (FR-ANL-03).</summary>
    public bool IsMetric => FrameworkCheckKeys.MetricKeys.Contains(CheckKey);
}

/// <summary>
/// Mọi dữ liệu mà các khoá dẫn xuất cần, đọc một lần cho cả bộ.
/// </summary>
/// <remarks>
/// Là một record phẳng để <see cref="DerivedObservationEngine.Evaluate"/> thuần và test được trực
/// tiếp — cùng lý do với <c>TriangulatedClaim</c> của thuật toán TRI-2.
/// </remarks>
public sealed record DerivationFacts
{
    /// <summary>Thành viên nhóm — nhận định cấp cá nhân nở theo danh sách này.</summary>
    public IReadOnlyList<int> StudentIds { get; init; } = [];

    /// <summary>Tag tài liệu BẮT BUỘC của mốc; rỗng = mốc chưa khai (Report 3 §5.4 #6).</summary>
    public IReadOnlyList<string> RequiredArtifactTypeCodes { get; init; } = [];

    /// <summary>Tag tài liệu CÓ trong bộ đã niêm phong.</summary>
    public IReadOnlyList<string> PresentArtifactTypeCodes { get; init; } = [];

    /// <summary>Có bản phiếu ≥ <c>Submitted</c> kèm ít nhất một dòng Record of Changes.</summary>
    public bool HasReviewedRegistrationVersion { get; init; }

    /// <summary>Lần đặt baseline SỚM NHẤT; <c>null</c> khi nhóm chưa có baseline.</summary>
    public DateTime? BaselineAt { get; init; }

    /// <summary>Hạn baseline của kỳ; <c>null</c> khi PM chưa khai.</summary>
    public DateTime? BaselineDeadline { get; init; }

    /// <summary>Thời điểm tính — để biết hạn baseline đã qua chưa.</summary>
    public DateTime Now { get; init; }

    public int DemoWorkflowCount { get; init; }

    public bool HasActiveRepository { get; init; }

    public int StudentsWithoutGitHubUsername { get; init; }

    public int RegisteredUseCaseCount { get; init; }

    public int CompletedUseCaseCount { get; init; }

    /// <summary>Use case cỡ trung đã hoàn thành — nhận định <c>B2</c>.</summary>
    public int MediumCompletedUseCaseCount { get; init; }

    /// <summary>Nhóm đã có lượt review ở mốc này — điều kiện của nhận định về buổi demo.</summary>
    public bool HasReviewSession { get; init; }

    public int DemoLogicErrorCount { get; init; }

    public int DemoShowStopperCount { get; init; }

    public int AttendanceRecordedCount { get; init; }

    /// <summary>Vắng mà KHÔNG có lý do — nhận định <c>C5</c> chỉ chấp nhận vắng có lý do.</summary>
    public int AttendanceUnexcusedAbsentCount { get; init; }

    /// <summary>OGA hiện tại của từng sinh viên (BR-36); <c>null</c> khi chưa chấm phần nào.</summary>
    public IReadOnlyDictionary<int, decimal?> OgaCurrentAverage { get; init; } =
        new Dictionary<int, decimal?>();

    /// <summary>Số phần OGA dưới sàn của từng sinh viên.</summary>
    public IReadOnlyDictionary<int, int> OgaPartsBelowFloor { get; init; } = new Dictionary<int, int>();

    /// <summary>Giá trị metric của snapshot gần nhất, tra theo (khoá, sinh viên).</summary>
    public IReadOnlyDictionary<(string MetricKey, int? StudentId), decimal?> MetricValues { get; init; } =
        new Dictionary<(string, int?), decimal?>();

    /// <summary>Giá trị AI của lần chạy gần nhất, tra theo mã nhận định.</summary>
    public IReadOnlyDictionary<string, decimal?> AiValues { get; init; } =
        new Dictionary<string, decimal?>();
}

/// <summary>Một điểm OGA đã chấm cùng trọng số và điểm sàn của phần tương ứng.</summary>
internal sealed record OgaFactRow(
    int StudentId,
    byte ReportNo,
    decimal Score,
    decimal WeightPercent,
    decimal MinPartScore);
