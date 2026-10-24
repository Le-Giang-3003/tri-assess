using TriAssess.Domain.Common;

namespace TriAssess.Domain.Registration;

/// <summary>
/// Một tính năng khai trong một phiên bản phiếu. Khoá nghiệp vụ: <see cref="FormVersionId"/> +
/// <see cref="Code"/> — Database Design §4.3.
/// </summary>
/// <remarks>
/// Phục vụ: FR-REG-02, FR-REG-10.
/// <para>
/// Tính năng gắn với PHIÊN BẢN, không gắn với nhóm: mỗi phiên bản mới chép lại cả tập tính năng
/// của bản trước rồi sửa trên bản chép. Nhờ vậy bản baseline giữ nguyên phạm vi đã chốt kể cả
/// khi nhóm còn tạo thêm phiên bản sau (và FR-REG-10 luôn so với đúng tập của baseline).
/// </para>
/// </remarks>
public class RegisteredFeature : IAuditable
{
    public int Id { get; set; }

    public int FormVersionId { get; set; }

    /// <summary>Ví dụ <c>FR-07</c>. Duy nhất trong một phiên bản.</summary>
    public string Code { get; set; } = null!;

    /// <summary>Viết theo HÀNH VI của actor, không theo màn hình.</summary>
    public string Title { get; set; } = null!;

    public string ActorName { get; set; } = null!;

    /// <summary><see cref="FeaturePriorities"/>.</summary>
    public string Priority { get; set; } = FeaturePriorities.Must;

    /// <summary>
    /// Mục được khai rõ là NGOÀI phạm vi. Nó vẫn nằm trong phiếu vì hội đồng cần biết nhóm đã
    /// chủ động loại gì, nhưng FR-REG-10 không đòi use case cho nó.
    /// </summary>
    public bool IsOutOfScope { get; set; }

    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    public RegistrationFormVersion FormVersion { get; set; } = null!;

    public ICollection<UseCase> UseCases { get; set; } = new List<UseCase>();
}

/// <summary>Ba mức ưu tiên của một tính năng — Database Design §4.3.</summary>
public static class FeaturePriorities
{
    public const string Must = "Must";
    public const string Should = "Should";
    public const string Nice = "Nice";

    public static readonly IReadOnlyList<string> All = [Must, Should, Nice];

    public static bool IsValid(string? value) => value is not null && All.Contains(value);
}
