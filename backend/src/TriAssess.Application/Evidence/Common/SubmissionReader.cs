using Microsoft.EntityFrameworkCore;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Domain.Evidence;

namespace TriAssess.Application.Evidence.Common;

/// <summary>
/// Dựng <see cref="SubmissionDto"/> — dùng CHUNG bởi query đọc và bởi ba command ghi, vì cả bốn
/// trả về cùng hình dạng và handler không được gọi handler khác (CLAUDE.md §2.1).
/// </summary>
/// <remarks>
/// <para>
/// Hai phép tính sống ở đây chứ không ở DTO, vì cả hai cần dữ liệu từ nhiều bảng:
/// </para>
/// <list type="bullet">
/// <item><b>Tag bắt buộc còn thiếu</b> — so <c>RoundRequiredArtifactTypes</c> với các tag đã nộp
/// (FR-EVD-04 [v1.1], FR-EVD-05 [v1.1]).</item>
/// <item><b>Nhãn Latest và Final</b> — <i>Latest</i> là bản mới nhất của tag ngay lúc này,
/// <i>Final</i> là bản sẽ được chấm. Trước niêm phong hai nhãn trùng nhau; sau niêm phong,
/// <c>Final</c> đóng băng ở bản mới nhất tại <c>SealedAt</c> (BR-19) — và đó chính là thông tin
/// hội đồng cần.</item>
/// </list>
/// </remarks>
public sealed class SubmissionReader(IApplicationDbContext db, SubmissionWriteGuard writeGuard)
{
    public async Task<SubmissionDto> ReadAsync(int submissionId, CancellationToken cancellationToken)
    {
        var submission = await db.Submissions
            .AsNoTracking()
            .FirstAsync(s => s.Id == submissionId, cancellationToken);

        return await ReadAsync(submission, cancellationToken);
    }

    public async Task<SubmissionDto> ReadAsync(Submission submission, CancellationToken cancellationToken)
    {
        var header = await db.Submissions
            .AsNoTracking()
            .Where(s => s.Id == submission.Id)
            .Select(s => new
            {
                ProjectCode = s.Team.ProjectCode,
                RoundName = s.Round.Name,
                s.Round.MilestoneType,
            })
            .FirstAsync(cancellationToken);

        var requiredTags = await db.RoundRequiredArtifactTypes
            .Where(r => r.RoundId == submission.RoundId)
            .OrderBy(r => r.ArtifactTypeCode)
            .Select(r => r.ArtifactTypeCode)
            .ToListAsync(cancellationToken);

        var artifacts = await LoadArtifactsAsync(
            submission, header.ProjectCode, header.MilestoneType, cancellationToken);

        var submittedTags = artifacts.Select(a => a.ArtifactTypeCode).ToHashSet();

        return new SubmissionDto
        {
            Id = submission.Id,
            TeamId = submission.TeamId,
            ProjectCode = header.ProjectCode,
            RoundId = submission.RoundId,
            RoundName = header.RoundName,
            MilestoneType = header.MilestoneType,
            Status = submission.Status,
            LockAt = submission.LockAt,
            CanUpload = writeGuard.AcceptsUploads(submission),
            FinalizedAt = submission.FinalizedAt,
            FinalizedByStudentId = submission.FinalizedByStudentId,
            SealedAt = submission.SealedAt,
            IsAutoFinalized = submission.IsAutoFinalized,
            IsIncomplete = submission.IsIncomplete,
            CommitSha = submission.CommitSha,
            Note = submission.Note,
            RowVersion = submission.RowVersion,
            RequiredTags = requiredTags,
            MissingRequiredTags = requiredTags.Where(t => !submittedTags.Contains(t)).ToList(),
            Artifacts = artifacts,
        };
    }

