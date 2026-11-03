using System.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Domain.Evidence;
using TriAssess.Domain.Scheduling;

namespace TriAssess.Application.Evidence.Common;

/// <summary>
/// FR-EVD-05 · Niêm phong bộ minh chứng của MỌI nhóm đã có lịch, tại <c>LockAt</c> của nhóm đó.
/// </summary>
/// <remarks>
/// <para>
/// <b>Không có endpoint người dùng</b>: đây là job nền chạy mỗi 5 phút. Niêm phong là thứ làm cho
/// BR-19 có nghĩa — từ mốc này, bộ minh chứng không bao giờ đổi, nên hội đồng, AI và Analytics
/// nhìn đúng cùng một bộ tài liệu và cùng một commit.
/// </para>
/// <para>
/// <b>Bốn tính chất mà đặc tả đòi, và chỗ hiện thực chúng:</b>
/// </para>
/// <list type="table">
/// <item>
/// <term>Idempotent (NFR-09)</term>
/// <description>Truy vấn chỉ lấy bộ CHƯA <c>Sealed</c> và đã quá <c>LockAt</c>; chạy lại không
/// chạm tới bộ đã niêm phong. Mỗi bộ được chốt trong transaction riêng, nên một lần chạy bị cắt
/// giữa đường để lại dữ liệu đúng cho những bộ đã xong.</description>
/// </item>
/// <item>
/// <term>Tự bù sau khởi động lại (NFR-09)</term>
/// <description>Điều kiện là <c>LockAt &lt;= now</c>, không phải <c>LockAt</c> nằm trong 5 phút
/// vừa qua. Hệ thống tắt hai ngày thì lần chạy đầu sau khi bật sẽ chốt hết phần bị bỏ.</description>
/// </item>
/// <item>
/// <term>Lỗi GitHub không chặn (NFR-10)</term>
/// <description><c>CommitSha</c> để <c>null</c> và bộ vẫn được chốt. Trạng thái đó đã được khai là
/// hợp lệ ở Database Design §7.2.</description>
/// </item>
/// <item>
/// <term>Bỏ qua lượt <c>Cancelled</c></term>
/// <description>Nhóm bị huỷ lượt không có buổi nào để chấm, nên niêm phong bộ của họ chỉ tạo ra
/// dữ liệu không ai dùng.</description>
/// </item>
/// </list>
/// <para>
/// <b>ACID tradeoff: GitHub được gọi NGOÀI transaction</b> — đổi lấy việc không giữ khoá dòng
/// trong lúc chờ một dịch vụ ngoài có thể mất vài giây. Chấp nhận được vì phần bị tách ra
/// (<c>CommitSha</c>) là <i>bổ sung</i>: bộ vẫn chốt đúng dù nó <c>null</c>, và nó không bao giờ
/// được ghi lại sau đó — BR-19 cấm, và việc chụp muộn sẽ cho một commit khác với lúc niêm phong.
/// </para>
/// </remarks>
public sealed class SubmissionSealer(
    IApplicationDbContext db,
    IGitHubRepositoryClient gitHub,
    IDateTimeProvider clock,
    ILogger<SubmissionSealer> logger)
{
    /// <summary>
    /// Số bộ xử lý tối đa trong một lần chạy.
    /// </summary>
    /// <remarks>
    /// Chia lô để job không giữ khoá quá lâu khi có hàng trăm nhóm cùng hạn (CLAUDE.md §2.5). Phần
    /// còn lại được lần chạy sau — 5 phút sau — xử lý, và vì điều kiện là <c>LockAt &lt;= now</c>
    /// nên không bộ nào bị bỏ sót.
    /// </remarks>
    public const int BatchSize = 100;

    public async Task<SealingRunResultDto> RunAsync(CancellationToken cancellationToken)
    {
        var now = clock.UtcNow;

        var due = await db.Submissions
            .AsNoTracking()
            .Where(s => s.Status != SubmissionStatuses.Sealed && s.LockAt != null && s.LockAt <= now)
            .OrderBy(s => s.LockAt)
            .Take(BatchSize)
            .Select(s => new { s.Id, s.TeamId, s.RoundId })
            .ToListAsync(cancellationToken);

        var sealedCount = 0;
        var autoFinalized = 0;
        var incomplete = 0;
        var shaCaptured = 0;
        var skippedCancelled = 0;

        foreach (var candidate in due)
        {
            // Lượt Cancelled thì bỏ qua — nhóm đó không có buổi nào để chấm.
            var hasActiveSession = await db.ReviewSessions.AnyAsync(
                s => s.RoundId == candidate.RoundId
                    && s.TeamId == candidate.TeamId
                    && s.Status != ReviewSessionStatuses.Cancelled,
                cancellationToken);

            if (!hasActiveSession)
            {
                skippedCancelled++;
                continue;
            }

            // Gọi GitHub TRƯỚC transaction (xem ACID tradeoff ở phần remarks).
            var commitSha = await TryCaptureCommitShaAsync(candidate.TeamId, cancellationToken);

            var outcome = await SealOneAsync(candidate.Id, commitSha, cancellationToken);

            if (outcome is null) continue;

            sealedCount++;
            if (outcome.Value.WasAutoFinalized) autoFinalized++;
            if (outcome.Value.WasIncomplete) incomplete++;
            if (commitSha is not null) shaCaptured++;
        }

        if (sealedCount > 0 || skippedCancelled > 0)
        {
            logger.LogInformation(
                "Niêm phong {SealedCount} bộ minh chứng ({AutoFinalized} tự chốt, {Incomplete} thiếu "
                + "tài liệu, {ShaCaptured} lấy được commit), bỏ qua {SkippedCancelled} lượt đã huỷ.",
                sealedCount, autoFinalized, incomplete, shaCaptured, skippedCancelled);
        }

        return new SealingRunResultDto
        {
            SealedCount = sealedCount,
            AutoFinalizedCount = autoFinalized,
            IncompleteCount = incomplete,
            CommitShaCapturedCount = shaCaptured,
            SkippedCancelledCount = skippedCancelled,
        };
    }

    /// <summary>
    /// Chốt MỘT bộ trong transaction riêng. Trả <c>null</c> nếu bộ đã được niêm phong bởi một lần
    /// chạy khác giữa lúc đọc danh sách và lúc ghi.
    /// </summary>
    /// <remarks>
    /// Transaction <c>Serializable</c> vì đây là phép <i>kiểm rồi ghi</i>: hai tiến trình job cùng
    /// chạy (deploy nhiều instance) đều đọc bộ ở <c>Draft</c> và cùng chốt nó. Concurrency token
    /// <c>RowVersion</c> là lưới an toàn thứ hai, và nó cũng là thứ chặn một lần tải lên đang diễn
    /// ra cùng lúc (CLAUDE.md §2.5).
    /// </remarks>
    private async Task<(bool WasAutoFinalized, bool WasIncomplete)?> SealOneAsync(
        int submissionId,
        string? commitSha,
        CancellationToken cancellationToken)
    {
        try
        {
            return await db.ExecuteInTransactionAsync(
                async ct =>
                {
                    // Đọc LẠI trong lambda: operation có thể chạy lại với change tracker đã xoá
                    // sạch (CLAUDE.md bẫy #9).
                    var submission = await db.Submissions.FirstOrDefaultAsync(
                        s => s.Id == submissionId, ct);

                    if (submission is null || submission.IsSealed)
                    {
                        return ((bool WasAutoFinalized, bool WasIncomplete)?)null;
                    }

                    var requiredTags = await db.RoundRequiredArtifactTypes
                        .Where(r => r.RoundId == submission.RoundId)
                        .Select(r => r.ArtifactTypeCode)
                        .ToListAsync(ct);

                    var submittedTags = await db.SubmissionArtifacts
                        .Where(a => a.SubmissionId == submission.Id)
                        .Select(a => a.ArtifactTypeCode)
                        .Distinct()
                        .ToListAsync(ct);

                    // FR-EVD-05 [v1.1] · chưa nộp gì HOẶC thiếu tag bắt buộc → IsIncomplete.
                    // Nhóm VẪN giữ lượt review; các nhận định về nộp tài liệu nhận quan sát
                    // Industry không đạt qua quy tắc dẫn xuất (FR-TRI-01).
                    var isIncomplete = submittedTags.Count == 0
                        || requiredTags.Except(submittedTags).Any();

                    var wasAutoFinalized = submission.Status == SubmissionStatuses.Draft;

                    submission.Status = SubmissionStatuses.Sealed;
                    submission.SealedAt = clock.UtcNow;
                    submission.IsAutoFinalized = wasAutoFinalized;
                    submission.IsIncomplete = isIncomplete;
                    submission.CommitSha = commitSha;

                    await db.SaveChangesAsync(ct);

                    return (wasAutoFinalized, isIncomplete);
                },
                IsolationLevel.Serializable,
                cancellationToken);
        }
        catch (Exception ex)
        {
            // Một bộ hỏng KHÔNG được làm cả lần chạy đổ: những bộ còn lại vẫn phải được chốt đúng
            // hạn. Lần chạy sau sẽ thử lại bộ này vì nó vẫn thoả `LockAt <= now`.
            logger.LogError(ex, "Không niêm phong được bộ minh chứng {SubmissionId}.", submissionId);
            return null;
        }
    }

    /// <summary>
    /// HEAD của nhánh mặc định của nhóm (BR-18). <c>null</c> khi nhóm chưa khai repository hoặc
    /// GitHub lỗi — <b>không chặn niêm phong</b> (NFR-10).
    /// </summary>
    private async Task<string?> TryCaptureCommitShaAsync(int teamId, CancellationToken cancellationToken)
    {
        var repository = await db.TeamRepositories
            .AsNoTracking()
            .Where(r => r.TeamId == teamId && r.IsActive)
            .Select(r => new { r.Owner, r.Name, r.DefaultBranch })
            .FirstOrDefaultAsync(cancellationToken);

        if (repository is null) return null;

        try
        {
            return await gitHub.TryGetHeadCommitShaAsync(
                repository.Owner, repository.Name, repository.DefaultBranch, cancellationToken);
        }
        catch (Exception ex)
        {
            // IGitHubRepositoryClient đã cam kết không ném; bắt ở đây là lưới an toàn cho một hiện
            // thực tương lai phá cam kết đó — vì hậu quả là niêm phong của cả kỳ bị chặn.
            logger.LogWarning(
                ex,
                "Không lấy được HEAD của repository nhóm {TeamId}; niêm phong tiếp tục với "
                + "CommitSha = null (NFR-10).",
                teamId);

            return null;
        }
    }
}
