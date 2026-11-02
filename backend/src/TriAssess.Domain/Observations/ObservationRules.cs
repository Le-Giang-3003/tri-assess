namespace TriAssess.Domain.Observations;

/// <summary>
/// Chọn các use case mà hội đồng phải kiểm số transaction đã khai (FR-OBS-05).
/// </summary>
/// <remarks>
/// <para>
/// FR-OBS-05 nói hệ thống đề xuất <b>3 use case <c>Completed</c> ngẫu nhiên</b>. "Ngẫu nhiên" ở
/// đây phải hiểu là <i>nhóm không đoán trước được sẽ bị kiểm cái nào</i> — chứ KHÔNG phải mỗi lần
/// mở màn hình lại ra một bộ khác. Nếu danh sách đổi theo từng request thì hai phản biện của cùng
/// một buổi sẽ kiểm hai bộ khác nhau, và không ai giải thích được về sau là đã kiểm cái gì.
/// </para>
/// <para>
/// Vì vậy phép chọn là <b>tất định theo lượt review</b>: cùng một lượt và cùng một tập use case
/// luôn cho cùng một bộ ba, nhưng thứ tự được trộn bằng một hàm băm của
/// <c>(ReviewSessionId, UseCaseId)</c> nên không ai nhìn mã use case mà suy ra được. Hệ quả có lợi
/// thêm: dữ liệu nghiên cứu tái lập được, và bộ test không cần giả lập nguồn ngẫu nhiên.
/// </para>
/// <para>
/// Ở Domain vì đây là một phép tính thuần và <see cref="SampleSize"/> là con số của đặc tả, không
/// phải ngưỡng PM cấu hình theo kỳ — NFR-21 nhắm vào ngưỡng điểm, mức trần, giờ slot và trọng số.
/// </para>
/// </remarks>
public static class DemoTransactionCheck
{
    /// <summary>Số use case được chọn để kiểm transaction (FR-OBS-05).</summary>
    public const int SampleSize = 3;

    /// <summary>
    /// Bộ use case được chọn cho lượt <paramref name="reviewSessionId"/>. Ít hơn
    /// <see cref="SampleSize"/> use case <c>Completed</c> thì trả về hết những cái có.
    /// </summary>
    /// <param name="reviewSessionId">Hạt giống — cùng lượt thì cùng kết quả.</param>
    /// <param name="completedUseCaseIds">Use case nhóm khai đã hoàn thành.</param>
    public static IReadOnlyList<int> Select(
        int reviewSessionId,
        IEnumerable<int> completedUseCaseIds) =>
        completedUseCaseIds
            .Distinct()
            .OrderBy(id => Scramble(reviewSessionId, id))

            // Chốt hạ bằng chính Id: hai use case trùng giá trị băm vẫn phải ra một thứ tự cố định,
            // nếu không thì bộ ba đổi theo thứ tự dòng mà database trả về.
            .ThenBy(id => id)
            .Take(SampleSize)
            .ToList();

    /// <summary>
    /// Hàm trộn tất định — KHÔNG dùng <see cref="HashCode"/> vì .NET gieo nó lại mỗi lần chạy
    /// tiến trình, nên bộ ba sẽ đổi sau mỗi lần khởi động lại server.
    /// </summary>
    private static uint Scramble(int reviewSessionId, int useCaseId)
    {
        unchecked
        {
            var h = (uint)reviewSessionId * 2654435761u;
            h ^= (uint)useCaseId * 2246822519u;
            h ^= h >> 13;
            h *= 3266489917u;
            h ^= h >> 16;

            return h;
        }
    }
}

/// <summary>
/// Mã lý do khi một điều kiện cá nhân không đạt (FR-OBS-09, BR-39).
/// </summary>
/// <remarks>
/// BR-39 yêu cầu <i>"ghi mã lý do"</i> chứ không chỉ một câu tiếng Việt: cùng một lý do xuất hiện
/// ở ba chỗ — cảnh báo gửi GVHD, cảnh báo gửi sinh viên, và hồ sơ minh chứng của hội đồng — nên ba
/// chỗ đó phải nói về cùng một thứ bằng cùng một khoá, để sau này thống kê được.
/// </remarks>
public static class IndividualEligibilityReasons
{
    /// <summary>Có ít nhất một phần OGA dưới điểm sàn — nhận định <c>A3</c>.</summary>
    public const string OgaPartBelowFloor = "oga_part_below_floor";

    /// <summary>OGA hiện tại dưới mức yêu cầu — nhận định <c>S1</c>.</summary>
    public const string OgaAverageBelowThreshold = "oga_average_below_threshold";

    /// <summary>Tỉ lệ dự họp với GVHD dưới mức yêu cầu — nhận định <c>S2</c>, BR-37.</summary>
    public const string MeetingAttendanceBelowThreshold = "meeting_attendance_below_threshold";

    /// <summary>
    /// Chưa đủ dữ liệu để kết luận: chưa chấm phần OGA nào, hoặc GVHD chưa nhập tỉ lệ dự họp.
    /// </summary>
    /// <remarks>
    /// Mã riêng, không gộp vào ba mã trên: "chưa có dữ liệu" không phải "không đạt". Gộp lại sẽ
    /// làm sinh viên nhận cảnh báo trượt điều kiện chỉ vì GVHD chưa nhập xong (BR-34 cùng tinh thần).
    /// </remarks>
    public const string InsufficientData = "insufficient_data";

    public static readonly IReadOnlyList<string> All =
    [
        OgaPartBelowFloor,
        OgaAverageBelowThreshold,
        MeetingAttendanceBelowThreshold,
        InsufficientData,
    ];
}
