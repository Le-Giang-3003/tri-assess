# `docs/` — tài liệu của TriAssess

Mỗi thư mục có **một** nhiệm vụ. File nằm thẳng ở `docs/` là sai chỗ — xếp vào một trong các thư mục dưới
đây, hoặc nếu không thuộc thư mục nào thì thêm một thư mục mới **và một dòng ở bảng này**.

## Thứ tự ưu tiên khi tài liệu nói khác nhau

`guides/Syllabus_SEP490_FPT.md` → `register/` (phiếu đăng ký v1.2) →
`guides/Capstone_Huong-dan-chuan-bi-Review-va-Hoi-dong_v1.3.md` →
Report 3 (SRS — `srs/` và bản nộp v1.1; hai bản lệch thì **v1.1 thắng**, trừ các chỗ ghi ở đầu `srs/00-index.md`) → `api/` →
`reports/Report4_Software_Design_Document_v1.1.docx` §2 (SDD — thiết kế DB) → `design/` →
`archive/` (không dùng làm căn cứ).

**Dãy này phải trùng `/AGENTS.md` §1** — sửa một chỗ thì sửa cả hai. `api/` đứng trước Report 4 vì nó được
cập nhật *từ code* trong cùng PR, nhưng hai nguồn gần như không chồng phạm vi: `api/` quyết **hợp đồng HTTP**
(tên field, mã lỗi, status), Report 4 §2 quyết **thiết kế dữ liệu** (bảng, cột, khoá nghiệp vụ, index), và
**bảng đã migrate thì migration thắng cả hai**.

## Thư mục

| Thư mục | Nội dung | Ai đọc, khi nào |
| --- | --- | --- |
| `api/` | **Hợp đồng API.** `README.md` (envelope, mã lỗi, phân trang) + một file mỗi module. **Code tham chiếu trực tiếp các đường dẫn này** — đừng đổi tên, đừng di chuyển | Trước khi viết controller hoặc gọi API |
| `srs/` | **SRS tách nhỏ** — 26 file trích từ Report 3 bản 29/10/2026 (`reports/old/`), quy tắc đã sửa theo v1.1 ngày 26/12/2026, để nạp đúng phần cần vào context thay vì cả SRS. Bắt đầu ở `00-index.md`: nó có bảng "việc đang làm → nạp file nào" | Trước mọi việc liên quan tới yêu cầu |
| `vi/` | **Digest tiếng Việt của `srs/`** — 26 file `<base>.vi.md`, mỗi file tóm tắt **đúng một** nguồn tiếng Anh cùng base name. **Để hiểu nhanh, KHÔNG phải căn cứ**: nguồn tiếng Anh thắng khi lệch. Mỗi digest ghi `sha256` của nguồn, và `/check-sync.sh` báo đỏ khi nguồn đổi mà digest chưa viết lại | Khi cần nắm nhanh một phần SRS bằng tiếng Việt |
| `reports/` | **Báo cáo nộp trường** đang hiệu lực: Report 1 Project Introduction v1.5, Report 2 Project Management Plan v1.6.1, Report 3 SRS v1.1, Report 4 SDD v1.1 — **cả bốn chỉ có `.docx`**. `old/` giữ bản trước: Report 3 và 4 có bản `.md` để grep (nguồn của `srs/`, và Report 4 §2.4 với danh sách 47 quy tắc *(app)*), cùng Report 5 Test, Report 6 User Guides, Report 7 Final — **ba báo cáo này chưa có bản mới thay**. Link ảnh `media/…image*.png` trong `.md` **chết** vì thư mục `media/` không commit; hình xem ở `diagrams/`. `backend-audit-2026-12-11*` là báo cáo rà soát, không phải bản nộp | Report 3 = bản nộp của yêu cầu; Report 4 §2 = nguồn thiết kế DB |
| `register/` | **Phiếu đăng ký đề tài v1.2** (`.docx` + `.pdf`) và annex **Functional Requirements v2.0** (98 FR) | Khi tranh luận cái gì in/out of scope |
| `guides/` | Tài liệu của **trường và GVHD**: syllabus SEP490, hướng dẫn chuẩn bị Review và Hội đồng v1.3, student guide Defense 1.1, tài liệu Workflow. `guides/templates/` là **biểu mẫu trống** BM01–BM04 của Review 2 | Khi chuẩn bị một mốc, hoặc cần biết trường yêu cầu gì |
| `design/` | Tài liệu thiết kế **dùng khi code**: `module-deep-dive.md` (**giải thích sâu 8 module ACD · REG · FWK · EVD · OBS · ANL · AI · TRI theo WHAT/WHY/WHO/WHEN/WHERE/HOW** — khái niệm nền, entity + properties, workflow xuyên module; để HIỂU, **không** dùng làm căn cứ), `frontend-flows.md` (44 màn hình, route, quyền), `db-schema-review-2.sql` (schema dump tại Review 2), và `triassess-16-screens-master-prompt.md` — **prompt sinh prototype, không phải spec**: palette cam đào của nó đã bị `/DESIGN.md` v2 (action graphite + ba màu nguồn) thay, đối chiếu mã màn ở phụ lục của `frontend-flows.md` | Trước khi dựng một màn hình |
| `diagrams/` | Hình đang dùng trong Report 2, 3 và 4: `.png` và nguồn `.drawio`, tên bắt đầu bằng `Report<n>_` (ERD, use case, screen flow, class, sequence, state, activity, kiến trúc, deployment). `old/` giữ 5 hình cũ | Khi sửa hình cho báo cáo |
| `flows/` | Bản đồ luồng dạng trang HTML tự chứa: `auth-flow-map.html` (module AUTH) | Khi cần hiểu một luồng xuyên frontend và backend |
| `reviews/` | Một thư mục **mỗi mốc**: biên bản, action item, bản đã nộp. `review-1/` ghi chú Review 1; `review-2/` bản nộp (`SEP490_*.pdf`), BM03, trail và ghi chú | Khi cần biết *vì sao* một yêu cầu tồn tại |
| `notes/` | Ghi chú làm việc **không thuộc mốc nào**: kết quả rà soát, bản nháp prompt. Nội dung ở đây **không phải căn cứ** | Khi cần lần lại một quyết định kỹ thuật |
| `plans/` | Kế hoạch hiện thực theo đợt (`fe-sch-evd-implementation.md`) và **test plan thủ công của backend** (`be-manual-test-plan.md` — 217 endpoint, thứ tự test 12 đợt, bảng lỗi → cách sửa). Hai bộ phủ theo endpoint chạy **song song**: `postman-test-plan.md` + `postman/` (222 request, một request một endpoint) và `apidog-test-plan.md` + `apidog/` (1 394 ca, mỗi endpoint tách thành happy path · 401 · ba mã 403 · 400 · 404 · từng mã lỗi riêng; bảng ca ở `apidog/waves/*.md`, **và phần việc chia cho 5 thành viên ở `apidog/members/*.md`**). Cả hai **được sinh ra** từ `postman/spec/*.json` | Khi bắt đầu một đợt, hoặc khi test tay trên Swagger / Postman / ApiDog |
| `ops/` | **Vận hành.** `deployment.md` — runbook deploy hai môi trường production (`main` → api.triassess.id.vn) và staging (`develop` → api-staging.triassess.id.vn): DNS tại Mắt Bão, biến môi trường của MonsterASP, GitHub Actions, Vercel một project hai nhánh, checklist lần đầu 30 bước, bảng triệu chứng → cách sửa | Khi deploy, hoặc khi staging / production hỏng |
| `samples/` | CSV mẫu cho chức năng import | Khi làm hoặc test import |
| **`dev-only-crud-endpoints.md`** | ⚠ **File lẻ, không phải thư mục — PHẢI GỠ TRƯỚC KHI NỘP.** Liệt kê bộ công cụ CRUD thô `/api/v1/dev/*` (thư mục `backend/src/TriAssess.Api/DevTools/`) thêm ngày 2026-12-11 để test tay, **ngoài đặc tả**: 10 action + một nút dev ở frontend, checklist gỡ 8 bước, và bảng CRUD mà API thật thiếu | Khi test tay, và **trước mỗi lần nộp** |
| `archive/` | **Không dùng làm căn cứ.** Tài liệu dựng trên phiếu đăng ký cũ và các bản đã bị thay thế. Xem bảng ngoại lệ ở `/AGENTS.md` §1 — vài file ở đây vẫn là nơi duy nhất có một số chi tiết | Chỉ khi `/AGENTS.md` chỉ đích danh |

