using System.Security.Cryptography;
using MediatR;
using Microsoft.EntityFrameworkCore;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Common.Errors;
using TriAssess.Application.Registration.Common;
using TriAssess.Domain.Evidence;

namespace TriAssess.Application.Registration.Queries;

/// <summary>
/// FR-REG-04 · File phiếu đăng ký của một phiên bản, để GVHD đọc trước khi duyệt hoặc trả lại —
/// <c>docs/api/reg.md</c>.
/// </summary>
public sealed record DownloadRegistrationFormQuery(int VersionId) : IRequest<RegistrationFormDownload>;

/// <summary>Một file phiếu đăng ký để controller trả về.</summary>
/// <param name="Content">Nội dung; controller chịu trách nhiệm dispose.</param>
/// <param name="FileName">Tên gốc lúc gửi — đúng tên màn hình đang hiện.</param>
/// <param name="ContentType">Loại MIME.</param>
public sealed record RegistrationFormDownload(Stream Content, string FileName, string ContentType);

/// <summary>
/// FR-REG-04 · Mở file phiếu, KIỂM LẠI SHA-256 rồi mới phục vụ (NFR-12).
/// </summary>
/// <remarks>
/// <para>Quyền đọc áp theo NHÓM, cùng luật với <see cref="GetRegistrationVersionQueryHandler"/>:
/// ai xem được phiên bản thì tải được file của nó.</para>
/// <para>Lỗi: REGISTRATION_VERSION_HAS_NO_FILE · REGISTRATION_FILE_CHECKSUM_MISMATCH ·
/// FORBIDDEN_ASSIGNMENT · NOT_FOUND.</para>
/// </remarks>
public sealed class DownloadRegistrationFormQueryHandler(
    IApplicationDbContext db,
    RegistrationAccess access,
    IRegistrationFormStore formStore)
    : IRequestHandler<DownloadRegistrationFormQuery, RegistrationFormDownload>
{
    public async Task<RegistrationFormDownload> Handle(
        DownloadRegistrationFormQuery request,
        CancellationToken cancellationToken)
    {
        var version = await db.RegistrationFormVersions
            .AsNoTracking()
            .Where(v => v.Id == request.VersionId)
            .Select(v => new { v.TeamId, v.FileName, v.StorageKey, v.Sha256 })
            .FirstOrDefaultAsync(cancellationToken)
            ?? throw new NotFoundException("phiên bản phiếu đăng ký", request.VersionId);

        await access.EnsureCanReadAsync(version.TeamId, cancellationToken);

        if (version.StorageKey is null || version.FileName is null)
        {
            throw RegistrationErrors.VersionHasNoFile();
        }

        var content = await formStore.OpenAsync(version.StorageKey, cancellationToken);

        // Băm trên CHÍNH stream sẽ trả về, nên file không thể đổi giữa lúc kiểm và lúc phục vụ.
        var actual = Convert.ToHexString(await SHA256.HashDataAsync(content, cancellationToken));

        if (!string.Equals(actual, version.Sha256, StringComparison.OrdinalIgnoreCase))
        {
            await content.DisposeAsync();
            throw RegistrationErrors.FileChecksumMismatch(request.VersionId);
        }

        content.Position = 0;

        return new RegistrationFormDownload(
            content,
            version.FileName,
            ArtifactFileRules.ContentTypeFor(Path.GetExtension(version.FileName)));
    }
}
