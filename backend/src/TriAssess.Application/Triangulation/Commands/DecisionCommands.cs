using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Common.Errors;
using TriAssess.Application.Triangulation.Common;
using TriAssess.Application.Triangulation.Queries;
using TriAssess.Domain.Academic;
using TriAssess.Domain.Observations;
using TriAssess.Domain.Triangulation;

namespace TriAssess.Application.Triangulation.Commands;

/// <summary>
/// FR-TRI-06 · Hội đồng tạo NHÁP quyết định của một mốc — <c>docs/api/tri.md</c>.
/// </summary>
/// <remarks>
/// <para>
/// Nháp được tạo với <b>gợi ý đã tính sẵn</b> (FR-TRI-05) và <b>biên bản đã ghép</b> từ các dòng
/// <c>SessionMinuteEntries</c> kèm tên tác giả (FR-OBS-11). Hai thứ đó không phải dữ liệu người
/// gửi lên: gợi ý là hệ quả của các nhận định đã chốt, và biên bản là bản ghi của buổi.
/// </para>
/// <para>
/// <b>Ở mốc không ra kết luận (Review 1, Review 2) bản ghi vẫn được tạo</b> với mọi cột kết luận
/// trống, và BR-28 không áp (FR-TRI-06). Quyết định ở đó tồn tại để giữ biên bản và các mục cần
/// xử lý — thứ nhóm phải sửa trước mốc sau.
/// </para>
/// <para>
/// <see cref="MilestoneDecision.FrameworkId"/> và phiên bản của nó được CHÉP tại đây (FR-FWK-07):
/// quyết định phải giải thích được bằng đúng bộ ngưỡng đã dùng, kể cả khi khung về sau được
/// <c>Archived</c>.
/// </para>
/// </remarks>
/// <param name="ReviewSessionId">Lượt review của nhóm ở mốc đó.</param>
public sealed record CreateDecisionDraftCommand(int ReviewSessionId) : IRequest<DecisionDto>;

