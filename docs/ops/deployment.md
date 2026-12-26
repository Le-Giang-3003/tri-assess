# TriAssess — Deploy: production và staging

> **Runbook, không phải tài liệu tham khảo.** §8 là checklist lần đầu theo đúng thứ tự phải làm —
> làm sai thứ tự thì hai bước hỏng **im lặng** (xem §8.0).
>
> Nguồn của các con số hạ tầng trong file này: help center của MonsterASP (`help.monsterasp.net`),
> tra ngày 2026-12-01. MonsterASP đổi giao diện thì tên nút có thể lệch, logic thì không.

---

## 0. Bức tranh tổng thể

| | **Production** | **Staging** |
| --- | --- | --- |
| Nhánh git | `main` | `develop` |
| Frontend | `https://triassess.id.vn` | `https://staging.triassess.id.vn` |
| Backend | `https://api.triassess.id.vn` | `https://api-staging.triassess.id.vn` |
| Site MonsterASP | `site103210` | `site104571` |
| Database | `triassess-prod` (`db77743`) | `triassess-staging` (`db77744`) |
| `ASPNETCORE_ENVIRONMENT` | `Production` | `Staging` |
| Swagger | **tắt** | **bật** (`/swagger`) |
| Deploy backend | **bấm tay** (Actions → Run workflow) | **tự động** khi push `develop` |
| Deploy frontend | tự động khi push `main` | tự động khi push `develop` |

**Ba thứ KHÔNG dùng chung giữa hai môi trường**: database, `Jwt:SigningKey`, và thư mục file
(`App_Data`). Dùng chung bất kỳ thứ nào trong ba thứ đó là xoá mất ranh giới giữa test và thật.

**Một thứ CÓ dùng chung**: OAuth client của Google (theo lựa chọn của nhóm — xem §6).

### 0.1 Vì sao staging tồn tại

Mục tiêu đặt ra: *"cho các thành viên test và giải quyết vấn đề đều chung 1 db hay codebase, tránh
việc test local máy ông này chạy được nhưng máy ông kia không."* Staging giải đúng việc đó — nhưng
chỉ khi **không ai sửa dữ liệu staging bằng tay qua SSMS**. Lúc đó nó lại thành "máy của một người",
chỉ là ở trên mây. Mọi dữ liệu test dựng qua API (`docs/plans/postman-test-plan.md`, folder `_SETUP`).

---

## 1. DNS tại Mắt Bão

### 1.1 ⚠ KHÔNG đổi name server

MonsterASP đề nghị chuyển name server sang `ns1/ns2/ns3.machineasp.net`. **Đừng làm.** Bản ghi DNS
hiện tại của `triassess.id.vn` có một bộ MX + 7 CNAME trỏ về `s129d209.emailserver.vn` — đó là hệ
thống email của tên miền. Đổi name server là mất toàn bộ bộ đó, và **email ngừng chạy mà DNS vẫn
xanh**, nên sẽ không ai nhận ra cho tới khi có người than không nhận được thư.

Giữ name server ở Mắt Bão (`ns1.matbao.vn`, `ns2.matbao.vn`) và **chỉ thêm bản ghi**.

### 1.2 Bốn bản ghi phải thêm

Mắt Bão → Quản trị tên miền → **Bản ghi DNS** → *Tạo bản ghi*.

| Host | Loại | Giá trị | Trỏ tới |
| --- | --- | --- | --- |
| `api` | CNAME | `site103210.siteasp.net.` | Backend production |
| `api-staging` | CNAME | `site104571.siteasp.net.` | Backend staging |
| `staging` | CNAME | `4eb4e0bb9b66e520.vercel-dns-017.com.` | Frontend staging |
| `@` | A | `216.198.79.1` | Frontend production |

**Dấu chấm cuối là có chủ ý.** Bản ghi sẵn có của Mắt Bão đều viết `s129d209.emailserver.vn.` có
chấm cuối. Thiếu chấm, một số giao diện DNS tự nối thêm tên miền gốc và giá trị thành
`site103210.siteasp.net.triassess.id.vn` — sai, nhưng trông rất giống đúng.

**Giá trị của Vercel phải lấy từ dashboard, đừng chép ở đâu khác.** IP apex ghi trong bảng là giá
trị Vercel đưa ngày 2026-12-01; vẫn đối chiếu lại trước khi tạo bản ghi, vì IPv4 của họ **có đổi
theo thời gian** (bản trước là `76.76.21.21`). CNAME target của `staging` là giá trị cấp RIÊNG cho
project `tri-assess` trên tài khoản hiện tại — dựng lại project Vercel khác là nó đổi, nên đừng chép
sang dự án nào khác.

Lấy ở project → **Domains** → **Add Existing** (UI mới không còn nút "Add Domain"; nút **Buy** là
mua tên miền mới từ Vercel, đừng bấm). Thêm xong, Vercel in ra ngay bảng bản ghi cần tạo và hiện
**Invalid Configuration** màu đỏ cho tới khi DNS lan ra — đó là trạng thái bình thường, không phải lỗi.

Hộp thoại Add có sẵn tick **"Redirect apex domains to www"** — **bỏ tick**. Để nguyên thì
`www.triassess.id.vn` thành địa chỉ chính còn apex chỉ là redirect 307, kéo theo `Frontend:BaseUrl`,
allow-list redirect của Google và link trong email đặt lại mật khẩu đều phải mang `www`, và frontend
cần hai bản ghi DNS thay vì một.

**Không tạo bản ghi A thứ hai cho `@`.** MonsterASP và Vercel đều từ chối cấp chứng chỉ khi tên
miền có nhiều hơn một bản ghi A. Hiện `@` chưa có bản ghi A nào, nên chỉ cần thêm một.

**Muốn có `www`**: thêm `www` CNAME trỏ cùng giá trị như `staging`, rồi trong Vercel thêm tên miền
`www.triassess.id.vn` và để nó **redirect** về apex (Vercel có sẵn tuỳ chọn đó).

