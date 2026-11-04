# BM02 — Báo cáo tự kiểm của nhóm cho Review 2

**Dự án:** FA26SE121 · TriAssess
**Commit được kiểm:** `d7b6b096a996f53b3dda11bdf36bf8c521fae03c` (`d7b6b09`), tag `review-2-submission`, 2026-11-04 11:33 +07
**Ngày lập:** 2026-11-04
**Người lập:** nhóm TriAssess (tự kiểm, không phải nhận xét của hội đồng)

> Báo cáo này là bản tự kiểm nhóm tự nộp. Nguyên tắc viết: **một vấn đề nhóm tự nêu là chấp nhận được; một vấn đề
> reviewer tìm ra sau khi nhóm đã khẳng định là ổn thì không.** Vì vậy mọi phát hiện đều kèm file + dòng hoặc lệnh
> tái lập, và chỗ nào không kiểm chứng được từ repository thì nằm ở mục H chứ không bị bỏ đi.

---

## A. Phạm vi tự kiểm

### A.1 Đầu vào đã đọc

| Hạng mục | Đường dẫn đã đọc | Cách đọc |
| --- | --- | --- |
| Registration form (bản cuối đề xuất, đã gộp Record of Changes) | `docs/review-2/SWP490_FA26SE121_R2_Registration.pdf` | `pdftotext -layout`, đọc toàn văn 412 dòng |
| Report 1 | `docs/Report1_Project_Introduction_v1.4.md` | đọc trực tiếp |
| Report 2 v1.4 | **`docs/Report2_Project_Management_Plan_v1.4.docx`** | **file nhị phân — đã giải nén `word/document.xml` và trích toàn bộ đoạn văn + bảng (413 dòng) trước khi kết luận.** Không suy ra từ bản `.md` v1.3 |
| Report 3 (SRS) | `docs/Report3_Software_Requirement_Specification.md` | đọc + bóc bảng FR/NFR/BR bằng script |
| Report 4 (SDD) + toàn bộ diagram | `docs/Report4_Software_Design_Document.md` | đọc; **36 khối mermaid trong file được đọc như chính các diagram** |
| Database script | `docs/review-2/db-schema-review-2.sql` | bóc `CREATE TABLE` và `CHECK` constraint bằng script |
| Source code | `backend/`, `frontend/` | đọc + grep có mục tiêu + đếm bằng script |

**Lệch đường dẫn so với đề bài — đã nêu đúng chỗ đã đọc:** Report 2 v1.4 **không** nằm ở `docs/review-2/`. File thật là
`docs/Report2_Project_Management_Plan_v1.4.docx` (thư mục `docs/`). Đây là bản v1.4 duy nhất trong repository và là bản
đã dùng. Mọi đường dẫn khác trong đề bài đều tồn tại đúng như ghi.

### A.2 Quyết định phạm vi về các file `.drawio` — **đã loại khỏi phạm vi**

Trong `docs/` có 4 file `.drawio` cùng 4 file tạm `.dtmp`/`.bkp`:

```
docs/TriAssess_Conceptual_ERD_ Diagrams.drawio
docs/TriAssess_Logical_ERD_ Diagrams.drawio
docs/TriAssess_Physical_ERD_ Diagrams.drawio
docs/TriAssesss_System_Architecture_Diagrams.drawio
```

**Chúng là bản làm việc cũ, giữ lại để lưu vết, KHÔNG thuộc bài nộp này và KHÔNG phải nguồn của diagram.** Nhóm
**không đọc** chúng và **không** báo cáo chênh lệch nào so với chúng. Nguồn diagram của bài nộp là các khối mermaid
trong `docs/Report4_Software_Design_Document.md`. Nêu rõ ở đây để reviewer nhìn thấy mấy file `.drawio` trong repository
thì biết vì sao chúng bị loại — **không** phải vì nhóm bỏ sót.

*Hệ quả cần nói thẳng:* vì `.drawio` bị loại mà Report 2 §6.3 lẫn Report 4 §1.3 vẫn khai draw.io là công cụ vẽ
use case / ERD / architecture, chênh lệch đó **vẫn được báo cáo** (E-08) — nhóm báo chênh lệch của *câu trong tài liệu*,
không báo chênh lệch của *nội dung file `.drawio`*.

### A.3 Đã bỏ qua theo yêu cầu

`docs/old/`, `DESIGN.md`, `docs/notes/`, `docs/plans/`, `docs/samples/`.

### A.4 Những gì nhóm **KHÔNG** chạy

| Không chạy | Hệ quả cho báo cáo này |
| --- | --- |
| `dotnet build` | Không khẳng định "build không warning" |
| `dotnet test` | Không khẳng định số test xanh. Chỉ **đếm tĩnh**: 911 `[Fact]` + 35 `[Theory]` trong 82 file test |
| Đo coverage | `NFR-17` (≥ 70% Domain + Application) **không kiểm chứng được** → mục H |
| k6, Playwright | `NFR-01`, `NFR-02`, `NFR-03`, `NFR-16`, `NFR-23` **không kiểm chứng được** → mục H |
| Deploy / staging / restore drill | `NFR-04`, `NFR-11`, `NFR-28` **không kiểm chứng được** → mục H |

Vì vậy mọi phát hiện dưới đây đến từ **đọc tĩnh** tài liệu, schema và code. Defect chỉ phát hiện được khi chạy
(sai số, race, lỗi runtime) nằm ngoài tầm của bản tự kiểm này — nêu ở mục H.

### A.5 Cách đếm (không ước lượng con số nào)

| Con số | Lệnh / script |
| --- | --- |
| 98 FR, 12 module, 85 Must / 12 Should / 1 Could | parse mọi dòng bắt đầu bằng `| FR-` trong Report 3 §3.2–§3.13 |
| 28 NFR, 42 BR, 45 quy tắc *(app)*, 31 mã UC | `grep -oE 'NFR-[0-9]{2}' | sort -u | wc -l` (tương tự cho BR/UC); đếm dòng bảng §2.4 |
| 53 bảng trong script, 70 bảng trong tài liệu | `grep -oE 'CREATE TABLE \[([A-Za-z_]+)\]'` so với 70 dòng bảng SDD §2.3 (12 dòng mang hậu tố `[technical]`) |
| 53 `DbSet<>` | `grep -oE 'DbSet<[A-Za-z]+>' ApplicationDbContext.cs | sort -u` |
| 134 endpoint | `grep -rhoE '\[Http(Get|Post|Put|Patch|Delete)' backend/src/TriAssess.Api/Controllers` |
| 39 placeholder chưa vẽ / 36 mermaid | script phân loại từng placeholder: có `mermaid` hoặc `![` ngay sau hay không |
| Commit theo tác giả / theo tuần | `git shortlog -sne --all`; `git log --all --format='%ad|%an' --date=format:'%Y-W%V'` |

---

## B. Đối chiếu đã khớp

Mục này là căn cứ để tin phần còn lại. Mỗi dòng là một phép kiểm **đã chạy và đã khớp**, kèm cách tái lập.

### B.1 Phạm vi và đếm yêu cầu

1. **98 FR / 12 module / 85 Must — khớp cả ba tài liệu.** Parse bảng FR của Report 3 cho đúng **98** mã duy nhất trong
   **12** module (ACD 9, AI 5, ANL 4, AUTH 6, EVD 8, FWK 7, OBS 11, REG 10, RPT 5, SCH 13, TRI 14, USR 6) và
   **Must 85 / Should 12 / Could 1**. Report 3 dòng 673 tự khai "85 Must, 12 Should and 1 Could" — khớp số đếm được.
   Registration form khai MVP = "79 Must FRs plus the 6 FRs added after Review 1" = 85 — **khớp** số Must đếm được.
2. **Mọi FR đều có actor.** 98/98 dòng FR có ô Actor không rỗng; 29 tổ hợp actor khác nhau, dùng đúng bộ viết tắt khai
   ở Report 3 dòng 673 (ADM, PM, LEC, SUP, REV, CHR, SEC, CNC, LDR, MEM, SYS, All).
3. **Mọi NFR đều có phương pháp kiểm chứng.** 28/28 dòng NFR có ô *Verification Method* không rỗng.
4. **42 BR và 45 quy tắc *(app)* — khớp.** Report 3 §5.1 có đúng 42 dòng `BR-`; SDD §2.4 có đúng 45 dòng quy tắc.
   Report 2 Record of Changes v1.3 khai "98 FR, 70 tables, 45 application-enforced rules" — khớp số đếm được.
5. **31 mã use case, 29 use case còn hiệu lực — khớp.** `UC-D01`…`UC-D31` xuất hiện đủ 31 mã; Report 2 §1.1 khai
   "29 user-goal use cases ... (31 use case codes, two of them retired)" — khớp.
6. **Out of scope khớp ba tài liệu.** Registration §3.2 b, Report 1 §6.2 và Report 2 §1.1 cùng loại trừ: môn khác,
   repository ngoài GitHub, LMS, plagiarism-as-a-service, AI/analytics tự ra quyết định hoặc tự sinh điểm.

### B.2 Tầng dữ liệu — đây là phần khớp chặt nhất của bài nộp

7. **70 bảng ở SDD §2.3 ↔ 70 entity ở Logical ERD — khớp tuyệt đối.** Bảng §2.3 đánh số liên tục **1…70** không thiếu
   số nào; tập tên bảng ở §2.3 **bằng đúng** tập entity bóc ra từ 16 khối `erDiagram` (§2.1 Figure 4–8 và
   §3.14.1–§3.14.11). Hiệu hai tập theo cả hai chiều = **rỗng**.
8. **Không có bảng nào trong script mà thiếu ở ERD.** `{53 bảng của script} − {70 entity của ERD} = ∅`. Nghĩa là chiều
   "bảng tồn tại mà tài liệu không có" **sạch** — toàn bộ chênh lệch nằm ở chiều ngược lại và là việc chưa làm (D-01),
   không phải schema đi trước tài liệu.
9. **Script khớp code.** Script chứa đủ **12/12** migration có trên đĩa (`InitialAuthSchema` … `UsrPermissionReport`),
   và **53 bảng nghiệp vụ** của script = **53 `DbSet<>`** của `ApplicationDbContext.cs`. Không có bảng mồ côi, không có
   `DbSet` không có bảng.
10. **`__EFMigrationsHistory` được xử lý đúng** — script là bản idempotent (`IF NOT EXISTS ... MigrationId`), nên chạy
    lại không sinh trùng; đúng `C-3` (schema chỉ đổi qua migration).

### B.3 Phân quyền hai lớp (`NFR-05`) — đã có cả case allow và case deny

11. **Pipeline đúng thứ tự khai ở `docs/api/README.md` §1.6**: `UseAuthentication` → `AccountGateMiddleware` →
    `UseAuthorization`, dựng ở `backend/src/TriAssess.Api/Program.cs`.
12. **Guard là một service duy nhất**, không bị viết lại từng chỗ: `IAssignmentGuard` được tham chiếu ở **24 file**
    trong `backend/src/TriAssess.Application` (`grep -rl 'IAssignmentGuard|assignmentGuard'`).
