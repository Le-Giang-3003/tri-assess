using MediatR;
using Microsoft.EntityFrameworkCore;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Common.Errors;
using TriAssess.Application.Scheduling.Commands;
using TriAssess.Application.Scheduling.Common;

namespace TriAssess.Application.Scheduling.Queries;

/// <summary>
/// FR-SCH-05 · Chi tiết một lần chạy xếp lịch. Client POLL endpoint này tới khi
/// <c>status</c> khác <c>Running</c> (<c>docs/api/README.md</c> §1.10).
/// </summary>
public sealed record GetScheduleRunQuery(int ScheduleRunId) : IRequest<ScheduleRunDto>;

/// <summary>FR-SCH-05 · Đọc một lần chạy.</summary>
/// <remarks>Lỗi: NOT_FOUND · FORBIDDEN_ROLE.</remarks>
public sealed class GetScheduleRunQueryHandler(IApplicationDbContext db)
    : IRequestHandler<GetScheduleRunQuery, ScheduleRunDto>
{
    public Task<ScheduleRunDto> Handle(GetScheduleRunQuery request, CancellationToken cancellationToken) =>
        ScheduleRunReader.ReadAsync(db, request.ScheduleRunId, cancellationToken);
}

/// <summary>
/// FR-SCH-06 · Các lần chạy của một mốc, mới nhất trước — màn hình SO SÁNH các phương án.
/// </summary>
/// <param name="RunType">Lọc theo pha; <c>null</c> = cả hai pha.</param>
public sealed record ListScheduleRunsQuery(
    int RoundId,
    string? RunType) : IRequest<IReadOnlyList<ScheduleRunDto>>;

/// <summary>
/// FR-SCH-06 · Đọc các lần chạy của một mốc kèm số đếm để so sánh.
/// </summary>
/// <remarks>
/// <para>Lỗi: NOT_FOUND · FORBIDDEN_ROLE.</para>
/// <para>
/// Không phân trang: một mốc có vài lần chạy, và PM cần thấy TẤT CẢ cùng lúc mới so sánh được —
/// phân trang ở đây làm việc chính của màn hình khó hơn mà không tiết kiệm gì.
/// </para>
/// </remarks>
public sealed class ListScheduleRunsQueryHandler(IApplicationDbContext db)
    : IRequestHandler<ListScheduleRunsQuery, IReadOnlyList<ScheduleRunDto>>
{
    public async Task<IReadOnlyList<ScheduleRunDto>> Handle(
        ListScheduleRunsQuery request,
        CancellationToken cancellationToken)
    {
        if (!await db.AssessmentRounds.AnyAsync(r => r.Id == request.RoundId, cancellationToken))
        {
            throw new NotFoundException("mốc đánh giá", request.RoundId);
        }

        var ids = await db.ScheduleRuns
            .Where(r => r.RoundId == request.RoundId
                && (request.RunType == null || r.RunType == request.RunType))
            .OrderByDescending(r => r.StartedAt)
            .ThenByDescending(r => r.Id)
            .Select(r => r.Id)
            .ToListAsync(cancellationToken);

        var result = new List<ScheduleRunDto>(ids.Count);

        foreach (var id in ids)
        {
            result.Add(await ScheduleRunReader.ReadAsync(db, id, cancellationToken));
        }

        return result;
    }
}

/// <summary>FR-SCH-05, FR-SCH-07 · Các hội đồng của một mốc kèm thành viên, slot, phòng và lượt.</summary>
public sealed record ListCouncilsQuery(int RoundId) : IRequest<IReadOnlyList<CouncilDto>>;

/// <summary>FR-SCH-05, FR-SCH-07 · Đọc hội đồng của một mốc — màn hình xếp lịch của PM.</summary>
/// <remarks>Lỗi: NOT_FOUND · FORBIDDEN_ROLE.</remarks>
public sealed class ListCouncilsQueryHandler(IApplicationDbContext db)
    : IRequestHandler<ListCouncilsQuery, IReadOnlyList<CouncilDto>>
{
    public async Task<IReadOnlyList<CouncilDto>> Handle(
        ListCouncilsQuery request,
        CancellationToken cancellationToken)
    {
        if (!await db.AssessmentRounds.AnyAsync(r => r.Id == request.RoundId, cancellationToken))
        {
            throw new NotFoundException("mốc đánh giá", request.RoundId);
        }

        return await SchedulingProjections.LoadCouncilsAsync(db, request.RoundId, cancellationToken);
    }
}

/// <summary>FR-SCH-07 · Chi tiết một hội đồng.</summary>
public sealed record GetCouncilQuery(int CouncilId) : IRequest<CouncilDto>;

/// <summary>FR-SCH-07 · Đọc một hội đồng.</summary>
/// <remarks>Lỗi: NOT_FOUND · FORBIDDEN_ROLE.</remarks>
public sealed class GetCouncilQueryHandler(IApplicationDbContext db)
    : IRequestHandler<GetCouncilQuery, CouncilDto>
{
    public async Task<CouncilDto> Handle(GetCouncilQuery request, CancellationToken cancellationToken)
    {
        var roundId = await db.Councils
            .Where(c => c.Id == request.CouncilId)
            .Select(c => (int?)c.RoundId)
            .FirstOrDefaultAsync(cancellationToken)
            ?? throw new NotFoundException("hội đồng", request.CouncilId);

        var councils = await SchedulingProjections.LoadCouncilsAsync(
            db, roundId, cancellationToken, request.CouncilId);

        return councils.Count > 0
            ? councils[0]
            : throw new NotFoundException("hội đồng", request.CouncilId);
    }
}
