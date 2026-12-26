using Microsoft.EntityFrameworkCore;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Common.Errors;
using TriAssess.Domain.Evidence;
using TriAssess.Domain.Identity;
using TriAssess.Domain.Scheduling;

namespace TriAssess.Application.Evidence.Common;

/// <summary>
/// Phân quyền ĐỌC của module EVD — <c>BR-24</c>: GVHD thấy bản nháp, thành viên hội đồng **chỉ
/// thấy bộ đã niêm phong**.
/// </summary>
/// <remarks>
/// <para>
/// Tách thành một service vì bốn endpoint đọc của EVD dùng cùng một luật, và vì luật đó có một
/// nhánh rất dễ viết sai: <b>hội đồng bị chặn tới khi bộ minh chứng được niêm phong</b>. Lý do
/// nghiệp vụ là BR-24 cộng BR-19 — hội đồng chấm trên một bộ cố định, nên cho họ xem bản nháp sẽ
/// khiến họ đánh giá một thứ khác với thứ được niêm phong.
/// </para>
/// <para>
/// <b>Khác BR-31.</b> BR-31 che bằng chứng <i>Industry</i> tới <c>JudgmentLockedAt</c>; BR-24 che
/// <i>cả bộ minh chứng</i> tới <c>SealedAt</c>. Hai khoá khác nhau, hai thời điểm khác nhau, và
/// EVD chỉ chịu BR-24.
/// </para>
/// <para>
/// Trả <c>403 FORBIDDEN_ASSIGNMENT</c> chứ không <c>404</c> cho người có liên quan nhưng chưa đến
/// lượt xem: thành viên hội đồng ĐƯỢC PHÉP biết nhóm có bộ minh chứng, chỉ chưa được xem nội dung.
/// Người không liên quan gì thì nhận <c>404</c>.
/// </para>
/// </remarks>
public sealed class EvidenceAccess(
    IApplicationDbContext db,
    ICurrentUser currentUser,
    IAssignmentGuard assignmentGuard)
{
    /// <summary>
    /// Bộ minh chứng của một nhóm ở một mốc, hoặc <c>404</c>. Entity được TRACK để command sửa
    /// được trên chính nó.
    /// </summary>
    public async Task<Submission> RequireSubmissionAsync(
        int roundId,
        int teamId,
        CancellationToken cancellationToken) =>
        await db.Submissions
            .FirstOrDefaultAsync(s => s.RoundId == roundId && s.TeamId == teamId, cancellationToken)
        ?? throw new NotFoundException("bộ minh chứng của nhóm", teamId);

    /// <summary>Bộ minh chứng theo id, hoặc <c>404</c>.</summary>
    public async Task<Submission> RequireSubmissionAsync(
        int submissionId,
        CancellationToken cancellationToken) =>
        await db.Submissions.FirstOrDefaultAsync(s => s.Id == submissionId, cancellationToken)
        ?? throw new NotFoundException("bộ minh chứng", submissionId);

    /// <summary>
    /// Ném lỗi nếu người gọi không được đọc bộ minh chứng này (BR-24).
    /// </summary>
    /// <remarks>
    /// Thứ tự kiểm là thứ tự "rẻ trước": role toàn hệ thống → phân công nhóm → phân công hội
    /// đồng. Nhánh hội đồng truy vấn nặng nhất nên nó ở cuối.
    /// </remarks>
    public async Task EnsureCanReadAsync(Submission submission, CancellationToken cancellationToken)
    {
        var userId = currentUser.RequireUserId();

        // Admin cần nhìn được dữ liệu khi xử lý sự cố. PM KHÔNG có nhánh riêng: SCR-53 và FR-EVD-02
        // không cấp cho họ, nên họ chỉ đọc được bằng phân công như mọi giảng viên.
        if (currentUser.Roles.Contains(RoleNames.Admin)) return;

        // Thành viên nhóm và GVHD thấy CẢ bản nháp — GVHD phải thấy để hướng dẫn (BR-24).
        if (await assignmentGuard.IsTeamMemberAsync(userId, submission.TeamId, cancellationToken)) return;
        if (await assignmentGuard.IsTeamSupervisorAsync(userId, submission.TeamId, cancellationToken)) return;

        var isCouncilMember = await IsCouncilMemberOfTeamRoundAsync(
            userId, submission.TeamId, submission.RoundId, cancellationToken);

        if (!isCouncilMember) throw new NotFoundException("bộ minh chứng", submission.Id);

        // BR-24 · hội đồng CHỈ thấy bộ đã niêm phong.
        if (!submission.IsSealed)
        {
            throw new ForbiddenException(
                ErrorCodes.ForbiddenAssignment,
                "Bộ minh chứng chưa được niêm phong",
                "Thành viên hội đồng chỉ xem được bộ minh chứng sau khi nó được niêm phong tại hạn nộp "
                + "(BR-24). Niêm phong là thứ bảo đảm hội đồng và công cụ nhìn cùng một bộ tài liệu.",
                internalReason:
                $"UserId={userId} là thành viên hội đồng nhưng SubmissionId={submission.Id} còn "
                + $"{submission.Status}");
        }
    }

    /// <summary>
    /// Ném lỗi nếu người gọi không phải LEADER của nhóm — cửa của mọi đường GHI trong EVD (BR-05).
    /// </summary>
    /// <remarks>
    /// 404 trước 403: người gọi không liên quan gì tới nhóm thì không được phép biết nhóm tồn tại
    /// (<c>docs/api/README.md</c> §1.6).
    /// </remarks>
    public async Task<int> EnsureTeamLeaderAsync(int teamId, CancellationToken cancellationToken)
    {
        var userId = currentUser.RequireUserId();

        if (!await db.TeamMembers.AnyAsync(
                m => m.TeamId == teamId && m.StudentId == userId, cancellationToken))
        {
            throw new NotFoundException("nhóm", teamId);
        }

        await assignmentGuard.EnsureTeamLeaderAsync(userId, teamId, cancellationToken);

        return userId;
    }

    /// <summary>
    /// Người này có ở hội đồng chấm nhóm <paramref name="teamId"/> ở mốc
    /// <paramref name="roundId"/> không.
    /// </summary>
    /// <remarks>
    /// JOIN tường minh chứ không <c>SelectMany</c> qua navigation: <c>SelectMany</c> kèm điều kiện
    /// dịch thành SQL APPLY, mà SQLite — provider của cả hai bộ test — không hỗ trợ.
    /// </remarks>
    private Task<bool> IsCouncilMemberOfTeamRoundAsync(
        int userId,
        int teamId,
        int roundId,
        CancellationToken cancellationToken) =>
        db.ReviewSessions
            .Where(s => s.TeamId == teamId
                && s.RoundId == roundId
                && s.Status != ReviewSessionStatuses.Cancelled)
            .Join(
                db.CouncilMembers.Where(m => m.LecturerId == userId),
                session => session.CouncilSlot.CouncilId,
                member => member.CouncilId,
                (_, member) => member.CouncilId)
            .AnyAsync(cancellationToken);
}
