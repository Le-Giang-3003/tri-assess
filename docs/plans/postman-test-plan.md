# TriAssess Backend — Test plan Postman theo từng endpoint

> **File này được SINH RA.** Nguồn là `docs/plans/postman/spec/*.json`; sửa spec rồi chạy
> `node docs/plans/postman/build.mjs`. Sửa trực tiếp file `.md` này sẽ bị ghi đè ở lần sinh sau.
>
> **Cập nhật:** 2026-12-01 · **Phạm vi:** 12/12 module · **222 request** trên 217 action của
> BE, cộng **14 request** của folder `_SETUP` dựng dữ liệu.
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
| Đợt 0 | **AUTH** — Xác thực | 14 | FR-AUTH-01…06 |
| Đợt 1 | **USR** — Người dùng, quyền, cấu hình | 25 | FR-USR-01…06 |
| Đợt 2 | **ACD** — Thiết lập học vụ | 28 | FR-ACD-01…09 |
| Đợt 3 | **REG** — Phạm vi và truy vết | 20 | FR-REG-01…10 |
| Đợt 4 | **FWK** — Khung đánh giá | 18 | FR-FWK-01…05, 07 (FR-FWK-06 là seeder, không có endpoint) |
| Đợt 5 | **SCH** — Xếp lịch | 27 | FR-SCH-01…13 |
| Đợt 6 | **EVD** — Minh chứng | 11 | FR-EVD-01…04, 06…08 (FR-EVD-05 là job nền 5 phút, không có endpoint) |
| Đợt 7 | **OBS** — Ghi nhận của các nguồn | 26 | FR-OBS-01…11 |
| Đợt 8 | **ANL** — Analytics Engine | 5 | FR-ANL-01…04 |
| Đợt 9 | **AI** — AI Assessment Service | 9 | FR-AI-01…05 |
| Đợt 10 | **TRI** — Đối chiếu ba nguồn và quyết định | 25 | FR-TRI-01…14 |
| Đợt 11 | **RPT** — Báo cáo và thông báo | 14 | FR-RPT-01…05 |

Thứ tự này **không đổi được tuỳ ý**: ACD tạo kỳ/nhóm/mốc mà mọi module sau dùng; SCH sinh lượt review
mà OBS và TRI cần; EVD phải niêm phong trước khi AI và hồ sơ minh chứng chạy được. Trên database
trống còn một ràng buộc nữa — mốc của ACD cần một khung đã `Published` của FWK, nên đợt 4 phải chen
vào giữa đợt 2 (xem §1.4).

---

## Folder `_SETUP` — Dựng dữ liệu từ database TRỐNG

| | |
| --- | --- |
| Function | FR-AUTH-04 · FR-USR-01, 05 · FR-ACD-01, 02, 03, 06 |
| Số request | **14** |
| Hợp đồng đầy đủ | [`docs/api/acd.md`](../api/acd.md) |
| Điều kiện trước | Backend đang chạy, database vừa được dựng từ `InitMigration`, `Seed:FirstAdminEmail` và `Seed:FirstAdminPassword` đã khai trong `appsettings.Development.json`. Điền `email` = `adminEmail` = email Admin của bạn, `password` = `Seed:FirstAdminPassword`, rồi chạy folder này từ trên xuống. |

**Backend KHÔNG còn `DemoDataSeeder` (2026-11-30).** Database mới chỉ có: 4 `Roles`, thông báo xử lý dữ liệu **v1 bản nháp**, khoá `ai.enabled`, **một** Admin theo `Seed:FirstAdminEmail`, và 3 khung đánh giá ở trạng thái `Draft`. Không có kỳ, không có nhóm, không có giảng viên, không có sinh viên — 11 module sau **không có gì để test** cho tới khi folder này chạy xong.

**Hai chỗ bắt buộc phải chạy SQL tay**, vì API không có đường đi (xem `SET-05` và `SET-14`). Đó là hệ quả của `BR-06` (không tự đăng ký) + `BR-20` (tài khoản chỉ đến từ import), không phải lỗi.

| Mã | Endpoint | Quyền | Gửi gì | Nhận gì | Lỗi cần thử | ✔ |
| --- | --- | --- | --- | --- | --- | --- |
| SET-01 | `POST /auth/login` | public | `email` = {{email}}, `password` = {{password}} | `200` AuthSession { accessToken, expiresIn 900, refreshToken, user { id, email, roles[], isFirstSignIn }, privacyNotice } | 401 INVALID_CREDENTIALS · 423 ACCOUNT_LOCKED (sai 5 lần) · 429 RATE_LIMITED (>30/phút/IP) | ☐ |
| SET-02 | `GET /auth/me` | any | Không có tham số | `200` Me { user, roles[], student, lecturer, assignments { teams[], supervisedTeams[], councilMemberships[] }, privacyNotice } | 403 ACCOUNT_INACTIVE · 403 PRIVACY_NOTICE_REQUIRED | ☐ |
| SET-03 | `GET /privacy-notice/current` | any — **không** bị màn chặn | Không có tham số | `200` CurrentPrivacyNotice { version, effectiveAt, contentMarkdown, acknowledgedVersion, acknowledgementRequired, researchConsent, upcoming } | — (chỉ mã dùng chung) | ☐ |
| SET-04 | `POST /privacy-notice/acknowledge` | any +self — **không** bị màn chặn | `version` (bắt buộc — bản hiện hành hoặc bản sắp hiệu lực), `researchConsent` (mặc định `false`) | `201` `{ version, acknowledgedAt, researchConsent }` | 400 NOTICE_VERSION_MISMATCH kèm `currentVersion` | ☐ |
| SET-05 | `PUT /users/{{userId}}/roles/ProgramManager` | Admin | path `id` = {{userId}} (chính Admin), path `role` = `ProgramManager`. Không có body | `400` ProblemDetails `code: PROGRAM_MANAGER_REQUIRES_LECTURER` | 400 ROLE_NOT_GRANTABLE (thử `role = Lecturer` hoặc `Student`) · 400 ADMIN_NOT_ALLOWED_FOR_STUDENT · 404 NOT_FOUND | ☐ |
| SET-06 | `PUT /users/{{userId}}/roles/ProgramManager` | Admin | Như trên, sau khi đã có dòng `Lecturers` cho {{userId}} | `200` `{ userId, roles: ["Admin", "ProgramManager"] }` | 400 PROGRAM_MANAGER_REQUIRES_LECTURER (chưa chạy SQL ở SET-05) | ☐ |
| SET-07 | `POST /auth/login` | public | `email` = {{email}}, `password` = {{password}} | `200` AuthSession với `user.roles` = ["Admin", "ProgramManager"] | 401 INVALID_CREDENTIALS | ☐ |
| SET-08 | `POST /terms` | ProgramManager | `code` ≤ 10 chỉ chữ+số (server đổi chữ hoa), `name` ≤ 100 — bắt buộc; `startDate`, `endDate` (sau `startDate`) — tuỳ chọn; `baselineDeadline` (nằm trong khoảng kỳ nếu kỳ có khai ngày), `status` (mặc định `Upcoming`) | `201` Term mới, **đã tự tạo 7 phần OGA** theo syllabus (FR-ACD-07) | 409 TERM_CODE_TAKEN · 400 BASELINE_DEADLINE_OUTSIDE_TERM · 403 FORBIDDEN_ROLE (token chưa có PM — chạy SET-07) | ☐ |
| SET-09 | `POST /terms/{{termId}}/imports/lecturers` | Admin \| ProgramManager | `multipart/form-data`, **một file ở field `file`**, `.xlsx` hoặc `.csv`, ≤ 50 MB. Cột bắt buộc: `email`, `lecturerCode`, `fullName`; tuỳ chọn `department` | `202` ImportBatch ở `Processing` { id, importType: LecturerList, totalRows: 0, errors: [] } | 400 IMPORT_FILE_REQUIRED · 415 UNSUPPORTED_MEDIA_TYPE (gửi `.txt`) · 413 PAYLOAD_TOO_LARGE | ☐ |
| SET-10 | `GET /terms/{{termId}}/imports` | Admin \| ProgramManager | path `id` = {{termId}} | `200` ImportBatch[] mới nhất trước: { id, importType, status, totalRows, succeededRows, failedRows, errors[] { rowNumber, column, code, message } } | 404 NOT_FOUND | ☐ |
| SET-11 | `POST /terms/{{termId}}/imports/teams` | ProgramManager | `multipart/form-data` field `file`. **Một dòng = một sinh viên**; cột bắt buộc `projectCode`, `nameEn`, `studentEmail`, `studentCode`, `studentFullName`, `isLeader`; tuỳ chọn `nameVi`, `description`, `major`, `cohort`, `supervisorEmail`, `secondSupervisorEmail` | `202` ImportBatch ở `Processing`, `importType: TeamList` | 400 IMPORT_FILE_REQUIRED · 415 UNSUPPORTED_MEDIA_TYPE · 413 PAYLOAD_TOO_LARGE | ☐ |
| SET-12 | `GET /terms/{{termId}}/teams` | ProgramManager | query `q`, `status`, `missingLeader`, `missingSupervisor`, `sort`, `page`, `pageSize` | `200` TeamListItem[] { id, projectCode, nameEn, status, memberCount, supervisorCount, leaderStudentCode } + `meta.pagination` | — (chỉ mã dùng chung) | ☐ |
| SET-13 | `GET /people-lookup` | ProgramManager | query `q` **bắt buộc** ≤ 100 (họ tên, email hoặc mã hồ sơ), `kind` (`Student`\|`Lecturer`) | `200` `{ id, fullName, email, code }[]` — tối đa **10** tài khoản đang hoạt động | 400 VALIDATION_FAILED (thiếu `q`) | ☐ |
| SET-14 | `POST /auth/password/forgot` | public | `email` — định dạng email | `202` `{ message }` — **luôn `202`** dù email có tồn tại hay không, dù có gửi thư hay không | 429 RATE_LIMITED (>20/giờ/IP) | ☐ |

**Sau folder này bạn có:** một Admin kiêm ProgramManager, một kỳ, danh sách giảng viên, danh sách nhóm + sinh viên, và `termId` / `teamId` / `studentId` / `lecturerId` đã nằm trong biến collection. Đợt 0 (AUTH) trở đi chạy được.

**Mốc đánh giá thì chưa có** — tạo ở `ACD-16`…`ACD-24` (đợt 2), và chúng cần một khung `Published`, tức phải qua đợt 4 (FWK) trước. Thứ tự thật khi dựng từ trống: `_SETUP` → ACD (kỳ, nhóm) → FWK (publish khung) → ACD (mốc) → SCH → EVD → OBS → ANL → AI → TRI → RPT.

---

## Đợt 0 — AUTH · Xác thực

| | |
| --- | --- |
| Function | FR-AUTH-01…06 |
| Số request | **14** |
| Hợp đồng đầy đủ | [`docs/api/auth.md`](../api/auth.md) |
| Điều kiện trước | Backend đang chạy. `AUTH-01` chạy được ngay với Admin đầu tiên; `AUTH-02`…`05` cần folder `_SETUP` đã chạy xong (DB trống chỉ có MỘT tài khoản) và hai câu SQL ở `SET-05`, `SET-14`. |

**Năm request đầu phải chạy trước mọi thứ khác**: chúng đăng nhập năm vai và tự lưu token vào biến environment. Mọi endpoint của 11 module sau đều lấy token từ đó.

Module này **không bị** màn chặn `PRIVACY_NOTICE_REQUIRED`, nên đăng nhập được cả với tài khoản chưa xác nhận thông báo.

| Mã | Endpoint | Quyền | Gửi gì | Nhận gì | Lỗi cần thử | ✔ |
| --- | --- | --- | --- | --- | --- | --- |
| AUTH-01 | `POST /auth/login` | public | `email` = {{adminEmail}}, `password` = {{password}} | `200` AuthSession { accessToken, expiresIn 900, refreshToken, user.roles = ["Admin"], privacyNotice } | 401 INVALID_CREDENTIALS · 423 ACCOUNT_LOCKED (sai 5 lần) · 429 RATE_LIMITED (>30/phút/IP) | ☐ |
| AUTH-02 | `POST /auth/login` | public | `email` = {{pmEmail}}, `password` = {{password}} | `200` AuthSession, `user.roles` = ["Lecturer","ProgramManager"] | 401 INVALID_CREDENTIALS | ☐ |
| AUTH-03 | `POST /auth/login` | public | `email` = {{lecturerEmail}}, `password` = {{password}} | `200` AuthSession, `user.roles` = ["Lecturer"] | 401 INVALID_CREDENTIALS | ☐ |
| AUTH-04 | `POST /auth/login` | public | `email` = {{councilEmail}}, `password` = {{password}} | `200` AuthSession, `user.roles` = ["Lecturer"] | 401 INVALID_CREDENTIALS | ☐ |
| AUTH-05 | `POST /auth/login` | public | `email` = {{studentEmail}}, `password` = {{password}} | `200` AuthSession, `user.roles` = ["Student"], `user.isFirstSignIn` = false | 401 INVALID_CREDENTIALS | ☐ |
| AUTH-06 | `GET /auth/me` | any | Không có body, không có query | `200` Me { user, roles[], student, lecturer, assignments { teams[], supervisedTeams[], councilMemberships[] }, privacyNotice } | 403 ACCOUNT_INACTIVE · 403 PRIVACY_NOTICE_REQUIRED | ☐ |
| AUTH-07 | `POST /auth/refresh` | public (refresh token là bằng chứng) | `refreshToken` = {{refreshToken}} — token MỚI NHẤT đang giữ | `200` AuthSession mới; `user.isFirstSignIn` luôn `false` | 401 REFRESH_TOKEN_INVALID · 401 REFRESH_TOKEN_REUSED | ☐ |
| AUTH-08 | `GET /auth/google/start` | public | query `redirectUri` (bắt buộc) — phải trùng **chính xác** một URL trong allow-list, mặc định là `Frontend:BaseUrl` + `Frontend:OAuthCallbackPath` = `http://localhost:5173/auth/callback` | `200` GoogleStart { authorizationUrl, state, expiresAt (10 phút) } | 400 REDIRECT_URI_NOT_ALLOWED | ☐ |
| AUTH-09 | `POST /auth/google/callback` | public | `code`, `state`, `redirectUri` — cả ba bắt buộc | `200` AuthSession | 400 INVALID_STATE · 400 GOOGLE_EXCHANGE_FAILED · 403 ACCOUNT_NOT_PROVISIONED · 403 ACCOUNT_INACTIVE · 503 DEPENDENCY_UNAVAILABLE | ☐ |
| AUTH-10 | `POST /auth/login` | public | `email` tồn tại nhưng `password` sai; rồi `email` không tồn tại | `401` ProblemDetails `code: INVALID_CREDENTIALS`, `title` **giống hệt nhau** ở cả hai trường hợp | 401 INVALID_CREDENTIALS · 423 ACCOUNT_LOCKED kèm `lockoutEndAt` sau 5 lần sai | ☐ |
| AUTH-11 | `POST /auth/password` | any +self | `currentPassword` (bắt buộc khi `me.user.hasPassword = true`), `newPassword` ≥ 10 ký tự có cả chữ và số | `204` `204` không body. Mọi phiên KHÁC của người đó bị đăng xuất | 400 CURRENT_PASSWORD_REQUIRED · 401 INVALID_CREDENTIALS · 400 VALIDATION_FAILED kèm `errors.newPassword` | ☐ |
| AUTH-12 | `POST /auth/password/forgot` | public | `email` — định dạng email | `202` `{ message }` — **luôn `202`** dù email có tồn tại hay không | 429 RATE_LIMITED (>20/giờ/IP) | ☐ |
| AUTH-13 | `POST /auth/password/reset` | public | `token` (từ link trong email/log, hiệu lực 30 phút, dùng một lần), `newPassword` | `204` `204`. **Mọi** phiên của người đó bị đăng xuất | 400 RESET_TOKEN_INVALID (sai / hết hạn / đã dùng — cố ý không phân biệt) | ☐ |
| AUTH-14 | `POST /auth/logout` | any +self — gọi được cả khi tài khoản vừa bị vô hiệu hoá | query `allSessions` (mặc định `false`); body tuỳ chọn `refreshToken` | `204` `204`. Idempotent — gọi lại nhiều lần vẫn `204` | — (không có mã riêng) | ☐ |

**Đăng nhập Google (`AUTH-08`, `AUTH-09`) không test trọn vẹn được bằng Postman** nếu chưa khai `Google:ClientId` / `ClientSecret`, và `callback` cần `code` thật từ trình duyệt. Đường mật khẩu dự phòng (`AUTH-01`…`05`) là đường test của cả bộ.

**Chạy `AUTH-14` (logout) cuối cùng** — nó thu hồi refresh token của phiên đang dùng.

---

## Đợt 1 — USR · Người dùng, quyền, cấu hình

| | |
| --- | --- |
| Function | FR-USR-01…06 |
| Số request | **25** |
| Hợp đồng đầy đủ | [`docs/api/usr.md`](../api/usr.md) |
| Điều kiện trước | Đã có `tokenAdmin` (AUTH-01) và `tokenStudent` (AUTH-05). |

**Không có API tạo / sửa hồ sơ / xoá người dùng** — tài khoản chỉ đến từ import ở ACD. Mọi endpoint ở đây đi qua màn chặn `PRIVACY_NOTICE_REQUIRED` **trừ** `USR-11` và `USR-12`.

Danh mục khoá cấu hình (`USR-23`…`25`) là danh mục **ĐÓNG**: không có đường tạo khoá mới qua API.

