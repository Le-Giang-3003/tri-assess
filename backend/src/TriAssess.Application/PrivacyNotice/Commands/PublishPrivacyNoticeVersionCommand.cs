using System.Data;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Common.Errors;
using TriAssess.Application.PrivacyNotice.Common;
using TriAssess.Domain.SystemConfig;

namespace TriAssess.Application.PrivacyNotice.Commands;

/// <summary>
/// FR-USR-05 · ADM đăng một phiên bản thông báo mới bằng năm mục bắt buộc — api doc §4.1.10.
/// </summary>
/// <param name="EffectiveAt">UTC. <c>null</c> = hiệu lực ngay lúc đăng.</param>
public sealed record PublishPrivacyNoticeVersionCommand(
    string DataCollected,
    string Purposes,
    string Retention,
    string LlmDisclosure,
    string Contact,
    DateTime? EffectiveAt)
    : IRequest<PrivacyNoticeVersionDetailDto>;

public sealed class PublishPrivacyNoticeVersionCommandValidator : AbstractValidator<PublishPrivacyNoticeVersionCommand>
{
    /// <summary>Dung sai lệch đồng hồ giữa client và server cho <c>effectiveAt</c>.</summary>
    public static readonly TimeSpan ClockSkewTolerance = TimeSpan.FromMinutes(5);

    public PublishPrivacyNoticeVersionCommandValidator(IDateTimeProvider clock)
    {
        // Năm mục là năm thứ FR-USR-05 bắt thông báo phải nêu; bắt buộc cả năm là cách "nêu đủ"
        // kiểm được bằng validator (SRS 1.2).
        Section(x => x.DataCollected, "dataCollected", 2000);
        Section(x => x.Purposes, "purposes", 2000);
        Section(x => x.Retention, "retention", 1000);
        Section(x => x.LlmDisclosure, "llmDisclosure", 2000);
        Section(x => x.Contact, "contact", 500);

        RuleFor(x => x.EffectiveAt)
            .Must(at => at >= clock.UtcNow - ClockSkewTolerance)
            .When(x => x.EffectiveAt.HasValue)
            .WithMessage("effectiveAt không được ở quá khứ.");
    }

    private void Section(System.Linq.Expressions.Expression<Func<PublishPrivacyNoticeVersionCommand, string>> field, string name, int maxLength) =>
        RuleFor(field)
            .Cascade(CascadeMode.Stop)
            .Must(v => !string.IsNullOrWhiteSpace(v)).WithMessage($"{name} là bắt buộc.")
            .MaximumLength(maxLength).WithMessage($"{name} dài tối đa {maxLength} ký tự.");
}

/// <summary>
/// FR-USR-05 · Cấp số phiên bản kế tiếp, ghép nội dung từ năm mục, lưu kèm thời điểm hiệu lực.
/// Các bước (trong MỘT transaction <c>Serializable</c>): đọc mọi phiên bản · từ chối nếu đã có phiên
/// bản chờ · cấp số <c>max + 1</c> · lưu · xoá cache của màn chặn.
/// </summary>
/// <remarks>
/// <para>
/// Hiệu lực ngay thì MỌI người dùng phải xác nhận lại ở request kế tiếp (BR-38). Hiệu lực trong
/// tương lai thì người dùng được nhắc và xác nhận trước được, không bị chặn tới giờ đó (SRS 1.2).
/// </para>
/// <para>
/// Transaction vì đây là kiểm-rồi-ghi trên hai thứ: "chưa có phiên bản chờ" và "số = max + 1". PK của
/// <c>Version</c> đã chặn trùng số; transaction chặn thêm hai lần đăng song song cùng tạo ra hai phiên
/// bản chờ (CLAUDE.md §2.5).
/// </para>
/// <para>Lỗi: VALIDATION_FAILED · PRIVACY_NOTICE_PENDING_EXISTS · CONFLICT.</para>
/// </remarks>
public sealed class PublishPrivacyNoticeVersionCommandHandler(
    IApplicationDbContext db,
    ICurrentUser currentUser,
    IDateTimeProvider clock,
    IPrivacyNoticeProvider privacyNoticeProvider,
    PrivacyNoticeVersionReader reader)
    : IRequestHandler<PublishPrivacyNoticeVersionCommand, PrivacyNoticeVersionDetailDto>
{
    public async Task<PrivacyNoticeVersionDetailDto> Handle(
        PublishPrivacyNoticeVersionCommand request,
        CancellationToken cancellationToken)
    {
        var now = clock.UtcNow;

        // Trễ hơn "bây giờ" trong dung sai lệch đồng hồ thì coi như hiệu lực ngay.
        var effectiveAt = request.EffectiveAt is { } at && at > now ? at : now;

        var version = await db.ExecuteInTransactionAsync(
            async ct =>
            {
                var versions = await db.PrivacyNoticeVersions
                    .Select(v => new { v.Version, v.EffectiveAt, v.WithdrawnAt })
                    .ToListAsync(ct);

                var pending = versions.FirstOrDefault(v => v.WithdrawnAt == null && v.EffectiveAt > now);
                if (pending is not null) throw UserErrors.PrivacyNoticePendingExists(pending.Version);

                // Số của phiên bản đã rút cũng tính: số đã cấp không bao giờ dùng lại.
                var next = versions.Count == 0 ? 1 : versions.Max(v => v.Version) + 1;

                db.PrivacyNoticeVersions.Add(new PrivacyNoticeVersion
                {
                    Version = next,
                    DataCollected = request.DataCollected.Trim(),
                    Purposes = request.Purposes.Trim(),
                    Retention = request.Retention.Trim(),
                    LlmDisclosure = request.LlmDisclosure.Trim(),
                    Contact = request.Contact.Trim(),
                    ContentMarkdown = PrivacyNoticeVersion.ComposeMarkdown(
                        request.DataCollected, request.Purposes, request.Retention, request.LlmDisclosure, request.Contact),
                    EffectiveAt = effectiveAt,
                    PublishedAt = now,
                    PublishedByUserId = currentUser.UserId,
                });

                await db.SaveChangesAsync(ct);
                return next;
            },
            IsolationLevel.Serializable,
            cancellationToken);

        // Sau commit: màn chặn đọc danh sách phiên bản từ cache.
        privacyNoticeProvider.InvalidateCache();

        return (await reader.GetAsync(version, cancellationToken))!;
    }
}
