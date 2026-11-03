using Microsoft.EntityFrameworkCore;
using TriAssess.Application.Academic.Common;
using TriAssess.Application.Common.Errors;
using TriAssess.Application.UnitTests.TestKit;
using TriAssess.Application.Users.Commands;
using TriAssess.Application.Users.Common;
using TriAssess.Domain.Identity;

namespace TriAssess.Application.UnitTests.Users;

/// <summary>
/// FR-USR-01 · Cấp, thu hồi role và vô hiệu hoá tài khoản — các luật của SRS 1.2 §3.2.2.
/// </summary>
/// <remarks>
/// Trọng tâm là luật "luôn còn một Admin đang hoạt động": vi phạm nó thì không ai quản trị được
/// hệ thống nữa, chỉ còn cách sửa thẳng database.
/// </remarks>
public sealed class UserRoleAndActivationTests : IDisposable
{
    private readonly TestDatabase _db = new();
    private readonly FakeClock _clock = FakeClock.At(2026, 10, 21, 9);

    /// <summary>
    /// Guard THẬT chứ không fake: nó chỉ đọc <c>TeamMembers</c> và <c>TeamSupervisors</c> trên
    /// cùng SQLite in-memory, nên dùng bản thật rẻ hơn và còn kiểm luôn rằng <c>assignments</c>
    /// của người chưa có nhóm nào là ba mảng rỗng.
    /// </summary>
    private AssignmentGuard Guard() => new(_db.Context);

    private GrantRoleCommandHandler Grant() =>
        new(_db.Context, new UserDetailReader(_db.Context, Guard()), _clock);

    private RevokeRoleCommandHandler Revoke() =>
        new(_db.Context, new UserDetailReader(_db.Context, Guard()));

    private SetUserActiveCommandHandler SetActive() => new(_db.Context, _clock, Guard());

    private User AddLecturer(string email, int roleId = RoleNames.Ids.Lecturer)
    {
        var user = _db.AddUser(email, roleId: roleId);
        _db.Context.Lecturers.Add(new Lecturer { UserId = user.Id, LecturerCode = "LEC-" + user.Id });
        _db.Context.SaveChanges();
        return user;
    }

    private void AddRole(int userId, int roleId)
    {
        _db.Context.UserRoles.Add(new UserRole { UserId = userId, RoleId = roleId, AssignedAt = _clock.UtcNow });
        _db.Context.SaveChanges();
    }

    private Task<bool> HasRoleAsync(int userId, int roleId) =>
        _db.Context.UserRoles.AsNoTracking().AnyAsync(ur => ur.UserId == userId && ur.RoleId == roleId);

    // ── Cấp role ────────────────────────────────────────────────────────────────

    [Fact]
    public async Task Cap_ProgramManager_cho_giang_vien_thi_thanh_cong_va_danh_dau_do_Admin_quan()
    {
        var lecturer = AddLecturer("pm@fpt.edu.vn");

        var result = await Grant().Handle(new GrantRoleCommand(lecturer.Id, RoleNames.ProgramManager), default);

        result.Roles.Select(r => (r.Name, r.ManagedBy)).Should().BeEquivalentTo(
        [
            (RoleNames.Lecturer, "Import"),
            (RoleNames.ProgramManager, "Admin"),
        ]);
    }

    [Fact]
    public async Task Cap_lai_role_da_co_la_idempotent()
    {
        var lecturer = AddLecturer("pm-twice@fpt.edu.vn");
        await Grant().Handle(new GrantRoleCommand(lecturer.Id, RoleNames.ProgramManager), default);

        var again = await Grant().Handle(new GrantRoleCommand(lecturer.Id, RoleNames.ProgramManager), default);

        again.Roles.Should().HaveCount(2);
    }

    [Fact]
    public async Task Cap_ProgramManager_cho_tai_khoan_khong_co_ho_so_giang_vien_thi_bi_tu_choi()
    {
        var student = _db.AddUser("sv-pm@fpt.edu.vn", roleId: RoleNames.Ids.Student);

        var act = () => Grant().Handle(new GrantRoleCommand(student.Id, RoleNames.ProgramManager), default);

        (await act.Should().ThrowAsync<BusinessRuleException>())
            .Which.Code.Should().Be(ErrorCodes.ProgramManagerRequiresLecturer);
    }

    [Fact]
    public async Task Cap_Admin_cho_sinh_vien_thi_bi_tu_choi()
    {
        var student = _db.AddUser("sv-admin@fpt.edu.vn", roleId: RoleNames.Ids.Student);

        var act = () => Grant().Handle(new GrantRoleCommand(student.Id, RoleNames.Admin), default);

        (await act.Should().ThrowAsync<BusinessRuleException>())
            .Which.Code.Should().Be(ErrorCodes.AdminNotAllowedForStudent);
        (await HasRoleAsync(student.Id, RoleNames.Ids.Admin)).Should().BeFalse();
    }

