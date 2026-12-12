using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Common.Errors;
using TriAssess.Application.Users.Common;
using TriAssess.Application.Users.Queries;
using TriAssess.Domain.SystemConfig;

namespace TriAssess.Application.Users.Commands;

/// <summary>
/// FR-USR-02 · Sửa giá trị của một khoá cấu hình — <c>docs/api/usr.md</c>.
/// </summary>
/// <remarks>
/// <para>
/// <b>Chỉ SỬA, không tạo và không xoá.</b> Danh mục khoá là đóng
/// (<see cref="SystemSettingCatalog"/>), nên endpoint này <i>upsert</i> theo khoá có trong danh
/// mục: khoá chưa có dòng trong bảng thì dòng được tạo ở lần sửa đầu tiên. Không có đường tạo khoá
/// mới qua API, vì một khoá gõ sai sẽ sống mãi trong bảng mà không code nào đọc nó.
/// </para>
/// <para>
/// <b>Không khoá nào ở đây là secret</b> (NFR-08). Nếu một yêu cầu cần lưu khoá API hay connection
/// string thì câu trả lời là <c>appsettings</c> và kho bí mật của môi trường, không phải thêm một
/// dòng vào bảng này.
/// </para>
/// </remarks>
/// <param name="Key">Khoá cần sửa; phải có trong danh mục.</param>
/// <param name="Value">Giá trị mới; được kiểm và chuẩn hoá theo dạng của khoá.</param>
public sealed record UpdateSystemSettingCommand(string Key, string? Value)
    : IRequest<SystemSettingDto>;

/// <summary>FR-USR-02 · Kiểm hình dạng đầu vào.</summary>
/// <remarks>
/// Validator chỉ kiểm HÌNH DẠNG (CLAUDE.md §2.1). Việc giá trị có đúng dạng của khoá hay không
/// cần biết dạng đó là gì, nên nó nằm ở <see cref="SystemSettingCatalog.Normalise"/> — nơi cũng
/// chuẩn hoá giá trị trước khi lưu.
/// </remarks>
public sealed class UpdateSystemSettingCommandValidator : AbstractValidator<UpdateSystemSettingCommand>
{
    public UpdateSystemSettingCommandValidator()
    {
        RuleFor(x => x.Key).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Value).MaximumLength(1000);
    }
}

/// <summary>FR-USR-02 · Upsert một dòng <c>SystemSettings</c> sau khi chuẩn hoá giá trị.</summary>
/// <remarks>
/// <para>Quy tắc: NFR-08 · NFR-13 (mọi thay đổi vào <c>AuditLogs</c> qua EF interceptor).
/// Lỗi: SETTING_NOT_FOUND · SETTING_VALUE_INVALID · VALIDATION_FAILED · FORBIDDEN_ROLE.</para>
/// <para>
/// Ghi qua <c>SaveChangesAsync</c> chứ KHÔNG <c>ExecuteUpdate</c>: interceptor audit chạy ở
/// <c>SaveChanges</c>, nên một đường ghi đi vòng qua nó sẽ để thay đổi cấu hình hệ thống không có
/// dấu vết nào (NFR-13 — đúng cái mà <c>CLAUDE.md</c> §0.1 gọi là "dấu hiệu đã làm sai").
/// </para>
/// </remarks>
public sealed class UpdateSystemSettingCommandHandler(
    IApplicationDbContext db,
    ICurrentUser currentUser)
    : IRequestHandler<UpdateSystemSettingCommand, SystemSettingDto>
{
    public async Task<SystemSettingDto> Handle(
        UpdateSystemSettingCommand request,
        CancellationToken cancellationToken)
    {
        var descriptor = SystemSettingCatalog.Find(request.Key)
            ?? throw UserErrors.SettingNotFound(request.Key);

        var value = SystemSettingCatalog.Normalise(descriptor, request.Value);

        var row = await db.SystemSettings
            .FirstOrDefaultAsync(s => s.Key == descriptor.Key, cancellationToken);

        if (row is null)
        {
            row = new SystemSetting
            {
                Key = descriptor.Key,
                Value = value,
                Description = descriptor.Description,
                IsRequired = descriptor.IsRequired,
            };

            db.SystemSettings.Add(row);
        }
        else
        {
            row.Value = value;

            // Mô tả và cờ bắt buộc đi theo DANH MỤC, không theo dòng đã lưu: đổi mô tả trong code
            // thì dòng cũ phải theo, nếu không người vận hành đọc một mô tả đã lỗi thời.
            row.Description = descriptor.Description;
            row.IsRequired = descriptor.IsRequired;
        }

        row.UpdatedByUserId = currentUser.RequireUserId();

        await db.SaveChangesAsync(cancellationToken);

        return new SystemSettingDto
        {
            Key = row.Key,
            Value = row.Value,
            ValueType = descriptor.ValueType,
            Description = descriptor.Description,
            IsRequired = descriptor.IsRequired,
            IsStored = true,
            UpdatedByUserId = row.UpdatedByUserId,
            UpdatedAt = row.UpdatedAt,
        };
    }
}
