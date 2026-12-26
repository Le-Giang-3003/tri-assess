using Microsoft.EntityFrameworkCore;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Common.Errors;
using TriAssess.Domain.Academic;
using TriAssess.Domain.Identity;
using TriAssess.Domain.Scheduling;
using TriAssess.Domain.Triangulation;

namespace TriAssess.Application.Triangulation.Common;

/// <summary>
/// Phân quyền của module TRI — <b>bốn nhóm chủ sở hữu, và một cột Industry bị che</b>.
/// </summary>
/// <remarks>
/// <para>
/// Phục vụ: FR-TRI-03…14 · Quy tắc: BR-23 (sinh viên không thấy gì trước <c>Published</c>) ·
/// BR-31 (cột Industry che tới khi khoá đánh giá) · NFR-05.
/// </para>
/// <para>
/// <b>TRI có nhiều người đọc hơn người ghi, và ranh giới đó là nơi dễ sai nhất:</b>
/// </para>
/// <list type="table">
/// <item>
/// <term>Thành viên hội đồng của lượt</term>
/// <description>Ghi: chốt xung đột, soạn quyết định, ký, công bố, chấm điểm (FR-TRI-04, 06…09, 13).</description>
/// </item>
/// <item>
/// <term>GVHD của nhóm</term>
/// <description>ĐỌC ma trận và quyết định; GHI chỉ ở việc xác minh mục cần xử lý tại Review 1/2
/// (FR-TRI-12).</description>
/// </item>
/// <item>
/// <term>Leader của nhóm</term>
/// <description>Ghi đúng một thứ: trả lời mục cần xử lý (FR-TRI-11).</description>
/// </item>
/// <item>
/// <term>Program Manager</term>
/// <description>ĐỌC ma trận và quyết định, trừ trụ Internal của nhóm họ không phụ trách; GHI chỉ ở
/// việc chuyển hạng mục sang Council 2 (FR-TRI-14).</description>
/// </item>
/// </list>
/// <para>
/// <b>Cột Industry bị che KHÔNG phải một lần kiểm phân quyền</b> mà là một tham số của phép đọc:
/// endpoint vẫn trả về dữ liệu, chỉ là trụ Industry bị bỏ khỏi từng ô (FR-TRI-03). Vì vậy
/// <see cref="ResolveReaderAsync"/> trả về <i>người đọc là ai</i> thay vì ném — ném ở đây sẽ làm
/// hội đồng không xem được gì cả trước khi khoá, trong khi họ phải xem được hai trụ kia để ghi
/// đánh giá của mình.
/// </para>
/// </remarks>
public sealed class TriangulationAccess(
    IApplicationDbContext db,
    ICurrentUser currentUser,
    IAssignmentGuard assignmentGuard)
{
    /// <summary><c>Users.Id</c> của người gọi, hoặc ném <c>UNAUTHENTICATED</c>.</summary>
    public int CurrentUserId => currentUser.RequireUserId();

    /// <summary>Lượt review theo id, hoặc <c>404</c>.</summary>
    public async Task<ReviewSession> RequireSessionAsync(
        int reviewSessionId,
        CancellationToken cancellationToken) =>
        await db.ReviewSessions
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.Id == reviewSessionId, cancellationToken)
        ?? throw new NotFoundException("lượt review", reviewSessionId);

    /// <summary>Mốc theo id, hoặc <c>404</c>.</summary>
    public async Task<AssessmentRound> RequireRoundAsync(
        int roundId,
        CancellationToken cancellationToken) =>
        await db.AssessmentRounds
            .AsNoTracking()
            .FirstOrDefaultAsync(r => r.Id == roundId, cancellationToken)
        ?? throw new NotFoundException("mốc", roundId);

    /// <summary>
    /// Quyết định theo id, ĐÃ TRACK để command sửa trên nó, hoặc <c>404</c>.
    /// </summary>
    public async Task<MilestoneDecision> RequireDecisionAsync(
        int decisionId,
        CancellationToken cancellationToken) =>
        await db.MilestoneDecisions.FirstOrDefaultAsync(d => d.Id == decisionId, cancellationToken)
        ?? throw new NotFoundException("quyết định", decisionId);

    /// <summary>
    /// Ném lỗi nếu người gọi không ở hội đồng của lượt; nếu có thì trả về VAI — cửa GHI của
    /// FR-TRI-04, 06…09, 13.
    /// </summary>
    /// <remarks>
    /// Trả vai chứ không <c>bool</c> vì hai function sau đó hỏi <i>ở vai nào</i>: FR-TRI-13 (Chair
    /// thấy cả ma trận điểm, thành viên khác chỉ thấy điểm của mình) và dấu vết
    /// <c>councilRole</c> trên từng chữ ký (FR-TRI-08).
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
    /// Ai được ĐỌC quyết định của một nhóm ở một mốc, và với tư cách gì.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Rộng hơn đường ghi có chủ ý (FR-TRI-03 cột Actor: <c>SUP</c>, <c>CNC</c>, <c>PM</c>), cộng
    /// <b>sinh viên của nhóm</b> — nhưng sinh viên chỉ đọc được sau khi quyết định <c>Published</c>
    /// (BR-23), và việc đó do <see cref="TriangulationReader.CanSeePublishedOnly"/> quyết định ở
    /// từng endpoint, không ở đây.
    /// </para>
    /// <para>
    /// <c>404</c> cho người không liên quan gì tới nhóm: id là số tuần tự, đoán được
    /// (CLAUDE.md §3.5).
    /// </para>
    /// </remarks>
    public async Task<TriangulationReader> ResolveReaderAsync(
        int teamId,
        int roundId,
        CancellationToken cancellationToken)
    {
        var userId = currentUser.RequireUserId();

        var session = await FindCouncilSessionAsync(userId, teamId, roundId, cancellationToken);

        if (currentUser.Roles.Contains(RoleNames.ProgramManager)
            || currentUser.Roles.Contains(RoleNames.Admin))
        {
            // PM và Admin chỉ chịu BR-31 khi chính họ ngồi hội đồng của lượt: khi đó họ có ghi đánh
            // giá, nên thấy trụ Industry trước khi khoá là mất tính độc lập của ba nguồn.
            return new TriangulationReader(
                userId,
                IsProgramManager: true,
                false,
                false,
                session?.CouncilRole,
                session?.SessionId,
                session?.JudgmentLockedAt)
            {
                InternalMasked = session is null
                    && !currentUser.Roles.Contains(RoleNames.Admin)
                    && !await assignmentGuard.IsTeamSupervisorAsync(userId, teamId, cancellationToken),
            };
        }

        if (await assignmentGuard.IsTeamSupervisorAsync(userId, teamId, cancellationToken))
        {
            // GVHD cũng không chịu BR-31 — trụ Internal của họ đã đóng ở niêm phong (BR-40).
            return new TriangulationReader(userId, false, IsSupervisor: true, false, null, null, null);
        }

        if (session is not null)
        {
            return new TriangulationReader(
                userId,
                false,
                false,
                false,
                session.CouncilRole,
                session.SessionId,
                session.JudgmentLockedAt);
        }

        if (await assignmentGuard.IsTeamMemberAsync(userId, teamId, cancellationToken))
        {
            return new TriangulationReader(userId, false, false, IsTeamMember: true, null, null, null);
        }

        throw new NotFoundException("nhóm", teamId);
    }

    /// <summary>
    /// Như <see cref="ResolveReaderAsync"/> nhưng ĐÓNG với sinh viên — cửa của ma trận và kết quả
    /// nhận định (FR-TRI-02, FR-TRI-03).
    /// </summary>
    /// <remarks>
    /// Hai thứ đó mang đánh giá của GVHD và điểm OGA của cả nhóm, và SCR-42 không cấp cho sinh viên;
    /// kết quả của họ là <c>GET /me/results</c> sau khi công bố (BR-23).
    /// </remarks>
    public async Task<TriangulationReader> ResolveMatrixReaderAsync(
        int teamId,
        int roundId,
        CancellationToken cancellationToken)
    {
        var reader = await ResolveReaderAsync(teamId, roundId, cancellationToken);

        return !reader.IsTeamMember
            ? reader
            : throw new ForbiddenException(
                ErrorCodes.ForbiddenAssignment,
                "Sinh viên không xem được ma trận đối chiếu",
                "Kết quả của bạn có ở màn Kết quả sau khi quyết định được công bố (BR-23).",
                internalReason: $"UserId={reader.UserId} là thành viên của TeamId={teamId}");
    }

    /// <summary>
    /// Ném lỗi nếu người gọi không phải GVHD của nhóm — cửa của FR-TRI-12 ở Review 1 và Review 2.
    /// </summary>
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
    /// Ném lỗi nếu người gọi không phải LEADER của nhóm — cửa của FR-TRI-11 (BR-05).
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
    /// FR-TRI-12 · Ai xác minh được một trả lời: thành viên hội đồng của lượt, hoặc GVHD của nhóm
    /// ở mốc Review 1 và Review 2.
    /// </summary>
    /// <remarks>
    /// ⚠ SRS §5.4 #10 còn mở: <i>ai xác nhận khi phản biện không còn</i>. Hiện thực theo FR-TRI-12
    /// nguyên văn — ở mốc ràng buộc chỉ hội đồng, ở Review 1/2 thì GVHD cũng được. Khi GVHD chốt
    /// thì chỉ hàm này đổi, mã lỗi và hợp đồng API giữ nguyên.
    /// </remarks>
    public async Task<int> EnsureCanVerifyActionItemAsync(
        int teamId,
        int roundId,
        string outcomeMode,
        CancellationToken cancellationToken)
    {
        var userId = currentUser.RequireUserId();

        var session = await FindCouncilSessionAsync(userId, teamId, roundId, cancellationToken);
        if (session is not null) return userId;

        // Mốc không ra kết luận (Review 1, Review 2) thì GVHD cũng xác minh được.
        if (outcomeMode == OutcomeModes.None
            && await assignmentGuard.IsTeamSupervisorAsync(userId, teamId, cancellationToken))
        {
            return userId;
        }

        throw new ForbiddenException(
            ErrorCodes.ForbiddenAssignment,
            "Không được xác minh mục này",
            "Xác minh một trả lời là việc của thành viên hội đồng của lượt; ở Review 1 và Review 2 "
            + "thì giảng viên hướng dẫn của nhóm cũng làm được (FR-TRI-12).",
            internalReason: $"UserId={userId} không ở hội đồng của TeamId={teamId} RoundId={roundId}");
    }

    /// <summary>
    /// Lượt review của nhóm mà người gọi ở trong hội đồng; <c>null</c> khi họ không ở hội đồng nào.
    /// </summary>
    private async Task<CouncilSessionRef?> FindCouncilSessionAsync(
        int userId,
        int teamId,
        int roundId,
        CancellationToken cancellationToken)
    {
        // JOIN tường minh chứ không SelectMany qua navigation: SelectMany kèm điều kiện dịch thành
        // SQL APPLY, mà SQLite — provider của cả hai bộ test — không hỗ trợ.
        var row = await db.ReviewSessions
            .AsNoTracking()
            .Where(s => s.TeamId == teamId
                && s.RoundId == roundId
                && s.Status != ReviewSessionStatuses.Cancelled)
            .Join(
                db.CouncilMembers.Where(m => m.LecturerId == userId),
                session => session.CouncilSlot.CouncilId,
                member => member.CouncilId,
                (session, member) => new CouncilSessionRef(
                    session.Id, member.CouncilRole, session.JudgmentLockedAt))
            .FirstOrDefaultAsync(cancellationToken);

        return row;
    }
}

