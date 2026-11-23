using System.Data;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using TriAssess.Application.Academic.Common;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Common.Errors;
using TriAssess.Domain.Academic;

namespace TriAssess.Application.Academic.Commands;

/// <summary>
/// FR-ACD-08 · Chuyển trạng thái một mốc theo vòng đời đã định — api doc §4.2.
/// </summary>
/// <param name="RoundId">Mốc cần chuyển.</param>
/// <param name="To">Trạng thái đích. Chỉ nhận đúng một bước tiến, hoặc bước quay lui được phép.</param>
/// <param name="Reason">
/// Lý do. Bắt buộc với bước QUAY LUI: quay lui xoá quyền đăng ký slot của cả kỳ nên phải có người
/// chịu trách nhiệm được ghi lại.
/// </param>
public sealed record TransitionRoundCommand(int RoundId, string To, string? Reason)
    : IRequest<RoundTransitionResultDto>;

/// <summary>Kết quả một lần chuyển trạng thái — api doc §4.2.</summary>
public sealed record RoundTransitionResultDto
{
    public required int RoundId { get; init; }
    public required string From { get; init; }
    public required string To { get; init; }

    /// <summary>Thời điểm chuyển, UTC.</summary>
    public required DateTime TransitionedAt { get; init; }

    /// <summary>
    /// Các điều kiện CHƯA KIỂM ĐƯỢC vì thuộc module chưa hiện thực. <b>Nay LUÔN rỗng</b>: SCH và
    /// TRI đã lên nên mọi điều kiện của FR-ACD-08 đều đọc được dữ liệu thật — xem ghi chú của
    /// <see cref="RoundTransitionPreflight"/>. Field được GIỮ để màn hình không phải sửa cùng lúc
    /// với backend; điều kiện chưa đạt mà không chặn nay nằm ở <see cref="WarningChecks"/>.
    /// </summary>
    public required IReadOnlyList<TransitionCheckDto> DeferredChecks { get; init; }

    /// <summary>
    /// Các điều kiện CHƯA ĐẠT nhưng không chặn bước chuyển — nhóm chưa khai đủ slot, giảng viên
    /// chưa khai slot nào. Khác rỗng không có nghĩa là lỗi: FR-ACD-08 chỉ yêu cầu liệt kê chúng.
    /// Chúng cũng được ghi vào lý do lưu ở <c>AuditLogs</c> (NFR-13).
    /// </summary>
    public required IReadOnlyList<TransitionCheckDto> WarningChecks { get; init; }

    /// <summary>Mốc sau khi chuyển.</summary>
    public required RoundDto Round { get; init; }
}

internal sealed class TransitionRoundCommandValidator : AbstractValidator<TransitionRoundCommand>
{
    public TransitionRoundCommandValidator()
    {
        RuleFor(x => x.To)
            .Must(RoundStatuses.IsValid)
            .WithMessage($"`to` phải là một trong: {string.Join(", ", RoundStatuses.All)}.");

        RuleFor(x => x.Reason)
            .MaximumLength(500).WithMessage("Lý do tối đa 500 ký tự.");
    }
}

