# Bộ tài khoản test — ai là ai

Sinh ra từ `lecturers.csv` + `teams.csv` của thư mục này, cộng một lần cấp role bằng
`PUT /users/{id}/roles/ProgramManager`. **Mọi tài khoản dùng chung mật khẩu của Admin đầu tiên**
(`Seed:FirstAdminPassword` trong `appsettings.Development.json`) — import không đặt mật khẩu, nên
hash của Admin được chép sang bằng SQL ở máy dev. Cả 17 tài khoản đã xác nhận thông báo xử lý dữ
liệu phiên bản 1; chưa xác nhận thì **mọi** endpoint ngoài `/auth/*` trả `403 PRIVACY_NOTICE_REQUIRED`.

| Id | Email | Role | Dùng để xem màn gì |
| --- | --- | --- | --- |
| 1 | `duyltbse182424@fpt.edu.vn` | Admin | Admin thuần: tài khoản, phân quyền, thông báo xử lý dữ liệu, cấu hình hệ thống, nhật ký. **Không còn ProgramManager** |
| 7 | `lecturer06@fpt.edu.vn` (GV006) | Lecturer + **ProgramManager** | Mọi màn của PM: kỳ, import, nhóm, chuỗi mốc, khung đánh giá, xếp lịch, tiến độ. Không hướng dẫn nhóm nào và không ở hội đồng nào, nên phần Giảng viên của nó là màn RỖNG |
| 2 | `lecturer01@fpt.edu.vn` (GV001) | Lecturer | GVHD của FA26SE101: đánh giá Internal, điểm OGA, bảng đóng góp, duyệt phiếu đăng ký |
| 3 | `lecturer02@fpt.edu.vn` (GV002) | Lecturer | GVHD thứ hai của FA26SE101 |
| 4 | `lecturer03@fpt.edu.vn` (GV003) | Lecturer | GVHD của FA26SE102 |
| 5 | `lecturer04@fpt.edu.vn` (GV004) | Lecturer | **Thành viên hội đồng** `C-R1D2-01` (Reviewer): phiên hội đồng, ma trận đối chiếu, biên bản, hồ sơ minh chứng |
| 6 | `lecturer05@fpt.edu.vn` (GV005) | Lecturer | Thành viên hội đồng thứ hai của cùng hội đồng |
| 8 | `student01@fpt.edu.vn` (SE180001) | Student | **Leader** FA26SE101: khai lịch rảnh, nộp minh chứng, bảng đóng góp, phiếu đăng ký |
| 9–12 | `student02…05@fpt.edu.vn` | Student | Thành viên FA26SE101 — xem màn của người KHÔNG phải leader |
| 13 | `student06@fpt.edu.vn` (SE180006) | Student | Leader FA26SE102 |
| 14–17 | `student07…10@fpt.edu.vn` | Student | Thành viên FA26SE102 |

## Hai điều dễ vấp

**`ProgramManager` chỉ cấp được cho tài khoản CÓ hồ sơ giảng viên** (`PROGRAM_MANAGER_REQUIRES_LECTURER`),
mà hồ sơ giảng viên chỉ do import tạo — nên tài khoản PM luôn kiêm `Lecturer`, đúng thiết kế chứ
không phải dữ liệu test bẩn. `Lecturer` và `Student` **không** cấp được qua API (`BR-06`): chỉ import.

**Admin KHÔNG đi qua được endpoint của PM.** `[Authorize(Roles = ProgramManager)]` là role tài khoản,
không có bậc trên: Admin gọi `POST /rooms` nhận `403 FORBIDDEN_ROLE`. Muốn một tài khoản làm cả hai
thì cấp thêm role cho nó — với Admin id 1 thì không được, vì nó không có hồ sơ giảng viên.
