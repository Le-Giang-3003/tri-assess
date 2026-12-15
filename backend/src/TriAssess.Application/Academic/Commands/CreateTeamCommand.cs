using TriAssess.Application.Common.Options;
using Microsoft.Extensions.Options;
using System.Data;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using TriAssess.Application.Academic.Common;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Common.Errors;
using TriAssess.Domain.Academic;

namespace TriAssess.Application.Academic.Commands;

/// <summary>
/// FR-ACD-03 · PM tạo một nhóm BẰNG TAY — api doc §4.2. Độ ưu tiên <c>Should</c>: đường chính là
/// import (FR-ACD-02), endpoint này cho các trường hợp lẻ mà file không có.
/// </summary>
public sealed record CreateTeamCommand(
    int TermId,
    string ProjectCode,
    string NameEn,
    string? NameVi,
    string? Description,
    IReadOnlyList<TeamMemberInput> Members,
    IReadOnlyList<TeamSupervisorInput> Supervisors) : IRequest<TeamDetailDto>;

/// <summary>Một thành viên nhóm mà người gọi gửi lên.</summary>
/// <param name="StudentId"><c>Students.UserId</c>.</param>
/// <param name="IsLeader">Đúng một người trong nhóm có giá trị <c>true</c> (BR-05).</param>
public sealed record TeamMemberInput(int StudentId, bool IsLeader);

/// <summary>Một GVHD mà người gọi gửi lên.</summary>
/// <param name="LecturerId"><c>Lecturers.UserId</c>.</param>
/// <param name="IsPrimary">Đúng một người là GVHD chính (BR-13).</param>
public sealed record TeamSupervisorInput(int LecturerId, bool IsPrimary);

internal sealed class CreateTeamCommandValidator : AbstractValidator<CreateTeamCommand>
{
    public CreateTeamCommandValidator()
    {
        RuleFor(x => x.ProjectCode)
            .NotEmpty().WithMessage("Mã đề tài là bắt buộc.")
            .MaximumLength(20).WithMessage("Mã đề tài tối đa 20 ký tự.");

        RuleFor(x => x.NameEn)
            .NotEmpty().WithMessage("Tên đề tài (EN) là bắt buộc.")
            .MaximumLength(300).WithMessage("Tên đề tài (EN) tối đa 300 ký tự.");

        RuleFor(x => x.NameVi)
            .MaximumLength(300).WithMessage("Tên đề tài (VI) tối đa 300 ký tự.");

        RuleFor(x => x.Members)
            .NotEmpty().WithMessage("Nhóm phải có ít nhất một thành viên.");

        RuleFor(x => x.Members)
            .Must(members => members.Select(m => m.StudentId).Distinct().Count() == members.Count)
            .When(x => x.Members is { Count: > 0 })
            .WithMessage("Mỗi sinh viên chỉ được gửi một lần.");

        RuleFor(x => x.Supervisors)
            .Must(supervisors => supervisors.Select(s => s.LecturerId).Distinct().Count() == supervisors.Count)
            .When(x => x.Supervisors is { Count: > 0 })
            .WithMessage("Mỗi giảng viên chỉ được gửi một lần.");
    }
}

