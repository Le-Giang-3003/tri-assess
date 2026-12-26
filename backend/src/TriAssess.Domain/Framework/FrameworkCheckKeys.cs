namespace TriAssess.Domain.Framework;

/// <summary>
/// Danh mục <c>CheckKey</c> hợp lệ cho một nguồn <see cref="ClaimSourceOrigins.Derived"/> —
/// tiêu chí chấp nhận của FR-FWK-02: <i>"CheckKey phải tồn tại trong danh mục quy tắc, metric
/// hoặc kiểm tra AI"</i>.
/// </summary>
/// <remarks>
/// <para>
/// <b>Vì sao danh mục này là CODE chứ không phải một bảng.</b> Database Design §5.3 nói rõ:
/// không có bảng danh mục, và nhóm rule key <i>cố ý</i> là code vì một key không có phép tính
/// phía sau sẽ khai được rồi âm thầm không sinh quan sát nào — nghĩa là nhận định đứng ở
/// <c>Pending</c> mãi mà không ai biết tại sao. Lần kiểm ở đây là thứ chặn chuyện đó ngay lúc PM
/// khai nguồn, chứ không để nó lộ ra giữa buổi hội đồng.
/// </para>
/// <para>
/// <b>NFR-21 không bị vi phạm.</b> NFR-21 cấm hard-code <i>ngưỡng</i>; ngưỡng vẫn nằm ở
/// <c>ClaimSources.PassThreshold</c> / <c>FailThreshold</c> và PM sửa được. Ở đây chỉ là
/// <i>tập phép tính mà hệ thống biết làm</i> — thêm một phép tính mới là viết code mới, nên nó
/// phải đi cùng một lần deploy.
/// </para>
/// <para>
/// <b>Danh mục còn mở rộng.</b> Khi có bảng <c>MetricDefinitions</c> (ANL) và bộ AI check key
/// (FR-AI-02), <see cref="IsKnown"/> sẽ tra thêm hai nguồn đó. Hợp đồng API không đổi: mã lỗi
/// vẫn là <c>CLAIM_SOURCE_CHECK_KEY_UNKNOWN</c>, chỉ tập giá trị được chấp nhận rộng ra.
/// </para>
/// </remarks>
public static class FrameworkCheckKeys
{
    // ── Nhóm 1 · Rule key — quy tắc hệ thống, tính xác định (FR-TRI-01) ─────────

    /// <summary>R1-09 Industry: bộ đã niêm phong có đủ tag <c>Report1</c>, <c>Report2</c>.</summary>
    public const string ArtifactTagsPresentReview1 = "artifact.tags_present.review1";

    /// <summary>R2-02 Industry: có đủ tag <c>Report1</c>…<c>Report4</c>.</summary>
    public const string ArtifactTagsPresentReview2 = "artifact.tags_present.review2";

    /// <summary>
    /// C1a Industry: có đủ tag <c>Report1</c>…<c>Report6</c>.
    /// ⚠ TÊN KEY LÀ ĐỀ XUẤT của nhóm — SRS §5.4 #4 ghi nhận chưa văn bản nào đặt tên.
    /// </summary>
    public const string ArtifactTagsPresentCommitteeReports = "artifact.tags_present.committee11.reports";

    /// <summary>
    /// C3 Industry: có tag <c>Slide</c> và <c>DemoScript</c>.
    /// ⚠ TÊN KEY LÀ ĐỀ XUẤT của nhóm — SRS §5.4 #4.
    /// </summary>
    public const string ArtifactTagsPresentCommitteeDemo = "artifact.tags_present.committee11.demo";

    /// <summary>R1-10 Internal: có bản phiếu nhãn <c>1.1</c> ≥ <c>Submitted</c> và ≥ 1 dòng Record of Changes.</summary>
    public const string RegistrationVersionReviewed = "registration.version_reviewed";

    /// <summary>R2-01 Internal: có đúng một bản <c>Baseline</c> và <c>BaselineAt</c> ≤ hạn của kỳ; chưa chốt mà chưa tới hạn thì không kết luận.</summary>
    public const string RegistrationBaselineBeforeDeadline = "registration.baseline_before_deadline";

    /// <summary>R2-09 Internal: danh sách demo workflow thoả BR-26.</summary>
    public const string WorkflowRegistrationValid = "workflow.registration_valid";

    /// <summary>
    /// R1-12 Industry: đã khai repository đang hoạt động và mọi thành viên có GitHub username.
    /// ⚠ Chính nhận định R1-12 là ĐỀ XUẤT của SRS 1.1, chờ GVHD duyệt cùng việc còn mở #6.
    /// </summary>
    public const string RepositoryDeclaredWithUsernames = "repository.declared_with_usernames";

    /// <summary>A3 Internal: không phần OGA nào của sinh viên dưới điểm sàn.</summary>
    public const string OgaMinPartScoreMet = "oga.min_part_score_met";

    /// <summary>S1 Internal · B5 Internal: OGA hiện tại của sinh viên, tính theo BR-36.</summary>
    public const string OgaCurrentAverage = "oga.current_average";

    /// <summary>B1 Internal: tỉ lệ use case đăng ký ở Report 3 đã <c>Completed</c>.</summary>
    public const string UseCaseCompletionRate = "usecase.completion_rate";

    /// <summary>B2 Internal: số use case cỡ trung bình (3–7 transaction) đã hoàn thành.</summary>
    public const string UseCaseMediumCompletedCount = "usecase.medium_completed_count";

    /// <summary>B3 External: số lỗi logic nghiêm trọng ghi nhận trong buổi demo.</summary>
    public const string DemoLogicErrorCount = "demo.logic_error_count";

