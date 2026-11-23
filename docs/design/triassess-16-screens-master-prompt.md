# TriAssess — Bộ Prompt Master 16 Màn Hình Chuẩn Đồ Án (v0.dev ➔ Figma)

> ⚠️ **File này là prompt sinh prototype, KHÔNG phải spec.** Palette cam đào bên dưới **đã bị thay** bởi
> `/DESIGN.md` v2 (action graphite `#334155` + ba màu nguồn), là bộ đang chạy thật trong
> `frontend/src/styles/globals.css`. **Đừng lấy màu ở đây vào code.** Bộ 16 màn cũng không phải phạm vi:
> hệ thống có 44 màn, đối chiếu mã màn ở phụ lục của `frontend-flows.md`.

> **Màu sắc chuẩn (Warm Minimalist)**: Cam Pastel Đào (`#FB923C`) · Trắng tinh khôi (`#FFFFFF`) · Trắng kem sữa (`#FFFDF9` & `#FFF7ED`) · Viền đào mảnh (`#FED7AA`) · Chữ xám than mềm (`#1E293B`).  
> **Ngôn ngữ**: 100% Tiếng Việt chuẩn học thuật.  
> **Quy mô**: 16 Màn hình bao quát trọn vẹn 4 vai trò: Sinh viên (STU), GVHD (SUP), Hội đồng (CNC), Chủ nhiệm bộ môn (PM) và Quản trị viên (ADM).

---

## 🚀 MASTER PROMPT CHO V0.DEV (TỔNG HỢP 16 MÀN HÌNH)

