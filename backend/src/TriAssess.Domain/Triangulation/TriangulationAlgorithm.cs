using TriAssess.Domain.Framework;

namespace TriAssess.Domain.Triangulation;

/// <summary>
/// Thuật toán đồng thuận <b>TRI-2</b> — gộp quan sát của ba trụ thành MỘT kết quả nhận định, và
/// <b>không bao giờ</b> bình quân ba trụ thành một điểm (FR-TRI-02, SRS §3.12.1).
/// </summary>
/// <remarks>
/// <para>
/// Phục vụ: FR-TRI-02, FR-TRI-05 · Quy tắc: BR-07 (ba trụ trên cùng một nhận định) · BR-33
/// (đồng thuận thì giá trị External thắng) · BR-34 (nguồn không có số liệu thì BỎ QUA, không
/// phạt nhóm) · BR-41 (xác minh một phần).
/// </para>
/// <para>
/// <b>Đây là lõi của cả đề tài</b>, nên nó là một kiểu riêng, thuần, không truy vấn gì và test
/// được trực tiếp (CLAUDE.md §2.4). Mọi thứ nó cần đến từ hai tham số; không có đường nào để một
/// handler lỡ đưa vào đây một phép tính riêng.
/// </para>
/// <para>
/// <b>Ba điều dễ làm sai, và cả ba đều phá mô hình ba trụ:</b>
/// </para>
/// <list type="number">
/// <item>
/// <b>Bình quân.</b> Hai trụ nói <c>Pass</c> và một trụ nói <c>Fail</c> KHÔNG phải
/// <c>NeedsRevision</c>; đó là một <see cref="ClaimResultStatuses.Conflict"/> mà hội đồng phải
/// đọc minh chứng rồi chốt (FR-TRI-04). Bình quân làm mất chính thứ đề tài muốn đo.
/// </item>
/// <item>
/// <b>Coi <i>Unavailable</i> là 0.</b> BR-34 nói rõ một nguồn không có số liệu là <i>thiếu bằng
/// chứng</i>. Quy nó thành 0 là phạt nhóm vì công cụ lỗi hoặc vì Admin tắt AI.
/// </item>
/// <item>
/// <b>Lấy giá trị của trụ nào cũng được khi đã đồng thuận.</b> BR-33 chỉ định trụ
/// <c>External</c>: nó là phán định của người đọc hồ sơ lần đầu, và nó phải là giá trị đi vào
/// quyết định — kể cả khi các trụ bằng nhau, vì <i>bằng nhau theo dung sai</i> không có nghĩa là
/// bằng nhau.
/// </item>
/// </list>
/// </remarks>
public static class TriangulationAlgorithm
{
    /// <summary>
    /// Phiên bản thuật toán, lưu vào <see cref="ClaimResult.AlgorithmVersion"/> của từng kết quả.
    /// </summary>
    /// <remarks>
    /// <b>Tăng khi bất kỳ bước nào ở <see cref="Compute"/> đổi.</b> Một kết quả không nói nó được
    /// tính bằng luật nào thì về sau không ai giải thích được vì sao hai kỳ cho hai kết quả khác
    /// nhau trên cùng dữ liệu — và FR-TRI-02 yêu cầu lưu nó chính vì vậy.
    /// </remarks>
    public const string Version = "TRI-2/v1";

