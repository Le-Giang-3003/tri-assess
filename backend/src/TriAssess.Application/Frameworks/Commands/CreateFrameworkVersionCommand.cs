using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Common.Errors;
using TriAssess.Application.Frameworks.Common;
using TriAssess.Domain.Framework;

namespace TriAssess.Application.Frameworks.Commands;

/// <summary>
/// FR-FWK-05 · Tạo một phiên bản mới từ một khung đã có — <c>docs/api/fwk.md</c>.
/// </summary>
/// <remarks>
/// Đây là ĐƯỜNG DUY NHẤT để đổi tiêu chí sau khi đã publish. BR-21 khoá khung đã publish lại
/// không phải để gây khó: nhờ nó mà kết quả của kỳ trước vẫn giải thích được bằng đúng bộ ngưỡng
/// đã dùng để ra nó, trong khi kỳ sau dùng bộ mới. Hai việc đó chỉ cùng tồn tại được nếu mỗi bộ
/// ngưỡng là một dòng riêng.
/// </remarks>
public sealed record CreateFrameworkVersionCommand(
    int SourceFrameworkId,
    string? Name,
    string? SourceDocument) : IRequest<FrameworkVersionCreatedDto>;

internal sealed class CreateFrameworkVersionCommandValidator
    : AbstractValidator<CreateFrameworkVersionCommand>
{
    public CreateFrameworkVersionCommandValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Tên khung không được rỗng.")
            .MaximumLength(200).WithMessage("Tên khung tối đa 200 ký tự.")
            .When(x => x.Name is not null);

        RuleFor(x => x.SourceDocument)
            .MaximumLength(300).WithMessage("Văn bản căn cứ tối đa 300 ký tự.")
            .When(x => x.SourceDocument is not null);
    }
}

