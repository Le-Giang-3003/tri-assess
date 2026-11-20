namespace TriAssess.Application.Frameworks.Common;

/// <summary>
/// Một dòng của danh sách khung — <c>docs/api/fwk.md</c>. Không mang bộ nhận định: màn hình
/// SCR-17 chỉ cần biết có bao nhiêu nhận định, không cần nội dung từng nhận định.
/// </summary>
public sealed record FrameworkListItemDto
{
    public required int Id { get; init; }

    /// <summary>Ví dụ <c>SE-COMMITTEE-1.1</c>. Khoá nghiệp vụ cùng với <see cref="Version"/>.</summary>
    public required string Code { get; init; }

    public required int Version { get; init; }

    /// <summary>Bốn giá trị; KHÔNG có <c>SecondDefense</c>.</summary>
    public required string MilestoneType { get; init; }

    public required string Name { get; init; }

    /// <summary><c>Draft</c> · <c>Published</c> · <c>Archived</c>.</summary>
    public required string Status { get; init; }

    /// <summary>Phiên bản mà nó thay thế — chuỗi kế thừa của FR-FWK-07.</summary>
    public required int? SupersedesFrameworkId { get; init; }

    public required int ClaimCount { get; init; }

    /// <summary>Luôn 0 ở khung không phải <c>DefenseCommittee</c>.</summary>
    public required int ScoreComponentCount { get; init; }

    /// <summary>Số mốc đang trỏ tới phiên bản này — <c>&gt; 0</c> thì ẩn nút xoá.</summary>
    public required int UsedByRoundCount { get; init; }

    public required DateTime? PublishedAt { get; init; }

    /// <summary>
    /// <c>true</c> = còn <c>Draft</c> nên PM sửa được. Frontend dùng field này để vô hiệu hoá
    /// form thay vì chờ nhận <c>423</c>.
    /// </summary>
    public required bool IsEditable { get; init; }

    public required DateTime CreatedAt { get; init; }
}

/// <summary>Một khung kèm toàn bộ nhận định và ma trận điểm — <c>docs/api/fwk.md</c>.</summary>
public sealed record FrameworkDto
{
    public required int Id { get; init; }
    public required string Code { get; init; }
    public required int Version { get; init; }
    public required string MilestoneType { get; init; }
    public required string Name { get; init; }

    /// <summary>Văn bản căn cứ, ví dụ <i>Syllabus SEP490 ID 14085</i>.</summary>
    public required string? SourceDocument { get; init; }

    public required int? SupersedesFrameworkId { get; init; }

    /// <summary>Ngưỡng điểm tổng để <c>Pass</c>. Chỉ khung <c>DefenseCommittee</c>, còn lại <c>null</c>.</summary>
    public required decimal? PassScoreThreshold { get; init; }

    public required string Status { get; init; }
    public required DateTime? PublishedAt { get; init; }
    public required int? PublishedByUserId { get; init; }

    /// <summary>Tên người publish — FR-FWK-07 liệt kê người publish của từng phiên bản.</summary>
    public required string? PublishedByName { get; init; }

    public required int CreatedByUserId { get; init; }
    public required DateTime CreatedAt { get; init; }

    public required bool IsEditable { get; init; }

    /// <summary>
    /// <c>true</c> chỉ với khung <c>EligibilityCommittee</c> — nơi duy nhất khai mức trần được
    /// (FR-FWK-04). Frontend ẩn ba ô mức trần khi field này <c>false</c>.
    /// </summary>
    public required bool AllowsClaimCeilings { get; init; }

    /// <summary><c>true</c> chỉ với khung <c>DefenseCommittee</c> (FR-FWK-01 [v1.1]).</summary>
    public required bool AllowsScoreComponents { get; init; }

    public required IReadOnlyList<ClaimDto> Claims { get; init; }

    /// <summary>Rỗng ở khung không phải <c>DefenseCommittee</c>.</summary>
    public required IReadOnlyList<ScoreComponentDto> ScoreComponents { get; init; }

    public required int UsedByRoundCount { get; init; }
}

/// <summary>Một nhận định — <c>docs/api/fwk.md</c>, FR-FWK-01.</summary>
public sealed record ClaimDto
{
    public required int Id { get; init; }

    /// <summary>Ví dụ <c>A1</c>, <c>TC3</c>, <c>R1-04</c>. Duy nhất trong khung.</summary>
    public required string Code { get; init; }

    /// <summary><c>Condition</c> · <c>Criterion</c>.</summary>
    public required string Category { get; init; }

    public required string Title { get; init; }
    public required string? Description { get; init; }

