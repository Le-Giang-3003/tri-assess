using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using TriAssess.Application.Academic.Commands;
using TriAssess.Application.Academic.Queries;
using TriAssess.Application.Common.Errors;
using TriAssess.Application.UnitTests.TestKit;
using TriAssess.Domain.Academic;
using TriAssess.Domain.Evidence;
using TriAssess.Domain.Framework;
using TriAssess.Domain.Identity;
using TriAssess.Domain.SystemConfig;

namespace TriAssess.Application.UnitTests.Academic;

/// <summary>
/// FR-ACD-09 [v1.1] · Clone chuỗi mốc của kỳ trước sang một kỳ mới.
/// </summary>
/// <remarks>
/// <para>
/// FR-ACD-09 là điều kiện tiên quyết của mục tiêu thứ hai của đề tài: trường chạy pilot kỳ sau với
/// quy định có thể đã đổi. Nghiệm thu NFR-21 là dựng được chuỗi 5 mốc của Fall 2026 <b>và</b> một
/// chuỗi có số mốc khác, CHỈ bằng cấu hình — test cuối file làm đúng việc đó.
/// </para>
/// <para>
/// Ba thứ dễ làm sai nhất đều có test riêng: cái gì KHÔNG được clone, <c>SourceRoundId</c> phải
/// được ÁNH XẠ LẠI sang kỳ đích, và kỳ đích phải chưa có mốc nào.
/// </para>
/// </remarks>
public sealed class TermCloneTests : IDisposable
{
    private readonly TestDatabase _db = new();
    private readonly FakeClock _clock = FakeClock.At(2026, 10, 23, 10);
    private readonly FakeCurrentUser _currentUser;

    public TermCloneTests()
    {
        // Người thực hiện phải là một tài khoản THẬT: TermClones.ClonedByUserId là khoá ngoại tới
        // Users, và FR-ACD-09 yêu cầu ghi lại ai đã clone.
        var programManager = _db.AddUser("pm@fpt.edu.vn", roleId: RoleNames.Ids.ProgramManager);
        _currentUser = new FakeCurrentUser { UserId = programManager.Id, IpAddress = "10.0.0.7" };
    }

    private CloneTermRoundsCommandHandler Clone() => new(_db.Context, _currentUser, _clock);
    private GetCloneRoundsPreviewQueryHandler Preview() => new(_db.Context);

    /// <summary>
    /// Dựng chuỗi 5 mốc của Fall 2026 (SRS §5.5.3) trong một kỳ, kèm tài liệu bắt buộc ở mốc đầu.
    /// </summary>
    private (Term Term, IReadOnlyList<AssessmentRound> Rounds) SeedFallChain(string code = "FA26")
    {
        var term = _db.AddTerm(code);
        var rounds = new List<AssessmentRound>();
        var sequence = 1;

        foreach (var milestoneType in MilestoneTypes.WithOwnFramework)
        {
            var framework = _db.AddFramework(milestoneType, code: $"SE-{milestoneType}");

            rounds.Add(_db.AddRound(
                term.Id,
                milestoneType,
                sequence++,
                framework.Id,
                slotRegistrationDeadline: new DateTime(2026, 10, 1, 17, 0, 0, DateTimeKind.Utc)));
        }

        // Mốc thứ 5 là Council 2: không có khung, trỏ về Council 1.2 (mốc binding thứ 4).
        rounds.Add(_db.AddRound(
            term.Id,
            MilestoneTypes.SecondDefense,
            sequence,
            sourceRoundId: rounds[3].Id,
            slotRegistrationDeadline: new DateTime(2026, 12, 1, 17, 0, 0, DateTimeKind.Utc)));

        _db.Context.RoundRequiredArtifactTypes.Add(new RoundRequiredArtifactType
        {
            RoundId = rounds[0].Id,
            ArtifactTypeCode = ArtifactTypeCodes.Slide,
        });

        _db.Context.SaveChanges();

        return (term, rounds);
    }

