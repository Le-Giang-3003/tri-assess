using Microsoft.EntityFrameworkCore;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Frameworks.Common;
using TriAssess.Domain.Framework;
using TriAssess.Domain.Triangulation;

namespace TriAssess.Application.Triangulation.Common;

/// <summary>
/// FR-TRI-13 · Đọc ma trận điểm của một lượt và tổng hợp nó theo công thức của khung.
/// </summary>
/// <remarks>
/// <para>
/// Phục vụ: FR-TRI-13 · Quy tắc: BR-23 (ai thấy điểm của ai) · BR-31 (chấm chỉ mở sau khi khoá) ·
/// BR-35.
/// </para>
/// <para>
/// <b>Lớp này là chỗ DUY NHẤT biết ma trận điểm trông thế nào</b>, và nó phục vụ bốn đường:
/// endpoint đọc ma trận, endpoint đọc tổng hợp, lần kiểm <i>"đủ điểm chưa"</i> trước khi gửi duyệt,
/// và việc chụp <c>DefenseScoreAggregates</c> lúc công bố. Bốn bản chép tay là bốn chỗ sẽ lệch — và
/// lệch ở đây nghĩa là bảng điểm đã phát cho sinh viên nói khác con số hội đồng đã ký.
/// </para>
/// <para>
/// <b>Công thức nằm ở <see cref="DefenseScoreFormula"/> của Domain</b>, không ở đây: ở đây chỉ có
/// việc đọc dữ liệu và ghép tên. Cùng ranh giới với TRI-2 và FR-TRI-05.
/// </para>
/// <para>
/// <b>Một ô của thành phần cấp NHÓM dùng <c>StudentId = null</c></b>, nhưng tổng điểm thì tính cho
/// TỪNG sinh viên: điểm nhóm được cộng vào tổng của mọi thành viên. Đó là ý nghĩa của
/// <c>ScoreComponentScopes.Team</c> — <i>"team-scoped components receive one score for the whole
/// team"</i> (FR-TRI-13).
/// </para>
/// </remarks>
public sealed class DefenseScoreAggregator(IApplicationDbContext db)
{
    /// <summary>
    /// Đọc mọi thứ của ma trận điểm một lượt: thành phần, sinh viên, ô điểm, và số ô còn thiếu.
    /// </summary>
    /// <param name="reviewSessionId">Lượt review.</param>
    /// <param name="teamId">Nhóm của lượt.</param>
    /// <param name="roundId">Mốc của lượt.</param>
    /// <param name="cancellationToken">Token huỷ.</param>
    public async Task<DefenseScoreFacts> ReadAsync(
        int reviewSessionId,
        int teamId,
        int roundId,
        CancellationToken cancellationToken)
    {
        var framework = await db.AssessmentRounds
            .AsNoTracking()
            .Where(r => r.Id == roundId)
            .Select(r => new { r.FrameworkId, PassThreshold = r.Framework!.PassScoreThreshold })
            .FirstOrDefaultAsync(cancellationToken);

        var components = framework?.FrameworkId is { } frameworkId
            ? await db.ScoreComponents
                .AsNoTracking()
                .Where(c => c.FrameworkId == frameworkId)
                .OrderBy(c => c.DisplayOrder)
                .ThenBy(c => c.Code)
                .Select(c => new ScoreComponentDto
                {
                    Id = c.Id,
                    Code = c.Code,
                    Name = c.Name,
                    Description = c.Description,
                    MaxScore = c.MaxScore,
                    WeightPercent = c.WeightPercent,
                    ScoreScope = c.ScoreScope,
                    PassFloor = c.PassFloor,
                    DisplayOrder = c.DisplayOrder,
                })
                .ToListAsync(cancellationToken)
            : [];

        var students = await db.TeamMembers
            .AsNoTracking()
            .Where(m => m.TeamId == teamId)
            .OrderBy(m => m.Student.StudentCode)
            .Select(m => new DefenseScoreStudentDto
            {
                StudentId = m.StudentId,
                FullName = m.Student.User.FullName,
                StudentCode = m.Student.StudentCode,
            })
            .ToListAsync(cancellationToken);

        var cells = await db.DefenseScores
            .AsNoTracking()
            .Where(s => s.ReviewSessionId == reviewSessionId)
            .Select(s => new DefenseScoreCellDto
            {
                Id = s.Id,
                ScoredByUserId = s.ScoredByUserId,
                ScoredByName = s.ScoredByUser.FullName,
                StudentId = s.StudentId,
                ScoreComponentId = s.ScoreComponentId,
                Score = s.Score,
                Note = s.Note,
                ScoredAt = s.ScoredAt,
                RowVersion = s.RowVersion,
            })
            .ToListAsync(cancellationToken);

        var scorerIds = await ReadCouncilMemberIdsAsync(reviewSessionId, cancellationToken);

        return new DefenseScoreFacts
        {
            FrameworkId = framework?.FrameworkId,
            PassScoreThreshold = framework?.PassThreshold,
            Components = components,
            Students = students,
            Cells = cells,
            CouncilMemberIds = scorerIds,
            MissingCellCount = CountMissingCells(components, students, cells, scorerIds),
        };
    }

