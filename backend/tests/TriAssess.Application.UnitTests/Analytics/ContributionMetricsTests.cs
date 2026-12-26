using TriAssess.Domain.Analytics;

namespace TriAssess.Application.UnitTests.Analytics;

/// <summary>
/// FR-ANL-03 · Sáu phép tính của Analytics Engine, kiểm ở tầng Domain.
/// </summary>
/// <remarks>
/// <para>
/// Test thẳng vào hàm thuần, không qua handler, vì FR-ANL-03 mở đầu bằng một ràng buộc thiết kế:
/// <i>"Analytics Engine là tất định và không dùng AI, nhờ vậy nó đứng được như bằng chứng trước
/// hội đồng"</i>. Tính tất định chỉ chứng minh được ở mức hàm.
/// </para>
/// <para>
/// Hai nhóm test quan trọng nhất ở đây là <b>loại commit merge</b> (FR-ANL-03 nói tường minh) và
/// <b>phân biệt <c>null</c> với <c>0</c></b> (BR-34) — cả hai đều là chỗ mà một hiện thực "trông
/// như đúng" sẽ cho hội đồng một con số sai mà không ai phát hiện.
/// </para>
/// </remarks>
public sealed class ContributionMetricsTests
{
    private static readonly DateTime Week1 = new(2026, 9, 7, 9, 0, 0, DateTimeKind.Utc);

    private const int Alice = 101;
    private const int Bob = 102;
    private const int Carol = 103;

    private static CommitFact Commit(
        string sha,
        int? studentId,
        DateTime at,
        params string[] paths) =>
        new(sha, studentId, at, IsMerge: false, paths);

    private static CommitFact Merge(string sha, int? studentId, DateTime at) =>
        new(sha, studentId, at, IsMerge: true, []);

    // ── commit_share ─────────────────────────────────────────────────────────────

    [Fact]
    public void Ti_le_commit_tinh_tren_tong_commit_khong_merge()
    {
        var commits = new[]
        {
            Commit("a1", Alice, Week1),
            Commit("a2", Alice, Week1),
            Commit("b1", Bob, Week1),
            Commit("b2", Bob, Week1),
        };

        var share = ContributionMetrics.CommitSharePercent(commits, [Alice, Bob]);

        share[Alice].Should().Be(50m);
        share[Bob].Should().Be(50m);
    }

    [Fact]
    public void Commit_merge_bi_loai_khoi_ca_tu_so_va_mau_so()
    {
        // FR-ANL-03: "Merge commits are excluded." Không loại thì người merge nhiều nhất trông
        // như người đóng góp nhiều nhất, trong khi merge không mang thay đổi của riêng ai.
        var commits = new[]
        {
            Commit("a1", Alice, Week1),
            Merge("m1", Bob, Week1),
            Merge("m2", Bob, Week1),
            Merge("m3", Bob, Week1),
        };

        var share = ContributionMetrics.CommitSharePercent(commits, [Alice, Bob]);

        share[Alice].Should().Be(100m);
        share[Bob].Should().Be(0m);
    }

    [Fact]
    public void Thanh_vien_khong_co_commit_nao_van_co_dong_voi_gia_tri_0()
    {
        // 0% là số đo THẬT và là số đo quan trọng nhất của nhận định C4: một người khai 25% mà
        // commit 0% chính là chênh lệch mà C4 tồn tại để phát hiện.
        var share = ContributionMetrics.CommitSharePercent(
            [Commit("a1", Alice, Week1)], [Alice, Bob]);

        share[Bob].Should().Be(0m);
    }

    [Fact]
    public void Commit_khong_ghep_duoc_voi_ai_van_nam_trong_mau_so()
    {
        // Người ngoài nhóm đẩy code lên là việc hội đồng phải thấy. Loại commit đó khỏi mẫu số sẽ
        // làm tổng tỉ lệ của nhóm bằng 100 và che mất chuyện đó.
        var commits = new[]
        {
            Commit("a1", Alice, Week1),
            Commit("x1", null, Week1),
        };

        var share = ContributionMetrics.CommitSharePercent(commits, [Alice]);

        share[Alice].Should().Be(50m);
    }

    [Fact]
    public void Nhom_chua_co_commit_khong_merge_nao_thi_khong_co_ti_le_nao()
    {
        ContributionMetrics.CommitSharePercent([Merge("m1", Alice, Week1)], [Alice])
            .Should().BeEmpty();
    }