/// <summary>FR-TRI-06 · Tạo bản ghi quyết định ở <c>Draft</c>, điền gợi ý và biên bản.</summary>
/// <remarks>
/// <para>Quy tắc: BR-27 · BR-28 · BR-35 · NFR-05 (lớp 2) · NFR-13.
/// Lỗi: DECISION_ALREADY_EXISTS · NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT.</para>
/// <para>
/// Nháp KHÔNG chọn kết luận nào: <c>FinalOutcome</c> để trống cho hội đồng điền ở
/// <see cref="UpdateDecisionDraftCommand"/>. Điền sẵn bằng gợi ý sẽ làm hội đồng bấm qua mà không
/// đọc, và cả cơ chế BR-28 mất ý nghĩa.
/// </para>
/// </remarks>
public sealed class CreateDecisionDraftCommandHandler(
    IApplicationDbContext db,
    TriangulationAccess access,
    SuggestedOutcomeReader suggestedOutcomes,
    DecisionReader reader)
    : IRequestHandler<CreateDecisionDraftCommand, DecisionDto>
{
    public async Task<DecisionDto> Handle(
        CreateDecisionDraftCommand request,
        CancellationToken cancellationToken)
    {
        var session = await access.RequireSessionAsync(request.ReviewSessionId, cancellationToken);
        var (userId, _) = await access.EnsureCouncilMemberAsync(session.Id, cancellationToken);

        var existing = await db.MilestoneDecisions
            .AsNoTracking()
            .Where(d => d.TeamId == session.TeamId && d.RoundId == session.RoundId)
            .Select(d => new { d.Id })
            .FirstOrDefaultAsync(cancellationToken);

        if (existing is not null)
        {
            throw TriangulationErrors.DecisionAlreadyExists(
                existing.Id, session.TeamId, session.RoundId);
        }

        var round = await db.AssessmentRounds
            .AsNoTracking()
            .Where(r => r.Id == session.RoundId)
            .Select(r => new { r.OutcomeMode, r.FrameworkId, r.SourceRoundId })
            .FirstAsync(cancellationToken);

        // Mốc Council 2 kế thừa khung từ mốc nguồn (AssessmentRound.InheritsFrameworkFromSourceRound),
        // nên khung của quyết định phải tra qua đó — không phải một lỗi dữ liệu.
        var frameworkId = round.FrameworkId
            ?? await db.AssessmentRounds
                .AsNoTracking()
                .Where(r => r.Id == round.SourceRoundId)
                .Select(r => r.FrameworkId)
                .FirstOrDefaultAsync(cancellationToken)
            ?? throw new ConflictException(
                "Mốc này chưa gắn khung đánh giá nên chưa soạn quyết định được. Program Manager "
                + "gắn khung đã publish vào mốc trước (FR-ACD-04).",
                ErrorCodes.Conflict,
                "Mốc chưa gắn khung đánh giá",
                new Dictionary<string, object?> { ["roundId"] = session.RoundId });

        var frameworkVersion = await db.AssessmentFrameworks
            .AsNoTracking()
            .Where(f => f.Id == frameworkId)
            .Select(f => f.Version)
            .FirstAsync(cancellationToken);

        var decision = new MilestoneDecision
        {
            TeamId = session.TeamId,
            RoundId = session.RoundId,
            FrameworkId = frameworkId,
            FrameworkVersion = frameworkVersion,
            Status = DecisionStatuses.Draft,
            PreparedByLecturerId = userId,
            Minutes = await ComposeMinutesAsync(session.Id, cancellationToken),
        };

        // Mốc không ra kết luận thì KHÔNG tính gợi ý (BR-27): mọi cột kết luận để trống.
        if (round.OutcomeMode != OutcomeModes.None)
        {
            var suggested = await suggestedOutcomes.ReadAsync(
                session.TeamId, session.RoundId, cancellationToken);

            decision.SuggestedOutcome = suggested.TeamOutcome;
            decision.SuggestedOutcomeClaimCodes = TriangulationMapper.SerialiseClaimCodes(
                suggested.TeamReasonClaimCodes);

            foreach (var student in suggested.Students)
            {
                decision.StudentOutcomes.Add(new DecisionStudentOutcome
                {
                    StudentId = student.StudentId,
                    SuggestedOutcome = student.Outcome,
                    ReasonClaimCodes = TriangulationMapper.SerialiseClaimCodes(
                        student.ReasonClaimCodes),
                });
            }
        }

        db.MilestoneDecisions.Add(decision);
        await db.SaveChangesAsync(cancellationToken);

        return await reader.ReadAsync(decision.Id, cancellationToken);
    }

    /// <summary>
    /// Ghép các dòng biên bản của buổi thành một văn bản, kèm tên tác giả (FR-OBS-11).
    /// </summary>
    /// <remarks>
    /// Chép thành văn bản thay vì đọc lại lúc in: dòng biên bản có xoá mềm và sửa được, nên một
    /// biên bản đọc lúc in sẽ khác biên bản mà hội đồng đã ký. Dòng đã xoá mềm KHÔNG vào bản ghép.
    /// </remarks>
    private async Task<string?> ComposeMinutesAsync(
        int reviewSessionId,
        CancellationToken cancellationToken)
    {
        var entries = await db.SessionMinuteEntries
            .AsNoTracking()
            .Where(e => e.ReviewSessionId == reviewSessionId && e.DeletedAt == null)
            .OrderBy(e => e.Sequence)
            .Select(e => new { e.Sequence, e.Content, AuthorName = e.AuthorUser.FullName })
            .ToListAsync(cancellationToken);

        if (entries.Count == 0) return null;

        return string.Join(
            Environment.NewLine,
            entries.Select(e => $"{e.Sequence}. [{e.AuthorName}] {e.Content}"));
    }
}

/// <summary>
/// FR-TRI-06 · Hội đồng điền hoặc sửa nháp quyết định — <c>docs/api/tri.md</c>.
/// </summary>
/// <remarks>
/// <b>Đây là chỗ BR-28 chặn.</b> Kết luận gửi lên không được tốt hơn gợi ý; xấu hơn thì phải có
/// lý do; kết luận của từng sinh viên không được tốt hơn kết luận của nhóm (BR-35). Cả ba đi qua
/// <see cref="DecisionWriteGuard"/>.
/// </remarks>
/// <param name="DecisionId">Quyết định đang ở <c>Draft</c>.</param>
/// <param name="FinalOutcome">Kết luận của nhóm; <c>null</c> = chưa chọn.</param>
/// <param name="OutcomeNote">Lý do, BẮT BUỘC khi chọn xấu hơn gợi ý.</param>
/// <param name="RevisionDueAt">Hạn sửa, BẮT BUỘC với <c>PassWithRevisions</c>.</param>
/// <param name="StudentOutcomes">Kết luận của từng sinh viên.</param>
public sealed record UpdateDecisionDraftCommand(
    int DecisionId,
    string? FinalOutcome,
    string? OutcomeNote,
    DateTime? RevisionDueAt,
    IReadOnlyList<StudentOutcomeInput> StudentOutcomes) : IRequest<DecisionDto>;

