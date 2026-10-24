using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using TriAssess.Application.Academic.Common;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Common.Errors;
using TriAssess.Domain.Academic;

namespace TriAssess.Application.Academic.Commands;

/// <summary>
/// FR-ACD-04 · Sửa cấu hình một mốc — api doc §4.2. Chỉ khi mốc còn <c>Draft</c> hoặc
/// <c>SlotRegistration</c>.
/// </summary>
/// <remarks>
/// <para>
/// PATCH: <c>null</c> = không đổi. Ba cờ <c>Clear*</c> là cách tường minh để GỠ một giá trị
/// nullable — không có chúng thì "đừng đổi hạn" và "bỏ hạn đi" gửi lên giống nhau.
/// </para>
/// <para>
/// <c>MilestoneType</c> KHÔNG sửa được: nó quyết định mốc ghép với khung nào và mốc có khung
/// riêng hay không, nên đổi nó là tạo một mốc khác. PM xoá mốc rồi tạo lại.
/// </para>
/// </remarks>
public sealed record UpdateRoundCommand(
    int RoundId,
    string? Name,
    int? Sequence,
    string? OutcomeMode,
    int? FrameworkId,
    int? SourceRoundId,
    DateTime? SlotRegistrationDeadline,
    bool ClearSlotRegistrationDeadline,
    int? FinalizeCutoffHours,
    int? RequiredTeamSlots,
    int? TeamsPerCouncilSlot,
    int? MaxSessionsPerLecturer,
    bool ClearMaxSessionsPerLecturer,
    string? ReviewerPolicy,
    int? DecisionPublishHours) : IRequest<RoundDto>;

internal sealed class UpdateRoundCommandValidator : AbstractValidator<UpdateRoundCommand>
{
    public UpdateRoundCommandValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty().MaximumLength(100)
            .When(x => x.Name is not null)
            .WithMessage("Tên mốc không được rỗng và tối đa 100 ký tự.");

        RuleFor(x => x.Sequence)
            .GreaterThanOrEqualTo(1).When(x => x.Sequence is not null)
            .WithMessage("`sequence` phải ≥ 1.");

        RuleFor(x => x.OutcomeMode)
            .Must(OutcomeModes.IsValid).When(x => x.OutcomeMode is not null)
            .WithMessage($"`outcomeMode` phải là một trong: {string.Join(", ", OutcomeModes.All)}.");

        RuleFor(x => x.ReviewerPolicy)
            .Must(ReviewerPolicies.IsValid).When(x => x.ReviewerPolicy is not null)
            .WithMessage($"`reviewerPolicy` phải là một trong: {string.Join(", ", ReviewerPolicies.All)}.");

        RuleFor(x => x.FinalizeCutoffHours)
            .GreaterThanOrEqualTo(0).When(x => x.FinalizeCutoffHours is not null)
            .WithMessage("`finalizeCutoffHours` phải ≥ 0.");

        RuleFor(x => x.RequiredTeamSlots)
            .GreaterThanOrEqualTo(1).When(x => x.RequiredTeamSlots is not null)
            .WithMessage("`requiredTeamSlots` phải ≥ 1.");

        RuleFor(x => x.TeamsPerCouncilSlot)
            .GreaterThanOrEqualTo(1).When(x => x.TeamsPerCouncilSlot is not null)
            .WithMessage("`teamsPerCouncilSlot` phải ≥ 1.");

        RuleFor(x => x.DecisionPublishHours)
            .GreaterThanOrEqualTo(1).When(x => x.DecisionPublishHours is not null)
            .WithMessage("`decisionPublishHours` phải ≥ 1.");

        RuleFor(x => x.SlotRegistrationDeadline)
            .Null().When(x => x.ClearSlotRegistrationDeadline)
            .WithMessage("Không gửi đồng thời `slotRegistrationDeadline` và `clearSlotRegistrationDeadline`.");

        RuleFor(x => x.MaxSessionsPerLecturer)
            .Null().When(x => x.ClearMaxSessionsPerLecturer)
            .WithMessage("Không gửi đồng thời `maxSessionsPerLecturer` và `clearMaxSessionsPerLecturer`.");
    }
}

