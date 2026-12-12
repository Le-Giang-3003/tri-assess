using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Common.Errors;
using TriAssess.Application.Observations.Common;
using TriAssess.Domain.Observations;

namespace TriAssess.Application.Observations.Commands;

/// <summary>
/// FR-OBS-02 · Leader khai bảng đóng góp của nhóm cho một mốc — <c>docs/api/obs.md</c>.
/// </summary>
/// <remarks>
/// <para>
/// Bảng này là lời khai của trụ Internal, và nó nuôi ba nhận định: <c>C4</c> (có bảng phân công và
/// bằng chứng đóng góp), <c>A1</c> (từng người chứng minh được phần mình làm), <c>R2-05</c> (chênh
/// lệch khai so với commit thật).
/// </para>
/// <para>
/// <b><c>ownedPaths</c> là thứ làm bảng này khác một bảng phân công thông thường.</b> Nó biến lời
/// khai <i>"tôi làm phần X"</i> thành tập mẫu glob mà Analytics đối chiếu được với commit thật
/// (metric <c>owned_path_commit_share</c>, FR-ANL-03). Khai mà để trống cột đó thì nhận định
/// <c>A1</c> không có bằng chứng Industry nào — API **không** chặn, nhưng response nói rõ qua
/// <c>ownedPaths</c> rỗng.
/// </para>
/// <para>
/// Thay CẢ BẢNG (<c>PUT</c>): tổng tỉ lệ phải bằng 100, nên sửa từng dòng sẽ để bảng ở trạng thái
/// không hợp lệ giữa hai request. Gửi cả bảng cho phép kiểm tổng trong một lần ghi.
/// </para>
/// </remarks>
public sealed record ReplaceContributionsCommand(
    int RoundId,
    int TeamId,
    IReadOnlyList<ContributionInput> Rows) : IRequest<ContributionSetDto>;

/// <summary>Kiểm hình dạng đầu vào của bảng đóng góp (FR-OBS-02).</summary>
/// <remarks>
/// Chỉ những gì kiểm được mà KHÔNG cần truy vấn: tổng tỉ lệ, dải giá trị, dòng trùng sinh viên.
/// "Đúng danh sách thành viên của nhóm" cần đọc database nên nó thuộc handler (CLAUDE.md §2.1).
/// </remarks>
internal sealed class ReplaceContributionsCommandValidator : AbstractValidator<ReplaceContributionsCommand>
{
    public ReplaceContributionsCommandValidator()
    {
        RuleFor(x => x.Rows).NotEmpty()
            .WithMessage("Bảng đóng góp phải có ít nhất một dòng.");

        RuleFor(x => x.Rows)
            .Must(rows => rows.Select(r => r.StudentId).Distinct().Count() == rows.Count)
            .WithMessage("Mỗi sinh viên chỉ có một dòng trong bảng đóng góp.");

        // Tổng = 100 kiểm được ở đây vì nó chỉ phụ thuộc chính request. Dung sai 0.05 là dung sai
        // LÀM TRÒN của decimal(5,2) — ba người chia nhau là 33.33 × 3 = 99.99 — không phải một
        // ngưỡng nghiệp vụ mà NFR-21 nói tới.
        RuleFor(x => x.Rows)
            .Must(rows => ContributionRules.IsTotalShareValid(rows.Sum(r => r.SharePercent)))
            .WithMessage(
                $"Tổng tỉ lệ đóng góp phải bằng {ContributionRules.RequiredTotalSharePercent:0.##}.");

        RuleForEach(x => x.Rows).ChildRules(row =>
        {
            row.RuleFor(r => r.RoleTitle).NotEmpty().MaximumLength(100);
            row.RuleFor(r => r.SharePercent).InclusiveBetween(0m, 100m);
            row.RuleFor(r => r.ManHours).GreaterThanOrEqualTo(0m);
            row.RuleFor(r => r.DevelopmentWork).MaximumLength(1000);
            row.RuleFor(r => r.DocumentationWork).MaximumLength(1000);
            row.RuleFor(r => r.OwnedPaths).MaximumLength(2000);
            row.RuleFor(r => r.Note).MaximumLength(1000);
        });
    }
}

/// <summary>FR-OBS-02 · Thay cả bảng đóng góp sau khi kiểm leader, niêm phong và danh sách nhóm.</summary>
/// <remarks>
/// <para>Quy tắc: BR-05 (chỉ leader ghi) · BR-40 · NFR-13.
/// Lỗi: VALIDATION_FAILED · OBSERVATION_SEALED · CONTRIBUTION_MEMBERS_MISMATCH · NOT_FOUND ·
/// FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT.</para>
/// <para>
/// <b>Bảng phải phủ ĐÚNG danh sách thành viên</b> — không thiếu ai, không có người ngoài. Thiếu
/// một người nghĩa là nhận định <c>C4</c> không có gì để so cho người đó; thêm người ngoài nghĩa
/// là tổng 100 được chia cho một tập người khác với tập được chấm.
/// </para>
/// <para>
/// Thay cả bảng là XOÁ dòng cũ rồi thêm dòng mới trong MỘT lần lưu. Dấu xác nhận của GVHD mất theo
/// — đúng: bảng đã đổi thì lời xác nhận cũ không còn nói về bảng này nữa (FR-OBS-01).
/// </para>
/// </remarks>
public sealed class ReplaceContributionsCommandHandler(
    IApplicationDbContext db,
    ObservationAccess access,
    OgaReader ogaReader)
    : IRequestHandler<ReplaceContributionsCommand, ContributionSetDto>
{
    public async Task<ContributionSetDto> Handle(
        ReplaceContributionsCommand request,
        CancellationToken cancellationToken)
    {
        await access.RequireRoundAsync(request.RoundId, cancellationToken);
        await access.EnsureTeamLeaderAsync(request.TeamId, cancellationToken);

        var submission = await access.FindSubmissionAsync(
            request.TeamId, request.RoundId, cancellationToken);

        ObservationAccess.EnsureNotSealed(submission);

        var members = (await ogaReader.ReadStudentsAsync(request.TeamId, cancellationToken))
            .Select(s => s.StudentId)
            .ToHashSet();

        var declared = request.Rows.Select(r => r.StudentId).ToHashSet();

        var missing = members.Except(declared).ToList();
        var unexpected = declared.Except(members).ToList();

        if (missing.Count > 0 || unexpected.Count > 0)
        {
            throw ObservationErrors.ContributionMembersMismatch(missing, unexpected);
        }

        var existing = await db.ContributionDeclarations
            .Where(c => c.TeamId == request.TeamId && c.RoundId == request.RoundId)
            .ToListAsync(cancellationToken);

        db.ContributionDeclarations.RemoveRange(existing);

        foreach (var row in request.Rows)
        {
            db.ContributionDeclarations.Add(new ContributionDeclaration
            {
                TeamId = request.TeamId,
                RoundId = request.RoundId,
                StudentId = row.StudentId,
                RoleTitle = row.RoleTitle,
                DevelopmentWork = row.DevelopmentWork,
                DocumentationWork = row.DocumentationWork,
                OwnedPaths = row.OwnedPaths,
                ManHours = row.ManHours,
                SharePercent = row.SharePercent,
                Note = row.Note,
            });
        }

        await db.SaveChangesAsync(cancellationToken);

        return await ContributionReader.ReadAsync(db, request.RoundId, request.TeamId, cancellationToken);
    }
}
