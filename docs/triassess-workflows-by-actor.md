# TriAssess — Workflow theo Actor và theo Hệ thống

| | |
| --- | --- |
| Mã đề tài | FA26SE121 |
| Tài liệu | Bảng dẫn xuất — Workflow theo actor (**không có số phiên bản riêng**) |
| Đồng bộ với | `triassess-functional-requirements-v2.3.md` (v2.3 · 2026-10-04) · `triassess-actors-v2.2.md` (v2.2) · `triassess-use-cases-v2.2.md` (v2.2) · `triassess-business-rules-v2.2.md` (v2.2) · `triassess-review-1-2.md` (v1.1) |
| Phạm vi | **92 FR** · 13 workflow · 11 pha của một kỳ |

> **File này dùng để làm gì?** File FR chia theo **module**, file by-actor chia theo **ai được làm gì**.
> File này chia theo **thứ tự thời gian**: ai làm gì, lúc nào, hệ thống ghi vào đâu, và cái gì chặn lại.
> Dùng để đọc hiểu luồng và để dựng wireframe / API surface.
>
> **Không phải nguồn của tiêu chí chấp nhận.** Mọi tiêu chí chấp nhận vẫn đọc ở file FR gốc; mọi
> mã nhận định vẫn đọc ở `triassess-committee-1-1.md` / `triassess-review-1-2.md`.
>
> **Trạng thái: (c) đề xuất diễn giải của nhóm.** Nội dung được dựng lại từ 5 file nguồn ở trên;
> không thêm bất kỳ FR, BR, bảng, cột hay ngưỡng nào. Những chỗ hai file nguồn nói khác nhau được
> liệt kê ở §14 chứ **không** được tự hoà giải trong các mục luồng.

---

## 1. Cách đọc

### 1.1 Ký hiệu trong các bảng bước

| Cột | Nghĩa |
| --- | --- |
| **Bước** | Hành động của actor, hoặc sự kiện kích hoạt với actor hệ thống |
| **FR** | FR làm chủ bước đó. Mọi chuyển trạng thái đều có đúng một FR làm chủ (`FR` §7) |
| **Ghi vào** | Bảng / cột bị đổi. Tên bảng theo `triassess-database-design.md` như các file nguồn trích dẫn |
| **Chặn bởi** | Điều kiện phải đúng, nếu không request bị từ chối ở backend |

### 1.2 Ba điều phải nhớ trước khi đọc bất kỳ luồng nào

1. **Mỗi bước kiểm hai lớp quyền** (`NFR-05`): role tài khoản **và** phân công (`actors` §1).
   Id là số tuần tự, đoán được, nên lớp phân công là rào chắn **duy nhất** (`FR` §7).
2. **`Supervisor`, `Reviewer`, `Chair`, `Secretary`, `Student Leader` là phân công**, không phải
   role tài khoản (`BR-01`). Chỉ có 4 role tài khoản: `Admin`, `ProgramManager`, `Lecturer`,
   `Student`.
3. **Ba mốc không chạy giống nhau.** Mọi luồng dưới đây mặc định mô tả Hội đồng 1.1
   (`EligibilityCommittee`); chỗ nào Review 1 (`ScopeReview`) và Review 2 (`DesignReview`) khác
   thì được ghi rõ. Khác biệt lớn nhất: **Review 1/2 không có mức trần, không có kết luận, không
   sinh `DecisionStudentOutcomes`** (`BR-27`, `FR-TRI-06`), và **không có phần demo**
   (`triassess-review-1-2.md` §7).

### 1.3 Mười ba workflow

| Mã | Workflow | Actor | Mục |
| --- | --- | --- | --- |
| W-ALL | Vào hệ thống | Mọi người dùng đã đăng nhập | §3 |
| W-ADM | Dựng nền cho một kỳ | Administrator | §4 |
| W-PM | Vận hành một mốc | Program Manager | §5 |
| W-LEC | Giảng viên bất kỳ | Lecturer | §6 |
| W-LDR | Nhóm khai báo và nộp | Student Leader | §7 |
| W-MEM | Thành viên nhóm | Student Member | §7.6 |
| W-SUP | Trụ Internal | Supervisor | §8 |
| W-CNC | Trụ External | Thành viên hội đồng | §9 |
| W-REV / W-SEC / W-CHR | Phần riêng của ba vai | Reviewer · Secretary · Chair | §9.4 |
| W-SYS-JOB | Ba job nền | System Scheduler | §10.1 |
| W-SYS-ANL | Analytics Engine | Analytics Engine | §10.2 |
| W-SYS-AI | AI Assessment Service | AI Assessment Service | §10.3 |
| W-SYS-CALC | Tính toán theo sự kiện | Hệ thống | §10.4 |

---

## 2. Bản đồ thời gian một kỳ

Đây là bộ khung để đọc 13 workflow bên dưới. Mỗi pha là một trạng thái dữ liệu thật, không phải
một giai đoạn trên giấy.

| Pha | Việc | Actor chính | Trạng thái mốc sau pha | FR làm chủ |
| --- | --- | --- | --- | --- |
| **P0** Dựng nền | Kỳ học, phần OGA, khung đánh giá, khuôn slot, tag, công tắc AI, thông báo xử lý dữ liệu | ADM | — | `FR-ACD-01`, `07`; `FR-FWK-01`…`06`; `FR-SCH-01`; `FR-EVD-06`; `FR-AI-05`; `FR-USR-05` |
| **P1** Mở kỳ | Import giảng viên và nhóm; tạo mốc; sinh slot | ADM, PM | `Draft` | `FR-ACD-02`, `03`, `04`, `06`; `FR-SCH-02` |
| **P2** Chốt phạm vi | v1.0 → các phiên bản → **baseline**; sổ use case; demo workflow; bảng đóng góp | LDR, SUP, PM | — | `FR-REG-01`…`08`; `FR-OBS-02`; `FR-ACD-05` |
| **P3** Đăng ký lịch rảnh | Giảng viên đăng ký tự do; nhóm đăng ký **đúng `RequiredTeamSlots`** | LEC, LDR | `SlotRegistration` | `FR-ACD-08`; `FR-SCH-03`, `04` |
| **P4** Xếp lịch | Pha 1 (con người) → áp dụng → **tính `LockAt`**; pha 2 (phòng); công bố | PM | `Scheduling` → `Submission` | `FR-SCH-05`…`10`; `FR-ACD-08` |
| **P5** Nộp minh chứng | Đăng ký repo; tải tài liệu theo tag; Finalize / huỷ Finalize | LDR | `Submission` | `FR-EVD-01`, `04`, `07`, `08` |
| **P6** Niêm phong | Tại `LockAt`: `Sealed` + chụp HEAD SHA + snapshot + hồ sơ minh chứng | SYS | `Submission` | `FR-EVD-05`; `FR-OBS-08`; `FR-ANL-02`; `FR-TRI-01` |
| **P7** Chuẩn bị buổi | GVHD đã ghi xong trụ Internal **trước P6**; hội đồng đọc hồ sơ; ai đó kích hoạt AI | SUP, CNC | `Reviewing` | `FR-OBS-01`, `03`; `FR-OBS-08`; `FR-AI-01` |
| **P8** Buổi hội đồng | Mở → điểm danh → demo → ghi External → **khoá** → hiện Industry → xử lý xung đột → đóng | CNC | `Reviewing` | `FR-OBS-04`…`07`, `10`; `FR-TRI-02`, `03`, `04` |
| **P9** Quyết định | Kết luận gợi ý (chỉ 1.1) → soạn → **mọi người duyệt** → công bố ≤ 48 h | CNC | `Reviewing` | `FR-TRI-05`…`09` |
| **P10** Theo dõi | Nhóm phản hồi mục cần xử lý; phản biện xác nhận; job chốt tại `RevisionDueAt` | LDR, REV, SYS | `Reviewing` | `FR-TRI-10`, `11`, `12` |
| **P11** Đóng mốc | Mọi lượt `Completed`/`Cancelled` **và** mọi quyết định `Published` | PM | `Closed` | `FR-ACD-08` |

**Hai chỗ dễ hiểu sai trong bản đồ này:**

- **Trụ Internal không nằm ở P7 mà trải dài P2 → P6.** GVHD phải ghi xong trước `LockAt`; tại thời
  điểm niêm phong, `ClaimObservations` Internal ghi tay thành **chỉ đọc** (`BR-40`, `FR-OBS-01`).
  Ngoại lệ là OGA: `FR-OBS-03` cho sửa **tới khi buổi 1.1 bắt đầu**, vì `OgaScores` là bảng khác.
- **P6 không phải một mốc thời gian của cả kỳ mà của từng nhóm.** `LockAt` = 00:00 (UTC+7) ngày
  review **của nhóm đó** (`BR-18`), nên các nhóm bị niêm phong rải rác theo lịch của mình.

---

## 3. W-ALL — Vào hệ thống

Áp dụng cho **mọi** actor là người. Không lặp lại ở các workflow sau.

