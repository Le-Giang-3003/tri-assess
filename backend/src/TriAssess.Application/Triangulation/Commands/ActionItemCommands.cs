using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Common.Errors;
using TriAssess.Application.Triangulation.Common;
using TriAssess.Domain.Triangulation;

namespace TriAssess.Application.Triangulation.Commands;

/// <summary>
/// FR-TRI-07 · Hội đồng thêm một mục cần xử lý vào quyết định — <c>docs/api/tri.md</c>.
/// </summary>
/// <remarks>
/// <b><see cref="Priority"/> không phải một nhãn trang trí</b>: chỉ mục <c>Mandatory</c> quyết định
/// kết quả theo dõi hạn sửa (BR-30), nên đặt sai mức ưu tiên là đổi kết luận của cả nhóm mà không
/// ai thấy mình đã đổi nó. Mục <c>Recommended</c> không bao giờ làm nhóm trượt.
/// </remarks>
/// <param name="DecisionId">Quyết định đang ở <c>Draft</c>.</param>
/// <param name="Priority"><c>Mandatory</c> hoặc <c>Recommended</c>.</param>
/// <param name="Title">Nội dung ngắn.</param>
/// <param name="Description">Chi tiết.</param>
/// <param name="ClaimDefinitionId">Nhận định liên quan; <c>null</c> khi mục không thuộc nhận định nào.</param>
/// <param name="DueAt">Hạn riêng; <c>null</c> = theo hạn sửa của quyết định.</param>
public sealed record CreateActionItemCommand(
    int DecisionId,
    string Priority,
    string Title,
    string? Description,
    int? ClaimDefinitionId,
    DateTime? DueAt) : IRequest<ActionItemDto>;

/// <summary>FR-TRI-07 · Kiểm hình dạng đầu vào.</summary>
public sealed class CreateActionItemCommandValidator : AbstractValidator<CreateActionItemCommand>
{
    public CreateActionItemCommandValidator()
    {
        RuleFor(x => x.DecisionId).GreaterThan(0);

        RuleFor(x => x.Priority)
            .Must(ActionItemPriorities.IsValid)
            .WithMessage(
                $"Mức ưu tiên phải là một trong {string.Join(", ", ActionItemPriorities.All)}.");

        RuleFor(x => x.Title).NotEmpty().MaximumLength(300);
        RuleFor(x => x.Description).MaximumLength(4000);
    }
}

