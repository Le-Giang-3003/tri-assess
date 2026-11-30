# Test case FE — AI · TRI · RPT

> ⚠️ **Fixture demo đã bị xoá khỏi backend (2026-11-30).** `DemoDataSeeder`, `Seed:DemoData`
> và bộ ~70 tài khoản dùng chung mật khẩu `TriAssess@2026` **không còn tồn tại trong code**.
> Phần *Chuẩn bị* và mọi email demo (`sonpt@`, `hoangnt@`, `khoatm@`, email sinh viên sinh theo
> công thức…) của tài liệu này **chưa được viết lại** — hãy tự tạo dữ liệu qua API, bắt đầu từ
> tài khoản `Seed:FirstAdminEmail`. Backend chỉ còn **seed bắt buộc**: thông báo xử lý dữ liệu
> phiên bản 1, khoá `ai.enabled`, Admin đầu tiên (`BR-20`), và 3 khung `Draft` của `FR-FWK-06`.

Test tay trên giao diện (`http://localhost:5173`), backend `http://localhost:5086`. Thứ tự **từ bé tới lớn**:
**Cấp 1** kiểm từng chức năng riêng lẻ, **Cấp 2** nối các chức năng thành một flow nghiệp vụ.
Căn cứ: `docs/api/ai.md`, `tri.md`, `rpt.md`; luật `BR-23`, `BR-28`, `BR-31`, `BR-35`, `NFR-15`.

## 0. Chuẩn bị

- Cần `Seed:DemoData = true` trong `appsettings.Development.json` và **DB chưa có kỳ `FA26`** (seed chỉ chạy một lần).
  Không bật thì chỉ có tài khoản admin đầu tiên và hầu hết case dưới đây không có dữ liệu để chạy.
- Mật khẩu mọi tài khoản demo: `TriAssess@2026`.

| Vai | Tài khoản |
| --- | --- |
| Admin | `sonpt@fpt.edu.vn` |
| PM (kiêm GVHD) | `hoangnt@fpt.edu.vn` |
| Hội đồng Review 2 | `R2-C01`: `thaonp@`, `tungvt@` · `R2-C02`: `thangbd@`, `longdv@` · `R2-C03`: `baopq@`, `hoangnt@` (đuôi `fpt.edu.vn`) |
| Sinh viên | `GET /users?role=Student` bằng token Admin; mã `SE182101`… |

- Demo **không có** lần chạy AI, quyết định, mục cần xử lý, chuyển hạng mục. Mọi lượt `Completed` đã có khoá đánh giá.
- `Ai:ApiKey` để trống → `Chạy AI` trả `AI_PROVIDER_NOT_CONFIGURED` (case AI-05 kiểm đúng thông báo này). Muốn chạy thật, điền khoá.
- Mốc demo: Review 1 `Closed`, Review 2 `Reviewing`, Council 1.1 `SlotRegistration`. Review 1/2 **không có kết luận** (`OutcomeMode = None`);
  kết luận, gợi ý, điểm chỉ có ở Council 1.1 / 1.2 / 2 — chưa tới trạng thái chấm trong demo nên các case TRI-05…TRI-09 cần PM đẩy mốc hoặc dữ liệu tự tạo qua API (ghi ở mục *Điều kiện*).

---

## Cấp 1 — Từng chức năng

### RPT — Thông báo (SCR-05)

| ID | Điều kiện | Bước | Kết quả mong đợi |
| --- | --- | --- | --- |
| RPT-01 | Đăng nhập bất kỳ vai | Nhìn chân thanh bên | Có chuông; có thông báo chưa đọc thì hiện số (≥100 hiện `99+`) |
| RPT-02 | Có thông báo | Bấm chuông | Mở `/notifications`; thông báo chưa đọc in đậm |
| RPT-03 | Trang thông báo | Bấm "Đã đọc" ở một dòng | Dòng hết đậm, số trên chuông giảm 1; bấm lại không lỗi |
| RPT-04 | Trang thông báo | "Chỉ chưa đọc" | Chỉ còn dòng chưa đọc; hết thì "Không còn thông báo chưa đọc." |
| RPT-05 | Trang thông báo | "Đánh dấu đã đọc hết" | Chuông về 0 |
| RPT-06 | Thông báo có link | Bấm "Mở" | Sang màn đích và tự đánh dấu đã đọc |

### RPT — Tiến độ mốc (SCR-27, PM)

