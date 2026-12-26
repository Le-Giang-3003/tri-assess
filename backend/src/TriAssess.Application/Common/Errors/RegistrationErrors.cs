using TriAssess.Domain.Registration;

namespace TriAssess.Application.Common.Errors;

/// <summary>
/// Lỗi của module REG (FR-REG-01…10). Mỗi nguyên nhân một mã riêng (CLAUDE.md §3.2) — danh sách
/// đầy đủ ở api doc §4.3.
/// </summary>
public static class RegistrationErrors
{
    // ── FR-REG-01 · Nạp phiếu v1.0 ───────────────────────────────────────────────

    /// <summary>409 · Mỗi nhóm nạp phiếu gốc đúng một lần.</summary>
    public static ConflictException InitialVersionExists(string versionLabel) => new(
        $"Nhóm này đã có phiếu đăng ký gốc (bản {versionLabel}). Phiếu v1.0 nạp một lần và "
        + "không bao giờ sửa được (BR-25) — phiên bản sau do leader tạo bằng FR-REG-02.",
        ErrorCodes.RegistrationInitialVersionExists,
        "Nhóm đã có phiếu đăng ký gốc");

    /// <summary>423 · v1.0 bất biến (BR-25).</summary>
    public static LockedException InitialVersionImmutable() => new(
        ErrorCodes.RegistrationInitialVersionImmutable,
        "Phiếu đăng ký gốc không sửa được",
        "Bản v1.0 là phiếu đã đăng ký với Nhà trường và KHÔNG BAO GIỜ sửa được (BR-25). "
        + "Mọi thay đổi phạm vi đi qua một phiên bản mới kèm Record of Changes (FR-REG-02).");

    /// <summary>409 · Chưa có v1.0 thì không có gì để chép sang bản mới.</summary>
    public static ConflictException InitialVersionMissing() => new(
        "Nhóm này chưa có phiếu đăng ký gốc. PM hoặc GVHD phải nạp bản v1.0 trước (FR-REG-01) — "
        + "phiên bản mới được tạo bằng cách CHÉP tính năng của bản trước.",
        ErrorCodes.RegistrationInitialVersionMissing,
        "Chưa có phiếu đăng ký gốc");

    // ── FR-REG-02 · Phiên bản mới và Record of Changes ───────────────────────────

    /// <summary>409 · Đã có baseline thì không tạo phiên bản mới nữa (BR-25).</summary>
    public static ConflictException BaselineExists(string baselineLabel) => new(
        $"Nhóm này đã chốt baseline ở bản {baselineLabel}. BR-25 không cho tạo phiên bản sau "
        + "baseline: phạm vi chính thức phải đứng yên để hội đồng đối chiếu được.",
        ErrorCodes.RegistrationBaselineExists,
        "Nhóm đã có baseline",
        new Dictionary<string, object?> { ["baselineVersionLabel"] = baselineLabel });

    /// <summary>409 · Đang có một bản chưa chốt — sửa nó thay vì tạo thêm.</summary>
    public static ConflictException VersionPending(string versionLabel, string status) => new(
        $"Nhóm đang có bản {versionLabel} ở trạng thái {status}. Hoàn tất bản đó trước khi tạo "
        + "phiên bản mới — hai bản cùng chờ duyệt làm GVHD không biết duyệt bản nào.",
        ErrorCodes.RegistrationVersionPending,
        "Đang có phiên bản chưa chốt",
        new Dictionary<string, object?> { ["versionLabel"] = versionLabel, ["currentStatus"] = status });

    /// <summary>409 · Chỉ bản <c>Draft</c> sửa được.</summary>
    public static ConflictException VersionNotDraft(string status) => new(
        $"Phiên bản này đang ở trạng thái {status}. Chỉ bản Draft sửa được tính năng và Record of "
        + "Changes (FR-REG-02).",
        ErrorCodes.RegistrationVersionNotDraft,
        "Phiên bản không còn ở Draft",
        new Dictionary<string, object?> { ["currentStatus"] = status });

