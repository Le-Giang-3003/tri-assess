namespace TriAssess.Application.Common.Abstractions;

/// <summary>
/// Gọi nhà cung cấp LLM cho một lần chạy AI và trả về kết quả ĐÃ PHÂN TÍCH — nguồn của FR-AI-02
/// và FR-AI-03.
/// </summary>
/// <remarks>
/// <para>
/// <b>Hợp đồng: không bao giờ ném, và luôn nói rõ nó hỏng vì gì.</b> Cùng lý do với
/// <see cref="IGitHubRepositoryClient"/>: một lần chạy AI lỗi KHÔNG phải lỗi hệ thống — nó làm
/// quan sát Industry thành <i>Unavailable</i> và nhận định được đối chiếu bằng các nguồn còn lại
/// (BR-34, MSG-AI-01). Một exception lọt ra ngoài sẽ thành <c>500</c> cho người vừa bấm nút, và
/// che mất đúng thứ BR-34 muốn hiện: <i>"thiếu bằng chứng"</i>.
/// </para>
/// <para>
/// <b>Việc kiểm JSON schema thuộc về hiện thực, không thuộc về handler.</b> FR-AI-02 nói rõ
/// <i>"the output must match the JSON schema; otherwise the run is Failed"</i>, nên interface này
/// chỉ trả hai thứ: kết quả đã phân tích thành công, hoặc một lý do đọc được. Handler không bao
/// giờ thấy JSON thô, nên nó không thể vô tình nhận một kết quả nửa vời.
/// </para>
/// <para>
/// <b>Có interface vì cả hai điều kiện của CLAUDE.md §2.4:</b> (a) nhà cung cấp thay được —
/// chuyển model hay chuyển nhà cung cấp không đổi hợp đồng này; (b) cả hai bộ test cần fake để
/// chạy mà không gọi mạng và không tiêu token thật.
/// </para>
/// </remarks>
public interface IAiAssessmentClient
{
    /// <summary>
    /// Nhà cung cấp có được cấu hình hay không — FR-AI-01 từ chối tạo run khi chưa nối.
    /// </summary>
    /// <remarks>
    /// Hỏi TRƯỚC khi tạo run thay vì để run chạy rồi <c>Failed</c>: một hàng dài run
    /// <c>Failed</c> vì thiếu khoá cấu hình không nói gì cho người dùng, trong khi một lỗi ngay
    /// lúc bấm nói đúng việc người vận hành phải làm.
    /// </remarks>
    bool IsConfigured { get; }

    /// <summary>Tên model sẽ dùng — được lưu vào <c>AiAssessmentRuns.Model</c>.</summary>
    string Model { get; }

    /// <summary>
    /// Chạy bộ kiểm của FR-AI-02 trên một hồ sơ đã ĐƯỢC LỌC.
    /// </summary>
    /// <param name="request">
    /// Hồ sơ đã bỏ email và mã sinh viên (NFR-26). Interface này <b>không</b> tự lọc: việc lọc là
    /// quyết định nghiệp vụ và nó thuộc tầng Application (<c>AiPromptBuilder</c>), nên nó test
    /// được mà không cần một nhà cung cấp.
    /// </param>
    /// <param name="cancellationToken">Token huỷ.</param>
    Task<AiAssessmentResult> RunAsync(AiAssessmentRequest request, CancellationToken cancellationToken);
}

/// <summary>
/// Hồ sơ gửi cho nhà cung cấp — đã lọc dữ liệu cá nhân (NFR-26).
/// </summary>
/// <param name="PromptVersion">Phiên bản bộ prompt, lưu cùng kết quả.</param>
/// <param name="MaxTokens">Chặn trên token của lần chạy này.</param>
/// <param name="Checks">Các kiểm cần chạy, theo <c>ClaimSources.CheckKey</c> của khung.</param>
/// <param name="Documents">Tài liệu đã niêm phong: tên tag và nội dung trích.</param>
/// <param name="CodeInventory">
/// Danh sách đã trích XÁC ĐỊNH từ code — SRS §3.10.1: <i>"code structure is first extracted
/// deterministically and the model only matches documents against that list"</i>. Model KHÔNG tự
/// đọc repository.
/// </param>
/// <param name="RegisteredUseCases">Use case nhóm đã đăng ký — đối tượng để đối chiếu.</param>
public sealed record AiAssessmentRequest(
    string PromptVersion,
    int MaxTokens,
    IReadOnlyList<AiCheckRequest> Checks,
    IReadOnlyList<AiDocumentInput> Documents,
    IReadOnlyList<string> CodeInventory,
    IReadOnlyList<AiUseCaseInput> RegisteredUseCases,
    IReadOnlyList<AiUseCaseCodeHint>? CodeHints = null,
    IReadOnlyList<AiDroppedCheck>? DroppedChecks = null);

