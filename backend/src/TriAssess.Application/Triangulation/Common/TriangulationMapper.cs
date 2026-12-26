using System.Text.Json;
using TriAssess.Domain.Framework;
using TriAssess.Domain.Observations;
using TriAssess.Domain.Triangulation;

namespace TriAssess.Application.Triangulation.Common;

/// <summary>
/// Map entity của module TRI sang DTO. Map tay, không AutoMapper (CLAUDE.md §2.3).
/// </summary>
/// <remarks>
/// <para>
/// Tách thành một lớp riêng vì nhiều đường đọc và ghi dùng chung đúng các phép map này: ma trận
/// truy vết, endpoint chốt xung đột, nháp quyết định, mục cần xử lý. Các bản chép tay là các chỗ
/// sẽ lệch — và lệch ở ba field giá trị (<c>level</c> / <c>yesNo</c> / <c>number</c>) nghĩa là
/// frontend đọc một ô theo hai cách khác nhau tuỳ endpoint.
/// </para>
/// <para>
/// <b>Mã nhận định được lưu dưới dạng JSON mảng</b> ở <c>SuggestedOutcomeClaimCodes</c> và
/// <c>ReasonClaimCodes</c>: số phần tử không biết trước, và một bảng phụ cho một danh sách mã sẽ
/// thêm hai khoá ngoại mà không thêm khả năng truy vấn nào — các mã đó không bao giờ được lọc
/// theo.
/// </para>
/// </remarks>
public static class TriangulationMapper
{
    /// <summary>
    /// Kết quả đã gộp của một nhận định; <paramref name="internalMasked"/> che phần nói lại trụ
    /// Internal (<see cref="TriangulationReader.InternalMasked"/>).
    /// </summary>
    public static ClaimResultDto ToDto(
        ClaimResult result,
        string claimCode,
        string valueType,
        bool internalMasked = false)
    {
        // Giá trị cuối lấy từ Internal CHÍNH là lời chấm của GVHD, và phán định của nó cũng vậy.
        var isInternalValue = internalMasked && result.FinalValueSource == ClaimSourcePillars.Internal;

        return new ClaimResultDto
        {
            Id = result.Id,
            ClaimDefinitionId = result.ClaimDefinitionId,
            ClaimCode = claimCode,
            StudentId = result.StudentId,
            Status = result.Status,
            SourceCount = result.SourceCount,

            // Độ lệch cộng với hai trụ còn hiện là tính ngược ra được trụ bị che.
            Spread = internalMasked ? null : result.Spread,
            FinalValue = isInternalValue ? null : result.FinalValue,
            FinalValueSource = result.FinalValueSource,
            Verdict = isInternalValue ? null : result.Verdict,
            Ceiling = isInternalValue ? null : result.Ceiling,
            InsufficientEvidence = result.InsufficientEvidence,
            ResolutionNote = result.ResolutionNote,
            ResolvedByLecturerId = result.ResolvedByLecturerId,
            ResolvedAt = result.ResolvedAt,
            AlgorithmVersion = result.AlgorithmVersion,
            ComputedAt = result.ComputedAt,
            RowVersion = result.RowVersion,
        };
    }

    /// <summary>
    /// Một ô của ma trận truy vết; <paramref name="masked"/> che mọi field giá trị (BR-31, SCR-35).
    /// </summary>
    /// <remarks>
    /// Việc che ở ĐÂY, không ở query: một hàm map duy nhất nghĩa là không endpoint nào quên che.
    /// Ô bị che vẫn được trả ra để hội đồng biết có một trụ Industry sẽ hiện sau khi khoá.
    /// </remarks>
    public static TriangulationCellDto ToCellDto(
        string source,
        ClaimObservation? observation,
        string valueType,
        bool masked,
        CellProvenanceDto? provenance = null)
    {
        if (masked)
        {
            return new TriangulationCellDto { Source = source, Masked = true };
        }

        return new TriangulationCellDto
        {
            Source = source,
            Origin = observation?.Origin,
            Status = observation?.Status,
            Value = observation?.Value,

            // Ba field giá trị là MỘT giá trị hiện ba cách theo ValueType — cùng quy ước với
            // ClaimObservationSlotDto của OBS và AiClaimResultDto của AI.
            Level = valueType == ClaimValueTypes.Level
                ? ClaimValueCoding.DecodeLevel(observation?.Value)
                : null,
            YesNo = valueType == ClaimValueTypes.YesNo && observation?.Value is { } yesNo
                ? yesNo == ClaimValueCoding.Yes
                : null,
            Number = valueType == ClaimValueTypes.Number ? observation?.Value : null,
            InitialValue = observation?.InitialValue,
            Note = observation?.Note,
            EvidenceRefs = observation?.EvidenceRefs,
            RecordedByUserId = observation?.RecordedByUserId,
            RecordedAt = observation?.RecordedAt,
            AiRunId = observation?.AiRunId,
            SnapshotId = observation?.SnapshotId,
            Provenance = provenance,
            Masked = false,
        };
    }

    /// <summary>Một mục cần xử lý, kèm hạn THỰC TẾ đã tính theo hạn của quyết định.</summary>
    public static ActionItemDto ToDto(
        ActionItem item,
        string? claimCode,
        DateTime? decisionRevisionDueAt) => new()
        {
            Id = item.Id,
            DecisionId = item.DecisionId,
            Code = item.Code,
            Priority = item.Priority,
            ClaimDefinitionId = item.ClaimDefinitionId,
            ClaimCode = claimCode,
            Title = item.Title,
            Description = item.Description,

            // Hạn thực tế do Domain tính, không chép tay: ba chỗ hỏi cùng câu này — lúc nhóm gửi
            // trả lời, lúc job FR-TRI-10 chạy, và lúc giao diện hiện còn bao nhiêu ngày.
            DueAt = item.EffectiveDueAt(decisionRevisionDueAt),
            Status = item.Status,
            Response = item.Response,
            ResponseArtifactId = item.ResponseArtifactId,
            RespondedByUserId = item.RespondedByUserId,
            RespondedAt = item.RespondedAt,
            VerifiedByLecturerId = item.VerifiedByLecturerId,
            VerifiedAt = item.VerifiedAt,
            VerificationNote = item.VerificationNote,
            SortOrder = item.SortOrder,
        };

    /// <summary>Đọc mảng mã nhận định từ chuỗi JSON đã lưu; rỗng khi chuỗi hỏng hoặc trống.</summary>
    /// <remarks>
    /// Không ném khi JSON hỏng: một dòng dữ liệu cũ sai định dạng không được phép làm cả endpoint
    /// đọc quyết định trả <c>500</c> — cùng lý do với <c>AiRunMapper</c>.
    /// </remarks>
    public static IReadOnlyList<string> DeserialiseClaimCodes(string? json)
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

    /// <summary>Ghi mảng mã nhận định thành chuỗi JSON; <c>null</c> khi danh sách rỗng.</summary>
    /// <remarks>
    /// <c>null</c> thay vì <c>"[]"</c>: một cột rỗng nói <i>"chưa tính"</i>, còn một mảng rỗng nói
    /// <i>"đã tính và không có nhận định nào"</i> — hai việc khác nhau với FR-TRI-05.
    /// </remarks>
    public static string? SerialiseClaimCodes(IReadOnlyCollection<string> codes) =>
        codes.Count == 0 ? null : JsonSerializer.Serialize(codes);
}
