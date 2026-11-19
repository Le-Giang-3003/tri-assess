using Microsoft.EntityFrameworkCore;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Domain.Framework;
using TriAssess.Domain.Observations;

namespace TriAssess.Application.Observations.Common;

/// <summary>
/// FR-OBS-09 · Tính ba điều kiện cá nhân của từng sinh viên — <c>A3</c> (không phần OGA nào dưới
/// sàn), <c>S1</c> (OGA hiện tại đạt mức), <c>S2</c> (dự đủ buổi họp với GVHD).
/// </summary>
/// <remarks>
/// <para>
/// Phục vụ: FR-OBS-09, FR-OBS-08 · Quy tắc: BR-35 (ba điều kiện này giới hạn CHÍNH sinh viên đó,
/// không giới hạn cả nhóm), BR-36, BR-37, BR-39.
/// </para>
/// <para>
/// <b>BR-39 là lý do hàm này tồn tại</b>: điều kiện cá nhân phải được tính và hiện ra <i>trước</i>
/// buổi hội đồng kèm mã lý do, và sinh viên không đạt <b>vẫn dự Hội đồng 1.1</b> — nơi điều kiện
/// được xét chính thức. Vì vậy kết quả ở đây là <b>cảnh báo</b>, không phải phán định: nó không
/// chặn ai khỏi buổi nào.
/// </para>
/// <para>
/// <b>Không ngưỡng nào nằm trong code</b> (NFR-21): điểm sàn từng phần đọc từ
/// <c>OgaComponents</c> của kỳ, mức OGA của <c>S1</c> và tỉ lệ dự họp của <c>S2</c> đọc từ
/// <c>ClaimDefinitions.Threshold</c> của chính khung gắn vào mốc. Khung chưa khai ngưỡng thì điều
/// kiện đó trả <c>null</c> — <b>chưa kết luận được</b>, chứ không phải không đạt (BR-34).
/// </para>
/// <para>
/// <b>Tỉ lệ dự họp KHÔNG suy ra từ <c>AttendanceRecords</c>.</b> Bảng đó là điểm danh BUỔI REVIEW
/// (dữ liệu của <c>C5</c>, trụ External). Tỉ lệ của <c>S2</c> là một con số GVHD nhập tay qua
/// FR-OBS-01, thuộc trụ Internal — hai thứ khác nhau cả về nguồn lẫn về ý nghĩa.
/// </para>
/// </remarks>
public sealed class IndividualEligibilityCalculator(IApplicationDbContext db, OgaReader ogaReader)
{
    /// <summary>Ba điều kiện cá nhân của mọi thành viên một nhóm ở một mốc.</summary>
    /// <param name="teamId">Nhóm.</param>
    /// <param name="roundId">Mốc — quyết định khung nào được tra ngưỡng.</param>
    /// <param name="cancellationToken">Token huỷ.</param>
    public async Task<IReadOnlyList<IndividualEligibilityDto>> CalculateAsync(
        int teamId,
        int roundId,
        CancellationToken cancellationToken)
    {
        var oga = await ogaReader.ReadAsync(teamId, cancellationToken);
        var thresholds = await ReadThresholdsAsync(roundId, cancellationToken);

        var meetingRates = await ReadMeetingRatesAsync(
            teamId, roundId, thresholds.MeetingClaimId, cancellationToken);

        return oga.Students
            .Select(student => Evaluate(student, thresholds, meetingRates))
            .ToList();
    }

