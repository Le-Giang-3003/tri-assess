using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Common.Errors;
using TriAssess.Application.Observations.Common;
using TriAssess.Domain.Observations;
using TriAssess.Domain.Scheduling;
using TriAssess.Domain.Triangulation;

namespace TriAssess.Application.Observations.Commands;

/// <summary>
/// FR-OBS-11 · Một thành viên hội đồng thêm MỘT DÒNG biên bản — <c>docs/api/obs.md</c>.
/// </summary>
/// <remarks>
/// <para>
/// <b>Vì sao biên bản là danh sách DÒNG chứ không phải một ô văn bản.</b> Ở Review 1, Review 2
/// và Council 1.1 KHÔNG có Thư ký, các phản biện phải tự ghi. Một ô văn bản dùng chung thì người
/// này lưu sẽ đè mất đoạn người kia đang viết — nên biên bản phải chia nhỏ tới mức mà hai người
/// không bao giờ sửa cùng một đơn vị dữ liệu, và mỗi đơn vị mang tên tác giả của nó để FR-TRI-06
/// nạp vào quyết định mà vẫn giữ được ai nói gì (NFR-14).
/// </para>
/// <para>
/// ⚠ <b>Phần đồng thời thật (SignalR) chưa hiện thực.</b> Mọi đường GHI của biên bản đi qua REST
/// như ở đây — đó là thiết kế, không phải thiếu sót (<c>docs/api/planned-endpoints.md</c>: hub chỉ
/// PHÁT LẠI thay đổi, không ghi gì). Thiếu hub nghĩa là client phải tự nạp lại để thấy dòng của
/// người khác, nên ngưỡng 2 giây của NFR-03 chưa đạt được. Xem AGENTS.md §6.
/// </para>
/// </remarks>
public sealed record AddMinuteEntryCommand(int ReviewSessionId, string Content)
    : IRequest<MinuteEntryDto>;

/// <summary>Kiểm hình dạng đầu vào của một dòng biên bản (FR-OBS-11).</summary>
internal sealed class AddMinuteEntryCommandValidator : AbstractValidator<AddMinuteEntryCommand>
{
    public AddMinuteEntryCommandValidator()
    {
        RuleFor(x => x.Content).NotEmpty().MaximumLength(2000);
    }
}

/// <summary>FR-OBS-11 · Thêm một dòng, gán số thứ tự <c>max + 1</c> trong biên bản.</summary>
/// <remarks>
/// <para>Quy tắc: NFR-05 (lớp 2) · NFR-13.
/// Lỗi: VALIDATION_FAILED · MINUTES_READ_ONLY · MINUTES_LOCKED_BY_DECISION · NOT_FOUND ·
/// FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT · CONFLICT.</para>
/// <para>
/// Khoá nghiệp vụ <c>(ReviewSessionId, Sequence)</c> là thứ ép <c>max + 1</c> khi nhiều người thêm
/// dòng cùng lúc: một bên nhận <c>409</c> và gửi lại, thay vì hai dòng cùng số rồi một dòng mất.
/// Số của dòng đã xoá mềm KHÔNG được dùng lại, nên dãy có thể có khoảng trống — người đọc không
/// thấy vì API trả theo thứ tự chứ không trả số.
/// </para>
/// </remarks>
public sealed class AddMinuteEntryCommandHandler(
    IApplicationDbContext db,
    ObservationAccess access,
    MinuteReader reader)
    : IRequestHandler<AddMinuteEntryCommand, MinuteEntryDto>
{
    public async Task<MinuteEntryDto> Handle(
        AddMinuteEntryCommand request,
        CancellationToken cancellationToken)
    {
        var session = await access.RequireSessionAsync(request.ReviewSessionId, cancellationToken);
        var (userId, councilRole) = await access.EnsureCouncilMemberAsync(session.Id, cancellationToken);

        await MinuteLock.EnsureWritableAsync(db, session, cancellationToken);

        var nextSequence = await db.SessionMinuteEntries
            .Where(e => e.ReviewSessionId == session.Id)
            .Select(e => (int?)e.Sequence)
            .MaxAsync(cancellationToken) ?? 0;

        var entry = new SessionMinuteEntry
        {
            ReviewSessionId = session.Id,
            Sequence = nextSequence + 1,
            AuthorUserId = userId,
            Content = request.Content,
        };

        db.SessionMinuteEntries.Add(entry);
        await db.SaveChangesAsync(cancellationToken);

        return await reader.ReadOneAsync(entry.Id, userId, councilRole, cancellationToken);
    }
}

