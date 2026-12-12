# Bộ test ApiDog của TriAssess — import và cách dùng

> File này **viết tay**, không sinh ra. Mọi file `.json` và `.md` khác trong thư mục này **được sinh
> ra** bởi:
>
> ```powershell
> node docs/plans/apidog/build.mjs
> ```
>
> Tài liệu người đọc: [`docs/plans/apidog-test-plan.md`](../apidog-test-plan.md).

**Con số dưới đây được in ra ở cuối mỗi lần chạy `build.mjs`** — file này viết tay nên có thể lạc hậu;
lệch thì tin lệnh, không tin bảng này.

| | |
| --- | --- |
| Phủ | **217 action** trên **40 controller / 37 file** của BE, qua 236 endpoint của spec |
| Ca test | **1 394 ca** — 236 happy path, 222 ca thiếu token, 258 ca deny của `NFR-05` (150 lớp 1 · 98 lớp 2 · 10 lớp 3), 101 validation, 174 không-tồn-tại, 47 phân trang/tham số query, 352 mã lỗi riêng, 4 ca thêm tay. **20 ca** chưa test được, nêu ở §5 của plan |
| Chạy trên | Database **TRỐNG** — backend không còn `DemoDataSeeder` từ 2026-11-30 |
| Bộ Postman | **Vẫn giữ, chạy song song** ở [`../postman/`](../postman) — hai bộ đọc cùng một spec |

## Thư mục này có gì

| Đường dẫn | Sinh ra? | Nội dung |
| --- | --- | --- |
| `build.mjs` | — | Script sinh **cả bộ**. Đọc spec của Postman + `cases/*.json`, không ghi vào `../postman/` |
| `validate.mjs` | — | Kiểm file import theo schema Postman Collection v2.1 trước khi commit |
| `cases/*.json` | — | Override của riêng ApiDog: ca bị chặn, ca thêm tay, ca cần bỏ |
| `doc-intro.md`, `doc-outro.md` | — | Phần văn bản của tài liệu người đọc. **Sửa ở đây**, không sửa `apidog-test-plan.md` |
| `members.mjs` | — | **Chia việc cho 5 người**: ai giữ module nào (theo Report 2 §4), dữ liệu mồi, ai chặn ai, notes riêng. Build **ném lỗi** nếu một endpoint không thuộc về ai, hoặc thuộc hai người |
| `TriAssess.apidog_collection.json` | ✅ | File import — Postman Collection v2.1 |
| `TriAssess.apidog_environment.json` | ✅ | File import — environment |
| `scripts/pre-request.js`, `post-response.js` | ✅ | Hai script tự gán token, để **dán tay** nếu import không giữ được chúng (§3) |
| `waves/*.md` | ✅ | Bảng ca test, một file mỗi đợt |
| `members/*.md` | ✅ | **Phần việc của từng người** — 5 file mang tên 5 thành viên. Mỗi người chỉ cần mở file của mình |
| `../apidog-test-plan.md` | ✅ | Tài liệu người đọc |

---

## 1. Vì sao file import là Postman v2.1, không phải OpenAPI

ApiDog nhập được **cả hai**, nên đây là một lựa chọn, không phải một giới hạn. Lý do:

| | OpenAPI 3.x | **Postman Collection v2.1** |
| --- | --- | --- |
| Nhiều ca cho **một** endpoint | ✗ Một `operation` của một cặp (method, path) mang **một** request schema. 8–10 ca của cùng một endpoint — body sai kiểu, token sai vai, id `999999` — không có chỗ để ở | ✅ Mỗi ca là một `item` riêng, mang body, header và auth riêng |
| Token khác nhau theo ca | ✗ `security` khai ở mức operation, không khai được "ca này đi bằng token sinh viên" | ✅ `request.auth` của từng item |
| Assertion | ✗ Không có khái niệm | ✅ `event.listen = "test"` với `pm.test(...)` — ApiDog chạy được, `pm.*` tương thích |
| Script tự gán token | ✗ Không có chỗ | ✅ `event` cấp collection |
| Cây thư mục | ✗ Chỉ có `tags`, một tầng | ✅ `item` lồng nhau — ở đây là *module → endpoint → ca* |

**Phần "API design" thì không cần file nào cả.** Nhập thẳng OpenAPI của bản đang chạy:

```
https://localhost:7209/swagger/v1/swagger.json
```

File đó **sinh ra từ code**, nên nó luôn đúng hơn bất kỳ file giữ tay — và ApiDog nhập được từ URL để
tự đồng bộ lại. Hai đường bổ sung nhau:

- **Swagger URL** → tab *APIs* của ApiDog: schema, kiểu dữ liệu, tham số của 217 action.
- **File collection ở đây** → tab *Test* / thư mục request: 1 394 ca với dữ liệu vào và mong đợi.

> Từ 2026-12-02 `SwaggerNotesFilter` **gỡ ghi chú** khỏi OpenAPI (để danh sách 217 action quét được
> bằng mắt), nên swagger nhập vào ApiDog sẽ **không có** `summary` / `description`. Ghi chú đầy đủ của
> cả 217 action ở [`docs/api/endpoint-notes.md`](../../api/endpoint-notes.md); muốn có luôn trong
> OpenAPI thì đặt `Swagger:ShowOperationNotes = true`.

