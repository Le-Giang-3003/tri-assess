using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Common.Errors;
using TriAssess.Application.Frameworks.Common;
using TriAssess.Domain.Academic;
using TriAssess.Domain.Framework;

namespace TriAssess.Application.Frameworks.Commands;

/// <summary>
/// FR-FWK-01 · Tạo một khung đánh giá NHÁP cho một loại mốc — <c>docs/api/fwk.md</c>.
/// </summary>
/// <remarks>
/// Khung mới luôn là phiên bản 1 và luôn ở <c>Draft</c>. Phiên bản 2 trở đi KHÔNG tạo ở đây mà
/// qua <c>POST /frameworks/{id}/versions</c> (FR-FWK-05), vì phiên bản mới phải là bản SAO SÂU của
/// bản trước và phải trỏ <c>supersedesFrameworkId</c> về nó — chuỗi kế thừa mà FR-FWK-07 hiển thị.
/// </remarks>
public sealed record CreateFrameworkCommand(
    string Code,
    string MilestoneType,
    string Name,
    string? SourceDocument,
    decimal? PassScoreThreshold) : IRequest<FrameworkDto>;

internal sealed class CreateFrameworkCommandValidator : AbstractValidator<CreateFrameworkCommand>
{
    public CreateFrameworkCommandValidator()
    {
        RuleFor(x => x.Code)
            .NotEmpty().WithMessage("Mã khung là bắt buộc.")
            .MaximumLength(30).WithMessage("Mã khung tối đa 30 ký tự.")
            .Matches("^[A-Za-z0-9][A-Za-z0-9.\\-]*$")
            .WithMessage("Mã khung chỉ gồm chữ, số, dấu chấm và gạch ngang, ví dụ SE-COMMITTEE-1.1.");

        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Tên khung là bắt buộc.")
            .MaximumLength(200).WithMessage("Tên khung tối đa 200 ký tự.");

        RuleFor(x => x.SourceDocument)
            .MaximumLength(300).WithMessage("Văn bản căn cứ tối đa 300 ký tự.");

        // SecondDefense bị loại có chủ ý: mốc Council 2 KHÔNG có khung riêng mà kế thừa tiêu chí
        // từ mốc nguồn (SRS §5.5.1), và CHECK constraint của bảng cũng chỉ nhận bốn giá trị.
        RuleFor(x => x.MilestoneType)
            .Must(value => value is not null && MilestoneTypes.WithOwnFramework.Contains(value))
            .WithMessage($"`milestoneType` phải là một trong: {string.Join(", ", MilestoneTypes.WithOwnFramework)}. "
                + "Mốc SecondDefense không có khung riêng.");

        RuleFor(x => x.PassScoreThreshold)
            .GreaterThanOrEqualTo(0m)
            .When(x => x.PassScoreThreshold is not null)
            .WithMessage("Ngưỡng điểm tổng phải ≥ 0.");
    }
}

/// <summary>
/// FR-FWK-01 · Tạo khung nháp: chuẩn hoá mã, kiểm mã chưa ai dùng, chặn
/// <c>passScoreThreshold</c> ở khung không phải <c>DefenseCommittee</c>, rồi ghi một dòng
/// <c>Draft</c> chưa có nhận định nào.
/// </summary>
/// <remarks>
/// <para>
/// Quy tắc: BR-21 (khung mới ở <c>Draft</c> nên sửa được; publish mới khoá lại).
/// Lỗi: VALIDATION_FAILED · FRAMEWORK_CODE_VERSION_TAKEN ·
/// FRAMEWORK_PASS_SCORE_THRESHOLD_NOT_ALLOWED · FORBIDDEN_ROLE.
/// </para>
/// <para>
/// Khung được tạo RỖNG, không seed nhận định nào: bộ nhận định khác nhau hoàn toàn giữa bốn loại
/// mốc, nên không có bộ mặc định nào đúng. Bộ nhận định của Fall 2026 đến từ seeder (FR-FWK-06).
/// </para>
/// <para>
/// Mã trùng được chặn bằng UNIQUE INDEX <c>UX_AssessmentFrameworks_Code_Version</c>; lần kiểm
/// dưới đây chỉ để có thông điệp tử tế. Hai request song song thì một bên nhận <c>409</c> từ
/// ràng buộc database (CLAUDE.md §2.5).
/// </para>
/// </remarks>
public sealed class CreateFrameworkCommandHandler(IApplicationDbContext db, ICurrentUser currentUser)
    : IRequestHandler<CreateFrameworkCommand, FrameworkDto>
{
    public async Task<FrameworkDto> Handle(CreateFrameworkCommand request, CancellationToken cancellationToken)
    {
        var code = NormalizeCode(request.Code);

        var existingVersion = await db.AssessmentFrameworks
            .Where(f => f.Code == code)
            .OrderByDescending(f => f.Version)
            .Select(f => (int?)f.Version)
            .FirstOrDefaultAsync(cancellationToken);

        if (existingVersion is not null)
        {
            throw FrameworkErrors.CodeVersionTaken(code, FrameworkSeed.SeedVersion);
        }

        if (request.PassScoreThreshold is not null
            && request.MilestoneType != MilestoneTypes.DefenseCommittee)
        {
            throw FrameworkErrors.PassScoreThresholdNotAllowed(request.MilestoneType);
        }

        var framework = new AssessmentFramework
        {
            Code = code,
            Version = FrameworkSeed.SeedVersion,
            MilestoneType = request.MilestoneType,
            Name = request.Name.Trim(),
            SourceDocument = request.SourceDocument?.Trim(),
            PassScoreThreshold = request.PassScoreThreshold,
            Status = FrameworkStatuses.Draft,
            CreatedByUserId = currentUser.RequireUserId(),
        };

        db.AssessmentFrameworks.Add(framework);
        await db.SaveChangesAsync(cancellationToken);

        return await db.ReadFrameworkAsync(framework.Id, cancellationToken);
    }

    /// <summary>
    /// Mã khung lưu CHỮ HOA. Nó là khoá nghiệp vụ, và <c>se-review-1</c> với
    /// <c>SE-REVIEW-1</c> phải là cùng một mã — nếu không, UNIQUE index trên SQL Server (collation
    /// không phân biệt hoa thường) và lần kiểm trong code sẽ cho hai câu trả lời khác nhau.
    /// </summary>
    internal static string NormalizeCode(string code) => code.Trim().ToUpperInvariant();
}
