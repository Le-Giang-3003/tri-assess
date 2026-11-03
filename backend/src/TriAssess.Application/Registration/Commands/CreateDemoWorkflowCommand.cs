using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Common.Errors;
using TriAssess.Application.Registration.Common;
using TriAssess.Domain.Registration;

namespace TriAssess.Application.Registration.Commands;

/// <summary>
/// FR-REG-08 · Leader đăng ký một demo workflow — api doc §4.3.
/// </summary>
/// <param name="Actors">Danh sách actor, phân cách bằng dấu phẩy.</param>
/// <param name="HasExceptionBranch">Workflow này có đi nhánh ngoại lệ không (BR-26).</param>
/// <param name="UseCaseIds">Use case mà workflow bao phủ. Phải thuộc cùng nhóm.</param>
public sealed record CreateDemoWorkflowCommand(
    int TeamId,
    string Code,
    string Title,
    string Actors,
    string? Preconditions,
    string ExpectedResult,
    bool HasExceptionBranch,
    int DurationMinutes,
    int? PresenterStudentId,
    int? SortOrder,
    IReadOnlyList<int> UseCaseIds) : IRequest<DemoWorkflowDto>;

internal sealed class CreateDemoWorkflowCommandValidator : AbstractValidator<CreateDemoWorkflowCommand>
{
    public CreateDemoWorkflowCommandValidator()
    {
        RuleFor(x => x.Code)
            .NotEmpty().WithMessage("Mã workflow là bắt buộc.")
            .MaximumLength(10).WithMessage("Mã workflow tối đa 10 ký tự.");

        RuleFor(x => x.Title)
            .NotEmpty().WithMessage("Tiêu đề workflow là bắt buộc.")
            .MaximumLength(200).WithMessage("Tiêu đề workflow tối đa 200 ký tự.");

        RuleFor(x => x.Actors)
            .NotEmpty().WithMessage("Phải khai ít nhất một actor — BR-26 kiểm phủ main actor theo field này.")
            .MaximumLength(300).WithMessage("Danh sách actor tối đa 300 ký tự.");

        RuleFor(x => x.ExpectedResult)
            .NotEmpty().WithMessage("Kết quả mong đợi là bắt buộc — hội đồng cần biết phải quan sát gì.")
            .MaximumLength(1000).WithMessage("Kết quả mong đợi tối đa 1000 ký tự.");

        RuleFor(x => x.Preconditions)
            .MaximumLength(1000).WithMessage("Tiền điều kiện tối đa 1000 ký tự.");

        RuleFor(x => x.DurationMinutes)
            .InclusiveBetween(1, DemoWorkflowRules.MaxDurationMinutes)
            .WithMessage($"Thời lượng phải trong khoảng 1–{DemoWorkflowRules.MaxDurationMinutes} phút.");

        RuleFor(x => x.UseCaseIds)
            .NotEmpty().WithMessage(
                "Workflow phải bao phủ ít nhất một use case (FR-REG-08): chuỗi truy vết đi từ "
                + "tính năng qua use case rồi mới tới workflow, nên workflow rỗng không chứng minh "
                + "được gì.");

        RuleFor(x => x.UseCaseIds)
            .Must(ids => ids.Distinct().Count() == ids.Count)
            .When(x => x.UseCaseIds is { Count: > 0 })
            .WithMessage("Mỗi use case chỉ được gửi một lần.");
    }
}

