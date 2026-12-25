using TriAssess.Domain.Evidence;

namespace TriAssess.Api.Contracts;

/// <summary>NFR-07 · Trần kích thước request của các endpoint nhận file.</summary>
/// <remarks>
/// ASP.NET Core mặc định cắt request ở 30.000.000 byte, nên file 30–50 MB mà NFR-07 cho phép bị từ chối
/// trước khi tới handler. Chỉ gắn cho endpoint nhận file; các endpoint khác giữ trần mặc định.
/// </remarks>
public static class UploadLimits
{
    /// <summary>Trần của file cộng 1 MB cho phần khung multipart và các field đi kèm.</summary>
    public const long MaxRequestBytes = ArtifactFileRules.MaxFileBytes + (1024 * 1024);
}
