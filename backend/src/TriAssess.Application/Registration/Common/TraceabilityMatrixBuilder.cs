using Microsoft.EntityFrameworkCore;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Common.Errors;
using TriAssess.Domain.Registration;

namespace TriAssess.Application.Registration.Common;

/// <summary>
/// FR-REG-10 · Dựng ma trận truy vết của một nhóm: tính năng baseline → use case → demo workflow
/// → kết quả demo, cùng danh sách tính năng <b>chưa có use case hoàn thành</b>.
/// </summary>
/// <remarks>
/// <para>
/// Một service riêng vì nó được dùng ở hai endpoint (xem và xuất xlsx) và vì nó là thứ trả lời
/// câu hỏi trung tâm của hướng dẫn v1.3 §01: nhóm đã hứa gì, và trong đó cái nào đã chứng minh
/// được. Dồn nó vào một handler sẽ làm bản xuất và bản xem lệch nhau ngay lần sửa đầu tiên.
/// </para>
/// <para>
/// <b>Hoàn thành là theo BR-33, không theo lời khai của nhóm.</b> Cả ma trận gọi
/// <see cref="UseCaseCompletion"/>, nên nó không bao giờ đếm một use case mà nhóm khai
/// <c>Completed</c> trong khi demo chưa xác nhận. Khoảng cách giữa hai thứ đó được nêu riêng ở
/// <c>claimedButNotVerifiedCount</c> — đó mới là con số hội đồng cần nhìn.
/// </para>
/// <para>
/// <b>Khi nhóm chưa chốt baseline</b>, ma trận dựng trên phiên bản phiếu mới nhất và
/// <c>baselineVersionLabel</c> là <c>null</c>. Từ chối dựng sẽ làm nhóm mất đúng công cụ cần dùng
/// trong lúc đang chuẩn bị baseline; nhưng nói rằng đó là baseline thì sai, nên hai field được
/// tách ra và frontend hiển thị rõ ma trận đang dựa trên bản nào.
/// </para>
/// <para>
/// <b>Use case nối với tính năng theo MÃ, không theo id.</b> Mỗi phiên bản phiếu chép tính năng
/// thành dòng mới (FR-REG-02), nên <c>UseCase.FeatureId</c> có thể còn trỏ dòng của bản cũ.
/// </para>
/// </remarks>
public sealed class TraceabilityMatrixBuilder(IApplicationDbContext db, IDateTimeProvider clock)
{
    /// <summary>Ma trận truy vết của một nhóm.</summary>
    /// <exception cref="NotFoundException">Nhóm không tồn tại.</exception>
    public async Task<TraceabilityMatrixDto> BuildAsync(int teamId, CancellationToken cancellationToken)
    {
        var team = await db.Teams
            .AsNoTracking()
            .Where(t => t.Id == teamId)
            .Select(t => new { t.Id, t.ProjectCode })
            .FirstOrDefaultAsync(cancellationToken)
            ?? throw new NotFoundException("nhóm", teamId);

        // Baseline khi đã có, bản mới nhất khi chưa — xem ghi chú của lớp.
        var sourceVersion = await db.RegistrationFormVersions
            .AsNoTracking()
            .Where(v => v.TeamId == teamId)
            .OrderByDescending(v => v.Status == RegistrationVersionStatuses.Baseline)
            .ThenByDescending(v => v.Sequence)
            .Select(v => new { v.Id, v.VersionLabel, v.Status })
            .FirstOrDefaultAsync(cancellationToken);

        List<RegisteredFeature> features = sourceVersion is null
            ? []
            : await db.RegisteredFeatures
                .AsNoTracking()
                .Where(f => f.FormVersionId == sourceVersion.Id)
                .OrderBy(f => f.Code)
                .ToListAsync(cancellationToken);

        var useCases = await db.UseCases
            .AsNoTracking()
            .Where(u => u.TeamId == teamId)
            .Include(u => u.Feature)
            .Include(u => u.WorkflowLinks)
            .ThenInclude(l => l.Workflow)
            .OrderBy(u => u.Code)
            .ToListAsync(cancellationToken);

        var workflowCount = await db.DemoWorkflows
            .CountAsync(w => w.TeamId == teamId, cancellationToken);

        var frozenWorkflowCount = await db.DemoWorkflows
            .CountAsync(w => w.TeamId == teamId && w.FrozenAt != null, cancellationToken);

        var byFeatureCode = useCases.ToLookup(u => u.Feature?.Code);

        var featureRows = features
            .Select(feature => BuildFeatureRow(feature, byFeatureCode[feature.Code].ToList()))
            .ToList();

        // Gồm cả use case của tính năng đã bị bỏ khỏi phiếu: nó phải hiện ra để nhóm gắn lại.
        var unlinked = useCases
            .Where(u => features.All(f => f.Code != u.Feature?.Code))
            .Select(ToUseCaseRow)
            .ToList();

        return new TraceabilityMatrixDto
        {
            TeamId = team.Id,
            ProjectCode = team.ProjectCode,
            BaselineVersionLabel = sourceVersion?.Status == RegistrationVersionStatuses.Baseline
                ? sourceVersion.VersionLabel
                : null,
            SourceVersionLabel = sourceVersion?.VersionLabel,
            GeneratedAt = clock.UtcNow,
            Features = featureRows,
            UnlinkedUseCases = unlinked,
            Summary = Summarize(featureRows, useCases, workflowCount, frozenWorkflowCount),
        };
    }