### 1.3 Chờ bao lâu, kiểm thế nào

Mắt Bão ghi 5 phút – 3 tiếng. Kiểm bằng:

```powershell
nslookup api.triassess.id.vn
```

Chưa thấy thì `ipconfig /flushdns` rồi thử lại; hoặc dùng https://check-host.net/ để xem từ ngoài
mạng nhà mình. **Chỉ sang §2.3 khi lệnh trên đã trả về `site103210.siteasp.net`** — Let's Encrypt
xác minh qua DNS nên bật sớm chắc chắn hỏng.

---

## 2. Backend trên MonsterASP

Làm **y hệt nhau cho cả hai site**, chỉ khác giá trị. Dưới đây viết cho `site104571` (staging);
production là `site103210`.

### 2.1 Cấu hình site (Scripting)

Control Panel → Websites → site của bạn → **Scripting**:

| Mục | Đặt | Vì sao |
| --- | --- | --- |
| ASP.NET / .NET | **.NET 8** | `backend/Directory.Build.props` ghim `net8.0` |
| Pipeline mode | **Integrated** | Khuyến nghị của MonsterASP |
| Bitness | **32-bit (x86)** — mặc định | Workflow publish `-r win-x86`; đổi sang 64-bit thì phải đổi cả workflow |
| Hosting model | **InProcess** — mặc định | Nhanh hơn, và là mặc định của họ |

### 2.2 Biến môi trường — nơi MỌI cấu hình sống

Control Panel → site → **Scripting** → *Environment variables*. Thêm từng cặp Name/Value rồi bấm
**Restart application**.

**Vì sao ở đây chứ không phải file.** `.gitignore` của repo chặn `appsettings.Staging.json` và
`appsettings.Production.json` (dòng 55–56) — có chủ ý, để không ai commit secret. Và một file upload
qua FTP thì lần deploy sau có thể đè mất. Biến môi trường sống độc lập với mọi lần deploy, và ASP.NET
Core đọc chúng **đè lên** `appsettings.json`.

**Quy ước tên**: dấu `:` của config thành **hai gạch dưới** `__`. `Jwt:SigningKey` → `Jwt__SigningKey`.
Phần tử mảng dùng chỉ số: `Cors:AllowedOrigins[0]` → `Cors__AllowedOrigins__0`.

#### Bắt buộc — thiếu một dòng là app không khởi động được

| Biến | Staging | Production |
| --- | --- | --- |
| `ASPNETCORE_ENVIRONMENT` | `Staging` | `Production` |
| `ConnectionStrings__Default` | chuỗi của `db77744` | chuỗi của `db77743` |
| `Database__AutoMigrate` | `true` | `true` — xem §3.2 |
| `Jwt__SigningKey` | khoá ngẫu nhiên ≥ 32 ký tự | khoá **khác**, ngẫu nhiên ≥ 32 ký tự |
| `Frontend__BaseUrl` | `https://staging.triassess.id.vn` | `https://triassess.id.vn` |
| `Google__ClientId` | `<client-id>.apps.googleusercontent.com` | giống staging (§6) |
| `Google__ClientSecret` | `<client-secret>` | giống staging (§6) |
| `Seed__FirstAdminEmail` | email Google **thật** của bạn | email Google **thật** của người quản trị |
| `Seed__FirstAdminFullName` | `System Administrator` | `System Administrator` |

**Lấy `ConnectionStrings__Default` ở đâu**: Databases → mở database → thẻ **Local access** →
*Connection string* → **Show with password** → Copy. Dùng chuỗi **Local access**
(`db77744.databaseasp.net`), **không** dùng `db77744.public.databaseasp.net` — bản public chỉ để bạn
nối từ SSMS và chậm hơn nhiều.

Chuỗi họ đưa có dạng:

```
Server=db77744.databaseasp.net; Database=db77744; User Id=db77744; Password=<mật-khẩu>; Encrypt=False; MultipleActiveResultSets=True;
```

**Sinh `Jwt__SigningKey`** (chạy hai lần, mỗi môi trường một khoá khác nhau):

```powershell
[Convert]::ToBase64String((1..48 | ForEach-Object { Get-Random -Maximum 256 }))
```

Hai môi trường **phải** khác khoá: cùng khoá nghĩa là access token của staging mở được production.

#### Nên có

| Biến | Staging | Production | Ghi chú |
| --- | --- | --- | --- |
| `Google__AllowedHostedDomain` | *(để trống)* | `fpt.edu.vn` | Prod chỉ nhận tài khoản Google Workspace của trường |
| `Cors__AllowedOrigins__0` | `https://staging.triassess.id.vn` | `https://triassess.id.vn` | Chỉ cần khi có **nhiều hơn một** origin — xem bên dưới |
| `Cors__AllowedOrigins__1` | — | `https://www.triassess.id.vn` | Nếu có dùng `www` |
| `Email__SmtpHost` | *(để trống)* | **bắt buộc** | Xem cảnh báo dưới |
| `Email__UserName` | — | tài khoản SMTP | |
| `Email__Password` | — | mật khẩu SMTP | |
| `Email__FromAddress` | — | `noreply@triassess.id.vn` | Bắt buộc khi đã khai `SmtpHost` |
| `Ai__ApiKey` | khoá LLM | khoá LLM | Để trống thì module AI trả `409 AI_PROVIDER_NOT_CONFIGURED` — hợp lệ, không phải lỗi |
| `GitHub__AccessToken` | PAT | PAT | Để trống thì chỉ đọc được repository công khai |

> ⚠ **Production bắt buộc có SMTP.** Để `Email__SmtpHost` trống thì `LoggingEmailSender` **ghi link
> đặt lại mật khẩu vào log** thay vì gửi thư. Log không phải chỗ an toàn để giữ thứ đó, và sinh viên
> thì không bao giờ nhận được thư.
>
> ⚠ **Thư gửi đi chưa có hàng đợi gửi lại.** Lỗi SMTP chỉ ghi log mức Error, không ném. Một đợt SMTP
> chết là một đợt thư mất. 5 trong 11 sự kiện có đường thứ hai qua chuông `Notifications`
> (`FR-RPT-04`), 6 sự kiện còn lại thì không.

