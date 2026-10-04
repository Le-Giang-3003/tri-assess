# TriAssess — Yêu cầu chức năng theo Actor

| | |
| --- | --- |
| Mã đề tài | FA26SE121 |
| Tài liệu | Bảng tra cứu — FR phân theo actor |
| Đồng bộ với | `triassess-functional-requirements-v2.3.md` (v2.3 · 2026-10-04) · `triassess-actors-v2.2.md` (v2.2 · 2026-10-04) |
| Phạm vi | **92 FR** · 12 nhóm actor |

> **File này dùng để làm gì?** File FR gốc chia theo **module** (AUTH, EVD, …). File này chia lại
> theo **người dùng trực tiếp** chức năng đó, để mỗi thành viên biết màn hình / API nào phục vụ ai,
> và nên làm cái nào trước. Tiêu chí chấp nhận chi tiết vẫn xem ở file FR gốc.

> **File này không có số phiên bản riêng** — nó là bảng dẫn xuất từ FR và actors. Mỗi lần hai file
> nguồn bump version, chỉ cần cập nhật dòng **Đồng bộ với** ở trên và đối chiếu lại số lượng FR.
> FR v2.2 không thêm bớt hay sửa FR nào (chỉ đổi §7 — quy ước khoá chính `int IDENTITY`), nên
> toàn bộ nội dung dưới đây giữ nguyên so với lần đồng bộ với v2.1.

---

## 1. Cách đọc

**Một FR có nhiều actor thì xuất hiện ở tất cả các actor đó.** Vì vậy tổng số dòng trong file lớn hơn 92.

**Thứ tự ưu tiên** trong mỗi actor, từ trên xuống:

| Mức | Ý nghĩa |
| --- | --- |
| 🔴 **MUST** | Thiếu thì hệ thống không chạy được quy trình — làm trước |
| 🟡 **SHOULD** | Cần cho pilot nhưng có thể lùi lại |
| 🟢 **COULD** | Làm nếu còn thời gian |

**Ký hiệu `(v2.1)`**: FR mới hoặc vừa sửa ở v2.1 — là **đề xuất của nhóm, chưa được GVHD duyệt**.

**Cột "Lưu ý riêng"** chỉ ghi khi actor đó bị giới hạn khác với actor khác trên cùng FR (ví dụ: hội đồng chỉ xem được sau khi khoá đánh giá).

### 1.1 Quan hệ giữa các actor — đọc kỹ trước khi tra

```text
Mọi người dùng đã đăng nhập  →  mục 3 áp dụng cho TẤT CẢ actor bên dưới
├── Administrator (ADM)
├── Program Manager (PM)
├── Lecturer (LEC)               ← mọi giảng viên
│   ├── Supervisor (SUP)         ← GVHD của nhóm   ─┐ cũng làm được FR của LEC
│   └── Thành viên hội đồng (CNC)                   ─┘
│       ├── Reviewer (REV)       ← cũng làm được FR của CNC
│       ├── Chair (CHR)          ← cũng làm được FR của CNC
│       └── Secretary (SEC)      ← cũng làm được FR của CNC
├── Student Member (MEM)
│   └── Student Leader (LDR)     ← làm được mọi FR của MEM (đã liệt kê lại đầy đủ ở mục LDR)
└── Hệ thống (SYS)               ← job nền, Analytics Engine, AI Service — không phải người
```

- `SUP`, `REV`, `CHR`, `SEC`, `LDR` là **phân công theo nhóm và theo mốc**, không phải role tài khoản. Cùng một giảng viên có thể là GVHD của nhóm A và Phản biện của nhóm B → khi code phải kiểm **cả role lẫn phân công** (`NFR-05`).
- Một người có thể giữ nhiều role (ví dụ PM thường cũng là Lecturer).

---

## 2. Tổng quan số lượng

**12 nhóm actor**, tương ứng mục 3 → mục 14.

