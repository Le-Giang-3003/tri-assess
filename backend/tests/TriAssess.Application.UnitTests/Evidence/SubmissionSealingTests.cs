using Microsoft.EntityFrameworkCore;
using TriAssess.Domain.Evidence;
using TriAssess.Domain.Scheduling;

namespace TriAssess.Application.UnitTests.Evidence;

/// <summary>
/// FR-EVD-05 · Job niêm phong bộ minh chứng: chạy tại <c>LockAt</c>, idempotent, tự bù sau khởi
/// động lại, lỗi GitHub không chặn, và bỏ qua lượt đã huỷ.
/// </summary>
/// <remarks>
/// Đây là job mà <c>backend/CLAUDE.md</c> §2.4 xếp vào nhóm *"xứng đáng phức tạp"* — chỗ tranh
/// chấp đồng thời nguy hiểm nhất hệ thống. Vì vậy mỗi tiêu chí chấp nhận của FR-EVD-05 có một test
/// riêng ở đây, kể cả những tiêu chí nhìn qua tưởng hiển nhiên.
/// </remarks>
public sealed class SubmissionSealingTests : IDisposable
{
    private readonly EvidenceFixture _fixture = new();

    public SubmissionSealingTests() => _fixture.WithCouncilForTeam();

    /// <summary>Đẩy đồng hồ qua hạn nộp — điều kiện để job nhìn thấy bộ này.</summary>
    private void PassLockAt(TimeSpan? beyond = null) =>
        _fixture.Clock.UtcNow = _fixture.Submission.LockAt!.Value + (beyond ?? TimeSpan.FromMinutes(1));

    private async Task<Submission> ReloadSubmissionAsync()
    {
        _fixture.Db.Context.ChangeTracker.Clear();
        return await _fixture.Db.Context.Submissions.FirstAsync(s => s.Id == _fixture.Submission.Id);
    }

    // ── Chốt tại LockAt ─────────────────────────────────────────────────────────

    [Fact]
    public async Task Truoc_LockAt_thi_job_khong_cham_vao_bo_nao()
    {
        var result = await _fixture.Sealer().RunAsync(default);

        result.SealedCount.Should().Be(0);
        (await ReloadSubmissionAsync()).Status.Should().Be(SubmissionStatuses.Draft);
    }

    [Fact]
    public async Task Tai_LockAt_bo_con_Draft_duoc_chot_voi_IsAutoFinalized()
    {
        // FR-EVD-05 · leader chưa finalize thì job tự chốt, và cờ này nói rõ điều đó.
        _fixture.Db.AddArtifact(_fixture.Submission.Id, _fixture.Leader.UserId);
        PassLockAt();

        var result = await _fixture.Sealer().RunAsync(default);

        result.SealedCount.Should().Be(1);
        result.AutoFinalizedCount.Should().Be(1);

        var submission = await ReloadSubmissionAsync();

        submission.Status.Should().Be(SubmissionStatuses.Sealed);
        submission.SealedAt.Should().Be(_fixture.Clock.UtcNow);
        submission.IsAutoFinalized.Should().BeTrue();
    }

    [Fact]
    public async Task Bo_da_Finalized_duoc_chot_ma_KHONG_bi_danh_dau_tu_chot()
    {
        _fixture.Db.AddArtifact(_fixture.Submission.Id, _fixture.Leader.UserId);

        _fixture.Submission.Status = SubmissionStatuses.Finalized;
        _fixture.Submission.FinalizedAt = _fixture.Clock.UtcNow;
        _fixture.Submission.FinalizedByStudentId = _fixture.Leader.UserId;
        await _fixture.Db.Context.SaveChangesAsync();

        PassLockAt();

        var result = await _fixture.Sealer().RunAsync(default);

        result.SealedCount.Should().Be(1);
        result.AutoFinalizedCount.Should().Be(0);
        (await ReloadSubmissionAsync()).IsAutoFinalized.Should().BeFalse();
    }

    // ── NFR-09 · idempotent và tự bù ────────────────────────────────────────────

