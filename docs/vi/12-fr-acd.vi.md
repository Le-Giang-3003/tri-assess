# TriAssess — ACD — Thiết lập học vụ và chuỗi mốc (9 FR) (digest)

| | |
| --- | --- |
| Nguồn | `../srs/12-fr-acd.md` |
| Phiên bản nguồn | — (tài liệu không ghi số phiên bản bên trong) |
| Đồng bộ với | `12-fr-acd.md` · sha256 `1fc58448a08ed13c0895438e4ac453b2bc5741384707f7a0985e77285c124d46` |

> **Bản tóm tắt tiếng Việt — KHÔNG phải căn cứ.** Nguồn tiếng Anh thắng khi lệch. Nguồn đổi một byte thì `check-sync.sh` báo đỏ và digest này phải viết lại.

Module này **khai quy trình của kỳ**. Đổi mốc, thành phần hội đồng hay trọng số OGA là **đổi DỮ LIỆU, không phải deploy lại** (`NFR-21`).

| ID | Function | Actor | Ưu tiên | Yêu cầu và tiêu chí chấp nhận |
| --- | --- | --- | --- | --- |
| `FR-ACD-01` | Quản lý kỳ | PM | **Must** | Quản lý kỳ, kể cả **hạn baseline**.<br>• Ngày bắt đầu và kết thúc **tuỳ chọn**; có đủ hai ngày thì ngày kết thúc **sau** ngày bắt đầu.<br>• **PM đặt và gia hạn** hạn baseline.<br>• **Bật/tắt AI theo kỳ vẫn thuộc về ADM** (`FR-AI-05`) |
| `FR-ACD-02` | Import danh sách nhóm | PM | **Must** | Import danh sách nhóm của kỳ (nhóm, sinh viên, leader, GVHD).<br>• **Idempotent**, khớp theo email, mã SV và mã đề tài; **lỗi báo theo từng dòng và dòng hợp lệ vẫn được import**; giảng viên đã có thì **dùng lại**.<br>• Import lại **cập nhật** tên, ngành, khoá của sinh viên đã có nhưng **không bao giờ đổi email hay mã sinh viên** |
| `FR-ACD-03` | Tạo và sửa nhóm thủ công | PM | *Should* | Tạo và sửa nhóm bằng tay.<br>• **Đúng một leader**; **tối đa hai GVHD**.<br>• Chỉ đổi được thành viên và GVHD khi **mọi mốc của kỳ còn `Draft`** |
| `FR-ACD-04` | Cấu hình mốc | PM | **Must** | Tạo và cấu hình một mốc: loại, chế độ kết luận, khung đánh giá, vai hội đồng, hạn, reviewer policy, luật slot.<br>• Khung **phải `Published` và CÙNG LOẠI MỐC**; mặc định theo cấu hình Fall 2026.<br>• **Chỉ sửa được khi mốc ở `Draft` hoặc `SlotRegistration`**.<br>• Loại mốc có **năm giá trị** (scope review, design review, eligibility, defense, second defense); mốc **second-defense khai MỐC NGUỒN thay cho một khung**.<br>• Mốc khai **thứ tự của nó trong chuỗi** và danh sách tài liệu bắt buộc (**chỉ tag đang hoạt động**) |
| `FR-ACD-05` | Sửa mô tả đề tài | LDR | *Could* | Student Leader sửa mô tả đề tài |
| `FR-ACD-06` | Import danh sách giảng viên | ADM, PM | **Must** | Import danh sách giảng viên.<br>• **Idempotent**; giảng viên thiếu **được báo, KHÔNG BAO GIỜ tự vô hiệu hoá**.<br>• Import lại cập nhật tên và bộ môn nhưng **không bao giờ đổi email hay mã giảng viên** |
| `FR-ACD-07` | Cấu hình thành phần OGA | PM | **Must** | Cấu hình thành phần OGA của kỳ (tên, trọng số, sàn) theo syllabus đang hiệu lực.<br>• Seed từ syllabus; **tổng trọng số = 100**.<br>• **Khoá lại ngay khi kỳ có điểm OGA đầu tiên** |
| `FR-ACD-08` | Đẩy mốc qua vòng đời | PM | **Must** | Đẩy một mốc qua vòng đời.<br>• Thứ tự **BẮT BUỘC** `Draft` → `SlotRegistration` → `Scheduling` → `Submission` → `Reviewing` → `Closed`, **không được nhảy cóc**, cho **cả năm** loại mốc; mọi bước tiến đòi **các mốc trước trong kỳ đã `Closed`**.<br>• `Draft → SlotRegistration` đòi: khung `Published` cùng loại (hoặc **mốc nguồn cùng kỳ** với mốc second-defense), vai hội đồng đã cấu hình, **slot đã sinh**, và hạn đăng ký slot.<br>• `SlotRegistration → Scheduling` khi **PM đóng đợt đăng ký**; **nhóm thiếu slot và giảng viên chưa khai slot nào được liệt kê trước**.<br>• `Scheduling → Submission` **TỰ ĐỘNG khi lịch được công bố** (`FR-SCH-10`), nên **cửa sổ nộp không bao giờ mở trước khi biết lịch**.<br>• `Submission → Reviewing` khi slot sớm nhất bắt đầu, hoặc **sớm hơn do PM**.<br>• `Reviewing → Closed` **chỉ khi mọi buổi `Completed` hoặc `Cancelled` và mọi quyết định `Published`**; không thì **liệt kê thứ còn thiếu**.<br>• **Lùi chỉ có MỘT đường**: `SlotRegistration → Draft`, và **chỉ khi chưa có lịch rảnh nào**. Mốc `Closed` là **chỉ đọc**; **mọi chuyển trạng thái đều được audit** |
| `FR-ACD-09` | Nhân bản chuỗi mốc từ kỳ trước | PM | **Must** | Dựng chuỗi mốc của kỳ mới bằng cách **nhân bản từ một kỳ đã có**, rồi sửa.<br>• **Kỳ đích phải CHƯA có mốc nào**.<br>• **Nhân bản:** mọi mốc (loại, thứ tự, chế độ kết luận, reviewer policy, số slot nhóm cần, số nhóm mỗi council slot, số buổi tối đa mỗi giảng viên, giờ công bố, hạn finalize), vai hội đồng, tài liệu bắt buộc, và **tham chiếu tới CÙNG phiên bản khung `Published`**.<br>• **KHÔNG nhân bản:** ngày và hạn, time slot, lịch rảnh, hội đồng, nhóm và kết quả; **mọi mốc mới bắt đầu ở `Draft` với ngày để trống**.<br>• **Mốc nguồn của mốc second-defense được ánh xạ lại** sang mốc tương ứng của kỳ đích.<br>• PM **giữ phiên bản khung cũ hoặc trỏ sang bản `Published` mới hơn cùng loại**; **khung `Draft` KHÔNG BAO GIỜ được nhân bản**.<br>• Sau khi nhân bản, thêm, bớt và sắp lại thứ tự mốc được; **chấp nhận `NFR-21` là dựng được cả chuỗi 5 mốc Fall 2026 LẪN một chuỗi có số mốc khác, chỉ bằng cấu hình**.<br>• Mỗi lần nhân bản ghi lại kỳ nguồn, kỳ đích, người, thời điểm và các mốc đã tạo, **có audit**. **Không sửa code, không deploy lại** |

