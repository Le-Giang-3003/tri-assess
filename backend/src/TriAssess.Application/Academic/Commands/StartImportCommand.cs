using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TriAssess.Application.Academic.Common;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Common.Errors;
using TriAssess.Domain.Evidence;
using TriAssess.Domain.Academic;

namespace TriAssess.Application.Academic.Commands;

/// <summary>
/// FR-ACD-02 và FR-ACD-06 · Nhận file import, lưu lại, tạo bản ghi <c>ImportBatches</c> rồi XẾP
/// HÀNG việc xử lý — api doc §4.2. Trả <c>202 Accepted</c>, client poll
/// <c>GET /import-batches/{id}</c>.
/// </summary>
/// <param name="ImportType"><c>TeamList</c> (FR-ACD-02) hoặc <c>LecturerList</c> (FR-ACD-06).</param>
/// <param name="TermId">Bắt buộc với <c>TeamList</c>; danh sách giảng viên không thuộc kỳ nào.</param>
/// <param name="FileName">Tên file gốc — quyết định cách đọc, và được lưu để đối chiếu.</param>
/// <param name="Content">Nội dung file. Handler đọc hết rồi đóng.</param>
public sealed record StartImportCommand(
    string ImportType,
    int? TermId,
    string FileName,
    Stream Content) : IRequest<ImportBatchDto>;

internal sealed class StartImportCommandValidator : AbstractValidator<StartImportCommand>
{
    public StartImportCommandValidator()
    {
        RuleFor(x => x.ImportType)
            .Must(ImportTypes.IsValid)
            .WithMessage($"`importType` phải là một trong: {string.Join(", ", ImportTypes.All)}.");

        RuleFor(x => x.FileName)
            .NotEmpty().WithMessage("Thiếu tên file.")
            .MaximumLength(255).WithMessage("Tên file tối đa 255 ký tự.");

        // Trùng CHECK constraint của database có chủ ý: ở đây có thông điệp theo field.
        RuleFor(x => x.TermId)
            .NotNull()
            .When(x => x.ImportType == ImportTypes.TeamList)
            .WithMessage("Import danh sách nhóm phải thuộc một kỳ.");
    }
}

/// <summary>
/// FR-ACD-02, FR-ACD-06 · Lưu file gốc, tạo batch ở <c>Processing</c>, rồi đẩy việc xử lý vào
/// hàng đợi nền.
/// </summary>
/// <remarks>
/// <para>
/// Quy tắc: BR-20 (mọi tài khoản đến từ import) · NFR-07 (trần dung lượng file).
/// </para>
/// <para>
/// <b>Thứ tự ba bước là có lý do.</b> File được lưu TRƯỚC khi tạo batch, và batch được lưu TRƯỚC
/// khi xếp hàng: nếu đảo lại thì việc nền có thể chạy trước khi batch kịp commit và nó sẽ không
/// tìm thấy gì để làm. Đây cũng là lý do hàm này không mở transaction tường minh — việc nền phải
/// ĐỌC ĐƯỢC batch, nên batch phải commit xong trước khi hàng đợi được đẩy (CLAUDE.md §2.5: không
/// gọi dịch vụ ngoài trong transaction đang giữ khoá).
/// </para>
/// <para>
/// Lỗi: VALIDATION_FAILED · IMPORT_FILE_REQUIRED · PAYLOAD_TOO_LARGE ·
/// UNSUPPORTED_MEDIA_TYPE · NOT_FOUND · FORBIDDEN_ROLE.
/// </para>
/// </remarks>
public sealed class StartImportCommandHandler(
    IApplicationDbContext db,
    IImportFileStore fileStore,
    IBackgroundJobQueue jobQueue,
    ICurrentUser currentUser,
    IDateTimeProvider clock)
    : IRequestHandler<StartImportCommand, ImportBatchDto>
{
    /// <summary>
    /// Trần dung lượng file import. NFR-07 đặt trần 50 MB cho file minh chứng; một file danh sách
    /// lớn hơn thế gần như chắc chắn là file sai, nên dùng chung con số đó.
    /// </summary>
    private const long MaxFileBytes = ArtifactFileRules.MaxFileBytes;

    /// <summary>Phần mở rộng được hỗ trợ — khớp với <c>ISpreadsheetReader</c>.</summary>
    private static readonly string[] AllowedExtensions = [".xlsx", ".csv"];

    public async Task<ImportBatchDto> Handle(StartImportCommand request, CancellationToken cancellationToken)
    {
        var extension = Path.GetExtension(request.FileName).ToLowerInvariant();

        if (!AllowedExtensions.Contains(extension))
        {
            throw AcademicErrors.ImportFileUnsupported(
                string.IsNullOrEmpty(extension) ? "(không có)" : extension);
        }

        if (request.Content.CanSeek && request.Content.Length > MaxFileBytes)
        {
            throw AcademicErrors.ImportFileTooLarge(MaxFileBytes);
        }

        if (request.Content.CanSeek && request.Content.Length == 0)
        {
            throw AcademicErrors.ImportFileRequired();
        }

        if (request.TermId is not null
            && !await db.Terms.AnyAsync(t => t.Id == request.TermId, cancellationToken))
        {
            throw new NotFoundException("kỳ học", request.TermId);
        }

        var storageKey = await fileStore.SaveAsync(request.Content, request.FileName, cancellationToken);

        var batch = new ImportBatch
        {
            ImportType = request.ImportType,
            TermId = request.TermId,
            FileName = request.FileName,
            StorageKey = storageKey,
            ImportedByUserId = currentUser.RequireUserId(),
            Status = ImportBatchStatuses.Processing,
            CreatedAt = clock.UtcNow,
        };

        db.ImportBatches.Add(batch);
        await db.SaveChangesAsync(cancellationToken);

        var batchId = batch.Id;

        await jobQueue.EnqueueAsync(
            $"import-batch-{batchId}",
            (services, ct) => RunProcessorAsync(services, batchId, ct));

        return ImportBatchMapping.ToDto(batch);
    }

    /// <summary>
    /// Việc nền: lấy <see cref="ImportBatchProcessor"/> từ scope RIÊNG của nó. Không dùng lại
    /// service của request — request đã kết thúc và <c>DbContext</c> của nó đã bị dispose.
    /// </summary>
    private static Task RunProcessorAsync(
        IServiceProvider services,
        int importBatchId,
        CancellationToken cancellationToken) =>
        services.GetRequiredService<ImportBatchProcessor>().ProcessAsync(importBatchId, cancellationToken);
}

/// <summary>Map <c>ImportBatches</c> → DTO. Dùng bởi command tạo và query tra cứu.</summary>
public static class ImportBatchMapping
{
    public static ImportBatchDto ToDto(ImportBatch batch) => new()
    {
        Id = batch.Id,
        ImportType = batch.ImportType,
        TermId = batch.TermId,
        FileName = batch.FileName,
        Status = batch.Status,
        TotalRows = batch.TotalRows,
        SucceededRows = batch.SucceededRows,
        FailedRows = batch.FailedRows,
        Errors = ImportErrorDetails.Deserialize(batch.ErrorDetails)
            .Select(e => new ImportRowErrorDto
            {
                RowNumber = e.RowNumber,
                Code = e.Code,
                Message = e.Message,
            })
            .ToList(),
        CreatedAt = batch.CreatedAt,
        CompletedAt = batch.CompletedAt,
    };
}
