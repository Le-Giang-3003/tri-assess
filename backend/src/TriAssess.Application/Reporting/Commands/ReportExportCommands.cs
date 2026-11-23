using System.Text.Json;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Common.Errors;
using TriAssess.Application.Reporting.Common;
using TriAssess.Domain.Identity;
using TriAssess.Domain.SystemConfig;

namespace TriAssess.Application.Reporting.Commands;

/// <summary>
/// FR-RPT-02 · PM yêu cầu xuất bản tổng hợp một mốc. Trả <c>202 Accepted</c>; client poll
/// <c>GET /reports/round-summary/{id}</c> tới khi <c>Succeeded</c> rồi tải file.
/// </summary>
public sealed record StartRoundSummaryExportCommand(int RoundId, string Format)
    : IRequest<ReportJobDto>;

internal sealed class StartRoundSummaryExportCommandValidator
    : AbstractValidator<StartRoundSummaryExportCommand>
{
    public StartRoundSummaryExportCommandValidator()
    {
        RuleFor(x => x.RoundId).GreaterThan(0).WithMessage("`roundId` không hợp lệ.");
        RuleFor(x => x.Format)
            .Must(ReportExportFormats.IsValid)
            .WithMessage($"`format` phải là một trong: {string.Join(", ", ReportExportFormats.All)}.");
    }
}

/// <summary>
/// FR-RPT-02 · Kiểm mốc tồn tại, tạo dòng <c>GeneratedReports</c> ở <c>Queued</c> rồi đẩy việc dựng
/// file vào hàng đợi nền.
/// </summary>
/// <remarks>
/// <para>
/// Chỉ <c>ProgramManager</c> (lớp 1 ở controller). Không có lớp 2 của <c>NFR-05</c>: bản tổng hợp là
/// cái nhìn toàn mốc, PM không được phân công theo nhóm — cùng lý do với <c>FR-RPT-01</c>.
/// </para>
/// <para>
/// Dòng được lưu TRƯỚC khi xếp hàng, cùng lý do với <c>FR-USR-06</c>: việc nền đọc dòng theo id, nên
/// id phải tồn tại trước khi việc được đẩy đi.
/// </para>
/// <para>Lỗi: VALIDATION_FAILED · NOT_FOUND · FORBIDDEN_ROLE.</para>
/// </remarks>
public sealed class StartRoundSummaryExportCommandHandler(
    IApplicationDbContext db,
    RoundSummaryBuilder builder,
    IBackgroundJobQueue jobQueue,
    ICurrentUser currentUser,
    IDateTimeProvider clock)
    : IRequestHandler<StartRoundSummaryExportCommand, ReportJobDto>
{
    public async Task<ReportJobDto> Handle(
        StartRoundSummaryExportCommand request, CancellationToken cancellationToken)
    {
        await builder.EnsureRoundExistsAsync(request.RoundId, cancellationToken);

        var parameters = new RoundSummaryParameters(request.RoundId, request.Format);

        var report = new GeneratedReport
        {
            ReportType = GeneratedReportTypes.RoundSummary,
            Status = GeneratedReportStatuses.Queued,
            Parameters = parameters.ToJson(),
            RoundId = request.RoundId,
            GeneratedByUserId = currentUser.RequireUserId(),
            CreatedAt = clock.UtcNow,
        };

        db.GeneratedReports.Add(report);
        await db.SaveChangesAsync(cancellationToken);

        var reportId = report.Id;

        await jobQueue.EnqueueAsync(
            $"round-summary-{reportId}",
            (services, ct) => services
                .GetRequiredService<RoundSummaryExportProcessor>()
                .ProcessAsync(reportId, ct));

        return ReportJobMapping.ToDto(report, request.Format);
    }
}

/// <summary>
/// FR-RPT-05 · PM yêu cầu xuất bộ dữ liệu nghiên cứu đã ẩn danh.
/// </summary>
public sealed record StartResearchDatasetExportCommand(int? TermId, int? RoundId, string Format)
    : IRequest<ReportJobDto>;

internal sealed class StartResearchDatasetExportCommandValidator
    : AbstractValidator<StartResearchDatasetExportCommand>
{
    public StartResearchDatasetExportCommandValidator()
    {
        RuleFor(x => x.Format)
            .Must(ReportExportFormats.IsValid)
            .WithMessage($"`format` phải là một trong: {string.Join(", ", ReportExportFormats.All)}.");

        RuleFor(x => x.TermId).GreaterThan(0).When(x => x.TermId is not null)
            .WithMessage("`termId` không hợp lệ.");
        RuleFor(x => x.RoundId).GreaterThan(0).When(x => x.RoundId is not null)
            .WithMessage("`roundId` không hợp lệ.");
    }
}

