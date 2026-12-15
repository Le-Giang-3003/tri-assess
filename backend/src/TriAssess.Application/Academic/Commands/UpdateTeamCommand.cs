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
/// FR-ACD-03 · PM sửa một nhóm — api doc §4.2. Chỉ TRƯỚC khi mốc đầu tiên của kỳ mở đăng ký slot.
/// </summary>
/// <remarks>
/// PATCH: <c>null</c> = không đổi. Gửi <paramref name="Members"/> hoặc
/// <paramref name="Supervisors"/> là THAY CẢ TẬP đó, không phải thêm vào tập hiện có — thành phần
/// nhóm phải thoả BR-05 và BR-13 như một tập, nên sửa lẻ sẽ luôn đi qua trạng thái không hợp lệ.
/// </remarks>
public sealed record UpdateTeamCommand(
    int TeamId,
    string? NameEn,
    string? NameVi,
    string? Status,
    IReadOnlyList<TeamMemberInput>? Members,
    IReadOnlyList<TeamSupervisorInput>? Supervisors) : IRequest<TeamDetailDto>;

internal sealed class UpdateTeamCommandValidator : AbstractValidator<UpdateTeamCommand>
{
    public UpdateTeamCommandValidator()
    {
        RuleFor(x => x.NameEn)
            .NotEmpty().MaximumLength(300)
            .When(x => x.NameEn is not null)
            .WithMessage("Tên đề tài (EN) không được rỗng và tối đa 300 ký tự.");

        RuleFor(x => x.NameVi)
            .MaximumLength(300).WithMessage("Tên đề tài (VI) tối đa 300 ký tự.");

        RuleFor(x => x.Status)
            .Must(TeamStatuses.IsValid)
            .When(x => x.Status is not null)
            .WithMessage($"`status` phải là một trong: {string.Join(", ", TeamStatuses.All)}.");

        RuleFor(x => x.Members)
            .NotEmpty().When(x => x.Members is not null)
            .WithMessage("Gửi `members` thì phải có ít nhất một thành viên.");

        RuleFor(x => x.Members!)
            .Must(members => members.Select(m => m.StudentId).Distinct().Count() == members.Count)
            .When(x => x.Members is { Count: > 0 })
            .WithMessage("Mỗi sinh viên chỉ được gửi một lần.");

        RuleFor(x => x.Supervisors!)
            .Must(supervisors => supervisors.Select(s => s.LecturerId).Distinct().Count() == supervisors.Count)
            .When(x => x.Supervisors is { Count: > 0 })
            .WithMessage("Mỗi giảng viên chỉ được gửi một lần.");
    }
}

