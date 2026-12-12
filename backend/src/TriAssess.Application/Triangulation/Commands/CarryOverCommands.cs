using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Common.Errors;
using TriAssess.Application.Triangulation.Common;
using TriAssess.Application.Triangulation.Queries;
using TriAssess.Domain.Academic;
using TriAssess.Domain.Triangulation;

namespace TriAssess.Application.Triangulation.Commands;

/// <summary>
/// FR-TRI-14 · Program Manager chuyển các hạng mục trượt sang mốc bảo vệ lần hai —
/// <c>docs/api/tri.md</c>.
/// </summary>
/// <remarks>
/// <para>
/// <b>Nguồn phải là một quyết định ĐÃ CÔNG BỐ</b> (FR-TRI-14): trước khi công bố thì kết luận còn
/// sửa được, và một hạng mục chuyển đi dựa trên kết luận chưa chốt có thể biến mất sau đó.
/// </para>
/// <para>
/// <b>Chuỗi minh chứng được GIỮ, không chép</b>: hồ sơ Council 2 đọc lại bộ minh chứng đã niêm
/// phong của mốc nguồn qua <c>SourceDecisionId</c>, và niêm phong cũ không bao giờ được mở (BR-19).
/// Chép tài liệu sang một bộ mới nghĩa là có hai bản cho cùng một thứ, và không ai biết hội đồng
/// đã đọc bản nào.
/// </para>
/// <para>
/// ⚠ Report 3 §5.4 #7 còn mở: Council 2 nhận hạng mục từ HAI mốc nguồn trong khi
/// <c>AssessmentRounds.SourceRoundId</c> chỉ trỏ MỘT. Hiện thực không dựa vào cột đó — mỗi hạng
/// mục mang theo <c>SourceDecisionId</c> riêng, nên một mốc Council 2 nhận được hạng mục của nhiều
/// mốc nguồn mà không cần đổi schema khi GVHD chốt.
/// </para>
/// </remarks>
/// <param name="TargetRoundId">Mốc Council 2 nhận hạng mục.</param>
/// <param name="Items">Các hạng mục cần chuyển.</param>
public sealed record CreateCarryOversCommand(
    int TargetRoundId,
    IReadOnlyList<CarryOverInput> Items) : IRequest<IReadOnlyList<CarryOverDto>>;

/// <summary>Một hạng mục PM chọn chuyển.</summary>
/// <param name="SourceDecisionId">Quyết định đã công bố làm nguồn.</param>
/// <param name="StudentId"><c>null</c> = hạng mục của cả nhóm.</param>
/// <param name="ItemKind"><c>Claim</c> hoặc <c>ScoreComponent</c>.</param>
/// <param name="ItemCode">Mã nhận định hoặc mã thành phần điểm.</param>
/// <param name="Reason">Vì sao phải làm lại, viết cho người đọc.</param>
public sealed record CarryOverInput(
    int SourceDecisionId,
    int? StudentId,
    string ItemKind,
    string ItemCode,
    string Reason);

/// <summary>FR-TRI-14 · Kiểm hình dạng đầu vào.</summary>
public sealed class CreateCarryOversCommandValidator : AbstractValidator<CreateCarryOversCommand>
{
    public CreateCarryOversCommandValidator()
    {
        RuleFor(x => x.TargetRoundId).GreaterThan(0);
        RuleFor(x => x.Items).NotEmpty();

        RuleForEach(x => x.Items).ChildRules(item =>
        {
            item.RuleFor(i => i.SourceDecisionId).GreaterThan(0);

            item.RuleFor(i => i.ItemKind)
                .Must(CarryOverItemKinds.IsValid)
                .WithMessage(
                    $"Loại hạng mục phải là một trong {string.Join(", ", CarryOverItemKinds.All)}.");

            item.RuleFor(i => i.ItemCode).NotEmpty().MaximumLength(30);
            item.RuleFor(i => i.Reason).NotEmpty().MaximumLength(500);
        });
    }
}

