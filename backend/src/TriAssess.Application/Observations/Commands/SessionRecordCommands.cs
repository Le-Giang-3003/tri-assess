using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Common.Errors;
using TriAssess.Application.Observations.Common;
using TriAssess.Application.Triangulation.Common;
using TriAssess.Domain.Observations;
using TriAssess.Domain.Registration;
using TriAssess.Domain.Scheduling;

namespace TriAssess.Application.Observations.Commands;

/// <summary>
/// FR-OBS-05 · Hội đồng ghi kết quả demo theo workflow và theo use case — <c>docs/api/obs.md</c>.
/// </summary>
/// <remarks>
/// <para>
/// <b>Đây là chỗ BR-33 có hiệu lực</b>: một use case chỉ tính là hoàn thành khi DEMO ĐẠT, bất kể
/// nhóm khai gì. Nhóm khai <c>Completed</c> là một lời hứa; buổi demo là lần duy nhất có người
/// ngoài nhóm nhìn thấy nó chạy. Nếu lời khai thắng thì cả chuỗi truy vết chỉ còn là lời tự khai.
/// </para>
/// <para>
/// <c>demoBuildSha</c> ghi SHA mà bản demo hiển thị, và response cảnh báo khi nó khác commit đã
/// niêm phong (BR-42). <b>Lệch SHA KHÔNG bị chặn</b> — hội đồng vẫn phải ghi được thứ họ thấy; nó
/// là một cảnh báo để họ hỏi nhóm, không phải một lỗi nhập liệu.
/// </para>
/// </remarks>
public sealed record ReplaceDemoResultsCommand(
    int ReviewSessionId,
    string? DemoBuildSha,
    IReadOnlyList<WorkflowDemoInput> Workflows,
    IReadOnlyList<UseCaseDemoInput> UseCases) : IRequest<DemoResultSetDto>;

/// <summary>Kiểm hình dạng đầu vào của kết quả demo (FR-OBS-05).</summary>
internal sealed class ReplaceDemoResultsCommandValidator : AbstractValidator<ReplaceDemoResultsCommand>
{
    public ReplaceDemoResultsCommandValidator()
    {
        // SHA của Git là 40 ký tự hex. Kiểm ở đây vì nó chỉ phụ thuộc chính request, và một SHA
        // sai dạng sẽ làm phép so của BR-42 luôn báo lệch.
        RuleFor(x => x.DemoBuildSha)
            .Matches("^[0-9a-fA-F]{40}$")
            .When(x => !string.IsNullOrWhiteSpace(x.DemoBuildSha))
            .WithMessage("SHA của bản demo phải là 40 ký tự hex.");

        RuleForEach(x => x.Workflows).ChildRules(w =>
        {
            w.RuleFor(i => i.DemoResult)
                .Must(UseCaseDemoResults.IsValid)
                .WithMessage($"Kết quả demo phải là một trong {string.Join(", ", UseCaseDemoResults.All)}.");

            w.RuleFor(i => i.DemoNote).MaximumLength(1000);
        });

        RuleForEach(x => x.UseCases).ChildRules(u =>
        {
            u.RuleFor(i => i.DemoResult)
                .Must(UseCaseDemoResults.IsValid)
                .WithMessage($"Kết quả demo phải là một trong {string.Join(", ", UseCaseDemoResults.All)}.");
        });
    }
}

