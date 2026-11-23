using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Infrastructure;
using TriAssess.Infrastructure.Email;

namespace TriAssess.Application.UnitTests.Infrastructure;

/// <summary>
/// FR-AUTH-05 · Chọn cách gửi email theo cấu hình <c>Email:SmtpHost</c>.
/// </summary>
/// <remarks>
/// Đáng một test riêng vì hậu quả của việc chọn sai là âm thầm: khai SMTP mà vẫn dính
/// <c>LoggingEmailSender</c> thì không ai nhận được thư, và LINK ĐẶT LẠI MẬT KHẨU bị ghi vào log.
/// </remarks>
public sealed class EmailSenderRegistrationTests
{
    [Fact]
    public void KhongKhaiSmtpHost_ThiGhiRaLog()
        => Resolve(smtpHost: null, fromAddress: null)
            .Should().BeOfType<LoggingEmailSender>();

    [Fact]
    public void KhaiSmtpHost_ThiGuiThat()
        => Resolve(smtpHost: "smtp.example.com", fromAddress: "no-reply@example.com")
            .Should().BeOfType<SmtpEmailSender>();

    [Fact]
    public void KhaiSmtpHostMaThieuFromAddress_ThiBaoLoiCauHinh()
    {
        var provider = Build(smtpHost: "smtp.example.com", fromAddress: null);

        var act = () => provider.GetRequiredService<IOptions<EmailOptions>>().Value;

        act.Should().Throw<OptionsValidationException>()
            .WithMessage("*Email:FromAddress*");
    }

    private static IEmailSender Resolve(string? smtpHost, string? fromAddress)
        => Build(smtpHost, fromAddress).GetRequiredService<IEmailSender>();

    private static ServiceProvider Build(string? smtpHost, string? fromAddress)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Email:SmtpHost"] = smtpHost,
                ["Email:FromAddress"] = fromAddress,
            })
            .Build();

        return new ServiceCollection()
            .AddLogging()
            // SQLite in-memory: lớp này chỉ cần container dựng được, không chạm database.
            .AddInfrastructure(configuration, options => options.UseSqlite("DataSource=:memory:"))
            .BuildServiceProvider();
    }
}
