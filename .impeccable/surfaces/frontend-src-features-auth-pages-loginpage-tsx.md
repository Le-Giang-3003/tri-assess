---
version: 1
slug: "frontend-src-features-auth-pages-loginpage-tsx"
primary_target: "frontend/src/features/auth/pages/LoginPage.tsx"
related_targets: ["frontend/src/features/usr/pages/AdminDashboardPage.tsx"]
---

# Surface brief — Sign in (SCR-01) và Admin home dashboard (SCR-03, role Admin)

Mode: **Operate**. Người dùng: mọi tài khoản đã import (đăng nhập); Admin vận hành kỹ thuật (dashboard).
Việc: đăng nhập bằng Google (đường chính), mật khẩu dự phòng, quên mật khẩu; Admin nắm nhanh tình trạng tài khoản, ai đang bị màn chặn thông báo xử lý dữ liệu, thay đổi 7 ngày gần nhất, và đi tới khu Admin.
Ràng buộc: nối API thật (auth.md, usr.md); tiếng Việt; sáng + tối theo hệ thống; từ 360 px; ba màu trụ chỉ mang nghĩa trụ.
Chưa quyết: nội dung SCR-03 cho PM/Lecturer/Student (ngoài phạm vi); các màn khu Admin chưa dựng nên hiện "chưa có màn hình".

## Direction contract

THESIS: Tờ đo tam giác — mỗi màn là một tờ bản đồ trắc địa trong khung neatline có vạch lưới; ba trụ là ba trạm đo cùng ngắm vào một nhận định. Từ chối bố cục admin SaaS mặc định (thẻ KPI số to + sidebar xám).

OWN-WORLD: Nền phim vẽ lạnh (không kem), tờ trắng xanh nhạt, mực navy #141a23 cho chữ và hành động duy nhất; đường kẻ tóc xám xanh; mốc trig △ = dấu logo. Teal/tím/cam chỉ cho Internal/External/Industry. Trạng thái mã hoá bằng nét gạch (chưa có = gạch thưa, bị chặn = gạch kép), không chỉ bằng màu. Bảng kiểu sổ đo ngoại nghiệp, số tabular. Raises: gạch thay màu (zone-sheets) · màu là ngôn ngữ cố định, một mực hành động (orienteering) · guide words ghi khoảng dữ liệu đang xem (lexicon) · name plate cố định cho mọi người dùng (character catalog).

STORY: Người dùng hiểu TriAssess xác minh một nhận định bằng ba nguồn và con người quyết định; đăng nhập bằng Google trong một lần bấm. Admin thấy ngay việc cần làm (người bị chặn, tài khoản vô hiệu, thay đổi lạ) và đi tiếp.

FIRST VIEWPORT: Login 1440: tờ trong neatline inset 24px, vạch lưới A–L / 1–8 ở mép. Trái ~58%: sơ đồ lưới tam giác — ba trạm có nhãn và mô tả, tia ngắm màu trụ hội tụ về điểm "Nhận định" với ellipse sai số, thước tỉ lệ. Phải ~42%: ô tiêu đề kẻ ô — logo, "Đăng nhập", nút Google navy (hành động chính), mật khẩu dự phòng gập lại, ghi chú liên hệ PM. Dashboard: thanh đầu tờ (dấu, tên tờ, name plate, theme, đăng xuất), rail = sơ đồ phân mảnh tờ; vùng chính: tiêu đề + guide words, sổ tài khoản theo role, trạm thông báo, nhật ký 7 ngày, chỉ mục tờ khu Admin.

FORM: Tờ bản đồ trắc địa / lưới tam giác — vị trí 3 trong danh sách 7 hướng; seed key c0b92154. Signature: tia ngắm vẽ vào và khép tam giác khi tải; đăng nhập lỗi thì điểm hội tụ lệch (sai số khép) rồi trở lại.

FINISH: unreviewed and undocumented is unfinished; this build ends with the finish review, the verdict, DESIGN.md, and every shipping raster carrying its provenance
