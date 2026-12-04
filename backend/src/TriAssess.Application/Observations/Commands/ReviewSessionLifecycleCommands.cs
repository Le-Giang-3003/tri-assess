using MediatR;
using Microsoft.EntityFrameworkCore;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Common.Errors;
using TriAssess.Application.Observations.Common;
using TriAssess.Domain.Evidence;
using TriAssess.Domain.Observations;
using TriAssess.Domain.Scheduling;

namespace TriAssess.Application.Observations.Commands;

/// <summary>
/// FR-OBS-10 · Hội đồng MỞ một lượt review — <c>docs/api/obs.md</c>.
/// </summary>
/// <remarks>
/// <para>
/// Mở buổi là mốc đầu của vòng đời <c>Scheduled → InProgress → Completed</c>, và nó có hai điều
/// kiện: <b>bộ minh chứng phải đã niêm phong</b>, và người mở phải ở hội đồng của lượt (ở mốc có
/// vai Chair thì phải là Chair).
/// </para>
/// <para>
/// <b>Vì sao niêm phong là điều kiện.</b> Niêm phong là thứ bảo đảm hội đồng, công cụ và nhóm nhìn
/// cùng một bộ tài liệu và cùng một commit (BR-19). Mở buổi trước đó nghĩa là hội đồng chấm một bộ
/// còn đang đổi, và không ai giải thích được về sau là họ đã xem gì.
/// </para>
/// </remarks>
public sealed record OpenReviewSessionCommand(int ReviewSessionId) : IRequest<ReviewSessionStateDto>;

/// <summary>FR-OBS-10 · Chuyển lượt sang <c>InProgress</c> sau khi kiểm niêm phong và vai.</summary>
/// <remarks>
/// <para>Quy tắc: BR-19 · NFR-05 (lớp 2) · NFR-13.
/// Lỗi: REVIEW_SESSION_NOT_OPENABLE · SUBMISSION_NOT_SEALED · NOT_FOUND · FORBIDDEN_ROLE ·
/// FORBIDDEN_ASSIGNMENT.</para>
/// <para>
/// Lượt <c>Completed</c> KHÔNG mở lại được, và lượt <c>Cancelled</c> không mở được — cả hai qua
/// cùng mã <c>REVIEW_SESSION_NOT_OPENABLE</c> nhưng với hai thông điệp khác nhau, vì hai việc
/// người dùng phải làm khác nhau (một bên là không thể, một bên là phải xếp lại lịch).
/// </para>
/// </remarks>
public sealed class OpenReviewSessionCommandHandler(
    IApplicationDbContext db,
    ObservationAccess access)
    : IRequestHandler<OpenReviewSessionCommand, ReviewSessionStateDto>
{
    public async Task<ReviewSessionStateDto> Handle(
        OpenReviewSessionCommand request,
        CancellationToken cancellationToken)
    {
        var session = await access.RequireSessionAsync(request.ReviewSessionId, cancellationToken);
        var (_, councilRole) = await access.EnsureCouncilMemberAsync(session.Id, cancellationToken);

        await access.EnsureCanControlSessionAsync(session.RoundId, councilRole, cancellationToken);

        if (session.Status != ReviewSessionStatuses.Scheduled)
        {
            throw ObservationErrors.ReviewSessionNotOpenable(session.Status);
        }

        var submission = await db.Submissions
            .AsNoTracking()
            .Where(s => s.TeamId == session.TeamId && s.RoundId == session.RoundId)
            .Select(s => new { s.Status })
            .FirstOrDefaultAsync(cancellationToken);

        // Chưa có bộ minh chứng nào cũng là "chưa niêm phong": nói đúng trạng thái thay vì 404,
        // vì lượt review TỒN TẠI và hội đồng được phép biết nó.
        if (submission?.Status != SubmissionStatuses.Sealed)
        {
            throw ObservationErrors.SubmissionNotSealed(submission?.Status ?? "chưa tạo");
        }

        session.Status = ReviewSessionStatuses.InProgress;

        await db.SaveChangesAsync(cancellationToken);

        return ReviewSessionStateReader.ToDto(session, councilRole, snapshotCount: 0);
    }
}

