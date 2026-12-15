using TriAssess.Application.Common.Options;
using Microsoft.Extensions.Options;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using TriAssess.Application.Academic.Common;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Common.Errors;
using TriAssess.Domain.Academic;

namespace TriAssess.Application.Academic.Commands;

/// <summary>
/// FR-ACD-04 · Tạo một mốc trong chuỗi mốc của kỳ — api doc §4.2.
/// </summary>
/// <remarks>
/// Field nào để <c>null</c> thì nhận MẶC ĐỊNH theo loại mốc (<c>AcademicDefaults.ByMilestoneType</c>,
/// SRS §5.5.3) — PM không phải điền lại bảy con số cho mỗi mốc, nhưng vẫn ghi đè được từng con.
/// </remarks>
public sealed record CreateRoundCommand(
    int TermId,
    string MilestoneType,
    string Name,
    int Sequence,
    string? OutcomeMode,
    int? FrameworkId,
    int? SourceRoundId,
    DateTime? SlotRegistrationDeadline,
    int? FinalizeCutoffHours,
    int? RequiredTeamSlots,
    int? TeamsPerCouncilSlot,
    int? MaxSessionsPerLecturer,
    string? ReviewerPolicy,
    int? DecisionPublishHours,
    IReadOnlyList<string>? RequiredArtifactTypes) : IRequest<RoundDto>;

internal sealed class CreateRoundCommandValidator : AbstractValidator<CreateRoundCommand>
{
    public CreateRoundCommandValidator()
    {
        RuleFor(x => x.MilestoneType)
            .Must(MilestoneTypes.IsValid)
            .WithMessage($"`milestoneType` phải là một trong: {string.Join(", ", MilestoneTypes.All)}.");

        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Tên mốc là bắt buộc.")
            .MaximumLength(100).WithMessage("Tên mốc tối đa 100 ký tự.");

        RuleFor(x => x.Sequence)
            .GreaterThanOrEqualTo(1).WithMessage("`sequence` phải ≥ 1.");

        RuleFor(x => x.OutcomeMode)
            .Must(OutcomeModes.IsValid)
            .When(x => x.OutcomeMode is not null)
            .WithMessage($"`outcomeMode` phải là một trong: {string.Join(", ", OutcomeModes.All)}.");

        RuleFor(x => x.ReviewerPolicy)
            .Must(ReviewerPolicies.IsValid)
            .When(x => x.ReviewerPolicy is not null)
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

        RuleFor(x => x.MaxSessionsPerLecturer)
            .GreaterThanOrEqualTo(1).When(x => x.MaxSessionsPerLecturer is not null)
            .WithMessage("`maxSessionsPerLecturer` phải ≥ 1, hoặc để trống nếu không giới hạn.");

        RuleFor(x => x.DecisionPublishHours)
            .GreaterThanOrEqualTo(1).When(x => x.DecisionPublishHours is not null)
            .WithMessage("`decisionPublishHours` phải ≥ 1.");
    }
}

