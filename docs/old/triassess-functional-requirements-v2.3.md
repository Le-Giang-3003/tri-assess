# TriAssess — Yêu cầu chức năng

| | |
| --- | --- |
| Mã đề tài | FA26SE121 |
| Tài liệu | 1/7 — Functional Requirements |
| Phiên bản | 2.3 · 2026-10-04 |
| Phạm vi | **92 FR** · 12 module |

> **Về phiên bản 2.2.** Không FR nào đổi nội dung và không thêm bớt FR — tổng vẫn **92 FR**.
> Chỉ §7 đổi: khoá chính sang `int IDENTITY`, kèm hai dòng quy ước mới về id trong URL và cách
> sinh khoá khi import/seed. Xem §8, mục v2.2.
>
> **Về phiên bản 2.1.** Bốn FR mới (`FR-ACD-08`, `FR-SCH-12`, `FR-SCH-13`, `FR-OBS-10`) và năm FR
> được sửa (`FR-AI-01`, `FR-AI-04`, `FR-ANL-03`, `FR-SCH-07`, `FR-TRI-06`) đều được đánh dấu
> **`[v2.1]`**. Đây là **đề xuất của nhóm**, chưa được GVHD duyệt — xem §8 để biết từng mục vá lỗ
> hổng nào. `FR-SCH-12` cần một cột mới trong `ReviewSessions` (xem §8.2).

---

## 1. Quy ước

### 1.1 Mã yêu cầu

```
FR-<MODULE>-<nn>
```

Mã FR là vĩnh viễn. Yêu cầu bị bỏ thì ghi `Deprecated`, không dùng lại mã cho yêu cầu khác.

### 1.2 Mười hai module

| Mã | Module | Thư mục code | FR | Bảng dữ liệu |
| --- | --- | --- | --- | --- |
| AUTH | Xác thực | `Auth` | 6 | `Users`, `RefreshTokens`, `PasswordResetTokens` |
| USR | Người dùng và hệ thống | `Users` | 5 | `Users`, `Roles`, `UserRoles`, `Students`, `SystemSettings`, `AuditLogs`, `PrivacyNoticeAcknowledgements` |
| ACD | Thiết lập học vụ | `Academic` | 8 | `Terms`, `ImportBatches`, `Teams`, `TeamMembers`, `TeamSupervisors`, `AssessmentRounds`, `RoundCouncilRoles`, `Lecturers`, `OgaComponents` |
| REG | Phạm vi và truy vết | `Registration` | 10 | `RegistrationFormVersions`, `RegistrationFormChanges`, `RegisteredFeatures`, `UseCases`, `DemoWorkflows`, `DemoWorkflowUseCases` |
| FWK | Khung đánh giá | `Framework` | 6 | `AssessmentFrameworks`, `ClaimDefinitions`, `ClaimSources`, `ClaimStandardRefs` |
| SCH | Xếp lịch | `Scheduling` | 13 | `DailySlotTemplates`, `TimeSlots`, `Rooms`, `LecturerAvailabilities`, `TeamAvailabilities`, `ScheduleRuns`, `Councils`, `CouncilMembers`, `CouncilSlots`, `ReviewSessions` |
| EVD | Minh chứng | `Evidence` | 8 | `ArtifactTypes`, `Submissions`, `SubmissionArtifacts`, `TeamRepositories` |
| OBS | Ghi nhận của các nguồn | `Observations` | 10 | `ClaimObservations`, `ContributionDeclarations`, `OgaScores`, `DemoIssues`, `AttendanceRecords`, `ReviewSessions`, `GeneratedReports` |
| AI | AI Assessment Service | `Ai` | 5 | `AiAssessmentRuns`, `AiClaimResults`, `AiFindings`, `SystemSettings` |
| ANL | Analytics Engine | `Analytics` | 4 | `MetricDefinitions`, `RepoCommits`, `RepoPullRequests`, `AnalyticsSnapshots`, `MetricValues` |
| TRI | Triangulation và quyết định | `Triangulation` | 12 | `ClaimResults`, `MilestoneDecisions`, `DecisionStudentOutcomes`, `DecisionApprovals`, `ActionItems` |
| RPT | Báo cáo | `Reporting` | 5 | `GeneratedReports`, `Notifications` |

### 1.3 Mã actor

`ADM` Administrator · `PM` Program Manager · `LEC` Lecturer · `SUP` Supervisor · `REV` Reviewer · `CHR` Chair · `SEC` Secretary · `CNC` thành viên hội đồng bất kỳ · `LDR` Student Leader · `MEM` Student Member · `SYS` hệ thống · `All` mọi người dùng đã đăng nhập.

`SUP`, `REV`, `CHR`, `SEC`, `LDR` là **phân công**, không phải role tài khoản (`BR-01`). Chi tiết: `triassess-actors.md`.

### 1.4 Độ ưu tiên

`Must` không có thì hệ thống không chạy được quy trình · `Should` cần cho pilot nhưng có thể lùi · `Could` làm nếu còn thời gian.

---

## 2. Tổng quan

### 2.1 Phân bố

| Nhóm | Module | FR | Tỷ lệ |
| --- | --- | --- | --- |
| Nền tảng | AUTH, USR, ACD | 19 | 21% |
| Phạm vi và khung đánh giá | REG, FWK | 16 | 17% |
| Vận hành buổi đánh giá | SCH, EVD | 21 | 23% |
| Ba trụ bằng chứng | OBS, AI, ANL | 19 | 21% |
| Triangulation và quyết định | TRI | 12 | 13% |
| Báo cáo | RPT | 5 | 5% |

### 2.2 FR theo trụ bằng chứng

Đây là bảng cho thấy đề tài giải quyết bài toán gì, không phải bài toán CRUD.

| Trụ | Ai cung cấp | FR |
| --- | --- | --- |
| **Internal** | Nhóm khai, GVHD xác nhận | `FR-REG-06`, `FR-REG-07`, `FR-OBS-01`…`03` |
| **External** | Hội đồng quan sát trực tiếp | `FR-OBS-04`…`07`, `FR-OBS-10` |
| **Industry** | Analytics + quy tắc hệ thống + AI | `FR-ANL-01`…`04`, `FR-AI-01`…`04` |
| **Hợp nhất** | Hệ thống | `FR-TRI-01`…`05` |
| **Quyết định** | Hội đồng | `FR-TRI-06`…`12` |

---

## 3. Yêu cầu chức năng

### 3.1 AUTH — Xác thực (6)

Trường dùng tài khoản Google, nên Google là cách đăng nhập chính (`BR-15`); mật khẩu chỉ là dự phòng.

| ID | Yêu cầu | Actor | Pri | Tiêu chí chấp nhận |
| --- | --- | --- | --- | --- |
| `FR-AUTH-01` | Đăng nhập Google OAuth (OIDC) cho tài khoản đã được cấp | All | Must | • Email lạ → *"Tài khoản chưa được cấp quyền"* (`BR-20`)<br>• Lần đầu lưu `GoogleSubjectId`; các lần sau khớp theo nó, **không khớp theo email**<br>• Tài khoản `IsActive = 0` bị từ chối |
| `FR-AUTH-02` | Access token ngắn hạn và refresh token xoay vòng | SYS | Must | • 15 phút / 7 ngày<br>• Dùng lại token đã thu hồi → thu hồi cả chuỗi |
| `FR-AUTH-03` | Tạo hoặc đổi mật khẩu dự phòng sau khi đã đăng nhập | All | Should | • Chính sách theo `NFR-06`; đổi mật khẩu thu hồi các phiên khác |
| `FR-AUTH-04` | Đăng nhập bằng email và mật khẩu | All | Should | • 5 lần sai → khoá 15 phút<br>• Thông báo lỗi không tiết lộ email có tồn tại hay không |
| `FR-AUTH-05` | Đặt lại mật khẩu qua link gửi email | All | Should | • Hiệu lực 30 phút, dùng một lần, chỉ khi tài khoản đã có mật khẩu |
| `FR-AUTH-06` | Đăng xuất | All | Must | • Thu hồi refresh token hiện tại |

