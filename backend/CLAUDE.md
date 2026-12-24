# TriAssess backend — kiến trúc, xử lý lỗi, lệnh

> Mục §2–§4 tách từ `../AGENTS.md`, giữ nguyên số mục để các tham chiếu `§x` vẫn đúng. Đọc `../AGENTS.md` (§0 bắt buộc,
> §5 checklist PR, §6 trạng thái) trước. Dòng import dưới đây để Claude Code mở thẳng trong `backend/` vẫn nạp nó.

@../AGENTS.md

## 2. Kiến trúc

Clean Architecture bốn tầng. **Mũi tên phụ thuộc chỉ đi vào trong**, không bao giờ đi ra.

```
TriAssess.Api            →  TriAssess.Application  →  TriAssess.Domain
TriAssess.Infrastructure →  TriAssess.Application  →  TriAssess.Domain
```

| Project | Chứa gì | KHÔNG được chứa |
| --- | --- | --- |
| **Domain** | Entity, enum, quy tắc nghiệp vụ thuần, hằng số nghiệp vụ | EF Core, ASP.NET, MediatR, DTO, bất kỳ package nào |
| **Application** | Command, Query, Handler, Validator, DTO, interface ra ngoài (`IApplicationDbContext`, `IJwtTokenService`, …), exception nghiệp vụ | `DbContext` cụ thể, HTTP, `HttpContext`, SQL |
| **Infrastructure** | `ApplicationDbContext`, EF configuration, migration, implementation của các interface ở Application, gọi dịch vụ ngoài | Logic nghiệp vụ, quyết định nghiệp vụ |
| **Api** | Controller, middleware, filter, DI wiring, `appsettings` | Logic nghiệp vụ, truy vấn EF trực tiếp |

**Domain không tham chiếu package nào.** Nếu bạn thấy mình cần thêm package vào `TriAssess.Domain.csproj`,
gần như chắc chắn thứ bạn đang viết thuộc tầng khác.

### 2.1 CQRS với MediatR

Mỗi thao tác là **một Command hoặc một Query**, và sống trong **một file duy nhất** cùng với request,
response DTO, validator và handler của nó — kiểu vertical slice.

```
Application/
  Auth/
    Common/
      SessionIssuer.cs                   ← service dùng chung bởi 3 command đăng nhập
      PasswordRules.cs                   ← chính sách mật khẩu NFR-06, dùng ở 2 chỗ
    Commands/
      SignInWithGoogleCommand.cs         ← command + validator + handler trong MỘT file
      RefreshSessionCommand.cs
      ...
    Queries/
      GetCurrentUserQuery.cs             ← query + response DTO + handler
```

**Vì sao một file chứ không ba.** Đọc một thao tác là đọc liền mạch *đầu vào → quy tắc validate →
xử lý*, không phải nhảy giữa ba file. Mỗi file hiện khoảng 80–150 dòng, vẫn dễ đọc.
**Tách ra file riêng khi** một file vượt ~200 dòng, hoặc khi response DTO được dùng ở nhiều thao tác —
lúc đó DTO chuyển sang `Common/Models/` (ví dụ `AuthSessionDto` dùng bởi 3 command).

| Quy tắc | Lý do |
| --- | --- |
| **Command** đổi dữ liệu và trả về cái vừa tạo hoặc `Unit` | Đọc tên là biết nó ghi |
| **Query** không bao giờ đổi dữ liệu | Query có side effect là bug chờ nổ |
| Một handler làm **một việc** | Handler 300 dòng là dấu hiệu nên tách command |
| Handler **không gọi handler khác** | Dùng chung thì tách ra service ở Application hoặc method ở Domain |
| Validator chỉ kiểm **hình dạng đầu vào** | Quy tắc cần truy vấn database thuộc handler (xem SRS §5.1 cột Tầng) |

### 2.2 Bắt buộc có comment trên mỗi Command, Query và Handler

**Không được bỏ.** Người đọc phải biết một function làm gì **mà không cần mở body của nó**.

Khuôn tối thiểu:

```csharp
/// <summary>
/// FR-AUTH-01 · Đổi authorization code của Google lấy phiên đăng nhập.
/// Xác thực id_token, tra tài khoản theo GoogleSubjectId (lần đầu theo email rồi lưu sub),
/// từ chối nếu chưa được import hoặc đã bị vô hiệu hoá, rồi phát access + refresh token.
/// </summary>
/// <remarks>
/// Quy tắc: BR-15 (Google là đường chính) · BR-20 (chỉ tài khoản đã import và đang hoạt động).
/// Lỗi: INVALID_STATE · GOOGLE_EXCHANGE_FAILED · ACCOUNT_NOT_PROVISIONED · ACCOUNT_INACTIVE.
/// </remarks>
```

