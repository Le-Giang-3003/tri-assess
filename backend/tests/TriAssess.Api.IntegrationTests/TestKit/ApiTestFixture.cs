using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace TriAssess.Api.IntegrationTests.TestKit;

/// <summary>
/// Dựng host một lần và chia sẻ cho mọi test trong cùng collection.
/// </summary>
/// <remarks>
/// Dựng <c>WebApplicationFactory</c> cho từng test sẽ mất vài giây mỗi lần. Dùng chung đổi lại
/// việc test phải tự tránh đụng dữ liệu của nhau — ở đây mỗi test tạo tài khoản với email riêng.
/// </remarks>
public sealed class ApiTestFixture : IAsyncLifetime
{
    public TriAssessApiFactory Factory { get; private set; } = null!;

    public async Task InitializeAsync()
    {
        Factory = new TriAssessApiFactory();
        await Factory.InitializeAsync();
    }

    public Task DisposeAsync()
    {
        Factory.Dispose();
        return Task.CompletedTask;
    }
}

/// <summary>Collection dùng chung một host.</summary>
[CollectionDefinition(Name)]
public sealed class ApiTestCollection : ICollectionFixture<ApiTestFixture>
{
    public const string Name = "Api";
}

/// <summary>
/// Envelope lỗi RFC 9457 mà hệ thống trả về. Khai lại ở đây thay vì dùng kiểu của Api là CÓ CHỦ Ý:
/// test phải kiểm đúng cái FRONTEND nhìn thấy, nên nó đọc JSON như một client bên ngoài.
/// </summary>
public sealed record ApiProblem
{
    [JsonPropertyName("type")] public string? Type { get; init; }
    [JsonPropertyName("title")] public string? Title { get; init; }
    [JsonPropertyName("status")] public int Status { get; init; }
    [JsonPropertyName("code")] public string? Code { get; init; }
    [JsonPropertyName("source")] public string? Source { get; init; }
    [JsonPropertyName("detail")] public string? Detail { get; init; }
    [JsonPropertyName("instance")] public string? Instance { get; init; }
    [JsonPropertyName("traceId")] public string? TraceId { get; init; }
    [JsonPropertyName("errors")] public Dictionary<string, string[]>? Errors { get; init; }
    [JsonPropertyName("lockoutEndAt")] public DateTime? LockoutEndAt { get; init; }
    [JsonPropertyName("currentVersion")] public int? CurrentVersion { get; init; }
}

/// <summary>
/// Envelope THÀNH CÔNG mà hệ thống trả về (api doc §1.4a). Cũng khai lại ở đây có chủ ý, cùng lý do
/// với <see cref="ApiProblem"/>: test phải kiểm đúng cái frontend nhìn thấy.
/// </summary>
public sealed record ApiEnvelope<T>
{
    [JsonPropertyName("success")] public bool Success { get; init; }
    [JsonPropertyName("data")] public T? Data { get; init; }
    [JsonPropertyName("meta")] public ApiEnvelopeMeta? Meta { get; init; }
}

public sealed record ApiEnvelopeMeta
{
    [JsonPropertyName("traceId")] public string? TraceId { get; init; }
    [JsonPropertyName("timestamp")] public DateTime Timestamp { get; init; }
    [JsonPropertyName("pagination")] public ApiEnvelopePagination? Pagination { get; init; }
}

public sealed record ApiEnvelopePagination
{
    [JsonPropertyName("page")] public int Page { get; init; }
    [JsonPropertyName("pageSize")] public int PageSize { get; init; }
    [JsonPropertyName("totalItems")] public int TotalItems { get; init; }
    [JsonPropertyName("totalPages")] public int TotalPages { get; init; }
}

/// <summary>Tiện ích đọc response trong test.</summary>
public static class HttpResponseExtensions
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    /// <summary>Đọc envelope lỗi. Fail ngay nếu response lại là thành công.</summary>
    public static async Task<ApiProblem> ReadProblemAsync(this HttpResponseMessage response)
    {
        response.IsSuccessStatusCode.Should().BeFalse(
            "đang mong đợi một lỗi nhưng nhận được {0}", response.StatusCode);

        var problem = await response.Content.ReadFromJsonAsync<ApiProblem>(JsonOptions);

        problem.Should().NotBeNull("mọi lỗi phải trả envelope RFC 9457");
        problem!.Code.Should().NotBeNullOrEmpty("frontend bắt lỗi theo `code`, không theo `title`");
        problem.Source.Should().NotBeNullOrEmpty("`source` cho biết lỗi phát sinh ở tầng nào");
        problem.TraceId.Should().NotBeNullOrEmpty("cần traceId để tra log");

        return problem;
    }

    /// <summary>
    /// Đọc phần <c>data</c> của envelope thành công, và kiểm luôn envelope đúng hình dạng
    /// (api doc §1.4a) — nhờ vậy MỌI test thành công đều là một lần nghiệm thu envelope.
    /// </summary>
    public static async Task<T> ReadAsync<T>(this HttpResponseMessage response) =>
        (await response.ReadEnvelopeAsync<T>()).Data!;

    /// <summary>Đọc cả envelope — dùng khi test cần <c>meta.pagination</c> hoặc <c>meta.traceId</c>.</summary>
    public static async Task<ApiEnvelope<T>> ReadEnvelopeAsync<T>(this HttpResponseMessage response)
    {
        response.IsSuccessStatusCode.Should().BeTrue(
            "mong đợi thành công nhưng nhận {0}: {1}",
            response.StatusCode,
            await response.Content.ReadAsStringAsync());

        var envelope = await response.Content.ReadFromJsonAsync<ApiEnvelope<T>>(JsonOptions);

        envelope.Should().NotBeNull("mọi response thành công có body phải dùng envelope {success, data, meta}");
        envelope!.Success.Should().BeTrue("`success` của response thành công luôn là true");
        envelope.Meta.Should().NotBeNull("envelope thành công luôn có `meta`");
        envelope.Meta!.TraceId.Should().NotBeNullOrEmpty("cần traceId để đối chiếu log");
        envelope.Data.Should().NotBeNull("`data` của response 2xx có body không bao giờ null");

        return envelope;
    }

    /// <summary>Phần <c>meta.pagination</c> của một endpoint danh sách. Fail nếu thiếu.</summary>
    public static async Task<(IReadOnlyList<T> Items, ApiEnvelopePagination Pagination)> ReadPageAsync<T>(
        this HttpResponseMessage response)
    {
        var envelope = await response.ReadEnvelopeAsync<List<T>>();

        envelope.Meta!.Pagination.Should().NotBeNull(
            "endpoint danh sách phải trả phần đếm ở `meta.pagination` (api doc §1.6)");

        return (envelope.Data!, envelope.Meta.Pagination!);
    }
}
