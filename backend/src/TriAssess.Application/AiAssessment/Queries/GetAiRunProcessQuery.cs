using System.Text.Json;
using MediatR;
using Microsoft.EntityFrameworkCore;
using TriAssess.Application.AiAssessment.Common;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Common.Errors;
using TriAssess.Domain.Registration;

namespace TriAssess.Application.AiAssessment.Queries;

/// <summary>
/// FR-AI-05 · "AI đã làm gì" của một lần chạy: dữ liệu nào đã gửi, kiểm nào được hỏi, kiểm nào bị
/// bỏ và vì sao, và kết luận về code của TỪNG use case — <c>docs/api/ai.md</c>.
/// </summary>
/// <remarks>
/// <b>Bị BR-31 che giống <see cref="GetAiClaimResultsQuery"/></b>: nó tiết lộ kết luận của AI về
/// từng use case, tức bằng chứng Industry. GVHD đọc được ngay; thành viên hội đồng nhận
/// <c>403 FORBIDDEN_BEFORE_JUDGMENT_LOCK</c> tới khi lượt của nhóm khoá đánh giá.
/// </remarks>
/// <param name="RunId">Lần chạy.</param>
public sealed record GetAiRunProcessQuery(int RunId) : IRequest<AiRunProcessDto>;

/// <summary>FR-AI-05 · Đọc quá trình của một lần chạy, có kiểm BR-31.</summary>
/// <remarks>
/// <para>Quy tắc: BR-22 · BR-31 · BR-34 · NFR-05 (lớp 2 và lớp 3).
/// Lỗi: NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_BEFORE_JUDGMENT_LOCK.</para>
/// <para>
/// Chỉ trả MÃ và cờ, không trả nội dung tài liệu hay đường dẫn code: nội dung đó đã lọc dữ liệu
/// cá nhân khi gửi đi (NFR-26) và không có lý do để đưa lại ra API. Lý do một kiểm bị bỏ là
/// <i>mã</i> (<see cref="AiDroppedReasons"/>) để frontend tự dịch.
/// </para>
/// <para>
/// Lần chạy cũ ghi <c>RequestLog</c> trước đợt này thiếu các field mới: chúng đọc ra rỗng chứ không
/// làm endpoint lỗi.
/// </para>
/// </remarks>
public sealed class GetAiRunProcessQueryHandler(IApplicationDbContext db, AiAccess access)
    : IRequestHandler<GetAiRunProcessQuery, AiRunProcessDto>
{
    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };

    public async Task<AiRunProcessDto> Handle(
        GetAiRunProcessQuery request,
        CancellationToken cancellationToken)
    {
        var run = await db.AiAssessmentRuns
            .AsNoTracking()
            .FirstOrDefaultAsync(r => r.Id == request.RunId, cancellationToken)
            ?? throw new NotFoundException("lần chạy AI", request.RunId);

        var submission = await access.RequireSubmissionAsync(run.SubmissionId, cancellationToken);

        await access.EnsureCanReadResultsAsync(submission, cancellationToken);

        var log = Parse(run.RequestLog);

        var useCases = await db.UseCases
            .AsNoTracking()
            .Where(u => u.TeamId == submission.TeamId
                && u.RegisteredInReport3
                && u.TeamStatus != UseCaseTeamStatuses.Dropped)
            .OrderBy(u => u.Code)
            .Select(u => new AiRunProcessUseCaseDto
            {
                Code = u.Code,
                Name = u.Name,
                CodeEvidence = u.AiCodeEvidence,
                JudgedByThisRun = u.AiRunId == run.Id,
            })
            .ToListAsync(cancellationToken);

        return new AiRunProcessDto
        {
            RunId = run.Id,
            Status = run.Status,
            PromptVersion = log.PromptVersion ?? run.PromptVersion,
            CodeFileCount = log.CodeInventoryPathCount,
            UseCaseCount = log.UseCaseCount,
            Documents = log.Documents
                .Select(d => new AiRunProcessDocumentDto { Type = d.Type, ContentRead = d.ContentRead })
                .ToList(),
            AskedChecks = log.AskedChecks
                .Select(c => new AiRunProcessCheckDto { ClaimCode = c.ClaimCode, Skipped = log.SkippedClaimCodes.Contains(c.ClaimCode) })
                .ToList(),
            DroppedChecks = log.DroppedChecks
                .Select(c => new AiRunProcessDroppedCheckDto { ClaimCode = c.ClaimCode, Reason = c.Reason })
                .ToList(),
            UseCases = useCases,
        };
    }

    /// <summary>Đọc <c>RequestLog</c>; log rỗng hoặc hỏng thì trả mọi thứ rỗng thay vì ném.</summary>
    private static RequestLogShape Parse(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return new RequestLogShape();

        try
        {
            return JsonSerializer.Deserialize<RequestLogShape>(json, JsonOptions) ?? new RequestLogShape();
        }
        catch (JsonException)
        {
            return new RequestLogShape();
        }
    }

    private sealed class RequestLogShape
    {
        public string? PromptVersion { get; init; }

        public int CodeInventoryPathCount { get; init; }

        public int UseCaseCount { get; init; }

        public List<LogDocument> Documents { get; init; } = [];

        public List<LogCheck> AskedChecks { get; init; } = [];

        public List<LogDropped> DroppedChecks { get; init; } = [];

        public List<string> SkippedClaimCodes { get; init; } = [];
    }

    private sealed class LogDocument
    {
        public string Type { get; init; } = "";

        public bool ContentRead { get; init; }
    }

    private sealed class LogCheck
    {
        public string ClaimCode { get; init; } = "";
    }

    private sealed class LogDropped
    {
        public string ClaimCode { get; init; } = "";

        public string Reason { get; init; } = "";
    }
}

