using TriAssess.Application.AiAssessment.Common;
using TriAssess.Domain.Framework;

namespace TriAssess.Application.UnitTests.Ai;

/// <summary>FR-AI-02 · Mỗi khoá kiểm AI phải có chỉ dẫn riêng, nếu không model phải đoán.</summary>
public sealed class AiCheckInstructionsTests
{
    public static IEnumerable<object[]> AllAiCheckKeys() =>
        FrameworkCheckKeys.AiCheckKeys.Select(k => new object[] { k });

    [Theory]
    [MemberData(nameof(AllAiCheckKeys))]
    public void Moi_khoa_kiem_ai_deu_co_chi_dan(string checkKey) =>
        Assert.False(string.IsNullOrWhiteSpace(AiCheckInstructions.For(checkKey)));

    [Fact]
    public void Nguong_den_tu_noi_dung_nhan_dinh_khong_nam_trong_chi_dan()
    {
        // NFR-21: "3-7" phải đi vào từ nhận định, và chỉ dẫn cố định không được tự mang con số đó.
        var question = AiCheckInstructions.Compose(
            FrameworkCheckKeys.AiUseCaseTransactionCount, "Use case cỡ trung bình (3-7 transaction)");

        Assert.Contains("(3-7 transaction)", question);
        Assert.DoesNotContain("3-7", AiCheckInstructions.For(FrameworkCheckKeys.AiUseCaseTransactionCount)!);
    }

    [Fact]
    public void Khoa_la_khong_co_chi_dan_thi_giu_nguyen_noi_dung_nhan_dinh() =>
        Assert.Equal("Nội dung", AiCheckInstructions.Compose("ai.khong_biet", "Nội dung"));
}
