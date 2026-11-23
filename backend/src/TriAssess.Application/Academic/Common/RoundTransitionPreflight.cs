using Microsoft.EntityFrameworkCore;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Domain.Academic;
using TriAssess.Domain.Framework;

namespace TriAssess.Application.Academic.Common;

/// <summary>
/// FR-ACD-08 · Kiểm ĐIỀU KIỆN của một bước chuyển trạng thái, và liệt kê thứ còn thiếu.
/// </summary>
/// <remarks>
/// <para>
/// Dùng chung bởi <c>GET /rounds/{id}/transitions/preflight</c> (chỉ kiểm) và
/// <c>POST /rounds/{id}/transitions</c> (kiểm rồi chuyển). Một service duy nhất vì FR-ACD-08 yêu
/// cầu hai chỗ đó cho CÙNG một câu trả lời — nếu preflight nói "được" mà transition lại từ chối
/// thì PM không có cách nào tin được màn hình.
/// </para>
/// <para>
/// <b>Vì sao có trạng thái <see cref="TransitionCheckStatus.Deferred"/>.</b> Một phần điều kiện
/// của FR-ACD-08 đọc bảng của module CHƯA HIỆN THỰC: <c>TimeSlots</c>,
/// <c>TeamAvailabilities</c>, <c>LecturerAvailabilities</c>, <c>ReviewSessions</c> (SCH) và
/// <c>MilestoneDecisions</c> (TRI). Hai cách xử lý đều tệ theo một kiểu: coi chúng là ĐẠT thì
/// lặng lẽ nói dối, coi chúng là KHÔNG ĐẠT thì không mốc nào đi được bước nào và cả pilot bị
/// chặn. Nên chúng được trả về NGUYÊN HÌNH — một mục riêng, nêu rõ FR nào sẽ cấp dữ liệu — và
/// KHÔNG chặn bước chuyển. Lần chuyển ghi danh sách này vào lý do, nên <c>AuditLogs</c> giữ lại
/// đúng việc "bước này đã đi khi những điều kiện đó chưa kiểm được" (NFR-13).
/// </para>
/// <para>
/// Khi SCH và TRI lên, mỗi mục <c>Deferred</c> chỉ cần đổi phần ĐỌC DỮ LIỆU của nó thành
/// <c>Passed</c>/<c>Failed</c>; khoá <c>key</c> và hợp đồng API không đổi.
/// </para>
/// </remarks>
public sealed class RoundTransitionPreflight(IApplicationDbContext db)
{
    /// <summary>Mọi bước đi được từ trạng thái hiện tại, mỗi bước kèm bộ điều kiện của nó.</summary>
    public async Task<RoundTransitionPreflightDto> InspectAsync(
        AssessmentRound round,
        CancellationToken cancellationToken)
    {
        var targets = new List<TransitionTargetDto>();

        var next = MilestoneLifecycle.NextOf(round.Status);
        if (next is not null)
        {
            targets.Add(await InspectTargetAsync(round, next, isRollback: false, cancellationToken));
        }

        if (MilestoneLifecycle.IsAllowedRollback(round.Status, RoundStatuses.Draft))
        {
            targets.Add(await InspectTargetAsync(
                round, RoundStatuses.Draft, isRollback: true, cancellationToken));
        }

        return new RoundTransitionPreflightDto
        {
            RoundId = round.Id,
            CurrentStatus = round.Status,
            IsReadOnly = MilestoneLifecycle.IsTerminal(round.Status),
            Targets = targets,
        };
    }

    /// <summary>Bộ điều kiện của ĐÚNG MỘT bước chuyển.</summary>
    public async Task<TransitionTargetDto> InspectTargetAsync(
        AssessmentRound round,
        string target,
        bool isRollback,
        CancellationToken cancellationToken)
    {
        var checks = (round.Status, target) switch
        {
            (RoundStatuses.Draft, RoundStatuses.SlotRegistration) =>
                await CheckReadyForSlotRegistrationAsync(round, cancellationToken),

            (RoundStatuses.SlotRegistration, RoundStatuses.Scheduling) => CheckReadyForScheduling(),

            (RoundStatuses.SlotRegistration, RoundStatuses.Draft) => CheckReadyForRollbackToDraft(),

            (RoundStatuses.Scheduling, RoundStatuses.Submission) => CheckReadyForSubmission(),

            (RoundStatuses.Submission, RoundStatuses.Reviewing) => CheckReadyForReviewing(),

            (RoundStatuses.Reviewing, RoundStatuses.Closed) => CheckReadyForClosed(),

            _ => [],
        };

        return new TransitionTargetDto
        {
            To = target,
            IsRollback = isRollback,
            Checks = checks,

            // Chỉ `Failed` chặn. `Deferred` được báo cáo nhưng không chặn — xem ghi chú của lớp.
            CanTransition = checks.All(c => c.Status != TransitionCheckStatus.Failed),
        };
    }

