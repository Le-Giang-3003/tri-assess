namespace TriAssess.Application.Common.Errors;

/// <summary>
/// Toàn bộ mã lỗi của API. Đây là HỢP ĐỒNG với frontend — frontend bắt theo <c>code</c>,
/// không bắt theo <c>title</c>.
/// </summary>
/// <remarks>
/// Quy tắc: MỖI NGUYÊN NHÂN MỘT MÃ RIÊNG. Không gộp nhiều nguyên nhân vào một mã chung chung
/// (CLAUDE.md §3.2). Hai ngoại lệ có chủ ý ở §3.3 — <see cref="InvalidCredentials"/> và
/// <see cref="ResetTokenInvalid"/> — gộp nhiều nguyên nhân vì đặc tả yêu cầu chống dò thông tin.
/// <para>Danh sách này phải trùng với <c>docs/api/README.md</c> §1.4 và các file module trong <c>docs/api/</c>.</para>
/// </remarks>
public static class ErrorCodes
{
    // ── Dùng chung ────────────────────────────────────────────────────────────────

    /// <summary>400 · Body hoặc query sai hình dạng. Kèm <c>errors</c> theo từng field.</summary>
    public const string ValidationFailed = "VALIDATION_FAILED";

    /// <summary>400 · Vi phạm một quy tắc nghiệp vụ. <c>detail</c> phải nêu mã <c>BR-xx</c>.</summary>
    public const string BusinessRuleViolated = "BUSINESS_RULE_VIOLATED";

    /// <summary>401 · Thiếu hoặc sai access token.</summary>
    public const string Unauthenticated = "UNAUTHENTICATED";

    /// <summary>401 · Access token hết hạn — frontend gọi <c>/auth/refresh</c> rồi thử lại.</summary>
    public const string TokenExpired = "TOKEN_EXPIRED";

    /// <summary>403 · Thiếu account role (lớp 1 của NFR-05).</summary>
    public const string ForbiddenRole = "FORBIDDEN_ROLE";

    /// <summary>403 · Đúng role nhưng không được phân công cho nhóm / mốc / vai này (lớp 2).</summary>
    public const string ForbiddenAssignment = "FORBIDDEN_ASSIGNMENT";

    /// <summary>403 · Đúng role và phân công, nhưng lượt chưa khoá đánh giá (lớp 3, BR-31).</summary>
    public const string ForbiddenBeforeJudgmentLock = "FORBIDDEN_BEFORE_JUDGMENT_LOCK";

    /// <summary>403 · Chưa xác nhận phiên bản thông báo xử lý dữ liệu hiện hành (BR-38).</summary>
    public const string PrivacyNoticeRequired = "PRIVACY_NOTICE_REQUIRED";

    /// <summary>404 · Không tồn tại, hoặc người gọi không được phép biết nó tồn tại.</summary>
    public const string NotFound = "NOT_FOUND";

    /// <summary>409 · <c>If-Match</c> / <c>rowVersion</c> lệch — ai đó đã sửa trước.</summary>
    public const string Conflict = "CONFLICT";

    /// <summary>409 · Trạng thái hiện tại không cho phép thao tác này.</summary>
    public const string StateConflict = "STATE_CONFLICT";

    /// <summary>413 · File vượt 50 MB (NFR-07).</summary>
    public const string PayloadTooLarge = "PAYLOAD_TOO_LARGE";

    /// <summary>415 · Loại file không cho phép, hoặc chữ ký file không khớp phần mở rộng.</summary>
    public const string UnsupportedMediaType = "UNSUPPORTED_MEDIA_TYPE";

    /// <summary>422 · Hợp lệ về hình dạng nhưng không xử lý được.</summary>
    public const string Unprocessable = "UNPROCESSABLE";

    /// <summary>423 · Dữ liệu đã niêm phong hoặc mốc đã đóng — chỉ đọc.</summary>
    public const string Locked = "LOCKED";

    /// <summary>429 · Vượt hạn mức gọi. Kèm header <c>Retry-After</c>.</summary>
    public const string RateLimited = "RATE_LIMITED";

    /// <summary>500 · Lỗi không lường trước. Dùng <c>traceId</c> tra log.</summary>
    public const string InternalError = "INTERNAL_ERROR";

    /// <summary>503 · Dịch vụ ngoài không khả dụng. KHÔNG dùng cho đường niêm phong hay ra quyết định (NFR-10).</summary>
    public const string DependencyUnavailable = "DEPENDENCY_UNAVAILABLE";

    // ── AUTH ──────────────────────────────────────────────────────────────────────

    /// <summary>400 · <c>redirectUri</c> không có trong danh sách cho phép ở cấu hình server.</summary>
    public const string RedirectUriNotAllowed = "REDIRECT_URI_NOT_ALLOWED";

    /// <summary>400 · <c>state</c> không tồn tại, đã dùng, hoặc đã quá 10 phút.</summary>
    public const string InvalidState = "INVALID_STATE";

    /// <summary>400 · Google từ chối <c>code</c>, hoặc <c>id_token</c> không xác thực được.</summary>
    public const string GoogleExchangeFailed = "GOOGLE_EXCHANGE_FAILED";

    /// <summary>403 · Email xác thực thành công nhưng không có trong hệ thống (BR-20).</summary>
    public const string AccountNotProvisioned = "ACCOUNT_NOT_PROVISIONED";

    /// <summary>403 · Tài khoản tồn tại nhưng <c>IsActive = 0</c> (BR-20).</summary>
    public const string AccountInactive = "ACCOUNT_INACTIVE";

    /// <summary>401 · Refresh token không tồn tại, đã hết hạn, hoặc đã bị thu hồi.</summary>
    public const string RefreshTokenInvalid = "REFRESH_TOKEN_INVALID";

    /// <summary>401 · Token đã bị xoay vòng nhưng được dùng lại → thu hồi CẢ CHUỖI (FR-AUTH-02).</summary>
    public const string RefreshTokenReused = "REFRESH_TOKEN_REUSED";

    /// <summary>
    /// 401 · Đăng nhập mật khẩu thất bại. GỘP CÓ CHỦ Ý bốn nguyên nhân: email không tồn tại ·
    /// chưa đặt mật khẩu · mật khẩu sai · tài khoản bị vô hiệu hoá.
    /// FR-AUTH-04 yêu cầu "thông báo lỗi không tiết lộ email có tồn tại hay không".
    /// Lý do chính xác được ghi vào log qua <c>InternalReason</c>, không ra response.
    /// </summary>
    public const string InvalidCredentials = "INVALID_CREDENTIALS";

    /// <summary>423 · Đã sai 5 lần → khoá 15 phút (NFR-06). Kèm <c>lockoutEndAt</c>.</summary>
    public const string AccountLocked = "ACCOUNT_LOCKED";

    /// <summary>400 · Tài khoản đã có mật khẩu nhưng request không gửi <c>currentPassword</c>.</summary>
    public const string CurrentPasswordRequired = "CURRENT_PASSWORD_REQUIRED";

    /// <summary>
    /// 400 · Token đặt lại mật khẩu không dùng được. GỘP CÓ CHỦ Ý ba nguyên nhân:
    /// không tồn tại · đã quá 30 phút · đã dùng. Nói rõ "đã dùng" cho biết token đó từng tồn tại.
    /// </summary>
    public const string ResetTokenInvalid = "RESET_TOKEN_INVALID";

    // ── USR (phần privacy notice, làm cùng AUTH vì chặn luồng login) ──────────────

    /// <summary>400 · <c>version</c> gửi lên không phải phiên bản hiện hành, cũng không phải phiên bản chờ.</summary>
    public const string NoticeVersionMismatch = "NOTICE_VERSION_MISMATCH";

    /// <summary>500 · Chưa có phiên bản thông báo xử lý dữ liệu nào đang hiệu lực.</summary>
    public const string PrivacyNoticeNotConfigured = "PRIVACY_NOTICE_NOT_CONFIGURED";

