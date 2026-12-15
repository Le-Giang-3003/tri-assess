# AUTH — Xác thực

| | |
| --- | --- |
| Phiên bản | **1.2.0** · 2026-12-15 |
| Trạng thái | ✅ Đã hiện thực — 10/10 endpoint |
| FR | `FR-AUTH-01`…`06` |
| Quy ước chung | [README.md](README.md) — envelope, lỗi dùng chung, kiểu dữ liệu |

**Google là đường đăng nhập chính**; email + mật khẩu chỉ là dự phòng. Mọi endpoint của module này **không
bị** màn chặn `PRIVACY_NOTICE_REQUIRED`.

## Tóm tắt

| Method | Path | Quyền | Việc | Response |
| --- | --- | --- | --- | --- |
| `GET` | `/auth/password-policy` | `public` | Ngưỡng mật khẩu đang hiệu lực | `200` `PasswordPolicy` |
| `GET` | `/auth/google/start` | `public` | Lấy URL đăng nhập Google | `200` `GoogleStart` |
| `POST` | `/auth/google/callback` | `public` | Đổi `code` của Google lấy phiên | `200` `AuthSession` |
| `POST` | `/auth/refresh` | `public` | Xin access token mới | `200` `AuthSession` |
| `POST` | `/auth/logout` | `any +self` | Đăng xuất | `204` |
| `GET` | `/auth/me` | `any` | Ai đang đăng nhập, role, phân công | `200` `Me` |
| `POST` | `/auth/login` | `public` | Đăng nhập bằng mật khẩu dự phòng | `200` `AuthSession` |
| `POST` | `/auth/password` | `any +self` | Đặt / đổi mật khẩu dự phòng | `204` |
| `POST` | `/auth/password/forgot` | `public` | Xin link đặt lại mật khẩu | `202` `{ message }` |
| `POST` | `/auth/password/reset` | `public` | Đặt lại mật khẩu bằng token | `204` |

---

## Object dùng chung

### `AuthSession`

| Field | Kiểu | Null | Ý nghĩa |
| --- | --- | --- | --- |
| `accessToken` | `string` | | Gửi ở header `Authorization: Bearer …` |
| `tokenType` | `string` | | Luôn `"Bearer"` |
| `expiresIn` | `int` | | Số **giây** còn hiệu lực — luôn `900` (15 phút) |
| `accessTokenExpiresAt` | `datetime` | | Nên refresh **trước mốc này 60 giây** |
| `refreshToken` | `string` | | Dùng cho `/auth/refresh`. **Mỗi lần refresh nhận token mới — phải thay token cũ** |
| `refreshTokenExpiresAt` | `datetime` | | 7 ngày kể từ lúc phát |
| `user` | `UserSummary` | | |
| `privacyNotice` | `PrivacyNoticeState` | | |

### `UserSummary`

| Field | Kiểu | Null | Ý nghĩa |
| --- | --- | --- | --- |
| `id` | `int` | | |
| `email` | `string` | | |
| `fullName` | `string` | | |
| `roles` | `string[]` | | Tập con của `Admin`, `ProgramManager`, `Lecturer`, `Student`. Một người có thể giữ nhiều role |
| `isFirstSignIn` | `bool` | | `true` ở lần đăng nhập Google đầu tiên → có thể dẫn sinh viên đi khai GitHub username. Ở `/auth/refresh` luôn `false` |

### `PrivacyNoticeState`

| Field | Kiểu | Null | Ý nghĩa |
| --- | --- | --- | --- |
| `currentVersion` | `int` | | Phiên bản thông báo xử lý dữ liệu đang hiệu lực |
| `acknowledgedVersion` | `int` | ✔ | Phiên bản gần nhất người dùng đã xác nhận; `null` = chưa bao giờ |
| `acknowledgementRequired` | `bool` | | **`true` → chuyển ngay tới màn chặn `SCR-02`**; mọi API khác sẽ trả `403 PRIVACY_NOTICE_REQUIRED`. Dùng field này, đừng tự so hai số phiên bản |
| `researchConsent` | `bool` | | Đã đồng ý cho dùng dữ liệu nghiên cứu chưa. Không ảnh hưởng màn chặn; dùng để điền sẵn ô chọn ở `SCR-02`, `SCR-04` |
| `upcoming` | object | ✔ | Phiên bản **sắp hiệu lực**: `{ version: int, effectiveAt: datetime, acknowledged: bool }`. `acknowledged = false` → **nhắc** (không chặn) người dùng xác nhận trước `effectiveAt` |

