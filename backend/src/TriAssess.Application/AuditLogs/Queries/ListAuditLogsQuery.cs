using System.Text.Json;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Common.Models;
using TriAssess.Application.Common.Options;
using TriAssess.Application.Users.Common;
using TriAssess.Domain.SystemConfig;

namespace TriAssess.Application.AuditLogs.Queries;

/// <summary>FR-USR-03 · Tra cứu audit log — api doc §4.1.7.</summary>
/// <param name="FromAt">Bắt buộc, UTC.</param>
/// <param name="ToAt">Bắt buộc, UTC; <c>&gt; FromAt</c>, cách không quá 31 ngày.</param>
/// <param name="EntityId">Cần <paramref name="EntityType"/>. Khoá kép nối bằng <c>|</c>.</param>
public sealed record ListAuditLogsQuery(
    DateTime? FromAt,
    DateTime? ToAt,
    int? UserId,
    string? EntityType,
    string? EntityId,
    string? Action,
    int Page = 1,
    int PageSize = Paging.DefaultPageSize)
    : IRequest<PagedResult<AuditLogItemDto>>;

/// <summary>Một dòng audit log — api doc §4.1.7.</summary>
public sealed record AuditLogItemDto
{
    public required long Id { get; init; }
    public required DateTime CreatedAt { get; init; }
    public required string Action { get; init; }
    public required string EntityType { get; init; }
    public required string EntityId { get; init; }

    /// <summary><c>null</c> = hệ thống, hoặc người chưa đăng nhập.</summary>
    public required UserReferenceDto? User { get; init; }

    public required string? IpAddress { get; init; }

    /// <summary>Object JSON cột → giá trị cũ; <c>null</c> ở <c>Create</c>.</summary>
    public required JsonElement? OldValues { get; init; }

    /// <summary>Object JSON cột → giá trị mới; <c>null</c> ở <c>Delete</c>.</summary>
    public required JsonElement? NewValues { get; init; }
}

public sealed class ListAuditLogsQueryValidator : AbstractValidator<ListAuditLogsQuery>
{
    private static readonly string[] Actions =
    [
        AuditActions.Create, AuditActions.Update, AuditActions.Delete,
        AuditActions.Login, AuditActions.Export, AuditActions.GitHubUsernameReleased,
    ];

    public ListAuditLogsQueryValidator(IOptions<AuditLogsOptions> options)
    {
        var maxRange = TimeSpan.FromDays(options.Value.MaxRangeDays);

        RuleFor(x => x.FromAt).NotNull().WithMessage("fromAt là bắt buộc.");
        RuleFor(x => x.ToAt).NotNull().WithMessage("toAt là bắt buộc.");

        RuleFor(x => x.ToAt)
            .Must((query, toAt) => toAt > query.FromAt)
            .When(x => x.FromAt.HasValue && x.ToAt.HasValue)
            .WithMessage("toAt phải sau fromAt.")
            .Must((query, toAt) => toAt - query.FromAt <= maxRange)
            .When(x => x.FromAt.HasValue && x.ToAt.HasValue)
            .WithMessage($"Khoảng thời gian tối đa {options.Value.MaxRangeDays} ngày.");

        RuleFor(x => x.EntityType)
            .NotEmpty().When(x => !string.IsNullOrEmpty(x.EntityId))
            .WithMessage("entityId cần đi kèm entityType.");

        RuleFor(x => x.EntityType).MaximumLength(100);
        RuleFor(x => x.EntityId).MaximumLength(AuditLog.EntityIdMaxLength);

        RuleFor(x => x.Action)
            .Must(a => a is null || Actions.Contains(a))
            .WithMessage($"action phải là một trong: {string.Join(", ", Actions)}.");

        RuleFor(x => x.Page).MustBeValidPage();
        RuleFor(x => x.PageSize).MustBeValidPageSize();
    }
}

/// <summary>
/// FR-USR-03 · Lọc audit log theo khoảng thời gian bắt buộc, người thực hiện, loại và id entity,
/// hành động; mới nhất trước.
/// </summary>
/// <remarks>
/// <para>
/// <c>OldValues</c>/<c>NewValues</c> được lưu dạng chuỗi JSON; trả về dạng object để frontend không
/// phải parse lại (SRS 1.2). Hash mật khẩu và token không có trong đó — bị loại từ lúc ghi.
/// </para>
/// <para>
/// <c>AuditLogs.UserId</c> cố ý không có FK (log sống độc lập với dữ liệu nó ghi lại), nên tên
/// người thực hiện lấy bằng một lần tra riêng sau khi đã có trang kết quả.
/// </para>
/// <para>Lỗi: VALIDATION_FAILED.</para>
/// </remarks>
public sealed class ListAuditLogsQueryHandler(IApplicationDbContext db)
    : IRequestHandler<ListAuditLogsQuery, PagedResult<AuditLogItemDto>>
{
    public async Task<PagedResult<AuditLogItemDto>> Handle(
        ListAuditLogsQuery request,
        CancellationToken cancellationToken)
    {
        var fromAt = request.FromAt!.Value;
        var toAt = request.ToAt!.Value;

        var logs = db.AuditLogs.AsNoTracking().Where(a => a.CreatedAt >= fromAt && a.CreatedAt < toAt);

        if (request.UserId is { } userId) logs = logs.Where(a => a.UserId == userId);
        if (!string.IsNullOrWhiteSpace(request.EntityType)) logs = logs.Where(a => a.EntityType == request.EntityType);
        if (!string.IsNullOrWhiteSpace(request.EntityId)) logs = logs.Where(a => a.EntityId == request.EntityId);
        if (request.Action is not null) logs = logs.Where(a => a.Action == request.Action);

        var page = await logs
            .OrderByDescending(a => a.CreatedAt)
            .ThenByDescending(a => a.Id)
            .ToPagedResultAsync(request.Page, request.PageSize, cancellationToken);

        var userIds = page.Items.Where(a => a.UserId.HasValue).Select(a => a.UserId!.Value).Distinct().ToList();
        var users = await db.Users
            .AsNoTracking()
            .Where(u => userIds.Contains(u.Id))
            .Select(u => new UserReferenceDto { Id = u.Id, Email = u.Email, FullName = u.FullName })
            .ToDictionaryAsync(u => u.Id, cancellationToken);

        return new PagedResult<AuditLogItemDto>
        {
            Items = page.Items.Select(a => new AuditLogItemDto
            {
                Id = a.Id,
                CreatedAt = a.CreatedAt,
                Action = a.Action,
                EntityType = a.EntityType,
                EntityId = a.EntityId,
                User = a.UserId is { } id && users.TryGetValue(id, out var user) ? user : null,
                IpAddress = a.IpAddress,
                OldValues = ParseJson(a.OldValues),
                NewValues = ParseJson(a.NewValues),
            }).ToList(),
            Page = page.Page,
            PageSize = page.PageSize,
            TotalItems = page.TotalItems,
            TotalPages = page.TotalPages,
        };
    }

    private static JsonElement? ParseJson(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return null;

        using var document = JsonDocument.Parse(json);
        return document.RootElement.Clone();
    }
}
