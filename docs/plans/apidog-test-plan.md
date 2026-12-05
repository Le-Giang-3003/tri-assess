# TriAssess Backend — Test plan ApiDog theo từng CA của từng endpoint

> **File này được SINH RA.** Nguồn là `docs/plans/postman/spec/*.json` (hợp đồng của từng action) và
> `docs/plans/apidog/cases/*.json` (ca thêm tay, ca bị chặn). **Sửa spec rồi chạy lại:**
>
> ```powershell
> node docs/plans/apidog/build.mjs
> ```
>
> Sửa trực tiếp file `.md` này sẽ bị ghi đè ở lần sinh sau.
>
> **Cập nhật:** 2026-12-04 · **Phạm vi:** 12/12 module — **217 action** của BE (40 controller trong
> 37 file), mô tả qua **222 endpoint của spec** → **1327 ca test**; cộng
> **14 endpoint / 67 ca** của folder `_SETUP` dựng dữ liệu. Tổng
> **1394 ca**, trong đó **20 ca chưa test được** (§5).
>
> *222 > 217 là đúng*: năm endpoint của spec cùng trỏ `POST /auth/login` (mỗi vai một lần
> đăng nhập), và `_SETUP` gọi lại một số endpoint đã có ở đợt module. Đếm theo **action của
> controller** thì vẫn là 217 — hai cách đếm đều đúng cho việc của mình (`docs/api/README.md`).

## Sáu thứ đi cùng nhau

| File | Dùng để |
| --- | --- |
| [`docs/plans/apidog/TriAssess.apidog_collection.json`](apidog/TriAssess.apidog_collection.json) | **Import vào ApiDog** — cây ba tầng *module → endpoint → ca*, mỗi ca đã có URL, token, body và assertion |
| [`docs/plans/apidog/TriAssess.apidog_environment.json`](apidog/TriAssess.apidog_environment.json) | **Import làm environment** — 12 giá trị bạn tự điền + các biến script tự ghi |
| [`docs/plans/apidog/README.md`](apidog/README.md) | Cách import, cách tạo environment, cách dán hai script tự gán token |
| **File này** | Chuẩn bị, quy ước đọc bảng, mục lục 13 đợt, ca chưa test được, bảng triệu chứng |
| [`docs/plans/apidog/waves/*.md`](apidog/waves) | **Bảng kiểm từng ca** — một file mỗi đợt: data input, expected output, notes, ô ✔ để tick |
| [`docs/plans/apidog/members/*.md`](apidog/members) | **Phần việc của từng người** — 5 file, một người một file: phần của bạn, dữ liệu mồi phải chạy trước, ai chặn bạn, notes riêng, và bảng ca của riêng bạn |

**Bảng ca tách ra `waves/` chứ không nằm trong file này**: 1394 ca × một dòng là khoảng
800 KB, và GitHub **ngừng render** markdown quanh 512 KB — tức là đúng cái file người test cần mở lại
là file không mở được trên web. Tách theo đợt cũng khớp cách dùng: một buổi test chạy **một** đợt.

**Chia việc cho 5 người: mở `members/` chứ không mở file này.** Năm file ở đó cắt cùng một ma trận ca
test theo **chủ sở hữu module** đã chốt ở `docs/archive/Report2_Project_Management_Plan_v1.3.md` §4
(cột `D`), nên người test một module là người đã đọc business rule của nó. Mỗi file tự chứa: phần của
người đó, danh sách request **mồi dữ liệu** phải chạy trước, bảng *ai chặn bạn · bạn chặn ai*, notes
riêng, và bảng ca của riêng họ. Đọc file của mình là đủ để bắt đầu — không cần mở cả 13 đợt.

Kèm theo: [`docs/plans/postman/fixtures/*.csv`](postman/fixtures) — hai file import dùng được ngay
(dùng chung với bộ Postman, không nhân bản).

## Khác gì ba test plan còn lại?

| File | Đơn vị test | Dùng khi |
| --- | --- | --- |
| [`be-manual-test-plan.md`](be-manual-test-plan.md) | **Kịch bản nghiệp vụ** — 12 đợt, ~300 ca, có bảng *triệu chứng → cách sửa* | Test một luồng hoàn chỉnh từ đầu tới cuối |
| [`postman-test-plan.md`](postman-test-plan.md) | **Một endpoint một dòng** — 222 request, chỉ ca allow | Trước demo, biết chắc không endpoint nào chưa từng được gọi |
| **File này** | **Một CA một dòng** — mỗi endpoint 1 ca happy path + các ca 400/401/403×3/404/409/phân trang | Đo **độ phủ trường hợp**, và chứng minh `NFR-05` được test cả hai chiều |

**Bộ Postman vẫn chạy song song, không bị thay thế.** Hai bộ đọc **cùng một** file spec, nên không có
chuyện hợp đồng HTTP ở hai chỗ lệch nhau — khác nhau chỉ ở cách đóng gói: Postman một request một
endpoint, ApiDog một request một **ca**.

> ⚠️ **Backend không còn bộ dữ liệu demo (2026-11-30).** `DemoDataSeeder`, khoá `Seed:DemoData` và
> ~70 tài khoản dùng chung mật khẩu đã bị **xoá khỏi code**. Database mới dựng chỉ có **một** tài
> khoản Admin theo `Seed:FirstAdminEmail`. Mọi dữ liệu khác phải tự tạo qua API — §1.5 và folder
> `_SETUP` là đường đi đầy đủ, kể cả **hai chỗ bắt buộc chạy SQL tay** vì API không có đường.

---

## 1. Chạy được trước khi test

### 1.1 Dựng backend

Mọi lệnh dưới đây chạy từ **gốc repo**.

```powershell
copy backend/src/TriAssess.Api/appsettings.Example.json backend/src/TriAssess.Api/appsettings.Development.json
```

Mở `appsettings.Development.json` và điền:

