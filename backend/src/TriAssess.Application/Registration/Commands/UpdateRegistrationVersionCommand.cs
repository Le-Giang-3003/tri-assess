using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Common.Errors;
using TriAssess.Application.Registration.Common;
using TriAssess.Domain.Registration;

namespace TriAssess.Application.Registration.Commands;

/// <summary>
/// FR-REG-02 · Leader sửa tính năng và Record of Changes của một bản <c>Draft</c> — api doc §4.3.
/// </summary>
/// <remarks>
/// PATCH: <c>null</c> = KHÔNG ĐỔI. Gửi <paramref name="Features"/> hoặc <paramref name="Changes"/>
/// là THAY CẢ TẬP đó. Cả hai là tập có khoá nghiệp vụ nội bộ (mã tính năng, số thứ tự dòng) và
/// phải hợp lệ như một tập, nên sửa lẻ từng phần tử sẽ luôn đi qua trạng thái không hợp lệ —
/// cùng lý do với <c>UpdateTeamCommand</c> của FR-ACD-03.
/// </remarks>
public sealed record UpdateRegistrationVersionCommand(
    int VersionId,
    IReadOnlyList<RegisteredFeatureInput>? Features,
    IReadOnlyList<RegistrationChangeInput>? Changes) : IRequest<RegistrationVersionDetailDto>;

/// <summary>Một dòng Record of Changes mà người gọi gửi lên.</summary>
/// <param name="ChangeType"><c>Added</c> · <c>Modified</c> · <c>Deleted</c>.</param>
/// <param name="Description">Một thay đổi phạm vi có nghĩa.</param>
/// <param name="ReasonActionItemId">Mục cần xử lý của Review 1 đã gây ra thay đổi.</param>
/// <param name="Reference">Căn cứ dạng chữ khi thay đổi không đến từ một mục cần xử lý.</param>
public sealed record RegistrationChangeInput(
    string ChangeType,
    string Description,
    int? ReasonActionItemId,
    string? Reference);

internal sealed class RegistrationChangeInputValidator : AbstractValidator<RegistrationChangeInput>
{
    public RegistrationChangeInputValidator()
    {
        RuleFor(c => c.ChangeType)
            .Must(RegistrationChangeTypes.IsValid)
            .WithMessage(
                $"`changeType` phải là một trong: {string.Join(", ", RegistrationChangeTypes.All)}.");

        RuleFor(c => c.Description)
            .NotEmpty().WithMessage("Mô tả thay đổi là bắt buộc.")
            .MaximumLength(1000).WithMessage("Mô tả thay đổi tối đa 1000 ký tự.");

        RuleFor(c => c.Reference)
            .MaximumLength(200).WithMessage("Căn cứ tối đa 200 ký tự.");

        RuleFor(c => c.ReasonActionItemId)
            .GreaterThan(0)
            .When(c => c.ReasonActionItemId is not null)
            .WithMessage("`reasonActionItemId` phải là một id dương.");
    }
}

internal sealed class UpdateRegistrationVersionCommandValidator
    : AbstractValidator<UpdateRegistrationVersionCommand>
{
    public UpdateRegistrationVersionCommandValidator()
    {
        RuleFor(x => x.Features)
            .NotEmpty()
            .When(x => x.Features is not null)
            .WithMessage("Gửi `features` thì phải có ít nhất một tính năng — phiếu không có tính "
                         + "năng nào thì chuỗi truy vết không có gì để bắt đầu.");

        RuleFor(x => x.Features)
            .Must(RegisteredFeatureInputRules.HasDistinctCodes)
            .When(x => x.Features is { Count: > 0 })
            .WithMessage(RegisteredFeatureInputRules.DuplicateCodeMessage);

        RuleForEach(x => x.Features).SetValidator(new RegisteredFeatureInputValidator());
        RuleForEach(x => x.Changes).SetValidator(new RegistrationChangeInputValidator());
    }
}

