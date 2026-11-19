using Microsoft.EntityFrameworkCore;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Common.Errors;
using TriAssess.Domain.Academic;
using TriAssess.Domain.Observations;
using TriAssess.Domain.Scheduling;

namespace TriAssess.Application.Observations.Common;

/// <summary>
/// Đọc điểm OGA của một nhóm, tính OGA hiện tại theo <c>BR-36</c>, và xác định phần nào đã KHOÁ —
/// FR-OBS-03.
/// </summary>
/// <remarks>
/// <para>
/// Phục vụ: FR-OBS-03, FR-OBS-09 · Quy tắc: BR-36 (công thức OGA), SRS §5.4 #9 (khoá theo buổi).
/// </para>
/// <para>
/// <b>Hai khoá khác nhau, đừng nhầm.</b> Niêm phong (BR-40) đóng đánh giá Internal; khoá OGA đóng
/// theo <i>buổi hội đồng của nhóm đã bắt đầu chưa</i> — và hai mốc đó cách nhau nhiều ngày. Vì vậy
/// <see cref="ObservationAccess.EnsureNotSealed"/> KHÔNG áp cho FR-OBS-03.
/// </para>
/// <para>
/// <b>"Buổi đã bắt đầu" được đọc từ TRẠNG THÁI của lượt, không từ giờ trên lịch.</b> Lượt chuyển
/// sang <c>InProgress</c> khi hội đồng mở buổi (FR-OBS-10), và đó là thời điểm thật mà hội đồng
/// bắt đầu đọc số liệu. Dùng giờ trên lịch sẽ khoá điểm của một buổi bị hoãn mà chưa ai mở, và
/// GVHD mất khả năng sửa một con số nhập sai dù buổi chưa diễn ra.
/// </para>
/// <para>
/// Trọng số và điểm sàn đọc từ <c>OgaComponents</c> của KỲ, không từ hằng số: syllabus đổi thì PM
/// sửa dữ liệu của kỳ mới và kỳ cũ giữ nguyên con số đã dùng để chấm (NFR-21, FR-ACD-07).
/// </para>
/// </remarks>
public sealed class OgaReader(IApplicationDbContext db)
{
    /// <summary>Bộ điểm OGA của một nhóm, kèm cảnh báo của BR-36 và trạng thái khoá.</summary>
    public async Task<OgaScoreSetDto> ReadAsync(int teamId, CancellationToken cancellationToken)
    {
        var team = await db.Teams
            .AsNoTracking()
            .Where(t => t.Id == teamId)
            .Select(t => new { t.Id, t.TermId })
            .FirstOrDefaultAsync(cancellationToken)
            ?? throw new NotFoundException("nhóm", teamId);

        var components = await ReadComponentsAsync(team.TermId, cancellationToken);
        var students = await ReadStudentsAsync(teamId, cancellationToken);
        var scores = await ReadScoresAsync(teamId, cancellationToken);
        var lockState = await ReadLockAsync(teamId, cancellationToken);

        var lockedParts = lockState.LockedReportNumbers.ToHashSet();

        return new OgaScoreSetDto
        {
            TeamId = teamId,
            Components = components
                .Select(c => new OgaPartRefDto(c.ReportNo, c.Name, c.WeightPercent, c.MinPartScore))
                .ToList(),
            Students = students
                .Select(s => BuildStudentOga(s, components, scores, lockedParts))
                .ToList(),
            Lock = lockState,
        };
    }

    /// <summary>Bảy phần OGA của một kỳ, theo thứ tự báo cáo.</summary>
    public Task<List<OgaComponentRow>> ReadComponentsAsync(
        int termId,
        CancellationToken cancellationToken) =>
        db.OgaComponents
            .AsNoTracking()
            .Where(c => c.TermId == termId)
            .OrderBy(c => c.ReportNo)
            .Select(c => new OgaComponentRow(c.ReportNo, c.Name, c.WeightPercent, c.MinPartScore))
            .ToListAsync(cancellationToken);

    /// <summary>Thành viên nhóm, theo mã sinh viên.</summary>
    public Task<List<ObservationStudent>> ReadStudentsAsync(
        int teamId,
        CancellationToken cancellationToken) =>
        db.TeamMembers
            .AsNoTracking()
            .Where(m => m.TeamId == teamId)
            .OrderBy(m => m.Student.StudentCode)
            .Select(m => new ObservationStudent(
                m.StudentId, m.Student.User.FullName, m.Student.StudentCode))
            .ToListAsync(cancellationToken);

    private Task<List<OgaScoreRow>> ReadScoresAsync(int teamId, CancellationToken cancellationToken) =>
        db.OgaScores
            .AsNoTracking()
            .Where(s => s.TeamId == teamId)
            .Select(s => new OgaScoreRow(s.StudentId, s.ReportNo, s.Score))
            .ToListAsync(cancellationToken);

