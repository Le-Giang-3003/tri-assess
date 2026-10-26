# TriAssess — Hướng dẫn cho người (và AI) viết code trong repo này

> **Đọc file này trước khi viết dòng code đầu tiên.** Nó không phải tài liệu tham khảo để tra khi cần — nó là
> điều kiện để code của bạn được merge.

---

## 0. BẮT BUỘC — ba việc phải làm trước khi code

### 0.1 Đọc tài liệu của phần mình sắp làm

**Không bao giờ hiện thực một module hay một function mới mà chưa đọc đặc tả của nó.** Code đoán theo tên
function là nguồn lỗi lớn nhất của dự án này, vì nghiệp vụ đánh giá có nhiều quy tắc ngược trực giác
(ví dụ: hội đồng **không được** chọn kết luận tốt hơn gợi ý; GVHD **không được** sửa đánh giá của mình sau
khi niêm phong).

| Sắp làm gì | Phải đọc |
| --- | --- |
| **Bất kỳ module hay function nào** | `docs/triassess-srs-v1.0.md` §3.2 — tìm đúng `FR-xxx-nn`, đọc **cả cột Tiêu chí chấp nhận** |
| **Bất kỳ endpoint nào** | `docs/api/README.md` (quy ước chung) rồi `docs/api/<module>.md` của module đó. Module chưa hiện thực: endpoint dự kiến ở `docs/api/planned-endpoints.md` |
| Màn hình, phân quyền màn hình | SRS §3.1.1 (screen flow), §3.1.2 (screen descriptions), §3.1.3 (**Screen Authorization**) |
| Phân quyền endpoint | SRS §2.1 + `docs/api/README.md` §1.6 — **phân quyền hai lớp**, ba mã 403 khác nhau |
| Quy tắc nghiệp vụ | SRS §2.3 (42 BR) — cột **Tầng** cho biết quy tắc đó sống ở Domain, Application hay Infrastructure. Quy tắc *(app)* cần unit test: **45 dòng** ở `docs/triassess-database-design-v3.8.md` §14.2 |
| Trạng thái của một entity | SRS §3.1.6 — **mọi chuyển trạng thái phải có một FR làm chủ** (bảng cột ↔ FR: DB doc §14.1) |
| Bảng, cột, kiểu dữ liệu, khoá nghiệp vụ, index | `docs/triassess-database-design-v3.8.md` — **70 bảng**, đã áp delta SRS §3.2.14. Bảng có ✅ thì **migration là nguồn đúng**; bảng chưa hiện thực thì **file DB là nguồn đúng** |
| Ngưỡng hiệu năng, bảo mật, AI | SRS §3.3 (28 NFR) — mỗi NFR có **một con số** và **một cách kiểm chứng** |
| Mô hình đánh giá, 5 mốc, claim | SRS §4 — quy trình chung của mọi mốc §4.1.1, chuỗi Fall 2026 §4.2, kết quả nối giữa các mốc §4.2.1 |
| Function này thuộc iteration nào | SRS §5.1.5 (function → TP3/TP4/TP5 của phiếu) |

**Ba thứ phải kiểm trước khi mở PR**, vì chúng ràng buộc **mọi** function:

| NFR | Ràng buộc | Dấu hiệu đã làm sai |
| --- | --- | --- |
| `NFR-05` | Mọi endpoint kiểm **cả account role và phân công** | Controller chỉ có `[Authorize(Roles = "...")]` mà không gọi assignment guard |
| `NFR-13` | Mọi thay đổi dữ liệu vào `AuditLogs` | Có đường ghi đi vòng qua EF interceptor (raw SQL, `ExecuteUpdate`, bulk) |
| `NFR-21` | Không hard-code ngưỡng, mức trần, giờ slot, trọng số, thành phần hội đồng | Xuất hiện hằng số `0.75`, `20`, `"07:00"`, `0.32` trong code |

### 0.2 Config môi trường của riêng mình

**Lần đầu clone repo, chạy đúng hai bước này trước khi build:**

```bash
cd backend/src/TriAssess.Api
cp appsettings.Example.json appsettings.Development.json
# rồi mở appsettings.Development.json và điền các giá trị có dấu <...>
```