    [Fact]
    public async Task Clone_mang_theo_loai_moc_thu_tu_tham_so_vai_hoi_dong_va_tai_lieu_bat_buoc()
    {
        var (source, _) = SeedFallChain();
        var target = _db.AddTerm("SP27");

        var result = await Clone().Handle(
            new CloneTermRoundsCommand(target.Id, source.Id, FrameworkStrategies.KeepVersion), default);

        result.CreatedRounds.Should().HaveCount(5);
        result.CreatedRounds.Select(r => r.Sequence).Should().Equal([1, 2, 3, 4, 5]);
        result.CreatedRounds.Select(r => r.MilestoneType).Should().Equal(
        [
            MilestoneTypes.ScopeReview,
            MilestoneTypes.DesignReview,
            MilestoneTypes.EligibilityCommittee,
            MilestoneTypes.DefenseCommittee,
            MilestoneTypes.SecondDefense,
        ]);

        result.CreatedRounds.Should().OnlyContain(r => r.CouncilRoles.Count > 0);

        result.CreatedRounds[0].RequiredArtifactTypes.Should().Equal([ArtifactTypeCodes.Slide]);

        // OutcomeMode và ReviewerPolicy là cấu hình, phải đi theo.
        result.CreatedRounds[2].OutcomeMode.Should().Be(OutcomeModes.ClaimCeiling);
        result.CreatedRounds[1].ReviewerPolicy.Should().Be(ReviewerPolicies.KeepAtLeastOne);
    }

    [Fact]
    public async Task Clone_KHONG_mang_theo_ngay_han_va_moi_moc_ve_Draft()
    {
        var (source, _) = SeedFallChain();
        var target = _db.AddTerm("SP27");

        var result = await Clone().Handle(
            new CloneTermRoundsCommand(target.Id, source.Id, FrameworkStrategies.KeepVersion), default);

        result.CreatedRounds.Should().OnlyContain(r => r.Status == RoundStatuses.Draft);

        result.CreatedRounds.Should().OnlyContain(r => r.SlotRegistrationDeadline == null,
            "hạn của kỳ cũ áp vào kỳ mới là một hạn đã trôi qua — FR-ACD-09 để trống mọi cột thời gian");
    }

    [Fact]
    public async Task SourceRoundId_cua_moc_SecondDefense_duoc_anh_xa_LAI_sang_ky_dich()
    {
        var (source, sourceRounds) = SeedFallChain();
        var target = _db.AddTerm("SP27");

        var result = await Clone().Handle(
            new CloneTermRoundsCommand(target.Id, source.Id, FrameworkStrategies.KeepVersion), default);

        var clonedSecondDefense = result.CreatedRounds.Single(
            r => r.MilestoneType == MilestoneTypes.SecondDefense);

        var clonedBinding = result.CreatedRounds.Single(
            r => r.MilestoneType == MilestoneTypes.DefenseCommittee);

        clonedSecondDefense.SourceRoundId.Should().Be(clonedBinding.Id);

        clonedSecondDefense.SourceRoundId.Should().NotBe(sourceRounds[3].Id,
            "trỏ sang kỳ cũ sẽ làm Council 2 của kỳ mới lấy hạng mục của kỳ trước");

        // Và mốc đích phải thuộc đúng kỳ đích.
        var reloaded = await _db.Context.AssessmentRounds
            .AsNoTracking()
            .FirstAsync(r => r.Id == clonedSecondDefense.SourceRoundId);

        reloaded.TermId.Should().Be(target.Id);
    }

    [Fact]
    public async Task Ky_dich_da_co_moc_thi_bi_TARGET_TERM_HAS_ROUNDS()
    {
        var (source, _) = SeedFallChain();
        var target = _db.AddTerm("SP27");
        var framework = _db.AddFramework(code: "SE-OTHER");
        _db.AddRound(target.Id, frameworkId: framework.Id);

        var act = () => Clone().Handle(
            new CloneTermRoundsCommand(target.Id, source.Id, FrameworkStrategies.KeepVersion), default);

        var error = await act.Should().ThrowAsync<ConflictException>();
        error.Which.Code.Should().Be(ErrorCodes.TargetTermHasRounds);
    }