**Về `Cors__AllowedOrigins`**: không khai thì origin được phép **dẫn xuất** từ `Frontend__BaseUrl` —
một nguồn duy nhất, đúng như thiết kế. Chỉ khai mảng này khi cần nhiều hơn một origin, và khi khai
thì nó **thay thế hoàn toàn** giá trị dẫn xuất (nhớ liệt kê lại cả origin chính).

> **Hệ quả cần biết cho frontend**: preview deployment của Vercel trên nhánh feature có URL ngẫu
> nhiên dạng `tri-assess-git-abc123-xxx.vercel.app`. Những URL đó **không** nằm trong CORS của
> staging nên mọi request sẽ bị chặn. Test nhánh feature thì chạy frontend ở local trỏ vào API
> staging, hoặc merge vào `develop` rồi test ở `staging.triassess.id.vn`.

#### Không cần khai

Mọi ngưỡng nghiệp vụ, chu kỳ job, timeout, giá token… đã có trong `appsettings.json` được commit.
Khai lại chúng ở Control Panel là tạo ra một bản sao sẽ lệch dần. Xem `appsettings.Example.json` để
biết giá trị mặc định của từng mục.

Hai ngoại lệ đáng cân nhắc cho staging, nếu hạn mức GitHub API bị ăn hết:

| Biến | Giá trị | Tác dụng |
| --- | --- | --- |
| `Analytics__JobsEnabled` | `false` | Tắt job đồng bộ repository 6 tiếng/lần |
| `Sealing__Enabled` | `false` | Tắt job niêm phong 5 phút/lần |

### 2.3 HTTPS (Let's Encrypt)

**Chỉ làm sau khi §1.3 đã xanh.**

1. Websites → site → **Domains** → *Add domain* → nhập `api-staging.triassess.id.vn`.
2. Websites → site → **HTTPS** → dòng của tên miền → **Enable HTTPS**. Chờ tối đa 10 phút.
3. Khi `https://api-staging.triassess.id.vn/health` đã chạy → bật **HTTPS Redirect**.

Chứng chỉ cấp **theo từng tên miền** và tự gia hạn mỗi 90 ngày *chừng nào DNS còn trỏ về đây*. Nếu
sau này đổi DNS thì chứng chỉ sẽ lặng lẽ hết hạn.

> Khi đăng nhập Control Panel, **đừng dùng VPN hay proxy** — hệ thống bảo mật của MonsterASP có thể
> tự tắt HTTPS của site.

### 2.4 Giữ app chạy — bắt buộc với TriAssess

MonsterASP tắt app pool sau **3 tiếng** không có request nào. Backend này có **6 hosted service**
chạy nền:

| Service | Chu kỳ | Hỏng gì khi app ngủ |
| --- | --- | --- |
| `SubmissionSealingService` | 5 phút | Bộ minh chứng không được niêm phong đúng hạn (`FR-EVD-05`) |
| `AnalyticsSnapshotBackgroundService` | 5 phút | Snapshot Analytics không được chụp (`FR-ANL-02`) |
| `RepositorySyncBackgroundService` | 6 giờ | Số liệu GitHub đứng im (`FR-ANL-01`) |
| `ClaimResultRecomputeBackgroundService` | 5 phút | Kết quả nhận định không được tính lại (`FR-TRI-01`) |
| `RevisionFollowUpBackgroundService` | 15 phút | Không theo dõi được hạn sửa (`BR-30`) |
| `BackgroundJobWorker` | liên tục | Job xuất báo cáo nằm ở `Queued` mãi |

Chọn **một** trong hai cách:

**Cách A — AlwaysRunning (đúng bài).** Premium có, nhưng phải **mở ticket** cho MonsterASP, không có
nút trong Control Panel. Nội dung ticket: *"Please enable AlwaysRunning for site103210 and
site104571."* App pool khi đó chạy thường trực, kể cả sau khi server khởi động lại.

**Cách B — Planned task gọi `/health`.** Control Panel → site → *Planned tasks* → Add:

- URL: `https://api-staging.triassess.id.vn/health`
- Cron: `*/30 * * * *` (30 phút một lần — thừa sức giữ dưới ngưỡng 3 tiếng)

Rẻ và tự làm được ngay, nhưng **không** cứu được trường hợp server khởi động lại ngoài giờ: app chỉ
thức dậy ở lần gọi tiếp theo, và các job bị lỡ phải tự bù. Cả 6 service trên đều quét theo **điều
kiện dữ liệu** chứ không theo chu kỳ đã chạy, nên chúng tự bù được — chỉ là trễ.

Làm cả hai cũng không sao.

### 2.5 Bộ nhớ

512 MB mặc định cho mỗi site. EF Core + 6 job nền + app pool 32-bit là vừa đủ, không dư. Vượt ngưỡng
thì app pool bị recycle và log ghi *"...reached its private bytes memory limit"*. Xem đỉnh bộ nhớ ở
trang **Resource** của site; cần thì tăng ở Overview → *Memory limit* (1 $/tháng cho mỗi 512 MB).

---

## 3. Database

### 3.1 Trạng thái hiện tại: đúng cái cần

Cả `db77743` và `db77744` đang có **0 bảng**. Đó là điều kiện **bắt buộc**: lịch sử migration đã được
gộp ngày 2026-12-01 thành một `InitMigration` duy nhất dựng cả 71 bảng. Một database đã có
`__EFMigrationsHistory` của bộ migration cũ sẽ làm EF tưởng `InitMigration` chưa chạy và phát lệnh
`CREATE TABLE` lên bảng đã tồn tại.

### 3.2 Migration: `AutoMigrate` hay script

File hướng dẫn này chọn **`Database__AutoMigrate=true` cho cả hai môi trường**. Lý do:

- MonsterASP **không cho chạy lệnh** trên server (planned task chỉ gọi được HTTP GET), nên không có
  chỗ nào chạy `dotnet ef database update` như comment trong `DatabaseStartupExtensions` đề nghị.
- Mỗi môi trường chạy **đúng một instance**, nên không có cảnh nhiều instance cùng migrate.

Cái giá phải biết: migration chạy **lúc app khởi động**, nên một migration sai sẽ làm app không lên
được và `/health` trả lỗi — chứ không âm thầm làm hỏng dữ liệu.

**Cách chặt hơn cho production**, nếu sau này dữ liệu thật đã nhiều:

```powershell
cd backend
dotnet ef migrations script --idempotent --project src/TriAssess.Infrastructure --startup-project src/TriAssess.Api -o migrate.sql
```

rồi Control Panel → Databases → `triassess-prod` → **Import .sql file** (nhận file tới 2 GB, chạy
bằng `sqlcmd` nên hiểu `GO`). Khi đó đặt `Database__AutoMigrate=false`. **Đừng dùng *Run T-SQL*** cho
việc này: nó timeout ở 30 giây.

### 3.3 Admin đầu tiên — chỉ có một cơ hội

`Seed:FirstAdminEmail` **chỉ được đọc một lần**, lúc database chưa có dòng `UserRoles` nào mang role
Admin. Hệ thống không có tự đăng ký (`BR-06`) và không còn bộ dữ liệu demo, nên tài khoản này là
đường vào **duy nhất**.

Khởi động app lúc biến còn trống hay còn placeholder để lại một Admin **không ai đăng nhập được**, và
sửa biến rồi khởi động lại **không** tạo Admin thứ hai. Chữa bằng một trong hai cách:

- Databases → *Run T-SQL*: `UPDATE Users SET Email = '<email thật>' WHERE Id = 1`
- Hoặc xoá sạch database rồi để app dựng lại

Để `Seed__FirstAdminPassword` trống thì Admin đăng nhập **bằng Google**, nên `Seed__FirstAdminEmail`
phải là email Google thật. Muốn đăng nhập được bằng mật khẩu ngay (tiện khi Google chưa xong) thì
khai thêm `Seed__FirstAdminPassword` — tối thiểu 10 ký tự, có cả chữ và số (`NFR-06`).

### 3.4 Nối SSMS vào database (tuỳ chọn, để debug)

Databases → mở database → **Users** → *Remote access* → Enabled. Nối tới
`db77744.public.databaseasp.net` (tên, **không** phải IP). Chỉ user chính đăng nhập được từ SSMS.

> Sai mật khẩu nhiều lần thì **IP của bạn bị chặn 24 tiếng**. Copy mật khẩu, đừng gõ tay.

Dùng để **đọc** khi debug. Sửa dữ liệu staging bằng tay thì staging không còn là môi trường dùng
chung đáng tin nữa (§0.1), và mọi thay đổi kiểu đó **không đi qua `AuditLogs`** (`NFR-13`).

---

## 4. GitHub Actions

Ba workflow đã có trong `.github/workflows/`:

| File | Chạy khi | Làm gì |
| --- | --- | --- |
| `ci.yml` | PR và push vào `develop`/`main` | Build + 1516 test backend, lint + test + build frontend |
| `deploy-backend-staging.yml` | push `develop` chạm `backend/` | Test → publish → Web Deploy → smoke test |
| `deploy-backend-production.yml` | **chỉ khi bấm tay** | Như trên, kèm 2 rào chắn |

Frontend **không có workflow**: Vercel tự nối với GitHub và tự build (§5).

### 4.1 Lấy thông tin Web Deploy

Cho **từng** site: Control Panel → site → **Deploy** → thẻ *Visual Studio access*:

1. Chuyển **WebDeploy** sang **Enabled**.
2. Bấm **Test connection** để chắc chắn nó thông.
3. Ghi lại Server / Site / Login / Password.

### 4.2 Khai 8 secret

GitHub → repo → Settings → **Secrets and variables** → Actions → *New repository secret*:

| Tên secret | Giá trị |
| --- | --- |
| `STAGING_WEBSITE_NAME` | `site104571` |
| `STAGING_SERVER_COMPUTER_NAME` | `https://site104571.siteasp.net:8172` |
| `STAGING_SERVER_USERNAME` | `site104571` |
| `STAGING_SERVER_PASSWORD` | mật khẩu Web Deploy của site104571 |
| `PROD_WEBSITE_NAME` | `site103210` |
| `PROD_SERVER_COMPUTER_NAME` | `https://site103210.siteasp.net:8172` |
| `PROD_SERVER_USERNAME` | `site103210` |
| `PROD_SERVER_PASSWORD` | mật khẩu Web Deploy của site103210 |

Cổng `:8172` là bắt buộc — đó là cổng của Web Deploy, không phải cổng web.

Đổi mật khẩu ở Control Panel thì **phải cập nhật secret**, nếu không workflow đỏ với lỗi 401.

### 4.3 Hai Environment

Settings → **Environments** → *New environment*, tạo `staging` và `production`.

Với `production`, bật **Required reviewers** và chọn nhóm trưởng. Khi đó workflow dừng lại chờ bấm
duyệt **trước khi** đụng vào server — lớp bảo vệ thứ ba, sau chuỗi xác nhận và kiểm nhánh.

### 4.4 Bảo vệ nhánh

Settings → **Branches** → *Add rule* cho `main` và cho `develop`:

- ☑ Require a pull request before merging
- ☑ Require status checks to pass → chọn **`Backend — build + test`** và **`Frontend — lint + test + build`**

Không có mục này thì CI chạy cho vui: nó đỏ mà PR vẫn merge được.

### 4.5 Deploy production

Actions → **Deploy backend — production** → *Run workflow*:

- Branch: **`main`**
- `confirm`: gõ chính xác `deploy-production`

Chọn nhầm nhánh thì workflow tự dừng ở bước *Kiểm nhánh* trước khi chạm vào gì.

### 4.6 File cũ trên server không bị xoá — có chủ ý

