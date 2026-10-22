namespace TriAssess.Application.Common.Errors;

/// <summary>
/// Nhà máy sinh lỗi của module AUTH. Gom vào một chỗ để <c>code</c>, <c>title</c> và <c>detail</c>
/// của cùng một lỗi không bao giờ khác nhau giữa hai handler.
/// </summary>
/// <remarks>
/// Mỗi method dưới đây tương ứng ĐÚNG MỘT dòng trong bảng lỗi của
/// <c>docs/triassess-api-v1.0.md</c> §3. Thêm lỗi mới thì thêm vào cả hai nơi.
/// </remarks>
public static class AuthErrors
{
    // ── FR-AUTH-01 · Google OAuth ────────────────────────────────────────────────

    /// <summary>400 · <c>redirectUri</c> không nằm trong danh sách cho phép ở cấu hình server.</summary>
    public static BadRequestException RedirectUriNotAllowed(string redirectUri) => new(
        ErrorCodes.RedirectUriNotAllowed,
        "Địa chỉ chuyển hướng không được phép",
        "redirectUri phải khớp chính xác một giá trị đã khai ở cấu hình Google:AllowedRedirectUris.",
        internalReason: $"RedirectUri={redirectUri}");

    /// <summary>400 · <c>state</c> không tồn tại, đã dùng, hoặc đã quá thời hạn.</summary>
    public static BadRequestException InvalidState(string internalReason) => new(
        ErrorCodes.InvalidState,
        "Phiên đăng nhập không hợp lệ hoặc đã hết hạn",
        "Hãy quay lại trang đăng nhập và bắt đầu lại.",
        internalReason);

    /// <summary>400 · Google từ chối <c>code</c>, hoặc <c>id_token</c> không xác thực được.</summary>
    public static BadRequestException GoogleExchangeFailed(string internalReason) => new(
        ErrorCodes.GoogleExchangeFailed,
        "Không xác thực được với Google",
        "Google không chấp nhận mã xác thực này. Hãy thử đăng nhập lại.",
        internalReason);

    /// <summary>
    /// 403 · Google xác thực thành công nhưng email không có trong hệ thống (BR-20).
    /// Nói thẳng được: người dùng đã xác thực nên họ biết rõ email của chính mình.
    /// </summary>
    public static ForbiddenException AccountNotProvisioned(string email, string? internalReason = null) => new(
        ErrorCodes.AccountNotProvisioned,
        "Tài khoản chưa được cấp quyền",
        "Email này không có trong danh sách đã import của kỳ nào. Liên hệ Program Manager của chương trình.",
        internalReason: internalReason is null ? $"Email={email}" : $"Email={email}; {internalReason}");

    /// <summary>403 · Tài khoản tồn tại nhưng đã bị vô hiệu hoá (BR-20).</summary>
    public static ForbiddenException AccountInactive(int userId) => new(
        ErrorCodes.AccountInactive,
        "Tài khoản đã bị vô hiệu hoá",
        "Liên hệ quản trị viên nếu bạn cho rằng đây là sai sót.",
        internalReason: $"UserId={userId}");

    /// <summary>
    /// 403 · Google trả về một tài khoản thuộc tên miền không được phép.
    /// Chỉ áp khi cấu hình <c>Google:AllowedHostedDomain</c> có giá trị.
    /// </summary>
    public static ForbiddenException HostedDomainNotAllowed(string? actualDomain, string expectedDomain) => new(
        ErrorCodes.AccountNotProvisioned,
        "Tài khoản chưa được cấp quyền",
        $"Hệ thống chỉ nhận tài khoản thuộc tên miền {expectedDomain}.",
        internalReason: $"HostedDomain={actualDomain ?? "(none)"}; Expected={expectedDomain}");

    // ── FR-AUTH-02 · Token ───────────────────────────────────────────────────────

    /// <summary>401 · Refresh token không tồn tại, đã hết hạn, hoặc đã bị thu hồi.</summary>
    public static UnauthenticatedException RefreshTokenInvalid(string internalReason) => new(
        ErrorCodes.RefreshTokenInvalid,
        "Phiên đã kết thúc",
        "Hãy đăng nhập lại.",
        internalReason);

    /// <summary>
    /// 401 · Token đã bị xoay vòng nhưng được dùng lại — dấu hiệu token bị đánh cắp.
    /// Handler phải THU HỒI CẢ CHUỖI trước khi ném lỗi này (FR-AUTH-02).
    /// </summary>
    public static UnauthenticatedException RefreshTokenReused(int userId) => new(
        ErrorCodes.RefreshTokenReused,
        "Phiên đã bị thu hồi vì lý do an toàn",
        "Token này đã được thay thế trước đó nhưng vẫn được dùng lại, nên toàn bộ phiên của tài khoản đã bị thu hồi. Hãy đăng nhập lại.",
        internalReason: $"UserId={userId}");

