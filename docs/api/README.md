# TriAssess — API Document

| | |
| --- | --- |
| Mã đề tài | FA26SE121 |
| Tài liệu | API Document — **quy ước chung** (file này) + **một file cho mỗi module** |
| Phiên bản quy ước chung | **1.0.1** · 2026-12-24 |
| API version | `v1` — nằm trong path |
| Base URL | Local `https://localhost:7001/api/v1` · Staging *(đặt khi deploy)* · OpenAPI tại `/swagger/v1/swagger.json` |

**Tài liệu này dành cho frontend.** Mỗi endpoint trả lời đúng ba câu: **gửi gì lên**, **nhận gì về**, và
**lỗi riêng nào có thể xảy ra — frontend nên làm gì**. Cách backend hiện thực bên trong không nằm ở đây
(xem `AGENTS.md` và SRS).

**Cách đọc:** đọc §1 của file này **một lần**, rồi mở file của module cần làm.

---

## Mục lục module

| Module | File | Phiên bản | Trạng thái | Endpoint | Cập nhật |
| --- | --- | --- | --- | --- | --- |
| AUTH — Xác thực | [auth.md](auth.md) | 1.2.0 | ✅ Đã hiện thực | 10 | 2026-12-15 |
| USR — Người dùng và hệ thống | [usr.md](usr.md) | 1.3.1 | ✅ Đã hiện thực | 26 | 2026-12-24 |
| ACD — Thiết lập học vụ | [acd.md](acd.md) | 2.1.0 | ✅ Đã hiện thực | 28 | 2026-12-24 |
| REG — Phạm vi và truy vết | [reg.md](reg.md) | 1.3.0 | ✅ Đã hiện thực | 21 | 2026-12-24 |
| FWK — Khung đánh giá | [fwk.md](fwk.md) | 1.1.0 | ✅ Đã hiện thực | 17 | 2026-11-20 |
| SCH — Xếp lịch | [sch.md](sch.md) | 1.1.2 | ✅ Đã hiện thực | 27 | 2026-12-25 |
| EVD — Minh chứng | [evd.md](evd.md) | 1.0.0 | ✅ Đã hiện thực (7/8 FR) | 11 | 2026-11-02 |
| OBS — Ghi nhận của các nguồn | [obs.md](obs.md) | 2.0.0 | ✅ Đã hiện thực | 20 | 2026-12-25 |
| AI — AI Assessment Service | [ai.md](ai.md) | 1.1.0 | ✅ Đã hiện thực | 10 | 2026-12-16 |
| ANL — Analytics Engine | [anl.md](anl.md) | 1.1.0 | ✅ Đã hiện thực | 5 | 2026-12-24 |
| TRI — Triangulation và quyết định | [tri.md](tri.md) | 1.1.1 | ✅ Đã hiện thực | 22 | 2026-12-25 |
| RPT — Báo cáo | [rpt.md](rpt.md) | 1.0.2 | ✅ Đã hiện thực | 13 | 2026-12-25 |

**Chỉ endpoint đã hiện thực mới có trong tài liệu này** — đó là hợp đồng frontend gọi được ngay. Module
chưa có thì file để trống. Danh sách endpoint *dự kiến* (để backend lên kế hoạch, **không phải hợp đồng**)
ở [planned-endpoints.md](planned-endpoints.md).

**Cột *Endpoint* ở bảng trên đếm theo MỤC TÀI LIỆU, không theo action của controller.** Một mục gộp được
nhiều action cùng chia một hợp đồng (ví dụ `obs.md` gộp `POST` · `PATCH` · `DELETE` của `demo-issues`
thành một mục), nên tổng ở đây nhỏ hơn số action đếm từ code ([`endpoint-notes.md`](endpoint-notes.md)). Hai cách đếm đều đúng cho việc của mình —
**đừng "sửa" cái này cho khớp cái kia**.

### Ghi chú của endpoint — [endpoint-notes.md](endpoint-notes.md)

**Từ 2026-12-02 Swagger UI không còn hiển thị ghi chú của endpoint.** `SwaggerNotesFilter` gỡ `summary`,
`description` và mô tả tag khỏi tài liệu OpenAPI, để danh sách action quét được bằng mắt. Ghi chú vẫn
nằm nguyên trong code — IDE tooltip vẫn thấy, và checklist PR §5 #2 vẫn bắt mọi handler nêu mã FR.

