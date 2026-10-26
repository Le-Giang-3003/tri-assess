using System.Linq.Expressions;
using FluentValidation;
using TriAssess.Domain.Framework;

namespace TriAssess.Application.Frameworks.Common;

/// <summary>
/// Hình dạng đầy đủ của một nhận định mà người gọi gửi lên — FR-FWK-01. Dùng bởi CẢ lệnh tạo và
/// lệnh sửa nên sống ở <c>Common/</c> (CLAUDE.md §2.1).
/// </summary>
/// <remarks>
/// <para>
/// Lệnh sửa là <c>PUT</c> chứ không <c>PATCH</c> có chủ ý: một nhận định có 15 cột và 8 trong số
/// đó nhận <c>null</c> như một giá trị có nghĩa (không có toán tử, không có mức trần). Với
/// <c>PATCH</c> thì mỗi cột đó cần thêm một cờ <c>clear*</c> để phân biệt <i>"không đổi"</i> với
/// <i>"gỡ đi"</i> — tám cờ, và tám chỗ để quên. <c>PUT</c> gửi cả nhận định, server ghi đúng cái
/// nhận được.
/// </para>
/// <para>
/// Nguồn bằng chứng và neo tiêu chuẩn KHÔNG nằm ở đây khi sửa — chúng có endpoint riêng
/// (FR-FWK-02, FR-FWK-03) vì chúng là tập con có khoá nghiệp vụ riêng. Lệnh TẠO thì nhận kèm
/// <see cref="ClaimSourceInput"/> để một nhận định dựng xong trong một request.
/// </para>
/// </remarks>
/// <param name="Code">Duy nhất trong khung. Lưu nguyên dạng người gọi gửi, chỉ cắt khoảng trắng.</param>
/// <param name="Category"><see cref="ClaimCategories"/>.</param>
/// <param name="Title">Nội dung nhận định.</param>
/// <param name="Description">Giải thích thêm, kể cả các cảnh báo "chưa chốt".</param>
/// <param name="GuidanceForTeams">Nhóm cần chuẩn bị gì — hiện trên màn hình ghi nhận.</param>
/// <param name="ValueType"><see cref="ClaimValueTypes"/>.</param>
/// <param name="Scope">Nhận định được ĐÁNH GIÁ ở cấp nào.</param>
/// <param name="Comparator"><see cref="ClaimComparators"/>; bắt buộc để publish nếu không phải Level.</param>
/// <param name="Threshold">Bắt buộc để publish nếu không phải Level.</param>
/// <param name="Tolerance">Chênh lệch tối đa giữa các nguồn vẫn tính là đồng thuận.</param>
/// <param name="IsCritical">Cờ trọng yếu; chỉ có nghĩa ở khung có mức trần.</param>
/// <param name="ConsequenceScope">Mức trần ÁP LÊN AI (BR-35).</param>
/// <param name="CeilingOnNotMet">Kết luận tốt nhất được phép khi YesNo/Number không đạt.</param>
/// <param name="CeilingOnNeedsRevision">… khi Level là <c>NeedsRevision</c>.</param>
/// <param name="CeilingOnFail">… khi Level là <c>Fail</c>.</param>
/// <param name="SortOrder">Để trống thì xếp xuống cuối khung.</param>
public sealed record ClaimInput(
    string Code,
    string Category,
    string Title,
    string? Description,
    string? GuidanceForTeams,
    string ValueType,
    string Scope,
    string? Comparator,
    decimal? Threshold,
    decimal Tolerance,
    bool IsCritical,
    string ConsequenceScope,
    string? CeilingOnNotMet,
    string? CeilingOnNeedsRevision,
    string? CeilingOnFail,
    int? SortOrder)
{
    /// <summary>Nhận định có khai mức trần nào không — thứ <c>EnsureCeilingAllowed</c> đọc.</summary>
    public bool HasAnyCeiling =>
        CeilingOnNotMet is not null || CeilingOnNeedsRevision is not null || CeilingOnFail is not null;
}

