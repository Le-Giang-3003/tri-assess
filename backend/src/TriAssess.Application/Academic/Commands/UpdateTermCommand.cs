using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using TriAssess.Application.Academic.Common;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Common.Errors;
using TriAssess.Domain.Academic;

namespace TriAssess.Application.Academic.Commands;

/// <summary>
/// FR-ACD-01 · Sửa một kỳ, gồm ĐẶT và GIA HẠN <c>BaselineDeadline</c> — api doc §4.2.
/// </summary>
/// <remarks>
/// <para>
/// PATCH: field <c>null</c> nghĩa là KHÔNG ĐỔI, không phải "xoá giá trị". Riêng
/// <paramref name="ClearBaselineDeadline"/> là cờ tường minh để gỡ hạn baseline — nếu không có nó
/// thì không có cách nào phân biệt "đừng đổi hạn" với "bỏ hạn đi".
/// </para>
/// <para>
/// <c>Code</c> KHÔNG có ở đây: mã kỳ là khoá nghiệp vụ mà import và seeder khớp theo, đổi nó là
/// làm mất liên kết với mọi thứ đã tham chiếu kỳ (Database Design §0).
/// </para>
/// </remarks>
public sealed record UpdateTermCommand(
    int TermId,
    string? Name,
    DateOnly? StartDate,
    DateOnly? EndDate,
    DateTime? BaselineDeadline,
    bool ClearBaselineDeadline,
    string? Status) : IRequest<TermDto>;

internal sealed class UpdateTermCommandValidator : AbstractValidator<UpdateTermCommand>
{
    public UpdateTermCommandValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Tên kỳ không được rỗng.")
            .MaximumLength(100).WithMessage("Tên kỳ tối đa 100 ký tự.")
            .When(x => x.Name is not null);

        RuleFor(x => x.Status)
            .Must(TermStatuses.IsValid)
            .When(x => x.Status is not null)
            .WithMessage($"Trạng thái kỳ phải là một trong: {string.Join(", ", TermStatuses.All)}.");

        RuleFor(x => x.BaselineDeadline)
            .Null()
            .When(x => x.ClearBaselineDeadline)
            .WithMessage("Không gửi đồng thời `baselineDeadline` và `clearBaselineDeadline`.");
    }
}

/// <summary>
/// FR-ACD-01 · Áp các thay đổi của PM lên một kỳ, rồi kiểm lại hai bất biến trên GIÁ TRỊ SAU KHI
/// SỬA: ngày kết thúc sau ngày bắt đầu, và hạn chốt baseline nằm trong khoảng kỳ.
/// </summary>
/// <remarks>
/// <para>
/// Quy tắc: BR-25 (hạn chốt baseline). Lỗi: VALIDATION_FAILED · BASELINE_DEADLINE_OUTSIDE_TERM ·
/// NOT_FOUND · FORBIDDEN_ROLE.
/// </para>
/// <para>
/// Hai bất biến phải kiểm SAU khi gộp thay đổi, không phải trên request: PM có thể chỉ gửi
/// <c>startDate</c> mới, và nó hợp lệ hay không phụ thuộc <c>endDate</c> đang lưu trong database.
/// Validator không làm được việc này nên nó ở handler (SRS §5.1 cột Tầng).
/// </para>
/// <para>
/// Rút ngắn kỳ khiến hạn baseline đã đặt rơi ra ngoài thì request bị từ chối NGUYÊN KHỐI, không
/// âm thầm gỡ hạn: hạn chốt baseline là thứ chặn FR-REG-05, gỡ nó mà không ai biết là mở một cửa
/// mà PM không yêu cầu mở.
/// </para>
/// </remarks>
public sealed class UpdateTermCommandHandler(IApplicationDbContext db)
    : IRequestHandler<UpdateTermCommand, TermDto>
{
    public async Task<TermDto> Handle(UpdateTermCommand request, CancellationToken cancellationToken)
    {
        var term = await db.Terms.FirstOrDefaultAsync(t => t.Id == request.TermId, cancellationToken)
            ?? throw new NotFoundException("kỳ học", request.TermId);

        if (request.Name is not null) term.Name = request.Name.Trim();
        if (request.StartDate is not null) term.StartDate = request.StartDate.Value;
        if (request.EndDate is not null) term.EndDate = request.EndDate.Value;
        if (request.Status is not null) term.Status = request.Status;

        if (request.ClearBaselineDeadline) term.BaselineDeadline = null;
        else if (request.BaselineDeadline is not null) term.BaselineDeadline = request.BaselineDeadline;

        if (term.EndDate <= term.StartDate)
        {
            throw new AppValidationException(
                "endDate", "Ngày kết thúc phải sau ngày bắt đầu (FR-ACD-01).");
        }

        TermRules.EnsureBaselineDeadlineInsideTerm(term.BaselineDeadline, term.StartDate, term.EndDate);

        await db.SaveChangesAsync(cancellationToken);

        return await db.Terms
            .AsNoTracking()
            .Where(t => t.Id == term.Id)
            .ProjectToDto()
            .FirstAsync(cancellationToken);
    }
}

