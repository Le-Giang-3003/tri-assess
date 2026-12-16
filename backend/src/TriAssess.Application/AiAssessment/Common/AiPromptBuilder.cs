using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Common.Options;
using TriAssess.Domain.Framework;
using TriAssess.Domain.Registration;

namespace TriAssess.Application.AiAssessment.Common;

/// <summary>
/// Dựng hồ sơ gửi cho nhà cung cấp LLM, và <b>bỏ dữ liệu cá nhân trước khi gửi</b> (FR-AI-02,
/// NFR-26).
/// </summary>
/// <remarks>
/// <para>
/// Phục vụ: FR-AI-02 · Quy tắc: BR-22 (AI đánh giá SẢN PHẨM, không đánh giá người) · NFR-26
/// (không gửi email và mã sinh viên).
/// </para>
/// <para>
/// <b>Việc lọc nằm ở tầng Application, không ở client của nhà cung cấp.</b> Hai lý do: nó là quyết
/// định nghiệp vụ (NFR-26 nói CÁI GÌ không được gửi), và nó phải test được mà không cần một nhà
/// cung cấp nào — <see cref="Scrub"/> là hàm thuần nên unit test gọi nó trực tiếp. Đặt phép lọc
/// trong client nghĩa là nó chỉ được kiểm khi có mạng.
/// </para>
/// <para>
/// <b>Danh sách code được trích XÁC ĐỊNH trước, model chỉ đối chiếu.</b> SRS §3.10.1: <i>"code
/// structure is first extracted deterministically and the model only matches documents against
/// that list"</i>. Ở đây danh sách đó là đường dẫn file của các commit ĐÃ ĐỒNG BỘ
/// (<c>RepoCommitFiles</c> của ANL) — không phải thứ model tự đi đọc. Nhờ vậy câu trả lời
/// <i>"use case này có code không"</i> dựa trên một tập hữu hạn mà người ta kiểm lại được, và BR-22
/// được giữ: AI nhìn cấu trúc sản phẩm, không nhìn ai viết dòng nào.
/// </para>
/// </remarks>
public sealed partial class AiPromptBuilder(
    IApplicationDbContext db,
    IDocumentTextExtractor textExtractor,
    IOptions<AiOptions> options)
{
    /// <summary>Số đường dẫn file tối đa đưa vào danh sách code của một lần chạy.</summary>
    /// <remarks>
    /// Chặn trên hạ tầng, không phải ngưỡng nghiệp vụ: một repository lớn có hàng chục nghìn đường
    /// dẫn và cả danh sách đó sẽ vượt cửa sổ ngữ cảnh của model. Đường dẫn được sắp theo thứ tự
    /// TIỀN ĐỊNH trước khi cắt, nên hai lần chạy trên cùng dữ liệu nhận cùng một danh sách.
    /// </remarks>
    public const int MaxCodeInventoryPaths = 2_000;

    /// <summary>Số đường dẫn thô đọc từ database trước khi lọc rác — rộng hơn trần gửi đi.</summary>
    public const int MaxRawCodePaths = 20_000;

    /// <summary>
    /// Dựng hồ sơ cho một lần chạy: các kiểm AI của khung, tài liệu đã niêm phong, danh sách code
    /// và use case đã đăng ký.
    /// </summary>
    /// <param name="submission">Bộ minh chứng đã niêm phong.</param>
    /// <param name="maxTokens">Chặn trên token của lần chạy.</param>
    /// <param name="cancellationToken">Token huỷ.</param>
    /// <remarks>
    /// Trả <c>null</c> khi khung của mốc không khai kiểm AI nào — người gọi biến nó thành
    /// <c>409 AI_NO_CHECKS_IN_FRAMEWORK</c>. Không ném ở đây vì lớp này không biết gì về HTTP.
    /// </remarks>
    public async Task<AiAssessmentRequest?> BuildAsync(
        AiSubmissionContext submission,
        int maxTokens,
        CancellationToken cancellationToken)
    {
        var checks = await ReadAiChecksAsync(submission.FrameworkId, cancellationToken);
        if (checks.Count == 0) return null;

        var documents = await ReadDocumentsAsync(submission.SubmissionId, cancellationToken);
        var useCases = await ReadUseCasesAsync(submission.TeamId, cancellationToken);
        var codeInventory = await ReadCodeInventoryAsync(
            submission.TeamId, useCases.Select(u => u.Name).ToList(), cancellationToken);

        var (answerable, dropped) = KeepAnswerableChecks(checks, documents, codeInventory, useCases);

        return new AiAssessmentRequest(
            Domain.Ai.AiRunDefaults.CurrentPromptVersion,
            maxTokens,
            answerable,
            documents,
            codeInventory,
            useCases,
            BuildCodeHints(useCases, codeInventory),
            dropped);
    }

    /// <summary>Số file ứng viên tối đa gợi ý cho mỗi use case.</summary>
    public const int MaxHintFilesPerUseCase = 5;

    /// <summary>
    /// Gợi ý file ứng viên theo từng use case (tính xác định); rỗng khi chưa có danh sách code.
    /// </summary>
    private static IReadOnlyList<AiUseCaseCodeHint> BuildCodeHints(
        IReadOnlyList<AiUseCaseInput> useCases,
        IReadOnlyList<string> codeInventory) =>
        codeInventory.Count == 0
            ? []
            : useCases
                .Select(u => new AiUseCaseCodeHint(
                    u.Code, CodeInventory.CandidatesFor(u.Name, codeInventory, MaxHintFilesPerUseCase)))
                .ToList();

    /// <summary>
    /// Bỏ những kiểm mà dữ liệu đầu vào cần cho chúng RỖNG — hỏi model là mời nó bịa (BR-34).
    /// </summary>
    /// <remarks>
    /// <para>
    /// Đo trên dữ liệu seed: danh sách file code rỗng mà <c>ai.usecase_code_found</c> vẫn nhận câu
    /// trả lời dương tính 4/6 lần. Model trích tên tài liệu làm "minh chứng", và phép kiểm vị trí
    /// minh chứng (<see cref="AiEvidenceVerifier"/>) chỉ xác nhận minh chứng TỒN TẠI, không xác
    /// nhận nó CHỨNG MINH điều model nói. Chặn ở đầu vào là chỗ duy nhất đáng tin.
    /// </para>
    /// <para>
    /// Kiểm bị bỏ không sinh <c>AiClaimResults</c>, nên quan sát của nó là <i>Unavailable</i> —
    /// đúng nghĩa "thiếu bằng chứng" của BR-34, và đỡ tốn token cho câu hỏi không thể trả lời.
    /// </para>
    /// </remarks>
    private static (IReadOnlyList<AiCheckRequest> Answerable, IReadOnlyList<AiDroppedCheck> Dropped)
        KeepAnswerableChecks(
            IReadOnlyList<AiCheckRequest> checks,
            IReadOnlyList<AiDocumentInput> documents,
            IReadOnlyList<string> codeInventory,
            IReadOnlyList<AiUseCaseInput> useCases)
    {
        var hasCode = codeInventory.Count > 0;
        var hasUseCases = useCases.Count > 0;
        var hasDocumentText = documents.Any(d => d.Excerpt is not null);

        // Lý do đầu tiên thiếu; null = đủ dữ liệu để hỏi.
        string? MissingFor(string checkKey) => checkKey switch
        {
            FrameworkCheckKeys.AiUseCaseCodeFound =>
                !hasUseCases ? AiDroppedReasons.NoUseCases
                : !hasCode ? AiDroppedReasons.NoCodeInventory
                : null,
            FrameworkCheckKeys.AiSddCodeMatch =>
                !hasCode ? AiDroppedReasons.NoCodeInventory
                : !hasDocumentText ? AiDroppedReasons.NoDocumentText
                : null,
            FrameworkCheckKeys.AiUseCaseTransactionCount =>
                !hasUseCases ? AiDroppedReasons.NoUseCases : null,
            FrameworkCheckKeys.AiSrsProductMatch
                or FrameworkCheckKeys.AiTestReportCredibility
                or FrameworkCheckKeys.AiReportLanguageEnglish =>
                !hasDocumentText ? AiDroppedReasons.NoDocumentText : null,
            _ => null,
        };

        var answerable = new List<AiCheckRequest>();
        var dropped = new List<AiDroppedCheck>();

        foreach (var check in checks)
        {
            var reason = MissingFor(check.CheckKey);

            if (reason is null) answerable.Add(check);
            else dropped.Add(new AiDroppedCheck(check.CheckKey, check.ClaimCode, reason));
        }

        return (answerable, dropped);
    }

    /// <summary>
    /// Các kiểm AI mà khung của mốc yêu cầu — nguồn <c>Industry</c> + <c>Derived</c> +
    /// <c>CheckKey</c> bắt đầu bằng <c>ai.</c>.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Lọc theo <see cref="FrameworkCheckKeys.IsAiCheckKey"/> (tiền tố <c>ai.</c>) chứ không theo
    /// danh sách cứng: một khoá <c>ai.*</c> mới thêm vào khung sẽ tự được gửi cho AI thay vì âm
    /// thầm không bao giờ sinh quan sát nào.
    /// </para>
    /// <para>
    /// <b>Chỉ nhận định cấp NHÓM</b> (BR-22): AI không bao giờ đánh giá một sinh viên cụ thể. Một
    /// nhận định <c>Individual</c> có nguồn <c>ai.*</c> là lỗi cấu hình của khung, và ở đây nó bị
    /// bỏ qua thay vì gửi đi — gửi đi là vi phạm BR-22, còn ném lỗi sẽ chặn cả lần chạy vì một
    /// nhận định sai.
    /// </para>
    /// </remarks>
    private async Task<IReadOnlyList<AiCheckRequest>> ReadAiChecksAsync(
        int? frameworkId,
        CancellationToken cancellationToken)
    {
        if (frameworkId is null) return [];

        var rows = await db.ClaimDefinitions
            .AsNoTracking()
            .Where(c => c.FrameworkId == frameworkId && c.Scope == ClaimScopes.Team)
            .Join(
                db.ClaimSources.Where(s =>
                    s.Source == ClaimSourcePillars.Industry
                    && s.Origin == ClaimSourceOrigins.Derived
                    && s.CheckKey != null),
                claim => claim.Id,
                source => source.ClaimDefinitionId,
                (claim, source) => new
                {
                    claim.Code,
                    claim.Title,
                    claim.Description,
                    claim.ValueType,
                    source.CheckKey,
                    claim.SortOrder,
                })
            .OrderBy(c => c.SortOrder)
            .ThenBy(c => c.Code)
            .ToListAsync(cancellationToken);

        // Lọc tiền tố `ai.` ở bộ nhớ: EF dịch được `StartsWith`, nhưng danh mục khoá còn có rule
        // key và metric key, nên lọc ở đây dùng CHUNG một phép kiểm với FrameworkCheckKeys.
        return rows
            .Where(r => FrameworkCheckKeys.IsAiCheckKey(r.CheckKey))
            .Select(r => new AiCheckRequest(
                r.CheckKey!,
                r.Code,
                r.ValueType,
                AiCheckInstructions.Compose(r.CheckKey!, Scrub(r.Description ?? r.Title))))
            .ToList();
    }

    /// <summary>Tài liệu của bộ minh chứng đã niêm phong, tên file đã lọc (NFR-26).</summary>
    /// <remarks>
    /// <para>
    /// Chỉ bản MỚI NHẤT của mỗi tag: <c>SubmissionArtifacts</c> giữ mọi phiên bản đã nộp, và gửi
    /// cả lịch sử cho model nghĩa là nó đối chiếu tài liệu với một bản nhóm đã thay.
    /// </para>
    /// <para>
    /// <b>Nội dung được trích qua <see cref="IDocumentTextExtractor"/>, và CẮT theo hai trần.</b>
    /// <c>AiOptions.MaxDocumentChars</c> giới hạn từng tài liệu, <c>MaxTotalDocumentChars</c> giới
    /// hạn cả lần chạy; tài liệu được xét theo thứ tự tag nên hai lần chạy trên cùng dữ liệu nhận
    /// cùng một hồ sơ. Tài liệu không trích được — định dạng không đọc được, file hỏng, hoặc tổng
    /// đã chạm trần — đi tiếp với <c>Excerpt = null</c>: kiểm tương ứng khi đó không có căn cứ và
    /// BR-34 biến nó thành quan sát <i>Unavailable</i>, chứ không phải một con số đoán.
    /// </para>
    /// <para>
    /// <b>Trích rồi mới <see cref="Scrub"/>.</b> Phần trích là NỘI DUNG tài liệu nên nó chứa nhiều
    /// email và mã sinh viên hơn cả tên file; bỏ bước lọc ở đây là con đường rò rỉ dữ liệu cá nhân
    /// lớn nhất của cả module (NFR-26).
    /// </para>
    /// </remarks>
    private async Task<IReadOnlyList<AiDocumentInput>> ReadDocumentsAsync(
        int submissionId,
        CancellationToken cancellationToken)
    {
        var artifacts = await db.SubmissionArtifacts
            .AsNoTracking()
            .Where(a => a.SubmissionId == submissionId)
            .Select(a => new { a.ArtifactTypeCode, a.Version, a.FileName, a.StorageKey })
            .ToListAsync(cancellationToken);

        var latest = artifacts
            .GroupBy(a => a.ArtifactTypeCode)
            .Select(g => g.OrderByDescending(a => a.Version).First())
            .OrderBy(a => a.ArtifactTypeCode, StringComparer.Ordinal)
            .ToList();

        var limits = options.Value;
        var remainingChars = limits.MaxTotalDocumentChars;
        var documents = new List<AiDocumentInput>(latest.Count);

        foreach (var artifact in latest)
        {
            var excerpt = await ReadExcerptAsync(
                artifact.StorageKey,
                artifact.FileName,
                Math.Min(limits.MaxDocumentChars, remainingChars),
                cancellationToken);

            if (excerpt is not null) remainingChars -= excerpt.Length;

            documents.Add(new AiDocumentInput(
                artifact.ArtifactTypeCode,
                Scrub(artifact.FileName ?? "(không có tên file)"),
                excerpt));
        }

        return documents;
    }

    /// <summary>
    /// Trích nội dung một tài liệu rồi LỌC dữ liệu cá nhân; <c>null</c> khi không đọc được.
    /// </summary>
    /// <remarks>
    /// <c>StorageKey</c> rỗng nghĩa là nhóm khai một đường dẫn ngoài (<c>ExternalUrl</c>) chứ không
    /// tải file lên — hệ thống không giữ bản nào để đọc, nên không có gì trích. Đó là trạng thái
    /// hợp lệ, không phải lỗi.
    /// </remarks>
    private async Task<string?> ReadExcerptAsync(
        string? storageKey,
        string? fileName,
        int maxChars,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(storageKey) || maxChars <= 0) return null;

        var extracted = await textExtractor.ExtractAsync(
            storageKey, Path.GetExtension(fileName), maxChars, cancellationToken);

        return extracted is null ? null : Scrub(extracted);
    }

    /// <summary>
    /// Danh sách đường dẫn file đã trích XÁC ĐỊNH từ các commit đã đồng bộ — xem ghi chú của lớp.
    /// </summary>
    /// <remarks>
    /// Nhóm chưa khai repository, hoặc chưa đồng bộ lần nào, thì danh sách RỖNG — và đó là một
    /// trạng thái hợp lệ, không phải lỗi: các kiểm đối chiếu code sẽ không kết luận được và quan
    /// sát Industry là <i>Unavailable</i> (BR-34).
    /// </remarks>
    private async Task<IReadOnlyList<string>> ReadCodeInventoryAsync(
        int teamId,
        IReadOnlyCollection<string> useCaseNames,
        CancellationToken cancellationToken)
    {
        var repositoryIds = await db.TeamRepositories
            .AsNoTracking()
            .Where(r => r.TeamId == teamId && r.IsActive)
            .Select(r => r.Id)
            .ToListAsync(cancellationToken);

        if (repositoryIds.Count == 0) return [];

        // Lấy RỘNG hơn trần rồi mới lọc rác và xếp theo độ liên quan trong bộ nhớ: cắt ở SQL
        // theo bảng chữ cái (như trước) để rác như node_modules/ chiếm hết chỗ.
        var raw = await db.RepoCommitFiles
            .AsNoTracking()
            .Where(f => repositoryIds.Contains(f.RepositoryId))
            .Select(f => f.Path)
            .Distinct()
            .OrderBy(path => path)
            .Take(MaxRawCodePaths)
            .ToListAsync(cancellationToken);

        return CodeInventory.Select(raw, useCaseNames, MaxCodeInventoryPaths);
    }

    /// <summary>Use case nhóm đã đăng ký ở Report 3 — đối tượng của kiểm đối chiếu code.</summary>
    private async Task<IReadOnlyList<AiUseCaseInput>> ReadUseCasesAsync(
        int teamId,
        CancellationToken cancellationToken)
    {
        var useCases = await db.UseCases
            .AsNoTracking()
            .Where(u => u.TeamId == teamId
                && u.RegisteredInReport3
                && u.TeamStatus != UseCaseTeamStatuses.Dropped)
            .OrderBy(u => u.Code)
            .Select(u => new { u.Code, u.Name, u.TransactionCount })
            .ToListAsync(cancellationToken);

        return useCases
            .Select(u => new AiUseCaseInput(u.Code, Scrub(u.Name), u.TransactionCount))
            .ToList();
    }

    /// <summary>
    /// NFR-26 · Bỏ email và mã sinh viên khỏi một đoạn văn bản trước khi gửi cho nhà cung cấp.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>Thay bằng chỗ trống có nhãn, không xoá hẳn.</b> Một câu mất hẳn một từ đọc sai nghĩa,
    /// còn <c>[email đã ẩn]</c> giữ nguyên cấu trúc câu và nói rõ cho model rằng ở đó từng có một
    /// định danh — nhờ vậy nó không đoán ra một cái tên để lấp chỗ trống.
    /// </para>
    /// <para>
    /// <b>Lọc theo HÌNH DẠNG, không theo danh sách người.</b> Tra danh sách nghĩa là một mã sinh
    /// viên của kỳ khác, hoặc một mã viết sai một ký tự, sẽ lọt qua. Hình dạng mã sinh viên của cơ
    /// sở là hai chữ cái ngành + sáu chữ số (<c>SE170001</c>), và nó không trùng với cách viết nào
    /// khác trong tài liệu kỹ thuật.
    /// </para>
    /// <para>
    /// Hàm thuần và <c>static</c> nên unit test gọi trực tiếp — NFR-26 là thứ phải có test riêng,
    /// vì một lỗi ở đây gửi dữ liệu cá nhân ra ngoài hệ thống mà không ai thấy.
    /// </para>
    /// </remarks>
    public static string Scrub(string text)
    {
        if (string.IsNullOrWhiteSpace(text)) return text;

        var scrubbed = EmailPattern().Replace(text, "[email đã ẩn]");

        return StudentCodePattern().Replace(scrubbed, "[mã sinh viên đã ẩn]");
    }

    /// <summary>Địa chỉ email ở dạng thông dụng nhất.</summary>
    [GeneratedRegex(
        @"[\w.+-]+@[\w-]+(\.[\w-]+)+",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex EmailPattern();

    /// <summary>
    /// Mã sinh viên: hai chữ cái ngành + sáu chữ số, ví dụ <c>SE170001</c>.
    /// </summary>
    /// <remarks>
    /// <c>\b</c> ở hai đầu để không cắt giữa một chuỗi dài hơn (một hash commit chẳng hạn): cắt
    /// giữa hash sẽ làm vị trí minh chứng của AI trỏ vào một commit không tồn tại.
    /// </remarks>
    [GeneratedRegex(
        @"\b[A-Za-z]{2}\d{6}\b",
        RegexOptions.CultureInvariant)]
    private static partial Regex StudentCodePattern();
}