    /// <summary>
    /// FR-TRI-13 · Số ô còn THIẾU điểm của một thành viên hội đồng (MSG-TRI-05).
    /// </summary>
    /// <remarks>
    /// <para>
    /// Hàm thuần nên unit test gọi trực tiếp. Đây là phép kiểm chặn việc gửi duyệt, nên nó phải
    /// đúng với mọi hình dạng ma trận: thành phần cấp nhóm cần MỘT ô cho mỗi người chấm, thành
    /// phần cấp cá nhân cần một ô cho mỗi (người chấm × sinh viên).
    /// </para>
    /// <para>
    /// Chưa có thành phần hoặc chưa có thành viên hội đồng nào thì trả 0: không có ma trận để
    /// thiếu. Lần chặn thật khi đó là <c>PASS_THRESHOLD_NOT_CONFIGURED</c>,
    /// <c>ROUND_CRITERIA_NOT_CONFIGURED</c> (Council 2) hoặc chính việc không ai ký được.
    /// </para>
    /// </remarks>
    public static int CountMissingCells(
        IReadOnlyList<ScoreComponentDto> components,
        IReadOnlyList<DefenseScoreStudentDto> students,
        IReadOnlyList<DefenseScoreCellDto> cells,
        IReadOnlyList<int> councilMemberIds)
    {
        if (components.Count == 0 || councilMemberIds.Count == 0) return 0;

        var present = cells
            .Select(c => (c.ScoredByUserId, c.StudentId, c.ScoreComponentId))
            .ToHashSet();

        var missing = 0;

        foreach (var component in components)
        {
            var scopes = component.ScoreScope == ScoreComponentScopes.Individual
                ? students.Select(s => (int?)s.StudentId).ToList()
                : [null];

            foreach (var scorerId in councilMemberIds)
            {
                missing += scopes.Count(studentId =>
                    !present.Contains((scorerId, studentId, component.Id)));
            }
        }

        return missing;
    }

