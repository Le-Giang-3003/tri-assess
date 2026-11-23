using Microsoft.EntityFrameworkCore;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Common.Errors;
using TriAssess.Domain.Triangulation;

namespace TriAssess.Application.Reporting.Common;

/// <summary>
/// FR-RPT-02 · Dựng NỘI DUNG bản tổng hợp mốc từ database.
/// </summary>
/// <remarks>
/// <para>
/// Tách khỏi exporter vì hai việc khác nhau: ở đây là <i>"tổng hợp mốc gồm những gì"</i> (nghiệp vụ,
/// thuộc Application), ở exporter là <i>"ghi nó thành xlsx"</i> (hạ tầng). Nhờ tách, test của
/// FR-RPT-02 assert trên <see cref="RoundSummaryDto"/> chứ không phải mở file nhị phân ra đọc.
/// </para>
/// <para>
/// Dùng chung bởi command bắt đầu lần xuất (để kiểm mốc tồn tại trước khi tạo job) và processor nền
/// (để dựng nội dung thật) — một chỗ, nên hai bên không thể lệch về phạm vi dữ liệu.
/// </para>
/// </remarks>
public sealed class RoundSummaryBuilder(IApplicationDbContext db)
{
    /// <summary>Kiểm mốc tồn tại. Gọi ở command để lỗi ra ngay 404 thay vì thành một job <c>Failed</c>.</summary>
    /// <exception cref="NotFoundException">Không có mốc với id này.</exception>
    public async Task EnsureRoundExistsAsync(int roundId, CancellationToken cancellationToken)
    {
        var exists = await db.AssessmentRounds.AnyAsync(r => r.Id == roundId, cancellationToken);

        if (!exists) throw new NotFoundException("mốc đánh giá", roundId);
    }