    /// <summary>400 · Dòng Record of Changes thiếu căn cứ.</summary>
    public static BusinessRuleException ChangeReasonRequired(int sequence) => new(
        $"Dòng Record of Changes số {sequence} phải gắn với một mục cần xử lý của Review 1 "
        + "(`reasonActionItemId`) hoặc ghi một căn cứ khác (`reference`) — FR-REG-02. "
        + "Hội đồng 1.1 đối chiếu chính xác câu \"góp ý nào dẫn tới thay đổi nào\".",
        ErrorCodes.RegistrationChangeReasonRequired,
        "Dòng thay đổi thiếu căn cứ",
        new Dictionary<string, object?> { ["sequence"] = sequence });

    /// <summary>400 · Căn cứ trỏ tới một mục cần xử lý không tồn tại hoặc của nhóm khác.</summary>
    public static BadRequestException ChangeReasonNotFound(int sequence, int actionItemId) => new(
        ErrorCodes.RegistrationChangeReasonNotFound,
        "Mục cần xử lý không dẫn về được",
        $"Dòng Record of Changes số {sequence} dẫn chứng mục cần xử lý #{actionItemId}, nhưng mục "
        + "đó không tồn tại hoặc không thuộc nhóm này (FR-REG-02).",
        extensions: new Dictionary<string, object?>
        {
            ["sequence"] = sequence,
            ["reasonActionItemId"] = actionItemId,
        });

    // ── FR-REG-03 · Gửi GVHD ─────────────────────────────────────────────────────

    /// <summary>400 · Gửi phiên bản mà không kèm file.</summary>
    public static BadRequestException FileRequired() => new(
        ErrorCodes.RegistrationFileRequired,
        "Thiếu file phiếu đăng ký",
        "Request phải là multipart/form-data và có đúng một file ở field `file`. FR-REG-03 bắt "
        + "buộc có file đính kèm: bản GVHD duyệt phải là một tài liệu cụ thể, không phải một dòng "
        + "dữ liệu.");

    /// <summary>400 · Phiên bản chưa khai tính năng nào nên chưa gửi, chưa chốt baseline được.</summary>
    public static BusinessRuleException FeaturesRequired(string versionLabel) => new(
        $"Bản {versionLabel} chưa khai tính năng nào. Trưởng nhóm khai tính năng ở phiên bản của "
        + "nhóm (FR-REG-02) trước khi gửi GVHD (FR-REG-03) và chốt baseline (FR-REG-05): sau "
        + "baseline không tạo được phiên bản nào nữa (BR-25), nên chốt một bản rỗng là khoá nhóm "
        + "ở một phạm vi không có gì.",
        ErrorCodes.RegistrationFeaturesRequired,
        "Phiên bản chưa có tính năng nào",
        new Dictionary<string, object?> { ["versionLabel"] = versionLabel });

    /// <summary>413 · File vượt trần (NFR-07).</summary>
    public static AppException FileTooLarge(long maxBytes) =>
        new PayloadTooLargeException($"File vượt trần {maxBytes / (1024 * 1024)} MB (NFR-07).");

    /// <summary>415 · Chỉ nhận <c>.docx</c> và <c>.pdf</c>.</summary>
    public static AppException FileUnsupported(string extension) =>
        new UnsupportedMediaTypeException(
            $"Phần mở rộng {(string.IsNullOrEmpty(extension) ? "(không có)" : extension)} không "
            + "được hỗ trợ. Phiếu đăng ký chỉ nhận .docx và .pdf (Database Design §4.1).");

    // ── FR-REG-04 · Duyệt hoặc trả lại ───────────────────────────────────────────