### `Assignments`

Phân công hiện tại của một người. Dùng ở `GET /auth/me` và ở module USR.

| Field | Kiểu | Ý nghĩa |
| --- | --- | --- |
| `teams[]` | array | Nhóm mà người này **là sinh viên thành viên**: `{ teamId, projectCode, termId, isLeader }` |
| `supervisedTeams[]` | array | Nhóm mà người này **là GVHD**: `{ teamId, projectCode, termId, isPrimary }` |
| `councilMemberships[]` | array | Hội đồng mà người này tham gia — xem dưới. Lấy từ `CouncilMembers` (module SCH) |

`councilMemberships[]`:

| Field | Kiểu | Null | Ý nghĩa |
| --- | --- | --- | --- |
| `councilId`, `roundId` | `int` | | |
| `roundName` | `string` | | Ví dụ `"Review 1"` |
| `milestoneType` | `enum` | | `ScopeReview` · `DesignReview` · `EligibilityCommittee` · `DefenseCommittee` · `SecondDefense` |
| `outcomeMode` | `enum` | | `None` · `ClaimCeiling` · `ScoreMatrix` — quyết định `SCR-42` có tab Scores hay không |
| `councilRole` | `enum` | | `Chair` · `Reviewer` · `Secretary` |
| `sessions[]` | array | | `{ sessionId, teamId, projectCode, status, judgmentLockedAt }` — `status`: `Scheduled` · `InProgress` · `Completed` · `Cancelled`; `judgmentLockedAt = null` → **ẩn tab Industry** |

---

## `GET /auth/password-policy`

**Quyền** `public` · `NFR-06` · `SCR-03`, `SCR-04`

Ngưỡng mật khẩu đang hiệu lực (`Auth:PasswordMinLength`). Frontend dùng để kiểm trước và hiện gợi ý, **không
tự giữ một con số**: đổi cấu hình ở server thì form tự theo. Luật còn lại — có cả chữ và số — là cố định.

**Response `200`** — `PasswordPolicy`

| Field | Kiểu | Ý nghĩa |
| --- | --- | --- |
| `minLength` | `int` | Số ký tự tối thiểu của mật khẩu |

Không có lỗi riêng. Chưa lấy được (đang tải, mất mạng) thì bỏ kiểm độ dài ở client — server vẫn kiểm và trả
`400 VALIDATION_FAILED` kèm `errors.newPassword`.

---

## `GET /auth/google/start`

**Quyền** `public` · `FR-AUTH-01` · `SCR-01`

**Query**

| Tham số | Kiểu | Bắt buộc | Ràng buộc |
| --- | --- | --- | --- |
| `redirectUri` | `string` | ✔ | URL tuyệt đối của route callback phía frontend, phải **trùng chính xác** một URL server cho phép. Ví dụ `https://app.triassess.local/auth/callback` |

**Response `200`** — `GoogleStart`

| Field | Kiểu | Ý nghĩa |
| --- | --- | --- |
| `authorizationUrl` | `string` | Chuyển hướng **cả trang** tới đây (không mở iframe) |
| `state` | `string` | **Lưu vào `sessionStorage`** để gửi lại ở bước callback |
| `expiresAt` | `datetime` | `state` hết hạn sau 10 phút |

**Lỗi riêng**

| HTTP | `code` | Khi nào | Frontend nên làm gì |
| --- | --- | --- | --- |
| 400 | `REDIRECT_URI_NOT_ALLOWED` | `redirectUri` không nằm trong danh sách cho phép | Lỗi cấu hình — báo dev |

---

## `POST /auth/google/callback`

**Quyền** `public` · `FR-AUTH-01`, `02`

**Body**