| Mã | Endpoint | Quyền | Gửi gì | Nhận gì | Lỗi cần thử | ✔ |
| --- | --- | --- | --- | --- | --- | --- |
| USR-01 | `GET /users` | Admin | query `q` ≤ 100 (email/họ tên/mã SV/mã GV), `role`, `isActive`, `gitHubUsername` (khớp chính xác), `sort` (`email`\|`fullName`\|`lastLoginAt`\|`createdAt`, `-` = giảm), `page`, `pageSize` 1–200 | `200` UserListItem[] + `meta.pagination` { page, pageSize, totalItems, totalPages } | — (chỉ mã dùng chung) | ☐ |
| USR-02 | `GET /users/{{userId}}` | Admin | path `id` | `200` UserDetail { roles[] kèm `managedBy`, student, lecturer, hasPassword, googleLinked, lockoutEndAt, privacyNotice, assignments, createdAt } | 404 NOT_FOUND | ☐ |
| USR-03 | `PUT /users/{{userId}}/roles/ProgramManager` | Admin | **Không có body.** path `role` chỉ nhận `Admin` hoặc `ProgramManager` | `200` UserRoles { userId, roles[] } — tập role SAU thao tác | 400 ROLE_NOT_GRANTABLE (`Lecturer`/`Student`) · 400 PROGRAM_MANAGER_REQUIRES_LECTURER · 400 ADMIN_NOT_ALLOWED_FOR_STUDENT | ☐ |
| USR-04 | `DELETE /users/{{userId}}/roles/ProgramManager` | Admin | Không có body | `200` UserRoles — tập role sau thao tác | 409 LAST_ACTIVE_ADMIN (thu hồi `Admin` của Admin cuối cùng, kể cả tự thu hồi) · 400 ROLE_NOT_GRANTABLE | ☐ |
| USR-05 | `POST /users/{{userId}}/deactivate` | Admin | Không có body. Idempotent | `200` UserActivation { userId, isActive: false, revokedSessionCount, activeAssignments } | 409 LAST_ACTIVE_ADMIN | ☐ |
| USR-06 | `POST /users/{{userId}}/activate` | Admin | Không có body. Idempotent | `200` UserActivation { isActive: true, revokedSessionCount: 0, activeAssignments: rỗng } | — (chỉ mã dùng chung) | ☐ |
| USR-07 | `POST /users/{{userId}}/github-username/release` | Admin | `reason` 1–500 ký tự, không chỉ khoảng trắng | `200` `{ userId, releasedGitHubUsername }` | 409 GITHUB_USERNAME_NOT_SET · 404 NOT_FOUND (không phải sinh viên) | ☐ |
| USR-08 | `GET /audit-logs` | Admin | query `fromAt` **bắt buộc**, `toAt` **bắt buộc** (sau `fromAt`, khoảng ≤ **31 ngày**), `userId`, `entityType`, `entityId` (cần đi kèm `entityType`), `action` | `200` AuditLogItem[] luôn **mới nhất trước** (không có `sort`) + `meta.pagination` | 400 VALIDATION_FAILED (thiếu `fromAt`/`toAt`, hoặc khoảng > 31 ngày) | ☐ |
| USR-09 | `PUT /me/github-username` | Student +self | `gitHubUsername` 1–39 ký tự; chỉ chữ/số/gạch nối; không bắt đầu hay kết thúc bằng gạch nối; không có hai gạch nối liền nhau | `200` `{ gitHubUsername }` — giá trị đã lưu, **chữ thường** | 409 GITHUB_USERNAME_TAKEN (không nói là ai đang giữ) | ☐ |
| USR-10 | `PUT /me/research-consent` | any +self | `researchConsent` bool (bắt buộc) | `200` `{ version, researchConsent }` — cập nhật lần xác nhận gần nhất | — (chỉ mã dùng chung) | ☐ |
| USR-11 | `GET /privacy-notice/current` | any — **không** bị màn chặn | Không có tham số | `200` CurrentPrivacyNotice { version, effectiveAt, contentMarkdown, acknowledgedVersion, acknowledgementRequired, researchConsent, upcoming } | — (chỉ mã dùng chung) | ☐ |
| USR-12 | `POST /privacy-notice/acknowledge` | any +self — **không** bị màn chặn | `version` (bắt buộc — bản **hiện hành** hoặc bản **sắp hiệu lực**), `researchConsent` (mặc định `false`) | `201` `{ version, acknowledgedAt, researchConsent }` | 400 NOTICE_VERSION_MISMATCH kèm `currentVersion` | ☐ |
| USR-13 | `GET /privacy-notice/versions` | Admin | Không có tham số | `200` PrivacyNoticeVersionSummary[] mới nhất trước, **không phân trang** (`meta.pagination = null`) | — (chỉ mã dùng chung) | ☐ |
| USR-14 | `GET /privacy-notice/versions/1` | Admin | path `version` (số phiên bản, không phải id) | `200` PrivacyNoticeVersionDetail — summary + `dataCollected`, `purposes`, `retention`, `llmDisclosure`, `contact`, `contentMarkdown` | 404 NOT_FOUND | ☐ |
| USR-15 | `POST /privacy-notice/versions` | Admin | Năm mục văn bản bắt buộc: `dataCollected` ≤ 2000, `purposes` ≤ 2000, `retention` ≤ 1000, `llmDisclosure` ≤ 2000, `contact` ≤ 500; `effectiveAt` tuỳ chọn (không được ở quá khứ) | `201` PrivacyNoticeVersionDetail, `status` = `Current` (hiệu lực ngay) hoặc `Pending` | 409 PRIVACY_NOTICE_PENDING_EXISTS | ☐ |
| USR-16 | `POST /privacy-notice/versions/2/withdraw` | Admin | Không có body. path `version` là bản vừa đăng ở USR-15 | `200` PrivacyNoticeVersionDetail với `status = Withdrawn`. Gọi lại trên bản đã rút vẫn `200` | 409 PRIVACY_NOTICE_ALREADY_EFFECTIVE (bản đã `Current`/`Superseded`) | ☐ |
| USR-17 | `GET /privacy-notice/acknowledgements` | Admin | query `version` (mặc định bản hiện hành), `acknowledged` (mặc định `false` = **những người đang bị chặn**), `role`, `q` | `200` `data` là **object** (không phải mảng): `{ version, acknowledgedCount, notAcknowledgedCount, items[] }`; phần đếm trang vẫn ở `meta.pagination` | — (chỉ mã dùng chung) | ☐ |
| USR-18 | `POST /reports/permission` | Admin | `format` **bắt buộc** (`Xlsx`\|`Csv`), `termId`, `roundId`, `teamId`, `role` — các bộ lọc lấy **giao** | `202` PermissionReportExport ở `Queued` { id, status, format, bộ lọc đã dùng, fileName: null } | 400 VALIDATION_FAILED (`format` sai giá trị, id ≤ 0) · 404 NOT_FOUND (kỳ/mốc/nhóm không tồn tại) | ☐ |
| USR-19 | `GET /reports/permission` | Admin | query `page`, `pageSize` | `200` PermissionReportExport[] mới nhất trước + `meta.pagination` | — (chỉ mã dùng chung) | ☐ |
| USR-20 | `GET /reports/permission/{{reportId}}` | Admin | path `id` | `200` PermissionReportExport; poll tới khi `status` = `Succeeded` (có `fileName`) hoặc `Failed` (có `errorMessage`) | 404 NOT_FOUND (id không phải lần xuất báo cáo phân quyền) | ☐ |
| USR-21 | `GET /reports/permission/{{reportId}}/file` | Admin | path `id` | `200` **File** `.xlsx` (3 sheet: Phân quyền · Xung đột · Thông tin) hoặc `.csv` (UTF-8 có BOM). **Không có envelope** | 409 REPORT_NOT_READY kèm `currentStatus` · 409 REPORT_FAILED · 404 NOT_FOUND | ☐ |
| USR-22 | `GET /reports/permission/conflicts` | Admin \| ProgramManager | query `termId`, `roundId`, `teamId` — **phải có ít nhất một** | `200` PermissionConflict[]; rỗng = không phát hiện xung đột nào. Bốn `type`: `SupervisorOnOwnCouncil` · `CouncilRoleCountMismatch` · `TeamLeaderCountInvalid` · `InactiveUserWithAssignment` | 400 VALIDATION_FAILED (không gửi bộ lọc nào — `errors.roundId`) · 404 NOT_FOUND | ☐ |
| USR-23 | `GET /settings` | Admin | Không có tham số | `200` SystemSetting[] { key, value, valueType, description, isRequired, isStored, updatedByUserId, updatedAt } | — (chỉ mã dùng chung) | ☐ |
| USR-24 | `GET /settings/ai.enabled` | Admin | path `key` | `200` SystemSetting | 404 SETTING_NOT_FOUND | ☐ |
| USR-25 | `PUT /settings/ai.enabled` | Admin | `value` là **chuỗi**; server kiểm và **chuẩn hoá** theo `valueType` (`True`/`true`/`TRUE` đều hợp lệ nhưng chỉ lưu `"true"`) | `200` SystemSetting với `value` đã chuẩn hoá, `isStored = true` | 404 SETTING_NOT_FOUND · 400 SETTING_VALUE_INVALID kèm `extensions.settingValueType` | ☐ |

**Thứ tự có ràng buộc:** chạy `USR-05` (deactivate) rồi **phải** chạy `USR-06` (activate) để trả tài khoản về trạng thái cũ, nếu không các đợt sau sẽ gặp `403 ACCOUNT_INACTIVE` bất ngờ. Đừng deactivate Admin cuối cùng — `409 LAST_ACTIVE_ADMIN`.

---

## Đợt 2 — ACD · Thiết lập học vụ

| | |
| --- | --- |
| Function | FR-ACD-01…09 |
| Số request | **28** |
| Hợp đồng đầy đủ | [`docs/api/acd.md`](../api/acd.md) |
| Điều kiện trước | Đã có `tokenPm`, `tokenAdmin`, `tokenStudent`. Chạy `ACD-01` trước để điền `termId`, rồi `ACD-11`/`ACD-16` để điền `teamId`/`roundId`. |

Kỳ · phần OGA · import · nhóm · chuỗi mốc là **cấu hình nghiệp vụ** → `ProgramManager`. Ngoại lệ: import giảng viên và xem lịch sử import thì `Admin` cũng làm được. Các endpoint **đọc** kỳ, mốc, phần OGA và một nhóm mở cho mọi người đã đăng nhập.

| Mã | Endpoint | Quyền | Gửi gì | Nhận gì | Lỗi cần thử | ✔ |
| --- | --- | --- | --- | --- | --- | --- |
| ACD-01 | `GET /terms` | any | query `q` (mã + tên kỳ), `status` (`Upcoming`\|`Active`\|`Closed`), `sort` (`code`\|`name`\|`startDate`, `-` = giảm), `page`, `pageSize` | `200` Term[] { id, code, name, startDate, endDate, baselineDeadline, aiEnabled, status, teamCount, roundCount } + `meta.pagination` | — (chỉ mã dùng chung) | ☐ |
| ACD-02 | `GET /terms/{{termId}}` | any | path `id` | `200` Term. `teamCount > 0` → ẩn nút xoá kỳ; `roundCount > 0` → kỳ không làm đích clone được | 404 NOT_FOUND | ☐ |
| ACD-03 | `POST /terms` | ProgramManager | `code` ≤ 10 chỉ chữ+số (server đổi chữ hoa), `name` ≤ 100 — bắt buộc; `startDate`, `endDate` (sau `startDate`) — tuỳ chọn; `baselineDeadline` (nằm trong khoảng kỳ nếu kỳ có khai ngày), `status` (mặc định `Upcoming`) | `201` Term mới, **đã tự tạo 7 phần OGA** theo syllabus | 409 TERM_CODE_TAKEN · 400 BASELINE_DEADLINE_OUTSIDE_TERM | ☐ |
| ACD-04 | `PATCH /terms/{{termId}}` | ProgramManager | Field không gửi hoặc `null` = **không đổi**: `name`, `startDate`, `endDate`, `baselineDeadline`, `clearBaselineDeadline` (không gửi cùng `baselineDeadline`), `status` | `200` Term đã cập nhật | 400 BASELINE_DEADLINE_OUTSIDE_TERM | ☐ |
| ACD-05 | `DELETE /terms/{{targetTermId}}` | ProgramManager | path `id` | `204` `204` không body | 409 TERM_HAS_TEAMS kèm `teamCount` | ☐ |
| ACD-06 | `GET /terms/{{termId}}/oga-components` | any | path `id` | `200` OgaComponentSet { termId, components[] (reportNo 1–7, name, weightPercent, minPartScore), totalWeightPercent = 100, isLocked, ogaScoreCount } | 404 NOT_FOUND | ☐ |
| ACD-07 | `PUT /terms/{{termId}}/oga-components` | ProgramManager | `components[]` ≥ 1 phần, mỗi `reportNo` (1–7) một lần, **tổng `weightPercent` = 100**; `minPartScore` 0–10 (bỏ trống = `2`) | `200` OgaComponentSet | 400 OGA_WEIGHT_SUM_INVALID kèm `actualSum` · 423 OGA_COMPONENTS_LOCKED kèm `ogaScoreCount` | ☐ |
| ACD-08 | `POST /terms/{{termId}}/imports/lecturers` | Admin \| ProgramManager | `multipart/form-data`, **một file ở field `file`**, `.xlsx` hoặc `.csv`, ≤ 50 MB. Cột bắt buộc: `email`, `lecturerCode`, `fullName`; tuỳ chọn `department` | `202` ImportBatch ở `Processing` { id, importType: LecturerList, totalRows: 0, errors: [] } | 400 IMPORT_FILE_REQUIRED · 415 UNSUPPORTED_MEDIA_TYPE · 413 PAYLOAD_TOO_LARGE | ☐ |
| ACD-09 | `POST /terms/{{termId}}/imports/teams` | ProgramManager | `multipart/form-data` field `file`. **Một dòng = một sinh viên**; cột bắt buộc `projectCode`, `nameEn`, `studentEmail`, `studentCode`, `studentFullName`, `isLeader`; tuỳ chọn `nameVi`, `description`, `major`, `cohort`, `supervisorEmail`, `secondSupervisorEmail` | `202` ImportBatch ở `Processing`, `importType: TeamList` | 400 IMPORT_FILE_REQUIRED · 415 UNSUPPORTED_MEDIA_TYPE · 413 PAYLOAD_TOO_LARGE | ☐ |
| ACD-10 | `GET /import-batches/{{importBatchId}}` | Admin \| ProgramManager | path `id` | `200` ImportBatch { status, totalRows, succeededRows, failedRows, errors[] { rowNumber, code, message } } | 404 NOT_FOUND | ☐ |
| ACD-11 | `GET /terms/{{termId}}/teams` | ProgramManager | query `q` (mã + tên đề tài), `status`, `missingLeader`, `missingSupervisor`, `sort` (`projectCode`\|`nameEn`), `page`, `pageSize` | `200` TeamListItem[] { id, projectCode, nameEn, status, memberCount, supervisorCount, leaderStudentCode } + `meta.pagination` | — (chỉ mã dùng chung) | ☐ |
| ACD-12 | `POST /terms/{{termId}}/teams` | ProgramManager | `projectCode` ≤ 20 (duy nhất trong kỳ), `nameEn` ≤ 300, `members[]` ≥ 1 với **đúng một** `isLeader = true` — bắt buộc; `nameVi`, `description`, `supervisors[]` (≤ 2, đúng một `isPrimary`) | `201` TeamDetail, `status = Active` | 409 TEAM_PROJECT_CODE_TAKEN · 400 TEAM_LEADER_REQUIRED kèm `leaderCount` · 400 TEAM_TOO_MANY_SUPERVISORS · 400 TEAM_PRIMARY_SUPERVISOR_REQUIRED · 409 STUDENT_ALREADY_IN_TEAM kèm `studentCode` · 404 NOT_FOUND | ☐ |
| ACD-13 | `GET /teams/{{teamId}}` | any | path `id` | `200` TeamDetail { description, importBatchId, members[] { studentId, studentCode, fullName, email, isLeader }, supervisors[] { lecturerId, lecturerCode, isPrimary } } | 404 NOT_FOUND | ☐ |
| ACD-14 | `PATCH /teams/{{teamId}}` | ProgramManager | Field `null` = không đổi: `nameEn`, `nameVi`, `status`, `members[]` (**thay cả danh sách**), `supervisors[]` (`[]` = bỏ hết GVHD) | `200` TeamDetail | 423 TEAM_COMPOSITION_LOCKED kèm `roundName` · các mã thành phần nhóm như `ACD-12` | ☐ |
| ACD-15 | `PATCH /teams/{{teamId}}/description` | Student +leader(team) | `description` — không giới hạn độ dài; `null` hoặc rỗng = **gỡ** mô tả | `200` TeamDetail | 403 FORBIDDEN_ROLE (không phải Student) · 403 FORBIDDEN_ASSIGNMENT (không phải leader của nhóm này) | ☐ |
| ACD-16 | `GET /terms/{{termId}}/rounds` | any | query `status` (`Draft`\|`SlotRegistration`\|`Scheduling`\|`Submission`\|`Reviewing`\|`Closed`) | `200` Round[] sắp theo `sequence`, **không phân trang** | 404 NOT_FOUND | ☐ |
| ACD-17 | `POST /terms/{{termId}}/rounds` | ProgramManager | `milestoneType` (không đổi được sau khi tạo), `name` ≤ 100, `sequence` ≥ 1 duy nhất trong kỳ — bắt buộc; `frameworkId` bắt buộc **trừ** `SecondDefense`; `sourceRoundId` **chỉ** với `SecondDefense`; `outcomeMode`, `reviewerPolicy`, `slotRegistrationDeadline`, `finalizeCutoffHours` (≥0, mặc định 0), `requiredTeamSlots` (mặc định 10), `teamsPerCouncilSlot` (mặc định 3), `maxSessionsPerLecturer`, `decisionPublishHours` (mặc định 48), `requiredArtifactTypes[]` | `201` Round ở `Draft`, thành phần hội đồng đã tạo sẵn theo loại mốc | 409 ROUND_SEQUENCE_TAKEN · 400 FRAMEWORK_NOT_PUBLISHED · 400 FRAMEWORK_MILESTONE_TYPE_MISMATCH · 400 FRAMEWORK_NOT_ALLOWED_FOR_SECOND_DEFENSE · 400 SOURCE_ROUND_REQUIRED · 400 SOURCE_ROUND_NOT_ALLOWED · 400 SOURCE_ROUND_NOT_IN_SAME_TERM · 400 SOURCE_ROUND_NOT_BINDING · 400 ARTIFACT_TYPE_INACTIVE · 404 NOT_FOUND | ☐ |
| ACD-18 | `GET /rounds/{{roundId}}` | any | path `id` | `200` Round { milestoneType, outcomeMode, framework, sourceRoundId, slotRegistrationDeadline, finalizeCutoffHours, requiredTeamSlots, teamsPerCouncilSlot, maxSessionsPerLecturer, reviewerPolicy, decisionPublishHours, status, councilRoles[], requiredArtifactTypes[], isConfigurable } | 404 NOT_FOUND | ☐ |
| ACD-19 | `PATCH /rounds/{{roundId}}` | ProgramManager | Như `ACD-17` **trừ** `milestoneType` và `requiredArtifactTypes`, cộng `clearSlotRegistrationDeadline`, `clearMaxSessionsPerLecturer`. Field `null` = không đổi | `200` Round | 409 ROUND_NOT_CONFIGURABLE kèm `status` · 423 ROUND_CLOSED · các mã của `ACD-17` | ☐ |
| ACD-20 | `PUT /rounds/{{roundId}}/council-roles` | ProgramManager | `roles[]` ≥ 1, mỗi `councilRole` (`Chair`\|`Reviewer`\|`Secretary`) một lần, `memberCount` ≥ 1. **Thay cả tập** | `200` Round với `councilRoles[]` mới | 409 ROUND_NOT_CONFIGURABLE · 423 ROUND_CLOSED | ☐ |
| ACD-21 | `GET /rounds/{{roundId}}/required-artifact-types` | any | path `id` | `200` RoundRequiredArtifactTypes { roundId, required[], available[] (mọi tag đang hoạt động), isConfigurable } | 404 NOT_FOUND | ☐ |
| ACD-22 | `PUT /rounds/{{roundId}}/required-artifact-types` | ProgramManager | `artifactTypeCodes` `string[]` — mã tag ≤ 20, không trùng. `[]` hợp lệ = không bắt buộc tài liệu nào | `200` Round với `requiredArtifactTypes[]` mới | 400 ARTIFACT_TYPE_INACTIVE · 404 NOT_FOUND (mã tag không tồn tại) · 409 ROUND_NOT_CONFIGURABLE · 423 ROUND_CLOSED | ☐ |
| ACD-23 | `GET /rounds/{{roundId}}/transitions/preflight` | ProgramManager | path `id`. Chỉ đọc, **không đổi gì** | `200` TransitionPreflight { currentStatus, isReadOnly, targets[] { to, isRollback, canTransition, checks[] { key, description, status, detail } } } | 404 NOT_FOUND | ☐ |
| ACD-24 | `POST /rounds/{{roundId}}/transitions` | ProgramManager | `to` (bắt buộc — bước tiến kế tiếp, hoặc `Draft` khi đang `SlotRegistration`), `reason` ≤ 500 **bắt buộc khi quay lui** | `200` TransitionResult { from, to, transitionedAt, deferredChecks[] (nay luôn rỗng), warningChecks[], round } | 423 ROUND_CLOSED · 409 TRANSITION_NOT_ALLOWED kèm `allowedNext` · 409 TRANSITION_PRECONDITIONS_NOT_MET kèm `blockers[]` | ☐ |
| ACD-25 | `GET /terms/{{targetTermId}}/rounds/clone-preview` | ProgramManager | path `id` = **kỳ đích**; query `sourceTermId` (bắt buộc, khác kỳ đích), `frameworkStrategy` (`KeepVersion` mặc định \| `LatestPublished`) | `200` ClonePreview { canClone, blockers[], rounds[], notCloned[] } — **không trả lỗi khi chưa clone được**, đọc `canClone` | 404 NOT_FOUND (kỳ không tồn tại) | ☐ |
| ACD-26 | `POST /terms/{{targetTermId}}/rounds/clone` | ProgramManager | `sourceTermId` (bắt buộc, khác kỳ đích), `frameworkStrategy` (bắt buộc). Kỳ đích phải **chưa có mốc nào** | `201` CloneResult { id, sourceTermId, targetTermId, clonedAt, createdRounds[] } — mọi mốc mới ở `Draft` | 409 TARGET_TERM_HAS_ROUNDS kèm `roundCount` · 400 SOURCE_TERM_HAS_NO_ROUNDS · 409 FRAMEWORK_NO_PUBLISHED_VERSION kèm `frameworkCode` | ☐ |
| ACD-27 | `GET /terms/{{termId}}/imports` | Admin \| ProgramManager | path `id` | `200` ImportBatch[] mới nhất trước, **không phân trang** | 404 NOT_FOUND | ☐ |
| ACD-28 | `GET /people-lookup` | ProgramManager | query `q` **bắt buộc** ≤ 100 (họ tên, email hoặc mã hồ sơ), `kind` (`Student`\|`Lecturer`) | `200` `{ id, fullName, email, code }[]` — tối đa **10** tài khoản đang hoạt động, sắp theo tên rồi id. **Không** chứa role, thông tin đăng nhập hay GitHub | 400 VALIDATION_FAILED (thiếu `q`) | ☐ |

