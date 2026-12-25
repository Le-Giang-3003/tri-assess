using MediatR;
using Microsoft.EntityFrameworkCore;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Common.Errors;
using TriAssess.Application.Observations.Common;
using TriAssess.Application.Triangulation.Common;
using TriAssess.Domain.Framework;
using TriAssess.Domain.Observations;
using TriAssess.Domain.Scheduling;

namespace TriAssess.Application.Observations.Commands;

/// <summary>
/// FR-OBS-04 · Hội đồng ghi đánh giá trụ <b>External</b> cho một lượt review —
/// <c>docs/api/obs.md</c>.
/// </summary>
/// <remarks>
/// <para>
/// <b>Đây là trụ mà cả mô hình blind-then-reveal được dựng quanh.</b> Hội đồng ghi đánh giá của
/// mình TRƯỚC khi thấy bằng chứng Industry (BR-31); lúc khoá, giá trị của họ được chụp vào
/// <c>initialValue</c>; sau đó bằng chứng Industry mở ra, và mỗi lần họ đổi ý phải kèm ghi chú.
/// Cặp <c>initialValue</c> / <c>value</c> cộng ghi chú chính là dữ liệu của RQ2.
/// </para>
/// <para>
/// Vì vậy <b>ghi được cả trước và sau khi khoá</b>, nhưng hai bên khác nhau: trước khi khoá là ghi
/// tự do, sau khi khoá là sửa có điều kiện (<c>JUDGMENT_NOTE_REQUIRED</c>).
/// </para>
/// </remarks>
public sealed record ReplaceExternalJudgmentsCommand(
    int ReviewSessionId,
    IReadOnlyList<ManualJudgmentInput> Claims) : IRequest<ExternalJudgmentSetDto>;

/// <summary>
/// FR-OBS-04 · Kiểm thành viên hội đồng, kiểm lượt đang diễn ra, ghi quan sát External.
/// </summary>
/// <remarks>
/// <para>Quy tắc: BR-07 · BR-31 · NFR-05 (lớp 2 — <c>+council(session)</c>) · NFR-13.
/// Lỗi: REVIEW_SESSION_NOT_IN_PROGRESS · CLAIM_NOT_IN_ROUND_FRAMEWORK · CLAIM_VALUE_INVALID ·
/// CLAIM_STUDENT_SCOPE_MISMATCH · JUDGMENT_NOTE_REQUIRED · NOT_FOUND · FORBIDDEN_ROLE ·
/// FORBIDDEN_ASSIGNMENT.</para>
/// <para>
/// <b>Phải mở buổi trước khi ghi.</b> Một đánh giá ghi vào lượt còn <c>Scheduled</c> là đánh giá
/// không ai biết diễn ra lúc nào, và nó phá mốc thời gian mà <c>initialValue</c> dựa vào. Lượt đã
/// <c>Completed</c> thì càng không — bản ghi của buổi đã đóng là bản cuối cùng (FR-OBS-10).
/// </para>
/// </remarks>
public sealed class ReplaceExternalJudgmentsCommandHandler(
    IApplicationDbContext db,
    ObservationAccess access,
    ClaimSlotReader slotReader,
    ManualJudgmentWriter writer,
    OgaReader ogaReader,
    ClaimResultRecomputeService claimResults)
    : IRequestHandler<ReplaceExternalJudgmentsCommand, ExternalJudgmentSetDto>
{
    public async Task<ExternalJudgmentSetDto> Handle(
        ReplaceExternalJudgmentsCommand request,
        CancellationToken cancellationToken)
    {
        var session = await access.RequireSessionAsync(request.ReviewSessionId, cancellationToken);
        var (userId, _) = await access.EnsureCouncilMemberAsync(session.Id, cancellationToken);

        if (session.Status != ReviewSessionStatuses.InProgress)
        {
            throw ObservationErrors.ReviewSessionNotInProgress(session.Status);
        }

        var claims = await slotReader.ReadManualClaimsAsync(
            session.RoundId, ClaimSourcePillars.External, cancellationToken);

        var students = await ogaReader.ReadStudentsAsync(session.TeamId, cancellationToken);

        await writer.WriteAsync(
            new JudgmentWriteContext(
                session.TeamId, session.RoundId, ClaimSourcePillars.External, session.IsJudgmentLocked),
            claims,
            students.Select(s => s.StudentId).ToList(),
            request.Claims,
            userId,
            cancellationToken);

        await db.SaveChangesAsync(cancellationToken);
        await claimResults.RecomputeTeamAsync(session.TeamId, session.RoundId, cancellationToken);

        return await ExternalJudgmentReader.ReadAsync(
            db, slotReader, ogaReader, session, isCouncilMember: true, cancellationToken);
    }
}

