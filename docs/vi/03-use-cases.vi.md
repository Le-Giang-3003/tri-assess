# TriAssess — Mô hình use case (29 UC) (digest)

| | |
| --- | --- |
| Nguồn | `../srs/03-use-cases.md` |
| Phiên bản nguồn | — (tài liệu không ghi số phiên bản bên trong) |
| Đồng bộ với | `03-use-cases.md` · sha256 `2bbc46b163a0fe6d351ae0b7c0fb90f59f4c300b7c430959fbbf16b9a75275cb` |

> **Bản tóm tắt tiếng Việt — KHÔNG phải căn cứ.** Nguồn tiếng Anh thắng khi lệch. Nguồn đổi một byte thì `check-sync.sh` báo đỏ và digest này phải viết lại.

## Cách vẽ

**29 use case** ở mức mục tiêu người dùng, vẽ thành **một sơ đồ tổng quan + sáu sơ đồ nhóm** (A–F) cho dễ đọc. Mã use case là **vĩnh viễn, không dùng lại**; `UC-D16` và `UC-D22` **đã nghỉ hưu** vì actor chính cũ của chúng là module nền tảng.

Bốn luật vẽ áp cho mọi sơ đồ:

1. Mỗi sơ đồ có **ghi chú** nói Supervisor, Reviewer, Chair, Secretary là **phân công**, không phải vai tài khoản.
2. **Program Manager không vẽ** như chuyên biệt hoá của Lecturer.
3. System Scheduler, Analytics Engine, AI Assessment Service **không vẽ như actor**; actor phụ phi người vẽ bằng hình chữ nhật gắn stereotype «actor» (UML 2.5.1).
4. Đăng nhập là **tiền điều kiện**, không phải quan hệ «include» từ mọi use case tới `UC-D01`.

## Nhóm A — Truy cập & quản trị

| ID | Use case | Actor |
| --- | --- | --- |
| `UC-D01` | Đăng nhập và quản lý tài khoản — Google OAuth, xác nhận thông báo xử lý dữ liệu, đồng ý nghiên cứu (tuỳ chọn), khai GitHub username, mật khẩu dự phòng, đăng xuất | Mọi actor |
| `UC-D02` | Quản lý người dùng và vai — tìm, vô hiệu hoá, kích hoạt lại; cấp/thu vai Admin và ProgramManager; tra audit log; xuất báo cáo phân quyền kèm kiểm xung đột | ADM |
| `UC-D03` | Cấu hình system settings — phiên bản thông báo xử lý dữ liệu, bật/tắt AI theo kỳ, tag tài liệu, mẫu slot ngày | ADM |
| `UC-D04` | Quản lý khung đánh giá — tạo bản nháp theo loại mốc, định nghĩa nhận định và nguồn minh chứng, neo vào chuẩn, khai thành phần điểm cho mốc bảo vệ, công bố, tạo phiên bản mới, xem lịch sử tiêu chí và khác biệt giữa các bản | PM |

## Nhóm B — Thiết lập học vụ & xếp lịch

| ID | Use case | Actor |
| --- | --- | --- |
| `UC-D05` | Import giảng viên và nhóm — **idempotent**, báo lỗi từng dòng; tạo/sửa nhóm thủ công | PM; ADM (chỉ giảng viên) |
| `UC-D06` | Cấu hình kỳ và chuỗi mốc — hạn baseline, thành phần OGA, từng mốc (loại, thứ tự, tài liệu bắt buộc, phiên bản khung, vai hội đồng, hạn, reviewer policy, luật slot), vòng đời mốc, **nhân bản chuỗi mốc** từ kỳ trước | PM |
| `UC-D07` | Quản lý phòng — thêm và vô hiệu hoá (**phòng không bao giờ bị xoá**) | PM |
| `UC-D08` | Đăng ký lịch rảnh — giảng viên khai bao nhiêu slot cũng được; Student Leader khai **đúng** số slot của nhóm **trong một transaction**, trước hạn chung. Đặc tả `UC-01` | LEC, LDR |
| `UC-D09` | Sinh và áp lịch — sinh slot, chạy solver pha 1 (hội đồng đủ vai, xếp nhóm vào slot), so sánh các lượt chạy, áp một lượt (tính `LockAt`), chạy pha 2 gán phòng, **công bố lịch → mở cửa sổ nộp**. Đặc tả `UC-02` | PM; Email |
| `UC-D10` | Chỉnh lịch thủ công — lập hội đồng và xếp nhóm bằng tay, huỷ/dời một buổi kèm lý do, thay thành viên hội đồng kèm lý do, tất cả qua **cùng một constraint validator**. Mở rộng `UC-D09` | PM; Email |
| `UC-D11` | Xem lịch của mình | LEC, MEM |

## Nhóm C — Phạm vi, khai báo & minh chứng