/// <summary>
/// FR-OBS-10 · Hội đồng KHOÁ đánh giá ban đầu của lượt — <c>docs/api/obs.md</c>.
/// </summary>
/// <remarks>
/// <para>
/// <b>Đây là thao tác quan trọng nhất của cả module, và nó chỉ xảy ra MỘT LẦN.</b> Nó làm ba việc,
/// theo đúng thứ tự đó: ghi mốc khoá, <b>chụp <c>initialValue</c></b> của mọi quan sát External,
/// rồi mới mở bằng chứng Industry (BR-31).
/// </para>
/// <para>
/// Thứ tự không đảo được. Mở Industry trước khi chụp nghĩa là hội đồng có thể sửa đánh giá của
/// mình rồi mới chụp — và khi đó <c>initialValue</c> không còn là <i>giá trị trước khi thấy bằng
/// chứng</i>, tức là dữ liệu RQ2 của cả kỳ trở nên vô nghĩa.
/// </para>
/// </remarks>
public sealed record LockJudgmentsCommand(int ReviewSessionId) : IRequest<ReviewSessionStateDto>;

/// <summary>FR-OBS-10 · Ghi <c>JudgmentLockedAt</c> và chụp <c>initialValue</c> trong MỘT lần lưu.</summary>
/// <remarks>
/// <para>Quy tắc: BR-31 · NFR-05 (lớp 2) · NFR-13.
/// Lỗi: REVIEW_SESSION_NOT_IN_PROGRESS · JUDGMENTS_ALREADY_LOCKED · NOT_FOUND ·
/// FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT.</para>
/// <para>
/// <b>Một lần <c>SaveChangesAsync</c> cho cả hai thay đổi</b> — EF bọc nó trong một transaction
/// (CLAUDE.md §2.5). Nếu tách thành hai lần lưu thì một lỗi ở giữa để lại một lượt đã khoá mà
/// chưa chụp giá trị gốc, và không có cách nào bù: giá trị gốc đã mất ngay khi hội đồng thấy
/// Industry.
/// </para>
/// <para>
/// FR-OBS-10 còn nói việc khoá <i>"tính kết quả nhận định"</i> (FR-TRI-02). Handler này KHÔNG đẩy
/// việc đó: <c>ClaimResultRecomputeBackgroundService</c> của TRI quét theo chu kỳ
/// <c>Triangulation:RecomputeIntervalMinutes</c> (mặc định 5 phút) và tự tìm những lượt vừa khoá.
/// Chọn job thay vì đẩy ngay là có chủ ý — job tự bù sau khởi động lại và tự thử lại bộ
/// <c>Failed</c>, hai tính chất mà một lần đẩy sau commit không có. Hệ quả phải biết: kết quả nhận
/// định xuất hiện SAU lúc khoá vài phút, nên màn hình phải chịu được khoảng trống đó.
/// </para>
/// </remarks>
public sealed class LockJudgmentsCommandHandler(
    IApplicationDbContext db,
    ObservationAccess access,
    ManualJudgmentWriter writer,
    IDateTimeProvider clock)
    : IRequestHandler<LockJudgmentsCommand, ReviewSessionStateDto>
{
    public async Task<ReviewSessionStateDto> Handle(
        LockJudgmentsCommand request,
        CancellationToken cancellationToken)
    {
        var session = await access.RequireSessionAsync(request.ReviewSessionId, cancellationToken);
        var (_, councilRole) = await access.EnsureCouncilMemberAsync(session.Id, cancellationToken);

        await access.EnsureCanControlSessionAsync(session.RoundId, councilRole, cancellationToken);

        if (session.JudgmentLockedAt is { } lockedAt)
        {
            throw ObservationErrors.JudgmentsAlreadyLocked(lockedAt);
        }

        if (session.Status != ReviewSessionStatuses.InProgress)
        {
            throw ObservationErrors.ReviewSessionNotInProgress(session.Status);
        }

        session.JudgmentLockedAt = clock.UtcNow;

        var snapshotCount = await writer.CaptureInitialValuesAsync(
            session.TeamId, session.RoundId, cancellationToken);

        await db.SaveChangesAsync(cancellationToken);

        return ReviewSessionStateReader.ToDto(session, councilRole, snapshotCount);
    }
}

