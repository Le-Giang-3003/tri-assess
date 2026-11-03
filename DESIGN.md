---
name: TriAssess
description: Hệ biển chỉ dẫn khuôn viên — mỗi màn đọc như biển chỉ dẫn của một trường đại học kiểu Swiss; ba trụ bằng chứng là ba tuyến màu; nền giấy ấm với nước đào nhạt.
colors:
  ink-navy: "#141a23"
  sign-white: "#ffffff"
  campus-grey: "#FFFDF9"
  pale-wash: "#FFF7ED"
  hover-wash: "#FFF7ED"
  muted-ink: "#525c6b"
  subtle-ink: "#636c7a"
  hairline: "#EBE3D9"
  input-stroke: "#858b95"
  alert-red: "#b42318"
  route-internal: "#0f766e"
  route-external: "#6d3a95"
  route-industry: "#a34a06"
  ink-navy-dark: "#e8ebf0"
  sign-dark: "#12161d"
  campus-dark: "#0b0e13"
  popover-dark: "#181d26"
  pale-wash-dark: "#1b212b"
  hover-wash-dark: "#1d2430"
  muted-ink-dark: "#a3acb9"
  subtle-ink-dark: "#8a94a3"
  hairline-dark: "#262d38"
  input-stroke-dark: "#6b7483"
  alert-red-dark: "#f2786d"
  route-internal-dark: "#4fb8ab"
  route-external-dark: "#bd94dc"
  route-industry-dark: "#e5a65c"
typography:
  display:
    fontFamily: "'Geist Variable', ui-sans-serif, system-ui, sans-serif"
    fontSize: "3rem"
    fontWeight: 600
    lineHeight: 1.1
    letterSpacing: "-0.025em"
  headline:
    fontFamily: "'Geist Variable', ui-sans-serif, system-ui, sans-serif"
    fontSize: "1.875rem"
    fontWeight: 600
    lineHeight: "2.25rem"
    letterSpacing: "-0.025em"
  title:
    fontFamily: "'Geist Variable', ui-sans-serif, system-ui, sans-serif"
    fontSize: "1.25rem"
    fontWeight: 600
    lineHeight: "1.75rem"
    letterSpacing: "-0.025em"
  body:
    fontFamily: "'Geist Variable', ui-sans-serif, system-ui, sans-serif"
    fontSize: "0.875rem"
    fontWeight: 400
    lineHeight: "1.25rem"
  body-lead:
    fontFamily: "'Geist Variable', ui-sans-serif, system-ui, sans-serif"
    fontSize: "1rem"
    fontWeight: 400
    lineHeight: 1.625
  label:
    fontFamily: "'Geist Variable', ui-sans-serif, system-ui, sans-serif"
    fontSize: "0.75rem"
    fontWeight: 500
    lineHeight: "1rem"
  figures:
    fontFamily: "'Geist Variable', ui-sans-serif, system-ui, sans-serif"
    fontSize: "0.875rem"
    fontWeight: 400
    fontFeature: "'tnum' 1, 'zero' 1"
rounded:
  sm: "0.225rem"
  md: "0.3rem"
  lg: "0.375rem"
  full: "9999px"
spacing:
  section-rule-gap: "12px"
  section-body-gap: "16px"
  cell-y: "10px"
  cell-x: "12px"
  control-x: "12px"
  grid-gutter: "40px"
  section-stack: "48px"
  page-x-mobile: "16px"
  page-x-tablet: "32px"
  page-x-desktop: "40px"
