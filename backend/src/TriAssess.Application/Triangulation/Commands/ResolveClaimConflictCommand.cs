using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Common.Errors;
using TriAssess.Application.Triangulation.Common;
using TriAssess.Domain.Framework;
using TriAssess.Domain.Observations;
using TriAssess.Domain.Scheduling;
using TriAssess.Domain.Triangulation;

namespace TriAssess.Application.Triangulation.Commands;

/// <summary>
/// FR-TRI-04 · Hội đồng chốt giá trị cuối của một nhận định đang xung đột — <c>docs/api/tri.md</c>.
/// </summary>
/// <remarks>
/// <para>
/// <b>Đây là thao tác mà cả mô hình ba trụ dẫn tới.</b> Khi hai nguồn nói khác nhau, hệ thống
/// KHÔNG chọn thay: nó để kết quả ở <c>Conflict</c> với giá trị cuối trống, và hội đồng đọc minh
/// chứng của từng trụ rồi chốt kèm ghi chú. Cặp <i>giá trị các trụ đã ghi</i> và <i>giá trị hội
/// đồng chốt</i> chính là dữ liệu của RQ2.
/// </para>
/// <para>
/// <b>BR-41 giới hạn giá trị chốt trong khoảng các trụ đã ghi.</b> Hội đồng chọn GIỮA các bằng
/// chứng, họ không đưa thêm một giá trị thứ tư — một con số ngoài khoảng đó không còn nguồn nào
/// giải thích được, và nó cũng không phải một phán định mà là một lần tự đo lại.
/// </para>
/// </remarks>
/// <param name="ClaimResultId">Kết quả đang ở <c>Conflict</c>.</param>
/// <param name="RowVersion">Phiên bản đang nhìn, từ header <c>If-Match</c>.</param>
/// <param name="Level">Mức, chỉ với nhận định <c>Level</c>.</param>
/// <param name="YesNo">Có/không, chỉ với nhận định <c>YesNo</c>.</param>
/// <param name="Number">Giá trị số, chỉ với nhận định <c>Number</c>.</param>
/// <param name="Note">Lý do chốt — BẮT BUỘC.</param>
public sealed record ResolveClaimConflictCommand(
    int ClaimResultId,
    int RowVersion,
    string? Level,
    bool? YesNo,
    decimal? Number,
    string Note) : IRequest<ClaimResultDto>;

/// <summary>FR-TRI-04 · Kiểm hình dạng đầu vào.</summary>
/// <remarks>
/// Ghi chú BẮT BUỘC ở đây, khác với FR-AI-04: một lần chốt xung đột làm đổi kết quả của nhóm, nên
/// lý do là phần của chính quyết định — không có nó thì cặp giá trị trước/sau không giải thích
/// được gì (FR-TRI-04, dữ liệu RQ2).
/// </remarks>
public sealed class ResolveClaimConflictCommandValidator
    : AbstractValidator<ResolveClaimConflictCommand>
{
    public ResolveClaimConflictCommandValidator()
    {
        RuleFor(x => x.ClaimResultId).GreaterThan(0);
        RuleFor(x => x.Note).NotEmpty().MaximumLength(2000);
    }
}

