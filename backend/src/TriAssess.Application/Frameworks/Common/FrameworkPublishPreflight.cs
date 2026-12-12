using Microsoft.EntityFrameworkCore;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Common.Errors;
using TriAssess.Domain.Framework;

namespace TriAssess.Application.Frameworks.Common;

/// <summary>
/// FR-FWK-04 · Kiểm một khung đã đủ điều kiện publish chưa, và LIỆT KÊ từng lý do chưa đủ.
/// </summary>
/// <remarks>
/// <para>
/// Dùng ở HAI chỗ với cùng một bộ luật: <c>GET /frameworks/{id}/publish/preflight</c> trả danh
/// sách lý do để màn hình soạn khung hiện ngay, và <c>POST /frameworks/{id}/publish</c> gọi lại
/// nó rồi từ chối nếu còn lý do. Một bộ luật duy nhất, nên không bao giờ có chuyện preflight nói
/// xanh mà publish lại đỏ.
/// </para>
/// <para>
/// Vì sao liệt kê thay vì từ chối: một khung Hội đồng 1.1 có 25 nhận định và vài chục nguồn. Nếu
/// chỉ trả <i>"khung chưa hợp lệ"</i> thì PM phải tự dò xem ô nào trống, và việc đó mất cả buổi.
/// Đúng tinh thần tiêu chí chấp nhận của FR-FWK-04.
/// </para>
/// </remarks>
public sealed class FrameworkPublishPreflight(IApplicationDbContext db)
{
    public async Task<FrameworkPublishPreflightDto> RunAsync(
        int frameworkId,
        CancellationToken cancellationToken)
    {
        var framework = await db.AssessmentFrameworks
            .AsNoTracking()
            .Include(f => f.Claims).ThenInclude(c => c.Sources)
            .Include(f => f.ScoreComponents)
            .FirstOrDefaultAsync(f => f.Id == frameworkId, cancellationToken)
            ?? throw new NotFoundException("khung đánh giá", frameworkId);

        var blockers = Evaluate(framework);

        return new FrameworkPublishPreflightDto
        {
            FrameworkId = framework.Id,
            Code = framework.Code,
            Version = framework.Version,
            MilestoneType = framework.MilestoneType,
            Status = framework.Status,
            CanPublish = blockers.Count == 0,
            Blockers = blockers,
        };
    }

    /// <summary>
    /// Toàn bộ luật publish, trên một khung đã nạp đủ nhận định, nguồn và thành phần điểm.
    /// </summary>
    /// <remarks>
    /// Hàm tĩnh và thuần: nhờ vậy unit test dựng được một khung trong bộ nhớ rồi kiểm từng luật
    /// mà không cần database.
    /// </remarks>
    public static IReadOnlyList<FrameworkBlockerDto> Evaluate(AssessmentFramework framework)
    {
        var blockers = new List<FrameworkBlockerDto>();

        AddFrameworkLevelBlockers(framework, blockers);

        foreach (var claim in framework.Claims.OrderBy(c => c.SortOrder).ThenBy(c => c.Id))
        {
            AddClaimBlockers(framework, claim, blockers);
        }

        return blockers;
    }

    private static void AddFrameworkLevelBlockers(
        AssessmentFramework framework,
        List<FrameworkBlockerDto> blockers)
    {
        if (framework.AllowsScoreComponents)
        {
            // FR-FWK-04 [v1.1]: khung DefenseCommittee ra kết quả bằng ma trận điểm, nên nó phải
            // có ít nhất một thành phần và tổng trọng số đúng 100 ⚠ bộ thành phần cụ thể chưa
            // được văn bản nào quy định (SRS §5.4 #3).
            if (framework.ScoreComponents.Count == 0)
            {
                blockers.Add(Blocker(
                    BlockerKeys.ScoreComponentsRequired,
                    null,
                    "Khung DefenseCommittee phải có ít nhất một thành phần điểm (FR-FWK-04 [v1.1])."));
            }
            else
            {
                var totalWeight = ScoreComponentRules.TotalWeightOf(
                    framework.ScoreComponents.Select(s => s.WeightPercent));

                if (!ScoreComponentRules.IsWeightSumValid(totalWeight))
                {
                    blockers.Add(Blocker(
                        BlockerKeys.ScoreComponentWeightSumInvalid,
                        null,
                        $"Tổng trọng số các thành phần điểm phải bằng {ScoreComponentRules.TotalWeightPercent}, "
                        + $"hiện là {totalWeight:0.##}."));
                }
            }
        }
        else
        {
            // Khung không ra kết quả bằng điểm mà vẫn có thành phần điểm: dữ liệu không ai đọc,
            // và nó sẽ làm FR-TRI-13 nhầm là mốc này có ma trận điểm.
            if (framework.ScoreComponents.Count > 0)
            {
                blockers.Add(Blocker(
                    BlockerKeys.ScoreComponentsNotAllowed,
                    null,
                    $"Khung {framework.MilestoneType} không được khai thành phần điểm "
                    + "(FR-FWK-01 [v1.1]); xoá chúng trước khi publish."));
            }

            // Khung Review và khung Hội đồng 1.1 ra kết quả bằng nhận định, nên một khung không
            // có nhận định nào là khung không kiểm được gì.
            if (framework.Claims.Count == 0)
            {
                blockers.Add(Blocker(
                    BlockerKeys.ClaimsRequired,
                    null,
                    "Khung phải có ít nhất một nhận định trước khi publish (FR-FWK-04)."));
            }
        }
    }