/// <summary>FR-TRI-07 · Tạo mục cần xử lý với mã tự sinh theo thứ tự trong quyết định.</summary>
/// <remarks>
/// <para>Quy tắc: NFR-05 (lớp 2) · NFR-13.
/// Lỗi: DECISION_NOT_EDITABLE · VALIDATION_FAILED · NOT_FOUND · FORBIDDEN_ROLE ·
/// FORBIDDEN_ASSIGNMENT.</para>
/// <para>
/// Mã (<c>AI-01</c>, <c>AI-02</c>…) do server sinh, không do client gửi: nó là khoá nghiệp vụ cùng
/// <c>DecisionId</c>, và để client chọn nghĩa là hai người thêm mục cùng lúc sẽ đụng khoá.
/// </para>
/// </remarks>
public sealed class CreateActionItemCommandHandler(
    IApplicationDbContext db,
    TriangulationAccess access)
    : IRequestHandler<CreateActionItemCommand, ActionItemDto>
{
    public async Task<ActionItemDto> Handle(
        CreateActionItemCommand request,
        CancellationToken cancellationToken)
    {
        var decision = await access.RequireDecisionAsync(request.DecisionId, cancellationToken);

        await EnsureCouncilAsync(db, access, decision, cancellationToken);

        DecisionWriteGuard.EnsureEditable(decision);

        var existing = await db.ActionItems
            .AsNoTracking()
            .Where(i => i.DecisionId == decision.Id)
            .Select(i => i.SortOrder)
            .ToListAsync(cancellationToken);

        var nextOrder = existing.Count == 0 ? 1 : existing.Max() + 1;

        var item = new ActionItem
        {
            DecisionId = decision.Id,
            Code = $"AI-{nextOrder:00}",
            Priority = request.Priority,
            Title = request.Title,
            Description = request.Description,
            ClaimDefinitionId = request.ClaimDefinitionId,
            DueAt = request.DueAt,
            Status = ActionItemStatuses.Open,
            SortOrder = nextOrder,
        };

        db.ActionItems.Add(item);
        await db.SaveChangesAsync(cancellationToken);

        var claimCode = await ReadClaimCodeAsync(db, item.ClaimDefinitionId, cancellationToken);

        return TriangulationMapper.ToDto(item, claimCode, decision.RevisionDueAt);
    }

    /// <summary>Người gọi phải ở hội đồng của lượt chấm nhóm này.</summary>
    internal static async Task EnsureCouncilAsync(
        IApplicationDbContext db,
        TriangulationAccess access,
        MilestoneDecision decision,
        CancellationToken cancellationToken)
    {
        var sessionId = await db.ReviewSessions
            .AsNoTracking()
            .Where(s => s.TeamId == decision.TeamId
                && s.RoundId == decision.RoundId
                && s.Status != Domain.Scheduling.ReviewSessionStatuses.Cancelled)
            .Select(s => s.Id)
            .FirstOrDefaultAsync(cancellationToken);

        await access.EnsureCouncilMemberAsync(sessionId, cancellationToken);
    }

    /// <summary>Mã nhận định của mục; <c>null</c> khi mục không gắn nhận định nào.</summary>
    internal static async Task<string?> ReadClaimCodeAsync(
        IApplicationDbContext db,
        int? claimDefinitionId,
        CancellationToken cancellationToken) =>
        claimDefinitionId is { } id
            ? await db.ClaimDefinitions
                .AsNoTracking()
                .Where(c => c.Id == id)
                .Select(c => c.Code)
                .FirstOrDefaultAsync(cancellationToken)
            : null;
}

/// <summary>
/// FR-TRI-07 · Hội đồng sửa một mục cần xử lý — <c>docs/api/tri.md</c>.
/// </summary>
/// <param name="ActionItemId">Mục cần sửa.</param>
/// <param name="Priority"><c>Mandatory</c> hoặc <c>Recommended</c>.</param>
/// <param name="Title">Nội dung ngắn.</param>
/// <param name="Description">Chi tiết.</param>
/// <param name="ClaimDefinitionId">Nhận định liên quan.</param>
/// <param name="DueAt">Hạn riêng.</param>
public sealed record UpdateActionItemCommand(
    int ActionItemId,
    string Priority,
    string Title,
    string? Description,
    int? ClaimDefinitionId,
    DateTime? DueAt) : IRequest<ActionItemDto>;

/// <summary>FR-TRI-07 · Kiểm hình dạng đầu vào.</summary>
public sealed class UpdateActionItemCommandValidator : AbstractValidator<UpdateActionItemCommand>
{
    public UpdateActionItemCommandValidator()
    {
        RuleFor(x => x.ActionItemId).GreaterThan(0);

        RuleFor(x => x.Priority)
            .Must(ActionItemPriorities.IsValid)
            .WithMessage(
                $"Mức ưu tiên phải là một trong {string.Join(", ", ActionItemPriorities.All)}.");

        RuleFor(x => x.Title).NotEmpty().MaximumLength(300);
        RuleFor(x => x.Description).MaximumLength(4000);
    }
}