    [Fact]
    public async Task Ky_nguon_chua_co_moc_thi_bi_SOURCE_TERM_HAS_NO_ROUNDS()
    {
        var source = _db.AddTerm("FA26");
        var target = _db.AddTerm("SP27");

        var act = () => Clone().Handle(
            new CloneTermRoundsCommand(target.Id, source.Id, FrameworkStrategies.KeepVersion), default);

        var error = await act.Should().ThrowAsync<BusinessRuleException>();
        error.Which.Code.Should().Be(ErrorCodes.SourceTermHasNoRounds);
    }

    [Fact]
    public async Task Moi_ky_chi_duoc_clone_vao_dung_MOT_lan()
    {
        var (source, _) = SeedFallChain();
        var target = _db.AddTerm("SP27");

        await Clone().Handle(
            new CloneTermRoundsCommand(target.Id, source.Id, FrameworkStrategies.KeepVersion), default);

        var act = () => Clone().Handle(
            new CloneTermRoundsCommand(target.Id, source.Id, FrameworkStrategies.KeepVersion), default);

        // Lần hai bị chặn bởi chính luật "kỳ đích phải chưa có mốc", và nếu lần kiểm đó bị vượt
        // qua thì unique index UX_TermClones_TargetTermId chặn tiếp.
        await act.Should().ThrowAsync<ConflictException>();
    }

    // ── Chiến lược chọn khung ───────────────────────────────────────────────────

    [Fact]
    public async Task KeepVersion_giu_dung_phien_ban_khung_cua_ky_nguon()
    {
        var source = _db.AddTerm("FA26");
        var v1 = _db.AddFramework(MilestoneTypes.ScopeReview, "SE-REVIEW-1", version: 1);
        _db.AddFramework(MilestoneTypes.ScopeReview, "SE-REVIEW-1", version: 2);
        _db.AddRound(source.Id, frameworkId: v1.Id);

        var target = _db.AddTerm("SP27");

        var result = await Clone().Handle(
            new CloneTermRoundsCommand(target.Id, source.Id, FrameworkStrategies.KeepVersion), default);

        result.CreatedRounds.Single().Framework!.Version.Should().Be(1,
            "kết quả hai kỳ so sánh được với nhau khi dùng cùng phiên bản khung");
    }

    [Fact]
    public async Task LatestPublished_tro_sang_phien_ban_moi_nhat_da_Published()
    {
        var source = _db.AddTerm("FA26");
        var v1 = _db.AddFramework(MilestoneTypes.ScopeReview, "SE-REVIEW-1", version: 1);
        var v2 = _db.AddFramework(MilestoneTypes.ScopeReview, "SE-REVIEW-1", version: 2);
        _db.AddRound(source.Id, frameworkId: v1.Id);

        var target = _db.AddTerm("SP27");

        var result = await Clone().Handle(
            new CloneTermRoundsCommand(target.Id, source.Id, FrameworkStrategies.LatestPublished), default);

        result.CreatedRounds.Single().Framework!.Id.Should().Be(v2.Id);
    }

    [Fact]
    public async Task LatestPublished_KHONG_BAO_GIO_tro_sang_khung_con_Draft()
    {
        var source = _db.AddTerm("FA26");
        var published = _db.AddFramework(MilestoneTypes.ScopeReview, "SE-REVIEW-1", version: 1);
        _db.AddFramework(MilestoneTypes.ScopeReview, "SE-REVIEW-1", version: 2,
            status: FrameworkStatuses.Draft);
        _db.AddRound(source.Id, frameworkId: published.Id);

        var target = _db.AddTerm("SP27");

        var result = await Clone().Handle(
            new CloneTermRoundsCommand(target.Id, source.Id, FrameworkStrategies.LatestPublished), default);

        result.CreatedRounds.Single().Framework!.Version.Should().Be(1,
            "BR-21: khung Draft còn sửa được nên quyết định dựa trên nó không truy vết được");
    }

