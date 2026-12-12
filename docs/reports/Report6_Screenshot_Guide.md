# Hướng dẫn chụp màn hình cho Report 6

Mỗi hình trong `Report6_Software_User_Guides.md` có một ô `![](media/Report6_Software_User_Guides/fig-x.y.z.png)`.
Chụp xong thì **lưu đúng tên file đó** vào `docs/reports/media/Report6_Software_User_Guides/` (thư mục `media/` không commit),
hoặc dán thẳng vào bản `.docx` ngay dưới chú thích *Figure* tương ứng.

---

## 0. Chuẩn bị (làm một lần)

1. **Database trống**: xoá DB `TriAssess` (SSMS → Delete, tick *Close existing connections*) để API dựng lại từ migration.
2. `appsettings.Development.json` phải có `Seed:FirstAdminEmail` và `Seed:FirstAdminPassword` (mật khẩu này dùng chung cho **mọi** tài khoản seed).
3. Chạy backend với job nền mỗi phút (seed nhanh ~3 phút):

```powershell
$env:Sealing__IntervalMinutes=1; $env:Triangulation__RecomputeIntervalMinutes=1; $env:Analytics__SnapshotIntervalMinutes=1; dotnet run --project backend/src/TriAssess.Api --launch-profile https
```

4. Terminal khác, ở gốc repo:

```powershell
node tools/seed/seed.mjs
```

   Cuối output seed in ra **số phiên và vai Chair / Secretary / Reviewer của từng nhóm** — chép lại, vì vai do thuật toán xếp lịch chọn và đổi giữa các lần chạy. **Chụp luôn output này cho Figure 6.2.5.**

5. Frontend: `cd frontend; npm run dev` → mở `http://localhost:5173`.

### Tài khoản dùng để chụp

| Vai | Email | Dùng cho |
| --- | --- | --- |
| Admin | `Seed:FirstAdminEmail` của bạn | Workflow 2 |
| Program Manager | `pm@fpt.edu.vn` | Workflow 3, 4, 8 |
| GVHD nhóm 101 | `gv01@fpt.edu.vn` | Workflow 6 |
| GVHD nhóm 103 | `gv06@fpt.edu.vn` | Workflow 6 (nhóm **chưa niêm phong** → nhận định còn sửa được) |
| Hội đồng nhóm 102 | Chair/Secretary/Reviewer theo output seed | Workflow 7 (phiên **đang diễn ra, chưa khoá**) |
| Hội đồng nhóm 101 | Chair theo output seed | Workflow 7 sau khoá + quyết định đã công bố |
| Leader nhóm 101 | `sv101@fpt.edu.vn` | Workflow 8 (kết quả, action item) |
| Leader nhóm 103 | `sv301@fpt.edu.vn` | Workflow 5 (mới tải 1/6 tài liệu, chưa chốt) |
| Leader nhóm 104 | `sv401@fpt.edu.vn` | Kết quả *Bảo vệ lại* |

Mật khẩu: giá trị `Seed:FirstAdminPassword`. Đăng nhập bằng ô email + mật khẩu, không cần Google.

### Quy tắc chụp

- Trình duyệt Chrome, cửa sổ **1920×1080**, zoom 100%, không có thanh bookmark; chụp **cả cửa sổ trang** (Win + Shift + S → chế độ cửa sổ), không chụp taskbar.
- Chụp ở **light theme** cho dễ in (đổi trong menu tài khoản nếu đang dark).
- Đóng DevTools, tắt các thông báo toast trước khi bấm chụp (trừ khi hình đó cần toast).
- Ảnh nào có email thật của bạn (Admin) thì làm mờ hoặc che trước khi nộp.
- Khi chụp một **hộp thoại xác nhận** (chốt minh chứng, khoá đánh giá…): mở hộp thoại, chụp, rồi bấm **Huỷ** nếu bước đó chưa cần làm thật — các thao tác này **không đảo ngược được**.

