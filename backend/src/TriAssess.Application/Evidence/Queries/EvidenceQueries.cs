using MediatR;
using Microsoft.EntityFrameworkCore;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Common.Errors;
using TriAssess.Application.Evidence.Commands;
using TriAssess.Application.Evidence.Common;

namespace TriAssess.Application.Evidence.Queries;

/// <summary>FR-EVD-06 · Danh mục tag tài liệu.</summary>
/// <param name="IncludeInactive">
/// Mặc định <c>false</c>: màn hình tải lên chỉ chọn được tag đang hoạt động. Màn hình quản lý tag
/// gửi <c>true</c> để thấy cả tag đã tắt và bật lại được.
/// </param>
public sealed record ListArtifactTypesQuery(bool IncludeInactive = false)
    : IRequest<IReadOnlyList<ArtifactTypeDto>>;

/// <summary>FR-EVD-06 · Đọc danh mục tag. Không phân trang — danh mục có trần tự nhiên.</summary>
public sealed class ListArtifactTypesQueryHandler(IApplicationDbContext db)
    : IRequestHandler<ListArtifactTypesQuery, IReadOnlyList<ArtifactTypeDto>>
{
    public async Task<IReadOnlyList<ArtifactTypeDto>> Handle(
        ListArtifactTypesQuery request,
        CancellationToken cancellationToken) =>
        await db.ArtifactTypes
            .AsNoTracking()
            .Where(t => request.IncludeInactive || t.IsActive)
            .OrderBy(t => t.SortOrder)
            .ThenBy(t => t.Code)
            .Select(t => new ArtifactTypeDto
            {
                Code = t.Code,
                Name = t.Name,
                SortOrder = t.SortOrder,
                IsActive = t.IsActive,
            })
            .ToListAsync(cancellationToken);
}

/// <summary>
/// FR-EVD-02 · Bộ minh chứng của một nhóm ở một mốc, kèm mọi phiên bản tài liệu.
/// </summary>
/// <remarks>
/// Trả về CẢ tag bắt buộc còn thiếu (FR-EVD-04 [v1.1]) và, khi đã niêm phong, cờ
/// <c>isIncomplete</c> — hai thứ frontend cần để vẽ checklist và để cảnh báo nhóm.
/// </remarks>
public sealed record GetSubmissionQuery(int RoundId, int TeamId) : IRequest<SubmissionDto>;

/// <summary>
/// FR-EVD-02 · Đọc bộ minh chứng. GVHD thấy bản nháp; thành viên hội đồng CHỈ thấy bộ đã niêm
/// phong (BR-24).
/// </summary>
/// <remarks>Lỗi: NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT.</remarks>
public sealed class GetSubmissionQueryHandler(
    EvidenceAccess access,
    SubmissionReader reader)
    : IRequestHandler<GetSubmissionQuery, SubmissionDto>
{
    public async Task<SubmissionDto> Handle(
        GetSubmissionQuery request,
        CancellationToken cancellationToken)
    {
        var submission = await access.RequireSubmissionAsync(
            request.RoundId, request.TeamId, cancellationToken);

        await access.EnsureCanReadAsync(submission, cancellationToken);

        return await reader.ReadAsync(submission, cancellationToken);
    }
}

/// <summary>
/// FR-EVD-02 · Các phiên bản tài liệu của một bộ, lọc được theo tag.
/// </summary>
/// <param name="ArtifactTypeCode">
/// Lọc theo tag. Thứ tự KHÁC nhau theo tham số này: không lọc thì *mới nhất trước*; lọc theo tag
/// thì *phiên bản cao nhất trước* — đúng tiêu chí chấp nhận của FR-EVD-02.
/// </param>
public sealed record ListSubmissionArtifactsQuery(int SubmissionId, string? ArtifactTypeCode)
    : IRequest<IReadOnlyList<SubmissionArtifactDto>>;

