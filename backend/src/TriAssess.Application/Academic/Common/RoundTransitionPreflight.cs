using Microsoft.EntityFrameworkCore;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Scheduling.Common;
using TriAssess.Domain.Academic;
using TriAssess.Domain.Framework;
using TriAssess.Domain.Scheduling;
using TriAssess.Domain.Triangulation;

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
/// <b>Mọi điều kiện của FR-ACD-08 nay đọc dữ liệu thật.</b> Trước đợt SCH và TRI, sáu mục đọc bảng
/// của module chưa hiện thực (<c>TimeSlots</c>, <c>TeamAvailabilities</c>,
/// <c>LecturerAvailabilities</c>, <c>ReviewSessions</c> của SCH và <c>MilestoneDecisions</c> của
/// TRI) nên chúng trả về <see cref="TransitionCheckStatus.Deferred"/> — không chặn, nhưng cũng
/// không nói dối. Hai module đó đã lên, nên <b>không mục nào còn <c>Deferred</c></b>; khoá
/// <c>key</c> giữ nguyên đúng như <c>docs/api/acd.md</c> đã hứa. Giá trị <c>Deferred</c> được GIỮ
/// trong enum vì nó vẫn là hình dạng hợp lệ của hợp đồng API và là chỗ đứng cho điều kiện tương
/// lai nào lại phụ thuộc một phần chưa có.
/// </para>
/// <para>
/// <b>Vì sao cần <see cref="TransitionCheckStatus.Warning"/>.</b> Hai mục của bước
/// <c>SlotRegistration → Scheduling</c> — nhóm chưa khai đủ slot, giảng viên chưa khai slot nào —
/// theo FR-ACD-08 chỉ được <i>LIỆT KÊ</i>, không được chặn: bước này đi khi <b>PM đóng đợt đăng
/// ký</b>, và nếu một nhóm không khai mà cả mốc bị chặn thì PM không còn đường nào đi tiếp. Nhưng
/// trả <c>Passed</c> cho chúng là lặng lẽ nói dối (màn hình vẽ dấu ✔ lên một việc còn thiếu), còn
/// <c>Deferred</c> nay cũng sai vì dữ liệu đã kiểm được. Nên có một trạng thái thứ tư: <b>chưa đạt
/// nhưng KHÔNG chặn</b>, và danh sách thiếu nằm trong <c>detail</c>.
/// </para>
/// <para>
/// Lần chuyển ghi mọi mục <c>Warning</c> và <c>Deferred</c> vào lý do, nên <c>AuditLogs</c> giữ
/// lại đúng việc "bước này đã đi khi những điều kiện đó chưa đạt" (NFR-13).
/// </para>
/// </remarks>
public sealed class RoundTransitionPreflight(
    IApplicationDbContext db,
    SchedulePublishReadiness scheduleReadiness)
{
    /// <summary>Số mã nhóm / mã giảng viên liệt kê trong <c>detail</c> trước khi cắt bằng "…".</summary>
    private const int ListCap = 10;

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

            (RoundStatuses.SlotRegistration, RoundStatuses.Scheduling) =>
                await CheckReadyForSchedulingAsync(round, cancellationToken),

            (RoundStatuses.SlotRegistration, RoundStatuses.Draft) =>
                await CheckReadyForRollbackToDraftAsync(round, cancellationToken),

            (RoundStatuses.Scheduling, RoundStatuses.Submission) =>
                await CheckReadyForSubmissionAsync(round, cancellationToken),

            (RoundStatuses.Submission, RoundStatuses.Reviewing) => CheckReadyForReviewing(),

            (RoundStatuses.Reviewing, RoundStatuses.Closed) =>
                await CheckReadyForClosedAsync(round, cancellationToken),

            _ => [],
        };

        if (!isRollback)
        {
            var chainCheck = await CheckEarlierRoundsClosedAsync(round, cancellationToken);
            if (chainCheck is not null) checks = [chainCheck, .. checks];
        }

        return new TransitionTargetDto
        {
            To = target,
            IsRollback = isRollback,
            Checks = checks,

            // Chỉ `Failed` chặn. `Warning` và `Deferred` được báo cáo nhưng không chặn — xem ghi
            // chú của lớp.
            CanTransition = checks.All(c => c.Status != TransitionCheckStatus.Failed),
        };
    }

    /// <summary>Mốc chỉ được đi tiếp khi mọi mốc đứng trước trong cùng kỳ đã Closed.</summary>
    public async Task<TransitionCheckDto?> CheckEarlierRoundsClosedAsync(
        AssessmentRound round,
        CancellationToken cancellationToken)
    {
        var openEarlierRounds = await db.AssessmentRounds
            .AsNoTracking()
            .Where(r => r.TermId == round.TermId
                        && r.Sequence < round.Sequence
                        && r.Status != RoundStatuses.Closed)
            .OrderBy(r => r.Sequence)
            .Select(r => new { r.Sequence, r.Name })
            .ToListAsync(cancellationToken);

        if (openEarlierRounds.Count == 0) return null;

        var names = string.Join(", ", openEarlierRounds.Take(ListCap)
            .Select(r => $"{r.Sequence} · {r.Name}"));
        if (openEarlierRounds.Count > ListCap) names += ", …";

        return TransitionCheckDto.Failed(
            "roundChain.previousClosed",
            "Các mốc trước đã đóng",
            $"Chưa thể chuyển mốc này khi mốc trước còn mở: {names}. Đóng các mốc đó theo thứ tự trước.");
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

        // FR-SCH-02 · không có slot thì nhóm và giảng viên không có gì để chọn, nên mục này CHẶN —
        // đúng chữ "generated time slots" trong tiêu chí chấp nhận của FR-ACD-08.
        var slotCount = await db.TimeSlots
            .CountAsync(s => s.RoundId == round.Id, cancellationToken);

        checks.Add(slotCount > 0
            ? TransitionCheckDto.Passed(
                "timeSlots.generated",
                "Đã sinh slot thời gian cho mốc",
                $"{slotCount} slot.")
            : TransitionCheckDto.Failed(
                "timeSlots.generated",
                "Đã sinh slot thời gian cho mốc",
                "Mốc chưa có slot thời gian nào nên không ai đăng ký được. "
                + "Sinh bằng POST /rounds/{id}/time-slots (FR-SCH-02)."));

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
    /// <remarks>
    /// Cả hai mục là <see cref="TransitionCheckStatus.Warning"/> chứ không <c>Failed</c>: FR-ACD-08
    /// nói bước này đi khi <b>PM đóng đợt đăng ký</b> và hai danh sách này chỉ được <i>liệt kê</i>.
    /// Nhóm thiếu slot vẫn xếp được bằng tay (FR-SCH-07), nên chặn cả mốc vì một nhóm là sai.
    /// </remarks>
    private async Task<IReadOnlyList<TransitionCheckDto>> CheckReadyForSchedulingAsync(
        AssessmentRound round,
        CancellationToken cancellationToken) =>
    [
        await CheckTeamSlotQuotaAsync(round, cancellationToken),
        await CheckLecturerAvailabilityAsync(round, cancellationToken),
    ];

    /// <summary>Nhóm nào chưa khai đủ <c>RequiredTeamSlots</c> slot của mốc (BR-04).</summary>
    private async Task<TransitionCheckDto> CheckTeamSlotQuotaAsync(
        AssessmentRound round,
        CancellationToken cancellationToken)
    {
        const string key = "teams.slotQuotaMet";
        const string description = "Mọi nhóm đã đăng ký đủ số slot yêu cầu";

        // Nhóm Suspended không tham gia mốc nào nên không bị tính thiếu — cùng tập nhóm mà
        // FR-SCH-05 và FR-SCH-10 dùng.
        var expectedTeams = await db.Teams
            .AsNoTracking()
            .Where(t => t.TermId == round.TermId && t.Status != TeamStatuses.Suspended)
            .OrderBy(t => t.ProjectCode)
            .Select(t => new { t.Id, t.ProjectCode })
            .ToListAsync(cancellationToken);

        if (expectedTeams.Count == 0)
        {
            return TransitionCheckDto.Passed(
                key, description, "Kỳ chưa có nhóm nào đang hoạt động.");
        }

        var declaredByTeam = await db.TeamAvailabilities
            .AsNoTracking()
            .Where(a => a.TimeSlot.RoundId == round.Id)
            .GroupBy(a => a.TeamId)
            .Select(g => new { TeamId = g.Key, SlotCount = g.Count() })
            .ToListAsync(cancellationToken);

        var declared = declaredByTeam.ToDictionary(x => x.TeamId, x => x.SlotCount);

        var shortOfQuota = expectedTeams
            .Where(t => declared.GetValueOrDefault(t.Id) < round.RequiredTeamSlots)
            .Select(t => t.ProjectCode)
            .ToList();

        return shortOfQuota.Count == 0
            ? TransitionCheckDto.Passed(
                key,
                description,
                $"{expectedTeams.Count} nhóm đã khai đủ {round.RequiredTeamSlots} slot.")
            : TransitionCheckDto.Warning(
                key,
                description,
                $"{shortOfQuota.Count}/{expectedTeams.Count} nhóm chưa khai đủ "
                + $"{round.RequiredTeamSlots} slot: {Enumerate(shortOfQuota)}. "
                + "FR-ACD-08 vẫn cho PM đóng đợt đăng ký; nhóm thiếu slot sẽ phải xếp bằng tay "
                + "(FR-SCH-07).");
    }

    /// <summary>
    /// Giảng viên nào chưa khai một slot nào của mốc. Tập giảng viên là <b>GVHD của các nhóm đang
    /// hoạt động trong kỳ</b> (ràng buộc cứng H6, BR-02) — không phải mọi giảng viên trong hệ
    /// thống: giảng viên không dính tới kỳ này thì không có việc gì phải khai lịch cho mốc này.
    /// </summary>
    private async Task<TransitionCheckDto> CheckLecturerAvailabilityAsync(
        AssessmentRound round,
        CancellationToken cancellationToken)
    {
        const string key = "lecturers.availabilityDeclared";
        const string description = "Mọi giảng viên đã đăng ký ít nhất một slot";

        var expectedLecturers = await db.TeamSupervisors
            .AsNoTracking()
            .Where(s => s.Team.TermId == round.TermId && s.Team.Status != TeamStatuses.Suspended)
            .Select(s => new { s.LecturerId, s.Lecturer.LecturerCode })
            .Distinct()
            .OrderBy(s => s.LecturerCode)
            .ToListAsync(cancellationToken);

        if (expectedLecturers.Count == 0)
        {
            return TransitionCheckDto.Passed(
                key, description, "Kỳ chưa phân công GVHD cho nhóm nào.");
        }

        var declaredLecturerIds = await db.LecturerAvailabilities
            .AsNoTracking()
            .Where(a => a.TimeSlot.RoundId == round.Id)
            .Select(a => a.LecturerId)
            .Distinct()
            .ToListAsync(cancellationToken);

        var declared = declaredLecturerIds.ToHashSet();

        var silent = expectedLecturers
            .Where(l => !declared.Contains(l.LecturerId))
            .Select(l => l.LecturerCode)
            .ToList();

        return silent.Count == 0
            ? TransitionCheckDto.Passed(
                key,
                description,
                $"{expectedLecturers.Count} giảng viên đã khai lịch rảnh.")
            : TransitionCheckDto.Warning(
                key,
                description,
                $"{silent.Count}/{expectedLecturers.Count} giảng viên chưa khai slot nào: "
                + $"{Enumerate(silent)}. Thuật toán xếp lịch coi họ là không rảnh giờ nào "
                + "(FR-SCH-06), nên hội đồng của họ sẽ phải lập bằng tay.");
    }

    /// <summary>
    /// <c>SlotRegistration → Draft</c> (FR-ACD-08): bước quay lui DUY NHẤT của cả vòng đời, và chỉ
    /// khi chưa có availability nào — nếu đã có thì quay lui là xoá công của người khác.
    /// </summary>
    private async Task<IReadOnlyList<TransitionCheckDto>> CheckReadyForRollbackToDraftAsync(
        AssessmentRound round,
        CancellationToken cancellationToken)
    {
        const string key = "availabilities.none";
        const string description = "Chưa có đăng ký lịch rảnh nào của nhóm hay giảng viên";

        var teamRows = await db.TeamAvailabilities
            .CountAsync(a => a.TimeSlot.RoundId == round.Id, cancellationToken);

        var lecturerRows = await db.LecturerAvailabilities
            .CountAsync(a => a.TimeSlot.RoundId == round.Id, cancellationToken);

        return
        [
            teamRows + lecturerRows == 0
                ? TransitionCheckDto.Passed(
                    key, description, "Chưa có dòng lịch rảnh nào.")

                // CHẶN: tiêu chí chấp nhận của FR-ACD-08 là "only without availability".
                : TransitionCheckDto.Failed(
                    key,
                    description,
                    $"Đã có {teamRows} dòng lịch rảnh của nhóm và {lecturerRows} của giảng viên. "
                    + "Quay lui sẽ xoá công của họ, nên FR-ACD-08 chỉ cho quay lui khi chưa ai "
                    + "đăng ký."),
        ];
    }

    /// <summary>
    /// <c>Scheduling → Submission</c>: theo FR-ACD-08 [v1.1] bước này đi TỰ ĐỘNG khi lịch được
    /// công bố (FR-SCH-10) — <i>"Schedules are published before the submission window"</i>.
    /// </summary>
    /// <remarks>
    /// Đọc CHÍNH bộ điều kiện của FR-SCH-10 qua <see cref="SchedulePublishReadiness"/>, nên PM
    /// chuyển tay cũng không mở được cửa sổ nộp trước khi lịch sẵn sàng — đúng lý do tồn tại của
    /// bước này. Hai chỗ dùng một bộ luật nên không bao giờ lệch.
    /// </remarks>
    private async Task<IReadOnlyList<TransitionCheckDto>> CheckReadyForSubmissionAsync(
        AssessmentRound round,
        CancellationToken cancellationToken)
    {
        const string key = "schedule.published";
        const string description = "Lịch của mốc đã sẵn sàng công bố";

        var blockers = await scheduleReadiness.CollectBlockersAsync(round, cancellationToken);

        return
        [
            blockers.Count == 0
                ? TransitionCheckDto.Passed(
                    key,
                    description,
                    "Lịch đủ điều kiện công bố. Bình thường chính FR-SCH-10 chuyển bước này; PM "
                    + "chuyển tay là đường dự phòng.")
                : TransitionCheckDto.Failed(
                    key,
                    description,
                    string.Join(" ", blockers.Select(b => b.Message))),
        ];
    }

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
    private async Task<IReadOnlyList<TransitionCheckDto>> CheckReadyForClosedAsync(
        AssessmentRound round,
        CancellationToken cancellationToken) =>
    [
        await CheckReviewSessionsSettledAsync(round, cancellationToken),
        await CheckDecisionsPublishedAsync(round, cancellationToken),
    ];

    /// <summary>Lượt review nào còn <c>Scheduled</c> hay <c>InProgress</c> (FR-SCH-11).</summary>
    private async Task<TransitionCheckDto> CheckReviewSessionsSettledAsync(
        AssessmentRound round,
        CancellationToken cancellationToken)
    {
        const string key = "reviewSessions.allCompletedOrCancelled";
        const string description = "Mọi lượt review đã Completed hoặc Cancelled";

        var pending = await db.ReviewSessions
            .AsNoTracking()
            .Where(s => s.RoundId == round.Id
                && (s.Status == ReviewSessionStatuses.Scheduled
                    || s.Status == ReviewSessionStatuses.InProgress))
            .OrderBy(s => s.Team.ProjectCode)
            .Select(s => new { s.Team.ProjectCode, s.Status })
            .ToListAsync(cancellationToken);

        if (pending.Count > 0)
        {
            return TransitionCheckDto.Failed(
                key,
                description,
                $"{pending.Count} lượt review chưa đóng: "
                + $"{Enumerate(pending.Select(p => $"{p.ProjectCode} ({p.Status})"))}. "
                + "Đóng buổi bằng FR-OBS-10 hoặc huỷ kèm lý do bằng FR-SCH-12.");
        }

        var settled = await db.ReviewSessions
            .CountAsync(s => s.RoundId == round.Id, cancellationToken);

        return TransitionCheckDto.Passed(
            key,
            description,
            settled == 0
                ? "Mốc không có lượt review nào."
                : $"{settled} lượt review đã đóng hoặc đã huỷ.");
    }

    /// <summary>
    /// Quyết định nào chưa <c>Published</c>, và nhóm nào có lượt review mà chưa có quyết định nào
    /// (FR-TRI-07). Kiểm cả hai vì "mọi quyết định đã công bố" đúng một cách vô nghĩa khi nhóm
    /// chưa hề có quyết định để công bố.
    /// </summary>
    private async Task<TransitionCheckDto> CheckDecisionsPublishedAsync(
        AssessmentRound round,
        CancellationToken cancellationToken)
    {
        const string key = "milestoneDecisions.allPublished";
        const string description = "Mọi quyết định của mốc đã được công bố";

        var unpublished = await db.MilestoneDecisions
            .AsNoTracking()
            .Where(d => d.RoundId == round.Id && d.Status != DecisionStatuses.Published)
            .OrderBy(d => d.Team.ProjectCode)
            .Select(d => new { d.Team.ProjectCode, d.Status })
            .ToListAsync(cancellationToken);

        var teamsWithSession = await db.ReviewSessions
            .AsNoTracking()
            .Where(s => s.RoundId == round.Id && s.Status != ReviewSessionStatuses.Cancelled)
            .Select(s => new { s.TeamId, s.Team.ProjectCode })
            .Distinct()
            .ToListAsync(cancellationToken);

        var decidedTeamIds = await db.MilestoneDecisions
            .AsNoTracking()
            .Where(d => d.RoundId == round.Id)
            .Select(d => d.TeamId)
            .Distinct()
            .ToListAsync(cancellationToken);

        var decided = decidedTeamIds.ToHashSet();

        var withoutDecision = teamsWithSession
            .Where(t => !decided.Contains(t.TeamId))
            .Select(t => t.ProjectCode)
            .OrderBy(code => code)
            .ToList();

        if (unpublished.Count == 0 && withoutDecision.Count == 0)
        {
            return TransitionCheckDto.Passed(
                key,
                description,
                decided.Count == 0
                    ? "Mốc không có quyết định nào cần công bố."
                    : $"{decided.Count} quyết định đã công bố.");
        }

        var reasons = new List<string>();

        if (unpublished.Count > 0)
        {
            reasons.Add(
                $"{unpublished.Count} quyết định chưa công bố: "
                + Enumerate(unpublished.Select(d => $"{d.ProjectCode} ({d.Status})")));
        }

        if (withoutDecision.Count > 0)
        {
            reasons.Add(
                $"{withoutDecision.Count} nhóm có lượt review nhưng chưa có quyết định nào: "
                + Enumerate(withoutDecision));
        }

        return TransitionCheckDto.Failed(
            key,
            description,
            $"{string.Join(". ", reasons)}. Công bố bằng FR-TRI-07.");
    }

    /// <summary>Ghép danh sách mã thành một câu, cắt ở <see cref="ListCap"/> phần tử.</summary>
    private static string Enumerate(IEnumerable<string> items)
    {
        var list = items.ToList();

        return string.Join(", ", list.Take(ListCap))
            + (list.Count > ListCap ? ", …" : string.Empty);
    }
}