| # | Bước | FR | Ghi vào | Chặn bởi |
| --- | --- | --- | --- | --- |
| 1 | Bấm **Sign in with Google**, OIDC trả về | `FR-AUTH-01` | — | — |
| 2 | Hệ thống tra tài khoản **sau** khi xác thực OIDC, trước khi phát token | `FR-AUTH-01` | `Users` (lần đầu lưu `GoogleSubjectId`) | Email chưa import → *"Tài khoản chưa được cấp quyền"*; `IsActive = 0` → từ chối (`BR-20`). Các lần sau khớp theo `GoogleSubjectId`, **không theo email** |
| 3 | Hệ thống phát access token 15 phút + refresh token 7 ngày, xoay vòng | `FR-AUTH-02` (SYS) | `RefreshTokens` | Dùng lại token đã thu hồi → thu hồi cả chuỗi |
| 4 | **Màn chặn**: đọc và xác nhận thông báo xử lý dữ liệu phiên bản hiện hành | `FR-USR-05` | `PrivacyNoticeAcknowledgements` | `BR-38`: **mọi** request trừ đăng nhập và chính thông báo bị từ chối tới khi xác nhận. Thông báo đổi phiên bản → xác nhận lại |
| 5 | *(Sinh viên)* Khai GitHub username của chính mình | `FR-USR-04` | `Students.GitHubUsername` | Duy nhất trong toàn bộ sinh viên |
| 6 | *(Tuỳ chọn)* Đặt / đổi mật khẩu dự phòng | `FR-AUTH-03` | `Users` | `NFR-06`; đổi mật khẩu thu hồi các phiên khác |
| 7 | *(Tuỳ chọn)* Đăng nhập bằng email + mật khẩu | `FR-AUTH-04` | — | 5 lần sai → khoá 15 phút; thông báo lỗi **không tiết lộ** email có tồn tại hay không |
| 8 | *(Tuỳ chọn)* Quên mật khẩu → link qua email | `FR-AUTH-05` | `PasswordResetTokens` | Hiệu lực 30 phút, dùng một lần, **chỉ khi tài khoản đã có mật khẩu** |
| 9 | Đăng xuất | `FR-AUTH-06` | `RefreshTokens` | Thu hồi refresh token hiện tại |

**Vì sao bước 4 là màn chặn chứ không phải banner.** `BR-38` yêu cầu lưu được **bằng chứng** từng
người đã đọc **phiên bản nào** — đó là cách hệ thống được phép gửi tài liệu và mã nguồn cho nhà
cung cấp LLM mà không phải xin phép lại từng nhóm.

---

## 4. W-ADM — Dựng nền cho một kỳ (P0)

Admin làm gần như toàn bộ phần **cấu hình**. Đây là nơi `NFR-21` thành hiện thực: đổi ngưỡng, mức
trần, thành phần hội đồng, trọng số OGA là **sửa dữ liệu**, không deploy lại.

### 4.1 Thứ tự bắt buộc

| # | Bước | FR | Ghi vào | Chặn bởi |
| --- | --- | --- | --- | --- |
| 1 | Tài khoản Admin đầu tiên đã được **seed lúc deploy** | `FR-USR-01` | `Users`, `UserRoles` | `BR-20` |
| 2 | Soạn thông báo xử lý dữ liệu: lưu gì, để làm gì, bao lâu, **gửi cho nhà cung cấp LLM nào**, liên hệ ai | `FR-USR-05` | `SystemSettings` | — |
| 3 | Tạo kỳ học kèm `BaselineDeadline` | `FR-ACD-01` | `Terms` | `EndDate > StartDate` |
| 4 | Cấu hình các phần OGA của kỳ theo syllabus hành dụng: tên, trọng số, điểm sàn | `FR-ACD-07` | `OgaComponents` | **Tổng trọng số = 100**; **khoá lại** khi kỳ đã có điểm OGA đầu tiên. Trọng số Report 1–7 theo `BR-36` |
| 5 | Import danh sách giảng viên | `FR-ACD-06` | `Lecturers`, `Users`, `ImportBatches` | Idempotent, khớp theo **khoá nghiệp vụ** không theo `Id`; giảng viên thiếu thì báo, **không tự vô hiệu hoá** |
| 6 | Cấp role `ProgramManager` cho một giảng viên đã import | `FR-USR-01` | `UserRoles` | Không có thao tác "Create user" (`BR-06`) |
| 7 | Khai khuôn slot trong ngày | `FR-SCH-01` | `DailySlotTemplates` | 5 slot/ngày theo `BR-10`; slot **đã sinh** không bị ảnh hưởng khi sửa khuôn |
| 8 | Quản lý tag tài liệu | `FR-EVD-06` | `ArtifactTypes` | **Chỉ vô hiệu hoá**, không xoá |
| 9 | Bật / tắt AI cho kỳ | `FR-AI-05` | `SystemSettings` | Mặc định bật. Tắt → quan sát Industry AI là `Unavailable`, **không phải lỗi** (`BR-34`) |

### 4.2 Khung đánh giá — nhánh riêng, chạy song song

| # | Bước | FR | Ghi vào | Chặn bởi |
| --- | --- | --- | --- | --- |
| 1 | Hệ thống seed sẵn 3 khung: Review 1, Review 2, Hội đồng 1.1 | `FR-FWK-06` (SYS) | `AssessmentFrameworks` và bảng con | Seeder idempotent tra theo **khoá nghiệp vụ** (`FR` §7) |
| 2 | Tạo khung nháp cho một `MilestoneType`, định nghĩa nhận định: nhóm, kiểu giá trị, phạm vi, toán tử, ngưỡng, dung sai, cờ trọng yếu, **mức trần**, hướng dẫn | `FR-FWK-01` | `ClaimDefinitions` | Mã nhận định duy nhất trong khung |
| 3 | Khai nguồn cho từng nhận định: Internal / External / Industry, bắt buộc hay không, ghi tay hay dẫn xuất, `CheckKey`, ngưỡng quy đổi mức | `FR-FWK-02` | `ClaimSources` | **Nhận định `Individual` không được có nguồn Industry AI** (`BR-22`); `CheckKey` phải tồn tại trong danh mục quy tắc / metric / kiểm tra AI |
| 4 | Neo nhận định vào tiêu chuẩn hoặc văn bản chính thức | `FR-FWK-03` | `ClaimStandardRefs` | Hiện trên màn hình ghi nhận |
| 5 | Publish | `FR-FWK-04` | `AssessmentFrameworks.Status` | Mọi nhận định có ≥ 1 nguồn; Number/YesNo phải có toán tử và ngưỡng; **mức trần chỉ có ở khung `EligibilityCommittee`**. Published là **chỉ đọc** (`BR-21`) |
| 6 | Kỳ sau đổi quy định → tạo phiên bản mới | `FR-FWK-05` | `AssessmentFrameworks` | Sao chép sâu, version + 1, về `Draft` |

### 4.3 Việc thường xuyên

| Bước | FR | Ghi chú |
| --- | --- | --- |
| Sửa / vô hiệu hoá người dùng, gán role | `FR-USR-01` | **Không xoá cứng**; một người giữ nhiều role |
| Quản lý cấu hình hệ thống | `FR-USR-02` | **Không lưu secret** dưới dạng setting |
| Tra cứu audit log | `FR-USR-03` | Lọc theo người dùng, entity, ngày; hiện giá trị cũ và mới |

---

## 5. W-PM — Vận hành một mốc (P1 → P4, P11)

PM là actor có nhiều FR nhất. Luồng của PM chính là vòng đời của `AssessmentRounds`.

### 5.1 Mở kỳ (P1)

| # | Bước | FR | Ghi vào | Chặn bởi |
| --- | --- | --- | --- | --- |
| 1 | Import danh sách nhóm: nhóm, sinh viên, leader, GVHD | `FR-ACD-02` | `Teams`, `TeamMembers`, `TeamSupervisors`, `Students`, `ImportBatches` | **Idempotent**, khớp theo email / mã sinh viên / mã đề tài; **báo lỗi theo dòng, dòng hợp lệ vẫn import**; dùng lại giảng viên đã import |
| 2 | Sửa nhóm thủ công nếu import thiếu | `FR-ACD-03` | `Teams`, `TeamMembers`, `TeamSupervisors` | Đúng 1 leader; **tối đa 2 GVHD** (`BR-13`) |
| 3 | Import giảng viên *(dùng chung với ADM)* | `FR-ACD-06` | `Lecturers` | như §4.1 bước 5 |
| 4 | Tạo mốc: loại, khung đánh giá, vai trò hội đồng, các hạn, chính sách phản biện, quy tắc slot | `FR-ACD-04` | `AssessmentRounds`, `RoundCouncilRoles` | Khung phải `Published` **và cùng `MilestoneType`**; sửa được khi mốc còn `Draft` hoặc `SlotRegistration` |
| 5 | Sinh slot cho các ngày review đã chọn | `FR-SCH-02` | `TimeSlots` | 5 slot/ngày, không trùng |

**Thành phần hội đồng khai ở bước 4** (`actors` §3.1, là **cấu hình** chứ không phải hằng số):
Review 1 → 2 × `Reviewer`, `ReviewerPolicy = Free` · Review 2 → 2 × `Reviewer`,
`KeepAtLeastOne` · Hội đồng 1.1 → `Chair` + `Reviewer` + `Secretary`, `AllNew`.

### 5.2 Vòng đời mốc — `FR-ACD-08`

**Không nhảy cóc.** Mỗi mũi tên có điều kiện riêng; mốc `Closed` là **chỉ đọc**; mọi lần chuyển
ghi `AuditLogs`.

| Chuyển | Ai | Điều kiện |
| --- | --- | --- |
| `Draft` → `SlotRegistration` | PM | `FrameworkId` trỏ khung đã `Published` cùng `MilestoneType` · đã cấu hình `RoundCouncilRoles` · đã sinh `TimeSlots` · đã đặt `SlotRegistrationDeadline` |
| `SlotRegistration` → `Scheduling` | PM | PM đóng đợt đăng ký. Hệ thống **liệt kê** nhóm chưa đủ `RequiredTeamSlots` và giảng viên chưa đăng ký slot nào **trước khi** cho chuyển |
| `Scheduling` → `Submission` | **Tự động** | Một lần chạy xếp lịch được áp dụng (`FR-SCH-06`) |
| `Submission` → `Reviewing` | Tự động hoặc PM | `TimeSlot` sớm nhất của mốc bắt đầu, hoặc PM chuyển sớm |
| `Reviewing` → `Closed` | PM | **Chỉ khi** mọi `ReviewSessions` ở `Completed` / `Cancelled` **và** mọi `MilestoneDecisions` của mốc ở `Published`. Không thoả → liệt kê các mục còn thiếu |
| `SlotRegistration` → `Draft` | PM | Quay lui **duy nhất** được phép, và chỉ khi chưa có `TeamAvailabilities` hay `LecturerAvailabilities` nào |