/// <summary>
/// FR-OBS-11 · Sửa một dòng biên bản, kèm <c>If-Match</c> bắt buộc — <c>docs/api/obs.md</c>.
/// </summary>
/// <remarks>
/// <see cref="RowVersion"/> đến từ header <c>If-Match</c>, không từ body: nó là điều kiện của
/// request chứ không phải dữ liệu của tài nguyên. Thiếu nó thì <c>428</c>, lệch thì <c>409</c> kèm
/// nội dung hiện hành — <b>không bao giờ ghi đè âm thầm</b>.
/// </remarks>
public sealed record UpdateMinuteEntryCommand(int EntryId, string Content, int? RowVersion)
    : IRequest<MinuteEntryDto>;

/// <summary>Kiểm hình dạng đầu vào khi sửa một dòng biên bản (FR-OBS-11).</summary>
internal sealed class UpdateMinuteEntryCommandValidator : AbstractValidator<UpdateMinuteEntryCommand>
{
    public UpdateMinuteEntryCommandValidator()
    {
        RuleFor(x => x.Content).NotEmpty().MaximumLength(2000);
    }
}

/// <summary>FR-OBS-11 · Sửa nội dung một dòng sau khi kiểm quyền và phiên bản.</summary>
/// <remarks>
/// <para>Quy tắc: NFR-05 (lớp 2) · NFR-13.
/// Lỗi: VALIDATION_FAILED · PRECONDITION_REQUIRED · MINUTE_ENTRY_CONFLICT · MINUTES_READ_ONLY ·
/// MINUTES_LOCKED_BY_DECISION · NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT.</para>
/// <para>
/// <b>Ai sửa được dòng nào</b> do <c>MinuteEntryRights</c> của Domain quyết định: tác giả sửa dòng
/// của mình, <c>Chair</c> và <c>Secretary</c> sửa được mọi dòng. Hai vai đó chịu trách nhiệm về
/// biên bản cuối cùng nên phải sửa được lỗi chính tả và gộp được dòng trùng — nhưng mỗi lần sửa
/// dòng của người khác được ghi lại qua <c>LastEditedByUserId</c>: quyền đó không được là quyền
/// vô hình.
/// </para>
/// </remarks>
public sealed class UpdateMinuteEntryCommandHandler(
    IApplicationDbContext db,
    ObservationAccess access,
    MinuteReader reader)
    : IRequestHandler<UpdateMinuteEntryCommand, MinuteEntryDto>
{
    public async Task<MinuteEntryDto> Handle(
        UpdateMinuteEntryCommand request,
        CancellationToken cancellationToken)
    {
        if (request.RowVersion is null) throw ObservationErrors.IfMatchRequired();

        var entry = await db.SessionMinuteEntries
            .FirstOrDefaultAsync(e => e.Id == request.EntryId && e.DeletedAt == null, cancellationToken)
            ?? throw new NotFoundException("dòng biên bản", request.EntryId);

        var session = await access.RequireSessionAsync(entry.ReviewSessionId, cancellationToken);
        var (userId, councilRole) = await access.EnsureCouncilMemberAsync(session.Id, cancellationToken);

        await MinuteLock.EnsureWritableAsync(db, session, cancellationToken);

        EnsureCanEdit(entry, userId, councilRole);

        // FR-OBS-11 · người sau nhận nội dung HIỆN HÀNH kèm lỗi, để client hiện cho người dùng đối
        // chiếu. Chỉ trả 409 mà không kèm nội dung sẽ buộc họ tải lại cả biên bản và tự tìm.
        if (entry.RowVersion != request.RowVersion)
        {
            throw ObservationErrors.MinuteEntryConflict(entry.Id, entry.RowVersion, entry.Content);
        }

        entry.Content = request.Content;
        entry.LastEditedByUserId = userId;

        await db.SaveChangesAsync(cancellationToken);

        return await reader.ReadOneAsync(entry.Id, userId, councilRole, cancellationToken);
    }

    /// <summary>
    /// Quy tắc sửa và xoá, dùng chung bởi hai handler.
    /// </summary>
    /// <remarks>
    /// Gọi <c>MinuteEntryRights.CanEdit</c> của Domain chứ không viết lại điều kiện: ba đường ghi
    /// (thêm, sửa, xoá) phải đọc cùng một luật, nếu không thì một trong ba sẽ cho <c>Chair</c>
    /// quyền mà hai đường kia không cho.
    /// </remarks>
    internal static void EnsureCanEdit(SessionMinuteEntry entry, int userId, string councilRole)
    {
        if (MinuteEntryRights.CanEdit(userId, councilRole, entry.AuthorUserId)) return;

        throw new ForbiddenException(
            ErrorCodes.ForbiddenAssignment,
            "Không sửa được dòng của người khác",
            "Mỗi thành viên hội đồng sửa và xoá dòng của chính mình; chỉ Chủ tịch và Thư ký sửa "
            + "được mọi dòng của biên bản (FR-OBS-11).",
            internalReason:
            $"UserId={userId} vai {councilRole} sửa dòng của AuthorUserId={entry.AuthorUserId}");
    }
}

