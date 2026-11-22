using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using TriAssess.Application.AiAssessment.Commands;
using TriAssess.Application.AiAssessment.Common;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Common.Errors;
using TriAssess.Application.Common.Options;
using TriAssess.Domain.Ai;

namespace TriAssess.Application.AiAssessment.Queries;

/// <summary>
/// FR-AI-01 · Trạng thái của một lần chạy — <c>docs/api/ai.md</c>.
/// </summary>
/// <remarks>
/// Cửa phân quyền là cửa KÍCH HOẠT, không phải cửa đọc kết quả: FR-AI-01 nói rõ thành viên hội
/// đồng <i>"only see the run status"</i> trước khi khoá đánh giá — họ ĐƯỢC thấy trạng thái, và
/// phải thấy, để biết kết quả đã có sẵn chưa khi buổi review bắt đầu.
/// </remarks>
/// <param name="RunId">Lần chạy cần đọc.</param>
public sealed record GetAiRunQuery(int RunId) : IRequest<AiRunDto>;

/// <summary>FR-AI-01 · Đọc một lần chạy, không trả kết quả nhận định hay nhận xét nào.</summary>
/// <remarks>
/// <para>Quy tắc: BR-31 · NFR-05 (lớp 2).
/// Lỗi: NOT_FOUND · FORBIDDEN_ROLE.</para>
/// </remarks>
public sealed class GetAiRunQueryHandler(IApplicationDbContext db, AiAccess access)
    : IRequestHandler<GetAiRunQuery, AiRunDto>
{
    public async Task<AiRunDto> Handle(GetAiRunQuery request, CancellationToken cancellationToken)
    {
        var run = await db.AiAssessmentRuns
            .AsNoTracking()
            .FirstOrDefaultAsync(r => r.Id == request.RunId, cancellationToken)
            ?? throw new NotFoundException("lần chạy AI", request.RunId);

        var submission = await access.RequireSubmissionAsync(run.SubmissionId, cancellationToken);

        await access.EnsureCanTriggerAsync(submission, cancellationToken);

        var claimResultCount = await db.AiClaimResults
            .CountAsync(r => r.RunId == run.Id, cancellationToken);

        var findingCount = await db.AiFindings.CountAsync(f => f.RunId == run.Id, cancellationToken);

        return AiRunMapper.ToDto(
            run,
            submission.TeamId,
            submission.RoundId,
            reused: false,
            claimResultCount,
            findingCount);
    }
}

/// <summary>
/// FR-AI-01 · Các lần chạy của một bộ minh chứng, mới nhất trước — <c>docs/api/ai.md</c>.
/// </summary>
/// <remarks>
/// Có endpoint danh sách vì NFR-22 cần so các lần chạy với nhau: một bộ minh chứng được chạy lại
/// nhiều lần với các phiên bản prompt khác nhau, và người đánh giá phải thấy được cả chuỗi.
/// </remarks>
/// <param name="SubmissionId">Bộ minh chứng.</param>
public sealed record ListAiRunsQuery(int SubmissionId) : IRequest<IReadOnlyList<AiRunDto>>;

