using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using TriAssess.Application.Common.Errors;
using TriAssess.Application.Reporting.Commands;
using TriAssess.Application.Reporting.Common;
using TriAssess.Application.Reporting.Queries;
using TriAssess.Application.UnitTests.TestKit;
using TriAssess.Domain.Identity;
using TriAssess.Domain.SystemConfig;

namespace TriAssess.Application.UnitTests.Reporting;

/// <summary>
/// FR-RPT-04 · Thông báo trong ứng dụng: đường ghi, phạm vi <c>+self</c>, đánh dấu đã đọc.
/// </summary>
public sealed class NotificationTests : IDisposable
{
    private readonly TestDatabase _db = new();
    private readonly FakeClock _clock = FakeClock.At(2026, 11, 22, 9);
    private readonly FakeCurrentUser _currentUser = new();

    private readonly User _alice;
    private readonly User _bob;

    public NotificationTests()
    {
        _alice = _db.AddUser("rpt-alice@fpt.edu.vn");
        _bob = _db.AddUser("rpt-bob@fpt.edu.vn");
    }

    private NotificationWriter Writer() =>
        new(_db.Context, _clock, NullLogger<NotificationWriter>.Instance);

    private ListMyNotificationsQueryHandler List() => new(_db.Context, _currentUser);

    private GetMyUnreadNotificationCountQueryHandler UnreadCount() => new(_db.Context, _currentUser);

    private MarkNotificationReadCommandHandler MarkRead() => new(_db.Context, _currentUser, _clock);

    private MarkAllNotificationsReadCommandHandler MarkAllRead() =>
        new(_db.Context, _currentUser, _clock);

    private void As(User user)
    {
        _currentUser.UserId = user.Id;
        _currentUser.Email = user.Email;
        _currentUser.Roles = [RoleNames.Student];
    }

    [Fact]
    public async Task Ghi_mot_thong_bao_cho_moi_nguoi_nhan()
    {
        var written = await Writer().WriteAsync(
            [_alice.Id, _bob.Id],
            NotificationTypes.DecisionPublished,
            "Kết quả đã công bố",
            "Kết luận: Pass.",
            "/me/results",
            default);

        Assert.Equal(2, written);
        Assert.Equal(2, await _db.Context.Notifications.CountAsync());
    }

    [Fact]
    public async Task Nguoi_nhan_trung_lap_chi_nhan_mot_thong_bao()
    {
        // Người gọi gộp nhiều nguồn người nhận (thành viên nhóm + hội đồng) nên trùng là bình thường.
        var written = await Writer().WriteAsync(
            [_alice.Id, _alice.Id, _alice.Id],
            NotificationTypes.SchedulePublished,
            "Lịch đã công bố",
            null,
            null,
            default);

        Assert.Equal(1, written);
    }

    [Fact]
    public async Task Khong_gui_cho_tai_khoan_da_vo_hieu_hoa()
    {
        var disabled = _db.Context.Users.Single(u => u.Id == _bob.Id);
        disabled.IsActive = false;
        await _db.Context.SaveChangesAsync();

        var written = await Writer().WriteAsync(
            [_alice.Id, _bob.Id],
            NotificationTypes.SchedulePublished,
            "Lịch đã công bố",
            null,
            null,
            default);

        // Tài khoản bị vô hiệu không đăng nhập được để đọc, nên một dòng cho họ là rác.
        Assert.Equal(1, written);
        Assert.Equal(_alice.Id, (await _db.Context.Notifications.SingleAsync()).UserId);
    }

    [Fact]
    public async Task Loai_thong_bao_la_khong_ghi_dong_nao()
    {
        // Lỗi của người lập trình: chặn ở writer để CHECK constraint không từ chối cả lần lưu.
        var written = await Writer().WriteAsync(
            [_alice.Id], "KhongCoLoaiNay", "Tiêu đề", null, null, default);

        Assert.Equal(0, written);
        Assert.Empty(_db.Context.Notifications);
    }

