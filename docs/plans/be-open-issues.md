# TriAssess Backend — Khúc mắc còn mở

> **Cập nhật:** 2026-11-29 · **Phạm vi:** 12/12 module, 217 action HTTP, 5 job nền.
>
> File này gộp ba nguồn và **đã xác minh lại từ code** ngày 2026-11-29:
> `be-issues-scenario-a-2026-11-27.md` (chạy tay Kịch bản A) · bảng *FR chưa làm* ở `AGENTS.md` §6 ·
> và một lần quét lại toàn bộ controller khi dựng `postman-test-plan.md`.
>
> **Ba mức:** 🔴 **cần sửa** (hành vi sai hoặc mất dữ liệu) · 🟠 **còn khuyết** (thiết kế đã có, chưa làm
> xong) · 🟡 **chờ GVHD chốt** (code chạy được với giá trị đề xuất).

| # | Mức | Việc | Module | Ảnh hưởng buổi demo |
| --- | --- | --- | --- | --- |
| A1 | 🔴 | Nhận xét từ chối bị xoá khi gửi duyệt lại | TRI | **Có** — mất dấu vết ai đã bác quyết định |
| A2 | 🟠 | Snapshot số đo `Succeeded` nhưng `values: []`, không nói vì sao | ANL | Có — tab Số đo trông như hỏng |
| A3 | 🟠 | Thông điệp lỗi và email in giờ **UTC** (lệch 7 tiếng) | Chung | Có — người đọc tưởng sai hạn |
| B1 | 🟠 | `FR-OBS-11` chưa có kênh realtime (SignalR) | OBS | **Có** — `NFR-03` (2 giây) chưa đạt |
| B2 | 🟠 | Thư gửi đi không có hàng đợi gửi lại | Chung | Không (dev dùng `LoggingEmailSender`) |
| B3 | 🟠 | Xác minh repository bằng token tĩnh, chưa GitHub App | EVD | Có nếu demo repo riêng tư |
| B4 | 🟠 | `line_coverage` và metric SonarQube chưa có dữ liệu | ANL | Nhẹ — hai số đo trống |
| B5 | 🟠 | Hai sự kiện của USR chưa vào chuông thông báo | RPT | Không |
| B6 | 🟠 | Không phân biệt sâu `.docx` / `.pptx` / `.xlsx` / `.zip` | EVD | Không |
| B7 | 🟠 | `Archived` của khung chưa có endpoint nào đặt | FWK | Không |
| B8 | 🟠 | `CheckKey` tra bằng hằng số, chưa tra bảng | FWK | Không |
| B9 | 🟠 | Chưa có job dọn dữ liệu theo thời hạn lưu | Chung | Không |
| B10 | 🟡 | Trích tài liệu cho AI: `.pptx`/`.xlsx`/`.zip` không đọc, chỉ phần đầu tài liệu | AI | Nhẹ — kết quả AI dựa trên phần đầu |
| B11 | 🟠 | Council 2 mặc định `ScoreMatrix`, chưa lấy chế độ kết luận và tiêu chí từ mốc nguồn | ACD/TRI | **Có** — không ra được quyết định ở Council 2 |
| C1 | 🟡 | Khung `SE-DEFENSE-1.2` chưa seed | FWK/TRI | **Có** — không demo được ma trận điểm |
| C2 | 🟡 | Thay thành viên hội đồng khi lượt `InProgress` bị chặn | SCH | Có nếu kịch bản demo đụng vào |
| C3 | 🟡 | 4 ngưỡng của khung chờ GVHD chốt (`A1`/`A2`, `TC2`, `C4`, `R2-05`) | FWK | Nhẹ |
| C4 | 🟡 | `SourceRoundId` của Council 2 trỏ **một** mốc nguồn | TRI | Không (chưa demo Council 2) |
| C5 | 🟡 | Ai xác nhận mục cần xử lý khi phản biện không còn | TRI | Không |
| C6 | 🟡 | Ẩn danh bộ dữ liệu nghiên cứu, thời hạn lưu, xác minh GitHub username | RPT/USR | Không |
| D1 | 🟠 | **10/12 module chưa chạy E2E trên SQL Server thật** | Tất cả | **Có** — rủi ro lớn nhất |
| D2 | 🟠 | **Không còn dữ liệu seed sẵn** — `DemoDataSeeder` đã bị xoá (2026-11-30) | Tất cả | Có — mọi dữ liệu test phải tự tạo qua API |
| E1 | 🟠 | Tài liệu lệch: base URL, trạng thái khung seed, một dòng test plan cũ | Doc | Nhẹ |