---

## 1. Installation (Figure 6.2.x)

| Hình | Chụp gì | Cách làm |
| --- | --- | --- |
| 6.2.1 | Lệnh clone | PowerShell ở thư mục cha, gõ `git clone https://github.com/Le-Giang-3003/tri-assess.git` (chụp lúc clone xong) |
| 6.2.2 | File cấu hình | Mở `appsettings.Development.json` trong VS Code. **Che** `Jwt:SigningKey`, `Google:ClientSecret`, mật khẩu, email thật trước khi chụp |
| 6.2.3 | API đang chạy | Terminal sau `dotnet run … --launch-profile https`, thấy dòng `Now listening on: https://localhost:7209` |
| 6.2.4 | Swagger | `https://localhost:7209/swagger`, thu gọn các nhóm để thấy danh sách controller |
| 6.2.5 | Output seed | Terminal sau `node tools/seed/seed.mjs`, phần tóm tắt cuối (tài khoản, phiên, vai hội đồng) |
| 6.2.6 | File `.env.local` | Mở `frontend/.env.local` trong VS Code (client ID là giá trị công khai, không cần che) |
| 6.2.7 | `npm run dev` | Terminal thấy `Local: http://localhost:5173/` |

---

## 2. User Manual (Figure 6.3.x)

### Workflow 1 — Đăng nhập (tài khoản: `sv101@fpt.edu.vn`, hoặc bất kỳ)

| Hình | Màn / URL | Thao tác trước khi chụp |
| --- | --- | --- |
| 6.3.1 | `/login` | Điền email (chưa điền mật khẩu) để thấy cả nút Google và ô mật khẩu |
| 6.3.2 | `/privacy-notice` | Seed đã tự xác nhận thông báo cho **mọi** tài khoản nó đăng nhập, nên trước khi chụp phải xoá bản xác nhận của một tài khoản (vd `sv303@fpt.edu.vn`) bằng câu SQL ở mục *Màn privacy notice* trong `Report6_Test_Accounts.md`, rồi đăng nhập tài khoản đó |
| 6.3.3 | `/` (Trang chủ) | Đăng nhập `pm@fpt.edu.vn` — trang chủ có chuỗi mốc của kỳ, nhìn đầy đủ nhất |
| 6.3.4 | `/account` | Tài khoản sinh viên để thấy ô GitHub username |

### Workflow 2 — Admin (tài khoản Admin)

| Hình | Màn / URL | Thao tác |
| --- | --- | --- |
| 6.3.5 | `/pm/imports` (*Import giảng viên*) | Chụp lịch sử import (seed đã import giảng viên + nhóm). Bấm mở một lần import để thấy kết quả từng dòng |
| 6.3.6 | `/admin/users` | Danh sách người dùng, để bộ lọc mặc định |
| 6.3.7 | `/admin/catalogs` | Hai khối *Khuôn slot trong ngày* và *Tag tài liệu* |
| 6.3.8 | `/admin/settings` | Thấy các khối *Phiên bản*, *Đăng phiên bản mới*, *Ai đã / chưa xác nhận*, *AI theo kỳ* (cuộn nếu cần, có thể chụp 2 ảnh rồi ghép) |
| 6.3.9 | `/admin/permission-report` | Bấm tạo báo cáo, đợi chạy xong, chụp lúc có nút tải file và danh sách xung đột |
| 6.3.10 | `/admin/audit` | Chọn khoảng ngày hôm nay, chụp danh sách; mở một dòng để thấy giá trị cũ/mới |

### Workflow 3 — Kỳ, chuỗi mốc, khung đánh giá (`pm@fpt.edu.vn`)

