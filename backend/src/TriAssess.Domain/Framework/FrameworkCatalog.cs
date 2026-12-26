using TriAssess.Domain.Academic;

namespace TriAssess.Domain.Framework;

/// <summary>
/// Bộ khung đánh giá SEED của Fall 2026 — FR-FWK-06. Giá trị mà một lần deploy mới khởi tạo, không
/// phải giá trị sống của hệ thống.
/// </summary>
/// <remarks>
/// <para>
/// <b>NFR-21 không bị vi phạm</b>, cùng lý do như <c>OgaSyllabus</c>: giá trị sống nằm ở
/// <c>ClaimDefinitions</c> / <c>ClaimSources</c> và PM sửa được qua API (FR-FWK-01, 02, 05). Hằng
/// số ở đây chỉ trả lời câu <i>"một deploy mới khởi tạo bằng gì"</i>, đúng tiêu chí
/// <i>"nạp bằng database seeder idempotent, tra theo khoá nghiệp vụ"</i> của FR-FWK-06.
/// </para>
/// <para>
/// <b>Seed ra trạng thái <see cref="FrameworkStatuses.Draft"/>, KHÔNG phải <c>Published</c>.</b>
/// Bốn việc còn mở của SRS §5.4 ăn thẳng vào dữ liệu của hai khung Council:
/// <b>#2</b> mức trần của A1 và A2 (syllabus nói <c>RetakeDefense2</c>, hướng dẫn 1.1 nói
/// <c>Redo</c>) · <b>#3</b> bộ thành phần điểm của Council 1.2 · <b>#4</b> ngưỡng quy đổi số → mức
/// và dung sai của B1, B2, C4 · <b>#5</b> tên <c>CheckKey</c> của C1a và C3. Publish một khung là
/// khoá nó thành CHỈ ĐỌC vĩnh viễn (BR-21), nên seed ra <c>Published</c> sẽ khoá cứng những con số
/// chưa ai chốt. Ở <c>Draft</c> thì PM sửa, rồi tự publish khi GVHD đã chốt — và
/// <c>GET /frameworks/{id}/publish/preflight</c> liệt kê đúng những ô còn trống.
/// </para>
/// <para>
/// <b>Không seed <c>SE-DEFENSE-1.2</c>.</b> Khung Council 1.2 ra kết quả bằng
/// <see cref="ScoreComponent"/>, và bộ thành phần cụ thể chưa có văn bản nào quy định
/// (SRS §5.4 #3, SRS §5.5.5). Một khung <c>DefenseCommittee</c> rỗng không publish được
/// (FR-FWK-04 đòi ≥ 1 thành phần và tổng trọng số = 100), nên seed nó chỉ tạo ra một dòng nháp mà
/// PM phải xoá. PM tạo khung đó qua <c>POST /frameworks</c> khi có bộ thành phần.
/// </para>
/// <para>
/// Khung <c>SecondDefense</c> KHÔNG tồn tại: mốc Council 2 kế thừa tiêu chí từ mốc nguồn
/// (SRS §5.5.1).
/// </para>
/// </remarks>
public static class FrameworkCatalog
{
    /// <summary>Dung sai khởi đầu của nhận định Number ⚠ chưa chốt (SRS §5.4 #4).</summary>
    private const decimal NumberTolerance = 0.05m;

    /// <summary>
    /// Dung sai của nhận định Level ở Review 1 và Review 2 ⚠ ĐỀ XUẤT của nhóm, chưa chốt.
    /// </summary>
    /// <remarks>
    /// Thang Level là Đạt 2 · Cần sửa 1 · Không đạt 0. Với dung sai 0, GVHD chấm <i>Đạt</i> mà hội
    /// đồng chấm <i>Cần sửa</i> đã thành <c>Conflict</c> — ở Review 1/2 thì lệch một mức giữa người
    /// theo nhóm suốt kỳ và người đọc tài liệu lần đầu là chuyện bình thường, và BR-32 nói ở hai
    /// mốc này <c>Conflict</c> chỉ là cảnh báo. Để 0 thì gần như mọi nhận định sẽ <c>Conflict</c> và
    /// cảnh báo mất hết ý nghĩa. Dung sai 1 nghĩa là chỉ lệch HAI mức mới thành xung đột.
    /// </remarks>
    private const decimal ReviewLevelTolerance = 1m;

    private const string GuidanceV13 = "Hướng dẫn chuẩn bị Review và Hội đồng v1.3";
    private const string SyllabusSep490 = "Syllabus SEP490 ID 14085";
    private const string Uml251 = "UML 2.5.1";

    /// <summary>Ba khung được seed, theo thứ tự chuỗi mốc của Fall 2026.</summary>
    public static readonly IReadOnlyList<FrameworkSeed> Seed = [Review1, Review2, Committee11];

    // ── SE-REVIEW-1 v1 · 12 nhận định (11 + R1-12 đề xuất) ─────────────────────