    /// <summary>Nhóm cần chuẩn bị gì — hiện trên màn hình ghi nhận.</summary>
    public required string? GuidanceForTeams { get; init; }

    /// <summary><c>Level</c> · <c>YesNo</c> · <c>Number</c>.</summary>
    public required string ValueType { get; init; }

    /// <summary>Nhận định được ĐÁNH GIÁ ở cấp nào: <c>Team</c> · <c>Individual</c>.</summary>
    public required string Scope { get; init; }

    /// <summary><c>Gte</c> · <c>Lte</c>. <c>null</c> ở nhận định <c>Level</c>.</summary>
    public required string? Comparator { get; init; }

    public required decimal? Threshold { get; init; }

    /// <summary>Chênh lệch tối đa giữa các nguồn vẫn tính là đồng thuận.</summary>
    public required decimal Tolerance { get; init; }

    public required bool IsCritical { get; init; }

    /// <summary>
    /// Mức trần ÁP LÊN AI: <c>Team</c> · <c>Student</c>. Khác <see cref="Scope"/> — A1 và TC9 là
    /// <c>Individual</c> + <c>Team</c>, chấm từng người nhưng cả nhóm chịu (BR-35).
    /// </summary>
    public required string ConsequenceScope { get; init; }

    /// <summary><c>null</c> = nhận định không ảnh hưởng tới kết luận.</summary>
    public required string? CeilingOnNotMet { get; init; }

    public required string? CeilingOnNeedsRevision { get; init; }
    public required string? CeilingOnFail { get; init; }

    public required int SortOrder { get; init; }

    public required IReadOnlyList<ClaimSourceDto> Sources { get; init; }

    public required IReadOnlyList<ClaimStandardRefDto> StandardRefs { get; init; }
}

/// <summary>Một nguồn bằng chứng của nhận định — FR-FWK-02.</summary>
public sealed record ClaimSourceDto
{
    /// <summary><c>Internal</c> · <c>External</c> · <c>Industry</c>.</summary>
    public required string Source { get; init; }

    /// <summary><c>false</c> = nhận định vẫn tính được khi nguồn này chưa có giá trị (BR-34).</summary>
    public required bool IsRequired { get; init; }

    /// <summary><c>Manual</c> · <c>Derived</c>.</summary>
    public required string Origin { get; init; }

    /// <summary>Bắt buộc khi <see cref="Origin"/> là <c>Derived</c>.</summary>
    public required string? CheckKey { get; init; }

    /// <summary>Chỉ <c>Derived</c> + <c>Level</c>: giá trị số quy thành <c>Pass</c> từ mức này.</summary>
    public required decimal? PassThreshold { get; init; }

    public required decimal? FailThreshold { get; init; }

    /// <summary>Người ghi nên nhìn vào đâu — hiện trên màn hình ghi nhận.</summary>
    public required string? InputHint { get; init; }
}

/// <summary>Một dòng của "standards reference register" — FR-FWK-03.</summary>
public sealed record ClaimStandardRefDto
{
    public required int Id { get; init; }

    /// <summary>Ví dụ <c>ISO/IEC 25010:2023</c>, <c>UML 2.5.1</c>.</summary>
    public required string Standard { get; init; }

    /// <summary>Điều khoản hoặc mục.</summary>
    public required string Reference { get; init; }

    public required string? Note { get; init; }
}

/// <summary>Một thành phần của ma trận điểm — FR-FWK-01 [v1.1].</summary>
public sealed record ScoreComponentDto
{
    public required int Id { get; init; }
    public required string Code { get; init; }
    public required string Name { get; init; }

    /// <summary>Hướng dẫn chấm — hiện trên màn hình nhập điểm.</summary>
    public required string? Description { get; init; }

    public required decimal MaxScore { get; init; }

    /// <summary>Tổng các thành phần của một khung = 100.</summary>
    public required decimal WeightPercent { get; init; }

    /// <summary><c>Team</c> · <c>Individual</c>.</summary>
    public required string ScoreScope { get; init; }

    /// <summary>Điểm sàn; dưới sàn là không đạt dù điểm tổng cao. <c>null</c> = không có sàn.</summary>
    public required decimal? PassFloor { get; init; }

    public required int DisplayOrder { get; init; }
}

/// <summary>Ma trận điểm của một khung, kèm trạng thái khoá — FR-FWK-01 [v1.1].</summary>
public sealed record ScoreComponentSetDto
{
    public required int FrameworkId { get; init; }

    public required IReadOnlyList<ScoreComponentDto> Components { get; init; }

    /// <summary>Tổng trọng số hiện tại. Luôn 100 sau một lần ghi thành công.</summary>
    public required decimal TotalWeightPercent { get; init; }

