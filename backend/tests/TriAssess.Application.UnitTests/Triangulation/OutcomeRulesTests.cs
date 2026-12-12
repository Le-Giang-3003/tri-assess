using TriAssess.Application.Common.Errors;
using TriAssess.Application.Triangulation.Common;
using TriAssess.Domain.Framework;
using TriAssess.Domain.Triangulation;

namespace TriAssess.Application.UnitTests.Triangulation;

/// <summary>
/// Ba quy tắc kết luận của module TRI: <b>BR-28</b> (hội đồng không nới kết luận), <b>BR-35</b>
/// (kết luận sinh viên không tốt hơn nhóm) và kế hoạch sửa của FR-TRI-06.
/// </summary>
/// <remarks>
/// <para>
/// <b>BR-28 là quy tắc quan trọng nhất của cả hệ thống</b>, và SRS §3.12 nói nguyên văn
/// <i>"enforced by the backend"</i>. Vì vậy nó được test ở đây như một hàm thuần, không chỉ qua
/// endpoint: một phép kiểm chỉ sống ở giao diện là một phép kiểm client bỏ qua được.
/// </para>
/// <para>
/// FR-TRI-05 (<see cref="SuggestedOutcomeCalculator"/>) được test cùng chỗ vì nó sinh ra chính con
/// số mà BR-28 so với.
/// </para>
/// </remarks>
public sealed class OutcomeRulesTests
{
    // ── Thứ tự bốn kết luận ──────────────────────────────────────────────────────

    [Fact]
    public void Bon_ket_luan_duoc_sap_tu_TOT_xuong_XAU()
    {
        // Mọi phép so sánh của BR-28, BR-30 và BR-35 dựa vào đúng thứ tự này. Sắp lại nó là đổi
        // nghĩa của cả ba quy tắc.
        Assert.Equal(
            [
                MilestoneOutcomes.Pass,
                MilestoneOutcomes.PassWithRevisions,
                MilestoneOutcomes.RetakeDefense2,
                MilestoneOutcomes.Redo,
            ],
            MilestoneOutcomes.All);
    }

    [Fact]
    public void Khong_co_muc_tran_duoc_coi_la_TOT_NHAT()
    {
        // null nghĩa là "không nhận định nào hạ kết luận", nên nó phải thua mọi mức trần thật khi
        // tìm mức trần thấp nhất.
        Assert.True(MilestoneOutcomes.Rank(null) < MilestoneOutcomes.Rank(MilestoneOutcomes.Pass));
    }

    [Fact]
    public void Gia_tri_la_bi_coi_la_XAU_NHAT_chu_khong_bi_bo_qua()
    {
        // Một kết luận mà hệ thống không hiểu KHÔNG được âm thầm trở thành Pass.
        Assert.True(MilestoneOutcomes.Rank("KhongTonTai") > MilestoneOutcomes.Rank(MilestoneOutcomes.Redo));
    }

    [Theory]
    [InlineData(MilestoneOutcomes.Pass, MilestoneOutcomes.PassWithRevisions, true)]
    [InlineData(MilestoneOutcomes.PassWithRevisions, MilestoneOutcomes.Pass, false)]
    [InlineData(MilestoneOutcomes.Redo, MilestoneOutcomes.Redo, false)]
    public void IsBetterThan_tra_loi_dung_cho_BR_28_va_BR_35(
        string candidate,
        string reference,
        bool expected) =>
        Assert.Equal(expected, MilestoneOutcomes.IsBetterThan(candidate, reference));

    [Fact]
    public void Worst_lay_ket_luan_XAU_NHAT_va_bo_qua_null()
    {
        Assert.Equal(
            MilestoneOutcomes.RetakeDefense2,
            MilestoneOutcomes.Worst([MilestoneOutcomes.Pass, null, MilestoneOutcomes.RetakeDefense2]));

        Assert.Null(MilestoneOutcomes.Worst([null, null]));
        Assert.Null(MilestoneOutcomes.Worst([]));
    }

    // ── BR-28 · Hội đồng không chọn kết luận tốt hơn gợi ý ──────────────────────

    [Fact]
    public void BR_28_chan_ket_luan_TOT_HON_goi_y()
    {
        var error = Assert.Throws<BusinessRuleException>(() =>
            DecisionWriteGuard.EnsureOutcomeAllowed(
                chosen: MilestoneOutcomes.Pass,
                suggested: MilestoneOutcomes.RetakeDefense2,
                note: "hội đồng thấy nhóm làm tốt",
                reasonClaimCodes: ["TC3"]));

        Assert.Equal(ErrorCodes.OutcomeBetterThanSuggested, error.Code);

        // Thông điệp phải nói đúng nhận định nào đang chặn, để hội đồng biết phải xử lý gì.
        Assert.Contains("TC3", error.Detail);
    }

