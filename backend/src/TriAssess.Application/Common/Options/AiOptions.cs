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
    /// Địa chỉ gốc của API tương thích Anthropic (<c>POST /v1/messages</c>). Đổi khi đi qua một
    /// cổng trung gian (proxy/router) thay vì gọi thẳng nhà cung cấp.
    /// </summary>
    public string BaseUrl { get; set; } = "https://api.anthropic.com/";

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
    /// Số lần THỬ LẠI tối đa khi nhà cung cấp trả 429 hoặc 5xx tạm thời (0 = không thử lại).
    /// </summary>
    /// <remarks>
    /// Chỉ thử lại lỗi mà chờ thì hết; lỗi 4xx khác (sai khoá, sai request) thử lại cũng vô ích. Mỗi
    /// lần thử lại tính thêm vào thời gian chạy, nên tổng chờ tối đa còn bị chặn bởi
    /// <see cref="RetryMaxDelaySeconds"/>.
    /// </remarks>
    public int MaxRetries { get; set; } = 2;

    /// <summary>Thời gian chờ trước lần thử lại đầu, giây; gấp đôi sau mỗi lần.</summary>
    public int RetryBaseDelaySeconds { get; set; } = 5;

    /// <summary>Chặn trên một lần chờ, giây — kể cả khi nhà cung cấp đòi <c>Retry-After</c> lâu hơn.</summary>
    public int RetryMaxDelaySeconds { get; set; } = 60;

    /// <summary>
    /// Số ký tự tối đa trích từ MỘT tài liệu để gửi cho model (FR-AI-02).
    /// </summary>
    /// <remarks>
    /// <para>
    /// Chặn trên HẠ TẦNG, không phải ngưỡng nghiệp vụ (cùng ranh giới với
    /// <c>AiPromptBuilder.MaxCodeInventoryPaths</c>): nó nói <i>gửi được bao nhiêu</i>, không nói
    /// <i>đạt hay không đạt</i>. Ngưỡng đạt vẫn ở <c>ClaimSources.PassThreshold</c> (NFR-21).
    /// </para>
    /// <para>
    /// 40 000 ký tự ≈ 10 000 token, tức khoảng 15–20 trang A4. Một Report 3 dài hơn thế nhiều, nên
    /// phần trích là <b>phần đầu</b> tài liệu — chỗ chứa mục tiêu, phạm vi và danh sách yêu cầu,
    /// cũng là chỗ bốn kiểm <c>ai.*</c> cần đọc. Không cắt thì một tài liệu duy nhất đủ ăn hết hạn
    /// mức mốc của <see cref="RoundTokenBudget"/> trong vài lần chạy.
    /// </para>
    /// </remarks>
    public int MaxDocumentChars { get; set; } = 40_000;

    /// <summary>
    /// Số ký tự tối đa của TẤT CẢ tài liệu trong một lần chạy, cộng dồn.
    /// </summary>
    /// <remarks>
    /// Cần một chặn thứ hai vì <see cref="MaxDocumentChars"/> tính theo từng file: một mốc đòi sáu
    /// tag tài liệu thì sáu lần 40 000 đã là 240 000 ký tự. Khi tổng chạm trần, tài liệu còn lại
    /// được gửi với <c>Excerpt = null</c> — y như một định dạng không đọc được, nên BR-34 xử lý nó
    /// bằng cùng một đường (<i>thiếu bằng chứng</i>), không phải một lỗi mới.
    /// </remarks>
    public int MaxTotalDocumentChars { get; set; } = 160_000;

    /// <summary>
    /// Giá ước tính mỗi triệu token đầu vào, USD — chỉ để hiện chi phí ước tính cho người vận
    /// hành, không dùng để chặn gì.
    /// </summary>
    public decimal InputCostPerMillionTokensUsd { get; set; } = 3m;

    /// <summary>Giá ước tính mỗi triệu token đầu ra, USD.</summary>
    public decimal OutputCostPerMillionTokensUsd { get; set; } = 15m;
}