    /// <summary>
    /// Đánh giá một sinh viên — hàm thuần, nên nó test được mà không cần database.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Mỗi điều kiện có ba kết quả chứ không hai: <c>true</c> (đạt), <c>false</c> (không đạt),
    /// <c>null</c> (chưa đủ dữ liệu để kết luận). Gộp <c>null</c> vào <c>false</c> sẽ làm sinh viên
    /// nhận cảnh báo trượt chỉ vì GVHD chưa nhập xong — đúng thứ mã lý do
    /// <c>insufficient_data</c> tồn tại để tránh.
    /// </para>
    /// <para>
    /// <see cref="IndividualEligibilityDto.IsEligible"/> là <c>true</c> khi KHÔNG điều kiện nào
    /// <c>false</c>. Nghĩa là thiếu dữ liệu không làm mất tư cách — nó chỉ xuất hiện trong
    /// <c>reasonCodes</c> để GVHD biết còn phải nhập gì.
    /// </para>
    /// </remarks>
    public static IndividualEligibilityDto Evaluate(
        StudentOgaDto student,
        EligibilityThresholds thresholds,
        IReadOnlyDictionary<int, decimal> meetingRates)
    {
        var hasAnyScore = student.Parts.Any(p => p.Score is not null);

        // A3 · "không phần nào dưới điểm sàn". Chưa chấm phần nào thì chưa kết luận được: một
        // sinh viên chưa có điểm nào không phải là một sinh viên đạt.
        bool? meetsPartFloor = hasAnyScore ? student.PartsBelowMinimum.Count == 0 : null;

        // S1 · OGA hiện tại so với ngưỡng của khung. Thiếu một trong hai thì null.
        bool? meetsAverage = student.CurrentOga is { } oga && thresholds.MinimumOga is { } minimum
            ? oga >= minimum
            : null;

        decimal? meetingRate = meetingRates.TryGetValue(student.StudentId, out var rate)
            ? rate
            : null;

        // S2 · tỉ lệ dự họp với GVHD (BR-37). Cùng luật ba kết quả.
        bool? meetsMeeting = meetingRate is { } value && thresholds.MinimumMeetingRate is { } required
            ? value >= required
            : null;

        var reasons = new List<string>();

        if (meetsPartFloor is false) reasons.Add(IndividualEligibilityReasons.OgaPartBelowFloor);
        if (meetsAverage is false) reasons.Add(IndividualEligibilityReasons.OgaAverageBelowThreshold);

        if (meetsMeeting is false)
        {
            reasons.Add(IndividualEligibilityReasons.MeetingAttendanceBelowThreshold);
        }

        // Một mã riêng cho "chưa đủ dữ liệu", không gộp vào ba mã trên (BR-39 đòi mã lý do, và
        // ba chỗ dùng nó — thư cho GVHD, thư cho sinh viên, hồ sơ minh chứng — phải nói cùng một
        // thứ bằng cùng một khoá).
        if (meetsPartFloor is null || meetsAverage is null || meetsMeeting is null)
        {
            reasons.Add(IndividualEligibilityReasons.InsufficientData);
        }

        return new IndividualEligibilityDto(
            student.StudentId,
            student.StudentName,
            student.StudentCode,
            meetsPartFloor,
            student.CurrentOga,
            meetsAverage,
            meetingRate,
            meetsMeeting,
            meetsPartFloor is not false && meetsAverage is not false && meetsMeeting is not false,
            reasons);
    }

    /// <summary>
    /// Ngưỡng của <c>S1</c> và <c>S2</c>, tra từ khung gắn vào mốc.
    /// </summary>
    /// <remarks>
    /// <c>S1</c> nhận ra bằng <c>CheckKey</c> <c>oga.current_average</c> — nguồn dẫn xuất của nó đã
    /// khai sẵn phép tính. <c>S2</c> KHÔNG có <c>CheckKey</c> vì nó là nguồn GHI TAY (GVHD nhập tỉ
    /// lệ), nên nó được nhận ra bằng <b>mã nhận định</b> của danh mục SRS §5.5.5 — mã nhận định là
    /// danh tính ổn định của một nhận định trong khung, không phải một ngưỡng.
    /// </remarks>
    public async Task<EligibilityThresholds> ReadThresholdsAsync(
        int roundId,
        CancellationToken cancellationToken)
    {
        var frameworkId = await db.AssessmentRounds
            .AsNoTracking()
            .Where(r => r.Id == roundId)
            .Select(r => r.FrameworkId)
            .FirstOrDefaultAsync(cancellationToken);

        if (frameworkId is null) return EligibilityThresholds.Unknown;

        var claims = await db.ClaimDefinitions
            .AsNoTracking()
            .Where(c => c.FrameworkId == frameworkId)
            .Select(c => new
            {
                c.Id,
                c.Code,
                c.Threshold,
                CheckKeys = c.Sources.Where(s => s.CheckKey != null).Select(s => s.CheckKey!).ToList(),
            })
            .ToListAsync(cancellationToken);

        var averageClaim = claims.FirstOrDefault(c =>
            c.CheckKeys.Contains(FrameworkCheckKeys.OgaCurrentAverage));

        var meetingClaim = claims.FirstOrDefault(c =>
            c.Code == IndividualEligibilityClaims.MeetingAttendance);

        return new EligibilityThresholds(
            averageClaim?.Threshold,
            meetingClaim?.Threshold,
            meetingClaim?.Id);
    }

