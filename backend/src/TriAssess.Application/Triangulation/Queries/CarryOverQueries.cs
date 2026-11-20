using MediatR;
using Microsoft.EntityFrameworkCore;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Common.Errors;
using TriAssess.Application.Triangulation.Common;
using TriAssess.Domain.Academic;
using TriAssess.Domain.Triangulation;

namespace TriAssess.Application.Triangulation.Queries;

/// <summary>
/// Chỗ DUY NHẤT dựng <see cref="CarryOverDto"/> — dùng bởi command chuyển và query đọc (FR-TRI-14).
/// </summary>
/// <remarks>
/// Mỗi dòng mang theo khung của QUYẾT ĐỊNH NGUỒN, không khung của mốc đích: Council 2 không có
/// tiêu chí riêng, nó đọc tiêu chí của mốc nguồn (FR-TRI-14). Một bản chép tay ở chỗ khác sẽ rất
/// dễ lấy khung của mốc đích — và khi đó Council 2 chấm bằng một bộ tiêu chí không ai khai.
/// </remarks>
public sealed class CarryOverReader(IApplicationDbContext db)
{
    /// <summary>Các hạng mục đã chuyển sang một mốc Council 2.</summary>
    /// <param name="targetRoundId">Mốc đích.</param>
    /// <param name="status">Lọc theo trạng thái; <c>null</c> = mọi trạng thái.</param>
    /// <param name="cancellationToken">Token huỷ.</param>
    public async Task<IReadOnlyList<CarryOverDto>> ReadAsync(
        int targetRoundId,
        string? status,
        CancellationToken cancellationToken)
    {
        var query = db.MilestoneCarryOvers
            .AsNoTracking()
            .Where(c => c.TargetRoundId == targetRoundId);

        if (CarryOverStatuses.IsValid(status))
        {
            query = query.Where(c => c.Status == status);
        }

        return await query
            .OrderBy(c => c.Team.ProjectCode)
            .ThenBy(c => c.ItemCode)
            .Select(c => new CarryOverDto
            {
                Id = c.Id,
                TargetRoundId = c.TargetRoundId,
                TeamId = c.TeamId,
                TeamCode = c.Team.ProjectCode,
                StudentId = c.StudentId,
                StudentName = c.Student!.User.FullName,
                ItemKind = c.ItemKind,
                ItemCode = c.ItemCode,
                Reason = c.Reason,
                Status = c.Status,
                SourceDecisionId = c.SourceDecisionId,
                SourceRoundId = c.SourceDecision.RoundId,
                SourceFrameworkId = c.SourceDecision.FrameworkId,
                SourceFrameworkVersion = c.SourceDecision.FrameworkVersion,
                ResolvedByDecisionId = c.ResolvedByDecisionId,
                CreatedByUserId = c.CreatedByUserId,
                CreatedAt = c.CreatedAt,
            })
            .ToListAsync(cancellationToken);
    }
}

/// <summary>
/// FR-TRI-14 · Các hạng mục đã chuyển sang một mốc Council 2 — <c>docs/api/tri.md</c>.
/// </summary>
/// <param name="TargetRoundId">Mốc Council 2.</param>
/// <param name="Status">Lọc theo trạng thái.</param>
public sealed record ListCarryOversQuery(int TargetRoundId, string? Status)
    : IRequest<IReadOnlyList<CarryOverDto>>;

/// <summary>FR-TRI-14 · Đọc danh sách hạng mục đã chuyển.</summary>
/// <remarks>
/// <para>Lỗi: NOT_FOUND · FORBIDDEN_ROLE.</para>
/// <para>
/// Phân quyền là lớp 1 ở controller (<c>ProgramManager</c> hoặc <c>Lecturer</c>): PM quản danh
/// sách, và hội đồng của mốc Council 2 phải đọc được để biết họ đánh giá lại những gì (FR-TRI-14
/// cột Auth: <c>PM</c> ghi, <c>+council(session)</c> đọc).
/// </para>
/// </remarks>
public sealed class ListCarryOversQueryHandler(
    TriangulationAccess access,
    CarryOverReader reader)
    : IRequestHandler<ListCarryOversQuery, IReadOnlyList<CarryOverDto>>
{
    public async Task<IReadOnlyList<CarryOverDto>> Handle(
        ListCarryOversQuery request,
        CancellationToken cancellationToken)
    {
        await access.RequireRoundAsync(request.TargetRoundId, cancellationToken);

        return await reader.ReadAsync(request.TargetRoundId, request.Status, cancellationToken);
    }
}