    /// <summary>Ngưỡng điểm tổng để <c>Pass</c> của chính khung đó.</summary>
    public required decimal? PassScoreThreshold { get; init; }

    /// <summary><c>true</c> = khung còn <c>Draft</c> nên sửa được (BR-21).</summary>
    public required bool IsEditable { get; init; }
}

/// <summary>
/// Kết quả kiểm trước publish — FR-FWK-04. Frontend dùng cả ở màn hình soạn khung: hiện danh sách
/// việc còn thiếu NGAY, không chờ người dùng bấm Publish rồi nhận <c>400</c>.
/// </summary>
public sealed record FrameworkPublishPreflightDto
{
    public required int FrameworkId { get; init; }
    public required string Code { get; init; }
    public required int Version { get; init; }
    public required string MilestoneType { get; init; }
    public required string Status { get; init; }

    /// <summary><c>true</c> = publish được ngay.</summary>
    public required bool CanPublish { get; init; }

    /// <summary>Rỗng khi <see cref="CanPublish"/> là <c>true</c>.</summary>
    public required IReadOnlyList<FrameworkBlockerDto> Blockers { get; init; }
}

/// <summary>Một lý do khung chưa publish được — FR-FWK-04.</summary>
public sealed record FrameworkBlockerDto
{
    /// <summary>
    /// Khoá ổn định để frontend bắt theo, không bắt theo <see cref="Message"/>. Ví dụ
    /// <c>CLAIM_WITHOUT_SOURCE</c>, <c>CLAIM_MISSING_THRESHOLD</c>.
    /// </summary>
    public required string Key { get; init; }

    /// <summary>Mã nhận định liên quan; <c>null</c> khi lý do thuộc cả khung.</summary>
    public required string? ClaimCode { get; init; }

    /// <summary>Câu giải thích cho người đọc.</summary>
    public required string Message { get; init; }
}

/// <summary>Lịch sử các phiên bản của một mã khung — FR-FWK-07. CHỈ ĐỌC.</summary>
public sealed record FrameworkHistoryDto
{
    public required string Code { get; init; }

    /// <summary>Mọi phiên bản của mã này, theo thứ tự phiên bản TĂNG dần.</summary>
    public required IReadOnlyList<FrameworkHistoryVersionDto> Versions { get; init; }
}

/// <summary>Một phiên bản trong lịch sử — FR-FWK-07.</summary>
public sealed record FrameworkHistoryVersionDto
{
    public required int Id { get; init; }
    public required int Version { get; init; }
    public required string MilestoneType { get; init; }
    public required string Name { get; init; }
    public required string Status { get; init; }

    /// <summary>Chuỗi kế thừa: phiên bản mà bản này thay thế.</summary>
    public required int? SupersedesFrameworkId { get; init; }

    public required DateTime? PublishedAt { get; init; }
    public required int? PublishedByUserId { get; init; }

    /// <summary>FR-FWK-07 liệt kê <i>người publish</i> của từng phiên bản.</summary>
    public required string? PublishedByName { get; init; }

    public required int ClaimCount { get; init; }

    /// <summary>Số mốc đã dùng phiên bản này.</summary>
    public required int UsedByRoundCount { get; init; }

    public required DateTime CreatedAt { get; init; }
}

/// <summary>Khác biệt giữa hai phiên bản của cùng một mã khung — FR-FWK-07.</summary>
public sealed record FrameworkDiffDto
{
    public required string Code { get; init; }

    public required FrameworkDiffSideDto From { get; init; }
    public required FrameworkDiffSideDto To { get; init; }

    /// <summary>Nhận định chỉ có ở <see cref="To"/>.</summary>
    public required IReadOnlyList<ClaimDiffSummaryDto> AddedClaims { get; init; }

    /// <summary>Nhận định chỉ có ở <see cref="From"/>.</summary>
    public required IReadOnlyList<ClaimDiffSummaryDto> RemovedClaims { get; init; }

    /// <summary>Nhận định có ở cả hai nhưng khác nhau, kèm ĐÚNG CỘT NÀO đổi.</summary>
    public required IReadOnlyList<ClaimDiffDto> ChangedClaims { get; init; }

    /// <summary>Khác biệt của ma trận điểm. Rỗng ở khung không phải <c>DefenseCommittee</c>.</summary>
    public required IReadOnlyList<FieldChangeDto> FrameworkChanges { get; init; }
}

/// <summary>Một phía của phép so sánh — FR-FWK-07.</summary>
public sealed record FrameworkDiffSideDto
{
    public required int Id { get; init; }
    public required int Version { get; init; }
    public required string Status { get; init; }
    public required DateTime? PublishedAt { get; init; }
}

