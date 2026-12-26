using Microsoft.EntityFrameworkCore;
using TriAssess.Application.Analytics.Common;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Common.Errors;
using TriAssess.Application.Registration.Common;
using TriAssess.Domain.Ai;
using TriAssess.Domain.Analytics;
using TriAssess.Domain.Evidence;
using TriAssess.Domain.Framework;
using TriAssess.Domain.Observations;
using TriAssess.Domain.Registration;

namespace TriAssess.Application.Observations.Common;

/// <summary>
/// FR-OBS-08 · Dựng hồ sơ minh chứng của một bộ đã niêm phong — thứ hội đồng đọc TRƯỚC buổi.
/// </summary>
/// <remarks>
/// <para>
/// Phục vụ: FR-OBS-08 · Quy tắc: BR-19 (bộ đã niêm phong không đổi), BR-31 (phần Industry bị che
/// với hội đồng tới khi khoá đánh giá), BR-33, BR-39.
/// </para>
/// <para>
/// <b>Đây là chỗ ba trụ gặp nhau lần đầu trong một màn hình.</b> Nó gom: ma trận truy vết
/// (FR-REG-10), tỉ lệ use case theo BR-33, bảng đóng góp đã khai, quan sát ĐÃ CHỐT của trụ
/// Internal và External, điều kiện cá nhân (FR-OBS-09), và — chỉ khi đã tới lúc — phần Industry
/// gồm quan sát, timeline commit, tỉ lệ commit thật và kết quả AI.
/// </para>
/// <para>
/// <b>Phần Industry bị che bằng <c>null</c>, không bằng mảng rỗng.</b> Rỗng nghĩa là công cụ chưa
/// tìm thấy gì; <c>null</c> kèm <c>isIndustryMasked = true</c> nghĩa là chưa tới lúc bạn được
/// xem. Frontend hiện hai thứ đó khác hẳn nhau, và gộp chúng là cách âm thầm phá BR-31.
/// </para>
/// <para>
/// <b>Chỉ quan sát ĐÃ CHỐT mới vào hồ sơ</b> (<c>ClaimObservationStatuses.IsSettled</c>): một dòng
/// <c>Declared</c> còn đang chờ GVHD xác nhận, và đưa nó vào đây sẽ làm lời tự khai của nhóm trông
/// như một quan sát đã được kiểm.
/// </para>
/// </remarks>
public sealed class EvidenceDossierBuilder(
    IApplicationDbContext db,
    TraceabilityMatrixBuilder traceabilityBuilder,
    IndividualEligibilityCalculator eligibilityCalculator,
    CommitFactReader commitFactReader,
    IDateTimeProvider clock)
{
    /// <summary>
    /// Hồ sơ minh chứng của một bộ đã niêm phong.
    /// </summary>
    /// <param name="submission">Bộ minh chứng — phải đã <c>Sealed</c>.</param>
    /// <param name="isIndustryMasked">
    /// <c>true</c> khi người đọc là thành viên hội đồng của lượt và lượt chưa khoá đánh giá
    /// (BR-31). Người gọi quyết định, vì chỉ họ biết người đọc là ai.
    /// </param>
    /// <param name="cancellationToken">Token huỷ.</param>
    /// <remarks>Lỗi: DOSSIER_NOT_AVAILABLE.</remarks>
    public async Task<EvidenceDossierDto> BuildAsync(
        Submission submission,
        bool isIndustryMasked,
        CancellationToken cancellationToken)
    {
        // FR-OBS-08 · hồ sơ được sinh SAU khi niêm phong, để mọi người đọc cùng một bản (BR-19).
        if (submission.Status != SubmissionStatuses.Sealed)
        {
            throw ObservationErrors.DossierNotAvailable(submission.Status);
        }

        var team = await db.Teams
            .AsNoTracking()
            .Where(t => t.Id == submission.TeamId)
            .Select(t => new { t.ProjectCode })
            .FirstAsync(cancellationToken);

        var milestoneType = await db.AssessmentRounds
            .AsNoTracking()
            .Where(r => r.Id == submission.RoundId)
            .Select(r => r.MilestoneType)
            .FirstAsync(cancellationToken);

        var useCases = await db.UseCases
            .AsNoTracking()
            .Where(u => u.TeamId == submission.TeamId)
            .Select(u => new
            {
                u.RegisteredInReport3,
                u.TeamStatus,
                u.DemoResult,
                u.TransactionCount,
            })
            .ToListAsync(cancellationToken);

        return new EvidenceDossierDto
        {
            SubmissionId = submission.Id,
            RoundId = submission.RoundId,
            TeamId = submission.TeamId,
            ProjectCode = team.ProjectCode,
            MilestoneType = milestoneType,
            SealedAt = submission.SealedAt!.Value,
            CommitSha = submission.CommitSha,
            IsIncomplete = submission.IsIncomplete,
            GeneratedAt = clock.UtcNow,
            Traceability = await traceabilityBuilder.BuildAsync(submission.TeamId, cancellationToken),
            UseCases = SummariseUseCases(useCases
                .Select(u => (u.RegisteredInReport3, u.TeamStatus, u.DemoResult, u.TransactionCount))
                .ToList()),
            Contributions = (await ContributionReaderBridge.ReadRowsAsync(
                db, submission.RoundId, submission.TeamId, cancellationToken)),
            Observations = await ReadSettledObservationsAsync(submission, cancellationToken),
            IndividualEligibility = await eligibilityCalculator.CalculateAsync(
                submission.TeamId, submission.RoundId, cancellationToken),
            IsIndustryMasked = isIndustryMasked,
            Industry = isIndustryMasked
                ? null
                : await BuildIndustryAsync(submission, cancellationToken),
        };
    }

    /// <summary>
    /// Tỉ lệ use case của hồ sơ, tính theo BR-33.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Hàm thuần để test được trực tiếp — và vì đây là bốn con số mà hội đồng đọc trước tiên, nên
    /// chúng phải chứng minh được bằng một test chứ không chỉ bằng một lần nhìn.
    /// </para>
    /// <para>
    /// <b>Mẫu số là use case ĐĂNG KÝ Ở REPORT 3</b> (nhận định <c>B1</c>), không phải mọi use case
    /// của nhóm: một use case thêm sau khi chốt baseline không làm mẫu số lớn lên, nếu không thì
    /// nhóm hạ được tỉ lệ hoàn thành của chính mình bằng cách khai thêm.
    /// </para>
    /// </remarks>
    public static DossierUseCaseSummaryDto SummariseUseCases(
        IReadOnlyList<(bool RegisteredInReport3, string TeamStatus, string DemoResult, int TransactionCount)>
            useCases)
    {
        var registered = useCases.Where(u => u.RegisteredInReport3).ToList();

        // BR-33 · hoàn thành CHỈ khi demo đạt, bất kể nhóm khai gì.
        var completed = registered.Count(u => u.DemoResult == UseCaseDemoResults.Passed);

        var mediumCompleted = useCases.Count(u =>
            u.DemoResult == UseCaseDemoResults.Passed
            && UseCaseSizes.IsMedium(u.TransactionCount));

        var claimedButNotVerified = useCases.Count(u =>
            u.TeamStatus == UseCaseTeamStatuses.Completed
            && u.DemoResult != UseCaseDemoResults.Passed);

        return new DossierUseCaseSummaryDto(
            registered.Count,
            completed,

            // null khi chưa đăng ký use case nào: 0/0 không phải 0%, nó là "chưa đo được" (BR-34).
            registered.Count == 0
                ? null
                : Math.Round(completed * 100m / registered.Count, 2, MidpointRounding.AwayFromZero),
            mediumCompleted,
            claimedButNotVerified);
    }

    /// <summary>Quan sát ĐÃ CHỐT của trụ Internal và External.</summary>
    /// <remarks>
    /// Trụ Industry KHÔNG nằm ở đây mà ở <see cref="BuildIndustryAsync"/>: gộp chúng vào một danh
    /// sách sẽ làm phép che của BR-31 phải lọc từng dòng, và một lần quên lọc là một lần lộ.
    /// </remarks>
    private async Task<IReadOnlyList<DossierObservationDto>> ReadSettledObservationsAsync(
        Submission submission,
        CancellationToken cancellationToken) =>
        await db.ClaimObservations
            .AsNoTracking()
            .Where(o => o.TeamId == submission.TeamId
                && o.RoundId == submission.RoundId
                && o.Source != ClaimSourcePillars.Industry
                && (o.Status == ClaimObservationStatuses.Confirmed
                    || o.Status == ClaimObservationStatuses.Recorded))
            .OrderBy(o => o.ClaimDefinition.SortOrder)
            .ThenBy(o => o.Source)
            .Select(o => new DossierObservationDto(
                o.ClaimDefinition.Code,
                o.ClaimDefinition.Title,
                o.Source,
                o.Origin,
                o.Status,
                o.StudentId,
                o.Value,
                o.ClaimDefinition.ValueType == ClaimValueTypes.Level
                    ? ClaimValueCoding.DecodeLevel(o.Value)
                    : null,
                o.Note))
            .ToListAsync(cancellationToken);

    /// <summary>
    /// Phần Industry: quan sát của công cụ, timeline commit, tỉ lệ khai so với commit thật, và
    /// phát hiện của AI.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Timeline và tỉ lệ commit đọc từ chính dữ liệu đã đồng bộ của ANL, tính tới
    /// <c>SealedAt</c> — <b>không tính tới hiện tại</b>: hồ sơ phải nói đúng thứ có tại lúc niêm
    /// phong, nếu không thì hai thành viên hội đồng mở nó hai lúc sẽ thấy hai con số (BR-19).
    /// </para>
    /// <para>
    /// <c>aiFindings</c> đọc lần chạy AI <c>Succeeded</c> gần nhất của chính bộ minh chứng này
    /// (FR-AI-03). Phân biệt <b>rỗng</b> với <b><c>null</c></b> là cả điểm của BR-34: mảng rỗng
    /// nghĩa là AI đã chạy và không thấy gì, <c>null</c> kèm <c>unavailableReason</c> nghĩa là
    /// chưa có lần chạy nào thành công. Gộp hai thứ đó lại là nói với hội đồng rằng "AI không tìm
    /// thấy vấn đề" trong khi thật ra AI chưa từng chạy.
    /// </para>
    /// <para>
    /// <b>Phát hiện của AI KHÔNG phụ thuộc repository.</b> Nhóm chưa khai repository thì không có
    /// số liệu commit, nhưng AI vẫn chạy được trên tài liệu — nên hai phần được tính riêng và có
    /// lý do riêng trong <c>unavailableReason</c>.
    /// </para>
    /// <para>
    /// <b>BR-31 không cần kiểm lại ở đây:</b> cả phần Industry chỉ được dựng khi
    /// <c>isIndustryMasked = false</c>, tức người đọc là GVHD (BR-40 đã đóng trụ của họ) hoặc lượt
    /// đã khoá đánh giá. Thêm một lần kiểm nữa ở đây là hiện thực lại cổng đã có ở người gọi.
    /// </para>
    /// </remarks>
    private async Task<DossierIndustryDto> BuildIndustryAsync(
        Submission submission,
        CancellationToken cancellationToken)
    {
        var observations = await db.ClaimObservations
            .AsNoTracking()
            .Where(o => o.TeamId == submission.TeamId
                && o.RoundId == submission.RoundId
                && o.Source == ClaimSourcePillars.Industry)
            .OrderBy(o => o.ClaimDefinition.SortOrder)
            .Select(o => new DossierObservationDto(
                o.ClaimDefinition.Code,
                o.ClaimDefinition.Title,
                o.Source,
                o.Origin,
                o.Status,
                o.StudentId,
                o.Value,
                o.ClaimDefinition.ValueType == ClaimValueTypes.Level
                    ? ClaimValueCoding.DecodeLevel(o.Value)
                    : null,
                o.Note))
            .ToListAsync(cancellationToken);

        var (aiFindings, aiReason) = await BuildAiFindingsAsync(submission.Id, cancellationToken);

        var repositoryId = await db.TeamRepositories
            .AsNoTracking()
            .Where(r => r.TeamId == submission.TeamId && r.IsActive)
            .Select(r => (int?)r.Id)
            .FirstOrDefaultAsync(cancellationToken);

        if (repositoryId is null)
        {
            return new DossierIndustryDto(
                observations,
                CommitTimeline: null,
                CommitShares: null,
                aiFindings,
                JoinReasons(
                    "Nhóm chưa khai repository mã nguồn nên chưa có số liệu commit (FR-EVD-07).",
                    aiReason));
        }

        var members = await commitFactReader.ReadMembersAsync(submission.TeamId, cancellationToken);

        var commits = await commitFactReader.ReadAsync(
            repositoryId.Value, members, submission.SealedAt, cancellationToken);

        var commitShare = ContributionMetrics.CommitSharePercent(
            commits, members.Select(m => m.StudentId).ToList());

        var declared = await db.ContributionDeclarations
            .AsNoTracking()
            .Where(c => c.TeamId == submission.TeamId && c.RoundId == submission.RoundId)
            .Select(c => new { c.StudentId, c.SharePercent })
            .ToListAsync(cancellationToken);

        var shares = members
            .Select(m =>
            {
                var declaredShare = declared
                    .Where(d => d.StudentId == m.StudentId)
                    .Select(d => (decimal?)d.SharePercent)
                    .FirstOrDefault();

                var actual = commitShare.TryGetValue(m.StudentId, out var value)
                    ? value
                    : (decimal?)null;

                return new DossierCommitShareDto(
                    m.StudentId,

                    // Chưa khai thì 0 ở cột "khai" — hồ sơ là bản in trước hội đồng, và một ô
                    // trống ở đây sẽ bị đọc nhầm thành "khai 0%". Cột `delta` mới là chỗ phân
                    // biệt: nó null khi thiếu một trong hai phía.
                    declaredShare ?? 0m,
                    actual,
                    declaredShare is not null && actual is not null ? declaredShare - actual : null);
            })
            .ToList();

        return new DossierIndustryDto(
            observations,
            ContributionMetrics.WeeklyCommitCounts(commits)
                .Select(w => new DossierCommitWeekDto(w.IsoWeek, w.WeekStart, w.CommitCount))
                .ToList(),
            shares,
            aiFindings,
            aiReason);
    }

    /// <summary>
    /// Phát hiện của lần chạy AI <c>Succeeded</c> gần nhất của bộ minh chứng (FR-AI-03), cùng lý
    /// do khi không có gì để hiện.
    /// </summary>
    /// <returns>
    /// <c>(findings, null)</c> khi đã có lần chạy thành công — danh sách có thể RỖNG, nghĩa là AI
    /// chạy xong và không nêu phát hiện nào. <c>(null, reason)</c> khi chưa có lần chạy nào thành
    /// công, và <c>reason</c> nói rõ vì sao (BR-34).
    /// </returns>
    /// <remarks>
    /// <para>
    /// <b>Bỏ phát hiện đã <c>Dismissed</c></b>: FR-AI-04 là bước người sàng lọc, và một phát hiện
    /// đã bị bác là kết luận "cái này không phải vấn đề". Đưa nó vào hồ sơ in cho hội đồng là
    /// dựng lại đúng cái nhiễu mà FR-AI-04 tồn tại để loại. Phát hiện <c>Open</c> vẫn vào, vì
    /// chưa sàng không có nghĩa là không đúng.
    /// </para>
    /// <para>
    /// Lấy lần chạy gần nhất theo <c>StartedAt</c> chứ không gộp nhiều lần chạy: hai lần chạy khác
    /// <c>PromptVersion</c> hoặc khác <c>CommitSha</c> cho hai bộ phát hiện không so được với
    /// nhau, và gộp lại thì hội đồng đọc một danh sách không ứng với bất kỳ lần chạy nào.
    /// </para>
    /// </remarks>
    private async Task<(IReadOnlyList<DossierAiFindingDto>? Findings, string? Reason)>
        BuildAiFindingsAsync(int submissionId, CancellationToken cancellationToken)
    {
        var latest = await db.AiAssessmentRuns
            .AsNoTracking()
            .Where(r => r.SubmissionId == submissionId)
            .OrderByDescending(r => r.StartedAt)
            .Select(r => new { r.Id, r.Status })
            .FirstOrDefaultAsync(cancellationToken);

        if (latest is null)
        {
            return (null, "Chưa có lần chạy AI nào cho bộ minh chứng này (FR-AI-01).");
        }

        if (latest.Status != AiRunStatuses.Succeeded)
        {
            // Lần chạy gần nhất chưa xong hoặc lỗi. Không lùi về lần chạy cũ hơn: hồ sơ phải nói
            // đúng tình trạng hiện tại, và một bộ phát hiện của lần chạy trước commit khác là
            // thông tin sai chứ không phải thông tin cũ.
            var succeededEarlier = await db.AiAssessmentRuns
                .AsNoTracking()
                .AnyAsync(
                    r => r.SubmissionId == submissionId && r.Status == AiRunStatuses.Succeeded,
                    cancellationToken);

            return (null, succeededEarlier
                ? $"Lần chạy AI gần nhất đang ở trạng thái {latest.Status}; kết quả của lần chạy "
                  + "trước đó không được dùng vì nó ứng với một commit khác (FR-AI-01)."
                : $"Lần chạy AI gần nhất ở trạng thái {latest.Status} nên chưa có phát hiện nào "
                  + "(FR-AI-01).");
        }

        var findings = await db.AiFindings
            .AsNoTracking()
            .Where(f => f.RunId == latest.Id && f.Status != AiFindingStatuses.Dismissed)
            .OrderBy(f => f.Sequence)
            .Select(f => new DossierAiFindingDto(f.FindingType, f.Severity, f.Title))
            .ToListAsync(cancellationToken);

        return (findings, null);
    }

    /// <summary>
    /// Ghép các lý do khác <c>null</c> thành một câu; <c>null</c> khi không còn lý do nào — để
    /// <c>unavailableReason</c> không bao giờ là một chuỗi rỗng vô nghĩa.
    /// </summary>
    private static string? JoinReasons(params string?[] reasons)
    {
        var parts = reasons.Where(r => !string.IsNullOrWhiteSpace(r)).ToList();

        return parts.Count == 0 ? null : string.Join(" ", parts);
    }
}

/// <summary>
/// Cầu nối tới phép đọc bảng đóng góp của FR-OBS-02, để hồ sơ minh chứng không dựng lại nó.
/// </summary>
/// <remarks>
/// Tồn tại vì <c>ContributionReader</c> là <c>internal</c> của namespace Commands và trả về cả bộ
/// (<c>ContributionSetDto</c>), trong khi hồ sơ chỉ cần phần dòng. Gọi lại cùng một phép đọc bảo
/// đảm hồ sơ và màn hình bảng đóng góp không bao giờ hiện hai danh sách khác nhau.
/// </remarks>
internal static class ContributionReaderBridge
{
    public static async Task<IReadOnlyList<ContributionRowDto>> ReadRowsAsync(
        IApplicationDbContext db,
        int roundId,
        int teamId,
        CancellationToken cancellationToken) =>
        (await Commands.ContributionReader.ReadAsync(db, roundId, teamId, cancellationToken)).Rows;
}