| Field | Kiểu | Bắt buộc | Ràng buộc |
| --- | --- | --- | --- |
| `code` | `string` | ✔ | Lấy từ query string của trang callback |
| `state` | `string` | ✔ | Giá trị đã lưu ở bước `start`. **Trước khi gửi, so với `state` trên query string** |
| `redirectUri` | `string` | ✔ | **Trùng** `redirectUri` đã gửi ở bước `start` |

```json
{ "code": "4/0AY0e-g7…", "state": "9f2b7c1e4a8d", "redirectUri": "https://app.triassess.local/auth/callback" }
```

**Response `200`** — `AuthSession`

```json
{
  "accessToken": "eyJhbGciOiJIUzI1NiIs…",
  "tokenType": "Bearer",
  "expiresIn": 900,
  "accessTokenExpiresAt": "2026-10-19T03:15:00Z",
  "refreshToken": "8f4c2a9e-1b7d-4e3f-9a21-c5d8e0f6b4a3",
  "refreshTokenExpiresAt": "2026-10-26T03:00:00Z",
  "user": { "id": 17, "email": "gianglse184279@fpt.edu.vn", "fullName": "Lê Giang", "roles": ["Student"], "isFirstSignIn": true },
  "privacyNotice": { "currentVersion": 2, "acknowledgedVersion": null, "acknowledgementRequired": true, "researchConsent": false, "upcoming": null }
}
```

**Lỗi riêng**

| HTTP | `code` | Khi nào | Frontend nên làm gì |
| --- | --- | --- | --- |
| 400 | `INVALID_STATE` | `state` sai, đã dùng, hoặc quá 10 phút | Về `SCR-01`, bắt đầu lại |
| 400 | `GOOGLE_EXCHANGE_FAILED` | Google từ chối `code`, hoặc email Google chưa xác minh | Về `SCR-01`, bắt đầu lại |
| 403 | `ACCOUNT_NOT_PROVISIONED` | Đăng nhập Google được nhưng **chưa được cấp quyền trong hệ thống** (chưa import, hoặc không thuộc tên miền cho phép) | Hiện *"Tài khoản chưa được cấp quyền"* + hướng dẫn liên hệ Program Manager |
| 403 | `ACCOUNT_INACTIVE` | Tài khoản đã bị vô hiệu hoá | Hiện *"Tài khoản đã bị vô hiệu hoá"* |
| 503 | `DEPENDENCY_UNAVAILABLE` | Không kết nối được tới Google, **hoặc Google từ chối chính server** (`invalid_client` — `Google:ClientSecret` sai). Thử lại không có ích cho tới khi quản trị viên sửa cấu hình | Hiện `detail` của response, **không** mời thử lại ngay |

---

## `POST /auth/refresh`

**Quyền** `public` (refresh token là bằng chứng) · `FR-AUTH-02`

**Body**

| Field | Kiểu | Bắt buộc | Ràng buộc |
| --- | --- | --- | --- |
| `refreshToken` | `string` | ✔ | Token **mới nhất** đang giữ |

**Response `200`** — `AuthSession` (giống callback; `user.isFirstSignIn` luôn `false`).

**Refresh token xoay vòng:** token cũ bị thu hồi ngay khi trả về token mới. Gửi lại token cũ bị coi là
token bị đánh cắp → **mọi phiên của người dùng bị thu hồi**. Vì vậy:

- Luôn **thay** `refreshToken` đang giữ bằng giá trị mới.
- **Không gọi `/auth/refresh` song song.** Dùng một hàng đợi: request đầu gặp `401 TOKEN_EXPIRED` thì gọi
  refresh, các request khác chờ kết quả rồi thử lại.

**Lỗi riêng**

| HTTP | `code` | Khi nào | Frontend nên làm gì |
| --- | --- | --- | --- |
| 401 | `REFRESH_TOKEN_INVALID` | Token không tồn tại, hết hạn, hoặc đã bị thu hồi | Xoá phiên, về `SCR-01` |
| 401 | `REFRESH_TOKEN_REUSED` | Token đã bị xoay vòng nhưng vẫn được gửi lại | Xoá phiên, về `SCR-01`, báo *"Phiên đã bị thu hồi vì lý do an toàn"* |

---

## `POST /auth/logout`

**Quyền** `any +self` · `FR-AUTH-06` — vẫn gọi được khi tài khoản vừa bị vô hiệu hoá.