components:
  button-primary:
    backgroundColor: "{colors.ink-navy}"
    textColor: "{colors.sign-white}"
    typography: "{typography.body}"
    rounded: "{rounded.lg}"
    padding: "0 16px 0 6px"
    height: "48px"
  button-outline:
    backgroundColor: "{colors.sign-white}"
    textColor: "{colors.ink-navy}"
    typography: "{typography.body}"
    rounded: "{rounded.lg}"
    padding: "0 12px"
    height: "36px"
  button-outline-hover:
    backgroundColor: "{colors.hover-wash}"
  input:
    backgroundColor: "{colors.sign-white}"
    textColor: "{colors.ink-navy}"
    rounded: "{rounded.lg}"
    padding: "4px 10px"
    height: "40px"
  status-badge:
    textColor: "{colors.muted-ink}"
    typography: "{typography.label}"
    rounded: "{rounded.lg}"
    padding: "2px 8px"
  nav-item:
    textColor: "{colors.muted-ink}"
    typography: "{typography.body}"
    rounded: "{rounded.lg}"
    padding: "8px 12px"
  nav-item-active:
    backgroundColor: "{colors.hover-wash}"
    textColor: "{colors.ink-navy}"
  route-line:
    rounded: "{rounded.full}"
    height: "6px"
    width: "100%"
---

# Design System: TriAssess

## Overview

**Creative North Star: "Hệ biển chỉ dẫn khuôn viên"**

Mọi màn của TriAssess đọc như một tấm biển chỉ dẫn trong khuôn viên một trường đại học kiểu Swiss: mặt trắng, chữ mực navy căn trái trên lưới chặt, nhiều khoảng trắng, và ba trụ bằng chứng là ba tuyến màu. Người dùng là giảng viên, hội đồng, sinh viên và Admin vận hành một công cụ đánh giá; họ cần tìm đúng chỗ và đọc đúng con số, không cần được gây ấn tượng. Vì vậy hệ thống phẳng, thưa, và chỉ có một giọng nhấn: mực.

Một khu nội dung luôn mở như đầu biển: vạch mực 2px kéo ngang hết khu, tiêu đề căn trái ngay dưới, ghi chú phạm vi nhỏ nằm cuối hàng bên phải. Bên trong khu là bảng và danh sách kẻ tóc, không có thẻ nổi, không có thẻ lồng thẻ. Màu chỉ xuất hiện khi mang nghĩa: teal, tím, cam là tuyến Internal, External, Industry; đỏ là lỗi hoặc người đang bị chặn. Mọi thứ khác là mực, xám và trắng.

Thế giới này thay thế toàn bộ bản "Tờ đo tam giác" trước đó; thứ duy nhất được giữ lại (theo yêu cầu của chủ dự án) là hình tam giác ba đỉnh chụm về một nhận định, vẽ lại theo ngôn ngữ biển chỉ dẫn (thành phần Evidence Triangle). Đã bị từ chối có chủ ý: dashboard SaaS mặc định (hàng thẻ KPI, thẻ lồng thẻ) và mọi kiểu hoá trang bản vẽ (khung viền bản đồ, nhãn lưới lộ, gạch chéo hoạ tiết, sơ đồ lưới trắc địa).

**Key Characteristics:**
- Mặt trắng, nền phụ xám rất nhạt; chữ và một hành động chính bằng mực navy.
- Mỗi khu mở bằng vạch mực 2px và tiêu đề căn trái.
- Ba màu trụ chỉ là vạch tuyến 6px, luôn kèm tên trụ.
- Trạng thái luôn là chữ; không mã hoá bằng màu hay hoạ tiết.
- Icon lucide 16px, nét 1.75, luôn đi cùng chữ nhìn thấy được (hoặc tooltip khi thanh bên thu gọn).
- Phẳng: không bóng, trừ bóng mềm của menu thả xuống.
- Sáng và tối theo hệ điều hành, có menu tay Sáng / Tối / Theo hệ thống.

## Colors

Bảng màu gần như đơn sắc: mực navy trên trắng, đặt trên nền giấy ấm; một nước đào nhạt làm nền phụ; ba màu tuyến dành riêng cho ba trụ, một màu đỏ cho lỗi. Mọi màu có cặp sáng/tối, đổi qua **một** cơ chế duy nhất: lớp `.dark` trên `<html>` (`stores/theme.ts`). Không thêm khối `@media (prefers-color-scheme)` hay `[data-theme]` nào khác.