/// <summary>FR-OBS-05 · Ghi kết quả demo lên chính use case và workflow của nhóm.</summary>
/// <remarks>
/// <para>Quy tắc: BR-33 (demo quyết định hoàn thành) · BR-42 (SHA bản demo) · NFR-05 · NFR-13.
/// Lỗi: VALIDATION_FAILED · REVIEW_SESSION_NOT_IN_PROGRESS · DEMO_TARGET_NOT_IN_TEAM ·
/// NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT.</para>
/// <para>
/// Kết quả demo được ghi lên <b>chính</b> <c>UseCases.DemoResult</c> và
/// <c>DemoWorkflows.DemoResult</c>, không vào một bảng riêng (Report 4 Figure 32). Nhờ vậy ma trận
/// truy vết (FR-REG-10) và các số dẫn xuất <c>B1</c>/<c>B2</c> đọc cùng một cột, nên ba chỗ không
/// bao giờ cho ba con số khác nhau.
/// </para>
/// </remarks>
public sealed class ReplaceDemoResultsCommandHandler(
    IApplicationDbContext db,
    ObservationAccess access,
    DemoResultReader reader,
    ClaimResultRecomputeService claimResults)
    : IRequestHandler<ReplaceDemoResultsCommand, DemoResultSetDto>
{
    public async Task<DemoResultSetDto> Handle(
        ReplaceDemoResultsCommand request,
        CancellationToken cancellationToken)
    {
        var session = await access.RequireSessionAsync(request.ReviewSessionId, cancellationToken);
        await access.EnsureCouncilMemberAsync(session.Id, cancellationToken);

        if (session.Status != ReviewSessionStatuses.InProgress)
        {
            throw ObservationErrors.ReviewSessionNotInProgress(session.Status);
        }

        if (!string.IsNullOrWhiteSpace(request.DemoBuildSha))
        {
            session.DemoBuildSha = request.DemoBuildSha.ToLowerInvariant();
        }

        await ApplyWorkflowsAsync(request, session.TeamId, cancellationToken);
        await ApplyUseCasesAsync(request, session.TeamId, cancellationToken);

        await db.SaveChangesAsync(cancellationToken);
        await claimResults.RecomputeTeamAsync(session.TeamId, session.RoundId, cancellationToken);

        return await reader.ReadAsync(session, cancellationToken);
    }

    private async Task ApplyWorkflowsAsync(
        ReplaceDemoResultsCommand request,
        int teamId,
        CancellationToken cancellationToken)
    {
        if (request.Workflows.Count == 0) return;

        var ids = request.Workflows.Select(w => w.WorkflowId).ToList();

        var workflows = await db.DemoWorkflows
            .Where(w => ids.Contains(w.Id))
            .ToListAsync(cancellationToken);

        foreach (var input in request.Workflows)
        {
            var workflow = workflows.FirstOrDefault(w => w.Id == input.WorkflowId);

            // Workflow của nhóm KHÁC bị từ chối: hội đồng chỉ ghi kết quả cho phạm vi mà chính
            // nhóm đó đã đăng ký (FR-REG-08).
            if (workflow is null || workflow.TeamId != teamId)
            {
                throw ObservationErrors.DemoTargetNotInTeam("Workflow", input.WorkflowId, teamId);
            }

            workflow.DemoResult = input.DemoResult;
            workflow.DemoNote = input.DemoNote;
        }
    }

    private async Task ApplyUseCasesAsync(
        ReplaceDemoResultsCommand request,
        int teamId,
        CancellationToken cancellationToken)
    {
        if (request.UseCases.Count == 0) return;

        var ids = request.UseCases.Select(u => u.UseCaseId).ToList();

        var useCases = await db.UseCases
            .Where(u => ids.Contains(u.Id))
            .ToListAsync(cancellationToken);

        foreach (var input in request.UseCases)
        {
            var useCase = useCases.FirstOrDefault(u => u.Id == input.UseCaseId);

            if (useCase is null || useCase.TeamId != teamId)
            {
                throw ObservationErrors.DemoTargetNotInTeam("Use case", input.UseCaseId, teamId);
            }

            useCase.DemoResult = input.DemoResult;
            useCase.DemoTransactionsVerified = input.DemoTransactionsVerified;
        }
    }
}

