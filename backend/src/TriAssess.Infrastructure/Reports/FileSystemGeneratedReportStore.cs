using Microsoft.Extensions.Options;
using TriAssess.Application.Common.Abstractions;

namespace TriAssess.Infrastructure.Reports;

/// <summary>Cấu hình kho file báo cáo, bind từ section <c>GeneratedReports</c>.</summary>
public sealed class GeneratedReportStorageOptions
{
    public const string SectionName = "GeneratedReports";

    /// <summary>
    /// Thư mục giữ file báo cáo. Để trống thì dùng <c>{BaseDirectory}/App_Data/generated-reports</c>.
    /// </summary>
    public string? RootPath { get; set; }
}

/// <summary>
/// Giữ file báo cáo trên ĐĨA — hiện thực của <see cref="IGeneratedReportStore"/>. Cùng cách đặt khoá
/// với <c>FileSystemImportFileStore</c>: tên phẳng, GUID, phần mở rộng do hệ thống chọn.
/// </summary>
public sealed class FileSystemGeneratedReportStore : IGeneratedReportStore
{
    private readonly string _rootPath;

    public FileSystemGeneratedReportStore(IOptions<GeneratedReportStorageOptions> options)
    {
        _rootPath = string.IsNullOrWhiteSpace(options.Value.RootPath)
            ? Path.Combine(AppContext.BaseDirectory, "App_Data", "generated-reports")
            : options.Value.RootPath;

        Directory.CreateDirectory(_rootPath);
    }

    public async Task<string> SaveAsync(byte[] content, string extension, CancellationToken cancellationToken)
    {
        if (extension is not (".xlsx" or ".csv")) extension = ".bin";

        var storageKey = $"{DateTime.UtcNow:yyyyMMdd}-{Guid.NewGuid():N}{extension}";

        await File.WriteAllBytesAsync(Path.Combine(_rootPath, storageKey), content, cancellationToken);

        return storageKey;
    }

    public Task<Stream> OpenAsync(string storageKey, CancellationToken cancellationToken)
    {
        // Khoá đến từ database nhưng một dòng bị sửa tay không được thành đường đọc file hệ thống.
        var fullPath = Path.Combine(_rootPath, Path.GetFileName(storageKey));

        if (!File.Exists(fullPath))
        {
            throw new FileNotFoundException($"Không còn file báo cáo ứng với khoá {storageKey}.", fullPath);
        }

        return Task.FromResult<Stream>(File.OpenRead(fullPath));
    }
}
