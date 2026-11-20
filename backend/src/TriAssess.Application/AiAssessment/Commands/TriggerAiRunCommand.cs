using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using TriAssess.Application.AiAssessment.Common;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Common.Errors;
using TriAssess.Application.Common.Options;
using TriAssess.Domain.Ai;

namespace TriAssess.Application.AiAssessment.Commands;

/// <summary>
/// FR-AI-01 · Kích hoạt một lần chạy AI trên bộ minh chứng đã niêm phong — <c>docs/api/ai.md</c>.
/// </summary>
/// <remarks>
/// <para>
/// <b>Bốn cửa phải qua, theo đúng thứ tự đó</b>: AI đang bật cho kỳ (FR-AI-05) · bộ minh chứng đã
/// niêm phong (BR-14) · mốc còn hạn mức token (NFR-27) · khung có khai kiểm AI. Thứ tự chọn theo
/// <i>cái nào người dùng sửa được dễ nhất</i>: biết ngay là AI đang tắt thì họ đi tìm Admin, thay
/// vì nhận một lỗi về hạn mức rồi mới phát hiện AI vốn đã tắt.
/// </para>
/// <para>
/// <see cref="ForceRerun"/> bỏ qua việc dùng lại run cũ. Nó tồn tại vì FR-AI-01 nói rõ
/// <i>"unless a rerun is forced"</i>: tài liệu không đổi nhưng bộ prompt có thể đã sửa, và NFR-22
/// cần so độ chính xác giữa các lần.
/// </para>
/// </remarks>
/// <param name="SubmissionId">Bộ minh chứng đã niêm phong.</param>
/// <param name="ForceRerun">Chạy mới dù đã có một run dùng lại được.</param>
public sealed record TriggerAiRunCommand(int SubmissionId, bool ForceRerun = false)
    : IRequest<AiRunDto>;

