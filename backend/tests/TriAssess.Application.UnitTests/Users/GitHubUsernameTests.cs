using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using TriAssess.Application.Common.Errors;
using TriAssess.Application.UnitTests.TestKit;
using TriAssess.Application.Users.Commands;
using TriAssess.Domain.Identity;
using TriAssess.Domain.SystemConfig;

namespace TriAssess.Application.UnitTests.Users;

/// <summary>FR-USR-04 · Sinh viên khai GitHub username; ADM gỡ username bị chiếm.</summary>
public sealed class GitHubUsernameTests : IDisposable
{
    private readonly TestDatabase _db = new();
    private readonly FakeClock _clock = FakeClock.At(2026, 10, 21, 9);
    private readonly FakeCurrentUser _currentUser = new();

    private SetMyGitHubUsernameCommandHandler SetMine() => new(_db.Context, _currentUser);
    private ReleaseGitHubUsernameCommandHandler Release() => new(_db.Context, _currentUser, _clock);

    private User AddStudent(string email, string? gitHubUsername = null)
    {
        var user = _db.AddUser(email, roleId: RoleNames.Ids.Student);
        _db.Context.Students.Add(new Student
        {
            UserId = user.Id, StudentCode = "SE" + user.Id, GitHubUsername = gitHubUsername,
        });
        _db.Context.SaveChanges();
        return user;
    }

    private async Task<string?> UsernameOf(int userId) =>
        (await _db.Context.Students.AsNoTracking().SingleAsync(s => s.UserId == userId)).GitHubUsername;

    [Fact]
    public async Task Luu_chu_thuong_de_so_trung_khong_phan_biet_hoa_thuong()
    {
        var student = AddStudent("gh-lower@fpt.edu.vn");
        _currentUser.UserId = student.Id;

        var result = await SetMine().Handle(new SetMyGitHubUsernameCommand("LeGiang-SE18"), default);

        result.GitHubUsername.Should().Be("legiang-se18");
        (await UsernameOf(student.Id)).Should().Be("legiang-se18");
    }

    [Fact]
    public async Task Username_cua_sinh_vien_khac_thi_tra_GITHUB_USERNAME_TAKEN_du_khac_hoa_thuong()
    {
        AddStudent("gh-owner@fpt.edu.vn", gitHubUsername: "taken-name");
        var claimant = AddStudent("gh-claimant@fpt.edu.vn");
        _currentUser.UserId = claimant.Id;

        var act = () => SetMine().Handle(new SetMyGitHubUsernameCommand("Taken-Name"), default);

        (await act.Should().ThrowAsync<ConflictException>()).Which.Code.Should().Be(ErrorCodes.GitHubUsernameTaken);
        (await UsernameOf(claimant.Id)).Should().BeNull();
    }

    [Fact]
    public async Task Doi_duoc_bat_cu_luc_nao_va_gui_lai_dung_username_la_idempotent()
    {
        var student = AddStudent("gh-change@fpt.edu.vn", gitHubUsername: "old-name");
        _currentUser.UserId = student.Id;

        await SetMine().Handle(new SetMyGitHubUsernameCommand("new-name"), default);
        var again = await SetMine().Handle(new SetMyGitHubUsernameCommand("NEW-name"), default);

        again.GitHubUsername.Should().Be("new-name");
    }

    [Theory]
    [InlineData("a", true)]
    [InlineData("Abc-123", true)]
    [InlineData("-abc", false)]
    [InlineData("abc-", false)]
    [InlineData("a--b", false)]
    [InlineData("a_b", false)]
    [InlineData("", false)]
    public void Luat_dat_ten_cua_GitHub(string value, bool valid)
    {
        new SetMyGitHubUsernameCommandValidator().Validate(new SetMyGitHubUsernameCommand(value))
            .IsValid.Should().Be(valid);
    }

    [Fact]
    public void Qua_39_ky_tu_thi_khong_hop_le()
    {
        new SetMyGitHubUsernameCommandValidator().Validate(new SetMyGitHubUsernameCommand(new string('a', 40)))
            .IsValid.Should().BeFalse();
    }

    // ── ADM gỡ username bị chiếm ─────────────────────────────────────────────────

    [Fact]
    public async Task Go_username_ghi_audit_kem_ly_do_trong_cung_mot_lan_luu()
    {
        var admin = _db.AddUser("admin-gh@fpt.edu.vn", roleId: RoleNames.Ids.Admin);
        var squatter = AddStudent("gh-squatter@fpt.edu.vn", gitHubUsername: "real-owner");
        _currentUser.UserId = admin.Id;

        var result = await Release().Handle(
            new ReleaseGitHubUsernameCommand(squatter.Id, "Chủ thật gửi ảnh chụp trang GitHub"), default);

        result.ReleasedGitHubUsername.Should().Be("real-owner");
        (await UsernameOf(squatter.Id)).Should().BeNull();

        var log = await _db.Context.AuditLogs.AsNoTracking()
            .SingleAsync(a => a.Action == AuditActions.GitHubUsernameReleased);
        log.UserId.Should().Be(admin.Id);
        log.EntityId.Should().Be(squatter.Id.ToString());
        JsonDocument.Parse(log.NewValues!).RootElement.GetProperty("reason").GetString()
            .Should().Be("Chủ thật gửi ảnh chụp trang GitHub");
    }

    [Fact]
    public async Task Go_username_cua_sinh_vien_chua_khai_thi_tra_GITHUB_USERNAME_NOT_SET()
    {
        var student = AddStudent("gh-none@fpt.edu.vn");

        var act = () => Release().Handle(new ReleaseGitHubUsernameCommand(student.Id, "lý do"), default);

        (await act.Should().ThrowAsync<ConflictException>()).Which.Code.Should().Be(ErrorCodes.GitHubUsernameNotSet);
    }

    [Fact]
    public void Go_username_bat_buoc_co_ly_do()
    {
        new ReleaseGitHubUsernameCommandValidator().Validate(new ReleaseGitHubUsernameCommand(1, "   "))
            .IsValid.Should().BeFalse();
    }

    public void Dispose() => _db.Dispose();
}
