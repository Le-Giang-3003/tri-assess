using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Common.Errors;
using TriAssess.Application.Registration.Common;
using TriAssess.Domain.Registration;

namespace TriAssess.Application.Registration.Commands;

/// <summary>
/// FR-REG-06 · Leader thêm một use case vào sổ use case của nhóm — api doc §4.3.
/// </summary>
/// <param name="TeamId">Nhóm sở hữu sổ use case.</param>
/// <param name="Code">Ví dụ <c>UC-12</c>. Duy nhất trong nhóm; server lưu chữ hoa.</param>
/// <param name="Name">Động từ + tân ngữ.</param>
/// <param name="FeatureId">Tính năng của bản baseline mà use case này hiện thực.</param>
/// <param name="RegisteredInReport3">Có đăng ký ở Report 3 — tính vào mẫu số của <c>B1</c>.</param>
/// <param name="TransactionCount">Số transaction nhóm khai; ≥ 1.</param>
/// <param name="TeamStatus">Để trống thì là <c>NotStarted</c>.</param>
/// <param name="ChangeNote">Bắt buộc khi <paramref name="TeamStatus"/> là <c>Dropped</c>.</param>
public sealed record CreateUseCaseCommand(
    int TeamId,
    string Code,
    string Name,
    int? FeatureId,
    bool RegisteredInReport3,
    int TransactionCount,
    string? TeamStatus,
    string? ChangeNote) : IRequest<UseCaseDto>;

internal sealed class CreateUseCaseCommandValidator : AbstractValidator<CreateUseCaseCommand>
{
    public CreateUseCaseCommandValidator()
    {
        RuleFor(x => x.Code)
            .NotEmpty().WithMessage("Mã use case là bắt buộc.")
            .MaximumLength(20).WithMessage("Mã use case tối đa 20 ký tự.");

        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Tên use case là bắt buộc.")
            .MaximumLength(300).WithMessage("Tên use case tối đa 300 ký tự.");

        RuleFor(x => x.TransactionCount)
            .GreaterThanOrEqualTo(1).WithMessage("`transactionCount` phải ≥ 1.");

        RuleFor(x => x.TeamStatus)
            .Must(UseCaseTeamStatuses.IsValid)
            .When(x => x.TeamStatus is not null)
            .WithMessage($"`teamStatus` phải là một trong: {string.Join(", ", UseCaseTeamStatuses.All)}.");

        RuleFor(x => x.ChangeNote)
            .MaximumLength(1000).WithMessage("Ghi chú thay đổi tối đa 1000 ký tự.");
    }
}

/// <summary>
/// FR-REG-06 · Thêm một use case sau khi kiểm cửa sổ sửa, mã chưa trùng, tính năng thuộc
/// baseline, và ghi chú có mặt khi cần.
/// </summary>
/// <remarks>
/// <para>Quy tắc: BR-05 (chỉ leader) · BR-33 (hoàn thành theo demo, không theo lời khai).
/// Lỗi: VALIDATION_FAILED · USE_CASE_CODE_TAKEN · USE_CASE_FEATURE_NOT_IN_BASELINE ·
/// USE_CASE_CHANGE_NOTE_REQUIRED · USE_CASES_LOCKED · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT ·
/// NOT_FOUND.</para>
/// <para>
/// <c>DemoResult</c> và <c>AiCodeEvidence</c> KHÔNG nhận được từ đây: chúng là trụ External và
/// Industry, do hội đồng và công cụ AI ghi (FR-OBS-05, FR-AI-02). Cho nhóm tự đặt chúng là phá
/// chính mô hình ba trụ.
/// </para>
/// </remarks>
public sealed class CreateUseCaseCommandHandler(
    IApplicationDbContext db,
    RegistrationAccess access,
    ICurrentUser currentUser,
    IAssignmentGuard assignmentGuard,
    UseCaseEditWindow editWindow)
    : IRequestHandler<CreateUseCaseCommand, UseCaseDto>
{
    public async Task<UseCaseDto> Handle(
        CreateUseCaseCommand request,
        CancellationToken cancellationToken)
    {
        var userId = currentUser.RequireUserId();

        await access.RequireTeamAsync(request.TeamId, cancellationToken);
        await assignmentGuard.EnsureTeamLeaderAsync(userId, request.TeamId, cancellationToken);
        await editWindow.EnsureEditableAsync(request.TeamId, cancellationToken);

        var code = request.Code.Trim().ToUpperInvariant();
        var teamStatus = request.TeamStatus ?? UseCaseTeamStatuses.NotStarted;

        UseCaseRules.EnsureChangeNotePresent(teamStatus, request.ChangeNote);

        if (await db.UseCases.AnyAsync(
                u => u.TeamId == request.TeamId && u.Code == code, cancellationToken))
        {
            throw RegistrationErrors.UseCaseCodeTaken(code);
        }

        await db.EnsureFeatureInBaselineAsync(request.TeamId, request.FeatureId, cancellationToken);

        var useCase = new UseCase
        {
            TeamId = request.TeamId,
            Code = code,
            Name = request.Name.Trim(),
            FeatureId = request.FeatureId,
            RegisteredInReport3 = request.RegisteredInReport3,
            TransactionCount = request.TransactionCount,
            TeamStatus = teamStatus,
            ChangeNote = UseCaseRules.NormalizeNote(request.ChangeNote),
        };

        db.UseCases.Add(useCase);
        await db.SaveChangesAsync(cancellationToken);

        return (await db.RequireUseCaseAsync(useCase.Id, cancellationToken)).ToDto();
    }
}

