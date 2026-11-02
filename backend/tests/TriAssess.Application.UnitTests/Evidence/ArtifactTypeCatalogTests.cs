using Microsoft.EntityFrameworkCore;
using TriAssess.Application.Common.Errors;
using TriAssess.Application.Evidence.Commands;
using TriAssess.Application.Evidence.Queries;
using TriAssess.Application.UnitTests.TestKit;
using TriAssess.Domain.Evidence;

namespace TriAssess.Application.UnitTests.Evidence;

/// <summary>
/// FR-EVD-06 · Danh mục tag tài liệu: thêm, sửa, VÔ HIỆU HOÁ (không xoá).
/// </summary>
public sealed class ArtifactTypeCatalogTests : IDisposable
{
    private readonly TestDatabase _db = new();

    private CreateArtifactTypeCommandHandler Create() => new(_db.Context);

    private UpdateArtifactTypeCommandHandler Update() => new(_db.Context);

    private ListArtifactTypesQueryHandler List() => new(_db.Context);

    [Fact]
    public async Task Database_moi_da_co_dung_13_tag_cua_seed()
    {
        var types = await List().Handle(new ListArtifactTypesQuery(), default);

        types.Should().HaveCount(ArtifactTypeCodes.Seed.Count);
        types.Should().OnlyContain(t => t.IsActive);
        types.Select(t => t.Code).Should().Contain(ArtifactTypeCodes.Report3);
        types.Should().BeInAscendingOrder(t => t.SortOrder);
    }

    [Fact]
    public async Task Them_tag_moi_duoc_xep_cuoi_danh_muc_khi_khong_gui_sortOrder()
    {
        var created = await Create().Handle(
            new CreateArtifactTypeCommand("Report7", "Report 7 — Implementation", null), default);

        created.Code.Should().Be("Report7");
        created.IsActive.Should().BeTrue();
        created.SortOrder.Should().Be(ArtifactTypeCodes.Seed.Count + 1);
    }

    [Fact]
    public async Task Ma_tag_trung_bi_tu_choi()
    {
        var act = () => Create().Handle(
            new CreateArtifactTypeCommand(ArtifactTypeCodes.Report3, "Trùng", null), default);

        (await act.Should().ThrowAsync<ConflictException>())
            .Which.Code.Should().Be(ErrorCodes.ArtifactTypeCodeTaken);
    }

    [Fact]
    public async Task Ma_tag_duoc_cat_khoang_trang_hai_dau()
    {
        var created = await Create().Handle(
            new CreateArtifactTypeCommand("  Report7  ", "  Report 7  ", null), default);

        created.Code.Should().Be("Report7");
        created.Name.Should().Be("Report 7");
    }

    [Fact]
    public async Task Vo_hieu_hoa_tag_chu_khong_xoa()
    {
        // Tiêu chí chấp nhận của FR-EVD-06: tài liệu cũ vẫn phải đọc được nhãn, nếu không thì hồ
        // sơ minh chứng của kỳ cũ mất nhãn và hội đồng không biết file nào là báo cáo nào.
        await Update().Handle(
            new UpdateArtifactTypeCommand(ArtifactTypeCodes.Report3, null, null, IsActive: false),
            default);

        (await _db.Context.ArtifactTypes.CountAsync()).Should().Be(ArtifactTypeCodes.Seed.Count);

        (await _db.Context.ArtifactTypes.FirstAsync(t => t.Code == ArtifactTypeCodes.Report3))
            .IsActive.Should().BeFalse();
    }

    [Fact]
    public async Task Danh_muc_mac_dinh_chi_tra_tag_dang_hoat_dong()
    {
        await Update().Handle(
            new UpdateArtifactTypeCommand(ArtifactTypeCodes.Report3, null, null, IsActive: false),
            default);

        (await List().Handle(new ListArtifactTypesQuery(), default))
            .Should().NotContain(t => t.Code == ArtifactTypeCodes.Report3);

        (await List().Handle(new ListArtifactTypesQuery(IncludeInactive: true), default))
            .Should().HaveCount(ArtifactTypeCodes.Seed.Count);
    }

