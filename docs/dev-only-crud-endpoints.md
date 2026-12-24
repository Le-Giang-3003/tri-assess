# ⚠ Endpoint DEV-ONLY — PHẢI GỠ TRƯỚC KHI NỘP

> **File này tồn tại chỉ để nhắc một việc: gỡ bộ công cụ dưới đây trước khi nộp cho trường.**
>
> Mọi thứ liệt kê ở đây **không có trong đặc tả**: không FR nào mô tả, không `docs/api/` nào khai,
> không use case nào dùng. Chúng được thêm vào **ngày 2026-12-11** để việc test tay không bị kẹt
> khi tạo nhầm dữ liệu — ví dụ tạo một kỳ sai tên rồi không có đường xoá vì `DELETE /terms/{id}`
> chỉ cho xoá kỳ chưa có nhóm nào.
>
> Hiện diện của chúng trong bản nộp sẽ bị đọc là **lỗi thiết kế**, vì chúng đi tắt qua đúng những
> thứ mà Report 3 và Report 4 dành phần lớn nội dung để mô tả: quy tắc nghiệp vụ, phân quyền
> hai lớp, vòng đời trạng thái.

---

## 1. Gỡ thế nào — checklist 8 bước

| # | Việc | Lệnh / chỗ sửa |
| --- | --- | --- |
| 1 | Xoá cả thư mục công cụ | xoá đệ quy `backend/src/TriAssess.Api/DevTools` |
| 2 | Xoá `using` ở đầu `Program.cs` | dòng `using TriAssess.Api.DevTools;   // ⚠ DEV-ONLY …` |
| 3 | Xoá khối đăng ký ở `Program.cs` | khối comment `── ⚠ DEV-ONLY — GỠ TRƯỚC KHI NỘP ──` cùng dòng `builder.Services.AddTriAssessDevTools(builder.Configuration);` |
| 4 | Xoá dòng cảnh báo lúc khởi động ở `Program.cs` | `app.WarnIfDevToolsEnabled();` và comment ngay trên nó |
| 5 | Xoá khối hướng dẫn ở file cấu hình mẫu | khối `── ⚠ DEV-ONLY — BỘ CÔNG CỤ CRUD THÔ …` trong `backend/src/TriAssess.Api/appsettings.Example.json`; và khoá `DevTools` trong `appsettings.Development.json` của **từng người** (file đó không nằm trong git) |
| 6 | Xoá thư mục nút của **frontend** | xoá đệ quy `frontend/src/dev` |
| 7 | Xoá hai dòng gọi nút ở frontend | `import { DevSealButton }` và thẻ `<DevSealButton …/>` trong `frontend/src/features/evd/components/SubmissionDetails.tsx` — cả hai có comment `⚠ DEV-ONLY` ngay trên |
| 8 | Xoá spec e2e của nút | xoá `frontend/e2e/dev-seal.spec.ts` |

Rồi xoá chính file này, và dòng trỏ tới nó trong `docs/README.md`.

**Kiểm đã gỡ sạch** — cả bảy lệnh phải **không in ra gì**:

```bash
git grep -n "DevTools"                       # code + cấu hình
git grep -n "api/v1/dev"                     # route
git grep -rn "dev-only-crud-endpoints"       # tham chiếu tài liệu
git grep -n "DevSealButton"                  # nút ở frontend
git grep -n "dev-seal"                       # spec e2e của nút
ls backend/src/TriAssess.Api/DevTools 2>/dev/null
ls frontend/src/dev 2>/dev/null
```

Sau đó `dotnet build` · `dotnet test` · `npm run typecheck` · `npm test` · `npm run e2e` phải
vẫn xanh — bộ công cụ **không** được tham chiếu từ bất kỳ phần nghiệp vụ nào, nên gỡ nó không làm
đỏ test nào (bước 8 xoá spec duy nhất nói về nó). Đó là điều kiện thiết kế của nó, và cũng là cách
kiểm nhanh rằng nó đã thật sự tách rời.

---

