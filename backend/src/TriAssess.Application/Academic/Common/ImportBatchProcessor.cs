using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Common.Errors;
using TriAssess.Domain.Academic;

namespace TriAssess.Application.Academic.Common;

/// <summary>
/// Chạy MỘT lần import đã được xếp hàng: đọc lại file đã lưu, giao cho trình nhập tương ứng, rồi
/// kết toán bản ghi <c>ImportBatches</c> (FR-ACD-02, FR-ACD-06).
/// </summary>
/// <remarks>
/// <para>
/// Chạy NGOÀI request (api doc §1.10), nên nó không được ném lỗi ra ngoài: không có ai nhận lỗi
/// đó. Mọi thất bại được ghi vào chính bản ghi <c>ImportBatches</c> — đó là nơi client đang poll.
/// </para>
/// <para>
/// <b>ACID tradeoff:</b> việc đọc file và ghi dữ liệu KHÔNG nằm trong transaction với request đã
/// trả <c>202</c> — đổi lấy việc endpoint import không giữ kết nối hàng chục giây và không phá
/// ngưỡng NFR-01. Chỗ bị tách ra được làm IDEMPOTENT: mọi dòng khớp theo khoá nghiệp vụ (email, mã
/// sinh viên, mã giảng viên, mã đề tài), nên chạy lại cùng một file không sinh bản ghi trùng, và
/// một lần hỏng giữa đường được sửa bằng cách import lại chính file đó.
/// </para>
/// </remarks>
public sealed class ImportBatchProcessor(
    IApplicationDbContext db,
    ISpreadsheetReader spreadsheetReader,
    IImportFileStore fileStore,
    LecturerListImporter lecturerImporter,
    TeamListImporter teamImporter,
    IDateTimeProvider clock,
    ILogger<ImportBatchProcessor> logger)
{
    /// <summary>Xử lý một batch đang ở <c>Processing</c>. Không ném lỗi ra ngoài.</summary>
    public async Task ProcessAsync(int importBatchId, CancellationToken cancellationToken)
    {
        var batch = await db.ImportBatches
            .FirstOrDefaultAsync(b => b.Id == importBatchId, cancellationToken);

        if (batch is null)
        {
            logger.LogError("Không tìm thấy ImportBatch {ImportBatchId} để xử lý.", importBatchId);
            return;
        }

        // Gọi lại một batch đã kết toán là dấu hiệu hàng đợi chạy hai lần. Không xử lý lại: lần
        // chạy trước đã ghi dữ liệu và số liệu, chạy lại sẽ làm số dòng thành công sai.
        if (batch.Status != ImportBatchStatuses.Processing)
        {
            logger.LogWarning(
                "ImportBatch {ImportBatchId} đã ở trạng thái {Status}, bỏ qua.",
                importBatchId, batch.Status);

            return;
        }

        try
        {
            var outcome = await RunAsync(batch, cancellationToken);

            batch.TotalRows = outcome.TotalRows;
            batch.SucceededRows = outcome.SucceededRows;
            batch.FailedRows = outcome.FailedRows;
            batch.ErrorDetails = ImportErrorDetails.Serialize(outcome.Errors);

            // `Completed` nghĩa là ĐÃ CHẠY HẾT FILE, không nghĩa là mọi dòng đều vào được — đó
            // chính là yêu cầu "dòng hợp lệ vẫn được import" của FR-ACD-02.
            batch.Status = ImportBatchStatuses.Completed;
        }
        catch (AppException exception)
        {
            // Lỗi của CẢ FILE: thiếu cột bắt buộc, file không đọc được. Không dòng nào vào được,
            // và lý do phải đến được với người gọi qua endpoint tra cứu trạng thái.
            Fail(batch, exception.Code, exception.Detail ?? exception.Title);

            logger.LogWarning(
                exception,
                "ImportBatch {ImportBatchId} thất bại: {Code}", importBatchId, exception.Code);
        }
        catch (Exception exception)
        {
            Fail(batch, ErrorCodes.InternalError, "Lỗi hệ thống khi xử lý file. Hãy thử import lại.");

            logger.LogError(
                exception, "ImportBatch {ImportBatchId} thất bại vì lỗi không lường trước.", importBatchId);
        }

        batch.CompletedAt = clock.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
    }

    private async Task<ImportOutcome> RunAsync(ImportBatch batch, CancellationToken cancellationToken)
    {
        await using var content = await fileStore.OpenAsync(batch.StorageKey, cancellationToken);
        var table = spreadsheetReader.Read(content, batch.FileName);

        if (table.Rows.Count == 0) throw AcademicErrors.ImportFileEmpty();

        return batch.ImportType switch
        {
            ImportTypes.LecturerList =>
                await lecturerImporter.ImportAsync(table, cancellationToken),

            ImportTypes.TeamList =>
                await teamImporter.ImportAsync(
                    // CHECK constraint của database bảo đảm TeamList luôn có TermId.
                    batch.TermId!.Value, batch.Id, table, cancellationToken),

            _ => throw new BadRequestException(
                ErrorCodes.Unprocessable,
                "Loại import không hỗ trợ",
                $"ImportType = {batch.ImportType}."),
        };
    }

    /// <summary>
    /// Đánh dấu batch thất bại, và ghi lý do vào <c>ErrorDetails</c> dưới CÙNG hình dạng với lỗi
    /// theo dòng — frontend chỉ phải đọc một cấu trúc.
    /// </summary>
    private static void Fail(ImportBatch batch, string code, string message)
    {
        batch.Status = ImportBatchStatuses.Failed;
        batch.SucceededRows = 0;
        batch.FailedRows = 0;

        // RowNumber = 0 nghĩa là "lỗi của cả file, không của dòng nào".
        batch.ErrorDetails = ImportErrorDetails.Serialize([new ImportRowError(0, code, message)]);
    }
}
