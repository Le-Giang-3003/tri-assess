# Ghi chú endpoint — USR · Người dùng, hồ sơ, cấu hình hệ thống

> **File này được SINH RA — đừng sửa tay.** Nguồn là XML doc comment của từng action trong
> `backend/src/TriAssess.Api/Controllers/`. Sửa comment trong code rồi sinh lại:
>
> ```powershell
> node docs/api/build-endpoint-notes.mjs
> ```

**7 controller class · 34 action.** Mục lục cả 227 action: [`endpoint-notes.md`](../endpoint-notes.md). Hợp đồng HTTP đầy đủ của module này — request body, response body, mã lỗi, TypeScript interface — ở [`docs/api/usr.md`](../usr.md), và **nó đúng khi hai bên lệch**.

| Controller | Route gốc | Action |
| --- | --- | ---: |
| [`AuditLogsController`](#auditlogscontroller) | `/api/v1/audit-logs` | 1 |
| [`MeController`](#mecontroller) | `/api/v1/me` | 8 |
| [`PrivacyNoticeAdminController`](#privacynoticeadmincontroller) | `/api/v1/privacy-notice` | 5 |
| [`PrivacyNoticeController`](#privacynoticecontroller) | `/api/v1/privacy-notice` | 2 |
| [`PermissionReportsController`](#permissionreportscontroller) | `/api/v1/reports/permission` | 5 |
| [`SystemSettingsController`](#systemsettingscontroller) | `/api/v1/settings` | 3 |
| [`UsersController`](#userscontroller) | `/api/v1/users` | 10 |

---

## AuditLogsController

`/api/v1/audit-logs` · `AuditLogsController.cs` · 1 action · lớp 1: `Admin`

USR · Tra cứu audit log (FR-USR-03) — api doc §4.1.7. CHỈ ĐỌC: không có endpoint ghi, sửa, xoá.

### `GET /api/v1/audit-logs`

*Action* `List` · *Quyền* kế thừa lớp controller

FR-USR-03 · Lọc audit log trong một khoảng tối đa 31 ngày, mới nhất trước.

Lỗi: VALIDATION_FAILED · FORBIDDEN_ROLE.

---

## MeController

`/api/v1/me` · `MeController.cs` · 8 action · lớp 1: `đã đăng nhập`

USR · Các thao tác của người dùng lên CHÍNH MÌNH (`Auth: any +self`, API doc §4.1).

KHÔNG miễn trừ khỏi màn chặn BR-38: mọi thao tác ở đây đòi người dùng đã xác nhận thông báo hiện hành. Không có role nào được yêu cầu — người gọi chỉ tác động lên tài khoản của mình, nên lớp phân công của NFR-05 chính là `+self` lấy từ access token.

### `PUT /api/v1/me/research-consent`

*Action* `SetResearchConsent` · *Quyền* kế thừa lớp controller

FR-USR-05 [v1.1] · Đồng ý hoặc rút lại việc cho dữ liệu của mình dùng trong nghiên cứu.

Lỗi: VALIDATION_FAILED · UNAUTHENTICATED · PRIVACY_NOTICE_REQUIRED.

### `PUT /api/v1/me/github-username`

*Action* `SetGitHubUsername` · *Quyền* `Student`

FR-USR-04 · Sinh viên khai hoặc đổi GitHub username của mình. Server lưu chữ thường.

Lỗi: VALIDATION_FAILED · GITHUB_USERNAME_TAKEN · FORBIDDEN_ROLE · PRIVACY_NOTICE_REQUIRED.

### `GET /api/v1/me/schedule`

*Action* `GetSchedule` · *Quyền* kế thừa lớp controller

FR-SCH-11 · Lịch review của CHÍNH người gọi, kèm vai, giờ, phòng và hội đồng.

MỘT endpoint cho cả giảng viên và sinh viên — `role` nói người gọi có mặt với vai gì (`Chair` · `Reviewer` · `Secretary` · `TeamLeader` · `TeamMember`). Không có tham số nào chỉ sang người khác, nên endpoint này không rò lịch của ai (NFR-05).

Lỗi: UNAUTHENTICATED · PRIVACY_NOTICE_REQUIRED.

### `GET /api/v1/me/results`

*Action* `GetResults` · *Quyền* `Student`

FR-RPT-03 · Kết quả ĐÃ CÔNG BỐ của chính mình: kết luận nhóm, kết luận của mình, nhận định, mục cần xử lý và điểm thành phần của mình.

`BR-23` · Không thấy gì trước khi quyết định được công bố — quyết định còn `Draft`/`PendingApproval`/`Approved` thì KHÔNG có trong kết quả, và endpoint trả mảng rỗng chứ không 404: "chưa có kết quả" là một câu trả lời hợp lệ, không phải một lỗi. Lỗi: FORBIDDEN_ROLE.

### `GET /api/v1/me/notifications`

*Action* `GetNotifications` · *Quyền* kế thừa lớp controller

FR-RPT-04 · Thông báo trong ứng dụng của chính mình, mới nhất trước.

Mọi role đọc được: 11 sự kiện của FR-RPT-04 đi tới cả sinh viên, GVHD, hội đồng và PM. Lỗi: VALIDATION_FAILED.

### `GET /api/v1/me/notifications/unread-count`

*Action* `GetUnreadCount` · *Quyền* kế thừa lớp controller

FR-RPT-04 · Số thông báo chưa đọc — cho chỉ số trên chuông ở mọi màn hình.

Đếm thông báo của CHÍNH người gọi, nên không có `NOT_FOUND`: chưa có thông báo nào thì `unreadCount` là `0`, không phải `404`. Lỗi: ACCOUNT_INACTIVE · PRIVACY_NOTICE_REQUIRED.

### `POST /api/v1/me/notifications/{id:int}/read`

*Action* `MarkNotificationRead` · *Quyền* kế thừa lớp controller

FR-RPT-04 · Đánh dấu một thông báo của chính mình là đã đọc. Idempotent.

Trả 404 khi thông báo thuộc người khác, KHÔNG 403: id là số tuần tự nên một 403 sẽ cho người gọi biết thông báo đó tồn tại (CLAUDE.md §3.5). Lỗi: NOT_FOUND.

### `POST /api/v1/me/notifications/read-all`

*Action* `MarkAllNotificationsRead` · *Quyền* kế thừa lớp controller

FR-RPT-04 · Đánh dấu TẤT CẢ thông báo chưa đọc của chính mình là đã đọc.

Chỉ chạm thông báo của CHÍNH người gọi, và là idempotent: gọi lần thứ hai trả `markedCount = 0` chứ không lỗi, nên không có `NOT_FOUND`. Lỗi: ACCOUNT_INACTIVE · PRIVACY_NOTICE_REQUIRED.

---

## PrivacyNoticeAdminController

`/api/v1/privacy-notice` · `PrivacyNoticeAdminController.cs` · 5 action · lớp 1: `Admin`

FR-USR-05 · Phía Admin của thông báo xử lý dữ liệu: đăng, rút, xem phiên bản và ai chưa xác nhận — api doc §4.1.10.

Tách khỏi `PrivacyNoticeController` vì controller kia được MIỄN TRỪ màn chặn BR-38 ở mức class; các endpoint ở đây thì KHÔNG — Admin cũng phải xác nhận thông báo hiện hành trước.

### `GET /api/v1/privacy-notice/versions`

*Action* `ListVersions` · *Quyền* kế thừa lớp controller

FR-USR-05 · Mọi phiên bản, mới nhất trước.

Lỗi: FORBIDDEN_ROLE.

### `GET /api/v1/privacy-notice/versions/{version:int}`

*Action* `GetVersion` · *Quyền* kế thừa lớp controller

FR-USR-05 · Một phiên bản kèm năm mục nội dung.

Lỗi: FORBIDDEN_ROLE · NOT_FOUND.

### `POST /api/v1/privacy-notice/versions`

*Action* `Publish` · *Quyền* kế thừa lớp controller

FR-USR-05 · Đăng phiên bản mới; số phiên bản do server cấp.

Lỗi: VALIDATION_FAILED · PRIVACY_NOTICE_PENDING_EXISTS · CONFLICT · FORBIDDEN_ROLE.

### `POST /api/v1/privacy-notice/versions/{version:int}/withdraw`

*Action* `Withdraw` · *Quyền* kế thừa lớp controller

FR-USR-05 · Rút phiên bản chờ. Idempotent.

Lỗi: PRIVACY_NOTICE_ALREADY_EFFECTIVE · FORBIDDEN_ROLE · NOT_FOUND.

### `GET /api/v1/privacy-notice/acknowledgements`

*Action* `ListAcknowledgements` · *Quyền* kế thừa lớp controller

FR-USR-05 · Ai đã / chưa xác nhận một phiên bản (mặc định: hiện hành, chưa xác nhận).

Lỗi: VALIDATION_FAILED · FORBIDDEN_ROLE · NOT_FOUND.

---

## PrivacyNoticeController

`/api/v1/privacy-notice` · `PrivacyNoticeController.cs` · 2 action · lớp 1: `đã đăng nhập`

FR-USR-05 · Thông báo xử lý dữ liệu. Hai endpoint này thuộc module USR nhưng được làm cùng AUTH, vì BR-38 biến chúng thành MÀN CHẶN của luồng đăng nhập.

Cả controller được miễn trừ khỏi màn chặn — nếu chặn thì người dùng không bao giờ đọc được thứ mà họ phải xác nhận, và không bao giờ xác nhận được.

### `GET /api/v1/privacy-notice/current`

*Action* `GetCurrent` · *Quyền* kế thừa lớp controller

FR-USR-05 · Thông báo đang hiệu lực, kèm trạng thái xác nhận của người gọi.

Lỗi: UNAUTHENTICATED · PRIVACY_NOTICE_NOT_CONFIGURED.

### `POST /api/v1/privacy-notice/acknowledge`

*Action* `Acknowledge` · *Quyền* kế thừa lớp controller

FR-USR-05 · Xác nhận đã đọc thông báo. Đây là thứ MỞ màn chặn của BR-38.

IDEMPOTENT — xác nhận lại phiên bản đã xác nhận trả về bản ghi cũ, không báo lỗi. `researchConsent` là tuỳ chọn và không ảnh hưởng việc mở chặn (FR-USR-05 [v1.1]). Lỗi: VALIDATION_FAILED · UNAUTHENTICATED · NOTICE_VERSION_MISMATCH.

---

## PermissionReportsController

`/api/v1/reports/permission` · `PermissionReportsController.cs` · 5 action · lớp 1: `đã đăng nhập`

USR · Báo cáo phân quyền (FR-USR-06) — `docs/api/usr.md`.

Chỉ `Admin` xuất file; mục xung đột thì `Admin` và `ProgramManager` cùng xem (PM là người sửa lỗi xếp lịch mà báo cáo phát hiện). Không có lớp 2 của NFR-05 — xem handler. Role khai ở TỪNG action, không ở class: hai `[Authorize(Roles)]` chồng nhau là phép AND, nên `Admin` ở class sẽ chặn PM khỏi endpoint xung đột.

### `POST /api/v1/reports/permission`

*Action* `Start` · *Quyền* `Admin`

FR-USR-06 · Yêu cầu xuất báo cáo phân quyền (Excel hoặc CSV). Trả 202, client poll.

Lỗi: VALIDATION_FAILED · NOT_FOUND · FORBIDDEN_ROLE.

### `GET /api/v1/reports/permission`

*Action* `List` · *Quyền* `Admin`

FR-USR-06 · Các lần xuất đã yêu cầu, mới nhất trước.

Lỗi: VALIDATION_FAILED · FORBIDDEN_ROLE.

### `GET /api/v1/reports/permission/conflicts`

*Action* `Conflicts` · *Quyền* `Admin, ProgramManager`

FR-USR-06 · Mục kiểm tra xung đột trong phạm vi kỳ / mốc / nhóm, không xuất file.

Lỗi: VALIDATION_FAILED · NOT_FOUND · FORBIDDEN_ROLE.

### `GET /api/v1/reports/permission/{id:int}`

*Action* `Get` · *Quyền* `Admin`

FR-USR-06 · Trạng thái một lần xuất.

Lỗi: NOT_FOUND · FORBIDDEN_ROLE.

### `GET /api/v1/reports/permission/{id:int}/file`

*Action* `Download` · *Quyền* `Admin`

FR-USR-06 · Tải file của lần xuất đã xong. Mỗi lần tải ghi `AuditLogs` (`Export`).

Lỗi: REPORT_NOT_READY · REPORT_FAILED · NOT_FOUND · FORBIDDEN_ROLE.

---

## SystemSettingsController

`/api/v1/settings` · `SystemSettingsController.cs` · 3 action · lớp 1: `Admin`

USR · Cấu hình hệ thống (`docs/api/usr.md`, FR-USR-02).

**Danh mục khoá là ĐÓNG** (`SystemSettingCatalog`): không có endpoint tạo hay xoá khoá, chỉ sửa giá trị của khoá đã khai trong code. Một endpoint nhận khoá bất kỳ nghĩa là người vận hành gõ sai một chữ và tạo ra một khoá chết mà không code nào đọc.

**Không khoá nào ở đây là secret** (NFR-08): khoá API, connection string và signing key sống ở `appsettings.Development.json` hoặc kho bí mật của môi trường. Vì vậy cả ba endpoint trả giá trị ra ngoài mà không che gì.

Chỉ `Admin`: FR-USR-02 cột Actor ghi `ADM`. Công tắc AI THẬT là của từng kỳ (`PUT /terms/{id}/ai-settings`, FR-AI-05) — khoá `ai.enabled` ở đây chỉ là giá trị mặc định cho kỳ mới tạo.

### `GET /api/v1/settings`

*Action* `List` · *Quyền* kế thừa lớp controller

FR-USR-02 · Mọi khoá cấu hình của hệ thống.

Trả theo DANH MỤC, không theo nội dung bảng: một khoá chưa ai sửa vẫn hiện ra với giá trị mặc định (`isStored = false`), còn một dòng còn sót của phiên bản cũ thì không. Lỗi: FORBIDDEN_ROLE.

### `GET /api/v1/settings/{key}`

*Action* `Get` · *Quyền* kế thừa lớp controller

FR-USR-02 · Một khoá cấu hình theo tên.

Lỗi: SETTING_NOT_FOUND · FORBIDDEN_ROLE.

### `PUT /api/v1/settings/{key}`

*Action* `Update` · *Quyền* kế thừa lớp controller

FR-USR-02 · Sửa giá trị của một khoá cấu hình.

Giá trị được KIỂM và CHUẨN HOÁ theo dạng của khoá trước khi lưu: `True`, `true` và `TRUE` đều hợp lệ nhưng chỉ một dạng được lưu, nên code đọc khoá không phải so chuỗi theo nhiều cách. Lỗi: SETTING_NOT_FOUND · SETTING_VALUE_INVALID · VALIDATION_FAILED · FORBIDDEN_ROLE.

---

## UsersController

`/api/v1/users` · `UsersController.cs` · 10 action · lớp 1: `Admin`

USR · Quản trị người dùng (FR-USR-01, FR-USR-04 phần gỡ username) — api doc §4.1.2–4.1.6.

Chỉ `Admin`. Không có endpoint xoá; hồ sơ sinh viên và nhóm chỉ do import TẠO (BR-06, BR-20), `PUT /users/{id}` chỉ sửa hồ sơ đã có. `POST /users` là ngoại lệ HẸP của BR-06 — chỉ hai role vận hành, để database trống thoát khỏi vòng lặp kỳ ⇄ PM ⇄ hồ sơ giảng viên; lý do đầy đủ ở `CreateUserCommandHandler`. Controller không có `if` nghiệp vụ nào — mọi luật nằm trong handler.

### `GET /api/v1/users`

*Action* `List` · *Quyền* kế thừa lớp controller

FR-USR-01 · Tra cứu người dùng.

Lỗi: VALIDATION_FAILED · FORBIDDEN_ROLE.

### `GET /api/v1/users/{id:int}`

*Action* `Get` · *Quyền* kế thừa lớp controller

FR-USR-01 · Chi tiết một tài khoản.

Lỗi: FORBIDDEN_ROLE · NOT_FOUND.

### `POST /api/v1/users`

*Action* `Create` · *Quyền* kế thừa lớp controller

FR-USR-01 · Tạo tay một tài khoản vận hành (ngoại lệ hẹp của BR-06).

Lỗi: VALIDATION_FAILED · USER_EMAIL_TAKEN · LECTURER_CODE_TAKEN · PROGRAM_MANAGER_REQUIRES_LECTURER · FORBIDDEN_ROLE.

### `PUT /api/v1/users/{id:int}`

*Action* `Update` · *Quyền* kế thừa lớp controller

FR-USR-01 · Sửa email, họ tên và hồ sơ sinh viên / giảng viên của một tài khoản.

Thay toàn bộ. Đổi email thì gỡ liên kết Google và đăng xuất người đó. Lỗi: VALIDATION_FAILED · USER_EMAIL_TAKEN · STUDENT_CODE_TAKEN · LECTURER_CODE_TAKEN · GITHUB_USERNAME_TAKEN · CONFLICT · FORBIDDEN_ROLE · NOT_FOUND.

### `PUT /api/v1/users/{id:int}/roles/{role}`

*Action* `GrantRole` · *Quyền* kế thừa lớp controller

FR-USR-01 · Cấp một role (`Admin`, `ProgramManager`). Idempotent.

Lỗi: VALIDATION_FAILED · ROLE_NOT_GRANTABLE · PROGRAM_MANAGER_REQUIRES_LECTURER · ADMIN_NOT_ALLOWED_FOR_STUDENT · FORBIDDEN_ROLE · NOT_FOUND.

### `DELETE /api/v1/users/{id:int}/roles/{role}`

*Action* `RevokeRole` · *Quyền* kế thừa lớp controller

FR-USR-01 · Thu hồi một role (`Admin`, `ProgramManager`). Idempotent.

Lỗi: VALIDATION_FAILED · ROLE_NOT_GRANTABLE · LAST_ACTIVE_ADMIN · CONFLICT · FORBIDDEN_ROLE · NOT_FOUND.

### `POST /api/v1/users/{id:int}/deactivate`

*Action* `Deactivate` · *Quyền* kế thừa lớp controller

FR-USR-01 · Vô hiệu hoá tài khoản và thu hồi mọi phiên. Idempotent.

Lỗi: LAST_ACTIVE_ADMIN · CONFLICT · FORBIDDEN_ROLE · NOT_FOUND.

### `POST /api/v1/users/{id:int}/activate`

*Action* `Activate` · *Quyền* kế thừa lớp controller

FR-USR-01 · Kích hoạt lại tài khoản. Idempotent.

Lỗi: FORBIDDEN_ROLE · NOT_FOUND.

### `POST /api/v1/users/{id:int}/password/reset`

*Action* `ResetPassword` · *Quyền* kế thừa lớp controller

FR-USR-01 · Cấp lại mật khẩu cho người dùng quên mật khẩu; mật khẩu mới chỉ trả một lần.

Lỗi: OWN_PASSWORD_RESET_NOT_ALLOWED · CONFLICT · FORBIDDEN_ROLE · NOT_FOUND.

### `POST /api/v1/users/{id:int}/github-username/release`

*Action* `ReleaseGitHubUsername` · *Quyền* kế thừa lớp controller

FR-USR-04 · Gỡ GitHub username bị chiếm, kèm lý do bắt buộc.

Lỗi: VALIDATION_FAILED · GITHUB_USERNAME_NOT_SET · FORBIDDEN_ROLE · NOT_FOUND.
