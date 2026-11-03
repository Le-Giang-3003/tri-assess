namespace TriAssess.Application.Common.Abstractions;

/// <summary>
/// Giữ FILE phiếu đăng ký mà leader gửi cho GVHD, và tính SHA-256 của nó (FR-REG-03, NFR-12).
/// </summary>
/// <remarks>
/// <para>
/// Tách khỏi <see cref="IImportFileStore"/> có chủ ý: file import là dữ liệu đầu vào dùng một
/// lần, còn file phiếu đăng ký là <b>minh chứng</b> — nó phải đọc lại được nhiều tháng sau, và nó
/// đi kèm một mã băm mà hệ thống cam kết không đổi. Hai thứ có vòng đời khác nhau nên khi deploy
/// chúng cũng không nằm cùng chỗ.
/// </para>
/// <para>
/// Băm được tính TRONG store chứ không ở handler là vì một lần đọc stream: handler nhận
/// <c>Stream</c> của request, mà tính băm rồi lưu ở hai chỗ khác nhau buộc phải đọc hai lượt —
/// và stream của <c>multipart</c> không phải lúc nào cũng tua lại được.
/// </para>
/// </remarks>
public interface IRegistrationFormStore
{
    /// <summary>Lưu file và trả về khoá lưu trữ cùng SHA-256 đã tính trong chính lượt ghi đó.</summary>
    Task<StoredRegistrationForm> SaveAsync(
        Stream content,
        string fileName,
        CancellationToken cancellationToken);

    /// <summary>Mở lại file đã lưu. Người gọi chịu trách nhiệm dispose.</summary>
    /// <exception cref="FileNotFoundException">Không còn file ứng với khoá này.</exception>
    Task<Stream> OpenAsync(string storageKey, CancellationToken cancellationToken);
}

/// <summary>Kết quả của một lần lưu file phiếu đăng ký.</summary>
/// <param name="StorageKey">Khoá để đọc lại file; đi vào <c>RegistrationFormVersions.StorageKey</c>.</param>
/// <param name="Sha256">Băm SHA-256 dạng hex CHỮ THƯỜNG, đúng 64 ký tự (NFR-12).</param>
/// <param name="SizeBytes">Dung lượng đã ghi, để kiểm trần và để báo lại cho người dùng.</param>
public sealed record StoredRegistrationForm(string StorageKey, string Sha256, long SizeBytes);
