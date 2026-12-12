# TriAssess Backend — Test plan Postman theo từng endpoint

> **File này được SINH RA.** Nguồn là `docs/plans/postman/spec/*.json`; sửa spec rồi chạy
> `node docs/plans/postman/build.mjs`. Sửa trực tiếp file `.md` này sẽ bị ghi đè ở lần sinh sau.
>
> **Cập nhật:** 2026-12-01 · **Phạm vi:** 12/12 module · **{{TOTAL}} request** trên 217 action của
> BE, cộng **{{SETUP_TOTAL}} request** của folder `_SETUP` dựng dữ liệu.
>
> Ba file đi cùng nhau:
>
> | File | Dùng để |
> | --- | --- |
> | `docs/plans/postman/TriAssess.postman_collection.json` | Import vào Postman — token tự gán, mỗi request đã có URL, body mẫu và test script |
> | `docs/plans/postman/TriAssess.postman_environment.json` | Import làm environment — **chỉ** những giá trị bạn tự điền (base URL, email, mật khẩu) |
> | File này | Bảng kiểm từng endpoint: gửi gì, nhận gì, lỗi nào phải thử, ô ✔ để tick |
>
> Kèm theo: `docs/plans/postman/fixtures/*.csv` — hai file import dùng được ngay.
>
> **Khác gì `be-manual-test-plan.md`?** File đó cho *kịch bản nghiệp vụ* theo 12 đợt (test một luồng
> hoàn chỉnh, ~300 ca). File này cho *độ phủ endpoint*: mỗi action của controller một dòng, để trước
> buổi demo bạn biết chắc không endpoint nào chưa từng được gọi.

> ⚠️ **Backend không còn bộ dữ liệu demo (2026-11-30).** `DemoDataSeeder`, khoá `Seed:DemoData` và
> ~70 tài khoản dùng chung mật khẩu `TriAssess@2026` **đã bị xoá khỏi code**. Database mới dựng chỉ
> có **một** tài khoản Admin theo `Seed:FirstAdminEmail`. Mọi dữ liệu khác phải tự tạo qua API —
> §1.4 và folder `_SETUP` là đường đi đầy đủ, kể cả **hai chỗ bắt buộc chạy SQL tay** vì API không
> có đường.

---

## 1. Chạy được trước khi test

### 1.1 Dựng backend

Mọi lệnh dưới đây chạy từ **gốc repo**.

```powershell
copy backend/src/TriAssess.Api/appsettings.Example.json backend/src/TriAssess.Api/appsettings.Development.json
```

Mở `appsettings.Development.json` và điền các khoá sau. File mẫu đã điền sẵn một số:

| Khoá | Việc phải làm |
| --- | --- |
| `Seed:FirstAdminEmail` | **Điền email của bạn.** Đây là tài khoản DUY NHẤT của database mới — xem khung dưới |
| `Seed:FirstAdminPassword` | **Điền một mật khẩu ≥ 10 ký tự có cả chữ và số.** Để trống thì Admin chỉ đăng nhập được bằng Google, và cả collection này không chạy được |
| `Jwt:SigningKey` | **Điền** một chuỗi ≥ 32 ký tự bất kỳ (file mẫu để placeholder `<...>`) |
| `ConnectionStrings:Default` | Để nguyên nếu dùng LocalDB — file mẫu đã có chuỗi chạy được. Chỉ sửa khi SQL Server của bạn ở chỗ khác |
| `Frontend:BaseUrl` | Để nguyên `http://localhost:5173`. **Đừng xoá dòng này** — xem khung thứ hai |

> **`Seed:FirstAdminEmail` chỉ được đọc MỘT LẦN — lúc database chưa có Admin nào.** Seeder thoát
> ngay khi đã tồn tại một dòng `UserRoles` mang role Admin. Khởi động app lúc field còn là
> placeholder `<email-google-cua-ban>@fpt.edu.vn` để lại một Admin **không ai đăng nhập được**, và
> sửa field rồi khởi động lại **không** tạo Admin thứ hai. Chữa bằng một trong hai cách:
> `UPDATE Users SET Email = '<email thật>' WHERE Id = 1`, hoặc xoá database rồi để app dựng lại.
>
> `Seed:FirstAdminPassword` cũng chỉ áp lúc **tạo** tài khoản. Đã lỡ tạo Admin không mật khẩu thì
> đổi bằng `POST /auth/password` sau khi đăng nhập Google, hoặc xoá database dựng lại.