    /// <summary>Khung Review 1 — SRS §5.5.5.</summary>
    private static FrameworkSeed Review1 => new(
        "SE-REVIEW-1",
        MilestoneTypes.ScopeReview,
        "Review 1 — Chốt phạm vi đề tài",
        $"{GuidanceV13} §02, §03, §13",
        [
            Condition("R1-01", "Slide tổng quan có đủ bốn phần: Context, Problems, Functional Requirements, Non-Functional Requirements",
                [Manual(ClaimSourcePillars.Internal), Manual(ClaimSourcePillars.External)]),

            Condition("R1-02", "Danh sách tính năng có mã (FR-01…) và phân loại Must / Should / Nice",
                [Manual(ClaimSourcePillars.External)]),

            Condition("R1-03", "Có mục Out of scope liệt kê rõ những gì không làm",
                [Manual(ClaimSourcePillars.Internal), Manual(ClaimSourcePillars.External)]),

            Criterion("R1-04", "Yêu cầu phi chức năng viết ở dạng ngưỡng đo được",
                [Manual(ClaimSourcePillars.Internal), Manual(ClaimSourcePillars.External)],
                tolerance: ReviewLevelTolerance,
                guidance: "Mỗi NFR phải có MỘT con số và MỘT cách kiểm chứng. "
                    + "\"Danh sách 1.000 tài liệu tải xong dưới 2 giây ở môi trường staging\", không phải \"hệ thống phải nhanh\"."),

            Criterion("R1-05", "Mỗi tính năng gắn được với một actor và một giá trị, viết theo hành vi của actor",
                [Manual(ClaimSourcePillars.Internal), Manual(ClaimSourcePillars.External)],
                tolerance: ReviewLevelTolerance,
                guidance: "Tính năng không gắn được với actor nào thường là tính năng thừa."),

            Criterion("R1-06", "Có khảo sát 2–3 hệ thống hiện có và chỉ ra khoảng trống đề tài nhắm tới",
                [Manual(ClaimSourcePillars.External)],
                tolerance: ReviewLevelTolerance),

            Criterion("R1-07", "Ước lượng khối lượng theo tính năng, đối chiếu số thành viên × số tuần còn lại",
                [Manual(ClaimSourcePillars.Internal), Manual(ClaimSourcePillars.External)],
                tolerance: ReviewLevelTolerance,
                guidance: "Đây là căn cứ chính khi hội đồng đề nghị cắt bớt phạm vi."),

            Criterion("R1-08", "Phạm vi đề tài phù hợp với 4–5 thành viên",
                [Manual(ClaimSourcePillars.Internal), Manual(ClaimSourcePillars.External)],
                tolerance: ReviewLevelTolerance,
                guidance: "Nhận định trung tâm của mốc này: nhận phạm vi quá rộng ở tuần 4 là nguyên nhân gốc "
                    + "của việc hoàn thành dưới 75% ở Hội đồng 1.1.",
                standardRefs: [Ref(SyllabusSep490, "Team size: 4–5 members")]),

            Condition("R1-09", "Report 1 và Report 2 nộp theo template của Nhà trường",
                [
                    Manual(ClaimSourcePillars.External),
                    Derived(ClaimSourcePillars.Industry, FrameworkCheckKeys.ArtifactTagsPresentReview1,
                        hint: "Quy tắc hệ thống: bộ đã niêm phong của mốc có đủ tag Report1 và Report2."),
                ],
                standardRefs: [Ref(GuidanceV13, "§03, §13")]),

            Condition("R1-10", "Phiếu đăng ký v1.1 có Record of Changes theo quy ước A/M/D và GVHD đã xem",
                [
                    Derived(ClaimSourcePillars.Internal, FrameworkCheckKeys.RegistrationVersionReviewed,
                        hint: "Dẫn xuất từ phiên bản phiếu đăng ký và Record of Changes của nhóm."),
                    Manual(ClaimSourcePillars.External),
                ],
                standardRefs: [Ref(GuidanceV13, "§02, §13")]),

            Criterion("R1-11", "Mọi thành viên nắm được nội dung slide — trả lời được phần mình phụ trách",
                [Manual(ClaimSourcePillars.External)],
                scope: ClaimScopes.Individual,
                tolerance: ReviewLevelTolerance,
                guidance: "Nhận định cá nhân duy nhất của hai khung Review. Nó KHÔNG có hệ quả nào ở tuần 4 "
                    + "(BR-27), giá trị của nó là cảnh báo sớm cho A1 và TC9 ở Hội đồng 1.1."),

            Condition("R1-12", "Đã khai repository và mọi thành viên đã khai GitHub username",
                [
                    Derived(ClaimSourcePillars.Industry, FrameworkCheckKeys.RepositoryDeclaredWithUsernames,
                        hint: "Quy tắc hệ thống: có repository đang hoạt động, GitHub App truy cập được, "
                            + "và mọi thành viên nhóm đã khai GitHub username."),
                ],
                description: "⚠ Nhận định này là ĐỀ XUẤT của SRS 1.1, chờ GVHD duyệt cùng việc còn mở #6. "
                    + "Phiếu v1.1 ghi tiêu chí Review 1 là \"Scope clear, feasible; repository declared\" "
                    + "nhưng 11 nhận định của tài liệu khung cũ không có nhận định nào kiểm repository."),
        ]);

    // ── SE-REVIEW-2 v1 · 13 nhận định ──────────────────────────────────────────

