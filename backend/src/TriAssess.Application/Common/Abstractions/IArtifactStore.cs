namespace TriAssess.Application.Common.Abstractions;

/// <summary>
/// Giữ FILE minh chứng mà nhóm tải lên, và tính SHA-256 của nó (FR-EVD-01, NFR-07, NFR-12).
/// </summary>
/// <remarks>
/// <para>
/// Kho RIÊNG, không dùng chung với <see cref="IRegistrationFormStore"/> hay
/// <see cref="IImportFileStore"/>: file minh chứng là thứ sống lâu nhất của hệ thống — nó phải đọc
/// lại được nhiều kỳ sau để giải thích một quyết định — và nó có khối lượng lớn nhất (mỗi nhóm
/// chục file tới 50 MB). Hai tính chất đó quyết định nơi deploy nó, nên nó không nằm cùng chỗ với
/// file import dùng một lần.
/// </para>
/// <para>
/// Băm được tính TRONG store, trong chính lượt ghi: handler nhận <c>Stream</c> của request
/// <c>multipart</c>, mà stream đó không bảo đảm tua lại được, nên đọc hai lượt (một để băm, một để
/// ghi) là không dùng được.
/// </para>
/// <para>
/// <b>Không bao giờ phục vụ từ web root</b> (NFR-07): hiện thực đặt file ngoài thư mục tĩnh, và
/// endpoint tải xuống đọc qua <see cref="OpenAsync"/> sau khi đã kiểm phân quyền.
/// </para>
/// </remarks>
public interface IArtifactStore
{
    /// <summary>
    /// Lưu file và trả về khoá lưu trữ, SHA-256 và dung lượng đã ghi.
    /// </summary>
    /// <param name="extension">
    /// Phần mở rộng đã được handler kiểm theo <c>ArtifactFileRules</c>. Store KHÔNG dùng tên file
    /// người dùng gửi để đặt tên trên đĩa — tên đó có thể chứa ký tự đường dẫn.
    /// </param>
    Task<StoredArtifact> SaveAsync(Stream content, string extension, CancellationToken cancellationToken);

    /// <summary>Mở lại file đã lưu. Người gọi chịu trách nhiệm dispose.</summary>
    /// <exception cref="FileNotFoundException">Không còn file ứng với khoá này.</exception>
    Task<Stream> OpenAsync(string storageKey, CancellationToken cancellationToken);

    /// <summary>
    /// Tính lại SHA-256 của một file đã lưu — dùng để KIỂM LẠI khi tải xuống (NFR-12).
    /// </summary>
    /// <remarks>
    /// Tách thành một hàm riêng thay vì để endpoint tự băm stream: băm rồi mới phục vụ nghĩa là
    /// đọc file hai lượt, và việc đó phải nằm ở chỗ biết mình đang đọc gì — không phải ở controller.
    /// </remarks>
    Task<string> ComputeSha256Async(string storageKey, CancellationToken cancellationToken);
}

/// <summary>Kết quả một lần lưu file minh chứng.</summary>
/// <param name="StorageKey">Khoá để đọc lại; đi vào <c>SubmissionArtifacts.StorageKey</c>.</param>
/// <param name="Sha256">Băm SHA-256 hex CHỮ THƯỜNG, đúng 64 ký tự (NFR-12).</param>
/// <param name="SizeBytes">Dung lượng đã ghi.</param>
public sealed record StoredArtifact(string StorageKey, string Sha256, long SizeBytes);