Bản gom để đối chiếu khi làm là [`endpoint-notes.md`](endpoint-notes.md): ghi chú của **mọi action** —
mã FR, quy tắc BR, danh sách mã lỗi, phân quyền hai lớp — kèm mục *Chỗ chưa chuẩn* liệt kê điểm lệch so
với checklist PR §5.

**Nó chia hai tầng, như chính `docs/api/` chia theo module.** `endpoint-notes.md` chỉ còn **mục lục** —
bảng 12 module và bảng 40 controller class tra theo tên — cộng bảng *Chỗ chưa chuẩn* của cả hệ thống.
Ghi chú thật nằm ở [`endpoint-notes/<module>.md`](endpoint-notes/), một file một module, và mỗi file lặp
lại phần *Chỗ chưa chuẩn* của riêng module đó để chủ sở hữu không phải lọc bảng chung. Người đọc ghi chú
bao giờ cũng đang làm đúng một module, nên mở `endpoint-notes/acd.md` chứ đừng mở mục lục.

**Cả hai tầng đều được SINH RA từ code, đừng sửa tay** — một lệnh dựng lại cả thư mục, và module nào hết
controller thì file cũ của nó bị xoá chứ không nằm lại thành ghi chú mồ côi:

```powershell
node docs/api/build-endpoint-notes.mjs
```

Mô tả của **tham số** và của **schema** KHÔNG bị gỡ — người gọi API vẫn cần chúng để điền đúng request.
Muốn xem lại ghi chú ngay trên Swagger thì đặt `Swagger:ShowOperationNotes` = `true`.

---

## 1. Quy ước chung

### 1.1 Header

| Header | Khi nào | Giá trị |
| --- | --- | --- |
| `Authorization` | Mọi endpoint trừ `public` | `Bearer {accessToken}` |
| `Content-Type` | Request có body | `application/json`, hoặc `multipart/form-data` khi upload file |

Response `429` có header `Retry-After` (giây).

### 1.2 Kiểu dữ liệu

| Kiểu trong tài liệu | JSON | Quy ước | Ví dụ |
| --- | --- | --- | --- |
| `int` | number | Số nguyên; mọi `id` ≥ 1 | `42` |
| `decimal` | number | | `8.5` |
| `string` | string | | `"Lê Giang"` |
| `bool` | boolean | | `true` |
| `datetime` | string | ISO 8601 **UTC**, luôn có `Z`; tên field thường kết thúc bằng `At` | `"2026-10-19T03:00:00Z"` |
| `date` | string | `yyyy-MM-dd` — ngày của kỳ học, và `weekStart` của số liệu theo tuần | `"2026-09-08"` |
| `enum` | string | **PascalCase**, không bao giờ là số | `"Draft"` |

- **Giờ:** API luôn trả UTC; frontend đổi sang **UTC+7** khi hiển thị. Gửi lên `datetime` có offset
  (ví dụ `+07:00`) cũng được — server tự quy về UTC.
- **`null` vs vắng mặt:** response **luôn có đủ field** đã khai; field không có giá trị là `null`. Không
  cần kiểm `undefined`.
- **Bảng field:** cột **Null** có ✔ nghĩa là field đó có thể `null`. Request: cột **Bắt buộc** có ✔ là phải gửi.

### 1.3 Response thành công

Mọi response 2xx **có body** đều bọc trong một envelope:

```json
{
  "success": true,
  "data": { "id": 1, "code": "FA26", "name": "Fall 2026" },
  "meta": { "traceId": "00-4bf9…-01", "timestamp": "2026-10-23T02:11:00Z", "pagination": null }
}
```

| Field | Kiểu | Ý nghĩa |
| --- | --- | --- |
| `success` | `bool` | Luôn `true` |
| `data` | object / array | **Thứ endpoint trả.** Mọi object khai trong file module là **nội dung của `data`** |
| `meta.traceId` | `string` | Gửi kèm khi báo lỗi để backend tra log |
| `meta.timestamp` | `datetime` | Lúc server dựng response |
| `meta.pagination` | object, ✔ null | Chỉ có ở endpoint danh sách phân trang (§1.5) |

- `204 No Content` **không có body** (không có envelope).
- `201 Created` có body như `200`.
- `202 Accepted` = việc chạy nền; xem §1.7.

### 1.4 Response lỗi

Lỗi **không** dùng envelope trên mà dùng RFC 9457 Problem Details:

```json
{
  "type": "https://triassess.app/errors/validation-failed",
  "title": "Dữ liệu không hợp lệ",
  "status": 400,
  "detail": null,
  "instance": "/api/v1/auth/password",
  "code": "VALIDATION_FAILED",
  "source": "Validation",
  "traceId": "00-…",
  "errors": { "newPassword": ["Mật khẩu phải có ít nhất 10 ký tự."] }
}
```

| Field | Ý nghĩa |
| --- | --- |
| `code` | **Frontend bắt lỗi theo field này**, không theo `title` hay `status` |
| `title`, `detail` | Văn bản cho người đọc — hiển thị được, nhưng đừng so sánh chuỗi |
| `errors` | Chỉ có ở `VALIDATION_FAILED`: `{ "tênField": ["thông điệp", …] }`, tên field là camelCase (`newPassword`, `components[0].weightPercent`); lỗi ở gốc body có tên `body`. Các mã khác: `null` |
| `source` | Lỗi phát sinh ở đâu: `Validation` · `Authentication` · `Authorization` · `BusinessRule` · `NotFound` · `Conflict` · `RateLimit` · `ExternalService` · `Unexpected` |
| *field phụ* | Một số mã có thêm field ở **cấp gốc** (ví dụ `lockoutEndAt`, `blockers`) — ghi ở bảng lỗi của endpoint |

**Mã lỗi dùng chung.** Chúng có thể xảy ra ở mọi endpoint thoả điều kiện, nên **bảng lỗi của từng
endpoint chỉ liệt kê mã riêng**.

| HTTP | `code` | Khi nào | Frontend nên làm gì |
| --- | --- | --- | --- |
| 400 | `VALIDATION_FAILED` | Body/query sai hình dạng | Hiện `errors` dưới đúng ô nhập |
| 401 | `UNAUTHENTICATED` | Thiếu hoặc sai access token | Xoá phiên, về `SCR-01` |
| 401 | `TOKEN_EXPIRED` | Access token hết hạn | Gọi `POST /auth/refresh` rồi thử lại **một lần** (auth.md) |
| 403 | `ACCOUNT_INACTIVE` | Tài khoản đã bị vô hiệu hoá | Xoá phiên, hiện *"Tài khoản đã bị vô hiệu hoá"* |
| 403 | `PRIVACY_NOTICE_REQUIRED` | Chưa xác nhận thông báo xử lý dữ liệu hiện hành; kèm `currentVersion`, `acknowledgedVersion` | Chuyển tới màn chặn `SCR-02` |
| 403 | `FORBIDDEN_ROLE` | Thiếu role của endpoint | Hiện *"Bạn không có quyền"* |
| 403 | `FORBIDDEN_ASSIGNMENT` | Đúng role nhưng **không được phân công** cho nhóm/mốc này | Hiện *"Bạn không được phân công cho mục này"* |
| 404 | `NOT_FOUND` | Không tồn tại, **hoặc** bạn không được phép biết nó tồn tại | Hiện trang/không tìm thấy |
| 409 | `CONFLICT` | Hai request ghi cùng lúc | Tải lại dữ liệu rồi cho thử lại |
| 413 | `PAYLOAD_TOO_LARGE` | File > 50 MB | Báo file quá lớn |
| 415 | `UNSUPPORTED_MEDIA_TYPE` | Loại file không cho phép | Báo loại file được nhận |
| 429 | `RATE_LIMITED` | Quá nhiều yêu cầu | Chờ `Retry-After` giây |
| 500 | `INTERNAL_ERROR` | Lỗi không lường trước | Hiện lỗi chung kèm `traceId` |

### 1.5 Danh sách và phân trang

Query dùng chung của endpoint danh sách **có phân trang**:

| Tham số | Kiểu | Mặc định | Ràng buộc |
| --- | --- | --- | --- |
| `page` | `int` | `1` | ≥ 1 |
| `pageSize` | `int` | `20` | 1–200 |
| `sort` | `string` | tuỳ endpoint | Một giá trị trong danh sách của endpoint; `-` phía trước = giảm dần |

`data` là **mảng** của trang hiện tại; phần đếm ở `meta.pagination`:

```json
{
  "success": true,
  "data": [ { "id": 1 }, { "id": 2 } ],
  "meta": { "traceId": "00-…", "timestamp": "…", "pagination": { "page": 1, "pageSize": 20, "totalItems": 2, "totalPages": 1 } }
}
```

