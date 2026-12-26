# TriAssess — 44 màn hình, mô tả và phân quyền (digest)

| | |
| --- | --- |
| Nguồn | `../srs/04-screens.md` |
| Phiên bản nguồn | — (tài liệu không ghi số phiên bản bên trong) |
| Đồng bộ với | `04-screens.md` · sha256 `124292698af09c3b5c4f5d8422f6d58d7356b42503a75d728325ad69e8f54842` |

> **Bản tóm tắt tiếng Việt — KHÔNG phải căn cứ.** Nguồn tiếng Anh thắng khi lệch. Nguồn đổi một byte thì `check-sync.sh` báo đỏ và digest này phải viết lại.

## Luồng màn hình

Màn hình xếp theo **khu**. Sau đăng nhập, **mọi** người đi qua màn thông báo xử lý dữ liệu rồi tới home dashboard, nội dung tuỳ vai tài khoản. Mỗi màn có **mã vĩnh viễn** `SCR-nn`.

| Khu | Màn hình |
| --- | --- |
| Chung | `SCR-01` Sign in → `SCR-02` Thông báo xử lý dữ liệu (**chặn**) → `SCR-03` Home; `SCR-04` Tài khoản, `SCR-05` Thông báo |
| Admin | `SCR-10` Người dùng & vai → `SCR-11` Chi tiết; `SCR-12` Báo cáo phân quyền; `SCR-13` Audit log; `SCR-14` System settings; `SCR-16` Tag tài liệu & mẫu slot |
| Program Manager | `SCR-15` Kỳ & OGA; `SCR-17` Danh sách khung → `SCR-18` Soạn khung → `SCR-19` Lịch sử tiêu chí; `SCR-20` Import; `SCR-21` Nhóm; `SCR-22` Chuỗi mốc → `SCR-23` Cấu hình mốc; `SCR-24` Phòng; `SCR-25` Lượt xếp lịch → `SCR-26` Bảng lịch; `SCR-27` Tiến độ; `SCR-28` Xuất; `SCR-29` Chuyển sang Council 2 |
| Lecturer | `SCR-30` Lịch rảnh; `SCR-31` Lịch của tôi. **Supervisor:** `SCR-32` → `SCR-33`…`SCR-36`. **Council:** `SCR-40` Buổi của tôi → `SCR-41` Hồ sơ minh chứng → `SCR-42` Workspace buổi hội đồng |
| Student | `SCR-50`…`SCR-58` |

### Hai luật điều hướng do BACKEND ép, không chỉ UI

1. **`SCR-02` là màn chặn.** Mọi request trừ đăng nhập và chính màn thông báo đều **bị từ chối** tới khi người dùng xác nhận phiên bản hiện hành (`BR-38`). Phiên bản mới **chặn lại** ngay khi có hiệu lực.
2. **`SCR-42` chạy trọn buổi 45 phút trên MỘT trang** (`NFR-16`): điểm danh, demo, lỗi, đánh giá, biên bản, khoá, ma trận tam giác hoá, xử lý xung đột, điểm và quyết định đều là **tab của cùng một màn**.

## Mô tả 44 màn hình

**Chung (5):** `SCR-01` đăng nhập Google cho tài khoản đã cấp, mật khẩu dự phòng và đặt lại (mở rộng) · `SCR-02` hiện thông báo hiện hành, ghi xác nhận **theo từng phiên bản**, kèm đồng ý nghiên cứu tuỳ chọn · `SCR-03` landing theo vai · `SCR-04` mật khẩu dự phòng, khai GitHub username, đổi đồng ý nghiên cứu · `SCR-05` thông báo trong ứng dụng.

**Quản trị (6):** `SCR-10` tìm theo từ khoá, vai, trạng thái, GitHub username; cấp/thu Admin và ProgramManager · `SCR-11` sửa hồ sơ, cấp lại mật khẩu, vô hiệu hoá/kích hoạt lại, quản vai, **gỡ GitHub username bị chiếm**, liệt kê phân công đang hoạt động · `SCR-12` ai giữ vai và phân công nào, **kèm kiểm xung đột**, xuất Excel/CSV · `SCR-13` tra audit log theo người dùng, loại entity, bản ghi, hành động, khoảng thời gian (**tối đa 31 ngày**), có giá trị cũ/mới · `SCR-14` soạn phiên bản thông báo và **xem ai chưa xác nhận**, bật/tắt AI theo kỳ · `SCR-16` tag tài liệu (**chỉ vô hiệu hoá**) và mẫu slot ngày.