    // ── owned_path_commit_share ──────────────────────────────────────────────────

    [Fact]
    public void Ti_le_theo_duong_dan_tinh_tren_commit_cham_vao_vung_da_khai()
    {
        // Alice khai phụ trách backend. Trong 4 commit chạm backend, 3 là của Alice → 75%.
        var commits = new[]
        {
            Commit("a1", Alice, Week1, "backend/src/A.cs"),
            Commit("a2", Alice, Week1, "backend/src/B.cs"),
            Commit("a3", Alice, Week1, "backend/src/C.cs"),
            Commit("b1", Bob, Week1, "backend/src/D.cs"),
            Commit("b2", Bob, Week1, "frontend/src/E.tsx"),
        };

        var owned = ContributionMetrics.OwnedPathCommitSharePercent(
            commits,
            new Dictionary<int, IReadOnlyList<string>> { [Alice] = ["backend/**"] });

        owned[Alice].Should().Be(75m);
    }

    [Fact]
    public void Khong_khai_duong_dan_nao_thi_khong_co_dong_nao_chu_khong_phai_0()
    {
        // "Chưa khai" và "khai mà không làm" là hai việc khác nhau, và BR-34 đòi phân biệt: một
        // dòng 0% sẽ làm nhận định A1 trượt vì một ô bỏ trống.
        var owned = ContributionMetrics.OwnedPathCommitSharePercent(
            [Commit("a1", Alice, Week1, "backend/src/A.cs")],
            new Dictionary<int, IReadOnlyList<string>> { [Alice] = [] });

        owned.Should().NotContainKey(Alice);
    }

    [Fact]
    public void Khai_duong_dan_ma_khong_commit_nao_cham_vao_thi_khong_co_dong_nao()
    {
        var owned = ContributionMetrics.OwnedPathCommitSharePercent(
            [Commit("b1", Bob, Week1, "frontend/x.tsx")],
            new Dictionary<int, IReadOnlyList<string>> { [Alice] = ["backend/**"] });

        owned.Should().NotContainKey(Alice);
    }

    [Fact]
    public void Vung_da_khai_ma_toan_nguoi_khac_commit_cho_ti_le_0()
    {
        // ĐÂY là tình huống mà nhận định A1 tồn tại để phát hiện: Alice nhận phụ trách backend
        // nhưng toàn bộ backend do Bob viết. 0% ở đây là một số đo thật, khác hẳn "chưa khai".
        var owned = ContributionMetrics.OwnedPathCommitSharePercent(
            [Commit("b1", Bob, Week1, "backend/src/A.cs")],
            new Dictionary<int, IReadOnlyList<string>> { [Alice] = ["backend/**"] });

        owned[Alice].Should().Be(0m);
    }

    // ── commit_week_concentration ────────────────────────────────────────────────

    [Fact]
    public void Muc_don_cuoi_ky_tinh_tren_cua_so_ba_tuan_truoc_moc_chup()
    {
        var asOf = Week1.AddDays(70);

        var commits = new[]
        {
            Commit("old1", Alice, Week1),
            Commit("old2", Alice, Week1.AddDays(7)),
            Commit("late1", Alice, asOf.AddDays(-5)),
            Commit("late2", Alice, asOf.AddDays(-1)),
        };

        ContributionMetrics.WeekConcentrationPercent(commits, asOf).Should().Be(50m);
    }

    [Fact]
    public void Nhom_chua_co_commit_thi_muc_don_cuoi_ky_la_null_chu_khong_phai_0()
    {
        ContributionMetrics.WeekConcentrationPercent([], Week1).Should().BeNull();
    }

    // ── active_weeks ─────────────────────────────────────────────────────────────

    [Fact]
    public void So_tuan_co_commit_dem_tuan_ISO_khac_nhau_khong_dem_so_commit()
    {
        var commits = new[]
        {
            Commit("a1", Alice, Week1),
            Commit("a2", Alice, Week1.AddHours(3)),
            Commit("a3", Alice, Week1.AddDays(7)),
            Commit("a4", Alice, Week1.AddDays(21)),
        };

        ContributionMetrics.ActiveWeeks(commits).Should().Be(3m);
    }

