using System.Net;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using TriAssess.Application.UnitTests.TestKit;
using TriAssess.Infrastructure.Evidence;
using TriAssess.Infrastructure.GitHub;

namespace TriAssess.Application.UnitTests.Analytics;

/// <summary>
/// FR-ANL-01 <i>"aware of rate limits"</i> · NFR-10 — cổng hạn mức GitHub dùng chung.
/// </summary>
/// <remarks>
/// Bốn tình huống ở đây đều là loại lỗi mà hệ thống vẫn "chạy" khi làm sai, chỉ là sai người chịu
/// hậu quả: hết hạn mức bị hiểu thành không có quyền, job nền hút hết phần của người dùng, hoặc
/// lời gọi bị chặn lại được thử lại ngay và kéo dài thời gian bị chặn.
/// </remarks>
public sealed class GitHubRateLimitGateTests
{
    private static readonly DateTime Now = new(2026, 12, 12, 8, 0, 0, DateTimeKind.Utc);

    private static (GitHubRateLimitGate Gate, FakeClock Clock) Build(int reserve = 100)
    {
        var clock = new FakeClock(Now);

        var gate = new GitHubRateLimitGate(
            clock,
            Options.Create(new GitHubOptions { ReserveRequestsForUserActions = reserve }),
            NullLogger<GitHubRateLimitGate>.Instance);

        return (gate, clock);
    }

    private static HttpResponseMessage Response(
        HttpStatusCode status,
        int? remaining = null,
        DateTime? resetAt = null,
        int? retryAfterSeconds = null)
    {
        var response = new HttpResponseMessage(status);

        if (remaining is { } value)
        {
            response.Headers.Add("x-ratelimit-remaining", value.ToString());
        }

        if (resetAt is { } reset)
        {
            response.Headers.Add(
                "x-ratelimit-reset",
                new DateTimeOffset(reset).ToUnixTimeSeconds().ToString());
        }

        if (retryAfterSeconds is { } seconds)
        {
            response.Headers.Add("Retry-After", seconds.ToString());
        }

        return response;
    }

    [Fact]
    public void Het_han_muc_chan_moi_loi_goi_toi_khi_cua_so_mo_lai()
    {
        var (gate, clock) = Build();

        using var response = Response(
            HttpStatusCode.Forbidden, remaining: 0, resetAt: Now.AddMinutes(30));

        gate.Observe(response).Should().BeTrue();

        gate.TryEnter(background: false, out var reason).Should().BeFalse();
        reason.Should().Contain("hết hạn mức");

        clock.Advance(TimeSpan.FromMinutes(31));

        gate.TryEnter(background: false, out _).Should().BeTrue();
    }

    [Fact]
    public void Loi_403_KHONG_do_han_muc_thi_khong_chan_gi_ca()
    {
        // Phân biệt được hai thứ này mới là điểm của cả lớp: một bên thử lại sau là xong, một bên
        // thử lại bao nhiêu lần cũng thế vì hệ thống không có quyền trên repository đó.
        var (gate, _) = Build();

        using var response = Response(HttpStatusCode.Forbidden, remaining: 4999);

        gate.Observe(response).Should().BeFalse();
        gate.TryEnter(background: false, out _).Should().BeTrue();
        gate.TryEnter(background: true, out _).Should().BeTrue();
    }

    [Fact]
    public void Secondary_rate_limit_cho_dung_khoang_Retry_After()
    {
        // Secondary limit trả 403 kèm Retry-After và KHÔNG kèm remaining = 0.
        var (gate, clock) = Build();

        using var response = Response(HttpStatusCode.Forbidden, retryAfterSeconds: 45);

        gate.Observe(response).Should().BeTrue();
        gate.TryEnter(background: false, out _).Should().BeFalse();

        clock.Advance(TimeSpan.FromSeconds(46));

        gate.TryEnter(background: false, out _).Should().BeTrue();
    }

    [Fact]
    public void Job_nen_nhuong_phan_du_tru_cho_thao_tac_cua_nguoi_dung()
    {
        var (gate, _) = Build(reserve: 100);

        using var response = Response(
            HttpStatusCode.OK, remaining: 80, resetAt: Now.AddMinutes(20));

        gate.Observe(response).Should().BeFalse();

        gate.TryEnter(background: true, out var reason).Should().BeFalse();
        reason.Should().Contain("dự trữ");

        // Thao tác của người dùng vẫn đi được — đó là lý do phần dự trữ tồn tại.
        gate.TryEnter(background: false, out _).Should().BeTrue();
    }

    [Fact]
    public void Cua_so_moi_mo_lai_duong_cho_job_nen()
    {
        var (gate, clock) = Build(reserve: 100);

        using var response = Response(
            HttpStatusCode.OK, remaining: 3, resetAt: Now.AddMinutes(10));

        gate.Observe(response);
        gate.TryEnter(background: true, out _).Should().BeFalse();

        clock.Advance(TimeSpan.FromMinutes(11));

        gate.TryEnter(background: true, out _).Should().BeTrue();
    }
}
