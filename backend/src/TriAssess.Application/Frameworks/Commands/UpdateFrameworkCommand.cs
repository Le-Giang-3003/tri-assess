using FluentValidation;
using MediatR;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Frameworks.Common;

namespace TriAssess.Application.Frameworks.Commands;

/// <summary>
/// FR-FWK-01 · Sửa phần đầu của một khung còn <c>Draft</c>: tên, văn bản căn cứ, ngưỡng điểm tổng
/// — <c>docs/api/fwk.md</c>.
/// </summary>
/// <remarks>
/// Mã và loại mốc KHÔNG sửa được: mã là khoá nghiệp vụ và chuỗi phiên bản bám vào nó, còn loại mốc
/// quyết định bộ luật của cả khung (mức trần hay ma trận điểm). Đổi được hai thứ đó sẽ biến một
/// khung đang soạn thành một khung khác mà lịch sử của FR-FWK-07 không giải thích nổi — tạo khung
/// mới thay vì sửa.
/// </remarks>
public sealed record UpdateFrameworkCommand(
    int FrameworkId,
    string? Name,
    string? SourceDocument,
    bool ClearSourceDocument,
    decimal? PassScoreThreshold,
    bool ClearPassScoreThreshold) : IRequest<FrameworkDto>;

internal sealed class UpdateFrameworkCommandValidator : AbstractValidator<UpdateFrameworkCommand>
{
    public UpdateFrameworkCommandValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Tên khung không được rỗng.")
            .MaximumLength(200).WithMessage("Tên khung tối đa 200 ký tự.")
            .When(x => x.Name is not null);

        RuleFor(x => x.SourceDocument)
            .MaximumLength(300).WithMessage("Văn bản căn cứ tối đa 300 ký tự.")
            .When(x => x.SourceDocument is not null);

        RuleFor(x => x.PassScoreThreshold)
            .GreaterThanOrEqualTo(0m)
            .When(x => x.PassScoreThreshold is not null)
            .WithMessage("Ngưỡng điểm tổng phải ≥ 0.");

        RuleFor(x => x.ClearSourceDocument)
            .Must((command, _) => command.SourceDocument is null)
            .When(x => x.ClearSourceDocument)
            .WithMessage("Không gửi đồng thời `sourceDocument` và `clearSourceDocument`.");

        RuleFor(x => x.ClearPassScoreThreshold)
            .Must((command, _) => command.PassScoreThreshold is null)
            .When(x => x.ClearPassScoreThreshold)
            .WithMessage("Không gửi đồng thời `passScoreThreshold` và `clearPassScoreThreshold`.");
    }
}

/// <summary>
/// FR-FWK-01 · Áp các field được gửi lên một khung còn <c>Draft</c>. Field <c>null</c> nghĩa là
/// KHÔNG ĐỔI; muốn gỡ thì gửi cờ <c>clear*</c>.
/// </summary>
/// <remarks>
/// Quy tắc: BR-21 (khung đã publish là chỉ đọc).
/// Lỗi: VALIDATION_FAILED · FRAMEWORK_NOT_EDITABLE · FRAMEWORK_PASS_SCORE_THRESHOLD_NOT_ALLOWED ·
/// NOT_FOUND · FORBIDDEN_ROLE.
/// </remarks>
public sealed class UpdateFrameworkCommandHandler(IApplicationDbContext db, FrameworkEditGuard editGuard)
    : IRequestHandler<UpdateFrameworkCommand, FrameworkDto>
{
    public async Task<FrameworkDto> Handle(UpdateFrameworkCommand request, CancellationToken cancellationToken)
    {
        var framework = await editGuard.LoadEditableAsync(request.FrameworkId, cancellationToken);

        FrameworkEditGuard.EnsurePassScoreThresholdAllowed(framework, request.PassScoreThreshold);

        if (request.Name is not null) framework.Name = request.Name.Trim();

        if (request.ClearSourceDocument) framework.SourceDocument = null;
        else if (request.SourceDocument is not null) framework.SourceDocument = request.SourceDocument.Trim();

        if (request.ClearPassScoreThreshold) framework.PassScoreThreshold = null;
        else if (request.PassScoreThreshold is not null) framework.PassScoreThreshold = request.PassScoreThreshold;

        await db.SaveChangesAsync(cancellationToken);

        return await db.ReadFrameworkAsync(framework.Id, cancellationToken);
    }
}