/// <summary>Kết luận của MỘT sinh viên mà hội đồng gửi lên.</summary>
/// <param name="StudentId"><c>Students.UserId</c>.</param>
/// <param name="FinalOutcome">Kết luận; <c>null</c> = chưa chọn.</param>
/// <param name="OutcomeNote">Lý do, BẮT BUỘC khi xấu hơn gợi ý của chính sinh viên đó.</param>
public sealed record StudentOutcomeInput(int StudentId, string? FinalOutcome, string? OutcomeNote);

/// <summary>FR-TRI-06 · Kiểm hình dạng đầu vào.</summary>
/// <remarks>
/// Validator chỉ kiểm giá trị có thuộc danh mục bốn kết luận hay không. Việc nó có TỐT HƠN gợi ý
/// hay không cần đọc gợi ý từ database, nên nó thuộc handler (CLAUDE.md §2.1).
/// </remarks>
public sealed class UpdateDecisionDraftCommandValidator : AbstractValidator<UpdateDecisionDraftCommand>
{
    public UpdateDecisionDraftCommandValidator()
    {
        RuleFor(x => x.DecisionId).GreaterThan(0);

        RuleFor(x => x.FinalOutcome)
            .Must(MilestoneOutcomes.IsValid)
            .When(x => x.FinalOutcome is not null)
            .WithMessage($"Kết luận phải là một trong {string.Join(", ", MilestoneOutcomes.All)}.");

        RuleFor(x => x.OutcomeNote).MaximumLength(2000);

        RuleForEach(x => x.StudentOutcomes).ChildRules(student =>
        {
            student.RuleFor(s => s.StudentId).GreaterThan(0);

            student.RuleFor(s => s.FinalOutcome)
                .Must(MilestoneOutcomes.IsValid)
                .When(s => s.FinalOutcome is not null)
                .WithMessage(
                    $"Kết luận phải là một trong {string.Join(", ", MilestoneOutcomes.All)}.");

            student.RuleFor(s => s.OutcomeNote).MaximumLength(2000);
        });
    }
}

