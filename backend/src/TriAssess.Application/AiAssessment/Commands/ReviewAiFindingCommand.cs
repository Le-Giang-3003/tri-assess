using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using TriAssess.Application.AiAssessment.Common;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Common.Errors;
using TriAssess.Domain.Ai;

namespace TriAssess.Application.AiAssessment.Commands;

/// <summary>
/// FR-AI-04 · Xác nhận hoặc bỏ qua một nhận xét của AI — <c>docs/api/ai.md</c>.
/// </summary>
/// <remarks>
/// <para>
/// <b>Đây là vòng người-chốt mà cả mô hình AI của đề tài đứng trên.</b> SRS §3.10 mở đầu bằng
/// <i>"AI is advisory only … every finding is confirmed or dismissed by a person"</i>, và tỉ lệ
/// <c>Confirmed</c> trên tổng số đã xét CHÍNH LÀ số đo độ chính xác mà NFR-22 yêu cầu. Vì vậy
/// endpoint này ghi ai và lúc nào, và một lần đã xét thì không xét lại.
/// </para>
/// <para>
/// Hai hướng (xác nhận / bỏ qua) là MỘT command chứ không hai: chúng khác nhau đúng một giá trị,
/// và cả hai đi qua cùng bộ cửa phân quyền cùng cùng phép kiểm trạng thái. Hai command sẽ là hai
/// chỗ phải cùng nhớ BR-31.
/// </para>
/// </remarks>
/// <param name="FindingId">Nhận xét cần xét.</param>
/// <param name="Confirm"><c>true</c> = xác nhận, <c>false</c> = bỏ qua.</param>
/// <param name="Note">Ghi chú của người xét; tuỳ chọn ở cả hai hướng.</param>
public sealed record ReviewAiFindingCommand(int FindingId, bool Confirm, string? Note)
    : IRequest<AiFindingDto>;

/// <summary>FR-AI-04 · Kiểm hình dạng ghi chú.</summary>
/// <remarks>
/// Ghi chú KHÔNG bắt buộc ở cả hai hướng, khác với <c>JUDGMENT_NOTE_REQUIRED</c> của FR-OBS-04 và
/// <c>VERIFICATION_NOTE_REQUIRED</c> của FR-TRI-12. Lý do: ở hai chỗ kia một lần sửa hay một lần
/// từ chối làm đổi kết quả của nhóm, nên lý do là bắt buộc. Ở đây nhận xét của AI chỉ là tư vấn —
/// bỏ qua nó không hạ kết luận của ai, nên bắt ghi chú mỗi lần sẽ làm người dùng bỏ hẳn việc xét,
/// và NFR-22 mất dữ liệu.
/// </remarks>
public sealed class ReviewAiFindingCommandValidator : AbstractValidator<ReviewAiFindingCommand>
{
    public ReviewAiFindingCommandValidator()
    {
        RuleFor(x => x.FindingId).GreaterThan(0);
        RuleFor(x => x.Note).MaximumLength(2000);
    }
}

/// <summary>
/// FR-AI-04 · Chuyển nhận xét sang <c>Confirmed</c> hoặc <c>Dismissed</c> kèm người xét và thời
/// điểm.
/// </summary>
/// <remarks>
/// <para>Quy tắc: BR-31 (hội đồng chỉ xét được SAU khi khoá đánh giá) · NFR-05 (lớp 2 và lớp 3) ·
/// NFR-13 · NFR-22.
/// Lỗi: AI_FINDING_ALREADY_REVIEWED · NOT_FOUND · FORBIDDEN_ROLE ·
/// FORBIDDEN_BEFORE_JUDGMENT_LOCK.</para>
/// <para>
/// Dùng <c>EnsureCanReadResultsAsync</c> chứ không <c>EnsureCanTriggerAsync</c>: FR-AI-04 nói rõ
/// <i>"council members can confirm or dismiss only after the judgments of that team's session are
/// locked"</i>. Xét một nhận xét là đã ĐỌC nó, nên cửa phải là cửa đọc — cho phép xét trước khi
/// khoá sẽ là một đường lách qua BR-31 bằng cách suy ra nội dung từ chính việc có gì để xét.
/// </para>
/// </remarks>
public sealed class ReviewAiFindingCommandHandler(
    IApplicationDbContext db,
    AiAccess access,
    IDateTimeProvider clock)
    : IRequestHandler<ReviewAiFindingCommand, AiFindingDto>
{
    public async Task<AiFindingDto> Handle(
        ReviewAiFindingCommand request,
        CancellationToken cancellationToken)
    {
        var finding = await db.AiFindings
            .FirstOrDefaultAsync(f => f.Id == request.FindingId, cancellationToken)
            ?? throw new NotFoundException("nhận xét của AI", request.FindingId);

        var submissionId = await db.AiAssessmentRuns
            .AsNoTracking()
            .Where(r => r.Id == finding.RunId)
            .Select(r => r.SubmissionId)
            .FirstAsync(cancellationToken);

        var submission = await access.RequireSubmissionAsync(submissionId, cancellationToken);
        var caller = await access.EnsureCanReadResultsAsync(submission, cancellationToken);

        if (!finding.IsOpen)
        {
            throw AiErrors.FindingAlreadyReviewed(
                finding.Id, finding.Status, finding.ReviewedAt ?? clock.UtcNow);
        }

        finding.Status = request.Confirm ? AiFindingStatuses.Confirmed : AiFindingStatuses.Dismissed;
        finding.ReviewedByUserId = caller.UserId;
        finding.ReviewedAt = clock.UtcNow;
        finding.ReviewNote = request.Note;

        await db.SaveChangesAsync(cancellationToken);

        var claimCode = finding.ClaimDefinitionId is { } claimDefinitionId
            ? await db.ClaimDefinitions
                .AsNoTracking()
                .Where(c => c.Id == claimDefinitionId)
                .Select(c => c.Code)
                .FirstOrDefaultAsync(cancellationToken)
            : null;

        return AiRunMapper.ToDto(finding, claimCode);
    }
}