/// <summary>FR-AI-01 · Đọc mọi lần chạy của một bộ minh chứng.</summary>
/// <remarks>
/// <para>Quy tắc: BR-31 · NFR-05 (lớp 2).
/// Lỗi: NOT_FOUND · FORBIDDEN_ROLE.</para>
/// <para>
/// KHÔNG phân trang: một bộ minh chứng có vài lần chạy, không phải vài nghìn — và một endpoint
/// phân trang ở đây sẽ buộc frontend dựng điều hướng cho một danh sách luôn vừa một trang.
/// </para>
/// </remarks>
public sealed class ListAiRunsQueryHandler(IApplicationDbContext db, AiAccess access)
    : IRequestHandler<ListAiRunsQuery, IReadOnlyList<AiRunDto>>
{
    public async Task<IReadOnlyList<AiRunDto>> Handle(
        ListAiRunsQuery request,
        CancellationToken cancellationToken)
    {
        var submission = await access.RequireSubmissionAsync(request.SubmissionId, cancellationToken);

        await access.EnsureCanTriggerAsync(submission, cancellationToken);

        var runs = await db.AiAssessmentRuns
            .AsNoTracking()
            .Where(r => r.SubmissionId == submission.SubmissionId)
            .OrderByDescending(r => r.StartedAt)
            .ToListAsync(cancellationToken);

        var claimCounts = await db.AiClaimResults
            .AsNoTracking()
            .Where(r => r.Run.SubmissionId == submission.SubmissionId)
            .GroupBy(r => r.RunId)
            .Select(g => new { RunId = g.Key, Count = g.Count() })
            .ToListAsync(cancellationToken);

        var findingCounts = await db.AiFindings
            .AsNoTracking()
            .Where(f => f.Run.SubmissionId == submission.SubmissionId)
            .GroupBy(f => f.RunId)
            .Select(g => new { RunId = g.Key, Count = g.Count() })
            .ToListAsync(cancellationToken);

        var claimCountByRun = claimCounts.ToDictionary(c => c.RunId, c => c.Count);
        var findingCountByRun = findingCounts.ToDictionary(c => c.RunId, c => c.Count);

        return runs
            .Select(run => AiRunMapper.ToDto(
                run,
                submission.TeamId,
                submission.RoundId,
                reused: false,
                claimCountByRun.GetValueOrDefault(run.Id),
                findingCountByRun.GetValueOrDefault(run.Id)))
            .ToList();
    }
}

/// <summary>
/// FR-AI-02 · Kết quả nhận định của một lần chạy — <c>docs/api/ai.md</c>.
/// </summary>
/// <remarks>
/// <b>Đây là một trong hai endpoint bị BR-31 che.</b> GVHD đọc được ngay; thành viên hội đồng nhận
/// <c>403 FORBIDDEN_BEFORE_JUDGMENT_LOCK</c> tới khi lượt của nhóm khoá đánh giá.
/// </remarks>
/// <param name="RunId">Lần chạy.</param>
public sealed record GetAiClaimResultsQuery(int RunId) : IRequest<IReadOnlyList<AiClaimResultDto>>;

/// <summary>FR-AI-02 · Đọc kết quả nhận định, có kiểm BR-31.</summary>
/// <remarks>
/// <para>Quy tắc: BR-31 · NFR-05 (lớp 2 và lớp 3) · NFR-15 (nhãn AI-generated đi cùng từng dòng).
/// Lỗi: NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_BEFORE_JUDGMENT_LOCK.</para>
/// <para>
/// Lần chạy chưa xong thì trả RỖNG, không ném: <c>Queued</c> và <c>Running</c> là trạng thái hợp
/// lệ, và frontend đã biết chúng qua <c>GET /ai-runs/{id}</c>.
/// </para>
/// </remarks>
public sealed class GetAiClaimResultsQueryHandler(IApplicationDbContext db, AiAccess access)
    : IRequestHandler<GetAiClaimResultsQuery, IReadOnlyList<AiClaimResultDto>>
{
    public async Task<IReadOnlyList<AiClaimResultDto>> Handle(
        GetAiClaimResultsQuery request,
        CancellationToken cancellationToken)
    {
        var run = await db.AiAssessmentRuns
            .AsNoTracking()
            .FirstOrDefaultAsync(r => r.Id == request.RunId, cancellationToken)
            ?? throw new NotFoundException("lần chạy AI", request.RunId);

        var submission = await access.RequireSubmissionAsync(run.SubmissionId, cancellationToken);

        await access.EnsureCanReadResultsAsync(submission, cancellationToken);

        var rows = await db.AiClaimResults
            .AsNoTracking()
            .Where(r => r.RunId == run.Id)
            .Select(r => new
            {
                Result = r,
                r.ClaimDefinition.Code,
                r.ClaimDefinition.Title,
                r.ClaimDefinition.ValueType,
                r.ClaimDefinition.SortOrder,
            })
            .OrderBy(r => r.SortOrder)
            .ThenBy(r => r.Code)
            .ToListAsync(cancellationToken);

        return rows
            .Select(r => AiRunMapper.ToDto(r.Result, r.Code, r.Title, r.ValueType))
            .ToList();
    }
}

