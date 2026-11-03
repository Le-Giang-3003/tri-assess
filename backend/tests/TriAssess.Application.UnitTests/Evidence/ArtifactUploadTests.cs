using Microsoft.EntityFrameworkCore;
using TriAssess.Application.Common.Errors;
using TriAssess.Application.Evidence.Commands;
using TriAssess.Application.Evidence.Queries;
using TriAssess.Domain.Evidence;

namespace TriAssess.Application.UnitTests.Evidence;

/// <summary>
/// FR-EVD-01, FR-EVD-02, FR-EVD-03 · Tải tài liệu theo tag, liệt kê và lọc, tải xuống.
/// </summary>
/// <remarks>
/// Ba thứ được kiểm nhiều nhất ở đây là ba thứ dễ làm sai nhất: số phiên bản tự gán (BR-17), luật
/// loại và chữ ký file (NFR-07), và việc kiểm lại mã băm khi tải xuống (NFR-12).
/// </remarks>
public sealed class ArtifactUploadTests : IDisposable
{
    private readonly EvidenceFixture _fixture = new();

    private UploadArtifactCommand UploadCommand(
        string tag = ArtifactTypeCodes.Report3,
        string? fileName = "report.pdf",
        Stream? content = null,
        string? externalUrl = null,
        string? changeNote = null) =>
        new(_fixture.Round.Id, _fixture.Team.Id, tag, fileName, content, externalUrl, changeNote);

    // ── FR-EVD-01 · phiên bản tự gán (BR-17) ────────────────────────────────────

    [Fact]
    public async Task Tai_len_lan_dau_duoc_phien_ban_1()
    {
        _fixture.AsLeader();

        await using var pdf = EvidenceFixture.PdfStream();

        var artifact = await _fixture.Upload().Handle(UploadCommand(content: pdf), default);

        artifact.Version.Should().Be(1);
        artifact.ArtifactTypeCode.Should().Be(ArtifactTypeCodes.Report3);
        artifact.IsLatestOfTag.Should().BeTrue();
        artifact.HasFile.Should().BeTrue();
        artifact.Sha256.Should().NotBeNull().And.HaveLength(64);
    }

    [Fact]
    public async Task Tai_len_lan_hai_cung_tag_duoc_phien_ban_2_chu_khong_ghi_de()
    {
        _fixture.AsLeader();

        await using var first = EvidenceFixture.PdfStream();
        await _fixture.Upload().Handle(UploadCommand(content: first), default);

        await using var second = EvidenceFixture.PdfStream(4096);
        var artifact = await _fixture.Upload().Handle(UploadCommand(content: second), default);

        artifact.Version.Should().Be(2);

        // Bảng CHỈ THÊM: bản cũ vẫn còn để hội đồng truy được bản họ đã xem.
        (await _fixture.Db.Context.SubmissionArtifacts.CountAsync()).Should().Be(2);
    }

    [Fact]
    public async Task So_phien_ban_tinh_RIENG_cho_tung_tag()
    {
        _fixture.AsLeader();

        await using var report = EvidenceFixture.PdfStream();
        await _fixture.Upload().Handle(UploadCommand(content: report), default);

        await using var slide = EvidenceFixture.PdfStream();

        var artifact = await _fixture.Upload().Handle(
            UploadCommand(ArtifactTypeCodes.Slide, "slide.pdf", slide), default);

        artifact.Version.Should().Be(1);
    }

    [Fact]
    public async Task Tai_lieu_la_LIEN_KET_ngoai_khong_can_file()
    {
        // Video demo thường là một liên kết — bắt nhóm tải 500 MB lên là vô ích và vượt NFR-07.
        _fixture.AsLeader();

        var artifact = await _fixture.Upload().Handle(
            UploadCommand(
                ArtifactTypeCodes.DemoVideo,
                fileName: null,
                externalUrl: "https://drive.example.com/demo"),
            default);

        artifact.HasFile.Should().BeFalse();
        artifact.ExternalUrl.Should().Be("https://drive.example.com/demo");
        artifact.Sha256.Should().BeNull();
    }

