using TriAssess.Application.Common.Options;
using TriAssess.Application.Scheduling.Commands;
using TriAssess.Application.Scheduling.Common;

namespace TriAssess.Api.Contracts;

// Hình dạng ĐẦU VÀO của module SCH — docs/api/sch.md. Chúng sống ở tầng Api vì chúng là hợp đồng
// HTTP; command của Application nhận kiểu riêng của nó (CLAUDE.md §2.3).

/// <summary>Body của <c>PUT /slot-templates</c>.</summary>
public sealed record ReplaceSlotTemplatesRequest
{
    /// <summary>Tối đa 5 khuôn (BR-10). Khuôn không gửi lên thì bị TẮT, không xoá.</summary>
    public IReadOnlyList<SlotTemplateRequest>? Slots { get; init; }
}

/// <summary>Một khuôn giờ trong ngày.</summary>
public sealed record SlotTemplateRequest
{
    /// <summary>1–5.</summary>
    public byte SlotNumber { get; init; }

    /// <summary><c>"HH:mm"</c> — giờ ĐỊA PHƯƠNG của cơ sở.</summary>
    public string? StartTime { get; init; }

    /// <summary><c>"HH:mm"</c>, phải sau <c>startTime</c>.</summary>
    public string? EndTime { get; init; }

    /// <summary>Để trống = <c>true</c>.</summary>
    public bool IsActive { get; init; } = true;
}

/// <summary>Body của <c>POST /rounds/{id}/time-slots</c>.</summary>
public sealed record GenerateTimeSlotsRequest
{
    /// <summary>Các ngày review, <c>yyyy-MM-dd</c>, giờ địa phương của cơ sở.</summary>
    public IReadOnlyList<DateOnly>? ReviewDates { get; init; }
}

/// <summary>
/// Body của <c>PUT /rounds/{id}/my-availability</c> và
/// <c>PUT /rounds/{id}/teams/{teamId}/availability</c>.
/// </summary>
public sealed record ReplaceAvailabilityRequest
{
    /// <summary>
    /// CẢ tập slot rảnh. Giảng viên: bao nhiêu cũng được, kể cả rỗng (BR-03). Nhóm: ĐÚNG
    /// <c>requiredSlotCount</c> slot (BR-04).
    /// </summary>
    public IReadOnlyList<int>? TimeSlotIds { get; init; }
}

/// <summary>Body của <c>POST /rooms</c>.</summary>
public sealed record CreateRoomRequest
{
    public string? Code { get; init; }
    public string? Building { get; init; }
}

/// <summary>Body của <c>PATCH /rooms/{id}</c>. Field <c>null</c> = KHÔNG ĐỔI.</summary>
public sealed record UpdateRoomRequest
{
    public string? Code { get; init; }
    public string? Building { get; init; }

    /// <summary><c>true</c> để GỠ toà nhà. Cần cờ riêng vì <c>null</c> đã mang nghĩa "không đổi".</summary>
    public bool ClearBuilding { get; init; }

    /// <summary><c>false</c> để VÔ HIỆU HOÁ phòng. Không có đường xoá (FR-SCH-08).</summary>
    public bool? IsActive { get; init; }
}

/// <summary>
/// Body của <c>POST /rounds/{id}/schedule-runs</c> và
/// <c>POST /rounds/{id}/room-assignment-runs</c>. Body rỗng = dùng bộ trọng số mặc định.
/// </summary>
public sealed record StartScheduleRunRequest
{
    /// <summary>Phạt độ lệch khối lượng giữa các giảng viên.</summary>
    public decimal? WorkloadBalanceWeight { get; init; }

    /// <summary>Phạt mỗi chỗ trống còn lại trong một council slot đã mở.</summary>
    public decimal? SlotFillWeight { get; init; }

    /// <summary>Phạt mỗi khoảng trống giữa hai slot của một hội đồng trong ngày.</summary>
    public decimal? ConsecutiveSlotWeight { get; init; }

    /// <summary>Phạt mỗi ngày review thêm của một giảng viên.</summary>
    public decimal? ReviewDaySpreadWeight { get; init; }

    /// <summary>Pha 2: phạt mỗi lần hội đồng đổi phòng giữa hai slot liên tiếp.</summary>
    public decimal? RoomChangeWeight { get; init; }

    /// <summary>Pha 2: phạt khi hai slot liên tiếp của một hội đồng khác toà nhà.</summary>
    public decimal? SameBuildingWeight { get; init; }
}

/// <summary>Body của <c>POST /rounds/{id}/councils</c>.</summary>
public sealed record CreateCouncilRequest
{
    /// <summary>Để trống = hệ thống sinh mã theo thứ tự mốc.</summary>
    public string? Code { get; init; }

    /// <summary>Số người mỗi vai phải khớp thành phần hội đồng của mốc (H9).</summary>
    public IReadOnlyList<CouncilMemberRequest>? Members { get; init; }

    /// <summary>Để trống = lập hội đồng trước, xếp nhóm sau.</summary>
    public IReadOnlyList<SlotAssignmentRequest>? Assignments { get; init; }
}

/// <summary>Một thành viên hội đồng.</summary>
public sealed record CouncilMemberRequest
{
    public int LecturerId { get; init; }

    /// <summary><c>Chair</c> · <c>Reviewer</c> · <c>Secretary</c>.</summary>
    public string? CouncilRole { get; init; }
}