| Khoá | Việc phải làm |
| --- | --- |
| `Seed:FirstAdminEmail` | **Điền email của bạn.** Đây là tài khoản DUY NHẤT của database mới |
| `Seed:FirstAdminPassword` | **Điền một mật khẩu ≥ 10 ký tự có cả chữ và số.** Để trống thì Admin chỉ đăng nhập được bằng Google, và cả bộ này không chạy được |
| `Jwt:SigningKey` | **Điền** một chuỗi ≥ 32 ký tự bất kỳ (file mẫu để placeholder `<...>`) |
| `ConnectionStrings:Default` | Để nguyên nếu dùng LocalDB. Chỉ sửa khi SQL Server của bạn ở chỗ khác |
| `Frontend:BaseUrl` | Để nguyên `http://localhost:5173`. **Đừng xoá dòng này** — xem khung dưới |

> **`Seed:FirstAdminEmail` chỉ được đọc MỘT LẦN** — lúc database chưa có Admin nào. Seeder thoát ngay
> khi đã tồn tại một dòng `UserRoles` mang role Admin, nên khởi động app lúc field còn là placeholder
> để lại một Admin **không ai đăng nhập được**, và sửa field rồi khởi động lại **không** tạo Admin thứ
> hai. Chữa bằng `UPDATE Users SET Email = '<email thật>' WHERE Id = 1`, hoặc xoá database rồi dựng lại.

> **`Frontend:BaseUrl` là nguồn DUY NHẤT của URL frontend.** Không khai thì allow-list callback của
> Google **RỖNG**, nên mọi `redirectUri` của `AUTH-08` trả `400 REDIRECT_URI_NOT_ALLOWED` — có chủ ý,
> backend không đoán origin. Link trong email đặt lại mật khẩu cũng dựng từ khoá này.

```powershell
dotnet run --project backend/src/TriAssess.Api
```

**Không phải chạy `dotnet ef database update`**: ở Development migration tự chạy lúc khởi động
(`Database:AutoMigrate`, mặc định bật).

> ⚠️ **Lịch sử migration đã được gộp ngày 2026-12-01**, và có thêm migration thứ hai ngày 2026-12-04
> (`UseCaseAndObservationProvenanceForeignKeys`). Database nào còn ở lịch sử **trước** bản gộp thì
> `__EFMigrationsHistory` không khớp `InitMigration`, EF coi là chưa áp và sẽ `CREATE TABLE` lên bảng
> đã có → **xoá database rồi để app dựng lại**. Database đã ở `InitMigration` thì chỉ cần
> `dotnet ef database update`.

Swagger ở `https://localhost:7209/swagger`. **Cổng của API là 7209 (https) hoặc 5086 (http)** —
`docs/api/README.md` còn ghi `7001`, đó là số cũ; lấy theo `Properties/launchSettings.json`.

### 1.2 Import vào ApiDog

Ba bước, chi tiết từng bước ở [`docs/plans/apidog/README.md`](apidog/README.md):

1. **New Project** → `Import` → `Postman` → chọn `TriAssess.apidog_collection.json`.
2. `Import` → `Postman` → chọn `TriAssess.apidog_environment.json` (hoặc tạo tay theo bảng ở README §2).
3. Settings → **SSL certificate verification: OFF** (certificate dev tự ký), rồi điền
   `email` / `password` của environment và Send `SET-01`.

> **Vì sao file import là định dạng Postman v2.1 chứ không phải OpenAPI**, dù ApiDog nhập được cả
> hai: một operation của OpenAPI chỉ mang **một** request schema, nên 8–10 ca của cùng một endpoint
> (body thiếu field, token sai vai, id `999999`) **không có chỗ để ở** trong OpenAPI. Phần "API
> design" thì không cần file nào cả — nhập thẳng `/swagger/v1/swagger.json` của bản đang chạy, vì nó
> sinh ra từ code nên luôn đúng hơn một file giữ tay. README §1 nói rõ hai đường này bổ sung nhau.

### 1.3 Token tự gán — không dán tay vào đâu cả

| Mảnh | Nằm ở đâu | Làm gì |
| --- | --- | --- |
| **Collection auth** | Collection → *Auth* → `Bearer {{token}}` | Ca nào để *Inherit* thì tự đi bằng token của tài khoản vừa đăng nhập |
| **Post Processor cấp collection** | Collection → *Scripts* → Post Processor | Chạy sau **mọi** ca. Thấy `data.accessToken` thì ghi `token`, `refreshToken`, `activeEmail`, `activeRoles`, `userId`, và **token theo vai** |
| **Pre Processor cấp collection** | Collection → *Scripts* → Pre Processor | Chạy trước **mọi** ca. Giải JWT của **cả tám** cặp token; cặp nào còn < 60 giây thì tự `/auth/refresh` |

**Đổi tài khoản = đúng hai thao tác:** sửa `email` / `password` của environment, rồi Send `SET-01`.

**Vì sao phải xoay vòng cả tám cặp token, không chỉ cặp đang dùng** — đây là chỗ bộ ApiDog **khác**
bộ Postman: phần lớn ca ở đây là ca **deny**, và chúng **ghim** token của một vai cụ thể
(`{{tokenStudent}}` gọi endpoint của PM để lấy `403 FORBIDDEN_ROLE`). Token ghim mà hết hạn thì
response là `401 TOKEN_EXPIRED`, không phải `403` — tức là ca test đổi kết quả theo **đồng hồ**, không
theo code. Script pre-request vì vậy xoay cả `tokenAdmin`, `tokenPm`, `tokenLecturer`, `tokenStudent`,
`tokenCouncil`, `tokenOtherLecturer`, `tokenOtherStudent` và cặp đang hoạt động.

> **Ba biến để biết mình đang là ai**: `activeEmail`, `activeRoles`, `userId`. Khi một ca trả `403` mà
> bạn không hiểu vì sao, nhìn `activeRoles` trước — gần như lúc nào cũng là token của vai khác còn
> sót, hoặc role vừa cấp mà **chưa đăng nhập lại** (role nằm trong claim của JWT, không tra lại
> database mỗi request).

### 1.4 Bảy tài khoản mà bộ này cần

Ca deny của `NFR-05` cần **người đúng role nhưng sai phân công** — không có người đó thì lớp 2 không
test được, và `FORBIDDEN_ASSIGNMENT` sẽ không bao giờ xuất hiện.

