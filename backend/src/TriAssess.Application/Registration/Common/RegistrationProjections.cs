using TriAssess.Domain.Registration;

namespace TriAssess.Application.Registration.Common;

/// <summary>
/// Phép chiếu entity → DTO của module REG, viết MỘT LẦN và dùng ở mọi query và command trả về
/// cùng hình dạng.
/// </summary>
/// <remarks>
/// <para>
/// Map bằng tay, không AutoMapper (CLAUDE.md §2.3).
/// </para>
/// <para>
/// <b>Khác ACD một chỗ có lý do.</b> <c>AcademicProjections</c> trả <c>IQueryable</c> để EF dịch
/// hẳn sang SQL. Ở đây <see cref="ToDto(UseCase)"/> và <see cref="ToDto(DemoWorkflow)"/> nhận
/// entity ĐÃ LOAD, vì ba cờ <c>isCompleted</c> / <c>isClaimedButNotVerified</c> /
/// <c>isContradictedByDemo</c> phải đi qua <see cref="UseCaseCompletion"/> — BR-33 sống ở Domain
/// (SRS §2.3 cột Tầng), và viết lại nó thành biểu thức SQL ở đây là tạo ra bản thứ hai của chính
/// quy tắc mà BR-33 tồn tại để giữ cho nhất quán. Điều đó an toàn vì mọi danh sách của REG đều
/// giới hạn theo MỘT NHÓM: vài chục use case, vài workflow — không phải tập mở.
/// </para>
/// </remarks>
public static class RegistrationProjections
{
    /// <summary>
    /// Phiên bản phiếu đăng ký. Dùng <c>IQueryable</c> được vì mọi field là cột hoặc một phép
    /// đếm mà EF dịch được.
    /// </summary>
    public static IQueryable<RegistrationVersionDto> ProjectToDto(
        this IQueryable<RegistrationFormVersion> versions) =>
        versions.Select(v => new RegistrationVersionDto
        {
            Id = v.Id,
            TeamId = v.TeamId,
            VersionLabel = v.VersionLabel,
            Sequence = v.Sequence,
            Status = v.Status,
            FileName = v.FileName,
            Sha256 = v.Sha256,
            SubmittedAt = v.SubmittedAt,
            ApprovedByLecturerId = v.ApprovedByLecturerId,
            ApprovedAt = v.ApprovedAt,
            ReturnComment = v.ReturnComment,
            BaselineAt = v.BaselineAt,
            FeatureCount = v.Features.Count,
            ChangeCount = v.Changes.Count,

            // Cùng luật với RegistrationFormVersion.IsEditable, viết lại dưới dạng EF dịch được.
            // Hai chỗ này phải khớp nhau — test `Co_the_sua_chi_dung_voi_ban_Draft_khong_phai_v1`
            // khoá điều đó lại.
            IsEditable = v.Sequence != RegistrationVersionLabels.InitialSequence
                         && v.Status == RegistrationVersionStatuses.Draft,

            CreatedAt = v.CreatedAt,
        });

    /// <summary>Một tính năng của phiên bản phiếu.</summary>
    public static RegisteredFeatureDto ToDto(this RegisteredFeature feature) => new()
    {
        Id = feature.Id,
        Code = feature.Code,
        Title = feature.Title,
        ActorName = feature.ActorName,
        Priority = feature.Priority,
        IsOutOfScope = feature.IsOutOfScope,
    };

    /// <summary>Một dòng Record of Changes.</summary>
    public static RegistrationFormChangeDto ToDto(this RegistrationFormChange change) => new()
    {
        Id = change.Id,
        Sequence = change.Sequence,
        ChangeType = change.ChangeType,
        Description = change.Description,
        ReasonActionItemId = change.ReasonActionItemId,
        Reference = change.Reference,
    };