    [Fact]
    public void BR_28_cho_ket_luan_BANG_goi_y_va_khong_doi_ghi_chu()
    {
        DecisionWriteGuard.EnsureOutcomeAllowed(
            MilestoneOutcomes.RetakeDefense2,
            MilestoneOutcomes.RetakeDefense2,
            note: null,
            reasonClaimCodes: []);
    }

    [Fact]
    public void Ket_luan_XAU_HON_goi_y_duoc_phep_nhung_PHAI_co_ly_do()
    {
        var error = Assert.Throws<BusinessRuleException>(() =>
            DecisionWriteGuard.EnsureOutcomeAllowed(
                chosen: MilestoneOutcomes.Redo,
                suggested: MilestoneOutcomes.PassWithRevisions,
                note: null,
                reasonClaimCodes: []));

        Assert.Equal(ErrorCodes.OutcomeNoteRequired, error.Code);

        // Có lý do thì đi qua: hội đồng thấy những thứ công cụ không thấy.
        DecisionWriteGuard.EnsureOutcomeAllowed(
            MilestoneOutcomes.Redo,
            MilestoneOutcomes.PassWithRevisions,
            note: "bản demo không chạy được trên máy của hội đồng",
            reasonClaimCodes: []);
    }

    [Fact]
    public void Goi_y_null_nghia_la_Pass_nen_moi_ket_luan_thuc_deu_duoc_phep()
    {
        // Không nhận định nào hạ kết luận → gợi ý là Pass. Hội đồng siết được, nới thì không có
        // gì để nới.
        DecisionWriteGuard.EnsureOutcomeAllowed(
            MilestoneOutcomes.PassWithRevisions,
            suggested: null,
            note: "còn thiếu tài liệu kiểm thử",
            reasonClaimCodes: []);

        DecisionWriteGuard.EnsureOutcomeAllowed(
            MilestoneOutcomes.Pass, suggested: null, note: null, reasonClaimCodes: []);
    }

    [Fact]
    public void Chua_chon_ket_luan_thi_khong_kiem_gi()
    {
        // Mốc không ra kết luận (Review 1, Review 2) để trống mọi cột kết luận, và BR-28 không áp.
        DecisionWriteGuard.EnsureOutcomeAllowed(
            chosen: null, suggested: MilestoneOutcomes.Redo, note: null, reasonClaimCodes: []);
    }

    // ── BR-35 · Kết luận sinh viên không tốt hơn kết luận nhóm ──────────────────

    [Fact]
    public void BR_35_chan_ket_luan_sinh_vien_TOT_HON_ket_luan_nhom()
    {
        var error = Assert.Throws<BusinessRuleException>(() =>
            DecisionWriteGuard.EnsureStudentOutcomeAllowed(
                studentId: 42,
                studentOutcome: MilestoneOutcomes.Pass,
                teamOutcome: MilestoneOutcomes.PassWithRevisions));

        Assert.Equal(ErrorCodes.StudentOutcomeBetterThanTeam, error.Code);
    }

    [Fact]
    public void BR_35_cho_ket_luan_sinh_vien_XAU_HON_ket_luan_nhom()
    {
        // Sản phẩm là của cả nhóm, nhưng một thành viên vẫn có thể bị siết riêng.
        DecisionWriteGuard.EnsureStudentOutcomeAllowed(
            42, MilestoneOutcomes.Redo, MilestoneOutcomes.PassWithRevisions);
    }

    // ── FR-TRI-06 · Kế hoạch sửa của PassWithRevisions ──────────────────────────

    [Fact]
    public void PassWithRevisions_phai_co_ca_han_sua_va_muc_bat_buoc()
    {
        var missingBoth = Assert.Throws<BusinessRuleException>(() =>
            DecisionWriteGuard.EnsureRevisionPlan(
                MilestoneOutcomes.PassWithRevisions,
                revisionDueAt: null,
                mandatoryActionItemCount: 0));

        Assert.Equal(ErrorCodes.RevisionPlanRequired, missingBoth.Code);

        var missingItem = Assert.Throws<BusinessRuleException>(() =>
            DecisionWriteGuard.EnsureRevisionPlan(
                MilestoneOutcomes.PassWithRevisions,
                revisionDueAt: new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc),
                mandatoryActionItemCount: 0));

        Assert.Equal(ErrorCodes.RevisionPlanRequired, missingItem.Code);

