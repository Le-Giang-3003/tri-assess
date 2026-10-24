using System.Data;
using MediatR;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Common.Errors;
using TriAssess.Application.Registration.Common;
using TriAssess.Domain.Registration;

namespace TriAssess.Application.Registration.Commands;

/// <summary>
/// FR-REG-02 · Leader tạo phiên bản phiếu MỚI từ bản gần nhất — api doc §4.3.
/// </summary>
/// <remarks>
/// Không nhận gì ngoài <paramref name="TeamId"/>: tính năng được CHÉP từ bản trước, và việc sửa
/// chúng cùng Record of Changes là của <c>PATCH /registration-versions/{id}</c>. Tách hai bước
/// như vậy vì tiêu chí chấp nhận của FR-REG-02 nói "tính năng được chép từ phiên bản trước" —
/// nếu lệnh tạo cũng nhận cả tập tính năng thì không có gì bảo đảm bản mới thực sự bắt đầu từ
/// bản cũ, và Record of Changes sẽ mô tả một thay đổi mà hệ thống không thấy.
/// </remarks>
public sealed record CreateRegistrationVersionCommand(int TeamId)
    : IRequest<RegistrationVersionDetailDto>;

/// <summary>
/// FR-REG-02 · Tạo bản <c>Draft</c> kế tiếp: chép cả tập tính năng của bản gần nhất, đặt
/// <c>Sequence = max + 1</c>, nhãn theo quy ước <c>1.x</c>.
/// </summary>
/// <remarks>
/// <para>Quy tắc: BR-05 (chỉ leader) · BR-25 (không tạo phiên bản sau baseline).
/// Lỗi: REGISTRATION_INITIAL_VERSION_MISSING · REGISTRATION_BASELINE_EXISTS ·
/// REGISTRATION_VERSION_PENDING · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT · NOT_FOUND · CONFLICT.</para>
/// <para>
/// Cả hàm chạy trong transaction <c>Serializable</c> vì nó là ba lần <i>kiểm rồi ghi</i> chồng
/// nhau: "chưa có baseline", "không có bản đang chờ", và "số thứ tự = max + 1". Chỉ luật thứ ba
/// có ràng buộc database đỡ sau (unique <c>(TeamId, Sequence)</c>); hai luật đầu không có ràng
/// buộc nào ép được, nên hai request của hai thành viên cùng nhóm gửi cùng lúc sẽ cùng vượt qua
/// nếu kiểm ngoài transaction (CLAUDE.md §2.5).
/// </para>
/// </remarks>
public sealed class CreateRegistrationVersionCommandHandler(
    IApplicationDbContext db,
    RegistrationAccess access,
    ICurrentUser currentUser,
    IAssignmentGuard assignmentGuard)
    : IRequestHandler<CreateRegistrationVersionCommand, RegistrationVersionDetailDto>
{
    public async Task<RegistrationVersionDetailDto> Handle(
        CreateRegistrationVersionCommand request,
        CancellationToken cancellationToken)
    {
        var userId = currentUser.RequireUserId();

        await access.RequireTeamAsync(request.TeamId, cancellationToken);
        await assignmentGuard.EnsureTeamLeaderAsync(userId, request.TeamId, cancellationToken);

        var versionId = await db.ExecuteInTransactionAsync(
            ct => CreateAsync(request.TeamId, ct),
            IsolationLevel.Serializable,
            cancellationToken);

        return (await db.RequireVersionAsync(versionId, cancellationToken)).ToDetailDto();
    }

    /// <remarks>
    /// Operation có thể được CHẠY LẠI sau deadlock với change tracker đã xoá sạch, nên nó tự đọc
    /// trong thân mình mọi entity nó ghi (CLAUDE.md bẫy #9).
    /// </remarks>
    private async Task<int> CreateAsync(int teamId, CancellationToken cancellationToken)
    {
        await db.EnsureNoBaselineAsync(teamId, cancellationToken);
        await db.EnsureNoPendingVersionAsync(teamId, cancellationToken);

        var latest = await db.FindLatestAsync(teamId, cancellationToken)
            ?? throw RegistrationErrors.InitialVersionMissing();

        var sequence = await db.NextSequenceAsync(teamId, cancellationToken);

        var version = new RegistrationFormVersion
        {
            TeamId = teamId,
            Sequence = sequence,
            VersionLabel = RegistrationVersionLabels.ForSequence(sequence),
            Status = RegistrationVersionStatuses.Draft,
        };

        // Chép TÍNH NĂNG, không chép file và không chép Record of Changes: file là của bản trước
        // (bản mới phải được gửi kèm file của chính nó, FR-REG-03), còn Record of Changes mô tả
        // thay đổi của CHÍNH bản mới nên nó bắt đầu rỗng.
        foreach (var feature in latest.Features)
        {
            version.Features.Add(new RegisteredFeature
            {
                Code = feature.Code,
                Title = feature.Title,
                ActorName = feature.ActorName,
                Priority = feature.Priority,
                IsOutOfScope = feature.IsOutOfScope,
            });
        }

        db.RegistrationFormVersions.Add(version);
        await db.SaveChangesAsync(cancellationToken);

        return version.Id;
    }
}