### 3.2 USR — Người dùng và hệ thống (5)

Mọi tài khoản đến từ import; không có tự đăng ký và không tạo tay (`BR-06`, `BR-20`).

| ID | Yêu cầu | Actor | Pri | Tiêu chí chấp nhận |
| --- | --- | --- | --- | --- |
| `FR-USR-01` | Sửa, vô hiệu hoá người dùng; gán role tài khoản | ADM | Must | • Một người giữ nhiều role; ADM cấp `ProgramManager` cho giảng viên đã import<br>• Admin đầu tiên được seed lúc deploy<br>• **Không xoá cứng** |
| `FR-USR-02` | Quản lý cấu hình hệ thống | ADM | Should | • **Không lưu secret** dưới dạng setting |
| `FR-USR-03` | Tra cứu audit log | ADM | Must | • Lọc theo người dùng, entity, ngày; hiện giá trị cũ và mới |
| `FR-USR-04` | Sinh viên tự khai GitHub username | LDR, MEM | Must | • Duy nhất trong toàn bộ sinh viên |
| `FR-USR-05` | Hiện thông báo xử lý dữ liệu và ghi nhận xác nhận của từng người trước lần dùng đầu và mỗi khi phiên bản thông báo đổi | All; ADM soạn | Must | • Thông báo nêu: lưu gì, để làm gì, bao lâu, **tài liệu và mã nguồn được gửi cho nhà cung cấp LLM nào**, liên hệ ai<br>• Chưa xác nhận thì không vào được trang nào khác<br>• Lưu xác nhận theo từng phiên bản |

### 3.3 ACD — Thiết lập học vụ (8)

Nơi khai báo quy trình của kỳ. Đây cũng là nơi hiện thực `NFR-21`: đổi mốc, thành phần hội đồng, trọng số OGA là sửa dữ liệu, không deploy lại.

| ID | Yêu cầu | Actor | Pri | Tiêu chí chấp nhận |
| --- | --- | --- | --- | --- |
| `FR-ACD-01` | Quản lý kỳ học, gồm hạn chốt baseline | ADM | Must | • `EndDate > StartDate` |
| `FR-ACD-02` | Import danh sách nhóm của kỳ (nhóm, sinh viên, leader, GVHD) | PM | Must | • **Idempotent**, khớp theo email, mã sinh viên, mã đề tài<br>• Báo lỗi theo dòng; dòng hợp lệ vẫn được import<br>• Dùng lại giảng viên đã import |
| `FR-ACD-03` | Tạo và sửa nhóm thủ công | PM | Should | • Đúng một leader; tối đa 2 GVHD |
| `FR-ACD-04` | Tạo và cấu hình mốc: loại, khung đánh giá, vai trò hội đồng, các hạn, chính sách phản biện, quy tắc slot | PM | Must | • Khung phải `Published` và **cùng `MilestoneType`**<br>• Giá trị mặc định theo `triassess-database-design.md` §3<br>• Sửa được khi mốc còn `Draft` hoặc `SlotRegistration` |
| `FR-ACD-05` | Leader sửa mô tả đề tài | LDR | Could | |
| `FR-ACD-06` | Import danh sách giảng viên | ADM, PM | Must | • Idempotent; giảng viên thiếu thì báo, **không tự vô hiệu hoá** |
| `FR-ACD-07` | Cấu hình các phần OGA của kỳ (tên, trọng số, điểm sàn từng phần) theo syllabus hành dụng | ADM | Must | • Seed từ syllabus; **tổng trọng số = 100**<br>• **Khoá lại** khi kỳ đã có điểm OGA đầu tiên |
| `FR-ACD-08` **`[v2.1]`** | Chuyển trạng thái của một mốc theo vòng đời đã định | PM | Must | • Thứ tự bắt buộc: `Draft` → `SlotRegistration` → `Scheduling` → `Submission` → `Reviewing` → `Closed`; **không nhảy cóc**<br>• `Draft` → `SlotRegistration` yêu cầu: `FrameworkId` trỏ khung đã `Published` **cùng `MilestoneType`**, đã cấu hình `RoundCouncilRoles`, đã sinh `TimeSlots`, đã đặt `SlotRegistrationDeadline`<br>• `SlotRegistration` → `Scheduling` khi PM đóng đợt đăng ký; **liệt kê** nhóm chưa đủ `RequiredTeamSlots` và giảng viên chưa đăng ký slot nào trước khi cho chuyển<br>• `Scheduling` → `Submission` **tự động** khi một lần chạy được áp dụng (`FR-SCH-06`)<br>• `Submission` → `Reviewing` khi `TimeSlot` sớm nhất của mốc bắt đầu, hoặc PM chuyển sớm<br>• `Reviewing` → `Closed` **chỉ khi** mọi `ReviewSessions` ở `Completed` hoặc `Cancelled` **và** mọi `MilestoneDecisions` của mốc ở `Published`; không thoả thì liệt kê các mục còn thiếu<br>• Quay lui chỉ cho `SlotRegistration` → `Draft`, và chỉ khi chưa có `TeamAvailabilities` hay `LecturerAvailabilities` nào<br>• Mốc `Closed` là **chỉ đọc**; mọi lần chuyển ghi `AuditLogs` |

### 3.4 REG — Phạm vi và truy vết (10)

Hướng dẫn v1.3 §01 đặt nguyên tắc xuyên suốt: *tính năng → use case → thiết kế → test case → kịch bản demo*, và Hội đồng 1.1 đối chiếu chính xác theo chuỗi này. Không có module REG, hệ thống không biết nhóm đã **hứa** gì để so với cái đã **làm**.

| ID | Yêu cầu | Actor | Pri | Tiêu chí chấp nhận |
| --- | --- | --- | --- | --- |
| `FR-REG-01` | Tải phiếu đăng ký v1.0 kèm danh sách tính năng | PM, SUP | Must | • Tạo thẳng ở trạng thái `Approved`; **không bao giờ sửa được** (`BR-25`) |
| `FR-REG-02` | Tạo phiên bản mới từ bản gần nhất, sửa tính năng, viết Record of Changes | LDR | Must | • Tính năng được chép từ phiên bản trước<br>• Mỗi dòng thay đổi là Added/Modified/Deleted và **gắn với một action item của Review 1** hoặc ghi căn cứ khác<br>• Bị chặn khi đã có baseline |
| `FR-REG-03` | Gửi phiên bản cho GVHD | LDR | Must | • Bắt buộc có file đính kèm; lưu SHA-256 |
| `FR-REG-04` | Duyệt hoặc trả lại phiên bản đã gửi | SUP | Must | • Trả lại bắt buộc có nhận xét |
| `FR-REG-05` | Đánh dấu một phiên bản đã duyệt là baseline | SUP | Must | • Chỉ trước `Terms.BaselineDeadline`; mỗi nhóm một baseline; thông báo cho nhóm |
| `FR-REG-06` | Quản lý sổ use case (mã, tên, tính năng, có đăng ký ở Report 3, số transaction, trạng thái) | LDR | Must | • Tính năng phải thuộc baseline khi baseline đã có<br>• Use case bị bỏ hoặc đổi phải có ghi chú<br>• Sửa được tới khi bộ minh chứng của 1.1 bị niêm phong |
| `FR-REG-07` | Xác nhận trạng thái use case của nhóm | SUP | Must | • Xác nhận từng cái hoặc hàng loạt; **đổi trạng thái sau đó thì xác nhận bị xoá** |
| `FR-REG-08` | Đăng ký demo workflow kèm use case bao phủ, actor, tiền điều kiện, kết quả mong đợi, người demo, thời lượng | LDR | Must | • 4–7 workflow; ít nhất một có nhánh ngoại lệ; mọi main actor xuất hiện (cảnh báo nếu thiếu) |
| `FR-REG-09` | Chốt danh sách workflow khi quyết định Review 2 được công bố; sau đó chỉ đổi khi có ghi chú của GVHD hoặc phản biện | SYS, SUP, REV | Must | • Thay đổi sau khi chốt được ghi vào audit log |
| `FR-REG-10` | Ma trận truy vết: tính năng baseline → use case → workflow → kết quả demo, và các tính năng baseline **chưa có use case hoàn thành** | Người được phân công | Must | • Xuất được; dùng trong hồ sơ minh chứng |

