# TriAssess — API Document

| | |
| --- | --- |
| Mã đề tài | FA26SE121 |
| Tài liệu | API Document |
| Phiên bản | 1.3 · 2026-10-21 |
| API version | `v1` |
| Nguồn yêu cầu | `triassess-srs-v1.0.md` **bản 1.1** (98 function) · NFR v2.2 · Business Rules v2.2 · Database Design **v3.8** (`triassess-database-design-v3.8.md`) |
| Stack | .NET 8 / ASP.NET Core · EF Core 8 · SQL Server · SignalR |
| Mức chi tiết | **AUTH — module đang hiện thực: đầy đủ input và output.** Mỗi endpoint có bảng request (field · kiểu · bắt buộc · ràng buộc), bảng response (field · kiểu · nullable · ý nghĩa), ví dụ JSON, danh sách mã lỗi, và TypeScript interface ở §3.12<br>**11 module còn lại: mức signature** — method, path, phân quyền, FR nguồn, ràng buộc riêng |

> **Vì sao chỉ AUTH được viết đầy đủ.** AUTH là module đang code. Mười một module còn lại còn vướng **các việc chưa chốt với GVHD** (SRS §5.3.1–5.3.2), nên viết schema đầy đủ bây giờ là viết thứ sẽ phải sửa. Mức signature vẫn đủ để frontend dựng routing và sitemap. Mỗi module sẽ được chi tiết hoá **ngay trước khi vào hiện thực**.

> **Quy ước đọc.** `{...}` trong path là tham số. Mọi thời gian là **UTC**, ISO 8601 có hậu tố `Z`. Mọi `id` là **số nguyên dương**.

---

## 1. Quy ước chung

### 1.1 Base URL và versioning

```
https://{host}/api/v1
```

| Môi trường | Base URL |
| --- | --- |
| Local | `https://localhost:7001/api/v1` |
| Staging | *(đặt khi deploy)* |

**Versioning** (`NFR-18`): phiên bản nằm trong path. Thay đổi **phá vỡ tương thích** phải tăng lên `v2`; thêm field tuỳ chọn hoặc thêm endpoint **không** tăng phiên bản. Mô tả OpenAPI tại `/swagger/v1/swagger.json`.

### 1.2 Header

| Header | Khi nào | Giá trị |
| --- | --- | --- |
| `Authorization` | Mọi endpoint trừ nhóm `public` | `Bearer {accessToken}` |
| `Content-Type` | Request có body | `application/json; charset=utf-8`, hoặc `multipart/form-data` khi upload |
| `Accept-Language` | Tuỳ chọn | `vi` *(mặc định)* hoặc `en` — chỉ ảnh hưởng `title` và `detail` của lỗi |
| `If-Match` | PUT/PATCH trên tài nguyên có `rowVersion` | Giá trị `rowVersion` đọc được lần gần nhất |
| `Idempotency-Key` | POST tạo tài nguyên hoặc chạy job | GUID do client sinh; gửi lại cùng key trả lại kết quả cũ |
| `X-Request-Id` | Tuỳ chọn | Để đối chiếu log; không gửi thì server tự sinh và trả về |

### 1.3 Kiểu dữ liệu

| Kiểu trong tài liệu | JSON | Quy ước | Ví dụ |
| --- | --- | --- | --- |
| `int` | number | Số nguyên; id luôn ≥ 1 | `42` |
| `string` | string | UTF-8 | `"Lê Giang"` |
| `bool` | boolean | | `true` |
| `decimal` | number | 4 chữ số thập phân | `8.5` |
| `datetime` | string | ISO 8601 **UTC**, luôn có `Z`; tên field kết thúc bằng `At` | `"2026-10-19T03:00:00Z"` |
| `date` | string | `yyyy-MM-dd`, chỉ cho mốc kỳ học | `"2026-09-08"` |
| `enum` | string | **PascalCase**, không phải số | `"Sealed"` |
| `rowVersion` | string | base64 | `"AAAAAAAAB9E="` |
| `sha256` | string | 64 ký tự hex thường | `"e3b0c442..."` |

**Hiển thị giờ.** API luôn trả UTC; frontend đổi sang **UTC+7** khi hiển thị. `LockAt` là 00:00 **UTC+7** của ngày review (`BR-18`), nên giá trị UTC trả về là `17:00Z` của ngày hôm trước — **đúng**, không phải lỗi.

**Field `null` vs vắng mặt.** Response **luôn trả đủ field** đã khai; field không có giá trị trả `null`, không bị bỏ khỏi JSON. Frontend không cần kiểm `undefined`.

### 1.4 Envelope lỗi

Mọi lỗi dùng **RFC 9457 Problem Details**, mở rộng `code`, `source`, `traceId` và `errors`.

| Field | Kiểu | Nullable | Ý nghĩa |
| --- | --- | --- | --- |
| `type` | `string` | — | URI định danh loại lỗi |
| `title` | `string` | — | Tiêu đề cho người đọc; đổi theo `Accept-Language` |
| `status` | `int` | — | Trùng HTTP status |
| `code` | `string` | — | **Hợp đồng cho frontend** — bắt theo field này |
| `source` | `enum` | — | **Lỗi phát sinh ở tầng nào**: `Validation` · `Authentication` · `Authorization` · `BusinessRule` · `NotFound` · `Conflict` · `RateLimit` · `ExternalService` · `Unexpected` |
| `detail` | `string` | ✔ | Giải thích cho người đọc |
| `instance` | `string` | — | Path đã gọi |
| `traceId` | `string` | — | Để tra log |
| `errors` | `object` | ✔ | Chỉ có ở `VALIDATION_FAILED`: `{ "fieldName": ["thông điệp"] }` |

```json
{
  "type": "https://triassess.app/errors/account-not-provisioned",
  "title": "Tài khoản chưa được cấp quyền",
  "status": 403,
  "code": "ACCOUNT_NOT_PROVISIONED",
  "source": "Authorization",
  "detail": "Email này không có trong danh sách đã import của kỳ nào.",
  "instance": "/api/v1/auth/google/callback",
  "traceId": "00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-01",
  "errors": null
}
```

Ví dụ lỗi validate:

```json
{
  "type": "https://triassess.app/errors/validation-failed",
  "title": "Dữ liệu không hợp lệ",
  "status": 400,
  "code": "VALIDATION_FAILED",
  "source": "Validation",
  "detail": null,
  "instance": "/api/v1/auth/password",
  "traceId": "00-…",
  "errors": {
    "newPassword": [
      "Mật khẩu phải có ít nhất 10 ký tự.",
      "Mật khẩu phải có cả chữ và số."
    ]
  }
}
```

**Frontend bắt theo `code`, không bắt theo `title`.**

### 1.5 Mã lỗi dùng chung

| HTTP | `code` | Khi nào |
| --- | --- | --- |
| 400 | `VALIDATION_FAILED` | Body hoặc query sai hình dạng; kèm `errors` |
| 400 | `BUSINESS_RULE_VIOLATED` | Vi phạm một `BR-xx`; `detail` nêu mã quy tắc |
| 401 | `UNAUTHENTICATED` | Thiếu hoặc sai access token |
| 401 | `TOKEN_EXPIRED` | Access token hết hạn — gọi `/auth/refresh` rồi thử lại |
| 403 | `FORBIDDEN_ROLE` | Thiếu **account role** (lớp 1 của `NFR-05`) |
| 403 | `FORBIDDEN_ASSIGNMENT` | Đúng role nhưng **không được phân công** cho nhóm / mốc / vai này (lớp 2) |
| 403 | `FORBIDDEN_BEFORE_JUDGMENT_LOCK` | Đúng role và phân công, nhưng lượt **chưa khoá đánh giá** (lớp 3, `BR-31`) |
| 403 | `PRIVACY_NOTICE_REQUIRED` | Chưa xác nhận phiên bản thông báo xử lý dữ liệu hiện hành (`BR-38`) |
| 403 | `ACCOUNT_INACTIVE` | Tài khoản `IsActive = 0` (`BR-20`) |
| 404 | `NOT_FOUND` | Tài nguyên không tồn tại **hoặc** người gọi không được phép biết nó tồn tại |
| 409 | `CONFLICT` | `If-Match` / `rowVersion` lệch, hoặc hai request cùng ghi một bản ghi tại một thời điểm — tải lại rồi thử lại |
| 409 | `STATE_CONFLICT` | Trạng thái hiện tại không cho phép thao tác; `detail` nêu trạng thái |
| 413 | `PAYLOAD_TOO_LARGE` | File > 50 MB (`NFR-07`) |
| 415 | `UNSUPPORTED_MEDIA_TYPE` | Loại file không cho phép, hoặc **chữ ký file** không khớp phần mở rộng |
| 422 | `UNPROCESSABLE` | Hợp lệ về hình dạng nhưng không xử lý được |
| 423 | `LOCKED` | Đã niêm phong hoặc mốc đã `Closed` — chỉ đọc |
| 429 | `RATE_LIMITED` | Quá nhiều yêu cầu; kèm header `Retry-After` |
| 500 | `INTERNAL_ERROR` | Lỗi không lường trước; dùng `traceId` tra log |
| 503 | `DEPENDENCY_UNAVAILABLE` | GitHub, SonarQube hoặc LLM không khả dụng. **Không bao giờ dùng cho đường niêm phong hay ra quyết định** (`NFR-10`) |

**Ba mã 403 khác nhau là có chủ ý** — chúng tương ứng đúng **ba lớp phân quyền** của `NFR-05` + `BR-31`. Frontend hiển thị ba thông điệp khác nhau; test tích hợp phải phủ cả ba.

### 1.6 Phân trang, sắp xếp, lọc

Query dùng chung cho mọi endpoint danh sách:

| Tham số | Kiểu | Mặc định | Ràng buộc |
| --- | --- | --- | --- |
| `page` | `int` | `1` | ≥ 1 |
| `pageSize` | `int` | `20` | 1–200 |
| `sort` | `string` | tuỳ endpoint | `field` hoặc `-field` (giảm dần); nhiều field cách nhau bằng dấu phẩy |
| `q` | `string` | — | Tìm toàn văn trong các field mà endpoint khai |

Envelope response:

| Field | Kiểu | Ý nghĩa |
| --- | --- | --- |
| `items` | `array` | Trang hiện tại |
| `page` | `int` | 1-based |
| `pageSize` | `int` | |
| `totalItems` | `int` | Tổng sau khi lọc **và sau khi áp phân quyền** |
| `totalPages` | `int` | |

Danh sách **không bao giờ trả dữ liệu ngoài phạm vi của người gọi**. Lọc áp **tại chỗ sinh dữ liệu**; trả về rồi ẩn ở client là **defect** (`NFR-05`, `BR-31`).

### 1.7 Id đoán được — và vì sao điều đó không sao

Khoá chính là `int IDENTITY`, nên id **tuần tự và đoán được**. Không id nào là bí mật. Rào chắn **duy nhất** là `NFR-05`.

Hệ quả khi code: **không được** dùng "id khó đoán" làm lý do bỏ assignment guard. Khi người gọi không được phép biết một tài nguyên tồn tại, trả **`404 NOT_FOUND`** chứ không phải `403`.

### 1.8 Tranh chấp đồng thời

| Cơ chế | Dùng ở đâu |
| --- | --- |
| `If-Match` + `rowVersion` | Sửa dòng biên bản (`FR-OBS-11`), sửa quan sát, sửa quyết định còn `Draft` |
| `Idempotency-Key` | POST chạy import, xếp lịch, kích hoạt AI, xuất báo cáo |
| Khoá dòng `Submissions` (`UPDLOCK`) | Upload, Finalize, huỷ Finalize và job niêm phong — **cả ba đường đi** (`BR-17`, `BR-18`) |

### 1.9 Audit

Mọi request **ghi dữ liệu** được ghi vào `AuditLogs` bởi EF Core interceptor (`NFR-13`). Request đọc **không** ghi, trừ hai ngoại lệ ghi `Action = Export`: báo cáo phân quyền (`FR-USR-06`) và bộ dữ liệu nghiên cứu (`FR-RPT-05`).

Riêng AUTH ghi thêm `Action = Login` cho mỗi lần đăng nhập thành công, và `Action = Update` khi `FailedLoginCount` hoặc `LockoutEndAt` đổi.

### 1.10 Hiệu năng

`NFR-01`: p95 ≤ **1 s** đọc, ≤ **2 s** ghi, ở **100 người dùng đồng thời**, đo bằng k6 trên staging. Endpoint chạy lâu hơn **phải bất đồng bộ** — trả `202 Accepted` kèm id của job, client poll trạng thái.

**Mọi endpoint AUTH là đồng bộ** và nằm trong ngưỡng ghi ≤ 2 s.

---

## 2. Mô hình phân quyền trên HTTP

### 2.1 Ba lớp, ba mã lỗi

```
Request
   │
   ├─► [1] Access token hợp lệ?             ─ không ─►  401 UNAUTHENTICATED / TOKEN_EXPIRED
   │
   ├─► [2a] Tài khoản còn hoạt động?        ─ không ─►  403 ACCOUNT_INACTIVE
   │       (kiểm ở MỖI request, không chờ access token hết hạn; miễn trừ: /auth/logout)
   │
   ├─► [2b] Đã xác nhận privacy notice?     ─ không ─►  403 PRIVACY_NOTICE_REQUIRED
   │       (miễn trừ: /auth/* và /privacy-notice/*)
   │
   ├─► [3] Đủ account role?                 ─ không ─►  403 FORBIDDEN_ROLE
   │       Roles, UserRoles
   │
   ├─► [4] Đúng phân công cho nhóm/mốc/vai? ─ không ─►  403 FORBIDDEN_ASSIGNMENT
   │       TeamSupervisors | CouncilMembers | TeamMembers
   │
   ├─► [5] (chỉ endpoint Industry)
   │       JudgmentLockedAt != null?         ─ không ─►  403 FORBIDDEN_BEFORE_JUDGMENT_LOCK
   │
   └─► Handler
```

