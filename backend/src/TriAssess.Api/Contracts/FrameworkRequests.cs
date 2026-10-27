using TriAssess.Application.Common.Models;
using TriAssess.Application.Frameworks.Commands;
using TriAssess.Application.Frameworks.Common;

namespace TriAssess.Api.Contracts;

// Hình dạng ĐẦU VÀO của module FWK — docs/api/fwk.md. Chúng sống ở tầng Api vì chúng là hợp đồng
// HTTP: binding từ query string và từ body JSON. Command của Application nhận kiểu riêng của nó,
// nên entity không bao giờ là tham số và client không gửi được field nó không có quyền đổi
// (CLAUDE.md §2.3).

/// <summary>Query của <c>GET /frameworks</c>.</summary>
public sealed record ListFrameworksRequest
{
    /// <summary>Tìm trong mã và tên khung.</summary>
    public string? Q { get; init; }

    /// <summary>
    /// <c>ScopeReview</c> · <c>DesignReview</c> · <c>EligibilityCommittee</c> ·
    /// <c>DefenseCommittee</c>. KHÔNG nhận <c>SecondDefense</c>.
    /// </summary>
    public string? MilestoneType { get; init; }

    /// <summary><c>Draft</c> · <c>Published</c> · <c>Archived</c>.</summary>
    public string? Status { get; init; }

    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = Paging.DefaultPageSize;

    /// <summary><c>code</c> · <c>version</c> · <c>publishedAt</c> · <c>createdAt</c>, thêm <c>-</c> để giảm dần.</summary>
    public string? Sort { get; init; }
}

/// <summary>Body của <c>POST /frameworks</c>.</summary>
public sealed record CreateFrameworkRequest
{
    /// <summary>Ví dụ <c>SE-COMMITTEE-1.1</c>. Khoá nghiệp vụ, server lưu CHỮ HOA.</summary>
    public string? Code { get; init; }

    /// <summary>Một trong bốn loại mốc có khung riêng. Mốc <c>SecondDefense</c> không có khung.</summary>
    public string? MilestoneType { get; init; }

    public string? Name { get; init; }

    /// <summary>Văn bản căn cứ, ví dụ <i>Syllabus SEP490 ID 14085</i>.</summary>
    public string? SourceDocument { get; init; }

    /// <summary>Ngưỡng điểm tổng để <c>Pass</c>. CHỈ khung <c>DefenseCommittee</c>.</summary>
    public decimal? PassScoreThreshold { get; init; }
}

/// <summary>Body của <c>PATCH /frameworks/{id}</c>. Field <c>null</c> = KHÔNG ĐỔI.</summary>
public sealed record UpdateFrameworkRequest
{
    public string? Name { get; init; }

    public string? SourceDocument { get; init; }

    /// <summary>
    /// <c>true</c> để GỠ văn bản căn cứ. Cần cờ riêng vì <c>null</c> đã mang nghĩa "không đổi".
    /// </summary>
    public bool ClearSourceDocument { get; init; }

    public decimal? PassScoreThreshold { get; init; }

    /// <summary><c>true</c> để GỠ ngưỡng điểm tổng.</summary>
    public bool ClearPassScoreThreshold { get; init; }
}

/// <summary>
/// Body của <c>POST /frameworks/{id}/claims</c> và <c>PUT /claims/{claimId}</c>. Một hình dạng
/// cho cả tạo và sửa — lệnh sửa là thay CẢ định nghĩa.
/// </summary>
public sealed record ClaimRequest
{
    /// <summary>Ví dụ <c>TC3</c>, <c>R1-04</c>. Duy nhất trong khung.</summary>
    public string? Code { get; init; }

    /// <summary><c>Condition</c> · <c>Criterion</c>.</summary>
    public string? Category { get; init; }

    public string? Title { get; init; }

    public string? Description { get; init; }

    /// <summary>Nhóm cần chuẩn bị gì — hiện trên màn hình ghi nhận.</summary>
    public string? GuidanceForTeams { get; init; }

    /// <summary><c>Level</c> · <c>YesNo</c> · <c>Number</c>.</summary>
    public string? ValueType { get; init; }

    /// <summary>Nhận định được ĐÁNH GIÁ ở cấp nào: <c>Team</c> · <c>Individual</c>.</summary>
    public string? Scope { get; init; }

