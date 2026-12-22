# TriAssess — Truy vết use case → function (digest)

| | |
| --- | --- |
| Nguồn | `../srs/37-traceability.md` |
| Phiên bản nguồn | — (tài liệu không ghi số phiên bản bên trong) |
| Đồng bộ với | `37-traceability.md` · sha256 `994396edb808cc0be366eca2ebc61bf62a9d1b591f449209be3093d289d96fe4` |

> **Bản tóm tắt tiếng Việt — KHÔNG phải căn cứ.** Nguồn tiếng Anh thắng khi lệch. Nguồn đổi một byte thì `check-sync.sh` báo đỏ và digest này phải viết lại.

## Tám function KHÔNG thuộc use case nào

Mọi use case được **ít nhất một** function hiện thực, và **90 trong 98** function thuộc về một use case. Tám function còn lại **không vẽ thành use case**:

- **Ba function kỹ thuật:** `FR-AUTH-02` (cơ chế token) · `FR-FWK-06` (seeder) · `FR-RPT-04` (thông báo xuyên suốt).
- **Năm function chạy nền của module nền tảng:** `FR-EVD-05` · `FR-TRI-01` · `FR-TRI-10` · `FR-ANL-02` · `FR-ANL-04`. Phần **theo lịch** của `FR-ANL-01` cũng chạy nền.

`FR-TRI-02` và `FR-OBS-09` là **bước tính toán bên trong** use case khác.

## Bảng truy vết

| Use case | Tên | Function (`FR-`) |
| --- | --- | --- |
| `UC-D01` | Đăng nhập và quản lý tài khoản | AUTH-01, AUTH-03…06; USR-04, USR-05 |
| `UC-D02` | Quản lý người dùng và vai | USR-01, USR-03, USR-06 |
| `UC-D03` | Cấu hình system settings | USR-02, USR-05; AI-05; EVD-06; SCH-01 |
| `UC-D04` | Quản lý khung đánh giá | FWK-01…05, FWK-07 |
| `UC-D05` | Import giảng viên và nhóm | ACD-02, ACD-03, ACD-06 |
| `UC-D06` | Cấu hình kỳ và chuỗi mốc | ACD-01, ACD-04, ACD-07, ACD-08, ACD-09 |
| `UC-D07` | Quản lý phòng | SCH-08 |
| `UC-D08` | Đăng ký lịch rảnh | SCH-03, SCH-04 |
| `UC-D09` | Sinh và áp lịch | SCH-02, SCH-05, SCH-06, SCH-09, SCH-10 |
| `UC-D10` | Chỉnh lịch thủ công | SCH-07, SCH-12, SCH-13 |
| `UC-D11` | Xem lịch của mình | SCH-11 |
| `UC-D12` | Soạn và nộp phiên bản đăng ký | REG-02, REG-03 |
| `UC-D13` | Duyệt phiên bản đăng ký và baseline | REG-01, REG-04, REG-05 |
| `UC-D14` | Duy trì khai báo của nhóm | ACD-05; REG-06, REG-08, REG-09; OBS-02 |
| `UC-D15` | Quản lý minh chứng của nhóm | EVD-01, EVD-04, EVD-07, EVD-08 |
| `UC-D17` | Ghi đánh giá Internal | REG-07; OBS-01, OBS-03 (**OBS-09 bên trong**) |
| `UC-D18` | Theo dõi nhóm mình hướng dẫn | REG-10; EVD-02, EVD-03; ANL-01 *(theo yêu cầu)*, ANL-03; TRI-03 |
| `UC-D19` | Xem tiến độ nhóm | REG-10; EVD-02, EVD-03; ANL-03 |
| `UC-D20` | Theo dõi tiến độ và xuất báo cáo | RPT-01, RPT-02, RPT-05; ANL-01 *(theo yêu cầu)*, ANL-03; TRI-03 |
| `UC-D21` | Chạy kiểm AI | AI-01…04 |
| `UC-D23` | Đọc hồ sơ minh chứng | EVD-02, EVD-03 *(chỉ bản đã niêm phong)*; OBS-08; REG-10 |
| `UC-D24` | Điều hành buổi hội đồng | OBS-10, OBS-11; **TRI-02 bên trong** |
| `UC-D25` | Ghi quan sát của hội đồng | OBS-04…07 |
| `UC-D26` | Xử lý xung đột nhận định | TRI-03, TRI-04 (**TRI-02 bên trong**) |
| `UC-D27` | Ra và công bố kết luận | TRI-05…09, TRI-13; REG-09 |
| `UC-D28` | Xem kết quả đã công bố | RPT-03 |
| `UC-D29` | Phản hồi action item | TRI-11 |
| `UC-D30` | Kiểm phản hồi action item | TRI-12 |
| `UC-D31` | Chuyển hạng mục trượt sang Council 2 | TRI-14 |