Nội dung bắt buộc của `<summary>`:

1. **Mã FR** mà nó hiện thực — để truy vết về SRS
2. **Một câu** nói nó làm gì, viết theo nghiệp vụ không theo kỹ thuật
3. Các bước chính nếu handler có nhiều bước

Nội dung bắt buộc của `<remarks>` khi có:

4. **Mã BR** mà nó phải tuân thủ
5. **Danh sách mã lỗi** nó có thể ném ra

**Comment giải thích *vì sao*, không giải thích *cái gì*.** `// tăng i lên 1` là rác. `// BR-18: commit chỉ
được lấy tại LockAt, không phải lúc Finalize — nếu chụp sớm thì minh chứng code và bản demo lệch nhau` là
thứ cứu người đọc sau ba tháng.

### 2.3 Tách bạch DTO và Entity — không được trộn

| Loại | Ở đâu | Dùng để |
| --- | --- | --- |
| **Entity** | `Domain/` | Ánh xạ sang bảng database. **Không bao giờ** trả thẳng ra controller |
| **Request DTO** | Cùng folder với command/query | Hình dạng đầu vào từ client |
| **Response DTO** | Cùng folder, hoặc `Application/Common/Models/` nếu dùng ở nhiều chỗ | Hình dạng đầu ra tới client |

**Ba điều cấm:**

| Cấm | Vì sao |
| --- | --- |
| Trả `User` (entity) ra response | Rò rỉ `PasswordHash`, `FailedLoginCount`, `GoogleSubjectId`; và mọi lần đổi schema là một breaking change của API |
| Nhận entity làm tham số của command | Client gửi được field mà nó không có quyền đổi |
| Đặt `[JsonPropertyName]` hay attribute của ASP.NET lên entity | Trộn tầng; entity là của Domain, không biết gì về HTTP |

Map bằng tay trong handler hoặc bằng extension method `ToDto()`. **Không dùng AutoMapper** — với dự án cỡ này
nó làm việc map trở nên vô hình, và lỗi map chỉ lộ ra ở runtime.

### 2.4 Phong cách code

**Đơn giản ở chỗ chỉ cần đơn giản, phức tạp chỉ ở chỗ cần phức tạp.**

| Chỗ nên đơn giản | Cách làm |
| --- | --- |
| Query đọc một bản ghi | `await _db.Users.FirstOrDefaultAsync(...)` rồi map. Không cần repository, không cần specification |
| Validator | Vài dòng `RuleFor`. Không tự viết framework validate |
| Map entity → DTO | Gán tay, hoặc một `ToDto()` extension |
| Controller | Nhận request, gọi `_mediator.Send`, trả kết quả. **Không có `if` nghiệp vụ nào** |

| Chỗ xứng đáng phức tạp | Vì sao |
| --- | --- |
| Assignment guard (`NFR-05`) | Phải nối ba bảng phân công; viết lại ở từng handler là bảo đảm sẽ lệch nhau |
| Xoay vòng refresh token (`FR-AUTH-02`) | Phát hiện token dùng lại và thu hồi cả chuỗi là yêu cầu bảo mật thật |
| Thuật toán TRI-2 (`FR-TRI-02`) | Lõi của đề tài; xứng đáng có kiểu riêng và test riêng |
| Job niêm phong (`FR-EVD-05`) | Idempotent + khoá dòng; chỗ tranh chấp đồng thời nguy hiểm nhất hệ thống |

**Không thêm abstraction cho một implementation.** `IUserRepository` chỉ gọi `DbSet<User>` là lớp vỏ rỗng —
`IApplicationDbContext` đã đủ để test. Chỉ tạo interface khi (a) cần thay nhà cung cấp — `IJwtTokenService`,
`IGoogleOAuthService`, `IEmailSender` — hoặc (b) cần fake trong test.

---

### 2.5 Transaction và ACID — "tốt nhất có thể", không tuyệt đối

FR nào **liên kết chặt với nghiệp vụ khác** — ghi nhiều bảng, hoặc *kiểm rồi mới ghi* trên dữ liệu mà request khác
có thể đổi cùng lúc — thì phải quản lý transaction chặt để giữ ACID **tốt nhất có thể**. "Tốt nhất có thể" chứ
không bắt buộc tuyệt đối: có tình huống ACID được **đánh đổi có chủ ý** để lấy một thứ quan trọng hơn.

