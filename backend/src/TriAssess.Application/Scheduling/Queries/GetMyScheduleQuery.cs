using MediatR;
using Microsoft.EntityFrameworkCore;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Scheduling.Common;
using TriAssess.Domain.Academic;
using TriAssess.Domain.Scheduling;

namespace TriAssess.Application.Scheduling.Queries;

/// <summary>
/// FR-SCH-11 · Lịch của CHÍNH người gọi, kèm vai, giờ, phòng và hội đồng — <c>docs/api/sch.md</c>.
/// </summary>
/// <remarks>
/// <para>
/// MỘT endpoint cho cả giảng viên và sinh viên, không hai: người dùng chỉ hỏi <i>"tôi phải có mặt
/// ở đâu, lúc nào"</i>, và câu trả lời có cùng hình dạng cho cả hai. Field <c>role</c> nói họ có
/// mặt với vai gì.
/// </para>
/// <para>
/// <b>Lịch của người khác không đọc được qua đây</b> — không có tham số userId. Đó là cách rẻ nhất
/// để endpoint này không bao giờ rò dữ liệu (NFR-05).
/// </para>
/// </remarks>
/// <param name="RoundId">Lọc theo mốc; <c>null</c> = mọi mốc.</param>
/// <param name="IncludeCancelled">
/// Mặc định <c>false</c>. Lượt đã huỷ vẫn trả được khi <c>true</c>, để người dùng hiểu vì sao một
/// buổi họ từng thấy đã biến mất.
/// </param>
public sealed record GetMyScheduleQuery(
    int? RoundId = null,
    bool IncludeCancelled = false) : IRequest<IReadOnlyList<MyScheduleItemDto>>;

/// <summary>
/// FR-SCH-11 · Gộp hai nguồn — lượt mà người gọi ngồi hội đồng, và lượt của nhóm mà họ là thành
/// viên — rồi sắp theo thời gian.
/// </summary>
/// <remarks>
/// <para>Lỗi: (không có lỗi riêng; cần đăng nhập).</para>
/// <para>
/// Một người có thể xuất hiện ở cả hai nguồn trong một kỳ (giảng viên không là sinh viên, nhưng
/// truy vấn không giả định điều đó), nên kết quả được gộp theo <c>(reviewSessionId, role)</c>:
/// cùng một lượt với hai vai khác nhau là hai dòng có nghĩa.
/// </para>
/// </remarks>
public sealed class GetMyScheduleQueryHandler(IApplicationDbContext db, ICurrentUser currentUser)
    : IRequestHandler<GetMyScheduleQuery, IReadOnlyList<MyScheduleItemDto>>
{
    public async Task<IReadOnlyList<MyScheduleItemDto>> Handle(
        GetMyScheduleQuery request,
        CancellationToken cancellationToken)
    {
        var userId = currentUser.RequireUserId();

        var rows = await db.ReviewSessions
            .AsNoTracking()
            .Where(s => request.RoundId == null || s.RoundId == request.RoundId)
            .Where(s => request.IncludeCancelled || s.Status != ReviewSessionStatuses.Cancelled)
            .Where(s => s.CouncilSlot.Council.Members.Any(m => m.LecturerId == userId)
                || s.Team.Members.Any(m => m.StudentId == userId))
            .Select(s => new
            {
                s.Id,
                s.RoundId,
                RoundName = s.Round.Name,
                s.Round.MilestoneType,
                s.Round.TeamsPerCouncilSlot,
                CouncilId = s.CouncilSlot.CouncilId,
                CouncilCode = s.CouncilSlot.Council.Code,
                s.TeamId,
                ProjectCode = s.Team.ProjectCode,
                s.Position,
                s.Status,
                SlotStartAt = s.CouncilSlot.TimeSlot.StartAt,
                SlotEndAt = s.CouncilSlot.TimeSlot.EndAt,
                RoomCode = s.CouncilSlot.Room != null ? s.CouncilSlot.Room.Code : null,
                Building = s.CouncilSlot.Room != null ? s.CouncilSlot.Room.Building : null,
                s.CouncilSlot.MeetingUrl,
                CouncilRole = s.CouncilSlot.Council.Members
                    .Where(m => m.LecturerId == userId)
                    .Select(m => m.CouncilRole)
                    .FirstOrDefault(),
                IsTeamMember = s.Team.Members.Any(m => m.StudentId == userId),
                IsTeamLeader = s.Team.Members.Any(m => m.StudentId == userId && m.IsLeader),
                Members = s.CouncilSlot.Council.Members
                    .OrderBy(m => m.CouncilRole)
                    .Select(m => new CouncilMemberDto
                    {
                        LecturerId = m.LecturerId,
                        LecturerCode = m.Lecturer.LecturerCode,
                        FullName = m.Lecturer.User.FullName,
                        CouncilRole = m.CouncilRole,
                    })
                    .ToList(),
            })
            .ToListAsync(cancellationToken);

        var items = new List<MyScheduleItemDto>();

        foreach (var row in rows)
        {
            var duration = row.SlotEndAt - row.SlotStartAt;

            var startAt = ReviewScheduleMath.SessionStartAt(
                row.SlotStartAt, duration, row.Position, row.TeamsPerCouncilSlot);

            var endAt = startAt + ReviewScheduleMath.SessionDuration(duration, row.TeamsPerCouncilSlot);

            MyScheduleItemDto Build(string role, IReadOnlyList<CouncilMemberDto> members) => new()
            {
                RoundId = row.RoundId,
                RoundName = row.RoundName,
                MilestoneType = row.MilestoneType,
                Role = role,
                CouncilId = row.CouncilId,
                CouncilCode = row.CouncilCode,
                ReviewSessionId = row.Id,
                TeamId = row.TeamId,
                ProjectCode = row.ProjectCode,
                StartAt = startAt,
                EndAt = endAt,
                RoomCode = row.RoomCode,
                Building = row.Building,
                MeetingUrl = row.MeetingUrl,
                Status = row.Status,
                CouncilMembers = members,
            };

            if (row.CouncilRole is not null) items.Add(Build(row.CouncilRole, row.Members));

            if (row.IsTeamMember)
            {
                // Nhóm thấy ĐỦ thành viên hội đồng: FR-SCH-11 yêu cầu lịch kèm "hội đồng", và sau
                // khi lịch công bố thì thành phần hội đồng không còn là thông tin kín — nhóm cần
                // biết ai chấm mình để nêu xung đột lợi ích nếu có (BR-02).
                items.Add(Build(
                    row.IsTeamLeader ? ScheduleRoles.TeamLeader : ScheduleRoles.TeamMember,
                    row.Members));
            }
        }

        return items
            .OrderBy(i => i.StartAt)
            .ThenBy(i => i.ProjectCode)
            .ThenBy(i => i.Role)
            .ToList();
    }
}