## Quy ước

- **`docs/api/` là đường dẫn công khai.** **169 file** `.cs` / `.ts` / `.tsx` ghi `docs/api/<module>.md` trong comment, và 171 comment nữa còn ghi `api doc §x` theo bản một-file cũ (tra ở `api/README.md` §3).
  Đổi chỗ thư mục này là đổi luôn những comment đó.
- **Bản mới thay bản cũ thì bản cũ vào `archive/`**, không xoá — lịch sử tranh luận với GVHD dựa vào nó.
- **Tên file có phiên bản:** nguồn tiếng Anh `docs/<base>-v<X.Y>.md`, digest tiếng Việt `docs/vi/<base>-v<X.Y>.vi.md`.
  Hai file một cặp **phải cùng base name và cùng phiên bản**. **Phiên bản ghi BÊN TRONG tài liệu tiếng Anh là
  căn cứ** — không tự đặt, không tự tăng; tài liệu **không ghi phiên bản thì giữ nguyên tên** và chỉ báo lại
  (cả 26 file `srs/` đang ở diện này, nên không file nào mang `-v<X.Y>`).
  **Chỉ giữ phiên bản hiện tại của mỗi tài liệu trong `srs/` và `vi/`** — lịch sử nằm ở git và `archive/`.
  Đổi phiên bản một tài liệu tiếng Anh thì **trong CÙNG một thay đổi**: `git mv` nguồn và digest, viết lại
  digest, cập nhật mọi tham chiếu theo tên file, rồi chạy `./check-sync.sh --write-hashes`.
- **`.docx` và `.md` của cùng một báo cáo phải cùng nội dung.** Sửa `.md` rồi quên xuất lại `.docx` là cách
  nộp sai bản. Khi lệch, `.docx` là bản đã nộp và `.md` là bản đang sửa.
  **Report 1–4 bản hiện hành chỉ có `.docx`** (từ 2026-12-25), nên sửa thẳng trong Word. Hai file `.md` ở
  `reports/old/` thuộc bản trước — đừng sửa chúng để cập nhật bản nộp.
- **Bốn file `.md` ở gốc repo không thuộc `docs/`** nên không có trong bảng trên: `README.md` (giới
  thiệu), `PRODUCT.md`, `DESIGN.md` (design system v2 **đang chạy**) và `AGENTS.md`. Bảng §1 của
  `/AGENTS.md` liệt kê chúng; đừng chuyển chúng vào `docs/`, công cụ và hook đang trỏ vào đường dẫn gốc.
- **File tạm của draw.io** (`.$*.drawio.bkp`, `.$*.drawio.dtmp`) đã nằm trong `.gitignore`; đừng commit.