---

## 2. Import — ba bước

### 2.1 Collection

1. ApiDog → **New Project** (hoặc mở project có sẵn).
2. Góc trên phải → **Import** → tab **Postman**.
3. Chọn `docs/plans/apidog/TriAssess.apidog_collection.json` → **Confirm**.

Sau khi nhập, cây thư mục phải trông như sau — **249 folder, 1 394 request**:

```
TriAssess API v1 — ApiDog test plan (217 action)
├── _SETUP — Dựng dữ liệu từ database TRỐNG      (14 endpoint, 67 ca)
│   ├── SET-01 · POST /auth/login
│   │   ├── SET-01.OK   · 200 · Đăng nhập tài khoản đang test
│   │   └── SET-01.400  · 400 VALIDATION_FAILED · Sai kiểu dữ liệu ở `email`
│   └── …
├── 00 — AUTH · Xác thực                         (14 endpoint)
├── 01 — USR · Người dùng và hệ thống            (25 endpoint)
└── …
```

### 2.2 Environment

1. **Import** → tab **Postman** → chọn `TriAssess.apidog_environment.json`.
2. Góc trên phải chọn environment **TriAssess — Local (ApiDog)**.

**Nếu ApiDog không nhận file environment**, tạo tay một environment và thêm **12** biến dưới đây. Các
biến còn lại script tự ghi, nên **không cần khai trước** — nhưng khai với giá trị rỗng cũng không sao,
vì ở bộ này chính environment là chỗ script ghi vào.

| Biến | Giá trị |
| --- | --- |
| `baseUrl` | `https://localhost:7209/api/v1` |
| `email` | email tài khoản đang test |
| `password` | mật khẩu tài khoản đang test |
| `adminEmail` | `Seed:FirstAdminEmail` của bạn |
| `pmEmail` | Program Manager (sau khi dựng ở `_SETUP`) |
| `lecturerEmail` | GVHD **của nhóm đang test** |
| `councilEmail` | thành viên hội đồng **của lượt đang test** (`SCH-14`) |
| `studentEmail` | leader **của nhóm đang test** |
| `otherLecturerEmail` | giảng viên **ngoài** phân công — cho ca `403 FORBIDDEN_ASSIGNMENT` |
| `otherStudentEmail` | sinh viên của nhóm **khác** — cho ca `403 FORBIDDEN_ASSIGNMENT` |
| `redirectUri` | `http://localhost:5173/auth/callback` |
| `artifactTypeCode` | `Report3` |

> **Đừng khai biến ở hai chỗ.** Bộ này **cố ý không có** collection variable nào: ApiDog ánh xạ
> collection variable của Postman thành *module variable*, và environment vẫn thắng khi giải `{{x}}`.
> Một biến `token` rỗng ở scope thắng sẽ **che** giá trị script vừa ghi, và mọi request gửi
> `Authorization: Bearer ` rỗng → `401`, trông y hệt token hết hạn. `validate.mjs` báo lỗi nếu
> collection lại mọc ra biến.

### 2.3 Tắt kiểm certificate

ApiDog → **Settings** → **SSL certificate verification: OFF**. Certificate của `localhost:7209` là
certificate dev tự ký; không tắt thì mọi request lỗi ở tầng TLS, trước khi tới backend.

---

## 3. Hai script tự gán token — và cách chữa nếu import làm mất chúng

Bộ này gán token bằng **đúng hai** script ở **cấp collection**, không phải 1 394 script ở từng ca:

| Script | Chạy khi | Làm gì |
| --- | --- | --- |
| **Pre Processor** | trước **mọi** ca | Giải JWT của **cả tám** cặp token; cặp nào còn < 60 giây thì tự `POST /auth/refresh` và ghi lại cặp mới |
| **Post Processor** | sau **mọi** ca | Response nào có `data.accessToken` thì ghi `token`, `refreshToken`, `activeEmail`, `activeRoles`, `userId`, token theo **role**, và token theo **email** (`tokenCouncil`, `tokenOtherLecturer`, `tokenOtherStudent`) |

### 3.1 Kiểm xem import có giữ được script

Tài liệu của ApiDog nói Postman *Pre-request Script* ánh xạ sang *Pre-processor*, và collection
variable ánh xạ sang module variable — nhưng **không khẳng định** script đặt ở **cấp collection** được
giữ lại. Nên kiểm ngay sau khi import, đừng tin:

1. Điền `email` / `password`, Send **`SET-01.OK`**.
2. Mở console / log của ApiDog. Phải thấy một dòng:

   ```
   🔑 Token đã gán cho admin@fpt.edu.vn [Admin]
   ```

3. Xem environment: `token`, `activeEmail`, `activeRoles`, `userId` phải **có giá trị**.
4. Send **`SET-02.OK`** (`GET /auth/me`). Phải `200`, không phải `401`.

Bước 2 hoặc 3 không xảy ra → script đã bị mất khi import. Chữa theo §3.2.

