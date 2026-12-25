# TriAssess Design System v2

## 1. Project & Design Vision

**Modern Enterprise SaaS + Academic Analytics:** giúp người dùng tìm việc cần làm, hiểu trạng thái và đối chiếu bằng chứng trong đúng kỳ, nhóm, mốc và phiên bản. Bảng màu ở §4 là token đang triển khai trong `frontend/src/styles/globals.css`. Cập nhật 2026-12-10: theme sáng không dùng trắng tuyệt đối (canvas xám rất nhẹ, panel gần trắng, tách khối bằng sắc độ + viền mờ 1px + bóng nhẹ), chữ xám than; action xanh chàm (indigo) tách khỏi ba màu nguồn đã xác nhận trong `PRODUCT.md`. Theme tối dùng nền than trung tính và action sáng rõ.

Ưu tiên: nghiệp vụ/phân quyền thực → usability/accessibility → nhất quán sản phẩm → thẩm mỹ → skill. Không tự điền giả định khi chưa rõ contract.

Đã đối chiếu frontend/src: app/router, layouts, dashboard, components, features/{auth, usr, acd, fwk, reg}, styles, lib, stores, constants và các báo cáo audit trước. Đường dẫn rút gọn bên dưới tính từ frontend/src. Thư mục rỗng, planned menu, dependency hoặc interface không chứng minh chức năng đã hoàn thiện.

## 2. Product UX Principles

1. Công việc trước tổng quan: dashboard ưu tiên việc cần xử lý, dùng link/action hiện có.
2. Bằng chứng trước suy diễn: verdict từ API; không tính lại đạt/trượt, điểm tổng hợp/risk score.
3. Ngữ cảnh rõ: kỳ, nhóm, mốc, nguồn, version/time xuất hiện khi thực có và cần để diễn giải.
4. Trạng thái trung thực: lỗi khác empty, unknown khác thất bại, trọng số khác điểm đạt.
5. Nhất quán để giảm học lại: cùng loại control/action/feedback dùng cùng hình thức.
6. Accessibility là nghiệm thu: keyboard, focus, tên, lỗi và nội dung dài đều tiếp cận được.
7. Progressive disclosure: giảm metadata phụ, không giấu blocker hoặc đổi workflow thành wizard.
8. Hình thức có mục đích: panel nhóm một câu hỏi; chart chỉ khi hữu ích hơn bảng/số.

## 3. Visual Direction

Canvas xám rất nhẹ, panel gần trắng có viền mờ và khoảng thở rộng, action **xanh chàm (indigo)** độc lập với ba màu nguồn: teal Internal, tím External, cam đất Industry. Tiêu đề dùng xám than gần đen và weight700; chữ phụ đậm vừa đủ để đọc cả ở cỡ nhỏ; mục điều hướng đang chọn dùng chữ xanh trên nền chọn. Selection có nhãn và marker. Căn trái, mật độ vừa; màu nguồn dùng có giới hạn, không biến toàn dashboard thành ba mảng màu. Bản sắc đến từ tiêu chí–nguồn–phiên bản–bằng chứng và dấu tam giác hiện có. Auth illustration không lấn form trên mobile/màn thấp; không bắt buộc vẽ lại logo.

Panel border 1px/radius8px; section đơn giản có thể chỉ cần heading/whitespace. Tránh quá hai lớp surface bao cùng nội dung. Không bắt buộc vạch2px, một cột dưới1280px, một CTA toàn màn hoặc cấm mọi card/shadow/KPI.

Cấu trúc ưu tiên: page header/context → việc/filter → dữ liệu/bằng chứng → action đúng ngữ cảnh. Không thêm action/filter chưa có.

**Cấp nhìn của nút.** Thao tác tạo hoặc thêm mới dùng xanh lá `create`; xóa, gỡ, vô hiệu và từ chối dùng đỏ nhạt `destructive`, kể cả nút xác nhận. Lưu, chốt, đăng và công bố dùng indigo `default`. Theme sáng chỉ nhấn bằng indigo (cộng xanh lá/đỏ cho tạo/xóa): outline (lọc/xem/huỷ/quay lại) xám than nhạt, secondary và ghost trung tính, link indigo. Mỗi loại có hover rõ; nút nền/viền nhấc nhẹ khi hover, hạ khi nhấn, tắt chuyển động khi người dùng chọn reduced motion. Khi nút tạo mở form rồi đổi thành “Đóng”, nó trở về `outline`; form dùng xanh lá lúc thêm và màu khác khi lưu sửa.

## 4. Color System & Semantic Tokens

### Nền và hành động

Semantic token đích theo theme; HEX màu đặc. Không giảm opacity tùy tiện trên chữ/focus.