/// <summary>
/// File ứng viên của một use case, tính XÁC ĐỊNH bằng so khớp từ khoá — chỉ là gợi ý (xem
/// <c>CodeInventory</c>): danh sách rỗng KHÔNG có nghĩa là use case chưa có code.
/// </summary>
/// <param name="UseCaseCode">Mã use case.</param>
/// <param name="Files">Đường dẫn trùng từ khoá, đã nằm trong danh sách code của request.</param>
public sealed record AiUseCaseCodeHint(string UseCaseCode, IReadOnlyList<string> Files);

/// <summary>Một kiểm bị bỏ TRƯỚC khi gọi model vì thiếu dữ liệu đầu vào (BR-34).</summary>
/// <param name="CheckKey">Khoá kiểm.</param>
/// <param name="ClaimCode">Nhận định mà kiểm nuôi.</param>
/// <param name="Reason"><see cref="AiDroppedReasons"/>.</param>
public sealed record AiDroppedCheck(string CheckKey, string ClaimCode, string Reason);

/// <summary>Mã lý do một kiểm không được hỏi — frontend dịch sang lời, backend chỉ trả mã.</summary>
public static class AiDroppedReasons
{
    /// <summary>Nhóm chưa khai repository hoặc chưa đồng bộ lần nào.</summary>
    public const string NoCodeInventory = "NO_CODE_INVENTORY";

    /// <summary>Nhóm chưa đăng ký use case nào ở Report 3.</summary>
    public const string NoUseCases = "NO_USE_CASES";

    /// <summary>Không tài liệu nào trích được nội dung.</summary>
    public const string NoDocumentText = "NO_DOCUMENT_TEXT";
}

/// <summary>Một kiểm mà khung yêu cầu AI trả lời.</summary>
/// <param name="CheckKey"><c>FrameworkCheckKeys.AiCheckKeys</c> — ví dụ <c>ai.usecase_code_found</c>.</param>
/// <param name="ClaimCode">Mã nhận định mà kiểm này nuôi.</param>
/// <param name="ValueType"><c>Level</c> · <c>YesNo</c> · <c>Number</c> — hình dạng câu trả lời.</param>
/// <param name="Question">Câu hỏi viết cho model, dẫn xuất từ nội dung nhận định.</param>
public sealed record AiCheckRequest(
    string CheckKey,
    string ClaimCode,
    string ValueType,
    string Question);

/// <summary>Một tài liệu đã niêm phong, đã lọc dữ liệu cá nhân.</summary>
/// <param name="ArtifactTypeCode">Tag tài liệu, ví dụ <c>Report3</c>.</param>
/// <param name="FileName">Tên file — đã lọc, không chứa mã sinh viên.</param>
/// <param name="Excerpt">
/// Nội dung trích, ĐÃ lọc dữ liệu cá nhân; <c>null</c> khi hệ thống không đọc được tài liệu đó —
/// định dạng không trích được (<c>.pptx</c>, <c>.xlsx</c>, <c>.zip</c>), tài liệu là liên kết
/// ngoài nên không có file, file hỏng, hoặc hạn mức <c>AiOptions.MaxTotalDocumentChars</c> của lần
/// chạy đã hết. Cả bốn nguyên nhân đi cùng một đường: kiểm dựa vào tài liệu này không có căn cứ và
/// BR-34 biến nó thành quan sát <i>Unavailable</i>.
/// </param>
public sealed record AiDocumentInput(string ArtifactTypeCode, string FileName, string? Excerpt);

/// <summary>Một use case đã đăng ký — đầu vào của kiểm <c>ai.usecase_code_found</c>.</summary>
/// <param name="Code">Mã use case, ví dụ <c>UC-01</c>.</param>
/// <param name="Name">Tên use case.</param>
/// <param name="TransactionCount">Số transaction nhóm khai; <c>null</c> khi chưa khai.</param>
public sealed record AiUseCaseInput(string Code, string Name, int? TransactionCount);

/// <summary>
/// Kết quả một lần gọi nhà cung cấp: thành công kèm dữ liệu, hoặc thất bại kèm lý do.
/// </summary>
/// <remarks>
/// Một kiểu duy nhất cho cả hai nhánh thay vì ném exception — xem hợp đồng ở
/// <see cref="IAiAssessmentClient"/>.
/// </remarks>
public sealed record AiAssessmentResult
{
    /// <summary>Lời gọi đã thành công VÀ kết quả khớp JSON schema.</summary>
    public bool IsSuccess { get; private init; }

    /// <summary>
    /// Lý do thất bại, viết cho người đọc; <c>null</c> khi thành công. Đi vào
    /// <c>AiAssessmentRuns.Error</c>.
    /// </summary>
    public string? Error { get; private init; }

    /// <summary>Một phần tử cho mỗi kiểm đã trả lời.</summary>
    public IReadOnlyList<AiCheckOutcome> Checks { get; private init; } = [];

    /// <summary>Nhận xét của AI (FR-AI-03).</summary>
    public IReadOnlyList<AiFindingOutcome> Findings { get; private init; } = [];