| Mục | Actor | 🔴 MUST | 🟡 SHOULD | 🟢 COULD | Tổng |
| --- | --- | --- | --- | --- | --- |
| 3 | Mọi người dùng (All) | 3 | 3 | 0 | 6 |
| 4 | Administrator (ADM) | 13 | 2 | 0 | 15 |
| 5 | Program Manager (PM) | 15 | 5 | 0 | 20 |
| 6 | Lecturer (LEC) | 2 | 0 | 0 | 2 |
| 7 | Supervisor (SUP) | 15 | 0 | 0 | 15 |
| 8 | Thành viên hội đồng (CNC) | 15 | 0 | 0 | 15 |
| 9 | Reviewer (REV) — phần riêng | 4 | 0 | 0 | 4 |
| 10 | Secretary (SEC) — phần riêng | 3 | 0 | 0 | 3 |
| 11 | Chair (CHR) — phần riêng | 1 | 0 | 0 | 1 |
| 12 | Student Leader (LDR) | 18 | 0 | 1 | 19 |
| 13 | Student Member (MEM) | 7 | 0 | 0 | 7 |
| 14 | Hệ thống (SYS) | 14 | 2 | 0 | 16 |

---

## 3. Mọi người dùng đã đăng nhập (All)

Áp dụng cho **tất cả** actor là người (ADM, PM, LEC, SUP, CNC, LDR, MEM). Không lặp lại ở các mục sau.

### 🔴 MUST (3)

| FR | Chức năng | Lưu ý riêng |
| --- | --- | --- |
| `FR-AUTH-01` | Đăng nhập bằng Google cho tài khoản đã được cấp | Email chưa được import thì bị từ chối |
| `FR-AUTH-06` | Đăng xuất | |
| `FR-USR-05` | Đọc và xác nhận thông báo xử lý dữ liệu trước lần dùng đầu (và mỗi khi thông báo đổi phiên bản) | Chưa xác nhận thì không vào được trang nào khác. ADM là người soạn — xem mục ADM |

### 🟡 SHOULD (3)

| FR | Chức năng | Lưu ý riêng |
| --- | --- | --- |
| `FR-AUTH-03` | Tạo hoặc đổi mật khẩu dự phòng | |
| `FR-AUTH-04` | Đăng nhập bằng email + mật khẩu | |
| `FR-AUTH-05` | Đặt lại mật khẩu qua link gửi email | Chỉ khi tài khoản đã có mật khẩu |

---

## 4. Administrator (ADM)

Quản trị hệ thống: người dùng, cấu hình, kỳ học, khung đánh giá, danh mục dùng chung.

### 🔴 MUST (13)

| FR | Chức năng | Lưu ý riêng |
| --- | --- | --- |
| `FR-USR-01` | Sửa, vô hiệu hoá người dùng; gán role tài khoản | Không có "tạo user" — tài khoản chỉ đến từ import |
| `FR-USR-03` | Tra cứu audit log | |
| `FR-USR-05` | **Soạn** thông báo xử lý dữ liệu | Người dùng xác nhận — xem mục 3 |
| `FR-ACD-01` | Quản lý kỳ học (gồm hạn chốt baseline) | |
| `FR-ACD-06` | Import danh sách giảng viên | Dùng chung với PM |
| `FR-ACD-07` | Cấu hình các phần điểm OGA của kỳ (tên, trọng số, điểm sàn) | Khoá lại khi kỳ đã có điểm OGA đầu tiên |
| `FR-FWK-01` | Tạo khung đánh giá nháp và định nghĩa các nhận định | |
| `FR-FWK-02` | Khai báo nguồn bằng chứng cho từng nhận định (Internal / External / Industry) | |
| `FR-FWK-04` | Publish khung đánh giá sau khi kiểm tra hợp lệ | Đã publish là chỉ đọc |
| `FR-FWK-05` | Tạo phiên bản mới từ một khung đã có | |
| `FR-SCH-01` | Quản lý khuôn slot trong ngày | |
| `FR-EVD-06` | Quản lý tag tài liệu | Chỉ vô hiệu hoá, không xoá |
| `FR-AI-05` | Bật/tắt AI theo kỳ; hiện dữ liệu nào được gửi cho nhà cung cấp AI | |

### 🟡 SHOULD (2)

| FR | Chức năng | Lưu ý riêng |
| --- | --- | --- |
| `FR-USR-02` | Quản lý cấu hình hệ thống | Không lưu secret trong setting |
| `FR-FWK-03` | Neo nhận định vào tiêu chuẩn / văn bản chính thức | |

---

## 5. Program Manager (PM)

Điều phối kỳ đồ án: import nhóm, cấu hình mốc, xếp lịch, theo dõi tiến độ.

### 🔴 MUST (15)

