using TriAssess.Application.AiAssessment.Commands;
using TriAssess.Application.AiAssessment.Common;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Common.Errors;
using TriAssess.Application.Common.Options;
using TriAssess.Domain.Ai;

namespace TriAssess.Application.UnitTests.Ai;

/// <summary>
/// NFR-26 · Lọc dữ liệu cá nhân trước khi gửi cho nhà cung cấp LLM, và BR-34 · một lần chạy lỗi
/// KHÔNG phải lỗi hệ thống.
/// </summary>
/// <remarks>
/// <para>
/// <b>NFR-26 phải có test riêng</b>: một lỗi ở phép lọc gửi dữ liệu cá nhân ra ngoài hệ thống mà
/// không ai thấy — không có response lỗi, không có log cảnh báo, chỉ có dữ liệu đã rời khỏi hệ
/// thống. Vì vậy <see cref="AiPromptBuilder.Scrub"/> là hàm thuần và <c>static</c>.
/// </para>
/// <para>
/// Lọc theo HÌNH DẠNG, không theo danh sách người: tra danh sách nghĩa là một mã sinh viên của kỳ
/// khác, hoặc một mã viết sai một ký tự, sẽ lọt qua.
/// </para>
/// </remarks>
public sealed class AiPromptScrubbingTests
{
    // ── NFR-26 · Email ───────────────────────────────────────────────────────────

    [Fact]
    public void Email_bi_thay_bang_cho_trong_co_nhan()
    {
        var scrubbed = AiPromptBuilder.Scrub("Liên hệ sinhvien@fpt.edu.vn để biết thêm.");

        Assert.DoesNotContain("sinhvien@fpt.edu.vn", scrubbed);
        Assert.Contains("[email đã ẩn]", scrubbed);

        // Thay bằng chỗ trống CÓ NHÃN, không xoá hẳn: một câu mất hẳn một từ đọc sai nghĩa, còn
        // nhãn nói rõ cho model rằng ở đó từng có một định danh — nên nó không đoán ra một cái tên
        // để lấp chỗ trống.
        Assert.Contains("Liên hệ", scrubbed);
        Assert.Contains("để biết thêm", scrubbed);
    }

    [Theory]
    [InlineData("a.b+c@sub.domain.vn")]
    [InlineData("GiangVien@FPT.EDU.VN")]
    [InlineData("nguyen_van_a@gmail.com")]
    public void Nhieu_dang_email_deu_bi_loc(string email)
    {
        var scrubbed = AiPromptBuilder.Scrub($"Tác giả: {email}");

        Assert.DoesNotContain(email, scrubbed, StringComparison.OrdinalIgnoreCase);
    }

    // ── NFR-26 · Mã sinh viên ────────────────────────────────────────────────────

    [Fact]
    public void Ma_sinh_vien_bi_thay_bang_cho_trong_co_nhan()
    {
        var scrubbed = AiPromptBuilder.Scrub("SE170001 phụ trách module thanh toán.");

        Assert.DoesNotContain("SE170001", scrubbed);
        Assert.Contains("[mã sinh viên đã ẩn]", scrubbed);
        Assert.Contains("phụ trách module thanh toán", scrubbed);
    }

    [Theory]
    [InlineData("SE170001")]
    [InlineData("HE160420")]
    [InlineData("se123456")]
    public void Hinh_dang_hai_chu_cai_cong_sau_chu_so_deu_bi_loc(string code)
    {
        Assert.DoesNotContain(code, AiPromptBuilder.Scrub($"Thành viên {code} đã nộp."));
    }

    [Fact]
    public void Commit_SHA_KHONG_bi_cat_giua()
    {
        // `\b` ở hai đầu mẫu mã sinh viên để không cắt giữa một chuỗi dài hơn: cắt giữa hash sẽ
        // làm vị trí minh chứng của AI trỏ vào một commit không tồn tại.
        const string sha = "a1b2c3d4e5f60718293a4b5c6d7e8f9012345678";

        Assert.Contains(sha, AiPromptBuilder.Scrub($"Commit {sha} sửa module thanh toán."));
    }