### 3.5 FWK — Khung đánh giá (6)

Module làm cho hệ thống dùng được nhiều kỳ. Đổi quy định mà không sửa code là điều kiện tiên quyết để trường chạy pilot kỳ sau.

| ID | Yêu cầu | Actor | Pri | Tiêu chí chấp nhận |
| --- | --- | --- | --- | --- |
| `FR-FWK-01` | Tạo khung nháp cho một loại mốc và định nghĩa nhận định (nhóm, kiểu giá trị, phạm vi, toán tử, ngưỡng, dung sai, cờ trọng yếu, mức trần, hướng dẫn) | ADM | Must | • Mã nhận định duy nhất trong khung |
| `FR-FWK-02` | Định nghĩa cho từng nhận định: các nguồn (Internal, External, Industry), bắt buộc hay không, ghi tay hay dẫn xuất, `CheckKey` và ngưỡng quy đổi mức cho nguồn dẫn xuất | ADM | Must | • **Nhận định `Individual` không được có nguồn Industry AI** (`BR-22`)<br>• `CheckKey` phải tồn tại trong danh mục quy tắc, metric hoặc kiểm tra AI |
| `FR-FWK-03` | Neo nhận định vào tiêu chuẩn hoặc văn bản chính thức | ADM | Should | • Hiện trên màn hình ghi nhận |
| `FR-FWK-04` | Publish khung sau khi kiểm tra hợp lệ | ADM | Must | • Mọi nhận định có ≥ 1 nguồn; nhận định Number/YesNo có toán tử và ngưỡng; mức trần chỉ có ở khung `EligibilityCommittee`<br>• Đã Published là **chỉ đọc** (`BR-21`) |
| `FR-FWK-05` | Tạo phiên bản mới từ một khung đã có | ADM | Must | • Sao chép sâu; version + 1; trạng thái `Draft` |
| `FR-FWK-06` | Cung cấp khung seed cho Review 1, Review 2 và Hội đồng 1.1 | SYS | Must | • Nạp bằng database seeder |

### 3.6 SCH — Xếp lịch (13)

Hai pha: pha 1 giải ràng buộc cứng về con người, pha 2 gán phòng — vì phòng thường được cấp sau (`BR-16`).

| ID | Yêu cầu | Actor | Pri | Tiêu chí chấp nhận |
| --- | --- | --- | --- | --- |
| `FR-SCH-01` | Quản lý khuôn slot trong ngày | ADM | Must | • Slot đã sinh không bị ảnh hưởng |
| `FR-SCH-02` | Sinh slot cho các ngày review được chọn | PM | Must | • 5 slot mỗi ngày; không trùng |
| `FR-SCH-03` | Giảng viên đăng ký lịch rảnh | LEC | Must | • Không giới hạn số slot; tới hạn chung của mốc |
| `FR-SCH-04` | Nhóm đăng ký lịch rảnh | LDR | Must | • **Đúng `RequiredTeamSlots`, lưu trong một transaction**, tới hạn chung |
| `FR-SCH-05` | Chạy xếp lịch pha 1: lập hội đồng đủ vai, xếp nhóm vào slot và vị trí | PM | Must | • Ràng buộc cứng H1–H9 (§3.6.1)<br>• Ghi lại lần chạy; **giải thích được khi vô nghiệm** |
| `FR-SCH-06` | So sánh các lần chạy và áp dụng một lần | PM | Must | • Mỗi pha chỉ một lần chạy được áp dụng; áp dụng thì **tính `LockAt`** và chuyển mốc sang `Submission` (`FR-ACD-08`) |
| `FR-SCH-07` **`[v2.1]`** | Lập hội đồng và xếp nhóm thủ công, hoặc điều chỉnh lịch đã áp dụng | PM | Must | • **Dùng chung bộ kiểm tra với `FR-SCH-05`, `FR-SCH-12` và `FR-SCH-13`**; chuyển nhóm thì tính lại `LockAt`<br>• Huỷ hoặc xếp lại một lượt cụ thể theo `FR-SCH-12`; thay người trong hội đồng theo `FR-SCH-13` |
| `FR-SCH-08` | Quản lý phòng | PM | Should | • Vô hiệu hoá, không xoá |
| `FR-SCH-09` | Chạy gán phòng pha 2 hoặc gán thủ công | PM | Should | • Một hội đồng một phòng mỗi slot; báo số lần đổi phòng |
| `FR-SCH-10` | Công bố lịch và gửi thông báo | PM | Must | • Thông báo cho mọi thành viên hội đồng và mọi thành viên nhóm |
| `FR-SCH-11` | Xem lịch của mình kèm vai trò, giờ, phòng, hội đồng | LEC, LDR, MEM | Must | |
| `FR-SCH-12` **`[v2.1]`** | Huỷ hoặc xếp lại một lượt review | PM | Must | • Huỷ đặt `ReviewSessions.Status = Cancelled` và **bắt buộc có lý do** (`CancellationReason`); lượt đã `Completed` **không huỷ được**<br>• Không huỷ được khi `MilestoneDecisions` của nhóm ở mốc đó đã `Approved` hoặc `Published`<br>• Xếp lại = gán lượt sang `CouncilSlot` khác, **dùng chung bộ kiểm tra ràng buộc** với `FR-SCH-05`, và **tính lại `LockAt`**<br>• Bộ minh chứng **đã `Sealed` thì giữ nguyên** dù `LockAt` mới muộn hơn (`BR-19`); hệ thống cảnh báo PM rằng nhóm vẫn được chấm trên bản đã niêm phong<br>• Cả hai thao tác thông báo cho nhóm và mọi thành viên hội đồng liên quan, và ghi `AuditLogs` |
| `FR-SCH-13` **`[v2.1]`** | Thay một thành viên hội đồng sau khi lịch đã áp dụng | PM | Must | • **Chỉ khi mọi `ReviewSessions` của hội đồng đó còn ở `Scheduled`**<br>• Dùng chung bộ kiểm tra: `BR-02` cho mọi vai, `BR-12` theo `ReviewerPolicy` cho vai `Reviewer`, số lượng mỗi vai theo `RoundCouncilRoles`, và `H3` (người mới phải rảnh ở các slot của hội đồng)<br>• Bắt buộc có lý do; ghi `AuditLogs`<br>• Thông báo cho người cũ, người mới và các nhóm liên quan |

#### 3.6.1 Ràng buộc cứng của pha 1

