using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Common.Errors;
using TriAssess.Application.Scheduling.Common;
using TriAssess.Domain.Scheduling;

namespace TriAssess.Application.Scheduling.Commands;

/// <summary>
/// FR-SCH-01 · Thay CẢ khuôn slot trong ngày — <c>docs/api/sch.md</c>. Chủ sở hữu: Admin (giờ làm
/// việc của cơ sở là vận hành kỹ thuật, không phải cấu hình nghiệp vụ đánh giá).
/// </summary>
/// <remarks>
/// <c>PUT</c> vì năm khuôn là MỘT TẬP phải rời nhau: sửa lẻ một khuôn thì không kiểm được điều đó.
/// <para>
/// <b>Slot ĐÃ SINH không bị ảnh hưởng</b> — tiêu chí chấp nhận của FR-SCH-01. Bảo đảm bằng cấu
/// trúc chứ không bằng code: <c>TimeSlots</c> lưu giờ tuyệt đối và không có khoá ngoại trỏ về bảng
/// khuôn, nên không có đường nào để một lần sửa khuôn chạm tới chúng.
/// </para>
/// </remarks>
public sealed record ReplaceSlotTemplatesCommand(
    IReadOnlyList<SlotTemplateInput> Slots) : IRequest<IReadOnlyList<SlotTemplateDto>>;

/// <summary>Một khuôn giờ. Giờ dạng <c>"HH:mm"</c> — giờ địa phương của cơ sở, không phải UTC.</summary>
/// <param name="SlotNumber">1–5 (BR-10).</param>
/// <param name="StartTime"><c>"07:00"</c>.</param>
/// <param name="EndTime"><c>"09:15"</c>; phải sau <paramref name="StartTime"/>.</param>
/// <param name="IsActive">Khuôn tắt không dùng để sinh slot mới.</param>
public sealed record SlotTemplateInput(byte SlotNumber, string StartTime, string EndTime, bool IsActive);

internal sealed class ReplaceSlotTemplatesCommandValidator : AbstractValidator<ReplaceSlotTemplatesCommand>
{
    public ReplaceSlotTemplatesCommandValidator()
    {
        RuleFor(x => x.Slots)
            .NotEmpty().WithMessage("Phải khai ít nhất một khuôn slot.")
            .Must(s => s.Count <= SlotTemplateSeed.SlotsPerDay)
            .WithMessage($"Tối đa {SlotTemplateSeed.SlotsPerDay} khuôn slot mỗi ngày (BR-10).");

        RuleFor(x => x.Slots)
            .Must(s => s.Select(x => x.SlotNumber).Distinct().Count() == s.Count)
            .When(x => x.Slots is { Count: > 0 })
            .WithMessage("Mỗi `slotNumber` chỉ được khai một lần.");

        RuleForEach(x => x.Slots).ChildRules(slot =>
        {
            slot.RuleFor(s => s.SlotNumber)
                .InclusiveBetween((byte)1, SlotTemplateSeed.SlotsPerDay)
                .WithMessage($"`slotNumber` phải trong khoảng 1–{SlotTemplateSeed.SlotsPerDay} (BR-10).");

            slot.RuleFor(s => s.StartTime)
                .Must(BeTimeOfDay).WithMessage("`startTime` phải có dạng HH:mm.");

            slot.RuleFor(s => s.EndTime)
                .Must(BeTimeOfDay).WithMessage("`endTime` phải có dạng HH:mm.");

            slot.RuleFor(s => s)
                .Must(s => !BeTimeOfDay(s.StartTime) || !BeTimeOfDay(s.EndTime)
                    || TimeOnly.Parse(s.EndTime) > TimeOnly.Parse(s.StartTime))
                .WithMessage("`endTime` phải sau `startTime`.")
                .OverridePropertyName("endTime");
        });
    }

    private static bool BeTimeOfDay(string? value) => TimeOnly.TryParse(value, out _);
}

/// <summary>
/// FR-SCH-01 · Ghi lại khuôn slot trong ngày, gộp theo khoá chính <c>SlotNumber</c>.
/// </summary>
/// <remarks>
/// <para>Quy tắc: BR-10 (5 slot mỗi ngày, giờ cố định của cơ sở).
/// Lỗi: VALIDATION_FAILED · SLOT_TEMPLATE_OVERLAP · FORBIDDEN_ROLE.</para>
/// <para>
/// Khuôn KHÔNG bị xoá khi thiếu trong request mà bị <c>IsActive = 0</c>: một slot đã sinh vẫn phải
/// tra lại được khuôn gốc của nó khi đọc lịch của kỳ cũ.
/// </para>
/// <para>
/// Phép kiểm chồng giờ chạy trên TẬP SAU KHI GỘP, không trên request: hai khuôn đang hoạt động
/// trong database vẫn chồng nhau được nếu chỉ kiểm phần gửi lên.
/// </para>
/// </remarks>
public sealed class ReplaceSlotTemplatesCommandHandler(IApplicationDbContext db)
    : IRequestHandler<ReplaceSlotTemplatesCommand, IReadOnlyList<SlotTemplateDto>>
{
    public async Task<IReadOnlyList<SlotTemplateDto>> Handle(
        ReplaceSlotTemplatesCommand request,
        CancellationToken cancellationToken)
    {
        var existing = await db.DailySlotTemplates.ToListAsync(cancellationToken);

        foreach (var input in request.Slots)
        {
            var template = existing.FirstOrDefault(t => t.SlotNumber == input.SlotNumber);

            if (template is null)
            {
                template = new DailySlotTemplate { SlotNumber = input.SlotNumber };
                db.DailySlotTemplates.Add(template);
                existing.Add(template);
            }

            template.StartTime = TimeOnly.Parse(input.StartTime);
            template.EndTime = TimeOnly.Parse(input.EndTime);
            template.IsActive = input.IsActive;
        }

        // Khuôn không có trong request thì TẮT, không xoá.
        var submitted = request.Slots.Select(s => s.SlotNumber).ToHashSet();

        foreach (var template in existing.Where(t => !submitted.Contains(t.SlotNumber)))
        {
            template.IsActive = false;
        }

        EnsureNoOverlap(existing.Where(t => t.IsActive).ToList());

        await db.SaveChangesAsync(cancellationToken);

        return existing
            .OrderBy(t => t.SlotNumber)
            .Select(t => t.ToDto())
            .ToList();
    }

    private static void EnsureNoOverlap(List<DailySlotTemplate> active)
    {
        var ordered = active.OrderBy(t => t.StartTime).ToList();

        for (var i = 1; i < ordered.Count; i++)
        {
            if (ordered[i].StartTime < ordered[i - 1].EndTime)
            {
                throw SchedulingErrors.SlotTemplateOverlap(
                    ordered[i - 1].SlotNumber, ordered[i].SlotNumber);
            }
        }
    }
}
