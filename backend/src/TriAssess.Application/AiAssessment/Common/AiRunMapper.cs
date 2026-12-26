using System.Text.Json;
using TriAssess.Domain.Ai;
using TriAssess.Domain.Framework;

namespace TriAssess.Application.AiAssessment.Common;

/// <summary>
/// Map entity của module AI sang DTO. Map tay, không AutoMapper (CLAUDE.md §2.3).
/// </summary>
/// <remarks>
/// <para>
/// Tách thành một lớp riêng vì năm đường đọc dùng chung đúng ba phép map này: command tạo run,
/// query đọc một run, query đọc kết quả nhận định, query đọc nhận xét, và command xác nhận nhận
/// xét (nó trả về chính dòng vừa đổi). Năm bản chép tay là năm chỗ sẽ lệch — và lệch ở nhãn
/// <c>isAiGenerated</c> là vi phạm NFR-15.
/// </para>
/// <para>
/// <b>Giải mã JSON ở đây, không ở entity</b>: <c>EvidenceLocations</c> được lưu là một chuỗi JSON
/// vì số phần tử không biết trước, nhưng client phải nhận một mảng thật. Entity giữ chuỗi để tầng
/// Domain không phụ thuộc vào thư viện JSON nào.
/// </para>
/// </remarks>
public static class AiRunMapper
{
    /// <summary>Một lần chạy — KHÔNG mang kết quả nào, nên an toàn với BR-31.</summary>
    public static AiRunDto ToDto(
        AiAssessmentRun run,
        int teamId,
        int roundId,
        bool reused,
        int claimResultCount,
        int findingCount) => new()
        {
            Id = run.Id,
            SubmissionId = run.SubmissionId,
            TeamId = teamId,
            RoundId = roundId,
            CommitSha = run.CommitSha,
            Model = run.Model,
            PromptVersion = run.PromptVersion,
            Status = run.Status,
            TriggeredByUserId = run.TriggeredByUserId,
            StartedAt = run.StartedAt,
            CompletedAt = run.CompletedAt,
            PromptTokens = run.PromptTokens,
            CompletionTokens = run.CompletionTokens,
            EstimatedCostUsd = run.EstimatedCostUsd,
            Error = run.Error,
            Reused = reused,
            ClaimResultCount = claimResultCount,
            FindingCount = findingCount,
        };

    /// <summary>Kết quả AI của một nhận định, kèm ba cách hiện giá trị theo kiểu nhận định.</summary>
    public static AiClaimResultDto ToDto(
        AiClaimResult result,
        string claimCode,
        string claimTitle,
        string valueType) => new()
        {
            Id = result.Id,
            RunId = result.RunId,
            ClaimDefinitionId = result.ClaimDefinitionId,
            ClaimCode = claimCode,
            ClaimTitle = claimTitle,
            ValueType = valueType,
            Value = result.Value,

            // Ba field giá trị là MỘT giá trị hiện ba cách — đúng một trong ba có giá trị. Cùng
            // quy ước với ClaimObservationSlotDto của OBS, nên frontend đọc hai module theo một
            // cách duy nhất.
            Level = valueType == ClaimValueTypes.Level
                ? ClaimValueCoding.DecodeLevel(result.Value)
                : null,
            YesNo = valueType == ClaimValueTypes.YesNo && result.Value is { } yesNo
                ? yesNo == ClaimValueCoding.Yes
                : null,
            Number = valueType == ClaimValueTypes.Number ? result.Value : null,
            Confidence = result.Confidence,
            Rationale = result.Rationale,
            EvidenceLocations = DeserialiseEvidence(result.EvidenceLocations),
            IsAiGenerated = result.IsAiGenerated,
        };

    /// <summary>Một nhận xét kèm trạng thái xét của nó (FR-AI-04).</summary>
    public static AiFindingDto ToDto(AiFinding finding, string? claimCode) => new()
    {
        Id = finding.Id,
        RunId = finding.RunId,
        Sequence = finding.Sequence,
        ClaimDefinitionId = finding.ClaimDefinitionId,
        ClaimCode = claimCode,
        FindingType = finding.FindingType,
        Severity = finding.Severity,
        Title = finding.Title,
        Detail = finding.Detail,
        EvidenceLocations = DeserialiseEvidence(finding.Evidence),
        Status = finding.Status,
        ReviewedByUserId = finding.ReviewedByUserId,
        ReviewedAt = finding.ReviewedAt,
        ReviewNote = finding.ReviewNote,
        IsAiGenerated = finding.IsAiGenerated,
    };

    /// <summary>
    /// Đọc mảng vị trí minh chứng từ chuỗi JSON đã lưu; rỗng khi chuỗi hỏng.
    /// </summary>
    /// <remarks>
    /// Không ném khi JSON hỏng: một dòng dữ liệu cũ sai định dạng không được phép làm cả endpoint
    /// đọc trả <c>500</c>. Mảng rỗng hiện ra như <i>"không có vị trí minh chứng"</i>, và đó là
    /// đúng thứ người đọc cần thấy để báo lại.
    /// </remarks>
    internal static IReadOnlyList<string> DeserialiseEvidence(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return [];

        try
        {
            return JsonSerializer.Deserialize<List<string>>(json) ?? [];
        }
        catch (JsonException)
        {
            return [];
        }
    }
}
