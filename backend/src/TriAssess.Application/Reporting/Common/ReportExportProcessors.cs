using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Domain.SystemConfig;

namespace TriAssess.Application.Reporting.Common;

/// <summary>
/// FR-RPT-02 · Việc nền dựng file tổng hợp mốc: <c>Queued</c> → <c>Running</c> → <c>Succeeded</c>
/// (hoặc <c>Failed</c>).
/// </summary>
/// <remarks>
/// <para>
/// Bất đồng bộ cùng lý do với <c>PermissionReportExportProcessor</c>: một mốc có hàng chục nhóm và
/// mỗi nhóm có nhiều mục cần xử lý, nên dựng cả file xlsx trong một request sẽ vượt trần p95 2 s của
/// <c>NFR-01</c>. Report 4 §2.4 xếp <c>FR-USR-06</c>, <c>FR-RPT-02</c> và <c>FR-RPT-05</c> cùng là ba
/// lần xuất cần trạng thái job.
/// </para>
/// <para>
/// <b>Không ném exception ra ngoài</b>: việc nền không có ai bắt lỗi, nên hỏng hóc được ghi vào chính
/// dòng báo cáo ở <c>Failed</c> để PM biết phải xuất lại.
/// </para>
/// <para>
/// ACID tradeoff: file ra kho TRƯỚC khi dòng chuyển <c>Succeeded</c>, ngoài transaction — lần lưu
/// cuối hỏng sẽ để lại một file mồ côi. Chấp nhận được: file không được trỏ tới thì không ai tải
/// được, và dòng về <c>Failed</c>.
/// </para>
/// </remarks>
public sealed class RoundSummaryExportProcessor(
    IApplicationDbContext db,
    RoundSummaryBuilder builder,
    IRoundSummaryExporter exporter,
    IGeneratedReportStore store,
    IDateTimeProvider clock,
    ILogger<RoundSummaryExportProcessor> logger)
{
    public async Task ProcessAsync(int generatedReportId, CancellationToken cancellationToken)
    {
        await ReportJobRunner.RunAsync(
            db,
            store,
            clock,
            logger,
            generatedReportId,
            async (report, ct) =>
            {
                var parameters = RoundSummaryParameters.FromJson(report.Parameters!);
                var content = await builder.BuildAsync(parameters.RoundId, clock.UtcNow, ct);

                return exporter.Export(content, parameters.Format);
            },
            cancellationToken);
    }
}

/// <summary>
/// FR-RPT-05 · Việc nền dựng bộ dữ liệu nghiên cứu đã ẩn danh.
/// </summary>
/// <remarks>
/// <para>
/// Bất đồng bộ là BẮT BUỘC ở đây, không chỉ để nhanh: bộ dữ liệu quét mọi nhận định của phạm vi
/// lọc, nạp mọi quan sát và mọi bản xác nhận đồng ý để tính phép AND của <c>FR-RPT-05</c>. Một kỳ
/// đầy đủ là hàng chục nghìn dòng — không có cách nào làm trong một request.
/// </para>
/// <para>
/// <b><c>GeneratedReports.Id</c> làm hạt giống bút danh.</b> Nó khác nhau giữa các lần xuất, nên hai
/// lần xuất không ghép lại được với nhau — tính chất mà <c>ResearchPseudonymMap</c> cần để
/// <i>"raw sequential identifiers are not exported"</i> có nghĩa thật. Nó cũng ổn định cho MỘT lần
/// xuất, nên nếu job chạy lại sau khi khởi động lại thì file dựng ra vẫn như cũ.
/// </para>
/// </remarks>
public sealed class ResearchDatasetExportProcessor(
    IApplicationDbContext db,
    ResearchDatasetBuilder builder,
    IResearchDatasetExporter exporter,
    IGeneratedReportStore store,
    IDateTimeProvider clock,
    ILogger<ResearchDatasetExportProcessor> logger)
{
    public async Task ProcessAsync(int generatedReportId, CancellationToken cancellationToken)
    {
        await ReportJobRunner.RunAsync(
            db,
            store,
            clock,
            logger,
            generatedReportId,
            async (report, ct) =>
            {
                var parameters = ResearchDatasetParameters.FromJson(report.Parameters!);
                var content = await builder.BuildAsync(parameters, clock.UtcNow, report.Id, ct);

                return exporter.Export(content, parameters.Format);
            },
            cancellationToken);
    }
}

/// <summary>
/// Vòng đời chung của một job xuất file: nhận việc, dựng file, lưu, đổi trạng thái.
/// </summary>
/// <remarks>
/// <para>
/// Tách ra vì hai processor của RPT khác nhau ĐÚNG một chỗ — hàm dựng file — còn lại giống nhau từng
/// bước: kiểm idempotent, <c>Running</c>, lưu kho, <c>Succeeded</c>, bắt lỗi về <c>Failed</c>. Viết
/// hai lần là hai cơ hội để một bên quên <c>ChangeTracker.Clear()</c> ở nhánh lỗi (bẫy #6 của §4.2),
/// và một bên đó sẽ ghi dòng audit sai mà không ai thấy.
/// </para>
/// <para>
/// <c>static</c> chứ không phải service: nó không giữ trạng thái nào, và nhận mọi thứ qua tham số.
/// </para>
/// </remarks>
internal static class ReportJobRunner
{
    public static async Task RunAsync(
        IApplicationDbContext db,
        IGeneratedReportStore store,
        IDateTimeProvider clock,
        ILogger logger,
        int generatedReportId,
        Func<GeneratedReport, CancellationToken, Task<ExportedFile>> build,
        CancellationToken cancellationToken)
    {
        var report = await db.GeneratedReports
            .FirstOrDefaultAsync(r => r.Id == generatedReportId, cancellationToken);

        if (report is null || report.Status != GeneratedReportStatuses.Queued)
        {
            // Idempotent: hàng đợi chạy lại một việc đã nhận thì không dựng file lần hai.
            logger.LogInformation(
                "Bỏ qua lần xuất {GeneratedReportId}: không tồn tại hoặc không còn Queued.",
                generatedReportId);
            return;
        }

        try
        {
            report.Status = GeneratedReportStatuses.Running;
            await db.SaveChangesAsync(cancellationToken);

            var file = await build(report, cancellationToken);

            report.StorageKey = await store.SaveAsync(
                file.Content, Path.GetExtension(file.FileName), cancellationToken);
            report.FileName = file.FileName;
            report.Status = GeneratedReportStatuses.Succeeded;
            report.CompletedAt = clock.UtcNow;

            await db.SaveChangesAsync(cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogError(ex, "Lần xuất {GeneratedReportId} lỗi.", generatedReportId);

            db.ChangeTracker.Clear();

            var failed = await db.GeneratedReports
                .FirstAsync(r => r.Id == generatedReportId, cancellationToken);

            failed.Status = GeneratedReportStatuses.Failed;
            failed.StorageKey = null;
            failed.FileName = null;
            failed.CompletedAt = clock.UtcNow;

            // Chỉ PM đọc được dòng này; thông điệp là thứ họ cần để biết vì sao phải xuất lại.
            failed.ErrorMessage = ex.Message;

            await db.SaveChangesAsync(cancellationToken);
        }
    }
}
