# TriAssess Backend — Test plan Postman theo từng endpoint

> ⚠️ **Fixture demo đã bị xoá khỏi backend (2026-11-30).** `DemoDataSeeder`, `Seed:DemoData`
> và bộ ~70 tài khoản dùng chung mật khẩu `TriAssess@2026` **không còn tồn tại trong code**.
> Phần *Chuẩn bị* và mọi email demo (`sonpt@`, `hoangnt@`, `khoatm@`, email sinh viên sinh theo
> công thức…) của tài liệu này **chưa được viết lại** — hãy tự tạo dữ liệu qua API, bắt đầu từ
> tài khoản `Seed:FirstAdminEmail`. Backend chỉ còn **seed bắt buộc**: thông báo xử lý dữ liệu
> phiên bản 1, khoá `ai.enabled`, Admin đầu tiên (`BR-20`), và 3 khung `Draft` của `FR-FWK-06`.

> **File này được SINH RA.** Nguồn là `docs/plans/postman/spec/*.json`; sửa spec rồi chạy
> `node docs/plans/postman/build.mjs`. Sửa trực tiếp file `.md` này sẽ bị ghi đè ở lần sinh sau.
>
> **Cập nhật:** 2026-11-30 · **Phạm vi:** 12/12 module · **{{TOTAL}} request** trên 217 action của BE.
>
> **Rà lại ngày 2026-11-30** sau ba commit BE (`a5aeb6d` gộp config về `Frontend:BaseUrl`, `ab14bf9`
> tách controller thành 37 file, `62937ca` luật đặt tên controller). Đối chiếu từng route với
> `/swagger/v1/swagger.json` của bản build mới nhất: **218 path của swagger (217 action + `/health`)
> khớp đủ {{TOTAL}} request, 0 thiếu 0 thừa** — tách file controller **không** đổi route nào, vì mọi
> `[Route]` là chuỗi literal. Phần đổi thật nằm ở cấu hình: xem khung ở §1.1 và ba dòng mới ở §5.
>
> Ba file đi cùng nhau:
>
> | File | Dùng để |
> | --- | --- |
> | `docs/plans/postman/TriAssess.postman_collection.json` | Import vào Postman — mỗi request đã có sẵn URL, token đúng vai, body mẫu và test script |
> | `docs/plans/postman/TriAssess.postman_environment.json` | Import làm environment — base URL, tài khoản demo, và mọi biến id |
> | File này | Bảng kiểm từng endpoint: gửi gì, nhận gì, lỗi nào phải thử, ô ✔ để tick |
>
> **Khác gì `be-manual-test-plan.md`?** File đó cho *kịch bản nghiệp vụ* theo 12 đợt (test một luồng
> hoàn chỉnh, ~300 ca). File này cho *độ phủ endpoint*: mỗi action của controller một dòng, để trước
> buổi demo bạn biết chắc không endpoint nào chưa từng được gọi.

---

## 1. Chạy được trước khi test

### 1.1 Dựng backend kèm dữ liệu demo

Mọi lệnh dưới đây chạy từ **gốc repo**.

```powershell
copy backend/src/TriAssess.Api/appsettings.Example.json backend/src/TriAssess.Api/appsettings.Development.json
```

Mở `appsettings.Development.json` và xem bốn khoá sau — file mẫu **đã điền sẵn** ba trong bốn:

| Khoá | Việc phải làm |
| --- | --- |
| `Seed:DemoData` | **Sửa `false` → `true`.** Bắt buộc: không bật thì database trống và gần như mọi request trả `404` |
| `Jwt:SigningKey` | **Điền** một chuỗi ≥ 32 ký tự bất kỳ (file mẫu để placeholder `<...>`) |
| `ConnectionStrings:Default` | Để nguyên nếu dùng LocalDB — file mẫu đã có chuỗi LocalDB chạy được. Chỉ sửa khi SQL Server của bạn ở chỗ khác |
| `Frontend:BaseUrl` | Để nguyên `http://localhost:5173`. **Đừng xoá dòng này** — xem khung dưới |

`Seed:FirstAdminEmail` nên để chính email của bạn nếu muốn có một Admin riêng; bộ demo đã có Admin
`sonpt@fpt.edu.vn` nên không bắt buộc. `Google:ClientId` / `ClientSecret` chỉ cần khi muốn chạy luồng
đăng nhập Google **thật** — `AUTH-08` và `AUTH-09` vẫn test được nhánh lỗi mà không cần chúng.

