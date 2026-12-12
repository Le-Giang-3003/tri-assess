using Microsoft.EntityFrameworkCore;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Common.Errors;
using TriAssess.Domain.Academic;

namespace TriAssess.Application.Academic.Common;

/// <summary>
/// Luật về THÀNH PHẦN nhóm (FR-ACD-03, BR-05, BR-13) cần truy vấn database, dùng chung bởi
/// command tạo nhóm, command sửa nhóm và trình nhập danh sách nhóm từ Excel (FR-ACD-02).
/// </summary>
/// <remarks>
/// Ba chỗ đó phải ép CÙNG bộ luật. Nếu import lỏng hơn API thì một file Excel sẽ tạo được những
/// nhóm mà PM không tạo được bằng tay — và đó đúng là loại dữ liệu làm sập việc xếp lịch về sau.
/// </remarks>
public static class TeamCompositionRules
{
    /// <summary>
    /// Mỗi nhóm ĐÚNG MỘT leader (BR-05). Unique index có điều kiện đã ép ở database; hàm này tồn
    /// tại để có thông điệp nói rõ "khai mấy leader" thay vì một lỗi trùng khoá.
    /// </summary>
    public static void EnsureExactlyOneLeader(int leaderCount)
    {
        if (leaderCount != 1) throw AcademicErrors.TeamLeaderRequired(leaderCount);
    }

    /// <summary>
    /// Tối đa <c>AcademicDefaults.MaxSupervisorsPerTeam</c> GVHD, và nếu có GVHD thì đúng một
    /// người là chính (BR-13).
    /// </summary>
    public static void EnsureSupervisorShape(int supervisorCount, int primaryCount)
    {
        if (supervisorCount > AcademicDefaults.MaxSupervisorsPerTeam)
        {
            throw AcademicErrors.TeamTooManySupervisors(
                AcademicDefaults.MaxSupervisorsPerTeam, supervisorCount);
        }

        if (supervisorCount > 0 && primaryCount != 1)
        {
            throw AcademicErrors.TeamPrimarySupervisorRequired();
        }
    }

    /// <summary>
    /// Một sinh viên thuộc ĐÚNG MỘT nhóm mỗi kỳ (Database Design §3.4).
    /// </summary>
    /// <remarks>
    /// Không ép được bằng unique index: ràng buộc là <c>(TermId, StudentId)</c> nhưng <c>TermId</c>
    /// sống ở <c>Teams</c>, không ở <c>TeamMembers</c>. Vì vậy nó là luật của tầng Application, và
    /// chỗ gọi phải nằm trong transaction cùng với lệnh ghi (SRS §5.1 cột Tầng).
    /// </remarks>
    /// <param name="excludeTeamId">Nhóm đang sửa — thành viên của chính nó không tính là xung đột.</param>
    public static async Task EnsureStudentsNotInOtherTeamAsync(
        IApplicationDbContext db,
        int termId,
        IReadOnlyCollection<int> studentIds,
        int? excludeTeamId,
        CancellationToken cancellationToken)
    {
        if (studentIds.Count == 0) return;

        var conflict = await db.TeamMembers
            .AsNoTracking()
            .Where(m => m.Team.TermId == termId
                        && studentIds.Contains(m.StudentId)
                        && m.TeamId != excludeTeamId)
            .Select(m => new { m.Student.StudentCode, m.Team.ProjectCode })
            .FirstOrDefaultAsync(cancellationToken);

        if (conflict is not null)
        {
            throw AcademicErrors.StudentAlreadyInTeam(conflict.StudentCode, conflict.ProjectCode);
        }
    }

    /// <summary>
    /// Mọi <c>studentId</c> phải có hồ sơ sinh viên đã import (BR-06: tài khoản chỉ sinh ra từ
    /// import).
    /// </summary>
    public static async Task EnsureStudentsExistAsync(
        IApplicationDbContext db,
        IReadOnlyCollection<int> studentIds,
        CancellationToken cancellationToken)
    {
        if (studentIds.Count == 0) return;

        var found = await db.Students
            .AsNoTracking()
            .Where(s => studentIds.Contains(s.UserId))
            .Select(s => s.UserId)
            .ToListAsync(cancellationToken);

        var missing = studentIds.Except(found).ToList();

        if (missing.Count > 0)
        {
            throw new NotFoundException("hồ sơ sinh viên", string.Join(", ", missing));
        }
    }

    /// <summary>Mọi <c>lecturerId</c> phải có hồ sơ giảng viên đã import (FR-ACD-06).</summary>
    public static async Task EnsureLecturersExistAsync(
        IApplicationDbContext db,
        IReadOnlyCollection<int> lecturerIds,
        CancellationToken cancellationToken)
    {
        if (lecturerIds.Count == 0) return;

        var found = await db.Lecturers
            .AsNoTracking()
            .Where(l => lecturerIds.Contains(l.UserId))
            .Select(l => l.UserId)
            .ToListAsync(cancellationToken);

        var missing = lecturerIds.Except(found).ToList();

        if (missing.Count > 0)
        {
            throw new NotFoundException("hồ sơ giảng viên", string.Join(", ", missing));
        }
    }

    /// <summary>
    /// Thành phần nhóm chỉ sửa được TRƯỚC khi mốc đầu tiên của kỳ mở đăng ký slot (api doc §4.2).
    /// </summary>
    /// <remarks>
    /// Lý do không phải hình thức: từ lúc đợt đăng ký mở, lịch và hội đồng được xếp theo DANH SÁCH
    /// NHÓM hiện tại, và <c>BR-02</c> (GVHD không ngồi hội đồng của nhóm mình) được kiểm trên đúng
    /// danh sách GVHD lúc đó. Thêm một GVHD sau khi đã xếp lịch có thể làm một hội đồng vi phạm
    /// BR-02 mà không ai chạm vào hội đồng đó.
    /// </remarks>
    public static async Task EnsureCompositionEditableAsync(
        IApplicationDbContext db,
        int termId,
        CancellationToken cancellationToken)
    {
        var openedRoundName = await db.AssessmentRounds
            .AsNoTracking()
            .Where(r => r.TermId == termId && r.Status != RoundStatuses.Draft)
            .OrderBy(r => r.Sequence)
            .Select(r => r.Name)
            .FirstOrDefaultAsync(cancellationToken);

        if (openedRoundName is not null)
        {
            throw AcademicErrors.TeamCompositionLocked(openedRoundName);
        }
    }
}