/// <summary>FR-TRI-06 · Ghi kết luận vào nháp sau khi qua BR-28, BR-35 và kế hoạch sửa.</summary>
/// <remarks>
/// <para>Quy tắc: BR-28 · BR-35 · NFR-05 (lớp 2) · NFR-13.
/// Lỗi: DECISION_NOT_EDITABLE · OUTCOME_BETTER_THAN_SUGGESTED · OUTCOME_NOTE_REQUIRED ·
/// STUDENT_OUTCOME_BETTER_THAN_TEAM · REVISION_PLAN_REQUIRED · OUTCOME_MODE_NOT_CLAIM_CEILING ·
/// VALIDATION_FAILED · NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT.</para>
/// <para>
/// <b>Gợi ý được đọc LẠI từ dữ liệu hiện tại, không dùng giá trị đã lưu ở nháp.</b> Lý do: quan
/// sát có thể đã đổi từ lúc tạo nháp (một xung đột vừa được chốt), và BR-28 phải so với gợi ý ĐANG
/// đúng — so với một gợi ý cũ sẽ cho hội đồng chọn một kết luận mà dữ liệu hiện tại không cho phép.
/// Giá trị mới cũng được ghi lại vào nháp để hai bên không lệch.
/// </para>
/// </remarks>
public sealed class UpdateDecisionDraftCommandHandler(
    IApplicationDbContext db,
    TriangulationAccess access,
    SuggestedOutcomeReader suggestedOutcomes,
    DecisionReader reader)
    : IRequestHandler<UpdateDecisionDraftCommand, DecisionDto>
{
    public async Task<DecisionDto> Handle(
        UpdateDecisionDraftCommand request,
        CancellationToken cancellationToken)
    {
        var decision = await access.RequireDecisionAsync(request.DecisionId, cancellationToken);

        var session = await db.ReviewSessions
            .AsNoTracking()
            .Where(s => s.TeamId == decision.TeamId
                && s.RoundId == decision.RoundId
                && s.Status != Domain.Scheduling.ReviewSessionStatuses.Cancelled)
            .Select(s => s.Id)
            .FirstOrDefaultAsync(cancellationToken);

        await access.EnsureCouncilMemberAsync(session, cancellationToken);

        DecisionWriteGuard.EnsureEditable(decision);

        var outcomeMode = await db.AssessmentRounds
            .AsNoTracking()
            .Where(r => r.Id == decision.RoundId)
            .Select(r => r.OutcomeMode)
            .FirstAsync(cancellationToken);

        // BR-27 · Mốc không ra kết luận thì không nhận kết luận nào. Ném thay vì bỏ qua im lặng:
        // một client gửi kết luận cho Review 1 là một client đang hiểu sai mô hình, và một lần bỏ
        // qua im lặng sẽ làm họ tưởng nó đã được lưu.
        if (outcomeMode == OutcomeModes.None
            && (request.FinalOutcome is not null || request.StudentOutcomes.Count > 0))
        {
            throw TriangulationErrors.OutcomeModeNotClaimCeiling(decision.RoundId, outcomeMode);
        }

        var suggested = await suggestedOutcomes.ReadAsync(
            decision.TeamId, decision.RoundId, cancellationToken);

        DecisionWriteGuard.EnsureOutcomeAllowed(
            request.FinalOutcome,
            suggested.TeamOutcome,
            request.OutcomeNote,
            suggested.TeamReasonClaimCodes);

        var mandatoryActionItemCount = await db.ActionItems
            .AsNoTracking()
            .CountAsync(
                i => i.DecisionId == decision.Id && i.Priority == ActionItemPriorities.Mandatory,
                cancellationToken);

        DecisionWriteGuard.EnsureRevisionPlan(
            request.FinalOutcome, request.RevisionDueAt, mandatoryActionItemCount);

        decision.FinalOutcome = request.FinalOutcome;
        decision.OutcomeNote = request.OutcomeNote;
        decision.RevisionDueAt = request.RevisionDueAt;

        // Gợi ý được ghi lại theo dữ liệu hiện tại — xem ghi chú của handler.
        decision.SuggestedOutcome = suggested.TeamOutcome;
        decision.SuggestedOutcomeClaimCodes = TriangulationMapper.SerialiseClaimCodes(
            suggested.TeamReasonClaimCodes);

        await ApplyStudentOutcomesAsync(decision, request, suggested, cancellationToken);

        decision.RowVersion++;

        await db.SaveChangesAsync(cancellationToken);

        return await reader.ReadAsync(decision.Id, cancellationToken);
    }

    /// <summary>Ghi kết luận của từng sinh viên sau khi qua BR-28 và BR-35.</summary>
    /// <remarks>
    /// Chỉ ghi những sinh viên có trong request: một request chỉ sửa một người không được xoá kết
    /// luận của những người khác. Sinh viên không thuộc nhóm bị BỎ QUA — khoá nghiệp vụ của
    /// <c>DecisionStudentOutcomes</c> đã chặn, nhưng bỏ qua ở đây cho thông điệp rõ hơn một lỗi
    /// khoá ngoại.
    /// </remarks>
    private async Task ApplyStudentOutcomesAsync(
        MilestoneDecision decision,
        UpdateDecisionDraftCommand request,
        SuggestedOutcomeFacts suggested,
        CancellationToken cancellationToken)
    {
        if (request.StudentOutcomes.Count == 0) return;

        var rows = await db.DecisionStudentOutcomes
            .Where(o => o.DecisionId == decision.Id)
            .ToListAsync(cancellationToken);

        var byStudent = rows.ToDictionary(o => o.StudentId);

        foreach (var input in request.StudentOutcomes)
        {
            var studentSuggestion = suggested.Students
                .FirstOrDefault(s => s.StudentId == input.StudentId);

            if (studentSuggestion is null) continue;

            DecisionWriteGuard.EnsureOutcomeAllowed(
                input.FinalOutcome,
                studentSuggestion.Outcome,
                input.OutcomeNote,
                studentSuggestion.ReasonClaimCodes);

            // BR-35 · So với kết luận hội đồng vừa chọn cho NHÓM, không với gợi ý: hội đồng có thể
            // đã siết kết luận nhóm xuống, và khi đó không sinh viên nào được ở trên mức đó.
            DecisionWriteGuard.EnsureStudentOutcomeAllowed(
                input.StudentId, input.FinalOutcome, request.FinalOutcome);

            if (!byStudent.TryGetValue(input.StudentId, out var row))
            {
                row = new DecisionStudentOutcome
                {
                    DecisionId = decision.Id,
                    StudentId = input.StudentId,
                };

                db.DecisionStudentOutcomes.Add(row);
                byStudent[input.StudentId] = row;
            }

            row.SuggestedOutcome = studentSuggestion.Outcome;
            row.ReasonClaimCodes = TriangulationMapper.SerialiseClaimCodes(
                studentSuggestion.ReasonClaimCodes);
            row.FinalOutcome = input.FinalOutcome;
            row.OutcomeNote = input.OutcomeNote;
        }
    }
}