Lớp 4 **không có bảng tổng hợp sẵn** — guard phải tự nối `TeamSupervisors`, `CouncilMembers` và `TeamMembers`. Gom vào **một service duy nhất** (`IAssignmentGuard`), vì `BR-02` và `BR-12` cũng cần chính bộ dữ liệu đó.

### 2.2 Hình dạng một lần kiểm quyền

```csharp
// Lớp 3 — account role
[Authorize(Roles = "Lecturer")]
[HttpPost("sessions/{sessionId:int}/judgments")]
public async Task<IActionResult> RecordJudgment(int sessionId, ..., CancellationToken ct)
{
    // Lớp 4 — phân công: người này có phải thành viên hội đồng của lượt này?
    await _assignmentGuard.EnsureCouncilMemberOfSessionAsync(UserId, sessionId, ct);
    ...
}

// Endpoint Industry — thêm lớp 5
[Authorize(Roles = "Lecturer")]
[HttpGet("sessions/{sessionId:int}/ai-findings")]
public async Task<IActionResult> GetAiFindings(int sessionId, CancellationToken ct)
{
    await _assignmentGuard.EnsureCouncilMemberOfSessionAsync(UserId, sessionId, ct);
    await _assignmentGuard.EnsureJudgmentLockedAsync(sessionId, ct);   // BR-31
    ...
}
```

**Lỗi phổ biến nhất**: có lớp 3, quên lớp 4. `NFR-05` yêu cầu test **cả trường hợp được phép lẫn bị từ chối** cho từng role và từng phân công.

### 2.3 Ký hiệu phân quyền trong tài liệu này

```
Auth: {role} + {assignment} [+ judgment-locked]
```

| Ký hiệu | Nghĩa |
| --- | --- |
| `public` | Không cần access token |
| `any` | Bất kỳ người dùng đã đăng nhập (và đã xác nhận privacy notice) |
| `Admin` · `ProgramManager` · `Lecturer` · `Student` | Account role |
| `+supervisor(team)` | Phải là GVHD của nhóm trong path |
| `+council(session)` | Phải là thành viên hội đồng của lượt trong path |
| `+chair(session)` | Phải là `Chair` của lượt — hoặc bất kỳ thành viên ở mốc không có vai `Chair` |
| `+leader(team)` | Phải là Student Leader của nhóm (`BR-05`) |
| `+member(team)` | Phải là thành viên của nhóm |
| `+self` | Chỉ tác động lên chính người gọi |
| `+judgment-locked` | Lớp 5: `JudgmentLockedAt` của lượt phải khác null (`BR-31`) |

---

## 3. AUTH — Xác thực *(module đang hiện thực)*

Sáu function `FR-AUTH-01`…`06`, **9 endpoint**. **Google OAuth (OIDC) là đường đăng nhập chính** (`BR-15`); mật khẩu chỉ là dự phòng, độ ưu tiên `Should`.

### 3.0 Luồng đăng nhập Google

```
Frontend                      Backend                        Google
   │                             │                              │
   │ GET /auth/google/start      │                              │
   ├────────────────────────────►│                              │
   │◄────────────────────────────┤ { authorizationUrl, state }  │
   │                             │                              │
   │ redirect người dùng tới authorizationUrl                   │
   ├───────────────────────────────────────────────────────────►│
   │◄───────── redirect về {FE}/auth/callback?code=…&state=… ───┤
   │                             │                              │
   │ POST /auth/google/callback  │                              │
   │ { code, state, redirectUri }│                              │
   ├────────────────────────────►│ đổi code lấy id_token ───────►│
   │                             │◄──────── id_token, sub ──────┤
   │                             │ ① xác thực id_token
   │                             │ ② tra Users theo GoogleSubjectId,
   │                             │    lần đầu theo Email rồi LƯU sub
   │                             │ ③ BR-20: chưa import → 403
   │                             │          IsActive = 0 → 403
   │                             │ ④ phát access + refresh token
   │◄────────────────────────────┤ AuthSession
   │                             │
   │ GET /auth/me  ──────────────► roles + assignments + privacy notice
```

**Client secret của Google không bao giờ ra frontend** — việc đổi `code` lấy token do backend làm (`NFR-08`).

**Khớp theo `GoogleSubjectId`, không theo email** (`FR-AUTH-01`). Lần đầu tra theo `Email` rồi lưu `sub` của Google vào `Users.GoogleSubjectId`; mọi lần sau khớp theo `sub`. Lý do: email Workspace **có thể bị đổi hoặc gán lại cho người khác**, còn `sub` là bất biến. Khớp theo email thì một email được cấp lại sẽ thừa hưởng tài khoản cũ.

---

### 3.1 Object dùng chung

Ba object dưới đây xuất hiện trong nhiều response. Mô tả một lần, các mục sau chỉ dẫn chiếu.

#### `AuthSession`

| Field | Kiểu | Nullable | Ý nghĩa |
| --- | --- | --- | --- |
| `accessToken` | `string` | — | JWT. Gửi ở header `Authorization: Bearer {accessToken}` |
| `tokenType` | `string` | — | Luôn là `"Bearer"` |
| `expiresIn` | `int` | — | Số **giây** còn hiệu lực của `accessToken`. Luôn **900** = 15 phút (`FR-AUTH-02`) |
| `accessTokenExpiresAt` | `datetime` | — | Thời điểm `accessToken` hết hạn. Frontend nên refresh **trước mốc này 60 s** |
| `refreshToken` | `string` | — | Chuỗi đối chiếu, **không phải JWT**. Lưu nơi an toàn nhất mà frontend có |
| `refreshTokenExpiresAt` | `datetime` | — | **7 ngày** kể từ lúc phát (`FR-AUTH-02`) |
| `user` | `UserSummary` | — | Xem dưới |
| `privacyNotice` | `PrivacyNoticeState` | — | Xem dưới |

#### `UserSummary`

| Field | Kiểu | Nullable | Ý nghĩa |
| --- | --- | --- | --- |
| `id` | `int` | — | |
| `email` | `string` | — | |
| `fullName` | `string` | — | |
| `roles` | `string[]` | — | Tập con của `["Admin","ProgramManager","Lecturer","Student"]`. **Một người giữ nhiều role là bình thường** (`BR-01`) |
| `isFirstSignIn` | `bool` | — | `true` ở lần `GoogleSubjectId` vừa được lưu. Frontend có thể dẫn sinh viên tới bước khai GitHub username. Ở `/auth/refresh` luôn `false` |

#### `PrivacyNoticeState`

| Field | Kiểu | Nullable | Ý nghĩa |
| --- | --- | --- | --- |
| `currentVersion` | `string` | — | Phiên bản thông báo hiện hành, ví dụ `"1.2"` |
| `acknowledgedVersion` | `string` | ✔ | Phiên bản người gọi đã xác nhận; `null` nếu chưa bao giờ |
| `acknowledgementRequired` | `bool` | — | `true` khi `acknowledgedVersion != currentVersion`. **`true` thì frontend phải đưa người dùng tới màn chặn `SCR-02`** — mọi endpoint khác sẽ trả `403 PRIVACY_NOTICE_REQUIRED` (`BR-38`) |
| `researchConsent` | `bool` | — | **`[SRS 1.1]`** Đồng ý cho dữ liệu dùng trong nghiên cứu, theo bản xác nhận **gần nhất**; `false` nếu chưa xác nhận bao giờ. **Không** ảnh hưởng màn chặn. Frontend dùng để điền sẵn ô chọn ở `SCR-02` và `SCR-04` (`FR-USR-05`) |

---

### 3.2 `GET /auth/google/start`

Trả về URL authorize của Google và `state` chống CSRF.

**`Auth: public`** · FR: `FR-AUTH-01` · Pri: **Must**

#### Request — query

| Tham số | Kiểu | Bắt buộc | Ràng buộc |
| --- | --- | --- | --- |
| `redirectUri` | `string` | ✔ | URL tuyệt đối; phải khớp **chính xác** một giá trị trong danh sách cho phép ở cấu hình server. Đây là route callback của frontend, ví dụ `https://app.triassess.local/auth/callback` |

```
GET /api/v1/auth/google/start?redirectUri=https%3A%2F%2Fapp.triassess.local%2Fauth%2Fcallback
```

#### Response `200 OK`

| Field | Kiểu | Nullable | Ý nghĩa |
| --- | --- | --- | --- |
| `authorizationUrl` | `string` | — | URL đầy đủ của Google. Frontend **chuyển hướng cả trang** tới đây, không mở trong iframe |
| `state` | `string` | — | Chuỗi ngẫu nhiên. Frontend **lưu lại** (sessionStorage) để gửi kèm ở bước callback |
| `expiresAt` | `datetime` | — | `state` hết hiệu lực sau **10 phút** |

```json
{
  "authorizationUrl": "https://accounts.google.com/o/oauth2/v2/auth?client_id=…&response_type=code&scope=openid%20email%20profile&redirect_uri=https%3A%2F%2Fapp.triassess.local%2Fauth%2Fcallback&state=9f2b7c1e4a8d&code_challenge=…&code_challenge_method=S256",
  "state": "9f2b7c1e4a8d",
  "expiresAt": "2026-10-19T03:10:00Z"
}
```

`state` và `code_verifier` được server lưu tạm 10 phút và đối chiếu ở bước callback. Frontend **chỉ giữ `state`**; `code_verifier` không bao giờ ra client.

#### Lỗi

| HTTP | `code` | Khi nào |
| --- | --- | --- |
| 400 | `VALIDATION_FAILED` | Thiếu `redirectUri`, hoặc không phải URL tuyệt đối |
| 400 | `REDIRECT_URI_NOT_ALLOWED` | `redirectUri` không có trong danh sách cho phép |

---

### 3.3 `POST /auth/google/callback`

Đổi `code` lấy token, kiểm tài khoản, phát phiên.

**`Auth: public`** · FR: `FR-AUTH-01`, `FR-AUTH-02` · BR: `BR-15`, `BR-20` · Pri: **Must**

#### Request — body

| Field | Kiểu | Bắt buộc | Ràng buộc |
| --- | --- | --- | --- |
| `code` | `string` | ✔ | Authorization code Google trả về ở query string của trang callback |
| `state` | `string` | ✔ | Đúng giá trị nhận ở `/auth/google/start`. Dùng **một lần** |
| `redirectUri` | `string` | ✔ | **Phải trùng** `redirectUri` đã gửi ở `/auth/google/start` — Google yêu cầu khớp |

```json
{
  "code": "4/0AY0e-g7…",
  "state": "9f2b7c1e4a8d",
  "redirectUri": "https://app.triassess.local/auth/callback"
}
```

#### Response `200 OK` — `AuthSession`

```json
{
  "accessToken": "eyJhbGciOiJIUzI1NiIs…",
  "tokenType": "Bearer",
  "expiresIn": 900,
  "accessTokenExpiresAt": "2026-10-19T03:15:00Z",
  "refreshToken": "8f4c2a9e-1b7d-4e3f-9a21-c5d8e0f6b4a3",
  "refreshTokenExpiresAt": "2026-10-26T03:00:00Z",
  "user": {
    "id": 17,
    "email": "gianglse184279@fpt.edu.vn",
    "fullName": "Lê Giang",
    "roles": ["Student"],
    "isFirstSignIn": true
  },
  "privacyNotice": {
    "currentVersion": "1.2",
    "acknowledgedVersion": null,
    "acknowledgementRequired": true,
    "researchConsent": false
  }
}
```

Ví dụ một giảng viên kiêm Program Manager, đã xác nhận notice:

```json
{
  "accessToken": "eyJhbGciOiJIUzI1NiIs…",
  "tokenType": "Bearer",
  "expiresIn": 900,
  "accessTokenExpiresAt": "2026-10-19T03:15:00Z",
  "refreshToken": "c1d4e7a0-2b5c-48f1-9e63-7a0b3c6d9e12",
  "refreshTokenExpiresAt": "2026-10-26T03:00:00Z",
  "user": {
    "id": 3,
    "email": "phuonglhk@fpt.edu.vn",
    "fullName": "Lâm Hữu Khánh Phương",
    "roles": ["Lecturer", "ProgramManager"],
    "isFirstSignIn": false
  },
  "privacyNotice": {
    "currentVersion": "1.2",
    "acknowledgedVersion": "1.2",
    "acknowledgementRequired": false,
    "researchConsent": true
  }
}
```

#### Lỗi

