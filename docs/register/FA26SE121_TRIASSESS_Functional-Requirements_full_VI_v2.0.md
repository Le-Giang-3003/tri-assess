# TRIASSESS — FUNCTIONAL REQUIREMENTS

*Toàn bộ yêu cầu chức năng của đề tài*

| **Trường** | **Giá trị** |
|---|---|
| **Mã đề tài** | FA26SE121 |
| **Tài liệu** | 1/7 — Functional Requirements |
| **Phiên bản file xuất** | 2.0 · 14/11/2026 *(đề xuất — xem §5)* |
| **Tài liệu nguồn** | `Report3_Software_Requirement_Specification.docx` §3, Record of Changes **29/10/2026** (SRS không ghi số phiên bản bên trong) |
| **Nguồn đối chiếu phạm vi** | `FA26SE121_TRIASSESS_Capstone-Project-Register_v1.2_EN.docx` §3.2 b–d, §4 |
| **Phạm vi** | **98 FR · 12 module** |
| **Thay thế** | v1.1 (14/10/2026, xuất từ `triassess-functional-requirements` v2.4 — 92 FR) |

*Nguồn. File này sao phần yêu cầu chức năng từ **Report 3 (SRS) §3**, không phải từ `triassess-functional-requirements` như v1.1. Register v1.2 §3.2 b đã chỉ định rõ: baseline yêu cầu MVP là **98 FR trong 12 module đặc tả ở Report 3**, và 6 FR thêm sau Review 1 được đếm **bên trong** baseline đó chứ không cộng thêm vào baseline 92 FR. Vì vậy SRS là nguồn sự thật của FR từ phiên bản này trở đi. Không FR nào bị sửa nội dung, đổi độ ưu tiên hay thêm bớt khi xuất ra file này.*

> **Cảnh báo phạm vi.** v1.1 và các tài liệu phái sinh của nó coi **Committee 1.2 và Committee 2 là out of scope**. Register v1.2 và Report 3 đã **đưa cả hai vào scope** (chuỗi 5 mốc, `FR-TRI-13`, `FR-TRI-14`, hai loại mốc `Defense committee` và `Second defense`). Mọi tài liệu còn ghi "1.2 và 2 ngoài phạm vi" đang lệch — xem §5.

## 1. Quy ước

### 1.1 Mã yêu cầu

Dạng `FR-<MODULE>-<nn>`. Mã FR là vĩnh viễn: yêu cầu bị bỏ thì ghi Deprecated, không dùng lại mã cho yêu cầu khác.

### 1.2 12 module

| **Mã** | **Module (tên trong SRS)** | **Thư mục code** | **FR** | **Mục SRS** |
|---|---|---|---|---|
| **AUTH** | Authentication | `Auth` | 6 | §3.2 |
| **USR** | Users & System Administration | `Users` | 6 | §3.3 |
| **ACD** | Academic Setup & Milestone Chain | `Academic` | 9 | §3.4 |
| **REG** | Scope & Traceability | `Registration` | 10 | §3.5 |
| **FWK** | Assessment Framework | `Framework` | 7 | §3.6 |
| **SCH** | Scheduling | `Scheduling` | 13 | §3.7 |
| **EVD** | Evidence Management | `Evidence` | 8 | §3.8 |
| **OBS** | Council Session & Observations | `Observations` | 11 | §3.9 |
| **AI** | AI Assessment | `Ai` | 5 | §3.10 |
| **ANL** | Analytics Engine | `Analytics` | 4 | §3.11 |
| **TRI** | Triangulation & Decision | `Triangulation` | 14 | §3.12 |
| **RPT** | Reporting | `Reporting` | 5 | §3.13 |

*Cột "Bảng dữ liệu" của v1.1 đã bị bỏ khỏi bảng này, có chủ ý. Report 3 §3.1.5 chỉ có ERD mức **conceptual**; tên bảng, cột và kiểu dữ liệu thuộc Report 4 và `triassess-database-design`. Sáu FR mới (§5) cần bảng chưa có trong danh sách của v1.1, nên giữ lại danh sách cũ sẽ là một danh sách sai. Đây là open item: đồng bộ lại tên bảng từ database design rồi mới khôi phục cột này.*

### 1.3 Mã actor

`ADM` Administrator · `PM` Program Manager · `LEC` Lecturer · `SUP` Supervisor · `REV` Reviewer · `CHR` Chair · `SEC` Secretary · `CNC` thành viên hội đồng bất kỳ · `LDR` Student Leader · `MEM` Student Member · `SYS` module nền tảng (background job, Analytics Engine, AI Assessment Service) · `All` mọi người dùng đã đăng nhập.

`SUP`, `REV`, `CHR`, `SEC`, `LDR` là **phân công**, không phải role tài khoản (BR-01). Bốn role tài khoản: `Admin`, `ProgramManager`, `Lecturer`, `Student`.

`SYS` không phải actor trong use case model: background job, Analytics Engine và AI Assessment Service là module nền tảng, đặc tả ở SRS §3.1.4 (Non-Screen Functions).

### 1.4 Độ ưu tiên

Must — không có thì hệ thống không chạy được quy trình. Should — cần cho pilot nhưng có thể lùi. Could — làm nếu còn thời gian. Đây là MoSCoW không có chữ W: phần Won't nằm ở mục Out of scope của phiếu đăng ký đề tài.

**85 Must là MVP đã cam kết** (Register v1.2 §3.2 b: 79 Must của v1.1 + 6 FR thêm sau Review 1). 12 Should và 1 Could là extension, bị lùi trước tiên khi quá tải.

### 1.5 Tên chức năng

Mỗi FR có một Tên chức năng: nhãn ngắn, dùng làm tiêu đề mục trong Report, nhãn màn hình và menu ở frontend, và commit message. Cột Yêu cầu là văn bản yêu cầu và là căn cứ nghiệp vụ duy nhất; Tên chức năng chỉ là nhãn. Khi hai cột lệch nghĩa, Yêu cầu đúng và tên phải sửa. Tên tiếng Anh trong SRS §3 là bản gốc; tên tiếng Việt dưới đây là nhãn hiển thị.

### 1.6 Từ vựng đã đổi so với v1.1

| **v1.1** | **Từ v2.0** | **Căn cứ** |
|---|---|---|
| Committee | **Council** | SRS Record of Changes 29/10/2026 |
| Hội đồng 1.1 | **Council 1.1** | SRS §1, §5.5 |
| `MilestoneType = EligibilityCommittee` | loại mốc `Eligibility committee` + **outcome mode** `Claim ceiling` | SRS §5.5.1 |
| 3 mốc trong phạm vi | **5 mốc** (Review 1, Review 2, Council 1.1, Council 1.2, Council 2) | Register v1.2 §3.2 b; SRS §1, §5.5.3 |

**Outcome mode là khái niệm mới và quan trọng.** SRS §5.5.1 tách *loại mốc* (đánh giá cái gì) khỏi *outcome mode* (kết quả sinh ra thế nào): `None` (Review 1, Review 2), `Claim ceiling` (Council 1.1), `Score matrix` (Council 1.2, Council 2). Handler đọc outcome mode, nên thêm một mốc advisory ở kỳ sau không cần sửa code. Mọi chỗ v1.1 kiểm tra `MilestoneType == EligibilityCommittee` thì v2.0 kiểm tra `OutcomeMode == ClaimCeiling`.

## 2. Tổng quan

### 2.1 Phân bố theo nhóm module

| **Nhóm** | **Module** | **FR** | **Tỷ lệ** |
|---|---|---|---|
| Nền tảng | AUTH, USR, ACD | 21 | 21.4% |
| Phạm vi và khung đánh giá | REG, FWK | 17 | 17.3% |
| Vận hành buổi đánh giá | SCH, EVD | 21 | 21.4% |
| Ba trụ bằng chứng | OBS, AI, ANL | 20 | 20.4% |
| Triangulation và quyết định | TRI | 14 | 14.3% |
| Báo cáo | RPT | 5 | 5.1% |

### 2.2 Phân bố theo độ ưu tiên

| **Mức** | **FR** | **Tỷ lệ** |
|---|---|---|
| Must | 85 | 86.7% |
| Should | 12 | 12.2% |
| Could | 1 | 1.0% |

**12 FR Should:** `FR-AUTH-03`, `FR-AUTH-04`, `FR-AUTH-05`, `FR-USR-02`, `FR-ACD-03`, `FR-FWK-03`, `FR-SCH-08`, `FR-SCH-09`, `FR-ANL-04`, `FR-RPT-02`, `FR-RPT-04`, `FR-RPT-05`. **1 FR Could:** `FR-ACD-05`.

### 2.3 FR theo trụ bằng chứng

