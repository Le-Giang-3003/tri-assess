using Microsoft.Extensions.Options;
using TriAssess.Application.AiAssessment.Common;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Common.Options;
using TriAssess.Application.UnitTests.TestKit;
using TriAssess.Domain.Academic;
using TriAssess.Domain.Evidence;
using TriAssess.Domain.Framework;

namespace TriAssess.Application.UnitTests.Ai;

/// <summary>
/// FR-AI-02 · Hồ sơ gửi cho nhà cung cấp LLM mang NỘI DUNG tài liệu đã niêm phong, đã lọc dữ liệu
/// cá nhân (NFR-26) và đã cắt theo hai trần của <see cref="AiOptions"/>.
/// </summary>
/// <remarks>
/// <para>
/// <b>Việc lọc phải chạy SAU khi trích.</b> Trước đợt này <c>Excerpt</c> luôn <c>null</c> nên phép
/// lọc chỉ gặp tên file; nay nó gặp cả thân tài liệu, tức con đường rò rỉ dữ liệu cá nhân lớn nhất
/// của module. Test đầu tiên dưới đây là test giữ điều đó.
/// </para>
/// <para>
/// <b>Hai trần có hai lý do khác nhau</b>, nên có hai test: trần từng tài liệu giữ cho một Report 3
/// không chiếm hết prompt, còn trần tổng giữ cho một mốc đòi sáu tag tài liệu không ăn hết hạn mức
/// token của cả mốc (NFR-27).
/// </para>
/// </remarks>
public sealed class AiPromptDocumentTests : IDisposable
{
    private readonly TestDatabase _db = new();
    private readonly RecordingTextExtractor _extractor = new();

    private readonly int _submissionId;
    private readonly int _studentId;
    private readonly int _frameworkId;
    private readonly AiSubmissionContext _submission;

    public AiPromptDocumentTests()
    {
        var term = _db.AddTerm();
        var framework = _db.AddFramework(status: FrameworkStatuses.Published);
        var claim = _db.AddClaim(framework.Id, code: "TC3");
        _db.AddDerivedSource(claim.Id, checkKey: FrameworkCheckKeys.AiSrsProductMatch);

        var round = _db.AddRound(term.Id, frameworkId: framework.Id);
        var student = _db.AddStudent("leader@fpt.edu.vn", "SE170001");
        var team = _db.AddTeam(term.Id, leaderStudentId: student.UserId);
        var submission = _db.AddSubmission(team.Id, round.Id, SubmissionStatuses.Sealed);

        _studentId = student.UserId;
        _frameworkId = framework.Id;
        _submissionId = submission.Id;

        _submission = new AiSubmissionContext(
            submission.Id,
            team.Id,
            round.Id,
            term.Id,
            framework.Id,
            SubmissionStatuses.Sealed,
            CommitSha: new string('a', 40),
            AiEnabled: true);
    }

    public void Dispose() => _db.Dispose();

    // ── NFR-26 · lọc SAU khi trích ───────────────────────────────────────────────

    [Fact]
    public async Task Noi_dung_trich_duoc_loc_du_lieu_ca_nhan()
    {
        AddArtifact(ArtifactTypeCodes.Report3, "Report3.docx");
        _extractor.Text = "Tác giả SE170001, liên hệ sinhvien@fpt.edu.vn về mục 3.2.";

        var request = await BuildAsync();

        var excerpt = Assert.Single(request!.Documents).Excerpt;

        Assert.NotNull(excerpt);
        Assert.DoesNotContain("SE170001", excerpt);
        Assert.DoesNotContain("sinhvien@fpt.edu.vn", excerpt);

        // Phần còn lại của câu phải giữ nguyên: nếu phép lọc xoá cả câu thì model mất luôn thông
        // tin nó cần để đối chiếu, và kiểm ai.srs_product_match thành vô nghĩa.
        Assert.Contains("về mục 3.2", excerpt);
        Assert.Contains("[mã sinh viên đã ẩn]", excerpt);
        Assert.Contains("[email đã ẩn]", excerpt);
    }

    // ── Hai trần của AiOptions ───────────────────────────────────────────────────

    [Fact]
    public async Task Tran_tung_tai_lieu_duoc_truyen_xuong_bo_trich()
    {
        AddArtifact(ArtifactTypeCodes.Report3, "Report3.docx");

        await BuildAsync(new AiOptions { MaxDocumentChars = 1_234, MaxTotalDocumentChars = 100_000 });

        // Cắt phải xảy ra TRONG lúc đọc, nên trần đi xuống hiện thực chứ không phải cắt sau khi đã
        // nạp cả tài liệu vào bộ nhớ.
        Assert.Equal(1_234, Assert.Single(_extractor.Calls).MaxChars);
    }