    /// <summary>
    /// Tỉ lệ dự họp với GVHD của từng sinh viên, đọc từ quan sát Internal ghi tay của nhận định
    /// <c>S2</c> (FR-OBS-01).
    /// </summary>
    /// <remarks>
    /// Khung không có nhận định <c>S2</c> thì trả rỗng — ở những mốc như Review 1 và Review 2,
    /// điều kiện cá nhân không tồn tại, và đó là trạng thái đúng chứ không phải thiếu dữ liệu.
    /// </remarks>
    private async Task<IReadOnlyDictionary<int, decimal>> ReadMeetingRatesAsync(
        int teamId,
        int roundId,
        int? meetingClaimId,
        CancellationToken cancellationToken)
    {
        if (meetingClaimId is null) return new Dictionary<int, decimal>();

        var rows = await db.ClaimObservations
            .AsNoTracking()
            .Where(o => o.TeamId == teamId
                && o.RoundId == roundId
                && o.ClaimDefinitionId == meetingClaimId
                && o.Source == ClaimSourcePillars.Internal
                && o.StudentId != null
                && o.Value != null)
            .Select(o => new { StudentId = o.StudentId!.Value, Value = o.Value!.Value })
            .ToListAsync(cancellationToken);

        return rows.ToDictionary(r => r.StudentId, r => r.Value);
    }
}

/// <summary>
/// Ngưỡng của hai điều kiện cá nhân cần tra từ khung. <c>null</c> = khung chưa khai, nên điều kiện
/// đó chưa kết luận được (BR-34).
/// </summary>
/// <param name="MinimumOga">Mức OGA tối thiểu của <c>S1</c>.</param>
/// <param name="MinimumMeetingRate">Tỉ lệ dự họp tối thiểu của <c>S2</c> (BR-37).</param>
/// <param name="MeetingClaimId">Nhận định <c>S2</c> trong khung, để đọc giá trị GVHD đã nhập.</param>
public sealed record EligibilityThresholds(
    decimal? MinimumOga,
    decimal? MinimumMeetingRate,
    int? MeetingClaimId)
{
    /// <summary>Mốc chưa gắn khung: không ngưỡng nào tra được.</summary>
    public static EligibilityThresholds Unknown { get; } = new(null, null, null);
}

/// <summary>
/// Mã nhận định của ba điều kiện cá nhân trong danh mục <c>SE-COMMITTEE-1.1</c> (SRS §5.5.5).
/// </summary>
/// <remarks>
/// <para>
/// <b>Đây là DANH TÍNH, không phải ngưỡng</b>, nên nó không vi phạm NFR-21: mã <c>S2</c> là tên mà
/// cả đặc tả, hội đồng và tài liệu dùng để gọi một nhận định cụ thể, còn con số <i>80%</i> vẫn là
/// dữ liệu ở <c>ClaimDefinitions.Threshold</c> và PM sửa được.
/// </para>
/// <para>
/// Chỉ <c>S2</c> thực sự cần mã: <c>A3</c> tính thẳng từ điểm OGA, và <c>S1</c> nhận ra được bằng
/// <c>CheckKey</c> vì nguồn của nó là dẫn xuất. Hai mã kia khai ở đây để ba điều kiện của BR-39
/// nằm cùng một chỗ, và để người đọc tra ngược được từ mã lý do về nhận định.
/// </para>
/// </remarks>
public static class IndividualEligibilityClaims
{
    /// <summary>Không phần OGA nào dưới điểm sàn.</summary>
    public const string OgaPartFloor = "A3";

    /// <summary>OGA hiện tại đạt mức yêu cầu.</summary>
    public const string OgaAverage = "S1";

    /// <summary>Dự đủ tỉ lệ buổi họp với GVHD (BR-37).</summary>
    public const string MeetingAttendance = "S2";
}