| **Trụ** | **Ai cung cấp** | **FR** |
|---|---|---|
| **Internal** | Nhóm khai, GVHD xác nhận | `FR-REG-06`, `FR-REG-07`, `FR-OBS-01`…`03` |
| **External** | Hội đồng quan sát trực tiếp | `FR-OBS-04`…`07`, `FR-OBS-10`, `FR-OBS-11` |
| **Industry** | Analytics + quy tắc hệ thống + AI | `FR-ANL-01`…`04`, `FR-AI-01`…`04` |
| **Hợp nhất** | Hệ thống | `FR-TRI-01`…`05` |
| **Quyết định** | Hội đồng | `FR-TRI-06`…`14` |

### 2.4 Ba lớp khoá

SRS §5.5.6 gom ba lớp khoá mà mọi module phải tôn trọng:

| **Khoá** | **Thời điểm** | **Ai bị khoá khỏi cái gì** | **Quy tắc** |
|---|---|---|---|
| 1. Niêm phong | `LockAt` của nhóm | Nhóm không đổi được tài liệu và commit được chấm | BR-18, BR-19 |
| 2. Trụ Internal | lúc niêm phong | GVHD không sửa được đánh giá Internal nữa | BR-40 |
| 3. Đánh giá ban đầu | lúc khoá lượt review | Trước: hội đồng không thấy bằng chứng Industry. Sau: thấy hết, nhưng mọi lần sửa đều giữ giá trị ban đầu | BR-31 |

Khoá 2 và khoá 3 chạy ngược chiều nhau cho cùng một mục đích: không ai điều chỉnh được trụ của mình sau khi đã xem trụ khác. Việc cho điểm ở Council 1.2 (`FR-TRI-13`) cũng chỉ mở sau khoá 3.

## 3. Yêu cầu chức năng

*Nhãn `[mới]` = FR thêm sau Review 1, không có ở v1.1. Nhãn `[sửa]` = FR đã có ở v1.1 nhưng nội dung, actor hoặc tiêu chí chấp nhận đã đổi trong SRS. Không nhãn = giữ nguyên như v1.1.*

### 3.1 AUTH — Authentication (6 FR)

*Trường dùng tài khoản Google, nên Google là cách đăng nhập chính (BR-15); mật khẩu chỉ là dự phòng và thuộc nhóm extension.*

| **ID** | **Tên chức năng** | **Yêu cầu** | **Actor** | **Pri** | **Tiêu chí chấp nhận** |
|---|---|---|---|---|---|
| **FR-AUTH-01** | Đăng nhập Google OAuth | Đăng nhập Google OAuth (OIDC) cho tài khoản đã được cấp | All | Must | • Email lạ → "Account has not been granted access" (BR-20)<br>• Lần đầu lưu Google subject identifier; các lần sau khớp theo nó, không khớp theo email<br>• Tài khoản không active bị từ chối |
| **FR-AUTH-02** | Cấp và xoay vòng token | Access token ngắn hạn và refresh token xoay vòng | SYS | Must | • Access token 15 phút; refresh token 7 ngày<br>• Dùng lại refresh token đã thu hồi → thu hồi cả chuỗi token |
| **FR-AUTH-03** | Tạo và đổi mật khẩu dự phòng | Tạo hoặc đổi mật khẩu dự phòng sau khi đã đăng nhập | All | Should | • Chính sách mật khẩu theo NFR-06; đổi mật khẩu thu hồi các phiên khác |
| **FR-AUTH-04** | Đăng nhập bằng mật khẩu | Đăng nhập bằng email và mật khẩu | All | Should | • 5 lần sai → khoá tài khoản 15 phút<br>• Thông báo lỗi không bao giờ tiết lộ email có tồn tại hay không |
| **FR-AUTH-05** | Đặt lại mật khẩu qua email | Đặt lại mật khẩu qua link gửi email | All | Should | • Link hiệu lực 30 phút, dùng một lần, chỉ cho tài khoản đã có mật khẩu |
| **FR-AUTH-06** | Đăng xuất | Đăng xuất | All | Must | • Thu hồi refresh token hiện tại |

### 3.2 USR — Users & System Administration (6 FR)

*Mọi tài khoản đến từ import; không có tự đăng ký và không tạo tay (BR-06, BR-20). Module do Administrator dùng, nhưng `FR-USR-04` thuộc sinh viên và `FR-USR-05` thuộc mọi người dùng. Dữ liệu profile (tên, chuyên ngành, khoá, bộ môn) chỉ đến từ file import; email, mã sinh viên và mã giảng viên là khoá khớp và không bao giờ đổi.*

| **ID** | **Tên chức năng** | **Yêu cầu** | **Actor** | **Pri** | **Tiêu chí chấp nhận** |
|---|---|---|---|---|---|
| **FR-USR-01** `[sửa]` | Quản lý người dùng và role tài khoản | Tìm, vô hiệu hoá và kích hoạt lại người dùng; gán role tài khoản | ADM | Must | • Một người giữ nhiều role; ADM cấp `ProgramManager` cho giảng viên đã import. Admin đầu tiên được seed lúc deploy. Không xoá cứng<br>• "Sửa" một user nghĩa là đổi trạng thái active và các role; dữ liệu profile chỉ đến từ import và chỉ đổi bằng import lại<br>• Role `Student` và `Lecturer` chỉ gán bằng import; ADM chỉ cấp và thu hồi `Admin` và `ProgramManager`<br>• `ProgramManager` chỉ cấp cho tài khoản có profile giảng viên; `Admin` không bao giờ cấp cho tài khoản có role `Student`<br>• Luôn còn ít nhất một Administrator đang active: thu hồi role hoặc vô hiệu hoá Administrator cuối cùng bị từ chối, kể cả khi tự làm với chính mình; kiểm tra và ghi nằm trong **một transaction**<br>• Vô hiệu hoá thu hồi mọi refresh token của người đó. Người còn phân công đang hoạt động vẫn vô hiệu hoá được; response liệt kê các phân công đó để PM thay người (`FR-SCH-13`)<br>• Tìm theo keyword (email, tên, mã), role, trạng thái và GitHub username, có phân trang |
| **FR-USR-02** `[sửa]` | Quản lý cấu hình hệ thống | Quản lý cấu hình hệ thống | ADM | Should | • Không lưu secret dưới dạng setting<br>• Lùi về module AI: chỉ sửa được danh mục key do code khai báo, kèm kiểu và giới hạn giá trị; không tạo và không xoá key |
| **FR-USR-03** `[sửa]` | Tra cứu audit log | Tra cứu audit log | ADM | Must | • Lọc theo người dùng, loại entity hoặc một record cụ thể, hành động và khoảng thời gian; hiện giá trị cũ và mới<br>• **Bắt buộc có khoảng thời gian tối đa 31 ngày**<br>• Kết quả hiện email và tên người thực hiện, mới nhất trước<br>• Chỉ Administrator, vì audit log chứa địa chỉ IP và giá trị cũ của mọi bảng |
| **FR-USR-04** `[sửa]` | Khai GitHub username | Sinh viên tự khai GitHub username | LDR, MEM; ADM giải phóng | Must | • Duy nhất trong toàn bộ sinh viên, không phân biệt hoa thường; theo quy tắc đặt tên của GitHub (1–39 ký tự, chữ, số và dấu gạch nối đơn, không gạch nối ở đầu hoặc cuối)<br>• Đổi được bất cứ lúc nào nhưng không được để trống; số đo đã niêm phong giữ nguyên, thay đổi chỉ áp dụng cho lần đo sau<br>• Username đã bị tài khoản khác chiếm thì ADM giải phóng được, bắt buộc có lý do, ghi vào audit log<br>• Ai xem được dashboard của một nhóm thì xem được username của nhóm đó; **không có tra cứu username tự do** cho người không phải Administrator |
| **FR-USR-05** `[sửa]` | Thông báo xử lý dữ liệu và ghi nhận xác nhận | Hiện thông báo xử lý dữ liệu và ghi nhận xác nhận của từng người trước lần dùng đầu và mỗi khi phiên bản thông báo đổi | All; ADM soạn | Must | • Thông báo nêu: lưu gì, để làm gì, bao lâu, tài liệu và mã nguồn được gửi cho nhà cung cấp LLM nào, liên hệ ai; ADM soạn trong **5 trường bắt buộc**<br>• Chưa xác nhận thì không vào được trang nào khác; lưu xác nhận theo từng phiên bản và mọi phiên bản được giữ nguyên<br>• **Research consent là một đồng ý riêng, tuỳ chọn**, cho hoặc rút ở màn hình My account; từ chối không bao giờ chặn việc dùng nền tảng<br>• Số phiên bản do nền tảng cấp; mỗi phiên bản có thời điểm hiệu lực. Trước thời điểm đó người dùng được nhắc và xác nhận sớm được nhưng không bị chặn; tối đa một phiên bản đang chờ, rút được trước khi có hiệu lực<br>• ADM xem được ai chưa xác nhận phiên bản hiện tại, lọc theo role |
| **FR-USR-06** `[mới]` | Xuất báo cáo phân quyền | Xuất báo cáo phân quyền: ai giữ role nào và phân công nào, ở nhóm nào và mốc nào | ADM; PM đọc phần xung đột | Must | • Một dòng cho mỗi người × role hoặc phân công, kèm nhóm, mốc, vai, ngày cấp và trạng thái tài khoản<br>• Phần xung đột phát hiện: GVHD đồng thời là thành viên hội đồng của cùng nhóm (BR-02); số lượng vai không khớp `RoundCouncilRoles` đã cấu hình; nhóm không có đúng một leader; tài khoản không active nhưng còn phân công đang hoạt động<br>• Lọc theo kỳ, mốc, nhóm và vai; xuất Excel và CSV; mọi lần xuất đều được lưu và ghi audit log<br>• Chỉ ADM xuất file; PM đọc phần xung đột của mốc đang xếp lịch |

