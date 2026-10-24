using System.Data;
using System.Text.Json;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using TriAssess.Application.Academic.Common;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Common.Errors;
using TriAssess.Domain.Academic;
using TriAssess.Domain.Framework;
using TriAssess.Domain.SystemConfig;

namespace TriAssess.Application.Academic.Commands;

/// <summary>
/// FR-ACD-09 [v1.1] · Tạo chuỗi mốc của một kỳ mới bằng cách CLONE từ một kỳ đã có — api doc §4.2.
/// </summary>
/// <remarks>
/// Đây là điều kiện tiên quyết của mục tiêu thứ hai của đề tài: trường chạy pilot kỳ sau với quy
/// định có thể đã đổi. Nếu phải sửa code để dựng chuỗi mốc kỳ mới thì hệ thống chết khi nhóm tốt
/// nghiệp (SRS §3.2.3).
/// </remarks>
public sealed record CloneTermRoundsCommand(
    int TargetTermId,
    int SourceTermId,
    string FrameworkStrategy) : IRequest<TermCloneResultDto>;

/// <summary>Kết quả một lần clone — api doc §4.2.</summary>
public sealed record TermCloneResultDto
{
    public required int Id { get; init; }
    public required int SourceTermId { get; init; }
    public required int TargetTermId { get; init; }

    /// <summary><c>KeepVersion</c> · <c>LatestPublished</c>.</summary>
    public required string FrameworkStrategy { get; init; }

    public required DateTime ClonedAt { get; init; }

    /// <summary>Chuỗi mốc vừa tạo, theo thứ tự. Mọi mốc ở <c>Draft</c>, cột thời gian <c>null</c>.</summary>
    public required IReadOnlyList<RoundDto> CreatedRounds { get; init; }
}

internal sealed class CloneTermRoundsCommandValidator : AbstractValidator<CloneTermRoundsCommand>
{
    public CloneTermRoundsCommandValidator()
    {
        RuleFor(x => x.FrameworkStrategy)
            .Must(FrameworkStrategies.IsValid)
            .WithMessage($"`frameworkStrategy` phải là một trong: {string.Join(", ", FrameworkStrategies.All)}.");

        RuleFor(x => x.SourceTermId)
            .NotEqual(x => x.TargetTermId)
            .WithMessage("Kỳ nguồn và kỳ đích phải khác nhau.");
    }
}