| ID | Use case | Actor |
| --- | --- | --- |
| `UC-D12` | Soạn và nộp phiên bản đăng ký — tạo bản mới từ bản trước, sửa feature, viết Record of Changes **nối với action item**, nộp kèm file. Đặc tả `UC-03` | LDR |
| `UC-D13` | Duyệt phiên bản đăng ký và baseline — nạp bản 1.0, duyệt/trả lại kèm nhận xét, đánh dấu **một** bản đã duyệt làm baseline trước hạn | SUP; PM (chỉ bản 1.0) |
| `UC-D14` | Duy trì khai báo của nhóm — mô tả đề tài, use case register, demo workflow, bảng đóng góp. Danh sách demo workflow **đóng băng khi quyết định Review 2 được công bố**; sửa sau đó cần ghi chú của SUP hoặc REV | LDR; SUP, REV (sau đóng băng) |
| `UC-D15` | Quản lý minh chứng của nhóm — đăng ký repository qua GitHub App, upload tài liệu có tag, finalize/bỏ finalize trước `LockAt`. Tại `LockAt` nền tảng **niêm phong cùng commit được đánh giá**. Đặc tả `UC-04` | LDR; GitHub |

## Nhóm D — Theo dõi & minh chứng Industry

| ID | Use case | Actor |
| --- | --- | --- |
| `UC-D17` | Ghi đánh giá Internal — xác nhận trạng thái use case, ghi đánh giá Internal kèm điểm danh họp, xác nhận khai báo, nhập điểm OGA; **đủ điều kiện cá nhân được tính trong chính use case này** | SUP |
| `UC-D18` | Theo dõi nhóm mình hướng dẫn — traceability, tài liệu **kể cả bản nháp**, dashboard analytics (đồng bộ theo yêu cầu), ma trận tam giác hoá | SUP; GitHub, SonarQube |
| `UC-D19` | Xem tiến độ nhóm — traceability, tài liệu, dashboard analytics của nhóm | MEM |
| `UC-D20` | Theo dõi tiến độ và xuất báo cáo — dashboard tiến độ mốc, analytics, ma trận tam giác hoá; xuất tổng hợp mốc và **bộ dữ liệu nghiên cứu ẩn danh** | PM; GitHub, SonarQube |
| `UC-D21` | Chạy kiểm AI — kích hoạt trên bộ minh chứng đã niêm phong, đọc kết quả và phát hiện, xác nhận/bác. **Hội đồng chỉ đọc kết quả sau khi đánh giá của buổi bị khoá.** Đặc tả `UC-06` | SUP, CNC; LLM |

## Nhóm E — Buổi hội đồng

| ID | Use case | Actor |
| --- | --- | --- |
| `UC-D23` | Đọc hồ sơ minh chứng trước buổi — tài liệu đã niêm phong, hồ sơ dựng sau niêm phong, traceability. **Phần Industry vẫn ẩn tới khi đánh giá bị khoá** | CNC |
| `UC-D24` | Điều hành buổi — mở buổi, **viết biên bản đồng thời** với các thành viên khác, **khoá đánh giá ban đầu** (lộ minh chứng công cụ + tính kết quả nhận định), đóng buổi. Include `UC-D26`. Đặc tả `UC-05` | CNC (Chair ở Council 1.1 / 1.2 / 2) |
| `UC-D25` | Ghi quan sát của hội đồng — đánh giá External, kết quả demo theo từng workflow và use case (**kể cả ba use case bốc ngẫu nhiên**), lỗi kèm mức nghiêm trọng, điểm danh. Đặc tả `UC-05` | CNC (REV và SEC cho demo, lỗi, điểm danh) |
| `UC-D26` | Xử lý xung đột nhận định — xem ma trận *nhận định × nguồn*, chốt giá trị cuối kèm ghi chú cho từng xung đột. Đặc tả `UC-05` | CNC |

## Nhóm F — Quyết định & theo dõi sau

| ID | Use case | Actor |
| --- | --- | --- |
| `UC-D27` | Ra và công bố kết luận — xem kết luận gợi ý (mốc đủ điều kiện) hoặc chấm sinh viên theo ma trận điểm (mốc bảo vệ), soạn quyết định kèm biên bản và action item, **mọi thành viên ký**, công bố. Công bố quyết định Review 2 **đóng băng demo workflow**. Đặc tả `UC-07` | CNC; Email |
| `UC-D28` | Xem kết quả đã công bố — quyết định, action item, kết quả nhận định, kết luận/điểm của chính mình. Mở rộng `UC-D27` | MEM |
| `UC-D29` | Phản hồi action item — nộp phản hồi kèm minh chứng trước hạn. Đặc tả `UC-08` | LDR |
| `UC-D30` | Kiểm phản hồi action item — duyệt hoặc từ chối; **từ chối bắt buộc có ghi chú**. Đặc tả `UC-08` | REV; SUP (Review 1 và 2) |
| `UC-D31` | Chuyển hạng mục trượt sang Council 2 — chuyển nhận định/thành phần điểm trượt của nhóm hoặc của một sinh viên **kèm chuỗi minh chứng**. Đặc tả `UC-08` | PM; Email |

**Tám** use case có đặc tả chi tiết (`UC-01`…`UC-08`), viết thành đặc tả function ở §3.5, 3.7, 3.8, 3.9, 3.10 và 3.12. Ánh xạ use case → function ở Phụ lục §5.6.