    [Fact]
    public async Task LatestPublished_ma_khong_con_phien_ban_Published_nao_thi_bao_loi_ro_rang()
    {
        var source = _db.AddTerm("FA26");
        var framework = _db.AddFramework(MilestoneTypes.ScopeReview, "SE-REVIEW-1");
        _db.AddRound(source.Id, frameworkId: framework.Id);

        // Khung bị archive sau khi kỳ nguồn đã dùng nó.
        var stored = await _db.Context.AssessmentFrameworks.FirstAsync(f => f.Id == framework.Id);
        stored.Status = FrameworkStatuses.Archived;
        await _db.Context.SaveChangesAsync();

        var target = _db.AddTerm("SP27");

        var act = () => Clone().Handle(
            new CloneTermRoundsCommand(target.Id, source.Id, FrameworkStrategies.LatestPublished), default);

        var error = await act.Should().ThrowAsync<ConflictException>();
        error.Which.Code.Should().Be(ErrorCodes.FrameworkNoPublishedVersion);
    }

    // ── Dấu vết của một lần clone ──────────────────────────────────────────────

    [Fact]
    public async Task Mot_lan_clone_ghi_lai_ky_nguon_ky_dich_nguoi_thuc_hien_va_danh_sach_moc()
    {
        var (source, _) = SeedFallChain();
        var target = _db.AddTerm("SP27");

        var result = await Clone().Handle(
            new CloneTermRoundsCommand(target.Id, source.Id, FrameworkStrategies.KeepVersion), default);

        var clone = await _db.Context.TermClones.AsNoTracking().SingleAsync();

        clone.SourceTermId.Should().Be(source.Id);
        clone.TargetTermId.Should().Be(target.Id);
        clone.FrameworkStrategy.Should().Be(FrameworkStrategies.KeepVersion);
        clone.ClonedByUserId.Should().Be(_currentUser.UserId);
        clone.ClonedAt.Should().Be(_clock.UtcNow);

        var createdRoundIds = JsonSerializer.Deserialize<List<int>>(clone.CreatedRoundIds)!;
        createdRoundIds.Should().BeEquivalentTo(result.CreatedRounds.Select(r => r.Id));

        var audit = await _db.Context.AuditLogs
            .Where(a => a.Action == AuditActions.TermRoundsCloned)
            .SingleAsync();

        audit.EntityId.Should().Be(target.Id.ToString());
        audit.UserId.Should().Be(_currentUser.UserId);

        JsonDocument.Parse(audit.NewValues!).RootElement
            .GetProperty("createdRoundCount").GetInt32().Should().Be(5);
    }

    // ── Xem trước ──────────────────────────────────────────────────────────────

    [Fact]
    public async Task Xem_truoc_noi_ro_cai_gi_duoc_clone_va_cai_gi_khong()
    {
        var (source, _) = SeedFallChain();
        var target = _db.AddTerm("SP27");

        var preview = await Preview().Handle(
            new GetCloneRoundsPreviewQuery(target.Id, source.Id, null), default);

        preview.CanClone.Should().BeTrue();
        preview.Blockers.Should().BeEmpty();
        preview.FrameworkStrategy.Should().Be(FrameworkStrategies.KeepVersion, "mặc định");
        preview.Rounds.Should().HaveCount(5);

        preview.NotCloned.Should().NotBeEmpty(
            "PM phải biết trước rằng mọi hạn sẽ về null và họ phải đặt lại");

        var secondDefense = preview.Rounds.Single(r => r.MilestoneType == MilestoneTypes.SecondDefense);
        secondDefense.MappedSourceRoundSequence.Should().Be(4, "ánh xạ theo thứ tự trong kỳ");
        secondDefense.Framework.Should().BeNull();
    }

