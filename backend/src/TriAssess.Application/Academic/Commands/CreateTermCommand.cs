using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using TriAssess.Application.Academic.Common;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Common.Errors;
using TriAssess.Domain.Academic;
using TriAssess.Domain.Observations;
using TriAssess.Domain.SystemConfig;

namespace TriAssess.Application.Academic.Commands;

/// <summary>FR-ACD-01 · Tạo một kỳ đồ án — api doc §4.2.</summary>
public sealed record CreateTermCommand(
    string Code,
    string Name,
    DateOnly? StartDate,
    DateOnly? EndDate,
    DateTime? BaselineDeadline,
    string? Status) : IRequest<TermDto>;

/// <summary>Luật về HÌNH DẠNG đầu vào. Luật cần truy vấn database nằm trong handler.</summary>
internal sealed class CreateTermCommandValidator : AbstractValidator<CreateTermCommand>
{
    public CreateTermCommandValidator()
    {
        RuleFor(x => x.Code)
            .NotEmpty().WithMessage("Mã kỳ là bắt buộc.")
            .MaximumLength(10).WithMessage("Mã kỳ tối đa 10 ký tự.")
            .Matches("^[A-Za-z0-9]+$").WithMessage("Mã kỳ chỉ gồm chữ và số, ví dụ FA26.");

        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Tên kỳ là bắt buộc.")
            .MaximumLength(100).WithMessage("Tên kỳ tối đa 100 ký tự.");

        // Trùng với CHECK constraint của database có chủ ý: validator cho thông điệp theo field,
        // CHECK là lưới an toàn cho mọi đường ghi khác (seeder, migration, sửa tay).
        RuleFor(x => x.EndDate)
            .GreaterThan(x => x.StartDate)
            .When(x => x.StartDate is not null)
            .WithMessage("Ngày kết thúc phải sau ngày bắt đầu (FR-ACD-01).");

        RuleFor(x => x.Status)
            .Must(TermStatuses.IsValid)
            .When(x => x.Status is not null)
            .WithMessage($"Trạng thái kỳ phải là một trong: {string.Join(", ", TermStatuses.All)}.");
    }
}

/// <summary>
/// FR-ACD-01 · Tạo một kỳ: kiểm mã chưa dùng, khởi tạo công tắc AI từ setting <c>ai.enabled</c>,
/// rồi SEED bảy phần OGA của syllabus cho kỳ đó (FR-ACD-07).
/// </summary>
/// <remarks>
/// <para>
/// Quy tắc: BR-25 (hạn chốt baseline nằm trong kỳ) · BR-36 (tổng trọng số OGA = 100).
/// </para>
/// <para>
/// Vì sao seed OGA Ở ĐÂY chứ không để PM tự nhập: FR-ACD-07 nói <i>"seed từ syllabus"</i>, và một
/// kỳ không có phần OGA nào là kỳ mà GVHD không nhập được điểm quá trình. Tạo kỳ và seed OGA nằm
/// trong MỘT <c>SaveChangesAsync</c> — EF đã bọc nó trong một transaction, nên không có lúc nào
/// tồn tại một kỳ chưa có bộ phần OGA (CLAUDE.md §2.5).
/// </para>
/// <para>
/// Mã kỳ trùng được chặn bằng UNIQUE INDEX, lần kiểm dưới đây chỉ để có thông điệp tử tế; hai
/// request song song thì một bên nhận <c>409 CONFLICT</c> từ ràng buộc database.
/// </para>
/// <para>Lỗi: VALIDATION_FAILED · TERM_CODE_TAKEN · BASELINE_DEADLINE_OUTSIDE_TERM · FORBIDDEN_ROLE.</para>
/// </remarks>
public sealed class CreateTermCommandHandler(IApplicationDbContext db)
    : IRequestHandler<CreateTermCommand, TermDto>
{
    public async Task<TermDto> Handle(CreateTermCommand request, CancellationToken cancellationToken)
    {
        var code = request.Code.Trim().ToUpperInvariant();

        if (await db.Terms.AnyAsync(t => t.Code == code, cancellationToken))
        {
            throw AcademicErrors.TermCodeTaken(code);
        }

        TermRules.EnsureBaselineDeadlineInsideTerm(
            request.BaselineDeadline, request.StartDate, request.EndDate);

        var term = new Term
        {
            Code = code,
            Name = request.Name.Trim(),
            StartDate = request.StartDate,
            EndDate = request.EndDate,
            BaselineDeadline = request.BaselineDeadline,
            AiEnabled = await ReadAiEnabledDefaultAsync(cancellationToken),
            Status = request.Status ?? TermStatuses.Upcoming,
        };

        foreach (var component in OgaSyllabus.Seed)
        {
            term.OgaComponents.Add(new OgaComponent
            {
                ReportNo = component.ReportNo,
                Name = component.Name,
                WeightPercent = component.WeightPercent,
                MinPartScore = OgaSyllabus.DefaultMinPartScore,
            });
        }

        db.Terms.Add(term);
        await db.SaveChangesAsync(cancellationToken);

        return await db.Terms
            .AsNoTracking()
            .Where(t => t.Id == term.Id)
            .ProjectToDto()
            .FirstAsync(cancellationToken);
    }

    /// <summary>
    /// Công tắc AI của kỳ KHỞI TẠO từ setting <c>ai.enabled</c> (api doc §4.2). Thiếu khoá đó thì
    /// mặc định bật, đúng như default của cột trong database.
    /// </summary>
    private async Task<bool> ReadAiEnabledDefaultAsync(CancellationToken cancellationToken)
    {
        var value = await db.SystemSettings
            .AsNoTracking()
            .Where(s => s.Key == SystemSettingKeys.AiEnabled)
            .Select(s => s.Value)
            .FirstOrDefaultAsync(cancellationToken);

        return value is null || !bool.TryParse(value, out var enabled) || enabled;
    }
}

/// <summary>Luật của <c>Terms</c> dùng chung bởi command tạo và command sửa.</summary>
internal static class TermRules
{
    /// <summary>
    /// Hạn chốt baseline phải nằm trong khoảng của kỳ (BR-25); kỳ không khai ngày nào thì đầu đó
    /// không bị kiểm. Ở Application chứ không ở validator
    /// vì ở command sửa thì khoảng thời gian phải đọc từ database.
    /// </summary>
    public static void EnsureBaselineDeadlineInsideTerm(
        DateTime? baselineDeadline,
        DateOnly? startDate,
        DateOnly? endDate)
    {
        if (baselineDeadline is null) return;

        var deadlineDate = DateOnly.FromDateTime(baselineDeadline.Value);

        if (deadlineDate < startDate || deadlineDate > endDate)
        {
            throw AcademicErrors.BaselineDeadlineOutsideTerm();
        }
    }
}
