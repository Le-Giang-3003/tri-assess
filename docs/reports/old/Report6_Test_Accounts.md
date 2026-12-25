# Tài khoản để chụp màn hình Report 6

Tài khoản do `node tools/seed/seed.mjs` tạo (nguồn: `tools/seed/seed.mjs`, dòng 71–76 và 103–105).
**Mật khẩu chung của mọi tài khoản** = giá trị `Seed:FirstAdminPassword` trong `backend/src/TriAssess.Api/appsettings.Development.json`.

> DB local đã seed xong ngày 10/12/2026: 25 tài khoản (1 Admin, 1 Program Manager, 8 giảng viên, 15 sinh viên).

## Admin

| Email | Ghi chú |
| --- | --- |
| giá trị `Seed:FirstAdminEmail` | Chỉ role Admin |

## Program Manager

| Email | Ghi chú |
| --- | --- |
| `pm@fpt.edu.vn` | Chỉ role Program Manager (seed gỡ role Lecturer) |

## Giảng viên

| Email | Tên | GVHD của nhóm |
| --- | --- | --- |
| `gv01@fpt.edu.vn` | Giang Vien 1 | `FA26SE101` |
| `gv02@fpt.edu.vn` | Giang Vien 2 | — |
| `gv03@fpt.edu.vn` | Giang Vien 3 | — |
| `gv04@fpt.edu.vn` | Giang Vien 4 | — |
| `gv05@fpt.edu.vn` | Giang Vien 5 | `FA26SE102` |
| `gv06@fpt.edu.vn` | Giang Vien 6 | `FA26SE103` |
| `gv07@fpt.edu.vn` | Giang Vien 7 | `FA26SE104` |
| `gv08@fpt.edu.vn` | Giang Vien 8 | — |

**Vai hội đồng (Chair / Secretary / Reviewer)** do thuật toán xếp lịch chọn nên **đổi mỗi lần seed** — xem phần tóm tắt cuối output của seed và chép vào đây:

| Nhóm | Phiên # | Chair | Secretary | Reviewer |
| --- | --- | --- | --- | --- |
| `FA26SE101` | 1 | `gv02@fpt.edu.vn` | `gv03@fpt.edu.vn` | `gv04@fpt.edu.vn` |
| `FA26SE102` | 2 | `gv01@fpt.edu.vn` | `gv06@fpt.edu.vn` | `gv07@fpt.edu.vn` |
| `FA26SE103` | 3 | `gv05@fpt.edu.vn` | `gv08@fpt.edu.vn` | `gv01@fpt.edu.vn` |
| `FA26SE104` | 4 | `gv02@fpt.edu.vn` | `gv03@fpt.edu.vn` | `gv04@fpt.edu.vn` |

*(Phiên của mốc Council 1.1, lần seed ngày 10/12/2026. Trạng thái: phiên 1 và 4 **Completed**, đã khoá; phiên 2 **InProgress**, chưa khoá; phiên 3 **Scheduled**.)*

## Sinh viên (leader là người đầu tiên của mỗi nhóm)

| Nhóm | Đề tài | Leader | Thành viên | Trạng thái sau seed |
| --- | --- | --- | --- | --- |
| `FA26SE101` | StockWise RFID Warehouse | `sv101@fpt.edu.vn` | `sv102`, `sv103`, `sv104`, `sv105` | Quyết định đã **Published**, phiên **Completed**, còn 1 action item |
| `FA26SE102` | CampusMeet Room Booking | `sv201@fpt.edu.vn` | `sv202`, `sv203`, `sv204` | Đã niêm phong, phiên **đang diễn ra**, chưa khoá đánh giá |
| `FA26SE103` | HealthTrack Wellness App | `sv301@fpt.edu.vn` | `sv302`, `sv303` | Mới tải 1/6 tài liệu, chưa chốt |
| `FA26SE104` | LabBooking Platform | `sv401@fpt.edu.vn` | `sv402`, `sv403` | Council 1.1 công bố **Bảo vệ lại** |

Mọi thành viên đều có email dạng `svNNN@fpt.edu.vn`.

## Màn privacy notice (Figure 6.3.2)

Seed **tự xác nhận thông báo** cho mọi tài khoản nó đăng nhập (`seed.mjs` dòng 53), nên sau seed không còn tài khoản nào hiện màn này.
Muốn chụp thì xoá bản xác nhận của một tài khoản rồi đăng nhập lại (chạy trên database `TriAssess`):

```sql
DELETE a FROM PrivacyNoticeAcknowledgements a JOIN Users u ON u.Id = a.UserId
WHERE u.Email = 'sv303@fpt.edu.vn';
```

Chạy lại câu này mỗi lần cần chụp lại.