/// <summary>
/// FR-AI-03 · Nhận xét của một lần chạy — <c>docs/api/ai.md</c>.
/// </summary>
/// <remarks>Bị BR-31 che giống <see cref="GetAiClaimResultsQuery"/>.</remarks>
/// <param name="RunId">Lần chạy.</param>
/// <param name="Status">Lọc theo trạng thái xét; <c>null</c> = mọi trạng thái.</param>
public sealed record GetAiFindingsQuery(int RunId, string? Status)
    : IRequest<IReadOnlyList<AiFindingDto>>;

/// <summary>FR-AI-03 · Đọc nhận xét, có kiểm BR-31.</summary>
/// <remarks>
/// <para>Quy tắc: BR-31 · NFR-05 (lớp 2 và lớp 3) · NFR-15.
/// Lỗi: NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_BEFORE_JUDGMENT_LOCK.</para>
/// <para>
/// Sắp theo mức độ NẶNG trước rồi tới thứ tự gốc: người xét có thời gian hữu hạn trong buổi
/// review, nên thứ đáng xem trước phải ở trên.
/// </para>
/// </remarks>
public sealed class GetAiFindingsQueryHandler(IApplicationDbContext db, AiAccess access)
    : IRequestHandler<GetAiFindingsQuery, IReadOnlyList<AiFindingDto>>
{
    public async Task<IReadOnlyList<AiFindingDto>> Handle(
        GetAiFindingsQuery request,
        CancellationToken cancellationToken)
    {
        var run = await db.AiAssessmentRuns
            .AsNoTracking()
            .FirstOrDefaultAsync(r => r.Id == request.RunId, cancellationToken)
            ?? throw new NotFoundException("lần chạy AI", request.RunId);

        var submission = await access.RequireSubmissionAsync(run.SubmissionId, cancellationToken);

        await access.EnsureCanReadResultsAsync(submission, cancellationToken);

        var query = db.AiFindings.AsNoTracking().Where(f => f.RunId == run.Id);

        if (AiFindingStatuses.IsValid(request.Status))
        {
            query = query.Where(f => f.Status == request.Status);
        }

        var rows = await query
            .Select(f => new { Finding = f, ClaimCode = f.ClaimDefinition!.Code })
            .ToListAsync(cancellationToken);

        var severityOrder = AiFindingSeverities.All.ToList();

        return rows
            .OrderByDescending(r => severityOrder.IndexOf(r.Finding.Severity))
            .ThenBy(r => r.Finding.Sequence)
            .Select(r => AiRunMapper.ToDto(r.Finding, r.ClaimCode))
            .ToList();
    }
}

/// <summary>
/// FR-AI-05 · Cấu hình AI của một kỳ kèm danh sách dữ liệu được gửi — <c>docs/api/ai.md</c>.
/// </summary>
/// <param name="TermId">Kỳ cần đọc.</param>
public sealed record GetTermAiSettingsQuery(int TermId) : IRequest<TermAiSettingsDto>;

/// <summary>FR-AI-05 · Đọc công tắc AI của kỳ và hai danh sách dữ liệu.</summary>
/// <remarks>
/// <para>Quy tắc: NFR-26.
/// Lỗi: NOT_FOUND · FORBIDDEN_ROLE.</para>
/// <para>
/// Hai danh sách dữ liệu được trả về ở cả đường ĐỌC, không chỉ sau khi ghi: FR-AI-05 yêu cầu hệ
/// thống <i>hiện</i> chúng, và người dùng phải đọc được mà không phải đổi một cấu hình.
/// </para>
/// </remarks>
public sealed class GetTermAiSettingsQueryHandler(
    IApplicationDbContext db,
    IAiAssessmentClient client,
    IOptions<AiOptions> options)
    : IRequestHandler<GetTermAiSettingsQuery, TermAiSettingsDto>
{
    public async Task<TermAiSettingsDto> Handle(
        GetTermAiSettingsQuery request,
        CancellationToken cancellationToken)
    {
        var term = await db.Terms
            .AsNoTracking()
            .Where(t => t.Id == request.TermId)
            .Select(t => new { t.Id, t.Code, t.AiEnabled })
            .FirstOrDefaultAsync(cancellationToken)
            ?? throw new NotFoundException("kỳ", request.TermId);

        return TermAiSettingsReader.ToDto(term.Id, term.Code, term.AiEnabled, client, options.Value);
    }
}
