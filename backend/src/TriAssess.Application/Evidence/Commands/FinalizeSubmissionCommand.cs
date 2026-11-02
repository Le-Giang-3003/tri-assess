using MediatR;
using Microsoft.EntityFrameworkCore;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Common.Errors;
using TriAssess.Application.Evidence.Common;
using TriAssess.Domain.Evidence;

namespace TriAssess.Application.Evidence.Commands;

/// <summary>
/// FR-EVD-04 · Leader chốt danh sách tài liệu của bộ minh chứng — <c>docs/api/evd.md</c>.
/// </summary>
/// <remarks>
/// <para>
/// <b>Finalize CHỈ khoá tài liệu.</b> Commit được lấy lúc NIÊM PHONG, không lúc này (BR-18) — nếu
/// chụp commit sớm thì minh chứng code và bản demo lệch nhau: nhóm còn đẩy code tới hạn nộp, và
/// hội đồng phải thấy đúng commit mà bản demo chạy trên đó.
/// </para>
/// <para>
/// <b>Thiếu tag bắt buộc KHÔNG chặn finalize</b> (FR-EVD-04 [v1.1]): response trả
/// <c>missingRequiredTags</c> để frontend cảnh báo, và nhóm vẫn chốt được. Lý do là bộ tag bắt
/// buộc của từng mốc còn chưa chốt với GVHD (SRS §5.3 #22) — chặn theo một bộ đoán trước sẽ khoá
/// nhóm khỏi việc nộp.
/// </para>
/// </remarks>
public sealed record FinalizeSubmissionCommand(int SubmissionId) : IRequest<SubmissionDto>;

/// <summary>
/// FR-EVD-04 · Đặt bộ minh chứng sang <c>Finalized</c> và ghi lại ai chốt, lúc nào.
/// </summary>
/// <remarks>
/// <para>Quy tắc: BR-05 (chỉ leader) · BR-18 (trước <c>LockAt</c>, commit lấy sau) · BR-19.
/// Lỗi: SUBMISSION_STATE_CONFLICT · SUBMISSION_SEALED · SUBMISSION_LOCK_PASSED ·
/// SUBMISSION_EMPTY · NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT · CONFLICT.</para>
/// <para>
/// Bộ RỖNG bị từ chối ở đây nhưng KHÔNG bị chặn ở job niêm phong: chốt một bộ không có gì là một
/// thao tác vô nghĩa mà leader nên biết, còn job thì phải xử lý mọi nhóm tại hạn và đánh dấu
/// <c>IsIncomplete</c> thay vì bỏ qua (FR-EVD-05 [v1.1]).
/// </para>
/// </remarks>
public sealed class FinalizeSubmissionCommandHandler(
    IApplicationDbContext db,
    EvidenceAccess access,
    SubmissionWriteGuard writeGuard,
    SubmissionReader reader,
    IDateTimeProvider clock)
    : IRequestHandler<FinalizeSubmissionCommand, SubmissionDto>
{
    public async Task<SubmissionDto> Handle(
        FinalizeSubmissionCommand request,
        CancellationToken cancellationToken)
    {
        var submission = await access.RequireSubmissionAsync(request.SubmissionId, cancellationToken);
        var studentId = await access.EnsureTeamLeaderAsync(submission.TeamId, cancellationToken);

        writeGuard.EnsureCanFinalize(submission);

        var artifactCount = await db.SubmissionArtifacts
            .CountAsync(a => a.SubmissionId == submission.Id, cancellationToken);

        if (artifactCount == 0) throw EvidenceErrors.SubmissionEmpty();

        submission.Status = SubmissionStatuses.Finalized;
        submission.FinalizedAt = clock.UtcNow;
        submission.FinalizedByStudentId = studentId;

        await db.SaveChangesAsync(cancellationToken);

        return await reader.ReadAsync(submission, cancellationToken);
    }
}

/// <summary>
/// FR-EVD-08 · Leader huỷ finalize để tiếp tục tải tài liệu — <c>docs/api/evd.md</c>.
/// </summary>
/// <remarks>
/// Chỉ được khi đang <c>Finalized</c> và TRƯỚC <c>LockAt</c>. Sau hạn thì bộ đang chờ niêm phong,
/// và mở lại nó là cho nhóm đổi tài liệu sau hạn — đúng thứ BR-18 tồn tại để ngăn.
/// </remarks>
public sealed record UnfinalizeSubmissionCommand(int SubmissionId) : IRequest<SubmissionDto>;

/// <summary>FR-EVD-08 · Đưa bộ minh chứng về <c>Draft</c> và xoá dấu finalize.</summary>
/// <remarks>
/// <para>Quy tắc: BR-05 · BR-18 · BR-19 · NFR-13 (interceptor ghi <c>AuditLogs</c>).
/// Lỗi: SUBMISSION_STATE_CONFLICT · SUBMISSION_SEALED · SUBMISSION_LOCK_PASSED · NOT_FOUND ·
/// FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT · CONFLICT.</para>
/// <para>
/// <c>FinalizedAt</c> và <c>FinalizedByStudentId</c> bị XOÁ, không giữ lại: cột đó mang nghĩa
/// *"lần finalize còn hiệu lực"* (Database Design §7.2), và lịch sử của các lần chốt trước nằm ở
/// <c>AuditLogs</c> — nơi đúng của nó.
/// </para>
/// </remarks>
public sealed class UnfinalizeSubmissionCommandHandler(
    IApplicationDbContext db,
    EvidenceAccess access,
    SubmissionWriteGuard writeGuard,
    SubmissionReader reader)
    : IRequestHandler<UnfinalizeSubmissionCommand, SubmissionDto>
{
    public async Task<SubmissionDto> Handle(
        UnfinalizeSubmissionCommand request,
        CancellationToken cancellationToken)
    {
        var submission = await access.RequireSubmissionAsync(request.SubmissionId, cancellationToken);
        await access.EnsureTeamLeaderAsync(submission.TeamId, cancellationToken);

        writeGuard.EnsureCanUnfinalize(submission);

        submission.Status = SubmissionStatuses.Draft;
        submission.FinalizedAt = null;
        submission.FinalizedByStudentId = null;

        await db.SaveChangesAsync(cancellationToken);

        return await reader.ReadAsync(submission, cancellationToken);
    }
}
