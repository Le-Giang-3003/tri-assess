using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Common.Errors;
using TriAssess.Application.Observations.Common;
using TriAssess.Application.Triangulation.Common;
using TriAssess.Domain.Observations;
using TriAssess.Domain.Scheduling;

namespace TriAssess.Application.Observations.Commands;

/// <summary>
/// FR-OBS-06 · Hội đồng ghi một lỗi phát hiện trong buổi demo — <c>docs/api/obs.md</c>.
/// </summary>
/// <remarks>
/// <para>
/// Số đếm theo mức độ nuôi hai nhận định: <c>B3</c> (nhiều nhất 3 lỗi logic nghiêm trọng) và
/// <c>B4</c> (nhiều nhất 1 show-stopper). <c>Minor</c> không nuôi nhận định nào — nó tồn tại để
/// hội đồng ghi lại thứ nhóm nên sửa mà không làm nhóm trượt điều kiện.
/// </para>
/// <para>
/// <b>Vì sao lỗi là từng DÒNG chứ không phải hai con số đếm.</b> <c>B3</c> và <c>B4</c> chỉ cần số
/// đếm, nhưng quyết định của mốc phải giải thích được từng lỗi cho nhóm (NFR-14): một con số
/// <i>"4 lỗi logic"</i> không nói nhóm phải sửa gì.
/// </para>
/// </remarks>
public sealed record CreateDemoIssueCommand(
    int ReviewSessionId,
    string Severity,
    string Title,
    string? StepsToReproduce,
    string? ScreenshotStorageKey,
    int? WorkflowId) : IRequest<DemoIssueDto>;

/// <summary>Kiểm hình dạng đầu vào của một lỗi demo (FR-OBS-06).</summary>
internal sealed class CreateDemoIssueCommandValidator : AbstractValidator<CreateDemoIssueCommand>
{
    public CreateDemoIssueCommandValidator()
    {
        RuleFor(x => x.Severity)
            .Must(DemoIssueSeverities.IsValid)
            .WithMessage($"Mức độ phải là một trong {string.Join(", ", DemoIssueSeverities.All)}.");

        RuleFor(x => x.Title).NotEmpty().MaximumLength(300);
        RuleFor(x => x.StepsToReproduce).MaximumLength(2000);
        RuleFor(x => x.ScreenshotStorageKey).MaximumLength(500);
    }
}

/// <summary>FR-OBS-06 · Thêm một lỗi demo, gán số thứ tự <c>max + 1</c> trong buổi.</summary>
/// <remarks>
/// <para>Quy tắc: NFR-05 (lớp 2 — <c>+council(session)</c>) · NFR-13.
/// Lỗi: VALIDATION_FAILED · REVIEW_SESSION_NOT_IN_PROGRESS · DEMO_TARGET_NOT_IN_TEAM ·
/// NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT · CONFLICT.</para>
/// <para>
/// <b><c>Sequence</c> được gán <c>max + 1</c> và khoá nghiệp vụ
/// <c>(ReviewSessionId, Sequence)</c> là thứ ép nó.</b> Hai phản biện ghi lỗi cùng lúc thì một bên
/// nhận <c>409</c> và gửi lại, thay vì cả hai nhận cùng số rồi một dòng bị mất — đây là phép
/// <i>kiểm rồi ghi</i> mà CLAUDE.md §2.5 nói phải có ràng buộc database, không chỉ một đoạn
/// <c>if</c>.
/// </para>
/// </remarks>
public sealed class CreateDemoIssueCommandHandler(
    IApplicationDbContext db,
    ObservationAccess access,
    DemoIssueReader reader,
    ClaimResultRecomputeService claimResults)
    : IRequestHandler<CreateDemoIssueCommand, DemoIssueDto>
{
    public async Task<DemoIssueDto> Handle(
        CreateDemoIssueCommand request,
        CancellationToken cancellationToken)
    {
        var session = await access.RequireSessionAsync(request.ReviewSessionId, cancellationToken);
        var (userId, _) = await access.EnsureCouncilMemberAsync(session.Id, cancellationToken);

        if (session.Status != ReviewSessionStatuses.InProgress)
        {
            throw ObservationErrors.ReviewSessionNotInProgress(session.Status);
        }

        if (request.WorkflowId is { } workflowId)
        {
            var belongsToTeam = await db.DemoWorkflows
                .AnyAsync(w => w.Id == workflowId && w.TeamId == session.TeamId, cancellationToken);

            if (!belongsToTeam)
            {
                throw ObservationErrors.DemoTargetNotInTeam("Workflow", workflowId, session.TeamId);
            }
        }

        var nextSequence = await db.DemoIssues
            .Where(i => i.ReviewSessionId == session.Id)
            .Select(i => (int?)i.Sequence)
            .MaxAsync(cancellationToken) ?? 0;

        var issue = new DemoIssue
        {
            ReviewSessionId = session.Id,
            Sequence = nextSequence + 1,
            Severity = request.Severity,
            Title = request.Title,
            StepsToReproduce = request.StepsToReproduce,
            ScreenshotStorageKey = request.ScreenshotStorageKey,
            WorkflowId = request.WorkflowId,
            RecordedByLecturerId = userId,
        };

        db.DemoIssues.Add(issue);
        await db.SaveChangesAsync(cancellationToken);
        await claimResults.RecomputeTeamAsync(session.TeamId, session.RoundId, cancellationToken);

        return await reader.ReadOneAsync(issue.Id, cancellationToken);
    }
}

