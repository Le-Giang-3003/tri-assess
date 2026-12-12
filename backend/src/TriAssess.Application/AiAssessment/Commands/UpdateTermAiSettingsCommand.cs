using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using TriAssess.Application.AiAssessment.Common;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Common.Errors;
using TriAssess.Application.Common.Options;

namespace TriAssess.Application.AiAssessment.Commands;

/// <summary>
/// FR-AI-05 · Admin bật hoặc tắt AI cho một kỳ — <c>docs/api/ai.md</c>.
/// </summary>
/// <remarks>
/// <para>
/// <b>Công tắc theo KỲ, không theo hệ thống.</b> Một cơ sở có thể chạy thử AI ở một kỳ và tắt ở kỳ
/// sau, và kết quả của kỳ đã đóng vẫn phải đọc được. Khoá <c>ai.enabled</c> ở
/// <c>SystemSettings</c> chỉ là giá trị MẶC ĐỊNH cho kỳ mới tạo — công tắc thật là
/// <c>Terms.AiEnabled</c>.
/// </para>
/// <para>
/// <b>Tắt AI KHÔNG xoá gì.</b> Các lần chạy đã có vẫn đọc được, vì chúng là bằng chứng của một đợt
/// chấm đã xảy ra. Hệ quả của việc tắt là quan sát Industry do AI cung cấp thành <i>Unavailable</i>
/// ở những lần tính sau (BR-34) — nhãn <i>thiếu bằng chứng</i>, không phải một con số 0.
/// </para>
/// </remarks>
/// <param name="TermId">Kỳ cần đổi.</param>
/// <param name="AiEnabled">Bật hoặc tắt.</param>
public sealed record UpdateTermAiSettingsCommand(int TermId, bool AiEnabled)
    : IRequest<TermAiSettingsDto>;

/// <summary>FR-AI-05 · Kiểm hình dạng đầu vào.</summary>
public sealed class UpdateTermAiSettingsCommandValidator
    : AbstractValidator<UpdateTermAiSettingsCommand>
{
    public UpdateTermAiSettingsCommandValidator() => RuleFor(x => x.TermId).GreaterThan(0);
}

/// <summary>FR-AI-05 · Ghi <c>Terms.AiEnabled</c> và trả về cấu hình kèm danh sách dữ liệu đã gửi.</summary>
/// <remarks>
/// <para>Quy tắc: BR-34 · NFR-13 · NFR-26.
/// Lỗi: NOT_FOUND · FORBIDDEN_ROLE.</para>
/// <para>
/// Chỉ <c>Admin</c> gọi được (lớp 1 của NFR-05, ở controller). Khác với mọi cấu hình khác của hệ
/// thống — vốn thuộc Program Manager — vì FR-AI-05 cột Actor ghi <c>ADM</c>: bật AI là quyết định
/// về việc gửi dữ liệu của sinh viên ra một dịch vụ ngoài, không phải một tham số học vụ.
/// </para>
/// </remarks>
public sealed class UpdateTermAiSettingsCommandHandler(
    IApplicationDbContext db,
    IAiAssessmentClient client,
    IOptions<AiOptions> options)
    : IRequestHandler<UpdateTermAiSettingsCommand, TermAiSettingsDto>
{
    public async Task<TermAiSettingsDto> Handle(
        UpdateTermAiSettingsCommand request,
        CancellationToken cancellationToken)
    {
        var term = await db.Terms.FirstOrDefaultAsync(t => t.Id == request.TermId, cancellationToken)
            ?? throw new NotFoundException("kỳ", request.TermId);

        term.AiEnabled = request.AiEnabled;

        await db.SaveChangesAsync(cancellationToken);

        return TermAiSettingsReader.ToDto(
            term.Id, term.Code, term.AiEnabled, client, options.Value);
    }
}

/// <summary>
/// Dựng <see cref="TermAiSettingsDto"/> — dùng chung bởi command ghi và query đọc của FR-AI-05.
/// </summary>
/// <remarks>
/// Một chỗ duy nhất vì danh sách <i>"dữ liệu nào được gửi tới nhà cung cấp"</i> là một cam kết với
/// người dùng (FR-AI-05) và nó phải khớp với thứ <c>AiPromptBuilder</c> thật sự gửi. Hai bản chép
/// tay là hai bản sẽ lệch — và lệch ở đây nghĩa là hệ thống nói sai về việc nó gửi gì ra ngoài.
/// </remarks>
public static class TermAiSettingsReader
{
    /// <summary>
    /// Loại dữ liệu ĐƯỢC gửi — khớp với các field của <c>AiAssessmentRequest</c>.
    /// </summary>
    /// <remarks>
    /// Đổi <c>AiPromptBuilder</c> thì phải đổi danh sách này trong cùng PR: nó là thứ người dùng
    /// đọc để biết điều gì rời khỏi hệ thống.
    /// </remarks>
    public static readonly IReadOnlyList<string> DataSentToProvider =
    [
        "Mã và nội dung nhận định của khung đánh giá",
        "Tag và tên file của tài liệu đã niêm phong",
        "Danh sách đường dẫn file trong repository của nhóm",
        "Mã, tên và số transaction của use case đã đăng ký",
    ];

    /// <summary>Loại dữ liệu KHÔNG BAO GIỜ được gửi (NFR-26).</summary>
    public static readonly IReadOnlyList<string> DataNeverSent =
    [
        "Email của sinh viên và giảng viên",
        "Mã sinh viên",
        "Điểm OGA và điểm bảo vệ",
        "Đánh giá của giảng viên hướng dẫn và của hội đồng",
        "Bảng tỉ lệ đóng góp của từng thành viên",
    ];

    /// <summary>Cấu hình AI của một kỳ ở dạng DTO.</summary>
    public static TermAiSettingsDto ToDto(
        int termId,
        string termCode,
        bool aiEnabled,
        IAiAssessmentClient client,
        AiOptions options) => new()
        {
            TermId = termId,
            TermCode = termCode,
            AiEnabled = aiEnabled,

            // Model chỉ có nghĩa khi đã nối: trả tên model trong lúc chưa có khoá sẽ làm người đọc
            // tưởng hệ thống đang chạy được.
            Model = client.IsConfigured ? client.Model : null,
            PromptVersion = Domain.Ai.AiRunDefaults.CurrentPromptVersion,
            RoundTokenBudget = options.RoundTokenBudget,
            ProviderConfigured = client.IsConfigured,
            DataSentToProvider = DataSentToProvider,
            DataNeverSent = DataNeverSent,
        };
}
