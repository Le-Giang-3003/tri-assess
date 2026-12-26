using MediatR;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Observations.Commands;
using TriAssess.Application.Observations.Common;

namespace TriAssess.Application.Observations.Queries;

/// <summary>
/// FR-OBS-01 · Đọc biểu mẫu đánh giá trụ Internal của một nhóm — <c>docs/api/obs.md</c>.
/// </summary>
/// <remarks>
/// Mở hơn đường ghi: GVHD ghi, nhưng hội đồng của lượt và Admin đọc được — hội đồng cần thấy trụ
/// Internal để đối chiếu với trụ của họ. <b>Sinh viên và PM không đọc được</b> (SCR-35); controller
/// chặn ở lớp 1.
/// </remarks>
public sealed record GetInternalJudgmentsQuery(int RoundId, int TeamId)
    : IRequest<InternalJudgmentSetDto>;

/// <summary>FR-OBS-01 · Dựng biểu mẫu từ khung của mốc và các quan sát đã ghi.</summary>
/// <remarks>
/// Quy tắc: BR-40 (cờ <c>isReadOnly</c>) · NFR-05.
/// Lỗi: NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT.
/// </remarks>
public sealed class GetInternalJudgmentsQueryHandler(
    IApplicationDbContext db,
    ObservationAccess access,
    ClaimSlotReader slotReader,
    OgaReader ogaReader)
    : IRequestHandler<GetInternalJudgmentsQuery, InternalJudgmentSetDto>
{
    public async Task<InternalJudgmentSetDto> Handle(
        GetInternalJudgmentsQuery request,
        CancellationToken cancellationToken)
    {
        await access.RequireRoundAsync(request.RoundId, cancellationToken);

        await access.EnsureCanReadTeamRecordsAsync(
            request.TeamId, request.RoundId, cancellationToken);

        var submission = await access.FindSubmissionAsync(
            request.TeamId, request.RoundId, cancellationToken);

        return await InternalJudgmentReader.ReadAsync(
            db, slotReader, ogaReader, request.RoundId, request.TeamId, submission, cancellationToken);
    }
}

/// <summary>FR-OBS-02 · Đọc bảng đóng góp của một nhóm ở một mốc — <c>docs/api/obs.md</c>.</summary>
public sealed record GetContributionsQuery(int RoundId, int TeamId) : IRequest<ContributionSetDto>;

/// <summary>FR-OBS-02 · Đọc bảng đóng góp, kèm tổng tỉ lệ và dấu xác nhận của GVHD.</summary>
/// <remarks>
/// Quy tắc: NFR-05. Lỗi: NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT.
/// </remarks>
public sealed class GetContributionsQueryHandler(
    IApplicationDbContext db,
    ObservationAccess access)
    : IRequestHandler<GetContributionsQuery, ContributionSetDto>
{
    public async Task<ContributionSetDto> Handle(
        GetContributionsQuery request,
        CancellationToken cancellationToken)
    {
        await access.RequireRoundAsync(request.RoundId, cancellationToken);

        await access.EnsureCanReadTeamRecordsAsync(
            request.TeamId, request.RoundId, cancellationToken, allowProgramManager: true);

        return await ContributionReader.ReadAsync(
            db, request.RoundId, request.TeamId, cancellationToken);
    }
}

/// <summary>
/// FR-OBS-03 · Đọc điểm OGA của một nhóm, kèm OGA hiện tại và cảnh báo phần dưới điểm sàn —
/// <c>docs/api/obs.md</c>.
/// </summary>
/// <remarks>
/// Không gắn với mốc nào: điểm OGA là của cả kỳ, không của một mốc (Database Design §8.5). Vì vậy
/// phép kiểm quyền đọc dùng mốc <c>0</c> — chỉ GVHD và Admin đọc được (sinh viên và PM bị controller
/// chặn ở lớp 1, SCR-35), còn hội đồng đọc nó qua hồ sơ minh chứng (FR-OBS-08), nơi BR-31 áp.
/// </remarks>
public sealed record GetOgaScoresQuery(int TeamId) : IRequest<OgaScoreSetDto>;