    [Fact]
    public async Task Chay_lai_KHONG_cham_vao_bo_da_niem_phong()
    {
        _fixture.Db.AddArtifact(_fixture.Submission.Id, _fixture.Leader.UserId);
        PassLockAt();

        var first = await _fixture.Sealer().RunAsync(default);
        var sealedAt = (await ReloadSubmissionAsync()).SealedAt;

        _fixture.Clock.Advance(TimeSpan.FromMinutes(5));

        var second = await _fixture.Sealer().RunAsync(default);

        first.SealedCount.Should().Be(1);
        second.SealedCount.Should().Be(0, "job phải idempotent (NFR-09)");
        (await ReloadSubmissionAsync()).SealedAt.Should().Be(sealedAt);
    }

    [Fact]
    public async Task He_thong_tat_nhieu_ngay_thi_lan_chay_dau_bu_het_phan_bi_bo()
    {
        // NFR-09 · điều kiện là `LockAt <= now`, không phải "LockAt nằm trong 5 phút vừa qua".
        _fixture.Db.AddArtifact(_fixture.Submission.Id, _fixture.Leader.UserId);
        PassLockAt(TimeSpan.FromDays(2));

        var result = await _fixture.Sealer().RunAsync(default);

        result.SealedCount.Should().Be(1);
    }

    [Fact]
    public async Task Bo_khong_co_LockAt_bi_bo_qua()
    {
        // LockAt null nghĩa là nhóm chưa có lịch, nên chưa có hạn nào để niêm phong.
        _fixture.Submission.LockAt = null;
        await _fixture.Db.Context.SaveChangesAsync();

        _fixture.Clock.Advance(TimeSpan.FromDays(30));

        (await _fixture.Sealer().RunAsync(default)).SealedCount.Should().Be(0);
    }

    // ── FR-EVD-05 [v1.1] · IsIncomplete ────────────────────────────────────────

    [Fact]
    public async Task Chua_nop_gi_thi_VAN_duoc_niem_phong_voi_IsIncomplete()
    {
        // FR-EVD-05 [v1.1] · phiếu v1.1: "its evidence set is sealed as incomplete and the
        // submission claim is marked failed". Nhóm VẪN giữ lượt review.
        PassLockAt();

        var result = await _fixture.Sealer().RunAsync(default);

        result.SealedCount.Should().Be(1);
        result.IncompleteCount.Should().Be(1);

        var submission = await ReloadSubmissionAsync();

        submission.Status.Should().Be(SubmissionStatuses.Sealed);
        submission.IsIncomplete.Should().BeTrue();

        // Nhóm vẫn giữ lượt review — đó là phần quan trọng nhất của tiêu chí này.
        (await _fixture.Db.Context.ReviewSessions
            .CountAsync(s => s.TeamId == _fixture.Team.Id
                && s.Status != ReviewSessionStatuses.Cancelled))
            .Should().Be(1);
    }

    [Fact]
    public async Task Thieu_mot_tag_bat_buoc_thi_bi_danh_dau_IsIncomplete()
    {
        _fixture.Db.AddRequiredArtifactTypes(
            _fixture.Round.Id, ArtifactTypeCodes.Report3, ArtifactTypeCodes.Slide);

        _fixture.Db.AddArtifact(
            _fixture.Submission.Id, _fixture.Leader.UserId, ArtifactTypeCodes.Report3);

        PassLockAt();

        var result = await _fixture.Sealer().RunAsync(default);

        result.IncompleteCount.Should().Be(1);
        (await ReloadSubmissionAsync()).IsIncomplete.Should().BeTrue();
    }

    [Fact]
    public async Task Du_moi_tag_bat_buoc_thi_KHONG_bi_danh_dau()
    {
        _fixture.Db.AddRequiredArtifactTypes(
            _fixture.Round.Id, ArtifactTypeCodes.Report3, ArtifactTypeCodes.Slide);

        _fixture.Db.AddArtifact(
            _fixture.Submission.Id, _fixture.Leader.UserId, ArtifactTypeCodes.Report3);

        _fixture.Db.AddArtifact(
            _fixture.Submission.Id, _fixture.Leader.UserId, ArtifactTypeCodes.Slide);

        PassLockAt();

        var result = await _fixture.Sealer().RunAsync(default);

        result.IncompleteCount.Should().Be(0);
        (await ReloadSubmissionAsync()).IsIncomplete.Should().BeFalse();
    }

