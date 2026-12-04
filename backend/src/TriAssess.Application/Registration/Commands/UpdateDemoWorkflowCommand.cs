using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Common.Errors;
using TriAssess.Application.Registration.Common;
using TriAssess.Domain.Identity;
using TriAssess.Domain.Registration;

namespace TriAssess.Application.Registration.Commands;

/// <summary>
/// FR-REG-08 và FR-REG-09 · Sửa một demo workflow — api doc §4.3. PATCH: <c>null</c> = KHÔNG ĐỔI.
/// </summary>
/// <param name="UseCaseIds">Gửi lên là THAY CẢ TẬP use case được bao phủ; <c>null</c> = không đổi.</param>
/// <param name="ChangeNote">
/// Căn cứ của thay đổi. BẮT BUỘC khi danh sách đã chốt (FR-REG-09) và bỏ qua khi chưa chốt.
/// </param>
public sealed record UpdateDemoWorkflowCommand(
    int WorkflowId,
    string? Title,
    string? Actors,
    string? Preconditions,
    string? ExpectedResult,
    bool? HasExceptionBranch,
    int? DurationMinutes,
    int? PresenterStudentId,
    bool ClearPresenter,
    int? SortOrder,
    IReadOnlyList<int>? UseCaseIds,
    string? ChangeNote) : IRequest<DemoWorkflowDto>;

internal sealed class UpdateDemoWorkflowCommandValidator : AbstractValidator<UpdateDemoWorkflowCommand>
{
    public UpdateDemoWorkflowCommandValidator()
    {
        RuleFor(x => x.Title)
            .NotEmpty().MaximumLength(200)
            .When(x => x.Title is not null)
            .WithMessage("Tiêu đề workflow không được rỗng và tối đa 200 ký tự.");

        RuleFor(x => x.Actors)
            .NotEmpty().MaximumLength(300)
            .When(x => x.Actors is not null)
            .WithMessage("Danh sách actor không được rỗng và tối đa 300 ký tự.");

        RuleFor(x => x.ExpectedResult)
            .NotEmpty().MaximumLength(1000)
            .When(x => x.ExpectedResult is not null)
            .WithMessage("Kết quả mong đợi không được rỗng và tối đa 1000 ký tự.");

        RuleFor(x => x.Preconditions)
            .MaximumLength(1000).WithMessage("Tiền điều kiện tối đa 1000 ký tự.");

        RuleFor(x => x.ChangeNote)
            .MaximumLength(1000).WithMessage("Ghi chú thay đổi tối đa 1000 ký tự.");

        RuleFor(x => x.DurationMinutes)
            .InclusiveBetween(1, DemoWorkflowRules.MaxDurationMinutes)
            .When(x => x.DurationMinutes is not null)
            .WithMessage($"Thời lượng phải trong khoảng 1–{DemoWorkflowRules.MaxDurationMinutes} phút.");

        RuleFor(x => x.UseCaseIds)
            .NotEmpty()
            .When(x => x.UseCaseIds is not null)
            .WithMessage("Gửi `useCaseIds` thì phải có ít nhất một use case (FR-REG-08).");

        RuleFor(x => x.UseCaseIds)
            .Must(ids => ids!.Distinct().Count() == ids!.Count)
            .When(x => x.UseCaseIds is { Count: > 0 })
            .WithMessage("Mỗi use case chỉ được gửi một lần.");

        RuleFor(x => x)
            .Must(x => !(x.ClearPresenter && x.PresenterStudentId is not null))
            .WithName("presenterStudentId")
            .WithMessage("Không gửi đồng thời `presenterStudentId` và `clearPresenter`.");
    }
}

