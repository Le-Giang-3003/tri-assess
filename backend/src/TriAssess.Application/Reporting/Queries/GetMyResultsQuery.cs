using MediatR;
using Microsoft.EntityFrameworkCore;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Reporting.Common;
using TriAssess.Domain.Framework;
using TriAssess.Domain.Triangulation;

namespace TriAssess.Application.Reporting.Queries;

/// <summary>
/// FR-RPT-03 · Kết quả ĐÃ CÔNG BỐ của chính sinh viên đang gọi, mốc mới nhất trước.
/// </summary>
/// <param name="RoundId">Lọc về một mốc, hoặc <c>null</c> để lấy mọi mốc đã công bố.</param>
public sealed record GetMyResultsQuery(int? RoundId) : IRequest<IReadOnlyList<MyResultDto>>;

/// <summary>
/// FR-RPT-03 · Đọc quyết định đã công bố của các nhóm mà người gọi là thành viên, rồi lọc xuống
/// đúng phần họ được xem.
/// </summary>
/// <remarks>
/// <para>
/// <b><c>BR-23</c> được ép bằng MỘT mệnh đề, đặt ở truy vấn gốc:</b>
/// <c>Status == DecisionStatuses.Published</c>. Không có nhánh nào khác đọc <c>MilestoneDecisions</c>
/// trong handler này, nên không có đường nào để quên nó. Đặt phép lọc ở mức cao nhất là có chủ ý:
/// nếu nó nằm ở từng phần (nhận định, mục cần xử lý, điểm) thì thêm một phần thứ tư là thêm một cơ
/// hội bỏ sót, và hệ quả của việc bỏ sót là sinh viên đọc được quyết định nháp của hội đồng.
/// </para>
/// <para>
/// <b>Phân quyền là <c>Student +self</c>, không cần assignment guard.</b> Phạm vi được dựng từ
/// <c>TeamMembers.StudentId == userId</c>, nên nó KHÔNG BAO GIỜ rộng hơn các nhóm của chính người
/// gọi — phép kiểm chính là phép lọc. Gọi <c>IAssignmentGuard</c> ở đây sẽ kiểm lại đúng điều kiện
/// vừa dùng để chọn dữ liệu.
/// </para>
/// <para>
/// <b><c>Student.UserId</c> LÀ khoá chính của <c>Students</c></b>, nên <c>StudentId</c> ở mọi bảng
/// khác so sánh trực tiếp được với <c>currentUser.UserId</c> — không cần một lần tra bảng nữa.
/// </para>
/// <para>Lỗi: FORBIDDEN_ROLE.</para>
/// </remarks>
public sealed class GetMyResultsQueryHandler(IApplicationDbContext db, ICurrentUser currentUser)
    : IRequestHandler<GetMyResultsQuery, IReadOnlyList<MyResultDto>>
{
    public async Task<IReadOnlyList<MyResultDto>> Handle(
        GetMyResultsQuery request, CancellationToken cancellationToken)
    {
        var userId = currentUser.RequireUserId();

        var myTeamIds = await db.TeamMembers
            .AsNoTracking()
            .Where(m => m.StudentId == userId)
            .Select(m => m.TeamId)
            .ToListAsync(cancellationToken);

        if (myTeamIds.Count == 0) return [];

        var decisions = await db.MilestoneDecisions
            .AsNoTracking()
            // BR-23 · Cửa duy nhất. Mọi thứ dưới đây đọc từ danh sách này.
            .Where(d => d.Status == DecisionStatuses.Published)
            .Where(d => myTeamIds.Contains(d.TeamId))
            .Where(d => request.RoundId == null || d.RoundId == request.RoundId)
            .OrderByDescending(d => d.PublishedAt)
            .Select(d => new
            {
                d.Id,
                d.TeamId,
                d.RoundId,
                RoundName = d.Round.Name,
                d.Round.MilestoneType,
                d.Round.OutcomeMode,
                ProjectCode = d.Team.ProjectCode,
                FrameworkCode = d.Framework.Code,
                d.FrameworkVersion,
                d.FinalOutcome,
                d.EffectiveOutcome,
                d.OutcomeNote,
                d.RevisionDueAt,
                d.FollowUpResult,
                d.PublishedAt,
            })
            .ToListAsync(cancellationToken);

        if (decisions.Count == 0) return [];

        var decisionIds = decisions.Select(d => d.Id).ToList();
        var roundIds = decisions.Select(d => d.RoundId).Distinct().ToList();
        var teamIds = decisions.Select(d => d.TeamId).Distinct().ToList();

        // Chỉ kết luận CỦA CHÍNH NGƯỜI GỌI — `StudentId == userId`. Đây là mệnh đề ép
        // "not other students'" của FR-RPT-03.
        var myOutcomes = await db.DecisionStudentOutcomes
            .AsNoTracking()
            .Where(o => decisionIds.Contains(o.DecisionId) && o.StudentId == userId)
            .Select(o => new
            {
                o.DecisionId,
                o.FinalOutcome,
                o.EffectiveOutcome,
                o.OutcomeNote,
                o.ReasonClaimCodes,
                o.TotalScore,
                o.ScoreFormulaVersion,
            })
            .ToListAsync(cancellationToken);

        // Nhận định: mức nhóm (`StudentId == null`) HOẶC mức cá nhân của chính người gọi.
        var claimResults = await db.ClaimResults
            .AsNoTracking()
            .Where(c => teamIds.Contains(c.TeamId) && roundIds.Contains(c.RoundId))
            .Where(c => c.StudentId == null || c.StudentId == userId)
            .Select(c => new
            {
                c.TeamId,
                c.RoundId,
                ClaimCode = c.ClaimDefinition.Code,
                ClaimName = c.ClaimDefinition.Title,
                c.Verdict,
                c.Ceiling,
                c.InsufficientEvidence,
                c.StudentId,
                c.ClaimDefinition.SortOrder,
            })
            .ToListAsync(cancellationToken);

        var actionItems = await db.ActionItems
            .AsNoTracking()
            .Where(a => decisionIds.Contains(a.DecisionId))
            .OrderBy(a => a.SortOrder)
            .Select(a => new
            {
                a.DecisionId,
                a.Id,
                a.Code,
                a.Priority,
                a.Title,
                a.Description,
                a.DueAt,
                a.Status,
                a.VerificationNote,
            })
            .ToListAsync(cancellationToken);

        // Điểm thành phần: của chính người gọi, HOẶC mức nhóm (`StudentId == null`) vì một thành
        // phần `ScoreScope = Team` được chấm một lần cho cả nhóm và vẫn vào điểm của từng người.
        var scoreAggregates = await db.DefenseScoreAggregates
            .AsNoTracking()
            .Where(s => decisionIds.Contains(s.DecisionId))
            .Where(s => s.StudentId == null || s.StudentId == userId)
            .OrderBy(s => s.ScoreComponent.DisplayOrder)
            .Select(s => new
            {
                s.DecisionId,
                Code = s.ScoreComponent.Code,
                Name = s.ScoreComponent.Name,
                s.ScoreComponent.MaxScore,
                s.ScoreComponent.WeightPercent,
                s.ScoreComponent.PassFloor,
                s.AverageScore,
            })
            .ToListAsync(cancellationToken);

        return decisions
            .Select(d =>
            {
                var mine = myOutcomes.FirstOrDefault(o => o.DecisionId == d.Id);

                var components = scoreAggregates
                    .Where(s => s.DecisionId == d.Id)
                    .Select(s => new MyScoreComponentDto
                    {
                        Code = s.Code,
                        Name = s.Name,
                        MaxScore = s.MaxScore,
                        WeightPercent = s.WeightPercent,
                        AverageScore = s.AverageScore,
                        PassFloor = s.PassFloor,
                        BelowFloor = s.PassFloor is { } floor && s.AverageScore < floor,
                    })
                    .ToList();

                return new MyResultDto
                {
                    RoundId = d.RoundId,
                    RoundName = d.RoundName,
                    MilestoneType = d.MilestoneType,
                    OutcomeMode = d.OutcomeMode,
                    TeamId = d.TeamId,
                    ProjectCode = d.ProjectCode,
                    FrameworkCode = d.FrameworkCode,
                    FrameworkVersion = d.FrameworkVersion,
                    TeamOutcome = d.EffectiveOutcome ?? d.FinalOutcome,
                    TeamOutcomeNote = d.OutcomeNote,
                    MyOutcome = mine is null
                        ? null
                        : new MyStudentOutcomeDto
                        {
                            Outcome = mine.FinalOutcome,
                            EffectiveOutcome = mine.EffectiveOutcome,
                            OutcomeNote = mine.OutcomeNote,
                            ReasonClaimCodes = SplitCodes(mine.ReasonClaimCodes),
                        },
                    RevisionDueAt = d.RevisionDueAt,
                    FollowUpResult = d.FollowUpResult,
                    PublishedAt = d.PublishedAt!.Value,
                    ClaimResults = claimResults
                        .Where(c => c.TeamId == d.TeamId && c.RoundId == d.RoundId)
                        .OrderBy(c => c.SortOrder)
                        .Select(c => new MyClaimResultDto
                        {
                            ClaimCode = c.ClaimCode,
                            ClaimName = c.ClaimName,
                            Verdict = c.Verdict,
                            Ceiling = c.Ceiling,
                            InsufficientEvidence = c.InsufficientEvidence,
                            IsPersonal = c.StudentId is not null,
                        })
                        .ToList(),
                    ActionItems = actionItems
                        .Where(a => a.DecisionId == d.Id)
                        .Select(a => new MyActionItemDto
                        {
                            Id = a.Id,
                            Code = a.Code,
                            Priority = a.Priority,
                            Title = a.Title,
                            Description = a.Description,
                            DueAt = a.DueAt ?? d.RevisionDueAt,
                            Status = a.Status,
                            VerificationNote = a.VerificationNote,
                        })
                        .ToList(),
                    ScoreComponents = components,
                    MyTotalScore = mine?.TotalScore,
                    ScoreFormulaVersion = mine?.ScoreFormulaVersion,
                };
            })
            .ToList();
    }

    /// <summary>
    /// Tách <c>ReasonClaimCodes</c> — cột lưu danh sách mã cách nhau bởi dấu phẩy.
    /// </summary>
    private static IReadOnlyList<string> SplitCodes(string? codes) =>
        string.IsNullOrWhiteSpace(codes)
            ? []
            : codes.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
}