    [Theory]
    [InlineData(RoleNames.Lecturer)]
    [InlineData(RoleNames.Student)]
    public async Task Role_do_import_quan_thi_khong_cap_hay_thu_hoi_tay_duoc(string role)
    {
        var lecturer = AddLecturer("import-role-" + role + "@fpt.edu.vn");

        var grant = () => Grant().Handle(new GrantRoleCommand(lecturer.Id, role), default);
        var revoke = () => Revoke().Handle(new RevokeRoleCommand(lecturer.Id, role), default);

        (await grant.Should().ThrowAsync<BusinessRuleException>()).Which.Code.Should().Be(ErrorCodes.RoleNotGrantable);
        (await revoke.Should().ThrowAsync<BusinessRuleException>()).Which.Code.Should().Be(ErrorCodes.RoleNotGrantable);
    }

    [Fact]
    public async Task Cap_role_cho_tai_khoan_khong_ton_tai_thi_tra_NOT_FOUND()
    {
        var act = () => Grant().Handle(new GrantRoleCommand(9999, RoleNames.Admin), default);

        await act.Should().ThrowAsync<NotFoundException>();
    }

    // ── Luôn còn một Admin hoạt động ─────────────────────────────────────────────

    [Fact]
    public async Task Thu_hoi_Admin_cua_Admin_cuoi_cung_thi_bi_chan_ke_ca_tu_thu_hoi()
    {
        var onlyAdmin = _db.AddUser("only-admin@fpt.edu.vn", roleId: RoleNames.Ids.Admin);

        var act = () => Revoke().Handle(new RevokeRoleCommand(onlyAdmin.Id, RoleNames.Admin), default);

        (await act.Should().ThrowAsync<ConflictException>()).Which.Code.Should().Be(ErrorCodes.LastActiveAdmin);
        (await HasRoleAsync(onlyAdmin.Id, RoleNames.Ids.Admin)).Should().BeTrue();
    }

    [Fact]
    public async Task Admin_khac_da_bi_vo_hieu_hoa_thi_khong_tinh_la_con_Admin()
    {
        var admin = _db.AddUser("admin-a@fpt.edu.vn", roleId: RoleNames.Ids.Admin);
        _db.AddUser("admin-inactive@fpt.edu.vn", isActive: false, roleId: RoleNames.Ids.Admin);

        var act = () => Revoke().Handle(new RevokeRoleCommand(admin.Id, RoleNames.Admin), default);

        (await act.Should().ThrowAsync<ConflictException>()).Which.Code.Should().Be(ErrorCodes.LastActiveAdmin);
    }

    [Fact]
    public async Task Con_Admin_hoat_dong_khac_thi_thu_hoi_duoc()
    {
        var admin = _db.AddUser("admin-b@fpt.edu.vn", roleId: RoleNames.Ids.Admin);
        _db.AddUser("admin-c@fpt.edu.vn", roleId: RoleNames.Ids.Admin);

        var result = await Revoke().Handle(new RevokeRoleCommand(admin.Id, RoleNames.Admin), default);

        result.Roles.Should().BeEmpty();
    }

    [Fact]
    public async Task Vo_hieu_hoa_Admin_cuoi_cung_thi_bi_chan()
    {
        var onlyAdmin = _db.AddUser("only-admin-2@fpt.edu.vn", roleId: RoleNames.Ids.Admin);

        var act = () => SetActive().Handle(new SetUserActiveCommand(onlyAdmin.Id, IsActive: false), default);

        (await act.Should().ThrowAsync<ConflictException>()).Which.Code.Should().Be(ErrorCodes.LastActiveAdmin);
        (await _db.Context.Users.AsNoTracking().SingleAsync(u => u.Id == onlyAdmin.Id)).IsActive.Should().BeTrue();
    }

    // ── Vô hiệu hoá ─────────────────────────────────────────────────────────────

    [Fact]
    public async Task Vo_hieu_hoa_thu_hoi_moi_phien_va_goi_lai_la_idempotent()
    {
        var user = AddLecturer("deactivate@fpt.edu.vn");
        foreach (var hash in new[] { new string('a', 64), new string('b', 64) })
        {
            _db.Context.RefreshTokens.Add(new RefreshToken
            {
                UserId = user.Id, TokenHash = hash, CreatedAt = _clock.UtcNow, ExpiresAt = _clock.UtcNow.AddDays(7),
            });
        }
        await _db.Context.SaveChangesAsync();

        var first = await SetActive().Handle(new SetUserActiveCommand(user.Id, IsActive: false), default);
        var second = await SetActive().Handle(new SetUserActiveCommand(user.Id, IsActive: false), default);

        first.RevokedSessionCount.Should().Be(2);
        first.ActiveAssignments.Teams.Should().BeEmpty();
        second.RevokedSessionCount.Should().Be(0);
        (await _db.Context.RefreshTokens.AsNoTracking().AllAsync(t => t.RevokedAt != null)).Should().BeTrue();
    }

    [Fact]
    public async Task Kich_hoat_lai_dat_IsActive_true()
    {
        var user = _db.AddUser("reactivate@fpt.edu.vn", isActive: false);

        var result = await SetActive().Handle(new SetUserActiveCommand(user.Id, IsActive: true), default);

        result.IsActive.Should().BeTrue();
        (await _db.Context.Users.AsNoTracking().SingleAsync(u => u.Id == user.Id)).IsActive.Should().BeTrue();
    }

    public void Dispose() => _db.Dispose();
}