| Biến environment | Phải là ai | Dùng cho loại ca |
| --- | --- | --- |
| `adminEmail` | Admin — `Seed:FirstAdminEmail` | Happy path của các endpoint role `Admin` |
| `pmEmail` | Program Manager (kiêm `Lecturer`) | Happy path của các endpoint role `ProgramManager` |
| `lecturerEmail` | **GVHD của nhóm đang test** | Happy path `+supervisor(team)` |
| `studentEmail` | **Leader của nhóm đang test** | Happy path `+leader(team)` |
| `councilEmail` | **Thành viên hội đồng THẬT của lượt đang test** — lấy từ `SCH-14` | Happy path `+council(session)`, và ca lớp 3 `BR-31` |
| `otherLecturerEmail` | Giảng viên **không** phải GVHD và **không** ở hội đồng của lượt đó | **Mọi ca `403 FORBIDDEN_ASSIGNMENT`** của endpoint `+supervisor` / `+council` |
| `otherStudentEmail` | Sinh viên của một nhóm **KHÁC** | **Mọi ca `403 FORBIDDEN_ASSIGNMENT`** của endpoint `+leader` / `+member` |

Mỗi tài khoản phải **đăng nhập một lần** (sửa `email`/`password` rồi Send `SET-01`) để script ghi token
của nó, và phải **tự xác nhận thông báo xử lý dữ liệu một lần** (`SET-04`) — nếu không thì mọi endpoint
ngoài `/auth/*` và `/privacy-notice/*` trả `403 PRIVACY_NOTICE_REQUIRED`.

### 1.5 Dựng dữ liệu từ database TRỐNG

Backend chỉ còn seed năm thứ, và không thứ nào là dữ liệu nghiệp vụ:

| Seed còn lại | Nội dung |
| --- | --- |
| 4 `Roles` | `Admin` · `ProgramManager` · `Lecturer` · `Student` (`HasData` trong migration) |
| Thông báo xử lý dữ liệu **v1** | **Bản nháp** — năm mục đều mở đầu `[BẢN NHÁP do hệ thống seed — Admin phải thay trước pilot]` |
| Khoá cấu hình `ai.enabled` | `SystemSettingCatalog` |
| **Một** Admin | Theo `Seed:FirstAdminEmail` (`BR-20`) |
| 3 khung đánh giá | `SE-REVIEW-1 v1` (12 nhận định) · `SE-REVIEW-2 v1` (13) · `SE-COMMITTEE-1.1 v1` (25) — **ở trạng thái `Draft`, chưa publish** |

Không có kỳ, mốc, nhóm, giảng viên, sinh viên nào. Chạy folder **`_SETUP`** từ trên xuống để dựng.

**Hai chỗ API không có đường, bắt buộc chạy SQL tay.** Cả hai là hệ quả của `BR-06` (không tự đăng ký)
+ `BR-20` (tài khoản chỉ đến từ import), không phải thiếu sót:

| # | Vòng lặp chết | Câu SQL mở khoá |
| --- | --- | --- |
| 1 | Tạo kỳ cần `ProgramManager` → cấp `ProgramManager` cần **hồ sơ giảng viên** → hồ sơ giảng viên chỉ do **import** tạo → import cần một **kỳ** | `INSERT INTO Lecturers (UserId, LecturerCode, Department, CreatedAt, UpdatedAt) VALUES (1, 'ADMIN01', N'SE', SYSUTCDATETIME(), SYSUTCDATETIME());` |
| 2 | Tài khoản import **không có mật khẩu**, và `/auth/password/forgot` thoát im lặng khi `!user.HasPassword` → không có link nào trong log → chỉ đăng nhập được bằng Google | `UPDATE u SET u.PasswordHash = (SELECT PasswordHash FROM Users WHERE Id = 1), u.PasswordSetAt = SYSUTCDATETIME() FROM Users u WHERE u.PasswordHash IS NULL;` |

Câu thứ hai cho **mọi** tài khoản dùng chung đúng mật khẩu `Seed:FirstAdminPassword` của bạn — hash là
PBKDF2-HMAC-SHA512 với salt nằm trong chính chuỗi hash, nên copy cả chuỗi là `Verify` đúng. Chạy lại nó
sau **mỗi lần import** để tài khoản mới cũng đăng nhập được. **Chỉ làm ở máy dev.**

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

## 2. Quy ước đọc bảng ca test

| Cột | Nghĩa |
| --- | --- |
| **Ca** | Mã ca trong ApiDog — `<endpoint>.<loại>`. Tìm trong ApiDog bằng chính mã này. `⛔` = chưa test được (§5) |
| **Loại** | Ca này kiểm lớp nào (bảng §2.1) |
| **Token** | Token ca này **ghim**. `*Inherit*` = đi bằng `{{token}}` của tài khoản vừa đăng nhập |
| **Data input** | Thay đổi so với ca `OK` của cùng endpoint. Body đầy đủ nằm trong request của ApiDog |
| **Expected output** | HTTP status, `code` của lỗi, và điều kiện phải đúng trong body |
| **Notes** | Căn cứ: `FR-xxx-nn` · `BR-xx` · `NFR-xx`, và cái bẫy hay gặp ở ca đó |
| **✔** | Ô tick khi đã test xong |

**Mọi response 2xx có body đều bọc trong envelope** `{ success, data, meta }` (`docs/api/README.md`
§1.3); mọi response lỗi dùng **RFC 9457** với field `code` — **bắt lỗi theo `code`, không theo
`title`** (§1.4). Endpoint trả file (`/file`, `/export`) **không** có envelope. Mỗi ca trong collection
đã có sẵn assertion kiểm status; ca 2xx kiểm thêm envelope, ca lỗi kiểm thêm `code`, `traceId` và
`status` khớp HTTP code.

### 2.1 Các loại ca, và luật sinh ra chúng