    /// <summary>
    /// Kết luận THEO TỪNG use case của kiểm <c>ai.usecase_code_found</c>, đã được code kiểm chứng
    /// (xem <c>UseCaseCodeResolver</c>); rỗng khi kiểm đó không được hỏi hoặc không kết luận.
    /// </summary>
    public IReadOnlyList<AiUseCaseCodeVerdict> UseCaseCodeVerdicts { get; private init; } = [];

    /// <summary>
    /// Mã nhận định của các kiểm model ĐƯỢC hỏi nhưng không kết luận có căn cứ nên bị bỏ riêng.
    /// </summary>
    public IReadOnlyList<string> SkippedClaimCodes { get; private init; } = [];

    public int PromptTokens { get; private init; }

    public int CompletionTokens { get; private init; }

    /// <summary>Lần gọi thành công.</summary>
    public static AiAssessmentResult Success(
        IReadOnlyList<AiCheckOutcome> checks,
        IReadOnlyList<AiFindingOutcome> findings,
        int promptTokens,
        int completionTokens,
        IReadOnlyList<AiUseCaseCodeVerdict>? useCaseCodeVerdicts = null,
        IReadOnlyList<string>? skippedClaimCodes = null) => new()
        {
            IsSuccess = true,
            SkippedClaimCodes = skippedClaimCodes ?? [],
            Checks = checks,
            Findings = findings,
            UseCaseCodeVerdicts = useCaseCodeVerdicts ?? [],
            PromptTokens = promptTokens,
            CompletionTokens = completionTokens,
        };

    /// <summary>
    /// Lần gọi thất bại: nhà cung cấp lỗi, timeout, chưa cấu hình, hoặc kết quả không khớp schema.
    /// </summary>
    /// <param name="error">
    /// Lý do cho người đọc. Nó đi vào response của FR-AI-01 nên <b>không được</b> chứa khoá API
    /// hay nội dung prompt.
    /// </param>
    /// <param name="promptTokens">Token đã tiêu dù lỗi — vẫn tính vào hạn mức của NFR-27.</param>
    /// <param name="completionTokens">Token đầu ra đã tiêu.</param>
    public static AiAssessmentResult Failure(
        string error,
        int promptTokens = 0,
        int completionTokens = 0,
        IReadOnlyList<string>? skippedClaimCodes = null) => new()
        {
            IsSuccess = false,
            SkippedClaimCodes = skippedClaimCodes ?? [],
            Error = error,
            PromptTokens = promptTokens,
            CompletionTokens = completionTokens,
        };
}

/// <summary>Câu trả lời của AI cho MỘT kiểm.</summary>
/// <param name="CheckKey">Kiểm nào.</param>
/// <param name="ClaimCode">Nhận định mà nó nuôi.</param>
/// <param name="Level"><c>Pass</c> · <c>NeedsRevision</c> · <c>Fail</c>; chỉ nhận định mức.</param>
/// <param name="YesNo">Chỉ nhận định có/không.</param>
/// <param name="Number">Chỉ nhận định số.</param>
/// <param name="Confidence">Độ tự tin 0–1.</param>
/// <param name="Rationale">Lý do, viết cho người đọc.</param>
/// <param name="EvidenceLocations">
/// Vị trí minh chứng. FR-AI-02 đòi ≥ 1; một câu trả lời rỗng ở đây bị hiện thực coi là KHÔNG khớp
/// schema và cả lần chạy thành <c>Failed</c>.
/// </param>
public sealed record AiCheckOutcome(
    string CheckKey,
    string ClaimCode,
    string? Level,
    bool? YesNo,
    decimal? Number,
    decimal? Confidence,
    string? Rationale,
    IReadOnlyList<string> EvidenceLocations);

/// <summary>Kết luận về code của MỘT use case, sau khi code đã kiểm chứng minh chứng.</summary>
/// <param name="UseCaseCode">Mã use case.</param>
/// <param name="State"><see cref="TriAssess.Domain.Registration.AiCodeEvidenceStates"/>.</param>
public sealed record AiUseCaseCodeVerdict(string UseCaseCode, string State);

/// <summary>Một nhận xét của AI (FR-AI-03).</summary>
/// <param name="FindingType"><c>DocCodeInconsistency</c> · <c>Risk</c> · <c>Recommendation</c>.</param>
/// <param name="Severity"><c>Low</c> · <c>Medium</c> · <c>High</c>.</param>
/// <param name="ClaimCode">Nhận định liên quan; <c>null</c> khi nhận xét nói về cả hồ sơ.</param>
/// <param name="Title">Tiêu đề ngắn.</param>
/// <param name="Detail">Nội dung.</param>
/// <param name="EvidenceLocations">Vị trí minh chứng.</param>
public sealed record AiFindingOutcome(
    string FindingType,
    string Severity,
    string? ClaimCode,
    string Title,
    string Detail,
    IReadOnlyList<string> EvidenceLocations);
