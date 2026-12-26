# TriAssess — Ràng buộc, giả định, luật xếp lịch, việc chờ GVHD (digest)

| | |
| --- | --- |
| Nguồn | `../srs/34-constraints-assumptions.md` |
| Phiên bản nguồn | — (tài liệu không ghi số phiên bản bên trong) |
| Đồng bộ với | `34-constraints-assumptions.md` · sha256 `ee111abac7bbeabdcb971cbe125a3b3c3f5d75f39698f4c1aef0aa5577a0d7a1` |

> **Bản tóm tắt tiếng Việt — KHÔNG phải căn cứ.** Nguồn tiếng Anh thắng khi lệch. Nguồn đổi một byte thì `check-sync.sh` báo đỏ và digest này phải viết lại.

## C-1…C-9 — Ràng buộc

| ID | Ràng buộc |
| --- | --- |
| `C-1` | **Clean Architecture** bốn project (Domain, Application, Infrastructure, Api) + DDD; **một monorepo** chứa backend, frontend và tài liệu |
| `C-2` | Thư viện dùng lại cho hoạt động repository và chất lượng mã **KHÔNG tham chiếu domain của TriAssess** |
| `C-3` | Đổi schema **chỉ qua EF Core migration** |
| `C-4` | Secret **không bao giờ** lưu trong database hay repository |
| `C-5` | Hợp đồng **OpenAPI định nghĩa TRƯỚC khi hiện thực frontend** |
| `C-6` | Nhãn UI viết **tiếng Việt** và **dịch sang tiếng Anh**; thuật ngữ kỹ thuật **giữ tiếng Anh** |
| `C-7` | **Mọi tài liệu học thuật và sơ đồ đã nộp đều bằng tiếng Anh** |
| `C-8` | Prompt AI, tham số và phiên bản model **được quản lý phiên bản trong repository** |
| `C-9` | Công nghệ: .NET 8 / ASP.NET Core · EF Core · SQL Server · **SignalR** cho biên bản thời gian thực · React 18 + TypeScript · GitHub App, SonarQube và LLM **sau interface** · xUnit, Playwright, k6 · GitHub Actions + Docker |

## A-1…A-9 — Giả định và phụ thuộc

| ID | Giả định | Không đúng thì sao |
| --- | --- | --- |
| `A-1` | Giảng viên và sinh viên dùng Google Workspace của trường | Mật khẩu dự phòng **thành Must** |
| `A-2` | Nhóm để repository trên GitHub và **cài được GitHub App quyền đọc** | Nhận định dựa trên repository **thành `Unavailable`** |
| `A-3` | SonarQube (self-hosted hoặc SonarCloud) và báo cáo coverage theo từng commit do CI của nhóm sinh ra | — |
| `A-4` | Có quota nhà cung cấp LLM và ngân sách token cho kỳ | **Tắt AI cho kỳ đó, nền tảng vẫn chạy** (`BR-34`) |
| `A-5` | Chương trình xác nhận **ai giữ tài khoản Program Manager** trước pilot | **Chặn pilot, không chặn việc phát triển** |
| `A-6` | Dữ liệu pilot **chỉ từ người đồng ý**, xuất ra **ẩn danh** | Phương án lui: buổi mô phỏng trên bản ghi đã ẩn danh |
| `A-7` | Có môi trường staging với SQL Server và Docker để chạy k6 và Playwright | — |
| `A-8` | Chưa có dữ liệu thật thì dùng repository mẫu và seed data | — |
| `A-9` | Cấu trúc file import nhóm và giảng viên **ổn định** | — |

## H1…H9 — Ràng buộc cứng khi xếp lịch

| ID | Ràng buộc |
| --- | --- |
| `H1` | **Một buổi cho một nhóm ở một mốc** |
| `H2` | **Nhóm rảnh** |
| `H3` | **Mọi thành viên hội đồng được phân công đều rảnh** |
| `H4` | Một giảng viên **chỉ ở một council slot tại một thời điểm** |
| `H5` | **Tối đa** số nhóm đã cấu hình cho mỗi council slot (**mặc định 3**) |
| `H6` | `BR-02` cho **mọi** vai hội đồng |
| `H7` | `BR-12` cho **vai Reviewer** |
| `H8` | **Tối đa** số buổi mỗi giảng viên đã cấu hình |
| `H9` | **Số thành viên mỗi vai khớp vai hội đồng đã cấu hình của mốc** |