Không ca nào viết tay trừ nhóm *Ca thêm tay*; mọi loại còn lại **sinh ra** từ spec theo luật dưới.
Luật nào sai với một endpoint cụ thể thì sửa ở `cases/*.json` (`drop`, hoặc `cases.<key>`), **không**
sửa file `.md` này.

| Loại | Số ca |
| --- | --- |
| Happy path | 236 |
| 401 — thiếu token | 222 |
| 403 — lớp 1 `NFR-05` (role) | 150 |
| 403 — lớp 2 `NFR-05` (phân công) | 98 |
| 403 — lớp 3 `NFR-05` (`BR-31`) | 10 |
| 400 — validation | 101 |
| 404 — không tồn tại | 174 |
| Phân trang | 22 |
| Tham số query | 25 |
| Mã lỗi riêng | 352 |
| Ca thêm tay | 4 |

| Loại | Luật sinh |
| --- | --- |
| Happy path | Luôn có. Status, body và `data` lấy nguyên từ spec |
| 401 — thiếu token | Endpoint **không** `public`. Bỏ header `Authorization` |
| 403 lớp 1 (role) | Cột *Quyền* nêu một role cụ thể (không phải `any` / `đọc` / `public`). Ghim token của một vai **không** được phép |
| 403 lớp 2 (phân công) | Cột *Quyền* có `+leader(team)` · `+member(team)` · `+supervisor(team)` · `+reviewer(team)` · `+council(session)` · `+chair(session)`. Ghim `{{tokenOtherStudent}}` hoặc `{{tokenOtherLecturer}}` |
| 403 lớp 3 (`BR-31`) | Cột *Quyền* có `+judgment-locked`, hoặc bảng lỗi có `FORBIDDEN_BEFORE_JUDGMENT_LOCK`. Chạy bằng `{{tokenCouncil}}` **trước** `OBS-20` |
| 400 — validation | Có body JSON → xoá field bắt buộc đầu tiên. Không có body nhưng có query bắt buộc (`q`, `fromAt`, `sourceTermId`) → bỏ query đó |
| 404 — không tồn tại | Path có một tham số id (`{{...Id}}`) → đổi thành `999999` |
| Phân trang | Query có `pageSize` → một ca biên trang (`pageSize=1`, trang cuối rỗng) và một ca vượt trần (`pageSize=201`) |
| Bộ lọc | Query có tham số khác `page` / `pageSize` / `sort` |
| Mã lỗi riêng | Mỗi mã ở cột *Lỗi cần thử* của spec mà **chưa** ca nào ở trên phủ |
| Ca thêm tay | Khai trong `cases/*.json` — những thứ luật không suy ra được: lượt đang `InProgress`, repository riêng tư, snapshot rỗng, ngưỡng realtime |

### 2.2 Ba mã 403 — ba lớp phân quyền của `NFR-05`

Mỗi endpoint có phân công phải trả đúng mã, **đừng gộp** (`docs/api/README.md` §1.6):

| `code` | Nghĩa | Ca sinh ra |
| --- | --- | --- |
| `FORBIDDEN_ROLE` | Thiếu **role tài khoản** | `.403R` |
| `FORBIDDEN_ASSIGNMENT` | Đúng role nhưng **không được phân công** nhóm/lượt này (`IAssignmentGuard`) | `.403A` |
| `FORBIDDEN_BEFORE_JUDGMENT_LOCK` | Đúng cả hai, nhưng hội đồng **chưa** `lock-judgments` (`BR-31`) | `.403J` |

Thứ tự kiểm của server: token → `401` · tài khoản còn hoạt động → `ACCOUNT_INACTIVE` · đã xác nhận
thông báo → `PRIVACY_NOTICE_REQUIRED` · đủ role → `FORBIDDEN_ROLE` · đúng phân công →
`FORBIDDEN_ASSIGNMENT`. Pipeline khoá ở `Program.cs` theo đúng thứ tự đó, **không** ở MVC filter.

**Lớp 3 chỉ `AnalyticsAccess` và `AiAccess` hiện thực**, và GVHD **không** bị nó chặn: trụ Internal của
GVHD đã đóng tại lúc niêm phong (`BR-40`), nên họ xem số liệu Industry **suốt kỳ** là có chủ ý, không
phải lỗ hổng. Ca `.403J` nào chạy bằng `{{tokenLecturer}}` ra `200` là **đúng**.

Hai mã 403 nữa không thuộc `NFR-05` nhưng hay gặp hơn cả ba mã trên khi test trên DB mới:
`PRIVACY_NOTICE_REQUIRED` (chưa chạy `SET-04` cho tài khoản đó) và `ACCOUNT_INACTIVE`.

### 2.3 `NFR-13` và `NFR-21` — hai thứ ca test không nhìn thấy

Hai ràng buộc này **không kiểm được từ response**, nên bảng ca test không có cột cho chúng. Kiểm bằng
hai phép sau, mỗi đợt một lần:

| Ràng buộc | Cách kiểm |
| --- | --- |
| `NFR-13` — mọi thay đổi dữ liệu vào `AuditLogs` | Sau mỗi ca ghi (`POST` / `PUT` / `PATCH` / `DELETE`) thành công, gọi `USR-08` (`GET /audit-logs?fromAt=…`) và tìm dòng tương ứng. **Không có dòng** nghĩa là đường ghi đó đi vòng qua EF interceptor (raw SQL, `ExecuteUpdate`, bulk) |
| `NFR-21` — không hard-code ngưỡng, trần, giờ slot, trọng số | Đổi giá trị qua API (`FWK` cho ngưỡng, `ACD-07` cho trọng số OGA, `SCH` cho giờ slot) rồi chạy lại ca liên quan. Kết quả **phải đổi theo**. Không đổi = số đó nằm trong code |

---

## 3. Mục lục 13 đợt — bảng ca test ở đây

Cột *Allow* là ca happy path; cột *Deny* gộp bốn loại ca `401` + ba mã `403` — đó là con số chứng minh
`NFR-05` được test **cả hai chiều**.

