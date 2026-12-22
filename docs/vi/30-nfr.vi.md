# TriAssess — 28 NFR và 9 giao diện ngoài (digest)

| | |
| --- | --- |
| Nguồn | `../srs/30-nfr.md` |
| Phiên bản nguồn | — (tài liệu không ghi số phiên bản bên trong) |
| Đồng bộ với | `30-nfr.md` · sha256 `941234355359e1abb052ddab12eb321d3fb83ac773001c88e68bccc12c96650e` |

> **Bản tóm tắt tiếng Việt — KHÔNG phải căn cứ.** Nguồn tiếng Anh thắng khi lệch. Nguồn đổi một byte thì `check-sync.sh` báo đỏ và digest này phải viết lại.

## Ba ràng buộc kiểm TRƯỚC TIÊN trong mọi code review

| ID | Ràng buộc | Dấu hiệu đã làm sai |
| --- | --- | --- |
| `NFR-05` | Mọi endpoint kiểm **cả vai tài khoản và phân công** | Controller chỉ kiểm vai `Lecturer` mà **không gọi assignment guard** |
| `NFR-13` | Mọi thay đổi đi vào **audit log** | Một đường ghi **đi vòng qua interceptor** (raw SQL, bulk update) |
| `NFR-21` | **Không hard-code** ngưỡng, mức trần, giờ slot, trọng số, thành phần hội đồng | Hằng số như `0.75`, `20`, `"07:00"`, `0.32` trong code |

## Giao diện ngoài

**Giao diện người dùng:** web responsive **từ 360 px** (`NFR-16`); trọn một buổi hội đồng chạy trên **một trang** (`SCR-42`); nhãn UI **tiếng Việt**, thuật ngữ kỹ thuật **giữ tiếng Anh**. Dòng biên bản đồng bộ **thời gian thực** giữa các thành viên qua **kênh SignalR**.

| # | Giao diện | Nội dung |
| --- | --- | --- |
| 1 | Google OAuth 2.0 / OIDC | Xác thực, **authorization code flow + PKCE** |
| 2 | GitHub API (qua **GitHub App**) | Commit, pull request, HEAD SHA, kiểm quyền; HTTPS + JSON |
| 3 | SonarQube Web API | Đo chất lượng mã tại một commit; HTTPS + JSON |
| 4 | Báo cáo coverage | Line và branch coverage, **đọc từ file Cobertura XML** do CI của nhóm sinh ra |
| 5 | LLM Provider | Kiểm nhất quán tài liệu ↔ code; **structured output nghiêm ngặt, validate theo schema**; nhà cung cấp **nằm sau một interface** (`NFR-20`) |
| 6 | Email Service (SMTP over TLS) | Link đặt lại mật khẩu và thông báo |
| 7 | File Excel danh sách nhóm | Mã đề tài, tên đề tài, mã SV, họ tên, email, cờ leader, mã GVHD, email GVHD |
| 8 | File Excel danh sách giảng viên | Mã giảng viên, họ tên, email, bộ môn |
| 9 | Kho file | Tài liệu upload và báo cáo sinh ra, **sau một interface** (đĩa cục bộ khi dev, object storage khi deploy); **không bao giờ phục vụ từ web root** |

**Ngoài phạm vi:** GitLab và các repository host khác, LMS của trường, SAML.

## 28 NFR theo ISO/IEC 25010:2023

> **"p95"** nghĩa là 95% request nhanh hơn ngưỡng. Dùng p95 thay vì trung bình vì **cái đuôi chậm** mới là thứ phá một buổi hội đồng 45 phút.

### Hiệu năng

| ID | Ngưỡng | Cách kiểm chứng |
| --- | --- | --- |
| `NFR-01` | p95 **≤ 1 s** cho API đọc, **≤ 2 s** cho API ghi, với **100 người dùng đồng thời** | k6 load test trên staging |
| `NFR-02` | Xếp lịch pha 1 cho **60 nhóm và 40 giảng viên** xong **trong 120 s** | Benchmark |
| `NFR-03` | Kết quả nhận định của một nhóm tính lại **trong 2 s** sau khi một quan sát đổi; một dòng biên bản hiện trên màn thành viên khác **trong 2 s** | Integration test; concurrency test hai client |

### Bảo mật

| ID | Ngưỡng | Cách kiểm chứng |
| --- | --- | --- |
| `NFR-04` | **Chỉ HTTPS**, bật HSTS | Rà cấu hình |
| `NFR-05` | Mọi endpoint kiểm **cả vai tài khoản và phân công** (nhóm, mốc, vai hội đồng), có test cho **cả case allow và deny của từng vai**. Trả dữ liệu ngoài phạm vi người gọi là **một lỗi**. Endpoint Industry (`FR-ANL-03`, `FR-AI-01`, `FR-AI-04`, `FR-TRI-03`, `FR-TRI-13`) **kiểm thêm** rằng đánh giá của buổi nhóm đó **đã bị khoá** | Integration test phủ: sai vai · đúng vai sai phân công · đúng cả hai nhưng **chưa khoá** |
| `NFR-06` | Mật khẩu **≥ 10 ký tự** có chữ và số, hash bằng `PasswordHasher`; **khoá tạm 15 phút sau 5 lần sai**; token lưu dạng **hash** | Unit test |
| `NFR-07` | Upload chỉ `pdf` `docx` `pptx` `xlsx` `md` `zip`, **≤ 50 MB**; kiểu xác định bằng **chữ ký file**; **không phục vụ từ web root** | Unit test |
| `NFR-08` | Secret **chỉ** ở biến môi trường hoặc secret store; **không bao giờ** trong database, repository hay log | Secret scanning trong CI |