    /// <summary>Khung Review 2 — SRS §5.5.5.</summary>
    private static FrameworkSeed Review2 => new(
        "SE-REVIEW-2",
        MilestoneTypes.DesignReview,
        "Review 2 — Thiết kế và danh sách demo",
        $"{GuidanceV13} §04, §08, §10, §13",
        [
            Condition("R2-01", "Phiếu đăng ký đã được đánh dấu baseline trước hạn chốt của kỳ",
                [
                    Derived(ClaimSourcePillars.Internal, FrameworkCheckKeys.RegistrationBaselineBeforeDeadline,
                        hint: "Dẫn xuất: có đúng một bản Baseline và thời điểm chốt ≤ hạn baseline của kỳ."),
                    Manual(ClaimSourcePillars.External),
                ],
                standardRefs: [Ref(GuidanceV13, "§02", "Chốt trước hạn baseline của kỳ (BR-25)")]),

            Criterion("R2-02", "Report 1–4 đã cập nhật theo biên bản góp ý Review 1",
                [
                    Manual(ClaimSourcePillars.Internal),
                    Manual(ClaimSourcePillars.External),
                    Derived(ClaimSourcePillars.Industry, FrameworkCheckKeys.ArtifactTagsPresentReview2,
                        hint: "Quy tắc hệ thống: có đủ tag Report1…Report4."),
                ],
                tolerance: ReviewLevelTolerance),

            Criterion("R2-03", "Component Diagram kiến trúc tổng thể: sub-system, hệ thống ngoài, interface, giao thức — mỗi khối có giải thích",
                [Manual(ClaimSourcePillars.Internal), Manual(ClaimSourcePillars.External)],
                tolerance: ReviewLevelTolerance,
                standardRefs: [Ref(GuidanceV13, "§08", "Bắt buộc trong Report 4 mục 1.1")]),

            Criterion("R2-04", "ERD đủ ba mức Conceptual – Logical – Physical, đúng ranh giới từng mức; quan hệ n–n đã phân rã ở mức Logical",
                [Manual(ClaimSourcePillars.Internal), Manual(ClaimSourcePillars.External)],
                tolerance: ReviewLevelTolerance,
                guidance: "Lỗi hay gặp: vẽ thẳng sơ đồ bảng của cơ sở dữ liệu rồi gọi đó là ERD mức logic."),

            new ClaimSeed("R2-05",
                ClaimCategories.Condition,
                "Bảng đóng góp Week 1–8 khớp bằng chứng: chênh lệch lớn nhất giữa tỉ lệ khai và tỉ lệ commit ≤ ngưỡng",
                ClaimValueTypes.Number,
                ClaimScopes.Team)
            {
                Comparator = ClaimComparators.Lte,

                // ⚠ Ngưỡng CHƯA CHỐT (SRS §5.4 #4) — dùng chung ngưỡng với C4 của khung 1.1. Để null
                // có chủ ý: preflight của FR-FWK-04 sẽ liệt kê đúng ô này, nên PM thấy việc phải làm
                // thay vì publish một con số nhóm tự đặt.
                Threshold = null,
                Tolerance = NumberTolerance,
                Description = "⚠ Ngưỡng chưa chốt — SRS §5.4 #4. Khung chưa publish được tới khi PM điền.",
                Sources =
                [
                    Manual(ClaimSourcePillars.Internal, hint: "Bảng đóng góp Week 1–8 do nhóm khai."),

                    // IsRequired = false: nhóm chưa đăng ký repository thì quan sát Industry ở
                    // Unavailable và nhận định vẫn tính được từ trụ Internal (BR-34). Nhờ vậy Review 2
                    // chạy được khi module ANL chưa có, và khi ANL lên thì nhận định tự có
                    // triangulation thật mà không phải sửa khung.
                    Derived(ClaimSourcePillars.Industry, FrameworkCheckKeys.MetricCommitShare,
                        isRequired: false,
                        hint: "Tỉ lệ commit của từng thành viên, không tính commit merge."),
                ],
                StandardRefs = [Ref(GuidanceV13, "§4.3", "Số giờ phải khớp với bằng chứng: commit log, issue/task")],
            },

            Criterion("R2-06", "State Machine Diagram cho mọi main entity có trường trạng thái, và giá trị trạng thái trùng đúng giá trị lưu trong cơ sở dữ liệu",
                [Manual(ClaimSourcePillars.Internal), Manual(ClaimSourcePillars.External)],
                tolerance: ReviewLevelTolerance),

            Criterion("R2-07", "Activity Diagram có swimlane cho mọi luồng nghiệp vụ chính, mô tả ở mức nghiệp vụ chứ không mức lập trình",
                [Manual(ClaimSourcePillars.Internal), Manual(ClaimSourcePillars.External)],
                tolerance: ReviewLevelTolerance,
                guidance: "Lỗi hay gặp: activity diagram vẽ như flowchart lập trình, không có swimlane."),

            Condition("R2-08", "Có đủ bảng dịch vụ bên thứ ba · công nghệ và phiên bản · repository và quy ước DevOps · môi trường Dev/Staging/Production",
                [Manual(ClaimSourcePillars.Internal), Manual(ClaimSourcePillars.External)]),

            Condition("R2-09", "Danh sách Demo Workflows hợp lệ: 4–7 workflow, ít nhất một có nhánh ngoại lệ, mọi main actor xuất hiện, tổng thời lượng 12–18 phút",
                [
                    Derived(ClaimSourcePillars.Internal, FrameworkCheckKeys.WorkflowRegistrationValid,
                        hint: "Dẫn xuất từ danh sách demo workflow của nhóm (BR-26)."),
                    Manual(ClaimSourcePillars.External),
                ],
                standardRefs: [Ref(GuidanceV13, "§4.4")]),

            Criterion("R2-10", "Mỗi workflow truy vết được: workflow ↔ Activity Diagram có swimlane ↔ nhóm test case ↔ mục trong User Manual",
                [Manual(ClaimSourcePillars.Internal), Manual(ClaimSourcePillars.External)],
                tolerance: ReviewLevelTolerance,
                guidance: "Thiếu mắt xích nào, hội đồng sẽ hỏi ngay ở mắt xích đó."),

            Criterion("R2-11", "Nhất quán giữa các sơ đồ theo 8 ràng buộc của hướng dẫn v1.3 §10",
                [Manual(ClaimSourcePillars.Internal), Manual(ClaimSourcePillars.External)],
                tolerance: ReviewLevelTolerance,
                guidance: "Tám ràng buộc: "
                    + "(1) mỗi actor trong Use Case Diagram ↔ một role trong bảng Screen Authorization; "
                    + "(2) mỗi use case ↔ ít nhất một function mô tả chi tiết trong SRS; "
                    + "(3) mỗi use case chính ↔ ít nhất một Sequence Diagram trong SDD; "
                    + "(4) mọi lớp trong Sequence Diagram có trong Class Diagram, mọi message là operation của lớp nhận; "
                    + "(5) mỗi thực thể trong ERD logic ↔ bảng trong thiết kế CSDL ↔ mục trong Entities Description; "
                    + "(6) thực thể có trường trạng thái ↔ có State Machine Diagram, giá trị trùng nhau; "
                    + "(7) mỗi workflow trong danh sách Demo ↔ Activity Diagram ↔ nhóm test case ↔ mục User Manual ↔ slide demo; "
                    + "(8) mỗi tính năng bắt buộc ↔ test case trong Report 5 ↔ mục trong user manual.",
                standardRefs: [Ref(GuidanceV13, "§10")]),

            Criterion("R2-12", "Sơ đồ vẽ cùng một công cụ, đúng ký hiệu UML 2.5.1, file nguồn lưu trong repository",
                [Manual(ClaimSourcePillars.Internal), Manual(ClaimSourcePillars.External)],
                tolerance: ReviewLevelTolerance,
                standardRefs: [Ref(Uml251, "Toàn bộ ký hiệu"), Ref(GuidanceV13, "§09, §13")]),

            Condition("R2-13", "Có mục AI Usage Declaration trong Report 2, phần Tools & Infrastructures",
                [Manual(ClaimSourcePillars.Internal), Manual(ClaimSourcePillars.External)],
                standardRefs: [Ref(GuidanceV13, "§11.1")]),
        ]);

