using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Common.Errors;
using TriAssess.Application.Registration.Common;
using TriAssess.Domain.Registration;

namespace TriAssess.Application.Registration.Commands;

/// <summary>
/// FR-REG-04 · GVHD DUYỆT một phiên bản phiếu đã gửi — api doc §4.3.
/// </summary>
public sealed record ApproveRegistrationVersionCommand(int VersionId)
    : IRequest<RegistrationVersionDto>;

/// <summary>
/// FR-REG-04 · GVHD TRẢ LẠI một phiên bản phiếu đã gửi, kèm nhận xét BẮT BUỘC — api doc §4.3.
/// </summary>
/// <param name="VersionId">Phiên bản đang ở <c>Submitted</c>.</param>
/// <param name="Comment">
/// Nhận xét cho nhóm. Bắt buộc: nhóm phải biết phải sửa gì, và audit log chỉ giữ giá trị cũ/mới
/// chứ không giữ lời giải thích.
/// </param>
public sealed record ReturnRegistrationVersionCommand(int VersionId, string? Comment)
    : IRequest<RegistrationVersionDto>;

internal sealed class ReturnRegistrationVersionCommandValidator
    : AbstractValidator<ReturnRegistrationVersionCommand>
{
    public ReturnRegistrationVersionCommandValidator()
    {
        RuleFor(x => x.Comment)
            .MaximumLength(2000).WithMessage("Nhận xét tối đa 2000 ký tự.");
    }
}

/// <summary>
/// FR-REG-04 · Duyệt: đổi trạng thái sang <c>Approved</c> và ghi người duyệt cùng thời điểm.
/// </summary>
/// <remarks>
/// <para>Quy tắc: BR-01 (GVHD là phân công, không phải role).
/// Lỗi: REGISTRATION_VERSION_NOT_SUBMITTED · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT · NOT_FOUND.</para>
/// <para>
/// Người duyệt được ghi là CHÍNH người gọi, không phải GVHD chính của nhóm: BR-13 cho phép mỗi
/// nhóm hai GVHD, và ai duyệt thì người đó chịu trách nhiệm.
/// </para>
/// </remarks>
public sealed class ApproveRegistrationVersionCommandHandler(
    IApplicationDbContext db,
    ICurrentUser currentUser,
    IAssignmentGuard assignmentGuard,
    IDateTimeProvider clock)
    : IRequestHandler<ApproveRegistrationVersionCommand, RegistrationVersionDto>
{
    public async Task<RegistrationVersionDto> Handle(
        ApproveRegistrationVersionCommand request,
        CancellationToken cancellationToken)
    {
        var userId = currentUser.RequireUserId();
        var version = await db.RequireVersionAsync(request.VersionId, cancellationToken);

        await assignmentGuard.EnsureTeamSupervisorAsync(userId, version.TeamId, cancellationToken);

        RegistrationReviewRules.EnsureSubmitted(version);

        version.Status = RegistrationVersionStatuses.Approved;
        version.ApprovedByLecturerId = userId;
        version.ApprovedAt = clock.UtcNow;

        await db.SaveChangesAsync(cancellationToken);

        return (await db.RequireVersionAsync(version.Id, cancellationToken)).ToDetailDto().Version;
    }
}

/// <summary>
/// FR-REG-04 · Trả lại: đưa phiên bản về <c>Draft</c> và lưu nhận xét của GVHD.
/// </summary>
/// <remarks>
/// <para>Quy tắc: BR-01. Lỗi: VALIDATION_FAILED · REGISTRATION_RETURN_COMMENT_REQUIRED ·
/// REGISTRATION_VERSION_NOT_SUBMITTED · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT · NOT_FOUND.</para>
/// <para>
/// <b><c>SubmittedAt</c> được GIỮ NGUYÊN khi trả lại</b>, và đó là có chủ ý: nó là bằng chứng
/// rằng bản này đã từng được gửi, nên CHECK constraint của bảng dùng đúng cặp
/// <c>Draft + SubmittedAt IS NOT NULL</c> để ép phải có <c>ReturnComment</c>. Xoá
/// <c>SubmittedAt</c> sẽ làm một bản bị trả lại trông giống một bản chưa gửi lần nào.
/// </para>
/// <para>
/// Nhận xét bắt buộc được kiểm Ở ĐÂY chứ không chỉ ở validator, vì nó là một quy tắc nghiệp vụ
/// của FR-REG-04 với mã lỗi riêng — <c>REGISTRATION_RETURN_COMMENT_REQUIRED</c>, không phải
/// <c>VALIDATION_FAILED</c> chung (CLAUDE.md §3.2).
/// </para>
/// </remarks>
public sealed class ReturnRegistrationVersionCommandHandler(
    IApplicationDbContext db,
    ICurrentUser currentUser,
    IAssignmentGuard assignmentGuard)
    : IRequestHandler<ReturnRegistrationVersionCommand, RegistrationVersionDto>
{
    public async Task<RegistrationVersionDto> Handle(
        ReturnRegistrationVersionCommand request,
        CancellationToken cancellationToken)
    {
        var userId = currentUser.RequireUserId();
        var version = await db.RequireVersionAsync(request.VersionId, cancellationToken);

        await assignmentGuard.EnsureTeamSupervisorAsync(userId, version.TeamId, cancellationToken);

        RegistrationReviewRules.EnsureSubmitted(version);

        if (string.IsNullOrWhiteSpace(request.Comment))
        {
            throw RegistrationErrors.ReturnCommentRequired();
        }

        version.Status = RegistrationVersionStatuses.Draft;
        version.ReturnComment = request.Comment.Trim();

        await db.SaveChangesAsync(cancellationToken);

        return (await db.RequireVersionAsync(version.Id, cancellationToken)).ToDetailDto().Version;
    }
}

/// <summary>Phần dùng chung của hai lệnh FR-REG-04.</summary>
internal static class RegistrationReviewRules
{
    /// <summary>Chỉ bản đang <c>Submitted</c> mới duyệt hoặc trả lại được.</summary>
    public static void EnsureSubmitted(RegistrationFormVersion version)
    {
        if (version.Status != RegistrationVersionStatuses.Submitted)
        {
            throw RegistrationErrors.VersionNotSubmitted(version.Status);
        }
    }
}
