using System.Data;
using System.Text.RegularExpressions;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Common.Errors;
using TriAssess.Application.Evidence.Common;
using TriAssess.Domain.Evidence;

namespace TriAssess.Application.Evidence.Commands;

/// <summary>
/// FR-EVD-07 · Leader đăng ký repository GitHub của nhóm — <c>docs/api/evd.md</c>.
/// </summary>
/// <remarks>
/// <para>
/// Hệ thống KIỂM được quyền truy cập trước khi lưu: một repository mà hệ thống không đọc được sẽ
/// làm niêm phong không lấy được commit (FR-EVD-05) và Analytics không đồng bộ được gì
/// (FR-ANL-01) — hai thứ đó chỉ lộ ra ở hạn nộp, quá muộn để nhóm sửa.
/// </para>
/// <para>
/// <b>Một repository chỉ thuộc một nhóm TRONG MỘT KỲ.</b> Cùng repository khai lại ở kỳ sau thì
/// được: nhóm làm tiếp đề tài cũ là chuyện bình thường, và khoá toàn cục biến nó thành một bức
/// tường mà không vai nào gỡ được từ giao diện.
/// </para>
/// <para>
/// <b>Mỗi nhóm MỘT repository đang hoạt động.</b> Đăng ký lần nữa thì bản cũ bị
/// <c>IsActive = 0</c>, không bị xoá: những commit đã dùng để chấm ở mốc trước phải còn truy được.
/// </para>
/// </remarks>
/// <param name="TeamId">Nhóm; người gọi phải là leader (BR-05).</param>
/// <param name="Repository"><c>owner/name</c> hoặc URL GitHub.</param>
/// <param name="DefaultBranch">Nhánh để niêm phong lấy HEAD; bỏ trống = nhánh mặc định của repo.</param>
public sealed record RegisterTeamRepositoryCommand(
    int TeamId,
    string Repository,
    string? DefaultBranch) : IRequest<TeamRepositoryDto>;

internal sealed class RegisterTeamRepositoryCommandValidator
    : AbstractValidator<RegisterTeamRepositoryCommand>
{
    public RegisterTeamRepositoryCommandValidator()
    {
        RuleFor(x => x.Repository)
            .NotEmpty().WithMessage("Thiếu đường dẫn repository.")
            .MaximumLength(300).WithMessage("Đường dẫn repository tối đa 300 ký tự.");

        RuleFor(x => x.DefaultBranch)
            .MaximumLength(100).WithMessage("Tên nhánh tối đa 100 ký tự.");
    }
}