| | Module | Bảng ca | Endpoint | Ca | Allow | Deny | Function |
| --- | --- | --- | --- | --- | --- | --- | --- |
| `_SETUP` | **SET** — Dựng dữ liệu từ database TRỐNG | [`waves/_setup.md`](apidog/waves/_setup.md) | 14 | 67 | 14 | 19 | FR-AUTH-04 · FR-USR-01, 05 · FR-ACD-01, 02, 03, 06 |
| Đợt 0 | **AUTH** — Xác thực | [`waves/00-auth.md`](apidog/waves/00-auth.md) | 14 | 53 | 14 | 3 | FR-AUTH-01…06 |
| Đợt 1 | **USR** — Người dùng, quyền, cấu hình | [`waves/01-usr.md`](apidog/waves/01-usr.md) | 25 | 121 | 25 | 47 | FR-USR-01…06 |
| Đợt 2 | **ACD** — Thiết lập học vụ | [`waves/02-acd.md`](apidog/waves/02-acd.md) | 28 | 183 | 28 | 52 | FR-ACD-01…09 |
| Đợt 3 | **REG** — Phạm vi và truy vết | [`waves/03-reg.md`](apidog/waves/03-reg.md) | 20 | 139 | 20 | 54 | FR-REG-01…10 |
| Đợt 4 | **FWK** — Khung đánh giá | [`waves/04-fwk.md`](apidog/waves/04-fwk.md) | 18 | 110 | 18 | 36 | FR-FWK-01…05, 07 (FR-FWK-06 là seeder, không có endpoint) |
| Đợt 5 | **SCH** — Xếp lịch | [`waves/05-sch.md`](apidog/waves/05-sch.md) | 27 | 171 | 27 | 57 | FR-SCH-01…13 |
| Đợt 6 | **EVD** — Minh chứng | [`waves/06-evd.md`](apidog/waves/06-evd.md) | 11 | 74 | 11 | 25 | FR-EVD-01…04, 06…08 (FR-EVD-05 là job nền 5 phút, không có endpoint) |
| Đợt 7 | **OBS** — Ghi nhận của các nguồn | [`waves/07-obs.md`](apidog/waves/07-obs.md) | 26 | 168 | 26 | 67 | FR-OBS-01…11 |
| Đợt 8 | **ANL** — Analytics Engine | [`waves/08-anl.md`](apidog/waves/08-anl.md) | 5 | 30 | 5 | 13 | FR-ANL-01…04 |
| Đợt 9 | **AI** — AI Assessment Service | [`waves/09-ai.md`](apidog/waves/09-ai.md) | 9 | 54 | 9 | 23 | FR-AI-01…05 |
| Đợt 10 | **TRI** — Đối chiếu ba nguồn và quyết định | [`waves/10-tri.md`](apidog/waves/10-tri.md) | 25 | 165 | 25 | 60 | FR-TRI-01…14 |
| Đợt 11 | **RPT** — Báo cáo và thông báo | [`waves/11-rpt.md`](apidog/waves/11-rpt.md) | 14 | 59 | 14 | 24 | FR-RPT-01…05 |

Thứ tự này **không đổi được tuỳ ý**: ACD tạo kỳ/nhóm/mốc mà mọi module sau dùng; SCH sinh lượt review
mà OBS và TRI cần; EVD phải niêm phong trước khi AI và hồ sơ minh chứng chạy được. Trên database trống
còn một ràng buộc nữa — mốc của ACD cần một khung đã `Published` của FWK, nên đợt 4 phải chen vào giữa
đợt 2 (xem §1.5).


---

## 4. Cái gì tính là PASS

Một ca PASS khi **cả bốn** điều sau đúng — không phải chỉ HTTP status:

| # | Phải đúng | Vì sao không bỏ được |
| --- | --- | --- |
| 1 | **HTTP status** khớp cột *Expected output* | — |
| 2 | Ca 2xx có body: **envelope `{ success, data, meta }`** đủ ba field | Hợp đồng với frontend (`docs/api/README.md` §1.3). Trả thẳng DTO là lỗi checklist PR §5 #7b |
| 3 | Ca lỗi: `code` khớp **đúng mã**, và `status` trong body khớp HTTP code | Frontend bắt lỗi theo `code`, không theo `title` hay `status` (§1.4). Gộp hai nguyên nhân vào một mã là lỗi §5 #6 |
| 4 | Ca `400 VALIDATION_FAILED`: `errors.<field>` là **mảng không rỗng**, tên field **camelCase** | Thiếu `errors` thì frontend không hiện được lỗi dưới đúng ô nhập |

Mỗi ca trong collection đã mang sẵn đủ bốn assertion đó, nên ApiDog tự đánh PASS/FAIL. Ba thứ ApiDog
**không** tự kiểm được, phải tự nhìn:

- **`NFR-13`** — dòng tương ứng trong `AuditLogs` (cách kiểm ở §2.3).
- **`NFR-21`** — đổi ngưỡng qua API rồi kết quả phải đổi theo (§2.3).
- **Nội dung nghiệp vụ** — ví dụ `effectiveOutcome` khác `outcome` sau khi theo dõi hạn sửa thất bại
  (`BR-30`), hay `students[]` của `ANL-04` luôn đủ thành viên kể cả người chưa có số liệu.

**Một ca FAIL chưa chắc là bug của BE.** Đọc §6 trước khi mở issue — gần một nửa triệu chứng ở đó là
dữ liệu chưa dựng hoặc cấu hình chưa khai.

---

## 5. Ca chưa test được — 20 ca

Những ca này **được giữ trong collection** chứ không xoá: chúng là tài liệu về chỗ hệ thống còn hở, và
ngày điều kiện được tháo thì chỉ cần bấm Send. ApiDog sẽ báo chúng FAIL — **đó là đúng**, đừng sửa
assertion cho khớp hành vi hiện tại.