### Tin cậy và sẵn sàng

| ID | Ngưỡng | Cách kiểm chứng |
| --- | --- | --- |
| `NFR-09` | Job niêm phong và job theo dõi sau **idempotent** và **tự bù sau khởi động lại** | Integration test |
| `NFR-10` | Mọi lời gọi ra ngoài có **timeout và retry**; GitHub, SonarQube hay LLM lỗi **không bao giờ chặn** niêm phong hay quyết định, và nhận định bị ảnh hưởng hiện là **"Insufficient evidence"** | Unit test với fake |
| `NFR-11` | Sẵn sàng **≥ 99%** trong tuần có mốc, **07:00–21:00** | Giám sát uptime |
| `NFR-28` | **Backup database hằng ngày**, có **diễn tập khôi phục**, tài liệu quản trị, health endpoint | Diễn tập restore trước pilot |

### Toàn vẹn, kiểm toán, truy vết

| ID | Ngưỡng | Cách kiểm chứng |
| --- | --- | --- |
| `NFR-12` | **SHA-256** cho mọi file, **kiểm lại lúc tải về** | Unit test |
| `NFR-13` | Mọi thay đổi trên bảng nghiệp vụ **vào audit log**; **không xoá cứng** | Integration test |
| `NFR-14` | Từ một quyết định đã công bố tới nhận định, giá trị từng nguồn, người ghi, lý giải và minh chứng của AI, metric và commit — **trong tối đa 3 cú nhấp** | Đi thử trên UI |
| `NFR-15` | Mọi giá trị do AI sinh đều hiện **lý giải, độ tin cậy, ít nhất một vị trí minh chứng** và nhãn **"AI-generated"** | UI test |

### Khả dụng, bảo trì, khả chuyển

| ID | Ngưỡng | Cách kiểm chứng |
| --- | --- | --- |
| `NFR-16` | Responsive **từ 360 px**; ghi trọn một buổi hội đồng **không rời màn buổi** | Usability test với **5 giảng viên** |
| `NFR-17` | Architecture test cho ranh giới tầng; **line coverage ≥ 70%** ở Domain và Application; **mọi quy tắc *(app)* có test** | CI quality gate |
| `NFR-18` | Có tài liệu **OpenAPI**; **breaking change thì tăng phiên bản API** | CI |
| `NFR-19` | Môi trường dev chạy được bằng `docker compose up` | Kiểm tay — ***Should*** |
| `NFR-20` | GitHub qua **GitHub App**; **LLM nằm sau một interface** để thay nhà cung cấp được | Code review |
| `NFR-21` | Ngưỡng, mức trần, mốc, thành phần hội đồng, **số mốc trong chuỗi** và thành phần ma trận điểm đổi được **không cần deploy lại** | Acceptance test: dựng chuỗi 5 mốc Fall 2026 **và** một chuỗi có số mốc khác, **chỉ bằng cấu hình** |

### Chất lượng và đạo đức AI

| ID | Ngưỡng | Cách kiểm chứng |
| --- | --- | --- |
| `NFR-22` | Trên mẫu pilot: **precision của phát hiện AI ≥ 0,70**, với precision = `Confirmed / (Confirmed + Dismissed)` trong số phát hiện đã được người rà; giá trị AI của nhận định kiểu Number nằm **trong dung sai** của giá trị cuối cho **≥ 75%** nhận định | Đánh giá pilot |
| `NFR-23` | p95 thời lượng **một lượt chạy AI ≤ 5 phút** cho bộ minh chứng tài liệu tới **50 MB** | Benchmark |
| `NFR-24` | Test phủ: AI trả **sai dữ liệu · đầu ra rỗng · trả chậm · dịch vụ chết · hết quota**; nền tảng **vẫn dùng được** | Báo cáo test |
| `NFR-25` | Giữ **tên model, phiên bản prompt, log request/response** suốt kỳ; nội dung AI **được dán nhãn**; **người xác nhận hoặc ghi đè** | Code review, UI test |
| `NFR-26` | **Email và mã sinh viên bị loại bỏ trước khi gửi sang LLM**; dữ liệu gửi đi **được nêu trong thông báo xử lý dữ liệu**; **AI tắt được theo từng kỳ** | Code review |
| `NFR-27` | Ghi log **tokens và chi phí ước tính theo từng lượt chạy**; **vượt ngân sách của mốc thì chặn lượt chạy mới** | Unit test |