/// <summary>FR-TRI-14 · Tạo các bản ghi mang sang và thông báo cho nhóm cùng GVHD.</summary>
/// <remarks>
/// <para>Quy tắc: BR-19 · NFR-13.
/// Lỗi: ROUND_NOT_SECOND_DEFENSE · SOURCE_DECISION_NOT_PUBLISHED · CARRY_OVER_ALREADY_EXISTS ·
/// VALIDATION_FAILED · NOT_FOUND · FORBIDDEN_ROLE.</para>
/// <para>
/// Chỉ <c>ProgramManager</c> gọi được (lớp 1 của NFR-05, ở controller): chuyển hạng mục là quyết
/// định vận hành của chương trình, không phải của một hội đồng cụ thể — FR-TRI-14 cột Actor ghi
/// <c>PM</c>.
/// </para>
/// <para>
/// <b>Trạng thái ban đầu là <c>Pending</c> hay <c>Scheduled</c> tuỳ nhóm đã có lượt ở mốc đích
/// chưa.</b> Nhờ vậy PM chuyển được trước khi xếp lịch, và danh sách của họ nói đúng việc còn
/// phải làm.
/// </para>
/// </remarks>
public sealed class CreateCarryOversCommandHandler(
    IApplicationDbContext db,
    TriangulationAccess access,
    DecisionNotifier notifier,
    CarryOverReader reader)
    : IRequestHandler<CreateCarryOversCommand, IReadOnlyList<CarryOverDto>>
{
    public async Task<IReadOnlyList<CarryOverDto>> Handle(
        CreateCarryOversCommand request,
        CancellationToken cancellationToken)
    {
        var targetRound = await access.RequireRoundAsync(request.TargetRoundId, cancellationToken);

        if (targetRound.MilestoneType != MilestoneTypes.SecondDefense)
        {
            throw TriangulationErrors.RoundNotSecondDefense(
                targetRound.Id, targetRound.MilestoneType);
        }

        var sourceDecisionIds = request.Items.Select(i => i.SourceDecisionId).Distinct().ToList();

        var sourceDecisions = await db.MilestoneDecisions
            .AsNoTracking()
            .Where(d => sourceDecisionIds.Contains(d.Id))
            .Select(d => new { d.Id, d.Status, d.TeamId, d.RoundId })
            .ToListAsync(cancellationToken);

        var byDecisionId = sourceDecisions.ToDictionary(d => d.Id);

        foreach (var decisionId in sourceDecisionIds)
        {
            if (!byDecisionId.TryGetValue(decisionId, out var decision))
            {
                throw new NotFoundException("quyết định nguồn", decisionId);
            }

            if (decision.Status != DecisionStatuses.Published)
            {
                throw TriangulationErrors.SourceDecisionNotPublished(decisionId, decision.Status);
            }
        }

        var existing = await db.MilestoneCarryOvers
            .AsNoTracking()
            .Where(c => c.TargetRoundId == targetRound.Id)
            .Select(c => new { c.TeamId, c.StudentId, c.ItemCode })
            .ToListAsync(cancellationToken);

        var existingKeys = existing
            .Select(c => (c.TeamId, c.StudentId, c.ItemCode))
            .ToHashSet();

        var duplicates = new List<string>();
        var created = new List<MilestoneCarryOver>();
        var userId = access.CurrentUserId;

        foreach (var input in request.Items)
        {
            var source = byDecisionId[input.SourceDecisionId];
            var key = (source.TeamId, input.StudentId, input.ItemCode);

            if (!existingKeys.Add(key))
            {
                duplicates.Add(input.ItemCode);
                continue;
            }

            var isScheduled = await db.ReviewSessions
                .AsNoTracking()
                .AnyAsync(
                    s => s.TeamId == source.TeamId
                        && s.RoundId == targetRound.Id
                        && s.Status != Domain.Scheduling.ReviewSessionStatuses.Cancelled,
                    cancellationToken);

            var carryOver = new MilestoneCarryOver
            {
                TargetRoundId = targetRound.Id,
                TeamId = source.TeamId,
                StudentId = input.StudentId,
                ItemKind = input.ItemKind,
                ItemCode = input.ItemCode,
                Reason = input.Reason,
                Status = isScheduled ? CarryOverStatuses.Scheduled : CarryOverStatuses.Pending,
                SourceDecisionId = input.SourceDecisionId,
                CreatedByUserId = userId,
            };

            db.MilestoneCarryOvers.Add(carryOver);
            created.Add(carryOver);
        }

        if (duplicates.Count > 0)
        {
            throw TriangulationErrors.CarryOverAlreadyExists(targetRound.Id, duplicates);
        }

        await db.SaveChangesAsync(cancellationToken);

        // Thư gửi SAU khi đã commit (CLAUDE.md §2.5), và một thư cho mỗi NHÓM chứ không cho mỗi
        // hạng mục: một nhóm có thể mang sang năm hạng mục, và năm thư về cùng một việc là năm thư
        // người nhận sẽ bỏ qua.
        foreach (var group in created.GroupBy(c => c.TeamId))
        {
            await notifier.NotifyCarryOverTransferredAsync(
                group.Key,
                targetRound.Id,
                group.Select(c => c.ItemCode).ToList(),
                cancellationToken);
        }

        return await reader.ReadAsync(targetRound.Id, status: null, cancellationToken);
    }
}
