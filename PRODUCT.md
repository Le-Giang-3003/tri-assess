# Product

<!-- impeccable:product-schema 1 -->

## Platform

web

## Users

- **Administrator** — vận hành kỹ thuật: tài khoản và role, audit log, thông báo xử lý dữ liệu, danh mục. Ngồi máy bàn trong giờ hành chính, dùng thường xuyên nhưng ngắn.
- **Program Manager** — điều phối đồ án của chương trình SE: kỳ, chuỗi mốc, khung đánh giá, xếp lịch, hội đồng.
- **Lecturer** — đăng ký lịch rảnh; mọi việc khác theo phân công (GVHD, phản biện, chủ tịch, thư ký).
- **Student** — sinh viên đồ án SEP490; Leader ghi, Member xem.

Role tài khoản là "thẻ ra vào toà nhà"; phân công (theo nhóm, theo mốc) là "chìa khoá từng phòng". Một người giữ được nhiều role.

## Product Purpose

TriAssess — *A Human-AI-Analytics Triangulation Platform for Software Engineering Capstone Assessment*. Nền tảng do chương trình Kỹ thuật phần mềm (FPTU) vận hành, **hỗ trợ** — không thay thế — quy trình đánh giá đồ án qua chuỗi mốc của kỳ (Fall 2026: 5 mốc). Thành công là hội đồng ra quyết định nhất quán, truy vết được, dựa trên bằng chứng từ nhiều nguồn.

## Positioning

Mọi thứ cần kiểm là một **claim** (nhận định), được xác minh bởi tối đa **ba trụ bằng chứng**: Internal (nhóm khai, GVHD xác nhận), External (hội đồng quan sát trực tiếp), Industry (Analytics Engine tất định, quy tắc hệ thống, AI). Kết quả là trạng thái đồng thuận giữa các trụ và phán định đạt/không đạt — **không phải một điểm tổng hợp**. Con người quyết định; AI và analytics không bao giờ tự ra quyết định.

## Operating Context

- Phiên đăng nhập: Google OAuth là đường chính (tài khoản trường); email + mật khẩu chỉ là dự phòng. Không tự đăng ký — mọi tài khoản đến từ import.
- Màn chặn thông báo xử lý dữ liệu (`BR-38`): chưa xác nhận phiên bản hiện hành thì không vào được trang nào khác.
- Buổi hội đồng 45 phút chạy trọn trên một màn hình (`NFR-16`); blind-then-reveal: bằng chứng Industry ẩn tới khi hội đồng khoá đánh giá (`BR-31`).
- Giờ hiển thị UTC+7; API trả UTC.

## Capabilities and Constraints

- Nguồn sự thật: `docs/srs/` (98 function, 44 màn hình, Screen Authorization) — trích từ Report 3, bản nộp hiện hành là `docs/reports/Report3_Software_Requirement_Specification_v1.1.docx` — và `docs/api/`.
- Backend đã có **đủ 12/12 module** (AUTH, USR, ACD, REG, FWK, SCH, EVD, OBS, ANL, AI, TRI, RPT) — số action hiện tại xem `docs/api/endpoint-notes.md`, `docs/api/<module>.md` đầy đủ. Phần còn khuyết là kênh realtime của `FR-OBS-11`. Trạng thái chi tiết ở `/AGENTS.md` §6.
- Stack frontend: React 18, TypeScript, Vite, Tailwind v4, shadcn/ui (radix), TanStack Query, Zustand, react-hook-form + zod, lucide.
- Ba mã 403 (`FORBIDDEN_ROLE`, `FORBIDDEN_ASSIGNMENT`, `FORBIDDEN_BEFORE_JUDGMENT_LOCK`) phải hiển thị khác nhau. Lỗi bắt theo `code`, không theo `title`.
- Ngôn ngữ giao diện: tiếng Việt (mặc định), người dùng đổi được sang tiếng Anh — `frontend/README.md` §11.

## Brand Commitments

- Tên: **TriAssess**. Logo ở `E:\Coding\SEP\logo`: dấu ba mảnh tam giác + wordmark navy `#141a23`; có bản color, color-dark, navy, white.
- Ba màu của dấu **gán cho ba trụ, dùng thống nhất toàn app** (người dùng xác nhận 2026-10-26): teal `#0f766e` = **Internal**, tím `#6d3a95` = **External**, cam đất `#a34a06` = **Industry**. Bản dark: `#4fb8ab`, `#bd94dc`, `#e5a65c`.
- Hỗ trợ sáng và tối, mặc định theo hệ thống, có nút đổi.

## Evidence on Hand

- Logo và favicon: `E:\Coding\SEP\logo`.
- Chưa có dữ liệu thật của sinh viên trong repo và **không được commit** dữ liệu thật. Không có testimonial, số liệu pilot hay khách hàng — không bịa.

## Product Principles

1. Con người quyết định; máy chỉ đo và gợi ý — giao diện không bao giờ trình bày đầu ra của AI/analytics như phán quyết.
2. Truy vết được: từ một quyết định tới nhận định, nguồn, người ghi, minh chứng trong ≤ 3 lần bấm.
3. Phân quyền là nội dung, không phải trang trí: người dùng phải hiểu vì sao mình không thấy hay không làm được một việc.
4. Ba trụ luôn nhận ra được bằng màu và tên, ở mọi màn hình.

## Accessibility & Inclusion

- Dùng được từ **360 px** (`NFR-16`).
- Tương phản WCAG AA; điều hướng bằng bàn phím; không truyền tải trạng thái chỉ bằng màu (ba trụ luôn kèm nhãn).
