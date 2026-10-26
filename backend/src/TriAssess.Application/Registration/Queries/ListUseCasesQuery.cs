using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Registration.Common;
using TriAssess.Domain.Registration;

namespace TriAssess.Application.Registration.Queries;

/// <summary>
/// FR-REG-06 · Sổ use case của một nhóm — api doc §4.3.
/// </summary>
/// <param name="TeamStatus">Lọc theo trạng thái nhóm khai; <c>null</c> = không lọc.</param>
/// <param name="IncludeDropped">
/// <c>false</c> (mặc định) thì loại use case đã bị bỏ. Chúng không bao giờ bị xoá (FR-REG-06) nên
/// màn hình làm việc hằng ngày cần che chúng đi, còn hồ sơ minh chứng thì cần thấy.
/// </param>
public sealed record ListUseCasesQuery(
    int TeamId,
    string? TeamStatus,
    bool IncludeDropped = false) : IRequest<IReadOnlyList<UseCaseDto>>;

internal sealed class ListUseCasesQueryValidator : AbstractValidator<ListUseCasesQuery>
{
    public ListUseCasesQueryValidator()
    {
        RuleFor(x => x.TeamStatus)
            .Must(UseCaseTeamStatuses.IsValid)
            .When(x => x.TeamStatus is not null)
            .WithMessage($"`teamStatus` phải là một trong: {string.Join(", ", UseCaseTeamStatuses.All)}.");
    }
}

/// <summary>
/// FR-REG-06 · Danh sách use case của nhóm, sắp theo mã, kèm ba cờ của BR-33.
/// </summary>
/// <remarks>
/// <para>Lỗi: VALIDATION_FAILED · FORBIDDEN_ASSIGNMENT · NOT_FOUND.</para>
/// <para>
/// Lọc <c>teamStatus = Dropped</c> tường minh thì <c>includeDropped</c> không còn ý nghĩa và bị
/// bỏ qua — nếu không, một lần gọi hợp lý sẽ luôn trả rỗng.
/// </para>
/// </remarks>
public sealed class ListUseCasesQueryHandler(IApplicationDbContext db, RegistrationAccess access)
    : IRequestHandler<ListUseCasesQuery, IReadOnlyList<UseCaseDto>>
{
    public async Task<IReadOnlyList<UseCaseDto>> Handle(
        ListUseCasesQuery request,
        CancellationToken cancellationToken)
    {
        await access.RequireTeamAsync(request.TeamId, cancellationToken);
        await access.EnsureCanReadAsync(request.TeamId, cancellationToken);

        var query = db.UseCases
            .AsNoTracking()
            .Include(u => u.Feature)
            .Include(u => u.WorkflowLinks)
            .Where(u => u.TeamId == request.TeamId);

        if (request.TeamStatus is not null)
        {
            query = query.Where(u => u.TeamStatus == request.TeamStatus);
        }
        else if (!request.IncludeDropped)
        {
            query = query.Where(u => u.TeamStatus != UseCaseTeamStatuses.Dropped);
        }

        var useCases = await query
            .OrderBy(u => u.Code)
            .ToListAsync(cancellationToken);

        return useCases.Select(RegistrationProjections.ToDto).ToList();
    }
}