## 2. Vì sao làm MỘT module tổng quát, không rải `DELETE` vào các controller thật

Cách hiển nhiên là thêm `DELETE /teams/{id}`, `DELETE /rounds/{id}`, `DELETE /frameworks/{id}`…
vào từng controller nghiệp vụ. Nó bị bỏ vì ba lý do, và cả ba đều là lý do về **lúc gỡ**:

1. **Gỡ là xoá một thư mục**, không phải lần lại ~30 chỗ sửa nằm giữa code thật. Một nhát xoá
   lệch tay trong `TermsController` sẽ gỡ cả `DELETE /terms/{id}` — endpoint **có** trong
   `FR-ACD-01`.
2. **71 bảng mà chỉ một file.** Công cụ đọc model của EF Core nên thêm entity mới là tự có CRUD;
   không ai phải nhớ cập nhật, và không có bảng nào bị bỏ sót.
3. **Thư mục `DevTools/` nằm NGOÀI `Controllers/`**, nên `docs/api/build-endpoint-notes.mjs` không
   quét tới. Số action đếm trong `docs/api/endpoint-notes.md` **không bị lệch**, và
   `docs/api/endpoint-notes/*.md` sinh lại vẫn đúng.

---

## 3. Bề mặt đã thêm — 10 action, tất cả dưới `/api/v1/dev`

Tất cả: `[Authorize(Roles = "Admin")]`, và **404 khi công cụ tắt**.

| Verb | Route | Làm gì |
| --- | --- | --- |
| `GET` | `/api/v1/dev/entities?counts=true` | Liệt kê mọi bảng của model: tên entity, tên bảng, khoá chính, số cột, có seed theo migration hay không, và (khi `counts=true`) số dòng |
| `GET` | `/api/v1/dev/entities/{entity}/schema` | Cột, kiểu dữ liệu, cột nào là khoá, cột nào IDENTITY — đọc trước khi gửi body |
| `GET` | `/api/v1/dev/entities/{entity}` | Danh sách dòng. `take` `skip` `orderBy` `desc`; **mọi query param khác được hiểu là bộ lọc `cột = giá trị`** (`?Status=Draft`, `?TermId=1`, `?DeletedAt=null`) |
| `GET` | `/api/v1/dev/entities/{entity}/{id}` | Một dòng theo khoá chính. Khoá ghép: `.../UserRole/5,2` |
| `POST` | `/api/v1/dev/entities/{entity}` | Thêm một dòng từ body `{ "Cột": giá_trị }`. Bỏ trống cột IDENTITY thì database tự sinh |
| `PATCH` | `/api/v1/dev/entities/{entity}/{id}` | Sửa đúng những cột có trong body. Không sửa được cột khoá chính |
| `DELETE` | `/api/v1/dev/entities/{entity}/{id}?cascade=true` | Xoá một dòng. `cascade=true` xoá trước mọi dòng ở bảng khác đang trỏ tới nó (đệ quy, chặn 10 cấp) — cần vì khoá ngoại của hệ thống là `OnDelete(Restrict)` |
| `DELETE` | `/api/v1/dev/entities/{entity}/all?confirm={tên-bảng}` | Xoá mọi dòng của một bảng. Thiếu `confirm` đúng tên bảng thì 400 |
| `POST` | `/api/v1/dev/reset` | Xoá sạch dữ liệu test của cả database, giữ `Users` · `UserRoles` · `Roles` · bản thông báo + bản xác nhận, và mọi bảng seed theo migration. Body: `{ "confirm": "RESET" }` |
| `POST` | `/api/v1/dev/submissions/{id}/lock-at?minutes=-1` | Dời hạn niêm phong của một bộ minh chứng thành `now + minutes`. **`minutes <= 0`**: hạn đã qua → chạy luôn job niêm phong (FR-EVD-05) thay vì chờ 5 phút. **`minutes > 0`**: hạn trong tương lai → đưa bộ về `Draft` và xoá dấu niêm phong + finalize, để nhóm nộp tiếp được |

