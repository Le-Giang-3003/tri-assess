using Microsoft.EntityFrameworkCore;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Common.Errors;
using TriAssess.Domain.Academic;
using TriAssess.Domain.Triangulation;

namespace TriAssess.Application.Triangulation.Common;

/// <summary>
/// <b>Cửa DUY NHẤT mà mọi command ghi quyết định đi qua</b> — nơi BR-28, BR-32 và BR-35 được ép.
/// </summary>
/// <remarks>
/// <para>
/// Phục vụ: FR-TRI-06, FR-TRI-07, FR-TRI-08, FR-TRI-09 · Quy tắc: BR-09 · BR-28 · BR-32 · BR-35.
/// </para>
/// <para>
/// <b>Vì sao một cửa chứ không một phép kiểm ở từng handler.</b> Năm command ghi vào quyết định
/// (sửa nháp, thêm mục, gửi duyệt, ký, công bố) và cả năm phải cùng nhớ ba điều: quyết định còn
/// <c>Draft</c> hay không, kết luận có tốt hơn gợi ý hay không, và chữ ký có phải xoá hay không.
/// Một handler quên một trong ba là một đường cho hội đồng nới kết luận hoặc ký một nội dung đã
/// đổi — đúng hai thứ mà BR-28 và BR-09 tồn tại để chặn. Cùng mẫu với <c>FrameworkEditGuard</c>
/// của FWK và <c>SubmissionWriteGuard</c> của EVD.
/// </para>
/// <para>
/// <b>BR-28 được ép ở BACKEND, không ở giao diện.</b> SRS §3.12 nói nguyên văn
/// <i>"enforced by the backend"</i>, và đó là lý do <see cref="EnsureOutcomeAllowed"/> là một hàm
/// thuần, <c>static</c>, có unit test riêng: nó là quy tắc không được phép có ngoại lệ nào.
/// </para>
/// </remarks>
public sealed class DecisionWriteGuard(IApplicationDbContext db)
{
    /// <summary>
    /// Ném <c>409 DECISION_NOT_EDITABLE</c> nếu quyết định không còn ở <c>Draft</c>.
    /// </summary>
    public static void EnsureEditable(MilestoneDecision decision)
    {
        if (!decision.IsEditable)
        {
            throw TriangulationErrors.DecisionNotEditable(decision.Id, decision.Status);
        }
    }

    /// <summary>
    /// Ném <c>409 DECISION_STATUS_INVALID</c> nếu quyết định không ở trạng thái mà thao tác cần.
    /// </summary>
    public static void EnsureStatus(MilestoneDecision decision, string requiredStatus)
    {
        if (decision.Status != requiredStatus)
        {
            throw TriangulationErrors.DecisionStatusInvalid(
                decision.Id, decision.Status, requiredStatus);
        }
    }

    /// <summary>
    /// Ném <c>409 ROUND_CRITERIA_NOT_CONFIGURED</c> nếu mốc ra kết luận mà không có khung riêng.
    /// </summary>
    /// <remarks>
    /// Chỉ Council 2 rơi vào đây: nó kế thừa khung của mốc nguồn, nhưng mọi chỗ đọc thành phần điểm
    /// và nhận định chỉ đọc khung của CHÍNH mốc. Không có gì để chấm thì phép kiểm "còn thiếu ô nào
    /// không" luôn trả 0, tức một kết luận không căn cứ sẽ qua được. Bỏ phép chặn này khi GVHD chốt
    /// cách chấm Council 2 (Report 3 §5.4 #7).
    /// </remarks>
    public static void EnsureRoundHasCriteria(int roundId, string outcomeMode, int? frameworkId)
    {
        if (outcomeMode != OutcomeModes.None && frameworkId is null)
        {
            throw TriangulationErrors.RoundCriteriaNotConfigured(roundId);
        }
    }

