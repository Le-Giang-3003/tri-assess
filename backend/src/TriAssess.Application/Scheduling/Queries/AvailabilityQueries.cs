using MediatR;
using Microsoft.EntityFrameworkCore;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Common.Errors;
using TriAssess.Application.Scheduling.Common;

namespace TriAssess.Application.Scheduling.Queries;

/// <summary>FR-SCH-03 · Lịch rảnh của CHÍNH người gọi ở một mốc.</summary>
/// <remarks>
/// Không nhận <c>lecturerId</c>: lịch rảnh của người khác không phải thứ một giảng viên cần xem,
/// và PM đã thấy toàn bộ qua kết quả xếp lịch. Bỏ tham số đi là cách rẻ nhất để endpoint này không
/// bao giờ rò dữ liệu của người khác.
/// </remarks>
public sealed record GetMyAvailabilityQuery(int RoundId) : IRequest<LecturerAvailabilityDto>;

/// <summary>FR-SCH-03 · Đọc lịch rảnh của người gọi.</summary>
/// <remarks>Lỗi: NOT_FOUND · FORBIDDEN_ROLE.</remarks>
public sealed class GetMyAvailabilityQueryHandler(
    IApplicationDbContext db,
    ICurrentUser currentUser,
    AvailabilityReader reader)
    : IRequestHandler<GetMyAvailabilityQuery, LecturerAvailabilityDto>
{
    public async Task<LecturerAvailabilityDto> Handle(
        GetMyAvailabilityQuery request,
        CancellationToken cancellationToken)
    {
        var round = await db.AssessmentRounds
            .AsNoTracking()
            .FirstOrDefaultAsync(r => r.Id == request.RoundId, cancellationToken)
            ?? throw new NotFoundException("mốc đánh giá", request.RoundId);

        return await reader.ReadForLecturerAsync(round, currentUser.RequireUserId(), cancellationToken);
    }
}

/// <summary>FR-SCH-04 · Lịch rảnh của một nhóm ở một mốc.</summary>
public sealed record GetTeamAvailabilityQuery(int RoundId, int TeamId) : IRequest<TeamAvailabilityDto>;

/// <summary>
/// FR-SCH-04 · Đọc lịch rảnh của một nhóm. Thành viên nhóm, GVHD của nhóm và PM đọc được; người
/// ngoài nhận <c>404</c>.
/// </summary>
/// <remarks>
/// <para>Lỗi: NOT_FOUND · FORBIDDEN_ROLE.</para>
/// <para>
/// Thành viên THƯỜNG cũng đọc được dù chỉ leader ghi được (BR-05): cả nhóm cần biết nhóm đã khai
/// gì để nhắc leader, và việc đó không mở thêm đường ghi nào.
/// </para>
/// </remarks>
public sealed class GetTeamAvailabilityQueryHandler(
    IApplicationDbContext db,
    ICurrentUser currentUser,
    IAssignmentGuard assignmentGuard,
    AvailabilityReader reader)
    : IRequestHandler<GetTeamAvailabilityQuery, TeamAvailabilityDto>
{
    public async Task<TeamAvailabilityDto> Handle(
        GetTeamAvailabilityQuery request,
        CancellationToken cancellationToken)
    {
        var round = await db.AssessmentRounds
            .AsNoTracking()
            .FirstOrDefaultAsync(r => r.Id == request.RoundId, cancellationToken)
            ?? throw new NotFoundException("mốc đánh giá", request.RoundId);

        if (!await db.Teams.AnyAsync(t => t.Id == request.TeamId, cancellationToken))
        {
            throw new NotFoundException("nhóm", request.TeamId);
        }

        var userId = currentUser.RequireUserId();

        // 404 chứ không 403 cho người ngoài: id là số tuần tự đoán được, nên 403 ở đây là rò rỉ
        // sự tồn tại của nhóm (CLAUDE.md §3.5).
        var allowed = currentUser.Roles.Contains(Domain.Identity.RoleNames.ProgramManager)
            || currentUser.Roles.Contains(Domain.Identity.RoleNames.Admin)
            || await assignmentGuard.IsTeamMemberAsync(userId, request.TeamId, cancellationToken)
            || await assignmentGuard.IsTeamSupervisorAsync(userId, request.TeamId, cancellationToken);

        if (!allowed) throw new NotFoundException("nhóm", request.TeamId);

        return await reader.ReadForTeamAsync(round, request.TeamId, cancellationToken);
    }
}