Cả hai workflow để `target-delete` ở mặc định `false`, nghĩa là msdeploy chạy kèm
`-enableRule:DoNotDeleteRule` và **không xoá** file nào trên server. Điều đó bảo vệ
`wwwroot\App_Data` — nơi giữ file minh chứng, phiếu đăng ký và file import. `NFR-12` nói mất file ở
đó là mất minh chứng mà SHA-256 trong database đang trỏ tới, và không có cách dựng lại.

Cái giá: DLL của phiên bản cũ nằm lại trên đĩa. **Vô hại** — .NET nạp assembly theo
`TriAssess.Api.deps.json`, file không có trong đó không bao giờ được nạp. Muốn dọn thì xoá tay qua
FTP (WebFTP ở `https://webftp.monsterasp.net`) rồi deploy lại.

### 4.7 ⚠ ĐỪNG deploy bằng Visual Studio Publish

MonsterASP có thẻ *Visual Studio access* và cho tải publish profile — **chỉ dùng nó để lấy mật khẩu
Web Deploy cho GitHub Actions**, đừng dùng để publish thật. Lý do:

`dotnet publish` **copy cả `appsettings.Development.json` vào output** (đã kiểm: bản publish có 92
file, trong đó có file này). Trên runner của GitHub thì vô hại — file đó nằm trong `.gitignore` nên
runner không hề có nó. Nhưng publish từ máy cá nhân thì **`Jwt:SigningKey`, `Google:ClientSecret`,
`Ai:ApiKey` của máy bạn được upload lên server production**.

Nó không bị *đọc* ở đó (vì `ASPNETCORE_ENVIRONMENT` là `Staging`/`Production` nên ASP.NET Core chỉ
nạp `appsettings.{môi-trường}.json`), nhưng nó **nằm trên đĩa** của một máy chủ dùng chung, và không
có gì xoá nó đi — `target-delete` đang là `false`.

Lỡ publish từ Visual Studio rồi thì vào WebFTP xoá `wwwroot/appsettings.Development.json`, và đổi
`Jwt:SigningKey` + `Google:ClientSecret` trên máy mình.

---

## 5. Frontend trên Vercel — một project, hai nhánh

Đúng mô hình đã chọn: **một** project Vercel, `main` ra production, `develop` ra staging. Vercel hỗ
trợ việc này sẵn, nhưng có **hai cái bẫy** (§5.4 và §5.5) mà nếu không xử lý thì staging sẽ "chạy
được nhưng cả nhóm không vào được".

### 5.1 Root Directory → `frontend`

Project `tri-assess` hiện đang build từ **gốc repo**, và `/vercel.json` ở gốc rewrite mọi thứ về
`/prototype/index.html`. Đó là lý do `tri-assess.vercel.app` đang hiện prototype.

Settings → **Build and Deployment** → *Root Directory* → đổi thành `frontend`.

Từ lúc đó Vercel đọc `frontend/vercel.json` (đã tạo sẵn: SPA rewrite + security header) và bỏ qua
`/vercel.json` ở gốc.

**`vercel.json` KHÔNG hỗ trợ comment, kể cả khoá `"//"`.** Schema ở
`https://openapi.vercel.sh/vercel.json` khai `"additionalProperties": false` ở cấp gốc, trong từng
phần tử của `rewrites[]` và trong từng phần tử của `headers[]` — thuộc tính lạ làm Vercel **từ chối
cả file**. Hỏng kiểu này rất khó thấy: build đỏ nhưng domain vẫn phục vụ bản deploy **thành công
gần nhất**, nên trang vẫn mở được bình thường và chỉ deep link trả `404`. Đã mắc một lần ngày
2026-12-02. Muốn giải thích thì viết vào đây, đừng viết vào file.

Kiểm trước khi commit:

```powershell
node -e "JSON.parse(require('fs').readFileSync('frontend/vercel.json','utf8')); console.log('ok')"
```

(JSON hợp lệ **chưa đủ** — `"//"` là JSON hợp lệ. Cách chắc chắn là nhìn tab Deployments của Vercel:
build hỏng vì schema hiện lỗi `should NOT have additional property`.)

> ⚠ **Prototype ở `tri-assess.vercel.app` sẽ ngừng chạy.** Nó vẫn còn nguyên trong git
> (`/prototype/`), chỉ là không còn được phục vụ. Nếu nhóm vẫn cần nó để demo, tạo thêm một project
> Vercel thứ hai trỏ vào cùng repo nhưng để Root Directory ở gốc — mất 2 phút và không ảnh hưởng gì
> tới project chính.

### 5.2 Production branch

Settings → **Git** → *Production Branch* → `main`.

Mọi nhánh khác (gồm `develop`) ra **Preview deployment**. Đó là cơ chế của Vercel, không đổi được —
và nó dẫn thẳng tới bẫy §5.4.

### 5.3 Tên miền

Settings → **Domains**:

| Tên miền | Gán vào | Cách làm |
| --- | --- | --- |
| `triassess.id.vn` | Production | *Add domain* → để mặc định |
| `staging.triassess.id.vn` | **Preview + nhánh `develop`** | *Add domain* → *Edit* → **Connect to an environment** → chọn **Preview** → ô **Git Branch** gõ `develop` |
| `www.triassess.id.vn` | Redirect về apex | *Add domain* → chọn Redirect (tuỳ chọn) |

Sau mỗi lần Add, Vercel in ra **đúng bản ghi DNS** cần tạo — chép giá trị đó sang Mắt Bão (§1.2).

Gán domain cho branch có trên **mọi gói, kể cả Hobby** (giới hạn 50 domain / project).

### 5.4 ⚠ Bẫy 1 — Deployment Protection chặn staging

`staging.triassess.id.vn` là một **Preview deployment**. Vercel bật **Standard Protection** mặc định
cho project mới, và chế độ đó bảo vệ *mọi* domain trừ domain production. Hệ quả: cả nhóm vào
`staging.triassess.id.vn` sẽ gặp màn hình đăng nhập Vercel, chứ không phải TriAssess.

