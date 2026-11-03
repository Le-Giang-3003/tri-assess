using Microsoft.EntityFrameworkCore;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Common.Errors;
using TriAssess.Domain.Academic;
using TriAssess.Domain.Evidence;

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
/// <b>Điều kiện này nay đã đọc được</b>: module EVD (<c>FR-EVD-05</c>) tạo ra
/// <c>Submissions.SealedAt</c>, nên <see cref="FindSealedAtAsync"/> truy vấn thật thay vì trả
/// <c>null</c> như lúc REG được hiện thực. Hợp đồng của <see cref="EnsureEditableAsync"/> và mã
/// lỗi <c>USE_CASES_LOCKED</c> không đổi — đúng như đã ghi khi đó.
/// </para>
/// <para>
/// <b>Vì sao là mốc Hội đồng 1.1 chứ không phải mốc gần nhất.</b> Sổ use case là căn cứ để Hội
/// đồng 1.1 xét điều kiện bảo vệ (BR-33: use case chỉ tính hoàn thành khi demo đạt). Sau khi bộ
/// minh chứng của mốc đó niêm phong, sửa sổ use case sẽ làm kết luận đã ra không còn giải thích
/// được bằng dữ liệu hiện tại.
/// </para>
/// </remarks>
public sealed class UseCaseEditWindow(IApplicationDbContext db)
{
    /// <summary>
    /// Thời điểm bộ minh chứng Hội đồng 1.1 của nhóm bị niêm phong, hoặc <c>null</c> nếu chưa.
    /// </summary>
    /// <remarks>
    /// Lấy <c>SealedAt</c> NHỎ NHẤT: một nhóm chỉ có một bộ minh chứng mỗi mốc, nhưng một kỳ có
    /// thể có nhiều mốc <c>EligibilityCommittee</c> (clone, thi lại), và cửa sổ phải đóng ở lần
    /// niêm phong ĐẦU TIÊN — sau đó mọi kết luận đã dựa trên sổ use case lúc ấy.
    /// </remarks>
    public async Task<DateTime?> FindSealedAtAsync(int teamId, CancellationToken cancellationToken)
    {
        var sealedAt = await db.Submissions
            .AsNoTracking()
            .Where(s => s.TeamId == teamId
                && s.Status == SubmissionStatuses.Sealed
                && s.Round.MilestoneType == MilestoneTypes.EligibilityCommittee)
            .Select(s => s.SealedAt)
            .ToListAsync(cancellationToken);

        return sealedAt.Count == 0 ? null : sealedAt.Min();
    }

    /// <summary>Ném <c>423 USE_CASES_LOCKED</c> nếu bộ minh chứng của Hội đồng 1.1 đã niêm phong.</summary>
    public async Task EnsureEditableAsync(int teamId, CancellationToken cancellationToken)
    {
        var sealedAt = await FindSealedAtAsync(teamId, cancellationToken);

        if (sealedAt is not null) throw RegistrationErrors.UseCasesLocked(sealedAt.Value);
    }
}