> **`Frontend:BaseUrl` là nguồn DUY NHẤT của URL frontend** (đổi ngày 2026-11-30). Ba thứ **dẫn
> xuất** từ nó khi không khai tường minh, và hai trong ba ảnh hưởng trực tiếp tới collection:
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
> **Nếu bạn đã có `appsettings.Development.json` từ trước**: key cũ `Auth:PasswordResetLinkTemplate`
> đã bị **xoá** khỏi code (còn khai thì bị bỏ qua lặng lẽ), còn `Cors:AllowedOrigins` và
> `Google:AllowedRedirectUris` khai tay vẫn **ghi đè** giá trị dẫn xuất.

```powershell
dotnet run --project backend/src/TriAssess.Api
```

**Không phải chạy `dotnet ef database update`**: ở môi trường Development migration tự chạy lúc khởi
động (`Database:AutoMigrate`, mặc định bật — `DatabaseStartupExtensions`).

> ⚠️ **Lịch sử migration đã được gộp ngày 2026-12-01.** 15 migration cũ bị thay bằng một
> `InitMigration` dựng cả 71 bảng. Database nào đã chạy bản cũ thì `__EFMigrationsHistory` không
> khớp, EF coi là chưa áp và sẽ `CREATE TABLE` lên bảng đã có. **Xoá database rồi để app dựng lại.**

Swagger ở `https://localhost:7209/swagger`. **Cổng của API là 7209 (https) hoặc 5086 (http)** —
`docs/api/README.md` còn ghi `7001`, đó là số cũ; lấy theo `Properties/launchSettings.json`.

### 1.2 Import vào Postman

1. **Import** → chọn cả hai file `.json` trong `docs/plans/postman/`.
2. Góc trên phải chọn environment **TriAssess — Local**.
3. Settings → **SSL certificate verification: OFF** (certificate dev tự ký).
4. Điền ba biến của environment: `baseUrl` (đã có sẵn), `email`, `password` — lấy đúng
   `Seed:FirstAdminEmail` và `Seed:FirstAdminPassword` của bạn.

> **Đã import bản cũ thì XOÁ environment cũ đi.** Bản trước khai `token` ở **cả** environment lẫn
> collection, trong khi script ghi vào collection. Postman giải `{{x}}` theo thứ tự
> local → data → **environment** → collection, nên một biến `token` rỗng ở environment **che** mất
> giá trị script vừa ghi, và mọi request gửi `Authorization: Bearer ` rỗng → `401`, trông y hệt
> token hết hạn. Environment mới **không còn chứa biến nào mà script ghi vào** (`build.mjs` ném lỗi
> ngay lúc build nếu hai danh sách lại trùng tên).

### 1.3 Token tự gán — không phải dán tay vào đâu cả

Đây là phần thay cho việc "lấy token rồi gán vào từng endpoint". Ba mảnh ghép:

| Mảnh | Nằm ở đâu | Làm gì |
| --- | --- | --- |
| **Collection auth** | Collection → tab *Authorization* → `Bearer {{token}}` | Mọi request **thừa hưởng** nó. Request không khai auth riêng thì tự gửi `Authorization: Bearer <token hiện tại>` |
| **Script `Tests` cấp collection** | Collection → tab *Scripts* → *Post-response* | Chạy sau **mọi** response. Thấy `data.accessToken` thì ghi `token`, `refreshToken`, `activeEmail`, `activeRoles`, `userId` và token theo vai |
| **Script `Pre-request` cấp collection** | Collection → tab *Scripts* → *Pre-request* | Chạy trước **mọi** request. Giải JWT đang giữ; còn dưới 60 giây thì tự gọi `/auth/refresh` và ghi lại cặp token mới |

**Đổi tài khoản = đúng hai thao tác:**