`appsettings.Development.json` **đã nằm trong `.gitignore`** nên mỗi người một bản, không đạp lên nhau và
không ai phải sửa file của người khác. **Đừng bao giờ** sửa `appsettings.json` để nhét giá trị của máy mình
vào — file đó được commit và chỉ chứa giá trị mặc định không bí mật.

`appsettings.Example.json` ghi rõ từng field cần gì và lấy ở đâu. Field nào còn `<...>` là field bạn phải
điền; field nào đã có giá trị là mặc định dùng được luôn.

**Nếu bạn làm frontend thì thêm hai bước nữa:**

```bash
cd frontend
cp .env.example .env.local
# rồi mở .env.local và điền các giá trị có dấu <...>
npm install
```

`.env.local` cũng **đã nằm trong `.gitignore`**, và `.env.example` theo đúng quy ước của
`appsettings.Example.json`: `<...>` là phải điền, có giá trị là mặc định dùng được luôn.

**Mọi biến `VITE_*` đi vào bundle JavaScript tải về máy người dùng** — ai mở DevTools cũng đọc được. Chỉ
đặt ở đó giá trị công khai (URL, client ID, feature flag). Secret vẫn chỉ sống ở
`appsettings.Development.json` (`NFR-08`).

**Thêm một biến môi trường cho frontend là sửa ba chỗ**: `.env.example` → `src/vite-env.d.ts` →
`src/config/env.ts`, rồi nhắc trong mô tả PR để mọi người copy lại `.env.example`. Thiếu chỗ nào cũng thành
một kiểu lỗi khác nhau; `frontend/.env.example` giải thích từng kiểu.

**Gọi API thì đọc `docs/api/`**: `README.md` một lần (envelope, mã lỗi chung, phân trang, TypeScript dùng
chung), rồi `docs/api/<module>.md` của module đang làm — mỗi endpoint ghi gửi gì, nhận gì, lỗi riêng và
frontend nên làm gì, cuối file có TypeScript interface. File module còn trống nghĩa là backend **chưa có**
endpoint đó; `planned-endpoints.md` chỉ là dự kiến, đừng code theo nó. Xem bảng *Mục lục module* ở
`README.md` để biết phiên bản hiện tại, và cột *Frontend cần làm* trong lịch sử phiên bản khi doc đổi.

### 0.3 Kiểm `.gitignore` trước khi commit lần đầu

```bash
# phải in ra "ignored" cho cả năm file
git check-ignore -v \
  backend/src/TriAssess.Api/appsettings.Development.json \
  backend/src/TriAssess.Api/appsettings.Local.json \
  frontend/.env.local \
  .env \
  secrets.json

# và hai file MẪU thì phải KHÔNG bị ignore — in ra "1" cho cả hai.
# Dùng `-q` chứ không `-v`: với `-v`, git in cả pattern PHỦ ĐỊNH đang khớp
# (`!.env.example`) và exit 0, nhìn vào rất dễ tưởng là file đang bị ignore.
for f in backend/src/TriAssess.Api/appsettings.Example.json frontend/.env.example; do
  git check-ignore -q "$f"; echo "$f -> $?"   # 1 = KHÔNG ignore = đúng
done
```

Nếu một file bí mật **không** bị ignore, sửa `.gitignore` **trước**, không commit rồi sửa sau — lịch sử git
giữ lại vĩnh viễn những gì đã commit.

**Lưu ý về cú pháp `.gitignore`**: git **không** bỏ comment ở cuối dòng. Viết
`!appsettings.Example.json   # file mẫu` thì cả phần comment trở thành một phần của pattern và dòng đó **vô
hiệu**. Comment phải nằm trên **dòng riêng**.

**Tuyệt đối không commit**: client secret của Google, connection string có mật khẩu, JWT signing key, API key
của LLM, token của GitHub App, file `.pfx` / `.key`, hay dữ liệu thật của sinh viên.

---

## 1. Tài liệu của dự án

