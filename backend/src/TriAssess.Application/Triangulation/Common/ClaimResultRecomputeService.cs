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
/// <b>Đường đẩy việc vẫn tồn tại ở hai chỗ quan trọng nhất</b>, nơi độ trễ vài phút là không chấp
/// nhận được: sau một lần chạy AI thành công, và sau khi hội đồng khoá đánh giá (BR-31 mở trụ
/// Industry ngay lúc đó). Hai chỗ đó gọi <see cref="ClaimResultEngine"/> qua hàng đợi nền.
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
            try
            {
                var changed = await engine.RecomputeAsync(
                    target.TeamId, target.RoundId, cancellationToken);

                processed++;

                if (changed.Count > 0)
                {
                    logger.LogInformation(
                        "Tính lại kết quả nhận định của nhóm {TeamId} ở mốc {RoundId}: "
                        + "{ChangedCount} nhận định đổi ({ChangedCodes}).",
                        target.TeamId,
                        target.RoundId,
                        changed.Count,
                        string.Join(", ", changed));
                }
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                // Một nhóm hỏng KHÔNG chặn các nhóm còn lại; vòng sau thử lại chính nó, và vì
                // phép tính là idempotent nên chạy lại không sinh dữ liệu trùng.
                logger.LogError(
                    ex,
                    "Tính lại kết quả nhận định của nhóm {TeamId} ở mốc {RoundId} đã lỗi.",
                    target.TeamId,
                    target.RoundId);
            }
        }

        return processed;
    }
}