/// <summary>
/// FR-ACD-03 · Tạo một nhóm kèm thành viên và GVHD, ép đủ ba luật về thành phần: đúng một leader
/// (BR-05), tối đa hai GVHD với đúng một người là chính (BR-13), và một sinh viên chỉ thuộc một
/// nhóm trong kỳ.
/// </summary>
/// <remarks>
/// <para>
/// Quy tắc: BR-05 · BR-06 (hồ sơ chỉ đến từ import) · BR-13.
/// </para>
/// <para>
/// Chạy trong transaction <c>Serializable</c> vì luật <i>"một sinh viên một nhóm mỗi kỳ"</i>
/// KHÔNG ép được bằng unique index: ràng buộc là <c>(TermId, StudentId)</c> mà <c>TermId</c> sống
/// ở <c>Teams</c>. Không có transaction thì hai request tạo hai nhóm chứa cùng một sinh viên sẽ
/// cùng vượt qua lần kiểm (CLAUDE.md §2.5).
/// </para>
/// <para>
/// Lỗi: VALIDATION_FAILED · TEAM_PROJECT_CODE_TAKEN · TEAM_LEADER_REQUIRED ·
/// TEAM_TOO_MANY_SUPERVISORS · TEAM_PRIMARY_SUPERVISOR_REQUIRED · STUDENT_ALREADY_IN_TEAM ·
/// NOT_FOUND · FORBIDDEN_ROLE · CONFLICT.
/// </para>
/// </remarks>
public sealed class CreateTeamCommandHandler(IApplicationDbContext db, IDateTimeProvider clock, IOptions<AcademicOptions> academic)
    : IRequestHandler<CreateTeamCommand, TeamDetailDto>
{
    public async Task<TeamDetailDto> Handle(CreateTeamCommand request, CancellationToken cancellationToken)
    {
        if (!await db.Terms.AnyAsync(t => t.Id == request.TermId, cancellationToken))
        {
            throw new NotFoundException("kỳ học", request.TermId);
        }

        TeamCompositionRules.EnsureExactlyOneLeader(request.Members.Count(m => m.IsLeader));

        TeamCompositionRules.EnsureSupervisorShape(
            request.Supervisors.Count,
            request.Supervisors.Count(s => s.IsPrimary),
                academic.Value.MaxSupervisorsPerTeam);

        await TeamCompositionRules.EnsureStudentsExistAsync(
            db, request.Members.Select(m => m.StudentId).ToList(), cancellationToken);

        await TeamCompositionRules.EnsureLecturersExistAsync(
            db, request.Supervisors.Select(s => s.LecturerId).ToList(), cancellationToken);

        var teamId = await db.ExecuteInTransactionAsync(
            ct => InsertAsync(request, ct),
            IsolationLevel.Serializable,
            cancellationToken);

        return await db.Teams
            .AsNoTracking()
            .Where(t => t.Id == teamId)
            .ProjectToDetail()
            .FirstAsync(cancellationToken);
    }

    /// <remarks>
    /// Operation có thể chạy lại sau deadlock nên nó tự đọc mọi thứ trong thân mình
    /// (CLAUDE.md bẫy #9).
    /// </remarks>
    private async Task<int> InsertAsync(CreateTeamCommand request, CancellationToken cancellationToken)
    {
        var projectCode = request.ProjectCode.Trim().ToUpperInvariant();

        var codeTaken = await db.Teams.AnyAsync(
            t => t.TermId == request.TermId && t.ProjectCode == projectCode, cancellationToken);

        if (codeTaken) throw AcademicErrors.TeamProjectCodeTaken(projectCode);

        await TeamCompositionRules.EnsureStudentsNotInOtherTeamAsync(
            db,
            request.TermId,
            request.Members.Select(m => m.StudentId).ToList(),
            excludeTeamId: null,
            cancellationToken);

        var now = clock.UtcNow;

        var team = new Team
        {
            TermId = request.TermId,
            ProjectCode = projectCode,
            NameEn = request.NameEn.Trim(),
            NameVi = string.IsNullOrWhiteSpace(request.NameVi) ? null : request.NameVi.Trim(),
            Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim(),
            Status = TeamStatuses.Active,
        };

        foreach (var member in request.Members)
        {
            team.Members.Add(new TeamMember
            {
                StudentId = member.StudentId,
                IsLeader = member.IsLeader,
                JoinedAt = now,
            });
        }

        foreach (var supervisor in request.Supervisors)
        {
            team.Supervisors.Add(new TeamSupervisor
            {
                LecturerId = supervisor.LecturerId,
                IsPrimary = supervisor.IsPrimary,
            });
        }

        db.Teams.Add(team);
        await db.SaveChangesAsync(cancellationToken);

        return team.Id;
    }
}