    /// <summary>
    /// Tính kết quả của MỘT nhận định cho MỘT phạm vi (cả nhóm, hoặc một sinh viên).
    /// </summary>
    /// <param name="claim">Định nghĩa nhận định: kiểu giá trị, toán tử, ngưỡng, dung sai, mức trần.</param>
    /// <param name="observations">
    /// Quan sát của các trụ cho đúng phạm vi đó. Dòng chưa chốt (<c>Declared</c>) KHÔNG được đưa
    /// vào — lọc ở phía gọi, vì <see cref="ClaimObservationFact"/> không mang trạng thái.
    /// </param>
    /// <remarks>
    /// Tám bước theo đúng SRS §3.12.1, và thứ tự của chúng có ý nghĩa: bước 2 phải chạy TRƯỚC
    /// bước 3, nếu không thì một nhận định thiếu nguồn bắt buộc sẽ ra
    /// <see cref="ClaimResultStatuses.SingleSource"/> và đi vào quyết định như một kết quả đầy đủ.
    /// </remarks>
    public static TriangulationOutcome Compute(
        TriangulatedClaim claim,
        IReadOnlyCollection<ClaimObservationFact> observations)
    {
        // Bước 1–2 · BR-34: nguồn không có số liệu bị BỎ QUA, không quy thành 0.
        var available = observations.Where(o => o.Value is not null).ToList();

        var missingRequired = claim.RequiredSources
            .Where(required => !available.Any(o => o.Source == required))
            .ToList();

        if (available.Count == 0 || missingRequired.Count > 0)
        {
            // `Insufficient evidence` là nhãn giao diện của BR-34, và nó chỉ đúng khi nguyên nhân
            // là một nguồn ĐÃ CHẠY nhưng không có số liệu — khác hẳn với "chưa ai ghi gì".
            var unavailableSources = observations
                .Where(o => o.Value is null)
                .Select(o => o.Source)
                .Distinct()
                .ToList();

            return new TriangulationOutcome
            {
                Status = ClaimResultStatuses.Pending,
                SourceCount = available.Count,
                MissingRequiredSources = missingRequired,
                UnavailableSources = unavailableSources,
                InsufficientEvidence = unavailableSources.Count > 0,
            };
        }

        var values = available.Select(o => o.Value!.Value).ToList();
        var spread = values.Max() - values.Min();

        // Bước 3 · Một nguồn duy nhất: không có gì để đối chiếu, nhưng kết quả vẫn dùng được.
        if (available.Count == 1)
        {
            return Verdict(
                claim,
                new TriangulationOutcome
                {
                    Status = ClaimResultStatuses.SingleSource,
                    SourceCount = 1,
                    Spread = 0m,
                    FinalValue = values[0],
                    FinalValueSource = available[0].Source,
                });
        }

        // Bước 4 · So sánh. Dung sai CHỈ áp cho nhận định số: với Level và YesNo, "gần bằng" không
        // có nghĩa — `NeedsRevision` không phải một `Pass` lệch 1 đơn vị.
        var tolerance = claim.ValueType == ClaimValueTypes.Number ? claim.Tolerance : 0m;

        if (spread > tolerance)
        {
            // Bước 6 · Giá trị cuối để TRỐNG tới khi hội đồng chốt (FR-TRI-04): chọn sẵn một trụ ở
            // đây là tự quyết định thay hội đồng đúng thứ họ phải quyết định.
            return new TriangulationOutcome
            {
                Status = ClaimResultStatuses.Conflict,
                SourceCount = available.Count,
                Spread = spread,
            };
        }

        // Bước 5 · BR-33: đồng thuận thì giá trị của trụ External là giá trị cuối. Không có trụ
        // External trong nhóm quan sát (ví dụ nhận định chỉ có Internal + Industry) thì lấy trụ
        // theo thứ tự ba trụ — mọi giá trị đã nằm trong dung sai nên lựa chọn nào cũng cho cùng
        // verdict, nhưng thứ tự phải TIỀN ĐỊNH để hai lần tính cho cùng một con số.
        var preferred =
            available.FirstOrDefault(o => o.Source == ClaimSourcePillars.External)
            ?? available.FirstOrDefault(o => o.Source == ClaimSourcePillars.Internal)
            ?? available[0];

        return Verdict(
            claim,
            new TriangulationOutcome
            {
                Status = ClaimResultStatuses.Consistent,
                SourceCount = available.Count,
                Spread = spread,
                FinalValue = preferred.Value,
                FinalValueSource = preferred.Source,
            });
    }

    /// <summary>
    /// Bước 7 · Áp toán tử và ngưỡng lên giá trị cuối để ra <i>verdict</i> và <i>mức trần</i>.
    /// </summary>
    /// <remarks>
    /// Tách thành hàm riêng và công khai vì FR-TRI-04 dùng lại nó: khi hội đồng chốt một
    /// <see cref="ClaimResultStatuses.Conflict"/> thì verdict và mức trần phải được tính bằng
    /// ĐÚNG phép tính này, không phải một bản chép tay ở handler giải quyết xung đột.
    /// </remarks>
    public static TriangulationOutcome Verdict(TriangulatedClaim claim, TriangulationOutcome outcome)
    {
        if (outcome.FinalValue is not { } value) return outcome;

        var verdict = claim.ValueType switch
        {
            ClaimValueTypes.Level => value switch
            {
                >= ClaimValueCoding.LevelPass => ClaimVerdicts.Met,
                >= ClaimValueCoding.LevelNeedsRevision => ClaimVerdicts.NeedsRevision,
                _ => ClaimVerdicts.NotMet,
            },

            // Thiếu toán tử hoặc ngưỡng thì KHÔNG đoán: FR-FWK-04 đã chặn việc publish một khung
            // như vậy, nên tới đây mà vẫn thiếu là dữ liệu hỏng — và một verdict đoán ra sẽ đi vào
            // quyết định của hội đồng mà không ai biết nó dựa trên gì.
            _ => (claim.Comparator, claim.Threshold) switch
            {
                (ClaimComparators.Gte, { } threshold) =>
                    value >= threshold ? ClaimVerdicts.Met : ClaimVerdicts.NotMet,
                (ClaimComparators.Lte, { } threshold) =>
                    value <= threshold ? ClaimVerdicts.Met : ClaimVerdicts.NotMet,
                _ => null,
            },
        };

        return outcome with
        {
            Verdict = verdict,
            Ceiling = CeilingFor(claim, verdict),
        };
    }

