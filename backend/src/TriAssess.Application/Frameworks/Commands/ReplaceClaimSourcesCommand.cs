using FluentValidation;
using MediatR;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Frameworks.Common;

namespace TriAssess.Application.Frameworks.Commands;

/// <summary>
/// FR-FWK-02 · Thay CẢ tập nguồn bằng chứng của một nhận định — <c>docs/api/fwk.md</c>.
/// </summary>
/// <remarks>
/// <c>PUT</c> chứ không <c>POST</c>/<c>DELETE</c> từng nguồn là có chủ ý: ba trụ của một nhận định
/// là MỘT quyết định thiết kế — <i>"nhận định này được xác minh bởi những ai"</i>. Thêm lẻ một trụ
/// rồi mới gỡ trụ khác sẽ để nhận định ở trạng thái giữa đường mà BR-07 không mô tả, và mỗi bước
/// lại sinh một dòng audit như thể PM đã đổi ý hai lần.
/// </remarks>
public sealed record ReplaceClaimSourcesCommand(
    int ClaimId,
    IReadOnlyList<ClaimSourceInput> Sources) : IRequest<ClaimDto>;

internal sealed class ReplaceClaimSourcesCommandValidator : AbstractValidator<ReplaceClaimSourcesCommand>
{
    public ReplaceClaimSourcesCommandValidator()
    {
        ClaimInputRules.ApplySourceRulesTo(this, x => x.Sources);
    }
}

/// <summary>
/// FR-FWK-02 · Ghi lại tập nguồn: kiểm khung còn <c>Draft</c> (BR-21), kiểm <c>CheckKey</c> tồn
/// tại trong danh mục và BR-22, rồi gộp theo TRỤ — trụ đã có thì sửa, trụ mới thì thêm, trụ không
/// còn trong request thì xoá.
/// </summary>
/// <remarks>
/// <para>
/// Quy tắc: BR-07 (ba trụ trên cùng một nhận định) · BR-21 · BR-22.
/// Lỗi: VALIDATION_FAILED · FRAMEWORK_NOT_EDITABLE · CLAIM_SOURCE_CHECK_KEY_REQUIRED ·
/// CLAIM_SOURCE_CHECK_KEY_UNKNOWN · CLAIM_SOURCE_AI_NOT_ALLOWED_FOR_INDIVIDUAL · NOT_FOUND ·
/// FORBIDDEN_ROLE.
/// </para>
/// <para>
/// Tập RỖNG được phép: một nhận định đang soạn có thể chưa biết ai xác minh nó. Nó chỉ không
/// publish được — và preflight của FR-FWK-04 sẽ nói đúng nhận định nào thiếu nguồn.
/// </para>
/// </remarks>
public sealed class ReplaceClaimSourcesCommandHandler(IApplicationDbContext db, FrameworkEditGuard editGuard)
    : IRequestHandler<ReplaceClaimSourcesCommand, ClaimDto>
{
    public async Task<ClaimDto> Handle(
        ReplaceClaimSourcesCommand request,
        CancellationToken cancellationToken)
    {
        var (_, claim) = await editGuard.LoadEditableClaimAsync(request.ClaimId, cancellationToken);

        ClaimSourceRules.EnsureValid(claim.Code, claim.Scope, request.Sources);

        ClaimWriter.ApplySources(claim, request.Sources);

        await db.SaveChangesAsync(cancellationToken);

        return await db.ReadClaimAsync(claim.Id, cancellationToken);
    }
}
