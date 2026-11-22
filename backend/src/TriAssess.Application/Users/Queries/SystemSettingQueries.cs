using MediatR;
using Microsoft.EntityFrameworkCore;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Common.Errors;
using TriAssess.Application.Users.Common;

namespace TriAssess.Application.Users.Queries;

/// <summary>Một khoá cấu hình nhìn từ phía client — <c>docs/api/usr.md</c>, FR-USR-02.</summary>
/// <remarks>
/// <see cref="Value"/> là giá trị ĐANG CÓ HIỆU LỰC: giá trị đã lưu nếu có, nếu không thì giá trị
/// mặc định của danh mục. Trả <c>null</c> cho khoá chưa ai sửa sẽ buộc frontend tự biết mặc định
/// là gì — và khi đó mặc định tồn tại ở hai chỗ.
/// </remarks>
public sealed class SystemSettingDto
{
    public string Key { get; init; } = null!;

    public string Value { get; init; } = null!;

    /// <summary><c>Boolean</c> · <c>Integer</c> · <c>String</c>.</summary>
    public string ValueType { get; init; } = null!;

    public string Description { get; init; } = null!;

    /// <summary>Khoá bắt buộc thì chỉ sửa được giá trị, không xoá được.</summary>
    public bool IsRequired { get; init; }

    /// <summary><c>false</c> khi khoá chưa ai sửa và đang dùng giá trị mặc định.</summary>
    public bool IsStored { get; init; }

    public int? UpdatedByUserId { get; init; }

    public DateTime? UpdatedAt { get; init; }
}

/// <summary>
/// FR-USR-02 · Mọi khoá cấu hình của hệ thống — <c>docs/api/usr.md</c>.
/// </summary>
/// <remarks>
/// Trả về theo DANH MỤC, không theo nội dung bảng: một khoá có trong danh mục mà chưa ai sửa vẫn
/// phải hiện ra, nếu không thì người vận hành không biết nó tồn tại. Ngược lại, một dòng còn sót
/// trong bảng mà không còn trong danh mục KHÔNG hiện ra — nó là rác của một phiên bản cũ.
/// </remarks>
public sealed record ListSystemSettingsQuery : IRequest<IReadOnlyList<SystemSettingDto>>;

/// <summary>FR-USR-02 · Ghép danh mục khoá với giá trị đã lưu.</summary>
/// <remarks>
/// <para>Quy tắc: NFR-08 (không khoá nào là secret).
/// Lỗi: FORBIDDEN_ROLE.</para>
/// </remarks>
public sealed class ListSystemSettingsQueryHandler(IApplicationDbContext db)
    : IRequestHandler<ListSystemSettingsQuery, IReadOnlyList<SystemSettingDto>>
{
    public async Task<IReadOnlyList<SystemSettingDto>> Handle(
        ListSystemSettingsQuery request,
        CancellationToken cancellationToken)
    {
        var stored = await db.SystemSettings.AsNoTracking().ToListAsync(cancellationToken);
        var storedByKey = stored.ToDictionary(s => s.Key, StringComparer.Ordinal);

        return SystemSettingCatalog.All
            .Select(descriptor =>
            {
                storedByKey.TryGetValue(descriptor.Key, out var row);

                return new SystemSettingDto
                {
                    Key = descriptor.Key,

                    // Khoá chưa ai sửa thì hiện giá trị mặc định của danh mục — xem ghi chú ở DTO.
                    Value = row?.Value ?? DefaultValueFor(descriptor),
                    ValueType = descriptor.ValueType,
                    Description = descriptor.Description,
                    IsRequired = descriptor.IsRequired,
                    IsStored = row is not null,
                    UpdatedByUserId = row?.UpdatedByUserId,
                    UpdatedAt = row?.UpdatedAt,
                };
            })
            .ToList();
    }

    /// <summary>Giá trị mặc định khi khoá chưa có dòng trong bảng.</summary>
    /// <remarks>
    /// Mặc định theo DẠNG chứ không theo từng khoá: seeder đã nạp giá trị thật cho các khoá bắt
    /// buộc (<c>DatabaseSeeder</c>), nên nhánh này chỉ chạy cho một khoá vừa được thêm vào danh
    /// mục mà chưa qua một lần seed.
    /// </remarks>
    internal static string DefaultValueFor(SystemSettingDescriptor descriptor) =>
        descriptor.ValueType switch
        {
            SystemSettingCatalog.BooleanType => "true",
            SystemSettingCatalog.IntegerType => "0",
            _ => string.Empty,
        };
}

/// <summary>
/// FR-USR-02 · Một khoá cấu hình theo tên — <c>docs/api/usr.md</c>.
/// </summary>
/// <param name="Key">Tên khoá.</param>
public sealed record GetSystemSettingQuery(string Key) : IRequest<SystemSettingDto>;

/// <summary>FR-USR-02 · Đọc một khoá; <c>404</c> nếu khoá không có trong danh mục.</summary>
/// <remarks>
/// <para>Lỗi: SETTING_NOT_FOUND · FORBIDDEN_ROLE.</para>
/// </remarks>
public sealed class GetSystemSettingQueryHandler(IApplicationDbContext db)
    : IRequestHandler<GetSystemSettingQuery, SystemSettingDto>
{
    public async Task<SystemSettingDto> Handle(
        GetSystemSettingQuery request,
        CancellationToken cancellationToken)
    {
        var descriptor = SystemSettingCatalog.Find(request.Key)
            ?? throw UserErrors.SettingNotFound(request.Key);

        var row = await db.SystemSettings
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.Key == descriptor.Key, cancellationToken);

        return new SystemSettingDto
        {
            Key = descriptor.Key,
            Value = row?.Value ?? ListSystemSettingsQueryHandler.DefaultValueFor(descriptor),
            ValueType = descriptor.ValueType,
            Description = descriptor.Description,
            IsRequired = descriptor.IsRequired,
            IsStored = row is not null,
            UpdatedByUserId = row?.UpdatedByUserId,
            UpdatedAt = row?.UpdatedAt,
        };
    }
}
