using Microsoft.EntityFrameworkCore;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Domain.Academic;
using TriAssess.Domain.Framework;
using TriAssess.Domain.Triangulation;

namespace TriAssess.Application.Triangulation.Common;

/// <summary>
/// FR-TRI-05 · Đọc kết quả nhận định đã chốt và tính kết luận GỢI Ý cho nhóm và từng sinh viên.
/// </summary>
/// <remarks>
/// <para>
/// Phục vụ: FR-TRI-05, FR-TRI-06 · Quy tắc: BR-27 (chỉ mốc <c>ClaimCeiling</c>) · BR-28 · BR-32 ·
/// BR-35.
/// </para>
/// <para>
/// <b>Lớp này không chứa luật nào</b> — mọi quyết định nằm ở
/// <see cref="SuggestedOutcomeCalculator"/> của Domain. Ở đây chỉ có việc đọc dữ liệu và ghép tên
/// sinh viên vào kết quả. Cùng ranh giới với <see cref="ClaimResultEngine"/> và thuật toán TRI-2:
/// luật ở Domain thì test được mà không cần database, và không handler nào lách qua được.
/// </para>
/// <para>
/// <b>Dùng chung bởi ba chỗ</b>: endpoint đọc gợi ý (FR-TRI-05), lần kiểm BR-28 khi hội đồng chọn
/// kết luận (FR-TRI-06), và việc điền <c>SuggestedOutcome</c> vào nháp quyết định. Ba bản chép tay
/// là ba chỗ sẽ lệch — và lệch ở đây nghĩa là hội đồng bị chặn bởi một gợi ý khác với gợi ý họ
/// đang nhìn.
/// </para>
/// </remarks>
public sealed class SuggestedOutcomeReader(IApplicationDbContext db)
{
    /// <summary>
    /// Kết luận gợi ý của một nhóm ở một mốc, kèm danh sách nhận định bắt buộc chưa chốt (BR-32).
    /// </summary>
    /// <param name="teamId">Nhóm.</param>
    /// <param name="roundId">Mốc.</param>
    /// <param name="cancellationToken">Token huỷ.</param>
    /// <remarks>
    /// KHÔNG tự kiểm <c>OutcomeMode</c>: người gọi quyết định việc đó, vì cùng một phép tính được
    /// dùng ở endpoint đọc (ném <c>409</c> khi mốc không dùng mức trần) và ở lần kiểm BR-28 bên
    /// trong nháp quyết định (chỉ bỏ qua khi mốc không ra kết luận).
    /// </remarks>
    public async Task<SuggestedOutcomeFacts> ReadAsync(
        int teamId,
        int roundId,
        CancellationToken cancellationToken)
    {
        var results = await db.ClaimResults
            .AsNoTracking()
            .Where(r => r.TeamId == teamId && r.RoundId == roundId)
            .Select(r => new
            {
                r.Status,
                r.Ceiling,
                r.StudentId,
                r.ClaimDefinition.Code,
                r.ClaimDefinition.Category,
                r.ClaimDefinition.ConsequenceScope,
            })
            .ToListAsync(cancellationToken);

        // Chỉ kết quả ĐÃ CHỐT nuôi gợi ý: một mức trần tính từ giá trị chưa ai quyết định là một
        // gợi ý không có căn cứ, và BR-32 vốn đã chặn việc gửi duyệt trong trạng thái đó.
        var ceilings = results
            .Where(r => ClaimResultStatuses.IsSettled(r.Status))
            .Select(r => new ClaimCeiling(r.Code, r.ConsequenceScope, r.StudentId, r.Ceiling))
            .ToList();

        var students = await db.TeamMembers
            .AsNoTracking()
            .Where(m => m.TeamId == teamId)
            .Select(m => new
            {
                m.StudentId,
                m.Student.User.FullName,
                m.Student.StudentCode,
            })
            .ToListAsync(cancellationToken);

        var computed = SuggestedOutcomeCalculator.Compute(
            ceilings,
            students.Select(s => s.StudentId).ToList());

        // BR-32 · Nhận định BẮT BUỘC là nhận định thuộc nhóm `Condition`: SRS §5.5.5 gọi chúng là
        // điều kiện, và một điều kiện chưa chốt nghĩa là chưa biết nhóm có đủ điều kiện hay chưa.
        // Tiêu chí (`Criterion`) chưa chốt chỉ làm kết luận kém chính xác, không làm nó vô nghĩa.
        var unsettled = results
            .Where(r => r.Category == ClaimCategories.Condition
                && !ClaimResultStatuses.IsSettled(r.Status))
            .Select(r => r.Code)
            .Distinct()
            .OrderBy(code => code, StringComparer.Ordinal)
            .ToList();

        var pending = results
            .Where(r => r.Category == ClaimCategories.Condition
                && r.Status == ClaimResultStatuses.Pending)
            .Select(r => r.Code)
            .Distinct()
            .OrderBy(code => code, StringComparer.Ordinal)
            .ToList();

        var conflict = results
            .Where(r => r.Category == ClaimCategories.Condition
                && r.Status == ClaimResultStatuses.Conflict)
            .Select(r => r.Code)
            .Distinct()
            .OrderBy(code => code, StringComparer.Ordinal)
            .ToList();

        return new SuggestedOutcomeFacts
        {
            TeamOutcome = computed.TeamOutcome,
            TeamReasonClaimCodes = computed.TeamReasonClaimCodes,
            Students = computed.Students
                .Select(s =>
                {
                    var student = students.First(row => row.StudentId == s.StudentId);

                    return new StudentSuggestedOutcomeDto
                    {
                        StudentId = s.StudentId,
                        FullName = student.FullName,
                        StudentCode = student.StudentCode,
                        Outcome = s.Outcome,
                        ReasonClaimCodes = s.ReasonClaimCodes,
                    };
                })
                .ToList(),
            UnsettledMandatoryClaimCodes = unsettled,
            PendingMandatoryClaimCodes = pending,
            ConflictMandatoryClaimCodes = conflict,
        };
    }