/// <summary>
/// FR-REG-08 · Sửa một workflow trước khi chốt (leader), hoặc FR-REG-09 · sửa SAU khi chốt
/// (GVHD, kèm ghi chú bắt buộc).
/// </summary>
/// <remarks>
/// <para>Quy tắc: BR-05 · BR-26 · NFR-13 (thay đổi sau khi chốt vào audit log).
/// Lỗi: VALIDATION_FAILED · DEMO_WORKFLOW_USE_CASE_NOT_IN_TEAM ·
/// DEMO_WORKFLOW_CHANGE_NOTE_REQUIRED · DEMO_WORKFLOWS_FROZEN · FORBIDDEN_ROLE ·
/// FORBIDDEN_ASSIGNMENT · NOT_FOUND.</para>
/// <para>
/// <b>Người được sửa đổi theo trạng thái chốt, và đó chính là FR-REG-09.</b> Trước khi chốt,
/// workflow là bản nháp của nhóm nên chỉ leader sửa (BR-05). Sau khi chốt, danh sách là hợp đồng
/// demo mà quyết định Review 2 đã công bố dựa trên — FR-REG-09 nói rõ "sau đó chỉ đổi khi có ghi
/// chú của GVHD hoặc phản biện". Vì vậy sau khi chốt, leader nhận <c>423</c> và GVHD sửa được
/// nhưng phải kèm <c>changeNote</c>; ghi chú đó đi vào <c>AuditLogs</c> qua interceptor cùng với
/// giá trị cũ/mới, đúng tiêu chí chấp nhận của FR-REG-09.
/// </para>
/// <para>
/// <b>Sau khi chốt, GVHD <i>hoặc</i> phản biện sửa được</b> — đúng chữ của FR-REG-09. Hai vai được
/// hỏi ở <see cref="EnsureCanEditAsync"/> theo thứ tự GVHD trước, phản biện sau, vì GVHD là đường
/// đi thường xuyên và chỉ nhánh phản biện mới phải join tới <c>CouncilMembers</c>. Phép kiểm phản
/// biện hỏi theo <b>NHÓM</b> chứ không theo một lượt (<c>IAssignmentGuard.IsTeamReviewerAsync</c>):
/// FR-REG-09 nói về con người của nhóm, không về một buổi cụ thể.
/// </para>
/// <para>
/// Tập use case được thay bằng cách GỘP theo <c>UseCaseId</c> chứ không xoá sạch rồi thêm lại:
/// khoá chính của bảng nối là <c>(WorkflowId, UseCaseId)</c>, và EF không bảo đảm mọi DELETE đi
/// trước mọi INSERT trong một <c>SaveChangesAsync</c> — nên xoá-rồi-thêm cùng một cặp khoá có thể
/// nổ vì trùng khoá chính.
/// </para>
/// </remarks>
public sealed class UpdateDemoWorkflowCommandHandler(
    IApplicationDbContext db,
    ICurrentUser currentUser,
    IAssignmentGuard assignmentGuard,
    IDateTimeProvider clock)
    : IRequestHandler<UpdateDemoWorkflowCommand, DemoWorkflowDto>
{
    public async Task<DemoWorkflowDto> Handle(
        UpdateDemoWorkflowCommand request,
        CancellationToken cancellationToken)
    {
        var workflow = await db.RequireWorkflowAsync(request.WorkflowId, cancellationToken);

        await EnsureCanEditAsync(workflow, request.ChangeNote, cancellationToken);

        if (request.Title is not null) workflow.Title = request.Title.Trim();
        if (request.Actors is not null) workflow.Actors = request.Actors.Trim();
        if (request.ExpectedResult is not null) workflow.ExpectedResult = request.ExpectedResult.Trim();
        if (request.HasExceptionBranch is not null) workflow.HasExceptionBranch = request.HasExceptionBranch.Value;
        if (request.DurationMinutes is not null) workflow.DurationMinutes = request.DurationMinutes.Value;
        if (request.SortOrder is not null) workflow.SortOrder = request.SortOrder.Value;

        if (request.Preconditions is not null)
        {
            workflow.Preconditions = DemoWorkflowWriteRules.Normalize(request.Preconditions);
        }

        if (request.PresenterStudentId is not null)
        {
            workflow.PresenterStudentId = request.PresenterStudentId;
        }
        else if (request.ClearPresenter)
        {
            workflow.PresenterStudentId = null;
        }

        if (request.UseCaseIds is not null)
        {
            await db.EnsureUseCasesBelongToTeamAsync(
                workflow.TeamId, request.UseCaseIds, cancellationToken);

            ApplyUseCases(workflow, request.UseCaseIds);
        }

        // Ghi chú của lần sửa sau khi chốt KHÔNG có cột riêng trên DemoWorkflows: FR-REG-09 yêu
        // cầu nó được GHI VÀO AUDIT LOG, và `DemoNote` là ghi chú về KẾT QUẢ DEMO (trụ External,
        // do hội đồng ghi) nên dùng nó ở đây sẽ ghi đè dữ liệu của người khác. Ghi chú đi vào
        // AuditLogs qua một dòng riêng cùng transaction — xem RecordChangeNote.
        if (workflow.IsFrozen) RecordChangeNote(workflow, request.ChangeNote!);

        await db.SaveChangesAsync(cancellationToken);

        return (await db.RequireWorkflowAsync(workflow.Id, cancellationToken)).ToDto();
    }

    /// <summary>
    /// Chưa chốt → chỉ leader. Đã chốt → GVHD <b>hoặc phản biện</b> của nhóm, và phải có ghi chú
    /// (FR-REG-09).
    /// </summary>
    /// <remarks>
    /// Hai vai chứ không một: FR-REG-09 ghi actor là <c>SYS, SUP, REV</c> và tiêu chí chấp nhận là
    /// <i>"changes need a note from the supervisor or a reviewer"</i>. Phạm vi của phản biện là
    /// NHÓM, không phải một lượt — xem <c>IAssignmentGuard.IsTeamReviewerAsync</c>.
    /// </remarks>
    private async Task EnsureCanEditAsync(
        DemoWorkflow workflow,
        string? changeNote,
        CancellationToken cancellationToken)
    {
        var userId = currentUser.RequireUserId();

        if (!workflow.IsFrozen)
        {
            await assignmentGuard.EnsureTeamLeaderAsync(userId, workflow.TeamId, cancellationToken);
            return;
        }

        // Sinh viên nhận 423 chứ không 403: lý do họ không sửa được là TRẠNG THÁI của dữ liệu,
        // không phải phân công của họ — leader vẫn là leader, chỉ danh sách đã đóng (CLAUDE.md §3.2).
        if (currentUser.Roles.Contains(RoleNames.Student))
        {
            throw RegistrationErrors.DemoWorkflowsFrozen(workflow.FrozenAt!.Value);
        }

        // GVHD được hỏi TRƯỚC vì đó là đường đi thường xuyên; chỉ khi không phải GVHD mới tra
        // CouncilMembers, nên lần sửa của GVHD không phải trả giá cho một truy vấn join ba bảng.
        var isSupervisor = await assignmentGuard.IsTeamSupervisorAsync(
            userId, workflow.TeamId, cancellationToken);

        if (!isSupervisor
            && !await assignmentGuard.IsTeamReviewerAsync(userId, workflow.TeamId, cancellationToken))
        {
            throw RegistrationErrors.DemoWorkflowEditorNotAssigned(userId, workflow.TeamId);
        }

        if (string.IsNullOrWhiteSpace(changeNote))
        {
            throw RegistrationErrors.DemoWorkflowChangeNoteRequired();
        }
    }

    /// <summary>Gộp tập use case được bao phủ theo <c>UseCaseId</c>.</summary>
    private void ApplyUseCases(DemoWorkflow workflow, IReadOnlyList<int> useCaseIds)
    {
        var kept = useCaseIds.ToHashSet();

        foreach (var useCaseId in kept)
        {
            if (workflow.UseCaseLinks.Any(l => l.UseCaseId == useCaseId)) continue;

            workflow.UseCaseLinks.Add(new DemoWorkflowUseCase { UseCaseId = useCaseId });
        }

        db.DemoWorkflowUseCases.RemoveRange(
            workflow.UseCaseLinks.Where(l => !kept.Contains(l.UseCaseId)).ToList());
    }

    /// <summary>
    /// FR-REG-09 · Ghi căn cứ của lần sửa sau khi chốt vào <c>AuditLogs</c>.
    /// </summary>
    /// <remarks>
    /// Dòng ghi tay này KHÔNG phá NFR-13: interceptor vẫn ghi giá trị cũ/mới của chính workflow
    /// như mọi thay đổi khác, dòng này chỉ THÊM lời giải thích mà interceptor không thể biết —
    /// cùng khuôn với <c>RoundTransitionAudit</c> của FR-ACD-08.
    /// </remarks>
    private void RecordChangeNote(DemoWorkflow workflow, string changeNote) =>
        db.AuditLogs.Add(DemoWorkflowAudit.DescribeChangeAfterFreeze(
            workflow,
            changeNote,
            clock.UtcNow,
            currentUser.UserId,
            currentUser.IpAddress));
}
