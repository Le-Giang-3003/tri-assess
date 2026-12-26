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
| **Bất kỳ module hay function nào** | `docs/srs/1x-fr-<module>.md` hoặc `2x-fr-<module>.md` — tìm đúng `FR-xxx-nn`, đọc **cả cột Acceptance criteria**. Bảng "việc đang làm → nạp file nào" ở `docs/srs/00-index.md`; **đừng nạp cả SRS** |
| **Bất kỳ endpoint nào** | `docs/api/README.md` (quy ước chung) rồi `docs/api/<module>.md` của module đó. Module chưa hiện thực: endpoint dự kiến ở `docs/api/planned-endpoints.md` |
| Màn hình, phân quyền màn hình | `docs/srs/04-screens.md` (SRS §3.1.1–3.1.3) — screen flow, mô tả `SCR-*`, **bảng Screen Authorization** và 4 điều kiện truy cập A–D |
| Phân quyền endpoint | `docs/srs/02-actors.md` (SRS §2.1) + `docs/api/README.md` §1.6 — **phân quyền hai lớp**, ba mã 403 khác nhau |
| Quy tắc nghiệp vụ | `docs/srs/31-business-rules.md` (SRS §5.1) — 42 BR. Bảng BR của Report 3 **không còn cột Tầng**; muốn biết quy tắc sống ở Domain / Application / Infrastructure thì tra `docs/archive/triassess-srs-v1.0.md` §2.3. Quy tắc *(app)* cần unit test: **47 dòng** ở `docs/reports/old/Report4_Software_Design_Document.md` §2.4 (v1.1 không mang danh sách này) |
| Trạng thái của một entity | `docs/srs/06-erd-conceptual.md` (SRS §3.1.5) — **mọi chuyển trạng thái phải có một FR làm chủ** (bảng cột ↔ FR: `docs/reports/old/Report4_Software_Design_Document.md` §2.4) |
| Bảng, cột, kiểu dữ liệu, khoá nghiệp vụ, index | `docs/reports/Report4_Software_Design_Document_v1.1.docx` §2 — **71 bảng**: §2.1 ERD, §2.2 quy ước, §2.3 mô tả từng bảng (khoá chính, khoá ngoại), §2.4 từng cột (kiểu dữ liệu, null, khoá, giá trị cho phép). Bảng đã hiện thực thì **migration là nguồn đúng** |
| Ngưỡng hiệu năng, bảo mật, AI | `docs/srs/30-nfr.md` (SRS §4) — 28 NFR, mỗi NFR có **một con số** và **một cách kiểm chứng** |
| Mô hình đánh giá, 5 mốc, claim | `docs/srs/35-assessment-model.md` (SRS §5.5.1–5.5.4, 5.5.6) + `docs/srs/36-claim-catalogue.md` (SRS §5.5.5) |
| Ràng buộc xếp lịch, giả định, việc chờ GVHD | `docs/srs/34-constraints-assumptions.md` (SRS §5.4) — C-1…C-9, A-1…A-9, **H1–H9** và **11 open issue** |
| Function này thuộc iteration nào | `docs/archive/triassess-srs-v1.0.md` §5.1.5 (function → TP3/TP4/TP5) — Report 3 **không mang bảng này**, nên đây là nơi duy nhất còn có |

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
điền; field nào đã có giá trị là mặc định dùng được luôn. Thực tế bạn chỉ phải điền **năm** giá trị:
`Jwt:SigningKey`, `Google:ClientId`, `Google:ClientSecret`, `Seed:FirstAdminEmail`, và
`ConnectionStrings:Default` nếu không dùng LocalDB. Section nào bị **comment lại** trong file mẫu là
section *không cần khai* — bỏ comment chỉ khi muốn ghi đè mặc định.

**`Seed:FirstAdminEmail` chỉ được đọc MỘT LẦN — lúc database chưa có Admin nào.** Không có tự đăng ký
(`BR-06`) và không còn bộ dữ liệu demo, nên tài khoản này là đường vào DUY NHẤT của hệ thống. Seeder
thoát ngay khi đã tồn tại một dòng `UserRoles` mang role Admin, nên khởi động app lúc field còn là
placeholder `<email-google-cua-ban>@fpt.edu.vn` để lại một Admin **không ai đăng nhập được**, và sửa
field rồi khởi động lại **không** tạo Admin thứ hai. Chữa bằng một trong hai cách: `UPDATE Users SET
Email = '<email thật>' WHERE Id = 1`, hoặc xoá database rồi để app dựng lại từ migration. Để
`Seed:FirstAdminPassword` trống thì Admin đăng nhập bằng Google — khi đó email phải là email Google
thật của bạn.

**`Seed:UpgradePrivacyNotice` (mặc định `false`) là cơ chế xác nhận riêng cho thông báo xử lý dữ liệu.** Database mới nhận thẳng bản chính thức. Database cũ còn giữ BẢN NHÁP do seeder ghi trước đây **không tự được nâng**: đăng phiên bản mới là buộc mọi người dùng xác nhận lại (BR-38), nên người chạy phải tự đặt `true` sau khi cân nhắc. Phiên bản do Admin tự đăng không bao giờ bị đụng.

**`Frontend:BaseUrl` là nguồn DUY NHẤT của URL frontend.** Ba thứ dẫn xuất từ nó, **đừng khai lại**:
origin của CORS (`Cors:AllowedOrigins`), allow-list callback của Google (`Google:AllowedRedirectUris`),
và link trong email đặt lại mật khẩu. Trước đây ba thứ này khai riêng ở ba section nên deploy phải sửa
ba chỗ — quên một chỗ là một lỗi **im lặng**: CORS đúng, OAuth đúng, nhưng email gửi link `localhost`
cho sinh viên. Hai section kia vẫn ghi đè được vì chúng là **danh sách** (frontend chạy cả http và
https, hoặc thêm một origin cho staging); khai thì nó thay thế hoàn toàn giá trị dẫn xuất. Không khai
`Frontend:BaseUrl` thì CORS **đóng** và luồng Google bị từ chối — có chủ ý, để không đoán sai origin.

**Nếu bạn làm frontend thì thêm hai bước nữa:**