---

## A. Cần sửa

### A1 🔴 Nhận xét từ chối bị xoá khi gửi duyệt lại (TRI)

**Hiện tượng.** Thành viên hội đồng bấm *Từ chối* kèm nhận xét → quyết định về `Draft`, nhận xét còn đó.
Chủ tịch sửa rồi bấm *Gửi ký duyệt* → nhận xét **biến mất**. Không còn dấu vết ai đã từ chối, vì sao, lúc nào.

**Đã xác minh lại 2026-11-29 — vẫn còn:**

| Chỗ | Việc nó làm |
| --- | --- |
| `TriAssess.Application/Triangulation/Common/DecisionWriteGuard.cs` `ClearSignaturesAsync` | `RemoveRange` **mọi** dòng `DecisionApprovals` của quyết định, không phân biệt `Approved` / `Rejected` |
| `TriAssess.Application/Triangulation/Commands/DecisionApprovalCommands.cs:92` | Nhánh từ chối: xoá sạch rồi thêm lại **một** dòng `Rejected` mang `Comment` |
| `TriAssess.Application/Triangulation/Commands/DecisionCommands.cs:464` | `submit-for-approval` gọi lại `ClearSignaturesAsync` → **dòng `Rejected` vừa giữ bị xoá luôn** |

**Vì sao là lỗi.** `FR-TRI-08` bắt nhận xét khi từ chối chính là để có lý do lưu lại; sau một vòng
*từ chối → sửa → gửi lại*, biên bản không còn chứng cứ rằng quyết định từng bị bác. `AuditLogs` có ghi
thao tác xoá nhưng **không API nào đọc ra** cho hội đồng.

**Hai phương án.**

- **(a) Nhỏ nhất:** `ClearSignaturesAsync` chỉ xoá dòng `Approved`, giữ dòng `Rejected`. Phải rà lại mọi chỗ
  đếm chữ ký cho `BR-09` — đếm `Decision == Approved`, **không** đếm `Count()`. Lưu ý khoá duy nhất
  `(DecisionId, LecturerId)`: người từng từ chối mà ký lại sẽ đụng khoá → cập nhật dòng thay vì thêm.
- **(b) Đúng hơn:** thêm bảng/cột lịch sử (`DecisionRejections` hoặc `RejectedRound`) và trả ra ở
  `GET /review-sessions/{id}/decision` dưới field mới `rejections[]` → tăng phiên bản `docs/api/tri.md`.

**Test phải thêm:** từ chối → sửa → gửi lại → `GET decision` **vẫn thấy** nhận xét; `BR-09` vẫn đếm đúng.
Trong Postman: `TRI-10` → `TRI-07` → `TRI-08` → `TRI-05`.

### A2 🟠 Snapshot số đo `Succeeded` nhưng rỗng (ANL)

**Hiện tượng.** Tab *Số đo* của một nhóm đã niêm phong trả `status: "Succeeded"`, `values: []`. Người xem
không biết là *nhóm không có hoạt động* hay *hệ thống chưa lấy được dữ liệu*.

**Căn cứ (đã xác minh).** `TriAssess.Application/Analytics/Common/AnalyticsSnapshotService.cs` — vòng
`foreach` qua `result.Values` rồi đặt `snapshot.Status = Succeeded` **vô điều kiện**. Khi repository chưa
từng đồng bộ (hoặc `GitHub:AccessToken` để trống ở máy dev), `result.Values` rỗng mà vẫn ra `Succeeded`.

**Đề xuất.** Khi không có số đo nào: hoặc ghi `Failed` kèm lý do (job tự thử lại, đúng ý thiết kế *tự bù*),
hoặc giữ `Succeeded` nhưng thêm field `emptyReason` (`RepositoryNeverSynced` / `ProviderNotConfigured` /
`NoActivity`). **Phương án đầu không đổi hợp đồng API.**

### A3 🟠 Thông điệp lỗi và email in giờ UTC (Chung)

**Hiện tượng.** `detail` của lỗi `409` in `2026-11-20 02:00 UTC` trong khi UI hiện giờ Việt Nam — người
dùng đọc *02:00* và tưởng hạn đã qua hoặc chưa tới, lệch **7 tiếng**.

