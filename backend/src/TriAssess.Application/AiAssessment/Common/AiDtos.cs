namespace TriAssess.Application.AiAssessment.Common;

/// <summary>
/// Một lần chạy AI nhìn từ phía client — <c>docs/api/ai.md</c>.
/// </summary>
/// <remarks>
/// <b>DTO này an toàn với BR-31</b>: nó KHÔNG mang kết quả nhận định hay nhận xét nào, chỉ mang
/// trạng thái và số đo vận hành. Nhờ vậy cùng một DTO trả được cho cả GVHD lẫn thành viên hội đồng
/// trước khi khoá đánh giá — FR-AI-01 nói rõ <i>"they only see the run status"</i>. Kết quả nằm ở
/// hai endpoint riêng, mỗi endpoint có cửa phân quyền riêng.
/// </remarks>
public sealed class AiRunDto
{
    public int Id { get; init; }

    public int SubmissionId { get; init; }

    public int TeamId { get; init; }

    public int RoundId { get; init; }

    /// <summary>Commit mà lần chạy này đã đọc.</summary>
    public string? CommitSha { get; init; }

    public string Model { get; init; } = null!;

    public string PromptVersion { get; init; } = null!;

    /// <summary><c>Queued</c> · <c>Running</c> · <c>Succeeded</c> · <c>Failed</c>.</summary>
    public string Status { get; init; } = null!;

    public int TriggeredByUserId { get; init; }

    public DateTime StartedAt { get; init; }

    public DateTime? CompletedAt { get; init; }

    public int? PromptTokens { get; init; }

    public int? CompletionTokens { get; init; }

    public decimal? EstimatedCostUsd { get; init; }

    /// <summary>Lý do thất bại; <c>null</c> khi chưa thất bại (BR-34 — không phải lỗi hệ thống).</summary>
    public string? Error { get; init; }

    /// <summary>
    /// <c>true</c> khi request này được đáp bằng một lần chạy ĐÃ CÓ thay vì tạo mới (FR-AI-01).
    /// </summary>
    /// <remarks>
    /// Trả ra tường minh để frontend nói đúng việc đã xảy ra: người bấm "Chạy AI" và nhận lại kết
    /// quả có sẵn trong một giây cần biết vì sao, nếu không họ sẽ bấm tiếp.
    /// </remarks>
    public bool Reused { get; init; }

    /// <summary>Số nhận định có kết quả; luôn 0 khi lần chạy chưa xong.</summary>
    public int ClaimResultCount { get; init; }

    /// <summary>Số nhận xét; luôn 0 khi lần chạy chưa xong.</summary>
    public int FindingCount { get; init; }
}

/// <summary>Kết quả AI của MỘT nhận định — <c>docs/api/ai.md</c>, FR-AI-02.</summary>
public sealed class AiClaimResultDto
{
    public int Id { get; init; }

    public int RunId { get; init; }

    public int ClaimDefinitionId { get; init; }

    public string ClaimCode { get; init; } = null!;

    public string ClaimTitle { get; init; } = null!;

    /// <summary><c>Level</c> · <c>YesNo</c> · <c>Number</c>.</summary>
    public string ValueType { get; init; } = null!;

    /// <summary>Giá trị trên thang chung — xem <c>ClaimValueCoding</c>.</summary>
    public decimal? Value { get; init; }

    /// <summary>Mức, chỉ với nhận định <c>Level</c>.</summary>
    public string? Level { get; init; }

    /// <summary>Có/không, chỉ với nhận định <c>YesNo</c>.</summary>
    public bool? YesNo { get; init; }

    /// <summary>Giá trị số, chỉ với nhận định <c>Number</c>.</summary>
    public decimal? Number { get; init; }

    /// <summary>Độ tự tin 0–1. KHÔNG dùng làm trọng số trong TRI-2.</summary>
    public decimal? Confidence { get; init; }

    public string? Rationale { get; init; }

    /// <summary>Vị trí minh chứng; luôn có ít nhất một phần tử (FR-AI-02).</summary>
    public IReadOnlyList<string> EvidenceLocations { get; init; } = [];

    /// <summary>Luôn <c>true</c> — nhãn của NFR-15.</summary>
    public bool IsAiGenerated { get; init; }
}

/// <summary>Một nhận xét của AI — <c>docs/api/ai.md</c>, FR-AI-03, FR-AI-04.</summary>
public sealed class AiFindingDto
{
    public int Id { get; init; }

    public int RunId { get; init; }

    public int Sequence { get; init; }

    public int? ClaimDefinitionId { get; init; }

    /// <summary>Mã nhận định liên quan; <c>null</c> khi nhận xét nói về cả hồ sơ.</summary>
    public string? ClaimCode { get; init; }

    /// <summary><c>DocCodeInconsistency</c> · <c>Risk</c> · <c>Recommendation</c>.</summary>
    public string FindingType { get; init; } = null!;

    /// <summary><c>Low</c> · <c>Medium</c> · <c>High</c>.</summary>
    public string Severity { get; init; } = null!;

    public string Title { get; init; } = null!;

    public string Detail { get; init; } = null!;

    public IReadOnlyList<string> EvidenceLocations { get; init; } = [];

    /// <summary><c>Open</c> · <c>Confirmed</c> · <c>Dismissed</c>.</summary>
    public string Status { get; init; } = null!;

    public int? ReviewedByUserId { get; init; }

    public DateTime? ReviewedAt { get; init; }

    public string? ReviewNote { get; init; }

    /// <summary>Luôn <c>true</c> — nhãn của NFR-15.</summary>
    public bool IsAiGenerated { get; init; }
}

/// <summary>
/// Cấu hình AI của một kỳ, kèm danh sách dữ liệu được gửi tới nhà cung cấp —
/// <c>docs/api/ai.md</c>, FR-AI-05.
/// </summary>
/// <remarks>
/// <see cref="DataSentToProvider"/> và <see cref="DataNeverSent"/> là yêu cầu TƯỜNG MINH của
/// FR-AI-05: <i>"show which data are sent to the provider"</i>. Hai danh sách chứ không một, vì
/// điều người dùng cần biết nhất là thứ KHÔNG bị gửi (NFR-26) — và một danh sách chỉ nói "đã gửi
/// gì" không trả lời được câu đó.
/// </remarks>
public sealed class TermAiSettingsDto
{
    public int TermId { get; init; }

    public string TermCode { get; init; } = null!;

    /// <summary>Công tắc AI của kỳ (FR-AI-05, BR-34).</summary>
    public bool AiEnabled { get; init; }

    /// <summary>Model đang cấu hình; <c>null</c> khi hệ thống chưa nối nhà cung cấp.</summary>
    public string? Model { get; init; }

    /// <summary>Phiên bản bộ prompt hiện hành.</summary>
    public string PromptVersion { get; init; } = null!;

    /// <summary>Hạn mức token của một mốc (NFR-27).</summary>
    public int RoundTokenBudget { get; init; }

    /// <summary>Hệ thống đã khai khoá của nhà cung cấp hay chưa.</summary>
    public bool ProviderConfigured { get; init; }

    /// <summary>Loại dữ liệu ĐƯỢC gửi tới nhà cung cấp (FR-AI-05).</summary>
    public IReadOnlyList<string> DataSentToProvider { get; init; } = [];

    /// <summary>Loại dữ liệu KHÔNG BAO GIỜ được gửi (NFR-26).</summary>
    public IReadOnlyList<string> DataNeverSent { get; init; } = [];
}
