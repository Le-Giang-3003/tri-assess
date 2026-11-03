# TriAssess — Actor và phân quyền

| | |
| --- | --- |
| Mã đề tài | FA26SE121 |
| Tài liệu | 4/6 — Actors & Authorization |
| Phiên bản | 2.0 · 2026-10-01 |
| Phạm vi | 4 role tài khoản · 6 vai trò theo phân công · 3 actor hệ thống · 5 secondary actor |

---

## 1. Phân quyền hai lớp — điểm quan trọng nhất

`NFR-05` yêu cầu **mọi** API kiểm **cả hai lớp**.

| Lớp | Trả lời câu hỏi | Lưu ở | Ví dụ |
| --- | --- | --- | --- |
| **Role tài khoản** | Người này được vào **khu vực nào** của ứng dụng? | `Roles`, `UserRoles` | Cô Bình có role `Lecturer` → vào được khu vực giảng viên |
| **Phân công** | Người này được làm việc với **nhóm nào**, ở **mốc nào**, trong **vai gì**? | `TeamSupervisors`, `CouncilMembers`, `TeamMembers` | Cô Bình là GVHD của nhóm G, **và** là Phản biện ở Hội đồng 1.1 của nhóm K |

Role tài khoản là **thẻ ra vào toà nhà**; phân công là **chìa khoá từng phòng**. Có thẻ `Lecturer` không có nghĩa được chấm mọi nhóm.

### 1.1 Vì sao Supervisor và Reviewer không phải role tài khoản

Vì **cùng một giảng viên** có thể là GVHD của nhóm này và phản biện của nhóm khác, và vai trò **đổi theo từng mốc**: ở Review 1 là phản biện nhóm K, ở Hội đồng 1.1 là chủ tịch nhóm M. Nếu đó là role tài khoản, hệ thống không trả lời được câu "phản biện của **nhóm nào**", và `BR-02` (GVHD không ngồi hội đồng nhóm mình) không kiểm được.

Đây là `BR-01`, và nó phải được **ghi chú ngay trên use case diagram** — nếu không, người đọc tưởng hệ thống có 8 role tài khoản.

### 1.2 Hình dạng một lần kiểm quyền

```csharp
// Lớp 1 — role tài khoản
[Authorize(Roles = "Lecturer")]

// Lớp 2 — phân công: người này có phải thành viên hội đồng
// chấm nhóm này ở mốc này không, và ở vai nào?
await _assignmentGuard.EnsureCouncilMemberAsync(userId, teamId, roundId, ct);
```

**Lỗi phổ biến nhất**: có lớp 1, quên lớp 2. Endpoint kiểm "là Lecturer" rồi cho đọc dữ liệu của mọi nhóm. `NFR-05` yêu cầu **test cả trường hợp được phép và bị từ chối**, cho từng role và từng phân công.

### 1.3 Hai lớp đó nằm ở bảng nào

| Lớp | Bảng | Cột quyết định |
| --- | --- | --- |
| Role tài khoản | `Roles` (seed: 1 Admin · 2 ProgramManager · 3 Lecturer · 4 Student) · `UserRoles` | `UserRoles` là **nhiều–nhiều** — một PM thường đồng thời là Lecturer |
| Phân công — GVHD | `TeamSupervisors` | `TeamId` + `LecturerId`, `IsPrimary`; tối đa 2 dòng mỗi nhóm (`BR-13`) |
| Phân công — hội đồng | `CouncilMembers` → `Councils` → `AssessmentRounds` | `CouncilRole` ∈ {`Chair`, `Reviewer`, `Secretary`} |
| Phân công — nhóm sinh viên | `TeamMembers` | `IsLeader` phân biệt Leader với Member |

**Không có bảng tổng hợp sẵn.** Assignment guard phải tự nối ba bảng này cho mỗi lần kiểm. Nên gom vào **một service duy nhất** (`IAssignmentGuard`) — vì `BR-02` và `BR-12` cũng cần chính bộ dữ liệu đó.

---

## 2. Role tài khoản (4)

| Role | Là ai | Tạo bằng cách nào |
| --- | --- | --- |
| `Admin` | Người quản trị hệ thống | Tài khoản đầu tiên được **seed khi deploy** |
| `ProgramManager` | Người điều phối kỳ đồ án; **thường cũng là giảng viên** | Admin cấp thêm role này cho một giảng viên đã import |
| `Lecturer` | Mọi giảng viên | Import danh sách giảng viên, hoặc import danh sách nhóm nếu là GVHD |
| `Student` | Mọi sinh viên làm đồ án | Import danh sách nhóm |

