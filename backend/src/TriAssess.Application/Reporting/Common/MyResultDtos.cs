namespace TriAssess.Application.Reporting.Common;

/// <summary>
/// FR-RPT-03 · Kết quả ĐÃ CÔNG BỐ của một mốc, như một sinh viên thấy nó.
/// </summary>
/// <remarks>
/// <para>
/// <b>Ba thứ KHÔNG có trong DTO này, và đó là điểm chính của FR-RPT-03:</b>
/// </para>
/// <list type="number">
/// <item>
/// Kết luận của sinh viên KHÁC. <see cref="MyOutcome"/> là số ít — đặc tả viết <i>"own outcome, not
/// other students'"</i>. Một mảng kết luận theo từng thành viên sẽ thoả đúng chữ "nhóm thấy kết quả"
/// mà phá đúng câu sau nó.
/// </item>
/// <item>
/// Điểm do TỪNG thành viên hội đồng cho. Chỉ có điểm trung bình theo thành phần, xem
/// <see cref="MyScoreComponentDto"/>.
/// </item>
/// <item>
/// Biên bản (<c>Minutes</c>) và gợi ý của hệ thống (<c>SuggestedOutcome</c>). Chúng là tài liệu nội
/// bộ của hội đồng; <c>FR-RPT-03</c> liệt kê đúng ba thứ sinh viên được xem: quyết định đã công bố,
/// mục cần xử lý và kết quả nhận định.
/// </item>
/// </list>
/// </remarks>
public sealed record MyResultDto
{
    /// <summary>Quyết định đã công bố — dùng cho hai đường tải biên bản và phiếu điểm (FR-TRI-09, FR-TRI-13).</summary>
    public required int DecisionId { get; init; }

    public required int RoundId { get; init; }

    public required string RoundName { get; init; }

    public required string MilestoneType { get; init; }

    /// <summary><c>Claims</c> hoặc <c>ScoreMatrix</c> — quyết định <see cref="ScoreComponents"/> có rỗng hay không.</summary>
    public required string OutcomeMode { get; init; }

    public required int TeamId { get; init; }

    public required string ProjectCode { get; init; }

    /// <summary>Phiên bản khung đã dùng — để một kết quả cũ vẫn giải thích được bằng bộ ngưỡng đã dùng.</summary>
    public required int FrameworkVersion { get; init; }

    public required string FrameworkCode { get; init; }

    /// <summary>Kết luận của CẢ NHÓM.</summary>
    public required string? TeamOutcome { get; init; }

    public string? TeamOutcomeNote { get; init; }

    /// <summary>Kết luận của CHÍNH người đang gọi. <c>null</c> khi mốc không kết luận theo cá nhân.</summary>
    public MyStudentOutcomeDto? MyOutcome { get; init; }

    public DateTime? RevisionDueAt { get; init; }

    /// <summary><c>Completed</c> hoặc <c>Failed</c> — chỉ có sau khi job theo dõi hạn sửa đã chạy.</summary>
    public string? FollowUpResult { get; init; }

    public required DateTime PublishedAt { get; init; }

    /// <summary>Kết quả từng nhận định của nhóm — <c>FR-RPT-03</c> "claim results".</summary>
    public required IReadOnlyList<MyClaimResultDto> ClaimResults { get; init; }

    /// <summary>Mục cần xử lý của quyết định này.</summary>
    public required IReadOnlyList<MyActionItemDto> ActionItems { get; init; }

    /// <summary>
    /// Điểm thành phần CỦA CHÍNH NGƯỜI GỌI. Rỗng khi mốc không dùng ma trận điểm.
    /// </summary>
    public required IReadOnlyList<MyScoreComponentDto> ScoreComponents { get; init; }

    /// <summary>Điểm tổng có trọng số của chính người gọi. <c>null</c> khi chưa có thành phần nào được chấm.</summary>
    public decimal? MyTotalScore { get; init; }

    /// <summary>Phiên bản công thức tính tổng — <c>DefenseScoreFormula.Version</c>.</summary>
    public string? ScoreFormulaVersion { get; init; }
}

/// <summary>FR-RPT-03 · Kết luận của chính người gọi.</summary>
public sealed record MyStudentOutcomeDto
{
    public required string? Outcome { get; init; }

