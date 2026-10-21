namespace TriAssess.Application.Common.Models;

/// <summary>
/// Phiên đăng nhập trả về cho frontend. Response của FR-AUTH-01, FR-AUTH-02 và FR-AUTH-04 —
/// ba endpoint khác nhau nhưng CÙNG hình dạng, nên DTO này nằm ở <c>Common/Models</c>.
/// </summary>
/// <remarks>Khớp <c>AuthSession</c> ở <c>docs/triassess-api-v1.0.md</c> §3.1.</remarks>
public sealed record AuthSessionDto
{
    /// <summary>JWT. Frontend gửi ở header <c>Authorization: Bearer {accessToken}</c>.</summary>
    public required string AccessToken { get; init; }

    /// <summary>Luôn là <c>"Bearer"</c>.</summary>
    public string TokenType { get; init; } = "Bearer";

    /// <summary>Số GIÂY còn hiệu lực của access token. Mặc định 900 = 15 phút.</summary>
    public required int ExpiresIn { get; init; }

    /// <summary>Frontend nên refresh TRƯỚC mốc này 60 giây.</summary>
    public required DateTime AccessTokenExpiresAt { get; init; }

    /// <summary>Chuỗi đối chiếu, KHÔNG phải JWT. Database chỉ lưu SHA-256 của nó.</summary>
    public required string RefreshToken { get; init; }

    /// <summary>7 ngày kể từ lúc phát.</summary>
    public required DateTime RefreshTokenExpiresAt { get; init; }

    public required UserSummaryDto User { get; init; }

    public required PrivacyNoticeStateDto PrivacyNotice { get; init; }
}

/// <summary>Thông tin tối thiểu về người vừa đăng nhập, đủ để frontend dựng menu.</summary>
public sealed record UserSummaryDto
{
    public required int Id { get; init; }
    public required string Email { get; init; }
    public required string FullName { get; init; }

    /// <summary>Tập con của <c>Admin</c>, <c>ProgramManager</c>, <c>Lecturer</c>, <c>Student</c>. Một người giữ nhiều role là bình thường (BR-01).</summary>
    public required IReadOnlyList<string> Roles { get; init; }

    /// <summary>
    /// <c>true</c> ở lần <c>GoogleSubjectId</c> vừa được lưu — frontend có thể dẫn sinh viên
    /// tới bước khai GitHub username. Ở <c>/auth/refresh</c> và <c>/auth/login</c> luôn <c>false</c>.
    /// </summary>
    public required bool IsFirstSignIn { get; init; }
}

/// <summary>
/// Trạng thái xác nhận thông báo xử lý dữ liệu của người gọi (BR-38).
/// </summary>
/// <remarks>
/// <see cref="AcknowledgementRequired"/> là <c>true</c> thì frontend PHẢI đưa người dùng tới màn
/// chặn — mọi endpoint khác sẽ trả <c>403 PRIVACY_NOTICE_REQUIRED</c>.
/// </remarks>
public sealed record PrivacyNoticeStateDto
{
    /// <summary>Phiên bản hiện hành.</summary>
    public required int CurrentVersion { get; init; }

    /// <summary>
    /// Phiên bản của bản xác nhận GẦN NHẤT; <c>null</c> nghĩa là chưa bao giờ xác nhận. Có thể lớn
    /// hơn <see cref="CurrentVersion"/> nếu người dùng đã xác nhận trước phiên bản chờ.
    /// </summary>
    public required int? AcknowledgedVersion { get; init; }

    /// <summary>Chưa xác nhận ĐÚNG phiên bản hiện hành — không suy từ <see cref="AcknowledgedVersion"/>.</summary>
    public required bool AcknowledgementRequired { get; init; }

    /// <summary>
    /// Đồng ý cho dữ liệu được dùng trong nghiên cứu, theo bản xác nhận gần nhất; <c>false</c> nếu
    /// chưa xác nhận bao giờ. KHÔNG ảnh hưởng màn chặn (FR-USR-05 [v1.1]).
    /// </summary>
    public required bool ResearchConsent { get; init; }

    /// <summary>Phiên bản chờ hiệu lực — nhắc, không chặn (FR-USR-05, SRS 1.2). <c>null</c> nếu không có.</summary>
    public required UpcomingPrivacyNoticeStateDto? Upcoming { get; init; }
}

/// <summary>Phiên bản thông báo chờ hiệu lực, ở dạng trạng thái (không có nội dung).</summary>
public sealed record UpcomingPrivacyNoticeStateDto
{
    public required int Version { get; init; }
    public required DateTime EffectiveAt { get; init; }

    /// <summary>Người gọi đã xác nhận trước phiên bản này chưa.</summary>
    public required bool Acknowledged { get; init; }
}