1. Sửa `email` và `password` trong environment.
2. Send request **`SET-01`** (`POST /auth/login`).

Từ giây đó mọi request trong cả 13 folder đi bằng tài khoản mới. Console của Postman in một dòng
xác nhận:

```
🔑 Token đã gán cho lecturer01@fpt.edu.vn [Lecturer]
```

**Không cần đăng nhập lại khi token hết hạn.** Access token sống 15 phút (`FR-AUTH-02`); script
pre-request tự xoay vòng bằng `{{refreshToken}}` và in `↻ Access token hết hạn — đang tự refresh…`.
Chỉ khi refresh token cũng hỏng (đã dùng lại, đã bị thu hồi, hoặc đổi mật khẩu) mới phải chạy lại
`SET-01`.

**Token theo vai vẫn được điền tự động.** Script đọc `data.user.roles` của response đăng nhập và ghi
thêm:

| Biến | Điền khi tài khoản vừa đăng nhập có | Dùng để |
| --- | --- | --- |
| `tokenAdmin` | role `Admin` | Test case **deny** của `NFR-05` — gọi một endpoint bằng vai sai mà không phải đăng nhập lại |
| `tokenPm` | role `ProgramManager` | |
| `tokenLecturer` | role `Lecturer` | |
| `tokenStudent` | role `Student` | |
| `tokenCouncil` | email trùng `{{councilEmail}}` | Hội đồng là **phân công**, không phải role — khớp theo email |

Muốn một request cố ý đi bằng vai khác: mở request → tab *Authorization* → đổi từ *Inherit* sang
*Bearer* rồi điền `{{tokenStudent}}`. Đừng sửa `{{token}}` bằng tay — lần đăng nhập sau sẽ ghi đè.

> **Ba biến để biết mình đang là ai**: `activeEmail`, `activeRoles`, `userId`. Khi một endpoint trả
> `403` mà bạn không hiểu vì sao, nhìn `activeRoles` trước — gần như lúc nào cũng là token của vai
> khác còn sót lại, hoặc role vừa cấp mà **chưa đăng nhập lại** (role nằm trong claim của JWT, không
> tra lại database mỗi request).

### 1.4 Dựng dữ liệu từ database TRỐNG

Backend chỉ còn seed năm thứ, và không thứ nào là dữ liệu nghiệp vụ:

| Seed còn lại | Nội dung |
| --- | --- |
| 4 `Roles` | `Admin` · `ProgramManager` · `Lecturer` · `Student` (`HasData` trong migration) |
| Thông báo xử lý dữ liệu **v1** | **Bản nháp** — năm mục đều mở đầu `[BẢN NHÁP do hệ thống seed — Admin phải thay trước pilot]` |
| Khoá cấu hình `ai.enabled` | `SystemSettingCatalog` |
| **Một** Admin | Theo `Seed:FirstAdminEmail` (`BR-20`) |
| 3 khung đánh giá | `SE-REVIEW-1 v1` (12 nhận định) · `SE-REVIEW-2 v1` (13) · `SE-COMMITTEE-1.1 v1` (25) — **ở trạng thái `Draft`, chưa publish** |

Không có kỳ, mốc, nhóm, giảng viên, sinh viên nào. Chạy folder **`_SETUP`** từ trên xuống để dựng;
bảng đầy đủ ở ngay dưới phần này.

**Hai chỗ API không có đường, bắt buộc chạy SQL tay.** Cả hai là hệ quả của `BR-06` (không tự đăng
ký) + `BR-20` (tài khoản chỉ đến từ import), không phải thiếu sót:

| # | Vòng lặp | Câu SQL mở khoá |
| --- | --- | --- |
| 1 | Tạo kỳ cần `ProgramManager` → cấp `ProgramManager` cần **hồ sơ giảng viên** → hồ sơ giảng viên chỉ do **import** tạo → import cần một **kỳ** | `INSERT INTO Lecturers (UserId, LecturerCode, Department, CreatedAt, UpdatedAt) VALUES (1, 'ADMIN01', N'SE', SYSUTCDATETIME(), SYSUTCDATETIME());` |
| 2 | Tài khoản import **không có mật khẩu**, và `/auth/password/forgot` thoát im lặng khi `!user.HasPassword` → không có link nào trong log → chỉ đăng nhập được bằng Google | `UPDATE u SET u.PasswordHash = (SELECT PasswordHash FROM Users WHERE Id = 1), u.PasswordSetAt = SYSUTCDATETIME() FROM Users u WHERE u.PasswordHash IS NULL;` |