    /// <summary>409 · Đã có một phiên bản thông báo chờ hiệu lực — rút nó trước rồi đăng lại.</summary>
    public const string PrivacyNoticePendingExists = "PRIVACY_NOTICE_PENDING_EXISTS";

    /// <summary>409 · Rút một phiên bản thông báo đã hiệu lực.</summary>
    public const string PrivacyNoticeAlreadyEffective = "PRIVACY_NOTICE_ALREADY_EFFECTIVE";

    // ── USR · Người dùng và role (FR-USR-01, FR-USR-04) ─────────────────────────

    /// <summary>400 · Cấp hoặc thu hồi <c>Lecturer</c>/<c>Student</c> — hai role này chỉ import gán.</summary>
    public const string RoleNotGrantable = "ROLE_NOT_GRANTABLE";

    /// <summary>400 · Cấp <c>ProgramManager</c> cho tài khoản không có hồ sơ giảng viên.</summary>
    public const string ProgramManagerRequiresLecturer = "PROGRAM_MANAGER_REQUIRES_LECTURER";

    /// <summary>400 · Cấp <c>Admin</c> cho tài khoản có role <c>Student</c>.</summary>
    public const string AdminNotAllowedForStudent = "ADMIN_NOT_ALLOWED_FOR_STUDENT";

    /// <summary>409 · Thao tác làm hệ thống không còn Admin nào đang hoạt động.</summary>
    public const string LastActiveAdmin = "LAST_ACTIVE_ADMIN";

    /// <summary>409 · Tạo tài khoản với email đã có người dùng (<c>Users.Email</c> là khoá nghiệp vụ).</summary>
    public const string UserEmailTaken = "USER_EMAIL_TAKEN";

    /// <summary>409 · Đổi mã sinh viên sang mã đã có người giữ (<c>Students.StudentCode</c>).</summary>
    public const string StudentCodeTaken = "STUDENT_CODE_TAKEN";

    /// <summary>409 · Tạo hồ sơ giảng viên với mã đã có người giữ (<c>Lecturers.LecturerCode</c>).</summary>
    public const string LecturerCodeTaken = "LECTURER_CODE_TAKEN";

    /// <summary>400 · Admin cấp lại mật khẩu cho chính mình — phải tự đổi ở trang tài khoản.</summary>
    public const string OwnPasswordResetNotAllowed = "OWN_PASSWORD_RESET_NOT_ALLOWED";

    /// <summary>409 · GitHub username đang do một sinh viên khác giữ. Không nói là ai.</summary>
    public const string GitHubUsernameTaken = "GITHUB_USERNAME_TAKEN";

    /// <summary>409 · Gỡ GitHub username của sinh viên chưa khai.</summary>
    public const string GitHubUsernameNotSet = "GITHUB_USERNAME_NOT_SET";

    // ── USR · Báo cáo phân quyền (FR-USR-06) ────────────────────────────────────

    /// <summary>409 · Tải file của lần xuất còn <c>Queued</c> hoặc <c>Running</c>.</summary>
    public const string ReportNotReady = "REPORT_NOT_READY";

    /// <summary>409 · Tải file của lần xuất đã <c>Failed</c> — không có file nào.</summary>
    public const string ReportFailed = "REPORT_FAILED";

    // ── ACD · Kỳ học và các phần OGA (FR-ACD-01, FR-ACD-07) ─────────────────────

    /// <summary>409 · Mã kỳ đã có. <c>Code</c> là khoá nghiệp vụ của <c>Terms</c>.</summary>
    public const string TermCodeTaken = "TERM_CODE_TAKEN";

    /// <summary>409 · Xoá một kỳ đã có nhóm — FR-ACD-01 chỉ cho xoá kỳ chưa có nhóm.</summary>
    public const string TermHasTeams = "TERM_HAS_TEAMS";

    /// <summary>400 · <c>baselineDeadline</c> rơi ngoài khoảng <c>startDate</c>…<c>endDate</c> của kỳ.</summary>
    public const string BaselineDeadlineOutsideTerm = "BASELINE_DEADLINE_OUTSIDE_TERM";

    /// <summary>400 · Tổng trọng số bảy phần OGA khác 100 (FR-ACD-07).</summary>
    public const string OgaWeightSumInvalid = "OGA_WEIGHT_SUM_INVALID";

    /// <summary>423 · Kỳ đã có điểm OGA đầu tiên nên cấu hình OGA bị khoá (FR-ACD-07).</summary>
    public const string OgaComponentsLocked = "OGA_COMPONENTS_LOCKED";

    // ── ACD · Import (FR-ACD-02, FR-ACD-06) ────────────────────────────────────

    /// <summary>400 · Request <c>multipart</c> không có file nào.</summary>
    public const string ImportFileRequired = "IMPORT_FILE_REQUIRED";

    /// <summary>400 · File đọc được nhưng không có dòng dữ liệu nào.</summary>
    public const string ImportFileEmpty = "IMPORT_FILE_EMPTY";

    /// <summary>400 · File thiếu cột bắt buộc — thông điệp nêu rõ thiếu cột nào.</summary>
    public const string ImportFileMissingColumns = "IMPORT_FILE_MISSING_COLUMNS";

    // ── ACD · Nhóm (FR-ACD-03, FR-ACD-05) ─────────────────────────────────────

    /// <summary>409 · Mã đề tài đã có trong kỳ. Khoá nghiệp vụ là (kỳ, mã đề tài).</summary>
    public const string TeamProjectCodeTaken = "TEAM_PROJECT_CODE_TAKEN";

    /// <summary>400 · Nhóm không có ĐÚNG MỘT leader (BR-05, FR-ACD-03).</summary>
    public const string TeamLeaderRequired = "TEAM_LEADER_REQUIRED";

    /// <summary>400 · Vượt trần 2 GVHD mỗi nhóm (BR-13).</summary>
    public const string TeamTooManySupervisors = "TEAM_TOO_MANY_SUPERVISORS";

    /// <summary>400 · Có GVHD nhưng không chỉ định ai là GVHD chính (BR-13).</summary>
    public const string TeamPrimarySupervisorRequired = "TEAM_PRIMARY_SUPERVISOR_REQUIRED";

    /// <summary>409 · Sinh viên đã thuộc một nhóm khác của cùng kỳ — một sinh viên một nhóm mỗi kỳ.</summary>
    public const string StudentAlreadyInTeam = "STUDENT_ALREADY_IN_TEAM";

    /// <summary>423 · Mốc đầu tiên của kỳ đã mở đăng ký nên thành phần nhóm bị khoá (api doc §4.2).</summary>
    public const string TeamCompositionLocked = "TEAM_COMPOSITION_LOCKED";

    // ── ACD · Cấu hình mốc (FR-ACD-04) ────────────────────────────────────────

    /// <summary>409 · Kỳ đã có mốc ở thứ tự này. Khoá nghiệp vụ là (kỳ, thứ tự).</summary>
    public const string RoundSequenceTaken = "ROUND_SEQUENCE_TAKEN";
    public const string RoundDeleteBlocked = "ROUND_DELETE_BLOCKED";

    /// <summary>400 · Khung được chọn chưa <c>Published</c> (FR-ACD-04, BR-21).</summary>
    public const string FrameworkNotPublished = "FRAMEWORK_NOT_PUBLISHED";

    /// <summary>400 · Khung được chọn thuộc một <c>MilestoneType</c> khác (FR-ACD-04).</summary>
    public const string FrameworkMilestoneTypeMismatch = "FRAMEWORK_MILESTONE_TYPE_MISMATCH";

    /// <summary>400 · Mốc <c>SecondDefense</c> gửi lên <c>frameworkId</c> — nó kế thừa từ mốc nguồn (SRS §5.5.1).</summary>
    public const string FrameworkNotAllowedForSecondDefense = "FRAMEWORK_NOT_ALLOWED_FOR_SECOND_DEFENSE";

    /// <summary>400 · Mốc <c>SecondDefense</c> thiếu <c>sourceRoundId</c>.</summary>
    public const string SourceRoundRequired = "SOURCE_ROUND_REQUIRED";