    /// <summary>409 · Phiên bản chưa gửi lần nào nên chưa có file để tải.</summary>
    public static ConflictException VersionHasNoFile() => new(
        "Phiên bản này chưa được gửi lần nào nên chưa có file phiếu. File chỉ có sau khi trưởng "
        + "nhóm gửi phiên bản cho GVHD (FR-REG-03).",
        ErrorCodes.RegistrationVersionHasNoFile,
        "Phiên bản chưa có file");

    /// <summary>409 · File trên kho không còn khớp SHA-256 đã lưu lúc gửi (NFR-12).</summary>
    public static ConflictException FileChecksumMismatch(int versionId) => new(
        "Mã băm của file phiếu không còn khớp với mã băm đã lưu lúc gửi (NFR-12). Hệ thống từ "
        + "chối phục vụ file này; hãy báo nhóm phát triển kèm traceId.",
        ErrorCodes.RegistrationFileChecksumMismatch,
        "File không còn nguyên vẹn",
        new Dictionary<string, object?> { ["versionId"] = versionId });

    /// <summary>409 · Chỉ bản đã gửi mới duyệt hoặc trả lại được.</summary>
    public static ConflictException VersionNotSubmitted(string status) => new(
        $"Phiên bản này đang ở trạng thái {status}. Chỉ bản Submitted mới duyệt hoặc trả lại được "
        + "(FR-REG-04).",
        ErrorCodes.RegistrationVersionNotSubmitted,
        "Phiên bản chưa được gửi",
        new Dictionary<string, object?> { ["currentStatus"] = status });

    /// <summary>400 · Trả lại bắt buộc có nhận xét.</summary>
    public static BusinessRuleException ReturnCommentRequired() => new(
        "Trả lại phiên bản BẮT BUỘC kèm nhận xét (FR-REG-04): nhóm phải biết phải sửa gì, và "
        + "audit log chỉ giữ giá trị cũ/mới chứ không giữ lời giải thích.",
        ErrorCodes.RegistrationReturnCommentRequired,
        "Thiếu nhận xét khi trả lại");

    // ── FR-REG-05 · Chốt baseline ────────────────────────────────────────────────

    /// <summary>409 · Chỉ bản đã duyệt mới chốt được.</summary>
    public static ConflictException VersionNotApproved(string status) => new(
        $"Phiên bản này đang ở trạng thái {status}. Chỉ bản Approved mới chốt baseline được "
        + "(FR-REG-05).",
        ErrorCodes.RegistrationVersionNotApproved,
        "Phiên bản chưa được duyệt",
        new Dictionary<string, object?> { ["currentStatus"] = status });

    /// <summary>409 · Kỳ chưa có hạn chốt baseline.</summary>
    public static ConflictException BaselineDeadlineNotSet(string termCode) => new(
        $"Kỳ {termCode} chưa đặt hạn chốt baseline, nên không có mốc nào để so (FR-REG-05). "
        + "Program Manager đặt hạn đó bằng PATCH /terms/{id}.",
        ErrorCodes.BaselineDeadlineNotSet,
        "Kỳ chưa đặt hạn chốt baseline",
        new Dictionary<string, object?> { ["termCode"] = termCode });

    /// <summary>400 · Quá hạn chốt baseline của kỳ (BR-25).</summary>
    public static BusinessRuleException BaselineDeadlinePassed(DateTime deadline) => new(
        $"Đã quá hạn chốt baseline của kỳ ({deadline:yyyy-MM-dd HH:mm} UTC). Chốt baseline chỉ "
        + "được thực hiện TRƯỚC hạn đó (FR-REG-05, BR-25); gia hạn là việc của Program Manager.",
        ErrorCodes.BaselineDeadlinePassed,
        "Quá hạn chốt baseline",
        new Dictionary<string, object?> { ["baselineDeadline"] = deadline });

    // ── FR-REG-06, 07 · Sổ use case ──────────────────────────────────────────────

    /// <summary>409 · Mã use case trùng trong nhóm.</summary>
    public static ConflictException UseCaseCodeTaken(string code) => new(
        $"Nhóm này đã có use case mang mã {code}.",
        ErrorCodes.UseCaseCodeTaken,
        "Mã use case đã tồn tại trong nhóm");