Chọn ngày 2026-11-03 (sau critique 22/40): giữ cảm giác ấm của bản "cam đào" nhưng trả hành động chính về mực navy, vì chữ trắng trên cam đào `#FB923C` chỉ đạt 2.3:1 và cam đào trùng họ với tuyến Industry. Riêng cụm đăng nhập (`AuthLayout`) giữ bảng cam cũ qua `[data-palette='legacy']` cho tới khi được thiết kế lại.

### Primary
- **Mực navy** (`ink-navy`; tối: `ink-navy-dark`): chữ, nút hành động chính (đăng nhập Google), vạch mở khu 2px, vòng focus 2px. Ở chế độ tối mực đảo thành gần-trắng và nút chính thành nền sáng chữ tối.

### Secondary
- **Tuyến Internal — teal** (`route-internal`): chỉ cho trụ Internal.
- **Tuyến External — tím** (`route-external`): chỉ cho trụ External.
- **Tuyến Industry — cam đất** (`route-industry`): chỉ cho trụ Industry.

### Tertiary
- **Đỏ cảnh báo** (`alert-red`; tối: `alert-red-dark`): viền và icon của thông báo lỗi API, chữ lỗi của trường nhập, phần "đang bị chặn" của thanh tỉ lệ xác nhận thông báo.

### Neutral
- **Trắng biển** (`sign-white`; tối: `sign-dark`): nền trang, header, sidebar, cột đăng nhập.
- **Giấy ấm** (`campus-grey`; tối: `campus-dark`): nền trang phía sau các khu (`--canvas`).
- **Nước đào** (`pale-wash`, `hover-wash`; tối: `pale-wash-dark`, `hover-wash-dark`): nền ghi chú trong dòng, khung skeleton, rãnh thanh tỉ lệ, dòng tổng; hover của nút viền, mục điều hướng đang chọn, mục menu được trỏ.
- **Mực nhạt** (`muted-ink`; tối: `muted-ink-dark`): chữ phụ, tiêu đề cột bảng, email trong bảng tên, nhãn trạng thái.
- **Mực mờ** (`subtle-ink`; tối: `subtle-ink-dark`): mục điều hướng không bấm được (màn chưa dựng).
- **Kẻ tóc** (`hairline`; tối: `hairline-dark`): mọi viền 1px, đường phân dòng bảng và danh sách.
- **Viền ô nhập** (`input-stroke`; tối: `input-stroke-dark`): viền ô nhập, màu thanh cuộn.
- **Popover tối** (`popover-dark`): nền menu thả xuống ở chế độ tối (ở chế độ sáng là trắng).

### Named Rules
**The One Ink Rule.** Hành động chính là mực navy đặc, mỗi màn tối đa một. Không có màu thương hiệu thứ hai cho nút, link hay mục đang chọn; nhấn bằng độ đậm và nền mực, không bằng màu.

**The Route Line Rule.** Teal, tím, cam chỉ xuất hiện dưới dạng vạch tuyến cao 6px, bo tròn hai đầu, nằm ngay trên tên trụ in đậm. Hai ngoại lệ: ba mảnh của dấu logo TriAssess, và ba tia + ba mốc đỉnh của Evidence Triangle — cả hai chính là ba trụ. Không dùng ba màu này cho trạng thái, danh mục khác, nền, chữ hay trang trí.

**The Peach Wash Rule.** Cam đào chỉ là **nền** nhạt. Không bao giờ là chữ, viền, icon, nút hay vòng focus. Ngoại lệ duy nhất: vạch mở khu 2px gradient cam FPT (dấu ấn trường) — nó luôn kéo hết bề ngang khu và không kèm tên trụ, nên không lẫn với vạch tuyến Industry 6px.