    /// <summary>B4 External: số lỗi show-stopper ghi nhận trong buổi demo.</summary>
    public const string DemoShowStopperCount = "demo.show_stopper_count";

    /// <summary>C5 External: mọi thành viên có mặt hoặc có lý do vắng.</summary>
    public const string AttendanceAllPresent = "attendance.all_present";

    /// <summary>Mọi rule key mà engine dẫn xuất của FR-TRI-01 sẽ hiện thực.</summary>
    public static readonly IReadOnlyList<string> RuleKeys =
    [
        ArtifactTagsPresentReview1,
        ArtifactTagsPresentReview2,
        ArtifactTagsPresentCommitteeReports,
        ArtifactTagsPresentCommitteeDemo,
        RegistrationVersionReviewed,
        RegistrationBaselineBeforeDeadline,
        WorkflowRegistrationValid,
        RepositoryDeclaredWithUsernames,
        OgaMinPartScoreMet,
        OgaCurrentAverage,
        UseCaseCompletionRate,
        UseCaseMediumCompletedCount,
        DemoLogicErrorCount,
        DemoShowStopperCount,
        AttendanceAllPresent,
    ];

    // ── Nhóm 2 · Metric key — Analytics Engine (§3.2.10, Hội đồng 1.1 §5) ──────

    /// <summary>C4: tỉ lệ commit của từng sinh viên, không tính commit merge.</summary>
    public const string MetricCommitShare = "commit_share";

    /// <summary>A1: tỉ lệ commit của chính người đó trong các đường dẫn họ khai phụ trách.</summary>
    public const string MetricOwnedPathCommitShare = "owned_path_commit_share";

    /// <summary>TC2: tỉ lệ commit rơi vào 3 tuần cuối trước khi niêm phong.</summary>
    public const string MetricCommitWeekConcentration = "commit_week_concentration";

    /// <summary>TC2, cảnh báo sớm: số tuần có commit tính từ tuần 1.</summary>
    public const string MetricActiveWeeks = "active_weeks";

    /// <summary>TC2 (tham khảo): tỉ lệ pull request có ít nhất một review.</summary>
    public const string MetricPrReviewRatio = "pr_review_ratio";

    /// <summary>TC5 (tham khảo): độ phủ dòng từ báo cáo CI của nhóm.</summary>
    public const string MetricLineCoverage = "line_coverage";

    /// <summary>
    /// Metric của Analytics Engine. Khi bảng <c>MetricDefinitions</c> được hiện thực (ANL), danh
    /// sách này trở thành giá trị SEED của bảng đó và <see cref="IsKnown"/> tra bảng.
    /// </summary>
    public static readonly IReadOnlyList<string> MetricKeys =
    [
        MetricCommitShare,
        MetricOwnedPathCommitShare,
        MetricCommitWeekConcentration,
        MetricActiveWeeks,
        MetricPrReviewRatio,
        MetricLineCoverage,
    ];

    // ── Nhóm 3 · AI check key — FR-AI-02 ───────────────────────────────────────

    /// <summary>B2: AI đếm use case và transaction trong Report 3.</summary>
    public const string AiUseCaseTransactionCount = "ai.usecase_transaction_count";

    /// <summary>B1: AI tìm code cho từng use case tại commit đã niêm phong.</summary>
    public const string AiUseCaseCodeFound = "ai.usecase_code_found";

    /// <summary>TC3: AI đối chiếu SRS với sản phẩm.</summary>
    public const string AiSrsProductMatch = "ai.srs_product_match";

    /// <summary>TC4: AI đối chiếu SDD với mã nguồn.</summary>
    public const string AiSddCodeMatch = "ai.sdd_code_match";

    /// <summary>TC5: AI soi dấu hiệu test report không có thật.</summary>
    public const string AiTestReportCredibility = "ai.test_report_credibility";

    /// <summary>C1b: AI kiểm ngôn ngữ của Report 1–6.</summary>
    public const string AiReportLanguageEnglish = "ai.report_language_english";

    /// <summary>
    /// Kiểm tra của AI Assessment Service. BR-22 cấm nguồn Industry AI cho nhận định
    /// <see cref="ClaimScopes.Individual"/> — xem <see cref="IsAiCheckKey"/>.
    /// </summary>
    public static readonly IReadOnlyList<string> AiCheckKeys =
    [
        AiUseCaseTransactionCount,
        AiUseCaseCodeFound,
        AiSrsProductMatch,
        AiSddCodeMatch,
        AiTestReportCredibility,
        AiReportLanguageEnglish,
    ];

    /// <summary>Key có nằm trong một trong ba nhóm không (FR-FWK-02).</summary>
    public static bool IsKnown(string? checkKey) =>
        checkKey is not null
        && (RuleKeys.Contains(checkKey) || MetricKeys.Contains(checkKey) || AiCheckKeys.Contains(checkKey));

    /// <summary>
    /// Key có phải kiểm tra của AI không — thứ quyết định BR-22. Nhận ra bằng TIỀN TỐ
    /// <c>ai.</c> chứ không chỉ bằng danh sách, để một key AI thêm sau này không lọt qua BR-22
    /// chỉ vì ai đó quên cập nhật <see cref="AiCheckKeys"/>.
    /// </summary>
    public static bool IsAiCheckKey(string? checkKey) =>
        checkKey is not null && checkKey.StartsWith(AiKeyPrefix, StringComparison.Ordinal);

    /// <summary>Tiền tố của mọi AI check key.</summary>
    public const string AiKeyPrefix = "ai.";
}