| HTTP | `code` | Khi nào | Frontend nên làm gì |
| --- | --- | --- | --- |
| 400 | `VALIDATION_FAILED` | Thiếu field | Hiện lỗi chung, cho bấm đăng nhập lại |
| 400 | `INVALID_STATE` | `state` không tồn tại, đã dùng, hoặc đã quá 10 phút | Quay về `SCR-01`, bắt đầu lại từ `/auth/google/start` |
| 400 | `GOOGLE_EXCHANGE_FAILED` | Google từ chối `code`, `id_token` không xác thực được, hoặc Google báo email **chưa được xác minh** (`email_verified = false`) | Như trên |
| 403 | `ACCOUNT_NOT_PROVISIONED` | Email xác thực thành công nhưng **không có trong hệ thống** → *"Tài khoản chưa được cấp quyền"* (`BR-20`). Cũng trả mã này khi email khớp một tài khoản **đã gắn với `GoogleSubjectId` khác** — email đã bị cấp lại cho người khác, người mới không được thừa hưởng tài khoản cũ. Và khi cấu hình `Google:AllowedHostedDomain` có giá trị mà tài khoản Google **không thuộc tên miền đó** (claim `hd`) | Hiện đúng thông điệp này kèm hướng dẫn liên hệ Program Manager |
| 403 | `ACCOUNT_INACTIVE` | Tài khoản tồn tại nhưng `IsActive = 0` (`BR-20`) | Hiện *"Tài khoản đã bị vô hiệu hoá"* |

**`ACCOUNT_NOT_PROVISIONED` được phép nói thẳng.** Google đã xác thực người này nên họ biết rõ email của chính mình — nói "chưa được cấp quyền" không rò rỉ gì. Điều này **khác** đường mật khẩu ở §3.5, nơi thông báo phải mơ hồ.

---

### 3.4 `POST /auth/refresh`

Xoay vòng refresh token và phát access token mới.

**`Auth: public`** — refresh token chính là bằng chứng · FR: `FR-AUTH-02` · Pri: **Must**

#### Request — body

| Field | Kiểu | Bắt buộc | Ràng buộc |
| --- | --- | --- | --- |
| `refreshToken` | `string` | ✔ | Refresh token còn hiệu lực và **chưa bị xoay vòng** |

```json
{ "refreshToken": "8f4c2a9e-1b7d-4e3f-9a21-c5d8e0f6b4a3" }
```

#### Response `200 OK` — `AuthSession`

Hình dạng **giống hoàn toàn** §3.3; `user.isFirstSignIn` luôn `false`.

**Refresh token cũ bị thu hồi ngay, token mới được phát** (rotation). Frontend **phải thay thế** `refreshToken` đang giữ bằng giá trị mới — gửi lại token cũ sẽ bị coi là token bị đánh cắp.

#### Lỗi

| HTTP | `code` | Khi nào | Frontend nên làm gì |
| --- | --- | --- | --- |
| 400 | `VALIDATION_FAILED` | Thiếu `refreshToken` | |
| 401 | `REFRESH_TOKEN_INVALID` | Không tồn tại, đã hết hạn, hoặc đã bị thu hồi | Xoá phiên cục bộ, về `SCR-01` |
| 401 | `REFRESH_TOKEN_REUSED` | **Token đã bị xoay vòng nhưng được dùng lại** | Xoá phiên cục bộ, về `SCR-01`, hiện cảnh báo phiên đã bị thu hồi vì lý do an toàn |
| 403 | `ACCOUNT_INACTIVE` | Tài khoản bị vô hiệu hoá sau khi phát token | Xoá phiên, hiện *"Tài khoản đã bị vô hiệu hoá"* |

**Phát hiện dùng lại token là yêu cầu bắt buộc của `FR-AUTH-02`.** Mỗi `RefreshTokens` có `ReplacedByTokenId`; nếu một token đã có `ReplacedByTokenId` mà vẫn được gửi lên, đó là dấu hiệu token bị đánh cắp → **thu hồi toàn bộ chuỗi** của người dùng đó, không chỉ token đó.

**Token lưu dạng hash.** `RefreshTokens.TokenHash` là **SHA-256** của token; chuỗi thô **không bao giờ** được lưu (`NFR-06`).

**Gợi ý hiện thực ở frontend.** Dùng một hàng đợi cho request `401 TOKEN_EXPIRED`: request đầu tiên gọi `/auth/refresh`, các request khác chờ kết quả rồi thử lại. Gọi `/auth/refresh` song song nhiều lần sẽ làm lần thứ hai nhận `REFRESH_TOKEN_REUSED` và **thu hồi cả chuỗi** — người dùng bị đẩy ra ngoài.

---

### 3.5 `POST /auth/login`

Đăng nhập bằng email và mật khẩu dự phòng.

**`Auth: public`** · FR: `FR-AUTH-04` · NFR: `NFR-06` · Pri: **Should**

#### Request — body

| Field | Kiểu | Bắt buộc | Ràng buộc |
| --- | --- | --- | --- |
| `email` | `string` | ✔ | Định dạng email |
| `password` | `string` | ✔ | Không rỗng |

```json
{ "email": "phuonglhk@fpt.edu.vn", "password": "……" }
```

#### Response `200 OK` — `AuthSession`

Hình dạng **giống** §3.3. Đăng nhập thành công **đặt lại `FailedLoginCount` về 0**.

#### Lỗi

| HTTP | `code` | `title` | Khi nào | Field phụ |
| --- | --- | --- | --- | --- |
| 400 | `VALIDATION_FAILED` | | `email` sai định dạng, `password` rỗng | `errors` |
| 401 | `INVALID_CREDENTIALS` | *"Email hoặc mật khẩu không đúng"* | Email không tồn tại · tài khoản chưa đặt mật khẩu · mật khẩu sai · tài khoản `IsActive = 0` | — |
| 423 | `ACCOUNT_LOCKED` | *"Tài khoản tạm thời bị khoá"* | Đã sai 5 lần | `lockoutEndAt` |
| 429 | `RATE_LIMITED` | | Vượt **30 lần / phút / IP** (`Auth:LoginRequestsPerMinutePerIp`) | header `Retry-After` |

**Một mã lỗi duy nhất cho bốn nguyên nhân khác nhau là có chủ ý.** `FR-AUTH-04` yêu cầu *"thông báo lỗi không tiết lộ email có tồn tại hay không"*. Đây là khác biệt duy nhất so với đường Google, và frontend **không được** tự diễn giải thêm.

Response của `423` có thêm field:

```json
{
  "type": "https://triassess.app/errors/account-locked",
  "title": "Tài khoản tạm thời bị khoá",
  "status": 423,
  "code": "ACCOUNT_LOCKED",
  "source": "Authorization",
  "detail": "Thử lại sau 15 phút.",
  "instance": "/api/v1/auth/login",
  "traceId": "00-…",
  "errors": null,
  "lockoutEndAt": "2026-10-19T03:15:00Z"
}
```

| Field phụ | Kiểu | Ý nghĩa |
| --- | --- | --- |
| `lockoutEndAt` | `datetime` | Thời điểm hết khoá. Frontend đếm ngược và vô hiệu hoá nút đăng nhập tới mốc này |

**Chống dò mật khẩu** (`NFR-06`): `Users.FailedLoginCount` tăng mỗi lần sai; đạt **5** thì đặt `LockoutEndAt = now + 15 phút` và trả `423`. Thời gian xử lý được giữ **gần như bằng nhau** cho mọi nhánh lỗi: khi email không tồn tại, vẫn chạy một phép verify hash giả để không rò rỉ qua độ trễ.

**Đếm đúng cả khi gửi song song.** `FailedLoginCount` và `LockoutEndAt` là **concurrency token**: hai lần sai đồng thời không ghi đè mất nhau — bên thua đọc lại rồi đếm tiếp. Nếu không, kẻ dò chỉ cần gửi song song là bộ đếm không bao giờ tới 5. Hết số lần thử lại vẫn trả `401 INVALID_CREDENTIALS`, **không** trả `409`: email không tồn tại không bao giờ xung đột, nên `409` sẽ lộ email có thật. Đăng nhập đúng mà xung đột với một lần sai song song thì **đăng nhập thắng**.

---

### 3.6 `POST /auth/password`

Đặt hoặc đổi mật khẩu dự phòng, **sau khi đã đăng nhập**.

**`Auth: any +self`** · FR: `FR-AUTH-03` · NFR: `NFR-06` · Pri: **Should**

#### Request — body

| Field | Kiểu | Bắt buộc | Ràng buộc |
| --- | --- | --- | --- |
| `currentPassword` | `string` | Chỉ khi tài khoản **đã có** mật khẩu (`user.hasPassword = true`) | Mật khẩu hiện tại. Lần đặt đầu tiên **bỏ hẳn field này** hoặc gửi `null` |
| `newPassword` | `string` | ✔ | ≥ **10 ký tự**, có **cả chữ và số** (`NFR-06`); khác `currentPassword` |

```json
{ "currentPassword": "……", "newPassword": "……" }
```

Lần đặt đầu tiên:

```json
{ "newPassword": "……" }
```

#### Response `204 No Content`

Không có body.

**Đổi mật khẩu thu hồi các phiên khác** (`FR-AUTH-03`): mọi `RefreshTokens` của người dùng **trừ** token của phiên đang gọi đều được đặt `RevokedAt`. Phiên hiện tại giữ nguyên để người dùng không bị đẩy ra ngay sau khi đổi.

#### Lỗi

| HTTP | `code` | Khi nào | Field phụ |
| --- | --- | --- | --- |
| 400 | `VALIDATION_FAILED` | `newPassword` không đạt chính sách, hoặc trùng `currentPassword` | `errors.newPassword` |
| 400 | `CURRENT_PASSWORD_REQUIRED` | Tài khoản đã có mật khẩu nhưng không gửi `currentPassword` | — |
| 401 | `UNAUTHENTICATED` / `TOKEN_EXPIRED` | Chưa đăng nhập | — |
| 403 | `ACCOUNT_INACTIVE` | Tài khoản bị vô hiệu hoá sau khi phát access token | — |
| 401 | `INVALID_CREDENTIALS` | `currentPassword` sai | — |

Thông điệp validate đầy đủ mà frontend sẽ nhận:

```json
{
  "errors": {
    "newPassword": [
      "Mật khẩu phải có ít nhất 10 ký tự.",
      "Mật khẩu phải có cả chữ và số."
    ]
  }
}
```

**Hash bằng `PasswordHasher<TUser>` của ASP.NET Core** (`NFR-06`) — không tự cài thuật toán hash. Hướng dẫn 1.1 §6.2 có câu hỏi mẫu nguyên văn *"Mật khẩu người dùng được lưu như thế nào?"*, nên đây là chỗ hội đồng sẽ hỏi.

---

### 3.7 `POST /auth/password/forgot`

Yêu cầu link đặt lại mật khẩu.

**`Auth: public`** · FR: `FR-AUTH-05` · Pri: **Should**

#### Request — body

| Field | Kiểu | Bắt buộc | Ràng buộc |
| --- | --- | --- | --- |
| `email` | `string` | ✔ | Định dạng email |

```json
{ "email": "phuonglhk@fpt.edu.vn" }
```

#### Response `202 Accepted`

| Field | Kiểu | Nullable | Ý nghĩa |
| --- | --- | --- | --- |
| `message` | `string` | — | Thông điệp **trung tính**, luôn giống nhau |

```json
{ "message": "Nếu email tồn tại và đã có mật khẩu, một liên kết đặt lại đã được gửi." }
```

**`202` được trả luôn luôn**, bất kể email có tồn tại, có mật khẩu, hay có đang hoạt động — cùng lý do chống dò email như §3.5. Frontend hiển thị đúng `message` này, **không** phân biệt trường hợp.

Email chỉ **thực sự được gửi** khi tài khoản tồn tại, đang hoạt động, **đã có mật khẩu** (`FR-AUTH-05`), và chưa vượt **5 lần / giờ / email**. `PasswordResetTokens` lưu **SHA-256** của token, `ExpiresAt = now + 30 phút`, dùng **một lần**.

**Hạn mức theo email không sinh `429`** — vượt thì im lặng không gửi, vẫn trả `202`. Bộ đếm theo email chỉ tồn tại cho tài khoản có thật, nên `429` theo email sẽ cho biết email đó tồn tại.

#### Lỗi

| HTTP | `code` | Khi nào | Field phụ |
| --- | --- | --- | --- |
| 400 | `VALIDATION_FAILED` | `email` sai định dạng | `errors.email` |
| 429 | `RATE_LIMITED` | Vượt **20 lần / giờ / IP** (`Auth:PasswordResetRequestsPerHourPerIp`) — áp như nhau cho mọi email nên không rò rỉ gì | header `Retry-After` |

---

### 3.8 `POST /auth/password/reset`

Đặt lại mật khẩu bằng token trong email.

**`Auth: public`** · FR: `FR-AUTH-05` · Pri: **Should**

#### Request — body

| Field | Kiểu | Bắt buộc | Ràng buộc |
| --- | --- | --- | --- |
| `token` | `string` | ✔ | Token lấy từ query string của link trong email |
| `newPassword` | `string` | ✔ | ≥ **10 ký tự**, có **cả chữ và số** (`NFR-06`) |

```json
{ "token": "yA7kQ2…", "newPassword": "……" }
```

#### Response `204 No Content`

Không có body. Đồng thời:

- Đặt `PasswordResetTokens.UsedAt` — token **không dùng lại được**
- **Thu hồi mọi refresh token** của người dùng đó. Khác với §3.6: ở đây không có phiên nào đáng tin để giữ lại

Frontend sau khi nhận `204` đưa người dùng về `SCR-01` để đăng nhập lại.

#### Lỗi

| HTTP | `code` | Khi nào | Field phụ |
| --- | --- | --- | --- |
| 400 | `VALIDATION_FAILED` | `newPassword` không đạt chính sách | `errors.newPassword` |
| 400 | `RESET_TOKEN_INVALID` | Token không tồn tại, đã quá **30 phút**, hoặc **đã dùng** (`UsedAt != null`) | — |

