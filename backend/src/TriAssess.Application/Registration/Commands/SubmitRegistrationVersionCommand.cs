using FluentValidation;
using MediatR;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Common.Errors;
using TriAssess.Application.Registration.Common;
using TriAssess.Domain.Registration;

namespace TriAssess.Application.Registration.Commands;

/// <summary>
/// FR-REG-03 · Leader gửi một phiên bản phiếu cho GVHD, kèm FILE — api doc §4.3.
/// </summary>
/// <param name="VersionId">Phiên bản đang ở <c>Draft</c>.</param>
/// <param name="FileName">Tên file gốc. Chỉ nhận <c>.docx</c> và <c>.pdf</c>.</param>
/// <param name="Content">Nội dung file. Handler đọc hết rồi đóng.</param>
public sealed record SubmitRegistrationVersionCommand(
    int VersionId,
    string FileName,
    Stream Content) : IRequest<RegistrationVersionDto>;

internal sealed class SubmitRegistrationVersionCommandValidator
    : AbstractValidator<SubmitRegistrationVersionCommand>
{
    public SubmitRegistrationVersionCommandValidator()
    {
        RuleFor(x => x.FileName)
            .NotEmpty().WithMessage("Thiếu tên file.")
            .MaximumLength(255).WithMessage("Tên file tối đa 255 ký tự.");
    }
}

/// <summary>
/// FR-REG-03 · Lưu file, tính SHA-256, rồi chuyển phiên bản sang <c>Submitted</c>.
/// </summary>
/// <remarks>
/// <para>Quy tắc: BR-05 (chỉ leader) · NFR-12 (toàn vẹn file minh chứng).
/// Lỗi: VALIDATION_FAILED · REGISTRATION_FILE_REQUIRED · PAYLOAD_TOO_LARGE ·
/// UNSUPPORTED_MEDIA_TYPE · REGISTRATION_INITIAL_VERSION_IMMUTABLE ·
/// REGISTRATION_VERSION_NOT_DRAFT · REGISTRATION_FEATURES_REQUIRED · FORBIDDEN_ROLE ·
/// FORBIDDEN_ASSIGNMENT · NOT_FOUND.</para>
/// <para>
/// <b>Vì sao bắt buộc có file và lưu SHA-256.</b> GVHD duyệt một TÀI LIỆU, không duyệt một hàng
/// dữ liệu; và nhiều tháng sau, câu hỏi <i>"bản GVHD duyệt có đúng là bản nhóm gửi không"</i>
/// chỉ trả lời được bằng mã băm. Đó là NFR-12, và nó cũng là lý do CHECK constraint của bảng
/// không cho một dòng <c>Submitted</c> nào thiếu ba cột <c>FileName</c>, <c>StorageKey</c>,
/// <c>Sha256</c>.
/// </para>
/// <para>
/// <b>Gửi lại KHÔNG xoá <c>ReturnComment</c>.</b> Nhận xét cũ là lý do bản trước bị trả lại, và
/// nó vẫn đúng với lịch sử — xoá nó đi là làm mất câu trả lời cho "lần trước GVHD yêu cầu gì".
/// </para>
/// <para>
/// Không mở transaction tường minh: file được ghi TRƯỚC (gọi hạ tầng ngoài không nằm trong
/// transaction — CLAUDE.md §2.5), rồi một lần <c>SaveChangesAsync</c> duy nhất đổi trạng thái.
/// </para>
/// </remarks>
public sealed class SubmitRegistrationVersionCommandHandler(
    IApplicationDbContext db,
    ICurrentUser currentUser,
    IAssignmentGuard assignmentGuard,
    IRegistrationFormStore formStore,
    IDateTimeProvider clock)
    : IRequestHandler<SubmitRegistrationVersionCommand, RegistrationVersionDto>
{
    public async Task<RegistrationVersionDto> Handle(
        SubmitRegistrationVersionCommand request,
        CancellationToken cancellationToken)
    {
        var userId = currentUser.RequireUserId();
        var version = await db.RequireVersionAsync(request.VersionId, cancellationToken);

        await assignmentGuard.EnsureTeamLeaderAsync(userId, version.TeamId, cancellationToken);

        UpdateRegistrationVersionCommandHandler.EnsureEditable(version);

        if (version.Features.Count == 0) throw RegistrationErrors.FeaturesRequired(version.VersionLabel);

        RegistrationFormUpload.EnsureSupported(request.FileName);

        // ACID tradeoff: file ghi ngoài transaction — cùng lý do và cùng hậu quả chấp nhận được
        // như LoadInitialRegistrationVersionCommandHandler (file mồ côi, không ai trỏ tới).
        var stored = await formStore.SaveAsync(request.Content, request.FileName, cancellationToken);

        RegistrationFormUpload.EnsureWithinSizeLimit(stored.SizeBytes);

        version.FileName = request.FileName;
        version.StorageKey = stored.StorageKey;
        version.Sha256 = stored.Sha256;
        version.SubmittedAt = clock.UtcNow;
        version.Status = RegistrationVersionStatuses.Submitted;

        await db.SaveChangesAsync(cancellationToken);

        return (await db.RequireVersionAsync(version.Id, cancellationToken)).ToDetailDto().Version;
    }
}