```bash
cd frontend
cp .env.example .env.local
# rồi mở .env.local và điền các giá trị có dấu <...>
npm ci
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
| `docs/README.md` | **Bản đồ của `docs/`** — 15 thư mục, mỗi thư mục làm gì, thứ tự ưu tiên khi tài liệu nói khác nhau | Khi không biết một tài liệu nằm ở đâu |
| `docs/ops/deployment.md` | **Runbook deploy** — production (`main` → `api.triassess.id.vn`, db `triassess-prod`) và staging (`develop` → `api-staging.triassess.id.vn`, db `triassess-staging`). Bảng biến môi trường của MonsterASP, 3 workflow ở `.github/workflows/`, Vercel một project hai nhánh, checklist lần đầu, bảng triệu chứng → cách sửa. **Cấu hình môi trường KHÔNG nằm trong git** — `appsettings.Staging/Production.json` bị `.gitignore` chặn có chủ ý | Khi deploy, hoặc khi staging / production hỏng |
| `docs/register/FA26SE121_TRIASSESS_Capstone-Project-Register_v1.2_EN.docx` | Phiếu đăng ký v1.2 — **căn cứ cao nhất về phạm vi**. §3.2 b chốt baseline là **98 FR trong 12 module đặc tả ở Report 3**, và đưa Committee 1.2 + Committee 2 **vào** scope | Khi tranh luận cái gì in/out of scope |
| `docs/reports/old/Report3_Software_Requirement_Specification.md` | **SRS bản 29/10/2026 — nguồn của `docs/srs/` và của mọi số `SRS §…` trong file này**: 98 function, 28 NFR, 44 màn hình, Screen Authorization, 29 use case, Conceptual ERD, mô hình 5 mốc. 222 KB: **đọc qua `docs/srs/`** thay vì mở cả file | Trước mọi việc |
| `docs/reports/Report3_Software_Requirement_Specification_v1.1.docx` | **SRS bản nộp hiện hành** (v1.1, 23/12/2026), viết lại từ code và xếp theo **màn hình của từng vai**. Không còn cột *Acceptance criteria*, mã `SCR-*`, §5.5 và §5.6 — nên khi code vẫn đọc `docs/srs/` | Khi đối chiếu với bản nộp |
| `docs/srs/` — `00-index.md` + 26 file trích | SRS tách theo mục để nạp đúng phần cần (file lớn nhất 13 KB). `00-index.md` có bảng *việc đang làm → nạp file nào*. Trích từ Report 3 bản 29/10/2026; thành phần hội đồng đã cập nhật 2026-12-24. **Nhóm chưa chốt** bản nào thắng khi hai bản lệch — đã biết `BR-06`, `BR-18`, `BR-41`; gặp thì hỏi, đừng tự chọn | Mỗi lần bắt đầu một việc |
| `docs/vi/` — 26 digest `<base>.vi.md` | **Bản tóm tắt tiếng Việt của từng file `docs/srs/`**, mỗi digest đúng một nguồn cùng base name. **Để hiểu nhanh, KHÔNG dùng làm căn cứ** — nguồn tiếng Anh thắng khi lệch. Mỗi digest ghi `sha256` của nguồn; `./check-sync.sh` báo đỏ khi nguồn đổi mà digest chưa viết lại | Khi cần nắm nhanh một phần SRS bằng tiếng Việt |
| `docs/api/` — `README.md` + một file mỗi module | Hợp đồng API cho frontend. **`README.md` §1.3 envelope thành công `{success, data, meta}`** — đọc trước khi viết controller đầu tiên; §2 quy tắc tăng phiên bản. **cả 12 module đã có file đầy đủ input/output**; `planned-endpoints.md` nay chỉ còn kênh realtime của `FR-OBS-11`. **`endpoint-notes.md` + `endpoint-notes/` là bản SINH RA** (`node docs/api/build-endpoint-notes.mjs`): ghi chú của mọi action trích từ XML doc comment — tra nó thay vì Swagger, vì từ 2026-12-02 `SwaggerNotesFilter` đã gỡ ghi chú khỏi OpenAPI (bật lại bằng `Swagger:ShowOperationNotes`). **Hai tầng**: `endpoint-notes.md` chỉ là mục lục (12 module · 40 controller class tra theo tên · bảng *Chỗ chưa chuẩn* của cả hệ thống), ghi chú thật ở `endpoint-notes/<module>.md` — mở file module của mình chứ đừng mở mục lục | Trước khi viết controller |
| `docs/reports/Report4_Software_Design_Document_v1.1.docx` | **SDD** v1.1 — §1 system design, **§2 database design** (71 bảng, ERD, mô tả từng bảng, kiểu dữ liệu từng cột), §3 detailed design. Bảng cột trạng thái ↔ FR và checklist **47** quy tắc *(app)* chỉ còn ở bản trước: `docs/reports/old/Report4_Software_Design_Document.md` §2.4 | Trước khi thêm entity, EF configuration hay migration |
| `docs/register/FA26SE121_TRIASSESS_Functional-Requirements_full_VI_v2.0.md` | Annex của phiếu: **98 FR · 12 module**, xuất từ Report 3 §3. Thay `v1.1` (92 FR, xuất từ `triassess-functional-requirements` v2.4, coi Committee 1.2 và 2 là out of scope) | Không cần khi code |
| `docs/design/module-deep-dive.md` | **Giải thích sâu 8 module** ACD · REG · FWK · EVD · OBS · ANL · AI · TRI theo WHAT/WHY/WHO/WHEN/WHERE/HOW: 9 khái niệm nền (ba trụ, ba khoá, `Scope` vs `ConsequenceScope`, mức trần), entity + properties từng bảng, workflow xuyên module, bảng 20 bẫy, 12 câu tự kiểm. **Để HIỂU, KHÔNG dùng làm căn cứ** — SRS thắng khi lệch | Khi onboarding một module mới, hoặc khi cần giải thích nghiệp vụ cho người khác |
| `docs/design/frontend-flows.md` | **Flow của hệ thống nhìn từ FE**: 3 luật nền, 5 khu điều hướng, vòng đời một mốc, ba khoá, hành trình từng vai, bảng 44 màn hình (route · quyền · trạng thái API/màn), thứ tự dựng màn. Dẫn xuất từ SRS §3.1 và §5.5 — **SRS thắng khi lệch** | Trước khi dựng một màn hình |
| `docs/reviews/review-1/RV1_Notes.txt`, `docs/reviews/review-2/` | Biên bản từng mốc — lý do của mọi thay đổi `[v1.1]`, action item và bản đã nộp của Review 2 | Khi cần biết *vì sao* một yêu cầu tồn tại |
| `/PRODUCT.md`, `/DESIGN.md` | Hai file ở **gốc repo**, không nằm trong `docs/`. `PRODUCT.md` — người dùng, mục đích, bối cảnh vận hành, ràng buộc UI. `DESIGN.md` — **design system v2 đang chạy**: `frontend/src/styles/globals.css` hiện thực đúng bộ token ở §4 | Trước khi dựng hoặc sửa UI |
| `/frontend/README.md`, `/backend/CLAUDE.md` | Hợp đồng kỹ thuật của từng bên — cấu trúc thư mục, tầng data, ba mã 403, checklist PR | Khi code bên đó |

**API doc đã tách theo module** (2026-10-25) — `docs/triassess-api-v1.0.md` không còn. Comment trong code còn
ghi `api doc §x` theo bản một-file cũ (ví dụ `api doc §4.2` = `docs/api/acd.md`); tra bảng ở `docs/api/README.md` §3.
Viết comment mới thì ghi tên file, ví dụ `docs/api/acd.md`.

**`docs/archive/` — không dùng làm căn cứ.** Đó là tài liệu dựng trên phiếu đăng ký cũ, nhiều chỗ đã sai (ví dụ: bản cũ
nói hệ thống dừng ở Hội đồng 1.1 và **không có điểm số**; phiếu v1.2 thêm Council 1.2 có ma trận điểm; bản cũ
giao khung đánh giá cho Admin, phiếu v1.2 giao cho Program Manager), cộng với các bản đã bị thay thế
(Report 2 v1.3, FR v1.1, phiếu đăng ký v1.1). Nội dung của business rules, actors, use cases đã được gộp vào
SRS. **Ngoại lệ** — chưa có bản mới nên vẫn phải đọc, và **SRS thắng khi lệch**:

| File trong `docs/archive/` | Chỉ đọc phần | Khi nào |
| --- | --- | --- |
| `triassess-committee-1-1.md`, `triassess-review-1-2.md` | Ngưỡng, dung sai, bảng dẫn xuất, rule key của 11 + 13 + 25 nhận định (`docs/srs/36-claim-catalogue.md` chỉ có danh mục) | Khi làm FWK seed, OBS, TRI |
| `triassess-use-cases-v2.2.md` | 8 use case specification `UC-01`…`UC-08` (luồng chính, luồng ngoại lệ) | Khi làm một luồng hoàn chỉnh |
| `triassess-srs-v1.0.md` | **Chỉ hai thứ Report 3 không mang theo**: cột **Tầng** của 42 BR (§2.3) và bảng function → iteration TP3/TP4/TP5 (§5.1.5) | Khi cần đúng hai thứ đó |
| `triassess-database-design-v3.8.md` | Các số `DB doc §x` mà file này còn trỏ tới, và §15 — chỗ lệch giữa tài liệu và migration tính tới 2026-11-03. Kiểu dữ liệu từng cột nay ở Report 4 v1.1 §2.4. **Đã đóng băng**: thêm cột thì cập nhật Report 4 v1.1, không sửa file này | Khi gặp một số `DB doc §x` |
| `triassess-database-design-v3.4.md`, `triassess-database-design.md`, `triassess-erd-v2*.md` | Không đọc — đã bị thay | — |

**Khi tài liệu nói khác nhau**, thứ tự ưu tiên: Syllabus SEP490 → phiếu đăng ký v1.2 → Hướng dẫn v1.3 của
GVHD → Report 3 (SRS) → `docs/api/` → Report 4 §2 (database design) → `docs/design/` → `docs/archive/`
(không dùng làm căn cứ). **`docs/README.md` phải ghi đúng dãy này** — sửa một chỗ thì sửa cả hai.

Hai chỗ hay bị tưởng là xung đột, nhưng chúng không chồng phạm vi nên không phải:

- **`docs/api/` thắng về hợp đồng HTTP** — tên field, mã lỗi, HTTP status. Nó được cập nhật *từ code* trong
  cùng PR (checklist §5 #12), nên luôn gần code hơn một báo cáo nộp theo mốc.
- **Report 4 §2 thắng về thiết kế dữ liệu** — bảng, cột, khoá nghiệp vụ, index, cột trạng thái ↔ FR.
- **Bảng đã migrate thì migration thắng cả hai.** Report 4 §2 là nơi *ghi lại* schema, không phải nơi quyết
  định nó; chỗ đã biết lệch nằm ở `docs/archive/triassess-database-design-v3.8.md` §15.

### 1.1 Số § của SRS đã đổi — bảng ánh xạ

Report 3 đánh số khác `triassess-srs-v1.0.md`. **Mọi `SRS §…` và `Report 3 §…` trong file này
theo số của Report 3 bản 29/10/2026** (= `docs/srs/`), không phải v1.1 — bản đó đánh số lại §3 và §5.4. Khi
đọc một tài liệu trong `docs/archive/`, một comment trong code hay một biên bản cũ còn ghi số cũ, tra bảng này:

| Nội dung | SRS v1.0 (archive) | **Report 3** (29/10/2026) | File ở `docs/srs/` |
| --- | --- | --- | --- |
| Actor và phân công | §2.1 | §2.1 | `02-actors.md` |
| Use case | §2.2 | §2.2 | `03-use-cases.md` |
| **Business rule (42 BR)** | §2.3 | **§5.1** | `31-business-rules.md` |
| Giả định, phụ thuộc, ràng buộc công nghệ | §2.4, §2.5 | **§5.4** | `34-constraints-assumptions.md` |
| Màn hình, Screen Authorization | §3.1.1–3.1.3 | §3.1.1–3.1.3 | `04-screens.md` |
| Chức năng chạy nền | §3.1.4 | §3.1.4 | `05-non-screen-functions.md` |
| Conceptual ERD, trạng thái entity | §3.1.5 | §3.1.5 | `06-erd-conceptual.md` |
| **Yêu cầu chức năng (98 FR)** | §3.2 | **§3** | `1x-`, `2x-fr-<module>.md` |
| Delta schema | §3.2.14 | **không còn** — đã gộp vào Report 4 §2 | — |
| **NFR (28)** | §3.3 | **§4** | `30-nfr.md` |
| **Mô hình đánh giá, 5 mốc, ba khoá, TRI-2** | §4.1–4.6 | **§5.5** | `35-assessment-model.md` |
| **Danh mục nhận định, ma trận điểm** | §4.3 | **§5.5.5** | `36-claim-catalogue.md` |
| **Truy vết use case → FR** | §5.1 | **§5.6** | `37-traceability.md` |
| Quy ước chung (xoá, timezone, audit, upload) | — | §5.2 | `32-common-requirements.md` |
| Thông báo `MSG-*` | — | §5.3 | `33-messages.md` |
| **Việc chờ GVHD** | §5.3 — **29 mục** | **§5.4 — 11 mục** | `34-constraints-assumptions.md` |
| Function → iteration TP3/TP4/TP5 | §5.1.5 | **không còn** | — |
| Mapping ISO/IEC/IEEE 29148:2018 | §5.2 | **không còn** | — |

> **Hai số trùng nhau nhưng nghĩa khác hẳn** — chỗ dễ đọc sai nhất:
> `§5.1` cũ là **truy vết**, mới là **business rule**; `§5.3` cũ là **việc chờ GVHD**, mới là **thông báo
> `MSG-*`**. Thấy `SRS §5.3 #10` ở đâu thì đó là số **cũ**: danh sách việc chờ GVHD nay là §5.4.

