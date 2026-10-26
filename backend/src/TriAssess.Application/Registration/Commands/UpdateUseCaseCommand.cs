using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Common.Errors;
using TriAssess.Application.Registration.Common;
using TriAssess.Domain.Registration;

namespace TriAssess.Application.Registration.Commands;

/// <summary>
/// FR-REG-06 · Leader sửa một use case — api doc §4.3. PATCH: <c>null</c> = KHÔNG ĐỔI.
/// </summary>
/// <param name="ClearFeature">
/// <c>true</c> để GỠ tính năng khỏi use case. Cần cờ riêng vì <c>null</c> ở
/// <paramref name="FeatureId"/> đã mang nghĩa "không đổi".
/// </param>
public sealed record UpdateUseCaseCommand(
    int UseCaseId,
    string? Name,
    int? FeatureId,
    bool ClearFeature,
    bool? RegisteredInReport3,
    int? TransactionCount,
    string? TeamStatus,
    string? ChangeNote) : IRequest<UseCaseDto>;

internal sealed class UpdateUseCaseCommandValidator : AbstractValidator<UpdateUseCaseCommand>
{
    public UpdateUseCaseCommandValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty().MaximumLength(300)
            .When(x => x.Name is not null)
            .WithMessage("Tên use case không được rỗng và tối đa 300 ký tự.");

        RuleFor(x => x.TransactionCount)
            .GreaterThanOrEqualTo(1)
            .When(x => x.TransactionCount is not null)
            .WithMessage("`transactionCount` phải ≥ 1.");

        RuleFor(x => x.TeamStatus)
            .Must(UseCaseTeamStatuses.IsValid)
            .When(x => x.TeamStatus is not null)
            .WithMessage($"`teamStatus` phải là một trong: {string.Join(", ", UseCaseTeamStatuses.All)}.");

        RuleFor(x => x.ChangeNote)
            .MaximumLength(1000).WithMessage("Ghi chú thay đổi tối đa 1000 ký tự.");

        RuleFor(x => x)
            .Must(x => !(x.ClearFeature && x.FeatureId is not null))
            .WithName("featureId")
            .WithMessage("Không gửi đồng thời `featureId` và `clearFeature`.");

        // Mã use case KHÔNG sửa được: nó là khoá nghiệp vụ và đã in trong Report 3 mà hội đồng
        // đọc. Đổi mã là làm mọi tham chiếu ngoài hệ thống trỏ sai, nên lệnh này không nhận `code`.
    }
}

/// <summary>
/// FR-REG-06 và FR-REG-07 · Sửa một use case, và XOÁ xác nhận của GVHD nếu trạng thái nhóm khai
/// đổi.
/// </summary>
/// <remarks>
/// <para>Quy tắc: BR-05 · BR-33.
/// Lỗi: VALIDATION_FAILED · USE_CASE_FEATURE_NOT_IN_BASELINE · USE_CASE_CHANGE_NOTE_REQUIRED ·
/// USE_CASES_LOCKED · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT · NOT_FOUND.</para>
/// <para>
/// <b>Xoá xác nhận khi trạng thái đổi là tiêu chí chấp nhận của FR-REG-07</b>, không phải một
/// tối ưu. Một lần xác nhận của GVHD chỉ nói về đúng trạng thái lúc đó: giữ nó lại sau khi nhóm
/// đổi từ <c>InProgress</c> sang <c>Completed</c> sẽ biến nó thành lời xác nhận cho một điều GVHD
/// chưa từng xem.
/// </para>
/// <para>
/// Không mở transaction tường minh: một lần <c>SaveChangesAsync</c> trên một dòng, và cả hai
/// luật được kiểm đều không phải <i>kiểm rồi ghi</i> trên dữ liệu người khác đổi được
/// (CLAUDE.md §2.5).
/// </para>
/// </remarks>
public sealed class UpdateUseCaseCommandHandler(
    IApplicationDbContext db,
    ICurrentUser currentUser,
    IAssignmentGuard assignmentGuard,
    UseCaseEditWindow editWindow)
    : IRequestHandler<UpdateUseCaseCommand, UseCaseDto>
{
    public async Task<UseCaseDto> Handle(
        UpdateUseCaseCommand request,
        CancellationToken cancellationToken)
    {
        var userId = currentUser.RequireUserId();
        var useCase = await db.RequireUseCaseAsync(request.UseCaseId, cancellationToken);

        await assignmentGuard.EnsureTeamLeaderAsync(userId, useCase.TeamId, cancellationToken);
        await editWindow.EnsureEditableAsync(useCase.TeamId, cancellationToken);

        var targetStatus = request.TeamStatus ?? useCase.TeamStatus;
        var targetNote = request.ChangeNote is not null
            ? UseCaseRules.NormalizeNote(request.ChangeNote)
            : useCase.ChangeNote;

        UseCaseRules.EnsureChangeNotePresent(targetStatus, targetNote);

        if (request.FeatureId is not null)
        {
            await db.EnsureFeatureInBaselineAsync(
                useCase.TeamId, request.FeatureId, cancellationToken);

            useCase.FeatureId = request.FeatureId;
        }
        else if (request.ClearFeature)
        {
            useCase.FeatureId = null;
        }

        if (request.Name is not null) useCase.Name = request.Name.Trim();
        if (request.RegisteredInReport3 is not null) useCase.RegisteredInReport3 = request.RegisteredInReport3.Value;
        if (request.TransactionCount is not null) useCase.TransactionCount = request.TransactionCount.Value;
        if (request.ChangeNote is not null) useCase.ChangeNote = targetNote;

        if (targetStatus != useCase.TeamStatus)
        {
            useCase.TeamStatus = targetStatus;

            // FR-REG-07: đổi trạng thái thì xác nhận bị xoá — xem ghi chú của lớp.
            useCase.SupervisorConfirmedAt = null;
        }

        await db.SaveChangesAsync(cancellationToken);

        return (await db.RequireUseCaseAsync(useCase.Id, cancellationToken)).ToDto();
    }
}

