using System.Globalization;
using Microsoft.EntityFrameworkCore;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Domain.Framework;
using TriAssess.Domain.SystemConfig;

namespace TriAssess.Application.Analytics.Common;

/// <summary>
/// Tra NGƯỠNG của bốn quy tắc cảnh báo sớm (FR-ANL-04) — từ khung đánh giá của mốc, hoặc từ
/// <c>SystemSettings</c> khi không nhận định nào định nghĩa ngưỡng đó.
/// </summary>
/// <remarks>
/// <para>
/// <b>Đây là chỗ NFR-21 được giữ cho module ANL.</b> FR-ANL-04 liệt kê bốn quy tắc với những con
/// số (<i>"dưới 20 use case cỡ trung"</i>), nhưng không con số nào được phép nằm trong code: PM
/// sửa ngưỡng của khung thì cảnh báo phải đổi theo, nếu không thì nhóm nhận cảnh báo trái với
/// điều kiện thật của mốc.
/// </para>
/// <para>
/// <b>Hai nguồn ngưỡng, và lý do cần cả hai:</b>
/// </para>
/// <list type="table">
/// <item>
/// <term>Khung đánh giá</term>
/// <description>
/// Ba quy tắc có nhận định tương ứng, nên ngưỡng của chúng ĐÃ tồn tại ở đó:
/// <c>usecase.medium_completed_count</c> → <c>ClaimDefinitions.Threshold</c> của <c>B2</c>;
/// <c>commit_week_concentration</c> → <c>ClaimSources.PassThreshold</c> của <c>TC2</c>;
/// <c>commit_share</c> → <c>ClaimDefinitions.Tolerance</c> của <c>C4</c> / <c>R2-05</c>.
/// Đọc lại từ khung là cách duy nhất để cảnh báo và phán định của hội đồng nói cùng một con số.
/// </description>
/// </item>
/// <item>
/// <term><c>SystemSettings</c></term>
/// <description>
/// Quy tắc <i>"commit dồn vào một người"</i> KHÔNG có nhận định nào định nghĩa ngưỡng — nó là một
/// dấu hiệu để GVHD hỏi, không phải một điều kiện đạt. Nên nó sống ở <c>SystemSettings</c>, đúng
/// theo quy ước config-as-data của SRS §5.2.
/// </description>
/// </item>
/// </list>
/// <para>
/// <b>Không có ngưỡng thì KHÔNG cảnh báo</b>, chứ không đoán một con số. Một cảnh báo dựa trên
/// ngưỡng bịa ra tệ hơn không có cảnh báo: nhóm sẽ sửa theo một mức mà hội đồng không dùng.
/// </para>
/// </remarks>
public sealed class EarlyWarningThresholds(IApplicationDbContext db)
{
    /// <summary>
    /// Khoá <c>SystemSettings</c> của ngưỡng <i>"commit dồn vào một người"</i>, theo phần trăm.
    /// </summary>
    /// <remarks>
    /// Khai ở đây chứ không ở <see cref="SystemSettingKeys"/> vì nó là khoá RIÊNG của ANL và chỉ
    /// service này đọc; <see cref="SystemSettingKeys"/> giữ các khoá dùng chung nhiều module.
    /// Khi FR-USR-02 (quản lý cấu hình) lên, khoá này xuất hiện ở đó mà không phải đổi tên.
    /// </remarks>
    public const string MaxCommitSharePercentKey = "anl.warning.max_commit_share_percent";

