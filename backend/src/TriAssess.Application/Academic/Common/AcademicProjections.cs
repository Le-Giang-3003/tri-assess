using Microsoft.EntityFrameworkCore;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Domain.Academic;

namespace TriAssess.Application.Academic.Common;

/// <summary>
/// Phép chiếu entity → DTO của module ACD, viết MỘT LẦN và dùng ở mọi query và command trả về
/// cùng hình dạng.
/// </summary>
/// <remarks>
/// Map bằng tay, không AutoMapper (CLAUDE.md §2.3): lỗi map ở đây sẽ lộ ra lúc build chứ không
/// lúc chạy. Các hàm trả <c>IQueryable</c> được viết dưới dạng expression để EF dịch được sang
/// SQL — đừng đổi chúng thành hàm nhận entity đã load, vì khi đó mỗi dòng sẽ là một query.
/// </remarks>
public static class AcademicProjections
{
    /// <summary>Kỳ học, kèm hai con số đếm mà giao diện cần ngay.</summary>
    public static IQueryable<TermDto> ProjectToDto(this IQueryable<Term> terms) =>
        terms.Select(t => new TermDto
        {
            Id = t.Id,
            Code = t.Code,
            Name = t.Name,
            StartDate = t.StartDate,
            EndDate = t.EndDate,
            BaselineDeadline = t.BaselineDeadline,
            AiEnabled = t.AiEnabled,
            Status = t.Status,
            TeamCount = t.Teams.Count,
            RoundCount = t.Rounds.Count,
            CreatedAt = t.CreatedAt,
        });

    /// <summary>Mốc đánh giá, kèm vai hội đồng và tài liệu bắt buộc.</summary>
    public static IQueryable<RoundDto> ProjectToDto(this IQueryable<AssessmentRound> rounds) =>
        rounds.Select(r => new RoundDto
        {
            Id = r.Id,
            TermId = r.TermId,
            MilestoneType = r.MilestoneType,
            OutcomeMode = r.OutcomeMode,
            Name = r.Name,
            Sequence = r.Sequence,
            Framework = r.Framework == null
                ? null
                : new RoundFrameworkDto
                {
                    Id = r.Framework.Id,
                    Code = r.Framework.Code,
                    Version = r.Framework.Version,
                    Name = r.Framework.Name,
                    Status = r.Framework.Status,
                },
            SourceRoundId = r.SourceRoundId,
            SlotRegistrationDeadline = r.SlotRegistrationDeadline,
            FinalizeCutoffHours = r.FinalizeCutoffHours,
            RequiredTeamSlots = r.RequiredTeamSlots,
            TeamsPerCouncilSlot = r.TeamsPerCouncilSlot,
            MaxSessionsPerLecturer = r.MaxSessionsPerLecturer,
            ReviewerPolicy = r.ReviewerPolicy,
            DecisionPublishHours = r.DecisionPublishHours,
            Status = r.Status,
            CouncilRoles = r.CouncilRoles
                .OrderBy(c => c.CouncilRole)
                .Select(c => new RoundCouncilRoleDto
                {
                    CouncilRole = c.CouncilRole,
                    MemberCount = c.MemberCount,
                })
                .ToList(),
            RequiredArtifactTypes = r.RequiredArtifactTypes
                .OrderBy(a => a.ArtifactType.SortOrder)
                .Select(a => a.ArtifactTypeCode)
                .ToList(),

            // Lặp lại luật của AssessmentRound.IsConfigurable thay vì gọi property: property tính
            // trong C# nên EF không dịch được sang SQL.
            IsConfigurable = r.Status == RoundStatuses.Draft || r.Status == RoundStatuses.SlotRegistration,
            CreatedAt = r.CreatedAt,
        });

    /// <summary>Nhóm ở mức danh sách — ba con số đủ để PM thấy nhóm nào thiếu dữ liệu.</summary>
    public static IQueryable<TeamListItemDto> ProjectToListItem(this IQueryable<Team> teams) =>
        teams.Select(t => new TeamListItemDto
        {
            Id = t.Id,
            TermId = t.TermId,
            ProjectCode = t.ProjectCode,
            NameEn = t.NameEn,
            NameVi = t.NameVi,
            Status = t.Status,
            MemberCount = t.Members.Count,
            SupervisorCount = t.Supervisors.Count,
            LeaderStudentCode = t.Members
                .Where(m => m.IsLeader)
                .Select(m => m.Student.StudentCode)
                .FirstOrDefault(),
        });