/// <summary>
/// FR-TRI-04 · Ghi giá trị cuối, chuyển kết quả sang <c>Resolved</c> và tính lại verdict cùng mức
/// trần.
/// </summary>
/// <remarks>
/// <para>Quy tắc: BR-31 (chỉ chốt được SAU khi khoá đánh giá) · BR-41 · BR-33 · NFR-05 (lớp 2 và
/// lớp 3) · NFR-13.
/// Lỗi: CLAIM_RESULT_NOT_IN_CONFLICT · RESOLUTION_VALUE_OUT_OF_RANGE · CLAIM_VALUE_INVALID ·
/// CONFLICT · NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT ·
/// FORBIDDEN_BEFORE_JUDGMENT_LOCK.</para>
/// <para>
/// <b>Chỉ chốt được SAU khi lượt khoá đánh giá</b> (BR-31): trước đó hội đồng chưa thấy trụ
/// Industry, nên một lần chốt khi đó là chốt giữa hai trụ trong khi trụ thứ ba còn bị che — và
/// cũng là một đường suy ra giá trị bị che từ chính việc có xung đột hay không.
/// </para>
/// <para>
/// <b>Verdict và mức trần được tính bằng <see cref="TriangulationAlgorithm.Verdict"/></b>, không
/// chép tay: nếu chép thì một lần đổi ngưỡng ở khung sẽ áp cho kết quả tự động mà không áp cho
/// kết quả hội đồng chốt.
/// </para>
/// </remarks>
public sealed class ResolveClaimConflictCommandHandler(
    IApplicationDbContext db,
    TriangulationAccess access,
    IDateTimeProvider clock)
    : IRequestHandler<ResolveClaimConflictCommand, ClaimResultDto>
{
    public async Task<ClaimResultDto> Handle(
        ResolveClaimConflictCommand request,
        CancellationToken cancellationToken)
    {
        var result = await db.ClaimResults
            .FirstOrDefaultAsync(r => r.Id == request.ClaimResultId, cancellationToken)
            ?? throw new NotFoundException("kết quả nhận định", request.ClaimResultId);

        var session = await db.ReviewSessions
            .AsNoTracking()
            .Where(s => s.TeamId == result.TeamId
                && s.RoundId == result.RoundId
                && s.Status != ReviewSessionStatuses.Cancelled)
            .Select(s => new { s.Id, s.JudgmentLockedAt })
            .FirstOrDefaultAsync(cancellationToken)
            ?? throw new NotFoundException("lượt review của nhóm", result.TeamId);

        var (userId, _) = await access.EnsureCouncilMemberAsync(session.Id, cancellationToken);

        // BR-31 · Chốt xung đột là một thao tác SAU khi lộ bằng chứng — xem ghi chú của handler.
        if (session.JudgmentLockedAt is null)
        {
            throw ObservationErrors.ForbiddenBeforeJudgmentLock(session.Id);
        }

        if (result.Status != ClaimResultStatuses.Conflict)
        {
            throw TriangulationErrors.ClaimResultNotInConflict(result.Id, result.Status);
        }

        if (result.RowVersion != request.RowVersion)
        {
            throw new ConflictException(
                "Kết quả nhận định này đã được sửa từ lúc bạn mở nó (phiên bản hiện tại "
                + $"{result.RowVersion}). Nạp lại rồi chốt trên bản mới nhất.",
                ErrorCodes.Conflict,
                "Kết quả đã bị sửa",
                new Dictionary<string, object?> { ["currentRowVersion"] = result.RowVersion });
        }

        var claim = await db.ClaimDefinitions
            .AsNoTracking()
            .Where(c => c.Id == result.ClaimDefinitionId)
            .Select(c => new
            {
                c.Code,
                c.ValueType,
                c.Comparator,
                c.Threshold,
                c.Tolerance,
                c.CeilingOnNotMet,
                c.CeilingOnNeedsRevision,
                c.CeilingOnFail,
            })
            .FirstAsync(cancellationToken);

        var value = DecodeValue(claim.ValueType, claim.Code, request);

        await EnsureWithinObservedRangeAsync(result, claim.Code, value, cancellationToken);

        var outcome = TriangulationAlgorithm.Verdict(
            new TriangulatedClaim(
                result.ClaimDefinitionId,
                claim.Code,
                claim.ValueType,
                claim.Comparator,
                claim.Threshold,
                claim.Tolerance,
                claim.CeilingOnNotMet,
                claim.CeilingOnNeedsRevision,
                claim.CeilingOnFail,
                []),
            new TriangulationOutcome
            {
                Status = ClaimResultStatuses.Resolved,
                SourceCount = result.SourceCount,
                Spread = result.Spread,
                FinalValue = value,
                FinalValueSource = ClaimFinalValueSources.Council,
            });

        result.Status = ClaimResultStatuses.Resolved;
        result.FinalValue = value;
        result.FinalValueSource = ClaimFinalValueSources.Council;
        result.Verdict = outcome.Verdict;
        result.Ceiling = outcome.Ceiling;
        result.ResolutionNote = request.Note;
        result.ResolvedByLecturerId = userId;
        result.ResolvedAt = clock.UtcNow;
        result.AlgorithmVersion = TriangulationAlgorithm.Version;
        result.ComputedAt = clock.UtcNow;
        result.RowVersion++;

        await db.SaveChangesAsync(cancellationToken);

        return TriangulationMapper.ToDto(result, claim.Code, claim.ValueType);
    }

    /// <summary>
    /// Giải mã giá trị hội đồng gửi lên theo kiểu của nhận định.
    /// </summary>
    /// <remarks>
    /// Ở handler chứ không ở validator vì phép kiểm cần biết <c>ValueType</c> — thứ chỉ đọc được
    /// từ database (CLAUDE.md §2.1). Dùng cùng mã lỗi <c>CLAIM_VALUE_INVALID</c> với FR-OBS-01 và
    /// FR-OBS-04: cùng một nguyên nhân thì cùng một mã, kể cả ở hai module.
    /// </remarks>
    private static decimal DecodeValue(
        string valueType,
        string claimCode,
        ResolveClaimConflictCommand request)
    {
        var value = valueType switch
        {
            ClaimValueTypes.Level => ClaimValueCoding.EncodeLevel(request.Level),
            ClaimValueTypes.YesNo => request.YesNo is { } yesNo
                ? ClaimValueCoding.EncodeYesNo(yesNo)
                : null,
            ClaimValueTypes.Number => request.Number,
            _ => null,
        };

        if (value is null || !ClaimValueCoding.IsAcceptable(valueType, value.Value))
        {
            throw ObservationErrors.ClaimValueInvalid(claimCode, valueType);
        }

        return value.Value;
    }

    /// <summary>
    /// BR-41 · Giá trị chốt phải nằm trong khoảng các trụ ĐÃ GHI.
    /// </summary>
    /// <remarks>
    /// Đọc lại quan sát thay vì dùng <c>Spread</c> đã lưu: <c>Spread</c> chỉ là độ rộng, không nói
    /// hai đầu nằm ở đâu. Một trụ duy nhất có giá trị thì khoảng là một điểm — nhưng khi đó kết
    /// quả đã là <c>SingleSource</c>, không phải <c>Conflict</c>, nên nhánh đó không tới đây.
    /// </remarks>
    private async Task EnsureWithinObservedRangeAsync(
        ClaimResult result,
        string claimCode,
        decimal value,
        CancellationToken cancellationToken)
    {
        var observedValues = await db.ClaimObservations
            .AsNoTracking()
            .Where(o => o.TeamId == result.TeamId
                && o.RoundId == result.RoundId
                && o.ClaimDefinitionId == result.ClaimDefinitionId
                && o.StudentId == result.StudentId
                && o.Value != null
                && o.Status != ClaimObservationStatuses.Declared)
            .Select(o => o.Value!.Value)
            .ToListAsync(cancellationToken);

        if (observedValues.Count == 0) return;

        var min = observedValues.Min();
        var max = observedValues.Max();

        if (value < min || value > max)
        {
            throw TriangulationErrors.ResolutionValueOutOfRange(claimCode, min, max);
        }
    }
}