### 3.3 ACD — Academic Setup & Milestone Chain (9 FR)

*Nơi khai báo quy trình của kỳ. Đây cũng là nơi hiện thực NFR-21: đổi mốc, thành phần hội đồng, trọng số OGA, **số lượng mốc trong chuỗi** là sửa dữ liệu, không deploy lại. So với v1.1, cấu hình nghiệp vụ đã **chuyển từ Administrator sang Program Manager** (SRS Record of Changes 29/10/2026); ADM chỉ còn giữ phần vận hành kỹ thuật.*

| **ID** | **Tên chức năng** | **Yêu cầu** | **Actor** | **Pri** | **Tiêu chí chấp nhận** |
|---|---|---|---|---|---|
| **FR-ACD-01** `[sửa]` | Quản lý kỳ học | Quản lý kỳ học, gồm hạn chốt baseline | **PM** *(v1.1: ADM)* | Must | • `EndDate` > `StartDate`<br>• PM đặt và gia hạn `BaselineDeadline`<br>• Bật/tắt AI theo kỳ vẫn thuộc ADM (`FR-AI-05`) |
| **FR-ACD-02** `[sửa]` | Import danh sách nhóm | Import danh sách nhóm của kỳ (nhóm, sinh viên, leader, GVHD) | PM | Must | • Idempotent, khớp theo email, mã sinh viên và mã đề tài; báo lỗi theo dòng và dòng hợp lệ vẫn được import; dùng lại giảng viên đã import<br>• **Import lại cập nhật tên, chuyên ngành và khoá** của sinh viên đã có, nhưng không bao giờ đổi email hay mã sinh viên |
| **FR-ACD-03** | Tạo và sửa nhóm thủ công | Tạo và sửa nhóm thủ công | PM | Should | • Đúng một leader; tối đa 2 GVHD |
| **FR-ACD-04** `[sửa]` | Cấu hình mốc đánh giá | Tạo và cấu hình mốc: loại, **outcome mode**, khung đánh giá, vai trò hội đồng, các hạn, chính sách phản biện, quy tắc slot | PM | Must | • Khung phải `Published` và cùng loại mốc; giá trị mặc định theo cấu hình Fall 2026 (SRS §5.5)<br>• Sửa được khi mốc còn `Draft` hoặc `SlotRegistration`<br>• **Loại mốc có 5 giá trị** (scope review, design review, eligibility, defense, second defense); mốc second-defense khai **mốc nguồn** thay vì khung đánh giá<br>• Mốc khai thứ tự của mình trong chuỗi và danh sách tài liệu bắt buộc (chỉ các document tag đang active) |
| **FR-ACD-05** | Sửa mô tả đề tài | Leader sửa mô tả đề tài | LDR | Could | |
| **FR-ACD-06** `[sửa]` | Import danh sách giảng viên | Import danh sách giảng viên | ADM, PM | Must | • Idempotent; giảng viên thiếu thì báo, không bao giờ tự vô hiệu hoá<br>• **Import lại cập nhật tên và bộ môn** của giảng viên đã có, nhưng không bao giờ đổi email hay mã giảng viên |
| **FR-ACD-07** `[sửa]` | Cấu hình các phần OGA | Cấu hình các phần OGA của kỳ (tên, trọng số, điểm sàn) theo syllabus hành dụng | **PM** *(v1.1: ADM)* | Must | • Seed từ syllabus; tổng trọng số = 100<br>• Khoá lại khi kỳ đã có điểm OGA đầu tiên |
| **FR-ACD-08** `[sửa]` | Chuyển trạng thái mốc | Chuyển trạng thái của một mốc theo vòng đời đã định | PM | Must | • Thứ tự bắt buộc `Draft → SlotRegistration → Scheduling → Submission → Reviewing → Closed`, không nhảy cóc, **cho cả 5 loại mốc**<br>• `Draft → SlotRegistration` yêu cầu một khung `Published` cùng loại (**hoặc một mốc nguồn cùng kỳ, với mốc second-defense**), đã cấu hình vai trò hội đồng, đã sinh time slot và đã đặt hạn đăng ký slot<br>• `SlotRegistration → Scheduling` khi PM đóng đợt đăng ký; liệt kê trước các nhóm chưa đủ slot yêu cầu và giảng viên chưa đăng ký slot nào<br>• **`Scheduling → Submission` tự động khi lịch được công bố (`FR-SCH-10`)**, nên cửa sổ nộp bài không bao giờ mở trước khi biết lịch *(v1.1: tự động khi một lần chạy được áp dụng — đã đổi)*<br>• `Submission → Reviewing` khi slot sớm nhất bắt đầu, hoặc PM chuyển sớm<br>• `Reviewing → Closed` chỉ khi mọi lượt ở `Completed` hoặc `Cancelled` và mọi quyết định ở `Published`; không thoả thì liệt kê các mục còn thiếu<br>• Quay lui duy nhất là `SlotRegistration → Draft`, và chỉ khi chưa có lịch rảnh nào. Mốc `Closed` là chỉ đọc; mọi lần chuyển ghi audit |
| **FR-ACD-09** `[mới]` | Nhân bản chuỗi mốc từ kỳ trước | Tạo chuỗi mốc của kỳ mới bằng cách nhân bản từ một kỳ đã có, rồi sửa | PM | Must | • Kỳ đích phải **chưa có mốc nào**<br>• **Được nhân bản:** mọi mốc (loại, thứ tự, outcome mode, chính sách phản biện, số slot nhóm bắt buộc, số nhóm mỗi council slot, số lượt tối đa mỗi giảng viên, số giờ công bố, hạn finalize), vai trò hội đồng, tài liệu bắt buộc và tham chiếu tới **cùng phiên bản khung đã Published**<br>• **Không nhân bản:** ngày và các hạn, time slot, lịch rảnh, hội đồng, nhóm và kết quả; mọi mốc mới bắt đầu ở `Draft` với ngày trống<br>• Mốc nguồn của một mốc second-defense được **remap** sang mốc tương ứng của kỳ đích<br>• PM giữ phiên bản khung cũ hoặc trỏ sang một phiên bản `Published` mới hơn cùng loại; **khung `Draft` không bao giờ được nhân bản**<br>• Sau khi nhân bản, thêm, bớt và đổi thứ tự mốc được; nghiệm thu NFR-21 là dựng được chuỗi 5 mốc Fall 2026 **và** một chuỗi có số mốc khác, chỉ bằng cấu hình<br>• Mỗi lần nhân bản ghi lại kỳ nguồn, kỳ đích, người thực hiện, thời điểm và các mốc đã tạo, và ghi audit. Không sửa code, không deploy lại |

### 3.4 REG — Scope & Traceability (10 FR)

*Nguyên tắc xuyên suốt: tính năng → use case → thiết kế → test case → kịch bản demo, và Council 1.1 đối chiếu chính xác theo chuỗi này. Không có module REG, hệ thống không biết nhóm đã hứa gì để so với cái đã làm.*

