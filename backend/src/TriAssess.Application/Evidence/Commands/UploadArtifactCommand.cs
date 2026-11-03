using System.Data;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Common.Errors;
using TriAssess.Application.Evidence.Common;
using TriAssess.Domain.Evidence;

namespace TriAssess.Application.Evidence.Commands;

/// <summary>
/// FR-EVD-01 · Leader tải một tài liệu lên với MỘT tag; hệ thống tự gán số phiên bản —
/// <c>docs/api/evd.md</c>.
/// </summary>
/// <remarks>
/// <para>
/// <b>Một tag mỗi lần</b> (BR-17): endpoint không nhận nhiều file. Lý do là số phiên bản — nó được
/// gán theo từng tag, nên gửi năm file một lượt sẽ cần năm lần khoá dòng trong một request và một
/// lỗi ở file thứ ba để lại hai file đã lưu mà nhóm không biết.
/// </para>
/// <para>
/// Hoặc <paramref name="Content"/> hoặc <paramref name="ExternalUrl"/>: phần lớn tài liệu là file,
/// nhưng video demo là một liên kết — bắt nhóm tải một video 500 MB lên là vô ích và vượt trần
/// 50 MB của NFR-07.
/// </para>
/// </remarks>
/// <param name="RoundId">Mốc.</param>
/// <param name="TeamId">Nhóm; người gọi phải là leader của chính nhóm này (BR-05).</param>
/// <param name="ArtifactTypeCode">Tag; phải đang <c>IsActive</c>.</param>
/// <param name="FileName">Tên gốc — quyết định phần mở rộng, và được lưu để đối chiếu.</param>
/// <param name="Content">Nội dung file; <c>null</c> khi khai bằng liên kết ngoài.</param>
/// <param name="ExternalUrl">Liên kết ngoài; <c>null</c> khi tải file lên.</param>
/// <param name="ChangeNote">Nhóm giải thích bản này khác bản trước ở đâu.</param>
public sealed record UploadArtifactCommand(
    int RoundId,
    int TeamId,
    string ArtifactTypeCode,
    string? FileName,
    Stream? Content,
    string? ExternalUrl,
    string? ChangeNote) : IRequest<SubmissionArtifactDto>;

internal sealed class UploadArtifactCommandValidator : AbstractValidator<UploadArtifactCommand>
{
    public UploadArtifactCommandValidator()
    {
        RuleFor(x => x.ArtifactTypeCode)
            .NotEmpty().WithMessage("Thiếu tag tài liệu.")
            .MaximumLength(20).WithMessage("Mã tag tối đa 20 ký tự.");

        RuleFor(x => x.FileName)
            .MaximumLength(255).WithMessage("Tên file tối đa 255 ký tự.");

        RuleFor(x => x.ExternalUrl)
            .MaximumLength(500).WithMessage("Liên kết tối đa 500 ký tự.");

        RuleFor(x => x.ChangeNote)
            .MaximumLength(500).WithMessage("Ghi chú thay đổi tối đa 500 ký tự.");

        RuleFor(x => x.ExternalUrl)
            .Must(url => Uri.TryCreate(url, UriKind.Absolute, out var uri)
                && uri.Scheme is "http" or "https")
            .When(x => !string.IsNullOrWhiteSpace(x.ExternalUrl))
            .WithMessage("`externalUrl` phải là một URL http hoặc https.");
    }
}

