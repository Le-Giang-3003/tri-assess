using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Common.Errors;
using TriAssess.Application.Evidence.Common;
using TriAssess.Domain.Evidence;

namespace TriAssess.Application.Evidence.Commands;

/// <summary>
/// FR-EVD-06 · Admin thêm một tag tài liệu — <c>docs/api/evd.md</c>.
/// </summary>
/// <remarks>
/// Chủ sở hữu là <b>Admin</b>, không phải PM: danh mục tag là cấu hình vận hành dùng chung cho mọi
/// kỳ, còn việc *mốc nào BẮT BUỘC tag nào* là cấu hình nghiệp vụ và thuộc PM
/// (<c>PUT /rounds/{id}/required-artifact-types</c>, FR-ACD-04).
/// </remarks>
public sealed record CreateArtifactTypeCommand(
    string Code,
    string Name,
    int? SortOrder) : IRequest<ArtifactTypeDto>;

internal sealed class CreateArtifactTypeCommandValidator : AbstractValidator<CreateArtifactTypeCommand>
{
    public CreateArtifactTypeCommandValidator()
    {
        RuleFor(x => x.Code)
            .NotEmpty().WithMessage("Thiếu mã tag.")
            .MaximumLength(20).WithMessage("Mã tag tối đa 20 ký tự.")
            .Matches("^[A-Za-z0-9._-]+$")
            .WithMessage("Mã tag chỉ gồm chữ, số và các ký tự . _ - (nó đi vào tên file tải xuống).");

        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Thiếu tên tag.")
            .MaximumLength(100).WithMessage("Tên tag tối đa 100 ký tự.");

        RuleFor(x => x.SortOrder)
            .GreaterThanOrEqualTo(0).WithMessage("`sortOrder` không được âm.")
            .When(x => x.SortOrder is not null);
    }
}

/// <summary>FR-EVD-06 · Tạo tag. <c>Code</c> là khoá chính tự nhiên.</summary>
/// <remarks>
/// <para>Lỗi: VALIDATION_FAILED · ARTIFACT_TYPE_CODE_TAKEN · FORBIDDEN_ROLE.</para>
/// <para>
/// Mã tag bị giới hạn ký tự vì nó đi vào TÊN FILE tải xuống (FR-EVD-03) — một mã chứa dấu gạch
/// chéo hay dấu nháy sẽ làm header <c>Content-Disposition</c> sai.
/// </para>
/// </remarks>
public sealed class CreateArtifactTypeCommandHandler(IApplicationDbContext db)
    : IRequestHandler<CreateArtifactTypeCommand, ArtifactTypeDto>
{
    public async Task<ArtifactTypeDto> Handle(
        CreateArtifactTypeCommand request,
        CancellationToken cancellationToken)
    {
        var code = request.Code.Trim();

        if (await db.ArtifactTypes.AnyAsync(t => t.Code == code, cancellationToken))
        {
            throw EvidenceErrors.ArtifactTypeCodeTaken(code);
        }

        var sortOrder = request.SortOrder
            ?? 1 + await db.ArtifactTypes.Select(t => (int?)t.SortOrder).MaxAsync(cancellationToken) ?? 1;

        var artifactType = new ArtifactType
        {
            Code = code,
            Name = request.Name.Trim(),
            SortOrder = sortOrder,
            IsActive = true,
        };

        db.ArtifactTypes.Add(artifactType);
        await db.SaveChangesAsync(cancellationToken);

        return artifactType.ToDto();
    }
}

/// <summary>
/// FR-EVD-06 · Admin sửa tên, thứ tự, hoặc VÔ HIỆU HOÁ một tag — <c>docs/api/evd.md</c>.
/// </summary>
/// <remarks>
/// <b>Không có endpoint xoá</b> — tiêu chí chấp nhận của FR-EVD-06 là *"chỉ vô hiệu hoá"*: một tag
/// đã dùng trong một mốc đã đóng vẫn phải đọc được tên, nếu không thì hồ sơ minh chứng của kỳ cũ
/// mất nhãn và hội đồng không biết file nào là báo cáo nào.
/// </remarks>
public sealed record UpdateArtifactTypeCommand(
    string Code,
    string? Name,
    int? SortOrder,
    bool? IsActive) : IRequest<ArtifactTypeDto>;

internal sealed class UpdateArtifactTypeCommandValidator : AbstractValidator<UpdateArtifactTypeCommand>
{
    public UpdateArtifactTypeCommandValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Tên tag không được rỗng.")
            .MaximumLength(100).WithMessage("Tên tag tối đa 100 ký tự.")
            .When(x => x.Name is not null);

        RuleFor(x => x.SortOrder)
            .GreaterThanOrEqualTo(0).WithMessage("`sortOrder` không được âm.")
            .When(x => x.SortOrder is not null);
    }
}

/// <summary>FR-EVD-06 · Sửa hoặc vô hiệu hoá một tag.</summary>
/// <remarks>Lỗi: VALIDATION_FAILED · NOT_FOUND · FORBIDDEN_ROLE.</remarks>
public sealed class UpdateArtifactTypeCommandHandler(IApplicationDbContext db)
    : IRequestHandler<UpdateArtifactTypeCommand, ArtifactTypeDto>
{
    public async Task<ArtifactTypeDto> Handle(
        UpdateArtifactTypeCommand request,
        CancellationToken cancellationToken)
    {
        var artifactType = await db.ArtifactTypes
            .FirstOrDefaultAsync(t => t.Code == request.Code, cancellationToken)
            ?? throw new NotFoundException("tag tài liệu", request.Code);

        if (request.Name is not null) artifactType.Name = request.Name.Trim();
        if (request.SortOrder is not null) artifactType.SortOrder = request.SortOrder.Value;
        if (request.IsActive is not null) artifactType.IsActive = request.IsActive.Value;

        await db.SaveChangesAsync(cancellationToken);

        return artifactType.ToDto();
    }
}

/// <summary>Map tag sang DTO — dùng bởi hai command và một query.</summary>
public static class ArtifactTypeMapping
{
    public static ArtifactTypeDto ToDto(this ArtifactType artifactType) => new()
    {
        Code = artifactType.Code,
        Name = artifactType.Name,
        SortOrder = artifactType.SortOrder,
        IsActive = artifactType.IsActive,
    };
}