/// <summary>
/// FR-OBS-07 · Hội đồng điểm danh một lượt review — <c>docs/api/obs.md</c>.
/// </summary>
/// <remarks>
/// Nuôi nhận định <c>C5</c> (4–5 thành viên, tất cả có mặt) và là <b>điều kiện đóng buổi</b> của
/// FR-OBS-10. Lý do vắng là TUỲ CHỌN: vắng không lý do vẫn phải ghi nhận được, vì nó chính là
/// thông tin mà hội đồng cần (FR-OBS-07).
/// </remarks>
public sealed record ReplaceAttendanceCommand(
    int ReviewSessionId,
    IReadOnlyList<AttendanceInput> Rows) : IRequest<AttendanceSetDto>;

/// <summary>Kiểm hình dạng đầu vào của điểm danh (FR-OBS-07).</summary>
internal sealed class ReplaceAttendanceCommandValidator : AbstractValidator<ReplaceAttendanceCommand>
{
    public ReplaceAttendanceCommandValidator()
    {
        RuleFor(x => x.Rows)
            .Must(rows => rows.Select(r => r.StudentId).Distinct().Count() == rows.Count)
            .WithMessage("Mỗi sinh viên chỉ có một dòng điểm danh.");

        RuleForEach(x => x.Rows).ChildRules(row =>
            row.RuleFor(r => r.AbsenceReason).MaximumLength(500));
    }
}

/// <summary>FR-OBS-07 · Ghi điểm danh của những sinh viên được gửi lên.</summary>
/// <remarks>
/// <para>Quy tắc: NFR-05 (lớp 2 — <c>+council(session)</c>) · NFR-13.
/// Lỗi: VALIDATION_FAILED · REVIEW_SESSION_NOT_IN_PROGRESS · ATTENDANCE_STUDENT_NOT_IN_TEAM ·
/// NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT.</para>
/// <para>
/// <b>Đừng nhầm với nhận định <c>S2</c></b>: bảng này là điểm danh BUỔI REVIEW (dữ liệu của
/// <c>C5</c>, trụ External). Tỉ lệ dự họp với GVHD của <c>S2</c> là một con số GVHD nhập tay qua
/// FR-OBS-01, thuộc trụ Internal, và không bao giờ được suy ra từ bảng này.
/// </para>
/// </remarks>
public sealed class ReplaceAttendanceCommandHandler(
    IApplicationDbContext db,
    ObservationAccess access,
    OgaReader ogaReader,
    IDateTimeProvider clock,
    ClaimResultRecomputeService claimResults)
    : IRequestHandler<ReplaceAttendanceCommand, AttendanceSetDto>
{
    public async Task<AttendanceSetDto> Handle(
        ReplaceAttendanceCommand request,
        CancellationToken cancellationToken)
    {
        var session = await access.RequireSessionAsync(request.ReviewSessionId, cancellationToken);
        var (userId, _) = await access.EnsureCouncilMemberAsync(session.Id, cancellationToken);

        if (session.Status != ReviewSessionStatuses.InProgress)
        {
            throw ObservationErrors.ReviewSessionNotInProgress(session.Status);
        }

        var members = (await ogaReader.ReadStudentsAsync(session.TeamId, cancellationToken))
            .Select(s => s.StudentId)
            .ToHashSet();

        var outsiders = request.Rows
            .Select(r => r.StudentId)
            .Where(id => !members.Contains(id))
            .Distinct()
            .ToList();

        if (outsiders.Count > 0)
        {
            throw ObservationErrors.AttendanceStudentNotInTeam(outsiders, session.TeamId);
        }

        var existing = await db.AttendanceRecords
            .Where(a => a.ReviewSessionId == session.Id)
            .ToListAsync(cancellationToken);

        var now = clock.UtcNow;

        foreach (var input in request.Rows)
        {
            var record = existing.FirstOrDefault(a => a.StudentId == input.StudentId);

            if (record is null)
            {
                db.AttendanceRecords.Add(new AttendanceRecord
                {
                    ReviewSessionId = session.Id,
                    StudentId = input.StudentId,
                    IsPresent = input.IsPresent,
                    AbsenceReason = ReasonFor(input),
                    RecordedByLecturerId = userId,
                    RecordedAt = now,
                });

                continue;
            }

            record.IsPresent = input.IsPresent;
            record.AbsenceReason = ReasonFor(input);
            record.RecordedByLecturerId = userId;
            record.RecordedAt = now;
        }

        await db.SaveChangesAsync(cancellationToken);
        await claimResults.RecomputeTeamAsync(session.TeamId, session.RoundId, cancellationToken);

        return await AttendanceReader.ReadAsync(db, ogaReader, session, cancellationToken);
    }

    // CK_AttendanceRecords_AbsenceReason: người có mặt không có lý do vắng. Client có thể còn giữ lý do cũ
    // khi người dùng đổi Vắng → Có mặt, nên bỏ nó ở đây thay vì để DB từ chối bằng 500. Lý do toàn khoảng
    // trắng coi như không có (DerivedObservationEngine cũng đếm "vắng không lý do" theo IsNullOrWhiteSpace).
    private static string? ReasonFor(AttendanceInput input) =>
        input.IsPresent || string.IsNullOrWhiteSpace(input.AbsenceReason) ? null : input.AbsenceReason.Trim();
}

