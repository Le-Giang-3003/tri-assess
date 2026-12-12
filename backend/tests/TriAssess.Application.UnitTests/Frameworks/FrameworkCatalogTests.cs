using TriAssess.Domain.Academic;
using TriAssess.Domain.Framework;

namespace TriAssess.Application.UnitTests.Frameworks;

/// <summary>
/// FR-FWK-06 · Bộ khung seed của Fall 2026 phải TỰ NHẤT QUÁN.
/// </summary>
/// <remarks>
/// <para>
/// Đây là test dữ liệu, không phải test logic — và nó đáng tồn tại vì bộ seed có 50 nhận định với
/// hơn 100 nguồn, gõ tay từ bốn văn bản. Một mã nhận định trùng, một <c>CheckKey</c> viết sai một
/// ký tự, hay một mức trần lọt vào khung Review sẽ không làm gì đổ lúc build: nó chỉ lộ ra khi PM
/// bấm Publish và nhận một danh sách lỗi dài, hoặc tệ hơn, khi engine dẫn xuất âm thầm không sinh
/// quan sát nào cho một nhận định.
/// </para>
/// <para>
/// Bộ seed cố ý CHƯA publish được: ngưỡng của R2-05 và C4 để trống vì SRS §5.4 #4 chưa chốt. Test
/// cuối cùng ở đây khoá đúng kỳ vọng đó lại, nên nếu ai điền một con số tự đặt thì test đỏ và
/// người sửa phải nói rõ con số đó ở đâu ra.
/// </para>
/// </remarks>
public sealed class FrameworkCatalogTests
{
    [Fact]
    public void Seed_co_dung_ba_khung_Review_va_Committee()
    {
        FrameworkCatalog.Seed.Select(f => f.Code).Should().Equal(
            "SE-REVIEW-1", "SE-REVIEW-2", "SE-COMMITTEE-1.1");

        FrameworkCatalog.Seed.Select(f => f.MilestoneType).Should().Equal(
            MilestoneTypes.ScopeReview,
            MilestoneTypes.DesignReview,
            MilestoneTypes.EligibilityCommittee);
    }

    [Fact]
    public void Khong_seed_khung_DefenseCommittee_vi_bo_thanh_phan_diem_chua_chot()
    {
        // SRS §5.4 #3: bộ ScoreComponents của Council 1.2 chưa có văn bản nào quy định, và một
        // khung DefenseCommittee rỗng thì không publish được (FR-FWK-04 đòi ≥ 1 thành phần).
        FrameworkCatalog.Seed.Should().NotContain(f => f.MilestoneType == MilestoneTypes.DefenseCommittee);
    }

    [Theory]
    [InlineData("SE-REVIEW-1", 12)]
    [InlineData("SE-REVIEW-2", 13)]
    [InlineData("SE-COMMITTEE-1.1", 25)]
    public void So_nhan_dinh_cua_tung_khung_khop_SRS(string code, int expectedClaimCount)
    {
        // SRS §5.5.5: Review 1 có 11 nhận định + R1-12 đề xuất của SRS 1.1 = 12.
        Framework(code).Claims.Should().HaveCount(expectedClaimCount);
    }

    [Fact]
    public void Ma_nhan_dinh_duy_nhat_trong_tung_khung()
    {
        foreach (var framework in FrameworkCatalog.Seed)
        {
            framework.Claims.Select(c => c.Code).Should().OnlyHaveUniqueItems(
                "mã nhận định là khoá nghiệp vụ trong khung {0} (FR-FWK-01)", framework.Code);
        }
    }

    [Fact]
    public void Moi_nhan_dinh_co_it_nhat_mot_nguon()
    {
        // Tiêu chí publish của FR-FWK-04. Nhận định không nguồn nào sẽ đứng ở Pending suốt buổi
        // hội đồng vì không ai được giao ghi nó.
        foreach (var claim in AllClaims())
        {
            claim.Sources.Should().NotBeEmpty("nhận định {0} phải có ít nhất một nguồn", claim.Code);
        }
    }

    [Fact]
    public void Moi_nhan_dinh_chi_khai_mot_dong_cho_moi_tru()
    {
        foreach (var claim in AllClaims())
        {
            claim.Sources.Select(s => s.Source).Should().OnlyHaveUniqueItems(
                "khoá nghiệp vụ của ClaimSources là (nhận định, trụ) — nhận định {0}", claim.Code);
        }
    }

