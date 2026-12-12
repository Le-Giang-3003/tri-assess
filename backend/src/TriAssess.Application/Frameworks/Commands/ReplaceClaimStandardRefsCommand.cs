using FluentValidation;
using MediatR;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Frameworks.Common;
using TriAssess.Domain.Framework;

namespace TriAssess.Application.Frameworks.Commands;

/// <summary>
/// FR-FWK-03 · Thay CẢ tập neo tiêu chuẩn của một nhận định — <c>docs/api/fwk.md</c>.
/// </summary>
/// <remarks>
/// Tập dòng của <c>ClaimStandardRefs</c> trên toàn hệ thống CHÍNH LÀ "standards reference
/// register" mà phiếu v1.1 §3.2f bàn giao, và nó cũng là thứ trả lời RQ1 — <i>trụ "industry
/// standard" dựa trên chuẩn nào</i>. Vì vậy endpoint này không phải tiện ích phụ: không có nó thì
/// một sản phẩm bàn giao của đề tài không tồn tại ⚠ SRS v1.0 §5.3 #25 (Report 3 bỏ) ghi nhận FR-FWK-03 chỉ là
/// <c>Should</c> trong khi register là cam kết.
/// </remarks>
public sealed record ReplaceClaimStandardRefsCommand(
    int ClaimId,
    IReadOnlyList<ClaimStandardRefInput> StandardRefs) : IRequest<ClaimDto>;

/// <summary>Một dòng neo tiêu chuẩn mà người gọi gửi lên.</summary>
/// <param name="Standard">Ví dụ <c>ISO/IEC 25010:2023</c>, <c>Syllabus SEP490 ID 14085</c>.</param>
/// <param name="Reference">Điều khoản hoặc mục trong tiêu chuẩn đó.</param>
/// <param name="Note">Ghi chú tuỳ chọn.</param>
public sealed record ClaimStandardRefInput(string Standard, string Reference, string? Note);

internal sealed class ReplaceClaimStandardRefsCommandValidator
    : AbstractValidator<ReplaceClaimStandardRefsCommand>
{
    public ReplaceClaimStandardRefsCommandValidator()
    {
        RuleFor(x => x.StandardRefs)
            .Must(refs => refs is null
                || refs.Select(r => (r.Standard, r.Reference)).Distinct().Count() == refs.Count)
            .WithMessage("Mỗi cặp (`standard`, `reference`) chỉ được xuất hiện một lần.");

        RuleForEach(x => x.StandardRefs).ChildRules(standardRef =>
        {
            standardRef.RuleFor(r => r.Standard)
                .NotEmpty().WithMessage("`standard` là bắt buộc.")
                .MaximumLength(50).WithMessage("`standard` tối đa 50 ký tự.");

            standardRef.RuleFor(r => r.Reference)
                .NotEmpty().WithMessage("`reference` là bắt buộc.")
                .MaximumLength(100).WithMessage("`reference` tối đa 100 ký tự.");

            standardRef.RuleFor(r => r.Note)
                .MaximumLength(500).WithMessage("`note` tối đa 500 ký tự.");
        });
    }
}

/// <summary>
/// FR-FWK-03 · Ghi lại tập neo tiêu chuẩn: kiểm khung còn <c>Draft</c> (BR-21), rồi gộp theo KHOÁ
/// NGHIỆP VỤ <c>(standard, reference)</c> — dòng đã có thì sửa ghi chú, dòng mới thì thêm, dòng
/// không còn trong request thì xoá.
/// </summary>
/// <remarks>
/// <para>
/// Quy tắc: BR-21. Lỗi: VALIDATION_FAILED · FRAMEWORK_NOT_EDITABLE · NOT_FOUND · FORBIDDEN_ROLE.
/// </para>
/// <para>
/// Gộp theo khoá nghiệp vụ chứ không xoá sạch rồi thêm lại: <c>Id</c> của một dòng neo được
/// frontend dùng làm key của danh sách, và xoá-rồi-thêm làm cả danh sách nhảy lại mỗi lần người
/// dùng chỉ sửa một ghi chú.
/// </para>
/// </remarks>
public sealed class ReplaceClaimStandardRefsCommandHandler(
    IApplicationDbContext db,
    FrameworkEditGuard editGuard)
    : IRequestHandler<ReplaceClaimStandardRefsCommand, ClaimDto>
{
    public async Task<ClaimDto> Handle(
        ReplaceClaimStandardRefsCommand request,
        CancellationToken cancellationToken)
    {
        var (_, claim) = await editGuard.LoadEditableClaimAsync(request.ClaimId, cancellationToken);

        foreach (var input in request.StandardRefs)
        {
            var standard = input.Standard.Trim();
            var reference = input.Reference.Trim();

            var existing = claim.StandardRefs
                .FirstOrDefault(r => r.Standard == standard && r.Reference == reference);

            if (existing is null)
            {
                claim.StandardRefs.Add(new ClaimStandardRef
                {
                    Standard = standard,
                    Reference = reference,
                    Note = NullIfBlank(input.Note),
                });

                continue;
            }

            existing.Note = NullIfBlank(input.Note);
        }

        var kept = request.StandardRefs
            .Select(r => (r.Standard.Trim(), r.Reference.Trim()))
            .ToHashSet();

        foreach (var removed in claim.StandardRefs
                     .Where(r => !kept.Contains((r.Standard, r.Reference)))
                     .ToList())
        {
            claim.StandardRefs.Remove(removed);
        }

        await db.SaveChangesAsync(cancellationToken);

        return await db.ReadClaimAsync(claim.Id, cancellationToken);
    }

    private static string? NullIfBlank(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