    /// <summary>Ngưỡng của bốn quy tắc, tra từ khung của mốc và từ <c>SystemSettings</c>.</summary>
    /// <param name="roundId">Mốc cần cảnh báo.</param>
    /// <param name="cancellationToken">Token huỷ.</param>
    public async Task<EarlyWarningThresholdSet> ResolveAsync(
        int roundId,
        CancellationToken cancellationToken)
    {
        var round = await db.AssessmentRounds
            .AsNoTracking()
            .Where(r => r.Id == roundId)
            .Select(r => new { r.FrameworkId, FrameworkCode = r.Framework == null ? null : r.Framework.Code })
            .FirstOrDefaultAsync(cancellationToken);

        var maxShare = await ReadSettingAsync(MaxCommitSharePercentKey, cancellationToken);

        if (round?.FrameworkId is null)
        {
            // Mốc chưa gắn khung: ba ngưỡng từ khung không tra được, nhưng ngưỡng từ
            // SystemSettings vẫn dùng được — cảnh báo nào tính được thì vẫn tính.
            return new EarlyWarningThresholdSet(null, null, null, maxShare, round?.FrameworkCode);
        }

        var claims = await db.ClaimDefinitions
            .AsNoTracking()
            .Where(c => c.FrameworkId == round.FrameworkId)
            .Select(c => new
            {
                c.Threshold,
                c.Tolerance,
                CheckKeys = c.Sources
                    .Where(s => s.CheckKey != null)
                    .Select(s => new { s.CheckKey, s.PassThreshold })
                    .ToList(),
            })
            .ToListAsync(cancellationToken);

        decimal? mediumUseCases = null;
        decimal? weekConcentration = null;
        decimal? shareTolerance = null;

        foreach (var claim in claims)
        {
            foreach (var source in claim.CheckKeys)
            {
                switch (source.CheckKey)
                {
                    // B2 · ngưỡng ở CHÍNH nhận định (`Threshold` = số use case tối thiểu), không ở
                    // nguồn: nguồn chỉ nói phép tính nào sinh ra con số.
                    case FrameworkCheckKeys.UseCaseMediumCompletedCount:
                        mediumUseCases ??= claim.Threshold;
                        break;

                    // TC2 · ngưỡng ở NGUỒN (`PassThreshold`): một nhận định mức (`Level`) không có
                    // `Threshold` riêng, mức đạt của từng nguồn dẫn xuất mới có.
                    case FrameworkCheckKeys.MetricCommitWeekConcentration:
                        weekConcentration ??= source.PassThreshold;
                        break;

                    // C4, R2-05 · dung sai của nhận định là mức lệch cho phép giữa khai và thật.
                    case FrameworkCheckKeys.MetricCommitShare:
                        if (shareTolerance is null && claim.Tolerance > 0) shareTolerance = claim.Tolerance;
                        break;
                }
            }
        }

        return new EarlyWarningThresholdSet(
            mediumUseCases,
            weekConcentration,
            shareTolerance,
            maxShare,
            round.FrameworkCode);
    }

    /// <summary>
    /// Đọc một ngưỡng dạng số từ <c>SystemSettings</c>.
    /// </summary>
    /// <remarks>
    /// Khoá thiếu hoặc giá trị không phải số đều trả <c>null</c> — và <c>null</c> nghĩa là KHÔNG
    /// cảnh báo, không phải cảnh báo với một mặc định ẩn. <see cref="CultureInfo.InvariantCulture"/>
    /// là bắt buộc: giá trị trong database viết bằng dấu chấm thập phân, và locale của server
    /// không được quyết định cách đọc nó.
    /// </remarks>
    private async Task<decimal?> ReadSettingAsync(string key, CancellationToken cancellationToken)
    {
        var raw = await db.SystemSettings
            .AsNoTracking()
            .Where(s => s.Key == key)
            .Select(s => s.Value)
            .FirstOrDefaultAsync(cancellationToken);

        return decimal.TryParse(raw, NumberStyles.Number, CultureInfo.InvariantCulture, out var value)
            ? value
            : null;
    }
}

/// <summary>
/// Ngưỡng của bốn quy tắc cảnh báo sớm. <c>null</c> = chưa cấu hình, nên quy tắc đó KHÔNG chạy.
/// </summary>
/// <param name="MediumUseCaseCount">Số use case cỡ trung tối thiểu — <c>B2</c>.</param>
/// <param name="WeekConcentrationPercent">Mức dồn cuối kỳ tối đa — <c>TC2</c>.</param>
/// <param name="DeclaredShareTolerancePercent">Dung sai giữa tỉ lệ khai và thật — <c>C4</c>, <c>R2-05</c>.</param>
/// <param name="MaxCommitSharePercent">Tỉ lệ commit tối đa của một người trước khi cảnh báo.</param>
/// <param name="FrameworkCode">Khung đã dùng để tra; <c>null</c> khi mốc chưa gắn khung.</param>
public sealed record EarlyWarningThresholdSet(
    decimal? MediumUseCaseCount,
    decimal? WeekConcentrationPercent,
    decimal? DeclaredShareTolerancePercent,
    decimal? MaxCommitSharePercent,
    string? FrameworkCode);