    [Fact]
    public void Moi_nguon_Derived_co_CheckKey_nam_trong_danh_muc()
    {
        // FR-FWK-02: CheckKey phải tồn tại trong danh mục quy tắc, metric hoặc kiểm tra AI. Một key
        // sai chính tả sẽ seed được rồi âm thầm không sinh quan sát nào.
        var derived = AllClaims()
            .SelectMany(c => c.Sources.Select(s => (Claim: c, Source: s)))
            .Where(pair => pair.Source.Origin == ClaimSourceOrigins.Derived)
            .ToList();

        derived.Should().NotBeEmpty("bộ seed phải có nguồn dẫn xuất, nếu không thì không kiểm được gì");

        foreach (var (claim, source) in derived)
        {
            FrameworkCheckKeys.IsKnown(source.CheckKey).Should().BeTrue(
                "checkKey {0} của nhận định {1} phải có trong danh mục (FR-FWK-02)",
                source.CheckKey,
                claim.Code);
        }
    }

    [Fact]
    public void Moi_nguon_Manual_khong_khai_CheckKey()
    {
        foreach (var claim in AllClaims())
        {
            foreach (var source in claim.Sources.Where(s => s.Origin == ClaimSourceOrigins.Manual))
            {
                source.CheckKey.Should().BeNull(
                    "nguồn ghi tay của nhận định {0} không có phép tính nào phía sau", claim.Code);
            }
        }
    }

    [Fact]
    public void Nhan_dinh_Individual_khong_co_nguon_Industry_AI()
    {
        // BR-22. A1 của khung 1.1 là chỗ dễ sai nhất: nó LÀ Individual và CÓ nguồn Industry —
        // nhưng nguồn đó là metric owned_path_commit_share, không phải AI.
        var individualClaims = AllClaims().Where(c => c.Scope == ClaimScopes.Individual).ToList();

        individualClaims.Should().NotBeEmpty("R1-11, A1, A3, S1, S2, TC9 đều là nhận định cá nhân");

        foreach (var claim in individualClaims)
        {
            foreach (var source in claim.Sources)
            {
                FrameworkCheckKeys.IsAiCheckKey(source.CheckKey).Should().BeFalse(
                    "nhận định Individual {0} không được có nguồn Industry AI (BR-22)", claim.Code);
            }
        }
    }

    [Fact]
    public void Nhan_dinh_YesNo_va_Number_co_toan_tu()
    {
        foreach (var claim in AllClaims().Where(c => c.ValueType != ClaimValueTypes.Level))
        {
            claim.Comparator.Should().NotBeNull(
                "nhận định {0} kiểu {1} phải có toán tử (FR-FWK-04)", claim.Code, claim.ValueType);
        }
    }

    [Fact]
    public void Nhan_dinh_Level_khong_co_toan_tu_hay_nguong()
    {
        foreach (var claim in AllClaims().Where(c => c.ValueType == ClaimValueTypes.Level))
        {
            claim.Comparator.Should().BeNull("nhận định Level {0} chấm theo mức, không so số", claim.Code);
            claim.Threshold.Should().BeNull("nhận định Level {0} không có ngưỡng", claim.Code);
        }
    }

    [Fact]
    public void Chi_khung_EligibilityCommittee_khai_muc_tran()
    {
        // FR-FWK-04. Mốc Review có OutcomeMode = None nên mức trần ở đó là dữ liệu không ai đọc.
        foreach (var framework in FrameworkCatalog.Seed)
        {
            var claimsWithCeiling = framework.Claims
                .Where(c => c.CeilingOnNotMet is not null
                            || c.CeilingOnNeedsRevision is not null
                            || c.CeilingOnFail is not null)
                .Select(c => c.Code)
                .ToList();

            if (framework.MilestoneType == MilestoneTypes.EligibilityCommittee)
            {
                claimsWithCeiling.Should().HaveCount(
                    framework.Claims.Count,
                    "cả 25 nhận định của khung 1.1 đều dẫn tới một mức trần");
            }
            else
            {
                claimsWithCeiling.Should().BeEmpty(
                    "khung {0} không được khai mức trần (FR-FWK-04)", framework.Code);
            }
        }
    }