| Hình | Màn / URL | Thao tác |
| --- | --- | --- |
| 6.3.11 | `/pm/terms` → mở kỳ `FA26` | Thấy ngày, hạn baseline, 7 phần điểm OGA |
| 6.3.12 | `/pm/teams` | Danh sách 4 nhóm `FA26SE101…104` |
| 6.3.13 | `/pm/frameworks/:id` | Mở khung Council 1.1 (`SE-COMMITTEE-1.1`): khối *Nhận định*. Thêm 1 ảnh khung Council 1.2 để thấy *Ma trận điểm* nếu muốn |
| 6.3.14 | `/pm/milestones` | Chuỗi 5 mốc dạng dây chuyền: Review 1, 2 *Đã đóng*, Council 1.1 *Đang đánh giá*, Council 1.2 & 2 *Đăng ký slot*; mũi tên nguồn của Council 2 |
| 6.3.15 | `/pm/milestones/:id` | Mở **Council 1.2** (đang *Đăng ký slot*), khối *Vòng đời*: bấm kiểm tra chuyển sang *Xếp lịch* để thấy danh sách Passed/Warning/Failed — **chụp rồi KHÔNG bấm chuyển** (để còn chụp Workflow 4) |

### Workflow 4 — Lịch rảnh và xếp lịch (dùng mốc **Council 1.2**)

| Hình | Màn / URL | Tài khoản · thao tác |
| --- | --- | --- |
| 6.3.16 | `/me/availability/:roundId` | `gv02@fpt.edu.vn` → *Lịch của tôi* → đăng ký lịch rảnh Council 1.2; tô vài ô rồi chụp |
| 6.3.17 | `/team/availability/:roundId` | `sv101@fpt.edu.vn` (leader) → *Lịch rảnh nhóm*, chọn slot cho Council 1.2 |
| 6.3.18 | `/pm/schedule/:roundId` | `pm@` → *Xếp lịch*, chọn Council 1.2: chụp thanh 4 bước (Slot · Xếp nhóm · Gán phòng · Công bố). Nếu chưa có slot thì bấm *Sinh slot* trước. Mở ngăn kéo *Chạy xếp nhóm* để thấy các tuỳ chọn ưu tiên và *Các lần chạy* |
| 6.3.19 | `/pm/schedule/:roundId` | Sau khi chạy xếp nhóm: lưới lịch + ngăn *Gán phòng* + khối *Xung đột phân quyền* |

> Nếu muốn chụp nút *Công bố lịch* thì chỉ mở hộp thoại rồi Huỷ.

### Workflow 5 — Nhóm sinh viên

| Hình | Màn / URL | Tài khoản · thao tác |
| --- | --- | --- |
| 6.3.20 | `/team/registration` | `sv101@` — các phiên bản phiếu và Record of Changes |
| 6.3.21 | `/team/declarations` | `sv101@` — tab *Sổ use case*; nếu đủ chỗ, chụp thêm *Demo workflow* và *Bảng đóng góp* (có thể ghép 2–3 ảnh) |
| 6.3.22 | `/team/traceability` | `sv101@` — ma trận truy vết và nút xuất Excel |
| 6.3.23 | `/team/evidence/:roundId` | `sv301@` (nhóm 103) — mốc Council 1.1: thấy *Tổng quan bộ minh chứng* (1/6 tag) và khối *Tải lên tài liệu mới*. Có thể tải thêm một file PDF thật |

### Workflow 6 — GVHD

| Hình | Màn / URL | Tài khoản · thao tác |
| --- | --- | --- |
| 6.3.24 | `/sup/teams` | `gv06@` (hoặc `gv01@`) — thẻ nhóm hướng dẫn với cảnh báo sớm |
| 6.3.25 | `/sup/teams/:id/internal` | `gv06@` — tab *Nhận định* (nhóm 103 chưa niêm phong → còn sửa được, có đồng hồ đếm ngược). Nhập 1–2 nhận định cho có dữ liệu |
| 6.3.26 | `/sup/teams/:id/evidence` | `gv01@` (nhóm 101 đã niêm phong) — khối AI với nút *Chạy AI*. `Ai:ApiKey` trống thì bấm sẽ báo `AI_PROVIDER_NOT_CONFIGURED` — khi đó chỉ chụp khối AI chưa chạy |
| 6.3.27 | `/sup/teams/:id/analytics` | `gv01@` — phân tích đóng góp của nhóm |

