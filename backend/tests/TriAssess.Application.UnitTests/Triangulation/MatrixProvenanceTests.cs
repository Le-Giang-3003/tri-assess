using TriAssess.Application.Common.Errors;
using TriAssess.Application.Triangulation.Common;
using TriAssess.Application.Triangulation.Queries;
using TriAssess.Domain.Ai;
using TriAssess.Domain.Analytics;
using TriAssess.Domain.Framework;
using TriAssess.Domain.Identity;
using TriAssess.Domain.Observations;
using TriAssess.Domain.Triangulation;

namespace TriAssess.Application.UnitTests.Triangulation;

/// <summary>NFR-14 · Từ một ô của ma trận truy được người ghi, lý do AI, phép đo và commit.</summary>
public sealed class MatrixProvenanceTests
{
    private const string Commit = "0123456789abcdef0123456789abcdef01234567";

    /// <summary>Một nhận định có trụ Internal do GVHD ghi và trụ Industry do AI cùng snapshot sinh ra.</summary>
    private static TriangulationFixture Arrange(bool judgmentLocked = true)
    {
        var f = new TriangulationFixture();
        f.WithSession(judgmentLocked);
        var submission = f.WithSealedSubmission();

        var claim = f.Db.AddClaim(f.Framework.Id, "TC9", sources: ClaimSourcePillars.Internal);
        f.Db.AddDerivedSource(claim.Id, checkKey: FrameworkCheckKeys.MetricCommitShare);

        var run = new AiAssessmentRun
        {
            SubmissionId = submission.Id,
            Model = "test-model",
            PromptVersion = AiRunDefaults.CurrentPromptVersion,
            Status = AiRunStatuses.Succeeded,
            TriggeredByUserId = f.Supervisor.UserId,
            StartedAt = f.Clock.UtcNow,
            CompletedAt = f.Clock.UtcNow,
            CreatedAt = f.Clock.UtcNow,
            UpdatedAt = f.Clock.UtcNow,
        };
        f.Db.Context.AiAssessmentRuns.Add(run);

        var repository = f.Db.AddTeamRepository(f.Team.Id, f.Leader.UserId);
        var snapshot = new AnalyticsSnapshot
        {
            RepositoryId = repository.Id,
            SubmissionId = submission.Id,
            CommitSha = Commit,
            Status = AnalyticsSnapshotStatuses.Succeeded,
            CollectedAt = f.Clock.UtcNow,
        };
        f.Db.Context.AnalyticsSnapshots.Add(snapshot);
        f.Db.Context.SaveChanges();

        f.Db.Context.AiClaimResults.Add(new AiClaimResult
        {
            RunId = run.Id,
            ClaimDefinitionId = claim.Id,
            Rationale = "Không thấy lớp kiểm thử.",
            EvidenceLocations = """["tests/","SDD 3.2"]""",
        });

        f.Db.Context.ClaimObservations.AddRange(
            Observation(f, claim.Id, ClaimSourcePillars.Internal, ClaimSourceOrigins.Manual, o =>
                o.RecordedByUserId = f.Supervisor.UserId),
            Observation(f, claim.Id, ClaimSourcePillars.Industry, ClaimSourceOrigins.Derived, o =>
            {
                o.AiRunId = run.Id;
                o.SnapshotId = snapshot.Id;
            }));
        f.Db.Context.SaveChanges();

        return f;
    }

    private static ClaimObservation Observation(
        TriangulationFixture f, int claimId, string source, string origin, Action<ClaimObservation> configure)
    {
        var observation = new ClaimObservation
        {
            TeamId = f.Team.Id,
            RoundId = f.Round.Id,
            ClaimDefinitionId = claimId,
            Source = source,
            Origin = origin,
            Value = ClaimValueCoding.LevelFail,
            RecordedAt = f.Clock.UtcNow,
        };
        configure(observation);

        return observation;
    }

    private static async Task<IReadOnlyList<TriangulationCellDto>> CellsAsync(TriangulationFixture f)
    {
        var matrix = await f.GetMatrix().Handle(
            new GetTriangulationMatrixQuery(f.Session!.Id), CancellationToken.None);

        return Assert.Single(matrix.Rows, r => r.ClaimCode == "TC9").Cells;
    }

