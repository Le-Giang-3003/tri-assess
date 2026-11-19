namespace TriAssess.Domain.Analytics;

/// <summary>
/// Bốn quy tắc cảnh báo sớm trước mỗi mốc (FR-ANL-04).
/// </summary>
/// <remarks>
/// <para>
/// Phục vụ: FR-ANL-04 <i>(Should)</i> · Quy tắc: BR-08 (cảnh báo KHÔNG phải kết luận), NFR-21.
/// </para>
/// <para>
/// <b>Không một ngưỡng nào nằm trong file này</b> — mọi hàm nhận ngưỡng làm THAM SỐ. FR-ANL-04
/// liệt kê bốn quy tắc với những con số (<i>"dưới 20 use case cỡ trung"</i>) mà chính chúng là
/// ngưỡng của nhận định <c>B2</c>, <c>C4</c> và <c>TC2</c> trong khung đánh giá. Viết lại con số
/// ở đây sẽ tạo ra hai nguồn sự thật: PM sửa ngưỡng của khung mà cảnh báo vẫn nói theo con số cũ,
/// và nhóm nhận cảnh báo trái với điều kiện thật của mốc (NFR-21).
/// </para>
/// <para>
/// <b>Cảnh báo là THÔNG TIN, không phải phán định.</b> BR-08: công cụ chỉ cung cấp bằng chứng. Vì
/// vậy mỗi cảnh báo mang mã lý do, con số đo được và ngưỡng đã so — đủ để nhóm tự kiểm chứng và
/// phản biện, chứ không chỉ một câu "bạn có nguy cơ trượt".
/// </para>
/// </remarks>
public static class EarlyWarningRules
{
    /// <summary>
    /// Bốn cảnh báo, theo đúng thứ tự liệt kê ở FR-ANL-04.
    /// </summary>
    /// <remarks>
    /// Mã khoá ổn định (không phải câu tiếng Việt) vì cùng một cảnh báo xuất hiện ở ba chỗ —
    /// thư gửi GVHD, thư gửi nhóm và dashboard — nên ba chỗ phải nói về cùng một thứ bằng cùng
    /// một khoá; cùng lý do với <c>IndividualEligibilityReasons</c> của FR-OBS-09.
    /// </remarks>
    public static class Keys
    {
        /// <summary>Commit dồn vào một người — mâu thuẫn với bảng đóng góp đã khai.</summary>
        public const string CommitsConcentratedOnOnePerson = "commits_concentrated_on_one_person";

        /// <summary>Commit dồn vào những tuần cuối — nuôi <c>TC2</c>.</summary>
        public const string CommitsConcentratedInLastWeeks = "commits_concentrated_in_last_weeks";

        /// <summary>Chưa đủ use case cỡ trung đã hoàn thành — nuôi <c>B2</c>.</summary>
        public const string NotEnoughMediumUseCases = "not_enough_medium_use_cases";

        /// <summary>Tỉ lệ khai lệch tỉ lệ commit thật — nuôi <c>C4</c>, <c>R2-05</c>.</summary>
        public const string DeclaredShareGap = "declared_share_gap";

        public static readonly IReadOnlyList<string> All =
        [
            CommitsConcentratedOnOnePerson,
            CommitsConcentratedInLastWeeks,
            NotEnoughMediumUseCases,
            DeclaredShareGap,
        ];
    }

    /// <summary>
    /// Commit của nhóm dồn vào một người: tỉ lệ cao nhất trong
    /// <paramref name="commitSharePercentByStudent"/> vượt <paramref name="thresholdPercent"/>.
    /// </summary>
    /// <remarks>
    /// Chỉ cảnh báo khi nhóm có <b>từ hai thành viên trở lên</b>: một nhóm một người thì 100% là
    /// đúng, không phải dấu hiệu gì.
    /// </remarks>
    public static EarlyWarning? CommitsConcentratedOnOnePerson(
        IReadOnlyDictionary<int, decimal> commitSharePercentByStudent,
        decimal thresholdPercent)
    {
        if (commitSharePercentByStudent.Count < 2) return null;

        var top = commitSharePercentByStudent.MaxBy(p => p.Value);
        if (top.Value <= thresholdPercent) return null;

        return new EarlyWarning(
            Keys.CommitsConcentratedOnOnePerson,
            top.Value,
            thresholdPercent,
            top.Key);
    }