/// <summary>
/// FR-REG-02 · Thay tập tính năng và tập Record of Changes của một bản <c>Draft</c>, sau khi xác
/// nhận bản đó còn sửa được và mỗi dòng thay đổi đều có căn cứ.
/// </summary>
/// <remarks>
/// <para>Quy tắc: BR-05 · BR-25. Lỗi: VALIDATION_FAILED ·
/// REGISTRATION_INITIAL_VERSION_IMMUTABLE · REGISTRATION_VERSION_NOT_DRAFT ·
/// REGISTRATION_CHANGE_REASON_REQUIRED · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT · NOT_FOUND.</para>
/// <para>
/// <b>Hai mã lỗi khác nhau cho hai lý do không sửa được</b>, và đừng gộp: bản v1.0 KHÔNG BAO GIỜ
/// sửa được (<c>423</c>, BR-25 — vô ích để thử lại), còn bản đã gửi thì chỉ tạm thời không sửa
/// được (<c>409</c> — GVHD trả lại là sửa được tiếp). Frontend phản ứng khác nhau với hai trường
/// hợp đó (CLAUDE.md §3.2).
/// </para>
/// <para>
/// Tập tính năng được thay bằng cách GỘP theo mã, không xoá sạch rồi thêm lại: <c>UseCases</c>
/// trỏ tới <c>RegisteredFeatures.Id</c>, nên xoá-rồi-thêm sẽ gỡ mọi use case khỏi tính năng của
/// nó (khoá ngoại là <c>SetNull</c>) và làm đứt chuỗi truy vết của FR-REG-10. Record of Changes
/// thì thay sạch được, vì không bảng nào trỏ tới nó.
/// </para>
/// <para>
/// Không mở transaction tường minh: cả hàm là một lần <c>SaveChangesAsync</c> trên dữ liệu của
/// một phiên bản, và EF đã bọc nó trong một transaction (CLAUDE.md §2.5).
/// </para>
/// </remarks>
public sealed class UpdateRegistrationVersionCommandHandler(
    IApplicationDbContext db,
    ICurrentUser currentUser,
    IAssignmentGuard assignmentGuard)
    : IRequestHandler<UpdateRegistrationVersionCommand, RegistrationVersionDetailDto>
{
    public async Task<RegistrationVersionDetailDto> Handle(
        UpdateRegistrationVersionCommand request,
        CancellationToken cancellationToken)
    {
        var userId = currentUser.RequireUserId();
        var version = await db.RequireVersionAsync(request.VersionId, cancellationToken);

        await assignmentGuard.EnsureTeamLeaderAsync(userId, version.TeamId, cancellationToken);

        EnsureEditable(version);

        if (request.Changes is not null)
        {
            EnsureEveryChangeHasReason(request.Changes);
            await EnsureReasonActionItemsResolveAsync(
                request.Changes, version.TeamId, cancellationToken);
        }

        if (request.Features is not null) ApplyFeatures(version, request.Features);
        if (request.Changes is not null) ApplyChanges(version, request.Changes);

        await db.SaveChangesAsync(cancellationToken);

        return (await db.RequireVersionAsync(version.Id, cancellationToken)).ToDetailDto();
    }

    /// <summary>Bản v1.0 bất biến (<c>423</c>); bản không còn <c>Draft</c> thì tạm khoá (<c>409</c>).</summary>
    internal static void EnsureEditable(RegistrationFormVersion version)
    {
        if (version.IsInitialVersion) throw RegistrationErrors.InitialVersionImmutable();

        if (version.Status != RegistrationVersionStatuses.Draft)
        {
            throw RegistrationErrors.VersionNotDraft(version.Status);
        }
    }

    /// <summary>
    /// FR-REG-02 · Mỗi dòng phải gắn với một action item hoặc ghi một căn cứ khác.
    /// </summary>
    /// <remarks>
    /// Kiểm ở đây thay vì chỉ dựa vào CHECK constraint vì thông điệp phải nói RÕ DÒNG NÀO sai —
    /// một lỗi database chỉ nói "CHECK constraint failed" thì nhóm không biết sửa dòng nào
    /// (CLAUDE.md §3.2).
    /// </remarks>
    private static void EnsureEveryChangeHasReason(IReadOnlyList<RegistrationChangeInput> changes)
    {
        for (var index = 0; index < changes.Count; index++)
        {
            var change = changes[index];

            if (change.ReasonActionItemId is null && string.IsNullOrWhiteSpace(change.Reference))
            {
                throw RegistrationErrors.ChangeReasonRequired(index + 1);
            }
        }
    }

    /// <summary>
    /// FR-REG-02 · Mỗi <c>reasonActionItemId</c> phải là một mục cần xử lý THẬT của CHÍNH nhóm này.
    /// </summary>
    /// <remarks>
    /// Khoá ngoại tới <c>ActionItems</c> chỉ bảo đảm mục tồn tại; nó không chặn một nhóm dẫn chứng
    /// mục cần xử lý của nhóm khác, nên phép kiểm theo nhóm phải ở tầng Application. Nối qua
    /// <c>MilestoneDecisions</c> vì <c>ActionItems</c> chỉ biết quyết định, còn quyết định mới biết
    /// nhóm. Lỗi: REGISTRATION_CHANGE_REASON_NOT_FOUND.
    /// </remarks>
    private async Task EnsureReasonActionItemsResolveAsync(
        IReadOnlyList<RegistrationChangeInput> changes,
        int teamId,
        CancellationToken cancellationToken)
    {
        var referenced = changes
            .Select(c => c.ReasonActionItemId)
            .Where(id => id is not null)
            .Select(id => id!.Value)
            .Distinct()
            .ToList();

        if (referenced.Count == 0) return;

        var ownedByTeam = await (
            from item in db.ActionItems
            join decision in db.MilestoneDecisions on item.DecisionId equals decision.Id
            where referenced.Contains(item.Id) && decision.TeamId == teamId
            select item.Id).ToListAsync(cancellationToken);

        for (var index = 0; index < changes.Count; index++)
        {
            var actionItemId = changes[index].ReasonActionItemId;

            if (actionItemId is not null && !ownedByTeam.Contains(actionItemId.Value))
            {
                throw RegistrationErrors.ChangeReasonNotFound(index + 1, actionItemId.Value);
            }
        }
    }

    /// <summary>Gộp tập tính năng theo MÃ: giữ cái cũ, thêm cái mới, bỏ cái không còn.</summary>
    private void ApplyFeatures(
        RegistrationFormVersion version,
        IReadOnlyList<RegisteredFeatureInput> inputs)
    {
        foreach (var input in inputs)
        {
            var code = input.Code.Trim().ToUpperInvariant();
            var existing = version.Features.FirstOrDefault(f => f.Code == code);

            if (existing is null)
            {
                version.Features.Add(RegistrationFormUpload.ToFeature(input));
                continue;
            }

            existing.Title = input.Title.Trim();
            existing.ActorName = input.ActorName.Trim();
            existing.Priority = input.Priority ?? existing.Priority;
            existing.IsOutOfScope = input.IsOutOfScope;
        }

        var kept = inputs.Select(f => f.Code.Trim().ToUpperInvariant()).ToHashSet();

        db.RegisteredFeatures.RemoveRange(
            version.Features.Where(f => !kept.Contains(f.Code)).ToList());
    }

    /// <summary>
    /// Ghi lại Record of Changes theo đúng thứ tự người gọi gửi: dòng thứ <c>i</c> của request
    /// thành dòng <c>Sequence = i + 1</c>.
    /// </summary>
    /// <remarks>
    /// Gộp theo <c>Sequence</c> chứ KHÔNG xoá sạch rồi thêm lại, dù không bảng nào trỏ tới các
    /// dòng này: khoá nghiệp vụ <c>(FormVersionId, Sequence)</c> là unique, và EF không bảo đảm
    /// mọi lệnh DELETE được gửi trước mọi lệnh INSERT trong cùng một <c>SaveChangesAsync</c> —
    /// nên "xoá dòng 1..3 rồi thêm dòng 1..2" có thể nổ vì trùng khoá. Gộp thì mỗi dòng chỉ bị
    /// UPDATE, và phần thừa ở cuối mới bị xoá.
    /// </remarks>
    private void ApplyChanges(
        RegistrationFormVersion version,
        IReadOnlyList<RegistrationChangeInput> inputs)
    {
        for (var index = 0; index < inputs.Count; index++)
        {
            var input = inputs[index];
            var sequence = index + 1;
            var reference = string.IsNullOrWhiteSpace(input.Reference) ? null : input.Reference.Trim();
            var existing = version.Changes.FirstOrDefault(c => c.Sequence == sequence);

            if (existing is null)
            {
                version.Changes.Add(new RegistrationFormChange
                {
                    Sequence = sequence,
                    ChangeType = input.ChangeType,
                    Description = input.Description.Trim(),
                    ReasonActionItemId = input.ReasonActionItemId,
                    Reference = reference,
                });

                continue;
            }

            existing.ChangeType = input.ChangeType;
            existing.Description = input.Description.Trim();
            existing.ReasonActionItemId = input.ReasonActionItemId;
            existing.Reference = reference;
        }

        db.RegistrationFormChanges.RemoveRange(
            version.Changes.Where(c => c.Sequence > inputs.Count).ToList());
    }
}
