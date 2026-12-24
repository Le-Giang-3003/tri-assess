# Plan — Frontend cho module SCH và EVD

| | |
| --- | --- |
| **Người thực hiện** | Agent coding (Antigravity / Gemini) |
| **Branch** | `UI-UX/Implementation_SCH_EVD_Modules` — **đang đứng sẵn, không tạo branch mới, không commit sang `develop`** |
| **Điểm bắt đầu** | commit `2dce8ce`, working tree sạch, branch trùng `develop` |
| **Review** | Sau khi xong, một agent Claude sẽ review bằng `git diff develop...HEAD` **trước khi** merge vào `develop` |
| **Ngày lập** | 2026-11-02 |

---

## 0. Đọc trước khi viết dòng code đầu tiên

**Bắt buộc, theo đúng thứ tự này:**

1. **`frontend/README.md`** — §3 cấu trúc thư mục · §3.3 ba luật ranh giới · §4 tầng data · §4.2 giờ và múi giờ · §4.3 ba mã 403 · §9 checklist PR · §10 chỗ gắn dashboard. **Đây là hợp đồng của frontend.**
2. **`docs/design/frontend-flows.md`** — §1 ba luật nền · §3 vòng đời một mốc · §4 ba khoá · §5 hành trình từng vai · §7 bảng 44 màn. Cho biết màn bạn đang dựng nằm ở đâu trong chuỗi.

   ✅ **Hai cột cuối của bảng §7 (`API` / `Màn`) đã được cập nhật** sau đợt SCH + EVD: `SCR-16`, `24`, `25`,
   `26`, `30`, `31`, `52`, `53`, `54` nay là `✅` ở cả hai cột. Mọi phần khác của file vẫn đúng (nó dẫn xuất
   từ SRS, không từ tiến độ). Nếu lại thấy hai cột đó lệch tiến độ thật thì **đừng tự sửa file đó** — ghi
   vào báo cáo ở §8, người review sẽ cập nhật.
3. **`docs/api/README.md`** §1.3 envelope · §1.5 phân trang · §1.6 phân quyền · §1.8 TypeScript dùng chung.
4. **`docs/api/sch.md`** và **`docs/api/evd.md`** — hợp đồng của chính hai module này. Đọc bảng *Tóm tắt*, *Giá trị enum*, phần *Object*, phần *TypeScript*, và **mục riêng của từng endpoint bạn gọi** (`## GET /...`) để lấy đúng request, response và mã lỗi.
5. **`docs/srs/15-fr-sch.md`** và **`docs/srs/16-fr-evd.md`** — grep đúng mã `FR-SCH-nn` / `FR-EVD-nn`, **đọc cả cột *Acceptance criteria***. Mỗi file ~6 KB nên đọc được cả file.

**Thứ tự ưu tiên khi tài liệu nói khác nhau:** SRS → `docs/api/*.md` → `frontend/README.md` → file này. Dãy đầy đủ cho cả dự án ở `/AGENTS.md` §1.
File này **không** là nguồn sự thật về nghiệp vụ; nó là thứ tự công việc.

### Không có gì tên là `DESIGN.md`

Comment trong `src/components/common/DataList.tsx` dòng 22 có trích `DESIGN.md` — **file đó không tồn tại**.
Ngôn ngữ thiết kế của dự án sống ở hai chỗ: `frontend/README.md` và **chính các component đã có** trong
`src/components/common/` + `src/styles/globals.css`. Khi cần biết "dự án này trình bày trạng thái thế nào",
hãy đọc `DataList.tsx`, `Page.tsx`, `Section.tsx`, `ProblemNotice.tsx` — rồi làm **giống**, đừng phát minh.

### Đừng gọi skill

Plan này đã chép sẵn mọi thứ cần ở **§6**. Không có `/impeccable`, không có `/fk`, không chạy
`scripts/impeccable context` — đó là skill của Claude Code, không thuộc môi trường của bạn, và dự án này
không có `PRODUCT.md` để nó nạp.

---

## 1. Phạm vi

### Làm

