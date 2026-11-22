using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Common.Errors;
using TriAssess.Application.Frameworks.Common;
using TriAssess.Application.Triangulation.Common;
using TriAssess.Domain.Academic;
using TriAssess.Domain.Framework;
using TriAssess.Domain.Triangulation;

namespace TriAssess.Application.Triangulation.Commands;

/// <summary>
/// FR-TRI-13 · Một thành viên hội đồng nhập hoặc sửa điểm của CHÍNH MÌNH — <c>docs/api/tri.md</c>.
/// </summary>
/// <remarks>
/// <para>
/// <b>Ba cửa, và cả ba đều cần thiết:</b> mốc phải có <c>OutcomeMode = ScoreMatrix</c> (FR-TRI-13,
/// MSG-TRI-04) · lượt phải ĐÃ KHOÁ ĐÁNH GIÁ (cùng luật với BR-31) · người gọi phải ở hội đồng của
/// lượt.
/// </para>
/// <para>
/// <b>Vì sao chấm chỉ mở sau khi khoá.</b> FR-TRI-13 nói rõ <i>"so that scores are not anchored on
/// tool evidence"</i>: nếu hội đồng thấy số liệu công cụ trước khi chấm thì điểm của họ neo vào
/// đó, và cả phần nghiên cứu về mức độ độc lập giữa các nguồn mất ý nghĩa.
/// </para>
/// <para>
/// <b>Mỗi người chỉ ghi điểm của chính mình.</b> <c>ScoredByUserId</c> lấy từ người gọi, không từ
/// request — một field trong body nghĩa là một thành viên ghi được điểm thay người khác.
/// </para>
/// </remarks>
/// <param name="ReviewSessionId">Lượt review ở mốc ma trận điểm.</param>
/// <param name="Scores">Các ô điểm người gọi nhập.</param>
public sealed record SaveDefenseScoresCommand(
    int ReviewSessionId,
    IReadOnlyList<DefenseScoreInput> Scores) : IRequest<DefenseScoreMatrixDto>;

/// <summary>Một ô điểm mà thành viên hội đồng gửi lên.</summary>
/// <param name="ScoreComponentId">Thành phần của khung.</param>
/// <param name="StudentId"><c>null</c> = thành phần chấm cho cả nhóm.</param>
/// <param name="Score">Điểm, trong khoảng 0 … <c>MaxScore</c> của thành phần.</param>
/// <param name="Note">Ghi chú — tuỳ chọn.</param>
public sealed record DefenseScoreInput(
    int ScoreComponentId,
    int? StudentId,
    decimal Score,
    string? Note);

/// <summary>FR-TRI-13 · Kiểm hình dạng đầu vào.</summary>
/// <remarks>
/// Trần điểm KHÔNG kiểm ở đây: nó là <c>ScoreComponents.MaxScore</c>, dữ liệu của khung, nên phép
/// kiểm cần một truy vấn và thuộc handler (CLAUDE.md §2.1). Ở đây chỉ chặn số âm.
/// </remarks>
public sealed class SaveDefenseScoresCommandValidator : AbstractValidator<SaveDefenseScoresCommand>
{
    public SaveDefenseScoresCommandValidator()
    {
        RuleFor(x => x.ReviewSessionId).GreaterThan(0);
        RuleFor(x => x.Scores).NotEmpty();

        RuleForEach(x => x.Scores).ChildRules(score =>
        {
            score.RuleFor(s => s.ScoreComponentId).GreaterThan(0);
            score.RuleFor(s => s.Score).GreaterThanOrEqualTo(0);
            score.RuleFor(s => s.Note).MaximumLength(2000);
        });
    }
}

