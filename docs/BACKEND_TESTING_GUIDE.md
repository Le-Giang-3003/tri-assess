# TriAssess — Hướng dẫn test Backend API

| | |
| --- | --- |
| Phạm vi | Toàn bộ backend `backend/src/TriAssess.*` tại nhánh `develop`, ngày **2026-12-12** |
| Căn cứ trạng thái | **Source code** (controller, handler, validator, guard, entity, migration, background service) |
| Căn cứ nghiệp vụ | `docs/srs/`, `docs/api/`, `docs/reports/Report4_Software_Design_Document.md` |
| Căn cứ workflow | `docs/TriAssess_Demo_Workflows_WF01-WF03.md` — **3 workflow có sẵn, không tạo thêm** |
| Mục đích | Test tay qua Swagger / Postman / ApiDog |

> **Cách đọc file này.** PHẦN 1–3 đọc một lần trước khi bắt đầu. PHẦN 4 là tra cứu —
> mở đúng module đang test. PHẦN 5 đọc khi demo. PHẦN 6 là checklist chốt.
>
> **Ký hiệu trạng thái** dùng xuyên suốt:
> `Complete` = có endpoint, có handler, có validator, có guard, có test · `Partial` = có endpoint
> nhưng thiếu một phần tiêu chí chấp nhận của FR · `Not Implemented` = không có đường code nào ·
> `Blocked` = code đủ nhưng không chạy được vì thiếu dữ liệu/cấu hình · `Needs Verification` =
> không kết luận được bằng đọc code tĩnh.

---

## PHẦN 1 — Tổng quan Backend

### 1.1 Kiến trúc và 12 module

4 project Clean Architecture: `TriAssess.Api` (controller, contract, DevTools) →
`TriAssess.Application` (CQRS qua MediatR, validator, guard) → `TriAssess.Domain` (entity, hằng số
nghiệp vụ, `TriangulationAlgorithm`) ← `TriAssess.Infrastructure` (EF Core, SQL Server, GitHub,
LLM, SMTP, background job).

| Mã | Module | Việc chính |
| --- | --- | --- |
| AUTH | Xác thực | Google OAuth, mật khẩu, JWT + refresh rotation |
| USR | Người dùng & hệ thống | Role, vô hiệu hoá, privacy notice, system setting, audit log |
| ACD | Thiết lập học vụ | Kỳ học, import giảng viên/nhóm, nhóm, mốc (round), vòng đời mốc |
| REG | Phạm vi & truy vết | Phiếu đăng ký, use case, demo workflow, ma trận truy vết |
| FWK | Khung đánh giá | Framework + claim + score component, publish một chiều |
| SCH | Xếp lịch | Slot, availability, schedule run, hội đồng, phòng, công bố lịch |
| EVD | Minh chứng | Upload theo tag, finalize/unfinalize, niêm phong, repository |
| OBS | Ghi nhận ba trụ | Internal/External judgment, contribution, OGA, demo, điểm danh, biên bản |
| ANL | Analytics | Đồng bộ repository, snapshot, metric, cảnh báo sớm |
| AI | AI Assessment | AI run trên bộ đã niêm phong, finding, ngân sách token |
| TRI | Triangulation & quyết định | Ma trận claim×nguồn, kết luận gợi ý, quyết định, action item, điểm bảo vệ |
| RPT | Báo cáo | Tiến độ mốc, xuất báo cáo, thông báo, kết quả của sinh viên |

### 1.2 Entity nghiệp vụ chính và quan hệ

```
Term ──< AssessmentRound ──< ReviewSession ──> CouncilSlot ──> TimeSlot
 │           │    │                │
 │           │    │                └──< SessionMinuteEntry, DemoResult, Attendance, ExternalJudgment
 │           │    └──> AssessmentFramework ──< ClaimDefinition ──< ClaimSource
 │           └──< Submission ──< SubmissionArtifact
 └──< Team ──< TeamMember (Student) · TeamSupervisor (Lecturer) · TeamRepository
              └──< RegistrationVersion, UseCase, DemoWorkflow

ClaimObservation (Internal | External | Industry) ──> ClaimResult ──> MilestoneDecision
                                                                        ├──< DecisionStudentOutcome
                                                                        ├──< DecisionApproval
                                                                        └──< ActionItem
```

**Ba quan hệ liên module phải nhớ khi test:**

1. **`Submissions.LockAt` do SCH ghi, không do EVD.** `SubmissionLockAt.SyncForRoundAsync` chạy khi
   **áp dụng lịch** (`POST /schedule-runs/{id}/apply`) và khi chuyển nhóm sang slot khác. Dòng
   `Submissions` cũng được tạo ở đó.
   → **`POST .../submission/artifacts` trả `409 SUBMISSION_WINDOW_NOT_OPEN` nếu nhóm chưa có lịch.**
   Đây là ràng buộc thứ tự test quan trọng nhất của cả hệ thống.
2. **`AssessmentRounds.FrameworkId` phải trỏ framework `Published`** cùng `MilestoneType`
   (`FRAMEWORK_NOT_PUBLISHED`, `FRAMEWORK_MILESTONE_TYPE_MISMATCH`). Seeder nạp 3 framework ở
   trạng thái `Draft` → **phải publish tay trước khi tạo mốc**.
3. **`ReviewSessions.JudgmentLockedAt` là công tắc của cả trụ Industry.** Chưa đặt thì ANL, AI, TRI
   và phần Industry của OBS trả `403 FORBIDDEN_BEFORE_JUDGMENT_LOCK` hoặc dữ liệu bị che
   (`masked`/`industryMasked`/`isIndustryVisible = false`).

### 1.3 Xác thực

| | |
| --- | --- |
| Cơ chế | JWT Bearer. `Authorization: Bearer {accessToken}` |
| Access token | **15 phút** (`Auth:AccessTokenLifetimeMinutes`) |
| Refresh token | **7 ngày**, có **rotation + phát hiện dùng lại** — gửi lại token cũ trả `REFRESH_TOKEN_REUSED` và **thu hồi cả phiên** |
| Lấy token | `POST /api/v1/auth/login` (email + mật khẩu) hoặc `GET /auth/google/start` → `POST /auth/google/callback` |
| Gia hạn | `POST /api/v1/auth/refresh` với `refreshToken` |
| Swagger | Bấm **Authorize**, dán **chỉ phần token** (không có chữ `Bearer`) |

**Không có tự đăng ký (`BR-06`).** Mọi tài khoản đến từ import (`BR-20`) hoặc từ seeder Admin đầu tiên.

### 1.4 Role và phân quyền hai–ba lớp (`NFR-05`)

4 role trong bảng `Roles`: `Admin` (1), `ProgramManager` (2), `Lecturer` (3), `Student` (4).
Một user có nhiều role; `ProgramManager` **bắt buộc đã là `Lecturer`**
(`PROGRAM_MANAGER_REQUIRES_LECTURER`).

| Lớp | Kiểm gì | Mã lỗi | Hiện thực |
| --- | --- | --- | --- |
| 1 | Role của tài khoản | `403 FORBIDDEN_ROLE` | `[Authorize(Roles = ...)]`, kiểm ở middleware |
| 2 | **Phân công** cho nhóm / mốc / lượt | `403 FORBIDDEN_ASSIGNMENT` | `IAssignmentGuard` (một service duy nhất) |
| 3 | Đã khoá đánh giá chưa | `403 FORBIDDEN_BEFORE_JUDGMENT_LOCK` | `ObservationAccess`, `AnalyticsAccess`, `AiAccess`, `TriangulationAccess` |

Thứ tự kiểm của server (`Program.cs`, **đã khoá, đừng đổi**):
`UseAuthentication` → `AccountGateMiddleware` (`ACCOUNT_INACTIVE`, `PRIVACY_NOTICE_REQUIRED`) →
`UseAuthorization` (`FORBIDDEN_ROLE`) → handler (`FORBIDDEN_ASSIGNMENT`, lớp 3).

**Hệ quả cho test:** tài khoản mới **chưa xác nhận privacy notice** sẽ nhận `403
PRIVACY_NOTICE_REQUIRED` ở **mọi** endpoint trừ `/auth/*` và `/privacy-notice/*`.
→ Việc đầu tiên sau khi login: `GET /privacy-notice/current` rồi `POST /privacy-notice/acknowledge`.

### 1.5 Envelope và lỗi

Thành công (2xx có body):

```json
{ "success": true, "data": { }, "meta": { "traceId": "00-…", "timestamp": "2026-12-12T03:00:00Z", "pagination": null } }
```

`204` không có body. `202 Accepted` = việc chạy nền, poll `GET` tương ứng tới khi `status` khác
`Processing`/`Queued`/`Running`. Tải file (`GET .../file`, `.../export`) trả file thật, **không có envelope**.

Lỗi theo RFC 9457 (`application/problem+json`), **bắt theo field `code`**:

```json
{ "type": "https://triassess.app/errors/...", "title": "...", "status": 409, "detail": null,
  "instance": "/api/v1/...", "code": "SUBMISSION_WINDOW_NOT_OPEN", "source": "BusinessRule",
  "traceId": "00-…", "errors": null }
```

Mã dùng chung ở mọi endpoint: `VALIDATION_FAILED` (400) · `UNAUTHENTICATED` / `TOKEN_EXPIRED` (401) ·
`ACCOUNT_INACTIVE` / `PRIVACY_NOTICE_REQUIRED` / `FORBIDDEN_ROLE` / `FORBIDDEN_ASSIGNMENT` (403) ·
`NOT_FOUND` (404) · `CONFLICT` (409) · `PAYLOAD_TOO_LARGE` (413) · `UNSUPPORTED_MEDIA_TYPE` (415) ·
`RATE_LIMITED` (429) · `INTERNAL_ERROR` (500). **Bảng lỗi của từng endpoint ở PHẦN 4 chỉ ghi mã riêng.**

Enum luôn là **string PascalCase**. `datetime` luôn ISO 8601 **UTC có `Z`**. Phân trang:
`page` (≥1, mặc định 1), `pageSize` (1–200, mặc định 20), `sort` (tiền tố `-` = giảm dần).

### 1.6 Điều kiện tiên quyết để test (đọc kỹ — phần lớn lỗi "không test được" nằm ở đây)

| # | Việc | Chi tiết |
| --- | --- | --- |
| 1 | Config | `cp appsettings.Example.json appsettings.Development.json`, điền `Jwt:SigningKey` (≥32 ký tự), `Seed:FirstAdminEmail`, `ConnectionStrings:Default` nếu không dùng LocalDB |
| 2 | Database | `dotnet ef database update` — 2 migration: `InitMigration` (71 bảng) + `UseCaseAndObservationProvenanceForeignKeys` |
| 3 | Admin đầu tiên | `Seed:FirstAdminEmail` **chỉ đọc MỘT LẦN** khi chưa có Admin nào. Khởi động lúc field còn placeholder để lại một Admin không ai đăng nhập được → `UPDATE Users SET Email='<email thật>' WHERE Id=1` hoặc xoá DB dựng lại |
| 4 | Mật khẩu Admin | `Seed:FirstAdminPassword` trống → Admin **chỉ** đăng nhập bằng Google |
| 5 | Privacy notice | Xác nhận trước khi gọi bất kỳ endpoint nghiệp vụ nào |
| 6 | **Framework phải publish** | 3 framework seed đứng `Draft`; `SE-DEFENSE-1.2` **không được seed** |
| 7 | **Không có demo seeder** | Từ 2026-11-30 không còn `DemoDataSeeder`. Dùng `node tools/seed/seed.mjs` (gọi API, chạy trên DB trống) hoặc tạo tay theo PHẦN 3 |
| 8 | AI | `Ai:ApiKey` trống (mặc định dev) → `POST /submissions/{id}/ai-runs` trả `409 AI_PROVIDER_NOT_CONFIGURED` |
| 9 | Email | `Email:SmtpHost` trống → `LoggingEmailSender` chỉ ghi log (kể cả link đặt lại mật khẩu) |
| 10 | GitHub | `GitHub:AccessToken` trống → chỉ đọc được repository **public** |
| 11 | Swagger | Bật ở Development + Staging, **tắt ở Production**. Ghi chú endpoint đã bị `SwaggerNotesFilter` gỡ khỏi OpenAPI — bật lại bằng `Swagger:ShowOperationNotes = true`, hoặc đọc `docs/api/endpoint-notes/<module>.md` |
| 12 | DevTools | `/api/v1/dev/*` (CRUD thô 71 bảng, Admin) **mặc định TẮT**, luôn tắt ở Production, trả `404` khi tắt, **ẩn khỏi Swagger**. Bật bằng `DevTools:Enabled = true` — dùng để gỡ hai vòng lặp chết ở §1.7 |

### 1.7 Hai vòng lặp chết khi bắt đầu từ database trống

1. **Tạo kỳ cần `ProgramManager` → cấp PM cần hồ sơ giảng viên → hồ sơ giảng viên chỉ do import tạo
   → import cần một kỳ.**
   Cắt bằng: Admin tạo kỳ được không? **Không** — `POST /terms` là `ProgramManager`.
   → Dùng `/api/v1/dev/*` hoặc một câu SQL để tạo dòng `Lecturers` cho Admin, rồi
   `PUT /users/{id}/roles/ProgramManager`.
2. **Tài khoản do import tạo không có mật khẩu**, và `POST /auth/password/forgot` **thoát im lặng**
   khi `!user.HasPassword` (vẫn trả `202`) → chúng chỉ đăng nhập được bằng Google.
   → Dùng `/api/v1/dev/*` đặt `PasswordHash`, hoặc dùng `tools/seed/seed.mjs`.

---

## PHẦN 2 — Trạng thái hiện thực

### 2.1 Bảng tổng hợp theo module

Đếm từ code: **218 action** trên **40 controller class** + **9 action DevTools** = **227 route**.

```bash
cd backend/src/TriAssess.Api/Controllers
for f in *.cs; do echo "$(grep -cE '^\s*\[Http(Get|Post|Put|Patch|Delete)' "$f") $f"; done | sort -rn
```

Cột *Action* dưới đây đếm theo **controller thuộc module**, nên tổng đúng bằng 218. Hai chỗ không
trùng ranh giới module: `MeController` (8 action) nằm cả trong USR, SCH (`/me/schedule` —
`FR-SCH-11`) và RPT (`/me/results` + 4 action thông báo — `FR-RPT-03`, `FR-RPT-04`) nên được tính
hết vào USR; `ArtifactTypesController` (3 action) thuộc EVD theo FR nhưng tính vào ACD vì nó là
danh mục học vụ. Đây **không** phải cách đếm của `docs/api/<module>.md` (đếm theo *mục tài liệu*) —
hai cách đều đúng, đừng sửa cái này cho khớp cái kia.

| Module | Trạng thái | Action | Ghi chú |
| --- | --- | --- | --- |
| **AUTH** | `Complete` | 9 | Có rate limit, refresh rotation + reuse detection, bộ đếm đăng nhập sai an toàn khi gửi song song |
| **USR** | `Complete` | 33 | `SystemSettingCatalog` là danh mục **ĐÓNG** — không có đường tạo khoá mới qua API (đúng thiết kế) |
| **ACD** | `Complete` | 31 | Vòng đời mốc 6 trạng thái, preflight 4 kết quả (`Passed`/`Failed`/`Warning`/`Deferred`); không mục nào còn `Deferred` |
| **REG** | `Complete` | 20 | Có nhánh phản biện (`IsTeamReviewerAsync`) |
| **FWK** | `Blocked` | 18 | Code đủ. **Cả 3 framework seed đứng `Draft`; `SE-DEFENSE-1.2` không được seed** → mốc `ScoreMatrix` không chạy được tới khi PM tạo tay |
| **SCH** | `Partial` | 26 | Thiếu: thay thành viên hội đồng khi lượt đang `InProgress` → chặn cứng `COUNCIL_NOT_REPLACEABLE` (chờ GVHD chốt) |
| **EVD** | `Partial` | 8 | `FR-EVD-05` là job nền (đủ, idempotent). **`FR-EVD-07` xác minh quyền repository bằng PAT tĩnh, chưa phải GitHub App**; không phân biệt sâu `.docx`/`.pptx`/`.xlsx`/`.zip` (cùng chữ ký `PK`) |
| **OBS** | `Partial` | 26 | **Thiếu kênh realtime (SignalR hub) → `NFR-03` 2 giây CHƯA ĐẠT.** Thiếu điều kiện khoá biên bản thứ hai (biên bản vẫn ghi được sau khi quyết định `Approved`) |
| **ANL** | `Partial` | 5 | Chỉ provider **GitHub** có đường ghi. `line_coverage` và mọi metric SonarQube **không có dữ liệu** → `qualityTrend` rỗng |
| **AI** | `Partial` + `Blocked` | 9 | `Ai:ApiKey` trống ở mặc định dev → `409 AI_PROVIDER_NOT_CONFIGURED`. **Và kể cả khi có key: prompt KHÔNG chứa nội dung tài liệu** (`AiPromptBuilder` truyền `Excerpt: null`) nên 5/6 phép kiểm `ai.*` chỉ nhận được tên file |
| **TRI** | `Complete` | 25 | `TriangulationAlgorithm` thuần ở Domain, có test riêng; `DecisionWriteGuard` là cửa duy nhất ép `BR-28`/`BR-32`/`BR-35`/`BR-09` |
| **RPT** | `Partial` | 8 | `NotificationTypes` là danh mục **ĐÓNG** (8 loại); thiếu thông báo khi gỡ GitHub username và khi đăng privacy notice mới |
| *DevTools* | `Complete` | 9 | ⚠ **DEV-ONLY**, phải gỡ trước khi nộp — xem `docs/dev-only-crud-endpoints.md` |

### 2.2 Chức năng còn thiếu (đọc từ code, không từ báo cáo cũ)

| # | Thiếu gì | Hệ quả khi test | Căn cứ trong code |
| --- | --- | --- | --- |
| 1 | **SignalR hub cho `FR-OBS-11`** | Không có `AddSignalR`, không có `MapHub` trong `Program.cs`. Mọi đường ghi biên bản qua REST đúng thiết kế, nhưng client phải tự nạp lại để thấy dòng của người khác → **`NFR-03` (2 giây) không đạt**. Không chặn test REST | `grep AddSignalR\|MapHub` → 0 kết quả; `docs/api/planned-endpoints.md` ghi *"không thuộc phạm vi giai đoạn 1"* |
| 2 | **Điều kiện khoá biên bản thứ hai** | `MinuteEntryRights.IsEditable` chỉ đọc trạng thái lượt. Biên bản vẫn `PATCH`/`POST` được sau khi `MilestoneDecisions.Status = Approved`. Luật này chỉ **siết**, nên thiếu nó không mở quyền cho ai | `SessionMinuteEntry.cs` · `MinuteCommands.cs` |
| 3 | **Hàng đợi gửi lại email** | `SmtpEmailSender` chỉ ghi log mức Error khi SMTP lỗi, **không ném** → một đợt SMTP chết là một đợt thư mất. 5/11 sự kiện có đường thứ hai qua bảng `Notifications` | `SmtpEmailSender` |
| 4 | **Xác minh repository bằng GitHub App** | Dùng `GitHub:AccessToken` tĩnh; repository riêng tư chỉ đọc được nếu token có quyền. Hợp đồng `IGitHubRepositoryClient` giữ nguyên | `GitHubRepositoryClient.cs` |
| 5 | **Xác minh GitHub username là của chính sinh viên** | Chỉ tự khai + Admin gỡ khi bị chiếm | `SetMyGitHubUsernameCommand` |
| 6 | **Metric SonarQube / Coverage** | `AnalyticsQueryDefaults.QualityProviders` lọc `SonarQube` + `Coverage`, nhưng **không có service nào ghi metric của hai provider đó** — chỉ `MetricProviders.GitHub` có đường ghi. `line_coverage` đã seed định nghĩa nhưng không bao giờ có giá trị | `AnalyticsSnapshotService.cs:177`, `RepositorySyncService.cs:214` |
| 7 | **Thông báo khi gỡ GitHub username / đăng privacy notice mới** | `NotificationTypes` chỉ có 8 loại và là CHECK constraint → thêm sự kiện cần migration | `NotificationTypes` |
| 8 | **Trạng thái `Archived` của framework** | Có trong enum + CHECK, **không endpoint nào đặt nó** | `FrameworkStatuses` |
| 9 | **Framework `SE-DEFENSE-1.2`** | Không có dòng nào được seed; khung `DefenseCommittee` rỗng không publish được | `DatabaseSeeder` + `FrameworkCatalog` |
| 10 | **Job dọn dữ liệu theo thời hạn lưu** | Chưa chốt thời hạn, chưa có job | Report 3 §5.4 #11 |
| 11 | ★ **Trích nội dung tài liệu để đưa vào AI** | `AiPromptBuilder` chỉ lấy `ArtifactTypeCode`, `Version`, `FileName` và truyền **`Excerpt: null`** → LLM **chưa bao giờ đọc nội dung** `.docx`/`.pdf` của nhóm. Hệ quả: 5 trong 6 check key `ai.*` (`ai.srs_product_match`, `ai.sdd_code_match`, `ai.test_report_credibility`, `ai.report_language_english`, `ai.usecase_code_found`) **không có dữ liệu để kết luận**, chỉ `ai.usecase_transaction_count` đọc được từ bảng `UseCases`. Có key AI cũng không chữa được chỗ này | `AiPromptBuilder.cs:152-167` — `Select(a => new { a.ArtifactTypeCode, a.Version, a.FileName })`, `new AiDocumentInput(..., Excerpt: null)` |

### 2.3 Service / handler chưa hoàn chỉnh · placeholder · TODO

**Không có.** Quét toàn bộ `backend/src`:

```bash
grep -rn 'TODO\|FIXME\|NotImplementedException\|HACK\|placeholder' backend/src --include=*.cs
```

→ chỉ **2 kết quả**, cả hai là văn bản tiếng Việt trong comment giải thích
(`AnalyticsSnapshotService.cs:111`, `ErrorCodes.cs:716`). **Không có `NotImplementedException`, không có
stub, không có handler rỗng nào trong backend.** Những gì thiếu ở §2.2 là *thiếu hẳn đường code*,
không phải *code để trống*.

### 2.4 Validation và phân quyền còn khuyết

| Chỗ | Nhận xét |
| --- | --- |
| FWK **không có lớp 2 của `NFR-05`** | **Đúng thiết kế, không phải thiếu** — một framework là cấu hình toàn hệ thống, không thuộc nhóm/mốc nào nên không có phân công để kiểm. Thay vào đó có `FrameworkEditGuard` ép `BR-21` |
| `FR-OBS-09` (điều kiện cá nhân) không có endpoint ghi | Đúng thiết kế — job nền tính lại khi OGA hoặc điểm danh đổi; đọc qua `GET .../individual-eligibility` |
| `FrameworkCheckKeys.IsKnown` tra **hằng số**, không tra bảng | Thêm metric mới phải deploy. Là refactor, không phải thiếu chức năng (`FrameworkCheckKeys` ở Domain nên không truy vấn DB được) |
| Kiểm chữ ký file bị **bỏ qua** nếu stream không tua lại được | Đánh đổi có chủ ý, ghi rõ trong `UploadArtifactCommand`. Stream multipart của ASP.NET Core đã buffer nên thực tế luôn kiểm được |
| `/auth/password/forgot` **thoát im lặng** khi user chưa có mật khẩu | Luôn trả `202` (chống dò email). Khi test: `202` **không** bảo đảm đã gửi thư |

### 2.5 Chỗ lệch giữa tài liệu và code

| Tài liệu nói | Code nói | Ai đúng |
| --- | --- | --- |
| `CLAUDE.md` §6 và `docs/api/README.md`: **217 action** | `grep -rhE '^\s*\[Http(Get\|Post\|Put\|Patch\|Delete)' Controllers/*.cs \| wc -l` → **218** | **Code**. Tài liệu chậm một action (`POST /terms/{id}/rounds/delete`) |
| Tự nhận xét Review 2 (D-01…D-05, trích trong file workflow): *`ObservationsController`/`TriangulationController` không tồn tại · không có SignalR hub · chỉ có `SubmissionSealingService` · thiếu 17/70 bảng gồm `ClaimResults`, `MilestoneDecisions`, `DecisionApprovals`, `ActionItems` · chỉ WF-01 demo được* | `ObservationsController`, `CouncilSessionController`, `MinutesController`, `TriangulationController`, `DecisionsController`, `ActionItemsController` **đều tồn tại**; 4 bảng đó **đều có trong `InitMigration`**; có **5** background service định kỳ, không phải 1 | **Code.** Bản tự nhận xét đó đã **lạc hậu**; chỉ còn **một** mục của nó vẫn đúng: **SignalR hub thật sự chưa có** |
| `docs/archive/triassess-database-design-v3.8.md` §15 | `SystemSettings.IsRequired`; `AuditLogs.UserId` và `SystemSettings.UpdatedByUserId` không có FK | Code đúng, lệch đã được ghi lại |

### 2.6 Blocker quan trọng khi test Swagger

| # | Blocker | Cách vượt |
| --- | --- | --- |
| **B1** | **Framework seed đứng `Draft`** → `POST /terms/{id}/rounds` trả `409 FRAMEWORK_NOT_PUBLISHED` | `GET /frameworks` → `GET /frameworks/{id}/publish/preflight` (đọc `blockers`) → `POST /frameworks/{id}/publish` |
| **B2** | **`SE-DEFENSE-1.2` không được seed** | Mốc `DefenseCommittee`/`SecondDefense` (`OutcomeMode = ScoreMatrix`): `POST /frameworks` → `POST /frameworks/{id}/claims` → `PUT /frameworks/{id}/score-components` (tổng `weightPercent` = 100) → publish |
| **B3** | **Không có dữ liệu demo** | `node tools/seed/seed.mjs` (1 kỳ + 4 nhóm ở 4 điểm khác nhau) hoặc theo trình tự PHẦN 3 |
| **B4** | **Hai vòng lặp chết** (§1.7) | Bật `DevTools:Enabled` hoặc một câu SQL ở máy dev |
| **B5** | **`Submissions` chỉ tồn tại sau khi áp dụng lịch** → upload trả `409 SUBMISSION_WINDOW_NOT_OPEN` | Phải đi hết SCH trước EVD (PHẦN 3) |
| **B6** | **`LockAt` là mốc tuyệt đối tính từ giờ phiên review** (`BR-18`) → không chờ được trong một buổi test | Đặt `TimeSlot` vào quá khứ/sắp tới, hoặc sửa `Submissions.LockAt` qua DevTools/SQL, rồi chờ ≤ `Sealing:IntervalMinutes` (5 phút) |
| **B7** | **`Ai:ApiKey` trống** → `409 AI_PROVIDER_NOT_CONFIGURED` | Khai key thật, hoặc chấp nhận nhánh `BR-34` (AI `Unavailable`, claim vẫn triangulate bằng 2 trụ còn lại) |
| **B8** | **Snapshot Analytics đến SAU niêm phong vài phút** | `GET /submissions/{id}/analytics-snapshot` trả `409 ANALYTICS_SNAPSHOT_NOT_AVAILABLE` nghĩa là *đang chụp*; chờ ≤ `Analytics:SnapshotIntervalMinutes` (5 phút) |
| **B9** | **5 background job KHÔNG gọi được từ Swagger** | Không có endpoint trigger nào. Chỉ chờ, hoặc rút ngắn interval trong config rồi khởi động lại |
| **B10** | **Ghi chú endpoint đã bị gỡ khỏi Swagger** | `Swagger:ShowOperationNotes = true`, hoặc đọc `docs/api/endpoint-notes/<module>.md` |

### 2.7 Năm background job — cơ chế chạy thật

**Không job nào có endpoint trigger.** Tất cả là `BackgroundService` + `PeriodicTimer`, idempotent, tự bù sau khởi động lại.

