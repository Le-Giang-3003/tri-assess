using TriAssess.Application.Common.Options;

namespace TriAssess.Application.UnitTests.Auth;

/// <summary>
/// <see cref="FrontendOptions"/> · Nguồn duy nhất của URL frontend: link đặt lại mật khẩu
/// (FR-AUTH-05), URL callback của Google (FR-AUTH-01) và origin của CORS đều dẫn xuất từ
/// <c>Frontend:BaseUrl</c>.
/// </summary>
/// <remarks>
/// Ba chỗ đó từng khai riêng ba lần, nên test ở đây chốt đúng một thứ: dẫn xuất phải chịu được
/// các cách viết BaseUrl mà người vận hành thực sự gõ — có hoặc không dấu <c>/</c> ở cuối, và
/// có path khi frontend nằm dưới một thư mục con.
/// </remarks>
public sealed class FrontendOptionsTests
{
    [Theory]
    [InlineData("http://localhost:5173")]
    [InlineData("http://localhost:5173/")]
    public void Link_dat_lai_mat_khau_khong_bao_gio_co_hai_dau_gach(string baseUrl)
    {
        var options = new FrontendOptions { BaseUrl = baseUrl };

        options.BuildPasswordResetLink("token-0001")
            .Should().Be("http://localhost:5173/auth/reset-password?token=token-0001");
    }

    [Fact]
    public void Token_duoc_escape_truoc_khi_vao_query_string()
    {
        var options = new FrontendOptions();

        // Token sinh ra là base64url nên trong thực tế không có ký tự cần escape; nhưng nếu
        // ISecureTokenService đổi cách sinh thì một dấu `+` hay `&` chưa escape sẽ cắt query
        // string và link gửi đi thành link chết.
        options.BuildPasswordResetLink("a+b&c=d")
            .Should().EndWith("?token=a%2Bb%26c%3Dd");
    }

    [Fact]
    public void Url_callback_cua_Google_noi_tu_BaseUrl_va_OAuthCallbackPath()
    {
        var options = new FrontendOptions { BaseUrl = "https://triassess.fpt.edu.vn/" };

        options.OAuthCallbackUrl.Should().Be("https://triassess.fpt.edu.vn/auth/callback");
    }

    [Theory]
    [InlineData("http://localhost:5173", "http://localhost:5173")]
    [InlineData("http://localhost:5173/", "http://localhost:5173")]
    [InlineData("https://truong.edu.vn/triassess", "https://truong.edu.vn")]
    [InlineData("https://truong.edu.vn:8443/triassess/", "https://truong.edu.vn:8443")]
    public void OriginOf_cat_bo_path_vi_CORS_so_khop_theo_origin(string baseUrl, string expected) =>
        FrontendOptions.OriginOf(baseUrl).Should().Be(expected);

    /// <summary>
    /// BaseUrl thiếu scheme là lỗi cấu hình hay gặp nhất, và nó KHÔNG được biến thành chuỗi rỗng:
    /// <c>WithOrigins("")</c> làm CORS hỏng im lặng thay vì báo lỗi.
    /// </summary>
    [Theory]
    [InlineData("localhost:5173")]
    [InlineData("localhost:5173/")]
    [InlineData("truong.edu.vn")]
    public void BaseUrl_thieu_scheme_thi_tra_nguyen_van_chu_khong_tra_chuoi_rong(string baseUrl) =>
        FrontendOptions.OriginOf(baseUrl).Should().Be(baseUrl.TrimEnd('/'));
}
