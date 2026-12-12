using TriAssess.Domain.Framework;

namespace TriAssess.Domain.Triangulation;

/// <summary>
/// FR-TRI-05 · Tính kết luận GỢI Ý cho nhóm và cho từng sinh viên từ mức trần của các nhận định.
/// </summary>
/// <remarks>
/// <para>
/// Phục vụ: FR-TRI-05, FR-TRI-06 · Quy tắc: BR-27 (chỉ mốc <c>OutcomeMode = ClaimCeiling</c>) ·
/// BR-28 (mức trần thấp nhất thắng, và hội đồng không chọn tốt hơn gợi ý) · BR-35 (mức trần áp
/// lên nhóm hay lên một sinh viên là do <c>ConsequenceScope</c> quyết định).
/// </para>
/// <para>
/// <b>Chỗ dễ làm sai nhất của cả module: phân nhóm theo <c>ConsequenceScope</c>, KHÔNG theo
/// <c>Scope</c>.</b> Hai cột trả lời hai câu khác nhau (xem <see cref="ClaimDefinition"/>):
/// <c>Scope</c> nói nhận định được CHẤM ở cấp nào, <c>ConsequenceScope</c> nói mức trần của nó ÁP
/// LÊN AI. A1 và TC9 của khung 1.1 là <c>Individual</c> + <c>Team</c> — chấm từng người nhưng cả
/// nhóm chịu. Dùng <c>Scope</c> ở đây nghĩa là một người làm ít commit chỉ hạ kết luận của chính
/// mình, trong khi SRS §5.5.5 nói cả nhóm chịu.
/// </para>
/// <para>
/// Thuần, không truy vấn gì, nên nó test được trực tiếp — cùng lý do với
/// <see cref="TriangulationAlgorithm"/>.
/// </para>
/// </remarks>
public static class SuggestedOutcomeCalculator
{
    /// <summary>
    /// Tính gợi ý từ các mức trần đã có.
    /// </summary>
    /// <param name="ceilings">
    /// Một phần tử cho mỗi kết quả nhận định ĐÃ CHỐT có mức trần. Kết quả còn
    /// <c>Pending</c>/<c>Conflict</c> KHÔNG được đưa vào — lọc ở phía gọi, vì một mức trần tính từ
    /// giá trị chưa chốt là một gợi ý dựa trên thứ chưa ai quyết định (BR-32 chặn việc gửi duyệt
    /// trong trạng thái đó).
    /// </param>
    /// <param name="studentIds">
    /// Mọi sinh viên của nhóm. Truyền vào thay vì suy ra từ <paramref name="ceilings"/>: một sinh
    /// viên không có nhận định cá nhân nào vẫn phải có kết luận gợi ý, và nó bằng kết luận của
    /// nhóm (BR-35).
    /// </param>
    public static SuggestedOutcomeResult Compute(
        IReadOnlyCollection<ClaimCeiling> ceilings,
        IReadOnlyCollection<int> studentIds)
    {
        // Mức trần cấp NHÓM: mọi nhận định có ConsequenceScope = Team, kể cả nhận định chấm từng
        // người (A1, TC9) — xem ghi chú của lớp.
        var teamCeilings = ceilings
            .Where(c => c.ConsequenceScope == ClaimConsequenceScopes.Team)
            .ToList();

        var teamOutcome = MilestoneOutcomes.Worst(teamCeilings.Select(c => c.Ceiling));

        // Chỉ liệt kê nhận định GÂY RA đúng mức trần đó: một danh sách gồm cả nhận định hạ xuống
        // mức nhẹ hơn sẽ làm hội đồng tưởng phải sửa nhiều thứ hơn thực tế.
        var teamReasons = teamCeilings
            .Where(c => c.Ceiling == teamOutcome)
            .Select(c => c.ClaimCode)
            .Distinct()
            .OrderBy(code => code, StringComparer.Ordinal)
            .ToList();

        var students = new List<StudentSuggestedOutcome>();

        foreach (var studentId in studentIds.Distinct().OrderBy(id => id))
        {
            var ownCeilings = ceilings
                .Where(c => c.ConsequenceScope == ClaimConsequenceScopes.Student
                    && c.StudentId == studentId)
                .ToList();

            var ownWorst = MilestoneOutcomes.Worst(ownCeilings.Select(c => c.Ceiling));

            // BR-35 · Kết luận của sinh viên là cái XẤU HƠN giữa kết luận nhóm và mức trần riêng.
            var outcome = MilestoneOutcomes.Worst([teamOutcome, ownWorst]);

            // Lý do gồm nhận định riêng gây ra đúng mức đó, CỘNG nhận định cấp nhóm khi chính mức
            // của nhóm là thứ quyết định: sinh viên phải thấy được vì sao mình bị mức đó, và "vì
            // nhóm" là một lý do hợp lệ.
            var reasons = ownCeilings
                .Where(c => c.Ceiling == outcome)
                .Select(c => c.ClaimCode)
                .Concat(outcome is not null && outcome == teamOutcome ? teamReasons : [])
                .Distinct()
                .OrderBy(code => code, StringComparer.Ordinal)
                .ToList();

            students.Add(new StudentSuggestedOutcome(studentId, outcome, reasons));
        }

        return new SuggestedOutcomeResult(teamOutcome, teamReasons, students);
    }
}

/// <summary>Mức trần mà MỘT kết quả nhận định đã chốt kéo theo.</summary>
/// <param name="ClaimCode">Mã nhận định — thứ hiện trong danh sách lý do.</param>
/// <param name="ConsequenceScope">
/// <see cref="ClaimConsequenceScopes"/> — mức trần này áp lên nhóm hay lên một sinh viên (BR-35).
/// </param>
/// <param name="StudentId">
/// Sinh viên của kết quả; <c>null</c> với kết quả cấp nhóm. Chỉ có nghĩa khi
/// <paramref name="ConsequenceScope"/> là <c>Student</c>.
/// </param>
/// <param name="Ceiling">
/// <see cref="CeilingOutcomes"/>; <c>null</c> khi nhận định đạt và không hạ kết luận nào.
/// </param>
public sealed record ClaimCeiling(
    string ClaimCode,
    string ConsequenceScope,
    int? StudentId,
    string? Ceiling);

/// <summary>Kết luận gợi ý của nhóm và của từng sinh viên — FR-TRI-05.</summary>
/// <param name="TeamOutcome">
/// Mức trần thấp nhất của các nhận định cấp nhóm; <c>null</c> = không nhận định nào hạ kết luận,
/// tức gợi ý là <c>Pass</c>.
/// </param>
/// <param name="TeamReasonClaimCodes">Nhận định gây ra đúng <paramref name="TeamOutcome"/>.</param>
/// <param name="Students">Một phần tử cho mỗi thành viên nhóm.</param>
public sealed record SuggestedOutcomeResult(
    string? TeamOutcome,
    IReadOnlyList<string> TeamReasonClaimCodes,
    IReadOnlyList<StudentSuggestedOutcome> Students);

/// <summary>Kết luận gợi ý của MỘT sinh viên — đã áp BR-35.</summary>
/// <param name="StudentId"><c>Students.UserId</c>.</param>
/// <param name="Outcome">Cái xấu hơn giữa kết luận nhóm và mức trần riêng.</param>
/// <param name="ReasonClaimCodes">Nhận định gây ra mức đó, gồm cả nhận định cấp nhóm khi phù hợp.</param>
public sealed record StudentSuggestedOutcome(
    int StudentId,
    string? Outcome,
    IReadOnlyList<string> ReasonClaimCodes);
