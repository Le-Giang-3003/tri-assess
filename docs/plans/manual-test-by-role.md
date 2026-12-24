# TriAssess — Kịch bản thao tác tay theo từng vai

> ⚠️ **Fixture demo đã bị xoá khỏi backend (2026-11-30).** `DemoDataSeeder`, `Seed:DemoData`
> và bộ ~70 tài khoản dùng chung mật khẩu `TriAssess@2026` **không còn tồn tại trong code**.
> Phần *Chuẩn bị* và mọi email demo (`sonpt@`, `hoangnt@`, `khoatm@`, email sinh viên sinh theo
> công thức…) của tài liệu này **chưa được viết lại** — hãy tự tạo dữ liệu qua API, bắt đầu từ
> tài khoản `Seed:FirstAdminEmail`. Backend chỉ còn **seed bắt buộc**: thông báo xử lý dữ liệu
> phiên bản 1, khoá `ai.enabled`, Admin đầu tiên (`BR-20`), và 3 khung `Draft` của `FR-FWK-06`.

> **Cập nhật:** 2026-11-26 · **Dành cho:** người chưa từng vào hệ thống, muốn tự bấm qua giao diện để hiểu mỗi
> vai làm gì.
>
> Ba plan trong thư mục này bổ sung cho nhau:
>
> | Plan | Đi theo | Dùng khi |
> | --- | --- | --- |
> | **Plan này** | **Vai** — đăng nhập là ai, bấm vào đâu, thấy gì | Lần đầu vào hệ thống, demo cho người khác |
> | `e2e-flow-test-plan.md` | **Dòng dữ liệu** — một nhóm đi qua 12 chặng | Muốn biết dữ liệu chảy qua bảng nào |
> | `be-manual-test-plan.md` | **Endpoint** — ~260 ca trên Swagger | Quét đủ API, kiểm mã lỗi |
>
> Mọi bước ở đây **chỉ dùng giao diện** (`http://localhost:5173`). Kịch bản A (§3) đã được chạy thật qua API
> ngày 2026-11-25 trên dữ liệu seed sạch: các luật đều chặn và cho đúng như mô tả.

---

## 0. Chuẩn bị — làm một lần

1. Cấu hình `appsettings.Development.json` theo `AGENTS.md` §0.2, với **`Seed:DemoData = true`**.
2. Chạy backend và frontend. Chọn `api` và `web` trong `.claude/launch.json`, hoặc chạy tay:

   ```powershell
   dotnet run --project backend/src/TriAssess.Api --urls http://localhost:5086
   ```

   ```powershell
   npm --prefix frontend run dev
   ```

3. **Mật khẩu chung của mọi tài khoản demo là `TriAssess@2026`.** Mọi email đều có đuôi `@fpt.edu.vn`.
4. **Lần đầu đăng nhập, tài khoản nào cũng bị đưa sang màn _Thông báo xử lý dữ liệu_.** Đọc, chọn có hoặc
   không đồng ý nghiên cứu, rồi xác nhận. Đây không phải lỗi: seed tạo phiên bản thông báo mới hơn bản mà các
   tài khoản demo từng xác nhận. Mỗi tài khoản chỉ phải làm một lần.
5. **Muốn đứng hai vai cùng lúc**, ví dụ hai thành viên hội đồng, thì mỗi vai dùng một trình duyệt hoặc một cửa
   sổ ẩn danh riêng. Hai tab trong cùng một trình duyệt dùng chung phiên đăng nhập.
6. **Ngày giờ trong seed tính tương đối so với lúc seed chạy.** "Buổi đang diễn ra" nghĩa là buổi có
   trạng thái `InProgress`, không phải buổi đang diễn ra theo đồng hồ thật.
7. **Muốn chạy lại từ đầu:** drop database dev rồi khởi động lại API. Seed chỉ chạy khi chưa có kỳ `FA26`,
   nên không có cách nào để reset một phần.

---

## 1. Ai là ai