    // ── SE-COMMITTEE-1.1 v1 · 25 nhận định ─────────────────────────────────────

    /// <summary>
    /// Khung Hội đồng 1.1 — SRS §5.5.5. Khung DUY NHẤT có mức trần (FR-FWK-04): nó là mốc
    /// <c>OutcomeMode = ClaimCeiling</c>.
    /// </summary>
    private static FrameworkSeed Committee11 => new(
        "SE-COMMITTEE-1.1",
        MilestoneTypes.EligibilityCommittee,
        "Hội đồng 1.1 — Xét điều kiện bảo vệ",
        $"{SyllabusSep490}; {GuidanceV13} §05",
        [
            // ── Nhóm A · Liêm chính và khả năng demo ───────────────────────────
            new ClaimSeed("A1",
                ClaimCategories.Condition,
                "Tài liệu và phần mềm do chính nhóm làm, từng người chứng minh được",
                ClaimValueTypes.YesNo,
                ClaimScopes.Individual)
            {
                Comparator = ClaimComparators.Gte,
                Threshold = 1,

                // Chấm TỪNG NGƯỜI nhưng CẢ NHÓM chịu hệ quả (BR-35). Nhầm hai cột Scope và
                // ConsequenceScope ở đúng nhận định này là sai nghiệp vụ nặng nhất của cả khung.
                ConsequenceScope = ClaimConsequenceScopes.Team,

                // ⚠ SRS §5.4 #2: syllabus xếp "Cannot Prove Project Ownership" vào nhóm phải chờ
                // bảo vệ lần hai (RetakeDefense2), hướng dẫn 1.1 xếp vào nhóm phải làm lại đồ án
                // (Redo). Đang seed theo hướng dẫn 1.1 vì nó cụ thể hoá cho đúng buổi 1.1 —
                // chờ GVHD chốt.
                CeilingOnNotMet = CeilingOutcomes.Redo,
                Description = "⚠ Mức trần chưa chốt — SRS §5.4 #2: syllabus nói RetakeDefense2, hướng dẫn 1.1 nói Redo.",
                Sources =
                [
                    Manual(ClaimSourcePillars.Internal, hint: "Bảng đóng góp đã được GVHD xác nhận."),
                    Manual(ClaimSourcePillars.External, hint: "Yêu cầu sinh viên mở đoạn mã của mình và giải thích luồng chạy."),

                    // BR-22 cấm nguồn Industry AI cho nhận định Individual, KHÔNG cấm metric:
                    // Analytics là tính toán xác định trên lịch sử commit, còn AI thì không biết
                    // AI ĐỌC được sản phẩm nhưng không biết ai hiểu gì.
                    Derived(ClaimSourcePillars.Industry, FrameworkCheckKeys.MetricOwnedPathCommitShare,
                        isRequired: false,
                        hint: "Tỉ lệ commit của chính người đó trong các đường dẫn họ khai phụ trách. "
                            + "KHÔNG thay được hội đồng: tỉ lệ cao không chứng minh hiểu code, tỉ lệ thấp không chứng minh không làm."),
                ],
                StandardRefs = [Ref(GuidanceV13, "§2.1")],
            },

            Condition("A2", "Demo được ít nhất một use case trọn vẹn",
                [Manual(ClaimSourcePillars.External)],
                ceilingOnNotMet: CeilingOutcomes.Redo,
                description: "⚠ Mức trần chưa chốt — SRS §5.4 #2: syllabus xếp điều kiện này vào "
                    + "\"Failure After Thesis Defense\" (RetakeDefense2), hướng dẫn 1.1 xếp vào Redo."),

            Condition("A3", "Không phần OGA nào dưới điểm sàn của kỳ",
                [
                    Derived(ClaimSourcePillars.Internal, FrameworkCheckKeys.OgaMinPartScoreMet,
                        hint: "Dẫn xuất từ điểm OGA và điểm sàn từng phần do PM cấu hình cho kỳ (FR-ACD-07)."),
                ],
                scope: ClaimScopes.Individual,
                consequenceScope: ClaimConsequenceScopes.Student,
                ceilingOnNotMet: CeilingOutcomes.Redo,
                standardRefs: [Ref(SyllabusSep490, "one OGA with a grade less than 2/10")]),

            // ── Nhóm B · Khối lượng và chất lượng sản phẩm ─────────────────────
            Number("B1", "Hoàn thành ít nhất 75% use case đăng ký ở Report 3",
                ClaimComparators.Gte, 0.75m,
                [
                    Derived(ClaimSourcePillars.Internal, FrameworkCheckKeys.UseCaseCompletionRate,
                        hint: "Dẫn xuất từ sổ use case: tỉ lệ use case đăng ký ở Report 3 đã Completed."),
                    Manual(ClaimSourcePillars.External, hint: "Tỉ lệ use case demo đạt trên số đăng ký."),
                    Derived(ClaimSourcePillars.Industry, FrameworkCheckKeys.AiUseCaseCodeFound,
                        isRequired: false,
                        hint: "AI tìm code cho từng use case tại commit đã niêm phong."),
                ],
                ceilingOnNotMet: CeilingOutcomes.RetakeDefense2,
                standardRefs: [Ref(SyllabusSep490, "less than 75% of use cases submitted in Report 3")]),

            Number("B2", "Hoàn thành ít nhất 20 use case cỡ trung bình (3–7 transaction)",
                ClaimComparators.Gte, 20m,
                [
                    Derived(ClaimSourcePillars.Internal, FrameworkCheckKeys.UseCaseMediumCompletedCount,
                        hint: "Dẫn xuất từ sổ use case: số use case Completed có 3–7 transaction."),
                    Manual(ClaimSourcePillars.External),
                    Derived(ClaimSourcePillars.Industry, FrameworkCheckKeys.AiUseCaseTransactionCount,
                        isRequired: false,
                        hint: "AI đếm use case và transaction trong Report 3."),
                ],
                ceilingOnNotMet: CeilingOutcomes.RetakeDefense2,
                standardRefs: [Ref(SyllabusSep490, "fewer than 20 average use cases with 3–7 transactions")]),

            Number("B3", "Không quá 3 lỗi logic lập trình nghiêm trọng",
                ClaimComparators.Lte, 3m,
                [
                    Derived(ClaimSourcePillars.External, FrameworkCheckKeys.DemoLogicErrorCount,
                        hint: "Dẫn xuất từ các lỗi hội đồng ghi nhận trong buổi demo."),
                ],
                ceilingOnNotMet: CeilingOutcomes.RetakeDefense2,
                tolerance: 0m),

            Number("B4", "Không quá 1 lỗi show-stopper",
                ClaimComparators.Lte, 1m,
                [
                    Derived(ClaimSourcePillars.External, FrameworkCheckKeys.DemoShowStopperCount,
                        hint: "Lỗi ngăn người dùng hoàn thành use case của họ."),
                ],
                ceilingOnNotMet: CeilingOutcomes.RetakeDefense2,
                tolerance: 0m),

            Number("B5", "Không phải cả nhóm có OGA hiện tại dưới 5",
                ClaimComparators.Gte, 5m,
                [
                    Derived(ClaimSourcePillars.Internal, FrameworkCheckKeys.OgaCurrentAverage,
                        hint: "OGA hiện tại CAO NHẤT trong nhóm. Chỉ cần một thành viên đạt 5 là nhóm qua B5."),
                ],
                ceilingOnNotMet: CeilingOutcomes.RetakeDefense2,
                tolerance: 0m,
                description: "Điều kiện phủ định về cả nhóm được mô hình hoá thành một phép so sánh số: "
                    + "OGA cao nhất trong nhóm ≥ 5.",
                standardRefs: [Ref(SyllabusSep490, "the whole team has OGA less than 5/10")]),

            // ── Nhóm C · Hồ sơ ────────────────────────────────────────────────
            Condition("C1a", "Đủ Report 1–6",
                [
                    Manual(ClaimSourcePillars.External),
                    Derived(ClaimSourcePillars.Industry, FrameworkCheckKeys.ArtifactTagsPresentCommitteeReports,
                        hint: "Quy tắc hệ thống: bộ đã niêm phong có đủ tag Report1…Report6."),
                ],
                ceilingOnNotMet: CeilingOutcomes.PassWithRevisions,
                description: "Report 1–6, KHÔNG phải 1–7: Report 7 nộp tuần 15, sau Hội đồng 1.1 tuần 14. "
                    + "⚠ Tên CheckKey của nguồn Industry là đề xuất của nhóm — SRS §5.4 #4.",
                standardRefs: [Ref(SyllabusSep490, "Course Schedule session 15")]),

            Condition("C1b", "Report viết bằng tiếng Anh",
                [
                    Manual(ClaimSourcePillars.External),
                    Derived(ClaimSourcePillars.Industry, FrameworkCheckKeys.AiReportLanguageEnglish,
                        isRequired: false,
                        hint: "AI kiểm ngôn ngữ của Report 1–6, báo chỗ có đoạn tiếng Việt lẫn vào."),
                ],
                ceilingOnNotMet: CeilingOutcomes.PassWithRevisions,
                standardRefs: [Ref(SyllabusSep490, "required to be written in English")]),

            Condition("C2", "Cài được trên máy sạch theo tài liệu của nhóm",
                [Manual(ClaimSourcePillars.External)],
                ceilingOnNotMet: CeilingOutcomes.PassWithRevisions),

            Condition("C3", "Có slide và kịch bản demo nộp trước",
                [
                    Manual(ClaimSourcePillars.External),
                    Derived(ClaimSourcePillars.Industry, FrameworkCheckKeys.ArtifactTagsPresentCommitteeDemo,
                        hint: "Quy tắc hệ thống: bộ đã niêm phong có tag Slide và DemoScript."),
                ],
                ceilingOnNotMet: CeilingOutcomes.PassWithRevisions,
                description: "⚠ Tên CheckKey của nguồn Industry là đề xuất của nhóm — SRS §5.4 #4."),

            new ClaimSeed("C4",
                ClaimCategories.Condition,
                "Có bảng phân công và minh chứng đóng góp: chênh lệch lớn nhất giữa tỉ lệ khai và tỉ lệ commit ≤ ngưỡng",
                ClaimValueTypes.Number,
                ClaimScopes.Team)
            {
                Comparator = ClaimComparators.Lte,

                // ⚠ Ngưỡng CHƯA CHỐT (SRS §5.4 #4). Để null có chủ ý — xem ghi chú ở R2-05.
                Threshold = null,
                Tolerance = NumberTolerance,
                CeilingOnNotMet = CeilingOutcomes.PassWithRevisions,
                Description = "⚠ Ngưỡng chưa chốt — SRS §5.4 #4. Khung chưa publish được tới khi PM điền.",
                Sources =
                [
                    Manual(ClaimSourcePillars.Internal, hint: "Bảng đóng góp đã được GVHD xác nhận."),
                    Derived(ClaimSourcePillars.Industry, FrameworkCheckKeys.MetricCommitShare,
                        isRequired: false,
                        hint: "Tỉ lệ commit của từng thành viên, không tính commit merge."),
                ],
                StandardRefs = [Ref(GuidanceV13, "§4.3")],
            },

            Condition("C5", "Đủ 4–5 thành viên và tất cả có mặt",
                [
                    Derived(ClaimSourcePillars.External, FrameworkCheckKeys.AttendanceAllPresent,
                        hint: "Dẫn xuất từ điểm danh của buổi: mọi thành viên có mặt hoặc có lý do vắng."),
                ],
                ceilingOnNotMet: CeilingOutcomes.PassWithRevisions,
                standardRefs: [Ref(SyllabusSep490, "Team size: 4–5 members")]),

            // ── Nhóm S · Hai điều kiện cá nhân chỉ có trong syllabus ──────────
            Number("S1", "OGA hiện tại của sinh viên đạt ít nhất 5",
                ClaimComparators.Gte, 5m,
                [
                    Derived(ClaimSourcePillars.Internal, FrameworkCheckKeys.OgaCurrentAverage,
                        hint: "OGA hiện tại của chính sinh viên đó, tính theo BR-36."),
                ],
                scope: ClaimScopes.Individual,
                consequenceScope: ClaimConsequenceScopes.Student,
                ceilingOnNotMet: CeilingOutcomes.Redo,
                tolerance: 0m,
                description: "Hướng dẫn 1.1 KHÔNG nhắc điều kiện này; nó chỉ có trong syllabus, và syllabus "
                    + "là căn cứ cao hơn.",
                standardRefs: [Ref(SyllabusSep490, "Their OGA is less than 5/10")]),

            Number("S2", "Dự ít nhất 80% số buổi họp với GVHD",
                ClaimComparators.Gte, 0.8m,
                [
                    Manual(ClaimSourcePillars.Internal,
                        hint: "GVHD nhập TAY tỉ lệ dự họp. KHÔNG lấy từ điểm danh buổi review — "
                            + "đó là dữ liệu của C5, không phải của S2."),
                ],
                scope: ClaimScopes.Individual,
                consequenceScope: ClaimConsequenceScopes.Student,
                ceilingOnNotMet: CeilingOutcomes.Redo,
                tolerance: 0m,
                description: "Hướng dẫn 1.1 KHÔNG nhắc điều kiện này; nó chỉ có trong syllabus.",
                standardRefs: [Ref(SyllabusSep490, "attend at least 80% of scheduled meetings with their supervisor(s)")]),

            // ── Chín tiêu chí đánh giá theo mức ───────────────────────────────
            Criterion("TC1", "Giới thiệu đồ án, phát biểu bài toán",
                [Manual(ClaimSourcePillars.Internal), Manual(ClaimSourcePillars.External)],
                ceilingOnNeedsRevision: CeilingOutcomes.PassWithRevisions,
                ceilingOnFail: CeilingOutcomes.RetakeDefense2),

            Criterion("TC2", "Kế hoạch và quản trị dự án",
                [
                    Manual(ClaimSourcePillars.Internal),
                    Manual(ClaimSourcePillars.External),

                    // ⚠ Ngưỡng quy đổi số → mức CHƯA CHỐT (SRS §5.4 #4): PassThreshold và
                    // FailThreshold để null, PM điền trước khi publish.
                    Derived(ClaimSourcePillars.Industry, FrameworkCheckKeys.MetricCommitWeekConcentration,
                        isRequired: false,
                        hint: "Tỉ lệ commit rơi vào 3 tuần cuối trước khi niêm phong. "
                            + "⚠ Ngưỡng quy đổi số → mức chưa chốt (SRS §5.4 #4)."),
                ],
                ceilingOnNeedsRevision: CeilingOutcomes.PassWithRevisions,
                ceilingOnFail: CeilingOutcomes.RetakeDefense2,
                guidance: "Toàn bộ commit dồn vào 2–3 tuần cuối sẽ bị đánh giá thấp ở tiêu chí này."),

            Criterion("TC3", "Đặc tả yêu cầu (SRS) khớp sản phẩm",
                [
                    Manual(ClaimSourcePillars.Internal),
                    Manual(ClaimSourcePillars.External),
                    Derived(ClaimSourcePillars.Industry, FrameworkCheckKeys.AiSrsProductMatch,
                        isRequired: false,
                        hint: "AI đối chiếu Report 3 với danh sách màn hình và endpoint trong code."),
                ],
                isCritical: true,

                // Tiêu chí TRỌNG YẾU: hướng dẫn 1.1 §IV nói "chỉ cần một trong ba không ở mức Đạt,
                // nhóm không thể nhận kết luận Được bảo vệ lần 1" — nghĩa là không được cả kết luận
                // 1 lẫn 2, nên rơi xuống RetakeDefense2 ngay ở mức Cần sửa. Đây là SUY LUẬN của
                // nhóm, không phải câu chữ của hướng dẫn (SRS §5.5.5).
                ceilingOnNeedsRevision: CeilingOutcomes.RetakeDefense2,
                ceilingOnFail: CeilingOutcomes.RetakeDefense2),

            Criterion("TC4", "Thiết kế (SDD) khớp mã nguồn",
                [
                    Manual(ClaimSourcePillars.Internal),
                    Manual(ClaimSourcePillars.External),
                    Derived(ClaimSourcePillars.Industry, FrameworkCheckKeys.AiSddCodeMatch,
                        isRequired: false,
                        hint: "AI đối chiếu Report 4 với tên class, bảng và migration trong code."),
                ],
                ceilingOnNeedsRevision: CeilingOutcomes.PassWithRevisions,
                ceilingOnFail: CeilingOutcomes.RetakeDefense2),

            Criterion("TC5", "Kiểm thử",
                [
                    Manual(ClaimSourcePillars.Internal),
                    Manual(ClaimSourcePillars.External),
                    Derived(ClaimSourcePillars.Industry, FrameworkCheckKeys.AiTestReportCredibility,
                        isRequired: false,
                        hint: "AI gắn cờ khi toàn bộ test pass, không có defect nào, hoặc ngày chạy dồn một lúc."),
                ],
                ceilingOnNeedsRevision: CeilingOutcomes.PassWithRevisions,
                ceilingOnFail: CeilingOutcomes.RetakeDefense2),

            Criterion("TC6", "Tài liệu hướng dẫn sử dụng và cài đặt",
                [Manual(ClaimSourcePillars.Internal), Manual(ClaimSourcePillars.External)],
                ceilingOnNeedsRevision: CeilingOutcomes.PassWithRevisions,
                ceilingOnFail: CeilingOutcomes.RetakeDefense2),

            Criterion("TC7", "Hiện thực và demo sản phẩm",
                [Manual(ClaimSourcePillars.Internal), Manual(ClaimSourcePillars.External)],
                isCritical: true,
                ceilingOnNeedsRevision: CeilingOutcomes.RetakeDefense2,
                ceilingOnFail: CeilingOutcomes.RetakeDefense2),

            Criterion("TC8", "Kỹ năng thuyết trình",
                [Manual(ClaimSourcePillars.Internal), Manual(ClaimSourcePillars.External)],
                ceilingOnNeedsRevision: CeilingOutcomes.PassWithRevisions,
                ceilingOnFail: CeilingOutcomes.RetakeDefense2),

            Criterion("TC9", "Hỏi đáp và trách nhiệm cá nhân",
                [Manual(ClaimSourcePillars.Internal), Manual(ClaimSourcePillars.External)],
                scope: ClaimScopes.Individual,

                // Như A1: chấm từng người, CẢ NHÓM chịu hệ quả (BR-35). Hướng dẫn 1.1 §6.2:
                // thành viên không giải thích nổi phần mang tên mình sẽ khiến hội đồng chuyển sang
                // kiểm tra A1 về liêm chính học thuật, và hệ quả áp dụng cho cả nhóm.
                consequenceScope: ClaimConsequenceScopes.Team,
                isCritical: true,
                ceilingOnNeedsRevision: CeilingOutcomes.RetakeDefense2,
                ceilingOnFail: CeilingOutcomes.RetakeDefense2),
        ]);