### 5.3 Xếp lịch (P4)

| # | Bước | FR | Ghi vào | Chặn bởi |
| --- | --- | --- | --- | --- |
| 1 | Đặt tham số, chạy **pha 1** (con người) | `FR-SCH-05` | `ScheduleRuns` | Ràng buộc cứng `H1`…`H9` (`FR` §3.6.1). Vô nghiệm phải **giải thích được**, không chỉ trả "no solution" |
| 2 | So sánh các lần chạy, **áp dụng một lần** | `FR-SCH-06` | `Councils`, `CouncilMembers`, `CouncilSlots`, `ReviewSessions`, `Submissions.LockAt` | Mỗi pha chỉ một lần chạy được áp dụng. Áp dụng **phải tính `LockAt`** — quên bước này thì job niêm phong không có gì để làm |
| 3 | Vô nghiệm hoặc cần sửa → lập hội đồng / xếp nhóm thủ công | `FR-SCH-07` | như trên | **Dùng chung bộ kiểm tra** với `FR-SCH-05`, `12`, `13`. Chuyển nhóm → **tính lại `LockAt`** |
| 4 | Quản lý phòng | `FR-SCH-08` | `Rooms` | Vô hiệu hoá, không xoá. `BR-16` cho phép thêm phòng **sau khi đã xếp lịch** |
| 5 | Chạy **pha 2** gán phòng, hoặc gán tay | `FR-SCH-09` | `CouncilSlots.RoomId` | Một hội đồng một phòng mỗi slot; báo số lần đổi phòng |
| 6 | Công bố lịch | `FR-SCH-10` | `Notifications` | Thông báo cho **mọi** thành viên hội đồng và **mọi** thành viên nhóm |

**Vì sao tách hai pha:** phòng thường được cấp sau khi đã chốt con người (`BR-16`). Gộp một pha
thì mỗi lần nhà trường đổi phòng là phải chạy lại cả bài toán con người.

### 5.4 Sự cố vận hành sau khi đã áp dụng lịch

| Tình huống | FR | Luật |
| --- | --- | --- |
| Huỷ một lượt | `FR-SCH-12` | `Status = Cancelled`, **bắt buộc `CancellationReason`**. Lượt `Completed` không huỷ được. Không huỷ được khi `MilestoneDecisions` của nhóm ở mốc đó đã `Approved` / `Published` |
| Xếp lại một lượt | `FR-SCH-12` | Gán sang `CouncilSlot` khác, **dùng chung bộ kiểm tra ràng buộc**, **tính lại `LockAt`**. **Bộ minh chứng đã `Sealed` giữ nguyên** dù `LockAt` mới muộn hơn (`BR-19`); hệ thống cảnh báo PM rằng nhóm vẫn bị chấm trên bản đã niêm phong |
| Thay một thành viên hội đồng | `FR-SCH-13` | **Chỉ khi mọi `ReviewSessions` của hội đồng đó còn `Scheduled`**. Kiểm `BR-02` cho mọi vai, `BR-12` theo `ReviewerPolicy` cho vai `Reviewer`, số lượng theo `RoundCouncilRoles`, và `H3`. Bắt buộc có lý do |

Cả ba đều **thông báo** cho nhóm và thành viên hội đồng liên quan (`FR-RPT-04`) và ghi `AuditLogs`.

### 5.5 Theo dõi và đóng mốc

| Bước | FR | Ghi chú |
| --- | --- | --- |
| Dashboard tiến độ theo mốc | `FR-RPT-01` | Slot, bộ minh chứng, quan sát, xung đột, quyết định, kết luận |
| Xem ma trận triangulation | `FR-TRI-03` | PM **không** bị `BR-31` chặn — PM không ngồi hội đồng |
| Xem dashboard Analytics | `FR-ANL-03` | như trên |
| Xuất tổng hợp mốc (Excel) | `FR-RPT-02` | Kết luận và mục cần xử lý |
| Xuất bộ dữ liệu nghiên cứu ẩn danh | `FR-RPT-05` | Theo từng nhận định: giá trị các nguồn, trạng thái đồng thuận, **External ban đầu so với cuối**, xác nhận của AI. **Đây là đóng góp nghiên cứu, không phải "nice to have"** |
| Đóng mốc | `FR-ACD-08` | §5.2 |
| Tải phiếu đăng ký v1.0 *(dùng chung với SUP)* | `FR-REG-01` | §8.1 |

---

## 6. W-LEC — Giảng viên bất kỳ

Hai FR, áp dụng cho **mọi** giảng viên kể cả khi đang không là GVHD hay thành viên hội đồng.

| # | Bước | FR | Ghi vào | Chặn bởi |
| --- | --- | --- | --- | --- |
| 1 | Đăng ký lịch rảnh | `FR-SCH-03` | `LecturerAvailabilities` | **Không giới hạn số slot** (`BR-03`); tới hạn chung của mốc |
| 2 | Xem lịch của mình kèm vai trò, giờ, phòng, hội đồng | `FR-SCH-11` | — | — |

**Vì sao không giới hạn:** càng nhiều lựa chọn thì bài toán pha 1 càng dễ có nghiệm (`BR-03`).

---

## 7. W-LDR — Nhóm khai báo và nộp (P2, P3, P5, P10)

`BR-05`: **chỉ leader** làm mọi thao tác ghi của nhóm. Thành viên khác chỉ xem. Nguyên tắc "một
người chỉnh sửa" để không có nhiều bản song song.

### 7.1 Phạm vi đề tài (P2)

| # | Bước | FR | Ghi vào | Chặn bởi |
| --- | --- | --- | --- | --- |
| 1 | *(PM hoặc GVHD tải v1.0 trước — xem §8.1)* | `FR-REG-01` | `RegistrationFormVersions` | v1.0 tạo thẳng ở `Approved`, **không bao giờ sửa được** (`BR-25`) |
| 2 | Tạo phiên bản mới từ bản gần nhất, sửa tính năng, viết Record of Changes | `FR-REG-02` | `RegistrationFormVersions`, `RegistrationFormChanges`, `RegisteredFeatures` | Tính năng **chép từ phiên bản trước**. Mỗi dòng là Added/Modified/Deleted và **gắn với một mục cần xử lý của Review 1** hoặc ghi căn cứ khác. **Bị chặn khi đã có baseline** |
| 3 | Gửi cho GVHD | `FR-REG-03` | `RegistrationFormVersions.Status = Submitted` | **Bắt buộc có file đính kèm**; lưu SHA-256 |
| 4 | *(GVHD duyệt và chốt baseline — §8.1)* | `FR-REG-04`, `05` | `Status = Approved` → `Baseline` | Chỉ trước `Terms.BaselineDeadline`; mỗi nhóm **một** baseline |
| 5 | Sửa mô tả đề tài | `FR-ACD-05` *(Could)* | `Teams` | — |

**Ý nghĩa của baseline:** Hội đồng 1.1 cần **một bản phạm vi gốc cố định** để đối chiếu. Không có
nó, nhóm có thể âm thầm thu hẹp phạm vi rồi tuyên bố "hoàn thành 100%". Sau baseline, sai lệch
giải trình **qua phản hồi mục cần xử lý, không qua phiên bản mới** (`BR-25`).

### 7.2 Sổ use case, workflow, đóng góp (P2)

| # | Bước | FR | Ghi vào | Chặn bởi |
| --- | --- | --- | --- | --- |
| 1 | Quản lý sổ use case: mã, tên, tính năng, có đăng ký ở Report 3, số transaction, trạng thái | `FR-REG-06` | `UseCases` | Tính năng phải thuộc **baseline** khi baseline đã có. Use case bị bỏ hoặc đổi phải có ghi chú. Sửa được **tới khi bộ minh chứng của 1.1 bị niêm phong**. Bỏ = `Dropped`, **không xoá** |
| 2 | Đăng ký demo workflow kèm use case bao phủ, actor, tiền điều kiện, kết quả mong đợi, người demo, thời lượng | `FR-REG-08` | `DemoWorkflows`, `DemoWorkflowUseCases` | **4–7 workflow**, ít nhất một có nhánh ngoại lệ, mọi main actor xuất hiện (cảnh báo nếu thiếu) — `BR-26` |
| 3 | Khai bảng đóng góp cho mốc: vai trò, công việc, **đường dẫn code phụ trách**, giờ công, tỉ lệ | `FR-OBS-02` | `ContributionDeclarations` | **Tổng tỉ lệ = 100**. `OwnedPaths` là mẫu glob, dùng cho nhận định **A1** |
| 4 | Xem ma trận truy vết của nhóm | `FR-REG-10` | — | Tính năng baseline → use case → workflow → kết quả demo, **và các tính năng baseline chưa có use case hoàn thành** |

Danh sách workflow bị **chốt tự động** khi quyết định Review 2 được công bố (`FR-REG-09`, SYS); sau
đó chỉ đổi khi có ghi chú của GVHD hoặc phản biện.

### 7.3 Đăng ký lịch (P3)

| # | Bước | FR | Ghi vào | Chặn bởi |
| --- | --- | --- | --- | --- |
| 1 | Chọn slot rảnh của nhóm | `FR-SCH-04` | `TeamAvailabilities` | **Đúng `RequiredTeamSlots`** (`BR-04`: 10); **lưu cả bộ trong một transaction** — số lượng sai thì **không lưu gì cả** |
| 2 | Xem lịch review của nhóm | `FR-SCH-11` | — | — |

