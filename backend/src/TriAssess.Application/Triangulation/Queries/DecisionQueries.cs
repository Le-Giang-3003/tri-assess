using MediatR;
using Microsoft.EntityFrameworkCore;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Common.Errors;
using TriAssess.Application.Triangulation.Common;
using TriAssess.Domain.Triangulation;

namespace TriAssess.Application.Triangulation.Queries;

/// <summary>
/// Chỗ DUY NHẤT dựng <see cref="DecisionDto"/> — dùng bởi mọi command ghi và mọi query đọc quyết
/// định.
/// </summary>
/// <remarks>
/// <para>
/// Phục vụ: FR-TRI-06…09 · Quy tắc: BR-09 (số thành viên hội đồng là mẫu số).
/// </para>
/// <para>
/// Một chỗ vì tám đường trả về cùng hình dạng này: tạo nháp, sửa nháp, gửi duyệt, ký, từ chối,
/// công bố, đọc theo lượt, đọc theo id. Tám bản chép tay là tám chỗ sẽ lệch — và lệch ở
/// <c>councilMemberCount</c> nghĩa là giao diện hiện sai số chữ ký còn thiếu của BR-09.
/// </para>
/// </remarks>
public sealed class DecisionReader(IApplicationDbContext db, DecisionWriteGuard guard)
{
    /// <summary>Quyết định theo id, kèm kết luận sinh viên, chữ ký và mục cần xử lý.</summary>
    /// <remarks>
    /// Bốn truy vấn chứ không một <c>Include</c> lồng: một <c>Include</c> bốn tầng sinh một phép
    /// JOIN nhân bản dòng, và với một nhóm năm người × ba chữ ký × mười mục thì nó trả 150 dòng
    /// cho một bản ghi.
    /// </remarks>
    /// <param name="decisionId">Quyết định.</param>
    /// <param name="cancellationToken">Token huỷ.</param>
    /// <param name="onlyStudentId">
    /// Chỉ trả kết luận của sinh viên này (SCR-57 cho họ xem "own outcome"); <c>null</c> = cả nhóm.
    /// </param>
    public async Task<DecisionDto> ReadAsync(
        int decisionId,
        CancellationToken cancellationToken,
        int? onlyStudentId = null)
    {
        var decision = await db.MilestoneDecisions
            .AsNoTracking()
            .FirstOrDefaultAsync(d => d.Id == decisionId, cancellationToken)
            ?? throw new NotFoundException("quyết định", decisionId);

        // Mã nhận định được giải mã SAU khi đọc: EF không dịch được JsonSerializer sang SQL.
        var studentRows = await db.DecisionStudentOutcomes
            .AsNoTracking()
            .Where(o => o.DecisionId == decisionId
                && (onlyStudentId == null || o.StudentId == onlyStudentId))
            .OrderBy(o => o.Student.StudentCode)
            .Select(o => new
            {
                o.StudentId,
                o.Student.User.FullName,
                o.Student.StudentCode,
                o.SuggestedOutcome,
                o.FinalOutcome,
                o.EffectiveOutcome,
                o.OutcomeNote,
                o.ReasonClaimCodes,
                o.TotalScore,
                o.ScoreFormulaVersion,
            })
            .ToListAsync(cancellationToken);

        var approvals = await db.DecisionApprovals
            .AsNoTracking()
            .Where(a => a.DecisionId == decisionId)
            .OrderBy(a => a.SignedAt)
            .Select(a => new DecisionApprovalDto
            {
                LecturerId = a.LecturerId,
                FullName = a.Lecturer.User.FullName,
                CouncilRole = a.CouncilRole,
                Decision = a.Decision,
                Comment = a.Comment,
                SignedAt = a.SignedAt,
            })
            .ToListAsync(cancellationToken);

        var actionItems = await db.ActionItems
            .AsNoTracking()
            .Where(i => i.DecisionId == decisionId)
            .OrderBy(i => i.SortOrder)
            .ThenBy(i => i.Code)
            .Select(i => new { Item = i, ClaimCode = i.ClaimDefinition!.Code })
            .ToListAsync(cancellationToken);

        return new DecisionDto
        {
            Id = decision.Id,
            TeamId = decision.TeamId,
            RoundId = decision.RoundId,
            FrameworkId = decision.FrameworkId,
            FrameworkVersion = decision.FrameworkVersion,
            Status = decision.Status,
            Minutes = decision.Minutes,
            SuggestedOutcome = decision.SuggestedOutcome,
            SuggestedOutcomeClaimCodes = TriangulationMapper.DeserialiseClaimCodes(
                decision.SuggestedOutcomeClaimCodes),
            FinalOutcome = decision.FinalOutcome,
            EffectiveOutcome = decision.EffectiveOutcome,
            OutcomeNote = decision.OutcomeNote,
            RevisionDueAt = decision.RevisionDueAt,
            FollowUpResult = decision.FollowUpResult,
            FollowUpAt = decision.FollowUpAt,
            PreparedByLecturerId = decision.PreparedByLecturerId,
            SubmittedForApprovalAt = decision.SubmittedForApprovalAt,
            ApprovedAt = decision.ApprovedAt,
            PublishedByLecturerId = decision.PublishedByLecturerId,
            PublishedAt = decision.PublishedAt,
            PublishedLate = decision.PublishedLate,
            RowVersion = decision.RowVersion,
            StudentOutcomes = studentRows
                .Select(o => new DecisionStudentOutcomeDto
                {
                    StudentId = o.StudentId,
                    FullName = o.FullName,
                    StudentCode = o.StudentCode,
                    SuggestedOutcome = o.SuggestedOutcome,
                    FinalOutcome = o.FinalOutcome,
                    EffectiveOutcome = o.EffectiveOutcome,
                    OutcomeNote = o.OutcomeNote,
                    ReasonClaimCodes = TriangulationMapper.DeserialiseClaimCodes(o.ReasonClaimCodes),
                    TotalScore = o.TotalScore,
                    ScoreFormulaVersion = o.ScoreFormulaVersion,
                })
                .ToList(),
            Approvals = approvals,
            ActionItems = actionItems
                .Select(i => TriangulationMapper.ToDto(i.Item, i.ClaimCode, decision.RevisionDueAt))
                .ToList(),
            CouncilMemberCount = await guard.CountCouncilMembersAsync(
                decision.TeamId, decision.RoundId, cancellationToken),
        };
    }
}