    [Fact]
    public void Nhan_dinh_Level_dung_muc_tran_cua_Level_va_nguoc_lai()
    {
        foreach (var claim in AllClaims())
        {
            if (claim.ValueType == ClaimValueTypes.Level)
            {
                claim.CeilingOnNotMet.Should().BeNull(
                    "nhận định Level {0} dùng ceilingOnNeedsRevision và ceilingOnFail", claim.Code);
            }
            else
            {
                claim.CeilingOnNeedsRevision.Should().BeNull(
                    "nhận định {0} không phải Level nên không có mức Cần sửa", claim.Code);
                claim.CeilingOnFail.Should().BeNull(
                    "nhận định {0} không phải Level nên không có mức Không đạt", claim.Code);
            }
        }
    }

    [Fact]
    public void Ba_tieu_chi_trong_yeu_cua_khung_1_1_la_TC3_TC7_TC9()
    {
        // SRS §5.5.5. Cờ trọng yếu chỉ có nghĩa khi có mức trần để nâng lên, nên nó chỉ xuất hiện
        // ở khung 1.1.
        Framework("SE-COMMITTEE-1.1").Claims
            .Where(c => c.IsCritical)
            .Select(c => c.Code)
            .Should().Equal("TC3", "TC7", "TC9");

        Framework("SE-REVIEW-1").Claims.Should().NotContain(c => c.IsCritical);
        Framework("SE-REVIEW-2").Claims.Should().NotContain(c => c.IsCritical);
    }

    [Fact]
    public void Tieu_chi_trong_yeu_mang_muc_tran_RetakeDefense2_ngay_o_muc_Can_sua()
    {
        // Cách hiểu của nhóm với hướng dẫn 1.1 §IV: "chỉ cần một trong ba không ở mức Đạt, nhóm
        // không thể nhận kết luận Được bảo vệ lần 1" → không được cả kết luận 1 lẫn 2 → rơi xuống
        // RetakeDefense2. Đây là SUY LUẬN, nên nó phải được khoá lại bằng test để không ai đổi
        // nhầm thành PassWithRevisions.
        foreach (var claim in Framework("SE-COMMITTEE-1.1").Claims.Where(c => c.IsCritical))
        {
            claim.CeilingOnNeedsRevision.Should().Be(CeilingOutcomes.RetakeDefense2, claim.Code);
            claim.CeilingOnFail.Should().Be(CeilingOutcomes.RetakeDefense2, claim.Code);
        }
    }

    [Fact]
    public void A1_va_TC9_cham_tung_nguoi_nhung_ca_nhom_chiu_he_qua()
    {
        // BR-35, và là hai cột dễ nhầm nhất của cả module (SRS §5.5.5).
        foreach (var code in new[] { "A1", "TC9" })
        {
            var claim = Claim("SE-COMMITTEE-1.1", code);

            claim.Scope.Should().Be(ClaimScopes.Individual, "{0} được chấm từng người", code);
            claim.ConsequenceScope.Should().Be(ClaimConsequenceScopes.Team, "{0} làm cả nhóm chịu", code);
        }
    }

    [Fact]
    public void A3_S1_S2_cham_tung_nguoi_va_chi_sinh_vien_do_chiu()
    {
        foreach (var code in new[] { "A3", "S1", "S2" })
        {
            var claim = Claim("SE-COMMITTEE-1.1", code);

            claim.Scope.Should().Be(ClaimScopes.Individual, code);
            claim.ConsequenceScope.Should().Be(ClaimConsequenceScopes.Student, code);
            claim.CeilingOnNotMet.Should().Be(CeilingOutcomes.Redo, code);
        }
    }

    [Fact]
    public void Nhan_dinh_cua_hai_khung_Review_deu_o_pham_vi_he_qua_Team()
    {
        // Hai mốc Review có OutcomeMode = None nên không có hệ quả nào; cột NOT NULL này giữ giá
        // trị mặc định và không được dùng tới.
        foreach (var code in new[] { "SE-REVIEW-1", "SE-REVIEW-2" })
        {
            Framework(code).Claims.Should().OnlyContain(
                c => c.ConsequenceScope == ClaimConsequenceScopes.Team, code);
        }
    }

    [Fact]
    public void Nhan_dinh_Level_cua_Review_co_dung_sai_1_de_Conflict_con_y_nghia()
    {
        // Đề xuất của nhóm: với dung sai 0, GVHD chấm Đạt mà hội đồng chấm Cần sửa đã thành
        // Conflict, và ở Review 1/2 thì gần như mọi nhận định sẽ Conflict — cảnh báo mất hết ý
        // nghĩa (BR-32).
        foreach (var code in new[] { "SE-REVIEW-1", "SE-REVIEW-2" })
        {
            Framework(code).Claims
                .Where(c => c.ValueType == ClaimValueTypes.Level)
                .Should().OnlyContain(c => c.Tolerance == 1m, code);
        }
    }

