using Microsoft.EntityFrameworkCore;
using TriAssess.Application.Common.Errors;
using TriAssess.Application.Evidence.Commands;
using TriAssess.Application.Evidence.Queries;
using TriAssess.Domain.Academic;
using TriAssess.Domain.Evidence;
using TriAssess.Domain.Identity;

namespace TriAssess.Application.UnitTests.Evidence;

/// <summary>
/// FR-EVD-04 và FR-EVD-08 · Finalize và huỷ finalize bộ minh chứng, cùng hai khoá của nó:
/// <c>LockAt</c> (BR-18) và niêm phong (BR-19).
/// </summary>
public sealed class SubmissionLifecycleTests : IDisposable
{
    private EvidenceFixture _fixture = new();

    /// <summary>Một bộ minh chứng đã có tài liệu — tiền đề của mọi test finalize.</summary>
    private void GiveOneArtifact(string tag = ArtifactTypeCodes.Report3) =>
        _fixture.Db.AddArtifact(_fixture.Submission.Id, _fixture.Leader.UserId, tag);

    // ── FR-EVD-04 · finalize ────────────────────────────────────────────────────

    [Fact]
    public async Task Finalize_chuyen_bo_sang_Finalized_va_ghi_ai_chot_luc_nao()
    {
        _fixture.AsLeader();
        GiveOneArtifact();

        var result = await _fixture.Finalize().Handle(
            new FinalizeSubmissionCommand(_fixture.Submission.Id), default);

        result.Status.Should().Be(SubmissionStatuses.Finalized);
        result.FinalizedAt.Should().Be(_fixture.Clock.UtcNow);
        result.FinalizedByStudentId.Should().Be(_fixture.Leader.UserId);
    }

    [Fact]
    public async Task Finalize_CHI_khoa_tai_lieu___commit_lay_luc_niem_phong()
    {
        // BR-18 · chụp commit sớm thì minh chứng code và bản demo lệch nhau: nhóm còn đẩy code tới
        // hạn nộp, và hội đồng phải thấy đúng commit mà bản demo chạy trên đó.
        _fixture.AsLeader();
        GiveOneArtifact();

        var result = await _fixture.Finalize().Handle(
            new FinalizeSubmissionCommand(_fixture.Submission.Id), default);

        result.CommitSha.Should().BeNull();
        _fixture.GitHub.HeadLookupCallCount.Should().Be(0);
    }

    [Fact]
    public async Task Finalize_mot_bo_RONG_bi_tu_choi()
    {
        _fixture.AsLeader();

        var act = () => _fixture.Finalize().Handle(
            new FinalizeSubmissionCommand(_fixture.Submission.Id), default);

        (await act.Should().ThrowAsync<BusinessRuleException>())
            .Which.Code.Should().Be(ErrorCodes.SubmissionEmpty);
    }

    [Fact]
    public async Task Thieu_tag_bat_buoc_KHONG_chan_finalize_nhung_duoc_bao_lai()
    {
        // FR-EVD-04 [v1.1] · bộ tag bắt buộc của từng mốc còn chưa chốt với GVHD (SRS §5.3 #22),
        // nên chặn theo một bộ đoán trước sẽ khoá nhóm khỏi việc nộp.
        _fixture.Db.AddRequiredArtifactTypes(
            _fixture.Round.Id, ArtifactTypeCodes.Report3, ArtifactTypeCodes.Slide);

        _fixture.AsLeader();
        GiveOneArtifact(ArtifactTypeCodes.Report3);

        var result = await _fixture.Finalize().Handle(
            new FinalizeSubmissionCommand(_fixture.Submission.Id), default);

        result.Status.Should().Be(SubmissionStatuses.Finalized);
        result.RequiredTags.Should().BeEquivalentTo([ArtifactTypeCodes.Report3, ArtifactTypeCodes.Slide]);
        result.MissingRequiredTags.Should().Equal(ArtifactTypeCodes.Slide);
    }

