using System.Security.Cryptography;
using TriAssess.Application.Common.Abstractions;

namespace TriAssess.Application.UnitTests.TestKit;

/// <summary>
/// Kho file minh chứng giả: giữ nội dung trong bộ nhớ và tính SHA-256 THẬT.
/// </summary>
/// <remarks>
/// Băm vẫn là băm thật chứ không phải chuỗi dựng sẵn, cùng lý do với
/// <see cref="FakeRegistrationFormStore"/>: <c>NFR-12</c> nói mã băm phải khớp với file, nên một
/// fake trả chuỗi cố định sẽ làm test xanh mà không nghiệm thu được điều đó. Phần được thay là
/// việc GHI RA ĐĨA — thứ test không cần.
/// </remarks>
public sealed class FakeArtifactStore : IArtifactStore
{
    private readonly Dictionary<string, byte[]> _files = [];
    private int _counter;

    /// <summary>Các khoá lưu trữ đã phát ra, theo thứ tự gọi.</summary>
    public List<string> SavedKeys { get; } = [];

    /// <summary>
    /// Ghi đè nội dung của một file đã lưu, KHÔNG đổi mã băm đã trả về — cách duy nhất để test
    /// nhánh <c>ARTIFACT_CHECKSUM_MISMATCH</c> của NFR-12.
    /// </summary>
    public void CorruptFile(string storageKey, byte[] newContent) => _files[storageKey] = newContent;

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

        if (content.CanSeek) content.Position = 0;
        await content.CopyToAsync(buffer, cancellationToken);

        var bytes = buffer.ToArray();
        var storageKey = $"202611/artifact-{++_counter:D4}{extension}";

        _files[storageKey] = bytes;
        SavedKeys.Add(storageKey);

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
/// GitHub giả: kết quả do test đặt, và ĐẾM số lần được gọi.
/// </summary>
/// <remarks>
/// Đếm số lần gọi là thứ nghiệm thu <c>NFR-10</c>: job niêm phong phải gọi GitHub NGOÀI transaction
/// và đúng một lần cho mỗi bộ, và nó phải chốt được bộ cả khi lời gọi đó trả <c>null</c>.
/// </remarks>
public sealed class FakeGitHubRepositoryClient : IGitHubRepositoryClient
{
    /// <summary>Kết quả của <see cref="CheckAccessAsync"/>.</summary>
    public GitHubAccessResult AccessResult { get; set; } = GitHubAccessResult.Accessible("main", false);

    /// <summary>HEAD trả về; <c>null</c> mô phỏng GitHub lỗi (NFR-10).</summary>
    public string? HeadCommitSha { get; set; } = new string('a', 40);

    /// <summary>
    /// Đặt <c>true</c> để <see cref="TryGetHeadCommitShaAsync"/> NÉM — kiểm rằng job niêm phong
    /// vẫn chốt được dù một hiện thực tương lai phá cam kết "không bao giờ ném".
    /// </summary>
    public bool ThrowOnHeadLookup { get; set; }

    public int CheckAccessCallCount { get; private set; }

    public int HeadLookupCallCount { get; private set; }

    public Task<GitHubAccessResult> CheckAccessAsync(
        string owner, string name, CancellationToken cancellationToken)
    {
        CheckAccessCallCount++;
        return Task.FromResult(AccessResult);
    }

    public Task<string?> TryGetHeadCommitShaAsync(
        string owner, string name, string branch, CancellationToken cancellationToken)
    {
        HeadLookupCallCount++;

        if (ThrowOnHeadLookup) throw new HttpRequestException("GitHub giả lập lỗi.");

        return Task.FromResult(HeadCommitSha);
    }
}
