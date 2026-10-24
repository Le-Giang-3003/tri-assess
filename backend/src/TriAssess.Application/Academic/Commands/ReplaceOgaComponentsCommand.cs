using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using TriAssess.Application.Academic.Common;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Common.Errors;
using TriAssess.Domain.Observations;

namespace TriAssess.Application.Academic.Commands;

/// <summary>
/// FR-ACD-07 · Thay CẢ BỘ phần OGA của một kỳ (tên, trọng số, điểm sàn từng phần) — api doc §4.2.
/// </summary>
/// <remarks>
/// <c>PUT</c> chứ không <c>PATCH</c> là có chủ ý: tổng trọng số phải bằng 100, nên sửa lẻ một
/// phần sẽ luôn làm bộ dữ liệu sai ở giữa đường. Người gọi gửi cả bảy phần, server kiểm tổng một
/// lần rồi ghi một lần.
/// </remarks>
public sealed record ReplaceOgaComponentsCommand(
    int TermId,
    IReadOnlyList<OgaComponentInput> Components) : IRequest<OgaComponentSetDto>;

/// <summary>Một phần OGA mà người gọi gửi lên.</summary>
/// <param name="ReportNo">1–7.</param>
/// <param name="Name">Tên phần.</param>
/// <param name="WeightPercent">Trọng số; tổng các phần phải bằng 100.</param>
/// <param name="MinPartScore">Điểm sàn; syllabus đặt 2.</param>
public sealed record OgaComponentInput(byte ReportNo, string Name, decimal WeightPercent, decimal? MinPartScore);

internal sealed class ReplaceOgaComponentsCommandValidator : AbstractValidator<ReplaceOgaComponentsCommand>
{
    public ReplaceOgaComponentsCommandValidator()
    {
        RuleFor(x => x.Components)
            .NotEmpty().WithMessage("Phải gửi ít nhất một phần OGA.");

        RuleFor(x => x.Components)
            .Must(components => components.Select(c => c.ReportNo).Distinct().Count() == components.Count)
            .When(x => x.Components is { Count: > 0 })
            .WithMessage("Mỗi `reportNo` chỉ được xuất hiện một lần.");

        RuleForEach(x => x.Components).ChildRules(component =>
        {
            component.RuleFor(c => c.ReportNo)
                .InclusiveBetween(OgaSyllabus.MinReportNo, OgaSyllabus.MaxReportNo)
                .WithMessage($"`reportNo` phải trong khoảng {OgaSyllabus.MinReportNo}–{OgaSyllabus.MaxReportNo}.");

            component.RuleFor(c => c.Name)
                .NotEmpty().WithMessage("Tên phần là bắt buộc.")
                .MaximumLength(100).WithMessage("Tên phần tối đa 100 ký tự.");

            component.RuleFor(c => c.WeightPercent)
                .InclusiveBetween(0m, OgaSyllabus.TotalWeightPercent)
                .WithMessage($"Trọng số phải trong khoảng 0–{OgaSyllabus.TotalWeightPercent}.");

            component.RuleFor(c => c.MinPartScore)
                .InclusiveBetween(0m, 10m)
                .When(c => c.MinPartScore is not null)
                .WithMessage("Điểm sàn phải trong khoảng 0–10.");
        });
    }
}