/// <summary>
/// FR-ACD-04 · Áp thay đổi cấu hình lên một mốc còn sửa được, rồi kiểm lại cặp khung / mốc nguồn
/// trên GIÁ TRỊ SAU KHI SỬA.
/// </summary>
/// <remarks>
/// <para>
/// Quy tắc: BR-21 (khung đã Published là bất biến; mốc giữ nguyên phiên bản đã cấu hình).
/// </para>
/// <para>
/// Vì sao kiểm sau khi gộp: PM có thể chỉ gửi <c>frameworkId</c> mới, và nó hợp lệ hay không phụ
/// thuộc <c>MilestoneType</c> đang lưu. Kiểm trên request sẽ bỏ sót (SRS §2.3 cột Tầng).
/// </para>
/// <para>
/// Lỗi: VALIDATION_FAILED · ROUND_NOT_CONFIGURABLE · ROUND_CLOSED · ROUND_SEQUENCE_TAKEN ·
/// FRAMEWORK_NOT_PUBLISHED · FRAMEWORK_MILESTONE_TYPE_MISMATCH ·
/// FRAMEWORK_NOT_ALLOWED_FOR_SECOND_DEFENSE · SOURCE_ROUND_REQUIRED · SOURCE_ROUND_NOT_ALLOWED ·
/// SOURCE_ROUND_NOT_IN_SAME_TERM · SOURCE_ROUND_NOT_BINDING · NOT_FOUND · FORBIDDEN_ROLE.
/// </para>
/// </remarks>
public sealed class UpdateRoundCommandHandler(IApplicationDbContext db)
    : IRequestHandler<UpdateRoundCommand, RoundDto>
{
    public async Task<RoundDto> Handle(UpdateRoundCommand request, CancellationToken cancellationToken)
    {
        var round = await db.AssessmentRounds
            .FirstOrDefaultAsync(r => r.Id == request.RoundId, cancellationToken)
            ?? throw new NotFoundException("mốc đánh giá", request.RoundId);

        RoundConfigurationRules.EnsureConfigurable(round);

        if (request.Sequence is not null && request.Sequence != round.Sequence)
        {
            var taken = await db.AssessmentRounds.AnyAsync(
                r => r.TermId == round.TermId && r.Sequence == request.Sequence && r.Id != round.Id,
                cancellationToken);

            if (taken) throw AcademicErrors.RoundSequenceTaken(request.Sequence.Value);
            round.Sequence = request.Sequence.Value;
        }

        if (request.Name is not null) round.Name = request.Name.Trim();
        if (request.OutcomeMode is not null) round.OutcomeMode = request.OutcomeMode;
        if (request.ReviewerPolicy is not null) round.ReviewerPolicy = request.ReviewerPolicy;
        if (request.FinalizeCutoffHours is not null) round.FinalizeCutoffHours = request.FinalizeCutoffHours.Value;
        if (request.RequiredTeamSlots is not null) round.RequiredTeamSlots = request.RequiredTeamSlots.Value;
        if (request.TeamsPerCouncilSlot is not null) round.TeamsPerCouncilSlot = request.TeamsPerCouncilSlot.Value;
        if (request.DecisionPublishHours is not null) round.DecisionPublishHours = request.DecisionPublishHours.Value;
        if (request.FrameworkId is not null) round.FrameworkId = request.FrameworkId;
        if (request.SourceRoundId is not null) round.SourceRoundId = request.SourceRoundId;

        if (request.ClearSlotRegistrationDeadline) round.SlotRegistrationDeadline = null;
        else if (request.SlotRegistrationDeadline is not null)
        {
            round.SlotRegistrationDeadline = request.SlotRegistrationDeadline;
        }

        if (request.ClearMaxSessionsPerLecturer) round.MaxSessionsPerLecturer = null;
        else if (request.MaxSessionsPerLecturer is not null)
        {
            round.MaxSessionsPerLecturer = request.MaxSessionsPerLecturer;
        }

        await RoundConfigurationRules.EnsureFrameworkPairingAsync(
            db,
            round.TermId,
            round.MilestoneType,
            round.FrameworkId,
            round.SourceRoundId,
            excludeRoundId: round.Id,
            cancellationToken);

        await db.SaveChangesAsync(cancellationToken);

        return await db.AssessmentRounds
            .AsNoTracking()
            .Where(r => r.Id == round.Id)
            .ProjectToDto()
            .FirstAsync(cancellationToken);
    }
}
