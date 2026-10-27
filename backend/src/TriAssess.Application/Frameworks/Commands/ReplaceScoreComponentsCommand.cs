using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Common.Errors;
using TriAssess.Application.Frameworks.Common;
using TriAssess.Domain.Framework;

namespace TriAssess.Application.Frameworks.Commands;

/// <summary>
/// FR-FWK-01 [v1.1] · Thay CẢ ma trận điểm của một khung <c>DefenseCommittee</c> —
/// <c>docs/api/fwk.md</c>.
/// </summary>
/// <remarks>
/// <c>PUT</c> chứ không sửa lẻ từng thành phần: tổng trọng số phải bằng đúng 100, nên sửa lẻ sẽ
/// luôn làm bộ dữ liệu sai ở giữa đường. Người gọi gửi cả bộ, server kiểm tổng một lần rồi ghi
/// một lần — cùng lý do với <c>PUT /terms/{id}/oga-components</c> của FR-ACD-07.
/// </remarks>
public sealed record ReplaceScoreComponentsCommand(
    int FrameworkId,
    IReadOnlyList<ScoreComponentInput> Components) : IRequest<ScoreComponentSetDto>;

/// <summary>Một thành phần điểm mà người gọi gửi lên.</summary>
/// <param name="Code">Duy nhất trong khung.</param>
/// <param name="Name">Ví dụ <i>trình bày</i>, <i>demo</i>, <i>hỏi đáp</i>.</param>
/// <param name="Description">Hướng dẫn chấm.</param>
/// <param name="MaxScore">Điểm tối đa, &gt; 0.</param>
/// <param name="WeightPercent">Trọng số; tổng cả bộ phải bằng 100.</param>
/// <param name="ScoreScope"><see cref="ScoreComponentScopes"/>.</param>
/// <param name="PassFloor">Điểm sàn, ≤ <paramref name="MaxScore"/>. Để trống thì không có sàn.</param>
/// <param name="DisplayOrder">Để trống thì xếp theo đúng thứ tự trong request.</param>
public sealed record ScoreComponentInput(
    string Code,
    string Name,
    string? Description,
    decimal MaxScore,
    decimal WeightPercent,
    string ScoreScope,
    decimal? PassFloor,
    int? DisplayOrder);

internal sealed class ReplaceScoreComponentsCommandValidator
    : AbstractValidator<ReplaceScoreComponentsCommand>
{
    public ReplaceScoreComponentsCommandValidator()
    {
        RuleFor(x => x.Components)
            .Must(components => components is null
                || components.Select(c => c.Code.Trim()).Distinct(StringComparer.OrdinalIgnoreCase).Count()
                    == components.Count)
            .WithMessage("Mỗi `code` chỉ được xuất hiện một lần.");

        RuleForEach(x => x.Components).ChildRules(component =>
        {
            component.RuleFor(c => c.Code)
                .NotEmpty().WithMessage("`code` của thành phần điểm là bắt buộc.")
                .MaximumLength(20).WithMessage("`code` tối đa 20 ký tự.");

            component.RuleFor(c => c.Name)
                .NotEmpty().WithMessage("`name` của thành phần điểm là bắt buộc.")
                .MaximumLength(200).WithMessage("`name` tối đa 200 ký tự.");

            component.RuleFor(c => c.Description)
                .MaximumLength(1000).WithMessage("`description` tối đa 1000 ký tự.");

            component.RuleFor(c => c.MaxScore)
                .GreaterThan(0m).WithMessage("`maxScore` phải > 0.");

            component.RuleFor(c => c.WeightPercent)
                .GreaterThan(0m).WithMessage("`weightPercent` phải > 0.")
                .LessThanOrEqualTo(ScoreComponentRules.TotalWeightPercent)
                .WithMessage($"`weightPercent` tối đa {ScoreComponentRules.TotalWeightPercent}.");

            component.RuleFor(c => c.ScoreScope)
                .Must(ScoreComponentScopes.IsValid)
                .WithMessage($"`scoreScope` phải là một trong: {string.Join(", ", ScoreComponentScopes.All)}.");

            component.RuleFor(c => c.PassFloor)
                .GreaterThanOrEqualTo(0m)
                .When(c => c.PassFloor is not null)
                .WithMessage("`passFloor` phải ≥ 0.");

            component.RuleFor(c => c.PassFloor)
                .LessThanOrEqualTo(c => c.MaxScore)
                .When(c => c.PassFloor is not null)
                .WithMessage("`passFloor` không được lớn hơn `maxScore`.");
        });
    }
}