13. **Có test cho case deny ở mọi module đã hiện thực**: **31** assertion `HttpStatusCode.Forbidden` và **36** assertion
    theo mã lỗi (`"FORBIDDEN_ROLE"` 15 + `"FORBIDDEN_ASSIGNMENT"` 5 + `ErrorCodes.ForbiddenRole` 14 +
    `ErrorCodes.ForbiddenAssignment` 2) trong `backend/tests/TriAssess.Api.IntegrationTests`, trải trên
    `AuthorizationLayerTests`, `AcdEndpointTests`, `RegEndpointTests`, `FwkEndpointTests`, `SchEndpointTests`,
    `EvdEndpointTests`, `UsrEndpointTests`, `UsrPermissionReportEndpointTests`.
    *Ghi chú về cách kiểm:* lần grep đầu chỉ tìm chuỗi `"FORBIDDEN_"` nên tưởng FWK/SCH/EVD không có test deny; thực tế
    ba file đó dùng hằng `ErrorCodes.ForbiddenRole`. Đã đếm lại — **có đủ**.
14. **Ba mã 403 được tách đúng** (`FORBIDDEN_ROLE` · `FORBIDDEN_ASSIGNMENT` · và mã trước judgment lock), khớp
    `docs/api/README.md` §1.6 và `NFR-05`.

### B.4 `NFR-21` — không hard-code ngưỡng: đã kiểm riêng vì SRS nêu đây là dấu hiệu phải soi trước nhất

15. **Giờ slot KHÔNG hard-code.** `NFR-21` nêu `"07:00"` trong code là dấu hiệu vi phạm. Có thật một hằng
    `new TimeOnly(7, 0)` tại `backend/src/TriAssess.Domain/Scheduling/SlotCalendar.cs:50`, **nhưng** đây là
    `SlotTemplateSeed` — chỉ dùng cho EF `HasData` (`SchedulingConfigurations.cs:24`), demo seeder và test. Đường sinh
    slot thật đọc từ bảng: `GenerateTimeSlotsCommand.cs:73` truy vấn `db.DailySlotTemplates`, và Admin sửa được qua
    `SlotTemplatesController` (5 endpoint). **Kết luận: không vi phạm `NFR-21`.**
16. **Không có literal giờ dạng chuỗi nào trong code**: `grep -rnE '"[0-2][0-9]:[0-5][0-9]"' backend/src --include=*.cs`
    → **0 kết quả**.
17. **Hằng số còn lại, nêu trước để reviewer không phải tự tìm:** `ReviewSession.CampusUtcOffset = TimeSpan.FromHours(7)`
    (`backend/src/TriAssess.Domain/Scheduling/ReviewSession.cs:124`) là múi giờ cơ sở, cố định trong code. Nó **không**
    thuộc danh mục `NFR-21` liệt kê (ngưỡng, mức trần, giờ slot, trọng số, thành phần hội đồng) và không phải quy tắc
    đổi theo kỳ, nên nhóm **không** xếp nó thành khiếm khuyết — nhưng nêu ra ở đây vì nó là hằng số thời gian duy nhất
    còn lại trong Domain.

### B.5 Quy tắc nghiệp vụ đã hiện thực — kiểm mẫu

18. **`BR-26` (4–7 demo workflow) hiện thực đầy đủ và đúng chỗ.**
    `backend/src/TriAssess.Application/Registration/Common/DemoWorkflowFreezeCheck.cs` là **cửa duy nhất**, dùng chung
    bởi `GET .../demo-workflows` và `POST .../demo-workflows/freeze` — nên màn hình và lệnh chốt không bao giờ trả lời
    khác nhau. Kiểm đủ: ≥ 4 (`MinWorkflows = 4`), ≤ 7 (`MaxWorkflows = 7`), **ít nhất một workflow có nhánh ngoại lệ**
    (`HasExceptionBranch`), và không workflow nào rỗng use case. Phủ main actor để ở mức **cảnh báo**, có ghi lý do tại
    chỗ (tên actor là chữ người gõ nên so khớp không đủ chắc để từ chối lệnh chốt) — khớp đúng câu "cảnh báo nếu thiếu"
    của `BR-26` ở Report 3 dòng 1326.
19. **`FrameworkEditGuard` là cửa duy nhất ép `BR-21`**, và `FrameworkPublishPreflight` dùng chung bởi endpoint
    preflight lẫn command publish — hai bên không lệch được.
20. **Audit interceptor tồn tại** (`backend/src/TriAssess.Infrastructure/Persistence/Interceptors/AuditLogInterceptor.cs`),
    đúng `NFR-13` và đúng câu "không có bảng `*_History`" ở SDD §2 Design Conventions.
21. **Envelope response thống nhất**: cả **18** controller kế thừa `ApiControllerBase`; không controller nào tự dựng
    envelope — khớp `docs/api/README.md` §1.3.

### B.6 Diagram đã vẽ và đã nhất quán

22. **Architecture diagram tồn tại và từng khối đều được giải thích.** Figure 1 là một khối `flowchart TB` thật
    (Report 4 dòng 30–88), và ngay sau đó là **7 mục giải thích** (1 Client Layer … 7 External Systems) phủ đúng từng
    khối trong hình, kể cả provided/required interface giữa các tầng.
23. **13 state machine diagram đã vẽ bằng mermaid** (Figure 47–59), tên state **đúng từng chữ** với giá trị lưu trong
    DB. Kiểm chéo: với 12 cột `Status` có `CHECK ... IN (...)` trong script SQL, mọi giá trị của 8 cột thuộc entity
    nghiệp vụ chính đều xuất hiện nguyên văn trong diagram tương ứng.
24. **11 trong 13 state machine có trạng thái kết thúc đầy đủ** — script tính state không có cung ra: Figure 47, 48, 49,
    50, 51, 54, 55, 56, 57, 58, 59 đều có `[*]` và **không** state nào bị treo. (Hai ngoại lệ ở E-14.)
25. **4 activity diagram đã vẽ có swimlane thật theo vai**: Figure 60 (6 lane: Program Manager, Lecturer, Student
    Leader, Platform, Council, Supervisor), 61 (4 lane), 62 (3 lane), 63 (4 lane) — mỗi lane là một `subgraph` chứa bước
    của đúng vai đó, và Figure 61 + 63 có nhánh quyết định (`{"Infeasible?"}`, nhánh `advisory milestone`).
26. **Luồng của Figure 61 (Scheduling) và Figure 62 (Evidence & Sealing) có cả hiện thực và test.**
    Hiện thực: `SchedulingController` + `RoundSchedulingController` (21 endpoint), `SubmissionsController` (8 endpoint),
    job `SubmissionSealingService`. Test: `backend/tests/TriAssess.Application.UnitTests/Scheduling/` (7 file, gồm
    `Phase1SchedulerTests`, `ScheduleRulesTests`, `SchedulePublishTests`) và `Evidence/SubmissionSealingTests.cs`,
    `Evidence/SubmissionLifecycleTests.cs`, cộng `SchEndpointTests.cs` + `EvdEndpointTests.cs`.
27. **Bảng Technology / DevOps / Deployment Environments đều có và điền đủ** (SDD §1.3 13 dòng công nghệ + 5 dòng
    DevOps; §1.4 ba môi trường Local/Staging/Production) — về *hình thức* `R2-08` đủ; phần nội dung chưa đúng thực tế
    nằm ở E-03 và E-16.
28. **Mục AI Usage Declaration có trong Report 2 v1.4** — §7 với §7.1 *Assistants Used and Extent of Use*,
    §7.2 *Rules the Team Applied*, §7.3 *Uses Excluded*, và nói rõ nó tách khỏi AI assessment service của sản phẩm.
    Record of Changes ghi đúng dòng 04/11/2026 cho thay đổi này.

### B.7 Kiến trúc so với code

29. **Clean Architecture 4 project đúng `C-1`**: `TriAssess.Domain`, `TriAssess.Application`, `TriAssess.Infrastructure`,
    `TriAssess.Api` — đúng 4 `.csproj` trong `backend/src` cộng 2 project test.
30. **Chiều phụ thuộc đúng**: `TriAssess.Api.csproj` chỉ tham chiếu `Application` + `Infrastructure`; `Domain` không
    tham chiếu package nào.
31. **Frontend đúng công nghệ khai báo**: `frontend/package.json` có `react@18.3.1`, TypeScript, Vite, 185 file trong
    `frontend/src` — khớp "React 18 + TypeScript (Vite)" ở SDD §1.2 và §1.3.

---

## C. Khiếm khuyết (Defect)

Chỉ **một** phát hiện đạt đúng định nghĩa Defect (code hoặc schema sai so với chính đặc tả của nó, và đang sai hôm nay).
Nhóm nói thẳng con số này: phần đã hiện thực nhìn chung khớp đặc tả, và vì nhóm **không chạy test** (mục A.4) nên các
Defect chỉ lộ khi chạy không nằm trong tầm bản tự kiểm này — xem mục H.

### C-01 · Medium · `R2-08` · GitHub được xác thực bằng personal access token tĩnh, không phải GitHub App

**Đặc tả nói gì.** `NFR-20` (Report 3 dòng 1273): *"GitHub integration through a GitHub App"*, phương pháp kiểm chứng
*Code review*. Report 3 §4.1 Interface 2: *"GitHub API (through a GitHub App)"*. Report 3 `A-2`: *"Teams ... can install
the GitHub App"*. SDD §1.3 dòng Repository data: *"GitHub App (REST and GraphQL APIs)"*. SDD §1.5: *"GitHub App client"*.
Report 2 WBS **7.1**: *"Register the team GitHub repository and verify access through the GitHub App"*. Registration form
§3.2 e: *"GitHub App"*.

**Repository cho thấy gì.** `backend/src/TriAssess.Infrastructure/Evidence/GitHubRepositoryClient.cs:79-82` gắn
`new AuthenticationHeaderValue("Bearer", _options.AccessToken)` — một token tĩnh. Chính file đó, dòng 51–53, ghi:
*"⚠ Xác thực bằng một token tĩnh, chưa phải GitHub App"*. `appsettings.Example.json:179-184` hướng dẫn điền
*"personal access token (scope `repo:status` + `public_repo`, hoặc `repo` ...)"* và ghi *"⚠ GitHub App — thứ FR-EVD-07
nói tới — chưa được cấu hình"*.

**Root cause.** Module EVD được làm trong TP3 trước khi có GitHub App đăng ký; code hoãn việc này bằng comment trỏ tới
*"SRS §5.3 #29"*. Nhưng danh mục Open Issues của Report 3 nay ở **§5.4** và chỉ còn **#1–#11**, trong đó #11 chỉ gồm
*anonymisation of identifiers · data retention period · verification that a GitHub username belongs to the student* —
**không** có việc cấu hình GitHub App. Lời hoãn mất chỗ neo, nên `NFR-20` hiện không được thoả và không còn việc mở nào
che cho nó.

**Vì sao là Defect chứ không phải Planned hay Open-issue.** Không phải Planned vì WBS 7.1 nằm trong TP3 và module EVD đã
xong, tức đã quá hạn; không phải Open-issue vì §5.4 không còn mục nào cho nó (xem thêm ghi chú cuối mục F).

**Hệ quả thực tế.** Repository riêng tư của nhóm chỉ đọc được nếu token tĩnh tình cờ có quyền trên đó; không có
installation token theo từng nhóm, nên phép *access check* của `FR-EVD-07` không phản ánh quyền thật của từng nhóm.