| ID | Điều kiện | Bước | Kết quả mong đợi |
| --- | --- | --- | --- |
| RPT-07 | PM | Vào `/pm/progress` | Mặc định mốc đang làm việc (Review 2); số liệu các nhóm Lịch / Minh chứng / Quan sát / Xung đột / Quyết định / Kết luận |
| RPT-08 | Đang ở RPT-07 | Đổi mốc ở ô chọn | Số liệu đổi theo mốc |
| RPT-09 | PM | Mở `/` | Panel "Tiến độ mốc" hiện 4 số, link "Xem tiến độ đầy đủ" mở đúng màn |
| RPT-10 | Đăng nhập Lecturer không phải PM | Gõ tay `/pm/progress` | Bị chặn (không vào được màn) |

### RPT — Xuất báo cáo (SCR-27, SCR-28)

| ID | Điều kiện | Bước | Kết quả mong đợi |
| --- | --- | --- | --- |
| RPT-11 | PM, `/pm/progress` | Xuất tổng hợp mốc | Một job xuất hiện `Đang chờ/Đang chạy`, tự cập nhật không cần F5; xong thì có nút tải |
| RPT-12 | Job xong | Tải | File tải về mở được |
| RPT-13 | PM | `/pm/research-export` | Đọc đủ 4 tính chất (chỉ người đồng ý nghiên cứu · sheet "Loại trừ" · không định danh · bút danh sinh lại mỗi lần) **trước** nút xuất |
| RPT-14 | RPT-13 | Xuất | Như RPT-11/12; file có sheet "Loại trừ" |

### RPT — Kết quả sinh viên (SCR-57, SCR-58)

| ID | Điều kiện | Bước | Kết quả mong đợi |
| --- | --- | --- | --- |
| RPT-15 | Sinh viên, chưa có quyết định nào được công bố | `/team/results` | "Chưa có kết quả nào được công bố" — **không** phải lỗi (`BR-23`) |
| RPT-16 | Có quyết định đã công bố | `/team/results` | Kết luận của nhóm và của chính mình; sinh viên **chỉ thấy điểm trung bình**, không thấy điểm từng thành viên hội đồng |
| RPT-17 | Có mục cần xử lý `Open` | Nhóm trưởng gửi phản hồi | Trạng thái chuyển chờ xác nhận; thành viên thường gửi → lỗi quyền (403) hiện đúng chữ |

### TRI — Ma trận (tab "Ma trận" của SCR-42)

| ID | Điều kiện | Bước | Kết quả mong đợi |
| --- | --- | --- | --- |
| TRI-01 | Hội đồng, vào phiên `/cnc/sessions/:id` | Tab "Ma trận" | Một hàng mỗi nhận định, ba cột trụ (Internal / Industry / External) + trạng thái; **không có ô gộp/ trung bình ba trụ** |
| TRI-02 | Phiên **chưa khoá đánh giá** | Tab "Ma trận" | Cột Industry bị ẩn/che (`BR-31`) |
| TRI-03 | Sau khi khoá đánh giá | Tải lại | Cột Industry hiện đủ |
| TRI-04 | Ma trận có dòng `Xung đột` | Chốt dòng đó | Chỉ chọn được giá trị nằm giữa các giá trị trụ đã ghi; chọn ngoài khoảng → thông báo `RESOLUTION_VALUE_OUT_OF_RANGE` |

### TRI — Quyết định / điểm (tab "Quyết định", "Điểm")

> Cần mốc `ClaimCeiling` (Council 1.1) hoặc `ScoreMatrix` (1.2/Council 2) ở trạng thái đang chấm. Review 1/2 không có kết luận.

| ID | Điều kiện | Bước | Kết quả mong đợi |
| --- | --- | --- | --- |
| TRI-05 | Council 1.1, chưa có quyết định | Tab "Quyết định" | Hiện trạng thái "chưa soạn" (404 của API được hiểu là chưa soạn, không phải lỗi) + nút soạn |
| TRI-06 | Có gợi ý hệ thống | Mở ô chọn kết luận | **Không có** mức tốt hơn gợi ý (BR-28). Thứ tự Đạt → Đạt có chỉnh sửa → Bảo vệ lại → Làm lại |
| TRI-07 | Chọn kết luận xấu hơn gợi ý | Lưu không ghi lý do | Bị chặn `OUTCOME_NOTE_REQUIRED`; ghi lý do thì lưu được |
| TRI-08 | Quyết định `Draft` | Gửi duyệt → duyệt / từ chối | Trạng thái đổi đúng; sau khi duyệt không sửa được (BR-35) |
| TRI-09 | Mốc `ScoreMatrix` | Tab "Điểm" | Nhập điểm từng sinh viên theo thành phần; tổng hợp hiện đúng; mốc khác `ScoreMatrix` thì **không có** tab này |