/// <summary>
/// FR-REG-07 · GVHD xác nhận trạng thái use case của nhóm — từng cái hoặc HÀNG LOẠT.
/// </summary>
/// <param name="TeamId">Nhóm có sổ use case.</param>
/// <param name="UseCaseIds">
/// Các use case cần xác nhận. <c>null</c> hoặc rỗng = xác nhận MỌI use case chưa bị bỏ của nhóm —
/// đó chính là nhánh "hàng loạt" của FR-REG-07.
/// </param>
public sealed record ConfirmUseCasesCommand(int TeamId, IReadOnlyList<int>? UseCaseIds)
    : IRequest<IReadOnlyList<UseCaseDto>>;

/// <summary>
/// FR-REG-07 · Đặt <c>SupervisorConfirmedAt</c> cho các use case được chọn.
/// </summary>
/// <remarks>
/// <para>Quy tắc: BR-01. Lỗi: USE_CASES_LOCKED · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT ·
/// NOT_FOUND.</para>
/// <para>
/// <b>Use case đã bị <c>Dropped</c> không được xác nhận</b>, kể cả khi id của nó được gửi lên:
/// xác nhận nghĩa là "tôi đã xem và đồng ý với trạng thái nhóm khai", còn một use case bị bỏ thì
/// thứ cần GVHD xem là <c>changeNote</c>, không phải trạng thái. Chúng bị BỎ QUA chứ không làm cả
/// lệnh thất bại — GVHD bấm "xác nhận tất cả" không nên bị chặn vì nhóm có một use case bị bỏ.
/// </para>
/// <para>
/// Id không thuộc nhóm thì KHÔNG âm thầm bỏ qua mà trả <c>404</c>: một GVHD gửi id sai cần biết
/// mình chưa xác nhận thứ mình tưởng đã xác nhận.
/// </para>
/// </remarks>
public sealed class ConfirmUseCasesCommandHandler(
    IApplicationDbContext db,
    RegistrationAccess access,
    ICurrentUser currentUser,
    IAssignmentGuard assignmentGuard,
    UseCaseEditWindow editWindow,
    IDateTimeProvider clock)
    : IRequestHandler<ConfirmUseCasesCommand, IReadOnlyList<UseCaseDto>>
{
    public async Task<IReadOnlyList<UseCaseDto>> Handle(
        ConfirmUseCasesCommand request,
        CancellationToken cancellationToken)
    {
        var userId = currentUser.RequireUserId();

        await access.RequireTeamAsync(request.TeamId, cancellationToken);
        await assignmentGuard.EnsureTeamSupervisorAsync(userId, request.TeamId, cancellationToken);
        await editWindow.EnsureEditableAsync(request.TeamId, cancellationToken);

        var useCases = await db.UseCases
            .Include(u => u.Feature)
            .Include(u => u.WorkflowLinks)
            .Where(u => u.TeamId == request.TeamId)
            .ToListAsync(cancellationToken);

        var selected = SelectTargets(useCases, request.UseCaseIds);

        var now = clock.UtcNow;
        foreach (var useCase in selected) useCase.SupervisorConfirmedAt = now;

        await db.SaveChangesAsync(cancellationToken);

        return selected.Select(RegistrationProjections.ToDto).ToList();
    }

    private static List<UseCase> SelectTargets(
        List<UseCase> teamUseCases,
        IReadOnlyList<int>? requestedIds)
    {
        if (requestedIds is null || requestedIds.Count == 0)
        {
            return teamUseCases
                .Where(u => u.TeamStatus != UseCaseTeamStatuses.Dropped)
                .ToList();
        }

        var byId = teamUseCases.ToDictionary(u => u.Id);
        var selected = new List<UseCase>(requestedIds.Count);

        foreach (var id in requestedIds.Distinct())
        {
            if (!byId.TryGetValue(id, out var useCase)) throw new NotFoundException("use case", id);

            if (useCase.TeamStatus == UseCaseTeamStatuses.Dropped) continue;

            selected.Add(useCase);
        }

        return selected;
    }
}
