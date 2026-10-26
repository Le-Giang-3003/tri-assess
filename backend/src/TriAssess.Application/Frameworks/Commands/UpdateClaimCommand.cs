using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Common.Errors;
using TriAssess.Application.Frameworks.Common;

namespace TriAssess.Application.Frameworks.Commands;

/// <summary>
/// FR-FWK-01 · Thay CẢ định nghĩa của một nhận định — <c>docs/api/fwk.md</c>.
/// </summary>
/// <remarks>
/// Nguồn bằng chứng và neo tiêu chuẩn KHÔNG đổi ở đây: chúng có endpoint riêng (FR-FWK-02,
/// FR-FWK-03). Nhờ vậy sửa một ngưỡng không vô tình xoá cả tập nguồn chỉ vì người gọi quên gửi lại.
/// </remarks>
public sealed record UpdateClaimCommand(int ClaimId, ClaimInput Claim) : IRequest<ClaimDto>;

internal sealed class UpdateClaimCommandValidator : AbstractValidator<UpdateClaimCommand>
{
    public UpdateClaimCommandValidator()
    {
        RuleFor(x => x.Claim).NotNull().WithMessage("Thiếu nội dung nhận định.");

        ClaimInputRules.ApplyTo(this, x => x.Claim);
    }
}

/// <summary>
/// FR-FWK-01 · Ghi lại một nhận định: kiểm khung còn <c>Draft</c> (BR-21), mã mới chưa bị nhận
/// định KHÁC trong cùng khung dùng, mức trần chỉ khai ở khung <c>EligibilityCommittee</c>, rồi
/// kiểm lại tập nguồn ĐANG CÓ theo BR-22.
/// </summary>
/// <remarks>
/// <para>
/// Quy tắc: BR-21 · BR-22.
/// Lỗi: VALIDATION_FAILED · FRAMEWORK_NOT_EDITABLE · CLAIM_CODE_TAKEN ·
/// CLAIM_CEILING_NOT_ALLOWED · CLAIM_SOURCE_AI_NOT_ALLOWED_FOR_INDIVIDUAL · NOT_FOUND ·
/// FORBIDDEN_ROLE.
/// </para>
/// <para>
/// Vì sao kiểm lại BR-22 ở đây dù nguồn không đổi: đổi <c>scope</c> từ <c>Team</c> sang
/// <c>Individual</c> làm một nguồn Industry AI đang hợp lệ trở thành vi phạm BR-22, và request
/// này là request DUY NHẤT đi qua lúc đó. Không kiểm thì vi phạm chỉ lộ ra ở lần publish —
/// hoặc không lộ ra nếu khung đã publish trước khi ai đó đổi scope.
/// </para>
/// </remarks>
public sealed class UpdateClaimCommandHandler(IApplicationDbContext db, FrameworkEditGuard editGuard)
    : IRequestHandler<UpdateClaimCommand, ClaimDto>
{
    public async Task<ClaimDto> Handle(UpdateClaimCommand request, CancellationToken cancellationToken)
    {
        var (framework, claim) = await editGuard.LoadEditableClaimAsync(request.ClaimId, cancellationToken);

        var code = request.Claim.Code.Trim();

        if (code != claim.Code
            && await db.ClaimDefinitions.AnyAsync(
                c => c.FrameworkId == framework.Id && c.Code == code, cancellationToken))
        {
            throw FrameworkErrors.ClaimCodeTaken(code);
        }

        FrameworkEditGuard.EnsureCeilingAllowed(framework, request.Claim.HasAnyCeiling);

        ClaimSourceRules.EnsureValid(
            code,
            request.Claim.Scope,
            claim.Sources
                .Select(s => new ClaimSourceInput(
                    s.Source, s.IsRequired, s.Origin, s.CheckKey, s.PassThreshold, s.FailThreshold, s.InputHint))
                .ToList());

        ClaimWriter.Apply(claim, request.Claim, claim.SortOrder);

        await db.SaveChangesAsync(cancellationToken);

        return await db.ReadClaimAsync(claim.Id, cancellationToken);
    }
}

/// <summary>FR-FWK-01 · Xoá một nhận định khỏi khung còn <c>Draft</c> — <c>docs/api/fwk.md</c>.</summary>
public sealed record DeleteClaimCommand(int ClaimId) : IRequest;

/// <summary>
/// FR-FWK-01 · Xoá một nhận định. Nguồn và neo tiêu chuẩn của nó đi theo (cascade).
/// </summary>
/// <remarks>
/// <para>
/// Quy tắc: BR-21 — chỉ khung <c>Draft</c> xoá được nhận định.
/// Lỗi: FRAMEWORK_NOT_EDITABLE · NOT_FOUND · FORBIDDEN_ROLE.
/// </para>
/// <para>
/// Xoá CỨNG được ở đây, khác với quy ước "không xoá cứng dữ liệu đánh giá": một nhận định của
/// khung chưa publish chưa bao giờ được dùng để chấm ai, nên nó không phải dữ liệu đánh giá. Khung
/// đã publish thì BR-21 chặn trước khi tới được dòng xoá, nên không có đường nào xoá mất một nhận
/// định mà <c>ClaimResults</c> đang trỏ tới.
/// </para>
/// </remarks>
public sealed class DeleteClaimCommandHandler(IApplicationDbContext db, FrameworkEditGuard editGuard)
    : IRequestHandler<DeleteClaimCommand>
{
    public async Task Handle(DeleteClaimCommand request, CancellationToken cancellationToken)
    {
        var (_, claim) = await editGuard.LoadEditableClaimAsync(request.ClaimId, cancellationToken);

        db.ClaimDefinitions.Remove(claim);
        await db.SaveChangesAsync(cancellationToken);
    }
}