**Việc chờ GVHD: 29 mục cũ → 11 mục mới.** Report 3 gộp và bỏ bớt, nên số `#nn` **không** giữ nguyên:

| Cũ (`archive` §5.3) | Mới (§5.4) | Việc |
| --- | --- | --- |
| #1 | **#1** | Thành phần hội đồng và `ReviewerPolicy` của Council 1.2 và Council 2 |
| #2 | **#2** | Mức trần của A1 và A2 — syllabus `RetakeDefense2` vs hướng dẫn 1.1 `Redo` |
| #3 | **#3** | `ScoreComponents` và ngưỡng đạt của `SE-DEFENSE-1.2` |
| #4 + #5 | **#4** | Ngưỡng quy đổi TC2 và metric Industry, dung sai B1/B2/C4, `CheckKey` của C1a và C3 |
| #6 | **#5** | Duyệt bộ 11 + 13 nhận định Review, ngưỡng `R2-05`, nhận định đề xuất `R1-12` |
| #22 | **#6** | Tag tài liệu bắt buộc của từng mốc |
| #23 | **#7** | Council 2 chưa tự nhất quán — hai mốc nguồn, claim vs thành phần điểm, kết quả khi trượt |
| #27 | **#8** | RQ2 cần đánh giá của **từng** thành viên hội đồng (Krippendorff α) |
| #24 | **#9** | Hạn nhập điểm OGA của Report 7 |
| #11 | **#10** | Ai xác nhận mục cần xử lý khi phản biện không còn |
| #12 + #28 + #29 | **#11** | Ẩn danh id bộ dữ liệu nghiên cứu · thời hạn lưu dữ liệu · xác minh GitHub username |
| #7 | **đã chốt** | Ai gia hạn `Terms.BaselineDeadline` → Program Manager |
| #8, #9, #10 | **không còn** | `ReviewerPolicy = AllNew` áp lên vai nào · điểm danh có bắt buộc để đóng lượt Review 1/2 · thay thành viên hội đồng khi lượt đang `InProgress` |
| #13–#21, #25, #26 | **không còn** | Lỗi hành chính của phiếu đăng ký **v1.1** — phiếu v1.2 đã thay |

Ba mục `#8`, `#9`, `#10` cũ **không** có nghĩa là đã chốt: Report 3 chỉ không liệt kê chúng nữa. Code hiện
đang theo một lựa chọn cụ thể cho cả ba (xem bảng *FR chưa làm* ở §6); muốn đổi thì vẫn phải hỏi GVHD.

**"DB doc §x" ở các bảng dưới đây** = `docs/archive/triassess-database-design-v3.8.md` §x — file đã đóng băng,
chỉ còn dùng để tra. Tài liệu DB đang sống là
`docs/reports/Report4_Software_Design_Document_v1.1.docx` §2.

---

## 2–4. Backend — kiến trúc, xử lý lỗi, lệnh và bẫy

