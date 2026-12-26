using System.Data;
using MediatR;
using Microsoft.EntityFrameworkCore;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Common.Errors;
using TriAssess.Application.Registration.Common;
using TriAssess.Domain.Registration;

namespace TriAssess.Application.Registration.Commands;

/// <summary>
/// FR-REG-05 · GVHD chốt một phiên bản đã duyệt làm BASELINE — api doc §4.3.
/// </summary>
public sealed record SetRegistrationBaselineCommand(int VersionId) : IRequest<RegistrationVersionDto>;

/// <summary>
/// FR-REG-05 · Đánh dấu phiên bản là <c>Baseline</c> sau khi kiểm bốn điều kiện: bản đã
/// <c>Approved</c>, bản có ít nhất một tính năng, kỳ đã đặt hạn chốt, và thời điểm hiện tại còn
/// TRƯỚC hạn đó. Rồi thông báo cho nhóm.
/// </summary>
/// <remarks>
/// <para>Quy tắc: BR-01 · BR-25 (mỗi nhóm một baseline, chốt trước hạn của kỳ).
/// Lỗi: REGISTRATION_VERSION_NOT_APPROVED · REGISTRATION_FEATURES_REQUIRED · BASELINE_DEADLINE_NOT_SET ·
/// BASELINE_DEADLINE_PASSED · REGISTRATION_BASELINE_EXISTS · FORBIDDEN_ROLE ·
/// FORBIDDEN_ASSIGNMENT · NOT_FOUND · CONFLICT.</para>
/// <para>
/// <b>Kỳ chưa đặt hạn thì TỪ CHỐI, không mặc định cho qua.</b> <c>Terms.BaselineDeadline</c> là
/// <c>null</c> được, và khi nó <c>null</c> thì FR-REG-05 không có mốc nào để so. Coi như "không
/// có hạn nên lúc nào cũng được" là bỏ hẳn một nửa của BR-25; vì vậy mã lỗi riêng
/// <c>BASELINE_DEADLINE_NOT_SET</c> nói rõ việc cần làm là PM đặt hạn.
/// </para>
/// <para>
/// <b>Transaction <c>Serializable</c></b> vì "mỗi nhóm một baseline" là <i>kiểm rồi ghi</i>: BR-13
/// cho phép mỗi nhóm hai GVHD, nên hai người có thể chốt hai phiên bản khác nhau cùng lúc. Unique
/// index có điều kiện đỡ phía sau, nên kể cả khi cả hai lọt qua lần kiểm thì database vẫn chặn
/// một bên — và bên đó nhận <c>409</c> (CLAUDE.md §2.5).
/// </para>
/// <para>
/// <b>Thông báo gửi SAU khi commit</b> — ACID tradeoff, xem ghi chú trong thân hàm.
/// </para>
/// </remarks>
public sealed class SetRegistrationBaselineCommandHandler(
    IApplicationDbContext db,
    ICurrentUser currentUser,
    IAssignmentGuard assignmentGuard,
    IEmailSender emailSender,
    IDateTimeProvider clock)
    : IRequestHandler<SetRegistrationBaselineCommand, RegistrationVersionDto>
{
    public async Task<RegistrationVersionDto> Handle(
        SetRegistrationBaselineCommand request,
        CancellationToken cancellationToken)
    {
        var userId = currentUser.RequireUserId();

        var teamId = await db.RegistrationFormVersions
            .AsNoTracking()
            .Where(v => v.Id == request.VersionId)
            .Select(v => (int?)v.TeamId)
            .FirstOrDefaultAsync(cancellationToken)
            ?? throw new NotFoundException("phiên bản phiếu đăng ký", request.VersionId);

        await assignmentGuard.EnsureTeamSupervisorAsync(userId, teamId, cancellationToken);

        await db.ExecuteInTransactionAsync(
            ct => SetBaselineAsync(request.VersionId, teamId, ct),
            IsolationLevel.Serializable,
            cancellationToken);

        var version = await db.RequireVersionAsync(request.VersionId, cancellationToken);

        // ACID tradeoff: thông báo gửi SAU khi transaction đã commit — đổi lấy việc không giữ khoá
        // dòng trong lúc chờ dịch vụ email, và việc một lần gửi thất bại không làm mất lần chốt
        // baseline (CLAUDE.md §2.5: không gọi dịch vụ ngoài trong transaction đang giữ khoá).
        // Hệ quả: baseline có thể đã chốt mà nhóm chưa nhận thư. Chấp nhận được vì trạng thái
        // baseline hiện ngay trên màn hình của nhóm (GET /teams/{id}/registration-versions), nên
        // thư là kênh phụ; và gửi lại được bằng cách đọc lại dữ liệu, không cần bù gì.
        await NotifyTeamAsync(teamId, version.VersionLabel, cancellationToken);

        return version.ToDetailDto().Version;
    }

    /// <remarks>
    /// Operation có thể được CHẠY LẠI sau deadlock với change tracker đã xoá sạch, nên nó tự đọc
    /// trong thân mình phiên bản nó sửa (CLAUDE.md bẫy #9).
    /// </remarks>
    private async Task<Unit> SetBaselineAsync(
        int versionId,
        int teamId,
        CancellationToken cancellationToken)
    {
        var version = await db.RegistrationFormVersions
            .FirstAsync(v => v.Id == versionId, cancellationToken);

        if (version.Status != RegistrationVersionStatuses.Approved)
        {
            throw RegistrationErrors.VersionNotApproved(version.Status);
        }

        await db.EnsureNoBaselineAsync(teamId, cancellationToken);

        // v1.0 vào thẳng Approved mà thường chưa có tính năng nào (FR-REG-01).
        if (!await db.RegisteredFeatures.AnyAsync(f => f.FormVersionId == versionId, cancellationToken))
        {
            throw RegistrationErrors.FeaturesRequired(version.VersionLabel);
        }

        var term = await db.Teams
            .Where(t => t.Id == teamId)
            .Select(t => new { t.Term.Code, t.Term.BaselineDeadline })
            .FirstAsync(cancellationToken);

        if (term.BaselineDeadline is null)
        {
            throw RegistrationErrors.BaselineDeadlineNotSet(term.Code);
        }

        var now = clock.UtcNow;

        if (now > term.BaselineDeadline.Value)
        {
            throw RegistrationErrors.BaselineDeadlinePassed(term.BaselineDeadline.Value);
        }

        version.Status = RegistrationVersionStatuses.Baseline;
        version.BaselineAt = now;

        await db.SaveChangesAsync(cancellationToken);

        return Unit.Value;
    }

    /// <summary>
    /// FR-REG-05 · Thông báo cho MỌI thành viên nhóm, không chỉ leader: từ lúc này phạm vi của
    /// nhóm đóng lại (BR-25), và đó là thông tin cả nhóm cần.
    /// </summary>
    private async Task NotifyTeamAsync(
        int teamId,
        string versionLabel,
        CancellationToken cancellationToken)
    {
        var team = await db.Teams
            .AsNoTracking()
            .Where(t => t.Id == teamId)
            .Select(t => new
            {
                t.ProjectCode,
                Members = t.Members
                    .Select(m => new { m.Student.User.Email, m.Student.User.FullName })
                    .ToList(),
            })
            .FirstAsync(cancellationToken);

        foreach (var member in team.Members)
        {
            await emailSender.SendRegistrationBaselineSetAsync(
                member.Email, member.FullName, team.ProjectCode, versionLabel, cancellationToken);
        }
    }
}
