using MediatR;
using Microsoft.EntityFrameworkCore;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Common.Errors;
using TriAssess.Application.Scheduling.Common;

namespace TriAssess.Application.Scheduling.Queries;

/// <summary>FR-SCH-01 · Khuôn slot trong ngày, kể cả khuôn đã tắt.</summary>
/// <remarks>
/// Trả cả khuôn đã tắt vì Admin cần thấy chúng để bật lại; frontend lọc theo <c>isActive</c>.
/// </remarks>
public sealed record ListSlotTemplatesQuery : IRequest<IReadOnlyList<SlotTemplateDto>>;

/// <summary>FR-SCH-01 · Đọc khuôn slot. Không phân trang — tối đa 5 dòng (BR-10).</summary>
public sealed class ListSlotTemplatesQueryHandler(IApplicationDbContext db)
    : IRequestHandler<ListSlotTemplatesQuery, IReadOnlyList<SlotTemplateDto>>
{
    public async Task<IReadOnlyList<SlotTemplateDto>> Handle(
        ListSlotTemplatesQuery request,
        CancellationToken cancellationToken)
    {
        var templates = await db.DailySlotTemplates
            .AsNoTracking()
            .OrderBy(t => t.SlotNumber)
            .ToListAsync(cancellationToken);

        return templates.Select(t => t.ToDto()).ToList();
    }
}

/// <summary>FR-SCH-02 · Slot của một mốc, theo thứ tự thời gian.</summary>
public sealed record ListTimeSlotsQuery(int RoundId) : IRequest<IReadOnlyList<TimeSlotDto>>;

/// <summary>
/// FR-SCH-02 · Đọc slot của một mốc. Mở cho MỌI người đăng nhập: giảng viên và nhóm cần tập slot
/// này để khai lịch rảnh (FR-SCH-03, FR-SCH-04).
/// </summary>
/// <remarks>Lỗi: NOT_FOUND.</remarks>
public sealed class ListTimeSlotsQueryHandler(IApplicationDbContext db)
    : IRequestHandler<ListTimeSlotsQuery, IReadOnlyList<TimeSlotDto>>
{
    public async Task<IReadOnlyList<TimeSlotDto>> Handle(
        ListTimeSlotsQuery request,
        CancellationToken cancellationToken)
    {
        if (!await db.AssessmentRounds.AnyAsync(r => r.Id == request.RoundId, cancellationToken))
        {
            throw new NotFoundException("mốc đánh giá", request.RoundId);
        }

        return await db.TimeSlots
            .AsNoTracking()
            .Where(s => s.RoundId == request.RoundId)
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
}

/// <summary>FR-SCH-08 · Danh mục phòng.</summary>
/// <param name="IncludeInactive">
/// Mặc định <c>false</c>: màn hình gán phòng chỉ chọn được phòng đang hoạt động. Màn hình quản lý
/// phòng gửi <c>true</c> để thấy cả phòng đã tắt và bật lại được.
/// </param>
public sealed record ListRoomsQuery(bool IncludeInactive = false) : IRequest<IReadOnlyList<RoomDto>>;

/// <summary>FR-SCH-08 · Đọc danh mục phòng.</summary>
public sealed class ListRoomsQueryHandler(IApplicationDbContext db)
    : IRequestHandler<ListRoomsQuery, IReadOnlyList<RoomDto>>
{
    public async Task<IReadOnlyList<RoomDto>> Handle(
        ListRoomsQuery request,
        CancellationToken cancellationToken) =>
        await db.Rooms
            .AsNoTracking()
            .Where(r => request.IncludeInactive || r.IsActive)
            .OrderBy(r => r.Building)
            .ThenBy(r => r.Code)
            .Select(r => new RoomDto
            {
                Id = r.Id,
                Code = r.Code,
                Building = r.Building,
                IsActive = r.IsActive,
            })
            .ToListAsync(cancellationToken);
}