/// <summary>FR-TRI-13 · Upsert các ô điểm của người gọi, sau khi qua ba cửa và kiểm trần điểm.</summary>
/// <remarks>
/// <para>Quy tắc: BR-23 · BR-31 · NFR-05 (lớp 2 và lớp 3) · NFR-13.
/// Lỗi: OUTCOME_MODE_NOT_SCORE_MATRIX · DEFENSE_SCORE_OUT_OF_RANGE ·
/// SCORE_COMPONENT_NOT_IN_FRAMEWORK · SCORE_COMPONENT_SCOPE_MISMATCH · VALIDATION_FAILED ·
/// NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT · FORBIDDEN_BEFORE_JUDGMENT_LOCK.</para>
/// <para>
/// Upsert theo khoá nghiệp vụ (lượt, người chấm, sinh viên, thành phần): một lần gửi lại cùng một
/// ô là một lần SỬA, không phải một dòng thứ hai.
/// </para>
/// </remarks>
public sealed class SaveDefenseScoresCommandHandler(
    IApplicationDbContext db,
    TriangulationAccess access,
    DefenseScoreAggregator aggregator,
    IDateTimeProvider clock)
    : IRequestHandler<SaveDefenseScoresCommand, DefenseScoreMatrixDto>
{
    public async Task<DefenseScoreMatrixDto> Handle(
        SaveDefenseScoresCommand request,
        CancellationToken cancellationToken)
    {
        var session = await access.RequireSessionAsync(request.ReviewSessionId, cancellationToken);
        var (userId, councilRole) = await access.EnsureCouncilMemberAsync(
            session.Id, cancellationToken);

        var outcomeMode = await db.AssessmentRounds
            .AsNoTracking()
            .Where(r => r.Id == session.RoundId)
            .Select(r => r.OutcomeMode)
            .FirstAsync(cancellationToken);

        if (outcomeMode != OutcomeModes.ScoreMatrix)
        {
            throw TriangulationErrors.OutcomeModeNotScoreMatrix(session.RoundId, outcomeMode);
        }

        // Cùng luật với BR-31 (FR-TRI-13): chấm chỉ mở sau khi khoá đánh giá.
        if (session.JudgmentLockedAt is null)
        {
            throw ObservationErrors.ForbiddenBeforeJudgmentLock(session.Id);
        }

        var facts = await aggregator.ReadAsync(
            session.Id, session.TeamId, session.RoundId, cancellationToken);

        var componentsById = facts.Components.ToDictionary(c => c.Id);
        var studentIds = facts.Students.Select(s => s.StudentId).ToHashSet();

        var unknownComponents = request.Scores
            .Where(s => !componentsById.ContainsKey(s.ScoreComponentId))
            .Select(s => s.ScoreComponentId)
            .Distinct()
            .ToList();

        if (unknownComponents.Count > 0)
        {
            throw TriangulationErrors.ScoreComponentNotInFramework(
                unknownComponents, session.RoundId);
        }

        var existing = await db.DefenseScores
            .Where(s => s.ReviewSessionId == session.Id && s.ScoredByUserId == userId)
            .ToListAsync(cancellationToken);

        var byKey = existing.ToDictionary(s => (s.StudentId, s.ScoreComponentId));

        foreach (var input in request.Scores)
        {
            var component = componentsById[input.ScoreComponentId];

            EnsureScopeMatches(component, input, studentIds);

            if (input.Score > component.MaxScore)
            {
                throw TriangulationErrors.DefenseScoreOutOfRange(
                    component.Code, input.Score, component.MaxScore);
            }

            // Thành phần cấp nhóm luôn lưu với StudentId = null, bất kể client gửi gì: quy ước đó
            // là phần của khoá nghiệp vụ, và một dòng cấp nhóm gắn vào một sinh viên sẽ bị phép
            // tổng hợp đọc như điểm cá nhân.
            var studentKey = component.ScoreScope == ScoreComponentScopes.Individual
                ? input.StudentId
                : null;

            if (byKey.TryGetValue((studentKey, input.ScoreComponentId), out var row))
            {
                row.Score = input.Score;
                row.Note = input.Note;
                row.ScoredAt = clock.UtcNow;
                row.RowVersion++;

                continue;
            }

            var created = new DefenseScore
            {
                ReviewSessionId = session.Id,
                ScoredByUserId = userId,
                StudentId = studentKey,
                ScoreComponentId = input.ScoreComponentId,
                Score = input.Score,
                Note = input.Note,
                ScoredAt = clock.UtcNow,
            };

            db.DefenseScores.Add(created);
            byKey[(studentKey, input.ScoreComponentId)] = created;
        }

        await db.SaveChangesAsync(cancellationToken);

        return await DefenseScoreMatrixReader.ReadAsync(
            db, aggregator, session, councilRole, userId, cancellationToken);
    }

    /// <summary>
    /// <c>studentId</c> phải khớp <c>ScoreScope</c> của thành phần, và phải là thành viên nhóm.
    /// </summary>
    private static void EnsureScopeMatches(
        ScoreComponentDto component,
        DefenseScoreInput input,
        IReadOnlySet<int> studentIds)
    {
        var isIndividual = component.ScoreScope == ScoreComponentScopes.Individual;

        if (isIndividual && (input.StudentId is null || !studentIds.Contains(input.StudentId.Value)))
        {
            throw TriangulationErrors.ScoreComponentScopeMismatch(
                component.Code, component.ScoreScope);
        }

        if (!isIndividual && input.StudentId is not null)
        {
            throw TriangulationErrors.ScoreComponentScopeMismatch(
                component.Code, component.ScoreScope);
        }
    }
}

/// <summary>
/// Dựng <see cref="DefenseScoreMatrixDto"/> đã LỌC theo người gọi — FR-TRI-13.
/// </summary>
/// <remarks>
/// <para>
/// Dùng chung bởi command ghi điểm và query đọc ma trận, nên hai bên không bao giờ lọc khác nhau.
/// </para>
/// <para>
/// <b>Luật lọc</b> (FR-TRI-13): trước khi buổi ĐÓNG, mỗi thành viên chỉ thấy điểm của chính mình;
/// Chủ tịch thấy cả ma trận. Sau khi buổi đóng thì mọi thành viên thấy cả ma trận — lúc đó không
/// còn ai neo điểm vào ai được nữa.
/// </para>
/// </remarks>
public static class DefenseScoreMatrixReader
{
    /// <summary>Ma trận điểm của một lượt, đã lọc theo vai và theo trạng thái buổi.</summary>
    public static async Task<DefenseScoreMatrixDto> ReadAsync(
        IApplicationDbContext db,
        DefenseScoreAggregator aggregator,
        Domain.Scheduling.ReviewSession session,
        string councilRole,
        int callerUserId,
        CancellationToken cancellationToken)
    {
        var facts = await aggregator.ReadAsync(
            session.Id, session.TeamId, session.RoundId, cancellationToken);

        var seesAll = councilRole == CouncilRoles.Chair || session.IsFinished;

        var cells = seesAll
            ? facts.Cells
            : facts.Cells.Where(c => c.ScoredByUserId == callerUserId).ToList();

        return new DefenseScoreMatrixDto
        {
            ReviewSessionId = session.Id,
            TeamId = session.TeamId,
            RoundId = session.RoundId,
            JudgmentLockedAt = session.JudgmentLockedAt,
            CouncilRole = councilRole,
            SeesAllScorers = seesAll,
            Components = facts.Components,
            Students = facts.Students,
            Cells = cells,
            CouncilMemberCount = facts.CouncilMemberIds.Count,
            MissingCellCount = facts.MissingCellCount,
        };
    }
}