**Remediation (nhỏ nhất).** Thay phần dựng header trong
`backend/src/TriAssess.Infrastructure/Evidence/GitHubRepositoryClient.cs` bằng một provider sinh installation token từ
App ID + private key, giữ nguyên hợp đồng `IGitHubRepositoryClient` nên không module nào khác phải sửa. **Xếp vào TP5**
(Report 2 phase P4, cùng WBS 10.1 — đồng bộ commit/PR cũng cần rate limit của App); nếu GVHD chốt giữ PAT tới hết kỳ thì
sửa `NFR-20` ở Report 3 thay vì sửa code.

---

## D. Khoảng cách theo kế hoạch (Planned)

Mọi dòng dưới đây **không phải khiếm khuyết**: Report 2 §2.1 (bảng Phases) và §1.1 (WBS) xếp chúng vào iteration chưa
tới. Quy chiếu TP của registration form ↔ phase của Report 2: **TP4 = Iteration 2 = phase P3 (tuần 9–11)**;
**TP5 = Iteration 3 = phase P4 (tuần 11–13)**; TP6 = P5 + P6 (tuần 13–15).

| ID | Nặng | Claim | Hiện trạng trong repository | Iteration | WBS |
| --- | --- | --- | --- | --- | --- |
| **D-01** | High | `R2-04` | **17 trong 70 bảng chưa có trong `db-schema-review-2.sql`** (script có 53 bảng nghiệp vụ): TRI 7 (`ClaimResults`, `MilestoneDecisions`, `DecisionApprovals`, `DecisionStudentOutcomes`, `ActionItems`, `MilestoneCarryOvers`, `DefenseScoreAggregates`), AI 3 (`AiAssessmentRuns`, `AiClaimResults`, `AiFindings`), ANL 5 (`AnalyticsSnapshots`, `MetricValues`, `MetricDefinitions`, `RepoCommits`, `RepoPullRequests`), OBS 1 (`DefenseScores`), RPT 1 (`Notifications`). Chiều ngược lại sạch (B.8) | TP4 (TRI, OBS) · TP5 (AI, ANL, RPT) | 8–12 |
| **D-02** | High | `R2-07` | **3 trong 6 luồng nghiệp vụ chính chưa hiện thực.** Figure 63 (Council Session, blind-then-reveal), Figure 64 (Decision, Approval and Publication), Figure 65 (Revision Follow-up and Transfer to Council 2) chưa có code. Figure 60 (Common Procedure) mới chạy được nửa đầu — từ bước *Record judgments* trở đi chưa có. Bằng chứng: không có `ObservationsController` hay `TriangulationController`; `backend/src/TriAssess.Application/Observations/` **chỉ có** `Common/ObservationDtos.cs` | TP4 | 8.4, 8.8, 11.6, 11.8, 11.9, 11.11 |
| **D-03** | Medium | `R2-03` | **Khối trong architecture diagram chưa có code**: *SignalR session hub* (Figure 1 + Figure 3 + SDD §1.3 dòng Real-time) — `grep -rn 'SignalR' backend/src --include=*.cs` trả **0 kết quả** và `TriAssess.Api.csproj` không tham chiếu package SignalR nào; *Analytics Engine* và *AI Assessment Service* (khối Platform modules của Figure 1) — không có thư mục tương ứng trong Infrastructure. Frontend **đã** khai `@microsoft/signalr@10.0.11` ở `package.json` nhưng `grep -rn 'signalr|HubConnection' frontend/src` = 0 — dependency có trước, hub chưa có | TP4 (SignalR, `FR-OBS-11`) · TP5 (ANL, AI) | 8.9, 9.x, 10.x |
| **D-04** | Medium | `R2-03` | **4 trong 12 module sub-package chưa tồn tại.** SDD §1.2 khai Application và Domain mỗi bên chứa 12 sub-package; `ls backend/src/TriAssess.Application` cho thấy không có `Ai`, `Analytics`, `Triangulation`, `Reporting` | TP4 (Triangulation) · TP5 (Ai, Analytics, Reporting) | 9, 10, 11, 12 |
| **D-05** | Medium | `R2-08` | **Ba adapter ngoài chưa có.** Email: `backend/src/TriAssess.Infrastructure/Email/` chỉ có **`LoggingEmailSender.cs`** — ghi nội dung vào log, không gửi SMTP, trong khi SDD §1.3 khai *"SMTP service over TLS"* và Report 3 §4.1 Interface 6 khai SMTP. SonarQube reader và LLM adapter: không có file nào trong Infrastructure. **6 trong 7 loại background job** ở SDD §1.5 chưa có — chỉ `SubmissionSealingService` tồn tại (`grep -rln 'BackgroundService|IHostedService' backend/src`) | TP5 (SonarQube, LLM, snapshot) · `FR-RPT-04` cho email thật | 9.2, 10.1, 10.2, 12.3 |
| **D-06** | Medium | `R2-10` | **Không có user manual và không có Software Test Document.** `find docs -iname '*manual*' -o -iname '*user*guide*' -o -iname '*test*'` → **rỗng**. Nên chuỗi *workflow → activity diagram → test case → user manual* của `R2-10` đứt ở hai mắt cuối | TP6 (phase P5, tuần 13–14) | — (Report 2 §3 Deliverables) |
| **D-07** | Medium | `R2-06` | **18 trong 45 quy tắc *(app)* chưa ép được**, vì mỗi quy tắc đó tham chiếu ít nhất một bảng chưa có trong schema: quy tắc #13, 14, 15, 18, 20, 22, 23, 25, 26, 29, 30, 31, 32, 34, 35, 36, 37, 38 (script đối chiếu tên bảng ở cột *Tables* của SDD §2.4 với tập `CREATE TABLE`). 27/45 còn lại ép được ngay | TP4 (TRI, OBS) · TP5 (AI, ANL) | 8, 9, 10, 11 |
| **D-08** | Low | `R2-06` | **Code Domain của OBS đã có nhưng chưa có test.** `backend/src/TriAssess.Domain/Observations/ObservationRules.cs` chứa thuật toán `DemoTransactionCheck.Select(...)` và `IndividualEligibilityReasons`; `grep -rln 'ObservationRules|ClaimObservation' backend/tests` → **0 file**, và không có thư mục `Observations` trong `backend/tests/TriAssess.Application.UnitTests`. `NFR-17` đòi mỗi quy tắc *(app)* một test, nên file này đang nợ test | TP4 | 8.5, 8.8 |
| **D-09** | Low | `R2-07` | **Chốt danh sách demo workflow còn là thao tác tay.** `BR-26` và SDD §2.4 quy tắc #12 nói danh sách *"frozen when the Review 2 decision is published"*; hiện `FreezeDemoWorkflowsCommand` chỉ chạy khi leader/GVHD gọi, vì chưa có bảng `MilestoneDecisions` để bắt sự kiện công bố | TP4 | 11.8 |
| **D-10** | Low | `R2-08` | **File storage chỉ có bản đĩa cục bộ** — `FileSystemArtifactStore.cs`, `FileSystemGeneratedReportStore.cs`; object storage của môi trường Production (SDD §1.4) chưa có. Đúng với câu *"local disk in development; object storage in deployment"* nên là việc của bước deploy | TP6 | — |

---

## E. Sai lệch tài liệu (Doc-gap)

### E-01 · High · `R2-03` `R2-04` `R2-06` `R2-07` `R2-11` `R2-12` · Bản `.docx` của Report 4 không có 25 diagram mà bản `.md` có

**Tài liệu nói gì.** Report 4 §3 khai *"Each feature has a class diagram ... Section 3.12 gives the state machine diagrams
of every entity with a status, and Section 3.13 the activity diagrams of the main business flows."*

**Repository cho thấy gì.** Hai định dạng của cùng Report 4 **lệch nhau 25 diagram**:

| Định dạng | Commit cuối | `[Diagram placeholder – to be drawn]` | Diagram thật |
| --- | --- | --- | --- |
| `docs/Report4_Software_Design_Document.docx` | `6e7abd8`, **2026-11-02 23:46** | **64** | 2 ảnh PNG trong `word/media/` |
| `docs/Report4_Software_Design_Document.md` | `864cdae`, **2026-11-04 01:17** | **39** | **36 khối mermaid** + 2 ảnh |

Commit `864cdae` (`git diff afe0a27 864cdae -- docs/Report4_Software_Design_Document.md`, +465 dòng) là nơi 25 diagram
được thêm vào bản `.md` và nhãn placeholder được bỏ **chỉ ở những hình đã vẽ**. Bản `.docx` ra đời **trước** commit đó
nên **không có** architecture diagram, package diagram, deployment diagram, 5 logical ERD, 13 state machine và 4 activity
diagram. Reviewer mở bản `.docx` sẽ thấy Report 4 **không có diagram nào** ngoài 2 ảnh.

Để so sánh: Report 3 **không** bị lỗi này — bản `.docx` và bản `.md` đều có đúng **7** placeholder, và bản `.docx` có 9 ảnh.

**Bản nào sẽ mang bản sửa.** Report 4 bản kế tiếp: xuất lại `.docx` từ `.md` tại đúng commit nộp, và thêm một dòng
Record of Changes cho lần 04/11 (hiện dòng cuối là 01/11, xem E-18). Đây đúng là phép kiểm mà Report 2 §6.1 tự đặt ra
(*"the versions submitted to the university are exported to the required office formats from that source"*) nhưng chưa có
chỗ chứa — xem E-19.

### E-02 · High · `R2-04` · Physical ERD chưa được vẽ, nên ERD không đủ ba mức

**Tài liệu nói gì.** Report 4 §2 mở đầu: *"The conceptual ERD is in Report 3; this section gives the logical and physical
levels"*. §2.2 mô tả 5 hình Physical ERD với đủ cột, kiểu dữ liệu, PK/FK/UNIQUE.

**Repository cho thấy gì.** Cả **5** hình của §2.2 — Figure 9, 10, 11, 12, 13 (Report 4 dòng 477, 481, 485, 489, 493) —
mang `[Diagram placeholder – to be drawn]` và **không** có khối mermaid hay ảnh nào theo sau. Script phân loại từng
placeholder xác nhận cả 5 là `NOT DRAWN`. Mức conceptual (Report 3, 5 hình mermaid) và mức logical (Report 4, 16 hình
mermaid) **có**; mức physical **không có hình nào**.

**Bản nào sẽ mang bản sửa.** Report 4 bản kế tiếp. Nội dung để vẽ đã có sẵn: `docs/review-2/db-schema-review-2.sql` chứa
đủ kiểu dữ liệu, PK, FK và UNIQUE của 53 bảng đã migrate, nên 5 hình này sinh được từ script thay vì vẽ tay.

### E-03 · High · `R2-08` · Toàn bộ CI được khai là đang chạy, nhưng repository không có một file cấu hình CI nào

**Tài liệu nói gì.** Report 2 §6.2, viết ở thì hiện tại như một kiểm soát đang hiệu lực: *"A pull request needs a green
pipeline - build, analyzers, unit tests, coverage at or above 70% on Domain and Application, architecture tests, code
quality gate, secret scan"*; *"the pipeline runs a secret scan on every push"*; *"The CI pipeline is filtered by path"*.
§6.3 dòng Version Control: *"GitHub Actions for CI and CD"*; dòng Deployment server: *"Docker and Docker Compose for a
one-command local environment"*. SDD §1.3 bảng DevOps, dòng Continuous integration, liệt kê đúng các cổng đó. Report 2
§2.2 còn khai *"Architecture tests assert the layer boundaries ... so a design violation fails the build"*. Và **bốn NFR
lấy CI làm phương pháp kiểm chứng**: `NFR-08` (*Secret scanning in CI*), `NFR-17` (*CI quality gate*), `NFR-18` (*CI*),
cùng `NFR-19` (*docker compose up*).

