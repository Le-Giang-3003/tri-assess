using System.Data;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Common.Errors;
using TriAssess.Application.Registration.Common;
using TriAssess.Domain.Evidence;
using TriAssess.Domain.Registration;

namespace TriAssess.Application.Registration.Commands;

/// <summary>
/// FR-REG-01 · Nạp file phiếu đăng ký v1.0 của một nhóm — <c>docs/api/reg.md</c>.
/// </summary>
/// <param name="TeamId">Nhóm được nạp phiếu.</param>
/// <param name="FileName">Tên file gốc; quyết định phần mở rộng được phép.</param>
/// <param name="Content">Nội dung file. Handler đọc hết rồi đóng.</param>
/// <param name="Features">Tính năng của phiếu gốc. Thường RỖNG: trưởng nhóm khai ở bản sau (FR-REG-02).</param>
public sealed record LoadInitialRegistrationVersionCommand(
    int TeamId,
    string FileName,
    Stream Content,
    IReadOnlyList<RegisteredFeatureInput> Features) : IRequest<RegistrationVersionDetailDto>;

/// <summary>Một tính năng mà người gọi khai trong một phiên bản phiếu.</summary>
/// <param name="Code">Ví dụ <c>FR-07</c>. Duy nhất trong phiên bản; server lưu chữ hoa.</param>
/// <param name="Title">Viết theo hành vi của actor.</param>
/// <param name="ActorName">Actor thực hiện.</param>
/// <param name="Priority"><c>Must</c> · <c>Should</c> · <c>Nice</c>. Để trống thì là <c>Must</c>.</param>
/// <param name="IsOutOfScope">Mục được khai rõ là ngoài phạm vi.</param>
public sealed record RegisteredFeatureInput(
    string Code,
    string Title,
    string ActorName,
    string? Priority,
    bool IsOutOfScope);

/// <summary>
/// Hình dạng của MỘT tính năng. Validator riêng chứ không phải <c>ChildRules</c> lặp lại ở hai
/// command, vì FR-REG-01 và FR-REG-02 nhận cùng một hình dạng đầu vào.
/// </summary>
internal sealed class RegisteredFeatureInputValidator : AbstractValidator<RegisteredFeatureInput>
{
    public RegisteredFeatureInputValidator()
    {
        RuleFor(f => f.Code)
            .NotEmpty().WithMessage("Mã tính năng là bắt buộc.")
            .MaximumLength(20).WithMessage("Mã tính năng tối đa 20 ký tự.");

        RuleFor(f => f.Title)
            .NotEmpty().WithMessage("Tên tính năng là bắt buộc.")
            .MaximumLength(300).WithMessage("Tên tính năng tối đa 300 ký tự.");

        RuleFor(f => f.ActorName)
            .NotEmpty().WithMessage("Actor của tính năng là bắt buộc.")
            .MaximumLength(100).WithMessage("Tên actor tối đa 100 ký tự.");

        RuleFor(f => f.Priority)
            .Must(FeaturePriorities.IsValid)
            .When(f => f.Priority is not null)
            .WithMessage($"`priority` phải là một trong: {string.Join(", ", FeaturePriorities.All)}.");
    }
}

/// <summary>Mã tính năng không được trùng trong một phiên bản — khoá nghiệp vụ của bảng.</summary>
internal static class RegisteredFeatureInputRules
{
    public static bool HasDistinctCodes(IReadOnlyList<RegisteredFeatureInput>? features) =>
        features is null
        || features.Select(f => f.Code.Trim().ToUpperInvariant()).Distinct().Count() == features.Count;

    public const string DuplicateCodeMessage =
        "Mỗi mã tính năng chỉ được xuất hiện một lần trong một phiên bản.";
}

internal sealed class LoadInitialRegistrationVersionCommandValidator
    : AbstractValidator<LoadInitialRegistrationVersionCommand>
{
    public LoadInitialRegistrationVersionCommandValidator()
    {
        RuleFor(x => x.FileName)
            .NotEmpty().WithMessage("Thiếu tên file.")
            .MaximumLength(255).WithMessage("Tên file tối đa 255 ký tự.");

        RuleFor(x => x.Features)
            .Must(RegisteredFeatureInputRules.HasDistinctCodes)
            .WithMessage(RegisteredFeatureInputRules.DuplicateCodeMessage);

        RuleForEach(x => x.Features).SetValidator(new RegisteredFeatureInputValidator());
    }
}

