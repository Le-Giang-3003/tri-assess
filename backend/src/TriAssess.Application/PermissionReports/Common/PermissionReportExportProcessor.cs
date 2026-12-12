using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Domain.SystemConfig;

namespace TriAssess.Application.PermissionReports.Common;

/// <summary>
/// Tham số của một lần xuất, lưu ở <c>GeneratedReports.Parameters</c> — đủ để job dựng lại đúng
/// báo cáo, và để người đọc file biết nó nói về phạm vi nào.
/// </summary>
public sealed record PermissionReportParameters(int? TermId, int? RoundId, int? TeamId, string? Role, string Format)
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public PermissionReportFilter ToFilter() => new(TermId, RoundId, TeamId, Role);

    public string ToJson() => JsonSerializer.Serialize(this, Json);

    public static PermissionReportParameters FromJson(string json) =>
        JsonSerializer.Deserialize<PermissionReportParameters>(json, Json)
        ?? throw new InvalidOperationException("GeneratedReports.Parameters rỗng.");
}

/// <summary>
/// FR-USR-06 · Việc nền dựng file báo cáo phân quyền: <c>Queued</c> → <c>Running</c> →
/// <c>Succeeded</c> (hoặc <c>Failed</c>).
/// </summary>
/// <remarks>
/// <para>
/// Bất đồng bộ vì báo cáo toàn hệ thống có một dòng cho mỗi role và mỗi phân công của mọi tài khoản
/// — vượt trần p95 2 s của NFR-01 khi dựng cả file xlsx trong một request. Report 4 §2 xếp nó cùng
/// FR-RPT-02, FR-RPT-05 là ba lần xuất cần trạng thái job.
/// </para>
/// <para>
/// <b>Không ném exception ra ngoài</b> — cùng lý do với <c>ScheduleRunProcessor</c>: việc nền không có
/// ai bắt lỗi, nên hỏng hóc được ghi vào chính dòng báo cáo ở <c>Failed</c>.
/// </para>
/// <para>
/// ACID tradeoff: file được ghi ra kho TRƯỚC khi dòng chuyển <c>Succeeded</c>, ngoài transaction — nếu
/// lần lưu cuối hỏng thì còn một file mồ côi trên đĩa. Chấp nhận được: file không được trỏ tới thì
/// không ai tải được, và dòng báo cáo về <c>Failed</c> để Admin xuất lại.
/// </para>
/// </remarks>
public sealed class PermissionReportExportProcessor(
    IApplicationDbContext db,
    PermissionReportBuilder builder,
    IPermissionReportExporter exporter,
    IGeneratedReportStore store,
    IDateTimeProvider clock,
    ILogger<PermissionReportExportProcessor> logger)
{
    public async Task ProcessAsync(int generatedReportId, CancellationToken cancellationToken)
    {
        var report = await db.GeneratedReports.FirstOrDefaultAsync(r => r.Id == generatedReportId, cancellationToken);

        if (report is null || report.Status != GeneratedReportStatuses.Queued)
        {
            // Idempotent: hàng đợi chạy lại một việc đã nhận thì không dựng file lần hai.
            logger.LogInformation(
                "Bỏ qua báo cáo {GeneratedReportId}: không tồn tại hoặc không còn Queued.", generatedReportId);
            return;
        }

        try
        {
            report.Status = GeneratedReportStatuses.Running;
            await db.SaveChangesAsync(cancellationToken);

            var parameters = PermissionReportParameters.FromJson(report.Parameters!);
            var content = await builder.BuildAsync(parameters.ToFilter(), clock.UtcNow, cancellationToken);
            var file = exporter.Export(content, parameters.Format);

            report.StorageKey = await store.SaveAsync(file.Content, Path.GetExtension(file.FileName), cancellationToken);
            report.FileName = file.FileName;
            report.Status = GeneratedReportStatuses.Succeeded;
            report.CompletedAt = clock.UtcNow;

            await db.SaveChangesAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Xuất báo cáo phân quyền {GeneratedReportId} lỗi.", generatedReportId);

            db.ChangeTracker.Clear();

            var failed = await db.GeneratedReports.FirstAsync(r => r.Id == generatedReportId, cancellationToken);
            failed.Status = GeneratedReportStatuses.Failed;
            failed.StorageKey = null;
            failed.FileName = null;
            failed.CompletedAt = clock.UtcNow;

            // Chỉ Admin đọc được dòng này; thông điệp là thứ họ cần để biết vì sao phải xuất lại.
            failed.ErrorMessage = ex.Message;

            await db.SaveChangesAsync(cancellationToken);
        }
    }
}