/// <summary>
/// FR-ACD-09 · Clone toàn bộ chuỗi mốc của kỳ nguồn sang kỳ đích: loại mốc, thứ tự,
/// <c>OutcomeMode</c>, các tham số, vai hội đồng, tài liệu bắt buộc và tham chiếu khung.
/// KHÔNG clone ngày, hạn, slot, lịch rảnh, hội đồng, nhóm hay kết quả.
/// </summary>
/// <remarks>
/// <para>
/// Quy tắc: BR-21 (không bao giờ clone khung ở trạng thái <c>Draft</c>) · NFR-13 (ghi
/// <c>AuditLogs</c>) · NFR-21 (dựng được chuỗi 5 mốc của Fall 2026 VÀ một chuỗi khác số mốc, chỉ
/// bằng cấu hình).
/// </para>
/// <para>
/// <b>Ba điểm dễ làm sai, và cách chặn:</b>
/// </para>
/// <para>
/// (1) <c>SourceRoundId</c> của mốc <c>SecondDefense</c> phải được ÁNH XẠ LẠI sang mốc tương ứng
/// trong kỳ đích. Trỏ nguyên sang kỳ cũ thì Council 2 của kỳ mới sẽ lấy hạng mục của kỳ trước —
/// một lỗi âm thầm và rất khó phát hiện. Ánh xạ đi theo <c>Sequence</c>, vì đó là khoá nghiệp vụ
/// của mốc trong kỳ.
/// </para>
/// <para>
/// (2) Mọi cột thời gian về <c>null</c>: <c>SlotRegistrationDeadline</c> của kỳ cũ áp vào kỳ mới
/// là một hạn đã trôi qua, và nó sẽ lặng lẽ chặn <c>Draft → SlotRegistration</c> theo cách khó hiểu.
/// </para>
/// <para>
/// (3) Kỳ đích phải chưa có mốc nào. Lần kiểm trong code CỘNG unique index
/// <c>UX_TermClones_TargetTermId</c>: hai lần clone song song thì một bên nhận lỗi trùng khoá
/// thay vì cả hai cùng tạo mốc (CLAUDE.md §2.5).
/// </para>
/// <para>
/// Toàn bộ chạy trong một transaction <c>Serializable</c>: clone nửa vời — có mốc, thiếu vai hội
/// đồng — là trạng thái mà PM không có cách nào tự sửa, vì endpoint clone sẽ từ chối lần hai.
/// </para>
/// <para>
/// Lỗi: VALIDATION_FAILED · TARGET_TERM_HAS_ROUNDS · SOURCE_TERM_HAS_NO_ROUNDS ·
/// FRAMEWORK_NO_PUBLISHED_VERSION · NOT_FOUND · FORBIDDEN_ROLE · CONFLICT.
/// </para>
/// </remarks>
public sealed class CloneTermRoundsCommandHandler(
    IApplicationDbContext db,
    ICurrentUser currentUser,
    IDateTimeProvider clock)
    : IRequestHandler<CloneTermRoundsCommand, TermCloneResultDto>
{
    public async Task<TermCloneResultDto> Handle(
        CloneTermRoundsCommand request,
        CancellationToken cancellationToken)
    {
        await EnsureTermsExistAsync(request, cancellationToken);

        var clone = await db.ExecuteInTransactionAsync(
            ct => CloneAsync(request, ct),
            IsolationLevel.Serializable,
            cancellationToken);

        var createdRounds = await db.AssessmentRounds
            .AsNoTracking()
            .Where(r => r.TermId == request.TargetTermId)
            .OrderBy(r => r.Sequence)
            .ProjectToDto()
            .ToListAsync(cancellationToken);

        return new TermCloneResultDto
        {
            Id = clone.Id,
            SourceTermId = clone.SourceTermId,
            TargetTermId = clone.TargetTermId,
            FrameworkStrategy = clone.FrameworkStrategy,
            ClonedAt = clone.ClonedAt,
            CreatedRounds = createdRounds,
        };
    }

    private async Task EnsureTermsExistAsync(CloneTermRoundsCommand request, CancellationToken cancellationToken)
    {
        if (!await db.Terms.AnyAsync(t => t.Id == request.SourceTermId, cancellationToken))
        {
            throw new NotFoundException("kỳ nguồn", request.SourceTermId);
        }

        if (!await db.Terms.AnyAsync(t => t.Id == request.TargetTermId, cancellationToken))
        {
            throw new NotFoundException("kỳ đích", request.TargetTermId);
        }
    }

    /// <remarks>
    /// Tự đọc mọi thứ trong thân hàm: operation có thể chạy lại sau deadlock với change tracker
    /// đã xoá sạch (CLAUDE.md bẫy #9).
    /// </remarks>
    private async Task<TermClone> CloneAsync(
        CloneTermRoundsCommand request,
        CancellationToken cancellationToken)
    {
        var targetRoundCount = await db.AssessmentRounds
            .CountAsync(r => r.TermId == request.TargetTermId, cancellationToken);

        if (targetRoundCount > 0) throw AcademicErrors.TargetTermHasRounds(targetRoundCount);

        var sourceRounds = await db.AssessmentRounds
            .AsNoTracking()
            .Include(r => r.CouncilRoles)
            .Include(r => r.RequiredArtifactTypes)
            .Include(r => r.Framework)
            .Where(r => r.TermId == request.SourceTermId)
            .OrderBy(r => r.Sequence)
            .ToListAsync(cancellationToken);

        if (sourceRounds.Count == 0) throw AcademicErrors.SourceTermHasNoRounds();

        // Thứ tự trong kỳ là khoá nghiệp vụ của mốc, nên nó cũng là cách ánh xạ mốc nguồn sang
        // mốc tương ứng của kỳ đích — xem điểm (1) ở ghi chú của lớp.
        var sequenceBySourceRoundId = sourceRounds.ToDictionary(r => r.Id, r => r.Sequence);
        var clonedBySequence = new Dictionary<int, AssessmentRound>();

        foreach (var source in sourceRounds)
        {
            var cloned = new AssessmentRound
            {
                TermId = request.TargetTermId,
                MilestoneType = source.MilestoneType,
                OutcomeMode = source.OutcomeMode,
                Name = source.Name,
                Sequence = source.Sequence,
                FrameworkId = await ResolveFrameworkIdAsync(source, request.FrameworkStrategy, cancellationToken),

                // Mọi cột thời gian về null — xem điểm (2) ở ghi chú của lớp.
                SlotRegistrationDeadline = null,

                FinalizeCutoffHours = source.FinalizeCutoffHours,
                RequiredTeamSlots = source.RequiredTeamSlots,
                TeamsPerCouncilSlot = source.TeamsPerCouncilSlot,
                MaxSessionsPerLecturer = source.MaxSessionsPerLecturer,
                ReviewerPolicy = source.ReviewerPolicy,
                DecisionPublishHours = source.DecisionPublishHours,
                Status = RoundStatuses.Draft,
            };

            foreach (var role in source.CouncilRoles)
            {
                cloned.CouncilRoles.Add(new RoundCouncilRole
                {
                    CouncilRole = role.CouncilRole,
                    MemberCount = role.MemberCount,
                });
            }

            foreach (var artifactType in source.RequiredArtifactTypes)
            {
                cloned.RequiredArtifactTypes.Add(new RoundRequiredArtifactType
                {
                    ArtifactTypeCode = artifactType.ArtifactTypeCode,
                });
            }

            clonedBySequence[source.Sequence] = cloned;
            db.AssessmentRounds.Add(cloned);
        }

        // Ánh xạ lại mốc nguồn bằng NAVIGATION, không bằng Id: mốc đích chưa có Id trước
        // SaveChanges, và CHECK constraint CK_AssessmentRounds_FrameworkOrSourceRound chạy trên
        // từng lệnh INSERT — ghi mốc SecondDefense với SourceRoundId = null rồi sửa sau sẽ bị
        // database từ chối ngay ở lệnh đầu. Gán navigation để EF tự sắp thứ tự insert và tự điền
        // khoá ngoại trong CÙNG MỘT lần lưu.
        foreach (var source in sourceRounds.Where(r => r.SourceRoundId is not null))
        {
            var sourceSequence = sequenceBySourceRoundId.GetValueOrDefault(source.SourceRoundId!.Value);

            // Mốc nguồn trỏ ra ngoài kỳ (dữ liệu cũ sai) thì không ánh xạ được. Thà để trống — và
            // bị preflight của FR-ACD-08 chặn với thông điệp rõ — còn hơn trỏ sang kỳ cũ. Mốc
            // SecondDefense không có mốc nguồn sẽ bị CHECK constraint từ chối, nên trường hợp này
            // làm cả lần clone thất bại thay vì tạo ra dữ liệu sai.
            if (sourceSequence == 0) continue;

            clonedBySequence[source.Sequence].SourceRound = clonedBySequence[sourceSequence];
        }

        await db.SaveChangesAsync(cancellationToken);

        var now = clock.UtcNow;

        var termClone = new TermClone
        {
            SourceTermId = request.SourceTermId,
            TargetTermId = request.TargetTermId,
            FrameworkStrategy = request.FrameworkStrategy,
            CreatedRoundIds = JsonSerializer.Serialize(
                clonedBySequence.OrderBy(pair => pair.Key).Select(pair => pair.Value.Id).ToList()),
            ClonedByUserId = currentUser.RequireUserId(),
            ClonedAt = now,
        };

        db.TermClones.Add(termClone);

        // Tiêu chí chấp nhận của FR-ACD-09 đòi ghi lại kỳ nguồn, kỳ đích, người thực hiện, thời
        // điểm và danh sách mốc đã tạo. Bảng TermClones giữ đủ, nhưng AuditLogs là nơi Admin tra
        // cứu (FR-USR-03) nên ghi thêm một dòng ở đó.
        db.AuditLogs.Add(new AuditLog
        {
            UserId = currentUser.UserId,
            Action = AuditActions.TermRoundsCloned,
            EntityType = nameof(Term),
            EntityId = request.TargetTermId.ToString(),
            NewValues = JsonSerializer.Serialize(new
            {
                sourceTermId = request.SourceTermId,
                targetTermId = request.TargetTermId,
                frameworkStrategy = request.FrameworkStrategy,
                createdRoundCount = clonedBySequence.Count,
            }),
            IpAddress = currentUser.IpAddress,
            CreatedAt = now,
        });

        await db.SaveChangesAsync(cancellationToken);

        return termClone;
    }

    /// <summary>
    /// Khung của mốc đích theo chiến lược PM chọn (FR-ACD-09).
    /// </summary>
    /// <remarks>
    /// <c>KeepVersion</c> giữ đúng phiên bản kỳ nguồn đang dùng — kết quả hai kỳ so sánh được với
    /// nhau. <c>LatestPublished</c> trỏ sang phiên bản <c>Published</c> MỚI NHẤT cùng
    /// <c>MilestoneType</c>, cho trường hợp quy định đã đổi giữa hai kỳ. Không bao giờ trỏ sang
    /// khung còn <c>Draft</c> (BR-21): khung <c>Draft</c> còn sửa được nên quyết định dựa trên nó
    /// sẽ không truy vết được.
    /// <para>
    /// Mốc <c>SecondDefense</c> không có khung nên trả <c>null</c> ở cả hai chiến lược.
    /// </para>
    /// </remarks>
    private async Task<int?> ResolveFrameworkIdAsync(
        AssessmentRound source,
        string strategy,
        CancellationToken cancellationToken)
    {
        if (source.FrameworkId is null) return null;
        if (strategy == FrameworkStrategies.KeepVersion) return source.FrameworkId;

        var frameworkCode = source.Framework?.Code
            ?? await db.AssessmentFrameworks
                .AsNoTracking()
                .Where(f => f.Id == source.FrameworkId)
                .Select(f => f.Code)
                .FirstAsync(cancellationToken);

        var latest = await db.AssessmentFrameworks
            .AsNoTracking()
            .Where(f => f.Code == frameworkCode
                        && f.MilestoneType == source.MilestoneType
                        && f.Status == FrameworkStatuses.Published)
            .OrderByDescending(f => f.Version)
            .Select(f => (int?)f.Id)
            .FirstOrDefaultAsync(cancellationToken);

        return latest ?? throw AcademicErrors.FrameworkNoPublishedVersion(
            frameworkCode, source.MilestoneType);
    }
}
