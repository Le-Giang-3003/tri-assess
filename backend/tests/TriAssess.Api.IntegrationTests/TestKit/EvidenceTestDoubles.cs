using System.Security.Cryptography;
using TriAssess.Application.Common.Abstractions;

namespace TriAssess.Api.IntegrationTests.TestKit;

/// <summary>
/// Kho file minh chứng trong BỘ NHỚ cho test tích hợp, SHA-256 vẫn tính thật.
/// </summary>
/// <remarks>
/// Cùng lý do với <see cref="InMemoryRegistrationFormStore"/>: test không ghi ra đĩa, nhưng mã băm
/// phải là băm thật để <c>NFR-12</c> được nghiệm thu — endpoint tải xuống KIỂM LẠI băm trước khi
/// phục vụ, và một fake trả chuỗi cố định sẽ làm phép kiểm đó vô nghĩa.
/// </remarks>
public sealed class InMemoryArtifactStore : IArtifactStore
{
    private readonly Dictionary<string, byte[]> _files = [];
    private int _counter;

    public Task<StoredArtifact> SaveAsync(
        Stream content,
        string extension,
        CancellationToken cancellationToken) =>
        SaveCoreAsync(content, extension, cancellationToken);

    private async Task<StoredArtifact> SaveCoreAsync(
        Stream content,
        string extension,
        CancellationToken cancellationToken)
    {
        using var buffer = new MemoryStream();
        await content.CopyToAsync(buffer, cancellationToken);

        var bytes = buffer.ToArray();
        var storageKey = $"test/{++_counter:D4}{extension}";

        _files[storageKey] = bytes;

        return new StoredArtifact(storageKey, Sha256Of(bytes), bytes.Length);
    }

    public Task<Stream> OpenAsync(string storageKey, CancellationToken cancellationToken) =>
        _files.TryGetValue(storageKey, out var bytes)
            ? Task.FromResult<Stream>(new MemoryStream(bytes))
            : throw new FileNotFoundException(storageKey);

    public Task<string> ComputeSha256Async(string storageKey, CancellationToken cancellationToken) =>
        _files.TryGetValue(storageKey, out var bytes)
            ? Task.FromResult(Sha256Of(bytes))
            : throw new FileNotFoundException(storageKey);

    private static string Sha256Of(byte[] bytes) =>
        Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();
}

/// <summary>
/// GitHub giả cho test tích hợp: mặc định mọi repository đều đọc được.
/// </summary>
/// <remarks>
/// Không gọi GitHub thật trong test, vì ba lý do cộng lại: test phải chạy offline, hạn mức API là
/// có thật, và kết quả của một lời gọi ra ngoài không ổn định giữa các lần chạy. Các nhánh "không
/// truy cập được" và "GitHub lỗi" được nghiệm thu ở unit test, nơi điều khiển được kết quả.
/// </remarks>
public sealed class StubGitHubRepositoryClient : IGitHubRepositoryClient
{
    /// <summary>Kết quả của <see cref="CheckAccessAsync"/>; test đổi được giữa các request.</summary>
    public GitHubAccessResult AccessResult { get; set; } = GitHubAccessResult.Accessible("main", false);

    public string? HeadCommitSha { get; set; } = new string('a', 40);

    public Task<GitHubAccessResult> CheckAccessAsync(
        string owner, string name, CancellationToken cancellationToken) =>
        Task.FromResult(AccessResult);

    public Task<string?> TryGetHeadCommitShaAsync(
        string owner, string name, string branch, CancellationToken cancellationToken) =>
        Task.FromResult(HeadCommitSha);
}
