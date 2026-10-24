using MediatR;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Registration.Common;

namespace TriAssess.Application.Registration.Queries;

/// <summary>
/// FR-REG-10 · Ma trận truy vết của một nhóm — api doc §4.3.
/// </summary>
public sealed record GetTraceabilityMatrixQuery(int TeamId) : IRequest<TraceabilityMatrixDto>;

/// <summary>
/// FR-REG-10 · Tính năng baseline → use case → workflow → kết quả demo, cùng các tính năng chưa
/// có use case hoàn thành.
/// </summary>
/// <remarks>Lỗi: FORBIDDEN_ASSIGNMENT · NOT_FOUND.</remarks>
public sealed class GetTraceabilityMatrixQueryHandler(
    RegistrationAccess access,
    TraceabilityMatrixBuilder builder)
    : IRequestHandler<GetTraceabilityMatrixQuery, TraceabilityMatrixDto>
{
    public async Task<TraceabilityMatrixDto> Handle(
        GetTraceabilityMatrixQuery request,
        CancellationToken cancellationToken)
    {
        await access.RequireTeamAsync(request.TeamId, cancellationToken);
        await access.EnsureCanReadAsync(request.TeamId, cancellationToken);

        return await builder.BuildAsync(request.TeamId, cancellationToken);
    }
}

/// <summary>
/// FR-REG-10 · Xuất ma trận truy vết ra <c>.xlsx</c> — api doc §4.3, NFR-14.
/// </summary>
public sealed record ExportTraceabilityMatrixQuery(int TeamId) : IRequest<ExportedFile>;

/// <summary>
/// FR-REG-10 · Dựng ma trận rồi kết xuất ra tệp bảng tính để đưa vào hồ sơ minh chứng.
/// </summary>
/// <remarks>
/// <para>Lỗi: FORBIDDEN_ASSIGNMENT · NOT_FOUND.</para>
/// <para>
/// Đây là một <b>Query</b> dù nó sinh ra một tệp: nó không đổi dữ liệu nào (CLAUDE.md §2.1). Tệp
/// được dựng trong bộ nhớ và trả thẳng về, không lưu lại — một ma trận đã xuất là ảnh chụp của
/// một thời điểm, và lưu nó sẽ tạo ra hai nguồn sự thật cho cùng một câu hỏi.
/// </para>
/// <para>
/// Dùng CHUNG <see cref="TraceabilityMatrixBuilder"/> với endpoint xem: bản xuất và bản trên màn
/// hình phải là cùng một dữ liệu, nếu không thì hồ sơ minh chứng và thứ hội đồng nhìn thấy sẽ
/// lệch nhau.
/// </para>
/// </remarks>
public sealed class ExportTraceabilityMatrixQueryHandler(
    RegistrationAccess access,
    TraceabilityMatrixBuilder builder,
    ITraceabilityMatrixExporter exporter)
    : IRequestHandler<ExportTraceabilityMatrixQuery, ExportedFile>
{
    public async Task<ExportedFile> Handle(
        ExportTraceabilityMatrixQuery request,
        CancellationToken cancellationToken)
    {
        await access.RequireTeamAsync(request.TeamId, cancellationToken);
        await access.EnsureCanReadAsync(request.TeamId, cancellationToken);

        var matrix = await builder.BuildAsync(request.TeamId, cancellationToken);

        return exporter.Export(matrix);
    }
}