    /// <summary>
    /// Phần nào của OGA đã khoá, và vì buổi nào (SRS §5.4 #9).
    /// </summary>
    /// <remarks>
    /// Báo cáo 1–6 khoá khi buổi <c>EligibilityCommittee</c> (Hội đồng 1.1) của nhóm bắt đầu; báo
    /// cáo 7 khoá khi buổi <c>DefenseCommittee</c> (Hội đồng 1.2) bắt đầu. Lý do hai mốc khác
    /// nhau: Report 7 là điểm Implementation, và nó còn được nhập giữa hai hội đồng.
    /// </remarks>
    public async Task<OgaLockDto> ReadLockAsync(int teamId, CancellationToken cancellationToken)
    {
        var started = await db.ReviewSessions
            .AsNoTracking()
            .Where(s => s.TeamId == teamId
                && s.Status != ReviewSessionStatuses.Scheduled
                && s.Status != ReviewSessionStatuses.Cancelled)
            .Select(s => new { s.Round.MilestoneType, s.UpdatedAt })
            .ToListAsync(cancellationToken);

        var eligibilityStartedAt = started
            .Where(s => s.MilestoneType == MilestoneTypes.EligibilityCommittee)
            .Select(s => (DateTime?)s.UpdatedAt)
            .Min();

        var defenseStartedAt = started
            .Where(s => s.MilestoneType == MilestoneTypes.DefenseCommittee)
            .Select(s => (DateTime?)s.UpdatedAt)
            .Min();

        var locked = new List<byte>();

        if (eligibilityStartedAt is not null)
        {
            locked.AddRange(
                Enumerable.Range(OgaSyllabus.MinReportNo, FinalReportNo - OgaSyllabus.MinReportNo)
                    .Select(n => (byte)n));
        }

        if (defenseStartedAt is not null) locked.Add(FinalReportNo);

        return new OgaLockDto(eligibilityStartedAt, defenseStartedAt, locked);
    }

    /// <summary>
    /// Báo cáo cuối (Implementation) — phần khoá MUỘN hơn sáu phần còn lại.
    /// </summary>
    /// <remarks>
    /// Không phải ngưỡng cấu hình: nó là định nghĩa của syllabus rằng phần cuối được nhập giữa hai
    /// hội đồng. Trọng số và điểm sàn của nó vẫn là dữ liệu của kỳ (NFR-21).
    /// </remarks>
    public const byte FinalReportNo = OgaSyllabus.MaxReportNo;

    private static StudentOgaDto BuildStudentOga(
        ObservationStudent student,
        IReadOnlyList<OgaComponentRow> components,
        IReadOnlyList<OgaScoreRow> scores,
        IReadOnlySet<byte> lockedParts)
    {
        var scoreByPart = scores
            .Where(s => s.StudentId == student.StudentId)
            .ToDictionary(s => s.ReportNo, s => s.Score);

        var parts = components
            .Select(c =>
            {
                var hasScore = scoreByPart.TryGetValue(c.ReportNo, out var score);

                return new OgaPartScoreDto(
                    c.ReportNo,
                    hasScore ? score : null,
                    hasScore && score < c.MinPartScore,
                    lockedParts.Contains(c.ReportNo));
            })
            .ToList();

        // BR-36 · trung bình CÓ TRỌNG SỐ trên các phần ĐÃ CHẤM. Chưa chấm phần nào thì null, chứ
        // không phải 0: "chưa có điểm" và "điểm 0" dẫn tới hai phán định khác nhau của hội đồng.
        var scoredParts = components
            .Where(c => scoreByPart.ContainsKey(c.ReportNo))
            .Select(c => (c.WeightPercent, scoreByPart[c.ReportNo]))
            .ToList();

        var belowMinimum = OgaSyllabus.PartsBelowMinimum(components
            .Where(c => scoreByPart.ContainsKey(c.ReportNo))
            .Select(c => (c.ReportNo, scoreByPart[c.ReportNo], c.MinPartScore)));

        return new StudentOgaDto(
            student.StudentId,
            student.FullName,
            student.StudentCode,
            parts,
            OgaSyllabus.WeightedAverage(scoredParts),
            belowMinimum);
    }
}

/// <summary>Một phần OGA của kỳ — trọng số và điểm sàn do PM cấu hình (FR-ACD-07).</summary>
/// <param name="ReportNo">1–7.</param>
/// <param name="Name">Tên phần theo syllabus.</param>
/// <param name="WeightPercent">Trọng số.</param>
/// <param name="MinPartScore">Điểm sàn của chính phần đó.</param>
public sealed record OgaComponentRow(
    byte ReportNo,
    string Name,
    decimal WeightPercent,
    decimal MinPartScore);

/// <summary>Một điểm OGA đã nhập.</summary>
/// <param name="StudentId"><c>Students.UserId</c>.</param>
/// <param name="ReportNo">1–7.</param>
/// <param name="Score">Thang 0–10.</param>
public sealed record OgaScoreRow(int StudentId, byte ReportNo, decimal Score);