**Đừng chạy `ACD-05` (xoá kỳ) trên `FA26`** — nó có nhóm nên trả `409 TERM_HAS_TEAMS`; đó đúng là case cần test, còn case `204` thì xoá chính kỳ vừa tạo ở `ACD-03`.

**`ACD-24` (chuyển trạng thái mốc) gần như một chiều** — chỉ bước `SlotRegistration → Draft` quay lui được. Đọc `ACD-23` (điều kiện chuyển) trước mỗi lần chuyển, và test bước quay lui ở một mốc đang `SlotRegistration`.

---

## Đợt 3 — REG · Phạm vi và truy vết

| | |
| --- | --- |
| Function | FR-REG-01…10 |
| Số request | **20** |
| Hợp đồng đầy đủ | [`docs/api/reg.md`](../api/reg.md) |
| Điều kiện trước | `teamId` (ACD-11/13) và `tokenStudent` là leader của **chính nhóm đó**; `tokenLecturer` là GVHD của nhóm đó. `ACD-04` đã đặt `baselineDeadline` cho kỳ. |

**Ba luật phân quyền, đừng trộn.** Đọc: thành viên nhóm · GVHD · PM · Admin. Ghi của nhóm (tạo/sửa/gửi phiếu, use case, workflow): `Student` **và là leader**. Ghi của GVHD (duyệt, trả lại, baseline, xác nhận use case, chốt workflow): `Lecturer` **và là GVHD của nhóm**.

**Danh sách của module này KHÔNG phân trang** — `meta.pagination` luôn `null`.

| Mã | Endpoint | Quyền | Gửi gì | Nhận gì | Lỗi cần thử | ✔ |
| --- | --- | --- | --- | --- | --- | --- |
| REG-01 | `POST /teams/{{teamId}}/registration-versions/v1` | ProgramManager \| Lecturer +supervisor(team) | `multipart/form-data`: `file` (`.docx`\|`.pdf`, ≤ 50 MB) **bắt buộc**. Tuỳ chọn: `features[n].code` ≤ 20 / `.title` ≤ 300 / `.actorName` ≤ 100, `.priority` (`Must` mặc định), `.isOutOfScope` | `201` RegistrationVersionDetail { version (status `Approved`, `isEditable: false`, `sha256`), features[], changes: [] } + header `Location` | 400 REGISTRATION_FILE_REQUIRED · 409 REGISTRATION_INITIAL_VERSION_EXISTS | ☐ |
| REG-02 | `GET /teams/{{teamId}}/registration-versions` | đọc (thành viên nhóm · GVHD · PM · Admin) | path `id` | `200` RegistrationVersion[] **mới nhất trước** (`sequence` giảm), không phân trang | 403 FORBIDDEN_ASSIGNMENT (người ngoài nhóm) | ☐ |
| REG-03 | `GET /registration-versions/{{registrationVersionId}}` | đọc | path `id` | `200` RegistrationVersionDetail { version, features[] sắp theo `code`, changes[] sắp theo `sequence` } | 404 NOT_FOUND · 403 FORBIDDEN_ASSIGNMENT | ☐ |
| REG-04 | `POST /teams/{{teamId}}/registration-versions` | Student +leader(team) | **Không có body** | `201` RegistrationVersionDetail — `status = Draft`, `isEditable = true`, tính năng đã chép từ bản gần nhất, `changes` rỗng | 409 REGISTRATION_INITIAL_VERSION_MISSING · 409 REGISTRATION_BASELINE_EXISTS kèm `baselineVersionLabel` · 409 REGISTRATION_VERSION_PENDING kèm `versionLabel`, `currentStatus` | ☐ |
| REG-05 | `PATCH /registration-versions/{{registrationVersionId}}` | Student +leader(team) — chỉ khi `isEditable = true` | Gửi `features` hoặc `changes` là **thay cả tập đó**. `changes[].changeType` (`Added`\|`Modified`\|`Deleted`) + `description` ≤ 1000 bắt buộc; **mỗi dòng phải có `reasonActionItemId` HOẶC `reference` ≤ 200** | `200` RegistrationVersionDetail | 423 REGISTRATION_INITIAL_VERSION_IMMUTABLE · 409 REGISTRATION_VERSION_NOT_DRAFT kèm `currentStatus` · 400 REGISTRATION_CHANGE_REASON_REQUIRED kèm `sequence` · 400 REGISTRATION_CHANGE_REASON_NOT_FOUND kèm `sequence`, `reasonActionItemId` | ☐ |
| REG-06 | `POST /registration-versions/{{registrationVersionId}}/submit` | Student +leader(team) | `multipart/form-data`: `file` (`.docx`\|`.pdf`, ≤ 50 MB) **bắt buộc** | `200` RegistrationVersion `status = Submitted`, có `sha256` của file | 400 REGISTRATION_FILE_REQUIRED · 400 REGISTRATION_FEATURES_REQUIRED kèm `versionLabel` · 423 REGISTRATION_INITIAL_VERSION_IMMUTABLE · 409 REGISTRATION_VERSION_NOT_DRAFT | ☐ |
| REG-07 | `POST /registration-versions/{{registrationVersionId}}/approve` | Lecturer +supervisor(team) | **Không có body** | `200` RegistrationVersion `status = Approved`, `approvedByLecturerId` = chính người gọi | 409 REGISTRATION_VERSION_NOT_SUBMITTED kèm `currentStatus` | ☐ |
| REG-08 | `POST /registration-versions/{{registrationVersionId}}/return` | Lecturer +supervisor(team) | `comment` ≤ 2000 **bắt buộc**, không được chỉ gồm khoảng trắng | `200` RegistrationVersion `status = Draft`, `returnComment` = nhận xét, **`submittedAt` giữ nguyên** | 400 REGISTRATION_RETURN_COMMENT_REQUIRED · 409 REGISTRATION_VERSION_NOT_SUBMITTED | ☐ |
| REG-09 | `POST /registration-versions/{{registrationVersionId}}/baseline` | Lecturer +supervisor(team) | **Không có body** | `200` RegistrationVersion `status = Baseline`, `baselineAt` có giá trị. **Mọi thành viên nhóm** nhận thông báo | 409 REGISTRATION_VERSION_NOT_APPROVED · 400 REGISTRATION_FEATURES_REQUIRED kèm `versionLabel` · 409 BASELINE_DEADLINE_NOT_SET kèm `termCode` · 400 BASELINE_DEADLINE_PASSED kèm `baselineDeadline` · 409 REGISTRATION_BASELINE_EXISTS | ☐ |
| REG-10 | `GET /teams/{{teamId}}/use-cases` | đọc | query `teamStatus` (`NotStarted`\|`InProgress`\|`Completed`\|`Dropped`), `includeDropped` (mặc định `false`) | `200` UseCase[] sắp theo `code`, không phân trang. Ba nguồn tách biệt: `teamStatus` (Internal) · `demoResult` (External) · `aiCodeEvidence` (Industry); `isCompleted` là **kết luận của server** | 403 FORBIDDEN_ASSIGNMENT | ☐ |
| REG-11 | `POST /teams/{{teamId}}/use-cases` | Student +leader(team) | `code` ≤ 20 (duy nhất trong nhóm, server đổi chữ hoa) + `name` ≤ 300 bắt buộc; `featureId`, `registeredInReport3` (mặc định `true`), `transactionCount` ≥ 1 (mặc định 1), `teamStatus` (mặc định `NotStarted`), `changeNote` ≤ 1000 (**bắt buộc khi `Dropped`**) | `201` UseCase + header `Location` | 409 USE_CASE_CODE_TAKEN · 400 USE_CASE_FEATURE_NOT_IN_BASELINE kèm `featureId` · 400 USE_CASE_CHANGE_NOTE_REQUIRED · 423 USE_CASES_LOCKED kèm `sealedAt` | ☐ |
| REG-12 | `PATCH /use-cases/{{useCaseId}}` | Student +leader(team) | Field `null` = không đổi: `name`, `featureId`, `clearFeature` (không gửi cùng `featureId`), `registeredInReport3`, `transactionCount`, `teamStatus`, `changeNote`. **`code` không sửa được** | `200` UseCase | 400 USE_CASE_FEATURE_NOT_IN_BASELINE · 400 USE_CASE_CHANGE_NOTE_REQUIRED · 423 USE_CASES_LOCKED | ☐ |
| REG-13 | `POST /teams/{{teamId}}/use-cases/confirm` | Lecturer +supervisor(team) | `useCaseIds[]` — bỏ trống hoặc rỗng = **xác nhận mọi use case chưa bị bỏ** của nhóm | `200` UseCase[] — **chỉ những cái thực sự được xác nhận**; mảng rỗng = không có gì để xác nhận | 404 NOT_FOUND (một id không thuộc nhóm này) · 423 USE_CASES_LOCKED | ☐ |
| REG-14 | `GET /teams/{{teamId}}/demo-workflows` | đọc | path `id` | `200` DemoWorkflowSet { workflows[], frozenAt, minWorkflows: 4, maxWorkflows: 7, freezeBlockers[], uncoveredActors[] } | 403 FORBIDDEN_ASSIGNMENT | ☐ |
| REG-15 | `POST /teams/{{teamId}}/demo-workflows` | Student +leader(team) | `code` ≤ 10 (duy nhất trong nhóm), `title` ≤ 200, `actors` ≤ 300, `expectedResult` ≤ 1000, `durationMinutes` 1–60, `useCaseIds[]` ≥ 1 (phải cùng nhóm) — bắt buộc; `preconditions` ≤ 1000, `hasExceptionBranch` (mặc định `false`), `presenterStudentId`, `sortOrder` | `201` DemoWorkflow + header `Location` | 409 DEMO_WORKFLOW_CODE_TAKEN · 400 DEMO_WORKFLOW_LIMIT_REACHED kèm `current`, `maxWorkflows` · 400 DEMO_WORKFLOW_USE_CASE_NOT_IN_TEAM kèm `useCaseIds` · 423 DEMO_WORKFLOWS_FROZEN kèm `frozenAt` | ☐ |
| REG-16 | `PATCH /demo-workflows/{{demoWorkflowId}}` | Student +leader(team) **trước** khi chốt · Lecturer +supervisor(team) \| +reviewer(team) **sau** khi chốt | Field `null` = không đổi: `title`, `actors`, `preconditions`, `expectedResult`, `hasExceptionBranch`, `durationMinutes`, `presenterStudentId`, `clearPresenter`, `sortOrder`, `useCaseIds[]` (thay cả tập), `changeNote` ≤ 1000 (**bắt buộc khi đã chốt**). `code` không sửa được | `200` DemoWorkflow | 423 DEMO_WORKFLOWS_FROZEN (sinh viên sửa sau khi chốt) · 400 DEMO_WORKFLOW_CHANGE_NOTE_REQUIRED · 403 FORBIDDEN_ASSIGNMENT (giảng viên không phải GVHD cũng không phải phản biện) · 400 DEMO_WORKFLOW_USE_CASE_NOT_IN_TEAM | ☐ |
| REG-17 | `DELETE /demo-workflows/{{demoWorkflowId}}` | Student +leader(team) | path `id` | `204` `204` không body | 423 DEMO_WORKFLOWS_FROZEN kèm `frozenAt` | ☐ |
| REG-18 | `POST /teams/{{teamId}}/demo-workflows/freeze` | Lecturer +supervisor(team) | **Không có body** | `200` DemoWorkflowSet với `frozenAt` — **cùng một mốc thời gian** cho mọi workflow | 400 DEMO_WORKFLOWS_NOT_READY_TO_FREEZE kèm `blockers[]` · 409 DEMO_WORKFLOWS_ALREADY_FROZEN kèm `frozenAt` | ☐ |
| REG-19 | `GET /teams/{{teamId}}/traceability-matrix` | đọc | path `id` | `200` TraceabilityMatrix { baselineVersionLabel, sourceVersionLabel, features[] (kèm `hasCompletedUseCase`), unlinkedUseCases[], summary { inScopeFeatureCount, featuresWithoutCompletedUseCase, claimedButNotVerifiedCount, … } } | 403 FORBIDDEN_ASSIGNMENT | ☐ |
| REG-20 | `GET /teams/{{teamId}}/traceability-matrix/export` | đọc | path `id` | `200` **File `.xlsx`** 3 sheet (Tổng hợp · Ma trận · Chưa hoàn thành), `Content-Disposition` gợi tên `traceability-{projectCode}-{yyyyMMdd-HHmm}.xlsx`. **KHÔNG có envelope** | 403 FORBIDDEN_ASSIGNMENT | ☐ |

**Ba luật ảnh hưởng thứ tự test:** bản `1.0` không bao giờ sửa được · chỉ MỘT bản chưa chốt tại một thời điểm · sau khi có baseline thì không tạo được phiên bản nào nữa.

Trên database mới **chưa nhóm nào có phiếu**, nên chạy được trọn luồng tạo → gửi → duyệt → baseline đúng một lần cho mỗi nhóm. Hai nhóm của `fixtures/teams.csv` vừa đủ: dùng nhóm thứ nhất cho luồng thuận, giữ nhóm thứ hai để test lại các nhánh lỗi (`REGISTRATION_BASELINE_EXISTS` chỉ xuất hiện **sau** khi nhóm đầu đã chốt).

---

## Đợt 4 — FWK · Khung đánh giá

| | |
| --- | --- |
| Function | FR-FWK-01…05, 07 (FR-FWK-06 là seeder, không có endpoint) |
| Số request | **18** |
| Hợp đồng đầy đủ | [`docs/api/fwk.md`](../api/fwk.md) |
| Điều kiện trước | Đang đăng nhập bằng tài khoản có role `ProgramManager`. Chạy `FWK-01` để thấy 3 khung do seeder nạp — chúng ở trạng thái **`Draft`**, KHÔNG phải `Published`. `FWK-02` tạo thêm một khung nháp làm vật thử. |

**Khung `Published` là CHỈ ĐỌC** (`BR-21`) — mọi thao tác ghi trả `423 FRAMEWORK_NOT_EDITABLE`; muốn đổi tiêu chí thì tạo phiên bản mới (`FWK-15`). **Publish là cửa một chiều.** Mỗi loại mốc một bộ luật: `allowsClaimCeilings` (chỉ `EligibilityCommittee`) và `allowsScoreComponents` (chỉ `DefenseCommittee`) **loại trừ nhau**.

`Lecturer` đọc được **một** khung, nhận định, ma trận điểm và 3 endpoint lịch sử; **không** đọc được *danh sách* khung. `Student` và `Admin` không đọc được gì ở module này.