/// <summary>FR-EVD-02 · Đọc danh sách tài liệu của một bộ.</summary>
/// <remarks>Lỗi: NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT.</remarks>
public sealed class ListSubmissionArtifactsQueryHandler(
    IApplicationDbContext db,
    EvidenceAccess access,
    SubmissionReader reader)
    : IRequestHandler<ListSubmissionArtifactsQuery, IReadOnlyList<SubmissionArtifactDto>>
{
    public async Task<IReadOnlyList<SubmissionArtifactDto>> Handle(
        ListSubmissionArtifactsQuery request,
        CancellationToken cancellationToken)
    {
        var submission = await access.RequireSubmissionAsync(request.SubmissionId, cancellationToken);
        await access.EnsureCanReadAsync(submission, cancellationToken);

        var header = await db.Submissions
            .AsNoTracking()
            .Where(s => s.Id == submission.Id)
            .Select(s => new { ProjectCode = s.Team.ProjectCode, s.Round.MilestoneType })
            .FirstAsync(cancellationToken);

        return await reader.LoadArtifactsAsync(
            submission,
            header.ProjectCode,
            header.MilestoneType,
            cancellationToken,
            request.ArtifactTypeCode);
    }
}

/// <summary>
/// FR-EVD-03 · Nội dung một file minh chứng, kèm tên do hệ thống sinh và SHA-256 đã KIỂM LẠI.
/// </summary>
public sealed record DownloadArtifactQuery(int ArtifactId) : IRequest<ArtifactDownload>;

/// <summary>Một file minh chứng để controller trả về.</summary>
/// <param name="Content">Nội dung; controller chịu trách nhiệm dispose.</param>
/// <param name="FileName">Tên hệ thống sinh — <c>{ProjectCode}_{Milestone}_{Tag}_v{N}.{ext}</c>.</param>
/// <param name="ContentType">Loại MIME.</param>
public sealed record ArtifactDownload(Stream Content, string FileName, string ContentType);

/// <summary>
/// FR-EVD-03 · Mở file, KIỂM LẠI SHA-256 rồi mới phục vụ (NFR-12).
/// </summary>
/// <remarks>
/// <para>Quy tắc: BR-24 (hội đồng chỉ thấy bộ đã niêm phong) · NFR-07 (file không phục vụ từ web
/// root) · NFR-12 (kiểm lại mã băm).
/// Lỗi: ARTIFACT_HAS_NO_FILE · ARTIFACT_CHECKSUM_MISMATCH · NOT_FOUND · FORBIDDEN_ROLE ·
/// FORBIDDEN_ASSIGNMENT.</para>
/// <para>
/// <b>Kiểm băm trước khi phục vụ</b> nghĩa là đọc file hai lượt, và đó là giá phải trả có chủ ý:
/// toàn bộ giá trị của BR-19 nằm ở chỗ bản đã niêm phong là bản hội đồng xem, và không có NFR-12
/// thì đó chỉ là một lời hứa. Thà từ chối phục vụ còn hơn trả một file đã khác.
/// </para>
/// </remarks>
public sealed class DownloadArtifactQueryHandler(
    IApplicationDbContext db,
    EvidenceAccess access,
    ArtifactFileReader files)
    : IRequestHandler<DownloadArtifactQuery, ArtifactDownload>
{
    public async Task<ArtifactDownload> Handle(
        DownloadArtifactQuery request,
        CancellationToken cancellationToken)
    {
        var submissionId = await db.SubmissionArtifacts
            .AsNoTracking()
            .Where(a => a.Id == request.ArtifactId)
            .Select(a => (int?)a.SubmissionId)
            .FirstOrDefaultAsync(cancellationToken)
            ?? throw new NotFoundException("tài liệu minh chứng", request.ArtifactId);

        var submission = await access.RequireSubmissionAsync(submissionId, cancellationToken);
        await access.EnsureCanReadAsync(submission, cancellationToken);

        return await files.OpenAsync(request.ArtifactId, cancellationToken);
    }
}

