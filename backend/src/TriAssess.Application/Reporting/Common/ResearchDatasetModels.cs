namespace TriAssess.Application.Reporting.Common;

/// <summary>
/// FR-RPT-05 · Bộ dữ liệu nghiên cứu ĐÃ ẨN DANH, kèm báo cáo loại trừ.
/// </summary>
/// <remarks>
/// <para>
/// Dữ liệu của RQ2: nó cho phép đo <i>mức đồng thuận giữa ba trụ</i> và <i>blind-then-reveal có đổi
/// đánh giá của hội đồng hay không</i>. Vì vậy mỗi dòng phải mang ĐỦ ba thứ để so được:
/// giá trị từng trụ, trạng thái đồng thuận, và <c>External</c> ban đầu so với cuối.
/// </para>
/// <para>
/// <b><see cref="Excluded"/> KHÔNG phải phần phụ.</b> Đặc tả yêu cầu <i>"excluded lines are counted
/// in the accompanying report"</i>: một bộ dữ liệu không nói nó đã bỏ bao nhiêu dòng là một bộ dữ
/// liệu không dùng được cho nghiên cứu, vì người đọc không biết nó có bị lệch chọn mẫu hay không.
/// </para>
/// </remarks>
public sealed record ResearchDatasetDto
{
    public required DateTime GeneratedAt { get; init; }

    /// <summary>Phạm vi đã lọc, ghi lại nguyên văn để file tự nói nó là gì.</summary>
    public string? TermCode { get; init; }

    public string? RoundName { get; init; }

    public required IReadOnlyList<ResearchDatasetRow> Rows { get; init; }

    public required ResearchDatasetExclusionReport Excluded { get; init; }
}

/// <summary>
/// FR-RPT-05 · Một dòng = một nhận định của một nhóm (hoặc một cá nhân) ở một mốc.
/// </summary>
/// <remarks>
/// <b>Không có tên, không có mã sinh viên, không có mã nhóm, không có id tuần tự.</b> Mọi thực thể
/// chỉ xuất hiện qua bút danh của lần xuất này — xem <see cref="ResearchPseudonymMap"/>.
/// </remarks>
public sealed record ResearchDatasetRow
{
    /// <summary>Bút danh của nhóm trong lần xuất này, ví dụ <c>T014</c>.</summary>
    public required string TeamPseudonym { get; init; }

    /// <summary>Bút danh của sinh viên khi nhận định ở mức cá nhân; <c>null</c> khi ở mức nhóm.</summary>
    public string? StudentPseudonym { get; init; }

    /// <summary>Loại mốc (<c>DesignReview</c>, …) — KHÔNG phải tên mốc, vì tên có thể mang mã kỳ.</summary>
    public required string MilestoneType { get; init; }

    public required string ClaimCode { get; init; }

    public required string ClaimCategory { get; init; }

    /// <summary>Giá trị trụ <c>Internal</c>; <c>null</c> = trụ không có dữ liệu (<c>BR-34</c>).</summary>
    public decimal? InternalValue { get; init; }

    public decimal? IndustryValue { get; init; }

    /// <summary>Giá trị trụ <c>External</c> ở lần ghi CUỐI.</summary>
    public decimal? ExternalValue { get; init; }

    /// <summary>
    /// Giá trị trụ <c>External</c> BAN ĐẦU, trước khi người ghi thấy dữ liệu Industry.
    /// </summary>
    /// <remarks>
    /// Đây là cột đắt nhất của cả bộ dữ liệu: nó cùng với <see cref="ExternalValue"/> là phép đo
    /// trực tiếp của blind-then-reveal (<c>BR-31</c>). Khác nhau giữa hai cột nghĩa là người đánh
    /// giá đã đổi ý SAU khi thấy số đo.
    /// </remarks>
    public decimal? ExternalInitialValue { get; init; }

    /// <summary><c>true</c> khi <see cref="ExternalInitialValue"/> khác <see cref="ExternalValue"/>.</summary>
    public required bool ExternalChangedAfterReveal { get; init; }

    /// <summary>Số trụ có dữ liệu — mẫu số của mọi phép đo đồng thuận.</summary>
    public required int SourceCount { get; init; }

    /// <summary><c>Pending</c> · <c>SingleSource</c> · <c>Consistent</c> · <c>Conflict</c> · <c>Resolved</c>.</summary>
    public required string AgreementStatus { get; init; }

    /// <summary>Độ lệch giữa các trụ, như <c>TRI-2</c> tính.</summary>
    public decimal? Spread { get; init; }

    public decimal? FinalValue { get; init; }

    public string? FinalValueSource { get; init; }

    public string? Verdict { get; init; }

    public required bool InsufficientEvidence { get; init; }

