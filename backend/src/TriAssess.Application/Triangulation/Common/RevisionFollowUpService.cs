using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Domain.Triangulation;

namespace TriAssess.Application.Triangulation.Common;

/// <summary>
/// FR-TRI-10 · Job theo dõi hạn sửa: tới <c>RevisionDueAt</c>, kết luận nhóm đã hoàn thành các mục
/// bắt buộc hay chưa — và hạ kết luận hiệu lực xuống <c>Redo</c> nếu chưa (BR-30).
/// </summary>
/// <remarks>
/// <para>
/// Phục vụ: FR-TRI-10 · Quy tắc: BR-30 (quá hạn mà còn mục bắt buộc chưa xác minh → kết luận hiệu
/// lực là <c>Redo</c> cho nhóm VÀ mọi sinh viên) · NFR-09 (job tự bù) · NFR-13.
/// </para>
/// <para>
/// <b>Đây là chỗ DUY NHẤT ghi <c>EffectiveOutcome</c> khác <c>FinalOutcome</c>.</b> Lý do tách ba
/// cột kết luận nằm ở <see cref="MilestoneDecision"/>: quyết định của hội đồng đã công bố là bản
/// ghi không được sửa, nên BR-30 hạ <i>kết luận hiệu lực</i> chứ không sửa <i>kết luận hội đồng đã
/// chọn</i>. Ghi vào <c>FinalOutcome</c> ở đây sẽ làm biên bản đã phát cho nhóm nói khác dữ liệu.
/// </para>
/// <para>
/// <b>Điều kiện quét là <i>"đã công bố, đã tới hạn, chưa theo dõi"</i></b>, không phải một lịch
/// chạy. Nhờ vậy job tự bù sau khi khởi động lại (NFR-09): một quyết định tới hạn trong lúc hệ
/// thống dừng vẫn được xử lý ở vòng kế tiếp, và một quyết định đã theo dõi không bị xử lý hai lần —
/// <c>FollowUpResult</c> là cờ idempotent.
/// </para>
/// <para>
/// <b>Mỗi quyết định một lần lưu riêng.</b> Gom cả lô vào một transaction nghĩa là một quyết định
/// hỏng sẽ chặn mọi quyết định còn lại của vòng đó.
/// </para>
/// </remarks>
public sealed class RevisionFollowUpService(
    IApplicationDbContext db,
    DecisionNotifier notifier,
    IDateTimeProvider clock,
    ILogger<RevisionFollowUpService> logger)
{
    /// <summary>Số quyết định tối đa xử lý trong MỘT vòng — để một vòng không chạy mãi.</summary>
    /// <remarks>
    /// Chặn trên hạ tầng, không phải ngưỡng nghiệp vụ: phần còn lại thuộc vòng sau, và vì điều
    /// kiện quét là <i>"chưa theo dõi"</i> nên không quyết định nào bị bỏ sót.
    /// </remarks>
    public const int MaxDecisionsPerRun = 50;

    /// <summary>
    /// Chạy một vòng theo dõi: xử lý mọi quyết định đã công bố, đã tới hạn sửa và chưa theo dõi.
    /// </summary>
    /// <param name="cancellationToken">Token huỷ.</param>
    /// <returns>Số quyết định đã xử lý trong vòng này.</returns>
    public async Task<int> RunAsync(CancellationToken cancellationToken)
    {
        var now = clock.UtcNow;

        var dueDecisionIds = await db.MilestoneDecisions
            .AsNoTracking()
            .Where(d => d.Status == DecisionStatuses.Published
                && d.RevisionDueAt != null
                && d.RevisionDueAt <= now
                && d.FollowUpResult == null)
            .OrderBy(d => d.RevisionDueAt)
            .Take(MaxDecisionsPerRun)
            .Select(d => d.Id)
            .ToListAsync(cancellationToken);

        var processed = 0;

        foreach (var decisionId in dueDecisionIds)
        {
            try
            {
                if (await FollowUpAsync(decisionId, cancellationToken)) processed++;
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                // Một quyết định hỏng KHÔNG chặn các quyết định còn lại; vì `FollowUpResult` vẫn
                // null nên vòng sau thử lại chính nó.
                logger.LogError(
                    ex, "Theo dõi hạn sửa của quyết định {DecisionId} đã lỗi.", decisionId);
            }
        }

        return processed;
    }

    /// <summary>
    /// Theo dõi MỘT quyết định: kiểm các mục bắt buộc, ghi kết quả, và hạ kết luận nếu cần.
    /// </summary>
    /// <param name="decisionId">Quyết định đã tới hạn sửa.</param>
    /// <param name="cancellationToken">Token huỷ.</param>
    /// <returns><c>false</c> khi quyết định không còn thoả điều kiện (đã có ai theo dõi trước).</returns>
    /// <remarks>
    /// <c>public</c> để unit test gọi trực tiếp một quyết định mà không phải dựng cả một lô — cùng
    /// mẫu với <c>SubmissionSealer</c> của EVD.
    /// </remarks>
    public async Task<bool> FollowUpAsync(int decisionId, CancellationToken cancellationToken)
    {
        var decision = await db.MilestoneDecisions
            .FirstOrDefaultAsync(d => d.Id == decisionId, cancellationToken);

        // Đọc lại trong transaction riêng: một quyết định có thể vừa được theo dõi bởi một
        // instance khác giữa lúc quét và lúc xử lý.
        if (decision is null
            || decision.Status != DecisionStatuses.Published
            || decision.FollowUpResult is not null
            || decision.RevisionDueAt is null)
        {
            return false;
        }

        var pendingItemCodes = await db.ActionItems
            .AsNoTracking()
            .Where(i => i.DecisionId == decision.Id
                && i.Priority == ActionItemPriorities.Mandatory
                && i.Status != ActionItemStatuses.Verified)
            .OrderBy(i => i.Code)
            .Select(i => i.Code)
            .ToListAsync(cancellationToken);

        decision.FollowUpAt = clock.UtcNow;

        if (pendingItemCodes.Count == 0)
        {
            decision.FollowUpResult = RevisionFollowUpResults.Completed;
        }
        else
        {
            decision.FollowUpResult = RevisionFollowUpResults.Failed;

            // BR-30 · Hạ kết luận HIỆU LỰC của nhóm và của MỌI sinh viên xuống Redo. Áp cho từng
            // sinh viên chứ không chỉ cho nhóm: BR-35 nói kết luận của sinh viên không bao giờ tốt
            // hơn của nhóm, nên để nguyên phần của sinh viên sẽ phá chính quy tắc đó.
            decision.EffectiveOutcome = MilestoneOutcomes.Redo;

            var studentOutcomes = await db.DecisionStudentOutcomes
                .Where(o => o.DecisionId == decision.Id)
                .ToListAsync(cancellationToken);

            foreach (var outcome in studentOutcomes)
            {
                outcome.EffectiveOutcome = MilestoneOutcomes.Redo;
            }
        }

        await db.SaveChangesAsync(cancellationToken);

        // Gửi thư SAU khi đã commit (CLAUDE.md §2.5): một đợt SMTP chết không được làm kết quả
        // theo dõi mất, và `DecisionNotifier` cũng không bao giờ ném.
        await notifier.NotifyRevisionFollowUpAsync(decision, pendingItemCodes, cancellationToken);

        logger.LogInformation(
            "Theo dõi hạn sửa quyết định {DecisionId}: {Result}. Mục bắt buộc chưa xác minh: {Count}.",
            decision.Id,
            decision.FollowUpResult,
            pendingItemCodes.Count);

        return true;
    }
}