/// <summary>Kết quả kiểm trước của một mốc — <c>docs/api/acd.md</c>.</summary>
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
    /// <c>true</c> = không còn mục nào <c>Failed</c>. Mục <c>Warning</c> và <c>Deferred</c> KHÔNG
    /// chặn — xem ghi chú của <see cref="RoundTransitionPreflight"/>.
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

    /// <summary>
    /// Chi tiết: giá trị đã có, hoặc thiếu đúng cái gì — kèm danh sách nhóm / giảng viên còn thiếu
    /// ở mục <see cref="TransitionCheckStatus.Warning"/> và <see cref="TransitionCheckStatus.Failed"/>.
    /// </summary>
    public required string? Detail { get; init; }

    /// <summary>
    /// Chỉ ở mục <see cref="TransitionCheckStatus.Deferred"/>: FR nào sẽ cấp dữ liệu để kiểm
    /// được mục này. <b>Nay LUÔN <c>null</c></b> vì không điều kiện nào còn <c>Deferred</c>;
    /// field được GIỮ để màn hình không phải sửa cùng lúc với backend.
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

    /// <summary>Chưa đạt nhưng KHÔNG chặn — xem ghi chú của <see cref="RoundTransitionPreflight"/>.</summary>
    public static TransitionCheckDto Warning(string key, string description, string detail) => new()
    {
        Key = key,
        Description = description,
        Status = TransitionCheckStatus.Warning,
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

/// <summary>Bốn kết quả của một điều kiện chuyển trạng thái.</summary>
public enum TransitionCheckStatus
{
    /// <summary>Đã thoả.</summary>
    Passed,

    /// <summary>Chưa thoả. CHẶN bước chuyển.</summary>
    Failed,

    /// <summary>
    /// CHƯA KIỂM ĐƯỢC vì dữ liệu thuộc module chưa hiện thực. Không chặn, nhưng được báo cáo và
    /// ghi vào lý do của lần chuyển. <b>Hiện không điều kiện nào dùng giá trị này</b> — xem ghi
    /// chú của <see cref="RoundTransitionPreflight"/>.
    /// </summary>
    Deferred,

    /// <summary>
    /// Chưa thoả nhưng KHÔNG chặn, vì FR-ACD-08 chỉ yêu cầu LIỆT KÊ chứ không chặn — danh sách
    /// còn thiếu nằm ở <see cref="TransitionCheckDto.Detail"/>. Được ghi vào lý do của lần chuyển
    /// như mục <see cref="Deferred"/>.
    /// </summary>
    Warning,
}
