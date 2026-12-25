using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Common.Errors;
using TriAssess.Application.Triangulation.Common;
using TriAssess.Application.Triangulation.Queries;
using TriAssess.Domain.Academic;
using TriAssess.Domain.Triangulation;

namespace TriAssess.Application.Triangulation.Commands;

/// <summary>
/// FR-TRI-08 · Một thành viên hội đồng DUYỆT hoặc TỪ CHỐI quyết định — <c>docs/api/tri.md</c>.
/// </summary>
/// <remarks>
/// <para>
/// <b>BR-09: quyết định <c>Approved</c> khi MỌI thành viên hội đồng đã duyệt</b> — không phải khi
/// Chủ tịch duyệt, và không phải theo đa số. Mẫu số là danh sách thành viên hội đồng của lượt,
/// đọc qua <see cref="DecisionWriteGuard.CountCouncilMembersAsync"/>.
/// </para>
/// <para>
/// <b>Một lần TỪ CHỐI xoá sạch mọi chữ ký và trả quyết định về <c>Draft</c></b>: một chữ ký là chữ
/// ký trên MỘT nội dung, nên giữ lại chữ ký cũ sau khi hội đồng sửa nội dung nghĩa là hệ thống nói
/// một người đã duyệt thứ họ chưa từng đọc.
/// </para>
/// </remarks>
/// <param name="DecisionId">Quyết định đang ở <c>PendingApproval</c>.</param>
/// <param name="Approve"><c>true</c> = duyệt, <c>false</c> = từ chối.</param>
/// <param name="Comment">Nhận xét; BẮT BUỘC khi từ chối.</param>
public sealed record SignDecisionCommand(int DecisionId, bool Approve, string? Comment)
    : IRequest<DecisionDto>;

/// <summary>FR-TRI-08 · Kiểm hình dạng đầu vào.</summary>
public sealed class SignDecisionCommandValidator : AbstractValidator<SignDecisionCommand>
{
    public SignDecisionCommandValidator()
    {
        RuleFor(x => x.DecisionId).GreaterThan(0);
        RuleFor(x => x.Comment).MaximumLength(2000);
    }
}