/// <summary>
/// FR-ACD-07 · Ghi lại bộ phần OGA của kỳ: chặn khi kỳ đã có điểm OGA đầu tiên, kiểm tổng trọng
/// số bằng 100, rồi gộp theo KHOÁ NGHIỆP VỤ <c>(TermId, ReportNo)</c> — phần đã có thì sửa, phần
/// mới thì thêm, phần không còn trong request thì xoá.
/// </summary>
/// <remarks>
/// <para>Quy tắc: BR-36 (trọng số và điểm sàn của OGA). Lỗi: VALIDATION_FAILED ·
/// OGA_WEIGHT_SUM_INVALID · OGA_COMPONENTS_LOCKED · NOT_FOUND · FORBIDDEN_ROLE.</para>
/// <para>
/// Vì sao gộp theo khoá nghiệp vụ chứ không xoá sạch rồi thêm lại: <c>OgaScores</c> không trỏ tới
/// <c>OgaComponents.Id</c> mà ghép theo <c>ReportNo</c>, nhưng xoá-rồi-thêm vẫn sinh ra một cặp
/// dòng audit vô nghĩa cho mỗi phần không đổi, và làm mất <c>CreatedAt</c> của cấu hình gốc.
/// </para>
/// <para>
/// Khoá theo "đã có điểm OGA đầu tiên" là một thao tác <i>kiểm rồi ghi</i>: lần kiểm và lần ghi
/// chạy trong CÙNG transaction <c>Serializable</c>, vì nếu không thì một GVHD đang nhập điểm đúng
/// lúc PM sửa trọng số sẽ cho ra OGA tính bằng hai bộ trọng số khác nhau (CLAUDE.md §2.5).
/// </para>
/// </remarks>
public sealed class ReplaceOgaComponentsCommandHandler(IApplicationDbContext db)
    : IRequestHandler<ReplaceOgaComponentsCommand, OgaComponentSetDto>
{
    public async Task<OgaComponentSetDto> Handle(
        ReplaceOgaComponentsCommand request,
        CancellationToken cancellationToken)
    {
        if (!await db.Terms.AnyAsync(t => t.Id == request.TermId, cancellationToken))
        {
            throw new NotFoundException("kỳ học", request.TermId);
        }

        var totalWeight = request.Components.Sum(c => c.WeightPercent);
        if (totalWeight != OgaSyllabus.TotalWeightPercent)
        {
            throw AcademicErrors.OgaWeightSumInvalid(totalWeight);
        }

        await db.ExecuteInTransactionAsync(
            ct => ApplyAsync(request, ct),
            System.Data.IsolationLevel.Serializable,
            cancellationToken);

        return await db.ReadOgaComponentsAsync(request.TermId, cancellationToken);
    }

    /// <remarks>
    /// Operation của <c>ExecuteInTransactionAsync</c> có thể được CHẠY LẠI sau deadlock, nên nó
    /// phải tự đọc trong thân mình mọi entity nó sửa (CLAUDE.md bẫy #9).
    /// </remarks>
    private async Task<Unit> ApplyAsync(ReplaceOgaComponentsCommand request, CancellationToken cancellationToken)
    {
        var scoreCount = await db.CountOgaScoresAsync(request.TermId, cancellationToken);
        if (scoreCount > 0) throw AcademicErrors.OgaComponentsLocked(scoreCount);

        var existing = await db.OgaComponents
            .Where(c => c.TermId == request.TermId)
            .ToListAsync(cancellationToken);

        foreach (var input in request.Components)
        {
            var component = existing.FirstOrDefault(c => c.ReportNo == input.ReportNo);

            if (component is null)
            {
                db.OgaComponents.Add(new OgaComponent
                {
                    TermId = request.TermId,
                    ReportNo = input.ReportNo,
                    Name = input.Name.Trim(),
                    WeightPercent = input.WeightPercent,
                    MinPartScore = input.MinPartScore ?? OgaSyllabus.DefaultMinPartScore,
                });

                continue;
            }

            component.Name = input.Name.Trim();
            component.WeightPercent = input.WeightPercent;
            component.MinPartScore = input.MinPartScore ?? OgaSyllabus.DefaultMinPartScore;
        }

        var keptReportNumbers = request.Components.Select(c => c.ReportNo).ToHashSet();
        db.OgaComponents.RemoveRange(existing.Where(c => !keptReportNumbers.Contains(c.ReportNo)));

        await db.SaveChangesAsync(cancellationToken);

        return Unit.Value;
    }
}
