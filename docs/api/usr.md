# USR — Người dùng và hệ thống

| | |
| --- | --- |
| Phiên bản | **1.4.0** · 2026-12-26 |
| Trạng thái | ✅ Đã hiện thực — 28 endpoint cho `FR-USR-01`…`FR-USR-06` (đủ 6 FR) |
| Quy ước chung | [README.md](README.md) — envelope, lỗi dùng chung, phân trang |

**Không có API xoá người dùng.** Hồ sơ sinh viên, hồ sơ giảng viên và nhóm chỉ do import ở module ACD **tạo**.

**`PUT /users/{id}` cho Admin sửa mọi thông tin của một tài khoản đã có**, kể cả email và mã số, thêm ở bản
1.4.0. Đây là phần **rộng hơn `FR-USR-01`** của `docs/srs/11-fr-usr.md` (*"hồ sơ chỉ đổi qua import; email và mã
số không bao giờ đổi"*). ⚠️ Chưa được GVHD chốt.

**`POST /users` là ngoại lệ HẸP của `BR-06`** (*"tài khoản chỉ sinh ra từ import"*), thêm ở bản 1.3.0. Lý
do: import cần một kỳ, tạo kỳ cần `ProgramManager`, cấp `ProgramManager` cần hồ sơ giảng viên, và hồ sơ
giảng viên chỉ do import tạo — một vòng lặp mà database trống không thoát ra được. Phạm vi vì vậy hẹp đúng
bằng chỗ vòng lặp đi qua: chỉ cấp được `Admin` và `ProgramManager`, và chỉ tạo kèm hồ sơ **giảng viên**.
Sinh viên, nhóm và phân công vẫn chỉ do import — `BR-06` giữ nguyên hiệu lực cho dữ liệu đánh giá.
⚠️ Chưa được GVHD chốt; nếu GVHD giữ `BR-06` tuyệt đối thì endpoint này phải gỡ.

Mọi endpoint ở đây đi qua màn chặn `PRIVACY_NOTICE_REQUIRED`, **trừ** `GET /privacy-notice/current` và
`POST /privacy-notice/acknowledge`.

## Tóm tắt

| Method | Path | Quyền | Việc | Response | Màn hình |
| --- | --- | --- | --- | --- | --- |
| `GET` | `/users` | `Admin` | Tra cứu người dùng | `200` `UserListItem[]` *(phân trang)* | `SCR-10` |
| `POST` | `/users` | `Admin` | Tạo tay một tài khoản vận hành | `201` `UserDetail` | `SCR-10` |
| `GET` | `/users/{id}` | `Admin` | Chi tiết một người | `200` `UserDetail` | `SCR-11` |
| `PUT` | `/users/{id}` | `Admin` | Sửa email, họ tên, hồ sơ | `200` `UserDetail` | `SCR-11` |
| `PUT` | `/users/{id}/roles/{role}` | `Admin` | Cấp một role | `200` `UserRoles` | `SCR-11` |
| `DELETE` | `/users/{id}/roles/{role}` | `Admin` | Thu hồi một role | `200` `UserRoles` | `SCR-11` |
| `POST` | `/users/{id}/deactivate` | `Admin` | Vô hiệu hoá tài khoản | `200` `UserActivation` | `SCR-11` |
| `POST` | `/users/{id}/activate` | `Admin` | Kích hoạt lại | `200` `UserActivation` | `SCR-11` |
| `POST` | `/users/{id}/password/reset` | `Admin` | Cấp lại mật khẩu cho người quên | `200` `UserPasswordReset` | `SCR-11` |
| `POST` | `/users/{id}/github-username/release` | `Admin` | Gỡ GitHub username bị chiếm | `200` | `SCR-11` |
| `GET` | `/audit-logs` | `Admin` | Xem nhật ký thay đổi | `200` `AuditLogItem[]` *(phân trang)* | `SCR-13` |
| `PUT` | `/me/github-username` | `Student +self` | Khai GitHub username | `200` | `SCR-04` |
| `PUT` | `/me/research-consent` | `any +self` | Đổi ý đồng ý nghiên cứu | `200` | `SCR-04` |
| `GET` | `/privacy-notice/current` | `any` | Đọc thông báo hiện hành | `200` `CurrentPrivacyNotice` | `SCR-02` |
| `POST` | `/privacy-notice/acknowledge` | `any +self` | Xác nhận thông báo | `201` | `SCR-02` |
| `GET` | `/privacy-notice/versions` | `Admin` | Các phiên bản thông báo | `200` `PrivacyNoticeVersionSummary[]` | `SCR-14` |
| `GET` | `/privacy-notice/versions/{version}` | `Admin` | Một phiên bản | `200` `PrivacyNoticeVersionDetail` | `SCR-14` |
| `POST` | `/privacy-notice/versions` | `Admin` | Đăng phiên bản mới | `201` `PrivacyNoticeVersionDetail` | `SCR-14` |
| `POST` | `/privacy-notice/versions/{version}/withdraw` | `Admin` | Rút phiên bản chờ | `200` `PrivacyNoticeVersionDetail` | `SCR-14` |
| `GET` | `/privacy-notice/acknowledgements` | `Admin` | Ai đã / chưa xác nhận | `200` *(phân trang)* | `SCR-14` |
| `POST` | `/reports/permission` | `Admin` | Yêu cầu xuất báo cáo phân quyền | `202` `PermissionReportExport` | `SCR-12` |
| `GET` | `/reports/permission` | `Admin` | Các lần xuất, mới nhất trước | `200` `PermissionReportExport[]` *(phân trang)* | `SCR-12` |
| `GET` | `/reports/permission/{id}` | `Admin` | Poll trạng thái một lần xuất | `200` `PermissionReportExport` | `SCR-12` |
| `GET` | `/reports/permission/{id}/file` | `Admin` | Tải file `.xlsx` / `.csv` | `200` file | `SCR-12` |
| `GET` | `/reports/permission/conflicts` | `Admin`, `ProgramManager` | Mục kiểm tra xung đột (không xuất file) | `200` `PermissionConflict[]` | `SCR-12`, màn hình xếp lịch |

---

## Object dùng chung

### `UserReference`

`{ id: int, email: string, fullName: string }` — người thực hiện một việc.

### `UserListItem`

| Field | Kiểu | Null | Ý nghĩa |
| --- | --- | --- | --- |
| `id`, `email`, `fullName` | | | |
| `roles` | `string[]` | | Sắp theo tên |
| `isActive` | `bool` | | |
| `lastLoginAt` | `datetime` | ✔ | `null` = chưa đăng nhập lần nào |
| `studentCode` | `string` | ✔ | `null` nếu không phải sinh viên |
| `lecturerCode` | `string` | ✔ | `null` nếu không phải giảng viên |
| `gitHubUsername` | `string` | ✔ | Chữ thường; `null` nếu chưa khai hoặc không phải sinh viên |

### `UserRole`

| Field | Kiểu | Ý nghĩa |
| --- | --- | --- |
| `name` | `enum` | `Admin` · `ProgramManager` · `Lecturer` · `Student` |
| `assignedAt` | `datetime` | |
| `managedBy` | `enum` | `Import` — role do import gán (`Lecturer`, `Student`): **khoá nút cấp/thu hồi** · `Admin` — role ADM cấp được (`Admin`, `ProgramManager`) |

### `UserDetail`

| Field | Kiểu | Null | Ý nghĩa |
| --- | --- | --- | --- |
| `id`, `email`, `fullName`, `isActive`, `lastLoginAt` | | | Như `UserListItem` |
| `roles` | `UserRole[]` | | Sắp theo tên |
| `student` | object | ✔ | `{ studentCode, major (✔), cohort (✔), gitHubUsername (✔) }` |
| `lecturer` | object | ✔ | `{ lecturerCode, department (✔) }` |
| `hasPassword` | `bool` | | Có mật khẩu dự phòng |
| `googleLinked` | `bool` | | Đã đăng nhập Google ít nhất một lần |
| `lockoutEndAt` | `datetime` | ✔ | Khác `null` và ở tương lai = đang bị khoá tạm vì sai mật khẩu |
| `privacyNotice` | object | | `{ acknowledgedVersion: int \| null, acknowledgedAt: datetime \| null }` — lần xác nhận gần nhất |
| `assignments` | `Assignments` | | Xem [auth.md](auth.md#assignments) |
| `createdAt` | `datetime` | | Lúc import tạo tài khoản |

### `UserRoles`

`{ userId: int, roles: UserRole[] }` — tập role **sau** thao tác.

### `UserActivation`

| Field | Kiểu | Ý nghĩa |
| --- | --- | --- |
| `userId` | `int` | |
| `isActive` | `bool` | Trạng thái **sau** thao tác |
| `revokedSessionCount` | `int` | Số phiên vừa bị đăng xuất. Luôn `0` ở `activate` |
| `activeAssignments` | `Assignments` | Phân công còn hiệu lực. **Khác rỗng → nhắc Admin báo PM thay người.** Luôn rỗng ở `activate` |

---

## `GET /users`

**Quyền** `Admin` · `FR-USR-01`, `04` · danh sách **có phân trang**

**Query** *(cộng `page`, `pageSize` — README §1.5)*

| Tham số | Kiểu | Bắt buộc | Ràng buộc |
| --- | --- | --- | --- |
| `q` | `string` | | ≤ 100 ký tự. Tìm **chứa** trong email, họ tên, mã SV, mã GV; không phân biệt hoa thường |
| `role` | `enum` | | `Admin` · `ProgramManager` · `Lecturer` · `Student` |
| `isActive` | `bool` | | Bỏ trống = cả hai |
| `gitHubUsername` | `string` | | **Khớp chính xác** (không phân biệt hoa thường) — để tìm ai đang giữ một username |
| `sort` | `string` | | `email` *(mặc định)* · `fullName` · `lastLoginAt` · `createdAt`, thêm `-` để giảm dần |

**Response `200`** — `data: UserListItem[]`

```json
[
  {
    "id": 17, "email": "gianglse184279@fpt.edu.vn", "fullName": "Lê Giang", "roles": ["Student"],
    "isActive": true, "lastLoginAt": "2026-10-19T02:58:11Z",
    "studentCode": "SE184279", "lecturerCode": null, "gitHubUsername": "legiang-se184279"
  }
]
```

---

## `POST /users`

**Quyền** `Admin` · `FR-USR-01` · ngoại lệ hẹp của `BR-06` (xem đầu file)

**Request**

| Field | Kiểu | Bắt buộc | Ghi chú |
| --- | --- | --- | --- |
| `email` | string ≤256 | ✔ | Khoá nghiệp vụ; đổi sau bằng `PUT /users/{id}` |
| `fullName` | string ≤150 | ✔ | |
| `password` | string | — | Để trống thì tài khoản **chỉ** đăng nhập bằng Google. Khai thì phải đạt `NFR-06`: ≥10 ký tự, có cả chữ và số |
| `role` | `"Admin"` \| `"ProgramManager"` | — | Để trống thì tài khoản **chưa có role nào** và chưa gọi được endpoint nào; cấp sau ở `SCR-11`. `Lecturer`, `Student` bị từ chối bằng `VALIDATION_FAILED` |
| `lecturerCode` | string ≤20 | — | Khai thì tạo kèm hồ sơ giảng viên. **Bắt buộc khi `role` là `ProgramManager`** |
| `department` | string ≤100 | — | Chỉ có nghĩa khi khai `lecturerCode` |

```json
{
  "email": "pm@fpt.edu.vn", "fullName": "Lâm Hữu Khánh Phương",
  "password": "MatKhau2026", "role": "ProgramManager",
  "lecturerCode": "LEC0042", "department": "SE"
}
```

**Response `201`** — `UserDetail`, cùng hình dạng với `GET /users/{id}`. Header `Location` trỏ
`/api/v1/users/{id}`.

**Lỗi riêng**

| HTTP | `code` | Khi nào | Frontend nên làm |
| --- | --- | --- | --- |
| `409` | `USER_EMAIL_TAKEN` | Email đã có tài khoản | Chỉ sang bảng tra cứu: cấp role cho tài khoản đã có thay vì tạo mới |
| `409` | `LECTURER_CODE_TAKEN` | Mã giảng viên đã thuộc tài khoản khác | Báo ở field `lecturerCode` |
| `400` | `PROGRAM_MANAGER_REQUIRES_LECTURER` | `role` là `ProgramManager` mà không khai `lecturerCode` | Mở và yêu cầu field `lecturerCode` |
| `400` | `VALIDATION_FAILED` | Email sai định dạng, mật khẩu không đạt `NFR-06`, hoặc `role` là `Lecturer`/`Student` | `errors` chỉ đúng field |

Tài khoản tạo ra luôn `isActive: true`, `googleLinked: false` (gắn ở lần đăng nhập Google đầu), và
`assignments` ba mảng rỗng — phân công vẫn chỉ đến từ import và từ xếp lịch.

---

## `GET /users/{id}`

**Quyền** `Admin` · `FR-USR-01`

**Response `200`** — `UserDetail`

```json
{
  "id": 3, "email": "phuonglhk@fpt.edu.vn", "fullName": "Lâm Hữu Khánh Phương",
  "isActive": true, "lastLoginAt": "2026-10-18T23:40:02Z",
  "roles": [
    { "name": "Lecturer", "assignedAt": "2026-09-01T02:00:00Z", "managedBy": "Import" },
    { "name": "ProgramManager", "assignedAt": "2026-09-02T03:15:00Z", "managedBy": "Admin" }
  ],
  "student": null,
  "lecturer": { "lecturerCode": "LEC0042", "department": "SE" },
  "hasPassword": true, "googleLinked": true, "lockoutEndAt": null,
  "privacyNotice": { "acknowledgedVersion": 2, "acknowledgedAt": "2026-10-01T01:00:00Z" },
  "assignments": { "teams": [], "supervisedTeams": [ { "teamId": 4, "projectCode": "FA26SE121", "termId": 2, "isPrimary": true } ], "councilMemberships": [] },
  "createdAt": "2026-09-01T02:00:00Z"
}
```

---

## `PUT /users/{id}`

**Quyền** `Admin` · `FR-USR-01` · dùng được cho mọi tài khoản, kể cả tài khoản đang gọi

Thay **toàn bộ**: field tuỳ chọn để trống hoặc `null` là **xoá** giá trị cũ. Role và trạng thái có endpoint riêng.

**Request**

| Field | Kiểu | Bắt buộc | Ghi chú |
| --- | --- | --- | --- |
| `email` | string ≤256 | ✔ | Đổi email thì gỡ liên kết Google, huỷ link đặt lại mật khẩu cũ và đăng xuất người đó. Đổi chữ hoa/thường không tính là đổi. Admin đổi email của **chính mình** thì không bị đăng xuất |
| `fullName` | string ≤150 | ✔ | |
| `studentCode` | string ≤20 | Khi có hồ sơ sinh viên | |
| `major` | string ≤50 | | |
| `cohort` | string ≤10 | | |
| `gitHubUsername` | string ≤39 | | Lưu chữ thường. Đang có mà để trống thì bị từ chối: gỡ phải qua `POST …/github-username/release` để có lý do |
| `lecturerCode` | string ≤20 | Khi có hồ sơ giảng viên | |
| `department` | string ≤100 | | |

Field sinh viên chỉ nhận cho tài khoản có hồ sơ sinh viên, field giảng viên tương tự. Endpoint không tạo hồ sơ mới.

```json
{
  "email": "gianglse184279@fpt.edu.vn", "fullName": "Lê Giang",
  "studentCode": "SE184279", "major": "SE", "cohort": "K18", "gitHubUsername": "legiang-se184279",
  "lecturerCode": null, "department": null
}
```

**Response `200`** — `UserDetail` sau khi sửa

**Lỗi riêng**

| HTTP | `code` | Khi nào | Frontend nên làm |
| --- | --- | --- | --- |
| `400` | `VALIDATION_FAILED` | Sai định dạng, thiếu mã của hồ sơ đang có, hoặc gửi field của hồ sơ không có | `errors` chỉ đúng field |
| `409` | `USER_EMAIL_TAKEN` | Email đã thuộc tài khoản khác | Báo ở `email` |
| `409` | `STUDENT_CODE_TAKEN` | Mã sinh viên đã thuộc tài khoản khác | Báo ở `studentCode` |
| `409` | `LECTURER_CODE_TAKEN` | Mã giảng viên đã thuộc tài khoản khác | Báo ở `lecturerCode` |
| `409` | `GITHUB_USERNAME_TAKEN` | Username đang do sinh viên khác giữ | Báo ở `gitHubUsername` |

**Ảnh hưởng tới import** — import nhận người cũ bằng email và mã số. File còn email hoặc mã cũ sẽ báo
`IDENTITY_MISMATCH`; nếu **cả hai** đã đổi thì file cũ tạo ra người thứ hai. Import lại cũng **ghi đè** họ tên,
ngành, khoá, bộ môn đã sửa tay.

---

## `PUT /users/{id}/roles/{role}` · `DELETE /users/{id}/roles/{role}`

Cấp (`PUT`) hoặc thu hồi (`DELETE`) **một** role. **Quyền** `Admin` · `FR-USR-01` · **không có body**.

| Path | Ràng buộc |
| --- | --- |
| `role` | Chỉ `Admin` hoặc `ProgramManager` |

**Response `200`** — `UserRoles`. Cấp role đã có / thu hồi role không có vẫn `200`, không đổi gì.

**Lỗi riêng**

| HTTP | `code` | Khi nào | Frontend nên làm gì |
| --- | --- | --- | --- |
| 400 | `ROLE_NOT_GRANTABLE` | `role` là `Lecturer` hoặc `Student` — chỉ import gán | Khoá nút theo `managedBy = Import` để không gặp lỗi này |
| 400 | `PROGRAM_MANAGER_REQUIRES_LECTURER` | Cấp `ProgramManager` cho người không có hồ sơ giảng viên | Báo lý do |
| 400 | `ADMIN_NOT_ALLOWED_FOR_STUDENT` | Cấp `Admin` cho sinh viên | Báo lý do |
| 409 | `LAST_ACTIVE_ADMIN` | Thu hồi `Admin` của Admin **cuối cùng** đang hoạt động (kể cả tự thu hồi) | Báo phải cấp Admin cho người khác trước |

---

## `POST /users/{id}/deactivate` · `POST /users/{id}/activate`

**Quyền** `Admin` · `FR-USR-01` · **không có body** · gọi lại nhiều lần cũng được.

- **Vô hiệu hoá:** người đó bị đăng xuất mọi phiên; request kế tiếp của họ nhận `403 ACCOUNT_INACTIVE`.
- **Kích hoạt lại:** người đó đăng nhập lại từ đầu.

**Response `200`** — `UserActivation`.

**Lỗi riêng:** `409 LAST_ACTIVE_ADMIN` — vô hiệu hoá Admin cuối cùng đang hoạt động.

---

## `POST /users/{id}/password/reset`

Cấp mật khẩu mới cho người dùng **quên mật khẩu** và liên hệ Admin. **Quyền** `Admin` · `FR-USR-01`

⚠️ SRS chưa có chức năng này: `FR-AUTH-05` chỉ đặt lại qua email. Chưa được GVHD chốt.

Không có body. Máy chủ tự sinh mật khẩu ngẫu nhiên đạt `NFR-06`; dùng được cả cho tài khoản trước đó chỉ đăng nhập
Google. Mật khẩu cũ hết hiệu lực, khoá tạm được gỡ, mọi phiên bị đăng xuất, link đặt lại trong email cũ bị huỷ.
Hệ thống **không gửi email**: Admin tự chuyển mật khẩu cho người dùng, và người dùng nên đổi lại ở `SCR-04`.

**Response `200`** — `UserPasswordReset`, header `Cache-Control: no-store`

```json
{ "userId": 17, "temporaryPassword": "<mật khẩu mới>", "revokedSessionCount": 1 }
```

`temporaryPassword` **chỉ trả đúng một lần**, không endpoint nào đọc lại được.

**Lỗi riêng**

| HTTP | `code` | Khi nào | Frontend nên làm |
| --- | --- | --- | --- |
| 400 | `OWN_PASSWORD_RESET_NOT_ALLOWED` | Admin cấp cho chính mình | Dẫn sang trang tài khoản, nơi bắt nhập mật khẩu hiện tại |

---

## `POST /users/{id}/github-username/release`

Gỡ GitHub username của một sinh viên khi username đó **bị người khác chiếm**. **Quyền** `Admin` · `FR-USR-04`

Luồng gợi ý: sinh viên báo bị chiếm → Admin tìm người đang giữ bằng `GET /users?gitHubUsername=…` → gỡ →
sinh viên khai lại ở `PUT /me/github-username`.

**Body**

| Field | Kiểu | Bắt buộc | Ràng buộc |
| --- | --- | --- | --- |
| `reason` | `string` | ✔ | 1–500 ký tự, không chỉ khoảng trắng |

**Response `200`** — `{ "userId": 17, "releasedGitHubUsername": "legiang-se184279" }`

**Lỗi riêng**

| HTTP | `code` | Khi nào |
| --- | --- | --- |
| 409 | `GITHUB_USERNAME_NOT_SET` | Sinh viên chưa khai username |
| 404 | `NOT_FOUND` | Không có tài khoản, hoặc tài khoản không phải sinh viên |

---

## `GET /audit-logs`

**Quyền** `Admin` · `FR-USR-03` · danh sách **có phân trang**, luôn **mới nhất trước** (không có `sort`)

**Query** *(cộng `page`, `pageSize`)*

| Tham số | Kiểu | Bắt buộc | Ràng buộc |
| --- | --- | --- | --- |
| `fromAt` | `datetime` | ✔ | |
| `toAt` | `datetime` | ✔ | Sau `fromAt`; khoảng tối đa **31 ngày** |
| `userId` | `int` | | Người thực hiện |
| `entityType` | `string` | | Ví dụ `User`, `Student`, `UserRole`, `Term`, `AssessmentRound` |
| `entityId` | `string` | | Cần đi kèm `entityType`. Khoá kép nối bằng `\|`, ví dụ `17\|2`. Tối đa **500** ký tự |
| `action` | `enum` | | Bộ lọc nhận: `Create` · `Update` · `Delete` · `Login` · `Export` · `GitHubUsernameReleased` |

**Response `200`** — `data: AuditLogItem[]`

| Field | Kiểu | Null | Ý nghĩa |
| --- | --- | --- | --- |
| `id` | `int` | | |
| `createdAt` | `datetime` | | |
| `action` | `string` | | Ngoài 6 giá trị lọc được còn có thể là `Logout`, `RoundTransitioned`, `TermRoundsCloned` |
| `entityType`, `entityId` | `string` | | |
| `user` | `UserReference` | ✔ | `null` = hệ thống (job, seed) hoặc người chưa đăng nhập |
| `ipAddress` | `string` | ✔ | |
| `oldValues` | object | ✔ | `{ tênCột: giáTrịCũ }`, chỉ các cột đã đổi; `null` ở `Create` |
| `newValues` | object | ✔ | Như trên, giá trị mới; `null` ở `Delete` |

```json
[
  {
    "id": 1042, "createdAt": "2026-10-21T03:12:45Z", "action": "Update",
    "entityType": "User", "entityId": "17",
    "user": { "id": 1, "email": "admin@fpt.edu.vn", "fullName": "Quản trị" },
    "ipAddress": "10.0.0.5",
    "oldValues": { "IsActive": true }, "newValues": { "IsActive": false }
  }
]
```

---

## `PUT /me/github-username`

**Quyền** `Student +self` · `FR-USR-04` · `SCR-04`

**Body**

| Field | Kiểu | Bắt buộc | Ràng buộc |
| --- | --- | --- | --- |
| `gitHubUsername` | `string` | ✔ | 1–39 ký tự; chỉ chữ, số, gạch nối; không bắt đầu/kết thúc bằng gạch nối; không có hai gạch nối liền nhau |

**Response `200`** — `{ "gitHubUsername": "legiang-se184279" }` — giá trị đã lưu (**chữ thường**). Đổi
được bất cứ lúc nào; không có thao tác xoá về trống.

**Lỗi riêng**

| HTTP | `code` | Khi nào | Frontend nên làm gì |
| --- | --- | --- | --- |
| 409 | `GITHUB_USERNAME_TAKEN` | Một sinh viên khác đang giữ username này (không nói là ai) | Hiện *"Nếu đây là tài khoản GitHub của bạn, hãy báo Admin"* |

---

## `PUT /me/research-consent`

**Quyền** `any +self` · `FR-USR-05` · `SCR-04`

**Body**

| Field | Kiểu | Bắt buộc | Ràng buộc |
| --- | --- | --- | --- |
| `researchConsent` | `bool` | ✔ | `true` đồng ý, `false` rút lại |

**Response `200`** — `{ "version": 2, "researchConsent": false }` — cập nhật lần xác nhận gần nhất.

---

## `GET /privacy-notice/current`

**Quyền** `any` · **không bị** màn chặn · `FR-USR-05` · `SCR-02`

**Response `200`** — `CurrentPrivacyNotice`

| Field | Kiểu | Null | Ý nghĩa |
| --- | --- | --- | --- |
| `version` | `int` | | Phiên bản hiện hành |
| `effectiveAt` | `datetime` | | |
| `contentMarkdown` | `string` | | Nội dung — render Markdown, không thêm bớt |
| `acknowledgedVersion` | `int` | ✔ | Như `PrivacyNoticeState` ([auth.md](auth.md#privacynoticestate)) |
| `acknowledgementRequired` | `bool` | | Như trên |
| `researchConsent` | `bool` | | Như trên |
| `upcoming` | object | ✔ | Phiên bản sắp hiệu lực: `{ version, effectiveAt, contentMarkdown, acknowledged }` |

---

## `POST /privacy-notice/acknowledge`

**Quyền** `any +self` · **không bị** màn chặn · `FR-USR-05` · `SCR-02`

**Body**

| Field | Kiểu | Bắt buộc | Ràng buộc |
| --- | --- | --- | --- |
| `version` | `int` | ✔ | Phiên bản **hiện hành** hoặc phiên bản **sắp hiệu lực** |
| `researchConsent` | `bool` | | Mặc định `false` |

**Response `201`** — `{ "version": 3, "acknowledgedAt": "2026-10-21T03:00:00Z", "researchConsent": true }`

Xác nhận lại đúng phiên bản đã xác nhận → trả bản cũ và **không** đổi `researchConsent` (đổi ý thì dùng
`PUT /me/research-consent`). Sau khi xác nhận phiên bản hiện hành, gọi lại `GET /auth/me` để bỏ màn chặn.

**Lỗi riêng**

| HTTP | `code` | Khi nào | Frontend nên làm gì |
| --- | --- | --- | --- |
| 400 | `NOTICE_VERSION_MISMATCH` | `version` không phải hiện hành hay sắp hiệu lực; kèm **`currentVersion`** | Tải lại `GET /privacy-notice/current` rồi cho xác nhận lại |

---

## Phía Admin — phiên bản thông báo

### `PrivacyNoticeVersionSummary`

| Field | Kiểu | Null | Ý nghĩa |
| --- | --- | --- | --- |
| `version` | `int` | | |
| `status` | `enum` | | `Current` · `Pending` *(chờ hiệu lực)* · `Superseded` *(đã bị bản sau thay)* · `Withdrawn` *(rút trước khi hiệu lực)* |
| `effectiveAt`, `publishedAt` | `datetime` | | |
| `publishedBy` | `UserReference` | ✔ | `null` với bản seed lúc deploy |
| `withdrawnAt` | `datetime` | ✔ | |
| `acknowledgedCount` | `int` | | Số tài khoản đang hoạt động đã xác nhận bản này |

### `PrivacyNoticeVersionDetail`

`PrivacyNoticeVersionSummary` + `{ dataCollected, purposes, retention, llmDisclosure, contact, contentMarkdown }` (đều `string`, không null).

### `GET /privacy-notice/versions`

**Quyền** `Admin` · **Response `200`** — `data: PrivacyNoticeVersionSummary[]`, mới nhất trước, **không phân trang**.

### `GET /privacy-notice/versions/{version}`

**Quyền** `Admin` · **Response `200`** — `PrivacyNoticeVersionDetail`.

### `POST /privacy-notice/versions`

**Quyền** `Admin` · `FR-USR-05`

**Body** — năm mục văn bản (cho phép Markdown); server tự đánh số phiên bản và ghép `contentMarkdown`.

| Field | Kiểu | Bắt buộc | Ràng buộc |
| --- | --- | --- | --- |
| `dataCollected` | `string` | ✔ | ≤ 2000 — lưu những dữ liệu gì |
| `purposes` | `string` | ✔ | ≤ 2000 — để làm gì |
| `retention` | `string` | ✔ | ≤ 1000 — lưu bao lâu |
| `llmDisclosure` | `string` | ✔ | ≤ 2000 — dữ liệu gửi cho nhà cung cấp AI nào |
| `contact` | `string` | ✔ | ≤ 500 — liên hệ ai |
| `effectiveAt` | `datetime` | | Bỏ trống = hiệu lực ngay; không được ở quá khứ |

**Response `201`** — `PrivacyNoticeVersionDetail`, `status` là `Current` (hiệu lực ngay — **mọi người
dùng** phải xác nhận lại) hoặc `Pending`.

**Lỗi riêng**

| HTTP | `code` | Khi nào | Frontend nên làm gì |
| --- | --- | --- | --- |
| 409 | `PRIVACY_NOTICE_PENDING_EXISTS` | Đã có một phiên bản chờ | Báo phải rút bản chờ trước |

### `POST /privacy-notice/versions/{version}/withdraw`

**Quyền** `Admin` · **không có body** · **Response `200`** — `PrivacyNoticeVersionDetail` với
`status = Withdrawn`. Gọi lại trên bản đã rút vẫn `200`.

**Lỗi riêng**

| HTTP | `code` | Khi nào |
| --- | --- | --- |
| 409 | `PRIVACY_NOTICE_ALREADY_EFFECTIVE` | Phiên bản đã hiệu lực (`Current` / `Superseded`) — không rút được |

### `GET /privacy-notice/acknowledgements`

**Quyền** `Admin` · `SCR-14` · **có phân trang**, sắp theo email · chỉ tính tài khoản đang hoạt động

**Query** *(cộng `page`, `pageSize`)*

| Tham số | Kiểu | Bắt buộc | Ràng buộc |
| --- | --- | --- | --- |
| `version` | `int` | | Mặc định phiên bản hiện hành |
| `acknowledged` | `bool` | | Mặc định `false` — tức **những người đang bị chặn** |
| `role` | `enum` | | Lọc theo role |
| `q` | `string` | | Như `GET /users` |

**Response `200`** — `data` là **object** (không phải mảng); phần đếm của trang vẫn ở `meta.pagination`:

| Field | Kiểu | Ý nghĩa |
| --- | --- | --- |
| `version` | `int` | Phiên bản đang xem |
| `acknowledgedCount` | `int` | Tổng đã xác nhận — **không** phụ thuộc bộ lọc |
| `notAcknowledgedCount` | `int` | Tổng chưa xác nhận — không phụ thuộc bộ lọc |
| `items[]` | array | `{ user: { id, email, fullName, roles }, acknowledgedAt: datetime \| null }` |

---

## Báo cáo phân quyền — `FR-USR-06`

Ai đang giữ role nào và phân công nào, ở nhóm nào và mốc nào, kèm **mục kiểm tra xung đột**. Xuất file là việc
**bất đồng bộ** (`README.md` §1.10): `POST` trả `202`, client poll tới `Succeeded` rồi tải.

**Không có lớp 2 của `NFR-05`**: báo cáo là dữ liệu toàn hệ thống; PM không được phân công theo mốc nên mọi PM xem
được xung đột của mọi mốc. Mục xung đột không chứa dữ liệu Industry nên không kiểm `JudgmentLockedAt`.

### `PermissionReportExport`

| Field | Kiểu | Null | Ý nghĩa |
| --- | --- | --- | --- |
| `id` | `int` | | |
| `status` | `enum` | | `Queued` · `Running` · `Succeeded` · `Failed` |
| `format` | `enum` | | `Xlsx` · `Csv` |
| `termId`, `roundId`, `teamId` | `int` | ✔ | Bộ lọc đã dùng; `null` = không lọc |
| `role` | `AccountRole` | ✔ | Bộ lọc role đã dùng |
| `fileName` | `string` | ✔ | Chỉ có khi `Succeeded` |
| `errorMessage` | `string` | ✔ | Chỉ có khi `Failed` — Admin tạo lần xuất mới |
| `generatedByUserId` | `int` | ✔ | |
| `generatedByEmail` | `string` | ✔ | |
| `createdAt` | `datetime` | | |
| `completedAt` | `datetime` | ✔ | Lúc chuyển `Succeeded` hoặc `Failed` |

### `PermissionConflict`

| Field | Kiểu | Null | Ý nghĩa |
| --- | --- | --- | --- |
| `type` | `enum` | | Xem bảng dưới |
| `detail` | `string` | | Câu tiếng Việt hiển thị được ngay |
| `userId`, `email`, `fullName` | | ✔ | Người liên quan (mục 1, 4) |
| `teamId`, `projectCode` | | ✔ | Nhóm liên quan (mục 1, 3, 4) |
| `roundId`, `roundName`, `councilId`, `councilCode` | | ✔ | Hội đồng liên quan (mục 1, 2, 4) |
| `councilRole` | `string` | ✔ | Vai (mục 1, 2) |
| `expectedCount`, `actualCount` | `int` | ✔ | Mục 2 và 3 |

| `type` | Phát hiện gì | Sửa ở đâu |
| --- | --- | --- |
| `SupervisorOnOwnCouncil` | GVHD ngồi (ở vai bất kỳ) trong hội đồng có lượt chấm nhóm mình — vi phạm `BR-02` | PM thay thành viên (`FR-SCH-13`) |
| `CouncilRoleCountMismatch` | Số thành viên một vai của hội đồng khác `RoundCouncilRoles`; vai có trong hội đồng mà mốc không khai cũng tính (mong đợi 0) | PM sửa hội đồng hoặc cấu hình vai của mốc |
| `TeamLeaderCountInvalid` | Nhóm không có đúng một leader | Import lại danh sách nhóm (`FR-ACD-02`) |
| `InactiveUserWithAssignment` | Tài khoản bị vô hiệu hoá còn phân công **đang hiệu lực**: thành viên / GVHD của nhóm `Active` trong kỳ chưa `Closed`, hoặc thành viên hội đồng của mốc chưa `Closed` | PM thay người, hoặc Admin kích hoạt lại |

Lượt review `Cancelled` không tính vào mục 1 và không kéo hội đồng vào phạm vi khi lọc theo nhóm.

### `POST /reports/permission`

**Quyền** `Admin` · `FR-USR-06`

**Body**

| Field | Kiểu | Bắt buộc | Ràng buộc |
| --- | --- | --- | --- |
| `format` | `enum` | ✔ | `Xlsx` · `Csv` |
| `termId` | `int` | | Lọc theo kỳ |
| `roundId` | `int` | | Lọc theo mốc. Phân công nhóm không gắn mốc nên lấy **nhóm của kỳ chứa mốc**; hội đồng thì đúng của mốc đó |
| `teamId` | `int` | | Lọc theo nhóm; chỉ giữ hội đồng có lượt chấm nhóm này |
| `role` | `AccountRole` | | Chỉ giữ dòng của người **đang giữ** role tài khoản này |

Nhiều bộ lọc thì lấy **giao**. Không lọc gì = toàn hệ thống. Có lọc kỳ / mốc / nhóm thì dòng role tài khoản chỉ
của người có phân công trong phạm vi đó.

**Response `202`** — `PermissionReportExport` ở `Queued`.

**Nội dung file** — một dòng cho mỗi cặp *người × (role hoặc phân công)*: email, họ tên, mã SV/GV, tài khoản hoạt
động, loại (`AccountRole` · `TeamMember` · `TeamSupervisor` · `CouncilMember`), role / vai (`Leader` · `Member` ·
`Primary` · `Secondary` · vai hội đồng), kỳ, mã nhóm, mốc, hội đồng, ngày cấp (trống với GVHD và hội đồng — hai
bảng đó không lưu ngày). `.xlsx` có bốn sheet *Theo người* (một dòng mỗi người, gộp các vai — để đọc), *Phân quyền* (bảng phẳng nói trên), *Xung đột*, *Thông tin*; `.csv` (UTF-8 có BOM) ghi
bảng xung đột nối sau một dòng `# Xung đột`.

**Lỗi riêng**

| HTTP | `code` | Khi nào |
| --- | --- | --- |
| 400 | `VALIDATION_FAILED` | `format` hoặc `role` sai giá trị, id ≤ 0 |
| 404 | `NOT_FOUND` | Kỳ, mốc hoặc nhóm trong bộ lọc không tồn tại |

### `GET /reports/permission`

**Quyền** `Admin` · **có phân trang**, mới nhất trước. `data: PermissionReportExport[]`. Dùng để hiện lịch sử
xuất ở `SCR-12` và để quay lại một lần xuất sau khi tải lại trang.

### `GET /reports/permission/{id}`

**Quyền** `Admin` · poll trạng thái. `404 NOT_FOUND` nếu id không phải một lần xuất báo cáo phân quyền.

### `GET /reports/permission/{id}/file`

**Quyền** `Admin` · trả **file** (không envelope), `Content-Disposition: attachment`. **Mỗi lần tải** ghi một
dòng `AuditLogs` với `action = Export`, `entityType = GeneratedReport`.

**Lỗi riêng**

| HTTP | `code` | Khi nào | Frontend nên |
| --- | --- | --- | --- |
| 409 | `REPORT_NOT_READY` | Còn `Queued` / `Running`; field phụ `currentStatus` | Tiếp tục poll |
| 409 | `REPORT_FAILED` | Lần xuất đã `Failed` | Hiện `errorMessage`, cho tạo lần xuất mới |
| 404 | `NOT_FOUND` | | |

### `GET /reports/permission/conflicts`

**Quyền** `Admin`, `ProgramManager` · chạy bốn mục kiểm tra **đồng bộ**, không xuất file. PM gọi với `roundId`
của mốc đang xếp lịch.

**Query** — `termId`, `roundId`, `teamId` (`int`, đều tuỳ chọn, **phải có ít nhất một**; cùng ý nghĩa như body của
`POST`).

**Response `200`** — `data: PermissionConflict[]`, rỗng nghĩa là không phát hiện xung đột nào.

**Lỗi riêng**

| HTTP | `code` | Khi nào |
| --- | --- | --- |
| 400 | `VALIDATION_FAILED` | Không có bộ lọc nào (`errors.roundId`) |
| 404 | `NOT_FOUND` | Kỳ, mốc hoặc nhóm không tồn tại |

---

## TypeScript

```ts
import type { AccountRole, Assignments } from './auth';

export interface UserReference { id: number; email: string; fullName: string; }

export interface UserListItem {
  id: number; email: string; fullName: string; roles: AccountRole[]; isActive: boolean;
  lastLoginAt: string | null; studentCode: string | null; lecturerCode: string | null; gitHubUsername: string | null;
}

export interface UserRole { name: AccountRole; assignedAt: string; managedBy: 'Import' | 'Admin'; }

/** Body của `POST /users`. `lecturerCode` bắt buộc khi `role` là 'ProgramManager'. */
export interface CreateUserBody {
  email: string; fullName: string; password?: string;
  role?: 'Admin' | 'ProgramManager'; lecturerCode?: string; department?: string;
}

/** Body của `PUT /users/{id}` — thay toàn bộ, `null` là xoá giá trị cũ. */
export interface UpdateUserBody {
  email: string;
  fullName: string;
  studentCode: string | null;
  major: string | null;
  cohort: string | null;
  gitHubUsername: string | null;
  lecturerCode: string | null;
  department: string | null;
}

export interface UserDetail {
  id: number; email: string; fullName: string; isActive: boolean; lastLoginAt: string | null;
  roles: UserRole[];
  student: { studentCode: string; major: string | null; cohort: string | null; gitHubUsername: string | null } | null;
  lecturer: { lecturerCode: string; department: string | null } | null;
  hasPassword: boolean; googleLinked: boolean; lockoutEndAt: string | null;
  privacyNotice: { acknowledgedVersion: number | null; acknowledgedAt: string | null };
  assignments: Assignments;
  createdAt: string;
}

export interface UserRoles { userId: number; roles: UserRole[]; }
/** `temporaryPassword` chỉ trả đúng một lần. */
export interface UserPasswordReset { userId: number; temporaryPassword: string; revokedSessionCount: number; }
export interface UserActivation { userId: number; isActive: boolean; revokedSessionCount: number; activeAssignments: Assignments; }
export interface GitHubUsernameRelease { userId: number; releasedGitHubUsername: string; }

export interface AuditLogItem {
  id: number; createdAt: string; action: string; entityType: string; entityId: string;
  user: UserReference | null; ipAddress: string | null;
  oldValues: Record<string, unknown> | null; newValues: Record<string, unknown> | null;
}

export interface CurrentPrivacyNotice {
  version: number; effectiveAt: string; contentMarkdown: string;
  acknowledgedVersion: number | null; acknowledgementRequired: boolean; researchConsent: boolean;
  upcoming: { version: number; effectiveAt: string; contentMarkdown: string; acknowledged: boolean } | null;
}

export interface PrivacyNoticeAcknowledgement { version: number; acknowledgedAt: string; researchConsent: boolean; }

export type PrivacyNoticeStatus = 'Current' | 'Pending' | 'Superseded' | 'Withdrawn';

export interface PrivacyNoticeVersionSummary {
  version: number; status: PrivacyNoticeStatus; effectiveAt: string; publishedAt: string;
  publishedBy: UserReference | null; withdrawnAt: string | null; acknowledgedCount: number;
}

export interface PrivacyNoticeVersionDetail extends PrivacyNoticeVersionSummary {
  dataCollected: string; purposes: string; retention: string; llmDisclosure: string; contact: string; contentMarkdown: string;
}

export interface PrivacyNoticeAcknowledgementList {
  version: number; acknowledgedCount: number; notAcknowledgedCount: number;
  items: Array<{ user: UserReference & { roles: AccountRole[] }; acknowledgedAt: string | null }>;
}

export type GeneratedReportStatus = 'Queued' | 'Running' | 'Succeeded' | 'Failed';
export type PermissionReportFormat = 'Xlsx' | 'Csv';

export interface StartPermissionReportRequest {
  format: PermissionReportFormat; termId?: number | null; roundId?: number | null; teamId?: number | null;
  role?: AccountRole | null;
}

export interface PermissionReportExport {
  id: number; status: GeneratedReportStatus; format: PermissionReportFormat;
  termId: number | null; roundId: number | null; teamId: number | null; role: AccountRole | null;
  fileName: string | null; errorMessage: string | null;
  generatedByUserId: number | null; generatedByEmail: string | null;
  createdAt: string; completedAt: string | null;
}

export type PermissionConflictType =
  | 'SupervisorOnOwnCouncil' | 'CouncilRoleCountMismatch' | 'TeamLeaderCountInvalid' | 'InactiveUserWithAssignment';

export interface PermissionConflict {
  type: PermissionConflictType; detail: string;
  userId: number | null; email: string | null; fullName: string | null;
  teamId: number | null; projectCode: string | null;
  roundId: number | null; roundName: string | null; councilId: number | null; councilCode: string | null;
  councilRole: string | null; expectedCount: number | null; actualCount: number | null;
}

export type UsrErrorCode =
  | 'ROLE_NOT_GRANTABLE' | 'PROGRAM_MANAGER_REQUIRES_LECTURER' | 'ADMIN_NOT_ALLOWED_FOR_STUDENT'
  | 'LAST_ACTIVE_ADMIN' | 'GITHUB_USERNAME_TAKEN' | 'GITHUB_USERNAME_NOT_SET'
  | 'PRIVACY_NOTICE_PENDING_EXISTS' | 'PRIVACY_NOTICE_ALREADY_EFFECTIVE' | 'NOTICE_VERSION_MISMATCH'
  | 'REPORT_NOT_READY' | 'REPORT_FAILED';
```

---

## `FR-USR-02` · Cấu hình hệ thống

**Quyền** `Admin` · `FR-USR-02`

| Method | Path | Việc | Response |
| --- | --- | --- | --- |
| `GET` | `/settings` | Mọi khoá cấu hình | `200` `SystemSetting[]` |
| `GET` | `/settings/{key}` | Một khoá theo tên | `200` `SystemSetting` |
| `PUT` | `/settings/{key}` | Sửa giá trị của một khoá | `200` `SystemSetting` |

**Danh mục khoá là ĐÓNG**: không có endpoint tạo hay xoá khoá, chỉ sửa giá trị của khoá đã khai
trong code. Một endpoint nhận khoá bất kỳ nghĩa là người vận hành gõ sai một chữ và tạo ra một khoá
chết mà không code nào đọc.

**Không khoá nào ở đây là secret** (`NFR-08`): khoá API, connection string và signing key sống ở
`appsettings.Development.json` hoặc kho bí mật của môi trường. Vì vậy cả ba endpoint trả giá trị ra
ngoài mà không che gì.

### `SystemSetting`

| Field | Kiểu | Null | Ý nghĩa |
| --- | --- | --- | --- |
| `key` | `string` | | Tên khoá, ví dụ `ai.enabled` |
| `value` | `string` | | Giá trị ĐANG CÓ HIỆU LỰC — đã lưu, hoặc mặc định của danh mục |
| `valueType` | `string` | | `Boolean` · `Integer` · `String` — quyết định widget nhập |
| `description` | `string` | | Khoá này làm gì, viết cho người vận hành |
| `isRequired` | `boolean` | | Khoá bắt buộc thì chỉ sửa được giá trị, không xoá được |
| `isStored` | `boolean` | | `false` = chưa ai sửa, đang dùng giá trị mặc định |
| `updatedByUserId` · `updatedAt` | | ✓ | |

**Body của `PUT`**: `value` — chuỗi; server **kiểm và CHUẨN HOÁ** theo `valueType` (`True`, `true`
và `TRUE` đều hợp lệ nhưng chỉ `"true"` được lưu).

**Khoá hiện có**

| Khoá | Dạng | Ý nghĩa |
| --- | --- | --- |
| `ai.enabled` | `Boolean` | Giá trị **mặc định** của công tắc AI khi tạo kỳ mới. Công tắc THẬT là của từng kỳ — `PUT /terms/{id}/ai-settings` ([ai.md](ai.md), `FR-AI-05`). Đổi khoá này **không** ảnh hưởng kỳ đã tạo |

**Lỗi riêng**

| HTTP | `code` | Khi nào | Frontend nên làm gì |
| --- | --- | --- | --- |
| 404 | `SETTING_NOT_FOUND` | Khoá không có trong danh mục | Chỉ cho sửa các khoá `GET /settings` trả về |
| 400 | `SETTING_VALUE_INVALID` | Giá trị sai dạng; `extensions.settingValueType` | Dùng widget đúng dạng: checkbox cho `Boolean`, ô số cho `Integer` |

```ts
export interface SystemSetting {
  key: string;
  /** Giá trị đang có hiệu lực — đã lưu, hoặc mặc định của danh mục. */
  value: string;
  valueType: 'Boolean' | 'Integer' | 'String';
  description: string;
  isRequired: boolean;
  /** false = chưa ai sửa, đang dùng giá trị mặc định. */
  isStored: boolean;
  updatedByUserId: number | null;
  updatedAt: string | null;
}

export interface UpdateSystemSettingRequest {
  value: string | null;
}
```

## Lịch sử phiên bản

| Phiên bản | Ngày | Thay đổi | Frontend cần làm |
| --- | --- | --- | --- |
| 1.4.0 | 2026-12-26 | **`PUT /users/{id}`** — Admin sửa email, họ tên, hồ sơ sinh viên / giảng viên của mọi tài khoản. **`POST /users/{id}/password/reset`** — Admin cấp lại mật khẩu cho người quên, object mới `UserPasswordReset`. Mã lỗi mới `STUDENT_CODE_TAKEN`, `OWN_PASSWORD_RESET_NOT_ALLOWED`. Cả hai rộng hơn SRS, chưa được GVHD chốt | Thêm form sửa và nút cấp lại mật khẩu ở `SCR-11` (đã làm) |
| 1.3.1 | 2026-12-24 | `GET /audit-logs`: `entityId` nhận tới **500** ký tự (trước là 64), đủ cho khoá của `RepoCommitFile` có đường dẫn file | Không cần làm gì |
| 1.3.0 | 2026-12-12 | **`POST /users`** — tạo tay một tài khoản vận hành, ngoại lệ HẸP của `BR-06` để database trống thoát khỏi vòng lặp kỳ ⇄ PM ⇄ hồ sơ giảng viên. Chỉ cấp `Admin`/`ProgramManager`, chỉ tạo kèm hồ sơ giảng viên. Mã lỗi mới `USER_EMAIL_TAKEN`, `LECTURER_CODE_TAKEN`; object mới `CreateUserBody`. ⚠️ Chưa được GVHD chốt | Thêm form tạo tài khoản ở `SCR-10` (đã làm: nút *Thêm người dùng*, có chặn thoát khi còn dữ liệu chưa lưu). Mục *Import giảng viên* đã được gỡ khỏi khu Admin của thanh bên — Admin vào import qua khu Program Manager hoặc URL `/pm/imports` |
| 1.2.0 | 2026-11-20 | **`FR-USR-02` cấu hình hệ thống**: 3 endpoint `/settings` (danh mục khoá ĐÓNG, giá trị được chuẩn hoá theo dạng). Object mới `SystemSetting`; mã lỗi mới `SETTING_NOT_FOUND`, `SETTING_VALUE_INVALID`. USR nay đủ 6 FR | Thêm màn cấu hình cho Admin; chọn widget theo `valueType`. Lưu ý `ai.enabled` chỉ là MẶC ĐỊNH cho kỳ mới — công tắc thật ở [ai.md](ai.md) |
| 1.1.0 | 2026-11-03 | **`FR-USR-06` báo cáo phân quyền**: 5 endpoint `/reports/permission` (xuất bất đồng bộ, poll, tải file ghi `AuditLogs` `Export`, lịch sử xuất, mục xung đột cho Admin và PM). Object mới `PermissionReportExport`, `PermissionConflict`; mã lỗi mới `REPORT_NOT_READY`, `REPORT_FAILED` | Dựng `SCR-12`; thêm khối xung đột vào màn hình xếp lịch của PM |
| 1.0.0 | 2026-10-25 | Tách từ `triassess-api-v1.0.md` bản 1.5 (§4.1). Hợp đồng **không đổi**. **Sửa cho khớp code:** ví dụ của các endpoint danh sách trước đây còn ghi `{ items, page, … }` trong `data` — thực tế `data` là mảng và phần đếm ở `meta.pagination` (từ bản 1.5); `assignments` **không còn** luôn rỗng — `teams`, `supervisedTeams` đã có dữ liệu thật; ghi rõ `action` của audit log có thể là `Logout`, `RoundTransitioned`, `TermRoundsCloned` dù bộ lọc không nhận ba giá trị này. Endpoint dự kiến của `FR-USR-02`, `06` chuyển sang `planned-endpoints.md` | Nếu đã viết theo ví dụ cũ: đọc danh sách từ `data` (mảng) và `meta.pagination` |