> `/entities/{entity}/all` và `/entities/{entity}/schema` là **đoạn tĩnh** nên chúng luôn thắng
> `{id}`; không có bảng nào tên `all` hay `schema`.

### Không có endpoint chạy SQL tuỳ ý

Đã cân nhắc thêm `POST /api/v1/dev/sql` để giải hai vòng lặp chết lúc dựng dữ liệu từ DB trống
(AGENTS.md §6, `SET-05` / `SET-14` của postman plan) — **và đã bỏ**. Một endpoint HTTP chạy SQL
bất kỳ là một bề mặt quá rộng để tồn tại trong cùng repo với bản nộp, kể cả sau một cờ tắt. Hai
câu SQL đó vẫn chạy bằng SSMS / `sqlcmd` ở máy dev như hiện nay; nếu muốn qua API thì
`PATCH /api/v1/dev/entities/Users/1 {"Email":"…"}` làm đúng việc của câu `UPDATE` thứ nhất.

---

## 4. Nó đi tắt qua những gì — và KHÔNG đi tắt qua những gì

Đây là phần quan trọng nhất của file này: biết chính xác bộ công cụ bỏ qua cái gì thì mới biết
**đừng dùng nó để kết luận hệ thống chạy đúng**.

**Cố tình đi tắt** (đó là lý do nó tồn tại):

| Bỏ qua | Hệ quả khi test |
| --- | --- |
| Toàn bộ tầng Application — command, query, handler, validator | Không quy tắc nghiệp vụ nào được kiểm. Tạo được một dòng mà API thật sẽ từ chối |
| 42 business rule, kể cả `BR-21` (khung đã publish là chỉ đọc) và `BR-28` / `BR-31` / `BR-32` / `BR-35` | Dữ liệu dựng bằng công cụ có thể ở trạng thái mà nghiệp vụ coi là không tồn tại |
| `IAssignmentGuard` — **lớp 2 của `NFR-05`** | Admin đọc và ghi được dữ liệu của mọi nhóm, mọi mốc |
| Vòng đời trạng thái (`FR-ACD-08`, niêm phong, khoá đánh giá) | Sửa được cột `Status` sang bất kỳ giá trị nào CHECK constraint cho phép, không qua chuyển trạng thái |
| `IArtifactStore` / `IGeneratedReportStore` | Xoá dòng `Artifacts` **không** xoá file trên đĩa — file mồ côi lại |

**KHÔNG đi tắt** (có chủ ý giữ lại):

| Vẫn giữ | Chi tiết |
| --- | --- |
| `NFR-13` — audit | Mỗi thao tác ghi tự thêm **một dòng `AuditLogs`**, `Action` là `DevToolsCreate` · `DevToolsUpdate` · `DevToolsDelete` · `DevToolsClear` · `DevToolsReset`. Tra `GET /api/v1/audit-logs` là thấy hết. `NewValues` chỉ ghi **tên cột**, không ghi giá trị (`NFR-26`) |
| Lớp 1 của `NFR-05` | `[Authorize(Roles = "Admin")]`; `AccountGateMiddleware` vẫn chặn tài khoản đã khoá |
| Ràng buộc của database | Khoá ngoại, UNIQUE, CHECK **không bao giờ bị tắt** — kể cả `POST /dev/reset`, nó xoá theo nhiều lượt chứ không `NOCHECK CONSTRAINT`. Dữ liệu dựng sai sẽ bị chính database từ chối |
| Chống SQL injection | Tên bảng và tên cột ghép vào câu lệnh **luôn** lấy từ model của EF; đầu vào của người gọi chỉ dùng để *tra* trong danh mục đó, mọi giá trị đi qua tham số |
| Tắt ở Production | `DevToolsGateAttribute` kiểm `IHostEnvironment.IsProduction()` **độc lập với cờ cấu hình** — copy nhầm một `appsettings` có `Enabled: true` lên production vẫn không mở được gì |
| Sạch OpenAPI | `DevToolsDocumentFilter` gỡ `/api/v1/dev/*` khỏi mô tả OpenAPI khi công cụ tắt, nên Swagger và `docs/plans/postman` so route không bị lẫn các route dev này |

