using MediatR;
using TriAssess.Application.Registration.Common;

namespace TriAssess.Application.Registration.Queries;

/// <summary>
/// FR-REG-08 và FR-REG-09 · Danh sách demo workflow của một nhóm, kèm trạng thái chốt và lý do
/// chưa chốt được — api doc §4.3.
/// </summary>
public sealed record ListDemoWorkflowsQuery(int TeamId) : IRequest<DemoWorkflowSetDto>;

/// <summary>
/// FR-REG-08, FR-REG-09 · Trả về cả tập workflow cùng kết quả kiểm BR-26.
/// </summary>
/// <remarks>
/// <para>Lỗi: FORBIDDEN_ASSIGNMENT · NOT_FOUND.</para>
/// <para>
/// Query này KHÔNG chỉ trả danh sách: nó trả luôn <c>freezeBlockers</c> và
/// <c>uncoveredActors</c> từ <see cref="DemoWorkflowFreezeCheck"/>. Lý do là BR-26 là luật về cả
/// tập, nên màn hình của leader phải thấy "còn thiếu một workflow và chưa có nhánh ngoại lệ nào"
/// ngay lúc soạn, thay vì chờ GVHD bấm chốt mới biết. Và vì cả hai dùng chung một service, danh
/// sách và lệnh chốt không bao giờ nói khác nhau.
/// </para>
/// </remarks>
public sealed class ListDemoWorkflowsQueryHandler(
    RegistrationAccess access,
    DemoWorkflowFreezeCheck freezeCheck)
    : IRequestHandler<ListDemoWorkflowsQuery, DemoWorkflowSetDto>
{
    public async Task<DemoWorkflowSetDto> Handle(
        ListDemoWorkflowsQuery request,
        CancellationToken cancellationToken)
    {
        await access.RequireTeamAsync(request.TeamId, cancellationToken);
        await access.EnsureCanReadAsync(request.TeamId, cancellationToken);

        return await freezeCheck.InspectAsync(request.TeamId, cancellationToken);
    }
}