| Tình huống | Cách làm |
| --- | --- |
| Một thao tác ghi nhiều bảng | Gom vào **một** `SaveChangesAsync` — EF đã bọc nó trong một transaction. Chỉ mở transaction tường minh khi buộc phải lưu nhiều lần |
| *Kiểm rồi ghi* (check-then-act): "còn ít nhất một Admin", "phiên bản = max + 1", "username chưa ai dùng" | Chọn cơ chế **rẻ nhất mà vẫn đúng**, theo thứ tự: ràng buộc database (unique index, CHECK) → concurrency token → transaction `Serializable` / khoá dòng. Kiểm trong code mà không có một trong ba thứ đó thì hai request song song sẽ cùng vượt qua |
| Gọi dịch vụ ngoài (GitHub, LLM, email) | **Không** gọi trong transaction đang giữ khoá. Ghi trạng thái trước, gọi sau, kết quả ghi bằng một lần lưu khác |
| Thử lại sau xung đột | `ChangeTracker.Clear()` rồi đọc lại — xem bẫy #6 ở §4.2 |

**Đánh đổi ACID được phép khi có lý do tốt hơn**, ví dụ: niêm phong không bị chặn khi GitHub lỗi (`NFR-10`); job dài
chia lô để không giữ khoá quá lâu; gửi email sau khi đã commit. Khi đánh đổi thì **bắt buộc**:

1. Ghi lý do ngay tại chỗ: `// ACID tradeoff: <đổi lấy gì> — <vì sao chấp nhận được>`.
2. Phần bị tách ra phải **idempotent** hoặc có đường **bù** (chạy lại không sinh trùng, lỗi giữa chừng không để dữ
   liệu nửa vời mà không ai biết).

### 2.6 Envelope response thành công — một hình dạng cho cả 12 module

Mọi response **thành công có body** ra dưới dạng `{ success, data, meta }` (`docs/api/README.md` §1.3). Controller KHÔNG
tự dựng envelope: nó kế thừa `ApiControllerBase` và trả qua đúng một trong năm hàm sau.

| Hàm | Dùng cho | HTTP |
| --- | --- | --- |
| `Payload(dto)` | Một đối tượng | `200` |
| `PagedPayload(pagedResult)` | Danh sách — `data` là mảng `items`, phần đếm vào `meta.pagination` | `200` |
| `PagedPayload(data, pagedResult)` | Danh sách có thêm field tổng hợp ngoài trang | `200` |
| `CreatedPayload(location, dto)` | Vừa tạo tài nguyên | `201` |
| `AcceptedPayload(dto)` | Job bất đồng bộ | `202` |

`204 No Content` thì `return NoContent()` như bình thường — không có body nên không có envelope.

**Ba điều hay làm sai:**

| Sai | Đúng |
| --- | --- |
| `return Ok(dto)` | `return Payload(dto)` — `Ok` trả DTO trần, không có envelope |
| `[ProducesResponseType<TermDto>(200)]` | `[ProducesResponseType<ApiResponse<TermDto>>(200)]` — nếu không thì Swagger và client sinh từ OpenAPI đều lệch với thực tế |
| `Payload(pagedResult)` cho endpoint danh sách | `PagedPayload(pagedResult)` — nếu không thì phần đếm nằm trong `data` thay vì `meta.pagination` |

**Lỗi thì KHÔNG dùng envelope này** mà dùng RFC 9457 (§3 dưới đây). Hai hình dạng là có chủ ý: `status` của
HTTP đã nói "thành công hay không", và `success` có mặt để frontend phân biệt hai envelope bằng **một** field.

**Enum C# thật ra JSON là chuỗi PascalCase** — `Program.cs` đăng ký `JsonStringEnumConverter`. Phần lớn "enum"
của hệ thống là hằng số chuỗi của Domain nên không cần converter, nhưng enum thật thì có (ví dụ `status` của
điều kiện chuyển trạng thái mốc). Để mặc định thì frontend nhận `0`, `1`, `2` và mọi thứ lệch ngay khi ai đó
thêm một giá trị vào giữa.

### 2.7 Controller — đặt tên theo TÀI NGUYÊN, một controller một file

Controller là tầng mỏng nhất của hệ thống nhưng là chỗ người mới mở ra đầu tiên. Bốn luật dưới đây có vì
12 module hiện thực qua 12 đợt, và mỗi đợt không có luật là một đợt trôi theo gu của người viết — đã phải
dọn một lần: ba file `SchedulingController.cs`, `RegistrationController.cs`, `ReportsController.cs` từng
**không chứa class nào cùng tên**, mở ra tìm class trùng tên thì không có.

| # | Luật | Vì sao |
| --- | --- | --- |
| 1 | **Tên controller = đoạn TÀI NGUYÊN của route**, không phải tên module SRS | Đây là quy ước của ASP.NET Core. `api/v1/councils` → `CouncilsController`. `Scheduling`, `Registration`, `Triangulation` là tên **module**, không phải tài nguyên HTTP — đọc tên không biết nó phục vụ đường nào |
| 2 | **Một controller một file, tên file = tên class** | Quy ước C#. Vi phạm là người đọc không tìm được class bằng tên file, và `git log --follow` trên một controller kéo theo lịch sử của ba controller khác |
| 3 | **`[Route]` khai tường minh tới đoạn tài nguyên**, không dừng ở `[Route("api/v1")]` | Prefix trần làm hình dạng route vô hình ở mức class; phải đọc từng `[HttpGet("...")]` mới biết controller phục vụ gì |
| 4 | **Module SRS ghi ở `<summary>`**, không ghi vào tên class | Một tài nguyên có thể nhận endpoint của nhiều module (xem `MeController` dưới đây). Tên phản ánh **route**, doc comment phản ánh **truy vết FR** |