| FR | Chức năng | Lưu ý riêng |
| --- | --- | --- |
| `FR-ACD-02` | Import danh sách nhóm của kỳ (nhóm, sinh viên, leader, GVHD) | |
| `FR-ACD-04` | Tạo và cấu hình mốc đánh giá (khung, vai trò hội đồng, các hạn, quy tắc slot…) | |
| `FR-ACD-06` | Import danh sách giảng viên | Dùng chung với ADM |
| `FR-ACD-08` (v2.1) | Chuyển trạng thái mốc: Draft → SlotRegistration → … → Closed | Không được nhảy cóc |
| `FR-REG-01` | Tải phiếu đăng ký v1.0 kèm danh sách tính năng | Dùng chung với SUP |
| `FR-SCH-02` | Sinh slot cho các ngày review | |
| `FR-SCH-05` | Chạy xếp lịch tự động pha 1 (lập hội đồng, xếp nhóm vào slot) | |
| `FR-SCH-06` | So sánh các lần chạy xếp lịch và áp dụng một lần | |
| `FR-SCH-07` (v2.1) | Lập hội đồng / xếp nhóm thủ công, điều chỉnh lịch đã áp dụng | |
| `FR-SCH-10` | Công bố lịch và gửi thông báo | |
| `FR-SCH-12` (v2.1) | Huỷ hoặc xếp lại một lượt review | Huỷ bắt buộc có lý do |
| `FR-SCH-13` (v2.1) | Thay một thành viên hội đồng sau khi lịch đã áp dụng | Chỉ khi mọi lượt của hội đồng còn `Scheduled` |
| `FR-ANL-03` (v2.1) | Xem dashboard Analytics (commit, đóng góp, PR, chất lượng code) | |
| `FR-TRI-03` | Xem ma trận triangulation | |
| `FR-RPT-01` | Dashboard tiến độ theo mốc | |

### 🟡 SHOULD (5)

| FR | Chức năng | Lưu ý riêng |
| --- | --- | --- |
| `FR-ACD-03` | Tạo và sửa nhóm thủ công | |
| `FR-SCH-08` | Quản lý phòng | Vô hiệu hoá, không xoá |
| `FR-SCH-09` | Gán phòng tự động (pha 2) hoặc thủ công | |
| `FR-RPT-02` | Xuất file Excel tổng hợp mốc | |
| `FR-RPT-05` | Xuất bộ dữ liệu nghiên cứu ẩn danh | |

---

## 6. Lecturer (LEC)

**Mọi giảng viên**, kể cả khi đang không là GVHD hay thành viên hội đồng. SUP và CNC cũng là giảng viên nên cũng dùng các FR này.

### 🔴 MUST (2)

| FR | Chức năng | Lưu ý riêng |
| --- | --- | --- |
| `FR-SCH-03` | Đăng ký lịch rảnh | |
| `FR-SCH-11` | Xem lịch của mình (vai trò, giờ, phòng, hội đồng) | |

---

## 7. Supervisor — GVHD (SUP)

Giảng viên hướng dẫn của nhóm. Cung cấp trụ bằng chứng **Internal**.

### 🔴 MUST (15)

| FR | Chức năng | Lưu ý riêng |
| --- | --- | --- |
| `FR-REG-01` | Tải phiếu đăng ký v1.0 kèm danh sách tính năng | Dùng chung với PM |
| `FR-REG-04` | Duyệt hoặc trả lại phiên bản phiếu đăng ký | Trả lại bắt buộc có nhận xét |
| `FR-REG-05` | Đánh dấu một phiên bản đã duyệt là baseline | Trước hạn chốt baseline |
| `FR-REG-07` | Xác nhận trạng thái use case của nhóm | |
| `FR-REG-09` | Ghi chú cho phép đổi demo workflow sau khi đã chốt | Việc chốt do SYS làm |
| `FR-REG-10` | Xem ma trận truy vết (tính năng → use case → workflow → kết quả demo) | |
| `FR-EVD-02` | Xem danh sách tài liệu của nhóm, lọc theo tag | GVHD **xem được cả bản nháp** |
| `FR-EVD-03` | Tải xuống tài liệu | |
| `FR-OBS-01` | Ghi đánh giá Internal và xác nhận khai báo của nhóm (gồm tỉ lệ dự họp) | Chỉ trước khi niêm phong |
| `FR-OBS-03` | Nhập điểm OGA Report 1–7 cho từng sinh viên | |
| `FR-AI-01` (v2.1) | Kích hoạt một lần chạy AI trên bộ minh chứng đã niêm phong | Đọc kết quả ngay, không bị giới hạn như hội đồng |
| `FR-AI-04` (v2.1) | Xác nhận hoặc bác bỏ phát hiện của AI | |
| `FR-ANL-03` (v2.1) | Xem dashboard Analytics của nhóm mình hướng dẫn | Xem suốt kỳ (có chủ ý) |
| `FR-TRI-03` | Xem ma trận triangulation | |
| `FR-TRI-12` | Xác nhận hoặc từ chối phản hồi mục cần xử lý của nhóm | **Chỉ ở Review 1/2** (ở 1.1 là Phản biện) |

