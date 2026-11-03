using System.Data;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Common.Errors;
using TriAssess.Application.Scheduling.Common;
using TriAssess.Domain.Scheduling;

namespace TriAssess.Application.Scheduling.Commands;

/// <summary>
/// FR-SCH-03 · Giảng viên khai lịch rảnh của mình cho một mốc — <c>docs/api/sch.md</c>.
/// </summary>
/// <remarks>
/// <c>PUT</c> trên CẢ TẬP: giảng viên bỏ chọn một slot cũng là một thay đổi, và một endpoint
/// "thêm/xoá từng slot" sẽ không bao giờ phân biệt được "chưa khai gì" với "đã khai và bỏ hết".
/// <para>
/// <b>Không có trần số slot</b> (BR-03): khai càng nhiều thì pha 1 càng dễ có nghiệm, nên một giới
/// hạn ở đây chỉ làm hại chính bài toán xếp lịch. Trần khối lượng được áp ở
/// <c>MaxSessionsPerLecturer</c> (ràng buộc cứng H8), là chỗ đúng của nó.
/// </para>
/// </remarks>
public sealed record ReplaceMyAvailabilityCommand(
    int RoundId,
    IReadOnlyList<int> TimeSlotIds) : IRequest<LecturerAvailabilityDto>;

internal sealed class ReplaceMyAvailabilityCommandValidator : AbstractValidator<ReplaceMyAvailabilityCommand>
{
    public ReplaceMyAvailabilityCommandValidator()
    {
        // Tập RỖNG là hợp lệ (BR-03 không đặt sàn): giảng viên bận cả kỳ review là chuyện có thật,
        // và PM phải thấy được điều đó thay vì thấy "chưa khai".
        RuleFor(x => x.TimeSlotIds)
            .Must(ids => ids.Distinct().Count() == ids.Count)
            .When(x => x.TimeSlotIds is { Count: > 0 })
            .WithMessage("Mỗi slot chỉ được gửi một lần.");
    }
}

/// <summary>FR-SCH-03 · Ghi lại tập slot rảnh của người gọi, gộp theo khoá nghiệp vụ.</summary>
/// <remarks>
/// <para>Quy tắc: BR-03 (không giới hạn số slot) · BR-04 (hạn chung của mốc).
/// Lỗi: VALIDATION_FAILED · SLOT_REGISTRATION_CLOSED · SLOT_REGISTRATION_DEADLINE_PASSED ·
/// TIME_SLOT_NOT_IN_ROUND · NOT_FOUND · FORBIDDEN_ROLE.</para>
/// <para>
/// Không mở transaction tường minh: một <c>SaveChangesAsync</c> đã là một transaction, và ở đây
/// không có phép <i>kiểm rồi ghi</i> nào trên dữ liệu mà request khác đổi được — một giảng viên chỉ
/// sửa lịch của chính mình (CLAUDE.md §2.5).
/// </para>
/// </remarks>
public sealed class ReplaceMyAvailabilityCommandHandler(
    IApplicationDbContext db,
    ICurrentUser currentUser,
    IDateTimeProvider clock,
    AvailabilityReader reader)
    : IRequestHandler<ReplaceMyAvailabilityCommand, LecturerAvailabilityDto>
{
    public async Task<LecturerAvailabilityDto> Handle(
        ReplaceMyAvailabilityCommand request,
        CancellationToken cancellationToken)
    {
        var lecturerId = currentUser.RequireUserId();

        var round = await db.AssessmentRounds
            .FirstOrDefaultAsync(r => r.Id == request.RoundId, cancellationToken)
            ?? throw new NotFoundException("mốc đánh giá", request.RoundId);

        AvailabilityWindow.EnsureOpen(round, clock.UtcNow);

        var requested = request.TimeSlotIds.Distinct().ToList();
        await EnsureSlotsBelongToRoundAsync(db, round.Id, requested, cancellationToken);

        var existing = await db.LecturerAvailabilities
            .Where(a => a.LecturerId == lecturerId && a.TimeSlot.RoundId == round.Id)
            .ToListAsync(cancellationToken);

        var kept = existing.Select(a => a.TimeSlotId).ToHashSet();

        foreach (var timeSlotId in requested.Where(id => !kept.Contains(id)))
        {
            db.LecturerAvailabilities.Add(new LecturerAvailability
            {
                LecturerId = lecturerId,
                TimeSlotId = timeSlotId,
                CreatedAt = clock.UtcNow,
            });
        }

        db.LecturerAvailabilities.RemoveRange(
            existing.Where(a => !requested.Contains(a.TimeSlotId)).ToList());

        await db.SaveChangesAsync(cancellationToken);

        return await reader.ReadForLecturerAsync(round, lecturerId, cancellationToken);
    }

    internal static async Task EnsureSlotsBelongToRoundAsync(
        IApplicationDbContext db,
        int roundId,
        IReadOnlyList<int> timeSlotIds,
        CancellationToken cancellationToken)
    {
        if (timeSlotIds.Count == 0) return;

        var valid = await db.TimeSlots
            .Where(s => s.RoundId == roundId && timeSlotIds.Contains(s.Id))
            .Select(s => s.Id)
            .ToListAsync(cancellationToken);

        var invalid = timeSlotIds.Except(valid).ToList();

        if (invalid.Count > 0) throw SchedulingErrors.TimeSlotNotInRound(invalid);
    }
}