    [Fact]
    public async Task Khong_co_file_cung_khong_co_lien_ket_thi_bi_tu_choi()
    {
        _fixture.AsLeader();

        var act = () => _fixture.Upload().Handle(UploadCommand(content: null), default);

        (await act.Should().ThrowAsync<BadRequestException>())
            .Which.Code.Should().Be(ErrorCodes.ArtifactContentRequired);
    }

    // ── NFR-07 · loại, cỡ, chữ ký file ──────────────────────────────────────────

    [Theory]
    [InlineData("report.pdf")]
    [InlineData("package.zip")]
    public async Task Loai_file_trong_danh_sach_cho_phep_duoc_nhan(string fileName)
    {
        _fixture.AsLeader();

        await using var content = fileName.EndsWith(".zip", StringComparison.Ordinal)
            ? EvidenceFixture.ZipStream()
            : EvidenceFixture.PdfStream();

        var artifact = await _fixture.Upload().Handle(
            UploadCommand(fileName: fileName, content: content), default);

        artifact.Id.Should().BeGreaterThan(0);
    }

    [Theory]
    [InlineData("virus.exe")]
    [InlineData("script.sh")]
    [InlineData("noextension")]
    public async Task Loai_file_ngoai_danh_sach_bi_tu_choi_voi_415(string fileName)
    {
        _fixture.AsLeader();

        await using var content = EvidenceFixture.PdfStream();

        var act = () => _fixture.Upload().Handle(
            UploadCommand(fileName: fileName, content: content), default);

        var error = (await act.Should().ThrowAsync<AppException>()).Which;

        error.StatusCode.Should().Be(415);
        error.Code.Should().Be(ErrorCodes.UnsupportedMediaType);
    }

    [Fact]
    public async Task File_doi_ten_bi_chan_boi_CHU_KY_va_co_ma_loi_RIENG()
    {
        // NFR-07 · phần mở rộng do client đặt, nên virus.exe đổi tên thành report.pdf vẫn lọt nếu
        // chỉ kiểm đuôi. Mã lỗi phải KHÁC loại-file-không-hỗ-trợ: ở đây loại nằm trong danh sách,
        // chỉ nội dung không phải thứ nó khai.
        _fixture.AsLeader();

        await using var disguised = EvidenceFixture.DisguisedExecutableStream();

        var act = () => _fixture.Upload().Handle(
            UploadCommand(fileName: "report.pdf", content: disguised), default);

        var error = (await act.Should().ThrowAsync<AppException>()).Which;

        error.StatusCode.Should().Be(415);
        error.Code.Should().Be(ErrorCodes.ArtifactSignatureMismatch);
    }

    [Fact]
    public async Task File_vuot_tran_50_MB_bi_tu_choi_voi_413()
    {
        _fixture.AsLeader();

        await using var tooLarge = EvidenceFixture.PdfStream(
            (int)ArtifactFileRules.MaxFileBytes + 1);

        var act = () => _fixture.Upload().Handle(UploadCommand(content: tooLarge), default);

        (await act.Should().ThrowAsync<AppException>())
            .Which.StatusCode.Should().Be(413);
    }

    [Fact]
    public async Task File_bi_tu_choi_thi_KHONG_de_lai_file_mo_coi_tren_kho()
    {
        // Mọi phép kiểm chạy TRƯỚC khi ghi vào kho; nếu đảo lại thì một request bị từ chối vẫn để
        // lại một file mà không bản ghi nào trỏ tới.
        _fixture.AsLeader();

        await using var disguised = EvidenceFixture.DisguisedExecutableStream();

        var act = () => _fixture.Upload().Handle(
            UploadCommand(fileName: "report.pdf", content: disguised), default);

        await act.Should().ThrowAsync<AppException>();

        _fixture.ArtifactStore.SavedKeys.Should().BeEmpty();
    }

    // ── Tag ─────────────────────────────────────────────────────────────────────