| Quy tắc | Nội dung | Hệ quả khi code |
| --- | --- | --- |
| `BR-06` | Tài khoản chỉ sinh ra từ **import** | `FR-USR-01` **không có thao tác "Create user"** |
| `BR-20` | **Không có tự đăng ký**: email không có trong file import thì không đăng nhập được, **kể cả khi Google xác thực thành công**; tài khoản `IsActive = 0` cũng bị từ chối | Kiểm tồn tại tài khoản **sau** khi xác thực OIDC, trước khi phát token |
| — | Một người giữ được **nhiều role** | **Không** vẽ generalization PM → Lecturer (§4.2) |

---

## 3. Vai trò theo phân công (6)

| Vai trò | Nguồn phân công | Làm gì | Thuộc trụ |
| --- | --- | --- | --- |
| **Supervisor (GVHD)** | `TeamSupervisors`, tối đa 2 người mỗi nhóm | Duyệt phiếu đăng ký và chốt baseline; xác nhận sổ use case và bảng đóng góp; nhập OGA và tỉ lệ dự họp; ghi đánh giá Internal **trước buổi**; xem được bản nháp; chạy AI | **Internal** |
| **Reviewer (Phản biện)** | `CouncilMembers`, `CouncilRole = Reviewer` | Đọc tài liệu đã niêm phong, **tự cài phần mềm trước buổi**, chủ trì kiểm demo, ghi kết quả demo, kiểm transaction, ghi đánh giá; ở 1.1 **xác nhận các mục chỉnh sửa** | **External** |
| **Chair (Chủ tịch)** — chỉ ở 1.1 | `CouncilMembers`, `CouncilRole = Chair` | Mở và đóng lượt, **khoá đánh giá ban đầu**, điều hành chốt kết luận | External |
| **Secretary (Thư ký)** — chỉ ở 1.1 | `CouncilMembers`, `CouncilRole = Secretary` | Điểm danh, ghi lỗi phát hiện khi demo **kèm ảnh chụp màn hình**, soạn biên bản | External |
| **Student Leader** | `TeamMembers.IsLeader`, đúng 1 người mỗi nhóm | **Mọi thao tác ghi của nhóm** (`BR-05`): phiếu đăng ký, sổ use case, workflow, bảng đóng góp, đăng ký slot, tải tài liệu, Finalize, phản hồi mục cần xử lý | Internal (phần khai báo) |
| **Student Member** | `TeamMembers` | **Chỉ xem** | — |

Mô tả ba vai hội đồng khớp đúng bảng ở hướng dẫn 1.1 §1.3: Chủ tịch *"điều hành buổi, kiểm tra hồ sơ và điều kiện, chốt kết luận cuối cùng"*; Phản biện *"đã đọc toàn bộ báo cáo và tự cài đặt phần mềm của nhóm trước buổi, chủ trì phần kiểm tra demo"*; Thư ký *"ghi biên bản, ghi lại câu hỏi và câu trả lời của từng sinh viên, chụp màn hình các lỗi phát sinh khi demo"*.

### 3.1 Thành phần hội đồng theo mốc

| Mốc | `MilestoneType` | Thành phần | `ReviewerPolicy` |
| --- | --- | --- | --- |
| Review 1 | `ScopeReview` | **2 × Reviewer** | `Free` — xếp tự do, chỉ chịu `BR-02` |
| Review 2 | `DesignReview` | **2 × Reviewer** | `KeepAtLeastOne` — giữ ≥ 1 người đã review nhóm ở Review 1 |
| Hội đồng 1.1 | `EligibilityCommittee` | **Chair, Reviewer, Secretary** | `AllNew` — phản biện phải là người chưa từng review nhóm đó |

Thành phần lưu ở `RoundCouncilRoles` (`CouncilRole` + `MemberCount`), chính sách lưu ở `AssessmentRounds.ReviewerPolicy` — đều là **cấu hình**, kỳ sau đổi thì sửa dữ liệu (`NFR-21`).

**`ReviewerPolicy` chỉ áp lên vai `Reviewer`**, không áp lên Chair hay Secretary. Nghĩa là một người từng làm Chair nhóm X ở mốc trước vẫn có thể làm Reviewer nhóm X ở Hội đồng 1.1 mà không vi phạm `AllNew`.

### 3.2 Hai ràng buộc về con người trong hội đồng