    /// <summary><c>true</c> khi AI xác nhận cùng kết luận với giá trị cuối.</summary>
    public bool? AiConfirmed { get; init; }

    public decimal? AiConfidence { get; init; }

    /// <summary>Phiên bản khung đã dùng — bắt buộc theo đặc tả.</summary>
    public required int FrameworkVersion { get; init; }

    public required string FrameworkCode { get; init; }

    /// <summary>Commit đã niêm phong của bộ minh chứng — bắt buộc theo đặc tả.</summary>
    public string? SealedCommitSha { get; init; }

    /// <summary>Phiên bản prompt của lần chạy AI — bắt buộc theo đặc tả.</summary>
    public string? AiPromptVersion { get; init; }

    /// <summary>Model AI đã dùng — bắt buộc theo đặc tả.</summary>
    public string? AiModel { get; init; }

    /// <summary>Phiên bản thuật toán tam giác hoá đã tính dòng này.</summary>
    public required string AlgorithmVersion { get; init; }
}

/// <summary>
/// FR-RPT-05 · Báo cáo kèm theo: đã bỏ bao nhiêu dòng và vì sao.
/// </summary>
public sealed record ResearchDatasetExclusionReport
{
    /// <summary>Số dòng nằm trong phạm vi lọc TRƯỚC khi áp điều kiện đồng ý.</summary>
    public required int CandidateRows { get; init; }

    /// <summary>Số dòng đã xuất.</summary>
    public required int ExportedRows { get; init; }

    /// <summary>Số dòng bị bỏ vì có ít nhất một người liên quan chưa đồng ý.</summary>
    public required int ExcludedMissingConsent { get; init; }

    /// <summary>Số NGƯỜI liên quan tới các dòng bị bỏ mà chưa đồng ý.</summary>
    public required int PeopleWithoutConsent { get; init; }

    /// <summary>Số nhóm bị bỏ hoàn toàn — không dòng nào của nhóm đó được xuất.</summary>
    public required int TeamsFullyExcluded { get; init; }
}

/// <summary>
/// FR-RPT-05 · Bản đồ id thật → bút danh, sống đúng trong MỘT lần xuất.
/// </summary>
/// <remarks>
/// <para>
/// <b>Vì sao bút danh theo lần xuất, không phải một id ổn định.</b> Đặc tả nói <i>"raw sequential
/// identifiers are not exported"</i>. Xuất <c>TeamId = 14</c> là vi phạm trực tiếp; nhưng xuất một
/// hàm băm ỔN ĐỊNH của nó thì vẫn cho phép ghép hai lần xuất lại với nhau, và ai có quyền đọc một
/// lần xuất cũ cộng với một danh sách nhóm sẽ dò ra được. Bút danh sinh lại mỗi lần xuất chặn phép
/// ghép đó.
/// </para>
/// <para>
/// <b>Thứ tự gán được XÁO.</b> Gán theo thứ tự id tăng dần sẽ làm <c>T001</c> luôn là nhóm có id nhỏ
/// nhất — tức là bút danh tự mang lại chính thông tin thứ tự mà nó phải che.
/// </para>
/// <para>
/// <b>Hệ quả phải biết:</b> không ghép được hai lần xuất, nên một nghiên cứu theo dõi dọc phải xuất
/// MỘT lần cho cả phạm vi cần, không xuất từng mốc rồi ghép. Đây là lựa chọn mặc định an toàn trong
/// khi Report 3 §5.4 #11 (ẩn danh id bộ dữ liệu nghiên cứu) còn chờ GVHD chốt; khi chốt khác thì chỉ
/// lớp này đổi, hợp đồng của <see cref="ResearchDatasetRow"/> giữ nguyên.
/// </para>
/// </remarks>
public sealed class ResearchPseudonymMap(string prefix, int seed)
{
    private readonly Dictionary<int, string> _assigned = [];
    private readonly Random _random = new(seed);
    private List<int>? _order;

    /// <summary>Nạp trước toàn bộ id sẽ xuất hiện, để thứ tự gán được xáo một lần.</summary>
    public void Seed(IEnumerable<int> ids)
    {
        _order = ids.Distinct().OrderBy(_ => _random.Next()).ToList();

        for (var i = 0; i < _order.Count; i++)
        {
            _assigned[_order[i]] = $"{prefix}{i + 1:D3}";
        }
    }

    /// <summary>Bút danh của một id. Id chưa nạp vẫn được gán, thêm vào cuối.</summary>
    public string Of(int id)
    {
        if (_assigned.TryGetValue(id, out var pseudonym)) return pseudonym;

        pseudonym = $"{prefix}{_assigned.Count + 1:D3}";
        _assigned[id] = pseudonym;

        return pseudonym;
    }
}
