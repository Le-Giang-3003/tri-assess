# TriAssess — Tổng quan sản phẩm (digest)

| | |
| --- | --- |
| Nguồn | `../srs/01-product-overview.md` |
| Phiên bản nguồn | — (tài liệu không ghi số phiên bản bên trong) |
| Đồng bộ với | `01-product-overview.md` · sha256 `22f79c0f7bd0a88f8954c34a9b00172c79dd57af30251eb8294bd45c75945d8d` |

> **Bản tóm tắt tiếng Việt — KHÔNG phải căn cứ.** Nguồn tiếng Anh thắng khi lệch. Nguồn đổi một byte thì `check-sync.sh` báo đỏ và digest này phải viết lại.

## Nguyên lý trung tâm

TriAssess là nền tảng web tam giác hoá **Human–AI–Analytics** cho đồ án tốt nghiệp ngành Kỹ thuật phần mềm, FPT University. Nó **không thay quy chế**: nền tảng sắp xếp minh chứng, quy tắc và quyết định, còn **con người quyết định mọi thứ** (`BR-08`).

Mọi thứ cần kiểm đều là một **nhận định (claim)**. Mỗi nhận định được ba trụ minh chứng đối chiếu, cho ra **trạng thái đồng thuận** giữa các trụ và một **kết luận đạt/không đạt** so với ngưỡng của nó — **không phải một điểm tổng hợp**.

## Ba trụ minh chứng

| Trụ | Ai cung cấp | Đặc tính |
| --- | --- | --- |
| Internal | Nhóm tự khai, GVHD xác nhận; đánh giá và điểm OGA của GVHD | Hiểu nhóm nhất nhưng có thể thiên vị |
| External | Quan sát của hội đồng: kết quả demo, lỗi, điểm danh, phản vấn | Khách quan nhưng chỉ gói trong 45 phút |
| Industry | Analytics Engine (tất định), luật hệ thống, AI Assessment Service | Không mệt, không thiên vị, nhưng có thể sai |

## Chuỗi mốc theo kỳ

Mỗi kỳ có chuỗi mốc riêng. Mỗi mốc tự khai loại, thứ tự, tài liệu bắt buộc, vai hội đồng, hạn chót và **một** phiên bản khung đánh giá. Kỳ mới **nhân bản** từ kỳ trước rồi sửa — không sửa code, không deploy lại. Fall 2026 có năm mốc:

| Mốc | Loại | Đầu ra |
| --- | --- | --- |
| Review 1 | Tư vấn: scope review | Biên bản + action item (**không** có kết luận) |
| Review 2 | Tư vấn: design review | Biên bản, action item, danh sách demo workflow đã đóng băng |
| Council 1.1 | Ràng buộc: đủ điều kiện | Kết luận gợi ý tính từ 25 nhận định; hội đồng chọn **bằng hoặc xấu hơn** |
| Council 1.2 | Ràng buộc: bảo vệ | Bảng điểm: từng thành viên chấm từng sinh viên theo ma trận điểm |
| Council 2 | Ràng buộc: bảo vệ lần hai | Kết quả cho các hạng mục trượt, chấm theo tiêu chí của mốc đã trượt |

Mọi mốc đi chung **một quy trình**: xếp lịch → nộp và niêm phong → ghi đánh giá → khoá, rồi mới lộ minh chứng công cụ → xử lý xung đột → duyệt và công bố. Kết quả mốc này là đầu vào mốc sau.

## Trụ Industry

Chuẩn công bố định nghĩa **đo cái gì** (ISO/IEC 25010:2023, ISO/IEC/IEEE 29148:2018, 42010:2022, 29119-3:2021); quy trình đo theo ISO/IEC 25040:2024 và ISO/IEC/IEEE 15939:2017. Công cụ (GitHub, SonarQube, báo cáo coverage, LLM) **chỉ đo**; giá trị mặc định của công cụ **không bao giờ** được trình bày như chuẩn ngành. Ngưỡng do chương trình đặt trong khung đánh giá đã công bố.

Analytics Engine **tất định, không dùng AI**; mỗi metric có định nghĩa công bố (công thức, đơn vị, hướng tốt, nhận định nó nuôi). AI **chỉ chạy khi được yêu cầu**, trên bộ minh chứng đã niêm phong, và **mọi phát hiện của AI đều cần người xác nhận**.

## Phạm vi

- **Cam kết (MVP):** 85 function **Must** của §3.
- **Giãn trước khi quá tải:** 12 function *Should* + 1 *Could* — tự gán phòng và quản lý phòng, cảnh báo sớm, xuất tổng hợp và bộ dữ liệu nghiên cứu, thông báo, đăng nhập mật khẩu dự phòng, sửa system settings qua UI, tạo nhóm thủ công, tham chiếu chuẩn, sửa mô tả đề tài.
- **Ngoài phạm vi:** môn khác; repository ngoài GitHub; tích hợp LMS; dịch vụ phát hiện đạo văn; **AI hay analytics tự ra quyết định hoặc tự sinh điểm**.