Section nào bị **comment lại** trong file mẫu là section *không cần khai*; bỏ comment chỉ khi muốn ghi
đè mặc định của `appsettings.json`.

> **`Frontend:BaseUrl` là nguồn DUY NHẤT của URL frontend** (đổi ngày 2026-11-30). Ba thứ **dẫn xuất**
> từ nó khi không khai tường minh, và hai trong ba ảnh hưởng trực tiếp tới request trong collection:
>
> | Dẫn xuất ra | Ảnh hưởng tới |
> | --- | --- |
> | `Google:AllowedRedirectUris` = `BaseUrl` + `Frontend:OAuthCallbackPath` | `AUTH-08`, `AUTH-09` — biến `redirectUri` của environment đã đặt đúng giá trị dẫn xuất `http://localhost:5173/auth/callback` |
> | Link trong email đặt lại mật khẩu = `BaseUrl` + `Frontend:PasswordResetPath` | `AUTH-12` → token cho `AUTH-13` |
> | `Cors:AllowedOrigins` = origin của `BaseUrl` | Không ảnh hưởng — Postman không áp CORS |
>
> **Không khai `Frontend:BaseUrl` thì allow-list callback RỖNG**, nên `AUTH-08` trả
> `400 REDIRECT_URI_NOT_ALLOWED` với mọi URL. Đó là có chủ ý: backend không đoán origin.
>
> **Nếu bạn đã có `appsettings.Development.json` từ trước**: key cũ `Auth:PasswordResetLinkTemplate` đã
> bị **xoá** khỏi code (còn khai thì bị bỏ qua lặng lẽ), còn `Cors:AllowedOrigins` và
> `Google:AllowedRedirectUris` khai tay vẫn **ghi đè** giá trị dẫn xuất — nếu allow-list của bạn khác
> `http://localhost:5173/auth/callback` thì sửa biến `redirectUri` của environment cho khớp, hoặc xoá
> hai key đó đi và để chúng dẫn xuất.

```powershell
dotnet run --project backend/src/TriAssess.Api
```

**Không phải chạy `dotnet ef database update`**: ở môi trường Development migration tự chạy lúc khởi
động (`Database:AutoMigrate`, mặc định bật — `DatabaseStartupExtensions`). Chỉ khi muốn migrate tay thì
chạy từ thư mục `backend/`:

```powershell
dotnet ef database update --project src/TriAssess.Infrastructure --startup-project src/TriAssess.Api
```

Swagger ở `https://localhost:7209/swagger`. **Cổng của API là 7209 (https) hoặc 5086 (http)** —
`docs/api/README.md` còn ghi `7001`, đó là số cũ; lấy theo `Properties/launchSettings.json`.

### 1.2 Import vào Postman

1. **Import** → chọn cả hai file `.json` trong `docs/plans/postman/`.
2. Góc trên phải chọn environment **TriAssess — Local (demo data)**.
3. Settings → **SSL certificate verification: OFF** (certificate dev tự ký).

### 1.3 Đăng nhập năm vai trước khi làm gì khác

Chạy folder `00 — AUTH` từ trên xuống. Năm request `AUTH-01`…`AUTH-05` đăng nhập năm vai và **tự lưu
token** vào `tokenAdmin`, `tokenPm`, `tokenLecturer`, `tokenCouncil`, `tokenStudent`. Từ đó mỗi request
trong collection tự dùng đúng token của vai nó cần — không phải dán token bằng tay.

Access token sống **15 phút**. Hết thì chạy lại năm request đó, hoặc chạy `AUTH-07` (refresh).

| Biến | Tài khoản demo | Vai |
| --- | --- | --- |
| `tokenAdmin` | `sonpt@fpt.edu.vn` | Admin |
| `tokenPm` | `hoangnt@fpt.edu.vn` | ProgramManager + Lecturer |
| `tokenLecturer` | `khoatm@fpt.edu.vn` | GVHD chính của `FA26SE101` |
| `tokenCouncil` | `halt@fpt.edu.vn` | Giảng viên — **đổi theo thành viên thật** của lượt đang test |
| `tokenStudent` | `longhqse182101@fpt.edu.vn` | Leader của `FA26SE101` |

