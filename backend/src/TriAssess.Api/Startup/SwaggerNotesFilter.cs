using Microsoft.OpenApi.Models;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace TriAssess.Api.Startup;

/// <summary>
/// Gỡ <c>summary</c> và <c>description</c> khỏi mọi operation của tài liệu OpenAPI, để danh sách
/// endpoint trên Swagger UI chỉ còn METHOD và route.
/// </summary>
/// <remarks>
/// <para>
/// <b>Vì sao gỡ ở đây chứ không xoá comment trong code.</b> XML doc comment của controller phục vụ
/// HAI người đọc, và họ cần hai thứ khác nhau. Người VIẾT code đọc nó trong IDE khi đặt con trỏ lên
/// handler — họ cần đủ bối cảnh nghiệp vụ, và checklist PR §5 #2 bắt mọi Command, Query, Handler
/// nêu mã FR. Người TRA endpoint trên Swagger chỉ cần thấy nhanh route nào tồn tại — một đoạn mô tả
/// ba dòng cạnh mỗi dòng làm danh sách 217 action không quét được bằng mắt. Xoá comment để Swagger
/// sạch là trả giá bằng người đọc thứ nhất; gỡ ở tầng tài liệu phục vụ được cả hai.
/// </para>
/// <para>
/// <b>Chỉ gỡ phần văn xuôi, không gỡ phần hợp đồng.</b> <c>IncludeXmlComments</c> vẫn bật, nên mô
/// tả của tham số và của schema vẫn còn — đó là thứ người gọi API cần để điền đúng request. Cái bị
/// gỡ chỉ là ba chỗ: <c>operation.Summary</c>, <c>operation.Description</c>, mô tả của tag.
/// </para>
/// <para>
/// <b>Ghi chú đi đâu.</b> <c>docs/api/endpoint-notes.md</c> — sinh từ chính các comment này bằng
/// <c>node docs/api/build-endpoint-notes.mjs</c>, nên hai bên không bao giờ lệch. Hợp đồng HTTP đầy
/// đủ vẫn ở <c>docs/api/&lt;module&gt;.md</c>.
/// </para>
/// <para>
/// <b>Bật lại khi cần:</b> đặt <c>Swagger:ShowOperationNotes</c> = <c>true</c> thì filter này không
/// được đăng ký và Swagger hiện lại đúng như trước.
/// </para>
/// </remarks>
public sealed class SwaggerNotesFilter : IDocumentFilter
{
    /// <summary>Xoá mô tả của mọi operation và mọi tag trong tài liệu đang sinh.</summary>
    public void Apply(OpenApiDocument swaggerDoc, DocumentFilterContext context)
    {
        ArgumentNullException.ThrowIfNull(swaggerDoc);

        foreach (var pathItem in swaggerDoc.Paths.Values)
        {
            foreach (var operation in pathItem.Operations.Values)
            {
                operation.Summary = null;
                operation.Description = null;
            }
        }

        // Mô tả của tag đến từ `<summary>` ở cấp lớp controller — cũng là văn xuôi dài, cũng gỡ.
        if (swaggerDoc.Tags is null) return;

        foreach (var tag in swaggerDoc.Tags)
        {
            tag.Description = null;
        }
    }
}