/// <summary>
/// FR-OBS-10 · Hội đồng ĐÓNG lượt review — <c>docs/api/obs.md</c>.
/// </summary>
/// <remarks>
/// Hai điều kiện: đã điểm danh đủ nhóm, và đã khoá đánh giá ban đầu. Lượt đã đóng KHÔNG mở lại
/// được, nên đây là thao tác không hoàn lại — frontend nên hỏi lại trước khi gọi.
/// </remarks>
public sealed record CloseReviewSessionCommand(int ReviewSessionId) : IRequest<ReviewSessionStateDto>;

/// <summary>FR-OBS-10 · Chuyển lượt sang <c>Completed</c> sau khi kiểm hai điều kiện.</summary>
/// <remarks>
/// <para>Quy tắc: NFR-05 (lớp 2) · NFR-13.
/// Lỗi: REVIEW_SESSION_NOT_IN_PROGRESS · JUDGMENTS_NOT_LOCKED · ATTENDANCE_INCOMPLETE ·
/// NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT.</para>
/// <para>
/// <b>Điểm danh bắt buộc ⚠ còn là một điểm chưa chốt với GVHD</b> (SRS v1.0 §5.3 #9, Report 3 bỏ
/// khỏi danh sách): tài liệu Review 1–2 nói điểm danh là tuỳ chọn, FR-OBS-10 nói bắt buộc. Hệ
/// thống đang theo FR-OBS-10, và mã lỗi <c>ATTENDANCE_INCOMPLETE</c> nói rõ điều đó trong thông
/// điệp để người dùng biết vì sao bị chặn.
/// </para>
/// <para>
/// Kiểm khoá đánh giá TRƯỚC điểm danh: đóng buổi mà chưa khoá sẽ để lượt đó không bao giờ có
/// <c>initialValue</c>, và dữ liệu blind-then-reveal của buổi mất hẳn — đó là hậu quả nặng hơn.
/// </para>
/// </remarks>
public sealed class CloseReviewSessionCommandHandler(
    IApplicationDbContext db,
    ObservationAccess access,
    OgaReader ogaReader)
    : IRequestHandler<CloseReviewSessionCommand, ReviewSessionStateDto>
{
    public async Task<ReviewSessionStateDto> Handle(
        CloseReviewSessionCommand request,
        CancellationToken cancellationToken)
    {
        var session = await access.RequireSessionAsync(request.ReviewSessionId, cancellationToken);
        var (_, councilRole) = await access.EnsureCouncilMemberAsync(session.Id, cancellationToken);

        await access.EnsureCanControlSessionAsync(session.RoundId, councilRole, cancellationToken);

        if (session.Status != ReviewSessionStatuses.InProgress)
        {
            throw ObservationErrors.ReviewSessionNotInProgress(session.Status);
        }

        if (!session.IsJudgmentLocked) throw ObservationErrors.JudgmentsNotLocked();

        var missing = await AttendanceReader.FindMissingAsync(db, ogaReader, session, cancellationToken);

        if (missing.Count > 0) throw ObservationErrors.AttendanceIncomplete(missing);

        session.Status = ReviewSessionStatuses.Completed;

        await db.SaveChangesAsync(cancellationToken);

        return ReviewSessionStateReader.ToDto(session, councilRole, snapshotCount: 0);
    }
}

/// <summary>Hình dạng response dùng chung của ba thao tác vòng đời (FR-OBS-10).</summary>
/// <remarks>
/// Một hình dạng cho cả ba vì frontend làm cùng một việc sau mỗi thao tác: cập nhật trạng thái
/// buổi trên màn hình và, nếu vừa khoá, nạp lại ba thứ vừa được mở (ma trận, dashboard Analytics,
/// kết quả AI — BR-31).
/// </remarks>
internal static class ReviewSessionStateReader
{
    public static ReviewSessionStateDto ToDto(
        ReviewSession session,
        string councilRole,
        int snapshotCount) =>
        new()
        {
            ReviewSessionId = session.Id,
            RoundId = session.RoundId,
            TeamId = session.TeamId,
            Status = session.Status,
            JudgmentLockedAt = session.JudgmentLockedAt,
            ActedByCouncilRole = councilRole,
            SnapshotCount = snapshotCount,
            IsIndustryVisible = session.IsJudgmentLocked,
        };
}