| Mã | Endpoint | Quyền | Gửi gì | Nhận gì | Lỗi cần thử | ✔ |
| --- | --- | --- | --- | --- | --- | --- |
| FWK-01 | `GET /frameworks` | ProgramManager | query `q` (`code` + `name`), `milestoneType` (**không nhận `SecondDefense`**), `status`, `sort` (`code`\|`version`\|`publishedAt`\|`createdAt`), `page`, `pageSize` | `200` FrameworkListItem[] { id, code, version, milestoneType, status, supersedesFrameworkId, claimCount, scoreComponentCount, usedByRoundCount, isEditable } + `meta.pagination` | 403 FORBIDDEN_ROLE với `tokenLecturer` — **có chủ ý** | ☐ |
| FWK-02 | `POST /frameworks` | ProgramManager | `code` ≤ 30 (chữ/số/`.`/`-`, lưu chữ hoa), `milestoneType` (**không nhận `SecondDefense`**), `name` ≤ 200 — bắt buộc; `sourceDocument` ≤ 300, `passScoreThreshold` ≥ 0 (**chỉ** khung `DefenseCommittee`) | `201` Framework `version: 1`, `status: Draft`, `claims: []` — khung mới **không có nhận định nào** | 409 FRAMEWORK_CODE_VERSION_TAKEN kèm `frameworkCode`, `frameworkVersion` · 400 FRAMEWORK_PASS_SCORE_THRESHOLD_NOT_ALLOWED kèm `milestoneType` | ☐ |
| FWK-03 | `GET /frameworks/{{frameworkId}}` | ProgramManager \| Lecturer | path `id` | `200` Framework + `claims[]`, `scoreComponents[]`, `isEditable`, `allowsClaimCeilings`, `allowsScoreComponents`, `usedByRoundCount` | 404 NOT_FOUND | ☐ |
| FWK-04 | `PATCH /frameworks/{{frameworkId}}` | ProgramManager | Field `null` = không đổi: `name` ≤ 200, `sourceDocument` ≤ 300, `clearSourceDocument`, `passScoreThreshold`, `clearPassScoreThreshold`. **`code` và `milestoneType` không sửa được** | `200` Framework | 423 FRAMEWORK_NOT_EDITABLE · 400 FRAMEWORK_PASS_SCORE_THRESHOLD_NOT_ALLOWED | ☐ |
| FWK-05 | `GET /frameworks/{{frameworkId}}/claims` | ProgramManager \| Lecturer | path `id` | `200` Claim[] theo thứ tự hiển thị, **không phân trang** | 404 NOT_FOUND | ☐ |
| FWK-06 | `POST /frameworks/{{frameworkId}}/claims` | ProgramManager | `code` ≤ 20 (duy nhất trong khung), `category` (`Condition`\|`Criterion`), `title` ≤ 300, `valueType` (`Level`\|`YesNo`\|`Number`), `scope` (`Team`\|`Individual`) — bắt buộc; `description`, `guidanceForTeams`, `comparator` (`Gte`\|`Lte`), `threshold`, `tolerance` ≥ 0, `isCritical`, `consequenceScope` (mặc định `Team`), `ceilingOnNotMet` / `ceilingOnNeedsRevision` / `ceilingOnFail`, `sortOrder`, `sources[]` | `201` Claim + header `Location: /api/v1/claims/{id}` | 409 CLAIM_CODE_TAKEN · 400 CLAIM_CEILING_NOT_ALLOWED · 400 CLAIM_SOURCE_CHECK_KEY_REQUIRED kèm `claimSource` · 400 CLAIM_SOURCE_CHECK_KEY_UNKNOWN kèm **`knownCheckKeys`** · 400 CLAIM_SOURCE_AI_NOT_ALLOWED_FOR_INDIVIDUAL · 423 FRAMEWORK_NOT_EDITABLE | ☐ |
| FWK-07 | `PUT /claims/{{claimId}}` | ProgramManager | Gửi **toàn bộ** `ClaimRequest` như `FWK-06`. Field `sources` trong body **bị bỏ qua** ở endpoint này | `200` Claim | 409 CLAIM_CODE_TAKEN · 400 CLAIM_CEILING_NOT_ALLOWED · 400 CLAIM_SOURCE_AI_NOT_ALLOWED_FOR_INDIVIDUAL · 423 FRAMEWORK_NOT_EDITABLE | ☐ |
| FWK-08 | `DELETE /claims/{{claimId}}` | ProgramManager | path `claimId` | `204` `204`. Nguồn và neo tiêu chuẩn của nhận định bị xoá theo | 423 FRAMEWORK_NOT_EDITABLE · 404 NOT_FOUND | ☐ |
| FWK-09 | `PUT /claims/{{claimId}}/sources` | ProgramManager | `sources[]` — gộp theo **trụ**: trụ đã có thì sửa, trụ mới thì thêm, trụ không còn trong request thì **xoá**. Tập rỗng được phép. `checkKey` bắt buộc khi `origin = Derived` | `200` Claim với `sources[]` mới (sắp theo tên trụ) | 400 CLAIM_SOURCE_CHECK_KEY_REQUIRED · 400 CLAIM_SOURCE_CHECK_KEY_UNKNOWN · 400 CLAIM_SOURCE_AI_NOT_ALLOWED_FOR_INDIVIDUAL · 423 FRAMEWORK_NOT_EDITABLE | ☐ |
| FWK-10 | `PUT /claims/{{claimId}}/standard-refs` | ProgramManager | `standardRefs[]` — gộp theo cặp `(standard, reference)`; `standard` ≤ 50 ✔, `reference` ≤ 100 ✔, `note` ≤ 500. Mỗi cặp một lần | `200` Claim với `standardRefs[]` mới (`id` **không đổi** khi chỉ sửa `note`) | 423 FRAMEWORK_NOT_EDITABLE | ☐ |
| FWK-11 | `GET /frameworks/{{frameworkId}}/score-components` | ProgramManager \| Lecturer | path `id` | `200` ScoreComponentSet { frameworkId, components[], totalWeightPercent, passScoreThreshold, isEditable } | 404 NOT_FOUND | ☐ |
| FWK-12 | `PUT /frameworks/{{frameworkId}}/score-components` | ProgramManager | `components[]`: `code` ≤ 20 (duy nhất), `name` ≤ 200, `maxScore` > 0, `weightPercent` > 0 và ≤ 100 (**tổng = 100**), `scoreScope` (`Team`\|`Individual`) — bắt buộc; `description` ≤ 1000, `passFloor` 0…`maxScore`, `displayOrder`. Bộ **rỗng** được phép khi khung còn `Draft` | `200` ScoreComponentSet | 400 SCORE_COMPONENTS_NOT_ALLOWED kèm `milestoneType` · 400 SCORE_COMPONENT_WEIGHT_SUM_INVALID kèm `actualSum` · 423 FRAMEWORK_NOT_EDITABLE | ☐ |
| FWK-13 | `GET /frameworks/{{frameworkId}}/publish/preflight` | ProgramManager | path `id`. Chỉ đọc, gọi bao nhiêu lần cũng được | `200` PublishPreflight { canPublish, blockers[] { key, claimCode, message } } | 404 NOT_FOUND | ☐ |
| FWK-14 | `POST /frameworks/{{frameworkId}}/publish` | ProgramManager | **Không có body** | `200` Framework đã `Published` kèm `publishedAt`, `publishedByName` | 400 FRAMEWORK_NOT_READY_TO_PUBLISH kèm **`blockers`** · 409 FRAMEWORK_ALREADY_PUBLISHED kèm `frameworkId`, `frameworkStatus` | ☐ |
| FWK-15 | `POST /frameworks/{{frameworkId}}/versions` | ProgramManager | Cả hai tuỳ chọn: `name` ≤ 200, `sourceDocument` ≤ 300. Bỏ trống = giữ của phiên bản nguồn | `201` FrameworkVersionCreated { framework (version = max+1, `Draft`, `supersedesFrameworkId`), sourceFrameworkId, copiedClaimCount, copiedSourceCount, copiedStandardRefCount, copiedScoreComponentCount } | 409 FRAMEWORK_DRAFT_VERSION_EXISTS kèm `frameworkCode`, `draftVersion` | ☐ |
| FWK-16 | `GET /framework-codes/SE-COMMITTEE-1.1/history` | ProgramManager \| Lecturer | path `code` — **không phân biệt hoa thường** | `200` FrameworkHistory { code, versions[] theo `version` **tăng dần**, mỗi bản có `supersedesFrameworkId` để vẽ chuỗi kế thừa } | 404 NOT_FOUND (mã không có phiên bản nào) | ☐ |
| FWK-17 | `GET /frameworks/{{frameworkId}}/diff` | ProgramManager \| Lecturer | query `against` **bắt buộc** — id của phiên bản để so | `200` FrameworkDiff { from (**luôn là bản cũ hơn**, server tự sắp), to, addedClaims[], removedClaims[], changedClaims[] { changes[] { field, from, to } }, frameworkChanges[] } | 400 FRAMEWORK_DIFF_SAME_VERSION · 400 FRAMEWORK_DIFF_CODE_MISMATCH | ☐ |
| FWK-18 | `GET /frameworks/{{frameworkId}}/usages` | ProgramManager \| Lecturer | path `id` | `200` FrameworkUsage { rounds[], decisions[] (**chỉ** quyết định đã `Published`, mới nhất trước), decisionsNotAvailableYet: **luôn `false`** } | 404 NOT_FOUND | ☐ |

**FWK không có lớp 2 của `NFR-05`** — và đó là đúng: khung là cấu hình toàn hệ thống, không thuộc nhóm hay mốc nào. Case deny của module này chỉ có `FORBIDDEN_ROLE`.

