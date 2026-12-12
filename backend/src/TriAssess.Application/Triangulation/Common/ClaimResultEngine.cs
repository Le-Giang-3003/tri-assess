using Microsoft.EntityFrameworkCore;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Domain.Framework;
using TriAssess.Domain.Observations;
using TriAssess.Domain.Triangulation;

namespace TriAssess.Application.Triangulation.Common;

/// <summary>
/// FR-TRI-02 · Tính lại kết quả nhận định của một nhóm ở một mốc bằng thuật toán TRI-2.
/// </summary>
/// <remarks>
/// <para>
/// Phục vụ: FR-TRI-01, FR-TRI-02 · Quy tắc: BR-07 · BR-33 · BR-34 · NFR-03 (một nhóm trong 2
/// giây) · NFR-13.
/// </para>
/// <para>
/// <b>Hai bước trong MỘT lần lưu</b>: dẫn xuất quan sát (FR-TRI-01) rồi gộp chúng thành kết quả
/// (FR-TRI-02). Gộp vào một transaction vì bước hai đọc đúng thứ bước một vừa ghi — tách ra sẽ có
/// một khoảng mà quan sát đã mới và kết quả còn cũ, và ma trận truy vết đọc trong khoảng đó sẽ
/// hiện hai nửa của hai thời điểm khác nhau.
/// </para>
/// <para>
/// <b>Lớp này KHÔNG chứa luật đồng thuận nào.</b> Mọi quyết định của TRI-2 nằm ở
/// <see cref="TriangulationAlgorithm"/> của tầng Domain; ở đây chỉ có việc đọc dữ liệu, gọi thuật
/// toán và lưu. Nhờ vậy luật được test mà không cần database, và không có đường nào để một handler
/// lách qua nó.
/// </para>
/// <para>
/// <b>Kết quả <c>Resolved</c> KHÔNG bị tính lại ghi đè</b> — xem
/// <see cref="ClaimResultStatuses.Resolved"/>: quyết định của hội đồng là dữ liệu của người, không
/// phải kết quả của một phép tính. Nhưng verdict và mức trần của nó được tính LẠI từ giá trị hội
/// đồng đã chốt, vì ngưỡng của nhận định có thể vừa đổi.
/// </para>
/// </remarks>
public sealed class ClaimResultEngine(
    IApplicationDbContext db,
    DerivedObservationEngine derivedObservations,
    IDateTimeProvider clock)
{
    /// <summary>
    /// Dẫn xuất rồi tính lại mọi kết quả nhận định của một nhóm ở một mốc, và LƯU.
    /// </summary>
    /// <param name="teamId">Nhóm.</param>
    /// <param name="roundId">Mốc.</param>
    /// <param name="cancellationToken">Token huỷ.</param>
    /// <returns>Mã nhận định có kết quả ĐỔI so với lần tính trước.</returns>
    /// <remarks>
    /// Trả về danh sách mã đã đổi, không trả <c>void</c>: hub realtime của FR-OBS-11 phát sự kiện
    /// <c>ClaimResultsRecomputed</c> kèm đúng danh sách đó, và một sự kiện "có gì đó đổi" buộc mọi
    /// client nạp lại cả ma trận.
    /// </remarks>
    public async Task<IReadOnlyList<string>> RecomputeAsync(
        int teamId,
        int roundId,
        CancellationToken cancellationToken)
    {
        await derivedObservations.DeriveAsync(teamId, roundId, cancellationToken);

        // Lưu quan sát dẫn xuất TRƯỚC khi đọc lại: bước hai truy vấn database, nên các dòng còn
        // nằm trong ChangeTracker sẽ không có trong kết quả truy vấn.
        await db.SaveChangesAsync(cancellationToken);

        var changed = await ComputeAsync(teamId, roundId, cancellationToken);

        await db.SaveChangesAsync(cancellationToken);

        return changed;
    }

    /// <summary>
    /// Tính lại kết quả từ các quan sát ĐÃ CÓ, KHÔNG dẫn xuất và KHÔNG lưu.
    /// </summary>
    /// <remarks>
    /// Tách ra để hai người gọi dùng được: <see cref="RecomputeAsync"/> (có dẫn xuất), và handler
    /// ghi quan sát tay của OBS khi nó muốn tính lại trong CÙNG lần lưu với chính quan sát vừa ghi.
    /// </remarks>
    public async Task<IReadOnlyList<string>> ComputeAsync(
        int teamId,
        int roundId,
        CancellationToken cancellationToken)
    {
        var claims = await ReadClaimsAsync(roundId, cancellationToken);
        if (claims.Count == 0) return [];

        var observations = await db.ClaimObservations
            .AsNoTracking()
            .Where(o => o.TeamId == teamId && o.RoundId == roundId)
            .Select(o => new
            {
                o.ClaimDefinitionId,
                o.StudentId,
                o.Source,
                o.Status,
                o.Value,
            })
            .ToListAsync(cancellationToken);

        var existing = await db.ClaimResults
            .Where(r => r.TeamId == teamId && r.RoundId == roundId)
            .ToListAsync(cancellationToken);

        var byKey = existing.ToDictionary(r => (r.ClaimDefinitionId, r.StudentId));
        var studentIds = await db.TeamMembers
            .AsNoTracking()
            .Where(m => m.TeamId == teamId)
            .Select(m => m.StudentId)
            .ToListAsync(cancellationToken);

        var changed = new List<string>();

        foreach (var claim in claims)
        {
            var scopes = claim.Scope == ClaimScopes.Individual
                ? studentIds.Select(id => (int?)id).ToList()
                : [null];

            foreach (var studentId in scopes)
            {
                // CHỈ quan sát đã CHỐT đi vào thuật toán: một dòng `Declared` là lời tự khai của
                // nhóm chưa qua GVHD (ClaimObservationStatuses.IsSettled), và tính nó như đã chốt
                // nghĩa là lời khai đi thẳng vào kết quả.
                var facts = observations
                    .Where(o => o.ClaimDefinitionId == claim.Definition.ClaimDefinitionId
                        && o.StudentId == studentId
                        && (ClaimObservationStatuses.IsSettled(o.Status)
                            || o.Status == ClaimObservationStatuses.Unavailable))
                    .Select(o => new ClaimObservationFact(
                        o.Source,
                        o.Status == ClaimObservationStatuses.Unavailable ? null : o.Value))
                    .ToList();

                var outcome = TriangulationAlgorithm.Compute(claim.Definition, facts);

                if (Apply(byKey, claim, studentId, outcome, teamId, roundId))
                {
                    changed.Add(claim.Definition.Code);
                }
            }
        }

        return changed.Distinct().ToList();
    }

    /// <summary>
    /// Ghi kết quả vào dòng tương ứng; trả <c>true</c> khi có gì đổi.
    /// </summary>
    /// <remarks>
    /// Một dòng <c>Resolved</c> giữ nguyên trạng thái, giá trị cuối và dấu vết người chốt, nhưng
    /// verdict và mức trần được tính LẠI: ngưỡng của nhận định là dữ liệu PM sửa được (NFR-21),
    /// nên một lần đổi ngưỡng phải phản ánh vào hệ quả của giá trị đã chốt — còn chính giá trị đó
    /// thì không ai được sửa thay hội đồng.
    /// </remarks>
    private bool Apply(
        Dictionary<(int ClaimDefinitionId, int? StudentId), ClaimResult> byKey,
        TriangulatedClaimRow claim,
        int? studentId,
        TriangulationOutcome outcome,
        int teamId,
        int roundId)
    {
        var key = (claim.Definition.ClaimDefinitionId, studentId);

        if (!byKey.TryGetValue(key, out var result))
        {
            result = new ClaimResult
            {
                TeamId = teamId,
                RoundId = roundId,
                ClaimDefinitionId = claim.Definition.ClaimDefinitionId,
                StudentId = studentId,
            };

            db.ClaimResults.Add(result);
            byKey[key] = result;

            Write(result, outcome);

            return true;
        }

        if (result.IsResolved)
        {
            // Tính lại hệ quả của giá trị hội đồng đã chốt, giữ nguyên chính giá trị đó.
            var resolved = TriangulationAlgorithm.Verdict(
                claim.Definition,
                new TriangulationOutcome
                {
                    Status = ClaimResultStatuses.Resolved,
                    SourceCount = outcome.SourceCount,
                    Spread = outcome.Spread,
                    FinalValue = result.FinalValue,
                    FinalValueSource = result.FinalValueSource,
                });

            var verdictChanged = result.Verdict != resolved.Verdict || result.Ceiling != resolved.Ceiling;

            result.Verdict = resolved.Verdict;
            result.Ceiling = resolved.Ceiling;
            result.SourceCount = outcome.SourceCount;
            result.Spread = outcome.Spread;
            result.AlgorithmVersion = TriangulationAlgorithm.Version;
            result.ComputedAt = clock.UtcNow;

            return verdictChanged;
        }

        var hasChanged = result.Status != outcome.Status
            || result.FinalValue != outcome.FinalValue
            || result.Verdict != outcome.Verdict
            || result.Ceiling != outcome.Ceiling
            || result.InsufficientEvidence != outcome.InsufficientEvidence;

        Write(result, outcome);

        return hasChanged;
    }

    /// <summary>Chép kết quả thuật toán vào entity.</summary>
    private void Write(ClaimResult result, TriangulationOutcome outcome)
    {
        result.Status = outcome.Status;
        result.SourceCount = outcome.SourceCount;
        result.Spread = outcome.Spread;
        result.FinalValue = outcome.FinalValue;
        result.FinalValueSource = outcome.FinalValueSource;
        result.Verdict = outcome.Verdict;
        result.Ceiling = outcome.Ceiling;
        result.InsufficientEvidence = outcome.InsufficientEvidence;
        result.AlgorithmVersion = TriangulationAlgorithm.Version;
        result.ComputedAt = clock.UtcNow;
    }

    /// <summary>
    /// Nhận định của khung đã gắn vào mốc, kèm các trụ BẮT BUỘC của từng nhận định.
    /// </summary>
    /// <remarks>
    /// Trụ bắt buộc đến từ <c>ClaimSources.IsRequired</c> và là đầu vào của bước 2 trong TRI-2:
    /// thiếu một trụ bắt buộc thì kết quả đứng ở <c>Pending</c> dù các trụ khác đã đồng thuận.
    /// </remarks>
    private async Task<IReadOnlyList<TriangulatedClaimRow>> ReadClaimsAsync(
        int roundId,
        CancellationToken cancellationToken)
    {
        var frameworkId = await db.AssessmentRounds
            .AsNoTracking()
            .Where(r => r.Id == roundId)
            .Select(r => r.FrameworkId)
            .FirstOrDefaultAsync(cancellationToken);

        if (frameworkId is null) return [];

        var definitions = await db.ClaimDefinitions
            .AsNoTracking()
            .Where(c => c.FrameworkId == frameworkId)
            .Select(c => new
            {
                c.Id,
                c.Code,
                c.ValueType,
                c.Scope,
                c.Comparator,
                c.Threshold,
                c.Tolerance,
                c.CeilingOnNotMet,
                c.CeilingOnNeedsRevision,
                c.CeilingOnFail,
                c.ConsequenceScope,
                c.Category,
                c.IsCritical,
                c.Title,
                c.SortOrder,
            })
            .OrderBy(c => c.SortOrder)
            .ThenBy(c => c.Code)
            .ToListAsync(cancellationToken);

        var claimIds = definitions.Select(d => d.Id).ToList();

        var requiredSources = await db.ClaimSources
            .AsNoTracking()
            .Where(s => claimIds.Contains(s.ClaimDefinitionId) && s.IsRequired)
            .Select(s => new { s.ClaimDefinitionId, s.Source })
            .ToListAsync(cancellationToken);

        var requiredByClaim = requiredSources
            .GroupBy(s => s.ClaimDefinitionId)
            .ToDictionary(g => g.Key, g => g.Select(s => s.Source).ToList());

        return definitions
            .Select(d => new TriangulatedClaimRow(
                new TriangulatedClaim(
                    d.Id,
                    d.Code,
                    d.ValueType,
                    d.Comparator,
                    d.Threshold,
                    d.Tolerance,
                    d.CeilingOnNotMet,
                    d.CeilingOnNeedsRevision,
                    d.CeilingOnFail,
                    requiredByClaim.GetValueOrDefault(d.Id, [])),
                d.Scope,
                d.ConsequenceScope,
                d.Category,
                d.IsCritical,
                d.Title,
                d.SortOrder))
            .ToList();
    }
}

