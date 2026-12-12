# Seed local

Dựng dữ liệu mẫu cho máy dev bằng cách **gọi API như người dùng thật** — không ghi thẳng DB, nên mọi luật
nghiệp vụ và `AuditLogs` đều chạy. Không nằm trong backend (nhóm đã cố ý xoá `DemoDataSeeder`, commit `24edb1f`).

## Chạy

1. Điền `appsettings.Development.json` (xem `CLAUDE.md` §0.2). Mật khẩu chung của **mọi** tài khoản seed là
   `Seed:FirstAdminPassword`, nên field đó phải có giá trị.
2. Database phải **trống** (xoá rồi để API dựng lại từ migration). Seed thoát ngay nếu đã có kỳ học.
3. Chạy backend. Muốn seed nhanh (~3 phút thay vì ~12) thì bật job nền chạy mỗi phút:
   ```powershell
   $env:Sealing__IntervalMinutes=1; $env:Triangulation__RecomputeIntervalMinutes=1; $env:Analytics__SnapshotIntervalMinutes=1
   dotnet run --project backend/src/TriAssess.Api
   ```
4. `node tools/seed/seed.mjs` (Node 18+, cần `sqlcmd`). Đổi đích bằng `SEED_API`, `SEED_SQL_SERVER`, `SEED_DB`.
   `sqlcmd` mặc định đăng nhập bằng Windows auth (`-E`). Nếu `ConnectionStrings:Default` dùng SQL login
   (ví dụ `sa`) mà tài khoản Windows của bạn không có quyền trên database đó, khai thêm `SEED_SQL_USER`
   và `SEED_SQL_PASSWORD` — không khai thì seed chết ngay ở chặng 1 với `Login failed for user`.

## Có gì

Kỳ `FA26` (Active) · 4 khung đã publish (khung Council 1.2 là bộ **mẫu**) · chuỗi 5 mốc: Review 1, 2 đã `Closed`, Council 1.1 đang diễn ra, Council 1.2 và 2 đang mở đăng ký slot · 8 giảng viên · 4 nhóm ở 4 điểm khác nhau:

| Nhóm | Điểm dừng | Dùng để thử |
| --- | --- | --- |
| `FA26SE101` (sv101…105, GVHD gv01) | Quyết định đã **Published**, phiên **Completed**, còn 1 action item | Kết quả của sinh viên, action item, thông báo, báo cáo |
| `FA26SE102` (sv201…204, GVHD gv05) | Đã niêm phong, phiên **đang diễn ra**, chưa khoá đánh giá | Vai hội đồng: nhận định, ma trận, khoá, quyết định |
| `FA26SE103` (sv301…303, GVHD gv06) | Mới tải 1/6 tài liệu, chưa chốt | Leader tải thêm + chốt |
| `FA26SE104` (sv401…403, GVHD gv07) | Council 1.1 công bố **Bảo vệ lại** (`rounds.mjs`) | Chuyển hạng mục sang Council 2 |

Tài khoản: `gv01…gv08@fpt.edu.vn`, `svNNN@fpt.edu.vn`, `pm@fpt.edu.vn` (Program Manager), và Admin là `Seed:FirstAdminEmail` (chỉ role Admin). Vai hội đồng của từng
phiên do thuật toán xếp lịch chọn nên có thể đổi giữa các lần chạy — seed in ra ở cuối.

## Các chỗ phải ghi SQL (API không có đường)

Đánh dấu `sql(` trong `seed.mjs`: hồ sơ giảng viên của Admin — Admin mượn ProgramManager tạm rồi bàn giao cho `pm@` (vòng lặp chết kỳ ⇄ PM ⇄ hồ sơ giảng viên), mật khẩu
của tài khoản do import tạo, gỡ role Lecturer khỏi `pm@` (để mọi tài khoản chỉ có **một** role — FE chưa xử lý nhiều role), và dời `LockAt` về quá khứ để job niêm phong bắt ngay.

## Chưa có

Chuyển hạng mục sang Council 2; cấu hình repository GitHub (cần mạng + token). DB đã seed từ trước chỉ thiếu mốc thì chạy `node tools/seed/rounds.mjs`.