    private static void AddClaimBlockers(
        AssessmentFramework framework,
        ClaimDefinition claim,
        List<FrameworkBlockerDto> blockers)
    {
        // FR-FWK-04: "Mọi nhận định có ≥ 1 nguồn". Nhận định không nguồn nào sẽ đứng ở Pending
        // suốt buổi hội đồng vì không ai được giao ghi nó.
        if (claim.Sources.Count == 0)
        {
            blockers.Add(Blocker(
                BlockerKeys.ClaimWithoutSource,
                claim.Code,
                "Nhận định chưa khai nguồn bằng chứng nào (FR-FWK-02)."));
        }

        // FR-FWK-04: "nhận định Number/YesNo có toán tử và ngưỡng". Không có chúng thì TRI-2
        // không biết giá trị nào là đạt ⚠ một số ngưỡng chưa chốt (SRS §5.4 #4).
        if (claim.NeedsComparatorAndThreshold)
        {
            if (claim.Comparator is null)
            {
                blockers.Add(Blocker(
                    BlockerKeys.ClaimMissingComparator,
                    claim.Code,
                    $"Nhận định kiểu {claim.ValueType} phải có toán tử so sánh (FR-FWK-04)."));
            }

            if (claim.Threshold is null)
            {
                blockers.Add(Blocker(
                    BlockerKeys.ClaimMissingThreshold,
                    claim.Code,
                    $"Nhận định kiểu {claim.ValueType} phải có ngưỡng (FR-FWK-04)."));
            }
        }

        // FR-FWK-04: "mức trần chỉ có ở khung EligibilityCommittee".
        if (claim.HasAnyCeiling && !framework.AllowsClaimCeilings)
        {
            blockers.Add(Blocker(
                BlockerKeys.ClaimCeilingNotAllowed,
                claim.Code,
                $"Khung {framework.MilestoneType} không được khai mức trần (FR-FWK-04)."));
        }

        foreach (var source in claim.Sources.OrderBy(s => s.Source))
        {
            AddSourceBlockers(claim, source, blockers);
        }
    }

    private static void AddSourceBlockers(
        ClaimDefinition claim,
        ClaimSource source,
        List<FrameworkBlockerDto> blockers)
    {
        if (source.Origin == ClaimSourceOrigins.Derived)
        {
            if (string.IsNullOrWhiteSpace(source.CheckKey))
            {
                blockers.Add(Blocker(
                    BlockerKeys.SourceCheckKeyRequired,
                    claim.Code,
                    $"Nguồn {source.Source} là Derived nên phải có checkKey (FR-FWK-02)."));
            }
            else if (!FrameworkCheckKeys.IsKnown(source.CheckKey))
            {
                blockers.Add(Blocker(
                    BlockerKeys.SourceCheckKeyUnknown,
                    claim.Code,
                    $"checkKey {source.CheckKey} của nguồn {source.Source} không có trong danh mục "
                    + "quy tắc, metric hay kiểm tra AI (FR-FWK-02)."));
            }
        }

        // BR-22 lại được kiểm ở đây, dù FR-FWK-02 đã chặn lúc ghi: một nhận định có thể được đổi
        // Scope từ Team sang Individual SAU khi đã khai nguồn AI, và lúc đó không có request nào
        // đi qua đường kiểm của FR-FWK-02 nữa.
        if (claim.Scope == ClaimScopes.Individual && FrameworkCheckKeys.IsAiCheckKey(source.CheckKey))
        {
            blockers.Add(Blocker(
                BlockerKeys.ClaimIndividualWithAiSource,
                claim.Code,
                $"Nhận định Individual không được dùng kiểm tra AI {source.CheckKey} "
                + "làm nguồn Industry (BR-22)."));
        }
    }

    private static FrameworkBlockerDto Blocker(string key, string? claimCode, string message) =>
        new() { Key = key, ClaimCode = claimCode, Message = message };

    /// <summary>
    /// Khoá của từng lý do — HỢP ĐỒNG với frontend. Frontend bắt theo <c>key</c>, không bắt theo
    /// <c>message</c> (cùng quy ước với mã lỗi, api doc README §1.4).
    /// </summary>
    public static class BlockerKeys
    {
        public const string ClaimsRequired = "CLAIMS_REQUIRED";
        public const string ClaimWithoutSource = "CLAIM_WITHOUT_SOURCE";
        public const string ClaimMissingComparator = "CLAIM_MISSING_COMPARATOR";
        public const string ClaimMissingThreshold = "CLAIM_MISSING_THRESHOLD";
        public const string ClaimCeilingNotAllowed = "CLAIM_CEILING_NOT_ALLOWED";
        public const string ClaimIndividualWithAiSource = "CLAIM_INDIVIDUAL_WITH_AI_SOURCE";
        public const string SourceCheckKeyRequired = "SOURCE_CHECK_KEY_REQUIRED";
        public const string SourceCheckKeyUnknown = "SOURCE_CHECK_KEY_UNKNOWN";
        public const string ScoreComponentsRequired = "SCORE_COMPONENTS_REQUIRED";
        public const string ScoreComponentsNotAllowed = "SCORE_COMPONENTS_NOT_ALLOWED";
        public const string ScoreComponentWeightSumInvalid = "SCORE_COMPONENT_WEIGHT_SUM_INVALID";

        /// <summary>Mọi khoá — dùng bởi test và bởi tài liệu API.</summary>
        public static readonly IReadOnlyList<string> All =
        [
            ClaimsRequired,
            ClaimWithoutSource,
            ClaimMissingComparator,
            ClaimMissingThreshold,
            ClaimCeilingNotAllowed,
            ClaimIndividualWithAiSource,
            SourceCheckKeyRequired,
            SourceCheckKeyUnknown,
            ScoreComponentsRequired,
            ScoreComponentsNotAllowed,
            ScoreComponentWeightSumInvalid,
        ];
    }
}