| Ca | Endpoint | Vì sao chưa test được | Căn cứ |
| --- | --- | --- | --- |
| `AUTH-08.OK` | `GET /auth/google/start` | Luồng Google cần `Google:ClientId`/`ClientSecret` thật; chưa khai thì allow-list callback RỖNG và mọi `redirectUri` trả `400 REDIRECT_URI_NOT_ALLOWED` | cấu hình `Google:*` + `Frontend:BaseUrl` |
| `AUTH-09.OK` | `POST /auth/google/callback` | `code` của Google chỉ lấy được qua trình duyệt thật — không dựng lại được bằng client HTTP | cấu hình `Google:*` |
| `AUTH-09.C2` | `POST /auth/google/callback` | `code` của Google chỉ lấy được qua trình duyệt thật — không dựng lại được bằng client HTTP | cấu hình `Google:*` |
| `AUTH-09.C3` | `POST /auth/google/callback` | `code` của Google chỉ lấy được qua trình duyệt thật — không dựng lại được bằng client HTTP | cấu hình `Google:*` |
| `AUTH-09.C4` | `POST /auth/google/callback` | `code` của Google chỉ lấy được qua trình duyệt thật — không dựng lại được bằng client HTTP | cấu hình `Google:*` |
| `AUTH-09.C5` | `POST /auth/google/callback` | `code` của Google chỉ lấy được qua trình duyệt thật — không dựng lại được bằng client HTTP | cấu hình `Google:*` |
| `EVD-07.X-PRIVATE-REPO` | `GET /artifacts/{{artifactId}}/file` | Chỉ chạy được nếu `GitHub:AccessToken` có quyền đọc repository riêng tư đó | B3 |
| `OBS-22.X-REALTIME` | `GET /review-sessions/{{reviewSessionId}}/minutes` | `FR-OBS-11` chưa có SignalR hub, nên ngưỡng 2 giây của `NFR-03` không đạt được bằng REST | B1 · `docs/api/planned-endpoints.md` (OBS — Realtime) |
| `OBS-23.X-DECISION-APPROVED` | `POST /review-sessions/{{reviewSessionId}}/minutes` | Điều kiện khoá thứ hai của `FR-OBS-11` chưa được hiện thực — ca này ghi nhận chênh lệch, chưa phải ca PASS/FAIL | `CLAUDE.md` §6 (FR chưa làm) · `SessionMinuteEntry.cs` |
| `ANL-03.X-EMPTY-SNAPSHOT` | `GET /submissions/{{submissionId}}/analytics-snapshot` | Phân biệt được hai nguyên nhân rỗng là việc chưa làm; ca này chỉ để GHI NHẬN hiện trạng | A2 · B4 |
| `AI-01.OK` | `POST /submissions/{{submissionId}}/ai-runs` | `Ai:ApiKey` để trống là MẶC ĐỊNH ở máy dev, nên mọi lần gọi trả `409 AI_PROVIDER_NOT_CONFIGURED` thay vì `202` | cấu hình `Ai:ApiKey` · `be-manual-test-plan.md` B.0 |
| `AI-02.OK` | `GET /submissions/{{submissionId}}/ai-runs` | Không có lần chạy AI nào `Succeeded` khi `Ai:ApiKey` trống | cấu hình `Ai:ApiKey` |
| `TRI-13.OK` | `GET /decisions/{{decisionId}}/score-sheet` | Bảng điểm chỉ có ở mốc `OutcomeMode = ScoreMatrix`, và khung `SE-DEFENSE-1.2` CHƯA được seed | C1 |
| `TRI-20.OK` | `GET /review-sessions/{{reviewSessionId}}/defense-scores` | Khung `SE-DEFENSE-1.2` chưa được seed nên FA26 không có mốc `ScoreMatrix` nào | C1 |
| `TRI-21.OK` | `PUT /review-sessions/{{reviewSessionId}}/defense-scores` | Khung `SE-DEFENSE-1.2` chưa được seed nên FA26 không có mốc `ScoreMatrix` nào | C1 |
| `TRI-21.400` | `PUT /review-sessions/{{reviewSessionId}}/defense-scores` | Khung `SE-DEFENSE-1.2` chưa được seed nên FA26 không có mốc `ScoreMatrix` nào | C1 |
| `TRI-21.C2` | `PUT /review-sessions/{{reviewSessionId}}/defense-scores` | Khung `SE-DEFENSE-1.2` chưa được seed nên FA26 không có mốc `ScoreMatrix` nào | C1 |
| `TRI-21.C3` | `PUT /review-sessions/{{reviewSessionId}}/defense-scores` | Khung `SE-DEFENSE-1.2` chưa được seed nên FA26 không có mốc `ScoreMatrix` nào | C1 |
| `TRI-21.C4` | `PUT /review-sessions/{{reviewSessionId}}/defense-scores` | Khung `SE-DEFENSE-1.2` chưa được seed nên FA26 không có mốc `ScoreMatrix` nào | C1 |
| `TRI-22.OK` | `GET /review-sessions/{{reviewSessionId}}/defense-scores/aggregate` | Khung `SE-DEFENSE-1.2` chưa được seed nên FA26 không có mốc `ScoreMatrix` nào | C1 |

Mã ở cột *Căn cứ* tra ở [`be-open-issues.md`](be-open-issues.md): `A1`…`A3` cần sửa · `B1`…`B9` còn
khuyết · `C1`…`C8` chờ GVHD chốt · `D1`, `D2` khoảng trống kiểm thử · `E1` tài liệu lệch · `F` không
phải lỗi.

**Bốn thứ chặn cả một vùng, không chỉ vài ca:**