    /// <summary>
    /// <c>Draft → SlotRegistration</c> (FR-ACD-08): có khung <c>Published</c> cùng loại mốc — hoặc,
    /// với mốc <c>SecondDefense</c>, có mốc nguồn binding cùng kỳ — đã cấu hình vai hội đồng, đã
    /// sinh <c>TimeSlots</c>, và đã đặt <c>SlotRegistrationDeadline</c>.
    /// </summary>
    private async Task<IReadOnlyList<TransitionCheckDto>> CheckReadyForSlotRegistrationAsync(
        AssessmentRound round,
        CancellationToken cancellationToken)
    {
        var checks = new List<TransitionCheckDto>
        {
            round.InheritsFrameworkFromSourceRound
                ? await CheckSourceRoundAsync(round, cancellationToken)
                : await CheckFrameworkAsync(round, cancellationToken),
        };

        var councilRoleCount = await db.RoundCouncilRoles
            .CountAsync(c => c.RoundId == round.Id, cancellationToken);

        checks.Add(councilRoleCount > 0
            ? TransitionCheckDto.Passed(
                "councilRoles.configured",
                "Đã cấu hình thành phần hội đồng",
                $"{councilRoleCount} vai hội đồng.")
            : TransitionCheckDto.Failed(
                "councilRoles.configured",
                "Đã cấu hình thành phần hội đồng",
                "Mốc chưa khai vai hội đồng nào nên không xếp được hội đồng (BR-09). "
                + "Dùng PUT /rounds/{id}/council-roles."));

        checks.Add(round.SlotRegistrationDeadline is not null
            ? TransitionCheckDto.Passed(
                "slotRegistrationDeadline.set",
                "Đã đặt hạn đăng ký slot",
                round.SlotRegistrationDeadline.Value.ToString("O"))
            : TransitionCheckDto.Failed(
                "slotRegistrationDeadline.set",
                "Đã đặt hạn đăng ký slot",
                "Chưa đặt `slotRegistrationDeadline`. Không có hạn chung thì BR-04 không có mốc để so."));

        checks.Add(TransitionCheckDto.Deferred(
            "timeSlots.generated",
            "Đã sinh slot thời gian cho mốc",
            "FR-SCH-02",
            "Bảng TimeSlots thuộc module SCH, chưa hiện thực."));

        return checks;
    }

    /// <summary>Khung của mốc phải tồn tại, đã <c>Published</c>, và cùng <c>MilestoneType</c>.</summary>
    private async Task<TransitionCheckDto> CheckFrameworkAsync(
        AssessmentRound round,
        CancellationToken cancellationToken)
    {
        const string key = "framework.publishedAndMatching";
        const string description = "Khung đánh giá đã Published và cùng loại mốc";

        if (round.FrameworkId is null)
        {
            return TransitionCheckDto.Failed(
                key, description, "Mốc chưa trỏ tới khung đánh giá nào.");
        }

        var framework = await db.AssessmentFrameworks
            .AsNoTracking()
            .Where(f => f.Id == round.FrameworkId)
            .Select(f => new { f.Code, f.Version, f.Status, f.MilestoneType })
            .FirstOrDefaultAsync(cancellationToken);

        if (framework is null)
        {
            return TransitionCheckDto.Failed(
                key, description, $"Không tìm thấy khung id {round.FrameworkId}.");
        }

        if (framework.MilestoneType != round.MilestoneType)
        {
            return TransitionCheckDto.Failed(
                key,
                description,
                $"Khung dành cho loại mốc {framework.MilestoneType}, còn mốc này là {round.MilestoneType}.");
        }

        if (framework.Status != FrameworkStatuses.Published)
        {
            return TransitionCheckDto.Failed(
                key, description, $"Khung đang ở trạng thái {framework.Status} (BR-21 đòi Published).");
        }

        return TransitionCheckDto.Passed(
            key, description, $"{framework.Code} v{framework.Version}.");
    }