/// <summary>
/// Mở file của một tài liệu và kiểm checksum (NFR-07). <b>KHÔNG kiểm quyền</b> — nơi gọi phải kiểm trước.
/// </summary>
/// <remarks>
/// Dùng chung bởi <c>GET /artifacts/{id}/file</c> (FR-EVD-03) và minh chứng đính kèm mục cần xử lý
/// (FR-TRI-11): hai đường khác nhau về quyền, giống nhau về cách mở file.
/// </remarks>
public sealed class ArtifactFileReader(IApplicationDbContext db, IArtifactStore artifactStore)
{
    public async Task<ArtifactDownload> OpenAsync(int artifactId, CancellationToken cancellationToken)
    {
        var artifact = await db.SubmissionArtifacts
            .AsNoTracking()
            .Where(a => a.Id == artifactId)
            .Select(a => new
            {
                a.Id,
                a.ArtifactTypeCode,
                a.Version,
                a.FileName,
                a.StorageKey,
                a.ExternalUrl,
                a.ContentType,
                a.Sha256,
                ProjectCode = a.Submission.Team.ProjectCode,
                a.Submission.Round.MilestoneType,
            })
            .FirstOrDefaultAsync(cancellationToken)
            ?? throw new NotFoundException("tài liệu minh chứng", artifactId);

        if (artifact.StorageKey is null) throw EvidenceErrors.ArtifactHasNoFile(artifact.ExternalUrl);

        if (artifact.Sha256 is not null)
        {
            var actual = await artifactStore.ComputeSha256Async(artifact.StorageKey, cancellationToken);

            if (!string.Equals(actual, artifact.Sha256, StringComparison.OrdinalIgnoreCase))
            {
                throw EvidenceErrors.ArtifactChecksumMismatch(artifact.Id);
            }
        }

        var content = await artifactStore.OpenAsync(artifact.StorageKey, cancellationToken);

        return new ArtifactDownload(
            content,
            Domain.Evidence.ArtifactDownloadName.For(
                artifact.ProjectCode,
                artifact.MilestoneType,
                artifact.ArtifactTypeCode,
                artifact.Version,
                artifact.FileName),
            artifact.ContentType ?? "application/octet-stream");
    }
}

/// <summary>FR-EVD-07 · Repository GitHub đang hoạt động của một nhóm.</summary>
public sealed record GetTeamRepositoryQuery(int TeamId) : IRequest<TeamRepositoryDto?>;

/// <summary>
/// FR-EVD-07 · Đọc repository của nhóm. Trả <c>null</c> khi nhóm chưa khai — <b>không</b> phải
/// <c>404</c>: "chưa khai" là một trạng thái bình thường mà frontend phải vẽ được.
/// </summary>
/// <remarks>Lỗi: NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT.</remarks>
public sealed class GetTeamRepositoryQueryHandler(
    IApplicationDbContext db,
    ICurrentUser currentUser,
    IAssignmentGuard assignmentGuard)
    : IRequestHandler<GetTeamRepositoryQuery, TeamRepositoryDto?>
{
    public async Task<TeamRepositoryDto?> Handle(
        GetTeamRepositoryQuery request,
        CancellationToken cancellationToken)
    {
        if (!await db.Teams.AnyAsync(t => t.Id == request.TeamId, cancellationToken))
        {
            throw new NotFoundException("nhóm", request.TeamId);
        }

        var userId = currentUser.RequireUserId();

        var allowed = currentUser.Roles.Contains(Domain.Identity.RoleNames.ProgramManager)
            || currentUser.Roles.Contains(Domain.Identity.RoleNames.Admin)
            || await assignmentGuard.IsTeamMemberAsync(userId, request.TeamId, cancellationToken)
            || await assignmentGuard.IsTeamSupervisorAsync(userId, request.TeamId, cancellationToken);

        // 404 chứ không 403 cho người ngoài: id là số tuần tự đoán được (CLAUDE.md §3.5).
        if (!allowed) throw new NotFoundException("nhóm", request.TeamId);

        var repository = await db.TeamRepositories
            .AsNoTracking()
            .FirstOrDefaultAsync(r => r.TeamId == request.TeamId && r.IsActive, cancellationToken);

        return repository?.ToDto();
    }
}