    /// <summary><c>Gte</c> · <c>Lte</c>. Không gửi ở nhận định <c>Level</c>.</summary>
    public string? Comparator { get; init; }

    public decimal? Threshold { get; init; }

    /// <summary>Chênh lệch tối đa giữa các nguồn vẫn tính là đồng thuận. Bỏ trống = 0.</summary>
    public decimal Tolerance { get; init; }

    public bool IsCritical { get; init; }

    /// <summary>
    /// Mức trần ÁP LÊN AI: <c>Team</c> · <c>Student</c>. Bỏ trống = <c>Team</c>. Khác
    /// <see cref="Scope"/> — xem docs/api/fwk.md.
    /// </summary>
    public string? ConsequenceScope { get; init; }

    /// <summary>Chỉ nhận định YesNo/Number, và chỉ khung <c>EligibilityCommittee</c>.</summary>
    public string? CeilingOnNotMet { get; init; }

    /// <summary>Chỉ nhận định <c>Level</c>, và chỉ khung <c>EligibilityCommittee</c>.</summary>
    public string? CeilingOnNeedsRevision { get; init; }

    /// <summary>Chỉ nhận định <c>Level</c>, và chỉ khung <c>EligibilityCommittee</c>.</summary>
    public string? CeilingOnFail { get; init; }

    /// <summary>Bỏ trống thì nhận định xếp xuống cuối khung.</summary>
    public int? SortOrder { get; init; }

    /// <summary>
    /// Tập nguồn bằng chứng — CHỈ đọc ở <c>POST .../claims</c>, để một nhận định dựng xong trong
    /// một request. Lệnh <c>PUT /claims/{claimId}</c> BỎ QUA field này; sửa nguồn qua
    /// <c>PUT /claims/{claimId}/sources</c>.
    /// </summary>
    public IReadOnlyList<ClaimSourceRequest>? Sources { get; init; }
}

/// <summary>Một nguồn bằng chứng — body của <c>PUT /claims/{claimId}/sources</c>.</summary>
public sealed record ClaimSourceRequest
{
    /// <summary><c>Internal</c> · <c>External</c> · <c>Industry</c>.</summary>
    public string? Source { get; init; }

    /// <summary>Bỏ trống = <c>false</c>: nhận định vẫn tính được khi nguồn này chưa có giá trị (BR-34).</summary>
    public bool IsRequired { get; init; }

    /// <summary><c>Manual</c> · <c>Derived</c>.</summary>
    public string? Origin { get; init; }

    /// <summary>Bắt buộc khi <see cref="Origin"/> là <c>Derived</c>. Phải có trong danh mục.</summary>
    public string? CheckKey { get; init; }

    /// <summary>Chỉ <c>Derived</c> + <c>Level</c>: giá trị số quy thành <c>Pass</c> từ mức này.</summary>
    public decimal? PassThreshold { get; init; }

    public decimal? FailThreshold { get; init; }

    /// <summary>Người ghi nên nhìn vào đâu.</summary>
    public string? InputHint { get; init; }
}

/// <summary>Body của <c>PUT /claims/{claimId}/sources</c>. Thay CẢ TẬP.</summary>
public sealed record ReplaceClaimSourcesRequest
{
    public IReadOnlyList<ClaimSourceRequest>? Sources { get; init; }
}

/// <summary>Body của <c>PUT /claims/{claimId}/standard-refs</c>. Thay CẢ TẬP.</summary>
public sealed record ReplaceClaimStandardRefsRequest
{
    public IReadOnlyList<ClaimStandardRefRequest>? StandardRefs { get; init; }
}

/// <summary>Một dòng neo tiêu chuẩn.</summary>
public sealed record ClaimStandardRefRequest
{
    /// <summary>Ví dụ <c>ISO/IEC 25010:2023</c>, <c>Syllabus SEP490 ID 14085</c>.</summary>
    public string? Standard { get; init; }

    /// <summary>Điều khoản hoặc mục.</summary>
    public string? Reference { get; init; }

    public string? Note { get; init; }
}

/// <summary>Body của <c>PUT /frameworks/{id}/score-components</c>. Thay CẢ BỘ.</summary>
public sealed record ReplaceScoreComponentsRequest
{
    public IReadOnlyList<ScoreComponentRequest>? Components { get; init; }
}

