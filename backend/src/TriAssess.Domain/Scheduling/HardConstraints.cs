namespace TriAssess.Domain.Scheduling;

/// <summary>
/// Chín ràng buộc CỨNG của pha 1 — SRS §3.2.6.1. Mỗi ràng buộc có một mã ổn định, vì
/// FR-SCH-05 đòi <i>"giải thích được khi vô nghiệm"</i>: lời giải thích phải nói ĐÚNG ràng buộc
/// nào chặn, không phải "không xếp được".
/// </summary>
/// <remarks>
/// <para>
/// Ở Domain vì danh sách này là ĐỊNH NGHĨA của bài toán xếp lịch, và vì nó được dùng ở ba chỗ
/// phải không bao giờ lệch nhau: thuật toán pha 1 (FR-SCH-05), bộ kiểm tra dùng chung cho thao
/// tác thủ công (FR-SCH-07, 12, 13), và phần <c>blockers</c> trả về cho PM.
/// </para>
/// <para>
/// <b>Mã ổn định, không phải thông điệp.</b> Frontend nhóm và dịch theo mã; thông điệp tiếng Việt
/// đi kèm có thể đổi mà không phá hợp đồng.
/// </para>
/// </remarks>
public static class HardConstraints
{
    /// <summary>H1 · Một nhóm đúng MỘT lượt mỗi mốc.</summary>
    public const string OneSessionPerTeam = "H1";

    /// <summary>H2 · Nhóm phải rảnh ở slot được xếp (BR-04).</summary>
    public const string TeamAvailable = "H2";

    /// <summary>H3 · MỌI thành viên hội đồng phải rảnh ở slot đó (BR-03).</summary>
    public const string AllCouncilMembersAvailable = "H3";

    /// <summary>H4 · Một giảng viên chỉ ở MỘT council slot tại một thời điểm.</summary>
    public const string LecturerNoOverlap = "H4";

    /// <summary>H5 · Tối đa <c>TeamsPerCouncilSlot</c> nhóm mỗi council slot (BR-11).</summary>
    public const string CouncilSlotCapacity = "H5";

    /// <summary>H6 · BR-02 cho MỌI vai: GVHD không ngồi hội đồng của nhóm mình.</summary>
    public const string SupervisorNotOnOwnCouncil = "H6";

    /// <summary>H7 · BR-12 cho vai <c>Reviewer</c>: tính liên tục của phản biện.</summary>
    public const string ReviewerContinuity = "H7";

    /// <summary>H8 · Trần khối lượng <c>MaxSessionsPerLecturer</c>.</summary>
    public const string LecturerWorkloadCap = "H8";

    /// <summary>H9 · Số thành viên mỗi vai khớp <c>RoundCouncilRoles</c> (BR-09).</summary>
    public const string CouncilCompositionMatchesRound = "H9";

    public static readonly IReadOnlyList<string> All =
    [
        OneSessionPerTeam, TeamAvailable, AllCouncilMembersAvailable, LecturerNoOverlap,
        CouncilSlotCapacity, SupervisorNotOnOwnCouncil, ReviewerContinuity, LecturerWorkloadCap,
        CouncilCompositionMatchesRound,
    ];

    /// <summary>Một câu giải thích cho mỗi mã, để <c>Log</c> và <c>blockers</c> đọc được.</summary>
    public static string Describe(string code) => code switch
    {
        OneSessionPerTeam => "H1 · Mỗi nhóm chỉ được một lượt review trong một mốc.",
        TeamAvailable => "H2 · Nhóm phải đăng ký rảnh ở slot được xếp.",
        AllCouncilMembersAvailable => "H3 · Mọi thành viên hội đồng phải rảnh ở slot đó.",
        LecturerNoOverlap => "H4 · Một giảng viên không ngồi hai hội đồng cùng một slot.",
        CouncilSlotCapacity => "H5 · Một hội đồng chấm tối đa số nhóm mà mốc cho phép trong một slot.",
        SupervisorNotOnOwnCouncil => "H6 · Giảng viên hướng dẫn không ngồi hội đồng của nhóm mình (BR-02).",
        ReviewerContinuity => "H7 · Thành phần phản biện phải thoả chính sách liên tục của mốc (BR-12).",
        LecturerWorkloadCap => "H8 · Vượt trần số lượt review của một giảng viên.",
        CouncilCompositionMatchesRound => "H9 · Số thành viên mỗi vai phải khớp thành phần hội đồng của mốc.",
        _ => code,
    };
}
