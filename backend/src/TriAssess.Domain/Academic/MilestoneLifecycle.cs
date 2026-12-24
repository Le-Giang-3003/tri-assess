namespace TriAssess.Domain.Academic;

/// <summary>Sáu trạng thái của một mốc, ĐÚNG THỨ TỰ của vòng đời — FR-ACD-08.</summary>
public static class RoundStatuses
{
    /// <summary>Đang cấu hình: khung, vai hội đồng, tài liệu bắt buộc, các hạn.</summary>
    public const string Draft = "Draft";

    /// <summary>Nhóm và giảng viên đăng ký slot.</summary>
    public const string SlotRegistration = "SlotRegistration";

    /// <summary>PM chạy xếp lịch.</summary>
    public const string Scheduling = "Scheduling";

    /// <summary>Cửa sổ nộp minh chứng đang mở.</summary>
    public const string Submission = "Submission";

    /// <summary>Các buổi đang diễn ra và quyết định đang được soạn.</summary>
    public const string Reviewing = "Reviewing";

    /// <summary>Đã khoá sổ. CHỈ ĐỌC.</summary>
    public const string Closed = "Closed";

    /// <summary>Theo đúng thứ tự vòng đời — thứ tự của list này LÀ luật "không nhảy cóc".</summary>
    public static readonly IReadOnlyList<string> All =
        [Draft, SlotRegistration, Scheduling, Submission, Reviewing, Closed];

    public static bool IsValid(string? value) => value is not null && All.Contains(value);
}

/// <summary>
/// Vòng đời của một mốc: chuyển trạng thái nào được phép — FR-ACD-08.
/// </summary>
/// <remarks>
/// <para>
/// Ở Domain vì đây là một BẤT BIẾN của nghiệp vụ, không phải một ngưỡng cấu hình: thứ tự
/// <c>Draft → SlotRegistration → Scheduling → Submission → Reviewing → Closed</c> được SRS §3.1.5
/// định nghĩa và áp dụng NGUYÊN VẸN cho cả 5 loại mốc. NFR-21 yêu cầu <i>ngưỡng, trọng số, thành
/// phần hội đồng</i> là dữ liệu — không yêu cầu thứ tự vòng đời là dữ liệu, và biến nó thành dữ
/// liệu sẽ cho phép dựng ra những chuỗi trạng thái vô nghĩa.
/// </para>
/// <para>
/// Lớp này chỉ trả lời <i>bước nào hợp lệ về hình dạng</i>. Việc <i>đã đủ điều kiện để bước
/// chưa</i> (có khung, có vai hội đồng, có slot…) do Application kiểm, vì nó cần truy vấn
/// database (SRS §5.1 cột Tầng).
/// </para>
/// </remarks>
public static class MilestoneLifecycle
{
    /// <summary>Bước TIẾP THEO duy nhất của một trạng thái; <c>null</c> ở <c>Closed</c>.</summary>
    public static string? NextOf(string status)
    {
        var index = RoundStatuses.All.ToList().IndexOf(status);
        return index < 0 || index == RoundStatuses.All.Count - 1 ? null : RoundStatuses.All[index + 1];
    }

    /// <summary>
    /// Bước QUAY LUI duy nhất được phép của cả vòng đời: <c>SlotRegistration → Draft</c>, và chỉ
    /// khi chưa có availability nào (FR-ACD-08). Không có đường quay lui nào khác — sau khi đã xếp
    /// lịch thì người và nhóm đã được thông báo, quay lui là phá hỏng dữ liệu của họ.
    /// </summary>
    public static bool IsAllowedRollback(string from, string to) =>
        from == RoundStatuses.SlotRegistration && to == RoundStatuses.Draft;

    /// <summary>Bước này có hợp lệ về hình dạng không (tiến đúng một bước, hoặc quay lui được phép).</summary>
    public static bool IsAllowed(string from, string to) =>
        NextOf(from) == to || IsAllowedRollback(from, to);

