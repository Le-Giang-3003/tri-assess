using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using TriAssess.Application.Academic.Common;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Common.Errors;
using TriAssess.Domain.Academic;

namespace TriAssess.Application.Academic.Commands;

/// <summary>
/// FR-ACD-04 · Thay CẢ thành phần hội đồng của một mốc — api doc §4.2. Đây là chỗ hiện thực
/// <i>"hội đồng động"</i> mà Review 1 yêu cầu.
/// </summary>
/// <remarks>
/// <c>PUT</c> vì thành phần hội đồng là MỘT TẬP: "2 phản biện" và "Chair + Reviewer + Secretary"
/// là hai cấu hình khác nhau của cùng một thứ, không phải ba thao tác sửa lẻ.
/// <para>
/// ⚠ Thành phần hội đồng của Council 1.2 và Council 2 chưa được văn bản nào quy định
/// (SRS §5.3 #1). Mặc định hiện tại là ĐỀ XUẤT của nhóm; chính vì nó là dữ liệu nên khi GVHD chốt
/// khác thì PM sửa qua endpoint này, không ai phải sửa code (NFR-21).
/// </para>
/// </remarks>
public sealed record ReplaceRoundCouncilRolesCommand(
    int RoundId,
    IReadOnlyList<CouncilRoleInput> Roles) : IRequest<RoundDto>;

/// <summary>Một vai hội đồng và số người của vai đó.</summary>
/// <param name="CouncilRole"><c>Chair</c> · <c>Reviewer</c> · <c>Secretary</c>.</param>
/// <param name="MemberCount">≥ 1.</param>
public sealed record CouncilRoleInput(string CouncilRole, int MemberCount);

internal sealed class ReplaceRoundCouncilRolesCommandValidator
    : AbstractValidator<ReplaceRoundCouncilRolesCommand>
{
    public ReplaceRoundCouncilRolesCommandValidator()
    {
        RuleFor(x => x.Roles)
            .NotEmpty()
            .WithMessage("Mốc phải có ít nhất một vai hội đồng — nếu không thì không xếp được hội đồng nào.");

        RuleFor(x => x.Roles)
            .Must(roles => roles.Select(r => r.CouncilRole).Distinct().Count() == roles.Count)
            .When(x => x.Roles is { Count: > 0 })
            .WithMessage("Mỗi vai hội đồng chỉ được khai một lần; số người khai ở `memberCount`.");

        RuleForEach(x => x.Roles).ChildRules(role =>
        {
            role.RuleFor(r => r.CouncilRole)
                .Must(CouncilRoles.IsValid)
                .WithMessage($"`councilRole` phải là một trong: {string.Join(", ", CouncilRoles.All)}.");

            role.RuleFor(r => r.MemberCount)
                .GreaterThanOrEqualTo(1).WithMessage("`memberCount` phải ≥ 1.");
        });
    }
}

/// <summary>
/// FR-ACD-04 · Ghi lại thành phần hội đồng của một mốc còn sửa được, gộp theo KHOÁ NGHIỆP VỤ
/// <c>(RoundId, CouncilRole)</c>: vai đã có thì sửa số người, vai mới thì thêm, vai không còn
/// trong request thì xoá.
/// </summary>
/// <remarks>
/// <para>Quy tắc: BR-09 (thành phần hội đồng khai theo mốc). Lỗi: VALIDATION_FAILED ·
/// ROUND_NOT_CONFIGURABLE · ROUND_CLOSED · NOT_FOUND · FORBIDDEN_ROLE.</para>
/// <para>
/// Gộp theo khoá nghiệp vụ chứ không xoá sạch rồi thêm lại: xoá-rồi-thêm sinh ra hai dòng
/// <c>AuditLogs</c> cho mỗi vai KHÔNG đổi, làm lịch sử cấu hình hội đồng gần như không đọc được.
/// </para>
/// </remarks>
public sealed class ReplaceRoundCouncilRolesCommandHandler(IApplicationDbContext db)
    : IRequestHandler<ReplaceRoundCouncilRolesCommand, RoundDto>
{
    public async Task<RoundDto> Handle(
        ReplaceRoundCouncilRolesCommand request,
        CancellationToken cancellationToken)
    {
        var round = await db.AssessmentRounds
            .Include(r => r.CouncilRoles)
            .FirstOrDefaultAsync(r => r.Id == request.RoundId, cancellationToken)
            ?? throw new NotFoundException("mốc đánh giá", request.RoundId);

        RoundConfigurationRules.EnsureConfigurable(round);

        foreach (var input in request.Roles)
        {
            var existing = round.CouncilRoles.FirstOrDefault(c => c.CouncilRole == input.CouncilRole);

            if (existing is null)
            {
                round.CouncilRoles.Add(new RoundCouncilRole
                {
                    RoundId = round.Id,
                    CouncilRole = input.CouncilRole,
                    MemberCount = input.MemberCount,
                });

                continue;
            }

            existing.MemberCount = input.MemberCount;
        }

        var keptRoles = request.Roles.Select(r => r.CouncilRole).ToHashSet();

        db.RoundCouncilRoles.RemoveRange(
            round.CouncilRoles.Where(c => !keptRoles.Contains(c.CouncilRole)).ToList());

        await db.SaveChangesAsync(cancellationToken);

        return await db.AssessmentRounds
            .AsNoTracking()
            .Where(r => r.Id == round.Id)
            .ProjectToDto()
            .FirstAsync(cancellationToken);
    }
}