`H1` một nhóm một lượt mỗi mốc · `H2` nhóm rảnh · `H3` mọi thành viên hội đồng rảnh · `H4` một giảng viên chỉ ở một council slot tại một thời điểm · `H5` tối đa `TeamsPerCouncilSlot` nhóm mỗi council slot · `H6` `BR-02` cho **mọi vai trò** · `H7` `BR-12` cho vai Reviewer · `H8` `MaxSessionsPerLecturer` · `H9` số thành viên mỗi vai khớp `RoundCouncilRoles`.

Mục tiêu mềm: cân bằng khối lượng · lấp đầy council slot · slot liên tiếp cho một hội đồng trong ngày · ít ngày review hơn cho mỗi giảng viên.
Pha 2: một hội đồng một phòng mỗi slot · ít đổi phòng giữa các slot liên tiếp trong ngày · ưu tiên cùng toà nhà.

### 3.7 EVD — Minh chứng (8)

Mọi bằng chứng của công cụ phải được tính trên **một bộ tài liệu cố định và một commit cố định**. Nếu nhóm còn sửa được thì AI, Analytics và hội đồng có thể đang nhìn ba thứ khác nhau.

| ID | Yêu cầu | Actor | Pri | Tiêu chí chấp nhận |
| --- | --- | --- | --- | --- |
| `FR-EVD-01` | Tải tài liệu lên với một tag; hệ thống tự gán số phiên bản | LDR | Must | • Chỉ khi `Draft` và trước `LockAt`<br>• Lưu SHA-256, kích thước, loại; loại và cỡ theo `NFR-07` |
| `FR-EVD-02` | Liệt kê tài liệu, lọc theo tag | LDR, MEM, SUP, CNC | Must | • Không lọc: mới nhất trước; theo tag: phiên bản cao nhất trước<br>• Có nhãn Latest/Final<br>• **Thành viên hội đồng chỉ thấy bộ đã `Sealed`** (`BR-24`) |
| `FR-EVD-03` | Tải xuống với tên file do hệ thống sinh | như trên | Must | • `{ProjectCode}_{Milestone}_{Tag}_v{N}.{ext}` |
| `FR-EVD-04` | Finalize bộ minh chứng | LDR | Must | • Đang `Draft` và trước `LockAt`; liệt kê các phiên bản mới nhất<br>• **Chỉ khoá tài liệu**; commit được lấy lúc niêm phong |
| `FR-EVD-05` | Niêm phong bộ minh chứng của **mọi** nhóm đã có lịch, tại `LockAt` | SYS | Must | • Chạy mỗi 5 phút, **idempotent**<br>• Còn `Draft` hoặc chưa nộp gì → `Sealed` với `IsAutoFinalized`<br>• **Lấy HEAD SHA của nhánh mặc định cho mọi submission**<br>• Kích hoạt snapshot Analytics và sinh hồ sơ minh chứng<br>• **Lỗi GitHub không chặn niêm phong**<br>• Bỏ qua các lượt ở `Cancelled` |
| `FR-EVD-06` | Quản lý tag tài liệu | ADM | Must | • Chỉ vô hiệu hoá |
| `FR-EVD-07` | Đăng ký repository GitHub | LDR | Must | • Kiểm được quyền truy cập qua GitHub App; mỗi nhóm một repository đang hoạt động |
| `FR-EVD-08` | Huỷ Finalize | LDR | Must | • Đang `Finalized` và trước `LockAt`; xoá `FinalizedAt`; có audit |

### 3.8 OBS — Ghi nhận của các nguồn (10)

Nơi con người ghi lại quan sát của mình. Không có module này thì không có gì để đối chiếu với công cụ, và hệ thống trở thành "AI chấm bài" — đúng thứ `BR-08` và `BR-22` cấm.

| ID | Yêu cầu | Actor | Pri | Tiêu chí chấp nhận |
| --- | --- | --- | --- | --- |
| `FR-OBS-01` | Ghi đánh giá Internal cho các nhận định Internal ghi tay của mốc, và xác nhận khai báo của nhóm | SUP | Must | • Trước `LockAt` của nhóm; **chỉ đọc sau khi niêm phong** (`BR-40`)<br>• Mức kèm ghi chú; xác nhận đóng dấu `ConfirmedAt`<br>• **Bao gồm tỉ lệ dự họp với GVHD của từng sinh viên** (nhận định S2) |
| `FR-OBS-02` | Khai bảng đóng góp cho mốc (vai trò, công việc, đường dẫn code phụ trách, giờ công, tỉ lệ) | LDR | Must | • **Tổng tỉ lệ = 100**<br>• `OwnedPaths` là mẫu glob, dùng cho nhận định A1<br>• GVHD xác nhận qua `FR-OBS-01` |
| `FR-OBS-03` | Nhập điểm OGA của Report 1–7 cho từng sinh viên | SUP | Must | • Thang 0–10; sửa được tới khi buổi 1.1 bắt đầu<br>• Hiện OGA hiện tại (`BR-36`) và cảnh báo phần dưới điểm sàn |
| `FR-OBS-04` | Ghi đánh giá External cho các nhận định External ghi tay | CNC | Must | • **Bằng chứng công cụ bị ẩn tới khi khoá** (`BR-31`); thao tác khoá thuộc `FR-OBS-10`<br>• Sửa sau khi khoá thì **giữ `InitialValue`** và bắt buộc ghi chú |
| `FR-OBS-05` | Ghi kết quả demo theo workflow và theo use case, gồm kiểm transaction của 3 use case chọn ngẫu nhiên | REV, SEC | Must | • Hệ thống đề xuất 3 use case `Completed` ngẫu nhiên<br>• **Use case chỉ tính là hoàn thành khi demo đạt** (`BR-33`)<br>• Ghi SHA mà bản demo hiển thị và **cảnh báo khi khác commit đã niêm phong** (`BR-42`) |
| `FR-OBS-06` | Ghi lỗi phát hiện khi demo kèm mức độ, bước tái hiện, ảnh chụp màn hình | SEC, REV | Must | • Mức độ `Minor`, `LogicError`, `ShowStopper`; số đếm nuôi nhận định B3, B4 |
| `FR-OBS-07` | Điểm danh | SEC | Must | • Lý do vắng là tuỳ chọn; nuôi nhận định C5 |
| `FR-OBS-08` | Sinh hồ sơ minh chứng cho hội đồng sau khi niêm phong | SYS | Must | • Ma trận truy vết, tỉ lệ use case, tỉ lệ đóng góp so với tỉ lệ commit, timeline commit, quan sát dẫn xuất; kết quả AI chỉ có nếu đã chạy<br>• Hội đồng xem được **trước buổi**; phần Industry vẫn bị che theo `BR-31` tới khi khoá |
| `FR-OBS-09` | Tính điều kiện cá nhân (A3, S1, S2) ngay khi có dữ liệu và cảnh báo GVHD lẫn sinh viên | SYS | Must | • Tính lại mỗi khi OGA hoặc điểm danh đổi<br>• Cảnh báo khi điều kiện không đạt; hiện trong hồ sơ minh chứng (`BR-39`) |
| `FR-OBS-10` **`[v2.1]`** | Mở và đóng một lượt review, và khoá đánh giá ban đầu của hội đồng | CNC | Must | • Mở yêu cầu bộ minh chứng của nhóm ở `Sealed` và người thực hiện là thành viên hội đồng của lượt đó; đặt `Status = InProgress`<br>• Ở Hội đồng 1.1 **chỉ `Chair`** mở, khoá và đóng; ở Review 1 và Review 2 **bất kỳ thành viên hội đồng nào**, và hành động được quy cho người đó<br>• Khoá đặt `ReviewSessions.JudgmentLockedAt`, **chụp `InitialValue`** cho mọi quan sát External ghi tay, rồi **mới hiện bằng chứng Industry** và tính kết quả nhận định (`BR-31`, `FR-TRI-02`)<br>• Đóng yêu cầu đã điểm danh và đã khoá đánh giá; lượt `Completed` **không mở lại được**<br>• Lượt `Cancelled` không mở được |