/// <summary>
/// Luật về HÌNH DẠNG của một nhận định, dùng chung bởi validator của lệnh tạo và lệnh sửa.
/// </summary>
/// <remarks>
/// Chỉ kiểm hình dạng (CLAUDE.md §2.1). Những luật cần biết khung đang ở loại mốc nào — mức trần
/// chỉ ở <c>EligibilityCommittee</c>, thành phần điểm chỉ ở <c>DefenseCommittee</c> — nằm trong
/// handler, vì validator không đọc database.
/// </remarks>
internal static class ClaimInputRules
{
    /// <param name="selector">
    /// Phải là một biểu thức TRUY CẬP THÀNH VIÊN (<c>x =&gt; x.Claim</c>). FluentValidation suy ra
    /// tên field cho thông điệp lỗi từ chính biểu thức này; truyền một <c>Func</c> bọc lại sẽ làm
    /// nó không suy ra được và ném ngay lúc dựng validator — tức là <c>500</c> ở request đầu tiên,
    /// không phải một lỗi lúc build.
    /// </param>
    public static void ApplyTo<T>(AbstractValidator<T> validator, Expression<Func<T, ClaimInput>> selector)
        where T : class
    {
        validator.RuleFor(selector).ChildRules(claim =>
        {
            claim.RuleFor(c => c.Code)
                .NotEmpty().WithMessage("Mã nhận định là bắt buộc.")
                .MaximumLength(20).WithMessage("Mã nhận định tối đa 20 ký tự.")
                .Matches("^[A-Za-z0-9][A-Za-z0-9.\\-]*$")
                .WithMessage("Mã nhận định chỉ gồm chữ, số, dấu chấm và gạch ngang, ví dụ TC3 hoặc R1-04.");

            claim.RuleFor(c => c.Title)
                .NotEmpty().WithMessage("Nội dung nhận định là bắt buộc.")
                .MaximumLength(300).WithMessage("Nội dung nhận định tối đa 300 ký tự.");

            claim.RuleFor(c => c.Category)
                .Must(ClaimCategories.IsValid)
                .WithMessage($"`category` phải là một trong: {string.Join(", ", ClaimCategories.All)}.");

            claim.RuleFor(c => c.ValueType)
                .Must(ClaimValueTypes.IsValid)
                .WithMessage($"`valueType` phải là một trong: {string.Join(", ", ClaimValueTypes.All)}.");

            claim.RuleFor(c => c.Scope)
                .Must(ClaimScopes.IsValid)
                .WithMessage($"`scope` phải là một trong: {string.Join(", ", ClaimScopes.All)}.");

            claim.RuleFor(c => c.ConsequenceScope)
                .Must(ClaimConsequenceScopes.IsValid)
                .WithMessage($"`consequenceScope` phải là một trong: {string.Join(", ", ClaimConsequenceScopes.All)}.");

            claim.RuleFor(c => c.Comparator)
                .Must(ClaimComparators.IsValid)
                .When(c => c.Comparator is not null)
                .WithMessage($"`comparator` phải là một trong: {string.Join(", ", ClaimComparators.All)}.");

            claim.RuleFor(c => c.Tolerance)
                .GreaterThanOrEqualTo(0m).WithMessage("Dung sai phải ≥ 0.");

            claim.RuleFor(c => c.CeilingOnNotMet)
                .Must(CeilingOutcomes.IsValid)
                .When(c => c.CeilingOnNotMet is not null)
                .WithMessage(CeilingMessage);

            claim.RuleFor(c => c.CeilingOnNeedsRevision)
                .Must(CeilingOutcomes.IsValid)
                .When(c => c.CeilingOnNeedsRevision is not null)
                .WithMessage(CeilingMessage);

            claim.RuleFor(c => c.CeilingOnFail)
                .Must(CeilingOutcomes.IsValid)
                .When(c => c.CeilingOnFail is not null)
                .WithMessage(CeilingMessage);

            // Nhận định Level không có "không đạt" theo nghĩa nhị phân — nó có NeedsRevision và
            // Fail. Nhận cả CeilingOnNotMet ở đó sẽ tạo một cột không bao giờ được đọc.
            claim.RuleFor(c => c.CeilingOnNotMet)
                .Null()
                .When(c => c.ValueType == ClaimValueTypes.Level)
                .WithMessage("Nhận định Level dùng `ceilingOnNeedsRevision` và `ceilingOnFail`, không dùng `ceilingOnNotMet`.");

            claim.RuleFor(c => c.CeilingOnNeedsRevision)
                .Null()
                .When(c => c.ValueType != ClaimValueTypes.Level)
                .WithMessage("`ceilingOnNeedsRevision` chỉ áp dụng cho nhận định Level.");

            claim.RuleFor(c => c.CeilingOnFail)
                .Null()
                .When(c => c.ValueType != ClaimValueTypes.Level)
                .WithMessage("`ceilingOnFail` chỉ áp dụng cho nhận định Level.");

            claim.RuleFor(c => c.SortOrder)
                .GreaterThanOrEqualTo(0)
                .When(c => c.SortOrder is not null)
                .WithMessage("`sortOrder` phải ≥ 0.");
        });
    }

