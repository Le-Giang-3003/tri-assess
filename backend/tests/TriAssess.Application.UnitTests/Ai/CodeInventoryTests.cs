using TriAssess.Application.AiAssessment.Common;

namespace TriAssess.Application.UnitTests.Ai;

/// <summary>
/// FR-AI-02 · Trích cấu trúc code XÁC ĐỊNH: lọc rác, xếp theo độ liên quan, gợi ý file ứng viên.
/// </summary>
public sealed class CodeInventoryTests
{
    [Theory]
    [InlineData("node_modules/lodash/index.js", true)]
    [InlineData("src/Api/bin/Debug/Api.dll", true)]
    [InlineData("backend\\obj\\project.assets.json", true)]
    [InlineData("assets/logo.png", true)]
    [InlineData("package-lock.json", true)]
    [InlineData("wwwroot/lib/app.min.js", true)]
    [InlineData("src/Api/BookingController.cs", false)]
    [InlineData("frontend/src/pages/Booking.tsx", false)]
    // `bin` là TÊN FILE ở đoạn cuối, không phải thư mục — không được coi là rác.
    [InlineData("scripts/bin", false)]
    public void Phan_biet_rac_va_ma_cua_nhom(string path, bool expected) =>
        Assert.Equal(expected, CodeInventory.IsNoise(path));

    [Fact]
    public void Token_bo_dau_tieng_viet_va_chu_d()
    {
        Assert.Equal(["dat", "lich", "hen"], CodeInventory.Tokens("Đặt lịch hẹn"));
    }

    [Fact]
    public void Token_tach_camelCase_snake_va_duong_dan()
    {
        var tokens = CodeInventory.Tokens("src/Domain/appointment_service/BookingController.cs");

        Assert.Contains("appointment", tokens);
        Assert.Contains("service", tokens);
        Assert.Contains("book", tokens);
        Assert.Contains("controller", tokens);
    }

    [Fact]
    public void So_nhieu_va_dang_ing_ve_cung_mot_goc() =>
        Assert.Equal(CodeInventory.Tokens("bookings"), CodeInventory.Tokens("booking"));

    [Fact]
    public void Ung_vien_tim_theo_tu_khoa_xep_theo_so_tu_trung()
    {
        string[] paths =
        [
            "src/Api/BookingController.cs",
            "src/Domain/Appointment.cs",
            "src/Api/AppointmentBookingService.cs",
            "src/Api/PaymentController.cs",
        ];

        var candidates = CodeInventory.CandidatesFor("Book appointment", paths, max: 5);

        Assert.Equal("src/Api/AppointmentBookingService.cs", candidates[0]);
        Assert.DoesNotContain("src/Api/PaymentController.cs", candidates);
    }

    [Fact]
    public void Ten_tieng_viet_khong_co_ung_vien_tieng_Anh_va_do_la_gioi_han_da_biet()
    {
        // Ghi lại GIỚI HẠN thay vì giấu nó: từ khoá không bắc cầu được hai ngôn ngữ, nên "không
        // có ứng viên" không được hiểu là "không có code". Prompt nói điều này cho model.
        Assert.Empty(CodeInventory.CandidatesFor("Đặt lịch hẹn", ["src/Api/BookingController.cs"], max: 5));
    }

    [Fact]
    public void Qua_tran_thi_bo_rac_va_giu_file_lien_quan_thay_vi_cat_theo_bang_chu_cai()
    {
        var paths = Enumerable.Range(0, 50).Select(i => $"a_early/file{i:D3}.cs")
            .Concat(Enumerable.Range(0, 50).Select(i => $"node_modules/pkg{i}/index.js"))
            .Append("z_late/BookingController.cs")
            .ToList();

        var kept = CodeInventory.Select(paths, ["Booking"], cap: 10);

        Assert.Equal(10, kept.Count);
        Assert.Contains("z_late/BookingController.cs", kept);
        Assert.DoesNotContain(kept, p => p.StartsWith("node_modules", StringComparison.Ordinal));
    }

    [Fact]
    public void Chua_qua_tran_thi_chi_bo_rac_va_giu_thu_tu_on_dinh()
    {
        var kept = CodeInventory.Select(
            ["b/B.cs", "a/A.cs", "node_modules/x.js", "a/A.cs"], [], cap: 100);

        Assert.Equal(["a/A.cs", "b/B.cs"], kept);
    }
}
