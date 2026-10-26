---
name: TriAssess
description: Tờ đo tam giác — mỗi màn là một tờ bản đồ trắc địa; ba trụ bằng chứng là ba trạm cùng ngắm vào một nhận định.
colors:
  ink-navy: "#141a23"
  sheet: "#f7f9fb"
  drafting-film: "#e8ecf1"
  paper-white: "#ffffff"
  muted-ink: "#4b5565"
  subtle-ink: "#677283"
  hairline-rule: "#c7d0da"
  grid-line: "#e1e6ec"
  input-stroke: "#aab5c2"
  wash: "#eef1f5"
  hover-wash: "#e7ebf0"
  misclosure-red: "#b42318"
  pillar-internal: "#0f766e"
  pillar-external: "#6d3a95"
  pillar-industry: "#a34a06"
  ink-navy-dark: "#e7ebf0"
  sheet-dark: "#10151d"
  drafting-film-dark: "#0a0d13"
  paper-dark: "#151b25"
  muted-ink-dark: "#a6b0be"
  subtle-ink-dark: "#8692a3"
  hairline-rule-dark: "#2c3646"
  grid-line-dark: "#19202c"
  misclosure-red-dark: "#f2786d"
  pillar-internal-dark: "#4fb8ab"
  pillar-external-dark: "#bd94dc"
  pillar-industry-dark: "#e5a65c"
typography:
  headline:
    fontFamily: "'Geist Variable', ui-sans-serif, system-ui, sans-serif"
    fontSize: "1.75rem"
    fontWeight: 600
    lineHeight: "2rem"
    letterSpacing: "-0.025em"
  title:
    fontFamily: "'Geist Variable', ui-sans-serif, system-ui, sans-serif"
    fontSize: "0.95rem"
    fontWeight: 600
    lineHeight: 1.25
    letterSpacing: "-0.025em"
  body:
    fontFamily: "'Geist Variable', ui-sans-serif, system-ui, sans-serif"
    fontSize: "0.875rem"
    fontWeight: 400
    lineHeight: 1.43
  body-strong:
    fontFamily: "'Geist Variable', ui-sans-serif, system-ui, sans-serif"
    fontSize: "0.875rem"
    fontWeight: 500
    lineHeight: 1.43
  label:
    fontFamily: "'Geist Variable', ui-sans-serif, system-ui, sans-serif"
    fontSize: "0.75rem"
    fontWeight: 500
    lineHeight: 1.33
  figures:
    fontFamily: "'Geist Variable', ui-sans-serif, system-ui, sans-serif"
    fontSize: "0.875rem"
    fontWeight: 400
    fontFeature: "tabular-nums slashed-zero"
  grid-label:
    fontFamily: "'Geist Variable', ui-sans-serif, system-ui, sans-serif"
    fontSize: "10px"
    fontWeight: 400
    lineHeight: 1
    fontFeature: "tabular-nums slashed-zero"
  station-label:
    fontFamily: "'Geist Variable', ui-sans-serif, system-ui, sans-serif"
    fontSize: "13px"
    fontWeight: 600
    letterSpacing: "0.14em"
rounded:
  none: "0px"
spacing:
  neatline-gap: "3px"
  frame-sm: "12px"
  frame: "20px"
  row: "10px"
  inset-x: "16px"
  sheet-x: "28px"
  inset-gap-x: "24px"
  inset-gap-y: "40px"
  survey-cell: "48px"
components:
  button-primary:
    backgroundColor: "{colors.ink-navy}"
    textColor: "{colors.sheet}"
    rounded: "{rounded.none}"
    padding: "0 16px 0 6px"
    height: "48px"
  button-secondary:
    backgroundColor: "transparent"
    textColor: "{colors.ink-navy}"
    rounded: "{rounded.none}"
    height: "40px"
  button-tool:
    backgroundColor: "transparent"
    textColor: "{colors.ink-navy}"
    rounded: "{rounded.none}"
    padding: "0 12px"
    height: "36px"
  button-tool-hover:
    backgroundColor: "{colors.hover-wash}"
  input-field:
    backgroundColor: "{colors.paper-white}"
    textColor: "{colors.ink-navy}"
    rounded: "{rounded.none}"
    height: "40px"
    padding: "4px 10px"
  sheet-index-item:
    backgroundColor: "transparent"
    textColor: "{colors.ink-navy}"
    typography: "{typography.body}"
    padding: "10px 12px"
  sheet-index-item-open:
    backgroundColor: "{colors.ink-navy}"
    textColor: "{colors.sheet}"
  inset:
    backgroundColor: "{colors.sheet}"
    rounded: "{rounded.none}"
    padding: "12px 16px 16px"
  theme-toggle-active:
    backgroundColor: "{colors.ink-navy}"
    textColor: "{colors.sheet}"
    size: "28px"