/// <summary>
/// FR-TRI-06 · Quyết định của một lượt review — <c>docs/api/tri.md</c>.
/// </summary>
/// <remarks>
/// <b>BR-23 được ép ở đây</b>: sinh viên của nhóm chỉ đọc được quyết định đã <c>Published</c>; một
/// quyết định còn <c>Draft</c> trả <c>404</c> với họ, không phải <c>403</c> — biết rằng "đang có
/// một quyết định nhưng bạn chưa được xem" đã là một phần thông tin về kết quả. Sau khi công bố,
/// <c>StudentOutcomes</c> của họ chỉ có dòng của chính họ (SCR-57).
/// </remarks>
/// <param name="ReviewSessionId">Lượt review.</param>
public sealed record GetDecisionQuery(int ReviewSessionId) : IRequest<DecisionDto>;

/// <summary>FR-TRI-06 · Đọc quyết định của một lượt, có kiểm BR-23.</summary>
/// <remarks>
/// <para>Quy tắc: BR-23 · NFR-05 (lớp 2).
/// Lỗi: NOT_FOUND · FORBIDDEN_ROLE.</para>
/// </remarks>
public sealed class GetDecisionQueryHandler(
    IApplicationDbContext db,
    TriangulationAccess access,
    DecisionReader reader)
    : IRequestHandler<GetDecisionQuery, DecisionDto>
{
    public async Task<DecisionDto> Handle(
        GetDecisionQuery request,
        CancellationToken cancellationToken)
    {
        var session = await access.RequireSessionAsync(request.ReviewSessionId, cancellationToken);
        var caller = await access.ResolveReaderAsync(
            session.TeamId, session.RoundId, cancellationToken);

        var decision = await db.MilestoneDecisions
            .AsNoTracking()
            .Where(d => d.TeamId == session.TeamId && d.RoundId == session.RoundId)
            .Select(d => new { d.Id, d.Status })
            .FirstOrDefaultAsync(cancellationToken)
            ?? throw new NotFoundException("quyết định của lượt review", request.ReviewSessionId);

        // BR-23 · Sinh viên không thấy gì trước khi công bố — xem ghi chú của query.
        if (caller.CanSeePublishedOnly && decision.Status != DecisionStatuses.Published)
        {
            throw new NotFoundException("quyết định của lượt review", request.ReviewSessionId);
        }

        return await reader.ReadAsync(
            decision.Id, cancellationToken, caller.CanSeePublishedOnly ? caller.UserId : null);
    }
}

