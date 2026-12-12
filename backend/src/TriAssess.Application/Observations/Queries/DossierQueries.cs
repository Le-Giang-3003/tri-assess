using MediatR;
using Microsoft.EntityFrameworkCore;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Common.Errors;
using TriAssess.Application.Observations.Common;
using TriAssess.Domain.Scheduling;

namespace TriAssess.Application.Observations.Queries;

/// <summary>
/// FR-OBS-08 · Hồ sơ minh chứng của một bộ đã niêm phong — <c>docs/api/obs.md</c>.
/// </summary>
/// <remarks>
/// Hội đồng đọc nó TRƯỚC buổi để chuẩn bị. Phần Industry bị che tới khi họ khoá đánh giá ban đầu
/// (BR-31); GVHD, nhóm và PM thấy đầy đủ.
/// </remarks>
public sealed record GetEvidenceDossierQuery(int SubmissionId) : IRequest<EvidenceDossierDto>;

/// <summary>
/// FR-OBS-08 · Kiểm quyền đọc, xác định người đọc có phải hội đồng chưa khoá hay không, rồi dựng
/// hồ sơ.
/// </summary>
/// <remarks>
/// <para>Quy tắc: BR-19 · BR-31 · BR-39 · NFR-05 · NFR-14 (từ hồ sơ truy được về người ghi).
/// Lỗi: DOSSIER_NOT_AVAILABLE · NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT.</para>
/// <para>
/// <b>Che phần Industry KHÔNG phải là từ chối request.</b> Khác ba endpoint của ANL — nơi hội đồng
/// nhận <c>403 FORBIDDEN_BEFORE_JUDGMENT_LOCK</c> — ở đây họ vẫn nhận hồ sơ, chỉ thiếu phần
/// Industry. Lý do: hồ sơ là thứ họ PHẢI đọc để chuẩn bị buổi, và chặn cả hồ sơ vì một phần của nó
/// sẽ làm họ không chuẩn bị được gì.
/// </para>
/// </remarks>
public sealed class GetEvidenceDossierQueryHandler(
    IApplicationDbContext db,
    ObservationAccess access,
    EvidenceDossierBuilder builder)
    : IRequestHandler<GetEvidenceDossierQuery, EvidenceDossierDto>
{
    public async Task<EvidenceDossierDto> Handle(
        GetEvidenceDossierQuery request,
        CancellationToken cancellationToken)
    {
        var submission = await db.Submissions
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.Id == request.SubmissionId, cancellationToken)
            ?? throw new NotFoundException("bộ minh chứng", request.SubmissionId);

        await access.EnsureCanReadTeamRecordsAsync(
            submission.TeamId, submission.RoundId, cancellationToken);

        var isMasked = await IsIndustryMaskedAsync(
            submission.TeamId, submission.RoundId, cancellationToken);

        return await builder.BuildAsync(submission, isMasked, cancellationToken);
    }

    /// <summary>
    /// Người đọc có phải thành viên hội đồng của một lượt CHƯA khoá đánh giá không (BR-31).
    /// </summary>
    /// <remarks>
    /// Tra theo mốc chứ không theo một lượt cụ thể, vì hồ sơ gắn với bộ minh chứng chứ không gắn
    /// với lượt. Người gọi không ở hội đồng nào của nhóm thì không bị che — họ là GVHD, PM hoặc
    /// chính nhóm, và cả ba đều được xem đầy đủ.
    /// </remarks>
    private async Task<bool> IsIndustryMaskedAsync(
        int teamId,
        int roundId,
        CancellationToken cancellationToken)
    {
        var sessions = await db.ReviewSessions
            .AsNoTracking()
            .Where(s => s.TeamId == teamId
                && s.RoundId == roundId
                && s.Status != ReviewSessionStatuses.Cancelled)
            .Select(s => new { s.Id, s.JudgmentLockedAt })
            .ToListAsync(cancellationToken);

        foreach (var session in sessions)
        {
            var role = await access.FindCouncilRoleAsync(session.Id, cancellationToken);

            if (role is null) continue;

            // Ở hội đồng của lượt này: che khi lượt đó chưa khoá đánh giá.
            return session.JudgmentLockedAt is null;
        }

        return false;
    }
}

/// <summary>
/// FR-OBS-09 · Điều kiện cá nhân <c>A3</c>, <c>S1</c>, <c>S2</c> của một nhóm ở một mốc —
/// <c>docs/api/obs.md</c>.
/// </summary>
/// <remarks>
/// <b>Kết quả là CẢNH BÁO, không phải phán định</b> (BR-39): sinh viên không đạt vẫn dự Hội đồng
/// 1.1, nơi điều kiện được xét chính thức. Mỗi điều kiện có ba kết quả — đạt, không đạt, và
/// <c>null</c> khi chưa đủ dữ liệu — nên đừng hiển thị <c>null</c> thành "không đạt".
/// </remarks>
public sealed record GetIndividualEligibilityQuery(int RoundId, int TeamId)
    : IRequest<IReadOnlyList<IndividualEligibilityDto>>;

/// <summary>FR-OBS-09 · Tính ba điều kiện cá nhân cho mọi thành viên nhóm.</summary>
/// <remarks>
/// Quy tắc: BR-35 · BR-36 · BR-37 · BR-39 · NFR-05 · NFR-21 (ngưỡng từ khung).
/// Lỗi: NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT.
/// </remarks>
public sealed class GetIndividualEligibilityQueryHandler(
    ObservationAccess access,
    IndividualEligibilityCalculator calculator)
    : IRequestHandler<GetIndividualEligibilityQuery, IReadOnlyList<IndividualEligibilityDto>>
{
    public async Task<IReadOnlyList<IndividualEligibilityDto>> Handle(
        GetIndividualEligibilityQuery request,
        CancellationToken cancellationToken)
    {
        await access.RequireRoundAsync(request.RoundId, cancellationToken);

        await access.EnsureCanReadTeamRecordsAsync(
            request.TeamId, request.RoundId, cancellationToken);

        return await calculator.CalculateAsync(request.TeamId, request.RoundId, cancellationToken);
    }
}
