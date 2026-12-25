using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Common.Options;
using TriAssess.Application.Triangulation.Common;
using TriAssess.Domain.Ai;
using TriAssess.Domain.Framework;
using TriAssess.Domain.Registration;

namespace TriAssess.Application.AiAssessment.Common;

/// <summary>
/// FR-AI-02, FR-AI-03 · Chạy một lần đánh giá AI đã được xếp hàng: gọi nhà cung cấp, kiểm kết quả,
/// lưu kết quả nhận định và nhận xét.
/// </summary>
/// <remarks>
/// <para>
/// Phục vụ: FR-AI-02, FR-AI-03 · Quy tắc: BR-22, BR-34 · NFR-10 (timeout) · NFR-26 · NFR-27.
/// </para>
/// <para>
/// <b>Lớp này KHÔNG ghi quan sát Industry.</b> Nó chỉ ghi ba bảng của chính module AI. Quan sát mà
/// TRI-2 đọc được dẫn xuất từ đây bởi <c>DerivedObservationEngine</c> của FR-TRI-01, vì đó là
/// function làm chủ cột <c>ClaimObservations.Source = Industry</c> (SRS §3.1.5: mọi chuyển trạng
/// thái phải có một FR làm chủ). Hai đường ghi vào cùng một bảng là hai bộ luật sẽ lệch nhau — và
/// ở đây chúng sẽ lệch về đúng thứ nguy hiểm nhất: khi nào một nguồn là <i>Unavailable</i>.
/// </para>
/// <para>
/// <b>Lời gọi ra ngoài KHÔNG nằm trong transaction</b> (CLAUDE.md §2.5): run được ghi
/// <c>Running</c> và lưu TRƯỚC, lời gọi xảy ra sau, kết quả lưu bằng một lần
/// <c>SaveChangesAsync</c> khác. Nhờ vậy một lời gọi 2 phút không giữ khoá nào, và một tiến trình
/// bị kill giữa đường để lại một run <c>Running</c> nhìn thấy được thay vì một transaction treo.
/// </para>
/// <para>
/// <b>Mọi nhánh lỗi kết thúc ở một run <c>Failed</c> có lý do, không ở một exception.</b> BR-34
/// nói rõ AI lỗi là <i>thiếu bằng chứng</i>, không phải lỗi hệ thống — xem hợp đồng của
/// <see cref="IAiAssessmentClient"/>.
/// </para>
/// </remarks>
public sealed class AiRunService(
    IApplicationDbContext db,
    AiPromptBuilder promptBuilder,
    AiAccess access,
    IAiAssessmentClient client,
    ClaimResultRecomputeService claimResults,
    IDateTimeProvider clock,
    IOptions<AiOptions> options,
    ILogger<AiRunService> logger)
{
    /// <summary>
    /// Thực hiện một lần chạy đang ở <c>Queued</c>.
    /// </summary>
    /// <param name="runId">Lần chạy do FR-AI-01 tạo.</param>
    /// <param name="cancellationToken">Token huỷ.</param>
    /// <remarks>
    /// <b>Idempotent theo trạng thái</b>: một run không còn ở <c>Queued</c> bị bỏ qua. Việc nền có
    /// thể chạy lại cùng một việc sau khi khởi động lại, và chạy lại một run đã xong sẽ ghi bộ kết
    /// quả thứ hai cho cùng một lần chạy — thứ mà khoá nghiệp vụ của <c>AiClaimResults</c> chặn,
    /// nhưng chỉ sau khi đã tiêu token thật.
    /// </remarks>
    public async Task RunAsync(int runId, CancellationToken cancellationToken)
    {
        var run = await db.AiAssessmentRuns.FirstOrDefaultAsync(r => r.Id == runId, cancellationToken);

        if (run is null)
        {
            logger.LogWarning("Lần chạy AI {RunId} không còn tồn tại.", runId);
            return;
        }

        if (run.Status != AiRunStatuses.Queued)
        {
            logger.LogInformation(
                "Lần chạy AI {RunId} đang ở {Status} nên bỏ qua (idempotent).", runId, run.Status);
            return;
        }

        run.Status = AiRunStatuses.Running;
        await db.SaveChangesAsync(cancellationToken);

        var submission = await access.RequireSubmissionAsync(run.SubmissionId, cancellationToken);
        var request = await promptBuilder.BuildAsync(
            submission, options.Value.MaxTokensPerRun, cancellationToken);

        if (request is null)
        {
            // FR-AI-01 đã chặn trường hợp này, nhưng khung có thể bị đổi giữa lúc xếp hàng và lúc
            // chạy. Kết thúc bằng Failed có lý do thay vì ném: một run treo ở Running mãi mãi là
            // thứ không ai dọn được.
            await CompleteAsFailedAsync(
                run,
                "Khung đánh giá của mốc không còn nhận định nào có nguồn Industry do AI cung cấp.",
                promptTokens: 0,
                completionTokens: 0,
                cancellationToken);

            return;
        }

        if (request.Checks.Count == 0)
        {
            // Mọi kiểm đều thiếu dữ liệu đầu vào (chưa nộp tài liệu, chưa đồng bộ code…). Không gọi
            // model: hỏi một câu không thể trả lời chỉ tốn token và mời nó bịa (BR-34).
            run.RequestLog = SerialiseRequestLog(request, []);

            await CompleteAsFailedAsync(
                run,
                "Chưa đủ dữ liệu đầu vào cho kiểm AI nào (tài liệu chưa trích được, mã nguồn chưa "
                + "đồng bộ hoặc chưa có use case), nên không gọi AI. Quan sát Industry do AI cung "
                + "cấp là \"thiếu bằng chứng\" (BR-34).",
                promptTokens: 0,
                completionTokens: 0,
                cancellationToken);

            return;
        }

        // ACID tradeoff: lời gọi nhà cung cấp nằm NGOÀI transaction — đổi lấy việc không giữ khoá
        // suốt một lời gọi mạng dài (NFR-10 cho nó tới 120 giây). Phần bù: run đã ở `Running` và
        // lưu, nên mọi nhánh kết thúc dưới đây đều ghi được trạng thái cuối; một tiến trình bị kill
        // giữa đường để lại một run `Running` mà người vận hành thấy được.
        var result = await client.RunAsync(request, cancellationToken);

        run.RequestLog = SerialiseRequestLog(request, result.SkippedClaimCodes);

        if (!result.IsSuccess)
        {
            await CompleteAsFailedAsync(
                run,
                result.Error ?? "Nhà cung cấp AI không trả về kết quả dùng được.",
                result.PromptTokens,
                result.CompletionTokens,
                cancellationToken);

            return;
        }

        await WriteResultsAsync(run, submission, request, result, cancellationToken);

        // FR-TRI-01 · quan sát Industry lấy từ lần chạy vừa xong, nên tính lại ngay (NFR-03).
        await claimResults.RecomputeTeamAsync(submission.TeamId, submission.RoundId, cancellationToken);
    }

    /// <summary>Lưu kết quả nhận định, nhận xét và trạng thái của một lần chạy thành công.</summary>
    /// <remarks>
    /// MỘT lần <c>SaveChangesAsync</c> cho cả ba thay đổi — EF bọc nó trong một transaction
    /// (CLAUDE.md §2.5). Tách ra nhiều lần lưu sẽ để lại một run <c>Succeeded</c> mà thiếu một
    /// phần kết quả, và không có cách nào biết phần nào thiếu.
    /// </remarks>
    private async Task WriteResultsAsync(
        AiAssessmentRun run,
        AiSubmissionContext submission,
        AiAssessmentRequest request,
        AiAssessmentResult result,
        CancellationToken cancellationToken)
    {
        var claims = await ReadClaimsByCodeAsync(submission.FrameworkId, cancellationToken);
        var checksByClaimCode = request.Checks.ToDictionary(c => c.ClaimCode, StringComparer.Ordinal);

        var sequence = 0;

        foreach (var outcome in result.Checks)
        {
            if (!claims.TryGetValue(outcome.ClaimCode, out var claim)) continue;
            if (!checksByClaimCode.ContainsKey(outcome.ClaimCode)) continue;

            db.AiClaimResults.Add(new AiClaimResult
            {
                RunId = run.Id,
                ClaimDefinitionId = claim.ClaimDefinitionId,
                Value = DecodeValue(claim.ValueType, outcome),
                Confidence = outcome.Confidence,
                Rationale = outcome.Rationale,
                EvidenceLocations = JsonSerializer.Serialize(outcome.EvidenceLocations),
                IsAiGenerated = true,
            });
        }

        foreach (var finding in result.Findings)
        {
            // Nhận xét trỏ tới một mã nhận định không có trong khung thì vẫn được lưu, chỉ là
            // không gắn khoá: nội dung của nó vẫn hữu ích cho người đọc, và bỏ nó đi là bỏ mất
            // một phần của FR-AI-03 vì một chi tiết của model.
            var claimDefinitionId = finding.ClaimCode is not null
                && claims.TryGetValue(finding.ClaimCode, out var findingClaim)
                    ? findingClaim.ClaimDefinitionId
                    : (int?)null;

            db.AiFindings.Add(new AiFinding
            {
                RunId = run.Id,
                Sequence = ++sequence,
                ClaimDefinitionId = claimDefinitionId,
                FindingType = AiFindingTypes.IsValid(finding.FindingType)
                    ? finding.FindingType
                    : AiFindingTypes.Risk,
                Severity = AiFindingSeverities.IsValid(finding.Severity)
                    ? finding.Severity
                    : AiFindingSeverities.Medium,
                Title = finding.Title,
                Detail = finding.Detail,
                Evidence = JsonSerializer.Serialize(finding.EvidenceLocations),
                Status = AiFindingStatuses.Open,
                IsAiGenerated = true,
            });
        }

        await ApplyUseCaseCodeEvidenceAsync(run, submission, result, cancellationToken);

        run.Status = AiRunStatuses.Succeeded;
        run.CompletedAt = clock.UtcNow;
        run.PromptTokens = result.PromptTokens;
        run.CompletionTokens = result.CompletionTokens;
        run.EstimatedCostUsd = EstimateCost(result.PromptTokens, result.CompletionTokens);

        await db.SaveChangesAsync(cancellationToken);
    }

    /// <summary>
    /// FR-AI-02 · Ghi kết quả của kiểm <c>ai.usecase_code_found</c> vào
    /// <c>UseCases.AiCodeEvidence</c>.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Cột đó thuộc bảng của REG nhưng AI là chủ sở hữu giá trị của nó (xem
    /// <see cref="UseCase.AiCodeEvidence"/>): nó là bằng chứng Industry cho nhận định <c>B1</c>, và
    /// nó phải nằm cạnh use case để màn hình truy vết hiện được <i>"use case này có code chưa"</i>
    /// mà không phải đọc kết quả của một lần chạy.
    /// </para>
    /// <para>
    /// <b>Chỉ ghi khi chính kiểm đó có trong lần chạy</b>: một lần chạy không hỏi về code không
    /// được phép xoá kết quả của lần chạy trước. Bỏ phép kiểm này đi nghĩa là mỗi lần chạy AI cho
    /// một kiểm khác sẽ reset mọi use case về <c>Unknown</c>.
    /// </para>
    /// </remarks>
    private async Task ApplyUseCaseCodeEvidenceAsync(
        AiAssessmentRun run,
        AiSubmissionContext submission,
        AiAssessmentResult result,
        CancellationToken cancellationToken)
    {
        // Chỉ ghi use case mà kiểm đó ĐÃ KẾT LUẬN (Found / NotFound) — Unknown thì giữ nguyên, để
        // một lần chạy không hỏi về code không xoá kết quả của lần trước. Kết luận nay là THEO TỪNG
        // use case, không còn "tỉ lệ > 0 thì đánh dấu mọi use case Found".
        var verdicts = result.UseCaseCodeVerdicts
            .Where(v => v.State != AiCodeEvidenceStates.Unknown)
            .ToDictionary(v => v.UseCaseCode, v => v.State, StringComparer.OrdinalIgnoreCase);

        if (verdicts.Count == 0) return;

        var useCases = await db.UseCases
            .Where(u => u.TeamId == submission.TeamId
                && u.RegisteredInReport3
                && u.TeamStatus != UseCaseTeamStatuses.Dropped)
            .ToListAsync(cancellationToken);

        foreach (var useCase in useCases)
        {
            if (!verdicts.TryGetValue(useCase.Code, out var state)) continue;

            useCase.AiCodeEvidence = state;
            useCase.AiRunId = run.Id;
        }
    }

    /// <summary>Kết thúc một lần chạy ở <c>Failed</c> kèm lý do — BR-34, không phải lỗi hệ thống.</summary>
    private async Task CompleteAsFailedAsync(
        AiAssessmentRun run,
        string error,
        int promptTokens,
        int completionTokens,
        CancellationToken cancellationToken)
    {
        run.Status = AiRunStatuses.Failed;
        run.CompletedAt = clock.UtcNow;
        run.Error = error;
        run.PromptTokens = promptTokens;
        run.CompletionTokens = completionTokens;
        run.EstimatedCostUsd = EstimateCost(promptTokens, completionTokens);

        await db.SaveChangesAsync(cancellationToken);

        logger.LogWarning(
            "Lần chạy AI {RunId} thất bại: {Error}. Quan sát Industry của nó là \"thiếu bằng "
            + "chứng\" (BR-34), không phải lỗi hệ thống.",
            run.Id,
            error);
    }

    /// <summary>
    /// Giải mã câu trả lời của AI sang thang chung của <see cref="ClaimValueCoding"/>.
    /// </summary>
    /// <remarks>
    /// Trả <c>null</c> khi câu trả lời không dùng được cho kiểu của nhận định — một dòng
    /// <c>AiClaimResults</c> có <c>Value</c> rỗng kèm lý do vẫn hữu ích cho người đọc, trong khi
    /// một giá trị đoán sẽ đi vào TRI-2 như một con số thật.
    /// </remarks>
    private static decimal? DecodeValue(string valueType, AiCheckOutcome outcome)
    {
        var value = valueType switch
        {
            ClaimValueTypes.Level => ClaimValueCoding.EncodeLevel(outcome.Level),
            ClaimValueTypes.YesNo => outcome.YesNo is { } yesNo
                ? ClaimValueCoding.EncodeYesNo(yesNo)
                : null,
            ClaimValueTypes.Number => outcome.Number,
            _ => null,
        };

        return value is not null && ClaimValueCoding.IsAcceptable(valueType, value.Value)
            ? value
            : null;
    }

    /// <summary>Nhận định của khung, tra theo mã — để map câu trả lời của AI về khoá.</summary>
    private async Task<Dictionary<string, AiClaimRef>> ReadClaimsByCodeAsync(
        int? frameworkId,
        CancellationToken cancellationToken)
    {
        if (frameworkId is null) return [];

        var claims = await db.ClaimDefinitions
            .AsNoTracking()
            .Where(c => c.FrameworkId == frameworkId)
            .Select(c => new AiClaimRef(c.Id, c.Code, c.ValueType))
            .ToListAsync(cancellationToken);

        return claims.ToDictionary(c => c.Code, StringComparer.Ordinal);
    }

    /// <summary>
    /// Chi phí ước tính của một lần chạy, USD. Chỉ để hiện cho người vận hành — không chặn gì.
    /// </summary>
    private decimal EstimateCost(int promptTokens, int completionTokens) =>
        Math.Round(
            (promptTokens / 1_000_000m * options.Value.InputCostPerMillionTokensUsd)
            + (completionTokens / 1_000_000m * options.Value.OutputCostPerMillionTokensUsd),
            6,
            MidpointRounding.AwayFromZero);

    /// <summary>
    /// Bản ghi những gì ĐÃ gửi cho nhà cung cấp — FR-AI-05 yêu cầu hiện được điều đó.
    /// </summary>
    /// <remarks>
    /// Lưu phần MÔ TẢ chứ không lưu toàn văn prompt: toàn văn có thể dài hàng trăm nghìn ký tự và
    /// nhân lên theo từng lần chạy của từng nhóm. Thứ FR-AI-05 cần là <i>loại dữ liệu nào đã được
    /// gửi</i>, và danh sách dưới đây trả lời đúng câu đó.
    /// </remarks>
    private static string SerialiseRequestLog(
        AiAssessmentRequest request,
        IReadOnlyList<string> skippedClaimCodes) =>
        JsonSerializer.Serialize(new
        {
            promptVersion = request.PromptVersion,
            maxTokens = request.MaxTokens,
            checkKeys = request.Checks.Select(c => c.CheckKey).ToList(),
            documentTypes = request.Documents.Select(d => d.ArtifactTypeCode).ToList(),
            codeInventoryPathCount = request.CodeInventory.Count,
            useCaseCount = request.RegisteredUseCases.Count,
            personalDataRemoved = new[] { "studentEmail", "studentCode" },

            // Phần cho màn "AI đã làm gì": cái gì được hỏi, cái gì bị bỏ và vì sao, tài liệu nào đọc
            // được. Chỉ MÃ và cờ — không có nội dung tài liệu hay đường dẫn code.
            documents = request.Documents
                .Select(d => new { type = d.ArtifactTypeCode, contentRead = d.Excerpt is not null })
                .ToList(),
            askedChecks = request.Checks
                .Select(c => new { claimCode = c.ClaimCode, checkKey = c.CheckKey })
                .ToList(),
            droppedChecks = (request.DroppedChecks ?? [])
                .Select(d => new { claimCode = d.ClaimCode, checkKey = d.CheckKey, reason = d.Reason })
                .ToList(),
            skippedClaimCodes,
        });
}

/// <summary>Nhận định của khung ở dạng tối thiểu để map câu trả lời của AI.</summary>
/// <param name="ClaimDefinitionId">Khoá nhận định.</param>
/// <param name="Code">Mã nhận định.</param>
/// <param name="ValueType">Kiểu giá trị — quyết định cách giải mã câu trả lời.</param>
public sealed record AiClaimRef(int ClaimDefinitionId, string Code, string ValueType);