---

## 8. Thành viên hội đồng — chung (CNC)

**Bất kỳ** thành viên hội đồng nào (Reviewer, Chair, Secretary) của nhóm đang chấm. Cung cấp trụ bằng chứng **External**.

> **Quy tắc quan trọng (`BR-31`).** Trước khi lượt review **khoá đánh giá ban đầu**, hội đồng **không
> được thấy** bằng chứng của công cụ (Analytics, AI, cột Industry). Mục đích: hội đồng tự đánh giá
> trước, không bị công cụ dẫn dắt.

### 🔴 MUST (15)

| FR | Chức năng | Lưu ý riêng |
| --- | --- | --- |
| `FR-REG-10` | Xem ma trận truy vết | |
| `FR-EVD-02` | Xem danh sách tài liệu của nhóm, lọc theo tag | **Chỉ thấy bộ đã niêm phong** |
| `FR-EVD-03` | Tải xuống tài liệu | Chỉ bộ đã niêm phong |
| `FR-OBS-04` | Ghi đánh giá External cho các nhận định ghi tay | |
| `FR-OBS-08` | **Xem** hồ sơ minh chứng trước buổi (hệ thống sinh) | Phần Industry bị che tới khi khoá |
| `FR-OBS-10` (v2.1) | Mở lượt review, khoá đánh giá ban đầu, đóng lượt | Review 1/2: bất kỳ thành viên. **Hội đồng 1.1: chỉ Chair** |
| `FR-AI-01` (v2.1) | Kích hoạt một lần chạy AI | **Chỉ thấy trạng thái run** tới khi khoá đánh giá |
| `FR-AI-04` (v2.1) | Xác nhận hoặc bác bỏ phát hiện của AI | **Chỉ sau khi khoá đánh giá** |
| `FR-ANL-03` (v2.1) | Xem dashboard Analytics của nhóm đang chấm | **Chỉ sau khi khoá đánh giá** |
| `FR-TRI-03` | Xem ma trận triangulation (nhận định × nguồn) | Cột Industry ẩn tới khi khoá |
| `FR-TRI-04` | Xử lý xung đột: chốt giá trị cuối kèm ghi chú | Ở 1.1 bắt buộc trước khi gửi duyệt |
| `FR-TRI-06` (v2.1) | Soạn quyết định (biên bản, kết luận, các mục cần xử lý) | Review 1/2: chỉ biên bản + mục cần xử lý, **không có kết luận** |
| `FR-TRI-07` | Tạo mục cần xử lý (Mandatory / Recommended) | |
| `FR-TRI-08` | Duyệt hoặc từ chối quyết định | Cần **mọi** thành viên duyệt |
| `FR-TRI-09` | Công bố quyết định | |

> `FR-OBS-08` trong file gốc ghi actor là `SYS` (hệ thống sinh hồ sơ). Được thêm vào đây vì hội đồng
> là người **trực tiếp xem** hồ sơ này (`UC-D23`).

---

## 9. Reviewer — Phản biện (REV) · phần riêng

Làm được **mọi FR ở mục 8**, cộng thêm:

### 🔴 MUST (4)

| FR | Chức năng | Lưu ý riêng |
| --- | --- | --- |
| `FR-REG-09` | Ghi chú cho phép đổi demo workflow sau khi đã chốt | Dùng chung với SUP |
| `FR-OBS-05` | Ghi kết quả demo theo workflow / use case, kiểm transaction của 3 use case ngẫu nhiên | Dùng chung với SEC |
| `FR-OBS-06` | Ghi lỗi phát hiện khi demo (mức độ, bước tái hiện, ảnh chụp) | Dùng chung với SEC |
| `FR-TRI-12` | Xác nhận hoặc từ chối phản hồi mục cần xử lý của nhóm | Ở cả 1.1 và Review 1/2 |

