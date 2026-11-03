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
| **Bất kỳ module hay function nào** | `docs/triassess-srs-v1.0.md` §3.2 — tìm đúng `FR-xxx-nn`, đọc **cả cột Tiêu chí chấp nhận**. File rất dài: **không đọc cả file** — grep mã FR hoặc tiêu đề § rồi chỉ đọc đúng đoạn đó |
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
| `docs/frontend-flows.md` | **Flow của hệ thống nhìn từ FE**: 3 luật nền, 5 khu điều hướng, vòng đời một mốc, ba khoá, hành trình từng vai, bảng 44 màn hình (route · quyền · trạng thái API/màn), thứ tự dựng màn. Dẫn xuất từ SRS §3.1 và §4 — **SRS thắng khi lệch** | Trước khi dựng một màn hình |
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

## 2–4. Backend — kiến trúc, xử lý lỗi, lệnh và bẫy

Đã chuyển sang **`backend/CLAUDE.md`** (Claude nạp file đó khi làm việc trong `backend/`): Clean Architecture,
CQRS, comment bắt buộc, tách DTO/Entity, transaction/ACID, envelope, RFC 9457 và mã lỗi, lệnh `dotnet`/EF, hai bộ
test và 14 bẫy đã gặp. **Làm backend thì đọc file đó trước khi code** — nó là điều kiện merge như file này.

---

## 5. Checklist trước khi mở PR

| # | Việc |
| --- | --- |
| 1 | Đã đọc đúng `FR-xxx-nn` trong SRS §3.2 và endpoint tương ứng trong API doc? |
| 2 | Mọi Command, Query và Handler có `<summary>` nêu **mã FR** và việc nó làm? |
| 3 | Mọi endpoint có `[Authorize]` đúng role **và** gọi assignment guard? (`NFR-05`) |
| 4 | Endpoint trả dữ liệu Industry có kiểm `JudgmentLockedAt`? (`BR-31`) |
| 5 | Có test cho **cả case allow và case deny**, cho từng role? (`NFR-05`) |
| 6 | Mỗi nguyên nhân lỗi có **mã riêng**, không gộp vào một mã chung? (`backend/CLAUDE.md` §3.2) |
| 7 | Không trả entity ra response, không nhận entity làm input? (`backend/CLAUDE.md` §2.3) |
| 7b | Controller kế thừa `ApiControllerBase` và trả qua `Payload` / `PagedPayload` / `CreatedPayload` / `AcceptedPayload`, KHÔNG `return Ok(dto)`? `ProducesResponseType` khai `ApiResponse<T>`? (`backend/CLAUDE.md` §2.6) |
| 8 | Không hard-code ngưỡng, giờ, trọng số? (`NFR-21`) |
| 9 | `dotnet build` không warning, `dotnet test` xanh |
| 10 | `git status` không có file bí mật nào; `appsettings.json` không chứa giá trị của máy mình |
| 11 | Nếu thêm cột hay bảng: đã tạo migration, đã cập nhật `docs/triassess-database-design-v3.8.md` (bảng cột, §1 cột **Hiện thực** thành ✅, §15 nếu lệch), và ghi delta vào SRS §3.2.14 nếu thay đổi do function kéo theo |
| 12 | Nếu thêm hay đổi endpoint: đã cập nhật `docs/api/<module>.md` **từ code**, tăng phiên bản đúng quy tắc (`docs/api/README.md` §2), thêm dòng *Lịch sử phiên bản* và sửa bảng *Mục lục module*? Module đầu tiên viết theo `docs/api/_template.md` |
| 13 | Thao tác *kiểm rồi ghi* hoặc ghi nhiều bảng: đã có ràng buộc DB / concurrency token / transaction đủ chặt? Chỗ nào đánh đổi ACID đã ghi `// ACID tradeoff:` kèm lý do? (`backend/CLAUDE.md` §2.5) |

---

## 6. Trạng thái hiện tại

