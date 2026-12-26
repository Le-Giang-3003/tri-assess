using Microsoft.EntityFrameworkCore;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Common.Errors;
using TriAssess.Domain.Academic;
using TriAssess.Domain.Evidence;
using TriAssess.Domain.Identity;
using TriAssess.Domain.Scheduling;

namespace TriAssess.Application.Observations.Common;

/// <summary>
/// Phân quyền của module OBS — ba cửa tương ứng ba nhóm function, và hai phép kiểm khoá.
/// </summary>
/// <remarks>
/// <para>
/// Phục vụ: FR-OBS-01…11 · Quy tắc: BR-01, BR-05, BR-31, BR-40, NFR-05.
/// </para>
/// <para>
/// <b>OBS có nhiều chủ sở hữu hơn bất kỳ module nào khác</b>, và chúng không suy ra được từ nhau
/// (SRS §3.9 cột Actor):
/// </para>
/// <list type="table">
/// <item>
/// <term>GVHD của nhóm</term>
/// <description>FR-OBS-01 (đánh giá Internal), FR-OBS-03 (điểm OGA) — trụ Internal là của họ.</description>
/// </item>
/// <item>
/// <term>Leader của nhóm</term>
/// <description>FR-OBS-02 (bảng đóng góp) — BR-05: chỉ leader ghi thay cả nhóm.</description>
/// </item>
/// <item>
/// <term>Thành viên hội đồng của LƯỢT</term>
/// <description>
/// FR-OBS-04…07, 10, 11 — và vai cụ thể còn quyết định ai mở/khoá/đóng buổi (FR-OBS-10) và ai sửa
/// được dòng biên bản của người khác (FR-OBS-11). Vì vậy guard trả về VAI, không trả <c>bool</c>.
/// </description>
/// </item>
/// </list>
/// <para>
/// <b>Niêm phong là một cửa RIÊNG, không phải một phần của phân quyền</b> (BR-40): GVHD vẫn đúng
/// người, chỉ là dữ liệu đã đóng. Vì vậy nó trả <c>423 OBSERVATION_SEALED</c> chứ không phải
/// <c>403</c> — frontend hiện "đã khoá" thay vì "bạn không có quyền".
/// </para>
/// </remarks>
public sealed class ObservationAccess(
    IApplicationDbContext db,
    ICurrentUser currentUser,
    IAssignmentGuard assignmentGuard)
{
    /// <summary>Mốc theo id, hoặc <c>404</c>.</summary>
    public async Task<AssessmentRound> RequireRoundAsync(int roundId, CancellationToken cancellationToken) =>
        await db.AssessmentRounds.FirstOrDefaultAsync(r => r.Id == roundId, cancellationToken)
        ?? throw new NotFoundException("mốc", roundId);

    /// <summary>Lượt review theo id, hoặc <c>404</c>. Entity được TRACK để command sửa trên nó.</summary>
    public async Task<ReviewSession> RequireSessionAsync(
        int reviewSessionId,
        CancellationToken cancellationToken) =>
        await db.ReviewSessions.FirstOrDefaultAsync(s => s.Id == reviewSessionId, cancellationToken)
        ?? throw new NotFoundException("lượt review", reviewSessionId);

    /// <summary>
    /// Ném lỗi nếu người gọi không phải GVHD của nhóm — cửa của FR-OBS-01 và FR-OBS-03.
    /// </summary>
    /// <remarks>
    /// 404 trước 403: người gọi không liên quan gì tới nhóm thì không được phép biết nhóm tồn tại
    /// (<c>docs/api/README.md</c> §1.6). Người có liên quan nhưng sai vai nhận <c>403</c>.
    /// </remarks>
    public async Task<int> EnsureTeamSupervisorAsync(int teamId, CancellationToken cancellationToken)
    {
        var userId = currentUser.RequireUserId();

        if (!await db.Teams.AnyAsync(t => t.Id == teamId, cancellationToken))
        {
            throw new NotFoundException("nhóm", teamId);
        }

        await assignmentGuard.EnsureTeamSupervisorAsync(userId, teamId, cancellationToken);

        return userId;
    }

    /// <summary>
    /// Ném lỗi nếu người gọi không phải LEADER của nhóm — cửa của FR-OBS-02 (BR-05).
    /// </summary>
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
    /// Ném lỗi nếu người gọi không ở hội đồng của lượt; nếu có thì trả về VAI của họ — cửa của
    /// FR-OBS-04…07, 10, 11.
    /// </summary>
    /// <remarks>
    /// Trả vai chứ không <c>bool</c> vì ba function sau đó hỏi <i>"ở vai nào"</i>:
    /// FR-OBS-10 (chỉ Chair mở/khoá/đóng ở mốc có vai Chair), FR-OBS-11 (Chair và Secretary sửa
    /// được mọi dòng biên bản), và dấu vết <c>actedByCouncilRole</c> của response.
    /// </remarks>
    public async Task<(int UserId, string CouncilRole)> EnsureCouncilMemberAsync(
        int reviewSessionId,
        CancellationToken cancellationToken)
    {
        var userId = currentUser.RequireUserId();

        var role = await assignmentGuard.EnsureCouncilMemberOfSessionAsync(
            userId, reviewSessionId, cancellationToken);

        return (userId, role);
    }

    /// <summary>
    /// Ai được ĐỌC dữ liệu ghi nhận của một nhóm ở một mốc: thành viên nhóm, GVHD, thành viên hội
    /// đồng của lượt, Admin — và PM chỉ khi nơi gọi mở rõ ràng.
    /// </summary>
    /// <remarks>
    /// Rộng hơn đường ghi có chủ ý — sinh viên phải đọc được bảng đóng góp và điều kiện cá nhân
    /// (FR-OBS-09). Đánh giá Internal, bảng điểm OGA và hồ sơ minh chứng thì KHÔNG: controller chặn
    /// sinh viên ở lớp 1 (SCR-35, SCR-41). Và <b>đọc KHÔNG mở bằng chứng Industry</b>: cửa đó là
    /// <see cref="EnsureIndustryVisible"/> và nó theo BR-31.
    /// </remarks>
    /// <param name="allowProgramManager">
    /// <c>true</c> chỉ ở bảng đóng góp (SCR-34, SCR-51). Mặc định đóng: SCR-35, SCR-41 và các tab của
    /// SCR-42 không cấp cho PM, nên họ chỉ đọc được khi chính họ hướng dẫn nhóm hoặc ngồi hội đồng.
    /// </param>
    public async Task EnsureCanReadTeamRecordsAsync(
        int teamId,
        int roundId,
        CancellationToken cancellationToken,
        bool allowProgramManager = false)
    {
        var userId = currentUser.RequireUserId();

        if (currentUser.Roles.Contains(RoleNames.Admin)
            || (allowProgramManager && currentUser.Roles.Contains(RoleNames.ProgramManager)))
        {
            return;
        }

        if (await assignmentGuard.IsTeamMemberAsync(userId, teamId, cancellationToken)) return;
        if (await assignmentGuard.IsTeamSupervisorAsync(userId, teamId, cancellationToken)) return;

        // JOIN tường minh chứ không SelectMany qua navigation: SelectMany kèm điều kiện dịch thành
        // SQL APPLY, mà SQLite — provider của cả hai bộ test — không hỗ trợ.
        var isCouncilMember = await db.ReviewSessions
            .Where(s => s.TeamId == teamId
                && s.RoundId == roundId
                && s.Status != ReviewSessionStatuses.Cancelled)
            .Join(
                db.CouncilMembers.Where(m => m.LecturerId == userId),
                session => session.CouncilSlot.CouncilId,
                member => member.CouncilId,
                (_, member) => member.CouncilId)
            .AnyAsync(cancellationToken);

        if (!isCouncilMember) throw new NotFoundException("nhóm", teamId);
    }

    /// <summary>
    /// Bộ minh chứng của một nhóm ở một mốc, hoặc <c>null</c> khi chưa có (chưa xếp lịch).
    /// </summary>
    /// <remarks>
    /// Trả <c>null</c> thay vì <c>404</c>: FR-OBS-01 cho GVHD ghi đánh giá Internal từ TRƯỚC khi
    /// có lịch, nên "chưa có bộ minh chứng" là một trạng thái hợp lệ — và cũng là trạng thái mà
    /// BR-40 chưa áp.
    /// </remarks>
    public async Task<Submission?> FindSubmissionAsync(
        int teamId,
        int roundId,
        CancellationToken cancellationToken) =>
        await db.Submissions
            .AsNoTracking()
            .Where(s => s.TeamId == teamId && s.RoundId == roundId)
            .FirstOrDefaultAsync(cancellationToken);

    /// <summary>
    /// BR-40 · Ném <c>423 OBSERVATION_SEALED</c> nếu bộ minh chứng của nhóm đã niêm phong.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>Đây là một trong ba khoá của hệ thống</b> (SRS §5.5.6), và nó bảo vệ cùng một điều với
    /// BR-31 từ phía đối diện: BR-31 không cho hội đồng thấy trụ Industry trước khi họ ghi, BR-40
    /// không cho GVHD sửa trụ Internal sau khi niêm phong. Bỏ một trong hai thì ba nguồn không
    /// còn độc lập, và cả mô hình ba trụ mất ý nghĩa.
    /// </para>
    /// <para>
    /// Áp cho FR-OBS-01 (đánh giá Internal) và FR-OBS-02 (bảng đóng góp — nó là lời khai của trụ
    /// Internal). KHÔNG áp cho FR-OBS-03: điểm OGA có khoá RIÊNG theo buổi hội đồng (SRS §5.4 #9),
    /// và hai khoá đó xảy ra ở hai thời điểm khác nhau.
    /// </para>
    /// </remarks>
    public static void EnsureNotSealed(Submission? submission)
    {
        if (submission is { Status: SubmissionStatuses.Sealed, SealedAt: { } sealedAt })
        {
            throw ObservationErrors.ObservationSealed(sealedAt);
        }
    }

    /// <summary>
    /// BR-31 · Ném <c>403 FORBIDDEN_BEFORE_JUDGMENT_LOCK</c> nếu người gọi là thành viên hội đồng
    /// và lượt chưa khoá đánh giá.
    /// </summary>
    /// <remarks>
    /// Nhận <paramref name="isCouncilMember"/> thay vì tự tra, vì người gọi đã biết — và vì cùng
    /// một endpoint phục vụ cả GVHD (KHÔNG chịu BR-31, vì trụ Internal của họ đã đóng ở niêm
    /// phong theo BR-40) lẫn hội đồng (chịu).
    /// </remarks>
    public static void EnsureIndustryVisible(ReviewSession session, bool isCouncilMember)
    {
        if (isCouncilMember && !session.IsJudgmentLocked)
        {
            throw ObservationErrors.ForbiddenBeforeJudgmentLock(session.Id);
        }
    }

    /// <summary>
    /// Vai hội đồng của người gọi ở lượt này, hoặc <c>null</c> nếu họ không ở hội đồng đó.
    /// </summary>
    /// <remarks>
    /// Dùng ở các endpoint ĐỌC phục vụ nhiều nhóm người: kết quả quyết định bằng chứng Industry có
    /// được trả hay bị che (BR-31), chứ không quyết định có được đọc hay không.
    /// </remarks>
    public Task<string?> FindCouncilRoleAsync(int reviewSessionId, CancellationToken cancellationToken) =>
        assignmentGuard.GetCouncilRoleForSessionAsync(
            currentUser.RequireUserId(), reviewSessionId, cancellationToken);

    /// <summary>
    /// FR-OBS-10 · Ở mốc có vai <c>Chair</c>, CHỈ Chair mở, khoá và đóng buổi; ở Review 1, Review 2
    /// và Council 1.1 thì thành viên hội đồng nào cũng được.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Quyết định dựa trên <c>RoundCouncilRoles</c> của mốc, KHÔNG dựa trên loại mốc: thành phần
    /// hội đồng là dữ liệu PM cấu hình (NFR-21), nên kỳ nào đổi thành phần thì PM sửa dữ liệu,
    /// không ai phải sửa code.
    /// </para>
    /// <para>
    /// Hệ quả đúng như đặc tả: mốc nào khai có vai <c>Chair</c> thì chỉ Chair điều khiển buổi; mốc
    /// nào không khai thì mọi thành viên đều được, và hành động được quy cho chính người đó.
    /// </para>
    /// </remarks>
    public async Task EnsureCanControlSessionAsync(
        int roundId,
        string councilRole,
        CancellationToken cancellationToken)
    {
        var hasChairRole = await db.RoundCouncilRoles
            .AnyAsync(r => r.RoundId == roundId && r.CouncilRole == CouncilRoles.Chair, cancellationToken);

        if (!hasChairRole || councilRole == CouncilRoles.Chair) return;

        throw new ForbiddenException(
            ErrorCodes.ForbiddenAssignment,
            "Chỉ Chủ tịch hội đồng điều khiển buổi này",
            "Mốc này có vai Chủ tịch, nên chỉ Chủ tịch mở, khoá đánh giá và đóng buổi "
            + "(FR-OBS-10). Ở mốc không có Chủ tịch (Review 1, Review 2, Council 1.1) thì thành viên "
            + "hội đồng nào cũng làm được.",
            internalReason: $"CouncilRole={councilRole} ở RoundId={roundId} có vai Chair");
    }
}