    /// <summary>
    /// Mức trần mà verdict này kéo theo; <c>null</c> khi nhận định đạt, hoặc khi nó không khai mức
    /// trần nào (nhận định của khung Review 1 và Review 2).
    /// </summary>
    private static string? CeilingFor(TriangulatedClaim claim, string? verdict) => verdict switch
    {
        ClaimVerdicts.NeedsRevision => claim.CeilingOnNeedsRevision,

        // Nhận định Level dùng cột `CeilingOnFail`, YesNo và Number dùng `CeilingOnNotMet`: hai
        // cột riêng vì cùng một mức "không đạt" có thể kéo theo hai hệ quả khác nhau tuỳ cách đo.
        ClaimVerdicts.NotMet => claim.ValueType == ClaimValueTypes.Level
            ? claim.CeilingOnFail
            : claim.CeilingOnNotMet,

        _ => null,
    };
}

/// <summary>
/// Phần định nghĩa nhận định mà TRI-2 cần — bản phẳng của <see cref="ClaimDefinition"/>.
/// </summary>
/// <remarks>
/// Là một record riêng chứ không nhận thẳng <see cref="ClaimDefinition"/>: nhờ vậy thuật toán
/// không phụ thuộc vào entity và test dựng được một ca bằng một dòng, không phải dựng cả khung.
/// </remarks>
/// <param name="ClaimDefinitionId">Khoá của nhận định.</param>
/// <param name="Code">Mã, ví dụ <c>B1</c>.</param>
/// <param name="ValueType"><see cref="ClaimValueTypes"/>.</param>
/// <param name="Comparator"><see cref="ClaimComparators"/>; <c>null</c> với nhận định mức.</param>
/// <param name="Threshold">Ngưỡng; <c>null</c> với nhận định mức.</param>
/// <param name="Tolerance">Chênh lệch tối đa vẫn tính đồng thuận. CHỈ áp cho nhận định số.</param>
/// <param name="CeilingOnNotMet">Mức trần khi YesNo/Number không đạt.</param>
/// <param name="CeilingOnNeedsRevision">Mức trần khi Level là <c>NeedsRevision</c>.</param>
/// <param name="CeilingOnFail">Mức trần khi Level là <c>Fail</c>.</param>
/// <param name="RequiredSources">
/// Trụ BẮT BUỘC phải có giá trị; thiếu một trụ trong đó thì kết quả đứng ở
/// <see cref="ClaimResultStatuses.Pending"/> (FR-TRI-02 bước 2).
/// </param>
public sealed record TriangulatedClaim(
    int ClaimDefinitionId,
    string Code,
    string ValueType,
    string? Comparator,
    decimal? Threshold,
    decimal Tolerance,
    string? CeilingOnNotMet,
    string? CeilingOnNeedsRevision,
    string? CeilingOnFail,
    IReadOnlyCollection<string> RequiredSources);

/// <summary>Một trụ nói gì — bản phẳng của <c>ClaimObservations</c> cho TRI-2.</summary>
/// <param name="Source"><see cref="ClaimSourcePillars"/>.</param>
/// <param name="Value">
/// Giá trị đã mã hoá; <c>null</c> nghĩa là nguồn này KHÔNG có số liệu (BR-34) — thuật toán bỏ qua
/// nó khi đối chiếu nhưng vẫn dùng nó để biết nhãn <i>Insufficient evidence</i> có đúng không.
/// </param>
public sealed record ClaimObservationFact(string Source, decimal? Value);

/// <summary>Kết quả TRI-2 của một nhận định — thứ được lưu vào <see cref="ClaimResult"/>.</summary>
public sealed record TriangulationOutcome
{
    /// <summary><see cref="ClaimResultStatuses"/>.</summary>
    public required string Status { get; init; }

    /// <summary>Số trụ CÓ số liệu — mẫu số của mọi phép đối chiếu.</summary>
    public int SourceCount { get; init; }

    /// <summary>Khoảng cách giữa giá trị lớn nhất và nhỏ nhất; <c>null</c> khi chưa đối chiếu được.</summary>
    public decimal? Spread { get; init; }

    /// <summary>Giá trị cuối; <c>null</c> ở <c>Pending</c> và <c>Conflict</c>.</summary>
    public decimal? FinalValue { get; init; }

    /// <summary>Trụ đã cho giá trị cuối (BR-33) — <c>null</c> khi chưa có giá trị cuối.</summary>
    public string? FinalValueSource { get; init; }

    /// <summary><see cref="ClaimVerdicts"/>; <c>null</c> khi chưa có giá trị cuối.</summary>
    public string? Verdict { get; init; }

    /// <summary><see cref="CeilingOutcomes"/>; <c>null</c> khi nhận định đạt hoặc không có mức trần.</summary>
    public string? Ceiling { get; init; }

    /// <summary>
    /// Nhãn <i>Insufficient evidence</i> của BR-34: đứng ở <c>Pending</c> VÌ một nguồn đã chạy mà
    /// không có số liệu, chứ không phải vì chưa ai ghi gì.
    /// </summary>
    public bool InsufficientEvidence { get; init; }

    /// <summary>Trụ bắt buộc còn thiếu giá trị — để giao diện nói rõ còn chờ ai.</summary>
    public IReadOnlyCollection<string> MissingRequiredSources { get; init; } = [];

    /// <summary>Trụ đã chạy nhưng báo không có số liệu.</summary>
    public IReadOnlyCollection<string> UnavailableSources { get; init; } = [];
}
