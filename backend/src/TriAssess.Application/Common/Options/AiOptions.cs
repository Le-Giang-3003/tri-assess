namespace TriAssess.Application.Common.Options;

/// <summary>
/// Tham số vận hành của AI Assessment Service, bind từ section <c>Ai</c> của <c>appsettings</c>
/// (FR-AI-01, FR-AI-02, NFR-27).
/// </summary>
/// <remarks>
/// <para>
/// <b>Không có ngưỡng nghiệp vụ nào ở đây</b> (NFR-21) — mọi giá trị dưới đây là tham số HẠ TẦNG:
/// model nào, bao nhiêu token, timeout bao lâu. Ngưỡng đạt của nhận định vẫn ở
/// <c>ClaimSources.PassThreshold</c> và PM sửa qua API. Cùng ranh giới với
/// <see cref="AnalyticsOptions"/>.
/// </para>
/// <para>
/// <b>API key KHÔNG ở đây mà ở <c>Ai:ApiKey</c> của <c>appsettings.Development.json</c></b> (đã
/// trong <c>.gitignore</c>) hoặc kho bí mật của môi trường — NFR-08. Lớp này chỉ giữ những giá trị
/// commit được.
/// </para>
/// <para>
/// <b>Thiếu cả section <c>Ai</c> thì hệ thống vẫn chạy</b>: không có khoá thì nhà cung cấp coi như
/// không nối, và quan sát Industry AI là <i>Unavailable</i> thay vì một lỗi (BR-34). Đó là trạng
/// thái mặc định ở máy dev, và nó là trạng thái HỢP LỆ — cùng mẫu với <c>LoggingEmailSender</c>
/// của SCH.
/// </para>
/// </remarks>
public sealed class AiOptions
{
    /// <summary>Tên section trong <c>appsettings</c>.</summary>
    public const string SectionName = "Ai";

    /// <summary>
    /// Model của nhà cung cấp. Được LƯU vào từng lần chạy, nên đổi nó làm mọi run cũ không còn
    /// dùng lại được (<c>AiAssessmentRun.IsReusableFor</c>) — đúng như mong muốn, vì hai model cho
    /// hai kết quả không so sánh được.
    /// </summary>
    public string Model { get; set; } = "claude-sonnet-5-5";

    /// <summary>
    /// Hạn mức token của MỘT MỐC, cộng dồn mọi lần chạy — NFR-27 <i>"a milestone budget blocks
    /// new runs when exceeded"</i>.
    /// </summary>
    /// <remarks>
    /// Tính theo mốc chứ không theo nhóm hay theo kỳ, vì đó là đơn vị mà đặc tả đặt hạn mức: một
    /// mốc là một đợt chấm, và một nhóm chạy lại mười lần không được phép ăn hết phần của cả đợt.
    /// </remarks>
    public int RoundTokenBudget { get; set; } = 2_000_000;

    /// <summary>Chặn trên token của MỘT lần chạy, để một hồ sơ lớn không ăn hết hạn mức mốc.</summary>
    public int MaxTokensPerRun { get; set; } = 64_000;

    /// <summary>Timeout một lời gọi nhà cung cấp, giây — NFR-10 buộc mọi lời gọi ra ngoài có timeout.</summary>
    public int RequestTimeoutSeconds { get; set; } = 120;

    /// <summary>
    /// Giá ước tính mỗi triệu token đầu vào, USD — chỉ để hiện chi phí ước tính cho người vận
    /// hành, không dùng để chặn gì.
    /// </summary>
    public decimal InputCostPerMillionTokensUsd { get; set; } = 3m;

    /// <summary>Giá ước tính mỗi triệu token đầu ra, USD.</summary>
    public decimal OutputCostPerMillionTokensUsd { get; set; } = 15m;
}