**The Red Means Wrong Rule.** Đỏ chỉ cho lỗi và người đang bị chặn. Không dùng đỏ để trang trí hay nhấn mạnh, và không dùng cho việc *chưa làm* hay *đang chờ* (đó là trạng thái trung tính).

## Typography

**Display Font:** Geist Variable (với ui-sans-serif, system-ui, sans-serif)
**Body Font:** Geist Variable (cùng họ)

**Character:** Một họ grotesk duy nhất, như chữ trên biển chỉ dẫn: thứ bậc tạo bằng cỡ và độ đậm 600, khoảng chữ hơi siết ở tiêu đề, không bao giờ in hoa toàn bộ hay giãn chữ.

### Hierarchy
- **Display** (600, 1.875rem → 2.25rem → 3rem theo sm/xl, line-height 1.1, -0.025em): câu tuyên bố ở cột giới thiệu màn trước đăng nhập; tối đa 20ch, `text-wrap: balance`.
- **Headline** (600, 1.875rem, 2.25rem): tiêu đề trang (`h1`) như "Bảng vận hành", "Đăng nhập".
- **Title** (600, 1.25rem, 1.75rem, -0.025em): tiêu đề khu (`h2`) ngay dưới vạch mực.
- **Body** (400, 0.875rem, 1.25rem): chữ chính của bảng, danh sách, nút, điều hướng. Mô tả giới hạn 54–60ch.
- **Body lead** (400, 1rem, 1.625): đoạn giới thiệu ở màn trước đăng nhập.
- **Label** (500, 0.75rem, 1rem): tiêu đề cột bảng, nhãn nhóm điều hướng, ghi chú phạm vi của khu, nhãn trạng thái. Chữ thường, không giãn.

### Named Rules
**The Figures Rule.** Số, giờ, mã lỗi, traceId và khoảng thời gian luôn mang lớp `.figures` (`tabular-nums slashed-zero`); cột số căn phải.

**The Weight-Not-Size Rule.** Không có chữ số khổng lồ kiểu KPI. Con số quan trọng nhất của một khu (ví dụ số người bị chặn) chỉ lên cỡ Title, 600, và luôn đi kèm câu giải thích.

## Layout

Lưới 12 cột từ `xl` (1280px); dưới đó mọi khu xếp một cột. Màn trước đăng nhập chia 7/5 từ `lg` (1024px): trái là cột giới thiệu nền xám khuôn viên, phải là cột thao tác nền trắng với khối nội dung rộng tối đa 24rem; dưới `lg` khối đăng nhập lên đầu.

Khung sau đăng nhập: không có header ở desktop. Thanh bên trắng dính cao hết màn từ `lg`, rộng 256px hoặc thu gọn còn 64px (chỉ icon), nhớ lựa chọn trong `localStorage`; trên cùng là logo, giữa là điều hướng, đáy là thanh người dùng; nút thu/phóng là tay nắm 24px nằm trên mép phải, ngang hàng logo. Dưới `lg` có header dính 56px (nút "Menu" có chữ, logo, tên trang) và thanh bên thành ngăn kéo trái rộng min(18rem, 85vw), thanh người dùng ở đáy ngăn kéo. Vùng chính rộng tối đa 1400px, lề ngang 16/32/40px theo mobile/sm/lg, trên 32px dưới 64px.

Nhịp dọc: vạch mực → tiêu đề 12px, tiêu đề → nội dung 16px, giữa các khu 48px, giữa hai cột 40px. Ô bảng đệm 10px dọc, 12px ngang. Bảng nhiều cột dưới `sm` (640px) đổi thành danh sách hai tầng để vừa 360px.

## Elevation & Depth

Hệ thống phẳng. Vùng được tách bằng kẻ tóc 1px, vạch mực 2px hoặc một nền nước đào, không bằng độ cao. Một khu (Section) là tấm biển trắng có khung kẻ tóc đặt trên nền giấy ấm — khung chỉ để tách khỏi nền, không đổ bóng, không lồng khung trong khung. Header dính dùng nền trắng 95% với `backdrop-blur-sm` để chữ cuộn qua không tranh nhau; đó là lớp phủ chức năng, không phải bóng.

