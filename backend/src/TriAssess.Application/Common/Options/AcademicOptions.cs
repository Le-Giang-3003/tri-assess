namespace TriAssess.Application.Common.Options;

/// <summary>
/// ACD · Mặc định khi tạo mốc và ràng buộc nhóm, bind từ section <c>Academic</c> (NFR-21).
/// Mốc đã tạo giữ giá trị riêng của nó; đổi ở đây chỉ ảnh hưởng mốc tạo sau đó.
/// </summary>
public sealed class AcademicOptions
{
    public const string SectionName = "Academic";

    /// <summary>BR-04 · Số slot mỗi nhóm phải chọn.</summary>
    public int RequiredTeamSlots { get; set; } = 10;

    /// <summary>BR-11 · Số nhóm một hội đồng chấm trong một slot.</summary>
    public int TeamsPerCouncilSlot { get; set; } = 3;

    /// <summary>BR-29 · Số giờ để công bố quyết định sau buổi.</summary>
    public int DecisionPublishHours { get; set; } = 48;

    /// <summary>BR-13 · Số GVHD tối đa mỗi nhóm (một người là chính).</summary>
    public int MaxSupervisorsPerTeam { get; set; } = 2;
}