    /// <summary>
    /// Mốc <c>SecondDefense</c> không có khung riêng; thay vào đó mốc nguồn phải là một mốc
    /// BINDING cùng kỳ (FR-ACD-08, SRS §5.5.1).
    /// </summary>
    private async Task<TransitionCheckDto> CheckSourceRoundAsync(
        AssessmentRound round,
        CancellationToken cancellationToken)
    {
        const string key = "sourceRound.bindingInSameTerm";
        const string description = "Mốc nguồn là mốc binding cùng kỳ";

        if (round.SourceRoundId is null)
        {
            return TransitionCheckDto.Failed(
                key, description, "Mốc SecondDefense chưa trỏ `sourceRoundId` tới mốc nào.");
        }

        var source = await db.AssessmentRounds
            .AsNoTracking()
            .Where(r => r.Id == round.SourceRoundId)
            .Select(r => new { r.Name, r.TermId, r.OutcomeMode })
            .FirstOrDefaultAsync(cancellationToken);

        if (source is null)
        {
            return TransitionCheckDto.Failed(
                key, description, $"Không tìm thấy mốc nguồn id {round.SourceRoundId}.");
        }

        if (source.TermId != round.TermId)
        {
            return TransitionCheckDto.Failed(key, description, "Mốc nguồn thuộc kỳ khác.");
        }

        if (source.OutcomeMode == OutcomeModes.None)
        {
            return TransitionCheckDto.Failed(
                key,
                description,
                $"Mốc nguồn \"{source.Name}\" có OutcomeMode = None nên không ra kết luận, "
                + "tức không có hạng mục nào để chuyển sang Council 2.");
        }

        return TransitionCheckDto.Passed(
            key, description, $"{source.Name} (OutcomeMode = {source.OutcomeMode}).");
    }

    /// <summary>
    /// <c>SlotRegistration → Scheduling</c> (FR-ACD-08): liệt kê nhóm chưa đủ
    /// <c>RequiredTeamSlots</c> và giảng viên chưa đăng ký slot nào.
    /// </summary>
    private static IReadOnlyList<TransitionCheckDto> CheckReadyForScheduling() =>
    [
        TransitionCheckDto.Deferred(
            "teams.slotQuotaMet",
            "Mọi nhóm đã đăng ký đủ số slot yêu cầu",
            "FR-SCH-04",
            "Bảng TeamAvailabilities thuộc module SCH, chưa hiện thực."),

        TransitionCheckDto.Deferred(
            "lecturers.availabilityDeclared",
            "Mọi giảng viên đã đăng ký ít nhất một slot",
            "FR-SCH-03",
            "Bảng LecturerAvailabilities thuộc module SCH, chưa hiện thực."),
    ];

    /// <summary>
    /// <c>SlotRegistration → Draft</c> (FR-ACD-08): bước quay lui DUY NHẤT của cả vòng đời, và chỉ
    /// khi chưa có availability nào — nếu đã có thì quay lui là xoá công của người khác.
    /// </summary>
    private static IReadOnlyList<TransitionCheckDto> CheckReadyForRollbackToDraft() =>
    [
        TransitionCheckDto.Deferred(
            "availabilities.none",
            "Chưa có đăng ký lịch rảnh nào của nhóm hay giảng viên",
            "FR-SCH-03, FR-SCH-04",
            "Bảng TeamAvailabilities và LecturerAvailabilities thuộc module SCH, chưa hiện thực."),
    ];

    /// <summary>
    /// <c>Scheduling → Submission</c>: theo FR-ACD-08 [v1.1] bước này đi TỰ ĐỘNG khi lịch được
    /// công bố (FR-SCH-10) — <i>"Schedules are published before the submission window"</i>.
    /// </summary>
    private static IReadOnlyList<TransitionCheckDto> CheckReadyForSubmission() =>
    [
        TransitionCheckDto.Deferred(
            "schedule.published",
            "Lịch của mốc đã được công bố",
            "FR-SCH-10",
            "Công bố lịch thuộc module SCH, chưa hiện thực. Khi SCH lên, chính FR-SCH-10 gọi bước "
            + "chuyển này; PM chuyển tay là đường dự phòng."),
    ];

    /// <summary>
    /// <c>Submission → Reviewing</c> (FR-ACD-08): khi <c>TimeSlot</c> sớm nhất bắt đầu, HOẶC PM
    /// chuyển sớm. Vì nhánh "PM chuyển sớm" là vô điều kiện, bước này không có mục nào chặn.
    /// </summary>
    private static IReadOnlyList<TransitionCheckDto> CheckReadyForReviewing() =>
    [
        TransitionCheckDto.Passed(
            "submissionWindow.closable",
            "PM đóng cửa sổ nộp được bất cứ lúc nào",
            "FR-ACD-08 cho phép PM chuyển sớm, nên bước này không có điều kiện chặn."),
    ];

