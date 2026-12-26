using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Common.Errors;
using TriAssess.Application.Observations.Common;
using TriAssess.Application.Triangulation.Common;
using TriAssess.Domain.Observations;

namespace TriAssess.Application.Observations.Commands;

/// <summary>
/// FR-OBS-03 · GVHD nhập điểm OGA (Report 1–7) cho từng sinh viên — <c>docs/api/obs.md</c>.
/// </summary>
/// <remarks>
/// <para>
/// Điểm OGA nuôi ba nhận định cá nhân: <c>A3</c> (không phần nào dưới điểm sàn), <c>S1</c> (OGA
/// hiện tại ≥ mức yêu cầu), <c>B5</c> (không phải cả nhóm dưới mức). Vì vậy nó là dữ liệu quyết
/// định kết quả của TỪNG sinh viên, không chỉ của nhóm (BR-35).
/// </para>
/// <para>
/// <b>Khoá của FR-OBS-03 KHÁC niêm phong.</b> Báo cáo 1–6 sửa được tới khi buổi Hội đồng 1.1 của
/// nhóm bắt đầu, báo cáo 7 tới khi buổi Hội đồng 1.2 bắt đầu (SRS §5.4 #9) — xem
/// <see cref="OgaReader.ReadLockAsync"/>. Hai khoá cách nhau nhiều ngày, nên áp lẫn nhau sẽ hoặc
/// khoá quá sớm hoặc để hội đồng đọc một con số còn đang đổi.
/// </para>
/// </remarks>
public sealed record ReplaceOgaScoresCommand(
    int TeamId,
    IReadOnlyList<OgaScoreInput> Scores) : IRequest<OgaScoreSetDto>;

/// <summary>Kiểm hình dạng đầu vào của điểm OGA (FR-OBS-03).</summary>
/// <remarks>
/// Thang 0–10 và dải báo cáo 1–7 kiểm được mà không cần database. Trọng số, điểm sàn và trạng thái
/// khoá là dữ liệu của kỳ nên chúng thuộc handler (CLAUDE.md §2.1).
/// </remarks>
internal sealed class ReplaceOgaScoresCommandValidator : AbstractValidator<ReplaceOgaScoresCommand>
{
    public ReplaceOgaScoresCommandValidator()
    {
        RuleFor(x => x.Scores).NotEmpty();

        RuleFor(x => x.Scores)
            .Must(scores => scores
                .Select(s => (s.StudentId, s.ReportNo))
                .Distinct()
                .Count() == scores.Count)
            .WithMessage("Mỗi cặp sinh viên và báo cáo chỉ gửi một điểm.");

        RuleForEach(x => x.Scores).ChildRules(score =>
        {
            score.RuleFor(s => s.ReportNo)
                .InclusiveBetween(OgaSyllabus.MinReportNo, OgaSyllabus.MaxReportNo);

            score.RuleFor(s => s.Score).InclusiveBetween(0m, 10m);
        });
    }
}

