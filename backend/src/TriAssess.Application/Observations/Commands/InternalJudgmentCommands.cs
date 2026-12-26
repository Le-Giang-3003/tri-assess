using MediatR;
using Microsoft.EntityFrameworkCore;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Common.Errors;
using TriAssess.Application.Observations.Common;
using TriAssess.Application.Triangulation.Common;
using TriAssess.Domain.Framework;
using TriAssess.Domain.Observations;

namespace TriAssess.Application.Observations.Commands;

/// <summary>
/// FR-OBS-01 · GVHD ghi đánh giá trụ <b>Internal</b> cho một nhóm ở một mốc —
/// <c>docs/api/obs.md</c>.
/// </summary>
/// <remarks>
/// <para>
/// Đây là một trong ba nguồn của mô hình ba trụ (BR-07), và là nguồn <b>đóng sớm nhất</b>: nó
/// thành chỉ đọc ngay khi bộ minh chứng của nhóm được niêm phong (BR-40). Khoá đó tồn tại để GVHD
/// không sửa đánh giá của mình sau khi đã thấy bằng chứng của trụ khác.
/// </para>
/// <para>
/// Gửi lại cả bộ (<c>PUT</c>) chứ không từng ô: màn hình ghi nhận là một biểu mẫu, và người ghi
/// điền nhiều ô rồi lưu một lần. Ô không gửi thì KHÔNG bị xoá — chỉ ô có trong request được ghi.
/// </para>
/// </remarks>
public sealed record ReplaceInternalJudgmentsCommand(
    int RoundId,
    int TeamId,
    IReadOnlyList<ManualJudgmentInput> Claims) : IRequest<InternalJudgmentSetDto>;

/// <summary>
/// FR-OBS-01 · Kiểm GVHD, kiểm niêm phong, ghi quan sát Internal rồi trả lại cả bộ.
/// </summary>
/// <remarks>
/// <para>Quy tắc: BR-01 (Lecturer là role, GVHD là phân công) · BR-07 · BR-40 · NFR-05 · NFR-13.
/// Lỗi: OBSERVATION_SEALED · CLAIM_NOT_IN_ROUND_FRAMEWORK · CLAIM_VALUE_INVALID ·
/// CLAIM_STUDENT_SCOPE_MISMATCH · NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT.</para>
/// <para>
/// Thứ tự kiểm: <i>mốc tồn tại → là GVHD của nhóm → chưa niêm phong → giá trị hợp lệ</i>. Kiểm
/// niêm phong TRƯỚC khi kiểm giá trị để người dùng nhận đúng lý do: một biểu mẫu đã khoá thì nói
/// "đã khoá", không nói "giá trị sai kiểu".
/// </para>
/// <para>
/// Tỉ lệ dự họp của <c>S2</c> ghi ở đây, nên lưu xong thì cảnh báo điều kiện cá nhân mới không đạt
/// (FR-OBS-09, BR-39).
/// </para>
/// </remarks>
public sealed class ReplaceInternalJudgmentsCommandHandler(
    IApplicationDbContext db,
    ObservationAccess access,
    ClaimSlotReader slotReader,
    ManualJudgmentWriter writer,
    OgaReader ogaReader,
    EligibilityWarningNotifier warnings,
    ClaimResultRecomputeService claimResults)
    : IRequestHandler<ReplaceInternalJudgmentsCommand, InternalJudgmentSetDto>
{
    public async Task<InternalJudgmentSetDto> Handle(
        ReplaceInternalJudgmentsCommand request,
        CancellationToken cancellationToken)
    {
        await access.RequireRoundAsync(request.RoundId, cancellationToken);
        var lecturerId = await access.EnsureTeamSupervisorAsync(request.TeamId, cancellationToken);

        var submission = await access.FindSubmissionAsync(
            request.TeamId, request.RoundId, cancellationToken);

        ObservationAccess.EnsureNotSealed(submission);

        var claims = await slotReader.ReadManualClaimsAsync(
            request.RoundId, ClaimSourcePillars.Internal, cancellationToken);

        var students = await ogaReader.ReadStudentsAsync(request.TeamId, cancellationToken);

        await writer.WriteAsync(
            new JudgmentWriteContext(
                request.TeamId, request.RoundId, ClaimSourcePillars.Internal, IsJudgmentLocked: false),
            claims,
            students.Select(s => s.StudentId).ToList(),
            request.Claims,
            lecturerId,
            cancellationToken);

        var baseline = await warnings.ReadBaselineAsync(request.TeamId, cancellationToken);

        await db.SaveChangesAsync(cancellationToken);
        await claimResults.RecomputeTeamAsync(request.TeamId, request.RoundId, cancellationToken);

        await warnings.WarnNewFailuresAsync(baseline, cancellationToken);

        return await InternalJudgmentReader.ReadAsync(
            db, slotReader, ogaReader, request.RoundId, request.TeamId, submission, cancellationToken);
    }
}