| **ID** | **Tên chức năng** | **Yêu cầu** | **Actor** | **Pri** | **Tiêu chí chấp nhận** |
|---|---|---|---|---|---|
| **FR-REG-01** | Nạp phiếu đăng ký v1.0 | Tải phiếu đăng ký v1.0 kèm danh sách tính năng | PM, SUP | Must | • Tạo thẳng ở trạng thái `Approved`; không bao giờ sửa được (BR-25) |
| **FR-REG-02** | Tạo phiên bản phiếu và Record of Changes | Tạo phiên bản mới từ bản gần nhất, sửa tính năng, viết Record of Changes | LDR | Must | • Tính năng được chép từ phiên bản trước<br>• Mỗi dòng thay đổi là Added/Modified/Deleted và gắn với một action item của Review 1 hoặc ghi căn cứ khác<br>• Bị chặn khi đã có baseline |
| **FR-REG-03** | Gửi phiên bản phiếu cho GVHD | Gửi phiên bản cho GVHD | LDR | Must | • Bắt buộc có file đính kèm; lưu SHA-256 |
| **FR-REG-04** | Duyệt hoặc trả lại phiên bản phiếu | Duyệt hoặc trả lại phiên bản đã gửi | SUP | Must | • Trả lại bắt buộc có nhận xét |
| **FR-REG-05** | Chốt baseline | Đánh dấu một phiên bản đã duyệt là baseline | SUP | Must | • Chỉ trước `BaselineDeadline` của kỳ; mỗi nhóm một baseline; thông báo cho nhóm |
| **FR-REG-06** `[sửa]` | Quản lý sổ use case | Quản lý sổ use case (mã, tên, tính năng, có đăng ký ở Report 3, số transaction, trạng thái) | LDR | Must | • Khi baseline đã có, tính năng phải thuộc baseline<br>• Use case bị bỏ hoặc đổi phải có ghi chú<br>• **Sửa được tới khi bộ minh chứng của Council 1.1 — mốc binding đầu tiên của chuỗi, nơi nhận định B1 và B2 đếm use case — bị niêm phong** |
| **FR-REG-07** | Xác nhận trạng thái use case | Xác nhận trạng thái use case của nhóm | SUP | Must | • Xác nhận từng cái hoặc hàng loạt; đổi trạng thái sau đó thì xác nhận bị xoá |
| **FR-REG-08** | Đăng ký demo workflow | Đăng ký demo workflow kèm use case bao phủ, actor, tiền điều kiện, kết quả mong đợi, người demo, thời lượng | LDR | Must | • 4–7 workflow; ít nhất một có nhánh ngoại lệ; mọi main actor xuất hiện (cảnh báo nếu thiếu) |
| **FR-REG-09** | Chốt danh sách demo workflow | Chốt danh sách workflow khi quyết định Review 2 được công bố; sau đó chỉ đổi khi có ghi chú của GVHD hoặc phản biện | SYS, SUP, REV | Must | • Thay đổi sau khi chốt được ghi vào audit log |
| **FR-REG-10** | Ma trận truy vết | Ma trận truy vết: tính năng baseline → use case → workflow → kết quả demo, và các tính năng baseline chưa có use case hoàn thành | Người được phân công | Must | • Xuất được; dùng trong hồ sơ minh chứng |

### 3.5 FWK — Assessment Framework (7 FR)

*Module làm cho hệ thống dùng được nhiều kỳ. Đổi quy định mà không sửa code là điều kiện tiên quyết để trường chạy pilot kỳ sau. **Toàn bộ actor của module đã chuyển từ ADM sang PM**: soạn và publish tiêu chí là việc của Program Manager, không phải vận hành kỹ thuật.*

| **ID** | **Tên chức năng** | **Yêu cầu** | **Actor** | **Pri** | **Tiêu chí chấp nhận** |
|---|---|---|---|---|---|
| **FR-FWK-01** `[sửa]` | Tạo khung và định nghĩa nhận định | Tạo khung nháp cho một loại mốc và định nghĩa nhận định (nhóm, kiểu giá trị, phạm vi, toán tử, ngưỡng, dung sai, cờ trọng yếu, mức trần, hướng dẫn) | **PM** *(v1.1: ADM)* | Must | • Mã nhận định duy nhất trong khung<br>• **Khung của loại mốc defense khai score component thay cho mức trần**: mã, tên, điểm tối đa, trọng số, phạm vi cho điểm (`Team` hoặc `Individual`), điểm sàn; tổng trọng số = 100 |
| **FR-FWK-02** `[sửa]` | Khai nguồn bằng chứng của nhận định | Định nghĩa cho từng nhận định: các nguồn (Internal, External, Industry), bắt buộc hay không, ghi tay hay dẫn xuất, check key và ngưỡng quy đổi mức cho nguồn dẫn xuất | **PM** *(v1.1: ADM)* | Must | • Nhận định `Individual` không được có nguồn Industry AI (BR-22)<br>• Check key phải tồn tại trong danh mục quy tắc, metric hoặc kiểm tra AI |
| **FR-FWK-03** `[sửa]` | Neo nhận định vào tiêu chuẩn | Neo nhận định vào tiêu chuẩn hoặc văn bản chính thức | **PM** *(v1.1: ADM)* | Should | • Hiện trên màn hình ghi nhận |
| **FR-FWK-04** `[sửa]` | Publish khung đánh giá | Publish khung sau khi kiểm tra hợp lệ | **PM** *(v1.1: ADM)* | Must | • Mọi nhận định có ≥ 1 nguồn; nhận định `Number`/`YesNo` có toán tử và ngưỡng; **mức trần chỉ tồn tại ở khung eligibility**<br>• **Khung defense có ≥ 1 score component và tổng trọng số = 100; mốc second-defense không có khung riêng và dùng lại tiêu chí của mốc nguồn**<br>• Đã `Published` là chỉ đọc (BR-21) |
| **FR-FWK-05** `[sửa]` | Tạo phiên bản khung mới | Tạo phiên bản mới từ một khung đã có | **PM** *(v1.1: ADM)* | Must | • Sao chép sâu; version + 1; trạng thái `Draft` |
| **FR-FWK-06** `[sửa]` | Seed khung đánh giá | Cung cấp khung seed cho các mốc của Fall 2026 | SYS | Must | • Nạp bằng **database seeder idempotent, khoá theo business key**<br>• `SE-REVIEW-1` v1 (11 nhận định) · `SE-REVIEW-2` v1 (13 nhận định) · `SE-COMMITTEE-1.1` v1 (25 nhận định)<br>• `SE-DEFENSE-1.2` v1 (ma trận điểm) chỉ seed sau khi GVHD xác nhận các score component |
| **FR-FWK-07** `[mới]` | Lịch sử tiêu chí | Hiện lịch sử phiên bản của một khung, khác biệt giữa hai phiên bản, và phiên bản nào đã dùng cho quyết định nào | PM, SUP, CNC | Must | • Liệt kê mọi phiên bản của một mã khung theo thứ tự, kèm trạng thái, người publish, thời điểm và phiên bản mà nó thay thế<br>• So sánh hai phiên bản: nhận định được thêm, bị bỏ hoặc bị đổi, và với mỗi nhận định bị đổi thì **thuộc tính nào đổi** (ngưỡng, dung sai, mức trần, cờ trọng yếu, nguồn, check key)<br>• Từ một phiên bản: các mốc đã dùng nó và các quyết định đã công bố dựa trên nó. Từ một quyết định đã công bố: **đúng phiên bản khung đã dùng, lưu lúc soạn quyết định, không đọc lại từ mốc**<br>• Chỉ đọc; mọi thay đổi vẫn đi qua `FR-FWK-05`. Kết quả của kỳ trước vẫn giải thích được sau khi ngưỡng đổi (BR-21) |

### 3.6 SCH — Scheduling (13 FR)

*Hai pha: pha 1 giải ràng buộc cứng về con người, pha 2 gán phòng — vì phòng thường được cấp sau (BR-16). **Thay đổi lớn so với v1.1:** áp dụng một lần chạy không còn tự chuyển trạng thái mốc; việc đó chuyển sang `FR-SCH-10` (công bố lịch), nên nhóm không bao giờ nộp bài trước khi biết lịch.*

