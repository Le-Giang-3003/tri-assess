namespace TriAssess.Domain.Common;

/// <summary>
/// Bảng mà API cho sửa kèm <c>If-Match</c>: có một concurrency token được tăng ở mỗi lần ghi, nên
/// người lưu sau trên dữ liệu cũ nhận <c>409 CONFLICT</c> thay vì ghi đè âm thầm
/// (<c>docs/api/README.md</c> §1.8).
/// </summary>
/// <remarks>
/// <para>
/// <b>Vì sao là <c>int</c> chứ không phải <c>rowversion</c> của SQL Server</b>, dù Database Design
/// §0 viết <c>rowversion</c>: provider SQLite — thứ cả hai bộ test chạy trên — KHÔNG sinh giá trị
/// cho cột <c>rowversion</c>, nên cột luôn <c>NULL</c> và điều kiện <c>WHERE RowVersion IS NULL</c>
/// luôn đúng. Hệ quả là mọi test về <c>409</c> sẽ XANH trong khi production thì không, đúng loại
/// lỗi mà quy ước "dùng SQLite chứ không dùng InMemory" được đặt ra để tránh (CLAUDE.md §4.1).
/// </para>
/// <para>
/// Một <c>int</c> do <c>ConcurrencyTokenInterceptor</c> tăng cho ra cùng ngữ nghĩa trên cả hai
/// provider: EF đưa giá trị CŨ vào <c>WHERE</c> và ném <c>DbUpdateConcurrencyException</c> khi
/// không khớp. Chỗ lệch với tài liệu được ghi ở Database Design §15.
/// </para>
/// </remarks>
public interface IVersioned
{
    /// <summary>Token tăng dần. Client gửi lại qua <c>If-Match</c>; đừng gán tay trong handler.</summary>
    int RowVersion { get; set; }
}
