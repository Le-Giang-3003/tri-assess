using MediatR;
using TriAssess.Application.Analytics.Common;

namespace TriAssess.Application.Analytics.Queries;

/// <summary>
/// FR-ANL-04 · Cảnh báo sớm của một nhóm trước một mốc — <c>docs/api/anl.md</c>.
/// </summary>
/// <remarks>
/// <para>
/// Ưu tiên <i>Should</i>, không phải <i>Must</i>: hệ thống vẫn chạy đúng mà không có nó. Nó tồn
/// tại để nhóm sửa được TRƯỚC buổi hội đồng thay vì biết lý do trượt sau đó.
/// </para>
/// <para>
/// <b>Cảnh báo không phải phán định</b> (BR-08). Mỗi dòng trả về mang số đo được VÀ ngưỡng đã so,
/// nên nhóm kiểm chứng và phản biện được. Không cảnh báo nào ghi vào <c>ClaimObservations</c> —
/// quan sát Industry là việc của FR-TRI-01, và một cảnh báo tự biến thành quan sát sẽ là công cụ
/// tự kết luận.
/// </para>
/// </remarks>
public sealed record GetEarlyWarningsQuery(int TeamId, int RoundId) : IRequest<EarlyWarningSetDto>;

/// <summary>
/// FR-ANL-04 · Tra ngưỡng từ khung của mốc, tính số đo, rồi chạy bốn quy tắc.
/// </summary>
/// <remarks>
/// <para>Quy tắc: NFR-05 · NFR-21 (ngưỡng từ khung, không hard-code) · BR-08 · BR-33 · BR-34.
/// Lỗi: NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT · FORBIDDEN_BEFORE_JUDGMENT_LOCK.</para>
/// <para>
/// Dùng chung <see cref="AnalyticsAccess.EnsureCanReadTeamAnalyticsAsync"/> với dashboard: cảnh
/// báo được dựng trên đúng những số đo của dashboard, nên cho phép đọc cái này mà chặn cái kia sẽ
/// là một lỗ của BR-31.
/// </para>
/// <para>
/// Quy tắc nào thiếu ngưỡng thì bị BỎ QUA im lặng trong danh sách <c>warnings</c>, nhưng
/// <c>evaluatedAgainstFrameworkCode</c> cho người đọc biết khung nào đã được tra — một danh sách
/// rỗng vì mốc chưa gắn khung nhìn khác hẳn một danh sách rỗng vì nhóm đang ổn.
/// </para>
/// </remarks>
public sealed class GetEarlyWarningsQueryHandler(
    AnalyticsAccess access,
    EarlyWarningReader reader)
    : IRequestHandler<GetEarlyWarningsQuery, EarlyWarningSetDto>
{
    public async Task<EarlyWarningSetDto> Handle(
        GetEarlyWarningsQuery request,
        CancellationToken cancellationToken)
    {
        await access.RequireTeamAsync(request.TeamId, cancellationToken);
        await access.EnsureCanReadTeamAnalyticsAsync(request.TeamId, cancellationToken);

        return await reader.ReadAsync(request.TeamId, request.RoundId, cancellationToken);
    }
}