⚠ Bốn **việc chờ GVHD** ăn thẳng vào số liệu khung: mức trần `A1`/`A2` (#2), bộ thành phần điểm của `SE-DEFENSE-1.2` (#3), ngưỡng `TC2`/`C4` (#4), ngưỡng `R2-05` (#5). Vì vậy `FWK-13` (preflight) trên khung seed sẽ trả `CLAIM_MISSING_THRESHOLD` cho đúng những nhận định đó.

---

## Đợt 5 — SCH · Xếp lịch

| | |
| --- | --- |
| Function | FR-SCH-01…13 |
| Số request | **27** |
| Hợp đồng đầy đủ | [`docs/api/sch.md`](../api/sch.md) |
| Điều kiện trước | `roundId` của một mốc đang `SlotRegistration` cho SCH-03…08, và mốc đó chuyển sang `Scheduling` (`ACD-24`) trước SCH-09…23. Mốc phải được tạo ở `ACD-19` và trỏ tới một khung đã `Published` (đợt 4). Cần token của cả bốn vai: Admin, PM, GVHD, sinh viên. |

**Ba chủ sở hữu, đừng lẫn**: khuôn giờ trong ngày = `Admin`; mọi thứ còn lại về xếp lịch = `ProgramManager`; lịch rảnh = chính giảng viên / leader của chính nhóm.

**Hai pha tách nhau có chủ ý**: pha 1 xếp *người* và phải thoả 9 ràng buộc cứng `H1`…`H9`; pha 2 gán *phòng*. **Lịch công bố được khi chưa có phòng nào** — đừng coi `councilSlotsWithoutRoom > 0` là lỗi.

**Mọi danh sách ở module này KHÔNG phân trang.**

| Mã | Endpoint | Quyền | Gửi gì | Nhận gì | Lỗi cần thử | ✔ |
| --- | --- | --- | --- | --- | --- | --- |
| SCH-01 | `GET /slot-templates` | any | Không có tham số | `200` SlotTemplate[] { slotNumber 1–5, startTime "HH:mm" (**giờ địa phương**), endTime, isActive } — trả cả khuôn đã tắt | — (chỉ mã dùng chung) | ☐ |
| SCH-02 | `PUT /slot-templates` | Admin | `slots[]` 1–5 phần tử, `slotNumber` 1–5 không trùng, `startTime`/`endTime` `"HH:mm"` (`endTime` sau `startTime`), `isActive` (mặc định `true`). Khuôn **không gửi lên thì bị TẮT**, không bị xoá | `200` SlotTemplate[] — cả 5 khuôn, kể cả khuôn vừa bị tắt | 400 SLOT_TEMPLATE_OVERLAP kèm `slotNumbers` | ☐ |
| SCH-03 | `GET /rounds/{{roundId}}/time-slots` | any | path `id` | `200` TimeSlot[] { id, slotNumber, startAt, endAt } theo thời gian tăng dần — **UTC** | 404 NOT_FOUND | ☐ |
| SCH-04 | `POST /rounds/{{roundId}}/time-slots` | ProgramManager | `reviewDates` `date[]` **bắt buộc** — không rỗng, không trùng, `yyyy-MM-dd` **giờ địa phương**. Nhận danh sách **ngày**, không nhận giờ | `200` TimeSlot[] — **toàn bộ** slot của mốc sau khi sinh, không chỉ phần mới | 409 NO_ACTIVE_SLOT_TEMPLATE · 409 TIME_SLOTS_LOCKED kèm `roundStatus` | ☐ |
| SCH-05 | `GET /rounds/{{roundId}}/my-availability` | Lecturer +self | path `id` — **không có tham số nào chỉ sang người khác** | `200` LecturerAvailability { roundName, roundStatus, deadline, isOpen, selectedCount, slots[] { timeSlotId, isAvailable } } | 403 FORBIDDEN_ROLE (sinh viên gọi) | ☐ |
| SCH-06 | `PUT /rounds/{{roundId}}/my-availability` | Lecturer +self | `timeSlotIds` `int[]` **bắt buộc** — không trùng, mỗi slot phải thuộc mốc này. **Không có trần số lượng**; tập **rỗng là hợp lệ** | `200` LecturerAvailability | 400 SLOT_REGISTRATION_DEADLINE_PASSED kèm `deadline` · 400 TIME_SLOT_NOT_IN_ROUND kèm `timeSlotIds` · 409 SLOT_REGISTRATION_CLOSED kèm `roundStatus` | ☐ |
| SCH-07 | `GET /rounds/{{roundId}}/teams/{{teamId}}/availability` | +member(team) \| +supervisor(team) \| ProgramManager \| Admin | path `id`, `teamId` | `200` TeamAvailability = LecturerAvailability + { teamId, projectCode, requiredSlotCount, registeredByStudentId, registeredAt } | 404 NOT_FOUND — **người ngoài nhóm nhận `404`, không phải `403`** | ☐ |
| SCH-08 | `PUT /rounds/{{roundId}}/teams/{{teamId}}/availability` | Student +leader(team) | `timeSlotIds` `int[]` — **ĐÚNG** `requiredSlotCount` phần tử, không trùng, cùng mốc. Cả tập lưu trong **một** lần | `200` TeamAvailability | 400 TEAM_SLOT_COUNT_INVALID kèm `submittedCount`, `requiredCount` · 400 SLOT_REGISTRATION_DEADLINE_PASSED · 400 TIME_SLOT_NOT_IN_ROUND · 409 SLOT_REGISTRATION_CLOSED | ☐ |
| SCH-09 | `GET /rounds/{{roundId}}/schedule-runs` | ProgramManager | query `runType` (`TeamScheduling`\|`RoomAssignment`); bỏ trống = cả hai | `200` ScheduleRun[] mới nhất trước — màn hình **so sánh phương án** | 404 NOT_FOUND | ☐ |
| SCH-10 | `POST /rounds/{{roundId}}/schedule-runs` | ProgramManager | Toàn bộ tuỳ chọn, body rỗng `{}` dùng bộ trọng số mặc định: `workloadBalanceWeight` (1.0), `slotFillWeight` (0.5), `consecutiveSlotWeight` (0.3), `reviewDaySpreadWeight` (0.8) — tất cả ≥ 0 | `202` ScheduleRun `status: Running` → **poll `SCH-12`** | 409 ROUND_NOT_SCHEDULING kèm `roundStatus` | ☐ |
| SCH-11 | `POST /rounds/{{roundId}}/room-assignment-runs` | ProgramManager | Như pha 1; chỉ `roomChangeWeight` (1.0) và `sameBuildingWeight` (0.4) có tác dụng | `202` ScheduleRun `runType: RoomAssignment` | 409 SCHEDULE_PHASE1_NOT_APPLIED · 423 ROUND_CLOSED | ☐ |
| SCH-12 | `GET /schedule-runs/{{scheduleRunId}}` | ProgramManager | path `id` | `200` ScheduleRun { status (`Running` → poll tiếp · `Succeeded` · `Infeasible` · `Failed`), objectiveValue, unscheduledTeams, roomChanges, log, isApplied, councilCount, sessionCount } | 404 NOT_FOUND | ☐ |
| SCH-13 | `POST /schedule-runs/{{scheduleRunId}}/apply` | ProgramManager | Không có body | `200` ScheduleRun `isApplied: true`. Tạo hội đồng, council slot, lượt review, và **tính `LockAt`** cho mọi nhóm được xếp | 400 SCHEDULE_CONSTRAINT_VIOLATED kèm `blockers[] { constraint H1…H9, message }` · 409 SCHEDULE_RUN_NOT_SUCCEEDED kèm `currentStatus` · 409 SCHEDULE_RUN_ALREADY_APPLIED · 409 SCHEDULE_PHASE_ALREADY_APPLIED kèm `runType`, `appliedRunId` | ☐ |
| SCH-14 | `GET /rounds/{{roundId}}/councils` | ProgramManager | path `id` | `200` Council[] { code, scheduleRunId, members[] { lecturerId, fullName, councilRole }, slots[] { roomCode, sessions[] { id, teamId, projectCode, position, startAt, status, judgmentLockedAt } } } | 404 NOT_FOUND | ☐ |
| SCH-15 | `POST /rounds/{{roundId}}/councils` | ProgramManager | `members[]` **bắt buộc** — số người mỗi vai **khớp** thành phần hội đồng của mốc (`H9`), một người một vai; `code` ≤ 20 (bỏ trống = server sinh); `assignments[]` { `timeSlotId`, `teamIds[]` } — **thứ tự trong mảng là vị trí trong slot** | `201` Council + header `Location` | 400 SCHEDULE_CONSTRAINT_VIOLATED kèm `blockers` · 400 TIME_SLOT_NOT_IN_ROUND · 409 COUNCIL_CODE_TAKEN kèm `councilCode` · 423 ROUND_CLOSED | ☐ |
| SCH-16 | `GET /councils/{{councilId}}` | ProgramManager | path `id` | `200` Council | 404 NOT_FOUND | ☐ |
| SCH-17 | `PATCH /councils/{{councilId}}` | ProgramManager | Field `null` = không đổi: `code` ≤ 20, `members[]` (như `SCH-15`, phải thoả `H9`). **Thay cả tập thành viên chỉ được khi hội đồng chưa có lượt review nào** | `200` Council | 400 SCHEDULE_CONSTRAINT_VIOLATED (`H9`) · 409 COUNCIL_CODE_TAKEN · 409 COUNCIL_HAS_SESSIONS kèm `sessionCount` · 423 ROUND_CLOSED | ☐ |
| SCH-18 | `DELETE /councils/{{councilId}}` | ProgramManager | path `id` | `204` `204` không body | 409 COUNCIL_HAS_SESSIONS kèm `sessionCount` · 423 ROUND_CLOSED | ☐ |
| SCH-19 | `PUT /councils/{{councilId}}/members/{{lecturerId}}` | ProgramManager | `newLecturerId` (bắt buộc, khác `lecturerId` trong path), `reason` **bắt buộc** ≤ 500 | `200` Council — người mới **giữ nguyên vai** của người cũ. Hệ thống thông báo cho người cũ, người mới và các nhóm liên quan | 400 SCHEDULE_CONSTRAINT_VIOLATED (`H3` không rảnh · `H4` trùng slot · `H6` là GVHD của nhóm · `H7` phá chính sách phản biện) · 409 COUNCIL_NOT_REPLACEABLE kèm `blockingStatuses` · 423 ROUND_CLOSED | ☐ |
| SCH-20 | `PUT /council-slots/{{councilSlotId}}/room` | ProgramManager | Tất cả tuỳ chọn: `roomId` (phòng phải `isActive`), `clearRoom` (không gửi cùng `roomId`), `meetingUrl` ≤ 500 (`null` = không đổi), `clearMeetingUrl` | `200` CouncilSlot { roomId, roomCode, building, meetingUrl, sessions[] } | 400 ROOM_INACTIVE kèm `roomCode` · 409 ROOM_OCCUPIED kèm `roomCode` · 423 ROUND_CLOSED | ☐ |
| SCH-21 | `PUT /review-sessions/{{reviewSessionId}}/slot` | ProgramManager | `councilId` (hội đồng đích, cùng mốc) + `timeSlotId` (slot đích, cùng mốc) — bắt buộc | `200` ReviewSessionChange { session, lockAt (**tính lại**), submissionKeptSealed, notifiedUserCount } | 400 SCHEDULE_CONSTRAINT_VIOLATED (`H1`…`H9` ở chỗ đến) · 400 TIME_SLOT_NOT_IN_ROUND · 409 SESSION_ALREADY_COMPLETED · 409 SESSION_ALREADY_CANCELLED · 409 COUNCIL_SLOT_CAPACITY_REACHED kèm `capacity` · 423 ROUND_CLOSED | ☐ |
| SCH-22 | `POST /review-sessions/{{reviewSessionId}}/cancel` | ProgramManager | `reason` **bắt buộc** ≤ 500 | `200` ReviewSessionChange với `session.status = Cancelled` (`cancellationReason` luôn có giá trị) | 409 SESSION_ALREADY_COMPLETED · 409 SESSION_ALREADY_CANCELLED · 409 SESSION_DECISION_ALREADY_APPROVED kèm `extensions.decisionStatus` · 423 ROUND_CLOSED | ☐ |
| SCH-23 | `POST /rounds/{{roundId}}/schedule/publish` | ProgramManager | Không có body | `200` SchedulePublishResult { roundStatus: `Submission`, publishedAt, sessionCount, notifiedLecturerCount, notifiedStudentCount, councilSlotsWithoutRoom, submissionsWithLockAt } | 409 ROUND_NOT_SCHEDULING kèm `roundStatus` · 409 SCHEDULE_NOT_READY_TO_PUBLISH kèm `blockers[]` (`SCHEDULE_MISSING` \| `TEAMS_WITHOUT_SESSION`) | ☐ |
| SCH-24 | `GET /rooms` | any | query `includeInactive` (mặc định `false`) | `200` Room[] { id, code, building, isActive } theo toà nhà rồi mã phòng | — (chỉ mã dùng chung) | ☐ |
| SCH-25 | `POST /rooms` | ProgramManager | `code` ≤ 20 **bắt buộc** (server cắt khoảng trắng hai đầu); `building` ≤ 50 (chuỗi rỗng lưu thành `null`) | `201` Room + header `Location` | 409 ROOM_CODE_TAKEN kèm `roomCode` | ☐ |
| SCH-26 | `PATCH /rooms/{{roomId}}` | ProgramManager | Field `null` = không đổi: `code` ≤ 20, `building` ≤ 50, `clearBuilding`, `isActive` (`false` = **vô hiệu hoá**) | `200` Room | 409 ROOM_CODE_TAKEN kèm `roomCode` | ☐ |
| SCH-27 | `GET /me/schedule` | any | query `roundId` (bỏ trống = mọi mốc), `includeCancelled` (mặc định `false`). **Không có tham số nào chỉ sang người khác** | `200` MyScheduleItem[] theo `startAt` tăng dần — `role` của **người gọi** (`Chair`\|`Reviewer`\|`Secretary`\|`TeamLeader`\|`TeamMember`), `reviewSessionId`, `roomCode`, `meetingUrl`, `councilMembers[]` | — (chỉ mã dùng chung) | ☐ |

**Thứ tự công việc của PM**: `SCH-04` (sinh slot) → giảng viên + nhóm khai lịch rảnh (`SCH-06`, `SCH-08`) → mốc sang `Scheduling` (`ACD-24`) → `SCH-10` (chạy pha 1, poll `SCH-12`) → `SCH-13` (áp dụng) → `SCH-11` (pha 2, tuỳ chọn) → `SCH-23` (công bố).

⚠ **`SCH-23` mở cửa sổ nộp minh chứng và gửi thư cho mọi người** — chạy nó rồi mới test được EVD. Trên database mới KHÔNG có lịch nào sẵn, nên không bỏ qua pha 1 được: OBS và TRI chỉ có lượt để test sau khi `SCH-13` áp dụng và `SCH-23` công bố.

---

## Đợt 6 — EVD · Minh chứng

| | |
| --- | --- |
| Function | FR-EVD-01…04, 06…08 (FR-EVD-05 là job nền 5 phút, không có endpoint) |
| Số request | **11** |
| Hợp đồng đầy đủ | [`docs/api/evd.md`](../api/evd.md) |
| Điều kiện trước | Lịch của mốc **đã công bố** (`SCH-23`) nên nhóm mới có bộ minh chứng và `lockAt`. Cần `tokenAdmin` (tag), `tokenStudent` (leader), `tokenLecturer`, `tokenCouncil`. |

**Ba khoá, đừng lẫn**: `LockAt` (`BR-18`, 00:00 ngày review − `finalizeCutoffHours`) chặn mọi đường ghi của nhóm · **niêm phong** (`BR-19`, job nền chạy tại `LockAt`) chặn **vĩnh viễn** · `BR-24` chặn **thành viên hội đồng** đọc bộ minh chứng tới khi niêm phong.

**Không có `DELETE` nào trong cả module**: tag chỉ vô hiệu hoá, tài liệu là bảng **chỉ thêm** (tải lên lại cùng tag = phiên bản mới), repository cũ chỉ bị `isActive = false`.

**Loại file xác định bằng CHỮ KÝ FILE, không bằng phần mở rộng** (`NFR-07`) → hai mã 415 khác nhau.

| Mã | Endpoint | Quyền | Gửi gì | Nhận gì | Lỗi cần thử | ✔ |
| --- | --- | --- | --- | --- | --- | --- |
| EVD-01 | `GET /artifact-types` | any | query `includeInactive` (mặc định `false`) | `200` ArtifactType[] { code, name, sortOrder, isActive } theo `sortOrder` — **không phân trang** (13 tag seed) | — (chỉ mã dùng chung) | ☐ |
| EVD-02 | `POST /artifact-types` | Admin | `code` ≤ 20 — **chỉ** chữ, số và `. _ -` (bắt buộc), `name` ≤ 100 (bắt buộc), `sortOrder` ≥ 0 (bỏ trống = xếp cuối) | `201` ArtifactType + header `Location: /api/v1/artifact-types/{code}` | 409 ARTIFACT_TYPE_CODE_TAKEN kèm `artifactTypeCode` | ☐ |
| EVD-03 | `PATCH /artifact-types/TestTag` | Admin | Field `null` = không đổi: `name` ≤ 100, `sortOrder` ≥ 0, `isActive` (`false` = vô hiệu hoá, `true` = bật lại) | `200` ArtifactType | 404 NOT_FOUND | ☐ |
| EVD-04 | `GET /rounds/{{roundId}}/teams/{{teamId}}/submission` | +member(team) \| +supervisor(team) \| +council(session) \| Admin — PM nhận 403 FORBIDDEN_ROLE | path `roundId`, `teamId` | `200` Submission { status (`Draft`\|`Finalized`\|`Sealed`), lockAt, **canUpload**, finalizedAt, sealedAt, isAutoFinalized, isIncomplete, commitSha, rowVersion, requiredTags[], missingRequiredTags[], artifacts[] } | 403 FORBIDDEN_ASSIGNMENT (thành viên hội đồng gọi khi bộ **chưa niêm phong** — `BR-24`) · 404 NOT_FOUND (nhóm chưa có bộ minh chứng, hoặc người gọi không liên quan) | ☐ |
| EVD-05 | `POST /rounds/{{roundId}}/teams/{{teamId}}/submission/artifacts` | Student +leader(team) | `multipart/form-data`: `artifactTypeCode` **bắt buộc** (tag phải `isActive`); **`file` HOẶC `externalUrl`** (`http`/`https`, ≤ 500); `changeNote` ≤ 500. File ≤ **50 MB**, loại trong `.pdf .docx .pptx .xlsx .md .zip`, **chữ ký khớp phần mở rộng** | `201` SubmissionArtifact { version (**hệ thống gán**, từ 1), downloadFileName `{ProjectCode}_{Milestone}_{Tag}_v{N}.{ext}`, sha256, isLatestOfTag, isFinal, hasFile } + header `Location` | 400 ARTIFACT_CONTENT_REQUIRED · 400 ARTIFACT_TYPE_INACTIVE_FOR_UPLOAD · 409 SUBMISSION_NOT_DRAFT kèm `submissionStatus` · 409 SUBMISSION_WINDOW_NOT_OPEN kèm `roundStatus` · 413 PAYLOAD_TOO_LARGE · 415 UNSUPPORTED_MEDIA_TYPE · 415 ARTIFACT_SIGNATURE_MISMATCH · 423 SUBMISSION_LOCK_PASSED kèm `lockAt` · 423 SUBMISSION_SEALED kèm `sealedAt` | ☐ |
| EVD-06 | `GET /submissions/{{submissionId}}/artifacts` | như `EVD-04` | query `artifactTypeCode` (lọc theo tag) | `200` SubmissionArtifact[] — **thứ tự ĐỔI theo tham số**: bỏ trống thì **mới nhất trước**; có tag thì **phiên bản cao nhất trước** | 403 FORBIDDEN_ASSIGNMENT · 404 NOT_FOUND | ☐ |
| EVD-07 | `GET /artifacts/{{artifactId}}/file` | như `EVD-04` | path `id` | `200` **Chính file**, `Content-Disposition: attachment` với tên hệ thống sinh. **Không có envelope** | 409 ARTIFACT_HAS_NO_FILE kèm `externalUrl` · 409 ARTIFACT_CHECKSUM_MISMATCH kèm `artifactId` | ☐ |
| EVD-08 | `POST /submissions/{{submissionId}}/finalize` | Student +leader(team) | Không có body | `200` Submission `status = Finalized`, `finalizedAt`, `finalizedByStudentId`. **`commitSha` vẫn `null`** | 400 SUBMISSION_EMPTY · 409 SUBMISSION_STATE_CONFLICT kèm `submissionStatus`, `expectedStatus` · 423 SUBMISSION_LOCK_PASSED · 423 SUBMISSION_SEALED | ☐ |
| EVD-09 | `POST /submissions/{{submissionId}}/unfinalize` | Student +leader(team) | Không có body | `200` Submission `status = Draft`; `finalizedAt` và `finalizedByStudentId` bị **xoá** (lịch sử nằm trong audit log) | 409 SUBMISSION_STATE_CONFLICT · 423 SUBMISSION_LOCK_PASSED · 423 SUBMISSION_SEALED | ☐ |
| EVD-10 | `GET /teams/{{teamId}}/repository` | +member(team) \| +supervisor(team) \| ProgramManager \| Admin | path `teamId` | `200` TeamRepository { provider: GitHub, owner, name, fullName, defaultBranch, isActive, lastSyncedAt, registeredByStudentId } — **`data` là `null` khi nhóm chưa khai** | 403 FORBIDDEN_ASSIGNMENT | ☐ |
| EVD-11 | `POST /teams/{{teamId}}/repository` | Student +leader(team) | `repository` ≤ 300 **bắt buộc** — nhận `owner/name`, URL đầy đủ, dạng có `.git`, và dạng có đường dẫn con (`/tree/main`); `defaultBranch` ≤ 100 (bỏ trống = nhánh mặc định GitHub báo) | `200` TeamRepository. **Mỗi nhóm MỘT repository đang hoạt động** — đăng ký lần nữa thì bản cũ `isActive = false`, **không** bị xoá | 400 REPOSITORY_URL_INVALID · 400 REPOSITORY_NOT_ACCESSIBLE kèm `repository` · 409 REPOSITORY_TAKEN_BY_ANOTHER_TEAM kèm `repository` · 503 DEPENDENCY_UNAVAILABLE | ☐ |

**Không test được niêm phong bằng API** — nó là job nền. Hai cách: chờ tới `lockAt` thật, hoặc sửa `lockAt` về quá khứ bằng SQL trên database dev rồi chờ ≤ 5 phút. Trên database mới **không có bộ nào đã niêm phong**, nên cách thực dụng là: nộp đủ tài liệu, rồi `UPDATE Submissions SET LockAt = SYSUTCDATETIME() WHERE Id = <id>` và chờ ≤ 5 phút để job niêm phong chạy. Có một bộ `Sealed` rồi mới test được `SUBMISSION_SEALED`, hồ sơ minh chứng (`OBS-26`), ANL snapshot và AI.

⚠ **Phân biệt sâu `.docx` / `.pptx` / `.xlsx` / `.zip` chưa làm** — bốn định dạng dùng cùng chữ ký `PK`, nên đổi tên `.xlsx` thành `.docx` sẽ **lọt**. Mục tiêu của `NFR-07` là chặn file thực thi đổi tên, không phải phân loại ba biến thể của một container.

---

## Đợt 7 — OBS · Ghi nhận của các nguồn

| | |
| --- | --- |
| Function | FR-OBS-01…11 |
| Số request | **26** |
| Hợp đồng đầy đủ | [`docs/api/obs.md`](../api/obs.md) |
| Điều kiện trước | `reviewSessionId` từ `SCH-14` (lượt ở mốc `Reviewing`, bộ minh chứng đã `Sealed`); `councilEmail` **đúng là thành viên hội đồng của lượt đó**; `roundId`, `teamId`, `studentId`, `claimDefinitionId`. |

Đây là nơi **con người ghi lại thứ họ quan sát được**. Không có module này thì nền tảng trở thành *AI chấm điểm* — đúng thứ `BR-08` và `BR-22` cấm.

**Ba khoá ở ba thời điểm khác nhau:** niêm phong (`BR-40`) làm đánh giá **Internal** và bảng đóng góp thành chỉ đọc (`423 OBSERVATION_SEALED`) · buổi hội đồng bắt đầu khoá điểm OGA (`423 OGA_SCORES_LOCKED`) · khoá đánh giá (`BR-31`) **MỞ** bằng chứng Industry và từ đó mỗi lần sửa External phải kèm ghi chú (`400 JUDGMENT_NOTE_REQUIRED`).

Hai khoá đầu **đóng** dữ liệu, khoá thứ ba **mở** — chúng bảo vệ cùng một điều: không ai được sửa trụ của mình sau khi đã nhìn thấy trụ khác.

| Mã | Endpoint | Quyền | Gửi gì | Nhận gì | Lỗi cần thử | ✔ |
| --- | --- | --- | --- | --- | --- | --- |
| OBS-01 | `GET /rounds/{{roundId}}/teams/{{teamId}}/internal-judgments` | đọc: GVHD của nhóm, hội đồng của lượt, Admin — sinh viên và PM nhận 403 FORBIDDEN_ROLE | path `roundId`, `teamId` | `200` InternalJudgmentSet { isReadOnly, sealedAt, claims[] = ClaimObservationSlot } — **mỗi ô được trả về cả khi chưa ai ghi gì** (`status = null`, `rowVersion = 0`) | 403 FORBIDDEN_ASSIGNMENT · 404 NOT_FOUND | ☐ |
| OBS-02 | `PUT /rounds/{{roundId}}/teams/{{teamId}}/internal-judgments` | Lecturer +supervisor(team) | `claims[]`: `claimDefinitionId` **bắt buộc** (phải thuộc khung của mốc và có nguồn **ghi tay** ở trụ Internal); `studentId` bắt buộc với nhận định `Individual`, **phải bỏ trống** với `Team`; **một trong** `level`/`yesNo`/`number` theo `valueType`; `unavailable` bool (`true` = trụ này không có số liệu, khi đó ba field giá trị **phải bỏ trống**); `note`, `evidenceRefs` | `200` InternalJudgmentSet đã cập nhật | 423 OBSERVATION_SEALED kèm `sealedAt` · 400 CLAIM_NOT_IN_ROUND_FRAMEWORK · 400 CLAIM_SOURCE_NOT_MANUAL · 400 CLAIM_VALUE_INVALID kèm `claimValueType` · 400 CLAIM_STUDENT_SCOPE_MISMATCH | ☐ |
| OBS-03 | `GET /rounds/{{roundId}}/teams/{{teamId}}/contributions` | đọc: nhiều vai | path `roundId`, `teamId` | `200` ContributionSet { totalSharePercent, isConfirmed, supervisorConfirmedAt, rows[] { studentId, roleTitle, developmentWork, documentationWork, **ownedPaths[]**, manHours, sharePercent, note } } | 403 FORBIDDEN_ASSIGNMENT | ☐ |
| OBS-04 | `PUT /rounds/{{roundId}}/teams/{{teamId}}/contributions` | Student +leader(team) | `rows[]` — bảng phải phủ **ĐÚNG** danh sách thành viên: không thiếu ai, không có người ngoài. `studentId`, `roleTitle` ≤ 100, `manHours` ≥ 0, `sharePercent` 0–100 (**tổng = 100**) bắt buộc; `developmentWork`/`documentationWork` ≤ 1000, `ownedPaths` (mẫu glob, **mỗi dòng một mẫu**, ≤ 2000), `note` ≤ 1000 | `200` ContributionSet | 400 VALIDATION_FAILED (tổng ≠ 100, dòng trùng sinh viên) · 400 CONTRIBUTION_MEMBERS_MISMATCH kèm `missingStudentIds`, `unexpectedStudentIds` · 423 OBSERVATION_SEALED | ☐ |
| OBS-05 | `POST /rounds/{{roundId}}/teams/{{teamId}}/contributions/confirm` | Lecturer +supervisor(team) | Không có body. Đóng dấu xác nhận lên **mọi** dòng của bảng | `200` ContributionSet với `isConfirmed = true`, `supervisorConfirmedAt` | 400 CONTRIBUTION_SHARE_SUM_INVALID kèm `totalSharePercent` (bảng rỗng cũng vào đây) · 423 OBSERVATION_SEALED | ☐ |
| OBS-06 | `GET /teams/{{teamId}}/oga-scores` | đọc: GVHD của nhóm, Admin — sinh viên và PM nhận 403 FORBIDDEN_ROLE | path `teamId` | `200` OgaScoreSet { components[] (trọng số và điểm sàn **của kỳ**), students[] { parts[] { reportNo, score, isBelowMinimum, isLocked }, **currentOga**, partsBelowMinimum[] }, lock { eligibilityCommitteeStartedAt, defenseCommitteeStartedAt, **lockedReportNumbers[]** } } | 403 FORBIDDEN_ASSIGNMENT | ☐ |
| OBS-07 | `PUT /teams/{{teamId}}/oga-scores` | Lecturer +supervisor(team) | `scores[]`: `studentId` (phải là thành viên nhóm), `reportNo` 1–7 (phải có trong cấu hình OGA của **kỳ**), `score` 0–10 — cả ba bắt buộc | `200` OgaScoreSet đã cập nhật | 423 OGA_SCORES_LOCKED kèm `lockedReportNumbers`, `ogaLockedAt` · 409 OGA_COMPONENTS_NOT_CONFIGURED · 400 OGA_COMPONENT_NOT_IN_TERM · 400 ATTENDANCE_STUDENT_NOT_IN_TEAM | ☐ |
| OBS-08 | `GET /rounds/{{roundId}}/teams/{{teamId}}/individual-eligibility` | đọc: sinh viên (chỉ dòng của mình), GVHD của nhóm, hội đồng của lượt, Admin — PM nhận 403 FORBIDDEN_ROLE | path `roundId`, `teamId`. **Không có endpoint ghi** — tính lại mỗi lần đọc từ điểm OGA và tỉ lệ dự họp GVHD đã nhập | `200` IndividualEligibility[] { meetsOgaPartFloor (`A3`), currentOga, meetsOgaAverage (`S1`), supervisorMeetingRate, meetsMeetingAttendance (`S2`), **isEligible**, reasonCodes[] } | 403 FORBIDDEN_ASSIGNMENT | ☐ |
| OBS-09 | `GET /review-sessions/{{reviewSessionId}}/external-judgments` | đọc: nhiều vai · ghi: Lecturer +council(session) | path `id` | `200` ExternalJudgmentSet { sessionStatus, judgmentLockedAt, **isIndustryVisible**, claims[], **industryEvidence** } | 403 FORBIDDEN_ASSIGNMENT (không ở hội đồng của lượt) | ☐ |
| OBS-10 | `PUT /review-sessions/{{reviewSessionId}}/external-judgments` | Lecturer +council(session) | Body giống `OBS-02`. Ghi được **cả trước và sau** khi khoá, nhưng **sau khi khoá mỗi lần đổi giá trị PHẢI kèm `note`** | `200` ExternalJudgmentSet; `initialValue` **giữ nguyên** sau khi khoá | 409 REVIEW_SESSION_NOT_IN_PROGRESS kèm `sessionStatus` · 400 JUDGMENT_NOTE_REQUIRED | ☐ |
| OBS-11 | `GET /review-sessions/{{reviewSessionId}}/demo-results` | đọc: nhiều vai | path `id` | `200` DemoResultSet { demoBuildSha, sealedCommitSha, **isCommitMismatch**, transactionCheckUseCaseIds[] (**CỐ ĐỊNH cho một lượt**), workflows[], useCases[] { teamStatus (Internal), demoResult (External), **isCompleted**, isContradictedByDemo } } | 403 FORBIDDEN_ASSIGNMENT | ☐ |
| OBS-12 | `PUT /review-sessions/{{reviewSessionId}}/demo-results` | Lecturer +council(session) | `demoBuildSha` 40 ký tự hex (bỏ trống = **giữ giá trị cũ**); `workflows[]` { workflowId, demoResult, demoNote }; `useCases[]` { useCaseId, demoResult, demoTransactionsVerified }. `demoResult` ∈ `NotDemoed`\|`Passed`\|`Failed` | `200` DemoResultSet đã cập nhật | 400 DEMO_TARGET_NOT_IN_TEAM · 409 REVIEW_SESSION_NOT_IN_PROGRESS | ☐ |
| OBS-13 | `GET /review-sessions/{{reviewSessionId}}/demo-issues` | đọc: nhiều vai | path `id` | `200` DemoIssueSet { minorCount (không nuôi nhận định nào), **logicErrorCount** (nuôi `B3`), **showStopperCount** (nuôi `B4`), items[] { id, sequence, severity, title, stepsToReproduce, screenshotStorageKey, workflowId, recordedByName } } | 403 FORBIDDEN_ASSIGNMENT | ☐ |
| OBS-14 | `POST /review-sessions/{{reviewSessionId}}/demo-issues` | Lecturer +council(session) | `severity` (`Minor`\|`LogicError`\|`ShowStopper`) + `title` ≤ 300 bắt buộc; `stepsToReproduce` ≤ 2000, `screenshotStorageKey` ≤ 500, `workflowId` (phải thuộc nhóm của lượt) | `201` DemoIssueSet hoặc DemoIssue vừa tạo | 400 DEMO_TARGET_NOT_IN_TEAM · 409 REVIEW_SESSION_NOT_IN_PROGRESS | ☐ |
| OBS-15 | `PATCH /review-sessions/{{reviewSessionId}}/demo-issues/{{demoIssueId}}` | Lecturer +council(session) — **mọi** thành viên hội đồng của lượt, không chỉ người đã ghi | Như `OBS-14` | `200` DemoIssueSet đã cập nhật | 400 DEMO_TARGET_NOT_IN_TEAM · 409 REVIEW_SESSION_NOT_IN_PROGRESS · 404 NOT_FOUND | ☐ |
| OBS-16 | `DELETE /review-sessions/{{reviewSessionId}}/demo-issues/{{demoIssueId}}` | Lecturer +council(session) | path `id`, `issueId` | `204` `204` không body | 409 REVIEW_SESSION_NOT_IN_PROGRESS · 404 NOT_FOUND | ☐ |
| OBS-17 | `GET /review-sessions/{{reviewSessionId}}/attendance` | đọc: nhiều vai | path `id` | `200` AttendanceSet { **isComplete** (điều kiện đóng buổi), rows[] { studentId, **isPresent** (`null` = chưa điểm danh người này), absenceReason, recordedAt } } | 403 FORBIDDEN_ASSIGNMENT | ☐ |
| OBS-18 | `PUT /review-sessions/{{reviewSessionId}}/attendance` | Lecturer +council(session) | `rows[]`: `studentId` (phải là thành viên nhóm của lượt) + `isPresent` bắt buộc; `absenceReason` ≤ 500 **tuỳ chọn** — vắng không lý do vẫn ghi nhận được | `200` AttendanceSet với `isComplete` cập nhật | 400 ATTENDANCE_STUDENT_NOT_IN_TEAM · 409 REVIEW_SESSION_NOT_IN_PROGRESS | ☐ |
| OBS-19 | `POST /review-sessions/{{reviewSessionId}}/open` | Lecturer +council(session); mốc có vai `Chair` thì **chỉ Chủ tịch** | Không có body. Điều kiện: bộ minh chứng đã `Sealed`, lượt đang `Scheduled` | `200` ReviewSessionState { status: `InProgress`, judgmentLockedAt: null, **actedByCouncilRole**, snapshotCount: 0, isIndustryVisible: false } | 409 SUBMISSION_NOT_SEALED · 409 REVIEW_SESSION_NOT_OPENABLE (đã `Completed` hoặc `Cancelled`) · 403 FORBIDDEN_ASSIGNMENT (không phải Chủ tịch ở mốc có vai đó) | ☐ |
| OBS-20 | `POST /review-sessions/{{reviewSessionId}}/lock-judgments` | như `OBS-19` | Không có body. Điều kiện: lượt `InProgress`, **chưa khoá lần nào** | `200` ReviewSessionState { judgmentLockedAt, **snapshotCount** (số quan sát External vừa được chụp `initialValue`), **isIndustryVisible: true** } | 409 JUDGMENTS_ALREADY_LOCKED · 409 REVIEW_SESSION_NOT_IN_PROGRESS | ☐ |
| OBS-21 | `POST /review-sessions/{{reviewSessionId}}/close` | như `OBS-19` | Không có body. Điều kiện: **đã khoá đánh giá** và **đã điểm danh đủ** | `200` ReviewSessionState { status: `Completed`, snapshotCount: 0 } | 409 JUDGMENTS_NOT_LOCKED · 409 ATTENDANCE_INCOMPLETE kèm `missingStudentIds` · 403 FORBIDDEN_ASSIGNMENT | ☐ |
| OBS-22 | `GET /review-sessions/{{reviewSessionId}}/minutes` | Lecturer +council(session) | path `id` | `200` MinuteSet { isReadOnly, **myCouncilRole**, entries[] { id, sequence, authorName, content, lastEditedByName, **rowVersion**, **canEdit** } } | 403 FORBIDDEN_ASSIGNMENT | ☐ |
| OBS-23 | `POST /review-sessions/{{reviewSessionId}}/minutes` | Lecturer +council(session) | `content` ≤ 2000 **bắt buộc** | `201` MinuteEntry vừa tạo (hoặc MinuteSet) kèm `rowVersion` | 409 MINUTES_READ_ONLY (lượt đã `Completed`/`Cancelled`) · 403 FORBIDDEN_ASSIGNMENT | ☐ |
| OBS-24 | `PATCH /minutes/{{minuteEntryId}}` | Tác giả sửa dòng của mình · `Chair` và `Secretary` sửa **mọi** dòng | `content` ≤ 2000 **bắt buộc**. Header **`If-Match` BẮT BUỘC** — gửi `rowVersion` của dòng đang nhìn (nhận cả `"3"` lẫn `3`) | `200` MinuteEntry đã cập nhật; `lastEditedByUserId` được ghi khi người sửa khác tác giả | **428 PRECONDITION_REQUIRED** (thiếu `If-Match`) · 409 MINUTE_ENTRY_CONFLICT kèm `currentContent`, `currentRowVersion` · 409 MINUTES_READ_ONLY · 403 FORBIDDEN_ASSIGNMENT | ☐ |
| OBS-25 | `DELETE /minutes/{{minuteEntryId}}` | như `OBS-24` | Header **`If-Match` BẮT BUỘC** | `204` `204` không body | 428 PRECONDITION_REQUIRED · 409 MINUTE_ENTRY_CONFLICT · 409 MINUTES_READ_ONLY · 403 FORBIDDEN_ASSIGNMENT | ☐ |
| OBS-26 | `GET /submissions/{{submissionId}}/dossier` | +supervisor(team) \| +council(session) \| Admin — sinh viên và PM nhận 403 FORBIDDEN_ROLE | path `submissionId` | `200` EvidenceDossier { sealedAt, commitSha, isIncomplete, traceability (ma trận của `FR-REG-10`), useCases { registeredCount, completedCount, **completionRate**, mediumCompletedCount, claimedButNotVerifiedCount }, contributions[], observations[], individualEligibility[], **isIndustryMasked**, industry { observations[], commitTimeline[], commitShares[], **aiFindings[]**, unavailableReason } } | 409 DOSSIER_NOT_AVAILABLE (bộ chưa niêm phong) · 403 FORBIDDEN_ASSIGNMENT | ☐ |

⚠ **`FR-OBS-11` chưa có kênh realtime (SignalR)** — mọi đường **ghi** biên bản đã qua REST đúng thiết kế, nhưng client phải **tự nạp lại** `OBS-22` để thấy dòng của người khác, nên **ngưỡng 2 giây của `NFR-03` chưa đạt**. Khi demo nhiều người cùng ghi biên bản, nhớ tải lại.

**Thứ tự ba thao tác buổi KHÔNG đảo được**: `OBS-19` mở → `OBS-20` khoá đánh giá → `OBS-21` đóng. Ở mốc có vai `Chair` thì **chỉ Chủ tịch** gọi được ba cái đó; ở Review 1 và Review 2 (không khai `Chair`) thì **mọi thành viên hội đồng** đều được.

---

## Đợt 8 — ANL · Analytics Engine

| | |
| --- | --- |
| Function | FR-ANL-01…04 |
| Số request | **5** |
| Hợp đồng đầy đủ | [`docs/api/anl.md`](../api/anl.md) |
| Điều kiện trước | Nhóm đã khai repository (`EVD-11`) và job đồng bộ đã chạy ít nhất một lần (hoặc chạy tay `ANL-02`). Cần `roundId`, `teamId`, `submissionId` của một bộ **đã niêm phong**. |

**Ba điều áp cho cả module:**

1. **Commit merge bị loại khỏi mọi số đo đóng góp** → tổng commit ở đây **không khớp** con số trên GitHub; dashboard trả `mergeCommitCount` riêng để giải thích chỗ lệch.
2. **`null` không phải `0`** — `null` = chưa đo được, `0` = đo được và bằng 0. Hai thứ dẫn tới hai câu hỏi khác nhau của hội đồng (`BR-34`).
3. **Thành viên hội đồng bị chặn tới khi lượt khoá đánh giá** (`BR-31`) → `403 FORBIDDEN_BEFORE_JUDGMENT_LOCK`. **GVHD không chịu quy tắc này** — họ xem suốt kỳ, có chủ ý.

| Mã | Endpoint | Quyền | Gửi gì | Nhận gì | Lỗi cần thử | ✔ |
| --- | --- | --- | --- | --- | --- | --- |
| ANL-01 | `GET /metric-definitions` | any | Không có tham số | `200` MetricDefinition[] (6 dòng) { key, name, unit, provider, scope, higherIsBetter, **description = công thức tính**, feedsClaimCodes[] } — **không phân trang** | — không có mã riêng | ☐ |
| ANL-02 | `POST /teams/{{teamId}}/repository/sync` | ProgramManager \| Lecturer +supervisor(team) \| Student +leader(team) | Không có body | `200` RepositorySyncResult { repositoryId, fullName, newCommitCount, newCommitFileCount, pullRequestCount, syncedAt, unavailableReason: **luôn `null` ở endpoint này** } | 409 REPOSITORY_NOT_REGISTERED · 429 REPOSITORY_SYNC_TOO_SOON kèm `extensions.retryAfterSeconds` · 503 ANALYTICS_PROVIDER_UNAVAILABLE | ☐ |
| ANL-03 | `GET /submissions/{{submissionId}}/analytics-snapshot` | +member(team) \| +supervisor(team) \| ProgramManager; +council(session) **+judgment-locked** | path `submissionId` | `200` AnalyticsSnapshot { snapshotId, commitSha, status (`Running`\|`Succeeded`\|`Failed`), collectedAt, toolVersions, errorMessage, values[] { metricKey, studentId, value, unit } } — snapshot **mới nhất** của bộ đó | 409 ANALYTICS_SNAPSHOT_NOT_AVAILABLE · 403 FORBIDDEN_BEFORE_JUDGMENT_LOCK | ☐ |
| ANL-04 | `GET /teams/{{teamId}}/analytics` | như `ANL-03` | query `roundId` (tuỳ chọn) — mốc để đọc bảng đóng góp đã khai; bỏ trống thì `declaredSharePercent` và `deltaPercent` là `null`, mọi số đo GitHub vẫn đầy đủ | `200` TeamAnalytics { repositoryFullName, lastSyncedAt, contributingCommitCount, mergeCommitCount, weeklyCommits[], students[] { gitHubUsername, declaredSharePercent, commitSharePercent, **deltaPercent** (khai − thật, tính sẵn ở server), ownedPathCommitSharePercent, commitCount, weeklyCommits[] }, pullRequestReviewRatioPercent, pullRequestCount, qualityTrend[] } | 403 FORBIDDEN_BEFORE_JUDGMENT_LOCK | ☐ |
| ANL-05 | `GET /teams/{{teamId}}/early-warnings` | như `ANL-03` | query `roundId` **BẮT BUỘC** — ngưỡng được tra từ khung của chính mốc này | `200` EarlyWarningSet { milestoneType, **evaluatedAgainstFrameworkCode**, generatedAt, warnings[] { key, **value**, **threshold**, studentId, studentName } } | 403 FORBIDDEN_BEFORE_JUDGMENT_LOCK · 400 VALIDATION_FAILED (thiếu `roundId`) | ☐ |

**Hai phần tự động không có endpoint**: đồng bộ định kỳ mỗi **6 giờ** (`FR-ANL-01`) và chụp snapshot sau niêm phong (`FR-ANL-02`, job **5 phút**).

⚠ **Hai khúc mắc đã biết**: `line_coverage` và mọi metric SonarQube **chưa có dữ liệu** (chưa nối SonarQube, chưa có đường nhận Cobertura XML) — chúng **vắng mặt** khỏi response thay vì trả `0`. Và snapshot có thể trả `Succeeded` với `values: []` mà **không nói vì sao** (xem `be-open-issues.md` mục 2).

---

## Đợt 9 — AI · AI Assessment Service

| | |
| --- | --- |
| Function | FR-AI-01…05 |
| Số request | **9** |
| Hợp đồng đầy đủ | [`docs/api/ai.md`](../api/ai.md) |
| Điều kiện trước | `submissionId` của một bộ **đã niêm phong**; `tokenLecturer` là GVHD của nhóm đó, `tokenCouncil` ở hội đồng của lượt; `tokenAdmin` cho hai endpoint cấu hình kỳ. |

**AI là tư vấn, không phải người chấm.** Nó chạy theo yêu cầu, chỉ trên bộ minh chứng **đã niêm phong**, và mọi nhận xét **đều do một người xác nhận hoặc bỏ qua** (`FR-AI-04`).

1. **GVHD và hội đồng chịu hai luật khác nhau** — cả hai bấm chạy được, nhưng **hội đồng chỉ thấy `status`** tới khi lượt khoá đánh giá (`BR-31`); GVHD đọc kết quả ngay (`BR-40`).
2. **Một lần chạy lỗi KHÔNG phải lỗi HTTP** — run về `Failed` kèm `error`, quan sát Industry thành *thiếu bằng chứng*, nhận định vẫn đối chiếu bằng các nguồn còn lại (`BR-34`). **Không endpoint nào ở đây trả `503`.**
3. **AI đánh giá SẢN PHẨM, không đánh giá người** (`BR-22`) — email và mã sinh viên bị bỏ khỏi prompt (`NFR-26`).

| Mã | Endpoint | Quyền | Gửi gì | Nhận gì | Lỗi cần thử | ✔ |
| --- | --- | --- | --- | --- | --- | --- |
| AI-01 | `POST /submissions/{{submissionId}}/ai-runs` | Lecturer + (+supervisor(team) \| +council(session)) | Body **tuỳ chọn**: `forceRerun` bool (mặc định `false`) — `true` = chạy mới dù đã có lần chạy dùng lại được | `202` AiRun { id, submissionId, commitSha, model, promptVersion, status: `Queued`, **reused**, claimResultCount: 0, findingCount: 0 } → **poll `AI-03`** | 409 AI_DISABLED_FOR_TERM · 409 AI_PROVIDER_NOT_CONFIGURED · 409 AI_SUBMISSION_NOT_SEALED kèm `submissionStatus` · 409 AI_RUN_IN_PROGRESS kèm `runId`, `runStatus` · 409 AI_BUDGET_EXCEEDED kèm `usedTokens`, `budgetTokens` · 409 AI_NO_CHECKS_IN_FRAMEWORK | ☐ |
| AI-02 | `GET /submissions/{{submissionId}}/ai-runs` | như `AI-01` | path `id` | `200` AiRun[] mới nhất trước — **không phân trang** | 403 FORBIDDEN_ASSIGNMENT (không phải GVHD cũng không ở hội đồng) | ☐ |
| AI-03 | `GET /ai-runs/{{aiRunId}}` | như `AI-01` | path `id` | `200` AiRun — dừng poll khi `status` là `Succeeded` hoặc `Failed`; kèm `promptTokens`, `completionTokens`, `estimatedCostUsd`, `error` | 404 NOT_FOUND · 403 FORBIDDEN_ASSIGNMENT | ☐ |
| AI-04 | `GET /ai-runs/{{aiRunId}}/claim-results` | +supervisor(team) \| +council(session) **+judgment-locked** | path `id` | `200` AiClaimResult[] theo thứ tự nhận định của khung — { claimCode, claimTitle, valueType, level/yesNo/number, confidence, rationale, **evidenceLocations[]** (luôn ≥ 1 phần tử), **isAiGenerated: true** }. Lần chạy chưa xong trả **mảng rỗng**, không phải lỗi | 403 FORBIDDEN_BEFORE_JUDGMENT_LOCK | ☐ |
| AI-05 | `GET /ai-runs/{{aiRunId}}/findings` | như `AI-04` | query `status` (`Open`\|`Confirmed`\|`Dismissed`); bỏ trống = mọi trạng thái | `200` AiFinding[] **nặng trước** rồi theo thứ tự gốc — { sequence, claimCode, findingType (`DocCodeInconsistency`\|`Risk`\|`Recommendation`), severity (`Low`\|`Medium`\|`High`), title, detail, evidenceLocations[], status, reviewedByUserId, reviewNote, isAiGenerated } | 403 FORBIDDEN_BEFORE_JUDGMENT_LOCK | ☐ |
| AI-06 | `POST /ai-findings/{{aiFindingId}}/confirm` | như `AI-04` | Body **tuỳ chọn**: `note` ≤ 2000 — **không bắt buộc ở cả hai hướng** | `200` AiFinding với `status = Confirmed`, `reviewedByUserId`, `reviewedAt` | 409 AI_FINDING_ALREADY_REVIEWED kèm `findingStatus`, `reviewedAt` · 403 FORBIDDEN_BEFORE_JUDGMENT_LOCK | ☐ |
| AI-07 | `POST /ai-findings/{{aiFindingId}}/dismiss` | như `AI-04` | Body **tuỳ chọn**: `note` ≤ 2000 | `200` AiFinding với `status = Dismissed` | 409 AI_FINDING_ALREADY_REVIEWED · 403 FORBIDDEN_BEFORE_JUDGMENT_LOCK | ☐ |
| AI-08 | `GET /terms/{{termId}}/ai-settings` | Admin | path `id` | `200` TermAiSettings { aiEnabled, model, promptVersion, roundTokenBudget, **providerConfigured**, dataSentToProvider[], dataNeverSent[] } | 404 NOT_FOUND · 403 FORBIDDEN_ROLE với `tokenPm` | ☐ |
| AI-09 | `PUT /terms/{{termId}}/ai-settings` | Admin | `aiEnabled` bool **bắt buộc** | `200` TermAiSettings đã cập nhật | 404 NOT_FOUND · 400 VALIDATION_FAILED | ☐ |

⚠ **Ở máy dev `Ai:ApiKey` để trống là MẶC ĐỊNH và hợp lệ** → `AI-01` trả `409 AI_PROVIDER_NOT_CONFIGURED`. Đó không phải bug; muốn test luồng thật thì điền `Ai:ApiKey` trong `appsettings.Development.json`.

⚠ **Không có dữ liệu AI nào sẵn** — backend không còn seeder nghiệp vụ, nên mọi `AiRun` ở đợt này phải tự tạo qua `AI-01` trên một bộ minh chứng **đã niêm phong**.

---

## Đợt 10 — TRI · Đối chiếu ba nguồn và quyết định

| | |
| --- | --- |
| Function | FR-TRI-01…14 |
| Số request | **25** |
| Hợp đồng đầy đủ | [`docs/api/tri.md`](../api/tri.md) |
| Điều kiện trước | Một lượt đã **khoá đánh giá** (`OBS-20`) với đủ ba trụ đã ghi. `tokenCouncil` ở hội đồng của lượt; `tokenStudent` là leader của nhóm; `tokenPm` cho carry-over. |

Đây là **lõi của hệ thống**; mười một module kia tồn tại để cấp dữ liệu cho nó. **Ba luật, cả ba được ép ở backend:**

1. **Không bình quân ba trụ.** Hai trụ `Pass` + một trụ `Fail` KHÔNG thành `NeedsRevision` — đó là một **xung đột** mà hội đồng phải đọc minh chứng rồi chốt (`FR-TRI-04`).
2. **Giá trị `External` thắng khi các nguồn đồng thuận** (`BR-33`).
3. **Hội đồng không chọn kết luận TỐT HƠN gợi ý** (`BR-28`) → `400 OUTCOME_BETTER_THAN_SUGGESTED`. SRS nói nguyên văn *enforced by the backend*, nên giao diện **không** được biến nó thành cảnh báo bỏ qua được.

**Sinh viên chỉ thấy quyết định đã `Published`** (`BR-23`) — quyết định chưa công bố trả **`404`** với họ, không phải `403`.

| Mã | Endpoint | Quyền | Gửi gì | Nhận gì | Lỗi cần thử | ✔ |
| --- | --- | --- | --- | --- | --- | --- |
| TRI-01 | `GET /review-sessions/{{reviewSessionId}}/triangulation-matrix` | +council(session) \| +supervisor(team) \| ProgramManager (cột Internal bị che khi không phụ trách nhóm) \| Admin — sinh viên nhận 403 FORBIDDEN_ROLE | path `id` | `200` TriangulationMatrix { outcomeMode, judgmentLockedAt, **industryMasked**, algorithmVersion, **conflictCount**, pendingCount, rows[] { claimCode, category, requiredSources[], result (ClaimResult \| null), cells[] { source, origin, status, value/level/yesNo/number, initialValue, evidenceRefs, aiRunId, snapshotId, **masked** } } } | 403 FORBIDDEN_ASSIGNMENT | ☐ |
| TRI-02 | `GET /review-sessions/{{reviewSessionId}}/claim-results` | như `TRI-01` | query `status` (`Pending`\|`SingleSource`\|`Consistent`\|`Conflict`\|`Resolved`); bỏ trống = mọi trạng thái | `200` ClaimResult[] { status, sourceCount, spread, finalValue, **finalValueSource** (`Internal`\|`External`\|`Industry`\|`Council`), verdict, ceiling, **insufficientEvidence**, resolutionNote, algorithmVersion, computedAt, **rowVersion** } — **không phân trang** | 403 FORBIDDEN_ASSIGNMENT | ☐ |
| TRI-03 | `POST /claim-results/{{claimResultId}}/resolve` | +council(session) **+judgment-locked** | `rowVersion` **bắt buộc** (lấy từ `ClaimResult` đang nhìn), `note` **bắt buộc** ≤ 2000 (không được rỗng), và **một trong** `level` / `yesNo` / `number` theo `valueType` | `200` ClaimResult với `status = Resolved`, `finalValueSource = Council`, `resolvedByLecturerId`, `resolvedAt` | 409 CLAIM_RESULT_NOT_IN_CONFLICT kèm `claimResultStatus` · 400 RESOLUTION_VALUE_OUT_OF_RANGE kèm `minObservedValue`, `maxObservedValue` · 400 CLAIM_VALUE_INVALID · 409 CONFLICT kèm `currentRowVersion` · 403 FORBIDDEN_BEFORE_JUDGMENT_LOCK | ☐ |
| TRI-04 | `GET /review-sessions/{{reviewSessionId}}/suggested-outcome` | **chỉ** +council(session) | path `id` | `200` SuggestedOutcome { **teamOutcome** (mức trần thấp nhất của các nhận định cấp nhóm; `null` = gợi ý là `Pass`), teamReasonClaimCodes[], students[] (đã áp `BR-35`), unsettledMandatoryClaimCodes[], **unsettledBlocksApproval** } | 409 OUTCOME_MODE_NOT_CLAIM_CEILING · 403 FORBIDDEN_ASSIGNMENT | ☐ |
| TRI-05 | `GET /review-sessions/{{reviewSessionId}}/decision` | +council(session) \| +supervisor(team) \| ProgramManager \| +member(team) **+published** | path `id` | `200` Decision { status, frameworkVersion, minutes (đã ghép kèm tên tác giả), **suggestedOutcome** (người KHÔNG sửa được), finalOutcome, **effectiveOutcome**, outcomeNote, revisionDueAt, followUpResult, submittedForApprovalAt, publishedLate, rowVersion, studentOutcomes[] (sinh viên chỉ nhận dòng của chính mình), approvals[], actionItems[], **councilMemberCount** } | 404 NOT_FOUND (chưa có quyết định, **hoặc** sinh viên gọi khi chưa `Published` — `BR-23`) | ☐ |
| TRI-06 | `POST /review-sessions/{{reviewSessionId}}/decision` | +council(session) | Không có body | `201` Decision `Draft` với **gợi ý đã tính sẵn** và **biên bản đã ghép**; `finalOutcome` để trống cho hội đồng điền | 409 DECISION_ALREADY_EXISTS kèm `decisionId` | ☐ |
| TRI-07 | `PATCH /decisions/{{decisionId}}` | +council(session) — chỉ khi `status = Draft` | `finalOutcome` (`Pass`\|`PassWithRevisions`\|`RetakeDefense2`\|`Redo`), `outcomeNote` ≤ 2000 (**BẮT BUỘC khi chọn xấu hơn gợi ý**), `revisionDueAt` ISO-8601 UTC (**BẮT BUỘC với `PassWithRevisions`**), `studentOutcomes[]` { studentId, finalOutcome, outcomeNote } (chỉ sửa người có trong mảng) | `200` Decision đã cập nhật | 409 DECISION_NOT_EDITABLE kèm `decisionStatus` · **400 OUTCOME_BETTER_THAN_SUGGESTED** kèm `suggestedOutcome`, `reasonClaimCodes` · 400 OUTCOME_NOTE_REQUIRED · 400 STUDENT_OUTCOME_BETTER_THAN_TEAM kèm `teamOutcome` · 400 REVISION_PLAN_REQUIRED · 409 OUTCOME_MODE_NOT_CLAIM_CEILING | ☐ |
| TRI-08 | `POST /decisions/{{decisionId}}/submit-for-approval` | +council(session) | Không có body | `200` Decision `status = PendingApproval`, `submittedForApprovalAt` (mốc tính hạn công bố của `BR-29`) | 400 MANDATORY_CLAIMS_UNSETTLED kèm `pendingClaimCodes`, `conflictClaimCodes` · 400 STUDENT_OUTCOMES_INCOMPLETE kèm `missingStudentIds` · 400 DEFENSE_SCORES_INCOMPLETE kèm `missingCellCount` · 409 PASS_THRESHOLD_NOT_CONFIGURED | ☐ |
| TRI-09 | `POST /decisions/{{decisionId}}/approve` | +council(session) | Không có body | `200` Decision — thành `Approved` khi **MỌI** thành viên hội đồng đã ký (`BR-09`, mẫu số là `councilMemberCount`) | 409 DECISION_STATUS_INVALID kèm `requiredStatus` · 409 DECISION_ALREADY_SIGNED kèm `signedAt` | ☐ |
| TRI-10 | `POST /decisions/{{decisionId}}/reject` | +council(session) | `comment` **BẮT BUỘC** | `200` Decision về `Draft`; **một lần từ chối xoá sạch mọi chữ ký** | 409 DECISION_STATUS_INVALID · 400 REJECTION_COMMENT_REQUIRED | ☐ |
| TRI-11 | `POST /decisions/{{decisionId}}/publish` | +council(session) | Không có body. Điều kiện: quyết định đã `Approved` | `200` Decision `Published` — đặt `effectiveOutcome`, (mốc ma trận điểm) **chụp bảng điểm** và kết quả từng sinh viên, (Review 2) chốt danh sách demo workflow, khép các hạng mục Council 2 đã xử lý, rồi **thông báo cho nhóm** | 409 DECISION_STATUS_INVALID (chưa `Approved`) · 409 PASS_THRESHOLD_NOT_CONFIGURED | ☐ |
| TRI-12 | `GET /decisions/{{decisionId}}/minutes-document` | +council(session) \| +supervisor(team) \| ProgramManager \| +member(team) **+published** | path `id` | `200` DecisionDocument { teamCode, roundName, status, publishedAt, minutes, **revisionSheet** (`null` khi quyết định không có mục cần xử lý nào), finalOutcome, effectiveOutcome, revisionDueAt, frameworkVersion } | 404 NOT_FOUND (sinh viên gọi khi chưa `Published`) | ☐ |
| TRI-13 | `GET /decisions/{{decisionId}}/score-sheet` | như `TRI-12` | path `id` | `200` DefenseScoreAggregate { passScoreThreshold, scoreFormulaVersion, students[] { totalScore, **finalResult**, componentsBelowFloor[], components[] } } — `reviewSessionId` là `0` ở endpoint này | 409 OUTCOME_MODE_NOT_SCORE_MATRIX · 409 DECISION_STATUS_INVALID (bảng điểm chỉ có **sau khi công bố**) | ☐ |
| TRI-14 | `POST /decisions/{{decisionId}}/action-items` | +council(session) — chỉ khi quyết định còn `Draft` | `priority` (`Mandatory`\|`Recommended`) + `title` ≤ 300 bắt buộc; `description` ≤ 4000, `claimDefinitionId`, `dueAt` (bỏ trống = theo hạn sửa của quyết định). **`code` do server sinh** (`AI-01`, `AI-02`…), không gửi lên | `201` ActionItem { code, priority, status: `Open`, **dueAt** (hạn THỰC TẾ), sortOrder } | 409 DECISION_NOT_EDITABLE | ☐ |
| TRI-15 | `PATCH /action-items/{{actionItemId}}` | +council(session) | Cùng hình dạng với `TRI-14` | `200` ActionItem đã cập nhật | 409 DECISION_NOT_EDITABLE · 404 NOT_FOUND | ☐ |
| TRI-16 | `DELETE /action-items/{{actionItemId}}` | +council(session) | path `id` | `204` `204` không body | 409 DECISION_NOT_EDITABLE · 404 NOT_FOUND | ☐ |
| TRI-17 | `POST /action-items/{{actionItemId}}/responses` | Student **+leader(team)** (`BR-05`) | `response` ≤ 4000 **bắt buộc**; `responseArtifactId` tuỳ chọn | `200` ActionItem `status = Submitted`, `respondedByUserId`, `respondedAt` | 409 ACTION_ITEM_NOT_OPEN_FOR_RESPONSE · 400 ACTION_ITEM_PAST_DUE kèm `dueAt` | ☐ |
| TRI-18 | `POST /action-items/{{actionItemId}}/verify` | +council(session); ở Review 1/2 thì **+supervisor(team) cũng được** | `note` **tuỳ chọn** khi xác minh | `200` ActionItem `status = Verified`, `verifiedByLecturerId`, `verifiedAt`, `verificationNote` | 409 ACTION_ITEM_NOT_SUBMITTED | ☐ |
| TRI-19 | `POST /action-items/{{actionItemId}}/reject` | như `TRI-18` | `note` **BẮT BUỘC khi từ chối** | `200` ActionItem `status = Rejected` | 409 ACTION_ITEM_NOT_SUBMITTED · 400 VERIFICATION_NOTE_REQUIRED | ☐ |
| TRI-20 | `GET /review-sessions/{{reviewSessionId}}/defense-scores` | +council(session) **+judgment-locked** | path `id`. Chỉ mốc `outcomeMode = ScoreMatrix`, và chỉ **sau khi khoá đánh giá** | `200` DefenseScoreMatrix { councilRole, **seesAllScorers**, components[], students[], cells[], councilMemberCount, **missingCellCount** } | 409 OUTCOME_MODE_NOT_SCORE_MATRIX · 403 FORBIDDEN_BEFORE_JUDGMENT_LOCK | ☐ |
| TRI-21 | `PUT /review-sessions/{{reviewSessionId}}/defense-scores` | +council(session) **+judgment-locked** | `scores[]` { `scoreComponentId`, `studentId` (phải khớp `scoreScope`: thành phần `Team` thì gửi `null`), `score` (≤ `maxScore`), `note` }. **`scoredByUserId` lấy từ token, KHÔNG gửi lên** | `200` DefenseScoreMatrix đã cập nhật | 409 OUTCOME_MODE_NOT_SCORE_MATRIX · 400 DEFENSE_SCORE_OUT_OF_RANGE kèm `maxScore` · 400 SCORE_COMPONENT_SCOPE_MISMATCH · 400 SCORE_COMPONENT_NOT_IN_FRAMEWORK · 403 FORBIDDEN_BEFORE_JUDGMENT_LOCK | ☐ |
| TRI-22 | `GET /review-sessions/{{reviewSessionId}}/defense-scores/aggregate` | **+chair(session)** \| ProgramManager | path `id` | `200` DefenseScoreAggregate { passScoreThreshold, scoreFormulaVersion, councilMemberCount, missingCellCount, students[] { totalScore, finalResult (`Pass`\|`RetakeDefense2`), componentsBelowFloor[], components[] { averageScore, minScore, maxScore, scorerCount } } } | 409 OUTCOME_MODE_NOT_SCORE_MATRIX · 403 FORBIDDEN_ASSIGNMENT (không phải Chủ tịch và không phải PM) | ☐ |
| TRI-23 | `GET /rounds/{{roundId}}/carry-over-candidates` | ProgramManager | query `reason` (`EligibilityRetake`\|`DefenseRetake`\|`FailedRevisionFollowUp`) — bộ **lọc** của PM | `200` CarryOverCandidate[] { teamCode, studentId, itemKind (`Claim`\|`ScoreComponent`), itemCode, reason, sourceDecisionId, sourceRoundName, **alreadyTransferred** } | 409 ROUND_NOT_SECOND_DEFENSE kèm `milestoneType` · 404 NOT_FOUND | ☐ |
| TRI-24 | `GET /rounds/{{roundId}}/carry-overs` | ProgramManager \| Lecturer | query `status` (`Pending`\|`Scheduled`\|`Resolved`\|`Failed`) | `200` CarryOver[] { itemKind, itemCode, reason (văn bản tự do), status, sourceDecisionId, sourceRoundId, **sourceFrameworkId**, **sourceFrameworkVersion**, resolvedByDecisionId } | 409 ROUND_NOT_SECOND_DEFENSE · 404 NOT_FOUND | ☐ |
| TRI-25 | `POST /rounds/{{roundId}}/carry-overs` | ProgramManager | `items[]` { `sourceDecisionId`, `studentId`, `itemKind`, `itemCode`, `reason` }. Nguồn phải là một quyết định **đã `Published`** | `201` CarryOver[] — trạng thái ban đầu là `Pending`, hoặc `Scheduled` nếu nhóm đã có lượt ở mốc đích | 409 ROUND_NOT_SECOND_DEFENSE · 409 SOURCE_DECISION_NOT_PUBLISHED · 409 CARRY_OVER_ALREADY_EXISTS kèm `itemCodes` | ☐ |

⚠ **`FR-TRI-01`, `02` (tính lại) và `FR-TRI-10` là job nền**: tính lại mỗi **5 phút**, theo dõi hạn sửa mỗi **15 phút**. Chốt nhận định xong, gợi ý kết luận và `TRI-08` có thể còn đọc dữ liệu cũ **tới 5 phút** — khi demo, chờ một chu kỳ job.

⚠ **Không có `Decision`, `ActionItem`, `CarryOver` nào sẵn** — backend không còn seeder nghiệp vụ; phải tự tạo theo đúng thứ tự `TRI-06` → `07` → `08` → `09` → `11`.

⚠ **Ma trận điểm (`TRI-20`…`22`) chưa test được**: khung `SE-DEFENSE-1.2` chưa được seed và bộ thành phần điểm còn chờ GVHD chốt (Report 3 §5.4 #3), nên không có mốc nào `outcomeMode = ScoreMatrix` → trả `409 OUTCOME_MODE_NOT_SCORE_MATRIX`. Tự tạo khung đó qua `FWK-02` + `FWK-12` thì test được.

⚠ **Lỗi đã biết (mức Cao)**: nhận xét của người **từ chối** bị xoá khi gửi duyệt lại — sau một vòng `TRI-10` → sửa → `TRI-08`, biên bản không còn dấu vết ai đã bác và vì sao. Xem `be-open-issues.md` mục 1.

---

## Đợt 11 — RPT · Báo cáo và thông báo

| | |
| --- | --- |
| Function | FR-RPT-01…05 |
| Số request | **14** |
| Hợp đồng đầy đủ | [`docs/api/rpt.md`](../api/rpt.md) |
| Điều kiện trước | Ít nhất **một quyết định đã `Published`** (`TRI-11`) để `RPT-10` có dữ liệu. `tokenPm` cho 9 endpoint đầu, `tokenStudent` cho `RPT-10`, token bất kỳ cho `RPT-11`…`14`. |

Module cuối: nó **chỉ đọc** dữ liệu mà 11 module kia đã sinh, trừ một bảng của riêng nó (thông báo trong ứng dụng).

**Hai quy tắc của cả module:**

- `BR-23` — sinh viên **không thấy gì** trước khi quyết định được công bố. `RPT-10` trả **mảng rỗng** khi quyết định còn `Draft`, `PendingApproval` hoặc **cả `Approved`**: *hội đồng đã ký* vẫn chưa phải *đã công bố*.
- Phạm vi theo phân công — với `/me/*` thì phạm vi là **chính người đó**, không có tham số nào mở rộng được.

**Hai lần xuất file đều bất đồng bộ**: `POST` nhận `202` kèm `id` → poll `GET /{id}` tới `Succeeded` → `GET /{id}/file`. Gọi `/file` ngay sau `POST` sẽ trả `409 REPORT_NOT_READY`.

| Mã | Endpoint | Quyền | Gửi gì | Nhận gì | Lỗi cần thử | ✔ |
| --- | --- | --- | --- | --- | --- | --- |
| RPT-01 | `GET /rounds/{{roundId}}/progress` | ProgramManager | path `id` | `200` RoundProgress — **sáu nhóm số trong MỘT response**: `totalTeams` (mẫu số của mọi tỉ lệ) · `slots` { councilSlots, teamsScheduled, **teamsUnscheduled**, sessions* } · `submissions` { draft, finalized, sealed, missing } · `observations` { internal, industry, external, total } · `conflicts` { pending, singleSource, consistent, conflict, resolved, **insufficientEvidence** } · `decisions` { draft, pendingApproval, approved, published, missing, **publishedLate**, openMandatoryActionItems } · `outcomes[]` (**luôn đủ 4 mức**, kể cả mức 0 nhóm) | — không có mã riêng (`404` khi mốc không tồn tại, `403 FORBIDDEN_ROLE` khi không phải PM) | ☐ |
| RPT-02 | `POST /reports/round-summary` | ProgramManager | `roundId` **bắt buộc** (> 0, mốc phải tồn tại); `format` (`Xlsx` mặc định \| `Csv`) — **PHÂN BIỆT chữ hoa chữ thường**, `"xlsx"` bị từ chối | `202` ReportJob { id, reportType: `RoundSummary`, status: `Queued`, format, parameters (JSON phạm vi đã chọn), fileName: null } | 400 VALIDATION_FAILED · 404 NOT_FOUND | ☐ |
| RPT-03 | `GET /reports/round-summary` | ProgramManager | query `page` (mặc định 1), `pageSize` (mặc định 20, tối đa 200) | `200` ReportJob[] mới nhất trước + `meta.pagination` | — (chỉ mã dùng chung) | ☐ |
| RPT-04 | `GET /reports/round-summary/{{reportId}}` | ProgramManager | path `id` | `200` ReportJob — poll tới khi `status = Succeeded` (có `fileName`) hoặc `Failed` (có `errorMessage`) | 404 NOT_FOUND (id không tồn tại **hoặc thuộc loại báo cáo khác**) | ☐ |
| RPT-05 | `GET /reports/round-summary/{{reportId}}/file` | ProgramManager | path `id` | `200` **File** `.xlsx` hoặc `.csv`. **Không có envelope** | 409 REPORT_NOT_READY · 409 REPORT_FAILED (hiện `errorMessage` và nút xuất lại) · 404 NOT_FOUND | ☐ |
| RPT-06 | `POST /reports/research-dataset` | ProgramManager | Tất cả tuỳ chọn: `termId` (> 0, bỏ trống = mọi kỳ), `roundId` (> 0, bỏ trống = mọi mốc), `format` (`Xlsx` mặc định \| `Csv`) | `202` ReportJob { reportType: `ResearchDataset`, status: `Queued` } | 400 VALIDATION_FAILED · 404 NOT_FOUND | ☐ |
| RPT-07 | `GET /reports/research-dataset` | ProgramManager | query `page`, `pageSize` | `200` ReportJob[] mới nhất trước + `meta.pagination` | — (chỉ mã dùng chung) | ☐ |
| RPT-08 | `GET /reports/research-dataset/{{reportId}}` | ProgramManager | path `id` | `200` ReportJob | 404 NOT_FOUND (id thuộc loại báo cáo khác) | ☐ |
| RPT-09 | `GET /reports/research-dataset/{{reportId}}/file` | ProgramManager | path `id` | `200` **File** 2 sheet: **Dữ liệu** (một dòng mỗi nhận định) và **Loại trừ** (đã bỏ bao nhiêu dòng, vì sao). **Không có envelope** | 409 REPORT_NOT_READY · 409 REPORT_FAILED · 404 NOT_FOUND | ☐ |
| RPT-10 | `GET /me/results` | Student +self | query `roundId` (bỏ trống = mọi mốc đã công bố) | `200` MyResult[] (mốc mới công bố trước) { frameworkCode, frameworkVersion, teamOutcome, **myOutcome** { outcome, **effectiveOutcome**, outcomeNote, reasonClaimCodes[] }, revisionDueAt, followUpResult, claimResults[] { verdict, ceiling, insufficientEvidence, isPersonal }, actionItems[] { code, priority, **dueAt** (đã điền từ `revisionDueAt`), status, verificationNote }, scoreComponents[] { **chỉ `averageScore`** }, myTotalScore } | — không có mã riêng. **Mảng rỗng là câu trả lời hợp lệ** (`BR-23`) | ☐ |
| RPT-11 | `GET /me/notifications` | any +self | query `unreadOnly` (mặc định `false`), `page`, `pageSize` | `200` Notification[] mới nhất trước + `meta.pagination` — { **type**, title (≤ 200, cắt kèm dấu ba chấm), body (≤ 1000), **linkUrl** (đường dẫn **tương đối** của frontend), isRead, readAt } | — (chỉ mã dùng chung) | ☐ |
| RPT-12 | `GET /me/notifications/unread-count` | any +self | Không có tham số | `200` `{ unread: number }` | — (chỉ mã dùng chung) | ☐ |
| RPT-13 | `POST /me/notifications/{{notificationId}}/read` | any +self | path `id`, không có body | `200` Notification đã cập nhật (`isRead: true`, `readAt`) | 404 NOT_FOUND (id không tồn tại **hoặc thuộc người khác** — hai trường hợp cố tình không phân biệt) | ☐ |
| RPT-14 | `POST /me/notifications/read-all` | any +self | Không có body | `200` `{ markedRead: number }` | — (chỉ mã dùng chung) | ☐ |

**Không thêm mã lỗi nào mới** — module dùng lại `REPORT_NOT_READY` / `REPORT_FAILED` của `FR-USR-06`.

⚠ **Hai route xuất file RIÊNG BIỆT**: một id của `round-summary` **không** đi qua endpoint của `research-dataset` và ngược lại (hai lần xuất có mức nhạy cảm khác nhau) — dùng chéo id để lấy `404`.

⚠ **`NotificationTypes` là danh mục ĐÓNG** (12 giá trị). Hai sự kiện của USR (gỡ GitHub username, đăng phiên bản thông báo mới) **chưa vào chuông** — thêm chúng cần một migration đổi CHECK constraint.

---

## 4. Test case deny của `NFR-05`

Bảng của mỗi đợt chỉ ghi case **allow**. `NFR-05` đòi mỗi endpoint phải test **cả hai chiều**, nên sau
khi chạy hết một đợt, lấy mẫu theo bảng dưới — không cần làm cho cả 217 endpoint, nhưng **phải phủ đủ
ba mã 403** ở mỗi module có phân công.

**Cách ghim token của vai khác** mà không phải đăng nhập lại: mở request → tab *Authorization* →
đổi *Inherit* thành *Bearer* → điền `{{tokenStudent}}` (hoặc `tokenPm`, `tokenLecturer`,
`tokenCouncil`). Các biến này được script điền sẵn mỗi lần một vai đăng nhập — xem §1.3. Test xong
thì trả về *Inherit*.

| Thử gì | Cách làm | Phải nhận |
| --- | --- | --- |
| Thiếu token | Tab *Authorization* của request → chọn *No Auth* | `401 UNAUTHENTICATED` |
| Token hết hạn | Xoá `{{refreshToken}}` (để script không tự refresh) rồi chờ > 15 phút | `401 TOKEN_EXPIRED` |
| Sai role | Gọi `ACD-03` (`POST /terms`) bằng `{{tokenStudent}}` | `403 FORBIDDEN_ROLE` |
| Sai phân công — nhóm | Gọi `REG-02` của nhóm A bằng token sinh viên nhóm B | `403 FORBIDDEN_ASSIGNMENT` |
| Sai phân công — lượt | Gọi `OBS-10` bằng `{{tokenLecturer}}` khi người đó không ở hội đồng của lượt | `403 FORBIDDEN_ASSIGNMENT` |
| Chưa khoá đánh giá | Gọi `ANL-03` / `AI-04` / `TRI-03` bằng `{{tokenCouncil}}` trước `OBS-20` | `403 FORBIDDEN_BEFORE_JUDGMENT_LOCK` |
| Tài khoản bị vô hiệu hoá | `USR-05` (`POST /users/{id}/deactivate`) lên một tài khoản phụ, rồi đăng nhập bằng nó | `401 INVALID_CREDENTIALS` ở `/auth/login`; nếu còn token cũ thì `403 ACCOUNT_INACTIVE` |
| Chưa xác nhận thông báo | Đăng nhập một tài khoản **chưa** chạy `SET-04` rồi gọi bất kỳ endpoint nào khác `/auth/*` và `/privacy-notice/*` | `403 PRIVACY_NOTICE_REQUIRED` |
| Id không tồn tại | Đổi một id trong path thành `999999` | `404 NOT_FOUND` |
| Body sai hình dạng | Bỏ một field bắt buộc | `400 VALIDATION_FAILED` kèm `errors.<field>` |

Hai mã cuối của bảng là chỗ **hay bị làm sai nhất ở BE**: trả `403` thay vì `404` khi người gọi không
được phép *biết* tài nguyên tồn tại là rò rỉ thông tin (`backend/CLAUDE.md` §3.5), còn gộp mọi lỗi nhập
vào một mã chung thì frontend không hiện được lỗi dưới đúng ô (§3.2).

---

## 5. Triệu chứng → nguyên nhân

Những thứ **không phải bug** nhưng trông như bug khi test:

| Triệu chứng | Nguyên nhân | Làm gì |
| --- | --- | --- |
| Gần như mọi request trả `404` hoặc mảng rỗng | **Database trống** — backend không còn `DemoDataSeeder` (2026-11-30) | Chạy folder `_SETUP` từ trên xuống — xem §1.4 |
| **Mọi** endpoint ngoài `/auth/*` trả `403 PRIVACY_NOTICE_REQUIRED` | Tài khoản đang đăng nhập chưa xác nhận thông báo xử lý dữ liệu (`BR-38`) | Chạy `SET-03` → `SET-04`. Phải làm **một lần cho mỗi tài khoản** |
| `401 UNAUTHENTICATED` ở mọi request dù vừa đăng nhập | Environment cũ còn khai biến `token` rỗng, và nó **che** biến collection mà script ghi vào | Xoá environment cũ, import lại bản mới — xem §1.2 |
| `403 FORBIDDEN_ROLE` ngay sau khi vừa được cấp role | Role nằm trong **claim của JWT**, token cũ chưa có nó | Đăng nhập lại (`SET-01` / `SET-07`) |
| `400 PROGRAM_MANAGER_REQUIRES_LECTURER` khi tự cấp PM cho Admin | Vòng lặp chết của DB trống: PM cần hồ sơ giảng viên ← import ← kỳ ← PM | Một câu `INSERT INTO Lecturers` — xem `SET-05` |
| `POST /auth/password/forgot` trả `202` nhưng **không có link nào trong log** | Tài khoản import không có mật khẩu, và `RequestPasswordResetCommand` thoát im lặng khi `!user.HasPassword` | Một câu `UPDATE Users` copy hash — xem `SET-14` |
| `403 FORBIDDEN_ASSIGNMENT` ở mọi endpoint của OBS/TRI | `councilEmail` không phải thành viên hội đồng của lượt đó | Xem `SCH-14` rồi đăng nhập đúng người đó |
| Không rõ `{{token}}` đang là của ai | — | Xem biến `activeEmail` và `activeRoles` của collection |
| `409 AI_PROVIDER_NOT_CONFIGURED` ở `AI-01` | `Ai:ApiKey` để trống — **mặc định ở máy dev**, hợp lệ | Điền `Ai:ApiKey` nếu muốn test luồng AI thật |
| `AI-*`, `TRI-*`, `RPT-02`/`06` không có dữ liệu | Chưa chạy hết chuỗi phụ thuộc — chúng là module **cuối** chuỗi | Tự tạo qua API theo đúng thứ tự ở §1.4 |
| Mốc không tạo được: `FRAMEWORK_NOT_PUBLISHED` | 3 khung do seeder nạp đứng ở `Draft`, và mốc bắt buộc trỏ tới khung đã `Published` | Chạy đợt 4 (FWK) trước: sửa ngưỡng rồi `FWK-14` publish |
| `GET /me/results` trả mảng rỗng | Chưa quyết định nào `Published` (`BR-23`) — đúng thiết kế | Chạy hết đợt 11 (`TRI-11` publish) trước |
| `ANALYTICS_SNAPSHOT_NOT_AVAILABLE` ngay sau khi niêm phong | Snapshot do job 5 phút chụp, không đẩy ngay | Chờ ≤ 5 phút rồi gọi lại |
| Ma trận đối chiếu chưa đổi sau khi ghi đánh giá | Job tính lại chạy mỗi **5 phút** | Chờ một chu kỳ job rồi gọi lại `TRI-01` |
| Cột Industry toàn `null` kèm `masked: true` | `BR-31` — chưa `lock-judgments` | Chạy `OBS-20` trước |
| Biên bản của người khác không hiện | `FR-OBS-11` **chưa có SignalR hub** | Gọi lại `OBS-22` để nạp — xem mục khúc mắc §6 |
| `defense-scores` trả `409 OUTCOME_MODE_NOT_SCORE_MATRIX` | Khung `SE-DEFENSE-1.2` **chưa được seed**, FA26 không có mốc `ScoreMatrix` | Không test được tới khi GVHD chốt bộ thành phần điểm (Report 3 §5.4 #3) |
| `AUTH-08` trả `400 REDIRECT_URI_NOT_ALLOWED` với **mọi** URL | Chưa khai `Frontend:BaseUrl` nên allow-list callback RỖNG — có chủ ý, backend không đoán origin | Khai `Frontend:BaseUrl` (file mẫu đã có) rồi chạy lại app — xem §1.1 |
| `AUTH-08` đòi một `redirectUri` khác biến environment | `Development.json` của bạn còn khai tay `Google:AllowedRedirectUris`, và nó **ghi đè** giá trị dẫn xuất | Sửa biến `redirectUri` cho khớp file của mình, hoặc xoá key đó để nó dẫn xuất |
| Link đặt lại mật khẩu trong log trỏ sai host | Link nay dựng từ `Frontend:BaseUrl` + `Frontend:PasswordResetPath`; key cũ `Auth:PasswordResetLinkTemplate` **không còn tác dụng** | Sửa `Frontend:BaseUrl` |
| Frontend bị CORS chặn nhưng Postman vẫn chạy bình thường | Postman không áp CORS. CORS **đóng** khi không khai `Frontend:BaseUrl` | Không phải lỗi của test plan — khai `Frontend:BaseUrl` |
| Thời điểm trong `detail` của lỗi lệch 7 tiếng | BE in giờ **UTC** trong thông điệp lỗi | Lỗi đã biết — xem `be-issues-scenario-a-2026-11-27.md` mục 3 |

---

## 6. Khúc mắc của BE — đọc trước buổi demo

Danh sách đầy đủ kèm căn cứ dòng code ở **[`be-open-issues.md`](be-open-issues.md)**. Năm điều ảnh
hưởng trực tiếp tới việc test:

1. **`FR-OBS-11` chưa có kênh realtime** — mọi đường ghi biên bản đã qua REST đúng thiết kế, nhưng
   client phải tự nạp lại nên **ngưỡng 2 giây của `NFR-03` chưa đạt**. Demo nhiều người cùng ghi biên
   bản sẽ trông như treo.
2. **Nhận xét từ chối bị xoá khi gửi duyệt lại** (TRI) — sau một vòng *từ chối → sửa → gửi lại*, biên
   bản không còn dấu vết ai đã bác và vì sao.
3. **Khung `SE-DEFENSE-1.2` chưa seed** → không test được `TRI-20`…`TRI-22` (ma trận điểm) và
   `RPT` phần `scoreComponents`.
4. **Thư gửi đi không có hàng đợi gửi lại** — một đợt SMTP chết là một đợt thư mất; chỉ ghi log mức
   Error. 5/11 sự kiện có đường thứ hai qua `Notifications` (`RPT-11`).
5. **Snapshot Analytics `Succeeded` nhưng `values: []`** không nói vì sao (nhóm không hoạt động? chưa
   đồng bộ repository?).

---

## 7. Cập nhật file này khi BE đổi

```powershell
node docs/plans/postman/build.mjs
```

| Khi BE đổi gì | Sửa ở đâu |
| --- | --- |
| Thêm / đổi endpoint | `docs/plans/postman/spec/<module>.json` — thêm một phần tử vào `endpoints` |
| Đổi body hoặc query | Field `body` / `path` của endpoint đó |
| Thêm mã lỗi | Field `err` |
| Thêm biến id do script tự điền | Mảng `RUNTIME_VARS` trong `build.mjs` — **không** thêm vào `ENV_INPUTS`, environment sẽ che mất giá trị script ghi (build sẽ ném lỗi nếu trùng tên) |
| Thêm biến người test tự điền | Mảng `ENV_INPUTS` trong `build.mjs` |
| Đổi cách gán token | `COLLECTION_PRE_REQUEST` / `COLLECTION_TEST` trong `build.mjs` — **hai chỗ duy nhất**, không sửa từng request |
| Đổi bước dựng dữ liệu, hay file import mẫu | `spec/_setup.json` · `fixtures/lecturers.csv` · `fixtures/teams.csv` |
| Đổi thứ tự đợt | Field `wave` của module |
| Đổi khoá cấu hình (`appsettings`) | `doc-intro.md` §1.1, và bảng §5 ở trên nếu khoá đó sinh ra một triệu chứng mới |
| **Đổi tên hay tách file controller** | **Không phải sửa gì.** Mọi `[Route]` là chuỗi literal, không chỗ nào dùng token `[controller]` hay `nameof(XController)`, nên refactor file không đổi route (`backend/CLAUDE.md` §2.7) |

Đếm lại số action thật từ code để biết spec còn thiếu endpoint nào:

```powershell
Select-String -Path backend/src/TriAssess.Api/Controllers/*.cs -Pattern '^\s*\[Http(Get|Post|Put|Patch|Delete)' | Measure-Object | Select-Object -ExpandProperty Count
```

Con số chỉ nói **thiếu bao nhiêu**, không nói **thiếu cái nào**. Muốn biết tên route thì đối chiếu spec
với OpenAPI của chính bản đang chạy — chạy app rồi:

```powershell
curl.exe -sk https://localhost:7209/swagger/v1/swagger.json -o docs/notes/swagger.json
```

```powershell
node docs/plans/postman/check-routes.mjs docs/notes/swagger.json
```

Script in ra hai danh sách: route **spec có mà swagger không có** (endpoint đã bị xoá hoặc đổi path) và
route **swagger có mà spec không có** (endpoint mới chưa vào collection). `GET /health` luôn nằm ở danh
sách thứ hai — nó là minimal API ngoài `/api/v1`, không phải action của controller.