| Job | FR | Chu kỳ (khoá config) | Công tắc |
| --- | --- | --- | --- |
| `SubmissionSealingService` | `FR-EVD-05` | 5 phút (`Sealing:IntervalMinutes`) | `Sealing:Enabled` = true |
| `RepositorySyncBackgroundService` | `FR-ANL-01` | quét 1 giờ, đồng bộ mỗi 6 giờ (`Analytics:SyncIntervalHours`) | `Analytics:JobsEnabled` = true |
| `AnalyticsSnapshotBackgroundService` | `FR-ANL-02` | 5 phút (`Analytics:SnapshotIntervalMinutes`) | `Analytics:JobsEnabled` |
| `ClaimResultRecomputeBackgroundService` | `FR-TRI-01`, `02` | 5 phút (`Triangulation:RecomputeIntervalMinutes`) | `Triangulation:JobsEnabled` = true |
| `RevisionFollowUpBackgroundService` | `FR-TRI-10` / `BR-30` | 15 phút (`Triangulation:FollowUpIntervalMinutes`) | `Triangulation:JobsEnabled` |

Thêm `BackgroundJobQueue` (hàng đợi in-process) phục vụ các endpoint trả `202`: import, AI run,
schedule run, xuất báo cáo. Những cái này **có** endpoint poll.

---

## PHẦN 3 — Thứ tự test đề nghị

### 3.1 Thứ tự module

Thứ tự này rút ra từ **khoá ngoại thật, guard thật và quy tắc nghiệp vụ thật**, không theo thứ tự CRUD.

| # | Module | Điều kiện trước | Vì sao phải sau |
| --- | --- | --- | --- |
| 1 | **AUTH** | Admin đầu tiên đã seed | Mọi endpoint khác cần token |
| 2 | **USR** (privacy notice) | Có token | `AccountGateMiddleware` chặn mọi endpoint nghiệp vụ tới khi xác nhận |
| 3 | **USR** (role, user) | Admin | `ProgramManager` phải đã là `Lecturer` → mà `Lecturers` chỉ do import tạo → cắt vòng lặp ở đây (§1.7) |
| 4 | **FWK** | PM | `AssessmentRounds.FrameworkId` đòi framework **`Published`** cùng `MilestoneType`. **Phải publish TRƯỚC khi tạo mốc** |
| 5 | **ACD** (kỳ, import, nhóm) | PM + framework đã publish | `Teams` cần `Terms`; `Lecturers`/`Students` cần import; import cần `Terms` |
| 6 | **ACD** (mốc) | Có kỳ + framework `Published` | `AssessmentRounds` cần cả hai |
| 7 | **REG** | Có nhóm + có `Terms.BaselineDeadline` | `RegistrationVersions` → `UseCases` → `DemoWorkflows` theo đúng chuỗi đó |
| 8 | **SCH** | Mốc ở `SlotRegistration` → `Scheduling` | Tạo `TimeSlots`, `Councils`, `ReviewSessions`. **Bước áp dụng lịch là chỗ sinh `Submissions` + `LockAt`** |
| 9 | **EVD** | **Nhóm đã có `ReviewSession`** + mốc ở `Submission` | Không có `Submissions` thì upload trả `409 SUBMISSION_WINDOW_NOT_OPEN` |
| 10 | **ANL** (đăng ký repo + sync) | Có `TeamRepositories` | Snapshot cần commit; đăng ký repo thuộc EVD (`POST /teams/{id}/repository`) |
| 11 | **OBS** (Internal, contribution, OGA) | Có nhóm + mốc + framework có claim trụ `Internal` | `ClaimObservations` cần `ClaimDefinitions`; `BR-40` khoá Internal tại thời điểm niêm phong → **ghi Internal TRƯỚC khi niêm phong** |
| 12 | *(chờ)* **Niêm phong** | `LockAt` đã qua + job đã chạy | `Submissions.Status = Sealed`. Mọi thứ phía dưới cần `Sealed` |
| 13 | **OBS** (mở lượt, điểm danh, demo, External, biên bản) | Bộ minh chứng `Sealed` | `POST /review-sessions/{id}/open` trả `409 SUBMISSION_NOT_SEALED` nếu chưa |
| 14 | **OBS** (`lock-judgments`) | Đã ghi External | Đặt `JudgmentLockedAt`, chụp `initialValue` |
| 15 | **AI** | Bộ `Sealed` + framework có check key `ai.*` + `Ai:ApiKey` | `409 AI_SUBMISSION_NOT_SEALED` / `AI_NO_CHECKS_IN_FRAMEWORK` / `AI_PROVIDER_NOT_CONFIGURED` |
| 16 | **ANL** (snapshot, dashboard) | Đã `lock-judgments` | `AnalyticsAccess` đòi ≥ 1 lượt có `JudgmentLockedAt` (`BR-31`) |
| 17 | **TRI** (ma trận, claim result) | Đã `lock-judgments` + job recompute đã chạy | `ClaimResults` do `ClaimResultRecomputeBackgroundService` ghi (5 phút) |
| 18 | **TRI** (quyết định, phê duyệt, công bố) | Claim result không còn `Pending`/`Conflict` ở claim bắt buộc | `BR-32` chặn `submit-for-approval` |
| 19 | **OBS** (`close`) | Đã điểm danh + đã khoá | `409 ATTENDANCE_INCOMPLETE` / `JUDGMENTS_NOT_LOCKED` |
| 20 | **RPT** | Có quyết định `Published` | `GET /me/results` trả **mảng rỗng** nếu chưa có quyết định `Published` — đúng thiết kế (`BR-23`), không phải lỗi |

### 3.2 Chuỗi endpoint trong từng module, kèm ID phải chuyển tiếp

**AUTH + privacy notice**

```
POST /auth/login              → data.accessToken   (dán vào Authorize của Swagger)
GET  /privacy-notice/current  → data.version
POST /privacy-notice/acknowledge  { version, researchConsent }
GET  /auth/me                 → data.roles, data.assignments   (dùng để biết mình được phân công gì)
```

**USR — cắt vòng lặp chết**

```
(DevTools/SQL) tạo dòng Lecturers cho Admin
PUT  /users/{userId}/roles/Lecturer
PUT  /users/{userId}/roles/ProgramManager      → 409 PROGRAM_MANAGER_REQUIRES_LECTURER nếu bỏ bước trên
```

**FWK — publish trước khi tạo mốc**

```
GET  /frameworks?status=Draft          → data[].id
GET  /frameworks/{id}/publish/preflight → data.canPublish, data.blockers[]
POST /frameworks/{id}/publish          → data.status = "Published"
```

**ACD**

```
POST /terms                              → data.id = termId
POST /terms/{termId}/imports/lecturers   → 202, data.id = importBatchId   (multipart: file)
GET  /import-batches/{importBatchId}     → poll tới khi status ≠ Processing
POST /terms/{termId}/imports/teams       → 202 + poll như trên
GET  /terms/{termId}/teams               → data[].id = teamId
PUT  /terms/{termId}/oga-components      (tổng weightPercent = 100)
POST /terms/{termId}/rounds              → data.id = roundId   (cần frameworkId đã Published)
PUT  /rounds/{roundId}/required-artifact-types
PUT  /rounds/{roundId}/council-roles
GET  /rounds/{roundId}/transitions/preflight  → data.targets[].canTransition
POST /rounds/{roundId}/transitions       { to: "SlotRegistration" }
```

**SCH — chuỗi dài nhất, và là chuỗi mở cửa cho EVD**

```
GET  /slot-templates                                  → 5 mẫu đã seed
POST /rounds/{roundId}/time-slots { reviewDates: [...] } → data[].id = timeSlotId
PUT  /rounds/{roundId}/my-availability { timeSlotIds }   (mỗi giảng viên tự khai)
PUT  /rounds/{roundId}/teams/{teamId}/availability       (leader khai, đủ requiredTeamSlots)
POST /rounds/{roundId}/transitions { to: "Scheduling" }
POST /rounds/{roundId}/councils   { members, assignments } → data.id = councilId
POST /rounds/{roundId}/schedule-runs  → 202, data.id = scheduleRunId
GET  /schedule-runs/{scheduleRunId}   → poll tới status = Succeeded
POST /schedule-runs/{scheduleRunId}/apply   ← ★ SINH Submissions + LockAt
POST /rounds/{roundId}/room-assignment-runs → 202 + poll + apply
POST /rounds/{roundId}/schedule/publish     → data.submissionsWithLockAt
GET  /rounds/{roundId}/councils             → ... reviewSessionId
```

**EVD**

```
POST /teams/{teamId}/repository { repository: "owner/name" }
GET  /rounds/{roundId}/teams/{teamId}/submission → data.id = submissionId, data.lockAt, data.requiredTags
POST /rounds/{roundId}/teams/{teamId}/submission/artifacts   (multipart)
GET  /submissions/{submissionId}/artifacts   → data[].version (= max+1 theo tag)
POST /submissions/{submissionId}/finalize    → status Draft → Finalized
POST /submissions/{submissionId}/unfinalize  → về Draft
(chờ LockAt + job 5 phút)                    → status = Sealed
```

**OBS + AI + ANL + TRI**

```
PUT  /rounds/{roundId}/teams/{teamId}/internal-judgments      ← TRƯỚC khi niêm phong (BR-40)
PUT  /rounds/{roundId}/teams/{teamId}/contributions           (tổng share = 100)
PUT  /teams/{teamId}/oga-scores
POST /review-sessions/{reviewSessionId}/open                  (cần Sealed)
PUT  /review-sessions/{reviewSessionId}/attendance
PUT  /review-sessions/{reviewSessionId}/demo-results
POST /review-sessions/{reviewSessionId}/demo-issues           → data.id = issueId
PUT  /review-sessions/{reviewSessionId}/external-judgments
POST /review-sessions/{reviewSessionId}/minutes               → data.entries[].id, .rowVersion
PATCH /minutes/{entryId}   + header  If-Match: {rowVersion}    ← bắt buộc
POST /review-sessions/{reviewSessionId}/lock-judgments        ← ★ MỞ trụ Industry
POST /submissions/{submissionId}/ai-runs  → 202, data.id = aiRunId  → GET /ai-runs/{aiRunId}
GET  /review-sessions/{reviewSessionId}/triangulation-matrix
GET  /review-sessions/{reviewSessionId}/claim-results?status=Conflict → data[].id = claimResultId, .rowVersion
POST /claim-results/{claimResultId}/resolve { rowVersion, level|yesNo|number, note }
GET  /review-sessions/{reviewSessionId}/suggested-outcome
POST /review-sessions/{reviewSessionId}/decision   → data.id = decisionId
PATCH /decisions/{decisionId}   { finalOutcome, outcomeNote, revisionDueAt, studentOutcomes }
POST /decisions/{decisionId}/action-items          → data.id = actionItemId
POST /decisions/{decisionId}/submit-for-approval
POST /decisions/{decisionId}/approve               (MỖI thành viên hội đồng, BR-09)
POST /decisions/{decisionId}/publish
POST /review-sessions/{reviewSessionId}/close
```

### 3.3 ID phải dùng lại giữa các API

| ID | Lấy từ | Dùng ở |
| --- | --- | --- |
| `accessToken` | `POST /auth/login` · `POST /auth/refresh` | Header `Authorization` của mọi request |
| `termId` | `POST /terms` | import, teams, rounds, oga-components, ai-settings |
| `importBatchId` | `POST /terms/{id}/imports/*` (202) | `GET /import-batches/{id}` để poll |
| `teamId` | `GET /terms/{id}/teams` | REG, SCH availability, EVD, OBS, ANL |
| `frameworkId` | `GET /frameworks` | `POST /terms/{id}/rounds` |
| `roundId` | `POST /terms/{id}/rounds` | SCH, EVD, OBS, carry-overs, round-summary |
| `timeSlotId` | `POST /rounds/{id}/time-slots` | availability, council assignments |
| `councilId` | `POST /rounds/{id}/councils` | `PUT /councils/{id}/members/{lecturerId}`, move session |
| `scheduleRunId` | `POST /rounds/{id}/schedule-runs` (202) | poll + `POST /schedule-runs/{id}/apply` |
| `reviewSessionId` | `GET /rounds/{id}/councils` · `GET /me/schedule` | **toàn bộ OBS + TRI** |
| `submissionId` | `GET /rounds/{r}/teams/{t}/submission` | artifacts, finalize, dossier, ai-runs, analytics-snapshot |
| `artifactId` | `GET /submissions/{id}/artifacts` | `GET /artifacts/{id}/file`, `responseArtifactId` của action item |
| `aiRunId` | `POST /submissions/{id}/ai-runs` (202) | poll, claim-results, findings |
| `claimResultId` + `rowVersion` | `GET /review-sessions/{id}/claim-results` | `POST /claim-results/{id}/resolve` |
| `decisionId` | `POST /review-sessions/{id}/decision` | patch, approve, reject, publish, action-items, tài liệu |
| `actionItemId` | `POST /decisions/{id}/action-items` | responses, verify, reject |
| `entryId` + `rowVersion` | `GET`/`POST /review-sessions/{id}/minutes` | `PATCH`/`DELETE /minutes/{entryId}` + `If-Match` |
| `claimDefinitionId` | `GET /frameworks/{id}/claims` | judgment, action item |
| `scoreComponentId` | `GET /frameworks/{id}/score-components` | `PUT /review-sessions/{id}/defense-scores` |

### 3.4 Endpoint cần dữ liệu seed sẵn

| Endpoint | Dữ liệu seed | Nguồn |
| --- | --- | --- |
| `GET /artifact-types` | **13 tag**: `Slide`, `Report1`…`Report6`, `TestReport`, `ProjectTracking`, `DemoScript`, `Diagrams`, `SourcePackage`, `DemoVideo` | `InitMigration` |
| `GET /slot-templates` | **5 slot**: 07:00–09:15, 09:30–11:45, 12:30–14:45, 15:00–17:15, 18:15–20:30 | `InitMigration` |
| `GET /analytics/metric-definitions` | **6 metric**: `active_weeks`, `commit_share`, `commit_week_concentration`, `line_coverage`, `owned_path_commit_share`, `pr_review_ratio` | `InitMigration` |
| `PUT /users/{id}/roles/{role}` | **4 role**: `Admin`(1), `ProgramManager`(2), `Lecturer`(3), `Student`(4) | `InitMigration` |
| `GET /frameworks` | **3 framework ở `Draft`**: `SE-REVIEW-1 v1` (12 claim), `SE-REVIEW-2 v1` (13), `SE-COMMITTEE-1.1 v1` (25) | `DatabaseSeeder` |
| `GET /privacy-notice/current` | Phiên bản 1 | `DatabaseSeeder` |
| `GET /settings` | Khoá `ai.enabled` | `DatabaseSeeder` |
| `GET /users` | **Admin đầu tiên** từ `Seed:FirstAdminEmail` | `DatabaseSeeder` |

**Không có** seed cho: `Terms`, `Teams`, `Students`, `Lecturers`, `AssessmentRounds`, `Rooms`,
`TimeSlots`, `Councils`, `Submissions`, hay framework `SE-DEFENSE-1.2`.

---

## PHẦN 4 — Tra cứu toàn bộ endpoint

**Base URL:** `https://localhost:7001/api/v1` · OpenAPI `/swagger/v1/swagger.json`
**Mọi URL dưới đây rút gọn, bỏ tiền tố `/api/v1`.**
Mọi response 2xx có body đều bọc trong envelope `{success, data, meta}` — phần **Output** dưới đây
mô tả **nội dung của `data`**. Mã lỗi ghi ở từng endpoint là **mã riêng**; mã dùng chung xem §1.5.

---

### 4.1 AUTH — Xác thực (9 action)

#### Bắt đầu đăng nhập Google
- **Method:** GET
- **URL:** `/auth/google/start?redirectUri={uri}`
- **Status:** `Complete`

**Input:** query `redirectUri` (string, bắt buộc) — phải nằm trong allow-list dẫn xuất từ `Frontend:BaseUrl`. No request body. Không cần token.
**Output:** `200` · `{ authorizationUrl, state, expiresAt }`. `state` sống 10 phút (`Auth:OAuthStateLifetimeMinutes`).
**Notes:** Lỗi riêng `400 REDIRECT_URI_NOT_ALLOWED`. Không khai `Frontend:BaseUrl` thì **mọi** redirectUri bị từ chối (có chủ ý). Bước tiếp: `POST /auth/google/callback`.

#### Hoàn tất đăng nhập Google
- **Method:** POST
- **URL:** `/auth/google/callback`
- **Status:** `Complete`

**Input:** `{ "code": "4/0A...", "state": "<state vừa nhận>", "redirectUri": "http://localhost:5173/auth/callback" }`. Không cần token.
**Output:** `200` · `AuthSessionDto` = `{ accessToken, tokenType: "Bearer", expiresIn, accessTokenExpiresAt, refreshToken, refreshTokenExpiresAt, user, privacyNotice }`.
**Notes:** Lỗi riêng `400 INVALID_STATE`, `400 GOOGLE_EXCHANGE_FAILED`, `403 ACCOUNT_NOT_PROVISIONED` (email chưa được import — `BR-06`), `403 ACCOUNT_INACTIVE`. **Cần `Google:ClientId` + `ClientSecret`** → không test được bằng Swagger thuần, phải đi qua trình duyệt. Dùng `POST /auth/login` để test nhanh.

#### Gia hạn phiên
- **Method:** POST
- **URL:** `/auth/refresh`
- **Status:** `Complete`

**Input:** `{ "refreshToken": "<token>" }`. Không cần access token.
**Output:** `200` · `AuthSessionDto` với **cặp token MỚI** (rotation).
**Notes:** Lỗi riêng `401 REFRESH_TOKEN_INVALID`, `401 REFRESH_TOKEN_REUSED` — gửi lại token đã dùng sẽ **thu hồi cả phiên**, đây là ca đáng test. Access token sống 15 phút.

#### Đăng nhập bằng mật khẩu
- **Method:** POST
- **URL:** `/auth/login`
- **Status:** `Complete`

**Input:** `{ "email": "admin@fpt.edu.vn", "password": "TriAssess@2026" }`. Không cần token.
**Output:** `200` · `AuthSessionDto`.
**Notes:** Lỗi riêng `401 INVALID_CREDENTIALS`, `423 ACCOUNT_LOCKED` (kèm field gốc `lockoutEndAt`; 5 lần sai → khoá 15 phút, `NFR-06` — bộ đếm an toàn khi gửi song song), `429 RATE_LIMITED` (30 req/phút/IP, có `Retry-After`). **Tài khoản do import tạo KHÔNG có mật khẩu** → luôn `401`. Đây là endpoint đầu tiên của mọi phiên test.

#### Đặt / đổi mật khẩu
- **Method:** POST
- **URL:** `/auth/password`
- **Status:** `Complete`

**Input:** `{ "currentPassword": null, "newPassword": "MatKhauMoi@2026" }`. Cần token (`any`).
**Output:** `204 No Content` — **không có body, không có envelope**.
**Notes:** Lỗi riêng `400 CURRENT_PASSWORD_REQUIRED` (bắt buộc khi tài khoản **đã** có mật khẩu), `VALIDATION_FAILED` khi `newPassword` < 10 ký tự (`Auth:PasswordMinLength`). `[SkipPrivacyNoticeGate]` → gọi được khi chưa xác nhận privacy notice.

#### Quên mật khẩu
- **Method:** POST
- **URL:** `/auth/password/forgot`
- **Status:** `Partial`

**Input:** `{ "email": "student@fpt.edu.vn" }`. Không cần token.
**Output:** `202` · `{ message: "..." }`.
**Notes:** **Luôn trả `202`** dù email không tồn tại (chống dò email) **và** khi user chưa có mật khẩu (`!HasPassword` → thoát im lặng). Vì vậy `202` **không** chứng minh thư đã gửi. `Email:SmtpHost` trống → link chỉ nằm trong log. Giới hạn 5 req/giờ/email + 20 req/giờ/IP → `429`. Token đặt lại sống 30 phút.

#### Đặt lại mật khẩu bằng token
- **Method:** POST
- **URL:** `/auth/password/reset`
- **Status:** `Complete`

**Input:** `{ "token": "<token trong email/log>", "newPassword": "MatKhauMoi@2026" }`. Không cần token.
**Output:** `204 No Content`.
**Notes:** Lỗi riêng `400 RESET_TOKEN_INVALID` (sai, đã dùng, hoặc hết 30 phút). Lấy token từ log khi chạy `LoggingEmailSender`.

#### Đăng xuất
- **Method:** POST
- **URL:** `/auth/logout?allSessions={bool}`
- **Status:** `Complete`

**Input:** body **tuỳ chọn** `{ "refreshToken": "<token>" }`; query `allSessions` (bool, mặc định `false`). Cần token.
**Output:** `204 No Content`.
**Notes:** Endpoint **duy nhất** có `[AllowInactiveAccount]` → tài khoản đã vô hiệu hoá vẫn đăng xuất được. `allSessions=true` thu hồi mọi refresh token của user.

#### Thông tin người đang đăng nhập
- **Method:** GET
- **URL:** `/auth/me`
- **Status:** `Complete`

**Input:** No request body. Cần token (`any`).
**Output:** `200` · `{ user: { id, email, fullName, isActive, lastLoginAt, hasPassword, ... }, roles: ["Admin"], student, lecturer, assignments, privacyNotice }`. `student`/`lecturer` là `null` nếu không phải vai đó.
**Notes:** **`assignments` là nguồn duy nhất của lớp 2 `NFR-05`** — cùng `IAssignmentGuard` mà server dùng để chặn, nên thứ ở đây và thứ server chặn không bao giờ lệch. Gọi ngay sau login để biết mình test được gì. `[SkipPrivacyNoticeGate]`.

---

### 4.2 USR — Người dùng và hệ thống (33 action)

#### Thông báo xử lý dữ liệu hiện hành
- **Method:** GET
- **URL:** `/privacy-notice/current`
- **Status:** `Complete`

**Input:** No request body. Cần token (`any`).
**Output:** `200` · `{ version, effectiveAt, contentMarkdown, acknowledgedVersion, acknowledgementRequired, researchConsent, upcoming }`.
**Notes:** `[SkipPrivacyNoticeGate]`. `acknowledgementRequired = true` → **phải** gọi `acknowledge` trước khi gọi bất kỳ endpoint nghiệp vụ nào. Lỗi riêng `409 PRIVACY_NOTICE_NOT_CONFIGURED`.

#### Xác nhận thông báo
- **Method:** POST
- **URL:** `/privacy-notice/acknowledge`
- **Status:** `Complete`

**Input:** `{ "version": 1, "researchConsent": true }` — cả hai tuỳ chọn (`version` null = phiên bản hiện hành).
**Output:** `200` · `{ version, acknowledgedAt, researchConsent }`.
**Notes:** Lỗi riêng `409 NOTICE_VERSION_MISMATCH`. **Bước bắt buộc thứ hai của mọi phiên test.** `researchConsent` là `FR-USR-05`, lưu riêng cho từng phiên bản.

#### Đổi lựa chọn đồng ý nghiên cứu
- **Method:** PUT
- **URL:** `/me/research-consent`
- **Status:** `Complete`

**Input:** `{ "researchConsent": false }`. Cần token (`any`).
**Output:** `200` · `{ version, researchConsent }`.
**Notes:** Không liên quan phân quyền; mọi role gọi được cho chính mình (`+self`).

#### Khai GitHub username
- **Method:** PUT
- **URL:** `/me/github-username`
- **Status:** `Partial`

