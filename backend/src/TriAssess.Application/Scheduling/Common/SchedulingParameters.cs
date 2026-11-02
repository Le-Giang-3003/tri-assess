using System.Text.Json;

namespace TriAssess.Application.Scheduling.Common;

/// <summary>
/// Trọng số của các MỤC TIÊU MỀM mà pha 1 tối ưu hoá (SRS §3.2.6.1) và của pha 2.
/// </summary>
/// <remarks>
/// <para>
/// Là tham số của lần chạy, không phải hằng số trong code (NFR-21): PM gửi lên bộ trọng số khác
/// nhau để có vài phương án rồi so sánh và chọn một (FR-SCH-06). Bộ đã dùng được lưu nguyên văn
/// vào <c>ScheduleRuns.Parameters</c>, nên một lần chạy cũ vẫn giải thích được về sau.
/// </para>
/// <para>
/// Ràng buộc CỨNG không có trọng số — chúng không đánh đổi được (SRS §3.2.6.1). Chỉ mục tiêu mềm
/// ở đây.
/// </para>
/// </remarks>
/// <param name="WorkloadBalanceWeight">Phạt độ lệch khối lượng giữa các giảng viên.</param>
/// <param name="SlotFillWeight">Phạt mỗi chỗ trống còn lại trong một council slot đã mở.</param>
/// <param name="ConsecutiveSlotWeight">Phạt mỗi khoảng trống giữa hai slot của một hội đồng trong ngày.</param>
/// <param name="ReviewDaySpreadWeight">Phạt mỗi ngày review thêm của một giảng viên.</param>
/// <param name="RoomChangeWeight">Pha 2: phạt mỗi lần hội đồng đổi phòng giữa hai slot liên tiếp.</param>
/// <param name="SameBuildingWeight">Pha 2: phạt khi hai slot liên tiếp của một hội đồng khác toà nhà.</param>
public sealed record SchedulingParameters(
    decimal WorkloadBalanceWeight = 1.0m,
    decimal SlotFillWeight = 0.5m,
    decimal ConsecutiveSlotWeight = 0.3m,
    decimal ReviewDaySpreadWeight = 0.8m,
    decimal RoomChangeWeight = 1.0m,
    decimal SameBuildingWeight = 0.4m)
{
    /// <summary>Bộ trọng số dùng khi PM không gửi gì — điểm khởi đầu, không phải giá trị cố định.</summary>
    public static SchedulingParameters Default { get; } = new();

    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = false };

    /// <summary>Dạng lưu vào <c>ScheduleRuns.Parameters</c>.</summary>
    public string ToJson() => JsonSerializer.Serialize(this, JsonOptions);
}