/// <summary>FR-ACD-01 · Xoá một kỳ. CHỈ khi kỳ chưa có nhóm nào — api doc §4.2.</summary>
public sealed record DeleteTermCommand(int TermId) : IRequest<Unit>;

/// <summary>
/// FR-ACD-01 · Xoá một kỳ chưa dùng. Chuỗi mốc, vai hội đồng, tài liệu bắt buộc, bộ phần OGA và
/// các lần import của kỳ bị xoá theo.
/// </summary>
/// <remarks>
/// <para>Lỗi: TERM_HAS_TEAMS · NOT_FOUND · FORBIDDEN_ROLE.</para>
/// <para>
/// "Chưa có nhóm" là ranh giới của FR-ACD-01, và nó đủ: không có nhóm thì không có minh chứng,
/// quan sát, điểm hay quyết định nào trỏ về kỳ này, nên xoá không làm mất dữ liệu đánh giá nào.
/// Cấu hình của kỳ (mốc, OGA) thì mất — đó chính là điều người gọi muốn.
/// </para>
/// <para>
/// Kiểm "chưa có nhóm" rồi mới xoá là thao tác <i>kiểm rồi ghi</i>, nhưng KHÔNG cần transaction
/// riêng: khoá ngoại <c>Teams.TermId</c> là <c>Restrict</c>, nên nếu một request khác vừa tạo
/// nhóm thì chính database từ chối lệnh xoá (CLAUDE.md §2.5).
/// </para>
/// </remarks>
public sealed class DeleteTermCommandHandler(IApplicationDbContext db)
    : IRequestHandler<DeleteTermCommand, Unit>
{
    public async Task<Unit> Handle(DeleteTermCommand request, CancellationToken cancellationToken)
    {
        var term = await db.Terms
            .Include(t => t.Rounds)
            .Include(t => t.OgaComponents)
            .FirstOrDefaultAsync(t => t.Id == request.TermId, cancellationToken)
            ?? throw new NotFoundException("kỳ học", request.TermId);

        var teamCount = await db.Teams.CountAsync(t => t.TermId == request.TermId, cancellationToken);
        if (teamCount > 0) throw AcademicErrors.TermHasTeams(teamCount);

        // Xoá tường minh thay vì dựa vào cascade của database: AuditLogInterceptor chỉ ghi được
        // dấu vết của những entity đi qua ChangeTracker, và NFR-13 không có ngoại lệ cho xoá.
        db.RoundRequiredArtifactTypes.RemoveRange(
            await db.RoundRequiredArtifactTypes
                .Where(a => a.Round.TermId == request.TermId)
                .ToListAsync(cancellationToken));

        db.RoundCouncilRoles.RemoveRange(
            await db.RoundCouncilRoles
                .Where(c => c.Round.TermId == request.TermId)
                .ToListAsync(cancellationToken));

        db.ImportBatches.RemoveRange(
            await db.ImportBatches.Where(b => b.TermId == request.TermId).ToListAsync(cancellationToken));

        // Mốc SecondDefense trỏ về một mốc khác cùng kỳ bằng khoá ngoại Restrict, nên phải xoá
        // theo thứ tự NGƯỢC của chuỗi: mốc sau trước, mốc trước sau.
        db.AssessmentRounds.RemoveRange(term.Rounds.OrderByDescending(r => r.Sequence));
        db.OgaComponents.RemoveRange(term.OgaComponents);
        db.Terms.Remove(term);

        await db.SaveChangesAsync(cancellationToken);

        return Unit.Value;
    }
}
