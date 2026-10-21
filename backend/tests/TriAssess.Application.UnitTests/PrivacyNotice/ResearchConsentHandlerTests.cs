using Microsoft.EntityFrameworkCore;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Common.Errors;
using TriAssess.Application.PrivacyNotice.Commands;
using TriAssess.Application.UnitTests.TestKit;
using TriAssess.Domain.SystemConfig;

namespace TriAssess.Application.UnitTests.PrivacyNotice;

/// <summary>
/// FR-USR-05 · Xác nhận thông báo (kể cả xác nhận trước phiên bản chờ — SRS 1.2) và đồng ý tham gia
/// nghiên cứu.
/// </summary>
/// <remarks>
/// Khoá lại: im lặng KHÔNG phải đồng ý · xác nhận lại không âm thầm đổi lựa chọn · đổi ý chạm bản
/// xác nhận GẦN NHẤT, là bản mà FR-RPT-05 đọc · chỉ xác nhận được phiên bản hiện hành hoặc phiên
/// bản chờ.
/// </remarks>
public sealed class ResearchConsentHandlerTests : IDisposable
{
    private const int Current = 1;
    private const int Pending = 2;

    private readonly TestDatabase _db = new();
    private readonly FakeClock _clock = FakeClock.At(2026, 10, 21, 9);
    private readonly FakeCurrentUser _currentUser = new();
    private readonly FakePrivacyNoticeProvider _notice = new();

    public ResearchConsentHandlerTests()
    {
        _db.AddPrivacyNoticeVersion(Current, _clock.UtcNow.AddDays(-10));
        _notice.Notice = new PrivacyNoticeContent(Current, "## v1", _clock.UtcNow.AddDays(-10));
    }

    private AcknowledgePrivacyNoticeCommandHandler CreateAcknowledgeHandler() =>
        new(_db.Context, _currentUser, _notice, _clock);

    private SetResearchConsentCommandHandler CreateSetConsentHandler() =>
        new(_db.Context, _currentUser, _notice);

    private void AddPendingVersion()
    {
        var effectiveAt = _clock.UtcNow.AddDays(3);
        _db.AddPrivacyNoticeVersion(Pending, effectiveAt);
        _notice.Upcoming = new PrivacyNoticeContent(Pending, "## v2", effectiveAt);
    }

    private int SignedInUser(string email)
    {
        var user = _db.AddUser(email);
        _currentUser.UserId = user.Id;
        return user.Id;
    }

    private Task<PrivacyNoticeAcknowledgement> AcknowledgementOf(int userId, int version) =>
        _db.Context.PrivacyNoticeAcknowledgements.AsNoTracking()
            .SingleAsync(a => a.UserId == userId && a.NoticeVersion == version);

    // ── Xác nhận thông báo ──────────────────────────────────────────────────────

    [Fact]
    public async Task Xac_nhan_kem_dong_y_thi_luu_ResearchConsent_true()
    {
        var userId = SignedInUser("consent-yes@fpt.edu.vn");

        var response = await CreateAcknowledgeHandler()
            .Handle(new AcknowledgePrivacyNoticeCommand(Current, ResearchConsent: true), default);

        response.ResearchConsent.Should().BeTrue();
        (await AcknowledgementOf(userId, Current)).ResearchConsent.Should().BeTrue();
    }

    [Fact]
    public async Task Xac_nhan_khong_chon_gi_thi_mac_dinh_la_KHONG_dong_y()
    {
        var userId = SignedInUser("consent-silent@fpt.edu.vn");

        await CreateAcknowledgeHandler().Handle(new AcknowledgePrivacyNoticeCommand(Current), default);

        (await AcknowledgementOf(userId, Current)).ResearchConsent.Should().BeFalse(
            "phiếu v1.1 §3.3c chỉ lấy dữ liệu của người ĐÃ đồng ý — im lặng không phải đồng ý");
    }

    [Fact]
    public async Task Xac_nhan_lai_cung_phien_ban_khong_doi_lua_chon_da_luu()
    {
        var userId = SignedInUser("consent-reack@fpt.edu.vn");
        var handler = CreateAcknowledgeHandler();

        await handler.Handle(new AcknowledgePrivacyNoticeCommand(Current, ResearchConsent: true), default);
        var again = await handler.Handle(new AcknowledgePrivacyNoticeCommand(Current, ResearchConsent: false), default);

        again.ResearchConsent.Should().BeTrue("xác nhận là idempotent; đổi ý phải đi qua SetResearchConsent");
        (await AcknowledgementOf(userId, Current)).ResearchConsent.Should().BeTrue();
    }

