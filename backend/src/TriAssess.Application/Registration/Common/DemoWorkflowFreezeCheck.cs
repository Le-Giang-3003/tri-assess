using Microsoft.EntityFrameworkCore;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Common.Errors;
using TriAssess.Domain.Registration;

namespace TriAssess.Application.Registration.Common;

/// <summary>
/// BR-26 · Kiểm danh sách demo workflow của một nhóm có đủ điều kiện CHỐT chưa, và liệt kê thứ
/// còn thiếu (FR-REG-08, FR-REG-09).
/// </summary>
/// <remarks>
/// <para>
/// Dùng chung bởi <c>GET /teams/{id}/demo-workflows</c> (để màn hình của leader thấy ngay còn
/// thiếu gì) và <c>POST /teams/{id}/demo-workflows/freeze</c> (để chốt). Một service duy nhất vì
/// hai chỗ đó phải cho CÙNG một câu trả lời — nếu danh sách nói "đủ" mà lệnh chốt lại từ chối thì
/// không ai tin được màn hình. Cùng lý do với <c>RoundTransitionPreflight</c> của FR-ACD-08.
/// </para>
/// <para>
/// <b>Luật chỉ áp LÚC CHỐT.</b> Nhóm phải tạo được workflow thứ nhất trước khi có workflow thứ
/// tư, nên "ít nhất 4" không phải điều kiện của <c>POST</c> từng workflow. Trần "nhiều nhất 7"
/// thì áp ngay khi tạo, vì tạo cái thứ tám là chắc chắn sai và báo sớm thì nhóm không mất công.
/// </para>
/// <para>
/// <b>Phủ main actor là CẢNH BÁO, không chặn</b> (BR-26 ghi rõ "cảnh báo nếu thiếu"): tên actor ở
/// phiếu đăng ký và tên actor nhóm ghi trong workflow là chữ người gõ, nên so khớp chúng không
/// bao giờ đủ chắc để từ chối một lệnh chốt.
/// </para>
/// </remarks>
public sealed class DemoWorkflowFreezeCheck(IApplicationDbContext db)
{
    /// <summary>Danh sách workflow của nhóm kèm trạng thái chốt, blocker và cảnh báo actor.</summary>
    public async Task<DemoWorkflowSetDto> InspectAsync(int teamId, CancellationToken cancellationToken)
    {
        var workflows = await db.DemoWorkflows
            .AsNoTracking()
            .Where(w => w.TeamId == teamId)
            .Include(w => w.UseCaseLinks)
            .ThenInclude(l => l.UseCase)
            .OrderBy(w => w.SortOrder)
            .ThenBy(w => w.Code)
            .ToListAsync(cancellationToken);

        return new DemoWorkflowSetDto
        {
            TeamId = teamId,
            Workflows = workflows.Select(RegistrationProjections.ToDto).ToList(),

            // Chốt là thao tác trên CẢ TẬP, nên "đã chốt" nghĩa là mọi workflow đều có FrozenAt.
            // Lấy giá trị nhỏ nhất để trả về đúng thời điểm của lần chốt đó.
            FrozenAt = workflows.Count > 0 && workflows.All(w => w.IsFrozen)
                ? workflows.Min(w => w.FrozenAt)
                : null,

            MinWorkflows = DemoWorkflowRules.MinWorkflows,
            MaxWorkflows = DemoWorkflowRules.MaxWorkflows,
            FreezeBlockers = FindFreezeBlockers(workflows),
            UncoveredActors = await FindUncoveredActorsAsync(teamId, workflows, cancellationToken),
        };
    }

    /// <summary>
    /// Ném <c>DEMO_WORKFLOWS_NOT_READY_TO_FREEZE</c> nếu danh sách chưa thoả BR-26.
    /// </summary>
    public static void EnsureReadyToFreeze(IReadOnlyList<DemoWorkflow> workflows)
    {
        var blockers = FindFreezeBlockers(workflows);

        if (blockers.Count > 0) throw RegistrationErrors.DemoWorkflowsNotReadyToFreeze(blockers);
    }

    /// <summary>Những điều kiện của BR-26 mà danh sách hiện tại chưa thoả.</summary>
    public static IReadOnlyList<string> FindFreezeBlockers(IReadOnlyList<DemoWorkflow> workflows)
    {
        var blockers = new List<string>();

        if (workflows.Count < DemoWorkflowRules.MinWorkflows)
        {
            blockers.Add(
                $"Cần ít nhất {DemoWorkflowRules.MinWorkflows} demo workflow, hiện có {workflows.Count}.");
        }

        if (workflows.Count > DemoWorkflowRules.MaxWorkflows)
        {
            blockers.Add(
                $"Không được quá {DemoWorkflowRules.MaxWorkflows} demo workflow, hiện có {workflows.Count}.");
        }

        if (workflows.Count > 0 && !workflows.Any(w => w.HasExceptionBranch))
        {
            blockers.Add(
                "Cần ít nhất một workflow đi NHÁNH NGOẠI LỆ: hội đồng phải thấy hệ thống xử lý "
                + "trường hợp sai, không chỉ đường đi thuận lợi.");
        }

        // Workflow không bao phủ use case nào làm đứt chuỗi truy vết: FR-REG-10 đi từ tính năng
        // qua use case rồi mới tới workflow, nên một workflow rỗng sẽ không bao giờ xuất hiện
        // trong ma trận, và thời gian demo của nó không chứng minh được gì.
        var empty = workflows
            .Where(w => w.UseCaseLinks.Count == 0)
            .Select(w => w.Code)
            .OrderBy(code => code, StringComparer.Ordinal)
            .ToList();

        if (empty.Count > 0)
        {
            blockers.Add($"Các workflow sau chưa bao phủ use case nào: {string.Join(", ", empty)}.");
        }

        return blockers;
    }

    /// <summary>
    /// Main actor của phiên bản phiếu mới nhất mà chưa workflow nào có — cảnh báo của BR-26.
    /// </summary>
    private async Task<IReadOnlyList<string>> FindUncoveredActorsAsync(
        int teamId,
        IReadOnlyList<DemoWorkflow> workflows,
        CancellationToken cancellationToken)
    {
        // So với bản baseline khi đã có, vì đó là phạm vi chính thức; chưa có baseline thì so với
        // bản mới nhất, để cảnh báo vẫn hữu ích trong lúc nhóm đang soạn.
        var sourceVersionId = await db.RegistrationFormVersions
            .Where(v => v.TeamId == teamId)
            .OrderByDescending(v => v.Status == RegistrationVersionStatuses.Baseline)
            .ThenByDescending(v => v.Sequence)
            .Select(v => (int?)v.Id)
            .FirstOrDefaultAsync(cancellationToken);

        if (sourceVersionId is null) return [];

        var declaredActors = await db.RegisteredFeatures
            .Where(f => f.FormVersionId == sourceVersionId && !f.IsOutOfScope)
            .Select(f => f.ActorName)
            .Distinct()
            .ToListAsync(cancellationToken);

        var coveredActors = workflows
            .SelectMany(w => DemoWorkflowRules.ParseActors(w.Actors))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        return declaredActors
            .Where(actor => !coveredActors.Contains(actor))
            .OrderBy(actor => actor, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }
}