    [Fact]
    public async Task Tieu_de_qua_dai_bi_cat_chu_khong_lam_hong_ca_lo()
    {
        var written = await Writer().WriteAsync(
            [_alice.Id],
            NotificationTypes.EarlyWarning,
            new string('x', 500),
            null,
            null,
            default);

        Assert.Equal(1, written);

        var saved = await _db.Context.Notifications.SingleAsync();
        Assert.Equal(200, saved.Title.Length);
        Assert.EndsWith("…", saved.Title, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Chi_doc_duoc_thong_bao_cua_chinh_minh()
    {
        await Writer().WriteAsync(
            [_alice.Id, _bob.Id], NotificationTypes.SchedulePublished, "Lịch", null, null, default);

        As(_alice);
        var mine = await List().Handle(new ListMyNotificationsQuery(false, 1, 20), default);

        // Phạm vi là +self: điều kiện lọc CHÍNH LÀ phép kiểm phân quyền.
        Assert.Single(mine.Items);
    }

    [Fact]
    public async Task Loc_unread_only_bo_thong_bao_da_doc()
    {
        await Writer().WriteAsync(
            [_alice.Id], NotificationTypes.SchedulePublished, "Lịch", null, null, default);
        await Writer().WriteAsync(
            [_alice.Id], NotificationTypes.DecisionPublished, "Kết quả", null, null, default);

        As(_alice);

        var first = (await List().Handle(new ListMyNotificationsQuery(false, 1, 20), default))
            .Items[0];
        await MarkRead().Handle(new MarkNotificationReadCommand(first.Id), default);

        var unread = await List().Handle(new ListMyNotificationsQuery(true, 1, 20), default);
        Assert.Single(unread.Items);

        var count = await UnreadCount().Handle(new GetMyUnreadNotificationCountQuery(), default);
        Assert.Equal(1, count.Unread);
    }

    [Fact]
    public async Task Danh_dau_da_doc_la_idempotent()
    {
        await Writer().WriteAsync(
            [_alice.Id], NotificationTypes.SchedulePublished, "Lịch", null, null, default);

        As(_alice);
        var id = (await _db.Context.Notifications.SingleAsync()).Id;

        var first = await MarkRead().Handle(new MarkNotificationReadCommand(id), default);
        var readAt = first.ReadAt;

        _clock.Advance(TimeSpan.FromHours(3));
        var second = await MarkRead().Handle(new MarkNotificationReadCommand(id), default);

        // Bấm đôi không phải lỗi, và không được dịch thời điểm đã đọc.
        Assert.True(second.IsRead);
        Assert.Equal(readAt, second.ReadAt);
    }

    [Fact]
    public async Task Danh_dau_thong_bao_cua_nguoi_khac_tra_404_chu_khong_403()
    {
        await Writer().WriteAsync(
            [_bob.Id], NotificationTypes.SchedulePublished, "Lịch", null, null, default);

        var bobsId = (await _db.Context.Notifications.SingleAsync()).Id;

        As(_alice);

        // Id là số tuần tự: một 403 ở đây sẽ cho Alice biết thông báo đó TỒN TẠI (CLAUDE.md §3.5).
        await Assert.ThrowsAsync<NotFoundException>(
            () => MarkRead().Handle(new MarkNotificationReadCommand(bobsId), default));
    }

    [Fact]
    public async Task Danh_dau_tat_ca_chi_anh_huong_thong_bao_cua_minh()
    {
        await Writer().WriteAsync(
            [_alice.Id, _bob.Id], NotificationTypes.SchedulePublished, "Lịch", null, null, default);
        await Writer().WriteAsync(
            [_alice.Id], NotificationTypes.DecisionPublished, "Kết quả", null, null, default);

        As(_alice);
        var result = await MarkAllRead().Handle(new MarkAllNotificationsReadCommand(), default);

        Assert.Equal(2, result.MarkedRead);
        Assert.True(await _db.Context.Notifications.AnyAsync(n => n.UserId == _bob.Id && !n.IsRead));
    }

    [Fact]
    public async Task Danh_dau_tat_ca_khi_khong_con_gi_chua_doc_tra_0()
    {
        As(_alice);

        var result = await MarkAllRead().Handle(new MarkAllNotificationsReadCommand(), default);

        Assert.Equal(0, result.MarkedRead);
    }

    public void Dispose() => _db.Dispose();
}
