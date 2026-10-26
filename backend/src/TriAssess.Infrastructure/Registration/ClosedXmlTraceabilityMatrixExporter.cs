using ClosedXML.Excel;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Registration.Common;

namespace TriAssess.Infrastructure.Registration;

/// <summary>
/// Kết xuất ma trận truy vết ra <c>.xlsx</c> bằng ClosedXML — hiện thực của
/// <see cref="ITraceabilityMatrixExporter"/> (FR-REG-10, NFR-14).
/// </summary>
/// <remarks>
/// <para>
/// Ba sheet, và sự tách đó là có chủ ý: <b>Tổng hợp</b> là thứ hội đồng đọc trước (bao nhiêu
/// tính năng chưa chứng minh được), <b>Ma trận</b> là bảng phẳng một dòng cho mỗi cặp use case ×
/// workflow để lọc và pivot được trong Excel, còn <b>Chưa hoàn thành</b> là đúng danh sách mà
/// FR-REG-10 yêu cầu nêu riêng. Dồn cả ba vào một sheet thì bảng vừa phải đọc vừa phải lọc, và
/// không ai làm được việc nào.
/// </para>
/// <para>
/// Dùng chung ClosedXML với <c>SpreadsheetReader</c> của FR-ACD-02 (<c>Directory.Packages.props</c>),
/// nên không thêm dependency mới.
/// </para>
/// </remarks>
public sealed class ClosedXmlTraceabilityMatrixExporter : ITraceabilityMatrixExporter
{
    private const string ContentType =
        "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

    public ExportedFile Export(TraceabilityMatrixDto matrix)
    {
        using var workbook = new XLWorkbook();

        WriteSummarySheet(workbook, matrix);
        WriteMatrixSheet(workbook, matrix);
        WriteIncompleteSheet(workbook, matrix);

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);

        var fileName =
            $"traceability-{matrix.ProjectCode}-{matrix.GeneratedAt:yyyyMMdd-HHmm}.xlsx";

