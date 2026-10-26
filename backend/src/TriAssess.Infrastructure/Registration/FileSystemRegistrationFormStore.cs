using System.Security.Cryptography;
using Microsoft.Extensions.Options;
using TriAssess.Application.Common.Abstractions;

namespace TriAssess.Infrastructure.Registration;

/// <summary>Cấu hình kho file phiếu đăng ký, bind từ section <c>RegistrationForms</c>.</summary>
public sealed class RegistrationFormStorageOptions
{
    public const string SectionName = "RegistrationForms";

    /// <summary>
    /// Thư mục giữ file phiếu đăng ký. Để trống thì dùng
    /// <c>{BaseDirectory}/App_Data/registration-forms</c>.
    /// </summary>
    public string? RootPath { get; set; }
}

/// <summary>
/// Giữ file phiếu đăng ký trên ĐĨA và tính SHA-256 trong CHÍNH lượt ghi — hiện thực của
/// <see cref="IRegistrationFormStore"/>.
/// </summary>
/// <remarks>
/// <para>
/// Băm được tính bằng <see cref="CryptoStream"/> bọc quanh luồng ghi, nên nội dung chỉ đi qua
/// một lần. Cách khác — đọc để băm rồi tua lại để ghi — không dùng được: stream của một request
/// <c>multipart</c> không bảo đảm tua lại được, và đọc hai lượt một file 50 MB là trả giá vô ích.
/// </para>
/// <para>
/// Tên file trên đĩa KHÔNG dùng tên người dùng gửi lên: tên đó do client đặt nên nó có thể chứa
/// <c>..</c> hay ký tự đường dẫn. Khoá lưu trữ là GUID cộng phần mở rộng đã kiểm ở handler, còn
/// tên gốc được giữ trong cột <c>RegistrationFormVersions.FileName</c> — cùng cách
/// <c>FileSystemImportFileStore</c> làm.
/// </para>
/// <para>
/// Thư mục con theo tháng vì một kỳ có vài chục nhóm và mỗi nhóm vài phiên bản: để phẳng thì sau
/// vài kỳ thư mục có hàng nghìn tệp và việc sao lưu từng phần trở nên khó.
/// </para>
/// </remarks>
public sealed class FileSystemRegistrationFormStore : IRegistrationFormStore
{
    private readonly string _rootPath;

    public FileSystemRegistrationFormStore(IOptions<RegistrationFormStorageOptions> options)
    {
        _rootPath = string.IsNullOrWhiteSpace(options.Value.RootPath)
            ? Path.Combine(AppContext.BaseDirectory, "App_Data", "registration-forms")
            : options.Value.RootPath;

        Directory.CreateDirectory(_rootPath);
    }

    public async Task<StoredRegistrationForm> SaveAsync(
        Stream content,
        string fileName,
        CancellationToken cancellationToken)
    {
        // Chỉ lấy PHẦN MỞ RỘNG từ tên người dùng gửi, và chỉ khi nó là một trong các đuôi đã kiểm
        // ở handler (RegistrationFormUpload.EnsureSupported).
        var extension = Path.GetExtension(fileName).ToLowerInvariant();
        if (extension is not (".docx" or ".pdf")) extension = ".bin";

        var folder = DateTime.UtcNow.ToString("yyyyMM");
        Directory.CreateDirectory(Path.Combine(_rootPath, folder));

        var storageKey = Path.Combine(folder, $"{Guid.NewGuid():N}{extension}").Replace('\\', '/');
        var fullPath = Path.Combine(_rootPath, folder, Path.GetFileName(storageKey));

        var (sizeBytes, hash) = await WriteAndHashAsync(content, fullPath, cancellationToken);

        return new StoredRegistrationForm(
            storageKey, Convert.ToHexString(hash).ToLowerInvariant(), sizeBytes);
    }

    /// <summary>
    /// Chép nội dung ra đĩa và băm nó trong CÙNG một lượt đọc.
    /// </summary>
    /// <remarks>
    /// Vòng lặp tay thay vì <c>CopyToAsync</c> bọc <c>CryptoStream</c>: <see cref="IncrementalHash"/>
    /// nói rõ băm được hoàn tất ở đâu, trong khi <c>CryptoStream</c> còn phải lo thứ tự giữa
    /// <c>FlushFinalBlock</c>, việc đọc <c>Hash</c> và việc dispose stream lồng nhau — ba thứ dễ
    /// sai thầm lặng mà hậu quả là một mã băm không khớp với file (NFR-12).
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

    public Task<Stream> OpenAsync(string storageKey, CancellationToken cancellationToken)
    {
        var fullPath = ResolveSafePath(storageKey);

        if (!File.Exists(fullPath))
        {
            throw new FileNotFoundException(
                $"Không còn file phiếu đăng ký ứng với khoá {storageKey}.", fullPath);
        }

        return Task.FromResult<Stream>(File.OpenRead(fullPath));
    }

    /// <summary>
    /// Ghép khoá lưu trữ thành đường dẫn tuyệt đối, và CHẶN mọi đường ra khỏi thư mục gốc.
    /// </summary>
    /// <remarks>
    /// Khoá đến từ database nên bình thường là an toàn, nhưng một dòng dữ liệu bị sửa tay không
    /// được biến thành đường đọc file hệ thống. Khác với kho file import (khoá ở đó là một tên
    /// phẳng, chỉ cần <c>Path.GetFileName</c>), ở đây khoá CÓ thư mục con nên phải so đường dẫn
    /// đã chuẩn hoá với gốc.
    /// </remarks>
    private string ResolveSafePath(string storageKey)
    {
        var root = Path.GetFullPath(_rootPath);
        var candidate = Path.GetFullPath(Path.Combine(root, storageKey));

        if (!candidate.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.Ordinal)
            && !string.Equals(candidate, root, StringComparison.Ordinal))
        {
            throw new FileNotFoundException(
                $"Khoá lưu trữ {storageKey} trỏ ra ngoài kho file phiếu đăng ký.", storageKey);
        }

        return candidate;
    }
}
