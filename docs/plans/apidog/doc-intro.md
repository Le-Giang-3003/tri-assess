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
> 37 file), mô tả qua **{{EP_TOTAL}} endpoint của spec** → **{{CASE_TOTAL}} ca test**; cộng
> **{{SETUP_EP_TOTAL}} endpoint / {{SETUP_CASE_TOTAL}} ca** của folder `_SETUP` dựng dữ liệu. Tổng
> **{{GRAND_TOTAL}} ca**, trong đó **{{BLOCKED_COUNT}} ca chưa test được** (§5).
>
> *{{EP_TOTAL}} > 217 là đúng*: năm endpoint của spec cùng trỏ `POST /auth/login` (mỗi vai một lần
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

**Bảng ca tách ra `waves/` chứ không nằm trong file này**: {{GRAND_TOTAL}} ca × một dòng là khoảng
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
{{KIND_TABLE}}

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
{{WAVE_INDEX}}

Thứ tự này **không đổi được tuỳ ý**: ACD tạo kỳ/nhóm/mốc mà mọi module sau dùng; SCH sinh lượt review
mà OBS và TRI cần; EVD phải niêm phong trước khi AI và hồ sơ minh chứng chạy được. Trên database trống
còn một ràng buộc nữa — mốc của ACD cần một khung đã `Published` của FWK, nên đợt 4 phải chen vào giữa
đợt 2 (xem §1.5).