    /// <summary>400 · Tính năng không thuộc bản baseline.</summary>
    public static BusinessRuleException UseCaseFeatureNotInBaseline(int featureId) => new(
        $"Tính năng {featureId} không thuộc bản baseline của nhóm. Khi nhóm đã có baseline, use "
        + "case chỉ gắn được vào tính năng của chính bản đó (FR-REG-06) — gắn vào tính năng của "
        + "một bản nháp sẽ làm ma trận truy vết trỏ tới phạm vi không ai duyệt.",
        ErrorCodes.UseCaseFeatureNotInBaseline,
        "Tính năng không thuộc baseline",
        new Dictionary<string, object?> { ["featureId"] = featureId });

    /// <summary>400 · Bỏ use case phải ghi chú.</summary>
    public static BusinessRuleException UseCaseChangeNoteRequired() => new(
        "Bỏ một use case BẮT BUỘC kèm `changeNote` (FR-REG-06): use case đã nằm trong Report 3 mà "
        + "hội đồng đọc, nên nó biến mất khỏi phạm vi mà không ai giải thích là làm mất dấu một "
        + "lời hứa.",
        ErrorCodes.UseCaseChangeNoteRequired,
        "Thiếu ghi chú khi bỏ use case");

    /// <summary>423 · Bộ minh chứng của Hội đồng 1.1 đã niêm phong.</summary>
    public static LockedException UseCasesLocked(DateTime sealedAt) => new(
        ErrorCodes.UseCasesLocked,
        "Sổ use case đã bị khoá",
        $"Bộ minh chứng của mốc Hội đồng 1.1 đã niêm phong lúc {sealedAt:yyyy-MM-dd HH:mm} UTC "
        + "nên sổ use case chỉ đọc (FR-REG-06). Mốc đó là mốc binding đầu tiên của chuỗi, nơi các "
        + "số B1/B2 đếm use case — sửa sau khi niêm phong sẽ làm kết luận đã ra không còn khớp "
        + "với dữ liệu.",
        new Dictionary<string, object?> { ["sealedAt"] = sealedAt });

    // ── FR-REG-08, 09 · Demo workflow ────────────────────────────────────────────

    /// <summary>409 · Mã workflow trùng trong nhóm.</summary>
    public static ConflictException DemoWorkflowCodeTaken(string code) => new(
        $"Nhóm này đã có demo workflow mang mã {code}.",
        ErrorCodes.DemoWorkflowCodeTaken,
        "Mã workflow đã tồn tại trong nhóm");

    /// <summary>400 · Vượt trần số workflow (BR-26).</summary>
    public static BusinessRuleException DemoWorkflowLimitReached(int current) => new(
        $"Nhóm đã có {current} demo workflow, bằng trần {DemoWorkflowRules.MaxWorkflows} của "
        + "BR-26. Một buổi demo dài hơn thế thì hội đồng không còn kiểm được từng workflow.",
        ErrorCodes.DemoWorkflowLimitReached,
        "Vượt số workflow cho phép",
        new Dictionary<string, object?>
        {
            ["current"] = current,
            ["maxWorkflows"] = DemoWorkflowRules.MaxWorkflows,
        });

    /// <summary>400 · Workflow bao phủ use case của nhóm khác.</summary>
    public static BusinessRuleException DemoWorkflowUseCaseNotInTeam(IReadOnlyList<int> useCaseIds) => new(
        $"Các use case sau không thuộc nhóm này: {string.Join(", ", useCaseIds)}. Một workflow chỉ "
        + "bao phủ use case của chính nhóm nó (Database Design §4.6).",
        ErrorCodes.DemoWorkflowUseCaseNotInTeam,
        "Use case không thuộc nhóm",
        new Dictionary<string, object?> { ["useCaseIds"] = useCaseIds });