| # | Việc | Màn / chỗ gắn |
| --- | --- | --- |
| **A** | Tầng `types` + `labels` + `api` của **SCH** (27 endpoint) và **EVD** (11 endpoint) | — |
| **B** | **6 panel dashboard** cho 4 role | `SCR-03` |
| **C** | **5 màn hình** người dùng cuối chạm vào | `SCR-30`, `SCR-31`, `SCR-52`, `SCR-53`, `SCR-54` |
| **D** | Xử `USE_CASES_LOCKED` ở màn sổ use case **đã ship** | `SCR-51` |
| **E** | Khai route + cập nhật `nav.ts` | — |

### Không làm trong đợt này

- **`SCR-16`** tag tài liệu & khuôn slot (Admin) · **`SCR-24`** phòng · **`SCR-25`** lần chạy xếp lịch ·
  **`SCR-26`** bảng xếp lịch (PM). Tầng API ở việc **A** vẫn phải viết đủ cho chúng — đợt sau chỉ dựng màn.
- **Mọi thứ của module OBS.** Commit `b0e5d5b` chỉ thêm entity + migration + DTO; **không có controller,
  không có endpoint nào**. `docs/api/obs.md` còn là stub rỗng. Hai panel `councils` và `contribution` ở
  `registry.ts` **giữ nguyên trong `planned`**.
- Đổi `src/components/ui/**` (sinh bởi shadcn CLI) · đổi `package.json` · thêm dependency · thêm biến môi trường.

---

## 2. Ràng buộc của repo — vi phạm là phải sửa lại

| # | Luật | Vì sao |
| --- | --- | --- |
| 1 | **`features/X` không import từ `features/Y`** | Thứ dùng chung thuộc `components/common/`, `hooks/`, `types/`. Cross-import là đường ngắn nhất tới import vòng (`frontend/README.md` §3.3) |
| 2 | **Lưới dashboard: mỗi hàng phải đủ ĐÚNG 12 cột** | `src/app/dashboard/registry.test.ts` fail nếu hàng cuối chưa đủ 12 hoặc một panel tràn hàng |
| 3 | **Mọi danh sách của SCH KHÔNG phân trang** (`meta.pagination = null`) | Dùng `apiRequest`, **không** `apiPaged` — `apiPaged` sẽ throw `"… không trả meta.pagination"` |
| 4 | **Ba mã 403 nói ba câu khác nhau** | `FORBIDDEN_ROLE` / `FORBIDDEN_ASSIGNMENT` / `FORBIDDEN_BEFORE_JUDGMENT_LOCK`. `ProblemNotice` đã có sẵn câu cho cả ba; đừng gộp (`frontend/README.md` §4.3) |
| 5 | **Bắt lỗi theo `code`, không theo `title`** | `title` đổi theo `Accept-Language`; `code` là hợp đồng |
| 6 | **Không hard-code ngưỡng, giờ slot, trọng số, thành phần hội đồng** (`NFR-21`) | Xuất hiện `0.75`, `20`, `"07:00"`, `5` *(số slot/ngày)* trong code là sai. Đọc từ API |
| 7 | **API trả UTC, hiển thị UTC+7 qua `lib/format.ts`** | Đừng cộng trừ giờ thủ công. `LockAt` là `17:00Z` của **ngày hôm trước** — **đúng, không phải lỗi** (`frontend/README.md` §4.2) |
| 8 | **Toàn bộ chữ trên giao diện bằng tiếng Việt**; comment code cũng tiếng Việt, nêu mã FR | Khớp toàn bộ code đang có |
| 9 | **Mọi query đi qua `<Loaded>`** hoặc tự hiện `ProblemNotice` + `RetryButton` | Panel nuốt lỗi sẽ nói "không có việc nào" đúng lúc nó không biết gì — câu sai tệ nhất nó có thể nói |
| 10 | **Version ghim chính xác, React 18.3.1** | Không nâng, không thêm package |
| 11 | **Dùng alias `@/`**, không leo `../../../` | ESLint chặn leo quá một tầng |
| 12 | **`noUncheckedIndexedAccess: true`** | `arr[0]` có kiểu `T \| undefined`. Phải xử, không `!` bừa |

---

## 3. Nghiệp vụ dễ làm sai — đọc kỹ, đây là chỗ code đoán theo tên sẽ sai