        // Có cả hai thì đi qua.
        DecisionWriteGuard.EnsureRevisionPlan(
            MilestoneOutcomes.PassWithRevisions,
            new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc),
            mandatoryActionItemCount: 1);
    }

    [Fact]
    public void Ket_luan_khac_KHONG_doi_ke_hoach_sua()
    {
        // Chỉ PassWithRevisions cần hạn và mục bắt buộc: Pass không có gì để sửa, còn Redo và
        // RetakeDefense2 kéo theo một mốc khác chứ không phải một đợt sửa.
        DecisionWriteGuard.EnsureRevisionPlan(MilestoneOutcomes.Pass, null, 0);
        DecisionWriteGuard.EnsureRevisionPlan(MilestoneOutcomes.Redo, null, 0);
        DecisionWriteGuard.EnsureRevisionPlan(null, null, 0);
    }

    // ── FR-TRI-05 · Gợi ý kết luận ───────────────────────────────────────────────

    [Fact]
    public void Goi_y_cua_nhom_la_muc_tran_THAP_NHAT_cua_cac_nhan_dinh_cap_nhom()
    {
        var result = SuggestedOutcomeCalculator.Compute(
            [
                new ClaimCeiling("TC1", ClaimConsequenceScopes.Team, null, CeilingOutcomes.PassWithRevisions),
                new ClaimCeiling("TC3", ClaimConsequenceScopes.Team, null, CeilingOutcomes.RetakeDefense2),
                new ClaimCeiling("TC5", ClaimConsequenceScopes.Team, null, null),
            ],
            studentIds: [10]);

        Assert.Equal(MilestoneOutcomes.RetakeDefense2, result.TeamOutcome);

        // Chỉ nhận định GÂY RA đúng mức đó được liệt kê: một danh sách gồm cả TC1 sẽ làm hội đồng
        // tưởng phải sửa nhiều thứ hơn thực tế.
        Assert.Equal(["TC3"], result.TeamReasonClaimCodes);
    }

    [Fact]
    public void Nhan_dinh_cap_CA_NHAN_nhung_he_qua_cap_NHOM_thi_ha_ket_luan_ca_nhom()
    {
        // A1 và TC9 của khung 1.1 là Individual + Team: chấm từng người, cả nhóm chịu (SRS §5.5.5).
        // Phân nhóm theo Scope thay vì ConsequenceScope ở đây là lỗi dễ gặp nhất của FR-TRI-05.
        var result = SuggestedOutcomeCalculator.Compute(
            [
                new ClaimCeiling("A1", ClaimConsequenceScopes.Team, 10, CeilingOutcomes.Redo),
            ],
            studentIds: [10, 11]);

        Assert.Equal(MilestoneOutcomes.Redo, result.TeamOutcome);

        // Cả hai sinh viên đều chịu, kể cả người không bị chấm thiếu.
        Assert.All(result.Students, s => Assert.Equal(MilestoneOutcomes.Redo, s.Outcome));
    }

    [Fact]
    public void BR_35_ket_luan_sinh_vien_la_cai_XAU_HON_giua_nhom_va_muc_tran_rieng()
    {
        var result = SuggestedOutcomeCalculator.Compute(
            [
                new ClaimCeiling("TC3", ClaimConsequenceScopes.Team, null, CeilingOutcomes.PassWithRevisions),
                new ClaimCeiling("A3", ClaimConsequenceScopes.Student, 11, CeilingOutcomes.Redo),
            ],
            studentIds: [10, 11]);

        var ten = result.Students.Single(s => s.StudentId == 10);
        var eleven = result.Students.Single(s => s.StudentId == 11);

        // Sinh viên 10 không có mức trần riêng → theo nhóm.
        Assert.Equal(MilestoneOutcomes.PassWithRevisions, ten.Outcome);
        Assert.Equal(["TC3"], ten.ReasonClaimCodes);

        // Sinh viên 11 có mức trần riêng xấu hơn → theo mức riêng.
        Assert.Equal(MilestoneOutcomes.Redo, eleven.Outcome);
        Assert.Equal(["A3"], eleven.ReasonClaimCodes);
    }

    [Fact]
    public void Sinh_vien_khong_co_nhan_dinh_nao_van_co_ket_luan_goi_y()
    {
        var result = SuggestedOutcomeCalculator.Compute([], studentIds: [10, 11]);

        // Danh sách sinh viên được truyền vào thay vì suy ra từ mức trần, chính vì ca này.
        Assert.Equal(2, result.Students.Count);
        Assert.All(result.Students, s => Assert.Null(s.Outcome));
        Assert.Null(result.TeamOutcome);
    }

    [Fact]
    public void Muc_tran_rieng_cua_sinh_vien_KHAC_khong_anh_huong_toi_nguoi_nay()
    {
        var result = SuggestedOutcomeCalculator.Compute(
            [new ClaimCeiling("A3", ClaimConsequenceScopes.Student, 11, CeilingOutcomes.Redo)],
            studentIds: [10, 11]);

        Assert.Null(result.Students.Single(s => s.StudentId == 10).Outcome);
        Assert.Equal(MilestoneOutcomes.Redo, result.Students.Single(s => s.StudentId == 11).Outcome);
    }
}