    /// <summary>Nhóm ở mức chi tiết, kèm thành viên và GVHD.</summary>
    public static IQueryable<TeamDetailDto> ProjectToDetail(this IQueryable<Team> teams) =>
        teams.Select(t => new TeamDetailDto
        {
            Id = t.Id,
            TermId = t.TermId,
            ProjectCode = t.ProjectCode,
            NameEn = t.NameEn,
            NameVi = t.NameVi,
            Description = t.Description,
            Status = t.Status,
            ImportBatchId = t.ImportBatchId,
            Members = t.Members
                .OrderByDescending(m => m.IsLeader)
                .ThenBy(m => m.Student.StudentCode)
                .Select(m => new TeamMemberDto
                {
                    StudentId = m.StudentId,
                    StudentCode = m.Student.StudentCode,
                    FullName = m.Student.User.FullName,
                    Email = m.Student.User.Email,
                    Major = m.Student.Major,
                    Cohort = m.Student.Cohort,
                    IsLeader = m.IsLeader,
                })
                .ToList(),
            Supervisors = t.Supervisors
                .OrderByDescending(s => s.IsPrimary)
                .ThenBy(s => s.Lecturer.LecturerCode)
                .Select(s => new TeamSupervisorDto
                {
                    LecturerId = s.LecturerId,
                    LecturerCode = s.Lecturer.LecturerCode,
                    FullName = s.Lecturer.User.FullName,
                    Email = s.Lecturer.User.Email,
                    Department = s.Lecturer.Department,
                    IsPrimary = s.IsPrimary,
                })
                .ToList(),
            CreatedAt = t.CreatedAt,
        });

    /// <summary>
    /// Bộ phần OGA của một kỳ kèm trạng thái khoá (FR-ACD-07). Tổng trọng số được cộng TRONG C#
    /// chứ không bằng <c>SUM</c> của SQL: SQLite lưu <c>decimal</c> dưới dạng TEXT nên cộng ở
    /// database cho kết quả không đáng tin, và test tích hợp chạy trên SQLite.
    /// </summary>
    public static async Task<OgaComponentSetDto> ReadOgaComponentsAsync(
        this IApplicationDbContext db,
        int termId,
        CancellationToken cancellationToken)
    {
        var components = await db.OgaComponents
            .AsNoTracking()
            .Where(c => c.TermId == termId)
            .OrderBy(c => c.ReportNo)
            .Select(c => new OgaComponentDto
            {
                Id = c.Id,
                ReportNo = c.ReportNo,
                Name = c.Name,
                WeightPercent = c.WeightPercent,
                MinPartScore = c.MinPartScore,
            })
            .ToListAsync(cancellationToken);

        var scoreCount = await db.CountOgaScoresAsync(termId, cancellationToken);

        return new OgaComponentSetDto
        {
            TermId = termId,
            Components = components,
            TotalWeightPercent = components.Sum(c => c.WeightPercent),
            IsLocked = scoreCount > 0,
            OgaScoreCount = scoreCount,
        };
    }

    /// <summary>
    /// Số điểm OGA đã nhập của một kỳ — thứ quyết định cấu hình OGA còn sửa được không (FR-ACD-07).
    /// </summary>
    /// <remarks>
    /// Đi qua <c>Teams</c> vì <c>OgaScores</c> gắn với nhóm chứ không gắn thẳng với kỳ: điểm là
    /// của một sinh viên trong một nhóm, và nhóm mới thuộc kỳ.
    /// </remarks>
    public static Task<int> CountOgaScoresAsync(
        this IApplicationDbContext db,
        int termId,
        CancellationToken cancellationToken) =>
        db.OgaScores.CountAsync(s => s.Team.TermId == termId, cancellationToken);
}