| Vai | Tài khoản | Trong dữ liệu seed |
| --- | --- | --- |
| **Admin** | `sonpt` | Chỉ cấu hình kỹ thuật, không chấm |
| **Program Manager** | `hoangnt` | Cấu hình nghiệp vụ. Tài khoản này **cũng có role `Lecturer`** và đang ngồi hội đồng `R2-C03` |
| **GVHD** của `FA26SE106` | `hanhg` (chính), `khoatm` | Nhóm đã bị niêm phong ở Review 2 |
| **GVHD** của `FA26SE105` | `tungvt` | Nhóm **chưa** bị niêm phong ở Review 2 |
| **Hội đồng `R2-C02`** | `thangbd`, `longdv` | Buổi của `FA26SE106` đang `InProgress` |
| **Hội đồng `R2-C03`** | `baopq`, `hoangnt` | Buổi của `FA26SE105` còn `Scheduled`, khoảng hai ngày sau thời điểm seed |
| **Leader** `FA26SE106` | `tienptse182126` | |
| **Member** `FA26SE106` | `tuanbase182127` | |
| **Leader** `FA26SE105` | `kienndse182121` | |
| **Member** `FA26SE105` | `locvvse182122` | |
| Ca đặc biệt | `tuanma` | Đã bị vô hiệu hoá, nên đăng nhập báo sai thông tin đăng nhập |
| Ca đặc biệt | `linhcm` | Chưa xác nhận thông báo, dùng khi muốn xem màn chặn |

Không chắc một email có tồn tại không thì đăng nhập Admin, vào **Người dùng & role** và lọc theo role.

**Không có role "GVHD" hay "Hội đồng".** Cả hai đều là role `Lecturer`; việc một người được làm gì với nhóm
nào là do **phân công**. Thanh bên chỉ ẩn hay hiện menu theo role (lớp 1). Mỗi màn tự kiểm phân công
(lớp 2). Vì vậy `khoatm` thấy menu **Nhóm hướng dẫn** nhưng chỉ mở được nhóm của mình.

---

## 2. Một mốc đi qua tay những ai

```text
PM          cấu hình kỳ, mốc, khung đánh giá ──────────────────────────────┐
Leader      khai phiếu đăng ký, use case, demo workflow                    │ trước mốc
Mọi người   khai lịch rảnh  →  PM chạy xếp lịch, công bố                   │
Leader      tải minh chứng theo tag, bấm Chốt tài liệu (Finalize)          ┘
GVHD        ghi nhận định Internal  ← phải xong TRƯỚC niêm phong
──────────  LockAt: job nền niêm phong bộ minh chứng ── KHOÁ 1 + KHOÁ 2
Hội đồng    mở phiên → điểm danh → demo → bắt lỗi → nhận định → biên bản
Hội đồng    Khoá đánh giá ── KHOÁ 3: từ đây mới thấy cột Industry
Hội đồng    xem ma trận ba trụ → chốt xung đột → đóng phiên
Hội đồng    soạn quyết định → gửi ký duyệt → từng người ký → công bố
Sinh viên   xem kết quả; leader phản hồi mục cần xử lý
GVHD/HĐ     xác nhận hoặc từ chối phản hồi
```

**Ba khoá là chỗ dễ hiểu sai nhất:**

| Khoá | Khi nào | Sau khoá thì |
| --- | --- | --- |
| 1. Niêm phong | Tới `LockAt`, job chạy mỗi 5 phút | Nhóm không sửa được minh chứng nữa |
| 2. Trụ Internal | Cùng lúc niêm phong | GVHD không sửa được nhận định của mình nữa (`BR-40`) |
| 3. Khoá đánh giá | Hội đồng bấm **Khoá đánh giá** | Hội đồng mới thấy số liệu Industry (`BR-31`). Hội đồng **không** sửa được nhận định đã khoá |

---

## 3. Kịch bản A — chạy được ngay, khoảng 30 phút

Kịch bản dùng buổi Review 2 **đang diễn ra** của nhóm `FA26SE106`. Seed đã niêm phong bộ minh chứng, đã có
nhận định Internal và đã mở phiên, nên bạn bắt đầu thẳng từ phần của hội đồng.