    // ── Hàm dựng cho gọn ───────────────────────────────────────────────────────

    /// <summary>Một nhận định YesNo — nhóm <see cref="ClaimCategories.Condition"/>.</summary>
    private static ClaimSeed Condition(
        string code,
        string title,
        IReadOnlyList<ClaimSourceSeed> sources,
        string scope = ClaimScopes.Team,
        string consequenceScope = ClaimConsequenceScopes.Team,
        string? ceilingOnNotMet = null,
        string? description = null,
        IReadOnlyList<ClaimStandardRefSeed>? standardRefs = null) =>
        new(code, ClaimCategories.Condition, title, ClaimValueTypes.YesNo, scope)
        {
            Comparator = ClaimComparators.Gte,
            Threshold = 1,
            Tolerance = 0,
            ConsequenceScope = consequenceScope,
            CeilingOnNotMet = ceilingOnNotMet,
            Description = description,
            Sources = sources,
            StandardRefs = standardRefs ?? [],
        };

    /// <summary>Một nhận định Number — nhóm <see cref="ClaimCategories.Condition"/>.</summary>
    private static ClaimSeed Number(
        string code,
        string title,
        string comparator,
        decimal threshold,
        IReadOnlyList<ClaimSourceSeed> sources,
        string scope = ClaimScopes.Team,
        string consequenceScope = ClaimConsequenceScopes.Team,
        string? ceilingOnNotMet = null,
        decimal tolerance = NumberTolerance,
        string? description = null,
        IReadOnlyList<ClaimStandardRefSeed>? standardRefs = null) =>
        new(code, ClaimCategories.Condition, title, ClaimValueTypes.Number, scope)
        {
            Comparator = comparator,
            Threshold = threshold,
            Tolerance = tolerance,
            ConsequenceScope = consequenceScope,
            CeilingOnNotMet = ceilingOnNotMet,
            Description = description,
            Sources = sources,
            StandardRefs = standardRefs ?? [],
        };