Mật khẩu chung: `TriAssess@2026`.

> **`tokenCouncil` là chỗ dễ sai nhất.** Hội đồng được xếp bằng thuật toán nên thành viên của một lượt
> **khác nhau giữa các lần seed**. Trước khi test OBS và TRI: đăng nhập `tokenPm`, gọi `SCH-14`
> (`GET /rounds/{id}/councils`), đọc `members[].fullName` của hội đồng chứa lượt bạn muốn test, rồi
> đặt `councilEmail` theo đúng người đó và chạy lại `AUTH-04`. Sai người → `403 FORBIDDEN_ASSIGNMENT`.

### 1.4 Dữ liệu demo có sẵn những gì

| Thứ | Giá trị |
| --- | --- |
| Kỳ | `SU26` (Closed) · **`FA26` (Active)** · `SP27` (Upcoming) |
| Mốc của FA26 | `Review 1` **Closed** · `Review 2` **Reviewing** · `Council 1.1` **SlotRegistration** |
| Nhóm | `FA26SE101`…`FA26SE108` (8 nhóm, 5 thành viên; `FA26SE108` chỉ 4 người) |
| Khung | 3 khung đã **Published** bởi seeder demo (`SE-REVIEW-1`, `SE-REVIEW-2`, `SE-COMMITTEE-1.1`) |
| Nhóm "lỗi" có chủ ý | `FA26SE108` — **không có leader**, không khai repository, GVHD đã bị vô hiệu hoá. Dùng nó để test nhánh lỗi, **đừng** dùng nó làm nhóm chuẩn |

---

## 2. Quy ước đọc bảng

| Cột | Nghĩa |
| --- | --- |
| **Mã** | Mã request trong collection. Tìm trong Postman bằng chính mã này |
| **Endpoint** | Method + path, bỏ query string |
| **Quyền** | Role tài khoản **và** phân công cần có. `+leader(team)` · `+supervisor(team)` · `+council(session)` · `+judgment-locked` · `+self` |
| **Gửi gì** | Field bắt buộc và ràng buộc đáng chú ý. Body mẫu đầy đủ nằm trong request của Postman |
| **Nhận gì** | HTTP status + tên object trong `data`. Hình dạng đầy đủ ở `docs/api/<module>.md` |
| **Lỗi cần thử** | Mã lỗi **riêng** của endpoint — thử ít nhất một mã mỗi dòng. Lỗi dùng chung (`401`, `403`, `404`, `VALIDATION_FAILED`) không liệt kê lại |
| **✔** | Ô tick khi đã test xong |

**Mọi response 2xx có body đều bọc trong envelope** `{ success, data, meta }`; mọi response lỗi dùng
RFC 9457 với field `code` — **bắt lỗi theo `code`, không theo `title`**. Endpoint trả file
(`/file`, `/export`) **không** có envelope.

### 2.1 Ba mã 403 — ba lớp phân quyền của `NFR-05`

Mỗi endpoint có phân công phải trả đúng mã, **đừng gộp**:

| `code` | Nghĩa | Cách tạo ra để test |
| --- | --- | --- |
| `FORBIDDEN_ROLE` | Thiếu role tài khoản | Gọi endpoint của PM bằng `tokenStudent` |
| `FORBIDDEN_ASSIGNMENT` | Đúng role nhưng không được phân công nhóm/lượt này | Gọi endpoint của `FA26SE101` bằng token GVHD của nhóm khác |
| `FORBIDDEN_BEFORE_JUDGMENT_LOCK` | Đúng cả hai, nhưng hội đồng chưa `lock-judgments` (`BR-31`) | Gọi `ANL-03`, `AI-04` bằng `tokenCouncil` trước khi khoá |

`NFR-05` yêu cầu **mỗi endpoint phải test cả case allow và case deny**. Bảng của từng đợt chỉ ghi case
allow; case deny làm theo §4 ở cuối file.

---

## 3. Mười hai đợt

| | Module | Request | Function |
| --- | --- | --- | --- |
{{WAVES}}

Thứ tự này **không đổi được tuỳ ý**: ACD tạo kỳ/nhóm/mốc mà mọi module sau dùng; SCH sinh lượt review
mà OBS và TRI cần; EVD phải niêm phong trước khi AI và hồ sơ minh chứng chạy được.

---