**`MeController` là mẫu của luật 1 và 4.** Nó phục vụ `api/v1/me` và gom endpoint của **ba module**:
`PUT /me/research-consent` + `PUT /me/github-username` (USR), `GET /me/schedule` (SCH),
`GET /me/results` + `/me/notifications*` (RPT). Gom theo route là **đúng**, vì chính hợp đồng API chọn
`/me/*` làm prefix cho mọi thao tác "lên chính mình" (`docs/api/usr.md`, `sch.md`, `rpt.md` đều ghi vậy).
Tách thành `MeUsrController` / `MeSchController` / `MeRptController` thì ba class tranh một prefix, Swagger
loãng ra mà không được gì. Module nằm ở `<summary>`: `/// USR · Các thao tác của người dùng lên CHÍNH MÌNH`.

**Hai controller ĐƯỢC chia một tài nguyên** khi chúng khác nhau về vai hoặc về phân quyền — hiện có bốn
chỗ như vậy, và `review-sessions` đã lên **bốn** class chứ không còn là một cặp:

| Tài nguyên | Hai controller | Ranh giới |
| --- | --- | --- |
| `api/v1/teams` | `TeamsController` + `TeamRegistrationController` | Nhóm (ACD) vs phiếu đăng ký của nhóm (REG) |
| `api/v1/rounds` | `RoundsController` + `RoundSchedulingController` | Vòng đời mốc (ACD) vs xếp lịch cho mốc (SCH) |
| `api/v1/privacy-notice` | `PrivacyNoticeController` + `PrivacyNoticeAdminController` | Người dùng xác nhận vs ADM đăng phiên bản |
| `api/v1/review-sessions` | `ReviewSessionsController` + `CouncilSessionController`, và `TriangulationController` + `DecisionsController` trỏ vào | PM dời/huỷ lượt (SCH) vs hội đồng chấm trong lượt (OBS). Hai class sau phục vụ tài nguyên riêng của mình nhưng có action neo vào lượt (TRI), vì lúc tạo thì quyết định chưa có id |

Khi làm vậy thì `<summary>` của **cả hai** phải nói rõ ranh giới. `ReviewSessionsController` là mẫu:
*"Các thao tác MỞ, KHOÁ và ĐÓNG một lượt thuộc FR-OBS-10 (module OBS), không ở đây: chúng do thành viên
hội đồng thực hiện, còn mọi thứ ở controller này là của PM."* Thiếu câu đó thì người sau thêm endpoint vào
sai controller, và sai controller nghĩa là sai `[Authorize]` — một lỗ phân quyền, không phải một lỗi thẩm mỹ.
**Đổi tên file và class KHÔNG đổi route.** Mọi controller khai `[Route]` bằng **chuỗi literal**; không chỗ
nào dùng token `[controller]`, và không có `CreatedAtAction` hay `nameof(XController)` nào. Nên tách file
hay đổi tên class là refactor an toàn: hợp đồng API, `docs/api/*.md` và collection Postman không bị ảnh
hưởng. Kiểm lại trước khi tin:

```bash
grep -rn '\[controller\]' src/TriAssess.Api/          # phải không có kết quả
grep -rnE 'nameof\([A-Za-z]+Controller\)|CreatedAtAction' src/TriAssess.Api/Controllers/
```

**Nợ đã biết, đừng thêm vào:** năm controller còn khai `[Route("api/v1")]` trần — `AiRunsController`,
`AnalyticsController`, `ObservationsController`, `SubmissionsController`, `TriangulationController`.
Sửa chúng khi có việc đi ngang qua; **controller mới thì theo đủ bốn luật ngay**.

**`DecisionsController` đã sửa, và nó là mẫu cho năm cái còn lại.** Prefix thành `api/v1/decisions`;
tám action bỏ đoạn `decisions/` khỏi template vì prefix đã mang nó; hai action của tài nguyên **khác**
— `GET` + `POST /review-sessions/{id}/decision` — khai **template tuyệt đối** `"/api/v1/…"`, dạng mà
ASP.NET Core hiểu là bỏ qua prefix của class (precedent: `FrameworksController` với
`/api/v1/framework-codes/{code}/history`). Đây là chỗ dễ làm hỏng hợp đồng API nhất trong cả §2.7, nên
**đừng sửa mà không đo**: tính route hiệu lực của mọi action từ source, so trước/sau, sửa đúng thì
không một route nào đổi.