Một số danh sách **không phân trang** (có trần tự nhiên, ví dụ chuỗi mốc của một kỳ): `data` vẫn là mảng
nhưng `meta.pagination = null`. File module ghi rõ endpoint nào như vậy.

### 1.6 Phân quyền — nhìn từ frontend

Cột **Quyền** của mỗi endpoint dùng ký hiệu:

| Ký hiệu | Nghĩa |
| --- | --- |
| `public` | Không cần đăng nhập |
| `any` | Bất kỳ ai đã đăng nhập |
| `Admin` · `ProgramManager` · `Lecturer` · `Student` | Phải có role này. `A \| B` = một trong hai |
| `+leader(team)` | Còn phải là **leader của chính nhóm** trong path |
| `+self` | Chỉ tác động lên chính người gọi |

Thứ tự kiểm của server, và mã lỗi tương ứng: token → `401` · tài khoản còn hoạt động → `ACCOUNT_INACTIVE` ·
đã xác nhận thông báo → `PRIVACY_NOTICE_REQUIRED` · đủ role → `FORBIDDEN_ROLE` · đúng phân công →
`FORBIDDEN_ASSIGNMENT`.

- **Ẩn nút theo `roles` và `assignments` của `GET /auth/me` là tiện cho người dùng, không phải bảo mật** —
  server vẫn kiểm đủ ở mọi request.
- Mỗi mã 403 cần **một thông điệp riêng** trên giao diện.

### 1.7 Việc chạy nền (`202 Accepted`)

Endpoint chạy lâu (import file, …) trả `202` kèm một object có `id` và `status`. Frontend **poll** endpoint
`GET` tương ứng (ghi ở file module) cho tới khi `status` không còn là `Processing`.

### 1.8 TypeScript dùng chung

```ts
export interface ApiResponse<T> {
  success: true;
  data: T;
  meta: { traceId: string; timestamp: string; pagination: Pagination | null };
}

export interface Pagination { page: number; pageSize: number; totalItems: number; totalPages: number; }

export interface ApiProblem {
  type: string;
  title: string;
  status: number;
  detail: string | null;
  instance: string;
  code: string;
  source: 'Validation' | 'Authentication' | 'Authorization' | 'BusinessRule'
    | 'NotFound' | 'Conflict' | 'RateLimit' | 'ExternalService' | 'Unexpected';
  traceId: string;
  errors: Record<string, string[]> | null;
  [extra: string]: unknown;   // field phụ theo từng mã lỗi
}

export type CommonErrorCode =
  | 'VALIDATION_FAILED' | 'UNAUTHENTICATED' | 'TOKEN_EXPIRED' | 'ACCOUNT_INACTIVE'
  | 'PRIVACY_NOTICE_REQUIRED' | 'FORBIDDEN_ROLE' | 'FORBIDDEN_ASSIGNMENT' | 'NOT_FOUND'
  | 'CONFLICT' | 'PAYLOAD_TOO_LARGE' | 'UNSUPPORTED_MEDIA_TYPE' | 'RATE_LIMITED' | 'INTERNAL_ERROR';
```

---

## 2. Quản lý phiên bản

Có **hai loại phiên bản**, đừng nhầm:

| Loại | Ở đâu | Đổi khi |
| --- | --- | --- |
| **API version** (`v1`) | Path `/api/v1` | Thay đổi phá vỡ tương thích **sau khi** frontend đã tích hợp và phát hành (`NFR-18`). Hiện frontend chưa gọi API nào nên vẫn là `v1` |
| **Phiên bản tài liệu** (`MAJOR.MINOR.PATCH`) | Header của **từng file** + bảng *Mục lục module* ở trên | Mỗi lần nội dung file đổi |

**Quy tắc tăng phiên bản tài liệu** — áp cho từng file độc lập:

| Tăng | Khi nào | Ví dụ |
| --- | --- | --- |
| **MAJOR** | Frontend **phải sửa code**: bỏ/đổi tên field hoặc endpoint, đổi kiểu, đổi HTTP status, thêm field **bắt buộc** ở request, đổi giá trị enum đã có | `expiresIn` → `expiresInSeconds` |
| **MINOR** | Frontend **không phải sửa** nhưng có cái mới để dùng: thêm endpoint, thêm field ở response, thêm field tuỳ chọn ở request, thêm mã lỗi, thêm giá trị enum | Thêm `GET /rounds/{id}` |
| **PATCH** | Hợp đồng không đổi: sửa tài liệu cho khớp code, làm rõ câu chữ, sửa ví dụ | Sửa ví dụ JSON sai |