    /// <summary>
    /// Dựng bản tổng hợp của một mốc.
    /// </summary>
    /// <remarks>
    /// <b>Chỉ quyết định đã <c>Published</c>.</b> Bản tổng hợp là tài liệu rời khỏi hệ thống — nó
    /// được gửi đi, in ra, đính vào báo cáo — nên nó chỉ được chứa thứ đã chốt. Một nhóm còn ở
    /// <c>Draft</c> không có dòng nào, và đó là thông tin đúng: chưa có kết quả để tổng hợp. Số
    /// nhóm chưa công bố thì PM đọc ở <c>FR-RPT-01</c>, nơi dữ liệu còn sống.
    /// </remarks>
    public async Task<RoundSummaryDto> BuildAsync(
        int roundId, DateTime generatedAt, CancellationToken cancellationToken)
    {
        var round = await db.AssessmentRounds
            .AsNoTracking()
            .Where(r => r.Id == roundId)
            .Select(r => new { r.Id, r.Name, r.OutcomeMode, TermCode = r.Term.Code })
            .FirstOrDefaultAsync(cancellationToken)
            ?? throw new NotFoundException("mốc đánh giá", roundId);

        var decisions = await db.MilestoneDecisions
            .AsNoTracking()
            .Where(d => d.RoundId == roundId && d.Status == DecisionStatuses.Published)
            .OrderBy(d => d.Team.ProjectCode)
            .Select(d => new
            {
                d.Id,
                d.TeamId,
                ProjectCode = d.Team.ProjectCode,
                TeamName = d.Team.NameEn,
                d.FinalOutcome,
                d.EffectiveOutcome,
                d.OutcomeNote,
                d.RevisionDueAt,
                d.FollowUpResult,
                d.PublishedAt,
                d.PublishedLate,
            })
            .ToListAsync(cancellationToken);

        var decisionIds = decisions.Select(d => d.Id).ToList();

        var actionItems = await db.ActionItems
            .AsNoTracking()
            .Where(a => decisionIds.Contains(a.DecisionId))
            .OrderBy(a => a.Decision.Team.ProjectCode)
            .ThenBy(a => a.SortOrder)
            .Select(a => new
            {
                a.DecisionId,
                ProjectCode = a.Decision.Team.ProjectCode,
                a.Code,
                a.Priority,
                a.Title,
                a.DueAt,
                a.Status,
                ClaimCode = a.ClaimDefinition != null ? a.ClaimDefinition.Code : null,
                a.VerificationNote,
            })
            .ToListAsync(cancellationToken);

        var conflictsByTeam = await db.ClaimResults
            .AsNoTracking()
            .Where(c => c.RoundId == roundId && c.Status == ClaimResultStatuses.Conflict)
            .GroupBy(c => c.TeamId)
            .Select(g => new { TeamId = g.Key, Count = g.Count() })
            .ToListAsync(cancellationToken);

        // Điểm tổng trung bình của nhóm: trung bình các `TotalScore` đã chụp vào quyết định. Đọc từ
        // DecisionStudentOutcomes chứ không tính lại từ DefenseScores — bảng điểm phát cho sinh
        // viên là bản đã chụp lúc công bố (FR-TRI-13), và tính lại sẽ cho một số khác nếu một thành
        // viên hội đồng sửa điểm của mình sau đó.
        // Nạp từng điểm rồi trung bình ở PHÍA CLIENT, không `GroupBy().Average()` trong truy vấn:
        // SQLite không áp được `AVG` lên `decimal` ("cannot apply aggregate operator 'Average' on
        // expressions of type 'decimal'"), nên một phép trung bình trong SQL sẽ chạy trên SQL Server
        // mà nổ ở cả hai bộ test. Số dòng là số sinh viên của mốc, nên nạp lên là chấp nhận được.
        var studentScores = await db.DecisionStudentOutcomes
            .AsNoTracking()
            .Where(o => decisionIds.Contains(o.DecisionId) && o.TotalScore != null)
            .Select(o => new { o.DecisionId, Score = o.TotalScore!.Value })
            .ToListAsync(cancellationToken);

        var scoresByDecision = studentScores
            .GroupBy(o => o.DecisionId)
            .Select(g => new { DecisionId = g.Key, Average = g.Average(o => o.Score) })
            .ToList();

        return new RoundSummaryDto
        {
            RoundId = round.Id,
            RoundName = round.Name,
            TermCode = round.TermCode,
            OutcomeMode = round.OutcomeMode,
            GeneratedAt = generatedAt,
            Teams = decisions
                .Select(d =>
                {
                    var items = actionItems.Where(a => a.DecisionId == d.Id).ToList();
                    var mandatory = items.Where(a => a.Priority == ActionItemPriorities.Mandatory).ToList();

                    return new RoundSummaryTeamRow
                    {
                        ProjectCode = d.ProjectCode,
                        TeamName = d.TeamName,
                        FinalOutcome = d.FinalOutcome,
                        EffectiveOutcome = d.EffectiveOutcome,
                        OutcomeNote = d.OutcomeNote,
                        RevisionDueAt = d.RevisionDueAt,
                        FollowUpResult = d.FollowUpResult,
                        PublishedAt = d.PublishedAt,
                        PublishedLate = d.PublishedLate,
                        MandatoryActionItems = mandatory.Count,
                        OpenMandatoryActionItems =
                            mandatory.Count(a => a.Status != ActionItemStatuses.Verified),
                        ConflictClaims =
                            conflictsByTeam.FirstOrDefault(c => c.TeamId == d.TeamId)?.Count ?? 0,
                        AverageTotalScore = scoresByDecision
                            .FirstOrDefault(s => s.DecisionId == d.Id)?.Average is { } average
                                ? Math.Round(average, 2, MidpointRounding.AwayFromZero)
                                : null,
                    };
                })
                .ToList(),
            ActionItems = actionItems
                .Select(a => new RoundSummaryActionItemRow
                {
                    ProjectCode = a.ProjectCode,
                    Code = a.Code,
                    Priority = a.Priority,
                    Title = a.Title,
                    DueAt = a.DueAt,
                    Status = a.Status,
                    ClaimCode = a.ClaimCode,
                    VerificationNote = a.VerificationNote,
                })
                .ToList(),
        };
    }
}