/// <summary>Một thành phần của ma trận điểm.</summary>
public sealed record ScoreComponentRequest
{
    public string? Code { get; init; }
    public string? Name { get; init; }
    public string? Description { get; init; }

    /// <summary>Điểm tối đa, &gt; 0.</summary>
    public decimal MaxScore { get; init; }

    /// <summary>Trọng số; tổng cả bộ phải bằng 100.</summary>
    public decimal WeightPercent { get; init; }

    /// <summary><c>Team</c> · <c>Individual</c>.</summary>
    public string? ScoreScope { get; init; }

    /// <summary>Điểm sàn, ≤ <see cref="MaxScore"/>. Bỏ trống = không có sàn.</summary>
    public decimal? PassFloor { get; init; }

    /// <summary>Bỏ trống thì xếp theo đúng thứ tự trong request.</summary>
    public int? DisplayOrder { get; init; }
}

/// <summary>Body của <c>POST /frameworks/{id}/versions</c>. Cả hai field tuỳ chọn.</summary>
public sealed record CreateFrameworkVersionRequest
{
    /// <summary>Bỏ trống thì giữ tên của phiên bản nguồn.</summary>
    public string? Name { get; init; }

    /// <summary>Bỏ trống thì giữ văn bản căn cứ của phiên bản nguồn.</summary>
    public string? SourceDocument { get; init; }
}

/// <summary>
/// Chuyển request của HTTP sang input của Application.
/// </summary>
/// <remarks>
/// Field bắt buộc được map thành <c>string.Empty</c> khi client bỏ trống, để FluentValidation báo
/// lỗi theo ĐÚNG TÊN FIELD thay vì để model binder trả một thông điệp chung không nói field nào.
/// Cùng quy ước với <c>AcademicRequestMapping</c>.
/// </remarks>
internal static class FrameworkRequestMapping
{
    public static ClaimInput ToInput(this ClaimRequest request) => new(
        request.Code ?? string.Empty,
        request.Category ?? string.Empty,
        request.Title ?? string.Empty,
        request.Description,
        request.GuidanceForTeams,
        request.ValueType ?? string.Empty,
        request.Scope ?? string.Empty,
        request.Comparator,
        request.Threshold,
        request.Tolerance,
        request.IsCritical,
        request.ConsequenceScope ?? ClaimConsequenceScopeDefault,
        request.CeilingOnNotMet,
        request.CeilingOnNeedsRevision,
        request.CeilingOnFail,
        request.SortOrder);

    public static IReadOnlyList<ClaimSourceInput> ToInputs(
        this IReadOnlyList<ClaimSourceRequest>? sources) =>
        sources?
            .Select(s => new ClaimSourceInput(
                s.Source ?? string.Empty,
                s.IsRequired,
                s.Origin ?? string.Empty,
                s.CheckKey,
                s.PassThreshold,
                s.FailThreshold,
                s.InputHint))
            .ToList()
        ?? [];

    public static IReadOnlyList<ClaimStandardRefInput> ToInputs(
        this IReadOnlyList<ClaimStandardRefRequest>? standardRefs) =>
        standardRefs?
            .Select(r => new ClaimStandardRefInput(
                r.Standard ?? string.Empty,
                r.Reference ?? string.Empty,
                r.Note))
            .ToList()
        ?? [];

    public static IReadOnlyList<ScoreComponentInput> ToInputs(
        this IReadOnlyList<ScoreComponentRequest>? components) =>
        components?
            .Select(c => new ScoreComponentInput(
                c.Code ?? string.Empty,
                c.Name ?? string.Empty,
                c.Description,
                c.MaxScore,
                c.WeightPercent,
                c.ScoreScope ?? string.Empty,
                c.PassFloor,
                c.DisplayOrder))
            .ToList()
        ?? [];

    /// <summary>
    /// Bỏ trống <c>consequenceScope</c> thì mặc định <c>Team</c> — đúng default của cột trong
    /// database (Database Design §5.2) và đúng giá trị của 20 trong 25 nhận định khung 1.1.
    /// </summary>
    private const string ClaimConsequenceScopeDefault = "Team";
}