| # | Quy tắc | Hệ quả cho UI |
| --- | --- | --- |
| 1 | **Xếp lịch KHÔNG phụ thuộc việc nộp tài liệu** (`FR-SCH-05`) | Mọi nhóm đều được xếp, kể cả nhóm chưa tải lên gì. Cửa sổ nộp mở **sau** khi lịch công bố. Đừng làm UI kiểu "nộp đủ mới thấy lịch" |
| 2 | **Công bố lịch KHÔNG đòi phòng** (`BR-16`) | `councilSlotsWithoutRoom > 0` vẫn công bố được. `docs/api/sch.md` ghi thẳng: *"frontend không được chặn nút Công bố vì thiếu phòng"* |
| 3 | **Hai pha tách nhau có chủ ý** | Pha 1 xếp *người* (9 ràng buộc cứng `H1`–`H9`), pha 2 gán *phòng*. **Đừng gộp thành một nút** |
| 4 | **Nhóm phải khai ĐÚNG `requiredSlotCount` slot** (`FR-SCH-04`) | Không ít hơn **và không nhiều hơn**. Nút Lưu chỉ bật khi `selectedCount === requiredSlotCount`; mã lỗi `TEAM_SLOT_COUNT_INVALID` |
| 5 | **Thiếu tài liệu bắt buộc KHÔNG chặn niêm phong** | Bản `Sealed` mang cờ `isIncomplete`. `isIncomplete` **không phải một trạng thái** — nó là thuộc tính của bản đã niêm phong. Badge **riêng**, không thay badge `Sealed` |
| 6 | **Niêm phong là bất biến** (`BR-18`, `BR-19`) | Nút `finalize` phải có xác nhận nói rõ hậu quả. Sau `sealedAt` thì không sửa được gì — đọc `canUpload` của API, đừng tự suy từ `status` |
| 7 | **Khoá 3 — `judgmentLockedAt`** (`BR-31`) | `null` nghĩa là trụ Industry **chưa có dữ liệu để ẩn**, API không trả về. Đừng dựng UI kiểu "fetch rồi blur" |
| 8 | **`FR-EVD-05` là job nền mỗi 5 phút, không có endpoint** | Trạng thái `Sealed` **tự đổi mà không ai bấm nút**, lúc `LockAt`, dù không ai mở app. UI phải refetch theo mốc thời gian, đừng giả định state chỉ đổi khi mình mutate |
| 9 | **`GET /me/schedule` quyền `any`** | **MỘT** endpoint phục vụ cả `SCR-31` (giảng viên), `SCR-40` (hội đồng) và sinh viên. Viết **một** hook, dùng lại |
| 10 | **Sáu định dạng file được phép, trần 50 MB** (`NFR-07`) | `.pdf .docx .pptx .xlsx .md .zip`. Kiểm ở client để báo sớm, nhưng server vẫn là nơi quyết định — xử `UNSUPPORTED_MEDIA_TYPE`, `PAYLOAD_TOO_LARGE`, `ARTIFACT_SIGNATURE_MISMATCH` |

---

## 4. Việc chi tiết

### A. Tầng API — làm trước, không có màn nào chạy được nếu thiếu

```
src/features/sch/
├── types/index.ts        Toàn bộ interface của docs/api/sch.md (phần TypeScript)
├── labels.ts             Nhãn tiếng Việt của enum + 9 ràng buộc cứng H1–H9
└── api/sch-api.ts        Hook TanStack Query cho 27 endpoint

src/features/evd/
├── types/index.ts        Toàn bộ interface của docs/api/evd.md
├── labels.ts             Nhãn tiếng Việt của SubmissionStatus, RepositoryProvider
└── api/evd-api.ts        Hook cho 11 endpoint
```

**Khuôn phải theo:** `src/features/fwk/api/fwk-api.ts`. Cụ thể:

- Một hằng `const SCH = ['sch'] as const` làm gốc query key; mọi ghi `invalidateQueries({ queryKey: SCH })`.
- Một helper `useSchMutation` gói `useMutation` + invalidate, như `useFwkMutation`.
- Giữ **đúng** tên field của hợp đồng API. Đổi tên cho "đẹp" là tạo một lỗi chỉ hiện lúc chạy.
- Nhóm hook theo mã FR, có comment phân đoạn: `// ---- Lịch rảnh — FR-SCH-03, FR-SCH-04 ----`.