    /// <summary>Một tiêu chí chấm theo mức — nhóm <see cref="ClaimCategories.Criterion"/>.</summary>
    private static ClaimSeed Criterion(
        string code,
        string title,
        IReadOnlyList<ClaimSourceSeed> sources,
        string scope = ClaimScopes.Team,
        string consequenceScope = ClaimConsequenceScopes.Team,
        decimal tolerance = 0m,
        bool isCritical = false,
        string? ceilingOnNeedsRevision = null,
        string? ceilingOnFail = null,
        string? guidance = null,
        string? description = null,
        IReadOnlyList<ClaimStandardRefSeed>? standardRefs = null) =>
        new(code, ClaimCategories.Criterion, title, ClaimValueTypes.Level, scope)
        {
            Tolerance = tolerance,
            IsCritical = isCritical,
            ConsequenceScope = consequenceScope,
            CeilingOnNeedsRevision = ceilingOnNeedsRevision,
            CeilingOnFail = ceilingOnFail,
            GuidanceForTeams = guidance,
            Description = description,
            Sources = sources,
            StandardRefs = standardRefs ?? [],
        };

    private static ClaimSourceSeed Manual(string pillar, bool isRequired = true, string? hint = null) =>
        new(pillar, isRequired, ClaimSourceOrigins.Manual, InputHint: hint);