| File | Nội dung | Khi nào đọc |
| --- | --- | --- |
| `../FA26SE121_TRIASSESS_Capstone-Project-Register_v1.1_EN.md` *(thư mục cha)* | Phiếu đăng ký v1.1 — **mốc tham chiếu và căn cứ cao nhất về phạm vi**. SRS bản 1.1 đã được rà theo từng mục của phiếu | Khi tranh luận cái gì in/out of scope |
| `docs/triassess-srs-v1.0.md` *(bản 1.2)* | **Nguồn duy nhất** của 98 function, 28 NFR, 44 màn hình, Screen Authorization, 29 use case, Conceptual ERD, mô hình 5 mốc | Trước mọi việc |
| `docs/api/` — `README.md` + một file mỗi module | Hợp đồng API cho frontend. **`README.md` §1.3 envelope thành công `{success, data, meta}`** — đọc trước khi viết controller đầu tiên; §2 quy tắc tăng phiên bản. AUTH, USR, ACD, REG đầy đủ input/output; 8 module còn lại để trống, endpoint dự kiến ở `planned-endpoints.md` | Trước khi viết controller |
| `docs/triassess-database-design-v3.8.md` | **70 bảng**, data dictionary, quan hệ, cột trạng thái ↔ FR, checklist **45** quy tắc *(app)*, chỗ lệch giữa tài liệu và migration (§15) | Trước khi thêm entity, EF configuration hay migration |
| `docs/FA26SE121_TRIASSESS_Functional-Requirements_full_VI_v1.1.md` | Annex của phiếu: **bản xuất nguyên văn FR v2.4** (92 FR). **Không** có 6 FR thêm sau Review 1 và còn lệch actor — khi lệch, SRS §3.2 đúng | Không cần khi code |
| `docs/notes/RV1_Notes.txt` | Biên bản Review 1 — lý do của mọi thay đổi `[v1.1]` | Khi cần biết *vì sao* một yêu cầu tồn tại |

**API doc đã tách theo module** (2026-10-25) — `docs/triassess-api-v1.0.md` không còn. Comment trong code còn
ghi `api doc §x` theo bản một-file cũ (ví dụ `api doc §4.2` = `docs/api/acd.md`); tra bảng ở `docs/api/README.md` §3.
Viết comment mới thì ghi tên file, ví dụ `docs/api/acd.md`.

**`docs/old/` — không dùng làm căn cứ.** Đó là tài liệu dựng trên phiếu đăng ký cũ, nhiều chỗ đã sai (ví dụ: bản cũ
nói hệ thống dừng ở Hội đồng 1.1 và **không có điểm số**; phiếu v1.1 thêm Council 1.2 có ma trận điểm; bản cũ
giao khung đánh giá cho Admin, phiếu v1.1 giao cho Program Manager). Nội dung của business rules, actors, use
cases đã được gộp vào SRS. **Ngoại lệ duy nhất** — chưa có bản mới nên vẫn phải đọc, và **SRS thắng khi lệch**:

| File trong `docs/old/` | Chỉ đọc phần | Khi nào |
| --- | --- | --- |
| `triassess-committee-1-1.md`, `triassess-review-1-2.md` | Ngưỡng, dung sai, bảng dẫn xuất, rule key của 11 + 13 + 25 nhận định (SRS §4.3 chỉ có danh mục) | Khi làm FWK seed, OBS, TRI |
| `triassess-use-cases-v2.2.md` | 8 use case specification `UC-01`…`UC-08` (luồng chính, luồng ngoại lệ) | Khi làm một luồng hoàn chỉnh |
| `triassess-database-design-v3.7.md` | Không đọc — v3.8 đã thay | — |