**Mỗi lần tăng phiên bản phải làm đủ ba việc**, trong cùng PR với code:

1. Đổi dòng *Phiên bản* ở header của file.
2. Thêm một dòng vào bảng **Lịch sử phiên bản** cuối file — nói **cái gì đổi** và **frontend cần làm gì**.
   Thay đổi MAJOR ghi đậm **⚠ Phá vỡ tương thích**.
3. Cập nhật cột *Phiên bản* và *Cập nhật* ở bảng *Mục lục module* của file này.

Một module mới bắt đầu ở **1.0.0** khi endpoint đầu tiên của nó được hiện thực — viết theo
[\_template.md](_template.md).

---

## 3. Tra tham chiếu cũ

Code và tài liệu khác còn ghi `api doc §x` theo bản một-file cũ (`triassess-api-v1.0.md` bản 1.5). Tra ở đây:

| Tham chiếu cũ | Nay ở |
| --- | --- |
| §1.1–§1.10 *(quy ước chung)* | §1 của file này — envelope §1.3 (cũ §1.4/§1.4a), lỗi §1.4 (cũ §1.4b, §1.5), phân trang §1.5 (cũ §1.6) |
| §2 *(phân quyền)* | §1.6 của file này |
| §3, §3.x *(AUTH)* | [auth.md](auth.md) |
| §4.1, §4.1.x *(USR)* | [usr.md](usr.md) |
| §4.2, §4.2.x *(ACD)* | [acd.md](acd.md) |
| §4.3, §4.3.x *(REG)* | [reg.md](reg.md) |
| §4.4, §4.4.x *(FWK)* | [fwk.md](fwk.md) |
| §4.5, §4.5.x *(SCH)* | [sch.md](sch.md) |
| §4.6, §4.6.x *(EVD)* | [evd.md](evd.md) |
| §4.7–§4.11, §5 *(SignalR)*, §6 | [planned-endpoints.md](planned-endpoints.md) |

---

## 4. Lịch sử phiên bản

| Phiên bản | Ngày | Thay đổi |
| --- | --- | --- |
| **1.0.1** | 2026-12-24 | PATCH: kiểu `date` dùng thêm cho `weekStart` của số liệu theo tuần (ANL, OBS), không chỉ cho ngày của kỳ học |
| **1.0.0** | 2026-10-25 | **Tách tài liệu theo module.** Thay thế `docs/triassess-api-v1.0.md` bản 1.5. Quy ước chung còn ở file này; mỗi module một file với phiên bản riêng; endpoint chưa hiện thực chuyển sang `planned-endpoints.md`. Bỏ khỏi quy ước những thứ server **chưa** hiện thực: header `Accept-Language`, `X-Request-Id`, `If-Match`, `Idempotency-Key` — sẽ thêm lại khi module dùng chúng được hiện thực. Bỏ phần chỉ dành cho backend (code mẫu C#, checklist, biến cấu hình — nay ở `AGENTS.md` và `appsettings.Example.json`). |

<details>
<summary>Lịch sử của bản một-file cũ (1.0 → 1.5)</summary>

| Bản | Ngày | Tóm tắt |
| --- | --- | --- |
| 1.5 | 2026-10-23 | Envelope thành công `{success, data, meta}` cho toàn bộ API; phân trang chuyển vào `meta.pagination`. Hiện thực ACD (+4 endpoint đọc). Enum ra JSON là chuỗi PascalCase |
| 1.4 | 2026-10-21 | USR chi tiết hoá đầy đủ. `PrivacyNoticeState.currentVersion`/`acknowledgedVersion` đổi `string` → `int`; thêm `upcoming` |
| 1.3 | 2026-10-21 | Theo SRS 1.1: FWK và ghi `/terms`, OGA chuyển sang `ProgramManager`; thêm `required-artifact-types`, `PUT /me/research-consent`, `researchConsent` |
| 1.2 | 2026-10-19 | Thêm field `source` vào envelope lỗi |
| 1.1 | 2026-10-19 | AUTH viết đầy đủ input/output, TypeScript interface |
| 1.0 | 2026-10-19 | Bản đầu, 152 endpoint mức signature |

Nội dung đầy đủ: `git log -- docs/triassess-api-v1.0.md`.

</details>