/// <summary>
/// FR-OBS-01 · GVHD xác nhận bảng đóng góp mà nhóm đã khai — <c>docs/api/obs.md</c>.
/// </summary>
/// <remarks>
/// <para>
/// Tách khỏi việc ghi đánh giá vì nó là một hành động khác về nghiệp vụ: ghi đánh giá là
/// <i>GVHD nói gì</i>, còn xác nhận là <i>GVHD đồng ý với lời khai của nhóm</i>. Nhận định
/// <c>C4</c> so tỉ lệ khai với tỉ lệ commit thật, nên một bảng chưa ai xác nhận là một mẫu số
/// chưa được kiểm.
/// </para>
/// <para>
/// <b>Xác nhận một bảng tổng khác 100 bị từ chối</b>: nếu GVHD xác nhận được nó thì nhận định
/// <c>C4</c> so trên một mẫu số sai, và chênh lệch nó phát hiện ra sẽ vô nghĩa.
/// </para>
/// </remarks>
public sealed record ConfirmContributionsCommand(int RoundId, int TeamId)
    : IRequest<ContributionSetDto>;

/// <summary>FR-OBS-01 · Đóng dấu xác nhận của GVHD lên mọi dòng của bảng đóng góp.</summary>
/// <remarks>
/// <para>Quy tắc: BR-05 (nhóm khai, GVHD xác nhận) · BR-40 · NFR-13.
/// Lỗi: OBSERVATION_SEALED · CONTRIBUTION_SHARE_SUM_INVALID · NOT_FOUND · FORBIDDEN_ROLE ·
/// FORBIDDEN_ASSIGNMENT.</para>
/// <para>
/// Bảng RỖNG cũng bị từ chối qua cùng mã lỗi: tổng của không dòng nào là 0, và 0 ≠ 100. Thông điệp
/// nói đúng con số hiện tại nên người dùng hiểu ngay.
/// </para>
/// </remarks>
public sealed class ConfirmContributionsCommandHandler(
    IApplicationDbContext db,
    ObservationAccess access,
    IDateTimeProvider clock)
    : IRequestHandler<ConfirmContributionsCommand, ContributionSetDto>
{
    public async Task<ContributionSetDto> Handle(
        ConfirmContributionsCommand request,
        CancellationToken cancellationToken)
    {
        await access.RequireRoundAsync(request.RoundId, cancellationToken);
        await access.EnsureTeamSupervisorAsync(request.TeamId, cancellationToken);

        var submission = await access.FindSubmissionAsync(
            request.TeamId, request.RoundId, cancellationToken);

        ObservationAccess.EnsureNotSealed(submission);

        var rows = await db.ContributionDeclarations
            .Where(c => c.TeamId == request.TeamId && c.RoundId == request.RoundId)
            .ToListAsync(cancellationToken);

        var total = rows.Sum(r => r.SharePercent);

        if (!ContributionRules.IsTotalShareValid(total))
        {
            throw ObservationErrors.ContributionShareSumInvalid(total);
        }

        var now = clock.UtcNow;

        foreach (var row in rows) row.SupervisorConfirmedAt = now;

        await db.SaveChangesAsync(cancellationToken);

        return await ContributionReader.ReadAsync(db, request.RoundId, request.TeamId, cancellationToken);
    }
}