/// <summary>
/// FR-OBS-03 · Ghi điểm OGA đã nhập, từ chối những phần đã khoá, rồi trả lại cả bộ kèm cảnh báo.
/// </summary>
/// <remarks>
/// <para>Quy tắc: BR-36 (công thức OGA) · SRS §5.4 #9 (khoá theo buổi) · NFR-05 · NFR-13.
/// Lỗi: VALIDATION_FAILED · OGA_SCORES_LOCKED · ATTENDANCE_STUDENT_NOT_IN_TEAM · NOT_FOUND ·
/// FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT.</para>
/// <para>
/// <b>Gửi một điểm thuộc phần đã khoá thì CẢ request bị từ chối</b>, không phải chỉ bỏ qua điểm
/// đó. Lý do: GVHD đang nhập một bảng, và lưu một phần trong khi im lặng bỏ phần còn lại sẽ để họ
/// tin là đã nhập xong. Thông điệp nói rõ phần nào đã khoá và vì buổi nào.
/// </para>
/// <para>
/// Kỳ chưa cấu hình phần OGA nào thì không nhập được: không có trọng số thì BR-36 không tính được
/// OGA hiện tại, và một điểm không đi vào công thức nào chỉ là dữ liệu mồ côi (FR-ACD-07).
/// </para>
/// <para>
/// Lưu xong thì tính lại điều kiện cá nhân và cảnh báo sinh viên cùng GVHD nếu có điều kiện mới
/// không đạt (FR-OBS-09, BR-39).
/// </para>
/// </remarks>
public sealed class ReplaceOgaScoresCommandHandler(
    IApplicationDbContext db,
    ObservationAccess access,
    OgaReader ogaReader,
    EligibilityWarningNotifier warnings,
    ClaimResultRecomputeService claimResults)
    : IRequestHandler<ReplaceOgaScoresCommand, OgaScoreSetDto>
{
    public async Task<OgaScoreSetDto> Handle(
        ReplaceOgaScoresCommand request,
        CancellationToken cancellationToken)
    {
        var lecturerId = await access.EnsureTeamSupervisorAsync(request.TeamId, cancellationToken);

        var termId = await db.Teams
            .AsNoTracking()
            .Where(t => t.Id == request.TeamId)
            .Select(t => t.TermId)
            .FirstAsync(cancellationToken);

        var components = await ogaReader.ReadComponentsAsync(termId, cancellationToken);

        if (components.Count == 0)
        {
            throw ObservationErrors.OgaComponentsNotConfigured(termId);
        }

        var lockState = await ogaReader.ReadLockAsync(request.TeamId, cancellationToken);
        var lockedParts = lockState.LockedReportNumbers.ToHashSet();

        var blocked = request.Scores
            .Where(s => lockedParts.Contains(s.ReportNo))
            .Select(s => s.ReportNo)
            .Distinct()
            .Order()
            .ToList();

        if (blocked.Count > 0)
        {
            var lockedAt = blocked.Contains(OgaReader.FinalReportNo)
                    && lockState.DefenseCommitteeStartedAt is { } defenseAt
                ? defenseAt
                : lockState.EligibilityCommitteeStartedAt ?? lockState.DefenseCommitteeStartedAt;

            throw ObservationErrors.OgaScoresLocked(blocked, lockedAt!.Value);
        }

        var members = (await ogaReader.ReadStudentsAsync(request.TeamId, cancellationToken))
            .Select(s => s.StudentId)
            .ToHashSet();

        var outsiders = request.Scores
            .Select(s => s.StudentId)
            .Where(id => !members.Contains(id))
            .Distinct()
            .ToList();

        if (outsiders.Count > 0)
        {
            throw ObservationErrors.AttendanceStudentNotInTeam(outsiders, request.TeamId);
        }

        var knownParts = components.Select(c => c.ReportNo).ToHashSet();

        var unknownParts = request.Scores
            .Select(s => s.ReportNo)
            .Where(n => !knownParts.Contains(n))
            .Distinct()
            .ToList();

        if (unknownParts.Count > 0)
        {
            throw ObservationErrors.OgaComponentNotInTerm(unknownParts, termId);
        }

        var existing = await db.OgaScores
            .Where(s => s.TeamId == request.TeamId)
            .ToListAsync(cancellationToken);

        var byKey = existing.ToDictionary(s => (s.StudentId, s.ReportNo));

        foreach (var input in request.Scores)
        {
            if (byKey.TryGetValue((input.StudentId, input.ReportNo), out var score))
            {
                score.Score = input.Score;
                score.EnteredByLecturerId = lecturerId;
                continue;
            }

            db.OgaScores.Add(new OgaScore
            {
                TeamId = request.TeamId,
                StudentId = input.StudentId,
                ReportNo = input.ReportNo,
                Score = input.Score,
                EnteredByLecturerId = lecturerId,
            });
        }

        var baseline = await warnings.ReadBaselineAsync(request.TeamId, cancellationToken);

        await db.SaveChangesAsync(cancellationToken);
        await claimResults.RecomputeTeamAsync(request.TeamId, roundId: null, cancellationToken);

        await warnings.WarnNewFailuresAsync(baseline, cancellationToken);

        return await ogaReader.ReadAsync(request.TeamId, cancellationToken);
    }
}