/// <summary>
/// FR-RPT-05 · Kiểm phạm vi tồn tại rồi xếp việc dựng bộ dữ liệu.
/// </summary>
/// <remarks>
/// <para>
/// Chỉ <c>ProgramManager</c>. <b>Việc lọc theo đồng ý nghiên cứu KHÔNG làm ở đây</b> mà ở
/// <c>ResearchDatasetBuilder</c> — nó phải chạy trên dữ liệu lúc DỰNG file, không lúc nhận yêu cầu:
/// một người rút đồng ý giữa hai thời điểm đó thì dòng của họ phải bị bỏ.
/// </para>
/// <para>Lỗi: VALIDATION_FAILED · NOT_FOUND · FORBIDDEN_ROLE.</para>
/// </remarks>
public sealed class StartResearchDatasetExportCommandHandler(
    IApplicationDbContext db,
    ResearchDatasetBuilder builder,
    IBackgroundJobQueue jobQueue,
    ICurrentUser currentUser,
    IDateTimeProvider clock)
    : IRequestHandler<StartResearchDatasetExportCommand, ReportJobDto>
{
    public async Task<ReportJobDto> Handle(
        StartResearchDatasetExportCommand request, CancellationToken cancellationToken)
    {
        var parameters = new ResearchDatasetParameters(request.TermId, request.RoundId, request.Format);

        await builder.EnsureScopeExistsAsync(parameters, cancellationToken);

        var report = new GeneratedReport
        {
            ReportType = GeneratedReportTypes.ResearchDataset,
            Status = GeneratedReportStatuses.Queued,
            Parameters = parameters.ToJson(),
            RoundId = request.RoundId,
            GeneratedByUserId = currentUser.RequireUserId(),
            CreatedAt = clock.UtcNow,
        };

        db.GeneratedReports.Add(report);
        await db.SaveChangesAsync(cancellationToken);

        var reportId = report.Id;

        await jobQueue.EnqueueAsync(
            $"research-dataset-{reportId}",
            (services, ct) => services
                .GetRequiredService<ResearchDatasetExportProcessor>()
                .ProcessAsync(reportId, ct));

        return ReportJobMapping.ToDto(report, request.Format);
    }
}

/// <summary>
/// FR-RPT-02, FR-RPT-05 · PM tải file của một lần xuất đã <c>Succeeded</c>.
/// </summary>
/// <remarks>
/// Là COMMAND chứ không query vì mỗi lần tải ghi một dòng <c>AuditLogs</c> với <c>Action = Export</c>.
/// </remarks>
/// <param name="ReportType">
/// Loại báo cáo mà endpoint gọi tới. Có mặt trong lệnh để một id của lần xuất này KHÔNG tải được qua
/// endpoint của lần xuất kia — nếu không, <c>GET /reports/round-summary/{id}/file</c> sẽ phát được bộ
/// dữ liệu nghiên cứu, và hai thứ đó có mức nhạy cảm khác nhau.
/// </param>
public sealed record DownloadReportCommand(int GeneratedReportId, string ReportType)
    : IRequest<ReportFileResult>;

/// <summary>File của một lần xuất, sẵn sàng trả qua HTTP. Người gọi dispose <paramref name="Content"/>.</summary>
public sealed record ReportFileResult(Stream Content, string FileName, string ContentType);

/// <summary>
/// FR-RPT-02, FR-RPT-05 · Kiểm trạng thái, ghi <c>AuditLogs</c> rồi mở file từ kho.
/// </summary>
/// <remarks>
/// <para>
/// Ghi audit TRƯỚC khi mở file, cùng lý do với <c>FR-USR-06</c>: dữ liệu rời hệ thống ở lần tải, nên
/// một lần tải không có dấu vết là thứ không được phép xảy ra (<c>NFR-13</c>). Với <c>FR-RPT-05</c>
/// điều này còn quan trọng hơn: đó là dữ liệu của người đã đồng ý cho nghiên cứu, và họ có quyền
/// biết nó đã được xuất bao nhiêu lần.
/// </para>
/// <para>Lỗi: REPORT_NOT_READY · REPORT_FAILED · NOT_FOUND · FORBIDDEN_ROLE.</para>
/// </remarks>
public sealed class DownloadReportCommandHandler(
    IApplicationDbContext db,
    IGeneratedReportStore store,
    ICurrentUser currentUser,
    IDateTimeProvider clock)
    : IRequestHandler<DownloadReportCommand, ReportFileResult>
{
    public async Task<ReportFileResult> Handle(
        DownloadReportCommand request, CancellationToken cancellationToken)
    {
        var report = await db.GeneratedReports
            .FirstOrDefaultAsync(
                r => r.Id == request.GeneratedReportId && r.ReportType == request.ReportType,
                cancellationToken)
            ?? throw new NotFoundException("lần xuất báo cáo", request.GeneratedReportId);

        if (report.Status == GeneratedReportStatuses.Failed) throw UserErrors.ReportFailed();
        if (report.Status != GeneratedReportStatuses.Succeeded)
            throw UserErrors.ReportNotReady(report.Status);

        db.AuditLogs.Add(new AuditLog
        {
            UserId = currentUser.UserId,
            Action = AuditActions.Export,
            EntityType = nameof(GeneratedReport),
            EntityId = report.Id.ToString(),
            NewValues = JsonSerializer.Serialize(new
            {
                reportType = report.ReportType,
                fileName = report.FileName,
                parameters = report.Parameters,
            }),
            IpAddress = currentUser.IpAddress,
            CreatedAt = clock.UtcNow,
        });

        await db.SaveChangesAsync(cancellationToken);

        var content = await store.OpenAsync(report.StorageKey!, cancellationToken);

        return new ReportFileResult(
            content, report.FileName!, ReportJobMapping.ContentTypeOf(report.FileName!));
    }
}