/// <summary>
/// FR-TRI-08 · Ghi chữ ký; chuyển sang <c>Approved</c> khi đủ mọi chữ ký, hoặc về <c>Draft</c>
/// kèm xoá sạch chữ ký khi từ chối.
/// </summary>
/// <remarks>
/// <para>Quy tắc: BR-09 · NFR-05 (lớp 2) · NFR-13.
/// Lỗi: DECISION_STATUS_INVALID · DECISION_ALREADY_SIGNED · REJECTION_COMMENT_REQUIRED ·
/// NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT.</para>
/// <para>
/// <c>CouncilRole</c> được CHÉP vào chữ ký tại lúc ký: thành viên hội đồng thay được (FR-SCH-13),
/// nên biên bản phải nói ai ký ở vai nào lúc đó, không phải ai đang ở vai đó hôm nay.
/// </para>
/// </remarks>
public sealed class SignDecisionCommandHandler(
    IApplicationDbContext db,
    TriangulationAccess access,
    DecisionWriteGuard guard,
    DecisionReader reader,
    IDateTimeProvider clock)
    : IRequestHandler<SignDecisionCommand, DecisionDto>
{
    public async Task<DecisionDto> Handle(
        SignDecisionCommand request,
        CancellationToken cancellationToken)
    {
        var decision = await access.RequireDecisionAsync(request.DecisionId, cancellationToken);

        var sessionId = await db.ReviewSessions
            .AsNoTracking()
            .Where(s => s.TeamId == decision.TeamId
                && s.RoundId == decision.RoundId
                && s.Status != Domain.Scheduling.ReviewSessionStatuses.Cancelled)
            .Select(s => s.Id)
            .FirstOrDefaultAsync(cancellationToken);

        var (userId, councilRole) = await access.EnsureCouncilMemberAsync(sessionId, cancellationToken);

        DecisionWriteGuard.EnsureStatus(decision, DecisionStatuses.PendingApproval);

        if (!request.Approve && string.IsNullOrWhiteSpace(request.Comment))
        {
            throw TriangulationErrors.RejectionCommentRequired();
        }

        if (!request.Approve)
        {
            // Từ chối: xoá mọi chữ ký DUYỆT rồi trả về nháp — xem ghi chú của guard. Dòng từ chối
            // (kèm nhận xét) được giữ lại và sống qua lần gửi duyệt sau, để hội đồng biết phải sửa gì.
            var mine = await db.DecisionApprovals
                .FirstOrDefaultAsync(
                    a => a.DecisionId == decision.Id && a.LecturerId == userId, cancellationToken);

            await guard.ClearSignaturesAsync(decision, cancellationToken, keepLecturerId: userId);

            if (mine is null)
            {
                db.DecisionApprovals.Add(new DecisionApproval
                {
                    DecisionId = decision.Id,
                    LecturerId = userId,
                    Decision = DecisionApprovalDecisions.Rejected,
                    Comment = request.Comment,
                    CouncilRole = councilRole,
                    SignedAt = clock.UtcNow,
                });
            }
            else
            {
                mine.Decision = DecisionApprovalDecisions.Rejected;
                mine.Comment = request.Comment;
                mine.CouncilRole = councilRole;
                mine.SignedAt = clock.UtcNow;
            }

            decision.Status = DecisionStatuses.Draft;
            decision.SubmittedForApprovalAt = null;
            decision.ApprovedAt = null;
            decision.RowVersion++;

            await db.SaveChangesAsync(cancellationToken);

            return await reader.ReadAsync(decision.Id, cancellationToken);
        }

        var existing = await db.DecisionApprovals
            .FirstOrDefaultAsync(
                a => a.DecisionId == decision.Id && a.LecturerId == userId, cancellationToken);

        if (existing is { Decision: DecisionApprovalDecisions.Approved })
        {
            throw TriangulationErrors.DecisionAlreadySigned(decision.Id, existing.SignedAt);
        }

        if (existing is null)
        {
            db.DecisionApprovals.Add(new DecisionApproval
            {
                DecisionId = decision.Id,
                LecturerId = userId,
                Decision = DecisionApprovalDecisions.Approved,
                CouncilRole = councilRole,
                SignedAt = clock.UtcNow,
            });
        }
        else
        {
            // Người từng từ chối nay duyệt: đổi dòng cũ tại chỗ (khoá duy nhất), bỏ nhận xét từ chối.
            existing.Decision = DecisionApprovalDecisions.Approved;
            existing.Comment = null;
            existing.CouncilRole = councilRole;
            existing.SignedAt = clock.UtcNow;
        }

        var councilMemberCount = await guard.CountCouncilMembersAsync(
            decision.TeamId, decision.RoundId, cancellationToken);

        var approvedCount = await db.DecisionApprovals
            .AsNoTracking()
            .CountAsync(
                a => a.DecisionId == decision.Id
                    && a.Decision == DecisionApprovalDecisions.Approved,
                cancellationToken);

        // +1 cho chữ ký vừa thêm: nó còn ở ChangeTracker nên truy vấn trên không đếm được nó.
        // BR-09 · Đủ MỌI thành viên mới chuyển trạng thái.
        if (approvedCount + 1 >= councilMemberCount && councilMemberCount > 0)
        {
            decision.Status = DecisionStatuses.Approved;
            decision.ApprovedAt = clock.UtcNow;
            decision.RowVersion++;
        }

        await db.SaveChangesAsync(cancellationToken);

        return await reader.ReadAsync(decision.Id, cancellationToken);
    }
}

/// <summary>
/// FR-TRI-09 · Công bố quyết định — <c>docs/api/tri.md</c>.
/// </summary>
/// <remarks>
/// <para>
/// <b>Công bố là thao tác không hoàn lại</b>, và nó làm năm việc: chuyển trạng thái, đặt kết luận
/// hiệu lực, (ở mốc ma trận điểm) chụp điểm tổng hợp và kết quả từng sinh viên, (ở Review 2) chốt
/// danh sách demo workflow, rồi thông báo cho nhóm.
/// </para>
/// <para>
/// <b>Kết luận HIỆU LỰC được đặt bằng kết luận hội đồng chọn tại lúc công bố.</b> Về sau chỉ job
/// FR-TRI-10 đổi nó (BR-30) — và nó đổi <c>EffectiveOutcome</c>, không đổi <c>FinalOutcome</c>.
/// </para>
/// <para>
/// <b>BR-29 cảnh báo, KHÔNG chặn.</b> Công bố muộn vẫn phải công bố được: chặn nó sẽ để nhóm vĩnh
/// viễn không biết kết luận của mình. <c>PublishedLate</c> được ghi lại và PM nhận thư.
/// </para>
/// </remarks>
/// <param name="DecisionId">Quyết định đang ở <c>Approved</c>.</param>
public sealed record PublishDecisionCommand(int DecisionId) : IRequest<DecisionDto>;