/// <summary>FR-TRI-07 · Sửa mục cần xử lý khi quyết định còn nháp.</summary>
/// <remarks>
/// <para>Quy tắc: NFR-05 (lớp 2) · NFR-13.
/// Lỗi: DECISION_NOT_EDITABLE · NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT.</para>
/// <para>
/// Mã của mục KHÔNG đổi: nó đã xuất hiện trong biên bản và trong thư gửi nhóm, nên đổi nó sẽ làm
/// hai văn bản nói về hai thứ khác nhau.
/// </para>
/// </remarks>
public sealed class UpdateActionItemCommandHandler(
    IApplicationDbContext db,
    TriangulationAccess access)
    : IRequestHandler<UpdateActionItemCommand, ActionItemDto>
{
    public async Task<ActionItemDto> Handle(
        UpdateActionItemCommand request,
        CancellationToken cancellationToken)
    {
        var item = await db.ActionItems
            .FirstOrDefaultAsync(i => i.Id == request.ActionItemId, cancellationToken)
            ?? throw new NotFoundException("mục cần xử lý", request.ActionItemId);

        var decision = await access.RequireDecisionAsync(item.DecisionId, cancellationToken);

        await CreateActionItemCommandHandler.EnsureCouncilAsync(
            db, access, decision, cancellationToken);

        DecisionWriteGuard.EnsureEditable(decision);

        item.Priority = request.Priority;
        item.Title = request.Title;
        item.Description = request.Description;
        item.ClaimDefinitionId = request.ClaimDefinitionId;
        item.DueAt = request.DueAt;

        await db.SaveChangesAsync(cancellationToken);

        var claimCode = await CreateActionItemCommandHandler.ReadClaimCodeAsync(
            db, item.ClaimDefinitionId, cancellationToken);

        return TriangulationMapper.ToDto(item, claimCode, decision.RevisionDueAt);
    }
}

/// <summary>
/// FR-TRI-07 · Hội đồng xoá một mục cần xử lý khỏi nháp — <c>docs/api/tri.md</c>.
/// </summary>
/// <remarks>
/// Xoá CỨNG, khác với dòng biên bản (xoá mềm): một mục chưa bao giờ ra khỏi nháp thì chưa có ai
/// dựa vào nó, nên không có gì phải truy vết. Nháp đã gửi duyệt thì không xoá được nữa
/// (<c>DECISION_NOT_EDITABLE</c>).
/// </remarks>
/// <param name="ActionItemId">Mục cần xoá.</param>
public sealed record DeleteActionItemCommand(int ActionItemId) : IRequest<Unit>;

/// <summary>FR-TRI-07 · Xoá mục cần xử lý khi quyết định còn nháp.</summary>
/// <remarks>
/// <para>Quy tắc: NFR-05 (lớp 2) · NFR-13.
/// Lỗi: DECISION_NOT_EDITABLE · NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT.</para>
/// </remarks>
public sealed class DeleteActionItemCommandHandler(
    IApplicationDbContext db,
    TriangulationAccess access)
    : IRequestHandler<DeleteActionItemCommand, Unit>
{
    public async Task<Unit> Handle(
        DeleteActionItemCommand request,
        CancellationToken cancellationToken)
    {
        var item = await db.ActionItems
            .FirstOrDefaultAsync(i => i.Id == request.ActionItemId, cancellationToken)
            ?? throw new NotFoundException("mục cần xử lý", request.ActionItemId);

        var decision = await access.RequireDecisionAsync(item.DecisionId, cancellationToken);

        await CreateActionItemCommandHandler.EnsureCouncilAsync(
            db, access, decision, cancellationToken);

        DecisionWriteGuard.EnsureEditable(decision);

        db.ActionItems.Remove(item);
        await db.SaveChangesAsync(cancellationToken);

        return Unit.Value;
    }
}

/// <summary>
/// FR-TRI-11 · Leader của nhóm trả lời một mục cần xử lý — <c>docs/api/tri.md</c>.
/// </summary>
/// <remarks>
/// <para>
/// <b>Chỉ leader</b> (BR-05): một trả lời là lời của cả nhóm, nên nó phải có một người chịu trách
/// nhiệm. Trước HẠN của mục — và hạn đó là hạn riêng nếu có, nếu không thì hạn sửa của quyết định
/// (<see cref="ActionItem.EffectiveDueAt"/>).
/// </para>
/// <para>
/// Một mục bị <c>Rejected</c> nhận trả lời LẠI được nếu còn hạn: nếu không thì một lần từ chối là
/// bản án, và ghi chú bắt buộc của người từ chối trở nên vô nghĩa.
/// </para>
/// </remarks>
/// <param name="ActionItemId">Mục cần trả lời.</param>
/// <param name="Response">Nhóm đã làm gì.</param>
/// <param name="ResponseArtifactId">Tài liệu minh chứng; <c>null</c> khi không có.</param>
public sealed record RespondToActionItemCommand(
    int ActionItemId,
    string Response,
    int? ResponseArtifactId) : IRequest<ActionItemDto>;