Sửa: Settings → **Deployment Protection** → *Vercel Authentication* → **Disabled**.

**Đã xác nhận xảy ra thật** (2026-12-01, gói Hobby): ngay sau khi DNS lan ra,
`https://staging.triassess.id.vn` trả `302` về `vercel.com/sso-api?url=…` kèm cookie
`_vercel_sso_nonce`, tức chưa ai vào được app. Chứng chỉ HTTPS thì đã cấp xong và đúng —
đây **không** phải lỗi tên miền, chỉ là lớp bảo vệ của Vercel đứng trước.

> **Nếu gói Hobby không cho tắt** (tài liệu của Vercel không nói rõ mục này cho Hobby, phải nhìn
> dashboard mới biết), thì cách thay thế là tạo **project Vercel thứ hai** trỏ cùng repo, Root
> Directory `frontend`, và đặt *Production Branch* = `develop`. Khi đó staging là một *production*
> deployment nên không bị bảo vệ. Quy trình git **không đổi** — vẫn develop → main; chỉ là hai
> project cùng theo dõi một repo.

Một hệ quả nữa của việc staging là Preview domain: nó **không** được gắn header `X-Robots-Tag:
noindex`, nên Google có thể index `staging.triassess.id.vn`. Tắt Vercel Authentication xong thì nên
thêm một `robots.txt` chặn, hoặc chấp nhận.

### 5.5 ⚠ Bẫy 2 — biến môi trường theo môi trường

Settings → **Environment Variables**. `VITE_API_BASE_URL` phải khai **hai lần**, một cho Production
và một cho Preview — khai một lần rồi tick cả hai là sai, vì hai môi trường cần **giá trị khác nhau**:

| Biến | Environment | Giá trị |
| --- | --- | --- |
| `VITE_API_BASE_URL` | **Production** | `https://api.triassess.id.vn/api/v1` |
| `VITE_API_BASE_URL` | **Preview** | `https://api-staging.triassess.id.vn/api/v1` |
| `VITE_GOOGLE_CLIENT_ID` | Production + Preview | `<client-id>.apps.googleusercontent.com` |

**`/api/v1` ở cuối là bắt buộc** — `src/config/env.ts` không tự thêm, nó chỉ cắt dấu `/` thừa.

Hai điều nữa:

- **Mọi biến `VITE_*` đi vào bundle JavaScript tải về máy người dùng.** Chỉ đặt giá trị công khai.
  Client secret, signing key, API key của LLM sống ở backend (`NFR-08`).
- **Đổi biến không tự deploy lại.** Vercel chỉ áp biến mới cho deployment mới — sau khi sửa phải vào
  Deployments → *Redeploy*.

### 5.6 Lockfile — đã commit, dùng `npm ci`

`frontend/package-lock.json` **nằm trong git** (từ 2026-12-02), và cả CI lẫn Vercel đều chạy
`npm ci` chứ không `npm install`. Nhờ vậy bốn nơi — máy bạn, máy đồng đội, GitHub Actions và
Vercel — cài **đúng một cây phụ thuộc**, kể cả 671 gói gián tiếp mà `package.json` không nhắc tới.

Trước đó lockfile bị `.gitignore` chặn với lý do *"mỗi máy tự sinh"*. Cái giá phải trả hiện ra ngày
2026-12-02: job Frontend của CI đỏ với `npm error Cannot read properties of null (reading
'edgesOut')` — npm crash khi phải giải cây từ đầu. Và nó đi ngược chính mục tiêu của hai môi trường
dùng chung database: chống *"máy ông này chạy được, máy ông kia không"*.

Ba hệ quả khi làm việc hằng ngày:

| Việc | Lệnh |
| --- | --- |
| Clone lần đầu, hoặc sau khi `git pull` có đổi lockfile | `npm ci` |
| Thêm hoặc nâng một package | `npm install <tên>` — **commit cả `package.json` và `package-lock.json`** |
| Lockfile lệch `package.json` | `npm ci` thoát với lỗi, đó là có chủ ý — chạy `npm install` để đồng bộ rồi commit |

**Đừng sửa tay `package-lock.json`.** Xung đột merge trên file này thì lấy một bên bất kỳ rồi chạy
`npm install` để npm dựng lại, đừng gộp tay từng dòng.

**Lockfile sinh trên Windows vẫn cài được trên Linux.** npm 7 trở lên ghi **mọi** biến thể nền tảng
của các gói tối ưu — bản hiện tại có 51 gói như vậy, gồm `@rolldown/binding-linux-x64-gnu` và
`lightningcss-linux-x64-gnu` mà runner `ubuntu-latest` cần. Đây là chỗ `npm ci` hay vỡ nhất, nên khi
nâng Vite hay Tailwind thì kiểm lại:

```powershell
node -e "const l=require('./frontend/package-lock.json');console.log(Object.entries(l.packages).filter(([k,v])=>(v.os||[]).includes('linux')).length + ' goi linux')"
```

---

## 6. Google OAuth — một client cho cả ba môi trường

Theo lựa chọn của nhóm. Google Cloud Console → APIs & Services → **Credentials** → OAuth client ID
loại *Web application*.

**Authorized redirect URIs** — thêm đủ **ba** dòng:

```
http://localhost:5173/auth/callback
https://staging.triassess.id.vn/auth/callback
https://triassess.id.vn/auth/callback
```

**Authorized JavaScript origins** — ba dòng:

```
http://localhost:5173
https://staging.triassess.id.vn
https://triassess.id.vn
```

Google so khớp **chính xác**, kể cả chữ hoa chữ thường và dấu `/` ở cuối. Thiếu một dòng thì môi
trường đó trả `redirect_uri_mismatch`.

**Backend không cần khai `Google__AllowedRedirectUris`.** Allow-list dẫn xuất từ
`Frontend__BaseUrl` + `Frontend__OAuthCallbackPath` (`/auth/callback`, đã có trong
`appsettings.json`). Chỉ khai khi cần nhiều hơn một URL cho **cùng một** môi trường — và khi khai
thì nó thay thế hoàn toàn giá trị dẫn xuất.