    [Fact]
    public void Ten_file_tai_lieu_binh_thuong_khong_bi_doi()
    {
        const string fileName = "Report3_Software_Requirement_Specification.docx";

        Assert.Equal(fileName, AiPromptBuilder.Scrub(fileName));
    }

    [Fact]
    public void Chuoi_rong_va_trang_duoc_tra_nguyen()
    {
        Assert.Equal(string.Empty, AiPromptBuilder.Scrub(string.Empty));
        Assert.Equal("   ", AiPromptBuilder.Scrub("   "));
    }

    [Fact]
    public void Ca_email_va_ma_sinh_vien_trong_cung_mot_cau_deu_bi_loc()
    {
        var scrubbed = AiPromptBuilder.Scrub("SE170001 (se170001@fpt.edu.vn) viết use case UC-01.");

        Assert.DoesNotContain("SE170001", scrubbed);
        Assert.DoesNotContain("se170001@fpt.edu.vn", scrubbed);

        // Phần nghiệp vụ của câu được giữ nguyên — đó là thứ AI cần để đối chiếu.
        Assert.Contains("UC-01", scrubbed);
    }

    // ── FR-AI-05 · Danh sách dữ liệu được gửi và KHÔNG được gửi ──────────────────

    [Fact]
    public void Hai_danh_sach_du_lieu_duoc_khai_va_khong_rong()
    {
        // FR-AI-05 yêu cầu hệ thống HIỆN được "dữ liệu nào được gửi tới nhà cung cấp". Hai danh
        // sách chứ không một, vì điều người dùng cần biết nhất là thứ KHÔNG bị gửi (NFR-26).
        Assert.NotEmpty(TermAiSettingsReader.DataSentToProvider);
        Assert.NotEmpty(TermAiSettingsReader.DataNeverSent);
    }

    [Fact]
    public void Danh_sach_khong_gui_neu_ro_email_va_ma_sinh_vien()
    {
        var neverSent = string.Join(" | ", TermAiSettingsReader.DataNeverSent);

        Assert.Contains("Email", neverSent);
        Assert.Contains("Mã sinh viên", neverSent);
    }

    [Fact]
    public void Cau_hinh_AI_bao_dung_trang_thai_chua_noi_nha_cung_cap()
    {
        var dto = TermAiSettingsReader.ToDto(
            termId: 1,
            termCode: "FA26",
            aiEnabled: true,
            client: new NotConfiguredAiClient(),
            options: new AiOptions());

        Assert.False(dto.ProviderConfigured);

        // Tên model chỉ có nghĩa khi đã nối: trả nó trong lúc chưa có khoá sẽ làm người đọc tưởng
        // hệ thống đang chạy được.
        Assert.Null(dto.Model);
        Assert.True(dto.AiEnabled);
        Assert.Equal(AiRunDefaults.CurrentPromptVersion, dto.PromptVersion);
    }

    // ── BR-34 · Một lần chạy lỗi không phải lỗi hệ thống ────────────────────────

    [Fact]
    public void Ket_qua_that_bai_mang_ly_do_doc_duoc_va_van_dem_token()
    {
        var result = AiAssessmentResult.Failure(
            "Nhà cung cấp AI không trả lời trong 120 giây.", promptTokens: 1200, completionTokens: 0);

        Assert.False(result.IsSuccess);
        Assert.NotNull(result.Error);

        // Token đã tiêu vẫn tính vào hạn mức của NFR-27 dù lần gọi lỗi: bỏ chúng ra khỏi phép cộng
        // sẽ làm hạn mức không chặn được gì khi nhà cung cấp đang hỏng.
        Assert.Equal(1200, result.PromptTokens);
        Assert.Empty(result.Checks);
        Assert.Empty(result.Findings);
    }

    [Fact]
    public void Lan_chay_Failed_phai_co_ly_do_de_hien_nhan_thieu_bang_chung()
    {
        var run = new AiAssessmentRun
        {
            Status = AiRunStatuses.Failed,
            Error = "Nhà cung cấp AI trả về lỗi 503.",
            Model = "claude-sonnet-5-5",
            PromptVersion = AiRunDefaults.CurrentPromptVersion,
        };

        Assert.False(run.IsSucceeded);
        Assert.False(run.IsInFlight);
        Assert.NotNull(run.Error);
    }