    /// <summary>
    /// Commit dồn vào những tuần cuối: <paramref name="concentrationPercent"/> vượt
    /// <paramref name="thresholdPercent"/>.
    /// </summary>
    public static EarlyWarning? CommitsConcentratedInLastWeeks(
        decimal? concentrationPercent,
        decimal thresholdPercent) =>
        concentrationPercent is { } value && value > thresholdPercent
            ? new EarlyWarning(Keys.CommitsConcentratedInLastWeeks, value, thresholdPercent)
            : null;

    /// <summary>
    /// Chưa đủ use case cỡ trung đã hoàn thành: <paramref name="mediumCompletedCount"/> dưới
    /// <paramref name="requiredCount"/> (ngưỡng của <c>B2</c>).
    /// </summary>
    /// <remarks>
    /// Đếm theo BR-33 — use case chỉ tính là hoàn thành khi demo ĐẠT — nên trước buổi demo đầu
    /// tiên con số này bằng 0 và cảnh báo luôn bật. Đó là có chủ ý: mục đích của FR-ANL-04 là
    /// nhắc nhóm trước mốc, không phải đánh giá nhóm.
    /// </remarks>
    public static EarlyWarning? NotEnoughMediumUseCases(int mediumCompletedCount, decimal requiredCount) =>
        mediumCompletedCount < requiredCount
            ? new EarlyWarning(Keys.NotEnoughMediumUseCases, mediumCompletedCount, requiredCount)
            : null;

    /// <summary>
    /// Chênh lệch lớn nhất giữa tỉ lệ KHAI và tỉ lệ commit THẬT vượt
    /// <paramref name="tolerancePercent"/> (dung sai của <c>C4</c> / <c>R2-05</c>).
    /// </summary>
    /// <remarks>
    /// So bằng giá trị TUYỆT ĐỐI: khai thấp hơn thực tế cũng là một chênh lệch cần hỏi, không chỉ
    /// khai cao hơn. Sinh viên chưa khai hoặc chưa ghép được commit thì bị bỏ qua thay vì tính
    /// chênh lệch bằng chính tỉ lệ khai — "chưa có dữ liệu" không phải "làm 0%" (BR-34).
    /// </remarks>
    public static EarlyWarning? DeclaredShareGap(
        IReadOnlyDictionary<int, decimal> declaredSharePercentByStudent,
        IReadOnlyDictionary<int, decimal> commitSharePercentByStudent,
        decimal tolerancePercent)
    {
        EarlyWarning? worst = null;

        foreach (var (studentId, declared) in declaredSharePercentByStudent)
        {
            if (!commitSharePercentByStudent.TryGetValue(studentId, out var actual)) continue;

            var gap = Math.Abs(declared - actual);

            if (gap <= tolerancePercent) continue;
            if (worst is not null && gap <= worst.Value) continue;

            worst = new EarlyWarning(Keys.DeclaredShareGap, gap, tolerancePercent, studentId);
        }

        return worst;
    }
}

/// <summary>
/// Một cảnh báo sớm: mã lý do, số đo được, ngưỡng đã so, và sinh viên liên quan nếu có
/// (FR-ANL-04).
/// </summary>
/// <remarks>
/// Mang cả <see cref="Value"/> và <see cref="Threshold"/> chứ không chỉ một câu chữ, vì BR-08:
/// người nhận cảnh báo phải kiểm chứng được nó. Một cảnh báo không nói nó so với cái gì thì
/// không khác một lời phán.
/// </remarks>
/// <param name="Key">Một giá trị của <see cref="EarlyWarningRules.Keys"/>.</param>
/// <param name="Value">Số đo được.</param>
/// <param name="Threshold">Ngưỡng lấy từ khung đánh giá (NFR-21), không phải hằng số trong code.</param>
/// <param name="StudentId">Sinh viên liên quan; <c>null</c> với cảnh báo cấp nhóm.</param>
public sealed record EarlyWarning(
    string Key,
    decimal Value,
    decimal Threshold,
    int? StudentId = null);
