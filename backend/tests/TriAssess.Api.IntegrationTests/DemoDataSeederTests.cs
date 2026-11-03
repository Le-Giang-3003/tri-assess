using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TriAssess.Api.IntegrationTests.TestKit;
using TriAssess.Domain.Academic;
using TriAssess.Domain.Evidence;
using TriAssess.Domain.Framework;
using TriAssess.Domain.Registration;
using TriAssess.Domain.Scheduling;
using TriAssess.Infrastructure.Persistence;

namespace TriAssess.Api.IntegrationTests;

/// <summary>
/// Bộ dữ liệu UAT phải đi qua đúng mọi CHECK / unique index của schema, và không được tự mâu thuẫn với
/// quy tắc nghiệp vụ mà người UAT sẽ kiểm (BR-02, BR-12, niêm phong FR-EVD-05).
/// </summary>
/// <remarks>Host riêng: seeder tạo kỳ, phòng, tài khoản — dùng chung host thì đụng dữ liệu test khác.</remarks>
public sealed class DemoDataSeederTests : IAsyncLifetime
{
    private readonly TriAssessApiFactory _factory = new();

    public async Task InitializeAsync()
    {
        using var scope = _factory.Services.CreateScope();
        await scope.ServiceProvider.GetRequiredService<ApplicationDbContext>().Database.EnsureCreatedAsync();
        await scope.ServiceProvider.GetRequiredService<DatabaseSeeder>().SeedAsync();
        await scope.ServiceProvider.GetRequiredService<DemoDataSeeder>().SeedAsync();
    }

    public Task DisposeAsync()
    {
        _factory.Dispose();
        return Task.CompletedTask;
    }

    private async Task<T> QueryAsync<T>(Func<ApplicationDbContext, Task<T>> query)
    {
        using var scope = _factory.Services.CreateScope();
        return await query(scope.ServiceProvider.GetRequiredService<ApplicationDbContext>());
    }

    [Fact]
    public async Task Seed_du_ba_ky_tam_nhom_va_khung_da_publish()
    {
        var terms = await QueryAsync(db => db.Terms.Select(t => t.Code).ToListAsync());
        Assert.Equal(new[] { "FA26", "SP27", "SU26" }, terms.Order());

        var fallTeams = await QueryAsync(db => db.Teams.CountAsync(t => t.Term.Code == DemoDataSeeder.TermCode));
        Assert.Equal(8, fallTeams);

        var drafts = await QueryAsync(db => db.AssessmentFrameworks.CountAsync(f => f.Status != FrameworkStatuses.Published));
        Assert.Equal(0, drafts);
    }

    [Fact]
    public async Task Chay_lai_khong_sinh_trung()
    {
        var before = await QueryAsync(db => db.Users.CountAsync());
        using (var scope = _factory.Services.CreateScope())
            await scope.ServiceProvider.GetRequiredService<DemoDataSeeder>().SeedAsync();
        Assert.Equal(before, await QueryAsync(db => db.Users.CountAsync()));
    }

    [Fact]
    public async Task BR_02_khong_GVHD_nao_ngoi_hoi_dong_cua_nhom_minh()
    {
        var violations = await QueryAsync(db => db.ReviewSessions
            .Where(s => s.CouncilSlot.Council.Members.Any(m => db.Set<TeamSupervisor>()
                .Any(ts => ts.TeamId == s.TeamId && ts.LecturerId == m.LecturerId)))
            .CountAsync());
        Assert.Equal(0, violations);
    }

    [Fact]
    public async Task BR_12_review_2_giu_it_nhat_mot_phan_bien_cua_review_1()
    {
        var sessions = await QueryAsync(db => db.ReviewSessions
            .Where(s => s.Round.Term.Code == DemoDataSeeder.TermCode)
            .Select(s => new { s.TeamId, s.Round.MilestoneType, Members = s.CouncilSlot.Council.Members.Select(m => m.LecturerId).ToList() })
            .ToListAsync());
        foreach (var r2 in sessions.Where(s => s.MilestoneType == MilestoneTypes.DesignReview))
        {
            var r1 = sessions.Single(s => s.TeamId == r2.TeamId && s.MilestoneType == MilestoneTypes.ScopeReview);
            Assert.NotEmpty(r2.Members.Intersect(r1.Members));
        }
    }

    [Fact]
    public async Task Bo_minh_chung_qua_LockAt_deu_da_niem_phong()
    {
        var now = DateTime.UtcNow;
        var open = await QueryAsync(db => db.Submissions.CountAsync(s => s.LockAt <= now && s.Status != SubmissionStatuses.Sealed));
        Assert.Equal(0, open);

        var artifacts = await QueryAsync(db => db.SubmissionArtifacts.CountAsync());
        Assert.True(artifacts > 60);
    }

    [Fact]
    public async Task Moi_nhom_co_mot_baseline_tru_nhom_lo_han()
    {
        var withoutBaseline = await QueryAsync(db => db.Teams
            .Where(t => t.Term.Code == DemoDataSeeder.TermCode
                && !db.RegistrationFormVersions.Any(v => v.TeamId == t.Id && v.Status == RegistrationVersionStatuses.Baseline))
            .Select(t => t.ProjectCode).ToListAsync());
        Assert.Equal(new[] { "FA26SE108" }, withoutBaseline);
    }

    [Fact]
    public async Task Tai_khoan_UAT_dang_nhap_duoc_tru_tai_khoan_bi_vo_hieu_hoa()
    {
        var client = _factory.CreateClient();
        var pm = await client.PostAsJsonAsync("/api/v1/auth/login", new { email = "hoangnt@fpt.edu.vn", password = DemoDataSeeder.Password });
        Assert.Equal(HttpStatusCode.OK, pm.StatusCode);

        var inactive = await client.PostAsJsonAsync("/api/v1/auth/login", new { email = "tuanma@fpt.edu.vn", password = DemoDataSeeder.Password });
        Assert.Equal(HttpStatusCode.Unauthorized, inactive.StatusCode);
    }
}