    // ── FR-AI-01 · Dùng lại một lần chạy ─────────────────────────────────────────

    [Fact]
    public void Chi_dung_lai_run_Succeeded_cung_model_va_cung_phien_ban_prompt()
    {
        var succeeded = new AiAssessmentRun
        {
            Status = AiRunStatuses.Succeeded,
            Model = "claude-sonnet-5-5",
            PromptVersion = "v1",
        };

        Assert.True(succeeded.IsReusableFor("claude-sonnet-5-5", "v1"));

        // Khác model hoặc khác phiên bản prompt là một lần chạy KHÁC: kết quả của hai bộ prompt
        // không so sánh được, nên dùng lại sẽ làm số đo của NFR-22 lẫn vào nhau.
        Assert.False(succeeded.IsReusableFor("claude-opus-5-5", "v1"));
        Assert.False(succeeded.IsReusableFor("claude-sonnet-5-5", "v2"));
    }

    [Fact]
    public void Run_Failed_hoac_dang_chay_KHONG_duoc_dung_lai()
    {
        foreach (var status in new[]
            {
                AiRunStatuses.Queued, AiRunStatuses.Running, AiRunStatuses.Failed,
            })
        {
            var run = new AiAssessmentRun
            {
                Status = status,
                Model = "claude-sonnet-5-5",
                PromptVersion = "v1",
                Error = status == AiRunStatuses.Failed ? "lỗi" : null,
            };

            Assert.False(run.IsReusableFor("claude-sonnet-5-5", "v1"));
        }
    }

    [Fact]
    public void Run_Queued_va_Running_duoc_coi_la_dang_bay()
    {
        Assert.True(new AiAssessmentRun { Status = AiRunStatuses.Queued }.IsInFlight);
        Assert.True(new AiAssessmentRun { Status = AiRunStatuses.Running }.IsInFlight);
        Assert.False(new AiAssessmentRun { Status = AiRunStatuses.Succeeded }.IsInFlight);
    }

    // ── FR-AI-01 · Lỗi khi AI tắt và khi chưa nối nhà cung cấp là HAI mã ────────

    [Fact]
    public void AI_tat_va_chua_noi_nha_cung_cap_la_hai_ma_loi_khac_nhau()
    {
        // Tắt là một QUYẾT ĐỊNH của Admin; chưa nối là một việc chưa làm của người vận hành. Chỉ
        // một trong hai là thứ người dùng có thể nhờ ai đó sửa (CLAUDE.md §3.2).
        Assert.Equal(ErrorCodes.AiDisabledForTerm, AiErrors.AiDisabledForTerm(1).Code);
        Assert.Equal(ErrorCodes.AiProviderNotConfigured, AiErrors.AiProviderNotConfigured().Code);
        Assert.NotEqual(ErrorCodes.AiDisabledForTerm, ErrorCodes.AiProviderNotConfigured);
    }

    [Fact]
    public void Nhan_xet_da_xet_thi_KHONG_xet_lai()
    {
        var finding = new AiFinding
        {
            Status = AiFindingStatuses.Confirmed,
            FindingType = AiFindingTypes.Risk,
            Severity = AiFindingSeverities.Medium,
            Title = "x",
            Detail = "y",
            Evidence = "[]",
        };

        // Tỉ lệ Confirmed trên tổng đã xét là số đo của NFR-22, và nó không còn là một phép đo nếu
        // đổi được mỗi lần ai đó đổi ý.
        Assert.False(finding.IsOpen);
        Assert.True(AiFindingStatuses.IsReviewed(finding.Status));
        Assert.False(AiFindingStatuses.IsReviewed(AiFindingStatuses.Open));
    }

    /// <summary>Client chưa khai khoá — trạng thái mặc định ở máy dev.</summary>
    private sealed class NotConfiguredAiClient : IAiAssessmentClient
    {
        public bool IsConfigured => false;

        public string Model => "claude-sonnet-5-5";

        public Task<AiAssessmentResult> RunAsync(
            AiAssessmentRequest request,
            CancellationToken cancellationToken) =>
            Task.FromResult(AiAssessmentResult.Failure("chưa nối nhà cung cấp"));
    }
}