| Module | Function | Trạng thái |
| --- | --- | --- |
| **AUTH** | 6 | ✅ **Xong** — 9 endpoint, migration `InitialAuthSchema`, `RefreshTokenRevokedAtConcurrencyToken`, `UserLoginCountersConcurrencyTokens`. Đã rà lại theo SRS 1.1 và API doc 1.3 ngày 2026-10-21: bộ đếm đăng nhập sai nay đúng cả khi gửi song song (`NFR-06`) |
| **USR** | 6 | ✅ **5/6 xong** — `FR-USR-01`, `03`, `04`, `05`, `06`: 22 endpoint (`docs/api/usr.md`), migration `PrivacyNoticeVersions`, `UsrPermissionReport` (bảng `GeneratedReports` của TRI, migrate sớm). `FR-USR-02` lùi tới module AI (SRS 1.2 §3.2.2) |
| **ACD** | 9 | ✅ **Xong** — `FR-ACD-01`…`09`: 27 endpoint (`docs/api/acd.md`), migration `AcdAcademicSetup` (13 bảng). Dựng `IAssignmentGuard` — **lớp 2 của `NFR-05`** — và điền `assignments` thật cho `/auth/me`, `GET /users/{id}`, `deactivate` |
| **REG** | 10 | ✅ **Xong** — `FR-REG-01`…`10`: 20 endpoint (`docs/api/reg.md`), migration `RegScopeAndTraceability` (6 bảng). Bổ sung `IAssignmentGuard.EnsureTeamSupervisorAsync` — lớp 2 cho mọi thao tác của GVHD |
| **FWK** | 7 | ✅ **Xong** — `FR-FWK-01`…`07`: 17 endpoint (`docs/api/fwk.md`), migration `FwkClaimCatalog` (4 bảng). `FR-FWK-06` là **seeder**, không có endpoint: nạp 3 khung của Fall 2026 ở trạng thái `Draft` |
| **SCH** | 13 | ✅ **Xong** — `FR-SCH-01`…`13`: 27 endpoint (`docs/api/sch.md`), migration `SchSchedulingSchema` (11 bảng, gồm `Submissions` của EVD vì `LockAt` là tiêu chí của `FR-SCH-06`). Điền `councilMemberships` thật cho `IAssignmentGuard` và thêm `EnsureCouncilMemberOfSessionAsync` — lớp 2 của `NFR-05` cho mọi endpoint của OBS và TRI |
| **EVD** | 8 | ✅ **7/8 xong** — `FR-EVD-01`…`04`, `06`…`08`: 11 endpoint (`docs/api/evd.md`), migration `EvdEvidenceSchema` (2 bảng). `FR-EVD-05` là **job nền** mỗi 5 phút, không có endpoint — đã hiện thực đầy đủ (idempotent, tự bù, lỗi GitHub không chặn). Mở được `USE_CASES_LOCKED` của REG và dựng `IArtifactStore` + `IGitHubRepositoryClient` |
| *Test* | — | **1031 test xanh** (786 unit + 245 integration, 2026-11-03). Kịch bản E2E 60 bước trên SQL Server thật đã chạy cho AUTH + USR (2026-10-21); **ACD, REG, FWK, SCH và EVD chưa chạy E2E trên SQL Server thật** |
| 5 module còn lại | 39 | Chưa — `docs/api/<module>.md` để trống; endpoint dự kiến ở `docs/api/planned-endpoints.md`. **Viết file module theo `_template.md`, từ code, cùng PR hiện thực** |

**FR chưa làm của các module đã bắt đầu** — đừng coi module là "xong hẳn" khi còn các dòng này:

| FR / phần | Trạng thái | Làm khi | Căn cứ |
| --- | --- | --- | --- |
| `RegistrationFormChanges.ReasonActionItemId` chưa có FK và chưa kiểm mục đó có thật | Nhận và lưu, không kiểm | Cùng module TRI, khi có bảng `ActionItems` | `docs/api/reg.md` · DB doc §15 |
| Chốt danh sách demo workflow tự động | Chỉ GVHD chốt bằng tay | `FR-TRI-06` gọi chính `FreezeDemoWorkflowsCommand` sau khi công bố quyết định Review 2 | SRS `FR-REG-09` |
| Huỷ lượt review khi quyết định đã `Approved`/`Published` | **Không chặn** — `CancelReviewSessionCommand` chỉ kiểm trạng thái lượt | Cùng `FR-TRI-06`, khi có bảng `MilestoneDecisions` — thêm MỘT phép kiểm, mã lỗi không đổi | SRS `FR-SCH-12` · `docs/api/sch.md` |
| Thông báo lịch review là **email ghi ra log** | `LoggingEmailSender` ghi nội dung vào log thay vì gửi thật | Cùng `FR-RPT-04` (thông báo trong ứng dụng) và khi có cấu hình SMTP — `ScheduleNotifier` đã là chỗ duy nhất biết danh sách người nhận | SRS `FR-SCH-10`, `FR-SCH-13` |
| Thay thành viên hội đồng khi lượt đang `InProgress` | **Chặn** — `COUNCIL_NOT_REPLACEABLE` | Khi GVHD chốt SRS §5.3 #10 | SRS `FR-SCH-13` · `docs/api/sch.md` |
| Xác minh quyền repository bằng **GitHub App** | Dùng một personal access token tĩnh (`GitHub:AccessToken`); repository riêng tư chỉ đọc được nếu token có quyền | Khi GVHD chốt SRS §5.3 #29 — chỉ phần xác thực của `GitHubRepositoryClient` đổi, hợp đồng `IGitHubRepositoryClient` giữ nguyên | SRS `FR-EVD-07` · `docs/api/evd.md` |
| Niêm phong **chưa kích hoạt** snapshot Analytics và hồ sơ minh chứng | `SubmissionSealer` chỉ chuyển trạng thái và chụp `CommitSha` | Cùng `FR-ANL-02` và `FR-OBS-08` — thêm một lần đẩy vào hàng đợi nền sau khi đã commit | SRS `FR-EVD-05` |
| Phân biệt sâu `.docx` / `.pptx` / `.xlsx` / `.zip` | Bốn định dạng dùng cùng chữ ký `PK` nên không tách được | Khi cần chặt hơn — phải mở gói và đọc `[Content_Types].xml`. Mục tiêu của NFR-07 là chặn file thực thi đổi tên, không phải phân loại ba biến thể của một container | NFR-07 |
| `FR-USR-02` Quản lý cấu hình hệ thống (`Should`) | **Chưa làm** — chỉ có khoá `ai.enabled` do seeder tạo, chưa có endpoint | Cùng module AI, khi biết đủ khoá (`ai.model`, `ai.round_token_budget`) | SRS 1.2 §3.2.2 · `docs/api/planned-endpoints.md` |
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
không bao giờ lệch. **Cả ba nguồn phân công nay đã có dữ liệu thật** — `CouncilMembers` đến cùng module SCH,
và guard có thêm `GetCouncilRoleForSessionAsync` / `EnsureCouncilMemberOfSessionAsync` cho mọi endpoint
`+council(session)` của OBS và TRI. Hai hàm đó trả về **vai**, không phải `bool`: `FR-OBS-10`, `FR-OBS-11` và
`FR-TRI-13` đều hỏi *ở vai nào*, và một hàm trả `bool` sẽ buộc từng chỗ truy vấn lại `CouncilMembers`.
**Đừng viết guard thứ hai.**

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

**Khi deploy sau reverse proxy khác máy**: khai IP proxy ở `ForwardedHeaders:KnownProxies` (`Program.cs` khi đó
bật `UseForwardedHeaders`). Nếu không, hạn mức theo IP của `/auth/login` và `/auth/password/forgot` thấy mọi người dùng chung IP của proxy.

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

**Một bảng của module khác vẫn còn migrate sớm mà chưa có endpoint**, đánh dấu 🟡 ở DB doc §1:
`OgaScores` (OBS). Khi làm module đó, **đừng tạo lại bảng**: thêm cột và endpoint lên bảng đã có.
Tương tự, `GeneratedReports` (TRI) đã migrate cùng `FR-USR-06`: `FR-OBS-08`, `FR-TRI-09`, `FR-TRI-13`, `FR-RPT-02`, `05` **dùng lại** bảng đó, kho `IGeneratedReportStore` và mẫu job của `PermissionReportExportProcessor` — chỉ thêm loại báo cáo.
`OgaComponents` thuộc chính `FR-ACD-07` nên đã xong hẳn; `AssessmentFrameworks` (FWK),
`ArtifactTypes` và `Submissions` (EVD) nay đều đã có chủ sở hữu hiện thực nên không còn 🟡.