**Luật 2 nay đã sạch, và không quay lại im lặng được nữa.** Bốn file từng chứa hai controller đã được
tách ở commit `6247fa6` (2026-12-05) thành `MinutesController.cs`, `ImportBatchesController.cs`,
`RoomsController.cs`, `TeamRepositoryController.cs` — không đổi một dòng logic nào, nên route không
đụng tới. Từ cùng commit đó `docs/api/build-endpoint-notes.mjs` kiểm luôn §7c bằng đúng một phép so
`c.file !== c.name + '.cs'`, nên một controller khai sai file hiện ngay ở bảng *Chỗ chưa chuẩn* của
`docs/api/endpoint-notes.md` **và** của `endpoint-notes/<module>.md` ở lần sinh lại kế tiếp.

Đếm lại hiện trạng từ code — số action và số controller hiện tại nằm ở `docs/api/endpoint-notes.md`
(bản sinh ra). Số file nhiều hơn số class đúng một là ĐÚNG: file dư là `ApiControllerBase.cs`, nó không chứa controller nào nên vòng lặp
dưới đây bỏ qua nó.

```bash
ls src/TriAssess.Api/Controllers/*.cs | wc -l
grep -hoE 'public sealed class [A-Za-z]+Controller' src/TriAssess.Api/Controllers/*.cs | wc -l

# file nào có tên KHÔNG khớp class nào bên trong (phải không in ra gì)
for f in src/TriAssess.Api/Controllers/*.cs; do
  b=$(basename "$f" .cs); [ "$b" = ApiControllerBase ] && continue
  grep -qE "class $b\b" "$f" || echo "LỆCH: $f"
done
```

---

## 3. Xử lý lỗi — mã lỗi phải chuẩn xác

Đây là chỗ dự án này **không** được làm cho qua. Response lỗi là hợp đồng với frontend.

### 3.1 Một đường ra duy nhất

Mọi lỗi đi qua `ExceptionHandlingMiddleware` và ra dưới dạng **RFC 9457 Problem Details**. **Không** controller
nào tự `return BadRequest("…")`.

```json
{
  "type":     "https://triassess.app/errors/account-not-provisioned",
  "title":    "Tài khoản chưa được cấp quyền",
  "status":   403,
  "code":     "ACCOUNT_NOT_PROVISIONED",
  "source":   "Authorization",
  "detail":   "Email này không có trong danh sách đã import của kỳ nào.",
  "instance": "/api/v1/auth/google/callback",
  "traceId":  "00-4bf9…",
  "errors":   null
}
```

| Field | Vai trò |
| --- | --- |
| `code` | **Hợp đồng cho frontend.** FE bắt theo field này, không bắt theo `title` |
| `source` | **Lỗi phát sinh ở đâu**: `Validation` · `Authentication` · `Authorization` · `BusinessRule` · `NotFound` · `Conflict` · `RateLimit` · `ExternalService` · `Unexpected` |
| `title`, `detail` | Văn bản cho người đọc, có thể đổi theo `Accept-Language` |
| `errors` | Chỉ có ở `VALIDATION_FAILED`: `{ "fieldName": ["thông điệp"] }` |

### 3.2 Mỗi nguyên nhân một mã riêng

**Không gộp nhiều nguyên nhân vào một mã chung chung.** Thông điệp phải nói đúng cái sai.

| ❌ Sai | ✅ Đúng |
| --- | --- |
| `400 BAD_REQUEST` "Yêu cầu không hợp lệ" cho mọi thứ | `INVALID_STATE` · `GOOGLE_EXCHANGE_FAILED` · `REDIRECT_URI_NOT_ALLOWED` · `CURRENT_PASSWORD_REQUIRED` — mỗi cái một mã, một thông điệp |
| `403 FORBIDDEN` cho mọi lỗi quyền | `FORBIDDEN_ROLE` (thiếu role) · `FORBIDDEN_ASSIGNMENT` (đúng role, sai phân công) · `FORBIDDEN_BEFORE_JUDGMENT_LOCK` (`BR-31`) · `PRIVACY_NOTICE_REQUIRED` · `ACCOUNT_INACTIVE` |
| `"Dữ liệu không hợp lệ"` không nói field nào | `errors: { "newPassword": ["Mật khẩu phải có ít nhất 10 ký tự.", "Mật khẩu phải có cả chữ và số."] }` |

**Ba mã 403 là bắt buộc phải tách**, vì chúng tương ứng đúng **ba lớp phân quyền** của `NFR-05` + `BR-31`, và
`NFR-05` yêu cầu test phủ cả ba.