    /// <summary>400 · Mốc KHÔNG phải <c>SecondDefense</c> gửi lên <c>sourceRoundId</c>.</summary>
    public const string SourceRoundNotAllowed = "SOURCE_ROUND_NOT_ALLOWED";

    /// <summary>400 · Mốc nguồn thuộc kỳ khác — FR-ACD-08 yêu cầu CÙNG KỲ.</summary>
    public const string SourceRoundNotInSameTerm = "SOURCE_ROUND_NOT_IN_SAME_TERM";

    /// <summary>
    /// 400 · Mốc nguồn không phải mốc binding. Mốc binding là mốc RA KẾT LUẬN, tức
    /// <c>OutcomeMode ≠ None</c> (SRS §5.5.1) — Review 1 và Review 2 không làm nguồn được.
    /// </summary>
    public const string SourceRoundNotBinding = "SOURCE_ROUND_NOT_BINDING";

    /// <summary>409 · Mốc không còn <c>Draft</c>/<c>SlotRegistration</c> nên cấu hình bị đóng (FR-ACD-04).</summary>
    public const string RoundNotConfigurable = "ROUND_NOT_CONFIGURABLE";

    /// <summary>400 · Tag tài liệu đang <c>IsActive = 0</c> — chỉ chọn tag đang hoạt động (FR-ACD-04).</summary>
    public const string ArtifactTypeInactive = "ARTIFACT_TYPE_INACTIVE";

    // ── ACD · Vòng đời mốc (FR-ACD-08) ────────────────────────────────────────

    /// <summary>409 · Nhảy cóc, hoặc quay lui ở chỗ không được quay lui (FR-ACD-08).</summary>
    public const string TransitionNotAllowed = "TRANSITION_NOT_ALLOWED";

    /// <summary>
    /// 409 · Bước đúng thứ tự nhưng chưa đủ điều kiện. Envelope kèm <c>blockers</c> —
    /// FR-ACD-08 yêu cầu LIỆT KÊ các mục còn thiếu, không chỉ từ chối.
    /// </summary>
    public const string TransitionPreconditionsNotMet = "TRANSITION_PRECONDITIONS_NOT_MET";

    /// <summary>423 · Mốc <c>Closed</c> là chỉ đọc (FR-ACD-08).</summary>
    public const string RoundClosed = "ROUND_CLOSED";

    // ── ACD · Clone chuỗi mốc (FR-ACD-09) ─────────────────────────────────────

    /// <summary>409 · Kỳ đích đã có mốc — FR-ACD-09 chỉ clone vào kỳ chưa có mốc nào.</summary>
    public const string TargetTermHasRounds = "TARGET_TERM_HAS_ROUNDS";

    /// <summary>400 · Kỳ nguồn không có mốc nào để clone.</summary>
    public const string SourceTermHasNoRounds = "SOURCE_TERM_HAS_NO_ROUNDS";

    /// <summary>409 · Chiến lược <c>LatestPublished</c> nhưng không có phiên bản <c>Published</c> nào cùng loại mốc.</summary>
    public const string FrameworkNoPublishedVersion = "FRAMEWORK_NO_PUBLISHED_VERSION";

    // ── REG · Phiên bản phiếu đăng ký (FR-REG-01…05) ──────────────────────────

    /// <summary>409 · Nhóm đã có bản v1.0. Mỗi nhóm nạp phiếu gốc đúng một lần (FR-REG-01).</summary>
    public const string RegistrationInitialVersionExists = "REGISTRATION_INITIAL_VERSION_EXISTS";

    /// <summary>423 · Sửa bản v1.0 — nó KHÔNG BAO GIỜ sửa được (BR-25).</summary>
    public const string RegistrationInitialVersionImmutable = "REGISTRATION_INITIAL_VERSION_IMMUTABLE";

    /// <summary>409 · Nhóm chưa có bản v1.0 nên chưa có gì để tạo phiên bản mới từ đó (FR-REG-02).</summary>
    public const string RegistrationInitialVersionMissing = "REGISTRATION_INITIAL_VERSION_MISSING";

    /// <summary>409 · Nhóm đã có baseline nên KHÔNG tạo phiên bản mới nữa (BR-25).</summary>
    public const string RegistrationBaselineExists = "REGISTRATION_BASELINE_EXISTS";

    /// <summary>409 · Nhóm đang có một bản chưa chốt — sửa bản đó thay vì tạo thêm (FR-REG-02).</summary>
    public const string RegistrationVersionPending = "REGISTRATION_VERSION_PENDING";

    /// <summary>409 · Bản này không còn ở <c>Draft</c> nên không sửa được (FR-REG-02).</summary>
    public const string RegistrationVersionNotDraft = "REGISTRATION_VERSION_NOT_DRAFT";

    /// <summary>400 · Một dòng Record of Changes không có action item cũng không có căn cứ (FR-REG-02).</summary>
    public const string RegistrationChangeReasonRequired = "REGISTRATION_CHANGE_REASON_REQUIRED";

    /// <summary>
    /// 400 · <c>reasonActionItemId</c> trỏ tới một mục cần xử lý không tồn tại, hoặc thuộc nhóm
    /// khác (FR-REG-02). Tách riêng khỏi <c>REGISTRATION_CHANGE_REASON_REQUIRED</c>: dòng CÓ căn
    /// cứ, nhưng căn cứ đó không dẫn về được.
    /// </summary>
    public const string RegistrationChangeReasonNotFound = "REGISTRATION_CHANGE_REASON_NOT_FOUND";

    /// <summary>400 · Request <c>multipart</c> gửi phiên bản phiếu không kèm file (FR-REG-03).</summary>
    public const string RegistrationFileRequired = "REGISTRATION_FILE_REQUIRED";

    /// <summary>400 · Gửi hoặc chốt baseline một phiên bản chưa khai tính năng nào (FR-REG-03, FR-REG-05).</summary>
    public const string RegistrationFeaturesRequired = "REGISTRATION_FEATURES_REQUIRED";

    /// <summary>409 · Tải file của một phiên bản chưa gửi lần nào nên chưa có file (FR-REG-04).</summary>
    public const string RegistrationVersionHasNoFile = "REGISTRATION_VERSION_HAS_NO_FILE";

    /// <summary>409 · File phiếu trên kho không còn khớp SHA-256 đã lưu (NFR-12).</summary>
    public const string RegistrationFileChecksumMismatch = "REGISTRATION_FILE_CHECKSUM_MISMATCH";

    /// <summary>409 · Duyệt hoặc trả lại một bản không ở <c>Submitted</c> (FR-REG-04).</summary>
    public const string RegistrationVersionNotSubmitted = "REGISTRATION_VERSION_NOT_SUBMITTED";

    /// <summary>400 · Trả lại mà không kèm nhận xét (FR-REG-04).</summary>
    public const string RegistrationReturnCommentRequired = "REGISTRATION_RETURN_COMMENT_REQUIRED";

    /// <summary>409 · Chốt baseline cho một bản chưa <c>Approved</c> (FR-REG-05).</summary>
    public const string RegistrationVersionNotApproved = "REGISTRATION_VERSION_NOT_APPROVED";

    /// <summary>409 · Kỳ chưa đặt <c>BaselineDeadline</c> nên chưa có mốc nào để so (FR-REG-05).</summary>
    public const string BaselineDeadlineNotSet = "BASELINE_DEADLINE_NOT_SET";

    /// <summary>400 · Đã quá hạn chốt baseline của kỳ (FR-REG-05, BR-25).</summary>
    public const string BaselineDeadlinePassed = "BASELINE_DEADLINE_PASSED";

    // ── REG · Sổ use case (FR-REG-06, 07) ─────────────────────────────────────

    /// <summary>409 · Mã use case đã có trong nhóm. Khoá nghiệp vụ là (nhóm, mã).</summary>
    public const string UseCaseCodeTaken = "USE_CASE_CODE_TAKEN";

