using Microsoft.EntityFrameworkCore;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Common.Errors;
using TriAssess.Application.Frameworks.Common;
using TriAssess.Domain.Framework;
using TriAssess.Domain.Observations;

namespace TriAssess.Application.Observations.Common;

/// <summary>
/// Dựng biểu mẫu ghi nhận của một trụ: MỘT Ô cho mỗi nhận định ghi tay (× mỗi sinh viên nếu nhận
/// định là <c>Individual</c>), kèm giá trị đã ghi nếu có — FR-OBS-01 và FR-OBS-04.
/// </summary>
/// <remarks>
/// <para>
/// <b>Biểu mẫu do KHUNG quyết định, không do dữ liệu đã ghi quyết định.</b> Vì vậy ô được trả về
/// cả khi chưa ai ghi gì (<c>status = null</c>). Nếu chỉ trả các dòng đã có thì người ghi không
/// biết mình còn thiếu nhận định nào — và một nhận định bị bỏ quên sẽ đứng ở <c>Pending</c> cho
/// tới giữa buổi hội đồng.
/// </para>
/// <para>
/// <b>Chỉ nhận định có nguồn GHI TAY ở trụ đang xem</b> (<c>ClaimSources.Origin = Manual</c>).
/// Nhận định mà trụ đó là <c>Derived</c> không có ô: giá trị của nó do FR-TRI-01 tính, và ghi tay
/// vào đấy sẽ bị lần tính lại kế tiếp ghi đè.
/// </para>
/// <para>
/// Dùng chung bởi hai đường đọc và hai đường ghi (FR-OBS-01, FR-OBS-04). Một bộ nhận định khác
/// nhau giữa lúc đọc và lúc ghi nghĩa là người ghi điền được một ô mà server từ chối, hoặc ngược
/// lại — nên phép lọc chỉ được viết ở một chỗ.
/// </para>
/// </remarks>
public sealed class ClaimSlotReader(IApplicationDbContext db)
{
    /// <summary>
    /// Các nhận định ghi tay của một trụ, theo khung đã gắn vào mốc.
    /// </summary>
    /// <param name="roundId">Mốc.</param>
    /// <param name="pillar"><c>Internal</c> hoặc <c>External</c>.</param>
    /// <param name="cancellationToken">Token huỷ.</param>
    /// <remarks>
    /// Mốc chưa gắn khung thì trả RỖNG, không ném: mốc được tạo trước khi PM gắn khung
    /// (FR-ACD-03), và màn hình ghi nhận phải nói "mốc chưa có khung" thay vì một lỗi hệ thống.
    /// </remarks>
    public async Task<IReadOnlyList<ManualClaim>> ReadManualClaimsAsync(
        int roundId,
        string pillar,
        CancellationToken cancellationToken)
    {
        var frameworkId = await db.AssessmentRounds
            .AsNoTracking()
            .Where(r => r.Id == roundId)
            .Select(r => r.FrameworkId)
            .FirstOrDefaultAsync(cancellationToken);

        if (frameworkId is null) return [];

        // JOIN tường minh chứ không SelectMany qua navigation: SelectMany kèm điều kiện dịch thành
        // SQL APPLY, mà SQLite — provider của cả hai bộ test — không hỗ trợ (cùng mẫu với
        // EvidenceAccess của EVD).
        var rows = await db.ClaimDefinitions
            .AsNoTracking()
            .Where(c => c.FrameworkId == frameworkId)
            .Join(
                db.ClaimSources
                    .Where(s => s.Source == pillar && s.Origin == ClaimSourceOrigins.Manual),
                claim => claim.Id,
                source => source.ClaimDefinitionId,
                (claim, source) => new
                {
                    claim.Id,
                    claim.Code,
                    claim.Title,
                    claim.Category,
                    claim.ValueType,
                    claim.Scope,
                    claim.Comparator,
                    claim.Threshold,
                    source.InputHint,
                    claim.SortOrder,
                })
            .OrderBy(c => c.SortOrder)
            .ThenBy(c => c.Code)
            .ToListAsync(cancellationToken);

        var claimIds = rows.Select(r => r.Id).ToList();

        var standardRefs = (await db.ClaimStandardRefs
                .AsNoTracking()
                .Where(r => claimIds.Contains(r.ClaimDefinitionId))
                .OrderBy(r => r.Standard)
                .ThenBy(r => r.Reference)
                .ToListAsync(cancellationToken))
            .ToLookup(
                r => r.ClaimDefinitionId,
                r => new ClaimStandardRefDto
                {
                    Id = r.Id,
                    Standard = r.Standard,
                    Reference = r.Reference,
                    Note = r.Note,
                });

        // Dựng record SAU khi đã đọc: EF không sắp xếp được trên thuộc tính của một record vừa
        // khởi tạo trong câu truy vấn, nên thứ tự phải áp lên cột gốc rồi mới map.
        return rows
            .Select(r => new ManualClaim(
                r.Id,
                r.Code,
                r.Title,
                r.Category,
                r.ValueType,
                r.Scope,
                r.Comparator,
                r.Threshold,
                r.InputHint,
                r.SortOrder,
                standardRefs[r.Id].ToList()))
            .ToList();
    }