**Căn cứ (đã xác minh 2026-11-29).** 15 thông điệp ở `TriAssess.Application/Common/Errors/`:
`AiErrors` (1) · `AnalyticsErrors` (1) · `EvidenceErrors` (2) · `ObservationErrors` (3) ·
`RegistrationErrors` (4) · `SchedulingErrors` (2) · `TriangulationErrors` (2). Ngoài `Errors/`:
`Scheduling/Common/Phase2RoomAssigner.cs`, `TriAssess.Infrastructure/Email/SmtpEmailSender.cs` và
`LoggingEmailSender.cs` — **email gửi sinh viên cũng in UTC**, đáng sửa nhất vì người nhận không có UI nào
quy đổi hộ.

**Đề xuất.** Một helper dùng chung (`DisplayTime.Format(DateTime utc)`) đổi sang `Asia/Ho_Chi_Minh`, in
`HH:mm dd/MM/yyyy (GMT+7)`, **đọc múi giờ từ cấu hình** chứ không hard-code (`NFR-21`). Tốt hơn nữa: đưa
thời điểm vào `extensions` của ProblemDetails (ví dụ `"lockAt": "2026-11-20T02:00:00Z"`) để frontend tự
định dạng — khi đó tăng phiên bản các file `docs/api/*.md` liên quan.

---

## B. Chức năng còn khuyết

### B1 🟠 `FR-OBS-11` chưa có kênh realtime (SignalR)

**Đã xác minh**: không có hub nào trong `TriAssess.Api`, không có `AddSignalR`; hai chỗ comment trong code
đã ghi rõ (`Controllers/CouncilSessionController.cs:31`, `Observations/Commands/MinuteCommands.cs:23`).

Mọi đường **ghi** biên bản đi qua REST **đúng thiết kế** — theo `planned-endpoints.md`, hub chỉ *phát lại*
thay đổi, không ghi gì. Hệ quả: client phải tự nạp lại `GET /review-sessions/{id}/minutes`, nên **ngưỡng
2 giây của `NFR-03` chưa đạt**.

Khi dựng hub `session`: `JoinSession` **phải gọi `EnsureCouncilMemberOfSessionAsync` tường minh** — hub
KHÔNG đi qua middleware phân quyền của controller.

### B2 🟠 Thư gửi đi không có hàng đợi gửi lại

`SmtpEmailSender` gửi thật khi khai `Email:SmtpHost`; để trống thì `LoggingEmailSender` ghi ra log (mặc
định ở máy dev). Lỗi SMTP **chỉ ghi log mức Error, KHÔNG ném** → một đợt SMTP chết là một đợt thư mất.

**Đã bớt nghiêm trọng** sau `FR-RPT-04`: 5 trong 11 sự kiện có đường thứ hai qua bảng `Notifications`
(`RPT-11`), ghi bằng một lần lưu riêng không đi qua SMTP. Hàng đợi gửi lại là việc riêng, **không còn bị
chặn bởi module nào**.

### B3 🟠 Xác minh repository bằng token tĩnh, chưa phải GitHub App

`GitHub:AccessToken` là một personal access token tĩnh → **repository riêng tư chỉ đọc được nếu token có
quyền trên đó**. Khi GVHD chốt Report 3 §5.4 #11, chỉ phần xác thực của `GitHubRepositoryClient` đổi;
hợp đồng `IGitHubRepositoryClient` giữ nguyên. Cùng việc này còn kéo theo **xác minh GitHub username là
của chính sinh viên** (hiện chỉ tự khai + ADM gỡ khi bị chiếm).

### B4 🟠 `line_coverage` và metric SonarQube chưa có dữ liệu

SonarQube chưa nối, và chưa có đường nhận báo cáo Cobertura XML của CI nhóm. Hai số đo **vắng mặt** khỏi
response thay vì trả `0` — đúng quy ước *null không phải 0* của module ANL. Khi nối hai nguồn đó chỉ cần
thêm phần đọc: `AnalyticsQueryDefaults.QualityProviders` đã lọc theo provider nên metric mới tự vào dashboard.

### B5 🟠 Hai sự kiện của USR chưa vào chuông thông báo