/// <summary>FR-TRI-11 · Kiểm hình dạng đầu vào.</summary>
public sealed class RespondToActionItemCommandValidator
    : AbstractValidator<RespondToActionItemCommand>
{
    public RespondToActionItemCommandValidator()
    {
        RuleFor(x => x.ActionItemId).GreaterThan(0);
        RuleFor(x => x.Response).NotEmpty().MaximumLength(4000);
    }
}

/// <summary>FR-TRI-11 · Ghi trả lời và chuyển mục sang <c>Submitted</c>.</summary>
/// <remarks>
/// <para>Quy tắc: BR-05 · NFR-05 (lớp 2) · NFR-13.
/// Lỗi: ACTION_ITEM_NOT_OPEN_FOR_RESPONSE · ACTION_ITEM_PAST_DUE · DECISION_STATUS_INVALID ·
/// NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT.</para>
/// <para>
/// Quyết định phải ĐÃ CÔNG BỐ: trước đó nhóm chưa được biết về mục nào (BR-23), nên một trả lời
/// khi đó là dấu hiệu nội dung đã rò rỉ.
/// </para>
/// </remarks>
public sealed class RespondToActionItemCommandHandler(
    IApplicationDbContext db,
    TriangulationAccess access,
    IDateTimeProvider clock)
    : IRequestHandler<RespondToActionItemCommand, ActionItemDto>
{
    public async Task<ActionItemDto> Handle(
        RespondToActionItemCommand request,
        CancellationToken cancellationToken)
    {
        var item = await db.ActionItems
            .FirstOrDefaultAsync(i => i.Id == request.ActionItemId, cancellationToken)
            ?? throw new NotFoundException("mục cần xử lý", request.ActionItemId);

        var decision = await access.RequireDecisionAsync(item.DecisionId, cancellationToken);
        var userId = await access.EnsureTeamLeaderAsync(decision.TeamId, cancellationToken);

        DecisionWriteGuard.EnsureStatus(decision, DecisionStatuses.Published);

        if (!item.AcceptsResponse)
        {
            throw TriangulationErrors.ActionItemNotOpenForResponse(item.Id, item.Status);
        }

        // Hạn thực tế do Domain tính — ba chỗ phải cho cùng câu trả lời (ActionItem.EffectiveDueAt).
        if (item.EffectiveDueAt(decision.RevisionDueAt) is { } dueAt && clock.UtcNow > dueAt)
        {
            throw TriangulationErrors.ActionItemPastDue(item.Id, dueAt);
        }

        // Id tuần tự, đoán được: thiếu phép kiểm này thì một nhóm đính được tài liệu của nhóm khác, và
        // người xác minh sẽ mở nó ra. 404 chứ không 403 — không xác nhận tài liệu đó tồn tại.
        if (request.ResponseArtifactId is { } artifactId
            && !await db.SubmissionArtifacts.AnyAsync(
                a => a.Id == artifactId && a.Submission.TeamId == decision.TeamId, cancellationToken))
        {
            throw new NotFoundException("tài liệu minh chứng", artifactId);
        }

        item.Response = request.Response;
        item.ResponseArtifactId = request.ResponseArtifactId;
        item.RespondedByUserId = userId;
        item.RespondedAt = clock.UtcNow;
        item.Status = ActionItemStatuses.Submitted;

        // Gửi lại sau một lần từ chối: xoá dấu vết của lần xác minh trước, vì nó nói về một trả
        // lời khác. Giữ lại sẽ làm giao diện hiện "đã bị từ chối" cạnh một trả lời vừa gửi.
        item.VerifiedByLecturerId = null;
        item.VerifiedAt = null;
        item.VerificationNote = null;

        await db.SaveChangesAsync(cancellationToken);

        var claimCode = await CreateActionItemCommandHandler.ReadClaimCodeAsync(
            db, item.ClaimDefinitionId, cancellationToken);

        return TriangulationMapper.ToDto(item, claimCode, decision.RevisionDueAt);
    }
}

