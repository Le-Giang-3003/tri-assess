using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Reporting.Common;
using TriAssess.Domain.Identity;
using TriAssess.Domain.Scheduling;
using TriAssess.Domain.SystemConfig;
using TriAssess.Domain.Triangulation;

namespace TriAssess.Application.Triangulation.Common;

/// <summary>
/// Chỗ DUY NHẤT biết <i>ai cần được thông báo về một quyết định</i> — FR-TRI-09, FR-TRI-10,
/// FR-TRI-14.
/// </summary>
/// <remarks>
/// <para>
/// Phục vụ: FR-TRI-09, FR-TRI-10, FR-TRI-14 · Quy tắc: BR-23 (chỉ gửi sau khi công bố) · BR-29
/// (cảnh báo PM khi công bố muộn) · BR-30 · NFR-10.
/// </para>
/// <para>
/// Cùng lý do tồn tại với <c>ScheduleNotifier</c> của SCH: danh sách người nhận của một mốc là một
/// phép nối nhiều bảng (nhóm → thành viên → tài khoản, hội đồng → giảng viên), và ba function cần
/// đúng danh sách đó. Viết lại ở từng chỗ là bảo đảm một function sẽ bỏ sót một nhóm người.
/// </para>
/// <para>
/// <b>Lỗi gửi thư KHÔNG ném.</b> Công bố một quyết định không được bị chặn vì SMTP chết (cùng đánh
/// đổi với <c>ScheduleNotifier</c>): thông báo trong ứng dụng là đường thứ hai, và nó thuộc
/// FR-RPT-04. Mọi lỗi được ghi ở mức <c>Error</c> để người vận hành thấy.
/// </para>
/// </remarks>
public sealed class DecisionNotifier(
    IApplicationDbContext db,
    IEmailSender emailSender,
    NotificationWriter notifications,
    ILogger<DecisionNotifier> logger)
{
    /// <summary>Route của FRONTEND (không phải `GET /me/results` của API).</summary>
    private const string TeamResultsPath = "/team/results";

    /// <summary>
    /// FR-TRI-09 · Thông báo công bố quyết định cho MỌI thành viên nhóm, và cảnh báo PM nếu muộn
    /// (BR-29).
    /// </summary>
    /// <returns>Số thư đã gửi thành công.</returns>
    public async Task<int> NotifyDecisionPublishedAsync(
        MilestoneDecision decision,
        CancellationToken cancellationToken)
    {
        var context = await ReadContextAsync(decision, cancellationToken);
        var sent = 0;

        foreach (var member in context.TeamMembers)
        {
            sent += await TrySendAsync(
                () => emailSender.SendDecisionPublishedAsync(
                    member.Email,
                    member.FullName,
                    context.RoundName,
                    context.ProjectCode,
                    decision.FinalOutcome,
                    decision.RevisionDueAt,
                    cancellationToken),
                member.Email);
        }

        // BR-29 · Cảnh báo chỉ gửi khi THỰC SỰ muộn; `PublishedLate` đã được command công bố tính
        // từ hạn của mốc, nên ở đây không tính lại.
        if (decision.PublishedLate)
        {
            var overdueHours = decision.SubmittedForApprovalAt is { } submittedAt
                && decision.PublishedAt is { } publishedAt
                    ? (publishedAt - submittedAt).TotalHours
                    : 0d;

            foreach (var manager in context.ProgramManagers)
            {
                sent += await TrySendAsync(
                    () => emailSender.SendDecisionPublicationOverdueAsync(
                        manager.Email,
                        manager.FullName,
                        context.RoundName,
                        context.ProjectCode,
                        context.DecisionPublishHours,
                        overdueHours,
                        cancellationToken),
                    manager.Email);
            }
        }

        // FR-RPT-04 · Chỉ THÀNH VIÊN NHÓM, không gửi hội đồng: thông báo này dẫn tới màn kết quả
        // của sinh viên. Hội đồng đã biết — chính họ vừa chốt.
        var outcome = decision.FinalOutcome is { } finalOutcome
            ? $"Kết luận: {finalOutcome}."
            : "Mốc này không ra kết luận đạt / không đạt.";
        await notifications.WriteAsync(
            context.TeamMembers.Select(m => m.UserId),
            NotificationTypes.DecisionPublished,
            $"Kết quả mốc {context.RoundName} đã được công bố",
            decision.RevisionDueAt is { } dueAt ? $"{outcome} Hạn sửa: {dueAt:yyyy-MM-dd}." : outcome,
            TeamResultsPath,
            cancellationToken);

        return sent;
    }

    /// <summary>
    /// FR-TRI-10 · Thông báo kết quả theo dõi hạn sửa cho nhóm VÀ hội đồng.
    /// </summary>
    /// <remarks>
    /// Hội đồng cũng nhận, không chỉ nhóm: FR-TRI-10 nói rõ <i>"the team and council are
    /// notified"</i> — một kết luận vừa bị hạ xuống <c>Redo</c> là thứ người đã ký quyết định phải
    /// biết.
    /// </remarks>
    /// <returns>Số thư đã gửi thành công.</returns>
    public async Task<int> NotifyRevisionFollowUpAsync(
        MilestoneDecision decision,
        IReadOnlyCollection<string> pendingItemCodes,
        CancellationToken cancellationToken)
    {
        var context = await ReadContextAsync(decision, cancellationToken);
        var recipients = context.TeamMembers.Concat(context.CouncilMembers).ToList();
        var sent = 0;

        foreach (var recipient in recipients)
        {
            sent += await TrySendAsync(
                () => emailSender.SendRevisionFollowUpAsync(
                    recipient.Email,
                    recipient.FullName,
                    context.RoundName,
                    context.ProjectCode,
                    decision.FollowUpResult ?? RevisionFollowUpResults.Failed,
                    decision.EffectiveOutcome,
                    pendingItemCodes,
                    cancellationToken),
                recipient.Email);
        }

        // FR-RPT-04 · Cả nhóm VÀ hội đồng, khác lúc công bố: kết quả theo dõi có thể hạ kết luận
        // xuống Redo (FR-TRI-12), nên hội đồng đã chấm cần biết hạng mục nào vẫn chưa xong.
        await NotifyTeamAndOthersAsync(
            context.TeamMembers,
            context.CouncilMembers,
            NotificationTypes.RevisionFollowUp,
            $"Kết quả theo dõi sau sửa — mốc {context.RoundName}",
            pendingItemCodes.Count == 0
                ? $"Kết quả: {decision.FollowUpResult}. Không còn mục bắt buộc nào chờ."
                : $"Kết quả: {decision.FollowUpResult}. Còn chờ: {string.Join(", ", pendingItemCodes)}.",
            cancellationToken);

        return sent;
    }

    /// <summary>
    /// FR-TRI-14 · Thông báo chuyển hạng mục sang Council 2 cho nhóm và GVHD.
    /// </summary>
    /// <returns>Số thư đã gửi thành công.</returns>
    public async Task<int> NotifyCarryOverTransferredAsync(
        int teamId,
        int targetRoundId,
        IReadOnlyCollection<string> itemCodes,
        CancellationToken cancellationToken)
    {
        var targetRoundName = await db.AssessmentRounds
            .AsNoTracking()
            .Where(r => r.Id == targetRoundId)
            .Select(r => r.Name)
            .FirstAsync(cancellationToken);

        var projectCode = await db.Teams
            .AsNoTracking()
            .Where(t => t.Id == teamId)
            .Select(t => t.ProjectCode)
            .FirstAsync(cancellationToken);

        var members = await ReadTeamMembersAsync(teamId, cancellationToken);
        var supervisors = await ReadSupervisorsAsync(teamId, cancellationToken);
        var recipients = members.Concat(supervisors).ToList();

        var sent = 0;

        foreach (var recipient in recipients)
        {
            sent += await TrySendAsync(
                () => emailSender.SendCarryOverTransferredAsync(
                    recipient.Email,
                    recipient.FullName,
                    targetRoundName,
                    projectCode,
                    itemCodes,
                    cancellationToken),
                recipient.Email);
        }

        await NotifyTeamAndOthersAsync(
            members,
            supervisors,
            NotificationTypes.CarriedOverToCouncil2,
            $"Hạng mục đã được chuyển sang {targetRoundName}",
            $"Nhóm {projectCode}. Hạng mục: {string.Join(", ", itemCodes)}.",
            cancellationToken);

        return sent;
    }

    /// <summary>
    /// Ghi thông báo cho nhóm kèm link màn kết quả; người khác (hội đồng, GVHD) không mở được màn
    /// đó nên nhận cùng nội dung nhưng không có link.
    /// </summary>
    private async Task NotifyTeamAndOthersAsync(
        IEnumerable<NotificationRecipient> team,
        IEnumerable<NotificationRecipient> others,
        string type,
        string title,
        string body,
        CancellationToken cancellationToken)
    {
        await notifications.WriteAsync(
            team.Select(r => r.UserId), type, title, body, TeamResultsPath, cancellationToken);
        await notifications.WriteAsync(
            others.Select(r => r.UserId), type, title, body, null, cancellationToken);
    }

    /// <summary>
    /// Gửi một thư, bắt mọi lỗi và ghi log — xem đánh đổi ở ghi chú của lớp.
    /// </summary>
    private async Task<int> TrySendAsync(Func<Task> send, string email)
    {
        try
        {
            await send();

            return 1;
        }
        catch (Exception ex)
        {
            // ACID tradeoff: lỗi gửi thư KHÔNG làm thao tác nghiệp vụ thất bại — đổi lấy việc một
            // đợt SMTP chết không chặn việc công bố quyết định. Phần bù: FR-RPT-04 (thông báo
            // trong ứng dụng) là đường thứ hai để người dùng biết.
            logger.LogError(ex, "Không gửi được thư quyết định tới {Email}.", email);

            return 0;
        }
    }

    /// <summary>Mọi thứ cần để soạn thư cho một quyết định: tên mốc, mã nhóm, người nhận.</summary>
    private async Task<DecisionNotificationContext> ReadContextAsync(
        MilestoneDecision decision,
        CancellationToken cancellationToken)
    {
        var round = await db.AssessmentRounds
            .AsNoTracking()
            .Where(r => r.Id == decision.RoundId)
            .Select(r => new { r.Name, r.DecisionPublishHours })
            .FirstAsync(cancellationToken);

        var projectCode = await db.Teams
            .AsNoTracking()
            .Where(t => t.Id == decision.TeamId)
            .Select(t => t.ProjectCode)
            .FirstAsync(cancellationToken);

        return new DecisionNotificationContext
        {
            RoundName = round.Name,
            DecisionPublishHours = round.DecisionPublishHours,
            ProjectCode = projectCode,
            TeamMembers = await ReadTeamMembersAsync(decision.TeamId, cancellationToken),
            CouncilMembers = await ReadCouncilMembersAsync(
                decision.TeamId, decision.RoundId, cancellationToken),
            ProgramManagers = await ReadProgramManagersAsync(cancellationToken),
        };
    }

    private async Task<IReadOnlyList<NotificationRecipient>> ReadTeamMembersAsync(
        int teamId,
        CancellationToken cancellationToken) =>
        await db.TeamMembers
            .AsNoTracking()
            .Where(m => m.TeamId == teamId && m.Student.User.IsActive)
            .Select(m => new NotificationRecipient(
                m.Student.User.Id, m.Student.User.Email, m.Student.User.FullName))
            .ToListAsync(cancellationToken);

    private async Task<IReadOnlyList<NotificationRecipient>> ReadSupervisorsAsync(
        int teamId,
        CancellationToken cancellationToken) =>
        await db.TeamSupervisors
            .AsNoTracking()
            .Where(s => s.TeamId == teamId && s.Lecturer.User.IsActive)
            .Select(s => new NotificationRecipient(
                s.Lecturer.User.Id, s.Lecturer.User.Email, s.Lecturer.User.FullName))
            .ToListAsync(cancellationToken);

    /// <summary>Thành viên hội đồng của lượt chấm nhóm này ở mốc này.</summary>
    private async Task<IReadOnlyList<NotificationRecipient>> ReadCouncilMembersAsync(
        int teamId,
        int roundId,
        CancellationToken cancellationToken) =>
        // JOIN tường minh chứ không SelectMany qua navigation: SQLite không hỗ trợ APPLY.
        await db.ReviewSessions
            .AsNoTracking()
            .Where(s => s.TeamId == teamId
                && s.RoundId == roundId
                && s.Status != ReviewSessionStatuses.Cancelled)
            .Join(
                db.CouncilMembers,
                session => session.CouncilSlot.CouncilId,
                member => member.CouncilId,
                (_, member) => new NotificationRecipient(
                    member.Lecturer.User.Id, member.Lecturer.User.Email, member.Lecturer.User.FullName))
            .Distinct()
            .ToListAsync(cancellationToken);

    /// <summary>Program Manager đang hoạt động — người nhận cảnh báo của BR-29.</summary>
    private async Task<IReadOnlyList<NotificationRecipient>> ReadProgramManagersAsync(
        CancellationToken cancellationToken) =>
        await db.UserRoles
            .AsNoTracking()
            .Where(r => r.RoleId == RoleNames.Ids.ProgramManager && r.User.IsActive)
            .Select(r => new NotificationRecipient(r.User.Id, r.User.Email, r.User.FullName))
            .ToListAsync(cancellationToken);
}

/// <summary>Người nhận một thư của module TRI.</summary>
/// <param name="UserId">Id tài khoản — người nhận thông báo trong ứng dụng (FR-RPT-04).</param>
/// <param name="Email">Địa chỉ nhận.</param>
/// <param name="FullName">Họ tên, dùng trong lời chào.</param>
public sealed record NotificationRecipient(int UserId, string Email, string FullName);

/// <summary>Ngữ cảnh soạn thư cho một quyết định.</summary>
internal sealed record DecisionNotificationContext
{
    public required string RoundName { get; init; }

    /// <summary>Hạn công bố của mốc, theo giờ (BR-29).</summary>
    public required int DecisionPublishHours { get; init; }

    public required string ProjectCode { get; init; }

    public IReadOnlyList<NotificationRecipient> TeamMembers { get; init; } = [];

    public IReadOnlyList<NotificationRecipient> CouncilMembers { get; init; } = [];

    public IReadOnlyList<NotificationRecipient> ProgramManagers { get; init; } = [];
}
