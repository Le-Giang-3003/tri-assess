using Microsoft.EntityFrameworkCore;
using TriAssess.Application.Common.Errors;
using TriAssess.Application.PrivacyNotice.Commands;
using TriAssess.Application.UnitTests.TestKit;
using TriAssess.Domain.SystemConfig;

namespace TriAssess.Application.UnitTests.PrivacyNotice;

/// <summary>
/// FR-USR-05 [v1.1] · Đồng ý tham gia nghiên cứu, tách khỏi việc xác nhận thông báo.
/// </summary>
/// <remarks>
/// Ba thứ cần khoá lại: im lặng KHÔNG phải đồng ý · xác nhận lại không âm thầm đổi lựa chọn ·
/// đổi ý chỉ chạm bản xác nhận của phiên bản HIỆN HÀNH, là bản mà FR-RPT-05 đọc.
/// </remarks>
public sealed class ResearchConsentHandlerTests : IDisposable
{
    private readonly TestDatabase _db = new();
    private readonly FakeClock _clock = FakeClock.At(2026, 10, 21, 9);
    private readonly FakeCurrentUser _currentUser = new();
    private readonly FakePrivacyNoticeProvider _notice = new();

    private AcknowledgePrivacyNoticeCommandHandler CreateAcknowledgeHandler() =>
        new(_db.Context, _currentUser, _notice, _clock);

    private SetResearchConsentCommandHandler CreateSetConsentHandler() =>
        new(_db.Context, _currentUser, _notice);

    private int SignedInUser(string email)
    {
        var user = _db.AddUser(email);
        _currentUser.UserId = user.Id;
        return user.Id;
    }

    private Task<PrivacyNoticeAcknowledgement> AcknowledgementOf(int userId, string version) =>
        _db.Context.PrivacyNoticeAcknowledgements.AsNoTracking()
            .SingleAsync(a => a.UserId == userId && a.NoticeVersion == version);

    // ── Xác nhận thông báo ──────────────────────────────────────────────────────

    [Fact]
    public async Task Xac_nhan_kem_dong_y_thi_luu_ResearchConsent_true()
    {
        var userId = SignedInUser("consent-yes@fpt.edu.vn");

        var response = await CreateAcknowledgeHandler()
            .Handle(new AcknowledgePrivacyNoticeCommand(_notice.Notice.Version, ResearchConsent: true), default);

        response.ResearchConsent.Should().BeTrue();
        (await AcknowledgementOf(userId, _notice.Notice.Version)).ResearchConsent.Should().BeTrue();
    }

    [Fact]
    public async Task Xac_nhan_khong_chon_gi_thi_mac_dinh_la_KHONG_dong_y()
    {
        var userId = SignedInUser("consent-silent@fpt.edu.vn");

        await CreateAcknowledgeHandler().Handle(new AcknowledgePrivacyNoticeCommand(_notice.Notice.Version), default);

        (await AcknowledgementOf(userId, _notice.Notice.Version)).ResearchConsent.Should().BeFalse(
            "phiếu v1.1 §3.3c chỉ lấy dữ liệu của người ĐÃ đồng ý — im lặng không phải đồng ý");
    }

    [Fact]
    public async Task Xac_nhan_lai_cung_phien_ban_khong_doi_lua_chon_da_luu()
    {
        var userId = SignedInUser("consent-reack@fpt.edu.vn");
        var handler = CreateAcknowledgeHandler();

        await handler.Handle(new AcknowledgePrivacyNoticeCommand(_notice.Notice.Version, ResearchConsent: true), default);
        var again = await handler.Handle(
            new AcknowledgePrivacyNoticeCommand(_notice.Notice.Version, ResearchConsent: false), default);

        again.ResearchConsent.Should().BeTrue("xác nhận là idempotent; đổi ý phải đi qua SetResearchConsent");
        (await AcknowledgementOf(userId, _notice.Notice.Version)).ResearchConsent.Should().BeTrue();
    }

    // ── Đổi ý ───────────────────────────────────────────────────────────────────

    [Fact]
    public async Task Rut_lai_dong_y_cap_nhat_ban_xac_nhan_hien_hanh()
    {
        var userId = SignedInUser("consent-withdraw@fpt.edu.vn");
        await CreateAcknowledgeHandler()
            .Handle(new AcknowledgePrivacyNoticeCommand(_notice.Notice.Version, ResearchConsent: true), default);

        var response = await CreateSetConsentHandler().Handle(new SetResearchConsentCommand(false), default);

        response.Should().BeEquivalentTo(new ResearchConsentResponse
        {
            Version = _notice.Notice.Version,
            ResearchConsent = false,
        });

        var stored = await AcknowledgementOf(userId, _notice.Notice.Version);
        stored.ResearchConsent.Should().BeFalse();
        stored.AcknowledgedAt.Should().Be(_clock.UtcNow, "phần bằng chứng của bản xác nhận không được sửa");
    }

    [Fact]
    public async Task Doi_y_khi_chua_xac_nhan_phien_ban_hien_hanh_thi_tra_PRIVACY_NOTICE_REQUIRED()
    {
        var userId = SignedInUser("consent-stale@fpt.edu.vn");

        // Đã xác nhận một phiên bản CŨ — chỉ bản hiện hành mới được đổi.
        _db.Context.PrivacyNoticeAcknowledgements.Add(new PrivacyNoticeAcknowledgement
        {
            UserId = userId,
            NoticeVersion = "0.9",
            AcknowledgedAt = _clock.UtcNow.AddDays(-30),
            ResearchConsent = true,
        });
        await _db.Context.SaveChangesAsync();

        var act = () => CreateSetConsentHandler().Handle(new SetResearchConsentCommand(false), default);

        (await act.Should().ThrowAsync<ForbiddenException>())
            .Which.Code.Should().Be(ErrorCodes.PrivacyNoticeRequired);

        (await AcknowledgementOf(userId, "0.9")).ResearchConsent.Should().BeTrue("bản cũ không bị chạm");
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
