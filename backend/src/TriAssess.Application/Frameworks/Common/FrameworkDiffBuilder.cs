using System.Globalization;
using TriAssess.Domain.Framework;

namespace TriAssess.Application.Frameworks.Common;

/// <summary>
/// FR-FWK-07 · So hai phiên bản của cùng một mã khung: nhận định thêm / bỏ / đổi, và với mỗi
/// nhận định đổi thì CHỈ RÕ CỘT NÀO đổi.
/// </summary>
/// <remarks>
/// <para>
/// Ghép nhận định theo <c>Code</c> chứ không theo <c>Id</c>: phiên bản mới là một bản sao sâu nên
/// mọi <c>Id</c> đều khác, và mã nhận định mới là thứ giữ nguyên qua các phiên bản. Đó cũng là
/// cách người đọc nghĩ về nó — <i>"B1 ở bản 2 có ngưỡng khác bản 1"</i>.
/// </para>
/// <para>
/// Hàm tĩnh và thuần, không đọc database: nhờ vậy nó test được bằng hai khung dựng trong bộ nhớ,
/// và cùng một bộ luật dùng cho cả hai khung đã publish lẫn một bản nháp đang soạn.
/// </para>
/// </remarks>
internal static class FrameworkDiffBuilder
{
    /// <param name="from">Phiên bản CŨ hơn theo <c>Version</c>.</param>
    /// <param name="to">Phiên bản mới hơn.</param>
    public static FrameworkDiffDto Build(AssessmentFramework from, AssessmentFramework to) => new()
    {
        Code = to.Code,
        From = Side(from),
        To = Side(to),
        FrameworkChanges = FrameworkChanges(from, to),
        AddedClaims = to.Claims
            .Where(c => from.Claims.All(other => other.Code != c.Code))
            .OrderBy(c => c.SortOrder)
            .Select(Summary)
            .ToList(),
        RemovedClaims = from.Claims
            .Where(c => to.Claims.All(other => other.Code != c.Code))
            .OrderBy(c => c.SortOrder)
            .Select(Summary)
            .ToList(),
        ChangedClaims = to.Claims
            .Select(toClaim => new
            {
                ToClaim = toClaim,
                FromClaim = from.Claims.FirstOrDefault(c => c.Code == toClaim.Code),
            })
            .Where(pair => pair.FromClaim is not null)
            .Select(pair => new ClaimDiffDto
            {
                Code = pair.ToClaim.Code,
                Title = pair.ToClaim.Title,
                Changes = ClaimChanges(pair.FromClaim!, pair.ToClaim),
            })
            .Where(diff => diff.Changes.Count > 0)
            .OrderBy(diff => diff.Code, StringComparer.Ordinal)
            .ToList(),
    };

    private static FrameworkDiffSideDto Side(AssessmentFramework framework) => new()
    {
        Id = framework.Id,
        Version = framework.Version,
        Status = framework.Status,
        PublishedAt = framework.PublishedAt,
    };

    private static ClaimDiffSummaryDto Summary(ClaimDefinition claim) => new()
    {
        Code = claim.Code,
        Title = claim.Title,
        ValueType = claim.ValueType,
        Scope = claim.Scope,
    };

    /// <summary>Thay đổi ở cấp khung: tên, văn bản căn cứ, ngưỡng điểm tổng, và ma trận điểm.</summary>
    private static IReadOnlyList<FieldChangeDto> FrameworkChanges(
        AssessmentFramework from,
        AssessmentFramework to)
    {
        var changes = new List<FieldChangeDto>();

        Compare(changes, "name", from.Name, to.Name);
        Compare(changes, "sourceDocument", from.SourceDocument, to.SourceDocument);
        Compare(changes, "passScoreThreshold", Text(from.PassScoreThreshold), Text(to.PassScoreThreshold));

        var codes = from.ScoreComponents.Select(s => s.Code)
            .Union(to.ScoreComponents.Select(s => s.Code))
            .OrderBy(code => code, StringComparer.Ordinal);

        foreach (var code in codes)
        {
            var fromComponent = from.ScoreComponents.FirstOrDefault(s => s.Code == code);
            var toComponent = to.ScoreComponents.FirstOrDefault(s => s.Code == code);

            Compare(changes, $"scoreComponents.{code}.name", fromComponent?.Name, toComponent?.Name);
            Compare(changes, $"scoreComponents.{code}.maxScore", Text(fromComponent?.MaxScore), Text(toComponent?.MaxScore));
            Compare(changes, $"scoreComponents.{code}.weightPercent", Text(fromComponent?.WeightPercent), Text(toComponent?.WeightPercent));
            Compare(changes, $"scoreComponents.{code}.scoreScope", fromComponent?.ScoreScope, toComponent?.ScoreScope);
            Compare(changes, $"scoreComponents.{code}.passFloor", Text(fromComponent?.PassFloor), Text(toComponent?.PassFloor));
        }

        return changes;
    }