    /// <summary>
    /// BR-28 · Ném lỗi nếu kết luận TỐT HƠN gợi ý; và nếu XẤU HƠN thì đòi ghi chú.
    /// </summary>
    /// <param name="chosen">Kết luận hội đồng chọn; <c>null</c> = chưa chọn, bỏ qua mọi phép kiểm.</param>
    /// <param name="suggested">Gợi ý của hệ thống; <c>null</c> = không nhận định nào hạ kết luận.</param>
    /// <param name="note">Ghi chú kèm theo.</param>
    /// <param name="reasonClaimCodes">Nhận định gây ra gợi ý — đi vào thông điệp lỗi.</param>
    /// <remarks>
    /// <para>
    /// <b>Hàm thuần và <c>static</c></b>: đây là quy tắc trung tâm của module, nên nó phải test
    /// được trực tiếp với mọi cặp (chọn, gợi ý) mà không cần dựng một quyết định.
    /// </para>
    /// <para>
    /// <b><c>suggested = null</c> được chuẩn hoá thành <c>Pass</c> TRƯỚC khi so sánh</b>, không để
    /// nguyên: <see cref="MilestoneOutcomes.Rank"/> xếp <c>null</c> tốt hơn cả <c>Pass</c> vì nó
    /// phục vụ phép tìm mức trần thấp nhất của FR-TRI-05, nơi <i>"nhận định này không hạ kết
    /// luận"</i> phải thua mọi mức trần thật. Ở đây ngữ nghĩa ngược lại: không nhận định nào hạ
    /// kết luận nghĩa là gợi ý CHÍNH LÀ <c>Pass</c>. Không chuẩn hoá thì hội đồng chọn <c>Pass</c>
    /// trên một nhóm không có vấn đề gì vẫn bị đòi ghi chú "vì sao xấu hơn gợi ý".
    /// </para>
    /// </remarks>
    public static void EnsureOutcomeAllowed(
        string? chosen,
        string? suggested,
        string? note,
        IReadOnlyCollection<string> reasonClaimCodes)
    {
        if (chosen is null) return;

        var effectiveSuggestion = suggested ?? MilestoneOutcomes.Pass;

        if (MilestoneOutcomes.IsBetterThan(chosen, effectiveSuggestion))
        {
            throw TriangulationErrors.OutcomeBetterThanSuggested(
                chosen, effectiveSuggestion, reasonClaimCodes);
        }

        // Xấu hơn gợi ý thì BẮT BUỘC có lý do (MSG-TRI-03): hội đồng thấy những thứ công cụ không
        // thấy, nhưng một lần siết không có lý do thì về sau không ai biết nó dựa trên điều gì.
        if (MilestoneOutcomes.IsBetterThan(effectiveSuggestion, chosen)
            && string.IsNullOrWhiteSpace(note))
        {
            throw TriangulationErrors.OutcomeNoteRequired(chosen, effectiveSuggestion);
        }
    }

    /// <summary>
    /// BR-35 · Ném lỗi nếu kết luận của một sinh viên TỐT HƠN kết luận của nhóm.
    /// </summary>
    public static void EnsureStudentOutcomeAllowed(
        int studentId,
        string? studentOutcome,
        string? teamOutcome)
    {
        if (studentOutcome is null) return;

        // Chuẩn hoá null thành Pass trước khi so, cùng lý do với EnsureOutcomeAllowed: nhóm chưa
        // bị hạ kết luận nghĩa là kết luận của nhóm LÀ Pass, nên mọi kết luận của sinh viên đều
        // bằng hoặc xấu hơn nó.
        var effectiveTeamOutcome = teamOutcome ?? MilestoneOutcomes.Pass;

        if (MilestoneOutcomes.IsBetterThan(studentOutcome, effectiveTeamOutcome))
        {
            throw TriangulationErrors.StudentOutcomeBetterThanTeam(
                studentId, studentOutcome, effectiveTeamOutcome);
        }
    }