/// <summary>FR-OBS-06 · Sửa một lỗi demo đã ghi — <c>docs/api/obs.md</c>.</summary>
/// <remarks>
/// Mọi thành viên hội đồng của lượt sửa được, không chỉ người đã ghi: một buổi demo diễn ra nhanh,
/// và việc nâng mức độ một lỗi sau khi thấy nó lặp lại là chuyện thường. Người sửa cuối được ghi
/// vào <c>AuditLogs</c> qua interceptor (NFR-13).
/// </remarks>
public sealed record UpdateDemoIssueCommand(
    int IssueId,
    string Severity,
    string Title,
    string? StepsToReproduce,
    string? ScreenshotStorageKey,
    int? WorkflowId) : IRequest<DemoIssueDto>;

/// <summary>Kiểm hình dạng đầu vào khi sửa một lỗi demo (FR-OBS-06).</summary>
internal sealed class UpdateDemoIssueCommandValidator : AbstractValidator<UpdateDemoIssueCommand>
{
    public UpdateDemoIssueCommandValidator()
    {
        RuleFor(x => x.Severity).Must(DemoIssueSeverities.IsValid);
        RuleFor(x => x.Title).NotEmpty().MaximumLength(300);
        RuleFor(x => x.StepsToReproduce).MaximumLength(2000);
        RuleFor(x => x.ScreenshotStorageKey).MaximumLength(500);
    }
}

/// <summary>FR-OBS-06 · Cập nhật một lỗi demo.</summary>
/// <remarks>
/// Quy tắc: NFR-05 · NFR-13.
/// Lỗi: VALIDATION_FAILED · REVIEW_SESSION_NOT_IN_PROGRESS · DEMO_TARGET_NOT_IN_TEAM ·
/// NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT.
/// </remarks>
public sealed class UpdateDemoIssueCommandHandler(
    IApplicationDbContext db,
    ObservationAccess access,
    DemoIssueReader reader,
    ClaimResultRecomputeService claimResults)
    : IRequestHandler<UpdateDemoIssueCommand, DemoIssueDto>
{
    public async Task<DemoIssueDto> Handle(
        UpdateDemoIssueCommand request,
        CancellationToken cancellationToken)
    {
        var issue = await db.DemoIssues
            .FirstOrDefaultAsync(i => i.Id == request.IssueId, cancellationToken)
            ?? throw new NotFoundException("lỗi demo", request.IssueId);

        var session = await access.RequireSessionAsync(issue.ReviewSessionId, cancellationToken);
        await access.EnsureCouncilMemberAsync(session.Id, cancellationToken);

        if (session.Status != ReviewSessionStatuses.InProgress)
        {
            throw ObservationErrors.ReviewSessionNotInProgress(session.Status);
        }

        if (request.WorkflowId is { } workflowId)
        {
            var belongsToTeam = await db.DemoWorkflows
                .AnyAsync(w => w.Id == workflowId && w.TeamId == session.TeamId, cancellationToken);

            if (!belongsToTeam)
            {
                throw ObservationErrors.DemoTargetNotInTeam("Workflow", workflowId, session.TeamId);
            }
        }

        issue.Severity = request.Severity;
        issue.Title = request.Title;
        issue.StepsToReproduce = request.StepsToReproduce;
        issue.ScreenshotStorageKey = request.ScreenshotStorageKey;
        issue.WorkflowId = request.WorkflowId;

        await db.SaveChangesAsync(cancellationToken);
        await claimResults.RecomputeTeamAsync(session.TeamId, session.RoundId, cancellationToken);

        return await reader.ReadOneAsync(issue.Id, cancellationToken);
    }
}