### Shadow Vocabulary
- **Bóng menu thả xuống** (`box-shadow: 0 8px 24px -12px rgb(20 26 35 / 0.35)`): chỉ cho nội dung menu thả xuống (menu giao diện) để tách nó khỏi trang khi nó trôi trên nội dung.

### Named Rules
**The Flat Sign Rule.** Không bóng, không thẻ nổi. Bóng duy nhất được phép là bóng mềm của menu thả xuống.

## Shapes

Góc bo nhỏ 6px (`--radius: 0.375rem`) cho nút, ô nhập, nhãn trạng thái, menu, mục điều hướng và ghi chú trong dòng; mục bên trong menu bo 0.225rem. Vạch tuyến trụ và thanh tỉ lệ bo tròn hai đầu. Vạch mở khu là nét thẳng 2px không bo. Viền luôn 1px kẻ tóc; đường chia trong danh sách là `divide-y` kẻ tóc.

## Components

### Buttons
Biển hướng dẫn bấm được: phẳng, viền mảnh, luôn có chữ.
- **Shape:** góc bo nhỏ (0.375rem).
- **Primary:** nền mực navy, chữ trắng, cao 48px, rộng hết cột; bên trái là ô trắng 36px chứa chữ G của Google, bên phải mũi tên trượt 2px khi hover. Hover giảm còn 90% mực, nhấn lún 1px.
- **Outline (mặc định cho mọi hành động phụ):** viền kẻ tóc, nền trong, cao 36px, đệm ngang 12px, icon 16px + chữ cách 8px; hover và trạng thái mở nền nước hover. Disabled mờ 60%.
- **Text link:** chữ gạch chân lệch 2px, hover bỏ gạch ("Thử lại", "Quên mật khẩu").
- **Focus:** viền ngoài 2px màu mực, lệch 2px — một kiểu duy nhất cho nút, ô nhập, link và mục điều hướng; mục trong menu thả xuống dùng viền 2px lõm vào trong (`-outline-offset-2`).

### Inputs / Fields
- **Style:** viền 1px màu viền ô nhập, nền trong, bo 0.375rem, cao 40px trong form đăng nhập.
- **Focus:** viền ngoài 2px màu mực, lệch 2px (như nút).
- **Error:** viền đỏ cảnh báo, chữ lỗi 0.75rem đỏ ngay dưới, nối bằng `aria-describedby`.

### Navigation
- **Sidebar:** mục là icon 16px + nhãn, đệm 8px × 12px, bo 0.375rem; nghỉ ở mực nhạt, hover và đang chọn nền nước hover chữ mực, đang chọn đậm 500. Nhóm có nhãn nhóm chữ Label.
- **Tay nắm thu/phóng:** ô vuông 24px bo 0.375rem, viền kẻ tóc, nền trang, icon 14px mực nhạt, đè lên mép phải thanh bên ngang hàng logo; `aria-label` + tooltip "Thu gọn thanh bên" / "Mở rộng thanh bên", `aria-expanded`.
- **Thu gọn:** mục chỉ còn icon căn giữa, tên vẫn có cho trình đọc màn hình (sr-only) và hiện ở tooltip mực bên phải khi hover hoặc focus; nhãn nhóm thành một kẻ tóc.
- **Mục chưa dựng:** vẫn hiện, focus được (`role="link"`, `aria-disabled`), màu mực mờ, dòng trạng thái chữ bên dưới ("Chưa có màn hình", "Chưa có API"); tooltip ghi tên · trạng thái và mô tả.
- **Mobile:** ngăn kéo Radix Dialog từ trái, nền mờ mực 30%, nút "Đóng" có chữ.