| **ID** | **Tên chức năng** | **Yêu cầu** | **Actor** | **Pri** | **Tiêu chí chấp nhận** |
|---|---|---|---|---|---|
| **FR-SCH-01** | Quản lý khuôn slot trong ngày | Quản lý khuôn slot trong ngày | ADM | Must | • Slot đã sinh không bị ảnh hưởng |
| **FR-SCH-02** | Sinh slot cho ngày review | Sinh slot cho các ngày review được chọn | PM | Must | • 5 slot mỗi ngày; không trùng |
| **FR-SCH-03** | Giảng viên đăng ký lịch rảnh | Giảng viên đăng ký lịch rảnh | LEC | Must | • Không giới hạn số slot; tới hạn chung của mốc |
| **FR-SCH-04** | Nhóm đăng ký lịch rảnh | Nhóm đăng ký lịch rảnh | LDR | Must | • Đúng số slot nhóm bắt buộc, lưu trong một transaction, trước hạn chung |
| **FR-SCH-05** `[sửa]` | Chạy xếp lịch pha 1 | Chạy xếp lịch pha 1: lập hội đồng đủ vai, xếp nhóm vào slot và vị trí | PM | Must | • Ràng buộc cứng H1–H9 (SRS §5.4); ghi lại mọi lần chạy và giải thích được khi vô nghiệm<br>• **Xếp lịch không phụ thuộc việc nộp bài**: mọi nhóm của mốc trừ nhóm bị tạm dừng đều được xếp lịch, kể cả nhóm chưa nộp gì; lịch được áp dụng và công bố trước cửa sổ nộp bài |
| **FR-SCH-06** `[sửa]` | So sánh và áp dụng lần chạy | So sánh các lần chạy và áp dụng một lần | PM | Must | • Mỗi pha chỉ một lần chạy được áp dụng; áp dụng thì tính `LockAt`<br>• **Áp dụng không đổi trạng thái mốc; việc đó thuộc `FR-SCH-10`** *(v1.1: áp dụng thì chuyển mốc sang `Submission` — đã đổi)* |
| **FR-SCH-07** | Lập hội đồng và xếp lịch thủ công | Lập hội đồng và xếp nhóm thủ công, hoặc điều chỉnh lịch đã áp dụng | PM | Must | • Dùng chung bộ kiểm tra ràng buộc với `FR-SCH-05`, `FR-SCH-12` và `FR-SCH-13`; chuyển nhóm thì tính lại `LockAt` |
| **FR-SCH-08** | Quản lý phòng | Quản lý phòng | PM | Should | • Vô hiệu hoá, không xoá |
| **FR-SCH-09** | Gán phòng pha 2 | Chạy gán phòng pha 2 hoặc gán thủ công | PM | Should | • Một hội đồng một phòng mỗi slot; báo số lần đổi phòng |
| **FR-SCH-10** `[sửa]` | Công bố lịch | Công bố lịch và gửi thông báo | PM | Must | • Thông báo cho mọi thành viên hội đồng và mọi thành viên nhóm<br>• **Yêu cầu mốc đang ở `Scheduling` với một lần chạy pha 1 đã áp dụng hoặc một lịch thủ công hoàn chỉnh; công bố thì chuyển mốc sang `Submission` và mở cửa sổ nộp bài (`FR-ACD-08`)**<br>• Gán phòng **không** là tiền điều kiện; phòng thêm được sau khi công bố (BR-16) |
| **FR-SCH-11** | Xem lịch của mình | Xem lịch của mình kèm vai trò, giờ, phòng, hội đồng | LEC, LDR, MEM | Must | |
| **FR-SCH-12** | Huỷ hoặc xếp lại lượt review | Huỷ hoặc xếp lại một lượt review | PM | Must | • Huỷ đặt `Cancelled` và bắt buộc có lý do; lượt đã `Completed` không huỷ được, lượt có quyết định đã `Approved` hoặc `Published` cũng không<br>• Xếp lại chuyển lượt sang council slot khác qua bộ kiểm tra dùng chung, và tính lại `LockAt`<br>• Bộ minh chứng đã `Sealed` thì giữ nguyên dù `LockAt` mới muộn hơn (BR-19); PM được cảnh báo<br>• Cả hai thao tác thông báo cho nhóm và hội đồng, và ghi audit |
| **FR-SCH-13** | Thay thành viên hội đồng | Thay một thành viên hội đồng sau khi lịch đã áp dụng | PM | Must | • Chỉ khi mọi lượt của hội đồng đó còn ở `Scheduled`<br>• Bộ kiểm tra dùng chung: BR-02 cho mọi vai, BR-12 cho vai Reviewer theo chính sách phản biện, số lượng mỗi vai theo vai trò hội đồng đã cấu hình, và H3<br>• Bắt buộc có lý do; ghi audit; thông báo cho người cũ, người mới và các nhóm liên quan |

### 3.7 EVD — Evidence Management (8 FR)

*Mọi bằng chứng của công cụ phải được tính trên một bộ tài liệu cố định và một commit cố định. Nếu nhóm còn sửa được thì AI, Analytics và hội đồng có thể đang nhìn ba thứ khác nhau. **Mới ở v2.0:** nhóm thiếu tài liệu bắt buộc vẫn giữ lượt review, bộ minh chứng bị niêm phong ở trạng thái incomplete và nhận định về việc nộp bài bị đánh fail — thay vì chặn quy trình.*

| **ID** | **Tên chức năng** | **Yêu cầu** | **Actor** | **Pri** | **Tiêu chí chấp nhận** |
|---|---|---|---|---|---|
| **FR-EVD-01** | Tải tài liệu theo tag | Tải tài liệu lên với một tag; hệ thống tự gán số phiên bản | LDR | Must | • Chỉ khi `Draft` và trước `LockAt`<br>• Lưu SHA-256, kích thước và loại; loại và cỡ theo NFR-07 |
| **FR-EVD-02** | Liệt kê và lọc tài liệu | Liệt kê tài liệu, lọc theo tag | LDR, MEM, SUP, CNC | Must | • Không lọc: mới nhất trước; theo tag: phiên bản cao nhất trước; có nhãn `Latest` và `Final`<br>• Thành viên hội đồng chỉ thấy bộ đã `Sealed` (BR-24) |
| **FR-EVD-03** | Tải xuống tài liệu | Tải xuống với tên file do hệ thống sinh | LDR, MEM, SUP, CNC | Must | • `{ProjectCode}_{Milestone}_{Tag}_v{N}.{ext}` |
| **FR-EVD-04** `[sửa]` | Finalize bộ minh chứng | Finalize bộ minh chứng | LDR | Must | • Đang `Draft` và trước `LockAt`; liệt kê các phiên bản mới nhất<br>• Chỉ khoá tài liệu; commit được lấy lúc niêm phong<br>• **Liệt kê các document tag bắt buộc còn thiếu và cảnh báo, nhưng không chặn finalize** |
| **FR-EVD-05** `[sửa]` | Niêm phong bộ minh chứng | Niêm phong bộ minh chứng của mọi nhóm đã có lịch, tại `LockAt` | SYS | Must | • Chạy mỗi 5 phút, idempotent<br>• Bộ còn `Draft` hoặc trống → `Sealed` với cờ auto-finalized<br>• **Nếu thiếu ít nhất một tag bắt buộc hoặc chưa nộp gì, bộ được niêm phong ở trạng thái incomplete; nhóm vẫn giữ lượt review và các nhận định về việc nộp bài nhận một quan sát Industry fail từ quy tắc dẫn xuất**<br>• Lấy HEAD SHA của nhánh mặc định; kích hoạt snapshot Analytics và sinh hồ sơ minh chứng<br>• Lỗi GitHub không chặn niêm phong; bỏ qua các lượt `Cancelled` |
| **FR-EVD-06** | Quản lý tag tài liệu | Quản lý tag tài liệu | ADM | Must | • Chỉ vô hiệu hoá |
| **FR-EVD-07** | Đăng ký repository GitHub | Đăng ký repository GitHub | LDR | Must | • Kiểm quyền truy cập qua GitHub App; mỗi nhóm một repository đang hoạt động |
| **FR-EVD-08** | Huỷ Finalize | Huỷ Finalize | LDR | Must | • Đang `Finalized` và trước `LockAt`; xoá thời điểm finalize; có audit |

### 3.8 OBS — Council Session & Observations (11 FR)

*Nơi con người ghi lại quan sát của mình. Không có module này thì không có gì để đối chiếu với công cụ, và hệ thống trở thành "AI chấm bài" — đúng thứ BR-08 và BR-22 cấm. **Mới ở v2.0:** biên bản đồng thời (`FR-OBS-11`), đáp ứng yêu cầu "nhiều thành viên viết biên bản trên một màn hình" của Register v1.2 §3.2 b (2).*

