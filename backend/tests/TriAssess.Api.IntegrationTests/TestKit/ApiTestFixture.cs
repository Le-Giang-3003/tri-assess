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
    [JsonPropertyName("currentVersion")] public string? CurrentVersion { get; init; }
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

    /// <summary>Đọc body thành công.</summary>
    public static async Task<T> ReadAsync<T>(this HttpResponseMessage response)
    {
        response.IsSuccessStatusCode.Should().BeTrue(
            "mong đợi thành công nhưng nhận {0}: {1}",
            response.StatusCode,
            await response.Content.ReadAsStringAsync());

        var value = await response.Content.ReadFromJsonAsync<T>(JsonOptions);
        value.Should().NotBeNull();

        return value!;
    }
}
