namespace TriAssess.Application.Common.Abstractions;

/// <summary>
/// Hàng đợi việc chạy SAU khi response đã trả về — dùng bởi hai endpoint import bất đồng bộ
/// (api doc §1.10: endpoint chạy lâu phải trả <c>202</c> rồi client poll).
/// </summary>
/// <remarks>
/// <para>
/// Vì sao import phải bất đồng bộ: một file danh sách nhóm của cả kỳ có hàng trăm dòng, mỗi dòng
/// có thể tạo tài khoản và phân công. NFR-01 đặt trần p95 là 2 s cho đường ghi, nên việc đó không
/// thể nằm trong một request.
/// </para>
/// <para>
/// Có interface vì điều kiện (b) của CLAUDE.md §2.4: test tích hợp cần một hiện thực CHẠY NGAY để
/// assertion không phải chờ một tiến trình nền — xem <c>ImmediateBackgroundJobQueue</c>.
/// </para>
/// <para>
/// Việc trong hàng đợi nhận <see cref="IServiceProvider"/> của MỘT SCOPE RIÊNG, không dùng lại
/// scope của request: request đã kết thúc và <c>DbContext</c> của nó đã bị dispose.
/// </para>
/// </remarks>
public interface IBackgroundJobQueue
{
    /// <summary>Đẩy một việc vào hàng đợi. Trả về ngay, không chờ việc chạy.</summary>
    /// <param name="jobName">Tên để ghi log khi việc hỏng.</param>
    /// <param name="work">Việc cần làm, nhận scope riêng của nó.</param>
    ValueTask EnqueueAsync(string jobName, Func<IServiceProvider, CancellationToken, Task> work);
}
