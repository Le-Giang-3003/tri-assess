namespace TriAssess.Application.Common.Errors;

/// <summary>
/// Lỗi của module USR (FR-USR-01, 04, 05, 06). Mỗi nguyên nhân một mã riêng (CLAUDE.md §3.2) —
/// danh sách đầy đủ ở api doc §4.1.
/// </summary>
public static class UserErrors
{
    // ── FR-USR-01 · Role ─────────────────────────────────────────────────────────

    /// <summary>400 · <c>Lecturer</c>, <c>Student</c> chỉ do import gán (SRS §3.3).</summary>
    public static BusinessRuleException RoleNotGrantable(string role) => new(
        $"Role {role} chỉ được gán qua import danh sách (FR-ACD-02, FR-ACD-06); Admin chỉ cấp và thu hồi Admin, ProgramManager.",
        ErrorCodes.RoleNotGrantable,
        "Role này không cấp tay được");

    /// <summary>400 · <c>ProgramManager</c> chỉ cấp cho giảng viên đã import (FR-USR-01).</summary>
    public static BusinessRuleException ProgramManagerRequiresLecturer() => new(
        "ProgramManager chỉ cấp cho tài khoản có hồ sơ giảng viên đã import (FR-USR-01).",
        ErrorCodes.ProgramManagerRequiresLecturer,
        "Tài khoản không phải giảng viên");

    /// <summary>400 · Sinh viên là đối tượng được đánh giá, không giữ quyền Admin.</summary>
    public static BusinessRuleException AdminNotAllowedForStudent() => new(
        "Không cấp Admin cho tài khoản sinh viên: sinh viên là đối tượng được đánh giá, Admin đọc được audit log và cấu hình của hội đồng.",
        ErrorCodes.AdminNotAllowedForStudent,
        "Không cấp Admin cho sinh viên");

    /// <summary>409 · Thao tác làm hệ thống không còn Admin nào đang hoạt động.</summary>
    public static ConflictException LastActiveAdmin() => new(
        "Đây là Admin cuối cùng đang hoạt động. Cấp Admin cho một tài khoản khác trước.",
        ErrorCodes.LastActiveAdmin,
        "Không thể bỏ Admin cuối cùng");

    /// <summary>409 · Email đã có tài khoản. Nói rõ email vì chỉ Admin gọi được endpoint này.</summary>
    public static ConflictException UserEmailTaken(string email) => new(
        $"Email {email} đã có tài khoản. Tra ở danh sách người dùng rồi cấp role cho tài khoản đó.",
        ErrorCodes.UserEmailTaken,
        "Email đã có tài khoản");

    /// <summary>409 · Mã sinh viên đã có người giữ.</summary>
    public static ConflictException StudentCodeTaken(string studentCode) => new(
        $"Mã sinh viên {studentCode} đã thuộc một tài khoản khác.",
        ErrorCodes.StudentCodeTaken,
        "Mã sinh viên đã tồn tại");

    /// <summary>409 · Mã giảng viên đã có người giữ.</summary>
    public static ConflictException LecturerCodeTaken(string lecturerCode) => new(
        $"Mã giảng viên {lecturerCode} đã thuộc một tài khoản khác.",
        ErrorCodes.LecturerCodeTaken,
        "Mã giảng viên đã tồn tại");

    /// <summary>400 · Tự đổi mật khẩu phải nhập mật khẩu hiện tại (FR-AUTH-03), không đi đường này.</summary>
    public static BusinessRuleException OwnPasswordResetNotAllowed() => new(
        "Không cấp lại mật khẩu cho chính mình. Đổi mật khẩu ở trang tài khoản của bạn.",
        ErrorCodes.OwnPasswordResetNotAllowed,
        "Không cấp lại mật khẩu cho chính mình");

    // ── FR-USR-04 · GitHub username ──────────────────────────────────────────────