Đã chuyển sang **`backend/CLAUDE.md`** (Claude nạp file đó khi làm việc trong `backend/`): Clean Architecture,
CQRS, comment bắt buộc, tách DTO/Entity, transaction/ACID, envelope, RFC 9457 và mã lỗi, lệnh `dotnet`/EF, hai bộ
test và 14 bẫy đã gặp. **Làm backend thì đọc file đó trước khi code** — nó là điều kiện merge như file này.

---

## 5. Checklist trước khi mở PR

| # | Việc |
| --- | --- |
| 1 | Đã đọc đúng `FR-xxx-nn` trong `docs/srs/1x-`/`2x-fr-<module>.md` (Report 3 §3) và endpoint tương ứng trong API doc? |
| 2 | Mọi Command, Query và Handler có `<summary>` nêu **mã FR** và việc nó làm? |
| 3 | Mọi endpoint có `[Authorize]` đúng role **và** gọi assignment guard? (`NFR-05`) |
| 4 | Endpoint trả dữ liệu Industry có kiểm `JudgmentLockedAt`? (`BR-31`) |
| 5 | Có test cho **cả case allow và case deny**, cho từng role? (`NFR-05`) |
| 6 | Mỗi nguyên nhân lỗi có **mã riêng**, không gộp vào một mã chung? (`backend/CLAUDE.md` §3.2) |
| 7 | Không trả entity ra response, không nhận entity làm input? (`backend/CLAUDE.md` §2.3) |
| 7b | Controller kế thừa `ApiControllerBase` và trả qua `Payload` / `PagedPayload` / `CreatedPayload` / `AcceptedPayload`, KHÔNG `return Ok(dto)`? `ProducesResponseType` khai `ApiResponse<T>`? (`backend/CLAUDE.md` §2.6) |
| 7c | Controller mới đặt tên theo **tài nguyên của route** (không theo tên module), **một controller một file** với tên file = tên class, và `[Route]` khai tường minh tới đoạn tài nguyên? Chia tài nguyên với controller khác thì `<summary>` của cả hai đã nói rõ ranh giới? (`backend/CLAUDE.md` §2.7) |
| 8 | Không hard-code ngưỡng, giờ, trọng số? (`NFR-21`) |
| 9 | `dotnet build` không warning, `dotnet test` xanh |
| 10 | `git status` không có file bí mật nào; `appsettings.json` không chứa giá trị của máy mình |
| 11 | Nếu thêm cột hay bảng: đã tạo migration, đã cập nhật `docs/reports/Report4_Software_Design_Document_v1.1.docx` §2.3 (mô tả bảng) và §2.4 (từng cột) — sửa thẳng trong Word, v1.1 **không có bản `.md`**. Thay đổi do function kéo theo thì ghi vào Report 3 v1.1 ở màn hình của function đó **và** sửa file `docs/srs/` của module — đừng sinh lại `docs/srs/` từ v1.1, bản đó không xếp theo module. **Không** sửa `docs/archive/triassess-database-design-v3.8.md` — nó đã đóng băng |
| 12 | Nếu thêm hay đổi endpoint: đã cập nhật `docs/api/<module>.md` **từ code**, tăng phiên bản đúng quy tắc (`docs/api/README.md` §2), thêm dòng *Lịch sử phiên bản* và sửa bảng *Mục lục module*? Module đầu tiên viết theo `docs/api/_template.md` |
| 13 | Thao tác *kiểm rồi ghi* hoặc ghi nhiều bảng: đã có ràng buộc DB / concurrency token / transaction đủ chặt? Chỗ nào đánh đổi ACID đã ghi `// ACID tradeoff:` kèm lý do? (`backend/CLAUDE.md` §2.5) |
| 14 | Nếu sửa một file `docs/srs/`: đã viết lại digest `docs/vi/<base>.vi.md` tương ứng và chạy `./check-sync.sh --write-hashes`? Script phải **xanh** trước khi mở PR |
| 15 | Nếu một tài liệu tiếng Anh **đổi phiên bản**: đã `git mv` cả nguồn lẫn digest sang `-v<X.Y>` mới, viết lại digest, cập nhật **mọi** tham chiếu theo tên file, và điền lại hash — **trong CÙNG một thay đổi**? Phiên bản ghi bên trong tài liệu là căn cứ: **không tự đặt, không tự tăng**; tài liệu không ghi phiên bản thì **giữ nguyên tên và báo lại** |

---

## 6. Trạng thái hiện tại

