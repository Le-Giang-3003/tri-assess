using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Infrastructure;
using TriAssess.Infrastructure.Ai;

namespace TriAssess.Application.UnitTests.Infrastructure;

/// <summary>
/// FR-AI-02 · Chọn nhà cung cấp LLM theo cấu hình <c>Ai:Provider</c>.
/// </summary>
/// <remarks>
/// Đáng một test riêng vì hậu quả của việc chọn sai là âm thầm: gõ sai tên mà rơi về Claude thì
/// khoá của nhà cung cấp khác bị gửi sang Anthropic.
/// </remarks>
public sealed class AiProviderRegistrationTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("Claude")]
    [InlineData("claude")]
    public void KhongKhaiHoacKhaiClaude_ThiDungClaude(string? provider)
        => Resolve(provider).Should().BeOfType<ClaudeAiAssessmentClient>();

    [Theory]
    [InlineData("OpenAiCompatible")]
    [InlineData("openaicompatible")]
    public void KhaiOpenAiCompatible_ThiDungOpenAiCompatible(string provider)
        => Resolve(provider).Should().BeOfType<OpenAiCompatibleAiAssessmentClient>();

    [Theory]
    [InlineData("OpenAI")]
    [InlineData("OpenRouter")]
    public void KhaiGiaTriLa_ThiBaoLoiCauHinh(string provider)
    {
        var act = () => Resolve(provider);

        act.Should().Throw<InvalidOperationException>()
            .WithMessage($"*Ai:Provider*{provider}*OpenAiCompatible*");
    }

    private static IAiAssessmentClient Resolve(string? provider)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Ai:Provider"] = provider })
            .Build();

        return new ServiceCollection()
            .AddLogging()
            .AddSingleton<IConfiguration>(configuration)
            // SQLite in-memory: lớp này chỉ cần container dựng được, không chạm database.
            .AddInfrastructure(configuration, options => options.UseSqlite("DataSource=:memory:"))
            .BuildServiceProvider()
            .GetRequiredService<IAiAssessmentClient>();
    }
}
