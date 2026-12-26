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
    /// Nhà cung cấp LLM — <see cref="AiProviders"/>. Đổi giá trị này là đổi hiện thực của
    /// <c>IAiAssessmentClient</c> được nối vào DI.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Đọc MỘT LẦN lúc khởi động (<c>DependencyInjection</c>), nên đổi nó cần khởi động lại API.
    /// Có chủ ý: một lần chạy AI kéo dài vài chục giây và đổi nhà cung cấp giữa chừng sẽ cho hai
    /// nửa kết quả không so sánh được.
    /// </para>
    /// <para>
    /// Mặc định là <c>Claude</c> để một cấu hình đã chạy không đổi hành vi khi nâng cấp.
    /// </para>
    /// </remarks>
    public string Provider { get; set; } = AiProviders.Claude;

    /// <summary>
    /// Địa chỉ gốc của nhà cung cấp; để trống thì dùng mặc định của <see cref="Provider"/>.
    /// </summary>
    /// <remarks>
    /// Chỉ có ý nghĩa thật với <c>OpenAiCompatible</c>, vì cả một họ nhà cung cấp dùng chung giao
    /// thức đó và khác nhau đúng ở địa chỉ: OpenRouter, Groq, DeepSeek, Together, endpoint tương
    /// thích OpenAI của Google, hay Ollama ở <c>http://localhost:11434/v1/</c>. Thiếu dấu
    /// <c>/</c> cuối cũng được — <see cref="ResolveBaseUrl"/> tự thêm, vì không có nó thì
    /// <see cref="Uri"/> cắt mất đoạn cuối của đường dẫn và lời gọi đi sai chỗ.
    /// </remarks>
    public string? BaseUrl { get; set; }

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

    /// <summary>
    /// Địa chỉ gốc đã chuẩn hoá: <see cref="BaseUrl"/> nếu có khai, nếu không thì
    /// <paramref name="fallback"/> của chính nhà cung cấp đó.
    /// </summary>
    /// <param name="fallback">Địa chỉ mặc định của hiện thực đang gọi.</param>
    /// <remarks>
    /// Luôn kết thúc bằng <c>/</c>. Đây không phải chuyện thẩm mỹ: <see cref="Uri"/> ghép một
    /// đường dẫn tương đối bằng cách BỎ đoạn cuối của base khi base không kết thúc bằng
    /// <c>/</c>, nên <c>https://openrouter.ai/api/v1</c> + <c>chat/completions</c> ra
    /// <c>https://openrouter.ai/api/chat/completions</c> — một <c>404</c> mà nhìn config không
    /// thấy gì sai.
    /// </remarks>
    public string ResolveBaseUrl(string fallback)
    {
        var url = string.IsNullOrWhiteSpace(BaseUrl) ? fallback : BaseUrl.Trim();

        return url.EndsWith('/') ? url : url + "/";
    }
}

/// <summary>Các giá trị hợp lệ của <see cref="AiOptions.Provider"/>.</summary>
/// <remarks>
/// Danh mục ĐÓNG và cố tình ngắn. <c>OpenAiCompatible</c> không phải tên một nhà cung cấp mà là
/// tên một GIAO THỨC: mọi dịch vụ nói <c>chat/completions</c> đều vào đó và chỉ khác nhau ở
/// <see cref="AiOptions.BaseUrl"/>, nên thêm OpenRouter, Groq hay DeepSeek KHÔNG cần thêm giá trị
/// nào ở đây.
/// </remarks>
public static class AiProviders
{
    /// <summary>Anthropic Messages API — <c>ClaudeAiAssessmentClient</c>.</summary>
    public const string Claude = "Claude";

    /// <summary>Giao thức <c>chat/completions</c> — <c>OpenAiCompatibleAiAssessmentClient</c>.</summary>
    public const string OpenAiCompatible = "OpenAiCompatible";
}