/// <summary>
/// FR-EVD-01 · Lưu file vào kho, tính SHA-256, rồi thêm một phiên bản mới của tag dưới khoá dòng.
/// </summary>
/// <remarks>
/// <para>Quy tắc: BR-05 (chỉ leader) · BR-17 (một tag mỗi lần, version = max + 1 dưới khoá dòng) ·
/// BR-18 (trước <c>LockAt</c>) · BR-19 (đã niêm phong là chỉ đọc) · NFR-07 (loại, cỡ, chữ ký file) ·
/// NFR-12 (SHA-256).
/// Lỗi: VALIDATION_FAILED · ARTIFACT_CONTENT_REQUIRED · ARTIFACT_TYPE_INACTIVE_FOR_UPLOAD ·
/// ARTIFACT_SIGNATURE_MISMATCH · UNSUPPORTED_MEDIA_TYPE · PAYLOAD_TOO_LARGE ·
/// SUBMISSION_NOT_DRAFT · SUBMISSION_SEALED · SUBMISSION_LOCK_PASSED ·
/// SUBMISSION_WINDOW_NOT_OPEN · NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT.</para>
/// <para>
/// <b>Thứ tự ba bước là có lý do.</b> Mọi phép kiểm chạy TRƯỚC khi file được ghi vào kho; nếu đảo
/// lại thì một request bị từ chối vẫn để lại một file mồ côi trên đĩa mà không bản ghi nào trỏ tới.
/// </para>
/// <para>
/// <b>Số phiên bản lấy trong transaction <c>Serializable</c>.</b> "max + 1" là phép <i>kiểm rồi
/// ghi</i> kinh điển: hai lần tải lên song song cùng một tag đều đọc max = 2 và cùng ghi version 3.
/// Unique index <c>(SubmissionId, ArtifactTypeCode, Version)</c> là lưới an toàn thứ hai — nó
/// biến tình huống đó thành <c>409</c> thay vì hai dòng trùng (CLAUDE.md §2.5).
/// </para>
/// </remarks>
public sealed class UploadArtifactCommandHandler(
    IApplicationDbContext db,
    EvidenceAccess access,
    SubmissionWriteGuard writeGuard,
    SubmissionReader reader,
    IArtifactStore artifactStore,
    IDateTimeProvider clock)
    : IRequestHandler<UploadArtifactCommand, SubmissionArtifactDto>
{
    public async Task<SubmissionArtifactDto> Handle(
        UploadArtifactCommand request,
        CancellationToken cancellationToken)
    {
        var studentId = await access.EnsureTeamLeaderAsync(request.TeamId, cancellationToken);

        var submission = await RequireSubmissionAsync(request, cancellationToken);
        writeGuard.EnsureAcceptsUploads(submission);

        await EnsureArtifactTypeSelectableAsync(request.ArtifactTypeCode, cancellationToken);

        var isExternal = !string.IsNullOrWhiteSpace(request.ExternalUrl);

        if (!isExternal && request.Content is null) throw EvidenceErrors.ArtifactContentRequired();

        StoredArtifact? stored = null;
        string? contentType = null;

        if (!isExternal)
        {
            var extension = Path.GetExtension(request.FileName ?? string.Empty).ToLowerInvariant();

            if (!ArtifactFileRules.IsAllowedExtension(extension))
            {
                throw EvidenceErrors.ArtifactExtensionNotAllowed(extension);
            }

            await EnsureSignatureMatchesAsync(request.Content!, extension, cancellationToken);

            if (request.Content!.CanSeek && request.Content.Length > ArtifactFileRules.MaxFileBytes)
            {
                throw EvidenceErrors.ArtifactTooLarge();
            }

            stored = await artifactStore.SaveAsync(request.Content, extension, cancellationToken);

            // Stream không tua lại được thì trần dung lượng chỉ biết SAU khi ghi. Kiểm lại ở đây
            // và để file mồ côi lại là đánh đổi chấp nhận được so với việc không ép được NFR-07.
            if (stored.SizeBytes > ArtifactFileRules.MaxFileBytes) throw EvidenceErrors.ArtifactTooLarge();

            contentType = ArtifactFileRules.ContentTypeFor(extension);
        }

        var artifactId = await db.ExecuteInTransactionAsync(
            async ct =>
            {
                // Đọc LẠI trong lambda: operation có thể chạy lại với change tracker đã xoá sạch
                // (CLAUDE.md bẫy #9).
                var nextVersion = 1 + await db.SubmissionArtifacts
                    .Where(a => a.SubmissionId == submission.Id
                        && a.ArtifactTypeCode == request.ArtifactTypeCode)
                    .Select(a => (int?)a.Version)
                    .MaxAsync(ct) ?? 1;

                var artifact = new SubmissionArtifact
                {
                    SubmissionId = submission.Id,
                    ArtifactTypeCode = request.ArtifactTypeCode,
                    Version = nextVersion,
                    FileName = isExternal ? null : request.FileName,
                    StorageKey = stored?.StorageKey,
                    ExternalUrl = isExternal ? request.ExternalUrl!.Trim() : null,
                    ContentType = contentType,
                    SizeBytes = stored?.SizeBytes,
                    Sha256 = stored?.Sha256,
                    ChangeNote = string.IsNullOrWhiteSpace(request.ChangeNote)
                        ? null
                        : request.ChangeNote.Trim(),
                    UploadedByStudentId = studentId,
                    CreatedAt = clock.UtcNow,
                };

                db.SubmissionArtifacts.Add(artifact);
                await db.SaveChangesAsync(ct);

                return artifact.Id;
            },
            IsolationLevel.Serializable,
            cancellationToken);

        var header = await db.Submissions
            .AsNoTracking()
            .Where(s => s.Id == submission.Id)
            .Select(s => new { ProjectCode = s.Team.ProjectCode, s.Round.MilestoneType })
            .FirstAsync(cancellationToken);

        var artifacts = await reader.LoadArtifactsAsync(
            submission, header.ProjectCode, header.MilestoneType, cancellationToken);

        return artifacts.First(a => a.Id == artifactId);
    }

    /// <summary>
    /// Bộ minh chứng của nhóm ở mốc đó. Chưa có nghĩa là lịch chưa được công bố — và thông điệp
    /// phải nói đúng điều đó thay vì "không tìm thấy".
    /// </summary>
    private async Task<Domain.Evidence.Submission> RequireSubmissionAsync(
        UploadArtifactCommand request,
        CancellationToken cancellationToken)
    {
        var submission = await db.Submissions.FirstOrDefaultAsync(
            s => s.RoundId == request.RoundId && s.TeamId == request.TeamId, cancellationToken);

        if (submission is not null) return submission;

        var roundStatus = await db.AssessmentRounds
            .Where(r => r.Id == request.RoundId)
            .Select(r => r.Status)
            .FirstOrDefaultAsync(cancellationToken)
            ?? throw new NotFoundException("mốc đánh giá", request.RoundId);

        throw EvidenceErrors.SubmissionWindowNotOpen(roundStatus);
    }

    private async Task EnsureArtifactTypeSelectableAsync(
        string code,
        CancellationToken cancellationToken)
    {
        var isActive = await db.ArtifactTypes
            .Where(t => t.Code == code)
            .Select(t => (bool?)t.IsActive)
            .FirstOrDefaultAsync(cancellationToken)
            ?? throw new NotFoundException("tag tài liệu", code);

        if (!isActive) throw EvidenceErrors.ArtifactTypeInactive(code);
    }

    /// <summary>
    /// Đọc vài trăm byte đầu và so với CHỮ KÝ của phần mở rộng (NFR-07).
    /// </summary>
    /// <remarks>
    /// Chỉ chạy được khi stream tua lại được. Stream của <c>multipart</c> trong ASP.NET Core đã
    /// được buffer nên nó tua lại được; với một stream không tua được thì phép kiểm bị BỎ QUA chứ
    /// không làm request đổ — và đó là đánh đổi có chủ ý: chặn file đổi tên là mục tiêu, nhưng từ
    /// chối mọi upload chỉ vì không đọc trước được là tệ hơn.
    /// </remarks>
    private static async Task EnsureSignatureMatchesAsync(
        Stream content,
        string extension,
        CancellationToken cancellationToken)
    {
        if (!content.CanSeek) return;

        var buffer = new byte[ArtifactFileRules.SignatureProbeBytes];
        content.Position = 0;

        var read = await content.ReadAsync(buffer, cancellationToken);
        content.Position = 0;

        if (read == 0) throw EvidenceErrors.ArtifactContentRequired();

        if (!ArtifactFileRules.SignatureMatches(extension, buffer.AsSpan(0, read)))
        {
            throw EvidenceErrors.ArtifactSignatureMismatch(extension);
        }
    }
}