---

## 5. CRUD mà API thật thiếu — phần bộ công cụ đang bù

Rà soát 41 controller ngày 2026-12-11. Cột *API thật* ghi những verb **có trong đặc tả**; mọi dòng
ở đây đều thiếu đường xoá hoặc đường sửa mà một đợt test tay cần.

| Thực thể | API thật | Thiếu khi test |
| --- | --- | --- |
| `Term` (kỳ) | `GET` `POST` `PATCH` `DELETE` | `DELETE` chỉ cho kỳ **chưa có nhóm nào** (`TERM_HAS_TEAMS`) — nhập nhầm sau khi đã import là kẹt |
| `Team` (nhóm) | `GET` `POST` `PATCH` | không có `DELETE`; không có đường xoá `TeamMembers` / `TeamSupervisors` |
| `AssessmentRound` (mốc) | `GET` `POST` `PATCH` `POST /transitions` | không có `DELETE`; trạng thái chỉ đi tiến qua `/transitions`, không lùi được |
| `AssessmentFramework` (khung) | `GET` `POST` `PATCH` `POST /publish` | không có `DELETE`; đã `Published` là **chỉ đọc** (`BR-21`), `Archived` chưa có endpoint nào đặt |
| `Submission` + `Artifact` (minh chứng) | `GET` `POST` `POST /finalize` `POST /unfinalize` | **không có `DELETE` artifact** — tải lên nhầm file là nằm đó |
| `ReviewSession` (lượt) | `PUT /slot` `POST /cancel` | không có `DELETE`; huỷ ≠ xoá |
| `Council` + thành viên | `GET` `PATCH` `DELETE` `PUT /members/{id}` | không có đường **gỡ** một thành viên; đổi thành viên khi lượt `InProgress` bị chặn (`COUNCIL_NOT_REPLACEABLE`, chờ GVHD chốt) |
| `TimeSlot` · `CouncilSlot` | `POST` · `PUT /room` | không có `DELETE` slot |
| `ScheduleRun` | `GET` `POST` `POST /apply` | không có `DELETE` — chạy thử nhiều lần là rác lại |
| `MilestoneDecision` (quyết định) | `GET` `POST` `PATCH` + `submit` `approve` `reject` `publish` | không có `DELETE`, và **không có đường quay lại** sau `Approved` / `Published` |
| `AiAssessmentRun` | `GET` `POST` | không có `DELETE` — mỗi lần chạy thử tiêu hạn mức token của mốc (`NFR-27`) |
| `RegistrationFormVersion` | `GET` `POST` `PATCH` + `submit` `approve` `return` `baseline` | không có `DELETE` |
| `User` | `GET` `PUT/DELETE role` `deactivate` `activate` | không có `DELETE` user (đúng thiết kế); tài khoản từ import **không có mật khẩu** nên chỉ vào được bằng Google |
| `Student` · `Lecturer` (hồ sơ) | — chỉ sinh ra từ import | không có endpoint sửa, không có endpoint xoá; import sai một dòng là phải sửa ở DB |
| `ImportBatch` | `GET` | không có `DELETE`, không có rollback một lần import |
| `Notification` | `GET` `POST /read` | không có `DELETE` |
| `GeneratedReport` (3 loại báo cáo) | `GET` `POST` | không có `DELETE` |
| `Room` · `ArtifactType` · `SlotTemplate` | `GET` `POST` `PATCH` / `PUT` | không có `DELETE` |
| `CarryOver` · `ActionItem` · `UseCase` · `DemoWorkflow` | tuỳ bảng | `ActionItems` · `UseCases` · `DemoWorkflows` có `DELETE`; `CarryOvers` **không** |
| 40+ bảng còn lại (`ClaimObservations`, `AnalyticsSnapshots`, `OgaScores`, `AuditLogs`, …) | chỉ `GET` hoặc `PUT` upsert | không có bảng nào xoá được qua API thật |