/// <summary>
/// FR-ACD-08 · Kiểm bước chuyển có hợp lệ về hình dạng (không nhảy cóc, không quay lui ngoài chỗ
/// cho phép), kiểm đủ điều kiện, rồi đổi trạng thái.
/// </summary>
/// <remarks>
/// <para>
/// Quy tắc: BR-21 (mốc giữ nguyên phiên bản khung đã cấu hình) · NFR-13 (mọi lần chuyển ghi
/// <c>AuditLogs</c>) · NFR-21 (vòng đời áp dụng nguyên vẹn cho cả 5 loại mốc — handler không rẽ
/// nhánh theo <c>MilestoneType</c>).
/// </para>
/// <para>
/// Ba lớp từ chối, ba mã lỗi RIÊNG (CLAUDE.md §3.2): mốc đã <c>Closed</c> là
/// <c>423 ROUND_CLOSED</c> vì đó là trạng thái cuối chứ không phải "chưa đủ điều kiện"; nhảy cóc
/// là <c>409 TRANSITION_NOT_ALLOWED</c>; đúng thứ tự nhưng thiếu điều kiện là
/// <c>409 TRANSITION_PRECONDITIONS_NOT_MET</c> kèm <c>blockers</c> — FR-ACD-08 yêu cầu LIỆT KÊ
/// mục còn thiếu, và từ chối mà không nói thiếu gì thì PM không biết làm gì tiếp.
/// </para>
/// <para>
/// Kiểm điều kiện rồi mới ghi là thao tác <i>kiểm rồi ghi</i> trên dữ liệu mà request khác đổi
/// được (PM khác gỡ hạn đăng ký đúng lúc này), nên nó chạy trong MỘT transaction
/// <c>Serializable</c>. Trạng thái cũ được đọc LẠI trong transaction để hai request cùng bấm
/// không cùng chuyển hai bước (CLAUDE.md §2.5, bẫy #9).
/// </para>
/// <para>
/// Lỗi: VALIDATION_FAILED · ROUND_CLOSED · TRANSITION_NOT_ALLOWED ·
/// TRANSITION_PRECONDITIONS_NOT_MET · NOT_FOUND · FORBIDDEN_ROLE.
/// </para>
/// </remarks>
public sealed class TransitionRoundCommandHandler(
    IApplicationDbContext db,
    RoundTransitionPreflight preflight,
    ICurrentUser currentUser,
    IDateTimeProvider clock)
    : IRequestHandler<TransitionRoundCommand, RoundTransitionResultDto>
{
    public async Task<RoundTransitionResultDto> Handle(
        TransitionRoundCommand request,
        CancellationToken cancellationToken)
    {
        if (!await db.AssessmentRounds.AnyAsync(r => r.Id == request.RoundId, cancellationToken))
        {
            throw new NotFoundException("mốc đánh giá", request.RoundId);
        }

        var result = await db.ExecuteInTransactionAsync(
            ct => ApplyAsync(request, ct),
            IsolationLevel.Serializable,
            cancellationToken);

        var round = await db.AssessmentRounds
            .AsNoTracking()
            .Where(r => r.Id == request.RoundId)
            .ProjectToDto()
            .FirstAsync(cancellationToken);

        return result with { Round = round };
    }

    /// <remarks>
    /// Tự đọc mốc TRONG thân hàm: operation có thể được chạy lại sau deadlock với change tracker
    /// đã xoá sạch, nên entity đọc trước khi gọi sẽ bị tách khỏi context (CLAUDE.md bẫy #9).
    /// </remarks>
    private async Task<RoundTransitionResultDto> ApplyAsync(
        TransitionRoundCommand request,
        CancellationToken cancellationToken)
    {
        var round = await db.AssessmentRounds.FirstAsync(r => r.Id == request.RoundId, cancellationToken);
        var from = round.Status;

        if (MilestoneLifecycle.IsTerminal(from)) throw AcademicErrors.RoundClosed();

        if (!MilestoneLifecycle.IsAllowed(from, request.To))
        {
            throw AcademicErrors.TransitionNotAllowed(from, request.To, MilestoneLifecycle.NextOf(from));
        }

        var isRollback = MilestoneLifecycle.IsAllowedRollback(from, request.To);

        if (isRollback && string.IsNullOrWhiteSpace(request.Reason))
        {
            throw new AppValidationException(
                "reason",
                "Quay lui về Draft phải có lý do: nó đóng đợt đăng ký slot mà nhóm và giảng viên đang dùng.");
        }

        var target = await preflight.InspectTargetAsync(round, request.To, isRollback, cancellationToken);

        var blockers = target.Checks
            .Where(c => c.Status == TransitionCheckStatus.Failed)
            .ToList();

        if (blockers.Count > 0)
        {
            throw AcademicErrors.TransitionPreconditionsNotMet(
                from, request.To, blockers.Cast<object>().ToList());
        }

        var deferred = target.Checks
            .Where(c => c.Status == TransitionCheckStatus.Deferred)
            .ToList();

        // `Warning` cũng phải vào audit, vì nó là đúng cái tình huống mà dòng audit tồn tại để ghi
        // lại: PM đóng đợt đăng ký khi vài nhóm chưa khai đủ slot. Ba tháng sau, câu hỏi "vì sao
        // nhóm này không có lịch" chỉ trả lời được nếu danh sách đó còn.
        var warnings = target.Checks
            .Where(c => c.Status == TransitionCheckStatus.Warning)
            .ToList();

        round.Status = request.To;

        // NFR-13: lần chuyển đi vào AuditLogs qua interceptor, nhưng interceptor chỉ thấy CỘT đổi.
        // Lý do của người thực hiện và danh sách điều kiện chưa kiểm được không phải là cột nào,
        // nên chúng được ghi thành một dòng audit riêng — nếu không thì ba tháng sau không ai biết
        // vì sao một mốc được chuyển khi điều kiện chưa đủ.
        db.AuditLogs.Add(RoundTransitionAudit.Describe(
            round, from, request.To, request.Reason, deferred, warnings, clock.UtcNow,
            currentUser.UserId, currentUser.IpAddress));

        await db.SaveChangesAsync(cancellationToken);

        return new RoundTransitionResultDto
        {
            RoundId = round.Id,
            From = from,
            To = request.To,
            TransitionedAt = clock.UtcNow,
            DeferredChecks = deferred,
            WarningChecks = warnings,

            // Người gọi thay bằng bản đọc lại sau transaction.
            Round = null!,
        };
    }
}