/// <summary>Đọc điểm danh của một lượt — dùng chung bởi FR-OBS-07 và điều kiện đóng buổi.</summary>
/// <remarks>
/// <c>isComplete</c> được tính ở MỘT chỗ vì nó là điều kiện đóng buổi của FR-OBS-10: nếu endpoint
/// đọc và command đóng buổi tính khác nhau thì hội đồng thấy "đã đủ" mà nút đóng vẫn bị từ chối.
/// </remarks>
internal static class AttendanceReader
{
    public static async Task<AttendanceSetDto> ReadAsync(
        IApplicationDbContext db,
        OgaReader ogaReader,
        ReviewSession session,
        CancellationToken cancellationToken)
    {
        var members = await ogaReader.ReadStudentsAsync(session.TeamId, cancellationToken);

        var records = await db.AttendanceRecords
            .AsNoTracking()
            .Where(a => a.ReviewSessionId == session.Id)
            .Select(a => new { a.StudentId, a.IsPresent, a.AbsenceReason, a.RecordedAt })
            .ToListAsync(cancellationToken);

        var rows = members
            .Select(m =>
            {
                var record = records.FirstOrDefault(r => r.StudentId == m.StudentId);

                return new AttendanceRowDto(
                    m.StudentId,
                    m.FullName,
                    m.StudentCode,
                    record?.IsPresent,
                    record?.AbsenceReason,
                    record?.RecordedAt);
            })
            .ToList();

        return new AttendanceSetDto
        {
            ReviewSessionId = session.Id,
            TeamId = session.TeamId,

            // Đủ nghĩa là MỌI thành viên có một dòng — kể cả dòng "vắng". Nhóm rỗng thì chưa đủ:
            // một buổi không có ai để điểm danh là dấu hiệu dữ liệu nhóm sai.
            IsComplete = rows.Count > 0 && rows.All(r => r.IsPresent is not null),
            Rows = rows,
        };
    }

    /// <summary>Thành viên chưa được điểm danh — dùng bởi điều kiện đóng buổi (FR-OBS-10).</summary>
    public static async Task<IReadOnlyList<int>> FindMissingAsync(
        IApplicationDbContext db,
        OgaReader ogaReader,
        ReviewSession session,
        CancellationToken cancellationToken)
    {
        var members = await ogaReader.ReadStudentsAsync(session.TeamId, cancellationToken);

        var recorded = (await db.AttendanceRecords
                .AsNoTracking()
                .Where(a => a.ReviewSessionId == session.Id)
                .Select(a => a.StudentId)
                .ToListAsync(cancellationToken))
            .ToHashSet();

        return members.Select(m => m.StudentId).Where(id => !recorded.Contains(id)).ToList();
    }
}

