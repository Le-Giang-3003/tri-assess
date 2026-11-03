using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Common.Errors;
using TriAssess.Application.Scheduling.Common;
using TriAssess.Domain.Scheduling;

namespace TriAssess.Application.Scheduling.Commands;

/// <summary>
/// FR-SCH-08 · Thêm một phòng review — <c>docs/api/sch.md</c>.
/// </summary>
/// <remarks>
/// Phòng thêm được BẤT KỲ LÚC NÀO, kể cả sau khi lịch đã công bố (BR-16) — đó là lý do pha 2 tách
/// khỏi pha 1 và là lý do endpoint này không kiểm trạng thái mốc nào.
/// </remarks>
public sealed record CreateRoomCommand(string Code, string? Building) : IRequest<RoomDto>;

internal sealed class CreateRoomCommandValidator : AbstractValidator<CreateRoomCommand>
{
    public CreateRoomCommandValidator()
    {
        RuleFor(x => x.Code)
            .NotEmpty().WithMessage("Thiếu mã phòng.")
            .MaximumLength(20).WithMessage("Mã phòng tối đa 20 ký tự.");

        RuleFor(x => x.Building)
            .MaximumLength(50).WithMessage("Tên toà nhà tối đa 50 ký tự.");
    }
}

/// <summary>FR-SCH-08 · Tạo phòng. Mã phòng là khoá nghiệp vụ.</summary>
/// <remarks>Lỗi: VALIDATION_FAILED · ROOM_CODE_TAKEN · FORBIDDEN_ROLE.</remarks>
public sealed class CreateRoomCommandHandler(IApplicationDbContext db)
    : IRequestHandler<CreateRoomCommand, RoomDto>
{
    public async Task<RoomDto> Handle(CreateRoomCommand request, CancellationToken cancellationToken)
    {
        var code = request.Code.Trim();

        if (await db.Rooms.AnyAsync(r => r.Code == code, cancellationToken))
        {
            throw SchedulingErrors.RoomCodeTaken(code);
        }

        var room = new Room
        {
            Code = code,
            Building = string.IsNullOrWhiteSpace(request.Building) ? null : request.Building.Trim(),
            IsActive = true,
        };

        db.Rooms.Add(room);
        await db.SaveChangesAsync(cancellationToken);

        return room.ToDto();
    }
}

/// <summary>
/// FR-SCH-08 · Sửa một phòng, hoặc VÔ HIỆU HOÁ nó.
/// </summary>
/// <remarks>
/// <b>Không có endpoint xoá</b> — tiêu chí chấp nhận của FR-SCH-08 là <i>"vô hiệu hoá, không
/// xoá"</i>: lịch của một mốc đã đóng vẫn phải đọc được tên phòng, nếu không thì biên bản của kỳ
/// cũ mất thông tin địa điểm. Field nào <c>null</c> thì giữ nguyên giá trị cũ.
/// </remarks>
public sealed record UpdateRoomCommand(
    int RoomId,
    string? Code,
    string? Building,
    bool ClearBuilding,
    bool? IsActive) : IRequest<RoomDto>;

internal sealed class UpdateRoomCommandValidator : AbstractValidator<UpdateRoomCommand>
{
    public UpdateRoomCommandValidator()
    {
        RuleFor(x => x.Code)
            .MaximumLength(20).WithMessage("Mã phòng tối đa 20 ký tự.")
            .When(x => x.Code is not null);

        RuleFor(x => x.Code)
            .NotEmpty().WithMessage("Mã phòng không được rỗng.")
            .When(x => x.Code is not null);

        RuleFor(x => x.Building)
            .MaximumLength(50).WithMessage("Tên toà nhà tối đa 50 ký tự.");
    }
}

/// <summary>FR-SCH-08 · Sửa hoặc vô hiệu hoá một phòng.</summary>
/// <remarks>Lỗi: VALIDATION_FAILED · ROOM_CODE_TAKEN · NOT_FOUND · FORBIDDEN_ROLE.</remarks>
public sealed class UpdateRoomCommandHandler(IApplicationDbContext db)
    : IRequestHandler<UpdateRoomCommand, RoomDto>
{
    public async Task<RoomDto> Handle(UpdateRoomCommand request, CancellationToken cancellationToken)
    {
        var room = await db.Rooms.FirstOrDefaultAsync(r => r.Id == request.RoomId, cancellationToken)
            ?? throw new NotFoundException("phòng", request.RoomId);

        if (request.Code is not null)
        {
            var code = request.Code.Trim();

            if (code != room.Code
                && await db.Rooms.AnyAsync(r => r.Code == code && r.Id != room.Id, cancellationToken))
            {
                throw SchedulingErrors.RoomCodeTaken(code);
            }

            room.Code = code;
        }

        if (request.ClearBuilding)
        {
            room.Building = null;
        }
        else if (request.Building is not null)
        {
            room.Building = string.IsNullOrWhiteSpace(request.Building) ? null : request.Building.Trim();
        }

        if (request.IsActive is not null) room.IsActive = request.IsActive.Value;

        await db.SaveChangesAsync(cancellationToken);

        return room.ToDto();
    }
}