Ba nguyên nhân của `RESET_TOKEN_INVALID` dùng **một mã duy nhất**: nói rõ "token đã dùng" cho biết token đó từng tồn tại.

---

### 3.9 `POST /auth/logout`

**`Auth: any +self`** · FR: `FR-AUTH-06` · Pri: **Must**

#### Request

Query:

| Tham số | Kiểu | Bắt buộc | Mặc định | Ý nghĩa |
| --- | --- | --- | --- | --- |
| `allSessions` | `bool` | — | `false` | `true` thu hồi **mọi** refresh token của người dùng — dùng cho nút "đăng xuất khỏi mọi thiết bị" |

Body:

| Field | Kiểu | Bắt buộc | Ràng buộc |
| --- | --- | --- | --- |
| `refreshToken` | `string` | — | Có thì thu hồi đúng token đó; không có thì thu hồi token của phiên đang gọi |

```json
{ "refreshToken": "8f4c2a9e-1b7d-4e3f-9a21-c5d8e0f6b4a3" }
```

#### Response `204 No Content`

Không có body. **Idempotent** — luôn thành công, kể cả khi token đã bị thu hồi trước đó, và kể cả khi tài khoản vừa bị vô hiệu hoá (endpoint duy nhất được miễn kiểm `ACCOUNT_INACTIVE`).

#### Lỗi

| HTTP | `code` | Khi nào |
| --- | --- | --- |
| 401 | `UNAUTHENTICATED` / `TOKEN_EXPIRED` | Access token không hợp lệ |

Access token **không bị vô hiệu hoá ngay** sau logout — nó là JWT tự chứa và hết hạn sau tối đa 15 phút. Frontend phải **xoá token khỏi bộ nhớ** của mình; đây là lý do `expiresIn` để 15 phút chứ không dài hơn.

---

### 3.10 `GET /auth/me`

Trả về principal hiện tại: role, **phân công**, và trạng thái privacy notice. Frontend gọi ngay sau khi đăng nhập để dựng menu và routing.

**`Auth: any`** — **miễn trừ** khỏi chặn của `BR-38` · FR: `FR-AUTH-01` *(phần phiên)* · Pri: **Must**

#### Request

Không có tham số.

#### Response `200 OK`

| Field | Kiểu | Nullable | Ý nghĩa |
| --- | --- | --- | --- |
| `user` | `object` | — | Xem bảng `user` dưới |
| `roles` | `string[]` | — | Account role |
| `student` | `object` | ✔ | `null` nếu không phải sinh viên |
| `lecturer` | `object` | ✔ | `null` nếu không phải giảng viên |
| `assignments` | `object` | — | Xem bảng `assignments` dưới |
| `privacyNotice` | `PrivacyNoticeState` | — | §3.1 |

**`user`**

| Field | Kiểu | Nullable | Ý nghĩa |
| --- | --- | --- | --- |
| `id` | `int` | — | |
| `email` | `string` | — | |
| `fullName` | `string` | — | |
| `isActive` | `bool` | — | Luôn `true` ở đây — tài khoản không hoạt động không đăng nhập được |
| `lastLoginAt` | `datetime` | ✔ | |
| `hasPassword` | `bool` | — | Quyết định `SCR-04` hiện "Đặt mật khẩu" hay "Đổi mật khẩu", và `currentPassword` ở §3.6 có bắt buộc hay không |
| `googleLinked` | `bool` | — | `GoogleSubjectId != null` |

**`student`** *(null nếu không áp dụng)*

| Field | Kiểu | Nullable | Ý nghĩa |
| --- | --- | --- | --- |
| `studentCode` | `string` | — | Ví dụ `"SE184279"` |
| `gitHubUsername` | `string` | ✔ | `null` nghĩa là **chưa khai** — frontend nhắc khai (`FR-USR-04`) |
| `major` | `string` | ✔ | |
| `cohort` | `string` | ✔ | |

**`lecturer`** *(null nếu không áp dụng)*

| Field | Kiểu | Nullable | Ý nghĩa |
| --- | --- | --- | --- |
| `lecturerCode` | `string` | — | |
| `department` | `string` | ✔ | |

**`assignments`**

| Field | Kiểu | Ý nghĩa |
| --- | --- | --- |
| `teams` | `array` | Nhóm mà người gọi **là sinh viên thành viên** |
| `supervisedTeams` | `array` | Nhóm mà người gọi **là GVHD** |
| `councilMemberships` | `array` | Hội đồng mà người gọi là thành viên |

`assignments.teams[]`

| Field | Kiểu | Nullable | Ý nghĩa |
| --- | --- | --- | --- |
| `teamId` | `int` | — | |
| `projectCode` | `string` | — | Ví dụ `"FA26SE121"` |
| `termId` | `int` | — | |
| `isLeader` | `bool` | — | `true` mở các thao tác ghi của nhóm (`BR-05`) |

`assignments.supervisedTeams[]`

| Field | Kiểu | Nullable | Ý nghĩa |
| --- | --- | --- | --- |
| `teamId` | `int` | — | |
| `projectCode` | `string` | — | |
| `termId` | `int` | — | |
| `isPrimary` | `bool` | — | GVHD chính; tối đa 2 GVHD mỗi nhóm (`BR-13`) |

`assignments.councilMemberships[]`

| Field | Kiểu | Nullable | Ý nghĩa |
| --- | --- | --- | --- |
| `councilId` | `int` | — | |
| `roundId` | `int` | — | |
| `roundName` | `string` | — | Ví dụ `"Review 1"` |
| `milestoneType` | `enum` | — | `ScopeReview` · `DesignReview` · `EligibilityCommittee` · `DefenseCommittee` · `SecondDefense` |
| `outcomeMode` | `enum` | — | `None` · `ClaimCeiling` · `ScoreMatrix` — quyết định `SCR-42` hiện tab nào |
| `councilRole` | `enum` | — | `Chair` · `Reviewer` · `Secretary` |
| `sessions` | `array` | — | Các lượt review của hội đồng này |

`assignments.councilMemberships[].sessions[]`

| Field | Kiểu | Nullable | Ý nghĩa |
| --- | --- | --- | --- |
| `sessionId` | `int` | — | |
| `teamId` | `int` | — | |
| `projectCode` | `string` | — | |
| `status` | `enum` | — | `Scheduled` · `InProgress` · `Completed` · `Cancelled` |
| `judgmentLockedAt` | `datetime` | ✔ | **`null` = chưa khoá đánh giá** → ẩn tab Industry của `SCR-42` (`BR-31`) |

Ví dụ một sinh viên là leader:

```json
{
  "user": {
    "id": 17,
    "email": "gianglse184279@fpt.edu.vn",
    "fullName": "Lê Giang",
    "isActive": true,
    "lastLoginAt": "2026-10-19T02:58:11Z",
    "hasPassword": false,
    "googleLinked": true
  },
  "roles": ["Student"],
  "student": {
    "studentCode": "SE184279",
    "gitHubUsername": "legiang-se184279",
    "major": "SE",
    "cohort": "K18"
  },
  "lecturer": null,
  "assignments": {
    "teams": [
      { "teamId": 4, "projectCode": "FA26SE121", "termId": 2, "isLeader": true }
    ],
    "supervisedTeams": [],
    "councilMemberships": []
  },
  "privacyNotice": {
    "currentVersion": "1.2",
    "acknowledgedVersion": "1.2",
    "acknowledgementRequired": false,
    "researchConsent": true
  }
}
```

Ví dụ một giảng viên **vừa là GVHD nhóm này, vừa là phản biện nhóm khác** — tình huống chính mà `BR-01` tồn tại để mô tả:

```json
{
  "user": {
    "id": 3,
    "email": "phuonglhk@fpt.edu.vn",
    "fullName": "Lâm Hữu Khánh Phương",
    "isActive": true,
    "lastLoginAt": "2026-10-18T23:40:02Z",
    "hasPassword": true,
    "googleLinked": true
  },
  "roles": ["Lecturer", "ProgramManager"],
  "student": null,
  "lecturer": { "lecturerCode": "LEC0042", "department": "SE" },
  "assignments": {
    "teams": [],
    "supervisedTeams": [
      { "teamId": 4, "projectCode": "FA26SE121", "termId": 2, "isPrimary": true }
    ],
    "councilMemberships": [
      {
        "councilId": 11,
        "roundId": 7,
        "roundName": "Review 1",
        "milestoneType": "ScopeReview",
        "outcomeMode": "None",
        "councilRole": "Reviewer",
        "sessions": [
          {
            "sessionId": 58,
            "teamId": 9,
            "projectCode": "FA26SE118",
            "status": "Scheduled",
            "judgmentLockedAt": null
          }
        ]
      }
    ]
  },
  "privacyNotice": {
    "currentVersion": "1.2",
    "acknowledgedVersion": "1.1",
    "acknowledgementRequired": true,
    "researchConsent": false
  }
}
```

#### Lỗi

| HTTP | `code` | Khi nào |
| --- | --- | --- |
| 401 | `UNAUTHENTICATED` / `TOKEN_EXPIRED` | Access token không hợp lệ |
| 403 | `ACCOUNT_INACTIVE` | Tài khoản bị vô hiệu hoá sau khi phát access token |

**`403 PRIVACY_NOTICE_REQUIRED` không áp cho endpoint này** — nếu áp thì người dùng không bao giờ biết mình cần xác nhận gì.

#### Đây là dữ liệu để vẽ giao diện, không phải để phân quyền

Frontend ẩn một nút dựa vào `assignments` là **tiện lợi cho người dùng**; backend vẫn phải kiểm đủ ba lớp ở mọi endpoint. Một client sửa response này **không giành được quyền gì**.

| Field | Frontend dùng để |
| --- | --- |
| `roles` | Dựng menu theo khu vực (`SCR-10`…`SCR-58`) |
| `assignments.supervisedTeams` | Hiện khu vực Supervisor — **không** suy ra từ role `Lecturer` |
| `assignments.councilMemberships[].outcomeMode` | Quyết định `SCR-42` hiện tab Scores (`ScoreMatrix`) hay không |
| `...sessions[].judgmentLockedAt` | Ẩn hoặc hiện tab Industry của `SCR-42` **trước khi** gọi API |
| `privacyNotice.acknowledgementRequired` | Chuyển hướng tới màn chặn `SCR-02` |
| `user.hasPassword` | `SCR-04` hiện "Đặt mật khẩu" hay "Đổi mật khẩu" |
| `student.gitHubUsername = null` | Nhắc sinh viên khai (`FR-USR-04`) |

---

### 3.11 Bảng tra nhanh AUTH

| Method | Path | Auth | Request | Response | FR | Pri |
| --- | --- | --- | --- | --- | --- | --- |
| `GET` | `/auth/google/start` | `public` | query `redirectUri` | `{authorizationUrl, state, expiresAt}` | `FR-AUTH-01` | Must |
| `POST` | `/auth/google/callback` | `public` | `{code, state, redirectUri}` | `AuthSession` | `FR-AUTH-01`, `02` | Must |
| `POST` | `/auth/refresh` | `public` | `{refreshToken}` | `AuthSession` | `FR-AUTH-02` | Must |
| `POST` | `/auth/logout` | `any +self` | `{refreshToken?}` · query `allSessions?` | `204` | `FR-AUTH-06` | Must |
| `GET` | `/auth/me` | `any` | — | principal đầy đủ | `FR-AUTH-01` | Must |
| `POST` | `/auth/login` | `public` | `{email, password}` | `AuthSession` | `FR-AUTH-04` | Should |
| `POST` | `/auth/password` | `any +self` | `{currentPassword?, newPassword}` | `204` | `FR-AUTH-03` | Should |
| `POST` | `/auth/password/forgot` | `public` | `{email}` | `202 {message}` | `FR-AUTH-05` | Should |
| `POST` | `/auth/password/reset` | `public` | `{token, newPassword}` | `204` | `FR-AUTH-05` | Should |

**Năm endpoint `Must` là phạm vi giai đoạn 1.** Bốn endpoint `Should` thuộc đường mật khẩu dự phòng — phiếu đăng ký v1.1 xếp chúng vào *Extensions*.

### 3.12 TypeScript interface

Dán thẳng vào frontend. Phản ánh đúng §3.1 và §3.10, gồm cả `null` ở đúng chỗ.