/// <summary>
/// FR-OBS-11 · Xoá MỀM một dòng biên bản — <c>docs/api/obs.md</c>.
/// </summary>
/// <remarks>
/// <b>Xoá mềm, không xoá cứng.</b> FR-OBS-11 cho tác giả xoá dòng của mình, nhưng quy ước
/// <i>"không xoá cứng dữ liệu đánh giá"</i> vẫn áp (Report 4 §2): một dòng đã bị người khác đọc
/// trong buổi không được biến mất khỏi dấu vết. <c>DeletedAt</c> ẩn nó khỏi biên bản; audit log vẫn
/// giữ nội dung.
/// </remarks>
public sealed record DeleteMinuteEntryCommand(int EntryId, int? RowVersion) : IRequest;

/// <summary>FR-OBS-11 · Đặt <c>DeletedAt</c> cho một dòng biên bản.</summary>
/// <remarks>
/// Quy tắc: NFR-05 (lớp 2) · NFR-13 (không xoá cứng).
/// Lỗi: PRECONDITION_REQUIRED · MINUTE_ENTRY_CONFLICT · MINUTES_READ_ONLY ·
/// MINUTES_LOCKED_BY_DECISION · NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT.
/// </remarks>
public sealed class DeleteMinuteEntryCommandHandler(
    IApplicationDbContext db,
    ObservationAccess access,
    IDateTimeProvider clock)
    : IRequestHandler<DeleteMinuteEntryCommand>
{
    public async Task Handle(DeleteMinuteEntryCommand request, CancellationToken cancellationToken)
    {
        if (request.RowVersion is null) throw ObservationErrors.IfMatchRequired();

        var entry = await db.SessionMinuteEntries
            .FirstOrDefaultAsync(e => e.Id == request.EntryId && e.DeletedAt == null, cancellationToken)
            ?? throw new NotFoundException("dòng biên bản", request.EntryId);

        var session = await access.RequireSessionAsync(entry.ReviewSessionId, cancellationToken);
        var (userId, councilRole) = await access.EnsureCouncilMemberAsync(session.Id, cancellationToken);

        await MinuteLock.EnsureWritableAsync(db, session, cancellationToken);

        UpdateMinuteEntryCommandHandler.EnsureCanEdit(entry, userId, councilRole);

        if (entry.RowVersion != request.RowVersion)
        {
            throw ObservationErrors.MinuteEntryConflict(entry.Id, entry.RowVersion, entry.Content);
        }

        entry.DeletedAt = clock.UtcNow;
        entry.DeletedByUserId = userId;

        await db.SaveChangesAsync(cancellationToken);
    }
}