> Cái giá của việc dùng chung một client: `Google__ClientSecret` của production nằm trên cùng một
> trang Google Cloud với của dev. Ai đọc được nó cũng đóng giả được backend production. Nếu sau này
> muốn tách, chỉ cần tạo client thứ hai và đổi hai biến `Google__*` của site103210 — không phải sửa
> code.

---

## 7. Quy trình hằng ngày

```
feature/xyz ──PR──> develop ──tự động──> staging  (test ở đây)
                       │
                       └──PR──> main ──bấm tay──> production
```

1. Làm việc trên `feature/...` hoặc `hotfix/...`, tách từ `develop`.
2. Mở PR vào `develop`. CI phải xanh.
3. Merge → **staging tự deploy** (backend qua Actions, frontend qua Vercel). Cả nhóm test ở
   `staging.triassess.id.vn`.
4. Khi staging ổn: mở PR `develop` → `main`, merge.
5. Frontend production tự lên ngay. **Backend production thì không** — vào Actions bấm *Run workflow*
   (§4.5).

> **Thứ tự ở bước 5 quan trọng khi hợp đồng API đổi.** Frontend production lên trước backend, nên
> trong khoảng giữa hai bước, FE mới đang gọi BE cũ. Với một thay đổi phá vỡ hợp đồng, hãy bấm deploy
> backend **ngay sau khi** merge vào `main`, hoặc tạm dừng merge FE cho tới khi BE xong.

**Migration mới** thì không phải làm gì thêm: `Database__AutoMigrate=true` áp nó lúc app khởi động
sau deploy. Xem log để xác nhận — dòng *"Phát hiện N migration chưa được áp dụng"*.

---

## 8. Checklist lần đầu

### 8.0 Hai bước sai thứ tự sẽ hỏng im lặng

| Phải làm trước | Nếu làm sau |
| --- | --- |
| Đặt `Seed__FirstAdminEmail` **trước** lần khởi động đầu tiên | Database có một Admin không ai đăng nhập được, và sửa biến rồi restart **không** tạo Admin thứ hai (§3.3) |
| DNS trỏ đúng **trước** khi bật Let's Encrypt | Cấp chứng chỉ thất bại, và không có thông báo nào ngoài việc HTTPS cứ không lên |

### 8.1 Thứ tự

**Chuẩn bị (làm một lần, không đụng server)**

- [ ] 1. Mắt Bão: thêm 2 bản ghi CNAME cho `api` và `api-staging` (§1.2)
- [ ] 2. Google Cloud Console: thêm 3 redirect URI + 3 origin (§6)
- [ ] 3. Sinh 2 `Jwt:SigningKey` khác nhau, cất ở chỗ an toàn của nhóm (§2.2)

**Backend staging**

- [ ] 4. Scripting: .NET 8 · Integrated · 32-bit · InProcess (§2.1)
- [ ] 5. Copy connection string của `triassess-staging` (§2.2)
- [ ] 6. Khai **đủ 9 biến bắt buộc**, `Seed__FirstAdminEmail` là email Google thật (§2.2)
- [ ] 7. Domains → Add domain `api-staging.triassess.id.vn`; chờ `nslookup` xanh (§1.3)
- [ ] 8. HTTPS → Enable; chờ xong rồi bật HTTPS Redirect (§2.3)
- [ ] 9. Deploy → WebDeploy = Enabled → Test connection → ghi lại mật khẩu (§4.1)
- [ ] 10. GitHub: khai 4 secret `STAGING_*` (§4.2)
- [ ] 11. Actions → *Deploy backend — staging* → Run workflow
- [ ] 12. Mở `https://api-staging.triassess.id.vn/health` → phải thấy `{"status":"ok"}`
- [ ] 13. Mở `https://api-staging.triassess.id.vn/swagger` → phải thấy Swagger UI
- [ ] 14. Đăng nhập bằng email Admin đã seed; `GET /auth/me` trả về role Admin

**Backend production** — lặp lại 4–13 với `site103210`, `triassess-prod`, `PROD_*`, và:

- [ ] 15. `ASPNETCORE_ENVIRONMENT=Production`, `Google__AllowedHostedDomain=fpt.edu.vn`
- [ ] 16. Khai đủ 4 biến `Email__*` (§2.2) — production bắt buộc
- [ ] 17. Settings → Environments → `production` → bật Required reviewers (§4.3)
- [ ] 18. `https://api.triassess.id.vn/swagger` phải trả **404** — đúng thiết kế

**Frontend**

- [ ] 19. Vercel → Root Directory = `frontend` (§5.1)
- [ ] 20. Production Branch = `main` (§5.2)
- [ ] 21. Add domain `triassess.id.vn`; chép bản ghi A mà Vercel đưa sang Mắt Bão (§1.2, §5.3)
- [ ] 22. Add domain `staging.triassess.id.vn` → Preview → Git Branch `develop` (§5.3)
- [ ] 23. **Deployment Protection → Vercel Authentication → Disabled** (§5.4)
- [ ] 24. Khai 3 biến môi trường, đúng Environment từng cái (§5.5)
- [ ] 25. Redeploy cả hai nhánh để biến mới có hiệu lực
- [ ] 26. Mở `staging.triassess.id.vn` **từ cửa sổ ẩn danh** — không được hỏi đăng nhập Vercel
- [ ] 27. Đăng nhập Google trên staging, rồi trên production

**Dọn dẹp**

- [ ] 28. Mở ticket xin AlwaysRunning cho cả hai site, **hoặc** tạo planned task 30 phút (§2.4)
- [ ] 29. Settings → Branches: bảo vệ `main` và `develop`, bắt buộc CI xanh (§4.4)
- [ ] 30. Chạy folder `_SETUP` của collection Postman trên staging để dựng dữ liệu test
      (`docs/plans/postman-test-plan.md`)

---

