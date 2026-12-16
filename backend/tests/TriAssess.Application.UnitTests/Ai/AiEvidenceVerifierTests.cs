using TriAssess.Application.AiAssessment.Common;
using TriAssess.Application.Common.Abstractions;

namespace TriAssess.Application.UnitTests.Ai;

/// <summary>
/// FR-AI-02, BR-34 · Vị trí minh chứng của AI phải có thật trong dữ liệu đã gửi.
/// </summary>
public sealed class AiEvidenceVerifierTests
{
    private static readonly AiAssessmentRequest Request = new(
        "v1",
        1000,
        [],
        [new AiDocumentInput("Report3", "SRS_Final.docx", "nội dung")],
        ["src/Api/BookingController.cs", "src/Domain/Appointment.cs"],
        [new AiUseCaseInput("UC-05", "Đặt lịch hẹn", 3)]);

    private static IReadOnlyList<string> Keep(params string[] locations) =>
        AiEvidenceVerifier.KeepVerified(locations, Request);

    [Fact]
    public void Duong_dan_code_co_that_duoc_giu() =>
        Assert.Equal(["src/Api/BookingController.cs"], Keep("src/Api/BookingController.cs"));

    [Fact]
    public void Duong_dan_bia_bi_loai() =>
        Assert.Empty(Keep("src/Api/PaymentController.cs"));

    [Fact]
    public void Ten_tai_lieu_dung_duoc_giu() =>
        Assert.Single(Keep("SRS_Final.docx"));

    [Fact]
    public void Ma_tag_tai_lieu_duoc_giu() =>
        Assert.Single(Keep("Report3"));

    [Fact]
    public void Ma_use_case_dung_duoc_giu() =>
        Assert.Single(Keep("UC-05"));

    [Fact]
    public void Ma_use_case_khong_dang_ky_bi_loai() =>
        Assert.Empty(Keep("UC-99"));

    [Fact]
    public void Chuoi_dai_chua_ten_tai_lieu_duoc_giu() =>
        Assert.Single(Keep("SRS_Final.docx, mục 3.2 (Use case UC-05)"));

    [Fact]
    public void Khong_phan_biet_hoa_thuong_va_dau_gach_nguoc() =>
        Assert.Single(Keep(@"SRC\API\bookingcontroller.CS"));

    [Fact]
    public void Chi_ten_file_cua_mot_duong_dan_duoc_giu() =>
        Assert.Single(Keep("BookingController.cs"));

    [Fact]
    public void Thu_muc_co_file_ben_duoi_duoc_giu() =>
        Assert.Single(Keep("src/Api/"));

    [Fact]
    public void Thu_muc_khong_co_file_ben_duoi_bi_loai() =>
        Assert.Empty(Keep("src/Payments/"));

    [Fact]
    public void Chi_loai_vi_tri_sai_va_giu_nguyen_thu_tu()
    {
        var kept = Keep("UC-05", "ma/bia.cs", "Report3");

        Assert.Equal(["UC-05", "Report3"], kept);
    }

    [Fact]
    public void Danh_sach_vi_tri_rong_tra_rong() =>
        Assert.Empty(Keep());

    [Fact]
    public void Vi_tri_rong_hoac_trang_bi_loai() =>
        Assert.Empty(Keep("", "   "));

    [Fact]
    public void Ho_so_khong_co_gi_thi_moi_vi_tri_bi_loai()
    {
        var empty = new AiAssessmentRequest("v1", 1000, [], [], [], []);

        Assert.Empty(AiEvidenceVerifier.KeepVerified(["UC-05", "a.cs"], empty));
    }

    [Fact]
    public void Ten_tai_lieu_rong_khong_khop_moi_thu()
    {
        var request = new AiAssessmentRequest(
            "v1", 1000, [], [new AiDocumentInput("", "", null)], [], []);

        Assert.Empty(AiEvidenceVerifier.KeepVerified(["bat-ky-thu-gi"], request));
    }
}