---

## 10. Secretary — Thư ký (SEC) · phần riêng

Chỉ có ở Hội đồng 1.1. Làm được **mọi FR ở mục 8**, cộng thêm:

### 🔴 MUST (3)

| FR | Chức năng | Lưu ý riêng |
| --- | --- | --- |
| `FR-OBS-05` | Ghi kết quả demo theo workflow / use case | Dùng chung với REV |
| `FR-OBS-06` | Ghi lỗi phát hiện khi demo (mức độ, bước tái hiện, ảnh chụp) | Dùng chung với REV |
| `FR-OBS-07` | Điểm danh | |

---

## 11. Chair — Chủ tịch (CHR) · phần riêng

Chỉ có ở Hội đồng 1.1. Làm được **mọi FR ở mục 8**, cộng thêm quyền riêng:

### 🔴 MUST (1)

| FR | Chức năng | Lưu ý riêng |
| --- | --- | --- |
| `FR-OBS-10` (v2.1) | Mở lượt, khoá đánh giá ban đầu, đóng lượt | Ở Hội đồng 1.1, **chỉ Chair** được làm ba việc này |

---

## 12. Student Leader (LDR)

Trưởng nhóm — người làm **mọi thao tác ghi** của nhóm (`BR-05`). Đã bao gồm luôn các FR xem của Member.

### 🔴 MUST (18)

| FR | Chức năng | Lưu ý riêng |
| --- | --- | --- |
| `FR-USR-04` | Tự khai GitHub username | |
| `FR-REG-02` | Tạo phiên bản phiếu đăng ký mới, sửa tính năng, viết Record of Changes | Bị chặn khi đã có baseline |
| `FR-REG-03` | Gửi phiên bản phiếu đăng ký cho GVHD | Bắt buộc có file đính kèm |
| `FR-REG-06` | Quản lý sổ use case | |
| `FR-REG-08` | Đăng ký demo workflow | 4–7 workflow |
| `FR-REG-10` | Xem ma trận truy vết của nhóm | |
| `FR-SCH-04` | Đăng ký lịch rảnh cho nhóm | Đúng số slot yêu cầu |
| `FR-SCH-11` | Xem lịch review của nhóm | |
| `FR-EVD-01` | Tải tài liệu lên kèm tag | Trước hạn niêm phong |
| `FR-EVD-02` | Xem danh sách tài liệu, lọc theo tag | |
| `FR-EVD-03` | Tải xuống tài liệu | |
| `FR-EVD-04` | Finalize bộ minh chứng | |
| `FR-EVD-07` | Đăng ký repository GitHub của nhóm | |
| `FR-EVD-08` | Huỷ Finalize | Trước hạn niêm phong |
| `FR-OBS-02` | Khai bảng đóng góp của từng thành viên | Tổng tỉ lệ = 100 |
| `FR-ANL-03` (v2.1) | Xem dashboard Analytics | **Chỉ nhóm mình** |
| `FR-TRI-11` | Phản hồi mục cần xử lý kèm minh chứng | Trước hạn |
| `FR-RPT-03` | Xem quyết định đã công bố, mục cần xử lý, kết quả nhận định | Chỉ sau khi công bố |

### 🟢 COULD (1)

| FR | Chức năng | Lưu ý riêng |
| --- | --- | --- |
| `FR-ACD-05` | Sửa mô tả đề tài | |

---

## 13. Student Member (MEM)

Thành viên nhóm — **chỉ xem**, không ghi gì cho nhóm (trừ GitHub username của chính mình).

### 🔴 MUST (7)

| FR | Chức năng | Lưu ý riêng |
| --- | --- | --- |
| `FR-USR-04` | Tự khai GitHub username | |
| `FR-REG-10` | Xem ma trận truy vết của nhóm | |
| `FR-SCH-11` | Xem lịch review của nhóm | |
| `FR-EVD-02` | Xem danh sách tài liệu, lọc theo tag | |
| `FR-EVD-03` | Tải xuống tài liệu | |
| `FR-ANL-03` (v2.1) | Xem dashboard Analytics | **Chỉ nhóm mình** |
| `FR-RPT-03` | Xem quyết định đã công bố và kết quả | Chỉ sau khi công bố; chỉ thấy kết luận của nhóm và **của chính mình** |

---

## 14. Hệ thống (SYS)