    [Fact]
    public async Task Finalize_hai_lan_bi_tu_choi()
    {
        _fixture.AsLeader();
        GiveOneArtifact();

        await _fixture.Finalize().Handle(new FinalizeSubmissionCommand(_fixture.Submission.Id), default);

        var act = () => _fixture.Finalize().Handle(
            new FinalizeSubmissionCommand(_fixture.Submission.Id), default);

        (await act.Should().ThrowAsync<ConflictException>())
            .Which.Code.Should().Be(ErrorCodes.SubmissionStateConflict);
    }

    [Fact]
    public async Task Da_Finalized_thi_khong_tai_them_tai_lieu()
    {
        _fixture.AsLeader();
        GiveOneArtifact();

        await _fixture.Finalize().Handle(new FinalizeSubmissionCommand(_fixture.Submission.Id), default);

        await using var pdf = EvidenceFixture.PdfStream();

        var act = () => _fixture.Upload().Handle(
            new UploadArtifactCommand(
                _fixture.Round.Id, _fixture.Team.Id, ArtifactTypeCodes.Slide,
                "slide.pdf", pdf, null, null),
            default);

        (await act.Should().ThrowAsync<ConflictException>())
            .Which.Code.Should().Be(ErrorCodes.SubmissionNotDraft);
    }

    // ── FR-EVD-08 · huỷ finalize ────────────────────────────────────────────────

    [Fact]
    public async Task Huy_finalize_dua_bo_ve_Draft_va_XOA_dau_finalize()
    {
        _fixture.AsLeader();
        GiveOneArtifact();

        await _fixture.Finalize().Handle(new FinalizeSubmissionCommand(_fixture.Submission.Id), default);

        var result = await _fixture.Unfinalize().Handle(
            new UnfinalizeSubmissionCommand(_fixture.Submission.Id), default);

        result.Status.Should().Be(SubmissionStatuses.Draft);
        result.FinalizedAt.Should().BeNull();
        result.FinalizedByStudentId.Should().BeNull();
        result.CanUpload.Should().BeTrue();
    }

    [Fact]
    public async Task Huy_finalize_mot_bo_dang_Draft_bi_tu_choi()
    {
        _fixture.AsLeader();

        var act = () => _fixture.Unfinalize().Handle(
            new UnfinalizeSubmissionCommand(_fixture.Submission.Id), default);

        (await act.Should().ThrowAsync<ConflictException>())
            .Which.Code.Should().Be(ErrorCodes.SubmissionStateConflict);
    }

    [Fact]
    public async Task Sau_khi_huy_finalize_thi_tai_len_duoc_tiep()
    {
        _fixture.AsLeader();
        GiveOneArtifact();

        await _fixture.Finalize().Handle(new FinalizeSubmissionCommand(_fixture.Submission.Id), default);
        await _fixture.Unfinalize().Handle(new UnfinalizeSubmissionCommand(_fixture.Submission.Id), default);

        await using var pdf = EvidenceFixture.PdfStream();

        var artifact = await _fixture.Upload().Handle(
            new UploadArtifactCommand(
                _fixture.Round.Id, _fixture.Team.Id, ArtifactTypeCodes.Slide,
                "slide.pdf", pdf, null, null),
            default);

        artifact.Version.Should().Be(1);
    }

    // ── BR-18 · hạn nộp ─────────────────────────────────────────────────────────

    [Fact]
    public async Task Qua_LockAt_thi_khong_tai_len_duoc_nua()
    {
        _fixture.AsLeader();
        _fixture.Clock.UtcNow = _fixture.Submission.LockAt!.Value.AddMinutes(1);

        await using var pdf = EvidenceFixture.PdfStream();

        var act = () => _fixture.Upload().Handle(
            new UploadArtifactCommand(
                _fixture.Round.Id, _fixture.Team.Id, ArtifactTypeCodes.Report3,
                "report.pdf", pdf, null, null),
            default);

        (await act.Should().ThrowAsync<LockedException>())
            .Which.Code.Should().Be(ErrorCodes.SubmissionLockPassed);
    }