/// <summary>
/// FR-FWK-01 [v1.1] · Ghi lại ma trận điểm: kiểm khung còn <c>Draft</c> (BR-21) và đúng loại
/// <c>DefenseCommittee</c>, kiểm tổng trọng số bằng 100, rồi gộp theo KHOÁ NGHIỆP VỤ
/// <c>(FrameworkId, Code)</c>.
/// </summary>
/// <remarks>
/// <para>
/// Quy tắc: BR-21 · tổng trọng số = 100 (FR-FWK-01 [v1.1]).
/// Lỗi: VALIDATION_FAILED · FRAMEWORK_NOT_EDITABLE · SCORE_COMPONENTS_NOT_ALLOWED ·
/// SCORE_COMPONENT_WEIGHT_SUM_INVALID · NOT_FOUND · FORBIDDEN_ROLE.
/// </para>
/// <para>
/// Tập RỖNG được phép khi khung còn <c>Draft</c>: PM có thể xoá hết để khai lại. Khung rỗng chỉ
/// không publish được — preflight của FR-FWK-04 nói rõ là thiếu thành phần điểm.
/// </para>
/// <para>
/// Gộp theo khoá nghiệp vụ chứ không xoá sạch rồi thêm lại: <c>DefenseScores</c> của module TRI
/// trỏ tới <c>ScoreComponents.Id</c>, nên xoá-rồi-thêm sẽ làm mọi điểm đã nhập mất chỗ neo. Ở
/// khung <c>Draft</c> thì chưa có điểm nào, nhưng giữ đúng cách này ngay từ đầu để lúc TRI lên
/// không phải sửa lại hành vi.
/// </para>
/// </remarks>
public sealed class ReplaceScoreComponentsCommandHandler(
    IApplicationDbContext db,
    FrameworkEditGuard editGuard)
    : IRequestHandler<ReplaceScoreComponentsCommand, ScoreComponentSetDto>
{
    public async Task<ScoreComponentSetDto> Handle(
        ReplaceScoreComponentsCommand request,
        CancellationToken cancellationToken)
    {
        var framework = await editGuard.LoadEditableAsync(request.FrameworkId, cancellationToken);

        FrameworkEditGuard.EnsureScoreComponentsAllowed(framework);

        // Bộ rỗng được phép; bộ KHÔNG rỗng thì tổng phải đúng 100.
        if (request.Components.Count > 0)
        {
            var totalWeight = ScoreComponentRules.TotalWeightOf(request.Components.Select(c => c.WeightPercent));

            if (!ScoreComponentRules.IsWeightSumValid(totalWeight))
            {
                throw FrameworkErrors.ScoreComponentWeightSumInvalid(totalWeight);
            }
        }

        var existing = await db.ScoreComponents
            .Where(s => s.FrameworkId == framework.Id)
            .ToListAsync(cancellationToken);

        for (var index = 0; index < request.Components.Count; index++)
        {
            var input = request.Components[index];
            var code = input.Code.Trim();
            var component = existing.FirstOrDefault(s => s.Code == code);

            if (component is null)
            {
                component = new ScoreComponent { FrameworkId = framework.Id, Code = code };
                db.ScoreComponents.Add(component);
            }

            component.Name = input.Name.Trim();
            component.Description = string.IsNullOrWhiteSpace(input.Description) ? null : input.Description.Trim();
            component.MaxScore = input.MaxScore;
            component.WeightPercent = input.WeightPercent;
            component.ScoreScope = input.ScoreScope;
            component.PassFloor = input.PassFloor;
            component.DisplayOrder = input.DisplayOrder ?? index + 1;
        }

        var keptCodes = request.Components.Select(c => c.Code.Trim()).ToHashSet();
        db.ScoreComponents.RemoveRange(existing.Where(s => !keptCodes.Contains(s.Code)));

        await db.SaveChangesAsync(cancellationToken);

        return await db.ReadScoreComponentsAsync(framework.Id, cancellationToken);
    }
}