    /// <summary>
    /// FR-TRI-06 · <c>PassWithRevisions</c> BẮT BUỘC có hạn sửa và ít nhất một mục bắt buộc.
    /// </summary>
    public static void EnsureRevisionPlan(
        string? outcome,
        DateTime? revisionDueAt,
        int mandatoryActionItemCount)
    {
        if (!MilestoneOutcomes.RequiresRevisionPlan(outcome)) return;

        var missingDeadline = revisionDueAt is null;
        var missingMandatoryItem = mandatoryActionItemCount == 0;

        if (missingDeadline || missingMandatoryItem)
        {
            throw TriangulationErrors.RevisionPlanRequired(missingDeadline, missingMandatoryItem);
        }
    }

    /// <summary>
    /// BR-09 · Xoá mọi chữ ký DUYỆT của quyết định; giữ lại dòng TỪ CHỐI như biên bản vì sao nó bị bác.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Gọi ở hai chỗ: khi một thành viên TỪ CHỐI (FR-TRI-08) và khi gửi duyệt (FR-TRI-07). Chữ ký
    /// duyệt là chữ ký trên MỘT nội dung cụ thể, nên giữ lại sau khi nội dung đổi nghĩa là hệ thống
    /// nói một người đã duyệt thứ họ chưa từng đọc. Dòng từ chối thì khác: nó là lý do, không phải
    /// sự đồng ý, và xoá nó khi gửi duyệt lại làm biên bản mất dấu vết quyết định từng bị bác.
    /// </para>
    /// <para>
    /// Xoá DÒNG chứ không đặt một cờ <c>IsStale</c>: một cờ nghĩa là mọi đường đọc phải nhớ lọc
    /// theo nó, và một chỗ quên là một chỗ đếm chữ ký cũ vào BR-09. Chỗ đếm BR-09 đã lọc
    /// <c>Decision == Approved</c>, nên dòng từ chối còn lại không bao giờ được đếm.
    /// </para>
    /// </remarks>
    /// <param name="keepLecturerId">
    /// Dòng của người này không bị xoá — người đang từ chối sẽ được cập nhật tại chỗ, vì khoá duy nhất
    /// (<c>DecisionId</c>, <c>LecturerId</c>) không cho xoá rồi thêm lại cùng một khoá trong một lần lưu.
    /// </param>
    public async Task ClearSignaturesAsync(
        MilestoneDecision decision,
        CancellationToken cancellationToken,
        int? keepLecturerId = null)
    {
        var approvals = await db.DecisionApprovals
            .Where(a => a.DecisionId == decision.Id
                && a.Decision == DecisionApprovalDecisions.Approved
                && a.LecturerId != keepLecturerId)
            .ToListAsync(cancellationToken);

        if (approvals.Count == 0) return;

        db.DecisionApprovals.RemoveRange(approvals);
    }

    /// <summary>
    /// Số thành viên hội đồng của lượt chấm nhóm này — mẫu số của BR-09.
    /// </summary>
    /// <remarks>
    /// Đếm theo HỘI ĐỒNG của lượt, không theo số chữ ký đã có: BR-09 nói quyết định
    /// <c>Approved</c> khi MỌI thành viên duyệt, nên mẫu số phải là danh sách thành viên thật. Đếm
    /// theo chữ ký đã có sẽ làm quyết định được duyệt ngay khi người đầu tiên ký.
    /// </remarks>
    public async Task<int> CountCouncilMembersAsync(
        int teamId,
        int roundId,
        CancellationToken cancellationToken)
    {
        // JOIN tường minh chứ không SelectMany qua navigation: SQLite không hỗ trợ APPLY.
        return await db.ReviewSessions
            .AsNoTracking()
            .Where(s => s.TeamId == teamId
                && s.RoundId == roundId
                && s.Status != Domain.Scheduling.ReviewSessionStatuses.Cancelled)
            .Join(
                db.CouncilMembers,
                session => session.CouncilSlot.CouncilId,
                member => member.CouncilId,
                (_, member) => member.LecturerId)
            .Distinct()
            .CountAsync(cancellationToken);
    }
}
