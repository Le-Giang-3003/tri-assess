namespace TriAssess.Application.Common.Abstractions;

/// <summary>
/// Đọc thông báo xử lý dữ liệu từ <c>PrivacyNoticeVersions</c>: phiên bản hiện hành, phiên bản chờ,
/// và trạng thái xác nhận của một người dùng.
/// </summary>
/// <remarks>
/// Tách ra interface riêng vì màn chặn của BR-38 cần phiên bản hiện hành ở MỌI request —
/// implementation cache danh sách phiên bản để không truy vấn mỗi lần. Phiên bản nào là hiện
/// hành thì tính theo đồng hồ ở mỗi lần gọi, nên tới <c>EffectiveAt</c> là đổi ngay mà không cần
/// ai ghi gì (FR-USR-05).
/// </remarks>
public interface IPrivacyNoticeProvider
{
    /// <summary>
    /// Phiên bản hiện hành: phiên bản chưa rút có <c>EffectiveAt</c> muộn nhất mà đã tới.
    /// </summary>
    /// <exception cref="Errors.AppException">
    /// <c>PRIVACY_NOTICE_NOT_CONFIGURED</c> khi chưa có phiên bản nào hiệu lực — lỗi cấu hình lúc
    /// deploy (seeder luôn tạo phiên bản 1), không phải lỗi của người dùng.
    /// </exception>
    Task<PrivacyNoticeContent> GetCurrentAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Phiên bản chờ hiệu lực, hoặc <c>null</c>. Người dùng xác nhận trước được nhưng chưa bị chặn.
    /// </summary>
    Task<PrivacyNoticeContent?> GetUpcomingAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Bản xác nhận GẦN NHẤT của người dùng — phiên bản và trạng thái đồng ý nghiên cứu —
    /// hoặc <c>null</c> nếu chưa bao giờ xác nhận.
    /// </summary>
    /// <remarks>
    /// Không cache: kết quả thay đổi ngay khi người dùng bấm xác nhận hoặc đổi ý về nghiên cứu,
    /// và đây chỉ là một lần tra theo <c>UserId</c> của <c>PrivacyNoticeAcknowledgements</c>.
    /// </remarks>
    Task<LastAcknowledgement?> GetLastAcknowledgementAsync(int userId, CancellationToken cancellationToken);

    /// <summary>Người dùng đã xác nhận ĐÚNG phiên bản <paramref name="version"/> hay chưa.</summary>
    Task<bool> HasAcknowledgedAsync(int userId, int version, CancellationToken cancellationToken);

    /// <summary>Xoá cache sau khi Admin đăng hoặc rút một phiên bản.</summary>
    void InvalidateCache();
}

/// <summary>Một phiên bản của thông báo xử lý dữ liệu, ở dạng người dùng đọc.</summary>
/// <param name="Version">Số phiên bản, ví dụ <c>2</c>.</param>
/// <param name="ContentMarkdown">Nội dung, định dạng Markdown.</param>
/// <param name="EffectiveAtUtc">Thời điểm bắt đầu hiệu lực.</param>
public sealed record PrivacyNoticeContent(int Version, string ContentMarkdown, DateTime EffectiveAtUtc);

/// <summary>Bản xác nhận gần nhất của một người dùng.</summary>
/// <param name="Version">Phiên bản thông báo đã xác nhận.</param>
/// <param name="ResearchConsent">Đồng ý tham gia nghiên cứu ở bản xác nhận này (FR-USR-05 [v1.1]).</param>
public sealed record LastAcknowledgement(int Version, bool ResearchConsent);