### TRI — Mục cần xử lý & chuyển Council 2

| ID | Điều kiện | Bước | Kết quả mong đợi |
| --- | --- | --- | --- |
| TRI-10 | Quyết định `Draft` | Thêm mục cần xử lý (bắt buộc / khuyến nghị, hạn) | Mục hiện trong danh sách; xoá được khi còn nháp |
| TRI-11 | PM, `/pm/carry-over` | Đổi mốc | Danh sách ứng viên chuyển theo mốc |
| TRI-12 | Có ứng viên | Chọn → tạo chuyển | Hạng mục chuyển sang Council 2, hiện trong danh sách đã chuyển; chuyển trùng → thông báo mã lỗi riêng |

### AI — Panel tư vấn (SCR-37)

| ID | Điều kiện | Bước | Kết quả mong đợi |
| --- | --- | --- | --- |
| AI-01 | GVHD, `/sup/teams/:id/evidence` bộ **đã niêm phong** | Xem cuối trang | Có mục "AI tư vấn" + dòng "AI chỉ tư vấn" |
| AI-02 | Bộ chưa niêm phong, hoặc tài khoản PM không phải Lecturer | Cùng màn | **Không** có mục AI |
| AI-03 | Hội đồng, phiên chưa khoá | Tab "AI tư vấn" | Chỉ thấy trạng thái lần chạy; kết quả: "mở sau khi khoá đánh giá" |
| AI-04 | Sau khoá đánh giá | Tải lại tab | Thấy kết quả nhận định + nhận xét |
| AI-05 | `Ai:ApiKey` trống | Bấm "Chạy AI" | Thông báo "chưa khai khoá nhà cung cấp AI — việc của người vận hành"; không như lỗi của nhóm |
| AI-06 | Có khoá, bộ niêm phong | "Chạy AI" | Trạng thái Đang chờ → Đang chạy → Xong, **tự cập nhật** (poll 3 giây); nút "Chạy AI" khoá khi đang chạy |
| AI-07 | Lần chạy `Failed` | Xem panel | Nhãn "Thiếu bằng chứng: <lý do>", **không** hiện như lỗi hệ thống |
| AI-08 | Lần chạy xong | Xem kết quả | Mọi mục AI có nhãn **"Do AI tạo"**; mỗi mục có vị trí bằng chứng |
| AI-09 | Có nhận xét `Chưa xét` | Bấm Xác nhận / Bỏ qua (có hoặc không ghi chú) | Đổi trạng thái, hai nút biến mất; ghi chú **không bắt buộc** |
| AI-10 | Nhận xét đã xét ở tab khác | Bấm lại | `AI_FINDING_ALREADY_REVIEWED` hiện đúng chữ |
| AI-11 | Đã có lần chạy xong | "Chạy lại" | Chạy mới (không dùng lại); không bấm thì lần chạy lại trùng model/prompt báo "dùng lại kết quả cũ" |

### AI — Cấu hình theo kỳ (Admin)

| ID | Điều kiện | Bước | Kết quả mong đợi |
| --- | --- | --- | --- |
| AI-12 | Admin, `/admin/settings` | Xem mục "AI theo kỳ" | Kỳ đang chạy được chọn sẵn; hiện bật/tắt, model, danh sách **dữ liệu gửi đi** và **không bao giờ gửi** |
| AI-13 | AI đang bật | "Tắt AI cho kỳ này" | Trạng thái Tắt; GVHD bấm chạy AI → thông báo `AI_DISABLED_FOR_TERM` (không phải lỗi của nhóm) |
| AI-14 | PM đăng nhập | Gõ tay `/admin/settings` | Bị chặn |

---

## Cấp 2 — Flow liên kết nhiều chức năng

