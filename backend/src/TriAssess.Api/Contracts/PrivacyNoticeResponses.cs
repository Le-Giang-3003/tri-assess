using TriAssess.Application.PrivacyNotice.Queries;

namespace TriAssess.Api.Contracts;

/// <summary>
/// Phần <c>data</c> của <c>GET /privacy-notice/acknowledgements</c> (FR-USR-05, api doc §4.1.10).
/// </summary>
/// <remarks>
/// Tồn tại riêng vì đây là endpoint danh sách DUY NHẤT có field tổng hợp ngoài trang hiện tại:
/// <c>page</c>, <c>pageSize</c>, <c>totalItems</c>, <c>totalPages</c> đi vào <c>meta.pagination</c>
/// theo quy ước chung, nên <c>data</c> chỉ còn ba con số tổng hợp và <c>items</c>.
/// </remarks>
public sealed record PrivacyNoticeAcknowledgementPayload
{
    public required int Version { get; init; }

    /// <summary>Tổng tài khoản đang hoạt động đã xác nhận — KHÔNG phụ thuộc bộ lọc.</summary>
    public required int AcknowledgedCount { get; init; }

    /// <summary>Tổng tài khoản đang hoạt động chưa xác nhận — KHÔNG phụ thuộc bộ lọc.</summary>
    public required int NotAcknowledgedCount { get; init; }

    public required IReadOnlyList<PrivacyNoticeAcknowledgementItemDto> Items { get; init; }
}