    /// <summary>
    /// Thay đổi của một nhận định. Danh sách cột là ĐẦY ĐỦ và khai tường minh — tiêu chí chấp
    /// nhận của FR-FWK-07 gọi tên đúng các cột này: ngưỡng, dung sai, mức trần, cờ trọng yếu,
    /// nguồn, <c>CheckKey</c>.
    /// </summary>
    private static IReadOnlyList<FieldChangeDto> ClaimChanges(ClaimDefinition from, ClaimDefinition to)
    {
        var changes = new List<FieldChangeDto>();

        Compare(changes, "category", from.Category, to.Category);
        Compare(changes, "title", from.Title, to.Title);
        Compare(changes, "description", from.Description, to.Description);
        Compare(changes, "guidanceForTeams", from.GuidanceForTeams, to.GuidanceForTeams);
        Compare(changes, "valueType", from.ValueType, to.ValueType);
        Compare(changes, "scope", from.Scope, to.Scope);
        Compare(changes, "comparator", from.Comparator, to.Comparator);
        Compare(changes, "threshold", Text(from.Threshold), Text(to.Threshold));
        Compare(changes, "tolerance", Text(from.Tolerance), Text(to.Tolerance));
        Compare(changes, "isCritical", Text(from.IsCritical), Text(to.IsCritical));
        Compare(changes, "consequenceScope", from.ConsequenceScope, to.ConsequenceScope);
        Compare(changes, "ceilingOnNotMet", from.CeilingOnNotMet, to.CeilingOnNotMet);
        Compare(changes, "ceilingOnNeedsRevision", from.CeilingOnNeedsRevision, to.CeilingOnNeedsRevision);
        Compare(changes, "ceilingOnFail", from.CeilingOnFail, to.CeilingOnFail);
        Compare(changes, "sortOrder", Text(from.SortOrder), Text(to.SortOrder));

        AddSourceChanges(changes, from, to);
        AddStandardRefChanges(changes, from, to);

        return changes;
    }

    /// <summary>
    /// Nguồn được ghép theo TRỤ, vì trụ chính là khoá nghiệp vụ của <c>ClaimSources</c>. Một trụ
    /// bị thêm hay bỏ hiện ra như một thay đổi từ hoặc về <c>null</c>.
    /// </summary>
    private static void AddSourceChanges(
        List<FieldChangeDto> changes,
        ClaimDefinition from,
        ClaimDefinition to)
    {
        var pillars = from.Sources.Select(s => s.Source)
            .Union(to.Sources.Select(s => s.Source))
            .OrderBy(pillar => pillar, StringComparer.Ordinal);

        foreach (var pillar in pillars)
        {
            var fromSource = from.Sources.FirstOrDefault(s => s.Source == pillar);
            var toSource = to.Sources.FirstOrDefault(s => s.Source == pillar);

            // Trụ bị thêm hoặc bỏ hẳn: một dòng gọn thay cho năm dòng từ-null-sang-giá-trị.
            if (fromSource is null || toSource is null)
            {
                Compare(changes, $"sources.{pillar}", Describe(fromSource), Describe(toSource));
                continue;
            }

            Compare(changes, $"sources.{pillar}.isRequired", Text(fromSource.IsRequired), Text(toSource.IsRequired));
            Compare(changes, $"sources.{pillar}.origin", fromSource.Origin, toSource.Origin);
            Compare(changes, $"sources.{pillar}.checkKey", fromSource.CheckKey, toSource.CheckKey);
            Compare(changes, $"sources.{pillar}.passThreshold", Text(fromSource.PassThreshold), Text(toSource.PassThreshold));
            Compare(changes, $"sources.{pillar}.failThreshold", Text(fromSource.FailThreshold), Text(toSource.FailThreshold));
            Compare(changes, $"sources.{pillar}.inputHint", fromSource.InputHint, toSource.InputHint);
        }
    }

    /// <summary>
    /// Neo tiêu chuẩn được so như một TẬP, không theo từng dòng: khoá nghiệp vụ của nó là
    /// (tiêu chuẩn, điều khoản) và không có cột nào khác để "đổi" ngoài ghi chú, nên một dòng
    /// <c>standardRefs</c> gọn đọc dễ hơn mười dòng thêm-bỏ.
    /// </summary>
    private static void AddStandardRefChanges(
        List<FieldChangeDto> changes,
        ClaimDefinition from,
        ClaimDefinition to)
    {
        Compare(changes, "standardRefs", DescribeRefs(from), DescribeRefs(to));
    }

    private static string? DescribeRefs(ClaimDefinition claim)
    {
        var refs = claim.StandardRefs
            .OrderBy(r => r.Standard, StringComparer.Ordinal)
            .ThenBy(r => r.Reference, StringComparer.Ordinal)
            .Select(r => $"{r.Standard} — {r.Reference}")
            .ToList();

        return refs.Count == 0 ? null : string.Join(" · ", refs);
    }

    private static string? Describe(ClaimSource? source) =>
        source is null ? null : $"{source.Origin}{(source.CheckKey is null ? string.Empty : ":" + source.CheckKey)}";

    private static void Compare(List<FieldChangeDto> changes, string field, string? from, string? to)
    {
        if (string.Equals(from, to, StringComparison.Ordinal)) return;

        changes.Add(new FieldChangeDto { Field = field, From = from, To = to });
    }

    /// <summary>
    /// Mọi giá trị thành chuỗi theo <see cref="CultureInfo.InvariantCulture"/>: nếu để culture của
    /// máy chủ thì <c>0.75</c> thành <c>"0,75"</c> ở locale Việt Nam, và hai phiên bản giống nhau
    /// sẽ hiện ra là khác nhau khi chạy trên hai máy khác locale.
    /// </summary>
    private static string? Text(decimal? value) =>
        value?.ToString("0.####", CultureInfo.InvariantCulture);

    private static string Text(int value) => value.ToString(CultureInfo.InvariantCulture);

    private static string Text(bool value) => value ? "true" : "false";
}