    [Fact]
    public async Task Moc_khong_khai_tag_bat_buoc_nao_thi_chi_can_nop_mot_thu()
    {
        // ⚠ SRS §5.3 #22 — bộ tag bắt buộc của từng mốc chưa chốt, nên mốc mới KHÔNG tự có tag nào.
        _fixture.Db.AddArtifact(_fixture.Submission.Id, _fixture.Leader.UserId);
        PassLockAt();

        var result = await _fixture.Sealer().RunAsync(default);

        result.IncompleteCount.Should().Be(0);
    }

    // ── BR-18 · chụp HEAD SHA tại niêm phong ───────────────────────────────────

    [Fact]
    public async Task Niem_phong_chup_HEAD_SHA_cua_nhanh_mac_dinh()
    {
        _fixture.Db.AddTeamRepository(_fixture.Team.Id, _fixture.Leader.UserId);
        _fixture.Db.AddArtifact(_fixture.Submission.Id, _fixture.Leader.UserId);

        _fixture.GitHub.HeadCommitSha = new string('c', 40);
        PassLockAt();

        var result = await _fixture.Sealer().RunAsync(default);

        result.CommitShaCapturedCount.Should().Be(1);
        (await ReloadSubmissionAsync()).CommitSha.Should().Be(new string('c', 40));
        _fixture.GitHub.HeadLookupCallCount.Should().Be(1);
    }

    [Fact]
    public async Task Nhom_chua_khai_repository_thi_CommitSha_null_va_van_niem_phong()
    {
        _fixture.Db.AddArtifact(_fixture.Submission.Id, _fixture.Leader.UserId);
        PassLockAt();

        var result = await _fixture.Sealer().RunAsync(default);

        result.SealedCount.Should().Be(1);
        result.CommitShaCapturedCount.Should().Be(0);
        (await ReloadSubmissionAsync()).CommitSha.Should().BeNull();
        _fixture.GitHub.HeadLookupCallCount.Should().Be(0);
    }

    // ── NFR-10 · lỗi GitHub KHÔNG chặn niêm phong ──────────────────────────────

    [Fact]
    public async Task GitHub_tra_null_thi_van_niem_phong_voi_CommitSha_null()
    {
        _fixture.Db.AddTeamRepository(_fixture.Team.Id, _fixture.Leader.UserId);
        _fixture.Db.AddArtifact(_fixture.Submission.Id, _fixture.Leader.UserId);

        _fixture.GitHub.HeadCommitSha = null;
        PassLockAt();

        var result = await _fixture.Sealer().RunAsync(default);

        result.SealedCount.Should().Be(1);
        result.CommitShaCapturedCount.Should().Be(0);
        (await ReloadSubmissionAsync()).Status.Should().Be(SubmissionStatuses.Sealed);
    }

    [Fact]
    public async Task GitHub_NEM_exception_thi_van_niem_phong()
    {
        // Lưới an toàn cho một hiện thực tương lai phá cam kết "không bao giờ ném" của
        // IGitHubRepositoryClient — vì hậu quả là niêm phong của cả kỳ bị chặn (NFR-10).
        _fixture.Db.AddTeamRepository(_fixture.Team.Id, _fixture.Leader.UserId);
        _fixture.Db.AddArtifact(_fixture.Submission.Id, _fixture.Leader.UserId);

        _fixture.GitHub.ThrowOnHeadLookup = true;
        PassLockAt();

        var result = await _fixture.Sealer().RunAsync(default);

        result.SealedCount.Should().Be(1);
        (await ReloadSubmissionAsync()).CommitSha.Should().BeNull();
    }

    // ── Bỏ qua lượt đã huỷ ─────────────────────────────────────────────────────