| Quy tắc | Nội dung | Lý do |
| --- | --- | --- |
| `BR-02` | **GVHD không bao giờ ngồi hội đồng của nhóm mình**, ở bất kỳ vai trò nào | GVHD đã là trụ Internal. Ngồi hội đồng thì trụ External mất tính độc lập và **triangulation thành giả** |
| `BR-12` | Review 2 giữ ≥ 1 phản biện của Review 1; phản biện ở 1.1 là **người mới** | Review 2 cần người theo dõi được góp ý cũ. 1.1 cần **góc nhìn mới** |

Cả hai phải được kiểm bởi **một service duy nhất**, dùng chung cho thuật toán xếp lịch và thao tác thủ công.

---

## 4. Mô hình actor để vẽ use case diagram

```text
User (abstract)
├── Administrator
├── Program Manager
├── Lecturer
│   ├── Supervisor
│   └── Council Member (abstract)
│       ├── Reviewer
│       ├── Chair
│       └── Secretary
└── Student Member
    └── Student Leader          (kế thừa mọi use case của Member)

System actors:     System Scheduler · Analytics Engine · AI Assessment Service
Secondary actors:  Google OAuth · GitHub API · SonarQube · LLM Provider · Email Service
```

### 4.1 Actor hệ thống (3)

| Actor | Làm gì | Ghi chú |
| --- | --- | --- |
| **System Scheduler** | Job nền: niêm phong tại `LockAt`, theo dõi hạn chỉnh sửa tại `RevisionDueAt`, đồng bộ định kỳ | Phải **idempotent** và tự bù sau khởi động lại (`NFR-09`) |
| **Analytics Engine** | Đồng bộ GitHub, tính metric, chụp snapshot khi niêm phong, gửi cảnh báo sớm | **Tính toán xác định, không dùng AI** |
| **AI Assessment Service** | Đọc tài liệu, đối chiếu với code, trả kết quả kèm lý do và vị trí minh chứng | Chỉ chạy khi người chấm yêu cầu, chỉ trên bộ đã `Sealed` (`BR-14`); **không đánh giá cá nhân** (`BR-22`); **không quyết định** (`BR-08`) |

### 4.2 Bốn lưu ý khi vẽ — hội đồng sẽ hỏi đúng bốn chỗ này

| # | Lưu ý | Lý do |
| --- | --- | --- |
| 1 | **Ghi chú ngay trên sơ đồ**: Supervisor, Reviewer, Chair, Secretary là **phân công**, không phải role tài khoản | Không có ghi chú này, người đọc tưởng hệ thống có 8 role tài khoản |
| 2 | **Không vẽ Program Manager kế thừa Lecturer** | PM và Lecturer là **hai role tách biệt** mà một người có thể cùng giữ. Vẽ generalization sẽ ngụ ý **mọi** PM đều có quyền Lecturer — sai |
| 3 | **Analytics Engine và AI Assessment Service vẽ thành actor**, dù theo UML thuần chúng là thành phần bên trong hệ thống | Lựa chọn có chủ ý để thể hiện trụ Industry. **Câu trả lời chuẩn bị sẵn**: chúng được đặc tả như hệ thống độc lập sau một interface (`IAiAssessmentService`, `IGitHubActivityReader`), thay nhà cung cấp mà không đụng domain (`NFR-20`, C-2) |
| 4 | Actor **không phải người** vẽ hình chữ nhật với stereotype `«actor»`, không dùng hình người que | Quy tắc UML 2.5.1, hướng dẫn v1.3 §09 |

### 4.3 Secondary actor

| Secondary actor | Xuất hiện ở |
| --- | --- |
| Google OAuth | `UC-D01` |
| GitHub API | `UC-D15`, `UC-D16`, `UC-D22` |
| SonarQube | `UC-D22` |
| LLM Provider | `UC-D21` |
| Email Service | `UC-D01`, `UC-D09`, `UC-D27`, `UC-D31` |

Email Service là cách thể hiện `FR-RPT-04` (thông báo) — một **chức năng xuyên suốt**, không vẽ thành ellipse riêng.

---

## 5. Actor → Use case

Actor con **kế thừa** đường nối của actor cha — **chỉ vẽ đường nối cho cột "Nối trực tiếp"**.