---

# Design System: TriAssess

## Overview

**Creative North Star: "Tờ đo tam giác"**

Mỗi màn hình là một tờ bản đồ trắc địa: tờ trắng xanh đặt trên nền phim vẽ lạnh, bao trong khung neatline có vạch lưới A–M / 1–8 ở mép. Ba trụ bằng chứng (Internal, External, Industry) là ba trạm đo cùng ngắm vào một nhận định; giao diện mượn ngôn ngữ của tờ đo ngoại nghiệp — nét kẻ tóc, ô inset có tiêu đề đặt trên nét khung, sổ ghi số thẳng cột, ký hiệu gạch chéo cho vùng chưa khảo sát — thay cho bố cục admin SaaS mặc định (thẻ KPI số to, sidebar xám, thẻ nổi có bóng).

Hệ thống ở chế độ Operate: mật độ vừa, đọc nhanh, phẳng hoàn toàn. Một mực navy duy nhất mang chữ và mọi hành động chính; màu khác chỉ xuất hiện khi nó *có nghĩa*: ba màu trụ cho ba trụ, đỏ cho lỗi và trạng thái bị chặn. Trạng thái được mã hoá bằng nét gạch và nhãn, không bao giờ chỉ bằng màu. Sáng và tối là hai bản in của cùng một tờ, mặc định theo hệ thống.

Chuyển động có một ngữ pháp duy nhất: nét vẽ. Tia ngắm vẽ vào khi tải (760ms), và khi đăng nhập lỗi điểm hội tụ lệch đi — sai số khép hiện trong chính sơ đồ — rồi trở lại. `prefers-reduced-motion` tắt mọi animation và transition.

**Key Characteristics:**
- Khung neatline viền kép, nhãn ô lưới A–M / 1–8 ở mép (ẩn dưới `sm`).
- Một mực hành động: navy `#141a23` (bản tối: `#e7ebf0`).
- Ba màu trụ là ngôn ngữ cố định, chỉ dành cho ba trụ.
- Trạng thái bằng nét gạch: gạch thưa / gạch kép.
- Bảng là sổ đo: số tabular, dòng kẻ, không thẻ lồng thẻ.
- Góc vuông, không bóng, không gradient trang trí.

## Colors

Bảng màu lạnh, gần đơn sắc: nền phim xám xanh, tờ trắng xanh, mực navy; ba màu trụ lấy nguyên từ dấu logo.

### Primary
- **Mực navy** (`ink-navy`): chữ chính, viền neatline trong, nút hành động chính (Đăng nhập bằng Google), ô "tờ đang mở" của rail, nút đang chọn của ThemeToggle, vòng focus. Ở bản tối đảo thành `ink-navy-dark` — mực sáng trên tờ tối. Đây là màu hành động duy nhất của hệ.

### Secondary — ba màu trụ
- **Teal Internal** (`pillar-internal`; tối `pillar-internal-dark`): trụ Internal — nhóm khai, GVHD xác nhận.
- **Tím External** (`pillar-external`; tối `pillar-external-dark`): trụ External — hội đồng quan sát trực tiếp.
- **Cam đất Industry** (`pillar-industry`; tối `pillar-industry-dark`): trụ Industry — Analytics Engine, quy tắc, AI.

Ba màu này xuất hiện ở dấu logo, tia ngắm và mốc trig của sơ đồ, nét chú giải trụ. Token `chart-1..3` trỏ đúng ba màu này nên biểu đồ cũng chỉ được dùng chúng cho dữ liệu theo trụ.

### Tertiary
- **Đỏ sai số khép** (`misclosure-red`; tối `misclosure-red-dark`): lỗi API (viền `ProblemNotice` 40% opacity, icon), lỗi field, ellipse sai số khi đăng nhập lỗi, nét gạch kép của người đang bị chặn. Không dùng để trang trí hay nhấn mạnh.

