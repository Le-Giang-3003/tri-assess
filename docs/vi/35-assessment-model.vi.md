# TriAssess — Mô hình đánh giá, chuỗi mốc, ba khoá (digest)

| | |
| --- | --- |
| Nguồn | `../srs/35-assessment-model.md` |
| Phiên bản nguồn | — (tài liệu không ghi số phiên bản bên trong) |
| Đồng bộ với | `35-assessment-model.md` · sha256 `76b959b036e4ff91a4644f90424a8a067daf7cba20806a3af0364576cd7116f2` |

> **Bản tóm tắt tiếng Việt — KHÔNG phải căn cứ.** Nguồn tiếng Anh thắng khi lệch. Nguồn đổi một byte thì `check-sync.sh` báo đỏ và digest này phải viết lại.

## Loại mốc và chế độ kết luận

Mỗi mốc tự khai **loại** (đánh giá cái gì) và **chế độ kết luận** (kết quả sinh ra thế nào). **Handler đọc chế độ kết luận**, nên một mốc tư vấn mới ở kỳ sau **không cần sửa code**.

| Loại mốc | Mốc Fall 2026 | Chế độ kết luận | Đầu ra |
| --- | --- | --- | --- |
| Scope review | Review 1 | `None` | Biên bản + action item; **không có kết luận** (`BR-27`) |
| Design review | Review 2 | `None` | Biên bản, action item, **danh sách demo workflow đã đóng băng** |
| Eligibility committee | Council 1.1 | **Claim ceiling** | Kết luận gợi ý = **mức trần xấu nhất** của các nhận định (`BR-28`); hội đồng chọn **bằng hoặc xấu hơn** |
| Defense committee | Council 1.2 | **Score matrix** | Bảng điểm và kết quả cuối (`FR-TRI-13`) |
| Second defense | Council 2 | **Lấy theo mốc nguồn** (claim ceiling nếu từ Council 1.1, score matrix nếu từ Council 1.2) | Kết quả cuối cho hạng mục được chuyển sang, chấm theo **tiêu chí của mốc nguồn** (`FR-TRI-14`); **không có khung riêng** |

## Quy trình chung của MỌI mốc

| Bước | Trạng thái mốc | Việc | Function |
| --- | --- | --- | --- |
| 0. Cấu hình | `Draft` | Khung, vai hội đồng, tài liệu bắt buộc, hạn; sinh slot | ACD-04, ACD-09, SCH-02 |
| 1. Xếp lịch | `SlotRegistration` → `Scheduling` | Lịch rảnh, xếp lịch, áp một lượt, công bố | SCH-03…10 |
| 2. Nộp và niêm phong | `Submission` | Upload và finalize; **niêm phong tại `LockAt` cùng commit**; thiếu tài liệu thì niêm phong **incomplete** | EVD-01…05, EVD-08; OBS-08 |
| 3. Ghi đánh giá | `Reviewing` | GVHD ghi đánh giá Internal **trước khi niêm phong**; hội đồng mở buổi, ghi điểm danh, demo, lỗi, đánh giá External và biên bản | OBS-01…07, OBS-10, OBS-11 |
| 4. **Khoá, rồi mới lộ minh chứng công cụ** | `Reviewing` | Khoá đánh giá → **chụp lại giá trị ban đầu** → lộ Industry, tính TRI-2 | OBS-10; TRI-01, TRI-02; AI-01…04; ANL-03 |
| 5. Xử lý xung đột | `Reviewing` | Ma trận; chốt giá trị cuối kèm ghi chú (**bắt buộc ở mốc ràng buộc**) | TRI-03, TRI-04 |
| 6. Duyệt và công bố | `Reviewing` → `Closed` | Soạn, ký, công bố; action item; chấm điểm ở mốc bảo vệ; chuyển sang mốc sau | TRI-05…09, TRI-13, TRI-14; REG-09 |

## Chuỗi mốc Fall 2026