    /// <summary>
    /// Các phiên bản tài liệu của một bộ, kèm hai nhãn Latest / Final.
    /// </summary>
    /// <param name="artifactTypeCode">Lọc theo tag; <c>null</c> = mọi tag.</param>
    public async Task<IReadOnlyList<SubmissionArtifactDto>> LoadArtifactsAsync(
        Submission submission,
        string projectCode,
        string milestoneType,
        CancellationToken cancellationToken,
        string? artifactTypeCode = null)
    {
        var rows = await db.SubmissionArtifacts
            .AsNoTracking()
            .Where(a => a.SubmissionId == submission.Id)
            .Where(a => artifactTypeCode == null || a.ArtifactTypeCode == artifactTypeCode)
            .Select(a => new
            {
                a.Id,
                a.ArtifactTypeCode,
                ArtifactTypeName = a.ArtifactType.Name,
                a.Version,
                a.FileName,
                a.StorageKey,
                a.ExternalUrl,
                a.ContentType,
                a.SizeBytes,
                a.Sha256,
                a.ChangeNote,
                a.UploadedByStudentId,
                UploadedByFullName = a.UploadedByStudent.User.FullName,
                a.CreatedAt,
            })
            .ToListAsync(cancellationToken);

        // Nhãn Latest tính trên TOÀN BỘ tag, không trên tập đã lọc: lọc theo tag rồi mới tính sẽ
        // làm mọi bản trong kết quả đều thành "latest".
        var latestVersionByTag = await db.SubmissionArtifacts
            .AsNoTracking()
            .Where(a => a.SubmissionId == submission.Id)
            .GroupBy(a => a.ArtifactTypeCode)
            .Select(g => new { Tag = g.Key, MaxVersion = g.Max(a => a.Version) })
            .ToDictionaryAsync(x => x.Tag, x => x.MaxVersion, cancellationToken);

        // Bản được CHẤM: mới nhất tại thời điểm niêm phong (BR-19). Chưa niêm phong thì nó trùng
        // với Latest, nên frontend không phải xử lý hai trường hợp.
        var finalVersionByTag = submission.SealedAt is { } sealedAt
            ? await db.SubmissionArtifacts
                .AsNoTracking()
                .Where(a => a.SubmissionId == submission.Id && a.CreatedAt <= sealedAt)
                .GroupBy(a => a.ArtifactTypeCode)
                .Select(g => new { Tag = g.Key, MaxVersion = g.Max(a => a.Version) })
                .ToDictionaryAsync(x => x.Tag, x => x.MaxVersion, cancellationToken)
            : latestVersionByTag;

        return rows
            // Không lọc tag: mới nhất trước. Lọc theo tag: phiên bản cao nhất trước (FR-EVD-02).
            .OrderBy(a => artifactTypeCode is null ? 0 : 1)
            .ThenByDescending(a => artifactTypeCode is null ? a.CreatedAt : DateTime.MinValue)
            .ThenBy(a => a.ArtifactTypeCode)
            .ThenByDescending(a => a.Version)
            .Select(a => new SubmissionArtifactDto
            {
                Id = a.Id,
                ArtifactTypeCode = a.ArtifactTypeCode,
                ArtifactTypeName = a.ArtifactTypeName,
                Version = a.Version,
                FileName = a.FileName,
                DownloadFileName = ArtifactDownloadName.For(
                    projectCode, milestoneType, a.ArtifactTypeCode, a.Version, a.FileName),
                ExternalUrl = a.ExternalUrl,
                ContentType = a.ContentType,
                SizeBytes = a.SizeBytes,
                Sha256 = a.Sha256,
                ChangeNote = a.ChangeNote,
                UploadedByStudentId = a.UploadedByStudentId,
                UploadedByFullName = a.UploadedByFullName,
                CreatedAt = a.CreatedAt,
                IsLatestOfTag = latestVersionByTag.GetValueOrDefault(a.ArtifactTypeCode) == a.Version,
                IsFinal = finalVersionByTag.GetValueOrDefault(a.ArtifactTypeCode) == a.Version,
                HasFile = a.StorageKey is not null,
            })
            .ToList();
    }
}