/// <summary>Biên bản và bảng yêu cầu chỉnh sửa ở dạng văn bản — FR-TRI-09.</summary>
public sealed class DecisionDocumentDto
{
    public int DecisionId { get; init; }

    public string TeamCode { get; init; } = null!;

    public string RoundName { get; init; } = null!;

    public string Status { get; init; } = null!;

    public DateTime? PublishedAt { get; init; }

    /// <summary>Biên bản đã chốt, kèm tên tác giả từng dòng (FR-OBS-11).</summary>
    public string? Minutes { get; init; }

    /// <summary>Bảng yêu cầu chỉnh sửa; <c>null</c> khi quyết định không có mục nào.</summary>
    public string? RevisionSheet { get; init; }

    public string? FinalOutcome { get; init; }

    public string? EffectiveOutcome { get; init; }

    public DateTime? RevisionDueAt { get; init; }

    /// <summary>Phiên bản khung đã dùng — để văn bản giải thích được bằng bộ ngưỡng nào.</summary>
    public int FrameworkVersion { get; init; }
}

/// <summary>
/// FR-TRI-09 · Biên bản hoặc bảng yêu cầu chỉnh sửa của một quyết định — <c>docs/api/tri.md</c>.
/// </summary>
/// <remarks>
/// <para>
/// Trả về văn bản đã dựng để frontend hiện; bản tệp là <see cref="ExportDecisionDocumentQuery"/>.
/// </para>
/// <para>
/// <b>Bảng yêu cầu chỉnh sửa chỉ có nghĩa khi có mục cần xử lý</b>: kết luận
/// <c>PassWithRevisions</c> luôn có (FR-TRI-06 bắt buộc), còn các kết luận khác thì có thể không.
/// </para>
/// </remarks>
/// <param name="DecisionId">Quyết định.</param>
public sealed record GetDecisionDocumentQuery(int DecisionId) : IRequest<DecisionDocumentDto>;

/// <summary>FR-TRI-09 · Dựng biên bản và bảng yêu cầu chỉnh sửa.</summary>
/// <remarks>
/// <para>Quy tắc: BR-23 · NFR-05 (lớp 2).
/// Lỗi: NOT_FOUND · FORBIDDEN_ROLE.</para>
/// </remarks>
public sealed class GetDecisionDocumentQueryHandler(DecisionDocumentReader reader)
    : IRequestHandler<GetDecisionDocumentQuery, DecisionDocumentDto>
{
    public async Task<DecisionDocumentDto> Handle(
        GetDecisionDocumentQuery request,
        CancellationToken cancellationToken) =>
        (await reader.ReadAsync(request.DecisionId, cancellationToken)).Document;
}

/// <summary>FR-TRI-09 · Tải biên bản kèm bảng yêu cầu chỉnh sửa ra <c>.docx</c>.</summary>
/// <remarks>
/// Là Query dù sinh ra một tệp: nó không đổi dữ liệu và không lưu tệp lại — cùng lý do với
/// <c>ExportTraceabilityMatrixQuery</c> (FR-REG-10).
/// </remarks>
/// <param name="DecisionId">Quyết định.</param>
public sealed record ExportDecisionDocumentQuery(int DecisionId) : IRequest<ExportedFile>;

