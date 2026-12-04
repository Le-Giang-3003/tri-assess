# Ghi chú endpoint — bản trích từ code

> **File này được SINH RA — đừng sửa tay.** Nguồn là XML doc comment của từng action trong
> `backend/src/TriAssess.Api/Controllers/`. Sửa comment trong code rồi sinh lại:
>
> ```powershell
> node docs/api/build-endpoint-notes.mjs
> ```

Swagger UI **không còn hiển thị** ghi chú của endpoint: `OperationNotesFilter` gỡ `summary` và
`description` khỏi mọi operation để danh sách endpoint đọc được bằng mắt. Ghi chú vẫn sống trong
code (IDE tooltip, và checklist PR §5 #2 vẫn bắt mọi handler nêu mã FR), và được gom về đây để
đối chiếu khi làm. Muốn xem lại ghi chú ngay trên Swagger thì đặt `Swagger:ShowOperationNotes` = `true`.

**File này KHÔNG phải hợp đồng HTTP.** Request body, response body, mã lỗi đầy đủ và TypeScript
interface vẫn ở `docs/api/<module>.md`; khi hai bên lệch thì file module đúng, vì nó được cập nhật
từ code trong cùng PR (checklist §5 #12). Ở đây chỉ có ghi chú ngắn kèm ràng buộc phân quyền.

Tính tới 2026-12-04: **217 action** trên **40 controller class** trong 36 file.

## Mục lục

| Module | Controller | Route gốc | Action |
| --- | --- | --- | ---: |
| **AUTH** | [`AuthController`](#authcontroller) | `/api/v1/auth` | 9 |
| **USR** | [`AuditLogsController`](#auditlogscontroller) | `/api/v1/audit-logs` | 1 |
|  | [`MeController`](#mecontroller) | `/api/v1/me` | 8 |
|  | [`PrivacyNoticeAdminController`](#privacynoticeadmincontroller) | `/api/v1/privacy-notice` | 5 |
|  | [`PrivacyNoticeController`](#privacynoticecontroller) | `/api/v1/privacy-notice` | 2 |
|  | [`PermissionReportsController`](#permissionreportscontroller) | `/api/v1/reports/permission` | 5 |
|  | [`SystemSettingsController`](#systemsettingscontroller) | `/api/v1/settings` | 3 |
|  | [`UsersController`](#userscontroller) | `/api/v1/users` | 7 |
| **ACD** | [`ImportBatchesController`](#importbatchescontroller) | `/api/v1/import-batches` | 1 |
|  | [`RoundsController`](#roundscontroller) | `/api/v1/rounds` | 8 |
|  | [`TeamsController`](#teamscontroller) | `/api/v1/teams` | 3 |
|  | [`TermsController`](#termscontroller) | `/api/v1/terms` | 16 |
| **REG** | [`DemoWorkflowsController`](#demoworkflowscontroller) | `/api/v1/demo-workflows` | 2 |
|  | [`RegistrationVersionsController`](#registrationversionscontroller) | `/api/v1/registration-versions` | 6 |
|  | [`TeamRegistrationController`](#teamregistrationcontroller) | `/api/v1/teams` | 11 |
|  | [`UseCasesController`](#usecasescontroller) | `/api/v1/use-cases` | 1 |
| **FWK** | [`ClaimsController`](#claimscontroller) | `/api/v1/claims` | 4 |
|  | [`FrameworksController`](#frameworkscontroller) | `/api/v1/frameworks` | 14 |
| **SCH** | [`CouncilSlotsController`](#councilslotscontroller) | `/api/v1/council-slots` | 1 |
|  | [`CouncilsController`](#councilscontroller) | `/api/v1/councils` | 4 |
|  | [`ReviewSessionsController`](#reviewsessionscontroller) | `/api/v1/review-sessions` | 2 |
|  | [`RoomsController`](#roomscontroller) | `/api/v1/rooms` | 3 |
|  | [`RoundSchedulingController`](#roundschedulingcontroller) | `/api/v1/rounds` | 12 |
|  | [`ScheduleRunsController`](#schedulerunscontroller) | `/api/v1/schedule-runs` | 2 |
|  | [`SlotTemplatesController`](#slottemplatescontroller) | `/api/v1/slot-templates` | 2 |
| **EVD** | [`SubmissionsController`](#submissionscontroller) | `/api/v1` | 6 |
|  | [`ArtifactTypesController`](#artifacttypescontroller) | `/api/v1/artifact-types` | 3 |
|  | [`TeamRepositoryController`](#teamrepositorycontroller) | `/api/v1/teams/{teamId:int}/repository` | 2 |
| **OBS** | [`ObservationsController`](#observationscontroller) | `/api/v1` | 9 |
|  | [`MinutesController`](#minutescontroller) | `/api/v1/minutes` | 2 |
|  | [`CouncilSessionController`](#councilsessioncontroller) | `/api/v1/review-sessions/{reviewSessionId:int}` | 15 |
| **ANL** | [`AnalyticsController`](#analyticscontroller) | `/api/v1` | 5 |
| **AI** | [`AiRunsController`](#airunscontroller) | `/api/v1` | 9 |
| **TRI** | [`DecisionsController`](#decisionscontroller) | `/api/v1` | 10 |
|  | [`TriangulationController`](#triangulationcontroller) | `/api/v1` | 7 |
|  | [`ActionItemsController`](#actionitemscontroller) | `/api/v1/action-items` | 5 |
|  | [`CarryOversController`](#carryoverscontroller) | `/api/v1/rounds/{roundId:int}` | 3 |
| **RPT** | [`ResearchDatasetReportsController`](#researchdatasetreportscontroller) | `/api/v1/reports/research-dataset` | 4 |
|  | [`RoundSummaryReportsController`](#roundsummaryreportscontroller) | `/api/v1/reports/round-summary` | 4 |
| **KHÁC** | [`PeopleLookupController`](#peoplelookupcontroller) | `/api/v1/people-lookup` | 1 |

## Chỗ chưa chuẩn

12 điểm lệch so với checklist PR §5 (#2 mã FR, #6 mã lỗi riêng, #7b `ProducesResponseType`). Đây là DANH SÁCH VIỆC, không phải lỗi chặn — script chỉ báo, không sửa.

| Vị trí | Endpoint | Điểm lệch |
| --- | --- | --- |
| `AnalyticsController.GetMetricDefinitions` | `GET /api/v1/metric-definitions` | Chỉ khai 1 `[ProducesResponseType]` — thiếu nhánh lỗi |
| `AnalyticsController.GetMetricDefinitions` | `GET /api/v1/metric-definitions` | Remarks không liệt kê mã lỗi (`Lỗi: …`) |
| `ArtifactTypesController.List` | `GET /api/v1/artifact-types` | Chỉ khai 1 `[ProducesResponseType]` — thiếu nhánh lỗi |
| `ArtifactTypesController.List` | `GET /api/v1/artifact-types` | Remarks không liệt kê mã lỗi (`Lỗi: …`) |
| `MeController.GetUnreadCount` | `GET /api/v1/me/notifications/unread-count` | Remarks không liệt kê mã lỗi (`Lỗi: …`) |
| `MeController.MarkAllNotificationsRead` | `POST /api/v1/me/notifications/read-all` | Remarks không liệt kê mã lỗi (`Lỗi: …`) |
| `PeopleLookupController.Find` | `GET /api/v1/people-lookup` | Action không có `<summary>` |
| `PeopleLookupController.Find` | `GET /api/v1/people-lookup` | Không khai `[ProducesResponseType]` |
| `SlotTemplatesController.List` | `GET /api/v1/slot-templates` | Chỉ khai 1 `[ProducesResponseType]` — thiếu nhánh lỗi |
| `SlotTemplatesController.List` | `GET /api/v1/slot-templates` | Remarks không liệt kê mã lỗi (`Lỗi: …`) |
| `RoomsController.List` | `GET /api/v1/rooms` | Chỉ khai 1 `[ProducesResponseType]` — thiếu nhánh lỗi |
| `RoomsController.List` | `GET /api/v1/rooms` | Remarks không liệt kê mã lỗi (`Lỗi: …`) |

---

## AUTH · Xác thực và phiên đăng nhập

### AuthController

`/api/v1/auth` · `AuthController.cs` · 9 action

Module AUTH — 9 endpoint của FR-AUTH-01…06. Hợp đồng đầy đủ ở `docs/api/auth.md`.

Controller chỉ nhận request, gọi `IMediator` và trả kết quả. KHÔNG có `if` nghiệp vụ nào ở đây (CLAUDE.md §2.4) — mọi quy tắc nằm trong handler, mọi lỗi đi qua `AppExceptionHandler`.

Cả controller được miễn trừ khỏi màn chặn BR-38: người chưa có phiên thì chưa xác nhận được, và `/auth/me` là nơi frontend biết mình cần xác nhận gì.

##### `GET /api/v1/auth/google/start`

*Action* `StartGoogleSignIn` · *Quyền* **ẩn danh**

FR-AUTH-01 · Bắt đầu đăng nhập Google: trả URL authorize và `state`.

Lỗi: VALIDATION_FAILED · REDIRECT_URI_NOT_ALLOWED.

##### `POST /api/v1/auth/google/callback`

*Action* `GoogleCallback` · *Quyền* **ẩn danh**

FR-AUTH-01, FR-AUTH-02 · Đổi authorization code của Google lấy phiên đăng nhập.

Lỗi: VALIDATION_FAILED · INVALID_STATE · GOOGLE_EXCHANGE_FAILED · ACCOUNT_NOT_PROVISIONED · ACCOUNT_INACTIVE.

##### `POST /api/v1/auth/refresh`

*Action* `Refresh` · *Quyền* **ẩn danh**

FR-AUTH-02 · Xoay vòng refresh token và phát access token mới.

Lỗi: VALIDATION_FAILED · REFRESH_TOKEN_INVALID · REFRESH_TOKEN_REUSED · ACCOUNT_INACTIVE.

Frontend KHÔNG gọi endpoint này song song nhiều lần — lần thứ hai sẽ nhận REFRESH_TOKEN_REUSED và toàn bộ phiên bị thu hồi. Dùng một hàng đợi cho refresh.

##### `POST /api/v1/auth/login`

*Action* `Login` · *Quyền* **ẩn danh**

FR-AUTH-04 · Đăng nhập bằng email và mật khẩu dự phòng. Độ ưu tiên `Should`.

Lỗi: VALIDATION_FAILED · INVALID_CREDENTIALS · ACCOUNT_LOCKED · RATE_LIMITED (theo IP).

INVALID_CREDENTIALS gộp bốn nguyên nhân CÓ CHỦ Ý theo FR-AUTH-04 — frontend không được tự diễn giải thêm.

##### `POST /api/v1/auth/password`

*Action* `SetPassword` · *Quyền* `đã đăng nhập`

FR-AUTH-03 · Đặt hoặc đổi mật khẩu dự phòng của chính người gọi. Độ ưu tiên `Should`.

Lỗi: VALIDATION_FAILED · CURRENT_PASSWORD_REQUIRED · INVALID_CREDENTIALS · ACCOUNT_INACTIVE.

Thành công thì thu hồi mọi phiên KHÁC, giữ lại phiên đang gọi.

##### `POST /api/v1/auth/password/forgot`

*Action* `ForgotPassword` · *Quyền* **ẩn danh**

FR-AUTH-05 · Yêu cầu link đặt lại mật khẩu. Độ ưu tiên `Should`.

LUÔN trả 202 bất kể email có tồn tại hay không — chống dò email, cùng lý do với FR-AUTH-04. Vượt hạn mức theo email cũng vẫn 202 (im lặng không gửi). Lỗi: VALIDATION_FAILED · RATE_LIMITED (chỉ hạn mức theo IP).

##### `POST /api/v1/auth/password/reset`

*Action* `ResetPassword` · *Quyền* **ẩn danh**

FR-AUTH-05 · Đặt lại mật khẩu bằng token trong email. Độ ưu tiên `Should`.

Lỗi: VALIDATION_FAILED · RESET_TOKEN_INVALID.

Thành công thì thu hồi TOÀN BỘ phiên — không giữ lại phiên nào.

##### `POST /api/v1/auth/logout`

*Action* `Logout` · *Quyền* `đã đăng nhập`

FR-AUTH-06 · Đăng xuất: thu hồi refresh token của phiên hiện tại, hoặc của mọi phiên.

IDEMPOTENT — gọi lại khi token đã bị thu hồi vẫn trả 204. Tài khoản vừa bị vô hiệu hoá vẫn đăng xuất được, để thu hồi refresh token của chính mình. Lỗi: UNAUTHENTICATED · TOKEN_EXPIRED.

##### `GET /api/v1/auth/me`

*Action* `Me` · *Quyền* `đã đăng nhập`

FR-AUTH-01 · Principal hiện tại: account role, phân công, trạng thái privacy notice.

Đây là DỮ LIỆU ĐỂ VẼ GIAO DIỆN, không phải để phân quyền — backend vẫn kiểm đủ ba lớp ở mọi endpoint (NFR-05). Lỗi: UNAUTHENTICATED · TOKEN_EXPIRED · ACCOUNT_INACTIVE.

---

## USR · Người dùng, hồ sơ, cấu hình hệ thống

### AuditLogsController

`/api/v1/audit-logs` · `AuditLogsController.cs` · 1 action · lớp 1: `Admin`

USR · Tra cứu audit log (FR-USR-03) — api doc §4.1.7. CHỈ ĐỌC: không có endpoint ghi, sửa, xoá.

##### `GET /api/v1/audit-logs`

*Action* `List` · *Quyền* kế thừa lớp controller

FR-USR-03 · Lọc audit log trong một khoảng tối đa 31 ngày, mới nhất trước.

Lỗi: VALIDATION_FAILED · FORBIDDEN_ROLE.

### MeController

`/api/v1/me` · `MeController.cs` · 8 action · lớp 1: `đã đăng nhập`

USR · Các thao tác của người dùng lên CHÍNH MÌNH (`Auth: any +self`, API doc §4.1).

KHÔNG miễn trừ khỏi màn chặn BR-38: mọi thao tác ở đây đòi người dùng đã xác nhận thông báo hiện hành. Không có role nào được yêu cầu — người gọi chỉ tác động lên tài khoản của mình, nên lớp phân công của NFR-05 chính là `+self` lấy từ access token.

##### `PUT /api/v1/me/research-consent`

*Action* `SetResearchConsent` · *Quyền* kế thừa lớp controller

FR-USR-05 [v1.1] · Đồng ý hoặc rút lại việc cho dữ liệu của mình dùng trong nghiên cứu.

Lỗi: VALIDATION_FAILED · UNAUTHENTICATED · PRIVACY_NOTICE_REQUIRED.

##### `PUT /api/v1/me/github-username`

*Action* `SetGitHubUsername` · *Quyền* `Student`

FR-USR-04 · Sinh viên khai hoặc đổi GitHub username của mình. Server lưu chữ thường.

Lỗi: VALIDATION_FAILED · GITHUB_USERNAME_TAKEN · FORBIDDEN_ROLE · PRIVACY_NOTICE_REQUIRED.

##### `GET /api/v1/me/schedule`

*Action* `GetSchedule` · *Quyền* kế thừa lớp controller

FR-SCH-11 · Lịch review của CHÍNH người gọi, kèm vai, giờ, phòng và hội đồng.

MỘT endpoint cho cả giảng viên và sinh viên — `role` nói người gọi có mặt với vai gì (`Chair` · `Reviewer` · `Secretary` · `TeamLeader` · `TeamMember`). Không có tham số nào chỉ sang người khác, nên endpoint này không rò lịch của ai (NFR-05).

Lỗi: UNAUTHENTICATED · PRIVACY_NOTICE_REQUIRED.

##### `GET /api/v1/me/results`

*Action* `GetResults` · *Quyền* `Student`

FR-RPT-03 · Kết quả ĐÃ CÔNG BỐ của chính mình: kết luận nhóm, kết luận của mình, nhận định, mục cần xử lý và điểm thành phần của mình.

`BR-23` · Không thấy gì trước khi quyết định được công bố — quyết định còn `Draft`/`PendingApproval`/`Approved` thì KHÔNG có trong kết quả, và endpoint trả mảng rỗng chứ không 404: "chưa có kết quả" là một câu trả lời hợp lệ, không phải một lỗi. Lỗi: FORBIDDEN_ROLE.

##### `GET /api/v1/me/notifications`

*Action* `GetNotifications` · *Quyền* kế thừa lớp controller

FR-RPT-04 · Thông báo trong ứng dụng của chính mình, mới nhất trước.

Mọi role đọc được: 11 sự kiện của FR-RPT-04 đi tới cả sinh viên, GVHD, hội đồng và PM. Lỗi: VALIDATION_FAILED.

##### `GET /api/v1/me/notifications/unread-count`

*Action* `GetUnreadCount` · *Quyền* kế thừa lớp controller

FR-RPT-04 · Số thông báo chưa đọc — cho chỉ số trên chuông ở mọi màn hình.

##### `POST /api/v1/me/notifications/{id:int}/read`

*Action* `MarkNotificationRead` · *Quyền* kế thừa lớp controller

FR-RPT-04 · Đánh dấu một thông báo của chính mình là đã đọc. Idempotent.

Trả 404 khi thông báo thuộc người khác, KHÔNG 403: id là số tuần tự nên một 403 sẽ cho người gọi biết thông báo đó tồn tại (CLAUDE.md §3.5). Lỗi: NOT_FOUND.

##### `POST /api/v1/me/notifications/read-all`

*Action* `MarkAllNotificationsRead` · *Quyền* kế thừa lớp controller

FR-RPT-04 · Đánh dấu TẤT CẢ thông báo chưa đọc của chính mình là đã đọc.

### PrivacyNoticeAdminController

`/api/v1/privacy-notice` · `PrivacyNoticeAdminController.cs` · 5 action · lớp 1: `Admin`

FR-USR-05 · Phía Admin của thông báo xử lý dữ liệu: đăng, rút, xem phiên bản và ai chưa xác nhận — api doc §4.1.10.

Tách khỏi `PrivacyNoticeController` vì controller kia được MIỄN TRỪ màn chặn BR-38 ở mức class; các endpoint ở đây thì KHÔNG — Admin cũng phải xác nhận thông báo hiện hành trước.

##### `GET /api/v1/privacy-notice/versions`

*Action* `ListVersions` · *Quyền* kế thừa lớp controller

FR-USR-05 · Mọi phiên bản, mới nhất trước.

Lỗi: FORBIDDEN_ROLE.

##### `GET /api/v1/privacy-notice/versions/{version:int}`

*Action* `GetVersion` · *Quyền* kế thừa lớp controller

FR-USR-05 · Một phiên bản kèm năm mục nội dung.

Lỗi: FORBIDDEN_ROLE · NOT_FOUND.

##### `POST /api/v1/privacy-notice/versions`

*Action* `Publish` · *Quyền* kế thừa lớp controller

FR-USR-05 · Đăng phiên bản mới; số phiên bản do server cấp.

Lỗi: VALIDATION_FAILED · PRIVACY_NOTICE_PENDING_EXISTS · CONFLICT · FORBIDDEN_ROLE.

##### `POST /api/v1/privacy-notice/versions/{version:int}/withdraw`

*Action* `Withdraw` · *Quyền* kế thừa lớp controller

FR-USR-05 · Rút phiên bản chờ. Idempotent.

Lỗi: PRIVACY_NOTICE_ALREADY_EFFECTIVE · FORBIDDEN_ROLE · NOT_FOUND.

##### `GET /api/v1/privacy-notice/acknowledgements`

*Action* `ListAcknowledgements` · *Quyền* kế thừa lớp controller

FR-USR-05 · Ai đã / chưa xác nhận một phiên bản (mặc định: hiện hành, chưa xác nhận).

Lỗi: VALIDATION_FAILED · FORBIDDEN_ROLE · NOT_FOUND.

### PrivacyNoticeController

`/api/v1/privacy-notice` · `PrivacyNoticeController.cs` · 2 action · lớp 1: `đã đăng nhập`

FR-USR-05 · Thông báo xử lý dữ liệu. Hai endpoint này thuộc module USR nhưng được làm cùng AUTH, vì BR-38 biến chúng thành MÀN CHẶN của luồng đăng nhập.

Cả controller được miễn trừ khỏi màn chặn — nếu chặn thì người dùng không bao giờ đọc được thứ mà họ phải xác nhận, và không bao giờ xác nhận được.

##### `GET /api/v1/privacy-notice/current`

*Action* `GetCurrent` · *Quyền* kế thừa lớp controller

FR-USR-05 · Thông báo đang hiệu lực, kèm trạng thái xác nhận của người gọi.

Lỗi: UNAUTHENTICATED · PRIVACY_NOTICE_NOT_CONFIGURED.

##### `POST /api/v1/privacy-notice/acknowledge`

*Action* `Acknowledge` · *Quyền* kế thừa lớp controller

FR-USR-05 · Xác nhận đã đọc thông báo. Đây là thứ MỞ màn chặn của BR-38.

IDEMPOTENT — xác nhận lại phiên bản đã xác nhận trả về bản ghi cũ, không báo lỗi. `researchConsent` là tuỳ chọn và không ảnh hưởng việc mở chặn (FR-USR-05 [v1.1]). Lỗi: VALIDATION_FAILED · UNAUTHENTICATED · NOTICE_VERSION_MISMATCH.

### PermissionReportsController

`/api/v1/reports/permission` · `PermissionReportsController.cs` · 5 action · lớp 1: `đã đăng nhập`

USR · Báo cáo phân quyền (FR-USR-06) — `docs/api/usr.md`.

Chỉ `Admin` xuất file; mục xung đột thì `Admin` và `ProgramManager` cùng xem (PM là người sửa lỗi xếp lịch mà báo cáo phát hiện). Không có lớp 2 của NFR-05 — xem handler. Role khai ở TỪNG action, không ở class: hai `[Authorize(Roles)]` chồng nhau là phép AND, nên `Admin` ở class sẽ chặn PM khỏi endpoint xung đột.

##### `POST /api/v1/reports/permission`

*Action* `Start` · *Quyền* `Admin`

FR-USR-06 · Yêu cầu xuất báo cáo phân quyền (Excel hoặc CSV). Trả 202, client poll.

Lỗi: VALIDATION_FAILED · NOT_FOUND · FORBIDDEN_ROLE.

##### `GET /api/v1/reports/permission`

*Action* `List` · *Quyền* `Admin`

FR-USR-06 · Các lần xuất đã yêu cầu, mới nhất trước.

Lỗi: VALIDATION_FAILED · FORBIDDEN_ROLE.

##### `GET /api/v1/reports/permission/conflicts`

*Action* `Conflicts` · *Quyền* `Admin, ProgramManager`

FR-USR-06 · Mục kiểm tra xung đột trong phạm vi kỳ / mốc / nhóm, không xuất file.

Lỗi: VALIDATION_FAILED · NOT_FOUND · FORBIDDEN_ROLE.

##### `GET /api/v1/reports/permission/{id:int}`

*Action* `Get` · *Quyền* `Admin`

FR-USR-06 · Trạng thái một lần xuất.

Lỗi: NOT_FOUND · FORBIDDEN_ROLE.

##### `GET /api/v1/reports/permission/{id:int}/file`

*Action* `Download` · *Quyền* `Admin`

FR-USR-06 · Tải file của lần xuất đã xong. Mỗi lần tải ghi `AuditLogs` (`Export`).

Lỗi: REPORT_NOT_READY · REPORT_FAILED · NOT_FOUND · FORBIDDEN_ROLE.

### SystemSettingsController

`/api/v1/settings` · `SystemSettingsController.cs` · 3 action · lớp 1: `Admin`

USR · Cấu hình hệ thống (`docs/api/usr.md`, FR-USR-02).

**Danh mục khoá là ĐÓNG** (`SystemSettingCatalog`): không có endpoint tạo hay xoá khoá, chỉ sửa giá trị của khoá đã khai trong code. Một endpoint nhận khoá bất kỳ nghĩa là người vận hành gõ sai một chữ và tạo ra một khoá chết mà không code nào đọc.

**Không khoá nào ở đây là secret** (NFR-08): khoá API, connection string và signing key sống ở `appsettings.Development.json` hoặc kho bí mật của môi trường. Vì vậy cả ba endpoint trả giá trị ra ngoài mà không che gì.

Chỉ `Admin`: FR-USR-02 cột Actor ghi `ADM`. Công tắc AI THẬT là của từng kỳ (`PUT /terms/{id}/ai-settings`, FR-AI-05) — khoá `ai.enabled` ở đây chỉ là giá trị mặc định cho kỳ mới tạo.

##### `GET /api/v1/settings`

*Action* `List` · *Quyền* kế thừa lớp controller

FR-USR-02 · Mọi khoá cấu hình của hệ thống.

Trả theo DANH MỤC, không theo nội dung bảng: một khoá chưa ai sửa vẫn hiện ra với giá trị mặc định (`isStored = false`), còn một dòng còn sót của phiên bản cũ thì không. Lỗi: FORBIDDEN_ROLE.

##### `GET /api/v1/settings/{key}`

*Action* `Get` · *Quyền* kế thừa lớp controller

FR-USR-02 · Một khoá cấu hình theo tên.

Lỗi: SETTING_NOT_FOUND · FORBIDDEN_ROLE.

##### `PUT /api/v1/settings/{key}`

*Action* `Update` · *Quyền* kế thừa lớp controller

FR-USR-02 · Sửa giá trị của một khoá cấu hình.

Giá trị được KIỂM và CHUẨN HOÁ theo dạng của khoá trước khi lưu: `True`, `true` và `TRUE` đều hợp lệ nhưng chỉ một dạng được lưu, nên code đọc khoá không phải so chuỗi theo nhiều cách. Lỗi: SETTING_NOT_FOUND · SETTING_VALUE_INVALID · VALIDATION_FAILED · FORBIDDEN_ROLE.

### UsersController

`/api/v1/users` · `UsersController.cs` · 7 action · lớp 1: `Admin`

USR · Quản trị người dùng (FR-USR-01, FR-USR-04 phần gỡ username) — api doc §4.1.2–4.1.6.

Chỉ `Admin`. Không có endpoint tạo, sửa hồ sơ hay xoá: tài khoản và hồ sơ chỉ đến từ import (BR-06, BR-20). Controller không có `if` nghiệp vụ nào — mọi luật nằm trong handler.

##### `GET /api/v1/users`

*Action* `List` · *Quyền* kế thừa lớp controller

FR-USR-01 · Tra cứu người dùng.

Lỗi: VALIDATION_FAILED · FORBIDDEN_ROLE.

##### `GET /api/v1/users/{id:int}`

*Action* `Get` · *Quyền* kế thừa lớp controller

FR-USR-01 · Chi tiết một tài khoản.

Lỗi: FORBIDDEN_ROLE · NOT_FOUND.

##### `PUT /api/v1/users/{id:int}/roles/{role}`

*Action* `GrantRole` · *Quyền* kế thừa lớp controller

FR-USR-01 · Cấp một role (`Admin`, `ProgramManager`). Idempotent.

Lỗi: VALIDATION_FAILED · ROLE_NOT_GRANTABLE · PROGRAM_MANAGER_REQUIRES_LECTURER · ADMIN_NOT_ALLOWED_FOR_STUDENT · FORBIDDEN_ROLE · NOT_FOUND.

##### `DELETE /api/v1/users/{id:int}/roles/{role}`

*Action* `RevokeRole` · *Quyền* kế thừa lớp controller

FR-USR-01 · Thu hồi một role (`Admin`, `ProgramManager`). Idempotent.

Lỗi: VALIDATION_FAILED · ROLE_NOT_GRANTABLE · LAST_ACTIVE_ADMIN · CONFLICT · FORBIDDEN_ROLE · NOT_FOUND.

##### `POST /api/v1/users/{id:int}/deactivate`

*Action* `Deactivate` · *Quyền* kế thừa lớp controller

FR-USR-01 · Vô hiệu hoá tài khoản và thu hồi mọi phiên. Idempotent.

Lỗi: LAST_ACTIVE_ADMIN · CONFLICT · FORBIDDEN_ROLE · NOT_FOUND.

##### `POST /api/v1/users/{id:int}/activate`

*Action* `Activate` · *Quyền* kế thừa lớp controller

FR-USR-01 · Kích hoạt lại tài khoản. Idempotent.

Lỗi: FORBIDDEN_ROLE · NOT_FOUND.

##### `POST /api/v1/users/{id:int}/github-username/release`

*Action* `ReleaseGitHubUsername` · *Quyền* kế thừa lớp controller

FR-USR-04 · Gỡ GitHub username bị chiếm, kèm lý do bắt buộc.

Lỗi: VALIDATION_FAILED · GITHUB_USERNAME_NOT_SET · FORBIDDEN_ROLE · NOT_FOUND.

---

## ACD · Kỳ học, lớp, nhóm, mốc

### ImportBatchesController

`/api/v1/import-batches` · `TeamsController.cs` · 1 action · lớp 1: `Admin, ProgramManager`

ACD · Tra cứu trạng thái một lần import — api doc §4.2 (FR-ACD-02, FR-ACD-06).

Tách khỏi `TermsController` vì api doc đặt nó ở `/import-batches/{id}`: một lần import danh sách giảng viên không thuộc kỳ nào, nên route theo kỳ sẽ sai với FR-ACD-06.

##### `GET /api/v1/import-batches/{id:int}`

*Action* `Get` · *Quyền* kế thừa lớp controller

FR-ACD-02, 06 · Trạng thái một lần import kèm LỖI THEO DÒNG. Đây là endpoint client poll sau khi nhận `202`.

`status = Completed` KHÔNG có nghĩa là mọi dòng đều vào được: xem `succeededRows`, `failedRows` và `errors`. Lỗi: FORBIDDEN_ROLE · NOT_FOUND.

### RoundsController

`/api/v1/rounds` · `RoundsController.cs` · 8 action · lớp 1: `đã đăng nhập`

ACD · Cấu hình và vòng đời của một mốc — api doc §4.2 (FR-ACD-04, FR-ACD-08).

Ghi là của `ProgramManager` (SRS 1.1: cấu hình nghiệp vụ thuộc PM, Admin chỉ vận hành kỹ thuật). Đọc mở cho mọi người đăng nhập, vì "mốc nào đang mở" là thứ mọi vai cần biết.

Vòng đời mốc áp dụng NGUYÊN VẸN cho cả 5 loại mốc (FR-ACD-08 [v1.1]): không có endpoint nào ở đây rẽ nhánh theo `MilestoneType`.

##### `GET /api/v1/rounds/{id:int}`

*Action* `Get` · *Quyền* kế thừa lớp controller

FR-ACD-04 · Chi tiết một mốc kèm vai hội đồng, tài liệu bắt buộc và khung.

Lỗi: NOT_FOUND.

##### `PATCH /api/v1/rounds/{id:int}`

*Action* `Update` · *Quyền* `ProgramManager`

FR-ACD-04 · Sửa cấu hình một mốc. CHỈ khi mốc còn `Draft` hoặc `SlotRegistration`.

Mốc `SecondDefense` KHÔNG có `frameworkId` mà có `sourceRoundId` (SRS §5.5.1) ⚠ SRS §5.4 #7. Lỗi: VALIDATION_FAILED · ROUND_NOT_CONFIGURABLE · ROUND_CLOSED · ROUND_SEQUENCE_TAKEN · FRAMEWORK_NOT_PUBLISHED · FRAMEWORK_MILESTONE_TYPE_MISMATCH · FRAMEWORK_NOT_ALLOWED_FOR_SECOND_DEFENSE · SOURCE_ROUND_REQUIRED · SOURCE_ROUND_NOT_ALLOWED · SOURCE_ROUND_NOT_IN_SAME_TERM · SOURCE_ROUND_NOT_BINDING · FORBIDDEN_ROLE · NOT_FOUND.

##### `PUT /api/v1/rounds/{id:int}/council-roles`

*Action* `ReplaceCouncilRoles` · *Quyền* `ProgramManager`

FR-ACD-04 · Thay cả thành phần hội đồng của mốc — chỗ hiện thực *"hội đồng động"*.

⚠ Thành phần hội đồng của Council 1.2 và Council 2 chưa được chốt (SRS §5.4 #1); mặc định hiện tại là đề xuất của nhóm, và vì nó là dữ liệu nên PM sửa được ở đây mà không cần redeploy (NFR-21). Lỗi: VALIDATION_FAILED · ROUND_NOT_CONFIGURABLE · ROUND_CLOSED · FORBIDDEN_ROLE · NOT_FOUND.

##### `GET /api/v1/rounds/{id:int}/required-artifact-types`

*Action* `GetRequiredArtifactTypes` · *Quyền* kế thừa lớp controller

FR-ACD-04 · Tập tài liệu bắt buộc của mốc, kèm danh mục tag đang hoạt động để chọn.

Lỗi: NOT_FOUND.

##### `PUT /api/v1/rounds/{id:int}/required-artifact-types`

*Action* `ReplaceRequiredArtifactTypes` · *Quyền* `ProgramManager`

FR-ACD-04 [v1.1] · Thay CẢ tập tài liệu bắt buộc của mốc. Chỉ tag đang hoạt động.

Tập này quyết định `Submissions.IsIncomplete` tại `LockAt` (FR-EVD-05), nên nó chỉ sửa được khi mốc còn `Draft`/`SlotRegistration` ⚠ SRS §5.4 #6. Lỗi: VALIDATION_FAILED · ARTIFACT_TYPE_INACTIVE · ROUND_NOT_CONFIGURABLE · ROUND_CLOSED · FORBIDDEN_ROLE · NOT_FOUND.

#### FR-ACD-08 · Vòng đời mốc

##### `GET /api/v1/rounds/{id:int}/transitions/preflight`

*Action* `PreflightTransition` · *Quyền* `ProgramManager`

FR-ACD-08 · Kiểm TRƯỚC điều kiện chuyển trạng thái. KHÔNG chuyển gì.

Trả về các bước đi được từ trạng thái hiện tại, mỗi bước kèm danh sách điều kiện. Mục có `status = Deferred` là điều kiện CHƯA KIỂM ĐƯỢC vì thuộc module SCH hoặc TRI chưa hiện thực — chúng không chặn bước chuyển, và `pendingFunction` nói FR nào sẽ cấp dữ liệu. Lỗi: FORBIDDEN_ROLE · NOT_FOUND.

##### `POST /api/v1/rounds/{id:int}/transitions`

*Action* `Transition` · *Quyền* `ProgramManager`

FR-ACD-08 · Chuyển trạng thái mốc. KHÔNG nhảy cóc; quay lui chỉ `SlotRegistration → Draft` và phải có lý do.

Ba lý do từ chối có ba mã riêng: `423 ROUND_CLOSED` (mốc đã khoá sổ), `409 TRANSITION_NOT_ALLOWED` (nhảy cóc), và `409 TRANSITION_PRECONDITIONS_NOT_MET` kèm `blockers` liệt kê mục còn thiếu. Lỗi: VALIDATION_FAILED · ROUND_CLOSED · TRANSITION_NOT_ALLOWED · TRANSITION_PRECONDITIONS_NOT_MET · FORBIDDEN_ROLE · NOT_FOUND.

##### `GET /api/v1/rounds/{id:int}/progress`

*Action* `GetProgress` · *Quyền* `ProgramManager`

FR-RPT-01 · Bảng tiến độ của một mốc: slot, bộ minh chứng, quan sát, xung đột, quyết định, kết luận (`SCR-27`).

Chỉ `ProgramManager` — `SCR-27` trong bảng Screen Authorization chỉ có một dấu X. Không có lớp 2 của `NFR-05`, và đó là đúng: bảng tiến độ là cái nhìn toàn mốc, không thuộc nhóm hay hội đồng nào, nên không có phân công nào để kiểm. Lỗi: NOT_FOUND · FORBIDDEN_ROLE.

### TeamsController

`/api/v1/teams` · `TeamsController.cs` · 3 action · lớp 1: `đã đăng nhập`

ACD · Một nhóm — api doc §4.2 (FR-ACD-03, FR-ACD-05).

Controller này có HAI mức phân quyền khác nhau, và đó là chỗ LỚP 2 của NFR-05 xuất hiện lần đầu trong hệ thống:

• `PATCH /teams/{id}` là của `ProgramManager` — lớp 1 (account role) là đủ.

• `PATCH /teams/{id}/description` là của `Student` **và** phải là LEADER của chính nhóm đó (BR-05). Role mở cửa, phân công mới quyết định — hai lớp trả hai mã lỗi khác nhau, `FORBIDDEN_ROLE` và `FORBIDDEN_ASSIGNMENT`, và NFR-05 yêu cầu test phủ cả hai.

##### `GET /api/v1/teams/{id:int}`

*Action* `Get` · *Quyền* kế thừa lớp controller

FR-ACD-03 · Chi tiết một nhóm kèm thành viên và GVHD.

Mở cho mọi người đăng nhập: thành viên nhóm cần xem nhóm mình, hội đồng cần xem nhóm mình chấm, và danh sách đề tài của một kỳ không phải thông tin bí mật trong trường. Lỗi: NOT_FOUND.

##### `PATCH /api/v1/teams/{id:int}`

*Action* `Update` · *Quyền* `ProgramManager`

FR-ACD-03 · Sửa tên, trạng thái và thành phần nhóm. CHỈ trước khi mốc đầu tiên của kỳ mở đăng ký slot.

Lỗi: VALIDATION_FAILED · TEAM_COMPOSITION_LOCKED · TEAM_LEADER_REQUIRED · TEAM_TOO_MANY_SUPERVISORS · TEAM_PRIMARY_SUPERVISOR_REQUIRED · STUDENT_ALREADY_IN_TEAM · FORBIDDEN_ROLE · NOT_FOUND.

##### `PATCH /api/v1/teams/{id:int}/description`

*Action* `UpdateDescription` · *Quyền* `Student`

FR-ACD-05 · Leader sửa mô tả đề tài của nhóm mình. Độ ưu tiên `Could`.

Endpoint ĐẦU TIÊN của hệ thống dùng assignment guard: role `Student` là lớp 1, "phải là leader của chính nhóm này" là lớp 2 (BR-05). Lỗi: FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT · NOT_FOUND.

### TermsController

`/api/v1/terms` · `TermsController.cs` · 16 action · lớp 1: `đã đăng nhập`

ACD · Kỳ học và những gì khai theo kỳ: các phần OGA, import, nhóm, chuỗi mốc — api doc §4.2 (FR-ACD-01, 02, 03, 04, 06, 07, 09).

**Phân quyền của controller này là `ProgramManager`, không phải `Admin`** — SRS 1.1 chuyển cấu hình nghiệp vụ (kỳ, OGA, khung, chuỗi mốc) từ ADM sang PM, vì phiếu v1.1 §3.2c giao Admin CHỈ phần vận hành kỹ thuật. Ngoại lệ duy nhất là import danh sách giảng viên: FR-ACD-06 cho cả `Admin` và `ProgramManager`.

Các endpoint ĐỌC mở cho mọi người đã đăng nhập: GVHD cần trọng số OGA để hiểu điểm mình nhập (FR-OBS-03), sinh viên cần biết mốc nào đang mở. Lọc dữ liệu vẫn áp tại chỗ sinh dữ liệu (NFR-05) — ở đây không có gì để lọc vì kỳ và mốc là cấu hình công khai trong trường.

#### FR-ACD-01 · Kỳ học

##### `GET /api/v1/terms`

*Action* `List` · *Quyền* kế thừa lớp controller

FR-ACD-01 · Danh sách kỳ học. Mọi người đăng nhập đều đọc được.

Lỗi: VALIDATION_FAILED.

##### `GET /api/v1/terms/{id:int}`

*Action* `Get` · *Quyền* kế thừa lớp controller

FR-ACD-01 · Chi tiết một kỳ.

Lỗi: NOT_FOUND.

##### `POST /api/v1/terms`

*Action* `Create` · *Quyền* `ProgramManager`

FR-ACD-01 · Tạo một kỳ. Bảy phần OGA của syllabus được SEED luôn cho kỳ đó (FR-ACD-07).

Lỗi: VALIDATION_FAILED · TERM_CODE_TAKEN · BASELINE_DEADLINE_OUTSIDE_TERM · FORBIDDEN_ROLE.

##### `PATCH /api/v1/terms/{id:int}`

*Action* `Update` · *Quyền* `ProgramManager`

FR-ACD-01 · Sửa một kỳ, gồm ĐẶT và GIA HẠN hạn chốt baseline.

Lỗi: VALIDATION_FAILED · BASELINE_DEADLINE_OUTSIDE_TERM · FORBIDDEN_ROLE · NOT_FOUND.

##### `DELETE /api/v1/terms/{id:int}`

*Action* `Delete` · *Quyền* `ProgramManager`

FR-ACD-01 · Xoá một kỳ. CHỈ khi kỳ chưa có nhóm nào.

Lỗi: TERM_HAS_TEAMS · FORBIDDEN_ROLE · NOT_FOUND.

#### FR-ACD-07 · Các phần OGA

##### `GET /api/v1/terms/{id:int}/oga-components`

*Action* `GetOgaComponents` · *Quyền* kế thừa lớp controller

FR-ACD-07 · Bảy phần OGA của kỳ kèm trạng thái khoá. Mọi người đăng nhập đọc được: GVHD cần trọng số và điểm sàn để hiểu điểm mình nhập (FR-OBS-03).

Lỗi: NOT_FOUND.

##### `PUT /api/v1/terms/{id:int}/oga-components`

*Action* `ReplaceOgaComponents` · *Quyền* `ProgramManager`

FR-ACD-07 · Thay cả bộ phần OGA. Tổng trọng số phải bằng 100.

Lỗi: VALIDATION_FAILED · OGA_WEIGHT_SUM_INVALID · OGA_COMPONENTS_LOCKED · FORBIDDEN_ROLE · NOT_FOUND.

#### FR-ACD-02, 06 · Import

##### `POST /api/v1/terms/{id:int}/imports/lecturers`

*Action* `ImportLecturers` · *Quyền* `Admin, ProgramManager`

FR-ACD-06 · Import danh sách giảng viên. BẤT ĐỒNG BỘ: trả `202` kèm id của lần import, client poll `GET /import-batches/{id}`.

Cả `Admin` và `ProgramManager` — đây là ngoại lệ duy nhất trong controller này, theo đúng actor của FR-ACD-06.

Cột bắt buộc trong file: `email`, `lecturerCode`, `fullName`; tuỳ chọn `department`. Tên cột được so sau khi bỏ khoảng trắng và hạ chữ thường.

Lỗi: VALIDATION_FAILED · IMPORT_FILE_REQUIRED · UNSUPPORTED_MEDIA_TYPE · PAYLOAD_TOO_LARGE · FORBIDDEN_ROLE · NOT_FOUND.

##### `POST /api/v1/terms/{id:int}/imports/teams`

*Action* `ImportTeams` · *Quyền* `ProgramManager`

FR-ACD-02 · Import danh sách nhóm của một kỳ. BẤT ĐỒNG BỘ như trên; báo lỗi THEO DÒNG và dòng hợp lệ vẫn được import.

MỘT DÒNG = MỘT SINH VIÊN. Cột bắt buộc: `projectCode`, `nameEn`, `studentEmail`, `studentCode`, `studentFullName`, `isLeader`; tuỳ chọn `nameVi`, `description`, `major`, `cohort`, `supervisorEmail`, `secondSupervisorEmail`.

GVHD phải ĐÃ được import bằng FR-ACD-06 — file nhóm không tạo tài khoản giảng viên.

Lỗi: như endpoint trên.

##### `GET /api/v1/terms/{id:int}/imports`

*Action* `ListImports` · *Quyền* `Admin, ProgramManager`

FR-ACD-02, 06 · Lịch sử import của một kỳ, mới nhất trước.

Lỗi: FORBIDDEN_ROLE · NOT_FOUND.

#### FR-ACD-03 · Nhóm

##### `GET /api/v1/terms/{id:int}/teams`

*Action* `ListTeams` · *Quyền* `ProgramManager`

FR-ACD-03 · Danh sách nhóm của một kỳ.

Lỗi: VALIDATION_FAILED · FORBIDDEN_ROLE · NOT_FOUND.

##### `POST /api/v1/terms/{id:int}/teams`

*Action* `CreateTeam` · *Quyền* `ProgramManager`

FR-ACD-03 · Tạo một nhóm bằng tay. Đúng một leader, tối đa 2 GVHD.

Lỗi: VALIDATION_FAILED · TEAM_PROJECT_CODE_TAKEN · TEAM_LEADER_REQUIRED · TEAM_TOO_MANY_SUPERVISORS · TEAM_PRIMARY_SUPERVISOR_REQUIRED · STUDENT_ALREADY_IN_TEAM · FORBIDDEN_ROLE · NOT_FOUND.

#### FR-ACD-04 · Chuỗi mốc

##### `GET /api/v1/terms/{id:int}/rounds`

*Action* `ListRounds` · *Quyền* kế thừa lớp controller

FR-ACD-04 · Chuỗi mốc của một kỳ, theo thứ tự. Mọi người đăng nhập đọc được: mỗi vai cần biết mốc nào đang mở để biết việc của mình.

Lỗi: VALIDATION_FAILED · NOT_FOUND.

##### `POST /api/v1/terms/{id:int}/rounds`

*Action* `CreateRound` · *Quyền* `ProgramManager`

FR-ACD-04 · Tạo một mốc trong chuỗi mốc của kỳ.

Lỗi: VALIDATION_FAILED · ROUND_SEQUENCE_TAKEN · FRAMEWORK_NOT_PUBLISHED · FRAMEWORK_MILESTONE_TYPE_MISMATCH · FRAMEWORK_NOT_ALLOWED_FOR_SECOND_DEFENSE · SOURCE_ROUND_REQUIRED · SOURCE_ROUND_NOT_ALLOWED · SOURCE_ROUND_NOT_IN_SAME_TERM · SOURCE_ROUND_NOT_BINDING · ARTIFACT_TYPE_INACTIVE · FORBIDDEN_ROLE · NOT_FOUND.

#### FR-ACD-09 · Clone chuỗi mốc

##### `POST /api/v1/terms/{id:int}/rounds/clone`

*Action* `CloneRounds` · *Quyền* `ProgramManager`

FR-ACD-09 · Clone chuỗi mốc từ một kỳ đã có sang kỳ này. Kỳ đích phải CHƯA CÓ MỐC nào.

Lỗi: VALIDATION_FAILED · TARGET_TERM_HAS_ROUNDS · SOURCE_TERM_HAS_NO_ROUNDS · FRAMEWORK_NO_PUBLISHED_VERSION · FORBIDDEN_ROLE · NOT_FOUND · CONFLICT.

##### `GET /api/v1/terms/{id:int}/rounds/clone-preview`

*Action* `CloneRoundsPreview` · *Quyền* `ProgramManager`

FR-ACD-09 · Xem trước cái gì được clone và cái gì KHÔNG. Không thay đổi gì.

Lỗi: VALIDATION_FAILED · FORBIDDEN_ROLE · NOT_FOUND.

---

## REG · Đăng ký đề tài và use case

### DemoWorkflowsController

`/api/v1/demo-workflows` · `DemoWorkflowsController.cs` · 2 action · lớp 1: `đã đăng nhập`

REG · Một demo workflow — api doc §4.3 (FR-REG-08, FR-REG-09).

##### `PATCH /api/v1/demo-workflows/{id:int}`

*Action* `Update` · *Quyền* `Student, Lecturer`

FR-REG-08, 09 · Sửa một demo workflow.

**Người được sửa đổi theo trạng thái chốt.** Trước khi chốt: chỉ leader (BR-05). Sau khi chốt: leader nhận `423 DEMO_WORKFLOWS_FROZEN`, còn GVHD của nhóm **hoặc phản biện của nhóm** sửa được nhưng phải kèm `changeNote` — đúng FR-REG-09 ("sau đó chỉ đổi khi có ghi chú của GVHD hoặc phản biện"), và ghi chú đó đi vào `AuditLogs`.

Phản biện = giảng viên có vai `Reviewer` ở hội đồng của một lượt review nào của nhóm (`CouncilMembers` của module SCH). Giảng viên không thuộc hai vai đó nhận `403 FORBIDDEN_ASSIGNMENT`.

Lỗi: VALIDATION_FAILED · DEMO_WORKFLOW_USE_CASE_NOT_IN_TEAM · DEMO_WORKFLOW_CHANGE_NOTE_REQUIRED · DEMO_WORKFLOWS_FROZEN · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT · NOT_FOUND.

##### `DELETE /api/v1/demo-workflows/{id:int}`

*Action* `Delete` · *Quyền* `Student`

FR-REG-08 · Leader xoá một demo workflow CHƯA chốt.

Xoá cứng — khác use case, vốn dùng trạng thái `Dropped` (FR-REG-06): một workflow chưa chốt thì chưa ai ngoài nhóm nhìn thấy nó.

Sau khi chốt thì KHÔNG xoá được, kể cả GVHD: danh sách đã chốt là tập hạng mục mà quyết định Review 2 công bố dựa trên, nên bỏ một workflow khỏi nó là làm hẹp phạm vi sau khi đã công bố. Sửa cho đúng thì được (`PATCH`), bỏ đi thì không.

Lỗi: DEMO_WORKFLOWS_FROZEN · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT · NOT_FOUND.

### RegistrationVersionsController

`/api/v1/registration-versions` · `RegistrationVersionsController.cs` · 6 action · lớp 1: `đã đăng nhập`

REG · Một phiên bản phiếu đăng ký — api doc §4.3 (FR-REG-02…05).

Tách khỏi `TeamRegistrationController` vì api doc đặt bốn endpoint này ở `/registration-versions/{id}`: chúng tác động lên MỘT phiên bản, và nhóm của phiên bản được suy ra từ chính nó. Phân quyền vẫn áp theo NHÓM — id phiên bản là số tuần tự đoán được (api doc §1.7).

##### `GET /api/v1/registration-versions/{id:int}`

*Action* `Get` · *Quyền* kế thừa lớp controller

FR-REG-01…05 · Một phiên bản kèm tính năng và Record of Changes.

Lỗi: FORBIDDEN_ASSIGNMENT · NOT_FOUND.

##### `PATCH /api/v1/registration-versions/{id:int}`

*Action* `Update` · *Quyền* `Student`

FR-REG-02 · Leader sửa tính năng và Record of Changes của một bản `Draft`.

Mỗi dòng Record of Changes phải gắn với một action item của Review 1 (`reasonActionItemId`) hoặc ghi một căn cứ khác (`reference`) — FR-REG-02.

Hai mã lỗi khác nhau cho hai lý do không sửa được: `REGISTRATION_INITIAL_VERSION_IMMUTABLE` (`423`, bản v1.0 — thử lại vô ích) và `REGISTRATION_VERSION_NOT_DRAFT` (`409`, bản đã gửi — GVHD trả lại là sửa được tiếp).

Lỗi: VALIDATION_FAILED · REGISTRATION_CHANGE_REASON_REQUIRED · REGISTRATION_INITIAL_VERSION_IMMUTABLE · REGISTRATION_VERSION_NOT_DRAFT · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT · NOT_FOUND.

##### `POST /api/v1/registration-versions/{id:int}/submit`

*Action* `Submit` · *Quyền* `Student`

FR-REG-03 · Leader gửi phiên bản cho GVHD. `multipart/form-data`.

Bắt buộc có file; server lưu SHA-256 của nó (NFR-12) để về sau trả lời được câu "bản GVHD duyệt có đúng là bản nhóm gửi không".

Lỗi: VALIDATION_FAILED · REGISTRATION_FILE_REQUIRED · PAYLOAD_TOO_LARGE · UNSUPPORTED_MEDIA_TYPE · REGISTRATION_INITIAL_VERSION_IMMUTABLE · REGISTRATION_VERSION_NOT_DRAFT · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT · NOT_FOUND.

##### `POST /api/v1/registration-versions/{id:int}/approve`

*Action* `Approve` · *Quyền* `Lecturer`

FR-REG-04 · GVHD duyệt một phiên bản đã gửi.

Lỗi: REGISTRATION_VERSION_NOT_SUBMITTED · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT · NOT_FOUND.

##### `POST /api/v1/registration-versions/{id:int}/return`

*Action* `Return` · *Quyền* `Lecturer`

FR-REG-04 · GVHD trả lại một phiên bản đã gửi. BẮT BUỘC kèm nhận xét.

Nhận xét có mã lỗi riêng `REGISTRATION_RETURN_COMMENT_REQUIRED`, không gộp vào `VALIDATION_FAILED`: nó là một quy tắc nghiệp vụ của FR-REG-04, không phải một lỗi hình dạng đầu vào (CLAUDE.md §3.2).

Lỗi: VALIDATION_FAILED · REGISTRATION_RETURN_COMMENT_REQUIRED · REGISTRATION_VERSION_NOT_SUBMITTED · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT · NOT_FOUND.

##### `POST /api/v1/registration-versions/{id:int}/baseline`

*Action* `SetBaseline` · *Quyền* `Lecturer`

FR-REG-05 · GVHD chốt một phiên bản đã duyệt làm baseline.

Chỉ TRƯỚC `Terms.BaselineDeadline`, và mỗi nhóm đúng một baseline (BR-25). Kỳ chưa đặt hạn thì bị từ chối bằng mã riêng `BASELINE_DEADLINE_NOT_SET` — coi "không có hạn" là "lúc nào cũng được" sẽ bỏ hẳn một nửa của BR-25.

Sau khi chốt, nhóm được thông báo và KHÔNG tạo được phiên bản phiếu nào nữa.

Lỗi: REGISTRATION_VERSION_NOT_APPROVED · BASELINE_DEADLINE_NOT_SET · BASELINE_DEADLINE_PASSED · REGISTRATION_BASELINE_EXISTS · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT · NOT_FOUND · CONFLICT.

### TeamRegistrationController

`/api/v1/teams` · `TeamRegistrationController.cs` · 11 action · lớp 1: `đã đăng nhập`

REG · Phạm vi và truy vết của MỘT NHÓM — api doc §4.3 (FR-REG-01…10).

Mọi endpoint ở đây là LỚP 2 của NFR-05: role mở cửa, phân công quyết định. Ba luật phân quyền khác nhau và đừng trộn:

• **Đọc** — thành viên nhóm, GVHD của nhóm, hoặc `ProgramManager` (`RegistrationAccess.EnsureCanReadAsync`). Nội dung phiếu đăng ký là dữ liệu riêng của nhóm, nên sinh viên nhóm khác nhận `403 FORBIDDEN_ASSIGNMENT`.

• **Ghi của nhóm** — chỉ LEADER (`BR-05`): tạo phiên bản, sửa, gửi, khai use case, đăng ký workflow.

• **Ghi của GVHD** — chỉ GVHD CỦA CHÍNH NHÓM ĐÓ (`BR-01`): duyệt, trả lại, chốt baseline, xác nhận use case, chốt danh sách workflow.

`[Authorize(Roles = ...)]` ở đây là lớp 1 và nó KHÔNG đủ — handler luôn gọi thêm assignment guard, và hai lớp trả hai mã lỗi khác nhau: `FORBIDDEN_ROLE` và `FORBIDDEN_ASSIGNMENT` (NFR-05 yêu cầu test phủ cả hai).

#### FR-REG-01…05 · Phiên bản phiếu đăng ký

##### `POST /api/v1/teams/{id:int}/registration-versions/v1`

*Action* `LoadInitialVersion` · *Quyền* `ProgramManager, Lecturer`

FR-REG-01 · Nạp phiếu đăng ký v1.0 của nhóm kèm danh sách tính năng. `multipart/form-data`.

Bản v1.0 được tạo thẳng ở trạng thái `Approved` và **không bao giờ sửa được** (BR-25): nó là tờ phiếu đã đăng ký với Nhà trường, không phải thứ nhóm soạn trong hệ thống.

Người thực hiện: `ProgramManager` (nạp hàng loạt), hoặc GVHD của chính nhóm đó.

Lỗi: VALIDATION_FAILED · REGISTRATION_FILE_REQUIRED · PAYLOAD_TOO_LARGE · UNSUPPORTED_MEDIA_TYPE · REGISTRATION_INITIAL_VERSION_EXISTS · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT · NOT_FOUND.

##### `GET /api/v1/teams/{id:int}/registration-versions`

*Action* `ListVersions` · *Quyền* kế thừa lớp controller

FR-REG-01…05 · Chuỗi phiên bản phiếu đăng ký của nhóm, mới nhất trước.

Lỗi: FORBIDDEN_ASSIGNMENT · NOT_FOUND.

##### `POST /api/v1/teams/{id:int}/registration-versions`

*Action* `CreateVersion` · *Quyền* `Student`

FR-REG-02 · Leader tạo phiên bản phiếu mới từ bản gần nhất.

Tính năng được CHÉP từ bản trước; sửa chúng và viết Record of Changes là việc của `PATCH /registration-versions/{id}`. Bị chặn khi nhóm đã có baseline (BR-25).

Lỗi: REGISTRATION_INITIAL_VERSION_MISSING · REGISTRATION_BASELINE_EXISTS · REGISTRATION_VERSION_PENDING · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT · NOT_FOUND · CONFLICT.

#### FR-REG-06, 07 · Sổ use case

##### `GET /api/v1/teams/{id:int}/use-cases`

*Action* `ListUseCases` · *Quyền* kế thừa lớp controller

FR-REG-06 · Sổ use case của nhóm.

Lỗi: VALIDATION_FAILED · FORBIDDEN_ASSIGNMENT · NOT_FOUND.

##### `POST /api/v1/teams/{id:int}/use-cases`

*Action* `CreateUseCase` · *Quyền* `Student`

FR-REG-06 · Leader thêm một use case vào sổ use case của nhóm.

Lỗi: VALIDATION_FAILED · USE_CASE_CODE_TAKEN · USE_CASE_FEATURE_NOT_IN_BASELINE · USE_CASE_CHANGE_NOTE_REQUIRED · USE_CASES_LOCKED · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT · NOT_FOUND.

##### `POST /api/v1/teams/{id:int}/use-cases/confirm`

*Action* `ConfirmUseCases` · *Quyền* `Lecturer`

FR-REG-07 · GVHD xác nhận trạng thái use case — từng cái hoặc hàng loạt.

Để trống `useCaseIds` là xác nhận MỌI use case chưa bị bỏ của nhóm. Use case đã `Dropped` bị bỏ qua: thứ cần GVHD xem ở chúng là ghi chú lý do, không phải trạng thái.

Xác nhận bị XOÁ nếu nhóm đổi trạng thái sau đó (FR-REG-07).

Lỗi: USE_CASES_LOCKED · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT · NOT_FOUND.

#### FR-REG-08, 09 · Demo workflow

##### `GET /api/v1/teams/{id:int}/demo-workflows`

*Action* `ListDemoWorkflows` · *Quyền* kế thừa lớp controller

FR-REG-08, 09 · Danh sách demo workflow của nhóm, kèm trạng thái chốt và lý do chưa chốt được.

Trả kèm `freezeBlockers` (điều kiện BR-26 còn thiếu) và `uncoveredActors` (main actor chưa workflow nào có — BR-26 chỉ CẢNH BÁO, không chặn), để màn hình của leader thấy ngay còn thiếu gì thay vì chờ GVHD bấm chốt mới biết.

Lỗi: FORBIDDEN_ASSIGNMENT · NOT_FOUND.

##### `POST /api/v1/teams/{id:int}/demo-workflows`

*Action* `CreateDemoWorkflow` · *Quyền* `Student`

FR-REG-08 · Leader đăng ký một demo workflow.

Trần **7 workflow** được áp ngay ở đây; sàn **4 workflow** và luật "ít nhất một nhánh ngoại lệ" chỉ áp LÚC CHỐT (BR-26) — nhóm phải tạo được cái thứ nhất trước khi có cái thứ tư.

Lỗi: VALIDATION_FAILED · DEMO_WORKFLOW_CODE_TAKEN · DEMO_WORKFLOW_LIMIT_REACHED · DEMO_WORKFLOW_USE_CASE_NOT_IN_TEAM · DEMO_WORKFLOWS_FROZEN · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT · NOT_FOUND.

##### `POST /api/v1/teams/{id:int}/demo-workflows/freeze`

*Action* `FreezeDemoWorkflows` · *Quyền* `Lecturer`

FR-REG-09 · Chốt danh sách demo workflow của nhóm.

Kiểm BR-26 trước khi chốt — 4–7 workflow, ít nhất một nhánh ngoại lệ, mỗi workflow bao phủ ít nhất một use case — và trả về danh sách thiếu gì nếu chưa đủ.

Hiện chỉ GVHD của nhóm chốt bằng tay. Đường TỰ ĐỘNG khi quyết định Review 2 được công bố thuộc `FR-TRI-06` và sẽ gọi chính lệnh này; nhánh của phản biện mở được khi module SCH có `CouncilMembers`.

Lỗi: DEMO_WORKFLOWS_ALREADY_FROZEN · DEMO_WORKFLOWS_NOT_READY_TO_FREEZE · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT · NOT_FOUND · CONFLICT.

#### FR-REG-10 · Ma trận truy vết

##### `GET /api/v1/teams/{id:int}/traceability-matrix`

*Action* `GetTraceabilityMatrix` · *Quyền* kế thừa lớp controller

FR-REG-10 · Ma trận truy vết: tính năng baseline → use case → workflow → kết quả demo.

Kèm danh sách tính năng **chưa có use case hoàn thành**. "Hoàn thành" theo BR-33 — chỉ khi demo đạt, không theo lời khai của nhóm; khoảng cách giữa hai thứ đó nằm ở `claimedButNotVerifiedCount`.

Nhóm chưa chốt baseline thì ma trận dựng trên phiên bản mới nhất và `baselineVersionLabel` là `null`.

Lỗi: FORBIDDEN_ASSIGNMENT · NOT_FOUND.

##### `GET /api/v1/teams/{id:int}/traceability-matrix/export`

*Action* `ExportTraceabilityMatrix` · *Quyền* kế thừa lớp controller

FR-REG-10 · Xuất ma trận truy vết ra `.xlsx` để đưa vào hồ sơ minh chứng.

**Endpoint này KHÔNG dùng envelope `{success, data, meta}`**, và đó là có chủ ý: nó trả về một TỆP, không phải JSON. Bọc một file xlsx trong envelope sẽ buộc client giải base64 trước khi mở được, và `204 No Content` cũng không có envelope vì cùng lý do — hình dạng do ngữ nghĩa HTTP quyết định (api doc §1.4a).

Lỗi: FORBIDDEN_ASSIGNMENT · NOT_FOUND.

### UseCasesController

`/api/v1/use-cases` · `UseCasesController.cs` · 1 action · lớp 1: `đã đăng nhập`

REG · Một use case — api doc §4.3 (FR-REG-06).

##### `PATCH /api/v1/use-cases/{id:int}`

*Action* `Update` · *Quyền* `Student`

FR-REG-06 · Leader sửa một use case.

`code` KHÔNG sửa được: nó là khoá nghiệp vụ và đã in trong Report 3 mà hội đồng đọc. `demoResult` và `aiCodeEvidence` cũng không: chúng là trụ External và Industry, do hội đồng và công cụ AI ghi (FR-OBS-05, FR-AI-02).

Đổi `teamStatus` thì xác nhận của GVHD bị XOÁ (FR-REG-07).

Lỗi: VALIDATION_FAILED · USE_CASE_FEATURE_NOT_IN_BASELINE · USE_CASE_CHANGE_NOTE_REQUIRED · USE_CASES_LOCKED · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT · NOT_FOUND.

---

## FWK · Khung đánh giá

### ClaimsController

`/api/v1/claims` · `ClaimsController.cs` · 4 action · lớp 1: `ProgramManager`

FWK · Một nhận định đã tồn tại: sửa định nghĩa, sửa nguồn bằng chứng, neo vào tiêu chuẩn, xoá — `docs/api/fwk.md` (FR-FWK-01, 02, 03).

Tách khỏi `FrameworksController` vì tài nguyên ở đây là NHẬN ĐỊNH, không phải khung: frontend giữ `claimId` trong tay sau khi tạo và không phải mang theo cả `frameworkId` cho mỗi lần sửa. Khung của nhận định được tra từ chính nhận định, và lần kiểm BR-21 chạy trên khung đó.

Mọi endpoint là `ProgramManager`: đây đều là thao tác GHI cấu hình nghiệp vụ (SRS 1.1). ĐỌC một nhận định thì qua `GET /frameworks/{id}/claims`, nơi `Lecturer` cũng xem được.

##### `PUT /api/v1/claims/{claimId:int}`

*Action* `Update` · *Quyền* kế thừa lớp controller

FR-FWK-01 · Thay CẢ định nghĩa của một nhận định. Khung phải còn `Draft` (BR-21).

`PUT` chứ không `PATCH`: nhận định có 15 cột và 8 trong số đó nhận `null` như một giá trị có nghĩa, nên `PATCH` sẽ cần tám cờ `clear*`. Gửi cả nhận định. `sources` trong body bị BỎ QUA ở đây — sửa nguồn qua `PUT .../sources`. Lỗi: VALIDATION_FAILED · FRAMEWORK_NOT_EDITABLE · CLAIM_CODE_TAKEN · CLAIM_CEILING_NOT_ALLOWED · CLAIM_SOURCE_AI_NOT_ALLOWED_FOR_INDIVIDUAL · FORBIDDEN_ROLE · NOT_FOUND.

##### `DELETE /api/v1/claims/{claimId:int}`

*Action* `Delete` · *Quyền* kế thừa lớp controller

FR-FWK-01 · Xoá một nhận định. Nguồn và neo tiêu chuẩn của nó đi theo.

Lỗi: FRAMEWORK_NOT_EDITABLE · FORBIDDEN_ROLE · NOT_FOUND.

##### `PUT /api/v1/claims/{claimId:int}/sources`

*Action* `ReplaceSources` · *Quyền* kế thừa lớp controller

FR-FWK-02 · Thay CẢ tập nguồn bằng chứng của nhận định: trụ nào xác minh nó, ghi tay hay dẫn xuất, và trụ dẫn xuất đo bằng `checkKey` nào.

Nhận định `Individual` KHÔNG được có nguồn Industry AI (BR-22) — metric của Analytics thì được. `checkKey` phải tồn tại trong danh mục quy tắc, metric hoặc kiểm tra AI; mã lỗi `CLAIM_SOURCE_CHECK_KEY_UNKNOWN` kèm `knownCheckKeys` để frontend hiện danh sách chọn ⚠ hai key của C1a và C3 còn là đề xuất (SRS §5.4 #4). Lỗi: VALIDATION_FAILED · FRAMEWORK_NOT_EDITABLE · CLAIM_SOURCE_CHECK_KEY_REQUIRED · CLAIM_SOURCE_CHECK_KEY_UNKNOWN · CLAIM_SOURCE_AI_NOT_ALLOWED_FOR_INDIVIDUAL · FORBIDDEN_ROLE · NOT_FOUND.

##### `PUT /api/v1/claims/{claimId:int}/standard-refs`

*Action* `ReplaceStandardRefs` · *Quyền* kế thừa lớp controller

FR-FWK-03 · Thay CẢ tập neo tiêu chuẩn của nhận định — nền của trụ "industry standard".

Tập dòng này trên toàn hệ thống CHÍNH LÀ *standards reference register* mà phiếu v1.1 §3.2f bàn giao ⚠ SRS v1.0 §5.3 #25 (Report 3 bỏ) ghi nhận FR-FWK-03 chỉ là `Should` trong khi register là cam kết. Nội dung hiện trên màn hình ghi nhận. Lỗi: VALIDATION_FAILED · FRAMEWORK_NOT_EDITABLE · FORBIDDEN_ROLE · NOT_FOUND.

### FrameworksController

`/api/v1/frameworks` · `FrameworksController.cs` · 14 action · lớp 1: `ReadRoles`

FWK · Khung đánh giá: nhận định, nguồn bằng chứng, ma trận điểm, publish và lịch sử phiên bản — `docs/api/fwk.md` (FR-FWK-01…05, 07).

**Chủ sở hữu là `ProgramManager`**, không còn `Admin`: SRS 1.1 chuyển cấu hình nghiệp vụ sang người điều phối đồ án, Admin chỉ vận hành kỹ thuật (phiếu v1.1 §3.2c). Mọi endpoint GHI ở đây là PM.

**Đọc mở thêm cho `Lecturer`** vì GVHD và thành viên hội đồng phải xem được bộ tiêu chí họ sắp chấm theo (Screen Authorization: SCR-19 cho PM, SUP, CNC). `Lecturer` là account ROLE NỀN của cả hai phân công đó — supervisor và council member là PHÂN CÔNG, không phải role (BR-01). KHÔNG mở cho `Student`: SCR-17, 18, 19 đều không có Student, và nội dung nhóm cần biết (`guidanceForTeams`) đến với họ qua màn hình ghi nhận của module OBS.

**Không có lớp 2 của NFR-05 ở module này.** Một khung không thuộc nhóm hay mốc nào — nó là cấu hình toàn hệ thống, nên không có phân công nào để kiểm. Lớp 2 xuất hiện khi dữ liệu gắn với một nhóm hoặc một lượt cụ thể, như `PATCH /teams/{id}/description` của FR-ACD-05.

**BR-31 cũng không áp ở đây**, dù module có nói tới trụ Industry. BR-31 chặn việc XEM MINH CHỨNG Industry của một nhóm trước khi lượt khoá đánh giá; `ClaimSources` chỉ khai *trụ nào xác minh nhận định này và đo bằng phép tính nào* — không có giá trị quan sát nào của nhóm nào trong đó. Lớp 3 sẽ xuất hiện ở OBS và TRI, nơi có `ClaimObservations` thật.

#### FR-FWK-01 · Khung

##### `GET /api/v1/frameworks`

*Action* `List` · *Quyền* `WriteRole`

FR-FWK-01 · Danh sách khung, lọc theo loại mốc và trạng thái (SCR-17).

Lỗi: VALIDATION_FAILED · FORBIDDEN_ROLE.

##### `GET /api/v1/frameworks/{id:int}`

*Action* `Get` · *Quyền* kế thừa lớp controller

FR-FWK-01 · Một khung kèm toàn bộ nhận định và ma trận điểm (SCR-18).

Lỗi: FORBIDDEN_ROLE · NOT_FOUND.

##### `POST /api/v1/frameworks`

*Action* `Create` · *Quyền* `WriteRole`

FR-FWK-01 · Tạo một khung NHÁP. Luôn ra phiên bản 1 ở `Draft`; phiên bản sau tạo qua `POST /frameworks/{id}/versions` (FR-FWK-05).

`milestoneType` KHÔNG nhận `SecondDefense`: mốc Council 2 kế thừa tiêu chí từ mốc nguồn (SRS §5.5.1). Lỗi: VALIDATION_FAILED · FRAMEWORK_CODE_VERSION_TAKEN · FRAMEWORK_PASS_SCORE_THRESHOLD_NOT_ALLOWED · FORBIDDEN_ROLE.

##### `PATCH /api/v1/frameworks/{id:int}`

*Action* `Update` · *Quyền* `WriteRole`

FR-FWK-01 · Sửa tên, văn bản căn cứ và ngưỡng điểm tổng của một khung còn `Draft`.

Mã và loại mốc KHÔNG sửa được — tạo khung mới thay vì sửa. Lỗi: VALIDATION_FAILED · FRAMEWORK_NOT_EDITABLE · FRAMEWORK_PASS_SCORE_THRESHOLD_NOT_ALLOWED · FORBIDDEN_ROLE · NOT_FOUND.

#### FR-FWK-01, 02 · Nhận định

##### `GET /api/v1/frameworks/{id:int}/claims`

*Action* `ListClaims` · *Quyền* kế thừa lớp controller

FR-FWK-01 · Bộ nhận định của khung, kèm nguồn và neo tiêu chuẩn (SCR-18).

Không phân trang — một khung có nhiều nhất vài chục nhận định. Lỗi: FORBIDDEN_ROLE · NOT_FOUND.

##### `POST /api/v1/frameworks/{id:int}/claims`

*Action* `CreateClaim` · *Quyền* `WriteRole`

FR-FWK-01 · Thêm một nhận định vào khung còn `Draft`, kèm cả tập nguồn (FR-FWK-02).

Mức trần CHỈ khai được ở khung `EligibilityCommittee` (FR-FWK-04); nhận định `Individual` KHÔNG được có nguồn Industry AI (BR-22). Lỗi: VALIDATION_FAILED · FRAMEWORK_NOT_EDITABLE · CLAIM_CODE_TAKEN · CLAIM_CEILING_NOT_ALLOWED · CLAIM_SOURCE_CHECK_KEY_REQUIRED · CLAIM_SOURCE_CHECK_KEY_UNKNOWN · CLAIM_SOURCE_AI_NOT_ALLOWED_FOR_INDIVIDUAL · FORBIDDEN_ROLE · NOT_FOUND.

#### FR-FWK-01 [v1.1] · Ma trận điểm

##### `GET /api/v1/frameworks/{id:int}/score-components`

*Action* `GetScoreComponents` · *Quyền* kế thừa lớp controller

FR-FWK-01 [v1.1] · Ma trận điểm của khung, kèm tổng trọng số và trạng thái khoá.

Khung không phải `DefenseCommittee` trả bộ RỖNG chứ không trả lỗi — đọc `allowsScoreComponents` của khung để biết có hiện tab này không. Lỗi: FORBIDDEN_ROLE · NOT_FOUND.

##### `PUT /api/v1/frameworks/{id:int}/score-components`

*Action* `ReplaceScoreComponents` · *Quyền* `WriteRole`

FR-FWK-01 [v1.1] · Thay CẢ BỘ thành phần điểm. Chỉ khung `DefenseCommittee`, và tổng `weightPercent` phải bằng 100.

⚠ Bộ thành phần cụ thể của Council 1.2 chưa được văn bản nào quy định (SRS §5.4 #3); vì nó là dữ liệu nên PM sửa được ở đây mà không cần redeploy (NFR-21). Lỗi: VALIDATION_FAILED · FRAMEWORK_NOT_EDITABLE · SCORE_COMPONENTS_NOT_ALLOWED · SCORE_COMPONENT_WEIGHT_SUM_INVALID · FORBIDDEN_ROLE · NOT_FOUND.

#### FR-FWK-04 · Publish

##### `GET /api/v1/frameworks/{id:int}/publish/preflight`

*Action* `PreflightPublish` · *Quyền* `WriteRole`

FR-FWK-04 · Liệt kê mọi lý do khung chưa publish được. CHỈ ĐỌC, gọi bao nhiêu lần cũng được.

Dùng ngay ở màn hình soạn khung để hiện danh sách việc còn thiếu, không chờ người dùng bấm Publish rồi nhận `400`. Cùng bộ luật với `POST .../publish`. Lỗi: FORBIDDEN_ROLE · NOT_FOUND.

##### `POST /api/v1/frameworks/{id:int}/publish`

*Action* `Publish` · *Quyền* `WriteRole`

FR-FWK-04 · Publish khung. CỬA MỘT CHIỀU: sau đó khung là CHỈ ĐỌC vĩnh viễn (BR-21).

Chỉ khung `Published` mới gán được cho một mốc (FR-ACD-04). Muốn đổi tiêu chí sau khi publish thì tạo phiên bản mới (FR-FWK-05). Lỗi: FRAMEWORK_ALREADY_PUBLISHED · FRAMEWORK_NOT_READY_TO_PUBLISH (kèm `blockers`) · FORBIDDEN_ROLE · NOT_FOUND · CONFLICT.

#### FR-FWK-05 · Phiên bản mới

##### `POST /api/v1/frameworks/{id:int}/versions`

*Action* `CreateVersion` · *Quyền* `WriteRole`

FR-FWK-05 · Tạo phiên bản mới từ khung này: sao chép SÂU, `version + 1`, về `Draft`, `supersedesFrameworkId` trỏ về bản nguồn.

Đây là đường DUY NHẤT để đổi tiêu chí sau khi publish. Lỗi: VALIDATION_FAILED · FRAMEWORK_DRAFT_VERSION_EXISTS · FORBIDDEN_ROLE · NOT_FOUND · CONFLICT.

#### FR-FWK-07 · Lịch sử phiên bản tiêu chí

##### `GET /api/v1/framework-codes/{code}/history`

*Action* `GetHistory` · *Quyền* kế thừa lớp controller

FR-FWK-07 · Mọi phiên bản của một MÃ khung, kèm người publish và chuỗi kế thừa (SCR-19).

Route tuyệt đối vì tài nguyên ở đây là MÃ khung, không phải một phiên bản cụ thể. CHỈ ĐỌC — mọi thay đổi vẫn phải qua FR-FWK-05. Lỗi: FORBIDDEN_ROLE · NOT_FOUND.

##### `GET /api/v1/frameworks/{id:int}/diff`

*Action* `GetDiff` · *Quyền* kế thừa lớp controller

FR-FWK-07 · So sánh hai phiên bản của cùng một mã khung: nhận định thêm / bỏ / đổi, và với mỗi nhận định đổi thì CỘT NÀO đổi (SCR-19).

Hai phía được sắp lại theo `version`, nên `5/diff?against=3` và `3/diff?against=5` cho cùng kết quả. Lỗi: FRAMEWORK_DIFF_SAME_VERSION · FRAMEWORK_DIFF_CODE_MISMATCH · FORBIDDEN_ROLE · NOT_FOUND.

##### `GET /api/v1/frameworks/{id:int}/usages`

*Action* `GetUsages` · *Quyền* kế thừa lớp controller

FR-FWK-07 · Phiên bản khung này đã được dùng ở đâu: mốc nào, và quyết định nào (SCR-19).

`decisions` LUÔN rỗng và `decisionsNotAvailableYet = true` tới khi module TRI được hiện thực — bảng `MilestoneDecisions` chưa tồn tại. Hợp đồng không đổi khi TRI lên. Lỗi: FORBIDDEN_ROLE · NOT_FOUND.

---

## SCH · Xếp lịch hội đồng

### CouncilSlotsController

`/api/v1/council-slots` · `CouncilSlotsController.cs` · 1 action · lớp 1: `ProgramManager`

SCH · Một council slot — `docs/api/sch.md` (FR-SCH-09).

##### `PUT /api/v1/council-slots/{id:int}/room`

*Action* `AssignRoom` · *Quyền* kế thừa lớp controller

FR-SCH-09 · Gán hoặc bỏ phòng của một council slot, và đặt link họp.

Gán tay tồn tại song song với pha 2 tự động vì phòng được cấp dần (BR-16). Lỗi: VALIDATION_FAILED · ROOM_INACTIVE · ROOM_OCCUPIED · ROUND_CLOSED · NOT_FOUND · FORBIDDEN_ROLE.

### CouncilsController

`/api/v1/councils` · `CouncilsController.cs` · 4 action · lớp 1: `ProgramManager`

SCH · Một hội đồng — `docs/api/sch.md` (FR-SCH-07, FR-SCH-13).

##### `GET /api/v1/councils/{id:int}`

*Action* `Get` · *Quyền* kế thừa lớp controller

FR-SCH-07 · Chi tiết một hội đồng.

Lỗi: NOT_FOUND · FORBIDDEN_ROLE.

##### `PATCH /api/v1/councils/{id:int}`

*Action* `Update` · *Quyền* kế thừa lớp controller

FR-SCH-07 · Sửa mã hội đồng, hoặc thay CẢ tập thành viên khi hội đồng chưa có lượt nào.

Hội đồng ĐÃ CÓ lượt thì thay người qua `PUT /councils/{id}/members/{lecturerId}` (FR-SCH-13) — đường đó bắt buộc có lý do và gửi thông báo. Lỗi: VALIDATION_FAILED · COUNCIL_CODE_TAKEN · COUNCIL_HAS_SESSIONS · SCHEDULE_CONSTRAINT_VIOLATED · ROUND_CLOSED · NOT_FOUND · FORBIDDEN_ROLE.

##### `DELETE /api/v1/councils/{id:int}`

*Action* `Delete` · *Quyền* kế thừa lớp controller

FR-SCH-07 · Xoá một hội đồng CHƯA có lượt review nào.

Lỗi: COUNCIL_HAS_SESSIONS · ROUND_CLOSED · NOT_FOUND · FORBIDDEN_ROLE.

##### `PUT /api/v1/councils/{id:int}/members/{lecturerId:int}`

*Action* `ReplaceMember` · *Quyền* kế thừa lớp controller

FR-SCH-13 · Thay MỘT thành viên hội đồng. Chỉ khi MỌI lượt của hội đồng còn `Scheduled`.

Bắt buộc có lý do; thông báo cho người cũ, người mới và các nhóm liên quan ⚠ SRS v1.0 §5.3 #10 (Report 3 bỏ). Lỗi: VALIDATION_FAILED · COUNCIL_NOT_REPLACEABLE · SCHEDULE_CONSTRAINT_VIOLATED · ROUND_CLOSED · NOT_FOUND · FORBIDDEN_ROLE.

### ReviewSessionsController

`/api/v1/review-sessions` · `ReviewSessionsController.cs` · 2 action · lớp 1: `ProgramManager`

SCH · Một lượt review — `docs/api/sch.md` (FR-SCH-07, FR-SCH-12).

Các thao tác MỞ, KHOÁ và ĐÓNG một lượt thuộc FR-OBS-10 (module OBS), không ở đây: chúng do thành viên hội đồng thực hiện, còn mọi thứ ở controller này là của PM.

##### `PUT /api/v1/review-sessions/{id:int}/slot`

*Action* `MoveToSlot` · *Quyền* kế thừa lớp controller

FR-SCH-07, FR-SCH-12 · Chuyển một lượt sang council slot khác và TÍNH LẠI `LockAt`.

Response bật `submissionKeptSealed` khi bộ minh chứng đã niêm phong nên `LockAt` giữ nguyên (BR-19) — frontend phải cảnh báo PM rằng nhóm vẫn được chấm trên bản đã niêm phong. Lỗi: VALIDATION_FAILED · SESSION_ALREADY_COMPLETED · SESSION_ALREADY_CANCELLED · SCHEDULE_CONSTRAINT_VIOLATED · TIME_SLOT_NOT_IN_ROUND · ROUND_CLOSED · NOT_FOUND · FORBIDDEN_ROLE.

##### `POST /api/v1/review-sessions/{id:int}/cancel`

*Action* `Cancel` · *Quyền* kế thừa lớp controller

FR-SCH-12 · Huỷ một lượt review, BẮT BUỘC kèm lý do.

Điều kiện *"không huỷ khi quyết định của mốc đã Approved/Published"* được ép ở `CancelReviewSessionCommandHandler`, tra `MilestoneDecisions` theo khoá nghiệp vụ `(TeamId, RoundId)` chứ không theo lượt: một mốc có nhiều lượt nhưng một quyết định. Lỗi: VALIDATION_FAILED · SESSION_ALREADY_COMPLETED · SESSION_ALREADY_CANCELLED · SESSION_DECISION_ALREADY_APPROVED · ROUND_CLOSED · NOT_FOUND · FORBIDDEN_ROLE.

### RoomsController

`/api/v1/rooms` · `SlotTemplatesController.cs` · 3 action · lớp 1: `đã đăng nhập`

SCH · Danh mục phòng review — `docs/api/sch.md` (FR-SCH-08, BR-16).

Không có endpoint xoá: tiêu chí chấp nhận của FR-SCH-08 là *"vô hiệu hoá, không xoá"* — lịch của một mốc đã đóng vẫn phải đọc được tên phòng.

##### `GET /api/v1/rooms`

*Action* `List` · *Quyền* kế thừa lớp controller

FR-SCH-08 · Danh mục phòng.

##### `POST /api/v1/rooms`

*Action* `Create` · *Quyền* `ProgramManager`

FR-SCH-08 · Thêm một phòng. Thêm được bất kỳ lúc nào, kể cả sau khi công bố lịch (BR-16).

Lỗi: VALIDATION_FAILED · ROOM_CODE_TAKEN · FORBIDDEN_ROLE.

##### `PATCH /api/v1/rooms/{id:int}`

*Action* `Update` · *Quyền* `ProgramManager`

FR-SCH-08 · Sửa hoặc VÔ HIỆU HOÁ một phòng.

Lỗi: VALIDATION_FAILED · ROOM_CODE_TAKEN · NOT_FOUND · FORBIDDEN_ROLE.

### RoundSchedulingController

`/api/v1/rounds` · `RoundSchedulingController.cs` · 12 action · lớp 1: `đã đăng nhập`

SCH · Mọi thứ của việc xếp lịch mà gắn với MỘT MỐC — `docs/api/sch.md` (FR-SCH-02…07, 09, 10).

Tách khỏi `RoundsController` (cấu hình và vòng đời mốc, FR-ACD-04 và FR-ACD-08) dù cùng tiền tố `/rounds`: hai nhóm endpoint này thuộc hai module, hai chủ sở hữu tài liệu và hai tập quy tắc. Routing của ASP.NET theo TEMPLATE nên hai controller chia một tiền tố là bình thường.

**Phân quyền hai lớp** (NFR-05): lớp 1 là `[Authorize(Roles = …)]` ở từng action, lớp 2 là assignment guard trong handler — `+leader(team)` cho lịch rảnh của nhóm, và `+member/+supervisor` cho đường đọc.

##### `GET /api/v1/rounds/{id:int}/time-slots`

*Action* `ListTimeSlots` · *Quyền* kế thừa lớp controller

FR-SCH-02 · Slot của một mốc. Mọi người đăng nhập đọc được.

Lỗi: NOT_FOUND.

##### `POST /api/v1/rounds/{id:int}/time-slots`

*Action* `GenerateTimeSlots` · *Quyền* `ProgramManager`

FR-SCH-02 · Sinh slot cho các ngày review được chọn — 5 slot mỗi ngày (BR-10).

Idempotent: gọi lại với một ngày đã có slot thì ngày đó được bỏ qua, không sinh trùng. Lỗi: VALIDATION_FAILED · NO_ACTIVE_SLOT_TEMPLATE · TIME_SLOTS_LOCKED · NOT_FOUND · FORBIDDEN_ROLE.

##### `GET /api/v1/rounds/{id:int}/my-availability`

*Action* `GetMyAvailability` · *Quyền* `Lecturer`

FR-SCH-03 · Lịch rảnh của CHÍNH người gọi ở một mốc.

Lỗi: NOT_FOUND · FORBIDDEN_ROLE.

##### `PUT /api/v1/rounds/{id:int}/my-availability`

*Action* `ReplaceMyAvailability` · *Quyền* `Lecturer`

FR-SCH-03 · Khai CẢ tập slot rảnh của mình. KHÔNG giới hạn số slot (BR-03).

Lỗi: VALIDATION_FAILED · SLOT_REGISTRATION_CLOSED · SLOT_REGISTRATION_DEADLINE_PASSED · TIME_SLOT_NOT_IN_ROUND · NOT_FOUND · FORBIDDEN_ROLE.

##### `GET /api/v1/rounds/{id:int}/teams/{teamId:int}/availability`

*Action* `GetTeamAvailability` · *Quyền* kế thừa lớp controller

FR-SCH-04 · Lịch rảnh của một nhóm. Thành viên nhóm, GVHD và PM đọc được.

Lỗi: NOT_FOUND · FORBIDDEN_ROLE.

##### `PUT /api/v1/rounds/{id:int}/teams/{teamId:int}/availability`

*Action* `ReplaceTeamAvailability` · *Quyền* `Student`

FR-SCH-04 · Leader khai lịch rảnh của nhóm: ĐÚNG `requiredSlotCount` slot, một transaction (BR-04).

Lỗi: VALIDATION_FAILED · TEAM_SLOT_COUNT_INVALID · SLOT_REGISTRATION_CLOSED · SLOT_REGISTRATION_DEADLINE_PASSED · TIME_SLOT_NOT_IN_ROUND · NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT.

##### `GET /api/v1/rounds/{id:int}/schedule-runs`

*Action* `ListScheduleRuns` · *Quyền* `ProgramManager`

FR-SCH-06 · Các lần chạy xếp lịch của một mốc — màn hình SO SÁNH phương án.

Lỗi: NOT_FOUND · FORBIDDEN_ROLE.

##### `POST /api/v1/rounds/{id:int}/schedule-runs`

*Action* `StartScheduleRun` · *Quyền* `ProgramManager`

FR-SCH-05 · Chạy xếp lịch pha 1. BẤT ĐỒNG BỘ: trả `202`, client poll `GET /schedule-runs/{id}`.

Chạy bao nhiêu lần cũng được — mỗi lần là một PHƯƠNG ÁN. Chỉ việc áp dụng mới bị giới hạn một lần mỗi pha (FR-SCH-06). Lỗi: VALIDATION_FAILED · ROUND_NOT_SCHEDULING · NOT_FOUND · FORBIDDEN_ROLE.

##### `POST /api/v1/rounds/{id:int}/room-assignment-runs`

*Action* `StartRoomAssignmentRun` · *Quyền* `ProgramManager`

FR-SCH-09 · Chạy gán phòng pha 2. BẤT ĐỒNG BỘ như pha 1.

Chạy được cả sau khi lịch đã công bố — phòng thêm được sau (BR-16). Lỗi: SCHEDULE_PHASE1_NOT_APPLIED · ROUND_CLOSED · NOT_FOUND · FORBIDDEN_ROLE.

##### `GET /api/v1/rounds/{id:int}/councils`

*Action* `ListCouncils` · *Quyền* `ProgramManager`

FR-SCH-05, FR-SCH-07 · Hội đồng của một mốc kèm thành viên, slot, phòng và lượt.

Lỗi: NOT_FOUND · FORBIDDEN_ROLE.

##### `POST /api/v1/rounds/{id:int}/councils`

*Action* `CreateCouncil` · *Quyền* `ProgramManager`

FR-SCH-07 · Lập một hội đồng và xếp nhóm THỦ CÔNG, qua cùng bộ kiểm tra với FR-SCH-05.

Lỗi: VALIDATION_FAILED · COUNCIL_CODE_TAKEN · SCHEDULE_CONSTRAINT_VIOLATED · TIME_SLOT_NOT_IN_ROUND · ROUND_CLOSED · NOT_FOUND · FORBIDDEN_ROLE.

##### `POST /api/v1/rounds/{id:int}/schedule/publish`

*Action* `PublishSchedule` · *Quyền* `ProgramManager`

FR-SCH-10 · Công bố lịch: thông báo cho MỌI người liên quan và chuyển mốc `Scheduling → Submission` (mở cửa sổ nộp).

Gán phòng KHÔNG phải điều kiện (BR-16) — response trả `councilSlotsWithoutRoom` để frontend nhắc, không để chặn. Lỗi: ROUND_NOT_SCHEDULING · SCHEDULE_NOT_READY_TO_PUBLISH · NOT_FOUND · FORBIDDEN_ROLE.

### ScheduleRunsController

`/api/v1/schedule-runs` · `ScheduleRunsController.cs` · 2 action · lớp 1: `ProgramManager`

SCH · Một lần chạy xếp lịch — `docs/api/sch.md` (FR-SCH-05, FR-SCH-06).

##### `GET /api/v1/schedule-runs/{id:int}`

*Action* `Get` · *Quyền* kế thừa lớp controller

FR-SCH-05 · Chi tiết một lần chạy. Client POLL endpoint này tới khi `status` khác `Running`.

`log` được hiện NGUYÊN VĂN cho PM khi `status = Infeasible`: FR-SCH-05 đòi *"giải thích được khi vô nghiệm"*. Lỗi: NOT_FOUND · FORBIDDEN_ROLE.

##### `POST /api/v1/schedule-runs/{id:int}/apply`

*Action* `Apply` · *Quyền* kế thừa lớp controller

FR-SCH-06 · Áp dụng MỘT lần chạy: biến phương án thành lịch thật và tính `LockAt` (BR-18).

Áp dụng KHÔNG chuyển trạng thái mốc — việc đó thuộc `POST /rounds/{id}/schedule/publish` (FR-SCH-10 [v1.1]). Lỗi: SCHEDULE_RUN_NOT_SUCCEEDED · SCHEDULE_RUN_ALREADY_APPLIED · SCHEDULE_PHASE_ALREADY_APPLIED · SCHEDULE_CONSTRAINT_VIOLATED · NOT_FOUND · FORBIDDEN_ROLE · CONFLICT.

### SlotTemplatesController

`/api/v1/slot-templates` · `SlotTemplatesController.cs` · 2 action · lớp 1: `đã đăng nhập`

SCH · Khuôn giờ của một ngày review — `docs/api/sch.md` (FR-SCH-01, BR-10).

Ghi là của **Admin**, không phải PM: giờ làm việc của cơ sở là cấu hình VẬN HÀNH KỸ THUẬT, không phải cấu hình nghiệp vụ đánh giá (phiếu v1.1 §3.2c). Đây là một trong rất ít chỗ của hệ thống mà Admin ghi dữ liệu nghiệp vụ.

Đọc mở cho mọi người đăng nhập: PM cần biết khuôn nào đang bật để chọn ngày review (FR-SCH-02), và giảng viên thấy giờ của từng slot khi khai lịch rảnh.

##### `GET /api/v1/slot-templates`

*Action* `List` · *Quyền* kế thừa lớp controller

FR-SCH-01 · Khuôn slot trong ngày, kể cả khuôn đã tắt.

##### `PUT /api/v1/slot-templates`

*Action* `Replace` · *Quyền* `Admin`

FR-SCH-01 · Thay CẢ khuôn slot. Slot ĐÃ SINH không bị ảnh hưởng.

Lỗi: VALIDATION_FAILED · SLOT_TEMPLATE_OVERLAP · FORBIDDEN_ROLE · PRIVACY_NOTICE_REQUIRED.

---

## EVD · Minh chứng và bài nộp

### SubmissionsController

`/api/v1` · `SubmissionsController.cs` · 6 action · lớp 1: `đã đăng nhập`

EVD · Bộ minh chứng của một nhóm ở một mốc — `docs/api/evd.md` (FR-EVD-01…04, FR-EVD-08).

**Phân quyền hai lớp** (NFR-05): mọi đường GHI là `Student` ở lớp 1 và `+leader(team)` ở lớp 2 (BR-05). Đường ĐỌC mở hơn — thành viên nhóm, GVHD, thành viên hội đồng và PM — nhưng thành viên hội đồng **chỉ thấy bộ đã niêm phong** (BR-24), và đó là một mã lỗi riêng chứ không phải `404`.

`FR-EVD-05` (niêm phong) **không có endpoint nào ở đây**: nó là job nền chạy mỗi 5 phút.

##### `GET /api/v1/rounds/{roundId:int}/teams/{teamId:int}/submission`

*Action* `GetSubmission` · *Quyền* kế thừa lớp controller

FR-EVD-02 · Bộ minh chứng của một nhóm ở một mốc, kèm mọi phiên bản tài liệu.

Trả kèm `missingRequiredTags` và, khi đã niêm phong, `isIncomplete`. Lỗi: NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT.

##### `POST /api/v1/rounds/{roundId:int}/teams/{teamId:int}/submission/artifacts`

*Action* `UploadArtifact` · *Quyền* `Student`

FR-EVD-01 · Leader tải một tài liệu lên với MỘT tag. `multipart/form-data`.

Hệ thống tự gán số phiên bản (BR-17). Gửi `file`, hoặc `externalUrl` cho tài liệu là liên kết (ví dụ video demo). Lỗi: VALIDATION_FAILED · ARTIFACT_CONTENT_REQUIRED · ARTIFACT_TYPE_INACTIVE_FOR_UPLOAD · ARTIFACT_SIGNATURE_MISMATCH · UNSUPPORTED_MEDIA_TYPE · PAYLOAD_TOO_LARGE · SUBMISSION_NOT_DRAFT · SUBMISSION_SEALED · SUBMISSION_LOCK_PASSED · SUBMISSION_WINDOW_NOT_OPEN · NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT.

##### `GET /api/v1/submissions/{id:int}/artifacts`

*Action* `ListArtifacts` · *Quyền* kế thừa lớp controller

FR-EVD-02 · Các phiên bản tài liệu của một bộ, lọc được theo tag.

Thứ tự ĐỔI theo `artifactTypeCode`: bỏ trống thì mới nhất trước, có tag thì phiên bản cao nhất trước. Lỗi: NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT.

##### `GET /api/v1/artifacts/{id:int}/file`

*Action* `DownloadArtifact` · *Quyền* kế thừa lớp controller

FR-EVD-03 · Tải một file minh chứng, với tên do hệ thống sinh và SHA-256 đã KIỂM LẠI.

Tên file là `{ProjectCode}_{Milestone}_{Tag}_v{N}.{ext}`. File **không** được phục vụ từ web root (NFR-07); nó đi qua đây sau khi phân quyền đã kiểm. Lỗi: ARTIFACT_HAS_NO_FILE · ARTIFACT_CHECKSUM_MISMATCH · NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT.

##### `POST /api/v1/submissions/{id:int}/finalize`

*Action* `Finalize` · *Quyền* `Student`

FR-EVD-04 · Leader chốt danh sách tài liệu. CHỈ khoá tài liệu — commit lấy lúc niêm phong.

Thiếu tag bắt buộc **không chặn**: response trả `missingRequiredTags` để frontend cảnh báo (FR-EVD-04 [v1.1]). Lỗi: SUBMISSION_STATE_CONFLICT · SUBMISSION_SEALED · SUBMISSION_LOCK_PASSED · SUBMISSION_EMPTY · NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT.

##### `POST /api/v1/submissions/{id:int}/unfinalize`

*Action* `Unfinalize` · *Quyền* `Student`

FR-EVD-08 · Leader huỷ finalize để tiếp tục tải tài liệu.

Chỉ được khi đang `Finalized` và TRƯỚC `LockAt` — sau hạn thì bộ đang chờ niêm phong và mở lại nó là cho nhóm đổi tài liệu sau hạn (BR-18). Lỗi: SUBMISSION_STATE_CONFLICT · SUBMISSION_SEALED · SUBMISSION_LOCK_PASSED · NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT.

### ArtifactTypesController

`/api/v1/artifact-types` · `ArtifactTypesController.cs` · 3 action · lớp 1: `đã đăng nhập`

EVD · Danh mục tag tài liệu — `docs/api/evd.md` (FR-EVD-06, BR-17).

Ghi là của **Admin**: danh mục tag là cấu hình vận hành dùng chung cho mọi kỳ. Việc *mốc nào BẮT BUỘC tag nào* là cấu hình nghiệp vụ và thuộc Program Manager (`PUT /rounds/{id}/required-artifact-types`, FR-ACD-04) — đừng lẫn hai thứ.

Đọc mở cho mọi người đăng nhập: nhóm cần danh mục để chọn tag khi tải lên, hội đồng cần tên tag để đọc hồ sơ minh chứng.

**Không có `DELETE`** — FR-EVD-06 là *"chỉ vô hiệu hoá"*.

##### `GET /api/v1/artifact-types`

*Action* `List` · *Quyền* kế thừa lớp controller

FR-EVD-06 · Danh mục tag tài liệu.

##### `POST /api/v1/artifact-types`

*Action* `Create` · *Quyền* `Admin`

FR-EVD-06 · Thêm một tag tài liệu.

Lỗi: VALIDATION_FAILED · ARTIFACT_TYPE_CODE_TAKEN · FORBIDDEN_ROLE.

##### `PATCH /api/v1/artifact-types/{code}`

*Action* `Update` · *Quyền* `Admin`

FR-EVD-06 · Sửa hoặc VÔ HIỆU HOÁ một tag.

Lỗi: VALIDATION_FAILED · NOT_FOUND · FORBIDDEN_ROLE.

### TeamRepositoryController

`/api/v1/teams/{teamId:int}/repository` · `SubmissionsController.cs` · 2 action · lớp 1: `đã đăng nhập`

EVD · Repository mã nguồn của một nhóm — `docs/api/evd.md` (FR-EVD-07).

##### `GET /api/v1/teams/{teamId:int}/repository`

*Action* `Get` · *Quyền* kế thừa lớp controller

FR-EVD-07 · Repository đang hoạt động của nhóm.

Trả `data: null` khi nhóm chưa khai — **không** phải `404`: "chưa khai" là trạng thái bình thường mà frontend phải vẽ được. Lỗi: NOT_FOUND · FORBIDDEN_ROLE.

##### `POST /api/v1/teams/{teamId:int}/repository`

*Action* `Register` · *Quyền* `Student`

FR-EVD-07 · Leader đăng ký repository GitHub của nhóm. Hệ thống kiểm quyền truy cập trước khi lưu.

Mỗi nhóm MỘT repository đang hoạt động; đăng ký lần nữa thì bản cũ bị vô hiệu hoá, không bị xoá. Lỗi: VALIDATION_FAILED · REPOSITORY_URL_INVALID · REPOSITORY_NOT_ACCESSIBLE · REPOSITORY_TAKEN_BY_ANOTHER_TEAM · DEPENDENCY_UNAVAILABLE · NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT.

---

## OBS · Ghi nhận quan sát và biên bản

### ObservationsController

`/api/v1` · `ObservationsController.cs` · 9 action · lớp 1: `đã đăng nhập`

OBS · Ghi nhận theo NHÓM và MỐC — trụ Internal, bảng đóng góp, điểm OGA, hồ sơ minh chứng và điều kiện cá nhân (`docs/api/obs.md`, FR-OBS-01, 02, 03, 08, 09).

**Module này có ba chủ sở hữu khác nhau trên ba nhóm endpoint**, và đó là chỗ dễ sai nhất của phân quyền hai lớp: đánh giá Internal và điểm OGA là của `Lecturer +supervisor(team)`, còn bảng đóng góp là của `Student +leader(team)` (BR-05). Lớp 1 ở đây, lớp 2 ở `ObservationAccess`.

Đường ĐỌC mở hơn đường ghi: thành viên nhóm, GVHD, thành viên hội đồng của lượt, PM và Admin đều đọc được — sinh viên phải thấy điểm và bảng đóng góp của chính mình.

Endpoint của một LƯỢT REVIEW (đánh giá External, demo, điểm danh, biên bản, vòng đời buổi) nằm ở `CouncilSessionController`: chúng gắn với lượt, không gắn với nhóm-mốc.

#### FR-OBS-01 · đánh giá trụ Internal

##### `GET /api/v1/rounds/{roundId:int}/teams/{teamId:int}/internal-judgments`

*Action* `GetInternalJudgments` · *Quyền* kế thừa lớp controller

FR-OBS-01 · Biểu mẫu đánh giá trụ Internal của một nhóm ở một mốc.

Biểu mẫu do KHUNG của mốc quyết định, nên ô chưa ghi vẫn trả về với `status = null` — người ghi cần thấy mình còn thiếu nhận định nào. Lỗi: NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT.

##### `PUT /api/v1/rounds/{roundId:int}/teams/{teamId:int}/internal-judgments`

*Action* `ReplaceInternalJudgments` · *Quyền* `Lecturer`

FR-OBS-01 · GVHD ghi đánh giá trụ Internal.

**Chỉ đọc sau khi bộ minh chứng được niêm phong** (BR-40) — lúc đó trả `423 OBSERVATION_SEALED`, không phải `403`: người gọi vẫn đúng vai, chỉ là dữ liệu đã đóng. Lỗi: VALIDATION_FAILED · OBSERVATION_SEALED · CLAIM_NOT_IN_ROUND_FRAMEWORK · CLAIM_VALUE_INVALID · CLAIM_STUDENT_SCOPE_MISMATCH · NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT.

#### FR-OBS-02 · bảng đóng góp

##### `GET /api/v1/rounds/{roundId:int}/teams/{teamId:int}/contributions`

*Action* `GetContributions` · *Quyền* kế thừa lớp controller

FR-OBS-02 · Bảng đóng góp nhóm đã khai cho một mốc.

Lỗi: NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT.

##### `PUT /api/v1/rounds/{roundId:int}/teams/{teamId:int}/contributions`

*Action* `ReplaceContributions` · *Quyền* `Student`

FR-OBS-02 · Leader khai lại CẢ bảng đóng góp.

Tổng tỉ lệ phải bằng 100 và bảng phải phủ đúng danh sách thành viên. Thay cả bảng chứ không từng dòng, vì sửa lẻ sẽ để bảng ở trạng thái tổng ≠ 100 giữa hai request. Lỗi: VALIDATION_FAILED · OBSERVATION_SEALED · CONTRIBUTION_MEMBERS_MISMATCH · NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT.

##### `POST /api/v1/rounds/{roundId:int}/teams/{teamId:int}/contributions/confirm`

*Action* `ConfirmContributions` · *Quyền* `Lecturer`

FR-OBS-01 · GVHD xác nhận bảng đóng góp của nhóm.

Bảng tổng khác 100 bị từ chối: nhận định `C4` so tỉ lệ khai với tỉ lệ commit thật, nên một tổng sai làm mẫu số của phép so sai. Lỗi: OBSERVATION_SEALED · CONTRIBUTION_SHARE_SUM_INVALID · NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT.

#### FR-OBS-03 · điểm OGA

##### `GET /api/v1/teams/{teamId:int}/oga-scores`

*Action* `GetOgaScores` · *Quyền* kế thừa lớp controller

FR-OBS-03 · Điểm OGA của một nhóm, kèm OGA hiện tại và cảnh báo dưới điểm sàn.

Không gắn mốc: điểm OGA là của cả KỲ. Response nói rõ phần nào đã khoá và vì buổi nào. Lỗi: NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT.

##### `PUT /api/v1/teams/{teamId:int}/oga-scores`

*Action* `ReplaceOgaScores` · *Quyền* `Lecturer`

FR-OBS-03 · GVHD nhập điểm OGA.

**Khoá của điểm OGA KHÁC niêm phong**: báo cáo 1–6 sửa được tới khi buổi Hội đồng 1.1 của nhóm bắt đầu, báo cáo 7 tới khi buổi Hội đồng 1.2 bắt đầu. Gửi một điểm thuộc phần đã khoá thì CẢ request bị từ chối, không phải chỉ bỏ qua điểm đó. Lỗi: VALIDATION_FAILED · OGA_COMPONENTS_NOT_CONFIGURED · OGA_COMPONENT_NOT_IN_TERM · OGA_SCORES_LOCKED · ATTENDANCE_STUDENT_NOT_IN_TEAM · NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT.

#### FR-OBS-08, 09 · hồ sơ minh chứng và điều kiện cá nhân

##### `GET /api/v1/submissions/{submissionId:int}/dossier`

*Action* `GetDossier` · *Quyền* kế thừa lớp controller

FR-OBS-08 · Hồ sơ minh chứng của một bộ đã niêm phong.

**Phần Industry bị CHE với thành viên hội đồng tới khi họ khoá đánh giá** (BR-31): `industry = null` và `isIndustryMasked = true`. Họ vẫn nhận hồ sơ — chặn cả hồ sơ sẽ làm họ không chuẩn bị được buổi. Lỗi: DOSSIER_NOT_AVAILABLE · NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT.

##### `GET /api/v1/rounds/{roundId:int}/teams/{teamId:int}/individual-eligibility`

*Action* `GetIndividualEligibility` · *Quyền* kế thừa lớp controller

FR-OBS-09 · Điều kiện cá nhân `A3`, `S1`, `S2` của từng sinh viên.

Kết quả là CẢNH BÁO, không phải phán định (BR-39): sinh viên không đạt vẫn dự Hội đồng 1.1. Mỗi điều kiện có ba kết quả — đạt, không đạt, và `null` khi chưa đủ dữ liệu. Lỗi: NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT.

### MinutesController

`/api/v1/minutes` · `CouncilSessionController.cs` · 2 action · lớp 1: `Lecturer`

OBS · Sửa và xoá MỘT dòng biên bản (`docs/api/obs.md`, FR-OBS-11).

Tách khỏi `CouncilSessionController` vì tài nguyên ở đây là **dòng**, không phải lượt: id của dòng đã xác định lượt, nên bắt client gửi lại `reviewSessionId` trong đường dẫn chỉ tạo ra một cách để hai giá trị mâu thuẫn nhau.

**`If-Match` là BẮT BUỘC ở cả hai thao tác.** Nhiều thành viên hội đồng ghi cùng lúc, nên không có nó thì không phân biệt được "sửa trên bản mới nhất" với "ghi đè bản của người khác" — thiếu header thì `428`, lệch phiên bản thì `409` kèm nội dung hiện hành.

##### `PATCH /api/v1/minutes/{entryId:int}`

*Action* `UpdateMinuteEntry` · *Quyền* kế thừa lớp controller

FR-OBS-11 · Sửa nội dung một dòng biên bản.

Tác giả sửa dòng của mình; Chủ tịch và Thư ký sửa được mọi dòng, và mỗi lần như vậy được ghi lại ở `lastEditedByUserId` — quyền đó không được là quyền vô hình. Lỗi: VALIDATION_FAILED · PRECONDITION_REQUIRED · MINUTE_ENTRY_CONFLICT · MINUTES_READ_ONLY · NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT.

##### `DELETE /api/v1/minutes/{entryId:int}`

*Action* `DeleteMinuteEntry` · *Quyền* kế thừa lớp controller

FR-OBS-11 · Xoá MỀM một dòng biên bản.

Xoá mềm vì một dòng đã bị người khác đọc trong buổi không được biến mất khỏi dấu vết (Report 4 §2, NFR-13). Lỗi: PRECONDITION_REQUIRED · MINUTE_ENTRY_CONFLICT · MINUTES_READ_ONLY · NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT.

### CouncilSessionController

`/api/v1/review-sessions/{reviewSessionId:int}` · `CouncilSessionController.cs` · 15 action · lớp 1: `Lecturer`

OBS · Mọi thứ diễn ra TRONG một lượt review — đánh giá External, demo, lỗi demo, điểm danh, vòng đời buổi và biên bản (`docs/api/obs.md`, FR-OBS-04…07, 10, 11).

**Mọi endpoint ở đây là `Lecturer +council(session)`** — lớp 1 ở đây, lớp 2 ở `ObservationAccess` qua `IAssignmentGuard.EnsureCouncilMemberOfSessionAsync`. Guard trả về VAI chứ không `bool`, vì ba quy tắc hỏi *ở vai nào*: ai điều khiển buổi (FR-OBS-10), ai sửa được dòng biên bản của người khác (FR-OBS-11), và `actedByCouncilRole` của response.

**Thứ tự ba thao tác vòng đời không đảo được** (FR-OBS-10): mở → khoá đánh giá → đóng. Khoá là mốc chụp `initialValue` và mở bằng chứng Industry (BR-31); đóng cần đã điểm danh và đã khoá. Buổi đã đóng KHÔNG mở lại được.

⚠ Biên bản ở đây là đường REST; **kênh realtime (SignalR) chưa hiện thực**, nên client phải tự nạp lại để thấy dòng của người khác và ngưỡng 2 giây của `NFR-03` chưa đạt. Mọi đường GHI vẫn đi qua REST theo đúng thiết kế (`docs/api/planned-endpoints.md`).

#### FR-OBS-04 · đánh giá trụ External

##### `GET /api/v1/review-sessions/{reviewSessionId:int}/external-judgments`

*Action* `GetExternalJudgments` · *Quyền* `đã đăng nhập`

FR-OBS-04 · Biểu mẫu đánh giá trụ External, kèm bằng chứng Industry nếu đã tới lúc.

**Cùng URL trả hai hình dạng cho hai nhóm người** (BR-31): thành viên hội đồng chưa khoá đánh giá nhận `industryEvidence = null` và `isIndustryVisible = false`; GVHD và PM luôn nhận đầy đủ. `null` khác mảng rỗng — rỗng là "công cụ chưa tìm thấy gì". Lỗi: NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT.

##### `PUT /api/v1/review-sessions/{reviewSessionId:int}/external-judgments`

*Action* `ReplaceExternalJudgments` · *Quyền* kế thừa lớp controller

FR-OBS-04 · Hội đồng ghi đánh giá trụ External.

Ghi được cả trước và sau khi khoá, nhưng hai bên khác nhau: trước khi khoá là ghi tự do, **sau khi khoá mỗi lần đổi giá trị phải kèm ghi chú** và `initialValue` được giữ nguyên — đó là dữ liệu của RQ2. Lỗi: REVIEW_SESSION_NOT_IN_PROGRESS · CLAIM_NOT_IN_ROUND_FRAMEWORK · CLAIM_VALUE_INVALID · CLAIM_STUDENT_SCOPE_MISMATCH · JUDGMENT_NOTE_REQUIRED · NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT.

#### FR-OBS-05 · kết quả demo

##### `GET /api/v1/review-sessions/{reviewSessionId:int}/demo-results`

*Action* `GetDemoResults` · *Quyền* `đã đăng nhập`

FR-OBS-05 · Kết quả demo của lượt, kèm ba use case được chọn kiểm transaction.

`transactionCheckUseCaseIds` CỐ ĐỊNH cho một lượt: nhóm không đoán trước được, nhưng hai phản biện của cùng buổi luôn thấy cùng một bộ ba. Lỗi: NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT.

##### `PUT /api/v1/review-sessions/{reviewSessionId:int}/demo-results`

*Action* `ReplaceDemoResults` · *Quyền* kế thừa lớp controller

FR-OBS-05 · Hội đồng ghi kết quả demo theo workflow và theo use case.

**Lệch SHA KHÔNG bị chặn** (BR-42): response trả `isCommitMismatch` để hội đồng hỏi nhóm, nhưng họ vẫn phải ghi được thứ họ thấy. Lỗi: VALIDATION_FAILED · REVIEW_SESSION_NOT_IN_PROGRESS · DEMO_TARGET_NOT_IN_TEAM · NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT.

#### FR-OBS-06 · lỗi demo

##### `GET /api/v1/review-sessions/{reviewSessionId:int}/demo-issues`

*Action* `ListDemoIssues` · *Quyền* `đã đăng nhập`

FR-OBS-06 · Danh sách lỗi demo, kèm số đếm nuôi `B3` và `B4`.

Lỗi: NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT.

##### `POST /api/v1/review-sessions/{reviewSessionId:int}/demo-issues`

*Action* `CreateDemoIssue` · *Quyền* kế thừa lớp controller

FR-OBS-06 · Ghi một lỗi phát hiện trong buổi demo.

Lỗi: VALIDATION_FAILED · REVIEW_SESSION_NOT_IN_PROGRESS · DEMO_TARGET_NOT_IN_TEAM · NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT · CONFLICT.

##### `PATCH /api/v1/review-sessions/{reviewSessionId:int}/demo-issues/{issueId:int}`

*Action* `UpdateDemoIssue` · *Quyền* kế thừa lớp controller

FR-OBS-06 · Sửa một lỗi demo đã ghi.

Mọi thành viên hội đồng của lượt sửa được, không chỉ người đã ghi — một buổi demo diễn ra nhanh, và nâng mức độ một lỗi sau khi thấy nó lặp lại là chuyện thường. Lỗi: VALIDATION_FAILED · REVIEW_SESSION_NOT_IN_PROGRESS · DEMO_TARGET_NOT_IN_TEAM · NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT.

##### `DELETE /api/v1/review-sessions/{reviewSessionId:int}/demo-issues/{issueId:int}`

*Action* `DeleteDemoIssue` · *Quyền* kế thừa lớp controller

FR-OBS-06 · Xoá một lỗi demo ghi nhầm.

Xoá CỨNG, khác dòng biên bản: một lỗi ghi nhầm chưa bao giờ là phán định, và giữ nó lại sẽ làm số đếm của `B3`/`B4` sai. Nội dung vẫn còn trong `AuditLogs` (NFR-13). Lỗi: REVIEW_SESSION_NOT_IN_PROGRESS · NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT.

#### FR-OBS-07 · điểm danh

##### `GET /api/v1/review-sessions/{reviewSessionId:int}/attendance`

*Action* `GetAttendance` · *Quyền* `đã đăng nhập`

FR-OBS-07 · Điểm danh của lượt; `isComplete` là điều kiện đóng buổi.

Lỗi: NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT.

##### `PUT /api/v1/review-sessions/{reviewSessionId:int}/attendance`

*Action* `ReplaceAttendance` · *Quyền* kế thừa lớp controller

FR-OBS-07 · Hội đồng điểm danh.

Lý do vắng là TUỲ CHỌN — vắng không lý do vẫn phải ghi nhận được, vì đó chính là thông tin hội đồng cần. Lỗi: VALIDATION_FAILED · REVIEW_SESSION_NOT_IN_PROGRESS · ATTENDANCE_STUDENT_NOT_IN_TEAM · NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT.

#### FR-OBS-10 · vòng đời buổi

##### `POST /api/v1/review-sessions/{reviewSessionId:int}/open`

*Action* `Open` · *Quyền* kế thừa lớp controller

FR-OBS-10 · Mở buổi review.

Yêu cầu bộ minh chứng đã NIÊM PHONG (BR-19). Ở mốc có vai Chủ tịch thì chỉ Chủ tịch mở được; ở Review 1 và Review 2 thì mọi thành viên hội đồng. Lỗi: REVIEW_SESSION_NOT_OPENABLE · SUBMISSION_NOT_SEALED · NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT.

##### `POST /api/v1/review-sessions/{reviewSessionId:int}/lock-judgments`

*Action* `LockJudgments` · *Quyền* kế thừa lớp controller

FR-OBS-10 · Khoá đánh giá ban đầu của hội đồng.

**Thao tác quan trọng nhất của module, và nó chỉ xảy ra MỘT LẦN.** Nó ghi mốc khoá, chụp `initialValue` của mọi quan sát External, rồi MỚI mở bằng chứng Industry (BR-31). Sau khi gọi, client nạp lại ma trận, dashboard Analytics và kết quả AI. Lỗi: REVIEW_SESSION_NOT_IN_PROGRESS · JUDGMENTS_ALREADY_LOCKED · NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT.

##### `POST /api/v1/review-sessions/{reviewSessionId:int}/close`

*Action* `Close` · *Quyền* kế thừa lớp controller

FR-OBS-10 · Đóng buổi review.

Yêu cầu đã điểm danh đủ nhóm và đã khoá đánh giá. **Buổi đã đóng KHÔNG mở lại được** — frontend nên hỏi lại trước khi gọi. Lỗi: REVIEW_SESSION_NOT_IN_PROGRESS · JUDGMENTS_NOT_LOCKED · ATTENDANCE_INCOMPLETE · NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT.

#### FR-OBS-11 · biên bản

##### `GET /api/v1/review-sessions/{reviewSessionId:int}/minutes`

*Action* `GetMinutes` · *Quyền* kế thừa lớp controller

FR-OBS-11 · Biên bản của lượt — danh sách DÒNG có thứ tự.

Mỗi dòng mang `rowVersion` để gửi lại qua `If-Match` khi sửa, và `canEdit` tính sẵn ở server theo vai của người đọc. Lỗi: NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT.

##### `POST /api/v1/review-sessions/{reviewSessionId:int}/minutes`

*Action* `AddMinuteEntry` · *Quyền* kế thừa lớp controller

FR-OBS-11 · Thêm một dòng biên bản.

Lỗi: VALIDATION_FAILED · MINUTES_READ_ONLY · NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT · CONFLICT.

---

## ANL · Phân tích repository

### AnalyticsController

`/api/v1` · `AnalyticsController.cs` · 5 action · lớp 1: `đã đăng nhập`

ANL · Analytics Engine — số đo tất định của trụ Industry (`docs/api/anl.md`, FR-ANL-01…04).

**Đây là controller duy nhất của hệ thống có LỚP THỨ BA của `NFR-05`**: ngoài role (lớp 1) và phân công (lớp 2), ba endpoint đọc số liệu còn kiểm *đánh giá của lượt nhóm đó đã được khoá chưa* (BR-31) và trả mã riêng `403 FORBIDDEN_BEFORE_JUDGMENT_LOCK`. Phép kiểm đó sống ở `AnalyticsAccess`, không ở controller.

**GVHD KHÔNG chịu BR-31** và đó là có chủ ý, không phải lỗ hổng: FR-ANL-03 nói rõ GVHD xem dashboard suốt kỳ vì đánh giá Internal của họ đã bị đóng tại lúc niêm phong (BR-40), nên việc họ thấy số liệu Industry sau đó không làm hỏng tính độc lập của ba trụ.

`FR-ANL-01` và `FR-ANL-02` phần tự động **không có endpoint**: chúng là hai job nền (mỗi 6 giờ và sau khi niêm phong). Ở đây chỉ có đường kích hoạt theo yêu cầu và các đường đọc.

##### `GET /api/v1/metric-definitions`

*Action* `GetMetricDefinitions` · *Quyền* kế thừa lớp controller

FR-ANL-03 · Danh mục số đo kèm công thức, đơn vị, hướng tốt và nhận định nó nuôi.

Mở cho mọi người đã đăng nhập: đây là ĐỊNH NGHĨA của số đo, không phải giá trị của một nhóm, nên BR-31 không áp. Che định nghĩa sẽ làm nhóm không phản biện được con số trước hội đồng — đúng thứ trụ Industry tồn tại để cho phép.

##### `POST /api/v1/teams/{teamId:int}/repository/sync`

*Action* `SyncRepository` · *Quyền* `ProgramManager, Lecturer`

FR-ANL-01 · Đồng bộ ngay commit và pull request của một nhóm.

Chỉ `ProgramManager` hoặc GVHD của nhóm — hẹp hơn đường đọc vì mỗi lần bấm tiêu hạn mức API của GitHub dùng chung cho cả hệ thống. Lỗi: REPOSITORY_NOT_REGISTERED · REPOSITORY_SYNC_TOO_SOON · ANALYTICS_PROVIDER_UNAVAILABLE · NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT.

##### `GET /api/v1/submissions/{submissionId:int}/analytics-snapshot`

*Action* `GetAnalyticsSnapshot` · *Quyền* kế thừa lớp controller

FR-ANL-02 · Snapshot số đo của một bộ minh chứng đã niêm phong, kèm phiên bản công cụ.

Snapshot `Failed` VẪN trả về kèm `errorMessage` — nó nói vì sao nhận định liên quan hiện "thiếu bằng chứng" (BR-34). Lỗi: ANALYTICS_SNAPSHOT_NOT_AVAILABLE · NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT · FORBIDDEN_BEFORE_JUDGMENT_LOCK.

##### `GET /api/v1/teams/{teamId:int}/analytics`

*Action* `GetTeamAnalytics` · *Quyền* kế thừa lớp controller

FR-ANL-03 · Dashboard số liệu repository của một nhóm.

`roundId` là tuỳ chọn và chỉ dùng để đọc bảng đóng góp đã khai (bảng đó khai theo mốc); không truyền thì cột `declaredSharePercent` và `deltaPercent` trống, mọi số đo từ GitHub vẫn đầy đủ. Lỗi: NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT · FORBIDDEN_BEFORE_JUDGMENT_LOCK.

##### `GET /api/v1/teams/{teamId:int}/early-warnings`

*Action* `GetEarlyWarnings` · *Quyền* kế thừa lớp controller

FR-ANL-04 · Cảnh báo sớm của một nhóm trước một mốc.

Mỗi cảnh báo mang số đo được VÀ ngưỡng đã so, để người nhận kiểm chứng được (BR-08). Quy tắc nào chưa có ngưỡng trong khung thì không chạy — hệ thống không đoán một con số (NFR-21). Lỗi: NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT · FORBIDDEN_BEFORE_JUDGMENT_LOCK.

---

## AI · Kiểm tra bằng mô hình ngôn ngữ

### AiRunsController

`/api/v1` · `AiRunsController.cs` · 9 action · lớp 1: `đã đăng nhập`

AI · AI Assessment — tư vấn, chạy trên bộ minh chứng đã niêm phong, mọi nhận xét do người chốt (`docs/api/ai.md`, FR-AI-01…05).

**Hai nhóm người dùng chịu hai luật khác nhau**, và đó là cốt lõi của mô hình blind-then-reveal: GVHD đọc kết quả ngay sau khi chạy (trụ Internal của họ đã đóng ở niêm phong — BR-40), còn thành viên hội đồng chỉ thấy `status` tới khi lượt khoá đánh giá (BR-31). Phép kiểm đó sống ở `AiAccess`, không ở controller.

`FR-AI-02` và `FR-AI-03` phần thực thi **không có endpoint**: chúng chạy trong `AiRunService` ở hàng đợi nền. Ở đây chỉ có đường kích hoạt và các đường đọc.

**Một lần chạy lỗi KHÔNG phải lỗi HTTP.** Run về `Failed` kèm lý do, quan sát Industry thành *thiếu bằng chứng*, và nhận định vẫn được đối chiếu bằng các nguồn còn lại (BR-34, MSG-AI-01). Vì vậy không endpoint nào ở đây trả `503`.

##### `POST /api/v1/submissions/{id:int}/ai-runs`

*Action* `TriggerRun` · *Quyền* `Lecturer`

FR-AI-01 · Kích hoạt một lần chạy AI trên bộ minh chứng đã niêm phong.

GVHD của nhóm hoặc thành viên hội đồng của lượt. Trả `202` và chạy nền — một lời gọi LLM mất hàng chục giây tới vài phút. Một lần chạy `Succeeded` cùng model và cùng phiên bản prompt được DÙNG LẠI (`reused = true`) trừ khi gửi `forceRerun`. Lỗi: AI_DISABLED_FOR_TERM · AI_PROVIDER_NOT_CONFIGURED · AI_SUBMISSION_NOT_SEALED · AI_RUN_IN_PROGRESS · AI_BUDGET_EXCEEDED · AI_NO_CHECKS_IN_FRAMEWORK · NOT_FOUND · FORBIDDEN_ROLE.

##### `GET /api/v1/submissions/{id:int}/ai-runs`

*Action* `ListRuns` · *Quyền* `Lecturer`

FR-AI-01 · Các lần chạy của một bộ minh chứng, mới nhất trước.

Thành viên hội đồng ĐƯỢC đọc danh sách này trước khi khoá đánh giá: nó chỉ mang trạng thái, không mang kết quả nào (BR-31), và họ cần biết kết quả đã sẵn sàng chưa khi buổi bắt đầu. Lỗi: NOT_FOUND · FORBIDDEN_ROLE.

##### `GET /api/v1/ai-runs/{id:int}`

*Action* `GetRun` · *Quyền* `Lecturer`

FR-AI-01 · Trạng thái của một lần chạy.

Đường mà frontend poll sau khi nhận `202`. Lỗi: NOT_FOUND · FORBIDDEN_ROLE.

##### `GET /api/v1/ai-runs/{id:int}/claim-results`

*Action* `GetClaimResults` · *Quyền* `Lecturer`

FR-AI-02 · Kết quả nhận định của một lần chạy, kèm lý do, độ tự tin và vị trí minh chứng.

**Bị BR-31 che**: thành viên hội đồng nhận `403 FORBIDDEN_BEFORE_JUDGMENT_LOCK` tới khi lượt của nhóm khoá đánh giá. GVHD đọc được ngay. Mỗi dòng mang nhãn `isAiGenerated` (NFR-15). Lỗi: NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_BEFORE_JUDGMENT_LOCK.

##### `GET /api/v1/ai-runs/{id:int}/findings`

*Action* `GetFindings` · *Quyền* `Lecturer`

FR-AI-03 · Nhận xét của một lần chạy, nặng trước.

Bị BR-31 che giống endpoint kết quả nhận định. Lỗi: NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_BEFORE_JUDGMENT_LOCK.

##### `POST /api/v1/ai-findings/{id:int}/confirm`

*Action* `ConfirmFinding` · *Quyền* `Lecturer`

FR-AI-04 · Xác nhận một nhận xét của AI.

**Đây là vòng người-chốt mà cả mô hình AI đứng trên**: tỉ lệ nhận xét được xác nhận trên tổng số đã xét là số đo độ chính xác của NFR-22. Một lần đã xét thì không xét lại. Lỗi: AI_FINDING_ALREADY_REVIEWED · NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_BEFORE_JUDGMENT_LOCK.

##### `POST /api/v1/ai-findings/{id:int}/dismiss`

*Action* `DismissFinding` · *Quyền* `Lecturer`

FR-AI-04 · Bỏ qua một nhận xét của AI.

Ghi chú KHÔNG bắt buộc, khác với việc từ chối một trả lời (FR-TRI-12): bỏ qua một nhận xét tư vấn không hạ kết luận của ai, nên bắt ghi chú mỗi lần sẽ làm người dùng bỏ hẳn việc xét và NFR-22 mất dữ liệu. Lỗi: AI_FINDING_ALREADY_REVIEWED · NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_BEFORE_JUDGMENT_LOCK.

##### `GET /api/v1/terms/{id:int}/ai-settings`

*Action* `GetTermAiSettings` · *Quyền* `Admin`

FR-AI-05 · Cấu hình AI của một kỳ, kèm danh sách dữ liệu được gửi.

Chỉ `Admin`: bật AI là quyết định về việc gửi dữ liệu ra một dịch vụ ngoài, không phải một tham số học vụ — FR-AI-05 cột Actor ghi `ADM`. Lỗi: NOT_FOUND · FORBIDDEN_ROLE.

##### `PUT /api/v1/terms/{id:int}/ai-settings`

*Action* `UpdateTermAiSettings` · *Quyền* `Admin`

FR-AI-05 · Bật hoặc tắt AI cho một kỳ.

Tắt AI KHÔNG xoá gì: các lần chạy đã có vẫn đọc được vì chúng là bằng chứng của một đợt chấm đã xảy ra. Hệ quả là quan sát Industry do AI cung cấp thành *thiếu bằng chứng* ở những lần tính sau (BR-34). Lỗi: VALIDATION_FAILED · NOT_FOUND · FORBIDDEN_ROLE.

---

## TRI · Tam giác hoá và quyết định

### DecisionsController

`/api/v1` · `DecisionsController.cs` · 10 action · lớp 1: `đã đăng nhập`

TRI · Quyết định mốc, mục cần xử lý và bảng điểm (`docs/api/tri.md`, FR-TRI-06…09, FR-TRI-11…13).

**Đây là nơi BR-28 được ép**: hội đồng chọn kết luận BẰNG hoặc XẤU HƠN gợi ý, không bao giờ tốt hơn — SRS §3.12 nói nguyên văn *"enforced by the backend"*. Phép kiểm sống ở `DecisionWriteGuard`, cùng với BR-32 (nhận định bắt buộc chưa chốt) và BR-35 (kết luận sinh viên không tốt hơn kết luận nhóm).

**Vòng đời `Draft → PendingApproval → Approved → Published` không có đường đi ngược từ `Published`**: một quyết định đã công bố là bản ghi cuối. Kết luận đổi được về sau chỉ qua `effectiveOutcome` (BR-30, job FR-TRI-10) hoặc qua một mốc Council 2 riêng (FR-TRI-14).

**Sinh viên chỉ thấy quyết định ĐÃ CÔNG BỐ** (BR-23), và quyết định chưa công bố trả `404` với họ — biết rằng "đang có một quyết định nhưng bạn chưa được xem" đã là một phần thông tin về kết quả.

##### `GET /api/v1/review-sessions/{id:int}/decision`

*Action* `GetDecision` · *Quyền* kế thừa lớp controller

FR-TRI-06 · Quyết định của một lượt review.

Thành viên hội đồng, GVHD, Program Manager đọc mọi trạng thái; sinh viên của nhóm chỉ đọc được sau khi công bố (BR-23). Lỗi: NOT_FOUND · FORBIDDEN_ROLE.

##### `POST /api/v1/review-sessions/{id:int}/decision`

*Action* `CreateDecision` · *Quyền* `Lecturer`

FR-TRI-06 · Tạo nháp quyết định cho một lượt review.

Nháp được tạo với gợi ý đã tính sẵn (FR-TRI-05) và biên bản đã ghép từ các dòng biên bản kèm tên tác giả (FR-OBS-11). Ở mốc không ra kết luận thì mọi cột kết luận trống và BR-28 không áp. Lỗi: DECISION_ALREADY_EXISTS · CONFLICT · NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT.

##### `PATCH /api/v1/decisions/{id:int}`

*Action* `UpdateDecision` · *Quyền* `Lecturer`

FR-TRI-06 · Điền hoặc sửa nháp quyết định.

**Chỗ BR-28 chặn.** Kết luận tốt hơn gợi ý bị từ chối; xấu hơn thì phải có lý do; kết luận của từng sinh viên không được tốt hơn kết luận của nhóm (BR-35). Gợi ý được đọc LẠI từ dữ liệu hiện tại, không dùng giá trị đã lưu ở nháp. Lỗi: DECISION_NOT_EDITABLE · OUTCOME_BETTER_THAN_SUGGESTED · OUTCOME_NOTE_REQUIRED · STUDENT_OUTCOME_BETTER_THAN_TEAM · REVISION_PLAN_REQUIRED · OUTCOME_MODE_NOT_CLAIM_CEILING · VALIDATION_FAILED · NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT.

##### `POST /api/v1/decisions/{id:int}/submit-for-approval`

*Action* `SubmitForApproval` · *Quyền* `Lecturer`

FR-TRI-06 · Gửi quyết định cho hội đồng duyệt.

**Chỗ BR-32 chặn**: ở mốc ràng buộc, còn nhận định bắt buộc ở `Pending` hoặc `Conflict` thì không gửi duyệt được; ở Review 1 và Review 2 đó chỉ là cảnh báo. Ở mốc ma trận điểm còn phải đủ điểm của MỌI thành viên hội đồng (MSG-TRI-05). Gửi duyệt lại sau một lần từ chối bắt đầu từ bảng chữ ký TRỐNG (BR-09). Lỗi: DECISION_NOT_EDITABLE · MANDATORY_CLAIMS_UNSETTLED · STUDENT_OUTCOMES_INCOMPLETE · REVISION_PLAN_REQUIRED · DEFENSE_SCORES_INCOMPLETE · PASS_THRESHOLD_NOT_CONFIGURED · NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT.

##### `POST /api/v1/decisions/{id:int}/approve`

*Action* `Approve` · *Quyền* `Lecturer`

FR-TRI-08 · Duyệt quyết định.

Quyết định thành `Approved` khi MỌI thành viên hội đồng đã duyệt (BR-09) — không phải khi Chủ tịch duyệt, và không theo đa số. Lỗi: DECISION_STATUS_INVALID · DECISION_ALREADY_SIGNED · NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT.

##### `POST /api/v1/decisions/{id:int}/reject`

*Action* `Reject` · *Quyền* `Lecturer`

FR-TRI-08 · Từ chối quyết định kèm nhận xét.

Một lần từ chối XOÁ SẠCH mọi chữ ký và trả quyết định về `Draft`: một chữ ký là chữ ký trên MỘT nội dung cụ thể. Nhận xét là BẮT BUỘC — nó là thứ duy nhất nói cho hội đồng biết phải sửa gì. Lỗi: DECISION_STATUS_INVALID · REJECTION_COMMENT_REQUIRED · VALIDATION_FAILED · NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT.

##### `POST /api/v1/decisions/{id:int}/publish`

*Action* `Publish` · *Quyền* `Lecturer`

FR-TRI-09 · Công bố quyết định.

Thao tác KHÔNG hoàn lại. Nó đặt kết luận hiệu lực, (ở mốc ma trận điểm) chụp bảng điểm và kết quả từng sinh viên, (ở Review 2) chốt danh sách demo workflow (FR-REG-09), khép các hạng mục Council 2 đã xử lý, rồi thông báo cho nhóm. Công bố muộn hơn hạn của mốc vẫn thành công nhưng cảnh báo Program Manager (BR-29). Lỗi: DECISION_STATUS_INVALID · PASS_THRESHOLD_NOT_CONFIGURED · NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT.

##### `GET /api/v1/decisions/{id:int}/minutes-document`

*Action* `GetMinutesDocument` · *Quyền* kế thừa lớp controller

FR-TRI-09 · Biên bản và bảng yêu cầu chỉnh sửa của một quyết định.

Trả văn bản đã dựng để frontend hiện và in; sinh viên chỉ đọc được sau khi công bố (BR-23). Lỗi: NOT_FOUND · FORBIDDEN_ROLE.

##### `GET /api/v1/decisions/{id:int}/score-sheet`

*Action* `GetScoreSheet` · *Quyền* kế thừa lớp controller

FR-TRI-13 · Bảng điểm của một quyết định đã công bố.

Đọc từ bảng điểm ĐÃ CHỤP lúc công bố, không tính lại — nhờ vậy con số trên tay sinh viên và con số trong hệ thống là một. Sinh viên chỉ thấy điểm của CHÍNH MÌNH, và không thấy từng thành viên hội đồng đã cho bao nhiêu (BR-23). Lỗi: DECISION_STATUS_INVALID · NOT_FOUND · FORBIDDEN_ROLE.

##### `POST /api/v1/decisions/{id:int}/action-items`

*Action* `CreateActionItem` · *Quyền* `Lecturer`

FR-TRI-07 · Thêm một mục cần xử lý vào nháp quyết định.

Mã của mục do server sinh (`AI-01`, `AI-02`…): nó là khoá nghiệp vụ cùng quyết định, nên để client chọn nghĩa là hai người thêm mục cùng lúc sẽ đụng khoá. Chỉ mục `Mandatory` quyết định kết quả theo dõi hạn sửa (BR-30). Lỗi: DECISION_NOT_EDITABLE · VALIDATION_FAILED · NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT.

### TriangulationController

`/api/v1` · `TriangulationController.cs` · 7 action · lớp 1: `đã đăng nhập`

TRI · Ma trận truy vết, chốt xung đột, gợi ý kết luận và ma trận điểm (`docs/api/tri.md`, FR-TRI-02…05, FR-TRI-13).

**Ba luật của module, và cả ba được ép ở backend** (SRS §3.12): không bình quân ba trụ · giá trị External thắng khi các nguồn đồng thuận (BR-33) · hội đồng không chọn kết luận tốt hơn gợi ý (BR-28). Luật thứ ba sống ở `DecisionWriteGuard` và thuộc `DecisionsController`.

**Cột Industry bị che với thành viên hội đồng tới khi khoá đánh giá** (BR-31) — ô vẫn được trả ra với `masked = true` để họ biết có một trụ sẽ hiện sau đó.

`FR-TRI-01`, `FR-TRI-02` phần tính lại và `FR-TRI-10` **không có endpoint**: chúng là hai job nền (tính lại mỗi 5 phút, theo dõi hạn sửa mỗi 15 phút).

##### `GET /api/v1/review-sessions/{id:int}/triangulation-matrix`

*Action* `GetMatrix` · *Quyền* kế thừa lớp controller

FR-TRI-03 · Ma trận truy vết của một lượt: nhận định × nguồn.

Thành viên hội đồng, GVHD của nhóm, Program Manager và thành viên nhóm đều đọc được; cột Industry bị che theo BR-31, và mỗi ô mang sẵn tham chiếu minh chứng (NFR-14). Lỗi: NOT_FOUND · FORBIDDEN_ROLE.

##### `GET /api/v1/review-sessions/{id:int}/claim-results`

*Action* `GetClaimResults` · *Quyền* kế thừa lớp controller

FR-TRI-02 · Kết quả nhận định đã gộp của một lượt, kèm phiên bản thuật toán.

Rẻ hơn ma trận nhiều: dùng cho dashboard và cho nút gửi duyệt, nơi chỉ cần biết còn bao nhiêu xung đột. Lỗi: NOT_FOUND · FORBIDDEN_ROLE.

##### `POST /api/v1/claim-results/{id:int}/resolve`

*Action* `ResolveConflict` · *Quyền* `Lecturer`

FR-TRI-04 · Hội đồng chốt giá trị cuối của một nhận định đang xung đột.

**Chỉ SAU khi lượt khoá đánh giá** (BR-31), và giá trị chốt phải nằm trong khoảng các trụ đã ghi (BR-41): hội đồng chọn GIỮA các bằng chứng, không đưa thêm một giá trị thứ tư. Ghi chú là BẮT BUỘC — cặp giá trị trước/sau mà không có lý do thì không giải thích được gì. Lỗi: CLAIM_RESULT_NOT_IN_CONFLICT · RESOLUTION_VALUE_OUT_OF_RANGE · CLAIM_VALUE_INVALID · CONFLICT · VALIDATION_FAILED · NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT · FORBIDDEN_BEFORE_JUDGMENT_LOCK.

##### `GET /api/v1/review-sessions/{id:int}/suggested-outcome`

*Action* `GetSuggestedOutcome` · *Quyền* `Lecturer`

FR-TRI-05 · Kết luận GỢI Ý của nhóm và của từng sinh viên.

Chỉ mốc `outcomeMode = ClaimCeiling` (BR-27), và chỉ thành viên hội đồng của lượt: gợi ý nói trước kết quả của nhóm, nên sinh viên không được thấy nó trước khi công bố (BR-23). Response kèm danh sách nhận định bắt buộc chưa chốt và cờ `unsettledBlocksApproval` — ở Review 1 và Review 2 đó chỉ là cảnh báo (BR-32). Lỗi: OUTCOME_MODE_NOT_CLAIM_CEILING · NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT.

##### `GET /api/v1/review-sessions/{id:int}/defense-scores`

*Action* `GetDefenseScores` · *Quyền* `Lecturer`

FR-TRI-13 · Ma trận điểm của một lượt, đã lọc theo người gọi.

Chỉ mốc `outcomeMode = ScoreMatrix` và chỉ SAU khi khoá đánh giá — FR-TRI-13 nói rõ *"so that scores are not anchored on tool evidence"*. Trước khi buổi đóng, mỗi thành viên chỉ thấy điểm của chính mình; Chủ tịch thấy cả ma trận. Lỗi: OUTCOME_MODE_NOT_SCORE_MATRIX · NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT · FORBIDDEN_BEFORE_JUDGMENT_LOCK.

##### `PUT /api/v1/review-sessions/{id:int}/defense-scores`

*Action* `SaveDefenseScores` · *Quyền* `Lecturer`

FR-TRI-13 · Nhập hoặc sửa điểm của CHÍNH người gọi.

`scoredByUserId` lấy từ access token, không từ body: một field trong body nghĩa là một thành viên ghi được điểm thay người khác. Lỗi: OUTCOME_MODE_NOT_SCORE_MATRIX · DEFENSE_SCORE_OUT_OF_RANGE · SCORE_COMPONENT_NOT_IN_FRAMEWORK · SCORE_COMPONENT_SCOPE_MISMATCH · VALIDATION_FAILED · NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT · FORBIDDEN_BEFORE_JUDGMENT_LOCK.

##### `GET /api/v1/review-sessions/{id:int}/defense-scores/aggregate`

*Action* `GetDefenseScoreAggregate` · *Quyền* `Lecturer, ProgramManager`

FR-TRI-13 · Điểm tổng hợp của một lượt, kèm phiên bản công thức.

Hẹp hơn đường đọc ma trận: chỉ Chủ tịch và Program Manager, vì tổng hợp cho thấy kết quả cuối của từng sinh viên trước khi quyết định được công bố. Lỗi: OUTCOME_MODE_NOT_SCORE_MATRIX · NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT · FORBIDDEN_BEFORE_JUDGMENT_LOCK.

### ActionItemsController

`/api/v1/action-items` · `ActionItemsController.cs` · 5 action · lớp 1: `đã đăng nhập`

TRI · Mục cần xử lý sau quyết định (`docs/api/tri.md`, FR-TRI-07, FR-TRI-11, FR-TRI-12).

**Ba vai, ba việc khác nhau**: hội đồng TẠO và SỬA mục khi quyết định còn nháp (FR-TRI-07), leader của nhóm TRẢ LỜI sau khi công bố (FR-TRI-11, BR-05), người chấm XÁC MINH hoặc TỪ CHỐI (FR-TRI-12).

**Mục `Mandatory` là thứ quyết định kết quả theo dõi hạn sửa** (BR-30): tới `revisionDueAt`, nếu còn mục bắt buộc chưa `Verified` thì kết luận hiệu lực của nhóm và của mọi sinh viên thành `Redo` — job FR-TRI-10 làm việc đó, không có ai bấm nút nào.

⚠ SRS §5.4 #10 còn mở: *ai xác nhận khi phản biện không còn*. Hiện thực theo FR-TRI-12 nguyên văn — ở mốc ràng buộc chỉ hội đồng của lượt, ở Review 1 và Review 2 thì GVHD của nhóm cũng được.

##### `PATCH /api/v1/action-items/{id:int}`

*Action* `Update` · *Quyền* `Lecturer`

FR-TRI-07 · Sửa một mục cần xử lý.

Chỉ khi quyết định còn `Draft`. Mã của mục KHÔNG đổi: nó đã xuất hiện trong biên bản và trong thư gửi nhóm. Lỗi: DECISION_NOT_EDITABLE · VALIDATION_FAILED · NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT.

##### `DELETE /api/v1/action-items/{id:int}`

*Action* `Delete` · *Quyền* `Lecturer`

FR-TRI-07 · Xoá một mục cần xử lý khỏi nháp.

Xoá CỨNG, khác với dòng biên bản (xoá mềm): một mục chưa bao giờ ra khỏi nháp thì chưa có ai dựa vào nó. Nháp đã gửi duyệt thì không xoá được nữa. Lỗi: DECISION_NOT_EDITABLE · NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT.

##### `POST /api/v1/action-items/{id:int}/responses`

*Action* `Respond` · *Quyền* `Student`

FR-TRI-11 · Leader của nhóm trả lời một mục cần xử lý.

Chỉ leader (BR-05): một trả lời là lời của cả nhóm, nên nó phải có một người chịu trách nhiệm. Trước HẠN của mục — hạn riêng nếu có, nếu không thì hạn sửa của quyết định. Một mục bị từ chối nhận trả lời LẠI được nếu còn hạn. Lỗi: ACTION_ITEM_NOT_OPEN_FOR_RESPONSE · ACTION_ITEM_PAST_DUE · DECISION_STATUS_INVALID · VALIDATION_FAILED · NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT.

##### `POST /api/v1/action-items/{id:int}/verify`

*Action* `Verify` · *Quyền* `Lecturer`

FR-TRI-12 · Xác minh một trả lời.

Một mục `Verified` không còn chặn kết quả theo dõi hạn sửa (BR-30). Lỗi: ACTION_ITEM_NOT_SUBMITTED · NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT.

##### `POST /api/v1/action-items/{id:int}/reject`

*Action* `RejectResponse` · *Quyền* `Lecturer`

FR-TRI-12 · Từ chối một trả lời kèm ghi chú.

Ghi chú là BẮT BUỘC ⚠ SRS §5.4 #10: nhóm gửi lại được nếu còn hạn, nên ghi chú là thứ duy nhất nói cho họ biết còn thiếu gì. Lỗi: ACTION_ITEM_NOT_SUBMITTED · VERIFICATION_NOTE_REQUIRED · VALIDATION_FAILED · NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT.

### CarryOversController

`/api/v1/rounds/{roundId:int}` · `CarryOversController.cs` · 3 action · lớp 1: `đã đăng nhập`

TRI · Chuyển hạng mục trượt sang mốc bảo vệ lần hai (`docs/api/tri.md`, FR-TRI-14).

**Council 2 không có tiêu chí riêng.** Nó đánh giá lại ĐÚNG các hạng mục đã trượt, theo khung của mốc NGUỒN — mỗi dòng mang theo `sourceFrameworkId` và phiên bản của nó, đọc qua quyết định nguồn.

**Chuỗi minh chứng được GIỮ, không chép**: hồ sơ Council 2 đọc lại bộ minh chứng đã niêm phong của mốc nguồn, và niêm phong cũ không bao giờ được mở (BR-19).

⚠ Report 3 §5.4 #7 còn mở: Council 2 nhận hạng mục từ HAI mốc nguồn trong khi `AssessmentRounds.SourceRoundId` chỉ trỏ MỘT. Hiện thực không dựa vào cột đó — mỗi hạng mục mang `sourceDecisionId` riêng, nên khi GVHD chốt thì không phải đổi schema.

##### `GET /api/v1/rounds/{roundId:int}/carry-over-candidates`

*Action* `GetCandidates` · *Quyền* `ProgramManager`

FR-TRI-14 · Các ứng viên CHƯA chuyển sang Council 2, lọc theo lý do.

Quét các quyết định ĐÃ CÔNG BỐ của cùng kỳ và tìm hai nguồn hợp lệ: kết luận `RetakeDefense2` ở Council 1.1, và kết quả `RetakeDefense2` theo ma trận điểm ở Council 1.2. Dòng đã chuyển rồi vẫn hiện ra với `alreadyTransferred = true` — bỏ hẳn sẽ làm Program Manager không biết nó đã được xử lý hay chưa bao giờ xuất hiện. Lỗi: ROUND_NOT_SECOND_DEFENSE · NOT_FOUND · FORBIDDEN_ROLE.

##### `GET /api/v1/rounds/{roundId:int}/carry-overs`

*Action* `List` · *Quyền* `ProgramManager, Lecturer`

FR-TRI-14 · Các hạng mục ĐÃ chuyển sang một mốc Council 2.

Program Manager quản danh sách; hội đồng của mốc Council 2 cũng đọc được để biết họ đánh giá lại những gì. Lỗi: NOT_FOUND · FORBIDDEN_ROLE.

##### `POST /api/v1/rounds/{roundId:int}/carry-overs`

*Action* `Create` · *Quyền* `ProgramManager`

FR-TRI-14 · Chuyển các hạng mục trượt sang mốc Council 2.

Chỉ `ProgramManager`: chuyển hạng mục là quyết định vận hành của chương trình, không phải của một hội đồng cụ thể. Nguồn phải là một quyết định ĐÃ CÔNG BỐ — trước khi công bố thì kết luận còn sửa được. Trạng thái ban đầu là `Pending`, hoặc `Scheduled` nếu nhóm đã có lượt ở mốc đích. Nhóm và GVHD được thông báo. Lỗi: ROUND_NOT_SECOND_DEFENSE · SOURCE_DECISION_NOT_PUBLISHED · CARRY_OVER_ALREADY_EXISTS · VALIDATION_FAILED · NOT_FOUND · FORBIDDEN_ROLE.

---

## RPT · Báo cáo và thông báo

### ResearchDatasetReportsController

`/api/v1/reports/research-dataset` · `ResearchDatasetReportsController.cs` · 4 action · lớp 1: `ProgramManager`

RPT · Xuất bộ dữ liệu nghiên cứu đã ẩn danh (FR-RPT-05) — `docs/api/rpt.md`.

Chỉ `ProgramManager`. **Controller riêng, không gộp vào `RoundSummaryReportsController`**: hai lần xuất có mức nhạy cảm khác nhau — bản tổng hợp mốc là dữ liệu vận hành, bộ dữ liệu nghiên cứu là dữ liệu của những người đã ký đồng ý. Hai route riêng để về sau siết quyền một bên mà không phải siết bên kia, và để một id của loại này không tải được qua endpoint của loại kia.

⚠ Cách ẩn danh đang theo một lựa chọn mặc định an toàn trong khi Report 3 §5.4 #11 còn chờ GVHD chốt — xem `ResearchPseudonymMap`.

##### `POST /api/v1/reports/research-dataset`

*Action* `Start` · *Quyền* kế thừa lớp controller

FR-RPT-05 · Yêu cầu xuất bộ dữ liệu nghiên cứu. Trả 202, client poll trạng thái.

Lỗi: VALIDATION_FAILED · NOT_FOUND · FORBIDDEN_ROLE.

##### `GET /api/v1/reports/research-dataset`

*Action* `List` · *Quyền* kế thừa lớp controller

FR-RPT-05 · Các lần xuất đã yêu cầu, mới nhất trước.

Lỗi: VALIDATION_FAILED · FORBIDDEN_ROLE.

##### `GET /api/v1/reports/research-dataset/{id:int}`

*Action* `Get` · *Quyền* kế thừa lớp controller

FR-RPT-05 · Trạng thái một lần xuất.

Lỗi: NOT_FOUND · FORBIDDEN_ROLE.

##### `GET /api/v1/reports/research-dataset/{id:int}/file`

*Action* `Download` · *Quyền* kế thừa lớp controller

FR-RPT-05 · Tải file đã xong. Mỗi lần tải ghi `AuditLogs` (`Export`).

Dấu vết của lần tải quan trọng hơn ở đây so với FR-RPT-02: đây là dữ liệu của người đã đồng ý cho nghiên cứu, và họ có quyền biết nó đã rời hệ thống bao nhiêu lần. Lỗi: REPORT_NOT_READY · REPORT_FAILED · NOT_FOUND · FORBIDDEN_ROLE.

### RoundSummaryReportsController

`/api/v1/reports/round-summary` · `RoundSummaryReportsController.cs` · 4 action · lớp 1: `ProgramManager`

RPT · Xuất bản tổng hợp mốc (FR-RPT-02) — `docs/api/rpt.md`.

Chỉ `ProgramManager`. Không có lớp 2 của `NFR-05`: bản tổng hợp là cái nhìn toàn mốc, PM không được phân công theo nhóm hay hội đồng — xem ghi chú của handler.

##### `POST /api/v1/reports/round-summary`

*Action* `Start` · *Quyền* kế thừa lớp controller

FR-RPT-02 · Yêu cầu xuất bản tổng hợp mốc. Trả 202, client poll trạng thái.

Lỗi: VALIDATION_FAILED · NOT_FOUND · FORBIDDEN_ROLE.

##### `GET /api/v1/reports/round-summary`

*Action* `List` · *Quyền* kế thừa lớp controller

FR-RPT-02 · Các lần xuất đã yêu cầu, mới nhất trước.

Lỗi: VALIDATION_FAILED · FORBIDDEN_ROLE.

##### `GET /api/v1/reports/round-summary/{id:int}`

*Action* `Get` · *Quyền* kế thừa lớp controller

FR-RPT-02 · Trạng thái một lần xuất.

Lỗi: NOT_FOUND · FORBIDDEN_ROLE.

##### `GET /api/v1/reports/round-summary/{id:int}/file`

*Action* `Download` · *Quyền* kế thừa lớp controller

FR-RPT-02 · Tải file đã xong. Mỗi lần tải ghi `AuditLogs` (`Export`).

Lỗi: REPORT_NOT_READY · REPORT_FAILED · NOT_FOUND · FORBIDDEN_ROLE.

---

## KHÁC · chưa gán được module

### PeopleLookupController

`/api/v1/people-lookup` · `PeopleLookupController.cs` · 1 action · lớp 1: `ProgramManager`

PM assignment lookup, separate from the Admin user directory.

##### `GET /api/v1/people-lookup`

*Action* `Find` · *Quyền* kế thừa lớp controller