### 7.4 Minh chứng (P5) — luồng nguy hiểm nhất hệ thống

| # | Bước | FR | Ghi vào | Chặn bởi |
| --- | --- | --- | --- | --- |
| 1 | Đăng ký repository GitHub của nhóm | `FR-EVD-07` | `TeamRepositories` | Kiểm được quyền truy cập qua GitHub App; mỗi nhóm **một** repository đang hoạt động |
| 2 | Tải tài liệu lên kèm **một tag** | `FR-EVD-01` | `SubmissionArtifacts` | Chỉ khi `Draft` và **trước `LockAt`**. Số phiên bản = max + 1 theo tag, tính **bên trong** transaction có `UPDLOCK` trên dòng `Submissions` (`BR-17`). Lưu SHA-256, kích thước, loại |
| 3 | Xem và tải xuống | `FR-EVD-02`, `03` | — | Không lọc → mới nhất trước; theo tag → phiên bản cao nhất trước. Tên file do hệ thống sinh: `{ProjectCode}_{Milestone}_{Tag}_v{N}.{ext}` |
| 4 | **Finalize** | `FR-EVD-04` | `Submissions.Status = Finalized`, `FinalizedAt` | Đang `Draft` và trước `LockAt`. **Chỉ khoá tài liệu**; commit được lấy lúc niêm phong (`BR-18`) |
| 5 | Huỷ Finalize nếu cần sửa gấp | `FR-EVD-08` | `Status = Draft`, xoá `FinalizedAt` | Đang `Finalized` và trước `LockAt`; có audit |
| 6 | *(Không làm gì)* | `FR-EVD-05` (SYS) | `Status = Sealed`, `IsAutoFinalized` | Job tự chốt phiên bản mới nhất tại `LockAt` |

**Ví dụ chuẩn (`UC-04`):** lượt review 07:00 ngày 30/09 → `LockAt` 00:00 ngày 30/09. Finalize
20:00 ngày 29/09, huỷ Finalize, sửa, Finalize lại 22:30 — hợp lệ. Niêm phong 00:00. Code được chấm
là bản tại 00:00, **cũng chính là bản demo sáng hôm sau**.

### 7.5 Sau khi có quyết định (P10)

| # | Bước | FR | Ghi vào | Chặn bởi |
| --- | --- | --- | --- | --- |
| 1 | Xem quyết định đã công bố, mục cần xử lý, kết quả nhận định | `FR-RPT-03` | — | **Không thấy gì trước khi `Published`** (`BR-23`). Mỗi sinh viên thấy kết luận **của nhóm và của chính mình** |
| 2 | Phản hồi từng mục cần xử lý kèm minh chứng | `FR-TRI-11` | `ActionItems.Status = Submitted` | Trước `DueAt` |
| 3 | Phản hồi bị từ chối → làm lại | `FR-TRI-12` *(người xác nhận)* | `Status = Rejected` → `Submitted` | Trước hạn |
| 4 | Xem dashboard Analytics của nhóm mình | `FR-ANL-03` | — | **Chỉ nhóm mình**, không xem nhóm khác |

### 7.6 W-MEM — Thành viên nhóm

**Chỉ xem**, trừ GitHub username của chính mình.

| FR | Việc | Giới hạn |
| --- | --- | --- |
| `FR-USR-04` | Khai GitHub username | Của chính mình |
| `FR-REG-10` | Ma trận truy vết | Nhóm mình |
| `FR-SCH-11` | Lịch review | Nhóm mình |
| `FR-EVD-02`, `03` | Xem và tải tài liệu | Nhóm mình |
| `FR-ANL-03` | Dashboard Analytics | Nhóm mình |
| `FR-RPT-03` | Quyết định đã công bố | Sau `Published`; chỉ kết luận của nhóm và **của chính mình** |

---

## 8. W-SUP — Trụ Internal (P2 → P6, và P10 ở Review 1/2)

GVHD là **toàn bộ trụ Internal** (`BR-07`). Luồng của GVHD trải dài cả kỳ và **đóng lại tại thời
điểm niêm phong**, không phải tại buổi hội đồng.

### 8.1 Phạm vi đề tài (P2)

| # | Bước | FR | Ghi vào | Chặn bởi |
| --- | --- | --- | --- | --- |
| 1 | Tải phiếu đăng ký v1.0 kèm danh sách tính năng *(dùng chung với PM)* | `FR-REG-01` | `RegistrationFormVersions`, `RegisteredFeatures` | Tạo thẳng ở `Approved`, **bất biến** (`BR-25`) |
| 2 | Duyệt hoặc trả lại phiên bản đã gửi | `FR-REG-04` | `Status = Approved` / `Draft` | **Trả lại bắt buộc có nhận xét** |
| 3 | Đánh dấu một phiên bản đã duyệt là **baseline** | `FR-REG-05` | `Status = Baseline` | Chỉ trước `Terms.BaselineDeadline`; mỗi nhóm một baseline; thông báo cho nhóm |
| 4 | Xác nhận trạng thái use case của nhóm | `FR-REG-07` | `UseCases.ConfirmedAt` | Xác nhận từng cái hoặc hàng loạt. **Nhóm đổi trạng thái sau đó thì xác nhận bị xoá** |
| 5 | Ghi chú cho phép đổi demo workflow sau khi đã chốt | `FR-REG-09` | `DemoWorkflows` + `AuditLogs` | Chỉ sau khi `FrozenAt` đã được SYS đặt |

### 8.2 Ghi trụ Internal (P2 → P6)

| # | Bước | FR | Ghi vào | Chặn bởi |
| --- | --- | --- | --- | --- |
| 1 | Ghi đánh giá Internal cho các nhận định Internal ghi tay của mốc | `FR-OBS-01` | `ClaimObservations` (`Source = Internal`) | **Trước `LockAt`**; **chỉ đọc sau khi niêm phong** (`BR-40`). Mức kèm ghi chú |
| 2 | Xác nhận bảng đóng góp của nhóm | `FR-OBS-01` | `ContributionDeclarations.ConfirmedAt` | như trên |
| 3 | Nhập **tỉ lệ dự họp** của từng sinh viên | `FR-OBS-01` | `ClaimObservations` — nhận định **S2** | `BR-37`: ≥ 80% số buổi họp mới đủ điều kiện bảo vệ |
| 4 | Nhập điểm OGA Report 1–7 cho từng sinh viên | `FR-OBS-03` | `OgaScores` | Thang 0–10; **sửa được tới khi buổi 1.1 bắt đầu**. Hiện OGA hiện tại (`BR-36`) và **cảnh báo phần dưới điểm sàn** |

**OGA hiện tại tính thế nào** (`BR-36`): Σ(trọng số × điểm) / Σ(trọng số) **trên các phần đã chấm**.
Trọng số Report 1–7 = 4, 8, 16, 18, 18, 4, 32. Lỗi hay gặp là tính trung bình cộng, hoặc chia cho
100 thay vì chia cho tổng trọng số các phần **có điểm**.

### 8.3 Theo dõi suốt kỳ — **có chủ ý**

| Bước | FR | Vì sao GVHD không bị `BR-31` chặn |
| --- | --- | --- |
| Xem tài liệu **kể cả bản nháp** | `FR-EVD-02`, `03` | `BR-24`: GVHD cần theo dõi tiến độ; hội đồng chấm bản chính thức |
| Xem ma trận truy vết | `FR-REG-10` | — |
| Xem dashboard Analytics **suốt kỳ** | `FR-ANL-03` | Mục đích **formative**. Trụ Internal của GVHD đã bị khoá tại thời điểm niêm phong (`BR-40`), nên không còn chỗ để bị "neo" |
| Xem ma trận triangulation | `FR-TRI-03` | như trên |
| Kích hoạt một lần chạy AI | `FR-AI-01` | Đọc kết quả **ngay**, không chờ `JudgmentLockedAt` |
| Xác nhận / bác bỏ phát hiện của AI | `FR-AI-04` | Dùng để đo độ chính xác AI (`NFR-22`) |

**`BR-40` và `BR-31` là hai khoá ngược chiều, cùng một mục đích**: không ai được chỉnh trụ của mình
sau khi đã nhìn thấy trụ khác. GVHD bị khoá tại **niêm phong**; hội đồng bị khoá tại
**`JudgmentLockedAt`**.

### 8.4 Theo dõi mục cần xử lý

| Bước | FR | Giới hạn |
| --- | --- | --- |
| Xác nhận hoặc từ chối phản hồi của nhóm | `FR-TRI-12` | **Chỉ ở Review 1 / Review 2.** Ở Hội đồng 1.1 việc này thuộc **Phản biện** (`BR-30`). Từ chối phải có ghi chú |

---

## 9. W-CNC — Trụ External (P7 → P10)

Áp dụng cho **bất kỳ** thành viên hội đồng của nhóm đang chấm. `BR-31` chi phối toàn bộ workflow
này: **ghi nhận trước — xem minh chứng sau**.

### 9.1 Trước buổi (P7)