/// <summary>
/// FR-TRI-12 · Người chấm xác minh hoặc từ chối một trả lời — <c>docs/api/tri.md</c>.
/// </summary>
/// <remarks>
/// <para>
/// Ai xác minh được: thành viên hội đồng của lượt; ở Review 1 và Review 2 thì GVHD của nhóm cũng
/// được (FR-TRI-12) ⚠ SRS §5.4 #10 còn mở về trường hợp phản biện không còn.
/// </para>
/// <para>
/// <b>Từ chối BẮT BUỘC có ghi chú</b>: nhóm gửi lại được nếu còn hạn, nên ghi chú là thứ duy nhất
/// nói cho họ biết còn thiếu gì.
/// </para>
/// </remarks>
/// <param name="ActionItemId">Mục đang ở <c>Submitted</c>.</param>
/// <param name="Verify"><c>true</c> = xác minh, <c>false</c> = từ chối.</param>
/// <param name="Note">Ghi chú; BẮT BUỘC khi từ chối.</param>
public sealed record VerifyActionItemCommand(int ActionItemId, bool Verify, string? Note)
    : IRequest<ActionItemDto>;

/// <summary>FR-TRI-12 · Kiểm hình dạng đầu vào.</summary>
public sealed class VerifyActionItemCommandValidator : AbstractValidator<VerifyActionItemCommand>
{
    public VerifyActionItemCommandValidator()
    {
        RuleFor(x => x.ActionItemId).GreaterThan(0);
        RuleFor(x => x.Note).MaximumLength(2000);
    }
}

/// <summary>FR-TRI-12 · Chuyển mục sang <c>Verified</c> hoặc <c>Rejected</c> kèm dấu vết.</summary>
/// <remarks>
/// <para>Quy tắc: BR-30 (mục <c>Verified</c> là thứ job FR-TRI-10 đếm) · NFR-05 (lớp 2) · NFR-13.
/// Lỗi: ACTION_ITEM_NOT_SUBMITTED · VERIFICATION_NOTE_REQUIRED · NOT_FOUND · FORBIDDEN_ROLE ·
/// FORBIDDEN_ASSIGNMENT.</para>
/// </remarks>
public sealed class VerifyActionItemCommandHandler(
    IApplicationDbContext db,
    TriangulationAccess access,
    IDateTimeProvider clock)
    : IRequestHandler<VerifyActionItemCommand, ActionItemDto>
{
    public async Task<ActionItemDto> Handle(
        VerifyActionItemCommand request,
        CancellationToken cancellationToken)
    {
        var item = await db.ActionItems
            .FirstOrDefaultAsync(i => i.Id == request.ActionItemId, cancellationToken)
            ?? throw new NotFoundException("mục cần xử lý", request.ActionItemId);

        var decision = await access.RequireDecisionAsync(item.DecisionId, cancellationToken);

        var outcomeMode = await db.AssessmentRounds
            .AsNoTracking()
            .Where(r => r.Id == decision.RoundId)
            .Select(r => r.OutcomeMode)
            .FirstAsync(cancellationToken);

        var userId = await access.EnsureCanVerifyActionItemAsync(
            decision.TeamId, decision.RoundId, outcomeMode, cancellationToken);

        if (item.Status != ActionItemStatuses.Submitted)
        {
            throw TriangulationErrors.ActionItemNotSubmitted(item.Id, item.Status);
        }

        if (!request.Verify && string.IsNullOrWhiteSpace(request.Note))
        {
            throw TriangulationErrors.VerificationNoteRequired();
        }

        item.Status = request.Verify ? ActionItemStatuses.Verified : ActionItemStatuses.Rejected;
        item.VerifiedByLecturerId = userId;
        item.VerifiedAt = clock.UtcNow;
        item.VerificationNote = request.Note;

        await db.SaveChangesAsync(cancellationToken);

        var claimCode = await CreateActionItemCommandHandler.ReadClaimCodeAsync(
            db, item.ClaimDefinitionId, cancellationToken);

        return TriangulationMapper.ToDto(item, claimCode, decision.RevisionDueAt);
    }
}