/// <summary>
/// FR-ACD-04 [v1.1] · Thay CẢ tập tài liệu bắt buộc của một mốc — api doc §4.2.
/// </summary>
/// <remarks>
/// Phiếu v1.1: <i>"each milestone declares its type, order, required documents, council roles,
/// deadlines and one version of the assessment framework"</i>.
/// <para>
/// ⚠ Bộ tag mặc định cho từng mốc chưa chốt (SRS §5.3 #22), nên mốc mới KHÔNG tự có tag nào: ép
/// một bộ tag đoán trước lên mọi mốc sẽ làm mọi bộ minh chứng bị đánh dấu thiếu tài liệu một cách
/// sai lệch (<c>Submissions.IsIncomplete</c>).
/// </para>
/// </remarks>
public sealed record ReplaceRoundRequiredArtifactTypesCommand(
    int RoundId,
    IReadOnlyList<string> ArtifactTypeCodes) : IRequest<RoundDto>;

internal sealed class ReplaceRoundRequiredArtifactTypesCommandValidator
    : AbstractValidator<ReplaceRoundRequiredArtifactTypesCommand>
{
    public ReplaceRoundRequiredArtifactTypesCommandValidator()
    {
        // Tập RỖNG là hợp lệ: mốc không bắt buộc tài liệu nào là một cấu hình có thật (Review 1
        // có thể chỉ cần slide). Chỉ chặn phần tử rỗng và trùng lặp.
        RuleForEach(x => x.ArtifactTypeCodes)
            .NotEmpty().WithMessage("Mã tag không được rỗng.")
            .MaximumLength(20).WithMessage("Mã tag tối đa 20 ký tự.");

        RuleFor(x => x.ArtifactTypeCodes)
            .Must(codes => codes.Distinct().Count() == codes.Count)
            .When(x => x.ArtifactTypeCodes is { Count: > 0 })
            .WithMessage("Mỗi mã tag chỉ được gửi một lần.");
    }
}

/// <summary>
/// FR-ACD-04 [v1.1] · Ghi lại tập tài liệu bắt buộc của một mốc còn sửa được. Chỉ nhận tag đang
/// <c>IsActive = 1</c>.
/// </summary>
/// <remarks>
/// <para>Lỗi: VALIDATION_FAILED · ARTIFACT_TYPE_INACTIVE · ROUND_NOT_CONFIGURABLE ·
/// ROUND_CLOSED · NOT_FOUND · FORBIDDEN_ROLE.</para>
/// <para>
/// Tập này quyết định <c>Submissions.IsIncomplete</c> tại <c>LockAt</c> (FR-EVD-05), nên nó chỉ
/// sửa được khi mốc còn <c>Draft</c>/<c>SlotRegistration</c>: đổi sau khi nhóm đã nộp sẽ làm một
/// bộ minh chứng vốn đủ bỗng thành thiếu.
/// </para>
/// </remarks>
public sealed class ReplaceRoundRequiredArtifactTypesCommandHandler(IApplicationDbContext db)
    : IRequestHandler<ReplaceRoundRequiredArtifactTypesCommand, RoundDto>
{
    public async Task<RoundDto> Handle(
        ReplaceRoundRequiredArtifactTypesCommand request,
        CancellationToken cancellationToken)
    {
        var round = await db.AssessmentRounds
            .Include(r => r.RequiredArtifactTypes)
            .FirstOrDefaultAsync(r => r.Id == request.RoundId, cancellationToken)
            ?? throw new NotFoundException("mốc đánh giá", request.RoundId);

        RoundConfigurationRules.EnsureConfigurable(round);

        var codes = request.ArtifactTypeCodes.Distinct().ToList();
        await RoundConfigurationRules.EnsureArtifactTypesSelectableAsync(db, codes, cancellationToken);

        var existing = round.RequiredArtifactTypes.Select(a => a.ArtifactTypeCode).ToHashSet();

        foreach (var code in codes.Where(code => !existing.Contains(code)))
        {
            round.RequiredArtifactTypes.Add(new RoundRequiredArtifactType
            {
                RoundId = round.Id,
                ArtifactTypeCode = code,
            });
        }

        db.RoundRequiredArtifactTypes.RemoveRange(
            round.RequiredArtifactTypes.Where(a => !codes.Contains(a.ArtifactTypeCode)).ToList());

        await db.SaveChangesAsync(cancellationToken);

        return await db.AssessmentRounds
            .AsNoTracking()
            .Where(r => r.Id == round.Id)
            .ProjectToDto()
            .FirstAsync(cancellationToken);
    }
}
