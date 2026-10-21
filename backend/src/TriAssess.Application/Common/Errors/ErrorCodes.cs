namespace TriAssess.Application.Common.Errors;

/// <summary>
/// Toàn bộ mã lỗi của API. Đây là HỢP ĐỒNG với frontend — frontend bắt theo <c>code</c>,
/// không bắt theo <c>title</c>.
/// </summary>
/// <remarks>
/// Quy tắc: MỖI NGUYÊN NHÂN MỘT MÃ RIÊNG. Không gộp nhiều nguyên nhân vào một mã chung chung
/// (CLAUDE.md §3.2). Hai ngoại lệ có chủ ý ở §3.3 — <see cref="InvalidCredentials"/> và
/// <see cref="ResetTokenInvalid"/> — gộp nhiều nguyên nhân vì đặc tả yêu cầu chống dò thông tin.
/// <para>Danh sách này phải trùng với <c>docs/triassess-api-v1.0.md</c> §1.5 và §3.</para>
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

    /// <summary>409 · GitHub username đang do một sinh viên khác giữ. Không nói là ai.</summary>
    public const string GitHubUsernameTaken = "GITHUB_USERNAME_TAKEN";

    /// <summary>409 · Gỡ GitHub username của sinh viên chưa khai.</summary>
    public const string GitHubUsernameNotSet = "GITHUB_USERNAME_NOT_SET";
}