```ts
export type AccountRole = 'Admin' | 'ProgramManager' | 'Lecturer' | 'Student';
export type CouncilRole = 'Chair' | 'Reviewer' | 'Secretary';
export type MilestoneType =
  | 'ScopeReview' | 'DesignReview' | 'EligibilityCommittee'
  | 'DefenseCommittee' | 'SecondDefense';
export type OutcomeMode = 'None' | 'ClaimCeiling' | 'ScoreMatrix';
export type SessionStatus = 'Scheduled' | 'InProgress' | 'Completed' | 'Cancelled';

export interface PrivacyNoticeState {
  currentVersion: string;
  acknowledgedVersion: string | null;
  acknowledgementRequired: boolean;
  researchConsent: boolean;       // FR-USR-05 [v1.1], không ảnh hưởng màn chặn
}

export interface UserSummary {
  id: number;
  email: string;
  fullName: string;
  roles: AccountRole[];
  isFirstSignIn: boolean;
}

export interface AuthSession {
  accessToken: string;
  tokenType: 'Bearer';
  expiresIn: number;              // giây, luôn 900
  accessTokenExpiresAt: string;   // ISO 8601 UTC
  refreshToken: string;
  refreshTokenExpiresAt: string;
  user: UserSummary;
  privacyNotice: PrivacyNoticeState;
}

export interface GoogleStartResponse {
  authorizationUrl: string;
  state: string;
  expiresAt: string;
}

export interface MeResponse {
  user: {
    id: number;
    email: string;
    fullName: string;
    isActive: boolean;
    lastLoginAt: string | null;
    hasPassword: boolean;
    googleLinked: boolean;
  };
  roles: AccountRole[];
  student: {
    studentCode: string;
    gitHubUsername: string | null;
    major: string | null;
    cohort: string | null;
  } | null;
  lecturer: {
    lecturerCode: string;
    department: string | null;
  } | null;
  assignments: {
    teams: Array<{
      teamId: number; projectCode: string; termId: number; isLeader: boolean;
    }>;
    supervisedTeams: Array<{
      teamId: number; projectCode: string; termId: number; isPrimary: boolean;
    }>;
    councilMemberships: Array<{
      councilId: number;
      roundId: number;
      roundName: string;
      milestoneType: MilestoneType;
      outcomeMode: OutcomeMode;
      councilRole: CouncilRole;
      sessions: Array<{
        sessionId: number;
        teamId: number;
        projectCode: string;
        status: SessionStatus;
        judgmentLockedAt: string | null;   // null = chưa khoá → ẩn tab Industry
      }>;
    }>;
  };
  privacyNotice: PrivacyNoticeState;
}

/** RFC 9457 Problem Details, mở rộng theo §1.4 */
export interface ApiProblem {
  type: string;
  title: string;
  status: number;
  code: string;
  /** Lỗi phát sinh ở tầng nào — xem §1.4 */
  source:
    | 'Validation' | 'Authentication' | 'Authorization' | 'BusinessRule'
    | 'NotFound' | 'Conflict' | 'RateLimit' | 'ExternalService' | 'Unexpected';
  detail: string | null;
  instance: string;
  traceId: string;
  errors: Record<string, string[]> | null;
  lockoutEndAt?: string;   // chỉ có ở ACCOUNT_LOCKED
}

export type AuthErrorCode =
  | 'VALIDATION_FAILED'
  | 'REDIRECT_URI_NOT_ALLOWED'
  | 'INVALID_STATE'
  | 'GOOGLE_EXCHANGE_FAILED'
  | 'ACCOUNT_NOT_PROVISIONED'
  | 'ACCOUNT_INACTIVE'
  | 'REFRESH_TOKEN_INVALID'
  | 'REFRESH_TOKEN_REUSED'
  | 'INVALID_CREDENTIALS'
  | 'ACCOUNT_LOCKED'
  | 'CURRENT_PASSWORD_REQUIRED'
  | 'RESET_TOKEN_INVALID'
  | 'UNAUTHENTICATED'
  | 'TOKEN_EXPIRED'
  | 'RATE_LIMITED';
```

### 3.13 Checklist frontend cho luồng đăng nhập

| # | Việc |
| --- | --- |
| 1 | `SCR-01` gọi `GET /auth/google/start`, lưu `state` vào `sessionStorage`, rồi `window.location.assign(authorizationUrl)` |
| 2 | Route `/auth/callback` đọc `code` và `state` từ query, **so `state` với giá trị đã lưu**, rồi `POST /auth/google/callback` |
| 3 | Lưu `AuthSession`; đặt timer refresh **trước `accessTokenExpiresAt` 60 giây** |
| 4 | Dùng **một hàng đợi** cho refresh — không gọi `/auth/refresh` song song (§3.4) |
| 5 | `privacyNotice.acknowledgementRequired = true` → chuyển hướng `SCR-02`, **chặn mọi route khác** |
| 6 | Gọi `GET /auth/me` để dựng menu; **không** suy quyền từ `roles` một mình, phải xem cả `assignments` |
| 7 | Interceptor: `401 TOKEN_EXPIRED` → refresh rồi thử lại **một lần**; `401` khác → xoá phiên, về `SCR-01` |
| 8 | Interceptor: `403 PRIVACY_NOTICE_REQUIRED` → chuyển hướng `SCR-02` |
| 9 | Hiện ba mã `403` còn lại bằng **ba thông điệp khác nhau** (§1.5) — đây là thứ hội đồng sẽ kiểm |
| 10 | `student.gitHubUsername = null` → nhắc khai ở `SCR-04` |

---

## 4. Mười một module còn lại — mức signature

Mỗi dòng ghi **method, path, phân quyền ba lớp, FR nguồn, độ ưu tiên** và ràng buộc riêng. Đủ để frontend dựng routing, sitemap và lớp gọi API. **Request và response schema đầy đủ sẽ được viết ngay trước khi module đó vào hiện thực**, theo đúng khuôn §3.

**Dấu ⚠** = endpoint còn phụ thuộc một việc chưa chốt với GVHD (SRS §5.3); hình dạng có thể đổi.

### 4.1 USR — Người dùng và hệ thống (6 function)

**Không có endpoint tạo người dùng** — tài khoản chỉ sinh ra từ import (`BR-06`, `BR-20`).

| Method | Path | Auth | FR | Pri | Ghi chú |
| --- | --- | --- | --- | --- | --- |
| `GET` | `/users` | `Admin` | `FR-USR-01` | Must | Lọc `q`, `role`, `isActive`, `termId` |
| `GET` | `/users/{id}` | `Admin` | `FR-USR-01` | Must | Kèm `assignments` và `rowVersion` |
| `PATCH` | `/users/{id}` | `Admin` | `FR-USR-01` | Must | `If-Match`. **Không sửa được email** — email là khoá nghiệp vụ của import |
| `POST` | `/users/{id}/deactivate` | `Admin` | `FR-USR-01` | Must | Đặt `IsActive = 0` + **thu hồi mọi refresh token**; chặn khi là Admin cuối cùng |
| `POST` | `/users/{id}/activate` | `Admin` | `FR-USR-01` | Must | |
| `PUT` | `/users/{id}/roles` | `Admin` | `FR-USR-01` | Must | **Thay thế** cả tập role; `Lecturer` và `Student` không cùng tồn tại trên một tài khoản |
| `GET` | `/audit-logs` | `Admin` | `FR-USR-03` | Must | Lọc `userId`, `entityType`, `entityId`, `action`, `fromAt`, `toAt`. **Append-only** — không có POST/PATCH/DELETE |
| `PUT` | `/me/github-username` | `Student +self` | `FR-USR-04` | Must | **Duy nhất toàn hệ thống** → `409 GITHUB_USERNAME_TAKEN`; `423 LOCKED` sau khi niêm phong |
| `GET` | `/privacy-notice/current` | `any` | `FR-USR-05` | Must | **Miễn trừ** khỏi chặn `BR-38`. Trả `contentMarkdown` + `acknowledgementRequired` + `researchConsent` |
| `POST` | `/privacy-notice/acknowledge` | `any +self` | `FR-USR-05` | Must | **Miễn trừ** khỏi chặn `BR-38`. `400 NOTICE_VERSION_MISMATCH` khi xác nhận phiên bản cũ. **`[SRS 1.1]`** Body thêm `researchConsent: bool` (tuỳ chọn, mặc định `false`) — **không** ảnh hưởng việc mở chặn; xác nhận lại cùng phiên bản **không** đổi lựa chọn đã lưu (dùng `PUT /me/research-consent`). Response thêm `researchConsent`. ✅ Đã hiện thực |
| `PUT` | `/me/research-consent` | `any +self` | `FR-USR-05` `[v1.1]` | Must | ✅ **Đã hiện thực.** Body `{researchConsent: bool}` **bắt buộc**; response `200 {version, researchConsent}`. Cập nhật bản xác nhận của phiên bản **hiện hành**; ghi `AuditLogs`. **Không** miễn trừ màn chặn → `403 PRIVACY_NOTICE_REQUIRED` khi chưa xác nhận; thiếu field → `400 VALIDATION_FAILED` (`errors.researchConsent`) |
| `PUT` | `/privacy-notice` | `Admin` | `FR-USR-05` | Must | Tăng phiên bản → **mọi người dùng phải xác nhận lại**; response kèm `affectedUserCount` |
| `GET` | `/privacy-notice/acknowledgements` | `Admin` | `FR-USR-05` | Must | `acknowledged=false` trả về **những người đang bị chặn** |
| `POST` | `/reports/permission` | `Admin` | **`FR-USR-06`** | Must | **Bất đồng bộ** `202`; `Idempotency-Key`. Kèm **4 loại kiểm tra xung đột** |
| `GET` | `/reports/permission/{id}` | `Admin` | **`FR-USR-06`** | Must | Trạng thái + `summary` + danh sách `conflicts` |
| `GET` | `/reports/permission/{id}/file` | `Admin` | **`FR-USR-06`** | Must | Xlsx 2 sheet (Assignments, Conflicts) hoặc Csv. Ghi `AuditLogs` `Action = Export` |
| `GET` | `/settings` | `Admin` | `FR-USR-02` | Should | |
| `GET` | `/settings/{key}` | `Admin` | `FR-USR-02` | Should | |
| `PUT` | `/settings/{key}` | `Admin` | `FR-USR-02`, `FR-AI-05` | Should | `400 SECRET_NOT_ALLOWED` khi key hoặc value trông như secret (`NFR-08`) |

**Bốn loại xung đột mà `FR-USR-06` phát hiện**: `SupervisorOnOwnCouncil` (`BR-02`, blocking) · `CouncilRoleCountMismatch` (blocking) · `TeamLeaderCardinality` (`BR-05`, blocking) · `InactiveUserWithActiveAssignment` (`BR-20`, warning).

**Endpoint sẽ không bao giờ tồn tại**: `POST /users` (chỉ import) · `DELETE /users/{id}` (không xoá cứng) · `PUT /users/{id}/email` (khoá nghiệp vụ) · ghi vào `/audit-logs` (append-only) · bất kỳ endpoint cho `RefreshTokens` và `PasswordResetTokens` (bảng nội bộ).

### 4.2 ACD — Thiết lập học vụ (9 function)

**`[SRS 1.1]`** Kỳ học và các phần OGA là **cấu hình nghiệp vụ**, nên thuộc `ProgramManager`; `Admin` chỉ vận hành kỹ thuật (phiếu v1.1 §3.2c). Bật/tắt AI của kỳ vẫn ở `Admin` — xem §4.8.

