using Microsoft.EntityFrameworkCore;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Common.Errors;
using TriAssess.Domain.Ai;
using TriAssess.Domain.Evidence;
using TriAssess.Domain.Identity;
using TriAssess.Domain.Scheduling;

namespace TriAssess.Application.AiAssessment.Common;

/// <summary>
/// Phân quyền của module AI — <b>hai nhóm chủ sở hữu và một khoá theo thời gian</b>.
/// </summary>
/// <remarks>
/// <para>
/// Phục vụ: FR-AI-01…04 · Quy tắc: BR-31, BR-40, NFR-05.
/// </para>
/// <para>
/// <b>Điều làm module này khác mọi module khác: GVHD và hội đồng không chịu cùng một luật.</b> Cả
/// hai đều được KÍCH HOẠT một lần chạy bất cứ lúc nào sau niêm phong, nhưng:
/// </para>
/// <list type="bullet">
/// <item>
/// <b>GVHD đọc được kết quả ngay</b> — trụ Internal của họ đã đóng ở lúc niêm phong (BR-40), nên
/// việc họ thấy kết quả AI không còn ảnh hưởng được tới đánh giá của chính họ.
/// </item>
/// <item>
/// <b>Thành viên hội đồng chỉ thấy <c>status</c></b> cho tới khi lượt khoá đánh giá (BR-31). Họ
/// vẫn bấm chạy được — và nên bấm, để kết quả có sẵn lúc mở — nhưng kết quả nhận định và nhận xét
/// bị che.
/// </item>
/// </list>
/// <para>
/// Bất đối xứng đó là cốt lõi của mô hình blind-then-reveal, không phải một ngoại lệ: hai khoá
/// BR-40 và BR-31 bảo vệ cùng một điều từ hai phía, và bỏ một trong hai làm ba nguồn mất tính độc
/// lập. Vì vậy các hàm dưới đây trả về <i>người gọi là ai</i> chứ không trả <c>bool</c> — ba
/// endpoint sau đó cần biết để che hay không che.
/// </para>
/// </remarks>
public sealed class AiAccess(
    IApplicationDbContext db,
    ICurrentUser currentUser,
    IAssignmentGuard assignmentGuard)
{
    /// <summary><c>Users.Id</c> của người gọi, hoặc ném <c>UNAUTHENTICATED</c>.</summary>
    /// <remarks>
    /// Bày ra ở đây để handler không phải nhận thêm <see cref="ICurrentUser"/> chỉ để lấy một id —
    /// mọi endpoint của module đã đi qua lớp này rồi.
    /// </remarks>
    public int CurrentUserId => currentUser.RequireUserId();

    /// <summary>Bộ minh chứng kèm mốc và kỳ, hoặc <c>404</c>.</summary>
    /// <remarks>
    /// Nạp cả ba trong một truy vấn vì cả ba đều cần cho mỗi lần kiểm: nhóm (phân công), mốc
    /// (khung và hạn mức), kỳ (công tắc AI của FR-AI-05).
    /// </remarks>
    public async Task<AiSubmissionContext> RequireSubmissionAsync(
        int submissionId,
        CancellationToken cancellationToken)
    {
        var context = await db.Submissions
            .AsNoTracking()
            .Where(s => s.Id == submissionId)
            .Select(s => new AiSubmissionContext(
                s.Id,
                s.TeamId,
                s.RoundId,
                s.Round.TermId,
                s.Round.FrameworkId,
                s.Status,
                s.CommitSha,
                s.Round.Term.AiEnabled))
            .FirstOrDefaultAsync(cancellationToken);

        return context ?? throw new NotFoundException("bộ minh chứng", submissionId);
    }

    /// <summary>
    /// Ai được KÍCH HOẠT một lần chạy: GVHD của nhóm, hoặc thành viên hội đồng của lượt chấm nhóm
    /// đó (FR-AI-01).
    /// </summary>
    /// <remarks>
    /// <para>
    /// Rộng hơn đường đọc có chủ ý — FR-AI-01 nói rõ <i>"council members may trigger a run at any
    /// time after sealing"</i>: chạy AI mất vài phút, nên bắt họ chờ tới sau khi khoá đánh giá sẽ
    /// làm buổi review đứng chờ đúng thứ đáng lẽ đã có sẵn.
    /// </para>
    /// <para>
    /// Trả về vai để lời gọi sau biết ai đang gọi mà không phải tra lại; <c>404</c> trước
    /// <c>403</c> theo <c>docs/api/README.md</c> §1.6.
    /// </para>
    /// </remarks>
    public async Task<AiCaller> EnsureCanTriggerAsync(
        AiSubmissionContext submission,
        CancellationToken cancellationToken)
    {
        var caller = await ResolveCallerAsync(submission, cancellationToken);

        if (caller.IsSupervisor || caller.CouncilRole is not null) return caller;

        // Không phải GVHD và không ở hội đồng nào của nhóm: người này không được phép biết bộ minh
        // chứng tồn tại (id là số tuần tự, đoán được — CLAUDE.md §3.5).
        throw new NotFoundException("bộ minh chứng", submission.SubmissionId);
    }

    /// <summary>
    /// Ai được ĐỌC kết quả nhận định và nhận xét: GVHD của nhóm ngay lập tức; thành viên hội đồng
    /// chỉ SAU khi lượt đã khoá đánh giá (BR-31).
    /// </summary>
    /// <remarks>
    /// Ném <c>403 FORBIDDEN_BEFORE_JUDGMENT_LOCK</c> — mã 403 THỨ BA của NFR-05 — khi người gọi
    /// đúng role VÀ đúng phân công nhưng chưa tới lúc được xem. Dùng
    /// <see cref="ObservationErrors.ForbiddenBeforeJudgmentLock"/> chứ không khai mã mới: cùng một
    /// nguyên nhân thì cùng một mã, kể cả ở hai module (<c>docs/api/README.md</c> §1.4).
    /// </remarks>
    public async Task<AiCaller> EnsureCanReadResultsAsync(
        AiSubmissionContext submission,
        CancellationToken cancellationToken)
    {
        var caller = await EnsureCanTriggerAsync(submission, cancellationToken);

        // GVHD: BR-40 đã đóng trụ của họ ở niêm phong nên BR-31 không áp.
        if (caller.IsSupervisor) return caller;

        if (caller.JudgmentLockedAt is null)
        {
            throw ObservationErrors.ForbiddenBeforeJudgmentLock(caller.ReviewSessionId ?? 0);
        }

        return caller;
    }

    /// <summary>
    /// Người gọi là ai với bộ minh chứng này: GVHD, thành viên hội đồng (kèm vai và mốc khoá), hay
    /// không liên quan.
    /// </summary>
    /// <remarks>
    /// Program Manager và Admin KHÔNG có đường vào đây, khác với OBS và ANL. Lý do: FR-AI-01…04
    /// cột Actor chỉ ghi <c>SUP</c> và <c>CNC</c>. Kết quả AI là bằng chứng của một đợt chấm cụ
    /// thể; PM đọc nó qua báo cáo tiến độ của FR-RPT-01, không qua endpoint của từng lần chạy.
    /// </remarks>
    private async Task<AiCaller> ResolveCallerAsync(
        AiSubmissionContext submission,
        CancellationToken cancellationToken)
    {
        var userId = currentUser.RequireUserId();

        var isSupervisor = currentUser.Roles.Contains(RoleNames.Lecturer)
            && await assignmentGuard.IsTeamSupervisorAsync(userId, submission.TeamId, cancellationToken);

        // JOIN tường minh chứ không SelectMany qua navigation: SelectMany kèm điều kiện dịch thành
        // SQL APPLY, mà SQLite — provider của cả hai bộ test — không hỗ trợ (cùng mẫu với
        // ObservationAccess của OBS).
        var session = await db.ReviewSessions
            .AsNoTracking()
            .Where(s => s.TeamId == submission.TeamId
                && s.RoundId == submission.RoundId
                && s.Status != ReviewSessionStatuses.Cancelled)
            .Join(
                db.CouncilMembers.Where(m => m.LecturerId == userId),
                reviewSession => reviewSession.CouncilSlot.CouncilId,
                member => member.CouncilId,
                (reviewSession, member) => new
                {
                    reviewSession.Id,
                    reviewSession.JudgmentLockedAt,
                    member.CouncilRole,
                })
            .FirstOrDefaultAsync(cancellationToken);

        return new AiCaller(
            userId,
            isSupervisor,
            session?.CouncilRole,
            session?.Id,
            session?.JudgmentLockedAt);
    }

    /// <summary>
    /// BR-14 · Ném <c>409 AI_SUBMISSION_NOT_SEALED</c> nếu bộ minh chứng chưa niêm phong.
    /// </summary>
    public static void EnsureSealed(AiSubmissionContext submission)
    {
        if (submission.Status != SubmissionStatuses.Sealed)
        {
            throw AiErrors.SubmissionNotSealed(submission.Status);
        }
    }

    /// <summary>
    /// FR-AI-05 · Ném <c>409 AI_DISABLED_FOR_TERM</c> nếu Admin đã tắt AI cho kỳ.
    /// </summary>
    /// <remarks>
    /// Chỉ chặn đường TẠO run. Đường ĐỌC vẫn mở khi AI bị tắt: các lần chạy trước đó là bằng chứng
    /// của một đợt chấm đã xảy ra, và tắt công tắc không xoá chúng.
    /// </remarks>
    public static void EnsureAiEnabled(AiSubmissionContext submission)
    {
        if (!submission.AiEnabled)
        {
            throw AiErrors.AiDisabledForTerm(submission.TermId);
        }
    }

    /// <summary>Lần chạy theo id, đã TRACK để command sửa trên nó, hoặc <c>404</c>.</summary>
    public async Task<AiAssessmentRun> RequireRunAsync(int runId, CancellationToken cancellationToken) =>
        await db.AiAssessmentRuns.FirstOrDefaultAsync(r => r.Id == runId, cancellationToken)
        ?? throw new NotFoundException("lần chạy AI", runId);
}