/// <summary>FR-OBS-03 · Đọc bộ điểm OGA, kèm trạng thái khoá của từng phần.</summary>
/// <remarks>
/// Quy tắc: BR-36 · SRS §5.4 #9. Lỗi: NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT.
/// </remarks>
public sealed class GetOgaScoresQueryHandler(ObservationAccess access, OgaReader ogaReader)
    : IRequestHandler<GetOgaScoresQuery, OgaScoreSetDto>
{
    public async Task<OgaScoreSetDto> Handle(
        GetOgaScoresQuery request,
        CancellationToken cancellationToken)
    {
        // roundId = 0: không mốc nào, nên nhánh "thành viên hội đồng của lượt" không khớp và hội
        // đồng nhận 404 ở đây. Đó là đúng — họ đọc điểm OGA qua hồ sơ minh chứng.
        await access.EnsureCanReadTeamRecordsAsync(
            request.TeamId, roundId: 0, cancellationToken);

        return await ogaReader.ReadAsync(request.TeamId, cancellationToken);
    }
}

/// <summary>
/// FR-OBS-04 · Đọc biểu mẫu đánh giá trụ External của một lượt, kèm bằng chứng Industry nếu đã
/// tới lúc — <c>docs/api/obs.md</c>.
/// </summary>
/// <remarks>
/// <b>Đây là endpoint mà BR-31 thể hiện rõ nhất</b>: cùng một URL trả hai hình dạng dữ liệu khác
/// nhau cho hai nhóm người. Thành viên hội đồng chưa khoá đánh giá nhận
/// <c>industryEvidence = null</c>; GVHD luôn nhận đầy đủ. PM không đọc được (SCR-42).
/// </remarks>
public sealed record GetExternalJudgmentsQuery(int ReviewSessionId) : IRequest<ExternalJudgmentSetDto>;

/// <summary>FR-OBS-04 · Dựng biểu mẫu External và quyết định bằng chứng Industry có hiện hay không.</summary>
/// <remarks>
/// Quy tắc: BR-31 · NFR-05. Lỗi: NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT.
/// </remarks>
public sealed class GetExternalJudgmentsQueryHandler(
    IApplicationDbContext db,
    ObservationAccess access,
    ClaimSlotReader slotReader,
    OgaReader ogaReader)
    : IRequestHandler<GetExternalJudgmentsQuery, ExternalJudgmentSetDto>
{
    public async Task<ExternalJudgmentSetDto> Handle(
        GetExternalJudgmentsQuery request,
        CancellationToken cancellationToken)
    {
        var session = await access.RequireSessionAsync(request.ReviewSessionId, cancellationToken);

        await access.EnsureCanReadTeamRecordsAsync(
            session.TeamId, session.RoundId, cancellationToken);

        var councilRole = await access.FindCouncilRoleAsync(session.Id, cancellationToken);

        return await ExternalJudgmentReader.ReadAsync(
            db, slotReader, ogaReader, session, councilRole is not null, cancellationToken);
    }
}

/// <summary>
/// FR-OBS-05 · Đọc kết quả demo của một lượt, kèm ba use case được chọn kiểm transaction —
/// <c>docs/api/obs.md</c>.
/// </summary>
public sealed record GetDemoResultsQuery(int ReviewSessionId) : IRequest<DemoResultSetDto>;

/// <summary>FR-OBS-05 · Đọc kết quả demo và cảnh báo lệch SHA của BR-42.</summary>
/// <remarks>
/// Quy tắc: BR-33 · BR-42 · NFR-05. Lỗi: NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT.
/// </remarks>
public sealed class GetDemoResultsQueryHandler(
    ObservationAccess access,
    DemoResultReader reader)
    : IRequestHandler<GetDemoResultsQuery, DemoResultSetDto>
{
    public async Task<DemoResultSetDto> Handle(
        GetDemoResultsQuery request,
        CancellationToken cancellationToken)
    {
        var session = await access.RequireSessionAsync(request.ReviewSessionId, cancellationToken);

        await access.EnsureCanReadTeamRecordsAsync(
            session.TeamId, session.RoundId, cancellationToken);

        return await reader.ReadAsync(session, cancellationToken);
    }
}