### Neutral
- **Phim vẽ** (`drafting-film`): nền `body` và thanh đầu tờ (95% + blur) — mặt bàn dưới tờ.
- **Tờ** (`sheet`): mặt tờ trong neatline, rail, nền tiêu đề Inset (để che nét khung).
- **Giấy trắng** (`paper-white`): nền ô nhập liệu, popover.
- **Mực phụ** (`muted-ink`): chú thích, tiêu đề cột, guide words, email trong NamePlate.
- **Mực nhạt** (`subtle-ink`): nhãn ô lưới, nét đứt của lưới tam giác, ô gạch ở rail.
- **Nét kẻ tóc** (`hairline-rule`): mọi viền, dòng kẻ bảng, khung Inset, viền neatline ngoài.
- **Lưới** (`grid-line`): ô lưới 48px của mặt sơ đồ.
- **Viền nhập liệu** (`input-stroke`): viền ô input, đậm hơn nét kẻ để đạt tương phản điều khiển.
- **Rửa nhạt** (`wash`) và **rửa hover** (`hover-wash`): khung skeleton, hộp thông tin, nền hover của nút công cụ và ô chỉ mục.

### Named Rules
**The One Ink Rule.** Hành động chính luôn là mực navy đặc. Không có màu thương hiệu thứ hai cho nút, link hay trạng thái chọn; nhấn mạnh bằng độ đậm và nền mực, không bằng màu.

**The Pillar Color Rule.** Teal / tím / cam chỉ mang nghĩa Internal / External / Industry, luôn kèm tên trụ. Không dùng chúng cho trạng thái, danh mục khác, biểu đồ không theo trụ hay trang trí.

**The Hatch-Not-Hue Rule.** Trạng thái mã hoá bằng nét gạch kèm nhãn chữ: gạch thưa (`hatch`, đường -45° 32% `currentColor`, bước 6px) = có API nhưng chưa có màn / không hoạt động / vô hiệu hoá; gạch kép (`hatch-dense`, chéo hai chiều bước 4px) = bị chặn / chưa có API. Màu chỉ là lớp thứ hai.

## Typography

**Display Font:** không có — hệ không dùng display face riêng.
**Body Font:** Geist Variable (với `ui-sans-serif, system-ui, sans-serif`)
**Label/Mono Font:** cùng Geist, bật `tabular-nums slashed-zero` cho số.

**Character:** Một họ sans hình học, trung tính như chữ in trên tờ bản đồ; thứ bậc đến từ độ đậm (500/600) và nét kẻ, không từ kích thước lớn.

### Hierarchy
- **Headline** (600, 1.5rem → 1.75rem từ `sm`, tracking -0.025em): tên tờ — "Bảng vận hành", "Đăng nhập". Một cái mỗi màn.
- **Title** (600, 0.95rem, tracking -0.025em): tiêu đề Inset, đặt trên nét khung.
- **Body** (400 / 500, 0.875rem): nội dung bảng, mô tả, rail. Ghi chú giới hạn khoảng 52ch.
- **Label** (500, 0.75rem): tiêu đề cột bảng (mực phụ), guide words, mã lỗi + traceId, chú giải.
- **Figures** (`.figures`): mọi số đếm, giờ, ngày, mã, id, IP, phiên bản — số thẳng cột, số 0 có gạch.
- **Grid label** (10px, mực nhạt): nhãn ô lưới ở mép neatline.
- **Station label** (13px, 600, chữ hoa, tracking 0.14em, màu trụ): chỉ dùng cho tên trạm trong sơ đồ lưới tam giác — chữ ghi trên bản đồ, không phải nhãn mục.

### Named Rules
**The Ledger Figures Rule.** Số, giờ và mã luôn mang `.figures`; cột số căn phải. Một con số không thẳng cột là một con số chép sai sổ.

**The Weight-Not-Size Rule.** Không có chữ số khổng lồ kiểu KPI. Số quan trọng nhất trên dashboard (số người bị chặn) chỉ lên 1.125rem, 600 — nổi bằng độ đậm và câu đi kèm.

## Layout

**Tờ trong khung neatline.** `SheetFrame` đặt tờ trên nền phim với lề 12px (20px từ `sm`); viền kép gồm nét tóc ngoài, khe 3px, nét mực 1.5px (80% opacity) trong. Nhãn ô lưới A–M (bỏ I) ở mép trên/dưới và 1–8 ở mép trái/phải, `aria-hidden`, ẩn dưới `sm`.

**Đăng nhập (AuthSheet).** Lưới hai cột từ `lg`: mặt sơ đồ `1.35fr` (lưới 48px, sơ đồ tam giác, chú giải ba trụ) | ô tiêu đề kẻ ô `minmax(380px, 1fr)` (logo, thao tác, ghi chú + ThemeToggle). Dưới `lg` ô tiêu đề lên trước, sơ đồ xuống dưới và thu còn tối đa 240px cao để thao tác đăng nhập ở ngay đầu.