### 3.9 AI — AI Assessment Service (5)

Hướng dẫn v1.3 §11.2 nói tính năng AI *"phải được thiết kế, kiểm thử và bảo vệ như mọi thành phần khác"*, không được trình bày ở dạng "gọi API và hiển thị kết quả". Bộ FR này cộng với `NFR-22`…`NFR-27` đáp ứng từng hạng mục của mục đó.

| ID | Yêu cầu | Actor | Pri | Tiêu chí chấp nhận |
| --- | --- | --- | --- | --- |
| `FR-AI-01` **`[v2.1]`** | Kích hoạt một lần chạy AI trên bộ minh chứng **đã niêm phong** | SUP, CNC | Must | • Chỉ khi AI đang bật cho kỳ<br>• **Dùng lại** run đã `Succeeded` cùng submission, model và phiên bản prompt, trừ khi buộc chạy lại<br>• Chạy bất đồng bộ, hiện trạng thái<br>• **Thành viên hội đồng kích hoạt được bất cứ lúc nào sau khi niêm phong, nhưng không đọc được `AiClaimResults` và `AiFindings` của nhóm mình chấm khi `ReviewSessions.JudgmentLockedAt` còn null** (`BR-31`); họ chỉ thấy trạng thái run (`Queued`, `Running`, `Succeeded`, `Failed`)<br>• GVHD không bị giới hạn này vì trụ Internal đã bị khoá tại thời điểm niêm phong (`BR-40`) |
| `FR-AI-02` | Thực hiện các kiểm tra AI đã map trong khung và lưu một kết quả mỗi nhận định kèm giá trị, độ tự tin, lý do và **≥ 1 vị trí minh chứng** | SYS | Must | • Các kiểm tra: đếm use case và transaction trong SRS; đối chiếu use case ↔ code; SRS ↔ sản phẩm; SDD ↔ code; ngôn ngữ báo cáo; tính thật của test report<br>• **Output phải khớp JSON schema; sai → run `Failed`** |
| `FR-AI-03` | Báo phát hiện (mâu thuẫn tài liệu–code, rủi ro, khuyến nghị) gắn với nhận định | SYS | Must | • Có loại, mức độ, minh chứng |
| `FR-AI-04` **`[v2.1]`** | Xác nhận hoặc bác bỏ phát hiện | SUP; CNC **sau `JudgmentLockedAt`** | Must | • Ghi ai và lúc nào; dùng để đo độ chính xác (`NFR-22`)<br>• **Thành viên hội đồng chỉ xác nhận/bác bỏ được sau khi lượt của nhóm đó đã khoá đánh giá** (`BR-31`); trước đó endpoint trả 403 |
| `FR-AI-05` | Bật/tắt AI theo kỳ; hiện rõ dữ liệu nào được gửi cho nhà cung cấp | ADM | Must | • Mặc định bật; tắt → quan sát Industry AI là `Unavailable`, **không phải lỗi** (`BR-34`)<br>• Email và mã số sinh viên bị loại khỏi prompt |

**Thực hành để AI đáng tin hơn.** Đừng đưa nguyên repository cho AI. Trước tiên dùng code thường trích ra danh sách route, endpoint, màn hình, tên entity; sau đó mới đưa danh sách gọn này kèm tài liệu cho AI đối chiếu. Rẻ hơn, nhanh hơn, và giảm việc AI bịa vị trí code.

### 3.10 ANL — Analytics Engine (4)

Tính toán xác định, không dùng AI — cùng đầu vào luôn ra cùng kết quả. Đây là lý do nó đứng được như bằng chứng trước hội đồng.

| ID | Yêu cầu | Actor | Pri | Tiêu chí chấp nhận |
| --- | --- | --- | --- | --- |
| `FR-ANL-01` | Đồng bộ commit và pull request | SYS | Must | • Mỗi 6 giờ và theo yêu cầu; **tăng dần**; biết rate limit |
| `FR-ANL-02` | Chụp snapshot lúc niêm phong (GitHub, SonarQube, coverage) | SYS | Must | • Ghi lại phiên bản công cụ |
| `FR-ANL-03` **`[v2.1]`** | Dashboard: phân bố commit theo tuần của từng sinh viên, tỉ lệ đóng góp thực so với khai, tỉ lệ PR có review, xu hướng chất lượng và coverage | SUP, PM, LDR, MEM; CNC **sau `JudgmentLockedAt`** | Must | • **Loại trừ commit merge**<br>• **Thành viên hội đồng không xem được dashboard của nhóm mình chấm khi `JudgmentLockedAt` của lượt đó còn null** (`BR-31`); sau khi khoá thì xem đầy đủ<br>• GVHD xem suốt kỳ là **có chủ ý** (formative), vì trụ Internal đã bị khoá tại thời điểm niêm phong (`BR-40`)<br>• Nhóm xem dashboard của chính nhóm mình, không xem của nhóm khác |
| `FR-ANL-04` | Gửi cảnh báo sớm cho GVHD và nhóm trước Review 1, Review 2 và Hội đồng 1.1 | SYS | Should | • Quy tắc: commit dồn vào một người · commit dồn vào các tuần cuối · dưới 20 use case có 3–7 transaction · chênh lệch giữa tỉ lệ khai và tỉ lệ commit |

### 3.11 TRI — Triangulation và quyết định (12)

Lõi của đề tài. Mười một module kia tồn tại để module này có dữ liệu.

| ID | Yêu cầu | Actor | Pri | Tiêu chí chấp nhận |
| --- | --- | --- | --- | --- |
| `FR-TRI-01` | Dẫn xuất quan sát từ dữ liệu có cấu trúc và từ công cụ | SYS | Must | • Theo bảng dẫn xuất (`triassess-committee-1-1.md` §6); tính lại khi dữ liệu gốc đổi |
| `FR-TRI-02` | Tính kết quả nhận định bằng thuật toán TRI-2 | SYS | Must | • Lưu `AlgorithmVersion` |
| `FR-TRI-03` | Hiện ma trận triangulation (nhận định × nguồn) kèm minh chứng và phán định | SUP, CNC, PM | Must | • Ô xung đột được tô nổi; **mỗi ô mở được minh chứng trong ≤ 3 lần bấm** (`NFR-14`)<br>• Cột Industry bị che với thành viên hội đồng tới `JudgmentLockedAt` (`BR-31`) |
| `FR-TRI-04` | Xử lý xung đột bằng cách chốt giá trị cuối kèm ghi chú | CNC | Must | • **Bắt buộc trước khi gửi duyệt quyết định 1.1** (`BR-32`); ở Review 1/2 là cảnh báo cần xác nhận<br>• Theo quy tắc xác minh một phần (`BR-41`) |
| `FR-TRI-05` | Tính kết luận gợi ý ở Hội đồng 1.1 cho nhóm và cho **từng sinh viên** | SYS | Must | • Nhóm: mức trần xấu nhất trong các nhận định phạm vi Team (`BR-28`)<br>• Sinh viên: xấu hơn giữa kết luận nhóm và mức trần của chính mình (`BR-35`)<br>• **Liệt kê các nhận định gây ra từng mức trần**<br>• **Chỉ chạy ở mốc `EligibilityCommittee`** (`BR-27`) |
| `FR-TRI-06` **`[v2.1]`** | Soạn quyết định: biên bản, kết luận nhóm và kết luận từng sinh viên (chỉ ở 1.1), hạn chỉnh sửa, các mục cần xử lý | CNC | Must | • **Không được chọn tốt hơn gợi ý**; chọn xấu hơn phải có ghi chú<br>• Kết luận của sinh viên không bao giờ tốt hơn của nhóm<br>• `PassWithRevisions` bắt buộc có hạn và ≥ 1 mục Mandatory<br>• **Ở Review 1 và Review 2** (`BR-27`): bản ghi `MilestoneDecisions` vẫn được tạo, nhưng `SuggestedOutcome`, `Outcome`, `OutcomeNote`, `RevisionDueAt` để **trống** và **không sinh dòng `DecisionStudentOutcomes`**; quyết định chỉ gồm `Summary` và các mục cần xử lý, và `BR-28` **không áp dụng** |
| `FR-TRI-07` | Tạo mục cần xử lý (Mandatory/Recommended), gắn được với nhận định | CNC | Must | |
| `FR-TRI-08` | Duyệt hoặc từ chối quyết định | CNC | Must | • `Approved` khi **mọi** thành viên duyệt; từ chối phải có nhận xét và **xoá sạch chữ ký** |
| `FR-TRI-09` | Công bố quyết định; sinh biên bản hoặc bảng yêu cầu chỉnh sửa | CNC | Must | • Cảnh báo PM khi quá `DecisionPublishHours` (`BR-29`)<br>• Thông báo cho nhóm |
| `FR-TRI-10` | Chạy theo dõi tại `RevisionDueAt` | SYS | Must | • Mọi mục Mandatory đã `Verified` → `Completed`; ngược lại → `Failed` và **`EffectiveOutcome = Redo` cho nhóm và từng sinh viên** (`BR-30`); thông báo cho nhóm và hội đồng |
| `FR-TRI-11` | Phản hồi mục cần xử lý kèm minh chứng | LDR | Must | • Trước `DueAt` |
| `FR-TRI-12` | Xác nhận hoặc từ chối phản hồi | REV (1.1); SUP hoặc REV (Review 1/2) | Must | • Từ chối phải có ghi chú |