/// <summary>FR-TRI-09 · Đọc đúng dữ liệu mà màn hình hiện rồi kết xuất ra tệp.</summary>
/// <remarks>Quy tắc: BR-23 · NFR-05 (lớp 2). Lỗi: NOT_FOUND · FORBIDDEN_ROLE.</remarks>
public sealed class ExportDecisionDocumentQueryHandler(
    DecisionDocumentReader reader,
    IDecisionDocumentExporter exporter)
    : IRequestHandler<ExportDecisionDocumentQuery, ExportedFile>
{
    public async Task<ExportedFile> Handle(
        ExportDecisionDocumentQuery request,
        CancellationToken cancellationToken)
    {
        var (document, items) = await reader.ReadAsync(request.DecisionId, cancellationToken);

        return exporter.ExportMinutes(document, items);
    }
}

/// <summary>Một mục của bảng yêu cầu chỉnh sửa, hạn đã quy về hạn chung khi mục không có hạn riêng.</summary>
public sealed record RevisionSheetItem(
    string Code,
    string Priority,
    string Title,
    string? Description,
    DateTime? DueAt,
    string Status);

/// <summary>
/// FR-TRI-09 · Đọc biên bản và mục cần xử lý, kèm phép kiểm quyền — dùng chung bởi endpoint xem và
/// endpoint tải để hai bên luôn là cùng một nội dung.
/// </summary>
public sealed class DecisionDocumentReader(IApplicationDbContext db, TriangulationAccess access)
{
    public async Task<(DecisionDocumentDto Document, IReadOnlyList<RevisionSheetItem> Items)> ReadAsync(
        int decisionId,
        CancellationToken cancellationToken)
    {
        var decision = await db.MilestoneDecisions
            .AsNoTracking()
            .FirstOrDefaultAsync(d => d.Id == decisionId, cancellationToken)
            ?? throw new NotFoundException("quyết định", decisionId);

        var caller = await access.ResolveReaderAsync(
            decision.TeamId, decision.RoundId, cancellationToken);

        if (caller.CanSeePublishedOnly && !decision.IsPublished)
        {
            throw new NotFoundException("quyết định", decisionId);
        }

        var header = await db.MilestoneDecisions
            .AsNoTracking()
            .Where(d => d.Id == decision.Id)
            .Select(d => new { TeamCode = d.Team.ProjectCode, RoundName = d.Round.Name })
            .FirstAsync(cancellationToken);

        var items = await db.ActionItems
            .AsNoTracking()
            .Where(i => i.DecisionId == decision.Id)
            .OrderBy(i => i.SortOrder)
            .ThenBy(i => i.Code)
            .Select(i => new RevisionSheetItem(
                i.Code, i.Priority, i.Title, i.Description, i.DueAt ?? decision.RevisionDueAt, i.Status))
            .ToListAsync(cancellationToken);

        var revisionSheet = items.Count == 0
            ? null
            : string.Join(
                Environment.NewLine,
                items.Select(i =>
                {
                    var due = i.DueAt?.ToString("yyyy-MM-dd HH:mm")
                        ?? "theo hạn của quyết định";

                    var description = string.IsNullOrWhiteSpace(i.Description)
                        ? string.Empty
                        : $" — {i.Description}";

                    return $"[{i.Code}] ({i.Priority}) {i.Title}{description} · hạn: {due} "
                        + $"· trạng thái: {i.Status}";
                }));

        var document = new DecisionDocumentDto
        {
            DecisionId = decision.Id,
            TeamCode = header.TeamCode,
            RoundName = header.RoundName,
            Status = decision.Status,
            PublishedAt = decision.PublishedAt,
            Minutes = decision.Minutes,
            RevisionSheet = revisionSheet,
            FinalOutcome = decision.FinalOutcome,
            EffectiveOutcome = decision.EffectiveOutcome,
            RevisionDueAt = decision.RevisionDueAt,
            FrameworkVersion = decision.FrameworkVersion,
        };

        return (document, items);
    }
}
