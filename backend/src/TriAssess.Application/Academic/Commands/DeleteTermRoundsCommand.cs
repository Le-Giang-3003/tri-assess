using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Common.Errors;
using TriAssess.Domain.Academic;

namespace TriAssess.Application.Academic.Commands;

/// <summary>FR-ACD-09 · Xóa một hoặc nhiều mốc Nháp của cùng kỳ khỏi chuỗi mốc.</summary>
/// <remarks>
/// Xóa cả tập trong một lần để mốc nguồn và mốc SecondDefense phụ thuộc có thể được chọn cùng nhau.
/// Lỗi: VALIDATION_FAILED · NOT_FOUND · ROUND_DELETE_BLOCKED · FORBIDDEN_ROLE.
/// </remarks>
public sealed record DeleteTermRoundsCommand(int TermId, IReadOnlyList<int> RoundIds) : IRequest<Unit>;

internal sealed class DeleteTermRoundsCommandValidator : AbstractValidator<DeleteTermRoundsCommand>
{
    public DeleteTermRoundsCommandValidator()
    {
        RuleFor(x => x.RoundIds).NotEmpty().WithMessage("Chọn ít nhất một mốc để xóa.");
        RuleForEach(x => x.RoundIds).GreaterThan(0);
    }
}

/// <summary>FR-ACD-09 · Kiểm toàn bộ tập mốc, xóa cấu hình và slot rồi xóa mốc trong một lần lưu.</summary>
/// <remarks>Không xóa mốc đã mở hoặc mốc nguồn còn được mốc khác dùng; mọi xóa đi qua ChangeTracker để ghi audit.</remarks>
public sealed class DeleteTermRoundsCommandHandler(IApplicationDbContext db)
    : IRequestHandler<DeleteTermRoundsCommand, Unit>
{
    public async Task<Unit> Handle(DeleteTermRoundsCommand request, CancellationToken cancellationToken)
    {
        if (!await db.Terms.AnyAsync(t => t.Id == request.TermId, cancellationToken))
            throw new NotFoundException("kỳ học", request.TermId);

        var ids = request.RoundIds.Distinct().ToArray();
        var rounds = await db.AssessmentRounds
            .Where(r => ids.Contains(r.Id) && r.TermId == request.TermId)
            .ToListAsync(cancellationToken);

        if (rounds.Count != ids.Length)
            throw new NotFoundException("mốc đánh giá", ids.First(id => rounds.All(r => r.Id != id)));

        var started = rounds.Where(r => r.Status != RoundStatuses.Draft).OrderBy(r => r.Sequence).ToList();
        if (started.Count > 0)
            throw Blocked($"Chỉ xóa được mốc Nháp. Mốc đã mở: {string.Join(", ", started.Select(r => r.Name))}.");

        var usedBy = await db.AssessmentRounds.AsNoTracking()
            .Where(r => r.SourceRoundId != null && ids.Contains(r.SourceRoundId.Value) && !ids.Contains(r.Id))
            .OrderBy(r => r.Sequence)
            .Select(r => r.Name)
            .ToListAsync(cancellationToken);
        if (usedBy.Count > 0)
            throw Blocked($"Mốc đang là nguồn của: {string.Join(", ", usedBy)}. Chọn xóa cả mốc phụ thuộc trước.");

        var slots = await db.TimeSlots.Where(s => ids.Contains(s.RoundId)).ToListAsync(cancellationToken);
        var slotIds = slots.Select(s => s.Id).ToArray();
        if (await db.TeamAvailabilities.AnyAsync(a => slotIds.Contains(a.TimeSlotId), cancellationToken)
            || await db.LecturerAvailabilities.AnyAsync(a => slotIds.Contains(a.TimeSlotId), cancellationToken))
            throw Blocked("Mốc đã có người đăng ký lịch rảnh nên không thể xóa.");

        db.RoundRequiredArtifactTypes.RemoveRange(await db.RoundRequiredArtifactTypes
            .Where(a => ids.Contains(a.RoundId)).ToListAsync(cancellationToken));
        db.RoundCouncilRoles.RemoveRange(await db.RoundCouncilRoles
            .Where(c => ids.Contains(c.RoundId)).ToListAsync(cancellationToken));
        db.TimeSlots.RemoveRange(slots);
        db.AssessmentRounds.RemoveRange(rounds.OrderByDescending(r => r.Sequence));
        await db.SaveChangesAsync(cancellationToken);
        return Unit.Value;
    }

    private static ConflictException Blocked(string detail) =>
        new(detail, ErrorCodes.RoundDeleteBlocked, "Không thể xóa mốc");
}