/// <summary>
/// FR-TRI-06 · Gửi quyết định cho hội đồng duyệt — <c>docs/api/tri.md</c>.
/// </summary>
/// <remarks>
/// <b>Đây là chỗ BR-32 chặn</b>: ở mốc ràng buộc, còn nhận định bắt buộc ở <c>Pending</c> hoặc
/// <c>Conflict</c> thì không gửi duyệt được. Ở Review 1 và Review 2 đó chỉ là cảnh báo, nên lần
/// kiểm không áp (FR-TRI-04).
/// </remarks>
/// <param name="DecisionId">Quyết định đang ở <c>Draft</c>.</param>
public sealed record SubmitDecisionForApprovalCommand(int DecisionId) : IRequest<DecisionDto>;

/// <summary>FR-TRI-06 · Chuyển quyết định sang <c>PendingApproval</c> sau khi qua BR-32.</summary>
/// <remarks>
/// <para>Quy tắc: BR-29 (mốc tính hạn công bố) · BR-32 · NFR-05 (lớp 2) · NFR-13.
/// Lỗi: DECISION_NOT_EDITABLE · MANDATORY_CLAIMS_UNSETTLED · STUDENT_OUTCOMES_INCOMPLETE ·
/// REVISION_PLAN_REQUIRED · ROUND_CRITERIA_NOT_CONFIGURED · DEFENSE_SCORES_INCOMPLETE ·
/// PASS_THRESHOLD_NOT_CONFIGURED · NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT.</para>
/// <para>
/// <c>SubmittedForApprovalAt</c> là mốc mà BR-29 đo hạn công bố từ đó — không phải lúc buổi review
/// kết thúc. Lý do: hội đồng soạn quyết định sau buổi, và hạn 48 giờ của BR-29 là hạn cho việc
/// CÔNG BỐ sau khi nội dung đã chốt.
/// </para>
/// </remarks>
public sealed class SubmitDecisionForApprovalCommandHandler(
    IApplicationDbContext db,
    TriangulationAccess access,
    DecisionWriteGuard guard,
    SuggestedOutcomeReader suggestedOutcomes,
    DefenseScoreAggregator scoreAggregator,
    DecisionReader reader,
    IDateTimeProvider clock)
    : IRequestHandler<SubmitDecisionForApprovalCommand, DecisionDto>
{
    public async Task<DecisionDto> Handle(
        SubmitDecisionForApprovalCommand request,
        CancellationToken cancellationToken)
    {
        var decision = await access.RequireDecisionAsync(request.DecisionId, cancellationToken);

        var session = await db.ReviewSessions
            .AsNoTracking()
            .Where(s => s.TeamId == decision.TeamId
                && s.RoundId == decision.RoundId
                && s.Status != Domain.Scheduling.ReviewSessionStatuses.Cancelled)
            .Select(s => s.Id)
            .FirstOrDefaultAsync(cancellationToken);

        await access.EnsureCouncilMemberAsync(session, cancellationToken);

        DecisionWriteGuard.EnsureEditable(decision);

        var round = await db.AssessmentRounds
            .AsNoTracking()
            .Where(r => r.Id == decision.RoundId)
            .Select(r => new { r.OutcomeMode, r.FrameworkId })
            .FirstAsync(cancellationToken);

        var outcomeMode = round.OutcomeMode;

        DecisionWriteGuard.EnsureRoundHasCriteria(decision.RoundId, outcomeMode, round.FrameworkId);

        var suggested = await suggestedOutcomes.ReadAsync(
            decision.TeamId, decision.RoundId, cancellationToken);

        // BR-32 · Chỉ chặn ở mốc RÀNG BUỘC; ở Review 1 và Review 2 đây là cảnh báo mà endpoint đọc
        // đã trả về (SuggestedOutcomeDto.UnsettledBlocksApproval).
        if (SuggestedOutcomeReader.UnsettledBlocksApproval(outcomeMode)
            && suggested.UnsettledMandatoryClaimCodes.Count > 0)
        {
            throw TriangulationErrors.MandatoryClaimsUnsettled(
                suggested.PendingMandatoryClaimCodes,
                suggested.ConflictMandatoryClaimCodes);
        }

        if (outcomeMode != OutcomeModes.None)
        {
            await EnsureStudentOutcomesCompleteAsync(decision, outcomeMode, cancellationToken);
        }

        if (outcomeMode == OutcomeModes.ScoreMatrix)
        {
            await EnsureDefenseScoresCompleteAsync(decision, session, cancellationToken);
        }

        var mandatoryActionItemCount = await db.ActionItems
            .AsNoTracking()
            .CountAsync(
                i => i.DecisionId == decision.Id && i.Priority == ActionItemPriorities.Mandatory,
                cancellationToken);

        DecisionWriteGuard.EnsureRevisionPlan(
            decision.FinalOutcome, decision.RevisionDueAt, mandatoryActionItemCount);

        // Gửi duyệt lại sau một lần từ chối phải bắt đầu từ bảng chữ ký TRỐNG (BR-09): chữ ký cũ
        // là chữ ký trên nội dung cũ.
        await guard.ClearSignaturesAsync(decision, cancellationToken);

        decision.Status = DecisionStatuses.PendingApproval;
        decision.SubmittedForApprovalAt = clock.UtcNow;
        decision.RowVersion++;

        await db.SaveChangesAsync(cancellationToken);

        return await reader.ReadAsync(decision.Id, cancellationToken);
    }

    /// <summary>
    /// FR-TRI-06 · Mọi thành viên nhóm phải có kết luận trước khi gửi duyệt.
    /// </summary>
    /// <remarks>
    /// BR-35 áp cho TỪNG người, nên một người bị bỏ trống là một người không có kết quả nào — và
    /// quyết định đã công bố sẽ không nói được gì về họ.
    /// </remarks>
    private async Task EnsureStudentOutcomesCompleteAsync(
        MilestoneDecision decision,
        string outcomeMode,
        CancellationToken cancellationToken)
    {
        var studentIds = await db.TeamMembers
            .AsNoTracking()
            .Where(m => m.TeamId == decision.TeamId)
            .Select(m => m.StudentId)
            .ToListAsync(cancellationToken);

        var decided = await db.DecisionStudentOutcomes
            .AsNoTracking()
            .Where(o => o.DecisionId == decision.Id && o.FinalOutcome != null)
            .Select(o => o.StudentId)
            .ToListAsync(cancellationToken);

        // Ở mốc ma trận điểm, kết luận của sinh viên do FR-TRI-13 tính lúc công bố, không do hội
        // đồng chọn tay — nên lần kiểm này không áp.
        if (outcomeMode == OutcomeModes.ScoreMatrix) return;

        var missing = studentIds.Except(decided).ToList();

        if (missing.Count > 0)
        {
            throw TriangulationErrors.StudentOutcomesIncomplete(missing);
        }
    }

    /// <summary>
    /// FR-TRI-13 · Ma trận điểm phải đủ điểm của MỌI thành viên hội đồng (MSG-TRI-05).
    /// </summary>
    private async Task EnsureDefenseScoresCompleteAsync(
        MilestoneDecision decision,
        int reviewSessionId,
        CancellationToken cancellationToken)
    {
        var facts = await scoreAggregator.ReadAsync(
            reviewSessionId, decision.TeamId, decision.RoundId, cancellationToken);

        if (facts.PassScoreThreshold is null && facts.FrameworkId is { } frameworkId)
        {
            throw TriangulationErrors.PassThresholdNotConfigured(frameworkId);
        }

        if (facts.MissingCellCount > 0)
        {
            throw TriangulationErrors.DefenseScoresIncomplete(facts.MissingCellCount);
        }
    }
}