**Hai endpoint chạy nền trả `202`** — `POST /rounds/{id}/schedule-runs` và `POST /rounds/{id}/room-assignment-runs`.
Poll `GET /schedule-runs/{id}` tới khi `status` rời `Running`. **Khuôn có sẵn:** `useImportBatch` trong
`src/features/acd/api/acd-api.ts` dòng ~114 — copy đúng cách nó dùng `refetchInterval` dạng hàm và
invalidate các nhánh liên quan khi job xong.

**Upload tài liệu là `multipart/form-data`**, không phải JSON — xem `useStartImport` trong `acd-api.ts` để
lấy khuôn `FormData`. **Tải file** dùng `apiDownload` đã có trong `src/lib/api-client.ts`.

### B. Sáu panel dashboard

Ba bước ghi ở đầu `src/app/dashboard/registry.ts` — **đọc comment đó trước**. Tóm lại: viết panel trong
module của nó (`features/<mã>/components/DashboardPanels.tsx`), chuyển dòng `planned` tương ứng sang
`panels` (giữ `id`, `title`, `module`, `functions`; thêm `span` + `Component`; bỏ `description`), chạy
`npm test`.

**Khuôn phải theo:** `src/features/reg/components/DashboardPanels.tsx`. Đó là panel tốt nhất đang có —
học cách nó bọc `/auth/me` qua `<Loaded>`, cách nó nói câu "chưa được phân công" thay vì hiện bảng rỗng,
và cách nó kết thúc bằng `<PanelLink>`.

| Role | `id` | `span` | Function | Trả lời câu hỏi gì | Endpoint |
| --- | --- | --- | --- | --- | --- |
| Admin | `catalogs` | 12 | `FR-EVD-06`, `FR-SCH-01` | Tag minh chứng nào đang dùng, khuôn giờ slot ra sao | `GET /artifact-types` · `GET /slot-templates` |
| PM | `schedule` | 12 | `FR-SCH-05`, `06`, `10` | Mốc nào đang xếp lịch, lần chạy gần nhất ra sao, đã áp dụng/công bố chưa | `GET /terms` → `GET /terms/{id}/rounds` → `GET /rounds/{id}/schedule-runs` |
| Giảng viên | `availability` | 5 | `FR-SCH-03` | Mốc nào đang mở khai lịch rảnh, tôi đã khai mấy slot, hạn khi nào | `GET /rounds/{id}/my-availability` |
| Giảng viên | `my-schedule` | 7 | `FR-SCH-11` | Buổi sắp tới: giờ, phòng, vai của tôi, nhóm nào | `GET /me/schedule` |
| Sinh viên | `evidence` | 7 | `FR-EVD-01`, `04`, `07` | Tag bắt buộc đã nộp đủ chưa, còn bao lâu tới `LockAt`, repository đăng ký chưa | `GET /rounds/{roundId}/teams/{teamId}/submission` · `GET /teams/{teamId}/repository` |
| Sinh viên | `schedule` | 5 | `FR-SCH-04`, `FR-SCH-11` | Nhóm khai đủ slot chưa, buổi bảo vệ khi nào ở đâu | `GET /rounds/{id}/teams/{teamId}/availability` · `GET /me/schedule` |

**Lưới sau khi thêm — phải ra đúng như sau, nếu không `registry.test.ts` fail:**

```
Admin        attention 12 │ accounts 7 + notice 5 │ audit 12 │ catalogs 12
ProgramMgr   next 12      │ chain 7 + frameworks 5 │ schedule 12
Giảng viên   supervised 12│ availability 5 + my-schedule 7
Sinh viên    todo 5 + evidence 7 │ traceability 7 + schedule 5 │ registration 5 + team 7
```

**Dashboard Sinh viên phải ĐỔI THỨ TỰ**, không chỉ thêm vào cuối: `todo`, `evidence`, `traceability`,
`schedule`, `registration`, `team`. Lý do: `evidence` có hạn chót và hậu quả bất biến, nên nó thuộc hàng
đầu cạnh `todo` (việc cần làm), không nằm dưới `team` (thông tin tham khảo).

**Chọn mốc nào để hiện?** Không có endpoint "mốc hiện tại". Luật dùng chung:

- Kỳ: `GET /terms` → kỳ `status === 'Active'`, không có thì kỳ `id` lớn nhất.
- Mốc: `GET /terms/{id}/rounds` → **mốc đầu tiên** theo `sequence` có `status` khớp việc đang hỏi
  (`SlotRegistration` cho panel lịch rảnh; `Submission` cho panel minh chứng; `SlotRegistration` hoặc
  `Scheduling` cho panel xếp lịch của PM). Không có mốc nào khớp → nói một câu, **đừng hiện bảng rỗng**.
- Nhóm của sinh viên: `pickMyTeam` đã export từ `src/features/reg/api/reg-api.ts`.
  ⚠️ **Luật 1 cấm `features/evd` import từ `features/reg`.** Nên: copy 3 dòng logic đó vào module của bạn
  (nó là `[...teams].sort((a,b) => b.termId - a.termId)[0]`), hoặc nếu muốn dùng chung thì chuyển nó
  xuống `src/hooks/` — **và nói rõ việc chuyển đó trong báo cáo** để người review biết.

### C. Năm màn hình

Khuôn khung màn: `<Page>` từ `src/components/common/Page.tsx`, các khu bằng `<Section>`, danh sách
thuộc tính bằng `<Row>` / `<Missing>` / `<StatusTag>` / `<Note>` từ `DataList.tsx`. Xem
`src/features/acd/pages/MilestonePage.tsx` và `src/features/fwk/pages/FrameworkEditorPage.tsx` làm mẫu.

| Màn | Route | Quyền (lớp 1 ở router) | Nội dung |
| --- | --- | --- | --- |
| `SCR-30` | `/me/availability/:roundId` | `Lecturer` | Lưới slot theo ngày, chọn nhiều; **không giới hạn số slot**; hạn chung của mốc; `isOpen === false` thì read-only kèm lý do |
| `SCR-31` | `/me/schedule` | mọi role đã đăng nhập | Danh sách buổi của chính người gọi: ngày giờ, phòng (hoặc link họp), vai, nhóm, thành phần hội đồng. Dùng chung cho giảng viên và sinh viên |
| `SCR-52` | `/team/availability/:roundId` | `Student` | Như `SCR-30` nhưng **đúng `requiredSlotCount`**; chỉ leader ghi, thành viên xem |
| `SCR-53` | `/team/evidence/:roundId` | `Student` | Tag bắt buộc + tag đã nộp, các phiên bản của từng tag, tải lên, tải xuống, `finalize` / `unfinalize`, đếm ngược `LockAt`, badge `Sealed` + `isIncomplete`. Chỉ leader ghi |
| `SCR-54` | `/team/repository` | `Student` | Repository đang hoạt động (có thể `null`), form đăng ký; chỉ leader ghi |

**Phân quyền hai lớp.** Guard role trong `src/app/router/index.tsx` là **lớp 1** (chỉ để không mở màn
chắc chắn bị 403). **Lớp 2 — "phải là leader của chính nhóm này" — màn tự xử**: đọc `isLeader` từ
`assignments.teams` của `/auth/me` để ẩn nút, **và** vẫn phải xử `FORBIDDEN_ASSIGNMENT` khi server trả về.
Ẩn nút là tiện lợi, không phải bảo mật. Mẫu: `PATCH /teams/{id}/description` ở `SCR-51`.

### D. Sửa một lỗi đang sống ở màn đã ship

Module EVD làm `USE_CASES_LOCKED` **xảy ra thật**. Trước đây `UseCaseEditWindow.FindSealedAtAsync` luôn
trả `null` nên mã lỗi này không bao giờ bắn ra. Giờ bộ minh chứng Council 1.1 niêm phong là sổ use case
bị khoá — và `src/features/reg/components/DeclarationsScreen.tsx` (`SCR-51`) **đã ship, chưa xử mã này**.

Việc: thêm `USE_CASES_LOCKED` vào `messages` của chỗ hiện lỗi ở màn đó, với câu nói rõ **vì sao** khoá và
**khi nào** khoá (bộ minh chứng của mốc Hội đồng 1.1 đã niêm phong), không phải câu chung "không có quyền".
Chính `docs/api/evd.md` ghi việc này ở cột *Frontend cần làm* của bảng *Lịch sử phiên bản*.

### E. Route và thanh bên

1. **`src/constants/routes.ts`** — thêm 5 route của việc **C**. Route có tham số viết dạng hàm, theo đúng
   kiểu đang có: `meAvailability: (roundId: number) => `/me/availability/${roundId}``.
