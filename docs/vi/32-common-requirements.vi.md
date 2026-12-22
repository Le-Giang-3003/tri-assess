# TriAssess — Quy ước chung (digest)

| | |
| --- | --- |
| Nguồn | `../srs/32-common-requirements.md` |
| Phiên bản nguồn | — (tài liệu không ghi số phiên bản bên trong) |
| Đồng bộ với | `32-common-requirements.md` · sha256 `8e12db395e3fbd07b5401e78e36472f875c1a23c397a1dc54467c3d84cc70887` |

> **Bản tóm tắt tiếng Việt — KHÔNG phải căn cứ.** Nguồn tiếng Anh thắng khi lệch. Nguồn đổi một byte thì `check-sync.sh` báo đỏ và digest này phải viết lại.

Mười quy ước áp cho **mọi** function.

| Mảng | Quy ước |
| --- | --- |
| **Xoá dữ liệu** | **Không xoá cứng** dữ liệu đánh giá; bản ghi bị *deactivate* hoặc *soft-delete* để giữ lịch sử |
| **Múi giờ** | Lưu **UTC**, hiển thị **UTC+7** |
| **Vết kiểm toán** | Mọi thay đổi trên bảng nghiệp vụ do **persistence interceptor** bắt và ghi vào audit log (`NFR-13`) |
| **Định danh** | Mỗi entity nghiệp vụ có **business key** riêng ngoài khoá kỹ thuật; mã requirement, rule và use case **không bao giờ dùng lại** |
| **Mật khẩu** | Tối thiểu **10 ký tự** có chữ và số; **5 lần sai khoá tài khoản 15 phút** (`NFR-06`) |
| **Phiên** | Access token hết hạn sau **15 phút**; refresh token sau **7 ngày**, có xoay vòng và thu hồi theo chuỗi (`FR-AUTH-02`) |
| **Upload** | `pdf` `docx` `pptx` `xlsx` `md` `zip`, **tối đa 50 MB**, kiểm kiểu bằng **chữ ký file**, **không phục vụ từ web root**, ghi **SHA-256** và kiểm lại lúc tải về (`NFR-07`, `NFR-12`) |
| **Xuất dữ liệu** | Tổng hợp mốc (`FR-RPT-02`) · ma trận traceability (`FR-REG-10`) · báo cáo phân quyền (`FR-USR-06`) · bảng điểm (`FR-TRI-09`) · bộ dữ liệu nghiên cứu ẩn danh (`FR-RPT-05`) |
| **Cấu hình là dữ liệu** | Ngưỡng, mức trần, giờ slot, trọng số, thành phần hội đồng và mốc **không bao giờ hard-code** (`NFR-21`) |
| **Thiết kế API** | List và read dùng chung mẫu truy vấn; create/update/delete là **lệnh nghiệp vụ tường minh**; sửa đồng thời quan sát và quyết định **bị phát hiện, không bao giờ ghi đè im lặng** |
