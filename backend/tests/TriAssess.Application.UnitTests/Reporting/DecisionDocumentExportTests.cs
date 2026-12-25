using ClosedXML.Excel;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Validation;
using TriAssess.Application.Academic.Common;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Common.Errors;
using TriAssess.Application.Triangulation.Common;
using TriAssess.Application.Triangulation.Queries;
using TriAssess.Domain.Academic;
using TriAssess.Domain.Triangulation;
using TriAssess.Infrastructure.Reports;
using Xunit;

namespace TriAssess.Application.UnitTests.Reporting;

/// <summary>FR-TRI-09, FR-TRI-13 · Tệp biên bản và tệp phiếu điểm của một quyết định.</summary>
public sealed class DecisionDocumentExportTests : IDisposable
{
    private readonly ReportingFixture _f = new(OutcomeModes.ScoreMatrix);

    private TriangulationAccess Access() =>
        new(_f.Db.Context, _f.CurrentUser, new AssignmentGuard(_f.Db.Context));

    private Task<ExportedFile> MinutesFileAsync(int decisionId) =>
        new ExportDecisionDocumentQueryHandler(
                new DecisionDocumentReader(_f.Db.Context, Access()), new DecisionDocumentExporter())
            .Handle(new ExportDecisionDocumentQuery(decisionId), default);

    private Task<ExportedFile> ScoreFileAsync(int decisionId) =>
        new ExportScoreSheetQueryHandler(
                _f.Db.Context, new ScoreSheetReader(_f.Db.Context, Access()), new DecisionDocumentExporter())
            .Handle(new ExportScoreSheetQuery(decisionId), default);

    private Task<ExportedFile> AsLeader(Func<Task<ExportedFile>> download)
    {
        _f.AsLeader();
        return download();
    }

    [Fact]
    public async Task Bien_ban_la_tep_Word_hop_le_co_noi_dung_va_bang_yeu_cau_sua()
    {
        var decision = _f.WithDecision(
            finalOutcome: MilestoneOutcomes.PassWithRevisions, revisionDueAt: new DateTime(2026, 12, 1, 17, 0, 0, DateTimeKind.Utc));

        // Ký tự điều khiển \u0001 hay dính theo khi dán từ PDF, và XML cấm nó.
        decision.Minutes = "Dòng một\r\nDòng\u0001 hai & <ba>";
        _f.Db.Context.SaveChanges();
        var item = _f.WithActionItem(decision);

        var file = await AsLeader(() => MinutesFileAsync(decision.Id));

        Assert.EndsWith(".docx", file.FileName);

        using var word = WordprocessingDocument.Open(new MemoryStream(file.Content), isEditable: false);
        Assert.Empty(new OpenXmlValidator().Validate(word));

        var text = word.MainDocumentPart!.Document!.Body!.InnerText;
        Assert.Contains("Dòng một", text);
        Assert.Contains("Dòng hai & <ba>", text);
        Assert.Contains("Đạt, phải sửa", text);
        Assert.Contains(item.Code, text);

        // 17:00 UTC là 00:00 hôm sau ở Việt Nam: in giờ UTC là lệch nguyên một ngày của hạn sửa.
        Assert.Contains("00:00 02/12/2026", text);
    }

    [Fact]
    public async Task Sinh_vien_khong_tai_duoc_bien_ban_chua_cong_bo()
    {
        var decision = _f.WithDecision(status: DecisionStatuses.Approved);

        await Assert.ThrowsAsync<NotFoundException>(
            () => AsLeader(() => MinutesFileAsync(decision.Id)));
    }

    [Fact]
    public async Task Phieu_diem_cua_sinh_vien_chi_co_dong_cua_chinh_ho()
    {
        var decision = WithScores();

        var file = await AsLeader(() => ScoreFileAsync(decision.Id));
        var cells = Cells(file);

        Assert.Contains("SC-01 (100%)", cells);
        Assert.Contains("7.5", cells);
        Assert.DoesNotContain(cells, c => c.StartsWith('4'));
    }

    [Fact]
    public async Task Program_Manager_tai_phieu_diem_thay_ca_nhom()
    {
        var decision = WithScores();

        _f.AsProgramManager();
        var cells = Cells(await ScoreFileAsync(decision.Id));

        Assert.Contains("7.5", cells);
        Assert.Contains("4", cells);
    }

    [Fact]
    public async Task Sinh_vien_nhom_khac_khong_tai_duoc_phieu_diem()
    {
        var decision = WithScores();
        _f.AsOtherLeader();

        await Assert.ThrowsAnyAsync<AppException>(() => ScoreFileAsync(decision.Id));
    }

    private MilestoneDecision WithScores()
    {
        var decision = _f.WithDecision();
        var component = _f.Db.AddScoreComponent(_f.Framework.Id, "SC-01", weightPercent: 100m);

        foreach (var (studentId, score) in new[] { (_f.Leader.UserId, 7.5m), (_f.Member.UserId, 4m) })
        {
            _f.WithStudentOutcome(decision, studentId, totalScore: score);
            _f.Db.Context.DefenseScoreAggregates.Add(new DefenseScoreAggregate
            {
                DecisionId = decision.Id,
                StudentId = studentId,
                ScoreComponentId = component.Id,
                AverageScore = score,
                MinScore = score,
                MaxScore = score,
                ScorerCount = 1,
            });
        }

        _f.Db.Context.SaveChanges();

        return decision;
    }

    private static List<string> Cells(ExportedFile file)
    {
        using var workbook = new XLWorkbook(new MemoryStream(file.Content));

        // Chỉ vùng điểm (từ hàng tiêu đề cột trở xuống); phần đầu tệp có ngưỡng và giờ công bố.
        return workbook.Worksheet(1).CellsUsed(c => c.Address.RowNumber >= 6 && c.Address.ColumnNumber >= 3)
            .Select(c => c.Value.ToString(System.Globalization.CultureInfo.InvariantCulture))
            .ToList();
    }

    public void Dispose() => _f.Dispose();
}