    [Fact]
    public async Task Luot_review_da_HUY_thi_bo_minh_chung_bi_bo_qua()
    {
        var session = await _fixture.Db.Context.ReviewSessions
            .FirstAsync(s => s.TeamId == _fixture.Team.Id);

        session.Status = ReviewSessionStatuses.Cancelled;
        session.CancellationReason = "Nhóm xin hoãn";
        await _fixture.Db.Context.SaveChangesAsync();

        _fixture.Db.AddArtifact(_fixture.Submission.Id, _fixture.Leader.UserId);
        PassLockAt();

        var result = await _fixture.Sealer().RunAsync(default);

        result.SealedCount.Should().Be(0);
        result.SkippedCancelledCount.Should().Be(1);
        (await ReloadSubmissionAsync()).Status.Should().Be(SubmissionStatuses.Draft);
    }

    [Fact]
    public async Task Nhom_chua_co_luot_review_nao_thi_bo_qua()
    {
        _fixture.Db.Context.ReviewSessions.RemoveRange(
            _fixture.Db.Context.ReviewSessions.Where(s => s.TeamId == _fixture.Team.Id));

        await _fixture.Db.Context.SaveChangesAsync();

        PassLockAt();

        var result = await _fixture.Sealer().RunAsync(default);

        result.SealedCount.Should().Be(0);
        result.SkippedCancelledCount.Should().Be(1);
    }

    // ── Sau niêm phong ─────────────────────────────────────────────────────────

    [Fact]
    public async Task Sau_niem_phong_nhan_Final_dong_bang_o_ban_moi_nhat_luc_do()
    {
        // BR-19 · bản được CHẤM là bản mới nhất tại thời điểm niêm phong. Sau đó Latest có thể
        // khác Final, và đó chính là thông tin hội đồng cần.
        _fixture.Db.AddArtifact(
            _fixture.Submission.Id, _fixture.Leader.UserId,
            createdAt: _fixture.Clock.UtcNow.AddHours(-2));

        PassLockAt();
        await _fixture.Sealer().RunAsync(default);

        // Một bản được thêm SAU khi niêm phong (chỉ xảy ra do dữ liệu cũ hoặc một đường ghi khác).
        _fixture.Db.AddArtifact(
            _fixture.Submission.Id, _fixture.Leader.UserId,
            createdAt: _fixture.Clock.UtcNow.AddHours(1));

        _fixture.AsCouncilMember();

        var submission = await _fixture.GetSubmission().Handle(
            new Application.Evidence.Queries.GetSubmissionQuery(
                _fixture.Round.Id, _fixture.Team.Id),
            default);

        submission.Artifacts.Single(a => a.Version == 1).IsFinal.Should().BeTrue();
        submission.Artifacts.Single(a => a.Version == 2).IsFinal.Should().BeFalse();
        submission.Artifacts.Single(a => a.Version == 2).IsLatestOfTag.Should().BeTrue();
    }

    [Fact]
    public async Task Niem_phong_mo_cua_so_so_use_case___USE_CASES_LOCKED()
    {
        // FR-REG-06 · điều kiện này trước đây không kiểm được vì bảng Submissions chưa có; nay
        // UseCaseEditWindow đọc thật, và đây là test nghiệm thu nó.
        _fixture.Db.AddArtifact(_fixture.Submission.Id, _fixture.Leader.UserId);

        var editWindow = new Application.Registration.Common.UseCaseEditWindow(_fixture.Db.Context);

        (await editWindow.FindSealedAtAsync(_fixture.Team.Id, default)).Should().BeNull();

        PassLockAt();
        await _fixture.Sealer().RunAsync(default);

        var sealedAt = await editWindow.FindSealedAtAsync(_fixture.Team.Id, default);

        sealedAt.Should().Be(_fixture.Clock.UtcNow);

        var act = () => editWindow.EnsureEditableAsync(_fixture.Team.Id, default);

        (await act.Should().ThrowAsync<Application.Common.Errors.LockedException>())
            .Which.Code.Should().Be(Application.Common.Errors.ErrorCodes.UseCasesLocked);
    }

    public void Dispose() => _fixture.Dispose();
}