/// <summary>
/// FR-AI-01 · Tạo một lần chạy ở <c>Queued</c> rồi đẩy vào hàng đợi nền; trả về run ĐÃ CÓ nếu
/// dùng lại được.
/// </summary>
/// <remarks>
/// <para>Quy tắc: BR-14 · BR-31 (hội đồng chỉ thấy <c>status</c>) · NFR-05 (lớp 2) · NFR-13 ·
/// NFR-27.
/// Lỗi: AI_DISABLED_FOR_TERM · AI_PROVIDER_NOT_CONFIGURED · AI_SUBMISSION_NOT_SEALED ·
/// AI_RUN_IN_PROGRESS · AI_BUDGET_EXCEEDED · AI_NO_CHECKS_IN_FRAMEWORK · NOT_FOUND ·
/// FORBIDDEN_ROLE.</para>
/// <para>
/// <b>Trả <c>202</c> và chạy nền, không chạy trong request.</b> Một lời gọi LLM mất hàng chục giây
/// tới vài phút; giữ request mở suốt thời gian đó sẽ chạm timeout của reverse proxy và người dùng
/// mất kết quả của một lần chạy ĐÃ tiêu token thật. Trạng thái đọc lại ở
/// <c>GET /ai-runs/{id}</c>.
/// </para>
/// <para>
/// <b>Đẩy việc SAU khi đã lưu</b>, không trong cùng transaction: việc nền đọc run theo id, nên nó
/// phải thấy được dòng đó. Đẩy trước khi lưu nghĩa là việc nền có thể chạy trước khi dòng tồn tại.
/// </para>
/// </remarks>
public sealed class TriggerAiRunCommandHandler(
    IApplicationDbContext db,
    AiAccess access,
    IAiAssessmentClient client,
    AiPromptBuilder promptBuilder,
    IBackgroundJobQueue jobQueue,
    IDateTimeProvider clock,
    IOptions<AiOptions> options)
    : IRequestHandler<TriggerAiRunCommand, AiRunDto>
{
    public async Task<AiRunDto> Handle(
        TriggerAiRunCommand request,
        CancellationToken cancellationToken)
    {
        var submission = await access.RequireSubmissionAsync(request.SubmissionId, cancellationToken);

        await access.EnsureCanTriggerAsync(submission, cancellationToken);

        AiAccess.EnsureAiEnabled(submission);
        AiAccess.EnsureSealed(submission);

        if (!client.IsConfigured) throw AiErrors.AiProviderNotConfigured();

        var model = client.Model;
        var promptVersion = AiRunDefaults.CurrentPromptVersion;

        var existing = await db.AiAssessmentRuns
            .AsNoTracking()
            .Where(r => r.SubmissionId == submission.SubmissionId)
            .OrderByDescending(r => r.StartedAt)
            .ToListAsync(cancellationToken);

        // Một run đang bay thì KHÔNG xếp thêm, kể cả khi người gọi yêu cầu chạy lại: hai run song
        // song trên cùng một bộ sẽ sinh hai bộ kết quả cho cùng một nhận định.
        if (existing.FirstOrDefault(r => r.IsInFlight) is { } inFlight)
        {
            throw AiErrors.RunInProgress(inFlight.Id, inFlight.Status);
        }

        if (!request.ForceRerun)
        {
            var reusable = existing.FirstOrDefault(r => r.IsReusableFor(model, promptVersion));

            if (reusable is not null)
            {
                return await ToDtoAsync(reusable, submission, reused: true, cancellationToken);
            }
        }

        await EnsureBudgetAvailableAsync(submission, cancellationToken);

        // Dựng hồ sơ TRƯỚC khi tạo run: khung không khai kiểm AI nào thì người gọi phải nhận lỗi
        // ngay, chứ không nhận một run `Succeeded` rỗng mà họ không hiểu.
        var prompt = await promptBuilder.BuildAsync(
            submission, options.Value.MaxTokensPerRun, cancellationToken);

        if (prompt is null) throw AiErrors.NoChecksInFramework(submission.RoundId);

        var run = new AiAssessmentRun
        {
            SubmissionId = submission.SubmissionId,
            CommitSha = submission.CommitSha,
            Model = model,
            PromptVersion = promptVersion,
            Status = AiRunStatuses.Queued,
            TriggeredByUserId = access.CurrentUserId,
            StartedAt = clock.UtcNow,
        };

        db.AiAssessmentRuns.Add(run);
        await db.SaveChangesAsync(cancellationToken);

        var runId = run.Id;

        await jobQueue.EnqueueAsync(
            $"ai-run:{runId}",
            async (serviceProvider, token) =>
            {
                var service = serviceProvider.GetRequiredService<AiRunService>();
                await service.RunAsync(runId, token);
            });

        return await ToDtoAsync(run, submission, reused: false, cancellationToken);
    }

    /// <summary>
    /// NFR-27 · Chặn lần chạy mới khi mốc đã dùng hết hạn mức token.
    /// </summary>
    /// <remarks>
    /// Cộng dồn token của MỌI lần chạy trong mốc, kể cả run <c>Failed</c>: một lần gọi lỗi vẫn
    /// tiêu token thật ở phía nhà cung cấp, nên bỏ chúng ra khỏi phép cộng sẽ làm hạn mức không
    /// chặn được gì khi nhà cung cấp đang hỏng.
    /// </remarks>
    private async Task EnsureBudgetAvailableAsync(
        AiSubmissionContext submission,
        CancellationToken cancellationToken)
    {
        var budget = options.Value.RoundTokenBudget;
        if (budget <= 0) return;

        var used = await db.AiAssessmentRuns
            .AsNoTracking()
            .Where(r => r.Submission.RoundId == submission.RoundId)
            .SumAsync(
                r => (r.PromptTokens ?? 0) + (r.CompletionTokens ?? 0),
                cancellationToken);

        if (used >= budget)
        {
            throw AiErrors.BudgetExceeded(submission.RoundId, used, budget);
        }
    }

    private async Task<AiRunDto> ToDtoAsync(
        AiAssessmentRun run,
        AiSubmissionContext submission,
        bool reused,
        CancellationToken cancellationToken)
    {
        var claimResultCount = run.IsSucceeded
            ? await db.AiClaimResults.CountAsync(r => r.RunId == run.Id, cancellationToken)
            : 0;

        var findingCount = run.IsSucceeded
            ? await db.AiFindings.CountAsync(f => f.RunId == run.Id, cancellationToken)
            : 0;

        return AiRunMapper.ToDto(
            run,
            submission.TeamId,
            submission.RoundId,
            reused,
            claimResultCount,
            findingCount);
    }
}