/// <summary>
/// FR-OBS-06 · Đọc danh sách lỗi demo của một lượt, kèm số đếm nuôi <c>B3</c> và <c>B4</c> —
/// <c>docs/api/obs.md</c>.
/// </summary>
public sealed record ListDemoIssuesQuery(int ReviewSessionId) : IRequest<DemoIssueSetDto>;

/// <summary>FR-OBS-06 · Đọc lỗi demo và ba số đếm theo mức độ.</summary>
/// <remarks>Quy tắc: NFR-05. Lỗi: NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT.</remarks>
public sealed class ListDemoIssuesQueryHandler(
    ObservationAccess access,
    DemoIssueReader reader)
    : IRequestHandler<ListDemoIssuesQuery, DemoIssueSetDto>
{
    public async Task<DemoIssueSetDto> Handle(
        ListDemoIssuesQuery request,
        CancellationToken cancellationToken)
    {
        var session = await access.RequireSessionAsync(request.ReviewSessionId, cancellationToken);

        await access.EnsureCanReadTeamRecordsAsync(
            session.TeamId, session.RoundId, cancellationToken);

        return await reader.ReadAsync(session.Id, cancellationToken);
    }
}

/// <summary>FR-OBS-07 · Đọc điểm danh của một lượt — <c>docs/api/obs.md</c>.</summary>
/// <remarks>
/// <c>isComplete</c> là điều kiện đóng buổi của FR-OBS-10, nên frontend dùng nó để bật/tắt nút
/// đóng — và vì cả hai đọc cùng một phép tính, nút bật thì thao tác không bị từ chối vì lý do đó.
/// </remarks>
public sealed record GetAttendanceQuery(int ReviewSessionId) : IRequest<AttendanceSetDto>;

/// <summary>FR-OBS-07 · Đọc điểm danh, luôn trả đủ thành viên kể cả người chưa được điểm danh.</summary>
/// <remarks>Quy tắc: NFR-05. Lỗi: NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT.</remarks>
public sealed class GetAttendanceQueryHandler(
    IApplicationDbContext db,
    ObservationAccess access,
    OgaReader ogaReader)
    : IRequestHandler<GetAttendanceQuery, AttendanceSetDto>
{
    public async Task<AttendanceSetDto> Handle(
        GetAttendanceQuery request,
        CancellationToken cancellationToken)
    {
        var session = await access.RequireSessionAsync(request.ReviewSessionId, cancellationToken);

        await access.EnsureCanReadTeamRecordsAsync(
            session.TeamId, session.RoundId, cancellationToken);

        return await AttendanceReader.ReadAsync(db, ogaReader, session, cancellationToken);
    }
}

/// <summary>
/// FR-OBS-11 · Đọc biên bản của một lượt — <c>docs/api/obs.md</c>.
/// </summary>
/// <remarks>
/// Chỉ thành viên hội đồng của lượt đọc được, khác các endpoint đọc khác của module: biên bản là
/// bản ghi đang hình thành của buổi, và nhóm chỉ thấy nó sau khi quyết định được công bố
/// (<c>BR-23</c>, qua FR-TRI-06).
/// </remarks>
public sealed record GetMinutesQuery(int ReviewSessionId) : IRequest<MinuteSetDto>;

/// <summary>FR-OBS-11 · Đọc các dòng biên bản còn hiệu lực, kèm <c>canEdit</c> của từng dòng.</summary>
/// <remarks>Quy tắc: NFR-05 (lớp 2). Lỗi: NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT.</remarks>
public sealed class GetMinutesQueryHandler(ObservationAccess access, MinuteReader reader)
    : IRequestHandler<GetMinutesQuery, MinuteSetDto>
{
    public async Task<MinuteSetDto> Handle(
        GetMinutesQuery request,
        CancellationToken cancellationToken)
    {
        var session = await access.RequireSessionAsync(request.ReviewSessionId, cancellationToken);
        var (userId, councilRole) = await access.EnsureCouncilMemberAsync(session.Id, cancellationToken);

        return await reader.ReadAsync(session.Id, session.Status, userId, councilRole, cancellationToken);
    }
}
