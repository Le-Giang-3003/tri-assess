using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Domain.Academic;
using TriAssess.Domain.Scheduling;

namespace TriAssess.Application.Triangulation.Common;

/// <summary>
/// FR-TRI-01, FR-TRI-02 · Job tính lại quan sát dẫn xuất và kết quả nhận định cho các nhóm đang
/// được đánh giá.
/// </summary>
/// <remarks>
/// <para>
/// Phục vụ: FR-TRI-01, FR-TRI-02 · Quy tắc: BR-34 · NFR-03 (một nhóm trong 2 giây) · NFR-09 ·
/// NFR-13.
/// </para>
/// <para>
/// <b>Vì sao một job theo chu kỳ chứ không đẩy việc từ từng chỗ ghi.</b> Đầu vào của một kết quả
/// nhận định đến từ <b>tám</b> module: tài liệu (EVD), phiếu đăng ký và use case (REG), điểm OGA
/// và điểm danh và lỗi demo (OBS), số đo repository (ANL), kết quả AI (AI), cấu hình mốc (ACD).
/// Đẩy việc từ mọi đường ghi của tám module nghĩa là tám chỗ phải nhớ đẩy, và một chỗ quên là một
/// nhóm có ma trận truy vết đứng im mà không ai biết vì sao. Một job quét theo điều kiện thì
/// không phụ thuộc vào việc ai nhớ gì.
/// </para>
/// <para>
/// <b>Đường tính ngay vẫn có ở những chỗ hội đồng đang chờ kết quả</b> (NFR-03: trong 2 giây):
/// khoá đánh giá, ghi đánh giá External/Internal, kết quả và lỗi demo, điểm danh, điểm OGA, và sau
/// một lần chạy AI thành công. Chúng gọi <see cref="RecomputeTeamAsync"/> sau khi đã lưu; job này là
/// đường bù khi một lần tính ngay bị lỗi.
/// </para>
/// <para>
/// <b>Mỗi nhóm một lần lưu riêng</b>: gom cả lô vào một transaction nghĩa là một nhóm hỏng chặn
/// mọi nhóm còn lại của vòng đó.
/// </para>
/// </remarks>
public sealed class ClaimResultRecomputeService(
    IApplicationDbContext db,
    ClaimResultEngine engine,
    ILogger<ClaimResultRecomputeService> logger)
{
    /// <summary>Số lượt review tối đa xử lý trong MỘT vòng — để một vòng không chạy mãi.</summary>
    /// <remarks>
    /// Chặn trên hạ tầng, không phải ngưỡng nghiệp vụ: phần còn lại thuộc vòng sau. Một kỳ có
    /// khoảng 60 nhóm, nên con số này phủ gần hết một mốc trong một vòng.
    /// </remarks>
    public const int MaxSessionsPerRun = 100;

    /// <summary>
    /// Các trạng thái mốc mà việc tính lại còn có ý nghĩa.
    /// </summary>
    /// <remarks>
    /// Mốc <c>Draft</c> chưa có dữ liệu gì, mốc <c>Closed</c> là chỉ đọc — tính lại ở đó sẽ đổi
    /// kết quả của một đợt đã đóng, trong khi quyết định đã công bố vẫn nói con số cũ.
    /// </remarks>
    public static readonly IReadOnlyList<string> ActiveRoundStatuses =
    [
        RoundStatuses.SlotRegistration,
        RoundStatuses.Scheduling,
        RoundStatuses.Submission,
        RoundStatuses.Reviewing,
    ];

    /// <summary>
    /// Chạy một vòng: tính lại cho mọi lượt review đang hoạt động.
    /// </summary>
    /// <param name="cancellationToken">Token huỷ.</param>
    /// <returns>Số lượt đã tính lại trong vòng này.</returns>
    public async Task<int> RunAsync(CancellationToken cancellationToken)
    {
        var statuses = ActiveRoundStatuses.ToList();

        var targets = await db.ReviewSessions
            .AsNoTracking()
            .Where(s => s.Status != ReviewSessionStatuses.Cancelled
                && statuses.Contains(s.Round.Status))
            .OrderBy(s => s.Id)
            .Take(MaxSessionsPerRun)
            .Select(s => new { s.TeamId, s.RoundId })
            .ToListAsync(cancellationToken);

        var processed = 0;

        foreach (var target in targets)
        {
            if (await TryRecomputeAsync(target.TeamId, target.RoundId, cancellationToken)) processed++;
        }

        return processed;
    }

    /// <summary>
    /// Tính lại NGAY cho một nhóm, gọi sau khi đường ghi đã lưu dữ liệu của nó (NFR-03).
    /// </summary>
    /// <param name="teamId">Nhóm.</param>
    /// <param name="roundId">Mốc; <c>null</c> = mọi mốc đang chạy của nhóm (điểm OGA không gắn mốc).</param>
    /// <param name="cancellationToken">Token huỷ.</param>
    /// <remarks>
    /// <para>KHÔNG ném khi phép tính lỗi, và chỉ tính những mốc mà job định kỳ cũng tính.</para>
    /// <para>
    /// ACID tradeoff: tính ở lần lưu RIÊNG, sau khi dữ liệu người dùng ghi đã commit — đổi lấy việc
    /// một phép tính hỏng không làm mất đánh giá họ vừa nhập. Phần bù: job định kỳ quét lại.
    /// </para>
    /// </remarks>
    public async Task RecomputeTeamAsync(int teamId, int? roundId, CancellationToken cancellationToken)
    {
        var statuses = ActiveRoundStatuses.ToList();

        var roundIds = await db.ReviewSessions
            .AsNoTracking()
            .Where(s => s.TeamId == teamId
                && (roundId == null || s.RoundId == roundId)
                && s.Status != ReviewSessionStatuses.Cancelled
                && statuses.Contains(s.Round.Status))
            .Select(s => s.RoundId)
            .Distinct()
            .ToListAsync(cancellationToken);

        foreach (var id in roundIds) await TryRecomputeAsync(teamId, id, cancellationToken);
    }

    /// <summary>Tính lại một nhóm ở một mốc; lỗi chỉ ghi log. Trả về có tính được hay không.</summary>
    private async Task<bool> TryRecomputeAsync(
        int teamId,
        int roundId,
        CancellationToken cancellationToken)
    {
        // Hai lần: hai thành viên hội đồng lưu cùng lúc thì một phép tính đụng khoá duy nhất hoặc
        // RowVersion của phép kia; đọc lại rồi tính lần hai cho kết quả của CẢ hai lần ghi.
        const int maxAttempts = 2;

        for (var attempt = 1; ; attempt++)
        {
            try
            {
                var changed = await engine.RecomputeAsync(teamId, roundId, cancellationToken);

                if (changed.Count > 0)
                {
                    logger.LogInformation(
                        "Tính lại kết quả nhận định của nhóm {TeamId} ở mốc {RoundId}: "
                        + "{ChangedCount} nhận định đổi ({ChangedCodes}).",
                        teamId,
                        roundId,
                        changed.Count,
                        string.Join(", ", changed));
                }

                return true;
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                // Bỏ entity của lần hỏng, nếu không lần lưu sau trên cùng context lưu lại đúng chúng.
                db.ChangeTracker.Clear();

                if (ex is DbUpdateException && attempt < maxAttempts) continue;

                // Một nhóm hỏng KHÔNG chặn các nhóm còn lại; vòng sau thử lại chính nó, và vì
                // phép tính là idempotent nên chạy lại không sinh dữ liệu trùng.
                logger.LogError(
                    ex,
                    "Tính lại kết quả nhận định của nhóm {TeamId} ở mốc {RoundId} đã lỗi.",
                    teamId,
                    roundId);

                return false;
            }
        }
    }
}
