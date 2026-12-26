using TriAssess.Application.Triangulation.Common;
using TriAssess.Application.Triangulation.Queries;
using TriAssess.Domain.Ai;
using TriAssess.Domain.Analytics;
using TriAssess.Domain.Framework;
using TriAssess.Domain.Observations;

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

    [Fact]
    public async Task BR_31_o_Industry_bi_che_thi_khong_lo_nguon_goc()
    {
        using var f = Arrange(judgmentLocked: false);
        f.AsReviewer();

        var industry = (await CellsAsync(f)).Single(c => c.Source == ClaimSourcePillars.Industry);

        Assert.True(industry.Masked);
        Assert.Null(industry.Provenance);
    }

    [Fact]
    public async Task BR_23_sinh_vien_khong_nhan_nguon_goc_cua_o_nao()
    {
        using var f = Arrange();
        f.AsLeader();

        Assert.All(await CellsAsync(f), c => Assert.Null(c.Provenance));
    }
}