/// <summary>
/// FR-ACD-03 · Sửa tên, trạng thái và thành phần của một nhóm, sau khi xác nhận kỳ chưa mở đăng
/// ký slot ở mốc nào.
/// </summary>
/// <remarks>
/// <para>Quy tắc: BR-05 · BR-13. Lỗi: VALIDATION_FAILED · TEAM_COMPOSITION_LOCKED ·
/// TEAM_LEADER_REQUIRED · TEAM_TOO_MANY_SUPERVISORS · TEAM_PRIMARY_SUPERVISOR_REQUIRED ·
/// STUDENT_ALREADY_IN_TEAM · NOT_FOUND · FORBIDDEN_ROLE · CONFLICT.</para>
/// <para>
/// Thay tập thành viên được làm bằng cách GỘP theo <c>StudentId</c> chứ không xoá sạch rồi thêm
/// lại: <c>JoinedAt</c> của người không đổi phải giữ nguyên, và xoá-rồi-thêm sinh ra hai dòng
/// <c>AuditLogs</c> cho mỗi người không đổi.
/// </para>
/// <para>
/// Cả hàm chạy trong transaction <c>Serializable</c> — cùng lý do với
/// <see cref="CreateTeamCommandHandler"/>: luật "một sinh viên một nhóm mỗi kỳ" không có ràng
/// buộc database nào ép được.
/// </para>
/// </remarks>
public sealed class UpdateTeamCommandHandler(IApplicationDbContext db, IDateTimeProvider clock, IOptions<AcademicOptions> academic)
    : IRequestHandler<UpdateTeamCommand, TeamDetailDto>
{
    public async Task<TeamDetailDto> Handle(UpdateTeamCommand request, CancellationToken cancellationToken)
    {
        var termId = await db.Teams
            .AsNoTracking()
            .Where(t => t.Id == request.TeamId)
            .Select(t => (int?)t.TermId)
            .FirstOrDefaultAsync(cancellationToken)
            ?? throw new NotFoundException("nhóm", request.TeamId);

        await TeamCompositionRules.EnsureCompositionEditableAsync(db, termId, cancellationToken);

        if (request.Members is not null)
        {
            TeamCompositionRules.EnsureExactlyOneLeader(request.Members.Count(m => m.IsLeader));

            await TeamCompositionRules.EnsureStudentsExistAsync(
                db, request.Members.Select(m => m.StudentId).ToList(), cancellationToken);
        }

        if (request.Supervisors is not null)
        {
            TeamCompositionRules.EnsureSupervisorShape(
                request.Supervisors.Count,
                request.Supervisors.Count(s => s.IsPrimary),
                academic.Value.MaxSupervisorsPerTeam);

            await TeamCompositionRules.EnsureLecturersExistAsync(
                db, request.Supervisors.Select(s => s.LecturerId).ToList(), cancellationToken);
        }

        await db.ExecuteInTransactionAsync(
            ct => ApplyAsync(request, termId, ct),
            IsolationLevel.Serializable,
            cancellationToken);

        return await db.Teams
            .AsNoTracking()
            .Where(t => t.Id == request.TeamId)
            .ProjectToDetail()
            .FirstAsync(cancellationToken);
    }

    private async Task<Unit> ApplyAsync(
        UpdateTeamCommand request,
        int termId,
        CancellationToken cancellationToken)
    {
        var team = await db.Teams
            .Include(t => t.Members)
            .Include(t => t.Supervisors)
            .FirstAsync(t => t.Id == request.TeamId, cancellationToken);

        if (request.NameEn is not null) team.NameEn = request.NameEn.Trim();
        if (request.Status is not null) team.Status = request.Status;

        if (request.NameVi is not null)
        {
            team.NameVi = string.IsNullOrWhiteSpace(request.NameVi) ? null : request.NameVi.Trim();
        }

        if (request.Members is not null)
        {
            await TeamCompositionRules.EnsureStudentsNotInOtherTeamAsync(
                db,
                termId,
                request.Members.Select(m => m.StudentId).ToList(),
                excludeTeamId: team.Id,
                cancellationToken);

            ApplyMembers(team, request.Members);
        }

        if (request.Supervisors is not null)
        {
            ApplySupervisors(team, request.Supervisors);
        }

        await db.SaveChangesAsync(cancellationToken);

        return Unit.Value;
    }

    /// <summary>Gộp tập thành viên theo <c>StudentId</c>: giữ người cũ, thêm người mới, bỏ người không còn.</summary>
    private void ApplyMembers(Team team, IReadOnlyList<TeamMemberInput> inputs)
    {
        var now = clock.UtcNow;

        foreach (var input in inputs)
        {
            var existing = team.Members.FirstOrDefault(m => m.StudentId == input.StudentId);

            if (existing is null)
            {
                team.Members.Add(new TeamMember
                {
                    TeamId = team.Id,
                    StudentId = input.StudentId,
                    IsLeader = input.IsLeader,
                    JoinedAt = now,
                });

                continue;
            }

            existing.IsLeader = input.IsLeader;
        }

        var kept = inputs.Select(m => m.StudentId).ToHashSet();
        db.TeamMembers.RemoveRange(team.Members.Where(m => !kept.Contains(m.StudentId)).ToList());
    }

    /// <summary>Gộp tập GVHD theo <c>LecturerId</c>.</summary>
    private void ApplySupervisors(Team team, IReadOnlyList<TeamSupervisorInput> inputs)
    {
        foreach (var input in inputs)
        {
            var existing = team.Supervisors.FirstOrDefault(s => s.LecturerId == input.LecturerId);

            if (existing is null)
            {
                team.Supervisors.Add(new TeamSupervisor
                {
                    TeamId = team.Id,
                    LecturerId = input.LecturerId,
                    IsPrimary = input.IsPrimary,
                });

                continue;
            }

            existing.IsPrimary = input.IsPrimary;
        }

        var kept = inputs.Select(s => s.LecturerId).ToHashSet();
        db.TeamSupervisors.RemoveRange(team.Supervisors.Where(s => !kept.Contains(s.LecturerId)).ToList());
    }
}

