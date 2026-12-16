using TriAssess.Application.AiAssessment.Common;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Domain.Registration;

namespace TriAssess.Application.UnitTests.Ai;

/// <summary>
/// FR-AI-02, BR-34 · Tỉ lệ "use case có code" do CODE tính; mỗi "có code" phải kèm file có thật.
/// </summary>
public sealed class UseCaseCodeResolverTests
{
    private static readonly AiAssessmentRequest Request = new(
        "v1",
        1000,
        [],
        [new AiDocumentInput("Report3", "SRS_Final.docx", "nội dung")],
        ["src/Api/BookingController.cs", "src/Services/LoginService.cs"],
        [
            new AiUseCaseInput("UC-01", "Đặt lịch", 3),
            new AiUseCaseInput("UC-02", "Đăng nhập", 3),
            new AiUseCaseInput("UC-03", "Thanh toán", 3),
            new AiUseCaseInput("UC-04", "Báo cáo", 3),
        ]);

    private static UseCaseCodeResolver.RawMatch M(string code, bool? has, params string[] files) =>
        new(code, has, files);

    [Fact]
    public void Ti_le_la_phep_chia_cua_code_tren_so_use_case_da_dang_ky()
    {
        var r = UseCaseCodeResolver.Resolve(
            [
                M("UC-01", true, "src/Api/BookingController.cs"),
                M("UC-02", true, "src/Services/LoginService.cs"),
                M("UC-03", false),
                M("UC-04", false),
            ],
            Request);

        Assert.Equal(0.5m, r.Ratio);
        Assert.Equal(
            [AiCodeEvidenceStates.Found, AiCodeEvidenceStates.Found, AiCodeEvidenceStates.NotFound, AiCodeEvidenceStates.NotFound],
            r.Verdicts.Select(v => v.State));
    }

    [Fact]
    public void Co_code_ma_khong_dan_duoc_file_co_that_thi_khong_phai_Found()
    {
        var r = UseCaseCodeResolver.Resolve(
            [M("UC-01", true, "src/Api/PaymentController.cs"), M("UC-03", false)], Request);

        Assert.Equal(AiCodeEvidenceStates.Unknown, r.Verdicts.First(v => v.UseCaseCode == "UC-01").State);
        Assert.Equal(0m, r.Ratio);
    }

    [Fact]
    public void Ten_tai_lieu_khong_phai_minh_chung_cho_use_case_co_code()
    {
        var r = UseCaseCodeResolver.Resolve([M("UC-01", true, "SRS_Final.docx")], Request);

        Assert.Equal(AiCodeEvidenceStates.Unknown, r.Verdicts[0].State);
        Assert.Null(r.Ratio);
    }

    [Fact]
    public void Use_case_model_bo_sot_khong_lam_ti_le_dep_len()
    {
        // Mẫu số là 4 use case ĐÃ ĐĂNG KÝ chứ không phải 1 use case model trả lời.
        var r = UseCaseCodeResolver.Resolve([M("UC-01", true, "src/Api/BookingController.cs")], Request);

        Assert.Equal(0.25m, r.Ratio);
    }

    [Fact]
    public void Khong_tra_loi_gi_thi_khong_ket_luan()
    {
        Assert.Null(UseCaseCodeResolver.Resolve([], Request).Ratio);
        Assert.Null(UseCaseCodeResolver.Resolve([M("UC-01", null)], Request).Ratio);
    }

    [Fact]
    public void Ma_use_case_khong_phan_biet_hoa_thuong_va_khoang_trang()
    {
        var r = UseCaseCodeResolver.Resolve([M(" uc-01 ", true, "src/Api/BookingController.cs")], Request);

        Assert.Equal(AiCodeEvidenceStates.Found, r.Verdicts[0].State);
    }

    [Fact]
    public void Danh_sach_code_rong_thi_khong_ket_luan()
    {
        var r = UseCaseCodeResolver.Resolve(
            [M("UC-01", true, "src/Api/BookingController.cs")],
            Request with { CodeInventory = [] });

        Assert.Null(r.Ratio);
        Assert.Empty(r.Verdicts);
    }
}