/// <summary>
/// FR-ACD-04 · Tạo một mốc: điền mặc định theo loại mốc, kiểm cặp khung / mốc nguồn, kiểm thứ tự
/// chưa ai dùng, rồi tạo luôn vai hội đồng mặc định và tập tài liệu bắt buộc.
/// </summary>
/// <remarks>
/// <para>
/// Quy tắc: BR-09 (thành phần hội đồng theo mốc) · BR-21 (chỉ gán khung đã Published) ·
/// NFR-21 (mọi con số là dữ liệu của mốc, không phải hằng số trong code).
/// </para>
/// <para>
/// Vì sao tạo luôn vai hội đồng mặc định: <c>Draft → SlotRegistration</c> đòi mốc đã cấu hình
/// <c>RoundCouncilRoles</c> (FR-ACD-08). Mốc mới không có vai nào là mốc chắc chắn bị chặn ở bước
/// đầu tiên, nên mặc định của SRS §5.5.3 được áp ngay; PM thay bằng <c>PUT council-roles</c>.
/// </para>
/// <para>
/// Mốc, vai hội đồng và tài liệu bắt buộc vào database trong MỘT <c>SaveChangesAsync</c>: EF bọc
/// nó trong một transaction nên không có lúc nào tồn tại mốc chưa có vai hội đồng (CLAUDE.md §2.5).
/// </para>
/// <para>
/// Lỗi: VALIDATION_FAILED · ROUND_SEQUENCE_TAKEN · FRAMEWORK_NOT_PUBLISHED ·
/// FRAMEWORK_MILESTONE_TYPE_MISMATCH · FRAMEWORK_NOT_ALLOWED_FOR_SECOND_DEFENSE ·
/// SOURCE_ROUND_REQUIRED · SOURCE_ROUND_NOT_ALLOWED · SOURCE_ROUND_NOT_IN_SAME_TERM ·
/// SOURCE_ROUND_NOT_BINDING · ARTIFACT_TYPE_INACTIVE · NOT_FOUND · FORBIDDEN_ROLE.
/// </para>
/// </remarks>
public sealed class CreateRoundCommandHandler(IApplicationDbContext db, IOptions<AcademicOptions> academic)
    : IRequestHandler<CreateRoundCommand, RoundDto>
{
    public async Task<RoundDto> Handle(CreateRoundCommand request, CancellationToken cancellationToken)
    {
        if (!await db.Terms.AnyAsync(t => t.Id == request.TermId, cancellationToken))
        {
            throw new NotFoundException("kỳ học", request.TermId);
        }

        // Thứ tự trùng được chặn bằng unique index (TermId, Sequence); lần kiểm này chỉ để có
        // thông điệp tử tế thay vì 409 CONFLICT chung chung.
        var sequenceTaken = await db.AssessmentRounds
            .AnyAsync(r => r.TermId == request.TermId && r.Sequence == request.Sequence, cancellationToken);

        if (sequenceTaken) throw AcademicErrors.RoundSequenceTaken(request.Sequence);

        await RoundConfigurationRules.EnsureFrameworkPairingAsync(
            db,
            request.TermId,
            request.MilestoneType,
            request.FrameworkId,
            request.SourceRoundId,
            excludeRoundId: null,
            cancellationToken);

        var artifactTypes = request.RequiredArtifactTypes?.Distinct().ToList() ?? [];
        await RoundConfigurationRules.EnsureArtifactTypesSelectableAsync(db, artifactTypes, cancellationToken);

        var defaults = AcademicDefaults.ByMilestoneType[request.MilestoneType];

        var round = new AssessmentRound
        {
            TermId = request.TermId,
            MilestoneType = request.MilestoneType,
            OutcomeMode = request.OutcomeMode ?? defaults.OutcomeMode,
            Name = request.Name.Trim(),
            Sequence = request.Sequence,
            FrameworkId = request.FrameworkId,
            SourceRoundId = request.SourceRoundId,
            SlotRegistrationDeadline = request.SlotRegistrationDeadline,
            FinalizeCutoffHours = request.FinalizeCutoffHours ?? 0,
            RequiredTeamSlots = request.RequiredTeamSlots ?? academic.Value.RequiredTeamSlots,
            TeamsPerCouncilSlot = request.TeamsPerCouncilSlot ?? academic.Value.TeamsPerCouncilSlot,
            MaxSessionsPerLecturer = request.MaxSessionsPerLecturer,
            ReviewerPolicy = request.ReviewerPolicy ?? defaults.ReviewerPolicy,
            DecisionPublishHours = request.DecisionPublishHours ?? academic.Value.DecisionPublishHours,
            Status = RoundStatuses.Draft,
        };

        foreach (var (councilRole, memberCount) in defaults.CouncilRoleCounts)
        {
            round.CouncilRoles.Add(new RoundCouncilRole
            {
                CouncilRole = councilRole,
                MemberCount = memberCount,
            });
        }

        foreach (var code in artifactTypes)
        {
            round.RequiredArtifactTypes.Add(new RoundRequiredArtifactType { ArtifactTypeCode = code });
        }

        db.AssessmentRounds.Add(round);
        await db.SaveChangesAsync(cancellationToken);

        return await db.AssessmentRounds
            .AsNoTracking()
            .Where(r => r.Id == round.Id)
            .ProjectToDto()
            .FirstAsync(cancellationToken);
    }
}