/// <summary>
/// Đọc bộ đánh giá External của một lượt, kèm bằng chứng Industry nếu đã tới lúc (BR-31).
/// </summary>
/// <remarks>
/// <para>
/// <b>Chỗ duy nhất quyết định bằng chứng Industry có được trả hay không.</b> Viết lại phép kiểm
/// này ở nơi khác là mở một đường để hội đồng thấy kết quả công cụ trước khi họ ghi — và khi đó ba
/// nguồn không còn độc lập, nên mọi con số đồng thuận của TRI-2 mất ý nghĩa.
/// </para>
/// <para>
/// <c>industryEvidence</c> là <c>null</c> khi bị che, KHÔNG phải mảng rỗng: rỗng nghĩa là công cụ
/// chưa tìm thấy gì, <c>null</c> nghĩa là chưa tới lúc bạn được xem. Frontend hiện hai thứ đó khác
/// nhau.
/// </para>
/// </remarks>
internal static class ExternalJudgmentReader
{
    public static async Task<ExternalJudgmentSetDto> ReadAsync(
        IApplicationDbContext db,
        ClaimSlotReader slotReader,
        OgaReader ogaReader,
        ReviewSession session,
        bool isCouncilMember,
        CancellationToken cancellationToken)
    {
        var claims = await slotReader.ReadManualClaimsAsync(
            session.RoundId, ClaimSourcePillars.External, cancellationToken);

        var students = await ogaReader.ReadStudentsAsync(session.TeamId, cancellationToken);

        var existing = await db.ClaimObservations
            .AsNoTracking()
            .Where(o => o.TeamId == session.TeamId
                && o.RoundId == session.RoundId
                && o.Source == ClaimSourcePillars.External)
            .ToListAsync(cancellationToken);

        // BR-31 · bằng chứng Industry mở cho hội đồng CHỈ sau khi khoá. Người không ở hội đồng
        // (GVHD, PM) không chịu quy tắc này — trụ Internal của họ đã đóng ở niêm phong (BR-40).
        var isIndustryVisible = !isCouncilMember || session.IsJudgmentLocked;

        return new ExternalJudgmentSetDto
        {
            ReviewSessionId = session.Id,
            RoundId = session.RoundId,
            TeamId = session.TeamId,
            SessionStatus = session.Status,
            JudgmentLockedAt = session.JudgmentLockedAt,
            IsIndustryVisible = isIndustryVisible,

            // initialValue cũng chỉ hiện sau khi khoá: trước đó nó luôn null, nên trả ra không rò
            // rỉ gì — nhưng gắn nó vào cùng một cờ giữ hợp đồng API nhất quán.
            Claims = ClaimSlotReader.BuildSlots(claims, students, existing, isIndustryVisible),
            IndustryEvidence = isIndustryVisible
                ? await ReadIndustryAsync(db, session, cancellationToken)
                : null,
        };
    }

    private static async Task<IReadOnlyList<IndustryObservationDto>> ReadIndustryAsync(
        IApplicationDbContext db,
        ReviewSession session,
        CancellationToken cancellationToken) =>
        await db.ClaimObservations
            .AsNoTracking()
            .Where(o => o.TeamId == session.TeamId
                && o.RoundId == session.RoundId
                && o.Source == ClaimSourcePillars.Industry)
            .OrderBy(o => o.ClaimDefinition.SortOrder)
            .Select(o => new IndustryObservationDto(
                o.ClaimDefinitionId,
                o.ClaimDefinition.Code,
                o.StudentId,
                o.Status,
                o.Value,
                o.ClaimDefinition.ValueType == ClaimValueTypes.Level
                    ? ClaimValueCoding.DecodeLevel(o.Value)
                    : null,
                o.EvidenceRefs,
                o.RecordedAt))
            .ToListAsync(cancellationToken);
}