/// <summary>
/// FR-EVD-07 · Tách <c>owner/name</c>, kiểm quyền truy cập qua GitHub, rồi lưu và tắt bản cũ.
/// </summary>
/// <remarks>
/// <para>Quy tắc: BR-05 (chỉ leader) · NFR-10 (gọi ngoài có timeout và retry).
/// Lỗi: VALIDATION_FAILED · REPOSITORY_URL_INVALID · REPOSITORY_NOT_ACCESSIBLE ·
/// REPOSITORY_TAKEN_BY_ANOTHER_TEAM · DEPENDENCY_UNAVAILABLE · NOT_FOUND · FORBIDDEN_ROLE ·
/// FORBIDDEN_ASSIGNMENT.</para>
/// <para>
/// GitHub được gọi TRƯỚC khi mở đường ghi và KHÔNG trong transaction (CLAUDE.md §2.5): giữ khoá
/// dòng trong lúc chờ một dịch vụ ngoài là cách làm nghẽn cả đường ghi. Hệ quả là hai lần đăng ký
/// song song cùng một repository đều qua được phép kiểm — unique index
/// <c>(TermId, Provider, Owner, Name)</c> chặn một bên thành <c>409</c>, và đó là lưới an toàn
/// đúng chỗ.
/// </para>
/// <para>
/// <c>DEPENDENCY_UNAVAILABLE</c> (GitHub lỗi) được phép ở ĐÂY nhưng không ở job niêm phong: ở đây
/// nhóm chỉ cần thử lại, còn niêm phong thì không được chờ ai (NFR-10).
/// </para>
/// </remarks>
public sealed class RegisterTeamRepositoryCommandHandler(
    IApplicationDbContext db,
    EvidenceAccess access,
    IGitHubRepositoryClient gitHub)
    : IRequestHandler<RegisterTeamRepositoryCommand, TeamRepositoryDto>
{
    public async Task<TeamRepositoryDto> Handle(
        RegisterTeamRepositoryCommand request,
        CancellationToken cancellationToken)
    {
        var studentId = await access.EnsureTeamLeaderAsync(request.TeamId, cancellationToken);

        var (owner, name) = GitHubRepositoryReference.Parse(request.Repository);

        var termId = await db.Teams
            .Where(t => t.Id == request.TeamId)
            .Select(t => t.TermId)
            .FirstAsync(cancellationToken);

        // Chỉ chặn trong PHẠM VI KỲ: cùng repository ở kỳ khác là nhóm làm tiếp đề tài cũ, không
        // phải nhóm này chép của nhóm kia.
        var takenByOther = await db.TeamRepositories.AnyAsync(
            r => r.TermId == termId
                && r.Provider == RepositoryProviders.GitHub
                && r.Owner == owner
                && r.Name == name
                && r.TeamId != request.TeamId,
            cancellationToken);

        if (takenByOther) throw EvidenceErrors.RepositoryTakenByAnotherTeam($"{owner}/{name}");

        var accessResult = await gitHub.CheckAccessAsync(owner, name, cancellationToken);

        var defaultBranch = accessResult.Status switch
        {
            GitHubAccessStatus.Accessible =>
                string.IsNullOrWhiteSpace(request.DefaultBranch)
                    ? accessResult.DefaultBranch!
                    : request.DefaultBranch.Trim(),

            GitHubAccessStatus.Unavailable => throw EvidenceErrors.GitHubUnavailable(),

            _ => throw EvidenceErrors.RepositoryNotAccessible($"{owner}/{name}"),
        };

        var repositoryId = await db.ExecuteInTransactionAsync(
            async ct =>
            {
                // Đọc LẠI trong lambda: operation có thể chạy lại với change tracker đã xoá sạch
                // (CLAUDE.md bẫy #9).
                var existing = await db.TeamRepositories
                    .Where(r => r.TeamId == request.TeamId)
                    .ToListAsync(ct);

                // Bản của CHÍNH nhóm với cùng (owner, name) thì BẬT LẠI thay vì thêm dòng mới:
                // khoá nghiệp vụ là (kỳ, provider, owner, name) nên thêm mới sẽ vi phạm unique
                // index — nhóm nằm trong đúng một kỳ nên hai dòng của nó luôn cùng kỳ.
                var sameRepository = existing.FirstOrDefault(
                    r => r.Provider == RepositoryProviders.GitHub
                        && r.Owner == owner
                        && r.Name == name);

                // TẮT BẢN CŨ TRƯỚC, lưu, rồi mới bật bản mới. Hai lần lưu là bắt buộc: unique
                // index có điều kiện `WHERE IsActive = 1` được kiểm theo TỪNG lệnh ghi, nên gộp
                // vào một SaveChanges sẽ bị từ chối khi database tình cờ chạy lệnh bật trước lệnh
                // tắt — và thứ tự đó không có gì bảo đảm.
                var deactivated = existing
                    .Where(r => !ReferenceEquals(r, sameRepository) && r.IsActive)
                    .ToList();

                if (deactivated.Count > 0)
                {
                    foreach (var other in deactivated) other.IsActive = false;

                    await db.SaveChangesAsync(ct);
                }

                TeamRepository repository;

                if (sameRepository is not null)
                {
                    // Mốc đồng bộ thuộc về nhánh CŨ. Giữ nó thì commit của nhánh mới có trước mốc đó
                    // không bao giờ được đọc (FR-ANL-01).
                    if (sameRepository.DefaultBranch != defaultBranch) sameRepository.LastSyncedAt = null;

                    sameRepository.DefaultBranch = defaultBranch;
                    sameRepository.IsActive = true;
                    sameRepository.RegisteredByStudentId = studentId;
                    repository = sameRepository;
                }
                else
                {
                    repository = new TeamRepository
                    {
                        TeamId = request.TeamId,
                        TermId = termId,
                        Provider = RepositoryProviders.GitHub,
                        Owner = owner,
                        Name = name,
                        DefaultBranch = defaultBranch,
                        IsActive = true,
                        RegisteredByStudentId = studentId,
                    };

                    db.TeamRepositories.Add(repository);
                }

                await db.SaveChangesAsync(ct);

                return repository.Id;
            },
            IsolationLevel.Serializable,
            cancellationToken);

        var saved = await db.TeamRepositories
            .AsNoTracking()
            .FirstAsync(r => r.Id == repositoryId, cancellationToken);

        return saved.ToDto();
    }
}

/// <summary>
/// Tách <c>owner</c> và <c>name</c> từ thứ người dùng dán vào.
/// </summary>
/// <remarks>
/// Nhận cả bốn dạng mà người ta thực sự dán: <c>owner/name</c>,
/// <c>https://github.com/owner/name</c>, dạng có <c>.git</c> ở cuối, và dạng có đường dẫn con
/// (<c>/tree/main</c>). Từ chối những dạng đó rồi để người dùng tự sửa là tạo ra một lỗi không cần
/// thiết cho một thao tác họ chỉ làm một lần.
/// </remarks>
public static class GitHubRepositoryReference
{
    private static readonly Regex Pattern = new(
        @"^(?:https?://(?:www\.)?github\.com/)?(?<owner>[A-Za-z0-9](?:[A-Za-z0-9-]{0,38}))/(?<name>[A-Za-z0-9._-]{1,100}?)(?:\.git)?(?:/.*)?$",
        RegexOptions.Compiled | RegexOptions.IgnoreCase,
        TimeSpan.FromSeconds(1));

    public static (string Owner, string Name) Parse(string value)
    {
        var trimmed = value.Trim().TrimEnd('/');
        var match = Pattern.Match(trimmed);

        if (!match.Success) throw EvidenceErrors.RepositoryUrlInvalid(value);

        return (match.Groups["owner"].Value, match.Groups["name"].Value);
    }
}

/// <summary>Map repository sang DTO — dùng bởi command và query.</summary>
public static class TeamRepositoryMapping
{
    public static TeamRepositoryDto ToDto(this TeamRepository repository) => new()
    {
        Id = repository.Id,
        TeamId = repository.TeamId,
        Provider = repository.Provider,
        Owner = repository.Owner,
        Name = repository.Name,
        FullName = repository.FullName,
        DefaultBranch = repository.DefaultBranch,
        IsActive = repository.IsActive,
        LastSyncedAt = repository.LastSyncedAt,
        RegisteredByStudentId = repository.RegisteredByStudentId,
        CreatedAt = repository.CreatedAt,
    };
}
