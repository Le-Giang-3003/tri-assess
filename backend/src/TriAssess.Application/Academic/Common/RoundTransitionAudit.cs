using System.Text.Json;
using TriAssess.Domain.Academic;
using TriAssess.Domain.SystemConfig;

namespace TriAssess.Application.Academic.Common;

/// <summary>
/// Dựng dòng <c>AuditLogs</c> cho một lần chuyển trạng thái mốc (FR-ACD-08, NFR-13).
/// </summary>
/// <remarks>
/// <para>
/// Vì sao cần dòng GHI TAY khi đã có <c>AuditLogInterceptor</c>: interceptor chỉ chụp được những
/// CỘT đổi, nên nó ghi đúng một việc — <c>Status</c> từ X sang Y. Nhưng FR-ACD-08 cần nhiều hơn
/// thế: LÝ DO của người thực hiện (bắt buộc với bước quay lui), và danh sách điều kiện CHƯA KIỂM
/// ĐƯỢC tại thời điểm chuyển. Không ghi hai thứ đó thì vài tháng sau không ai trả lời được câu
/// <i>"vì sao mốc này đã sang Submission khi lịch chưa công bố"</i>.
/// </para>
/// <para>
/// <c>UserId</c> và <c>IpAddress</c> do người gọi truyền vào thay vì lớp này tự lấy: nó là hàm
/// thuần, test được mà không cần dựng <c>ICurrentUser</c>.
/// </para>
/// </remarks>
public static class RoundTransitionAudit
{
    /// <summary>Dòng audit của một lần chuyển trạng thái.</summary>
    public static AuditLog Describe(
        AssessmentRound round,
        string from,
        string to,
        string? reason,
        IReadOnlyList<TransitionCheckDto> deferredChecks,
        IReadOnlyList<TransitionCheckDto> warningChecks,
        DateTime now,
        int? userId = null,
        string? ipAddress = null) => new()
    {
        UserId = userId,
        Action = AuditActions.RoundTransitioned,
        EntityType = nameof(AssessmentRound),
        EntityId = round.Id.ToString(),
        OldValues = JsonSerializer.Serialize(new { status = from }),
        NewValues = JsonSerializer.Serialize(new
        {
            status = to,
            reason = string.IsNullOrWhiteSpace(reason) ? null : reason.Trim(),
            milestoneType = round.MilestoneType,
            sequence = round.Sequence,
            // Tên field viết camelCase tường minh để khớp các field khác của chính object này;
            // anonymous type mặc định sẽ serialize thành PascalCase.
            deferredChecks = deferredChecks
                .Select(c => new { key = c.Key, pendingFunction = c.PendingFunction })
                .ToList(),

            // `detail` đi kèm chứ không chỉ `key`: giá trị của dòng audit này nằm ở DANH SÁCH nhóm
            // hay giảng viên còn thiếu, và danh sách đó chỉ sống trong `detail`. Đọc lại sau ba
            // tháng thì không truy vấn lại được — lúc đó dữ liệu đã đổi.
            warningChecks = warningChecks
                .Select(c => new { key = c.Key, detail = c.Detail })
                .ToList(),
        }),
        IpAddress = ipAddress,
        CreatedAt = now,
    };
}