    [Fact]
    public async Task Tag_da_tat_bat_lai_duoc()
    {
        await Update().Handle(
            new UpdateArtifactTypeCommand(ArtifactTypeCodes.Report3, null, null, false), default);

        var reactivated = await Update().Handle(
            new UpdateArtifactTypeCommand(ArtifactTypeCodes.Report3, null, null, true), default);

        reactivated.IsActive.Should().BeTrue();
    }

    [Fact]
    public async Task Sua_ten_va_thu_tu_cua_mot_tag()
    {
        var updated = await Update().Handle(
            new UpdateArtifactTypeCommand(ArtifactTypeCodes.Slide, "Slide thuyết trình", 99, null),
            default);

        updated.Name.Should().Be("Slide thuyết trình");
        updated.SortOrder.Should().Be(99);
        updated.IsActive.Should().BeTrue("field null nghĩa là KHÔNG ĐỔI");
    }

    [Fact]
    public async Task Sua_mot_tag_khong_ton_tai_tra_404()
    {
        var act = () => Update().Handle(
            new UpdateArtifactTypeCommand("KhongCo", "Tên", null, null), default);

        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public void Ma_tag_di_vao_TEN_FILE_tai_xuong_nen_duoc_lam_sach()
    {
        // FR-EVD-03 · bốn thành phần của tên file đều đến từ dữ liệu hệ thống, nhưng tên file đi
        // vào header Content-Disposition nên nó không được chứa ký tự đường dẫn.
        ArtifactDownloadName.For("FA26/SE121", "Eligibility Committee", "Report 3", 2, "a.docx")
            .Should().Be("FA26-SE121_Eligibility-Committee_Report-3_v2.docx");
    }

    [Fact]
    public void Tai_lieu_khong_co_phan_mo_rong_thi_ten_tai_xuong_dung_bin()
    {
        ArtifactDownloadName.For("FA26SE121", "ScopeReview", "DemoVideo", 1, null)
            .Should().Be("FA26SE121_ScopeReview_DemoVideo_v1.bin");
    }

    [Theory]
    [InlineData(".pdf", "%PDF-1.7", true)]
    [InlineData(".pdf", "MZ\0\0", false)]
    [InlineData(".zip", "PK\u0003\u0004", true)]
    [InlineData(".docx", "PK\u0003\u0004", true)]
    [InlineData(".docx", "%PDF-1.7", false)]
    [InlineData(".md", "# Tiêu đề", true)]
    public void Chu_ky_file_duoc_kiem_theo_dung_phan_mo_rong(string extension, string header, bool expected)
    {
        var bytes = System.Text.Encoding.Latin1.GetBytes(header);

        ArtifactFileRules.SignatureMatches(extension, bytes).Should().Be(expected);
    }

    [Fact]
    public void File_markdown_chua_byte_0_bi_coi_la_nhi_phan_doi_ten()
    {
        // .md không có chữ ký nào — nó là văn bản thuần, nên phép kiểm là "không chứa byte 0".
        byte[] binary = [0x4D, 0x5A, 0x00, 0x00];

        ArtifactFileRules.SignatureMatches(".md", binary).Should().BeFalse();
    }

    [Fact]
    public void Sau_loai_file_cua_NFR_07_va_khong_hon()
    {
        ArtifactFileRules.AllowedExtensions.Should().BeEquivalentTo(
            [".pdf", ".docx", ".pptx", ".xlsx", ".md", ".zip"]);

        ArtifactFileRules.MaxFileBytes.Should().Be(50L * 1024 * 1024);

        ArtifactFileRules.IsAllowedExtension(".EXE").Should().BeFalse();
        ArtifactFileRules.IsAllowedExtension(".PDF").Should().BeTrue("phần mở rộng không phân biệt hoa thường");
    }

    public void Dispose() => _db.Dispose();
}
