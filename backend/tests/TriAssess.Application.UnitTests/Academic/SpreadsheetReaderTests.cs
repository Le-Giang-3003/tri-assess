using System.Text;
using ClosedXML.Excel;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Common.Errors;
using TriAssess.Infrastructure.Imports;

namespace TriAssess.Application.UnitTests.Academic;

/// <summary>
/// <c>SpreadsheetReader</c> — đọc file <c>.xlsx</c> và <c>.csv</c> cho FR-ACD-02 và FR-ACD-06.
/// </summary>
/// <remarks>
/// Test ở đây là về ĐỊNH DẠNG FILE, không về nghiệp vụ nhập liệu: số dòng phải đúng như người dùng
/// thấy trong Excel, ô có ngoặc kép phải giữ được dấu phẩy, và dòng rỗng ở cuối file không được
/// biến thành hàng trăm dòng lỗi.
/// </remarks>
public sealed class SpreadsheetReaderTests
{
    private readonly SpreadsheetReader _reader = new();

    private SpreadsheetTable ReadCsv(string content, string fileName = "danh-sach.csv")
    {
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes(content));
        return _reader.Read(stream, fileName);
    }

    [Fact]
    public void Doc_CSV_chuan_hoa_ten_cot_va_dem_dong_nhu_nguoi_dung_thay()
    {
        var table = ReadCsv("""
            Student Code,Full_Name,E-Mail
            SE000001,Nguyễn Văn An,an@fpt.edu.vn
            SE000002,Trần Thị Bình,binh@fpt.edu.vn
            """);

        table.Headers.Should().Equal(["studentcode", "fullname", "email"]);
        table.Rows.Should().HaveCount(2);

        table.Rows[0].RowNumber.Should().Be(2, "dòng 1 là tiêu đề");
        table.Rows[0].Value("studentCode").Should().Be("SE000001");
        table.Rows[0].Value("fullName").Should().Be("Nguyễn Văn An");
        table.Rows[1].RowNumber.Should().Be(3);
    }

    [Fact]
    public void O_co_ngoac_kep_giu_duoc_dau_phay_va_dau_ngoac_kep_thoat()
    {
        var table = ReadCsv(
            "projectCode,nameEn\n"
            + "FA26SE121,\"TriAssess, hệ thống \"\"đánh giá\"\" đồ án\"\n");

        table.Rows.Should().ContainSingle();
        table.Rows[0].Value("nameEn").Should().Be("TriAssess, hệ thống \"đánh giá\" đồ án");
    }

    [Fact]
    public void Dong_rong_bi_bo_qua_chu_khong_thanh_dong_loi()
    {
        var table = ReadCsv("email,fullName\na@fpt.edu.vn,A\n,\n\nb@fpt.edu.vn,B\n");

        table.Rows.Should().HaveCount(2, "file Excel người dùng lưu thường có dòng rỗng ở cuối");
        table.Rows.Select(r => r.Value("email")).Should().Equal(["a@fpt.edu.vn", "b@fpt.edu.vn"]);
    }

    [Fact]
    public void O_rong_tra_null_chu_khong_tra_chuoi_rong()
    {
        var table = ReadCsv("email,department\na@fpt.edu.vn,\n");

        table.Rows[0].Value("department").Should().BeNull();
        table.Rows[0].Has("department").Should().BeFalse();
        table.Rows[0].Has("email").Should().BeTrue();
    }

    [Fact]
    public void Cot_khong_co_trong_file_tra_null_chu_khong_nem_loi()
    {
        var table = ReadCsv("email\na@fpt.edu.vn\n");

        table.Rows[0].Value("cohort").Should().BeNull(
            "cột tuỳ chọn vắng mặt là chuyện thường của file import");
    }

    [Fact]
    public void Dong_cuoi_khong_co_ky_tu_xuong_dong_van_duoc_doc()
    {
        var table = ReadCsv("email,fullName\na@fpt.edu.vn,A");

        table.Rows.Should().ContainSingle().Which.Value("fullName").Should().Be("A");
    }

    [Fact]
    public void File_CSV_rong_tra_bang_rong_chu_khong_nem_loi()
    {
        var table = ReadCsv(string.Empty);

        table.Headers.Should().BeEmpty();
        table.Rows.Should().BeEmpty();
    }

    [Fact]
    public void Doc_xlsx_lay_sheet_dau_tien_va_so_dong_thuc_trong_sheet()
    {
        using var workbook = new XLWorkbook();
        var sheet = workbook.AddWorksheet("Danh sách");

        sheet.Cell(1, 1).Value = "Student Code";
        sheet.Cell(1, 2).Value = "Full Name";
        sheet.Cell(2, 1).Value = "SE000001";
        sheet.Cell(2, 2).Value = "Nguyễn Văn An";
        sheet.Cell(3, 1).Value = "SE000002";
        sheet.Cell(3, 2).Value = "Trần Thị Bình";

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        stream.Position = 0;

        var table = _reader.Read(stream, "danh-sach.xlsx");

        table.Headers.Should().Equal(["studentcode", "fullname"]);
        table.Rows.Should().HaveCount(2);
        table.Rows[0].RowNumber.Should().Be(2);
        table.Rows[0].Value("studentCode").Should().Be("SE000001");
        table.Rows[1].Value("fullName").Should().Be("Trần Thị Bình");
    }

    [Fact]
    public void Phan_mo_rong_khong_ho_tro_thi_bi_415()
    {
        using var stream = new MemoryStream([1, 2, 3]);

        var act = () => _reader.Read(stream, "danh-sach.pdf");

        var error = act.Should().Throw<UnsupportedMediaTypeException>();
        error.Which.StatusCode.Should().Be(415);
        error.Which.Code.Should().Be(ErrorCodes.UnsupportedMediaType);
    }
}