    /// <summary>
    /// Dựng danh sách ô từ bộ nhận định, danh sách sinh viên và các quan sát đã ghi.
    /// </summary>
    /// <param name="claims">Nhận định ghi tay của trụ.</param>
    /// <param name="students">Thành viên nhóm — dùng để nở nhận định <c>Individual</c>.</param>
    /// <param name="existing">Quan sát đã ghi của trụ đó.</param>
    /// <param name="includeInitialValue">
    /// <c>true</c> ở trụ External SAU khi khoá: lúc đó <c>initialValue</c> là dữ liệu nghiên cứu
    /// hợp lệ để trả ra. Trước khi khoá nó luôn <c>null</c> nên không cần che.
    /// </param>
    /// <remarks>
    /// Hàm thuần trên dữ liệu đã nạp, không truy vấn gì: nhờ vậy nó test được trực tiếp, và nó là
    /// nơi duy nhất quyết định <i>một nhận định <c>Individual</c> nở thành bao nhiêu ô</i>.
    /// </remarks>
    public static IReadOnlyList<ClaimObservationSlotDto> BuildSlots(
        IReadOnlyList<ManualClaim> claims,
        IReadOnlyList<ObservationStudent> students,
        IReadOnlyList<ClaimObservation> existing,
        bool includeInitialValue)
    {
        var byKey = existing.ToDictionary(o => (o.ClaimDefinitionId, o.StudentId));
        var slots = new List<ClaimObservationSlotDto>();

        foreach (var claim in claims)
        {
            if (claim.Scope == ClaimScopes.Team)
            {
                slots.Add(ToSlot(claim, null, null, byKey, includeInitialValue));
                continue;
            }

            // Nhận định Individual nở thành MỘT ô cho mỗi thành viên. Nhóm chưa có thành viên nào
            // thì không có ô — đúng, vì không có ai để chấm.
            foreach (var student in students)
            {
                slots.Add(ToSlot(claim, student.StudentId, student.FullName, byKey, includeInitialValue));
            }
        }

        return slots;
    }

    private static ClaimObservationSlotDto ToSlot(
        ManualClaim claim,
        int? studentId,
        string? studentName,
        IReadOnlyDictionary<(int, int?), ClaimObservation> byKey,
        bool includeInitialValue)
    {
        byKey.TryGetValue((claim.ClaimDefinitionId, studentId), out var observation);

        return new ClaimObservationSlotDto
        {
            ClaimDefinitionId = claim.ClaimDefinitionId,
            ClaimCode = claim.Code,
            Title = claim.Title,
            Category = claim.Category,
            ValueType = claim.ValueType,
            Scope = claim.Scope,
            Comparator = claim.Comparator,
            Threshold = claim.Threshold,
            InputHint = claim.InputHint,
            StandardRefs = claim.StandardRefs,
            StudentId = studentId,
            StudentName = studentName,
            Status = observation?.Status,
            Value = observation?.Value,

            // Ba field giá trị là MỘT giá trị hiện ba cách theo ValueType — đúng một trong ba có
            // giá trị. Server vẫn lưu một số duy nhất, nên một lần đổi thang mã hoá không thành
            // breaking change của API.
            Level = claim.ValueType == ClaimValueTypes.Level
                ? ClaimValueCoding.DecodeLevel(observation?.Value)
                : null,
            YesNo = claim.ValueType == ClaimValueTypes.YesNo && observation?.Value is { } yesNo
                ? yesNo == ClaimValueCoding.Yes
                : null,
            Number = claim.ValueType == ClaimValueTypes.Number ? observation?.Value : null,
            Note = observation?.Note,
            EvidenceRefs = observation?.EvidenceRefs,
            RecordedAt = observation?.RecordedAt,
            RecordedByUserId = observation?.RecordedByUserId,
            ConfirmedAt = observation?.ConfirmedAt,
            InitialValue = includeInitialValue ? observation?.InitialValue : null,

            // 0 khi ô còn trống: client gửi lại qua If-Match khi sửa, và 0 nói rõ "chưa có gì ở
            // đây" mà không cần một field thứ hai.
            RowVersion = observation?.RowVersion ?? 0,
        };
    }