### 3.2 Dán tay hai script

1. Mở `docs/plans/apidog/scripts/pre-request.js`, copy **toàn bộ**.
2. ApiDog → chọn thư mục gốc của collection (hoặc **Project Settings**) → tab **Scripts** →
   **Pre Processors** → **Custom Script** → dán vào.
3. Làm lại với `scripts/post-response.js` vào **Post Processors**.
4. Kiểm lại theo §3.1.

**Đặt ở cấp cao nhất mà ApiDog cho phép.** Dán vào từng folder module thì 13 bản sao phải sửa cùng
lúc mỗi lần đổi cách gán token — đúng cái mà hai script này tồn tại để tránh.

### 3.3 Chỗ `pm.*` có thể khác

Hai script chỉ dùng phần `pm.*` mà ApiDog ghi là tương thích: `pm.environment.get/set`,
`pm.variables.get`, `pm.request.url`, `pm.response.json()`, `pm.sendRequest`, `pm.test`, `pm.expect`,
`console.log`. Ba chỗ đã **phòng sẵn**:

| Chỗ | Phòng thế nào |
| --- | --- |
| `pm.collectionVariables` có thể không tồn tại | Mỗi lần ghi bọc `try/catch`, và **ghi vào environment trước** |
| `atob` có thể không có trong sandbox | Rơi về `require("buffer").Buffer.from(..., "base64")` |
| `pm.sendRequest` có thể không đồng bộ như Postman | Refresh thất bại chỉ `console.warn`, không ném — ca vẫn chạy và trả `401`, và log nói vì sao |

Nếu ApiDog từ chối một hàm nào, sửa ở **`PRE_REQUEST` / `POST_RESPONSE` của `build.mjs`** rồi chạy lại
build — đừng sửa trong ApiDog, lần import sau sẽ ghi đè.

---

## 4. Chạy thử — thứ tự đúng

```
1. _SETUP từ trên xuống            → kỳ, giảng viên, nhóm, sinh viên (kèm 2 câu SQL)
2. Đăng nhập lần lượt 7 tài khoản  → script điền 7 cặp token
3. Đợt 4 (FWK): publish một khung  → mốc mới cần khung đã Published
4. Đợt 2 (ACD-16…24): chuỗi mốc
5. Đợt 5 → 6 → 7 → 8 → 9 → 10 → 11
```

Đợt 0 (AUTH), 1 (USR), 3 (REG) chạy xen vào lúc nào cũng được sau `_SETUP`. Hai câu SQL bắt buộc và lý
do của chúng ở [`apidog-test-plan.md`](../apidog-test-plan.md) §1.5.

**Chạy cả folder bằng Test Scenario của ApiDog**: ca `.OK` chạy tuần tự được vì chúng truyền id cho
nhau qua biến; ca deny (`.401`, `.403R`, `.403A`, `.403J`) **độc lập**, chạy thứ tự nào cũng được.
Nhưng ca `.400` và `.404` của endpoint ghi (`POST`/`PUT`/`DELETE`) **không** đổi dữ liệu nên an toàn,
còn ca `.OK` của endpoint ghi thì có — đừng chạy cả collection một lượt trên database bạn đang cần giữ.

---

## 5. Sửa gì ở đâu

| Việc | Sửa file |
| --- | --- |
| Thêm / đổi endpoint, đổi body, thêm mã lỗi riêng | `../postman/spec/<module>.json` — **dùng chung** với bộ Postman. Rồi chạy **cả hai** build |
| Một ca derive ra sai | `cases/*.json` → `drop: ["403A"]` hoặc `cases: { "403A": { … } }` |
| Một ca chưa test được | `cases/*.json` → `blocked: { why, ref }`, `ref` trỏ mục `A1`…`F` của [`be-open-issues.md`](../be-open-issues.md) |
| Thêm ca mà luật không suy ra được | `cases/*.json` → `add: [ { key, kind, name, status, code, token, input, output, notes } ]` |
| Đổi **luật sinh** ca | `deriveCases()` trong `build.mjs` — một chỗ, áp cho cả 1 394 ca |
| Đổi cách gán token | `PRE_REQUEST` / `POST_RESPONSE` trong `build.mjs` |
| Thêm biến | `ENV_INPUTS` (người tự điền) hoặc `RUNTIME_VARS` (script tự ghi) trong `build.mjs`. Build **ném lỗi** nếu trùng tên |
| Thêm một vai cần xoay vòng token | `TOKEN_PAIRS` trong `build.mjs` |
| Đổi văn bản tài liệu | `doc-intro.md` · `doc-outro.md` |
| Chia lại việc cho thành viên, đổi notes riêng của một người | `members.mjs` — chuyển theo **đơn vị module**, đừng cắt đôi một module |

Trước khi commit:

```powershell
node docs/plans/apidog/build.mjs
```

```powershell
node docs/plans/apidog/validate.mjs
```

```powershell
node docs/plans/postman/build.mjs
```

Lệnh thứ ba chỉ cần khi bạn sửa `../postman/spec/` — và lúc đó thì **bắt buộc**, vì hai bộ phải cùng
phản ánh một spec.