    /// <summary>
    /// Mốc <c>Closed</c> là chỉ đọc: không đi đâu được nữa, kể cả quay lui.
    /// </summary>
    public static bool IsTerminal(string status) => status == RoundStatuses.Closed;
}

/// <summary>
/// Giá trị MẶC ĐỊNH khi tạo một mốc hoặc một nhóm — Database Design §3.6, SRS §5.5.3.
/// </summary>
/// <remarks>
/// Đây là giá trị KHỞI TẠO, không phải ngưỡng cố định: sau khi mốc được tạo, mọi con số ở đây sống
/// trong cột của <see cref="AssessmentRound"/> và PM sửa được qua API (NFR-21). Hằng số ở đây tồn
/// tại để một mốc mới không bắt PM điền lại từ số 0, và để chỉ có MỘT chỗ khai mặc định thay vì
/// rải rác trong validator, handler và migration.
/// </remarks>
public static class AcademicDefaults
{
    /// <summary>Số slot mỗi nhóm phải chọn (BR-04).</summary>
    public const int RequiredTeamSlots = 10;

    /// <summary>Số nhóm một hội đồng chấm trong một slot (BR-11).</summary>
    public const int TeamsPerCouncilSlot = 3;

    /// <summary>Số giờ để công bố quyết định sau buổi (BR-29).</summary>
    public const int DecisionPublishHours = 48;

    /// <summary>Tối đa 2 GVHD mỗi nhóm, một người là chính (BR-13).</summary>
    public const int MaxSupervisorsPerTeam = 2;

    /// <summary>
    /// Mặc định theo loại mốc của Fall 2026 (SRS §5.5.3, BR-09). PM sửa được từng mốc sau khi tạo.
    /// Thành phần hội đồng đã chốt; riêng <c>ReviewerPolicy</c> của Council 1.2 và Council 2 còn là
    /// ĐỀ XUẤT của nhóm, chờ GVHD duyệt (SRS §5.4 #1).
    /// </summary>
    public static readonly IReadOnlyDictionary<string, MilestoneTypeDefaults> ByMilestoneType =
        new Dictionary<string, MilestoneTypeDefaults>
        {
            [MilestoneTypes.ScopeReview] = new(
                OutcomeModes.None,
                ReviewerPolicies.Free,
                new Dictionary<string, int> { [CouncilRoles.Reviewer] = 2 }),

            [MilestoneTypes.DesignReview] = new(
                OutcomeModes.None,
                ReviewerPolicies.KeepAtLeastOne,
                new Dictionary<string, int> { [CouncilRoles.Reviewer] = 2 }),

            [MilestoneTypes.EligibilityCommittee] = new(
                OutcomeModes.ClaimCeiling,
                ReviewerPolicies.AllNew,
                new Dictionary<string, int> { [CouncilRoles.Reviewer] = 3 }),

            [MilestoneTypes.DefenseCommittee] = new(
                OutcomeModes.ScoreMatrix,
                ReviewerPolicies.Free,
                DefenseCouncil),

            [MilestoneTypes.SecondDefense] = new(
                OutcomeModes.ScoreMatrix,
                ReviewerPolicies.KeepAtLeastOne,
                DefenseCouncil),
        };

    /// <summary>Hội đồng bảo vệ 5 người của Council 1.2 và Council 2 (BR-09).</summary>
    private static Dictionary<string, int> DefenseCouncil => new()
    {
        [CouncilRoles.Chair] = 1,
        [CouncilRoles.Secretary] = 1,
        [CouncilRoles.Reviewer] = 3,
    };
}

/// <summary>Mặc định của một loại mốc — xem <see cref="AcademicDefaults.ByMilestoneType"/>.</summary>
/// <param name="OutcomeMode">Cách ra kết quả.</param>
/// <param name="ReviewerPolicy">Tính liên tục của phản biện (BR-12).</param>
/// <param name="CouncilRoleCounts">Số thành viên mỗi vai hội đồng.</param>
public sealed record MilestoneTypeDefaults(
    string OutcomeMode,
    string ReviewerPolicy,
    IReadOnlyDictionary<string, int> CouncilRoleCounts);