    [Fact]
    public async Task Tag_dang_bi_vo_hieu_hoa_khong_tai_len_duoc()
    {
        var tag = await _fixture.Db.Context.ArtifactTypes
            .FirstAsync(t => t.Code == ArtifactTypeCodes.Report3);

        tag.IsActive = false;
        await _fixture.Db.Context.SaveChangesAsync();

        _fixture.AsLeader();

        await using var pdf = EvidenceFixture.PdfStream();

        var act = () => _fixture.Upload().Handle(UploadCommand(content: pdf), default);

        (await act.Should().ThrowAsync<BusinessRuleException>())
            .Which.Code.Should().Be(ErrorCodes.ArtifactTypeInactiveForUpload);
    }

    [Fact]
    public async Task Tag_khong_ton_tai_tra_404()
    {
        _fixture.AsLeader();

        await using var pdf = EvidenceFixture.PdfStream();

        var act = () => _fixture.Upload().Handle(
            UploadCommand("KhongCoTag", content: pdf), default);

        await act.Should().ThrowAsync<NotFoundException>();
    }

    // ── BR-05 · chỉ leader ghi ──────────────────────────────────────────────────

    [Fact]
    public async Task Thanh_vien_thuong_KHONG_tai_len_duoc()
    {
        _fixture.AsMember();

        await using var pdf = EvidenceFixture.PdfStream();

        var act = () => _fixture.Upload().Handle(UploadCommand(content: pdf), default);

        (await act.Should().ThrowAsync<ForbiddenException>())
            .Which.Code.Should().Be(ErrorCodes.ForbiddenAssignment);
    }

    [Fact]
    public async Task Nguoi_ngoai_nhom_nhan_404_chu_khong_403()
    {
        _fixture.AsOutsider();

        await using var pdf = EvidenceFixture.PdfStream();

        var act = () => _fixture.Upload().Handle(UploadCommand(content: pdf), default);

        await act.Should().ThrowAsync<NotFoundException>();
    }

    // ── FR-EVD-02 · liệt kê và lọc ──────────────────────────────────────────────

    [Fact]
    public async Task Khong_loc_thi_MOI_NHAT_truoc()
    {
        _fixture.AsLeader();

        _fixture.Db.AddArtifact(
            _fixture.Submission.Id, _fixture.Leader.UserId, ArtifactTypeCodes.Report3,
            createdAt: _fixture.Clock.UtcNow.AddHours(-3));

        _fixture.Db.AddArtifact(
            _fixture.Submission.Id, _fixture.Leader.UserId, ArtifactTypeCodes.Slide,
            createdAt: _fixture.Clock.UtcNow.AddHours(-1));

        var artifacts = await _fixture.ListArtifacts().Handle(
            new ListSubmissionArtifactsQuery(_fixture.Submission.Id, null), default);

        artifacts.Should().HaveCount(2);
        artifacts[0].ArtifactTypeCode.Should().Be(ArtifactTypeCodes.Slide);
    }

    [Fact]
    public async Task Loc_theo_tag_thi_PHIEN_BAN_CAO_NHAT_truoc()
    {
        _fixture.AsLeader();

        for (var i = 0; i < 3; i++)
        {
            _fixture.Db.AddArtifact(_fixture.Submission.Id, _fixture.Leader.UserId);
        }

        _fixture.Db.AddArtifact(
            _fixture.Submission.Id, _fixture.Leader.UserId, ArtifactTypeCodes.Slide);

        var artifacts = await _fixture.ListArtifacts().Handle(
            new ListSubmissionArtifactsQuery(_fixture.Submission.Id, ArtifactTypeCodes.Report3),
            default);

        artifacts.Should().HaveCount(3);
        artifacts.Select(a => a.Version).Should().Equal(3, 2, 1);
        artifacts.Should().OnlyContain(a => a.ArtifactTypeCode == ArtifactTypeCodes.Report3);
    }

    [Fact]
    public async Task Nhan_Latest_chi_dung_cho_ban_moi_nhat_cua_TAG_do()
    {
        // Nhãn tính trên TOÀN BỘ tag, không trên tập đã lọc — lọc rồi mới tính sẽ làm mọi bản
        // trong kết quả đều thành "latest".
        _fixture.AsLeader();

        _fixture.Db.AddArtifact(_fixture.Submission.Id, _fixture.Leader.UserId);
        _fixture.Db.AddArtifact(_fixture.Submission.Id, _fixture.Leader.UserId);

        var artifacts = await _fixture.ListArtifacts().Handle(
            new ListSubmissionArtifactsQuery(_fixture.Submission.Id, ArtifactTypeCodes.Report3),
            default);

        artifacts.Single(a => a.Version == 2).IsLatestOfTag.Should().BeTrue();
        artifacts.Single(a => a.Version == 1).IsLatestOfTag.Should().BeFalse();
    }