/// <summary>
/// FR-REG-08 · Thêm một demo workflow cùng danh sách use case nó bao phủ.
/// </summary>
/// <remarks>
/// <para>Quy tắc: BR-05 (chỉ leader) · BR-26 (trần số workflow).
/// Lỗi: VALIDATION_FAILED · DEMO_WORKFLOW_CODE_TAKEN · DEMO_WORKFLOW_LIMIT_REACHED ·
/// DEMO_WORKFLOW_USE_CASE_NOT_IN_TEAM · DEMO_WORKFLOWS_FROZEN · FORBIDDEN_ROLE ·
/// FORBIDDEN_ASSIGNMENT · NOT_FOUND.</para>
/// <para>
/// <b>Chỉ TRẦN của BR-26 được áp ở đây, không áp sàn.</b> Nhóm phải tạo được workflow thứ nhất
/// trước khi có workflow thứ tư, nên "ít nhất 4" chỉ là điều kiện LÚC CHỐT
/// (<c>DemoWorkflowFreezeCheck</c>). Trần thì áp ngay, vì tạo cái thứ tám là chắc chắn sai và
/// báo sớm thì nhóm không mất công soạn.
/// </para>
/// </remarks>
public sealed class CreateDemoWorkflowCommandHandler(
    IApplicationDbContext db,
    RegistrationAccess access,
    ICurrentUser currentUser,
    IAssignmentGuard assignmentGuard)
    : IRequestHandler<CreateDemoWorkflowCommand, DemoWorkflowDto>
{
    public async Task<DemoWorkflowDto> Handle(
        CreateDemoWorkflowCommand request,
        CancellationToken cancellationToken)
    {
        var userId = currentUser.RequireUserId();

        await access.RequireTeamAsync(request.TeamId, cancellationToken);
        await assignmentGuard.EnsureTeamLeaderAsync(userId, request.TeamId, cancellationToken);
        await db.EnsureNotFrozenAsync(request.TeamId, cancellationToken);

        var code = request.Code.Trim().ToUpperInvariant();

        if (await db.DemoWorkflows.AnyAsync(
                w => w.TeamId == request.TeamId && w.Code == code, cancellationToken))
        {
            throw RegistrationErrors.DemoWorkflowCodeTaken(code);
        }

        var current = await db.DemoWorkflows
            .CountAsync(w => w.TeamId == request.TeamId, cancellationToken);

        if (current >= DemoWorkflowRules.MaxWorkflows)
        {
            throw RegistrationErrors.DemoWorkflowLimitReached(current);
        }

        await db.EnsureUseCasesBelongToTeamAsync(
            request.TeamId, request.UseCaseIds, cancellationToken);

        var workflow = new DemoWorkflow
        {
            TeamId = request.TeamId,
            Code = code,
            Title = request.Title.Trim(),
            Actors = request.Actors.Trim(),
            Preconditions = DemoWorkflowWriteRules.Normalize(request.Preconditions),
            ExpectedResult = request.ExpectedResult.Trim(),
            HasExceptionBranch = request.HasExceptionBranch,
            DurationMinutes = request.DurationMinutes,
            PresenterStudentId = request.PresenterStudentId,

            // Thứ tự hiển thị mặc định là cuối danh sách, để thứ tự nhóm tạo cũng là thứ tự demo.
            SortOrder = request.SortOrder ?? current + 1,
        };

        foreach (var useCaseId in request.UseCaseIds)
        {
            workflow.UseCaseLinks.Add(new DemoWorkflowUseCase { UseCaseId = useCaseId });
        }

        db.DemoWorkflows.Add(workflow);
        await db.SaveChangesAsync(cancellationToken);

        return (await db.RequireWorkflowAsync(workflow.Id, cancellationToken)).ToDto();
    }
}

/// <summary>Luật dùng chung bởi ba command ghi của FR-REG-08 và lệnh chốt của FR-REG-09.</summary>
public static class DemoWorkflowWriteRules
{
    public static string? Normalize(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    /// <summary>
    /// FR-REG-09 · Ném <c>423 DEMO_WORKFLOWS_FROZEN</c> nếu danh sách của nhóm đã chốt.
    /// </summary>
    /// <remarks>
    /// Kiểm trên CẢ TẬP, không trên một workflow: chốt là thao tác đặt <c>FrozenAt</c> cho mọi
    /// workflow của nhóm, nên "nhóm đã chốt" nghĩa là có ít nhất một workflow đã chốt. Dùng
    /// "có ít nhất một" chứ không "tất cả" để một workflow lọt vào sau lúc chốt (nếu có lỗi nào
    /// khác xảy ra) không mở lại cả cửa.
    /// </remarks>
    public static async Task EnsureNotFrozenAsync(
        this IApplicationDbContext db,
        int teamId,
        CancellationToken cancellationToken)
    {
        var frozenAt = await db.DemoWorkflows
            .Where(w => w.TeamId == teamId && w.FrozenAt != null)
            .Select(w => w.FrozenAt)
            .FirstOrDefaultAsync(cancellationToken);

        if (frozenAt is not null) throw RegistrationErrors.DemoWorkflowsFrozen(frozenAt.Value);
    }

    /// <summary>
    /// FR-REG-08 · Mọi use case được gửi lên phải thuộc chính nhóm đó (Database Design §4.6).
    /// </summary>
    public static async Task EnsureUseCasesBelongToTeamAsync(
        this IApplicationDbContext db,
        int teamId,
        IReadOnlyList<int> useCaseIds,
        CancellationToken cancellationToken)
    {
        if (useCaseIds.Count == 0) return;

        var ids = useCaseIds.Distinct().ToList();

        var owned = await db.UseCases
            .Where(u => u.TeamId == teamId && ids.Contains(u.Id))
            .Select(u => u.Id)
            .ToListAsync(cancellationToken);

        var foreign = ids.Except(owned).OrderBy(id => id).ToList();

        if (foreign.Count > 0)
        {
            throw RegistrationErrors.DemoWorkflowUseCaseNotInTeam(foreign);
        }
    }

    /// <summary>Workflow theo id kèm use case nó bao phủ, hoặc <c>404</c>.</summary>
    public static async Task<DemoWorkflow> RequireWorkflowAsync(
        this IApplicationDbContext db,
        int workflowId,
        CancellationToken cancellationToken) =>
        await db.DemoWorkflows
            .Include(w => w.UseCaseLinks)
            .ThenInclude(l => l.UseCase)
            .FirstOrDefaultAsync(w => w.Id == workflowId, cancellationToken)
        ?? throw new NotFoundException("demo workflow", workflowId);
}
