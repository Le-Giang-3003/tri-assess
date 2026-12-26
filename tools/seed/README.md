# Seed local

Dựng dữ liệu mẫu cho máy dev bằng cách **gọi API như người dùng thật** — không ghi thẳng DB, nên mọi luật
nghiệp vụ và `AuditLogs` đều chạy. Không nằm trong backend (nhóm đã cố ý xoá `DemoDataSeeder`, commit `24edb1f`).

## Chạy

1. Điền `appsettings.Development.json` (xem `AGENTS.md` §0.2). Mật khẩu chung của **mọi** tài khoản seed là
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

## Tập ba luồng Council 1.1

Dùng **DB dev mới** đã migrate và có Admin, chưa có kỳ học. Giữ DB đang dùng riêng.
Chạy backend Development theo bước 1 và 3 ở trên, bật job niêm phong và tính ma trận.
Kiểm tra SEED_DB và SEED_SQL_SERVER trỏ đúng DB mà API local đang dùng. Script có ghi SQL.
Từ gốc repo, thay bước 4 bằng lệnh sau.

```powershell
node tools/seed/seed.mjs --practice
```

Chế độ này chỉ dựng Council 1.1 trong kỳ FA26, bỏ qua rounds.mjs để giữ nguyên các điểm tập.
Giữ lại log cuối gồm ID phiên, submission và vai hội đồng. Thêm @fpt.edu.vn vào mã tài khoản gv và sv.
Mật khẩu mặc định lấy từ Seed:FirstAdminPassword. Lệnh không có cờ vẫn dựng bộ 5 mốc như trước.

Nếu cần chụp SHA, đặt các biến môi trường SEED_WF1_REPO, SEED_WF2_REPO, SEED_WF3_REPO
dạng owner/name trước khi seed. Mỗi nhóm cần repo khác nhau trong kỳ, backend phải đọc được.
Có thể chỉ đặt một biến. Nếu thiếu repo hoặc GitHub lỗi, kiểm tra cột SHA trong log.
Nhóm WF-01 vẫn có thể liên kết qua UI trước khi đến hạn. WF-02 và WF-03 đã niêm phong khi seed xong.
Dữ liệu mẫu dùng Markdown, ZIP nhỏ và link video minh họa. Muốn thử AI thật cần cấu hình provider,
bật AI cho kỳ và chạy từ tài khoản GVHD trên bộ đã niêm phong. Seed không gọi AI, không tạo finding giả.
Đợi job snapshot nếu muốn xem analytics. Kết quả phụ thuộc repo và dữ liệu thực tế.

### WF-01 · FA26SE103

1. sv301 đăng nhập Leader, gv06 là GVHD. Mở Council 1.1, tải Report5 lần nữa để thấy v2.
2. Finalize khi thiếu Slide, kiểm tra cảnh báo, Unfinalize rồi thêm Slide. Xem Internal bằng gv06.
3. Giữ Draft để thử tự chốt hoặc Finalize lại. Khi sẵn sàng khóa vĩnh viễn bộ mẫu, chạy
   `node tools/seed/seed.mjs --seal-wf1` với cùng cấu hình. Lệnh dời LockAt của đúng bộ 103
   trong kỳ thực hành về quá khứ rồi chờ job. Chạy lại chỉ đọc nếu đã Sealed.
4. Kiểm tra SHA, tag, quyền xem của hội đồng, quyền sửa của Leader và GVHD.
   Đối chiếu FA26SE104 đã tự chốt khi không nộp, IsIncomplete phải bằng true.

### WF-02 · FA26SE102

1. gv05 đã nhập Internal. Dùng một trong ba Reviewer trong log mở phiên Scheduled. Kiểm tra Industry bị ẩn trước khóa.
2. Một Reviewer điểm danh, Reviewer khác ghi demo 4 workflow và kiểm tra 3 use case được chọn từ 20 UC Completed.
   Ghi lỗi và thêm biên bản từ hai tài khoản khác nhau.
3. Nhập External. Để thử Conflict, ghi B1 = 0.5 trong khi nhóm khai hoàn tất 20/20.
   Một Reviewer khóa, kiểm tra Industry và ma trận sau khi job chạy. Xử lý Conflict kèm ghi chú.
   Thử sửa External sau khóa, kiểm tra initial value rồi đóng phiên.

### WF-03 · FA26SE101

1. Phiên đã khóa phán quyết và có biên bản của hai người. Mở Decision, kiểm tra gợi ý nhóm và từng SV.
   C2 được ghi chưa đạt. Dùng mức trần thực tế hiển thị nếu dữ liệu công cụ làm thay đổi gợi ý.
2. Với PassWithRevisions, thử gửi duyệt khi thiếu hạn hoặc action item Mandatory, sau đó nhập đủ.
   Cho một người ký rồi người khác từ chối kèm lý do. Gửi lại và dùng đủ ba tài khoản ký rồi công bố.
3. Dùng sv101 và sv102 kiểm tra quyền xem trước và sau công bố, kết quả cá nhân và action item.
   Dùng pm@fpt.edu.vn để theo dõi cảnh báo. Các nhánh quá hạn cần chờ job và hạn tương ứng.

## Có gì (chế độ mặc định)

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