    [Fact]
    public async Task Truoc_niem_phong_thi_nhan_Final_trung_voi_Latest()
    {
        _fixture.AsLeader();

        _fixture.Db.AddArtifact(_fixture.Submission.Id, _fixture.Leader.UserId);
        _fixture.Db.AddArtifact(_fixture.Submission.Id, _fixture.Leader.UserId);

        var artifacts = await _fixture.ListArtifacts().Handle(
            new ListSubmissionArtifactsQuery(_fixture.Submission.Id, null), default);

        artifacts.Should().OnlyContain(a => a.IsFinal == a.IsLatestOfTag);
    }

    // ── FR-EVD-03 · tải xuống ───────────────────────────────────────────────────

    [Fact]
    public async Task Ten_file_tai_xuong_do_HE_THONG_sinh()
    {
        // FR-EVD-03 · {ProjectCode}_{Milestone}_{Tag}_v{N}.{ext}. Tên gốc do nhóm đặt nên hội đồng
        // tải 30 file về một thư mục sẽ thấy tất cả đều tên Report3.docx.
        _fixture.AsLeader();

        await using var pdf = EvidenceFixture.PdfStream();
        var uploaded = await _fixture.Upload().Handle(UploadCommand(content: pdf), default);

        uploaded.DownloadFileName.Should().Be("FA26SE121_EligibilityCommittee_Report3_v1.pdf");

        var download = await _fixture.Download().Handle(
            new DownloadArtifactQuery(uploaded.Id), default);

        await using var content = download.Content;

        download.FileName.Should().Be(uploaded.DownloadFileName);
        download.ContentType.Should().Be("application/pdf");
        content.Length.Should().BeGreaterThan(0);
    }

    [Fact]
    public async Task Tai_xuong_KIEM_LAI_ma_bam_va_tu_choi_khi_file_khong_con_nguyen_ven()
    {
        // NFR-12 · không có phép kiểm này thì BR-19 ("đã niêm phong thì không bao giờ đổi") chỉ là
        // một lời hứa.
        _fixture.AsLeader();

        await using var pdf = EvidenceFixture.PdfStream();
        var uploaded = await _fixture.Upload().Handle(UploadCommand(content: pdf), default);

        _fixture.ArtifactStore.CorruptFile(
            _fixture.ArtifactStore.SavedKeys[0], "%PDF-khac-roi"u8.ToArray());

        var act = () => _fixture.Download().Handle(new DownloadArtifactQuery(uploaded.Id), default);

        (await act.Should().ThrowAsync<ConflictException>())
            .Which.Code.Should().Be(ErrorCodes.ArtifactChecksumMismatch);
    }

    [Fact]
    public async Task Tai_xuong_mot_tai_lieu_la_LIEN_KET_bi_tu_choi_voi_ma_rieng()
    {
        _fixture.AsLeader();

        var artifact = await _fixture.Upload().Handle(
            UploadCommand(
                ArtifactTypeCodes.DemoVideo,
                fileName: null,
                externalUrl: "https://drive.example.com/demo"),
            default);

        var act = () => _fixture.Download().Handle(new DownloadArtifactQuery(artifact.Id), default);

        (await act.Should().ThrowAsync<ConflictException>())
            .Which.Code.Should().Be(ErrorCodes.ArtifactHasNoFile);
    }

    [Fact]
    public async Task Tai_xuong_mot_tai_lieu_khong_ton_tai_tra_404()
    {
        _fixture.AsLeader();

        var act = () => _fixture.Download().Handle(new DownloadArtifactQuery(9999), default);

        await act.Should().ThrowAsync<NotFoundException>();
    }

    public void Dispose() => _fixture.Dispose();
}
