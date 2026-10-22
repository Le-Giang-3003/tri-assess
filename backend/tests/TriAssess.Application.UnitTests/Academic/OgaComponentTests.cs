using Microsoft.EntityFrameworkCore;
using TriAssess.Application.Academic.Commands;
using TriAssess.Application.Academic.Queries;
using TriAssess.Application.Common.Errors;
using TriAssess.Application.UnitTests.TestKit;
using TriAssess.Domain.Observations;

namespace TriAssess.Application.UnitTests.Academic;

/// <summary>
/// FR-ACD-07 · Cấu hình các phần OGA của một kỳ, và BR-36 (cách tính OGA).
/// </summary>
/// <remarks>
/// Hai tiêu chí chấp nhận của FR-ACD-07 được kiểm ở đây: <b>tổng trọng số = 100</b>, và
/// <b>khoá lại khi kỳ đã có điểm OGA đầu tiên</b>. Luật thứ hai quan trọng hơn vẻ ngoài của nó:
/// đổi trọng số sau khi đã chấm sẽ làm OGA của những sinh viên có điểm đổi ngược lại mà không ai
/// chạm vào điểm của họ.
/// </remarks>
public sealed class OgaComponentTests : IDisposable
{
    private readonly TestDatabase _db = new();

    private ReplaceOgaComponentsCommandHandler Replace() => new(_db.Context);
    private GetOgaComponentsQueryHandler Get() => new(_db.Context);

    private static IReadOnlyList<OgaComponentInput> SyllabusInputs() =>
        OgaSyllabus.Seed
            .Select(s => new OgaComponentInput(s.ReportNo, s.Name, s.WeightPercent, null))
            .ToList();

    [Fact]
    public async Task Tong_trong_so_khac_100_thi_bi_OGA_WEIGHT_SUM_INVALID()
    {
        var term = _db.AddTerm();
        _db.AddOgaComponents(term.Id);

        var inputs = SyllabusInputs().ToList();
        inputs[0] = inputs[0] with { WeightPercent = 10m };   // 4 → 10, tổng thành 106

        var act = () => Replace().Handle(new ReplaceOgaComponentsCommand(term.Id, inputs), default);

        var error = await act.Should().ThrowAsync<BusinessRuleException>();
        error.Which.Code.Should().Be(ErrorCodes.OgaWeightSumInvalid);
        error.Which.Detail.Should().Contain("106", "thông điệp phải nói tổng hiện tại là bao nhiêu");
    }

    [Fact]
    public async Task Doi_trong_so_giu_nguyen_tong_100_thi_duoc_ghi()
    {
        var term = _db.AddTerm();
        _db.AddOgaComponents(term.Id);

        var inputs = SyllabusInputs().ToList();
        inputs[0] = inputs[0] with { WeightPercent = 6m };    // 4 → 6
        inputs[6] = inputs[6] with { WeightPercent = 30m };   // 32 → 30

        var result = await Replace().Handle(new ReplaceOgaComponentsCommand(term.Id, inputs), default);

        result.TotalWeightPercent.Should().Be(100m);
        result.Components.Single(c => c.ReportNo == 1).WeightPercent.Should().Be(6m);
        result.Components.Single(c => c.ReportNo == 7).WeightPercent.Should().Be(30m);
        result.IsLocked.Should().BeFalse();
    }

    [Fact]
    public async Task Ky_da_co_diem_OGA_dau_tien_thi_cau_hinh_bi_khoa_423()
    {
        var term = _db.AddTerm();
        _db.AddOgaComponents(term.Id);

        var student = _db.AddStudent("sv@fpt.edu.vn");
        var lecturer = _db.AddLecturer("gv@fpt.edu.vn");
        var team = _db.AddTeam(term.Id, leaderStudentId: student.UserId, supervisorLecturerId: lecturer.UserId);
        _db.AddOgaScore(team.Id, student.UserId, lecturer.UserId);

        var act = () => Replace().Handle(
            new ReplaceOgaComponentsCommand(term.Id, SyllabusInputs()), default);

        var error = await act.Should().ThrowAsync<LockedException>();
        error.Which.Code.Should().Be(ErrorCodes.OgaComponentsLocked);
        error.Which.StatusCode.Should().Be(423);
    }

    [Fact]
    public async Task Truy_van_bao_isLocked_de_frontend_vo_hieu_hoa_form_truoc()
    {
        var term = _db.AddTerm();
        _db.AddOgaComponents(term.Id);

        var before = await Get().Handle(new GetOgaComponentsQuery(term.Id), default);
        before.IsLocked.Should().BeFalse();
        before.OgaScoreCount.Should().Be(0);

        var student = _db.AddStudent("sv2@fpt.edu.vn");
        var lecturer = _db.AddLecturer("gv2@fpt.edu.vn");
        var team = _db.AddTeam(term.Id, "FA26SE002", student.UserId, lecturer.UserId);
        _db.AddOgaScore(team.Id, student.UserId, lecturer.UserId);

        var after = await Get().Handle(new GetOgaComponentsQuery(term.Id), default);
        after.IsLocked.Should().BeTrue();
        after.OgaScoreCount.Should().Be(1);
    }