    // ── FR-AUTH-04 · Đăng nhập mật khẩu ──────────────────────────────────────────

    /// <summary>
    /// 401 · Đăng nhập mật khẩu thất bại. MỘT MÃ DUY NHẤT cho bốn nguyên nhân —
    /// FR-AUTH-04 yêu cầu thông báo không tiết lộ email có tồn tại hay không.
    /// Lý do chính xác đi vào <paramref name="internalReason"/> và chỉ ra log.
    /// </summary>
    /// <param name="internalReason">
    /// <c>EmailNotFound</c> · <c>NoPasswordSet</c> · <c>PasswordMismatch</c> · <c>AccountInactive</c>.
    /// </param>
    public static UnauthenticatedException InvalidCredentials(string internalReason) => new(
        ErrorCodes.InvalidCredentials,
        "Email hoặc mật khẩu không đúng",
        null,
        internalReason);

    /// <summary>423 · Khoá tạm sau khi sai quá số lần cho phép (NFR-06).</summary>
    public static LockedException AccountLocked(DateTime lockoutEndAtUtc, DateTime utcNow)
    {
        var minutes = Math.Max(1, (int)Math.Ceiling((lockoutEndAtUtc - utcNow).TotalMinutes));
        return new LockedException(
            ErrorCodes.AccountLocked,
            "Tài khoản tạm thời bị khoá",
            $"Thử lại sau {minutes} phút.",
            new Dictionary<string, object?> { ["lockoutEndAt"] = lockoutEndAtUtc });
    }

    // ── FR-AUTH-03 · Đặt và đổi mật khẩu ─────────────────────────────────────────

    /// <summary>400 · Tài khoản đã có mật khẩu nhưng request không gửi <c>currentPassword</c>.</summary>
    public static BadRequestException CurrentPasswordRequired() => new(
        ErrorCodes.CurrentPasswordRequired,
        "Cần mật khẩu hiện tại",
        "Tài khoản này đã có mật khẩu, nên phải gửi currentPassword để đổi.");

    /// <summary>401 · <c>currentPassword</c> không đúng.</summary>
    public static UnauthenticatedException CurrentPasswordIncorrect() => new(
        ErrorCodes.InvalidCredentials,
        "Mật khẩu hiện tại không đúng",
        null,
        internalReason: "CurrentPasswordMismatch");

    // ── FR-AUTH-05 · Đặt lại mật khẩu ────────────────────────────────────────────

    /// <summary>
    /// 400 · Token đặt lại mật khẩu không dùng được. MỘT MÃ DUY NHẤT cho ba nguyên nhân —
    /// nói rõ "đã dùng" cho biết token đó từng tồn tại.
    /// </summary>
    /// <param name="internalReason"><c>TokenNotFound</c> · <c>TokenExpired</c> · <c>TokenAlreadyUsed</c>.</param>
    public static BadRequestException ResetTokenInvalid(string internalReason) => new(
        ErrorCodes.ResetTokenInvalid,
        "Liên kết đặt lại mật khẩu không hợp lệ hoặc đã hết hạn",
        "Liên kết chỉ dùng được một lần và có hiệu lực 30 phút. Hãy yêu cầu một liên kết mới.",
        internalReason);

    // ── BR-38 · Thông báo xử lý dữ liệu ──────────────────────────────────────────

    /// <summary>403 · Chưa xác nhận phiên bản thông báo hiện hành — màn chặn của BR-38.</summary>
    public static ForbiddenException PrivacyNoticeRequired(int currentVersion, int? acknowledgedVersion) => new(
        ErrorCodes.PrivacyNoticeRequired,
        "Cần xác nhận thông báo xử lý dữ liệu",
        $"Bạn phải đọc và xác nhận thông báo xử lý dữ liệu phiên bản {currentVersion} trước khi dùng hệ thống.",
        internalReason: $"Current={currentVersion}; Acknowledged={acknowledgedVersion?.ToString() ?? "(none)"}",
        extensions: new Dictionary<string, object?>
        {
            ["currentVersion"] = currentVersion,
            ["acknowledgedVersion"] = acknowledgedVersion,
        });

    /// <summary>400 · Xác nhận một phiên bản không phải phiên bản hiện hành, cũng không phải phiên bản chờ.</summary>
    public static BadRequestException NoticeVersionMismatch(int submitted, int current) => new(
        ErrorCodes.NoticeVersionMismatch,
        "Phiên bản thông báo không khớp",
        $"Bạn gửi phiên bản {submitted} nhưng phiên bản hiện hành là {current}. Hãy tải lại trang.",
        extensions: new Dictionary<string, object?> { ["currentVersion"] = current });
}
