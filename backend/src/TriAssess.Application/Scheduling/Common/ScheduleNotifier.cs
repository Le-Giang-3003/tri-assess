using Microsoft.EntityFrameworkCore;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Reporting.Common;
using TriAssess.Domain.Academic;
using TriAssess.Domain.Scheduling;
using TriAssess.Domain.SystemConfig;

namespace TriAssess.Application.Scheduling.Common;

/// <summary>
/// Gửi thông báo lịch review — FR-SCH-10 (công bố), FR-SCH-12 (xếp lại / huỷ), FR-SCH-13 (thay
/// người).
/// </summary>
/// <remarks>
/// <para>
/// MỘT service cho cả ba, vì cả ba trả lời cùng một câu hỏi khó: <i>ai là "mọi người liên quan"
/// của một lượt review</i> — mọi thành viên hội đồng VÀ mọi thành viên nhóm. Tính danh sách đó ở
/// ba chỗ là ba cơ hội để quên một nửa.
/// </para>
/// <para>
/// <b>Gửi SAU khi đã lưu, không trong transaction</b> (CLAUDE.md §2.5): email là dịch vụ ngoài, và
/// giữ khoá dòng trong lúc chờ nó là cách làm nghẽn cả đường ghi. Đánh đổi: thư có thể không tới
/// trong khi lịch đã đổi — chấp nhận được vì lịch luôn đọc lại được ở <c>GET /me/schedule</c>, và
/// nguồn sự thật là database chứ không phải hộp thư.
/// </para>
/// <para>
/// <see cref="IEmailSender"/> gửi thật khi đã khai <c>Email:SmtpHost</c>. Thông báo TRONG ỨNG DỤNG
/// (FR-RPT-04) dùng chính danh sách người nhận này, qua <see cref="NotificationWriter"/> — nó là
/// đường thứ hai để người dùng biết khi một đợt SMTP chết.
/// </para>
/// </remarks>
public sealed class ScheduleNotifier(
    IApplicationDbContext db,
    IEmailSender emailSender,
    NotificationWriter notifications)
{
    /// <summary>
    /// FR-SCH-10 · Thông báo CẢ lịch của một mốc. Trả về số giảng viên và số sinh viên đã gửi, để
    /// PM đối chiếu với tiêu chí <i>"mọi thành viên hội đồng và mọi thành viên nhóm"</i>.
    /// </summary>
    public async Task<(int Lecturers, int Students)> NotifyRoundPublishedAsync(
        AssessmentRound round,
        CancellationToken cancellationToken)
    {
        var recipients = await LoadRecipientsAsync(
            s => s.RoundId == round.Id && s.Status != ReviewSessionStatuses.Cancelled,
            round.TeamsPerCouncilSlot,
            cancellationToken);

        foreach (var recipient in recipients)
        {
            await emailSender.SendReviewScheduleAsync(
                recipient.Email,
                recipient.FullName,
                round.Name,
                recipient.ProjectCode,
                recipient.Role,
                recipient.StartAt,
                recipient.RoomCode,
                changeNote: null,
                cancellationToken);
        }

        // FR-RPT-04 · Thông báo trong ứng dụng, cùng người nhận với thư.
        await notifications.WriteAsync(
            recipients.Select(r => r.UserId),
            NotificationTypes.SchedulePublished,
            $"Lịch của mốc {round.Name} đã được công bố",
            "Xem giờ, phòng và hội đồng của lượt review của bạn.",
            "/me/schedule",
            cancellationToken);

        return (
            recipients.Count(r => r.IsLecturer),
            recipients.Count(r => !r.IsLecturer));
    }

    /// <summary>FR-SCH-12 · Thông báo một lượt bị xếp lại hoặc bị huỷ. Trả về số người đã gửi.</summary>
    /// <param name="notificationType">
    /// <c>SessionRescheduled</c> hoặc <c>SessionCancelled</c> — hai sự kiện riêng của FR-RPT-04. Thư
    /// dùng chung một mẫu nên <paramref name="changeNote"/> đủ cho email, nhưng thông báo trong ứng
    /// dụng cần <c>type</c> khác nhau: frontend chọn icon theo nó, và một lượt bị huỷ không được
    /// hiện như một lượt bị đổi giờ.
    /// </param>
    public async Task<int> NotifySessionChangedAsync(
        int reviewSessionId,
        string changeNote,
        string notificationType,
        CancellationToken cancellationToken)
    {
        var round = await db.ReviewSessions
            .Where(s => s.Id == reviewSessionId)
            .Select(s => new { s.Round.Name, s.Round.TeamsPerCouncilSlot })
            .FirstOrDefaultAsync(cancellationToken);

        if (round is null) return 0;

        var recipients = await LoadRecipientsAsync(
            s => s.Id == reviewSessionId, round.TeamsPerCouncilSlot, cancellationToken);

        foreach (var recipient in recipients)
        {
            await emailSender.SendReviewScheduleAsync(
                recipient.Email,
                recipient.FullName,
                round.Name,
                recipient.ProjectCode,
                recipient.Role,
                recipient.StartAt,
                recipient.RoomCode,
                changeNote,
                cancellationToken);
        }

        await notifications.WriteAsync(
            recipients.Select(r => r.UserId),
            notificationType,
            $"Lượt review của mốc {round.Name} đã thay đổi",
            changeNote,
            "/me/schedule",
            cancellationToken);

        return recipients.Count;
    }

    /// <summary>
    /// FR-SCH-12 · Thành viên hội đồng đang giữ một lượt. Gọi TRƯỚC khi dời: sau khi lưu, lượt đã trỏ
    /// sang hội đồng mới và không còn đường nào biết ai từng giữ nó.
    /// </summary>
    public async Task<IReadOnlyList<ScheduleRecipient>> LoadCouncilOfSessionAsync(
        int reviewSessionId,
        int teamsPerCouncilSlot,
        CancellationToken cancellationToken) =>
        (await LoadRecipientsAsync(s => s.Id == reviewSessionId, teamsPerCouncilSlot, cancellationToken))
            .Where(r => r.IsLecturer)
            .ToList();

    /// <summary>
    /// FR-SCH-12 · Báo cho người KHÔNG còn giữ lượt sau khi lượt chuyển sang hội đồng khác. Người có
    /// mặt ở cả hai hội đồng đã nhận thông báo đổi lịch nên bị loại ở đây. Trả về số người đã gửi.
    /// </summary>
    public async Task<int> NotifyReleasedCouncilAsync(
        IReadOnlyList<ScheduleRecipient> previousCouncil,
        int reviewSessionId,
        string roundName,
        CancellationToken cancellationToken)
    {
        var currentIds = await db.ReviewSessions
            .Where(s => s.Id == reviewSessionId)
            .Join(
                db.CouncilMembers,
                session => session.CouncilSlot.CouncilId,
                member => member.CouncilId,
                (_, member) => member.LecturerId)
            .ToListAsync(cancellationToken);

        var released = previousCouncil.Where(r => !currentIds.Contains(r.UserId)).ToList();
        if (released.Count == 0) return 0;

        const string changeNote = "Lượt này đã chuyển sang hội đồng khác; bạn không còn tham gia lượt này.";

        foreach (var recipient in released)
        {
            await emailSender.SendReviewScheduleAsync(
                recipient.Email,
                recipient.FullName,
                roundName,
                recipient.ProjectCode,
                recipient.Role,
                recipient.StartAt,
                recipient.RoomCode,
                changeNote,
                cancellationToken);
        }

        await notifications.WriteAsync(
            released.Select(r => r.UserId),
            NotificationTypes.SessionRescheduled,
            $"Lượt review nhóm {released[0].ProjectCode} của mốc {roundName} đã chuyển hội đồng",
            changeNote,
            "/me/schedule",
            cancellationToken);

        return released.Count;
    }

    /// <summary>
    /// FR-SCH-13 · Thông báo cho người cũ, người mới VÀ các nhóm liên quan.
    /// </summary>
    /// <remarks>
    /// Ba phía đều phải biết: người bị thay ra để không tới buổi, người thay vào để tới, và nhóm
    /// để không bị bất ngờ vì gặp một hội đồng khác với thứ họ đã được thông báo.
    /// </remarks>
    public async Task<int> NotifyMemberReplacedAsync(
        int councilId,
        int previousLecturerId,
        int newLecturerId,
        string councilRole,
        string reason,
        CancellationToken cancellationToken)
    {
        var council = await db.Councils
            .Where(c => c.Id == councilId)
            .Select(c => new { c.Code, RoundName = c.Round.Name })
            .FirstOrDefaultAsync(cancellationToken);

        if (council is null) return 0;

        var lecturers = await db.Users
            .Where(u => u.Id == previousLecturerId || u.Id == newLecturerId)
            .Select(u => new { u.Id, u.Email, u.FullName })
            .ToListAsync(cancellationToken);

        var students = await db.ReviewSessions
            .Where(s => s.CouncilSlot.CouncilId == councilId
                && s.Status != ReviewSessionStatuses.Cancelled)
            .SelectMany(s => s.Team.Members.Select(m => new
            {
                m.Student.User.Id,
                m.Student.User.Email,
                m.Student.User.FullName,
            }))
            .ToListAsync(cancellationToken);

        foreach (var person in lecturers)
        {
            await emailSender.SendCouncilMemberReplacedAsync(
                person.Email, person.FullName, council.RoundName, council.Code,
                councilRole, reason, cancellationToken);
        }

        foreach (var person in students.DistinctBy(s => s.Email))
        {
            await emailSender.SendCouncilMemberReplacedAsync(
                person.Email, person.FullName, council.RoundName, council.Code,
                councilRole, reason, cancellationToken);
        }

        await notifications.WriteAsync(
            lecturers.Select(l => l.Id).Concat(students.Select(s => s.Id)),
            NotificationTypes.CouncilMemberReplaced,
            $"Hội đồng {council.Code} của mốc {council.RoundName} đã thay thành viên",
            $"Vai {councilRole}. Lý do: {reason}",
            "/me/schedule",
            cancellationToken);

        return lecturers.Count + students.DistinctBy(s => s.Email).Count();
    }

    /// <summary>
    /// Mọi người liên quan tới các lượt thoả <paramref name="sessionFilter"/>: thành viên hội đồng
    /// (kèm vai) và thành viên nhóm (kèm <c>TeamLeader</c> / <c>TeamMember</c>).
    /// </summary>
    private async Task<List<ScheduleRecipient>> LoadRecipientsAsync(
        System.Linq.Expressions.Expression<Func<ReviewSession, bool>> sessionFilter,
        int teamsPerCouncilSlot,
        CancellationToken cancellationToken)
    {
        var sessions = await db.ReviewSessions
            .Where(sessionFilter)
            .Select(s => new
            {
                s.Id,
                s.Position,
                ProjectCode = s.Team.ProjectCode,
                SlotStartAt = s.CouncilSlot.TimeSlot.StartAt,
                SlotEndAt = s.CouncilSlot.TimeSlot.EndAt,
                RoomCode = s.CouncilSlot.Room != null ? s.CouncilSlot.Room.Code : null,
                Members = s.CouncilSlot.Council.Members
                    .Select(m => new
                    {
                        m.Lecturer.User.Id,
                        m.Lecturer.User.Email,
                        m.Lecturer.User.FullName,
                        m.CouncilRole,
                    })
                    .ToList(),
                Students = s.Team.Members
                    .Select(m => new
                    {
                        m.Student.User.Id,
                        m.Student.User.Email,
                        m.Student.User.FullName,
                        m.IsLeader,
                    })
                    .ToList(),
            })
            .ToListAsync(cancellationToken);

        var recipients = new List<ScheduleRecipient>();

        foreach (var session in sessions)
        {
            var startAt = ReviewScheduleMath.SessionStartAt(
                session.SlotStartAt,
                session.SlotEndAt - session.SlotStartAt,
                session.Position,
                teamsPerCouncilSlot);

            recipients.AddRange(session.Members.Select(m => new ScheduleRecipient(
                m.Id, m.Email, m.FullName, session.ProjectCode, m.CouncilRole, startAt, session.RoomCode, true)));

            recipients.AddRange(session.Students.Select(m => new ScheduleRecipient(
                m.Id,
                m.Email,
                m.FullName,
                session.ProjectCode,
                m.IsLeader ? ScheduleRoles.TeamLeader : ScheduleRoles.TeamMember,
                startAt,
                session.RoomCode,
                false)));
        }

        return recipients;
    }
}

/// <summary>
/// Vai của một người trong một lượt review, như <c>GET /me/schedule</c> và thư thông báo dùng.
/// </summary>
/// <remarks>
/// Ba vai hội đồng lấy từ <see cref="CouncilRoles"/>; hai vai của nhóm khai ở đây vì chúng không
/// phải vai hội đồng — một sinh viên không "ngồi hội đồng", họ được chấm.
/// </remarks>
public static class ScheduleRoles
{
    public const string TeamLeader = "TeamLeader";
    public const string TeamMember = "TeamMember";
}

/// <summary>Một người nhận thư lịch, kèm vai và giờ của lượt.</summary>
public sealed record ScheduleRecipient(
    int UserId,
    string Email,
    string FullName,
    string ProjectCode,
    string Role,
    DateTime StartAt,
    string? RoomCode,
    bool IsLecturer);