**Khi tài liệu nói khác nhau**, thứ tự ưu tiên: Syllabus SEP490 → phiếu đăng ký v1.1 → Hướng dẫn v1.3 của
GVHD → SRS → API doc → database design v3.8 → các file còn lại. SRS §5.3 liệt kê **28 việc còn mở** (#1–#29,
#7 đã chốt); nếu phần bạn làm nằm trong đó, hỏi trước khi code.

---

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
| Validator chỉ kiểm **hình dạng đầu vào** | Quy tắc cần truy vấn database thuộc handler (xem SRS §2.3 cột Tầng) |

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
  --startup-project src/TriAssess.Api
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
| 7 | **Đổi kiểu một cột thuộc khoá chính trong migration** | `dotnet ef migrations add` sinh `AlterColumn` trơn; trên SQL Server lệnh đó lỗi vì khoá chính phụ thuộc cột | Sửa tay migration: `DropPrimaryKey` → `AlterColumn` → `AddPrimaryKey`. Dữ liệu cũ không chuyển kiểu được thì phải xử lý **trước** — xem `PrivacyNoticeVersions` (và comment `ACID tradeoff` của nó: xoá dữ liệu chỉ được vì chưa deploy). Luôn xem `dotnet ef migrations script` trước khi commit |
| 8 | **Mọi request của TestServer chung một "IP"** | Test gọi `/auth/login` nhận `429 RATE_LIMITED` khi chạy cả bộ, nhưng xanh khi chạy riêng | Host chung của collection đặt hạn mức theo IP rất cao. Test về hạn mức dựng host riêng: `new TriAssessApiFactory(new Dictionary<string, string?> { ["Auth:LoginRequestsPerMinutePerIp"] = "3" })` — xem `RateLimitingTests` |
| 9 | **`ExecuteInTransactionAsync` có thể chạy operation NHIỀU lần** | Hai lần đăng phiên bản thông báo song song: một bên `500` với `Violation of PRIMARY KEY … duplicate key value is (4)` dù transaction là `Serializable` | `EnableRetryOnFailure` coi deadlock `1205` là lỗi tạm thời và chạy lại lambda; entity `Added` của lần hỏng vẫn nằm trong ChangeTracker nên lần sau lưu cả hai. `ExecuteInTransactionAsync` đã `ChangeTracker.Clear()` trước mỗi lần chạy lại — vì vậy operation **phải tự đọc trong lambda** mọi entity nó sửa; entity đọc trước khi gọi sẽ bị tách khỏi context ở lần chạy lại. Chỉ lộ trên SQL Server thật (SQLite của integration test không deadlock) |
| 10 | **`datetime2` không lưu `DateTimeKind`** | Response trả `"2026-10-21T06:41:39.04"` không có `Z` khi giá trị đọc từ DB, nhưng có `Z` khi vừa tạo trong request — frontend hiểu nhầm thành giờ địa phương | `ApplicationDbContext.ConfigureConventions` gắn `UtcDateTimeConverter` cho mọi `DateTime`/`DateTime?`; đừng gỡ. Test hồi quy `Thoi_gian_doc_tu_database_luon_co_hau_to_Z` |
| 11 | **CHECK constraint trên cột `decimal` phải `CAST(... AS REAL)`** | Test SQLite đỏ với `CHECK constraint failed: CK_OgaComponents_MinPartScore` trên một giá trị **hợp lệ** (2 trong khoảng 0–10) | SQLite lưu `decimal` là TEXT, và trong SQLite mọi TEXT **lớn hơn** mọi số, nên `'2' BETWEEN 0 AND 10` là FALSE. Viết `CAST([cột] AS REAL) BETWEEN 0 AND 10` — đúng trên cả SQL Server lẫn SQLite. Đã áp cho `OgaComponents`, `OgaScores` |
| 12 | **Khoá ngoại TỰ THAM CHIẾU trong một lần ghi phải gán NAVIGATION, không gán Id** | `CHECK constraint failed: CK_AssessmentRounds_FrameworkOrSourceRound` khi clone chuỗi mốc (`FR-ACD-09`) | Mốc đích chưa có `Id` trước `SaveChanges`, nên mẫu "ghi với `SourceRoundId = null` rồi sửa sau" bị CHECK từ chối ngay ở lệnh INSERT đầu. Gán `cloned.SourceRound = clonedBinding` để EF tự sắp thứ tự insert và tự điền khoá ngoại trong **cùng một** lần lưu |
| 13 | **Test double của hàng đợi việc nền KHÔNG được chạy việc ngay trong request** | `dotnet test` **treo** (không đỏ) ở test import | Host test dùng **một** `SqliteConnection` cho cả host; chạy việc nền lồng trong request làm hai `DbContext` cùng mở trên một connection và chặn nhau. Production không có vấn đề đó vì việc chạy SAU request với connection riêng từ pool. `ImmediateBackgroundJobQueue` **giữ việc lại**; test gọi `Factory.RunPendingJobsAsync()` trước khi poll |
| 14 | **Enum C# trong response ra JSON là SỐ nếu không đăng ký converter** | Test đọc `GetString()` trên field enum nhận `InvalidOperationException: ... target element has type 'Number'` | `Program.cs` đã `AddJsonOptions` với `JsonStringEnumConverter` (`docs/api/README.md` §1.2). Đừng gỡ; và khi thêm enum mới vào DTO thì không cần làm gì thêm |

---

## 5. Checklist trước khi mở PR

| # | Việc |
| --- | --- |
| 1 | Đã đọc đúng `FR-xxx-nn` trong SRS §3.2 và endpoint tương ứng trong API doc? |
| 2 | Mọi Command, Query và Handler có `<summary>` nêu **mã FR** và việc nó làm? |
| 3 | Mọi endpoint có `[Authorize]` đúng role **và** gọi assignment guard? (`NFR-05`) |
| 4 | Endpoint trả dữ liệu Industry có kiểm `JudgmentLockedAt`? (`BR-31`) |
| 5 | Có test cho **cả case allow và case deny**, cho từng role? (`NFR-05`) |
| 6 | Mỗi nguyên nhân lỗi có **mã riêng**, không gộp vào một mã chung? (§3.2) |
| 7 | Không trả entity ra response, không nhận entity làm input? (§2.3) |
| 7b | Controller kế thừa `ApiControllerBase` và trả qua `Payload` / `PagedPayload` / `CreatedPayload` / `AcceptedPayload`, KHÔNG `return Ok(dto)`? `ProducesResponseType` khai `ApiResponse<T>`? (§2.6) |
| 8 | Không hard-code ngưỡng, giờ, trọng số? (`NFR-21`) |
| 9 | `dotnet build` không warning, `dotnet test` xanh |
| 10 | `git status` không có file bí mật nào; `appsettings.json` không chứa giá trị của máy mình |
| 11 | Nếu thêm cột hay bảng: đã tạo migration, đã cập nhật `docs/triassess-database-design-v3.8.md` (bảng cột, §1 cột **Hiện thực** thành ✅, §15 nếu lệch), và ghi delta vào SRS §3.2.14 nếu thay đổi do function kéo theo |
| 12 | Nếu thêm hay đổi endpoint: đã cập nhật `docs/api/<module>.md` **từ code**, tăng phiên bản đúng quy tắc (`docs/api/README.md` §2), thêm dòng *Lịch sử phiên bản* và sửa bảng *Mục lục module*? Module đầu tiên viết theo `docs/api/_template.md` |
| 13 | Thao tác *kiểm rồi ghi* hoặc ghi nhiều bảng: đã có ràng buộc DB / concurrency token / transaction đủ chặt? Chỗ nào đánh đổi ACID đã ghi `// ACID tradeoff:` kèm lý do? (§2.5) |

---

## 6. Trạng thái hiện tại

| Module | Function | Trạng thái |
| --- | --- | --- |
| **AUTH** | 6 | ✅ **Xong** — 9 endpoint, migration `InitialAuthSchema`, `RefreshTokenRevokedAtConcurrencyToken`, `UserLoginCountersConcurrencyTokens`. Đã rà lại theo SRS 1.1 và API doc 1.3 ngày 2026-10-21: bộ đếm đăng nhập sai nay đúng cả khi gửi song song (`NFR-06`) |
| **USR** | 6 | ✅ **4/6 xong** — `FR-USR-01`, `03`, `04`, `05`: 17 endpoint (`docs/api/usr.md`), migration `PrivacyNoticeVersions`. `FR-USR-02` lùi tới module AI; `FR-USR-06` làm sau ACD và SCH (SRS 1.2 §3.2.2) |
| **ACD** | 9 | ✅ **Xong** — `FR-ACD-01`…`09`: 27 endpoint (`docs/api/acd.md`), migration `AcdAcademicSetup` (13 bảng). Dựng `IAssignmentGuard` — **lớp 2 của `NFR-05`** — và điền `assignments` thật cho `/auth/me`, `GET /users/{id}`, `deactivate` |
| **REG** | 10 | ✅ **Xong** — `FR-REG-01`…`10`: 20 endpoint (`docs/api/reg.md`), migration `RegScopeAndTraceability` (6 bảng). Bổ sung `IAssignmentGuard.EnsureTeamSupervisorAsync` — lớp 2 cho mọi thao tác của GVHD |
| **FWK** | 7 | ✅ **Xong** — `FR-FWK-01`…`07`: 17 endpoint (`docs/api/fwk.md`), migration `FwkClaimCatalog` (4 bảng). `FR-FWK-06` là **seeder**, không có endpoint: nạp 3 khung của Fall 2026 ở trạng thái `Draft` |
| *Test* | — | **669 test xanh** (498 unit + 171 integration). Kịch bản E2E 60 bước trên SQL Server thật đã chạy cho AUTH + USR (2026-10-21); **ACD, REG và FWK chưa chạy E2E trên SQL Server thật** |
| 7 module còn lại | 60 | Chưa — `docs/api/<module>.md` để trống; endpoint dự kiến ở `docs/api/planned-endpoints.md`. **Viết file module theo `_template.md`, từ code, cùng PR hiện thực** |

**FR chưa làm của các module đã bắt đầu** — đừng coi module là "xong hẳn" khi còn các dòng này:

| FR / phần | Trạng thái | Làm khi | Căn cứ |
| --- | --- | --- | --- |
| `RegistrationFormChanges.ReasonActionItemId` chưa có FK và chưa kiểm mục đó có thật | Nhận và lưu, không kiểm | Cùng module TRI, khi có bảng `ActionItems` | `docs/api/reg.md` · DB doc §15 |
| Cửa sổ sửa sổ use case (`USE_CASES_LOCKED`) | **Không chặn** — `UseCaseEditWindow.FindSealedAtAsync` luôn trả `null` | Cùng `FR-EVD-05`; chỉ đổi thân hàm đó | SRS `FR-REG-06` · `docs/api/reg.md` |
| Chốt danh sách demo workflow tự động | Chỉ GVHD chốt bằng tay | `FR-TRI-06` gọi chính `FreezeDemoWorkflowsCommand` sau khi công bố quyết định Review 2 | SRS `FR-REG-09` |
| Nhánh `+council(session)` khi đọc và khi chốt workflow | Chưa mở | Khi SCH có `CouncilMembers` — thêm một nhánh ở `RegistrationAccess` | `docs/api/reg.md` |
| `FR-USR-02` Quản lý cấu hình hệ thống (`Should`) | **Chưa làm** — chỉ có khoá `ai.enabled` do seeder tạo, chưa có endpoint | Cùng module AI, khi biết đủ khoá (`ai.model`, `ai.round_token_budget`) | SRS 1.2 §3.2.2 · `docs/api/planned-endpoints.md` |
| `FR-USR-06` Báo cáo phân quyền | **Chưa làm** | Sau ACD và SCH — 4/5 mục kiểm tra xung đột đọc bảng của hai module đó | SRS 1.2 §3.2.2 · `docs/api/planned-endpoints.md` |
| `councilMemberships` trong `assignments` của `/auth/me`, `GET /users/{id}`, `POST /users/{id}/deactivate` | `teams` và `supervisedTeams` **đã có dữ liệu thật** (ACD); `councilMemberships` còn là mảng rỗng | Khi SCH có `CouncilMembers` — chỉ điền thêm trong `AssignmentGuard`, hợp đồng giữ nguyên | `docs/api/auth.md` (`Assignments`) |
| Gửi email / thông báo khi gỡ GitHub username, khi đăng phiên bản thông báo mới | Chưa có — module RPT (`FR-RPT-04`) chưa làm | Cùng `FR-RPT-04` | SRS `FR-RPT-04` |
| Xác minh GitHub username là của chính sinh viên | Chỉ tự khai + ADM gỡ khi bị chiếm | Cùng GitHub App (`FR-EVD-07`) | SRS §5.3 #29 |
| Thời hạn lưu dữ liệu (audit log, bản xác nhận) | Chưa chốt, chưa có job dọn | Sau khi chốt nội dung thông báo phiên bản thật | SRS §5.3 #28 |
| Khung seed của FWK đứng ở `Draft`, chưa khung nào `Published` | Seeder nạp `SE-REVIEW-1 v1` (12 nhận định), `SE-REVIEW-2 v1` (13), `SE-COMMITTEE-1.1 v1` (25) nhưng **không publish** | Khi GVHD chốt SRS §5.3 #2 (mức trần A1/A2), #4 (ngưỡng R2-05, C4, TC2), #5 (tên `CheckKey` của C1a, C3) — rồi PM sửa qua API và tự publish | `docs/api/fwk.md` · `FrameworkCatalog` |
| Khung `SE-DEFENSE-1.2` **chưa được seed** | Không có dòng nào; khung `DefenseCommittee` rỗng không publish được | Khi GVHD chốt bộ thành phần điểm (SRS §5.3 #3) — PM tạo qua `POST /frameworks` rồi `PUT .../score-components` | SRS §4.3.4 |
| `decisions` của `GET /frameworks/{id}/usages` | **Luôn rỗng**, kèm `decisionsNotAvailableYet = true` | Cùng `FR-TRI-06`, khi có bảng `MilestoneDecisions` — chỉ đổi phần đọc dữ liệu, hợp đồng API giữ nguyên | `docs/api/fwk.md` · SRS `FR-FWK-07` |
| Danh mục `CheckKey` tra bằng hằng số, chưa tra bảng | `FrameworkCheckKeys.IsKnown` so với 15 rule key + 6 metric key + 6 AI check key khai trong code | Khi ANL có `MetricDefinitions` và AI có bộ check key của `FR-AI-02` — chỉ nới `IsKnown`, mã lỗi không đổi | DB doc §5.3 · `docs/api/fwk.md` |
| Trạng thái `Archived` của khung | Có trong enum và CHECK, **chưa có endpoint** nào đặt nó | Khi cần ngưng dùng một khung cho mốc mới mà vẫn giữ quyết định cũ trỏ về được | DB doc §5.1 |

**Assignment guard (lớp 2 của `NFR-05`) đã có**: `IAssignmentGuard` ở
`Application/Common/Abstractions`, hiện thực `Academic/Common/AssignmentGuard.cs`. **MỘT service duy nhất** cho
cả hệ thống — `BR-02`, `BR-05` và `BR-12` đọc cùng bộ dữ liệu, viết lại ở từng handler là bảo đảm sẽ lệch
nhau. Nó cũng là nguồn của `assignments` ở `/auth/me`, nên thứ frontend thấy và thứ backend dùng để chặn
không bao giờ lệch. Khi SCH có `CouncilMembers`, chỉ điền thêm `GetAssignmentsAsync` — đừng viết guard thứ hai.

**FWK không có lớp 2 của `NFR-05`** — và đó là đúng, không phải thiếu: một khung đánh giá là cấu hình toàn
hệ thống, không thuộc nhóm hay mốc nào, nên không có phân công nào để kiểm. Thay vào đó module có
`FrameworkEditGuard` ở `Application/Frameworks/Common`: **cửa duy nhất** mà tám command ghi đi qua để ép
`BR-21` (khung đã `Published` hoặc `Archived` là chỉ đọc). Thêm command ghi mới thì gọi
`LoadEditableAsync` / `LoadEditableClaimAsync`, **đừng tự kiểm `Status`** — một chỗ quên là một chỗ sửa được
khung đã publish, tức là kết quả của một kỳ đã đóng không còn giải thích được bằng bộ ngưỡng đã dùng.
Tương tự, `FrameworkPublishPreflight` dùng chung bởi endpoint preflight và command publish, nên hai bên
không bao giờ lệch.

**Endpoint đầu tiên dùng lớp 2** là `PATCH /teams/{id}/description` (`FR-ACD-05`): role `Student` là lớp 1,
"phải là leader của chính nhóm này" là lớp 2, hai mã lỗi khác nhau `FORBIDDEN_ROLE` và
`FORBIDDEN_ASSIGNMENT`. Lấy nó làm mẫu cho mọi endpoint có phân công.

**Điều kiện chuyển trạng thái mốc có ba kết quả, không hai**: `Passed` · `Failed` · **`Deferred`**
(`docs/api/acd.md`, *Vòng đời mốc*). `Deferred` là điều kiện của `FR-ACD-08` mà dữ liệu thuộc SCH hoặc TRI chưa hiện thực — nó
**không chặn** bước chuyển, nhưng được trả về nguyên hình và ghi vào `AuditLogs`. Khi làm SCH và TRI, mỗi mục
`Deferred` chỉ cần đổi phần đọc dữ liệu trong `RoundTransitionPreflight`; `key` và hợp đồng API không đổi.

**Pipeline phân quyền đã khoá đúng thứ tự `docs/api/README.md` §1.6** — `Program.cs`:
`UseAuthentication` → `AccountGateMiddleware` (`ACCOUNT_INACTIVE`, `PRIVACY_NOTICE_REQUIRED`) → `UseAuthorization`
(`FORBIDDEN_ROLE`). **Đừng đổi thành MVC filter**: `[Authorize(Roles)]` kiểm ở middleware nên filter nào cũng chạy
sau nó. Endpoint mới chỉ cần `[Authorize(Roles = ...)]`; miễn trừ dùng `[SkipPrivacyNoticeGate]` hoặc
`[AllowInactiveAccount]` (hiện chỉ `/auth/logout`). Muốn kiểm hành vi pipeline mà chưa có endpoint thật thì thêm
action vào `tests/TriAssess.Api.IntegrationTests/TestKit/ProbeController.cs`.

**Khi deploy sau reverse proxy khác máy**: phải bật `UseForwardedHeaders` với `KnownProxies` của proxy đó. Nếu
không, hạn mức theo IP của `/auth/login` và `/auth/password/forgot` thấy mọi người dùng chung IP của proxy.

**Tài liệu đã đổi sau khi AUTH xong — phần code chưa theo** (SRS 1.1, API 1.3, DB v3.8, ngày 2026-10-21):
**không còn chỗ nào**. Đồng ý nghiên cứu (`FR-USR-05` [v1.1]) đã vào code từ đợt USR, và việc cuối cùng của
bảng này — phân quyền module FWK là `ProgramManager` chứ không còn `Admin` — đã được áp khi hiện thực FWK
(`FrameworksController`, `ClaimsController`).

Hai bảng đã migrate lệch v3.7 nhưng **code đúng**, đã ghi vào DB doc §15: `SystemSettings.IsRequired`; `AuditLogs.UserId`
và `SystemSettings.UpdatedByUserId` không có FK.

**28 việc còn mở** ở SRS §5.3 (#1–#29, #7 đã chốt). Không việc nào chặn AUTH, USR hay ACD — ba việc liên quan
tới ACD đều là **dữ liệu cấu hình**, nên code chạy được với giá trị đề xuất và PM sửa khi GVHD chốt:
**#1** thành phần hội đồng Council 1.2 và Council 2 (sửa bằng `PUT /rounds/{id}/council-roles`), **#22** bộ tag
bắt buộc theo mốc (mốc mới **không** tự có tag nào; PM khai bằng `PUT /rounds/{id}/required-artifact-types`),
**#23** `SourceRoundId` của Council 2 hiện trỏ **một** mốc nguồn trong khi Council 2 nhận hạng mục từ **hai**
mốc. Nếu phần bạn làm nằm trong danh sách đó, hỏi GVHD hoặc nhóm trưởng trước khi code.

**Hai bảng của module khác vẫn còn migrate sớm mà chưa có endpoint**, đánh dấu 🟡 ở DB doc §1:
`ArtifactTypes` (EVD) và `OgaScores` (OBS). Khi làm hai module đó, **đừng tạo lại bảng**: thêm cột và
endpoint lên bảng đã có. `OgaComponents` thuộc chính `FR-ACD-07` nên đã xong hẳn, và
`AssessmentFrameworks` nay đã có chủ sở hữu hiện thực (FWK) nên không còn 🟡.