/// <summary>
/// FR-REG-01 · Lưu file phiếu gốc, tạo bản v1.0 ở trạng thái <c>Approved</c> cùng tính năng nếu
/// người gọi có gửi, rồi trả về bản vừa tạo.
/// </summary>
/// <remarks>
/// <para>Quy tắc: BR-25 (v1.0 bất biến) · NFR-12 (SHA-256 của file minh chứng).
/// Lỗi: VALIDATION_FAILED · REGISTRATION_FILE_REQUIRED · PAYLOAD_TOO_LARGE ·
/// UNSUPPORTED_MEDIA_TYPE · REGISTRATION_INITIAL_VERSION_EXISTS · FORBIDDEN_ROLE ·
/// FORBIDDEN_ASSIGNMENT · NOT_FOUND · CONFLICT.</para>
/// <para>
/// <b>Vì sao v1.0 vào thẳng <c>Approved</c>.</b> Nó không phải thứ nhóm soạn trong hệ thống: nó
/// là tờ phiếu đã đăng ký với Nhà trường. Cho nó đi qua <c>Draft → Submitted → Approved</c> sẽ
/// giả vờ rằng GVHD đang duyệt nó lần đầu ở đây, trong khi việc đó đã xảy ra ngoài hệ thống.
/// </para>
/// <para>
/// <b>Vì sao không bắt khai tính năng.</b> GVHD hướng dẫn nhiều nhóm, và phiếu gốc thường chưa có
/// mã hay độ ưu tiên cho từng tính năng; chi tiết hoá danh sách đó là việc của nhóm ở bản v1.1.
/// Bản rỗng bị chặn ở chỗ nó gây hại: gửi GVHD (FR-REG-03) và chốt baseline (FR-REG-05).
/// </para>
/// <para>
/// <b>File được lưu TRƯỚC khi tạo bản ghi, và lưu ngoài transaction.</b> Ghi file là lời gọi ra
/// hạ tầng ngoài, nên nó không được nằm trong transaction đang giữ khoá (CLAUDE.md §2.5). Hệ quả
/// là một lần ghi thất bại ở bước sau để lại một file mồ côi trong kho — đó là đánh đổi có chủ ý,
/// xem ghi chú <c>ACID tradeoff</c> trong thân hàm.
/// </para>
/// </remarks>
public sealed class LoadInitialRegistrationVersionCommandHandler(
    IApplicationDbContext db,
    RegistrationAccess access,
    IRegistrationFormStore formStore,
    IDateTimeProvider clock)
    : IRequestHandler<LoadInitialRegistrationVersionCommand, RegistrationVersionDetailDto>
{
    public async Task<RegistrationVersionDetailDto> Handle(
        LoadInitialRegistrationVersionCommand request,
        CancellationToken cancellationToken)
    {
        await access.RequireTeamAsync(request.TeamId, cancellationToken);

        var lecturerId = await access.EnsureCanLoadInitialVersionAsync(
            request.TeamId, cancellationToken);

        RegistrationFormUpload.EnsureSupported(request.FileName);

        // Kiểm trước khi ghi file để không tạo file mồ côi trong trường hợp thường gặp nhất (nạp
        // hai lần). Lần kiểm thật nằm trong transaction dưới đây — đây chỉ là lối ra sớm.
        await EnsureNoInitialVersionAsync(request.TeamId, cancellationToken);

        // ACID tradeoff: file được ghi NGOÀI transaction — đổi lấy việc không giữ khoá dòng trong
        // lúc chờ I/O đĩa (hoặc blob storage khi deploy). Chấp nhận được vì hậu quả xấu nhất là
        // một file mồ côi mà không ai trỏ tới: nó không làm dữ liệu nửa vời, không ai nhìn thấy,
        // và khoá lưu trữ là GUID nên nó không chặn lần nạp sau. Chiều ngược lại — commit bản ghi
        // rồi mới ghi file — thì tệ hơn hẳn: một dòng Submitted trỏ tới file không tồn tại.
        var stored = await formStore.SaveAsync(request.Content, request.FileName, cancellationToken);

        RegistrationFormUpload.EnsureWithinSizeLimit(stored.SizeBytes);

        var versionId = await db.ExecuteInTransactionAsync(
            ct => CreateAsync(request, lecturerId, stored, ct),
            IsolationLevel.Serializable,
            cancellationToken);

        return (await db.RequireVersionAsync(versionId, cancellationToken)).ToDetailDto();
    }

    /// <remarks>
    /// Operation của <c>ExecuteInTransactionAsync</c> có thể được CHẠY LẠI sau deadlock, nên nó
    /// tự đọc trong thân mình mọi thứ nó cần (CLAUDE.md bẫy #9).
    /// </remarks>
    private async Task<int> CreateAsync(
        LoadInitialRegistrationVersionCommand request,
        int lecturerId,
        StoredRegistrationForm stored,
        CancellationToken cancellationToken)
    {
        await EnsureNoInitialVersionAsync(request.TeamId, cancellationToken);

        var now = clock.UtcNow;

        var version = new RegistrationFormVersion
        {
            TeamId = request.TeamId,
            Sequence = RegistrationVersionLabels.InitialSequence,
            VersionLabel = RegistrationVersionLabels.InitialLabel,
            Status = RegistrationVersionStatuses.Approved,
            FileName = request.FileName,
            StorageKey = stored.StorageKey,
            Sha256 = stored.Sha256,

            // Cùng một thời điểm cho cả gửi và duyệt: phiếu gốc không đi qua hai bước nào trong
            // hệ thống, và CHECK constraint đòi cả hai cột có giá trị khi Status = Approved.
            SubmittedAt = now,
            ApprovedAt = now,
            ApprovedByLecturerId = lecturerId,
        };

        foreach (var input in request.Features)
        {
            version.Features.Add(RegistrationFormUpload.ToFeature(input));
        }

        db.RegistrationFormVersions.Add(version);
        await db.SaveChangesAsync(cancellationToken);

        return version.Id;
    }

    private async Task EnsureNoInitialVersionAsync(int teamId, CancellationToken cancellationToken)
    {
        var existingLabel = await db.RegistrationFormVersions
            .Where(v => v.TeamId == teamId
                        && v.Sequence == RegistrationVersionLabels.InitialSequence)
            .Select(v => v.VersionLabel)
            .FirstOrDefaultAsync(cancellationToken);

        if (existingLabel is not null)
        {
            throw RegistrationErrors.InitialVersionExists(existingLabel);
        }
    }
}