    /// <summary>409 · Username đang do sinh viên khác giữ. Không nói là ai — chỉ Admin tra được.</summary>
    public static ConflictException GitHubUsernameTaken() => new(
        "GitHub username này đang được một sinh viên khác khai. Nếu đây là tài khoản GitHub của bạn, hãy báo Admin.",
        ErrorCodes.GitHubUsernameTaken,
        "GitHub username đã có người khai");

    /// <summary>409 · Gỡ username của sinh viên chưa khai.</summary>
    public static ConflictException GitHubUsernameNotSet() => new(
        "Sinh viên này chưa khai GitHub username nên không có gì để gỡ.",
        ErrorCodes.GitHubUsernameNotSet,
        "Chưa khai GitHub username");

    // ── FR-USR-05 · Phiên bản thông báo ─────────────────────────────────────────

    /// <summary>409 · Tối đa một phiên bản chờ hiệu lực.</summary>
    public static ConflictException PrivacyNoticePendingExists(int pendingVersion) => new(
        $"Phiên bản {pendingVersion} đang chờ hiệu lực. Rút nó trước rồi đăng lại.",
        ErrorCodes.PrivacyNoticePendingExists,
        "Đã có phiên bản chờ hiệu lực",
        new Dictionary<string, object?> { ["pendingVersion"] = pendingVersion });

    /// <summary>409 · Phiên bản đã hiệu lực thì là bằng chứng, không rút được.</summary>
    public static ConflictException PrivacyNoticeAlreadyEffective(int version) => new(
        $"Phiên bản {version} đã hiệu lực nên không rút được. Đăng một phiên bản mới thay nó.",
        ErrorCodes.PrivacyNoticeAlreadyEffective,
        "Phiên bản đã hiệu lực");

    // ── FR-USR-06 · Báo cáo phân quyền ──────────────────────────────────────────

    /// <summary>409 · File chưa dựng xong. Client poll <c>GET /reports/permission/{id}</c> rồi tải lại.</summary>
    public static ConflictException ReportNotReady(string status) => new(
        $"Báo cáo đang ở trạng thái {status}, chưa có file để tải. Thử lại khi trạng thái là Succeeded.",
        ErrorCodes.ReportNotReady,
        "Báo cáo chưa sẵn sàng",
        new Dictionary<string, object?> { ["currentStatus"] = status });

    /// <summary>409 · Lần xuất đã lỗi nên không có file. Tạo một lần xuất mới.</summary>
    public static ConflictException ReportFailed() => new(
        "Lần xuất này đã lỗi nên không có file. Hãy tạo một lần xuất mới.",
        ErrorCodes.ReportFailed,
        "Lần xuất báo cáo đã lỗi");

    // ── FR-USR-02 · Cấu hình hệ thống ───────────────────────────────────────────

    /// <summary>404 · Khoá cấu hình không có trong danh mục.</summary>
    /// <remarks>
    /// Danh mục khoá là ĐÓNG (<c>SystemSettingCatalog</c>): không có endpoint tạo khoá mới, vì một
    /// khoá gõ sai sẽ sống mãi trong bảng mà không code nào đọc nó.
    /// </remarks>
    public static NotFoundException SettingNotFound(string key) => new("khoá cấu hình", key);

    /// <summary>400 · Giá trị không đúng dạng của khoá.</summary>
    public static BusinessRuleException SettingValueInvalid(string key, string valueType) => new(
        valueType switch
        {
            "Boolean" => $"Khoá {key} nhận giá trị `true` hoặc `false`.",
            "Integer" => $"Khoá {key} nhận một số nguyên không âm.",
            _ => $"Khoá {key} nhận một chuỗi không rỗng.",
        },
        ErrorCodes.SettingValueInvalid,
        "Giá trị cấu hình không hợp lệ",
        new Dictionary<string, object?>
        {
            ["settingKey"] = key,
            ["settingValueType"] = valueType,
        });
}