/// <summary>Nhận định được thêm hoặc bỏ — FR-FWK-07.</summary>
public sealed record ClaimDiffSummaryDto
{
    public required string Code { get; init; }
    public required string Title { get; init; }
    public required string ValueType { get; init; }
    public required string Scope { get; init; }
}

/// <summary>Nhận định có ở cả hai phiên bản nhưng khác nhau — FR-FWK-07.</summary>
public sealed record ClaimDiffDto
{
    public required string Code { get; init; }

    /// <summary>Tiêu đề ở phiên bản <c>to</c>.</summary>
    public required string Title { get; init; }

    /// <summary>Từng cột đã đổi, kèm giá trị cũ và mới.</summary>
    public required IReadOnlyList<FieldChangeDto> Changes { get; init; }
}

/// <summary>Một cột đã đổi — FR-FWK-07 yêu cầu chỉ rõ cột nào.</summary>
public sealed record FieldChangeDto
{
    /// <summary>Tên field theo đúng cách API gọi nó, ví dụ <c>threshold</c>, <c>sources.Industry.checkKey</c>.</summary>
    public required string Field { get; init; }

    /// <summary>Giá trị ở phiên bản <c>from</c>, dạng chuỗi. <c>null</c> = chưa có.</summary>
    public required string? From { get; init; }

    /// <summary>Giá trị ở phiên bản <c>to</c>.</summary>
    public required string? To { get; init; }
}

/// <summary>Phiên bản khung này đã được dùng ở đâu — FR-FWK-07.</summary>
public sealed record FrameworkUsageDto
{
    public required int FrameworkId { get; init; }
    public required string Code { get; init; }
    public required int Version { get; init; }

    /// <summary>Các mốc đang trỏ tới phiên bản này.</summary>
    public required IReadOnlyList<FrameworkUsageRoundDto> Rounds { get; init; }

    /// <summary>
    /// Các quyết định đã công bố dựa trên phiên bản này, mới nhất trước. Đã có dữ liệu thật từ
    /// đợt module TRI.
    /// </summary>
    public required IReadOnlyList<FrameworkUsageDecisionDto> Decisions { get; init; }

    /// <summary>
    /// <c>true</c> khi <see cref="Decisions"/> rỗng vì module TRI chưa hiện thực, chứ KHÔNG phải
    /// vì thật sự chưa có quyết định nào. <b>Nay LUÔN <c>false</c></b>: TRI đã hiện thực nên
    /// <c>decisions</c> rỗng có nghĩa là thật sự chưa có quyết định nào. Field được GIỮ để màn
    /// hình SCR-19 không phải sửa cùng lúc với backend; bỏ nó là một thay đổi phá vỡ của
    /// <c>docs/api/fwk.md</c>.
    /// </summary>
    public required bool DecisionsNotAvailableYet { get; init; }
}

/// <summary>Một mốc đã dùng phiên bản khung này — FR-FWK-07.</summary>
public sealed record FrameworkUsageRoundDto
{
    public required int RoundId { get; init; }
    public required int TermId { get; init; }
    public required string TermCode { get; init; }
    public required string Name { get; init; }
    public required string MilestoneType { get; init; }
    public required int Sequence { get; init; }
    public required string Status { get; init; }
}

/// <summary>
/// Một quyết định đã công bố dựa trên phiên bản khung này — FR-FWK-07. Kiểu đã khai sẵn để hợp
/// đồng API không đổi khi module TRI điền dữ liệu vào.
/// </summary>
public sealed record FrameworkUsageDecisionDto
{
    public required int DecisionId { get; init; }
    public required int RoundId { get; init; }
    public required int TeamId { get; init; }
    public required string TeamProjectCode { get; init; }

    /// <summary>Phiên bản khung được CHÉP lúc soạn quyết định, không đọc lại từ mốc (BR-38).</summary>
    public required int FrameworkVersion { get; init; }

    public required DateTime PublishedAt { get; init; }
}

/// <summary>Kết quả tạo một phiên bản mới — FR-FWK-05.</summary>
public sealed record FrameworkVersionCreatedDto
{
    /// <summary>Khung vừa tạo, đã có đủ bản sao sâu.</summary>
    public required FrameworkDto Framework { get; init; }

    /// <summary>Phiên bản nguồn.</summary>
    public required int SourceFrameworkId { get; init; }

    public required int CopiedClaimCount { get; init; }
    public required int CopiedSourceCount { get; init; }
    public required int CopiedStandardRefCount { get; init; }
    public required int CopiedScoreComponentCount { get; init; }
}
