using TriAssess.Application.Common.Errors;
using TriAssess.Application.Scheduling.Commands;
using TriAssess.Application.Scheduling.Queries;
using TriAssess.Application.UnitTests.TestKit;

namespace TriAssess.Application.UnitTests.Scheduling;

/// <summary>FR-SCH-08 · Danh mục phòng: thêm, sửa, VÔ HIỆU HOÁ (không xoá).</summary>
public sealed class RoomCatalogTests : IDisposable
{
    private readonly TestDatabase _db = new();

    private CreateRoomCommandHandler Create() => new(_db.Context);

    private UpdateRoomCommandHandler Update() => new(_db.Context);

    private ListRoomsQueryHandler List() => new(_db.Context);

    [Fact]
    public async Task Them_phong_moi()
    {
        var room = await Create().Handle(new CreateRoomCommand("BE-301", "Beta"), default);

        room.Code.Should().Be("BE-301");
        room.Building.Should().Be("Beta");
        room.IsActive.Should().BeTrue();
    }

    [Fact]
    public async Task Ma_phong_trung_bi_tu_choi()
    {
        await Create().Handle(new CreateRoomCommand("BE-301", "Beta"), default);

        var act = () => Create().Handle(new CreateRoomCommand("BE-301", "Alpha"), default);

        (await act.Should().ThrowAsync<ConflictException>())
            .Which.Code.Should().Be(ErrorCodes.RoomCodeTaken);
    }

    [Fact]
    public async Task Ma_phong_duoc_cat_khoang_trang_hai_dau()
    {
        var room = await Create().Handle(new CreateRoomCommand("  BE-301  ", "  Beta  "), default);

        room.Code.Should().Be("BE-301");
        room.Building.Should().Be("Beta");
    }

    [Fact]
    public async Task Toa_nha_de_trong_thi_luu_null_chu_khong_luu_chuoi_rong()
    {
        var room = await Create().Handle(new CreateRoomCommand("BE-301", "   "), default);

        room.Building.Should().BeNull();
    }

    [Fact]
    public async Task Vo_hieu_hoa_phong_chu_khong_xoa()
    {
        // Tiêu chí chấp nhận của FR-SCH-08: lịch của kỳ cũ vẫn phải đọc được tên phòng.
        var room = await Create().Handle(new CreateRoomCommand("BE-301", "Beta"), default);

        var updated = await Update().Handle(
            new UpdateRoomCommand(room.Id, null, null, false, IsActive: false), default);

        updated.IsActive.Should().BeFalse();

        _db.Context.Rooms.Should().HaveCount(1);
    }

    [Fact]
    public async Task Danh_muc_mac_dinh_chi_tra_phong_dang_hoat_dong()
    {
        var active = await Create().Handle(new CreateRoomCommand("BE-301", "Beta"), default);
        var inactive = await Create().Handle(new CreateRoomCommand("BE-302", "Beta"), default);

        await Update().Handle(
            new UpdateRoomCommand(inactive.Id, null, null, false, IsActive: false), default);

        (await List().Handle(new ListRoomsQuery(), default))
            .Should().ContainSingle().Which.Id.Should().Be(active.Id);

        (await List().Handle(new ListRoomsQuery(IncludeInactive: true), default))
            .Should().HaveCount(2);
    }

    [Fact]
    public async Task Doi_ma_phong_sang_mot_ma_da_co_bi_tu_choi()
    {
        await Create().Handle(new CreateRoomCommand("BE-301", "Beta"), default);
        var second = await Create().Handle(new CreateRoomCommand("BE-302", "Beta"), default);

        var act = () => Update().Handle(
            new UpdateRoomCommand(second.Id, "BE-301", null, false, null), default);

        (await act.Should().ThrowAsync<ConflictException>())
            .Which.Code.Should().Be(ErrorCodes.RoomCodeTaken);
    }

    [Fact]
    public async Task Go_toa_nha_can_co_rieng_vi_null_da_mang_nghia_khong_doi()
    {
        var room = await Create().Handle(new CreateRoomCommand("BE-301", "Beta"), default);

        var unchanged = await Update().Handle(
            new UpdateRoomCommand(room.Id, null, null, false, null), default);

        unchanged.Building.Should().Be("Beta");

        var cleared = await Update().Handle(
            new UpdateRoomCommand(room.Id, null, null, ClearBuilding: true, null), default);

        cleared.Building.Should().BeNull();
    }

    [Fact]
    public async Task Sua_mot_phong_khong_ton_tai_tra_404()
    {
        var act = () => Update().Handle(
            new UpdateRoomCommand(9999, "BE-999", null, false, null), default);

        await act.Should().ThrowAsync<NotFoundException>();
    }

    public void Dispose() => _db.Dispose();
}