**Đừng "sửa" bảng này bằng cách thêm `DELETE` thật vào API.** Phần lớn những chỗ thiếu ở trên là
**thiết kế đúng**: dữ liệu đánh giá không được xoá cứng (Database Design §0), và một quyết định đã
công bố phải giải thích được nhiều kỳ sau. Bảng này chỉ nói *vì sao cần một công cụ tạm thời khi
test*, không nói hệ thống thiếu chức năng.

---

## 6. Dùng thế nào

### Bật

Trong `backend/src/TriAssess.Api/appsettings.Development.json` (file này **không** trong git):

```json
"DevTools": { "Enabled": true }
```

Khởi động lại; log sẽ in một dòng `⚠ DevTools ĐANG BẬT`. Không bật thì mọi route trả **404**.

### Ví dụ: tạo nhầm một kỳ, xoá ngay

```bash
# 1. kỳ nào đang có
curl -H "Authorization: Bearer $TOKEN" \
  "https://localhost:7211/api/v1/dev/entities/Term?take=10&desc=true"

# 2. xoá kỳ id 3 cùng mọi thứ trỏ tới nó (nhóm, mốc, lượt…)
curl -X DELETE -H "Authorization: Bearer $TOKEN" \
  "https://localhost:7211/api/v1/dev/entities/Term/3?cascade=true"
```

### Ví dụ: sửa một cột để thử nhánh khác

```bash
# đẩy hạn baseline của kỳ 1 về quá khứ, để thử nhánh "đã quá hạn"
curl -X PATCH -H "Authorization: Bearer $TOKEN" -H "Content-Type: application/json" \
  -d '{"BaselineDeadline":"2026-01-01T00:00:00Z"}' \
  "https://localhost:7211/api/v1/dev/entities/Term/1"
```

### Ví dụ: đóng / mở hạn niêm phong khi demo

```bash
# 1. tìm bộ minh chứng của nhóm 7 ở mốc 3
curl -H "Authorization: Bearer $TOKEN" \
  "https://localhost:7211/api/v1/dev/entities/Submission?TeamId=7&RoundId=3"

# 2. ĐÓNG ngay — niêm phong luôn, không chờ job 5 phút
curl -X POST -H "Authorization: Bearer $TOKEN" \
  "https://localhost:7211/api/v1/dev/submissions/12/lock-at?minutes=-1"

# 3. MỞ lại 2 tiếng — bộ về Draft, nhóm nộp tài liệu tiếp được
curl -X POST -H "Authorization: Bearer $TOKEN" \
  "https://localhost:7211/api/v1/dev/submissions/12/lock-at?minutes=120"
```

Response trả `before` / `after` (trạng thái, `lockAt`, `sealedAt`) và `sealingRun` — kết quả lần
chạy job. `sealingRun.sealedCount = 0` kèm `skippedCancelledCount = 1` nghĩa là nhóm **chưa có lượt
review còn hiệu lực**: job thật cũng bỏ qua bộ đó, nên phải công bố lịch cho nhóm trước (FR-SCH-10).

**Nút trên giao diện** (`frontend/src/dev/DevSealButton.tsx`): hai nút *Niêm phong ngay* / *Mở lại
2 giờ* nằm dưới bảng trạng thái của bộ minh chứng — cả màn của nhóm (SCR-53) lẫn màn của GVHD / PM,
vì cả hai dùng chung `SubmissionStatusList`. Chỉ có trong bản build `npm run dev`:
`import.meta.env.DEV` là hằng số lúc build nên `npm run build` loại nó khỏi bundle — đã kiểm:
không file `.js` nào trong `dist/` chứa nhãn của nút (nguyên văn source vẫn còn trong sourcemap
`.map`, nhưng đó là văn bản, không phải code chạy). Bấm xong
nó **nạp lại cả trang** — đổi niêm phong là đổi luôn panel AI và Analytics.