/// <summary>Luật dùng chung bởi ba command của FR-REG-06 và FR-REG-07.</summary>
public static class UseCaseRules
{
    /// <summary>FR-REG-06 · Use case bị <c>Dropped</c> phải có ghi chú.</summary>
    public static void EnsureChangeNotePresent(string teamStatus, string? changeNote)
    {
        if (UseCaseTeamStatuses.RequiresChangeNote(teamStatus) && string.IsNullOrWhiteSpace(changeNote))
        {
            throw RegistrationErrors.UseCaseChangeNoteRequired();
        }
    }

    public static string? NormalizeNote(string? changeNote) =>
        string.IsNullOrWhiteSpace(changeNote) ? null : changeNote.Trim();

    /// <summary>
    /// FR-REG-06 · Khi nhóm ĐÃ có baseline, tính năng của use case phải thuộc chính bản baseline.
    /// </summary>
    /// <remarks>
    /// Chưa có baseline thì không kiểm: trong lúc nhóm còn soạn phiên bản, tính năng hợp lệ là
    /// tính năng của bản mới nhất, và bản đó còn đổi — chặn ở đây sẽ làm nhóm không khai được use
    /// case nào trước khi GVHD chốt baseline, trong khi Report 3 phải xong trước mốc đó.
    /// </remarks>
    public static async Task EnsureFeatureInBaselineAsync(
        this IApplicationDbContext db,
        int teamId,
        int? featureId,
        CancellationToken cancellationToken)
    {
        if (featureId is null) return;

        var baselineVersionId = await db.RegistrationFormVersions
            .Where(v => v.TeamId == teamId && v.Status == RegistrationVersionStatuses.Baseline)
            .Select(v => (int?)v.Id)
            .FirstOrDefaultAsync(cancellationToken);

        var belongsTo = await db.RegisteredFeatures
            .Where(f => f.Id == featureId.Value)
            .Select(f => new { f.FormVersionId, f.FormVersion.TeamId })
            .FirstOrDefaultAsync(cancellationToken);

        // Tính năng không tồn tại, hoặc thuộc nhóm khác: cả hai đều là "không tìm thấy tính năng
        // đó trong phạm vi nhóm này", nên cùng một mã lỗi — và nó KHÔNG rò rỉ việc id đó có tồn
        // tại ở nhóm khác hay không.
        if (belongsTo is null || belongsTo.TeamId != teamId)
        {
            throw RegistrationErrors.UseCaseFeatureNotInBaseline(featureId.Value);
        }

        if (baselineVersionId is not null && belongsTo.FormVersionId != baselineVersionId)
        {
            throw RegistrationErrors.UseCaseFeatureNotInBaseline(featureId.Value);
        }
    }

    /// <summary>Use case theo id kèm tính năng và liên kết workflow, hoặc <c>404</c>.</summary>
    public static async Task<UseCase> RequireUseCaseAsync(
        this IApplicationDbContext db,
        int useCaseId,
        CancellationToken cancellationToken) =>
        await db.UseCases
            .Include(u => u.Feature)
            .Include(u => u.WorkflowLinks)
            .FirstOrDefaultAsync(u => u.Id == useCaseId, cancellationToken)
        ?? throw new NotFoundException("use case", useCaseId);
}