Gỡ GitHub username và đăng phiên bản thông báo mới **chưa gửi thông báo**. `NotificationWriter` đã sẵn
sàng nhưng `NotificationTypes` là danh mục **ĐÓNG** (12 giá trị, có CHECK constraint) → thêm hai sự kiện
này cần **một migration đổi CHECK**, rồi gọi `NotificationWriter.WriteAsync` ở hai command của USR.

### B6 🟠 Không phân biệt sâu `.docx` / `.pptx` / `.xlsx` / `.zip`

Bốn định dạng dùng cùng chữ ký `PK`, nên đổi tên `.xlsx` thành `.docx` vẫn **lọt** qua `NFR-07`. Muốn chặt
hơn thì phải mở gói và đọc `[Content_Types].xml`. **Mục tiêu của `NFR-07` là chặn file thực thi đổi tên**,
không phải phân loại ba biến thể của một container — nên đây là giới hạn đã biết, không phải lỗ hổng.

### B7 🟠 Trạng thái `Archived` của khung chưa có endpoint

`Archived` có trong enum, trong CHECK constraint và trong `FrameworkEditGuard` (khung `Archived` là chỉ
đọc), nhưng **không endpoint nào đặt nó**. Cần khi muốn ngưng dùng một khung cho mốc mới mà vẫn giữ quyết
định cũ trỏ về được.

### B8 🟠 `CheckKey` tra bằng hằng số, chưa tra bảng

`FrameworkCheckKeys.IsKnown` so với 15 rule key + 6 metric key + 6 AI check key **khai trong code**. Hai
điều kiện chờ nay đã có (ANL seed 6 `MetricDefinitions`, AI khai đủ 6 check key), nên đây chỉ còn là một
**refactor**, không phải thiếu chức năng. Lưu ý `FrameworkCheckKeys` ở **Domain** nên KHÔNG truy vấn
database được — phép tra bảng phải chuyển sang validator ở Application.

### B9 🟠 Chưa có job dọn dữ liệu theo thời hạn lưu