| Token | Light | Dark | Mục đích |
|---|---|---|---|
| canvas | #F5F6F8 | #15191F | Nền app |
| surface | #FCFCFD | #242A33 | Panel/sidebar/form |
| surface-subtle | #EEF0F3 | #2E3540 | Header bảng/hover/track |
| surface-raised | #FEFEFE | #373F4B | Menu/dialog/drawer |
| text | #222428 | #E4E8EC | Chữ chính, dịu hơn trắng thuần |
| heading | #18181B | #EEF1F3 | Tiêu đề trang/khu |
| text-secondary | #3B404A | #C8D0D9 | Hint/metadata/planned |
| text-disabled | #676D78 | #A3ACB8 | Chỉ control inactive |
| border-subtle | #B8BEC9 | #667385 | Divider trang trí |
| control-border | #7D838E | #8995A3 | Ranh giới input/control |
| primary | #4F46E5 | #A5B4FC | Action chính xanh chàm (indigo), độc lập với nguồn |
| on-primary | #FFFFFF | #1E1B4B | Chữ/icon trên primary |
| primary-hover | #4338CA | #BCC6FD | Hover |
| primary-pressed | #3730A3 | #C7D2FE | Pressed |
| selected-bg | #EEEEFD | #33365A | Nav/tab/row chọn |
| selected-fg | #3730A3 | #E0E7FF | Chữ chọn + marker/weight |
| link | #4338CA | #B4C0FD | Link có underline trong prose |
| focus-ring | #4F46E5 | #A5B4FC | Outline 2px/offset 2px; chỉ focus, không mã nguồn/trạng thái |

Focus trên nút nền màu có khoảng ngăn surface trung tính; kiểm tra màu liền kề. Border-subtle không là dấu nhận biết control/focus duy nhất.

### Màu nút theo vai trò

| Variant | Light | Dark | Vai trò |
|---|---|---|---|
| default | #4F46E5 / #FFFFFF | #A5B4FC / #1E1B4B | Hành động chính, nền đặc; chỉ theme sáng có bóng |
| create | #187A48 / #FFFFFF | #9FC9AF / #1C382B | Tạo/thêm mới, xanh lá dịu trong theme tối |
| secondary | #FCFCFD / #222428 | #4A4050 / #DED0E4 | Hành động phụ, trung tính ở theme sáng |
| outline | #ECEEF2 / #26282E | #363D49 / #E4E8EC | Lọc, xem, huỷ, quay lại; xám than nhạt |
| ghost | trong suốt / #3B404A | trong suốt / #9FC8C0 | Control nhỏ, nền chỉ xuất hiện khi hover |
| destructive | #FFF0F0 / #A3262C | #493439 / #EAB7BC | Xóa/gỡ/vô hiệu/từ chối, nền đỏ nhạt có viền |
| link | trong suốt / #4338CA | trong suốt / #C7B9E5 | Hành động dạng chữ, gạch chân khi hover |

Màu nút biểu thị ý nghĩa thao tác, không biểu thị Internal/External/Industry hoặc kết quả nghiệp vụ. Hover của nút nền/viền nhấc 2px rồi hạ 1px khi nhấn; reduced motion bỏ dịch chuyển.

Nút đang khoá: `default` giữ nền và chữ mờ 50%; các variant còn lại nhạt nền nhưng chữ vẫn đạt 4.5:1, không giảm opacity cả nút.

### Trạng thái

| Token FG / BG | Light FG / BG | Dark FG / BG | Dùng khi |
|---|---|---|---|
| status-success / status-success-bg | #166534 / #E7F6EC | #86EFAC / #1E3A2B | Xong, đã công bố, đang bật: chữ cụ thể + màu xanh lá |
| status-warning / status-warning-bg | #A8430C / #FFF1E8 | #FDBA74 / #43291B | Đang chờ người làm, cảnh báo nghiệp vụ (cam, không dùng hổ phách) |
| status-error / status-error-bg | #B91C1C / #FEF2F2 | #E9A5A9 / #3B282C | Lỗi/thất bại/mâu thuẫn thực |
| status-info / status-info-bg | #334155 / #F1F5F9 | #CBD5E1 / #1E293B | Thông tin: nhãn/icon info, không xanh nguồn |
| status-neutral / status-neutral-bg | #334155 / #F1F5F9 | #CBD5E1 / #1E293B | Trạng thái trung tính |

Dùng FG cho icon/viền mang nghĩa. Success/info chủ động dùng cặp trung tính, phân biệt bằng nhãn rõ và icon tương ứng; không lấy màu External làm dấu “đạt”. Warning giữ amber, error giữ đỏ; không lấy màu nguồn làm warning hay info. Amber và cam cùng họ ấm nên warning luôn có icon cảnh báo + nội dung cảnh báo; nhãn nguồn có tiền tố “Nguồn:” khi đặt cạnh trạng thái. Không suy ra nghĩa chỉ từ sắc độ.

StatusTag có neutral/success/info/warning/alert/strong (cập nhật 2026-12-10): success = xong/đang bật, info = đang diễn ra hoặc vai, warning = chờ người làm, alert = lỗi/mâu thuẫn, neutral = còn lại. Chữ luôn đứng cùng màu. Nhãn role: Admin hồng đậm, Program Manager chàm, Giảng viên xanh trời, Sinh viên xanh rêu.

### Ba nguồn tiêu chí