    private static ClaimSourceSeed Derived(
        string pillar,
        string checkKey,
        bool isRequired = true,
        string? hint = null) =>
        new(pillar, isRequired, ClaimSourceOrigins.Derived, checkKey, InputHint: hint);

    private static ClaimStandardRefSeed Ref(string standard, string reference, string? note = null) =>
        new(standard, reference, note);
}

/// <summary>Một khung trong bộ seed của FR-FWK-06.</summary>
/// <param name="Code">Khoá nghiệp vụ cùng với phiên bản. Seeder luôn seed phiên bản 1.</param>
/// <param name="MilestoneType">Một trong bốn loại mốc có khung riêng.</param>
/// <param name="Name">Tên hiển thị.</param>
/// <param name="SourceDocument">Văn bản căn cứ.</param>
/// <param name="Claims">Bộ nhận định, theo đúng thứ tự hiển thị.</param>
public sealed record FrameworkSeed(
    string Code,
    string MilestoneType,
    string Name,
    string? SourceDocument,
    IReadOnlyList<ClaimSeed> Claims)
{
    /// <summary>Seeder luôn nạp phiên bản 1; phiên bản sau do PM tạo qua FR-FWK-05.</summary>
    public const int SeedVersion = 1;
}

/// <summary>Một nhận định trong bộ seed.</summary>
/// <param name="Code">Duy nhất trong khung.</param>
/// <param name="Category"><see cref="ClaimCategories"/>.</param>
/// <param name="Title">Nội dung nhận định.</param>
/// <param name="ValueType"><see cref="ClaimValueTypes"/>.</param>
/// <param name="Scope">Nhận định được ĐÁNH GIÁ ở cấp nào.</param>
public sealed record ClaimSeed(
    string Code,
    string Category,
    string Title,
    string ValueType,
    string Scope)
{
    public string? Description { get; init; }
    public string? GuidanceForTeams { get; init; }
    public string? Comparator { get; init; }
    public decimal? Threshold { get; init; }
    public decimal Tolerance { get; init; }
    public bool IsCritical { get; init; }

    /// <summary>Mức trần ÁP LÊN AI (BR-35).</summary>
    public string ConsequenceScope { get; init; } = ClaimConsequenceScopes.Team;

    public string? CeilingOnNotMet { get; init; }
    public string? CeilingOnNeedsRevision { get; init; }
    public string? CeilingOnFail { get; init; }

    public required IReadOnlyList<ClaimSourceSeed> Sources { get; init; }

    public IReadOnlyList<ClaimStandardRefSeed> StandardRefs { get; init; } = [];
}