    /// <summary>
    /// Phiên bản phiếu kèm tính năng và Record of Changes. Người gọi phải <c>Include</c> hai
    /// collection đó trước.
    /// </summary>
    public static RegistrationVersionDetailDto ToDetailDto(this RegistrationFormVersion version) => new()
    {
        Version = new RegistrationVersionDto
        {
            Id = version.Id,
            TeamId = version.TeamId,
            VersionLabel = version.VersionLabel,
            Sequence = version.Sequence,
            Status = version.Status,
            FileName = version.FileName,
            Sha256 = version.Sha256,
            SubmittedAt = version.SubmittedAt,
            ApprovedByLecturerId = version.ApprovedByLecturerId,
            ApprovedAt = version.ApprovedAt,
            ReturnComment = version.ReturnComment,
            BaselineAt = version.BaselineAt,
            FeatureCount = version.Features.Count,
            ChangeCount = version.Changes.Count,
            IsEditable = version.IsEditable,
            CreatedAt = version.CreatedAt,
        },
        Features = version.Features.OrderBy(f => f.Code, StringComparer.Ordinal).Select(ToDto).ToList(),
        Changes = version.Changes.OrderBy(c => c.Sequence).Select(ToDto).ToList(),
    };

    /// <summary>
    /// Một use case, kèm ba cờ của BR-33. Người gọi nên <c>Include</c> <c>Feature</c> và
    /// <c>WorkflowLinks</c>; thiếu chúng thì <c>featureCode</c> là <c>null</c> và
    /// <c>workflowCount</c> là 0, nên đừng bỏ.
    /// </summary>
    public static UseCaseDto ToDto(this UseCase useCase) => new()
    {
        Id = useCase.Id,
        TeamId = useCase.TeamId,
        Code = useCase.Code,
        Name = useCase.Name,
        FeatureId = useCase.FeatureId,
        FeatureCode = useCase.Feature?.Code,
        RegisteredInReport3 = useCase.RegisteredInReport3,
        TransactionCount = useCase.TransactionCount,
        TeamStatus = useCase.TeamStatus,
        ChangeNote = useCase.ChangeNote,
        SupervisorConfirmedAt = useCase.SupervisorConfirmedAt,
        DemoResult = useCase.DemoResult,
        DemoTransactionsVerified = useCase.DemoTransactionsVerified,
        AiCodeEvidence = useCase.AiCodeEvidence,
        IsCompleted = UseCaseCompletion.IsCompleted(useCase),
        IsClaimedButNotVerified = UseCaseCompletion.IsClaimedButNotVerified(useCase),
        IsContradictedByDemo = UseCaseCompletion.IsContradictedByDemo(useCase),
        WorkflowCount = useCase.WorkflowLinks.Count,
    };

    /// <summary>
    /// Một demo workflow kèm danh sách use case nó bao phủ. Người gọi phải <c>Include</c>
    /// <c>UseCaseLinks</c> và <c>UseCase</c> bên trong.
    /// </summary>
    public static DemoWorkflowDto ToDto(this DemoWorkflow workflow) => new()
    {
        Id = workflow.Id,
        TeamId = workflow.TeamId,
        Code = workflow.Code,
        Title = workflow.Title,
        Actors = workflow.Actors,
        Preconditions = workflow.Preconditions,
        ExpectedResult = workflow.ExpectedResult,
        HasExceptionBranch = workflow.HasExceptionBranch,
        DurationMinutes = workflow.DurationMinutes,
        PresenterStudentId = workflow.PresenterStudentId,
        SortOrder = workflow.SortOrder,
        FrozenAt = workflow.FrozenAt,
        DemoResult = workflow.DemoResult,
        DemoNote = workflow.DemoNote,
        UseCases = workflow.UseCaseLinks
            .Where(link => link.UseCase is not null)
            .Select(link => new WorkflowUseCaseDto
            {
                Id = link.UseCaseId,
                Code = link.UseCase.Code,
                Name = link.UseCase.Name,
            })
            .OrderBy(u => u.Code, StringComparer.Ordinal)
            .ToList(),
    };
}