/// <summary>
/// FR-TRI-14 · Các ứng viên CHƯA chuyển sang Council 2 — <c>docs/api/tri.md</c>.
/// </summary>
/// <remarks>
/// <para>
/// Quét các quyết định ĐÃ CÔNG BỐ của kỳ và tìm hai nguồn hợp lệ: kết luận <c>RetakeDefense2</c> ở
/// Council 1.1, và kết quả <c>RetakeDefense2</c> theo ma trận điểm ở Council 1.2.
/// </para>
/// <para>
/// ⚠ Report 3 §5.4 #7 còn mở về nguồn thứ ba — <i>theo dõi hạn sửa thất bại</i> (BR-30). Mã lý do
/// <c>FailedRevisionFollowUp</c> đã có trong <see cref="CarryOverReasons"/>, nên khi GVHD chốt thì
/// chỉ phần quét ở đây thêm một nhánh; hợp đồng API không đổi.
/// </para>
/// </remarks>
/// <param name="TargetRoundId">Mốc Council 2 sẽ nhận.</param>
/// <param name="Reason">Lọc theo lý do; <c>null</c> = mọi lý do.</param>
public sealed record ListCarryOverCandidatesQuery(int TargetRoundId, string? Reason)
    : IRequest<IReadOnlyList<CarryOverCandidateDto>>;

