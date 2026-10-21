namespace TriAssess.Application.Common.Abstractions;

/// <summary>
/// Đọc thông báo xử lý dữ liệu đang hiệu lực từ <c>SystemSettings</c>.
/// </summary>
/// <remarks>
/// Tách ra interface riêng vì màn chặn của BR-38 cần phiên bản hiện hành ở MỌI request —
/// implementation cache lại để không truy vấn settings mỗi lần.
/// </remarks>
public interface IPrivacyNoticeProvider
{
    /// <summary>
    /// Thông báo đang hiệu lực.
    /// </summary>
    /// <exception cref="Errors.AppException">
    /// <c>PRIVACY_NOTICE_NOT_CONFIGURED</c> khi chưa có <c>privacy.notice_version</c> trong settings —
    /// đây là lỗi cấu hình của Admin, không phải lỗi của người dùng.
    /// </exception>
    Task<PrivacyNoticeContent> GetCurrentAsync(CancellationToken cancellationToken);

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
    Task<bool> HasAcknowledgedAsync(int userId, string version, CancellationToken cancellationToken);

    /// <summary>Xoá cache sau khi Admin publish phiên bản mới.</summary>
    void InvalidateCache();
}

/// <summary>Một phiên bản của thông báo xử lý dữ liệu.</summary>
/// <param name="Version">Ví dụ <c>"1.2"</c>.</param>
/// <param name="ContentMarkdown">Nội dung, định dạng Markdown.</param>
/// <param name="EffectiveAtUtc">Thời điểm bắt đầu hiệu lực; <c>null</c> nếu Admin không khai.</param>
public sealed record PrivacyNoticeContent(string Version, string ContentMarkdown, DateTime? EffectiveAtUtc);

/// <summary>Bản xác nhận gần nhất của một người dùng.</summary>
/// <param name="Version">Phiên bản thông báo đã xác nhận.</param>
/// <param name="ResearchConsent">Đồng ý tham gia nghiên cứu ở bản xác nhận này (FR-USR-05 [v1.1]).</param>
public sealed record LastAcknowledgement(string Version, bool ResearchConsent);