**Input:** `{ "gitHubUsername": "le-giang-3003" }`. Role `Student`.
**Output:** `200` · `{ gitHubUsername }`.
**Notes:** Lỗi riêng `409 GITHUB_USERNAME_TAKEN`. **Không có xác minh username là của chính sinh viên** (chờ GitHub App — Report 3 §5.4 #11): ai cũng khai được tên của người khác, Admin gỡ bằng `POST /users/{id}/github-username/release`. Cần cho claim `commit_share` của ANL.

#### Lịch của tôi
- **Method:** GET
- **URL:** `/me/schedule?roundId={int}&includeCancelled={bool}`
- **Status:** `Complete`

**Input:** query `roundId` (tuỳ chọn), `includeCancelled` (bool, mặc định false). Cần token (`any`).
**Output:** `200` · mảng lượt review của chính người gọi (giảng viên: lượt mình là thành viên hội đồng; sinh viên: lượt của nhóm mình), `meta.pagination = null`.
**Notes:** Cách dễ nhất để **lấy `reviewSessionId`** mà không cần quyền PM. Rỗng tới khi lịch được công bố.

#### Kết quả của tôi
- **Method:** GET
- **URL:** `/me/results?roundId={int}`
- **Status:** `Complete`

**Input:** query `roundId` (tuỳ chọn). Role `Student`.
**Output:** `200` · mảng kết quả theo mốc, kèm kết luận nhóm, kết luận cá nhân, claim result và action item.
**Notes:** **Chỉ trả quyết định `Published` (`BR-23`)** → **mảng rỗng là đúng thiết kế** khi chưa có quyết định nào được công bố, không phải lỗi. Đây là bước cuối của WF-03.

#### Danh sách thông báo của tôi
- **Method:** GET
- **URL:** `/me/notifications?unreadOnly={bool}&page=1&pageSize=20`
- **Status:** `Complete`

**Input:** query `unreadOnly`, `page`, `pageSize`. Cần token (`any`).
**Output:** `200` · mảng thông báo + `meta.pagination`.
**Notes:** 8 loại trong danh mục **ĐÓNG**: `RegistrationOpened`, `SchedulePublished`, `LockAtApproaching`, `SubmissionSealed`, `DecisionPublished`, `ActionItemDue`, `RevisionFollowUp`, `SessionCancelled`. `NotificationWriter` là đường ghi duy nhất.

#### Số thông báo chưa đọc
- **Method:** GET
- **URL:** `/me/notifications/unread-count`
- **Status:** `Complete`

**Input:** No request body. Cần token (`any`).
**Output:** `200` · `{ unread: 3 }`.
**Notes:** —

#### Đánh dấu một thông báo đã đọc
- **Method:** POST
- **URL:** `/me/notifications/{id}/read`
- **Status:** `Complete`

**Input:** path `id` (int). No request body. Cần token (`any`).
**Output:** `204 No Content`.
**Notes:** `404 NOT_FOUND` nếu thông báo không thuộc người gọi (không tiết lộ nó tồn tại).

#### Đánh dấu tất cả đã đọc
- **Method:** POST
- **URL:** `/me/notifications/read-all`
- **Status:** `Complete`

**Input:** No request body. Cần token (`any`).
**Output:** `200` · `{ markedRead: 5 }`.
**Notes:** —

#### Danh sách người dùng
- **Method:** GET
- **URL:** `/users?q=&role=&isActive=&gitHubUsername=&page=1&pageSize=20&sort=`
- **Status:** `Complete`

**Input:** query `q`, `role`, `isActive` (bool), `gitHubUsername`, `page`, `pageSize`, `sort`. Role `Admin`.
**Output:** `200` · mảng user + `meta.pagination`.
**Notes:** `gitHubUsername` dùng để tìm người đang chiếm một username.

#### Chi tiết người dùng
- **Method:** GET
- **URL:** `/users/{id}`
- **Status:** `Complete`

**Input:** path `id` (int). No request body. Role `Admin`.
**Output:** `200` · user + `assignments` thật (nhóm, mốc, hội đồng).
**Notes:** Dùng để xác nhận phân công trước khi test lớp 2 `NFR-05`.

#### Cấp role
- **Method:** PUT
- **URL:** `/users/{id}/roles/{role}`
- **Status:** `Complete`

**Input:** path `id` (int), `role` (`Admin` | `ProgramManager` | `Lecturer` | `Student`). No request body. Role `Admin`.
**Output:** `200` · `UserRolesResponse`.
**Notes:** Lỗi riêng `409 PROGRAM_MANAGER_REQUIRES_LECTURER` (**đây là một nửa vòng lặp chết §1.7**), `409 ADMIN_NOT_ALLOWED_FOR_STUDENT`, `409 ROLE_NOT_GRANTABLE`. Bước trước: tạo dòng `Lecturers`.

#### Thu hồi role
- **Method:** DELETE
- **URL:** `/users/{id}/roles/{role}`
- **Status:** `Complete`

**Input:** path `id`, `role`. No request body. Role `Admin`.
**Output:** `204 No Content`.
**Notes:** Lỗi riêng `409 LAST_ACTIVE_ADMIN` — không thu hồi được Admin cuối cùng. Ca này phải test, vì nó là chốt an toàn duy nhất chống tự khoá hệ thống.

#### Vô hiệu hoá tài khoản
- **Method:** POST
- **URL:** `/users/{id}/deactivate`
- **Status:** `Complete`

**Input:** path `id`. No request body. Role `Admin`.
**Output:** `200` · `{ userId, isActive: false, revokedSessionCount, activeAssignments }`.
**Notes:** `revokedSessionCount` cho thấy phiên bị thu hồi ngay. `activeAssignments` **hiện luôn rỗng** (`FR-SCH-13` sẽ dùng). Sau đó mọi request của user đó trả `403 ACCOUNT_INACTIVE` trừ `/auth/logout`. Lỗi riêng `409 LAST_ACTIVE_ADMIN`.

#### Kích hoạt lại tài khoản
- **Method:** POST
- **URL:** `/users/{id}/activate`
- **Status:** `Complete`

**Input:** path `id`. No request body. Role `Admin`.
**Output:** `200` · `{ userId, isActive: true, revokedSessionCount: 0, activeAssignments: [] }`.
**Notes:** —

#### Gỡ GitHub username bị chiếm
- **Method:** POST
- **URL:** `/users/{id}/github-username/release`
- **Status:** `Complete`

**Input:** `{ "reason": "Sinh viên báo bị người khác khai trùng" }`. Role `Admin`.
**Output:** `200` · `{ userId, releasedGitHubUsername }`.
**Notes:** Lỗi riêng `409 GITHUB_USERNAME_NOT_SET`. `reason` bắt buộc, vào `AuditLogs` (`NFR-13`). **Chưa gửi thông báo cho sinh viên** (§2.2 #7).

#### Danh sách phiên bản thông báo
- **Method:** GET
- **URL:** `/privacy-notice/versions`
- **Status:** `Complete`

**Input:** No request body. Role `Admin`.
**Output:** `200` · mảng phiên bản, `meta.pagination = null`.
**Notes:** `[SkipPrivacyNoticeGate]`.

#### Chi tiết một phiên bản
- **Method:** GET
- **URL:** `/privacy-notice/versions/{version}`
- **Status:** `Complete`

**Input:** path `version` (int). No request body. Role `Admin`.
**Output:** `200` · phiên bản kèm nội dung đầy đủ.
**Notes:** —

#### Đăng phiên bản mới
- **Method:** POST
- **URL:** `/privacy-notice/versions`
- **Status:** `Complete`

**Input:** `{ "dataCollected": "...", "purposes": "...", "retention": "...", "llmDisclosure": "...", "contact": "...", "effectiveAt": "2026-12-20T00:00:00Z" }` (`effectiveAt` tuỳ chọn). Role `Admin`.
**Output:** `201` · phiên bản mới.
**Notes:** **Hành động không hồi lại được: `BR-38` buộc MỌI người dùng xác nhận lại.** Lỗi riêng `409 PRIVACY_NOTICE_PENDING_EXISTS`. Test xong là cả hệ thống bị chặn → **để ca này cuối cùng**, hoặc test trên DB riêng.

#### Thu hồi phiên bản chờ hiệu lực
- **Method:** POST
- **URL:** `/privacy-notice/versions/{version}/withdraw`
- **Status:** `Complete`

**Input:** path `version` (int). No request body. Role `Admin`.
**Output:** `204 No Content`.
**Notes:** Lỗi riêng `409 PRIVACY_NOTICE_ALREADY_EFFECTIVE` — đã hiệu lực thì **không** thu hồi được. Đây là đường lùi của ca trên, nhưng chỉ dùng được **trước** `effectiveAt`.

#### Danh sách bản xác nhận
- **Method:** GET
- **URL:** `/privacy-notice/acknowledgements?version=&acknowledged=&role=&q=&page=1&pageSize=20`
- **Status:** `Complete`

**Input:** query như trên. Role `Admin`.
**Output:** `200` · mảng + `meta.pagination`.
**Notes:** Dùng để kiểm `BR-38` sau khi đăng phiên bản mới.

#### Danh sách system setting
- **Method:** GET
- **URL:** `/settings`
- **Status:** `Complete`

**Input:** No request body. Role `Admin`.
**Output:** `200` · mảng `{ key, value, valueType, description, isRequired, isStored, updatedByUserId, updatedAt }`, `meta.pagination = null`.
**Notes:** `isStored = false` nghĩa là **đang dùng giá trị mặc định trong code**, chưa có dòng trong DB. Chỉ có `ai.enabled` được seed.

#### Chi tiết một setting
- **Method:** GET
- **URL:** `/settings/{key}`
- **Status:** `Complete`

**Input:** path `key` (string, ví dụ `ai.enabled`). No request body. Role `Admin`.
**Output:** `200` · `SystemSettingDto`.
**Notes:** Lỗi riêng `404 SETTING_NOT_FOUND` — **`SystemSettingCatalog` là danh mục ĐÓNG**, khoá không có trong danh mục luôn `404`.

#### Đổi giá trị setting
- **Method:** PUT
- **URL:** `/settings/{key}`
- **Status:** `Complete`

**Input:** `{ "value": "false" }` (`value` null = về mặc định, nếu `isRequired = false`). Role `Admin`.
**Output:** `200` · `SystemSettingDto` sau khi đổi.
**Notes:** Lỗi riêng `404 SETTING_NOT_FOUND`, `400 SETTING_VALUE_INVALID` (không khớp `valueType`). **Không có đường tạo khoá mới qua API** — đúng thiết kế (`NFR-21`).

#### Audit log
- **Method:** GET
- **URL:** `/audit-logs?fromAt=&toAt=&userId=&entityType=&entityId=&action=&page=1&pageSize=20`
- **Status:** `Complete`

**Input:** query như trên. Role `Admin`.
**Output:** `200` · mảng `{ id, createdAt, action, entityType, entityId, user, ipAddress, oldValues, newValues }` + `meta.pagination`. `user = null` nghĩa là hệ thống (background job).
**Notes:** **Cửa sổ tối đa 31 ngày** → `VALIDATION_FAILED` nếu `toAt - fromAt` vượt. Đây là cách kiểm `NFR-13`: mọi thay đổi dữ liệu phải có dòng ở đây. `oldValues` null ở `Create`, `newValues` null ở `Delete`.

#### Chi tiết đợt import
- **Method:** GET
- **URL:** `/import-batches/{id}`
- **Status:** `Complete`

**Input:** path `id` (int). No request body. Role `Admin` | `ProgramManager`.
**Output:** `200` · `{ id, status, totalRows, successRows, errorRows, rowErrors: [{ rowNumber, column, code, message }], ... }`.
**Notes:** **Endpoint poll của cả hai import ở ACD.** Mã lỗi dòng: `MISSING_VALUE`, `INVALID_VALUE`, `IDENTITY_MISMATCH`, `LECTURER_NOT_IMPORTED`, `STUDENT_IN_ANOTHER_TEAM`, `TEAM_COMPOSITION_INVALID`, `DUPLICATE_IN_FILE`.

#### Tạo báo cáo phân quyền
- **Method:** POST
- **URL:** `/reports/permission`
- **Status:** `Complete`

**Input:** `{ "termId": 1, "roundId": null, "teamId": null, "role": null, "format": "Xlsx" }` (`Xlsx` | `Csv`). Role `Admin`.
**Output:** `202` · `{ id, status: "Queued", ... }`.
**Notes:** Poll bằng `GET /reports/permission/{id}`. Chạy trên `BackgroundJobQueue` (in-process) — **không** phải một trong 5 job định kỳ.

#### Danh sách báo cáo phân quyền
- **Method:** GET
- **URL:** `/reports/permission?page=1&pageSize=20`
- **Status:** `Complete`

**Input:** query `page`, `pageSize`. Role `Admin`.
**Output:** `200` · mảng `GeneratedReportDto` + `meta.pagination`.
**Notes:** —

#### Xung đột phân quyền
- **Method:** GET
- **URL:** `/reports/permission/conflicts`
- **Status:** `Complete`

**Input:** No request body. Role `Admin` | `ProgramManager`.
**Output:** `200` · mảng xung đột, loại: `SupervisorOnOwnCouncil`, `CouncilRoleCountMismatch`, `TeamLeaderCountInvalid`, `InactiveUserWithAssignment`.
**Notes:** Chạy **đồng bộ**, không cần job. Gọi sau khi xếp lịch để kiểm `H6` (GVHD không ngồi hội đồng nhóm mình).

#### Trạng thái báo cáo phân quyền
- **Method:** GET
- **URL:** `/reports/permission/{id}`
- **Status:** `Complete`

**Input:** path `id` (int). No request body. Role `Admin`.
**Output:** `200` · `{ id, status: "Queued"|"Running"|"Succeeded"|"Failed", ... }`.
**Notes:** Poll tới `Succeeded` rồi tải file.

#### Tải file báo cáo phân quyền
- **Method:** GET
- **URL:** `/reports/permission/{id}/file`
- **Status:** `Complete`

**Input:** path `id` (int). No request body. Role `Admin`.
**Output:** `200` · **file thật** (`.xlsx` hoặc `.csv`), **không có envelope**.
**Notes:** Lỗi riêng `409 REPORT_NOT_READY`, `409 REPORT_FAILED`. Swagger hiển thị link tải.

#### Tra cứu người theo tên/email
- **Method:** GET
- **URL:** `/people-lookup?q={string}&kind={Student|Lecturer}`
- **Status:** `Complete`

**Input:** query `q` (bắt buộc), `kind`. Role `ProgramManager`.
**Output:** `200` · mảng `{ id, fullName, email, code }` — **tối đa 10 dòng, không phân trang**.
**Notes:** Cách lấy `studentId` / `lecturerId` để điền vào `POST /terms/{id}/teams` và `POST /rounds/{id}/councils`.

---

### 4.3 ACD — Thiết lập học vụ (31 action)

#### Danh sách kỳ học
- **Method:** GET · **URL:** `/terms` · **Status:** `Complete`

**Input:** No request body. Cần token (`any`).
**Output:** `200` · mảng `{ id, code, name, startDate, endDate, baselineDeadline, status, ... }`, `meta.pagination = null`.
**Notes:** Endpoint đọc đầu tiên của ACD. Chạy trước mọi thứ để lấy `termId`.

#### Chi tiết kỳ học
- **Method:** GET · **URL:** `/terms/{id}` · **Status:** `Complete`

**Input:** path `id` (int). No request body. Cần token (`any`).
**Output:** `200` · `TermDto`.
**Notes:** —

#### Tạo kỳ học
- **Method:** POST · **URL:** `/terms` · **Status:** `Complete`

**Input:** `{ "code": "FA26", "name": "Fall 2026", "startDate": "2026-09-08", "endDate": "2026-12-27", "baselineDeadline": "2026-10-05T17:00:00Z", "status": null }`. Role `ProgramManager`.
**Output:** `201` · `TermDto`.
**Notes:** Lỗi riêng `409 TERM_CODE_TAKEN`, `400 BASELINE_DEADLINE_OUTSIDE_TERM`. **`startDate`/`endDate` là `date` (`yyyy-MM-dd`), `baselineDeadline` là `datetime`** — lẫn hai kiểu là lỗi hay gặp nhất ở đây. **Đây là nửa còn lại của vòng lặp chết §1.7**: cần role `ProgramManager` trước.

#### Sửa kỳ học
- **Method:** PATCH · **URL:** `/terms/{id}` · **Status:** `Complete`

**Input:** `{ "name": "Fall 2026 (điều chỉnh)", "baselineDeadline": null, "clearBaselineDeadline": false }`. Role `ProgramManager`.
**Output:** `200` · `TermDto`.
**Notes:** **`null` nghĩa là "không đổi"**, nên muốn xoá `baselineDeadline` phải gửi `clearBaselineDeadline: true`. Đây là quy ước dùng lại ở nhiều PATCH khác (`clearBuilding`, `clearFeature`, `clearPresenter`, `clearRoom`, `clearMeetingUrl`).

#### Xoá kỳ học
- **Method:** DELETE · **URL:** `/terms/{id}` · **Status:** `Complete`

**Input:** path `id`. No request body. Role `ProgramManager`.
**Output:** `204 No Content`.
**Notes:** Lỗi riêng `409 TERM_HAS_TEAMS` — kỳ đã có nhóm thì không xoá được.

#### Thành phần điểm OGA của kỳ
- **Method:** GET · **URL:** `/terms/{id}/oga-components` · **Status:** `Complete`

**Input:** path `id`. No request body. Cần token (`any`).
**Output:** `200` · `{ termId, components: [{ id, code, name, weightPercent, ... }], totalWeightPercent, isEditable }`.
**Notes:** Cần cho `PUT /teams/{id}/oga-scores` của OBS. **Không được seed** → rỗng tới khi PM khai.

#### Khai thành phần điểm OGA
- **Method:** PUT · **URL:** `/terms/{id}/oga-components` · **Status:** `Complete`

**Input:** `{ "components": [{ "code": "PT1", "name": "Progress Test 1", "weightPercent": 30 }, ...] }`. Role `ProgramManager`.
**Output:** `200` · set sau khi ghi.
**Notes:** Lỗi riêng `400 OGA_WEIGHT_SUM_INVALID` (**tổng phải = 100**), `409 OGA_COMPONENTS_LOCKED` (đã có điểm nhập thì khoá). Phải làm **trước** khi GVHD nhập OGA.

#### Import giảng viên
- **Method:** POST · **URL:** `/terms/{id}/imports/lecturers` · **Status:** `Complete`

**Input:** `multipart/form-data`, field `file` — cột **bắt buộc**: `email`, `lecturerCode`, `fullName`; tuỳ chọn: `department`. Role `Admin` | `ProgramManager`.
**Output:** `202` · `{ id, status: "Processing", ... }`.
**Notes:** Poll `GET /import-batches/{id}`. **Đây là đường DUY NHẤT tạo hồ sơ `Lecturers`** → và nó cần một kỳ đã tồn tại, nên là một nửa của vòng lặp chết §1.7. **Tài khoản sinh ra KHÔNG có mật khẩu.** Mẫu file: `docs/plans/postman/fixtures/`.

#### Import nhóm và sinh viên
- **Method:** POST · **URL:** `/terms/{id}/imports/teams` · **Status:** `Complete`

**Input:** `multipart/form-data`, field `file` — cột **bắt buộc**: `projectCode`, `nameEn`, `studentEmail`, `studentCode`, `studentFullName`, `isLeader`; tuỳ chọn: `nameVi`, `description`, `major`, `cohort`, `supervisorEmail`, `secondSupervisorEmail`. Role `ProgramManager`.
**Output:** `202` · `ImportBatchDto`.
**Notes:** `isLeader` nhận `true/1/yes/y/x/có/co/leader`. Lỗi dòng `LECTURER_NOT_IMPORTED` → **phải import giảng viên TRƯỚC**. `STUDENT_IN_ANOTHER_TEAM`, `TEAM_COMPOSITION_INVALID` (phải đúng 1 leader).

#### Danh sách đợt import của kỳ
- **Method:** GET · **URL:** `/terms/{id}/imports` · **Status:** `Complete`

**Input:** path `id`. No request body. Role `Admin` | `ProgramManager`.
**Output:** `200` · mảng `ImportBatchDto`.
**Notes:** —

#### Danh sách nhóm của kỳ
- **Method:** GET · **URL:** `/terms/{id}/teams` · **Status:** `Complete`

**Input:** path `id`. No request body. Role `ProgramManager`.
**Output:** `200` · mảng `{ id, projectCode, nameEn, nameVi, memberCount, supervisorNames, ... }`.
**Notes:** **Nguồn lấy `teamId`** cho REG, SCH, EVD, OBS, ANL.

#### Tạo nhóm bằng tay
- **Method:** POST · **URL:** `/terms/{id}/teams` · **Status:** `Complete`

**Input:** `{ "projectCode": "FA26SE121", "nameEn": "TriAssess", "nameVi": null, "description": null, "members": [{ "studentId": 5, "isLeader": true }], "supervisors": [{ "lecturerId": 2, "isPrimary": true }] }`. Role `ProgramManager`.
**Output:** `201` · `TeamDetailDto`.
**Notes:** Lỗi riêng `409 TEAM_PROJECT_CODE_TAKEN`, `400 TEAM_LEADER_REQUIRED` (đúng 1 leader), `400 TEAM_TOO_MANY_SUPERVISORS`, `400 TEAM_PRIMARY_SUPERVISOR_REQUIRED`, `409 STUDENT_ALREADY_IN_TEAM`. `studentId`/`lecturerId` lấy từ `GET /people-lookup`. **Nhanh hơn import khi test tay.**

#### Chi tiết nhóm
- **Method:** GET · **URL:** `/teams/{id}` · **Status:** `Complete`

**Input:** path `id`. No request body. Cần token (`any`).
**Output:** `200` · `{ id, projectCode, nameEn, nameVi, description, members: [...], supervisors: [...], ... }`.
**Notes:** `TeamIdentifierVisibility` quyết định sinh viên nhóm khác thấy gì.

#### Sửa nhóm (PM)
- **Method:** PATCH · **URL:** `/teams/{id}` · **Status:** `Complete`

**Input:** `{ "nameEn": "...", "nameVi": "...", "description": "...", "members": [...], "supervisors": [...] }`. Role `ProgramManager`.
**Output:** `200` · `TeamDetailDto`.
**Notes:** Lỗi riêng `409 TEAM_COMPOSITION_LOCKED` — sau khi nhóm có minh chứng/quyết định thì khoá thành phần.

#### Sửa mô tả nhóm (leader)
- **Method:** PATCH · **URL:** `/teams/{id}/description` · **Status:** `Complete`

**Input:** `{ "description": "Hệ thống đánh giá đồ án..." }`. Role `Student` **+ phải là leader của chính nhóm này**.
**Output:** `200` · `TeamDetailDto`.
**Notes:** ★ **Endpoint MẪU của phân quyền hai lớp (`NFR-05`)** — role sai → `403 FORBIDDEN_ROLE`; đúng role nhưng không phải leader nhóm đó → `403 FORBIDDEN_ASSIGNMENT`. **Phải test cả hai ca riêng** (`BR-05`).

#### Danh sách mốc của kỳ
- **Method:** GET · **URL:** `/terms/{id}/rounds` · **Status:** `Complete`

**Input:** path `id`. No request body. Cần token (`any`).
**Output:** `200` · mảng `{ id, milestoneType, name, sequence, status, outcomeMode, framework, requiredArtifactTypes, councilRoles, ... }`, **không phân trang** (trần tự nhiên).
**Notes:** **Nguồn lấy `roundId`.**

#### Tạo mốc
- **Method:** POST · **URL:** `/terms/{id}/rounds` · **Status:** `Blocked`

**Input:** `{ "milestoneType": "ScopeReview", "name": "Review 1", "sequence": 1, "outcomeMode": "None", "frameworkId": 1, "sourceRoundId": null, "slotRegistrationDeadline": "2026-10-20T17:00:00Z", "finalizeCutoffHours": 24, "requiredTeamSlots": 3, "teamsPerCouncilSlot": 3, "maxSessionsPerLecturer": 6, "reviewerPolicy": "KeepAtLeastOne", "decisionPublishHours": 48, "requiredArtifactTypes": ["Report1", "Slide"] }`. Role `ProgramManager`.
**Output:** `201` · `RoundDto`, `status = "Draft"`.
**Notes:** `milestoneType` ∈ `ScopeReview` · `DesignReview` · `EligibilityCommittee` · `DefenseCommittee` · `SecondDefense`. `outcomeMode` ∈ `None` · `ClaimCeiling` · `ScoreMatrix`.
★ **Blocked vì `B1`:** `409 FRAMEWORK_NOT_PUBLISHED` khi `frameworkId` còn `Draft` (cả 3 framework seed đều `Draft`). Thêm `409 FRAMEWORK_MILESTONE_TYPE_MISMATCH`, `409 ROUND_SEQUENCE_TAKEN`, `409 SOURCE_ROUND_REQUIRED` / `SOURCE_ROUND_NOT_IN_SAME_TERM` / `SOURCE_ROUND_NOT_BINDING` (mốc `SecondDefense`), `FRAMEWORK_NOT_ALLOWED_FOR_SECOND_DEFENSE`. **Publish framework trước.**

#### Xoá nhiều mốc
- **Method:** POST · **URL:** `/terms/{id}/rounds/delete` · **Status:** `Complete`

**Input:** `{ "roundIds": [3, 4] }`. Role `ProgramManager`.
**Output:** `204 No Content`.
**Notes:** Dùng `POST` chứ không `DELETE` vì có body. Lỗi riêng `409 ROUND_DELETE_BLOCKED` (mốc đã có lịch/minh chứng/quyết định). ⚠ **Đây là action làm tài liệu lệch**: `CLAUDE.md` và `docs/api/README.md` đếm 217, code có 218.

#### Xem trước clone mốc
- **Method:** GET · **URL:** `/terms/{id}/rounds/clone-preview?sourceTermId=&frameworkStrategy=` · **Status:** `Complete`

**Input:** query `sourceTermId` (int), `frameworkStrategy` (`KeepVersion` | `LatestPublished`). Role `ProgramManager`.
**Output:** `200` · `{ sourceTermId, targetTermId, frameworkStrategy, canClone, blockers: [...], rounds: [...] }`.
**Notes:** Gọi trước `clone` để biết vì sao không clone được. Lỗi riêng `409 TARGET_TERM_HAS_ROUNDS`, `409 SOURCE_TERM_HAS_NO_ROUNDS`, `409 FRAMEWORK_NO_PUBLISHED_VERSION`.

#### Clone mốc từ kỳ khác
- **Method:** POST · **URL:** `/terms/{id}/rounds/clone` · **Status:** `Complete`

**Input:** `{ "sourceTermId": 1, "frameworkStrategy": "LatestPublished" }`. Role `ProgramManager`.
**Output:** `200` · `{ id, sourceTermId, targetTermId, frameworkStrategy, clonedAt, createdRounds: [...] }`.
**Notes:** Cùng bộ lỗi với preview. **Cách nhanh nhất dựng cả chuỗi mốc** nếu đã có một kỳ mẫu.

#### Chi tiết mốc
- **Method:** GET · **URL:** `/rounds/{id}` · **Status:** `Complete`

**Input:** path `id`. No request body. Cần token (`any`).
**Output:** `200` · `RoundDto`.
**Notes:** —

#### Sửa mốc
- **Method:** PATCH · **URL:** `/rounds/{id}` · **Status:** `Complete`

**Input:** các field tuỳ chọn của `CreateRoundRequest`. Role `ProgramManager`.
**Output:** `200` · `RoundDto`.
**Notes:** Lỗi riêng `409 ROUND_NOT_CONFIGURABLE` — chỉ sửa được khi còn `Draft`/`SlotRegistration`; `409 ROUND_CLOSED`.

#### Khai thành phần hội đồng của mốc
- **Method:** PUT · **URL:** `/rounds/{id}/council-roles` · **Status:** `Complete`

*(Không có action GET riêng — đọc qua `RoundDto.councilRoles` của `GET /rounds/{id}`.)*

**Input:** `{ "roles": [{ "councilRole": "Chair", "memberCount": 1 }, { "councilRole": "Reviewer", "memberCount": 2 }, { "councilRole": "Secretary", "memberCount": 1 }] }`. Role `ProgramManager`.
**Output:** `200` · `RoundDto` (không phải một DTO riêng).
**Notes:** `councilRole` ∈ `Chair` · `Reviewer` · `Secretary`. Ràng buộc `H9` của xếp lịch đọc bảng này. **Mốc mới không tự có vai nào** — phải khai trước khi tạo hội đồng (Report 3 §5.4 #1).

#### Tag tài liệu bắt buộc của mốc — đọc
- **Method:** GET · **URL:** `/rounds/{id}/required-artifact-types` · **Status:** `Complete`

**Input:** path `id`. No request body. Cần token (`any`).
**Output:** `200` · mảng `{ code, name, sortOrder, isActive }`.
**Notes:** **Mốc mới KHÔNG tự có tag nào** (Report 3 §5.4 #6) → `MissingRequiredTags` rỗng, finalize không cảnh báo gì. Khai trước khi test WF-01 bước 2.

#### Tag tài liệu bắt buộc — ghi
- **Method:** PUT · **URL:** `/rounds/{id}/required-artifact-types` · **Status:** `Complete`

**Input:** `{ "artifactTypeCodes": ["Report1", "Slide", "SourcePackage"] }` — mảng rỗng là hợp lệ (mốc không bắt buộc tài liệu nào). Role `ProgramManager`.
**Output:** `200` · `RoundDto`.
**Notes:** Lỗi riêng `409 ARTIFACT_TYPE_INACTIVE`. Chỉ nhận code trong `GET /artifact-types`.

#### Preflight chuyển trạng thái mốc
- **Method:** GET · **URL:** `/rounds/{id}/transitions/preflight` · **Status:** `Complete`

**Input:** path `id`. No request body. Role `ProgramManager`.
**Output:** `200` · `{ roundId, currentStatus, isReadOnly, targets: [{ to, isRollback, canTransition, checks: [{ key, description, status, detail }] }] }`.
**Notes:** `status` của từng check có **BỐN** giá trị: `Passed` · `Failed` (chặn) · **`Warning`** (chưa đạt nhưng **không** chặn) · `Deferred` (hiện **không mục nào** dùng). ★ **Gọi endpoint này trước mọi `POST /transitions`** — nó nói chính xác thiếu gì. Mục `schedule.published` gọi **cùng bộ luật** `SchedulePublishReadiness` mà `FR-SCH-10` dùng.

#### Chuyển trạng thái mốc
- **Method:** POST · **URL:** `/rounds/{id}/transitions` · **Status:** `Complete`

**Input:** `{ "to": "SlotRegistration", "reason": null }`. Role `ProgramManager`.
**Output:** `200` · `{ roundId, from, to, transitionedAt, deferredChecks: [...] }`.
**Notes:** Vòng đời: `Draft` → `SlotRegistration` → `Scheduling` → `Submission` → `Reviewing` → `Closed`. `reason` **bắt buộc** khi lùi về `Draft`. Lỗi riêng `409 TRANSITION_NOT_ALLOWED`, `409 TRANSITION_PRECONDITIONS_NOT_MET`, `409 ROUND_CLOSED`. ★ **Đây là chuỗi điều kiện mở cửa cho SCH rồi EVD** — không đi qua nó thì không có `Submissions`.

#### Tiến độ mốc
- **Method:** GET · **URL:** `/rounds/{id}/progress` · **Status:** `Complete`

**Input:** path `id`. No request body. Role `ProgramManager`.
**Output:** `200` · tiến độ theo nhóm: đã nộp, đã niêm phong, đã chấm, đã có quyết định.
**Notes:** `FR-RPT-01`. Màn hình theo dõi của PM; đọc dữ liệu thật của EVD/OBS/TRI nên **rỗng cho tới khi các module đó có dữ liệu**.

#### Danh sách tag tài liệu
- **Method:** GET · **URL:** `/artifact-types` · **Status:** `Complete`

**Input:** No request body. Cần token (`any`).
**Output:** `200` · **13 tag đã seed**: `Slide`, `Report1`…`Report6`, `TestReport`, `ProjectTracking`, `DemoScript`, `Diagrams`, `SourcePackage`, `DemoVideo`.
**Notes:** Dữ liệu seed sẵn → test được ngay sau khi dựng DB.

#### Thêm tag tài liệu
- **Method:** POST · **URL:** `/artifact-types` · **Status:** `Complete`

**Input:** `{ "code": "PeerReview", "name": "Phiếu đánh giá chéo", "sortOrder": 20 }`. Role `Admin`.
**Output:** `201` · `ArtifactTypeDto`.
**Notes:** Lỗi riêng `409 ARTIFACT_TYPE_CODE_TAKEN`.

#### Sửa tag tài liệu
- **Method:** PATCH · **URL:** `/artifact-types/{code}` · **Status:** `Complete`

**Input:** path `code` (string); body các field tuỳ chọn gồm `isActive`. Role `Admin`.
**Output:** `200` · `ArtifactTypeDto`.
**Notes:** Đặt `isActive = false` để ngưng dùng — upload với tag đó trả `409 ARTIFACT_TYPE_INACTIVE_FOR_UPLOAD`. **Không có DELETE** (tag đã dùng ở minh chứng cũ).

---

### 4.4 REG — Phạm vi và truy vết (20 action)

> **Chuỗi bắt buộc của module này:** nạp phiếu v1 → nhóm sửa và submit → GVHD approve → GVHD
> baseline → nhóm khai use case → GVHD confirm → nhóm khai demo workflow → GVHD freeze.
> Bỏ một bước là mọi bước sau trả `409`.

#### Nạp phiếu đăng ký bản đầu
- **Method:** POST · **URL:** `/teams/{id}/registration-versions/v1` · **Status:** `Complete`

**Input:** `multipart/form-data` — field `file` (phiếu đăng ký), và **mảng lồng theo cú pháp form của ASP.NET**: `features[0].code`, `features[0].title`, `features[0].actorName`, `features[0].priority` (`Must`|`Should`|`Nice`), `features[0].isOutOfScope`. Role `ProgramManager` | `Lecturer`.
**Output:** `201` · `RegistrationVersionDto`.
**Notes:** Lỗi riêng `409 REGISTRATION_INITIAL_VERSION_EXISTS`, `400 REGISTRATION_FILE_REQUIRED`. ★ **Bản v1 là IMMUTABLE** (`409 REGISTRATION_INITIAL_VERSION_IMMUTABLE` nếu `PATCH`). Trên Swagger phần mảng lồng khó điền — dùng Postman/ApiDog cho endpoint này.

#### Danh sách phiên bản phiếu
- **Method:** GET · **URL:** `/teams/{id}/registration-versions` · **Status:** `Complete`

**Input:** path `id`. No request body. Cần token (`any`) + phân công (nhóm mình / GVHD / phản biện / PM).
**Output:** `200` · mảng phiên bản, không phân trang.
**Notes:** `403 FORBIDDEN_ASSIGNMENT` nếu không thuộc nhóm đó.

#### Tạo phiên bản phiếu mới
- **Method:** POST · **URL:** `/teams/{id}/registration-versions` · **Status:** `Complete`

**Input:** No request body (hoặc body rỗng). Role `Student` + leader.
**Output:** `201` · phiên bản `Draft` mới.
**Notes:** Lỗi riêng `409 REGISTRATION_INITIAL_VERSION_MISSING` (chưa có v1), `409 REGISTRATION_VERSION_PENDING` (còn một bản đang chờ GVHD).

#### Chi tiết một phiên bản phiếu
- **Method:** GET · **URL:** `/registration-versions/{id}` · **Status:** `Complete`

**Input:** path `id` (int). No request body. Cần token (`any`) + phân công (nhóm mình / GVHD / phản biện / PM).
**Output:** `200` · `RegistrationVersionDto` kèm `features[]` và `changes[]`.
**Notes:** `403 FORBIDDEN_ASSIGNMENT` nếu không thuộc nhóm đó. Đọc trước khi `PATCH` để biết phiên bản còn `Draft` không.

#### Sửa phiên bản phiếu
- **Method:** PATCH · **URL:** `/registration-versions/{id}` · **Status:** `Complete`

**Input:** `{ "features": [{ "code": "F-01", "title": "...", "actorName": "Student", "priority": "Must", "isOutOfScope": false }], "changes": [{ "changeType": "Modified", "description": "...", "reasonActionItemId": null, "reference": null }] }`. Role `Student` + leader.
**Output:** `200` · `RegistrationVersionDto`.
**Notes:** `changeType` ∈ `Added` · `Modified` · `Deleted`. Lỗi riêng `409 REGISTRATION_VERSION_NOT_DRAFT`, `400 REGISTRATION_CHANGE_REASON_REQUIRED` / `REGISTRATION_CHANGE_REASON_NOT_FOUND` (`reasonActionItemId` phải trỏ action item thật), `409 REGISTRATION_INITIAL_VERSION_IMMUTABLE`.

#### Gửi phiếu cho GVHD
- **Method:** POST · **URL:** `/registration-versions/{id}/submit` · **Status:** `Complete`

**Input:** `multipart/form-data`, field `file` (phiếu đã cập nhật). Role `Student` + leader.
**Output:** `200` · phiên bản ở `Submitted`.
**Notes:** Lỗi riêng `409 REGISTRATION_VERSION_NOT_DRAFT`, `400 REGISTRATION_FILE_REQUIRED`.

#### GVHD duyệt phiếu
- **Method:** POST · **URL:** `/registration-versions/{id}/approve` · **Status:** `Complete`

**Input:** No request body. Role `Lecturer` + **supervisor của nhóm** (`EnsureTeamSupervisorAsync`).
**Output:** `200` · phiên bản ở `Approved`.
**Notes:** Lỗi riêng `409 REGISTRATION_VERSION_NOT_SUBMITTED`. **Test cả ca GVHD nhóm khác → `403 FORBIDDEN_ASSIGNMENT`.**

#### GVHD trả lại phiếu
- **Method:** POST · **URL:** `/registration-versions/{id}/return` · **Status:** `Complete`

**Input:** `{ "comment": "Thiếu actor của F-03" }`. Role `Lecturer` + supervisor.
**Output:** `200` · phiên bản về `Draft`.
**Notes:** Lỗi riêng `400 REGISTRATION_RETURN_COMMENT_REQUIRED` — `comment` **bắt buộc**.

#### GVHD chốt baseline
- **Method:** POST · **URL:** `/registration-versions/{id}/baseline` · **Status:** `Complete`

**Input:** No request body. Role `Lecturer` + supervisor.
**Output:** `200` · phiên bản là baseline.
**Notes:** Lỗi riêng `409 REGISTRATION_VERSION_NOT_APPROVED`, `409 REGISTRATION_BASELINE_EXISTS`, `409 BASELINE_DEADLINE_NOT_SET` (**`Terms.BaselineDeadline` phải có** — khai ở `POST /terms`), `409 BASELINE_DEADLINE_PASSED`. ★ **Không có baseline thì mọi use case bị `409 USE_CASE_FEATURE_NOT_IN_BASELINE`.**

#### Danh sách use case
- **Method:** GET · **URL:** `/teams/{id}/use-cases` · **Status:** `Complete`

**Input:** path `id`. No request body. Cần token + phân công.
**Output:** `200` · mảng `{ id, code, name, featureId, registeredInReport3, transactionCount, teamStatus, ... }`.
**Notes:** `teamStatus` nuôi check key `usecase.completion_rate`.

#### Thêm use case
- **Method:** POST · **URL:** `/teams/{id}/use-cases` · **Status:** `Complete`

**Input:** `{ "code": "UC-01", "name": "Đăng nhập", "featureId": 3, "registeredInReport3": true, "transactionCount": 1, "teamStatus": null, "changeNote": null }`. Role `Student` + leader.
**Output:** `201` · `UseCaseDto`.
**Notes:** Lỗi riêng `409 USE_CASE_CODE_TAKEN`, `409 USE_CASE_FEATURE_NOT_IN_BASELINE`, `409 USE_CASES_LOCKED`, `400 USE_CASE_CHANGE_NOTE_REQUIRED`. `USE_CASES_LOCKED` do EVD mở — niêm phong khoá use case.

#### Sửa use case
- **Method:** PATCH · **URL:** `/use-cases/{id}` · **Status:** `Complete`

**Input:** các field của `CreateUseCaseRequest` + `clearFeature` (bool). Role `Student` + leader.
**Output:** `200` · `UseCaseDto`.
**Notes:** Cùng bộ lỗi với POST. `changeNote` bắt buộc sau khi GVHD đã confirm.

#### GVHD xác nhận use case
- **Method:** POST · **URL:** `/teams/{id}/use-cases/confirm` · **Status:** `Complete`

**Input:** `{ "useCaseIds": [] }` — **mảng rỗng = xác nhận tất cả**. Role `Lecturer` + supervisor.
**Output:** `200` · mảng use case sau khi xác nhận.
**Notes:** Nuôi check key `registration.version_reviewed`.

#### Danh sách demo workflow
- **Method:** GET · **URL:** `/teams/{id}/demo-workflows` · **Status:** `Complete`

**Input:** path `id`. No request body. Cần token + phân công.
**Output:** `200` · mảng `{ id, code, title, actors, preconditions, expectedResult, hasExceptionBranch, durationMinutes, presenterStudentId, sortOrder, useCaseIds, ... }`.
**Notes:** ⚠ **Đây là "demo workflow" của NHÓM SINH VIÊN trong hệ thống — KHÁC hẳn 3 Demo Workflow WF-01/02/03 của tài liệu nghiệp vụ.** Đừng lẫn hai thứ.

#### Thêm demo workflow
- **Method:** POST · **URL:** `/teams/{id}/demo-workflows` · **Status:** `Complete`

**Input:** `{ "code": "W-01", "title": "Nộp minh chứng", "actors": "Leader", "preconditions": "...", "expectedResult": "...", "hasExceptionBranch": true, "durationMinutes": 4, "presenterStudentId": 5, "sortOrder": 1, "useCaseIds": [1, 2] }`. Role `Student` + leader.
**Output:** `201` · `DemoWorkflowDto`.
**Notes:** Lỗi riêng `409 DEMO_WORKFLOW_CODE_TAKEN`, `409 DEMO_WORKFLOW_LIMIT_REACHED` (**`BR-26`: 4–7 workflow**), `409 DEMO_WORKFLOW_USE_CASE_NOT_IN_TEAM`, `409 DEMO_WORKFLOWS_FROZEN`.

#### Sửa demo workflow
- **Method:** PATCH · **URL:** `/demo-workflows/{id}` · **Status:** `Complete`

**Input:** các field trên + `clearPresenter` (bool) + `changeNote`. Role `Student` | `Lecturer`.
**Output:** `200` · `DemoWorkflowDto`.
**Notes:** Lỗi riêng `400 DEMO_WORKFLOW_CHANGE_NOTE_REQUIRED` — `changeNote` **bắt buộc sau khi đã freeze**. ★ Đây là **nhánh phản biện của `FR-REG-09`**: `Lecturer` sửa được nếu là supervisor **hoặc phản biện** của nhóm (`IsTeamReviewerAsync` — hỏi theo **nhóm**, không theo lượt).

#### Xoá demo workflow
- **Method:** DELETE · **URL:** `/demo-workflows/{id}` · **Status:** `Complete`

**Input:** path `id`. No request body. Role `Student` + leader.
**Output:** `204 No Content`.
**Notes:** `409 DEMO_WORKFLOWS_FROZEN` sau khi đã đóng băng.

#### Đóng băng danh sách demo workflow
- **Method:** POST · **URL:** `/teams/{id}/demo-workflows/freeze` · **Status:** `Complete`

**Input:** No request body. Role `Lecturer` + supervisor.
**Output:** `200` · mảng workflow đã đóng băng.
**Notes:** Lỗi riêng `409 DEMO_WORKFLOWS_ALREADY_FROZEN`, `409 DEMO_WORKFLOWS_NOT_READY_TO_FREEZE` (chưa đủ 4). ★ **`BR-26`: công bố quyết định Review 2 cũng tự đóng băng** (`FR-TRI-09`) → sau WF-03 endpoint này trả `ALREADY_FROZEN`.

#### Ma trận truy vết
- **Method:** GET · **URL:** `/teams/{id}/traceability-matrix` · **Status:** `Complete`

**Input:** path `id`. No request body. Cần token + phân công.
**Output:** `200` · ma trận feature × use case × demo workflow.
**Notes:** Đọc tổng hợp, không ghi gì.

#### Xuất ma trận truy vết
- **Method:** GET · **URL:** `/teams/{id}/traceability-matrix/export` · **Status:** `Complete`

**Input:** path `id`. No request body. Cần token + phân công.
**Output:** `200` · **file thật**, không có envelope.
**Notes:** Chạy đồng bộ, không qua job.

---

### 4.5 FWK — Khung đánh giá (18 action)

> ★ **Module này là `Blocked` cho test đầu-cuối.** 3 framework seed đứng `Draft`, `SE-DEFENSE-1.2`
> không được seed. **Publish ít nhất một framework trước khi làm bất cứ gì khác.**
> `FrameworkEditGuard` là cửa duy nhất của 8 command ghi — framework `Published`/`Archived` là
> **chỉ đọc** (`BR-21`), **không có đường lùi**.

#### Danh sách framework
- **Method:** GET · **URL:** `/frameworks?q=&milestoneType=&status=&page=1&pageSize=20&sort=` · **Status:** `Complete`

**Input:** query như trên. Role `ProgramManager`.
**Output:** `200` · mảng `{ id, code, version, milestoneType, name, status, supersedesFrameworkId, claimCount, scoreComponentCount, usedByRoundCount, publishedAt, isEditable, createdAt }` + `meta.pagination`.
**Notes:** **Việc đầu tiên của mọi phiên test**: `?status=Draft` để thấy 3 framework seed.

#### Chi tiết framework
- **Method:** GET · **URL:** `/frameworks/{id}` · **Status:** `Complete`

**Input:** path `id`. No request body. Role `ProgramManager` | `Lecturer`.
**Output:** `200` · `FrameworkDto` — gồm `passScoreThreshold`, `isEditable`, `allowsClaimCeilings`, `allowsScoreComponents`, `claims[]`, `scoreComponents[]`, `usedByRoundCount`.
**Notes:** `allowsClaimCeilings` / `allowsScoreComponents` phụ thuộc `milestoneType` — quyết định dùng `ceilingOn*` hay `score-components`.

#### Tạo framework
- **Method:** POST · **URL:** `/frameworks` · **Status:** `Complete`

**Input:** `{ "code": "SE-DEFENSE-1.2", "milestoneType": "DefenseCommittee", "name": "Hội đồng bảo vệ 1.2", "sourceDocument": "Hướng dẫn 1.3", "passScoreThreshold": 5.0 }`. Role `ProgramManager`.
**Output:** `201` · `FrameworkDto`, `status = "Draft"`, `version = 1`.
**Notes:** Lỗi riêng `409 FRAMEWORK_CODE_VERSION_TAKEN`, `409 FRAMEWORK_PASS_SCORE_THRESHOLD_NOT_ALLOWED` (chỉ `ScoreMatrix` mới được khai). ★ **Đây là cách gỡ blocker `B2`** — `SE-DEFENSE-1.2` phải tạo tay.

#### Sửa framework
- **Method:** PATCH · **URL:** `/frameworks/{id}` · **Status:** `Complete`

**Input:** `{ "name": "...", "sourceDocument": null, "clearSourceDocument": false, "passScoreThreshold": null, "clearPassScoreThreshold": false }`. Role `ProgramManager`.
**Output:** `200` · `FrameworkDto`.
**Notes:** Lỗi riêng `409 FRAMEWORK_NOT_EDITABLE` — đây là `BR-21` ép bởi `FrameworkEditGuard`. **Ca phải test:** publish rồi `PATCH` → phải `409`.

#### Danh sách claim của framework
- **Method:** GET · **URL:** `/frameworks/{id}/claims` · **Status:** `Complete`

**Input:** path `id`. No request body. Role `ProgramManager` | `Lecturer`.
**Output:** `200` · mảng `ClaimDto` kèm `sources[]` và `standardRefs[]`.
**Notes:** **Nguồn `claimDefinitionId`** cho mọi judgment của OBS. `SE-REVIEW-1` có 12 claim, `SE-REVIEW-2` 13, `SE-COMMITTEE-1.1` 25.

#### Thêm claim
- **Method:** POST · **URL:** `/frameworks/{id}/claims` · **Status:** `Complete`

**Input:**
```json
{ "code": "A1", "category": "Criterion", "title": "Tỉ lệ đóng góp", "description": null,
  "guidanceForTeams": null, "valueType": "Number", "scope": "Individual", "comparator": "Gte",
  "threshold": 0.15, "tolerance": 0.02, "isCritical": false, "consequenceScope": "Student",
  "ceilingOnNotMet": "RetakeDefense2", "ceilingOnNeedsRevision": null, "ceilingOnFail": null,
  "sortOrder": 1,
  "sources": [{ "source": "Industry", "isRequired": true, "origin": "Derived",
                "checkKey": "commit_share", "passThreshold": 0.15, "failThreshold": 0.05,
                "inputHint": null }] }
```
Role `ProgramManager`.
**Output:** `201` · `ClaimDto`.
**Notes:** `category` ∈ `Condition`|`Criterion` · `valueType` ∈ `Level`|`YesNo`|`Number` · `scope` ∈ `Team`|`Individual` · `comparator` ∈ `Gte`|`Lte` · `consequenceScope` ∈ `Team`|`Student` (mặc định `Team`) · `ceilingOn*` ∈ `Pass`|`PassWithRevisions`|`RetakeDefense2`|`Redo` · `source` ∈ `Internal`|`External`|`Industry` · `origin` ∈ `Manual`|`Derived`.
Lỗi riêng `409 CLAIM_CODE_TAKEN`, `409 CLAIM_CEILING_NOT_ALLOWED`, `400 CLAIM_SOURCE_CHECK_KEY_REQUIRED` / `CLAIM_SOURCE_CHECK_KEY_UNKNOWN` (**`checkKey` phải nằm trong 15 rule key + 6 metric key + 6 AI check key hard-code ở `FrameworkCheckKeys`**), `400 CLAIM_SOURCE_AI_NOT_ALLOWED_FOR_INDIVIDUAL`, `409 FRAMEWORK_NOT_EDITABLE`.
★ **`sources` chỉ được đọc ở POST này** — `PUT /claims/{id}` **bỏ qua** nó, phải dùng `PUT /claims/{id}/sources`.

#### Sửa claim
- **Method:** PUT · **URL:** `/claims/{claimId}` · **Status:** `Complete`

**Input:** `ClaimRequest` như trên. Role `ProgramManager`.
**Output:** `200` · `ClaimDto`.
**Notes:** ⚠ **`sources` trong body bị BỎ QUA** — dùng `PUT /claims/{claimId}/sources`. Đây là cái bẫy dễ mất thời gian nhất của module.

#### Xoá claim
- **Method:** DELETE · **URL:** `/claims/{claimId}` · **Status:** `Complete`

**Input:** path `claimId`. No request body. Role `ProgramManager`.
**Output:** `204 No Content`.
**Notes:** `409 FRAMEWORK_NOT_EDITABLE`.

#### Thay bộ nguồn của claim
- **Method:** PUT · **URL:** `/claims/{claimId}/sources` · **Status:** `Complete`

**Input:** `{ "sources": [{ "source": "External", "isRequired": true, "origin": "Manual", "checkKey": null, "passThreshold": null, "failThreshold": null, "inputHint": "Ghi mức Pass/NeedsRevision/Fail" }] }`. Role `ProgramManager`.
**Output:** `200` · `ClaimDto`.
**Notes:** **Thay CẢ tập.** Quyết định claim đó xuất hiện ở trụ nào của OBS/TRI. `origin = Manual` → ghi tay; `Derived` → ANL/AI tính, cần `checkKey`.

#### Thay bộ tham chiếu chuẩn của claim
- **Method:** PUT · **URL:** `/claims/{claimId}/standard-refs` · **Status:** `Complete`

**Input:** `{ "standardRefs": [{ "standard": "ISO/IEC 25010", "reference": "§4.2.3", "note": null }] }`. Role `ProgramManager`.
**Output:** `200` · `ClaimDto`.
**Notes:** Chỉ là tài liệu tham chiếu, không ảnh hưởng tính toán.

#### Thành phần điểm — đọc
- **Method:** GET · **URL:** `/frameworks/{id}/score-components` · **Status:** `Complete`

**Input:** path `id`. No request body. Role `ProgramManager` | `Lecturer`.
**Output:** `200` · `{ frameworkId, components: [{ id, code, name, description, maxScore, weightPercent, scoreScope, passFloor, displayOrder }], totalWeightPercent, passScoreThreshold, isEditable }`.
**Notes:** **Nguồn `scoreComponentId`** cho `PUT /review-sessions/{id}/defense-scores`. Rỗng với framework `ClaimCeiling`.

#### Thành phần điểm — ghi
- **Method:** PUT · **URL:** `/frameworks/{id}/score-components` · **Status:** `Complete`

**Input:** `{ "components": [{ "code": "C1", "name": "Nội dung báo cáo", "description": null, "maxScore": 10, "weightPercent": 40, "scoreScope": "Team", "passFloor": 4, "displayOrder": 1 }, ...] }`. Role `ProgramManager`.
**Output:** `200` · `ScoreComponentSetDto`.
**Notes:** `scoreScope` ∈ `Team`|`Individual`. Lỗi riêng `409 SCORE_COMPONENTS_NOT_ALLOWED` (framework không phải `ScoreMatrix`), `400 SCORE_COMPONENT_WEIGHT_SUM_INVALID` (**tổng `weightPercent` phải = 100**). ★ **Bước 2 của việc gỡ blocker `B2`.**

#### Preflight publish
- **Method:** GET · **URL:** `/frameworks/{id}/publish/preflight` · **Status:** `Complete`

**Input:** path `id`. No request body. Role `ProgramManager`.
**Output:** `200` · `{ frameworkId, code, version, milestoneType, status, canPublish, blockers: [{ key, claimCode, message }] }`.
**Notes:** ★ **Gọi endpoint này TRƯỚC khi publish** — nó liệt kê đúng từng claim còn thiếu gì. Dùng chung `FrameworkPublishPreflight` với command publish nên hai bên không bao giờ lệch.

#### Publish framework
- **Method:** POST · **URL:** `/frameworks/{id}/publish` · **Status:** `Complete`

**Input:** No request body. Role `ProgramManager`.
**Output:** `200` · `FrameworkDto`, `status = "Published"`, có `publishedAt`, `isEditable = false`.
**Notes:** Lỗi riêng `409 FRAMEWORK_ALREADY_PUBLISHED`, `409 FRAMEWORK_NOT_READY_TO_PUBLISH` (kèm field gốc `blockers`).
★ **MỘT CHIỀU, không hoàn lại được** — không endpoint nào đưa framework về `Draft`, và `Archived` cũng **chưa có endpoint**. Muốn đổi thì tạo version mới. **Đây là bước gỡ blocker `B1`** và là tiền đề của `POST /terms/{id}/rounds`.

#### Tạo version mới từ framework đã publish
- **Method:** POST · **URL:** `/frameworks/{id}/versions` · **Status:** `Complete`

**Input:** body **tuỳ chọn** `{ "name": "...", "sourceDocument": "..." }`. Role `ProgramManager`.
**Output:** `201` · `{ framework, sourceFrameworkId, copiedClaimCount, copiedSourceCount, copiedStandardRefCount, copiedScoreComponentCount }`.
**Notes:** Lỗi riêng `409 FRAMEWORK_DRAFT_VERSION_EXISTS` — mỗi code chỉ có một bản `Draft` cùng lúc. Đây là **đường duy nhất** sửa một framework đã publish.

#### Lịch sử theo code
- **Method:** GET · **URL:** `/framework-codes/{code}/history` · **Status:** `Complete`

**Input:** path `code` (string, ví dụ `SE-REVIEW-1`). No request body. Role `ProgramManager` | `Lecturer`.
**Output:** `200` · `{ code, versions: [{ id, version, milestoneType, name, status, supersedesFrameworkId, publishedAt, publishedByUserId, publishedByName, claimCount, usedByRoundCount, createdAt }] }`.
**Notes:** ⚠ Route **tuyệt đối** `/api/v1/framework-codes/...`, **không** nằm dưới `/frameworks` — trên Swagger nó ở nhóm khác.

#### So sánh hai version
- **Method:** GET · **URL:** `/frameworks/{id}/diff?against={int}` · **Status:** `Complete`

**Input:** path `id`, query `against` (int, bắt buộc). No request body. Role `ProgramManager` | `Lecturer`.
**Output:** `200` · `{ code, from, to, addedClaims[], removedClaims[], changedClaims[{ code, title, changes[{ field, from, to }] }], frameworkChanges[] }`.
**Notes:** Lỗi riêng `400 FRAMEWORK_DIFF_SAME_VERSION`, `400 FRAMEWORK_DIFF_CODE_MISMATCH`.

#### Nơi framework đang được dùng
- **Method:** GET · **URL:** `/frameworks/{id}/usages` · **Status:** `Complete`

**Input:** path `id`. No request body. Role `ProgramManager` | `Lecturer`.
**Output:** `200` · `{ frameworkId, code, version, rounds[], decisions[], decisionsNotAvailableYet }`.
**Notes:** Gọi trước khi tạo version mới để biết ảnh hưởng tới mốc nào.

---

### 4.6 SCH — Xếp lịch (26 action)

> ★ **Đây là module mở cửa cho EVD.** Dòng `Submissions` và `Submissions.LockAt` được sinh ở
> `POST /schedule-runs/{id}/apply`, **không** ở EVD. Bỏ qua SCH thì mọi upload trả
> `409 SUBMISSION_WINDOW_NOT_OPEN`.

#### Mẫu slot trong ngày — đọc
- **Method:** GET · **URL:** `/slot-templates` · **Status:** `Complete`

**Input:** No request body. Cần token (`any`).
**Output:** `200` · **5 mẫu đã seed**: slot 1 `07:00–09:15`, 2 `09:30–11:45`, 3 `12:30–14:45`, 4 `15:00–17:15`, 5 `18:15–20:30`.
**Notes:** Dữ liệu seed → test được ngay. Giờ slot **không hard-code trong code** (`NFR-21`).

#### Mẫu slot — ghi
- **Method:** PUT · **URL:** `/slot-templates` · **Status:** `Complete`

**Input:** `{ "slots": [{ "slotNumber": 1, "startTime": "07:00", "endTime": "09:15", "isActive": true }, ...] }` — `slotNumber` 1–5, giờ dạng `"HH:mm"`. Role `Admin`.
**Output:** `200` · mảng mẫu sau khi ghi.
**Notes:** Lỗi riêng `409 SLOT_TEMPLATE_OVERLAP`. **Thay CẢ tập.**

#### Danh sách time slot của mốc
- **Method:** GET · **URL:** `/rounds/{id}/time-slots` · **Status:** `Complete`

**Input:** path `id`. No request body. Cần token (`any`).
**Output:** `200` · mảng `{ id, startAt, endAt, slotNumber, ... }`.
**Notes:** **Nguồn `timeSlotId`.** Rỗng tới khi PM sinh.

#### Sinh time slot
- **Method:** POST · **URL:** `/rounds/{id}/time-slots` · **Status:** `Complete`

**Input:** `{ "reviewDates": ["2026-11-10", "2026-11-11"] }`. Role `ProgramManager`.
**Output:** `201` · mảng time slot vừa sinh (mỗi ngày × mỗi mẫu `isActive`).
**Notes:** Lỗi riêng `409 NO_ACTIVE_SLOT_TEMPLATE`, `409 TIME_SLOT_ALREADY_EXISTS`, `409 TIME_SLOTS_LOCKED`.
★ **Chọn `reviewDates` có chủ đích** — `LockAt` = `00:00 UTC+7` của ngày review trừ `finalizeCutoffHours` (`BR-18`). Muốn test niêm phong trong một buổi thì **đặt ngày review ở quá khứ hoặc rất gần** (blocker `B6`).

#### Khai rảnh của chính tôi (GVHD) — đọc
- **Method:** GET · **URL:** `/rounds/{id}/my-availability` · **Status:** `Complete`

**Input:** path `id`. No request body. Role `Lecturer`.
**Output:** `200` · các time slot mình đã khai rảnh.
**Notes:** —

#### Khai rảnh của chính tôi (GVHD) — ghi
- **Method:** PUT · **URL:** `/rounds/{id}/my-availability` · **Status:** `Complete`

**Input:** `{ "timeSlotIds": [1, 2, 5] }`. Role `Lecturer`.
**Output:** `200` · set sau khi ghi.
**Notes:** Lỗi riêng `409 TIME_SLOT_NOT_IN_ROUND`, `409 SLOT_REGISTRATION_CLOSED`, `409 SLOT_REGISTRATION_DEADLINE_PASSED`. ★ **Ràng buộc `H3` của xếp lịch đọc bảng này** — không ai khai rảnh thì schedule run không có nghiệm. Preflight của ACD liệt kê GVHD chưa khai là `Warning` (không chặn), nhưng xếp lịch thì **thất bại thật**.

#### Khai rảnh của nhóm — đọc
- **Method:** GET · **URL:** `/rounds/{id}/teams/{teamId}/availability` · **Status:** `Complete`

**Input:** path `id`, `teamId`. No request body. Cần token + phân công.
**Output:** `200` · time slot nhóm đã chọn.
**Notes:** —

#### Khai rảnh của nhóm — ghi
- **Method:** PUT · **URL:** `/rounds/{id}/teams/{teamId}/availability` · **Status:** `Complete`

**Input:** `{ "timeSlotIds": [1, 2, 3] }`. Role `Student` **+ leader của nhóm đó**.
**Output:** `200` · set sau khi ghi.
**Notes:** Lỗi riêng `400 TEAM_SLOT_COUNT_INVALID` (**phải đúng `RequiredTeamSlots` của mốc**, mặc định 3), `409 SLOT_REGISTRATION_DEADLINE_PASSED`. `403 FORBIDDEN_ASSIGNMENT` nếu không phải leader nhóm đó.

#### Danh sách lần xếp lịch
- **Method:** GET · **URL:** `/rounds/{id}/schedule-runs?runType={string}` · **Status:** `Complete`

**Input:** path `id`, query `runType`. No request body. Role `ProgramManager`.
**Output:** `200` · mảng `{ id, runType, status, ... }`.
**Notes:** —

#### Chạy xếp lịch (pha 1)
- **Method:** POST · **URL:** `/rounds/{id}/schedule-runs` · **Status:** `Complete`

**Input:** body với **6 trọng số tuỳ chọn, đều có mặc định** → gửi `{}` là hợp lệ. Role `ProgramManager`.
**Output:** `202` · `{ id, status: "Queued", ... }`.
**Notes:** Lỗi riêng `409 ROUND_NOT_SCHEDULING` (**mốc phải ở `Scheduling`**), `409 SCHEDULE_PHASE_ALREADY_APPLIED`.
Chạy trên `BackgroundJobQueue` → **poll `GET /schedule-runs/{id}`**. 9 ràng buộc cứng `H1`–`H9`; không có nghiệm → `status = Failed` kèm `SCHEDULE_CONSTRAINT_VIOLATED`. Trọng số **không hard-code** (`NFR-21`).

#### Chạy gán phòng (pha 2)
- **Method:** POST · **URL:** `/rounds/{id}/room-assignment-runs` · **Status:** `Complete`

**Input:** cùng body như trên. Role `ProgramManager`.
**Output:** `202` · `ScheduleRunDto`.
**Notes:** Lỗi riêng `409 SCHEDULE_PHASE1_NOT_APPLIED` — **phải apply pha 1 trước**. Cần có `Rooms` (không được seed → tạo bằng `POST /rooms`).

#### Trạng thái một lần xếp lịch
- **Method:** GET · **URL:** `/schedule-runs/{id}` · **Status:** `Complete`

**Input:** path `id`. No request body. Role `ProgramManager`.
**Output:** `200` · `{ id, status: "Queued"|"Running"|"Succeeded"|"Failed", ... }` kèm kết quả / lý do thất bại.
**Notes:** **Endpoint poll.** Đọc kỹ phần ràng buộc vi phạm khi `Failed` — nó nói chính xác thiếu dữ liệu nào.

#### Áp dụng kết quả xếp lịch
- **Method:** POST · **URL:** `/schedule-runs/{id}/apply` · **Status:** `Complete`

**Input:** path `id`. No request body. Role `ProgramManager`.
**Output:** `200` · `ScheduleRunDto` (cùng hình dạng với endpoint poll).
**Notes:** Lỗi riêng `409 SCHEDULE_RUN_NOT_SUCCEEDED`, `409 SCHEDULE_RUN_ALREADY_APPLIED`.
★★ **Endpoint quan trọng nhất của cả chuỗi test.** Nó gọi `SubmissionLockAt.SyncForRoundAsync` → **tạo dòng `Submissions` và ghi `LockAt`** cho mọi nhóm có lượt review. `BR-19` được ép ở đây: bộ đã `Sealed` **giữ nguyên `LockAt`** dù lượt bị xếp lại sang slot muộn hơn.
**Bước sau:** `POST /rounds/{id}/room-assignment-runs` → apply → `POST /rounds/{id}/schedule/publish`.

#### Danh sách hội đồng của mốc
- **Method:** GET · **URL:** `/rounds/{id}/councils` · **Status:** `Complete`

**Input:** path `id`. No request body. Role `ProgramManager`.
**Output:** `200` · mảng hội đồng kèm thành viên, slot và **`reviewSessionId` của từng nhóm**.
**Notes:** ★ **Nguồn `reviewSessionId` cho toàn bộ OBS và TRI** (role PM). Giảng viên lấy qua `GET /me/schedule`.

#### Tạo hội đồng
- **Method:** POST · **URL:** `/rounds/{id}/councils` · **Status:** `Complete`

**Input:** `{ "code": "HD-01", "members": [{ "lecturerId": 2, "councilRole": "Chair" }, { "lecturerId": 3, "councilRole": "Reviewer" }, { "lecturerId": 4, "councilRole": "Secretary" }], "assignments": [{ "timeSlotId": 1, "teamIds": [1, 2, 3] }] }`. Role `ProgramManager`.
**Output:** `201` · `CouncilDto`.
**Notes:** Lỗi riêng `409 COUNCIL_CODE_TAKEN`, `409 SCHEDULE_CONSTRAINT_VIOLATED` (ví dụ `H6` — GVHD ngồi hội đồng nhóm mình, hoặc `H9` — thành phần không khớp `council-roles` của mốc), `409 COUNCIL_SLOT_CAPACITY_REACHED` (quá `TeamsPerCouncilSlot`).
★ **Phải khai `PUT /rounds/{id}/council-roles` trước** (`H9`). Tạo tay là cách nhanh nhất khi test, bỏ qua được cả schedule run — **nhưng khi đó `Submissions`/`LockAt` KHÔNG được sinh**, phải vào bằng `POST /rounds/{id}/schedule/publish` hoặc `PUT /review-sessions/{id}/slot`.

#### Chi tiết hội đồng
- **Method:** GET · **URL:** `/councils/{id}` · **Status:** `Complete`

**Input:** path `id`. No request body. Role `ProgramManager`.
**Output:** `200` · `CouncilDto`.
**Notes:** —

#### Sửa hội đồng
- **Method:** PATCH · **URL:** `/councils/{id}` · **Status:** `Complete`

**Input:** `{ "code": "HD-01b", "members": [...] }`. Role `ProgramManager`.
**Output:** `200` · `CouncilDto`.
**Notes:** Lỗi riêng `409 COUNCIL_HAS_SESSIONS`.

#### Xoá hội đồng
- **Method:** DELETE · **URL:** `/councils/{id}` · **Status:** `Complete`

**Input:** path `id`. No request body. Role `ProgramManager`.
**Output:** `204 No Content`.
**Notes:** `409 COUNCIL_HAS_SESSIONS`.

#### Thay thành viên hội đồng
- **Method:** PUT · **URL:** `/councils/{id}/members/{lecturerId}` · **Status:** `Partial`

**Input:** `{ "newLecturerId": 7, "reason": "Giảng viên nghỉ đột xuất" }`. Role `ProgramManager`.
**Output:** `200` · `CouncilDto`.
**Notes:** ★ **Đây là chỗ `Partial` của module.** Lỗi riêng **`409 COUNCIL_NOT_REPLACEABLE` — chặn cứng khi lượt đang `InProgress`**, vì Report 3 §5.4 **không còn liệt kê** việc này (`docs/archive/triassess-srs-v1.0.md` §5.3 #10 — chờ GVHD chốt). Thay khi lượt `Scheduled` thì chạy bình thường. Thêm `409 SCHEDULE_CONSTRAINT_VIOLATED` nếu người mới vi phạm `H3`/`H4`/`H6`.

#### Gán phòng cho slot hội đồng
- **Method:** PUT · **URL:** `/council-slots/{id}/room` · **Status:** `Complete`

**Input:** `{ "roomId": 1, "clearRoom": false, "meetingUrl": null, "clearMeetingUrl": false }`. Role `ProgramManager`.
**Output:** `200` · `CouncilSlotDto`.
**Notes:** Lỗi riêng `409 ROOM_INACTIVE`, `409 ROOM_OCCUPIED` (phòng đã có slot khác cùng giờ). Hai cờ `clearRoom`/`clearMeetingUrl` theo quy ước §4.3.

#### Chuyển lượt sang slot khác
- **Method:** PUT · **URL:** `/review-sessions/{id}/slot` · **Status:** `Complete`

**Input:** `{ "councilId": 2, "timeSlotId": 5 }`. Role `ProgramManager`.
**Output:** `200` · lượt sau khi chuyển.
**Notes:** Lỗi riêng `409 SESSION_ALREADY_COMPLETED`, `409 SESSION_ALREADY_CANCELLED`, `409 COUNCIL_SLOT_CAPACITY_REACHED`, `409 SCHEDULE_CONSTRAINT_VIOLATED`.
★ **Gọi `SubmissionLockAt.SyncForTeamAsync` → tính lại `LockAt` của nhóm đó.** `BR-19`: bộ đã `Sealed` thì bỏ qua và PM được cảnh báo. **Đây là cách thủ công nhất để đặt `LockAt` về một mốc test được** (blocker `B6`).

#### Huỷ lượt review
- **Method:** POST · **URL:** `/review-sessions/{id}/cancel` · **Status:** `Complete`

**Input:** `{ "reason": "Nhóm xin hoãn" }`. Role `ProgramManager`.
**Output:** `200` · lượt ở `Cancelled`.
**Notes:** Lỗi riêng `409 SESSION_ALREADY_COMPLETED`, `409 SESSION_ALREADY_CANCELLED`, **`409 SESSION_DECISION_ALREADY_APPROVED`**. Gửi thông báo `SessionCancelled` qua `ScheduleNotifier` → `NotificationWriter`. Job niêm phong **bỏ qua** nhóm chỉ còn lượt `Cancelled` (`skippedCancelledCount`).

#### Danh sách phòng
- **Method:** GET · **URL:** `/rooms?includeInactive={bool}` · **Status:** `Complete`

**Input:** query `includeInactive` (bool). Cần token (`any`).
**Output:** `200` · mảng `{ id, code, building, isActive }`.
**Notes:** **Không được seed** → rỗng lúc đầu.

#### Tạo phòng
- **Method:** POST · **URL:** `/rooms` · **Status:** `Complete`

**Input:** `{ "code": "DE-301", "building": "Delta" }`. Role `ProgramManager`.
**Output:** `201` · `RoomDto`.
**Notes:** Lỗi riêng `409 ROOM_CODE_TAKEN`. Cần trước khi chạy pha 2 gán phòng.

#### Sửa phòng
- **Method:** PATCH · **URL:** `/rooms/{id}` · **Status:** `Complete`

**Input:** `{ "code": null, "building": null, "clearBuilding": false, "isActive": false }`. Role `ProgramManager`.
**Output:** `200` · `RoomDto`.
**Notes:** `isActive = false` → `409 ROOM_INACTIVE` khi gán. **Không có DELETE.**

#### Công bố lịch
- **Method:** POST · **URL:** `/rounds/{id}/schedule/publish` · **Status:** `Complete`

**Input:** path `id`. No request body. Role `ProgramManager`.
**Output:** `200` · `{ ..., submissionsWithLockAt: 12 }` — số bộ minh chứng đã có `LockAt`.
**Notes:** Lỗi riêng `409 SCHEDULE_NOT_READY_TO_PUBLISH` — dùng **cùng bộ luật `SchedulePublishReadiness`** mà mục `schedule.published` của `GET /rounds/{id}/transitions/preflight` dùng, nên hai bên không bao giờ lệch. Gửi thông báo `SchedulePublished`.
★ **Kiểm `submissionsWithLockAt` > 0 trước khi sang EVD.** Bằng 0 nghĩa là chưa có nhóm nào có `Submissions` → upload sẽ `409`.

---

### 4.7 EVD — Minh chứng (8 action)

> Ba action của `/artifact-types` ở §4.3. `FR-EVD-05` (niêm phong) **không có endpoint** — xem §2.7.

#### Repository của nhóm — đọc
- **Method:** GET · **URL:** `/teams/{teamId}/repository` · **Status:** `Complete`

**Input:** path `teamId`. No request body. Cần token + phân công.
**Output:** `200` · `{ repository, defaultBranch, isActive, ... }`.
**Notes:** `404 NOT_FOUND` nếu chưa đăng ký. Cần cho ANL và cho việc chụp commit SHA lúc niêm phong.

#### Đăng ký repository
- **Method:** POST · **URL:** `/teams/{teamId}/repository` · **Status:** `Partial`

**Input:** `{ "repository": "Le-Giang-3003/tri-assess", "defaultBranch": "main" }` — nhận cả `owner/name` và URL đầy đủ. Role `Student` **+ leader**.
**Output:** `201` · `TeamRepositoryDto`.
**Notes:** Lỗi riêng `400 REPOSITORY_URL_INVALID`, `409 REPOSITORY_NOT_ACCESSIBLE`, `409 REPOSITORY_TAKEN_BY_ANOTHER_TEAM`.
★ **`Partial` vì `FR-EVD-07`**: xác minh quyền bằng **personal access token tĩnh** (`GitHub:AccessToken`), chưa phải GitHub App. Token trống → **chỉ repository public** mới qua được, repository riêng tư trả `REPOSITORY_NOT_ACCESSIBLE`. Khi test hãy dùng một repo public.

#### Bộ minh chứng của nhóm ở một mốc
- **Method:** GET · **URL:** `/rounds/{roundId}/teams/{teamId}/submission` · **Status:** `Complete`

**Input:** path `roundId`, `teamId`. No request body. Cần token + phân công (`+leader(team)` | `+supervisor(team)` | `+council(session)`).
**Output:** `200` · `{ id, teamId, projectCode, roundId, roundName, milestoneType, status, lockAt, canUpload, finalizedAt, finalizedByStudentId, sealedAt, isAutoFinalized, isIncomplete, commitSha, note, rowVersion, requiredTags[], missingRequiredTags[], artifacts[] }`.
**Notes:** ★ **Endpoint chẩn đoán số 1 của WF-01.** `404 NOT_FOUND` = **chưa có dòng `Submissions`** → chưa đi qua SCH. `canUpload` cho biết `SubmissionWriteGuard` còn cho ghi không. `missingRequiredTags` là nguồn của `MSG-EVD-03`. `BR-24`: hội đồng chỉ thấy bộ đã `Sealed`.

#### Upload một bản tài liệu
- **Method:** POST · **URL:** `/rounds/{roundId}/teams/{teamId}/submission/artifacts` · **Status:** `Complete`

**Input:** `multipart/form-data` (`[Consumes]`), field: `file` (file), `artifactTypeCode` (string, ví dụ `Report1`), `externalUrl` (string, tuỳ chọn), `changeNote` (string, tuỳ chọn). Role `Student` **+ leader**.
**Output:** `201` · `SubmissionDto` với bản mới trong `artifacts[]`, `version` = **max+1 theo từng tag** (`BR-17`), có `sha256`.
**Notes:** Lỗi riêng **`409 SUBMISSION_WINDOW_NOT_OPEN`** (★ blocker `B5` — chưa có dòng `Submissions`; message kèm trạng thái mốc), `409 SUBMISSION_SEALED` (`BR-19`), `409 SUBMISSION_LOCK_PASSED` (`BR-18` → `MSG-EVD-01`), `400 ARTIFACT_CONTENT_REQUIRED` (phải có `file` hoặc `externalUrl`), `409 ARTIFACT_TYPE_INACTIVE_FOR_UPLOAD`, `415 UNSUPPORTED_MEDIA_TYPE` / `400 ARTIFACT_SIGNATURE_MISMATCH` (`NFR-07` — đọc vài trăm byte đầu so với chữ ký; **`.docx`/`.pptx`/`.xlsx`/`.zip` dùng chung chữ ký `PK` nên không tách được**), `413 PAYLOAD_TOO_LARGE` (**> 50 MB** → `MSG-EVD-02`).
Định dạng nhận: `pdf`, `docx`, `pptx`, `xlsx`, `md`, `zip`. File lưu **ngoài web root** (`NFR-07`). **Bước sau:** `GET /submissions/{id}/artifacts` rồi `POST .../finalize`.

#### Danh sách bản tài liệu
- **Method:** GET · **URL:** `/submissions/{id}/artifacts?artifactTypeCode={string}` · **Status:** `Complete`

**Input:** path `id`, query `artifactTypeCode` (tuỳ chọn). No request body. Cần token + phân công.
**Output:** `200` · mảng `{ id, artifactTypeCode, artifactTypeName, version, fileName, storageKey, externalUrl, contentType, sizeBytes, sha256, changeNote, uploadedByStudentId, uploadedByFullName, createdAt, isLatest, isFinal }`.
**Notes:** ★ **`isLatest` ≠ `isFinal`.** `isLatest` = bản mới nhất của tag **ngay lúc này**; `isFinal` = bản **sẽ được chấm**. Trước niêm phong hai nhãn trùng; sau niêm phong `isFinal` **đóng băng** ở bản mới nhất tại `sealedAt` (`BR-19`). Nhãn `isLatest` tính trên **toàn bộ** tag, không trên tập đã lọc.

#### Tải một bản tài liệu
- **Method:** GET · **URL:** `/artifacts/{id}/file` · **Status:** `Complete`

**Input:** path `id`. No request body. Cần token + phân công.
**Output:** `200` · **file thật**, không có envelope.
**Notes:** Lỗi riêng `409 ARTIFACT_HAS_NO_FILE` (bản chỉ có `externalUrl`), `409 ARTIFACT_CHECKSUM_MISMATCH` (SHA-256 lưu không khớp file trên đĩa — ca đáng test vì nó chứng minh toàn vẹn).

#### Chốt bộ minh chứng
- **Method:** POST · **URL:** `/submissions/{id}/finalize` · **Status:** `Complete`

**Input:** path `id`. No request body. Role `Student` **+ leader** (`BR-05`).
**Output:** `200` · `SubmissionDto` với `status = "Finalized"`, có `finalizedAt`, `finalizedByStudentId`.
**Notes:** Lỗi riêng `409 SUBMISSION_NOT_DRAFT`, `409 SUBMISSION_LOCK_PASSED`, `409 SUBMISSION_SEALED`, `409 SUBMISSION_EMPTY`.
★ **Thiếu tag bắt buộc KHÔNG chặn** — chỉ cảnh báo qua `missingRequiredTags` (`MSG-EVD-03`), đúng `FR-EVD-04`. Đây là WF-01 bước 2.

#### Huỷ chốt bộ minh chứng
- **Method:** POST · **URL:** `/submissions/{id}/unfinalize` · **Status:** `Complete`

**Input:** path `id`. No request body. Role `Student` **+ leader**.
**Output:** `200` · `SubmissionDto` về `status = "Draft"`, `finalizedAt = null`.
**Notes:** Lỗi riêng `409 SUBMISSION_STATE_CONFLICT` (không ở `Finalized`), `409 SUBMISSION_LOCK_PASSED` (**sau `LockAt` thì không lùi được** — bộ đang chờ niêm phong), `409 SUBMISSION_SEALED`. Thao tác vào `AuditLogs` (`FR-EVD-08`). Đây là WF-01 bước 3.

---

### 4.8 OBS — Ghi nhận của ba nguồn (26 action)

> ★ **Hai công tắc chi phối cả module:**
> **(1) Niêm phong** → trụ `Internal` thành chỉ đọc (`BR-40`, `423 OBSERVATION_SEALED`).
> **(2) `lock-judgments`** → trụ `Industry` mới hiện ra (`BR-31`).
> `ObservationAccess` là ba cửa phân quyền; `ManualJudgmentWriter` là **đường ghi DUY NHẤT** của
> hai trụ ghi tay. `CouncilSessionController` có `[Authorize(Roles = Lecturer)]` ở **cấp class**,
> còn các action `GET` được đánh lại `[Authorize]` để mở cho GVHD/PM đọc.

#### Đánh giá của GVHD (trụ Internal) — đọc
- **Method:** GET · **URL:** `/rounds/{roundId}/teams/{teamId}/internal-judgments` · **Status:** `Complete`

**Input:** path `roundId`, `teamId`. No request body. Cần token + phân công.
**Output:** `200` · `{ ..., claims: [{ claimDefinitionId, code, title, valueType, scope, level, yesNo, number, note, status, initialValue, ... }] }`.
**Notes:** Chỉ hiện claim có nguồn `Internal` trong framework của mốc. `status` ∈ `Declared`|`Confirmed`|`Recorded`|`Unavailable`.

#### Đánh giá của GVHD — ghi
- **Method:** PUT · **URL:** `/rounds/{roundId}/teams/{teamId}/internal-judgments` · **Status:** `Complete`

**Input:** `{ "claims": [{ "claimDefinitionId": 3, "studentId": null, "level": "Pass", "yesNo": null, "number": null, "note": "Báo cáo đủ mục" }] }`. Role `Lecturer` **+ supervisor của nhóm**.
**Output:** `200` · `InternalJudgmentSetDto`.
**Notes:** `level` ∈ `Pass`|`NeedsRevision`|`Fail`; gửi đúng **một** trong `level`/`yesNo`/`number` theo `valueType` của claim.
Lỗi riêng **`423 OBSERVATION_SEALED`** (★ `BR-40` — **sau niêm phong là chỉ đọc**, nên phải ghi **TRƯỚC** khi niêm phong), `409 CLAIM_NOT_IN_ROUND_FRAMEWORK`, `409 CLAIM_SOURCE_NOT_MANUAL`, `400 CLAIM_VALUE_INVALID`, `400 CLAIM_STUDENT_SCOPE_MISMATCH` (claim `Individual` phải có `studentId`, claim `Team` thì không), `400 JUDGMENT_NOTE_REQUIRED`.

#### Tỉ lệ đóng góp của nhóm — đọc
- **Method:** GET · **URL:** `/rounds/{roundId}/teams/{teamId}/contributions` · **Status:** `Complete`

**Input:** path. No request body. Cần token + phân công.
**Output:** `200` · `{ rows: [{ studentId, fullName, sharePercent, ownedPaths, ... }], ... }`.
**Notes:** `ownedPaths` là **glob**, nuôi metric `owned_path_commit_share` của claim A1.

#### Tỉ lệ đóng góp — ghi
- **Method:** PUT · **URL:** `/rounds/{roundId}/teams/{teamId}/contributions` · **Status:** `Complete`

**Input:** `{ "rows": [{ "studentId": 5, "sharePercent": 40, "ownedPaths": ["backend/**"] }, ...] }`. Role `Student` **+ leader**.
**Output:** `200` · `ContributionSetDto`.
**Notes:** Lỗi riêng `400 CONTRIBUTION_SHARE_SUM_INVALID` (**tổng phải = 100**), `400 CONTRIBUTION_MEMBERS_MISMATCH` (phải đúng danh sách thành viên nhóm), `423 OBSERVATION_SEALED`.

#### GVHD xác nhận tỉ lệ đóng góp
- **Method:** POST · **URL:** `/rounds/{roundId}/teams/{teamId}/contributions/confirm` · **Status:** `Complete`

**Input:** No request body. Role `Lecturer` **+ supervisor**.
**Output:** `200` · `ContributionSetDto` với `status = "Confirmed"`.
**Notes:** `FR-OBS-01`. Chưa confirm thì claim A1 ở `Declared`, không vào triangulation như số đã xác nhận.

#### Điểm OGA — đọc
- **Method:** GET · **URL:** `/teams/{teamId}/oga-scores` · **Status:** `Complete`

**Input:** path `teamId`. No request body. Cần token + phân công.
**Output:** `200` · `{ scores: [{ studentId, ogaComponentId, score, ... }], lock: { ... }, ... }`.
**Notes:** Thang **0–10**. Bảng `OgaScores` đã migrate từ trước; `OgaComponents` khai ở `PUT /terms/{id}/oga-components`.

#### Điểm OGA — ghi
- **Method:** PUT · **URL:** `/teams/{teamId}/oga-scores` · **Status:** `Complete`

**Input:** `{ "scores": [{ "studentId": 5, "ogaComponentId": 1, "score": 7.5 }, ...] }`. Role `Lecturer` **+ supervisor**.
**Output:** `200` · `OgaScoreSetDto`.
**Notes:** Lỗi riêng `409 OGA_COMPONENTS_NOT_CONFIGURED` (**phải khai thành phần ở `PUT /terms/{id}/oga-components` trước**), `409 OGA_COMPONENT_NOT_IN_TERM`, `423 OGA_SCORES_LOCKED`. Cảnh báo khi dưới điểm sàn (`BR-36`). Nuôi check key `oga.min_part_score_met`, `oga.current_average`.

#### Hồ sơ minh chứng
- **Method:** GET · **URL:** `/submissions/{submissionId}/dossier` · **Status:** `Complete`

**Input:** path `submissionId`. No request body. Cần token + `+council(session)` | `+supervisor(team)`.
**Output:** `200` · `{ ..., useCases[], observations[], isIndustryMasked, industry: { commitWeeks[], commitShares[], aiFindings[], ... } | null }`.
**Notes:** ★ **`BR-31` ép ở đây**: khi người gọi là thành viên hội đồng mà lượt **chưa** `lock-judgments` thì `isIndustryMasked = true` và `industry = null`. GVHD thấy ngay (`BR-40` đã đóng trụ của họ) — **bất đối xứng có chủ ý, không handler nào được hiện thực lại**.
`aiFindings` đọc kết quả thật của `FR-AI-03`. Lỗi riêng `409 DOSSIER_NOT_AVAILABLE`. **Dựng lúc đọc**, không cần job. Đây là WF-01 bước 7.

#### Điều kiện cá nhân
- **Method:** GET · **URL:** `/rounds/{roundId}/teams/{teamId}/individual-eligibility` · **Status:** `Complete`

**Input:** path. No request body. Cần token + phân công.
**Output:** `200` · điều kiện từng sinh viên.
**Notes:** `FR-OBS-09` — **không có endpoint ghi** (đúng thiết kế): job nền tính lại khi OGA hoặc điểm danh đổi.

#### Mở lượt review
- **Method:** POST · **URL:** `/review-sessions/{reviewSessionId}/open` · **Status:** `Complete`

**Input:** path. No request body. Role `Lecturer` **+ phải là thành viên hội đồng của lượt** (`EnsureCouncilMemberOfSessionAsync`).
**Output:** `200` · `ReviewSessionStateDto` = `{ ..., status: "InProgress", actedByCouncilRole, judgmentLockedAt: null, snapshotCount, isIndustryVisible: false }`.
**Notes:** Lỗi riêng **`409 SUBMISSION_NOT_SEALED`** (★ chặn WF-02 nếu job niêm phong chưa chạy), `409 REVIEW_SESSION_NOT_OPENABLE`, `409 SESSION_ALREADY_CANCELLED`. Đây là WF-02 bước 1.

#### Điểm danh — đọc
- **Method:** GET · **URL:** `/review-sessions/{reviewSessionId}/attendance` · **Status:** `Complete`

**Input:** path. No request body. Cần token (`[Authorize]` mở rộng cho GVHD/PM) + phân công.
**Output:** `200` · `{ rows: [{ studentId, fullName, isPresent, note, ... }], ... }`.
**Notes:** —

#### Điểm danh — ghi
- **Method:** PUT · **URL:** `/review-sessions/{reviewSessionId}/attendance` · **Status:** `Complete`

**Input:** `{ "rows": [{ "studentId": 5, "isPresent": true, "note": null }, ...] }`. Role `Lecturer` + thành viên hội đồng.
**Output:** `200` · `AttendanceSetDto`.
**Notes:** Lỗi riêng `400 ATTENDANCE_STUDENT_NOT_IN_TEAM`, `409 REVIEW_SESSION_NOT_IN_PROGRESS`. Nuôi claim C5 / check key `attendance.all_present`. ★ **Thiếu điểm danh thì `close` trả `409 ATTENDANCE_INCOMPLETE`.**

#### Kết quả demo — đọc
- **Method:** GET · **URL:** `/review-sessions/{reviewSessionId}/demo-results` · **Status:** `Complete`

**Input:** path. No request body. Cần token + phân công.
**Output:** `200` · `{ demoBuildSha, isCommitMismatch, transactionCheckUseCaseIds[], workflows[], useCases[] }`.
**Notes:** ★ **`transactionCheckUseCaseIds` là 3 use case `Completed` được chọn NGẪU NHIÊN** để kiểm giao dịch. `isCommitMismatch` là `BR-42`.

#### Kết quả demo — ghi
- **Method:** PUT · **URL:** `/review-sessions/{reviewSessionId}/demo-results` · **Status:** `Complete`

**Input:** `{ "demoBuildSha": "a1b2c3d", "workflows": [{ ... }], "useCases": [{ ... }] }`. Role `Lecturer` + thành viên hội đồng.
**Output:** `200` · `DemoResultSetDto`.
**Notes:** Lỗi riêng `400 DEMO_TARGET_NOT_IN_TEAM`, `409 REVIEW_SESSION_NOT_IN_PROGRESS`.
★ **`demoBuildSha` khác commit đã niêm phong → `isCommitMismatch = true`, CẢNH BÁO chứ không chặn** (`BR-42` → `MSG-OBS-01`) — phiên vẫn tiếp tục. Đây là một nhánh ngoại lệ của WF-02. Nuôi check key `usecase.completion_rate`, `usecase.medium_completed_count`.

#### Lỗi demo — đọc
- **Method:** GET · **URL:** `/review-sessions/{reviewSessionId}/demo-issues` · **Status:** `Complete`

**Input:** path. No request body. Cần token + phân công.
**Output:** `200` · `{ issues: [{ id, severity, title, stepsToReproduce, screenshotStorageKey, workflowId, ... }] }`.
**Notes:** —

#### Lỗi demo — thêm
- **Method:** POST · **URL:** `/review-sessions/{reviewSessionId}/demo-issues` · **Status:** `Complete`

**Input:** `{ "severity": "LogicError", "title": "Không lưu được điểm", "stepsToReproduce": "1. ... 2. ...", "screenshotStorageKey": "...", "workflowId": 2 }`. Role `Lecturer` + thành viên hội đồng.
**Output:** `201` · `DemoIssueDto`.
**Notes:** `severity` ∈ `Minor` · `LogicError` · `ShowStopper`. Nuôi claim B3, B4 / check key `demo.logic_error_count`, `demo.show_stopper_count`.

#### Lỗi demo — sửa
- **Method:** PATCH · **URL:** `/review-sessions/{reviewSessionId}/demo-issues/{issueId}` · **Status:** `Complete`

**Input:** cùng body như POST. Role `Lecturer` + thành viên hội đồng.
**Output:** `200` · `DemoIssueDto`.
**Notes:** —

#### Lỗi demo — xoá
- **Method:** DELETE · **URL:** `/review-sessions/{reviewSessionId}/demo-issues/{issueId}` · **Status:** `Complete`

**Input:** path. No request body. Role `Lecturer` + thành viên hội đồng.
**Output:** `204 No Content`.
**Notes:** `docs/api/obs.md` gộp 3 action `POST`/`PATCH`/`DELETE` này thành **một** mục tài liệu — đó là lý do số của doc nhỏ hơn số action.

#### Đánh giá của hội đồng (trụ External) — đọc
- **Method:** GET · **URL:** `/review-sessions/{reviewSessionId}/external-judgments` · **Status:** `Complete`

**Input:** path. No request body. Cần token (`[Authorize]`) + phân công.
**Output:** `200` · `{ ..., claims: [...], isIndustryVisible, industryEvidence: null | { ... } }`.
**Notes:** ★★ **Đây là chỗ demo `BR-31` rõ nhất.** Chưa `lock-judgments` → `isIndustryVisible = false` và **`industryEvidence = null`** — bị chặn **ở tầng query**, không phải ẩn ở UI.

#### Đánh giá của hội đồng — ghi
- **Method:** PUT · **URL:** `/review-sessions/{reviewSessionId}/external-judgments` · **Status:** `Complete`

**Input:** `{ "claims": [{ "claimDefinitionId": 7, "studentId": null, "level": "NeedsRevision", "yesNo": null, "number": null, "note": "Thiếu test case biên" }] }`. Role `Lecturer` **+ thành viên hội đồng của lượt**.
**Output:** `200` · `ExternalJudgmentSetDto`.
**Notes:** Cùng bộ lỗi claim như Internal, cộng `409 REVIEW_SESSION_NOT_IN_PROGRESS`.
★ **Sửa SAU khi đã khoá vẫn được, nhưng `initialValue` được GIỮ NGUYÊN và `note` thành bắt buộc** (`400 JUDGMENT_NOTE_REQUIRED`) — đây là tiêu chí chấp nhận của `FR-OBS-04` và là ca phải test. Đây là WF-02 bước 3.

#### Khoá đánh giá
- **Method:** POST · **URL:** `/review-sessions/{reviewSessionId}/lock-judgments` · **Status:** `Complete`

**Input:** path. No request body. Role `Lecturer` **+ Chair của lượt**.
**Output:** `200` · `ReviewSessionStateDto` với `judgmentLockedAt`, `snapshotCount` > 0, **`isIndustryVisible: true`**.
**Notes:** Lỗi riêng `409 JUDGMENTS_ALREADY_LOCKED`, `409 REVIEW_SESSION_NOT_IN_PROGRESS`.
★★ **Endpoint quan trọng nhất của WF-02 (bước 4).** Nó đặt `JudgmentLockedAt`, **chụp `initialValue` của mọi claim** (`snapshotCount`), và **chỉ sau đó** ANL/AI/TRI/Industry mới trả dữ liệu. **Không có đường mở khoá.**

#### Biên bản — đọc
- **Method:** GET · **URL:** `/review-sessions/{reviewSessionId}/minutes` · **Status:** `Partial`

**Input:** path. No request body. Role `Lecturer` + thành viên hội đồng.
**Output:** `200` · `{ entries: [{ id, content, authorUserId, authorFullName, canEdit, rowVersion, createdAt, ... }], ... }`.
**Notes:** ★ **`Partial`: không có kênh realtime.** Không có SignalR hub → **client phải gọi lại endpoint này để thấy dòng của người khác**, nên ngưỡng **2 giây của `NFR-03` CHƯA ĐẠT**. Về REST thì đầy đủ. `canEdit` theo `MinuteEntryRights`: dòng của người khác chỉ `Chair`/`Secretary` sửa được.
★ **Thiếu điều kiện khoá thứ hai**: `IsEditable` chỉ đọc trạng thái lượt, nên **biên bản vẫn ghi được sau khi quyết định của mốc đã `Approved`**. Luật này chỉ siết, nên thiếu nó không mở quyền cho ai.

#### Biên bản — thêm dòng
- **Method:** POST · **URL:** `/review-sessions/{reviewSessionId}/minutes` · **Status:** `Partial`

**Input:** `{ "content": "Hội đồng yêu cầu bổ sung test case biên." }`. Role `Lecturer` + thành viên hội đồng.
**Output:** `201` · `MinuteSetDto` (hoặc dòng mới kèm `rowVersion`).
**Notes:** Lỗi riêng `423 MINUTES_READ_ONLY`. Mỗi dòng có `authorUserId` → quy trách nhiệm từng người. Cùng `Partial` như trên (không realtime).

#### Biên bản — sửa dòng
- **Method:** PATCH · **URL:** `/minutes/{entryId}` · **Status:** `Complete`

**Input:** header **`If-Match: {rowVersion}` BẮT BUỘC**; body `{ "content": "..." }`. Role `Lecturer` + thành viên hội đồng.
**Output:** `200` · dòng sau khi sửa, `rowVersion` mới.
**Notes:** ★★ Lỗi riêng **`428 PRECONDITION_REQUIRED`** (thiếu `If-Match`) và **`409 MINUTE_ENTRY_CONFLICT`** (`rowVersion` lệch — trả về nội dung hiện hành, **không ghi đè**). Đây là `MSG-OBS-02` và là nhánh ngoại lệ đáng demo của WF-02: hai người sửa cùng dòng, người thứ hai bị từ chối và phải nạp lại.
Trên Swagger phải điền header `If-Match` tay — nếu không thì **mọi** request trả `428`.

#### Biên bản — xoá dòng
- **Method:** DELETE · **URL:** `/minutes/{entryId}` · **Status:** `Complete`

**Input:** header **`If-Match: {rowVersion}` BẮT BUỘC**. No request body. Role `Lecturer` + thành viên hội đồng.
**Output:** `204 No Content`.
**Notes:** **Xoá mềm** (giữ dòng để truy vết). Cùng hai mã `428`/`409` như trên.

#### Đóng lượt review
- **Method:** POST · **URL:** `/review-sessions/{reviewSessionId}/close` · **Status:** `Complete`

**Input:** path. No request body. Role `Lecturer` **+ Chair**.
**Output:** `200` · `ReviewSessionStateDto` với `status = "Completed"`.
**Notes:** Lỗi riêng **`409 ATTENDANCE_INCOMPLETE`**, **`409 JUDGMENTS_NOT_LOCKED`** — hai điều kiện bắt buộc, và đây là hai ca ngoại lệ phải demo ở WF-02. `409 SESSION_ALREADY_COMPLETED`.
⚠ **`Completed` không mở lại được.** Lưu ý: `SignDecisionCommandHandler` và `PublishDecisionCommandHandler` chỉ lọc lượt `Status != Cancelled`, **không đòi `Completed`** → về kỹ thuật có thể công bố quyết định trước khi đóng lượt.

---

### 4.9 ANL — Analytics Engine (5 action)

> ★ **`AnalyticsAccess` là chỗ DUY NHẤT hiện thực lớp thứ ba của `NFR-05`** — nó đòi nhóm có
> **ít nhất một** lượt review đã `JudgmentLockedAt`, nếu không thì `403
> FORBIDDEN_BEFORE_JUDGMENT_LOCK` (`BR-31`).

#### Danh mục metric
- **Method:** GET · **URL:** `/metric-definitions` · **Status:** `Complete`

**Input:** No request body. Cần token (`any` — endpoint duy nhất của ANL không có lớp 3).
**Output:** `200` · **6 metric đã seed**: `active_weeks`, `commit_share`, `commit_week_concentration`, `line_coverage`, `owned_path_commit_share`, `pr_review_ratio`, mỗi cái có `provider`, `scope`, `unit`.
**Notes:** Dữ liệu seed → test được ngay. ⚠ **`line_coverage` có `provider = Coverage`/`SonarQube` nhưng KHÔNG có service nào ghi giá trị cho nó** → nó luôn rỗng ở dashboard (§2.2 #6).

#### Đồng bộ repository theo yêu cầu
- **Method:** POST · **URL:** `/teams/{teamId}/repository/sync` · **Status:** `Complete`

**Input:** path `teamId`. No request body. Role `ProgramManager` | `Lecturer`.
**Output:** `200` · `{ commitsIngested, pullRequestsIngested, ... }`.
**Notes:** Lỗi riêng `409 REPOSITORY_NOT_REGISTERED` (**đăng ký ở `POST /teams/{id}/repository` trước**), `409 REPOSITORY_SYNC_TOO_SOON` (**cooldown 10 phút**, `Analytics:OnDemandSyncCooldownMinutes`), `503 ANALYTICS_PROVIDER_UNAVAILABLE` (GitHub lỗi — **ở đây thì ném**, khác với lúc niêm phong).
Trần mỗi lần: 500 commit, 200 PR. ★ **Đây là cách DUY NHẤT nạp dữ liệu Analytics mà không phải chờ job 6 giờ.** Chạy nó trước khi xem dashboard.

#### Snapshot tại commit đã niêm phong
- **Method:** GET · **URL:** `/submissions/{submissionId}/analytics-snapshot` · **Status:** `Complete`

**Input:** path `submissionId`. No request body. Cần token + phân công + **lớp 3**.
**Output:** `200` · `{ ..., metricValues: [{ metricKey, value, scope, studentId, ... }] }`.
**Notes:** Lỗi riêng **`409 ANALYTICS_SNAPSHOT_NOT_AVAILABLE`** — nghĩa là **"đang chụp"**, không phải lỗi: `AnalyticsSnapshotBackgroundService` quét mỗi **5 phút** theo điều kiện *"đã `Sealed` mà chưa có snapshot `Succeeded`"*. Blocker `B8`. `403 FORBIDDEN_BEFORE_JUDGMENT_LOCK` nếu chưa khoá đánh giá.

#### Dashboard của nhóm
- **Method:** GET · **URL:** `/teams/{teamId}/analytics?roundId={int}` · **Status:** `Partial`

**Input:** path `teamId`, query `roundId`. No request body. Cần token + phân công + lớp 3.
**Output:** `200` · `{ weeklyCommits[], studentContributions[], qualityTrend[], ... }`.
**Notes:** ★ **`Partial`: `qualityTrend` LUÔN RỖNG** — nó lọc theo `AnalyticsQueryDefaults.QualityProviders` = `SonarQube` + `Coverage`, mà **không provider nào trong hai cái đó có đường ghi**. `weeklyCommits` và `studentContributions` (provider GitHub) có dữ liệu thật.
`studentContributions` cần sinh viên đã khai `gitHubUsername`, nếu không thì commit không map được về người.

#### Cảnh báo sớm
- **Method:** GET · **URL:** `/teams/{teamId}/early-warnings?roundId={int}` · **Status:** `Complete`

**Input:** path `teamId`, query `roundId`. No request body. Cần token + phân công + lớp 3.
**Output:** `200` · `{ warnings: [{ key, severity, message, ... }] }`.
**Notes:** Tính từ metric đã có → rỗng nếu chưa sync repository.

---

### 4.10 AI — AI Assessment Service (9 action)

> ★★ **Hai khoảng trống khác nhau, đừng lẫn:**
> **(a) `Blocked` ở cấu hình** — `Ai:ApiKey` trống ở mặc định dev → `409 AI_PROVIDER_NOT_CONFIGURED`.
> **(b) `Partial` ở chức năng** — `AiPromptBuilder` dựng prompt chỉ từ `ArtifactTypeCode` + `FileName`
> và truyền **`Excerpt: null`**, nên **LLM không bao giờ nhận nội dung tài liệu**. Khai key thật thì
> run chạy `Succeeded`, nhưng 5/6 check key `ai.*` kết luận trên *tên file*, không trên nội dung.
> **Đọc kết quả AI với đúng nhận thức đó khi test.**
> `AiAccess` mang **bất đối xứng có chủ ý**: GVHD đọc kết quả ngay (`BR-40` đã đóng trụ của họ),
> hội đồng **chỉ thấy `status`** tới khi khoá đánh giá (`BR-31`).
> `AiPromptBuilder.Scrub` là chỗ **DUY NHẤT** lọc email và mã sinh viên trước khi gửi LLM (`NFR-26`).

#### Chạy AI trên một bộ minh chứng
- **Method:** POST · **URL:** `/submissions/{id}/ai-runs` · **Status:** `Blocked`

**Input:** `{ "forceRerun": false }`. Role `Lecturer`.
**Output:** `202` · `AiRunDto` = `{ id, status: "Queued", reused, promptTokens, completionTokens, estimatedCostUsd, ... }`.
**Notes:** ★ Lỗi riêng **`409 AI_PROVIDER_NOT_CONFIGURED`** (blocker `B7` — mặc định dev), `409 AI_DISABLED_FOR_TERM` (setting `ai.enabled` hoặc `PUT /terms/{id}/ai-settings`), `409 AI_SUBMISSION_NOT_SEALED` (**phải niêm phong trước**), `409 AI_RUN_IN_PROGRESS`, `409 AI_BUDGET_EXCEEDED` (`Ai:RoundTokenBudget` = 2 000 000), `409 AI_NO_CHECKS_IN_FRAMEWORK` (framework không có claim source nào dùng check key `ai.*`).
`reused = true` nghĩa là dùng lại kết quả cũ (không tiêu token) — `forceRerun: true` để buộc chạy lại.
**Nhánh `BR-34` đáng demo:** không có key / LLM timeout / JSON sai → run `Failed`, observation `Unavailable`, **claim vẫn được triangulate bằng hai trụ còn lại, không bị phạt.**

#### Danh sách AI run của một bộ
- **Method:** GET · **URL:** `/submissions/{id}/ai-runs` · **Status:** `Complete`

**Input:** path `id`. No request body. Role `Lecturer`.
**Output:** `200` · mảng `AiRunDto`.
**Notes:** Hội đồng chưa khoá đánh giá chỉ thấy `status`.

#### Chi tiết AI run
- **Method:** GET · **URL:** `/ai-runs/{id}` · **Status:** `Complete`

**Input:** path `id`. No request body. Role `Lecturer`.
**Output:** `200` · `AiRunDto` với `status` ∈ `Queued`|`Running`|`Succeeded`|`Failed`, số token và `estimatedCostUsd`.
**Notes:** **Endpoint poll.** Model mặc định `claude-sonnet-5-5`, `MaxTokensPerRun` 64 000, timeout 120 giây.

#### Kết quả claim do AI tính
- **Method:** GET · **URL:** `/ai-runs/{id}/claim-results` · **Status:** `Complete`

**Input:** path `id`. No request body. Role `Lecturer` + **lớp 3 nếu là thành viên hội đồng**.
**Output:** `200` · mảng `{ claimDefinitionId, isAiGenerated, level|yesNo|number, ... }`.
**Notes:** ★ **`403 FORBIDDEN_BEFORE_JUDGMENT_LOCK`** khi hội đồng gọi trước khi khoá (`BR-31`) — GVHD **không** bị chặn. 6 check key: `ai.usecase_transaction_count`, `ai.usecase_code_found`, `ai.srs_product_match`, `ai.sdd_code_match`, `ai.test_report_credibility`, `ai.report_language_english`.

#### Nhận định của AI
- **Method:** GET · **URL:** `/ai-runs/{id}/findings` · **Status:** `Complete`

**Input:** path `id`. No request body. Role `Lecturer` + lớp 3 nếu là hội đồng.
**Output:** `200` · mảng `{ id, status: "Open"|"Confirmed"|"Dismissed", title, detail, ... }`.
**Notes:** Cùng cơ chế chặn `BR-31`. Hiện cả ở `aiFindings` của `GET /submissions/{id}/dossier`.

#### Xác nhận một nhận định của AI
- **Method:** POST · **URL:** `/ai-findings/{id}/confirm` · **Status:** `Complete`

**Input:** `{ "note": "Đúng, use case UC-07 không có code" }` (tuỳ chọn). Role `Lecturer`.
**Output:** `200` · `AiFindingDto` với `status = "Confirmed"`.
**Notes:** Lỗi riêng `409 AI_FINDING_ALREADY_REVIEWED`. Đây là WF-02 bước 6.

#### Bỏ một nhận định của AI
- **Method:** POST · **URL:** `/ai-findings/{id}/dismiss` · **Status:** `Complete`

**Input:** `{ "note": "AI đọc sai file" }` (tuỳ chọn). Role `Lecturer`.
**Output:** `200` · `AiFindingDto` với `status = "Dismissed"`.
**Notes:** `409 AI_FINDING_ALREADY_REVIEWED`. ★ **`Open` không ảnh hưởng kết luận** — hội đồng phải xử lý từng nhận định.

#### Cấu hình AI của kỳ — đọc
- **Method:** GET · **URL:** `/terms/{id}/ai-settings` · **Status:** `Complete`

**Input:** path `id`. No request body. Role `Admin`.
**Output:** `200` · `{ aiEnabled, providerConfigured, dataSentToProvider, dataNeverSent }`.
**Notes:** ★ **Gọi endpoint này ĐẦU TIÊN khi test AI** — `providerConfigured = false` giải thích luôn mọi `409 AI_PROVIDER_NOT_CONFIGURED`. `dataSentToProvider`/`dataNeverSent` là phần minh bạch của `NFR-26`.

#### Cấu hình AI của kỳ — ghi
- **Method:** PUT · **URL:** `/terms/{id}/ai-settings` · **Status:** `Complete`

**Input:** `{ "aiEnabled": false }`. Role `Admin`.
**Output:** `200` · `TermAiSettingsDto`.
**Notes:** Tắt ở đây → `409 AI_DISABLED_FOR_TERM`. Cách demo nhánh `BR-34` mà không cần sửa config.

---

### 4.11 TRI — Triangulation và quyết định (25 action)

> ★ **`DecisionWriteGuard` là cửa DUY NHẤT** ép `BR-28` (kết luận không được tốt hơn gợi ý),
> `BR-32` (claim bắt buộc chưa chốt thì không gửi duyệt), `BR-35` (kết luận cá nhân không tốt hơn
> nhóm), `BR-09` (mọi thành viên hội đồng phải ký). **Tất cả ép ở server, không phải ẩn ở UI.**
> `ClaimResults` do `ClaimResultRecomputeBackgroundService` ghi — **5 phút một lần, không trigger được.**

#### Ma trận claim × nguồn
- **Method:** GET · **URL:** `/review-sessions/{id}/triangulation-matrix` · **Status:** `Complete`

**Input:** path `id`. No request body. Cần token + phân công.
**Output:** `200` · `{ rows: [{ claimCode, cells: [{ source, value, masked, ... }], result }], industryMasked, conflictCount, pendingCount }`.
**Notes:** ★ **`industryMasked = true` và `cells[].masked = true` khi hội đồng gọi trước `lock-judgments`** (`TriangulationAccess.IndustryMasked => IsCouncilMember && JudgmentLockedAt is null`). `pendingCount > 0` thường nghĩa là job recompute **chưa chạy** — chờ 5 phút. Đây là WF-02 bước 5–6.

#### Danh sách kết quả claim
- **Method:** GET · **URL:** `/review-sessions/{id}/claim-results?status={string}` · **Status:** `Complete`

**Input:** path `id`, query `status` (`Pending`|`SingleSource`|`Consistent`|`Conflict`|`Resolved`). No request body. Cần token + phân công.
**Output:** `200` · mảng `{ id, claimDefinitionId, claimCode, status, verdict, finalValue, finalValueSource, rowVersion, ... }`.
**Notes:** `verdict` ∈ `Met`|`NeedsRevision`|`NotMet`. ★ **Nguồn `claimResultId` + `rowVersion`** cho `resolve`. Lọc `?status=Conflict` để biết còn phải xử lý gì.

#### Giải quyết một xung đột
- **Method:** POST · **URL:** `/claim-results/{id}/resolve` · **Status:** `Complete`

**Input:** `{ "rowVersion": "AAAAAAAAB9E=", "level": "NeedsRevision", "yesNo": null, "number": null, "note": "Hội đồng chọn theo bằng chứng demo" }`. Role `Lecturer` + thành viên hội đồng.
**Output:** `200` · `ClaimResultDto` với `status = "Resolved"`, `finalValueSource = "Council"`.
**Notes:** Lỗi riêng `409 CLAIM_RESULT_NOT_IN_CONFLICT`, `400 RESOLUTION_VALUE_OUT_OF_RANGE`, `409 CONFLICT` (`rowVersion` lệch).
★ **`rowVersion` nằm trong BODY ở đây, không ở header `If-Match`** (khác với `/minutes/{id}`). `note` **bắt buộc**. Đây là WF-02 bước 6.

#### Kết luận gợi ý
- **Method:** GET · **URL:** `/review-sessions/{id}/suggested-outcome` · **Status:** `Complete`

**Input:** path `id`. No request body. Role `Lecturer` + thành viên hội đồng.
**Output:** `200` · `{ suggestedOutcome, ceilingClaimCodes[], unsettledMandatoryClaimCodes[], unsettledBlocksApproval, students: [{ studentId, suggestedOutcome, ceilingClaimCodes[] }] }`.
**Notes:** ★ **Endpoint chẩn đoán số 1 của WF-03.** `ceilingClaimCodes` liệt kê **chính xác claim nào tạo ra mức trần** đó. `unsettledBlocksApproval = true` → `submit-for-approval` sẽ `409 MANDATORY_CLAIMS_UNSETTLED` (`BR-32`).
Thứ tự kết luận: `Pass` < `PassWithRevisions` < `RetakeDefense2` < `Redo`. Đây là WF-03 bước 1 (`BR-28`, `BR-35`).

#### Điểm bảo vệ — đọc
- **Method:** GET · **URL:** `/review-sessions/{id}/defense-scores` · **Status:** `Blocked`

**Input:** path `id`. No request body. Role `Lecturer` + thành viên hội đồng.
**Output:** `200` · `{ students: [{ studentId, cells: [{ scoreComponentId, scorerUserId, score, note }] }], seesAllScorers, missingCellCount }`.
**Notes:** Lỗi riêng `409 OUTCOME_MODE_NOT_SCORE_MATRIX`. ★ **`Blocked` vì blocker `B2`**: mốc `ScoreMatrix` cần framework `SE-DEFENSE-1.2` có `score-components`, mà nó **không được seed**. `seesAllScorers = false` nghĩa là người gọi chỉ thấy điểm của chính mình.

#### Điểm bảo vệ — ghi
- **Method:** PUT · **URL:** `/review-sessions/{id}/defense-scores` · **Status:** `Blocked`

**Input:** `{ "scores": [{ "scoreComponentId": 1, "studentId": 5, "score": 8.0, "note": null }] }`. Role `Lecturer` + thành viên hội đồng.
**Output:** `200` · `DefenseScoreMatrixDto`.
**Notes:** Lỗi riêng `400 DEFENSE_SCORE_OUT_OF_RANGE` (so với `maxScore`), `409 SCORE_COMPONENT_NOT_IN_FRAMEWORK`, `400 SCORE_COMPONENT_SCOPE_MISMATCH` (`Team` vs `Individual`), `409 OUTCOME_MODE_NOT_SCORE_MATRIX`. Cùng blocker `B2`.

#### Điểm bảo vệ — tổng hợp
- **Method:** GET · **URL:** `/review-sessions/{id}/defense-scores/aggregate` · **Status:** `Blocked`

**Input:** path `id`. No request body. Role `Lecturer` | `ProgramManager`.
**Output:** `200` · `{ students: [...], componentAverages: [...], ... }` theo công thức `DEF-AGG/v1`.
**Notes:** Lỗi riêng `409 DEFENSE_SCORES_INCOMPLETE` (còn ô trống), `409 PASS_THRESHOLD_NOT_CONFIGURED` (**`framework.passScoreThreshold` chưa khai** — Report 3 §5.4 #3 chờ GVHD chốt), `409 OUTCOME_MODE_NOT_SCORE_MATRIX`.

#### Quyết định của mốc — đọc
- **Method:** GET · **URL:** `/review-sessions/{id}/decision` · **Status:** `Complete`

**Input:** path `id`. No request body. Cần token + phân công.
**Output:** `200` · `DecisionDto` = `{ id, status, suggestedOutcome, finalOutcome, effectiveOutcome, outcomeNote, revisionDueAt, publishedAt, publishedLate, councilMemberCount, studentOutcomes[], approvals[], actionItems[] }`.
**Notes:** ⚠ Route **tuyệt đối** `/api/v1/review-sessions/{id}/decision`, nhưng controller là `DecisionsController` → trên Swagger nó nằm ở nhóm *Decisions*. `404 NOT_FOUND` nếu chưa tạo.
★ **`effectiveOutcome` ≠ `finalOutcome`**: `BR-30` có thể hạ `effectiveOutcome` xuống `Redo` tự động khi action item bắt buộc không được xác minh đúng hạn.

#### Tạo quyết định
- **Method:** POST · **URL:** `/review-sessions/{id}/decision` · **Status:** `Complete`

**Input:** path `id`. No request body. Role `Lecturer` + thành viên hội đồng.
**Output:** `201` · `DecisionDto` với `status = "Draft"` và `suggestedOutcome` đã tính.
**Notes:** Lỗi riêng `409 DECISION_ALREADY_EXISTS`, `409 OUTCOME_MODE_NOT_CLAIM_CEILING` / `OUTCOME_MODE_NOT_SCORE_MATRIX` tuỳ mốc.
★ **Mốc Review 1/2 có `OutcomeMode = None` → KHÔNG có quyết định** (`BR-27`). Muốn test WF-03 thì phải dùng mốc `EligibilityCommittee` (`ClaimCeiling`) hoặc `DefenseCommittee` (`ScoreMatrix`). Đây là WF-03 bước 2.

#### Sửa quyết định
- **Method:** PATCH · **URL:** `/decisions/{id}` · **Status:** `Complete`

**Input:** `{ "finalOutcome": "PassWithRevisions", "outcomeNote": "Cần bổ sung test case", "revisionDueAt": "2026-12-20T17:00:00Z", "studentOutcomes": [{ "studentId": 5, "finalOutcome": "PassWithRevisions", "outcomeNote": null }] }`.
Role `Lecturer` + thành viên hội đồng.
**Output:** `200` · `DecisionDto`.
**Notes:** ★★ **Bốn lỗi phải test, cả bốn ép ở server bởi `DecisionWriteGuard`:**
**`409 OUTCOME_BETTER_THAN_SUGGESTED`** (`BR-28` → `MSG-TRI-02` — demo bằng cách gọi API trực tiếp, không qua UI);
**`400 OUTCOME_NOTE_REQUIRED`** (kết luận **xấu hơn** gợi ý mà thiếu `outcomeNote` → `MSG-TRI-03`);
**`409 STUDENT_OUTCOME_BETTER_THAN_TEAM`** (`BR-35`);
**`409 REVISION_PLAN_REQUIRED`** (`PassWithRevisions` mà thiếu `revisionDueAt` hoặc thiếu ≥ 1 action item `Mandatory`).
Thêm `409 DECISION_NOT_EDITABLE` (không còn `Draft`).

#### Thêm action item
- **Method:** POST · **URL:** `/decisions/{id}/action-items` · **Status:** `Complete`

**Input:** `{ "priority": "Mandatory", "title": "Bổ sung test case biên", "description": null, "claimDefinitionId": 7, "dueAt": "2026-12-20T17:00:00Z" }`. Role `Lecturer` + thành viên hội đồng.
**Output:** `201` · `ActionItemDto` với `status = "Open"`.
**Notes:** `priority` ∈ `Mandatory` | `Recommended`. ★ `PassWithRevisions` cần **≥ 1 item `Mandatory`**, nếu không thì `submit-for-approval` trả `409 REVISION_PLAN_REQUIRED`.

#### Gửi quyết định đi duyệt
- **Method:** POST · **URL:** `/decisions/{id}/submit-for-approval` · **Status:** `Complete`

**Input:** path `id`. No request body. Role `Lecturer` + thành viên hội đồng.
**Output:** `200` · `DecisionDto` với `status = "PendingApproval"`.
**Notes:** ★★ Lỗi riêng **`409 MANDATORY_CLAIMS_UNSETTLED`** (`BR-32` → `MSG-TRI-01` — claim bắt buộc còn `Pending`/`Conflict`; xem `unsettledMandatoryClaimCodes` của `suggested-outcome`), `409 STUDENT_OUTCOMES_INCOMPLETE` (thiếu kết luận của một sinh viên), `409 REVISION_PLAN_REQUIRED`, `409 DECISION_STATUS_INVALID`. Đây là WF-03 bước 3.

#### Ký duyệt quyết định
- **Method:** POST · **URL:** `/decisions/{id}/approve` · **Status:** `Complete`

**Input:** path `id`. No request body. Role `Lecturer` + thành viên hội đồng.
**Output:** `200` · `DecisionDto`; khi **đủ** chữ ký → `status = "Approved"`.
**Notes:** ★ **`BR-09`: MỌI thành viên hội đồng phải ký.** `councilMemberCount` là **mẫu số đếm từ hội đồng**, không từ số chữ ký đã có (`DecisionWriteGuard.CountCouncilMembersAsync`) → **phải đăng nhập lần lượt từng thành viên**. Lỗi riêng `409 DECISION_ALREADY_SIGNED`, `409 DECISION_STATUS_INVALID`. WF-03 bước 4.

#### Từ chối quyết định
- **Method:** POST · **URL:** `/decisions/{id}/reject` · **Status:** `Complete`

**Input:** `{ "comment": "Kết luận chưa phản ánh lỗi ShowStopper" }`. Role `Lecturer` + thành viên hội đồng.
**Output:** `200` · `DecisionDto` về `status = "Draft"`.
**Notes:** Lỗi riêng `400 REJECTION_COMMENT_REQUIRED`.
★★ **Ca đáng demo nhất của WF-03:** một người từ chối → `ClearSignaturesAsync` **xoá SẠCH mọi chữ ký** và quyết định về `Draft`, **nhưng giữ dòng từ chối**. Phải ký lại từ đầu.

#### Công bố quyết định
- **Method:** POST · **URL:** `/decisions/{id}/publish` · **Status:** `Complete`

**Input:** path `id`. No request body. Role `Lecturer` + thành viên hội đồng.
**Output:** `200` · `DecisionDto` với `status = "Published"`, `publishedAt`, `publishedLate`.
**Notes:** Lỗi riêng `409 DECISION_STATUS_INVALID` (chưa `Approved`).
★ **`publishedLate = true`** khi quá cửa sổ công bố (`DecisionPublishHours`, mặc định 48 — `BR-29`): **cảnh báo PM, KHÔNG chặn**.
★ **Việc này sinh biên bản/phiếu sửa, gửi thông báo `DecisionPublished`, và công bố quyết định Review 2 sẽ ĐÓNG BĂNG danh sách demo workflow của nhóm** (`BR-26`, `FR-REG-09`). Sau đó `GET /me/results` của sinh viên mới có dữ liệu (`BR-23`). WF-03 bước 5.

#### Biên bản của quyết định
- **Method:** GET · **URL:** `/decisions/{id}/minutes-document` · **Status:** `Complete`

**Input:** path `id`. No request body. Cần token + phân công.
**Output:** `200` · `{ decisionId, teamCode, roundName, status, publishedAt, minutes, revisionSheet, finalOutcome, effectiveOutcome, revisionDueAt, frameworkVersion }`.
**Notes:** `minutes` và `revisionSheet` là **văn bản đã dựng**, có thể `null` nếu chưa công bố. **Trả JSON, không phải file.**

#### Phiếu điểm của quyết định
- **Method:** GET · **URL:** `/decisions/{id}/score-sheet` · **Status:** `Blocked`

**Input:** path `id`. No request body. Cần token + phân công.
**Output:** `200` · `DefenseScoreAggregateDto` (cùng DTO với `/defense-scores/aggregate`).
**Notes:** Chỉ có nghĩa với mốc `ScoreMatrix` → cùng blocker `B2`. `409 OUTCOME_MODE_NOT_SCORE_MATRIX` với mốc `ClaimCeiling`.

#### Sửa action item
- **Method:** PATCH · **URL:** `/action-items/{id}` · **Status:** `Complete`

**Input:** các field của `CreateActionItemRequest`. Role `Lecturer`.
**Output:** `200` · `ActionItemDto`.
**Notes:** Chỉ sửa được khi quyết định còn `Draft` (`409 DECISION_NOT_EDITABLE`).

#### Xoá action item
- **Method:** DELETE · **URL:** `/action-items/{id}` · **Status:** `Complete`

**Input:** path `id`. No request body. Role `Lecturer`.
**Output:** `204 No Content`.
**Notes:** `409 DECISION_NOT_EDITABLE`. Xoá item `Mandatory` cuối cùng của `PassWithRevisions` → `submit-for-approval` lại `409 REVISION_PLAN_REQUIRED`.

#### Nhóm trả lời action item
- **Method:** POST · **URL:** `/action-items/{id}/responses` · **Status:** `Complete`

**Input:** `{ "response": "Đã bổ sung 12 test case biên", "responseArtifactId": 42 }`. Role `Student` **+ leader**.
**Output:** `200` · `ActionItemDto` với `status = "Submitted"`.
**Notes:** Lỗi riêng `409 ACTION_ITEM_NOT_OPEN_FOR_RESPONSE`, `409 ACTION_ITEM_PAST_DUE`. `responseArtifactId` lấy từ `GET /submissions/{id}/artifacts`.

#### GVHD xác minh action item
- **Method:** POST · **URL:** `/action-items/{id}/verify` · **Status:** `Complete`

**Input:** `{ "note": "Đã kiểm, đạt" }` (tuỳ chọn). Role `Lecturer`.
**Output:** `200` · `ActionItemDto` với `status = "Verified"`.
**Notes:** Lỗi riêng `409 ACTION_ITEM_NOT_SUBMITTED`. ★ **Item `Mandatory` KHÔNG được `Verified` tới `revisionDueAt` → `RevisionFollowUpBackgroundService` (15 phút) hạ `effectiveOutcome` của nhóm VÀ mọi sinh viên xuống `Redo`** (`BR-30`, `FR-TRI-10`) — **không trigger được từ Swagger**. WF-03 ngoại lệ cuối.

#### GVHD từ chối action item
- **Method:** POST · **URL:** `/action-items/{id}/reject` · **Status:** `Complete`

**Input:** `{ "note": "Test case chưa bao phủ trường hợp null" }`. Role `Lecturer`.
**Output:** `200` · `ActionItemDto` với `status = "Rejected"`.
**Notes:** Lỗi riêng `400 VERIFICATION_NOTE_REQUIRED` — `note` **bắt buộc** khi từ chối.

#### Ứng viên chuyển tiếp sang bảo vệ lần 2
- **Method:** GET · **URL:** `/rounds/{roundId}/carry-over-candidates` · **Status:** `Complete`

**Input:** path `roundId`. No request body. Role `ProgramManager`.
**Output:** `200` · mảng ứng viên kèm hạng mục phải làm lại.
**Notes:** Lỗi riêng `409 ROUND_NOT_SECOND_DEFENSE` (**mốc phải là `SecondDefense`**), `409 SOURCE_DECISION_NOT_PUBLISHED`, `409 NO_CARRY_OVER_CANDIDATES`.
⚠ **Report 3 §5.4 #7 còn mở**: `SourceRoundId` hiện trỏ **một** mốc nguồn trong khi Council 2 nhận hạng mục từ **hai** mốc.

#### Danh sách hạng mục đã chuyển tiếp
- **Method:** GET · **URL:** `/rounds/{roundId}/carry-overs` · **Status:** `Complete`

**Input:** path `roundId`. No request body. Role `ProgramManager` | `Lecturer`.
**Output:** `200` · mảng `CarryOverDto`.
**Notes:** —

#### Tạo hạng mục chuyển tiếp
- **Method:** POST · **URL:** `/rounds/{roundId}/carry-overs` · **Status:** `Complete`

**Input:** `{ "items": [{ "sourceDecisionId": 12, "studentId": null, "itemKind": "Claim", "itemCode": "B3", "reason": "..." }] }` — `itemKind` ∈ `Claim` | `ScoreComponent`. Role `ProgramManager`.
**Output:** `201` · mảng `CarryOverDto`.
**Notes:** Lỗi riêng `409 CARRY_OVER_ALREADY_EXISTS`, `409 SOURCE_DECISION_NOT_PUBLISHED`, `409 ROUND_NOT_SECOND_DEFENSE`.

---

### 4.12 RPT — Báo cáo (8 action)

> `/rounds/{id}/progress` (`FR-RPT-01`) ở §4.3; `/me/results` và 4 action thông báo
> (`FR-RPT-03`, `FR-RPT-04`) ở §4.2. Hai lần xuất dưới đây dùng chung `GeneratedReports` +
> `IGeneratedReportStore` qua `ReportJobRunner`.

#### Xuất tổng hợp mốc — tạo job
- **Method:** POST · **URL:** `/reports/round-summary` · **Status:** `Complete`

**Input:** `{ "roundId": 3, "format": "Xlsx" }` (`Xlsx` | `Csv`, mặc định `Xlsx`). Role `ProgramManager`.
**Output:** `202` · `{ id, status: "Queued", ... }`.
**Notes:** Chạy trên `BackgroundJobQueue` → poll `GET /reports/round-summary/{id}`.

#### Xuất tổng hợp mốc — danh sách
- **Method:** GET · **URL:** `/reports/round-summary?page=1&pageSize=20` · **Status:** `Complete`

**Input:** query `page`, `pageSize`. Role `ProgramManager`.
**Output:** `200` · mảng `GeneratedReportDto` + `meta.pagination`.
**Notes:** —

#### Xuất tổng hợp mốc — trạng thái
- **Method:** GET · **URL:** `/reports/round-summary/{id}` · **Status:** `Complete`

**Input:** path `id`. No request body. Role `ProgramManager`.
**Output:** `200` · `{ id, status, ... }`.
**Notes:** **Endpoint poll.**

#### Xuất tổng hợp mốc — tải file
- **Method:** GET · **URL:** `/reports/round-summary/{id}/file` · **Status:** `Complete`

**Input:** path `id`. No request body. Role `ProgramManager`.
**Output:** `200` · **file thật**, không có envelope.
**Notes:** Lỗi riêng `409 REPORT_NOT_READY`, `409 REPORT_FAILED`.

#### Bộ dữ liệu nghiên cứu — tạo job
- **Method:** POST · **URL:** `/reports/research-dataset` · **Status:** `Complete`

**Input:** `{ "termId": 1, "roundId": null, "format": "Csv" }`. Role `ProgramManager`.
**Output:** `202` · `ReportJobDto`.
**Notes:** ★ Chỉ gồm người đã bật `researchConsent` (`FR-USR-05`). **Report 3 §5.4 #11 còn mở**: cách ẩn danh id của bộ dữ liệu chưa chốt.

#### Bộ dữ liệu nghiên cứu — danh sách
- **Method:** GET · **URL:** `/reports/research-dataset?page=1&pageSize=20` · **Status:** `Complete`

**Input:** query `page`, `pageSize`. Role `ProgramManager`.
**Output:** `200` · mảng + `meta.pagination`.
**Notes:** —

#### Bộ dữ liệu nghiên cứu — trạng thái
- **Method:** GET · **URL:** `/reports/research-dataset/{id}` · **Status:** `Complete`

**Input:** path `id`. No request body. Role `ProgramManager`.
**Output:** `200` · `{ id, status, ... }`.
**Notes:** —

#### Bộ dữ liệu nghiên cứu — tải file
- **Method:** GET · **URL:** `/reports/research-dataset/{id}/file` · **Status:** `Complete`

**Input:** path `id`. No request body. Role `ProgramManager`.
**Output:** `200` · **file thật**, không có envelope.
**Notes:** `409 REPORT_NOT_READY` / `REPORT_FAILED`.

---

### 4.13 DevTools — ⚠ CHỈ DÙNG Ở DEV (9 action)

> **Mặc định TẮT** (`DevTools:Enabled`), **luôn tắt ở Production**, trả `404` khi tắt, **ẩn khỏi
> Swagger**, toàn bộ là `Admin` + `[DevToolsGate]`. Phải gỡ trước khi nộp —
> `docs/dev-only-crud-endpoints.md`. **Nó là cách thực tế nhất để gỡ hai vòng lặp chết §1.7 và
> blocker `B6`.** CRUD thô theo EF metadata trên **cả 71 bảng** → **bỏ qua validator, guard và
> quy tắc nghiệp vụ**, nên dữ liệu tạo bằng nó có thể không hợp lệ về nghiệp vụ.

| # | Method | URL | Việc |
| --- | --- | --- | --- |
| 1 | GET | `/dev/entities` | Liệt kê 71 entity |
| 2 | GET | `/dev/entities/{entity}/schema` | Cột, kiểu, khoá của một entity |
| 3 | GET | `/dev/entities/{entity}` | Danh sách dòng |
| 4 | GET | `/dev/entities/{entity}/{id}` | Một dòng |
| 5 | POST | `/dev/entities/{entity}` | Thêm dòng |
| 6 | PATCH | `/dev/entities/{entity}/{id}` | Sửa dòng — **dùng để đặt `Submissions.LockAt` về quá khứ** |
| 7 | DELETE | `/dev/entities/{entity}/{id}` | Xoá dòng |
| 8 | DELETE | `/dev/entities/{entity}/all` | Xoá cả bảng |
| 9 | POST | `/dev/reset` | Xoá sạch dữ liệu |

**Status:** `Complete` · **Notes:** không đi qua `AuditLogs` interceptor như đường nghiệp vụ nên
đừng dùng nó để kiểm `NFR-13`.

---

## PHẦN 5 — Map 3 Demo Workflow có sẵn vào API

Tên workflow, số bước và thứ tự bước **giữ nguyên** theo
`docs/TriAssess_Demo_Workflows_WF01-WF03.md`. Không thêm, không đổi, không thiết kế lại.

> **Lưu ý trước khi đọc:** bản tự nhận xét Review 2 (`D-01`…`D-05`) được trích trong chính file
> workflow nói rằng *"chỉ WF-01 demo được"*, `ObservationsController`/`TriangulationController`
> không tồn tại, thiếu `ClaimResults`/`MilestoneDecisions`/`DecisionApprovals`/`ActionItems`.
> **Đối chiếu với source code hôm nay: nhận xét đó đã lạc hậu.** Mọi controller và bảng đó đều
> tồn tại; có 5 background job định kỳ chứ không phải 1. **Chỉ còn một mục của nó vẫn đúng: SignalR
> hub thật sự chưa có.** Đây cũng là câu trả lời cho *Open item #2* của file workflow.

---

### 5.1 WF-01 · Nộp và niêm phong bộ minh chứng của nhóm

**Điều kiện trước:** nhóm đã có lịch review · mốc ở `Submission` · repository đã đăng ký (`FR-EVD-07`).

| Bước | Hành động nghiệp vụ | API cần | Trạng thái | Test trên Swagger? | Ghi chú |
| --- | --- | --- | --- | --- | --- |
| 1 | Leader upload tài liệu kèm tag; hệ thống lưu SHA-256, đánh `version = max+1` theo tag | `POST /rounds/{roundId}/teams/{teamId}/submission/artifacts` | `Complete` | **Có** (multipart) | `FR-EVD-01`, `BR-17`. ★ **`409 SUBMISSION_WINDOW_NOT_OPEN` nếu bỏ qua SCH** — dòng `Submissions` do `POST /schedule-runs/{id}/apply` sinh |
| 2 | Leader bấm Finalize; hệ thống **cảnh báo** tag thiếu nhưng **không chặn** | `POST /submissions/{id}/finalize` *(đọc `missingRequiredTags` ở `GET /rounds/{r}/teams/{t}/submission`)* | `Complete` | **Có** | `FR-EVD-04`, `MSG-EVD-03`. `Draft` → `Finalized`. Mốc **không tự có tag bắt buộc** → phải khai `PUT /rounds/{id}/required-artifact-types` trước, nếu không thì không có gì để cảnh báo |
| 3 | Leader bấm Unfinalize để nộp thêm trước `LockAt`; mốc finalize bị xoá và ghi audit | `POST /submissions/{id}/unfinalize` | `Complete` | **Có** | `FR-EVD-08`. Về `Draft`. Kiểm audit bằng `GET /audit-logs` |
| 4 | Tại `LockAt`, job quét mọi nhóm đã có lịch và **tự chốt** các bộ còn `Draft`, đặt cờ tự chốt | *(không có endpoint)* `SubmissionSealingService` | `Complete` | **KHÔNG** | `FR-EVD-05`. `BackgroundService` + `PeriodicTimer`, **5 phút** (`Sealing:IntervalMinutes`), công tắc `Sealing:Enabled`. Điều kiện truy vấn: `Status != Sealed && LockAt != null && LockAt <= now`, batch 100. **Không có endpoint trigger** |
| 5 | Job khoá bản mới nhất mỗi tag và chụp SHA của HEAD nhánh mặc định | *(cùng job)* + `TryCaptureCommitShaAsync` → `IGitHubRepositoryClient` | `Partial` | **KHÔNG** | `BR-18`. `Finalized` → `Sealed`. ★ **Dùng PAT tĩnh, chưa GitHub App** (`FR-EVD-07`) → `commitSha` là `null` nếu repo riêng tư mà token không có quyền. **Lỗi GitHub KHÔNG chặn niêm phong** (`NFR-10`) |
| 6 | Job kích hoạt snapshot analytics tại commit đã niêm phong và dựng hồ sơ minh chứng; Internal thành chỉ đọc | *(không có endpoint)* `AnalyticsSnapshotBackgroundService`; đọc bằng `GET /submissions/{id}/analytics-snapshot` và `GET /submissions/{id}/dossier` | `Complete` | **Một phần** — đọc được, **không kích hoạt được** | `BR-40`. Snapshot là **job riêng 5 phút**, không phải đẩy việc từ `SubmissionSealer` → `409 ANALYTICS_SNAPSHOT_NOT_AVAILABLE` nghĩa là *đang chụp*. **Hồ sơ minh chứng dựng LÚC ĐỌC**, có ngay. Sau bước này `PUT .../internal-judgments` trả `423 OBSERVATION_SEALED` |
| 7 | Hội đồng mở bộ minh chứng và **chỉ thấy bản đã niêm phong** | `GET /submissions/{id}/dossier` · `GET /submissions/{id}/artifacts` · `GET /rounds/{r}/teams/{t}/submission` | `Complete` | **Có** | `BR-24`. Kiểm bằng `isFinal` (đóng băng ở `sealedAt`) vs `isLatest`. Phần Industry bị che tới `lock-judgments` (`isIndustryMasked`) |

**Nhánh ngoại lệ của WF-01 — đều có đường code:**

| Ngoại lệ | Hành vi thật trong code | Test được? |
| --- | --- | --- |
| Upload/finalize/unfinalize sau `LockAt` → `MSG-EVD-01` | `SubmissionWriteGuard.EnsureBeforeLockAt` → `409 SUBMISSION_LOCK_PASSED` | **Có** |
| Thiếu tag bắt buộc → niêm phong `isIncomplete`, nhóm **giữ slot**, Industry thất bại | `SealOneAsync`: `isIncomplete = submittedTags.Count == 0 \|\| requiredTags.Except(submittedTags).Any()` | **Có** (cần khai tag bắt buộc trước) |
| GitHub lỗi lúc niêm phong → **vẫn niêm phong**, không chặn (`NFR-10`) | `TryCaptureCommitShaAsync` trả `null`, `SealOneAsync` tiếp tục | **Có** (đăng ký repo không tồn tại) |
| Job khởi động lại giữa đợt → idempotent | Điều kiện `LockAt <= now` + transaction `Serializable` từng bộ, kiểm lại `IsSealed` trong transaction | **Có** (khởi động lại app) |
| Sai định dạng hoặc > 50 MB → `MSG-EVD-02` | `415 UNSUPPORTED_MEDIA_TYPE` / `400 ARTIFACT_SIGNATURE_MISMATCH` / `413 PAYLOAD_TOO_LARGE` | **Có** |
| Nhóm chỉ còn lượt `Cancelled` | `skippedCancelledCount`, **không niêm phong** | **Có** |

**Bước đầu tiên ngăn WF-01 chạy hết:** **không có bước nào thiếu đường code.**
Trở ngại là **vận hành, không phải chức năng**: bước 4–6 là job nền, **không gọi được từ Swagger**,
và `LockAt` là mốc tuyệt đối theo `BR-18`. Muốn chạy hết trong một buổi phải đặt ngày review ở quá
khứ (`POST /rounds/{id}/time-slots`), hoặc sửa `Submissions.LockAt` qua DevTools/SQL, rồi chờ ≤ 5 phút.

---

### 5.2 WF-02 · Chấm phiên hội đồng theo cơ chế khoá phán quyết rồi mở bằng chứng công cụ

**Điều kiện trước:** bộ minh chứng đã `Sealed` (hết WF-01) · người gọi là thành viên hội đồng của lượt.

| Bước | Hành động nghiệp vụ | API cần | Trạng thái | Test trên Swagger? | Ghi chú |
| --- | --- | --- | --- | --- | --- |
| 1 | Chair mở phiên; hệ thống kiểm bộ minh chứng `Sealed` và người mở là thành viên hội đồng | `POST /review-sessions/{id}/open` | `Complete` | **Có** | `UC-05`. `Scheduled` → `InProgress`. `409 SUBMISSION_NOT_SEALED` nếu job niêm phong chưa chạy. Lớp 2 qua `EnsureCouncilMemberOfSessionAsync` |
| 2 | Secretary/Reviewer ghi điểm danh, kết quả demo theo workflow và theo use case (gồm **3 use case chọn ngẫu nhiên**), lỗi ở `Minor`/`LogicError`/`ShowStopper` | `PUT /review-sessions/{id}/attendance` · `PUT /review-sessions/{id}/demo-results` · `POST`/`PATCH`/`DELETE /review-sessions/{id}/demo-issues` | `Complete` | **Có** | `FR-OBS-04`, `05`, `06`. 3 use case ngẫu nhiên ở `transactionCheckUseCaseIds` của `GET .../demo-results` |
| 3 | Thành viên ghi phán quyết External theo từng claim **và viết biên bản đồng thời trên một màn hình**, mỗi dòng ghi tên người viết, **đồng bộ trong 2 giây** | `PUT /review-sessions/{id}/external-judgments` · `GET`/`POST /review-sessions/{id}/minutes` · `PATCH`/`DELETE /minutes/{entryId}` (+ `If-Match`) | **`Partial`** | **Một phần** | ★★ **ĐÂY LÀ BƯỚC ĐẦU TIÊN NGĂN WF-02 CHẠY ĐÚNG ĐẶC TẢ.** Ghi/sửa/xoá biên bản qua REST **đầy đủ**, mỗi dòng có `authorUserId` + `rowVersion`, chống ghi đè bằng `If-Match`. **Nhưng không có SignalR hub** (`grep AddSignalR\|MapHub` → 0) → client **phải tự nạp lại** để thấy dòng của người khác, nên ngưỡng **2 giây của `NFR-03` KHÔNG ĐẠT**. `docs/api/planned-endpoints.md` ghi hub *"không thuộc phạm vi giai đoạn 1"* |
| 4 | Chair khoá phán quyết; hệ thống **chụp giá trị ban đầu** của mọi claim | `POST /review-sessions/{id}/lock-judgments` | `Complete` | **Có** | `FR-OBS-10`, `BR-31`. Đặt `judgmentLockedAt`, trả `snapshotCount` > 0, `isIndustryVisible: true`. **Không có đường mở khoá** |
| 5 | **Chỉ sau đó** API mới trả cột Industry; hệ thống tính `CLAIM_RESULT` từ ba trụ | `GET /review-sessions/{id}/triangulation-matrix` · `GET /review-sessions/{id}/claim-results` · *(job)* `ClaimResultRecomputeBackgroundService` | `Complete` | **Có** (đọc) · **KHÔNG** (tính) | `FR-TRI-01`, `FR-TRI-02`. ★ Việc **tính** `ClaimResults` là job **5 phút** (`Triangulation:RecomputeIntervalMinutes`) → `pendingCount > 0` ngay sau khi khoá là bình thường, chờ 5 phút |
| 6 | Hội đồng đọc ma trận claim×nguồn, **xác nhận hoặc bỏ từng nhận định AI**, giải quyết từng `Conflict` kèm giá trị cuối và ghi chú | `GET /ai-runs/{id}/findings` · `POST /ai-findings/{id}/confirm` · `POST /ai-findings/{id}/dismiss` · `POST /claim-results/{id}/resolve` | `Partial` + `Blocked` (phần AI) · `Complete` (phần resolve) | **Một phần** | `FR-AI-04`, `FR-TRI-03`, `FR-TRI-04`. ★ **AI `Blocked` vì `Ai:ApiKey` trống** → `409 AI_PROVIDER_NOT_CONFIGURED`; **và kể cả có key thì nhận định AI dựa trên tên file, không trên nội dung tài liệu** (§2.2 #11) nên bước "xác nhận/bỏ nhận định" demo được về luồng nhưng nội dung nhận định chưa đáng tin. Phần `resolve` test được độc lập: `rowVersion` **trong body**, `note` bắt buộc |
| 7 | Chair đóng phiên; sửa về sau vẫn giữ giá trị ban đầu và bắt buộc ghi chú | `POST /review-sessions/{id}/close` | `Complete` | **Có** | `InProgress` → `Completed`, **không mở lại được**. Đòi **đã điểm danh** (`409 ATTENDANCE_INCOMPLETE`) **và đã khoá** (`409 JUDGMENTS_NOT_LOCKED`). Sửa External sau khi khoá: `initialValue` giữ nguyên + `400 JUDGMENT_NOTE_REQUIRED` nếu thiếu `note` |

**★ Kiểm tường minh: "blind-then-reveal" có được ép ở SERVER không?**

**CÓ — ép ở cả bốn đường, tại tầng query/access, không phải ẩn ở UI.** Bằng chứng từ code:

| Đường | Cơ chế | Hành vi khi chưa `lock-judgments` |
| --- | --- | --- |
| OBS — `ObservationAccess.cs:205`, `:217` | `throw ObservationErrors.ForbiddenBeforeJudgmentLock(session.Id)` | `403 FORBIDDEN_BEFORE_JUDGMENT_LOCK`; `external-judgments` trả `isIndustryVisible: false` + `industryEvidence: null`; dossier trả `isIndustryMasked: true` + `industry: null` |
| TRI — `TriangulationAccess.cs:292` | `public bool IndustryMasked => IsCouncilMember && JudgmentLockedAt is null` | `industryMasked: true`, từng `cells[].masked: true` |
| AI — `AiAccess.cs:111`, `:125`, `:127` | `throw` khi `caller.JudgmentLockedAt is null` | `403` ở `/ai-runs/{id}/claim-results` và `/findings`; hội đồng chỉ thấy `status` |
| ANL — `AnalyticsAccess.cs:139`, `:149`, `:151` | đòi **≥ 1** lượt có `JudgmentLockedAt is not null`, nếu không thì `throw` | `403` ở snapshot, dashboard, early-warnings |

**Cách demo:** đăng nhập một thành viên hội đồng, gọi `GET /review-sessions/{id}/external-judgments`
và `GET /submissions/{id}/analytics-snapshot` **trước** `lock-judgments` → một cái trả `null`, cái
kia trả `403`. Rồi `lock-judgments`, gọi lại → có dữ liệu. **Bất đối xứng có chủ ý:** GVHD không bị
chặn, vì `BR-40` đã đóng trụ của họ lúc niêm phong.

**Nhánh ngoại lệ của WF-02:**

| Ngoại lệ | Hành vi thật trong code | Test được? |
| --- | --- | --- |
| Gọi API Industry trực tiếp trước khi khoá → bị từ chối **ở tầng query** | Bốn đường ở bảng trên | **Có** — nhánh đáng demo nhất |
| AI JSON sai / timeout / hết quota / bị tắt → run `Failed`, observation `Unavailable`, claim **vẫn triangulate bằng 2 trụ còn lại** | `BR-34`, `FR-AI-02`. Tắt bằng `PUT /terms/{id}/ai-settings { aiEnabled: false }` hoặc để `Ai:ApiKey` trống | **Có** |
| SHA bản demo ≠ commit đã niêm phong → `MSG-OBS-01`, **phiên tiếp tục** | `isCommitMismatch: true` ở `demo-results`, **cảnh báo không chặn** (`BR-42`) | **Có** |
| Hai người sửa cùng một dòng biên bản → người thứ hai **bị từ chối và phải nạp lại**, không ghi đè im lặng | `428 PRECONDITION_REQUIRED` (thiếu `If-Match`) / `409 MINUTE_ENTRY_CONFLICT` (`rowVersion` lệch, trả nội dung hiện hành) → `MSG-OBS-02` | **Có** |
| Đóng phiên khi chưa điểm danh hoặc chưa khoá → bị chặn | `409 ATTENDANCE_INCOMPLETE` / `409 JUDGMENTS_NOT_LOCKED` | **Có** |

**Bước đầu tiên ngăn WF-02 chạy hết: bước 3** — thiếu kênh realtime nên yêu cầu "đồng bộ trong 2
giây" của `NFR-03` không đạt. Mọi bước khác có đủ đường code; bước 6 phần AI bị `Blocked` ở cấu
hình mặc định nhưng **có nhánh hợp lệ `BR-34`** nên không chặn workflow.

---

### 5.3 WF-03 · Chốt, phê duyệt và công bố quyết định của milestone

**Điều kiện trước:** lượt review đã chấm (hết WF-02) · mốc có `OutcomeMode` ≠ `None`
(**Review 1/2 không có quyết định** — `BR-27`).

| Bước | Hành động nghiệp vụ | API cần | Trạng thái | Test trên Swagger? | Ghi chú |
| --- | --- | --- | --- | --- | --- |
| 1 | Hệ thống tính kết luận gợi ý cho nhóm và **từng sinh viên**, liệt kê claim gây ra mức trần đó | `GET /review-sessions/{id}/suggested-outcome` | `Complete` | **Có** | `FR-TRI-05`, `BR-28`, `BR-35`. Trả `ceilingClaimCodes[]`, `unsettledMandatoryClaimCodes[]`, `unsettledBlocksApproval`, `students[]`. Lõi là `TriangulationAlgorithm` (TRI-2) thuần ở Domain |
| 2 | Hội đồng dựng quyết định: nạp biên bản **kèm tên người viết từng dòng**, chọn kết luận nhóm + từng sinh viên, hạn sửa, action item `Mandatory`/`Recommended` | `POST /review-sessions/{id}/decision` → `PATCH /decisions/{id}` → `POST /decisions/{id}/action-items` *(+ `GET /review-sessions/{id}/minutes`)* | `Complete` | **Có** | `FR-TRI-06`, `FR-TRI-07`. `Draft`. `409 OUTCOME_MODE_NOT_CLAIM_CEILING` nếu mốc sai loại |
| 3 | Gửi đi duyệt; **bị chặn** nếu claim bắt buộc còn `Pending` hoặc `Conflict` | `POST /decisions/{id}/submit-for-approval` | `Complete` | **Có** | `BR-32` → `MSG-TRI-01`, `409 MANDATORY_CLAIMS_UNSETTLED`. `Draft` → `PendingApproval`. Thêm `409 STUDENT_OUTCOMES_INCOMPLETE`, `409 REVISION_PLAN_REQUIRED` |
| 4 | Từng thành viên ký; **đủ chữ ký** → `Approved` | `POST /decisions/{id}/approve` *(mỗi thành viên một lần)* | `Complete` | **Có** — phải đổi token từng người | `FR-TRI-08`, `BR-09`. Mẫu số `councilMemberCount` đếm **từ hội đồng**, không từ số chữ ký đã có (`CountCouncilMembersAsync`) |
| 5 | Công bố → `Published`: sinh biên bản hoặc phiếu sửa, thông báo cho nhóm; công bố quyết định **Review 2 ĐÓNG BĂNG** danh sách demo workflow | `POST /decisions/{id}/publish` · `GET /decisions/{id}/minutes-document` · `GET /decisions/{id}/score-sheet` | `Complete` (`score-sheet` `Blocked` vì `B2`) | **Có** | `FR-TRI-09`, `FR-REG-09`, `BR-26`. Thông báo `DecisionPublished` qua `DecisionNotifier` → `NotificationWriter`. `publishedLate` khi quá `DecisionPublishHours` (`BR-29`) — **cảnh báo, không chặn** |
| 6 | Leader và thành viên xem quyết định, kết quả claim, action item và **kết quả của chính mình** | `GET /me/results` · `GET /review-sessions/{id}/decision` · `GET /me/notifications` | `Complete` | **Có** | `FR-RPT-03`, `BR-23`. ★ **Chỉ quyết định `Published` mới hiện** → trước bước 5 thì `/me/results` trả **mảng rỗng, đúng thiết kế** |

**★ Kiểm tường minh: hạn chế kết luận và quy tắc phê duyệt có được ép ở SERVER không?**

**CÓ — cả bốn, trong một cửa duy nhất `DecisionWriteGuard`.** Bằng chứng từ code:

| Quy tắc | Hàm trong `DecisionWriteGuard` | Lỗi trả về |
| --- | --- | --- |
| `BR-28` kết luận **không được tốt hơn** gợi ý | `EnsureOutcomeAllowed` | `409 OUTCOME_BETTER_THAN_SUGGESTED` (`MSG-TRI-02`) |
| Kết luận **xấu hơn** gợi ý thì **bắt buộc ghi chú** | `EnsureOutcomeAllowed` | `400 OUTCOME_NOTE_REQUIRED` (`MSG-TRI-03`) |
| `BR-35` kết luận cá nhân **không tốt hơn** kết luận nhóm | `EnsureStudentOutcomeAllowed` | `409 STUDENT_OUTCOME_BETTER_THAN_TEAM` |
| `PassWithRevisions` phải có hạn sửa **và** ≥ 1 item `Mandatory` | `EnsureRevisionPlan` | `409 REVISION_PLAN_REQUIRED` |
| `BR-32` claim bắt buộc chưa chốt thì không gửi duyệt | kiểm ở `submit-for-approval` | `409 MANDATORY_CLAIMS_UNSETTLED` (`MSG-TRI-01`) |
| `BR-09` **mọi** thành viên hội đồng phải ký | `CountCouncilMembersAsync` | chưa đủ thì giữ `PendingApproval` |
| Một người từ chối → **xoá sạch chữ ký**, về `Draft`, **giữ dòng từ chối** | `ClearSignaturesAsync` | `400 REJECTION_COMMENT_REQUIRED` nếu thiếu `comment` |
| `BR-21` khung đã publish là chỉ đọc | `FrameworkEditGuard` (module FWK) | `409 FRAMEWORK_NOT_EDITABLE` |

**Cách demo:** đọc `suggestedOutcome` = `PassWithRevisions`, rồi `PATCH /decisions/{id}` với
`finalOutcome: "Pass"` → `409 OUTCOME_BETTER_THAN_SUGGESTED`. **Gọi API trực tiếp, không qua UI** —
đúng như file workflow yêu cầu.

**Nhánh ngoại lệ của WF-03:**

| Ngoại lệ | Hành vi thật trong code | Test được? |
| --- | --- | --- |
| Kết luận tốt hơn gợi ý → chặn ở server (`MSG-TRI-02`) | `409 OUTCOME_BETTER_THAN_SUGGESTED` | **Có** |
| Kết luận xấu hơn mà không ghi chú (`MSG-TRI-03`) | `400 OUTCOME_NOTE_REQUIRED` | **Có** |
| Một thành viên từ chối kèm nhận xét → **xoá hết chữ ký**, về `Draft` | `ClearSignaturesAsync`, giữ dòng từ chối | **Có** |
| `PassWithRevisions` thiếu hạn sửa hoặc thiếu item `Mandatory` → không gửi duyệt được | `409 REVISION_PLAN_REQUIRED` | **Có** |
| Quá cửa sổ công bố → **cảnh báo PM** (`BR-29`) | `publishedLate: true`, **không chặn** | **Có** (đặt `decisionPublishHours` nhỏ khi tạo mốc) |
| Item `Mandatory` chưa `Verified` tại hạn sửa → `effectiveOutcome` của nhóm **và mọi sinh viên** tự thành `Redo` | `RevisionFollowUpBackgroundService`, **15 phút** (`Triangulation:FollowUpIntervalMinutes`), `BR-30`, `FR-TRI-10` | **KHÔNG trigger được từ Swagger** — đặt `dueAt` ở quá khứ rồi chờ ≤ 15 phút |

**Bước đầu tiên ngăn WF-03 chạy hết:** **không có bước nào thiếu đường code.**
Hai điều kiện vận hành: (a) phải là mốc `OutcomeMode ≠ None` — nghĩa là phải có framework
`EligibilityCommittee` hoặc `DefenseCommittee` đã **publish** (blocker `B1`, và `B2` cho
`ScoreMatrix`); (b) bước 4 cần token của **từng** thành viên hội đồng.

---

### 5.4 Tổng hợp ba workflow

| Workflow | Trạng thái hiện thực | Test được trên Swagger | Blocker chính |
| --- | --- | --- | --- |
| **WF-01** Nộp và niêm phong bộ minh chứng | **`Complete`** cho cả 7 bước (bước 5 `Partial` ở phần GitHub App) | **Một phần** — bước 1–3, 7 test trực tiếp; bước 4–6 **không gọi được**, phải chờ job | `B5` phải đi hết SCH trước · `B6` `LockAt` là mốc tuyệt đối · `B9` 2 job nền không có endpoint trigger · PAT tĩnh thay GitHub App |
| **WF-02** Chấm phiên theo khoá-rồi-mở | **`Partial`** — 6/7 bước `Complete`; **bước 3 thiếu kênh realtime → `NFR-03` không đạt** | **Một phần** — mọi đường ghi/đọc REST test được; không kiểm được yêu cầu 2 giây; phần AI `Blocked` | ★ **SignalR hub chưa có** (bước 3) · `B7` `Ai:ApiKey` trống **và prompt AI không có nội dung tài liệu** (bước 6) · job recompute 5 phút (bước 5) · thiếu điều kiện khoá biên bản thứ hai |
| **WF-03** Chốt, duyệt và công bố quyết định | **`Complete`** cho cả 6 bước; mọi hạn chế kết luận và quy tắc phê duyệt **đã ép ở server** | **Có** — chạy hết được bằng Swagger nếu có framework `Published` và token của từng thành viên hội đồng | `B1`/`B2` framework chưa publish / `SE-DEFENSE-1.2` chưa seed · `BR-30` auto-`Redo` là job 15 phút |

**Chỉ một kết luận về khả năng chạy đúng đặc tả:** **WF-01 và WF-03 chạy hết được**; **WF-02 KHÔNG
chạy hết đúng đặc tả** vì bước 3 đòi đồng bộ biên bản trong 2 giây mà hub chưa có. Mọi bước còn lại
của WF-02 đều hoạt động, nên WF-02 **demo được theo cách tuần tự** (mỗi người tự nạp lại) nhưng
không đạt yêu cầu "đồng thời" của `FR-OBS-11` + `NFR-03`.

---

## PHẦN 6 — Checklist sẵn sàng test

| Mục | Sẵn sàng | Ghi chú |
| --- | --- | --- |
| **Xác thực** | **Có** | JWT + refresh rotation + reuse detection, rate limit, lockout. Admin đầu tiên từ `Seed:FirstAdminEmail` — **chỉ đọc một lần** |
| — Đăng nhập Google | **Một phần** | Cần `Google:ClientId`/`ClientSecret` thật và đi qua trình duyệt; không test được bằng Swagger thuần |
| — Tài khoản import đăng nhập | **Không** | Không có mật khẩu, và `/auth/password/forgot` thoát im lặng → chỉ Google. Cần SQL/DevTools (§1.7) |
| **Database và dữ liệu seed** | **Một phần** | Seed sẵn: 13 `ArtifactTypes`, 5 `DailySlotTemplates`, 6 `MetricDefinitions`, 4 `Roles`, 1 privacy notice, khoá `ai.enabled`, 1 Admin, **3 framework ở `Draft`**. **Không seed**: kỳ, nhóm, sinh viên, giảng viên, mốc, phòng, time slot, hội đồng, `Submissions`, framework `SE-DEFENSE-1.2` |
| — Có công cụ dựng dữ liệu | **Có** | `node tools/seed/seed.mjs` (gọi API, chạy trên DB trống) + `/api/v1/dev/*` khi bật `DevTools:Enabled` |
| **Quản lý minh chứng (EVD)** | **Một phần** | 8 action đủ. Chặn: `Submissions` chỉ tồn tại sau `POST /schedule-runs/{id}/apply`; niêm phong là job nền; xác minh repo bằng PAT tĩnh |
| **Phiên hội đồng (OBS)** | **Một phần** | 26 action đủ về REST. **Thiếu SignalR hub → `NFR-03` không đạt.** Thiếu điều kiện khoá biên bản khi quyết định đã `Approved` |
| **Triangulation (TRI)** | **Một phần** | Đọc/ghi đủ; `ClaimResults` do job 5 phút tính nên có độ trễ. Phần `ScoreMatrix` (`defense-scores`, `score-sheet`) **`Blocked`** vì `SE-DEFENSE-1.2` chưa seed |
| **Quyết định và phê duyệt (TRI)** | **Có** | `BR-28`, `BR-32`, `BR-35`, `BR-09` **đã ép ở server** trong `DecisionWriteGuard`. Cần token của từng thành viên hội đồng |
| **WF-01 test được?** | **Một phần** | Bước 1–3, 7 trực tiếp; bước 4–6 phải chờ job, không gọi được |
| **WF-02 test được?** | **Một phần** | Mọi đường REST test được; **yêu cầu 2 giây của bước 3 không kiểm được** (hub chưa có); bước 6 phần AI `Blocked` |
| **WF-03 test được?** | **Có** | Chạy hết được nếu đã publish một framework `ClaimCeiling` và có token từng thành viên hội đồng |

### 6.1 Blocker nghiêm trọng

1. **Framework seed đứng `Draft`** → `POST /terms/{id}/rounds` trả `409 FRAMEWORK_NOT_PUBLISHED`. **Chặn toàn bộ chuỗi test.** Gỡ: publish qua `POST /frameworks/{id}/publish` (một chiều).
2. **Hai vòng lặp chết từ DB trống** (tạo kỳ ⇄ cấp PM ⇄ hồ sơ giảng viên ⇄ import; tài khoản import không có mật khẩu) → cần một câu SQL hoặc `/api/v1/dev/*`.
3. **`Submissions` và `LockAt` chỉ sinh ở `POST /schedule-runs/{id}/apply`** → bỏ qua SCH thì EVD và mọi thứ sau nó `409`.
4. **`LockAt` là mốc tuyệt đối theo `BR-18`** → không chờ được trong một buổi test; phải đặt ngày review ở quá khứ hoặc sửa `LockAt` tay.
5. **Năm background job không có endpoint trigger** → bước niêm phong, snapshot, recompute claim result, auto-`Redo` chỉ chạy theo chu kỳ.
6. **`SE-DEFENSE-1.2` chưa seed** → mọi thứ `ScoreMatrix` không test được tới khi PM tạo framework + score components tay.
7. **`Ai:ApiKey` trống ở mặc định dev** → AI `Blocked`; chỉ test được nhánh `BR-34`.

### 6.2 API hiện không test được (và vì sao)

| Không test được | Lý do |
| --- | --- |
| `POST /auth/google/callback`, `GET /auth/google/start` (end-to-end) | Cần Google client thật + redirect qua trình duyệt |
| `GET /review-sessions/{id}/defense-scores`, `PUT` cùng route, `/defense-scores/aggregate`, `GET /decisions/{id}/score-sheet` | `SE-DEFENSE-1.2` chưa seed; `passScoreThreshold` chờ GVHD chốt (Report 3 §5.4 #3) → `409 PASS_THRESHOLD_NOT_CONFIGURED` |
| `POST /submissions/{id}/ai-runs` và 4 endpoint đọc AI (đường thành công) | `Ai:ApiKey` trống → `409 AI_PROVIDER_NOT_CONFIGURED` |
| 5/6 check key `ai.*` — kiểm **chất lượng** kết luận | Prompt không chứa nội dung tài liệu (`Excerpt: null`) → có key cũng không kiểm được độ đúng của `ai.srs_product_match`, `ai.sdd_code_match`, `ai.test_report_credibility`, `ai.report_language_english`, `ai.usecase_code_found` |
| `GET /teams/{id}/analytics` — phần `qualityTrend` | SonarQube/Coverage **không có đường ghi** → luôn rỗng |
| `PUT /councils/{id}/members/{lecturerId}` khi lượt đang `InProgress` | Chặn cứng `409 COUNCIL_NOT_REPLACEABLE` (chờ GVHD chốt) |
| `POST /teams/{teamId}/repository` với repo riêng tư | `GitHub:AccessToken` trống → `409 REPOSITORY_NOT_ACCESSIBLE` |
| Đường gửi email thật (`/auth/password/forgot`, thông báo mốc) | `Email:SmtpHost` trống → chỉ ghi log; `202` không chứng minh đã gửi |
| `POST /privacy-notice/versions` trên DB dùng chung | `BR-38` buộc **mọi** người xác nhận lại → khoá cả hệ thống; chỉ test trên DB riêng |
| Ngưỡng **2 giây** của `FR-OBS-11` / `NFR-03` | Không có hub để kiểm |
| `POST /rounds/{roundId}/carry-overs` đúng nghiệp vụ Council 2 | `SourceRoundId` trỏ **một** mốc nguồn trong khi Council 2 nhận từ **hai** (Report 3 §5.4 #7) |

### 6.3 Bảng / entity còn thiếu

**Không thiếu bảng nào.** `InitMigration` dựng **71 bảng**; migration thứ hai
`UseCaseAndObservationProvenanceForeignKeys` chỉ thêm 3 index + 3 constraint xuất xứ, **không câu
SQL nào chạm dữ liệu**. `ClaimResults`, `MilestoneDecisions`, `DecisionApprovals`, `ActionItems`
— bốn bảng mà bản tự nhận xét Review 2 nói là thiếu — **đều có**.

⚠ **Mọi môi trường đang chạy bản trước 2026-12-01 phải XOÁ DATABASE rồi dựng lại**:
`__EFMigrationsHistory` cũ không khớp `InitMigration` nên EF coi là chưa áp và sẽ `CREATE TABLE`
lên bảng đã có. Môi trường đã ở `InitMigration` thì chỉ cần `dotnet ef database update`.

### 6.4 Dữ liệu seed / điều kiện trước còn thiếu

| Thiếu | Hệ quả |
| --- | --- |
| Framework ở trạng thái `Published` | Không tạo được mốc |
| Framework `SE-DEFENSE-1.2` + score components | Không test được mốc `ScoreMatrix` |
| `Terms`, `Lecturers`, `Students`, `Teams` | Không có gì để test; phải import hoặc `tools/seed/` |
| `Rooms`, `TimeSlots`, `Councils` | Không xếp lịch được → không có `Submissions` |
| `OgaComponents` của kỳ | `PUT /teams/{id}/oga-scores` trả `409 OGA_COMPONENTS_NOT_CONFIGURED` |
| Tag bắt buộc của mốc | Finalize không cảnh báo gì, niêm phong không bao giờ `isIncomplete` |
| `gitHubUsername` của sinh viên | `studentContributions` của ANL không map được commit về người |
| Mật khẩu cho tài khoản import | Không đăng nhập được bằng `POST /auth/login` |

### 6.5 Khoảng trống hiện thực quan trọng nhất

1. **SignalR hub của `FR-OBS-11`** — khoảng trống **duy nhất làm một bước workflow không chạy đúng đặc tả** (WF-02 bước 3); `NFR-03` không đạt.
2. ★ **Trích nội dung tài liệu cho AI** — `AiPromptBuilder` truyền `Excerpt: null`, nên 5/6 phép kiểm `ai.*` kết luận trên tên file. Đây là khoảng trống chức năng lớn thứ hai sau SignalR hub, và nó **không hiện ra thành lỗi** — run vẫn `Succeeded`.
3. **Điều kiện khoá biên bản khi quyết định đã `Approved`** — biên bản vẫn ghi được; luật này chỉ siết nên thiếu nó không mở quyền cho ai, nhưng là lệch so với tiêu chí chấp nhận của `FR-OBS-11`.
4. **Hàng đợi gửi lại email** — một đợt SMTP chết là một đợt thư mất; 5/11 sự kiện có đường thứ hai qua `Notifications`.
5. **Xác minh repository và GitHub username bằng GitHub App** — hiện là PAT tĩnh + tự khai.
6. **Nguồn metric SonarQube / Coverage** — `line_coverage` có định nghĩa, không bao giờ có giá trị.
7. **Seed framework ở `Draft` + thiếu `SE-DEFENSE-1.2`** — là *dữ liệu*, không phải code, nhưng nó là blocker nặng nhất khi test.
8. **Danh mục đóng cần migration để mở rộng** — `NotificationTypes` (8 loại), `SystemSettingCatalog`, `FrameworkCheckKeys`, trạng thái `Archived` của framework chưa có endpoint.

---

## Phụ lục — Mục đã kiểm bằng code và mục chưa kiểm được

**Đã kiểm trực tiếp trong source code:** danh sách route và `[Authorize]` của **toàn bộ 41 file**
trong `Controllers/`; tên và kiểu field của **mọi request contract** ở `Api/Contracts/`; hình dạng
**mọi response DTO** được trích dẫn; **216** mã lỗi trong `ErrorCodes.cs`; dữ liệu seed trong
`InitMigration.HasData` và `DatabaseSeeder`; **5** `BackgroundService` + chu kỳ + công tắc config;
bốn đường ép `BR-31`; `DecisionWriteGuard`; `SubmissionLockAt`; `SubmissionSealer`;
`SubmissionReader`; `AnalyticsQueryDefaults.QualityProviders`; sự vắng mặt của `AddSignalR`/`MapHub`;
sự vắng mặt của `TODO`/`FIXME`/`NotImplementedException`/placeholder.

**Chưa kiểm được bằng đọc code tĩnh** (cần chạy thật — `Needs Verification`):

| Mục | Vì sao |
| --- | --- |
| Hình dạng JSON **đầy đủ** của mọi response | Nhiều DTO lồng nhau; file này ghi các field đã đọc trực tiếp, nhưng danh sách **chưa chắc đầy đủ** ở các DTO lớn (`RoundDto`, `CouncilDto`, `ScheduleRunDto`, `RegistrationVersionDto`, `TeamAnalyticsDto`) — đọc schema trên Swagger khi cần chính xác |
| Mã lỗi **thực sự được ném** ở từng endpoint | File này gộp từ `ErrorCodes.cs` + XML doc comment của controller. Một mã có trong doc comment không chứng minh handler ném nó trên đường đó |
| Hành vi job nền dưới tải thật | Idempotency và tự bù đọc được từ code; chỉ chạy thật mới xác nhận |
| Ngưỡng hiệu năng của 28 NFR | Không đo được bằng đọc code |
| Kết quả E2E trên SQL Server thật | Kịch bản 60 bước chỉ chạy cho AUTH + USR (2026-10-21); **10 module còn lại chưa chạy E2E trên SQL Server thật** |
| Thuật toán xếp lịch có nghiệm với dữ liệu thật hay không | 9 ràng buộc cứng `H1`–`H9`; chỉ chạy mới biết |
| Nội dung biên bản / phiếu sửa do `FR-TRI-09` sinh | Dựng lúc công bố |
