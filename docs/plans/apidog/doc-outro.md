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

## 5. Ca chưa test được — {{BLOCKED_COUNT}} ca

Những ca này **được giữ trong collection** chứ không xoá: chúng là tài liệu về chỗ hệ thống còn hở, và
ngày điều kiện được tháo thì chỉ cần bấm Send. ApiDog sẽ báo chúng FAIL — **đó là đúng**, đừng sửa
assertion cho khớp hành vi hiện tại.

| Ca | Endpoint | Vì sao chưa test được | Căn cứ |
| --- | --- | --- | --- |
{{BLOCKED_TABLE}}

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
| Đổi **luật sinh** ca (thêm một loại ca cho mọi endpoint) | `deriveCases()` trong `build.mjs` — một chỗ, áp cho cả {{GRAND_TOTAL}} ca |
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