## 9. Hỏng thì xem ở đâu

**Nơi xem log của backend**: Control Panel → site → **Logs**. Bốn thẻ: *Event logs* (giữ 7 ngày),
*Access logs*, **ASP.NET Core debug** (stdout của app — đây là thẻ quan trọng nhất), *HttpPlatform
debug*.

Bật stdout: Logs → *ASP.NET Core debug* → Status = **Enabled** (thao tác này restart app). File ghi
vào `/wwwroot/logs/stdout_*.log`, tải qua FTP hoặc WebFTP. **Tắt lại sau khi xong** — nó làm chậm app
và ăn đĩa.

> **Mỗi lần deploy sẽ TẮT lại stdout logging.** Công tắc đó thực chất là thuộc tính
> `stdoutLogEnabled` trong `wwwroot/web.config`, mà `dotnet publish` sinh lại file này với giá trị
> `false` và Web Deploy ghi đè lên bản trên server. Đang debug một lỗi khởi động mà deploy lại thì
> nhớ bật lại công tắc. Thư mục `logs/` thì an toàn — nó nằm trong `skip-directory-paths` của cả hai
> workflow.

| Triệu chứng | Nguyên nhân thường gặp | Sửa |
| --- | --- | --- |
| `HTTP 500.30` ngay sau deploy | Thiếu một biến bắt buộc — hay gặp nhất là `Jwt__SigningKey` ngắn hơn 32 ký tự | Bật ASP.NET Core debug, đọc dòng đầu của stdout |
| `500.30`, log nói `InvalidOperationException: Không áp được migration hoặc seed` | `ConnectionStrings__Default` sai, hoặc đang dùng chuỗi `public.` | Dùng chuỗi **Local access** (§2.2) |
| `500.30`, log nói `hostpolicy.dll was not found` | Bản publish thiếu file | Chạy lại workflow; đừng upload file lẻ bằng tay |
| Web Deploy đỏ với **401** | Mật khẩu Web Deploy đã đổi | Lấy mật khẩu mới ở Control Panel, cập nhật secret (§4.2) |
| Web Deploy đỏ với **lỗi kết nối** | Thiếu `:8172`, hoặc WebDeploy chưa Enabled | §4.1, §4.2 |
| Frontend lỗi CORS | `Frontend__BaseUrl` không khớp origin thật, hoặc đang mở từ một preview URL ngẫu nhiên | §2.2, mục *Về `Cors__AllowedOrigins`* |
| Google trả `redirect_uri_mismatch` | Thiếu URI trong Google Console, hoặc lệch dấu `/` cuối | §6 |
| Backend trả `REDIRECT_URI_NOT_ALLOWED` | `Frontend__BaseUrl` của site không khớp nơi frontend đang chạy | §2.2 |
| Vào `staging.triassess.id.vn` bị hỏi đăng nhập Vercel | Deployment Protection | §5.4 |
| Deep link như `/schedule/12` trả 404 trên Vercel | Ba nguyên nhân, kiểm theo thứ tự: (1) Root Directory chưa trỏ `frontend`; (2) `frontend/vercel.json` chưa có trong commit ĐÃ PUSH — Vercel build từ remote, không từ máy bạn; (3) `vercel.json` sai schema nên build hỏng và domain giữ bản deploy cũ | §5.1 |
| Job nền không chạy, báo cáo kẹt ở `Queued` | App pool đã ngủ sau 3 tiếng | §2.4 |
| App tự restart, log nói *"private bytes memory limit"* | Vượt 512 MB | §2.5 |
| Đăng nhập Admin không được ở lần đầu | `Seed__FirstAdminEmail` lúc khởi động đầu còn là placeholder | §3.3 |
| Nộp file 30–50 MB bị từ chối (`404.13` hoặc `413`) dù app cho tới 50 MB | IIS có trần request riêng, mặc định 30.000.000 byte, chặn trước khi tới app | Thêm `web.config` có `requestLimits maxAllowedContentLength="53477376"`. **Chưa thử trên MonsterASP** — thử ở staging trước |
| Đổi biến ở Vercel mà không thấy tác dụng | Biến chỉ áp cho deployment mới | Redeploy (§5.5) |

---

## 10. Những gì bản deploy này CHƯA có

Ghi ra để không ai tưởng là đã có:

| Thiếu | Hệ quả | Khi nào làm |
| --- | --- | --- |
| **Hàng đợi gửi lại email** | Một đợt SMTP chết là một đợt thư mất; lỗi chỉ ghi log mức Error | Việc riêng, không bị chặn bởi module nào |
| **Kênh realtime của `FR-OBS-11`** | Hội đồng phải tự nạp lại trang để thấy dòng biên bản của người khác; ngưỡng 2 giây của `NFR-03` chưa đạt | Khi dựng SignalR hub. MonsterASP hỗ trợ WebSocket sẵn, không cần bật gì — nhưng hub **phải** gọi `EnsureCouncilMemberOfSessionAsync` tường minh vì nó không đi qua middleware của controller |
| **Sao lưu `App_Data`** | MonsterASP sao lưu database hằng ngày (Premium), nhưng file minh chứng nằm trên đĩa site. Mất là mất minh chứng mà SHA-256 trong DB đang trỏ tới (`NFR-12`) | Nên làm sớm: tải định kỳ `wwwroot/App_Data` qua FTP, hoặc chuyển sang kho ngoài |
| **Kịch bản E2E trên SQL Server thật** | 10/12 module mới chỉ chạy E2E trên SQLite. Khác biệt provider đã cắn một lần (bẫy #9, #11 ở `backend/CLAUDE.md` §4.2) | Chạy `docs/plans/e2e-flow-test-plan.md` trên staging sau khi §8 xong |
| **Lockfile của frontend** | Build không tái lập hoàn toàn | §5.6 |
| **Giám sát / cảnh báo** | Không ai biết production chết cho tới khi có người mở trang | Planned task của §2.4 đã gọi `/health`; thêm một dịch vụ uptime miễn phí là đủ |