| # | Bước | FR | Thấy gì | Chặn bởi |
| --- | --- | --- | --- | --- |
| 1 | Đọc tài liệu đã niêm phong, lọc theo tag, tải xuống | `FR-EVD-02`, `03` | **Chỉ bộ đã `Sealed`** | `BR-24` |
| 2 | Đọc hồ sơ minh chứng hệ thống sinh | `FR-OBS-08` | Ma trận truy vết, tỉ lệ use case, tỉ lệ đóng góp so với tỉ lệ commit, timeline commit, quan sát dẫn xuất | **Phần Industry bị che tới khi khoá** (`BR-31`) |
| 3 | Xem ma trận truy vết | `FR-REG-10` | — | — |
| 4 | Kích hoạt một lần chạy AI | `FR-AI-01` | **Chỉ trạng thái run**: `Queued`, `Running`, `Succeeded`, `Failed` | Không đọc được `AiClaimResults` / `AiFindings` khi `JudgmentLockedAt` còn null → **403** (`BR-31`) |
| 5 | *(Phản biện)* **Tự cài đặt phần mềm của nhóm** | — | — | Là yêu cầu của hướng dẫn 1.1 §1.3, không phải chức năng hệ thống |

**Ba endpoint phải trả 403 ở pha này** (`BR-31` mở rộng, checklist *(app)* #30): `AiClaimResults`,
`AiFindings`, và dashboard Analytics của nhóm đang chấm (`FR-ANL-03`). Trả **danh sách rỗng là sai**
— rỗng sẽ bị hiểu nhầm là AI không tìm thấy gì.

### 9.2 Trong buổi (P8) — thứ tự bất biến

Chi tiết ở §11. Tóm tắt FR: `FR-OBS-10` (mở / khoá / đóng) · `FR-OBS-07` (điểm danh) ·
`FR-OBS-05`, `06` (demo, lỗi) · `FR-OBS-04` (External) · `FR-TRI-03` (ma trận) · `FR-TRI-04`
(xung đột) · `FR-TRI-02` (TRI-2, chạy ngầm).

### 9.3 Sau buổi (P9)

| # | Bước | FR | Ghi vào | Chặn bởi |
| --- | --- | --- | --- | --- |
| 1 | Hệ thống hiện **kết luận gợi ý** và **các nhận định gây ra nó** | `FR-TRI-05` (SYS) | — | **Chỉ chạy ở mốc `EligibilityCommittee`** (`BR-27`) |
| 2 | Soạn quyết định: biên bản, kết luận nhóm, kết luận **từng sinh viên**, hạn chỉnh sửa, mục cần xử lý | `FR-TRI-06` | `MilestoneDecisions`, `DecisionStudentOutcomes` | **Không được chọn tốt hơn gợi ý** (`BR-28`); xấu hơn phải có ghi chú. Kết luận của sinh viên **không bao giờ tốt hơn của nhóm** (`BR-35`). `PassWithRevisions` bắt buộc có hạn và ≥ 1 mục Mandatory |
| 3 | Tạo mục cần xử lý Mandatory / Recommended, gắn được với nhận định | `FR-TRI-07` | `ActionItems` | Tạo / xoá chỉ khi quyết định còn `Draft` |
| 4 | Gửi duyệt | `FR-TRI-06` | `Status = PendingApproval`, `BasisSnapshot` | `BR-32`: ở 1.1 **không nhận định bắt buộc nào được `Pending` hay `Conflict`** |
| 5 | **Mọi** thành viên duyệt | `FR-TRI-08` | `DecisionApprovals` → `Status = Approved` | `BR-09`. Từ chối phải có nhận xét và **xoá sạch chữ ký**; sửa bất cứ gì khi đang `PendingApproval` cũng **xoá sạch chữ ký, về `Draft`** |
| 6 | Công bố | `FR-TRI-09` | `Status = Published`, `GeneratedReports`, `Notifications` | Cảnh báo PM khi quá `DecisionPublishHours` (`BR-29`: 48 giờ) |
| 7 | *(Chỉ phản biện, ở 1.1)* Xác nhận / từ chối phản hồi mục cần xử lý | `FR-TRI-12` | `ActionItems.Status` | Từ chối phải có ghi chú (`BR-30`) |

**Ở Review 1 / Review 2** (`BR-27`, `FR-TRI-06`): bước 1 **không chạy**; bản ghi `MilestoneDecisions`
vẫn được tạo để lưu biên bản và mục cần xử lý, nhưng `SuggestedOutcome`, `Outcome`, `OutcomeNote`,
`RevisionDueAt` để **trống** và **không sinh dòng `DecisionStudentOutcomes`**; `BR-28` **không áp
dụng**. Handler phải đọc `AssessmentRounds.MilestoneType` trước — gọi thẳng bộ tính kết luận cho
Review 1 là nổ.

### 9.4 Phần riêng của ba vai

| Vai | FR riêng | Nội dung |
| --- | --- | --- |
| **Reviewer** | `FR-OBS-05`, `06` | Ghi kết quả demo theo workflow và theo use case, **kiểm transaction của 3 use case chọn ngẫu nhiên**; ghi lỗi phát hiện khi demo |
| | `FR-TRI-12` | Xác nhận / từ chối phản hồi mục cần xử lý — ở **cả** 1.1 và Review 1/2 |
| | `FR-REG-09` | Ghi chú cho phép đổi demo workflow sau khi đã chốt |
| **Secretary** | `FR-OBS-07` | **Điểm danh** → nuôi nhận định **C5** |
| | `FR-OBS-05`, `06` | Dùng chung với Reviewer; thư ký là người **chụp màn hình lỗi** |
| **Chair** | `FR-OBS-10` | Ở Hội đồng 1.1, **chỉ Chủ tịch** được mở lượt, khoá đánh giá và đóng lượt |

**Ở Review 1 / Review 2 không có Chủ tịch** — hai thành viên đều là vai `Reviewer`, nên **bất kỳ ai
trong hai người** cũng mở / khoá / đóng được, và hệ thống ghi tên người thực hiện (`FR-OBS-10`,
`actors` §3.3). Đây là lý do primary actor của `UC-D24` là **Council Member**, không phải `Chair`.

---

## 10. W-SYS — Hệ thống

Ba actor hệ thống (`actors` §4.1) cộng với các bước tính toán bên trong use case khác.

### 10.1 W-SYS-JOB — Ba job nền (System Scheduler)

Mọi job **idempotent** và tự bù sau khởi động lại (`NFR-09`). Chu kỳ và giờ chạy là **cấu hình**,
không phải hằng số trong code.

| Job | FR | Chu kỳ | Làm gì |
| --- | --- | --- | --- |
| **Niêm phong** | `FR-EVD-05` | Mỗi 5 phút | Tại `LockAt`, niêm phong bộ minh chứng của **mọi** nhóm đã có lịch. Còn `Draft` hoặc chưa nộp gì → `Sealed` với `IsAutoFinalized`. **Lấy HEAD SHA của nhánh mặc định**. Kích hoạt snapshot Analytics và sinh hồ sơ minh chứng. **Lỗi GitHub không chặn niêm phong** — `CommitSha` để null, ghi lỗi, thử lại sau. **Bỏ qua các lượt ở `Cancelled`** |
| **Đồng bộ repository** | `FR-ANL-01` | Mỗi 6 giờ và theo yêu cầu | Đồng bộ commit và pull request, **tăng dần**, biết rate limit |
| **Theo dõi chỉnh sửa** | `FR-TRI-10` | Tại `RevisionDueAt` | Mọi mục Mandatory đã `Verified` → `Completed`; ngược lại → `Failed` và **`EffectiveOutcome = Redo` cho nhóm và từng sinh viên** (`BR-30`); thông báo cho nhóm và hội đồng |

**Tranh chấp đồng thời.** Ba đường đi đụng cùng dòng `Submissions`: leader upload (`FR-EVD-01`),
leader huỷ Finalize (`FR-EVD-08`), job niêm phong (`FR-EVD-05`). **Cả ba phải lấy `UPDLOCK`**.
Server restart lúc 23:59 **không được** làm một nhóm thoát niêm phong.

### 10.2 W-SYS-ANL — Analytics Engine

**Tính toán xác định, không dùng AI** — cùng đầu vào luôn ra cùng kết quả. Đó là lý do nó đứng được
như bằng chứng trước hội đồng.

| # | Bước | FR | Ghi vào |
| --- | --- | --- | --- |
| 1 | Đồng bộ commit và PR | `FR-ANL-01` | `RepoCommits`, `RepoPullRequests` |
| 2 | Chụp snapshot lúc niêm phong: GitHub, SonarQube, coverage; **ghi lại phiên bản công cụ** | `FR-ANL-02` | `AnalyticsSnapshots`, `MetricValues` |
| 3 | Dựng dashboard: phân bố commit theo tuần của từng sinh viên, tỉ lệ đóng góp thực so với khai, tỉ lệ PR có review, xu hướng chất lượng và coverage | `FR-ANL-03` | — |
| 4 | Gửi cảnh báo sớm trước mỗi mốc | `FR-ANL-04` *(Should)* | `Notifications` |

Quy tắc cảnh báo (`FR-ANL-04`): commit dồn vào một người · commit dồn vào các tuần cuối · dưới 20
use case có 3–7 transaction · chênh lệch giữa tỉ lệ khai và tỉ lệ commit.
Dashboard **loại trừ commit merge**, và bị từ chối với thành viên hội đồng của nhóm chưa khoá
đánh giá (`BR-31`).

### 10.3 W-SYS-AI — AI Assessment Service

| # | Bước | FR | Chặn bởi |
| --- | --- | --- | --- |
| 1 | Nhận yêu cầu chạy từ GVHD hoặc thành viên hội đồng | `FR-AI-01` | Chỉ khi **AI đang bật cho kỳ**; chỉ trên bộ **đã `Sealed`** (`BR-14`). **Dùng lại** run đã `Succeeded` cùng submission, model và phiên bản prompt, trừ khi buộc chạy lại |
| 2 | Thu thập tài liệu bản Final và code **tại SHA đã niêm phong**; **loại bỏ email và mã số sinh viên** khỏi prompt | `FR-AI-05` | `NFR-26` |
| 3 | Chạy các kiểm tra đã map trong khung, lưu một kết quả mỗi nhận định kèm **giá trị, độ tự tin, lý do và ≥ 1 vị trí minh chứng** | `FR-AI-02` | **Output phải khớp JSON schema; sai → run `Failed`**, không bao giờ "sửa cho hợp lệ". `BR-22`: **không chạy trên nhận định `Scope = Individual`** |
| 4 | Báo phát hiện: mâu thuẫn tài liệu–code, rủi ro, khuyến nghị — gắn với nhận định | `FR-AI-03` | Có loại, mức độ, minh chứng |
| 5 | Người dùng xác nhận / bác bỏ từng phát hiện | `FR-AI-04` | GVHD: ngay. **Thành viên hội đồng: chỉ sau `JudgmentLockedAt`**, trước đó **403** |

Các kiểm tra `FR-AI-02` liệt kê: đếm use case và transaction trong SRS · đối chiếu use case ↔ code ·
SRS ↔ sản phẩm · SDD ↔ code · ngôn ngữ báo cáo · tính thật của test report.

**Thực hành bắt buộc để AI đáng tin:** trích cấu trúc bằng **code thường** trước (route, endpoint,
màn hình, tên entity), rồi mới đưa danh sách gọn đó kèm tài liệu cho AI đối chiếu. Rẻ hơn, nhanh
hơn, và **giảm việc AI bịa vị trí code**.

**Hỏng thì sao:** provider lỗi / timeout / hết quota / output sai schema → run `Failed`, quan sát
giữ `Unavailable`, **buổi hội đồng vẫn chạy bình thường** (`BR-34`).

### 10.4 W-SYS-CALC — Tính toán theo sự kiện

Bốn bước này **không phải use case** — chúng nằm bên trong use case kích hoạt chúng
(`use-cases` §1.1, quy tắc R3). Nhưng chúng là nơi logic lõi của đề tài sống.

| # | Bước | FR | Kích hoạt khi | Ghi vào |
| --- | --- | --- | --- | --- |
| 1 | **Dẫn xuất quan sát** từ dữ liệu có cấu trúc và từ công cụ | `FR-TRI-01` | Lúc niêm phong, và tính lại khi dữ liệu gốc đổi | `ClaimObservations` (nguồn dẫn xuất) |
| 2 | Sinh **hồ sơ minh chứng** cho hội đồng | `FR-OBS-08` | Sau khi niêm phong | `GeneratedReports` |
| 3 | Tính **điều kiện cá nhân** A3, S1, S2 | `FR-OBS-09` | Ngay khi có dữ liệu; tính lại mỗi khi OGA hoặc điểm danh đổi | `ClaimResults` + cảnh báo GVHD **và** sinh viên (`BR-39`) |
| 4 | Tính **kết quả nhận định** bằng thuật toán TRI-2 | `FR-TRI-02` | Sau `JudgmentLockedAt`, và mỗi khi một quan sát đổi | `ClaimResults` + `AlgorithmVersion` |
| 5 | Tính **kết luận gợi ý** cho nhóm và từng sinh viên | `FR-TRI-05` | Khi mở màn hình quyết định | `MilestoneDecisions.SuggestedOutcome`, `DecisionStudentOutcomes` |
| 6 | **Chốt danh sách demo workflow** | `FR-REG-09` | Khi quyết định Review 2 được `Published` | `DemoWorkflows.FrozenAt` |

**Kết luận gợi ý tính thế nào** (`BR-28`, `BR-35`): nhóm = **mức trần xấu nhất** trong các nhận
định phạm vi Team, theo thứ tự `Pass` < `PassWithRevisions` < `RetakeDefense2` < `Redo`. Sinh viên
= **xấu hơn** giữa kết luận nhóm và mức trần của chính mình. Hệ thống phải **liệt kê các nhận định
gây ra từng mức trần** — nếu không, hội đồng không giải thích được cho nhóm.

**Không có điểm trung bình.** Không bao giờ cộng gộp ba trụ thành một con số. Kết quả của một nhận
định là *trạng thái đồng thuận* + *phán định*.

### 10.5 Nền tảng

| FR | Việc |
| --- | --- |
| `FR-AUTH-02` | Access token 15 phút, refresh token 7 ngày xoay vòng |
| `FR-FWK-06` | Seed 3 khung đánh giá bằng database seeder |
| `FR-RPT-04` *(Should)* | Thông báo trong ứng dụng: mở đăng ký, công bố lịch, **24 h trước `LockAt`**, đã niêm phong, công bố quyết định, tới hạn mục cần xử lý, kết quả theo dõi, **huỷ hoặc đổi lịch lượt review**, **thay thành viên hội đồng** |

---

## 11. Buổi hội đồng — 7 bước, thứ tự bất biến

Đây là màn hình quan trọng nhất của đề tài: chạy trọn trong **45 phút không rời trang**, responsive
từ 360 px (`NFR-16`, `BR-11`).

| # | Bước | Ai | FR | Ghi vào | Nhận định được nuôi |
| --- | --- | --- | --- | --- | --- |
| 1 | **Mở lượt** → `InProgress`. Hội đồng thấy hồ sơ minh chứng **không có phần Industry** | 1.1: **chỉ Chair** · R1/R2: bất kỳ thành viên | `FR-OBS-10` | `ReviewSessions.Status` | — |
| 2 | **Điểm danh** | Thư ký | `FR-OBS-07` | `AttendanceRecords` | **C5** *(chỉ 1.1)* |
| 3 | **Nhóm trình bày và demo** các workflow đã chốt; phản biện ghi kết quả từng workflow và từng use case, **kiểm transaction của 3 use case ngẫu nhiên**; thư ký ghi lỗi | Phản biện, Thư ký | `FR-OBS-05`, `06` | `DemoWorkflows.DemoResult`, `UseCases.DemoResult`, `DemoIssues` | **B1, B2, A2, B3, B4** |
| 4 | **Hỏi đáp.** Hội đồng ghi đánh giá External | Mọi thành viên | `FR-OBS-04` | `ClaimObservations` (`Source = External`) | **TC1–TC9, A1** *(từng người)*, **C1a, C1b, C2, C3** |
| 5 | **Khoá đánh giá ban đầu** → chụp `InitialValue`, **rồi mới** hiện bằng chứng Analytics và AI, rồi tính kết quả nhận định | 1.1: **chỉ Chair** · R1/R2: bất kỳ thành viên | `FR-OBS-10`, `FR-TRI-02` | `ReviewSessions.JudgmentLockedAt`, `ClaimObservations.InitialValue`, `ClaimResults` | — |
| 6 | Xem **ma trận triangulation**, sửa đánh giá nếu cần (**giá trị ban đầu vẫn được giữ**), xử lý xung đột kèm ghi chú | Mọi thành viên | `FR-TRI-03`, `04` | `ClaimResults.FinalValue`, `.ResolutionNote` | — |
| 7 | **Đóng lượt** → `Completed` | 1.1: **chỉ Chair** · R1/R2: bất kỳ thành viên | `FR-OBS-10` | `ReviewSessions.Status` | — |

### 11.1 Luồng thay thế và ngoại lệ

| # | Điều kiện | Xử lý |
| --- | --- | --- |
| 3a | Phản biện yêu cầu demo use case **ngoài kịch bản** | Được phép; ghi vào `UseCases.DemoResult` như bình thường. Danh sách chốt ở Review 2 là **mức tối thiểu** (`BR-26`) |
| 3b | `DemoBuildSha` **khác** `Submissions.CommitSha` | Hệ thống cảnh báo; hội đồng quyết định xử lý và ghi vào biên bản (`BR-42`) |
| 5a | AI chưa được chạy trước buổi | Kích hoạt tại chỗ, hoặc tiếp tục với AI ở `Unavailable`. **Kể cả đã chạy từ trước, hội đồng chưa đọc được kết quả — nó chỉ mở ở bước 5** |
| 5b | AI tắt, lỗi hoặc hết quota | Quan sát AI = `Unavailable`; nhận định tính từ các trụ còn lại (`BR-34`). **Buổi vẫn chạy bình thường** |
| 5c | Nhóm chưa khai GitHub username hoặc chưa đăng ký repository | Trụ Analytics = `Unavailable` cho **A1, C4, TC2** |
| 6a | Hội đồng chỉ xác minh **một phần** các mục bị gắn cờ | `BR-41`: **chỉ mục đã xác minh** mới làm đổi giá trị External; nếu phán định còn phụ thuộc mục chưa xác minh thì phải xác minh tiếp hoặc ghi lý do |
| 7a | Còn `Conflict` chưa xử lý | **1.1: chặn gửi duyệt quyết định** (`BR-32`). **R1/R2: chỉ cảnh báo**, hội đồng ghi nhận trong biên bản |

### 11.2 Buổi Review 1 / Review 2 khác ở đâu

Theo `triassess-review-1-2.md` §7 — dùng **chung màn hình, chung luồng `FR-OBS-10`**, khác ba chỗ:

| Bước | Khác |
| --- | --- |
| 1, 5, 7 | **Bất kỳ thành viên hội đồng nào**, không phải riêng Chủ tịch — vì hai mốc này không có vai `Chair` |
| 2 | Không có nhận định **C5**; `AttendanceRecords` vẫn ghi được |
| 3 | **Không có phần demo** — Review 2 ghi *"Demo: Không bắt buộc"*. Không ghi `DemoWorkflows.DemoResult` hay `UseCases.DemoResult`, nên **`BR-33` không áp dụng** ở hai mốc này |
| 5 | Giống 1.1. Bằng chứng Industry ở Review 1 chỉ là **quy tắc tag**; ở Review 2 có thêm `commit_share` (nhận định **R2-05**) |
| 6 | `Conflict` **không chặn** gửi duyệt (`BR-32`) |
| Quyết định | **Không chọn kết luận**; chỉ biên bản + mục cần xử lý (`BR-27`) |

**R2-05 là chỗ duy nhất `BR-31` có ý nghĩa thật ở Review 2**: hội đồng ghi đánh giá của mình về
bảng đóng góp **trước**, rồi mới thấy tỉ lệ commit. `InitialValue` ghi lại giá trị ban đầu — và đó
là **dữ liệu nghiên cứu sớm nhất** đề tài thu được, từ tuần 8 chứ không phải tuần 14.

---

## 12. Ba khoá — dòng thời gian của quyền xem

Đây là thứ phân biệt TriAssess với một hệ thống nhập điểm. Đọc theo chiều ngang.

| Thời điểm | Sự kiện | Ai bị khoá cái gì | Neo |
| --- | --- | --- | --- |
| Trước `LockAt` | Nhóm còn sửa được | Hội đồng **không thấy gì** (chỉ bộ `Sealed` mới hiện) | `BR-24` |
| **Tại `LockAt`** | Job niêm phong chạy | **Trụ Internal của GVHD thành chỉ đọc** | `BR-40` |
| Sau niêm phong, trước buổi | Hồ sơ minh chứng sẵn sàng | Hội đồng đọc được hồ sơ **trừ phần Industry**; kích hoạt được AI nhưng **chỉ thấy trạng thái run**; dashboard Analytics **403** | `BR-31` |
| **Tại `JudgmentLockedAt`** | Chủ tịch (hoặc thành viên ở R1/R2) khoá | `InitialValue` được chụp. **Ba đường Industry mở ra cùng lúc**: quan sát `Source = Industry`, `AiClaimResults` + `AiFindings`, dashboard Analytics | `BR-31` |
| Sau khi khoá | Hội đồng sửa được đánh giá | **`InitialValue` vẫn giữ**, bắt buộc ghi chú | `FR-OBS-04` |
| Sau `Published` | Quyết định công bố | Sinh viên **mới** thấy quyết định, kết quả nhận định, mục cần xử lý | `BR-23` |

**Lỗi code sẽ phá cả ba khoá:** frontend ẩn dữ liệu nhưng **API vẫn trả về**. Mở DevTools là thấy —
đó là **defect**, không phải "chi tiết nhỏ". `BR-31` và `BR-24` phải được lọc **tại query**, không
lọc ở frontend.

---

## 13. Đối chiếu đủ 92 FR

Mỗi FR xuất hiện ở ít nhất một mục trên. Cột **Mục** là nơi đọc luồng của nó.

| FR | Việc | Actor chính | Pha | Mục |
| --- | --- | --- | --- | --- |
| `FR-AUTH-01` | Đăng nhập Google | All | — | §3.1 |
| `FR-AUTH-02` | Token ngắn hạn + refresh xoay vòng | SYS | — | §3.3, §10.5 |
| `FR-AUTH-03` | Tạo / đổi mật khẩu dự phòng | All | — | §3.6 |
| `FR-AUTH-04` | Đăng nhập email + mật khẩu | All | — | §3.7 |
| `FR-AUTH-05` | Đặt lại mật khẩu qua email | All | — | §3.8 |
| `FR-AUTH-06` | Đăng xuất | All | — | §3.9 |
| `FR-USR-01` | Sửa / vô hiệu hoá user, gán role | ADM | P0 | §4.1, §4.3 |
| `FR-USR-02` | Cấu hình hệ thống | ADM | P0 | §4.3 |
| `FR-USR-03` | Tra cứu audit log | ADM | — | §4.3 |
| `FR-USR-04` | Khai GitHub username | LDR, MEM | P2 | §3.5, §7.6 |
| `FR-USR-05` | Thông báo xử lý dữ liệu | All + ADM soạn | P0 | §3.4, §4.1 |
| `FR-ACD-01` | Quản lý kỳ học, hạn baseline | ADM | P0 | §4.1 |
| `FR-ACD-02` | Import nhóm | PM | P1 | §5.1 |
| `FR-ACD-03` | Tạo / sửa nhóm thủ công | PM | P1 | §5.1 |
| `FR-ACD-04` | Tạo và cấu hình mốc | PM | P1 | §5.1 |
| `FR-ACD-05` | Sửa mô tả đề tài | LDR | P2 | §7.1 |
| `FR-ACD-06` | Import giảng viên | ADM, PM | P0, P1 | §4.1, §5.1 |
| `FR-ACD-07` | Cấu hình phần OGA | ADM | P0 | §4.1 |
| `FR-ACD-08` | Chuyển trạng thái mốc | PM | P3→P11 | §5.2 |
| `FR-REG-01` | Tải phiếu đăng ký v1.0 | PM, SUP | P2 | §7.1, §8.1 |
| `FR-REG-02` | Tạo phiên bản mới + Record of Changes | LDR | P2 | §7.1 |
| `FR-REG-03` | Gửi phiên bản cho GVHD | LDR | P2 | §7.1 |
| `FR-REG-04` | Duyệt / trả lại phiên bản | SUP | P2 | §8.1 |
| `FR-REG-05` | Đánh dấu baseline | SUP | P2 | §8.1 |
| `FR-REG-06` | Quản lý sổ use case | LDR | P2 | §7.2 |
| `FR-REG-07` | Xác nhận trạng thái use case | SUP | P2 | §8.1 |
| `FR-REG-08` | Đăng ký demo workflow | LDR | P2 | §7.2 |
| `FR-REG-09` | Chốt danh sách workflow | SYS, SUP, REV | P9 | §8.1, §9.4, §10.4 |
| `FR-REG-10` | Ma trận truy vết | LDR, MEM, SUP, CNC | P2→P8 | §7.2, §8.3, §9.1 |
| `FR-FWK-01` | Tạo khung nháp + nhận định | ADM | P0 | §4.2 |
| `FR-FWK-02` | Khai nguồn cho nhận định | ADM | P0 | §4.2 |
| `FR-FWK-03` | Neo vào tiêu chuẩn | ADM | P0 | §4.2 |
| `FR-FWK-04` | Publish khung | ADM | P0 | §4.2 |
| `FR-FWK-05` | Tạo phiên bản khung mới | ADM | P0 | §4.2 |
| `FR-FWK-06` | Seed 3 khung | SYS | P0 | §4.2, §10.5 |
| `FR-SCH-01` | Khuôn slot trong ngày | ADM | P0 | §4.1 |
| `FR-SCH-02` | Sinh slot cho ngày review | PM | P1 | §5.1 |
| `FR-SCH-03` | Giảng viên đăng ký lịch rảnh | LEC | P3 | §6 |
| `FR-SCH-04` | Nhóm đăng ký lịch rảnh | LDR | P3 | §7.3 |
| `FR-SCH-05` | Chạy xếp lịch pha 1 | PM | P4 | §5.3 |
| `FR-SCH-06` | So sánh và áp dụng một lần chạy | PM | P4 | §5.3 |
| `FR-SCH-07` | Lập hội đồng / xếp nhóm thủ công | PM | P4 | §5.3 |
| `FR-SCH-08` | Quản lý phòng | PM | P4 | §5.3 |
| `FR-SCH-09` | Gán phòng pha 2 | PM | P4 | §5.3 |
| `FR-SCH-10` | Công bố lịch | PM | P4 | §5.3 |
| `FR-SCH-11` | Xem lịch của mình | LEC, LDR, MEM | P4 | §6, §7.3, §7.6 |
| `FR-SCH-12` | Huỷ / xếp lại một lượt | PM | P4→P8 | §5.4 |
| `FR-SCH-13` | Thay thành viên hội đồng | PM | P4→P8 | §5.4 |
| `FR-EVD-01` | Tải tài liệu lên với tag | LDR | P5 | §7.4 |
| `FR-EVD-02` | Liệt kê tài liệu, lọc theo tag | LDR, MEM, SUP, CNC | P5→P8 | §7.4, §8.3, §9.1 |
| `FR-EVD-03` | Tải xuống tài liệu | như trên | P5→P8 | §7.4, §8.3, §9.1 |
| `FR-EVD-04` | Finalize | LDR | P5 | §7.4 |
| `FR-EVD-05` | Niêm phong tại `LockAt` | SYS | P6 | §10.1 |
| `FR-EVD-06` | Quản lý tag tài liệu | ADM | P0 | §4.1 |
| `FR-EVD-07` | Đăng ký repository GitHub | LDR | P5 | §7.4 |
| `FR-EVD-08` | Huỷ Finalize | LDR | P5 | §7.4 |
| `FR-OBS-01` | Ghi Internal + xác nhận khai báo + tỉ lệ dự họp | SUP | P2→P6 | §8.2 |
| `FR-OBS-02` | Khai bảng đóng góp | LDR | P2 | §7.2 |
| `FR-OBS-03` | Nhập OGA Report 1–7 | SUP | P2→P8 | §8.2 |
| `FR-OBS-04` | Ghi đánh giá External | CNC | P8 | §11 bước 4 |
| `FR-OBS-05` | Ghi kết quả demo + kiểm transaction | REV, SEC | P8 | §11 bước 3 |
| `FR-OBS-06` | Ghi lỗi phát hiện khi demo | SEC, REV | P8 | §11 bước 3 |
| `FR-OBS-07` | Điểm danh | SEC | P8 | §11 bước 2 |
| `FR-OBS-08` | Sinh hồ sơ minh chứng | SYS *(CNC xem)* | P6, P7 | §9.1, §10.4 |
| `FR-OBS-09` | Tính điều kiện cá nhân A3, S1, S2 | SYS | P2→P8 | §10.4 |
| `FR-OBS-10` | Mở / khoá / đóng lượt | CNC *(1.1: CHR)* | P8 | §11 bước 1, 5, 7 |
| `FR-AI-01` | Kích hoạt chạy AI | SUP, CNC | P7, P8 | §8.3, §9.1, §10.3 |
| `FR-AI-02` | Thực hiện kiểm tra AI | SYS | P7 | §10.3 |
| `FR-AI-03` | Báo phát hiện của AI | SYS | P7 | §10.3 |
| `FR-AI-04` | Xác nhận / bác bỏ phát hiện | SUP; CNC sau khoá | P7, P8 | §8.3, §10.3 |
| `FR-AI-05` | Bật / tắt AI theo kỳ | ADM | P0 | §4.1 |
| `FR-ANL-01` | Đồng bộ commit và PR | SYS | P2→P6 | §10.1, §10.2 |
| `FR-ANL-02` | Chụp snapshot lúc niêm phong | SYS | P6 | §10.2 |
| `FR-ANL-03` | Dashboard Analytics | SUP, PM, LDR, MEM; CNC sau khoá | P2→P8 | §5.5, §7.5, §8.3, §9.1, §10.2 |
| `FR-ANL-04` | Cảnh báo sớm | SYS | P2→P7 | §10.2 |
| `FR-TRI-01` | Dẫn xuất quan sát | SYS | P6 | §10.4 |
| `FR-TRI-02` | Thuật toán TRI-2 | SYS | P8 | §10.4, §11 bước 5 |
| `FR-TRI-03` | Ma trận triangulation | SUP, CNC, PM | P8 | §5.5, §8.3, §11 bước 6 |
| `FR-TRI-04` | Xử lý xung đột | CNC | P8 | §11 bước 6 |
| `FR-TRI-05` | Tính kết luận gợi ý | SYS | P9 | §9.3, §10.4 |
| `FR-TRI-06` | Soạn quyết định | CNC | P9 | §9.3 |
| `FR-TRI-07` | Tạo mục cần xử lý | CNC | P9 | §9.3 |
| `FR-TRI-08` | Duyệt / từ chối quyết định | CNC | P9 | §9.3 |
| `FR-TRI-09` | Công bố quyết định | CNC | P9 | §9.3 |
| `FR-TRI-10` | Chạy theo dõi tại `RevisionDueAt` | SYS | P10 | §10.1 |
| `FR-TRI-11` | Phản hồi mục cần xử lý | LDR | P10 | §7.5 |
| `FR-TRI-12` | Xác nhận / từ chối phản hồi | REV (1.1); SUP hoặc REV (R1/R2) | P10 | §8.4, §9.3, §9.4 |
| `FR-RPT-01` | Dashboard tiến độ theo mốc | PM | P4→P11 | §5.5 |
| `FR-RPT-02` | Xuất tổng hợp mốc | PM | P11 | §5.5 |
| `FR-RPT-03` | Nhóm xem quyết định đã công bố | LDR, MEM | P9 | §7.5, §7.6 |
| `FR-RPT-04` | Thông báo trong ứng dụng | SYS | xuyên suốt | §10.5 |
| `FR-RPT-05` | Xuất bộ dữ liệu nghiên cứu ẩn danh | PM | P11 | §5.5 |

**Tổng: 92 dòng.** Phân bố khớp `FR` §1.2: AUTH 6 · USR 5 · ACD 8 · REG 10 · FWK 6 · SCH 13 ·
EVD 8 · OBS 10 · AI 5 · ANL 4 · TRI 12 · RPT 5.

---

## 14. Chỗ các tài liệu nguồn nói khác nhau

Những chỗ dưới đây **không được hoà giải** ở các mục trên — chúng cần Giang hoặc GVHD chốt.

### 14.1 Mâu thuẫn thật, phát hiện khi dựng luồng

| # | Mâu thuẫn | File A nói | File B nói | Đang theo |
| --- | --- | --- | --- | --- |
| 1 | **Điểm danh có bắt buộc để đóng lượt không?** | `triassess-functional-requirements-v2.3.md` `FR-OBS-10`: *"Đóng yêu cầu **đã điểm danh** và đã khoá đánh giá"* — không phân biệt mốc | `triassess-review-1-2.md` §7 bước 2: ở Review 1/2 điểm danh là **"(tuỳ chọn)"** | **Theo file FR** (file FR làm chủ tiêu chí chấp nhận của `FR-OBS-10`). Nghĩa là ở Review 1/2 vẫn **phải** điểm danh mới đóng được lượt, dù không có nhận định C5 nào dùng tới. Cần chốt: nới điều kiện đóng theo `MilestoneType`, hay giữ nguyên và sửa câu "(tuỳ chọn)" ở file Review |
| 2 | ~~**Khung Review 1/2 đã tồn tại chưa?**~~ **Đã đóng 2026-10-04** | `triassess-review-1-2.md` định nghĩa đủ `R1-01`…`R1-11` và `R2-01`…`R2-13` | — | Dòng lỗi thời ở `triassess-functional-requirements-by-actor.md` mục 14 **đã sửa**, cùng với hai câu tương ứng ở `triassess-database-design.md` §5 và §14 mục 4. Không còn mâu thuẫn |
| 3 | ~~**Bộ tài liệu có 6 hay 7 file đánh số?**~~ **Đã đóng 2026-10-04** | `triassess-review-1-2.md` ghi *"7/7"* | FR, NFR, business-rules, actors, use-cases, committee-1-1 đều từng ghi *"x/6"* (sáu file, không phải bốn như dòng này ghi trước đây) | Thực tế là **7**. Cả sáu header **đã sửa** sang `x/7`. Các mục lịch sử cũ nói "bộ tài liệu 6 file" giữ nguyên — chúng mô tả đúng trạng thái lúc đó |

### 14.2 Lỗ hổng luồng chưa có FR nào phủ

| # | Lỗ hổng | Vì sao đáng lo |
| --- | --- | --- |
| 1 | **Ai xác nhận mục cần xử lý ở 1.1 nếu phản biện không còn?** `FR-TRI-12` giao việc cho `REV` ở 1.1, `BR-30` cũng nói *"phản biện của hội đồng Verified"*. `FR-SCH-13` chỉ cho thay thành viên khi mọi lượt còn `Scheduled`, nghĩa là **sau buổi thì không thay được**. Không tài liệu nào nói ai thay thế khi phản biện nghỉ trong giai đoạn P10 | Hạn `RevisionDueAt` tới mà không ai `Verified` → `FR-TRI-10` tự đặt `Failed` và `EffectiveOutcome = Redo` cho **cả nhóm lẫn từng sinh viên** (`BR-30`). Một lỗi vận hành biến thành hậu quả thật cho sinh viên. **(c) đề xuất:** cho Chủ tịch xác nhận thay, hoặc cho PM chỉ định người xác nhận thay, kèm lý do và audit |
| 2 | **Thay thành viên hội đồng khi lượt đang `InProgress`** — `FR-SCH-13` cố ý không phủ | Đã ghi ở `FR` §8.3 mục 5 và `actors` §8 mục 6. Hai câu hỏi chưa có lời: người mới có thấy ngay bằng chứng Industry không (nếu đã khoá), và quan sát External của người cũ tính ra sao |

### 14.3 Việc còn mở đã được ghi trong tài liệu nguồn

Nhắc lại để không mất dấu — chi tiết ở `FR` §8.3 và `actors` §8.

| # | Việc | Chặn cái gì |
| --- | --- | --- |
| 1 | Mức trần của **A1, A2**: syllabus nói `RetakeDefense2`, hướng dẫn 1.1 nói `Redo`; đang seed `Redo` | **Chặn việc seed khung đánh giá 1.1** → chặn P0 |
| 2 | Ai gia hạn `Terms.BaselineDeadline` — ADM hay PM? `UC-03` ngoại lệ 4a nói PM; `FR-ACD-01` và ma trận quyền nói ADM | Chặn thiết kế endpoint của §4.1 bước 3 |
| 3 | `ReviewerPolicy = AllNew` áp lên vai `Reviewer` hay mọi vai? | Ràng buộc `H7` của §5.3 |
| 4 | Ngưỡng quy đổi số → mức cho **TC2** và các metric Industry; dung sai của **B1, B2, C4** | Chặn `FR-FWK-04` Publish |
| 5 | Duyệt bộ **11 + 13 nhận định** của Review 1/2, và ngưỡng của **R2-05** | Chặn seed hai khung → **chặn cấu hình mốc Review 1** → chặn toàn bộ giai đoạn 1 |
| 6 | `FR-RPT-05` nói bộ dữ liệu nghiên cứu *"không có tên hay mã số"*, nhưng id số tuần tự lộ thứ tự và số lượng nhóm | Chặn chốt tiêu chí chấp nhận của `FR-RPT-05` |

---

## 15. Dùng file này thế nào

| Việc | Đọc mục nào |
| --- | --- |
| Dựng sitemap / danh sách màn hình | §3 → §10, mỗi bảng bước là một màn hình hoặc một action trên màn hình |
| Dựng bảng **Screen Authorization** cho Report 3 §3.1.3 | §12 — bảng này phải thể hiện được *"cùng một màn hình, cùng một người, khác quyền trước và sau khi khoá đánh giá"* |
| Viết integration test cho phân quyền | §12 + §9.1 (ba endpoint phải trả 403) |
| Giải trình trước hội đồng *"hệ thống chạy thế nào"* | §2 rồi §11 |
| Kiểm một FR đã có chỗ đứng trong luồng chưa | §13 |
| Chuẩn bị câu hỏi cho GVHD | §14 |

**Khi FR hoặc actors bump version**, cập nhật dòng **Đồng bộ với** ở đầu file, đối chiếu lại §13,
và rà lại §14.