    /// <summary>400 · Gắn use case vào tính năng không thuộc bản baseline của nhóm (FR-REG-06).</summary>
    public const string UseCaseFeatureNotInBaseline = "USE_CASE_FEATURE_NOT_IN_BASELINE";

    /// <summary>400 · Bỏ một use case mà không ghi chú lý do (FR-REG-06).</summary>
    public const string UseCaseChangeNoteRequired = "USE_CASE_CHANGE_NOTE_REQUIRED";

    /// <summary>423 · Bộ minh chứng của Hội đồng 1.1 đã niêm phong nên sổ use case chỉ đọc (FR-REG-06).</summary>
    public const string UseCasesLocked = "USE_CASES_LOCKED";

    // ── REG · Demo workflow (FR-REG-08, 09) ───────────────────────────────────

    /// <summary>409 · Mã workflow đã có trong nhóm.</summary>
    public const string DemoWorkflowCodeTaken = "DEMO_WORKFLOW_CODE_TAKEN";

    /// <summary>400 · Vượt trần số workflow mỗi nhóm (BR-26).</summary>
    public const string DemoWorkflowLimitReached = "DEMO_WORKFLOW_LIMIT_REACHED";

    /// <summary>400 · Workflow bao phủ một use case không thuộc nhóm đó (FR-REG-08).</summary>
    public const string DemoWorkflowUseCaseNotInTeam = "DEMO_WORKFLOW_USE_CASE_NOT_IN_TEAM";

    /// <summary>423 · Danh sách workflow đã chốt nên leader không đổi được nữa (FR-REG-09, BR-26).</summary>
    public const string DemoWorkflowsFrozen = "DEMO_WORKFLOWS_FROZEN";

    /// <summary>409 · Danh sách workflow đã chốt rồi — chốt lần hai không có nghĩa (FR-REG-09).</summary>
    public const string DemoWorkflowsAlreadyFrozen = "DEMO_WORKFLOWS_ALREADY_FROZEN";

    /// <summary>
    /// 400 · Chốt danh sách không thoả BR-26. Envelope kèm <c>blockers</c> — nói rõ thiếu gì,
    /// không chỉ từ chối.
    /// </summary>
    public const string DemoWorkflowsNotReadyToFreeze = "DEMO_WORKFLOWS_NOT_READY_TO_FREEZE";

    /// <summary>400 · Sửa một workflow đã chốt mà không ghi chú lý do (FR-REG-09).</summary>
    public const string DemoWorkflowChangeNoteRequired = "DEMO_WORKFLOW_CHANGE_NOTE_REQUIRED";

    // ── FWK · Khung đánh giá (FR-FWK-01…05, 07) ───────────────────────────────

    /// <summary>409 · Đã có khung mang cặp (<c>code</c>, <c>version</c>) này. Đó là khoá nghiệp vụ.</summary>
    public const string FrameworkCodeVersionTaken = "FRAMEWORK_CODE_VERSION_TAKEN";

    /// <summary>
    /// 423 · Khung đã <c>Published</c> hoặc <c>Archived</c> nên CHỈ ĐỌC (BR-21). Muốn đổi thì tạo
    /// phiên bản mới (FR-FWK-05).
    /// </summary>
    public const string FrameworkNotEditable = "FRAMEWORK_NOT_EDITABLE";

    /// <summary>409 · Publish một khung không còn ở <c>Draft</c>.</summary>
    public const string FrameworkAlreadyPublished = "FRAMEWORK_ALREADY_PUBLISHED";

    /// <summary>
    /// 400 · Khung chưa đủ điều kiện publish. Envelope kèm <c>blockers</c> — FR-FWK-04 yêu cầu
    /// LIỆT KÊ lý do, không chỉ từ chối.
    /// </summary>
    public const string FrameworkNotReadyToPublish = "FRAMEWORK_NOT_READY_TO_PUBLISH";

    /// <summary>409 · Mã khung này đã có một phiên bản <c>Draft</c> — sửa bản đó thay vì tạo thêm.</summary>
    public const string FrameworkDraftVersionExists = "FRAMEWORK_DRAFT_VERSION_EXISTS";

    /// <summary>400 · <c>passScoreThreshold</c> chỉ có nghĩa với khung <c>DefenseCommittee</c>.</summary>
    public const string FrameworkPassScoreThresholdNotAllowed = "FRAMEWORK_PASS_SCORE_THRESHOLD_NOT_ALLOWED";

    /// <summary>400 · So sánh một khung với chính nó.</summary>
    public const string FrameworkDiffSameVersion = "FRAMEWORK_DIFF_SAME_VERSION";

    /// <summary>400 · So sánh hai khung khác mã — FR-FWK-07 so các PHIÊN BẢN của cùng một mã.</summary>
    public const string FrameworkDiffCodeMismatch = "FRAMEWORK_DIFF_CODE_MISMATCH";

    /// <summary>409 · Mã nhận định đã có trong khung. Khoá nghiệp vụ là (khung, mã).</summary>
    public const string ClaimCodeTaken = "CLAIM_CODE_TAKEN";

    /// <summary>400 · Khai mức trần ở khung KHÔNG phải <c>EligibilityCommittee</c> (FR-FWK-04).</summary>
    public const string ClaimCeilingNotAllowed = "CLAIM_CEILING_NOT_ALLOWED";

    /// <summary>400 · Nguồn <c>Derived</c> không có <c>checkKey</c> (FR-FWK-02).</summary>
    public const string ClaimSourceCheckKeyRequired = "CLAIM_SOURCE_CHECK_KEY_REQUIRED";

    /// <summary>400 · <c>checkKey</c> không có trong danh mục quy tắc, metric hay kiểm tra AI (FR-FWK-02).</summary>
    public const string ClaimSourceCheckKeyUnknown = "CLAIM_SOURCE_CHECK_KEY_UNKNOWN";

    /// <summary>400 · Nguồn Industry AI cho nhận định <c>Individual</c> (BR-22).</summary>
    public const string ClaimSourceAiNotAllowedForIndividual = "CLAIM_SOURCE_AI_NOT_ALLOWED_FOR_INDIVIDUAL";

    /// <summary>400 · Khai thành phần điểm ở khung KHÔNG phải <c>DefenseCommittee</c> (FR-FWK-01 [v1.1]).</summary>
    public const string ScoreComponentsNotAllowed = "SCORE_COMPONENTS_NOT_ALLOWED";

    /// <summary>400 · Tổng <c>weightPercent</c> của một khung khác 100 (FR-FWK-01 [v1.1]).</summary>
    public const string ScoreComponentWeightSumInvalid = "SCORE_COMPONENT_WEIGHT_SUM_INVALID";

    // ── SCH · Khuôn slot và slot (FR-SCH-01, FR-SCH-02) ───────────────────────

    /// <summary>400 · Hai khuôn slot trong ngày chồng giờ nhau (FR-SCH-01).</summary>
    public const string SlotTemplateOverlap = "SLOT_TEMPLATE_OVERLAP";

    /// <summary>409 · Không còn khuôn slot nào đang hoạt động nên không sinh được slot (FR-SCH-02).</summary>
    public const string NoActiveSlotTemplate = "NO_ACTIVE_SLOT_TEMPLATE";

    /// <summary>409 · Mốc đã có slot ở đúng giờ đó — khoá nghiệp vụ là (mốc, giờ bắt đầu).</summary>
    public const string TimeSlotAlreadyExists = "TIME_SLOT_ALREADY_EXISTS";

    /// <summary>400 · Slot gửi lên không thuộc mốc đang thao tác (FR-SCH-03, FR-SCH-04).</summary>
    public const string TimeSlotNotInRound = "TIME_SLOT_NOT_IN_ROUND";

    /// <summary>409 · Mốc đã xếp lịch nên không xoá hay sinh thêm slot được (FR-SCH-02).</summary>
    public const string TimeSlotsLocked = "TIME_SLOTS_LOCKED";

    // ── SCH · Đăng ký lịch rảnh (FR-SCH-03, FR-SCH-04) ────────────────────────