/// <summary>
/// Một nhận định của khung: phần thuật toán cần (<see cref="Definition"/>) cộng phần chỉ giao diện
/// và FR-TRI-05 cần.
/// </summary>
/// <remarks>
/// Hai nửa tách nhau có chủ ý: <see cref="TriangulatedClaim"/> là thứ thuật toán nhận, và nó
/// KHÔNG mang <c>ConsequenceScope</c> hay <c>Title</c> — TRI-2 không được biết mức trần áp lên ai,
/// vì đó là việc của FR-TRI-05.
/// </remarks>
/// <param name="Definition">Phần thuật toán TRI-2 nhận.</param>
/// <param name="Scope"><c>Team</c> · <c>Individual</c> — nhận định được chấm ở cấp nào.</param>
/// <param name="ConsequenceScope">Mức trần áp lên nhóm hay lên sinh viên (BR-35).</param>
/// <param name="Category"><c>Condition</c> · <c>Criterion</c>.</param>
/// <param name="IsCritical">Nhận định then chốt của khung 1.1.</param>
/// <param name="Title">Nội dung nhận định — cho ma trận truy vết.</param>
/// <param name="SortOrder">Thứ tự hiện.</param>
public sealed record TriangulatedClaimRow(
    TriangulatedClaim Definition,
    string Scope,
    string ConsequenceScope,
    string Category,
    bool IsCritical,
    string Title,
    int SortOrder);