| Mốc | Đầu vào | Tiêu chí (khung) | Hội đồng | Reviewer policy |
| --- | --- | --- | --- | --- |
| Review 1 | Phiếu đăng ký, Report 1–2, repository, GitHub username | Phạm vi rõ, khả thi, repository đã khai: `SE-REVIEW-1 v1` (`R1-01`…`R1-12`) | 2 Reviewer | `Free` |
| Review 2 | SRS, SDD, use case register, phản hồi action item | Thiết kế khớp yêu cầu, hạng mục đã đóng, xác nhận sở hữu mã: `SE-REVIEW-2 v1` (`R2-01`…`R2-13`) | 2 Reviewer | `KeepAtLeastOne` |
| Council 1.1 | Bộ minh chứng đã niêm phong kèm commit | **25 nhận định**: bắt buộc `A1`–`A3`, phạm vi `B1`–`B5`, bộ nộp `C1a`–`C5`, theo sinh viên `S1`–`S2`, kỹ thuật `TC1`–`TC9`: `SE-COMMITTEE-1.1 v1` | 3 Reviewer | `AllNew` |
| Council 1.2 | Hồ sơ tổng hợp của nhóm | Ma trận điểm đã cấu hình; **từng thành viên chấm từng sinh viên**: `SE-DEFENSE-1.2 v1` | 1 Chair, 1 Secretary, 3 Reviewer | `Free` *(đề xuất)* |
| Council 2 | Hạng mục trượt **kèm chuỗi minh chứng** | **Tiêu chí của mốc đã trượt** | 1 Chair, 1 Secretary, 3 Reviewer | `KeepAtLeastOne` *(đề xuất)* |

## Kết quả mang giữa các mốc

| Từ | Sang | Mang theo gì |
| --- | --- | --- |
| Review 1 | Review 2 | Action item kèm phản hồi của nhóm và kết quả kiểm; **mỗi dòng Record of Changes nối với action item đã gây ra nó**; giữ **ít nhất một** reviewer của Review 1 |
| Review 2 | Council 1.1 | **Danh sách demo workflow đóng băng** chậm nhất lúc công bố quyết định Review 2; feature bắt buộc **là feature của các use case trong workflow đã đóng băng** |
| Review 1–2 | Council 1.1 | Use case register, bảng đóng góp, **điểm OGA của Report 1–6** |
| Council 1.1 | Council 1.2 | Nhóm `Pass`, hoặc `PassWithRevisions` **đã theo dõi sửa `Completed`**; kết luận của từng sinh viên (**sinh viên `Redo` KHÔNG vào Council 1.2**) |
| Council 1.1, 1.2 | Council 2 | Hạng mục trượt **kèm chuỗi minh chứng và phiên bản khung đã dùng** |
| Mọi mốc | Mốc và kỳ sau | **Phiên bản khung mà mỗi quyết định đã dùng**, để kết quả cũ vẫn giải thích được |

**Thứ tự kết luận từ tốt tới xấu:** `Pass` → `PassWithRevisions` → `RetakeDefense2` → `Redo`.

- Nhóm `PassWithRevisions` ở Council 1.1 đi qua **theo dõi sửa**: `Completed` → vào Council 1.2; `Failed` → thành `Redo`.
- `RetakeDefense2` ở Council 1.1 **hoặc** Council 1.2 → **Council 2**.
- `Redo` nghĩa là **không bảo vệ trong kỳ này**.

## Ba khoá

| Khoá | Thời điểm | Ai bị khoá khỏi cái gì | Quy tắc |
| --- | --- | --- | --- |
| **1. Niêm phong** | `LockAt` của nhóm | Nhóm **không đổi được tài liệu hay commit được đánh giá** | `BR-18`, `BR-19` |
| **2. Trụ Internal** | Ngay lúc niêm phong | GVHD **không sửa được đánh giá Internal nữa** | `BR-40` |
| **3. Đánh giá ban đầu** | Lúc khoá đánh giá của buổi | **Trước:** hội đồng **không thấy** minh chứng Industry. **Sau:** thấy hết, nhưng **mọi lần sửa đều giữ lại giá trị ban đầu** | `BR-31` |

> **Khoá 2 và khoá 3 chạy ngược chiều nhau vì cùng một mục đích:** không ai chỉnh được trụ của chính mình **sau khi đã nhìn thấy trụ khác**.

Chấm điểm Council 1.2 cũng **chỉ bắt đầu sau khoá 3**. Chính những **giá trị ban đầu chụp tại khoá 3** là thứ câu hỏi nghiên cứu **RQ2** đo: **bao nhiêu nhận định, và theo chiều nào**, kết luận thay đổi khi minh chứng analytics và AI được lộ ra.