**Sau đăng nhập (AppShell).** Thanh đầu tờ cao 56px, sticky (dấu, tên tờ, NamePlate, ThemeToggle, Đăng xuất). Rail "sơ đồ phân mảnh tờ" rộng 240px, sticky, hiện từ `lg`; dưới `lg` là drawer Radix Dialog `min(18rem, 85vw)` từ trái với overlay mực 30%. Nội dung tờ: lưới 12 cột từ `xl` (Tài khoản 7 | Thông báo 5 | Nhật ký 12 | Khu Admin 12), một cột dưới `xl`; khoảng cách giữa Inset 24px ngang, 40px dọc.

**Nhịp.** Dòng sổ 10px trên/dưới; Inset đệm 12/16/16px; tờ đệm 16px (28px từ `sm`). Dùng được từ 360px: nhật ký thay đổi chuyển từ bảng 5 cột sang danh sách hai tầng dưới `sm`; cột thanh tỉ lệ của sổ tài khoản ẩn dưới `sm`.

## Elevation & Depth

Hoàn toàn phẳng. Không có `box-shadow` nào trong mã đã ship. Chiều sâu chỉ có hai lớp: tờ (`sheet`) đặt trên phim (`drafting-film`), phân tách bằng nét kẻ. Lớp nổi duy nhất là drawer điều hướng trên mobile, tách bằng overlay mực 30% và viền tóc, không bằng bóng. Thanh đầu tờ dùng phim 95% + `backdrop-blur-sm` để nội dung cuộn qua vẫn đọc như mặt bàn.

### Named Rules
**The Flat Sheet Rule.** Không bóng, không thẻ nổi. Một vùng được tách ra bằng nét kẻ tóc hoặc khung Inset, không bằng độ cao.

## Shapes

Góc vuông tuyệt đối (`rounded.none`) trên mọi bề mặt đã ship: nút, input, Inset, rail, ThemeToggle, thanh tỉ lệ, ô chỉ mục. Hình học riêng của thế giới: viền neatline kép, mốc trig △ có chấm tâm (cũng là hình của dấu logo), tia ngắm nét tròn đầu 1.75px, nét đứt `2 6` cho cạnh chưa khép, ellipse sai số nét đứt `3 3`, thước tỉ lệ ô đen trắng xen kẽ. Ô gạch trạng thái là hình chữ nhật 16×10px (20×12px ở rail) có viền tóc.

## Components

### Buttons
Hành động thẳng, vuông, đặc mực; không có nút màu thứ hai.
- **Shape:** vuông (0px).
- **Primary:** nền mực navy, chữ màu tờ, 0.95rem 500, cao 48px; ô trắng 36px chứa chữ G của Google ở trái, mũi tên phải trượt 2px khi hover. Hover: mực 90%. Active: dịch xuống 1px. Pending: spinner thay chữ G, chữ "Đang chuyển sang Google…".
- **Secondary (outline):** nền trong suốt, viền mực 70%, cao 40px, full-width — đăng nhập bằng mật khẩu dự phòng.
- **Tool:** viền tóc, nền trong suốt, cao 32–36px, icon 14–16px + chữ 0.875rem; hover rửa `hover-wash` — Tải lại, Đăng xuất, nút mở/đóng drawer.
- **Text action:** chữ gạch chân (offset 0.2em) — "Thử lại", "Quên mật khẩu?" (gạch màu nét tóc, đổi mực khi hover).
- **Focus:** viền ngoài 2px màu `ring` (mực), offset 2px, cho mọi phần tử.

### Chips
Không dùng chip. Trạng thái là ô gạch + nhãn chữ (xem Hatch-Not-Hue).

### Cards / Containers — Inset
- **Corner Style:** vuông.
- **Background:** màu tờ, cùng mặt với tờ — không phải thẻ nổi.
- **Shadow Strategy:** không (Flat Sheet Rule).
- **Border:** 1px nét tóc. Tiêu đề (`title`) đặt *trên* nét khung, nền tờ che nét; guide words (`figures`, 0.75rem, mực phụ) ở đầu phải cũng nằm trên nét.
- **Internal Padding:** 12px trên, 16px ngang và dưới.

### Inputs / Fields
- **Style:** nền giấy trắng, viền 1px `input-stroke`, vuông, cao 40px; nhãn 0.875rem 500 phía trên.
- **Focus:** viền đổi sang mực + quầng `ring` 50% (từ primitive shadcn) và viền ngoài 2px.
- **Error:** `aria-invalid` đổi viền sang đỏ; thông điệp 0.75rem màu đỏ ngay dưới, nối bằng `aria-describedby`. Lỗi API dùng `ProblemNotice`: khung viền đỏ 40%, icon tròn cảnh báo, thông điệp + dòng `CODE · trace …` bằng `figures`.

