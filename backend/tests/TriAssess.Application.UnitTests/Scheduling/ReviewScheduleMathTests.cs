using TriAssess.Domain.Scheduling;

namespace TriAssess.Application.UnitTests.Scheduling;

/// <summary>
/// BR-11 và BR-18 · Hai phép tính thời gian của lịch review: giờ của một lượt trong slot, và
/// <c>LockAt</c> của bộ minh chứng.
/// </summary>
/// <remarks>
/// Test ở tầng Domain, không qua handler: cả hai là ĐỊNH NGHĨA nghiệp vụ và được bốn function dùng
/// chung (FR-SCH-06, 07, 12, FR-EVD-05). Một lỗi ở đây làm cả bốn sai cùng một kiểu.
/// </remarks>
public sealed class ReviewScheduleMathTests
{
    private static readonly DateTime SlotStart = new(2026, 11, 10, 0, 0, 0, DateTimeKind.Utc);

    // ── BR-11 · lượt chia đều trong slot ─────────────────────────────────────────

    [Theory]
    [InlineData(1, 0)]
    [InlineData(2, 45)]
    [InlineData(3, 90)]
    public void Gio_bat_dau_cua_mot_luot_la_dau_slot_cong_vi_tri_nhan_do_dai_luot(
        int position,
        int expectedOffsetMinutes)
    {
        // Slot 2 giờ 15 chia cho 3 nhóm = 45 phút mỗi nhóm (BR-11).
        var startAt = ReviewScheduleMath.SessionStartAt(
            SlotStart, TimeSpan.FromMinutes(135), position, teamsPerCouncilSlot: 3);

        startAt.Should().Be(SlotStart.AddMinutes(expectedOffsetMinutes));
    }

    [Fact]
    public void Do_dai_mot_luot_la_do_dai_slot_chia_so_nhom_moi_slot()
    {
        ReviewScheduleMath.SessionDuration(TimeSpan.FromMinutes(135), 3)
            .Should().Be(TimeSpan.FromMinutes(45));
    }

    [Fact]
    public void So_nhom_moi_slot_bang_khong_thi_luot_chiem_ca_slot_chu_khong_chia_cho_khong()
    {
        // Cấu hình vô nghĩa không được làm cả thuật toán đổ: trả về giá trị an toàn.
        ReviewScheduleMath.SessionStartAt(SlotStart, TimeSpan.FromMinutes(135), 2, 0)
            .Should().Be(SlotStart);

        ReviewScheduleMath.SessionDuration(TimeSpan.FromMinutes(135), 0)
            .Should().Be(TimeSpan.FromMinutes(135));
    }

    // ── BR-18 · LockAt ───────────────────────────────────────────────────────────

    [Fact]
    public void LockAt_la_nua_dem_gio_dia_phuong_ngay_review_tru_so_gio_cau_hinh()
    {
        // Buổi review 07:00 giờ địa phương ngày 10/11 = 00:00 UTC ngày 10/11.
        // Nửa đêm địa phương của ngày đó = 17:00 UTC ngày 09/11; trừ 24 giờ = 17:00 UTC ngày 08/11.
        var lockAt = ReviewScheduleMath.LockAtFor(
            new DateTime(2026, 11, 10, 0, 0, 0, DateTimeKind.Utc), finalizeCutoffHours: 24);

        lockAt.Should().Be(new DateTime(2026, 11, 8, 17, 0, 0, DateTimeKind.Utc));
    }

    [Fact]
    public void Moi_luot_trong_CUNG_mot_ngay_review_co_CUNG_mot_LockAt()
    {
        // Đây là lý do mốc là nửa đêm chứ không phải giờ buổi review: nhóm xếp slot 1 (07:00 địa
        // phương) và nhóm xếp slot 5 (18:15 địa phương) không được chênh nhau 11 giờ nộp tài liệu.
        var earlySlot = new DateTime(2026, 11, 10, 0, 0, 0, DateTimeKind.Utc);
        var lateSlot = new DateTime(2026, 11, 10, 11, 15, 0, DateTimeKind.Utc);

        ReviewScheduleMath.LockAtFor(earlySlot, 24)
            .Should().Be(ReviewScheduleMath.LockAtFor(lateSlot, 24));
    }

    [Fact]
    public void Cutoff_bang_khong_thi_LockAt_dung_la_nua_dem_gio_dia_phuong_ngay_review()
    {
        ReviewScheduleMath.LockAtFor(new DateTime(2026, 11, 10, 3, 0, 0, DateTimeKind.Utc), 0)
            .Should().Be(new DateTime(2026, 11, 9, 17, 0, 0, DateTimeKind.Utc));
    }

    [Fact]
    public void Buoi_review_toi_muon_van_thuoc_dung_ngay_dia_phuong_cua_no()
    {
        // Slot 5 kết thúc 20:30 địa phương = 13:30 UTC cùng ngày; nếu quy đổi sai múi giờ thì ngày
        // địa phương sẽ bị lùi một hôm và LockAt lệch đúng 24 giờ.
        var slot5 = new DateTime(2026, 11, 10, 11, 15, 0, DateTimeKind.Utc);

        ReviewScheduleMath.LockAtFor(slot5, 24)
            .Should().Be(new DateTime(2026, 11, 8, 17, 0, 0, DateTimeKind.Utc));
    }

    // ── BR-10 · bộ khuôn slot ────────────────────────────────────────────────────

    [Fact]
    public void Bo_khuon_slot_seed_dung_nam_slot_cua_BR_10_va_khong_chong_gio()
    {
        SlotTemplateSeed.Slots.Should().HaveCount(SlotTemplateSeed.SlotsPerDay);
        SlotTemplateSeed.SlotsPerDay.Should().Be(5);

        var ordered = SlotTemplateSeed.Slots.OrderBy(s => s.Start).ToList();

        for (var i = 1; i < ordered.Count; i++)
        {
            ordered[i].Start.Should().BeOnOrAfter(ordered[i - 1].End);
        }

        ordered[0].Start.Should().Be(new TimeOnly(7, 0));
        ordered[^1].End.Should().Be(new TimeOnly(20, 30));
    }

    [Fact]
    public void Chin_rang_buoc_cung_deu_co_cau_giai_thich_rieng()
    {
        // FR-SCH-05 đòi "giải thích được khi vô nghiệm": một mã không có câu giải thích sẽ ra tới
        // PM dưới dạng "H7" và không nói lên điều gì.
        HardConstraints.All.Should().HaveCount(9);

        foreach (var code in HardConstraints.All)
        {
            HardConstraints.Describe(code).Should().NotBe(code).And.StartWith(code);
        }
    }
}