| Module | Function | Trạng thái |
| --- | --- | --- |
| **AUTH** | 6 | ✅ **Xong** — 10 endpoint (`docs/api/auth.md`). Đã rà lại theo SRS 1.1 và API doc 1.3 ngày 2026-10-21: bộ đếm đăng nhập sai nay đúng cả khi gửi song song (`NFR-06`) |
| **USR** | 6 | ✅ **Xong** — `FR-USR-01`…`06`: **28 endpoint** (`docs/api/usr.md` 1.4.0 — `POST /users` là ngoại lệ HẸP của `BR-06`, chờ GVHD chốt); bảng `GeneratedReports` của TRI được tạo sớm ở đợt này. `FR-USR-02` lên cùng module AI đúng kế hoạch: `SystemSettingCatalog` là danh mục khoá ĐÓNG — không có đường tạo khoá mới qua API |
| **ACD** | 9 | ✅ **Xong** — `FR-ACD-01`…`09`: 28 endpoint (`docs/api/acd.md`), 13 bảng. Dựng `IAssignmentGuard` — **lớp 2 của `NFR-05`** — và điền `assignments` thật cho `/auth/me`, `GET /users/{id}`, `deactivate`. **2026-11-23**: 7 điều kiện của `FR-ACD-08` thôi `Deferred`, nay đọc dữ liệu thật của SCH/TRI (`docs/api/acd.md` 1.1.0) |
| **REG** | 10 | ✅ **Xong** — `FR-REG-01`…`10`: 21 endpoint (`docs/api/reg.md`), 6 bảng, kèm khoá ngoại tới `ActionItems` (thêm cùng đợt TRI). Bổ sung `IAssignmentGuard.EnsureTeamSupervisorAsync` — lớp 2 cho mọi thao tác của GVHD. **2026-11-23**: `FR-REG-09` mở nhánh **phản biện** sửa workflow đã chốt, qua `IsTeamReviewerAsync` (`docs/api/reg.md` 1.2.0). **2026-12-26**: `FR-REG-01` chỉ còn nạp **file**, trưởng nhóm khai tính năng ở phiên bản sau; bản chưa có tính năng nào không gửi và không chốt baseline được (`docs/api/reg.md` 1.4.0). Report 3 v1.1 **chưa** ghi thay đổi này |
| **FWK** | 7 | ✅ **Xong** — `FR-FWK-01`…`07`: **18 endpoint** (`docs/api/fwk.md` gộp còn 17 mục), 4 bảng. `FR-FWK-06` là **seeder**, không có endpoint: nạp 3 khung của Fall 2026 ở trạng thái `Draft` |
| **SCH** | 13 | ✅ **Xong** — `FR-SCH-01`…`13`: 27 endpoint (`docs/api/sch.md`), 11 bảng — gồm `Submissions` của EVD vì `LockAt` là tiêu chí của `FR-SCH-06`. Điền `councilMemberships` thật cho `IAssignmentGuard` và thêm `EnsureCouncilMemberOfSessionAsync` — lớp 2 của `NFR-05` cho mọi endpoint của OBS và TRI |
| **EVD** | 8 | ✅ **7/8 xong** — `FR-EVD-01`…`04`, `06`…`08`: 11 endpoint (`docs/api/evd.md`), 2 bảng. `FR-EVD-05` là **job nền** mỗi 5 phút, không có endpoint — đã hiện thực đầy đủ (idempotent, tự bù, lỗi GitHub không chặn). Mở được `USE_CASES_LOCKED` của REG và dựng `IArtifactStore` + `IGitHubRepositoryClient` |
| **OBS** | 11 | ✅ **Xong** — `FR-OBS-01`…`11`: **26 endpoint** (`docs/api/obs.md` gộp còn 20 mục), 5 bảng — **không có bảng nào mới**, cả năm đã lên cùng đợt SCH/EVD. Dựng `ObservationAccess` — ba cửa phân quyền của module — và `ManualJudgmentWriter`, đường ghi DUY NHẤT của hai trụ ghi tay. **2026-11-23**: `aiFindings` của hồ sơ minh chứng (`FR-OBS-08`) nay đọc kết quả thật của `FR-AI-03` (`docs/api/obs.md` 1.1.0). `FR-OBS-11` **còn thiếu hai thứ**: kênh realtime, và điều kiện khoá biên bản khi quyết định đã `Approved` (xem bảng dưới) |
| **ANL** | 4 | ✅ **Xong** — `FR-ANL-01`…`04`: 5 endpoint (`docs/api/anl.md`), 6 bảng, seed 6 `MetricDefinitions`. Hai job nền: đồng bộ repository mỗi 6 giờ và chụp snapshot sau niêm phong. `AnalyticsAccess` là chỗ **duy nhất** hiện thực lớp thứ ba của `NFR-05` (`BR-31`) |
| **AI** | 5 | ✅ **Xong** — `FR-AI-01`…`05`: 10 endpoint (`docs/api/ai.md`), 3 bảng của AI trong 11 bảng chung với TRI. `AiAccess` mang một bất đối xứng mà không handler nào được hiện thực lại: GVHD đọc kết quả ngay (`BR-40` đã đóng trụ của họ), hội đồng chỉ thấy `status` tới khi khoá đánh giá (`BR-31`). `AiPromptBuilder.Scrub` là chỗ DUY NHẤT lọc email và mã sinh viên (`NFR-26`). **2026-12-12**: thêm `IDocumentTextExtractor` (hiện thực `Infrastructure/Ai/DocumentTextExtractor.cs`) nên prompt nay mang **nội dung** tài liệu `.docx` · `.pdf` · `.md` chứ không chỉ tên file — bốn kiểm `ai.srs_product_match`, `ai.sdd_code_match`, `ai.test_report_credibility`, `ai.report_language_english` mới có căn cứ từ đợt này. Hai trần `Ai:MaxDocumentChars` và `Ai:MaxTotalDocumentChars` cắt độ dài; `.pptx` · `.xlsx` · `.zip` vẫn trả `Excerpt = null` (`BR-34`). Hợp đồng HTTP **không đổi**. **2026-12-23**: `Ai:Provider` chọn một trong **hai** hiện thực — `Claude` (mặc định, Anthropic Messages API) hoặc `OpenAiCompatible` (`OpenAiCompatibleAiAssessmentClient`, giao thức `chat/completions`, `Ai:BaseUrl` mặc định OpenRouter và đổi được sang Groq · DeepSeek · Ollama…). `AiPromptTexts` và `AiResponseParser` **dùng chung cho cả hai** — hai client chỉ khác cách GỬI, không khác câu hỏi hay cách đọc câu trả lời, nếu không thì hai lần chạy hết so sánh được trong khi `AiAssessmentRun.IsReusableFor` giả định là so sánh được. Lý do lỗi thật của nhà cung cấp nay vào **log** (`AiProviderHttp.ReadErrorBodyAsync`), vẫn không vào response. Hợp đồng HTTP vẫn không đổi. Kiểm chứng minh chứng, phán từng use case và thử lại 429/502/503/504 cũng nằm ở phần dùng chung (`AiResponseParser`, `AiProviderHttp`), sửa một chỗ là đổi cả hai. **Đừng khai `Ai:BaseUrl` trong `appsettings.json`**: giá trị đó đè địa chỉ mặc định của cả hai nhà cung cấp |
| **TRI** | 14 | ✅ **Xong** — `FR-TRI-01`…`14`: 25 action / 22 mục tài liệu (`docs/api/tri.md`), 8 bảng của TRI. Lõi là `TriangulationAlgorithm` (TRI-2) ở Domain — thuần, có test riêng. Hai job nền: tính lại mỗi 5 phút, theo dõi hạn sửa mỗi 15 phút. `DecisionWriteGuard` là cửa DUY NHẤT ép `BR-28`, `BR-32`, `BR-35` |
| *Test* | — | **1680 test xanh** (1329 unit + 351 integration, 2026-12-23 — thêm `AiAssessmentClientSharedBehaviorTests` chạy cùng ca trên cả hai nhà cung cấp AI; trước đó 1595 ngày 2026-12-12 với `OpenAiCompatibleAiAssessmentClientTests` cho client nhà cung cấp thứ hai; trước đó 1563 với `DocumentTextExtractorTests` và `AiPromptDocumentTests` cho phần trích nội dung tài liệu của `FR-AI-02`; trước đó 1518 ngày 2026-12-02 với hai test của `OpenApiDocumentTests` cho `SwaggerNotesFilter`; trước đó 1516 sau khi gộp migration và chữa quả bom hẹn giờ của `SchEndpointTests`: hạn đăng ký slot của fixture là mốc TUYỆT ĐỐI `2026-12-01` nên ba test đỏ đúng ngày đó, nay tính từ `DateTime.UtcNow`). Kịch bản E2E 60 bước trên SQL Server thật đã chạy cho AUTH + USR (2026-10-21); **10 module còn lại (ACD, REG, FWK, SCH, EVD, OBS, ANL, AI, TRI, RPT) chưa chạy E2E trên SQL Server thật** |
| **RPT** | 5 | ✅ **Xong** — `FR-RPT-01`…`05`: **14 action / 13 mục tài liệu** (`docs/api/rpt.md`), 1 bảng (`Notifications`). Hai lần xuất dùng lại `GeneratedReports` + `IGeneratedReportStore` đúng kế hoạch, qua `ReportJobRunner` — vòng đời job dùng chung của cả hai. `NotificationWriter` là đường GHI DUY NHẤT của thông báo, và `ScheduleNotifier` (SCH) + `DecisionNotifier` (TRI) nay gọi nó |

**Lịch sử migration đã được gộp ngày 2026-12-01.** 15 migration cũ (`InitialAuthSchema` →
`RptNotifications`) bị xoá, thay bằng **một** `InitMigration` dựng cả 71 bảng; snapshot mới trùng
**từng byte** với snapshot cuối của bản cũ, nên schema không đổi một cột nào. Vì vậy bảng trên **không
còn ghi tên migration** — muốn biết bảng nào lên cùng đợt nào thì tra `git log` trước commit gộp. Mọi
môi trường đang chạy phải **xoá database rồi dựng lại**: `__EFMigrationsHistory` cũ không khớp
`InitMigration` nên EF coi là migration chưa áp và sẽ `CREATE TABLE` lên bảng đã có.

**Sau `InitMigration`, mỗi thay đổi schema là một migration mới** — danh sách đầy đủ là thư mục
`backend/src/TriAssess.Infrastructure/Persistence/Migrations/`. Cả năm migration dưới đây chỉ cần
`dotnet ef database update`, không phải dựng lại database.