/// <summary>FR-AI-05 · Quá trình của một lần chạy — chỉ mã và cờ, không có nội dung.</summary>
public sealed class AiRunProcessDto
{
    public int RunId { get; init; }

    /// <summary><c>Queued</c> · <c>Running</c> · <c>Succeeded</c> · <c>Failed</c>.</summary>
    public string Status { get; init; } = null!;

    public string PromptVersion { get; init; } = null!;

    /// <summary>Số đường dẫn file code đã gửi (sau khi lọc rác và cắt trần).</summary>
    public int CodeFileCount { get; init; }

    /// <summary>Số use case đã đăng ký đã gửi.</summary>
    public int UseCaseCount { get; init; }

    /// <summary>Tài liệu của bộ minh chứng và cờ nội dung đã đọc được hay chưa.</summary>
    public IReadOnlyList<AiRunProcessDocumentDto> Documents { get; init; } = [];

    /// <summary>Các kiểm đã được hỏi; <c>Skipped</c> khi model không kết luận có căn cứ.</summary>
    public IReadOnlyList<AiRunProcessCheckDto> AskedChecks { get; init; } = [];

    /// <summary>Các kiểm KHÔNG được hỏi vì thiếu dữ liệu, kèm mã lý do.</summary>
    public IReadOnlyList<AiRunProcessDroppedCheckDto> DroppedChecks { get; init; } = [];

    /// <summary>Trạng thái code của từng use case đã đăng ký.</summary>
    public IReadOnlyList<AiRunProcessUseCaseDto> UseCases { get; init; } = [];
}

/// <summary>Một tài liệu của bộ minh chứng.</summary>
public sealed class AiRunProcessDocumentDto
{
    /// <summary>Mã tag tài liệu.</summary>
    public string Type { get; init; } = null!;

    /// <summary><c>false</c> khi định dạng không đọc được, file hỏng, hoặc chạm trần ký tự.</summary>
    public bool ContentRead { get; init; }
}

/// <summary>Một kiểm đã được hỏi.</summary>
public sealed class AiRunProcessCheckDto
{
    public string ClaimCode { get; init; } = null!;

    /// <summary><c>true</c> khi model được hỏi nhưng không kết luận có căn cứ (BR-34).</summary>
    public bool Skipped { get; init; }
}

/// <summary>Một kiểm không được hỏi.</summary>
public sealed class AiRunProcessDroppedCheckDto
{
    public string ClaimCode { get; init; } = null!;

    /// <summary><c>NO_CODE_INVENTORY</c> · <c>NO_USE_CASES</c> · <c>NO_DOCUMENT_TEXT</c>.</summary>
    public string Reason { get; init; } = null!;
}

/// <summary>Trạng thái code của một use case.</summary>
public sealed class AiRunProcessUseCaseDto
{
    public string Code { get; init; } = null!;

    public string Name { get; init; } = null!;

    /// <summary><c>Found</c> · <c>NotFound</c> · <c>Unknown</c>.</summary>
    public string CodeEvidence { get; init; } = null!;

    /// <summary><c>true</c> khi trạng thái này do CHÍNH lần chạy này kết luận.</summary>
    public bool JudgedByThisRun { get; init; }
}