### User Menu
- **Trigger:** thanh ở đáy thanh bên: ô vuông mực 32px chứa chữ cái đầu của tên, họ tên 0.875rem 500 và các role 0.75rem mực nhạt, mũi tên lên-xuống. Thu gọn thì chỉ còn ô chữ cái, tên ở tooltip.
- **Nội dung:** menu thả xuống (như Theme Menu): đầu menu là họ tên, email, role; rồi "Tài khoản của tôi", "Đổi mật khẩu" (hoặc "Đặt mật khẩu dự phòng" khi chưa có), nhóm radio "Giao diện", "Đăng xuất". Chọn "Đổi mật khẩu" đưa focus thẳng vào ô mật khẩu hiện tại.

### Theme Menu
- **Trigger:** nút viền cao 36px với icon chế độ hiện tại + chữ ("Theo hệ thống", "Sáng", "Tối"). Trong app, cùng ba lựa chọn nằm trong User Menu.
- **Nội dung:** menu thả xuống nền popover, viền kẻ tóc, bo 0.375rem, rộng tối thiểu 11rem, bóng menu thả xuống; nhãn "Giao diện", ba mục radio icon + chữ, dấu tích cho mục đang chọn.

### Section (signature)
Đầu biển chỉ dẫn. Tấm trắng khung kẻ tóc bo 0.375rem; vạch 2px **gradient cam FPT** (`#f37021` → `#fbb47a`, dấu ấn FPT, chủ dự án chọn 2026-11-03) kéo hết bề ngang khu, cách 12px là tiêu đề Title căn trái; ghi chú phạm vi (Label, `.figures`, mực nhạt) nằm cuối hàng, căn theo đường chân chữ. Nội dung bắt đầu sau 16px.

### Evidence Triangle (signature)
Ở cột giới thiệu của màn trước đăng nhập, đứng bên trái danh sách ba trụ (danh sách làm chú giải). Ba đỉnh là mốc △ có chấm tâm (cùng hình dấu logo) màu trụ, nối nhau bằng cạnh nét đứt mực mờ; từ mỗi đỉnh một tia 2px màu trụ chụm về dấu cộng mực ở điểm nhận định, chú thích "Nhận định" kéo ra ngoài cạnh phải bằng đường dẫn 1px. Tên đỉnh là chữ mực 600, chữ thường. Khi tải, ba tia vẽ vào cùng nhịp 0 / 120 / 240ms với vạch tuyến bên cạnh. Không có lưới, thước tỉ lệ hay cung góc.

### Route Line (signature)
Vạch tuyến 6px, rộng hết cột, bo tròn hai đầu, màu trụ; dưới nó là tên trụ đậm và một dòng mô tả. Khi tải trang ba vạch kéo dài từ trái sang: `scaleX(0 → 1)` trong 600ms, `cubic-bezier(0.16, 1, 0.3, 1)`, trễ 0 / 120 / 240ms. Vạch đã hiện đủ ở trạng thái cuối; `prefers-reduced-motion` rút mọi animation và transition về 0.01ms.

### Name Plate
Hình dạng cố định của một người ở mọi màn: họ tên 0.875rem 500 trên, email (· role hoặc IP bằng `.figures`) 0.75rem mực nhạt dưới, cả hai cắt bằng dấu ba chấm. Hành động của hệ thống ghi "Hệ thống" nghiêng mực nhạt, vẫn kèm dòng meta (IP) bên dưới.

### Problem Notice
Lỗi API trong dòng: viền đỏ 40%, bo 0.375rem, đệm 10px × 12px, icon vòng tròn cảnh báo đỏ 16px, thông điệp mực, dưới là mã lỗi và traceId bằng `.figures` mực nhạt, rồi hành động (thường là "Thử lại").

### Ledger Table
Bảng kẻ tóc ngang, không viền dọc, không nền sọc: tiêu đề cột Label mực nhạt có kẻ dưới, mỗi dòng kẻ dưới, dòng tổng đậm 600 không kẻ. Cột số căn phải bằng `.figures`. Skeleton là thanh nước xám nhạt cao 12px nhấp nháy.

