# `docs/` — tài liệu của TriAssess

Mỗi thư mục có **một** nhiệm vụ. File nằm thẳng ở `docs/` là sai chỗ — xếp vào một trong các thư mục dưới
đây, hoặc nếu không thuộc thư mục nào thì thêm một thư mục mới **và một dòng ở bảng này**.

## Thứ tự ưu tiên khi tài liệu nói khác nhau

`guides/Syllabus_SEP490_FPT.md` → `register/` (phiếu đăng ký v1.2) →
`guides/Capstone_Huong-dan-chuan-bi-Review-va-Hoi-dong_v1.3.md` →
`reports/Report3_Software_Requirement_Specification.md` (SRS) →
`reports/Report4_Software_Design_Document.md` (SDD) → `api/` → `design/` → `archive/` (không dùng làm căn cứ).

## Thư mục

| Thư mục | Nội dung | Ai đọc, khi nào |
| --- | --- | --- |
| `api/` | **Hợp đồng API.** `README.md` (envelope, mã lỗi, phân trang) + một file mỗi module. **Code tham chiếu trực tiếp các đường dẫn này** — đừng đổi tên, đừng di chuyển | Trước khi viết controller hoặc gọi API |
| `srs/` | **SRS tách nhỏ** — 26 file trích nguyên văn từ Report 3, để nạp đúng phần cần vào context thay vì cả SRS. Bắt đầu ở `00-index.md`: nó có bảng "việc đang làm → nạp file nào" | Trước mọi việc liên quan tới yêu cầu |
| `reports/` | **4 báo cáo nộp trường**, bản `.md` và `.docx` đang hiệu lực: Report 1 Project Introduction v1.4, Report 2 Project Management Plan v1.4, Report 3 SRS, Report 4 SDD. `.md` là bản để đọc và grep; `.docx` là bản nộp | Report 3 = nguồn yêu cầu; Report 4 §2 = nguồn thiết kế DB |
| `register/` | **Phiếu đăng ký đề tài v1.2** (`.docx` + `.pdf`) và annex **Functional Requirements v2.0** (98 FR) | Khi tranh luận cái gì in/out of scope |
| `guides/` | Tài liệu của **trường và GVHD**: syllabus SEP490, hướng dẫn chuẩn bị Review và Hội đồng v1.3, student guide Defense 1.1, tài liệu Workflow. `guides/templates/` là **biểu mẫu trống** BM01–BM04 của Review 2 | Khi chuẩn bị một mốc, hoặc cần biết trường yêu cầu gì |
| `design/` | Tài liệu thiết kế **dùng khi code**: `frontend-flows.md` (44 màn hình, route, quyền), `triassess-16-screens-master-prompt.md`, `db-schema-review-2.sql` (schema dump tại Review 2) | Trước khi dựng một màn hình |
| `diagrams/` | 5 file `.drawio`: Conceptual / Logical / Physical ERD, MainFlow, System Architecture | Khi sửa hình cho báo cáo |
| `reviews/` | Một thư mục **mỗi mốc**: biên bản, action item, bản đã nộp. `review-1/` ghi chú Review 1; `review-2/` bản nộp (`SEP490_*.pdf`), BM03, trail và ghi chú | Khi cần biết *vì sao* một yêu cầu tồn tại |
| `notes/` | Ghi chú làm việc **không thuộc mốc nào**: kết quả rà soát, bản nháp prompt. Nội dung ở đây **không phải căn cứ** | Khi cần lần lại một quyết định kỹ thuật |
| `plans/` | Kế hoạch hiện thực theo đợt (`fe-sch-evd-implementation.md`) | Khi bắt đầu một đợt |
| `samples/` | CSV mẫu cho chức năng import | Khi làm hoặc test import |
| `archive/` | **Không dùng làm căn cứ.** Tài liệu dựng trên phiếu đăng ký cũ và các bản đã bị thay thế. Xem bảng ngoại lệ ở `/CLAUDE.md` §1 — vài file ở đây vẫn là nơi duy nhất có một số chi tiết | Chỉ khi `/CLAUDE.md` chỉ đích danh |

## Quy ước

- **`docs/api/` là đường dẫn công khai.** Hơn 40 file `.cs` và `.ts` ghi `docs/api/<module>.md` trong comment.
  Đổi chỗ thư mục này là đổi luôn những comment đó.
- **Bản mới thay bản cũ thì bản cũ vào `archive/`**, không xoá — lịch sử tranh luận với GVHD dựa vào nó.
- **`.docx` và `.md` của cùng một báo cáo phải cùng nội dung.** Sửa `.md` rồi quên xuất lại `.docx` là cách
  nộp sai bản. Khi lệch, `.docx` là bản đã nộp và `.md` là bản đang sửa.
- **File tạm của draw.io** (`.$*.drawio.bkp`, `.$*.drawio.dtmp`) đã nằm trong `.gitignore`; đừng commit.