    /// <summary>
    /// BR-32 chặn việc gửi duyệt ở mốc nào — mốc RÀNG BUỘC, tức mốc có ra kết luận.
    /// </summary>
    /// <remarks>
    /// Ở Review 1 và Review 2 đặc tả nói đây là một CẢNH BÁO để hội đồng xác nhận, không phải một
    /// lần chặn (FR-TRI-04, SRS §3.12.1 phần abnormal case). Hàm này ở đây để endpoint đọc và
    /// handler ghi cùng trả lời một câu hỏi.
    /// </remarks>
    public static bool UnsettledBlocksApproval(string outcomeMode) => outcomeMode != OutcomeModes.None;
}

/// <summary>
/// Kết quả của <see cref="SuggestedOutcomeReader"/>: gợi ý cộng dữ liệu của BR-32.
/// </summary>
/// <remarks>
/// Ba danh sách nhận định chưa chốt chứ không một: <see cref="UnsettledMandatoryClaimCodes"/> cho
/// giao diện, còn hai danh sách tách theo nguyên nhân cho thông điệp lỗi — "thiếu bằng chứng" và
/// "các trụ nói khác nhau" là hai việc người dùng phải làm khác nhau (CLAUDE.md §3.2).
/// </remarks>
public sealed record SuggestedOutcomeFacts
{
    public string? TeamOutcome { get; init; }

    public IReadOnlyList<string> TeamReasonClaimCodes { get; init; } = [];

    public IReadOnlyList<StudentSuggestedOutcomeDto> Students { get; init; } = [];

    /// <summary>Mọi nhận định điều kiện chưa chốt — hợp của hai danh sách dưới.</summary>
    public IReadOnlyList<string> UnsettledMandatoryClaimCodes { get; init; } = [];

    /// <summary>Chưa đủ nguồn (<c>Pending</c>).</summary>
    public IReadOnlyList<string> PendingMandatoryClaimCodes { get; init; } = [];

    /// <summary>Các trụ nói khác nhau, chờ hội đồng chốt (<c>Conflict</c>).</summary>
    public IReadOnlyList<string> ConflictMandatoryClaimCodes { get; init; } = [];
}