**Cấu hình chương trình (8):** `SCR-15` kỳ + hạn baseline, thành phần OGA kèm trọng số và sàn · `SCR-17` danh sách khung theo loại mốc và trạng thái, công bố, tạo phiên bản mới · `SCR-18` sửa nhận định, nguồn minh chứng, tham chiếu chuẩn, thành phần điểm **của bản nháp** · `SCR-19` lịch sử phiên bản **chỉ đọc**, so hai bản, mốc và quyết định đã dùng từng bản · `SCR-20` upload danh sách giảng viên và nhóm, **báo lỗi từng dòng** · `SCR-21` xem nhóm, tạo/sửa tay (mở rộng) · `SCR-22` xem và sắp thứ tự mốc, **nhân bản chuỗi từ kỳ trước** · `SCR-23` cấu hình một mốc và đẩy nó qua vòng đời.

**Xếp lịch (3):** `SCR-24` thêm/vô hiệu hoá phòng (mở rộng) · `SCR-25` sinh slot, chạy solver, **giải thích lượt chạy bất khả thi**, so sánh, áp một lượt, gán phòng, công bố · `SCR-26` lập và chỉnh hội đồng thủ công, huỷ/dời buổi, thay thành viên.

**Theo dõi (3):** `SCR-27` slot, bộ minh chứng, quan sát, xung đột, quyết định và kết luận của một mốc + analytics + ma trận · `SCR-28` xuất tổng hợp mốc và bộ dữ liệu nghiên cứu ẩn danh (mở rộng) · `SCR-29` nhóm/sinh viên có hạng mục trượt phải sang Council 2, lọc theo lý do, **chuyển kèm chuỗi minh chứng**.

**Giảng viên & GVHD (7):** `SCR-30` chọn slot rảnh trước hạn chung · `SCR-31` lịch của mình (sinh viên cũng dùng) · `SCR-32` danh sách nhóm hướng dẫn kèm **cảnh báo đủ điều kiện cá nhân** · `SCR-33` duyệt/trả phiên bản đăng ký, đánh dấu baseline (PM nạp bản 1.0) · `SCR-34` xác nhận trạng thái use case và bảng đóng góp · `SCR-35` ghi đánh giá Internal, điểm danh họp, nhập điểm OGA — **chỉ đọc sau khi niêm phong** · `SCR-36` analytics repository và cảnh báo sớm suốt kỳ.

**Hội đồng (3):** `SCR-40` các buổi mình là thành viên · `SCR-41` tài liệu đã niêm phong, traceability, tỉ lệ use case, đóng góp so với commit, timeline commit, quan sát dẫn xuất — **phần Industry ẩn tới khi khoá** · `SCR-42` tám tab: Điểm danh · Demo · Lỗi · Đánh giá · Biên bản · Ma trận tam giác hoá · Điểm · Quyết định, kèm lượt chạy AI và phát hiện.

**Nhóm (9):** `SCR-50` phiên bản đăng ký (Leader ghi, Member xem) · `SCR-51` mô tả đề tài, use case register, demo workflow, bảng đóng góp · `SCR-52` Leader chọn **đúng** số slot của nhóm · `SCR-53` upload tài liệu có tag, xem/tải từng phiên bản, finalize và bỏ finalize, **cảnh báo thiếu tag bắt buộc** · `SCR-54` đăng ký repository và kiểm quyền GitHub App · `SCR-55` traceability baseline feature → use case → workflow → kết quả demo, và feature **chưa có use case hoàn thành**, có xuất · `SCR-56` phân bố commit theo tuần, đóng góp thực so với khai, pull request được review, xu hướng chất lượng và coverage · `SCR-57` quyết định đã công bố, action item, kết quả nhận định, kết luận/điểm của mình · `SCR-58` phản hồi action item kèm minh chứng (Leader ghi, Member xem).

## Phân quyền màn hình

Ký hiệu: **X** xem và thao tác · **R** chỉ đọc · *trống* không truy cập · **E** vai tài khoản `Lecturer` **một mình là chưa đủ** — màn đòi **phân công** Supervisor hoặc vai hội đồng cho đúng nhóm và đúng mốc. Cột **CNC** là thành viên hội đồng **của chính nhóm và mốc đang xét**; `BR-02` bảo đảm người đó **không phải GVHD** của nhóm.