**Repository cho thấy gì.**

```
ls -la .github                                              → NO .github
find . -name '*.yml' -o -name '*.yaml'  (trừ node_modules)  → 0 kết quả
find . -iname 'docker-compose*' -o -iname 'Dockerfile*'     → 0 kết quả
grep -rln -i 'architecture|NetArchTest|layer boundar' backend/tests → 0 file
```

Không có GitHub Actions, không có Dockerfile, không có `docker-compose.yml`, và **không có architecture test nào**.

**Vì sao là Doc-gap chứ không phải Defect hay Planned.** Không phải Defect vì không có dòng code nào sai — thứ sai là
câu trong tài liệu. Không phải Planned vì Report 2 phase **P1 (tuần 3–5)** đã xếp *"CI pipeline"* vào nội dung phase với
cổng là Review 1, tức đã quá hạn hai phase; và §6.2 không viết ở thể tương lai mà viết như việc đang diễn ra.

**Bản nào sẽ mang bản sửa.** Hai việc tách nhau: (a) Report 2 bản kế tiếp đổi §6.2/§6.3 và SDD §1.3 sang trạng thái
thật, hoặc (b) thêm `.github/workflows/` + `docker-compose.yml` để câu đang viết thành đúng. Nhóm đề xuất (b) cho build +
unit test + secret scan trong TP4 vì bốn NFR phụ thuộc vào nó, và (a) cho coverage gate + architecture test + code
quality gate nếu TP4 không kịp.

### E-04 · High · `R2-05` · Không có contribution table tuần 1–8, và commit history không chứng thực được một thành viên

**Yêu cầu của claim.** `R2-05`: *"Contribution table weeks 1-8 matches the evidence"*.

**Repository cho thấy gì.**

1. **Không có contribution table tuần 1–8 trong bất kỳ đầu vào review nào.** Report 2 §4 là ma trận trách nhiệm D/R/S/I
   theo hạng mục (29 dòng), **không** phải bảng đóng góp theo tuần. Report 1 không có. Registration form không có.
   `docs/SWP490_R2_BM04_Review2-Document/SWP490_R2_BM04_Review2_Commitment_1.docx` là **template trắng** — đã trích
   text, mọi ô bảng rỗng và `grep -c -i 'triassess|FA26SE121'` = **0**. (Ghi nhận công bằng: chính BM04 nói nó được điền
   *"within 3 working days after Review 2"*, nên việc nó trắng **trước** Review 2 là đúng quy trình.)
2. **Bằng chứng commit của repository lệch với phân công của Report 2 §4.** `git shortlog -sne --all` trên toàn bộ ref
   (gồm cả `remotes/origin/*`):

   | Tác giả | Commit |
   | --- | --- |
   | Le Tran Bao Duy | 64 |
   | Lê Giang (2 identity) | 53 + 11 = 64 |
   | PhatTruong1010 (Trương Hoàng Phát) | 10 |
   | Quốc Phong (Đỗ Hoàng Quốc Phong) | 4 |
   | **Trương Gia Kiệt (SE182356)** | **0** |

   Trong khi Report 2 §4 giao cho Trương Gia Kiệt **51 man-days** (*"observations and reporting 51"*) và **7 dòng "D"**:
   Report 3 use case model, module OBS, module RPT, frontend shell + shared API client, session screen,
   unit/integration tests + CI quality gate, Software Test Document.

**Điều phải nói cho công bằng, không được bỏ.** Đóng góp của thành viên này **có** trong tài liệu: Record of Changes của
**Report 1** (v1.3, v1.4), **Report 2** (v1.2, v1.3), **Report 3** (29/10) và **Report 4** (01/11) đều ghi *In charge:
Trương Gia Kiệt*. Nghĩa là công việc tồn tại nhưng **được người khác commit**, nên `git` không phản ánh được — và vì
không có contribution table nào, không có chỗ nào đối chiếu hai nguồn đó. Đây đúng là loại vấn đề mà sản phẩm TriAssess
được thiết kế để phát hiện (`FR-ANL-03`, claim *contribution*), nên nhóm nêu ra trước.

**Bản nào sẽ mang bản sửa.** Một contribution table tuần 1–8 bổ sung cho bài nộp Review 2, với cột "bằng chứng" trỏ tới
commit SHA **hoặc** dòng Record of Changes của tài liệu, để công việc tài liệu không bị mất dấu. Và từ TP4, mỗi người
commit phần của mình (xem E-10).

### E-05 · High · `R2-01` `R2-02` · Report 2 v1.4 §1.1 vẫn dùng mốc 92 FR mà registration v1.2 đã thay

**Tài liệu nói gì.** Registration form v1.2, phần Record of Changes (BM03), ghi rõ nội dung **cũ** bị thay là
*"MVP: the 79 Must FRs of Functional Requirements v2.4 (92 FRs, 12 modules ...) plus 6 FRs added after Review 1"*, nội
dung **mới** là *"out of the 98 FRs in 12 modules specified in Report 3 (SRS). The 6 requirements added after Review 1
are counted inside the 98-FR baseline instead of being stated as an addition to a 92-FR baseline"*, lý do
*"FR counts reconciled across Report 2 v1.3 and Report 3 during Iteration 1"*, tham chiếu *"Report 2 v1.3 §I"*.
Và Report 2 Record of Changes dòng 01/11/2026 (v1.3) tự khai: *"Use case, functional requirement, table and rule counts
aligned with Report 3 and Report 4 (29 use cases, **98 FR**, 70 tables, 45 application-enforced rules)"*.

**Repository cho thấy gì.** Câu mở đầu §1.1 của **Report 2 v1.4** vẫn là:

> *"The work breakdown below is derived from the project's own requirement baseline: **92 functional requirements** over
> 12 modules (**Functional Requirements v2.4**), 79 of them with Must priority, plus six requirements added after
> Review 1 ..."*

Tức đúng công thức "92 + 6 trên nền v2.4" mà registration v1.2 ghi là nội dung **cũ**. Tài liệu còn tự mâu thuẫn bên
trong: bảng Phases ở §2.1, phase P1, viết *"SRS with acceptance criteria (**98 FR**, 42 BR, 28 NFR)"*. Dòng Record of
Changes v1.4 ghi *"No other section changed"* — nên §1.1 không được rà lại ở v1.4.

Số học thì không sai (92 + 6 = 98, và 79 + 6 = 85 Must đúng bằng số đếm được ở B.1); **cái sai là mốc được viện dẫn**:
§1.1 neo vào *Functional Requirements v2.4*, còn registration v1.2 neo vào *Report 3 (SRS)*. Đây là chênh lệch mà
reviewer đọc BM03 rồi mở Report 2 sẽ thấy ngay.

**Bản nào sẽ mang bản sửa.** Report 2 v1.5: viết lại câu mở đầu §1.1 theo đúng công thức của registration v1.2, và thêm
dòng Record of Changes. Không chỉ số nào khác phải đổi.

### E-06 · Medium · `R2-02` · Report 1 v1.4 dẫn registration version 1.1 trong khi bài nộp là v1.2

**Tài liệu nói gì.** `docs/Report1_Project_Introduction_v1.4.md` §1.1, dòng cuối:
*"Registration form: Capstone Project Register FA26SE121, **version 1.1, dated 14/10/2026**"*.