**Mục tiêu mềm:** tải cân bằng · council slot được lấp đầy · slot liên tiếp cho một hội đồng trong một ngày · ít ngày review mỗi giảng viên. **Pha 2:** một phòng cho một hội đồng mỗi slot · ít đổi phòng giữa các slot liên tiếp · ưu tiên **cùng toà nhà**.

## 11 việc chờ GVHD quyết

| # | Việc | Ảnh hưởng |
| --- | --- | --- |
| 1 | Reviewer policy của **Council 1.2 và Council 2** (đề xuất: `Free` và `KeepAtLeastOne`) | **Dữ liệu cấu hình** của hai mốc; **không ảnh hưởng code** |
| 2 | **Mức trần của nhận định A1 và A2**: syllabus ghi `RetakeDefense2`, hướng dẫn Council 1.1 ghi `Redo` (**hiện đang `Redo`**) | **Chặn seed `SE-COMMITTEE-1.1`** |
| 3 | **Thành phần điểm và ngưỡng đạt của `SE-DEFENSE-1.2`** | Chặn seed khung Council 1.2 và **chặn dùng thật `FR-TRI-13`** |
| 4 | Ngưỡng quy đổi mức cho **TC2** và metric Industry; **dung sai B1, B2, C4**; **check key của C1a và C3** | **Chặn công bố `SE-COMMITTEE-1.1`** |
| 5 | Duyệt bộ **12 + 13** nhận định Review và **ngưỡng `R2-05`** | **Chặn seed hai khung Review** |
| 6 | **Tag tài liệu bắt buộc của từng mốc** (đề xuất: Review 1 — Report 1–2; Review 2 — Report 3–4; Council 1.1 — Report 1–6, Slide, DemoScript; Council 1.2 — Slide; Council 2 — bộ đã niêm phong của mốc nguồn) | Seed tài liệu bắt buộc; **không ảnh hưởng code** |
| 7 | **Council 2 chưa tự nhất quán**: hạng mục từ **hai** mốc nguồn, nhận định so với thành phần điểm, có chuyển việc theo dõi sửa bị trượt không, và **kết quả cuối khi trượt chính Council 2** | **API chi tiết của `FR-TRI-14`** |
| 8 | Cần đánh giá **của TỪNG thành viên** để tính đồng thuận hội đồng (**Krippendorff α**) cho RQ2; mô hình hiện giữ **một** giá trị External cho mỗi nhận định | **Thêm một bảng** và sửa `FR-OBS-04`, `FR-OBS-10` nếu chấp nhận |
| 9 | **Hạn nhập điểm OGA của Report 7** (đề xuất: tới khi buổi Council 1.2 bắt đầu) | Nhận định **A3, S1, B5** ở Council 1.2 |
| 10 | **Ai kiểm action item khi reviewer không còn** sau buổi (đề xuất: Chair, hoặc người thay do PM chỉ định kèm lý do) | **Tránh một `Redo` tự động** gây ra bởi lỗ hổng vận hành |
| 11 | **Ẩn danh định danh** trong bộ dữ liệu nghiên cứu; **thời hạn lưu dữ liệu**; **xác minh GitHub username thuộc về chính sinh viên** | `FR-RPT-05`, `FR-USR-05`, `FR-USR-04` |
| 12 | Quyền **Administrator sửa tài khoản và cấp lại mật khẩu** (đang ghi đúng như code) | `FR-USR-01`, `FR-AUTH-05`, `BR-06` |
| 13 | **Các kết luận có thể có ở Council 2**; chuyển hạng mục nào khi trượt 1.2 chỉ vì tổng điểm, khi 1.1 chọn bảo vệ lại mà không gắn nhận định, hoặc khi chỉ một sinh viên phải bảo vệ lại | `FR-TRI-14` |