/// <summary>
/// Đọc kết quả demo của một lượt, kèm ba use case được chọn kiểm transaction và cảnh báo BR-42.
/// </summary>
/// <remarks>
/// Là service đăng ký DI (không static) vì nó truy vấn và được dùng bởi cả command ghi lẫn query
/// đọc — và vì bộ ba use case phải do CÙNG một phép chọn sinh ra ở hai chỗ, nếu không thì hai phản
/// biện của cùng một buổi sẽ kiểm hai bộ khác nhau.
/// </remarks>
public sealed class DemoResultReader(IApplicationDbContext db)
{
    public async Task<DemoResultSetDto> ReadAsync(
        ReviewSession session,
        CancellationToken cancellationToken)
    {
        var workflows = await db.DemoWorkflows
            .AsNoTracking()
            .Where(w => w.TeamId == session.TeamId)
            .OrderBy(w => w.SortOrder)
            .Select(w => new WorkflowDemoResultDto(w.Id, w.Code, w.Title, w.DemoResult, w.DemoNote))
            .ToListAsync(cancellationToken);

        var useCases = await db.UseCases
            .AsNoTracking()
            .Where(u => u.TeamId == session.TeamId)
            .OrderBy(u => u.Code)
            .Select(u => new
            {
                u.Id,
                u.Code,
                u.Name,
                u.TeamStatus,
                u.DemoResult,
                u.DemoTransactionsVerified,
                u.TransactionCount,
            })
            .ToListAsync(cancellationToken);

        // FR-OBS-05 · ba use case `Completed` được đề xuất kiểm transaction. Phép chọn TẤT ĐỊNH
        // theo lượt: nhóm không đoán trước được, nhưng danh sách không đổi giữa hai lần mở màn
        // hình — xem DemoTransactionCheck để biết vì sao điều đó quan trọng.
        var completedIds = useCases
            .Where(u => u.TeamStatus == UseCaseTeamStatuses.Completed)
            .Select(u => u.Id)
            .ToList();

        var selected = DemoTransactionCheck.Select(session.Id, completedIds).ToHashSet();

        var sealedCommitSha = await db.Submissions
            .AsNoTracking()
            .Where(s => s.TeamId == session.TeamId && s.RoundId == session.RoundId)
            .Select(s => s.CommitSha)
            .FirstOrDefaultAsync(cancellationToken);

        return new DemoResultSetDto
        {
            ReviewSessionId = session.Id,
            TeamId = session.TeamId,
            DemoBuildSha = session.DemoBuildSha,
            SealedCommitSha = sealedCommitSha,

            // BR-42 · null khi thiếu một trong hai SHA: "chưa so được" khác "khớp". Trả false cho
            // trường hợp thiếu dữ liệu sẽ làm hội đồng tin là đã kiểm xong.
            IsCommitMismatch = session.DemoBuildSha is null || sealedCommitSha is null
                ? null
                : !string.Equals(
                    session.DemoBuildSha, sealedCommitSha, StringComparison.OrdinalIgnoreCase),
            TransactionCheckUseCaseIds = selected.Order().ToList(),
            Workflows = workflows,
            UseCases = useCases
                .Select(u => new UseCaseDemoResultDto(
                    u.Id,
                    u.Code,
                    u.Name,
                    u.TeamStatus,
                    u.DemoResult,
                    u.DemoTransactionsVerified,
                    u.TransactionCount,
                    selected.Contains(u.Id),

                    // BR-33 · hoàn thành CHỈ khi demo đạt, bất kể nhóm khai gì.
                    u.DemoResult == UseCaseDemoResults.Passed,
                    u.TeamStatus == UseCaseTeamStatuses.Completed
                        && u.DemoResult == UseCaseDemoResults.Failed))
                .ToList(),
        };
    }
}