> Review 2 **không ra kết luận Đạt/Không đạt** (`OutcomeMode = None`). Tab Quyết định ở đây chỉ có nội dung,
> mục cần xử lý và chữ ký. Phần "gợi ý kết luận" nằm ở Kịch bản B.

| # | Vai · cửa sổ | Vào đâu | Làm gì | Đúng là |
| --- | --- | --- | --- | --- |
| A1 | Leader `tienptse182126` | **Minh chứng** | Chọn mốc Review 2 | Bộ minh chứng đã niêm phong, không còn nút tải lên hay chốt |
| A2 | GVHD `hanhg` | **Nhóm hướng dẫn** → `FA26SE106` → tab Internal | Thử sửa một nhận định | Màn chỉ đọc, kèm lý do "đã niêm phong lúc …" chứ không phải "không có quyền" |
| A3 | HĐ `thangbd` (cửa sổ 1) | **Trang chủ** → Buổi hội đồng của tôi → buổi của `FA26SE106` | Mở tab **Số đo** | Chưa thấy số liệu Industry vì chưa khoá đánh giá |
| A4 | HĐ `thangbd` | Tab **Điểm danh** | Đánh dấu có mặt hoặc vắng cho đủ 5 sinh viên, rồi lưu | Lưu được. Thiếu một người thì bước A8 bị chặn |
| A5 | HĐ `thangbd` | Tab **Demo**, rồi **Nhận định** | Ghi kết quả demo của workflow, thêm một lỗi, ghi vài nhận định External | Lưu được |
| A6 | HĐ `longdv` (cửa sổ 2) | Cùng buổi → tab **Biên bản** | Thêm một dòng biên bản | Dòng gắn tên `longdv`. Cửa sổ 1 phải **tải lại** mới thấy, vì chưa có realtime |
| A7 | HĐ `thangbd` | Header → **Khoá đánh giá** → xác nhận | | Tab **Số đo** hiện số liệu. Tab **Nhận định** không sửa được nữa |
| A8 | HĐ `thangbd` | Header → **Đóng phiên** | | Phiên chuyển sang `Completed`. Nếu A4 còn thiếu người: bị chặn và nêu tên người thiếu |
| A9 | HĐ `thangbd` | Tab **Ma trận** | Đọc trạng thái từng nhận định | Nhận định có đủ nguồn là `Consistent` hoặc `Conflict`; nhận định thiếu nguồn là `Pending`. **Có thể trễ tới 5 phút** (xem §6) |
| A10 | HĐ `thangbd` | Tab **Quyết định** → **Soạn quyết định** | Ghi nội dung, thêm một mục cần xử lý, **Gửi ký duyệt** | Quyết định chuyển sang chờ ký |
| A11 | HĐ `longdv` | Tab **Quyết định** → **Từ chối** | Bỏ trống ghi chú | Bị chặn vì từ chối phải có ghi chú |
| A12 | HĐ `longdv` | **Từ chối** kèm ghi chú | | Quyết định quay về bản nháp, **mọi chữ ký bị xoá** |
| A13 | HĐ `thangbd` | Sửa → **Gửi ký duyệt** lại | | |
| A14 | HĐ cả hai | Mỗi người bấm **Ký duyệt** | | Sau người đầu tiên, nút **Công bố** vẫn chưa bấm được. Phải đủ chữ ký của mọi thành viên (`BR-09`) |
| A15 | HĐ `thangbd` | **Công bố** | | Quyết định chuyển sang `Published` |
| A16 | Leader `tienptse182126` | 🔔 Thông báo → **Kết quả của tôi** | Mở mục cần xử lý → **Gửi phản hồi** kèm ghi chú | Phản hồi chuyển sang chờ xác nhận |
| A17 | Member `tuanbase182127` | **Kết quả của tôi** | | Thấy kết quả của nhóm và của chính mình, nhưng **không** có nút phản hồi (`BR-05`) |
| A18 | GVHD `hanhg` | Gõ URL của buổi (lấy từ cửa sổ của `thangbd`), thêm `?tab=decision` | Xác nhận hoặc từ chối phản hồi | Ở Review 1 và 2, GVHD được xác nhận mục cần xử lý. **Màn của GVHD chưa có link tới đây**: phần xác nhận chỉ nằm trong tab Quyết định của phiên |