/// <summary>
/// FR-OBS-11 · Hai điều kiện khoá biên bản: lượt đã đóng, hoặc quyết định của mốc đã được duyệt.
/// </summary>
/// <remarks>
/// Điều kiện thứ hai không suy ra được từ trạng thái lượt: hội đồng ký và công bố được trong khi
/// lượt còn <c>InProgress</c>. Nó nằm ở Application vì phải đọc <c>MilestoneDecisions</c>.
/// </remarks>
internal static class MinuteLock
{
    public static async Task EnsureWritableAsync(
        IApplicationDbContext db,
        ReviewSession session,
        CancellationToken cancellationToken)
    {
        if (!MinuteEntryRights.IsEditable(session.Status))
        {
            throw ObservationErrors.MinutesReadOnly(session.Status);
        }

        // ACID tradeoff: không khoá dòng quyết định — một dòng biên bản ghi đúng lúc chữ ký cuối
        // được lưu vẫn lọt, nhưng quyết định giữ BẢN CHÉP biên bản từ lúc tạo nháp (FR-TRI-06) nên
        // nội dung đã ký không đổi.
        if (await IsLockedByDecisionAsync(db, session.Id, cancellationToken))
        {
            throw ObservationErrors.MinutesLockedByDecision();
        }
    }

    public static Task<bool> IsLockedByDecisionAsync(
        IApplicationDbContext db,
        int reviewSessionId,
        CancellationToken cancellationToken) =>
        db.ReviewSessions
            .Where(s => s.Id == reviewSessionId)
            .Join(
                db.MilestoneDecisions.Where(d => d.Status == DecisionStatuses.Approved
                    || d.Status == DecisionStatuses.Published),
                session => new { session.TeamId, session.RoundId },
                decision => new { decision.TeamId, decision.RoundId },
                (_, decision) => decision.Id)
            .AnyAsync(cancellationToken);
}

/// <summary>Đọc biên bản của một lượt — dùng chung bởi ba command và một query.</summary>
/// <remarks>
/// <c>canEdit</c> được tính Ở SERVER cho từng dòng, không để frontend suy từ vai: luật là của
/// Domain (<c>MinuteEntryRights</c>), và một frontend tính khác server sẽ hiện nút sửa rồi nhận
/// <c>403</c> khi bấm.
/// </remarks>
public sealed class MinuteReader(IApplicationDbContext db)
{
    public async Task<MinuteSetDto> ReadAsync(
        int reviewSessionId,
        string sessionStatus,
        int userId,
        string councilRole,
        CancellationToken cancellationToken)
    {
        var entries = await ReadEntriesAsync(
            e => e.ReviewSessionId == reviewSessionId, userId, councilRole, cancellationToken);

        return new MinuteSetDto
        {
            ReviewSessionId = reviewSessionId,
            IsReadOnly = !MinuteEntryRights.IsEditable(sessionStatus)
                || await MinuteLock.IsLockedByDecisionAsync(db, reviewSessionId, cancellationToken),
            MyCouncilRole = councilRole,
            Entries = entries,
        };
    }

    public async Task<MinuteEntryDto> ReadOneAsync(
        int entryId,
        int userId,
        string councilRole,
        CancellationToken cancellationToken) =>
        (await ReadEntriesAsync(e => e.Id == entryId, userId, councilRole, cancellationToken))
            .FirstOrDefault()
        ?? throw new NotFoundException("dòng biên bản", entryId);

    private async Task<List<MinuteEntryDto>> ReadEntriesAsync(
        System.Linq.Expressions.Expression<Func<SessionMinuteEntry, bool>> filter,
        int userId,
        string councilRole,
        CancellationToken cancellationToken)
    {
        var rows = await db.SessionMinuteEntries
            .AsNoTracking()
            .Where(filter)

            // Dòng đã xoá mềm KHÔNG hiện trong biên bản; nội dung của nó còn ở AuditLogs.
            .Where(e => e.DeletedAt == null)
            .OrderBy(e => e.Sequence)
            .Select(e => new
            {
                e.Id,
                e.Sequence,
                e.AuthorUserId,
                AuthorName = e.AuthorUser.FullName,
                e.Content,
                e.CreatedAt,
                e.UpdatedAt,
                e.LastEditedByUserId,
                LastEditedByName = e.LastEditedByUser == null ? null : e.LastEditedByUser.FullName,
                e.RowVersion,
            })
            .ToListAsync(cancellationToken);

        return rows
            .Select(e => new MinuteEntryDto(
                e.Id,
                e.Sequence,
                e.AuthorUserId,
                e.AuthorName,
                e.Content,
                e.CreatedAt,
                e.UpdatedAt,
                e.LastEditedByUserId,
                e.LastEditedByName,
                e.RowVersion,
                MinuteEntryRights.CanEdit(userId, councilRole, e.AuthorUserId)))
            .ToList();
    }
}