**2026-12-04**: `UseCaseAndObservationProvenanceForeignKeys` nối ba khoá
ngoại xuất xứ mà Report 4 §2.3 đã ghi là có nhưng code chưa khai — `UseCases.AiRunId` và
`ClaimObservations.AiRunId` tới `AiAssessmentRuns`, `ClaimObservations.SnapshotId` tới
`AnalyticsSnapshots`, cả ba `OnDelete(Restrict)`. Nó chỉ thêm 3 index và 3 constraint, **không câu
SQL nào chạm dữ liệu**, nên môi trường đã ở `InitMigration` chỉ cần `dotnet ef database update`
chứ không phải dựng lại. Lệnh đó đỏ với `ALTER TABLE … conflicted with the FOREIGN KEY constraint`
nghĩa là database đang có giá trị mồ côi ở ba cột đó — dọn về `NULL` trước khi áp.

**2026-12-12**: `TeamRepositoryTermScopedUniqueness` thêm `TeamRepositories.TermId` (điền từ kỳ của nhóm) và
đổi khoá duy nhất thành `TermId + Provider + Owner + Name`, nên một repository dùng lại được ở kỳ khác.

**2026-12-15**: `AuditLogsCreatedAtIndex` thêm index `CreatedAt, Id` cho `AuditLogs`, không đổi dữ liệu.

**2026-12-24**: `AuditLogsEntityIdLength` nới `AuditLogs.EntityId` từ `nvarchar(64)` lên `nvarchar(500)`, không đổi dữ liệu.
Khoá của `RepoCommitFiles` chứa đường dẫn file nên bản cũ làm đồng bộ repository trả 500. Bảng mới có khoá dài hơn
500 ký tự thì `AuditLogEntityIdLengthTests` đỏ.

**2026-12-26**: `TermDatesOptional` cho `Terms.StartDate` và `Terms.EndDate` để trống, không đổi dữ liệu. Giao diện không còn nhập
hay hiện hai ngày này: kỳ đồ án kéo tới Hội đồng 2 (khoảng tuần 19) nên không khớp ngày của một học kỳ.

**Cột "endpoint" đếm theo ACTION của controller**, tức một `[HttpGet|Post|Put|Patch|Delete]` là một endpoint — tổng số action và controller hiện tại đọc ở `docs/api/endpoint-notes.md` (bản sinh ra), **đừng chép con số vào file này**, và từ 2026-12-05 là **một class một file** (checklist §7c) nên `Controllers/` gồm mỗi controller một file, cộng `ApiControllerBase.cs`. `docs/api/<module>.md` đếm theo **mục tài liệu**, và nó gộp các action cùng chia một hợp đồng (ví dụ `obs.md` gộp `POST` · `PATCH` · `DELETE` của `demo-issues` thành một mục). Hai cách đếm đều đúng cho việc của mình; **đừng "sửa" cái này cho khớp cái kia**. ⚠️ `docs/plans/postman*` và `docs/plans/apidog*` chỉ phủ **217 action**, chưa có `POST /users`, `PUT /users/{id}`, `POST /users/{id}/password/reset`, `POST /terms/{id}/rounds/delete`, `GET /auth/password-policy`, `GET /ai-runs/{id}/process` và `GET /registration-versions/{id}/file`; bổ sung cần sửa `spec/*.json` bằng tay rồi sinh lại. Đếm lại từ code:

```bash
grep -rcE '^\s*\[Http(Get|Post|Put|Patch|Delete)' backend/src/TriAssess.Api/Controllers/*.cs
```

**Test tay trên Swagger / Postman**: `docs/plans/be-manual-test-plan.md` — thứ tự test **12 đợt** (phủ đủ 12 module), dữ liệu vào/ra của ~300 ca, ma trận allow/deny của `NFR-05`, và bảng *triệu chứng → nguyên nhân → cách sửa* cho từng module. Hai thứ đọc trước khi test ba đợt cuối: `Ai:ApiKey` để trống (mặc định ở dev) làm `POST /submissions/{id}/ai-runs` trả `409 AI_PROVIDER_NOT_CONFIGURED`; và RPT **chỉ đọc**, nên không có quyết định `Published` thì `/me/results` trả mảng rỗng đúng thiết kế (`BR-23`). ⚠️ **Từ 2026-11-30 backend KHÔNG còn `DemoDataSeeder` hay khoá `Seed:DemoData`** — mọi dữ liệu test phải tự tạo qua API; **từ 2026-12-09 có `tools/seed/`** (`node tools/seed/seed.mjs`, chạy trên DB trống, gọi API chứ không ghi DB) dựng sẵn 1 kỳ + 4 nhóm ở 4 điểm khác nhau, xem `tools/seed/README.md`. **Hai** file đã được viết lại cho database trống (2026-12-01): `postman-test-plan.md` (xem dưới) và chính `be-manual-test-plan.md` — phần *Chuẩn bị* (B.0) của nó nay ghi **bốn** thứ còn được seed, **hai vòng lặp chết** kèm câu SQL cắt mỗi vòng (kỳ ⇄ PM ⇄ hồ sơ giảng viên; tài khoản import không có mật khẩu), cách lấy token tự gán, và bộ tài khoản sinh ra từ `docs/plans/postman/fixtures/*.csv`. Ba test plan **còn lại** — `e2e-flow-test-plan.md`, `manual-test-by-role.md`, `fe-ai-tri-rpt-test-cases.md` — vẫn viết theo bộ fixture cũ (~70 tài khoản mật khẩu `TriAssess@2026`) nên phần *Chuẩn bị* và các email demo của chúng đã lạc hậu; mỗi file có một khung cảnh báo ở đầu.

**Phủ theo từng endpoint**: `docs/plans/postman-test-plan.md` — **222 request / 217 action**, mỗi dòng ghi quyền, dữ liệu vào, dữ liệu ra và mã lỗi phải thử, kèm collection import được ở `docs/plans/postman/`. File đó **được sinh ra** từ `docs/plans/postman/spec/*.json`; thêm endpoint thì sửa spec rồi chạy `node docs/plans/postman/build.mjs`. Rà lại 2026-12-01: route khớp swagger **0 lệch**, và plan nay viết cho **database trống** — thêm folder `_SETUP` (14 request) dựng dữ liệu từ đầu, kèm hai file import mẫu ở `docs/plans/postman/fixtures/`.

**Phủ theo từng CA của từng endpoint**: `docs/plans/apidog-test-plan.md` — **1 394 ca** cho 12/12 module, đóng gói cho **ApiDog**. Bộ Postman ở trên **vẫn chạy song song, không bị thay**: hai bộ đọc **cùng một** file spec nên hợp đồng HTTP không bao giờ lệch nhau, khác nhau chỉ ở đơn vị — Postman một request một *endpoint*, ApiDog một request một *ca*. Mỗi endpoint tách thành happy path · 401 không token · **cả ba** mã 403 của `NFR-05` · 400 validation · 404 · từng mã 409/422/423 **riêng** (không gộp) · phân trang, và mỗi ca ghi data input, expected output, notes kèm căn cứ `FR-xxx-nn` / `BR-xx` / `NFR-xx`. Bảng ca **không nằm trong** file plan mà ở `docs/plans/apidog/waves/*.md` — một file một đợt, vì 1 394 dòng vượt ngưỡng ~512 KB mà GitHub ngừng render markdown. Import: `docs/plans/apidog/TriAssess.apidog_collection.json` (cây *module → endpoint → ca*) + `TriAssess.apidog_environment.json`, hướng dẫn và hai script tự gán token ở `docs/plans/apidog/README.md`. Cũng **được sinh ra**, từ `docs/plans/postman/spec/*.json` cộng ca thêm tay ở `docs/plans/apidog/cases/*.json`: sửa spec rồi chạy `node docs/plans/apidog/build.mjs`, kiểm file import bằng `node docs/plans/apidog/validate.mjs` **trước khi commit**. **20 ca chưa test được** và lý do từng ca: §5 của plan.

