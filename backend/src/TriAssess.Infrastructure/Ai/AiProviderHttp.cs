namespace TriAssess.Infrastructure.Ai;

/// <summary>Tiện ích HTTP dùng chung cho các client nhà cung cấp LLM.</summary>
internal static class AiProviderHttp
{
    /// <summary>
    /// Đọc thông điệp lỗi của nhà cung cấp để GHI LOG; không bao giờ ném và không bao giờ ra
    /// response.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Bắt buộc phải có, vì nếu không thì một mã <c>400</c> là không gỡ được: nhà cung cấp dùng
    /// cùng một mã cho hết credit, sai tên model, <c>max_tokens</c> vượt trần và prompt quá dài,
    /// và bốn nguyên nhân đó cần bốn cách sửa khác nhau. Log là nhật ký của người vận hành, không
    /// phải response, nên nó không rơi vào lý do trả ra API của chính hệ thống.
    /// </para>
    /// <para>
    /// Cắt còn 1 000 ký tự: thông điệp lỗi của nhà cung cấp vốn ngắn, phần dài bất thường là dấu
    /// hiệu response không phải lỗi chuẩn và cũng không đáng đổ hết vào log.
    /// </para>
    /// </remarks>
    internal static async Task<string> ReadErrorBodyAsync(
        HttpResponseMessage response,
        CancellationToken cancellationToken)
    {
        try
        {
            var body = await response.Content.ReadAsStringAsync(cancellationToken);

            if (string.IsNullOrWhiteSpace(body)) return "(body rỗng)";

            return body.Length > 1000 ? body[..1000] + "…" : body;
        }
        catch (Exception ex) when (ex is HttpRequestException or IOException or TaskCanceledException)
        {
            return $"(không đọc được body: {ex.GetType().Name})";
        }
    }
}
