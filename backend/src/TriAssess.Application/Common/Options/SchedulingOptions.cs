using TriAssess.Application.Scheduling.Common;

namespace TriAssess.Application.Common.Options;

/// <summary>
/// SCH · Bộ trọng số mặc định của thuật toán xếp lịch (SRS §5.4), bind từ section <c>Scheduling</c>
/// (NFR-21). Chỉ là điểm khởi đầu khi PM không gửi trọng số; mỗi lần chạy vẫn lưu bộ đã dùng.
/// </summary>
public sealed class SchedulingOptions
{
    public const string SectionName = "Scheduling";

    public decimal WorkloadBalanceWeight { get; set; } = 1.0m;
    public decimal SlotFillWeight { get; set; } = 0.5m;
    public decimal ConsecutiveSlotWeight { get; set; } = 0.3m;
    public decimal ReviewDaySpreadWeight { get; set; } = 0.8m;
    public decimal RoomChangeWeight { get; set; } = 1.0m;
    public decimal SameBuildingWeight { get; set; } = 0.4m;

    public SchedulingParameters ToParameters() => new(
        WorkloadBalanceWeight, SlotFillWeight, ConsecutiveSlotWeight,
        ReviewDaySpreadWeight, RoomChangeWeight, SameBuildingWeight);
}