### 3.12 RPT — Báo cáo (5)

| ID | Yêu cầu | Actor | Pri | Tiêu chí chấp nhận |
| --- | --- | --- | --- | --- |
| `FR-RPT-01` | Dashboard tiến độ theo mốc | PM | Must | • Slot, bộ minh chứng, quan sát, xung đột, quyết định, kết luận |
| `FR-RPT-02` | Xuất tổng hợp mốc | PM | Should | • File Excel các kết luận và mục cần xử lý |
| `FR-RPT-03` | Nhóm xem quyết định đã công bố, mục cần xử lý và kết quả nhận định | LDR, MEM | Must | • **Không thấy gì trước khi `Published`** (`BR-23`)<br>• Mỗi sinh viên thấy kết luận của nhóm và của **chính mình**, không thấy của người khác |
| `FR-RPT-04` | Thông báo trong ứng dụng cho các sự kiện chính | SYS | Should | • Mở đăng ký, công bố lịch, 24 h trước `LockAt`, đã niêm phong, công bố quyết định, tới hạn mục cần xử lý, kết quả theo dõi, **huỷ hoặc đổi lịch lượt review**, **thay thành viên hội đồng** |
| `FR-RPT-05` | Xuất bộ dữ liệu nghiên cứu ẩn danh | PM | Should | • Theo từng nhận định: giá trị các nguồn, trạng thái đồng thuận, giá trị External ban đầu so với cuối, xác nhận của AI; **không có tên hay mã số** |

---

## 4. Truy vết FR → Use case

Mã `UC-Dnn` theo `triassess-use-cases.md`.

| Module | FR → Use case |
| --- | --- |
| **AUTH** | `01` → D01 · `02` → *không vẽ* · `03`…`06` → D01 |
| **USR** | `01` → D02 · `02` → D03 · `03` → D02 · `04` → D01 · `05` → D01 (xác nhận), D03 (soạn) |
| **ACD** | `01` → D03 · `02`, `03` → D05 · `04` → D06 · `05` → D14 · `06` → D05 · `07` → D03 · **`08` → D06** |
| **REG** | `01` → D13 · `02`, `03` → D12 · `04`, `05` → D13 · `06` → D14 · `07` → D17 · `08`, `09` → D14 · `10` → D18, D19, D23 |
| **FWK** | `01`…`05` → D04 · `06` → *không vẽ* |
| **SCH** | `01` → D03 · `02` → D09 · `03`, `04` → D08 · `05`, `06` → D09 · `07` → D10 · `08` → D07 · `09`, `10` → D09 · `11` → D11 · **`12`, `13` → D10** |
| **EVD** | `01` → D15 · `02`, `03` → D18, D19, D23 · `04` → D15 · `05` → D16 · `06` → D03 · `07`, `08` → D15 |
| **OBS** | `01` → D17 · `02` → D14 · `03` → D17 · `04` → D25 · `05`…`07` → D25 · `08` → D16, D23 · `09` → D17 *(bên trong)* · **`10` → D24** |
| **AI** | `01`…`04` → D21 · `05` → D03 |
| **ANL** | `01`, `02` → D22 · `03` → D18, D19, D20 · `04` → D22 |
| **TRI** | `01` → D16 *(bên trong)* · `02` → D24, D26 *(bên trong)* · `03` → D18, D20, D26 · `04` → D26 · `05`…`09` → D27 · `10` → D31 · `11` → D29 · `12` → D30 |
| **RPT** | `01`, `02` → D20 · `03` → D28 · `04` → *xuyên suốt* · `05` → D20 |

**89/92 FR nằm trong một ellipse cụ thể.** Ba FR không vẽ: `FR-AUTH-02` (cơ chế kỹ thuật), `FR-FWK-06` (database seeder, không có actor tương tác), `FR-RPT-04` (chức năng xuyên suốt, thể hiện bằng secondary actor Email Service). Bốn FR nữa — `FR-TRI-01`, `FR-TRI-02`, `FR-TRI-05`, `FR-OBS-09` — là **bước tính toán bên trong** một use case.

**Bốn FR mới không sinh ellipse mới.** `FR-ACD-08` là một phần của việc cấu hình mốc (`UC-D06`, quy tắc gộp R2); `FR-SCH-12` và `FR-SCH-13` là điều chỉnh lịch thủ công (`UC-D10`, cùng actor và cùng bộ kiểm tra ràng buộc); `FR-OBS-10` chính là nội dung `UC-D24 Conduct council session`, use case trước đây chỉ có `FR-OBS-04` (phần khoá) và `FR-TRI-02` làm neo.

---

## 5. Truy vết FR → quy tắc nghiệp vụ