    [Fact]
    public void Nhan_dinh_Level_cua_khung_1_1_co_dung_sai_0()
    {
        // Ở Hội đồng 1.1 một mức lệch làm đổi mức trần, nên phải hỏi cho rõ.
        Framework("SE-COMMITTEE-1.1").Claims
            .Where(c => c.ValueType == ClaimValueTypes.Level)
            .Should().OnlyContain(c => c.Tolerance == 0m);
    }

    [Fact]
    public void Nguon_phu_thuoc_module_chua_hien_thuc_deu_khong_bat_buoc()
    {
        // BR-34: nhóm chưa có repository, hay module ANL/AI chưa lên, thì quan sát ở Unavailable
        // và nhận định vẫn tính được từ các trụ người. Nếu để IsRequired = true thì mọi nhận định
        // có metric hay AI sẽ đứng ở Pending và cả hai mốc Council không chạy được.
        var optionalSources = AllClaims()
            .SelectMany(c => c.Sources.Select(s => (Claim: c, Source: s)))
            .Where(pair => pair.Source.CheckKey is not null
                           && (FrameworkCheckKeys.MetricKeys.Contains(pair.Source.CheckKey)
                               || FrameworkCheckKeys.IsAiCheckKey(pair.Source.CheckKey)))
            .ToList();

        optionalSources.Should().NotBeEmpty();

        foreach (var (claim, source) in optionalSources)
        {
            source.IsRequired.Should().BeFalse(
                "nguồn {0} của nhận định {1} phụ thuộc module chưa hiện thực (BR-34)",
                source.CheckKey,
                claim.Code);
        }
    }

    [Fact]
    public void Standards_reference_register_khong_rong()
    {
        // Tập dòng ClaimStandardRefs chính là "standards reference register" mà phiếu v1.1 §3.2f
        // bàn giao. Nếu bộ seed không neo nhận định nào vào chuẩn thì sản phẩm bàn giao đó rỗng.
        var refs = AllClaims().SelectMany(c => c.StandardRefs).ToList();

        refs.Should().NotBeEmpty();
        refs.Should().Contain(r => r.Standard.Contains("SEP490"), "syllabus là căn cứ cao nhất");
    }

    [Fact]
    public void Hai_nguong_chua_chot_duoc_de_trong_chu_khong_doan()
    {
        // SRS §5.4 #4. Để trống là có chủ ý: preflight của FR-FWK-04 sẽ liệt kê đúng hai ô này,
        // nên PM thấy việc phải làm. Điền một con số nhóm tự đặt sẽ làm khung publish được với
        // ngưỡng không ai chốt — và publish là cửa một chiều (BR-21).
        Claim("SE-REVIEW-2", "R2-05").Threshold.Should().BeNull("ngưỡng của R2-05 chưa chốt");
        Claim("SE-COMMITTEE-1.1", "C4").Threshold.Should().BeNull("ngưỡng của C4 chưa chốt");
    }

    [Fact]
    public void Nhung_nguong_da_co_van_ban_thi_duoc_dien_san()
    {
        // Syllabus nói rõ bốn con số này, nên chúng KHÔNG thuộc việc còn mở #4.
        Claim("SE-COMMITTEE-1.1", "B1").Threshold.Should().Be(0.75m);
        Claim("SE-COMMITTEE-1.1", "B2").Threshold.Should().Be(20m);
        Claim("SE-COMMITTEE-1.1", "B3").Threshold.Should().Be(3m);
        Claim("SE-COMMITTEE-1.1", "B4").Threshold.Should().Be(1m);

        Claim("SE-COMMITTEE-1.1", "B3").Comparator.Should().Be(
            ClaimComparators.Lte, "không quá 3 lỗi logic");
    }

    private static FrameworkSeed Framework(string code) =>
        FrameworkCatalog.Seed.Single(f => f.Code == code);

    private static ClaimSeed Claim(string frameworkCode, string claimCode) =>
        Framework(frameworkCode).Claims.Single(c => c.Code == claimCode);

    private static IReadOnlyList<ClaimSeed> AllClaims() =>
        FrameworkCatalog.Seed.SelectMany(f => f.Claims).ToList();
}
