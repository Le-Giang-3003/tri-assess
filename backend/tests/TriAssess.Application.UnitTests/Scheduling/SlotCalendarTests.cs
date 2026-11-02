using Microsoft.EntityFrameworkCore;
using TriAssess.Application.Common.Errors;
using TriAssess.Application.Scheduling.Commands;
using TriAssess.Application.Scheduling.Queries;
using TriAssess.Application.UnitTests.TestKit;
using TriAssess.Domain.Academic;
using TriAssess.Domain.Scheduling;

namespace TriAssess.Application.UnitTests.Scheduling;

/// <summary>
/// FR-SCH-01 và FR-SCH-02 · Khuôn giờ trong ngày và việc sinh slot cho các ngày review.
/// </summary>
public sealed class SlotCalendarTests : IDisposable
{
    private readonly TestDatabase _db = new();
    private readonly FakeClock _clock = FakeClock.At(2026, 10, 23, 8);

    private ReplaceSlotTemplatesCommandHandler ReplaceTemplates() => new(_db.Context);

    private ListSlotTemplatesQueryHandler ListTemplates() => new(_db.Context);

    private GenerateTimeSlotsCommandHandler GenerateSlots() => new(_db.Context, _clock);

    private ListTimeSlotsQueryHandler ListSlots() => new(_db.Context);

    private static SlotTemplateInput Template(byte number, string start, string end, bool active = true) =>
        new(number, start, end, active);

    // ── FR-SCH-01 · khuôn slot ───────────────────────────────────────────────────

    [Fact]
    public async Task Database_moi_da_co_dung_nam_khuon_slot_cua_BR_10()
    {
        var templates = await ListTemplates().Handle(new ListSlotTemplatesQuery(), default);

        templates.Should().HaveCount(5);
        templates.Select(t => t.StartTime).Should().Equal("07:00", "09:30", "12:30", "15:00", "18:15");
        templates.Should().OnlyContain(t => t.IsActive);
    }

    [Fact]
    public async Task Sua_khuon_slot_ghi_lai_gio_moi()
    {
        await ReplaceTemplates().Handle(
            new ReplaceSlotTemplatesCommand([Template(1, "08:00", "10:15")]), default);

        var template = await _db.Context.DailySlotTemplates.FirstAsync(t => t.SlotNumber == 1);

        template.StartTime.Should().Be(new TimeOnly(8, 0));
        template.EndTime.Should().Be(new TimeOnly(10, 15));
    }

    [Fact]
    public async Task Khuon_khong_gui_len_thi_bi_TAT_chu_khong_bi_xoa()
    {
        // Vô hiệu hoá chứ không xoá: một slot đã sinh vẫn phải tra lại được khuôn gốc của nó.
        await ReplaceTemplates().Handle(
            new ReplaceSlotTemplatesCommand([Template(1, "07:00", "09:15")]), default);

        var templates = await _db.Context.DailySlotTemplates.ToListAsync();

        templates.Should().HaveCount(5);
        templates.Count(t => t.IsActive).Should().Be(1);
    }

    [Fact]
    public async Task Hai_khuon_chong_gio_bi_tu_choi_voi_ma_rieng()
    {
        var act = () => ReplaceTemplates().Handle(
            new ReplaceSlotTemplatesCommand(
            [
                Template(1, "07:00", "09:15"),
                Template(2, "09:00", "11:00"),
            ]),
            default);

        (await act.Should().ThrowAsync<BadRequestException>())
            .Which.Code.Should().Be(ErrorCodes.SlotTemplateOverlap);
    }

    [Fact]
    public async Task Khuon_da_TAT_khong_tinh_vao_phep_kiem_chong_gio()
    {
        // Khuôn tắt không sinh slot nào nên nó chồng giờ ai cũng không gây hại; chặn nó chỉ làm
        // Admin không tắt được một khuôn để sửa khuôn khác.
        var act = () => ReplaceTemplates().Handle(
            new ReplaceSlotTemplatesCommand(
            [
                Template(1, "07:00", "09:15"),
                Template(2, "09:00", "11:00", active: false),
            ]),
            default);

        await act.Should().NotThrowAsync();
    }

    [Fact]
    public async Task Doi_khuon_KHONG_anh_huong_slot_da_sinh()
    {
        // Tiêu chí chấp nhận của FR-SCH-01.
        var round = ScheduleableRound();

        await GenerateSlots().Handle(
            new GenerateTimeSlotsCommand(round.Id, [new DateOnly(2026, 11, 10)]), default);

        var before = await _db.Context.TimeSlots
            .Where(s => s.RoundId == round.Id)
            .OrderBy(s => s.StartAt)
            .Select(s => s.StartAt)
            .ToListAsync();

        await ReplaceTemplates().Handle(
            new ReplaceSlotTemplatesCommand([Template(1, "05:00", "06:00")]), default);

        var after = await _db.Context.TimeSlots
            .Where(s => s.RoundId == round.Id)
            .OrderBy(s => s.StartAt)
            .Select(s => s.StartAt)
            .ToListAsync();

        after.Should().Equal(before);
    }

