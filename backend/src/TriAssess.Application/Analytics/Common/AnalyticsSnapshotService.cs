using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Domain.Analytics;
using TriAssess.Domain.Evidence;

namespace TriAssess.Application.Analytics.Common;

/// <summary>
/// FR-ANL-02 · Chụp số đo TẠI thời điểm niêm phong và ghi lại phiên bản công cụ.
/// </summary>
/// <remarks>
/// <para>
/// <b>Không có endpoint người dùng.</b> Việc này được đẩy vào hàng đợi nền ngay sau khi job niêm
/// phong (FR-EVD-05) commit, và chạy lại được bất kỳ lúc nào.
/// </para>
/// <para>
/// <b>Vì sao snapshot tồn tại.</b> Dashboard của FR-ANL-03 đọc dữ liệu sống, nên con số của nó
/// đổi theo từng commit mới. Quyết định của một mốc thì phải giải thích được bằng con số mà hội
/// đồng đã thấy, mãi mãi (BR-19). Hai mục đích trái nhau nên chúng cần hai đường dữ liệu, và
/// đường thứ hai là bảng này.
/// </para>
/// <para>
/// <b>Idempotent</b> (NFR-09): <see cref="RunAsync"/> chỉ lấy bộ minh chứng đã <c>Sealed</c> mà
/// CHƯA có snapshot <c>Succeeded</c> nào. Chạy lại sau khi khởi động lại không sinh bản trùng,
/// và một bộ từng <c>Failed</c> vì GitHub lỗi sẽ được thử lại ở lần chạy sau — đó là đường BÙ của
/// nó.
/// </para>
/// <para>
/// <b>Lỗi công cụ KHÔNG ném</b> (BR-34, NFR-10): snapshot được ghi ở <c>Failed</c> kèm lý do, và
/// nhận định liên quan hiện là <i>"thiếu bằng chứng"</i>. Niêm phong đã xảy ra trước đó và không
/// bị ảnh hưởng.
/// </para>
/// </remarks>
public sealed class AnalyticsSnapshotService(
    IApplicationDbContext db,
    MetricCalculator metricCalculator,
    IDateTimeProvider clock,
    ILogger<AnalyticsSnapshotService> logger)
{
    /// <summary>Số bộ minh chứng xử lý tối đa trong một lần chạy — chia lô như job niêm phong.</summary>
    public const int BatchSize = 50;

    /// <summary>
    /// Phiên bản công cụ ghi vào <c>AnalyticsSnapshots.ToolVersions</c>.
    /// </summary>
    /// <remarks>
    /// Hiện chỉ có GitHub: SonarQube và nguồn phủ test chưa được nối (SRS §4.1 interface 3 và 4),
    /// nên ghi tên chúng vào đây sẽ là một lời khai không đúng về thứ đã dùng để đo. Khi chúng
    /// được nối thì thêm khoá, không đổi hình dạng cột.
    /// </remarks>
    private const string GitHubApiVersion = "rest-2022-11-28";

    /// <summary>
    /// Chụp snapshot cho MỌI bộ minh chứng đã niêm phong mà chưa có snapshot thành công
    /// (FR-ANL-02).
    /// </summary>
    public async Task<AnalyticsSnapshotRunResult> RunAsync(CancellationToken cancellationToken)
    {
        var due = await db.Submissions
            .AsNoTracking()
            .Where(s => s.Status == SubmissionStatuses.Sealed)
            .Where(s => !db.AnalyticsSnapshots.Any(
                a => a.SubmissionId == s.Id && a.Status == AnalyticsSnapshotStatuses.Succeeded))
            .OrderBy(s => s.SealedAt)
            .Take(BatchSize)
            .Select(s => s.Id)
            .ToListAsync(cancellationToken);

        var succeeded = 0;
        var failed = 0;

        foreach (var submissionId in due)
        {
            try
            {
                var snapshot = await CaptureForSubmissionAsync(submissionId, cancellationToken);

                if (snapshot is null) continue;
                if (snapshot.Status == AnalyticsSnapshotStatuses.Succeeded) succeeded++;
                else failed++;
            }
            catch (Exception ex)
            {
                // Một bộ hỏng không được làm cả lần chạy đổ; lần sau thử lại vì bộ đó vẫn chưa có
                // snapshot `Succeeded`.
                logger.LogError(
                    ex, "Không chụp được snapshot số đo cho bộ minh chứng {SubmissionId}.", submissionId);
                failed++;
            }
        }

        if (succeeded > 0 || failed > 0)
        {
            logger.LogInformation(
                "Chụp snapshot số đo: {Succeeded} thành công, {Failed} thất bại, trên {Examined} bộ.",
                succeeded, failed, due.Count);
        }

        return new AnalyticsSnapshotRunResult(due.Count, succeeded, failed);
    }

    /// <summary>
    /// Chụp snapshot cho MỘT bộ minh chứng đã niêm phong. Trả <c>null</c> khi bộ không đủ điều
    /// kiện (chưa niêm phong, hoặc nhóm chưa khai repository).
    /// </summary>
    /// <remarks>
    /// <para>
    /// Nhóm chưa khai repository thì KHÔNG ghi snapshot <c>Failed</c>: đó không phải lỗi công cụ
    /// mà là một bước nhóm chưa làm, và nó đã có nhận định riêng để phản ánh
    /// (<c>repository.declared_with_usernames</c>, R1-12). Ghi <c>Failed</c> ở đây sẽ làm
    /// dashboard vận hành hiện một lỗi mà không ai sửa được.
    /// </para>
    /// <para>
    /// <see cref="Submission.SealedAt"/> được dùng làm mốc tính, KHÔNG phải thời điểm hiện tại:
    /// job có thể chạy muộn vài phút, và trong khoảng đó nhóm vẫn đẩy commit được. Lấy giờ hiện
    /// tại sẽ đưa những commit sau niêm phong vào số đo, trái BR-19.
    /// </para>
    /// </remarks>
    public async Task<AnalyticsSnapshot?> CaptureForSubmissionAsync(
        int submissionId,
        CancellationToken cancellationToken)
    {
        var submission = await db.Submissions
            .AsNoTracking()
            .Where(s => s.Id == submissionId)
            .Select(s => new { s.Id, s.TeamId, s.RoundId, s.Status, s.SealedAt, s.CommitSha })
            .FirstOrDefaultAsync(cancellationToken);

        if (submission is null || submission.Status != SubmissionStatuses.Sealed) return null;

        var repository = await db.TeamRepositories
            .AsNoTracking()
            .Where(r => r.TeamId == submission.TeamId && r.IsActive)
            .Select(r => new { r.Id })
            .FirstOrDefaultAsync(cancellationToken);

        if (repository is null) return null;

        var asOf = submission.SealedAt ?? clock.UtcNow;

        var snapshot = new AnalyticsSnapshot
        {
            RepositoryId = repository.Id,
            SubmissionId = submission.Id,

            // `CommitSha` của bộ có thể `null` khi GitHub lỗi lúc niêm phong (NFR-10). Cột của
            // snapshot thì NOT NULL, nên dùng một giá trị nói rõ "không biết commit nào" thay vì
            // chặn cả việc chụp — các số đo theo tuần và theo tác giả vẫn đúng và vẫn có ích.
            CommitSha = submission.CommitSha ?? UnknownCommitSha,
            Status = AnalyticsSnapshotStatuses.Running,
            CollectedAt = clock.UtcNow,
        };

        db.AnalyticsSnapshots.Add(snapshot);
        await db.SaveChangesAsync(cancellationToken);

        try
        {
            var result = await metricCalculator.CalculateAsync(
                submission.TeamId, repository.Id, submission.RoundId, asOf, cancellationToken);

            foreach (var sample in result.Values)
            {
                db.MetricValues.Add(new MetricValue
                {
                    SnapshotId = snapshot.Id,
                    MetricKey = sample.MetricKey,
                    StudentId = sample.StudentId,
                    Value = sample.Value,
                });
            }

            snapshot.Status = AnalyticsSnapshotStatuses.Succeeded;
            snapshot.ToolVersions = JsonSerializer.Serialize(
                new Dictionary<string, string> { [MetricProviders.GitHub] = GitHubApiVersion });

            await db.SaveChangesAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            // BR-34 · lỗi công cụ không phải lỗi của nhóm. Ghi lý do rồi để nhận định hiện "thiếu
            // bằng chứng"; lần chạy sau sẽ thử lại vì bộ này vẫn chưa có snapshot `Succeeded`.
            logger.LogWarning(
                ex,
                "Snapshot {SnapshotId} của bộ minh chứng {SubmissionId} thất bại; nhận định liên "
                + "quan sẽ hiện thiếu bằng chứng (BR-34).",
                snapshot.Id,
                submission.Id);

            db.ChangeTracker.Clear();

            var failing = await db.AnalyticsSnapshots
                .FirstOrDefaultAsync(a => a.Id == snapshot.Id, cancellationToken);

            if (failing is not null)
            {
                failing.Status = AnalyticsSnapshotStatuses.Failed;
                failing.ErrorMessage = Describe(ex);
                await db.SaveChangesAsync(cancellationToken);
            }

            return failing ?? snapshot;
        }

        return snapshot;
    }

    /// <summary>
    /// Giá trị của <c>CommitSha</c> khi niêm phong không lấy được HEAD — xem ghi chú trong
    /// <see cref="CaptureForSubmissionAsync"/>.
    /// </summary>
    /// <remarks>
    /// Đúng 40 ký tự để thoả cột <c>char(40)</c>, và toàn số 0 vì đó là giá trị mà Git dùng cho
    /// "không có commit" — người đọc log Git nhận ra ngay.
    /// </remarks>
    public const string UnknownCommitSha = "0000000000000000000000000000000000000000";

    /// <summary>
    /// Thông điệp ghi vào <c>ErrorMessage</c>.
    /// </summary>
    /// <remarks>
    /// Chỉ lấy loại và message, KHÔNG lấy stack trace: cột này được trả ra API cho GVHD và PM
    /// đọc (<c>docs/api/anl.md</c>), và stack trace là chi tiết nội bộ không nên ra ngoài
    /// (CLAUDE.md §3.4). Stack trace đầy đủ đã nằm trong log.
    /// </remarks>
    private static string Describe(Exception ex) =>
        $"{ex.GetType().Name}: {ex.Message}";
}

/// <summary>Kết quả một lần chạy job chụp snapshot (FR-ANL-02).</summary>
/// <param name="SubmissionsExamined">Số bộ minh chứng đến hạn chụp.</param>
/// <param name="SucceededCount">Số snapshot chụp xong.</param>
/// <param name="FailedCount">Số snapshot thất bại — KHÔNG chặn niêm phong hay quyết định (BR-34).</param>
public sealed record AnalyticsSnapshotRunResult(
    int SubmissionsExamined,
    int SucceededCount,
    int FailedCount);
