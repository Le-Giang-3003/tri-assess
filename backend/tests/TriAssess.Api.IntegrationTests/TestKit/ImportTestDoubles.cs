using System.Collections.Concurrent;
using Microsoft.Extensions.DependencyInjection;
using TriAssess.Application.Common.Abstractions;

namespace TriAssess.Api.IntegrationTests.TestKit;

/// <summary>
/// Hàng đợi việc nền do TEST điều khiển: việc được GIỮ LẠI, và chỉ chạy khi test gọi
/// <see cref="RunPendingAsync"/>.
/// </summary>
/// <remarks>
/// <para>
/// Hiện thực thật (<c>BackgroundJobQueue</c>) chạy việc ở một <c>BackgroundService</c>, nên test
/// vừa gọi <c>POST .../imports/teams</c> xong thì lần import có thể chưa chạy — assertion sẽ phụ
/// thuộc thời điểm, tức test chập chờn. Ở đây test quyết định thời điểm, nên kết quả xác định; và
/// phần việc được kiểm (<c>ImportBatchProcessor</c>, hai trình nhập, <c>SpreadsheetReader</c>) vẫn
/// là CODE THẬT.
/// </para>
/// <para>
/// <b>Vì sao KHÔNG chạy ngay trong lúc <c>EnqueueAsync</c> được gọi:</b> làm vậy thì việc nền chạy
/// LỒNG trong request đã đẩy nó, và với một <c>SqliteConnection</c> dùng chung cho cả host test,
/// hai <c>DbContext</c> cùng mở trên một connection sẽ chặn nhau — test treo thay vì đỏ. Production
/// không có vấn đề đó vì việc chạy SAU request, với connection riêng từ pool. Giữ việc lại rồi
/// chạy sau phản ánh đúng thứ tự của production.
/// </para>
/// <para>
/// Việc được chạy trong một SCOPE RIÊNG, đúng như production — nhờ vậy test vẫn bắt được lỗi
/// "dùng lại <c>DbContext</c> của request đã kết thúc".
/// </para>
/// </remarks>
public sealed class ImmediateBackgroundJobQueue(IServiceScopeFactory scopeFactory) : IBackgroundJobQueue
{
    private readonly ConcurrentQueue<BackgroundJobRecord> _pending = new();

    /// <summary>Tên các việc đã chạy, để test khẳng định endpoint có xếp hàng thật.</summary>
    public ConcurrentBag<string> ExecutedJobs { get; } = [];

    public ValueTask EnqueueAsync(string jobName, Func<IServiceProvider, CancellationToken, Task> work)
    {
        _pending.Enqueue(new BackgroundJobRecord(jobName, work));
        return ValueTask.CompletedTask;
    }

    /// <summary>Chạy hết các việc đang chờ, theo đúng thứ tự được đẩy vào.</summary>
    public async Task RunPendingAsync()
    {
        while (_pending.TryDequeue(out var job))
        {
            using var scope = scopeFactory.CreateScope();
            await job.Work(scope.ServiceProvider, CancellationToken.None);
            ExecutedJobs.Add(job.Name);
        }
    }

    private sealed record BackgroundJobRecord(
        string Name,
        Func<IServiceProvider, CancellationToken, Task> Work);
}

/// <summary>
/// Kho file import trong BỘ NHỚ — thay <c>FileSystemImportFileStore</c> để test không ghi ra đĩa.
/// </summary>
public sealed class InMemoryImportFileStore : IImportFileStore
{
    private readonly ConcurrentDictionary<string, byte[]> _files = new();

    public async Task<string> SaveAsync(Stream content, string fileName, CancellationToken cancellationToken)
    {
        using var buffer = new MemoryStream();
        if (content.CanSeek) content.Position = 0;
        await content.CopyToAsync(buffer, cancellationToken);

        var storageKey = $"{Guid.NewGuid():N}{Path.GetExtension(fileName)}";
        _files[storageKey] = buffer.ToArray();

        return storageKey;
    }

    public Task<Stream> OpenAsync(string storageKey, CancellationToken cancellationToken) =>
        _files.TryGetValue(storageKey, out var content)
            ? Task.FromResult<Stream>(new MemoryStream(content))
            : throw new FileNotFoundException($"Không có file import {storageKey}.");
}

/// <summary>
/// Kho file phiếu đăng ký trong BỘ NHỚ — thay <c>FileSystemRegistrationFormStore</c> để test
/// không ghi ra đĩa (FR-REG-01, FR-REG-03).
/// </summary>
/// <remarks>
/// SHA-256 vẫn được tính THẬT: <c>NFR-12</c> nói mã băm phải khớp với file, nên một fake trả
/// chuỗi dựng sẵn sẽ làm test xanh mà không nghiệm thu được điều đó. Phần được thay là việc ghi
/// ra đĩa — thứ test không cần.
/// </remarks>
public sealed class InMemoryRegistrationFormStore : IRegistrationFormStore
{
    private readonly ConcurrentDictionary<string, byte[]> _files = new();

    public async Task<StoredRegistrationForm> SaveAsync(
        Stream content,
        string fileName,
        CancellationToken cancellationToken)
    {
        using var buffer = new MemoryStream();
        if (content.CanSeek) content.Position = 0;
        await content.CopyToAsync(buffer, cancellationToken);

        var bytes = buffer.ToArray();
        var storageKey = $"{Guid.NewGuid():N}{Path.GetExtension(fileName)}";
        _files[storageKey] = bytes;

        var hash = System.Security.Cryptography.SHA256.HashData(bytes);

        return new StoredRegistrationForm(
            storageKey, Convert.ToHexString(hash).ToLowerInvariant(), bytes.Length);
    }

    public Task<Stream> OpenAsync(string storageKey, CancellationToken cancellationToken) =>
        _files.TryGetValue(storageKey, out var content)
            ? Task.FromResult<Stream>(new MemoryStream(content))
            : throw new FileNotFoundException($"Không có file phiếu đăng ký {storageKey}.");
}