/// <summary>Một nguồn bằng chứng trong bộ seed.</summary>
/// <param name="Source"><see cref="ClaimSourcePillars"/>.</param>
/// <param name="IsRequired">
/// <c>false</c> nghĩa là nhận định vẫn tính được khi nguồn này chưa có giá trị (BR-34) — dùng cho
/// nguồn mà hệ thống chưa chắc lấy được số. Analytics và AI đã lên nên nguồn của chúng có dữ liệu
/// thật; còn lại là các metric chất lượng (<c>line_coverage</c>, nhóm SonarQube) chưa được nối.
/// </param>
/// <param name="Origin"><see cref="ClaimSourceOrigins"/>.</param>
/// <param name="CheckKey">Bắt buộc khi <paramref name="Origin"/> là <c>Derived</c>.</param>
/// <param name="PassThreshold">Chỉ Derived + Level: ngưỡng quy số thành <c>Pass</c>.</param>
/// <param name="FailThreshold">… thành <c>Fail</c>.</param>
/// <param name="InputHint">Người ghi nên nhìn vào đâu.</param>
public sealed record ClaimSourceSeed(
    string Source,
    bool IsRequired,
    string Origin,
    string? CheckKey = null,
    decimal? PassThreshold = null,
    decimal? FailThreshold = null,
    string? InputHint = null);

/// <summary>Một dòng của "standards reference register" trong bộ seed (FR-FWK-03).</summary>
public sealed record ClaimStandardRefSeed(string Standard, string Reference, string? Note = null);
