using TriAssess.Application.Common.Abstractions;

namespace TriAssess.Api.IntegrationTests.TestKit;

/// <summary>
/// Nhà cung cấp LLM giả: không gọi mạng, trả kết quả điều khiển được từ test.
/// </summary>
/// <remarks>
/// <para>
/// Bắt buộc phải có cho bộ test tích hợp: <c>ClaudeAiAssessmentClient</c> thật đọc khoá từ
/// configuration và gọi API của nhà cung cấp. Một lời gọi mạng trong lúc test chạy là thứ không ai
/// muốn, và nó cũng tiêu token thật.
/// </para>
/// <para>
/// <see cref="IsConfigured"/> mặc định <c>true</c> để test đi được tới nhánh nghiệp vụ của
/// FR-AI-01; đặt <c>false</c> khi muốn nghiệm thu chính lỗi <c>AI_PROVIDER_NOT_CONFIGURED</c>.
/// </para>
/// <para>
/// Giữ đúng hợp đồng của <see cref="IAiAssessmentClient"/>: <b>không bao giờ ném</b>. Một fake ném
/// exception sẽ làm test xanh ở một hành vi mà production không có (BR-34).
/// </para>
/// </remarks>
public sealed class StubAiAssessmentClient : IAiAssessmentClient
{
    /// <inheritdoc />
    public bool IsConfigured { get; set; } = true;

    /// <inheritdoc />
    public string Model { get; set; } = "stub-model";

    /// <summary>Kết quả mà <see cref="RunAsync"/> trả về; mặc định là một lần chạy rỗng thành công.</summary>
    public AiAssessmentResult Result { get; set; } = AiAssessmentResult.Success([], [], 100, 50);

    /// <summary>Số lần nhà cung cấp đã được gọi — để test kiểm việc DÙNG LẠI run cũ.</summary>
    public int CallCount { get; private set; }

    /// <summary>Hồ sơ của lần gọi gần nhất — để test kiểm phép lọc của NFR-26.</summary>
    public AiAssessmentRequest? LastRequest { get; private set; }

    /// <inheritdoc />
    public Task<AiAssessmentResult> RunAsync(
        AiAssessmentRequest request,
        CancellationToken cancellationToken)
    {
        CallCount++;
        LastRequest = request;

        return Task.FromResult(Result);
    }

    /// <summary>Đưa fake về trạng thái ban đầu giữa hai test dùng chung host.</summary>
    public void Reset()
    {
        IsConfigured = true;
        Model = "stub-model";
        Result = AiAssessmentResult.Success([], [], 100, 50);
        CallCount = 0;
        LastRequest = null;
    }
}