### Navigation — Sheet Index
- **Style:** danh sách ô kẻ liền nhau (viền tóc, phân cách tóc), mỗi ô 0.875rem, đệm 10/12px.
- **Open sheet:** ô tô đặc mực, chữ màu tờ, 600.
- **Hover:** rửa `hover-wash`.
- **Chưa dựng:** chữ mực phụ, `cursor-not-allowed`, `aria-disabled`, ô gạch (thưa = có API chưa có màn; kép = chưa có API) + chú giải hai dòng dưới danh sách.
- **Mobile:** drawer Radix Dialog (bẫy focus, Esc đóng), có NamePlate và ThemeToggle.

### Ledger (sổ đo)
Bảng của hệ: `figures` cho toàn bảng, tiêu đề cột 0.75rem mực phụ trên nét mực 70%, mỗi dòng kẻ nét tóc, dòng tổng 600 không kẻ. Thanh tỉ lệ cao 8px: phần hoạt động mực 75%, phần vô hiệu hoá gạch thưa có viền tóc. Thanh xác nhận thông báo: mực 75% + gạch kép đỏ 70% cho người bị chặn. Skeleton là thanh `wash` nhấp nháy.

### Name Plate
Hình dạng cố định cho một người ở mọi màn: họ tên 0.875rem 500 trên, email (+ `· meta` bằng `figures`) 0.75rem mực phụ dưới, cắt chữ khi hẹp. Hệ thống/job hiện "Hệ thống" nghiêng, mực phụ.

### Survey Network (signature)
Sơ đồ SVG của màn đăng nhập: ba mốc trig màu trụ có tên trạm và mô tả, tia ngắm hội tụ vào điểm "Nhận định" có chữ thập, cung góc, ellipse sai số và thước tỉ lệ ghi "không theo tỉ lệ". Khi tải, tia vẽ vào lần lượt (760ms, `cubic-bezier(0.16, 1, 0.3, 1)`, trễ 120/260/400ms). Khi đăng nhập lỗi (`misclosed`): ellipse nở 1.7× và đổi đỏ, tam giác sai số khép hiện ra (300ms ease-out).

### Admin Index
Chỉ mục tờ dạng lưới ô liền nhau (1 → 2 cột từ `sm` → 3 cột từ `xl`), viền tóc chung. Ô sẵn sàng là link có mũi tên ↗ và hover rửa; ô chưa sẵn sàng không bấm được, mang ô gạch + nhãn trạng thái.

## Do's and Don'ts

### Do:
- **Do** đặt mọi màn chính trong `SheetFrame`, và chia nội dung bằng `Inset` có tiêu đề trên nét khung.
- **Do** dùng mực navy đặc cho đúng một hành động chính mỗi vùng; các nút còn lại là viền tóc hoặc chữ gạch chân.
- **Do** dùng `.figures` cho mọi số, giờ, mã; căn phải cột số.
- **Do** mã hoá trạng thái bằng `hatch` / `hatch-dense` kèm nhãn chữ (và `sr-only` khi ô gạch đứng một mình).
- **Do** hiển thị lỗi API bằng `ProblemNotice` với `code` và `traceId`; lỗi đăng nhập còn hiện sai số khép trong sơ đồ.
- **Do** thêm `rounded-none` khi dùng primitive của `components/ui` (shadcn CLI) — mặc định CLI là bo 4.8px.
- **Do** kiểm từng màn ở 360px; bảng rộng chuyển sang danh sách hai tầng dưới `sm`.

### Don't:
- **Don't** dùng teal / tím / cam cho bất cứ thứ gì ngoài ba trụ Internal / External / Industry.
- **Don't** dựng thẻ KPI số to, thẻ lồng thẻ hay sidebar xám kiểu admin SaaS mặc định.
- **Don't** thêm `box-shadow`, gradient trang trí hay góc bo.
- **Don't** đặt nhãn nhỏ chữ hoa (eyebrow / kicker) phía trên tiêu đề; chữ hoa giãn chỉ dành cho tên trạm trong sơ đồ.
- **Don't** dùng viền màu một bên để đánh dấu trạng thái hay mức độ.
- **Don't** truyền tải trạng thái chỉ bằng màu.
- **Don't** sửa file trong `components/ui` ngoài bản vá có lý do (`input.tsx` thêm `forwardRef` cho React 18, có comment, bỏ khi lên React 19).