| Actor | Nối trực tiếp | Kế thừa từ |
| --- | --- | --- |
| User | D01 | — |
| Administrator | D02, D03, D04, D05 *(chỉ import giảng viên)* | User |
| Program Manager | D05, D06, D07, D09, D10, D13 *(chỉ v1.0)*, D20 | User |
| Lecturer | D08, D11 | User |
| Supervisor | D13, D14 *(sửa sau khi chốt)*, D17, D18, D21, D30 *(Review 1/2)* | Lecturer |
| Council Member | D21, D23, D25, D26, D27 | Lecturer |
| Reviewer | D14 *(sửa sau khi chốt)*, D30 | Council Member |
| Chair | D24 | Council Member |
| Secretary | — *(vai riêng nằm trong D25)* | Council Member |
| Student Member | D11, D19, D28 | User |
| Student Leader | D08, D12, D14, D15, D29 | Student Member |
| System Scheduler | D16, D31 | — |
| Analytics Engine | D22 | — |
| AI Assessment Service | D21 | — |

**Về Secretary.** Không có đường nối riêng vì phần việc của Thư ký (điểm danh, ghi lỗi, ghi demo) đều nằm trong `UC-D25`. Nếu GVHD muốn thấy rõ vai Thư ký trên sơ đồ, nối thẳng Secretary và Reviewer vào `UC-D25`, chấp nhận trùng với đường kế thừa.

---

## 6. Ma trận quyền mức chức năng

✔ làm được · 👁 chỉ xem · — không có quyền

| Việc | Admin | PM | GVHD | Phản biện / Chủ tịch / Thư ký | Leader | Member |
| --- | --- | --- | --- | --- | --- | --- |
| Cấu hình khung đánh giá, tag tài liệu, khuôn slot, kỳ học, phần OGA | ✔ | — | — | — | — | — |
| Import giảng viên | ✔ | ✔ | — | — | — | — |
| Import nhóm, cấu hình mốc, xếp lịch, quản lý phòng | — | ✔ | — | — | — | — |
| Tải phiếu đăng ký v1.0 | — | ✔ | ✔ | — | — | 👁 |
| Duyệt phiếu đăng ký, chốt baseline | — | — | ✔ | — | ✔ *(tạo và gửi)* | 👁 |
| Sổ use case, demo workflow, bảng đóng góp | — | 👁 | ✔ *(xác nhận)* | 👁 | ✔ | 👁 |
| Tải tài liệu, Finalize | — | — | 👁 *(cả bản nháp)* | 👁 *(chỉ bản đã niêm phong)* | ✔ | 👁 |
| Nhập OGA, ghi đánh giá Internal, tỉ lệ dự họp | — | — | ✔ | — | — | — |
| Ghi demo, lỗi, điểm danh, đánh giá External | — | — | — | ✔ | — | — |
| Chạy AI, xác nhận/bác bỏ phát hiện | — | — | ✔ | ✔ | — | — |
| Xem dashboard Analytics | — | ✔ | ✔ | ✔ | ✔ | ✔ |
| Xem ma trận triangulation | — | ✔ | ✔ | ✔ | — | — |
| Xử lý xung đột, soạn và ký quyết định | — | 👁 | — | ✔ | — | — |
| Xem quyết định đã công bố | — | ✔ | ✔ | ✔ | ✔ | ✔ |
| Tra cứu audit log | ✔ | — | — | — | — | — |

Sinh viên chỉ thấy quyết định khi `MilestoneDecisions.Status = Published` (`BR-23`), và mỗi người chỉ thấy kết luận của nhóm và của chính mình.

---

## 7. Ma trận thao tác theo entity

`L` List · `R` Read · `C` Create · `U` Update · `D` Delete
✔ cho phép · ◐ có điều kiện (xem cột Ghi chú) · ⊘ xoá = vô hiệu hoá · ⚙ chỉ hệ thống · — không cho phép