*Copy toàn bộ khối lệnh dưới đây dán vào [v0.dev](https://v0.dev) để sinh ra ứng dụng tương tác hoàn chỉnh có thanh điều hướng chuyển qua lại giữa cả 16 màn hình:*

```text
Build a comprehensive, interactive multi-screen academic capstone platform prototype called "TriAssess" (Đồ án Kỹ thuật Phần mềm FA26SE121) featuring exactly 16 interconnected screens across 4 key roles.

AESTHETIC & DESIGN STANDARDS (Warm Minimalist - Pastel Peach & Pure White):
- Primary Brand Accent: Soft Pastel Orange / Warm Peach (#FB923C) for primary action buttons, active navigation states, progress bars, and countdown badges.
- Background & Surfaces: Pure White (#FFFFFF) cards, soft warm cream tints (#FFFDF9, #FFF7ED) for subtle sections, delicate pastel peach borders (#FED7AA or #E2E8F0).
- Typography & Hierarchy: Soft charcoal slate (#1E293B) for primary text (no harsh pitch black), muted slate (#64748B) for labels, Geist / Inter font.
- Semantic Status Colors: Sage Green (#10B981) for passed/sealed, Amber (#F59E0B) for pending/revisions, Rose Red (#EF4444) for conflicts/defects, Pastel Blue (#0284C7) for verified links.
- UX Heuristics: Visibility of system status, confirmation modals for irreversible sealing/locking, dense clear tables, rounded-xl corners, breathable padding.

LANGUAGE REQUIREMENT: Render ALL visible UI text, labels, buttons, navigation items, tables, badges, dialogs, and alerts STRICTLY IN VIETNAMESE (Tiếng Việt chuẩn học thuật).

PROTOTYPE NAVIGATION BAR:
Provide a compact, sticky top Demo Navigator toolbar grouped into 4 distinct role sections with quick-jump pills:
- [CHUNG]: 01. Đăng nhập · 02. Màn chặn BR-38 · 03. Trang chủ
- [SINH VIÊN]: 04. Đăng ký & Baseline · 05. Khai báo Use Cases · 06. Nộp bài & Niêm phong · 07. Ma trận truy vết · 08. Kết quả công bố
- [GIẢNG VIÊN]: 09. Nhóm hướng dẫn (GVHD) · 10. Chấm OGA & Đánh giá (GVHD) · 11. Hồ sơ minh chứng (Hội đồng) · 12. Phòng chấm 45p (Hội đồng)
- [QUẢN LÝ / ADMIN]: 13. Soạn tiêu chí (PM) · 14. Chuỗi 5 mốc (PM) · 15. Bảng xếp lịch (PM) · 16. Quản trị người dùng (Admin)

====================================================================
16 SCREEN DETAILED SPECIFICATIONS:
====================================================================

--- [PHÂN HỆ 1: CHUNG & XÁC THỰC] ---

1. SCR-01: Đăng nhập (/login)
- Layout 55/45: Panel trái màu kem sữa (#FFF7ED/70) với logo TriAssess màu cam pastel, tiêu đề "Nền tảng Đánh giá Đồ án Tốt nghiệp Kỹ thuật Phần mềm", phụ đề "Tam giác hóa Người đánh giá — AI — Phân tích dữ liệu", 3 cam kết chất lượng.
- Panel phải: Thẻ trắng trung tâm, nút lớn màu Cam Pastel (#FB923C, chữ trắng): "Đăng nhập bằng Google Workspace (@fpt.edu.vn)". Form phụ đăng nhập khẩn cấp cho Admin.

2. SCR-02: Thông báo chấp thuận xử lý dữ liệu (/privacy-notice) - Màn chặn BR-38
- Thẻ Card trắng đặt giữa nền kem nhạt, icon khiên cam pastel. Tiêu đề: "Thông báo Chấp thuận Xử lý Dữ liệu Học thuật (BR-38)".
- Khung điều khoản cuộn 340px: Quy định quét code tự động bằng SonarQube & AI, niêm phong Git, nhật ký kiểm toán và tùy chọn nghiên cứu ẩn danh.
- Hộp kiểm 1 (bắt buộc): Đồng ý chính sách đánh giá và niêm phong. Hộp kiểm 2 (tùy chọn): Đồng ý dữ liệu nghiên cứu ẩn danh.
- Nút "Đồng ý & Tiếp tục" (Cam pastel #FB923C, disabled cho tới khi tích chọn) và nút outline "Từ chối & Đăng xuất".

3. SCR-03: Trang chủ Bảng điều khiển (/)
- Shell: Sidebar trắng viền mỏng, mục chọn có nền cam sữa #FFF7ED. Topbar học kỳ "Fall 2026", avatar "Lê Giang (Trưởng nhóm FA26SE121)".
- Banner mốc hiện tại: Viền trên cam pastel, đếm ngược: "Hạn nộp bài còn: 03 ngày 14 giờ 22 phút", thanh tiến độ 60%.
- 4 Thẻ chỉ số: Nhóm FA26SE121, GitHub đang kết nối (247 commits), Tài liệu 3/4 đã tải lên, Ca thi Phòng 302 ngày 28/10.
- Stepper 5 mốc: Review 1 (Đạt), Review 2 (Đạt), Hội đồng 1.1 (Đang mở - viền cam pastel), Hội đồng 1.2, Hội đồng 2.

--- [PHÂN HỆ 2: SINH VIÊN & NHÓM ĐỒ ÁN] ---

4. SCR-50: Phiên bản Đăng ký đề tài & Baseline (/team/registration)
- Tiêu đề: "Lịch sử Phiên bản Đăng ký Đề tài & Baseline v1.0".
- Trạng thái: "Đã đóng băng Baseline v1.0" do Chủ nhiệm bộ môn phê duyệt.
- Bảng so sánh phiên bản (v1.0 vs v1.1 vs v1.2): Tên đề tài, phạm vi hệ thống, danh sách 8 vấn đề giải quyết, chữ ký số phê duyệt của GVHD và PM.

5. SCR-51: Khai báo Use Cases & Tỷ lệ đóng góp (/team/declarations)
- Tiêu đề: "Khai báo Danh mục Use Cases, Luồng công việc & Đóng góp thành viên".
- Khung tỷ lệ đóng góp (Tổng = 100%): Lê Giang (25% - Trưởng nhóm), Trần Phát (25%), Nguyễn Hải (25%), Võ Đăng (25%) kèm biểu đồ tròn tỷ lệ.
- Bảng danh mục Use Cases: [Mã UC, Tên ca sử dụng, Phân hệ, Độ phức tạp, Thành viên phụ trách, Trạng thái GVHD xác nhận (Đã duyệt/Chờ duyệt)].

6. SCR-53: Nộp minh chứng & Niêm phong bài nộp (/team/evidence/:roundId)
- Tiêu đề: "Nộp Hồ sơ Minh chứng Đồ án Tốt nghiệp · Đợt Hội đồng 1.1".
- Huy hiệu lớn: "BẢN NHÁP (CHƯA NIÊM PHONG)" viền cam pastel. Hộp cảnh báo quy chế niêm phong bất biến (BR-24).
- Nút chính: "Niêm phong & Nộp bài chính thức" (Màu cam pastel #FB923C, icon Ổ khóa) mở hộp thoại cảnh báo xác nhận. Nút "Đồng bộ commit GitHub".
- Bảng tài liệu bắt buộc: Báo cáo tốt nghiệp (v1.2), Đặc tả kiến trúc (v3.8), Slide thuyết trình, Video demo. Thẻ liên kết Git tag "v1.1-council-ready" (#a7b3c9f).

7. SCR-55: Ma trận truy vết kỹ thuật (/team/traceability)
- Tiêu đề: "Ma trận Truy vết Kỹ thuật (Yêu cầu ↔ Ca sử dụng ↔ Mã nguồn ↔ Kiểm thử)".
- 4 Thẻ tóm tắt: 98 FRs (100%), 94 FRs liên kết GitHub (95.9%), 86 FRs có test tự động (87.7%), Đủ điều kiện bảo vệ.
- Bộ lọc theo phân hệ + Ô tìm kiếm mã yêu cầu.
- Bảng đối soát: [Mã YC, Tên chức năng, Ca sử dụng, File code / Commit GitHub, Test Case tự động, Người làm, Trạng thái bao phủ].

8. SCR-57: Kết quả Công bố & Quyết định (/team/results)
- Tiêu đề: "Kết quả Đánh giá & Biên bản Chính thức · Mốc Hội đồng 1.1".
- Thẻ kết quả tổng hợp: Huy hiệu lớn màu xanh xô thơm "KẾT LUẬN: ĐẠT (PASS) — ĐỦ ĐIỀU KIỆN TIẾP TỤC", Điểm bảo vệ trung bình: 8.6 / 10.
- Bảng điểm chi tiết thành phần hội đồng (Chủ tịch, Thư ký, Ủy viên) và nhận xét biên bản chính thức của hội đồng.
- Danh mục Action Items cần bổ sung trước mốc Hội đồng 1.2.

--- [PHÂN HỆ 3: GIẢNG VIÊN HƯỚNG DẪN & HỘI ĐỒNG] ---

9. SCR-32: Danh sách Nhóm hướng dẫn - GVHD (/sup/teams)
- Tiêu đề: "Quản lý Danh sách Nhóm Đồ án Hướng dẫn · Học kỳ Fall 2026".
- Lưới các thẻ nhóm đồ án: Nhóm FA26SE121 (TriAssess), Nhóm FA26SE122, Nhóm FA26SE125.
- Mỗi thẻ nhóm hiển thị: Tiến độ nộp bài, cảnh báo rủi ro (Early warning), điểm OGA dự kiến, nút "Xem chi tiết đánh giá".

10. SCR-35: Đánh giá Nội bộ & Điểm quá trình OGA - GVHD (/sup/teams/:id/internal/:roundId)
- Tiêu đề: "Thẩm định Nội bộ & Chấm điểm Quá trình (OGA) · Nhóm FA26SE121".
- Cảnh báo quy chế: Điểm và đánh giá của GVHD sẽ bị khóa vĩnh viễn (Read-only) khi đến hạn niêm phong (BR-40).
- Bảng điểm OGA cá nhân từng sinh viên kèm nhận xét thái độ và đóng góp kỹ thuật.
- Bảng thẩm định 11 nhận định nội bộ (Internal Claims) trước khi nhóm ra hội đồng. Nút cam pastel: "Lưu & Niêm phong đánh giá GVHD".

11. SCR-41: Hồ sơ Minh chứng Hội đồng xem trước (/cnc/sessions/:id/dossier)
- Tiêu đề: "Hồ sơ Minh chứng Đồ án Đã Niêm phong · Nhóm FA26SE121".
- Dành cho Hội đồng nghiên cứu trước buổi bảo vệ: Xem trực tiếp file PDF báo cáo, slide, sơ đồ kiến trúc, commit hash đã niêm phong. Cột phân tích của AI và SonarQube bị che mờ theo quy chế Blind (BR-31).

12. SCR-42: Không gian Hội đồng Chấm bảo vệ 45 phút (/cnc/sessions/:id) - TRÁI TIM HỆ THỐNG
- Top Sticky Header: Thông tin ca thi P.302, đồng hồ 45 phút đếm ngược nổi bật "28:15 còn lại" viền cam pastel, nút "Xem hồ sơ" và nút "Khóa đánh giá cá nhân" (icon Khóa, màu cam pastel #FB923C).
- 8 Tabs: 1. Điểm danh | 2. Demo | 3. Bắt lỗi | 4. Đánh giá | 5. Ma trận tam giác hóa (ACTIVE) | 6. Bảng điểm | 7. Biên bản | 8. Quyết định.
- Công tắc mô phỏng: "Xem trạng thái sau khi khóa (Lộ diện AI)".
- Bảng Ma trận Tam giác hóa 5 cột: Cột 1 Tiêu chí, Cột 2 Trụ GVHD, Cột 3 Trụ Hội đồng chấm, Cột 4 Trụ AI & SonarQube (chưa khóa thì phủ mờ kính sữa; đã khóa thì hiện rõ số liệu), Cột 5 Kết luận Đồng thuận.

--- [PHÂN HỆ 4: QUẢN LÝ ĐÀO TẠO & ADMIN] ---

13. SCR-18: Trình Soạn thảo Tiêu chí Đánh giá & Claims - PM (/pm/frameworks/:id)
- Tiêu đề: "Đặc tả Khung Tiêu chí & Nhận định Đánh giá Đồ án SE (v2.4)".
- Quản lý các nhóm tiêu chí: Kiến trúc phần mềm, Tiêu chuẩn mã nguồn, Kiểm thử tự động, Bảo mật.
- Mỗi Claim có: Mã nhận định (CLM-ARC-01), Neo chuẩn quốc tế (IEEE 1471, ISO 25010), Cấu hình công cụ đo tự động (SonarQube rule key + AI prompt schema), Trọng số điểm.

14. SCR-22: Cấu hình Chuỗi 5 Mốc Đánh giá - PM (/pm/milestones)
- Tiêu đề: "Quản lý Chuỗi Mốc Đánh giá & Vòng đời Đồ án · Fall 2026".
- Nút "Sao chép cấu hình từ kỳ trước (Clone)".
- Dãy 5 thẻ mốc trực quan: Review 1 (Đã xong), Review 2 (Đã xong), Hội đồng 1.1 (Đang mở), Hội đồng 1.2 (Sắp tới), Hội đồng 2 (Vòng sửa sai).
- Chi tiết cấu hình mốc: Hạn chót nộp bài, tỷ trọng điểm, tài liệu bắt buộc, điều kiện OGA tối thiểu.

15. SCR-26: Bảng Xếp lịch Hội đồng Kéo thả - PM (/pm/schedule/:roundId/board)
- Tiêu đề: "Bảng Điều phối Lịch Bảo vệ Hội đồng 1.1 · Fall 2026".
- Thanh trạng thái: "0 Xung đột lịch giảng viên phát hiện" (Tích xanh FPT). Nút "Chạy thuật toán xếp lịch tự động".
- Ma trận Lưới lịch: Cột là các Phòng thi (P.301, P.302, P.303), Hàng là các Ca thi (Ca 1: 08:00, Ca 2: 08:45, Ca 3: 09:45, Ca 4: 10:30). Thẻ ca thi hiển thị nhóm bảo vệ và thành phần 3 thầy cô hội đồng (tuân thủ BR-02 không trùng GVHD).

16. SCR-10: Quản trị Người dùng, Phân quyền & Audit Log - Admin (/admin/users)
- Tiêu đề: "Quản trị Tài khoản Người dùng & Nhật ký Phân quyền Hệ thống".
- Thống kê: 240 Sinh viên, 36 Giảng viên, 4 Chủ nhiệm bộ môn, 2 Quản trị viên.
- Bộ lọc theo Role và Trạng thái hoạt động. Nút "Đồng bộ từ hệ thống đào tạo FPT".
- Bảng danh sách tài khoản: Họ tên, Email @fpt.edu.vn, Vai trò chính, Nhóm đồ án được gán, Trạng thái ký Privacy Notice (BR-38), Nút xem Nhật ký thao tác (Audit Log).

Ensure seamless transitions, responsive desktop layout, clean rounded borders, and a breathtaking warm pastel peach and pure white academic SaaS aesthetic.
```