    /// <summary>Luật hình dạng của một tập nguồn — dùng bởi lệnh tạo nhận định và lệnh thay nguồn.</summary>
    /// <param name="selector">Biểu thức truy cập thành viên — xem ghi chú ở <see cref="ApplyTo{T}"/>.</param>
    public static void ApplySourceRulesTo<T>(
        AbstractValidator<T> validator,
        Expression<Func<T, IEnumerable<ClaimSourceInput>>> selector)
        where T : class
    {
        validator.RuleFor(selector)
            .Must(sources => sources is null
                || sources.Select(s => s.Source).Distinct().Count() == sources.Count())
            .WithMessage("Mỗi trụ chỉ được xuất hiện một lần trong `sources`.");

        validator.RuleForEach(selector).ChildRules(source =>
        {
            source.RuleFor(s => s.Source)
                .Must(ClaimSourcePillars.IsValid)
                .WithMessage($"`source` phải là một trong: {string.Join(", ", ClaimSourcePillars.All)}.");

            source.RuleFor(s => s.Origin)
                .Must(ClaimSourceOrigins.IsValid)
                .WithMessage($"`origin` phải là một trong: {string.Join(", ", ClaimSourceOrigins.All)}.");

            source.RuleFor(s => s.CheckKey)
                .MaximumLength(50).WithMessage("`checkKey` tối đa 50 ký tự.");

            source.RuleFor(s => s.InputHint)
                .MaximumLength(300).WithMessage("`inputHint` tối đa 300 ký tự.");
        });
    }

    private static readonly string CeilingMessage =
        $"Mức trần phải là một trong: {string.Join(", ", CeilingOutcomes.All)}.";
}

/// <summary>
/// Ghi một <see cref="ClaimInput"/> lên entity. Dùng chung bởi lệnh tạo và lệnh sửa nhận định,
/// nên hai đường ghi không bao giờ bỏ sót cột khác nhau.
/// </summary>
internal static class ClaimWriter
{
    public static void Apply(ClaimDefinition claim, ClaimInput input, int sortOrderFallback)
    {
        claim.Code = input.Code.Trim();
        claim.Category = input.Category;
        claim.Title = input.Title.Trim();
        claim.Description = Trimmed(input.Description);
        claim.GuidanceForTeams = Trimmed(input.GuidanceForTeams);
        claim.ValueType = input.ValueType;
        claim.Scope = input.Scope;
        claim.Comparator = input.Comparator;
        claim.Threshold = input.Threshold;
        claim.Tolerance = input.Tolerance;
        claim.IsCritical = input.IsCritical;
        claim.ConsequenceScope = input.ConsequenceScope;
        claim.CeilingOnNotMet = input.CeilingOnNotMet;
        claim.CeilingOnNeedsRevision = input.CeilingOnNeedsRevision;
        claim.CeilingOnFail = input.CeilingOnFail;
        claim.SortOrder = input.SortOrder ?? sortOrderFallback;
    }

    /// <summary>Ghi một tập nguồn lên nhận định, gộp theo TRỤ — khoá nghiệp vụ của ClaimSources.</summary>
    /// <remarks>
    /// Gộp theo khoá nghiệp vụ chứ không xoá sạch rồi thêm lại: xoá-rồi-thêm sinh một cặp dòng
    /// audit vô nghĩa cho mỗi trụ không đổi (NFR-13 ghi mọi thay đổi), và làm người đọc audit log
    /// tưởng PM đã sửa cả ba trụ khi họ chỉ đổi một ngưỡng.
    /// </remarks>
    public static void ApplySources(
        ClaimDefinition claim,
        IReadOnlyList<ClaimSourceInput> inputs)
    {
        foreach (var input in inputs)
        {
            var source = claim.Sources.FirstOrDefault(s => s.Source == input.Source);

            if (source is null)
            {
                claim.Sources.Add(new ClaimSource
                {
                    Source = input.Source,
                    IsRequired = input.IsRequired,
                    Origin = input.Origin,
                    CheckKey = Trimmed(input.CheckKey),
                    PassThreshold = input.PassThreshold,
                    FailThreshold = input.FailThreshold,
                    InputHint = Trimmed(input.InputHint),
                });

                continue;
            }

            source.IsRequired = input.IsRequired;
            source.Origin = input.Origin;
            source.CheckKey = Trimmed(input.CheckKey);
            source.PassThreshold = input.PassThreshold;
            source.FailThreshold = input.FailThreshold;
            source.InputHint = Trimmed(input.InputHint);
        }

        var keptPillars = inputs.Select(s => s.Source).ToHashSet();

        foreach (var removed in claim.Sources.Where(s => !keptPillars.Contains(s.Source)).ToList())
        {
            claim.Sources.Remove(removed);
        }
    }

    /// <summary>Chuỗi rỗng và chuỗi trắng được coi là "không có", đúng như <c>null</c>.</summary>
    private static string? Trimmed(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