### Status Tag
Trạng thái luôn là chữ trong khung kẻ tóc bo tròn hai đầu, Label 500, chấm 6px trước chữ. Ba giọng: trung tính (viền tóc, mực nhạt), `strong` (mực đặc, chữ trắng — trạng thái người xem cần chú ý như "Hoàn thành", "Baseline"), `alert` (viền đỏ 50%, chữ đỏ — chỉ cho lỗi hoặc mâu thuẫn như "Demo mâu thuẫn", "Chưa gắn").

### Inline Confirm
Hành động khó đảo ngược không mở hộp thoại: bấm lần đầu, nút nở thành khung kẻ tóc chứa một câu nói rõ hậu quả (tối đa 64ch), ô nhập lý do nếu cần, nút xác nhận mực đặc và Huỷ. Lỗi giữ khung mở để thử lại.

### Lifecycle Ladder
Vòng đời mốc là một hàng bậc nối bằng vạch mực: bậc đã qua và bậc hiện tại có vạch mực đặc, bậc hiện tại chữ đậm; bậc chưa tới vạch tóc, chữ mực nhạt — "bạn đang ở đây" của biển chỉ dẫn.

### Pillar Label
Cột dữ liệu thuộc một trụ (bảng use case: nhóm khai / hội đồng demo / đọc code) mở bằng vạch tuyến 6px màu trụ trên tên trụ, kèm ghi chú nguồn mực nhạt. Màu trụ chỉ ở vạch, không bao giờ tô ô dữ liệu.

### Team Tabs
Ba màn của một nhóm (phiếu · use case & demo · truy vết) là hàng tab chữ trên kẻ tóc; tab đang mở gạch chân mực 2px và chữ 500. Cuộn ngang được dưới 640px, không xuống dòng.

## Do's and Don'ts

### Do:
- **Do** mở mọi khu nội dung bằng vạch mực 2px và tiêu đề căn trái (thành phần Section).
- **Do** dùng màu trụ chỉ cho vạch tuyến 6px ngay trên tên trụ, và cho dấu logo.
- **Do** ghi trạng thái bằng chữ: dòng chữ thứ hai trong điều hướng.
- **Do** hiện dữ liệu trống hoặc chưa tồn tại bằng chữ ("Chưa có", "Không có", "(trống)", "không có IP") thay vì ẩn dòng hay ô đó.
- **Do** đặt mọi icon lucide 16px cạnh chữ nhìn thấy được; nút chỉ-icon phải có chữ sr-only và `title`.
- **Do** mang `.figures` cho mọi số, giờ, mã và căn phải cột số.
- **Do** giữ một hành động mực đặc mỗi màn; hành động phụ là nút viền có chữ.
- **Do** để giao diện theo hệ điều hành mặc định, kèm menu Sáng / Tối / Theo hệ thống có chữ.
- **Do** đổi bảng nhiều cột thành danh sách hai tầng dưới 640px.

### Don't:
- **Don't** dựng hàng thẻ KPI, thẻ lồng thẻ hay số khổng lồ.
- **Don't** đổ bóng cho thẻ, nút hay khu; bóng chỉ thuộc về menu thả xuống.
- **Don't** dùng teal, tím, cam cho trạng thái, danh mục, nền hay chữ.
- **Don't** mã hoá trạng thái bằng màu hay hoạ tiết.
- **Don't** để icon đứng một mình không có chữ.
- **Don't** mang lại hoá trang bản vẽ kỹ thuật: khung viền bản đồ, nhãn lưới lộ, gạch chéo, thước tỉ lệ, lưới trắc địa. Evidence Triangle là sơ đồ, không phải tờ bản đồ.
- **Don't** in hoa toàn bộ hay giãn chữ cho nhãn; nhãn là chữ thường 0.75rem.