    /// <summary>409 · Mốc không ở <c>SlotRegistration</c> nên cửa sổ đăng ký rảnh chưa/đã đóng.</summary>
    public const string SlotRegistrationClosed = "SLOT_REGISTRATION_CLOSED";

    /// <summary>400 · Đã quá hạn chung đăng ký slot của mốc (BR-04).</summary>
    public const string SlotRegistrationDeadlinePassed = "SLOT_REGISTRATION_DEADLINE_PASSED";

    /// <summary>400 · Nhóm không khai ĐÚNG <c>RequiredTeamSlots</c> slot (BR-04).</summary>
    public const string TeamSlotCountInvalid = "TEAM_SLOT_COUNT_INVALID";

    // ── SCH · Lần chạy xếp lịch (FR-SCH-05, FR-SCH-06, FR-SCH-09) ─────────────

    /// <summary>409 · Mốc không ở <c>Scheduling</c> nên chưa/không còn chạy xếp lịch được.</summary>
    public const string RoundNotScheduling = "ROUND_NOT_SCHEDULING";

    /// <summary>409 · Áp dụng một lần chạy không ở <c>Succeeded</c> (FR-SCH-06).</summary>
    public const string ScheduleRunNotSucceeded = "SCHEDULE_RUN_NOT_SUCCEEDED";

    /// <summary>409 · Lần chạy này đã được áp dụng rồi (FR-SCH-06).</summary>
    public const string ScheduleRunAlreadyApplied = "SCHEDULE_RUN_ALREADY_APPLIED";

    /// <summary>409 · Pha này đã có một lần chạy khác được áp dụng — mỗi pha chỉ một (FR-SCH-06).</summary>
    public const string SchedulePhaseAlreadyApplied = "SCHEDULE_PHASE_ALREADY_APPLIED";

    /// <summary>409 · Chạy pha 2 khi pha 1 chưa có lần chạy được áp dụng (FR-SCH-09).</summary>
    public const string SchedulePhase1NotApplied = "SCHEDULE_PHASE1_NOT_APPLIED";

    // ── SCH · Hội đồng và lượt review (FR-SCH-07, 12, 13) ─────────────────────

    /// <summary>409 · Mã hội đồng đã có trong mốc. Khoá nghiệp vụ là (mốc, mã).</summary>
    public const string CouncilCodeTaken = "COUNCIL_CODE_TAKEN";

    /// <summary>
    /// 400 · Thành phần hội đồng hoặc việc xếp nhóm vi phạm ràng buộc cứng. Envelope kèm
    /// <c>blockers</c> — mỗi phần tử nêu mã <c>H1</c>…<c>H9</c>, vì FR-SCH-05 đòi giải thích được.
    /// </summary>
    public const string ScheduleConstraintViolated = "SCHEDULE_CONSTRAINT_VIOLATED";

    /// <summary>409 · Xoá một hội đồng còn lượt review treo vào (FR-SCH-07).</summary>
    public const string CouncilHasSessions = "COUNCIL_HAS_SESSIONS";

    /// <summary>409 · Thay thành viên khi hội đồng đã có lượt không còn <c>Scheduled</c> (FR-SCH-13).</summary>
    public const string CouncilNotReplaceable = "COUNCIL_NOT_REPLACEABLE";

    /// <summary>409 · Lượt đã <c>Completed</c> — không huỷ, không xếp lại (FR-SCH-12).</summary>
    public const string SessionAlreadyCompleted = "SESSION_ALREADY_COMPLETED";

    /// <summary>409 · Lượt đã <c>Cancelled</c> — huỷ lần hai hoặc xếp lại không có nghĩa (FR-SCH-12).</summary>
    public const string SessionAlreadyCancelled = "SESSION_ALREADY_CANCELLED";

    /// <summary>
    /// 409 · Huỷ lượt khi quyết định của mốc đã <c>Approved</c>/<c>Published</c> (FR-SCH-12).
    /// Khác <c>SESSION_ALREADY_COMPLETED</c>: chính lượt vẫn mở được, nhưng kết quả của mốc đã
    /// chốt dựa trên nó nên huỷ sẽ bỏ lại một quyết định không còn nguồn quan sát.
    /// </summary>
    public const string SessionDecisionAlreadyApproved = "SESSION_DECISION_ALREADY_APPROVED";

    /// <summary>409 · Vị trí trong council slot đã có nhóm khác, hoặc slot đã đủ nhóm (H5, BR-11).</summary>
    public const string CouncilSlotCapacityReached = "COUNCIL_SLOT_CAPACITY_REACHED";

    // ── SCH · Phòng (FR-SCH-08, FR-SCH-09) ────────────────────────────────────

    /// <summary>409 · Mã phòng đã có. <c>Code</c> là khoá nghiệp vụ của <c>Rooms</c>.</summary>
    public const string RoomCodeTaken = "ROOM_CODE_TAKEN";

    /// <summary>400 · Gán một phòng đang <c>IsActive = 0</c> (FR-SCH-08).</summary>
    public const string RoomInactive = "ROOM_INACTIVE";

    /// <summary>409 · Phòng đã có hội đồng khác ở slot đó — một phòng một hội đồng mỗi slot.</summary>
    public const string RoomOccupied = "ROOM_OCCUPIED";

    // ── SCH · Công bố lịch (FR-SCH-10) ────────────────────────────────────────

    /// <summary>
    /// 409 · Công bố khi chưa đủ điều kiện. Envelope kèm <c>blockers</c> — FR-SCH-10 đòi liệt kê
    /// cái còn thiếu (chưa áp dụng pha 1, hoặc còn nhóm chưa có lượt).
    /// </summary>
    public const string ScheduleNotReadyToPublish = "SCHEDULE_NOT_READY_TO_PUBLISH";

    // ── EVD · Tag tài liệu (FR-EVD-06) ────────────────────────────────────────

    /// <summary>409 · Mã tag đã có. <c>Code</c> là khoá chính của <c>ArtifactTypes</c>.</summary>
    public const string ArtifactTypeCodeTaken = "ARTIFACT_TYPE_CODE_TAKEN";

    // ── EVD · Bộ minh chứng (FR-EVD-01, 04, 08) ───────────────────────────────

    /// <summary>409 · Mốc chưa mở cửa sổ nộp nên nhóm chưa có bộ minh chứng nào.</summary>
    public const string SubmissionWindowNotOpen = "SUBMISSION_WINDOW_NOT_OPEN";

    /// <summary>423 · Bộ minh chứng đã niêm phong — CHỈ ĐỌC, không bao giờ đổi (BR-19).</summary>
    public const string SubmissionSealed = "SUBMISSION_SEALED";

    /// <summary>423 · Đã quá <c>LockAt</c> nên không tải lên hay huỷ finalize được nữa (BR-18).</summary>
    public const string SubmissionLockPassed = "SUBMISSION_LOCK_PASSED";

    /// <summary>409 · Bộ minh chứng không còn ở <c>Draft</c> nên không nhận tài liệu mới (FR-EVD-01).</summary>
    public const string SubmissionNotDraft = "SUBMISSION_NOT_DRAFT";

    /// <summary>409 · Finalize một bộ không ở <c>Draft</c>, hoặc huỷ finalize một bộ không ở <c>Finalized</c>.</summary>
    public const string SubmissionStateConflict = "SUBMISSION_STATE_CONFLICT";

    /// <summary>400 · Nhóm chưa tải lên tài liệu nào nên không có gì để finalize (FR-EVD-04).</summary>
    public const string SubmissionEmpty = "SUBMISSION_EMPTY";

    // ── EVD · Tải tài liệu (FR-EVD-01, 03) ────────────────────────────────────

    /// <summary>400 · Request <c>multipart</c> không có file nào và cũng không có <c>externalUrl</c>.</summary>
    public const string ArtifactContentRequired = "ARTIFACT_CONTENT_REQUIRED";