Thời hạn lưu audit log và bản xác nhận thông báo chưa chốt (Report 3 §5.4 #11) nên chưa có job dọn.

### B10 🟡 Phần trích tài liệu cho AI: ba giới hạn còn lại

Từ 2026-12-12, `AiPromptBuilder` gửi **nội dung** tài liệu cho model qua `IDocumentTextExtractor`
(trước đó `Excerpt` luôn `null`, nên bốn kiểm `ai.*` đọc tài liệu không bao giờ có căn cứ). Ba
giới hạn còn lại, **đều không phải lỗi**, nhưng phải biết khi đọc một kết quả AI:

1. **`.pptx` · `.xlsx` · `.zip` không được trích** — trả `Excerpt = null`, nên kiểm nào chỉ dựa vào
   slide hoặc bảng tính vẫn là *thiếu bằng chứng* (`BR-34`). Thêm `.pptx` chỉ cần thêm một nhánh
   `case` trong `DocumentTextExtractor`; `.zip` thì phải quyết định đọc file nào bên trong nên
   không làm.
2. **Chỉ PHẦN ĐẦU của tài liệu được gửi** — `Ai:MaxDocumentChars` (mặc định 40 000 ký tự ≈ 15–20
   trang) và `Ai:MaxTotalDocumentChars` (160 000). Một yêu cầu nằm ở trang 80 của Report 3 không
   đến tay model. Muốn chính xác hơn thì phải chọn đoạn theo kiểm (trích theo mục, hoặc RAG), chứ
   **đừng nâng trần**: hạn mức token của một mốc là `NFR-27` và nó có thật.
3. **`UglyToad.PdfPig` ghim bản prerelease `1.7.0-custom-5`** — nhà phát hành không công bố bản
   stable nào trên NuGet. Vì vậy `Directory.Packages.props` ghim chính xác; `dotnet add package`
   không tự lấy được bản này, và nâng version thì phải chạy lại test trích `.pdf`.

---

### B11 🟠 Council 2 chưa lấy chế độ kết luận từ mốc nguồn

Report 3 v1.3 §5.5.1 và §5.4.3 (nguồn yêu cầu, chốt 2026-12-26): Council 2 dùng chế độ kết luận của mốc nguồn. Code mặc
định `ScoreMatrix` (`MilestoneLifecycle.cs`) và Council 2 không có khung riêng, nên mọi quyết định bị chặn bằng
`409 ROUND_CRITERIA_NOT_CONFIGURED`. Cần đọc chế độ và khung từ mốc nguồn rồi mới bỏ chặn.

### B12 🟠 Code còn khác Report 3 v1.3 §5.4.3

SRS là chuẩn, nên các chỗ này sửa ở code:

- `FR-ACD-08`: chưa có job chuyển `Submission → Reviewing` khi slot sớm nhất bắt đầu; PM đang chuyển tay.
- §3.1.3: API vẫn cho `Admin` đọc bộ minh chứng, đánh giá Internal, OGA, hồ sơ minh chứng và ma trận nhận định
  (`EvidenceAccess`, `ObservationAccess`, `TriangulationAccess`); SRS không cho.
- `FR-FWK-02`: preflight publish chưa từ chối nguồn dựa vào công cụ ngoài mà khai bắt buộc.
- `FR-TRI-12`: mọi thành viên hội đồng xác minh được; SRS chỉ cho Reviewer.

## C. Chờ GVHD chốt (code chạy được với giá trị đề xuất)

| # | Việc | Biểu hiện trên API | PM sửa ở đâu khi đã chốt |
| --- | --- | --- | --- |
| C1 | Bộ thành phần điểm của Council 1.2 (§5.4 #3) | Khung `SE-DEFENSE-1.2` **chưa seed** → `TRI-20`…`22` trả `409 OUTCOME_MODE_NOT_SCORE_MATRIX`; `TRI-08` có thể trả `PASS_THRESHOLD_NOT_CONFIGURED` | `POST /frameworks` rồi `PUT /frameworks/{id}/score-components` |
| C2 | Thay thành viên hội đồng khi lượt `InProgress` (SRS v1.0 §5.3 #10, Report 3 đã bỏ) | **Bị chặn** — `409 COUNCIL_NOT_REPLACEABLE` | Cần quyết định nghiệp vụ, không phải cấu hình |
| C3 | Mức trần `A1`/`A2` (#2), ngưỡng `TC2` và dung sai `C4` (#4), ngưỡng `R2-05` (#5) | `threshold` của hai nhận định là `null` → preflight trả `CLAIM_MISSING_THRESHOLD`; 3 khung seed đứng ở `Draft` | `PUT /claims/{id}` rồi `POST /frameworks/{id}/publish` |
| C4 | Council 2 chưa tự nhất quán (#7) | `SourceRoundId` trỏ **một** mốc nguồn trong khi Council 2 nhận hạng mục từ **hai** mốc | Cần quyết định nghiệp vụ |
| C5 | Ai xác nhận mục cần xử lý khi phản biện không còn (#10) | Hiện mở cho GVHD ở Review 1/2 (`TRI-18`, `TRI-19`) | Cần quyết định nghiệp vụ |
| C6 | Ẩn danh bộ dữ liệu nghiên cứu, thời hạn lưu, xác minh GitHub username (#11) | Bút danh `T001`/`S001` sinh lại mỗi lần xuất (mặc định an toàn) | Hợp đồng endpoint **không đổi** khi chốt khác |
| C7 | Thành phần hội đồng Council 1.2 và Council 2 (#1) | Mặc định theo loại mốc | `PUT /rounds/{id}/council-roles` |
| C8 | Bộ tag tài liệu bắt buộc theo mốc (#6) | Mốc mới **không** tự có tag nào | `PUT /rounds/{id}/required-artifact-types` |

---

## D. Khoảng trống kiểm thử — rủi ro lớn nhất trước buổi demo

| # | Việc | Số liệu |
| --- | --- | --- |
| D1 | **10/12 module chưa chạy E2E trên SQL Server thật** | Kịch bản E2E 60 bước chỉ chạy cho AUTH + USR (2026-10-21). ACD, REG, FWK, SCH, EVD, OBS, ANL, AI, TRI, RPT **chưa**. 1 508 test tự động chạy trên **SQLite**, và bẫy #9, #10, #11 ở `backend/CLAUDE.md` §4.2 là ba lỗi **chỉ lộ trên SQL Server thật** |
| D2 | **Không còn dữ liệu seed sẵn** | `DemoDataSeeder`, `DemoDataCatalog`, `DemoDataFiles` và khoá `Seed:DemoData` đã bị **xoá khỏi code** ngày 2026-11-30 (cùng 7 integration test của chúng). Trước đó bộ này đã không phủ AI, TRI, RPT; nay nó không phủ gì cả. Backend chỉ còn seed bắt buộc: thông báo xử lý dữ liệu v1, khoá `ai.enabled`, Admin đầu tiên (`BR-20`) và 3 khung `Draft` của `FR-FWK-06`. Mọi kỳ, nhóm, hội đồng, lượt, minh chứng phải tạo qua API — các test plan ở `docs/plans/` **chưa được viết lại** theo cách này |

**Việc nên làm trước buổi demo**, theo thứ tự:

1. Chạy `postman-test-plan.md` đợt 0–6 trên **SQL Server thật** (không phải SQLite) — đó là phần D1 còn thiếu.
2. Tự tạo một quyết định đầy đủ: `TRI-06` → `07` → `08` → `09` → `11`, rồi kiểm `RPT-10` của sinh viên.
3. Quyết định A1 (giữ nhận xét từ chối) nếu kịch bản demo có vòng *từ chối → sửa → gửi lại*.
4. Nếu demo ma trận điểm: dựng `SE-DEFENSE-1.2` qua `FWK-02` + `FWK-12` + `FWK-14` (C1).

---

## E. Tài liệu lệch với code

| Chỗ | Đang ghi | Thực tế |
| --- | --- | --- |
| `docs/api/README.md` — Base URL | `https://localhost:7001/api/v1` | **7209** (https) hoặc **5086** (http) theo `Properties/launchSettings.json` |
| `AGENTS.md` §6 — khung seed | *3 khung seed đứng ở `Draft`, chưa khung nào `Published`* | **Nay đúng không điều kiện.** Chỗ lệch cũ là `DemoDataSeeder` publish cả ba khi `Seed:DemoData = true`; seeder đó đã bị xoá (2026-11-30), nên khung luôn ở `Draft` cho tới khi PM tự publish |
| `docs/plans/manual-test-by-role.md` dòng 113 (bước A7) | *Tab Nhận định không sửa được nữa* | Sửa nhận định **sau** khi khoá đánh giá là **đúng** `FR-OBS-04` (kèm ghi chú bắt buộc). Câu trong file cần sửa |

---

## F. Không phải lỗi — đừng sửa

- `MyClaimResultDto` (`Reporting/Common/MyResultDtos.cs`) **cố ý** không có giá trị từng trụ: đó là dữ liệu
  RQ2, chỉ xuất ẩn danh qua `FR-RPT-05`.
- `MyScoreComponent` chỉ có `averageScore`: `FR-RPT-03` cấm lộ điểm do **từng** thành viên hội đồng cho, và
  với hội đồng hai người thì `min` cộng `max` chính là hai điểm đó.
- Mốc `OutcomeMode = None` trả `409` khi gửi `finalOutcome` là **đúng** `BR-27`.
- Snapshot Analytics xuất hiện **sau** niêm phong vài phút (job 5 phút) là **đúng thiết kế**: job độc lập tự
  bù sau khởi động lại và tự thử lại bộ `Failed` — hai tính chất mà cách đẩy việc ngay không có.
- Ma trận đối chiếu tính lại mỗi **5 phút**: `BR-28` và `BR-32` kiểm trên ma trận đã tính. Khi demo, chờ một
  chu kỳ job sau khi chốt nhận định.
- `POST /auth/login` trả **cùng một** `401 INVALID_CREDENTIALS` cho email sai / mật khẩu sai / chưa đặt mật
  khẩu / tài khoản bị vô hiệu hoá — ngoại lệ **có chủ ý** của quy tắc *mỗi nguyên nhân một mã*
  (`FR-AUTH-04`, `backend/CLAUDE.md` §3.3).
- Thành viên hội đồng nhận `403` (không phải `404`) khi đọc bộ minh chứng **chưa niêm phong**: họ được phép
  biết nhóm có bộ minh chứng, chỉ chưa được xem nội dung (`BR-24`).

---

## Lịch sử

| Ngày | Thay đổi |
| --- | --- |
| 2026-11-29 | Gộp `be-issues-scenario-a-2026-11-27.md` với bảng *FR chưa làm* của `AGENTS.md` §6, **xác minh lại từng mục từ code**, thêm mục E (tài liệu lệch) và D1 (khoảng trống E2E). Đánh mã `A1`…`F` để `postman-test-plan.md` trỏ tới |
| 2026-11-27 | Bản đầu từ lần chạy tay Kịch bản A (3 lỗi BE + 3 lỗi đã biết) |