    /// <summary>
    /// FR-TRI-13 · Tổng hợp ma trận: trung bình từng ô, rồi tổng có trọng số cho từng sinh viên.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Hàm thuần. Hai bước theo đúng <see cref="DefenseScoreFormula"/>: trung bình trước (mỗi
    /// thành viên một phiếu bằng nhau), nhân trọng số sau.
    /// </para>
    /// <para>
    /// Điểm của thành phần cấp NHÓM được cộng vào tổng của MỌI sinh viên — xem ghi chú của lớp.
    /// </para>
    /// </remarks>
    public static IReadOnlyList<DefenseScoreAggregateStudentDto> Aggregate(DefenseScoreFacts facts)
    {
        var results = new List<DefenseScoreAggregateStudentDto>();

        foreach (var student in facts.Students)
        {
            var componentAverages = new List<DefenseScoreComponentAverageDto>();

            foreach (var component in facts.Components)
            {
                // Thành phần cấp nhóm: ô có StudentId = null và dùng chung cho mọi sinh viên.
                var studentKey = component.ScoreScope == ScoreComponentScopes.Individual
                    ? student.StudentId
                    : (int?)null;

                var scores = facts.Cells
                    .Where(c => c.ScoreComponentId == component.Id && c.StudentId == studentKey)
                    .Select(c => c.Score)
                    .ToList();

                componentAverages.Add(new DefenseScoreComponentAverageDto
                {
                    ScoreComponentId = component.Id,
                    Code = component.Code,
                    WeightPercent = component.WeightPercent,
                    PassFloor = component.PassFloor,
                    AverageScore = scores.Count == 0 ? null : DefenseScoreFormula.Average(scores),
                    MinScore = scores.Count == 0 ? null : scores.Min(),
                    MaxScore = scores.Count == 0 ? null : scores.Max(),
                    ScorerCount = scores.Count,
                });
            }

            var componentScores = componentAverages
                .Select(c => new ComponentScore(
                    c.ScoreComponentId, c.Code, c.WeightPercent, c.PassFloor, c.AverageScore))
                .ToList();

            var total = DefenseScoreFormula.WeightedTotal(componentScores);
            var belowFloor = DefenseScoreFormula.ComponentsBelowFloor(componentScores);

            results.Add(new DefenseScoreAggregateStudentDto
            {
                StudentId = student.StudentId,
                FullName = student.FullName,
                StudentCode = student.StudentCode,
                TotalScore = total,
                FinalResult = DefenseScoreFormula.FinalResult(
                    total, facts.PassScoreThreshold, belowFloor),
                ComponentsBelowFloor = belowFloor,
                Components = componentAverages,
            });
        }

        return results;
    }

    /// <summary>Thành viên hội đồng của lượt — những người PHẢI chấm.</summary>
    private async Task<IReadOnlyList<int>> ReadCouncilMemberIdsAsync(
        int reviewSessionId,
        CancellationToken cancellationToken)
    {
        // JOIN tường minh chứ không SelectMany qua navigation: SQLite không hỗ trợ APPLY.
        var ids = await db.ReviewSessions
            .AsNoTracking()
            .Where(s => s.Id == reviewSessionId)
            .Join(
                db.CouncilMembers,
                session => session.CouncilSlot.CouncilId,
                member => member.CouncilId,
                (_, member) => member.LecturerId)
            .Distinct()
            .ToListAsync(cancellationToken);

        return ids;
    }
}

/// <summary>Mọi dữ liệu của ma trận điểm một lượt, đọc một lần.</summary>
public sealed record DefenseScoreFacts
{
    /// <summary>Khung của mốc; <c>null</c> khi mốc chưa gắn khung.</summary>
    public int? FrameworkId { get; init; }

    /// <summary>Ngưỡng đạt của khung; <c>null</c> khi chưa khai (⚠ Report 3 §5.4 #3).</summary>
    public decimal? PassScoreThreshold { get; init; }

    public IReadOnlyList<ScoreComponentDto> Components { get; init; } = [];

    public IReadOnlyList<DefenseScoreStudentDto> Students { get; init; } = [];

    /// <summary>MỌI ô điểm của lượt — chưa lọc theo người gọi.</summary>
    public IReadOnlyList<DefenseScoreCellDto> Cells { get; init; } = [];

    /// <summary>Thành viên hội đồng của lượt — mẫu số của <c>MissingCellCount</c>.</summary>
    public IReadOnlyList<int> CouncilMemberIds { get; init; } = [];

    public int MissingCellCount { get; init; }
}
