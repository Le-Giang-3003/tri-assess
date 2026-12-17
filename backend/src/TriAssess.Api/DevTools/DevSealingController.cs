using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TriAssess.Api.Authorization;
using TriAssess.Api.Contracts;
using TriAssess.Api.Controllers;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Common.Errors;
using TriAssess.Application.Evidence.Common;
using TriAssess.Domain.Evidence;

namespace TriAssess.Api.DevTools;

/// <summary>
/// ⚠ DEV-ONLY — KHÔNG thuộc đặc tả. Dời hạn niêm phong của MỘT bộ minh chứng để demo không phải
/// chờ job 5 phút (FR-EVD-05). Gỡ cùng cả thư mục: <c>docs/dev-only-crud-endpoints.md</c>.
/// </summary>
/// <remarks>
/// <para>
/// <c>PATCH /dev/entities/Submission/{id}</c> đã sửa được <c>LockAt</c>, nhưng nó không đủ cho
/// demo ở hai chỗ: dời hạn về quá khứ rồi vẫn phải chờ tới 5 phút cho job chạy, và mở lại một bộ
/// đã niêm phong phải nhớ đặt lại đúng SÁU cột. Endpoint này làm cả hai trong một lần gọi.
/// </para>
/// <para>
/// <b>Dấu của <c>minutes</c> quyết định hướng</b>: <c>&lt;= 0</c> là ĐÓNG (hạn đã qua, chạy luôn
/// job niêm phong), <c>&gt; 0</c> là MỞ (hạn trong tương lai, đưa bộ về <c>Draft</c> để nhóm nộp
/// tiếp được — <c>Submission.AcceptsUploadsAt</c> đòi đúng trạng thái đó).
/// </para>
/// <para>
/// Nó đi thẳng vào trạng thái mà BR-19 tuyên bố là bất biến (<i>bản đã niêm phong không bao giờ
/// đổi</i>). Đó là lý do nó chỉ sống trong thư mục này và phải biến mất trước khi nộp.
/// </para>
/// <para>
/// <b>NGOẠI LỆ của bộ công cụ: không giới hạn role Admin</b>, chỉ cần đăng nhập. Nút tương ứng ở
/// frontend nằm trên màn hồ sơ minh chứng mà người demo đang mở với vai Sinh viên / GVHD / PM —
/// đòi Admin nghĩa là phải đổi tài khoản giữa lúc demo, tức là mất đúng cái tiện mà nó sinh ra để
/// có. Hai cửa còn lại không đổi: <see cref="DevToolsGateAttribute"/> trả 404 khi
/// <c>DevTools:Enabled</c> tắt hoặc khi chạy Production.
/// </para>
/// </remarks>
[Route("api/v1/dev")]
[Authorize]
[SkipPrivacyNoticeGate]
[DevToolsGate]
public sealed class DevSealingController(
    IApplicationDbContext db,
    SubmissionSealer sealer,
    IDateTimeProvider clock,
    ILogger<DevSealingController> logger) : ApiControllerBase
{
    /// <summary>
    /// ⚠ DEV-ONLY. Đặt <c>LockAt</c> của một bộ minh chứng thành <c>now + minutes</c>.
    /// <c>minutes &lt;= 0</c>: niêm phong NGAY. <c>minutes &gt; 0</c>: mở lại về <c>Draft</c>.
    /// </summary>
    /// <remarks>
    /// Id của bộ lấy bằng <c>GET /api/v1/dev/entities/Submission?TeamId=7&amp;RoundId=3</c>.
    /// <para>
    /// shortcut: chỉ đặt lại dòng <c>Submissions</c> — lần chạy AI, snapshot Analytics và quan sát
    /// dẫn xuất sinh ra từ lần niêm phong trước KHÔNG bị dọn, nên mở rồi đóng lại sẽ dùng lại
    /// chúng. Nâng khi cần demo đúng luồng "chụp lại từ đầu": xoá kèm <c>AiAssessmentRuns</c> và
    /// <c>AnalyticsSnapshots</c> của bộ đó qua <c>DELETE /dev/entities/...?cascade=true</c>.
    /// </para>
    /// </remarks>
    [HttpPost("submissions/{id:int}/lock-at")]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<object>>> MoveLockAt(
        int id,
        [FromQuery] int minutes,
        CancellationToken cancellationToken)
    {
        var submission = await db.Submissions.FirstOrDefaultAsync(s => s.Id == id, cancellationToken)
            ?? throw new NotFoundException("bộ minh chứng", id);

        var now = clock.UtcNow;
        var lockAt = now.AddMinutes(minutes);
        var before = new { submission.Status, submission.LockAt, submission.SealedAt };

        submission.LockAt = lockAt;

        // Mở lại = về đúng trạng thái một bộ chưa ai đụng tới, vì AcceptsUploadsAt đòi `Draft` và
        // finalize cũ còn sót lại sẽ chặn nhóm nộp tiếp.
        var reopened = minutes > 0 && submission.Status != SubmissionStatuses.Draft;

        if (reopened)
        {
            submission.Status = SubmissionStatuses.Draft;
            submission.SealedAt = null;
            submission.CommitSha = null;
            submission.IsAutoFinalized = false;
            submission.IsIncomplete = false;
            submission.FinalizedAt = null;
            submission.FinalizedByStudentId = null;
        }

        await db.SaveChangesAsync(cancellationToken);

        // Chạy job luôn thay vì chờ tới 5 phút. Nó xử lý MỌI bộ đã quá hạn, không riêng bộ này —
        // đúng hành vi của job thật, nên kết quả trả về là của cả lần chạy.
        var sealingRun = minutes <= 0 ? await sealer.RunAsync(cancellationToken) : null;

        logger.LogWarning(
            "DEV-ONLY: dời LockAt của bộ minh chứng {SubmissionId} sang {LockAt} "
            + "(mở lại: {Reopened}, niêm phong ngay: {SealedNow}).",
            id, lockAt, reopened, sealingRun is not null);

        var after = await db.Submissions
            .AsNoTracking()
            .Where(s => s.Id == id)
            .Select(s => new { s.Status, s.LockAt, s.SealedAt, s.IsAutoFinalized, s.IsIncomplete })
            .FirstAsync(cancellationToken);

        return Payload<object>(new
        {
            submissionId = id,
            submission.TeamId,
            submission.RoundId,
            before,
            after,
            reopened,
            sealingRun,
        });
    }
}