    // ── FR-SCH-02 · sinh slot ────────────────────────────────────────────────────

    [Fact]
    public async Task Mot_ngay_review_sinh_dung_nam_slot_khong_trung_gio()
    {
        var round = ScheduleableRound();

        var slots = await GenerateSlots().Handle(
            new GenerateTimeSlotsCommand(round.Id, [new DateOnly(2026, 11, 10)]), default);

        slots.Should().HaveCount(5);
        slots.Select(s => s.StartAt).Should().OnlyHaveUniqueItems();
        slots.Should().OnlyContain(s => s.EndAt > s.StartAt);
        slots.Select(s => s.SlotNumber).Should().Equal(1, 2, 3, 4, 5);
    }

    [Fact]
    public async Task Gio_slot_duoc_quy_doi_tu_gio_dia_phuong_sang_UTC()
    {
        var round = ScheduleableRound();

        var slots = await GenerateSlots().Handle(
            new GenerateTimeSlotsCommand(round.Id, [new DateOnly(2026, 11, 10)]), default);

        // Slot 1 là 07:00 giờ cơ sở (UTC+7) → 00:00 UTC cùng ngày.
        slots[0].StartAt.Should().Be(new DateTime(2026, 11, 10, 0, 0, 0, DateTimeKind.Utc));
        slots[0].EndAt.Should().Be(new DateTime(2026, 11, 10, 2, 15, 0, DateTimeKind.Utc));
    }

    [Fact]
    public async Task Sinh_lai_voi_ngay_da_co_thi_khong_sinh_trung()
    {
        // Idempotent có chủ ý: PM thêm một ngày vào danh sách cũ là chuyện thường, và lần gửi thứ
        // hai không được làm đổ cả request.
        var round = ScheduleableRound();

        await GenerateSlots().Handle(
            new GenerateTimeSlotsCommand(round.Id, [new DateOnly(2026, 11, 10)]), default);

        var slots = await GenerateSlots().Handle(
            new GenerateTimeSlotsCommand(
                round.Id, [new DateOnly(2026, 11, 10), new DateOnly(2026, 11, 11)]), default);

        slots.Should().HaveCount(10);
    }

    [Fact]
    public async Task Khong_con_khuon_nao_hoat_dong_thi_khong_sinh_duoc_slot()
    {
        var round = ScheduleableRound();

        foreach (var template in await _db.Context.DailySlotTemplates.ToListAsync())
        {
            template.IsActive = false;
        }

        await _db.Context.SaveChangesAsync();

        var act = () => GenerateSlots().Handle(
            new GenerateTimeSlotsCommand(round.Id, [new DateOnly(2026, 11, 10)]), default);

        (await act.Should().ThrowAsync<ConflictException>())
            .Which.Code.Should().Be(ErrorCodes.NoActiveSlotTemplate);
    }

    [Fact]
    public async Task Chi_sinh_slot_duoc_sinh_bang_khuon_dang_HOAT_DONG()
    {
        var round = ScheduleableRound();

        await ReplaceTemplates().Handle(
            new ReplaceSlotTemplatesCommand(
            [
                Template(1, "07:00", "09:15"),
                Template(2, "09:30", "11:45"),
            ]),
            default);

        var slots = await GenerateSlots().Handle(
            new GenerateTimeSlotsCommand(round.Id, [new DateOnly(2026, 11, 10)]), default);

        slots.Should().HaveCount(2);
    }

    [Theory]
    [InlineData(RoundStatuses.Scheduling)]
    [InlineData(RoundStatuses.Submission)]
    [InlineData(RoundStatuses.Reviewing)]
    [InlineData(RoundStatuses.Closed)]
    public async Task Moc_da_qua_cua_so_dang_ky_thi_tap_slot_bi_khoa(string status)
    {
        // Sau khi đã xếp lịch, thêm slot mới là thêm chỗ không ai khai rảnh.
        var round = ScheduleableRound(status);

        var act = () => GenerateSlots().Handle(
            new GenerateTimeSlotsCommand(round.Id, [new DateOnly(2026, 11, 10)]), default);

        (await act.Should().ThrowAsync<ConflictException>())
            .Which.Code.Should().Be(ErrorCodes.TimeSlotsLocked);
    }

    [Fact]
    public async Task Doc_slot_cua_mot_moc_khong_ton_tai_tra_404()
    {
        var act = () => ListSlots().Handle(new ListTimeSlotsQuery(9999), default);

        await act.Should().ThrowAsync<NotFoundException>();
    }

    private AssessmentRound ScheduleableRound(string status = RoundStatuses.SlotRegistration)
    {
        var term = _db.AddTerm();
        var framework = _db.AddFramework();

        return _db.AddRound(term.Id, frameworkId: framework.Id, status: status);
    }

    public void Dispose() => _db.Dispose();
}