/// <summary>Các nhóm được xếp vào một slot.</summary>
public sealed record SlotAssignmentRequest
{
    public int TimeSlotId { get; init; }

    /// <summary>Thứ tự trong danh sách LÀ vị trí trong slot (BR-11).</summary>
    public IReadOnlyList<int>? TeamIds { get; init; }
}

/// <summary>Body của <c>PATCH /councils/{id}</c>. Field <c>null</c> = KHÔNG ĐỔI.</summary>
public sealed record UpdateCouncilRequest
{
    public string? Code { get; init; }

    /// <summary>
    /// Thay CẢ tập thành viên — chỉ được khi hội đồng chưa có lượt review nào. Hội đồng đã có lượt
    /// thì dùng <c>PUT /councils/{id}/members/{lecturerId}</c> (FR-SCH-13).
    /// </summary>
    public IReadOnlyList<CouncilMemberRequest>? Members { get; init; }
}

/// <summary>Body của <c>PUT /councils/{id}/members/{lecturerId}</c>.</summary>
public sealed record ReplaceCouncilMemberRequest
{
    /// <summary>Người thay vào; giữ NGUYÊN vai của người bị thay ra.</summary>
    public int NewLecturerId { get; init; }

    /// <summary>BẮT BUỘC (FR-SCH-13).</summary>
    public string? Reason { get; init; }
}

/// <summary>Body của <c>PUT /review-sessions/{id}/slot</c>.</summary>
public sealed record MoveReviewSessionRequest
{
    public int CouncilId { get; init; }
    public int TimeSlotId { get; init; }
}

/// <summary>Body của <c>POST /review-sessions/{id}/cancel</c>.</summary>
public sealed record CancelReviewSessionRequest
{
    /// <summary>BẮT BUỘC (FR-SCH-12).</summary>
    public string? Reason { get; init; }
}

/// <summary>Body của <c>PUT /council-slots/{id}/room</c>.</summary>
public sealed record AssignCouncilSlotRoomRequest
{
    /// <summary>Phòng cần gán; để trống cùng <c>clearRoom = true</c> để bỏ phòng.</summary>
    public int? RoomId { get; init; }

    /// <summary><c>true</c> = bỏ phòng của council slot này.</summary>
    public bool ClearRoom { get; init; }

    public string? MeetingUrl { get; init; }

    /// <summary><c>true</c> = bỏ link họp.</summary>
    public bool ClearMeetingUrl { get; init; }
}

/// <summary>Query của <c>GET /me/schedule</c>.</summary>
public sealed record MyScheduleRequest
{
    /// <summary>Lọc theo mốc; để trống = mọi mốc.</summary>
    public int? RoundId { get; init; }

    /// <summary>Để trống = <c>false</c>: lượt đã huỷ không hiện.</summary>
    public bool IncludeCancelled { get; init; }
}

/// <summary>Query của <c>GET /rooms</c>.</summary>
public sealed record ListRoomsRequest
{
    /// <summary>Để trống = <c>false</c>: chỉ phòng đang hoạt động.</summary>
    public bool IncludeInactive { get; init; }
}

/// <summary>Query của <c>GET /rounds/{id}/schedule-runs</c>.</summary>
public sealed record ListScheduleRunsRequest
{
    /// <summary><c>TeamScheduling</c> · <c>RoomAssignment</c>; để trống = cả hai pha.</summary>
    public string? RunType { get; init; }
}

/// <summary>Chuyển hình dạng HTTP của module SCH sang đầu vào của command.</summary>
internal static class SchedulingRequestMapping
{
    public static IReadOnlyList<SlotTemplateInput> ToInputs(
        this IReadOnlyList<SlotTemplateRequest>? slots) =>
        slots?
            .Select(s => new SlotTemplateInput(
                s.SlotNumber, s.StartTime ?? string.Empty, s.EndTime ?? string.Empty, s.IsActive))
            .ToList() ?? [];

    public static IReadOnlyList<CouncilMemberInput> ToInputs(
        this IReadOnlyList<CouncilMemberRequest>? members) =>
        members?
            .Select(m => new CouncilMemberInput(m.LecturerId, m.CouncilRole ?? string.Empty))
            .ToList() ?? [];

    public static IReadOnlyList<SlotAssignmentInput> ToInputs(
        this IReadOnlyList<SlotAssignmentRequest>? assignments) =>
        assignments?
            .Select(a => new SlotAssignmentInput(a.TimeSlotId, a.TeamIds ?? []))
            .ToList() ?? [];

    /// <summary>
    /// Bộ trọng số: field nào bỏ trống thì lấy giá trị mặc định, nên client gửi một phần cũng được.
    /// </summary>
    public static SchedulingParameters ToParameters(
        this StartScheduleRunRequest? request, SchedulingOptions options)
    {
        var defaults = options.ToParameters();

        if (request is null) return defaults;

        return new SchedulingParameters(
            request.WorkloadBalanceWeight ?? defaults.WorkloadBalanceWeight,
            request.SlotFillWeight ?? defaults.SlotFillWeight,
            request.ConsecutiveSlotWeight ?? defaults.ConsecutiveSlotWeight,
            request.ReviewDaySpreadWeight ?? defaults.ReviewDaySpreadWeight,
            request.RoomChangeWeight ?? defaults.RoomChangeWeight,
            request.SameBuildingWeight ?? defaults.SameBuildingWeight);
    }
}