| Chặn gì | Vì sao | Tháo bằng cách |
| --- | --- | --- |
| **Luồng Google** (`AUTH-08`, `AUTH-09`) | `code` của Google chỉ lấy được qua trình duyệt thật | Khai `Google:ClientId` / `ClientSecret`; ca `400 INVALID_STATE` của `AUTH-09` vẫn test được ngay bằng `state` bịa |
| **Toàn bộ luồng AI** (`AI-01`, `AI-02`) | `Ai:ApiKey` để trống là **mặc định ở máy dev** → `409 AI_PROVIDER_NOT_CONFIGURED` | Khai `Ai:ApiKey`. Bảy endpoint còn lại của AI vẫn đọc được `status` |
| **Ma trận điểm** (`TRI-13`, `TRI-20`…`22`) | Khung `SE-DEFENSE-1.2` **chưa được seed**, nên FA26 không có mốc `OutcomeMode = ScoreMatrix` | GVHD chốt bộ thành phần điểm (Report 3 §5.4 #3) → PM tạo qua `FWK-02` + `FWK-12` + `FWK-14` (`C1`) |
| **Kênh realtime biên bản** | `FR-OBS-11` chưa có SignalR hub — mọi đường GHI đã qua REST đúng thiết kế, nhưng ngưỡng **2 giây của `NFR-03`** không đạt | Dựng hub `session`; `JoinSession` phải gọi `EnsureCouncilMemberOfSessionAsync` **tường minh** vì hub không đi qua middleware của controller (`B1`) |

**Ba thứ KHÔNG phải ca bị chặn mà là hành vi đúng** — đừng báo đỏ:

- `RPT-10` (`GET /me/results`) trả **mảng rỗng** khi chưa có quyết định nào `Published` (`BR-23`).
- Snapshot Analytics xuất hiện **sau** niêm phong vài phút: job chạy mỗi 5 phút, và mã riêng
  `ANALYTICS_SNAPSHOT_NOT_AVAILABLE` nói đúng *"đang chụp"*.
- Ma trận đối chiếu của TRI tính lại mỗi **5 phút**, nên `BR-28` và `BR-32` kiểm trên ma trận **đã
  tính** — chờ một chu kỳ job sau khi chốt nhận định.

Ba khung của FWK do seeder nạp đứng ở **`Draft`**, và mốc bắt buộc trỏ tới khung đã `Published`, nên
`ACD-17` trả `400 FRAMEWORK_NOT_PUBLISHED` cho tới khi bạn tự publish một khung ở đợt 4. Đó là trạng
thái **đúng** của database mới, không phải lỗi.

---

## 6. Triệu chứng → nguyên nhân

Những thứ **không phải bug** nhưng trông như bug khi test:

| Triệu chứng | Nguyên nhân | Làm gì |
| --- | --- | --- |
| Gần như mọi ca trả `404` hoặc mảng rỗng | **Database trống** — backend không còn `DemoDataSeeder` (2026-11-30) | Chạy folder `_SETUP` từ trên xuống — §1.5 |
| **Mọi** ca ngoài `/auth/*` trả `403 PRIVACY_NOTICE_REQUIRED` | Tài khoản đang đăng nhập chưa xác nhận thông báo xử lý dữ liệu (`BR-38`) | `SET-03` → `SET-04`. Phải làm **một lần cho mỗi tài khoản**, kể cả hai tài khoản "người ngoài" của §1.4 |
| Ca `.403R` / `.403A` trả `401 TOKEN_EXPIRED` thay vì `403` | Vai đó **chưa đăng nhập lần nào**, nên token ghim là chuỗi rỗng | Đăng nhập vai đó một lần (§1.4). Script chỉ xoay vòng token nào **đã có** |
| Ca `.403A` trả `200` | `otherLecturerEmail` / `otherStudentEmail` **thật ra đang được phân công** cho nhóm hoặc lượt đó | Đổi sang một người khác — xem `ACD-13` (thành viên nhóm) và `SCH-14` (hội đồng) |
| Ca `.403A` trả `404` thay vì `403` | Có thể **đúng**: endpoint này cố ý che sự tồn tại của tài nguyên | Tra bảng lỗi của endpoint ở `docs/api/<module>.md`. Nếu doc ghi `403` mà code trả `404` thì mới là bug |
| `403 FORBIDDEN_ROLE` ngay sau khi vừa được cấp role | Role nằm trong **claim của JWT**, token cũ chưa có nó | Đăng nhập lại (`SET-01` / `SET-07`) |
| `400 PROGRAM_MANAGER_REQUIRES_LECTURER` khi tự cấp PM cho Admin | Vòng lặp chết của DB trống: PM cần hồ sơ giảng viên ← import ← kỳ ← PM | Một câu `INSERT INTO Lecturers` — §1.5 vòng 1 |
| `POST /auth/password/forgot` trả `202` nhưng **không có link nào trong log** | Tài khoản import không có mật khẩu, và `RequestPasswordResetCommand` thoát **im lặng** khi `!user.HasPassword` | Một câu `UPDATE Users` copy hash — §1.5 vòng 2 |
| `403 FORBIDDEN_ASSIGNMENT` ở mọi ca OK của OBS/TRI | `councilEmail` không phải thành viên hội đồng của lượt đó | Xem `SCH-14` rồi đăng nhập đúng người đó |
| Không rõ `{{token}}` đang là của ai | — | Xem `activeEmail` và `activeRoles` của environment |
| Mốc không tạo được: `FRAMEWORK_NOT_PUBLISHED` | 3 khung seed đứng ở `Draft` | Chạy đợt 4 (FWK) trước: sửa ngưỡng rồi `FWK-14` publish |
| `CLAIM_MISSING_THRESHOLD` khi publish khung | 4 ngưỡng (`A1`/`A2`, `TC2`, `C4`, `R2-05`) đang `null` vì **chờ GVHD chốt** | Điền một giá trị tạm qua `FWK-07` để publish được (`C3`) |
| `ANALYTICS_SNAPSHOT_NOT_AVAILABLE` ngay sau khi niêm phong | Snapshot do job 5 phút chụp, không đẩy ngay | Chờ ≤ 5 phút rồi Send lại |
| Cột Industry toàn `null` kèm `masked: true` | `BR-31` — chưa `lock-judgments` | Chạy `OBS-20` trước. Đây đúng là điều ca `.403J` kiểm |
| `defense-scores` trả `409 OUTCOME_MODE_NOT_SCORE_MATRIX` | Khung `SE-DEFENSE-1.2` **chưa seed** | Không test được tới khi GVHD chốt (`C1`) — §5 |
| Thời điểm trong `detail` của lỗi lệch 7 tiếng | BE in giờ **UTC** trong thông điệp lỗi | Lỗi đã biết (`A3`) — không phải lỗi của ca test |
| Nhận xét từ chối mất sau một vòng *từ chối → sửa → gửi lại* | Lỗi đã biết của TRI | `A1` — mức 🔴, cần sửa trước demo |
| Frontend bị CORS chặn nhưng ApiDog vẫn chạy bình thường | Client HTTP không áp CORS. CORS **đóng** khi không khai `Frontend:BaseUrl` | Không phải lỗi của test plan — khai `Frontend:BaseUrl` |
| Ca upload file trả `400 ...FILE_REQUIRED` dù đã chọn file | File import trong ApiDog **không** đi theo file JSON — part `file` là ô trống sau khi import | Chọn lại file ở tab *Body* (`fixtures/*.csv` cho import, bất kỳ `.pdf` cho artifact) |

---

## 7. Cập nhật bộ này khi BE đổi

```powershell
node docs/plans/apidog/build.mjs
```

Lệnh đó sinh lại **cả bốn** output cùng lúc, nên tài liệu và file import không bao giờ lệch nhau.

| Khi BE đổi gì | Sửa ở đâu |
| --- | --- |
| Thêm / đổi endpoint, đổi body, đổi query, thêm mã lỗi riêng | `docs/plans/postman/spec/<module>.json` — **cùng một file** mà bộ Postman dùng. Sửa một lần, chạy **cả hai** build script |
| Một ca derive ra **sai** với endpoint cụ thể | `docs/plans/apidog/cases/*.json` → `drop: ["403A"]`, hoặc `cases: { "403A": { ... } }` |
| Một ca **chưa test được** | `cases/*.json` → `blocked: { why, ref }`; `ref` trỏ một mục `A1`…`F` của `be-open-issues.md` |
| Cần một ca mà luật không suy ra được | `cases/*.json` → `add: [ { key, kind, name, status, code, token, input, output, notes } ]` |
| Đổi **luật sinh** ca (thêm một loại ca cho mọi endpoint) | `deriveCases()` trong `build.mjs` — một chỗ, áp cho cả 1394 ca |
| Đổi cách gán token | `PRE_REQUEST` / `POST_RESPONSE` trong `build.mjs` — **hai chỗ duy nhất**, không sửa từng ca |
| Thêm biến người test tự điền | `ENV_INPUTS` trong `build.mjs` |
| Thêm biến script tự ghi | `RUNTIME_VARS` trong `build.mjs` (build ném lỗi nếu trùng tên với `ENV_INPUTS`) |
| Thêm một vai cần xoay vòng token | `TOKEN_PAIRS` trong `build.mjs` |
| Đổi phần văn bản của tài liệu | `docs/plans/apidog/doc-intro.md` · `doc-outro.md` — **không** sửa `apidog-test-plan.md` |
| Đổi thứ tự đợt | Field `wave` của module trong spec Postman (đổi cho cả hai bộ) |
| **Đổi tên hay tách file controller** | **Không phải sửa gì.** Mọi `[Route]` là chuỗi literal, không chỗ nào dùng token `[controller]`, nên refactor file không đổi route (`backend/CLAUDE.md` §2.7) |

### 7.1 Kiểm con số không lệch với code

Đếm lại số action thật:

```powershell
Select-String -Path backend/src/TriAssess.Api/Controllers/*.cs -Pattern '^\s*\[Http(Get|Post|Put|Patch|Delete)' | Measure-Object | Select-Object -ExpandProperty Count
```

Con số chỉ nói **thiếu bao nhiêu**, không nói **thiếu cái nào**. Muốn biết tên route thì đối chiếu spec
với OpenAPI của chính bản đang chạy:

```powershell
curl.exe -sk https://localhost:7209/swagger/v1/swagger.json -o docs/notes/swagger.json
```

```powershell
node docs/plans/postman/check-routes.mjs docs/notes/swagger.json
```

Script đó dùng chung cho **cả hai** bộ, vì cả hai đọc cùng một spec. Nó in hai danh sách: route spec có
mà swagger không có (endpoint đã xoá hoặc đổi path), và route swagger có mà spec không có (endpoint mới
chưa vào bộ test). `GET /health` luôn nằm ở danh sách thứ hai — nó là minimal API ngoài `/api/v1`,
không phải action của controller.

### 7.2 Kiểm file import còn mở được trong ApiDog

```powershell
node docs/plans/apidog/validate.mjs
```

Script kiểm năm thứ, và thoát khác `0` nếu hỏng một thứ: JSON parse được · `info.schema` đúng
Collection v2.1 · mọi `item` có `name` và đúng một trong hai (`item` lồng, hoặc `request`) · mọi
`request` có `method` + `url` · mọi id ca là **duy nhất**. Chạy nó trước khi commit — một file import
lỗi schema thì ApiDog từ chối cả file, không phải từng request.

---

## 8. Khúc mắc của BE — đọc trước buổi demo

Danh sách đầy đủ kèm căn cứ dòng code ở **[`be-open-issues.md`](be-open-issues.md)**. Năm điều ảnh
hưởng trực tiếp tới việc test:

1. **`D1` — 10/12 module chưa chạy E2E trên SQL Server thật.** 1 518 test tự động chạy trên **SQLite**,
   và ba cái bẫy ở `backend/CLAUDE.md` §4.2 chỉ lộ trên SQL Server thật. Đây là **rủi ro lớn nhất**:
   chạy bộ này trên SQL Server thật, không phải SQLite.
2. **`B1` — `FR-OBS-11` chưa có kênh realtime.** Demo nhiều người cùng ghi biên bản sẽ trông như treo.
3. **`A1` — nhận xét từ chối bị xoá khi gửi duyệt lại (TRI).** Sau một vòng *từ chối → sửa → gửi lại*,
   biên bản không còn dấu vết ai đã bác và vì sao. Mức 🔴.
4. **`C1` — khung `SE-DEFENSE-1.2` chưa seed** → không demo được ma trận điểm, và 4 endpoint của TRI
   không test được (§5).
5. **`B2` — thư gửi đi không có hàng đợi gửi lại.** Một đợt SMTP chết là một đợt thư mất; chỉ ghi log
   mức Error. 5/11 sự kiện có đường thứ hai qua `Notifications` (`RPT-11`).
