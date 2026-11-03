using TriAssess.Application.Frameworks.Commands;
using TriAssess.Application.Frameworks.Common;
using TriAssess.Domain.Framework;

namespace TriAssess.Application.UnitTests.Frameworks;

/// <summary>
/// Dựng <see cref="ClaimInput"/> và <see cref="ClaimSourceInput"/> cho test.
/// </summary>
/// <remarks>
/// <see cref="ClaimInput"/> có 16 tham số vị trí vì nó là hình dạng ĐẦY ĐỦ của một nhận định
/// (lệnh sửa là <c>PUT</c>, không <c>PATCH</c>). Viết tay 16 tham số trong mỗi test sẽ làm test
/// khó đọc và che đi chính thứ nó đang kiểm, nên ở đây có một bộ mặc định hợp lệ và test chỉ ghi
/// đè những field nó quan tâm.
/// </remarks>
internal static class FrameworkInputs
{
    /// <summary>Một nhận định HỢP LỆ, đủ để publish nếu khung cho phép.</summary>
    public static ClaimInput Claim(
        string code = "TC1",
        string valueType = ClaimValueTypes.Level,
        string scope = ClaimScopes.Team,
        string? category = null,
        string? comparator = null,
        decimal? threshold = null,
        decimal tolerance = 0m,
        bool isCritical = false,
        string consequenceScope = ClaimConsequenceScopes.Team,
        string? ceilingOnNotMet = null,
        string? ceilingOnNeedsRevision = null,
        string? ceilingOnFail = null,
        int? sortOrder = null,
        string? title = null,
        string? description = null,
        string? guidanceForTeams = null) =>
        new(
            code,
            category ?? (valueType == ClaimValueTypes.Level
                ? ClaimCategories.Criterion
                : ClaimCategories.Condition),
            title ?? $"Nhận định {code}",
            description,
            guidanceForTeams,
            valueType,
            scope,
            comparator ?? (valueType == ClaimValueTypes.Level ? null : ClaimComparators.Gte),
            threshold ?? (valueType == ClaimValueTypes.Level ? null : 1m),
            tolerance,
            isCritical,
            consequenceScope,
            ceilingOnNotMet,
            ceilingOnNeedsRevision,
            ceilingOnFail,
            sortOrder);

    /// <summary>Một nguồn GHI TAY.</summary>
    public static ClaimSourceInput Manual(
        string pillar = ClaimSourcePillars.Internal,
        bool isRequired = true,
        string? inputHint = null) =>
        new(pillar, isRequired, ClaimSourceOrigins.Manual, null, null, null, inputHint);

    /// <summary>Một nguồn DẪN XUẤT.</summary>
    public static ClaimSourceInput Derived(
        string pillar = ClaimSourcePillars.Industry,
        string? checkKey = FrameworkCheckKeys.MetricCommitShare,
        bool isRequired = false,
        decimal? passThreshold = null,
        decimal? failThreshold = null) =>
        new(pillar, isRequired, ClaimSourceOrigins.Derived, checkKey, passThreshold, failThreshold, null);

    /// <summary>Một thành phần của ma trận điểm.</summary>
    public static ScoreComponentInput ScoreComponent(
        string code = "SC1",
        decimal maxScore = 10m,
        decimal weightPercent = 100m,
        string scoreScope = ScoreComponentScopes.Team,
        decimal? passFloor = null,
        int? displayOrder = null) =>
        new(code, $"Thành phần {code}", null, maxScore, weightPercent, scoreScope, passFloor, displayOrder);
}