| Token FG / BG | Light FG / BG | Dark FG / BG | Nhãn |
|---|---|---|---|
| source-internal / source-internal-bg | #0F766E / #E9F4F2 | #4FB8AB / #113230 | Internal — teal của dấu tam giác |
| source-external / source-external-bg | #6D3A95 / #F2ECF7 | #BD94DC / #2B1C3A | External — tím của dấu tam giác |
| source-industry / source-industry-bg | #A34A06 / #FDEEE2 | #E5A65C / #3B2410 | Industry — cam đất của dấu tam giác |

Thay token tài liệu route-internal/external/industry bằng source-internal/external/industry. Không đổi enum/payload. Ánh xạ teal→Internal, tím→External, cam đất→Industry là **cam kết nhận diện đã được người dùng xác nhận 2026-10-26** (`PRODUCT.md` — Brand Commitments), lấy đúng ba màu của dấu ba mảnh tam giác; không phải ý nghĩa nghiệp vụ. Bản trước của tài liệu này ánh xạ cam/xanh lá/xanh dương theo nhận diện FPT — đã bỏ, vì cam khi đó trùng họ với màu hành động và xanh lá dễ bị đọc là "đạt".

Tham chiếu nhận diện gốc: FPT Orange `#F37021`, FPT Green `#0DB14B`, FPT Blue `#0066B3`, theo mục màu sắc logo trang in 14 của [Sổ tay thương hiệu FPT, hiệu lực 04/10/2023](https://fpt.com/-/media/project/fpt-corporation/fpt/common/fpt/file/stth-fpt_20230929.pdf). Thông số đọc từ bản được công cụ tìm kiếm lập chỉ mục; mở trực tiếp PDF trả 404 tại lần kiểm tra. Không tuyên bố đây là bản quy chuẩn mới nhất. HEX source ở bảng là biến thể UI do TriAssess lựa chọn, không phải mã logo chính thức; không đổi màu logo FPT bằng token này.

Màu gốc cam/xanh lá trên trắng chỉ đạt khoảng 2.94/2.83:1; không dùng nguyên màu gốc cho chữ nhỏ hoặc marker mang thông tin trên trắng. Dùng source FG thích ứng trên BG tương ứng; FG cũng dùng cho marker/border/icon nguồn. Không dùng trắng trên nền màu nguồn mặc định. Không tự đổi opacity hoặc dùng source-bg làm chữ.

| Phương án | Ưu điểm | Hạn chế / quyết định |
|---|---|---|
| V2 trước: cyan/violet/slate + indigo primary | Tách hue khỏi success/warning, dễ đọc | Nhận diện yếu; Industry giống neutral |
| FPT thích ứng (cam/xanh lá/xanh dương) + graphite primary | Gần ba màu của FPT | Mâu thuẫn với ba màu nguồn đã xác nhận ở `PRODUCT.md` |
| **Ba màu của dấu tam giác + nền sáng dịu + action nhiều cấp (chọn)** | Giữ nhận diện ba nguồn; nền sạch, action nổi bật nhờ độ bão hòa và bóng nhẹ | Nguồn luôn kèm chữ, không tô mảng lớn |

Cho phép marker/label/badge nguồn/header/legend/tint nhẹ, không chỉ vạch6px; luôn kèm chữ. Không tô toàn vùng dữ liệu. Nguồn không là điểm số; không tự ánh xạ FWK sources một-một sang nhóm khai/GVHD/demo/code REG.

Ví dụ: header tiêu chí có ba nhãn “Nguồn: Internal / External / Industry” theo ba cặp source; một trạng thái “Đã lưu” dùng tick + status-success trung tính, lỗi dùng status-error. Trong bảng đối chiếu, cột nguồn có tên, cột kết quả có nhãn/verdict riêng; không đổi màu nhãn External khi kết quả thất bại. Khi minh họa ba nguồn trong chart có dữ liệu thật, legend ghi đủ tên, thêm marker hình khác nhau nếu cần; không dùng ba màu này cho chuỗi pass/fail/unknown hoặc progress hoàn thành. Progress đơn sắc dùng primary và track surface-subtle.

### Contrast

Text thường ≥4.5:1, chữ lớn đủ điều kiện ≥3:1; dấu hiệu control/đồ họa có nghĩa ≥3:1 với màu liền kề. Divider trang trí không phải control boundary.

Cần đo lại cặp foreground/background trên DOM sau khi đổi bảng màu, gồm hover, selected, nút, input và cả hai theme. Con số token không chứng nhận toàn UI đạt WCAG: vẫn cần test opacity/overlay/hover/forced-colors/nền composited, và mọi màn có dữ liệu thật.

## 5. Typography

Font: 'Geist Variable', ui-sans-serif, system-ui, -apple-system, BlinkMacSystemFont, 'Segoe UI', sans-serif. Dùng package đã có; kiểm tra dấu tiếng Việt/fallback thực render. Mã dài: ui-monospace, SFMono-Regular, Consolas, monospace khi cần. Không thêm font.

| Role | Desktop size/line-height | Mobile | Weight | Letter spacing |
|---|---|---|---|---|
| Display chỉ auth | 36/44px | 28/36px | 600 | -0.02em |
| Page Title | 30/36px | 30/36px | 700 | -0.02em |
| Section Title | 20/28px | 20/28px | 700; khu phụ600 | -0.01em |
| Body | 14/22px; mô tả trang16/24px | 16/24px | 400 | 0 |
| Label | 14/20px | 14/20px | 600 | 0 |
| Caption | 12/18px | 12/18px | 400–500 | 0 |
| Data/table | 14/20px | 14/22px | 400/tổng600 | 0 |
| Summary number | 24/32px | 24/32px | 600 | -0.01em |

Header cột12–14px weight500; input mobile16px. Không10–11px cho nội dung cần đọc. Figures dùng tabular-nums/slashed-zero, cột số căn phải; dùng lib/format.ts giữ UTC→Asia/Ho_Chi_Minh. Tỷ lệ phải có ý nghĩa/phạm vi.

Sentence case, prose65–75ch. Giữ mã/version/baseline. Flex/grid child min-width:0; URL/hash/traceId wrap-anywhere, không break-all prose. Ưu tiên wrap tên/tiêu chí; truncate metadata chỉ khi đọc đủ được bằng chuột/keyboard/touch, title đơn lẻ không đủ. Không cắt blocker/error/action.

## 6. Spacing, Grid & Layout

- Scale4/8/12/16/20/24/32/40/48/64px. Label→control8px; hint/error4–8px; field gap16–24px.
- Wide max1400px, narrow hiện có1100px; form đơn max720px; auth400–460px. Prose không kéo ngang toàn bảng.
- Page gutter16px/mobile, 32px/sm, 40px/lg; top24–32px, bottom48–64px. Panel padding16/24px; section gap24–32px, nhóm lớn48px.
- Grid cục bộ1 cột mobile, 2 khi đủ chỗ, tối đa12 cho dashboard/editor. Không định nghĩa lại .grid/.block hoặc selector SVG toàn cục ghi đè utility; scope/layer rõ.
- Border1px; radius control6px, panel/menu8px, dialog/auth12px; pill theo nghĩa.
- Shadow raised: 0 4px 12px rgb(15 23 42 / 0.10); overlay: 0 12px 32px rgb(15 23 42 / 0.18) trong theme sáng. Theme tối tạo chiều sâu bằng canvas #15191F → surface #242A33 → surface-raised #373F4B và viền; không dùng bóng đen cho menu/dialog/nút. Base không shadow. Scrim #0F172A alpha0.40/0.65 light/dark, test nền thật.
- Z-index đích: base0/sidebar20/header30/scrim40/drawer-dialog50/menu-tooltip60; giữ Radix portal/focus layer, không sửa portal trong visual-only.

## 7. Navigation & Application Shell

Giữ constants/routes.ts, router guards, constants/nav.ts, role/assignment. Không thêm menu/global search/notification center/route.

Sidebar256px/collapsed64px từ lg; mobile header56px/drawer min(18rem, 85vw). Desktop dùng page header nội dung, không bắt thêm topbar. Active selected-bg/fg+weight600/marker+aria-current; idle secondary, hover subtle, không đổi bounds.

Collapsed có accessible name+tooltip hover/focus. Nút thu gọn ưu tiên vùng bấm40px, touch44px, không đè link. Header title/context thật/actions hiện có; giữ đích back link, không thêm breadcrumb/query param.

Dashboard switcher giữ role và ?view=; không giả đổi quyền. User menu giữ tài khoản/mật khẩu/theme/đăng xuất. Planned/disabled giữ trạng thái/focus hiện tại và nhãn rõ, không giả link hoạt động hoặc tự thêm assignment condition.

Mobile giữ Radix Dialog/focus trap/Escape/restore, nav scroll khi dài; kiểm tra đổi breakpoint khi drawer đang mở.

## 8. Component System

Mọi nhóm kế thừa default/hover/pressed/focus/disabled/pending khi thích hợp, không đổi bounds. Chỉ đặc tả trình bày: không đổi callback/validation/disabled/query/workflow.

| Nhóm có sẵn | Mục đích, style, variants | Interaction/accessibility | Responsive/reuse |
|---|---|---|---|
| Button | Default, create, outline/secondary, ghost, link, destructive; 40px, compact36px, auth44–48px, icon16/20px | Button cho action, Link cho nav; pending text/spinner, icon-only có tên; hover token đặc | Actions wrap, touch44px; variant thay override |
| Input/Select/Textarea | Surface/control-border, error semantic; 40px, textarea min96px resize dọc | Giữ forwardRef/RHF/name/type/autocomplete; native options theme; không chặn paste | Full width, mobile font16px; primitive hiện có |
| Field/Label | Label→control→hint/error; 14px label, 12px hint | htmlFor/id, aria-invalid/describedby; focus/error theo validation hiện hữu, không đổi rule | 1 cột mobile, 2 khi đủ chỗ; giữ render prop ARIA |
| Checkbox/radio/Switch | Label/control chung hit area; radio lựa chọn loại trừ | Native checked/disabled/keyboard; legend/group name phù hợp | Label wrap; Switch chỉ cho bật/tắt có hiệu lực ngay (AI của kỳ, phòng, tag tài liệu, lọc thông báo), tên không đổi theo trạng thái; ô trong form có nút Lưu vẫn là Checkbox |
| Table/DataList/NamePlate | Bảng đối chiếu, dl/list thuộc tính; subtle header, divider, số căn phải | Caption/th scope; selection có tên; giữ sort; đọc đủ tên/meta | List mobile hoặc scroll cục bộ; không thêm sort/selection/export |
| Search/filter/Pager | Giữ search form/filter/sort/page hiện có; toolbar nhãn rõ | Giữ submit/URL state; pagination nav có tên, disabled đúng | Filter/action wrap; Field/Pager, không thêm query/action |
| TeamTabs/role switcher | Underline+selected text cho route | Link/NavLink/aria-current; không ép role=tab lên nav | Scroll ngang có focus; giữ paths/view |
| StatusTag/Note | Neutral/strong/alert; chữ+icon phù hợp | Không color-only, strong không là success; static badge không live liên tục | Nhãn wrap; không thêm enum |
| ProblemNotice/RetryButton | Inline icon/message/code/trace/action; Note cho info. Lỗi của thao tác (lưu, thêm, xoá) dùng `flash`: khung đỏ, hết thanh 6 giây thu về icon; lỗi tải trang giữ icon + Thử lại. Thao tác xong dùng ActionSuccess: khung xanh, hết thanh thì tắt; việc còn phải làm tiếp để ở Note, không để trong khung tự tắt | Alert lỗi động phù hợp; retry có context; giữ ba loại403 riêng | Trace wrap; không toast-only hoặc notification service mới |
| InlineConfirm/Radix Dialog | Giữ inline consequence/reason/confirm/cancel; thao tác một chiều (khoá, đóng phiên, công bố, chốt baseline, xoá kỳ/mốc) đặt `hold`: phải giữ nút xác nhận, nhãn viết “Giữ để …”; dialog hiện có cho navigation | Focus mở/trả focus, Escape theo pending; lỗi giữ mở; HoldButton giữ được bằng chuột, chạm, Enter, phím cách, còn click của trình đọc màn hình thì chạy ngay | Nút wrap; không tự đổi inline sang modal |
| UserMenu/ThemeMenu/Tooltip | Raised surface, border, shadow; radio/check khi có | Giữ Radix keyboard/focus/Escape; tooltip không chứa thông tin bắt buộc duy nhất | Không vượt viewport, touch không hover-only; reuse |
| Page/Section/panel | Plain hoặc border panel; title/context/action | Heading/region name; không cả card clickable khi có link con | Grid theo nội dung; tránh card lồng, không card library |
| Loaded/Skeleton/empty/error | Skeleton gần layout đích; `Loaded` tự cho skeleton mờ đi trong lúc nội dung hiện lên, 240ms, không bọc thêm thẻ; empty giải thích, error retry có sẵn | aria-busy+tên tải, role=status ngắn, không đọc từng thanh | Error không thành empty; đổi refetch-cache behavior cần duyệt riêng |
| Read-only/disabled/locked | Readonly copy được, disabled không khả dụng, locked có nhãn/lý do thật | Không chỉ opacity; giữ guards/fieldset, không mở khóa quyền | Lý do đọc được trên touch; không giấu action vì thẩm mỹ |
| Progress/lifecycle | Part/whole hợp lệ, lifecycle trạng thái có chữ; ở dải mốc thời gian, mốc đang diễn ra nháy như đèn tín hiệu (`signal-light`, 1,6 giây một nhịp, đứng yên khi giảm chuyển động); nút gửi file (UploadButton) hiện % byte đã gửi thật, gửi đủ thì đổi sang “Đang xử lý…” | Tên/value/text; processing không có% dùng indeterminate | Tử/mẫu rõ, reflow/scroll; HTML/CSS/SVG dạng đơn giản |

Reuse PillarLabel, TeamTabs, TeamTraceabilityLine, TermPicker và feature editor/ledger. Không tạo abstraction chỉ đổi tên hoặc ép mẫu composition; không cần component mới nếu mã hiện có đáp ứng.

## 9. Academic Analytics & Evidence Presentation

| Phạm vi thực có | Trình bày | Ngữ nghĩa giữ nguyên |
|---|---|---|
| Role dashboard | app/dashboard/HomePage→RoleDashboard→registry; việc trước tham khảo | Giữ role/assignment/panel/query; DashboardHub nhánh mẫu không là nguồn route / hiện dùng |
| Kỳ/mốc ACD | Kỳ, hạn, lifecycle, checklist blocker, action có sẵn | Preflight quyết định bước, không state sequence thành% |
| Framework/claim FWK | Code/version, scope, nguồn bắt buộc, chuẩn tham chiếu, trọng số, publish blockers | Scope khác consequenceScope; maxScore/trọng số không là điểm đạt; Published/Archived readonly |
| History/diff | Version và old/new có nhãn từng field | Không lịch sử điểm từ lịch sử cấu hình |
| Phiếu đăng ký REG | Version/status/baseline/nhận xét trả lại, tác vụ cùng vùng | Đây là phiếu đăng ký, không thêm phiếu chấm; giữ submit/approve/return/baseline/quyền |
| Use case/demo/code | Lời khai, xác nhận GVHD, demoResult, aiCodeEvidence riêng khi có dữ liệu | Completed tự khai≠isCompleted; Unknown≠NotFound; NotDemoed≠Failed; GVHD xác nhận≠demo đạt |
| Traceability | Feature→use case→workflow, in/out-of-scope, version, generatedAt | Verdict API, giữ unlinked; chưa baseline không giả phạm vi đã chốt |
| Import | Kind/kỳ/file, Processing/Completed/Failed, counts, lỗi dòng | Completed không đảm bảo mọi dòng vào, không% xử lý giả |
| Audit/notice/users | Người/thời điểm/object/old-new, notice version/scope xác nhận | Không raw evidence thành kết luận, không lỗi tải thành chưa phân công |

Null/unknown không quy về0. Không tạo điểm/ranking/analytics/màn mới từ planned, type hoặc minh họa. Nguồn tiêu chí không đồng nghĩa loại bằng chứng, không mặc định nguồn nào có điểm riêng.

## 10. Dashboard & Data Visualization

Mỗi panel trả lời một câu hỏi và dẫn đến action/màn đã có khi phù hợp. Không bắt số KPI; summary24px có nhãn/scope tốt hơn dãy card rời context.

| Câu hỏi/dữ liệu thực | Ưu tiên | Tránh |
|---|---|---|
| Admin cần xử lý ai? | Attention list, counts table, notice, audit | Trend tháng từ audit7 ngày |
| PM việc tiếp theo, mốc/khung? | Next steps, lifecycle/checklist, framework status | Readiness score tự tính/tiến độ khóa học |
| GVHD việc chờ theo nhóm? | Assigned teams+duyệt/xác nhận/chốt | Ranking/risk score |
| Student việc/phiếu/truy vết? | Todo, version, nhóm, summary hiện hữu | Điểm dự đoán/ranking thành viên |
| Notice acknowledged/total cùng version | Số+thanh tỷ lệ tùy chọn | Trộn scope/version, ẩn mẫu số |
| Frozen workflow/total workflow | n/N+thanh nhỏ tùy chọn | Gọi% hoàn thành đồ án |
| FeaturesWithoutCompletedUseCase/inScopeFeatureCount | Số nhãn chính xác+list/matrix | Điểm chất lượng, cộng trạng thái chồng lấp |
| Tiêu chí/nguồn/version | Table/matrix/comparison/diff | Radar ba nguồn chưa có điểm |
| Tài khoản theo role | Bảng counts, bar bổ sung tùy chọn | Pie/stack coi role loại trừ nhau; tổng role thành tổng người |
| OGA/score configuration | Bảng phần trăm/tổng hiện hữu | Trọng số thành kết quả học tập |

Table cho giá trị chính xác; card/panel nhóm câu hỏi; matrix cho quan hệ; progress cho part/whole đã định nghĩa; chart khi so sánh/pattern rõ hơn bảng và đủ dữ liệu.

Không tính verdict/chỉ số mới. Phép chia chỉ định dạng part/whole cùng phạm vi, không gọi KPI nghiệp vụ mới; gom nhóm/suy diễn mới cần đề xuất riêng. Ghi tử/mẫu, đơn vị, scope/version/time khi có. Mẫu số0: “Chưa có dữ liệu để tính tỷ lệ”, không0/100%; bất nhất không clamp âm thầm.

Không stacked chart khi trạng thái chồng lấp, không3D/gauge trang trí/trend giả/dữ liệu mẫu luồng thật. Chart đơn giản HTML/CSS/SVG có tóm tắt chữ và dữ liệu tương đương; keyboard interaction, không tooltip hover-only. Không thêm chart library.

## 11. Interaction & State Patterns

- Nhãn đúng action hiện hữu; pending theo mutation, giữ disabled/callback; spinner không thay tên; không báo success trước response.
- Motion fast120ms, standard180ms, overlay240ms; chỉ định color/opacity/transform, tránh transition-all/animate width-height; reduced motion bỏ trang trí, giữ feedback chữ.
- Loading/empty/error/missing riêng; không spinner vô hạn thay lỗi. Không sửa retry/staleTime/invalidation/cache/auth/polling cùng hình thức.
- Giữ dirty tracking/blocker Claims. Mở rộng unsaved protection, URL state mới hoặc refetch-error cache behavior là thay đổi hành vi cần duyệt riêng.
- Privacy giữ nội dung server, consent bắt buộc/tùy chọn, version/payload/disabled trong visual-only; loading/error rõ. Fallback version/ready gating là issue hành vi riêng, không sửa lén cùng CSS.
- Không khẳng định lượt đăng nhập còn lại/hiệu lực khi contract thiếu căn cứ; không đổi lockout/validation để khớp copy.

## 12. Responsive Design

Breakpoints Tailwind hiện có sm640/md768/lg1024/xl1280/2xl1536px, không thêm tùy tiện. Mobile auth form trước giới thiệu theo cả đọc/focus; không CSS reorder làm focus ngược; cuộn tự nhiên, không khóa viewport cắt form khi zoom/màn thấp.

Tablet2 cột khi đủ chỗ, desktop ưu tiên đối chiếu; action wrap giữ nhãn. Bảng tra cứu có thể list, bảng so sánh giữ semantic table overflow-x-auto có tên và keyboard scroll khi cần; không ẩn cột điều kiện/verdict. Form dài cuộn cùng trang, tránh scroll lồng; notice không ô đọc quá thấp.

Touch ưu tiên44×44 CSSpx; AA tối thiểu24×24 hoặc ngoại lệ hợp lệ, không coi mọi nút36px vi phạm; không hover-only. Test320/360, 768, 1024, 1280, 1440px, màn cao600px, zoom200%. Reflow320 CSSpx; bảng cần2 chiều overflow cục bộ, trang vẫn reflow.

## 13. Accessibility

Mục tiêu WCAG2.2AA khi triển khai, không tuyên bố đạt từ palette.

- Native button/link/input/table trước ARIA; heading h1→h2→h3 đúng cấu trúc, một h1 chính; auth lấy form task làm heading chính.
- Giữ skip link/main/route focus; h1 focus bằng code phải focusable; sticky/overlay không che focus; không bỏ outline thiếu thay thế.
- Label/control liên kết; error aria-describedby/invalid; focus lỗi/summary theo validation hiện hữu; cho password manager/paste.
- Icon trang trí aria-hidden; icon control có tên/trạng thái; tooltip không thay accessible name.
- Caption/header scope; bảng phức tạp liên kết header; chart có chữ/số tương đương, không color-only.
- Async status polite, error cần chú ý alert; tránh live region trùng/đọc từng skeleton.
- Giữ Radix trap/restore/Escape/menu keyboard; test portal/drawer/menu; reduced motion/forced-colors không mất feedback/focus.
- Chuẩn: [text contrast](https://www.w3.org/WAI/WCAG22/Understanding/contrast-minimum.html), [non-text contrast](https://www.w3.org/WAI/WCAG22/Understanding/non-text-contrast.html), [target size](https://www.w3.org/WAI/WCAG22/Understanding/target-size-minimum.html), [tables](https://www.w3.org/WAI/tutorials/tables/).

## 14. Dark Mode

Giữ stores/theme.ts, key triassess.theme, system/light/dark, lớp .dark và bootstrap frontend/index.html; không thêm engine. Token§4, color-scheme theo theme resolved; native options/input/scrollbar/SVG/chart theo token. Nền tối là xám than, chữ chính/trang không dùng trắng tuyệt đối; màu action tối giảm bão hòa và vẫn giữ nghĩa tạo/xóa/lưu.

Không để prefers-color-scheme/data-theme prototype ghi đè lựa chọn light; hợp nhất CSS trong đợt test riêng, không đổi preference. Auth/privacy không hard-code trắng/đen rồi kế thừa chữ dark; menu/dialog/drawer dùng surface-raised và border để nổi trên surface.

Test OS sáng/tối×system/light/dark, reload, đổi OS, menu/drawer/error/hover/selected; contrast HEX không thay test composited.

## 15. Design Do's & Don'ts

**Do:** context/version cạnh dữ liệu; nhãn thật unknown; source riêng verdict; action theo quyền code; reuse; đọc đủ nội dung dài; tử/mẫu rõ; card nhóm nội dung.

**Don't:** KPI/điểm/ranking giả; pie role nhiều-nhiều; radar nguồn chưa có điểm; trọng số thành kết quả; card lồng; màu-only; chữ10px cho dữ liệu; bảng vỡ trang; empty che lỗi; tooltip-only; wizard/modal đổi workflow; tự thêm chart package.

## 16. Implementation Guidelines

### Tương thích và mapping

- React18.3.1, TypeScript, Tailwind4, Vite hiện có; CSS variables→@theme inline, class tĩnh, variant sẵn có; không thêm package/kiến trúc.
- Giữ RHF/Zod, TanStack Query/Axios, Zustand, Radix, Lucide, cva và tiện ích class. Dùng forwardRef/useContext/Context.Provider; không React19 use/ref-as-prop/useEffectEvent/Activity, RSC hoặc Next.js.
- Mapping đích→shadcn: surface→background/card/sidebar; surface-raised→popover; text→foreground; heading→text-heading; text-secondary→muted-foreground; surface-subtle→muted/secondary; selected-bg/fg→accent/accent-foreground; control-border→input; border-subtle→border; primary/on-primary→primary/primary-foreground; focus-ring→ring; status-error→destructive. Secondary foreground dùng text; không dùng disabled text làm hint.
- Source token đã có trong CSS; code hiện có pillar/internal/external/industry aliases. Giữ alias khi chỉnh component; không rename enum/interface/payload. Giữ alias chuyển tiếp nếu cần.
- Reuse Page/Section/Field/Loaded/StatusTag/InlineConfirm/Pager/PillarLabel/editor. Giữ Field render prop ARIA; compound context khi thật sự chia sẻ state, không ép pattern.
- Query giữ server state, Zustand client state, form giữ state hiện có. Không đổi auth/cache architecture. Memo/virtualization/route lazy/error boundary/dependency mới là đề xuất tùy chọn chưa phê duyệt, phải đo và có phạm vi riêng.

### Thứ tự triển khai sau khi được giao

| Ưu tiên | Phạm vi | File chính/rủi ro/cổng kiểm tra |
|---|---|---|
| P0-A | CSS layout | styles/globals.css/prototype.css: .grid/svg.lucide toàn cục ghi đè utility; không xóa cả prototype vì Section/Note/Tag còn phụ thuộc; test computed layout |
| P0-B | Token/theme/primitive | Cam trắng, root/theme trùng, figma hard-code; test Button/Input/Field tất cả theme |
| P1-A | Auth/privacy | Login/AuthLayout/ResetPassword/GoogleCallback/PrivacyNotice; giữ OAuth effect một lần, consent/version/disabled |
| P1-B | Home/tra cứu | RoleDashboard/panels/Users/Teams/SupervisedTeams; giữ role/assignment/filter/page; error không thành empty |
| P1-C | Form nhạy cảm | Account/UserDetail/Settings/Imports/TermDetail/TeamDetail; giữ payload/quyền/polling/trọng số/confirm |
| P1-D | Editor/workflow | MilestonePage/FrameworkEditor/editors/PublishPanel/RegistrationScreen/DeclarationsScreen/UseCaseLedger/WorkflowList; giữ preflight/dirty/version/readonly/selection |
| P2 | Đối chiếu/hoàn thiện | Audit/Terms/Milestones/Frameworks/CriteriaHistory/Traceability/error views; giữ verdict/source/diff; responsive/nội dung dài |

Mỗi đợt một nhóm: CSS layout riêng, token riêng, component riêng, từng màn riêng. Commit nhỏ để revert độc lập, không reset thay đổi người dùng; không gộp data/API refactor.

Cổng nghiệm thu triển khai: typecheck/lint/test liên quan bằng tool sẵn; smoke role/assignment; so request payload/số request ghi; keyboard/focus/theme/viewport/zoom; loading/empty/error/locked; nội dung dài và mẫu số0. Không sửa dữ liệu thật để lấy ảnh. Không cần chạy app test để chứng nhận tài liệu.

## 17. Design Decisions & Constraints

| Quyết định v2 | Lý do/thay đổi bản nháp |
|---|---|
| Enterprise shell + evidence học thuật | Phù hợp AUTH/USR/ACD/FWK/REG hiện có, bản sắc từ quan hệ dữ liệu |
| Sáu kiểu nút có màu riêng | Cobalt cho hành động chính, các màu phụ giới hạn trong control; hover, nhấn và focus có phản hồi rõ, giảm chuyển động theo hệ thống |
| Ba màu của dấu tam giác | Internal teal, External tím, Industry cam đất như PRODUCT.md; không đổi màu logo hoặc enum |
| Success/info trung tính, warning amber, error đỏ | Không dùng source External làm success hoặc source Industry làm info; nhãn/icon quyết định nghĩa, không hue-only |
| Một họ Geist | Dependency đã có, giảm lệch bảng/form; không duy trì nhiều font rải rác |
| Panel/spacing/breakpoint theo tác vụ | Thay Flat Sign Rule, một cột dưới xl, Section vạch2px bắt buộc và cấm mọi KPI |
| Primary theo ngữ cảnh, confirm giữ nguyên | Màn dài nhiều form, không đổi workflow xác nhận |
| Table/list/chart theo câu hỏi | Không mọi bảng thành list, không bổ sung chỉ số/kết luận |
| React18/theme hiện hữu | Không cần dependency/architecture mới, không Next.js |

Skill tham chiếu: .agents/skills/ui-ux-pro-max/SKILL.md; .agents/skills/frontend-design/SKILL.md; .agents/skills/web-design-guidelines/SKILL.md; .agents/skills/vercel-react-best-practices/SKILL.md; .agents/skills/vercel-composition-patterns/SKILL.md. Dùng checklist web và quy tắc React18, bỏ React19/Next.js/native-only. Python CLI chưa có PATH trong audit; dùng checklist đã đọc, không cài công cụ. [Web Interface Guidelines](https://raw.githubusercontent.com/vercel-labs/web-interface-guidelines/main/command.md) bổ trợ, không ghi đè nghiệp vụ/InlineConfirm.

Giới hạn xác minh: bảng màu cần kiểm tra trực quan và tương phản trên DOM ở cả hai theme; chưa chứng nhận WCAG toàn UI.