/// <summary>
/// Luật về FILE phiếu đăng ký — dùng chung bởi FR-REG-01 (nạp v1.0) và FR-REG-03 (gửi GVHD).
/// </summary>
internal static class RegistrationFormUpload
{
    /// <summary>
    /// Trần dung lượng. NFR-07 đặt trần 50 MB cho file minh chứng; phiếu đăng ký là một tài liệu
    /// văn bản nên lớn hơn thế gần như chắc chắn là file sai, và dùng chung con số của NFR-07
    /// tránh việc có hai trần khác nhau cho hai loại file cùng là minh chứng.
    /// </summary>
    public const long MaxFileBytes = ArtifactFileRules.MaxFileBytes;

    /// <summary>Phiếu đăng ký là tài liệu văn bản — Database Design §4.1.</summary>
    public static readonly IReadOnlyList<string> AllowedExtensions = [".docx", ".pdf"];

    public static void EnsureSupported(string fileName)
    {
        var extension = Path.GetExtension(fileName).ToLowerInvariant();

        if (!AllowedExtensions.Contains(extension))
        {
            throw RegistrationErrors.FileUnsupported(extension);
        }
    }

    public static void EnsureWithinSizeLimit(long sizeBytes)
    {
        if (sizeBytes > MaxFileBytes) throw RegistrationErrors.FileTooLarge(MaxFileBytes);
    }

    /// <summary>Chuẩn hoá một tính năng người gọi gửi lên thành entity.</summary>
    public static RegisteredFeature ToFeature(RegisteredFeatureInput input) => new()
    {
        // Mã tính năng là khoá nghiệp vụ trong phiên bản và được gõ lại ở nhiều nơi (use case trỏ
        // tới nó), nên nó được chuẩn hoá chữ hoa — cùng cách Teams.ProjectCode được chuẩn hoá.
        Code = input.Code.Trim().ToUpperInvariant(),
        Title = input.Title.Trim(),
        ActorName = input.ActorName.Trim(),
        Priority = input.Priority ?? FeaturePriorities.Must,
        IsOutOfScope = input.IsOutOfScope,
    };
}