/// <summary>FR-OBS-06 · Xoá một lỗi demo ghi nhầm — <c>docs/api/obs.md</c>.</summary>
/// <remarks>
/// <para>
/// Xoá CỨNG, khác dòng biên bản (xoá mềm). Lý do: một lỗi demo ghi nhầm chưa bao giờ là một phán
/// định — nó là một quan sát sai, và giữ nó lại sẽ làm số đếm của <c>B3</c>/<c>B4</c> sai. Nội
/// dung đã xoá vẫn còn trong <c>AuditLogs</c> (NFR-13), nên dấu vết không mất.
/// </para>
/// <para>
/// Khác dòng biên bản vì dòng biên bản đã được người khác ĐỌC trong buổi và là một phần của bản
/// ghi chính thức (FR-OBS-11); một lỗi demo thì chỉ là một số đếm.
/// </para>
/// </remarks>
public sealed record DeleteDemoIssueCommand(int IssueId) : IRequest;

/// <summary>FR-OBS-06 · Xoá một lỗi demo.</summary>
/// <remarks>
/// Quy tắc: NFR-05 · NFR-13.
/// Lỗi: REVIEW_SESSION_NOT_IN_PROGRESS · NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT.
/// </remarks>
public sealed class DeleteDemoIssueCommandHandler(
    IApplicationDbContext db,
    ObservationAccess access,
    ClaimResultRecomputeService claimResults)
    : IRequestHandler<DeleteDemoIssueCommand>
{
    public async Task Handle(DeleteDemoIssueCommand request, CancellationToken cancellationToken)
    {
        var issue = await db.DemoIssues
            .FirstOrDefaultAsync(i => i.Id == request.IssueId, cancellationToken)
            ?? throw new NotFoundException("lỗi demo", request.IssueId);

        var session = await access.RequireSessionAsync(issue.ReviewSessionId, cancellationToken);
        await access.EnsureCouncilMemberAsync(session.Id, cancellationToken);

        if (session.Status != ReviewSessionStatuses.InProgress)
        {
            throw ObservationErrors.ReviewSessionNotInProgress(session.Status);
        }

        db.DemoIssues.Remove(issue);
        await db.SaveChangesAsync(cancellationToken);
        await claimResults.RecomputeTeamAsync(session.TeamId, session.RoundId, cancellationToken);
    }
}

/// <summary>
/// Đọc lỗi demo của một lượt, kèm số đếm theo mức độ — dùng chung bởi ba command và một query.
/// </summary>
/// <remarks>
/// Số đếm được tính ở đây chứ không để frontend đếm: cùng con số này nuôi nhận định <c>B3</c> và
/// <c>B4</c> qua quy tắc dẫn xuất (FR-TRI-01), nên giao diện và nhận định phải đọc cùng một phép
/// đếm — nếu không thì hội đồng thấy "3 lỗi logic" mà hệ thống kết luận theo 4.
/// </remarks>
public sealed class DemoIssueReader(IApplicationDbContext db)
{
    public async Task<DemoIssueSetDto> ReadAsync(int reviewSessionId, CancellationToken cancellationToken)
    {
        var items = await ReadItemsAsync(i => i.ReviewSessionId == reviewSessionId, cancellationToken);

        return new DemoIssueSetDto
        {
            ReviewSessionId = reviewSessionId,
            MinorCount = items.Count(i => i.Severity == DemoIssueSeverities.Minor),
            LogicErrorCount = items.Count(i => i.Severity == DemoIssueSeverities.LogicError),
            ShowStopperCount = items.Count(i => i.Severity == DemoIssueSeverities.ShowStopper),
            Items = items,
        };
    }

    public async Task<DemoIssueDto> ReadOneAsync(int issueId, CancellationToken cancellationToken) =>
        (await ReadItemsAsync(i => i.Id == issueId, cancellationToken)).FirstOrDefault()
        ?? throw new NotFoundException("lỗi demo", issueId);

    private Task<List<DemoIssueDto>> ReadItemsAsync(
        System.Linq.Expressions.Expression<Func<DemoIssue, bool>> filter,
        CancellationToken cancellationToken) =>
        db.DemoIssues
            .AsNoTracking()
            .Where(filter)
            .OrderBy(i => i.Sequence)
            .Select(i => new DemoIssueDto(
                i.Id,
                i.Sequence,
                i.Severity,
                i.Title,
                i.StepsToReproduce,
                i.ScreenshotStorageKey,
                i.WorkflowId,
                i.RecordedByLecturerId,
                i.RecordedByLecturer.User.FullName,
                i.CreatedAt,
                i.UpdatedAt))
            .ToListAsync(cancellationToken);
}