Ba ca e2e ở `frontend/e2e/dev-seal.spec.ts` (API giả lập, không chạm backend) giữ ba tính chất:
bấm *Niêm phong ngay* gửi `minutes=-1` rồi bộ hiện `Đã niêm phong`; bộ đã niêm phong vẫn mở lại
được bằng `minutes=120`; và khi `DevTools:Enabled` còn tắt thì 404 **hiện thành lỗi** chứ không im
lặng. Đây là ngoại lệ DUY NHẤT của luật "thư mục dev-only không có test" ở §7 — nó là test của
riêng cái nút, nằm ở `e2e/` và xoá được một mình, nên không giữ lại thứ gì sau khi gỡ.

Vì nút sống trên màn mà người demo đang mở với vai Sinh viên / GVHD / PM, `POST
/dev/submissions/{id}/lock-at` là action DUY NHẤT của bộ công cụ **không** đòi role `Admin` — chỉ
đòi đã đăng nhập. Hai cửa còn lại giữ nguyên: 404 khi `DevTools:Enabled` tắt hoặc khi chạy
Production.

### Ví dụ: về lại database trống rồi chạy lại `tools/seed/`

```bash
curl -X POST -H "Authorization: Bearer $TOKEN" -H "Content-Type: application/json" \
  -d '{"confirm":"RESET"}' "https://localhost:7211/api/v1/dev/reset"

node tools/seed/seed.mjs
```

`reset` trả về `deleted` (bảng nào mất bao nhiêu dòng) và `blocked` (bảng không xoá được, kèm lý do
từ database). `blocked` không rỗng nghĩa là còn một bảng được giữ đang trỏ tới dữ liệu vừa xoá —
khi đó dựng lại database bằng migration là đường chắc hơn.

---

## 7. Giới hạn đã biết

| Giới hạn | Chi tiết |
| --- | --- |
| Trả tối đa 500 dòng | `take` bị chặn trên ở 500; `cascade` cũng chỉ gom 500 dòng con mỗi cấp |
| `cascade` chặn ở 10 cấp | Sâu hơn thì ra 409 — đồ thị khoá ngoại có cả khoá tự trỏ |
| `cascade` bỏ qua khoá ngoại trỏ tới **khoá thay thế** | Chỉ xử lý khoá ngoại trỏ tới khoá chính; vài dòng con có thể còn lại và database sẽ chặn |
| Chỉ chạy trên SQL Server | Dùng `OFFSET/FETCH`, `COUNT_BIG`, `DBCC CHECKIDENT` |
| Không xoá file trên đĩa | Xoá dòng `Artifacts` / `GeneratedReports` để lại file mồ côi trong `App_Data/` |
| Danh mục bảng phải đọc model **design-time** | `DevToolsController.DevModel` dùng `db.GetService<IDesignTimeModel>().Model`, KHÔNG phải `db.Model`: model lúc chạy đã tối ưu cho đọc nên `GetSeedData()` ném `InvalidOperationException`. Vì danh mục được dựng ngay ở bước tra tên bảng, đổi lại thành `db.Model` sẽ làm **mọi** endpoint `/dev/entities/*` trả 500, không chỉ phần đọc dữ liệu seed (đã gặp và sửa 2026-12-17) |
| `lock-at` không dọn dữ liệu sinh ra từ lần niêm phong trước | Mở lại chỉ đặt lại dòng `Submissions`; lần chạy AI, snapshot Analytics và quan sát dẫn xuất vẫn còn, nên đóng lại sẽ dùng lại chúng. Muốn chụp lại từ đầu thì xoá kèm `AiAssessmentRuns` / `AnalyticsSnapshots` của bộ đó |
| Không có test tự động cho phần CRUD | Không có unit / integration test nào cho thư mục `DevTools/` — **có chủ ý**: thêm test là thêm thứ phải gỡ, và nó sẽ tự báo lỗi ngay khi dùng sai. Ngoại lệ duy nhất là `frontend/e2e/dev-seal.spec.ts` (3 ca) cho nút đóng / mở niêm phong, vì nút đó chạy trong tay người demo chứ không trong tay người đọc response |
