using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using TriAssess.Application.Common.Abstractions;

namespace TriAssess.Application.Academic.Queries;

/// <summary>Minimal directory for PM assignment pickers. Does not expose account administration.</summary>
public sealed record PersonOption(int Id, string FullName, string Email, string Code);

public sealed record FindPeopleQuery(string Q, string Kind) : IRequest<IReadOnlyList<PersonOption>>;

public sealed class FindPeopleQueryValidator : AbstractValidator<FindPeopleQuery>
{
    public FindPeopleQueryValidator()
    {
        RuleFor(x => x.Q).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Kind).Must(x => x is "Student" or "Lecturer");
    }
}

public sealed class FindPeopleQueryHandler(IApplicationDbContext db)
    : IRequestHandler<FindPeopleQuery, IReadOnlyList<PersonOption>>
{
    public async Task<IReadOnlyList<PersonOption>> Handle(FindPeopleQuery request, CancellationToken cancellationToken)
    {
        var q = request.Q.Trim().ToLower();
        var users = db.Users.AsNoTracking().Where(u => u.IsActive);
        users = request.Kind == "Student"
            ? users.Where(u => u.Student != null)
            : users.Where(u => u.Lecturer != null);
        return await users.Where(u => u.FullName.ToLower().Contains(q)
                || u.Email.ToLower().Contains(q)
                || (request.Kind == "Student" && u.Student != null && u.Student.StudentCode.ToLower().Contains(q))
                || (request.Kind == "Lecturer" && u.Lecturer != null && u.Lecturer.LecturerCode.ToLower().Contains(q)))
            .OrderBy(u => u.FullName).ThenBy(u => u.Id).Take(10)
            .Select(u => new PersonOption(u.Id, u.FullName, u.Email,
                request.Kind == "Student" ? u.Student!.StudentCode : u.Lecturer!.LecturerCode))
            .ToListAsync(cancellationToken);
    }
}