    /// <summary>400 · Tag đang <c>IsActive = 0</c> — chỉ tải lên với tag đang hoạt động.</summary>
    public const string ArtifactTypeInactiveForUpload = "ARTIFACT_TYPE_INACTIVE_FOR_UPLOAD";

    /// <summary>
    /// 415 · Chữ ký file KHÔNG khớp phần mở rộng (NFR-07) — dấu hiệu một file bị đổi tên.
    /// Tách khỏi <see cref="UnsupportedMediaType"/> vì nguyên nhân khác hẳn: ở đây loại file nằm
    /// trong danh sách cho phép, chỉ nội dung không phải thứ nó khai.
    /// </summary>
    public const string ArtifactSignatureMismatch = "ARTIFACT_SIGNATURE_MISMATCH";

    /// <summary>409 · File trên kho không còn khớp SHA-256 đã lưu (NFR-12) — dữ liệu đã bị hỏng.</summary>
    public const string ArtifactChecksumMismatch = "ARTIFACT_CHECKSUM_MISMATCH";

    /// <summary>409 · Tài liệu này là liên kết ngoài, không có file để tải xuống.</summary>
    public const string ArtifactHasNoFile = "ARTIFACT_HAS_NO_FILE";

    // ── EVD · Repository GitHub (FR-EVD-07) ───────────────────────────────────

    /// <summary>400 · Đường dẫn repository không đúng dạng <c>owner/name</c> hoặc URL GitHub.</summary>
    public const string RepositoryUrlInvalid = "REPOSITORY_URL_INVALID";

    /// <summary>400 · Hệ thống không đọc được repository đó — nhóm phải cấp quyền hoặc sửa đường dẫn.</summary>
    public const string RepositoryNotAccessible = "REPOSITORY_NOT_ACCESSIBLE";

    /// <summary>409 · Một nhóm KHÁC đã khai repository này. Không nói là nhóm nào.</summary>
    public const string RepositoryTakenByAnotherTeam = "REPOSITORY_TAKEN_BY_ANOTHER_TEAM";

    // ── OBS · Quan sát nhận định (FR-OBS-01, 04) ──────────────────────────────

    /// <summary>423 · Quan sát Internal thành CHỈ ĐỌC khi bộ minh chứng đã niêm phong (BR-40).</summary>
    public const string ObservationSealed = "OBSERVATION_SEALED";

    /// <summary>400 · Nhận định không thuộc khung của mốc đang ghi.</summary>
    public const string ClaimNotInRoundFramework = "CLAIM_NOT_IN_ROUND_FRAMEWORK";

    /// <summary>
    /// 400 · Nhận định này KHÔNG có nguồn ghi tay ở trụ đang ghi — nguồn của trụ đó là
    /// <c>Derived</c>, do FR-TRI-01 tính (<c>ClaimSources.Origin</c>).
    /// </summary>
    public const string ClaimSourceNotManual = "CLAIM_SOURCE_NOT_MANUAL";

    /// <summary>400 · Giá trị không dùng được cho <c>ValueType</c> của nhận định.</summary>
    public const string ClaimValueInvalid = "CLAIM_VALUE_INVALID";

    /// <summary>
    /// 400 · Nhận định <c>Individual</c> thiếu <c>studentId</c>, hoặc nhận định <c>Team</c> lại
    /// gửi <c>studentId</c>. Mã riêng vì hai chiều sai này đến từ hai lỗi hiểu khác nhau.
    /// </summary>
    public const string ClaimStudentScopeMismatch = "CLAIM_STUDENT_SCOPE_MISMATCH";

    /// <summary>400 · Sửa quan sát External SAU khi khoá thì bắt buộc có ghi chú (FR-OBS-04).</summary>
    public const string JudgmentNoteRequired = "JUDGMENT_NOTE_REQUIRED";

    // ── OBS · Bảng đóng góp (FR-OBS-02) ───────────────────────────────────────

    /// <summary>400 · Tổng tỉ lệ đóng góp của nhóm không bằng 100 (FR-OBS-02).</summary>
    public const string ContributionShareSumInvalid = "CONTRIBUTION_SHARE_SUM_INVALID";

    /// <summary>400 · Bảng đóng góp thiếu hoặc thừa thành viên so với danh sách nhóm.</summary>
    public const string ContributionMembersMismatch = "CONTRIBUTION_MEMBERS_MISMATCH";

    // ── OBS · Điểm OGA (FR-OBS-03) ────────────────────────────────────────────

    /// <summary>
    /// 423 · Phần OGA đã khoá vì buổi Council của nhóm đã bắt đầu — Report 1–6 khoá tại Council
    /// 1.1, Report 7 khoá tại Council 1.2 (SRS §5.4 #9).
    /// </summary>
    public const string OgaScoresLocked = "OGA_SCORES_LOCKED";

    // ── OBS · Kết quả demo và lỗi demo (FR-OBS-05, 06) ────────────────────────

    /// <summary>400 · Use case hoặc workflow không thuộc nhóm của lượt review này.</summary>
    public const string DemoTargetNotInTeam = "DEMO_TARGET_NOT_IN_TEAM";

    // ── OBS · Điểm danh (FR-OBS-07) ───────────────────────────────────────────

    /// <summary>400 · Sinh viên được điểm danh không thuộc nhóm của lượt review.</summary>
    public const string AttendanceStudentNotInTeam = "ATTENDANCE_STUDENT_NOT_IN_TEAM";

    // ── OBS · Vòng đời lượt review (FR-OBS-10) ────────────────────────────────

    /// <summary>409 · Mở buổi khi lượt không còn ở <c>Scheduled</c>, hoặc đã <c>Cancelled</c>.</summary>
    public const string ReviewSessionNotOpenable = "REVIEW_SESSION_NOT_OPENABLE";

    /// <summary>409 · Mở buổi khi bộ minh chứng của nhóm chưa niêm phong (FR-OBS-10).</summary>
    public const string SubmissionNotSealed = "SUBMISSION_NOT_SEALED";

    /// <summary>409 · Thao tác cần lượt đang <c>InProgress</c>.</summary>
    public const string ReviewSessionNotInProgress = "REVIEW_SESSION_NOT_IN_PROGRESS";

    /// <summary>409 · Đánh giá ban đầu đã khoá — không khoá lại được (BR-31).</summary>
    public const string JudgmentsAlreadyLocked = "JUDGMENTS_ALREADY_LOCKED";

    /// <summary>409 · Đóng buổi khi chưa khoá đánh giá ban đầu (FR-OBS-10).</summary>
    public const string JudgmentsNotLocked = "JUDGMENTS_NOT_LOCKED";

    /// <summary>409 · Đóng buổi khi chưa điểm danh đủ thành viên nhóm (FR-OBS-10).</summary>
    public const string AttendanceIncomplete = "ATTENDANCE_INCOMPLETE";

    // ── OBS · Biên bản đồng thời (FR-OBS-11) ──────────────────────────────────

    /// <summary>409 · Biên bản thành chỉ đọc khi lượt đã <c>Completed</c> hoặc <c>Cancelled</c>.</summary>
    public const string MinutesReadOnly = "MINUTES_READ_ONLY";

    /// <summary>423 · Biên bản khoá vì quyết định của mốc đã <c>Approved</c> (FR-OBS-11).</summary>
    public const string MinutesLockedByDecision = "MINUTES_LOCKED_BY_DECISION";

    /// <summary>
    /// 428 · Thiếu header <c>If-Match</c> ở một thao tác sửa bắt buộc có nó.
    /// </summary>
    /// <remarks>
    /// 428 chứ không 400: RFC 6585 đặt status này đúng cho <i>"server yêu cầu request có điều
    /// kiện"</i>, và nó nói cho client biết cách sửa (gửi lại kèm <c>If-Match</c>) thay vì chỉ nói
    /// request sai.
    /// </remarks>
    public const string PreconditionRequired = "PRECONDITION_REQUIRED";