    [Fact]
    public async Task Qua_LockAt_thi_khong_finalize_va_khong_huy_finalize_duoc()
    {
        _fixture.AsLeader();
        GiveOneArtifact();

        _fixture.Clock.UtcNow = _fixture.Submission.LockAt!.Value.AddMinutes(1);

        var finalize = () => _fixture.Finalize().Handle(
            new FinalizeSubmissionCommand(_fixture.Submission.Id), default);

        (await finalize.Should().ThrowAsync<LockedException>())
            .Which.Code.Should().Be(ErrorCodes.SubmissionLockPassed);

        var unfinalize = () => _fixture.Unfinalize().Handle(
            new UnfinalizeSubmissionCommand(_fixture.Submission.Id), default);

        (await unfinalize.Should().ThrowAsync<LockedException>())
            .Which.Code.Should().Be(ErrorCodes.SubmissionLockPassed);
    }

    [Fact]
    public async Task Dung_LUC_LockAt_da_la_qua_han()
    {
        // Biên là `>=`, không phải `>`: hạn nộp 00:00 nghĩa là 00:00 đã muộn.
        _fixture.AsLeader();
        _fixture.Clock.UtcNow = _fixture.Submission.LockAt!.Value;

        await using var pdf = EvidenceFixture.PdfStream();

        var act = () => _fixture.Upload().Handle(
            new UploadArtifactCommand(
                _fixture.Round.Id, _fixture.Team.Id, ArtifactTypeCodes.Report3,
                "report.pdf", pdf, null, null),
            default);

        await act.Should().ThrowAsync<LockedException>();
    }

    // ── BR-19 · đã niêm phong là chỉ đọc ───────────────────────────────────────

    [Fact]
    public async Task Bo_da_niem_phong_khong_nhan_bat_ky_duong_ghi_nao()
    {
        _fixture.Dispose();
        _fixture = new EvidenceFixture(submissionStatus: SubmissionStatuses.Sealed);
        _fixture.AsLeader();

        await using var pdf = EvidenceFixture.PdfStream();

        var upload = () => _fixture.Upload().Handle(
            new UploadArtifactCommand(
                _fixture.Round.Id, _fixture.Team.Id, ArtifactTypeCodes.Report3,
                "report.pdf", pdf, null, null),
            default);

        (await upload.Should().ThrowAsync<LockedException>())
            .Which.Code.Should().Be(ErrorCodes.SubmissionSealed);

        var finalize = () => _fixture.Finalize().Handle(
            new FinalizeSubmissionCommand(_fixture.Submission.Id), default);

        (await finalize.Should().ThrowAsync<LockedException>())
            .Which.Code.Should().Be(ErrorCodes.SubmissionSealed);

        var unfinalize = () => _fixture.Unfinalize().Handle(
            new UnfinalizeSubmissionCommand(_fixture.Submission.Id), default);

        (await unfinalize.Should().ThrowAsync<LockedException>())
            .Which.Code.Should().Be(ErrorCodes.SubmissionSealed);
    }

    [Fact]
    public async Task Niem_phong_duoc_bao_truoc_qua_han___ma_loi_noi_dung_viec()
    {
        // Thứ tự kiểm có nghĩa: một bộ đã niêm phong thì thông điệp đúng là "đã niêm phong", không
        // phải "quá hạn" — người dùng cần biết dữ liệu đã chốt, không chỉ biết mình nộp muộn.
        _fixture.Dispose();
        _fixture = new EvidenceFixture(submissionStatus: SubmissionStatuses.Sealed);
        _fixture.AsLeader();

        _fixture.Clock.UtcNow = _fixture.Submission.LockAt!.Value.AddDays(1);

        var act = () => _fixture.Finalize().Handle(
            new FinalizeSubmissionCommand(_fixture.Submission.Id), default);

        (await act.Should().ThrowAsync<LockedException>())
            .Which.Code.Should().Be(ErrorCodes.SubmissionSealed);
    }