    [Fact]
    public async Task GVHD_thay_nguoi_ghi_ly_do_AI_phep_do_va_commit()
    {
        using var f = Arrange();
        f.AsSupervisor();

        var cells = await CellsAsync(f);
        var supervisorName = f.Db.Context.Users.Single(u => u.Id == f.Supervisor.UserId).FullName;

        Assert.Equal(
            supervisorName,
            cells.Single(c => c.Source == ClaimSourcePillars.Internal).Provenance!.RecordedByName);

        var industry = cells.Single(c => c.Source == ClaimSourcePillars.Industry).Provenance!;
        Assert.Null(industry.RecordedByName);
        Assert.Equal(FrameworkCheckKeys.MetricCommitShare, industry.CheckKey);
        Assert.Equal("Không thấy lớp kiểm thử.", industry.AiRationale);
        Assert.Equal(["tests/", "SDD 3.2"], industry.AiEvidenceLocations);
        Assert.Equal(Commit, industry.CommitSha);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task BR_31_o_Industry_bi_che_thi_khong_lo_nguon_goc(bool alsoProgramManager)
    {
        using var f = Arrange(judgmentLocked: false);
        f.AsReviewer();
        if (alsoProgramManager) f.CurrentUser.Roles = [RoleNames.ProgramManager, RoleNames.Lecturer];

        var industry = (await CellsAsync(f)).Single(c => c.Source == ClaimSourcePillars.Industry);

        Assert.True(industry.Masked);
        Assert.Null(industry.Provenance);
    }

    /// <summary>
    /// SCR-35 · Nhận định đang có một nguồn duy nhất là Internal, nên giá trị cuối và phán định của
    /// nó nói lại đúng lời chấm của GVHD — che mỗi ô Internal là chưa đủ.
    /// </summary>
    [Theory]
    [InlineData("pm", true)]
    [InlineData("pm-gvhd", false)]
    [InlineData("pm-hoi-dong", false)]
    [InlineData("gvhd", false)]
    [InlineData("admin", false)]
    public async Task Tru_Internal_chi_bi_che_voi_PM_khong_phu_trach_nhom(string caller, bool masked)
    {
        using var f = Arrange();
        var claimId = f.Db.Context.ClaimDefinitions.Single(c => c.Code == "TC9").Id;
        f.Db.Context.ClaimResults.Add(new ClaimResult
        {
            TeamId = f.Team.Id,
            RoundId = f.Round.Id,
            ClaimDefinitionId = claimId,
            Status = ClaimResultStatuses.SingleSource,
            SourceCount = 1,
            Spread = 0m,
            FinalValue = ClaimValueCoding.LevelFail,
            FinalValueSource = ClaimSourcePillars.Internal,
            Verdict = ClaimVerdicts.NotMet,
            AlgorithmVersion = TriangulationAlgorithm.Version,
            ComputedAt = f.Clock.UtcNow,
        });
        f.Db.Context.SaveChanges();

        switch (caller)
        {
            case "pm":
                f.AsProgramManager();
                break;
            case "pm-gvhd":
                f.AsSupervisor().CurrentUser.Roles = [RoleNames.ProgramManager, RoleNames.Lecturer];
                break;
            case "pm-hoi-dong":
                f.AsReviewer().CurrentUser.Roles = [RoleNames.ProgramManager, RoleNames.Lecturer];
                break;
            case "gvhd":
                f.AsSupervisor();
                break;
            default:
                f.AsProgramManager().CurrentUser.Roles = [RoleNames.Admin];
                break;
        }

        var matrix = await f.GetMatrix().Handle(new GetTriangulationMatrixQuery(f.Session!.Id), default);
        var row = Assert.Single(matrix.Rows, r => r.ClaimCode == "TC9");
        var cell = row.Cells.Single(c => c.Source == ClaimSourcePillars.Internal);
        var listed = Assert.Single(await new GetClaimResultsQueryHandler(f.Db.Context, f.Access())
            .Handle(new GetClaimResultsQuery(f.Session.Id, null), default));

        Assert.Equal(masked, matrix.InternalMasked);
        Assert.Equal(masked, cell.Masked);
        Assert.Equal(masked, cell.Value is null);
        Assert.Equal(masked, cell.Provenance is null);

        foreach (var result in new[] { row.Result!, listed })
        {
            Assert.Equal(masked, result.FinalValue is null);
            Assert.Equal(masked, result.Verdict is null);
            Assert.Equal(masked, result.Spread is null);
            Assert.Equal(ClaimResultStatuses.SingleSource, result.Status);
        }

        // Hai trụ còn lại của ma trận PM vẫn đọc được (FR-TRI-03).
        Assert.False(row.Cells.Single(c => c.Source == ClaimSourcePillars.Industry).Masked);
    }

    /// <summary>Lớp 2 tự chặn: tài khoản mang thêm role khác qua được lớp role của controller.</summary>
    [Fact]
    public async Task BR_23_sinh_vien_khong_doc_duoc_ma_tran_va_ket_qua_nhan_dinh()
    {
        using var f = Arrange();
        f.AsLeader().CurrentUser.Roles = [RoleNames.Student, RoleNames.Lecturer];

        var matrix = await Assert.ThrowsAsync<ForbiddenException>(() => CellsAsync(f));
        var results = await Assert.ThrowsAsync<ForbiddenException>(() =>
            new GetClaimResultsQueryHandler(f.Db.Context, f.Access())
                .Handle(new GetClaimResultsQuery(f.Session!.Id, null), default));

        Assert.Equal(ErrorCodes.ForbiddenAssignment, matrix.Code);
        Assert.Equal(ErrorCodes.ForbiddenAssignment, results.Code);
    }
}