    /// <summary>Kết luận có HIỆU LỰC — khác <see cref="Outcome"/> sau khi theo dõi hạn sửa thất bại.</summary>
    public required string? EffectiveOutcome { get; init; }

    public string? OutcomeNote { get; init; }

    /// <summary>Mã nhận định là lý do của kết luận này.</summary>
    public IReadOnlyList<string> ReasonClaimCodes { get; init; } = [];
}

/// <summary>FR-RPT-03 · Kết quả một nhận định, mức nhóm hoặc mức cá nhân của chính người gọi.</summary>
/// <remarks>
/// <b>Không có <c>spread</c>, <c>sourceCount</c> hay giá trị từng trụ.</b> Chúng là dữ liệu của quá
/// trình tam giác hoá, dùng để hội đồng và GVHD giải thích một xung đột; sinh viên cần biết KẾT QUẢ
/// và lý do, không cần ba con số đã dẫn tới nó. Giá trị từng trụ còn là dữ liệu của RQ2
/// (<c>FR-RPT-05</c>), nơi nó chỉ ra ngoài ở dạng ẩn danh.
/// </remarks>
public sealed record MyClaimResultDto
{
    public required string ClaimCode { get; init; }

    public required string ClaimName { get; init; }

    /// <summary><c>Met</c> · <c>NeedsRevision</c> · <c>NotMet</c>.</summary>
    public required string? Verdict { get; init; }

    /// <summary>Mức trần mà nhận định này áp lên kết luận.</summary>
    public string? Ceiling { get; init; }

    /// <summary><c>true</c> = thiếu bằng chứng, KHÁC với "không đạt" (<c>BR-34</c>).</summary>
    public required bool InsufficientEvidence { get; init; }

    /// <summary><c>true</c> khi đây là nhận định mức cá nhân của chính người gọi.</summary>
    public required bool IsPersonal { get; init; }
}

/// <summary>FR-RPT-03 · Một mục cần xử lý.</summary>
public sealed record MyActionItemDto
{
    public required int Id { get; init; }

    public required string Code { get; init; }

    /// <summary><c>Mandatory</c> hoặc <c>Recommended</c> — chỉ mục bắt buộc ảnh hưởng kết quả theo dõi.</summary>
    public required string Priority { get; init; }

    public required string Title { get; init; }

    public string? Description { get; init; }

    public DateTime? DueAt { get; init; }

    /// <summary><c>Open</c> · <c>Submitted</c> · <c>Verified</c> · <c>Rejected</c>.</summary>
    public required string Status { get; init; }

    public string? VerificationNote { get; init; }
}

/// <summary>
/// FR-RPT-03 · Một thành phần điểm của chính người gọi.
/// </summary>
/// <remarks>
/// <para>
/// <b>Chỉ <see cref="AverageScore"/>; KHÔNG có <c>minScore</c>, <c>maxScore</c> hay
/// <c>scorerCount</c></b> — dù <c>DefenseScoreAggregates</c> lưu cả ba. Đặc tả nói sinh viên không
/// thấy <i>"the score given by each council member"</i>, và với một hội đồng ba người thì
/// <c>min</c> + <c>max</c> + <c>scorerCount</c> gần như đọc ra được từng điểm: với hai người chấm,
/// min và max CHÍNH LÀ hai điểm đó. Trả trung bình là cách duy nhất giữ đúng quy tắc.
/// </para>
/// <para>
/// Ba cột kia vẫn có trong database và vẫn ra ngoài ở <c>FR-TRI-13</c> — bảng điểm của hội đồng.
/// Khác người đọc, khác hợp đồng.
/// </para>
/// </remarks>
public sealed record MyScoreComponentDto
{
    public required string Code { get; init; }

    public required string Name { get; init; }

    public required decimal MaxScore { get; init; }

    public required decimal WeightPercent { get; init; }

    /// <summary>Điểm trung bình của các thành viên hội đồng đã chấm thành phần này.</summary>
    public required decimal AverageScore { get; init; }

    /// <summary>Ngưỡng sàn của thành phần, nếu khung có khai.</summary>
    public decimal? PassFloor { get; init; }

    /// <summary><c>true</c> khi <see cref="AverageScore"/> dưới <see cref="PassFloor"/>.</summary>
    public required bool BelowFloor { get; init; }
}