| BR | FR bị ràng buộc |
| --- | --- |
| `BR-02` | `FR-SCH-05`, `FR-SCH-07`, `FR-SCH-13` |
| `BR-04` | `FR-SCH-04` |
| `BR-05` | `FR-REG-02`/`03`/`06`/`08`, `FR-SCH-04`, `FR-EVD-01`/`04`/`07`/`08`, `FR-OBS-02`, `FR-TRI-11` |
| `BR-09` | `FR-ACD-04`, `FR-SCH-13`, `FR-TRI-08` |
| `BR-12` | `FR-SCH-05`, `FR-SCH-07`, `FR-SCH-13` |
| `BR-14` | `FR-AI-01` |
| `BR-17` | `FR-EVD-01` |
| `BR-18`, `BR-19` | `FR-EVD-04`, `FR-EVD-05`, `FR-EVD-08`, `FR-SCH-06`, `FR-SCH-12` |
| `BR-20` | `FR-AUTH-01`, `FR-USR-01` |
| `BR-21` | `FR-FWK-04`, `FR-FWK-05`, `FR-ACD-08` |
| `BR-22` | `FR-FWK-02`, `FR-AI-02` |
| `BR-23` | `FR-RPT-03` |
| `BR-24` | `FR-EVD-02`, `FR-EVD-03` |
| `BR-25` | `FR-REG-01`, `FR-REG-02`, `FR-REG-05` |
| `BR-26` | `FR-REG-08`, `FR-REG-09` |
| `BR-27` | `FR-TRI-05`, `FR-TRI-06` |
| `BR-28` | `FR-TRI-05`, `FR-TRI-06` |
| `BR-29` | `FR-TRI-09` |
| `BR-30` | `FR-TRI-10`, `FR-TRI-12` |
| `BR-31` | `FR-OBS-04`, `FR-OBS-08`, `FR-OBS-10`, `FR-TRI-03`, `FR-AI-01`, `FR-AI-04`, `FR-ANL-03` |
| `BR-32` | `FR-TRI-04`, `FR-TRI-06` |
| `BR-33` | `FR-OBS-05`, `FR-TRI-02` |
| `BR-34` | `FR-AI-05`, `FR-TRI-02` |
| `BR-35` | `FR-TRI-05`, `FR-TRI-06` |
| `BR-36` | `FR-ACD-07`, `FR-OBS-03` |
| `BR-37` | `FR-OBS-01` |
| `BR-38` | `FR-USR-05` |
| `BR-39` | `FR-OBS-09` |
| `BR-40` | `FR-OBS-01`, `FR-EVD-05`, `FR-AI-01`, `FR-ANL-03` |
| `BR-41` | `FR-TRI-04` |
| `BR-42` | `FR-OBS-05` |

| NFR | FR bị ràng buộc |
| --- | --- |
| `NFR-02` | `FR-SCH-05` |
| `NFR-03` | `FR-TRI-02` |
| `NFR-05` | **mọi FR** |
| `NFR-06` | `FR-AUTH-03`…`06` |
| `NFR-07` | `FR-EVD-01` |
| `NFR-09` | `FR-EVD-05`, `FR-TRI-10` |
| `NFR-10` | `FR-EVD-05`, `FR-ANL-01`, `FR-AI-01` |
| `NFR-12` | `FR-EVD-01`, `FR-EVD-03`, `FR-REG-03` |
| `NFR-13` | `FR-USR-03` + mọi FR ghi dữ liệu |
| `NFR-14` | `FR-TRI-03`, `FR-REG-10` |
| `NFR-15` | `FR-AI-02` |
| `NFR-16` | `FR-OBS-04`…`07`, `FR-OBS-10`, `FR-TRI-03`, `FR-TRI-04` |
| `NFR-21` | `FR-ACD-04`, `FR-ACD-07`, `FR-FWK-01`, `FR-FWK-02`, `FR-SCH-01` |
| `NFR-22`…`27` | `FR-AI-01`…`05` |
| `NFR-26` | `FR-AI-01`, `FR-USR-05`, `FR-RPT-05` |

---

## 6. Thứ tự hiện thực

Hai hạn chót: **Hội đồng 1.1 của chính nhóm ở tuần 14** (cần giai đoạn 1–3 chạy được) và **pilot kỳ sau** (cần giai đoạn 5).

| Giai đoạn | Phạm vi | Vì sao thứ tự này |
| --- | --- | --- |
| 1 | AUTH (Google), USR, ACD kèm import và `FR-ACD-08`, REG, EVD, hội đồng thủ công (`FR-SCH-07`, `FR-SCH-12`, `FR-SCH-13`) | Những tính năng pilot dùng trước tiên (Review 1, tuần 4–5); gỡ chặn mọi thứ khác |
| 2 | FWK với khung seed, OBS kèm `FR-OBS-10`, TRI (nguồn dẫn xuất và ghi tay, quyết định, mục cần xử lý) | Lõi mà Hội đồng 1.1 của chính nhóm sẽ chấm qua demo workflow |
| 3 | ANL, AI, cảnh báo sớm, hồ sơ minh chứng, ghi nhận trước – xem sau | Trụ Industry; đóng góp nghiên cứu |
| 4 | Xếp lịch tự động pha 1 và 2, thông báo, mật khẩu dự phòng, xuất báo cáo, bộ dữ liệu nghiên cứu | Đầy đủ tính năng |
| 5 | Chuẩn bị pilot: deploy, backup và diễn tập khôi phục, hướng dẫn quản trị, thông báo xử lý dữ liệu | Sẵn sàng cho kỳ sau |

---

## 7. Quy ước dữ liệu phải nhớ khi hiện thực

| | |
| --- | --- |
| Khoá chính | `Id int IDENTITY(1,1)`. Ngoại lệ: `Roles`, `MetricDefinitions`, `SystemSettings`, `DailySlotTemplates`, `ArtifactTypes` dùng `int`/`tinyint` hoặc khoá tự nhiên; `AuditLogs` dùng `bigint IDENTITY` |
| Id trong URL | Id là số tuần tự, **đoán được**. Không coi id là bí mật: mọi endpoint kiểm role **và** phân công (`NFR-05`); endpoint Industry kiểm thêm `ReviewSessions.JudgmentLockedAt` (`BR-31`) |
| Sinh khoá, import và seed | EF Core không có Id trước `SaveChanges`: import và seed khớp dòng bằng **khoá nghiệp vụ**, không bằng `Id`, và **không dùng `SqlBulkCopy`**; `HasData` chỉ dùng cho lookup cố định, khung đánh giá seed bằng seeder idempotent tra theo khoá nghiệp vụ |
| Khoá nghiệp vụ | Mọi bảng nghiệp vụ có một khoá nghiệp vụ, ép bằng UNIQUE index |
| Enum | `nvarchar(30)` + `CHECK`, EF Core value conversion |
| Thời gian | `datetime2`, luôn UTC, tên cột kết thúc bằng `At`; hiển thị UTC+7 |
| Giá trị nhận định | `decimal(18,4)`; Level: Pass 2 · NeedsRevision 1 · Fail 0; YesNo: 1/0 |
| JSON | `nvarchar(max)` + `CHECK (ISJSON(col) = 1)` |
| Xoá | Không xoá cứng dữ liệu đánh giá; dùng `Status` / `IsActive` |
| Lịch sử thay đổi | Một EF Core interceptor ghi vào `AuditLogs`; không dùng bảng `*_History` |
| Tranh chấp đồng thời | Tải lên, huỷ Finalize và job niêm phong cùng lấy `UPDLOCK` trên dòng `Submissions` |
| Trạng thái | Giá trị `Status` trùng đúng tên trạng thái trong state machine, và **mọi chuyển trạng thái phải có một FR làm chủ** |

---

## 8. Lịch sử thay đổi

### v2.3 · 2026-10-04 — đồng bộ số thứ tự bộ tài liệu

Bộ tài liệu đánh số đi từ 6 lên **7 file** khi `triassess-review-1-2.md` ra đời (2026-10-02).
Dòng `Tài liệu` ở header đổi `x/6` → `x/7`. Không nội dung nào khác đổi.
Các mục lịch sử cũ nói "bộ tài liệu 6 file" **giữ nguyên** — chúng mô tả đúng trạng thái lúc đó.

### v2.2 · 2026-10-02 — đổi quy ước khoá chính sang `int IDENTITY`

Không FR nào đổi nội dung, không thêm bớt FR; tổng vẫn **92 FR**. Thay đổi nằm trọn ở §7.

