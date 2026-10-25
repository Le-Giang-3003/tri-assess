# USR — Người dùng và hệ thống

| | |
| --- | --- |
| Phiên bản | **1.0.0** · 2026-10-25 |
| Trạng thái | ✅ Đã hiện thực — 17 endpoint cho `FR-USR-01`, `03`, `04`, `05`. Chưa có: `FR-USR-02` (cấu hình), `FR-USR-06` (báo cáo phân quyền) |
| Quy ước chung | [README.md](README.md) — envelope, lỗi dùng chung, phân trang |

**Không có API tạo, sửa hồ sơ hay xoá người dùng.** Tài khoản và hồ sơ (họ tên, ngành, khoá, bộ môn) chỉ
đến từ import ở module ACD. Email, mã sinh viên, mã giảng viên không bao giờ đổi.

Mọi endpoint ở đây đi qua màn chặn `PRIVACY_NOTICE_REQUIRED`, **trừ** `GET /privacy-notice/current` và
`POST /privacy-notice/acknowledge`.

## Tóm tắt

| Method | Path | Quyền | Việc | Response | Màn hình |
| --- | --- | --- | --- | --- | --- |
| `GET` | `/users` | `Admin` | Tra cứu người dùng | `200` `UserListItem[]` *(phân trang)* | `SCR-10` |
| `GET` | `/users/{id}` | `Admin` | Chi tiết một người | `200` `UserDetail` | `SCR-11` |
| `PUT` | `/users/{id}/roles/{role}` | `Admin` | Cấp một role | `200` `UserRoles` | `SCR-11` |
| `DELETE` | `/users/{id}/roles/{role}` | `Admin` | Thu hồi một role | `200` `UserRoles` | `SCR-11` |
| `POST` | `/users/{id}/deactivate` | `Admin` | Vô hiệu hoá tài khoản | `200` `UserActivation` | `SCR-11` |
| `POST` | `/users/{id}/activate` | `Admin` | Kích hoạt lại | `200` `UserActivation` | `SCR-11` |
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
| `entityId` | `string` | | Cần đi kèm `entityType`. Khoá kép nối bằng `\|`, ví dụ `17\|2` |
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

## TypeScript

```ts
import type { AccountRole, Assignments } from './auth';

export interface UserReference { id: number; email: string; fullName: string; }

export interface UserListItem {
  id: number; email: string; fullName: string; roles: AccountRole[]; isActive: boolean;
  lastLoginAt: string | null; studentCode: string | null; lecturerCode: string | null; gitHubUsername: string | null;
}

export interface UserRole { name: AccountRole; assignedAt: string; managedBy: 'Import' | 'Admin'; }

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

export type UsrErrorCode =
  | 'ROLE_NOT_GRANTABLE' | 'PROGRAM_MANAGER_REQUIRES_LECTURER' | 'ADMIN_NOT_ALLOWED_FOR_STUDENT'
  | 'LAST_ACTIVE_ADMIN' | 'GITHUB_USERNAME_TAKEN' | 'GITHUB_USERNAME_NOT_SET'
  | 'PRIVACY_NOTICE_PENDING_EXISTS' | 'PRIVACY_NOTICE_ALREADY_EFFECTIVE' | 'NOTICE_VERSION_MISMATCH';
```

---

## Lịch sử phiên bản

| Phiên bản | Ngày | Thay đổi | Frontend cần làm |
| --- | --- | --- | --- |
| 1.0.0 | 2026-10-25 | Tách từ `triassess-api-v1.0.md` bản 1.5 (§4.1). Hợp đồng **không đổi**. **Sửa cho khớp code:** ví dụ của các endpoint danh sách trước đây còn ghi `{ items, page, … }` trong `data` — thực tế `data` là mảng và phần đếm ở `meta.pagination` (từ bản 1.5); `assignments` **không còn** luôn rỗng — `teams`, `supervisedTeams` đã có dữ liệu thật; ghi rõ `action` của audit log có thể là `Logout`, `RoundTransitioned`, `TermRoundsCloned` dù bộ lọc không nhận ba giá trị này. Endpoint dự kiến của `FR-USR-02`, `06` chuyển sang `planned-endpoints.md` | Nếu đã viết theo ví dụ cũ: đọc danh sách từ `data` (mảng) và `meta.pagination` |
