using Microsoft.EntityFrameworkCore;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Common.Errors;
using TriAssess.Domain.Framework;
using TriAssess.Domain.Observations;

namespace TriAssess.Application.Observations.Common;

/// <summary>
/// Đường GHI duy nhất của một quan sát ghi tay — dùng chung bởi FR-OBS-01 (trụ Internal) và
/// FR-OBS-04 (trụ External).
/// </summary>
/// <remarks>
/// <para>
/// <b>Vì sao một service chứ không hai handler tự ghi.</b> Hai trụ chia nhau năm phép kiểm giống
/// nhau — nhận định thuộc khung của mốc, trụ đó có nguồn ghi tay, giá trị đúng kiểu,
/// <c>studentId</c> khớp phạm vi, và <c>Unavailable</c> thì không được kèm giá trị. Viết lại ở hai
/// chỗ là bảo đảm một bên sẽ nhận một giá trị mà bên kia từ chối, và khi đó TRI-2 so sánh hai trụ
/// trên hai tập dữ liệu khác luật nhau.
/// </para>
/// <para>
/// <b>Nhưng hai trụ KHÁC nhau ở đúng một điểm, và điểm đó là cốt lõi của đề tài</b>: trụ External
/// sau <c>JudgmentLockedAt</c> phải GIỮ <c>InitialValue</c> và mỗi lần sửa phải kèm ghi chú
/// (FR-OBS-04). Đó là dữ liệu của RQ2 — đo mức đổi ý của hội đồng trước và sau khi thấy bằng
/// chứng Industry. Mất nó là mất một trong hai câu hỏi nghiên cứu của đề tài.
/// </para>
/// </remarks>
public sealed class ManualJudgmentWriter(IApplicationDbContext db, IDateTimeProvider clock)
{
    /// <summary>
    /// Ghi hoặc cập nhật MỘT bộ quan sát ghi tay của một trụ.
    /// </summary>
    /// <param name="context">Nhóm, mốc, trụ, và trạng thái khoá của lượt (nếu có).</param>
    /// <param name="claims">Nhận định ghi tay của trụ — từ <see cref="ClaimSlotReader"/>.</param>
    /// <param name="studentIds">Thành viên nhóm, để kiểm <c>studentId</c> gửi lên.</param>
    /// <param name="inputs">Giá trị người ghi gửi lên.</param>
    /// <param name="recordedByUserId">Người ghi.</param>
    /// <param name="cancellationToken">Token huỷ.</param>
    /// <remarks>
    /// <para>
    /// KHÔNG gọi <c>SaveChangesAsync</c>: handler quyết định thời điểm lưu, vì có handler còn ghi
    /// thêm thứ khác trong cùng một transaction (ví dụ FR-OBS-01 xác nhận bảng đóng góp). Gom vào
    /// một lần lưu là cách EF bọc tất cả trong một transaction (CLAUDE.md §2.5).
    /// </para>
    /// <para>
    /// Lỗi: CLAIM_NOT_IN_ROUND_FRAMEWORK · CLAIM_SOURCE_NOT_MANUAL · CLAIM_VALUE_INVALID ·
    /// CLAIM_STUDENT_SCOPE_MISMATCH · JUDGMENT_NOTE_REQUIRED · ATTENDANCE_STUDENT_NOT_IN_TEAM.
    /// </para>
    /// </remarks>
    public async Task<int> WriteAsync(
        JudgmentWriteContext context,
        IReadOnlyList<ManualClaim> claims,
        IReadOnlyCollection<int> studentIds,
        IReadOnlyList<ManualJudgmentInput> inputs,
        int recordedByUserId,
        CancellationToken cancellationToken)
    {
        var claimsById = claims.ToDictionary(c => c.ClaimDefinitionId);

        var existing = await db.ClaimObservations
            .Where(o => o.TeamId == context.TeamId
                && o.RoundId == context.RoundId
                && o.Source == context.Pillar)
            .ToListAsync(cancellationToken);

        var byKey = existing.ToDictionary(o => (o.ClaimDefinitionId, o.StudentId));
        var written = 0;

        foreach (var input in inputs)
        {
            var claim = Resolve(claimsById, input, context);

            EnsureStudentScope(claim, input, studentIds, context.TeamId);

            var value = ClaimSlotReader.DecodeValue(claim, input);

            if (byKey.TryGetValue((claim.ClaimDefinitionId, input.StudentId), out var observation))
            {
                Update(observation, claim, input, value, recordedByUserId, context);
            }
            else
            {
                db.ClaimObservations.Add(Create(context, claim, input, value, recordedByUserId));
            }

            written++;
        }

        return written;
    }

    /// <summary>
    /// FR-OBS-10 · Chụp <c>InitialValue</c> cho MỌI quan sát External của một lượt, tại thời điểm
    /// khoá đánh giá.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Chỉ chụp những dòng CHƯA có <c>InitialValue</c>: khoá chỉ xảy ra một lần, nhưng hàm phải
    /// chịu được việc được gọi lại (ví dụ sau một lần lưu thất bại rồi thử lại) mà không ghi đè
    /// giá trị gốc — ghi đè là mất đúng thứ cần đo.
    /// </para>
    /// <para>
    /// Dòng <c>Unavailable</c> (giá trị <c>null</c>) KHÔNG được chụp, vì <c>InitialValue</c> khác
    /// <c>null</c> chính là cờ "đã chụp" (<c>IsJudgmentSnapshotTaken</c>). Hệ quả đúng: một nhận
    /// định mà hội đồng không đánh giá được thì không có gì để so trước và sau.
    /// </para>
    /// </remarks>
    public async Task<int> CaptureInitialValuesAsync(
        int teamId,
        int roundId,
        CancellationToken cancellationToken)
    {
        var observations = await db.ClaimObservations
            .Where(o => o.TeamId == teamId
                && o.RoundId == roundId
                && o.Source == ClaimSourcePillars.External
                && o.InitialValue == null
                && o.Value != null)
            .ToListAsync(cancellationToken);

        foreach (var observation in observations)
        {
            observation.InitialValue = observation.Value;
        }

        return observations.Count;
    }