/// <summary>
/// Bộ minh chứng cùng mọi thứ module AI cần biết về ngữ cảnh của nó.
/// </summary>
/// <param name="SubmissionId">Khoá bộ minh chứng.</param>
/// <param name="TeamId">Nhóm — đầu vào của phân công (lớp 2 của NFR-05).</param>
/// <param name="RoundId">Mốc — đơn vị của hạn mức token (NFR-27).</param>
/// <param name="TermId">Kỳ — nơi giữ công tắc AI (FR-AI-05).</param>
/// <param name="FrameworkId">Khung của mốc; <c>null</c> khi mốc chưa gắn khung.</param>
/// <param name="Status"><c>SubmissionStatuses</c> — cửa của BR-14.</param>
/// <param name="CommitSha">Commit đã niêm phong, chép vào từng lần chạy.</param>
/// <param name="AiEnabled">Công tắc AI của kỳ (FR-AI-05, BR-34).</param>
public sealed record AiSubmissionContext(
    int SubmissionId,
    int TeamId,
    int RoundId,
    int TermId,
    int? FrameworkId,
    string Status,
    string? CommitSha,
    bool AiEnabled);

/// <summary>
/// Người gọi là ai với một bộ minh chứng — quyết định kết quả AI có bị che hay không (BR-31).
/// </summary>
/// <param name="UserId"><c>Users.Id</c> của người gọi.</param>
/// <param name="IsSupervisor">GVHD của nhóm — KHÔNG chịu BR-31.</param>
/// <param name="CouncilRole">Vai trong hội đồng của lượt; <c>null</c> khi không ở hội đồng nào.</param>
/// <param name="ReviewSessionId">Lượt review của nhóm mà người gọi ở trong hội đồng.</param>
/// <param name="JudgmentLockedAt">Mốc khoá đánh giá của lượt đó; <c>null</c> = chưa khoá.</param>
public sealed record AiCaller(
    int UserId,
    bool IsSupervisor,
    string? CouncilRole,
    int? ReviewSessionId,
    DateTime? JudgmentLockedAt);