| # | Thay đổi | Lý do |
| --- | --- | --- |
| 1 | Khoá chính `Id uniqueidentifier` (GUID tuần tự) → `Id int IDENTITY(1,1)` | Khoá clustered hẹp: 4 byte thay vì 16, và mọi nonclustered index đều mang khoá này |
| 2 | Thêm dòng **Id trong URL** | Lý do cũ của GUID là *"an toàn khi lộ trong URL"*. Id số tuần tự đoán được bằng cách tăng dần, nên `NFR-05` (role + phân công) là rào chắn **duy nhất** — phải ghi rõ, không để ngầm |
| 3 | Thêm dòng **Sinh khoá, import và seed** | Lý do cũ *"import không cần round-trip"* cũng mất; import (`FR-ACD-02`, `FR-ACD-06`) và seed (`FR-FWK-06`) phải khớp dòng theo khoá nghiệp vụ |

Kéo theo: `triassess-database-design.md` v3.4 → **v3.5** (56 bảng đổi khoá chính, 155 cột khoá trên 58 bảng), `triassess-erd.md` sinh lại khối physical ở §3 — mức logical và conceptual không đổi. `triassess-non-functional-requirements.md` **không đổi**: `NFR-05` đã yêu cầu sẵn hai lớp kiểm tra, và `[v2.1]` đã thêm lớp thứ ba cho các endpoint Industry. Danh sách 32 quy tắc *(app)* không đổi — không quy tắc nào phụ thuộc kiểu khoá.

**Việc còn mở kéo theo v2.2:**

| # | Việc |
| --- | --- |
| 1 | `FR-RPT-05` nói bộ dữ liệu nghiên cứu *"không có tên hay mã số"*. Id số tuần tự lộ thứ tự và số lượng nhóm; `triassess-database-design.md` §0 đã ghi là **không xuất id thật**. Cần chốt với GVHD rồi sửa tiêu chí chấp nhận của `FR-RPT-05` cho khớp |
| 2 | Chốt cách seed khung đánh giá (`FR-FWK-06`): `HasData` với id cố định hay seeder runtime tra theo khoá nghiệp vụ — §7 đang ghi phương án seeder runtime |

### 8.1 v2.1 · 2026-10-01 — vá các lỗ hổng tìm thấy khi rà soát luồng người dùng

| # | Thay đổi | Lỗ hổng được vá | Trạng thái |
| --- | --- | --- | --- |
| 1 | Thêm `FR-ACD-08` | `AssessmentRounds.Status` có 6 trạng thái nhưng chỉ `Scheduling → Submission` có FR làm chủ (`FR-SCH-06`); 5 chuyển trạng thái còn lại không actor, không điều kiện | **Đề xuất của nhóm**, chờ GVHD |
| 2 | Thêm `FR-SCH-12` | `ReviewSessions.Status = Cancelled` tồn tại trong state machine nhưng không có đường vào; thực tế vận hành cần huỷ hoặc đổi lịch | **Đề xuất của nhóm**, chờ GVHD · **cần đổi schema (§8.2)** |
| 3 | Thêm `FR-SCH-13` | Giảng viên vắng đột xuất sau khi lịch đã áp dụng; thay người phải kiểm lại `BR-02`, `BR-12`, `RoundCouncilRoles` | **Đề xuất của nhóm**, chờ GVHD |
| 4 | Thêm `FR-OBS-10`; `FR-OBS-04` bỏ phần "rồi khoá" | Mở/đóng lượt và khoá đánh giá **không có FR nào phủ** — đây là việc còn mở số 2 ở `triassess-actors.md` §8, và đề xuất ở §8.1 của file đó | **Đề xuất của nhóm**, chờ GVHD |
| 5 | Sửa `FR-ANL-03`: bỏ `CNC` khỏi quyền xem mặc định, chỉ cho xem sau `JudgmentLockedAt` | `FR-ANL-03` cho thành viên hội đồng xem dashboard Analytics bất cứ lúc nào, **mâu thuẫn trực tiếp `BR-31`**: phản biện mở dashboard trước buổi là đã bị neo bởi trụ Industry | **Đề xuất của nhóm**, chờ GVHD |
| 6 | Sửa `FR-AI-01` và `FR-AI-04`: hội đồng kích hoạt được nhưng không đọc kết quả, không xác nhận/bác bỏ finding trước khi khoá | Cùng lỗ hổng với #5: `UC-D21` cho Council Member "view AI results… confirm or dismiss findings", vi phạm `BR-31` | **Đề xuất của nhóm**, chờ GVHD |
| 7 | Sửa `FR-TRI-05` và `FR-TRI-06`: nói rõ Review 1/2 vẫn tạo `MilestoneDecisions` nhưng để trống phần kết luận | `BR-27` nói Review 1/2 không có kết luận, nhưng không văn bản nào nói Review 1/2 lưu biên bản ở đâu; handler áp `BR-28` cho Review 1 sẽ hỏng | **Làm rõ**, không đổi nghiệp vụ |
| 8 | `FR-SCH-07` trỏ sang `FR-SCH-12`, `FR-SCH-13`; `FR-EVD-05` bỏ qua lượt `Cancelled`; `FR-RPT-04` thêm hai loại thông báo | Hệ quả kéo theo của #2 và #3 | **Làm rõ** |

Tổng FR: **88 → 92**. ACD 7 → 8 · SCH 11 → 13 · OBS 9 → 10.

### 8.2 Thay đổi schema mà v2.1 kéo theo

`FR-SCH-12` bắt buộc có lý do khi huỷ một lượt, và hiện **không có cột nào lưu được lý do đó**: `AuditLogs` chỉ ghi `OldValues`/`NewValues` do interceptor sinh ra, không nhận văn bản tự do của người dùng.

| Bảng | Cột thêm | Kiểu | Ý nghĩa |
| --- | --- | --- | --- |
| `ReviewSessions` | `CancellationReason` | `nvarchar(500) NULL` | Lý do huỷ, bắt buộc khi `Status = Cancelled` |

CHECK đi kèm: `Status <> 'Cancelled' OR CancellationReason IS NOT NULL`.

Việc này đưa `triassess-database-design.md` từ **v3.3 → v3.4**, và cần sinh lại khối Mermaid physical trong `triassess-erd.md` §3. Mức logical **không đổi** (`CancellationReason` không phải khoá nghiệp vụ, nhưng nếu muốn hiện thì thêm vào hộp `ReviewSessions` trong file `.drawio`).

### 8.3 Việc còn mở sau v2.1

| # | Việc | Ghi ở |
| --- | --- | --- |
| 1 | Mức trần của **A1, A2**: syllabus nói `RetakeDefense2`, hướng dẫn 1.1 nói `Redo`; đang seed `Redo` — **chặn việc seed khung đánh giá** | `triassess-committee-1-1.md` §12 |
| 2 | Ai gia hạn `Terms.BaselineDeadline` — ADM hay PM? UC-03 ngoại lệ 4a nói PM, `FR-ACD-01` và ma trận quyền nói ADM | `triassess-actors.md` §8 #1 |
| 3 | `ReviewerPolicy = AllNew` áp lên vai `Reviewer` hay mọi vai trong hội đồng? — ràng buộc `H7` | `triassess-actors.md` §8 #3 |
| 4 | Ngưỡng quy đổi số → mức cho TC2 và các metric Industry; dung sai của B1, B2, C4 | `triassess-committee-1-1.md` §13 |
| 5 | Thay thành viên hội đồng **khi lượt đang `InProgress`** (giảng viên phải rời giữa buổi) — `FR-SCH-13` cố ý không phủ; cần chốt với GVHD là xử lý ngoài hệ thống hay bổ sung FR | *mới ở v2.1* |

### 8.4 v2.0 · 2026-10-01

Phiên bản đầu của bộ tài liệu 6 file, tách từ SRS: 88 FR · 12 module.