/// <summary>
/// Đọc bộ đánh giá Internal của một nhóm — dùng chung bởi query và command của FR-OBS-01.
/// </summary>
/// <remarks>
/// Static chứ không phải service đăng ký DI: nó không giữ trạng thái và chỉ gom lại một phép đọc
/// mà hai chỗ cần giống nhau. Một handler trả về hình dạng khác handler kia sẽ làm frontend phải
/// xử lý hai kiểu response cho cùng một màn hình.
/// </remarks>
internal static class InternalJudgmentReader
{
    public static async Task<InternalJudgmentSetDto> ReadAsync(
        IApplicationDbContext db,
        ClaimSlotReader slotReader,
        OgaReader ogaReader,
        int roundId,
        int teamId,
        Domain.Evidence.Submission? submission,
        CancellationToken cancellationToken)
    {
        var claims = await slotReader.ReadManualClaimsAsync(
            roundId, ClaimSourcePillars.Internal, cancellationToken);

        var students = await ogaReader.ReadStudentsAsync(teamId, cancellationToken);

        var existing = await db.ClaimObservations
            .AsNoTracking()
            .Where(o => o.TeamId == teamId
                && o.RoundId == roundId
                && o.Source == ClaimSourcePillars.Internal)
            .ToListAsync(cancellationToken);

        return new InternalJudgmentSetDto
        {
            RoundId = roundId,
            TeamId = teamId,
            IsReadOnly = submission?.IsSealed ?? false,
            SealedAt = submission?.SealedAt,

            // includeInitialValue: false — InitialValue chỉ có nghĩa ở trụ External (FR-OBS-04).
            Claims = ClaimSlotReader.BuildSlots(claims, students, existing, includeInitialValue: false),
        };
    }
}

/// <summary>Đọc bảng đóng góp của một nhóm — dùng chung bởi FR-OBS-01 và FR-OBS-02.</summary>
internal static class ContributionReader
{
    public static async Task<ContributionSetDto> ReadAsync(
        IApplicationDbContext db,
        int roundId,
        int teamId,
        CancellationToken cancellationToken)
    {
        var rows = await db.ContributionDeclarations
            .AsNoTracking()
            .Where(c => c.TeamId == teamId && c.RoundId == roundId)
            .OrderBy(c => c.Student.StudentCode)
            .Select(c => new
            {
                c.StudentId,
                c.Student.User.FullName,
                c.Student.StudentCode,
                c.RoleTitle,
                c.DevelopmentWork,
                c.DocumentationWork,
                c.OwnedPaths,
                c.ManHours,
                c.SharePercent,
                c.Note,
                c.SupervisorConfirmedAt,
            })
            .ToListAsync(cancellationToken);

        return new ContributionSetDto
        {
            RoundId = roundId,
            TeamId = teamId,
            TotalSharePercent = rows.Sum(r => r.SharePercent),

            // Đã xác nhận nghĩa là MỌI dòng có dấu: một bảng nửa xác nhận không nói được gì, và
            // command xác nhận luôn đóng dấu cả bảng trong một lần lưu.
            IsConfirmed = rows.Count > 0 && rows.All(r => r.SupervisorConfirmedAt is not null),
            SupervisorConfirmedAt = rows.Count == 0 ? null : rows.Min(r => r.SupervisorConfirmedAt),
            Rows = rows
                .Select(r => new ContributionRowDto(
                    r.StudentId,
                    r.FullName,
                    r.StudentCode,
                    r.RoleTitle,
                    r.DevelopmentWork,
                    r.DocumentationWork,
                    ContributionRules.ParseOwnedPaths(r.OwnedPaths),
                    r.ManHours,
                    r.SharePercent,
                    r.Note))
                .ToList(),
        };
    }
}