**Chia việc test cho 5 người**: `docs/plans/apidog/members/*.md` — **5 file mang tên 5 thành viên**, cắt cùng một ma trận ca test theo **chủ sở hữu module** đã chốt ở `docs/archive/Report2_Project_Management_Plan_v1.3.md` §4 (cột `D`), không chia đều số ca: AUTH·USR·EVD·ANL → Phong (278 ca) · ACD·AI·TRI-13,20…25 → Duy (286) · REG·SCH → Phát (310) · OBS·RPT → Kiệt (227) · FWK·TRI-01…12,14…19 → Giang (226); 67 ca `_SETUP` **ai cũng chạy**. Mỗi file tự chứa phần của người đó, danh sách request **mồi dữ liệu** phải chạy trước, bảng *ai chặn bạn · bạn chặn ai*, notes riêng và bảng ca của riêng họ — mở file của mình là đủ để bắt đầu. Chia lại thì sửa `docs/plans/apidog/members.mjs` **theo đơn vị module** rồi chạy lại build; build **ném lỗi** nếu một endpoint không thuộc về ai hoặc thuộc hai người.

**Token JWT trong collection TỰ GÁN** — collection auth là `Bearer {{token}}`, mọi request thừa hưởng, và hai script ở cấp collection (`COLLECTION_PRE_REQUEST` / `COLLECTION_TEST` trong `build.mjs`) ghi `{{token}}` từ mọi response đăng nhập rồi tự gọi `/auth/refresh` khi token sắp hết hạn. Đổi tài khoản = sửa `email`/`password` của environment rồi Send `SET-01`. **Đừng khai biến mà script ghi vào trong environment** — environment che collection nên token sẽ rỗng; `build.mjs` ném lỗi lúc build nếu `ENV_INPUTS` và `RUNTIME_VARS` trùng tên.

**Hai vòng lặp chết khi dựng dữ liệu từ DB trống**, cả hai cần một câu SQL ở máy dev (chi tiết ở `SET-05`, `SET-14` của plan): tạo kỳ cần `ProgramManager` → cấp PM cần hồ sơ giảng viên → hồ sơ giảng viên chỉ do import tạo → import cần một kỳ; và tài khoản import **không có mật khẩu** trong khi `/auth/password/forgot` thoát im lặng khi `!user.HasPassword`, nên chúng chỉ đăng nhập được bằng Google.

**Khúc mắc còn mở của BE**: `docs/plans/be-open-issues.md` — gộp 3 lỗi của Kịch bản A, 9 phần còn khuyết, 8 việc chờ GVHD chốt và 2 khoảng trống kiểm thử, mỗi mục có mã `A1`…`F` để tài liệu khác trỏ tới.

**FR chưa làm của các module đã bắt đầu** — đừng coi module là "xong hẳn" khi còn các dòng này:

| FR / phần | Trạng thái | Làm khi | Căn cứ |
| --- | --- | --- | --- |
| Thư gửi đi **không có hàng đợi gửi lại** | `SmtpEmailSender` gửi thật khi khai `Email:SmtpHost` (để trống thì `LoggingEmailSender` ghi ra log — mặc định ở máy dev). Lỗi SMTP chỉ ghi log mức Error, KHÔNG ném: một đợt SMTP chết là một đợt thư mất. **Đã bớt nghiêm trọng**: `FR-RPT-04` xong nên 5 trong 11 sự kiện có đường thứ hai qua `Notifications`, ghi bằng một lần lưu riêng không đi qua SMTP | Khi cần bảo đảm thư tới — hàng đợi gửi lại là việc riêng, không còn bị chặn bởi module nào | SRS `FR-AUTH-05`, `FR-REG-05`, `FR-SCH-10`, `FR-SCH-13` |
| Thay thành viên hội đồng khi lượt đang `InProgress` | **Chặn** — `COUNCIL_NOT_REPLACEABLE` | Khi GVHD chốt việc này — Report 3 §5.4 **không còn liệt kê** nó, nội dung ở `docs/archive/triassess-srs-v1.0.md` §5.3 #10 | `docs/srs/15-fr-sch.md` `FR-SCH-13` · `docs/api/sch.md` |
| Xác minh quyền repository bằng **GitHub App** | Dùng một personal access token tĩnh (`GitHub:AccessToken`); repository riêng tư chỉ đọc được nếu token có quyền | Khi GVHD chốt Report 3 §5.4 #11 — chỉ phần xác thực của `GitHubRepositoryClient` đổi, hợp đồng `IGitHubRepositoryClient` giữ nguyên | SRS `FR-EVD-07` · `docs/api/evd.md` |
| ~~Niêm phong chưa kích hoạt snapshot Analytics và hồ sơ minh chứng~~ | ✅ **Đã làm** — `AnalyticsSnapshotService` quét theo điều kiện *"đã `Sealed` mà chưa có snapshot `Succeeded`"*, và hồ sơ minh chứng (`FR-OBS-08`) được dựng lúc đọc. `SubmissionSealer` giữ nguyên, không phải đẩy việc | — | SRS `FR-EVD-05` |
| Phân biệt sâu `.docx` / `.pptx` / `.xlsx` / `.zip` | Bốn định dạng dùng cùng chữ ký `PK` nên không tách được | Khi cần chặt hơn — phải mở gói và đọc `[Content_Types].xml`. Mục tiêu của NFR-07 là chặn file thực thi đổi tên, không phải phân loại ba biến thể của một container | NFR-07 |
| `FR-OBS-11` **kênh realtime (SignalR hub)** | **Chưa làm** — mọi đường GHI biên bản đã qua REST đúng thiết kế, nhưng client phải tự nạp lại để thấy dòng của người khác, nên ngưỡng **2 giây của `NFR-03` chưa đạt** | Khi dựng hub `session`: `JoinSession` phải gọi `EnsureCouncilMemberOfSessionAsync` tường minh — hub KHÔNG đi qua middleware của controller | `docs/api/planned-endpoints.md` *(OBS — Realtime)* |
| `FR-OBS-11` **điều kiện khoá biên bản thứ hai** | **Chưa kiểm** (xác nhận 2026-12-04) — `MinuteEntryRights.IsEditable` chỉ đọc trạng thái lượt, nên biên bản vẫn ghi được sau khi quyết định của mốc đã `Approved`. Trạng thái lượt **KHÔNG che được** nó: `SignDecisionCommandHandler` và `PublishDecisionCommandHandler` chỉ lọc lượt `Status != Cancelled`, không đòi `Completed`. Luật này chỉ SIẾT nên thiếu nó không mở quyền cho ai | Khi làm: phép kiểm phải ở **Application** — chỗ truy vấn được `MilestoneDecisions`; đừng nối database vào Domain để làm nó. Hợp đồng API không đổi, chỉ thêm một mã 423 ở bốn chỗ gọi trong `MinuteCommands` | SRS `FR-OBS-11` *(tiêu chí chấp nhận)* · `SessionMinuteEntry.cs` |
| Snapshot Analytics của `FR-ANL-02` chạy theo **job 5 phút**, không đẩy ngay từ lúc niêm phong | Hệ quả phải biết: snapshot xuất hiện SAU niêm phong vài phút, nên `GET /submissions/{id}/analytics-snapshot` có mã riêng `ANALYTICS_SNAPSHOT_NOT_AVAILABLE` nói "đang chụp" | Giữ nguyên — job độc lập tự bù sau khởi động lại và tự thử lại bộ từng `Failed`, hai tính chất mà cách đẩy việc không có | `FR-EVD-05` · `NFR-09` |
| `line_coverage` và mọi metric SonarQube **chưa có dữ liệu** | SonarQube chưa nối, và chưa có đường nhận báo cáo Cobertura XML của CI nhóm | Khi nối hai nguồn đó — chỉ thêm phần đọc, `AnalyticsQueryDefaults.QualityProviders` đã lọc theo provider nên metric mới tự vào dashboard | SRS §4.1 interface 3, 4 · `BR-34` |
| Gửi thông báo khi gỡ GitHub username, khi đăng phiên bản thông báo mới | Chưa có. `NotificationWriter` đã sẵn sàng và `NotificationTypes` là danh mục ĐÓNG, nên thêm hai sự kiện này cần một migration đổi CHECK constraint | Khi USR muốn hai sự kiện đó vào chuông — chỉ gọi `NotificationWriter.WriteAsync` ở hai command của USR | SRS `FR-RPT-04` |
| Xác minh GitHub username là của chính sinh viên | Chỉ tự khai + ADM gỡ khi bị chiếm | Cùng GitHub App (`FR-EVD-07`) | Report 3 §5.4 #11 |
| Thời hạn lưu dữ liệu (audit log, bản xác nhận) | Chưa chốt, chưa có job dọn | Sau khi chốt nội dung thông báo phiên bản thật | Report 3 §5.4 #11 |
| Khung seed của FWK đứng ở `Draft`, chưa khung nào `Published` | Seeder nạp `SE-REVIEW-1 v1` (12 nhận định), `SE-REVIEW-2 v1` (13), `SE-COMMITTEE-1.1 v1` (25) nhưng **không publish** | Khi GVHD chốt Report 3 §5.4 #2 (mức trần A1/A2), #4 (ngưỡng TC2, dung sai C4, tên `CheckKey` của C1a và C3) và #5 (ngưỡng `R2-05`) — rồi PM sửa qua API và tự publish | `docs/api/fwk.md` · `FrameworkCatalog` |
| Khung `SE-DEFENSE-1.2` **chưa được seed** | Không có dòng nào; khung `DefenseCommittee` rỗng không publish được | Khi GVHD chốt bộ thành phần điểm (Report 3 §5.4 #3) — PM tạo qua `POST /frameworks` rồi `PUT .../score-components` | `docs/srs/36-claim-catalogue.md` (Report 3 §5.5.5) |
| Danh mục `CheckKey` tra bằng hằng số, chưa tra bảng | `FrameworkCheckKeys.IsKnown` so với 15 rule key + 6 metric key + 6 AI check key khai trong code. **Hai điều kiện chờ nay đã có**: ANL seed 6 `MetricDefinitions`, AI khai đủ 6 check key của `FR-AI-02` — nên đây chỉ còn là một refactor, không phải thiếu chức năng | Khi muốn thêm metric mà không phải deploy. Lưu ý: `FrameworkCheckKeys` ở **Domain** nên KHÔNG truy vấn database được — phép tra bảng phải chuyển sang validator ở Application, `IsKnown` giữ vai bộ hằng số tối thiểu | DB doc §5.3 · `docs/api/fwk.md` |
| Trạng thái `Archived` của khung | Có trong enum và CHECK, **chưa có endpoint** nào đặt nó | Khi cần ngưng dùng một khung cho mốc mới mà vẫn giữ quyết định cũ trỏ về được | DB doc §5.1 |

**Assignment guard (lớp 2 của `NFR-05`) đã có**: `IAssignmentGuard` ở
`Application/Common/Abstractions`, hiện thực `Academic/Common/AssignmentGuard.cs`. **MỘT service duy nhất** cho
cả hệ thống — `BR-02`, `BR-05` và `BR-12` đọc cùng bộ dữ liệu, viết lại ở từng handler là bảo đảm sẽ lệch
nhau. Nó cũng là nguồn của `assignments` ở `/auth/me`, nên thứ frontend thấy và thứ backend dùng để chặn
không bao giờ lệch. **Cả ba nguồn phân công nay đã có dữ liệu thật** — `CouncilMembers` đến cùng module SCH,
và guard có thêm `GetCouncilRoleForSessionAsync` / `EnsureCouncilMemberOfSessionAsync` cho mọi endpoint
`+council(session)` của OBS và TRI. Hai hàm đó trả về **vai**, không phải `bool`: `FR-OBS-10`, `FR-OBS-11` và
`FR-TRI-13` đều hỏi *ở vai nào*, và một hàm trả `bool` sẽ buộc từng chỗ truy vấn lại `CouncilMembers`.
Riêng `IsTeamReviewerAsync` hỏi theo **NHÓM** chứ không theo lượt — `FR-REG-09` nói về con người của nhóm
(*"ghi chú của GVHD hoặc phản biện"*), không về một buổi cụ thể. **Đừng viết guard thứ hai.**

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

**Điều kiện chuyển trạng thái mốc có BỐN kết quả, không hai**: `Passed` · `Failed` (chặn) · **`Warning`**
(chưa đạt nhưng KHÔNG chặn) · `Deferred` (`docs/api/acd.md`, *Vòng đời mốc*). Bảy mục từng là `Deferred` vì
chờ SCH và TRI **nay đọc dữ liệu thật**, nên **không mục nào còn `Deferred`** — giá trị đó giữ trong enum
cho điều kiện tương lai nào lại phụ thuộc một phần chưa có. Hai mục của bước
`SlotRegistration → Scheduling` là `Warning` chứ không `Failed`, vì `FR-ACD-08` nói bước đó đi khi **PM đóng
đợt đăng ký** và hai danh sách (nhóm thiếu slot, GVHD chưa khai) chỉ được *liệt kê*; chúng đi vào
`warningChecks` của response và vào `AuditLogs`. Mục `schedule.published` gọi `SchedulePublishReadiness` —
**cùng bộ luật** mà `FR-SCH-10` dùng, nên preflight của ACD và lệnh công bố lịch không bao giờ lệch.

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

**11 việc còn mở** ở Report 3 §5.4 (`docs/srs/34-constraints-assumptions.md`) — trước đây là 29 mục, ánh xạ
số cũ sang số mới ở §1.1. Không việc nào chặn AUTH, USR hay ACD — ba việc liên quan tới ACD đều là **dữ liệu
cấu hình**, nên code chạy được với giá trị đề xuất và PM sửa khi GVHD chốt:
**#1** thành phần hội đồng Council 1.2 và Council 2 (sửa bằng `PUT /rounds/{id}/council-roles`), **#6** *(cũ #22)*
bộ tag bắt buộc theo mốc (mốc mới **không** tự có tag nào; PM khai bằng `PUT /rounds/{id}/required-artifact-types`),
**#7** *(cũ #23)* `SourceRoundId` của Council 2 hiện trỏ **một** mốc nguồn trong khi Council 2 nhận hạng mục từ
**hai** mốc. Nếu phần bạn làm nằm trong danh sách đó, hỏi GVHD hoặc nhóm trưởng trước khi code.

**Một bảng của module khác vẫn còn migrate sớm mà chưa có endpoint**, đánh dấu 🟡 ở DB doc §1:
`OgaScores` (OBS). Khi làm module đó, **đừng tạo lại bảng**: thêm cột và endpoint lên bảng đã có.
Tương tự, `GeneratedReports` (TRI) đã migrate cùng `FR-USR-06`: `FR-OBS-08`, `FR-TRI-09`, `FR-TRI-13`, `FR-RPT-02`, `05` **dùng lại** bảng đó, kho `IGeneratedReportStore` và mẫu job của `PermissionReportExportProcessor` — chỉ thêm loại báo cáo.
`OgaComponents` thuộc chính `FR-ACD-07` nên đã xong hẳn; `AssessmentFrameworks` (FWK),
`ArtifactTypes` và `Submissions` (EVD) nay đều đã có chủ sở hữu hiện thực nên không còn 🟡.
