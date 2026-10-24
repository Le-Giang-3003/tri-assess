using Microsoft.Extensions.Options;
using TriAssess.Application.Common.Abstractions;

namespace TriAssess.Infrastructure.Imports;

/// <summary>Cấu hình kho file import, bind từ section <c>Imports</c>.</summary>
public sealed class ImportStorageOptions
{
    public const string SectionName = "Imports";

    /// <summary>
    /// Thư mục giữ file gốc của các lần import. Để trống thì dùng
    /// <c>{ContentRoot}/App_Data/imports</c>.
    /// </summary>
    public string? RootPath { get; set; }
}

/// <summary>
/// Giữ file import trên ĐĨA — hiện thực của <see cref="IImportFileStore"/>.
/// </summary>
/// <remarks>
/// <para>
/// Đủ cho pilot một trường: file danh sách kỳ có vài trăm KB và chỉ được đọc lại khi có tranh
/// chấp. Khi deploy nhiều instance thì thay bằng hiện thực blob storage — đó chính là lý do
/// <see cref="IImportFileStore"/> có interface (CLAUDE.md §2.4 điều kiện (a)).
/// </para>
/// <para>
/// Tên file trên đĩa KHÔNG dùng tên người dùng gửi lên: tên đó do client đặt nên nó có thể chứa
/// <c>..</c> hay ký tự đường dẫn. Khoá lưu trữ là một GUID cộng phần mở rộng đã kiểm, còn tên gốc
/// được giữ trong cột <c>ImportBatches.FileName</c>.
/// </para>
/// </remarks>
public sealed class FileSystemImportFileStore : IImportFileStore
{
    private readonly string _rootPath;

    public FileSystemImportFileStore(IOptions<ImportStorageOptions> options)
    {
        _rootPath = string.IsNullOrWhiteSpace(options.Value.RootPath)
            ? Path.Combine(AppContext.BaseDirectory, "App_Data", "imports")
            : options.Value.RootPath;

        Directory.CreateDirectory(_rootPath);
    }

    public async Task<string> SaveAsync(Stream content, string fileName, CancellationToken cancellationToken)
    {
        // Chỉ lấy PHẦN MỞ RỘNG từ tên người dùng gửi, và chỉ khi nó là một trong các đuôi đã kiểm
        // ở handler. Tên file do client đặt không bao giờ được dùng làm đường dẫn.
        var extension = Path.GetExtension(fileName).ToLowerInvariant();
        if (extension is not (".xlsx" or ".csv")) extension = ".bin";

        var storageKey = $"{DateTime.UtcNow:yyyyMMdd}-{Guid.NewGuid():N}{extension}";
        var fullPath = Path.Combine(_rootPath, storageKey);

        await using var target = File.Create(fullPath);

        if (content.CanSeek) content.Position = 0;
        await content.CopyToAsync(target, cancellationToken);

        return storageKey;
    }

    public Task<Stream> OpenAsync(string storageKey, CancellationToken cancellationToken)
    {
        // Loại mọi thành phần đường dẫn trong khoá: khoá đến từ database nên bình thường là an
        // toàn, nhưng một dòng dữ liệu bị sửa tay không được biến thành đường đọc file hệ thống.
        var safeKey = Path.GetFileName(storageKey);
        var fullPath = Path.Combine(_rootPath, safeKey);

        if (!File.Exists(fullPath))
        {
            throw new FileNotFoundException(
                $"Không còn file import ứng với khoá {safeKey}.", fullPath);
        }

        return Task.FromResult<Stream>(File.OpenRead(fullPath));
    }
}