    [Fact]
    public async Task Xem_truoc_bao_ly_do_thay_vi_nem_loi_khi_chua_clone_duoc()
    {
        var (source, _) = SeedFallChain();
        var target = _db.AddTerm("SP27");
        var framework = _db.AddFramework(code: "SE-OTHER");
        _db.AddRound(target.Id, frameworkId: framework.Id);

        var preview = await Preview().Handle(
            new GetCloneRoundsPreviewQuery(target.Id, source.Id, null), default);

        preview.CanClone.Should().BeFalse();
        preview.Blockers.Should().ContainSingle()
            .Which.Should().Contain("đã có", "query này tồn tại để TRẢ LỜI câu \"clone được chưa\"");
    }

    [Fact]
    public async Task Xem_truoc_voi_LatestPublished_bao_moc_nao_doi_phien_ban_khung()
    {
        var source = _db.AddTerm("FA26");
        var v1 = _db.AddFramework(MilestoneTypes.ScopeReview, "SE-REVIEW-1", version: 1);
        _db.AddFramework(MilestoneTypes.ScopeReview, "SE-REVIEW-1", version: 2);
        _db.AddRound(source.Id, frameworkId: v1.Id);

        var target = _db.AddTerm("SP27");

        var preview = await Preview().Handle(
            new GetCloneRoundsPreviewQuery(target.Id, source.Id, FrameworkStrategies.LatestPublished),
            default);

        var round = preview.Rounds.Single();
        round.Framework!.Version.Should().Be(2);
        round.Framework.ChangedFromSource.Should().BeTrue(
            "PM cần thấy rõ việc đổi phiên bản trước khi bấm clone");
    }

    // ── Nghiệm thu NFR-21 ──────────────────────────────────────────────────────

    [Fact]
    public async Task Dung_duoc_chuoi_5_moc_cua_Fall_2026_VA_mot_chuoi_khac_so_moc_chi_bang_cau_hinh()
    {
        // (1) Chuỗi 5 mốc của Fall 2026, clone sang kỳ mới.
        var (fall, _) = SeedFallChain("FA26");
        var spring = _db.AddTerm("SP27");

        var cloned = await Clone().Handle(
            new CloneTermRoundsCommand(spring.Id, fall.Id, FrameworkStrategies.KeepVersion), default);

        cloned.CreatedRounds.Should().HaveCount(5);

        // (2) Một chuỗi KHÁC SỐ MỐC — hai mốc — dựng bằng chính endpoint tạo mốc, không sửa code.
        var summer = _db.AddTerm("SU27");
        var createRound = new CreateRoundCommandHandler(_db.Context, TestOptions.Academic());

        var scopeFramework = await _db.Context.AssessmentFrameworks
            .AsNoTracking()
            .FirstAsync(f => f.MilestoneType == MilestoneTypes.ScopeReview);

        var defenseFramework = await _db.Context.AssessmentFrameworks
            .AsNoTracking()
            .FirstAsync(f => f.MilestoneType == MilestoneTypes.DefenseCommittee);

        await createRound.Handle(
            new CreateRoundCommand(summer.Id, MilestoneTypes.ScopeReview, "Review duy nhất", 1,
                null, scopeFramework.Id, null, null, null, null, null, null, null, null, null),
            default);

        await createRound.Handle(
            new CreateRoundCommand(summer.Id, MilestoneTypes.DefenseCommittee, "Bảo vệ", 2,
                null, defenseFramework.Id, null, null, null, null, null, null, null, null, null),
            default);

        var summerRounds = await _db.Context.AssessmentRounds
            .AsNoTracking()
            .Where(r => r.TermId == summer.Id)
            .ToListAsync();

        summerRounds.Should().HaveCount(2,
            "NFR-21: số mốc là dữ liệu của kỳ, không phải hằng số trong code");
    }

    public void Dispose() => _db.Dispose();
}