**Repository cho thấy gì.** Registration form của bài nộp Review 2 là **version 1.2, dated 04/11/2026**
(`docs/review-2/SWP490_FA26SE121_R2_Registration.pdf`, bảng Record of Changes dòng 1.2 và mục 4 *"Version 1.2 updates
version 1.1 (14/10/2026)"*). Report 1 v1.4 được sửa ngày 01/11 theo Record of Changes của nó, tức **trước** khi v1.2 ra
đời 04/11, và không có dòng nào cập nhật sau đó.

**Bản nào sẽ mang bản sửa.** Report 1 v1.5 — sửa đúng một dòng ở §1.1 và thêm dòng Record of Changes.

### E-07 · Medium · `R2-06` · `Teams.Status` và `Terms.Status` có trong schema và Domain nhưng không có trong state machine nào

**Tài liệu nói gì.** Report 3 §3 *Entity States* (dòng 653): *"The status values below are the business states of the main
entities; the state machine diagrams of Report 4 use exactly the same names. **Every state transition has an owning
function.**"* SDD §2.4 (dòng 574): *"The status values stored in the database **are exactly** the states of the state
machine diagrams in Section 3.12, and **every transition has an owning function**."* SDD §3.12: *"**One** state machine
diagram is drawn for **every** main entity with a status."*

**Repository cho thấy gì.** Script SQL có **12** cột `Status` với `CHECK ... IN (...)`; bảng *Entity States* của Report 3
có 15 dòng và SDD §2.4 có 16 dòng — nhưng **4 cột không xuất hiện ở bảng nào và không có state machine nào**:

| Cột trong schema | Giá trị | Dòng trong `db-schema-review-2.sql` | Ở SRS *Entity States*? | Ở SDD §2.4? | State machine? |
| --- | --- | --- | --- | --- | --- |
| `Terms.Status` | `Upcoming` · `Active` · `Closed` | 614 | **không** | **không** | **không** |
| `Teams.Status` | `Active` · `Suspended` · `Completed` | 785 | **không** | **không** | **không** |
| `ImportBatches.Status` | `Processing` · `Completed` · `Failed` | 682 | không | không | không |
| `ScheduleRuns.Status` | `Running` · `Succeeded` · `Infeasible` · `Failed` | 1582 | không | không | không |
| `GeneratedReports.Status` | `Queued` · `Running` · `Succeeded` · `Failed` | 2475 | không | **có** | **không** |

`TERM` và `TEAM` là **entity chính** — cả hai nằm trong Conceptual ERD Cluster 1 của Report 3. Và trạng thái của chúng
có hệ quả nghiệp vụ thật: SDD §2.3 dòng 10 ghi *"suspended teams are not scheduled"*, trùng với comment
`backend/src/TriAssess.Domain/Academic/Team.cs:26` (*"Nhóm `Suspended` KHÔNG được xếp lịch"*). Code có `TeamStatuses`
(`Team.cs:43-52`) và `TermStatuses` (`Term.cs:53-59`).

**Hệ quả nhóm tự nêu.** Vì không có state machine, cũng không có FR làm chủ chuyển trạng thái, nên
`UpdateTeamCommand.cs:135` (`if (request.Status is not null) team.Status = request.Status;`) và
`UpdateTermCommand.cs:86` chỉ kiểm **giá trị có thuộc tập hợp hay không** (`TeamStatuses.IsValid` /
`TermStatuses.IsValid`), **không** kiểm thứ tự chuyển. Tức `Completed → Active` hay `Closed → Upcoming` hiện đi được.

**Vì sao xếp Doc-gap chứ không Defect.** Không có đặc tả nào về thứ tự chuyển của hai entity này để code sai so với nó;
thứ thiếu là diagram và FR chủ sở hữu — và đó cũng là thứ reviewer sẽ yêu cầu bổ sung.

**Bản nào sẽ mang bản sửa.** Report 3 (thêm `TERM`, `TEAM` vào bảng *Entity States* kèm FR chủ sở hữu) và Report 4
(thêm state machine cho hai entity đó vào §3.12, thêm 4 cột vào §2.4, và sửa câu *"are exactly"* ở §2.4 để bao được các
bảng kỹ thuật). Nếu GVHD chốt là có thứ tự chuyển, phần ép thứ tự đi vào TP4 cùng `UpdateTeamCommand`/`UpdateTermCommand`.

### E-08 · Medium · `R2-12` · Hai công cụ vẽ được khai, và ký hiệu mermaid không phải UML 2.5.1

**Yêu cầu của claim.** `R2-12`: diagram vẽ bằng **một** công cụ, theo **UML 2.5.1**, file nguồn có trong repository.

**Tài liệu nói gì.** Report 2 §6.3 dòng Diagramming: *"**draw.io** for the use case, ERD and architecture diagrams;
**Mermaid** inside Markdown for state machines and generated ERDs."* SDD §1.3 dòng Documentation:
*"OpenAPI and Swagger; Markdown; **draw.io and Mermaid**"*.

**Repository cho thấy gì.**

- **Hai công cụ được khai, không phải một** — và phân công trong §6.3 đã lỗi: use case diagram, ERD và architecture
  diagram nay **đều là mermaid** trong Report 3/Report 4, chứ không phải draw.io như §6.3 giao.
- **Ký hiệu không phải UML 2.5.1** ở phần lớn hình: Figure 1 (architecture), Figure 2 (package), Figure 3 (deployment)
  và 4 activity diagram đều là `flowchart TB`/`LR` — không phải component / package / deployment / activity diagram của
  UML; 16 hình ERD là `erDiagram` (ký hiệu crow's-foot, không phải class diagram UML). Riêng 13 state machine
  (`stateDiagram-v2`) là gần UML nhất. Swimlane của 4 activity diagram là `subgraph`, tức **nhóm trực quan**, không phải
  *activity partition* của UML.
- **File nguồn thì có trong repository** ✔ — mã mermaid nằm ngay trong `.md` đã commit, nên phần này của `R2-12` đạt.

**Bản nào sẽ mang bản sửa.** Report 2 §6.3 và SDD §1.3: khai **một** công cụ đúng thực tế (Mermaid trong Markdown), nêu
rõ các file `.drawio` là bản làm việc cũ không thuộc bài nộp (xem A.2), và nói thẳng hình nào theo UML 2.5.1 hình nào là
sơ đồ khối — thay vì để reviewer tự phát hiện.

### E-09 · Medium · `R2-06` `R2-11` · SDD §2.4 khẳng định cả 45 quy tắc đều đã có unit test

**Tài liệu nói gì.** SDD §2.4: *"Rules that span several tables ... are enforced in the application; **each of the 45
rules below has its own unit test (NFR-17)**."* Report 2 §2.2: *"The 45 application-enforced rules of the database design
are the minimum test list."*

**Repository cho thấy gì.** **18 trong 45** quy tắc tham chiếu ít nhất một bảng **không có** trong
`db-schema-review-2.sql` (chi tiết ở D-07), nên chúng chưa thể được ép và chưa thể có test ở commit này. Câu
*"each of the 45 ... has its own unit test"* viết ở thể khẳng định hiện tại là **không đúng** tại commit `d7b6b09`.

**Bản nào sẽ mang bản sửa.** Report 4 bản kế tiếp: thêm một cột trạng thái cho bảng 45 quy tắc (đã ép / chờ module nào),
hoặc đổi câu thành *"mỗi quy tắc phải có một unit test khi module của nó được hiện thực"*. Phần ép thật đi theo D-07.

### E-10 · Medium · `R2-10` · Quy ước commit và branch mà Report 2 lấy làm nền của traceability chưa được tuân thủ

**Tài liệu nói gì.** Report 2 §6.2: *"Conventional commit messages with the module and **the requirement identifier in
the subject line** ... **The identifier in the history is what makes the traceability matrix at Council 1.1 checkable
instead of asserted**, and it is also what the product's own analytics module reads."* Và: *"work happens on short-lived
branches named after the module **and the requirement identifier**"*; *"The branch name therefore maps directly to a WBS
function in section 1.1."*

**Repository cho thấy gì.**

| Phép đếm | Kết quả |
| --- | --- |
| commit `feat` có mã `FR-xxx-nn` ở subject | **6 / 45** (13%) |
| commit có mã FR trên tổng số subject (mọi ref) | **6 / 142** |
| subject có tiền tố conventional (`feat`/`fix`/`docs`/…) | **82 / 142** (58%) |
| branch mang mã requirement | **0** — các branch là `Feature/Implementation_AcdModule`, `…_EvdModule`, `…_FwkModule`, `…_ObsModule`, `…_RegModule`, `…_SchModule`: có tên module, **không** có mã requirement |

Lệnh: `git log --all --format='%s' | grep -E '^feat' | grep -cE 'FR-[A-Z]{2,4}-[0-9]{2}'` và `git branch -a`.
Sáu commit có mã FR là `1a58211` (FR-USR-06), `96978f4`, `5d2213d`, `4c41454` (FR-EVD), `bdc754c` (FR-SCH),
`3276f2e` (FR-FWK). Các module AUTH, USR (phần đầu), ACD, REG không có commit nào mang mã FR.

**Vì sao đáng báo.** Đây không phải lỗi hình thức: §6.2 tự khẳng định chính mã trong history là thứ làm ma trận
traceability *kiểm được thay vì chỉ tuyên bố*, và `R2-10` đòi mỗi workflow truy vết được. Với 13% commit mang mã FR,
đường truy vết đó hiện chưa dùng được.

**Bản nào sẽ mang bản sửa.** Report 2 §6.2 nói đúng thực tế (quy ước áp dụng từ TP4 trở đi, không hồi tố), **và** từ TP4
commit mang mã FR. Phần đã qua bù bằng ma trận traceability dựng tay trong Software Test Document (D-06).

### E-11 · Medium · `R2-01` · *Metric catalog* là deliverable của registration và WBS 5.5 nhưng không FR nào làm chủ

**Tài liệu nói gì.** Registration form §3.2 f: *"Fall 2026 configuration package: 5-milestone chain, versioned frameworks,
standards reference register, **metric catalog**"*. §3.2 b (4): *"each metric has a published definition (formula, unit,
better direction, claim it feeds)"*. Report 2 WBS **5.5**: *"Standards reference register and **metric catalog** (formula,
unit, better direction, claim fed)"* — Medium, 3 man-days, nằm trong module FWK. SDD §2.3 có bảng `MetricDefinitions`
(một trong 70 bảng); SDD §3.4.1 nêu *"MetricDefinition (check key target)"*; Report 3 Conceptual ERD Cluster 4 có entity
`METRIC`.

**Repository cho thấy gì.** `grep -i 'metric catalog|MetricDefinition'` trong Report 3 → **0 kết quả**. Không FR nào
trong **98** FR có chức năng tạo / sửa / công bố metric catalog: FWK có 7 FR (`FR-FWK-01` tạo framework và claim, `02`
nguồn claim, `03` neo chuẩn, `04` publish, `05` phiên bản mới, `06` seed, `07` criteria history); ANL có 4 FR
(`FR-ANL-01` đồng bộ, `02` snapshot, `03` dashboard, `04` cảnh báo sớm). Ràng buộc duy nhất về metric trong Report 3 nằm
ở **văn mô tả** §3.11.1 (dòng 1078, ô *Validation Rules*), không phải một FR.

**Hệ quả.** Một bảng trong Logical ERD và một hạng mục WBS 3 man-days không có yêu cầu nào đứng sau — nên không có tiêu
chí chấp nhận, không có actor, và không ai sở hữu nó trong bảng FR.

**Bản nào sẽ mang bản sửa.** Report 3: thêm một FR cho metric catalog (module FWK hoặc ANL) với actor PM và tiêu chí
chấp nhận, hoặc nói rõ nó là **dữ liệu seed** do `FR-FWK-06` nạp và không có endpoint — rồi đồng bộ `docs/api/` tương ứng.

### E-12 · Medium · `R2-02` · Ba FR không có tiêu chí chấp nhận, trong khi registration khẳng định cả 98 FR đều có

**Tài liệu nói gì.** Registration form v1.2: *"out of the 98 FRs in 12 modules **with acceptance criteria** specified in
Report 3 (SRS)"*. Report 2 phase P1: *"SRS **with acceptance criteria** (98 FR, 42 BR, 28 NFR)"*. Report 2 §2.2:
*"Every requirement has written acceptance criteria in the baseline"*.

**Repository cho thấy gì.** 95 trong 98 dòng FR có tiêu chí chấp nhận dạng gạch đầu dòng `•`. **Ba dòng không có**, chỉ
có một câu mô tả:

| FR | Dòng | Nội dung đầy đủ của ô *Requirement and Acceptance Criteria* | Priority |
| --- | --- | --- | --- |
| `FR-ACD-05` | 731 | *"The Student Leader edits the project description."* | Could |
| `FR-SCH-11` | 864 | *"View own schedule with role, time, room and council."* | Must |
| `FR-TRI-07` | 1096 | *"Create action items (Mandatory or Recommended), optionally linked to a claim."* | Must |

`FR-SCH-11` là **Must** và đã hiện thực; `FR-ACD-05` cũng đã hiện thực (`PATCH /teams/{id}/description`) nhưng code ép
thêm điều kiện *"phải là leader của chính nhóm này"* mà FR không nêu — nên code hiện chặt hơn đặc tả.

**Bản nào sẽ mang bản sửa.** Report 3 bản kế tiếp — bổ sung tiêu chí chấp nhận cho ba FR, trong đó `FR-ACD-05` phải ghi
rõ lớp 2 của `NFR-05` mà code đang áp.

### E-13 · Low · `R2-02` · 43 tham chiếu trong code trỏ tới "SRS §5.3 #n" đã đổi số

**Tài liệu nói gì.** Danh mục *Open Issues Pending Supervisor Decision* của Report 3 nay ở **§5.4** và có **#1–#11**.

**Repository cho thấy gì.** `grep -rhoE 'SRS §5\.3 #[0-9]+' backend/src --include=*.cs | wc -l` → **43** chỗ, trải trên
**22 file**. Phân bố số được dẫn:

```
#1×3  #2×3  #3×4  #4×10  #5×5  #9×1  #10×3  #22×3  #23×1  #24×3  #25×3  #28×1  #29×3
```

**11 chỗ dẫn số ngoài khoảng hiện tại** (#22, #23, #24, #25, #28, #29) — các số này **không còn tồn tại**. Ví dụ
`backend/src/TriAssess.Application/Common/Abstractions/IGitHubRepositoryClient.cs:23` dẫn *"SRS §5.3 #29"* (đây đúng là
chỗ neo bị mất của C-01) và `backend/src/TriAssess.Api/Controllers/ClaimsController.cs:101` dẫn *"SRS §5.3 #25"*.
32 chỗ còn lại dẫn #1–#10 nhưng theo **cách đánh số cũ**, nên có chỗ trỏ sang việc khác.

**Bản nào sẽ mang bản sửa.** Không phải tài liệu mà là code: đổi `SRS §5.3 #n` → `SRS §5.4 #m` theo bảng quy chiếu
cũ→mới, làm một lần trong TP4. Ghi ở đây để reviewer đọc comment trong code không bị dẫn sai.

### E-14 · Low · `R2-06` `R2-11` · Figure 52 và Figure 53 không có trạng thái kết thúc; Figure 53 thiếu cung mà `FR-TRI-02` đòi

**Repository cho thấy gì.** Script phân tích 13 state machine (tính state không có cung ra và sự hiện diện của `[*]`):

| Hình | State không có cung ra | Có `[*]` kết thúc |
| --- | --- | --- |
| Figure 52 — Claim Observation | `Confirmed`, `Recorded_I`, `Recorded_E`, `Recorded_X`, `Unavail` | **không** |
| Figure 53 — Claim Result | `Consistent`, `SingleSource` | **không** |
| 11 hình còn lại | — | có |

Với **Figure 52** đây là chuyện ký hiệu: các state đó đúng là điểm cuối theo từng trụ, chỉ thiếu dấu `[*]`.

Với **Figure 53** thì là nội dung. `NFR-03` đòi *"Claim results of one team are recomputed within 2 s after an
observation changes"* và SDD §2.4 quy tắc #13 (TRI-2) tính lại trạng thái theo tập observation. Khi một observation mới
làm lệch một claim đang `Consistent` hoặc `SingleSource`, trạng thái phải chuyển sang `Conflict` — nhưng hình chỉ vẽ
`Conflict → Resolved` và `Resolved → Conflict`. Thiếu tối thiểu: `Consistent → Conflict`, `SingleSource → Consistent`,
`SingleSource → Conflict`.

**Bản nào sẽ mang bản sửa.** Report 4 §3.12 — thêm `[*]` cho Figure 52 và thêm ba cung cho Figure 53. Phải sửa **trước**
khi hiện thực TRI ở TP4, vì hình này là đặc tả mà code TRI-2 sẽ theo.

### E-15 · Low · `R2-04` `R2-12` · Report 3 còn 7 hình mang nhãn "to be drawn" dù hình đã được vẽ

**Repository cho thấy gì.** Cả **7** chỗ mang `[Diagram placeholder – to be drawn]` trong
`docs/Report3_Software_Requirement_Specification.md` đều **có một khối mermaid ngay sau**:

| Dòng | Hình | Sau nhãn là gì |
| --- | --- | --- |
| 290 | Figure 8 — Screens Flow | khối mermaid |
| 493 | Figure 9 — Conceptual ERD Cluster 1 | khối mermaid |
| 510 | Figure 10 — Conceptual ERD Cluster 2 | khối mermaid |
| 530 | Figure 11 — Conceptual ERD Cluster 3 | khối mermaid |
| 549 | Figure 12 — Conceptual ERD Cluster 4 | khối mermaid |
| 576 | Figure 13 — Conceptual ERD Cluster 5 | khối mermaid |
| 1519 | Figure 14 — Flow Between Milestones | khối mermaid |

Và Record of Changes của Report 3 vẫn kết thúc bằng *"Diagrams left as placeholders to be redrawn"*. Hai câu đó nay
**sai**: hình đã có. Ngược lại với Report 4, nơi cả 39 nhãn placeholder đều đúng (không hình nào theo sau) — xem E-02.

**Bản nào sẽ mang bản sửa.** Report 3 bản kế tiếp: bỏ 7 nhãn và sửa dòng Record of Changes. Mức Low vì chỉ gây hiểu sai,
không mất nội dung — nhưng reviewer đọc nhãn mà bỏ qua hình bên dưới sẽ kết luận Conceptual ERD chưa vẽ.

### E-16 · Low · `R2-08` · Netlify, prototype tĩnh và `serve.js` không xuất hiện ở kiến trúc hay bảng công nghệ

**Tài liệu nói gì.** SDD §1.4: *"frontend hosted on **Vercel**"*; Figure 3 có node *"Frontend host — Vercel"* chạy
*"React SPA (static assets)"*. SDD §1.2 chỉ có một package frontend: *"frontend (React SPA)"*. Bảng §1.3 không có dòng
nào cho hosting thứ hai.

**Repository cho thấy gì.** Ở thư mục gốc có **4 thứ không nằm trong bất kỳ hình hay bảng nào**:

| File / thư mục | Là gì |
| --- | --- |
| `netlify.toml` | Cấu hình hosting **Netlify** — một dịch vụ bên thứ ba không được khai ở đâu trong Report 4 (`grep -rn -i 'netlify' docs/Report4*.md` → 0 kết quả) |
| `vercel.json` | Cấu hình Vercel |
| `prototype/` | Prototype tĩnh bằng vanilla JS — 10 file (`core.js`, `data.js`, `screens-admin.js`, `screens-council.js`, `screens-lecturer.js`, `screens-pm.js`, `screens-student.js`, `screens-common.js`, `index.html`, `styles.css`) |
| `serve.js` | Web server tĩnh bằng Node, cổng 3000 |

Và **cả hai** cấu hình hosting đều trỏ về prototype, **không** về React SPA: `netlify.toml` redirect `/` →
`/prototype/index.html`; `vercel.json` rewrite `/` → `/prototype/index.html`; `index.html` ở gốc là trang chuyển hướng
sang `/prototype/`. Nghĩa là thứ đang được deploy hôm nay là prototype tĩnh, không phải SPA mà Figure 3 vẽ trên Vercel.

**Bản nào sẽ mang bản sửa.** SDD §1.2/§1.3/§1.4 — thêm prototype tĩnh như một thành phần có thật (hoặc nói rõ nó là bản
demo UI tạm của Review 2 và sẽ bị bỏ), và khai đúng dịch vụ hosting đang dùng.

### E-17 · Low · `R2-03` · `Tools.GitHubActivity` và `Tools.CodeQuality` có trong package diagram nhưng chưa tồn tại

**Tài liệu nói gì.** SDD Figure 2 vẽ `Tools.GitHubActivity` và `Tools.CodeQuality` với cung `Inf --> TGit`,
`Inf --> TCode`; bảng §1.2 có hai dòng riêng (06, 07) mô tả chúng; câu sau Figure 2 khai `Tools.*` không phụ thuộc
package TriAssess nào. Report 3 `C-2`: *"The reusable libraries for repository activity and code quality do not reference
the TriAssess domain."* Report 2 §2.2: *"Architecture tests assert ... that the reusable tool libraries do not reference
the project domain"*. Report 2 §6.3: *"Reusable libraries for repository activity and code quality that must not
reference the project domain."*

**Repository cho thấy gì.** `find backend -name '*.csproj'` → đúng **6** project: 4 trong `src` (Domain, Application,
Infrastructure, Api) và 2 test. **Không có** `Tools.GitHubActivity`, **không có** `Tools.CodeQuality`. Kéo theo:
architecture test mà Report 2 §2.2 nói sẽ kiểm ràng buộc này cũng không tồn tại (xem E-03).

**Vì sao Doc-gap chứ không Planned.** Phần ANL/SonarQube là Planned (D-05) — nhưng `Tools.GitHubActivity` lẽ ra phải tồn
tại ngay: logic đọc GitHub **đã** được viết, chỉ là viết thẳng vào Infrastructure
(`backend/src/TriAssess.Infrastructure/Evidence/GitHubRepositoryClient.cs`) chứ không tách thành thư viện độc lập như
Figure 2 và `C-2` quy định. Nên câu trong tài liệu đang sai với cấu trúc thật, không chỉ là việc chưa tới.

**Bản nào sẽ mang bản sửa.** Hoặc SDD §1.2 + Report 3 `C-2` nói đúng cấu trúc hiện tại (hai adapter nằm trong
Infrastructure, chưa tách thư viện), hoặc tách thư viện ở TP5 cùng WBS 10.1/10.2. Nhóm đề xuất sửa tài liệu trước vì
`C-2` chỉ có ý nghĩa khi có architecture test đi kèm.

### E-18 · Low · `R2-02` · Record of Changes của Report 1, 3, 4 không đầy đủ

**Repository cho thấy gì.**

| Tài liệu | Các dòng Record of Changes có | Thiếu gì |
| --- | --- | --- |
| Report 1 (file tên `v1.4`) | v1.0 (01/10), v1.1 (02/10), **v1.3** (29/10), v1.4 (01/11) | **không có dòng v1.2** — nhảy từ v1.1 sang v1.3 |
| Report 2 v1.4 | *"Initial version"* (01/10, không ghi số), v1.2 (29/10), v1.3 (01/11), v1.4 (04/11) | dòng đầu không mang số phiên bản |
| Report 3 | **đúng một dòng** (29/10), không ghi số phiên bản | không có dòng nào cho lần sửa thêm mermaid |
| Report 4 | **đúng một dòng** (01/11), không ghi số phiên bản | **không có dòng cho commit `864cdae` ngày 04/11** đã thêm 25 diagram (E-01) |

Report 2 §6.1 tự đặt quy ước: *"Every document carries a Record of Changes table in the same format as section I of this
plan, with the date, the kind of change, the person in charge and the description"* và *"the minor version increases for
every approved change in between"*.

**Bản nào sẽ mang bản sửa.** Mỗi tài liệu tự bổ sung dòng thiếu ở bản kế tiếp; riêng Report 4 phải có dòng cho lần
04/11, vì nếu không thì E-01 không có vết nào trong tài liệu.

### E-19 · Low · `R2-02` · Report 2 §6.1 đặt ra thư mục `submitted/` và quy ước tên file chưa tồn tại

**Tài liệu nói gì.** Report 2 §6.1: *"the versions submitted to the university are exported to the required office
formats from that source and kept under a **separate submitted folder** with the submission date in the file name. File
names follow report number, short name and version, **for example `03-srs-v2.1`**."*

**Repository cho thấy gì.** Không có thư mục `submitted/` (`ls docs/`). Tên file là
`Report3_Software_Requirement_Specification.docx`, `Report4_Software_Design_Document.docx` — không theo khuôn
`03-srs-v2.1`, không có ngày nộp, và bản `.docx` nằm lẫn với bản `.md` trong cùng `docs/`.

**Vì sao nêu dù chỉ Low.** Đây chính là phép kiểm lẽ ra đã bắt được **E-01**: nếu có thư mục `submitted/` với ngày nộp
trong tên file thì việc bản `.docx` cũ hơn bản `.md` hai ngày sẽ lộ ra ngay khi nộp.

**Bản nào sẽ mang bản sửa.** Report 2 §6.1 nói đúng cách làm thật, hoặc dựng thư mục `submitted/` trước khi nộp Review 2.

### E-20 · Low · `R2-05` · Report 2 §6.2 khai không push trực tiếp vào `main`, nhưng 7 commit cuối là push trực tiếp

**Tài liệu nói gì.** Report 2 §6.2: *"**No direct push** to the integration or main branch"*; *"the main branch is always
deployable and protected"*.

**Repository cho thấy gì.** `git log -8 --format='%h parents=%p %s' main`: bảy commit mới nhất đều **một parent** (không
phải merge) và nằm trực tiếp trên `main`:

```
d7b6b09  docs: prompt draft for BM02
b9520e8  docs: report 2 v1.4
14b0779  docs: prompt RV2 export
0dc255e  docs: delete trash docx
83b1bf1  docs: db schema
864cdae  docs: update BM03           ← chính commit đã thêm 25 diagram (E-01)
a21f041  docs: BM03
c829724  Merge pull request #23 ...  ← merge cuối cùng
```

Ghi nhận công bằng: `main` **có** 35 merge commit trên tổng 138 (`git rev-list --merges --count main`), nên luồng pull
request là thật cho phần code — chỉ các commit tài liệu đi tắt. Nhưng câu trong §6.2 viết tuyệt đối, không trừ tài liệu.

**Bản nào sẽ mang bản sửa.** Report 2 §6.2 — hoặc nêu ngoại lệ cho commit tài liệu, hoặc bỏ ngoại lệ và cho tài liệu đi
qua pull request như code. Đáng chú ý là commit đi tắt chính là commit mang 25 diagram, tức nó không qua review của ai.

### E-21 · Low · `R2-02` · Câu "mỗi NFR có một ngưỡng đo được" không đúng với 17 trong 28 dòng

**Tài liệu nói gì.** Report 3 §4.2 mở đầu: *"The 28 non-functional requirements are grouped according to ISO/IEC
25010:2023. **Each one has a measurable threshold and a verification method.**"*

**Repository cho thấy gì.** Script quét ô *Requirement* của 28 dòng NFR tìm ngưỡng có số (`≥ n`, `≤ n`, `n s`, `n MB`,
`n %`, `at least n`, `within n`…): **11 dòng có số**, **17 dòng không có số nào**.

Phần lớn 17 dòng đó là điều kiện **nhị phân** kiểm được bằng pass/fail nên câu chỉ *lỏng* chứ yêu cầu vẫn test được:
NFR-04, 05, 08, 09, 12, 13, 15, 18, 19, 20, 21, 26, 27, 28. Chỉ **ba** chỗ thiếu số thật sự làm việc kiểm chứng bế tắc:

| NFR | Thiếu gì |
| --- | --- |
| `NFR-10` | *"Every outbound call has a timeout and retries"* — không nêu giá trị timeout hay số lần thử. Giá trị thật chỉ nằm trong config: `appsettings.json:49-50` (`"TimeoutSeconds": 10`, `"RetryCount": 2`), tức ngưỡng sống ngoài yêu cầu |
| `NFR-24` | *"the platform stays usable"* — không định nghĩa "usable" là gì để kết luận pass/fail |
| `NFR-25` | *"logs are kept **for the term**"* — không có thời hạn lưu. **Đây là việc mở của GVHD**, xem F-11 |

Đối chiếu thêm: mẫu BM04 §4 đòi NFR tách thành ba cột *Metric · Threshold · Measurement method*; bảng §4.2 của Report 3
chỉ có *Requirement · Verification Method · Priority*, nên metric và threshold bị gộp vào câu văn.

**Bản nào sẽ mang bản sửa.** Report 3 §4.2 — tách cột Metric/Threshold theo khuôn BM04, điền số cho `NFR-10` và định
nghĩa "usable" cho `NFR-24`; `NFR-25` chờ F-11.

### E-22 · Low · `R2-01` · `FR-ACD-03` và `FR-ACD-05` không có hạng mục tương ứng nào trong registration form

**Tài liệu nói gì.** Registration form liệt kê phạm vi cam kết (*"MVP: the 79 Must FRs plus the 6 FRs added after
Review 1"*), phần mở rộng (*"Extensions: automatic room assignment, early warnings, summary and research-dataset export,
notifications, fallback password login"*) và 6 task package TP1–TP6.

**Repository cho thấy gì.** Report 3 có 13 FR không phải Must (12 Should + 1 Could). 11 trong 13 tìm được chỗ tương ứng
trong registration form: `FR-AUTH-03/04/05` ↔ *fallback password login*; `FR-SCH-09` ↔ *automatic room assignment*;
`FR-ANL-04` ↔ *early warnings*; `FR-RPT-02`, `FR-RPT-05` ↔ *summary and research-dataset export*; `FR-RPT-04` ↔
*notifications*; `FR-USR-02` ↔ §3.2 c *"configure system settings"*; `FR-FWK-03` ↔ TP5 *"standards register"*;
`FR-SCH-08` ↔ §3.2 b *"assigns slots and rooms"*.

**Hai FR không có chỗ nào:**

| FR | Chức năng | Priority | Kiểm bằng |
| --- | --- | --- | --- |
| `FR-ACD-03` | Create and edit team manually | Should | registration chỉ nói *"import lecturers and teams"*; `grep -i 'manual'` trên toàn văn registration chỉ ra hai chỗ: phần mô tả vấn đề (*"rely on manual assessment"*) và *"the Program Manager adjusts manually"* (nói về xếp lịch) |
| `FR-ACD-05` | Edit project description | Could | `grep -i 'description'` trên toàn văn registration chỉ ra tiêu đề cột *"CHANGE DESCRIPTION"* của bảng Record of Changes |

Cả hai **đã được hiện thực** (module ACD xong; `FR-ACD-05` là `PATCH /teams/{id}/description`), nên đây là chức năng đã
làm nằm ngoài phần phạm vi mà phiếu đăng ký nêu.

**Chiều ngược lại — hạng mục registration không có FR:** đã kiểm hết §3.2 b–f; chỉ có **một** chỗ hở, là *metric catalog*
(E-11). Các deliverable còn lại của §3.2 f (literature review report, pilot dataset, paper draft, deployed demo
environment, documentation) là sản phẩm nghiên cứu/tài liệu, đúng là không cần FR.

**Bản nào sẽ mang bản sửa.** Registration bản kế tiếp nêu hai FR này trong danh sách Extensions, **hoặc** Report 3 giải
thích chúng là chức năng phụ trợ của import. Mức Low vì cả hai không phải Must và không mở rộng phạm vi cam kết.

---

## F. Vấn đề mở cho GVHD (Open-issue)

Lấy nguyên số thứ tự từ danh mục **Open Issues Pending Supervisor Decision** của Report 3 **§5.4** (hiện có **#1–#11**;
cách đánh số này mới, nên các tham chiếu `§5.3 #22`…`#29` trong code đã lỗi — xem E-13).

> ⚠ **Tránh nhầm mã:** F-05 dưới đây nói tới *claim* `R2-05` **trong khung đánh giá Review 2 của sản phẩm**, hoàn toàn
> khác với *claim code* `R2-05` của bản tự kiểm này (contribution table). Hai thứ trùng chữ, không trùng nghĩa.

| ID | Open issue | Việc GVHD phải chốt | Chặn gì ở repository | Claim |
| --- | --- | --- | --- | --- |
| **F-01** | **#1** | Thành phần hội đồng và reviewer policy của Council 1.2 và Council 2 (đề xuất: Chair, Reviewer, Secretary; Free và KeepAtLeastOne) | Chỉ là **dữ liệu cấu hình**, sửa bằng `PUT /rounds/{id}/council-roles` — không chặn code | `R2-01` |
| **F-02** | **#2** | Mức trần của claim A1 và A2: syllabus ghi `RetakeDefense2`, hướng dẫn Council 1.1 ghi `Redo` (hiện seed giá trị chặt hơn là `Redo`) | **Chặn seeding `SE-COMMITTEE-1.1`**. Cũng là risk **R03** của Report 2 (High/High), hạn chốt trước demo iteration 3 (tuần 13) | `R2-01` |
| **F-03** | **#3** | Thành phần điểm và ngưỡng đạt của `SE-DEFENSE-1.2` | **Chặn seeding khung Council 1.2 và việc dùng thật `FR-TRI-13`** — hiện khung `SE-DEFENSE-1.2` chưa có dòng nào | `R2-01` |
| **F-04** | **#4** | Ngưỡng quy đổi mức của TC2 và các Industry metric; dung sai của B1, B2, C4; check key của C1a và C3 | **Chặn publish `SE-COMMITTEE-1.1`**. Đây là open issue được code dẫn nhiều nhất (10 chỗ) | `R2-01` |
| **F-05** | **#5** | Phê duyệt 11 + 13 nhận định của hai mốc Review, ngưỡng của claim `R2-05`, và nhận định đề xuất `R1-12` | **Chặn seeding hai khung Review** — hiện 3 khung của Fall 2026 nằm ở `Draft`, chưa khung nào `Published` | `R2-01` |
| **F-06** | **#6** | Bộ tag tài liệu bắt buộc của từng mốc | Chỉ là dữ liệu seed; PM khai bằng `PUT /rounds/{id}/required-artifact-types`. Mốc mới **không** tự có tag nào | `R2-01` |
| **F-07** | **#7** | Tính nhất quán của Council 2: hạng mục đến từ **hai** mốc nguồn, claim so với score component, có chuyển tiếp follow-up đã thất bại hay không, kết quả cuối khi Council 2 không đạt | **Chi tiết API của `FR-TRI-14`**. Hiện `SourceRoundId` chỉ trỏ **một** mốc nguồn trong khi Council 2 nhận hạng mục từ hai mốc | `R2-01` |
| **F-08** | **#8** | Có lưu judgment của **từng thành viên** để tính council agreement (Krippendorff α) cho RQ2 hay không; mô hình hiện tại giữ **một** giá trị External cho mỗi claim | Nếu chốt là có: **thêm một bảng** và **sửa `FR-OBS-04`, `FR-OBS-10`** — tức đổi cả Logical ERD (70 → 71 bảng) và hai FR. Phải chốt **trước** TP4 | `R2-06` |
| **F-09** | **#9** | Hạn nhập điểm OGA của Report 7 (đề xuất: tới lúc phiên Council 1.2 bắt đầu) | Ảnh hưởng claim A3, S1, B5 ở Council 1.2 | `R2-01` |
| **F-10** | **#10** | Ai xác minh action item khi reviewer không còn tham gia sau phiên (đề xuất: Chair, hoặc người thay do PM chỉ định kèm lý do) | Tránh một `Redo` tự động phát sinh do lỗ hổng vận hành | `R2-01` |
| **F-11** | **#11** | Ba việc gộp một mục: anonymisation of identifiers trong research dataset · **data retention period** · verification that a GitHub username belongs to the student | `FR-RPT-05`, `FR-USR-05`, `FR-USR-04`. **Thời hạn lưu** là thứ làm `NFR-25` không có ngưỡng (E-21) và chưa có job dọn dữ liệu nào | `R2-02` |

**Một việc nhóm đề nghị GVHD bổ sung vào danh mục.** Cấu hình **GitHub App** (C-01) từng được code hoãn sang
*"§5.3 #29"*, nhưng danh mục §5.4 hiện tại **không** còn mục nào cho nó — mục #11 chỉ nói tới việc xác minh username là
của chính sinh viên, không nói tới cơ chế xác thực App. Vì vậy nhóm xếp C-01 là **Defect** chứ không phải Open-issue.
Nếu GVHD quyết định giữ personal access token cho tới hết kỳ thì việc này cần một mục mới trong §5.4 và `NFR-20` phải
sửa theo.

---

## G. Tự đánh giá 13 nhận định `R2-01`…`R2-13`

Nguyên tắc: **chỗ nào không chắc thì chấm mức thấp hơn, không chấm mức cao hơn.**

| Claim | Kết quả | Phát hiện liên quan | Một câu lý do |
| --- | --- | --- | --- |
| **`R2-01`** Registration form baselined before the baseline deadline | **Một phần** | E-05, E-11, E-22, F-01…F-07, F-09, F-10 | Bản v1.2 đã lập đủ kèm BM03 Record of Changes nhưng chính phiếu ghi *"Pending supervisor review and approval"* (bản được duyệt vẫn là v1.1 ngày 01/11), và nhóm **không** đọc được một baseline deadline nào từ repository để khẳng định đã trước hạn. |
| **`R2-02`** Reports 1-4 updated according to the Review 1 minutes | **Một phần** | E-05, E-06, E-12, E-13, E-18, E-19, E-21 | Cả bốn báo cáo đều có dòng Record of Changes *"Revised after Review 1"* với nội dung rất chi tiết, nhưng còn bốn chỗ lệch cụ thể (Report 2 §1.1 giữ mốc 92 FR, Report 1 dẫn registration v1.1, ba FR thiếu tiêu chí chấp nhận, Record of Changes thiếu dòng) — và **biên bản Review 1 nằm ở `docs/notes/` đã bị loại khỏi phạm vi**, nên nhóm chỉ kiểm được tính nhất quán nội bộ chứ không đối chiếu được với biên bản (mục H). |
| **`R2-03`** Architecture component diagram, each block explained | **Một phần** | E-01, E-17, D-03, D-04 | Figure 1 là hình thật kèm 7 mục giải thích phủ đúng từng khối (B.22), nhưng hình **chỉ có trong bản `.md`** (E-01), hai package `Tools.*` trong Figure 2 chưa tồn tại, và ba khối (SignalR hub, Analytics Engine, AI Assessment Service) chưa có code. |
| **`R2-04`** ERD at all three levels (conceptual, logical, physical) | **Chưa đạt** | E-02, E-01, E-11, D-01 | Mức conceptual và logical có và khớp nhau tuyệt đối (B.7), nhưng **cả 5 hình Physical ERD đều chưa vẽ** nên không đủ ba mức. |
| **`R2-05`** Contribution table weeks 1-8 matches the evidence | **Chưa đạt** | E-04, E-10, E-20 | **Không có contribution table tuần 1–8 trong bất kỳ đầu vào review nào**, và `git shortlog --all` cho thấy một trong năm thành viên có **0 commit** trong khi Report 2 §4 giao cho người đó 51 man-days — không có bảng nào để đối chiếu hai nguồn. |
| **`R2-06`** State machine diagram for every main entity with a status | **Một phần** | E-07, E-14, E-09, E-01, D-07, D-08 | 13 state machine đã vẽ, tên state khớp đúng giá trị trong DB, 11/13 có trạng thái kết thúc đầy đủ (B.23–B.24); nhưng **`Teams.Status` và `Terms.Status` — hai entity chính — không có diagram nào**, và Figure 53 thiếu cung mà `FR-TRI-02` đòi. |
| **`R2-07`** Activity diagrams with swimlanes for every main business flow | **Một phần** | E-01, E-08, D-02, D-09 | 4 trong 6 luồng đã vẽ với swimlane theo vai và có nhánh ngoại lệ (B.25), nhưng **Figure 64 và Figure 65 chưa vẽ**, 3 trong 6 luồng chưa có hiện thực, và swimlane là `subgraph` của mermaid chứ không phải activity partition của UML. |
| **`R2-08`** Third-party services, technology, DevOps and environment tables | **Một phần** | E-03, E-16, C-01, D-05 | Cả bốn bảng đều có và điền đủ (B.27), nhưng nội dung lệch thực tế ở bốn chỗ: **không có CI nào trong repository** dù bảng DevOps khai đủ cổng, GitHub dùng PAT thay vì App, email là `LoggingEmailSender` thay vì SMTP, và Netlify + prototype tĩnh không được khai. |
| **`R2-09`** Demo workflow list: 4-7, at least one exception path, main actors covered, 12-18 minutes | **Chưa đạt** | E-04, D-06 | Sản phẩm **ép đúng** luật 4–7 + nhánh ngoại lệ + phủ actor cho nhóm khác (B.18), nhưng **danh sách demo workflow của chính nhóm cho Review 2 không có trong repository** (BM04 là template trắng), và không có chỗ nào ràng buộc tổng thời lượng 12–18 phút — `DemoWorkflowRules.MaxDurationMinutes = 60` chỉ chặn từng workflow, không chặn tổng. |
| **`R2-10`** Each workflow traceable to activity diagram, test cases, user manual | **Chưa đạt** | D-06, E-10, E-01 | Mắt *activity diagram* có cho 4 trong 6 luồng, nhưng **không có user manual và không có Software Test Document nào trong `docs/`**, nên không có test case ID để trỏ tới; và chỉ 6/45 commit `feat` mang mã FR nên đường truy vết qua history chưa dùng được. |
| **`R2-11`** Consistency between diagrams | **Một phần** | E-01, E-09, E-14, E-07 | Tính nhất quán **nội bộ bản `.md` rất chặt** — 70 bảng §2.3 = 70 entity ERD, không lệch một tên nào theo cả hai chiều, tên state khớp giá trị DB (B.7, B.23); nhưng bản `.docx` và bản `.md` của Report 4 lệch 25 diagram, và Figure 53 không nhất quán với `FR-TRI-02`. |
| **`R2-12`** Diagrams made with one tool, UML 2.5.1, source files in repository | **Chưa đạt** | E-08, E-15, E-01 | File nguồn **có** trong repository (mã mermaid nằm trong `.md` đã commit), nhưng **hai** công cụ được khai (draw.io + Mermaid) thay vì một, và phần lớn hình dùng `flowchart`/`erDiagram` — không phải ký hiệu UML 2.5.1. |
| **`R2-13`** AI Usage Declaration section in Report 2 | **Đạt** | — | Report 2 **v1.4** có §7 *AI Usage Declaration* với §7.1 trợ lý đã dùng và mức độ dùng, §7.2 quy tắc nhóm tự áp, §7.3 các việc không dùng AI, nêu rõ nó tách khỏi AI assessment service của sản phẩm, và có dòng Record of Changes ngày 04/11 ghi đúng thay đổi này (B.28). |

**Tổng hợp:** Đạt **1** · Một phần **7** · Chưa đạt **5**.

---

## H. Không kiểm chứng được từ repository

Những mục dưới đây **không** được suy đoán và **không** bị bỏ đi.

### H.1 Do nhóm không chạy gì (mục A.4)

| Không kiểm chứng được | Vì sao | Cần gì để kiểm |
| --- | --- | --- |
| `NFR-17` coverage ≥ 70% trên Domain và Application | Không đo coverage | `dotnet test` + collector coverage |
| Số test thực sự xanh | Không chạy `dotnet test`. Chỉ đếm tĩnh **911 `[Fact]` + 35 `[Theory]`** trong 82 file — và `[Theory]` sinh nhiều case nên **không** quy ra được tổng số test | `dotnet test` |
| "build không warning" | Không chạy `dotnet build` | `dotnet build` |
| `NFR-01`, `NFR-02`, `NFR-03`, `NFR-23` (p95, 120 s, 2 s, 5 phút) | Cần k6 trên staging; không có staging trong tầm | k6 + môi trường staging |
| `NFR-16` (responsive 360 px, usability với 5 giảng viên) | Cần Playwright và người thật | Playwright + buổi usability |
| `NFR-04` (HTTPS/HSTS), `NFR-11` (uptime ≥ 99%), `NFR-28` (backup + restore drill) | Là thuộc tính của môi trường triển khai, không có trong repository | Kiểm trên môi trường đã deploy |
| `NFR-22` (AI precision ≥ 0.70) | Module AI chưa có (D-01, D-03) và cần pilot sample | TP5 + pilot |
| Defect chỉ lộ khi chạy (sai số, race condition, lỗi runtime) | Toàn bộ mục C dựa trên đọc tĩnh | `dotnet test` + E2E trên SQL Server thật |

### H.2 Do bị loại khỏi phạm vi theo yêu cầu

| Không kiểm chứng được | Vì sao |
| --- | --- |
| Reports 1–4 có khớp **biên bản Review 1** hay không | Biên bản ở `docs/notes/` — **bị loại theo yêu cầu**. Nên `R2-02` chỉ được chấm trên tính nhất quán nội bộ giữa các tài liệu, không đối chiếu được với biên bản. Đây là lý do `R2-02` chấm *Một phần* chứ không cao hơn |
| Nội dung các file `.drawio` và chênh lệch của chúng so với mermaid | **Bị loại theo quyết định phạm vi ở A.2** |

### H.3 Do thông tin không nằm trong repository

| Không kiểm chứng được | Ghi chú |
| --- | --- |
| Registration v1.2 **đã** được GVHD duyệt chưa | Chính phiếu ghi *"Pending supervisor review and approval"*; không có vết duyệt nào trong repository. Đã chấm `R2-01` ở mức thấp hơn vì điều này |
| Có hạn **baseline deadline** cụ thể nào | `Terms.BaselineDeadline` là cột cấu hình, không có dữ liệu thật trong repository (chỉ có seeder/demo data) |
| Contribution table tuần 1–8 có tồn tại **ngoài** repository hay không | Không có trong 7 đầu vào review. E-04 chỉ khẳng định nó **không có trong repository** |
| Đóng góp thật của Trương Gia Kiệt | `git` cho 0 commit, nhưng Record of Changes của Report 1, 2, 3, 4 ghi người này là *In charge* cho 4 tài liệu. Hai nguồn này **không thể đối chiếu từ repository** vì không có contribution table — đã nêu đầy đủ ở E-04 thay vì kết luận một chiều |
| Branch protection của `main` có thật được bật trên GitHub không | Là thiết lập phía server, không có trong repository. E-20 chỉ nêu điều đếm được: 7 commit cuối là push trực tiếp |
| Nội dung demo nói miệng và tổng thời lượng 12–18 phút | Không phải tạo tác trong repository. Đã chấm `R2-09` ở mức *Chưa đạt* dựa trên việc không có danh sách workflow nào |
| 29 use case có đúng 3–7 transaction mỗi use case không | `UseCases.TransactionCount` là dữ liệu do nhóm khai qua `FR-REG-06`, chưa có dữ liệu thật; Report 2 ghi đây là risk **R07** |
| Pending team decisions ở Report 2 §6.3 (command dispatcher, validation library, logging library, job host, data-fetching layer, UI kit) | Report 2 ghi *"not yet used in the codebase"*; nhóm không kiểm từng lựa chọn đã chốt chưa |

---

## Phụ lục — bảng tra nhanh phát hiện → claim

| Claim | Defect | Planned | Doc-gap | Open-issue |
| --- | --- | --- | --- | --- |
| `R2-01` | — | — | E-05, E-11, E-22 | F-01…F-07, F-09, F-10 |
| `R2-02` | — | — | E-05, E-06, E-12, E-13, E-18, E-19, E-21 | F-11 |
| `R2-03` | — | D-03, D-04 | E-01, E-17 | — |
| `R2-04` | — | D-01 | E-01, E-02, E-15 | — |
| `R2-05` | — | — | E-04, E-20 | — |
| `R2-06` | — | D-07, D-08 | E-01, E-07, E-09, E-14 | F-08 |
| `R2-07` | — | D-02, D-09 | E-01, E-08 | — |
| `R2-08` | **C-01** | D-05, D-10 | E-03, E-16 | — |
| `R2-09` | — | D-06 | E-04 | — |
| `R2-10` | — | D-06 | E-01, E-10 | — |
| `R2-11` | — | — | E-01, E-07, E-09, E-14 | — |
| `R2-12` | — | — | E-01, E-08, E-15 | — |
| `R2-13` | — | — | — | — |

**Đếm phát hiện:** Defect **1** · Planned **10** · Doc-gap **22** · Open-issue **11** — tổng **44**.