| Entity | L | R | C | U | D | Actor | Ghi chú |
| --- | --- | --- | --- | --- | --- | --- | --- |
| `Users` | ✔ | ✔ | ⚙ | ✔ | ⊘ | ADM | Chỉ tạo qua import |
| `UserRoles` | ✔ | ✔ | ✔ | — | ✔ | ADM | Cấp / thu hồi |
| `Students`, `Lecturers` | ✔ | ✔ | ⚙ | ✔ | ⊘ | ADM; sinh viên tự sửa GitHub username | |
| `Roles`, `MetricDefinitions` | ✔ | ✔ | — | — | — | — | Seeded |
| `Terms` | ✔ | ✔ | ✔ | ✔ | ◐ | ADM | Chỉ xoá khi chưa có nhóm |
| `ArtifactTypes`, `DailySlotTemplates`, `Rooms` | ✔ | ✔ | ✔ | ✔ | ⊘ | ADM / PM | |
| `SystemSettings` | ✔ | ✔ | ✔ | ✔ | ◐ | ADM | Khoá bắt buộc không xoá được |
| `ImportBatches` | ✔ | ✔ | ✔ | — | — | PM, ADM | Create = chạy import |
| `Teams`, `TeamMembers`, `TeamSupervisors` | ✔ | ✔ | ✔ | ◐ | ◐ | PM | Trước khi mốc đầu tiên mở đăng ký |
| `AssessmentRounds`, `RoundCouncilRoles` | ✔ | ✔ | ✔ | ◐ | ◐ | PM | Sửa khi `Draft` hoặc `SlotRegistration`; xoá khi `Draft` |
| `RegistrationFormVersions` | ✔ | ✔ | ◐ | ◐ | — | LDR; SUP duyệt | Không tạo bản mới sau baseline; v1.0 bất biến |
| `RegistrationFormChanges`, `RegisteredFeatures` | ✔ | ✔ | ◐ | ◐ | ◐ | LDR | Chỉ khi phiên bản còn `Draft` |
| `UseCases` | ✔ | ✔ | ◐ | ◐ | — | LDR; SUP xác nhận; hội đồng ghi demo | Tới khi bộ minh chứng 1.1 bị niêm phong; **bỏ (`Dropped`) chứ không xoá** |
| `DemoWorkflows`, `DemoWorkflowUseCases` | ✔ | ✔ | ◐ | ◐ | ◐ | LDR | Tự do tới khi chốt; sau đó chỉ với ghi chú |
| `AssessmentFrameworks` và các bảng con | ✔ | ✔ | ✔ | ◐ | ◐ | ADM | Chỉ khi còn `Draft` |
| `TimeSlots` | ✔ | ✔ | ✔ | — | ◐ | PM | Xoá trước khi mở đăng ký |
| `LecturerAvailabilities`, `TeamAvailabilities` | ✔ | ✔ | ◐ | ◐ | ◐ | LEC / LDR | Tới hạn đăng ký |
| `ScheduleRuns` | ✔ | ✔ | ✔ | ◐ | — | PM | Update = áp dụng |
| `Councils`, `CouncilMembers`, `CouncilSlots`, `ReviewSessions` | ✔ | ✔ | ◐ | ◐ | ◐ | PM | Trước buổi; dùng chung bộ kiểm tra |
| `Submissions` | ✔ | ✔ | ⚙ | ◐ | — | LDR; ⚙ job | Finalize / huỷ Finalize trước khi niêm phong |
| `SubmissionArtifacts` | ✔ | ✔ | ◐ | — | — | LDR | **Tạo phiên bản mới thay vì sửa** |
| `TeamRepositories` | ✔ | ✔ | ✔ | ◐ | ⊘ | LDR | Trước khi niêm phong |
| `ClaimObservations` | ✔ | ✔ | ◐ | ◐ | — | SUP, CNC; ⚙ với nguồn dẫn xuất | Internal ghi tay **chỉ đọc sau khi niêm phong** (`BR-40`); External ghi tay sửa được tới khi gửi duyệt, **giữ `InitialValue`** |
| `ContributionDeclarations`, `OgaScores` | ✔ | ✔ | ◐ | ◐ | — | LDR / SUP | Tới khi niêm phong / tới khi buổi bắt đầu |
| `OgaComponents` | ✔ | ✔ | ✔ | ◐ | ◐ | ADM | Tới khi kỳ có điểm OGA đầu tiên |
| `DemoIssues`, `AttendanceRecords` | ✔ | ✔ | ◐ | ◐ | ◐ | SEC, REV | Chỉ trong buổi |
| `AiAssessmentRuns` | ✔ | ✔ | ✔ | ⚙ | — | SUP, CNC | Create = kích hoạt |
| `AiClaimResults` | ✔ | ✔ | ⚙ | — | — | — | **Giữ nguyên như AI sinh ra** |
| `AiFindings` | ✔ | ✔ | ⚙ | ◐ | — | SUP, CNC | Xác nhận / bác bỏ |
| `RepoCommits`, `RepoPullRequests`, `AnalyticsSnapshots`, `MetricValues` | ✔ | ✔ | ⚙ | ⚙ | — | — | |
| `ClaimResults` | ✔ | ✔ | ⚙ | ◐ | — | CNC xử lý xung đột | |
| `MilestoneDecisions` | ✔ | ✔ | ✔ | ◐ | ◐ | CNC | Sửa / xoá chỉ khi `Draft` |
| `DecisionApprovals` | ✔ | ✔ | ✔ | — | ⚙ | CNC | **Bị xoá sạch khi từ chối hoặc khi sửa** |
| `DecisionStudentOutcomes` | ✔ | ✔ | ⚙ | ◐ | — | CNC | Tạo kèm giá trị gợi ý; sửa kết luận khi quyết định còn `Draft` |
| `ActionItems` | ✔ | ✔ | ◐ | ◐ | ◐ | CNC; LDR phản hồi; người xác nhận | Tạo / xoá chỉ khi quyết định còn `Draft` |
| `GeneratedReports` | ✔ | ✔ | ✔ | — | — | CNC, PM; ⚙ | |
| `AuditLogs` | ✔ | ✔ | ⚙ | — | — | ADM | **Append-only** |
| `Notifications` | ✔ | ✔ | ⚙ | ◐ | ✔ | Chủ sở hữu | Đánh dấu đã đọc / ẩn |
| `PrivacyNoticeAcknowledgements` | ✔ | ✔ | ✔ | — | — | Mọi người dùng (của mình); ADM liệt kê | Create = xác nhận; giữ làm bằng chứng |
| `RefreshTokens`, `PasswordResetTokens` | — | — | ⚙ | ⚙ | ⚙ | — | Nội bộ, không có API |

