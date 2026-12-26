# TriAssess — Actor và hai lớp phân quyền (digest)

| | |
| --- | --- |
| Nguồn | `../srs/02-actors.md` |
| Phiên bản nguồn | — (tài liệu không ghi số phiên bản bên trong) |
| Đồng bộ với | `02-actors.md` · sha256 `2a259bcc864a4153ca4db978703f1ab677edae96a245d082c3e3d67c59396b63` |

> **Bản tóm tắt tiếng Việt — KHÔNG phải căn cứ.** Nguồn tiếng Anh thắng khi lệch. Nguồn đổi một byte thì `check-sync.sh` báo đỏ và digest này phải viết lại.

## Luật nền

TriAssess **tách vai tài khoản khỏi phân công**. *Vai tài khoản* quyết định vào được khu nào của ứng dụng; *phân công* quyết định làm việc với nhóm nào, mốc nào, vai hội đồng nào. **Mọi thao tác kiểm cả hai lớp** (`NFR-05`).

Supervisor, Reviewer, Chair, Secretary và Student Leader là **phân công theo nhóm và theo mốc**, không phải vai tài khoản. Một người giữ nhiều vai được. Tài khoản **chỉ sinh ra bằng import** — không tự đăng ký, không tạo tay (`BR-06`, `BR-20`).

## 9 actor người

| # | Actor | Vai tài khoản / Phân công | Làm gì |
| --- | --- | --- | --- |
| 1 | Administrator | Admin | Vận hành kỹ thuật: import tài khoản và gán vai; cấu hình system settings, mẫu slot, tag tài liệu; bật/tắt AI theo kỳ; tra audit log; xuất báo cáo phân quyền. Admin đầu tiên được seed lúc deploy |
| 2 | Program Manager | ProgramManager (thường kiêm giảng viên) | Điều phối đồ án: cấu hình kỳ, chuỗi mốc, trạng thái mốc; soạn, công bố và đánh phiên bản khung đánh giá + ma trận điểm; cấu hình thành phần OGA; import giảng viên và nhóm; xếp lịch, lập hội đồng, công bố lịch; chuyển nhóm trượt sang Council 2; xuất tổng hợp và dữ liệu nghiên cứu ẩn danh |
| 3 | Lecturer | Lecturer | Giảng viên bất kỳ. **Không có phân công thì chỉ** đăng ký lịch rảnh và xem lịch của mình |
| 4 | Supervisor | Phân công của Lecturer (**tối đa 2 mỗi nhóm**) | Trụ Internal: duyệt phiên bản đăng ký và đặt baseline; xác nhận use case register và bảng đóng góp; ghi đánh giá Internal, điểm danh họp, điểm OGA; chạy kiểm AI rồi xác nhận/bác phát hiện; kiểm phản hồi action item ở Review 1 và 2 |
| 5 | Reviewer | Phân công của Lecturer (vai hội đồng) | Trụ External: đọc minh chứng đã niêm phong; ghi đánh giá External và kết quả demo; kiểm phản hồi action item ở mốc ràng buộc; chấm điểm sinh viên ở mốc bảo vệ |
| 6 | Chair | Phân công của Lecturer (vai hội đồng) | Trụ External: ở Council 1.2 / 2 mở, khoá và đóng lượt; xử lý xung đột; soạn, ký và công bố quyết định cùng các thành viên |
| 7 | Secretary | Phân công của Lecturer (vai hội đồng) | Trụ External: ghi điểm danh, kết quả demo và lỗi **cùng các thành viên khác**; sửa biên bản; ký quyết định cùng các thành viên |
| 8 | Student Leader | Phân công của Student (**đúng một mỗi nhóm**) | Mọi thao tác **ghi** của nhóm: phiên bản đăng ký kèm Record of Changes, use case register, demo workflow, bảng đóng góp, repository, lịch rảnh, upload và finalize tài liệu, phản hồi action item. Thừa kế toàn bộ use case của Student Member |
| 9 | Student Member | Student | Tự khai GitHub username; xem lịch, tài liệu, traceability, analytics của nhóm, quyết định đã công bố và kết quả của mình |

## 5 actor phụ (hệ thống ngoài)

Google OAuth (xác thực bằng tài khoản Google của trường) · GitHub API (commit, pull request, HEAD SHA, quyền repository qua GitHub App) · SonarQube (đo chất lượng mã tại commit đã niêm phong) · LLM Provider (chạy kiểm nhất quán tài liệu ↔ code, sau một interface của ứng dụng) · Email Service (link đặt lại mật khẩu và thông báo quy trình).

## Module KHÔNG phải actor

System Scheduler (job nền), Analytics Engine và AI Assessment Service là **module của nền tảng**. Chúng **không xuất hiện trên use case diagram**; việc của chúng đặc tả ở §3.1.4 (chức năng chạy nền). Hệ thống ngoài mà chúng gọi mới là actor phụ.

## Cây thừa kế

- `User` (trừu tượng) → Administrator · Program Manager · Lecturer · Student Member.
- `Lecturer` → Supervisor · `Council Member` (trừu tượng); `Council Member` → Reviewer · Chair · Secretary.
- `Student Leader` kế thừa `Student Member`, lấy trọn use case của nó.
- **Program Manager KHÔNG kế thừa Lecturer** — hai vai riêng, một người có thể giữ cả hai.