        return new ExportedFile(fileName, ContentType, stream.ToArray());
    }

    private static void WriteSummarySheet(XLWorkbook workbook, TraceabilityMatrixDto matrix)
    {
        var sheet = workbook.Worksheets.Add("Tổng hợp");
        var summary = matrix.Summary;

        var rows = new (string Label, object? Value)[]
        {
            ("Mã đề tài", matrix.ProjectCode),
            ("Phiên bản phiếu dùng để dựng", matrix.SourceVersionLabel ?? "(chưa có phiếu nào)"),
            ("Bản baseline", matrix.BaselineVersionLabel ?? "(chưa chốt baseline)"),
            ("Thời điểm xuất (UTC)", matrix.GeneratedAt.ToString("yyyy-MM-dd HH:mm:ss")),
            (string.Empty, null),
            ("Tổng số tính năng", summary.FeatureCount),
            ("Tính năng trong phạm vi", summary.InScopeFeatureCount),
            ("Tính năng chưa có use case nào", summary.FeaturesWithoutUseCase),
            ("Tính năng chưa có use case hoàn thành", summary.FeaturesWithoutCompletedUseCase),
            (string.Empty, null),
            ("Tổng số use case", summary.UseCaseCount),
            ("Use case đã hoàn thành (demo đạt)", summary.CompletedUseCaseCount),
            ("Nhóm khai xong nhưng demo chưa xác nhận", summary.ClaimedButNotVerifiedCount),
            ("Use case chưa gắn tính năng", matrix.UnlinkedUseCases.Count),
            (string.Empty, null),
            ("Tổng số demo workflow", summary.WorkflowCount),
            ("Workflow đã chốt", summary.FrozenWorkflowCount),
        };

        for (var index = 0; index < rows.Length; index++)
        {
            var (label, value) = rows[index];
            var row = index + 1;

            sheet.Cell(row, 1).Value = label;
            sheet.Cell(row, 1).Style.Font.Bold = true;

            if (value is not null) sheet.Cell(row, 2).Value = XLCellValue.FromObject(value);
        }

        sheet.Column(1).AdjustToContents();
        sheet.Column(2).AdjustToContents();
    }

    /// <summary>
    /// Bảng PHẲNG: mỗi dòng là một cặp (tính năng, use case, workflow). Tính năng chưa có use
    /// case, và use case chưa có workflow, vẫn có một dòng với các ô trống — nếu bỏ chúng đi thì
    /// đúng những lỗ hổng của chuỗi truy vết lại là thứ không xuất hiện trong bản xuất.
    /// </summary>
    private static void WriteMatrixSheet(XLWorkbook workbook, TraceabilityMatrixDto matrix)
    {
        var sheet = workbook.Worksheets.Add("Ma trận");

        string[] headers =
        [
            "Mã tính năng", "Tên tính năng", "Actor", "Độ ưu tiên", "Ngoài phạm vi",
            "Mã use case", "Tên use case", "Trạng thái nhóm khai", "GVHD xác nhận",
            "Kết quả demo", "Bằng chứng AI", "Hoàn thành (BR-33)",
            "Mã workflow", "Tiêu đề workflow", "Kết quả demo workflow", "Workflow đã chốt",
        ];

        for (var column = 0; column < headers.Length; column++)
        {
            sheet.Cell(1, column + 1).Value = headers[column];
            sheet.Cell(1, column + 1).Style.Font.Bold = true;
        }

        var row = 2;

        foreach (var feature in matrix.Features)
        {
            if (feature.UseCases.Count == 0)
            {
                WriteFeatureCells(sheet, row, feature);
                row++;
                continue;
            }

            foreach (var useCase in feature.UseCases)
            {
                row = WriteUseCaseRows(sheet, row, feature, useCase);
            }
        }

        foreach (var useCase in matrix.UnlinkedUseCases)
        {
            row = WriteUseCaseRows(sheet, row, feature: null, useCase);
        }

        sheet.SheetView.FreezeRows(1);
        sheet.RangeUsed()?.SetAutoFilter();
        sheet.Columns().AdjustToContents();
    }

    private static int WriteUseCaseRows(
        IXLWorksheet sheet,
        int row,
        TraceabilityFeatureDto? feature,
        TraceabilityUseCaseDto useCase)
    {
        if (useCase.Workflows.Count == 0)
        {
            if (feature is not null) WriteFeatureCells(sheet, row, feature);
            WriteUseCaseCells(sheet, row, useCase);
            return row + 1;
        }

        foreach (var workflow in useCase.Workflows)
        {
            if (feature is not null) WriteFeatureCells(sheet, row, feature);
            WriteUseCaseCells(sheet, row, useCase);

            sheet.Cell(row, 13).Value = workflow.Code;
            sheet.Cell(row, 14).Value = workflow.Title;
            sheet.Cell(row, 15).Value = workflow.DemoResult;
            sheet.Cell(row, 16).Value = workflow.FrozenAt is null ? "Chưa" : "Đã chốt";

            row++;
        }

        return row;
    }

    private static void WriteFeatureCells(IXLWorksheet sheet, int row, TraceabilityFeatureDto feature)
    {
        sheet.Cell(row, 1).Value = feature.Code;
        sheet.Cell(row, 2).Value = feature.Title;
        sheet.Cell(row, 3).Value = feature.ActorName;
        sheet.Cell(row, 4).Value = feature.Priority;
        sheet.Cell(row, 5).Value = feature.IsOutOfScope ? "Có" : "Không";
    }

    private static void WriteUseCaseCells(IXLWorksheet sheet, int row, TraceabilityUseCaseDto useCase)
    {
        sheet.Cell(row, 6).Value = useCase.Code;
        sheet.Cell(row, 7).Value = useCase.Name;
        sheet.Cell(row, 8).Value = useCase.TeamStatus;
        sheet.Cell(row, 9).Value = useCase.SupervisorConfirmedAt is null
            ? "Chưa"
            : useCase.SupervisorConfirmedAt.Value.ToString("yyyy-MM-dd HH:mm");
        sheet.Cell(row, 10).Value = useCase.DemoResult;
        sheet.Cell(row, 11).Value = useCase.AiCodeEvidence;
        sheet.Cell(row, 12).Value = useCase.IsCompleted
            ? "Có"
            : useCase.IsContradictedByDemo
                ? "Không — demo phủ định lời khai"
                : useCase.IsClaimedButNotVerified
                    ? "Không — nhóm khai xong, demo chưa xác nhận"
                    : "Không";
    }

    /// <summary>
    /// Đúng danh sách mà FR-REG-10 yêu cầu nêu riêng: tính năng baseline TRONG PHẠM VI mà chưa có
    /// use case nào hoàn thành.
    /// </summary>
    private static void WriteIncompleteSheet(XLWorkbook workbook, TraceabilityMatrixDto matrix)
    {
        var sheet = workbook.Worksheets.Add("Chưa hoàn thành");

        string[] headers =
            ["Mã tính năng", "Tên tính năng", "Actor", "Độ ưu tiên", "Số use case", "Tình trạng"];

        for (var column = 0; column < headers.Length; column++)
        {
            sheet.Cell(1, column + 1).Value = headers[column];
            sheet.Cell(1, column + 1).Style.Font.Bold = true;
        }

        var row = 2;

        foreach (var feature in matrix.Features.Where(f => !f.IsOutOfScope && !f.HasCompletedUseCase))
        {
            sheet.Cell(row, 1).Value = feature.Code;
            sheet.Cell(row, 2).Value = feature.Title;
            sheet.Cell(row, 3).Value = feature.ActorName;
            sheet.Cell(row, 4).Value = feature.Priority;
            sheet.Cell(row, 5).Value = feature.UseCases.Count;
            sheet.Cell(row, 6).Value = feature.UseCases.Count == 0
                ? "Chưa có use case nào"
                : "Có use case nhưng chưa cái nào demo đạt";

            row++;
        }

        sheet.SheetView.FreezeRows(1);
        sheet.Columns().AdjustToContents();
    }
}
