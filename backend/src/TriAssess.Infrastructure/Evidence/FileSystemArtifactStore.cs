using System.Security.Cryptography;
using Microsoft.Extensions.Options;
using TriAssess.Application.Common.Abstractions;

namespace TriAssess.Infrastructure.Evidence;

/// <summary>Cấu hình kho file minh chứng, bind từ section <c>Artifacts</c>.</summary>
public sealed class ArtifactStorageOptions
{
    public const string SectionName = "Artifacts";

    /// <summary>
    /// Thư mục giữ file minh chứng. Để trống thì dùng <c>{BaseDirectory}/App_Data/artifacts</c>.
    /// </summary>
    /// <remarks>
    /// <b>Phải nằm NGOÀI web root</b> (NFR-07). <c>App_Data</c> không được
    /// <c>UseStaticFiles</c> phục vụ, nên mặc định đã thoả; khi deploy thật thì trỏ sang một volume
    /// riêng để sao lưu được độc lập.
    /// </remarks>
    public string? RootPath { get; set; }
}

/// <summary>
/// Giữ file minh chứng trên ĐĨA và tính SHA-256 trong CHÍNH lượt ghi — hiện thực của
/// <see cref="IArtifactStore"/>.
/// </summary>
/// <remarks>
/// <para>
/// Cùng khuôn với <c>FileSystemRegistrationFormStore</c> và cùng ba lý do: băm trong một lượt đọc
/// (stream của <c>multipart</c> không bảo đảm tua lại được), tên trên đĩa là GUID (tên người dùng
/// gửi có thể chứa <c>..</c>), và thư mục con theo tháng (một kỳ sinh hàng trăm file).
/// </para>
/// <para>
/// Khác ở <see cref="ComputeSha256Async"/>: file minh chứng là thứ hệ thống cam kết không đổi
/// (BR-19), nên nó phải băm lại được để KIỂM LẠI khi tải xuống (NFR-12). File phiếu đăng ký không
/// có yêu cầu đó.
/// </para>
/// </remarks>
public sealed class FileSystemArtifactStore : IArtifactStore
{
    private readonly string _rootPath;

    public FileSystemArtifactStore(IOptions<ArtifactStorageOptions> options)
    {
        _rootPath = string.IsNullOrWhiteSpace(options.Value.RootPath)
            ? Path.Combine(AppContext.BaseDirectory, "App_Data", "artifacts")
            : options.Value.RootPath;

        Directory.CreateDirectory(_rootPath);
    }

    public async Task<StoredArtifact> SaveAsync(
        Stream content,
        string extension,
        CancellationToken cancellationToken)
    {
        var safeExtension = Domain.Evidence.ArtifactFileRules.IsAllowedExtension(extension)
            ? extension.ToLowerInvariant()
            : ".bin";

        var folder = DateTime.UtcNow.ToString("yyyyMM");
        Directory.CreateDirectory(Path.Combine(_rootPath, folder));

        var storageKey = $"{folder}/{Guid.NewGuid():N}{safeExtension}";
        var fullPath = Path.Combine(_rootPath, folder, Path.GetFileName(storageKey));

        var (sizeBytes, hash) = await WriteAndHashAsync(content, fullPath, cancellationToken);

        return new StoredArtifact(
            storageKey, Convert.ToHexString(hash).ToLowerInvariant(), sizeBytes);
    }

    public Task<Stream> OpenAsync(string storageKey, CancellationToken cancellationToken)
    {
        var fullPath = ResolveSafePath(storageKey);

        if (!File.Exists(fullPath))
        {
            throw new FileNotFoundException(
                $"Không còn file minh chứng ứng với khoá {storageKey}.", fullPath);
        }

        return Task.FromResult<Stream>(File.OpenRead(fullPath));
    }

    public async Task<string> ComputeSha256Async(string storageKey, CancellationToken cancellationToken)
    {
        var fullPath = ResolveSafePath(storageKey);

        if (!File.Exists(fullPath))
        {
            throw new FileNotFoundException(
                $"Không còn file minh chứng ứng với khoá {storageKey}.", fullPath);
        }

        await using var stream = File.OpenRead(fullPath);
        var hash = await SHA256.HashDataAsync(stream, cancellationToken);

        return Convert.ToHexString(hash).ToLowerInvariant();
    }

    /// <summary>Chép nội dung ra đĩa và băm nó trong CÙNG một lượt đọc.</summary>
    /// <remarks>
    /// <see cref="IncrementalHash"/> thay vì <c>CryptoStream</c>: nó nói rõ băm được hoàn tất ở
    /// đâu, trong khi <c>CryptoStream</c> còn phải lo thứ tự giữa <c>FlushFinalBlock</c>, việc đọc
    /// <c>Hash</c> và việc dispose stream lồng nhau — ba thứ dễ sai thầm lặng mà hậu quả là một mã
    /// băm không khớp với file (NFR-12).
    /// </remarks>
    private static async Task<(long SizeBytes, byte[] Hash)> WriteAndHashAsync(
        Stream content,
        string fullPath,
        CancellationToken cancellationToken)
    {
        using var hasher = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        var buffer = new byte[81920];
        long sizeBytes = 0;

        await using var target = File.Create(fullPath);

        if (content.CanSeek) content.Position = 0;

        while (true)
        {
            var read = await content.ReadAsync(buffer, cancellationToken);
            if (read == 0) break;

            hasher.AppendData(buffer, 0, read);
            await target.WriteAsync(buffer.AsMemory(0, read), cancellationToken);
            sizeBytes += read;
        }

        await target.FlushAsync(cancellationToken);

        return (sizeBytes, hasher.GetHashAndReset());
    }

    /// <summary>
    /// Ghép khoá lưu trữ thành đường dẫn tuyệt đối, và CHẶN mọi đường ra khỏi thư mục gốc.
    /// </summary>
    /// <remarks>
    /// Khoá đến từ database nên bình thường là an toàn, nhưng một dòng dữ liệu bị sửa tay không
    /// được biến thành đường đọc file hệ thống.
    /// </remarks>
    private string ResolveSafePath(string storageKey)
    {
        var root = Path.GetFullPath(_rootPath);
        var candidate = Path.GetFullPath(Path.Combine(root, storageKey));

        if (!candidate.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.Ordinal)
            && !string.Equals(candidate, root, StringComparison.Ordinal))
        {
            throw new FileNotFoundException(
                $"Khoá lưu trữ {storageKey} trỏ ra ngoài kho file minh chứng.", storageKey);
        }

        return candidate;
    }
}