## `FR-ACD-09` chi tiết — Nhân bản chuỗi mốc

**Kích hoạt:** PM chọn kỳ nguồn và kỳ đích trên màn *Milestone chain* (`SCR-22`) rồi bắt đầu nhân bản.

**Mục đích:** để chương trình chạy được kỳ sau — kỳ mà **quy chế có thể đã đổi** — **không cần sửa code**: chuỗi được chép rồi sửa **như dữ liệu**.

**Luật kiểm:** kỳ đích **không có mốc nào**. **Chỉ tham chiếu khung `Published`**. Ngày, slot, lịch rảnh, hội đồng, nhóm và kết quả **không được chép**.

**Luồng bình thường:** chép **mọi mốc theo thứ tự**, ánh xạ lại mốc nguồn của mốc second-defense vào kỳ đích, **để trống mọi ngày** và đặt **mọi mốc về `Draft`**. Sau đó PM giữ hoặc nâng phiên bản khung, và thêm/bớt/sắp lại mốc.

**Luồng ngoại lệ:** kỳ đích **đã có mốc** thì **từ chối** (`MSG-ACD-01`). Một khung được tham chiếu **đã bị `Archived`** thì PM **phải trỏ mốc sang một bản `Published`** trước khi đi `Draft → SlotRegistration`.