---

## 4. Theo từng vai — mọi việc của vai đó

Mỗi vai có hai bảng. **Làm được** là các việc vai đó có quyền làm. **Thử chặn** là các thao tác hệ thống phải
từ chối; nếu thao tác đó chạy được thì đó là bug phân quyền.

### 4.1 Admin — `sonpt`

Thanh bên có ba khu: **Tài khoản & quyền**, **Cấu hình** và **Giám sát**.

| Làm được | Ở đâu | Đúng là |
| --- | --- | --- |
| Tìm người dùng, lọc theo role, mở chi tiết | Người dùng & role | **Không có** nút "Thêm người dùng". Sinh viên và giảng viên chỉ đến từ import (`BR-06`) |
| Cấp hoặc gỡ role PM hay Admin, vô hiệu hoá tài khoản | Chi tiết người dùng | Sau đó thử đăng nhập bằng tài khoản vừa vô hiệu hoá: bị từ chối |
| Gỡ GitHub username bị chiếm | Chi tiết người dùng | |
| Xem ai giữ role và phân công nào; lọc xung đột | Báo cáo phân quyền | Ví dụ xung đột: GVHD ngồi hội đồng của chính nhóm mình |
| Import giảng viên | Import giảng viên | |
| Tag tài liệu, khuôn giờ của slot | Tag tài liệu & khuôn slot | |
| Đăng phiên bản thông báo xử lý dữ liệu, xem ai chưa xác nhận, bật hoặc tắt AI theo kỳ | Cài đặt hệ thống | Đăng phiên bản mới thì **mọi người** bị chặn lại ở màn thông báo |
| Tra audit log | Audit log | Mỗi lần tra tối đa 31 ngày. Mọi thao tác ở §3 đều phải có dòng audit |

| Thử chặn | Đúng là |
| --- | --- |
| Gõ thẳng `/pm/frameworks` lên thanh địa chỉ | Bị chặn. Admin không làm cấu hình nghiệp vụ |
| Gõ thẳng `/cnc/sessions` | Bị chặn |

### 4.2 Program Manager — `hoangnt`

Thanh bên có bốn khu: **Thiết lập kỳ** (Kỳ học & OGA, Import, Nhóm, Chuỗi mốc), **Đánh giá** (Khung đánh giá),
**Theo dõi & báo cáo** và **Xếp lịch review**. Vì tài khoản này cũng là `Lecturer`, nó còn thấy khu
**Giảng viên**.

| Làm được | Ở đâu | Đúng là |
| --- | --- | --- |
| Xem kỳ `FA26`, hạn chốt baseline, 7 phần điểm OGA | Kỳ học & OGA | |
| Import nhóm và sinh viên | Import | Import chạy nền. Trạng thái `Completed` nghĩa là đã đọc hết file, không có nghĩa là mọi dòng đều vào được |
| Xem nhóm thiếu leader hoặc thiếu GVHD, mở chi tiết nhóm | Nhóm | Từ chi tiết nhóm mở được phiếu đăng ký, use case và ma trận truy vết của nhóm |
| Mở một mốc, xem điều kiện chuyển trạng thái | Chuỗi mốc → mốc | Mỗi điều kiện có một trong bốn kết quả: `Passed`, `Failed` (chặn), `Warning` (không chặn) và `Deferred` |
| Soạn và publish khung đánh giá | Khung đánh giá | Khung đã `Published` thì **chỉ đọc**; muốn sửa thì tạo phiên bản mới (`BR-21`). Ba khung seed đang ở `Draft` |
| Sinh slot, chạy xếp lịch pha 1, so sánh các lần chạy, áp dụng | Lượt xếp lịch | Pha 1 xếp người, pha 2 gán phòng. Hai pha là hai nút riêng |
| Sửa lịch thủ công, huỷ lượt, **Công bố lịch** | Bảng xếp lịch | Công bố bị chặn nếu chưa đủ điều kiện, và màn nói rõ thiếu gì |
| Theo dõi tiến độ một mốc, xuất tổng hợp | Tiến độ mốc | |
| Chuyển hạng mục chưa đạt sang Council 2 | Chuyển sang Council 2 | Chỉ có dữ liệu sau khi một mốc có kết luận đã công bố |
| Xuất dữ liệu nghiên cứu ẩn danh | Dữ liệu nghiên cứu | Chỉ gồm người đã đồng ý nghiên cứu |
| **Chốt baseline v1.0** của phiếu đăng ký | Nhóm → chi tiết → Phiếu đăng ký | Sau khi chốt, phạm vi đóng băng |