### 3.3 Hai ngoại lệ — nơi lỗi *phải* mơ hồ

Có đúng hai chỗ mà quy tắc trên bị **đảo lại có chủ ý**, vì đặc tả yêu cầu chống dò thông tin. Đừng "sửa" chúng.

| Nơi | Luật | Vì sao |
| --- | --- | --- |
| `POST /auth/login` | Email không tồn tại · chưa đặt mật khẩu · mật khẩu sai · tài khoản bị vô hiệu hoá → **đều** trả `401 INVALID_CREDENTIALS`, cùng một `title` | `FR-AUTH-04`: *"thông báo lỗi không tiết lộ email có tồn tại hay không"* |
| `POST /auth/password/reset` | Token không tồn tại · đã hết hạn · đã dùng → **đều** trả `400 RESET_TOKEN_INVALID` | Nói rõ "token đã dùng" cho biết token đó từng tồn tại |

**Nhưng vẫn phải debug được**: handler ghi **lý do chính xác** vào log qua `InternalReason` của exception.
`InternalReason` **không bao giờ** được serialize ra response.

```csharp
throw AppError.InvalidCredentials(internalReason: "PasswordMismatch");
```

### 3.4 Chọn exception nào

| Exception | HTTP | Dùng khi |
| --- | --- | --- |
| `AppValidationException` | 400 | FluentValidation thất bại, hoặc body không parse được |
| `BadRequestException` | 400 | Đầu vào hợp lệ về hình dạng nhưng không dùng được: token hết hạn, state sai |
| `BusinessRuleException` | 400 | Vi phạm một `BR-xx`; **`detail` phải nêu mã quy tắc** |
| `UnauthenticatedException` | 401 | Chưa xác thực hoặc thông tin xác thực sai |
| `ForbiddenException` | 403 | Đã xác thực nhưng không đủ quyền — **chọn đúng một trong năm mã** ở §3.2 |
| `NotFoundException` | 404 | Không tồn tại, **hoặc** người gọi không được phép biết nó tồn tại |
| `ConflictException` | 409 | `rowVersion` lệch, hoặc trạng thái không cho phép |
| `LockedException` | 423 | Tài khoản bị khoá tạm, hoặc dữ liệu đã niêm phong |
| `RateLimitedException` | 429 | Vượt hạn mức |

Exception **không** thuộc danh sách trên → middleware trả `500 INTERNAL_ERROR` với `source: "Unexpected"`,
log full stack trace, và **không** để lộ thông điệp nội bộ ra response.

### 3.5 Trả `404` chứ không `403` khi cần

Id trong hệ thống này là **số tuần tự, đoán được**. Khi người gọi không được phép **biết** một tài nguyên tồn
tại, trả `404 NOT_FOUND`. Trả `403` trong trường hợp đó là rò rỉ sự tồn tại của tài nguyên.

---

## 4. Lệnh hay dùng

```bash
cd backend

dotnet build                                    # build cả solution
dotnet test                                     # chạy toàn bộ test
dotnet run --project src/TriAssess.Api          # chạy API, Swagger ở /swagger

# EF Core — luôn chạy từ thư mục backend/
dotnet ef migrations add <Tên> \
  --project src/TriAssess.Infrastructure \
  --startup-project src/TriAssess.Api \
  --output-dir Persistence/Migrations
dotnet ef database update \
  --project src/TriAssess.Infrastructure \
  --startup-project src/TriAssess.Api
```

**Phiên bản package khai ở `backend/Directory.Packages.props`**, không khai trong từng `.csproj`. Thêm hay nâng
package thì sửa **một** file đó — cách này chặn việc bốn project dùng bốn phiên bản EF Core khác nhau.

### 4.1 Hai bộ test

| Project | Chạy cái gì | Phủ yêu cầu nào |
| --- | --- | --- |
| `tests/TriAssess.Application.UnitTests` | Logic Domain và handler, trên **SQLite in-memory** | `NFR-17` coverage Domain + Application · `NFR-06` lockout · quy tắc *(app)* |
| `tests/TriAssess.Api.IntegrationTests` | **Host thật** qua `WebApplicationFactory`, cũng trên SQLite | `NFR-05` test cả case **allow** và **deny** · hợp đồng mã lỗi · màn chặn `BR-38` |

**Dùng SQLite chứ không dùng provider InMemory của EF.** InMemory **không ép unique index** và không có
ngữ nghĩa quan hệ, nên test sẽ xanh trong khi production đỏ. SQLite ép được, kể cả unique index **có điều
kiện** của `GoogleSubjectId` và `GitHubUsername`.