Không có người bấm — job nền, Analytics Engine, AI Assessment Service, seeder.

### 🔴 MUST (14)

| FR | Chức năng | Lưu ý riêng |
| --- | --- | --- |
| `FR-AUTH-02` | Cấp access token ngắn hạn, xoay vòng refresh token | |
| `FR-FWK-06` | Seed sẵn khung đánh giá cho Review 1, Review 2, Hội đồng 1.1 | Database seeder. Khung 1.1 ở `triassess-database-design.md` §5; khung Review 1 và Review 2 ở `triassess-review-1-2.md` §2–§5. Cả ba seed được; còn chờ GVHD duyệt bộ 11 + 13 nhận định |
| `FR-REG-09` | Tự chốt danh sách demo workflow khi quyết định Review 2 được công bố | |
| `FR-EVD-05` | Niêm phong bộ minh chứng của mọi nhóm tại `LockAt` | Job mỗi 5 phút, idempotent |
| `FR-OBS-08` | Sinh hồ sơ minh chứng cho hội đồng sau khi niêm phong | |
| `FR-OBS-09` | Tính điều kiện cá nhân (A3, S1, S2) và cảnh báo sớm | |
| `FR-AI-02` | Chạy các kiểm tra AI, lưu kết quả kèm lý do và vị trí minh chứng | |
| `FR-AI-03` | Báo phát hiện của AI (mâu thuẫn, rủi ro, khuyến nghị) | |
| `FR-ANL-01` | Đồng bộ commit và pull request từ GitHub | Mỗi 6 giờ và theo yêu cầu |
| `FR-ANL-02` | Chụp snapshot GitHub / SonarQube / coverage lúc niêm phong | |
| `FR-TRI-01` | Dẫn xuất quan sát từ dữ liệu có cấu trúc và từ công cụ | |
| `FR-TRI-02` | Tính kết quả nhận định bằng thuật toán TRI-2 | |
| `FR-TRI-05` | Tính kết luận gợi ý cho nhóm và từng sinh viên | Chỉ ở Hội đồng 1.1 |
| `FR-TRI-10` | Theo dõi hạn chỉnh sửa tại `RevisionDueAt` | |

### 🟡 SHOULD (2)

| FR | Chức năng | Lưu ý riêng |
| --- | --- | --- |
| `FR-ANL-04` | Gửi cảnh báo sớm cho GVHD và nhóm trước mỗi mốc | |
| `FR-RPT-04` | Thông báo trong ứng dụng cho các sự kiện chính | |

---

## 15. Đối chiếu đủ 92 FR

Mỗi FR dưới đây xuất hiện ở ít nhất một actor phía trên.

| Module | FR | Actor |
| --- | --- | --- |
| AUTH (6) | `01` `03` `04` `05` `06` · `02` | All · SYS |
| USR (5) | `01` `02` `03` · `04` · `05` | ADM · LDR, MEM · All + ADM |
| ACD (8) | `01` `07` · `02` `03` `04` `08` · `05` · `06` | ADM · PM · LDR · ADM, PM |
| REG (10) | `01` · `02` `03` `06` `08` · `04` `05` `07` · `09` · `10` | PM, SUP · LDR · SUP · SYS, SUP, REV · SUP, CNC, LDR, MEM |
| FWK (6) | `01`–`05` · `06` | ADM · SYS |
| SCH (13) | `01` · `02` `05`–`10` `12` `13` · `03` · `04` · `11` | ADM · PM · LEC · LDR · LEC, LDR, MEM |
| EVD (8) | `01` `04` `07` `08` · `02` `03` · `05` · `06` | LDR · LDR, MEM, SUP, CNC · SYS · ADM |
| OBS (10) | `01` `03` · `02` · `04` `10` · `05` `06` · `07` · `08` · `09` | SUP · LDR · CNC (`10`: CHR ở 1.1) · REV, SEC · SEC · SYS, CNC · SYS |
| AI (5) | `01` `04` · `02` `03` · `05` | SUP, CNC · SYS · ADM |
| ANL (4) | `01` `02` `04` · `03` | SYS · SUP, PM, CNC, LDR, MEM |
| TRI (12) | `01` `02` `05` `10` · `03` · `04` `06`–`09` · `11` · `12` | SYS · SUP, CNC, PM · CNC · LDR · REV, SUP |
| RPT (5) | `01` `02` `05` · `03` · `04` | PM · LDR, MEM · SYS |