    [Fact]
    public async Task Tran_tong_het_thi_tai_lieu_sau_di_tiep_voi_excerpt_null()
    {
        AddArtifact(ArtifactTypeCodes.Report3, "Report3.docx");
        AddArtifact(ArtifactTypeCodes.TestReport, "TestReport.md");

        _extractor.Text = new string('x', 50);

        var request = await BuildAsync(new AiOptions
        {
            MaxDocumentChars = 50,
            MaxTotalDocumentChars = 50,
        });

        // Tài liệu đầu dùng hết hạn mức tổng; tài liệu sau vẫn CÓ MẶT trong hồ sơ, chỉ không có
        // nội dung — y như một định dạng không đọc được, nên BR-34 xử lý nó bằng cùng một đường.
        Assert.Equal(2, request!.Documents.Count);
        Assert.Single(request.Documents, d => d.Excerpt is not null);
        Assert.Single(request.Documents, d => d.Excerpt is null);
    }

    // ── Tài liệu không có file ───────────────────────────────────────────────────

    [Fact]
    public async Task Tai_lieu_lien_ket_ngoai_khong_goi_bo_trich()
    {
        _db.AddArtifact(
            _submissionId,
            _studentId,
            ArtifactTypeCodes.TestReport,
            externalUrl: "https://github.com/team/repo");

        var request = await BuildAsync();

        // Không có StorageKey thì hệ thống không giữ bản nào để đọc. Gọi bộ trích với khoá rỗng
        // chỉ sinh ra một log cảnh báo cho một trạng thái hoàn toàn hợp lệ.
        Assert.Empty(_extractor.Calls);
        Assert.Null(Assert.Single(request!.Documents).Excerpt);
    }

    [Fact]
    public async Task Chi_ban_moi_nhat_cua_moi_tag_duoc_gui()
    {
        AddArtifact(ArtifactTypeCodes.Report3, "Report3_v1.docx", version: 1);
        AddArtifact(ArtifactTypeCodes.Report3, "Report3_v2.docx", version: 2);

        var request = await BuildAsync();

        // Gửi cả lịch sử nghĩa là model đối chiếu tài liệu với một bản nhóm đã thay.
        Assert.Single(request!.Documents);
        Assert.Contains("Report3_v2.docx", Assert.Single(request.Documents).FileName);
        Assert.Single(_extractor.Calls);
    }

    // ── BR-34 · không hỏi model câu không thể trả lời ────────────────────────────

    [Fact]
    public async Task Khong_co_noi_dung_tai_lieu_thi_kiem_dua_tren_tai_lieu_bi_bo()
    {
        // Không nộp tài liệu nào: hỏi "SRS có khớp sản phẩm không" chỉ mời model bịa.
        var request = await BuildAsync();

        Assert.Empty(request!.Checks);
    }

    [Fact]
    public async Task Co_noi_dung_tai_lieu_thi_giu_kiem_dua_tren_tai_lieu()
    {
        AddArtifact(ArtifactTypeCodes.Report3, "Report3.docx");

        var request = await BuildAsync();

        Assert.Equal(FrameworkCheckKeys.AiSrsProductMatch, Assert.Single(request!.Checks).CheckKey);
    }

    [Fact]
    public async Task Danh_sach_code_rong_thi_kiem_usecase_co_code_bi_bo()
    {
        // Ca đã đo: danh sách file rỗng mà model vẫn trả dương tính vì trích tên tài liệu.
        var codeClaim = _db.AddClaim(_frameworkId, code: "B1");
        _db.AddDerivedSource(codeClaim.Id, checkKey: FrameworkCheckKeys.AiUseCaseCodeFound);
        AddArtifact(ArtifactTypeCodes.Report3, "Report3.docx");

        var request = await BuildAsync();

        Assert.DoesNotContain(request!.Checks, c => c.CheckKey == FrameworkCheckKeys.AiUseCaseCodeFound);
        Assert.Contains(request.Checks, c => c.CheckKey == FrameworkCheckKeys.AiSrsProductMatch);
    }

    // ── Helper ───────────────────────────────────────────────────────────────────

    private void AddArtifact(string artifactTypeCode, string fileName, int? version = null) =>
        _db.AddArtifact(_submissionId, _studentId, artifactTypeCode, version, fileName);

    private Task<AiAssessmentRequest?> BuildAsync(AiOptions? options = null)
    {
        var builder = new AiPromptBuilder(
            _db.Context, _extractor, Options.Create(options ?? new AiOptions()));

        return builder.BuildAsync(_submission, maxTokens: 8_000, default);
    }

    /// <summary>
    /// Bộ trích giả: ghi lại từng lời gọi và trả về một chuỗi dựng sẵn.
    /// </summary>
    /// <remarks>
    /// Ghi lại <c>MaxChars</c> chứ không chỉ trả nội dung, vì phần đáng kiểm ở tầng Application là
    /// <b>trần nào được truyền xuống</b> — bản thân việc đọc <c>.docx</c> đã có test riêng ở
    /// <see cref="DocumentTextExtractorTests"/>.
    /// </remarks>
    private sealed class RecordingTextExtractor : IDocumentTextExtractor
    {
        public string? Text { get; set; } = "Nội dung tài liệu.";

        public List<(string StorageKey, string? Extension, int MaxChars)> Calls { get; } = [];

        public Task<string?> ExtractAsync(
            string storageKey,
            string? extension,
            int maxChars,
            CancellationToken cancellationToken)
        {
            Calls.Add((storageKey, extension, maxChars));

            return Task.FromResult(Text);
        }
    }
}