    /// <summary>423 · Danh sách đã chốt, leader không đổi được.</summary>
    public static LockedException DemoWorkflowsFrozen(DateTime frozenAt) => new(
        ErrorCodes.DemoWorkflowsFrozen,
        "Danh sách demo workflow đã chốt",
        $"Danh sách demo workflow của nhóm đã được chốt lúc {frozenAt:yyyy-MM-dd HH:mm} UTC "
        + "(FR-REG-09, BR-26). Từ lúc đó nó là hợp đồng demo: tính năng bắt buộc của Hội đồng 1.1 "
        + "chính là tính năng của các use case thuộc danh sách này. Sau khi chốt, chỉ GVHD của "
        + "nhóm hoặc phản biện của nhóm sửa được, và phải kèm ghi chú.",
        new Dictionary<string, object?> { ["frozenAt"] = frozenAt });

    /// <summary>409 · Chốt lần hai.</summary>
    public static ConflictException DemoWorkflowsAlreadyFrozen(DateTime frozenAt) => new(
        $"Danh sách demo workflow của nhóm đã được chốt lúc {frozenAt:yyyy-MM-dd HH:mm} UTC.",
        ErrorCodes.DemoWorkflowsAlreadyFrozen,
        "Danh sách đã được chốt",
        new Dictionary<string, object?> { ["frozenAt"] = frozenAt });

    /// <summary>
    /// 400 · Chưa đủ điều kiện chốt. LIỆT KÊ thứ còn thiếu thay vì chỉ từ chối — cùng cách với
    /// <c>TRANSITION_PRECONDITIONS_NOT_MET</c> của FR-ACD-08.
    /// </summary>
    public static BusinessRuleException DemoWorkflowsNotReadyToFreeze(
        IReadOnlyList<string> blockers) => new(
        "Danh sách demo workflow chưa thoả BR-26 nên chưa chốt được: "
        + string.Join(" · ", blockers),
        ErrorCodes.DemoWorkflowsNotReadyToFreeze,
        "Chưa đủ điều kiện chốt danh sách",
        new Dictionary<string, object?> { ["blockers"] = blockers });

    /// <summary>
    /// 403 · Sửa workflow đã chốt nhưng người gọi không phải GVHD cũng không phải phản biện của
    /// nhóm (FR-REG-09, lớp 2 của NFR-05).
    /// </summary>
    /// <remarks>
    /// Mã riêng thay vì dùng thông điệp "chỉ GVHD" của <c>IAssignmentGuard</c>: sau khi chốt,
    /// FR-REG-09 mở cho HAI vai, nên một thông điệp chỉ nói GVHD sẽ khiến phản biện tưởng mình
    /// không có quyền (<c>backend/CLAUDE.md</c> §3.2).
    /// </remarks>
    public static ForbiddenException DemoWorkflowEditorNotAssigned(int userId, int teamId) => new(
        ErrorCodes.ForbiddenAssignment,
        "Chỉ GVHD hoặc phản biện của nhóm sửa được",
        "Danh sách demo workflow đã chốt chỉ đổi được khi có ghi chú của giảng viên hướng dẫn "
        + "hoặc của phản biện của chính nhóm đó (FR-REG-09).",
        internalReason: $"UserId={userId} không phải GVHD cũng không phải Reviewer của TeamId={teamId}");

    /// <summary>400 · Sửa workflow đã chốt mà không ghi chú.</summary>
    public static BusinessRuleException DemoWorkflowChangeNoteRequired() => new(
        "Sửa một workflow đã chốt BẮT BUỘC kèm `changeNote` (FR-REG-09): thay đổi sau khi chốt "
        + "phải nói rõ căn cứ của GVHD hoặc phản biện, và ghi chú đó là thứ audit log giữ lại.",
        ErrorCodes.DemoWorkflowChangeNoteRequired,
        "Thiếu ghi chú khi sửa sau khi chốt");
}
