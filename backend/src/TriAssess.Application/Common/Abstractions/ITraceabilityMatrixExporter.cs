using TriAssess.Application.Registration.Common;

namespace TriAssess.Application.Common.Abstractions;

/// <summary>
/// Kết xuất ma trận truy vết ra tệp bảng tính (FR-REG-10, NFR-14).
/// </summary>
/// <remarks>
/// Có interface vì hiện thực phụ thuộc một thư viện của hạ tầng (ClosedXML) mà Application không
/// được biết, và vì unit test của <c>FR-REG-10</c> cần kiểm <i>nội dung</i> ma trận chứ không
/// phải byte của file xlsx — đúng cả hai điều kiện của CLAUDE.md §2.4.
/// </remarks>
public interface ITraceabilityMatrixExporter
{
    /// <summary>Dựng tệp <c>.xlsx</c> từ ma trận đã tính.</summary>
    ExportedFile Export(TraceabilityMatrixDto matrix);
}

/// <summary>Một tệp đã dựng trong bộ nhớ, sẵn sàng trả về qua HTTP.</summary>
/// <param name="FileName">Tên gợi ý cho người tải.</param>
/// <param name="ContentType">MIME type.</param>
/// <param name="Content">Nội dung tệp.</param>
public sealed record ExportedFile(string FileName, string ContentType, byte[] Content);
