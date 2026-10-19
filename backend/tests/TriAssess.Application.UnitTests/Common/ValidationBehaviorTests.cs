using FluentValidation;
using MediatR;
using TriAssess.Application.Auth.Commands;
using TriAssess.Application.Common.Behaviors;
using TriAssess.Application.Common.Errors;
using TriAssess.Application.UnitTests.TestKit;

namespace TriAssess.Application.UnitTests.Common;

/// <summary>
/// Global validation: mọi validator chạy TRƯỚC handler, và lỗi được gom thành một
/// <c>VALIDATION_FAILED</c> duy nhất kèm chi tiết theo từng field.
/// </summary>
public sealed class ValidationBehaviorTests
{
    private sealed record DemoCommand(string Email, string Password) : IRequest<string>;

    private sealed class DemoValidatorA : AbstractValidator<DemoCommand>
    {
        public DemoValidatorA()
        {
            RuleFor(x => x.Email).NotEmpty().WithMessage("email là bắt buộc.");
            RuleFor(x => x.Password).MinimumLength(10).WithMessage("Mật khẩu phải có ít nhất 10 ký tự.");
        }
    }

    private sealed class DemoValidatorB : AbstractValidator<DemoCommand>
    {
        public DemoValidatorB()
        {
            RuleFor(x => x.Password).Must(p => p.Any(char.IsDigit)).WithMessage("Mật khẩu phải có cả chữ và số.");
        }
    }

    private static Task<string> NextSucceeds() => Task.FromResult("handler đã chạy");

    [Fact]
    public async Task Khong_co_validator_thi_chay_thang_vao_handler()
    {
        var behavior = new ValidationBehavior<DemoCommand, string>([]);

        var result = await behavior.Handle(new DemoCommand("a@b.c", "x"), NextSucceeds, default);

        result.Should().Be("handler đã chạy");
    }

    [Fact]
    public async Task Hop_le_thi_chay_vao_handler()
    {
        var behavior = new ValidationBehavior<DemoCommand, string>([new DemoValidatorA(), new DemoValidatorB()]);

        var result = await behavior.Handle(new DemoCommand("a@b.c", "MatKhau123"), NextSucceeds, default);

        result.Should().Be("handler đã chạy");
    }

    [Fact]
    public async Task Gom_loi_tu_NHIEU_validator_va_NHIEU_field_trong_mot_lan_tra_ve()
    {
        var behavior = new ValidationBehavior<DemoCommand, string>([new DemoValidatorA(), new DemoValidatorB()]);

        var act = () => behavior.Handle(new DemoCommand("", "abc"), NextSucceeds, default);

        var exception = await act.Should().ThrowAsync<AppValidationException>();
        exception.Which.Code.Should().Be(ErrorCodes.ValidationFailed);
        exception.Which.StatusCode.Should().Be(400);

        var errors = exception.Which.Errors!;

        // Frontend nhận ĐỦ lỗi trong một lần gọi, thay vì sửa một field rồi lại bị trả về lỗi tiếp.
        errors.Should().ContainKey("email");
        errors.Should().ContainKey("password");
        errors["password"].Should().HaveCount(2, "một lỗi từ mỗi validator");
    }

    [Fact]
    public async Task Ten_field_duoc_camelCase_de_khop_JSON_frontend_da_gui_len()
    {
        var behavior = new ValidationBehavior<DemoCommand, string>([new DemoValidatorA()]);

        var act = () => behavior.Handle(new DemoCommand("", "abc"), NextSucceeds, default);

        var exception = await act.Should().ThrowAsync<AppValidationException>();

        exception.Which.Errors!.Keys.Should().AllSatisfy(
            key => char.IsLower(key[0]).Should().BeTrue($"'{key}' phải bắt đầu bằng chữ thường"));
    }

    [Fact]
    public async Task Handler_khong_bao_gio_chay_khi_validate_that_bai()
    {
        var behavior = new ValidationBehavior<DemoCommand, string>([new DemoValidatorA()]);
        var handlerRan = false;

        var act = () => behavior.Handle(
            new DemoCommand("", "abc"),
            () => { handlerRan = true; return Task.FromResult("x"); },
            default);

        await act.Should().ThrowAsync<AppValidationException>();
        handlerRan.Should().BeFalse();
    }
}

/// <summary>NFR-06 · Chính sách mật khẩu, kiểm qua đúng validator mà production dùng.</summary>
public sealed class PasswordPolicyValidatorTests
{
    private static SetPasswordCommandValidator CreateValidator(int minLength = 10) =>
        new(TestOptions.Auth(o => o.PasswordMinLength = minLength));

    [Theory]
    [InlineData("MatKhau123")]
    [InlineData("abcdefghi1")]
    [InlineData("1abcdefghi")]
    public void Mat_khau_dat_chinh_sach_thi_hop_le(string password)
    {
        var result = CreateValidator().Validate(new SetPasswordCommand(null, password));

        result.IsValid.Should().BeTrue();
    }

    [Theory]
    [InlineData("", "Mật khẩu là bắt buộc.")]
    [InlineData("MatKhau12", "Mật khẩu phải có ít nhất 10 ký tự.")]
    [InlineData("MatKhauDaiKhongSo", "Mật khẩu phải có cả chữ và số.")]
    [InlineData("1234567890", "Mật khẩu phải có cả chữ và số.")]
    public void Mat_khau_khong_dat_thi_bao_dung_ly_do(string password, string expectedMessage)
    {
        var result = CreateValidator().Validate(new SetPasswordCommand(null, password));

        result.IsValid.Should().BeFalse();
        result.Errors.Select(e => e.ErrorMessage).Should().Contain(expectedMessage);
    }

    [Fact]
    public void Mat_khau_moi_trung_mat_khau_cu_thi_khong_hop_le()
    {
        var result = CreateValidator().Validate(new SetPasswordCommand("MatKhau123", "MatKhau123"));

        result.IsValid.Should().BeFalse();
        result.Errors.Select(e => e.ErrorMessage)
            .Should().Contain("Mật khẩu mới phải khác mật khẩu hiện tại.");
    }

    [Fact]
    public void Do_dai_toi_thieu_doc_tu_cau_hinh_khong_hard_code()
    {
        // NFR-21 cấm hard-code ngưỡng — đổi cấu hình phải đổi hành vi.
        CreateValidator(minLength: 6).Validate(new SetPasswordCommand(null, "abc123"))
            .IsValid.Should().BeTrue();

        CreateValidator(minLength: 20).Validate(new SetPasswordCommand(null, "abc123"))
            .IsValid.Should().BeFalse();
    }
}