**List và Read dùng chung một pattern truy vấn; Create, Update và Delete là lệnh nghiệp vụ riêng**, không làm CRUD chung. Ma trận này quyết định endpoint nào được phép tồn tại.

### 7.1 Cách đọc khi thiết kế API

Entity có `C` là `⚙` → **không có endpoint tạo cho người dùng**; nó chỉ sinh ra từ import hoặc từ job. Entity có `U` là `◐` → endpoint update phải kiểm điều kiện ở cột Ghi chú **trước** khi ghi, và điều kiện đó thuộc handler, không thuộc controller.

---

## 8. Việc còn mở

| # | Việc | Vì sao |
| --- | --- | --- |
| 1 | Chốt với GVHD: ai gia hạn `Terms.BaselineDeadline` — Admin hay Program Manager? | UC-03 ngoại lệ 4a nói **PM**; `FR-ACD-01` và ma trận §7 nói **ADM**. Mâu thuẫn trong cùng tài liệu |
| 2 | Chốt với GVHD: ai mở và đóng lượt review, ai khoá đánh giá, đặc biệt ở Review 1/2 khi **không có Chủ tịch**? | Mở/đóng phiên hiện **không có FR nào phủ** — chỉ có trong state machine `ReviewSessions.Status` và UC-05. `FR-OBS-04` ghi actor là CNC, UC-05 ghi Chair. Xem đề xuất §8.1 |
| 3 | Chốt với GVHD: `ReviewerPolicy = AllNew` chỉ áp lên vai Reviewer, hay áp lên mọi vai trong hội đồng? | Ràng buộc cứng H7 của thuật toán xếp lịch |
| 4 | Hỏi GVHD: có cần vẽ đường nối riêng cho Secretary vào `UC-D25` không | §5 |
| 5 | Khi có màn hình đầu tiên: dựng bảng **Screen Authorization** cho Report 3 §3.1.3, mỗi actor ↔ một cột role | Hướng dẫn v1.3 §10 nói đây là thứ hội đồng kiểm nhiều nhất |

### 8.1 Đề xuất cho việc còn mở số 2

Bổ sung `FR-OBS-10` vào SRS §4.8, viết cho **cả ba mốc**:

> | `FR-OBS-10` | Open and close a review session, and lock the council's initial judgments. | CNC | Must | • Opening requires the team's submission to be `Sealed` and the user to be a member of that session's council<br>• At Committee 1.1 the Chair opens, locks and closes; at Review 1 and Review 2 any council member may, and the action is attributed to that member<br>• Locking sets `ReviewSessions.JudgmentLockedAt` and reveals Industry evidence (BR-31)<br>• Closing requires attendance recorded and judgments locked; a `Completed` session cannot be reopened |

Nếu nhận: SRS bump 0.7 → 0.8, tổng FR thành **89**, và primary actor của `UC-D24` đổi thành **Council Member (Chair at Committee 1.1)**.