/// <summary>FR-TRI-14 · Quét các quyết định đã công bố để tìm hạng mục cần làm lại.</summary>
/// <remarks>
/// <para>Quy tắc: NFR-13.
/// Lỗi: ROUND_NOT_SECOND_DEFENSE · NOT_FOUND · FORBIDDEN_ROLE.</para>
/// <para>
/// Chỉ quét quyết định của CÙNG KỲ với mốc đích: một hạng mục của kỳ trước thuộc một chuỗi mốc
/// khác, và chuyển nó sang kỳ này sẽ làm Council 2 chấm bằng tiêu chí của một kỳ đã đóng.
/// </para>
/// </remarks>
public sealed class ListCarryOverCandidatesQueryHandler(
    IApplicationDbContext db,
    TriangulationAccess access)
    : IRequestHandler<ListCarryOverCandidatesQuery, IReadOnlyList<CarryOverCandidateDto>>
{
    public async Task<IReadOnlyList<CarryOverCandidateDto>> Handle(
        ListCarryOverCandidatesQuery request,
        CancellationToken cancellationToken)
    {
        var targetRound = await access.RequireRoundAsync(request.TargetRoundId, cancellationToken);

        if (targetRound.MilestoneType != MilestoneTypes.SecondDefense)
        {
            throw TriangulationErrors.RoundNotSecondDefense(
                targetRound.Id, targetRound.MilestoneType);
        }

        var publishedDecisions = await db.MilestoneDecisions
            .AsNoTracking()
            .Where(d => d.Status == DecisionStatuses.Published
                && d.Round.TermId == targetRound.TermId
                && d.RoundId != targetRound.Id)
            .Select(d => new
            {
                d.Id,
                d.TeamId,
                TeamCode = d.Team.ProjectCode,
                d.RoundId,
                RoundName = d.Round.Name,
                d.Round.OutcomeMode,
                d.EffectiveOutcome,
            })
            .ToListAsync(cancellationToken);

        if (publishedDecisions.Count == 0) return [];

        var decisionIds = publishedDecisions.Select(d => d.Id).ToList();

        var studentOutcomes = await db.DecisionStudentOutcomes
            .AsNoTracking()
            .Where(o => decisionIds.Contains(o.DecisionId))
            .Select(o => new
            {
                o.DecisionId,
                o.StudentId,
                o.Student.User.FullName,
                o.EffectiveOutcome,
                o.ReasonClaimCodes,
            })
            .ToListAsync(cancellationToken);

        var componentsBelowFloor = await ReadComponentsBelowFloorAsync(decisionIds, cancellationToken);

        var transferred = await db.MilestoneCarryOvers
            .AsNoTracking()
            .Where(c => c.TargetRoundId == targetRound.Id)
            .Select(c => new { c.TeamId, c.StudentId, c.ItemCode })
            .ToListAsync(cancellationToken);

        var transferredKeys = transferred
            .Select(c => (c.TeamId, c.StudentId, c.ItemCode))
            .ToHashSet();

        var candidates = new List<CarryOverCandidateDto>();

        foreach (var decision in publishedDecisions)
        {
            // Nguồn 1 · Council 1.1: kết luận RetakeDefense2 của NHÓM. Hạng mục là các nhận định
            // gây ra mức trần đó, đọc từ ReasonClaimCodes đã lưu.
            if (decision.OutcomeMode == OutcomeModes.ClaimCeiling
                && decision.EffectiveOutcome == MilestoneOutcomes.RetakeDefense2)
            {
                var teamClaimCodes = await db.MilestoneDecisions
                    .AsNoTracking()
                    .Where(d => d.Id == decision.Id)
                    .Select(d => d.SuggestedOutcomeClaimCodes)
                    .FirstAsync(cancellationToken);

                foreach (var code in TriangulationMapper.DeserialiseClaimCodes(teamClaimCodes))
                {
                    candidates.Add(new CarryOverCandidateDto
                    {
                        TeamId = decision.TeamId,
                        TeamCode = decision.TeamCode,
                        StudentId = null,
                        StudentName = null,
                        ItemKind = CarryOverItemKinds.Claim,
                        ItemCode = code,
                        Reason = CarryOverReasons.EligibilityRetake,
                        SourceDecisionId = decision.Id,
                        SourceRoundId = decision.RoundId,
                        SourceRoundName = decision.RoundName,
                        AlreadyTransferred = transferredKeys.Contains(
                            (decision.TeamId, null, code)),
                    });
                }
            }

            // Nguồn 2 · Council 1.2: kết quả RetakeDefense2 của TỪNG sinh viên. Hạng mục là các
            // thành phần điểm dưới sàn của chính sinh viên đó.
            if (decision.OutcomeMode == OutcomeModes.ScoreMatrix)
            {
                var failing = studentOutcomes
                    .Where(o => o.DecisionId == decision.Id
                        && o.EffectiveOutcome == MilestoneOutcomes.RetakeDefense2)
                    .ToList();

                foreach (var student in failing)
                {
                    var codes = componentsBelowFloor
                        .Where(c => c.DecisionId == decision.Id
                            && (c.StudentId == student.StudentId || c.StudentId == null))
                        .Select(c => c.Code)
                        .Distinct()
                        .ToList();

                    foreach (var code in codes)
                    {
                        candidates.Add(new CarryOverCandidateDto
                        {
                            TeamId = decision.TeamId,
                            TeamCode = decision.TeamCode,
                            StudentId = student.StudentId,
                            StudentName = student.FullName,
                            ItemKind = CarryOverItemKinds.ScoreComponent,
                            ItemCode = code,
                            Reason = CarryOverReasons.DefenseRetake,
                            SourceDecisionId = decision.Id,
                            SourceRoundId = decision.RoundId,
                            SourceRoundName = decision.RoundName,
                            AlreadyTransferred = transferredKeys.Contains(
                                (decision.TeamId, student.StudentId, code)),
                        });
                    }
                }
            }
        }

        if (CarryOverReasons.IsValid(request.Reason))
        {
            candidates = candidates.Where(c => c.Reason == request.Reason).ToList();
        }

        return candidates
            .OrderBy(c => c.TeamCode, StringComparer.Ordinal)
            .ThenBy(c => c.ItemCode, StringComparer.Ordinal)
            .ToList();
    }

    /// <summary>
    /// Thành phần điểm DƯỚI SÀN của từng sinh viên, đọc từ bảng điểm đã chụp.
    /// </summary>
    /// <remarks>
    /// Đọc từ <c>DefenseScoreAggregates</c> chứ không tính lại từ <c>DefenseScores</c>: hạng mục
    /// mang sang phải khớp với bảng điểm đã phát cho sinh viên, và tính lại sẽ cho một kết quả
    /// khác nếu ai đó sửa điểm sau khi công bố.
    /// </remarks>
    private async Task<IReadOnlyList<BelowFloorComponent>> ReadComponentsBelowFloorAsync(
        IReadOnlyCollection<int> decisionIds,
        CancellationToken cancellationToken)
    {
        var rows = await db.DefenseScoreAggregates
            .AsNoTracking()
            .Where(a => decisionIds.Contains(a.DecisionId)
                && a.ScoreComponent.PassFloor != null)
            .Select(a => new
            {
                a.DecisionId,
                a.StudentId,
                Code = a.ScoreComponent.Code,
                a.AverageScore,
                PassFloor = a.ScoreComponent.PassFloor!.Value,
            })
            .ToListAsync(cancellationToken);

        return rows
            .Where(r => r.AverageScore < r.PassFloor)
            .Select(r => new BelowFloorComponent(r.DecisionId, r.StudentId, r.Code))
            .ToList();
    }
}

/// <summary>Một thành phần điểm dưới sàn trong một quyết định.</summary>
internal sealed record BelowFloorComponent(int DecisionId, int? StudentId, string Code);