    private static TraceabilityFeatureDto BuildFeatureRow(
        RegisteredFeature feature,
        IReadOnlyList<UseCase> useCases) => new()
    {
        FeatureId = feature.Id,
        Code = feature.Code,
        Title = feature.Title,
        ActorName = feature.ActorName,
        Priority = feature.Priority,
        IsOutOfScope = feature.IsOutOfScope,
        UseCases = useCases.Select(ToUseCaseRow).ToList(),

        // Cột trung tâm của FR-REG-10. Use case bị BỎ không tính: nó không còn là lời hứa, nên
        // một tính năng chỉ còn use case Dropped là tính năng chưa chứng minh được gì.
        HasCompletedUseCase = useCases.Any(
            u => u.TeamStatus != UseCaseTeamStatuses.Dropped && UseCaseCompletion.IsCompleted(u)),
    };

    private static TraceabilityUseCaseDto ToUseCaseRow(UseCase useCase) => new()
    {
        UseCaseId = useCase.Id,
        Code = useCase.Code,
        Name = useCase.Name,
        TeamStatus = useCase.TeamStatus,
        DemoResult = useCase.DemoResult,
        AiCodeEvidence = useCase.AiCodeEvidence,
        IsCompleted = UseCaseCompletion.IsCompleted(useCase),
        IsClaimedButNotVerified = UseCaseCompletion.IsClaimedButNotVerified(useCase),
        IsContradictedByDemo = UseCaseCompletion.IsContradictedByDemo(useCase),
        SupervisorConfirmedAt = useCase.SupervisorConfirmedAt,
        Workflows = useCase.WorkflowLinks
            .Where(link => link.Workflow is not null)
            .Select(link => new TraceabilityWorkflowDto
            {
                WorkflowId = link.WorkflowId,
                Code = link.Workflow.Code,
                Title = link.Workflow.Title,
                DemoResult = link.Workflow.DemoResult,
                FrozenAt = link.Workflow.FrozenAt,
            })
            .OrderBy(w => w.Code, StringComparer.Ordinal)
            .ToList(),
    };

    private static TraceabilitySummaryDto Summarize(
        IReadOnlyList<TraceabilityFeatureDto> features,
        IReadOnlyList<UseCase> useCases,
        int workflowCount,
        int frozenWorkflowCount)
    {
        // Tính năng khai NGOÀI phạm vi bị loại khỏi mọi mẫu số: nhóm đã chủ động nói "không làm
        // cái này", nên đòi use case cho nó là đếm sai.
        var inScope = features.Where(f => !f.IsOutOfScope).ToList();

        return new TraceabilitySummaryDto
        {
            FeatureCount = features.Count,
            InScopeFeatureCount = inScope.Count,
            FeaturesWithoutUseCase = inScope.Count(f => f.UseCases.Count == 0),
            FeaturesWithoutCompletedUseCase = inScope.Count(f => !f.HasCompletedUseCase),
            UseCaseCount = useCases.Count,
            CompletedUseCaseCount = useCases.Count(UseCaseCompletion.IsCompleted),
            ClaimedButNotVerifiedCount = useCases.Count(UseCaseCompletion.IsClaimedButNotVerified),
            WorkflowCount = workflowCount,
            FrozenWorkflowCount = frozenWorkflowCount,
        };
    }
}