**Query**

| Tham số | Kiểu | Bắt buộc | Ý nghĩa |
| --- | --- | --- | --- |
| `allSessions` | `bool` | | Mặc định `false`. `true` = đăng xuất khỏi **mọi thiết bị** |

**Body** *(tuỳ chọn)*

| Field | Kiểu | Bắt buộc | Ý nghĩa |
| --- | --- | --- | --- |
| `refreshToken` | `string` | | Có thì thu hồi đúng token đó; không có thì thu hồi phiên đang gọi |

**Response `204`.** Luôn thành công, gọi lại nhiều lần cũng được. Access token vẫn sống tới khi hết hạn
(≤ 15 phút) — frontend phải **tự xoá token khỏi bộ nhớ**.

---

## `GET /auth/me`

**Quyền** `any` · `FR-AUTH-01` — gọi ngay sau khi đăng nhập để dựng menu và routing.

**Response `200`** — `Me`

| Field | Kiểu | Null | Ý nghĩa |
| --- | --- | --- | --- |
| `user` | object | | `{ id, email, fullName, isActive, lastLoginAt (✔ null), hasPassword, googleLinked }` |
| `roles` | `string[]` | | Như `UserSummary.roles` |
| `student` | object | ✔ | `{ studentCode, gitHubUsername (✔), major (✔), cohort (✔) }`; `null` nếu không phải sinh viên |
| `lecturer` | object | ✔ | `{ lecturerCode, department (✔) }`; `null` nếu không phải giảng viên |
| `assignments` | `Assignments` | | |
| `privacyNotice` | `PrivacyNoticeState` | | |

```json
{
  "user": { "id": 3, "email": "phuonglhk@fpt.edu.vn", "fullName": "Lâm Hữu Khánh Phương", "isActive": true, "lastLoginAt": "2026-10-18T23:40:02Z", "hasPassword": true, "googleLinked": true },
  "roles": ["Lecturer", "ProgramManager"],
  "student": null,
  "lecturer": { "lecturerCode": "LEC0042", "department": "SE" },
  "assignments": {
    "teams": [],
    "supervisedTeams": [ { "teamId": 4, "projectCode": "FA26SE121", "termId": 2, "isPrimary": true } ],
    "councilMemberships": []
  },
  "privacyNotice": { "currentVersion": 2, "acknowledgedVersion": 2, "acknowledgementRequired": false, "researchConsent": true, "upcoming": null }
}
```

**Frontend dùng field nào cho việc gì**

| Field | Dùng để |
| --- | --- |
| `roles` | Dựng menu theo khu vực |
| `assignments.supervisedTeams` | Hiện khu vực GVHD — **không** suy từ role `Lecturer` |
| `assignments.teams[].isLeader` | Mở các thao tác ghi của nhóm |
| `privacyNotice.acknowledgementRequired` | Chuyển tới `SCR-02` |
| `user.hasPassword` | `SCR-04` hiện "Đặt mật khẩu" hay "Đổi mật khẩu" |
| `student.gitHubUsername = null` | Nhắc sinh viên khai GitHub username |

---

## `POST /auth/login`

**Quyền** `public` · `FR-AUTH-04` *(Should)*

**Body**

| Field | Kiểu | Bắt buộc | Ràng buộc |
| --- | --- | --- | --- |
| `email` | `string` | ✔ | Định dạng email |
| `password` | `string` | ✔ | Không rỗng |

**Response `200`** — `AuthSession`.

**Lỗi riêng**

| HTTP | `code` | Khi nào | Frontend nên làm gì |
| --- | --- | --- | --- |
| 401 | `INVALID_CREDENTIALS` | Sai email **hoặc** mật khẩu **hoặc** tài khoản chưa đặt mật khẩu **hoặc** bị vô hiệu hoá — cố ý không phân biệt | Hiện đúng *"Email hoặc mật khẩu không đúng"*, **không** tự đoán thêm |
| 423 | `ACCOUNT_LOCKED` | Sai 5 lần liên tiếp; kèm **`lockoutEndAt`** (`datetime`) | Đếm ngược và khoá nút đăng nhập tới `lockoutEndAt` |
| 429 | `RATE_LIMITED` | Quá 30 lần/phút từ một IP | Chờ `Retry-After` |