| Thử chặn | Đúng là |
| --- | --- |
| Sửa một nhận định của khung đã publish | Không có nút sửa, chỉ có nút tạo phiên bản mới |
| Mở buổi của `FA26SE105` trong vai thành viên hội đồng `R2-C03` | Bị chặn vì minh chứng chưa niêm phong |
| Gõ thẳng `/admin/users` | Bị chặn |

### 4.3 GVHD — `hanhg` (nhóm đã niêm phong) và `tungvt` (nhóm chưa niêm phong)

Thanh bên có khu **Giảng viên**: **Nhóm hướng dẫn**, **Lịch rảnh** và **Lịch của tôi**. Khi mở một nhóm, các
tab lần lượt là Phiếu đăng ký · Use case & demo · Ma trận truy vết · Minh chứng · Internal · Phân tích.

| Làm được | Ở đâu | Đúng là |
| --- | --- | --- |
| Xem nhóm mình, cảnh báo sớm, điều kiện cá nhân | Nhóm hướng dẫn | Chỉ hiện nhóm mình hướng dẫn |
| Duyệt một phiên bản phiếu đăng ký mà leader gửi | Tab Phiếu đăng ký → **Duyệt** | |
| Xác nhận sổ use case và bảng đóng góp | Tab Use case & demo | Tổng tỉ lệ đóng góp phải bằng 100% |
| Xem minh chứng, kể cả bản nháp chưa chốt | Tab Minh chứng | Hội đồng thì chỉ thấy bản đã niêm phong |
| **`tungvt`**: ghi nhận định Internal và điểm OGA cho `FA26SE105`, mốc Review 2 | Tab Internal → chọn mốc → ghi → **Lưu** | Lưu được, vì nhóm chưa bị niêm phong |
| **`hanhg`**: mở tab Internal của `FA26SE106`, mốc Review 2 | Tab Internal | Chỉ đọc, kèm lý do đã niêm phong lúc nào (`BR-40`) |
| Xem commit theo tuần và đóng góp thực so với khai | Tab Phân tích | GVHD xem được suốt kỳ; đây là thiết kế có chủ ý |
| Khai lịch rảnh cho mốc đang mở đăng ký | Lịch rảnh | Không giới hạn số slot |
| Xác nhận hoặc từ chối phản hồi mục cần xử lý ở Review 1 và 2 | URL của phiên → tab Quyết định (§3, bước A18) | Muốn từ chối thì phải ghi chú |

| Thử chặn | Đúng là |
| --- | --- |
| `khoatm` gõ `/sup/teams/<id>/internal` của một nhóm **không** phải nhóm mình | Bị chặn vì không có phân công. Lỗi này khác lỗi thiếu role |
| `hanhg` mở phiên của `FA26SE106` rồi thử ghi điểm danh hoặc nhận định | Xem được ma trận, nhưng **không** ghi được vì `hanhg` không ngồi hội đồng |

### 4.4 Thành viên hội đồng — `thangbd`, `longdv`, `baopq`

Không có menu riêng cho vai này. Vào từ **Trang chủ** (panel *Buổi hội đồng của tôi*) hoặc từ **Lịch của
tôi** → link của buổi. Màn phiên có 9 tab: Điểm danh · Demo · Nhận định · Số đo · Biên bản · Ma trận · Điểm ·
AI tư vấn · Quyết định. Hai nút **Khoá đánh giá** và **Đóng phiên** nằm trên header.

