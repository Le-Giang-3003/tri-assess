using Microsoft.Extensions.DependencyInjection;
using Swashbuckle.AspNetCore.Swagger;
using TriAssess.Api.IntegrationTests.TestKit;

namespace TriAssess.Api.IntegrationTests;

/// <summary>
/// Mô tả OpenAPI phải dựng được — <c>NFR-18</c> yêu cầu có nó, và frontend sinh client từ nó.
/// </summary>
/// <remarks>
/// <para>
/// Vì sao cần test này: Swagger chỉ được map ở môi trường Development, nên một lỗi sinh schema
/// (hai kiểu trùng tên, generic lồng nhau mà Swashbuckle không xử lý được) sẽ KHÔNG xuất hiện ở
/// bất kỳ test nào khác — nó nổ lúc người ta mở <c>/swagger</c> trên máy mình. Đợt áp envelope
/// <c>ApiResponse&lt;T&gt;</c> đã đổi <c>ProducesResponseType</c> của **mọi** endpoint, đúng loại
/// thay đổi dễ làm sinh schema hỏng.
/// </para>
/// <para>
/// Test gọi thẳng <c>ISwaggerProvider</c> thay vì <c>GET /swagger/v1/swagger.json</c>, vì host
/// test chạy ở Staging nên endpoint đó không được map.
/// </para>
/// </remarks>
[Collection(ApiTestCollection.Name)]
public sealed class OpenApiDocumentTests(ApiTestFixture fixture)
{
    [Fact]
    public void Mo_ta_OpenAPI_dung_duoc_va_co_endpoint_cua_ca_ba_module_da_hien_thuc()
    {
        using var scope = fixture.Factory.Services.CreateScope();
        var provider = scope.ServiceProvider.GetRequiredService<ISwaggerProvider>();

        var document = provider.GetSwagger("v1");

        document.Should().NotBeNull();

        var paths = document.Paths.Keys.ToList();

        paths.Should().Contain("/api/v1/auth/me");
        paths.Should().Contain("/api/v1/users");
        paths.Should().Contain("/api/v1/terms");
        paths.Should().Contain("/api/v1/terms/{id}/rounds");
        paths.Should().Contain("/api/v1/rounds/{id}/transitions");
        paths.Should().Contain("/api/v1/teams/{id}/description");
        paths.Should().Contain("/api/v1/import-batches/{id}");
    }

    [Fact]
    public void Schema_cua_response_thanh_cong_la_envelope_co_du_success_data_meta()
    {
        using var scope = fixture.Factory.Services.CreateScope();
        var provider = scope.ServiceProvider.GetRequiredService<ISwaggerProvider>();

        var document = provider.GetSwagger("v1");

        var response200 = document.Paths["/api/v1/terms/{id}"]
            .Operations.Values.First()
            .Responses["200"];

        var schemaId = response200.Content["application/json"].Schema.Reference.Id;

        // Swashbuckle đặt tên schema generic theo dạng `<ThamSố><Kiểu>`, ví dụ `TermDtoApiResponse`.
        schemaId.Should().EndWith("ApiResponse",
            "client sinh từ OpenAPI phải thấy envelope, không phải DTO trần");

        document.Components.Schemas[schemaId].Properties.Keys
            .Should().Contain(["success", "data", "meta"]);
    }

    [Fact]
    public void Mac_dinh_khong_operation_nao_mang_ghi_chu_cua_endpoint()
    {
        using var scope = fixture.Factory.Services.CreateScope();
        var provider = scope.ServiceProvider.GetRequiredService<ISwaggerProvider>();

        var document = provider.GetSwagger("v1");

        var conGhiChu = document.Paths
            .SelectMany(path => path.Value.Operations.Select(op => new
            {
                Label = $"{op.Key.ToString().ToUpperInvariant()} {path.Key}",
                op.Value.Summary,
                op.Value.Description,
            }))
            .Where(x => !string.IsNullOrWhiteSpace(x.Summary) || !string.IsNullOrWhiteSpace(x.Description))
            .Select(x => x.Label)
            .ToList();

        conGhiChu.Should().BeEmpty(
            "SwaggerNotesFilter gỡ summary và description của mọi operation — ghi chú ở "
            + "docs/api/endpoint-notes.md, sinh bằng node docs/api/build-endpoint-notes.mjs");

        document.Tags?.Where(tag => !string.IsNullOrWhiteSpace(tag.Description))
            .Should().BeNullOrEmpty("mô tả của tag cũng đến từ <summary> ở cấp lớp controller");
    }

    [Fact]
    public async Task Bat_Swagger_ShowOperationNotes_thi_ghi_chu_hien_lai()
    {
        // Công tắc phải thật sự đảo được. Nếu không, cách duy nhất để xem lại ghi chú trên Swagger
        // là sửa code — và lúc đó người ta sẽ sửa bằng cách xoá hẳn filter.
        await using var factory = new TriAssessApiFactory(new Dictionary<string, string?>
        {
            ["Swagger:ShowOperationNotes"] = "true",
        });

        using var scope = factory.Services.CreateScope();
        var provider = scope.ServiceProvider.GetRequiredService<ISwaggerProvider>();

        var document = provider.GetSwagger("v1");

        document.Paths["/api/v1/terms/{id}"].Operations.Values
            .Should().Contain(op => !string.IsNullOrWhiteSpace(op.Summary));
    }
}