/// <summary>
/// FR-ACD-05 · Leader của nhóm sửa MÔ TẢ ĐỀ TÀI — api doc §4.2. Độ ưu tiên <c>Could</c>.
/// </summary>
public sealed record UpdateTeamDescriptionCommand(int TeamId, string? Description) : IRequest<TeamDetailDto>;

internal sealed class UpdateTeamDescriptionCommandValidator : AbstractValidator<UpdateTeamDescriptionCommand>
{
    public UpdateTeamDescriptionCommandValidator()
    {
        // Không giới hạn độ dài: cột là nvarchar(max) và mô tả đề tài là văn bản dài thật.
        RuleFor(x => x.TeamId).GreaterThan(0);
    }
}

/// <summary>
/// FR-ACD-05 · Đổi mô tả đề tài. Đây là endpoint ĐẦU TIÊN của hệ thống dùng LỚP 2 của NFR-05:
/// đúng role <c>Student</c> là chưa đủ, người gọi phải là LEADER của chính nhóm đó (BR-05).
/// </summary>
/// <remarks>
/// <para>Quy tắc: BR-05. Lỗi: UNAUTHENTICATED · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT · NOT_FOUND.</para>
/// <para>
/// Thứ tự hai lần kiểm ở đây có ý nghĩa và đừng đảo: nhóm KHÔNG tồn tại thì trả <c>404</c>; nhóm
/// tồn tại mà người gọi không phải leader thì trả <c>403 FORBIDDEN_ASSIGNMENT</c>. Id là số tuần
/// tự đoán được (api doc §1.7), nhưng mã đề tài của mọi nhóm trong kỳ không phải thông tin bí mật
/// với sinh viên, nên 403 ở đây không rò rỉ gì — và nó nói đúng vấn đề: "bạn không phải leader".
/// </para>
/// <para>
/// KHÔNG bị khoá theo trạng thái mốc: FR-ACD-05 không có tiêu chí nào về thời điểm, và mô tả đề
/// tài là thứ nhóm làm rõ dần suốt kỳ. Cái bị khoá sau khi đăng ký slot mở là THÀNH PHẦN nhóm
/// (FR-ACD-03), không phải mô tả.
/// </para>
/// </remarks>
public sealed class UpdateTeamDescriptionCommandHandler(
    IApplicationDbContext db,
    ICurrentUser currentUser,
    IAssignmentGuard assignmentGuard)
    : IRequestHandler<UpdateTeamDescriptionCommand, TeamDetailDto>
{
    public async Task<TeamDetailDto> Handle(
        UpdateTeamDescriptionCommand request,
        CancellationToken cancellationToken)
    {
        var userId = currentUser.RequireUserId();

        var team = await db.Teams.FirstOrDefaultAsync(t => t.Id == request.TeamId, cancellationToken)
            ?? throw new NotFoundException("nhóm", request.TeamId);

        await assignmentGuard.EnsureTeamLeaderAsync(userId, team.Id, cancellationToken);

        team.Description = string.IsNullOrWhiteSpace(request.Description)
            ? null
            : request.Description.Trim();

        await db.SaveChangesAsync(cancellationToken);

        return await db.Teams
            .AsNoTracking()
            .Where(t => t.Id == team.Id)
            .ProjectToDetail()
            .FirstAsync(cancellationToken);
    }
}