### Bốn điều kiện truy cập A–D

| | Điều kiện |
| --- | --- |
| **A** | Thành viên hội đồng **chỉ** thấy minh chứng **đã niêm phong tại `LockAt`** (`BR-24`); GVHD thấy cả bản nháp |
| **B** | Minh chứng **Industry** (quan sát, kết quả và phát hiện AI, dashboard analytics) **ẩn** với thành viên hội đồng tới khi **đánh giá ban đầu của buổi bị khoá** (`BR-31`). **Backend KHÔNG được trả về**; chỉ ẩn ở UI là **một lỗi** (`NFR-05`) |
| **C** | Sinh viên thấy quyết định, kết quả nhận định và action item **chỉ sau khi công bố**, và chỉ thấy kết luận của nhóm cùng kết luận/điểm **của chính mình** (`BR-23`, `BR-35`) |
| **D** | Đánh giá Internal thành **chỉ đọc** ngay khi bộ minh chứng được niêm phong (`BR-40`) |

### Bảng Screen Authorization

| Màn hình | ADM | PM | LEC | SUP | CNC | LDR | MEM |
| --- | --- | --- | --- | --- | --- | --- | --- |
| `SCR-01`…`SCR-05` (chung) | X | X | X | X | X | X | X |
| `SCR-10` · `SCR-11` · `SCR-12` · `SCR-13` · `SCR-14` · `SCR-16` | X | | | | | | |
| `SCR-15` · `SCR-17` · `SCR-18` · `SCR-21` · `SCR-22` · `SCR-23` · `SCR-24` · `SCR-25` · `SCR-26` · `SCR-27` · `SCR-28` · `SCR-29` | | X | | | | | |
| `SCR-19` Lịch sử tiêu chí | | R | | R | R | | |
| `SCR-20` Import | X *(giảng viên)* | X | | | | | |
| `SCR-30` Lịch rảnh | | | X | X | X | | |
| `SCR-31` Lịch của tôi | | | X | X | X | X | X |
| `SCR-32` Nhóm hướng dẫn | | | E | X | | | |
| `SCR-33` Đăng ký & baseline | | X *(v1.0)* | E | X | | R | R |
| `SCR-34` Xác nhận khai báo | | R | E | X | R | | |
| `SCR-35` Internal & OGA | | | E | **X (D)** | | | |
| `SCR-36` Analytics (GVHD) | | X | E | X | | | |
| `SCR-40` Buổi hội đồng | | | E | | X | | |
| `SCR-41` Hồ sơ minh chứng | | | E | R | **X (A, B)** | | |
| `SCR-42` Workspace buổi | | R *(ma trận)* | E | R *(ma trận)* | **X (B)** | | |
| `SCR-50` Đăng ký (nhóm) | | R | | R | | X | R |
| `SCR-51` Khai báo | | R | | R | R | X | R |
| `SCR-52` Slot của nhóm | | R | | | | X | R |
| `SCR-53` Tài liệu & finalize | | | | R *(nháp)* | **R (A)** | X | R |
| `SCR-54` Repository | | R | | R | R | X | R |
| `SCR-55` Traceability | | R | | R | R | X | X |
| `SCR-56` Analytics nhóm | | X | | X | **R (B)** | X *(nhóm mình)* | X *(nhóm mình)* |
| `SCR-57` Kết quả đã công bố | | X | | X | X | **X (C)** | **X (C)** |
| `SCR-58` Action item | | R | | X *(Review 1/2)* | X *(mốc ràng buộc)* | X | R |

## Cùng màn, cùng người, khác quyền trước và sau khi khoá

| Màn / dữ liệu | Trước khi khoá | Sau khi khoá |
| --- | --- | --- |
| `SCR-42` tab Đánh giá | Ghi đánh giá External | **Sửa được, nhưng giá trị ban đầu được giữ và ghi chú là BẮT BUỘC** |
| `SCR-42` Ma trận tam giác hoá | **Ẩn cột Industry** | Hiện đủ ba cột |
| `SCR-42` Kết quả AI | **Chỉ thấy trạng thái** lượt chạy (Queued · Running · Succeeded · Failed) | Đọc được kết quả nhận định và phát hiện; xác nhận hoặc bác được |
| `SCR-56` Analytics của nhóm đang xét | **Từ chối truy cập** | Xem đầy đủ |
| `SCR-41` Phần Industry của hồ sơ | **Ẩn** | Hiện |
