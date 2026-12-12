using TriAssess.Application.Common.Errors;
using TriAssess.Domain.Framework;

namespace TriAssess.Application.Frameworks.Common;

/// <summary>
/// Hai tiêu chí chấp nhận của FR-FWK-02 mà validator không kiểm được vì chúng cần biết nhận định
/// có <c>Scope</c> gì: <c>CheckKey</c> phải tồn tại trong danh mục, và nhận định
/// <c>Individual</c> không được có nguồn Industry AI (BR-22).
/// </summary>
/// <remarks>
/// Hàm tĩnh chứ không service: nó không đọc database, chỉ so với danh mục ở
/// <see cref="FrameworkCheckKeys"/> và với chính nhận định đang ghi.
/// </remarks>
internal static class ClaimSourceRules
{
    /// <summary>
    /// Kiểm cả tập nguồn của một nhận định.
    /// </summary>
    /// <param name="claimCode">Mã nhận định, để thông điệp lỗi nói rõ nhận định nào.</param>
    /// <param name="claimScope"><see cref="ClaimScopes"/> của nhận định — thứ quyết định BR-22.</param>
    /// <param name="sources">Tập nguồn người gọi gửi lên.</param>
    public static void EnsureValid(
        string claimCode,
        string claimScope,
        IReadOnlyList<ClaimSourceInput> sources)
    {
        foreach (var source in sources)
        {
            EnsureCheckKeyValid(source);
            EnsureNotAiForIndividual(claimCode, claimScope, source);
        }
    }

    /// <summary>
    /// Nguồn <c>Derived</c> phải có <c>CheckKey</c>, và key đó phải nằm trong danh mục.
    /// </summary>
    /// <remarks>
    /// CHECK constraint của database đã ép điều kiện thứ nhất, nhưng lần kiểm ở đây cho mã lỗi
    /// riêng và thông điệp nói đúng nguồn nào — CHECK chỉ là lưới an toàn cho các đường ghi khác
    /// (seeder, sửa tay).
    /// </remarks>
    private static void EnsureCheckKeyValid(ClaimSourceInput source)
    {
        if (source.Origin != ClaimSourceOrigins.Derived)
        {
            return;
        }

        if (string.IsNullOrWhiteSpace(source.CheckKey))
        {
            throw FrameworkErrors.CheckKeyRequired(source.Source);
        }

        if (!FrameworkCheckKeys.IsKnown(source.CheckKey))
        {
            throw FrameworkErrors.CheckKeyUnknown(source.Source, source.CheckKey);
        }
    }

    /// <summary>
    /// BR-22 · Nhận định <c>Individual</c> không được có nguồn Industry AI.
    /// </summary>
    /// <remarks>
    /// Nhận ra "là AI" bằng tiền tố của key, không bằng trụ: trụ Industry gộp cả Analytics và AI,
    /// và Analytics thì VẪN ĐƯỢC dùng cho nhận định cá nhân — A1 của khung 1.1 dùng metric
    /// <c>owned_path_commit_share</c> đúng như vậy. Chặn cả trụ Industry sẽ làm A1 mất trụ thứ ba
    /// và nhận định trung tâm về liêm chính học thuật chỉ còn hai nguồn người.
    /// </remarks>
    private static void EnsureNotAiForIndividual(
        string claimCode,
        string claimScope,
        ClaimSourceInput source)
    {
        if (claimScope != ClaimScopes.Individual) return;

        if (FrameworkCheckKeys.IsAiCheckKey(source.CheckKey))
        {
            throw FrameworkErrors.AiSourceNotAllowedForIndividual(claimCode, source.CheckKey!);
        }
    }
}

/// <summary>
/// Một nguồn bằng chứng mà người gọi gửi lên — FR-FWK-02. Sống ở <c>Common/</c> vì
/// <c>PUT /claims/{id}/sources</c> và lệnh tạo nhận định đều dùng nó.
/// </summary>
/// <param name="Source"><see cref="ClaimSourcePillars"/>.</param>
/// <param name="IsRequired">
/// <c>false</c> = nhận định vẫn tính được khi nguồn này chưa có giá trị (BR-34). Dùng cho nguồn mà
/// hệ thống chưa chắc lấy được số: hiện là các metric chất lượng (<c>line_coverage</c> và nhóm
/// SonarQube), vì hai nguồn đó chưa được nối (SRS §4.1 interface 3 và 4).
/// </param>
/// <param name="Origin"><see cref="ClaimSourceOrigins"/>.</param>
/// <param name="CheckKey">Bắt buộc khi <paramref name="Origin"/> là <c>Derived</c>.</param>
/// <param name="PassThreshold">Chỉ <c>Derived</c> + <c>Level</c>.</param>
/// <param name="FailThreshold">Chỉ <c>Derived</c> + <c>Level</c>.</param>
/// <param name="InputHint">Người ghi nên nhìn vào đâu.</param>
public sealed record ClaimSourceInput(
    string Source,
    bool IsRequired,
    string Origin,
    string? CheckKey,
    decimal? PassThreshold,
    decimal? FailThreshold,
    string? InputHint);
