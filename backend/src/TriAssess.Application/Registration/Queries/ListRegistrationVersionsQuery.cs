using MediatR;
using Microsoft.EntityFrameworkCore;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Common.Errors;
using TriAssess.Application.Registration.Common;

namespace TriAssess.Application.Registration.Queries;

/// <summary>
/// FR-REG-01…05 · Chuỗi phiên bản phiếu đăng ký của một nhóm — api doc §4.3.
/// </summary>
public sealed record ListRegistrationVersionsQuery(int TeamId)
    : IRequest<IReadOnlyList<RegistrationVersionDto>>;

/// <summary>
/// FR-REG-01…05 · Mọi phiên bản của một nhóm, MỚI NHẤT TRƯỚC.
/// </summary>
/// <remarks>
/// <para>Lỗi: FORBIDDEN_ASSIGNMENT · NOT_FOUND.</para>
/// <para>
/// Không phân trang: chuỗi phiên bản của một nhóm là tập có trần tự nhiên — v1.0 cộng vài bản
/// sửa trước khi baseline đóng lại (BR-25). Thêm phân trang vào đây sẽ buộc frontend gọi nhiều
/// lần chỉ để vẽ một dòng thời gian, mà không chặn được gì (cùng cách <c>GET /terms/{id}/imports</c>
/// của FR-ACD-02).
/// </para>
/// </remarks>
public sealed class ListRegistrationVersionsQueryHandler(
    IApplicationDbContext db,
    RegistrationAccess access)
    : IRequestHandler<ListRegistrationVersionsQuery, IReadOnlyList<RegistrationVersionDto>>
{
    public async Task<IReadOnlyList<RegistrationVersionDto>> Handle(
        ListRegistrationVersionsQuery request,
        CancellationToken cancellationToken)
    {
        await access.RequireTeamAsync(request.TeamId, cancellationToken);
        await access.EnsureCanReadAsync(request.TeamId, cancellationToken);

        return await db.RegistrationFormVersions
            .AsNoTracking()
            .Where(v => v.TeamId == request.TeamId)
            .OrderByDescending(v => v.Sequence)
            .ProjectToDto()
            .ToListAsync(cancellationToken);
    }
}

/// <summary>
/// FR-REG-01…05 · Một phiên bản phiếu kèm tính năng và Record of Changes — api doc §4.3.
/// </summary>
public sealed record GetRegistrationVersionQuery(int VersionId)
    : IRequest<RegistrationVersionDetailDto>;

/// <summary>
/// FR-REG-01…05 · Chi tiết một phiên bản.
/// </summary>
/// <remarks>
/// <para>Lỗi: FORBIDDEN_ASSIGNMENT · NOT_FOUND.</para>
/// <para>
/// Phân quyền đọc được áp theo NHÓM của phiên bản, không theo phiên bản: id phiên bản là số tuần
/// tự đoán được (api doc §1.7), nên không kiểm theo nhóm thì ai cũng đọc được phạm vi của nhóm
/// khác bằng cách thử id.
/// </para>
/// </remarks>
public sealed class GetRegistrationVersionQueryHandler(
    IApplicationDbContext db,
    RegistrationAccess access)
    : IRequestHandler<GetRegistrationVersionQuery, RegistrationVersionDetailDto>
{
    public async Task<RegistrationVersionDetailDto> Handle(
        GetRegistrationVersionQuery request,
        CancellationToken cancellationToken)
    {
        var teamId = await db.RegistrationFormVersions
            .AsNoTracking()
            .Where(v => v.Id == request.VersionId)
            .Select(v => (int?)v.TeamId)
            .FirstOrDefaultAsync(cancellationToken)
            ?? throw new NotFoundException("phiên bản phiếu đăng ký", request.VersionId);

        await access.EnsureCanReadAsync(teamId, cancellationToken);

        var version = await db.RegistrationFormVersions
            .AsNoTracking()
            .Include(v => v.Features)
            .Include(v => v.Changes)
            .FirstAsync(v => v.Id == request.VersionId, cancellationToken);

        return version.ToDetailDto();
    }
}
