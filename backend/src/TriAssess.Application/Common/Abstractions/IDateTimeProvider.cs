namespace TriAssess.Application.Common.Abstractions;

/// <summary>
/// Nguồn thời gian duy nhất của ứng dụng. Handler KHÔNG gọi <c>DateTime.UtcNow</c> trực tiếp —
/// nếu gọi thì không test được hết hạn token, khoá tạm 15 phút, hay <c>LockAt</c>.
/// </summary>
/// <remarks>Mọi thời gian trong hệ thống là UTC (Database Design §0).</remarks>
public interface IDateTimeProvider
{
    DateTime UtcNow { get; }
}