| **ID** | **Tên chức năng** | **Yêu cầu** | **Actor** | **Pri** | **Tiêu chí chấp nhận** |
|---|---|---|---|---|---|
| **FR-OBS-01** | Ghi đánh giá Internal | Ghi đánh giá Internal cho các nhận định Internal ghi tay của mốc, và xác nhận khai báo của nhóm | SUP | Must | • Trước `LockAt` của nhóm; chỉ đọc sau khi niêm phong (BR-40)<br>• Mức kèm ghi chú; xác nhận có đóng dấu thời gian<br>• Bao gồm tỉ lệ dự họp với GVHD của từng sinh viên (nhận định S2) |
| **FR-OBS-02** | Khai bảng đóng góp | Khai bảng đóng góp cho mốc (vai trò, công việc, đường dẫn code phụ trách, giờ công, tỉ lệ) | LDR | Must | • Tổng tỉ lệ = 100<br>• Đường dẫn code phụ trách là mẫu glob, dùng cho nhận định A1<br>• GVHD xác nhận qua `FR-OBS-01` |
| **FR-OBS-03** `[sửa]` | Nhập điểm OGA | Nhập điểm OGA của Report 1–7 cho từng sinh viên | SUP | Must | • Thang 0–10<br>• **Report 1–6 sửa được tới khi lượt Council 1.1 của nhóm bắt đầu; Report 7 tới khi lượt Council 1.2 bắt đầu** *(chờ GVHD xác nhận — open issue #9)*<br>• Hiện OGA hiện tại (BR-36) và cảnh báo phần dưới điểm sàn |
| **FR-OBS-04** | Ghi đánh giá External | Ghi đánh giá External cho các nhận định External ghi tay | CNC | Must | • Bằng chứng công cụ bị ẩn tới khi khoá (BR-31); thao tác khoá thuộc `FR-OBS-10`<br>• Sửa sau khi khoá thì giữ giá trị ban đầu và bắt buộc ghi chú |
| **FR-OBS-05** | Ghi kết quả demo | Ghi kết quả demo theo workflow và theo use case, gồm kiểm transaction của 3 use case chọn ngẫu nhiên | REV, SEC | Must | • Hệ thống đề xuất 3 use case `Completed` ngẫu nhiên<br>• Use case chỉ tính là hoàn thành khi demo đạt (BR-33)<br>• Ghi SHA mà bản demo hiển thị và cảnh báo khi khác commit đã niêm phong (BR-42) |
| **FR-OBS-06** | Ghi lỗi phát hiện khi demo | Ghi lỗi phát hiện khi demo kèm mức độ, bước tái hiện, ảnh chụp màn hình | SEC, REV | Must | • Mức độ `Minor`, `LogicError`, `ShowStopper`; số đếm nuôi nhận định B3, B4 |
| **FR-OBS-07** | Điểm danh | Điểm danh | SEC | Must | • Lý do vắng là tuỳ chọn; nuôi nhận định C5 |
| **FR-OBS-08** | Sinh hồ sơ minh chứng | Sinh hồ sơ minh chứng cho hội đồng sau khi niêm phong | SYS | Must | • Ma trận truy vết, tỉ lệ use case, tỉ lệ đóng góp so với tỉ lệ commit, timeline commit, quan sát dẫn xuất; kết quả AI chỉ có nếu đã chạy<br>• Hội đồng xem được trước buổi; phần Industry vẫn bị che theo BR-31 tới khi khoá |
| **FR-OBS-09** | Tính điều kiện cá nhân | Tính điều kiện cá nhân (A3, S1, S2) ngay khi có dữ liệu và cảnh báo GVHD lẫn sinh viên | SYS | Must | • Tính lại mỗi khi OGA hoặc điểm danh đổi<br>• Cảnh báo khi điều kiện không đạt; hiện trong hồ sơ minh chứng (BR-39) |
| **FR-OBS-10** `[sửa]` | Mở, khoá và đóng lượt review | Mở và đóng một lượt review, và khoá đánh giá ban đầu của hội đồng | CNC | Must | • Mở yêu cầu bộ minh chứng ở `Sealed` và người thực hiện là thành viên hội đồng của lượt đó; trạng thái thành `InProgress`<br>• **Ở các mốc có Chair (eligibility, defense, second defense) chỉ Chair mở, khoá và đóng**; ở Review 1 và Review 2 bất kỳ thành viên hội đồng nào, và hành động được quy cho người đó *(v1.1: chỉ nói tới Hội đồng 1.1)*<br>• Khoá ghi thời điểm khoá, chụp giá trị ban đầu của mọi quan sát External ghi tay, rồi mới hiện bằng chứng Industry và tính kết quả nhận định (BR-31, `FR-TRI-02`)<br>• Đóng yêu cầu đã điểm danh và đã khoá đánh giá; lượt `Completed` không mở lại được; lượt `Cancelled` không mở được |
| **FR-OBS-11** `[mới]` | Biên bản đồng thời | Nhiều thành viên hội đồng cùng viết biên bản của một lượt trên một màn hình, mỗi dòng gắn với tác giả của nó | CNC | Must | • Biên bản là **danh sách dòng có thứ tự**, mỗi dòng có tác giả, thời điểm tạo và thời điểm sửa cuối<br>• Mọi thành viên hội đồng của lượt thêm, sửa và xoá **dòng của mình**; Chair và Secretary sửa và xoá được **mọi dòng**, và mỗi lần sửa như vậy ghi lại ai làm<br>• Thay đổi xuất hiện trên màn hình người khác **trong 2 s**; hiện những ai đang ở trong lượt<br>• Hai người sửa cùng một dòng: người thứ hai **bị từ chối kèm nội dung hiện tại**, không bao giờ bị ghi đè âm thầm<br>• Mất kết nối: client giữ bản nháp cục bộ và gửi lại; **không mất dòng nào server đã nhận**<br>• Biên bản thành chỉ đọc khi lượt `Completed` hoặc quyết định `Approved`; được nạp vào quyết định kèm tên từng tác giả (`FR-TRI-06`) |

### 3.9 AI — AI Assessment (5 FR)

*Tính năng AI phải được thiết kế, kiểm thử và bảo vệ như mọi thành phần khác, không được trình bày ở dạng "gọi API và hiển thị kết quả". Bộ FR này cộng với NFR-22…NFR-27 đáp ứng từng hạng mục đó.*

| **ID** | **Tên chức năng** | **Yêu cầu** | **Actor** | **Pri** | **Tiêu chí chấp nhận** |
|---|---|---|---|---|---|
| **FR-AI-01** | Kích hoạt một lần chạy AI | Kích hoạt một lần chạy AI trên bộ minh chứng đã niêm phong | SUP, CNC | Must | • Chỉ khi AI đang bật cho kỳ<br>• Dùng lại run đã `Succeeded` cùng submission, model và phiên bản prompt, trừ khi buộc chạy lại; chạy bất đồng bộ, hiện trạng thái<br>• Thành viên hội đồng kích hoạt được bất cứ lúc nào sau khi niêm phong, nhưng **không đọc được kết quả nhận định và phát hiện của nhóm mình chấm cho tới khi đánh giá được khoá** (BR-31); họ chỉ thấy trạng thái run<br>• GVHD không bị giới hạn này vì trụ Internal đã bị khoá tại thời điểm niêm phong (BR-40) |
| **FR-AI-02** | Thực hiện các kiểm tra AI | Thực hiện các kiểm tra AI đã map trong khung và lưu một kết quả mỗi nhận định kèm giá trị, độ tự tin, lý do và ≥ 1 vị trí minh chứng | SYS | Must | • Các kiểm tra: đếm use case và transaction trong SRS; use case ↔ code; SRS ↔ sản phẩm; SDD ↔ code; ngôn ngữ báo cáo; tính thật của test report<br>• Output phải khớp JSON schema; sai → run `Failed` |
| **FR-AI-03** | Báo phát hiện của AI | Báo phát hiện (mâu thuẫn tài liệu–code, rủi ro, khuyến nghị) gắn với nhận định | SYS | Must | • Mỗi phát hiện có loại, mức độ và minh chứng |
| **FR-AI-04** | Xác nhận hoặc bác bỏ phát hiện | Xác nhận hoặc bác bỏ phát hiện | SUP; CNC sau khi khoá | Must | • Ghi ai và lúc nào; dùng để đo precision (NFR-22)<br>• Thành viên hội đồng chỉ xác nhận/bác bỏ được sau khi lượt của nhóm đó đã khoá đánh giá (BR-31); trước đó request bị từ chối |
| **FR-AI-05** | Bật và tắt AI theo kỳ | Bật/tắt AI theo kỳ; hiện rõ dữ liệu nào được gửi cho nhà cung cấp | ADM | Must | • Mặc định bật; tắt → quan sát Industry AI là `Unavailable`, không phải lỗi (BR-34)<br>• Email và mã số sinh viên bị loại khỏi prompt |

### 3.10 ANL — Analytics Engine (4 FR)

*Tính toán xác định, không dùng AI — cùng đầu vào luôn ra cùng kết quả. Đây là lý do nó đứng được như bằng chứng trước hội đồng.*

| **ID** | **Tên chức năng** | **Yêu cầu** | **Actor** | **Pri** | **Tiêu chí chấp nhận** |
|---|---|---|---|---|---|
| **FR-ANL-01** | Đồng bộ commit và pull request | Đồng bộ commit và pull request | SYS | Must | • Mỗi 6 giờ và theo yêu cầu; tăng dần; biết rate limit |
| **FR-ANL-02** | Chụp snapshot lúc niêm phong | Chụp snapshot lúc niêm phong (GitHub, SonarQube, coverage) | SYS | Must | • Ghi lại phiên bản công cụ |
| **FR-ANL-03** | Dashboard analytics | Dashboard: phân bố commit theo tuần của từng sinh viên, tỉ lệ đóng góp thực so với khai, tỉ lệ PR có review, xu hướng chất lượng và coverage | SUP, PM, LDR, MEM; CNC sau khi khoá | Must | • Loại trừ commit merge<br>• Thành viên hội đồng không xem được dashboard của nhóm mình chấm cho tới khi đánh giá được khoá (BR-31); sau khi khoá thì xem đầy đủ<br>• GVHD xem suốt kỳ là có chủ ý (formative), vì trụ Internal đã bị khoá tại thời điểm niêm phong (BR-40)<br>• Nhóm chỉ xem dashboard của chính nhóm mình |
| **FR-ANL-04** | Cảnh báo sớm trước mốc | Gửi cảnh báo sớm cho GVHD và nhóm trước mỗi mốc | SYS | Should | • Quy tắc: commit dồn vào một người · commit dồn vào các tuần cuối · dưới 20 use case có 3–7 transaction · chênh lệch giữa tỉ lệ khai và tỉ lệ commit |

### 3.11 TRI — Triangulation & Decision (14 FR)

*Lõi của đề tài. Mười một module kia tồn tại để module này có dữ liệu. **Mới ở v2.0:** `FR-TRI-13` (cho điểm Council 1.2) và `FR-TRI-14` (chuyển mục fail sang Council 2) — hai FR đưa Council 1.2 và Council 2 vào phạm vi.*

| **ID** | **Tên chức năng** | **Yêu cầu** | **Actor** | **Pri** | **Tiêu chí chấp nhận** |
|---|---|---|---|---|---|
| **FR-TRI-01** | Dẫn xuất quan sát | Dẫn xuất quan sát từ dữ liệu có cấu trúc và từ công cụ | SYS | Must | • Theo bảng dẫn xuất của khung; tính lại khi dữ liệu gốc đổi |
| **FR-TRI-02** `[sửa]` | Tính kết quả nhận định (TRI-2) | Tính kết quả nhận định bằng thuật toán TRI-2 | SYS | Must | • Lưu `AlgorithmVersion`<br>• **Tính lại cho một nhóm trong 2 s (NFR-03)** |
| **FR-TRI-03** | Ma trận triangulation | Hiện ma trận triangulation (nhận định × nguồn) kèm minh chứng và phán định | SUP, CNC, PM | Must | • Ô xung đột được tô nổi; mỗi ô mở được minh chứng trong ≤ 3 lần bấm (NFR-14)<br>• Cột Industry bị che với thành viên hội đồng tới khi khoá đánh giá (BR-31) |
| **FR-TRI-04** `[sửa]` | Xử lý xung đột giữa các nguồn | Xử lý xung đột bằng cách chốt giá trị cuối kèm ghi chú | CNC | Must | • **Bắt buộc trước khi gửi duyệt quyết định ở các mốc binding** (BR-32); ở Review 1 và Review 2 là cảnh báo cần xác nhận<br>• Theo quy tắc xác minh một phần (BR-41) |
| **FR-TRI-05** `[sửa]` | Tính kết luận gợi ý | Tính kết luận gợi ý cho nhóm và cho từng sinh viên | SYS | Must | • Nhóm: mức trần xấu nhất trong các nhận định phạm vi Team (BR-28)<br>• Sinh viên: xấu hơn giữa kết luận nhóm và mức trần của chính mình (BR-35)<br>• Liệt kê các nhận định gây ra từng mức trần<br>• **Chỉ chạy ở mốc có `OutcomeMode = Claim ceiling`** (BR-27) *(v1.1: chỉ ở mốc `EligibilityCommittee` — nay đọc outcome mode, không đọc loại mốc)* |
| **FR-TRI-06** `[sửa]` | Soạn quyết định mốc | Soạn quyết định: biên bản, kết luận nhóm và kết luận từng sinh viên, hạn chỉnh sửa, các mục cần xử lý | CNC | Must | • Không được chọn tốt hơn gợi ý; chọn xấu hơn phải có ghi chú; kết luận của sinh viên không bao giờ tốt hơn của nhóm<br>• `PassWithRevisions` bắt buộc có hạn và ≥ 1 mục Mandatory<br>• Ở mốc advisory (Review 1, Review 2) bản ghi quyết định vẫn được tạo nhưng các trường kết luận để trống và không sinh kết luận sinh viên; BR-28 không áp dụng<br>• **Ở mốc defense, kết quả đến từ `FR-TRI-13`, không từ `FR-TRI-05`**<br>• **Quyết định lưu mã và phiên bản khung tại thời điểm soạn (`FR-FWK-07`) và nạp biên bản kèm tên từng tác giả (`FR-OBS-11`)** |
| **FR-TRI-07** | Tạo mục cần xử lý | Tạo mục cần xử lý (`Mandatory`/`Recommended`), gắn được với nhận định | CNC | Must | |
| **FR-TRI-08** `[sửa]` | Duyệt quyết định | Duyệt hoặc từ chối quyết định | CNC | Must | • `Approved` khi **mọi** thành viên duyệt (BR-09); từ chối phải có nhận xét và xoá sạch chữ ký |
| **FR-TRI-09** `[sửa]` | Công bố quyết định | Công bố quyết định; sinh biên bản hoặc bảng yêu cầu chỉnh sửa | CNC | Must | • Cảnh báo PM khi quá số giờ công bố (BR-29); thông báo cho nhóm<br>• **Ở mốc defense, sinh thêm bảng điểm (score sheet)** |
| **FR-TRI-10** | Theo dõi hạn chỉnh sửa | Chạy theo dõi tại hạn chỉnh sửa | SYS | Must | • Mọi mục Mandatory đã `Verified` → `Completed`; ngược lại → `Failed` và kết luận hiệu lực thành `Redo` cho nhóm và từng sinh viên (BR-30); thông báo cho nhóm và hội đồng |
| **FR-TRI-11** | Phản hồi mục cần xử lý | Phản hồi mục cần xử lý kèm minh chứng | LDR | Must | • Trước hạn |
| **FR-TRI-12** `[sửa]` | Xác nhận phản hồi | Xác nhận hoặc từ chối phản hồi | REV (mốc binding); SUP hoặc REV (Review 1/2) | Must | • Từ chối phải có ghi chú |
| **FR-TRI-13** `[mới]` | Cho điểm và tổng hợp Council 1.2 | Mỗi thành viên hội đồng cho điểm từng sinh viên trên từng thành phần của ma trận điểm; nền tảng tổng hợp theo công thức đã cấu hình và sinh bảng điểm cùng kết quả cuối | CNC cho điểm; SYS tổng hợp; PM xem | Must | • **Chỉ ở mốc có `OutcomeMode = Score matrix`**; nơi khác request bị từ chối<br>• Ma trận = score component của khung × sinh viên của nhóm; mỗi ô là điểm của **một** thành viên cho **một** sinh viên trên **một** thành phần, kèm ghi chú tuỳ chọn. Thành phần phạm vi Team nhận một điểm cho cả nhóm<br>• **Cho điểm chỉ mở sau khi đánh giá của lượt đã khoá** (cùng quy tắc BR-31), để điểm không bị neo vào bằng chứng công cụ<br>• Trước khi lượt đóng, mỗi thành viên chỉ thấy và sửa điểm của mình; **Chair thấy toàn ma trận**<br>• Tổng hợp: theo từng sinh viên và thành phần, lấy **trung bình các thành viên đã cho điểm**; tổng = Σ(trọng số × điểm thành phần) / Σ(trọng số) trên các thành phần đã có điểm; **lưu phiên bản công thức**<br>• Gửi duyệt bị chặn khi còn thành phần thiếu điểm của bất kỳ thành viên nào, hoặc còn nhận định bắt buộc ở `Pending` hay `Conflict` (BR-32)<br>• Kết quả cuối của mỗi sinh viên: `Pass` khi tổng đạt ngưỡng đậu của khung **và** không thành phần nào dưới điểm sàn; ngược lại `RetakeDefense2`. BR-35 vẫn áp dụng<br>• Nhận định của mốc **vẫn được tính và vẫn hiện trong ma trận triangulation**; điểm là kết quả của mốc defense, không phải điểm tổng hợp ba trụ<br>• Bảng điểm xuất được; sau khi công bố mỗi sinh viên chỉ thấy điểm của mình (BR-23, BR-35) |
| **FR-TRI-14** `[mới]` | Chuyển mục fail sang Council 2 | Chuyển các mục fail của một nhóm hoặc một sinh viên sang mốc second-defense kèm chuỗi minh chứng | PM; SYS | Must | • **Nguồn:** quyết định Council 1.1 đã công bố với kết luận `RetakeDefense2`, hoặc kết quả `RetakeDefense2` ở Council 1.2 *(xử lý trường hợp theo dõi chỉnh sửa bị fail: chờ GVHD quyết — open issue #7)*<br>• Mỗi lần chuyển ghi lại mốc đích, nhóm, sinh viên (trống nếu phạm vi nhóm), quyết định nguồn, mã các nhận định hoặc score component bị fail, lý do, người thực hiện và thời điểm<br>• **Council 2 dùng tiêu chí của mốc fail, đọc từ phiên bản khung mà quyết định nguồn đã dùng; nó không có tiêu chí riêng**<br>• Chuỗi minh chứng được giữ: bộ minh chứng đã niêm phong của mốc nguồn vẫn truy cập được từ hồ sơ Council 2 và **niêm phong cũ không bao giờ bị mở lại** (BR-19)<br>• Nhóm được chuyển vẫn đăng ký slot và được xếp lịch như nhóm khác; Council 2 **chỉ** chấm các mục được chuyển<br>• Trạng thái `Pending → Scheduled → Resolved` hoặc `Failed`; PM xem danh sách lọc theo lý do; mọi lần chuyển ghi audit và thông báo cho nhóm lẫn GVHD |

### 3.12 RPT — Reporting (5 FR)

| **ID** | **Tên chức năng** | **Yêu cầu** | **Actor** | **Pri** | **Tiêu chí chấp nhận** |
|---|---|---|---|---|---|
| **FR-RPT-01** | Dashboard tiến độ mốc | Dashboard tiến độ theo mốc | PM | Must | • Slot, bộ minh chứng, quan sát, xung đột, quyết định, kết luận |
| **FR-RPT-02** | Xuất tổng hợp mốc | Xuất tổng hợp mốc | PM | Should | • File Excel các kết luận và mục cần xử lý |
| **FR-RPT-03** `[sửa]` | Xem quyết định đã công bố | Nhóm xem quyết định đã công bố, mục cần xử lý và kết quả nhận định | LDR, MEM | Must | • Không thấy gì trước khi công bố (BR-23)<br>• Mỗi sinh viên thấy kết luận của nhóm và của chính mình, không thấy của người khác<br>• **Ở mốc score-matrix, mỗi sinh viên thấy điểm từng thành phần và điểm tổng của mình, không thấy điểm mà từng thành viên hội đồng đã cho** |
| **FR-RPT-04** `[sửa]` | Thông báo trong ứng dụng | Thông báo trong ứng dụng cho các sự kiện chính | SYS | Should | • Mở đăng ký, công bố lịch, 24 h trước `LockAt`, đã niêm phong, công bố quyết định, tới hạn mục cần xử lý, kết quả theo dõi, huỷ hoặc đổi lịch lượt review, thay thành viên hội đồng, **chuyển sang Council 2** |
| **FR-RPT-05** `[sửa]` | Xuất bộ dữ liệu nghiên cứu ẩn danh | Xuất bộ dữ liệu nghiên cứu ẩn danh | PM | Should | • Theo từng nhận định: giá trị các nguồn, trạng thái đồng thuận, giá trị External ban đầu so với cuối, xác nhận của AI; không có tên hay mã số, và **không xuất identifier tuần tự thô**<br>• **Chỉ chứa dữ liệu của những người đã đồng ý nghiên cứu (`FR-USR-05`); số dòng bị loại được đếm trong báo cáo kèm theo**<br>• **Mỗi dòng kèm phiên bản khung, commit đã niêm phong, phiên bản prompt và model AI** |

## 4. Ghi chú về tính toàn vẹn của bản xuất

• Tổng FR đếm lại từ dữ liệu của file này: **98**, khớp con số Report 3 §1 ("98 functions in 12 modules") và Register v1.2 §3.2 b.

• Phân bố độ ưu tiên đếm lại: **Must 85 · Should 12 · Could 1**, khớp Report 3 §1 ("the 85 Must functions… The 12 Should functions and 1 Could function are extensions").

• Số FR mỗi module đếm lại khớp cột FR ở §1.2 cho cả 12 module: AUTH 6 · USR 6 · ACD 9 · REG 10 · FWK 7 · SCH 13 · EVD 8 · OBS 11 · AI 5 · ANL 4 · TRI 14 · RPT 5.

• Không có mã FR trùng và không có mã bị bỏ trống trong từng module.

• **Những con số file này KHÔNG sở hữu và không được trích từ đây:** số business rule (BR — Report 3 §5.1), số NFR (Report 3 §4.2), số use case (Report 3 §2.2), số nhận định của từng khung (Report 3 §5.5.5), số bảng dữ liệu (Report 4 / `triassess-database-design`). Mỗi con số nằm ở đúng một tài liệu; đọc ở đó.

## 5. Sai khác so với v1.1 và việc còn phải làm

### 5.1 Sáu FR mới (Register v1.2 §3.2 b)

| **FR** | **Chức năng** | **Mốc / module liên quan** |
|---|---|---|
| `FR-ACD-09` | Nhân bản chuỗi mốc từ kỳ trước | nghiệm thu NFR-21 |
| `FR-FWK-07` | Lịch sử tiêu chí | khung đánh giá, truy vết quyết định |
| `FR-OBS-11` | Biên bản đồng thời | buổi hội đồng (SignalR) |
| `FR-USR-06` | Xuất báo cáo phân quyền | kiểm soát phân quyền, BR-02 |
| `FR-TRI-13` | Cho điểm và tổng hợp Council 1.2 | **mốc mới vào phạm vi** |
| `FR-TRI-14` | Chuyển mục fail sang Council 2 | **mốc mới vào phạm vi** |

### 5.2 Thay đổi có ảnh hưởng tới code đã/đang viết

| # | Thay đổi | v1.1 | v2.0 | Ảnh hưởng |
|---|---|---|---|---|
| 1 | **Phạm vi mốc** | 3 mốc (Review 1, Review 2, Hội đồng 1.1) | **5 mốc**, thêm Council 1.2 và Council 2 | Enum loại mốc, state machine, 2 FR mới, 1 khung mới |
| 2 | **Outcome mode** | logic rẽ theo `MilestoneType == EligibilityCommittee` | rẽ theo `OutcomeMode` ∈ {`None`, `Claim ceiling`, `Score matrix`} | `FR-TRI-05`, `FR-TRI-06`, `FR-TRI-13`, `FR-FWK-04`; mọi chỗ kiểm tra loại mốc |
| 3 | **Chuyển `Scheduling → Submission`** | khi áp dụng lần chạy (`FR-SCH-06`) | khi **công bố lịch** (`FR-SCH-10`) | Handler `ApplyScheduleRun` và `PublishSchedule` đổi trách nhiệm |
| 4 | **Cấu hình nghiệp vụ** | ADM | **PM** (`FR-ACD-01`, `FR-ACD-07`, `FR-FWK-01`…`05`) | Authorization attribute của 7 endpoint |
| 5 | **Niêm phong thiếu tài liệu** | không đặc tả | niêm phong `incomplete`, nhóm giữ lượt, nhận định nộp bài fail | `FR-EVD-05`, quy tắc dẫn xuất, `FR-EVD-04` cảnh báo |
| 6 | **Chair ở mốc nào** | chỉ Hội đồng 1.1 | **mọi mốc có Chair** (eligibility, defense, second defense) | `FR-OBS-10` |
| 7 | **Research consent** | không có | đồng ý riêng, tuỳ chọn; lọc `FR-RPT-05` theo consent | `FR-USR-05`, `FR-RPT-05` |
| 8 | **Admin cuối cùng** | không đặc tả | không được thu hồi/vô hiệu hoá, kiểm tra + ghi trong một transaction | `FR-USR-01` |
| 9 | **Audit log** | lọc tự do | **bắt buộc khoảng ≤ 31 ngày** | `FR-USR-03` |
| 10 | **Sổ use case sửa tới khi nào** | tới khi bộ minh chứng 1.1 niêm phong | giữ nguyên, nhưng nêu rõ lý do (B1, B2 đếm use case) | `FR-REG-06` — không đổi hành vi |

### 5.3 Open items

1. **Project instructions của Project TriAssess còn ghi "Committee 1.2 và Committee 2 là out of scope"** và dùng từ "Committee". Phải sửa, nếu không mọi phiên làm việc sau sẽ thiết kế sai phạm vi: `MilestoneType` 5 giá trị, invariant "Ceilings only at 1.1" cần viết lại theo `OutcomeMode`, và `FR-TRI-13`/`FR-TRI-14` phải được coi là trong phạm vi.
2. **Cột "Bảng dữ liệu" ở §1.2 đã bị bỏ.** Phải đồng bộ lại từ `triassess-database-design` / Report 4, vì 6 FR mới cần bảng chưa có trong danh sách v1.1 (báo cáo phân quyền, lịch sử tiêu chí, dòng biên bản, ma trận điểm, bản ghi carry-over).
3. **Các tài liệu phái sinh của v1.1 chưa đồng bộ:** `triassess-functional-requirements-by-actor.md` (actor của ACD, FWK đã đổi; 6 FR mới chưa có), `triassess-committee-1-1.md` và `triassess-review-1-2.md` (số nhận định 11/13/25 phải khớp `FR-FWK-06`; cần một tài liệu khung cho `SE-DEFENSE-1.2`), `triassess-use-cases` (29 UC, UC-D16 và UC-D22 đã retired), `triassess-actors` (4 role tài khoản + 5 secondary actor), `triassess-database-design` và ERD.
4. **11 open issue chờ GVHD quyết** nằm ở Report 3 §5.4 — hai cái chặn `FR-FWK-06` (mức trần A1/A2; score component và ngưỡng đậu của `SE-DEFENSE-1.2`) và một cái chặn `FR-TRI-14` (xử lý khi theo dõi chỉnh sửa bị fail).
5. **Phiên bản file này (2.0) là đề xuất.** Nó đánh dấu việc đổi nguồn sự thật từ `triassess-functional-requirements` v2.4 sang Report 3. Nếu bạn muốn giữ chuỗi phiên bản cũ thì đặt là 2.5 và ghi rõ trong Record of Changes rằng nội dung lấy từ Report 3.

### 5.4 Nơi tra các phần không thuộc file này

| Cần gì | Đọc file nào (bộ SRS đã tách) |
|---|---|
| BR-01…BR-42 | `docs/srs/31-business-rules.md` |
| 28 NFR + external interfaces | `docs/srs/30-nfr.md` |
| 29 use case + mapping UC → FR | `docs/srs/03-use-cases.md`, `docs/srs/37-traceability.md` |
| Nhận định R1-*, R2-*, A/B/C/S/TC | `docs/srs/36-claim-catalogue.md` |
| Chuỗi mốc, outcome mode, 3 khoá | `docs/srs/35-assessment-model.md` |
| Màn hình SCR-* và bảng phân quyền | `docs/srs/04-screens.md` |
| Ràng buộc H1–H9, assumption, open issue | `docs/srs/34-constraints-assumptions.md` |
| Thông báo MSG-* | `docs/srs/33-messages.md` |