> Thêm ảnh tuỳ chọn: `gv01@` mở `/sup/teams/:id/internal` của nhóm 101 (đã niêm phong) để thấy màn **chỉ đọc** kèm lý do.

### Workflow 7 — Phiên hội đồng

**Dùng phiên nhóm 102 (đang diễn ra, chưa khoá) cho 6.3.29 → 6.3.33; phiên nhóm 101 (đã khoá, đã công bố) cho 6.3.34 → 6.3.35.**
Đăng nhập bằng **Chair** theo output seed (Chair thấy đủ nút mở/khoá/đóng).

| Hình | Màn / URL | Thao tác |
| --- | --- | --- |
| 6.3.28 | `/cnc/sessions` | Danh sách buổi hội đồng + vai của mình |
| 6.3.29 | `/cnc/sessions/:id/dossier` | Phiên nhóm 102 — hồ sơ minh chứng (trụ Industry còn ẩn) |
| 6.3.30 | `/cnc/sessions/:id?tab=attendance` | Phiên nhóm 102 — tab *Điểm danh*; chụp **cả thanh trên cùng** (trạng thái phiên, đồng hồ slot, nút khoá) vì hình này dùng cho cả bước mở phiên |
| 6.3.31 | `?tab=demo` | Tab *Demo* — kết quả workflow + danh sách lỗi (thêm 1 lỗi nếu trống) |
| 6.3.32 | `?tab=judgments` | Tab *Nhận định* |
| 6.3.33 | Hộp thoại khoá | Bấm nút **khoá đánh giá** để mở hộp thoại, chụp, rồi **Huỷ** (giữ phiên 102 chưa khoá) |
| 6.3.34 | `?tab=matrix` | Phiên nhóm 101 — tab *Ma trận* với trạng thái từng nhận định (consistent / conflict / resolved). Thêm 1 ảnh tab *Ma trận* của phiên 102 để thấy **cột Industry vắng mặt trước khi khoá** |
| 6.3.35 | `?tab=decision` | Phiên nhóm 101 — tab *Quyết định*: kết luận gợi ý, kết luận đã chọn, action item |

### Workflow 8 — Kết quả và báo cáo

| Hình | Màn / URL | Tài khoản · thao tác |
| --- | --- | --- |
| 6.3.36 | `/team/results` | `sv101@` — kết luận nhóm + cá nhân, nhận định |
| 6.3.37 | `/team/results` | `sv101@` — khối *Mục cần xử lý*, mở form trả lời action item |
| 6.3.38 | `/pm/progress` | `pm@` — chọn mốc Council 1.1 |
| 6.3.39 | `/pm/carry-over` | `pm@` — từ *Chuỗi mốc*, mốc Council 2 → link chuyển hạng mục; thấy nhóm `FA26SE104` (*Bảo vệ lại*). **Không bấm chuyển thật** nếu còn muốn giữ dữ liệu |

---

## 3. Sau khi chụp

1. Đếm lại: **7 ảnh Installation + 39 ảnh User Manual = 46 ảnh**. Các bước không có hình (tải SDK, tab Biên bản, tab Điểm…) là cố ý: nội dung vẫn mô tả đủ, chỉ bớt ảnh trùng màn.
2. Hình nào bạn ghép nhiều ảnh hoặc bỏ đi thì sửa caption trong report cho khớp.
3. Dán vào `.docx`: mỗi ảnh chiều rộng 15–16 cm, căn giữa, caption *Figure* in nghiêng ngay dưới ảnh (đúng kiểu file mẫu).
