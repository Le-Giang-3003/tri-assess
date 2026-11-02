using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Common.Errors;
using TriAssess.Domain.Evidence;

namespace TriAssess.Application.Evidence.Common;

/// <summary>
/// Cửa DUY NHẤT mà mọi đường ghi của EVD đi qua để ép <c>BR-18</c> (trước <c>LockAt</c>) và
/// <c>BR-19</c> (đã niêm phong thì không bao giờ đổi).
/// </summary>
/// <remarks>
/// <para>
/// Cùng lý do với <c>FrameworkEditGuard</c> của FWK: ba command ghi (tải lên, finalize, huỷ
/// finalize) đều phải kiểm cùng ba điều kiện, và một chỗ quên là một chỗ cho nhóm sửa bộ minh
/// chứng sau hạn — tức là hội đồng chấm một thứ khác với thứ công cụ đã đo.
/// </para>
/// <para>
/// <b>Thứ tự kiểm là có nghĩa.</b> Niêm phong được kiểm TRƯỚC hạn nộp, vì một bộ đã niêm phong thì
/// thông điệp đúng là *"đã niêm phong"* chứ không phải *"quá hạn"* — người dùng cần biết dữ liệu
/// đã chốt, không chỉ biết mình nộp muộn.
/// </para>
/// </remarks>
public sealed class SubmissionWriteGuard(IDateTimeProvider clock)
{
    /// <summary>
    /// Bộ minh chứng còn nhận tài liệu mới không (FR-EVD-01): chưa niêm phong, chưa quá
    /// <c>LockAt</c>, và còn ở <c>Draft</c>.
    /// </summary>
    public void EnsureAcceptsUploads(Submission submission)
    {
        EnsureNotSealed(submission);
        EnsureBeforeLockAt(submission);

        if (submission.Status != SubmissionStatuses.Draft)
        {
            throw EvidenceErrors.SubmissionNotDraft(submission.Status);
        }
    }

    /// <summary>
    /// Finalize được không (FR-EVD-04): đang <c>Draft</c> và trước <c>LockAt</c>.
    /// </summary>
    public void EnsureCanFinalize(Submission submission)
    {
        EnsureNotSealed(submission);
        EnsureBeforeLockAt(submission);

        if (submission.Status != SubmissionStatuses.Draft)
        {
            throw EvidenceErrors.SubmissionStateConflict(submission.Status, SubmissionStatuses.Draft);
        }
    }

    /// <summary>
    /// Huỷ finalize được không (FR-EVD-08): đang <c>Finalized</c> và trước <c>LockAt</c>.
    /// </summary>
    public void EnsureCanUnfinalize(Submission submission)
    {
        EnsureNotSealed(submission);
        EnsureBeforeLockAt(submission);

        if (submission.Status != SubmissionStatuses.Finalized)
        {
            throw EvidenceErrors.SubmissionStateConflict(submission.Status, SubmissionStatuses.Finalized);
        }
    }

    /// <summary>Bộ còn sửa được không — dùng ở query để frontend khoá nút, không ném lỗi.</summary>
    public bool AcceptsUploads(Submission submission) => submission.AcceptsUploadsAt(clock.UtcNow);

    private static void EnsureNotSealed(Submission submission)
    {
        if (submission.IsSealed)
        {
            // SealedAt luôn có giá trị khi Status = Sealed — CHECK constraint của bảng ép điều đó.
            throw EvidenceErrors.SubmissionSealed(submission.SealedAt!.Value);
        }
    }

    private void EnsureBeforeLockAt(Submission submission)
    {
        if (submission.LockAt is { } lockAt && clock.UtcNow >= lockAt)
        {
            throw EvidenceErrors.SubmissionLockPassed(lockAt);
        }
    }
}
