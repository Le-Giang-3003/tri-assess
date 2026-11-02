using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Common.Errors;
using TriAssess.Application.Scheduling.Common;
using TriAssess.Domain.Academic;
using TriAssess.Domain.Scheduling;

namespace TriAssess.Application.Scheduling.Commands;

/// <summary>
/// FR-SCH-02 · Sinh slot cho các ngày review được chọn — <c>docs/api/sch.md</c>. Chủ sở hữu: PM.
/// </summary>
/// <remarks>
/// Nhận DANH SÁCH NGÀY chứ không nhận giờ: giờ đến từ khuôn của Admin (FR-SCH-01), nên PM chỉ
/// chọn ngày và hệ thống nhân nó với năm khuôn đang hoạt động — đúng tiêu chí <i>"5 slot mỗi ngày;
/// không trùng"</i>.
/// </remarks>
/// <param name="RoundId">Mốc nhận slot.</param>
/// <param name="ReviewDates">Các ngày review, theo giờ địa phương của cơ sở.</param>
public sealed record GenerateTimeSlotsCommand(
    int RoundId,
    IReadOnlyList<DateOnly> ReviewDates) : IRequest<IReadOnlyList<TimeSlotDto>>;

internal sealed class GenerateTimeSlotsCommandValidator : AbstractValidator<GenerateTimeSlotsCommand>
{
    public GenerateTimeSlotsCommandValidator()
    {
        RuleFor(x => x.ReviewDates)
            .NotEmpty().WithMessage("Phải chọn ít nhất một ngày review.");

        RuleFor(x => x.ReviewDates)
            .Must(d => d.Distinct().Count() == d.Count)
            .When(x => x.ReviewDates is { Count: > 0 })
            .WithMessage("Mỗi ngày chỉ được gửi một lần.");
    }
}

/// <summary>
/// FR-SCH-02 · Nhân các ngày được chọn với khuôn slot đang hoạt động, bỏ qua slot đã có.
/// </summary>
/// <remarks>
/// <para>Quy tắc: BR-10 (5 slot mỗi ngày).
/// Lỗi: VALIDATION_FAILED · NO_ACTIVE_SLOT_TEMPLATE · TIME_SLOTS_LOCKED · NOT_FOUND ·
/// FORBIDDEN_ROLE.</para>
/// <para>
/// <b>Idempotent có chủ ý</b>: gọi lại với cùng danh sách ngày không sinh thêm gì, vì khoá nghiệp
/// vụ <c>(RoundId, StartAt)</c> được kiểm trước khi thêm. PM gọi hai lần là chuyện thường (thêm
/// một ngày vào danh sách cũ), và lần thứ hai không được làm đổ cả request.
/// </para>
/// <para>
/// Chỉ sinh được khi mốc còn <c>Draft</c> hoặc <c>SlotRegistration</c>: sau khi xếp lịch, thêm
/// slot mới là thêm chỗ mà không ai khai rảnh, và xoá slot là xoá khai báo của người khác.
/// </para>
/// </remarks>
public sealed class GenerateTimeSlotsCommandHandler(IApplicationDbContext db, IDateTimeProvider clock)
    : IRequestHandler<GenerateTimeSlotsCommand, IReadOnlyList<TimeSlotDto>>
{
    public async Task<IReadOnlyList<TimeSlotDto>> Handle(
        GenerateTimeSlotsCommand request,
        CancellationToken cancellationToken)
    {
        var round = await db.AssessmentRounds
            .FirstOrDefaultAsync(r => r.Id == request.RoundId, cancellationToken)
            ?? throw new NotFoundException("mốc đánh giá", request.RoundId);

        if (round.Status is not (RoundStatuses.Draft or RoundStatuses.SlotRegistration))
        {
            throw SchedulingErrors.TimeSlotsLocked(round.Status);
        }

        var templates = await db.DailySlotTemplates
            .Where(t => t.IsActive)
            .OrderBy(t => t.SlotNumber)
            .ToListAsync(cancellationToken);

        if (templates.Count == 0) throw SchedulingErrors.NoActiveSlotTemplate();

        var existingStarts = await db.TimeSlots
            .Where(s => s.RoundId == round.Id)
            .Select(s => s.StartAt)
            .ToListAsync(cancellationToken);

        var taken = existingStarts.ToHashSet();

        foreach (var date in request.ReviewDates.OrderBy(d => d))
        {
            foreach (var template in templates)
            {
                // Khuôn là giờ ĐỊA PHƯƠNG; cột StartAt là UTC (Database Design §0).
                var startAt = ToUtc(date, template.StartTime);
                var endAt = ToUtc(date, template.EndTime);

                if (!taken.Add(startAt)) continue;

                db.TimeSlots.Add(new TimeSlot
                {
                    RoundId = round.Id,
                    SlotNumber = template.SlotNumber,
                    StartAt = startAt,
                    EndAt = endAt,
                    CreatedAt = clock.UtcNow,
                });
            }
        }

        await db.SaveChangesAsync(cancellationToken);

        return await db.TimeSlots
            .AsNoTracking()
            .Where(s => s.RoundId == round.Id)
            .OrderBy(s => s.StartAt)
            .Select(s => new TimeSlotDto
            {
                Id = s.Id,
                SlotNumber = s.SlotNumber,
                StartAt = s.StartAt,
                EndAt = s.EndAt,
            })
            .ToListAsync(cancellationToken);
    }

    private static DateTime ToUtc(DateOnly date, TimeOnly localTime) =>
        DateTime.SpecifyKind(
            date.ToDateTime(localTime) - ReviewScheduleMath.CampusUtcOffset,
            DateTimeKind.Utc);
}