2. **`src/app/router/index.tsx`** — thêm 5 entry, đặt dưới `<RequireRole>` đúng role, kèm `handle.title`.
3. **`src/constants/nav.ts`** — có sẵn kiểu `SheetStatus` ba giá trị. Đặt đúng:
   - `'ready'` cho 5 màn ở việc **C** → thanh bên thành link mở được.
   - `'api-only'` cho `SCR-16`, `SCR-24`, `SCR-25`, `SCR-26` → hiện chữ *"Chưa có màn hình"*, không click
     được. **Đúng nghĩa của giá trị này**: backend đã có endpoint, frontend chưa dựng màn.
   - Thêm sheet còn thiếu nếu khu đó chưa có mục tương ứng (ví dụ khu Sinh viên chưa có `SCR-52`, `SCR-54`).
4. `HomePage`, `RoleDashboard`, `AppShell` — **không cần sửa**.

---

## 5. Thứ tự làm

```
A (types + api SCH, EVD)
   └─► B (6 panel)  ──┐
   └─► C (5 màn)    ──┼─► E (route + nav)  ─► D (sửa SCR-51)  ─► §6 kiểm chứng
                      │
             npm test sau mỗi panel
```

Làm **A xong hẳn** trước khi sang B hoặc C — cả hai đều đứng trên nó. B và C độc lập với nhau.
**Commit nhỏ, theo từng việc**, message tiếng Việt nêu mã FR. Đừng dồn thành một commit khổng lồ.

---

## 6. Quy trình tự đánh giá → sửa → chốt

> Phần này chép từ skill `impeccable` (SKILL.md 4.2.2, `craft-floor.md`, `operate.md`, `audit.md`) và đã
> cắt gọn cho đúng loại việc này. Bạn tự chạy, không gọi skill.

### 6.1 Mode của mọi màn trong plan này: **Operate**

Người dùng đang **làm một việc**, không đang được thuyết phục. Nên:

- **Phép thử "product slop"**: người đã quen loại ứng dụng này có tin ngay giao diện, hay phải dừng lại
  ở từng component vì thấy nó hơi lệch? Thất bại của UI nghiệp vụ **không** phải nhạt — mà là **lạ mà
  không có lý do**: nút trang trí quá mức, form control không khớp nhau, animation vô cớ, font display
  ở chỗ đáng ra là label. Chuẩn cần đạt là **quen một cách có chủ ý**. Công cụ phải tan vào công việc.
- **Một họ chữ là đủ.** UI nghiệp vụ không cần cặp display + body.
- **Thang chữ cố định theo `rem`, không fluid.** `clamp()` cho heading không phục vụ UI nghiệp vụ.
- **Màu: Restrained là sàn.** Màu nhấn chỉ cho hành động chính, mục đang chọn, và chỉ báo trạng thái —
  **không cho trang trí**. Trạng thái của dự án này **luôn là chữ** (`StatusTag`), không mã hoá bằng màu.
- **Responsive là cấu trúc**, không phải chữ co giãn: thu sidebar, bảng xuống dạng khác, đổi số cột.
- **Mọi component tương tác có đủ 7 trạng thái**: default, hover, focus, active, disabled, loading, error.
  Đừng ship một nửa.
- **Skeleton khi tải, không spinner giữa nội dung** — `<Skeleton>` đã có trong `Page.tsx`.
- **Empty state dạy người dùng dùng giao diện**, không phải câu "không có gì".
- **Motion 150–250ms, truyền đạt trạng thái, không trang trí.** Không có màn mở trang theo trình tự.
- **Modal là lựa chọn cuối.** Dùng inline / progressive trước. Ngoại lệ hợp lý duy nhất ở plan này: xác
  nhận `finalize` ở `SCR-53`, vì đó là hành động không hoàn tác được.

### 6.2 Sàn chất lượng — kiểm trên kết quả đã build, không phải trên ý định

- **Tương phản**: chữ thường và placeholder ≥ 4.5:1; chữ lớn ≥ 3:1. Trên nền có màu thì chữ phụ nhuộm
  theo sắc độ đó, **không bao giờ xám**.
- **Khoảng cách**: nhóm chặt, phân cách thoáng, **trên heading nhiều hơn dưới heading**. Đọc giá trị
  computed, đừng đoán.