    [Fact]
    public async Task Diem_OGA_cua_ky_khac_khong_khoa_cau_hinh_cua_ky_nay()
    {
        var thisTerm = _db.AddTerm("FA26");
        var otherTerm = _db.AddTerm("SP26");
        _db.AddOgaComponents(thisTerm.Id);
        _db.AddOgaComponents(otherTerm.Id);

        var student = _db.AddStudent("sv3@fpt.edu.vn");
        var lecturer = _db.AddLecturer("gv3@fpt.edu.vn");
        var otherTeam = _db.AddTeam(otherTerm.Id, "SP26SE001", student.UserId, lecturer.UserId);
        _db.AddOgaScore(otherTeam.Id, student.UserId, lecturer.UserId);

        var result = await Replace().Handle(
            new ReplaceOgaComponentsCommand(thisTerm.Id, SyllabusInputs()), default);

        result.IsLocked.Should().BeFalse("khoá là theo KỲ, qua Teams.TermId");
    }

    [Fact]
    public async Task Ghi_lai_bo_phan_OGA_thi_gop_theo_reportNo_chu_khong_xoa_roi_them()
    {
        var term = _db.AddTerm();
        _db.AddOgaComponents(term.Id);

        var originalIds = await _db.Context.OgaComponents
            .Where(c => c.TermId == term.Id)
            .OrderBy(c => c.ReportNo)
            .Select(c => c.Id)
            .ToListAsync();

        var inputs = SyllabusInputs().ToList();
        inputs[3] = inputs[3] with { Name = "Software Design (đổi tên)" };

        await Replace().Handle(new ReplaceOgaComponentsCommand(term.Id, inputs), default);

        var idsAfter = await _db.Context.OgaComponents
            .Where(c => c.TermId == term.Id)
            .OrderBy(c => c.ReportNo)
            .Select(c => c.Id)
            .ToListAsync();

        idsAfter.Should().Equal(originalIds, "gộp theo khoá nghiệp vụ nên Id không đổi");
    }

    [Fact]
    public async Task Gui_it_phan_hon_thi_phan_khong_con_trong_request_bi_xoa()
    {
        var term = _db.AddTerm();
        _db.AddOgaComponents(term.Id);

        // Một kỳ chỉ có 2 phần, tổng vẫn 100 — FR-ACD-07 không bắt buộc đúng bảy phần, nó bắt
        // buộc tổng bằng 100 (NFR-21: số phần là dữ liệu của kỳ).
        IReadOnlyList<OgaComponentInput> twoParts =
        [
            new(1, "Giữa kỳ", 40m, null),
            new(2, "Cuối kỳ", 60m, null),
        ];

        var result = await Replace().Handle(new ReplaceOgaComponentsCommand(term.Id, twoParts), default);

        result.Components.Should().HaveCount(2);
        result.TotalWeightPercent.Should().Be(100m);
    }

    [Fact]
    public async Task Ky_khong_ton_tai_thi_NOT_FOUND()
    {
        var act = () => Replace().Handle(
            new ReplaceOgaComponentsCommand(404, SyllabusInputs()), default);

        await act.Should().ThrowAsync<NotFoundException>();
    }

    // ── BR-36 · Cách tính OGA, thuần Domain ─────────────────────────────────────

    [Fact]
    public void OGA_hien_tai_la_trung_binh_co_trong_so_tren_cac_phan_DA_CHAM()
    {
        // Report 1 (trọng số 4) = 9 điểm, Report 3 (trọng số 16) = 7 điểm; các phần khác chưa chấm.
        var average = OgaSyllabus.WeightedAverage([(4m, 9m), (16m, 7m)]);

        average.Should().Be((4m * 9m + 16m * 7m) / 20m);
    }

    [Fact]
    public void Chua_cham_phan_nao_thi_OGA_la_null_chu_khong_phai_0()
    {
        OgaSyllabus.WeightedAverage([]).Should().BeNull(
            "\"chưa có điểm\" và \"điểm 0\" là hai việc khác nhau");
    }

    [Fact]
    public void Bo_seed_cua_syllabus_co_tong_trong_so_bang_dung_100()
    {
        OgaSyllabus.Seed.Sum(s => s.WeightPercent).Should().Be(OgaSyllabus.TotalWeightPercent);
    }

    public void Dispose() => _db.Dispose();
}
