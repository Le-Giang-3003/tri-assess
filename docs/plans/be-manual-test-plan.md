# TriAssess Backend — Thống kê chức năng & Test plan thủ công (Swagger / Postman)

> ⚠️ **Tài liệu này viết cho DATABASE TRỐNG.** `DemoDataSeeder`, khoá `Seed:DemoData` và bộ ~70
> tài khoản dùng chung mật khẩu `TriAssess@2026` đã bị xoá khỏi backend (2026-11-30) và **không còn
> tồn tại trong code**. Phần *Chuẩn bị* (B.0) đã được viết lại ngày 2026-12-01 để dựng dữ liệu từ
> đầu qua API; không còn email demo nào trong tài liệu.
>
> **Backend chỉ còn seed bắt buộc**, bốn thứ: Admin đầu tiên từ `Seed:FirstAdminEmail` (`BR-20`) ·
> thông báo xử lý dữ liệu phiên bản 1 · khoá cấu hình `ai.enabled` · 3 khung đánh giá của
> `FR-FWK-06` ở trạng thái **`Draft`**. Chi tiết và hai câu SQL phải chạy ở máy dev: **bước 2**.

> **Cập nhật:** 2026-12-01 · **Commit:** `bd66b10`
>
> Tài liệu này **đếm từ code**, không đếm từ tài liệu. Mỗi endpoint trong bảng dưới đây được trích ra
> từ attribute `[Route]` + `[HttpGet|Post|Put|Patch|Delete]` + `[Authorize]` của **40 controller class
> trong 37 file** ở `backend/src/TriAssess.Api/Controllers/`. `AGENTS.md` §6 đã đồng bộ theo cách đếm này.
>
> **Hai cách đếm, đều đúng:** ở đây một action là một endpoint; `docs/api/<module>.md` đếm theo **mục tài liệu**
> và gộp các action cùng chia một hợp đồng — ví dụ `obs.md` gộp `POST` · `PATCH` · `DELETE` của `demo-issues`
> thành một mục (20 mục / 26 action), `tri.md` gộp còn 22 mục / 25 action, `rpt.md` còn 13 mục / 14 action.
> Đừng "sửa" bên này cho khớp bên kia.
>
> **Một endpoint không nhất thiết thuộc module của file controller chứa nó.** Hai chỗ đáng nhớ:
> `GET /rounds/{id}/progress` ở `RoundsController.cs` nhưng là **`FR-RPT-01`** (đợt 12), còn
> `GET /people-lookup` là của **ACD** (`Application.Academic.Queries`, `docs/api/acd.md` 1.2.0).
> Chia module theo FR, không theo tên file.
>
> **Cần phủ theo từng endpoint thay vì theo kịch bản?** Dùng `docs/plans/postman-test-plan.md` (222 request,
> một dòng cho mỗi action, kèm collection Postman import được). Hai file bổ trợ nhau: file này cho *luồng
> nghiệp vụ*, file kia cho *độ phủ*.
>
> Payload đầy đủ của từng endpoint nằm ở `docs/api/<module>.md`. Tài liệu này cho **thứ tự test**,
> **dữ liệu vào/ra tối thiểu**, **lý do test** và **bảng lỗi → cách sửa**.
>
> <details><summary>Lịch sử</summary>
>
> - **2026-12-01** — viết lại **toàn bộ phần Chuẩn bị (B.0)** và mọi tham chiếu dữ liệu cho
>   **database trống**: bốn thứ còn được seed, hai vòng lặp chết kèm SQL, token Postman tự gán, bộ
>   tài khoản sinh ra từ `fixtures/*.csv`. Sửa hai con số sai: `requiredTeamSlots` mặc định là
>   **10** (`AcademicDefaults`) chứ không phải 6, và `PRIVACY_NOTICE_NOT_CONFIGURED` **không** phụ
>   thuộc `Seed:FirstAdminEmail`. Cập nhật số test 1 508 → **1 516**.
> - **2026-11-24** — thêm đợt 12 (RPT) — **module cuối, backend xong 12/12**; ACD 27 → 28 endpoint
>   (`GET /people-lookup`); tổng 202 → **217 endpoint**. Sửa C-24: điều kiện chuyển mốc nay có **bốn**
>   kết quả và **không mục nào còn `Deferred`**. Thêm nhánh phản biện của `FR-REG-09` (R-17b) và
>   `aiFindings` của hồ sơ minh chứng (O-31).
> - **2026-11-22** — thêm đợt 10 (AI) và đợt 11 (TRI); USR 22 → 25 endpoint (`FR-USR-02` đã làm);
>   tổng 165 → **202 endpoint**; dẹp 5 dòng ở bảng *"xong nhưng còn khuyết"* nay đã xong.
> - **2026-11-19** — bản đầu, 9 module, 165 endpoint.
> </details>

---

## Phần A — Backend hiện có bao nhiêu chức năng?

### A.1 Tổng quan

| | Số |
| --- | --- |
| Module đã hoàn thiện | **12 / 12** — AUTH, USR, ACD, REG, FWK, SCH, EVD, OBS, ANL, AI, TRI, **RPT** |
| FR đã hiện thực | **98 / 98** |
| **Endpoint HTTP thật** | **217 action** |
| Controller class | 40 (trong 37 file) |
| Job theo chu kỳ | **5** — niêm phong EVD 5′ · snapshot ANL 5′ · đồng bộ repo ANL 6h · tính lại TRI 5′ · theo dõi hạn sửa TRI 15′ |
| Hàng đợi việc nền | **1**, dùng chung bởi 4 loại việc: báo cáo phân quyền (`FR-USR-06`) · tổng hợp mốc (`FR-RPT-02`) · bộ dữ liệu nghiên cứu (`FR-RPT-05`) · lần chạy AI (`FR-AI-02`) |
| Test tự động | **1 516 xanh** (1 175 unit + 341 integration — 2026-12-01, sau khi gộp migration) |

### A.2 Chi tiết từng module

| Module | FR | Endpoint | Controller | Trạng thái |
| --- | --- | --- | --- | --- |
| **AUTH** — Xác thực | 6/6 | **9** | `AuthController` | ✅ Xong |
| **USR** — Người dùng, quyền, cấu hình | 6/6 | **25** | `UsersController` (7) · `PrivacyNoticeAdminController` (5) · `PermissionReportsController` (5) · `SystemSettingsController` (3) · `PrivacyNoticeController` (2) · `MeController` (2) · `AuditLogsController` (1) | ✅ Xong — `FR-USR-02` đã làm cùng đợt AI |
| **ACD** — Thiết lập học vụ | 9/9 | **28** | `TermsController` (16) · `RoundsController` (7) · `TeamsController` (3) · `ImportBatchesController` (1) · `PeopleLookupController` (1) | ✅ Xong — `GET /people-lookup` thêm 2026-11-24 |
| **REG** — Phiếu đăng ký & truy vết | 10/10 | **20** | `TeamRegistrationController` (11) · `RegistrationVersionsController` (6) · `DemoWorkflowsController` (2) · `UseCasesController` (1) | ✅ Xong |
| **FWK** — Khung đánh giá | 7/7 | **18** | `FrameworksController` (14) · `ClaimsController` (4) | ✅ `FR-FWK-06` là seeder, không có endpoint |
| **SCH** — Xếp lịch | 13/13 | **27** | `RoundSchedulingController` (12) · `CouncilsController` (4) · `RoomsController` (3) · `ScheduleRunsController` (2) · `ReviewSessionsController` (2) · `SlotTemplatesController` (2) · `MeController` (1) | ✅ Xong |
| **EVD** — Minh chứng | 8/8 | **11** | `SubmissionsController` (6) · `ArtifactTypesController` (3) · `TeamRepositoryController` (2) | ✅ `FR-EVD-05` là job nền, không có endpoint |
| **OBS** — Ghi nhận & biên bản | 11/11 | **26** | `CouncilSessionController` (15) · `ObservationsController` (9) · `MinutesController` (2) | ⚠️ Thiếu kênh realtime SignalR của `FR-OBS-11` |
| **ANL** — Analytics | 4/4 | **5** | `AnalyticsController` | ✅ Xong |
| **AI** — Đánh giá bằng AI | 5/5 | **9** | `AiRunsController` | ✅ Xong — phần thực thi của `FR-AI-02`, `03` chạy trong hàng đợi nền |
| **TRI** — Đối chiếu & quyết định | 14/14 | **25** | `DecisionsController` (10) · `TriangulationController` (7) · `ActionItemsController` (5) · `CarryOversController` (3) | ✅ Xong — `FR-TRI-01`, `02` (tính lại) và `FR-TRI-10` là job nền |
| **RPT** — Báo cáo & thông báo | 5/5 | **14** | `RoundSummaryReportsController` (4) · `ResearchDatasetReportsController` (4) · `MeController` (5) · `RoundsController` (1 — `/progress`) | ✅ Xong — **không thêm mã lỗi nào mới**, dùng lại `REPORT_NOT_READY` / `REPORT_FAILED` của `FR-USR-06` |

### A.3 Những chỗ "xong" nhưng còn khuyết — cần biết trước khi test

Đây không phải bug. Gặp các hiện tượng này trong lúc test thì **đừng báo lỗi**:

| Hiện tượng khi test | Vì sao | Khi nào |
| --- | --- | --- |
| ⭐ **Không chạy được AI** — `POST /submissions/{id}/ai-runs` trả `409 AI_PROVIDER_NOT_CONFIGURED` | `Ai:ApiKey` để trống. Đây là **mặc định ở máy dev** và nó hợp lệ | Điền `Ai:ApiKey` mới test được luồng AI thật — xem đợt 10 |
| ⭐ **Database mới không có dữ liệu nghiệp vụ nào** | Backend chỉ seed 4 thứ ở bước 2 — không kỳ, không nhóm, không lượt review, không `AiRun` / `Decision` / `ActionItem` / `CarryOver` | Tự tạo qua API. **Hệ quả cho đợt 10–11:** cửa `+judgment-locked` **không** mở sẵn — phải tự `POST /review-sessions/{id}/lock-judgments` trước khi test AI và TRI |
| Lần chạy AI về `Failed` nhưng HTTP vẫn `200`/`202` | Đúng thiết kế (`BR-34`, `MSG-AI-01`): run lỗi → quan sát Industry thành *"thiếu bằng chứng"*, nhận định vẫn đối chiếu bằng các nguồn còn lại. **Không endpoint nào của AI trả `503`** | Giữ nguyên |
| Cột Industry trong ma trận đối chiếu trả ô có `masked: true` và mọi giá trị `null` | `BR-31` — hội đồng chưa khoá đánh giá. Ô **vẫn được trả ra** để hội đồng không tưởng nhận định chỉ có hai nguồn | Sau `lock-judgments` |
| `GET /submissions/{id}/analytics-snapshot` trả `ANALYTICS_SNAPSHOT_NOT_AVAILABLE` ngay sau khi niêm phong | Snapshot chạy bằng job 5 phút, không đẩy ngay | Chờ ≤ 5 phút rồi gọi lại |
| Biên bản của người khác không tự hiện, phải F5 | `FR-OBS-11` chưa có SignalR hub; mọi đường **ghi** đã qua REST đúng thiết kế | Khi dựng hub `session` |
| 3 khung seed đứng ở `Draft`, không khung nào `Published` | 4 việc còn chờ GVHD chốt (SRS §5.4 #2, #3, #4, #5) ăn thẳng vào số liệu của khung | PM tự publish qua API sau khi GVHD chốt |
| Khung `SE-DEFENSE-1.2` không tồn tại | Chưa seed — chờ GVHD chốt bộ thành phần điểm | SRS §5.4 #3. **Hệ quả:** không test được `defense-scores` của TRI cho tới khi có khung `DefenseCommittee` đã publish |
| `line_coverage` và metric SonarQube rỗng | Chưa nối SonarQube, chưa có đường nhận Cobertura XML | Khi nối hai nguồn đó |
| Email không tới hộp thư | `Email:SmtpHost` để trống → `LoggingEmailSender` ghi nội dung thư ra **log console** | Khai SmtpHost, hoặc đọc link reset ở log |
| ⭐ **Bộ dữ liệu nghiên cứu bỏ hẳn một số nhóm** | `FR-RPT-05` loại **cả nhóm** khi có bất kỳ người liên quan chưa đồng ý nghiên cứu. Tài khoản vừa import **chưa ai** xác nhận, nên lần xuất đầu tiên rất dễ rỗng | Đúng thiết kế — xem P-12 |
| Thông báo chỉ có **12 loại**, không thêm được qua API | `NotificationTypes` là danh mục **đóng** có CHECK constraint ở DB. Gỡ GitHub username và đăng phiên bản thông báo mới **chưa** vào chuông | Thêm loại cần một migration đổi CHECK — xem RPT-20 |
| Thay thành viên hội đồng khi lượt `InProgress` bị chặn `COUNCIL_NOT_REPLACEABLE` | Lựa chọn hiện tại, GVHD chưa chốt | SRS §5.4 (mục cũ #10) |
| `.docx`/`.pptx`/`.xlsx`/`.zip` không phân biệt được với nhau | Bốn định dạng dùng chung chữ ký `PK`. Mục tiêu `NFR-07` là chặn file thực thi đổi tên, không phải phân loại ba biến thể của một container | Khi cần chặt hơn |

**Năm dòng đã rời khỏi bảng này** (đợt AI+TRI làm xong): `decisions` của `GET /frameworks/{id}/usages` nay có
dữ liệu thật · `RegistrationFormChanges.ReasonActionItemId` đã có khoá ngoại (migration
`RegFormChangeActionItemFk`) · đóng băng danh sách demo workflow nay do `FR-TRI-06` gọi · huỷ lượt review
khi quyết định đã `Approved`/`Published` nay **bị chặn** · `FR-USR-02` đã có endpoint.

---

## Phần B — Test plan

### B.0 Chuẩn bị môi trường (làm một lần)

#### Bước 1 — Config

```bash
cd backend/src/TriAssess.Api
cp appsettings.Example.json appsettings.Development.json
```

Mở `appsettings.Development.json`, điền tối thiểu **ba** field:

| Field | Giá trị để test | Lý do |
| --- | --- | --- |
| `ConnectionStrings:Default` | Giữ nguyên LocalDB, hoặc đổi sang Docker SQL Server | DB riêng của máy bạn |
| `Jwt:SigningKey` | Chuỗi ngẫu nhiên **≥ 32 ký tự** | Ngắn hơn → app **không khởi động** |
| `Seed:FirstAdminEmail` | Email của bạn, ví dụ `legiang@fpt.edu.vn` | Tài khoản đăng nhập đầu tiên — hệ thống **không có tự đăng ký** (`BR-06`) |
| `Seed:FirstAdminPassword` | Một mật khẩu ≥ 10 ký tự, có cả chữ và số | Để đăng nhập bằng `/auth/login` mà không cần cấu hình Google OAuth. Để trống thì Admin **chỉ** vào được bằng Google, và `Seed:FirstAdminEmail` phải là email Google thật của bạn |
| `Ai:ApiKey` | Khoá LLM thật, **hoặc để trống** | Trống thì đợt 10 chỉ test được 4 endpoint + mã `409`. Xem đợt 10 |

Sinh signing key:

```bash
openssl rand -base64 48
```

#### Bước 2 — Dựng dữ liệu từ database trống

**Backend không còn bộ dữ liệu demo nào.** `DemoDataSeeder` và khoá `Seed:DemoData` đã bị xoá
(2026-11-30). Sau khi app khởi động lần đầu trên một database trống, bạn có **đúng bốn** thứ:

| Đã seed | Chi tiết | Ai seed |
| --- | --- | --- |
| **1 tài khoản Admin** | Email lấy từ `Seed:FirstAdminEmail`, role `Admin` | `DatabaseSeeder.SeedFirstAdminAsync` — `BR-20` |
| **Thông báo xử lý dữ liệu phiên bản 1** | Nội dung là **bản nháp có đánh dấu rõ**, `EffectiveAt` = lúc seed | `SeedPrivacyNoticeAsync`, chạy khi bảng còn trống |
| **Khoá cấu hình `ai.enabled`** | Đúng **một** khoá trong `SystemSettingCatalog` | cùng method trên |
| **3 khung đánh giá** | `SE-REVIEW-1 v1` (12 nhận định) · `SE-REVIEW-2 v1` (13) · `SE-COMMITTEE-1.1 v1` (25) — tất cả **`Draft`** | `FR-FWK-06` · `SeedAssessmentFrameworksAsync` |

Không có kỳ, không có mốc, không có nhóm, không có giảng viên, không có sinh viên, không có lịch,
không có minh chứng, không có quyết định. **Mọi thứ còn lại bạn tự tạo qua API** theo thứ tự phụ
thuộc ở B.2.

> ⚠️ **Lịch sử migration đã được gộp ngày 2026-12-01.** 15 migration cũ bị xoá, thay bằng **một**
> `InitMigration` dựng cả 71 bảng. Database nào đang chạy bản cũ **phải drop rồi dựng lại**:
> `__EFMigrationsHistory` cũ không khớp `InitMigration` nên EF coi là migration chưa áp và sẽ
> `CREATE TABLE` lên bảng đã có.

##### Bốn thứ sẽ cản bạn ngay ở bước đầu

**1. Vòng lặp chết: kỳ ⇄ Program Manager ⇄ hồ sơ giảng viên.** `POST /terms` chỉ cho role
`ProgramManager` (Admin cũng `403`); `PUT /users/{id}/roles/ProgramManager` trả
`400 PROGRAM_MANAGER_REQUIRES_LECTURER` khi user chưa có **hồ sơ giảng viên** (bảng `Lecturers`);
hồ sơ giảng viên **chỉ** do `POST /terms/{id}/imports/lecturers` tạo; mà import cần một kỳ đã tồn
tại. Cắt vòng lặp bằng một câu SQL ở máy dev — cấp hồ sơ giảng viên cho chính Admin (`Users.Id = 1`):

```sql
INSERT INTO Lecturers (UserId, LecturerCode, Department, CreatedAt, UpdatedAt)
VALUES (1, 'ADMIN01', N'SE', SYSUTCDATETIME(), SYSUTCDATETIME());
```

Câu này **không** đi qua `AuditLogInterceptor` nên không sinh dòng `AuditLogs` — chấp nhận được vì
nó dựng môi trường test, không phải thao tác nghiệp vụ (`NFR-13`). Import lại chính email Admin về
sau sẽ **cập nhật** hồ sơ này chứ không tạo tài khoản thứ hai.

**2. Tài khoản vừa import KHÔNG có mật khẩu.** Import chỉ tạo `Users` + hồ sơ, không đặt mật khẩu,
và `POST /auth/password/forgot` **thoát im lặng** khi `!user.HasPassword` — nó vẫn trả `200` nhưng
không có thư và không có link trong log. Nên mặc định chúng chỉ đăng nhập được **bằng Google**. Muốn
dùng `/auth/login` để test, copy hash của Admin sang mọi tài khoản chưa có mật khẩu:

```sql
UPDATE u
SET u.PasswordHash = (SELECT PasswordHash FROM Users WHERE Id = 1),
    u.PasswordSetAt = SYSUTCDATETIME()
FROM Users u
WHERE u.PasswordHash IS NULL;
```

Hash là PBKDF2-HMAC-SHA512 100 000 vòng với **salt nằm trong chính chuỗi hash**
(`AspNetPasswordHasher`), nên copy cả chuỗi là đủ để `Verify` đúng. Sau câu này mọi tài khoản dùng
chung mật khẩu `Seed:FirstAdminPassword`. ⚠️ **Chỉ làm ở máy dev** — mọi tài khoản dùng chung một
mật khẩu là điều không được phép ở môi trường thật.

**3. Cấp role xong phải ĐĂNG NHẬP LẠI.** Role nằm trong claim của access token, nên token cấp
trước lúc `PUT /users/{id}/roles/ProgramManager` vẫn mang bộ role cũ và tiếp tục ăn
`403 FORBIDDEN_ROLE` cho tới khi hết 15 phút. Mỗi lần đổi role của ai → `POST /auth/login` lại
bằng tài khoản đó.

**4. Mọi tài khoản phải xác nhận thông báo xử lý dữ liệu.** `AccountGateMiddleware` chặn **trước**
cả kiểm role, nên tài khoản vừa import gọi bất kỳ endpoint nào cũng nhận
`403 PRIVACY_NOTICE_REQUIRED`. Với từng tài khoản: `GET /privacy-notice/current` →
`POST /privacy-notice/acknowledge` `{"version":1,"researchConsent":true}`. Miễn trừ đúng hai chỗ:
chính `/privacy-notice/*` và `/auth/logout`.

##### Có sẵn một bộ dựng dữ liệu — đừng gõ lại bằng tay

`docs/plans/postman-test-plan.md` có folder **`_SETUP` (14 request)** đi đúng chuỗi trên: đăng nhập
Admin → `/auth/me` → xác nhận thông báo → cấp PM (kèm cả case `400` để thấy vòng lặp) → đăng nhập
lại → tạo kỳ → import giảng viên → import nhóm → kiểm lại danh sách. Collection import được ở
`docs/plans/postman/`, và hai file CSV mẫu ở `docs/plans/postman/fixtures/`:

| File | Nội dung |
| --- | --- |
| `fixtures/lecturers.csv` | 6 giảng viên `lecturer01@fpt.edu.vn`…`lecturer06@`, mã `GV001`…`GV006` (4 `SE` + 2 `IS`) |
| `fixtures/teams.csv` | 2 nhóm `FA26SE101` · `FA26SE102`, mỗi nhóm 5 sinh viên (`student01@`…`student10@`, mã `SE180001`…`SE180010`) và đúng **một** leader (`BR-05` — nhóm 0 hoặc 2 leader bị `TeamListImporter` loại **cả nhóm**) |

Chạy xong `_SETUP` thì quay về tài liệu này từ **đợt 3 (ACD)** để test chi tiết từng endpoint.

#### Bước 3 — Chạy

```bash
cd backend && dotnet run --project src/TriAssess.Api
```

Swagger mở ở **http://localhost:5086/swagger** (hoặc `https://localhost:7209/swagger`).

#### Bước 4 — Tài khoản test

**Database mới có đúng MỘT tài khoản**: Admin từ `Seed:FirstAdminEmail`. Mọi tài khoản khác đến từ
import (`BR-20`), nên bảng dưới đây là bộ tài khoản bạn **sẽ có** sau khi chạy `_SETUP` với hai file
CSV mẫu.

| Vai | Email | Mật khẩu | Có từ đâu |
| --- | --- | --- | --- |
| **Admin** | `Seed:FirstAdminEmail` của bạn | `Seed:FirstAdminPassword` | Seed lúc khởi động |
| **Program Manager** | cùng email Admin (nhanh nhất), hoặc `lecturer01@fpt.edu.vn` | như trên | SQL hồ sơ giảng viên ở bước 2 → `PUT /users/{id}/roles/ProgramManager` → **đăng nhập lại** |
| **Lecturer** | `lecturer01@fpt.edu.vn`…`lecturer06@` | **không có**, tới khi chạy câu `UPDATE` ở bước 2 | `POST /terms/{id}/imports/lecturers` + `fixtures/lecturers.csv` |
| **Student** | `student01@fpt.edu.vn`…`student10@` | như trên | `POST /terms/{id}/imports/teams` + `fixtures/teams.csv` |

Bốn vai đặc biệt mà test plan này cần — **tự dựng**, không còn ai gài sẵn:

| Cần gì | Dựng thế nào | Dùng ở |
| --- | --- | --- |
| Tài khoản **đã vô hiệu hoá** | `POST /users/{id}/deactivate` (Admin) trên một lecturer không phải GVHD của nhóm bạn đang test | A-05, U-08 — `ACCOUNT_INACTIVE` |
| Tài khoản **chưa xác nhận privacy notice** | Bất kỳ tài khoản vừa import — mặc định **chưa ai** xác nhận, nên đây là trạng thái sẵn có | U-09, U-12 — `PRIVACY_NOTICE_REQUIRED` |
| **GVHD của một nhóm** | Cột `supervisorEmail` của `fixtures/teams.csv`: `lecturer01@` là GVHD của `FA26SE101` (phụ: `lecturer02@`), `lecturer03@` của `FA26SE102` | mọi case `FORBIDDEN_ASSIGNMENT` của REG, EVD, OBS, TRI |
| **Thành viên hội đồng** của một lượt | Đợt 6: `POST /rounds/{id}/councils` (S-12), hoặc để thuật toán xếp rồi đọc `GET /rounds/{id}/councils` | OBS, AI, TRI — mọi endpoint `+council(session)` |

**Lấy danh sách thật, đừng tự suy ra email:** `GET /users?role=Student&page=1&pageSize=50` (Admin)
cho email và id của mọi sinh viên; `GET /auth/me` → `assignments` cho **đúng** bộ phân công mà lớp 2
của `NFR-05` dùng để chặn — thứ frontend thấy và thứ backend chặn bằng là cùng một nguồn.

> **Đợt 10 và 11 cần biết ai ngồi hội đồng nào.** Lấy từ `GET /auth/me` → `assignments.councilMemberships`
> bằng chính token của giảng viên đó, hoặc `GET /rounds/{id}/councils` bằng token PM. Trên database
> mới **chưa có hội đồng nào** — phải tự tạo ở đợt 6.

#### Bước 5 — Lấy token và gắn vào Swagger

```
POST /api/v1/auth/login
{ "email": "<Seed:FirstAdminEmail>", "password": "<Seed:FirstAdminPassword>" }
```

Copy `data.accessToken` → bấm nút **Authorize** ở góc trên Swagger → dán `{token}` (Swagger tự thêm
`Bearer `; nếu ô yêu cầu đủ thì gõ `Bearer {token}`).

Access token sống **15 phút**. Hết hạn → `401 TOKEN_EXPIRED` → gọi `POST /auth/refresh` với
`refreshToken` (sống 7 ngày).

#### Bước 6 — Postman: token tự gán

Collection ở `docs/plans/postman/` **tự gán JWT** — không phải copy token vào từng request nữa:

1. Import `TriAssess.postman_collection.json` và `TriAssess.postman_environment.json`.
2. Điền environment: `baseUrl`, `email`, `password` (và `adminEmail` / `pmEmail` /
   `lecturerEmail` / `councilEmail` / `studentEmail` nếu muốn ghim token theo vai).
3. Send `SET-01` (hoặc `AUTH-01`). Script ở cấp collection đọc `data.accessToken` của **mọi**
   response đăng nhập và ghi vào `{{token}}`; collection auth là `Bearer {{token}}` nên mọi request
   thừa hưởng ngay.

**Đổi tài khoản = đúng hai thao tác**: sửa `email`/`password` của environment → Send `SET-01`.
Token cũ bị ghi đè, các request sau đi bằng tài khoản mới. Script còn tự gọi `/auth/refresh` khi
access token còn < 60 giây, nên không gặp `401 TOKEN_EXPIRED` giữa buổi test.

| Biến | Được ghim khi đăng nhập bằng | Dùng để |
| --- | --- | --- |
| `{{token}}` | **mọi** lần đăng nhập | mặc định của cả collection |
| `{{tokenAdmin}}` · `{{tokenPm}}` · `{{tokenLecturer}}` · `{{tokenStudent}}` | tài khoản có role tương ứng | case deny — gửi một request bằng vai sai mà không phải đăng nhập lại |
| `{{tokenCouncil}}` | email trùng `{{councilEmail}}` | so GVHD của nhóm với thành viên hội đồng (AI-12/13, T-44, T-49) |

> ⚠️ **Đừng khai trong environment những biến mà script ghi vào.** Postman giải biến theo thứ tự
> local → data → **environment** → collection → global, nên một `token` rỗng ở environment sẽ **che**
> giá trị script vừa ghi vào collection, và mọi request gửi đi với `Authorization: Bearer ` rồi nhận
> `401` — triệu chứng giống hệt token hết hạn. Nếu bạn còn environment **TriAssess — Local (demo
> data)** cũ thì xoá nó trước khi import bản mới.

**Ở Swagger thì vẫn phải dán tay** (bước 5). Swagger không có script, nên dùng nó cho một vài
endpoint lẻ, còn chạy cả đợt thì dùng Postman.

> **Vì sao phải nhiều vai:** `NFR-05` bắt mọi endpoint kiểm **hai lớp** — role và phân công. Test
> một role là test được một nửa. Mỗi test case ở dưới đều có **case allow** và **case deny**.
>
> **Vì sao cần HAI giảng viên khác nhau:** nhiều quy tắc của AI và TRI chỉ lộ ra khi so hai người —
> GVHD của nhóm đọc được kết quả AI trước khi khoá còn thành viên hội đồng thì không (AI-12/13), mỗi
> thành viên chỉ nhập được điểm của **chính mình** (T-44), và chỉ Chủ tịch đọc được điểm tổng hợp
> (T-49). Đặt `lecturerEmail` = GVHD của nhóm bạn chọn, `councilEmail` = thành viên hội đồng chấm
> nhóm đó.

---

### B.1 Quy ước chung — đọc một lần, dùng cho cả 217 endpoint

#### Envelope thành công

```json
{ "success": true, "data": { ... }, "meta": { "traceId": "...", "timestamp": "..." } }
```

Endpoint danh sách thì phần đếm ở `meta.pagination`, không ở trong `data`:

```json
{ "success": true, "data": [ ... ], "meta": { "pagination": { "page": 1, "pageSize": 20, "totalItems": 8, "totalPages": 1 } } }
```

`204 No Content` **không có body** — đúng, không phải lỗi.

#### Envelope lỗi — RFC 9457, **khác hẳn** envelope thành công

```json
{
  "type":     "https://triassess.app/errors/forbidden-assignment",
  "title":    "Không có phân công phù hợp",
  "status":   403,
  "code":     "FORBIDDEN_ASSIGNMENT",
  "source":   "Authorization",
  "detail":   "Bạn không phải GVHD của nhóm này.",
  "instance": "/api/v1/teams/3/use-cases/confirm",
  "traceId":  "00-4bf9…",
  "errors":   null
}
```

**Luôn kiểm `code`, không kiểm `title`.** `title` có thể đổi theo ngôn ngữ, `code` là hợp đồng.
`source` nói lỗi sinh ra ở đâu: `Validation` · `Authentication` · `Authorization` · `BusinessRule` ·
`NotFound` · `Conflict` · `RateLimit` · `ExternalService` · `Unexpected`.

#### Ba mã 403 — phải phân biệt được, đây là trọng tâm của `NFR-05`

| Mã | HTTP | Nghĩa | Ví dụ |
| --- | --- | --- | --- |
| `FORBIDDEN_ROLE` | 403 | **Sai vai**, chặn ở middleware | Student gọi `POST /terms` |
| `FORBIDDEN_ASSIGNMENT` | 403 | **Đúng vai, sai phân công** | Lecturer A duyệt use case của nhóm do Lecturer B hướng dẫn |
| `FORBIDDEN_BEFORE_JUDGMENT_LOCK` | 403 | Đúng vai, đúng phân công, nhưng **chưa tới lúc được xem** (`BR-31`) | Hội đồng đọc `GET /ai-runs/{id}/findings` trước khi khoá đánh giá |

Thêm hai mã chặn ở middleware, **trước cả role**:

| Mã | HTTP | Khi nào |
| --- | --- | --- |
| `ACCOUNT_INACTIVE` | 403 | Tài khoản bị vô hiệu hoá — dựng bằng `POST /users/{id}/deactivate` (U-07) |
| `PRIVACY_NOTICE_REQUIRED` | 403 | Chưa xác nhận thông báo xử lý dữ liệu — **mặc định** của mọi tài khoản vừa import |

**Thứ tự pipeline** (`Program.cs`): `UseAuthentication` → `AccountGateMiddleware` → `UseAuthorization`.
Nên tài khoản bị khoá gọi endpoint sai role vẫn nhận `ACCOUNT_INACTIVE`, **không phải** `FORBIDDEN_ROLE`.
Đó là đúng.

#### ⭐ `FORBIDDEN_BEFORE_JUDGMENT_LOCK` nay phủ nhiều endpoint — và có một **bất đối xứng**

`BR-31` là lớp phân quyền thứ ba. Từ đợt AI+TRI, nó không còn chỉ ở ANL:

| Endpoint | Ai bị chặn | Ai **không** bị chặn |
| --- | --- | --- |
| `GET /teams/{id}/analytics`, `/early-warnings` | Hội đồng trước khi khoá | — |
| `GET /ai-runs/{id}/claim-results`, `/findings` | **Thành viên hội đồng** trước khi khoá | **GVHD của nhóm** — đọc được ngay |
| `POST /ai-findings/{id}/confirm`, `/dismiss` | như trên | như trên |
| `POST /claim-results/{id}/resolve` | Cần đã khoá | — |
| `GET` · `PUT` `/review-sessions/{id}/defense-scores` | Cần đã khoá | — |
| Cột Industry của `triangulation-matrix` | Hội đồng trước khi khoá — ô trả về `masked: true`, **không** 403 | GVHD |

**Bất đối xứng này là có chủ ý, đừng "sửa":** trụ Internal của GVHD đã đóng ở lúc niêm phong (`BR-40`), nên
cho họ đọc AI không ảnh hưởng đánh giá của họ nữa. Hội đồng thì chưa đóng, nên cho đọc sớm là để AI dẫn
dắt người chấm. Hiện thực nằm ở **một chỗ duy nhất** — `AiAccess`.

#### `404` thay vì `403` — có chủ ý

Id trong hệ thống là **số tuần tự, đoán được**. Khi người gọi không được phép *biết* một tài nguyên
tồn tại, server trả `404 NOT_FOUND` chứ không `403`. Hai ví dụ:

- Student của nhóm 1 gọi `GET /teams/5/use-cases` → **404**
- Student gọi `GET /review-sessions/{id}/decision` khi quyết định **chưa `Published`** → **404** (`BR-23`).
  Biết rằng *"đang có một quyết định nhưng bạn chưa được xem"* đã là một phần thông tin về kết quả.

#### Hai chỗ lỗi *cố ý* mơ hồ — đừng "sửa"

| Endpoint | Luật | Vì sao |
| --- | --- | --- |
| `POST /auth/login` | Email không tồn tại · chưa đặt mật khẩu · sai mật khẩu · tài khoản bị khoá → **đều** `401 INVALID_CREDENTIALS` | `FR-AUTH-04`: không tiết lộ email có tồn tại hay không |
| `POST /auth/password/reset` | Token không tồn tại · hết hạn · đã dùng → **đều** `400 RESET_TOKEN_INVALID` | Nói "token đã dùng" là tiết lộ token từng tồn tại |

Lý do thật nằm ở **log console** (`InternalReason`), không ra response.

#### Ngưỡng cần nhớ khi test

| Ngưỡng | Giá trị | Ảnh hưởng tới test |
| --- | --- | --- |
| Access token | 15 phút | `401 TOKEN_EXPIRED` giữa buổi test → refresh |
| Refresh token | 7 ngày | Xoay vòng: dùng lại token cũ → `REFRESH_TOKEN_REUSED` + **thu hồi cả chuỗi** |
| Đăng nhập sai | 5 lần → khoá 15 phút | Test sai mật khẩu quá 5 lần là tự khoá mình |
| `/auth/login` theo IP | 30 req/phút | Chạy Postman Runner nhanh → `429 RATE_LIMITED` |
| `/auth/password/forgot` | 5 req/giờ/email | Như trên |
| Mật khẩu | ≥ 10 ký tự, có cả chữ và số | `NFR-06` |
| File minh chứng | ≤ **50 MB** | `PAYLOAD_TOO_LARGE` |
| Job niêm phong EVD | mỗi 5 phút | Chờ, hoặc hạ `Sealing:IntervalMinutes` |
| Job snapshot ANL | mỗi 5 phút | Như trên |
| Đồng bộ repo ANL | mỗi 6 giờ, cooldown thủ công 10 phút | `REPOSITORY_SYNC_TOO_SOON` |
| **Job tính lại TRI** | mỗi 5 phút | Kết quả nhận định xuất hiện **sau** khi ghi đánh giá vài phút |
| **Job theo dõi hạn sửa TRI** | mỗi 15 phút | `BR-30` — hạn sửa là mốc theo ngày nên 15′ không đổi kết quả nào |
| **Hạn mức token AI của một mốc** | 2 000 000 | `AI_BUDGET_EXCEEDED`; cộng dồn **cả run lỗi** |
| **Token một lần chạy AI** | 64 000 | Chặn trên để một hồ sơ lớn không ăn hết hạn mức mốc |
| **Timeout gọi LLM** | 120 giây | `NFR-10` |

#### Header đặc biệt

**`If-Match`** bắt buộc ở đúng hai endpoint — sửa và xoá dòng biên bản:

```
PATCH  /api/v1/minutes/{entryId}     If-Match: 3
DELETE /api/v1/minutes/{entryId}     If-Match: 3
```

Giá trị lấy từ `rowVersion` của dòng đó trong `GET /review-sessions/{id}/minutes`.
Thiếu header → `428 PRECONDITION_REQUIRED`. Sai giá trị → `409 MINUTE_ENTRY_CONFLICT`.

**Khác với biên bản**, việc chốt xung đột nhận định gửi `rowVersion` **trong body**, không qua header:

```
POST /api/v1/claim-results/{id}/resolve
{ "rowVersion": 2, "level": "NeedsRevision", "note": "Đã đọc lại minh chứng mục 3.2" }
```

---

### B.2 Thứ tự test — và vì sao phải theo thứ tự này

```
AUTH ──► USR ──► ACD ──┬──► REG ──┐
                       │          ├──► EVD ──┬──► OBS ──► AI ──┐
                FWK ───┴──► SCH ──┘          └──► ANL          ├──► TRI ──► RPT
                                                               ┘
```

| Đợt | Module | Phụ thuộc gì | Trên database trống, phải có gì trước |
| --- | --- | --- | --- |
| 1 | **AUTH** | — | Chỉ cần Admin đã seed. **Mọi thứ sau đều cần token** |
| 2 | **USR** | AUTH | Hai câu SQL ở bước 2 (để có hồ sơ giảng viên và mật khẩu), rồi cấp PM + **đăng nhập lại** |
| 3 | **ACD** | USR (import tài khoản) | Một kỳ (`POST /terms`) → import giảng viên → import nhóm. Đây là nơi `_SETUP` dừng |
| 4 | **FWK** | ACD (kỳ) | 3 khung đã seed nhưng ở **`Draft`** — **phải publish một khung** trước khi tạo được mốc, nếu không `POST /terms/{id}/rounds` trả `400 FRAMEWORK_NOT_PUBLISHED` |
| 5 | **REG** | ACD (nhóm) | Kỳ phải có `baselineDeadline` **chưa qua**; nhóm phải có leader |
| 6 | **SCH** | ACD + FWK | Mốc đã tạo (sau khi đợt 4 publish khung) · mẫu khung giờ (S-01) · phòng (S-02) · lịch rảnh của GV và nhóm |
| 7 | **EVD** | SCH (`LockAt` từ slot) | Lượt review đã có slot — `LockAt` sinh ra từ đó |
| 8 | **OBS** | EVD + FWK + SCH | Một bộ minh chứng đã **`Sealed`** (đợt 7) và một lượt review bạn ngồi hội đồng |
| 9 | **ANL** | EVD (repository) | Nhóm đã khai repository (`E-02`); `BR-31` còn chặn hội đồng tới khi khoá đánh giá |
| 10 | **AI** | EVD (niêm phong) + FWK (nhận định có nguồn AI) | Cần `Ai:ApiKey`; bộ minh chứng đã `Sealed`; khung có ít nhất một nhận định `source = "Ai"` |
| 11 | **TRI** | **tất cả** — OBS (2 trụ ghi tay) + AI (trụ Industry) + FWK (khung) | Hai trụ ghi tay đã có dữ liệu và đánh giá đã khoá. Khung `SE-DEFENSE-1.2` phải tự dựng (F-16) cho nhóm 4 |
| 12 | **RPT** | TRI (quyết định đã công bố) + USR (đồng ý nghiên cứu) | Một quyết định `Published` (T-30). Không có thì `/me/results` rỗng và chuông trống — **đúng thiết kế** |

> **Trên database trống thì KHÔNG bỏ qua đợt nào được.** Mỗi đợt dựng đầu vào cho đợt sau, nên thứ
> tự ở đây là thứ tự bắt buộc. Hai chỗ dễ kẹt nhất, và cả hai không nằm ở đầu chuỗi:
>
> - **Đợt 4 phải publish một khung** trước khi đợt 3 tạo được mốc. Nghe như vòng lặp nhưng không
>   phải: ACD tạo **kỳ** trước, FWK publish khung, rồi ACD mới tạo **mốc**. Thấy
>   `400 FRAMEWORK_NOT_PUBLISHED` ở `POST /terms/{id}/rounds` là bạn đang ở đúng chỗ này.
> - **Đợt 8 cần một bộ minh chứng `Sealed`**, mà niêm phong do job 5 phút làm theo `LockAt`. Cách
>   thực dụng ở máy dev: nộp đủ tài liệu rồi `UPDATE Submissions SET LockAt = SYSUTCDATETIME()`
>   `WHERE Id = <id>` và chờ ≤ 5 phút (hoặc hạ `Sealing:IntervalMinutes` = 1).
>
> **Đợt 12 là đợt duy nhất bắt buộc chạy sau một đợt khác.** RPT **chỉ đọc** thứ 11 module kia sinh ra:
> không công bố một quyết định ở T-30 thì `/me/results` trả mảng rỗng và chuông không có thông báo
> `DecisionPublished` — và cả hai đều **đúng**, không phải lỗi. Làm T-30 trước rồi mới vào đợt 12.

---

## B.3 — ĐỢT 1: AUTH (9 endpoint)

Mục tiêu: lấy được token, hiểu vòng đời token, và xác minh 4 quy tắc bảo mật của `FR-AUTH-04`/`NFR-06`.

| # | Mục tiêu / Lý do | Request | Input | Expected output |
| --- | --- | --- | --- | --- |
| **A-01** | Đăng nhập được — **điều kiện của mọi test sau** | `POST /auth/login` | `{"email":"<Seed:FirstAdminEmail>","password":"<Seed:FirstAdminPassword>"}` | `200` · `data.accessToken` (JWT 3 phần), `data.refreshToken`, `data.user.roles = ["Admin"]` |
| **A-02** | Token dùng được | `GET /auth/me` + Bearer | — | `200` · `data.email`, `data.roles`, `data.assignments` (mảng phân công thật — nguồn chính của lớp 2 `NFR-05`) |
| **A-03** | **Lỗi không tiết lộ email tồn tại** (`FR-AUTH-04`) | `POST /auth/login` | `{"email":"khongtonTai@fpt.edu.vn","password":"Sai12345678"}` | `401` · `code = INVALID_CREDENTIALS` |
| **A-04** | Sai mật khẩu phải trả **y hệt** A-03 | `POST /auth/login` | `{"email":"<Seed:FirstAdminEmail>","password":"Sai12345678"}` | `401` · `INVALID_CREDENTIALS`, `title` **giống hệt** A-03 |
| **A-05** | Tài khoản vô hiệu hoá cũng **không** lộ | `POST /auth/login` | Một tài khoản bạn vừa `deactivate` ở U-07, với mật khẩu **đúng** | `401` · `INVALID_CREDENTIALS` (⚠️ **không phải** `ACCOUNT_INACTIVE` — mã đó chỉ xuất hiện khi đã có token) |
| **A-06** | Khoá tạm sau 5 lần sai (`NFR-06`) | `POST /auth/login` sai 5 lần rồi lần 6 **đúng** mật khẩu | — | Lần 6: `423` · `ACCOUNT_LOCKED` · `detail` nêu thời gian mở khoá. ⚠️ Khoá 15 phút — dùng tài khoản phụ, đừng khoá Admin của bạn |
| **A-07** | Xoay vòng refresh token | `POST /auth/refresh` | `{"refreshToken":"<token từ A-01>"}` | `200` · cặp token **mới**; token cũ chết |
| **A-08** | **Phát hiện dùng lại token** — yêu cầu bảo mật thật | `POST /auth/refresh` lần nữa với **token cũ** của A-07 | — | `401` · `REFRESH_TOKEN_REUSED`. Sau đó token **mới** của A-07 cũng chết (thu hồi cả chuỗi) → phải login lại |
| **A-09** | Đổi mật khẩu | `POST /auth/password` + Bearer | `{"currentPassword":"<Seed:FirstAdminPassword>","newPassword":"MatKhauMoi123"}` | `200`. Thiếu `currentPassword` khi đã có mật khẩu → `400 CURRENT_PASSWORD_REQUIRED` |
| **A-10** | Mật khẩu yếu bị chặn (`NFR-06`) | `POST /auth/password` | `{"currentPassword":"...","newPassword":"abc"}` | `400` · `VALIDATION_FAILED` · `errors.newPassword` liệt kê **từng** lỗi (độ dài, phải có cả chữ và số) |
| **A-11** | Quên mật khẩu — **không** lộ email tồn tại | `POST /auth/password/forgot` | `{"email":"khongtontai@fpt.edu.vn"}` | `200` message trung tính. Link reset nằm ở **log console** của app |
| **A-12** | Reset bằng token sai | `POST /auth/password/reset` | `{"token":"rac","newPassword":"MatKhauMoi123"}` | `400` · `RESET_TOKEN_INVALID` |
| **A-13** | Đăng xuất | `POST /auth/logout` | `{"refreshToken":"<hiện tại>"}` | `204`. Dùng lại refresh token đó → `401` |
| **A-14** | OAuth Google (chỉ khi đã cấu hình `Google:ClientId`) | `GET /auth/google/start` | — | `200` · URL redirect + `state`. Callback với `redirectUri` không có trong `AllowedRedirectUris` → `400 REDIRECT_URI_NOT_ALLOWED` |

**Lỗi hay gặp ở đợt 1:**

| Triệu chứng | Nguyên nhân | Cách sửa |
| --- | --- | --- |
| App không khởi động, log `Thiếu Jwt:SigningKey` | Chưa điền, hoặc < 32 ký tự | `openssl rand -base64 48` vào `Jwt:SigningKey` |
| `401 INVALID_CREDENTIALS` với Admin của chính mình | Chưa khai `Seed:FirstAdminPassword`, hoặc DB đã seed **trước** khi bạn khai. ⚠️ `Seed:FirstAdminEmail` chỉ được đọc **một lần** — sửa field rồi khởi động lại **không** tạo Admin thứ hai | `UPDATE Users SET Email = '<email thật>' WHERE Id = 1`, hoặc **drop DB** rồi để app dựng lại |
| `401 INVALID_CREDENTIALS` với tài khoản vừa import | Import **không** đặt mật khẩu, và `/auth/password/forgot` thoát im lặng khi tài khoản chưa có mật khẩu | Chạy câu `UPDATE Users` ở bước 2, hoặc đăng nhập bằng Google |
| `429 RATE_LIMITED` | > 30 request login/phút/IP | Chờ 1 phút; hoặc đặt `Auth:LoginRequestsPerMinutePerIp` cao hơn ở Development |
| `423 ACCOUNT_LOCKED` sau khi test A-06 | Đúng như thiết kế | Chờ 15 phút, hoặc hạ `Auth:LockoutMinutes` = 1 |
| Swagger trả `401` cho mọi endpoint dù đã Authorize | Dán nhầm `refreshToken`, hoặc token đã hết 15 phút | Dán `accessToken`; refresh lại |
| JWT đúng nhưng vẫn `401` | Đổi `Jwt:SigningKey` giữa chừng → token cũ không verify được | Login lại |

---

## B.4 — ĐỢT 2: USR (25 endpoint)

Mục tiêu: xác minh hai cổng chặn ở middleware, quy tắc quyền của `BR-20`, và danh mục cấu hình đóng.

| # | Mục tiêu / Lý do | Request | Input | Expected output |
| --- | --- | --- | --- | --- |
| **U-01** | Admin liệt kê người dùng — **lấy id để test các đợt sau** | `GET /users?page=1&pageSize=20` (Admin) | query: `q`, `role`, `isActive` | `200` · `data[]` + `meta.pagination`. ⚠️ Không có `passwordHash` trong response |
| **U-02** | Deny: không phải Admin | `GET /users` bằng token **Student** | — | `403` · `FORBIDDEN_ROLE` |
| **U-03** | Cấp quyền | `PUT /users/{id}/roles/Lecturer` (Admin) | — | `200`. Ghi `AuditLogs` (`NFR-13`) |
| **U-04** | **PM phải là Lecturer trước** | `PUT /users/{studentId}/roles/ProgramManager` | — | `400` · `PROGRAM_MANAGER_REQUIRES_LECTURER` |
| **U-05** | Student không được là Admin | `PUT /users/{studentId}/roles/Admin` | — | `400` · `ADMIN_NOT_ALLOWED_FOR_STUDENT` |
| **U-06** | **Không được gỡ Admin cuối cùng** — check-then-act, có ràng buộc DB | `DELETE /users/{adminId}/roles/Admin` khi chỉ còn 1 Admin active | — | `400` · `LAST_ACTIVE_ADMIN` |
| **U-07** | Vô hiệu hoá tài khoản | `POST /users/{id}/deactivate` (Admin) | — | `200` · response nêu phân công đang giữ (xung đột `FR-USR-06`) |
| **U-08** | **Cổng chặn `ACCOUNT_INACTIVE`** | Lấy token của một user → Admin `deactivate` user đó → gọi bất kỳ endpoint nào bằng token cũ | — | `403` · `ACCOUNT_INACTIVE` — **kể cả** endpoint mà user đó có role |
| **U-09** | **Cổng chặn `PRIVACY_NOTICE_REQUIRED`** | Login một tài khoản **vừa import** (chưa ai xác nhận) → gọi `GET /terms` | — | `403` · `PRIVACY_NOTICE_REQUIRED`. Đây là `FR-USR-05` + `BR-38` |
| **U-10** | Qua cổng bằng cách xác nhận | `GET /privacy-notice/current` → `POST /privacy-notice/acknowledge` | `{"version":1,"researchConsent":true}` | `200`. Sau đó U-09 lặp lại → `200` |
| **U-11** | Sai phiên bản | `POST /privacy-notice/acknowledge` | `{"version":99}` | `400` · `NOTICE_VERSION_MISMATCH` |
| **U-12** | Miễn trừ cổng | `POST /auth/logout` bằng token của tài khoản ở U-09 (chưa xác nhận) | — | `204` — `/auth/logout` có `[SkipPrivacyNoticeGate]`, **đúng thiết kế** |
| **U-13** | Đăng phiên bản thông báo mới | `POST /privacy-notice/versions` (Admin) | `{"dataCollected":"...","purposes":"...","retention":"...","llmDisclosure":"...","contact":"...","effectiveAt":"2026-12-01T00:00:00Z"}` | `201`. Đang có bản chờ → `409 PRIVACY_NOTICE_PENDING_EXISTS` |
| **U-14** | Rút bản chưa hiệu lực | `POST /privacy-notice/versions/{v}/withdraw` | — | `200`. Bản **đã hiệu lực** → `400 PRIVACY_NOTICE_ALREADY_EFFECTIVE` |
| **U-15** | Student khai GitHub username | `PUT /me/github-username` (Student) | `{"gitHubUsername":"an-nguyen-101"}` | `200`. Username đã có người dùng → `409 GITHUB_USERNAME_TAKEN` |
| **U-16** | Admin gỡ username bị chiếm | `POST /users/{id}/github-username/release` | `{"reason":"Sinh viên báo bị chiếm"}` | `200` |
| **U-17** | Đồng ý nghiên cứu (`FR-USR-05` [v1.1]) | `PUT /me/research-consent` | `{"researchConsent":false}` | `200` |
| **U-18** | **Báo cáo phân quyền — job nền** | `POST /reports/permission` (Admin) | `{"termId":2,"format":"Csv"}` | `202` · `data.id`, `data.status = "Queued"` |
| **U-19** | Poll trạng thái job | `GET /reports/permission/{id}` | — | `Queued` → `Running` → `Succeeded`. Gọi `/file` khi chưa xong → `409 REPORT_NOT_READY` |
| **U-20** | Tải file báo cáo | `GET /reports/permission/{id}/file` | — | `200` · CSV. File nằm ngoài web root, phải qua endpoint này |
| **U-21** | **Xung đột phân quyền** — phải tự dựng xung đột | `GET /reports/permission/conflicts` (Admin hoặc PM) | — | `200` · **rỗng** trên dữ liệu tạo qua API, và đó là kết quả đúng: cả import lẫn `POST /terms/{id}/teams` đều ép `BR-05`. Dựng một xung đột thật: `deactivate` một GVHD đang phân công (U-07) → gọi lại → phải thấy `InactiveUserWithAssignment` |
| **U-22** | Nhật ký audit (`NFR-13`) | `GET /audit-logs?page=1&pageSize=50` (Admin) | — | `200` · thấy dòng của U-03, U-07 |
| **U-23** | ⭐ **`FR-USR-02` — danh mục cấu hình** | `GET /settings` (Admin) | — | `200` · hiện đúng **một** khoá: `ai.enabled`, kiểu `Boolean`, `isRequired: true` |
| **U-24** | Đọc một khoá | `GET /settings/ai.enabled` (Admin) | — | `200`. Khoá không có trong danh mục → `404 SETTING_NOT_FOUND` |
| **U-25** | ⭐ **Danh mục là ĐÓNG — không tạo được khoá mới** | `PUT /settings/ai.model` | `{"value":"gpt-4"}` | `404` · `SETTING_NOT_FOUND`. Thêm khoá phải thêm một dòng vào `SystemSettingCatalog.All` rồi deploy — **đúng thiết kế**, nếu không thì nó thành giá trị chỉ sửa được bằng SQL |
| **U-26** | Giá trị sai kiểu | `PUT /settings/ai.enabled` | `{"value":"maybe"}` | `400` · `SETTING_VALUE_INVALID` |
| **U-27** | Giá trị được **chuẩn hoá**, không chỉ kiểm | `PUT /settings/ai.enabled` | `{"value":"TRUE"}` | `200` · đọc lại thấy `"true"` — một dạng lưu duy nhất, để code đọc khoá không phải so chuỗi nhiều cách |
| **U-28** | ⭐ Khoá này **không** đổi kỳ đã tạo | `PUT /settings/ai.enabled` = `false` → `GET /terms/{faId}/ai-settings` | — | Kỳ `FA26` **không đổi**. `ai.enabled` chỉ là giá trị mặc định khi tạo kỳ mới; công tắc thật là của từng kỳ (`FR-AI-05`) |

**Lỗi hay gặp ở đợt 2:**

| Triệu chứng | Nguyên nhân | Cách sửa |
| --- | --- | --- |
| Mọi endpoint trả `403 PRIVACY_NOTICE_REQUIRED` | Tài khoản chưa xác nhận thông báo | `POST /privacy-notice/acknowledge` với `version` lấy từ `/privacy-notice/current` |
| `GET /privacy-notice/current` trả `PRIVACY_NOTICE_NOT_CONFIGURED` | Seed chưa chạy. `SeedPrivacyNoticeAsync` thêm phiên bản 1 **vô điều kiện** khi bảng còn trống — nó **không** phụ thuộc `Seed:FirstAdminEmail` | Xem log khởi động: phải có dòng warning *"Đã seed thông báo xử lý dữ liệu phiên bản 1 (BẢN NHÁP)"*. Không có → seed lỗi, đọc exception ở log |
| `POST /reports/permission` `202` nhưng job đứng ở `Queued` mãi | Job chạy trên hàng đợi nền; app vừa khởi động lại | Chờ vài giây rồi poll lại; xem log console |
| `409 REPORT_NOT_READY` | Gọi `/file` quá sớm | Poll `GET /reports/permission/{id}` tới khi `Succeeded` |
| Gỡ role Admin trả `LAST_ACTIVE_ADMIN` dù thấy 2 Admin | Admin kia đang `IsActive = false` | Kích hoạt lại rồi gỡ |
| `GET /settings` chỉ có 1 khoá, tưởng thiếu | Đúng — danh mục hiện có đúng `ai.enabled` | `ai.model` và `ai.round_token_budget` nằm ở `appsettings`, không ở DB |

---

## B.5 — ĐỢT 3: ACD (27 endpoint)

Mục tiêu: dựng kỳ, nhóm, mốc; và **endpoint mẫu của lớp 2 `NFR-05`**.

| # | Mục tiêu / Lý do | Request | Input | Expected output |
| --- | --- | --- | --- | --- |
| **C-01** | Tạo kỳ | `POST /terms` (PM) | `{"code":"SP27B","name":"Spring 2027 B","startDate":"2027-01-05","endDate":"2027-05-20","baselineDeadline":"2027-02-10T23:59:00+07:00"}` | `201` · `data.id`. Trùng mã → `409 TERM_CODE_TAKEN` |
| **C-02** | Hạn baseline phải trong kỳ (`BR-25`) | `POST /terms` | `baselineDeadline` = `2027-06-01` (sau `endDate`) | `400` · `BASELINE_DEADLINE_OUTSIDE_TERM` |
| **C-03** | Xoá kỳ đã có nhóm | `DELETE /terms/{faId}` | — | `409` · `TERM_HAS_TEAMS` |
| **C-04** | Thành phần điểm OGA — **tổng trọng số** | `PUT /terms/{id}/oga-components` (PM) | `{"components":[{"reportNo":1,"name":"Report 1","weightPercent":40,"minPartScore":2},{"reportNo":2,"name":"Report 2","weightPercent":60}]}` | `200`. Tổng ≠ 100 → `400 OGA_WEIGHT_SUM_INVALID` |
| **C-05** | Khoá sau khi đã chấm | `PUT /terms/{id}/oga-components` trên kỳ `SU26` | — | `400` · `OGA_COMPONENTS_LOCKED` |
| **C-06** | **Import giảng viên** | `POST /terms/{id}/imports/lecturers` (PM) · `multipart/form-data` | File `docs/samples/sample_lecturers.csv` | `200` · thống kê thêm / bỏ qua / lỗi theo dòng |
| **C-07** | Import file sai cột | Cùng endpoint | CSV thiếu cột | `400` · `IMPORT_FILE_MISSING_COLUMNS` · `detail` nêu **tên cột** thiếu |
| **C-08** | Import file rỗng | Cùng endpoint | CSV 0 dòng | `400` · `IMPORT_FILE_EMPTY` |
| **C-09** | Không gửi file | Cùng endpoint | body rỗng | `400` · `IMPORT_FILE_REQUIRED` |
| **C-10** | Import nhóm | `POST /terms/{id}/imports/teams` | `docs/samples/sample_teams.csv` | `200` |
| **C-11** | Xem lại lần import | `GET /terms/{id}/imports` → `GET /import-batches/{id}` | — | `200` · kết quả từng dòng. File gốc được giữ để đối chiếu khi tranh chấp |
| **C-12** | Tạo nhóm | `POST /terms/{id}/teams` (PM) | `{"projectCode":"FA26SE199","nameEn":"Test Project","nameVi":"Dự án thử","members":[{"studentId":40,"isLeader":true}],"supervisors":[{"lecturerId":2,"isPrimary":true}]}` | `201`. Trùng mã → `409 TEAM_PROJECT_CODE_TAKEN` |
| **C-13** | Đúng **một** leader | `PATCH /teams/{id}` | 2 member cùng `isLeader: true` | `400` · `TEAM_LEADER_REQUIRED` |
| **C-14** | Sinh viên chỉ ở một nhóm | `POST /terms/{id}/teams` | `studentId` đã ở nhóm khác cùng kỳ | `409` · `STUDENT_ALREADY_IN_TEAM` |
| **C-15** | Đúng **một** GVHD chính | `PATCH /teams/{id}` | 0 hoặc 2 supervisor `isPrimary` | `400` · `TEAM_PRIMARY_SUPERVISOR_REQUIRED` |
| **C-16** | ⭐ **Endpoint mẫu của lớp 2 `NFR-05`** — allow | `PATCH /teams/{id}/description` bằng token **leader của chính nhóm đó** | `{"description":"Mô tả mới"}` | `200` |
| **C-17** | ⭐ Lớp 2 — deny **đúng vai, sai phân công** | Cùng endpoint, token Student của **nhóm khác** | — | `403` · **`FORBIDDEN_ASSIGNMENT`** (không phải `FORBIDDEN_ROLE`) |
| **C-18** | ⭐ Lớp 1 — deny **sai vai** | Cùng endpoint, token **Lecturer** | — | `403` · **`FORBIDDEN_ROLE`** |
| **C-19** | Tạo mốc | `POST /terms/{id}/rounds` (PM) | `{"milestoneType":"ScopeReview","name":"Review 1","sequence":1,"outcomeMode":"PassFail","frameworkId":1,"requiredTeamSlots":6,"teamsPerCouncilSlot":3,"finalizeCutoffHours":12}` | `201`. Trùng `sequence` → `409 ROUND_SEQUENCE_TAKEN` |
| **C-20** | **Khung phải đã Published** | `POST /terms/{id}/rounds` | `frameworkId` trỏ khung `Draft` | `400` · `FRAMEWORK_NOT_PUBLISHED`. ⚠️ **Sẽ gặp ngay** nếu chưa publish khung — xem A.3 |
| **C-21** | Khung đúng loại mốc | Cùng endpoint | Khung `ScopeReview` gắn vào mốc `DesignReview` | `400` · `FRAMEWORK_MILESTONE_TYPE_MISMATCH` |
| **C-22** | Tag tài liệu bắt buộc (SRS §5.4 #6) | `PUT /rounds/{id}/required-artifact-types` (PM) | `{"artifactTypeCodes":["REPORT_3","SLIDE"]}` | `200`. ⚠️ Mốc mới **không tự có tag nào** — đúng thiết kế |
| **C-23** | Thành phần hội đồng (SRS §5.4 #1) | `PUT /rounds/{id}/council-roles` (PM) | `{"roles":[{"councilRole":"Chair","memberCount":1},{"councilRole":"Member","memberCount":1}]}` | `200`. ⚠️ Đợt 11 cần có `Chair` mới test được `defense-scores/aggregate` |
| **C-24** | ⭐ **Preflight chuyển trạng thái — BỐN kết quả, chỉ `Failed` chặn** | `GET /rounds/{id}/transitions/preflight?to=Scheduling` (PM) | — | `200` · `status` của mỗi điều kiện là `Passed` · **`Failed`** (chặn) · **`Warning`** (chưa đạt, **không** chặn) · `Deferred`. Kết quả nằm ở `warningChecks[]` / `deferredChecks[]` của response |
| **C-24b** | ⭐⭐ **Không mục nào còn `Deferred`** — đổi ngày 2026-11-23 | Cùng endpoint, mọi bước chuyển | — | `deferredChecks` **rỗng**. Bảy mục từng `Deferred` (chờ SCH/TRI) nay đọc dữ liệu thật; giá trị `Deferred` giữ trong enum cho điều kiện tương lai. **Thấy `Deferred` ở đâu là tài liệu cũ, không phải hành vi hiện tại** |
| **C-24c** | ⭐ Hai mục của `SlotRegistration → Scheduling` là `Warning` **chứ không** `Failed` | `GET /rounds/{id}/transitions/preflight?to=Scheduling` khi còn nhóm thiếu slot | — | `teams.slotQuotaMet` và `lecturers.availabilityDeclared` ở `warningChecks`, `canTransition = true`. `FR-ACD-08` nói bước đó đi khi **PM đóng đợt đăng ký**; hai danh sách chỉ được *liệt kê* và ghi vào `AuditLogs` |
| **C-24d** | Preflight của ACD và lệnh công bố lịch **không bao giờ lệch** | So `GET /rounds/{id}/transitions/preflight?to=Reviewing` với `POST /rounds/{id}/schedule/publish` (S-18) | — | Mục `schedule.published` gọi `SchedulePublishReadiness` — **cùng bộ luật** mà `FR-SCH-10` dùng |
| **C-25** | Chuyển trạng thái | `POST /rounds/{id}/transitions` | `{"to":"Scheduling","reason":"Đã chốt khung"}` | `200`. Có điều kiện `Failed` → `400 TRANSITION_PRECONDITIONS_NOT_MET` + danh sách. Bước không hợp lệ → `400 TRANSITION_NOT_ALLOWED` |
| **C-26** | Nhân bản chuỗi mốc sang kỳ mới (`FR-ACD-09`) | `GET /terms/{spId}/rounds/clone-preview?sourceTermId={faId}` → `POST /terms/{spId}/rounds/clone` | `{"sourceTermId":2,"frameworkStrategy":"LatestPublished"}` | `200`. Kỳ đích đã có mốc → `409 TARGET_TERM_HAS_ROUNDS` |
| **C-27** | 🆕 **Tra cứu người để phân công** (thêm 2026-11-24) | `GET /people-lookup?q=nguyen&kind=Student` (PM) | `kind` = `Student` \| `Lecturer` | `200` · `PersonOption[]`. Đây là nguồn của picker chọn thành viên, GVHD và người thay thế trong hội đồng — **tách khỏi** `GET /users` của Admin |
| **C-28** | Deny: không phải PM | `GET /people-lookup?q=a&kind=Student` bằng token Lecturer | — | `403` · `FORBIDDEN_ROLE` |

**Lỗi hay gặp ở đợt 3:**

| Triệu chứng | Nguyên nhân | Cách sửa |
| --- | --- | --- |
| `400 FRAMEWORK_NOT_PUBLISHED` khi tạo mốc | 3 khung seed đứng ở `Draft` (có chủ ý) | `GET /frameworks/{id}/publish/preflight` → điền ô còn thiếu → `POST /frameworks/{id}/publish`. Xem đợt 4 |
| Upload CSV ở Swagger không nhận | Chọn nhầm `application/json` | Request body phải là `multipart/form-data`, field `file` |
| Import `200` nhưng 0 dòng được thêm | Email trong CSV đã tồn tại → bỏ qua (idempotent) | Xem cột "bỏ qua" trong response; đúng thiết kế |
| `403 FORBIDDEN_ROLE` khi gọi `/terms` dù vừa được cấp PM | Role nằm trong claim của access token — token cũ vẫn mang bộ role cũ | **Đăng nhập lại**, rồi kiểm `GET /auth/me` → `roles` |
| `400 PROGRAM_MANAGER_REQUIRES_LECTURER` khi cấp PM | User chưa có hồ sơ `Lecturers`, mà hồ sơ chỉ do import tạo, mà import cần một kỳ | Vòng lặp chết #1 — chạy câu `INSERT INTO Lecturers` ở bước 2 |
| `TRANSITION_PRECONDITIONS_NOT_MET` không rõ thiếu gì | Chưa đọc preflight | Luôn gọi `/transitions/preflight` trước |

---

## B.6 — ĐỢT 4: FWK (18 endpoint)

Mục tiêu: publish được khung (mở khoá cho ACD/SCH), và xác minh `BR-21` — khung đã publish là **chỉ đọc**.

> **Phân quyền của FWK là `ProgramManager`, không phải `Admin`.** Khung là cấu hình toàn hệ thống,
> không thuộc nhóm hay mốc nào, nên module này **cố ý không có lớp 2 `NFR-05`**. Đừng báo đó là thiếu sót.

| # | Mục tiêu / Lý do | Request | Input | Expected output |
| --- | --- | --- | --- | --- |
| **F-01** | Xem 3 khung đã seed | `GET /frameworks` (PM) | — | `200` · `SE-REVIEW-1 v1` (12 nhận định) · `SE-REVIEW-2 v1` (13) · `SE-COMMITTEE-1.1 v1` (25), tất cả `status = "Draft"` |
| **F-02** | ⭐ **Preflight publish — biết còn thiếu ô nào** | `GET /frameworks/{id}/publish/preflight` | — | `200` · danh sách ô trống (ngưỡng, `CheckKey` chưa chốt). Đây là 4 việc chờ GVHD ở SRS §5.4 |
| **F-03** | Publish khi chưa đủ | `POST /frameworks/{id}/publish` | — | `400` · `FRAMEWORK_NOT_READY_TO_PUBLISH` + danh sách y như F-02 |
| **F-04** | Điền nhận định còn thiếu | `PUT /claims/{claimId}` (PM) | `{"code":"R1-05","category":"Scope","title":"...","valueType":"Boolean","scope":"Team","comparator":"Eq","isCritical":true}` | `200` |
| **F-05** | Nguồn bằng chứng của nhận định | `PUT /claims/{claimId}/sources` | `{"sources":[{"source":"Manual","isRequired":true,"origin":"Council","checkKey":"R1-05","passThreshold":1}]}` | `200`. `CheckKey` lạ → `400 CLAIM_SOURCE_CHECK_KEY_UNKNOWN` |
| **F-05b** | ⭐ **Nguồn AI không dùng cho nhận định cá nhân** (`BR-22`) | `PUT /claims/{claimId}/sources` trên claim có `scope = "Individual"` | `{"sources":[{"source":"Ai","checkKey":"<một AI check key>"}]}` | `400` · `CLAIM_SOURCE_AI_NOT_ALLOWED_FOR_INDIVIDUAL` — AI đánh giá **sản phẩm**, không đánh giá người |
| **F-06** | Neo tiêu chuẩn | `PUT /claims/{claimId}/standard-refs` | `{"standardRefs":[{"standard":"ISO25010","reference":"§4.2","note":"..."}]}` | `200` |
| **F-07** | ⭐ **Publish thành công — mở khoá ACD** | `POST /frameworks/{id}/publish` | — | `200` · `status = "Published"`. Giờ C-19/C-20 chạy được |
| **F-08** | ⭐ **`BR-21` — publish là cửa một chiều** | `PATCH /frameworks/{id}` trên khung vừa publish | `{"name":"Đổi tên"}` | `400` · `FRAMEWORK_NOT_EDITABLE`. Thử tiếp `POST /frameworks/{id}/claims`, `PUT /claims/{id}`, `DELETE /claims/{id}`, `PUT .../score-components` — **cả 8 command ghi phải cùng mã lỗi này** (chúng đi qua `FrameworkEditGuard`) |
| **F-09** | Publish hai lần | `POST /frameworks/{id}/publish` lại | — | `400` · `FRAMEWORK_ALREADY_PUBLISHED` |
| **F-10** | Tạo phiên bản mới để sửa | `POST /frameworks/{id}/versions` (PM) | `{"name":"SE-REVIEW-1 v2"}` | `201` · bản `Draft` mới. Đã có bản Draft → `409 FRAMEWORK_DRAFT_VERSION_EXISTS` |
| **F-11** | So sánh hai phiên bản | `GET /frameworks/{idV2}/diff?against={idV1}` | — | `200` · thêm / bớt / đổi. Cùng version → `400 FRAMEWORK_DIFF_SAME_VERSION`; khác `Code` → `400 FRAMEWORK_DIFF_CODE_MISMATCH` |
| **F-12** | Lịch sử theo mã khung | `GET /framework-codes/SE-REVIEW-1/history` | — | `200` · ⚠️ route **tuyệt đối**, không nằm dưới `/frameworks/{id}` |
| **F-13** | ⭐ **Nơi khung đang được dùng** — nay có dữ liệu thật | `GET /frameworks/{id}/usages` | — | `200` · `rounds[]` **và** `decisions[]` đều có dữ liệu. Trường `decisionsNotAvailableYet` đã **biến mất** cùng đợt TRI |
| **F-14** | Thành phần điểm — chỉ cho mốc có điểm | `PUT /frameworks/{id}/score-components` trên khung `ScopeReview` (PassFail) | — | `400` · `SCORE_COMPONENTS_NOT_ALLOWED` |
| **F-15** | Tổng trọng số thành phần điểm | Cùng endpoint, khung `DefenseCommittee` | Tổng ≠ 100 | `400` · `SCORE_COMPONENT_WEIGHT_SUM_INVALID` |
| **F-16** | ⭐ **Dựng khung `SE-DEFENSE-1.2` để test đợt 11** | `POST /frameworks` → `PUT .../score-components` → `POST .../publish` | `{"code":"SE-DEFENSE-1.2","milestoneType":"DefenseCommittee","name":"Defense 1.2","passScoreThreshold":5.0}`, rồi components tổng 100 | `201` → `200` → `200`. **Không làm bước này thì nhóm 4 của đợt 11 không test được** |
| **F-17** | Deny sai vai | `POST /frameworks` bằng token **Admin** | — | `403` · `FORBIDDEN_ROLE` |

**Lỗi hay gặp ở đợt 4:**

| Triệu chứng | Nguyên nhân | Cách sửa |
| --- | --- | --- |
| `FRAMEWORK_NOT_READY_TO_PUBLISH` mà không biết thiếu gì | Chưa đọc preflight | `GET /frameworks/{id}/publish/preflight` liệt kê **đúng** ô còn trống |
| Lỡ publish khung chưa chốt số, muốn sửa | `BR-21` không cho sửa — đúng thiết kế, để kết quả một kỳ đã đóng vẫn giải thích được | `POST /frameworks/{id}/versions` tạo v2 rồi sửa trên đó |
| `403 FORBIDDEN_ROLE` với token Admin | FWK là của `ProgramManager` kể từ bản SRS 1.1 | Dùng token PM (`{{tokenPm}}`) |
| `CLAIM_SOURCE_CHECK_KEY_UNKNOWN` với key trông hợp lệ | Danh mục tra bằng hằng số: 15 rule key + 6 metric key + 6 AI check key | Xem `FrameworkCheckKeys`; key mới phải nới hằng số đó rồi deploy |
| Không tìm thấy khung `SE-DEFENSE-1.2` | Chưa seed (chờ GVHD chốt thành phần điểm) | Làm F-16 |

---

## B.7 — ĐỢT 5: REG (20 endpoint)

Mục tiêu: vòng đời phiếu đăng ký và **ba khoá** của module.

| # | Mục tiêu / Lý do | Request | Input | Expected output |
| --- | --- | --- | --- | --- |
| **R-01** | Nạp phiếu gốc v1 | `POST /teams/{id}/registration-versions/v1` (PM/Lecturer) · `multipart` | `file` = PDF phiếu; `features[]` tuỳ chọn | `201`. Đã có → `409 REGISTRATION_INITIAL_VERSION_EXISTS` |
| **R-02** | Phiếu gốc là bất biến | `PATCH /registration-versions/{v1Id}` | — | `400` · `REGISTRATION_INITIAL_VERSION_IMMUTABLE` |
| **R-03** | Nhóm tạo phiên bản mới | `POST /teams/{id}/registration-versions` (Student leader) | — | `201` · `Draft`. Chưa có v1 → `400 REGISTRATION_INITIAL_VERSION_MISSING`. Đang có bản chờ duyệt → `409 REGISTRATION_VERSION_PENDING` |
| **R-04** | Sửa nội dung | `PATCH /registration-versions/{id}` | `{"features":[{"code":"F01","title":"...","actorName":"Tài xế","priority":"Must","isOutOfScope":false}],"changes":[{"changeType":"Add","description":"Thêm tính năng F01","reference":"BM03 §2"}]}` | `200`. Không phải `Draft` → `400 REGISTRATION_VERSION_NOT_DRAFT` |
| **R-05** | **Phải nêu lý do thay đổi** | `PATCH` với `features` đổi nhưng `changes` rỗng | — | `400` · `REGISTRATION_CHANGE_REASON_REQUIRED` |
| **R-05b** | ⭐ **`reasonActionItemId` nay được kiểm** | `PATCH /registration-versions/{id}` | `{"changes":[{"changeType":"Modify","description":"...","reasonActionItemId":99999}]}` | Lỗi — khoá ngoại tới `ActionItems` đã có (migration `RegFormChangeActionItemFk`). **Trước đợt TRI endpoint này nhận giá trị bừa mà không kiểm** |
| **R-06** | Gửi duyệt | `POST /registration-versions/{id}/submit` (Student) | — | `200`. Thiếu file → `400 REGISTRATION_FILE_REQUIRED` |
| **R-07** | ⭐ Lớp 2 — GVHD **của nhóm khác** duyệt | `POST /registration-versions/{id}/approve` bằng Lecturer không hướng dẫn nhóm đó | — | `403` · `FORBIDDEN_ASSIGNMENT` |
| **R-08** | GVHD đúng duyệt | Cùng endpoint, đúng GVHD | — | `200`. Chưa `Submitted` → `400 REGISTRATION_VERSION_NOT_SUBMITTED` |
| **R-09** | Trả lại **phải có lý do** | `POST /registration-versions/{id}/return` | `{"comment":""}` | `400` · `REGISTRATION_RETURN_COMMENT_REQUIRED` |
| **R-10** | ⭐ **Khoá 1 — chốt baseline** (`BR-25`) | `POST /registration-versions/{id}/baseline` (Lecturer) | — | `200`. Chưa `Approved` → `400 REGISTRATION_VERSION_NOT_APPROVED`; chưa có tính năng → `400 REGISTRATION_FEATURES_REQUIRED`; kỳ chưa đặt hạn → `400 BASELINE_DEADLINE_NOT_SET`; quá hạn → `400 BASELINE_DEADLINE_PASSED`; đã có → `409 REGISTRATION_BASELINE_EXISTS` |
| **R-11** | Tạo use case | `POST /teams/{id}/use-cases` (Student) | `{"code":"UC-01","name":"Đặt chỗ trước","featureId":5,"registeredInReport3":true,"transactionCount":3,"teamStatus":"Planned"}` | `201`. Trùng mã → `409 USE_CASE_CODE_TAKEN` |
| **R-12** | **Tính năng phải nằm trong baseline** | Cùng endpoint, `featureId` ngoài baseline | — | `400` · `USE_CASE_FEATURE_NOT_IN_BASELINE` |
| **R-13** | ⭐ **Khoá 2 — GVHD xác nhận use case** | `POST /teams/{id}/use-cases/confirm` (Lecturer của nhóm) | `{"useCaseIds":[1,2,3]}` | `200` |
| **R-14** | Khoá 2 có hiệu lực | `PATCH /use-cases/{id}` sau khi confirm | — | `400` · `USE_CASES_LOCKED` |
| **R-15** | Workflow demo | `POST /teams/{id}/demo-workflows` (Student) | `{"code":"WF-01","title":"Đặt và thanh toán","actors":"Tài xế","preconditions":"Đã đăng nhập","expectedResult":"Có vé","hasExceptionBranch":true,"durationMinutes":5,"useCaseIds":[1,2]}` | `201`. Vượt trần → `400 DEMO_WORKFLOW_LIMIT_REACHED`; use case không thuộc nhóm → `400 DEMO_WORKFLOW_USE_CASE_NOT_IN_TEAM` |
| **R-16** | ⭐ **Khoá 3 — đóng băng workflow** | `POST /teams/{id}/demo-workflows/freeze` (Lecturer) | — | `200`. Chưa đủ điều kiện → `400 DEMO_WORKFLOWS_NOT_READY_TO_FREEZE`; đã đóng → `409 DEMO_WORKFLOWS_ALREADY_FROZEN`. ⚠️ Nay `FR-TRI-06` **cũng** gọi chính command này sau khi công bố quyết định Review 2 (T-30) |
| **R-17** | Khoá 3 có hiệu lực | `PATCH /demo-workflows/{id}` sau freeze | — | `400` · `DEMO_WORKFLOWS_FROZEN` |
| **R-17b** | 🆕 ⭐ **Nhánh phản biện sửa được workflow đã chốt** (`FR-REG-09`, 2026-11-23) | `PATCH /demo-workflows/{id}` sau freeze, bằng token **phản biện của nhóm** | `{"title":"...","changeNote":"Phản biện yêu cầu đổi luồng demo"}` | `200` — không bị `DEMO_WORKFLOWS_FROZEN`. Guard là `IAssignmentGuard.IsTeamReviewerAsync`, hỏi theo **NHÓM** chứ không theo lượt: `FR-REG-09` nói về *"GVHD hoặc phản biện"* của nhóm, không về một buổi cụ thể |
| **R-17c** | Người ngoài vẫn bị chặn | Cùng endpoint, token Lecturer không phải GVHD và không phải phản biện của nhóm | — | `403` · `FORBIDDEN_ASSIGNMENT` |
| **R-18** | **Ma trận truy vết** — đầu ra chính của module | `GET /teams/{id}/traceability-matrix` | — | `200` · Feature → UseCase → Workflow |
| **R-19** | Xuất ma trận | `GET /teams/{id}/traceability-matrix/export` | — | `200` · file |
| **R-20** | Deny: Student xem nhóm khác | `GET /teams/{otherId}/registration-versions` | — | `404` (giấu sự tồn tại) hoặc `403 FORBIDDEN_ASSIGNMENT` tuỳ endpoint |

**Lỗi hay gặp ở đợt 5:**

| Triệu chứng | Nguyên nhân | Cách sửa |
| --- | --- | --- |
| `BASELINE_DEADLINE_NOT_SET` | Kỳ chưa có `baselineDeadline` | `PATCH /terms/{id}` đặt `baselineDeadline` (PM gia hạn được) |
| `BASELINE_DEADLINE_PASSED` | `baselineDeadline` của kỳ đã qua — dễ gặp nếu bạn đặt hạn theo một ngày cố định lúc tạo kỳ | PM `PATCH /terms/{id}` dời hạn (SRS §5.4: việc gia hạn là của Program Manager) |
| `USE_CASES_LOCKED` mà muốn sửa tiếp | Đúng thiết kế — khoá 2 mở qua EVD | Test tiếp ở đợt 7 |
| `REGISTRATION_VERSION_PENDING` | Còn một bản đang chờ duyệt | Duyệt hoặc trả lại bản đó trước |

---

## B.8 — ĐỢT 6: SCH (27 endpoint)

Mục tiêu: chạy trọn một lần xếp lịch, và xác minh phân quyền `+council(session)` — nền của OBS, AI và TRI.

| # | Mục tiêu / Lý do | Request | Input | Expected output |
| --- | --- | --- | --- | --- |
| **S-01** | Mẫu khung giờ (`NFR-21` — không hard-code giờ) | `GET /slot-templates` → `PUT /slot-templates` (Admin) | `{"slots":[{"slotNumber":1,"startTime":"07:00","endTime":"09:15","isActive":true},{"slotNumber":2,"startTime":"09:30","endTime":"11:45","isActive":true}]}` | `200`. Giờ chồng nhau → `400 SLOT_TEMPLATE_OVERLAP` |
| **S-02** | Phòng | `POST /rooms` (PM) | `{"code":"BE-301","building":"Beta"}` | `201`. Trùng → `409 ROOM_CODE_TAKEN` |
| **S-03** | Sinh khung giờ cho mốc | `POST /rounds/{id}/time-slots` (PM) | `{"reviewDates":["2026-12-10","2026-12-11"]}` | `201`. Chưa có mẫu active → `400 NO_ACTIVE_SLOT_TEMPLATE`; đã sinh → `409 TIME_SLOT_ALREADY_EXISTS` |
| **S-04** | GV đăng ký lịch rảnh | `PUT /rounds/{id}/my-availability` (Lecturer) | `{"timeSlotIds":[11,12,13,14,15,16]}` | `200`. Slot không thuộc mốc → `400 TIME_SLOT_NOT_IN_ROUND` |
| **S-05** | Nhóm đăng ký lịch rảnh | `PUT /rounds/{id}/teams/{teamId}/availability` (Student leader) | `{"timeSlotIds":[11,12,13,14,15,16]}` | `200`. **Thiếu số slot tối thiểu** (`requiredTeamSlots` của chính mốc đó — C-19 tạo mốc với `6`; bỏ trống lúc tạo thì mặc định `AcademicDefaults.RequiredTeamSlots` = **10**) → `400 TEAM_SLOT_COUNT_INVALID` |
| **S-06** | Hết hạn đăng ký | Cùng endpoint sau `slotRegistrationDeadline` | — | `400` · `SLOT_REGISTRATION_DEADLINE_PASSED` |
| **S-07** | Mốc không ở trạng thái đăng ký | Cùng endpoint trên mốc `Closed` | — | `400` · `SLOT_REGISTRATION_CLOSED` |
| **S-08** | ⭐ **Chạy thuật toán xếp lịch (pha 1)** | `POST /rounds/{id}/schedule-runs` (PM) | `{"workloadBalanceWeight":1.0,"slotFillWeight":1.0,"consecutiveSlotWeight":0.5,"reviewDaySpreadWeight":0.5}` | `202` · `data.id`, `status = "Running"`. ⚠️ Trọng số là **tham số**, không hard-code (`NFR-21`) |
| **S-09** | Poll kết quả | `GET /schedule-runs/{id}` | — | `Running` → `Succeeded` / `Failed`. `Failed` kèm ràng buộc bị vi phạm |
| **S-10** | Áp kết quả | `POST /schedule-runs/{id}/apply` | — | `200`. Chưa `Succeeded` → `400 SCHEDULE_RUN_NOT_SUCCEEDED`; đã áp → `409 SCHEDULE_RUN_ALREADY_APPLIED` |
| **S-11** | Xếp phòng (pha 2) | `POST /rounds/{id}/room-assignment-runs` (PM) | — | `202`. Chưa áp pha 1 → `400 SCHEDULE_PHASE1_NOT_APPLIED` |
| **S-12** | Tạo hội đồng thủ công | `POST /rounds/{id}/councils` (PM) | `{"code":"R3-C01","members":[{"lecturerId":2,"councilRole":"Chair"},{"lecturerId":3,"councilRole":"Member"}],"assignments":[{"timeSlotId":11,"teamIds":[1,2,3]}]}` | `201`. Trùng mã → `409 COUNCIL_CODE_TAKEN`; vượt sức chứa → `400 COUNCIL_SLOT_CAPACITY_REACHED`; vi phạm ràng buộc → `400 SCHEDULE_CONSTRAINT_VIOLATED` |
| **S-13** | Xoá hội đồng đã có lượt | `DELETE /councils/{id}` | — | `409` · `COUNCIL_HAS_SESSIONS` |
| **S-14** | ⭐ **Thay thành viên khi lượt `InProgress`** | `PUT /councils/{id}/members/{lecturerId}` | `{"newLecturerId":5,"reason":"GV bận đột xuất"}` | `409` · `COUNCIL_NOT_REPLACEABLE` — **chặn có chủ ý**, chờ GVHD chốt |
| **S-15** | Gán phòng | `PUT /council-slots/{id}/room` (PM) | `{"roomId":3}` | `200`. Phòng đã có hội đồng khác cùng giờ → `409 ROOM_OCCUPIED`; phòng tắt → `400 ROOM_INACTIVE` |
| **S-16** | Dời lượt sang slot khác | `PUT /review-sessions/{id}/slot` (PM) | `{"councilId":4,"timeSlotId":15}` | `200`. Lượt đã xong → `409 SESSION_ALREADY_COMPLETED` |
| **S-17** | ⭐ **Huỷ lượt — nay bị chặn khi đã công bố** | `POST /review-sessions/{id}/cancel` (PM) | `{"reason":"Nhóm xin hoãn"}` | `200`. Đã huỷ → `409 SESSION_ALREADY_CANCELLED`. **Quyết định đã `Approved`/`Published` → bị chặn** (thêm cùng đợt TRI; trước đó không chặn) |
| **S-18** | Công bố lịch | `POST /rounds/{id}/schedule/publish` (PM) | — | `200` · gửi thông báo. Chưa đủ điều kiện → `400 SCHEDULE_NOT_READY_TO_PUBLISH` |
| **S-19** | **Lịch cá nhân** — mỗi vai thấy khác nhau | `GET /me/schedule?roundId=2` | — | `200`. Student thấy lượt của nhóm mình; Lecturer thấy lượt mình ngồi hội đồng. **Test bằng cả 2 vai** |
| **S-20** | Deny sai vai | `POST /rounds/{id}/schedule-runs` bằng Lecturer | — | `403` · `FORBIDDEN_ROLE` |

**Lỗi hay gặp ở đợt 6:**

| Triệu chứng | Nguyên nhân | Cách sửa |
| --- | --- | --- |
| `NO_ACTIVE_SLOT_TEMPLATE` | Chưa khai mẫu khung giờ | `PUT /slot-templates` (Admin) trước |
| Schedule run `Failed` liên tục | Lịch rảnh của GV/nhóm không giao nhau đủ | Thêm `timeSlotIds` cho GV; hoặc giảm `requiredTeamSlots` |
| `SCHEDULE_CONSTRAINT_VIOLATED` khi tạo hội đồng tay | GVHD của nhóm không được chấm chính nhóm đó | Đổi thành viên hội đồng |
| `ROUND_NOT_SCHEDULING` | Mốc chưa chuyển sang trạng thái xếp lịch | `POST /rounds/{id}/transitions` → `Scheduling` |
| `TEAM_SLOT_COUNT_INVALID` | Gửi < `requiredTeamSlots` của mốc (mặc định **10**) | Gửi đủ số slot, hoặc khai `requiredTeamSlots` nhỏ hơn lúc tạo mốc / `PATCH /rounds/{id}` |

---

## B.9 — ĐỢT 7: EVD (11 endpoint)

Mục tiêu: upload minh chứng, và xác minh **niêm phong** — chỗ tranh chấp đồng thời nguy hiểm nhất hệ thống,
và **điều kiện bắt buộc** của cả OBS, AI và TRI.

| # | Mục tiêu / Lý do | Request | Input | Expected output |
| --- | --- | --- | --- | --- |
| **E-01** | Loại tài liệu | `GET /artifact-types` → `POST /artifact-types` (Admin) | `{"code":"EXTRA_DOC","name":"Tài liệu bổ sung","sortOrder":99}` | `201`. Trùng → `409 ARTIFACT_TYPE_CODE_TAKEN` |
| **E-02** | Đăng ký repository (`FR-EVD-07`) | `POST /teams/{teamId}/repository` (Student) | `{"repository":"https://github.com/fpt-capstone-fa26/smartpark","defaultBranch":"main"}` | `200`. URL sai dạng → `400 REPOSITORY_URL_INVALID`; không đọc được → `400 REPOSITORY_NOT_ACCESSIBLE`; nhóm khác đã đăng ký → `409 REPOSITORY_TAKEN_BY_ANOTHER_TEAM` |
| **E-03** | Xem bộ minh chứng | `GET /rounds/{roundId}/teams/{teamId}/submission` | — | `200` · `status`, `lockAt`, `sealedAt`, `commitSha` |
| **E-04** | ⭐ **Upload file** | `POST /rounds/{roundId}/teams/{teamId}/submission/artifacts` (Student) · `multipart` | `file` + `artifactTypeCode=REPORT_4` | `201` · `sha256` của file (`NFR-12`) |
| **E-05** | File quá lớn | Cùng endpoint | File > **50 MB** | `413` · `PAYLOAD_TOO_LARGE` |
| **E-06** | ⭐ **Chống file thực thi đổi tên** (`NFR-07`) | Cùng endpoint | Đổi tên một `.exe` thành `.pdf` rồi upload | `400` · `ARTIFACT_SIGNATURE_MISMATCH` — server đọc **chữ ký đầu file**, không tin phần mở rộng |
| **E-07** | File rỗng | Cùng endpoint | File 0 byte | `400` · `ARTIFACT_CONTENT_REQUIRED` |
| **E-08** | Loại tài liệu đã tắt | Cùng endpoint, type `IsActive = false` | — | `400` · `ARTIFACT_TYPE_INACTIVE_FOR_UPLOAD` |
| **E-09** | Ngoài cửa sổ nộp | Cùng endpoint trên mốc đã đóng | — | `400` · `SUBMISSION_WINDOW_NOT_OPEN` |
| **E-10** | Chốt bộ minh chứng | `POST /submissions/{id}/finalize` (Student) | — | `200`. Chưa có file nào → `400 SUBMISSION_EMPTY`; không ở `Draft` → `400 SUBMISSION_NOT_DRAFT` |
| **E-11** | Mở lại trước `LockAt` | `POST /submissions/{id}/unfinalize` | — | `200`. Quá `LockAt` → `400 SUBMISSION_LOCK_PASSED` |
| **E-12** | ⭐ **Niêm phong tự động** (`FR-EVD-05`, job 5 phút) | Chờ tới sau `lockAt` | — | `GET .../submission` → `status = "Sealed"`, `sealedAt` có giá trị, `commitSha` = HEAD tại lúc `LockAt` (`BR-18`). **Đây là điều kiện của E-17, đợt 8 và đợt 10** |
| **E-13** | Niêm phong vẫn chạy khi GitHub lỗi (`NFR-10`) | Tắt mạng / đặt token sai rồi chờ job | — | Vẫn `Sealed`, `commitSha = null`. **Đúng thiết kế** |
| **E-14** | Ghi sau niêm phong | `POST .../artifacts` trên submission đã `Sealed` | — | `423` · `SUBMISSION_SEALED` |
| **E-15** | Tải file — qua endpoint, **không** phải file tĩnh | `GET /artifacts/{id}/file` | — | `200` · file. File nằm **ngoài web root** (`NFR-07`) |
| **E-16** | Deny: tải file của nhóm khác | Cùng endpoint, token Student nhóm khác | — | `404` (giấu sự tồn tại) |
| **E-17** | ⭐ **Niêm phong mở khoá 2 của REG** | Sau E-12, thử lại R-14 (`PATCH /use-cases/{id}`) | — | Hành vi đổi — kiểm chứng `USE_CASES_LOCKED` được mở đúng chỗ |

**Lỗi hay gặp ở đợt 7:**

| Triệu chứng | Nguyên nhân | Cách sửa |
| --- | --- | --- |
| Chờ mãi không thấy `Sealed` | Job chạy mỗi 5 phút, hoặc `Sealing:Enabled = false` | Kiểm `Sealing:Enabled = true`; hạ `IntervalMinutes` = 1; xem log |
| `REPOSITORY_NOT_ACCESSIBLE` với repo riêng tư | `GitHub:AccessToken` trống → chỉ đọc được repo công khai | Điền PAT scope `repo`. ⚠️ GitHub App (`FR-EVD-07`) chưa làm |
| `.docx` bị báo `ARTIFACT_SIGNATURE_MISMATCH`? | **Không xảy ra** — `.docx/.pptx/.xlsx/.zip` dùng chung chữ ký `PK` | Giới hạn đã biết; mục tiêu `NFR-07` là chặn file thực thi |
| `commitSha = null` sau niêm phong | Nhóm chưa đăng ký repository (nhóm nào chưa chạy `E-02`), hoặc GitHub lỗi | Đúng thiết kế — lỗi GitHub **không** chặn niêm phong |
| Chưa có bộ nào `Sealed` để test đợt 8–11 | Niêm phong theo `LockAt`, mà `LockAt` sinh từ slot của lượt review | Nộp đủ tài liệu rồi `UPDATE Submissions SET LockAt = SYSUTCDATETIME() WHERE Id = <id>`, chờ ≤ 5 phút (hoặc `Sealing:IntervalMinutes` = 1) |
| Upload ở Swagger không thấy field file | Content type sai | Chọn `multipart/form-data` |

---

## B.10 — ĐỢT 8: OBS (26 endpoint)

Mục tiêu: ba cửa phân quyền của module, ba khoá, và biên bản có kiểm soát đồng thời.

> **Ba cửa phân quyền (`ObservationAccess`)** — nhớ trước khi test, nó giải thích hầu hết lỗi 403 ở đây:
> 1. Đánh giá nội bộ + điểm OGA → **chỉ Lecturer**
> 2. Khai đóng góp → **chỉ Student**
> 3. Mọi thứ trong một lượt review → **chỉ Lecturer**, và phải là thành viên hội đồng của **chính lượt đó**

| # | Mục tiêu / Lý do | Request | Input | Expected output |
| --- | --- | --- | --- | --- |
| **O-01** | GVHD ghi đánh giá nội bộ | `PUT /rounds/{roundId}/teams/{teamId}/internal-judgments` (Lecturer) | `{"claims":[{"claimId":1,"value":"true","note":"Phạm vi rõ ràng"}]}` | `200` |
| **O-02** | ⭐ Cửa 1 — Student bị chặn | Cùng endpoint, token Student | — | `403` · `FORBIDDEN_ROLE` |
| **O-03** | ⭐ Lớp 2 — GV không hướng dẫn nhóm | Cùng endpoint, Lecturer khác | — | `403` · `FORBIDDEN_ASSIGNMENT` |
| **O-04** | Nhận định phải thuộc khung của mốc | Cùng endpoint, `claimId` của khung khác | — | `400` · `CLAIM_NOT_IN_ROUND_FRAMEWORK` |
| **O-05** | Nhận định phải là nguồn thủ công | Cùng endpoint, claim có `source = "Metric"` | — | `400` · `CLAIM_SOURCE_NOT_MANUAL` |
| **O-06** | Giá trị sai kiểu | Cùng endpoint, `value = "abc"` cho claim Boolean | — | `400` · `CLAIM_VALUE_INVALID` |
| **O-07** | Nhận định cá nhân phải có `studentId` | Cùng endpoint, claim `Scope = "Individual"` thiếu `studentId` | — | `400` · `CLAIM_STUDENT_SCOPE_MISMATCH` |
| **O-08** | Nhận định quan trọng phải có ghi chú | Cùng endpoint, claim `isCritical` không có `note` | — | `400` · `JUDGMENT_NOTE_REQUIRED` |
| **O-09** | ⭐ Cửa 2 — Student khai đóng góp | `PUT /rounds/{roundId}/teams/{teamId}/contributions` (Student) | `{"rows":[{"studentId":10,"share":0.25},{"studentId":11,"share":0.25},{"studentId":12,"share":0.25},{"studentId":13,"share":0.25}]}` | `200` |
| **O-10** | **Tổng tỷ lệ phải bằng 1** | Cùng endpoint, tổng ≠ 1 | — | `400` · `CONTRIBUTION_SHARE_SUM_INVALID` |
| **O-11** | Đủ và đúng thành viên | Cùng endpoint, thiếu/thừa thành viên | — | `400` · `CONTRIBUTION_MEMBERS_MISMATCH` |
| **O-12** | ⭐ Cửa 2 — Lecturer bị chặn **ghi** | Cùng endpoint, token Lecturer | — | `403` · `FORBIDDEN_ROLE` |
| **O-13** | GVHD xác nhận đóng góp | `POST /rounds/{roundId}/teams/{teamId}/contributions/confirm` (Lecturer) | — | `200`. Sau đó O-09 → `423 OBSERVATION_SEALED` |
| **O-14** | Điểm OGA | `PUT /teams/{teamId}/oga-scores` (Lecturer) | `{"scores":[{"ogaComponentId":1,"studentId":10,"score":8.5}]}` | `200`. Kỳ chưa khai thành phần → `400 OGA_COMPONENTS_NOT_CONFIGURED`; không thuộc kỳ → `400 OGA_COMPONENT_NOT_IN_TERM`; đã khoá → `423 OGA_SCORES_LOCKED` |
| **O-15** | Điều kiện dự hội đồng của từng cá nhân | `GET /rounds/{roundId}/teams/{teamId}/individual-eligibility` | — | `200` · mỗi sinh viên một dòng kèm lý do |
| **O-16** | ⭐ **Mở lượt review** | `POST /review-sessions/{id}/open` (Lecturer trong hội đồng) | — | `200` · `status = "InProgress"`. Minh chứng chưa niêm phong → `400 SUBMISSION_NOT_SEALED`; lượt không mở được → `400 REVIEW_SESSION_NOT_OPENABLE` |
| **O-17** | ⭐ Lớp 2 `+council(session)` — GV **không** trong hội đồng | Cùng endpoint, Lecturer khác | — | `403` · `FORBIDDEN_ASSIGNMENT` (qua `EnsureCouncilMemberOfSessionAsync`) |
| **O-18** | Đánh giá của hội đồng | `PUT /review-sessions/{id}/external-judgments` | `{"claims":[{"claimId":3,"value":"true","note":"..."}]}` | `200`. Lượt chưa mở → `400 REVIEW_SESSION_NOT_IN_PROGRESS` |
| **O-19** | Kết quả demo | `PUT /review-sessions/{id}/demo-results` | `{"demoBuildSha":"a1b2c3d","workflows":[{"workflowId":1,"result":"Pass"}],"useCases":[{"useCaseId":1,"result":"Pass"}]}` | `200`. Không thuộc nhóm → `400 DEMO_TARGET_NOT_IN_TEAM` |
| **O-20** | Lỗi phát hiện khi demo | `POST /review-sessions/{id}/demo-issues` | `{"severity":"Major","title":"Thanh toán sai số tiền","stepsToReproduce":"1. Đặt chỗ 2. Thanh toán","workflowId":1}` | `201` |
| **O-21** | Điểm danh | `PUT /review-sessions/{id}/attendance` | `{"rows":[{"studentId":10,"isPresent":true},{"studentId":11,"isPresent":false}]}` | `200`. Không thuộc nhóm → `400 ATTENDANCE_STUDENT_NOT_IN_TEAM` |
| **O-22** | ⭐⭐ **Niêm phong đánh giá** (`BR-31`) — **cửa vào đợt 10 và 11** | `POST /review-sessions/{id}/lock-judgments` (Lecturer) | — | `200`. Đã khoá → `409 JUDGMENTS_ALREADY_LOCKED`. **Mở `claim-results`, `findings`, `resolve`, `defense-scores`** |
| **O-23** | ⭐ **`FORBIDDEN_BEFORE_JUDGMENT_LOCK`** | `GET /teams/{teamId}/analytics` **trước** O-22, bằng token thành viên hội đồng | — | `403` · `FORBIDDEN_BEFORE_JUDGMENT_LOCK`. Sau O-22 → `200` |
| **O-24** | Sau niêm phong không ghi được | `PUT /review-sessions/{id}/external-judgments` sau O-22 | — | `423` · `OBSERVATION_SEALED` |
| **O-25** | Đóng lượt | `POST /review-sessions/{id}/close` | — | `200`. Chưa khoá đánh giá → `400 JUDGMENTS_NOT_LOCKED`; chưa điểm danh đủ → `400 ATTENDANCE_INCOMPLETE` |
| **O-26** | Biên bản — thêm dòng | `POST /review-sessions/{id}/minutes` (Lecturer) | `{"content":"Hội đồng yêu cầu bổ sung test case"}` | `201` · `data.rowVersion` |
| **O-27** | ⭐ **`If-Match` bắt buộc** | `PATCH /minutes/{entryId}` **không** gửi header | `{"content":"Sửa lại"}` | `428` · `PRECONDITION_REQUIRED` |
| **O-28** | ⭐ **Xung đột đồng thời** | `PATCH /minutes/{entryId}` với `If-Match: 1` khi dòng đã `rowVersion: 2` | — | `409` · `MINUTE_ENTRY_CONFLICT` → đọc lại `GET /minutes` |
| **O-29** | Sửa đúng | `PATCH /minutes/{entryId}` · `If-Match: 2` | `{"content":"Sửa lại"}` | `200` · `rowVersion` thành 3 |
| **O-30** | Biên bản chỉ đọc sau khi đóng lượt | `POST /review-sessions/{id}/minutes` sau O-25 | — | `400` · `MINUTES_READ_ONLY` |
| **O-31** | Hồ sơ minh chứng | `GET /submissions/{id}/dossier` | — | `200` · dựng lúc đọc. Phần Industry bị che với hội đồng chưa khoá, nhưng **vẫn trả hồ sơ** — khác ba endpoint của ANL nơi họ nhận 403, vì hồ sơ là thứ họ phải đọc để chuẩn bị buổi. Chưa đủ điều kiện → `404 DOSSIER_NOT_AVAILABLE` |
| **O-31b** | 🆕 ⭐⭐ **`aiFindings`: mảng rỗng ≠ `null`** (đổi 2026-11-23) | `GET /submissions/{id}/dossier` sau một lần chạy AI `Succeeded` (AI-06) | — | `aiFindings` = **mảng** phát hiện của lần chạy `Succeeded` gần nhất, đã bỏ các phát hiện `Dismissed`. **`[]`** = AI chạy xong và không nêu gì · **`null`** = chưa có lần chạy nào thành công, lý do ở `unavailableReason`. Gộp hai thứ đó là **nói sai với hội đồng** |
| **O-31c** | `unavailableReason` tách hai phần | Cùng endpoint, một nhóm **chưa chạy `E-02`** (chưa khai repository) nhưng AI đã chạy | — | Số liệu commit và kết quả AI có **lý do riêng** — AI chạy được cả khi chưa có repository (`BR-34`) |
| **O-32** | ⚠️ **Realtime chưa có** | Mở 2 tab, tab A thêm dòng biên bản | — | Tab B **không** tự thấy. **Biết trước, không báo lỗi** |

**Lỗi hay gặp ở đợt 8:**

| Triệu chứng | Nguyên nhân | Cách sửa |
| --- | --- | --- |
| `400 SUBMISSION_NOT_SEALED` khi mở lượt | Minh chứng chưa qua job niêm phong | Hoàn tất đợt 7. Trên database trống không có bộ nào `Sealed` sẵn — xem cách dựng ở bảng lỗi đợt 7 |
| `403 FORBIDDEN_ASSIGNMENT` dù đúng là Lecturer | Không phải thành viên hội đồng của **chính lượt đó** | `GET /auth/me` → `assignments.councilMemberships` |
| `428 PRECONDITION_REQUIRED` | Quên header `If-Match` | Thêm `If-Match: {rowVersion}` |
| `409 MINUTE_ENTRY_CONFLICT` | Người khác vừa sửa dòng đó | Đọc lại rồi gửi `rowVersion` mới — **đúng thiết kế** |
| `423 OBSERVATION_SEALED` | Đã `lock-judgments` | Không mở lại được |
| `CLAIM_SOURCE_NOT_MANUAL` | Đang ghi tay một nhận định mà khung khai nguồn là metric/AI | Chọn claim `source = "Manual"` |
| `404 DOSSIER_NOT_AVAILABLE` | Chưa niêm phong, hoặc chưa đủ dữ liệu | Hoàn tất O-22 |

---

## B.11 — ĐỢT 9: ANL (5 endpoint)

Mục tiêu: chỉ số đóng góp và cảnh báo sớm — và **lớp phân quyền thứ ba** (`BR-31`).

| # | Mục tiêu / Lý do | Request | Input | Expected output |
| --- | --- | --- | --- | --- |
| **N-01** | Danh mục metric | `GET /metric-definitions` | — | `200` · 6 metric đã seed |
| **N-02** | ⭐ Đồng bộ repository thủ công | `POST /teams/{teamId}/repository/sync` (PM/Lecturer) | — | `202`. Chưa đăng ký repo → `400 REPOSITORY_NOT_REGISTERED`; gọi lại trong **10 phút** → `429 REPOSITORY_SYNC_TOO_SOON`; GitHub lỗi → `503 ANALYTICS_PROVIDER_UNAVAILABLE` |
| **N-03** | Chỉ số đóng góp của nhóm | `GET /teams/{teamId}/analytics` | — | `200` · commit, PR, dòng code theo từng thành viên. Công thức là **hàm Domain thuần** (`MetricCalculator`) nên tái lập được — `FR-ANL-03` yêu cầu nó đứng được trước hội đồng |
| **N-04** | Cảnh báo sớm | `GET /teams/{teamId}/early-warnings` | — | `200` · nhóm lệch đóng góp, nhóm ít hoạt động… |
| **N-05** | ⭐ **`BR-31` — lớp phân quyền thứ ba** | `GET /teams/{teamId}/analytics` **trước** khi `JudgmentLockedAt` có giá trị, bằng token thành viên hội đồng | — | `403` · `FORBIDDEN_BEFORE_JUDGMENT_LOCK`. `AnalyticsAccess` là chỗ duy nhất hiện thực lớp này cho ANL |
| **N-06** | Snapshot sau niêm phong | `GET /submissions/{id}/analytics-snapshot` | — | Ngay sau niêm phong: `409 ANALYTICS_SNAPSHOT_NOT_AVAILABLE`. Sau ≤ 5 phút: `200` |
| **N-07** | `line_coverage` rỗng | `GET /teams/{teamId}/analytics` | — | Metric SonarQube **không có dữ liệu** — chưa nối nguồn. Biết trước |

**Lỗi hay gặp ở đợt 9:**

| Triệu chứng | Nguyên nhân | Cách sửa |
| --- | --- | --- |
| `503 ANALYTICS_PROVIDER_UNAVAILABLE` | GitHub không với tới / hết hạn mức API | Kiểm mạng và `GitHub:AccessToken` |
| `429 REPOSITORY_SYNC_TOO_SOON` | Cooldown 10 phút | Chờ, hoặc hạ `Analytics:OnDemandSyncCooldownMinutes` |
| Analytics rỗng dù repo đã đăng ký | Job đồng bộ chạy mỗi 6 giờ | Gọi `POST /teams/{id}/repository/sync` để ép chạy ngay |
| `409 ANALYTICS_SNAPSHOT_NOT_AVAILABLE` mãi | `Analytics:JobsEnabled = false` | Bật lên; hoặc hạ `SnapshotIntervalMinutes` |

---

## B.12 — ĐỢT 10: AI (9 endpoint) 🆕

Mục tiêu: luồng chạy AI theo yêu cầu, và **bất đối xứng GVHD / hội đồng** — thứ dễ test sai nhất của module.

> ### ⚠️ Đọc trước khi bắt đầu
>
> **1. Không có `Ai:ApiKey` thì chỉ test được 4 trong 9 endpoint.** `POST /submissions/{id}/ai-runs`
> kiểm `client.IsConfigured` **trước mọi thứ khác** và trả `409 AI_PROVIDER_NOT_CONFIGURED`. Không có run
> thì không có `claim-results`, không có `findings`, không có gì để confirm/dismiss. Hai endpoint
> `ai-settings` và hai endpoint đọc danh sách run (trả mảng rỗng) vẫn test được.
>
> **2. Không có lần chạy AI nào sẵn.** Backend không còn seeder nghiệp vụ, nên mọi `AiRun` phải tự
> kích hoạt bằng `AI-06` trên một bộ minh chứng **đã `Sealed`** (xem đợt 7).
>
> **3. AI là *tư vấn*, không phải người chấm.** Mọi nhận xét phải do một người `confirm` hoặc `dismiss`
> (`FR-AI-04`). Kết quả của nó là **một trong ba trụ** của nhận định — trụ Industry — không bao giờ là kết luận.

| # | Mục tiêu / Lý do | Request | Input | Expected output |
| --- | --- | --- | --- | --- |
| **AI-00** | ⭐ **Không có khoá LLM** | `POST /submissions/{id}/ai-runs` khi `Ai:ApiKey` trống | `{"forceRerun":false}` | `409` · `AI_PROVIDER_NOT_CONFIGURED`. **Đây là trạng thái mặc định ở máy dev và nó hợp lệ** |
| **AI-01** | Công tắc AI của kỳ (`FR-AI-05`) | `GET /terms/{id}/ai-settings` (Admin) | — | `200` · `aiEnabled`. Giá trị khởi tạo lấy từ khoá `ai.enabled` (U-23) |
| **AI-02** | ⭐ **Tắt AI cho kỳ** | `PUT /terms/{id}/ai-settings` (Admin) | `{"aiEnabled":false}` | `200`. Rồi `POST .../ai-runs` → `409` **`AI_DISABLED_FOR_TERM`** — mã **riêng**, không gộp với `AI_PROVIDER_NOT_CONFIGURED`: tắt là một **quyết định** của người dùng, chưa nối là một **thiếu cấu hình** |
| **AI-03** | Deny sai vai | `PUT /terms/{id}/ai-settings` bằng token PM | — | `403` · `FORBIDDEN_ROLE` — cấu hình AI của kỳ là của **Admin** |
| **AI-04** | ⭐ **Chỉ chạy trên bộ minh chứng đã niêm phong** | `POST /submissions/{id}/ai-runs` trên submission `Draft`/`Finalized` | — | `409` · `AI_SUBMISSION_NOT_SEALED`. Muốn case allow thì phải có một bộ `Sealed` — dựng theo ghi chú ở bảng lỗi đợt 7 |
| **AI-05** | Khung không có nhận định nguồn AI | Cùng endpoint, mốc dùng khung không khai `source = "Ai"` | — | `400` · `AI_NO_CHECKS_IN_FRAMEWORK` |
| **AI-06** | ⭐ **Kích hoạt một lần chạy** | `POST /submissions/{id}/ai-runs` (Lecturer, GVHD **hoặc** hội đồng) | `{"forceRerun":false}` | `202` · `data.id`, `status = "Queued"`, `commitSha` (hoặc `null` nếu nhóm chưa khai repository). ⚠️ **`202`, không `200`** — thực thi ở hàng đợi nền |
| **AI-07** | Không chạy hai lần song song | `POST .../ai-runs` lần nữa khi run trước còn `Queued`/`Running` | — | `409` · `AI_RUN_IN_PROGRESS`. Muốn chạy lại thật → `{"forceRerun":true}` |
| **AI-08** | Hạn mức token của mốc (`NFR-27`) | Chạy nhiều lần tới khi vượt 2 000 000 token | — | `409` · `AI_BUDGET_EXCEEDED`. ⚠️ Cộng dồn **cả run `Failed`** — một lần gọi lỗi vẫn tiêu token thật ở phía nhà cung cấp |
| **AI-09** | Poll trạng thái | `GET /ai-runs/{id}` | — | `Queued` → `Running` → `Succeeded` / `Failed`. `Failed` kèm `error` |
| **AI-10** | ⭐⭐ **Run `Failed` KHÔNG phải lỗi HTTP** | Làm LLM lỗi (khoá sai, ngắt mạng) rồi `GET /ai-runs/{id}` | — | `200` · `status = "Failed"` + `error`. **Không endpoint nào của AI trả `503`.** Quan sát Industry thành *"thiếu bằng chứng"* và nhận định vẫn đối chiếu bằng các nguồn còn lại (`BR-34`, `MSG-AI-01`). Frontend hiện nhãn *"thiếu bằng chứng"*, **không** hiện như lỗi hệ thống |
| **AI-11** | Danh sách run của một bộ minh chứng | `GET /submissions/{id}/ai-runs` | — | `200` · mới nhất trước. `AiRun` DTO **an toàn với `BR-31`**: không mang kết quả nhận định hay nhận xét nào, nên cùng hình dạng trả được cho cả GVHD lẫn hội đồng |
| **AI-12** | ⭐⭐ **Bất đối xứng — GVHD đọc được ngay** | `GET /ai-runs/{id}/claim-results` bằng token **GVHD của nhóm**, lượt **chưa** khoá đánh giá | — | `200` · có dữ liệu. Trụ Internal của GVHD đã đóng ở lúc niêm phong (`BR-40`) nên AI không còn dẫn dắt được họ |
| **AI-13** | ⭐⭐ **Bất đối xứng — hội đồng bị chặn** | Cùng endpoint, token **thành viên hội đồng**, lượt **chưa** khoá | — | `403` · `FORBIDDEN_BEFORE_JUDGMENT_LOCK`. Đây là nửa còn lại của AI-12 — **phải test cả hai mới gọi là test `BR-31`** |
| **AI-14** | Sau khi khoá thì hội đồng đọc được | `POST /review-sessions/{id}/lock-judgments` (O-22) → lặp lại AI-13 | — | `200` |
| **AI-15** | Nhận xét, nặng trước | `GET /ai-runs/{id}/findings` | — | `200` · sắp theo `severity` giảm dần (`High` → `Medium` → `Low`). Cùng luật `BR-31` như AI-12/13 |
| **AI-16** | ⭐ **Người phải xác nhận từng nhận xét** (`FR-AI-04`) | `POST /ai-findings/{id}/confirm` (Lecturer) | `{"note":"Đúng — tài liệu mô tả 3 bảng, code có 2"}` | `200` · `status = "Confirmed"` |
| **AI-17** | Hoặc bỏ qua | `POST /ai-findings/{id}/dismiss` | `{"note":"Sai — đây là view, không phải bảng"}` | `200` · `status = "Dismissed"` |
| **AI-18** | Không duyệt lại | `POST /ai-findings/{id}/confirm` lần nữa | — | `409` · `AI_FINDING_ALREADY_REVIEWED` |
| **AI-19** | ⭐ **Prompt không mang email và mã sinh viên** (`NFR-26`) | Bật log `TriAssess: Information`, chạy AI-06, đọc log console | — | Prompt gửi đi **không** chứa email hay mã sinh viên. `AiPromptBuilder.Scrub` là chỗ **duy nhất** lọc; đây cũng là `BR-22` — AI đánh giá sản phẩm, không đánh giá người |
| **AI-20** | Deny: Student | `GET /submissions/{id}/ai-runs` bằng token Student | — | `403` · `FORBIDDEN_ROLE` — cả 7 endpoint vận hành của AI đều là `Lecturer` |

**Lỗi hay gặp ở đợt 10:**

| Triệu chứng | Nguyên nhân | Cách sửa |
| --- | --- | --- |
| `409 AI_PROVIDER_NOT_CONFIGURED` | `Ai:ApiKey` trống — **mặc định ở dev** | Điền khoá LLM vào `appsettings.Development.json`. ⚠️ Là SECRET (`NFR-08`), đừng commit |
| `409 AI_DISABLED_FOR_TERM` | Công tắc AI của **kỳ** đang tắt | `PUT /terms/{id}/ai-settings` `{"aiEnabled":true}` (Admin). Lưu ý: khoá `ai.enabled` ở `/settings` **không** đổi kỳ đã tạo |
| `409 AI_SUBMISSION_NOT_SEALED` | Minh chứng chưa niêm phong | Dựng một bộ `Sealed` theo bảng lỗi đợt 7, rồi chờ job niêm phong (≤ 5 phút) |
| `400 AI_NO_CHECKS_IN_FRAMEWORK` | Khung của mốc không có nhận định nào khai `source = "Ai"` | Thêm nguồn AI vào một claim trên bản `Draft` của khung (F-05) rồi publish |
| `409 AI_RUN_IN_PROGRESS` | Còn run `Queued`/`Running` | Chờ, hoặc gửi `{"forceRerun":true}` |
| `409 AI_BUDGET_EXCEEDED` khi mới chạy vài lần | Hạn mức tính theo **mốc**, cộng dồn cả run lỗi | Nâng `Ai:RoundTokenBudget` ở Development |
| Run đứng ở `Queued` mãi | Hàng đợi nền; app vừa restart | Xem log console; chờ |
| Run luôn `Failed` | Khoá sai, model sai, hoặc timeout 120s | Đọc `error` trong `GET /ai-runs/{id}`; đây **không** phải bug của TriAssess |
| `403 FORBIDDEN_BEFORE_JUDGMENT_LOCK` dù đúng là Lecturer | Bạn đang dùng token **thành viên hội đồng**, lượt chưa khoá | Đúng thiết kế (AI-13). Dùng token **GVHD của nhóm**, hoặc khoá đánh giá trước |

---

## B.13 — ĐỢT 11: TRI (25 endpoint) 🆕

Mục tiêu: lõi của hệ thống. Mười một module kia tồn tại để cấp dữ liệu cho đợt này.

> ### ⚠️ Đọc trước khi bắt đầu
>
> **Ba luật của module, cả ba ép ở backend** (SRS §3.12) — đây là ba thứ đáng test nhất cả hệ thống:
>
> 1. **Không bình quân ba trụ.** Hai trụ nói `Pass`, một trụ nói `Fail` **không** thành `NeedsRevision` —
>    đó là một **xung đột** mà hội đồng phải đọc minh chứng rồi chốt (`FR-TRI-04`).
> 2. **Giá trị `External` thắng khi các nguồn đồng thuận** (`BR-33`).
> 3. **Hội đồng không chọn kết luận tốt hơn gợi ý** (`BR-28`) → `400 OUTCOME_BETTER_THAN_SUGGESTED`.
>    SRS nói nguyên văn *"enforced by the backend"*, nên giao diện **không** được biến nó thành cảnh báo
>    bỏ qua được. **Nếu T-18 trả `200` thì đó là bug nghiêm trọng nhất bạn có thể tìm thấy.**
>
> **Thứ tự kết luận, từ TỐT xuống XẤU:** `Pass` → `PassWithRevisions` → `RetakeDefense2` → `Redo`.
>
> **Điều kiện dữ liệu:** cần một lượt review đã `lock-judgments` (O-22) — trên database trống thì
> **không có lượt nào** đã khoá sẵn, nên O-22 là việc bắt buộc trước đợt này. CHECK constraint
> `CK_ReviewSessions_CompletedRequiresJudgmentLock` bảo đảm mọi lượt `Completed` đều đã có
> `JudgmentLockedAt`, nên đóng lượt xong là cửa `+judgment-locked` mở. Cần **hai** token Lecturer:
> một trong hội đồng, một ngoài.
>
> **Kết quả nhận định do job 5 phút tính.** Ghi đánh giá ở đợt 8 rồi gọi ngay `claim-results` có thể thấy
> `status = "Pending"` — chờ một vòng job, đừng báo lỗi.

#### Nhóm 1 — Ma trận đối chiếu và chốt xung đột (`FR-TRI-01`…`04`)

| # | Mục tiêu / Lý do | Request | Input | Expected output |
| --- | --- | --- | --- | --- |
| **T-01** | ⭐ **Ma trận nhận định × nguồn** — đầu ra trung tâm | `GET /review-sessions/{id}/triangulation-matrix` | — | `200` · mỗi nhận định một dòng, mỗi trụ một cột (Internal / External / Industry), kèm `outcomeMode` (`None` · `ClaimCeiling` · `ScoreMatrix`) |
| **T-02** | ⭐⭐ **Cột Industry bị CHE, không bị bỏ** | Cùng endpoint, token **thành viên hội đồng**, lượt **chưa** khoá | — | `200` · ô Industry có `masked: true` và **mọi field giá trị `null`** — **không phải 403, không phải thiếu ô**. Hiện như ô *"mở sau khi khoá"*; bỏ hẳn thì hội đồng tưởng nhận định chỉ có hai nguồn |
| **T-03** | Ai đọc được ma trận | Cùng endpoint, lần lượt 4 token | — | Hội đồng của lượt · GVHD của nhóm · PM · **thành viên nhóm** đều `200`. Người ngoài → `404` |
| **T-04** | Kết quả đã gộp | `GET /review-sessions/{id}/claim-results` | — | `200` · mỗi nhận định có `status`: `Pending` · `SingleSource` · `Consistent` · `Conflict` · `Resolved`; `verdict`: `Met` · `NeedsRevision` · `NotMet`; `finalValueSource` |
| **T-05** | ⭐⭐ **`BR-33` — `External` thắng khi đồng thuận** | Ghi Internal = `Pass` và External = `Pass` (đợt 8) → chờ job → `GET .../claim-results` | — | `status = "Consistent"`, `finalValueSource = "External"`. **Không phải `Internal`** |
| **T-06** | ⭐⭐ **Luật 1 — KHÔNG bình quân** | Ghi Internal = `Pass`, External = `Fail` → chờ job → `GET .../claim-results` | — | `status = "Conflict"`, **`verdict` KHÔNG tự thành `NeedsRevision`**. Nếu hệ thống tự ra `NeedsRevision` thì đó là **bug** |
| **T-07** | ⭐ **Chốt xung đột — `rowVersion` trong BODY** | `POST /claim-results/{id}/resolve` (hội đồng, đã khoá) | `{"rowVersion":2,"level":"NeedsRevision","note":"Đã đọc lại minh chứng mục 3.2"}` | `200` · `status = "Resolved"`, `finalValueSource = "Council"`. ⚠️ Khác biên bản: `rowVersion` **trong body**, không qua `If-Match` |
| **T-08** | **Lý do chốt là bắt buộc** (`FR-TRI-04`) | Cùng endpoint, `note` rỗng | — | `400` · `VALIDATION_FAILED` |
| **T-09** | Chỉ chốt được cái đang xung đột | Cùng endpoint trên nhận định `Consistent` | — | `409` · `CLAIM_RESULT_NOT_IN_CONFLICT` |
| **T-10** | Giá trị phải đúng miền | Cùng endpoint, `level` lạ hoặc `number` ngoài khoảng | — | `400` · `RESOLUTION_VALUE_OUT_OF_RANGE` |
| **T-11** | Cần đã khoá đánh giá | Cùng endpoint trên lượt **chưa** `lock-judgments` | — | `403` · `FORBIDDEN_BEFORE_JUDGMENT_LOCK` |
| **T-12** | Ghi đè lần chốt của người khác | Cùng endpoint với `rowVersion` cũ | — | `409` · `CONFLICT` — đọc lại rồi gửi `rowVersion` mới |

#### Nhóm 2 — Quyết định và `BR-28` (`FR-TRI-05`…`08`)

| # | Mục tiêu / Lý do | Request | Input | Expected output |
| --- | --- | --- | --- | --- |
| **T-13** | Kết luận gợi ý | `GET /review-sessions/{id}/suggested-outcome` (hội đồng) | — | `200` · gợi ý tính từ trần của các nhận định. **Ghi lại giá trị này — mọi test `BR-28` dựa vào nó** |
| **T-14** | Tạo nháp quyết định | `POST /review-sessions/{id}/decision` (hội đồng) | — | `201` · `status = "Draft"`, **`finalOutcome` để TRỐNG**. Điền sẵn bằng gợi ý sẽ làm hội đồng bấm qua mà không đọc, và cả `BR-28` mất ý nghĩa |
| **T-15** | Một lượt một quyết định | Cùng endpoint lần nữa | — | `409` · `DECISION_ALREADY_EXISTS` |
| **T-16** | ⭐ **Khung được CHÉP vào quyết định** (`FR-FWK-07`) | `GET /review-sessions/{id}/decision` | — | `200` · có `frameworkId` + phiên bản. Quyết định phải giải thích được bằng **đúng** bộ ngưỡng đã dùng, kể cả khi khung về sau bị `Archived` |
| **T-17** | Điền kết luận **xấu hơn hoặc bằng** gợi ý | `PATCH /decisions/{id}` (hội đồng) | gợi ý `Pass` → `{"finalOutcome":"PassWithRevisions","outcomeNote":"Thiếu test case luồng ngoại lệ","revisionDueAt":"2026-12-15T23:59:00+07:00"}` | `200` |
| **T-18** | ⭐⭐⭐ **`BR-28` — KHÔNG được tốt hơn gợi ý** | `PATCH /decisions/{id}` | gợi ý `PassWithRevisions` → `{"finalOutcome":"Pass"}` | `400` · **`OUTCOME_BETTER_THAN_SUGGESTED`**. **Trả `200` ở đây là bug nghiêm trọng nhất của hệ thống** |
| **T-19** | Chọn xấu hơn phải nêu lý do | `PATCH /decisions/{id}` | `{"finalOutcome":"Redo"}` không có `outcomeNote` | `400` · `OUTCOME_NOTE_REQUIRED` |
| **T-20** | `PassWithRevisions` phải có hạn sửa | `PATCH /decisions/{id}` | `{"finalOutcome":"PassWithRevisions","outcomeNote":"..."}` không có `revisionDueAt` | `400` · `REVISION_PLAN_REQUIRED` |
| **T-21** | Kết luận của từng sinh viên | `PATCH /decisions/{id}` | `{"studentOutcomes":[{"studentId":10,"finalOutcome":"Pass"},{"studentId":11,"finalOutcome":"Redo","outcomeNote":"Vắng demo"}]}` | `200`. Bỏ trống `studentOutcomes` thì **không sửa ai** |
| **T-22** | ⭐ Sinh viên không tốt hơn nhóm | Cùng endpoint, kết luận nhóm `PassWithRevisions`, sinh viên `Pass` | — | `400` · `STUDENT_OUTCOME_BETTER_THAN_TEAM` |
| **T-23** | Chế độ kết quả phải khớp | `PATCH /decisions/{id}` trên mốc `ScoreMatrix` nhưng gửi kết luận theo trần nhận định | — | `400` · `OUTCOME_MODE_NOT_CLAIM_CEILING` (hoặc `OUTCOME_MODE_NOT_SCORE_MATRIX` ở chiều ngược lại) |
| **T-24** | Gửi duyệt | `POST /decisions/{id}/submit-for-approval` (hội đồng) | — | `200` · `status = "PendingApproval"`. Còn nhận định bắt buộc chưa chốt → `400 MANDATORY_CLAIMS_UNSETTLED`; thiếu kết luận sinh viên → `400 STUDENT_OUTCOMES_INCOMPLETE` |
| **T-25** | Sửa sau khi gửi duyệt | `PATCH /decisions/{id}` sau T-24 | — | `400` · `DECISION_NOT_EDITABLE` |
| **T-26** | Ký duyệt | `POST /decisions/{id}/approve` (hội đồng) | — | `200` · `status = "Approved"`. Ký lại → `409 DECISION_ALREADY_SIGNED` |
| **T-27** | Từ chối **phải có nhận xét** (`FR-TRI-08`) | `POST /decisions/{id}/reject` | `{"comment":""}` | `400` · `REJECTION_COMMENT_REQUIRED` |
| **T-28** | Từ chối đúng | `POST /decisions/{id}/reject` | `{"comment":"Trần nhận định C3 chưa khớp biên bản"}` | `200` · về `Draft` để sửa |
| **T-29** | Sai trạng thái | `POST /decisions/{id}/publish` khi còn `Draft` | — | `400` · `DECISION_STATUS_INVALID` |
| **T-30** | ⭐ **Công bố** | `POST /decisions/{id}/publish` (hội đồng, sau `Approved`) | — | `200` · `status = "Published"`. **Đây là lúc `FR-TRI-06` gọi `FreezeDemoWorkflowsCommand`** (R-16) và `POST /review-sessions/{id}/cancel` bắt đầu bị chặn (S-17) |
| **T-31** | ⭐⭐ **`BR-23` — sinh viên chỉ thấy khi đã công bố** | `GET /review-sessions/{id}/decision` bằng token **thành viên nhóm**, quyết định còn `Draft`/`PendingApproval`/`Approved` | — | **`404`**, không phải `403`. Biết *"đang có quyết định nhưng bạn chưa được xem"* đã là một phần thông tin về kết quả. Sau T-30 → `200` |
| **T-32** | Biên bản và bảng yêu cầu sửa | `GET /decisions/{id}/minutes-document` | — | `200` · `DecisionDocument`. Sinh viên: chỉ sau khi `Published` |
| **T-33** | Bảng điểm đã chụp | `GET /decisions/{id}/score-sheet` | — | `200` · `DefenseScoreAggregate`. Mốc `PassFail` thì rỗng |

#### Nhóm 3 — Mục cần xử lý (`FR-TRI-09`, `10`)

| # | Mục tiêu / Lý do | Request | Input | Expected output |
| --- | --- | --- | --- | --- |
| **T-34** | Thêm mục cần xử lý | `POST /decisions/{id}/action-items` (hội đồng) | `{"priority":"Mandatory","title":"Bổ sung test case luồng ngoại lệ","description":"UC-03, UC-07","claimDefinitionId":12,"dueAt":"2026-12-10T23:59:00+07:00"}` | `201` · `status = "Open"`. `dueAt` bỏ trống thì theo hạn sửa của quyết định |
| **T-35** | Sửa / xoá khỏi nháp | `PATCH /action-items/{id}` · `DELETE /action-items/{id}` | — | `200` · `204`. Quyết định đã rời `Draft` → `400 DECISION_NOT_EDITABLE` |
| **T-36** | ⭐ **Nhóm trả lời** | `POST /action-items/{id}/responses` (**Student leader**) | `{"response":"Đã thêm 12 test case, xem Report 5 §4.3","responseArtifactId":88}` | `200` · `status = "Submitted"` |
| **T-37** | Chỉ leader trả lời được | Cùng endpoint, token Student **không phải leader** | — | `403` · `FORBIDDEN_ASSIGNMENT` |
| **T-38** | Mục không ở trạng thái nhận trả lời | Cùng endpoint khi `status = "Verified"` | — | `400` · `ACTION_ITEM_NOT_OPEN_FOR_RESPONSE` |
| **T-39** | ⭐ **Quá hạn thì không nhận** (`BR-30`) | Cùng endpoint sau `dueAt` | — | `400` · `ACTION_ITEM_PAST_DUE` |
| **T-40** | Xác minh trả lời | `POST /action-items/{id}/verify` (hội đồng; ở Review 1/2 thì **GVHD của nhóm**) | `{"note":"Đã kiểm, 12 test case đúng yêu cầu"}` | `200` · `status = "Verified"` |
| **T-41** | Chưa trả lời thì không xác minh | Cùng endpoint khi `status = "Open"` | — | `400` · `ACTION_ITEM_NOT_SUBMITTED` |
| **T-42** | Từ chối **phải có ghi chú** | `POST /action-items/{id}/reject` | `{"note":""}` | `400` · `VERIFICATION_NOTE_REQUIRED` |
| **T-43** | ⭐ **Job theo dõi hạn sửa** (`FR-TRI-10`, mỗi 15 phút) | Đặt `dueAt` vào quá khứ, chờ một vòng job, `GET .../decision` | — | `followUpResult` = `Completed` / `Failed` tuỳ mục bắt buộc đã `Verified` hết chưa. **Không có endpoint** cho việc này |

#### Nhóm 4 — Điểm hội đồng 1.2 (`FR-TRI-13`)

> **Cần khung `SE-DEFENSE-1.2` đã publish** (F-16) và mốc có `outcomeMode = "ScoreMatrix"`.
> Không có thì cả nhóm 4 trả `400 PASS_THRESHOLD_NOT_CONFIGURED` hoặc `OUTCOME_MODE_NOT_SCORE_MATRIX`.

| # | Mục tiêu / Lý do | Request | Input | Expected output |
| --- | --- | --- | --- | --- |
| **T-44** | ⭐⭐ **Ma trận điểm — ĐÃ LỌC** | `GET /review-sessions/{id}/defense-scores` (hội đồng, đã khoá) | — | `200` · chỉ thấy ô điểm của **chính mình**, không thấy của thành viên khác. `RQ2` cần đánh giá độc lập của **từng** người (Krippendorff α, SRS §5.4 #8) |
| **T-45** | ⭐ **Nhập điểm của CHÍNH mình** | `PUT /review-sessions/{id}/defense-scores` | `{"scores":[{"scoreComponentId":1,"studentId":10,"score":8.5,"note":"Trình bày tốt"}]}` | `200` |
| **T-46** | Điểm ngoài khoảng | Cùng endpoint, `score` > `MaxScore` của thành phần | — | `400` · `DEFENSE_SCORE_OUT_OF_RANGE`. Trần là **dữ liệu của khung** (`ScoreComponents.MaxScore`), không hard-code (`NFR-21`) |
| **T-47** | Thành phần không thuộc khung | Cùng endpoint, `scoreComponentId` của khung khác | — | `400` · `SCORE_COMPONENT_NOT_IN_FRAMEWORK` |
| **T-48** | Phạm vi điểm phải khớp | Cùng endpoint, thành phần cấp nhóm nhưng gửi `studentId` | — | `400` · `SCORE_COMPONENT_SCOPE_MISMATCH` |
| **T-49** | ⭐⭐ **Chỉ Chủ tịch đọc điểm tổng hợp** | `GET /review-sessions/{id}/defense-scores/aggregate` | token **Chair** · token **Member** · token **PM** | Chair → `200`; Member → `403 FORBIDDEN_ASSIGNMENT`; PM → `200`. Phải test **cả ba** |
| **T-50** | Thiếu điểm | `POST /decisions/{id}/submit-for-approval` khi còn ô trống | — | `400` · `DEFENSE_SCORES_INCOMPLETE` |
| **T-51** | Khung chưa có ngưỡng đạt | Cùng nhóm endpoint, khung không khai `passScoreThreshold` | — | `400` · `PASS_THRESHOLD_NOT_CONFIGURED` (SRS §5.4 #3) |

#### Nhóm 5 — Chuyển hạng mục sang Council 2 (`FR-TRI-14`)

| # | Mục tiêu / Lý do | Request | Input | Expected output |
| --- | --- | --- | --- | --- |
| **T-52** | Ứng viên | `GET /rounds/{roundId}/carry-over-candidates` (PM) | — | `200` · mỗi dòng có `reason`: `EligibilityRetake` · `DefenseRetake` · `FailedRevisionFollowUp` |
| **T-53** | Mốc phải là Council 2 | Cùng endpoint trên mốc Review 1 | — | `400` · `ROUND_NOT_SECOND_DEFENSE` |
| **T-54** | Nguồn phải đã công bố | `POST /rounds/{roundId}/carry-overs` (PM) | `sourceDecisionId` trỏ quyết định chưa `Published` | `400` · `SOURCE_DECISION_NOT_PUBLISHED` |
| **T-55** | Chuyển hạng mục | `POST /rounds/{roundId}/carry-overs` | `{"items":[{"sourceDecisionId":5,"studentId":11,"itemKind":"Claim","itemCode":"C3","reason":"Chưa đạt trần C3"}]}` | `201` · `status = "Pending"` |
| **T-56** | Không có ứng viên | Cùng endpoint khi chưa có quyết định nào trượt | — | `400` · `NO_CARRY_OVER_CANDIDATES` |
| **T-57** | Không chuyển hai lần | Cùng endpoint lặp lại | — | `409` · `CARRY_OVER_ALREADY_EXISTS` |
| **T-58** | Xem hạng mục đã chuyển | `GET /rounds/{roundId}/carry-overs` (PM **hoặc** Lecturer) | — | `200` · `itemKind`: `Claim` · `ScoreComponent`; `status`: `Pending` · `Scheduled` · `Resolved` · `Failed` |
| **T-59** | ⚠️ **Council 2 nhận từ HAI mốc nguồn** | `GET /rounds/{roundId}/carry-overs` trên Council 2 | — | `SourceRoundId` hiện trỏ **một** mốc. **Việc còn mở SRS §5.4 #7** — không phải bug, chờ GVHD chốt |

**Lỗi hay gặp ở đợt 11:**

| Triệu chứng | Nguyên nhân | Cách sửa |
| --- | --- | --- |
| `claim-results` toàn `Pending` | Job tính lại chạy mỗi 5 phút | Chờ một vòng; hoặc hạ `Triangulation:RecomputeIntervalMinutes` = 1 |
| Ma trận không có cột Industry | Nhầm — ô **có**, nhưng `masked: true` và giá trị `null` | Đúng thiết kế (T-02). Khoá đánh giá rồi đọc lại |
| `403 FORBIDDEN_BEFORE_JUDGMENT_LOCK` ở `resolve` / `defense-scores` | Lượt chưa `lock-judgments` | Làm O-22 (`POST /review-sessions/{id}/lock-judgments`) — không có lượt nào khoá sẵn trên database trống |
| `400 OUTCOME_BETTER_THAN_SUGGESTED` mà tưởng là bug | **Đó là `BR-28` đang làm việc** | Đọc `GET .../suggested-outcome` rồi chọn bằng hoặc xấu hơn |
| `400 MANDATORY_CLAIMS_UNSETTLED` | Còn nhận định bắt buộc ở `Conflict` | `POST /claim-results/{id}/resolve` cho từng cái |
| `400 PASS_THRESHOLD_NOT_CONFIGURED` | Khung `SE-DEFENSE-1.2` chưa có / chưa khai ngưỡng | Làm F-16 |
| `403 FORBIDDEN_ASSIGNMENT` ở `defense-scores/aggregate` dù trong hội đồng | Bạn là `Member`, không phải `Chair` | Đúng thiết kế (T-49). Dùng token Chủ tịch, hoặc PM |
| `404` khi sinh viên đọc quyết định | Quyết định chưa `Published` (`BR-23`) | Đúng thiết kế (T-31) |
| `409 CONFLICT` ở `resolve` | `rowVersion` lệch — người khác vừa chốt | Đọc lại `claim-results` rồi gửi `rowVersion` mới |
| Không tạo được quyết định cho mốc Review 1/2 | Mốc đó `outcomeMode = "None"` — quyết định ở đó chỉ giữ biên bản và mục cần xử lý, `BR-28` không áp | Đúng thiết kế (`FR-TRI-06`) |

---

## B.14 — ĐỢT 12: RPT (14 endpoint) 🆕

Mục tiêu: module cuối. Nó **chỉ đọc** thứ 11 module kia đã sinh ra, trừ một bảng của riêng nó
(thông báo trong ứng dụng). Ba nhóm người dùng, ba mức quyền khác nhau.

> ### ⚠️ Đọc trước khi bắt đầu
>
> **1. Phải làm T-30 (công bố một quyết định) trước.** Không có quyết định `Published` thì `/me/results`
> trả **mảng rỗng** và chuông không có thông báo `DecisionPublished`. Cả hai đều đúng, không phải lỗi.
>
> **2. RPT không thêm mã lỗi nào mới.** Nó dùng lại `REPORT_NOT_READY` · `REPORT_FAILED` của `FR-USR-06`,
> cộng `VALIDATION_FAILED` · `NOT_FOUND` · `FORBIDDEN_ROLE`. Thấy một mã lạ ở đây là đáng nghi.
>
> **3. Hai lần xuất file đều bất đồng bộ**, luôn ba bước: `POST` → `202` kèm `id` → poll `GET /{id}` tới
> `Succeeded` → `GET /{id}/file`. Gọi `/file` ngay sau `POST` → `409 REPORT_NOT_READY`. Giống hệt
> `FR-USR-06` (U-18…U-20) vì **dùng chung** `ReportJobRunner` và bảng `GeneratedReports`.

#### Nhóm 1 — Bảng tiến độ và hai lần xuất (`FR-RPT-01`, `02`, `05`)

| # | Mục tiêu / Lý do | Request | Input | Expected output |
| --- | --- | --- | --- | --- |
| **P-01** | ⭐ **Bảng tiến độ của một mốc** (`FR-RPT-01`) | `GET /rounds/{id}/progress` (PM) | — | `200` · `RoundProgress`. ⚠️ Endpoint này nằm ở `RoundsController.cs` nhưng là của **RPT**, không phải ACD |
| **P-02** | Deny: không phải PM | Cùng endpoint, token Lecturer rồi token Student | — | `403` · `FORBIDDEN_ROLE` cho **cả hai** |
| **P-03** | Yêu cầu xuất tổng hợp mốc | `POST /reports/round-summary` (PM) | `{"roundId":2,"format":"Xlsx"}` | `202` · `data.id`, `status = "Queued"`, `reportType = "RoundSummary"`. `format` bỏ trống → `Xlsx` |
| **P-04** | Mốc không tồn tại | Cùng endpoint | `{"roundId":99999}` | `404` · `NOT_FOUND` |
| **P-05** | Poll tới khi xong | `GET /reports/round-summary/{id}` | — | `Queued` → `Running` → `Succeeded` |
| **P-06** | ⭐ **Gọi `/file` quá sớm** | `GET /reports/round-summary/{id}/file` ngay sau P-03 | — | `409` · `REPORT_NOT_READY` |
| **P-07** | Job lỗi thì có mã riêng | `GET /reports/round-summary/{id}/file` khi `status = "Failed"` | — | `409` · **`REPORT_FAILED`** — mã **khác** `REPORT_NOT_READY`, và **không** phải `500` |
| **P-08** | Tải file | `GET /reports/round-summary/{id}/file` sau `Succeeded` | — | `200` · file `.xlsx` (hoặc `.csv`). File nằm **ngoài web root**, phải qua endpoint này |
| **P-09** | Danh sách các lần xuất | `GET /reports/round-summary` (PM) | — | `200` · `ReportJob[]` |
| **P-10** | Xuất `Csv` thay vì `Xlsx` | `POST /reports/round-summary` | `{"roundId":2,"format":"Csv"}` | `202`, rồi `/file` trả `.csv` |

#### Nhóm 2 — Bộ dữ liệu nghiên cứu (`FR-RPT-05`) — phần đáng test nhất của module

| # | Mục tiêu / Lý do | Request | Input | Expected output |
| --- | --- | --- | --- | --- |
| **P-11** | Yêu cầu xuất | `POST /reports/research-dataset` (PM) | `{"termId":2,"format":"Xlsx"}` | `202`. `termId` và `roundId` **đều tuỳ chọn** — bỏ trống cả hai thì lấy mọi kỳ, mọi mốc |
| **P-12** | ⭐⭐ **Đồng ý nghiên cứu loại CẢ NHÓM, không chỉ một người** | P-11 → `Succeeded` → `/file`, rồi đối chiếu với `GET /terms/{id}/teams` | — | Nhóm nào có **bất kỳ** người liên quan chưa đồng ý nghiên cứu thì **không xuất hiện dòng nào**. Trên database mới, tài khoản vừa import **chưa ai** xác nhận, nên lần xuất đầu tiên rất dễ rỗng hoàn toàn. ⚠️ Đây là chỗ dễ tưởng "mất dữ liệu" nhất |
| **P-13** | Dựng lại case cho P-12 | Cho **mọi** người liên quan của một nhóm `POST /privacy-notice/acknowledge` với `researchConsent: true` (U-10) → xuất lại | — | Nhóm đó **xuất hiện**. Rồi cho **một** người trong nhóm `PUT /me/research-consent` `{"researchConsent":false}` (U-17) → xuất lại → cả nhóm **biến mất**. Ai còn thiếu: `GET /privacy-notice/acknowledgements` (Admin) |
| **P-14** | ⭐⭐ **Ẩn danh: không có id thật, email hay mã sinh viên** | Mở file của P-11 | — | Cột nhóm là bút danh dạng **`T001`, `T002`…**, cột sinh viên **`S001`, `S002`…**. **Không** có `teamId`, `studentId`, email, `projectCode` hay mã sinh viên nào. Đây là Report 3 §5.4 #11 |
| **P-15** | Bút danh được **xáo**, không theo id | Đối chiếu thứ tự bút danh với thứ tự id thật | — | `T001` **không** nhất thiết là nhóm có id nhỏ nhất — `ResearchPseudonymMap` xáo một lần theo seed. Nếu bút danh chạy đúng thứ tự id thì ẩn danh **vô nghĩa**, và đó là bug |
| **P-16** | Giới hạn theo một mốc | `POST /reports/research-dataset` | `{"roundId":2}` | `202` · file chỉ có dữ liệu của mốc đó |
| **P-17** | Deny: không phải PM | `POST /reports/research-dataset` bằng token Admin | — | `403` · `FORBIDDEN_ROLE` — ⚠️ xuất bộ dữ liệu nghiên cứu là của **PM**, không phải Admin |

#### Nhóm 3 — Kết quả của sinh viên (`FR-RPT-03`)

| # | Mục tiêu / Lý do | Request | Input | Expected output |
| --- | --- | --- | --- | --- |
| **P-18** | Sinh viên xem kết quả của chính mình | `GET /me/results` (Student) | — | `200` · `MyResult[]` — kết luận, nhận định, mục cần xử lý, điểm. Mới nhất trước |
| **P-19** | ⭐⭐⭐ **`BR-23`: `Approved` vẫn CHƯA được xem** | Dựng một quyết định tới `Approved` (T-26) nhưng **chưa** `publish` → `GET /me/results` | — | **Mảng RỖNG** — không phải 403, không phải 404, và không có dòng nào. *"Hội đồng đã ký"* vẫn chưa phải *"đã công bố"*. Nếu thấy kết quả ở đây thì đó là **rò rỉ kết quả trước công bố** |
| **P-20** | Sau khi công bố thì thấy | `POST /decisions/{id}/publish` (T-30) → `GET /me/results` | — | `200` · có dòng của mốc đó |
| **P-21** | Phạm vi là **chính người đó**, không mở rộng được | `GET /me/results?studentId=99` hoặc `?teamId=1` | — | Tham số bị **bỏ qua** — vẫn chỉ ra kết quả của người gọi. Không có tham số nào mở rộng phạm vi `/me/*` |
| **P-22** | Deny: không phải Student | `GET /me/results` bằng token Lecturer | — | `403` · `FORBIDDEN_ROLE` |

#### Nhóm 4 — Thông báo trong ứng dụng (`FR-RPT-04`)

| # | Mục tiêu / Lý do | Request | Input | Expected output |
| --- | --- | --- | --- | --- |
| **P-23** | Thông báo của chính mình — **mọi vai** | `GET /me/notifications` (bất kỳ token nào) | — | `200` · `Notification[]`. Đây là endpoint duy nhất của RPT không giới hạn vai |
| **P-24** | Số chưa đọc, cho cái chuông | `GET /me/notifications/unread-count` | — | `200` · `UnreadCount` |
| **P-25** | Đánh dấu đã đọc | `POST /me/notifications/{id}/read` | — | `200`, rồi `unread-count` giảm 1 |
| **P-26** | Đánh dấu đã đọc tất cả | `POST /me/notifications/read-all` | — | `200`, rồi `unread-count` = 0 |
| **P-27** | ⭐ Thông báo của người khác | `POST /me/notifications/{idCuaNguoiKhac}/read` | — | `404` (giấu sự tồn tại), **không** phải 403 |
| **P-28** | ⭐⭐ **Thông báo sinh ra từ sự kiện của module khác** | `POST /decisions/{id}/publish` (T-30) → đổi sang token **thành viên nhóm** → `GET /me/notifications` | — | Có dòng `type = "DecisionPublished"`. `DecisionNotifier` (TRI) gọi `NotificationWriter` — **đường GHI DUY NHẤT** của thông báo |
| **P-29** | Thông báo từ SCH | `POST /rounds/{id}/schedule/publish` (S-18) → `GET /me/notifications` | — | Có dòng `type = "SchedulePublished"`. `ScheduleNotifier` cũng gọi `NotificationWriter` |
| **P-30** | ⭐ **Danh mục 12 loại là ĐÓNG** | `GET /me/notifications` rồi đối chiếu `type` với danh sách ở `docs/api/rpt.md` | — | Chỉ xuất hiện 12 giá trị: `RegistrationOpened` · `SchedulePublished` · `LockAtApproaching` · `SubmissionSealed` · `DecisionPublished` · `ActionItemDue` · `RevisionFollowUp` · `SessionCancelled` · `SessionRescheduled` · `CouncilMemberReplaced` · `CarriedOverToCouncil2` · `EarlyWarning`. Có CHECK constraint ở DB nên **thêm loại cần một migration** |
| **P-31** | ⚠️ **Hai sự kiện CHƯA vào chuông** | Gỡ GitHub username (U-16) · đăng phiên bản thông báo mới (U-13) → `GET /me/notifications` | — | **Không** có thông báo nào. `NotificationWriter` đã sẵn sàng nhưng hai command của USR chưa gọi nó, và `NotificationTypes` chưa có loại tương ứng. **Biết trước, không báo lỗi** |
| **P-32** | ⭐ **Thông báo là đường thứ hai của email** | Để `Email:SmtpHost` **trống**, làm P-28 | — | Thư không gửi (chỉ ghi log) nhưng thông báo **vẫn có** — nó ghi bằng một lần lưu riêng, không đi qua SMTP. Đây là lý do "thư gửi đi không có hàng đợi gửi lại" nay **bớt nghiêm trọng**: 5 trong 11 sự kiện đã có đường thứ hai |

**Lỗi hay gặp ở đợt 12:**

| Triệu chứng | Nguyên nhân | Cách sửa |
| --- | --- | --- |
| `/me/results` trả mảng rỗng dù đã có quyết định | Quyết định chưa `Published` — kể cả đang `Approved` (`BR-23`) | Làm T-30. **Đúng thiết kế**, xem P-19 |
| Bộ dữ liệu nghiên cứu thiếu hẳn một vài nhóm | Có người liên quan chưa đồng ý nghiên cứu → loại **cả nhóm** | Đúng thiết kế (P-12). Xem `GET /privacy-notice/acknowledgements` (Admin) để biết ai còn thiếu |
| File nghiên cứu "không đọc được là nhóm nào" | Đó là **mục tiêu** — bút danh `T001`/`S001`, xáo theo seed | Đúng thiết kế (P-14, P-15) |
| `409 REPORT_NOT_READY` | Gọi `/file` khi job chưa `Succeeded` | Poll `GET /reports/{loại}/{id}` trước |
| `409 REPORT_FAILED` | Job đã `Failed` | Xem log console; yêu cầu xuất lại bằng một `POST` mới |
| Job đứng ở `Queued` mãi | Hàng đợi việc nền; app vừa khởi động lại | Chờ vài giây; xem log. Cùng hàng đợi với `FR-USR-06` và `FR-AI-02` |
| `403 FORBIDDEN_ROLE` với token Admin ở `/reports/research-dataset` | Hai lần xuất của RPT là của **PM** | Dùng token PM (`{{tokenPm}}`) |
| Chuông không có thông báo nào | Chưa module nào phát sự kiện trong kỳ này | Làm T-30 hoặc S-18 rồi xem lại |
| `GET /rounds/{id}/progress` trả `403` với Lecturer | Bảng tiến độ là của **PM** | Đúng thiết kế |

---

## B.15 — Checklist `NFR-05`: ma trận allow/deny

`NFR-05` yêu cầu **mỗi endpoint** có test cho cả case allow và case deny, **cho từng role**.
Dùng bảng này như checklist cuối cùng — mỗi ô là một request trong Postman.

| Nhóm endpoint | Admin | PM | Lecturer | Student | Mã lỗi khi deny |
| --- | :---: | :---: | :---: | :---: | --- |
| `/users/*`, `/audit-logs`, `/privacy-notice/versions/*`, `/reports/permission`, **`/settings/*`**, **`/terms/{id}/ai-settings`** | ✅ | ❌ | ❌ | ❌ | `FORBIDDEN_ROLE` |
| `/terms/*`, `/rounds/*` (ghi), `/schedule-runs/*`, `/councils/*`, `/rooms` (ghi), **`/carry-overs`** | ❌ | ✅ | ❌ | ❌ | `FORBIDDEN_ROLE` |
| `/frameworks/*`, `/claims/*` (ghi) | ❌ | ✅ | ❌ | ❌ | `FORBIDDEN_ROLE` (⚠️ **không** phải Admin) |
| `/slot-templates` (PUT), `/artifact-types` (ghi) | ✅ | ❌ | ❌ | ❌ | `FORBIDDEN_ROLE` |
| `/teams/{id}/description`, `/registration-versions` (tạo, sửa, submit), `/use-cases` (tạo), `/demo-workflows` (tạo), upload minh chứng, `/contributions` (PUT), `/me/github-username`, **`/action-items/{id}/responses`** | ❌ | ❌ | ❌ | ✅ **+ đúng nhóm** (responses: **+leader**) | sai vai → `FORBIDDEN_ROLE`; sai nhóm → `FORBIDDEN_ASSIGNMENT` |
| `/registration-versions/{id}/approve\|return\|baseline`, `/use-cases/confirm`, `/demo-workflows/freeze`, `/internal-judgments`, `/oga-scores`, `/contributions/confirm` | ❌ | ❌ | ✅ **+ là GVHD của nhóm** | ❌ | sai vai → `FORBIDDEN_ROLE`; sai phân công → `FORBIDDEN_ASSIGNMENT` |
| `/review-sessions/{id}/*` (open, lock, close, judgments, demo, attendance, minutes), **`/decisions/*`**, **`/claim-results/{id}/resolve`** | ❌ | ❌ | ✅ **+ là thành viên hội đồng của chính lượt đó** | ❌ | `FORBIDDEN_ASSIGNMENT` |
| **`/ai-runs/*`, `/ai-findings/*`** | ❌ | ❌ | ✅ **+ GVHD của nhóm \| hội đồng của lượt** | ❌ | `FORBIDDEN_ROLE` / `FORBIDDEN_ASSIGNMENT` |
| **`/review-sessions/{id}/defense-scores/aggregate`** | ❌ | ✅ | ✅ **chỉ `Chair`** | ❌ | `FORBIDDEN_ASSIGNMENT` cho `Member` |
| **`/rounds/{id}/progress`, `/reports/round-summary/*`, `/reports/research-dataset/*`** | ❌ | ✅ | ❌ | ❌ | `FORBIDDEN_ROLE` (⚠️ **không** phải Admin) |
| **`/people-lookup`** | ❌ | ✅ | ❌ | ❌ | `FORBIDDEN_ROLE` |
| **`/me/results`** | ❌ | ❌ | ❌ | ✅ **chính mình** | `FORBIDDEN_ROLE`; tham số mở rộng phạm vi bị **bỏ qua** |
| **`/me/notifications/*`** | ✅ | ✅ | ✅ | ✅ | mọi vai đều được, nhưng **chỉ của chính mình**; của người khác → **`404`** |
| Analytics / AI kết quả trước niêm phong, cột Industry | — | — | hội đồng ❌ · **GVHD ✅** | — | `FORBIDDEN_BEFORE_JUDGMENT_LOCK` (`BR-31`) |
| Quyết định chưa `Published`, với sinh viên | — | — | — | — | **`404 NOT_FOUND`** (`BR-23`), không phải 403 |
| Bất kỳ endpoint nào, tài khoản bị vô hiệu hoá | — | — | — | — | `ACCOUNT_INACTIVE` (chặn **trước** role) |
| Bất kỳ endpoint nào, chưa xác nhận privacy notice | — | — | — | — | `PRIVACY_NOTICE_REQUIRED` (chặn **trước** role) |

---

## B.16 — Bảng tra lỗi nhanh (dán cạnh màn hình khi test)

| HTTP | `code` | Nghĩa | Việc cần làm |
| --- | --- | --- | --- |
| 400 | `VALIDATION_FAILED` | Sai hình dạng đầu vào | Đọc `errors.{field}` — nó liệt kê **từng** lỗi của field đó |
| 400 | `BUSINESS_RULE_VIOLATED` | Vi phạm một `BR-xx` | `detail` **luôn** nêu mã quy tắc; tra ở `docs/srs/31-business-rules.md` |
| 400 | **`OUTCOME_BETTER_THAN_SUGGESTED`** | `BR-28` — hội đồng chọn kết luận tốt hơn gợi ý | **Không phải bug.** Chọn bằng hoặc xấu hơn `suggested-outcome` |
| 400 | **`MANDATORY_CLAIMS_UNSETTLED`** | Còn nhận định bắt buộc ở `Conflict` | `POST /claim-results/{id}/resolve` từng cái |
| 400 | **`DEFENSE_SCORES_INCOMPLETE`** | Còn ô điểm trống | Mỗi thành viên hội đồng tự nhập phần của mình |
| 401 | `UNAUTHENTICATED` | Không gửi token | Bấm Authorize trong Swagger |
| 401 | `TOKEN_EXPIRED` | Access token > 15 phút | `POST /auth/refresh` |
| 401 | `INVALID_CREDENTIALS` | 1 trong 4 nguyên nhân, **cố ý không nói rõ** | Lý do thật ở **log console** |
| 401 | `REFRESH_TOKEN_REUSED` | Dùng lại refresh token cũ → thu hồi cả chuỗi | Login lại từ đầu |
| 403 | `FORBIDDEN_ROLE` | Sai vai | Đổi token sang vai đúng |
| 403 | `FORBIDDEN_ASSIGNMENT` | Đúng vai, **sai phân công** (kể cả "không phải Chủ tịch") | `GET /auth/me` → `assignments` |
| 403 | `FORBIDDEN_BEFORE_JUDGMENT_LOCK` | Chưa niêm phong đánh giá (`BR-31`) | `POST /review-sessions/{id}/lock-judgments`. ⚠️ GVHD **không** bị chặn ở endpoint AI |
| 403 | `ACCOUNT_INACTIVE` | Tài khoản bị vô hiệu hoá | Admin `POST /users/{id}/activate` |
| 403 | `PRIVACY_NOTICE_REQUIRED` | Chưa xác nhận thông báo | `POST /privacy-notice/acknowledge` |
| 404 | `NOT_FOUND` | Không tồn tại **hoặc** không được phép biết nó tồn tại | Đúng thiết kế — xem B.1 |
| 404 | **`SETTING_NOT_FOUND`** | Khoá không có trong `SystemSettingCatalog` | Danh mục là **đóng**; thêm khoá phải sửa code |
| 409 | `CONFLICT` / `*_TAKEN` / `*_EXISTS` | Trùng khoá nghiệp vụ, hoặc `rowVersion` lệch | Đổi mã; hoặc đọc lại rồi gửi `rowVersion` mới |
| 409 | `MINUTE_ENTRY_CONFLICT` | `rowVersion` của dòng biên bản lệch | Đọc lại rồi gửi `If-Match` mới |
| 409 | **`REPORT_FAILED`** | Job xuất báo cáo đã `Failed` — mã **riêng**, không gộp với `REPORT_NOT_READY` | Xem log; `POST` lại một lần xuất mới |
| 409 | **`AI_PROVIDER_NOT_CONFIGURED`** | `Ai:ApiKey` trống — **mặc định ở dev** | Điền khoá LLM, hoặc bỏ qua đợt 10 |
| 409 | **`AI_DISABLED_FOR_TERM`** | Công tắc AI của kỳ đang tắt (một **quyết định**, khác với thiếu cấu hình) | `PUT /terms/{id}/ai-settings` |
| 409 | **`AI_RUN_IN_PROGRESS`** / **`AI_BUDGET_EXCEEDED`** | Còn run đang chạy / hết hạn mức token của mốc | `forceRerun: true`; nâng `Ai:RoundTokenBudget` |
| 413 | `PAYLOAD_TOO_LARGE` | File > 50 MB | Nén hoặc tách file |
| 415 | `UNSUPPORTED_MEDIA_TYPE` | Content-Type sai | `multipart/form-data` cho upload |
| 423 | `ACCOUNT_LOCKED` | Sai mật khẩu 5 lần | Chờ 15 phút |
| 423 | `SUBMISSION_SEALED` / `OBSERVATION_SEALED` / `OGA_SCORES_LOCKED` | Dữ liệu đã niêm phong | Không mở lại được — đúng thiết kế |
| 428 | `PRECONDITION_REQUIRED` | Thiếu header `If-Match` | Thêm header |
| 429 | `RATE_LIMITED` / `REPOSITORY_SYNC_TOO_SOON` | Vượt hạn mức | Chờ; hoặc nới ngưỡng ở Development |
| 500 | `INTERNAL_ERROR` | Lỗi không lường trước | ⚠️ **Đây mới là bug** — chụp `traceId` rồi tra log console |
| 503 | `DEPENDENCY_UNAVAILABLE` / `ANALYTICS_PROVIDER_UNAVAILABLE` | Dịch vụ ngoài lỗi | Kiểm mạng / token GitHub. ⚠️ **Endpoint của AI không bao giờ trả 503** — run về `Failed` |

> **Quy tắc phân loại bug khi test:** `500 INTERNAL_ERROR` và **chỉ nó** chắc chắn là bug.
> Mọi mã khác là hợp đồng — nếu bạn cho rằng mã trả về sai, hãy đối chiếu `docs/api/<module>.md`
> trước khi mở issue.
>
> **Một ngoại lệ đáng nhớ:** nếu **T-18** (`BR-28`) trả `200` thay vì `400 OUTCOME_BETTER_THAN_SUGGESTED`,
> đó là bug nghiêm trọng nhất hệ thống có thể có — SRS nói nguyên văn *"enforced by the backend"*.

---

## B.17 — Mẹo tăng tốc khi test

| Muốn gì | Đặt gì ở `appsettings.Development.json` |
| --- | --- |
| Niêm phong ngay thay vì chờ 5 phút | `"Sealing": { "IntervalMinutes": 1 }` |
| Snapshot analytics nhanh | `"Analytics": { "SnapshotIntervalMinutes": 1 }` |
| **Kết quả nhận định TRI hiện ngay** | `"Triangulation": { "RecomputeIntervalMinutes": 1 }` |
| **Theo dõi hạn sửa nhanh** | `"Triangulation": { "FollowUpIntervalMinutes": 1 }` |
| **Không cho job TRI chạy** (debug) | `"Triangulation": { "JobsEnabled": false }` |
| Không cho job ANL gọi GitHub thật | `"Analytics": { "JobsEnabled": false }` |
| **Test được luồng AI thật** | `"Ai": { "ApiKey": "<khoá LLM>" }` — ⚠️ SECRET, không commit |
| **Không bị chặn hạn mức token AI** | `"Ai": { "RoundTokenBudget": 999999999 }` |
| **AI timeout sớm hơn** | `"Ai": { "RequestTimeoutSeconds": 30 }` |
| Test khoá tài khoản nhanh | `"Auth": { "LockoutMinutes": 1 }` |
| Không bị `429` khi chạy Postman Runner | `"Auth": { "LoginRequestsPerMinutePerIp": 1000 }` |
| Xem SQL mà EF sinh ra | `"Microsoft.EntityFrameworkCore.Database.Command": "Information"` |
| Xem lý do thật của lỗi AUTH mơ hồ, **và prompt AI gửi đi** | `"TriAssess": "Information"` (đã bật sẵn ở file mẫu) |
| Thấy email thật thay vì log | `docker run -p 1025:1025 -p 8025:8025 axllent/mailpit` → `SmtpHost: "localhost"`, `SmtpPort: 1025`, `UseStartTls: false` → xem ở http://localhost:8025 |

**Reset toàn bộ dữ liệu test:**

```bash
cd backend && dotnet ef database drop --force --project src/TriAssess.Infrastructure --startup-project src/TriAssess.Api
```

Chạy lại app → `InitMigration` dựng lại 71 bảng và **seed bắt buộc** chạy lại (4 thứ ở bước 2).
Dữ liệu nghiệp vụ **không** quay lại — dựng lại bằng folder `_SETUP` của `postman-test-plan.md`.

> ⚠️ Lệnh này cũng là cách duy nhất để đưa một database dựng từ **15 migration cũ** sang
> `InitMigration` (gộp ngày 2026-12-01). Chạy app lên mà không drop trước thì EF coi
> `InitMigration` là chưa áp và sẽ `CREATE TABLE` lên bảng đã có.

---

## Phụ lục — Nguồn tra cứu khi test

| Cần gì | Mở file nào |
| --- | --- |
| Payload đầy đủ của một endpoint | `docs/api/<module>.md` — **cả 12 module đã có file đầy đủ** |
| Quy ước chung (envelope, phân trang, mã lỗi) | `docs/api/README.md` |
| Acceptance criteria của một FR | `docs/srs/1x-` hoặc `2x-fr-<module>.md` |
| Một `BR-xx` nói gì | `docs/srs/31-business-rules.md` |
| Một `MSG-*` nói gì | `docs/srs/33-messages.md` |
| Ngưỡng của một NFR | `docs/srs/30-nfr.md` |
| Mô hình đánh giá, ba trụ, ba khoá, TRI-2 | `docs/srs/35-assessment-model.md` |
| Danh mục nhận định, ma trận điểm | `docs/srs/36-claim-catalogue.md` |
| 11 việc còn chờ GVHD chốt | `docs/srs/34-constraints-assumptions.md` |
| Một cột trong DB kiểu gì | `docs/reports/Report4_Software_Design_Document.md` §2.3 |
| Endpoint chưa làm | `docs/api/planned-endpoints.md` — nay **chỉ còn** kênh realtime của `FR-OBS-11` |
| Danh sách đầy đủ mã lỗi | `backend/src/TriAssess.Application/Common/Errors/` (14 file). **RPT không có file riêng** — nó dùng lại `UserErrors` |
