using System.Text.Json;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Common.Errors;
using TriAssess.Application.PermissionReports.Common;
using TriAssess.Domain.Identity;
using TriAssess.Domain.SystemConfig;

namespace TriAssess.Application.PermissionReports.Commands;

/// <summary>
/// FR-USR-06 · Admin yêu cầu xuất báo cáo phân quyền ra Excel hoặc CSV. Trả <c>202 Accepted</c>;
/// client poll <c>GET /reports/permission/{id}</c> tới khi <c>Succeeded</c> rồi tải file.
/// </summary>
/// <param name="Format"><c>Xlsx</c> hoặc <c>Csv</c>.</param>
public sealed record StartPermissionReportExportCommand(
    int? TermId,
    int? RoundId,
    int? TeamId,
    string? Role,
    string Format) : IRequest<GeneratedReportDto>;

internal sealed class StartPermissionReportExportCommandValidator : AbstractValidator<StartPermissionReportExportCommand>
{
    public StartPermissionReportExportCommandValidator()
    {
        RuleFor(x => x.Format)
            .Must(f => PermissionReportFormats.All.Contains(f))
            .WithMessage($"`format` phải là một trong: {string.Join(", ", PermissionReportFormats.All)}.");

        RuleFor(x => x.Role)
            .Must(r => r is null || RoleNames.ById.Values.Contains(r))
            .WithMessage($"`role` phải là một trong: {string.Join(", ", RoleNames.ById.Values)}.");

        RuleFor(x => x.TermId).GreaterThan(0).When(x => x.TermId is not null).WithMessage("`termId` không hợp lệ.");
        RuleFor(x => x.RoundId).GreaterThan(0).When(x => x.RoundId is not null).WithMessage("`roundId` không hợp lệ.");
        RuleFor(x => x.TeamId).GreaterThan(0).When(x => x.TeamId is not null).WithMessage("`teamId` không hợp lệ.");
    }
}

/// <summary>
/// FR-USR-06 · Kiểm phạm vi lọc có tồn tại, tạo dòng <c>GeneratedReports</c> ở <c>Queued</c> rồi đẩy
/// việc dựng file vào hàng đợi nền.
/// </summary>
/// <remarks>
/// <para>
/// Chỉ <c>Admin</c> (lớp 1 ở controller). Không có lớp 2 của NFR-05: báo cáo phân quyền là dữ liệu
/// toàn hệ thống, Admin không được phân công theo nhóm hay mốc.
/// </para>
/// <para>
/// Dòng được lưu TRƯỚC khi xếp hàng — cùng lý do với import (FR-ACD-02): việc nền đọc dòng theo id.
/// </para>
/// <para>Lỗi: VALIDATION_FAILED · NOT_FOUND · FORBIDDEN_ROLE.</para>
/// </remarks>
public sealed class StartPermissionReportExportCommandHandler(
    IApplicationDbContext db,
    PermissionReportBuilder builder,
    IBackgroundJobQueue jobQueue,
    ICurrentUser currentUser,
    IDateTimeProvider clock)
    : IRequestHandler<StartPermissionReportExportCommand, GeneratedReportDto>
{
    public async Task<GeneratedReportDto> Handle(
        StartPermissionReportExportCommand request, CancellationToken cancellationToken)
    {
        var parameters = new PermissionReportParameters(
            request.TermId, request.RoundId, request.TeamId, request.Role, request.Format);

        await builder.EnsureScopeExistsAsync(parameters.ToFilter(), cancellationToken);

        var report = new GeneratedReport
        {
            ReportType = GeneratedReportTypes.PermissionReport,
            Status = GeneratedReportStatuses.Queued,
            Parameters = parameters.ToJson(),
            TeamId = request.TeamId,
            RoundId = request.RoundId,
            GeneratedByUserId = currentUser.RequireUserId(),
            CreatedAt = clock.UtcNow,
        };

        db.GeneratedReports.Add(report);
        await db.SaveChangesAsync(cancellationToken);

        var reportId = report.Id;

        await jobQueue.EnqueueAsync(
            $"permission-report-{reportId}",
            (services, ct) => services.GetRequiredService<PermissionReportExportProcessor>().ProcessAsync(reportId, ct));

        return GeneratedReportMapping.ToDto(report, parameters, currentUser.Email);
    }
}

/// <summary>
/// FR-USR-06 · Admin tải file của một lần xuất đã <c>Succeeded</c>. Là COMMAND chứ không phải query
/// vì mỗi lần tải ghi một dòng <c>AuditLogs</c> với <c>Action = Export</c>.
/// </summary>
public sealed record DownloadPermissionReportCommand(int GeneratedReportId) : IRequest<GeneratedReportFile>;

/// <summary>File của một lần xuất, sẵn sàng trả qua HTTP. Người gọi dispose <paramref name="Content"/>.</summary>
public sealed record GeneratedReportFile(Stream Content, string FileName, string ContentType);

/// <summary>
/// FR-USR-06 · Kiểm trạng thái, ghi <c>AuditLogs</c> (<c>Export</c>) rồi mở file từ kho.
/// </summary>
/// <remarks>
/// <para>
/// Ghi audit TRƯỚC khi mở file: dữ liệu phân quyền rời hệ thống ở lần tải, nên một lần tải không có
/// dấu vết là thứ không được phép xảy ra (FR-USR-06: "mọi lần xuất ghi AuditLogs"). Ngược lại, một
/// dòng audit thừa khi mở file hỏng chỉ là ghi nhận một lần thử.
/// </para>
/// <para>Lỗi: REPORT_NOT_READY · REPORT_FAILED · NOT_FOUND · FORBIDDEN_ROLE.</para>
/// </remarks>
public sealed class DownloadPermissionReportCommandHandler(
    IApplicationDbContext db,
    IGeneratedReportStore store,
    ICurrentUser currentUser,
    IDateTimeProvider clock)
    : IRequestHandler<DownloadPermissionReportCommand, GeneratedReportFile>
{
    public async Task<GeneratedReportFile> Handle(
        DownloadPermissionReportCommand request, CancellationToken cancellationToken)
    {
        var report = await db.GeneratedReports
            .FirstOrDefaultAsync(
                r => r.Id == request.GeneratedReportId && r.ReportType == GeneratedReportTypes.PermissionReport,
                cancellationToken)
            ?? throw new NotFoundException("báo cáo phân quyền", request.GeneratedReportId);

        if (report.Status == GeneratedReportStatuses.Failed) throw UserErrors.ReportFailed();
        if (report.Status != GeneratedReportStatuses.Succeeded) throw UserErrors.ReportNotReady(report.Status);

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

        return new GeneratedReportFile(content, report.FileName!, GeneratedReportMapping.ContentTypeOf(report.FileName!));
    }
}