    /// <summary>
    /// 409 · Dòng biên bản đã bị người khác sửa — trả kèm nội dung hiện hành, KHÔNG ghi đè
    /// (FR-OBS-11).
    /// </summary>
    public const string MinuteEntryConflict = "MINUTE_ENTRY_CONFLICT";

    // ── OBS · Hồ sơ minh chứng (FR-OBS-08) ────────────────────────────────────

    /// <summary>409 · Hồ sơ minh chứng chỉ sinh được sau khi niêm phong (FR-OBS-08).</summary>
    public const string DossierNotAvailable = "DOSSIER_NOT_AVAILABLE";

    /// <summary>
    /// 409 · Kỳ chưa cấu hình phần OGA nào nên chưa nhập điểm được (FR-ACD-07 là tiền đề của
    /// FR-OBS-03).
    /// </summary>
    /// <remarks>
    /// Mã riêng, không dùng lại <c>OGA_COMPONENTS_LOCKED</c>: ở đó cấu hình đã có và bị khoá, ở
    /// đây nó còn chưa tồn tại. Hai việc người dùng phải làm khác nhau — một bên là chờ, một bên
    /// là nhờ PM khai cấu hình.
    /// </remarks>
    public const string OgaComponentsNotConfigured = "OGA_COMPONENTS_NOT_CONFIGURED";

    /// <summary>400 · Gửi điểm cho một phần OGA không có trong cấu hình của kỳ (FR-OBS-03).</summary>
    public const string OgaComponentNotInTerm = "OGA_COMPONENT_NOT_IN_TERM";

    // ── ANL · Analytics Engine (FR-ANL-01…04) ─────────────────────────────────

    /// <summary>
    /// 409 · Nhóm chưa khai repository đang hoạt động nên không có gì để đồng bộ hay chụp
    /// (FR-EVD-07 là tiền đề của FR-ANL-01).
    /// </summary>
    /// <remarks>
    /// Mã riêng, không dùng lại <c>NOT_FOUND</c>: nhóm TỒN TẠI và người gọi được phép biết điều
    /// đó; thứ còn thiếu là một bước mà chính nhóm phải làm, và thông điệp phải nói đúng bước đó.
    /// </remarks>
    public const string RepositoryNotRegistered = "REPOSITORY_NOT_REGISTERED";

    /// <summary>
    /// 503 · GitHub lỗi hoặc quá hạn mức nên lần đồng bộ theo yêu cầu không chạy được
    /// (FR-ANL-01, NFR-10).
    /// </summary>
    /// <remarks>
    /// Chỉ đường ĐỒNG BỘ THEO YÊU CẦU trả mã này — người bấm nút phải biết nó không chạy. Job nền
    /// và việc chụp lúc niêm phong thì KHÔNG ném: chúng ghi snapshot <c>Failed</c> và để quan sát
    /// Industry thành <c>Unavailable</c> (BR-34), vì niêm phong không được bị chặn.
    /// </remarks>
    public const string AnalyticsProviderUnavailable = "ANALYTICS_PROVIDER_UNAVAILABLE";

    /// <summary>
    /// 429 · Lần đồng bộ theo yêu cầu trước đó còn quá gần (FR-ANL-01 <i>"aware of rate
    /// limits"</i>).
    /// </summary>
    /// <remarks>
    /// Mã riêng chứ không dùng <c>RATE_LIMITED</c> của hạn mức HTTP: nguyên nhân khác hẳn — ở đây
    /// không ai lạm dụng API của TriAssess, chỉ là hạn mức của GITHUB phải được tôn trọng. Hai
    /// nguyên nhân thì hai thông điệp (CLAUDE.md §3.2).
    /// </remarks>
    public const string RepositorySyncTooSoon = "REPOSITORY_SYNC_TOO_SOON";

    /// <summary>
    /// 409 · Bộ minh chứng chưa niêm phong nên chưa có snapshot nào của nó (FR-ANL-02).
    /// </summary>
    public const string AnalyticsSnapshotNotAvailable = "ANALYTICS_SNAPSHOT_NOT_AVAILABLE";

    // ── AI · AI Assessment (FR-AI-01…05) ──────────────────────────────────────

    /// <summary>409 · AI đang TẮT cho kỳ này nên không chạy được (FR-AI-05, BR-34).</summary>
    /// <remarks>
    /// Mã riêng chứ không dùng <see cref="AiProviderNotConfigured"/>: tắt là một QUYẾT ĐỊNH của
    /// Admin, chưa nối là một việc chưa làm của người vận hành. Hai nguyên nhân thì hai thông điệp
    /// (CLAUDE.md §3.2), và chỉ một trong hai là thứ người dùng có thể nhờ ai đó sửa.
    /// </remarks>
    public const string AiDisabledForTerm = "AI_DISABLED_FOR_TERM";

    /// <summary>409 · Hệ thống chưa khai khoá của nhà cung cấp LLM nên chưa chạy được.</summary>
    public const string AiProviderNotConfigured = "AI_PROVIDER_NOT_CONFIGURED";

    /// <summary>
    /// 409 · Bộ minh chứng chưa niêm phong nên chưa chạy AI được (BR-14).
    /// </summary>
    /// <remarks>
    /// Mã riêng, không dùng lại <see cref="SubmissionNotSealed"/> của OBS: ở đó niêm phong là điều
    /// kiện để MỞ buổi hội đồng, ở đây nó là điều kiện để AI đọc một bộ tài liệu cố định. Hai việc
    /// khác nhau nên frontend hiện hai thông điệp khác nhau.
    /// </remarks>
    public const string AiSubmissionNotSealed = "AI_SUBMISSION_NOT_SEALED";

    /// <summary>409 · Đã có một lần chạy đang chờ hoặc đang chạy cho bộ minh chứng này.</summary>
    /// <remarks>
    /// Chặn chạy song song thay vì xếp hàng: hai run cùng lúc trên cùng một bộ sẽ ghi hai bộ quan
    /// sát Industry cho cùng một nhận định, và dòng nào thắng là do thứ tự lưu quyết định — tức là
    /// kết quả của nhóm phụ thuộc vào may mắn.
    /// </remarks>
    public const string AiRunInProgress = "AI_RUN_IN_PROGRESS";

    /// <summary>409 · Mốc đã dùng hết hạn mức token (NFR-27).</summary>
    public const string AiBudgetExceeded = "AI_BUDGET_EXCEEDED";

    /// <summary>409 · Khung của mốc không khai nguồn Industry AI nào nên không có gì để chạy.</summary>
    /// <remarks>
    /// Không phải lỗi dữ liệu: một khung hoàn toàn được phép không dùng AI. Nhưng người bấm nút
    /// phải biết vì sao không có gì xảy ra, thay vì nhận một run <c>Succeeded</c> rỗng.
    /// </remarks>
    public const string AiNoChecksInFramework = "AI_NO_CHECKS_IN_FRAMEWORK";

    /// <summary>409 · Nhận xét này đã được xác nhận hoặc bỏ qua rồi (FR-AI-04).</summary>
    /// <remarks>
    /// Một lần đã xét KHÔNG xét lại: tỉ lệ <c>Confirmed</c> trên tổng đã xét là số đo của NFR-22,
    /// và nó không còn là một phép đo nếu đổi được mỗi lần ai đó đổi ý.
    /// </remarks>
    public const string AiFindingAlreadyReviewed = "AI_FINDING_ALREADY_REVIEWED";

    // ── TRI · Kết quả nhận định và xung đột (FR-TRI-02, FR-TRI-04) ────────────

    /// <summary>409 · Kết quả này không ở <c>Conflict</c> nên không có gì để chốt (FR-TRI-04).</summary>
    public const string ClaimResultNotInConflict = "CLAIM_RESULT_NOT_IN_CONFLICT";

    /// <summary>400 · Giá trị chốt không nằm trong khoảng các trụ đã ghi (BR-41).</summary>
    /// <remarks>
    /// BR-41 là quy tắc <i>xác minh một phần</i>: hội đồng chọn GIỮA các bằng chứng đã có, họ
    /// không đưa thêm một giá trị thứ tư. Một giá trị ngoài khoảng đó nghĩa là hội đồng đang tự đo
    /// lại, và khi đó không còn nguồn nào giải thích được con số cuối.
    /// </remarks>
    public const string ResolutionValueOutOfRange = "RESOLUTION_VALUE_OUT_OF_RANGE";