| Làm được | Ở đâu | Đúng là |
| --- | --- | --- |
| Nghiên cứu hồ sơ trước buổi | Phiên → Hồ sơ minh chứng | Chỉ thấy bản đã niêm phong; phần Industry bị che |
| Mở phiên | Header → **Mở phiên** | Chỉ mở được khi bộ minh chứng đã niêm phong. Seed đã mở sẵn buổi của `FA26SE106` |
| Điểm danh, demo, bắt lỗi, nhận định External, biên bản | Các tab tương ứng | Như §3, bước A4 đến A6 |
| Khoá đánh giá | Header | Hành động một chiều, có modal xác nhận |
| Chốt một nhận định đang xung đột | Tab Ma trận → **Chốt xung đột** | Chỉ áp cho nhận định ở trạng thái `Conflict` |
| Đóng phiên | Header | Cần đã khoá đánh giá **và** điểm danh đủ |
| Soạn, gửi ký duyệt, ký, từ chối, công bố quyết định | Tab Quyết định | Như §3, bước A10 đến A15 |
| Hỏi AI tư vấn | Tab AI tư vấn | Nếu `Ai:ApiKey` để trống (mặc định ở máy dev), sẽ báo chưa cấu hình AI. Đó không phải bug |

| Thử chặn | Đúng là |
| --- | --- |
| Mở tab Số đo **trước** khi khoá đánh giá | Số liệu bị che (`BR-31`) |
| Sửa nhận định **sau** khi khoá đánh giá | Bị chặn |
| Đóng phiên khi chưa khoá đánh giá, hoặc khi điểm danh còn thiếu | Bị chặn, và màn nói rõ lý do |
| Công bố khi chưa đủ chữ ký | Bị chặn (`BR-09`) |
| `baopq` gõ URL buổi của `FA26SE106` | Bị chặn vì không có phân công |

### 4.5 Leader — `kienndse182121` (`FA26SE105`)

Dùng nhóm `FA26SE105` vì minh chứng Review 2 của nhóm này **chưa niêm phong**, nên còn ghi được. Thanh bên có
khu **Nhóm của tôi**: Phiếu đăng ký · Use case & demo · Ma trận truy vết · Repository GitHub · Minh chứng ·
Phân tích đóng góp · Kết quả của tôi · Lịch rảnh nhóm.

| Làm được | Ở đâu | Đúng là |
| --- | --- | --- |
| Tạo phiên bản phiếu đăng ký, ghi Record of Changes, **Gửi GVHD duyệt** | Phiếu đăng ký | Sau baseline, phiên bản mới bắt buộc có ghi chú thay đổi |
| Sửa mô tả đề tài, sổ use case, demo workflow, bảng đóng góp | Use case & demo | Tổng đóng góp phải bằng 100%. Demo workflow bị chốt khi Review 2 công bố |
| Đăng ký repository | Repository GitHub | Repository riêng tư chỉ đọc được khi token GitHub của server có quyền |
| Khai đúng số slot rảnh mà mốc yêu cầu | Lịch rảnh nhóm | |
| Tải tài liệu theo tag của mốc → **Chốt tài liệu (Finalize)** | Minh chứng → Review 2 | Chốt tài liệu **không** đồng nghĩa với niêm phong. Niêm phong do job chạy tại `LockAt`; thiếu tag bắt buộc thì vẫn niêm phong nhưng bộ bị đánh dấu thiếu |
| Phản hồi mục cần xử lý kèm minh chứng | Kết quả của tôi → **Gửi phản hồi** | Như §3, bước A16 |

| Thử chặn | Đúng là |
| --- | --- |
| `tienptse182126` (`FA26SE106`) tải tài liệu Review 2 | Bị chặn vì bộ minh chứng đã niêm phong |
| Leader mở **Kết quả của tôi** trước khi quyết định công bố | Chưa có kết quả nào |

### 4.6 Member — `locvvse182122`, `tuanbase182127`

Member thấy cùng thanh bên với leader, nhưng **gần như mọi màn chỉ đọc** (`BR-05`).

