using TriAssess.Application.Common.Models;

namespace TriAssess.Application.Common.Abstractions;

/// <summary>
/// LỚP 2 của mô hình phân quyền (NFR-05): đúng account role rồi, nhưng người này có được PHÂN CÔNG
/// cho nhóm / mốc / vai đang thao tác không.
/// </summary>
/// <remarks>
/// <para>
/// MỘT service duy nhất cho toàn hệ thống, không phải một đoạn <c>if</c> trong từng handler. Lý do
/// rất cụ thể: <c>BR-02</c> (GVHD không ngồi hội đồng của nhóm mình), <c>BR-05</c> (chỉ leader ghi)
/// và <c>BR-12</c> (tính liên tục của phản biện) đều đọc CÙNG BỘ DỮ LIỆU — <c>TeamMembers</c>,
/// <c>TeamSupervisors</c>, <c>CouncilMembers</c>. Viết lại ở từng handler là bảo đảm ba chỗ sẽ
/// lệch nhau sau vài tháng (CLAUDE.md §2.4, §6).
/// </para>
/// <para>
/// <b>Hiện trạng:</b> <c>TeamMembers</c> và <c>TeamSupervisors</c> đã có (module ACD).
/// <c>CouncilMembers</c> thuộc module SCH nên <see cref="AssignmentsDto.CouncilMemberships"/> vẫn
/// là mảng rỗng — hợp đồng API không đổi khi SCH lên, chỉ phần đọc dữ liệu trong
/// <c>AssignmentGuard</c> được điền thêm (api doc §3.10).
/// </para>
/// <para>
/// Guard KHÔNG thay lớp 1: endpoint vẫn phải có <c>[Authorize(Roles = ...)]</c>. Hai lớp trả hai mã
/// lỗi khác nhau — <c>FORBIDDEN_ROLE</c> và <c>FORBIDDEN_ASSIGNMENT</c> — và NFR-05 yêu cầu test
/// phủ cả hai.
/// </para>
/// </remarks>
public interface IAssignmentGuard
{
    /// <summary>
    /// Mọi phân công còn hiệu lực của một người. Dùng để VẼ GIAO DIỆN (<c>/auth/me</c>,
    /// <c>GET /users/{id}</c>) và để báo cho Admin biết cần thay người khi vô hiệu hoá tài khoản.
    /// </summary>
    Task<AssignmentsDto> GetAssignmentsAsync(int userId, CancellationToken cancellationToken);

    /// <summary>
    /// Người này có phải LEADER của nhóm không (BR-05 — leader là người duy nhất thực hiện các
    /// thao tác ghi của nhóm).
    /// </summary>
    Task<bool> IsTeamLeaderAsync(int userId, int teamId, CancellationToken cancellationToken);

    /// <summary>Người này có phải thành viên (bất kể leader hay không) của nhóm.</summary>
    Task<bool> IsTeamMemberAsync(int userId, int teamId, CancellationToken cancellationToken);

    /// <summary>Người này có phải GVHD của nhóm (nguồn con người của trụ Internal).</summary>
    Task<bool> IsTeamSupervisorAsync(int userId, int teamId, CancellationToken cancellationToken);

    /// <summary>
    /// Ném <c>403 FORBIDDEN_ASSIGNMENT</c> nếu người gọi không phải leader của nhóm.
    /// </summary>
    /// <remarks>
    /// 403 chứ không 404: người gọi là thành viên nhóm thì được phép BIẾT nhóm tồn tại, chỉ không
    /// được ghi. Khi người gọi không liên quan gì tới nhóm, handler phải trả 404 TRƯỚC khi gọi hàm
    /// này (api doc §1.7).
    /// </remarks>
    Task EnsureTeamLeaderAsync(int userId, int teamId, CancellationToken cancellationToken);

    /// <summary>
    /// Ném <c>403 FORBIDDEN_ASSIGNMENT</c> nếu người gọi không phải GVHD của nhóm.
    /// </summary>
    /// <remarks>
    /// Dùng ở mọi thao tác mà đặc tả ghi <c>Lecturer +supervisor(team)</c> — duyệt phiên bản
    /// phiếu (<c>FR-REG-04</c>), chốt baseline (<c>FR-REG-05</c>), xác nhận trạng thái use case
    /// (<c>FR-REG-07</c>). Cùng lý do với <see cref="EnsureTeamLeaderAsync"/>: role
    /// <c>Lecturer</c> là lớp 1, "GVHD của chính nhóm này" là lớp 2 (BR-01).
    /// </remarks>
    Task EnsureTeamSupervisorAsync(int userId, int teamId, CancellationToken cancellationToken);
}