**Integration test cấu hình host bằng `builder.UseSetting(...)`, không bằng `ConfigureAppConfiguration`.**
`Program.cs` đọc `builder.Configuration` **ngay lúc đăng ký service** (để báo thiếu `Jwt:SigningKey` sớm);
với minimal hosting, callback `ConfigureAppConfiguration` chỉ chạy khi host được build — tức **sau** đoạn đó.

```bash
# Nếu đang `dotnet run` API thì file DLL bị lock và build cả solution sẽ lỗi MSB3027.
# Dừng app, hoặc build riêng test project mà không rebuild dependency:
dotnet build tests/TriAssess.Api.IntegrationTests --no-dependencies
dotnet test  tests/TriAssess.Api.IntegrationTests --no-build
```

### 4.2 Bẫy đã gặp — đừng đi lại vào

| # | Bẫy | Dấu hiệu | Cách tránh |
| --- | --- | --- | --- |
| 1 | **`LangVersion` phải là `12.0`, đừng đổi về `latest`** | `array.Contains(x)` trong LINQ query của EF nổ **lúc chạy** với `ArgumentException: GenericArguments[1], 'System.ReadOnlySpan\`1[System.String]' … violates the constraint of type parameter 'TRet'`. **Build không có một cảnh báo nào**, và thông điệp lỗi không hề nhắc tới `Contains` | `latest` trên SDK 10 bật first-class span của C# 14, làm `Contains` bind sang `MemoryExtensions.Contains(ReadOnlySpan<T>, T)` thay vì `Enumerable.Contains`. Đã ghim ở `Directory.Build.props` và có test hồi quy `EfLinqLanguageVersionTests` |
| 2 | **Stack trace trỏ sai dòng khi exe đã cũ** | Số dòng trong stack trace lấy từ PDB của bản **đã build**, không phải từ source hiện tại. Sửa code rồi vẫn thấy lỗi cũ | `dotnet build` lại rồi khởi động lại app trước khi kết luận. Lỗi ở mục 1 từng bị lần sai nguyên nhân vì điều này |
| 3 | **Integration test cấu hình bằng `builder.UseSetting`, không bằng `ConfigureAppConfiguration`** | Host test ném `InvalidOperationException: Thiếu Jwt:SigningKey` dù đã khai trong `ConfigureAppConfiguration` | `Program.cs` đọc config ngay lúc đăng ký service; callback `ConfigureAppConfiguration` của minimal hosting chạy muộn hơn |
| 4 | **Fake sinh giá trị theo bộ đếm phải dùng CHUNG trong một test** | `SqliteException: UNIQUE constraint failed: RefreshTokens.TokenHash` trong test có hai lần đăng nhập | Hai instance `FakeSecureTokenService` riêng đều sinh `token-0001`. Nâng fake lên field của test class |
| 5 | **`PrivacyNoticeContent` không được đặt tên `PrivacyNotice`** | `CS0118: 'PrivacyNotice' is a namespace but is used like a type` | Trùng với namespace `TriAssess.Application.PrivacyNotice`. Đừng đặt tên type trùng tên namespace của module |
| 6 | **Thử lại sau `DbUpdateConcurrencyException` phải `ChangeTracker.Clear()` rồi đọc lại**, không chỉ `Reload` | `AuditLogs` có hai dòng cho một thay đổi; dòng thừa mang giá trị cũ đã sai | `AuditLogInterceptor` thêm dòng audit vào ChangeTracker **trước** khi lưu; lần lưu hỏng để lại chúng ở trạng thái `Added`. Mẫu đúng: `RecordFailedAttemptAsync` trong `SignInWithPasswordCommand`, vòng thử lại trong `SessionIssuer.IssueAsync`, nhánh xung đột của `RefreshSessionCommand` |
| 7 | **Đổi kiểu một cột thuộc khoá chính trong migration** | `dotnet ef migrations add` sinh `AlterColumn` trơn; trên SQL Server lệnh đó lỗi vì khoá chính phụ thuộc cột | Sửa tay migration: `DropPrimaryKey` → `AlterColumn` → `AddPrimaryKey`. Dữ liệu cũ không chuyển kiểu được thì phải xử lý **trước** — xem migration `PrivacyNoticeVersions` trong `git log` — nó không còn trong cây sau khi lịch sử migration được gộp ngày 2026-12-01 — và comment `ACID tradeoff` của nó: xoá dữ liệu chỉ được vì chưa deploy. Luôn xem `dotnet ef migrations script` trước khi commit |
| 8 | **Mọi request của TestServer chung một "IP"** | Test gọi `/auth/login` nhận `429 RATE_LIMITED` khi chạy cả bộ, nhưng xanh khi chạy riêng | Host chung của collection đặt hạn mức theo IP rất cao. Test về hạn mức dựng host riêng: `new TriAssessApiFactory(new Dictionary<string, string?> { ["Auth:LoginRequestsPerMinutePerIp"] = "3" })` — xem `RateLimitingTests` |
| 9 | **`ExecuteInTransactionAsync` có thể chạy operation NHIỀU lần** | Hai lần đăng phiên bản thông báo song song: một bên `500` với `Violation of PRIMARY KEY … duplicate key value is (4)` dù transaction là `Serializable` | `EnableRetryOnFailure` coi deadlock `1205` là lỗi tạm thời và chạy lại lambda; entity `Added` của lần hỏng vẫn nằm trong ChangeTracker nên lần sau lưu cả hai. `ExecuteInTransactionAsync` đã `ChangeTracker.Clear()` trước mỗi lần chạy lại — vì vậy operation **phải tự đọc trong lambda** mọi entity nó sửa; entity đọc trước khi gọi sẽ bị tách khỏi context ở lần chạy lại. Chỉ lộ trên SQL Server thật (SQLite của integration test không deadlock) |
| 10 | **`datetime2` không lưu `DateTimeKind`** | Response trả `"2026-10-21T06:41:39.04"` không có `Z` khi giá trị đọc từ DB, nhưng có `Z` khi vừa tạo trong request — frontend hiểu nhầm thành giờ địa phương | `ApplicationDbContext.ConfigureConventions` gắn `UtcDateTimeConverter` cho mọi `DateTime`/`DateTime?`; đừng gỡ. Test hồi quy `Thoi_gian_doc_tu_database_luon_co_hau_to_Z` |
| 11 | **CHECK constraint trên cột `decimal` phải `CAST(... AS REAL)`** | Test SQLite đỏ với `CHECK constraint failed: CK_OgaComponents_MinPartScore` trên một giá trị **hợp lệ** (2 trong khoảng 0–10) | SQLite lưu `decimal` là TEXT, và trong SQLite mọi TEXT **lớn hơn** mọi số, nên `'2' BETWEEN 0 AND 10` là FALSE. Viết `CAST([cột] AS REAL) BETWEEN 0 AND 10` — đúng trên cả SQL Server lẫn SQLite. Đã áp cho `OgaComponents`, `OgaScores` |
| 12 | **Khoá ngoại TỰ THAM CHIẾU trong một lần ghi phải gán NAVIGATION, không gán Id** | `CHECK constraint failed: CK_AssessmentRounds_FrameworkOrSourceRound` khi clone chuỗi mốc (`FR-ACD-09`) | Mốc đích chưa có `Id` trước `SaveChanges`, nên mẫu "ghi với `SourceRoundId = null` rồi sửa sau" bị CHECK từ chối ngay ở lệnh INSERT đầu. Gán `cloned.SourceRound = clonedBinding` để EF tự sắp thứ tự insert và tự điền khoá ngoại trong **cùng một** lần lưu |
| 13 | **Test double của hàng đợi việc nền KHÔNG được chạy việc ngay trong request** | `dotnet test` **treo** (không đỏ) ở test import | Host test dùng **một** `SqliteConnection` cho cả host; chạy việc nền lồng trong request làm hai `DbContext` cùng mở trên một connection và chặn nhau. Production không có vấn đề đó vì việc chạy SAU request với connection riêng từ pool. `ImmediateBackgroundJobQueue` **giữ việc lại**; test gọi `Factory.RunPendingJobsAsync()` trước khi poll |
| 14 | **Enum C# trong response ra JSON là SỐ nếu không đăng ký converter** | Test đọc `GetString()` trên field enum nhận `InvalidOperationException: ... target element has type 'Number'` | `Program.cs` đã `AddJsonOptions` với `JsonStringEnumConverter` (`docs/api/README.md` §1.2). Đừng gỡ; và khi thêm enum mới vào DTO thì không cần làm gì thêm |
| 15 | **Repo KHÔNG ghim SDK, nên mỗi máy build bằng một compiler khác** | `dotnet build` đỏ ở máy mình mà CI xanh trên đúng commit đó, với lỗi không liên quan gì tới thay đổi của mình | Không có `global.json`, nên `dotnet` lấy SDK **mới nhất đã cài**; CI thì `setup-dotnet` ghim `8.0.x` → `8.0.428`. Đã gặp hai kiểu: SDK 9.0.321 báo `CS1998` ở một test `async` không `await` (`TreatWarningsAsErrors` biến nó thành lỗi), và SDK 8.0.1xx báo `CS0121` ambiguous cho `string.Split` khi đối số là **collection expression**. Cả hai đã chữa tại gốc nên cây build xanh trên 8.0.134, 9.x, 11.x và 8.0.428 của CI — **đừng chữa bằng cách thêm `global.json`**: ghim một phiên bản mà máy khác không có thì `dotnet` không chạy nổi. Trước khi kết luận "CI hỏng", chạy `dotnet --version` và so với `dotnet-version` trong `.github/workflows/ci.yml` |
