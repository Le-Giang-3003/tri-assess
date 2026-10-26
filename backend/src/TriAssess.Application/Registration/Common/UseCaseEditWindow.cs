using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Common.Errors;

namespace TriAssess.Application.Registration.Common;

/// <summary>
/// FR-REG-06 · Cửa sổ sửa sổ use case: nhóm sửa được TỚI KHI bộ minh chứng của mốc
/// <c>EligibilityCommittee</c> (Hội đồng 1.1) bị niêm phong.
/// </summary>
/// <remarks>
/// <para>
/// Một service riêng chứ không phải một đoạn <c>if</c> trong từng handler, vì BỐN command của
/// FR-REG-06 và FR-REG-07 đọc cùng điều kiện này — tạo use case, sửa use case, GVHD xác nhận
/// hàng loạt, và gắn use case vào workflow.
/// </para>
/// <para>
/// <b>Hiện trạng: điều kiện này chưa đọc được, và nó được xử lý như một mục <i>Deferred</i>.</b>
/// Dữ liệu niêm phong nằm ở <c>Submissions.SealedAt</c> / <c>Submissions.Status = 'Sealed'</c>,
/// thuộc module EVD (<c>FR-EVD-05</c>), chưa hiện thực. Hai cách xử lý đều tệ theo một kiểu —
/// coi là ĐÃ niêm phong thì không nhóm nào khai được use case nào và cả pilot bị chặn; coi là
/// chưa niêm phong mà không nói gì thì lặng lẽ nói dối. Cách ở đây là cách thứ ba, giống
/// <c>RoundTransitionPreflight</c> của FR-ACD-08: <b>không chặn</b>, nhưng điều kiện được gom về
/// MỘT chỗ duy nhất và nói rõ nó chưa kiểm được — để khi EVD lên thì chỉ phần đọc dữ liệu trong
/// <see cref="FindSealedAtAsync"/> đổi, còn hợp đồng của <see cref="EnsureEditableAsync"/> và mã
/// lỗi <c>USE_CASES_LOCKED</c> giữ nguyên.
/// </para>
/// </remarks>
public sealed class UseCaseEditWindow(IApplicationDbContext db)
{
    /// <summary>
    /// Thời điểm bộ minh chứng Hội đồng 1.1 của nhóm bị niêm phong, hoặc <c>null</c> nếu chưa.
    /// </summary>
    /// <remarks>
    /// Khi làm module EVD, thay thân hàm bằng truy vấn thật: <c>Submissions</c> join
    /// <c>ReviewSessions</c> → <c>AssessmentRounds</c>, lọc
    /// <c>MilestoneType = EligibilityCommittee</c> và <c>Status = Sealed</c>, lấy <c>SealedAt</c>
    /// nhỏ nhất của nhóm. KHÔNG đổi chữ ký và KHÔNG bỏ hàm này đi.
    /// </remarks>
    public Task<DateTime?> FindSealedAtAsync(int teamId, CancellationToken cancellationToken)
    {
        // `db` và `teamId` chưa dùng được: bảng Submissions của EVD chưa tồn tại (xem ghi chú của
        // lớp). Giữ cả hai trong chữ ký để lần sửa khi EVD lên chỉ chạm vào thân hàm này.
        _ = db;
        _ = teamId;
        _ = cancellationToken;

        return Task.FromResult<DateTime?>(null);
    }

    /// <summary>Ném <c>423 USE_CASES_LOCKED</c> nếu bộ minh chứng của Hội đồng 1.1 đã niêm phong.</summary>
    public async Task EnsureEditableAsync(int teamId, CancellationToken cancellationToken)
    {
        var sealedAt = await FindSealedAtAsync(teamId, cancellationToken);

        if (sealedAt is not null) throw RegistrationErrors.UseCasesLocked(sealedAt.Value);
    }
}