| Thử | Đúng là |
| --- | --- |
| Mở Phiếu đăng ký, Use case & demo, Minh chứng | Xem được, không có nút ghi |
| Ma trận truy vết | **Ghi được**. Đây là màn duy nhất member được ghi |
| Kết quả của tôi | Thấy kết quả của nhóm và của chính mình, **không** thấy của bạn cùng nhóm (`BR-23`) |
| Mục cần xử lý | Không có nút phản hồi |

---

## 5. Kịch bản B — mốc có kết luận Đạt/Không đạt (Council 1.1)

Đây là nửa sau của hệ thống mà Kịch bản A không chạm tới: gợi ý kết luận, mức trần (`BR-28`) và chặn gửi ký
duyệt khi còn nhận định chưa ngã ngũ (`BR-32`). Seed **chưa có** buổi Council 1.1 nào, nên bạn phải dựng từ đầu:

1. **PM** publish khung `SE-COMMITTEE-1.1` (đang ở `Draft`). Nếu bước kiểm trước khi publish chặn, chụp lại lý
   do: có thể là ngưỡng còn chờ GVHD chốt (Report 3 §5.4 #2, #4).
2. **GVHD, hội đồng dự kiến và leader** khai lịch rảnh. Mốc Council 1.1 đang ở `SlotRegistration`.
3. **PM** sinh slot, chạy xếp lịch, áp dụng, rồi **Công bố lịch**.
4. **Leader** tải đủ 6 tag rồi chốt tài liệu. **GVHD** ghi Internal **trước** `LockAt`.
5. Chờ tới `LockAt` để job niêm phong. Job chạy mỗi 5 phút.
6. **Hội đồng** chạy như Kịch bản A. Riêng tab Quyết định có thêm:
   - **gợi ý kết luận** do hệ thống tính;
   - dropdown kết luận **chỉ cho chọn bằng hoặc xấu hơn** gợi ý. Thử chọn tốt hơn gợi ý: bị chặn;
   - **Gửi ký duyệt** bị chặn khi còn nhận định `Pending` hoặc `Conflict`.

Từng bước chi tiết, kèm bảng nào được ghi: `e2e-flow-test-plan.md` từ chặng 2 tới chặng 12.

---

## 6. Đã biết — đừng báo thành bug mới

| Hiện tượng | Vì sao | Trạng thái |
| --- | --- | --- |
| Ma trận chưa đổi ngay sau khi ghi nhận định hoặc khoá đánh giá | Ma trận do job tính lại **mỗi 5 phút**, không tính ngay | **Bug đã biết.** Ở mốc có kết luận, `BR-28` và `BR-32` có thể kiểm trên dữ liệu cũ tới 5 phút |
| Nhận định thiếu trụ Internal kẹt ở `Pending` mãi | GVHD không ghi trước khi niêm phong thì không còn đường ghi bù | **Chờ GVHD chốt.** Ở mốc có kết luận, nó chặn gửi ký duyệt vĩnh viễn |
| Biên bản của người khác không tự hiện | Chưa có kênh realtime (`FR-OBS-11`) | Phải tải lại trang |
| Giờ trong thông báo lỗi lệch 7 tiếng | Giờ đang hiện theo UTC | Lỗi hiển thị |
| Ghi chú từ chối biến mất sau khi gửi ký duyệt lại | | Lỗi hiển thị |
| AI tư vấn báo chưa cấu hình | `Ai:ApiKey` để trống | Đúng thiết kế |
| Mọi tài khoản demo bị chặn ở màn thông báo lần đầu | Seed tạo phiên bản thông báo mới | Đúng thiết kế, xem §0 bước 4 |

---

## 7. Khi thấy lỗi — ghi đủ năm thứ

```text
Vai + tài khoản:   thangbd (hội đồng R2-C02)
Màn + URL:         /cnc/sessions/13?tab=decision
Đã bấm:            Ký duyệt (người thứ nhất) → Công bố
Mong đợi:          Công bố bị chặn vì chưa đủ chữ ký (BR-09)
Thực tế:           ... + mã lỗi nếu có (DevTools → Network → response → errorCode)
```