/// <summary>
/// FR-FWK-05 · SAO CHÉP SÂU một khung sang phiên bản <c>max + 1</c> ở trạng thái <c>Draft</c>,
/// với <c>SupersedesFrameworkId</c> trỏ về bản nguồn.
/// </summary>
/// <remarks>
/// <para>
/// Quy tắc: BR-21. Lỗi: VALIDATION_FAILED · FRAMEWORK_DRAFT_VERSION_EXISTS · NOT_FOUND ·
/// FORBIDDEN_ROLE · CONFLICT.
/// </para>
/// <para>
/// <b>Sao chép SÂU, không trỏ lại.</b> Nhận định, nguồn, neo tiêu chuẩn và thành phần điểm đều
/// được nhân bản thành dòng mới. Nếu phiên bản mới chỉ trỏ tới nhận định của bản cũ thì sửa một
/// ngưỡng ở bản mới sẽ đổi luôn bản cũ — đúng thứ BR-21 tồn tại để chặn — và FR-FWK-07 sẽ không
/// có gì để so sánh giữa hai phiên bản.
/// </para>
/// <para>
/// <b>Vì sao <c>Serializable</c>.</b> <i>"Phiên bản = max + 1"</i> là một thao tác <i>kiểm rồi
/// ghi</i> điển hình: hai request song song cùng đọc <c>max = 2</c> rồi cùng ghi <c>3</c>. UNIQUE
/// index <c>(Code, Version)</c> sẽ chặn bên thứ hai, nhưng lúc đó nó đã chèn xong cả một cây nhận
/// định và người gọi nhận <c>409</c> sau một lần ghi lớn vô ích. Transaction chặn sớm hơn
/// (CLAUDE.md §2.5).
/// </para>
/// <para>
/// <b>Tên và văn bản căn cứ nhận được từ request</b> vì phiên bản mới thường đổi tên theo kỳ
/// ("Hội đồng 1.1 — Spring 2027"). Bỏ trống thì giữ nguyên của bản nguồn.
/// </para>
/// </remarks>
public sealed class CreateFrameworkVersionCommandHandler(
    IApplicationDbContext db,
    ICurrentUser currentUser)
    : IRequestHandler<CreateFrameworkVersionCommand, FrameworkVersionCreatedDto>
{
    public async Task<FrameworkVersionCreatedDto> Handle(
        CreateFrameworkVersionCommand request,
        CancellationToken cancellationToken)
    {
        var created = await db.ExecuteInTransactionAsync(
            ct => CloneAsync(request, ct),
            System.Data.IsolationLevel.Serializable,
            cancellationToken);

        return new FrameworkVersionCreatedDto
        {
            Framework = await db.ReadFrameworkAsync(created.FrameworkId, cancellationToken),
            SourceFrameworkId = request.SourceFrameworkId,
            CopiedClaimCount = created.ClaimCount,
            CopiedSourceCount = created.SourceCount,
            CopiedStandardRefCount = created.StandardRefCount,
            CopiedScoreComponentCount = created.ScoreComponentCount,
        };
    }

    /// <remarks>
    /// Operation của <c>ExecuteInTransactionAsync</c> có thể được CHẠY LẠI sau deadlock với change
    /// tracker đã xoá sạch, nên nó phải tự đọc trong thân mình mọi entity nó sửa (CLAUDE.md bẫy #9).
    /// </remarks>
    private async Task<CloneResult> CloneAsync(
        CreateFrameworkVersionCommand request,
        CancellationToken cancellationToken)
    {
        var source = await db.AssessmentFrameworks
            .AsNoTracking()
            .Include(f => f.Claims).ThenInclude(c => c.Sources)
            .Include(f => f.Claims).ThenInclude(c => c.StandardRefs)
            .Include(f => f.ScoreComponents)
            .FirstOrDefaultAsync(f => f.Id == request.SourceFrameworkId, cancellationToken)
            ?? throw new NotFoundException("khung đánh giá", request.SourceFrameworkId);

        var siblings = await db.AssessmentFrameworks
            .AsNoTracking()
            .Where(f => f.Code == source.Code)
            .Select(f => new { f.Version, f.Status })
            .ToListAsync(cancellationToken);

        var existingDraft = siblings.FirstOrDefault(f => f.Status == FrameworkStatuses.Draft);

        if (existingDraft is not null)
        {
            throw FrameworkErrors.DraftVersionExists(source.Code, existingDraft.Version);
        }

        var clone = new AssessmentFramework
        {
            Code = source.Code,
            Version = siblings.Max(f => f.Version) + 1,
            MilestoneType = source.MilestoneType,
            Name = request.Name?.Trim() ?? source.Name,
            SourceDocument = request.SourceDocument?.Trim() ?? source.SourceDocument,

            // Chuỗi kế thừa mà FR-FWK-07 hiển thị: bản mới trỏ về bản nó thay thế.
            SupersedesFrameworkId = source.Id,
            PassScoreThreshold = source.PassScoreThreshold,
            Status = FrameworkStatuses.Draft,
            CreatedByUserId = currentUser.RequireUserId(),
        };

        var sourceCount = 0;
        var standardRefCount = 0;

        foreach (var claim in source.Claims.OrderBy(c => c.SortOrder).ThenBy(c => c.Id))
        {
            var clonedClaim = new ClaimDefinition
            {
                Code = claim.Code,
                Category = claim.Category,
                Title = claim.Title,
                Description = claim.Description,
                GuidanceForTeams = claim.GuidanceForTeams,
                ValueType = claim.ValueType,
                Scope = claim.Scope,
                Comparator = claim.Comparator,
                Threshold = claim.Threshold,
                Tolerance = claim.Tolerance,
                IsCritical = claim.IsCritical,
                ConsequenceScope = claim.ConsequenceScope,
                CeilingOnNotMet = claim.CeilingOnNotMet,
                CeilingOnNeedsRevision = claim.CeilingOnNeedsRevision,
                CeilingOnFail = claim.CeilingOnFail,
                SortOrder = claim.SortOrder,
            };

            foreach (var claimSource in claim.Sources)
            {
                clonedClaim.Sources.Add(new ClaimSource
                {
                    Source = claimSource.Source,
                    IsRequired = claimSource.IsRequired,
                    Origin = claimSource.Origin,
                    CheckKey = claimSource.CheckKey,
                    PassThreshold = claimSource.PassThreshold,
                    FailThreshold = claimSource.FailThreshold,
                    InputHint = claimSource.InputHint,
                });

                sourceCount++;
            }

            foreach (var standardRef in claim.StandardRefs)
            {
                clonedClaim.StandardRefs.Add(new ClaimStandardRef
                {
                    Standard = standardRef.Standard,
                    Reference = standardRef.Reference,
                    Note = standardRef.Note,
                });

                standardRefCount++;
            }

            clone.Claims.Add(clonedClaim);
        }

        foreach (var component in source.ScoreComponents.OrderBy(s => s.DisplayOrder).ThenBy(s => s.Id))
        {
            clone.ScoreComponents.Add(new ScoreComponent
            {
                Code = component.Code,
                Name = component.Name,
                Description = component.Description,
                MaxScore = component.MaxScore,
                WeightPercent = component.WeightPercent,
                ScoreScope = component.ScoreScope,
                PassFloor = component.PassFloor,
                DisplayOrder = component.DisplayOrder,
            });
        }

        // Cả cây vào trong MỘT SaveChangesAsync: EF tự sắp thứ tự insert và tự điền khoá ngoại,
        // nên không có lúc nào tồn tại một phiên bản khung chưa có nhận định.
        db.AssessmentFrameworks.Add(clone);
        await db.SaveChangesAsync(cancellationToken);

        return new CloneResult(
            clone.Id,
            clone.Claims.Count,
            sourceCount,
            standardRefCount,
            clone.ScoreComponents.Count);
    }

    private sealed record CloneResult(
        int FrameworkId,
        int ClaimCount,
        int SourceCount,
        int StandardRefCount,
        int ScoreComponentCount);
}
