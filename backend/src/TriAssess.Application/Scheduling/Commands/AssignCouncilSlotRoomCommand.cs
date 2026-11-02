using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Common.Errors;
using TriAssess.Application.Scheduling.Common;
using TriAssess.Domain.Academic;

namespace TriAssess.Application.Scheduling.Commands;

/// <summary>
/// FR-SCH-09 · Gán phòng cho MỘT council slot bằng tay, hoặc bỏ phòng — <c>docs/api/sch.md</c>.
/// </summary>
/// <remarks>
/// Có cả đường tay bên cạnh pha 2 tự động vì BR-16: phòng được cấp dần, đôi khi từng phòng một và
/// sau khi lịch đã công bố. Bắt PM chạy lại cả pha 2 để gán một phòng là không dùng được trong
/// thực tế.
/// </remarks>
/// <param name="CouncilSlotId">Council slot cần phòng.</param>
/// <param name="RoomId">Phòng; <c>null</c> cùng <paramref name="ClearRoom"/> để bỏ phòng.</param>
/// <param name="ClearRoom"><c>true</c> = bỏ phòng (council slot về trạng thái chưa có phòng).</param>
/// <param name="MeetingUrl">Link họp trực tuyến; <c>null</c> = giữ nguyên.</param>
/// <param name="ClearMeetingUrl"><c>true</c> = bỏ link họp.</param>
public sealed record AssignCouncilSlotRoomCommand(
    int CouncilSlotId,
    int? RoomId,
    bool ClearRoom,
    string? MeetingUrl,
    bool ClearMeetingUrl) : IRequest<CouncilSlotDto>;

internal sealed class AssignCouncilSlotRoomCommandValidator
    : AbstractValidator<AssignCouncilSlotRoomCommand>
{
    public AssignCouncilSlotRoomCommandValidator()
    {
        RuleFor(x => x.RoomId)
            .GreaterThan(0).WithMessage("`roomId` phải > 0.")
            .When(x => x.RoomId is not null);

        RuleFor(x => x.MeetingUrl)
            .MaximumLength(500).WithMessage("Link họp tối đa 500 ký tự.");

        RuleFor(x => x)
            .Must(x => !(x.ClearRoom && x.RoomId is not null))
            .WithMessage("Không gửi đồng thời `roomId` và `clearRoom`.")
            .OverridePropertyName("roomId");
    }
}

/// <summary>FR-SCH-09 · Gán hoặc bỏ phòng của một council slot.</summary>
/// <remarks>
/// <para>Quy tắc: BR-16 · một phòng một hội đồng mỗi slot.
/// Lỗi: VALIDATION_FAILED · ROOM_INACTIVE · ROOM_OCCUPIED · ROUND_CLOSED · NOT_FOUND ·
/// FORBIDDEN_ROLE.</para>
/// <para>
/// Phép kiểm "phòng đã có hội đồng khác ở slot này" được làm ở đây để trả mã lỗi nói đúng việc
/// (<c>ROOM_OCCUPIED</c>), nhưng unique index có điều kiện trên (<c>TimeSlotId</c>,
/// <c>RoomId</c>) vẫn là lưới an toàn cho hai request song song (CLAUDE.md §2.5).
/// </para>
/// </remarks>
public sealed class AssignCouncilSlotRoomCommandHandler(IApplicationDbContext db)
    : IRequestHandler<AssignCouncilSlotRoomCommand, CouncilSlotDto>
{
    public async Task<CouncilSlotDto> Handle(
        AssignCouncilSlotRoomCommand request,
        CancellationToken cancellationToken)
    {
        var councilSlot = await db.CouncilSlots
            .FirstOrDefaultAsync(s => s.Id == request.CouncilSlotId, cancellationToken)
            ?? throw new NotFoundException("council slot", request.CouncilSlotId);

        var roundId = await db.Councils
            .Where(c => c.Id == councilSlot.CouncilId)
            .Select(c => c.RoundId)
            .FirstAsync(cancellationToken);

        var roundStatus = await db.AssessmentRounds
            .Where(r => r.Id == roundId)
            .Select(r => r.Status)
            .FirstAsync(cancellationToken);

        if (roundStatus == RoundStatuses.Closed) throw AcademicErrors.RoundClosed();

        if (request.ClearRoom)
        {
            councilSlot.RoomId = null;
        }
        else if (request.RoomId is { } roomId)
        {
            var room = await db.Rooms.FirstOrDefaultAsync(r => r.Id == roomId, cancellationToken)
                ?? throw new NotFoundException("phòng", roomId);

            if (!room.IsActive) throw SchedulingErrors.RoomInactive(room.Code);

            var occupied = await db.CouncilSlots.AnyAsync(
                s => s.TimeSlotId == councilSlot.TimeSlotId
                    && s.RoomId == roomId
                    && s.Id != councilSlot.Id,
                cancellationToken);

            if (occupied) throw SchedulingErrors.RoomOccupied(room.Code);

            councilSlot.RoomId = roomId;
        }

        if (request.ClearMeetingUrl)
        {
            councilSlot.MeetingUrl = null;
        }
        else if (request.MeetingUrl is not null)
        {
            councilSlot.MeetingUrl = string.IsNullOrWhiteSpace(request.MeetingUrl)
                ? null
                : request.MeetingUrl.Trim();
        }

        await db.SaveChangesAsync(cancellationToken);

        var councils = await SchedulingProjections.LoadCouncilsAsync(
            db, roundId, cancellationToken, councilSlot.CouncilId);

        return councils[0].Slots.First(s => s.Id == councilSlot.Id);
    }
}