Câu thứ hai cho **mọi** tài khoản dùng chung đúng mật khẩu `Seed:FirstAdminPassword` của bạn — hash
là PBKDF2-HMAC-SHA512 với salt nằm trong chính chuỗi hash, nên copy cả chuỗi là `Verify` đúng. Chạy
lại nó sau **mỗi lần import** để các tài khoản mới cũng đăng nhập được. **Chỉ làm ở máy dev.**

Sau khi có mật khẩu, mỗi tài khoản vẫn phải **tự xác nhận thông báo** (`SET-04`) trước khi gọi được
bất cứ endpoint nào ngoài `/auth/*` và `/privacy-notice/*` — nếu không thì
`403 PRIVACY_NOTICE_REQUIRED`.

**Thứ tự dựng đủ dữ liệu cho cả 12 đợt:**

```
_SETUP  → Admin kiêm PM, kỳ, giảng viên, nhóm, sinh viên
đợt 4   → FWK: sửa ngưỡng rồi PUBLISH một khung (mốc bắt buộc trỏ tới khung đã Published)
đợt 2   → ACD-16…24: tạo chuỗi mốc của kỳ
đợt 5   → SCH: slot, xếp lịch, hội đồng, công bố lịch
đợt 6   → EVD: nộp minh chứng, niêm phong
đợt 7–11→ OBS → ANL → AI → TRI → RPT
```

Đợt 0 (AUTH), 1 (USR) và 3 (REG) chạy xen vào lúc nào cũng được sau `_SETUP`.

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
(`/file`, `/export`) **không** có envelope. Mỗi request trong collection đã có sẵn test kiểm status
code; request 2xx kiểm thêm envelope, request cố ý mong lỗi kiểm thêm đúng `code`.

### 2.1 Ba mã 403 — ba lớp phân quyền của `NFR-05`

Mỗi endpoint có phân công phải trả đúng mã, **đừng gộp**:

| `code` | Nghĩa | Cách tạo ra để test |
| --- | --- | --- |
| `FORBIDDEN_ROLE` | Thiếu role tài khoản | Gọi endpoint của PM bằng `{{tokenStudent}}` |
| `FORBIDDEN_ASSIGNMENT` | Đúng role nhưng không được phân công nhóm/lượt này | Gọi endpoint của nhóm A bằng token GVHD của nhóm B |
| `FORBIDDEN_BEFORE_JUDGMENT_LOCK` | Đúng cả hai, nhưng hội đồng chưa `lock-judgments` (`BR-31`) | Gọi `ANL-03`, `AI-04` bằng `{{tokenCouncil}}` trước khi khoá |

Hai mã 403 nữa không thuộc `NFR-05` nhưng hay gặp hơn cả ba mã trên khi test trên DB mới:
`PRIVACY_NOTICE_REQUIRED` (chưa chạy `SET-04` cho tài khoản đó) và `ACCOUNT_INACTIVE`.

`NFR-05` yêu cầu **mỗi endpoint phải test cả case allow và case deny**. Bảng của từng đợt chỉ ghi case
allow; case deny làm theo §4 ở cuối file.

---

## 3. Mười hai đợt

| | Module | Request | Function |
| --- | --- | --- | --- |
{{WAVES}}

Thứ tự này **không đổi được tuỳ ý**: ACD tạo kỳ/nhóm/mốc mà mọi module sau dùng; SCH sinh lượt review
mà OBS và TRI cần; EVD phải niêm phong trước khi AI và hồ sơ minh chứng chạy được. Trên database
trống còn một ràng buộc nữa — mốc của ACD cần một khung đã `Published` của FWK, nên đợt 4 phải chen
vào giữa đợt 2 (xem §1.4).

---