/// <summary>FR-TRI-09 · Chuyển quyết định sang <c>Published</c> và chạy mọi hệ quả của nó.</summary>
/// <remarks>
/// <para>Quy tắc: BR-23 · BR-29 · BR-35 · NFR-05 (lớp 2) · NFR-13.
/// Lỗi: DECISION_STATUS_INVALID · ROUND_CRITERIA_NOT_CONFIGURED · PASS_THRESHOLD_NOT_CONFIGURED ·
/// NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT.</para>
/// <para>
/// <b>Thư gửi SAU khi đã commit</b> (CLAUDE.md §2.5): một đợt SMTP chết không được làm việc công
/// bố mất, và <c>DecisionNotifier</c> không bao giờ ném.
/// </para>
/// </remarks>
public sealed class PublishDecisionCommandHandler(
    IApplicationDbContext db,
    TriangulationAccess access,
    DefenseScoreAggregator scoreAggregator,
    DecisionNotifier notifier,
    DecisionReader reader,
    IDateTimeProvider clock)
    : IRequestHandler<PublishDecisionCommand, DecisionDto>
{
    public async Task<DecisionDto> Handle(
        PublishDecisionCommand request,
        CancellationToken cancellationToken)
    {
        var decision = await access.RequireDecisionAsync(request.DecisionId, cancellationToken);

        var sessionId = await db.ReviewSessions
            .AsNoTracking()
            .Where(s => s.TeamId == decision.TeamId
                && s.RoundId == decision.RoundId
                && s.Status != Domain.Scheduling.ReviewSessionStatuses.Cancelled)
            .Select(s => s.Id)
            .FirstOrDefaultAsync(cancellationToken);

        await access.EnsureCouncilMemberAsync(sessionId, cancellationToken);

        DecisionWriteGuard.EnsureStatus(decision, DecisionStatuses.Approved);

        var round = await db.AssessmentRounds
            .AsNoTracking()
            .Where(r => r.Id == decision.RoundId)
            .Select(r => new { r.OutcomeMode, r.FrameworkId, r.MilestoneType, r.DecisionPublishHours })
            .FirstAsync(cancellationToken);

        // Kiểm lại ở đây vì công bố không hoàn lại, và quyết định có thể đã được duyệt từ trước.
        DecisionWriteGuard.EnsureRoundHasCriteria(
            decision.RoundId, round.OutcomeMode, round.FrameworkId);

        var now = clock.UtcNow;

        decision.Status = DecisionStatuses.Published;
        decision.PublishedAt = now;
        decision.PublishedByLecturerId = access.CurrentUserId;
        decision.EffectiveOutcome = decision.FinalOutcome;

        // BR-29 · Hạn tính từ lúc gửi duyệt (xem SubmitDecisionForApprovalCommand).
        if (decision.SubmittedForApprovalAt is { } submittedAt)
        {
            decision.PublishedLate =
                (now - submittedAt).TotalHours > round.DecisionPublishHours;
        }

        if (round.OutcomeMode == OutcomeModes.ScoreMatrix)
        {
            await ApplyScoreSheetAsync(decision, sessionId, cancellationToken);
        }
        else
        {
            await ApplyStudentEffectiveOutcomesAsync(decision, cancellationToken);
        }

        // FR-REG-09 · Công bố quyết định Review 2 CHỐT danh sách demo workflow.
        if (round.MilestoneType == MilestoneTypes.DesignReview)
        {
            await FreezeDemoWorkflowsAsync(decision.TeamId, now, cancellationToken);
        }

        await ResolveCarryOversAsync(decision, cancellationToken);

        decision.RowVersion++;

        await db.SaveChangesAsync(cancellationToken);

        await notifier.NotifyDecisionPublishedAsync(decision, cancellationToken);

        return await reader.ReadAsync(decision.Id, cancellationToken);
    }

    /// <summary>
    /// FR-TRI-13 · Chụp điểm tổng hợp và kết luận từng sinh viên vào quyết định.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Chụp tại lúc công bố là lý do <c>DefenseScoreAggregates</c> tồn tại: bảng điểm đã phát cho
    /// sinh viên không được đổi, kể cả khi một thành viên sửa điểm của mình về sau hay PM đổi trọng
    /// số của khung cho kỳ sau.
    /// </para>
    /// <para>
    /// <b>Kết luận của sinh viên ở mốc này đến từ ĐIỂM, không từ mức trần</b> (FR-TRI-06:
    /// <i>"at defense milestones the result comes from FR-TRI-13"</i>). BR-35 vẫn áp: kết quả
    /// không bao giờ tốt hơn kết luận của nhóm.
    /// </para>
    /// </remarks>
    private async Task ApplyScoreSheetAsync(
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

        var aggregates = DefenseScoreAggregator.Aggregate(facts);

        var existingAggregates = await db.DefenseScoreAggregates
            .Where(a => a.DecisionId == decision.Id)
            .ToListAsync(cancellationToken);

        // Công bố chỉ xảy ra một lần, nhưng xoá trước khi ghi giữ cho hàm idempotent nếu một lần
        // lưu trước đó đã hỏng giữa đường.
        db.DefenseScoreAggregates.RemoveRange(existingAggregates);

        var studentOutcomes = await db.DecisionStudentOutcomes
            .Where(o => o.DecisionId == decision.Id)
            .ToListAsync(cancellationToken);

        var byStudent = studentOutcomes.ToDictionary(o => o.StudentId);

        foreach (var student in aggregates)
        {
            foreach (var component in student.Components.Where(c => c.AverageScore is not null))
            {
                db.DefenseScoreAggregates.Add(new DefenseScoreAggregate
                {
                    DecisionId = decision.Id,

                    // Thành phần cấp nhóm chụp MỘT dòng với StudentId = null, không chụp một dòng
                    // cho mỗi sinh viên: nó là một điểm duy nhất của cả nhóm.
                    StudentId = facts.Components
                        .First(c => c.Id == component.ScoreComponentId)
                        .ScoreScope == Domain.Framework.ScoreComponentScopes.Individual
                            ? student.StudentId
                            : null,
                    ScoreComponentId = component.ScoreComponentId,
                    AverageScore = component.AverageScore!.Value,
                    MinScore = component.MinScore ?? component.AverageScore.Value,
                    MaxScore = component.MaxScore ?? component.AverageScore.Value,
                    ScorerCount = component.ScorerCount,
                });
            }

            if (!byStudent.TryGetValue(student.StudentId, out var outcome))
            {
                outcome = new DecisionStudentOutcome
                {
                    DecisionId = decision.Id,
                    StudentId = student.StudentId,
                };

                db.DecisionStudentOutcomes.Add(outcome);
            }

            outcome.TotalScore = student.TotalScore;
            outcome.ScoreFormulaVersion = DefenseScoreFormula.Version;
            outcome.FinalOutcome = student.FinalResult;

            // BR-35 · Kết quả của sinh viên không bao giờ tốt hơn kết luận của nhóm.
            outcome.EffectiveOutcome = MilestoneOutcomes.Worst(
                [decision.EffectiveOutcome, student.FinalResult]);
        }

        // Dòng trùng khoá nghiệp vụ của bảng chụp: thành phần cấp nhóm được vòng lặp trên thêm một
        // lần cho MỖI sinh viên. Lọc lại để chỉ còn một dòng — khoá nghiệp vụ của bảng đã chặn,
        // nhưng chặn ở database sẽ làm cả lần công bố thất bại.
        DeduplicateTeamScopedAggregates();
    }

    /// <summary>
    /// Bỏ các dòng chụp TRÙNG của thành phần cấp nhóm khỏi change tracker.
    /// </summary>
    /// <remarks>
    /// Vòng lặp chụp đi theo từng SINH VIÊN, nên một thành phần cấp nhóm được thêm n lần. Lọc ở
    /// đây thay vì rẽ nhánh trong vòng lặp để phép tính trung bình ở trên giữ nguyên hình dạng
    /// <i>"một dòng cho mỗi (sinh viên × thành phần)"</i> mà <see cref="DefenseScoreAggregator"/>
    /// trả về.
    /// </remarks>
    private void DeduplicateTeamScopedAggregates()
    {
        var added = db.ChangeTracker
            .Entries<DefenseScoreAggregate>()
            .Where(e => e.State == EntityState.Added)
            .ToList();

        var seen = new HashSet<(int DecisionId, int? StudentId, int ScoreComponentId)>();

        foreach (var entry in added)
        {
            var key = (
                entry.Entity.DecisionId,
                entry.Entity.StudentId,
                entry.Entity.ScoreComponentId);

            if (!seen.Add(key)) entry.State = EntityState.Detached;
        }
    }

    /// <summary>
    /// Đặt kết luận HIỆU LỰC của từng sinh viên ở mốc mức trần, đã áp BR-35.
    /// </summary>
    private async Task ApplyStudentEffectiveOutcomesAsync(
        MilestoneDecision decision,
        CancellationToken cancellationToken)
    {
        var outcomes = await db.DecisionStudentOutcomes
            .Where(o => o.DecisionId == decision.Id)
            .ToListAsync(cancellationToken);

        foreach (var outcome in outcomes)
        {
            outcome.EffectiveOutcome = MilestoneOutcomes.Worst(
                [decision.EffectiveOutcome, outcome.FinalOutcome]);
        }
    }

    /// <summary>
    /// FR-REG-09 · Chốt danh sách demo workflow khi quyết định Review 2 công bố.
    /// </summary>
    /// <remarks>
    /// KHÔNG kiểm điều kiện BR-26 ở đây, khác với <c>FreezeDemoWorkflowsCommand</c> của REG: đó là
    /// đường GVHD chốt bằng tay và nó phải từ chối một danh sách chưa đủ. Ở đây hội đồng đã công
    /// bố quyết định rồi, nên chặn vì danh sách chưa đủ sẽ để quyết định không công bố được — một
    /// hệ quả tệ hơn nhiều. Danh sách đã chốt từ trước thì không chốt lại.
    /// </remarks>
    private async Task FreezeDemoWorkflowsAsync(
        int teamId,
        DateTime now,
        CancellationToken cancellationToken)
    {
        var workflows = await db.DemoWorkflows
            .Where(w => w.TeamId == teamId && w.FrozenAt == null)
            .ToListAsync(cancellationToken);

        // Một giá trị FrozenAt duy nhất cho cả tập — cùng lý do với FreezeDemoWorkflowsCommand:
        // nó là dấu của MỘT lần chốt.
        foreach (var workflow in workflows) workflow.FrozenAt = now;
    }

    /// <summary>
    /// FR-TRI-14 · Khép các hạng mục mang sang mà quyết định này vừa xử lý.
    /// </summary>
    /// <remarks>
    /// Chỉ áp ở mốc Council 2: hạng mục được chuyển TỚI mốc đó, nên quyết định của chính mốc đó là
    /// thứ khép chúng. <c>Resolved</c> hay <c>Failed</c> theo kết luận hiệu lực của nhóm.
    /// </remarks>
    private async Task ResolveCarryOversAsync(
        MilestoneDecision decision,
        CancellationToken cancellationToken)
    {
        var carryOvers = await db.MilestoneCarryOvers
            .Where(c => c.TargetRoundId == decision.RoundId
                && c.TeamId == decision.TeamId
                && c.ResolvedByDecisionId == null)
            .ToListAsync(cancellationToken);

        if (carryOvers.Count == 0) return;

        var resolved = decision.EffectiveOutcome is MilestoneOutcomes.Pass
            or MilestoneOutcomes.PassWithRevisions;

        foreach (var carryOver in carryOvers)
        {
            carryOver.Status = resolved ? CarryOverStatuses.Resolved : CarryOverStatuses.Failed;
            carryOver.ResolvedByDecisionId = decision.Id;
        }
    }
}