/// <summary>
/// Người đọc là ai với một nhóm ở một mốc — quyết định trụ Industry có bị che (BR-31) và quyết
/// định có bị che trước khi công bố (BR-23).
/// </summary>
/// <param name="UserId"><c>Users.Id</c> của người gọi.</param>
/// <param name="IsProgramManager">PM hoặc Admin — xem thêm <see cref="InternalMasked"/>.</param>
/// <param name="IsSupervisor">GVHD của nhóm — KHÔNG chịu BR-31.</param>
/// <param name="IsTeamMember">Sinh viên của nhóm — chịu BR-23.</param>
/// <param name="CouncilRole">Vai trong hội đồng của lượt; <c>null</c> khi không ở hội đồng.</param>
/// <param name="ReviewSessionId">Lượt review mà người gọi ở trong hội đồng.</param>
/// <param name="JudgmentLockedAt">Mốc khoá đánh giá của lượt đó.</param>
public sealed record TriangulationReader(
    int UserId,
    bool IsProgramManager,
    bool IsSupervisor,
    bool IsTeamMember,
    string? CouncilRole,
    int? ReviewSessionId,
    DateTime? JudgmentLockedAt)
{
    /// <summary>Người gọi là thành viên hội đồng của lượt.</summary>
    public bool IsCouncilMember => CouncilRole is not null;

    /// <summary>
    /// BR-31 · Trụ Industry bị CHE với người gọi này: thành viên hội đồng mà lượt chưa khoá đánh
    /// giá.
    /// </summary>
    /// <remarks>
    /// Chỉ hội đồng chịu, kể cả khi người đó còn là PM. GVHD không chịu (BR-40 đã đóng trụ của họ),
    /// và sinh viên không đọc được ma trận (<see cref="TriangulationAccess.ResolveMatrixReaderAsync"/>).
    /// </remarks>
    public bool IndustryMasked => IsCouncilMember && JudgmentLockedAt is null;

    /// <summary>
    /// SCR-35, SCR-53 · PM không hướng dẫn nhóm và không ngồi hội đồng của lượt: không thấy trụ
    /// Internal (đánh giá của GVHD và điểm OGA) và không mở được tài liệu của nhóm.
    /// </summary>
    public bool InternalMasked { get; init; }

    /// <summary>
    /// BR-23 · Người gọi chỉ thấy quyết định ĐÃ CÔNG BỐ: sinh viên của nhóm.
    /// </summary>
    public bool CanSeePublishedOnly => IsTeamMember;
}

/// <summary>Lượt review kèm vai của người gọi trong hội đồng của nó.</summary>
internal sealed record CouncilSessionRef(int SessionId, string CouncilRole, DateTime? JudgmentLockedAt);