---

## `POST /auth/password`

**Quyền** `any +self` · `FR-AUTH-03` *(Should)* · `SCR-04`

**Body**

| Field | Kiểu | Bắt buộc | Ràng buộc |
| --- | --- | --- | --- |
| `currentPassword` | `string` | Khi `me.user.hasPassword = true` | Lần đặt đầu tiên thì bỏ field này |
| `newPassword` | `string` | ✔ | ≥ 10 ký tự, có **cả chữ và số**, khác `currentPassword` |

**Response `204`.** Các phiên **khác** của người dùng bị đăng xuất; phiên hiện tại giữ nguyên.

**Lỗi riêng**

| HTTP | `code` | Khi nào | Frontend nên làm gì |
| --- | --- | --- | --- |
| 400 | `CURRENT_PASSWORD_REQUIRED` | Đã có mật khẩu mà không gửi `currentPassword` | Hiện ô mật khẩu hiện tại |
| 401 | `INVALID_CREDENTIALS` | `currentPassword` sai | Báo lỗi dưới ô mật khẩu hiện tại — **đừng** xoá phiên |

`newPassword` không đạt chính sách → `400 VALIDATION_FAILED` với `errors.newPassword`, ví dụ
`["Mật khẩu phải có ít nhất 10 ký tự.", "Mật khẩu phải có cả chữ và số."]`.

---

## `POST /auth/password/forgot`

**Quyền** `public` · `FR-AUTH-05` *(Should)*

**Body**

| Field | Kiểu | Bắt buộc | Ràng buộc |
| --- | --- | --- | --- |
| `email` | `string` | ✔ | Định dạng email |

**Response `202`** — `{ "message": "Nếu email tồn tại và đã có mật khẩu, một liên kết đặt lại đã được gửi." }`

Luôn `202` dù email có tồn tại hay không. Hiện đúng `message`, **không** phân biệt trường hợp. Link trong
email có hiệu lực 30 phút, dùng một lần.

**Lỗi riêng:** `429 RATE_LIMITED` — quá 20 lần/giờ từ một IP.

---

## `POST /auth/password/reset`

**Quyền** `public` · `FR-AUTH-05` *(Should)*

**Body**

| Field | Kiểu | Bắt buộc | Ràng buộc |
| --- | --- | --- | --- |
| `token` | `string` | ✔ | Lấy từ query string của link trong email |
| `newPassword` | `string` | ✔ | Như `POST /auth/password` |

**Response `204`.** Mọi phiên của người dùng bị đăng xuất → đưa về `SCR-01` để đăng nhập lại.

**Lỗi riêng**

| HTTP | `code` | Khi nào | Frontend nên làm gì |
| --- | --- | --- | --- |
| 400 | `RESET_TOKEN_INVALID` | Token sai, hết hạn, hoặc đã dùng — cố ý không phân biệt | Báo link không còn hiệu lực, cho xin link mới |

---

## Checklist frontend cho luồng đăng nhập

1. `SCR-01` gọi `GET /auth/google/start`, lưu `state` vào `sessionStorage`, rồi `window.location.assign(authorizationUrl)`.
2. Route `/auth/callback` đọc `code`, `state` trên query, **so `state` với giá trị đã lưu**, rồi `POST /auth/google/callback`.
3. Lưu `AuthSession`; đặt timer refresh trước `accessTokenExpiresAt` 60 giây.
4. Một hàng đợi duy nhất cho refresh — không gọi song song.
5. `privacyNotice.acknowledgementRequired = true` → chuyển `SCR-02`, chặn mọi route khác.
6. Gọi `GET /auth/me` để dựng menu từ `roles` **và** `assignments`.
7. Interceptor: `401 TOKEN_EXPIRED` → refresh rồi thử lại một lần; `401` khác → xoá phiên, về `SCR-01`.
8. Interceptor: `403 PRIVACY_NOTICE_REQUIRED` → `SCR-02`; các mã `403` khác → thông điệp riêng cho từng mã.

---

## TypeScript