    // ── TRI · Quyết định mốc (FR-TRI-06, 08, 09) ──────────────────────────────

    /// <summary>409 · Mốc này không ra kết luận nên không tính được gợi ý (BR-27).</summary>
    public const string OutcomeModeNotClaimCeiling = "OUTCOME_MODE_NOT_CLAIM_CEILING";

    /// <summary>409 · Mốc này không dùng ma trận điểm (FR-TRI-13, MSG-TRI-04).</summary>
    public const string OutcomeModeNotScoreMatrix = "OUTCOME_MODE_NOT_SCORE_MATRIX";

    /// <summary>409 · Quyết định không còn ở <c>Draft</c> nên là chỉ đọc (FR-TRI-06).</summary>
    public const string DecisionNotEditable = "DECISION_NOT_EDITABLE";

    /// <summary>409 · Nhóm này đã có quyết định ở mốc này.</summary>
    public const string DecisionAlreadyExists = "DECISION_ALREADY_EXISTS";

    /// <summary>409 · Thao tác này cần quyết định ở một trạng thái khác.</summary>
    public const string DecisionStatusInvalid = "DECISION_STATUS_INVALID";

    /// <summary>400 · Hội đồng chọn kết luận TỐT HƠN gợi ý (BR-28, MSG-TRI-02).</summary>
    /// <remarks>
    /// <b>Đây là mã lỗi quan trọng nhất của module.</b> BR-28 nói rõ <i>"there is no leniency"</i>
    /// và đặc tả yêu cầu backend ép nó — không phải giao diện. Mã riêng chứ không dùng
    /// <see cref="BusinessRuleViolated"/> chung, vì frontend phải hiện được đúng mức trần nào đang
    /// chặn.
    /// </remarks>
    public const string OutcomeBetterThanSuggested = "OUTCOME_BETTER_THAN_SUGGESTED";

    /// <summary>400 · Chọn kết luận xấu hơn gợi ý mà không ghi lý do (MSG-TRI-03).</summary>
    public const string OutcomeNoteRequired = "OUTCOME_NOTE_REQUIRED";

    /// <summary>400 · Kết luận của sinh viên tốt hơn kết luận của nhóm (BR-35).</summary>
    public const string StudentOutcomeBetterThanTeam = "STUDENT_OUTCOME_BETTER_THAN_TEAM";

    /// <summary>
    /// 400 · <c>PassWithRevisions</c> mà thiếu hạn sửa hoặc thiếu mục bắt buộc (FR-TRI-06).
    /// </summary>
    public const string RevisionPlanRequired = "REVISION_PLAN_REQUIRED";

    /// <summary>
    /// 400 · Còn nhận định BẮT BUỘC ở <c>Pending</c> hoặc <c>Conflict</c> (BR-32, MSG-TRI-01).
    /// </summary>
    public const string MandatoryClaimsUnsettled = "MANDATORY_CLAIMS_UNSETTLED";

    /// <summary>400 · Chưa đủ kết luận của từng sinh viên để gửi duyệt (FR-TRI-06).</summary>
    public const string StudentOutcomesIncomplete = "STUDENT_OUTCOMES_INCOMPLETE";

    /// <summary>409 · Người gọi đã ký quyết định này rồi (FR-TRI-08).</summary>
    public const string DecisionAlreadySigned = "DECISION_ALREADY_SIGNED";

    /// <summary>400 · Từ chối quyết định mà không có nhận xét (FR-TRI-08).</summary>
    public const string RejectionCommentRequired = "REJECTION_COMMENT_REQUIRED";

    // ── TRI · Mục cần xử lý (FR-TRI-07, 11, 12) ───────────────────────────────

    /// <summary>409 · Mục này không nhận trả lời ở trạng thái hiện tại (FR-TRI-11).</summary>
    public const string ActionItemNotOpenForResponse = "ACTION_ITEM_NOT_OPEN_FOR_RESPONSE";

    /// <summary>400 · Nhóm gửi trả lời sau hạn (FR-TRI-11).</summary>
    public const string ActionItemPastDue = "ACTION_ITEM_PAST_DUE";

    /// <summary>409 · Mục chưa có trả lời nào để xác minh (FR-TRI-12).</summary>
    public const string ActionItemNotSubmitted = "ACTION_ITEM_NOT_SUBMITTED";

    /// <summary>400 · Từ chối một trả lời mà không ghi chú (FR-TRI-12) ⚠ SRS §5.4 #10.</summary>
    public const string VerificationNoteRequired = "VERIFICATION_NOTE_REQUIRED";

    // ── TRI · Ma trận điểm Council 1.2 (FR-TRI-13) ────────────────────────────

    /// <summary>400 · Điểm vượt <c>MaxScore</c> của thành phần (FR-TRI-13).</summary>
    public const string DefenseScoreOutOfRange = "DEFENSE_SCORE_OUT_OF_RANGE";

    /// <summary>400 · Thành phần điểm không thuộc khung của mốc.</summary>
    public const string ScoreComponentNotInFramework = "SCORE_COMPONENT_NOT_IN_FRAMEWORK";

    /// <summary>400 · <c>studentId</c> không khớp <c>ScoreScope</c> của thành phần.</summary>
    public const string ScoreComponentScopeMismatch = "SCORE_COMPONENT_SCOPE_MISMATCH";

    /// <summary>400 · Còn ô trong ma trận thiếu điểm của một thành viên (MSG-TRI-05).</summary>
    public const string DefenseScoresIncomplete = "DEFENSE_SCORES_INCOMPLETE";

    /// <summary>409 · Khung chưa khai ngưỡng đạt nên không kết luận được (FR-TRI-13).</summary>
    public const string PassThresholdNotConfigured = "PASS_THRESHOLD_NOT_CONFIGURED";

    /// <summary>409 · Mốc ra kết luận nhưng không có khung riêng để chấm (Council 2).</summary>
    public const string RoundCriteriaNotConfigured = "ROUND_CRITERIA_NOT_CONFIGURED";

    // ── TRI · Chuyển sang Council 2 (FR-TRI-14) ───────────────────────────────

    /// <summary>409 · Mốc đích không phải mốc Council 2 (FR-TRI-14).</summary>
    public const string RoundNotSecondDefense = "ROUND_NOT_SECOND_DEFENSE";

    /// <summary>409 · Quyết định nguồn chưa công bố nên chưa chuyển được (FR-TRI-14).</summary>
    public const string SourceDecisionNotPublished = "SOURCE_DECISION_NOT_PUBLISHED";

    /// <summary>409 · Quyết định nguồn không cho kết quả nào cần làm lại (FR-TRI-14).</summary>
    public const string NoCarryOverCandidates = "NO_CARRY_OVER_CANDIDATES";

    /// <summary>409 · Hạng mục này đã được chuyển sang mốc đích rồi.</summary>
    public const string CarryOverAlreadyExists = "CARRY_OVER_ALREADY_EXISTS";

    // ── USR · Cấu hình hệ thống (FR-USR-02) ───────────────────────────────────

    /// <summary>404 · Không có khoá cấu hình nào tên như vậy (FR-USR-02).</summary>
    /// <remarks>
    /// Mã riêng chứ không dùng <see cref="NotFound"/> chung: danh mục khoá là hữu hạn và biết
    /// trước, nên thông điệp nói được <i>"khoá này không tồn tại"</i> thay vì <i>"không tìm
    /// thấy"</i>.
    /// </remarks>
    public const string SettingNotFound = "SETTING_NOT_FOUND";

    /// <summary>400 · Giá trị không đúng dạng của khoá đó (FR-USR-02).</summary>
    public const string SettingValueInvalid = "SETTING_VALUE_INVALID";
}
