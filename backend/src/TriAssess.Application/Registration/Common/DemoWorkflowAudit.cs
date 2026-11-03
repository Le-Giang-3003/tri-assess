using System.Text.Json;
using TriAssess.Domain.Registration;
using TriAssess.Domain.SystemConfig;

namespace TriAssess.Application.Registration.Common;

/// <summary>
/// Dựng dòng <c>AuditLogs</c> cho hai thao tác của FR-REG-09 mà interceptor không ghi đủ
/// (NFR-13).
/// </summary>
/// <remarks>
/// <para>
/// <c>AuditLogInterceptor</c> chỉ chụp được những CỘT đổi của từng dòng. Với FR-REG-09 thế là
/// chưa đủ ở hai chỗ:
/// </para>
/// <para>
/// • <b>Chốt danh sách</b> là thao tác trên cả tập. Interceptor sẽ ghi n dòng <c>Update</c> rời
/// rạc, mỗi dòng nói "FrozenAt từ null thành T" — không dòng nào nói rằng đó là MỘT lần chốt,
/// gồm những workflow nào, và lúc đó danh sách có mấy workflow.
/// </para>
/// <para>
/// • <b>Sửa sau khi chốt</b> cần CĂN CỨ của người sửa. Tiêu chí chấp nhận của FR-REG-09 ghi đúng
/// chữ "thay đổi sau khi chốt được ghi vào audit log", và điều đáng ghi không phải "tiêu đề đổi
/// từ A sang B" — interceptor đã có — mà là vì sao GVHD cho đổi.
/// </para>
/// <para>
/// Hàm thuần, nhận <c>userId</c>, <c>ipAddress</c> và <c>now</c> từ người gọi, nên test được mà
/// không cần dựng <c>ICurrentUser</c> — cùng khuôn với <c>RoundTransitionAudit</c> của FR-ACD-08.
/// </para>
/// </remarks>
public static class DemoWorkflowAudit
{
    /// <summary>Dòng audit của một lần CHỐT danh sách workflow của một nhóm.</summary>
    public static AuditLog DescribeFreeze(
        int teamId,
        IReadOnlyList<DemoWorkflow> workflows,
        DateTime frozenAt,
        DateTime now,
        int? userId = null,
        string? ipAddress = null) => new()
    {
        UserId = userId,
        Action = AuditActions.DemoWorkflowsFrozen,

        // Thực thể bị tác động là NHÓM, không phải một workflow: đây là một lần chốt của cả tập.
        EntityType = "DemoWorkflowSet",
        EntityId = teamId.ToString(),
        NewValues = JsonSerializer.Serialize(new
        {
            teamId,
            frozenAt,
            workflowCount = workflows.Count,
            workflows = workflows
                .OrderBy(w => w.SortOrder)
                .Select(w => new
                {
                    id = w.Id,
                    code = w.Code,
                    hasExceptionBranch = w.HasExceptionBranch,
                    useCaseCount = w.UseCaseLinks.Count,
                })
                .ToList(),
        }),
        IpAddress = ipAddress,
        CreatedAt = now,
    };

    /// <summary>Dòng audit của một lần SỬA một workflow đã chốt, kèm căn cứ của người sửa.</summary>
    public static AuditLog DescribeChangeAfterFreeze(
        DemoWorkflow workflow,
        string changeNote,
        DateTime now,
        int? userId = null,
        string? ipAddress = null) => new()
    {
        UserId = userId,
        Action = AuditActions.DemoWorkflowChangedAfterFreeze,
        EntityType = nameof(DemoWorkflow),
        EntityId = workflow.Id.ToString(),
        NewValues = JsonSerializer.Serialize(new
        {
            teamId = workflow.TeamId,
            code = workflow.Code,
            frozenAt = workflow.FrozenAt,
            changeNote = changeNote.Trim(),
        }),
        IpAddress = ipAddress,
        CreatedAt = now,
    };
}