- **Chữ**: body 65–75ch; có bậc thang và bậc độ đậm rõ ràng. **Chạy nội dung thật ở mọi breakpoint và
  sửa những gì tràn.**
- **Trạng thái**: hover, disabled, loading, error, empty — cộng nội dung thật, control chạy được, bố cục
  responsive, focus bằng bàn phím.
- **Bề mặt của trình duyệt**: vùng chọn văn bản, con trỏ nhập, scrollbar, vòng focus, độ lệch gạch chân,
  và **chữ số trong bảng dữ liệu** (dự án đã có class `.figures` — dùng nó cho mọi con số, mã nhóm, giờ).
- **Chữ hiển thị**: control gọi tên hành động của nó; lỗi nêu **vấn đề** và **cách thoát ra**.

**Cấm, không có ngoại lệ trong plan này:**

- **Kicker / eyebrow trên heading.** Heading tự đứng được.
- **Số thứ tự khu** (01 / 02 / 03) trừ khi bản thân thứ tự mang thông tin.
- **Thẻ cùng kích thước gồm icon + heading + text làm cấu trúc trang.** Card là container lười;
  **card lồng card luôn luôn sai**.
- **Khuôn hero-metric**: số to, label nhỏ, số phụ, màu nhấn.
- **Chữ gradient.** Nhấn bằng độ đậm hoặc kích thước.
- **Glass / blur làm trang trí.**
- **`border-left` / `border-right` có màu dày hơn 1px** trên card, mục danh sách, callout, alert.
- **Sparkline, vòng tiến độ, hình chữ nhật bo góc có shadow mềm** đứng thay nội dung.
- **Monospace làm trang phục "kỹ thuật"** thay vì cho code, dữ liệu, số đo.
- **Emoji hoặc ký tự Unicode thay icon.** Dùng Lucide — đã có trong dự án.
- **Màu cứng** (`bg-[#fb923c]`). Token ở `src/styles/globals.css`.

### 6.3 Kiểm chứng theo **vòng có giới hạn**, không phải vòng lặp

Đây là luật chống đốt token. **Build xong hẳn → kiểm MỘT vòng gộp → sửa tất cả trong MỘT lượt → xác
nhận thêm tối đa MỘT vòng → dừng.** Tự QA không giới hạn là làm tệ hơn việc mà bước review làm tốt hơn.

Một "vòng gộp" nghĩa là desktop và mobile **cùng lúc**, mọi màn **cùng lúc**, theme sáng và tối
**cùng lúc** — không phải mỗi lần chụp một màn.

### 6.4 Tự chấm 5 chiều, mỗi chiều 0–4

Chấm **một lần** sau khi build xong, trong vòng kiểm gộp ở §6.3.

| # | Chiều | Kiểm gì |
| --- | --- | --- |
| 1 | **Accessibility** | Tương phản < 4.5:1 · thiếu ARIA role/label/state · focus thấy được, thứ tự tab hợp lý, không bẫy bàn phím · heading đúng thứ bậc, có landmark, `<button>` chứ không `<div>` · input có label, lỗi nói rõ, có dấu bắt buộc · `prefers-reduced-motion` có phương án thay thế giữ được phản hồi trạng thái |
| 2 | **Performance** | Animation vào thuộc tính layout · blur/filter/shadow không giới hạn · `will-change` rải bừa hoặc để lại khi nghỉ · import không dùng · re-render không cần thiết |
| 3 | **Theming** | Màu cứng không qua token · dark mode thiếu biến thể hoặc tương phản kém · dùng sai token · giá trị không đổi khi switch theme |
| 4 | **Responsive** | Width cứng · vùng chạm < 44×44px · tràn ngang ở viewport hẹp · bố cục vỡ khi chữ to lên · thiếu breakpoint |
| 5 | **Implementation integrity** | Lối tắt lặp lại · lệch khỏi design system đang có · nội dung trang trí hoặc gây hiểu sai · cấu trúc có thể thay cho một sản phẩm không liên quan |

Gắn mức cho từng phát hiện: **P0** chặn việc · **P1** nặng hoặc vi phạm WCAG AA · **P2** gây khó, có
đường tránh · **P3** đánh bóng.

**Sửa hết P0 và P1 trong một lượt. P2 sửa nếu rẻ. P3 ghi lại, đừng sửa.** Quá nhiều P3 chỉ tạo nhiễu.