    private static ManualClaim Resolve(
        IReadOnlyDictionary<int, ManualClaim> claimsById,
        ManualJudgmentInput input,
        JudgmentWriteContext context)
    {
        if (claimsById.TryGetValue(input.ClaimDefinitionId, out var claim)) return claim;

        // Phân biệt hai nguyên nhân: nhận định KHÔNG thuộc khung của mốc, so với nhận định thuộc
        // khung nhưng trụ này không ghi tay được. Hai mã khác nhau vì hai việc người dùng phải làm
        // khác nhau (CLAUDE.md §3.2).
        throw ObservationErrors.ClaimNotInRoundFramework(input.ClaimDefinitionId, context.RoundId);
    }

    private static void EnsureStudentScope(
        ManualClaim claim,
        ManualJudgmentInput input,
        IReadOnlyCollection<int> studentIds,
        int teamId)
    {
        var requiresStudent = claim.Scope == ClaimScopes.Individual;

        if (requiresStudent != input.StudentId.HasValue)
        {
            throw ObservationErrors.ClaimStudentScopeMismatch(claim.Code, claim.Scope);
        }

        if (input.StudentId is { } studentId && !studentIds.Contains(studentId))
        {
            throw ObservationErrors.AttendanceStudentNotInTeam([studentId], teamId);
        }
    }

    private ClaimObservation Create(
        JudgmentWriteContext context,
        ManualClaim claim,
        ManualJudgmentInput input,
        decimal? value,
        int recordedByUserId) =>
        new()
        {
            TeamId = context.TeamId,
            RoundId = context.RoundId,
            ClaimDefinitionId = claim.ClaimDefinitionId,
            StudentId = input.StudentId,
            Source = context.Pillar,
            Origin = ClaimSourceOrigins.Manual,
            Status = StatusFor(context, value),
            Value = value,

            // Quan sát ghi SAU khi đã khoá cũng được chụp InitialValue ngay: nó là giá trị đầu
            // tiên hội đồng ghi cho nhận định đó, dù họ ghi muộn. Không chụp thì dòng này thiếu
            // dữ liệu RQ2 mà không có cách bù.
            InitialValue = context.IsJudgmentLocked ? value : null,
            Note = input.Note,
            EvidenceRefs = input.EvidenceRefs,
            RecordedByUserId = recordedByUserId,
            RecordedAt = clock.UtcNow,
        };

    private void Update(
        ClaimObservation observation,
        ManualClaim claim,
        ManualJudgmentInput input,
        decimal? value,
        int recordedByUserId,
        JudgmentWriteContext context)
    {
        // FR-OBS-04 · sửa sau khi đã chụp InitialValue thì BẮT BUỘC ghi chú. Ghi chú là cơ chế của
        // RQ2: một giá trị đổi sau khi lộ bằng chứng mà không có lý do thì cặp InitialValue/Value
        // không giải thích được gì.
        var changesValue = observation.Value != value;

        if (observation.IsJudgmentSnapshotTaken
            && changesValue
            && string.IsNullOrWhiteSpace(input.Note))
        {
            throw ObservationErrors.JudgmentNoteRequired(claim.Code);
        }

        observation.Value = value;
        observation.Status = StatusFor(context, value);
        observation.Note = input.Note ?? observation.Note;
        observation.EvidenceRefs = input.EvidenceRefs ?? observation.EvidenceRefs;
        observation.RecordedByUserId = recordedByUserId;
        observation.RecordedAt = clock.UtcNow;

        // Sửa lại một quan sát Internal XOÁ dấu xác nhận của GVHD: dấu đó nói "GVHD đã xem giá trị
        // NÀY", nên giữ nó sau khi giá trị đổi là một lời khai sai (cùng mẫu với
        // UseCase.SupervisorConfirmedAt của FR-REG-07).
        if (changesValue && context.Pillar == ClaimSourcePillars.Internal)
        {
            observation.ConfirmedByLecturerId = null;
            observation.ConfirmedAt = null;
        }
    }

    /// <summary>
    /// Trạng thái của một dòng vừa ghi.
    /// </summary>
    /// <remarks>
    /// <c>Unavailable</c> khi không có giá trị (BR-34). Ngược lại <c>Recorded</c> — kể cả ở trụ
    /// Internal do GVHD ghi thẳng: <c>Declared</c> dành cho lời khai của NHÓM (bảng đóng góp,
    /// trạng thái use case), còn GVHD ghi là đã chốt.
    /// </remarks>
    private static string StatusFor(JudgmentWriteContext context, decimal? value) =>
        value is null
            ? ClaimObservationStatuses.Unavailable
            : ClaimObservationStatuses.Recorded;
}

/// <summary>Bối cảnh của một lần ghi quan sát ghi tay.</summary>
/// <param name="TeamId">Nhóm được ghi nhận.</param>
/// <param name="RoundId">Mốc.</param>
/// <param name="Pillar"><c>Internal</c> hoặc <c>External</c>.</param>
/// <param name="IsJudgmentLocked">
/// Lượt review đã khoá đánh giá chưa — chỉ có nghĩa ở trụ External (FR-OBS-04, BR-31).
/// </param>
public sealed record JudgmentWriteContext(
    int TeamId,
    int RoundId,
    string Pillar,
    bool IsJudgmentLocked);