    [Fact]
    public async Task Xac_nhan_truoc_duoc_phien_ban_cho_hieu_luc()
    {
        var userId = SignedInUser("consent-early@fpt.edu.vn");
        AddPendingVersion();

        var response = await CreateAcknowledgeHandler()
            .Handle(new AcknowledgePrivacyNoticeCommand(Pending), default);

        response.Version.Should().Be(Pending,
            "người dùng xác nhận trước giờ hiệu lực thì không bị chặn lúc chuyển phiên bản (SRS 1.2)");
        (await AcknowledgementOf(userId, Pending)).Should().NotBeNull();
    }

    [Fact]
    public async Task Xac_nhan_phien_ban_khong_phai_hien_hanh_hay_cho_thi_tra_NOTICE_VERSION_MISMATCH()
    {
        SignedInUser("consent-mismatch@fpt.edu.vn");

        var act = () => CreateAcknowledgeHandler().Handle(new AcknowledgePrivacyNoticeCommand(Pending), default);

        (await act.Should().ThrowAsync<BadRequestException>())
            .Which.Code.Should().Be(ErrorCodes.NoticeVersionMismatch);
    }

    // ── Đổi ý ───────────────────────────────────────────────────────────────────

    [Fact]
    public async Task Rut_lai_dong_y_cap_nhat_ban_xac_nhan_va_khong_cham_phan_bang_chung()
    {
        var userId = SignedInUser("consent-withdraw@fpt.edu.vn");
        await CreateAcknowledgeHandler()
            .Handle(new AcknowledgePrivacyNoticeCommand(Current, ResearchConsent: true), default);

        var response = await CreateSetConsentHandler().Handle(new SetResearchConsentCommand(false), default);

        response.Should().BeEquivalentTo(new ResearchConsentResponse { Version = Current, ResearchConsent = false });

        var stored = await AcknowledgementOf(userId, Current);
        stored.ResearchConsent.Should().BeFalse();
        stored.AcknowledgedAt.Should().Be(_clock.UtcNow, "phần bằng chứng của bản xác nhận không được sửa");
    }

    [Fact]
    public async Task Doi_y_cap_nhat_ban_xac_nhan_GAN_NHAT_ke_ca_khi_do_la_phien_ban_cho()
    {
        var userId = SignedInUser("consent-latest@fpt.edu.vn");
        AddPendingVersion();

        await CreateAcknowledgeHandler().Handle(new AcknowledgePrivacyNoticeCommand(Current, ResearchConsent: true), default);
        _clock.Advance(TimeSpan.FromMinutes(5));
        await CreateAcknowledgeHandler().Handle(new AcknowledgePrivacyNoticeCommand(Pending, ResearchConsent: true), default);

        var response = await CreateSetConsentHandler().Handle(new SetResearchConsentCommand(false), default);

        response.Version.Should().Be(Pending, "FR-RPT-05 đọc bản xác nhận mới nhất");
        (await AcknowledgementOf(userId, Pending)).ResearchConsent.Should().BeFalse();
        (await AcknowledgementOf(userId, Current)).ResearchConsent.Should().BeTrue("bản cũ không bị chạm");
    }

    [Fact]
    public async Task Doi_y_khi_chua_xac_nhan_lan_nao_thi_tra_PRIVACY_NOTICE_REQUIRED()
    {
        SignedInUser("consent-none@fpt.edu.vn");

        var act = () => CreateSetConsentHandler().Handle(new SetResearchConsentCommand(false), default);

        (await act.Should().ThrowAsync<ForbiddenException>())
            .Which.Code.Should().Be(ErrorCodes.PrivacyNoticeRequired);
    }

    [Fact]
    public void Thieu_researchConsent_thi_validator_tu_choi()
    {
        var result = new SetResearchConsentCommandValidator().Validate(new SetResearchConsentCommand(null));

        result.IsValid.Should().BeFalse();
        result.Errors.Should().ContainSingle(e => e.PropertyName == nameof(SetResearchConsentCommand.ResearchConsent));
    }

    public void Dispose() => _db.Dispose();
}