```ts
export interface PasswordPolicy { minLength: number }

export type AccountRole = 'Admin' | 'ProgramManager' | 'Lecturer' | 'Student';
export type MilestoneType = 'ScopeReview' | 'DesignReview' | 'EligibilityCommittee' | 'DefenseCommittee' | 'SecondDefense';
export type OutcomeMode = 'None' | 'ClaimCeiling' | 'ScoreMatrix';
export type CouncilRole = 'Chair' | 'Reviewer' | 'Secretary';
export type SessionStatus = 'Scheduled' | 'InProgress' | 'Completed' | 'Cancelled';

export interface PrivacyNoticeState {
  currentVersion: number;
  acknowledgedVersion: number | null;
  acknowledgementRequired: boolean;
  researchConsent: boolean;
  upcoming: { version: number; effectiveAt: string; acknowledged: boolean } | null;
}

export interface UserSummary { id: number; email: string; fullName: string; roles: AccountRole[]; isFirstSignIn: boolean; }

export interface AuthSession {
  accessToken: string;
  tokenType: 'Bearer';
  expiresIn: number;
  accessTokenExpiresAt: string;
  refreshToken: string;
  refreshTokenExpiresAt: string;
  user: UserSummary;
  privacyNotice: PrivacyNoticeState;
}

export interface GoogleStart { authorizationUrl: string; state: string; expiresAt: string; }

export interface Assignments {
  teams: Array<{ teamId: number; projectCode: string; termId: number; isLeader: boolean }>;
  supervisedTeams: Array<{ teamId: number; projectCode: string; termId: number; isPrimary: boolean }>;
  councilMemberships: Array<{
    councilId: number; roundId: number; roundName: string;
    milestoneType: MilestoneType; outcomeMode: OutcomeMode; councilRole: CouncilRole;
    sessions: Array<{ sessionId: number; teamId: number; projectCode: string; status: SessionStatus; judgmentLockedAt: string | null }>;
  }>;
}

export interface Me {
  user: { id: number; email: string; fullName: string; isActive: boolean; lastLoginAt: string | null; hasPassword: boolean; googleLinked: boolean };
  roles: AccountRole[];
  student: { studentCode: string; gitHubUsername: string | null; major: string | null; cohort: string | null } | null;
  lecturer: { lecturerCode: string; department: string | null } | null;
  assignments: Assignments;
  privacyNotice: PrivacyNoticeState;
}

export type AuthErrorCode =
  | 'REDIRECT_URI_NOT_ALLOWED' | 'INVALID_STATE' | 'GOOGLE_EXCHANGE_FAILED' | 'ACCOUNT_NOT_PROVISIONED'
  | 'REFRESH_TOKEN_INVALID' | 'REFRESH_TOKEN_REUSED' | 'INVALID_CREDENTIALS' | 'ACCOUNT_LOCKED'
  | 'CURRENT_PASSWORD_REQUIRED' | 'RESET_TOKEN_INVALID';
```

---

## Lịch sử phiên bản

| Phiên bản | Ngày | Thay đổi | Frontend cần làm |
| --- | --- | --- | --- |
| 1.2.0 | 2026-12-15 | Thêm `GET /auth/password-policy` (public): trả `minLength` của mật khẩu để frontend không viết cứng ngưỡng (NFR-21). Các endpoint khác **không đổi** | Nên làm — thay `min(10)` viết cứng bằng `usePasswordPolicy()`; chưa làm thì form vẫn chạy vì server kiểm lại |
| 1.1.0 | 2026-11-03 | `POST /auth/google/callback`: thêm 503 `DEPENDENCY_UNAVAILABLE` vào bảng lỗi riêng. Google trả `invalid_client` (cấu hình server sai) trước đây ra 400 `GOOGLE_EXCHANGE_FAILED` mời người dùng thử lại, nay ra 503. Sửa mô tả `councilMemberships` — đã có dữ liệu thật từ SCH | Không bắt buộc — `ProblemNotice` đã hiện `detail` của 503 |
| 1.0.0 | 2026-10-25 | Tách từ `triassess-api-v1.0.md` bản 1.5 (§3). Hợp đồng **không đổi**. Bỏ phần hiện thực phía backend; `Assignments` chuyển về đây làm object dùng chung; ghi rõ `councilMemberships` hiện luôn rỗng | Không |