/// <summary>
/// FR-SCH-04 · Leader khai lịch rảnh của nhóm cho một mốc — <c>docs/api/sch.md</c>.
/// </summary>
/// <remarks>
/// Khác bản của giảng viên ở hai điểm, và cả hai là yêu cầu của BR-04: nhóm phải khai ĐÚNG
/// <c>RequiredTeamSlots</c> slot, và cả tập được lưu trong MỘT transaction — nửa tập là trạng thái
/// vô nghĩa với thuật toán xếp lịch.
/// </remarks>
public sealed record ReplaceTeamAvailabilityCommand(
    int RoundId,
    int TeamId,
    IReadOnlyList<int> TimeSlotIds) : IRequest<TeamAvailabilityDto>;

internal sealed class ReplaceTeamAvailabilityCommandValidator
    : AbstractValidator<ReplaceTeamAvailabilityCommand>
{
    public ReplaceTeamAvailabilityCommandValidator()
    {
        RuleFor(x => x.TimeSlotIds)
            .NotNull().WithMessage("Thiếu danh sách slot.")
            .Must(ids => ids.Distinct().Count() == ids.Count)
            .When(x => x.TimeSlotIds is not null)
            .WithMessage("Mỗi slot chỉ được gửi một lần.");

        // Con số ĐÚNG BẰNG không kiểm được ở validator: nó đọc `RequiredTeamSlots` của mốc, tức
        // phải truy vấn database, nên nó thuộc handler (SRS §2.3 cột Tầng).
    }
}

