using System.Security.Cryptography;
using Microsoft.Extensions.Options;
using TriAssess.Infrastructure.Registration;

namespace TriAssess.Application.UnitTests.Registration;

/// <summary>
/// FR-REG-03 · Kho file phiếu đăng ký THẬT: băm SHA-256 và chống đường dẫn đi ra ngoài kho.
/// </summary>
/// <remarks>
/// Hiện thực thật được test riêng vì fake dùng ở các test khác không chạm đĩa, mà hai thứ dễ sai
/// nhất lại nằm đúng ở phần chạm đĩa: <b>mã băm phải khớp với file</b> (nếu không thì NFR-12 vô
/// nghĩa — hệ thống cam kết một con số mà không ai kiểm được), và <b>khoá lưu trữ không được dẫn
/// ra ngoài thư mục gốc</b> (khoá có thư mục con, nên <c>Path.GetFileName</c> như kho file import
/// là không đủ).
/// </remarks>
public sealed class RegistrationFormStoreTests : IDisposable
{
    private readonly string _rootPath = Path.Combine(
        Path.GetTempPath(), "triassess-reg-tests", Guid.NewGuid().ToString("N"));

    private FileSystemRegistrationFormStore Store() => new(
        Options.Create(new RegistrationFormStorageOptions { RootPath = _rootPath }));

    [Fact]
    public async Task Luu_file_tra_ve_SHA256_khop_voi_noi_dung_va_doc_lai_duoc()
    {
        var content = "noi dung phieu dang ky v1.1"u8.ToArray();
        var store = Store();

        var stored = await store.SaveAsync(new MemoryStream(content), "phieu.pdf", default);

        var expected = Convert.ToHexString(SHA256.HashData(content)).ToLowerInvariant();

        stored.Sha256.Should().Be(expected);
        stored.Sha256.Should().MatchRegex("^[0-9a-f]{64}$", "hex chữ thường, 64 ký tự (NFR-12)");
        stored.SizeBytes.Should().Be(content.Length);

        await using var reopened = await store.OpenAsync(stored.StorageKey, default);
        using var buffer = new MemoryStream();
        await reopened.CopyToAsync(buffer);

        buffer.ToArray().Should().Equal(content, "file minh chứng phải đọc lại được nguyên vẹn");
    }

    [Fact]
    public async Task Khoa_luu_tru_khong_dung_ten_file_nguoi_dung_gui_len()
    {
        var store = Store();

        var stored = await store.SaveAsync(
            new MemoryStream("x"u8.ToArray()), "../../bi-mat.pdf", default);

        stored.StorageKey.Should().NotContain(
            "..", "tên file do client đặt nên nó không bao giờ được dùng làm đường dẫn");
        stored.StorageKey.Should().EndWith(".pdf", "chỉ phần mở rộng đã kiểm được giữ lại");
    }

    [Fact]
    public async Task Hai_lan_luu_cung_noi_dung_cho_hai_khoa_khac_nhau_nhung_cung_mot_bam()
    {
        var content = "cung mot noi dung"u8.ToArray();
        var store = Store();

        var first = await store.SaveAsync(new MemoryStream(content), "a.docx", default);
        var second = await store.SaveAsync(new MemoryStream(content), "b.docx", default);

        first.StorageKey.Should().NotBe(second.StorageKey, "khoá lưu trữ là GUID");
        first.Sha256.Should().Be(second.Sha256, "băm phụ thuộc nội dung, không phụ thuộc khoá");
    }

    [Theory]
    [InlineData("../../../etc/passwd")]
    [InlineData("..\\..\\windows\\system32\\config")]
    public async Task Khoa_luu_tru_tro_ra_ngoai_kho_thi_bi_tu_choi(string maliciousKey)
    {
        var act = () => Store().OpenAsync(maliciousKey, default);

        await act.Should().ThrowAsync<FileNotFoundException>(
            "khoá đến từ database nên bình thường là an toàn, nhưng một dòng dữ liệu bị sửa tay "
            + "không được biến thành đường đọc file hệ thống");
    }

    [Fact]
    public async Task Doc_khoa_khong_ton_tai_thi_FileNotFound()
    {
        var act = () => Store().OpenAsync("202610/khong-co.pdf", default);

        await act.Should().ThrowAsync<FileNotFoundException>();
    }

    public void Dispose()
    {
        if (Directory.Exists(_rootPath)) Directory.Delete(_rootPath, recursive: true);
    }
}