| ID | Flow | Các bước (liên kết) | Kết quả cuối |
| --- | --- | --- | --- |
| F-01 | **Thông báo dẫn tới việc** | PM thực hiện thao tác phát sinh thông báo (ví dụ xếp lịch/huỷ lượt) → vai nhận đăng nhập, thấy chuông có số → mở `/notifications` → "Mở" link | Sang đúng màn việc, thông báo thành đã đọc, chuông giảm |
| F-02 | **Theo dõi mốc → xuất tổng hợp** | PM xem dashboard `/` (panel tiến độ) → "Xem tiến độ đầy đủ" → đổi mốc → xuất tổng hợp mốc → chờ job → tải | Số trong file khớp số trên màn tiến độ |
| F-03 | **Khoá đánh giá mở khoá AI** (BR-31) | Hội đồng mở phiên (Chair) → AI-03 (kết quả bị che, ma trận che Industry) → Chair "Khoá đánh giá" → tải lại tab AI + tab Ma trận | Kết quả AI và cột Industry cùng mở **đồng thời** sau khoá; trước khoá không có yêu cầu nào tới claim-results/findings (xem tab Network) |
| F-04 | **AI tư vấn → quyết định của người** | GVHD chạy AI trên bộ niêm phong → xong → xét từng nhận xét (xác nhận/bỏ qua) → hội đồng khoá → đọc nhận xét đã xét | AI không tự đổi bất kỳ ô ma trận/kết luận nào; nhận xét đã xét hiện trạng thái đúng ở hai phía |
| F-05 | **Phiên hội đồng → ma trận → chốt xung đột** | Chair mở phiên → ghi nhận định External → khoá đánh giá → tab Ma trận thấy xung đột → chốt (giá trị trong khoảng) → ma trận cập nhật, gợi ý (nếu `ClaimCeiling`) tính lại | Dòng chốt chuyển `Đã chốt`; không dòng nào bị trung bình |
| F-06 | **Quyết định tới sinh viên** (Council 1.1) | Hội đồng soạn quyết định theo gợi ý (TRI-06/07) → thêm mục cần xử lý → gửi duyệt → duyệt → công bố → **sinh viên** đăng nhập `/team/results` | Trước công bố: RPT-15 (trống). Sau: kết luận nhóm + của mình, chỉ điểm trung bình; thấy mục cần xử lý |
| F-07 | **Mục cần xử lý khép vòng** | Sinh viên nhóm trưởng gửi phản hồi (RPT-17) → GVHD/hội đồng xác nhận hoặc từ chối → sinh viên tải lại `/team/results` | Trạng thái mục đổi theo; bị từ chối thì được gửi phản hồi lại; có nhận xét hiển thị |
| F-08 | **Không đạt → Council 2** | Quyết định `RetakeDefense2` công bố → PM `/pm/carry-over` chọn mốc nguồn → tạo chuyển → xem danh sách đã chuyển → (Council 2) ma trận/điểm chỉ cho hạng mục đã chuyển | Hạng mục chuyển đúng một lần; chuyển trùng bị chặn |
| F-09 | **Công tắc AI xuyên vai** | Admin tắt AI kỳ (AI-13) → GVHD chạy AI → thấy thông báo tắt → Admin bật lại → GVHD chạy lại được → lần chạy cũ vẫn đọc được | Tắt không xoá dữ liệu cũ; Admin là vai duy nhất đổi được |
| F-10 | **Toàn trình một mốc (end-to-end)** | Admin bật AI → sinh viên nộp, niêm phong → GVHD chạy AI + xét nhận xét → hội đồng điểm danh, ghi nhận định, khoá → ma trận → chốt xung đột → soạn & duyệt quyết định → công bố → sinh viên xem kết quả + phản hồi mục cần xử lý → PM theo dõi tiến độ, xuất tổng hợp mốc, chuyển Council 2 | Mỗi bước dùng đúng dữ liệu của bước trước; không bước nào hiện lỗi quyền (403) sai vai; số liệu tiến độ phản ánh đủ |

## Quan sát chung (kiểm trong mọi case)

- Mọi thông báo lỗi bằng tiếng Việt, **đúng nguyên nhân** (ba mã 403 khác nhau: sai vai / sai phân công / khoá đánh giá); không có màn trắng.
- Màn đang tải hiện khung chờ; lỗi mạng có nút "Thử lại" — không hiện câu "không có gì" khi thực ra là lỗi tải.
- Hai vai cùng thao tác song song (F-03, AI-10): bên sau nhận thông báo xung đột chứ không ghi đè.