/// <summary>
/// FR-SCH-04 · Lưu ĐÚNG <c>RequiredTeamSlots</c> slot của nhóm, trong MỘT transaction.
/// </summary>
/// <remarks>
/// <para>Quy tắc: BR-04 (đúng số slot, một transaction, trước hạn chung) · BR-05 (chỉ leader).
/// Lỗi: VALIDATION_FAILED · TEAM_SLOT_COUNT_INVALID · SLOT_REGISTRATION_CLOSED ·
/// SLOT_REGISTRATION_DEADLINE_PASSED · TIME_SLOT_NOT_IN_ROUND · NOT_FOUND ·
/// FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT.</para>
/// <para>
/// <b>Transaction <c>Serializable</c> ở đây là có lý do thật.</b> Nếu chỉ xoá-rồi-thêm trong một
/// <c>SaveChangesAsync</c>, hai request của cùng leader (bấm Lưu hai lần) có thể giao nhau và để
/// lại một tập có số dòng khác <c>RequiredTeamSlots</c> — chính trạng thái mà BR-04 cấm. Ràng buộc
/// database không chặn được việc này vì nó là ràng buộc trên SỐ DÒNG, không trên một dòng
/// (CLAUDE.md §2.5).
/// </para>
/// </remarks>
public sealed class ReplaceTeamAvailabilityCommandHandler(
    IApplicationDbContext db,
    IAssignmentGuard assignmentGuard,
    ICurrentUser currentUser,
    IDateTimeProvider clock,
    AvailabilityReader reader)
    : IRequestHandler<ReplaceTeamAvailabilityCommand, TeamAvailabilityDto>
{
    public async Task<TeamAvailabilityDto> Handle(
        ReplaceTeamAvailabilityCommand request,
        CancellationToken cancellationToken)
    {
        var round = await db.AssessmentRounds
            .FirstOrDefaultAsync(r => r.Id == request.RoundId, cancellationToken)
            ?? throw new NotFoundException("mốc đánh giá", request.RoundId);

        var studentId = currentUser.RequireUserId();

        // 404 TRƯỚC 403: người gọi không liên quan gì tới nhóm thì không được phép biết nhóm tồn
        // tại (docs/api/README.md §1.7).
        if (!await db.TeamMembers.AnyAsync(
                m => m.TeamId == request.TeamId && m.StudentId == studentId, cancellationToken))
        {
            throw new NotFoundException("nhóm", request.TeamId);
        }

        await assignmentGuard.EnsureTeamLeaderAsync(studentId, request.TeamId, cancellationToken);

        AvailabilityWindow.EnsureOpen(round, clock.UtcNow);

        var requested = request.TimeSlotIds.Distinct().ToList();

        if (requested.Count != round.RequiredTeamSlots)
        {
            throw SchedulingErrors.TeamSlotCountInvalid(requested.Count, round.RequiredTeamSlots);
        }

        await ReplaceMyAvailabilityCommandHandler.EnsureSlotsBelongToRoundAsync(
            db, round.Id, requested, cancellationToken);

        await db.ExecuteInTransactionAsync(
            async ct =>
            {
                // Đọc LẠI trong lambda: ExecuteInTransactionAsync có thể chạy lại operation sau
                // deadlock, và nó xoá change tracker trước mỗi lần chạy (CLAUDE.md bẫy #9).
                var existing = await db.TeamAvailabilities
                    .Where(a => a.TeamId == request.TeamId && a.TimeSlot.RoundId == round.Id)
                    .ToListAsync(ct);

                db.TeamAvailabilities.RemoveRange(existing);
                await db.SaveChangesAsync(ct);

                foreach (var timeSlotId in requested)
                {
                    db.TeamAvailabilities.Add(new TeamAvailability
                    {
                        TeamId = request.TeamId,
                        TimeSlotId = timeSlotId,
                        RegisteredByStudentId = studentId,
                        CreatedAt = clock.UtcNow,
                    });
                }

                await db.SaveChangesAsync(ct);
                return true;
            },
            IsolationLevel.Serializable,
            cancellationToken);

        return await reader.ReadForTeamAsync(round, request.TeamId, cancellationToken);
    }
}

/// <summary>
/// Cửa sổ đăng ký lịch rảnh của một mốc — dùng chung bởi FR-SCH-03 và FR-SCH-04.
/// </summary>
/// <remarks>
/// Hai điều kiện, hai mã lỗi riêng: mốc chưa/không còn ở <c>SlotRegistration</c> là một chuyện
/// (<c>SLOT_REGISTRATION_CLOSED</c>), quá hạn chung là chuyện khác
/// (<c>SLOT_REGISTRATION_DEADLINE_PASSED</c>) — người dùng cần biết mình nên chờ hay nên xin gia
/// hạn (CLAUDE.md §3.2).
/// </remarks>
public static class AvailabilityWindow
{
    public static void EnsureOpen(Domain.Academic.AssessmentRound round, DateTime utcNow)
    {
        if (round.Status != Domain.Academic.RoundStatuses.SlotRegistration)
        {
            throw SchedulingErrors.SlotRegistrationClosed(round.Status);
        }

        if (round.SlotRegistrationDeadline is { } deadline && utcNow > deadline)
        {
            throw SchedulingErrors.SlotRegistrationDeadlinePassed(deadline);
        }
    }
}