    // ── Cửa sổ nộp chưa mở ──────────────────────────────────────────────────────

    [Fact]
    public async Task Moc_chua_cong_bo_lich_thi_nhom_chua_co_bo_minh_chung()
    {
        // Bộ minh chứng được tạo khi lịch được áp dụng (FR-SCH-06) — đó là lúc LockAt tính được.
        // Thông điệp phải nói điều đó thay vì "không tìm thấy".
        var term = _fixture.Db.AddTerm("SP27");
        var framework = _fixture.Db.AddFramework(code: "SE-EVD-NOWINDOW");

        var round = _fixture.Db.AddRound(
            term.Id,
            frameworkId: framework.Id,
            status: RoundStatuses.Draft);

        var leader = _fixture.Db.AddStudent("leader2@fpt.edu.vn");
        var team = _fixture.Db.AddTeam(term.Id, "FA26SE999", leaderStudentId: leader.UserId);

        _fixture.CurrentUser.UserId = leader.UserId;
        _fixture.CurrentUser.Roles = [RoleNames.Student];

        await using var pdf = EvidenceFixture.PdfStream();

        var act = () => _fixture.Upload().Handle(
            new UploadArtifactCommand(
                round.Id, team.Id, ArtifactTypeCodes.Report3, "report.pdf", pdf, null, null),
            default);

        (await act.Should().ThrowAsync<ConflictException>())
            .Which.Code.Should().Be(ErrorCodes.SubmissionWindowNotOpen);
    }

    // ── canUpload · field mà frontend dùng để khoá nút ──────────────────────────

    [Fact]
    public async Task canUpload_phan_anh_dung_ba_dieu_kien()
    {
        _fixture.AsLeader();

        (await _fixture.GetSubmission().Handle(
            new GetSubmissionQuery(_fixture.Round.Id, _fixture.Team.Id), default))
            .CanUpload.Should().BeTrue();

        GiveOneArtifact();
        await _fixture.Finalize().Handle(new FinalizeSubmissionCommand(_fixture.Submission.Id), default);

        (await _fixture.GetSubmission().Handle(
            new GetSubmissionQuery(_fixture.Round.Id, _fixture.Team.Id), default))
            .CanUpload.Should().BeFalse("bộ đã Finalized");

        await _fixture.Unfinalize().Handle(
            new UnfinalizeSubmissionCommand(_fixture.Submission.Id), default);

        _fixture.Clock.UtcNow = _fixture.Submission.LockAt!.Value.AddMinutes(1);

        (await _fixture.GetSubmission().Handle(
            new GetSubmissionQuery(_fixture.Round.Id, _fixture.Team.Id), default))
            .CanUpload.Should().BeFalse("đã quá LockAt");
    }

    [Fact]
    public async Task Bo_minh_chung_tra_ve_du_hai_danh_sach_tag()
    {
        _fixture.Db.AddRequiredArtifactTypes(
            _fixture.Round.Id, ArtifactTypeCodes.Report3, ArtifactTypeCodes.Slide);

        _fixture.AsLeader();

        var result = await _fixture.GetSubmission().Handle(
            new GetSubmissionQuery(_fixture.Round.Id, _fixture.Team.Id), default);

        result.RequiredTags.Should().HaveCount(2);
        result.MissingRequiredTags.Should().HaveCount(2);

        GiveOneArtifact(ArtifactTypeCodes.Report3);

        result = await _fixture.GetSubmission().Handle(
            new GetSubmissionQuery(_fixture.Round.Id, _fixture.Team.Id), default);

        result.MissingRequiredTags.Should().Equal(ArtifactTypeCodes.Slide);
    }

    public void Dispose() => _fixture.Dispose();
}
