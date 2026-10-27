using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Common.Errors;
using TriAssess.Application.Frameworks.Common;
using TriAssess.Domain.Framework;

namespace TriAssess.Application.Frameworks.Commands;

/// <summary>
/// FR-FWK-01 · Thêm một nhận định vào khung — <c>docs/api/fwk.md</c>. Nhận kèm cả tập nguồn
/// (FR-FWK-02) để một nhận định dựng xong trong MỘT request.
/// </summary>
public sealed record CreateClaimCommand(
    int FrameworkId,
    ClaimInput Claim,
    IReadOnlyList<ClaimSourceInput> Sources) : IRequest<ClaimDto>;

internal sealed class CreateClaimCommandValidator : AbstractValidator<CreateClaimCommand>
{
    public CreateClaimCommandValidator()
    {
        RuleFor(x => x.Claim).NotNull().WithMessage("Thiếu nội dung nhận định.");

        ClaimInputRules.ApplyTo(this, x => x.Claim);
        ClaimInputRules.ApplySourceRulesTo(this, x => x.Sources);
    }
}

/// <summary>
/// FR-FWK-01 · Ghi một nhận định mới: kiểm khung còn <c>Draft</c> (BR-21), mã chưa dùng trong
/// khung, mức trần chỉ khai ở khung <c>EligibilityCommittee</c> (FR-FWK-04), rồi kiểm tập nguồn
/// theo FR-FWK-02 và BR-22.
/// </summary>
/// <remarks>
/// <para>
/// Quy tắc: BR-21 · BR-22 (không nguồn Industry AI cho nhận định <c>Individual</c>).
/// Lỗi: VALIDATION_FAILED · FRAMEWORK_NOT_EDITABLE · CLAIM_CODE_TAKEN ·
/// CLAIM_CEILING_NOT_ALLOWED · CLAIM_SOURCE_CHECK_KEY_REQUIRED ·
/// CLAIM_SOURCE_CHECK_KEY_UNKNOWN · CLAIM_SOURCE_AI_NOT_ALLOWED_FOR_INDIVIDUAL · NOT_FOUND ·
/// FORBIDDEN_ROLE.
/// </para>
/// <para>
/// Nhận định và các nguồn của nó vào trong MỘT <c>SaveChangesAsync</c> — EF đã bọc nó trong một
/// transaction, nên không có lúc nào tồn tại một nhận định chưa có nguồn mà người gọi tưởng là
/// đã có (CLAUDE.md §2.5).
/// </para>
/// <para>
/// Mã trùng được chặn bằng UNIQUE INDEX <c>UX_ClaimDefinitions_FrameworkId_Code</c>; lần kiểm
/// dưới đây chỉ để có thông điệp tử tế.
/// </para>
/// </remarks>
public sealed class CreateClaimCommandHandler(IApplicationDbContext db, FrameworkEditGuard editGuard)
    : IRequestHandler<CreateClaimCommand, ClaimDto>
{
    public async Task<ClaimDto> Handle(CreateClaimCommand request, CancellationToken cancellationToken)
    {
        var framework = await editGuard.LoadEditableAsync(request.FrameworkId, cancellationToken);

        var code = request.Claim.Code.Trim();

        if (await db.ClaimDefinitions.AnyAsync(
                c => c.FrameworkId == framework.Id && c.Code == code, cancellationToken))
        {
            throw FrameworkErrors.ClaimCodeTaken(code);
        }

        FrameworkEditGuard.EnsureCeilingAllowed(framework, request.Claim.HasAnyCeiling);
        ClaimSourceRules.EnsureValid(code, request.Claim.Scope, request.Sources);

        var sortOrderFallback = await NextSortOrderAsync(framework.Id, cancellationToken);

        var claim = new ClaimDefinition { FrameworkId = framework.Id };
        ClaimWriter.Apply(claim, request.Claim, sortOrderFallback);
        ClaimWriter.ApplySources(claim, request.Sources);

        db.ClaimDefinitions.Add(claim);
        await db.SaveChangesAsync(cancellationToken);

        return await db.ReadClaimAsync(claim.Id, cancellationToken);
    }

    /// <summary>
    /// Không gửi <c>sortOrder</c> thì nhận định xếp xuống CUỐI khung. Đó là thứ người soạn mong
    /// đợi khi họ thêm nhận định lần lượt, và nó không bao giờ chen vào giữa bộ đang có.
    /// </summary>
    private async Task<int> NextSortOrderAsync(int frameworkId, CancellationToken cancellationToken)
    {
        var maxSortOrder = await db.ClaimDefinitions
            .Where(c => c.FrameworkId == frameworkId)
            .Select(c => (int?)c.SortOrder)
            .MaxAsync(cancellationToken);

        return (maxSortOrder ?? 0) + 1;
    }
}