| Method | Path | Auth | FR | Pri | Ghi chú |
| --- | --- | --- | --- | --- | --- |
| `GET` | `/terms` | `any` | `FR-ACD-01` | Must | |
| `POST` | `/terms` | `ProgramManager` | `FR-ACD-01` | Must | `EndDate > StartDate`; `aiEnabled` khởi tạo từ setting `ai.enabled` |
| `PATCH` | `/terms/{id}` | `ProgramManager` | `FR-ACD-01` | Must | Gồm đặt và gia hạn `BaselineDeadline` (SRS §5.3 #7 — đã chốt) |
| `DELETE` | `/terms/{id}` | `ProgramManager` | `FR-ACD-01` | Must | Chỉ khi kỳ **chưa có nhóm** |
| `GET` · `PUT` | `/terms/{id}/oga-components` | `any` đọc · `ProgramManager` ghi | `FR-ACD-07` | Must | **Tổng trọng số = 100**; `423 LOCKED` khi kỳ đã có điểm OGA đầu tiên |
| `POST` | `/terms/{id}/imports/lecturers` | `Admin` \| `ProgramManager` | `FR-ACD-06` | Must | `multipart`; **bất đồng bộ** `202`; idempotent theo khoá nghiệp vụ |
| `POST` | `/terms/{id}/imports/teams` | `ProgramManager` | `FR-ACD-02` | Must | Như trên; **báo lỗi theo dòng**, dòng hợp lệ vẫn import |
| `GET` | `/import-batches/{id}` | `Admin` \| `ProgramManager` | `FR-ACD-02`, `06` | Must | Trạng thái + lỗi theo dòng |
| `GET` · `POST` | `/terms/{id}/teams` | `ProgramManager` | `FR-ACD-03` | Should | Đúng **1** leader; tối đa **2** GVHD (`BR-13`) |
| `PATCH` | `/teams/{id}` | `ProgramManager` | `FR-ACD-03` | Should | Chỉ **trước** khi mốc đầu tiên mở đăng ký |
| `PATCH` | `/teams/{id}/description` | `Student +leader(team)` | `FR-ACD-05` | Could | |
| `GET` · `POST` | `/terms/{id}/rounds` | `any` đọc · `ProgramManager` ghi | `FR-ACD-04` | Must | `milestoneType` nhận **5 giá trị**; khai `outcomeMode`, và `sourceRoundId` cho `SecondDefense` |
| `PATCH` | `/rounds/{id}` | `ProgramManager` | `FR-ACD-04` | Must | Chỉ khi `Draft`/`SlotRegistration`; khung phải `Published` **và cùng `MilestoneType`**; mốc `SecondDefense` **không có** `frameworkId` mà có `sourceRoundId` ⚠ (SRS §5.3 #23) |
| `PUT` | `/rounds/{id}/council-roles` | `ProgramManager` | `FR-ACD-04` | Must | ⚠ Thành phần hội đồng Council 1.2 và Council 2 chưa chốt (SRS §5.3 #1) |
| `GET` · `PUT` | `/rounds/{id}/required-artifact-types` | `any` đọc · `ProgramManager` ghi | `FR-ACD-04` `[v1.1]` | Must | **Tài liệu bắt buộc** của mốc: **thay thế** cả tập tag; chỉ tag đang hoạt động; sửa được khi mốc `Draft`/`SlotRegistration` ⚠ (SRS §5.3 #22) |
| `POST` | `/rounds/{id}/transitions` | `ProgramManager` | `FR-ACD-08` | Must | `{to, reason}`. **Không nhảy cóc**; `409 STATE_CONFLICT` kèm danh sách mục còn thiếu |
| `GET` | `/rounds/{id}/transitions/preflight` | `ProgramManager` | `FR-ACD-08` | Must | Kiểm trước điều kiện chuyển, **không** chuyển |
| `POST` | `/terms/{targetTermId}/rounds/clone` | `ProgramManager` | **`FR-ACD-09`** | Must | `{sourceTermId, frameworkStrategy}`. Kỳ đích **phải chưa có mốc**; mốc mới về `Draft`, cột thời gian `null`; clone cả `council-roles` và `required-artifact-types` |
| `GET` | `/terms/{id}/rounds/clone-preview` | `ProgramManager` | **`FR-ACD-09`** | Must | Xem trước cái gì được clone và cái gì **không** |

### 4.3 REG — Phạm vi và truy vết (10 function)

| Method | Path | Auth | FR | Pri | Ghi chú |
| --- | --- | --- | --- | --- | --- |
| `POST` | `/teams/{id}/registration-versions/v1` | `ProgramManager` \| `Lecturer +supervisor(team)` | `FR-REG-01` | Must | Tạo thẳng ở `Approved`; **không bao giờ sửa được** (`BR-25`) |
| `GET` | `/teams/{id}/registration-versions` | `+member(team)` \| `+supervisor(team)` \| `ProgramManager` | `FR-REG-01`…`05` | Must | |
| `POST` | `/teams/{id}/registration-versions` | `Student +leader(team)` | `FR-REG-02` | Must | Chép tính năng từ bản trước; **chặn khi đã có baseline** |
| `PATCH` | `/registration-versions/{id}` | `Student +leader(team)` | `FR-REG-02` | Must | Chỉ khi `Draft`; mỗi dòng Record of Changes là A/M/D **gắn với một action item** |
| `POST` | `/registration-versions/{id}/submit` | `Student +leader(team)` | `FR-REG-03` | Must | `multipart`; **bắt buộc có file**, lưu SHA-256 (`NFR-12`) |
| `POST` | `/registration-versions/{id}/approve` · `/return` | `Lecturer +supervisor(team)` | `FR-REG-04` | Must | Trả lại **bắt buộc có nhận xét** |
| `POST` | `/registration-versions/{id}/baseline` | `Lecturer +supervisor(team)` | `FR-REG-05` | Must | Chỉ **trước** `BaselineDeadline`; mỗi nhóm **một** baseline |
| `GET` · `POST` · `PATCH` | `/teams/{id}/use-cases` · `/use-cases/{ucId}` | `Student +leader(team)` ghi | `FR-REG-06` | Must | Bỏ (`Dropped`) **chứ không xoá**; sửa tới khi niêm phong |
| `POST` | `/teams/{id}/use-cases/confirm` | `Lecturer +supervisor(team)` | `FR-REG-07` | Must | **Đổi trạng thái sau đó thì xác nhận bị xoá** |
| `GET` · `POST` · `PATCH` · `DELETE` | `/teams/{id}/demo-workflows` · `/demo-workflows/{wfId}` | `Student +leader(team)` | `FR-REG-08` | Must | **4–7 workflow**, ≥ 1 nhánh ngoại lệ, phủ main actor (`BR-26`) |
| `POST` | `/teams/{id}/demo-workflows/freeze` | `SYS`; `+supervisor(team)` \| `+council(session)` | `FR-REG-09` | Must | Tự chạy khi quyết định Review 2 `Published` |
| `GET` | `/teams/{id}/traceability-matrix` · `/export` | `+member(team)` \| `+supervisor(team)` \| `+council(session)` \| `ProgramManager` | `FR-REG-10` | Must | Xlsx |

### 4.4 FWK — Khung đánh giá (7 function)

**`[SRS 1.1]`** Soạn, publish và tạo phiên bản khung là việc của **`ProgramManager`** (phiếu v1.1 §3.2c: *"author, publish and version frameworks; configure score components and matrix"*). `Admin` không còn quyền ở module này.

| Method | Path | Auth | FR | Pri | Ghi chú |
| --- | --- | --- | --- | --- | --- |
| `GET` · `POST` | `/frameworks` | `ProgramManager` | `FR-FWK-01`, `04`, `05` | Must | Lọc `milestoneType`, `status`. `milestoneType` của khung **không** nhận `SecondDefense` |
| `GET` | `/frameworks/{id}` | `ProgramManager`; `+supervisor`, `+council` chỉ đọc | `FR-FWK-01` | Must | |
| `GET` · `POST` · `PATCH` · `DELETE` | `/frameworks/{id}/claims` · `/claims/{claimId}` | `ProgramManager` | `FR-FWK-01` | Must | Chỉ khi `Draft`; mã nhận định **duy nhất trong khung** |
| `PUT` | `/claims/{claimId}/sources` | `ProgramManager` | `FR-FWK-02` | Must | **Nhận định `Individual` không được có nguồn Industry AI** (`BR-22`) ⚠ `CheckKey` (SRS §5.3 #5) |
| `PUT` | `/claims/{claimId}/standard-refs` | `ProgramManager` | `FR-FWK-03` | Should | ⚠ Độ ưu tiên so với sản phẩm bàn giao *standards reference register* (SRS §5.3 #25) |
| `GET` · `PUT` | `/frameworks/{id}/score-components` | `ProgramManager` | `FR-FWK-01` `[v1.1]` | Must | Chỉ khung `DefenseCommittee`; **tổng `weightPercent` = 100** ⚠ (SRS §5.3 #3) |
| `POST` | `/frameworks/{id}/publish` | `ProgramManager` | `FR-FWK-04` | Must | Mọi nhận định có ≥ 1 nguồn; mức trần **chỉ** ở `EligibilityCommittee`. `Published` là **chỉ đọc** (`BR-21`) |
| `GET` | `/frameworks/{id}/publish/preflight` | `ProgramManager` | `FR-FWK-04` | Must | Liệt kê lý do chưa publish được |
| `POST` | `/frameworks/{id}/versions` | `ProgramManager` | `FR-FWK-05` | Must | Sao chép sâu; version + 1; về `Draft` |
| `GET` | `/framework-codes/{code}/history` | `ProgramManager` \| `+supervisor` \| `+council` | **`FR-FWK-07`** | Must | Mọi phiên bản + chuỗi `supersedesFrameworkId` |
| `GET` | `/frameworks/{id}/diff?against={otherId}` | như trên | **`FR-FWK-07`** | Must | Nhận định thêm / bỏ / đổi, và **cột nào đổi** |
| `GET` | `/frameworks/{id}/usages` | như trên | **`FR-FWK-07`** | Must | Mốc đã dùng + **quyết định đã công bố** dựa trên nó |

`FR-FWK-06` (seed khung) **không có endpoint** — chạy bằng database seeder lúc deploy.

### 4.5 SCH — Xếp lịch (13 function)

| Method | Path | Auth | FR | Pri | Ghi chú |
| --- | --- | --- | --- | --- | --- |
| `GET` · `PUT` | `/slot-templates` | `Admin` | `FR-SCH-01` | Must | 5 slot/ngày (`BR-10`); slot **đã sinh** không bị ảnh hưởng |
| `GET` · `POST` | `/rounds/{id}/time-slots` | `any` đọc · `ProgramManager` ghi | `FR-SCH-02` | Must | |
| `GET` · `PUT` | `/rounds/{id}/my-availability` | `Lecturer +self` | `FR-SCH-03` | Must | **Không giới hạn** số slot (`BR-03`) |
| `GET` · `PUT` | `/rounds/{id}/teams/{teamId}/availability` | `Student +leader(team)` | `FR-SCH-04` | Must | **Đúng `RequiredTeamSlots`, một transaction** (`BR-04`) |
| `POST` · `GET` | `/rounds/{id}/schedule-runs` · `/schedule-runs/{id}` | `ProgramManager` | `FR-SCH-05` | Must | **Bất đồng bộ** `202`; ≤ **120 s** cho 60 nhóm / 40 GV (`NFR-02`); vô nghiệm thì **giải thích được** |
| `POST` | `/schedule-runs/{id}/apply` | `ProgramManager` | `FR-SCH-06` | Must | Mỗi pha **một** lần chạy; **tính `LockAt`**. **`[SRS 1.1]`** Không chuyển trạng thái mốc |
| `POST` · `PATCH` · `DELETE` | `/rounds/{id}/councils` · `/councils/{cId}` | `ProgramManager` | `FR-SCH-07` | Must | **Dùng chung validator** với `FR-SCH-05`, `12`, `13` |
| `PUT` | `/review-sessions/{id}/slot` | `ProgramManager` | `FR-SCH-07`, `12` | Must | Xếp lại; **tính lại `LockAt`**; bộ đã `Sealed` **giữ nguyên** (`BR-19`) |
| `POST` | `/review-sessions/{id}/cancel` | `ProgramManager` | `FR-SCH-12` | Must | **Bắt buộc `reason`**; `409` khi lượt `Completed` hoặc quyết định đã `Approved`/`Published` |
| `PUT` | `/councils/{id}/members/{memberId}` | `ProgramManager` | `FR-SCH-13` | Must | **Chỉ khi mọi lượt còn `Scheduled`**; kiểm `BR-02`, `BR-12`, `RoundCouncilRoles`, `H3` ⚠ (SRS §5.3 #10) |
| `GET` · `POST` · `PATCH` | `/rooms` · `/rooms/{id}` | `ProgramManager` | `FR-SCH-08` | Should | **Vô hiệu hoá, không xoá** |
| `POST` | `/rounds/{id}/room-assignment-runs` | `ProgramManager` | `FR-SCH-09` | Should | Pha 2; một hội đồng một phòng mỗi slot |
| `PUT` | `/council-slots/{id}/room` | `ProgramManager` | `FR-SCH-09` | Should | Gán thủ công |
| `POST` | `/rounds/{id}/schedule/publish` | `ProgramManager` | `FR-SCH-10` | Must | Thông báo **mọi** thành viên hội đồng và **mọi** thành viên nhóm. **`[SRS 1.1]`** Chuyển mốc `Scheduling → Submission` (mở cửa sổ nộp); `409 STATE_CONFLICT` khi chưa có lần chạy được áp dụng |
| `GET` | `/me/schedule` | `any` | `FR-SCH-11` | Must | Vai trò, giờ, phòng, hội đồng |

### 4.6 EVD — Minh chứng (8 function)

| Method | Path | Auth | FR | Pri | Ghi chú |
| --- | --- | --- | --- | --- | --- |
| `GET` · `POST` · `PATCH` | `/artifact-types` | `Admin` | `FR-EVD-06` | Must | **Chỉ vô hiệu hoá** |
| `GET` · `POST` | `/teams/{id}/repository` | `Student +leader(team)` | `FR-EVD-07` | Must | Kiểm quyền qua GitHub App; mỗi nhóm **một** repository hoạt động |
| `GET` | `/rounds/{roundId}/teams/{teamId}/submission` | `+member(team)` \| `+supervisor(team)` \| `+council(session)` \| `ProgramManager` | `FR-EVD-02` | Must | **Hội đồng chỉ thấy bộ đã `Sealed`** (`BR-24`). **`[v1.1]`** Trả kèm `missingRequiredTags` và, khi đã niêm phong, `isIncomplete` |
| `POST` | `/rounds/{roundId}/teams/{teamId}/submission/artifacts` | `Student +leader(team)` | `FR-EVD-01` | Must | `multipart`; **một tag mỗi lần**; version = max + 1 **dưới khoá dòng** (`BR-17`); ≤ 50 MB + **chữ ký file** (`NFR-07`) |
| `GET` | `/submissions/{id}/artifacts` | như `FR-EVD-02` | `FR-EVD-02` | Must | Lọc theo tag; nhãn Latest/Final |
| `GET` | `/artifacts/{id}/file` | như trên | `FR-EVD-03` | Must | Tên `{ProjectCode}_{Milestone}_{Tag}_v{N}.{ext}`; **kiểm lại SHA-256** (`NFR-12`) |
| `POST` | `/submissions/{id}/finalize` · `/unfinalize` | `Student +leader(team)` | `FR-EVD-04`, `08` | Must | Trước `LockAt`; **chỉ khoá tài liệu**, commit lấy lúc niêm phong. **`[v1.1]`** Thiếu tag bắt buộc **không chặn** finalize — response kèm `missingRequiredTags` để frontend cảnh báo |
| `GET` | `/submissions/{id}/dossier` | `+council(session)` \| `+supervisor(team)` | `FR-OBS-08` | Must | Phần Industry **bị che** tới `JudgmentLockedAt` (`BR-31`) |

`FR-EVD-05` (niêm phong) **không có endpoint người dùng** — job nền mỗi 5 phút, **idempotent**, lấy HEAD SHA nhánh mặc định; **lỗi GitHub không chặn niêm phong**. **`[v1.1]`** Nhóm chưa nộp gì hoặc thiếu tag bắt buộc vẫn được niêm phong với `isIncomplete = true` và **vẫn giữ lượt review** — xếp lịch không phụ thuộc việc nộp (SRS `FR-SCH-05`).

### 4.7 OBS — Ghi nhận của các nguồn (11 function)

| Method | Path | Auth | FR | Pri | Ghi chú |
| --- | --- | --- | --- | --- | --- |
| `GET` · `PUT` | `/rounds/{roundId}/teams/{teamId}/internal-judgments` | `Lecturer +supervisor(team)` | `FR-OBS-01` | Must | **`423 LOCKED` sau khi niêm phong** (`BR-40`); gồm tỉ lệ dự họp (claim S2) |
| `GET` · `PUT` | `/rounds/{roundId}/teams/{teamId}/contributions` | `Student +leader(team)` | `FR-OBS-02` | Must | **Tổng tỉ lệ = 100**; `ownedPaths` là glob, nuôi claim A1 |
| `POST` | `/rounds/{roundId}/teams/{teamId}/contributions/confirm` | `Lecturer +supervisor(team)` | `FR-OBS-01` | Must | |
| `GET` · `PUT` | `/teams/{teamId}/oga-scores` | `Lecturer +supervisor(team)` | `FR-OBS-03` | Must | Thang 0–10; hiện OGA hiện tại (`BR-36`), **cảnh báo dưới điểm sàn** |
| `GET` · `PUT` | `/review-sessions/{id}/external-judgments` | `Lecturer +council(session)` | `FR-OBS-04` | Must | Bằng chứng công cụ **ẩn tới khi khoá**; sửa sau khi khoá **giữ `initialValue`** + bắt buộc ghi chú |
| `GET` · `PUT` | `/review-sessions/{id}/demo-results` | `Lecturer +council(session)` | `FR-OBS-05` | Must | Đề xuất **3 use case `Completed` ngẫu nhiên**; **cảnh báo khi SHA bản demo lệch commit đã niêm phong** (`BR-42`) |
| `GET` · `POST` · `PATCH` · `DELETE` | `/review-sessions/{id}/demo-issues` | `Lecturer +council(session)` | `FR-OBS-06` | Must | `Minor` · `LogicError` · `ShowStopper`; nuôi claim B3, B4 |
| `GET` · `PUT` | `/review-sessions/{id}/attendance` | `Lecturer +council(session)` | `FR-OBS-07` | Must | Nuôi claim C5 |
| `POST` | `/review-sessions/{id}/open` | `Lecturer +chair(session)` | `FR-OBS-10` | Must | Bộ minh chứng phải `Sealed`; `409` khi lượt `Cancelled` |
| `POST` | `/review-sessions/{id}/lock-judgments` | `Lecturer +chair(session)` | `FR-OBS-10` | Must | Đặt `judgmentLockedAt`, **chụp `initialValue`**, rồi **mới** hiện Industry (`BR-31`) |
| `POST` | `/review-sessions/{id}/close` | `Lecturer +chair(session)` | `FR-OBS-10` | Must | Yêu cầu **đã điểm danh và đã khoá**; `Completed` **không mở lại được** ⚠ (SRS §5.3 #9) |
| `GET` · `POST` | `/review-sessions/{id}/minutes` | `Lecturer +council(session)` | **`FR-OBS-11`** | Must | Danh sách **dòng có thứ tự**, mỗi dòng có `authorUserId` và `rowVersion` |
| `PATCH` · `DELETE` | `/minutes/{entryId}` | `Lecturer +council(session)` | **`FR-OBS-11`** | Must | `If-Match` **bắt buộc**; `409 CONFLICT` kèm nội dung hiện hành, **không ghi đè**. Dòng người khác: chỉ `Chair`/`Secretary` |

`FR-OBS-09` (điều kiện cá nhân) **không có endpoint ghi** — job nền tính lại khi OGA hoặc điểm danh đổi.

### 4.8 AI — AI Assessment Service (5 function)

| Method | Path | Auth | FR | Pri | Ghi chú |
| --- | --- | --- | --- | --- | --- |
| `POST` · `GET` | `/submissions/{id}/ai-runs` · `/ai-runs/{id}` | `+supervisor(team)` \| `+council(session)` | `FR-AI-01` | Must | Chỉ khi AI bật và bộ đã `Sealed` (`BR-14`); **dùng lại** run `Succeeded` cùng model + prompt version; `202`. **Hội đồng chỉ thấy `status`** khi chưa khoá |
| `GET` | `/ai-runs/{id}/claim-results` | `+supervisor(team)`; `+council(session) +judgment-locked` | `FR-AI-02` | Must | Mỗi kết quả có **lý do, độ tự tin, ≥ 1 vị trí minh chứng**, nhãn AI-generated (`NFR-15`) |
| `GET` | `/ai-runs/{id}/findings` | như trên | `FR-AI-03` | Must | `403 FORBIDDEN_BEFORE_JUDGMENT_LOCK` cho hội đồng trước khi khoá |
| `POST` | `/ai-findings/{id}/confirm` · `/dismiss` | `+supervisor(team)`; `+council(session) +judgment-locked` | `FR-AI-04` | Must | Ghi ai và lúc nào; nuôi `NFR-22` |
| `GET` · `PUT` | `/terms/{id}/ai-settings` | `Admin` | `FR-AI-05` | Must | Lưu ở `Terms.AiEnabled` (DB v3.8). Tắt → quan sát Industry AI là `Unavailable`, **không phải lỗi** (`BR-34`) |

### 4.9 ANL — Analytics Engine (4 function)

| Method | Path | Auth | FR | Pri | Ghi chú |
| --- | --- | --- | --- | --- | --- |
| `POST` | `/teams/{id}/repository/sync` | `ProgramManager` \| `+supervisor(team)` | `FR-ANL-01` | Must | Theo yêu cầu; job nền mỗi 6 giờ; **tăng dần**, biết rate limit |
| `GET` | `/submissions/{id}/analytics-snapshot` | `+supervisor(team)` \| `ProgramManager`; `+council(session) +judgment-locked` | `FR-ANL-02` | Must | Ghi lại **phiên bản công cụ** |
| `GET` | `/teams/{id}/analytics` | `+supervisor(team)` \| `ProgramManager` \| `+member(team)`; `+council(session) +judgment-locked` | `FR-ANL-03` | Must | **Loại trừ commit merge**; nhóm chỉ xem nhóm mình. **`403 FORBIDDEN_BEFORE_JUDGMENT_LOCK`** cho hội đồng của nhóm chưa khoá (`BR-31`) |
| `GET` | `/metric-definitions` | `any` | `FR-ANL-03` | Must | Công thức, đơn vị, hướng tốt, nhận định được nuôi (ISO/IEC/IEEE 15939) |
| `GET` | `/teams/{id}/early-warnings` | `+supervisor(team)` \| `+member(team)` \| `ProgramManager` | `FR-ANL-04` | Should | |

### 4.10 TRI — Triangulation và quyết định (14 function)

| Method | Path | Auth | FR | Pri | Ghi chú |
| --- | --- | --- | --- | --- | --- |
| `GET` | `/review-sessions/{id}/triangulation-matrix` | `+council(session)` \| `+supervisor(team)` \| `ProgramManager` | `FR-TRI-03` | Must | **Cột Industry bị che** với hội đồng tới `judgmentLockedAt`; mỗi ô mở minh chứng ≤ 3 lần bấm (`NFR-14`) |
| `GET` | `/review-sessions/{id}/claim-results` | như trên | `FR-TRI-02` | Must | `Pending` · `SingleSource` · `Consistent` · `Conflict` · `Resolved`; kèm `algorithmVersion` |
| `POST` | `/claim-results/{id}/resolve` | `+council(session) +judgment-locked` | `FR-TRI-04` | Must | Chốt giá trị cuối **kèm ghi chú**; theo `BR-41` |
| `GET` | `/review-sessions/{id}/suggested-outcome` | `+council(session)` | `FR-TRI-05` | Must | **Chỉ mốc `outcomeMode = ClaimCeiling`**; liệt kê nhận định gây ra từng mức trần |
| `GET` · `POST` · `PATCH` | `/review-sessions/{id}/decision` | `+council(session)` | `FR-TRI-06` | Must | **Không chọn tốt hơn gợi ý** → `400 BUSINESS_RULE_VIOLATED` (`BR-28`); lưu `frameworkId` + `frameworkVersion` |
| `GET` · `POST` · `PATCH` · `DELETE` | `/decisions/{id}/action-items` | `+council(session)` | `FR-TRI-07` | Must | Chỉ khi quyết định `Draft`; `Mandatory` / `Recommended` |
| `POST` | `/decisions/{id}/submit-for-approval` | `+council(session)` | `FR-TRI-06` | Must | `400` khi còn claim bắt buộc ở `Pending`/`Conflict` (`BR-32`) |
| `POST` | `/decisions/{id}/approve` · `/reject` | `+council(session)` | `FR-TRI-08` | Must | `Approved` khi **mọi** thành viên duyệt (`BR-09`); từ chối hoặc sửa **xoá sạch chữ ký** |
| `POST` | `/decisions/{id}/publish` | `+council(session)` | `FR-TRI-09` | Must | Cảnh báo PM khi quá `decisionPublishHours` (`BR-29`) |
| `GET` | `/decisions/{id}/minutes-document` | `+council(session)` \| `+supervisor(team)` \| `ProgramManager` | `FR-TRI-09` | Must | Biên bản hoặc bảng yêu cầu chỉnh sửa |
| `POST` | `/action-items/{id}/responses` | `Student +leader(team)` | `FR-TRI-11` | Must | Trước `dueAt`; kèm minh chứng |
| `POST` | `/action-items/{id}/verify` · `/reject` | `+council(session)`; `+supervisor(team)` ở Review 1/2 | `FR-TRI-12` | Must | Từ chối **phải có ghi chú** ⚠ (SRS §5.3 #11) |
| `GET` · `PUT` | `/review-sessions/{id}/defense-scores` | `+council(session) +judgment-locked` | **`FR-TRI-13`** | Must | **Chỉ mốc `outcomeMode = ScoreMatrix`**; **mỗi người chỉ thấy và sửa điểm của chính mình**, `Chair` thấy cả ma trận ⚠ (SRS §5.3 #3) |
| `GET` | `/review-sessions/{id}/defense-scores/aggregate` | `+chair(session)` \| `ProgramManager` | **`FR-TRI-13`** | Must | Trung bình **có trọng số** trên các thành phần đã có điểm; kèm `scoreFormulaVersion` |
| `GET` | `/decisions/{id}/score-sheet` | `+council(session)` \| `ProgramManager`; nhóm sau `Published` | **`FR-TRI-13`** | Must | Sinh viên chỉ thấy **điểm của chính mình**, không thấy điểm từng thành viên hội đồng đã cho |
| `GET` | `/rounds/{id}/carry-over-candidates` | `ProgramManager` | **`FR-TRI-14`** | Must | Nhóm và sinh viên phải vào Council 2, **lọc theo lý do** ⚠ (SRS §5.3 #23) |
| `POST` · `GET` | `/rounds/{targetRoundId}/carry-overs` | `ProgramManager`; `+council(session)` đọc | **`FR-TRI-14`** | Must | Nguồn phải là quyết định đã `Published`; `Pending` · `Scheduled` · `Resolved` · `Failed`. Tiêu chí của mỗi hạng mục đọc từ `frameworkId` của **quyết định nguồn** ⚠ (SRS §5.3 #23) |

`FR-TRI-01`, `FR-TRI-02`, `FR-TRI-05`, `FR-TRI-10` chạy ở tầng trong: `01` và `02` là job tính lại khi dữ liệu gốc đổi, `05` là phép tính đọc, `10` là job tại `RevisionDueAt`.

### 4.11 RPT — Báo cáo (5 function)

| Method | Path | Auth | FR | Pri | Ghi chú |
| --- | --- | --- | --- | --- | --- |
| `GET` | `/rounds/{id}/progress` | `ProgramManager` | `FR-RPT-01` | Must | Slot, bộ minh chứng, quan sát, xung đột, quyết định, kết luận |
| `POST` · `GET` | `/reports/round-summary` · `/{id}` · `/{id}/file` | `ProgramManager` | `FR-RPT-02` | Should | Xlsx các kết luận và mục cần xử lý |
| `GET` | `/me/results` | `Student +self` | `FR-RPT-03` | Must | **Không thấy gì trước `Published`** (`BR-23`); chỉ kết luận của nhóm và **của chính mình** |
| `GET` · `POST` | `/me/notifications` · `/{id}/read` | `any +self` | `FR-RPT-04` | Should | |
| `POST` · `GET` | `/reports/research-dataset` · `/{id}` · `/{id}/file` | `ProgramManager` | `FR-RPT-05` | Should | Giá trị các nguồn, trạng thái đồng thuận, **External ban đầu so với cuối**, xác nhận AI; **không tên, không mã số** ⚠ (SRS §5.3 #12) |

---

## 5. Realtime — SignalR

Chỉ **một** hub, phục vụ `FR-OBS-11` (biên bản đồng thời) và cập nhật ma trận triangulation sau khi khoá đánh giá. **Không thuộc phạm vi giai đoạn 1** — ghi ở đây để frontend biết trước hình dạng.

### 5.1 Kết nối

```
wss://{host}/hubs/session?access_token={accessToken}
```

Hub xác thực bằng **cùng access token** của REST API. Kết nối bị từ chối khi token sai, hết hạn, hoặc chưa xác nhận privacy notice.

### 5.2 Group và phân quyền

Một group cho mỗi lượt review: `session:{reviewSessionId}`.

**Tham gia group phải qua cùng assignment guard với REST** — `EnsureCouncilMemberOfSessionAsync`. **Đây là chỗ dễ quên nhất**: hub không đi qua middleware của controller, nên phải gọi guard tường minh.

### 5.3 Client → server

| Phương thức | Tham số | Tác dụng |
| --- | --- | --- |
| `JoinSession` | `sessionId: number` | Vào group; server trả danh sách người đang mở cùng lượt |
| `LeaveSession` | `sessionId: number` | Rời group |
| `SetTyping` | `sessionId: number`, `isTyping: boolean` | Chỉ báo đang nhập |

**Không có phương thức nào ghi dữ liệu qua hub.** Thêm, sửa, xoá dòng biên bản đều qua REST (§4.7) — để một đường ghi duy nhất đi qua handler, validator và audit interceptor (`NFR-13`). Hub chỉ **phát lại** thay đổi.

### 5.4 Server → client

| Sự kiện | Payload | Khi nào |
| --- | --- | --- |
| `PresenceChanged` | `{ sessionId, users: [{ userId, fullName, councilRole }] }` | Có người vào hoặc rời group |
| `MinuteEntryAdded` | `{ sessionId, entry: { id, sequence, authorUserId, authorName, content, createdAt, rowVersion } }` | Sau `POST /review-sessions/{id}/minutes` |
| `MinuteEntryUpdated` | `{ sessionId, entry: {…} }` | Sau `PATCH /minutes/{entryId}` |
| `MinuteEntryDeleted` | `{ sessionId, entryId }` | Sau `DELETE /minutes/{entryId}` |
| `TypingChanged` | `{ sessionId, userId, isTyping }` | |
| `JudgmentsLocked` | `{ sessionId, judgmentLockedAt }` | Sau `POST /review-sessions/{id}/lock-judgments`. Client **nạp lại** ma trận, dashboard Analytics và kết quả AI — ba thứ vừa được mở (`BR-31`) |
| `ClaimResultsRecomputed` | `{ sessionId, changedClaimCodes: string[] }` | Sau khi TRI-2 tính lại (`FR-TRI-02`) |
| `SessionStatusChanged` | `{ sessionId, status }` | Mở, đóng, hoặc huỷ lượt |

**Ngưỡng ≤ 2 s** (`NFR-03` mở rộng) áp cho ba sự kiện `MinuteEntry*`: từ lúc server nhận request REST tới lúc client khác nhận sự kiện.

### 5.5 Mất kết nối

Client dùng **automatic reconnect** của SignalR. Sau khi nối lại, client **không** dựa vào sự kiện đã mất mà gọi lại `GET /review-sessions/{id}/minutes` để đồng bộ toàn bộ. Bản nháp chưa gửi được giữ ở local và gửi lại — `FR-OBS-11` yêu cầu **không mất dòng đã được server nhận**.

---

## 6. Phụ lục

### 6.1 Tổng số endpoint

| Module | Function | Endpoint | Mức chi tiết |
| --- | --- | --- | --- |
| **AUTH** | 6 | 9 | **Đầy đủ input/output** (§3) |
| USR | 6 | **19** | Signature (§4.1) |
| ACD | 9 | **23** | Signature (§4.2) |
| REG | 10 | 14 | Signature (§4.3) |
| FWK | 7 | 13 | Signature (§4.4) |
| SCH | 13 | 19 | Signature (§4.5) |
| EVD | 8 | 9 | Signature (§4.6) |
| OBS | 11 | 15 | Signature (§4.7) |
| AI | 5 | 6 | Signature (§4.8) |
| ANL | 4 | 5 | Signature (§4.9) |
| TRI | 14 | 18 | Signature (§4.10) |
| RPT | 5 | 5 | Signature (§4.11) |
| **Tổng** | **98** | **155** | |

Endpoint nhiều hơn function vì một function thường cần cả đường đọc và đường ghi, và vì job bất đồng bộ cần thêm endpoint `GET` trạng thái.

### 6.2 Function không có endpoint

| Function | Vì sao |
| --- | --- |
| `FR-AUTH-02` | Cơ chế kỹ thuật bên trong `/auth/google/callback` và `/auth/refresh` |
| `FR-EVD-05` | Job nền niêm phong, mỗi 5 phút |
| `FR-FWK-06` | Database seeder lúc deploy |
| `FR-OBS-09` | Job nền tính điều kiện cá nhân |
| `FR-TRI-01` | Job nền dẫn xuất quan sát |
| `FR-TRI-10` | Job nền tại `RevisionDueAt` |
| `FR-ANL-01`, `FR-ANL-02` *(phần tự động)* | Job nền; chỉ có endpoint kích hoạt theo yêu cầu và endpoint đọc |
| `FR-AI-02`, `FR-AI-03` *(phần thực thi)* | Chạy trong `AiAssessmentService`; chỉ có endpoint đọc kết quả |

### 6.3 Checklist khi thêm một endpoint mới

| # | Kiểm |
| --- | --- |
| 1 | Có `[Authorize]` với **account role** đúng? (lớp 3) |
| 2 | Có gọi **assignment guard** trong handler? (lớp 4 — `NFR-05`, lỗi phổ biến nhất) |
| 3 | Nếu trả dữ liệu Industry: có kiểm `JudgmentLockedAt`? (lớp 5 — `BR-31`) |
| 4 | Query **lọc tại chỗ sinh dữ liệu**, không lọc ở client? |
| 5 | Có test cho **cả trường hợp được phép và bị từ chối**, cho từng role? (`NFR-05`) |
| 6 | Đường ghi đi qua EF Core interceptor để vào `AuditLogs`? (`NFR-13`) |
| 7 | Không hard-code ngưỡng, giờ slot, trọng số, thành phần hội đồng? (`NFR-21`) |
| 8 | Endpoint chạy quá 2 s thì đã chuyển sang **bất đồng bộ** `202`? (`NFR-01`) |
| 9 | Sửa tài nguyên có `rowVersion` thì **bắt buộc** `If-Match`? |
| 10 | Người gọi không được phép biết tài nguyên tồn tại → trả `404`, không phải `403`? |
| 11 | Response trả **đủ field đã khai**, field rỗng là `null` chứ không bị bỏ? (§1.3) |
| 12 | Có mô tả trong OpenAPI, gồm cả các `code` lỗi? (`NFR-18`) |

### 6.4 Việc còn mở ảnh hưởng tài liệu này

Theo SRS §5.3; chỉ liệt kê những việc làm **đổi hình dạng endpoint**. **Không việc nào chặn module AUTH.**

| # | Việc | Endpoint bị ảnh hưởng |
| --- | --- | --- |
| 1 | Thành phần hội đồng và `ReviewerPolicy` của Council 1.2, Council 2 | `PUT /rounds/{id}/council-roles` |
| 3 | Bộ `ScoreComponents` của `SE-DEFENSE-1.2` | `PUT /frameworks/{id}/score-components`, `PUT /review-sessions/{id}/defense-scores`, `GET /decisions/{id}/score-sheet` |
| 5 | `CheckKey` cho C1a và C3 | `PUT /claims/{claimId}/sources` |
| 9 | Điểm danh có bắt buộc để đóng lượt ở Review 1/2 | `POST /review-sessions/{id}/close` |
| 10 | Thay thành viên hội đồng khi lượt `InProgress` | `PUT /councils/{id}/members/{memberId}` |
| 11 | Ai xác nhận action item khi phản biện không còn | `POST /action-items/{id}/verify` |
| 12 | Cách ẩn danh id trong bộ dữ liệu nghiên cứu | `POST /reports/research-dataset` |
| 22 | Tag bắt buộc của từng mốc | `PUT /rounds/{id}/required-artifact-types` (chỉ giá trị seed, không đổi hình dạng) |
| 23 | Council 2: nhiều mốc nguồn, `OutcomeMode`, nguồn `FR-TRI-10 = Failed` | `PATCH /rounds/{id}` (`sourceRoundId`), `GET /rounds/{id}/carry-over-candidates`, `POST /rounds/{targetRoundId}/carry-overs` |
| 25 | Độ ưu tiên của `FR-FWK-03` | `PUT /claims/{claimId}/standard-refs` |

Việc #7 (*ai gia hạn `BaselineDeadline`*) **đã chốt** ở SRS 1.1: Program Manager.

### 6.5 Cấu hình server mà AUTH cần

Bốn mục dưới đây **chưa có giá trị** và phải được cấp trước khi chạy được module AUTH. Tất cả nằm trong biến môi trường hoặc kho bí mật, **không** trong `SystemSettings` (`NFR-08`, `FR-USR-02`).

| Biến | Dùng ở | Ghi chú |
| --- | --- | --- |
| `Google__ClientId`, `Google__ClientSecret` | §3.2, §3.3 | Từ Google Cloud project |
| `Google__AllowedHostedDomain` | §3.3 | Tuỳ chọn. Có giá trị (ví dụ `fpt.edu.vn`) thì chỉ nhận tài khoản Google thuộc tên miền đó, ngoài ra `403 ACCOUNT_NOT_PROVISIONED`. Để trống là không giới hạn — **cần chương trình chốt** trước pilot (SRS A1) |
| `Google__AllowedRedirectUris` | §3.2 | Danh sách URL callback của frontend, cách nhau bằng dấu `;` |
| `Jwt__Issuer`, `Jwt__Audience`, `Jwt__SigningKey` | mọi endpoint | `SigningKey` ≥ 32 byte |
| `ConnectionStrings__Default` | toàn bộ | SQL Server |
| `Cors__AllowedOrigins` | mọi endpoint | Origin của frontend |
| `Seed__FirstAdminEmail` | `FR-USR-01`, `BR-20` | Admin đầu tiên được seed lúc deploy |
| `Smtp__*` | §3.7 | Chỉ cần cho `FR-AUTH-05` (`Should`) — có thể lùi |

### 6.6 Change log

| Phiên bản | Ngày | Thay đổi |
| --- | --- | --- |
| **1.3** | 2026-10-21 | Theo SRS 1.1 (rà lại theo phiếu v1.1 và biên bản Review 1). **Phân quyền**: `/terms` (ghi), `/terms/{id}/oga-components` (ghi) và **toàn bộ module FWK** chuyển từ `Admin` sang `ProgramManager` — phiếu v1.1 §3.2c giao Admin chỉ phần vận hành kỹ thuật; việc còn mở #7 đã chốt. **Thêm 3 endpoint**: `GET · PUT /rounds/{id}/required-artifact-types` (tài liệu bắt buộc của mốc), `PUT /me/research-consent` (đồng ý tham gia nghiên cứu, phiếu §3.3c); tổng **152 → 155**. `POST /privacy-notice/acknowledge` nhận thêm `researchConsent`; `PrivacyNoticeState` (§3.1, §3.12) thêm field `researchConsent` — **đã hiện thực cùng bản này**, migration `PrivacyNoticeResearchConsent`. **AUTH**: ghi rõ nhánh `Google:AllowedHostedDomain` và email chưa xác minh (§3.3, §6.5), và việc bộ đếm đăng nhập sai đếm đúng khi gửi song song (§3.5) — hợp đồng không đổi. `POST /rounds/{id}/schedule/publish` nay là chỗ chuyển mốc `Scheduling → Submission`; `apply` không chuyển nữa. **Ghi chú mới**: mốc `SecondDefense` không có `frameworkId`; submission trả `missingRequiredTags` và `isIncomplete`, finalize không bị chặn khi thiếu tag; nhóm chưa nộp vẫn giữ lượt; `ai-settings` lưu ở `Terms.AiEnabled`. §6.4 thêm việc còn mở #22, #23, #25. Header sửa lại cho khớp change log (header cũ ghi 1.1 trong khi đã có 1.2). **Module AUTH không đổi.** |
| **1.2** | 2026-10-19 | Thêm field **`source`** vào envelope lỗi (§1.4, §3.12): nó nói lỗi phát sinh **ở tầng nào**, trong khi `code` nói **lỗi gì** — hai câu hỏi khác nhau mà trước đây người đọc phải tự suy từ mã lỗi. Là field thêm vào nên không tăng phiên bản API (§1.1). Đi kèm bản hiện thực backend của module AUTH. |
| **1.1** | 2026-10-19 | **AUTH được viết đầy đủ input và output**: mỗi endpoint có bảng request (field · kiểu · bắt buộc · ràng buộc) và bảng response (field · kiểu · nullable · ý nghĩa), ví dụ JSON cho cả trường hợp sinh viên và giảng viên kiêm PM, bảng lỗi kèm cột *frontend nên làm gì*; thêm §3.1 ba object dùng chung, §3.12 **TypeScript interface**, §3.13 checklist frontend cho luồng đăng nhập, §6.5 biến cấu hình AUTH cần. **USR hạ xuống mức signature** (§4.1) cùng 10 module còn lại — sẽ chi tiết hoá ngay trước khi vào hiện thực. Thêm quy ước *field rỗng trả `null` chứ không bị bỏ khỏi JSON* (§1.3). |
| 1.0 | 2026-10-19 | Phiên bản đầu, dựng trên `triassess-srs-v1.0.md`. 152 endpoint; AUTH và USR đầy đủ, 10 module còn lại mức signature. Quy ước RFC 9457 Problem Details, **ba mã 403 tương ứng ba lớp phân quyền**, phân trang, `If-Match` + `rowVersion`, `Idempotency-Key`, endpoint bất đồng bộ. Một SignalR hub cho `FR-OBS-11`. |