    [Fact]
    public void Tuan_cua_hai_nam_khac_nhau_khong_bi_dem_gop()
    {
        // Tuần 1 của 2026 và tuần 1 của 2027 là hai tuần khác nhau. Đếm chỉ theo số tuần sẽ gộp
        // chúng, và một kỳ bắc qua Tết dương lịch sẽ báo thiếu tuần hoạt động.
        var commits = new[]
        {
            Commit("a1", Alice, new DateTime(2026, 1, 5, 9, 0, 0, DateTimeKind.Utc)),
            Commit("a2", Alice, new DateTime(2027, 1, 5, 9, 0, 0, DateTimeKind.Utc)),
        };

        ContributionMetrics.ActiveWeeks(commits).Should().Be(2m);
    }

    // ── pr_review_ratio ──────────────────────────────────────────────────────────

    [Fact]
    public void Ti_le_pull_request_co_review_tinh_tren_tong_pull_request()
    {
        ContributionMetrics.PullRequestReviewRatioPercent(4, 3).Should().Be(75m);
    }

    [Fact]
    public void Nhom_khong_dung_pull_request_thi_ti_le_la_null_chu_khong_phai_0()
    {
        // BR-34 · "không dùng pull request" và "dùng mà không ai review" dẫn tới hai câu hỏi khác
        // nhau của hội đồng, nên hai trạng thái phải khác nhau trong dữ liệu.
        ContributionMetrics.PullRequestReviewRatioPercent(0, 0).Should().BeNull();
        ContributionMetrics.PullRequestReviewRatioPercent(3, 0).Should().Be(0m);
    }

    // ── timeline ─────────────────────────────────────────────────────────────────

    [Fact]
    public void Timeline_theo_tuan_sap_theo_thu_tu_thoi_gian_va_bo_commit_merge()
    {
        var commits = new[]
        {
            Commit("a1", Alice, Week1.AddDays(7)),
            Commit("a2", Alice, Week1),
            Commit("a3", Alice, Week1),
            Merge("m1", Alice, Week1),
        };

        var weeks = ContributionMetrics.WeeklyCommitCounts(commits);

        weeks.Should().HaveCount(2);
        weeks[0].CommitCount.Should().Be(2);
        weeks[1].CommitCount.Should().Be(1);
    }

    [Fact]
    public void Timeline_ghi_thu_hai_dau_tuan_dung_nam_khi_ky_bac_qua_tet_duong_lich()
    {
        // 03/01/2027 vẫn thuộc tuần 53 của 2026: lấy năm dương lịch của commit là ghi sai ngày.
        var commits = new[]
        {
            Commit("a1", Alice, new DateTime(2026, 12, 31, 9, 0, 0, DateTimeKind.Utc)),
            Commit("a2", Alice, new DateTime(2027, 1, 3, 9, 0, 0, DateTimeKind.Utc)),
            Commit("a3", Alice, new DateTime(2027, 1, 4, 9, 0, 0, DateTimeKind.Utc)),
        };

        ContributionMetrics.WeeklyCommitCounts(commits).Should().Equal(
            (53, new DateOnly(2026, 12, 28), 2),
            (1, new DateOnly(2027, 1, 4), 1));

        ContributionMetrics.WeeklyCommitCountsByStudent(commits).Should().Equal(
            (Alice, 53, new DateOnly(2026, 12, 28), 2),
            (Alice, 1, new DateOnly(2027, 1, 4), 1));
    }

    [Fact]
    public void Timeline_theo_sinh_vien_bo_commit_khong_ghep_duoc()
    {
        // Dòng của một người không xác định không vẽ được lên biểu đồ "theo từng sinh viên", nên
        // nó bị bỏ ở đây — nhưng vẫn nằm trong mẫu số của commit_share (test ở trên).
        var commits = new[]
        {
            Commit("a1", Alice, Week1),
            Commit("c1", Carol, Week1),
            Commit("x1", null, Week1),
        };

        var rows = ContributionMetrics.WeeklyCommitCountsByStudent(commits);

        rows.Should().HaveCount(2);
        rows.Should().OnlyContain(r => r.StudentId == Alice || r.StudentId == Carol);
    }

    [Fact]
    public void Phan_tram_duoc_lam_tron_den_bon_chu_so_thap_phan()
    {
        // Đúng bằng độ chính xác của cột decimal(18,4): làm tròn ở Domain để con số trong response
        // và con số đã lưu không bao giờ lệch nhau.
        var commits = new[]
        {
            Commit("a1", Alice, Week1),
            Commit("b1", Bob, Week1),
            Commit("c1", Carol, Week1),
        };

        var share = ContributionMetrics.CommitSharePercent(commits, [Alice, Bob, Carol]);

        share[Alice].Should().Be(33.3333m);
    }
}