### 6.5 Dừng khi

Tổng ≥ 16/20, **không còn P0 và P1**, và §7 xanh hết. Đừng đánh bóng tiếp.

---

## 7. Lệnh kiểm chứng — phải xanh hết trước khi báo xong

```bash
cd frontend
npm run typecheck      # tsc, không được có lỗi
npm run lint           # ESLint bật rule cần type info — no-floating-promises bắt await bị quên
npm test               # Vitest, gồm registry.test.ts kiểm lưới 12 cột
npm run format:check   # không xanh thì chạy `npm run format` rồi check lại
npm run build          # Vite build thật
```

Rồi chạy app và **thật sự mở từng màn** (`npm run dev`):

| Kiểm | Cách |
| --- | --- |
| 4 dashboard | Đăng nhập bằng tài khoản của từng role; tài khoản nhiều role thì đổi bảng qua tab |
| 5 màn mới | Mở đúng route, với dữ liệu thật của một nhóm và một mốc |
| Trạng thái rỗng | Mốc chưa mở khai lịch rảnh · nhóm chưa nộp tài liệu nào · chưa đăng ký repository |
| Trạng thái lỗi | Tắt backend → mọi panel phải hiện `ProblemNotice` + "Thử lại", **không** hiện "không có gì" |
| Phân quyền | Tài khoản `Student` **không phải leader** → nút ghi phải ẩn, và nếu gọi được thì màn phải hiện đúng câu của `FORBIDDEN_ASSIGNMENT` |
| Theme | Sáng và tối, cả hai |
| Responsive | Rộng và hẹp, cả hai |

**`git status` không được có**: `.env.local`, `dist/`, `playwright-report/`, `node_modules/`.

---

## 8. Hoàn thành và giao lại

Khi xong, viết một báo cáo ngắn (trong message trả lời, không tạo file mới) gồm:

1. **Danh sách file đã thêm / đã sửa**, nhóm theo việc A–E.
2. **Kết quả 5 lệnh ở §7** — dán output thật, không mô tả.
3. **Bảng điểm 5 chiều ở §6.4** kèm tổng, và danh sách P2/P3 còn lại chưa sửa.
4. **Chỗ bạn phải tự quyết** vì tài liệu không nói rõ — nêu rõ đã quyết thế nào và vì sao. Đặc biệt:
   - Đã xử `pickMyTeam` ra sao (copy hay chuyển xuống `src/hooks/`)?
   - Luật chọn "mốc hiện tại" bạn hiện thực có khác §4.B không?
5. **Chỗ bạn nghi tài liệu sai hoặc thiếu** — ghi lại, **đừng tự sửa tài liệu**.
6. **Việc bạn cố ý không làm** và lý do.

**Không** commit sang `develop`. **Không** merge. **Không** tạo branch mới. Để nguyên trên
`UI-UX/Implementation_SCH_EVD_Modules` cho bước review.

### Người review sẽ kiểm gì

Biết trước để không mất một vòng:

| # | Kiểm |
| --- | --- |
| 1 | `git diff develop...HEAD` — có file nào ngoài phạm vi §1 không |
| 2 | Tên field của `types/` khớp **từng chữ** với `docs/api/sch.md` / `evd.md` |
| 3 | `features/sch` và `features/evd` **không** import từ `features/` khác |
| 4 | SCH dùng `apiRequest`, **không** `apiPaged` |
| 5 | Lưới 12 cột của cả 4 dashboard; `registry.test.ts` xanh |
| 6 | Ba mã 403 nói ba câu khác nhau; mọi lỗi bắt theo `code` |
| 7 | Không có hằng số nghiệp vụ hard-code (`NFR-21`) |
| 8 | Không chặn nút Công bố vì thiếu phòng; không chặn xếp lịch vì chưa nộp tài liệu |
| 9 | `isIncomplete` là badge **riêng**, không thay badge `Sealed` |
| 10 | `USE_CASES_LOCKED` đã được xử ở `SCR-51` |
| 11 | Mọi query qua `<Loaded>` hoặc tự hiện lỗi — không panel nào nuốt lỗi thành "không có gì" |
| 12 | `nav.ts`: 5 màn mới `'ready'`, 4 màn PM/Admin `'api-only'` |