    /// <summary>
    /// <c>Reviewing → Closed</c> (FR-ACD-08): CHỈ KHI mọi <c>ReviewSessions</c> ở
    /// <c>Completed</c>/<c>Cancelled</c> và mọi <c>MilestoneDecisions</c> ở <c>Published</c>.
    /// </summary>
    private static IReadOnlyList<TransitionCheckDto> CheckReadyForClosed() =>
    [
        TransitionCheckDto.Deferred(
            "reviewSessions.allCompletedOrCancelled",
            "Mọi lượt review đã Completed hoặc Cancelled",
            "FR-SCH-11",
            "Bảng ReviewSessions thuộc module SCH, chưa hiện thực."),

        TransitionCheckDto.Deferred(
            "milestoneDecisions.allPublished",
            "Mọi quyết định của mốc đã được công bố",
            "FR-TRI-07",
            "Bảng MilestoneDecisions thuộc module TRI, chưa hiện thực."),
    ];
}

/// <summary>Kết quả kiểm trước của một mốc — api doc §4.2.</summary>
public sealed record RoundTransitionPreflightDto
{
    public required int RoundId { get; init; }

    /// <summary>Trạng thái hiện tại của mốc.</summary>
    public required string CurrentStatus { get; init; }

    /// <summary><c>true</c> = mốc <c>Closed</c>, chỉ đọc, không đi đâu được nữa (FR-ACD-08).</summary>
    public required bool IsReadOnly { get; init; }

    /// <summary>
    /// Các bước đi được từ trạng thái hiện tại: bước tiến (tối đa một), và bước quay lui nếu có.
    /// Rỗng khi mốc đã <c>Closed</c>.
    /// </summary>
    public required IReadOnlyList<TransitionTargetDto> Targets { get; init; }
}

/// <summary>Một bước chuyển và bộ điều kiện của nó.</summary>
public sealed record TransitionTargetDto
{
    public required string To { get; init; }

    /// <summary><c>true</c> = bước quay lui (chỉ <c>SlotRegistration → Draft</c>).</summary>
    public required bool IsRollback { get; init; }

    /// <summary>
    /// <c>true</c> = không còn mục nào <c>Failed</c>. Mục <c>Deferred</c> KHÔNG chặn — xem ghi chú
    /// của <see cref="RoundTransitionPreflight"/>.
    /// </summary>
    public required bool CanTransition { get; init; }

    public required IReadOnlyList<TransitionCheckDto> Checks { get; init; }
}

/// <summary>Một điều kiện của bước chuyển.</summary>
public sealed record TransitionCheckDto
{
    /// <summary>Khoá ổn định, để frontend neo thông điệp và test neo assertion.</summary>
    public required string Key { get; init; }

    /// <summary>Điều kiện này là gì, viết theo nghiệp vụ.</summary>
    public required string Description { get; init; }

    public required TransitionCheckStatus Status { get; init; }

    /// <summary>Chi tiết: giá trị đã có, hoặc thiếu đúng cái gì.</summary>
    public required string? Detail { get; init; }

    /// <summary>
    /// Chỉ ở mục <see cref="TransitionCheckStatus.Deferred"/>: FR nào sẽ cấp dữ liệu để kiểm
    /// được mục này.
    /// </summary>
    public required string? PendingFunction { get; init; }

    public static TransitionCheckDto Passed(string key, string description, string? detail = null) => new()
    {
        Key = key,
        Description = description,
        Status = TransitionCheckStatus.Passed,
        Detail = detail,
        PendingFunction = null,
    };

    public static TransitionCheckDto Failed(string key, string description, string detail) => new()
    {
        Key = key,
        Description = description,
        Status = TransitionCheckStatus.Failed,
        Detail = detail,
        PendingFunction = null,
    };

    public static TransitionCheckDto Deferred(
        string key,
        string description,
        string pendingFunction,
        string detail) => new()
    {
        Key = key,
        Description = description,
        Status = TransitionCheckStatus.Deferred,
        Detail = detail,
        PendingFunction = pendingFunction,
    };
}

/// <summary>Ba kết quả của một điều kiện chuyển trạng thái.</summary>
public enum TransitionCheckStatus
{
    /// <summary>Đã thoả.</summary>
    Passed,

    /// <summary>Chưa thoả. CHẶN bước chuyển.</summary>
    Failed,

    /// <summary>
    /// CHƯA KIỂM ĐƯỢC vì dữ liệu thuộc module chưa hiện thực. Không chặn, nhưng được báo cáo và
    /// ghi vào lý do của lần chuyển — xem ghi chú của <see cref="RoundTransitionPreflight"/>.
    /// </summary>
    Deferred,
}