    /// <summary>
    /// Giá trị mà người ghi gửi lên, đã giải mã sang thang chung và đã kiểm theo kiểu nhận định.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Ở đây chứ không ở validator vì phép kiểm cần biết <c>ValueType</c> của nhận định — thứ chỉ
    /// đọc được từ database. Validator chỉ kiểm hình dạng đầu vào (CLAUDE.md §2.1).
    /// </para>
    /// <para>
    /// <c>Unavailable</c> trả <c>null</c>: BR-34 nói rõ một nguồn không có số liệu là
    /// <i>"thiếu bằng chứng"</i>, không phải một giá trị. Lưu <c>0</c> cho nó sẽ làm TRI-2 so sánh
    /// một con số không ai đo được.
    /// </para>
    /// </remarks>
    public static decimal? DecodeValue(ManualClaim claim, ManualJudgmentInput input)
    {
        if (input.Unavailable) return null;

        var value = claim.ValueType switch
        {
            ClaimValueTypes.Level => ClaimValueCoding.EncodeLevel(input.Level),
            ClaimValueTypes.YesNo => input.YesNo is { } yesNo
                ? ClaimValueCoding.EncodeYesNo(yesNo)
                : null,
            ClaimValueTypes.Number => input.Number,
            _ => null,
        };

        if (value is null || !ClaimValueCoding.IsAcceptable(claim.ValueType, value.Value))
        {
            throw ObservationErrors.ClaimValueInvalid(claim.Code, claim.ValueType);
        }

        return value;
    }
}

/// <summary>
/// Một nhận định GHI TAY của một trụ: phần định nghĩa mà người ghi cần thấy.
/// </summary>
/// <param name="ClaimDefinitionId">Khoá của nhận định.</param>
/// <param name="Code">Mã, ví dụ <c>C4</c>.</param>
/// <param name="Title">Nội dung nhận định.</param>
/// <param name="Category"><c>Condition</c> hoặc <c>Criterion</c>.</param>
/// <param name="ValueType"><c>Level</c> · <c>YesNo</c> · <c>Number</c>.</param>
/// <param name="Scope"><c>Team</c> · <c>Individual</c>.</param>
/// <param name="Comparator">Toán tử so với ngưỡng; <c>null</c> với nhận định mức.</param>
/// <param name="Threshold">Ngưỡng của nhận định.</param>
/// <param name="InputHint">Người ghi nên nhìn vào đâu — chép từ nguồn của trụ.</param>
/// <param name="SortOrder">Thứ tự hiện trên biểu mẫu.</param>
/// <param name="StandardRefs">Tiêu chuẩn mà nhận định neo vào (FR-FWK-03).</param>
public sealed record ManualClaim(
    int ClaimDefinitionId,
    string Code,
    string Title,
    string Category,
    string ValueType,
    string Scope,
    string? Comparator,
    decimal? Threshold,
    string? InputHint,
    int SortOrder,
    IReadOnlyList<ClaimStandardRefDto> StandardRefs);

/// <summary>Một sinh viên trong phạm vi ghi nhận của một nhóm.</summary>
/// <param name="StudentId"><c>Students.UserId</c>.</param>
/// <param name="FullName">Họ tên.</param>
/// <param name="StudentCode">Mã sinh viên.</param>
public sealed record ObservationStudent(int StudentId, string FullName, string? StudentCode);
