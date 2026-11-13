# TriAssess — Database Design (v3.8)

| | |
| --- | --- |
| Mã đề tài | FA26SE121 |
| Tài liệu | Database Design — physical data model và data dictionary (nền cho Report 4) |
| Phiên bản | **3.8** · 2026-10-21 |
| DBMS · ORM | SQL Server · EF Core 8 (`net8.0`) |
| Phạm vi | **70 bảng** · 11 nhóm |
| Nguồn yêu cầu | `triassess-srs-v1.0.md` **bản 1.1** (98 function, 42 BR, 28 NFR) · `api/` (trước là `triassess-api-v1.0.md` bản 1.3) · phiếu đăng ký v1.1 |
| Kế thừa | `docs/old/triassess-database-design-v3.7.md` (62 bảng) + delta ở SRS §3.2.14 |
| Đối chiếu code | Migration `InitialAuthSchema`, `RefreshTokenRevokedAtConcurrencyToken`, `PrivacyNoticeResearchConsent`, `UserLoginCountersConcurrencyTokens`, `PrivacyNoticeVersions` — **11 bảng** đã có thật trong database |
| Quy ước ngôn ngữ | Giải thích tiếng Việt; tên bảng, cột, giá trị enum để **tiếng Anh** — trùng đúng tên trong code và trong Report |

> **Đọc file này khi**: thêm entity, viết EF configuration, tạo migration, hoặc viết query cần biết khoá nghiệp vụ.
> Bảng nào cột **Hiện thực** ghi ✅ thì **migration là nguồn đúng** — nếu file này lệch migration, sửa file này.
> Bảng chưa hiện thực thì **file này là nguồn đúng** — nếu cần đổi khi code, ghi delta vào SRS §3.2.14 rồi sửa ở đây.

---

## 0. Quy ước

| Quy ước | Quyết định | Lý do |
| --- | --- | --- |
| Tên bảng | PascalCase, số nhiều (`Teams`, `ClaimResults`) | Mặc định của EF Core |
| Khoá chính | `Id int IDENTITY(1,1)` | Khoá clustered hẹp: 4 byte thay vì 16, và mọi index phụ đều mang theo nó |
| Id lộ ra ngoài | Id **tuần tự, đoán được**. Không id nào là bí mật: mọi endpoint kiểm **role và assignment** (`NFR-05`); endpoint Industry kiểm thêm `ReviewSessions.JudgmentLockedAt` (`BR-31`) | Rào chắn duy nhất là phân quyền, không phải độ khó đoán của id |
| Ngoại lệ khoá chính | Lookup seed (`Roles`, `MetricDefinitions`, `SystemSettings`, `DailySlotTemplates`, `ArtifactTypes`) dùng `int`/`tinyint` hoặc khoá tự nhiên; `AuditLogs` dùng `bigint IDENTITY`; bảng nối dùng khoá kép | Lookup được seed; audit log chỉ thêm và rất lớn |
| Khoá nghiệp vụ | Mọi bảng nghiệp vụ khai một **khoá nghiệp vụ**, ép bằng UNIQUE index | Là định danh ở ERD logic; chặn trùng khi import lại |
| Khoá ngoại | `<Entity>Id`; tham chiếu tới hồ sơ dùng tên miền (`StudentId`, `LecturerId`) — cả hai đều trỏ `UserId` của bảng hồ sơ | Tên cột nói luôn bảng đích |
| Enum | `nvarchar(30)` + `CHECK`, map bằng value conversion của EF Core | Đọc được ngay trong database; thêm giá trị chỉ sửa CHECK |
| Thời gian | `datetime2`, luôn **UTC**, tên cột kết thúc bằng `At` | Không phụ thuộc nơi deploy |
| Ngày | `date` chỉ cho mốc kỳ học | Không mang nghĩa giờ |
| Giá trị nhận định | `decimal(18,4)` cho mọi giá trị quan sát; Level: `Pass` = 2 · `NeedsRevision` = 1 · `Fail` = 0; YesNo: 1 / 0 | Một thuật toán so sánh (TRI-2) cho mọi kiểu nhận định |
| JSON | `nvarchar(max)` + `CHECK (ISJSON(col) = 1)` | Chỉ cho dữ liệu bán cấu trúc **không bao giờ truy vấn theo cột** |
| Cột audit | Bảng đánh dấu **[audit]** có thêm `CreatedAt`, `UpdatedAt` (`datetime2 NOT NULL`) — không lặp lại trong từng bảng | Ghi một lần ở đây |
| Tranh chấp đồng thời | Bảng mà API cho sửa kèm `If-Match` có cột `RowVersion rowversion` (API doc §1.8) | Người sau nhận `409 CONFLICT`, không ghi đè âm thầm |
| Xoá | **Không xoá cứng** dữ liệu đánh giá; dùng `Status` / `IsActive` / `DeletedAt` | Kiểm toán và truy vết (`NFR-13`) |
| Bất biến | Khung đã `Published`, phiếu baseline, bộ minh chứng đã `Sealed`, quyết định đã `Approved` **không bao giờ bị sửa**; thay đổi tạo phiên bản mới hoặc bản ghi mới | Mọi phán định truy về đúng đầu vào đã dùng |
| Lịch sử thay đổi | Mọi thay đổi trên bảng nghiệp vụ ghi vào `AuditLogs` bởi **EF Core interceptor** | Một cơ chế thay cho các bảng `*_History` |
| Status ↔ state machine | Mọi cột `Status` có state machine với giá trị **trùng đúng**, và **mọi chuyển trạng thái có một FR làm chủ** (SRS §3.1.6) | Yêu cầu của hướng dẫn v1.3 §9, §10 |
| Quy tắc *(app)* | Quy tắc trải nhiều bảng không ép được bằng SQL, đánh dấu *(app)*; **mỗi quy tắc một unit test** (checklist §14) | `NFR-17` |
| Bảng kỹ thuật | Đánh dấu **[technical]**: phục vụ vận hành (token, log, job); **không** đưa vào ERD logic | SRS §3.1.5 |

**Hệ quả của khoá số nguyên.** EF Core không có khoá trước `SaveChanges`, nên import và seed **ghép dòng theo khoá nghiệp vụ**, không theo `Id`: import Excel chèn cả đồ thị đối tượng trong **một** `SaveChanges` và không dùng `SqlBulkCopy` (bulk đi vòng qua audit interceptor — vi phạm `NFR-13`). `HasData` chỉ dùng cho lookup cố định (`Roles`, `DailySlotTemplates`, `ArtifactTypes`, `MetricDefinitions`); khung đánh giá, `ClaimDefinitions`, `ScoreComponents`, `OgaComponents` và `SystemSettings` được seed bởi **seeder runtime idempotent** tra theo khoá nghiệp vụ. Id không bao giờ được so giữa các môi trường; bộ dữ liệu nghiên cứu (`FR-RPT-05`) **không** xuất id thô (SRS §5.3 #12).

**Ký hiệu cột "Hiện thực"** ở §1: ✅ đã có trong migration · — chưa hiện thực. **Ký hiệu thay đổi**: 🆕 bảng mới ở v3.8 · ✏️ bảng có cột đổi ở v3.8.

---

## 1. Danh mục 70 bảng

| Nhóm | Module code (SRS §3.2) | Số bảng | Vai trò |
| --- | --- | --- | --- |
| 1 IAM | AUTH, USR | 7 | Ai là ai, vào được khu vực nào |
| 2 ACD | ACD | **9** | Kỳ, nhóm, GVHD, chuỗi mốc, thành phần hội đồng, tài liệu bắt buộc, clone kỳ |
| 3 REG | REG | 6 | Phiên bản phiếu đăng ký và baseline, tính năng, use case, demo workflow |
| 4 FWK | FWK | **5** | Nhận định, nguồn xác minh, ngưỡng, mức trần, ma trận điểm |
| 5 SCH | SCH | 10 | Slot, lịch rảnh, hội đồng, phòng, lượt review |
| 6 EVD | EVD | 4 | Tài liệu có tag và phiên bản; repository; niêm phong |
| 7 OBS | OBS, ACD | **8** | Mỗi nguồn ghi gì: đánh giá, đóng góp, lỗi demo, OGA, điểm danh, biên bản, điểm bảo vệ |
| 8 AI | AI | 3 | Lần chạy AI, kết quả AI theo nhận định, phát hiện của AI |
| 9 ANL | ANL | 5 | Commit, pull request, snapshot, metric |
| 10 TRI | TRI, RPT | **8** | Kết quả nhận định, quyết định, chữ ký, kết luận từng sinh viên, mục cần xử lý, điểm tổng hợp, chuyển Council 2, file sinh ra |
| 11 SYS | USR, RPT | **5** | Audit log, thông báo, cấu hình, phiên bản và xác nhận thông báo xử lý dữ liệu |
| | | **70** | |

**Cột Hiện thực**: ✅ = bảng và phần nghiệp vụ của nó đã có · 🟡 = **bảng đã migrate nhưng module sở hữu nó chưa làm** — bảng được tạo sớm vì một module khác cần nó làm khoá ngoại hoặc cần đọc nó; chưa có endpoint nào của module sở hữu. · — = chưa có.

| # | Bảng | Nhóm | Loại | Hiện thực | v3.8 |
| --- | --- | --- | --- | --- | --- |
| 1 | `Users` | IAM | nghiệp vụ [audit] | ✅ | |
| 2 | `Roles` | IAM | lookup | ✅ | |
| 3 | `UserRoles` | IAM | nối | ✅ | |
| 4 | `RefreshTokens` | IAM | [technical] | ✅ | |
| 5 | `PasswordResetTokens` | IAM | [technical] | ✅ | |
| 6 | `Students` | IAM | nghiệp vụ [audit] | ✅ | |
| 7 | `Lecturers` | IAM | nghiệp vụ [audit] | ✅ | |
| 8 | `Terms` | ACD | nghiệp vụ [audit] | ✅ | ✏️ `AiEnabled` |
| 9 | `ImportBatches` | ACD | [technical] | ✅ | |
| 10 | `Teams` | ACD | nghiệp vụ [audit] | ✅ | |
| 11 | `TeamMembers` | ACD | nối | ✅ | |
| 12 | `TeamSupervisors` | ACD | nối | ✅ | |
| 13 | `AssessmentRounds` | ACD | nghiệp vụ [audit] | ✅ | ✏️ 5 loại mốc, `OutcomeMode`, `SourceRoundId`, `FrameworkId` null được |
| 14 | `RoundCouncilRoles` | ACD | cấu hình | ✅ | |
| 15 | `RoundRequiredArtifactTypes` | ACD | cấu hình | ✅ | 🆕 |
| 16 | `TermClones` | ACD | [technical] | ✅ | 🆕 |
| 17 | `RegistrationFormVersions` | REG | nghiệp vụ [audit] | ✅ | |
| 18 | `RegistrationFormChanges` | REG | nghiệp vụ | ✅ | |
| 19 | `RegisteredFeatures` | REG | nghiệp vụ [audit] | ✅ | |
| 20 | `UseCases` | REG | nghiệp vụ [audit] | ✅ | |
| 21 | `DemoWorkflows` | REG | nghiệp vụ [audit] | ✅ | |
| 22 | `DemoWorkflowUseCases` | REG | nối | ✅ | |
| 23 | `AssessmentFrameworks` | FWK | nghiệp vụ [audit] | ✅ | ✏️ `SupersedesFrameworkId`, `PassScoreThreshold`, `PublishedByUserId` |
| 24 | `ClaimDefinitions` | FWK | nghiệp vụ [audit] | ✅ | |
| 25 | `ClaimSources` | FWK | cấu hình | ✅ | |
| 26 | `ClaimStandardRefs` | FWK | cấu hình | ✅ | |
| 27 | `ScoreComponents` | FWK | cấu hình [audit] | ✅ | 🆕 |
| 28 | `DailySlotTemplates` | SCH | [technical] lookup | ✅ | |
| 29 | `TimeSlots` | SCH | nghiệp vụ | ✅ | |
| 30 | `Rooms` | SCH | nghiệp vụ [audit] | ✅ | |
| 31 | `LecturerAvailabilities` | SCH | nối | ✅ | |
| 32 | `TeamAvailabilities` | SCH | nối | ✅ | |
| 33 | `ScheduleRuns` | SCH | [technical] | ✅ | ✏️ `ProposedPlan`, `AppliedAt` |
| 34 | `Councils` | SCH | nghiệp vụ [audit] | ✅ | |
| 35 | `CouncilMembers` | SCH | nối | ✅ | |
| 36 | `CouncilSlots` | SCH | nghiệp vụ [audit] | ✅ | |
| 37 | `ReviewSessions` | SCH | nghiệp vụ [audit] | ✅ | |
| 38 | `ArtifactTypes` | EVD | lookup [audit] | ✅ | |
| 39 | `Submissions` | EVD | nghiệp vụ [audit] | ✅ | ✏️ `IsIncomplete` |
| 40 | `SubmissionArtifacts` | EVD | nghiệp vụ | ✅ | |
| 41 | `TeamRepositories` | EVD | nghiệp vụ [audit] | ✅ | |
| 42 | `ClaimObservations` | OBS | nghiệp vụ [audit] | — | ✏️ `RowVersion` |
| 43 | `ContributionDeclarations` | OBS | nghiệp vụ [audit] | — | |
| 44 | `DemoIssues` | OBS | nghiệp vụ [audit] | — | |
| 45 | `OgaComponents` | OBS | cấu hình [audit] | ✅ | |
| 46 | `OgaScores` | OBS | nghiệp vụ [audit] | 🟡 | |
| 47 | `AttendanceRecords` | OBS | nghiệp vụ | — | |
| 48 | `SessionMinuteEntries` | OBS | nghiệp vụ | — | 🆕 |
| 49 | `DefenseScores` | OBS | nghiệp vụ [audit] | — | 🆕 |
| 50 | `AiAssessmentRuns` | AI | nghiệp vụ | — | |
| 51 | `AiClaimResults` | AI | nghiệp vụ | — | |
| 52 | `AiFindings` | AI | nghiệp vụ | — | |
| 53 | `MetricDefinitions` | ANL | lookup | — | |
| 54 | `RepoCommits` | ANL | dữ liệu ngoài | — | |
| 55 | `RepoPullRequests` | ANL | dữ liệu ngoài | — | |
| 56 | `AnalyticsSnapshots` | ANL | nghiệp vụ | — | |
| 57 | `MetricValues` | ANL | nghiệp vụ | — | |
| 58 | `ClaimResults` | TRI | nghiệp vụ [audit] | — | |
| 59 | `MilestoneDecisions` | TRI | nghiệp vụ [audit] | — | ✏️ `FrameworkId`, `FrameworkVersion`, `RowVersion` |
| 60 | `DecisionApprovals` | TRI | nối | — | |
| 61 | `DecisionStudentOutcomes` | TRI | nghiệp vụ [audit] | — | ✏️ `TotalScore`, `ScoreFormulaVersion` |
| 62 | `ActionItems` | TRI | nghiệp vụ [audit] | — | |
| 63 | `DefenseScoreAggregates` | TRI | dẫn xuất | — | 🆕 |
| 64 | `MilestoneCarryOvers` | TRI | nghiệp vụ [audit] | — | 🆕 |
| 65 | `GeneratedReports` | TRI | [technical] | ✅ | ✏️ trạng thái job · migrate sớm ở `UsrPermissionReport` cho `FR-USR-06` |
| 66 | `AuditLogs` | SYS | [technical] | ✅ | |
| 67 | `Notifications` | SYS | [technical] | — | |
| 68 | `SystemSettings` | SYS | [technical] | ✅ | *(code có thêm `IsRequired`)* |
| 69 | `PrivacyNoticeAcknowledgements` | SYS | [technical] | ✅ | ✏️ `ResearchConsent`; `NoticeVersion` thành `int` FK |
| 70 | `PrivacyNoticeVersions` | SYS | [technical] | ✅ | 🆕 |

### Ý tưởng cốt lõi trong dữ liệu

```text
ClaimDefinitions ──► ClaimSources              (nguồn nào xác minh nhận định, công cụ đo thế nào)
       │
       ▼
ClaimObservations  (một dòng cho mỗi nhóm × mốc × nhận định × [sinh viên] × nguồn)
   Internal  ◄── nhóm khai, GVHD xác nhận (UseCases, ContributionDeclarations, OgaScores, đánh giá)
   External  ◄── hội đồng quan sát (đánh giá, DemoIssues, AttendanceRecords, kết quả demo)
   Industry  ◄── công cụ (MetricValues qua AnalyticsSnapshots, AiClaimResults qua AiAssessmentRuns, quy tắc hệ thống)
       │
       ▼
ClaimResults       (đồng thuận: SingleSource / Consistent / Conflict → Resolved; phán định so với ngưỡng)
       │
       ▼
MilestoneDecisions ── OutcomeMode = None          → biên bản + ActionItems         (Review 1, 2)
                   ── OutcomeMode = ClaimCeiling  → kết luận = mức trần xấu nhất   (Council 1.1)
                   ── OutcomeMode = ScoreMatrix   → DefenseScores → DefenseScoreAggregates → bảng điểm (Council 1.2, 2)
                   ──► DecisionApprovals, DecisionStudentOutcomes, ActionItems, MilestoneCarryOvers
```

Từ một quyết định truy ngược được về nhận định, giá trị từng nguồn, **ai ghi**, lý do AI kèm vị trí minh chứng, commit mà metric được đo, và **phiên bản khung đã dùng** — trong ≤ 3 lần bấm (`NFR-14`).

---

## 2. IAM — Identity & access

### 2.1 `Users` [audit] ✅ ✏️

Tài khoản đăng nhập; **không giữ dữ liệu nghiệp vụ**. Đăng nhập Google OAuth; mật khẩu dự phòng tuỳ chọn. · Phục vụ: `FR-AUTH-01`…`06`, `FR-USR-01`, `BR-15`, `BR-20`
Khoá nghiệp vụ: `Email`

| Cột | Kiểu | Ràng buộc | Ý nghĩa |
| --- | --- | --- | --- |
| Id | int | PK, IDENTITY | |
| Email | nvarchar(256) | NOT NULL, `UX_Users_Email` | Email Google Workspace; khoá khớp khi import. **Không sửa được qua API** |
| GoogleSubjectId | nvarchar(64) | NULL, `UX_Users_GoogleSubjectId` (lọc `IS NOT NULL`) | `sub` của Google, lưu ở lần đăng nhập đầu; các lần sau **khớp theo cột này, không theo email** |
| FullName | nvarchar(150) | NOT NULL | |
| PasswordHash | nvarchar(255) | NULL | NULL = chưa đặt mật khẩu dự phòng; hash bằng `PasswordHasher<T>` (`NFR-06`) |
| PasswordSetAt | datetime2 | NULL | |
| FailedLoginCount | int | NOT NULL, default 0, **concurrency token** | Số lần sai mật khẩu liên tiếp. Concurrency token để các lần sai song song không ghi đè mất nhau (`NFR-06`, migration `UserLoginCountersConcurrencyTokens`) |
| LockoutEndAt | datetime2 | NULL, **concurrency token** | Khoá tạm 15 phút sau 5 lần sai |
| IsActive | bit | NOT NULL, default 1 | Vô hiệu hoá thay vì xoá |
| LastLoginAt | datetime2 | NULL | |

*(app)* Luôn còn ít nhất một Admin đang hoạt động — kiểm và ghi trong **một transaction** (`FR-USR-01`); vô hiệu hoá thì thu hồi mọi refresh token. Hồ sơ (họ tên) chỉ đổi qua import lại — không có endpoint sửa, nên bảng này **không** cần `RowVersion`: cột đó sẽ đổi ở mỗi lần đăng nhập và làm mọi lần sửa của ADM nhận `409` vô cớ.

### 2.2 `Roles` ✅

Bốn role tài khoản cố định, seed bằng `HasData`. · Phục vụ: `FR-USR-01`, `BR-01`
Khoá nghiệp vụ: `Name`

| Cột | Kiểu | Ràng buộc | Ý nghĩa |
| --- | --- | --- | --- |
| Id | int | PK (không IDENTITY) | 1 `Admin` · 2 `ProgramManager` · 3 `Lecturer` · 4 `Student` |
| Name | nvarchar(30) | NOT NULL, `UX_Roles_Name` | Dùng trong `[Authorize(Roles = ...)]` |

### 2.3 `UserRoles` ✅

Gán role tài khoản; nhiều–nhiều vì một PM thường cũng là Lecturer. · Phục vụ: `FR-USR-01`
Khoá nghiệp vụ: `UserId`, `RoleId`

| Cột | Kiểu | Ràng buộc | Ý nghĩa |
| --- | --- | --- | --- |
| UserId | int | PK, FK → `Users` (cascade) | |
| RoleId | int | PK, FK → `Roles` (restrict) | |
| AssignedAt | datetime2 | NOT NULL | |

*(app)* `Lecturer` và `Student` không cùng tồn tại trên một tài khoản (API §4.1).

### 2.4 `RefreshTokens` [technical] ✅

Refresh token xoay vòng của phiên JWT. · Phục vụ: `FR-AUTH-02`, `NFR-06`

| Cột | Kiểu | Ràng buộc | Ý nghĩa |
| --- | --- | --- | --- |
| Id | int | PK, IDENTITY | |
| UserId | int | NOT NULL, FK → `Users` (cascade) | |
| TokenHash | char(64) | NOT NULL, `UX_RefreshTokens_TokenHash` | SHA-256 của token; **chuỗi thô không bao giờ được lưu** |
| ExpiresAt | datetime2 | NOT NULL | 7 ngày sau khi phát |
| CreatedAt | datetime2 | NOT NULL | |
| RevokedAt | datetime2 | NULL, **concurrency token** | Đặt khi đăng xuất hoặc xoay vòng. Là concurrency token (migration `RefreshTokenRevokedAtConcurrencyToken`) để hai request refresh song song không cùng xoay một token |
| ReplacedByTokenId | int | NULL, FK → `RefreshTokens` (restrict) | Token mới thay nó; token đã có giá trị này mà còn được gửi lên → **thu hồi cả chuỗi** |

Index: `IX_RefreshTokens_UserId_RevokedAt` (UserId, RevokedAt) · (ReplacedByTokenId).

### 2.5 `PasswordResetTokens` [technical] ✅

Link đặt lại mật khẩu, dùng một lần. · Phục vụ: `FR-AUTH-05`

| Cột | Kiểu | Ràng buộc | Ý nghĩa |
| --- | --- | --- | --- |
| Id | int | PK, IDENTITY | |
| UserId | int | NOT NULL, FK → `Users` (cascade) | |
| TokenHash | char(64) | NOT NULL, `UX_PasswordResetTokens_TokenHash` | SHA-256 của token gửi qua email |
| ExpiresAt | datetime2 | NOT NULL | 30 phút sau khi tạo |
| UsedAt | datetime2 | NULL | Đặt khi dùng; không dùng lại được |
| CreatedAt | datetime2 | NOT NULL | |

Index: `IX_PasswordResetTokens_UserId_CreatedAt` — đếm hạn mức 5 lần / giờ / email.

### 2.6 `Students` [audit] ✅

Hồ sơ sinh viên, 1–1 với `Users`. · Phục vụ: `FR-ACD-02`, `FR-USR-04`, `FR-ANL-01`
Khoá nghiệp vụ: `StudentCode`

| Cột | Kiểu | Ràng buộc | Ý nghĩa |
| --- | --- | --- | --- |
| UserId | int | PK, FK → `Users` (cascade) | Khoá chính dùng chung |
| StudentCode | nvarchar(20) | NOT NULL, `UX_Students_StudentCode` | Ví dụ `SE184279` |
| Major | nvarchar(50) | NULL | |
| Cohort | nvarchar(10) | NULL | Ví dụ `K18` |
| GitHubUsername | nvarchar(100) | NULL, `UX_Students_GitHubUsername` (lọc `IS NOT NULL`) | Quy commit và PR cho sinh viên; **duy nhất toàn hệ thống** (`FR-USR-04`). **Lưu chữ thường** — GitHub không phân biệt hoa thường, và nhờ vậy unique index ép trùng đúng trên cả SQL Server lẫn SQLite |

*(app)* Không đổi `GitHubUsername` sau khi bộ minh chứng của nhóm đã niêm phong (`423 LOCKED`, API §4.1).

### 2.7 `Lecturers` [audit] ✅

Hồ sơ giảng viên, 1–1 với `Users`. Supervisor, reviewer, chair, secretary là **assignment**, không phải hồ sơ (`BR-01`). · Phục vụ: `FR-ACD-06`, `FR-SCH-03`
Khoá nghiệp vụ: `LecturerCode`

| Cột | Kiểu | Ràng buộc | Ý nghĩa |
| --- | --- | --- | --- |
| UserId | int | PK, FK → `Users` (cascade) | |
| LecturerCode | nvarchar(20) | NOT NULL, `UX_Lecturers_LecturerCode` | |
| Department | nvarchar(100) | NULL | |

---

## 3. ACD — Academic setup

### 3.1 `Terms` [audit] ✏️

Một kỳ đồ án. · Phục vụ: `FR-ACD-01`, `FR-REG-05`, `FR-AI-05`
Khoá nghiệp vụ: `Code`

| Cột | Kiểu | Ràng buộc | Ý nghĩa |
| --- | --- | --- | --- |
| Id | int | PK | |
| Code | nvarchar(10) | NOT NULL, UNIQUE | Ví dụ `FA26` |
| Name | nvarchar(100) | NOT NULL | |
| StartDate | date | NOT NULL | |
| EndDate | date | NOT NULL, CHECK `> StartDate` | |
| BaselineDeadline | datetime2 | NULL | Hạn chốt baseline phiếu đăng ký (cuối tuần 6, `BR-25`). **PM** đặt và gia hạn (SRS §5.3 #7 đã chốt) |
| AiEnabled | bit | NOT NULL, default 1 | 🆕 Bật/tắt AI **theo kỳ** (`FR-AI-05`, `BR-34`); chỉ `Admin` sửa. Khởi tạo từ setting `ai.enabled` khi tạo kỳ |
| Status | nvarchar(30) | NOT NULL | `Upcoming` · `Active` · `Closed` |

### 3.2 `ImportBatches` [technical]

Một lần import Excel: danh sách nhóm của kỳ hoặc danh sách giảng viên. · Phục vụ: `FR-ACD-02`, `FR-ACD-06`, `BR-20`

| Cột | Kiểu | Ràng buộc | Ý nghĩa |
| --- | --- | --- | --- |
| Id | int | PK | |
| ImportType | nvarchar(30) | NOT NULL | `TeamList` · `LecturerList` |
| TermId | int | NULL, FK → `Terms` | Bắt buộc với `TeamList` |
| FileName | nvarchar(255) | NOT NULL | |
| StorageKey | nvarchar(500) | NOT NULL | File gốc giữ lại để đối chiếu khi tranh chấp |
| ImportedByUserId | int | NOT NULL, FK → `Users` | |
| Status | nvarchar(30) | NOT NULL | `Processing` · `Completed` · `Failed` |
| TotalRows | int | NOT NULL | |
| SucceededRows | int | NOT NULL | |
| FailedRows | int | NOT NULL | |
| ErrorDetails | nvarchar(max) | NULL, JSON | Số dòng và lý do của từng dòng lỗi |
| CreatedAt | datetime2 | NOT NULL | |
| CompletedAt | datetime2 | NULL | |

CHECK: `ImportType = 'LecturerList' OR TermId IS NOT NULL`.

### 3.3 `Teams` [audit]

Một đề tài đã đăng ký và nhóm của nó (1–1 trong một kỳ). · Phục vụ: `FR-ACD-02`, `FR-ACD-03`, `FR-ACD-05`
Khoá nghiệp vụ: `TermId`, `ProjectCode`

| Cột | Kiểu | Ràng buộc | Ý nghĩa |
| --- | --- | --- | --- |
| Id | int | PK | |
| TermId | int | NOT NULL, FK → `Terms` | |
| ProjectCode | nvarchar(20) | NOT NULL | Ví dụ `FA26SE121` |
| NameEn | nvarchar(300) | NOT NULL | |
| NameVi | nvarchar(300) | NULL | |
| Description | nvarchar(max) | NULL | Leader sửa được (`FR-ACD-05`) |
| Status | nvarchar(30) | NOT NULL | `Active` · `Suspended` · `Completed` — nhóm `Suspended` không được xếp lịch |
| ImportBatchId | int | NULL, FK → `ImportBatches` | Lần import đã tạo nhóm |

Index: UNIQUE (TermId, ProjectCode).

### 3.4 `TeamMembers`

Thành viên nhóm và leader — nguồn của assignment Student Leader / Member. · Phục vụ: `FR-ACD-02`, `BR-05`
Khoá nghiệp vụ: `TeamId`, `StudentId`

| Cột | Kiểu | Ràng buộc | Ý nghĩa |
| --- | --- | --- | --- |
| TeamId | int | PK, FK → `Teams` | |
| StudentId | int | PK, FK → `Students` | |
| IsLeader | bit | NOT NULL, default 0 | |
| JoinedAt | datetime2 | NOT NULL | |

Index: UNIQUE (TeamId) WHERE IsLeader = 1. *(app)* Một sinh viên thuộc **một** nhóm mỗi kỳ; mỗi nhóm **đúng một** leader.

### 3.5 `TeamSupervisors`

Phân công GVHD — nguồn con người của trụ **Internal**. · Phục vụ: `BR-01`, `BR-02`, `BR-13`
Khoá nghiệp vụ: `TeamId`, `LecturerId`

| Cột | Kiểu | Ràng buộc | Ý nghĩa |
| --- | --- | --- | --- |
| TeamId | int | PK, FK → `Teams` | |
| LecturerId | int | PK, FK → `Lecturers` | |
| IsPrimary | bit | NOT NULL | |

Index: UNIQUE (TeamId) WHERE IsPrimary = 1. *(app)* Tối đa 2 GVHD mỗi nhóm (`BR-13`).

### 3.6 `AssessmentRounds` [audit] ✏️

Một mốc đánh giá của một kỳ. `MilestoneType` nói mốc **đánh giá cái gì**; `OutcomeMode` nói mốc **ra kết quả bằng cách nào** (SRS §4.1). · Phục vụ: `FR-ACD-04`, `FR-ACD-08`, `FR-ACD-09`, `BR-04`, `BR-12`, `BR-27`
Khoá nghiệp vụ: `TermId`, `Sequence`

| Cột | Kiểu | Ràng buộc | Ý nghĩa |
| --- | --- | --- | --- |
| Id | int | PK | |
| TermId | int | NOT NULL, FK → `Terms` | |
| MilestoneType | nvarchar(30) | NOT NULL, CHECK 5 giá trị | `ScopeReview` (Review 1) · `DesignReview` (Review 2) · `EligibilityCommittee` (Council 1.1) · 🆕 `DefenseCommittee` (Council 1.2) · 🆕 `SecondDefense` (Council 2) |
| OutcomeMode | nvarchar(30) | NOT NULL | 🆕 `None` · `ClaimCeiling` · `ScoreMatrix` — thứ handler đọc, **không** rẽ nhánh theo `MilestoneType` |
| Name | nvarchar(100) | NOT NULL | |
| Sequence | int | NOT NULL | Thứ tự trong chuỗi mốc của kỳ |
| FrameworkId | int | **NULL**, FK → `AssessmentFrameworks` | ✏️ Null **khi và chỉ khi** `SecondDefense`. *(app)* Khung `Published`, cùng `MilestoneType` |
| SourceRoundId | int | NULL, FK → `AssessmentRounds` | 🆕 Chỉ `SecondDefense`: mốc nguồn **mặc định**, cùng kỳ ⚠ (SRS §5.3 #23) |
| SlotRegistrationDeadline | datetime2 | **NULL** | ✏️ Hạn chung đăng ký slot (`BR-04`). Null được vì clone kỳ để trống mọi cột thời gian (`FR-ACD-09`); bắt buộc trước `Draft → SlotRegistration` (`FR-ACD-08`) |
| FinalizeCutoffHours | int | NOT NULL, default 0 | `LockAt` = 00:00 (UTC+7) ngày review trừ giá trị này |
| RequiredTeamSlots | int | NOT NULL, default 10 | Số slot đúng mà mỗi nhóm phải chọn (`BR-04`) |
| TeamsPerCouncilSlot | int | NOT NULL, default 3 | Số nhóm một hội đồng chấm trong một slot (`BR-11`) |
| MaxSessionsPerLecturer | int | NULL | Trần khối lượng khi xếp lịch (`H8`) |
| ReviewerPolicy | nvarchar(30) | NOT NULL | `Free` · `KeepAtLeastOne` · `AllNew` — chỉ áp vai `Reviewer` (`BR-12`) |
| DecisionPublishHours | int | NOT NULL, default 48 | Hạn công bố quyết định sau buổi (`BR-29`) |
| Status | nvarchar(30) | NOT NULL | `Draft` · `SlotRegistration` · `Scheduling` · `Submission` · `Reviewing` · `Closed` — chủ: `FR-ACD-08`; `Scheduling → Submission` do `FR-SCH-10` (công bố lịch) |

Index: UNIQUE (TermId, Sequence).
CHECK: `(MilestoneType = 'SecondDefense' AND FrameworkId IS NULL AND SourceRoundId IS NOT NULL) OR (MilestoneType <> 'SecondDefense' AND FrameworkId IS NOT NULL AND SourceRoundId IS NULL)`.
*(app)* `SourceRoundId` trỏ mốc cùng `TermId`; khi clone thì **ánh xạ lại** sang mốc tương ứng của kỳ đích.

Cấu hình mặc định Fall 2026 (SRS §4.2) — **là dữ liệu**, đổi không cần deploy (`NFR-21`):

| Mốc | `MilestoneType` | `OutcomeMode` | Thành phần hội đồng | `ReviewerPolicy` |
| --- | --- | --- | --- | --- |
| Review 1 | `ScopeReview` | `None` | 2 × Reviewer | `Free` |
| Review 2 | `DesignReview` | `None` | 2 × Reviewer | `KeepAtLeastOne` |
| Council 1.1 | `EligibilityCommittee` | `ClaimCeiling` | Chair, Reviewer, Secretary | `AllNew` |
| Council 1.2 ⚠ | `DefenseCommittee` | `ScoreMatrix` | Chair, Reviewer, Secretary | `Free` |
| Council 2 ⚠ | `SecondDefense` | `ScoreMatrix` ⚠ #23 | Chair, Reviewer, Secretary | `KeepAtLeastOne` |

⚠ Đề xuất của nhóm, chờ GVHD (SRS §5.3 #1, #23).

### 3.7 `RoundCouncilRoles`

Thành phần hội đồng của một mốc — hiện thực *"hội đồng động"* của Review 1. · Phục vụ: `FR-ACD-04`, `FR-SCH-05`, `FR-SCH-13`, `BR-09`
Khoá nghiệp vụ: `RoundId`, `CouncilRole`

| Cột | Kiểu | Ràng buộc | Ý nghĩa |
| --- | --- | --- | --- |
| RoundId | int | PK, FK → `AssessmentRounds` | |
| CouncilRole | nvarchar(30) | PK | `Chair` · `Reviewer` · `Secretary` |
| MemberCount | int | NOT NULL, CHECK ≥ 1 | Ví dụ 2 phản biện |

### 3.8 `RoundRequiredArtifactTypes` 🆕

Tài liệu bắt buộc của một mốc. Phiếu v1.1: *"each milestone declares its type, order, **required documents**, council roles, deadlines and one version of the assessment framework"*. Thay quyết định *"no required tags per milestone"* của v3.1. · Phục vụ: `FR-ACD-04`, `FR-ACD-09`, `FR-EVD-04`, `FR-EVD-05`
Khoá nghiệp vụ: `RoundId`, `ArtifactTypeCode`

| Cột | Kiểu | Ràng buộc | Ý nghĩa |
| --- | --- | --- | --- |
| RoundId | int | PK, FK → `AssessmentRounds` | |
| ArtifactTypeCode | nvarchar(20) | PK, FK → `ArtifactTypes` | *(app)* Tag đang `IsActive = 1` lúc cấu hình |

*(app)* Sửa được khi mốc `Draft`/`SlotRegistration`. Thiếu tag nào ở `LockAt` → `Submissions.IsIncomplete = 1`. Seed đề xuất ở SRS §4.2 ⚠ #22.

### 3.9 `TermClones` [technical] 🆕

Một lần clone chuỗi mốc từ kỳ trước. · Phục vụ: `FR-ACD-09`, `NFR-21`
Khoá nghiệp vụ: `TargetTermId`

| Cột | Kiểu | Ràng buộc | Ý nghĩa |
| --- | --- | --- | --- |
| Id | int | PK | |
| SourceTermId | int | NOT NULL, FK → `Terms` | |
| TargetTermId | int | NOT NULL, FK → `Terms`, UNIQUE | Kỳ đích phải **chưa có mốc** nên mỗi kỳ được clone vào tối đa một lần |
| FrameworkStrategy | nvarchar(30) | NOT NULL | `KeepVersion` (giữ đúng phiên bản khung) · `LatestPublished` (trỏ phiên bản mới nhất đã `Published` cùng `MilestoneType`) |
| CreatedRoundIds | nvarchar(max) | NOT NULL, JSON | Danh sách id mốc đã tạo |
| ClonedByUserId | int | NOT NULL, FK → `Users` | |
| ClonedAt | datetime2 | NOT NULL | |

CHECK: `SourceTermId <> TargetTermId`.
*(app)* Clone **có**: `AssessmentRounds` (loại, thứ tự, `OutcomeMode`, các tham số), `RoundCouncilRoles`, `RoundRequiredArtifactTypes`, tham chiếu khung. Clone **không có**: ngày và hạn, `TimeSlots`, lịch rảnh, hội đồng, nhóm, kết quả. Mọi mốc mới ở `Draft`.

---

## 4. REG — Scope & traceability

Phiếu đăng ký là gốc của chuỗi truy vết mà hội đồng kiểm: **tính năng → use case → demo workflow → kết quả demo** (hướng dẫn v1.3 §01, §10).

### 4.1 `RegistrationFormVersions` [audit]

Các phiên bản phiếu đăng ký của một nhóm (v1.0 gốc, v1.1, v1.2 … baseline). · Phục vụ: `FR-REG-01`…`05`, `BR-25`
Khoá nghiệp vụ: `TeamId`, `VersionLabel`

| Cột | Kiểu | Ràng buộc | Ý nghĩa |
| --- | --- | --- | --- |
| Id | int | PK | |
| TeamId | int | NOT NULL, FK → `Teams` | |
| VersionLabel | nvarchar(10) | NOT NULL | `1.0`, `1.1`, `1.2` … |
| Sequence | int | NOT NULL | Thứ tự; v1.0 là 1 |
| Status | nvarchar(30) | NOT NULL | `Draft` · `Submitted` · `Approved` · `Baseline` |
| FileName | nvarchar(255) | NULL | File đã tải (.docx hoặc .pdf) |
| StorageKey | nvarchar(500) | NULL | |
| Sha256 | char(64) | NULL | Toàn vẹn file (`NFR-12`) |
| SubmittedAt | datetime2 | NULL | Leader gửi GVHD |
| ApprovedByLecturerId | int | NULL, FK → `Lecturers` | GVHD |
| ApprovedAt | datetime2 | NULL | |
| ReturnComment | nvarchar(2000) | NULL | 🆕 Bắt buộc khi GVHD trả lại (`FR-REG-04`) |
| BaselineAt | datetime2 | NULL | Đặt khi chốt baseline |

Index: UNIQUE (TeamId, VersionLabel) · UNIQUE (TeamId, Sequence) · UNIQUE (TeamId) WHERE Status = 'Baseline'.
*(app)* v1.0 do PM hoặc GVHD tạo thẳng ở `Approved` và **không bao giờ sửa**; phiên bản mới chép tính năng của bản trước; **không tạo phiên bản sau baseline**; baseline chỉ trước `Terms.BaselineDeadline` (`BR-25`).

> `ReturnComment` là cột mới của v3.8: `FR-REG-04` bắt buộc có nhận xét khi trả lại, nhưng v3.7 không có chỗ lưu — audit log chỉ giữ giá trị cũ/mới, không giữ lời giải thích. Cùng lý do với `ReviewSessions.CancellationReason` ở v3.4.

### 4.2 `RegistrationFormChanges`

Record of Changes của một phiên bản, theo quy ước A/M/D của Nhà trường. · Phục vụ: `FR-REG-02`, `BR-25`
Khoá nghiệp vụ: `FormVersionId`, `Sequence`

| Cột | Kiểu | Ràng buộc | Ý nghĩa |
| --- | --- | --- | --- |
| Id | int | PK | |
| FormVersionId | int | NOT NULL, FK → `RegistrationFormVersions` | |
| Sequence | int | NOT NULL | Thứ tự trong phiên bản |
| ChangeType | nvarchar(30) | NOT NULL | `Added` · `Modified` · `Deleted` |
| Description | nvarchar(1000) | NOT NULL | Một thay đổi phạm vi có nghĩa |
| ReasonActionItemId | int | NULL, FK → `ActionItems` | Mục cần xử lý của Review 1 gây ra thay đổi — trả lời *"góp ý nào dẫn tới thay đổi nào"* |
| Reference | nvarchar(200) | NULL | Căn cứ dạng chữ khi không từ action item |

CHECK: `ReasonActionItemId IS NOT NULL OR Reference IS NOT NULL`.

### 4.3 `RegisteredFeatures` [audit]

Tính năng trong một phiên bản phiếu. Tính năng của bản **baseline** là phạm vi chính thức. · Phục vụ: `FR-REG-02`, `FR-REG-10`
Khoá nghiệp vụ: `FormVersionId`, `Code`

| Cột | Kiểu | Ràng buộc | Ý nghĩa |
| --- | --- | --- | --- |
| Id | int | PK | |
| FormVersionId | int | NOT NULL, FK → `RegistrationFormVersions` | |
| Code | nvarchar(20) | NOT NULL | Ví dụ `FR-07` |
| Title | nvarchar(300) | NOT NULL | Viết theo hành vi của actor |
| ActorName | nvarchar(100) | NOT NULL | |
| Priority | nvarchar(30) | NOT NULL | `Must` · `Should` · `Nice` |
| IsOutOfScope | bit | NOT NULL, default 0 | Mục ngoài phạm vi được khai rõ |

Index: UNIQUE (FormVersionId, Code).

### 4.4 `UseCases` [audit]

Sổ use case của nhóm (Report 3) cùng ba nguồn của trạng thái hoàn thành. · Phục vụ: `FR-REG-06`, `FR-REG-07`, `FR-OBS-05`, `FR-AI-02`, `BR-33`
Khoá nghiệp vụ: `TeamId`, `Code`

| Cột | Kiểu | Ràng buộc | Ý nghĩa |
| --- | --- | --- | --- |
| Id | int | PK | |
| TeamId | int | NOT NULL, FK → `Teams` | |
| Code | nvarchar(20) | NOT NULL | Ví dụ `UC-12` |
| Name | nvarchar(300) | NOT NULL | Động từ + tân ngữ |
| FeatureId | int | NULL, FK → `RegisteredFeatures` | *(app)* Tính năng của bản baseline khi đã có baseline |
| RegisteredInReport3 | bit | NOT NULL | Tính vào mẫu số của `B1` |
| TransactionCount | int | NOT NULL, CHECK ≥ 1 | Nhóm khai; `B2` đếm use case 3–7 transaction |
| TeamStatus | nvarchar(30) | NOT NULL | `NotStarted` · `InProgress` · `Completed` · `Dropped` — nguồn **Internal** |
| ChangeNote | nvarchar(1000) | NULL | *(app)* Bắt buộc khi `Dropped` hoặc đổi so với Report 3 |
| SupervisorConfirmedAt | datetime2 | NULL | GVHD xác nhận; **xoá khi `TeamStatus` đổi** (`FR-REG-07`) |
| DemoResult | nvarchar(30) | NOT NULL, default `NotDemoed` | `NotDemoed` · `Passed` · `Failed` — nguồn **External** |
| DemoTransactionsVerified | bit | NULL | Hội đồng đã kiểm số transaction đã khai (3 use case ngẫu nhiên) |
| AiCodeEvidence | nvarchar(30) | NOT NULL, default `Unknown` | `Unknown` · `Found` · `NotFound` — nguồn **Industry** |
| AiRunId | int | NULL, FK → `AiAssessmentRuns` | Lần chạy đã sinh `AiCodeEvidence` |

Index: UNIQUE (TeamId, Code). *(app)* Sửa được tới khi bộ minh chứng của mốc `EligibilityCommittee` bị niêm phong (`FR-REG-06`).

### 4.5 `DemoWorkflows` [audit]

Demo workflow đăng ký ở Review 2, demo ở các mốc binding. · Phục vụ: `FR-REG-08`, `FR-REG-09`, `FR-OBS-05`, `BR-26`
Khoá nghiệp vụ: `TeamId`, `Code`

| Cột | Kiểu | Ràng buộc | Ý nghĩa |
| --- | --- | --- | --- |
| Id | int | PK | |
| TeamId | int | NOT NULL, FK → `Teams` | |
| Code | nvarchar(10) | NOT NULL | `WF01` … |
| Title | nvarchar(200) | NOT NULL | |
| Actors | nvarchar(300) | NOT NULL | |
| Preconditions | nvarchar(1000) | NULL | Tài khoản và dữ liệu mẫu đã chuẩn bị |
| ExpectedResult | nvarchar(1000) | NOT NULL | Kết quả quan sát được |
| HasExceptionBranch | bit | NOT NULL | *(app)* Ít nhất một workflow mỗi nhóm có |
| DurationMinutes | int | NOT NULL | |
| PresenterStudentId | int | NULL, FK → `Students` | |
| SortOrder | int | NOT NULL | |
| FrozenAt | datetime2 | NULL | Đặt khi quyết định Review 2 được công bố (`BR-26`) |
| DemoResult | nvarchar(30) | NOT NULL, default `NotDemoed` | `NotDemoed` · `Passed` · `Failed` |
| DemoNote | nvarchar(1000) | NULL | |

Index: UNIQUE (TeamId, Code). *(app)* 4–7 workflow mỗi nhóm khi chốt; đổi sau khi chốt cần ghi chú của GVHD hoặc phản biện (ghi `AuditLogs`).

### 4.6 `DemoWorkflowUseCases`

Use case mà một workflow bao phủ. · Phục vụ: `FR-REG-08`, `FR-REG-10`
Khoá nghiệp vụ: `WorkflowId`, `UseCaseId`

| Cột | Kiểu | Ràng buộc | Ý nghĩa |
| --- | --- | --- | --- |
| WorkflowId | int | PK, FK → `DemoWorkflows` | |
| UseCaseId | int | PK, FK → `UseCases` | *(app)* Cùng `TeamId` với workflow |

---

## 5. FWK — Assessment framework

Một khung là một **phiên bản bất biến** của bộ nhận định cho một loại mốc. Đổi ngưỡng ở kỳ sau là **cấu hình**, không phải code. Chủ sở hữu: **Program Manager** (SRS 1.1).

### 5.1 `AssessmentFrameworks` [audit] ✏️

· Phục vụ: `FR-FWK-01`, `04`, `05`, `07`, `BR-21`
Khoá nghiệp vụ: `Code`, `Version`

| Cột | Kiểu | Ràng buộc | Ý nghĩa |
| --- | --- | --- | --- |
| Id | int | PK | |
| Code | nvarchar(30) | NOT NULL | Ví dụ `SE-COMMITTEE-1.1` |
| Version | int | NOT NULL, CHECK ≥ 1 | |
| MilestoneType | nvarchar(30) | NOT NULL, CHECK 4 giá trị | `ScopeReview` · `DesignReview` · `EligibilityCommittee` · 🆕 `DefenseCommittee`. **Không có** khung `SecondDefense` |
| Name | nvarchar(200) | NOT NULL | |
| SourceDocument | nvarchar(300) | NULL | Ví dụ *Syllabus SEP490 ID 14085, hướng dẫn v1.3* |
| SupersedesFrameworkId | int | NULL, FK → `AssessmentFrameworks` | 🆕 Phiên bản mà nó thay thế — chuỗi kế thừa của `FR-FWK-07` |
| PassScoreThreshold | decimal(18,4) | NULL | 🆕 Ngưỡng điểm tổng để `Pass`; chỉ khung `DefenseCommittee` |
| Status | nvarchar(30) | NOT NULL | `Draft` · `Published` · `Archived` |
| PublishedAt | datetime2 | NULL | |
| PublishedByUserId | int | NULL, FK → `Users` | 🆕 `FR-FWK-07` liệt kê *"người publish"* của từng phiên bản |
| CreatedByUserId | int | NOT NULL, FK → `Users` | |

Index: UNIQUE (Code, Version).
CHECK: `Status <> 'Published' OR (PublishedAt IS NOT NULL AND PublishedByUserId IS NOT NULL)` · `MilestoneType = 'DefenseCommittee' OR PassScoreThreshold IS NULL`.
*(app)* `Published` là **chỉ đọc** (`BR-21`); phiên bản mới = sao chép sâu, `Version + 1`, `Draft`, `SupersedesFrameworkId` trỏ bản gốc (`FR-FWK-05`).

### 5.2 `ClaimDefinitions` [audit]

Một điều cần kiểm cho mỗi nhóm (hoặc mỗi sinh viên): cách đo và hệ quả. · Phục vụ: `FR-FWK-01`, `FR-TRI-02`, `FR-TRI-05`, `BR-28`
Khoá nghiệp vụ: `FrameworkId`, `Code`

| Cột | Kiểu | Ràng buộc | Ý nghĩa |
| --- | --- | --- | --- |
| Id | int | PK | |
| FrameworkId | int | NOT NULL, FK → `AssessmentFrameworks` | |
| Code | nvarchar(20) | NOT NULL | Ví dụ `A1`, `B1`, `TC3`, `R1-04` |
| Category | nvarchar(30) | NOT NULL | `Condition` · `Criterion` |
| Title | nvarchar(300) | NOT NULL | |
| Description | nvarchar(max) | NULL | |
| GuidanceForTeams | nvarchar(max) | NULL | Nhóm cần chuẩn bị gì |
| ValueType | nvarchar(30) | NOT NULL | `Level` · `YesNo` · `Number` |
| Scope | nvarchar(30) | NOT NULL | `Team` · `Individual` — **đánh giá** ở cấp nào |
| Comparator | nvarchar(30) | NULL | `Gte` · `Lte` — cho YesNo và Number |
| Threshold | decimal(18,4) | NULL | Ví dụ 0.75 cho B1, 20 cho B2, 3 cho B3 |
| Tolerance | decimal(18,4) | NOT NULL, default 0 | Chênh lệch tối đa giữa các nguồn vẫn tính là đồng thuận |
| IsCritical | bit | NOT NULL, default 0 | TC3, TC7, TC9 |
| ConsequenceScope | nvarchar(30) | NOT NULL, default `Team` | `Team` · `Student` — mức trần **áp lên ai** (`BR-35`) |
| CeilingOnNotMet | nvarchar(30) | NULL | Kết luận tốt nhất được phép khi YesNo/Number không đạt |
| CeilingOnNeedsRevision | nvarchar(30) | NULL | … khi Level là `NeedsRevision` |
| CeilingOnFail | nvarchar(30) | NULL | … khi Level là `Fail` |
| SortOrder | int | NOT NULL | |

Index: UNIQUE (FrameworkId, Code). Giá trị mức trần: `Pass` · `PassWithRevisions` · `RetakeDefense2` · `Redo` (NULL = không ảnh hưởng).
*(app)* Mức trần **chỉ có** ở khung `EligibilityCommittee` (`FR-FWK-04`); nhận định `Individual` **không** có nguồn Industry AI (`BR-22`).

### 5.3 `ClaimSources`

Trụ nào xác minh một nhận định và trụ Industry đo nó thế nào. · Phục vụ: `FR-FWK-02`, `BR-07`
Khoá nghiệp vụ: `ClaimDefinitionId`, `Source`

| Cột | Kiểu | Ràng buộc | Ý nghĩa |
| --- | --- | --- | --- |
| ClaimDefinitionId | int | PK, FK → `ClaimDefinitions` | |
| Source | nvarchar(30) | PK | `Internal` · `External` · `Industry` |
| IsRequired | bit | NOT NULL | Kết quả ở `Pending` tới khi nguồn bắt buộc có giá trị |
| Origin | nvarchar(30) | NOT NULL | `Manual` (người ghi) · `Derived` (tính từ dữ liệu có cấu trúc hoặc công cụ) |
| CheckKey | nvarchar(50) | NULL | Với `Derived`: rule key, metric key hoặc AI check key — xem dưới |
| PassThreshold | decimal(18,4) | NULL | Chỉ `Derived` + Level: giá trị số quy thành `Pass` từ mức này |
| FailThreshold | decimal(18,4) | NULL | … quy thành `Fail` từ mức này |
| InputHint | nvarchar(300) | NULL | Người ghi nên nhìn vào đâu |

**`CheckKey` được kiểm với gì.** Không có bảng danh mục; một key hợp lệ khi nó là (1) một **rule key** hiện thực trong engine dẫn xuất (`FR-TRI-01`), (2) một `MetricDefinitions.Key`, hoặc (3) một AI check key của `FR-AI-02`. Nhóm 1 cố ý là code: key không có phép tính phía sau sẽ seed được rồi âm thầm không sinh quan sát nào. `NFR-21` không bị vi phạm — nó cấm hard-code ngưỡng, không cấm tập phép tính.

| Rule key | Nhận định | Bảng nguồn |
| --- | --- | --- |
| `artifact.tags_present.review1` | `R1-09` | `SubmissionArtifacts` |
| `artifact.tags_present.review2` | `R2-02` | `SubmissionArtifacts` |
| `registration.version_reviewed` | `R1-10` | `RegistrationFormVersions`, `RegistrationFormChanges` |
| `registration.baseline_before_deadline` | `R2-01` | `RegistrationFormVersions`, `Terms` |
| `workflow.registration_valid` | `R2-09` | `DemoWorkflows` |
| `repository.declared_with_usernames` ⚠ | `R1-12` *(đề xuất SRS 1.1)* | `TeamRepositories`, `TeamMembers`, `Students` |
| *(chưa đặt tên)* ⚠ | `C1a` (tag `Report1`…`Report6`), `C3` (tag `Slide`, `DemoScript`) | `SubmissionArtifacts` — **chặn publish khung 1.1** (SRS §5.3 #5) |

### 5.4 `ClaimStandardRefs`

Neo một nhận định vào tiêu chuẩn hoặc văn bản chính thức — nền của trụ "industry standard" và của RQ1. Tập dòng của bảng này **chính là "standards reference register"** mà phiếu v1.1 §3.2f bàn giao. · Phục vụ: `FR-FWK-03`
Khoá nghiệp vụ: `ClaimDefinitionId`, `Standard`, `Reference`

| Cột | Kiểu | Ràng buộc | Ý nghĩa |
| --- | --- | --- | --- |
| Id | int | PK | |
| ClaimDefinitionId | int | NOT NULL, FK → `ClaimDefinitions` | |
| Standard | nvarchar(50) | NOT NULL | Ví dụ `ISO/IEC 25010:2023`, `UML 2.5.1`, `Syllabus SEP490 ID 14085` |
| Reference | nvarchar(100) | NOT NULL | Điều khoản hoặc mục |
| Note | nvarchar(500) | NULL | |

### 5.5 `ScoreComponents` [audit] 🆕

Một thành phần của ma trận điểm bảo vệ (Council 1.2). · Phục vụ: `FR-FWK-01`, `FR-FWK-04`, `FR-TRI-13`
Khoá nghiệp vụ: `FrameworkId`, `Code`

| Cột | Kiểu | Ràng buộc | Ý nghĩa |
| --- | --- | --- | --- |
| Id | int | PK | |
| FrameworkId | int | NOT NULL, FK → `AssessmentFrameworks` | *(app)* Khung `DefenseCommittee` |
| Code | nvarchar(20) | NOT NULL | |
| Name | nvarchar(200) | NOT NULL | Ví dụ trình bày, demo, hỏi đáp, chất lượng tài liệu |
| Description | nvarchar(1000) | NULL | Hướng dẫn chấm |
| MaxScore | decimal(5,2) | NOT NULL, CHECK > 0 | |
| WeightPercent | decimal(5,2) | NOT NULL, CHECK > 0 AND ≤ 100 | *(app)* Tổng trong một khung = 100 |
| ScoreScope | nvarchar(30) | NOT NULL | `Team` (một điểm cho cả nhóm) · `Individual` (điểm riêng từng sinh viên) |
| PassFloor | decimal(5,2) | NULL | Điểm sàn; dưới sàn là không đạt dù tổng cao |
| DisplayOrder | int | NOT NULL | |

Index: UNIQUE (FrameworkId, Code). CHECK: `PassFloor IS NULL OR PassFloor <= MaxScore`.
Bộ thành phần cụ thể **chưa có văn bản quy định** — SRS §5.3 #3.

---

## 6. SCH — Scheduling

Ba mức thời gian: **slot** (2 giờ 15), **council slot** (một hội đồng trong một slot, tại một phòng), **review session** (lượt 45 phút của một nhóm). Phòng gắn với council slot. Xếp lịch hai pha: nhóm–hội đồng–slot (ràng buộc cứng H1–H9), rồi phòng (ít đổi phòng, `BR-16`). **Xếp lịch không phụ thuộc việc nộp tài liệu** (SRS 1.1 `FR-SCH-05`).

### 6.1 `DailySlotTemplates` [technical]

Khung giờ của một ngày review; dùng để sinh `TimeSlots`. · Phục vụ: `FR-SCH-01`, `BR-10`

| Cột | Kiểu | Ràng buộc | Ý nghĩa |
| --- | --- | --- | --- |
| SlotNumber | tinyint | PK | 1–5 |
| StartTime | time(0) | NOT NULL | |
| EndTime | time(0) | NOT NULL, CHECK > StartTime | |
| IsActive | bit | NOT NULL, default 1 | |

Seed: 07:00–09:15 · 09:30–11:45 · 12:30–14:45 · 15:00–17:15 · 18:15–20:30. Đổi template **không** ảnh hưởng slot đã sinh.

### 6.2 `TimeSlots`

Slot cụ thể của một mốc. · Phục vụ: `FR-SCH-02`…`04`
Khoá nghiệp vụ: `RoundId`, `StartAt`

| Cột | Kiểu | Ràng buộc | Ý nghĩa |
| --- | --- | --- | --- |
| Id | int | PK | |
| RoundId | int | NOT NULL, FK → `AssessmentRounds` | |
| SlotNumber | tinyint | NOT NULL | Vị trí trong ngày; cho thuật toán biết slot nào liên tiếp |
| StartAt | datetime2 | NOT NULL | |
| EndAt | datetime2 | NOT NULL, CHECK > StartAt | |
| CreatedAt | datetime2 | NOT NULL | |

Index: UNIQUE (RoundId, StartAt).

### 6.3 `Rooms` [audit]

Phòng; thêm được sau khi đã xếp lịch. · Phục vụ: `FR-SCH-08`, `BR-16`
Khoá nghiệp vụ: `Code`

| Cột | Kiểu | Ràng buộc | Ý nghĩa |
| --- | --- | --- | --- |
| Id | int | PK | |
| Code | nvarchar(20) | NOT NULL, UNIQUE | |
| Building | nvarchar(50) | NULL | |
| IsActive | bit | NOT NULL, default 1 | Vô hiệu hoá, không xoá |

### 6.4 `LecturerAvailabilities`

· Phục vụ: `FR-SCH-03`, `BR-03`
Khoá nghiệp vụ: `LecturerId`, `TimeSlotId`

| Cột | Kiểu | Ràng buộc | Ý nghĩa |
| --- | --- | --- | --- |
| LecturerId | int | PK, FK → `Lecturers` | |
| TimeSlotId | int | PK, FK → `TimeSlots` | |
| CreatedAt | datetime2 | NOT NULL | |

### 6.5 `TeamAvailabilities`

· Phục vụ: `FR-SCH-04`, `BR-04`
Khoá nghiệp vụ: `TeamId`, `TimeSlotId`

| Cột | Kiểu | Ràng buộc | Ý nghĩa |
| --- | --- | --- | --- |
| TeamId | int | PK, FK → `Teams` | |
| TimeSlotId | int | PK, FK → `TimeSlots` | |
| RegisteredByStudentId | int | NOT NULL, FK → `Students` | *(app)* Leader |
| CreatedAt | datetime2 | NOT NULL | |

*(app)* Lưu **một lần đúng `RequiredTeamSlots` dòng** trong một transaction, trước hạn chung.

### 6.6 `ScheduleRuns` [technical]

Mỗi lần chạy thuật toán xếp lịch, cả hai pha. · Phục vụ: `FR-SCH-05`, `06`, `09`

| Cột | Kiểu | Ràng buộc | Ý nghĩa |
| --- | --- | --- | --- |
| Id | int | PK | |
| RoundId | int | NOT NULL, FK → `AssessmentRounds` | |
| RunType | nvarchar(30) | NOT NULL | `TeamScheduling` · `RoomAssignment` |
| Algorithm | nvarchar(30) | NOT NULL | `ILP` · `GA` · `Hybrid` · `Greedy` |
| Parameters | nvarchar(max) | NOT NULL, JSON | Tham số và trọng số mục tiêu mềm |
| Status | nvarchar(30) | NOT NULL | `Running` · `Succeeded` · `Infeasible` · `Failed` |
| ObjectiveValue | decimal(18,4) | NULL | |
| UnscheduledTeams | int | NULL | |
| RoomChanges | int | NULL | Số đo pha 2 cho `BR-16` |
| Log | nvarchar(max) | NULL | Lý do vô nghiệm, cảnh báo |
| IsApplied | bit | NOT NULL, default 0 | |
| TriggeredByUserId | int | NOT NULL, FK → `Users` | |
| StartedAt | datetime2 | NOT NULL | |
| FinishedAt | datetime2 | NULL | |

Index: UNIQUE (RoundId, RunType) WHERE IsApplied = 1.

### 6.7 `Councils` [audit]

· Phục vụ: `FR-SCH-05`, `FR-SCH-07`
Khoá nghiệp vụ: `RoundId`, `Code`

| Cột | Kiểu | Ràng buộc | Ý nghĩa |
| --- | --- | --- | --- |
| Id | int | PK | |
| RoundId | int | NOT NULL, FK → `AssessmentRounds` | |
| Code | nvarchar(20) | NOT NULL | Ví dụ `C11-03` |
| ScheduleRunId | int | NULL, FK → `ScheduleRuns` | NULL = lập thủ công |

Index: UNIQUE (RoundId, Code).

### 6.8 `CouncilMembers`

Một giảng viên trong một hội đồng với một vai — nguồn của trụ **External**. · Phục vụ: `BR-01`, `BR-02`, `BR-09`, `BR-12`, `FR-SCH-13`
Khoá nghiệp vụ: `CouncilId`, `LecturerId`

| Cột | Kiểu | Ràng buộc | Ý nghĩa |
| --- | --- | --- | --- |
| CouncilId | int | PK, FK → `Councils` | |
| LecturerId | int | PK, FK → `Lecturers` | |
| CouncilRole | nvarchar(30) | NOT NULL | `Chair` · `Reviewer` · `Secretary` |

*(app)* Số thành viên mỗi vai khớp `RoundCouncilRoles`; `BR-02` cho **mọi** vai; `ReviewerPolicy` cho vai `Reviewer`. Thay người (`FR-SCH-13`) ghi lý do vào `AuditLogs`.

### 6.9 `CouncilSlots` [audit]

Một hội đồng chiếm một slot tại một phòng. · Phục vụ: `FR-SCH-05`, `FR-SCH-09`, `BR-11`, `BR-16`
Khoá nghiệp vụ: `CouncilId`, `TimeSlotId`

| Cột | Kiểu | Ràng buộc | Ý nghĩa |
| --- | --- | --- | --- |
| Id | int | PK | |
| CouncilId | int | NOT NULL, FK → `Councils` | |
| TimeSlotId | int | NOT NULL, FK → `TimeSlots` | |
| RoomId | int | NULL, FK → `Rooms` | NULL tới pha 2 hoặc gán tay |
| MeetingUrl | nvarchar(500) | NULL | |

Index: UNIQUE (CouncilId, TimeSlotId) · UNIQUE (TimeSlotId, RoomId) WHERE RoomId IS NOT NULL.

### 6.10 `ReviewSessions` [audit]

Lượt review của một nhóm trong một council slot. · Phục vụ: `FR-SCH-05`, `07`, `12`, `FR-OBS-04`, `10`, `11`, `FR-TRI-13`, `BR-31`
Khoá nghiệp vụ: `RoundId`, `TeamId`

| Cột | Kiểu | Ràng buộc | Ý nghĩa |
| --- | --- | --- | --- |
| Id | int | PK | |
| RoundId | int | NOT NULL, FK → `AssessmentRounds` | Lặp lại có chủ ý cho unique index; *(app)* bằng mốc của hội đồng |
| CouncilSlotId | int | NOT NULL, FK → `CouncilSlots` | |
| TeamId | int | NOT NULL, FK → `Teams` | |
| Position | tinyint | NOT NULL, CHECK ≥ 1 | Thứ tự trong slot; *(app)* ≤ `TeamsPerCouncilSlot` |
| Status | nvarchar(30) | NOT NULL | `Scheduled` · `InProgress` · `Completed` · `Cancelled` — mở/khoá/đóng: `FR-OBS-10`; huỷ: `FR-SCH-12` |
| JudgmentLockedAt | datetime2 | NULL | Hội đồng khoá đánh giá ban đầu; bằng chứng Industry và chấm điểm chỉ mở sau mốc này (`BR-31`, `FR-TRI-13`) |
| DemoBuildSha | nvarchar(40) | NULL | SHA mà bản demo hiển thị; so với `Submissions.CommitSha` (`BR-42`) |
| CancellationReason | nvarchar(500) | NULL | Bắt buộc khi `Cancelled` (`FR-SCH-12`) |

Index: UNIQUE (RoundId, TeamId) · UNIQUE (CouncilSlotId, Position).
CHECK: `Status <> 'Cancelled' OR CancellationReason IS NOT NULL` · `Status <> 'Completed' OR JudgmentLockedAt IS NOT NULL`.
*(app)* Lượt `Completed` không mở lại hay huỷ; lượt `Cancelled` không mở. Giờ bắt đầu = đầu slot + (Position − 1) × độ dài slot / `TeamsPerCouncilSlot`.

---

## 7. EVD — Evidence

### 7.1 `ArtifactTypes` [audit]

Tag tài liệu. · Phục vụ: `FR-EVD-06`, `BR-17`, `FR-ACD-04`
Khoá nghiệp vụ: `Code`

| Cột | Kiểu | Ràng buộc | Ý nghĩa |
| --- | --- | --- | --- |
| Code | nvarchar(20) | PK | Ví dụ `Report3`, `Slide` |
| Name | nvarchar(100) | NOT NULL | |
| SortOrder | int | NOT NULL | |
| IsActive | bit | NOT NULL, default 1 | **Chỉ vô hiệu hoá** |

Seed: `Slide` · `Report1` … `Report6` · `TestReport` · `ProjectTracking` · `DemoScript` · `Diagrams` · `SourcePackage` · `DemoVideo`.

### 7.2 `Submissions` [audit] ✏️

Bộ minh chứng của một nhóm cho một mốc — **đúng một** mỗi nhóm mỗi mốc. · Phục vụ: `FR-EVD-01`, `04`, `05`, `08`, `BR-18`, `BR-19`
Khoá nghiệp vụ: `TeamId`, `RoundId`

| Cột | Kiểu | Ràng buộc | Ý nghĩa |
| --- | --- | --- | --- |
| Id | int | PK | |
| TeamId | int | NOT NULL, FK → `Teams` | |
| RoundId | int | NOT NULL, FK → `AssessmentRounds` | |
| Status | nvarchar(30) | NOT NULL | `Draft` · `Finalized` · `Sealed` |
| IsAutoFinalized | bit | NOT NULL, default 0 | Niêm phong từ `Draft` bởi job (leader chưa finalize) |
| IsIncomplete | bit | NOT NULL, default 0 | 🆕 Niêm phong khi thiếu tag bắt buộc hoặc chưa nộp gì. **Không phải trạng thái**; nhóm vẫn giữ lượt |
| LockAt | datetime2 | NULL | 00:00 (UTC+7) ngày review − `FinalizeCutoffHours`; tính lại khi lượt bị xếp lại |
| FinalizedAt | datetime2 | NULL | Lần finalize hiệu lực gần nhất; xoá khi huỷ finalize |
| FinalizedByStudentId | int | NULL, FK → `Students` | |
| SealedAt | datetime2 | NULL | |
| CommitSha | char(40) | NULL | HEAD nhánh mặc định **chụp tại niêm phong** (`BR-18`); NULL nếu GitHub lỗi — không chặn niêm phong |
| Note | nvarchar(1000) | NULL | |
| RowVersion | rowversion | NOT NULL | Chặn tranh chấp giữa upload / huỷ finalize và job niêm phong |

Index: UNIQUE (TeamId, RoundId) · (Status, LockAt).
CHECK: `Status <> 'Finalized' OR FinalizedAt IS NOT NULL` · `Status <> 'Sealed' OR SealedAt IS NOT NULL` · `IsIncomplete = 0 OR Status = 'Sealed'`.
*(app)* Upload chỉ khi `Draft` trước `LockAt`; huỷ finalize chỉ khi `Finalized` trước `LockAt`; cả ba đường dưới `UPDLOCK`. Job niêm phong idempotent, bỏ qua lượt `Cancelled`; bản đã `Sealed` **không bao giờ đổi**, kể cả khi lượt bị xếp lại muộn hơn (`BR-19`).

### 7.3 `SubmissionArtifacts`

Một phiên bản đã tải của một tài liệu có tag; chỉ thêm. · Phục vụ: `FR-EVD-01`…`03`, `BR-17`
Khoá nghiệp vụ: `SubmissionId`, `ArtifactTypeCode`, `Version`

| Cột | Kiểu | Ràng buộc | Ý nghĩa |
| --- | --- | --- | --- |
| Id | int | PK | |
| SubmissionId | int | NOT NULL, FK → `Submissions` | |
| ArtifactTypeCode | nvarchar(20) | NOT NULL, FK → `ArtifactTypes` | Tag chọn khi tải |
| Version | int | NOT NULL, CHECK ≥ 1 | Hệ thống gán: max của tag + 1, dưới khoá dòng |
| FileName | nvarchar(255) | NULL | Tên gốc |
| StorageKey | nvarchar(500) | NULL | **Không bao giờ** nằm dưới web root (`NFR-07`) |
| ExternalUrl | nvarchar(500) | NULL | Ví dụ link video demo |
| ContentType | nvarchar(100) | NULL | Xác định bằng **chữ ký file** |
| SizeBytes | bigint | NULL | ≤ 50 MB |
| Sha256 | char(64) | NULL | Kiểm lại khi tải xuống (`NFR-12`) |
| ChangeNote | nvarchar(500) | NULL | |
| UploadedByStudentId | int | NOT NULL, FK → `Students` | |
| CreatedAt | datetime2 | NOT NULL | |

Index: UNIQUE (SubmissionId, ArtifactTypeCode, Version) · (SubmissionId, CreatedAt DESC). CHECK: `StorageKey IS NOT NULL OR ExternalUrl IS NOT NULL`.

### 7.4 `TeamRepositories` [audit]

· Phục vụ: `FR-EVD-07`, `FR-ANL-01`
Khoá nghiệp vụ: `Provider`, `Owner`, `Name`

| Cột | Kiểu | Ràng buộc | Ý nghĩa |
| --- | --- | --- | --- |
| Id | int | PK | |
| TeamId | int | NOT NULL, FK → `Teams` | |
| Provider | nvarchar(30) | NOT NULL | `GitHub` — repository ngoài GitHub là out of scope |
| Owner | nvarchar(100) | NOT NULL | |
| Name | nvarchar(100) | NOT NULL | |
| DefaultBranch | nvarchar(100) | NOT NULL | |
| IsActive | bit | NOT NULL | |
| LastSyncedAt | datetime2 | NULL | Mốc đồng bộ tăng dần |
| RegisteredByStudentId | int | NOT NULL, FK → `Students` | |

Index: UNIQUE (Provider, Owner, Name) · UNIQUE (TeamId) WHERE IsActive = 1.

---

## 8. OBS — Observations

### 8.1 `ClaimObservations` [audit] ✏️

Một nguồn nói gì về một nhận định cho một nhóm (hoặc một sinh viên) ở một mốc. · Phục vụ: `FR-OBS-01`, `04`, `FR-TRI-01`, `BR-07`, `BR-31`, `BR-40`
Khoá nghiệp vụ: `TeamId`, `RoundId`, `ClaimDefinitionId`, `StudentId`, `Source`

| Cột | Kiểu | Ràng buộc | Ý nghĩa |
| --- | --- | --- | --- |
| Id | int | PK | |
| TeamId | int | NOT NULL, FK → `Teams` | |
| RoundId | int | NOT NULL, FK → `AssessmentRounds` | |
| ClaimDefinitionId | int | NOT NULL, FK → `ClaimDefinitions` | |
| StudentId | int | NULL, FK → `Students` | Bắt buộc với nhận định `Individual` |
| Source | nvarchar(30) | NOT NULL | `Internal` · `External` · `Industry` |
| Origin | nvarchar(30) | NOT NULL | `Manual` · `Derived` |
| Status | nvarchar(30) | NOT NULL | `Declared` · `Confirmed` · `Recorded` · `Unavailable` |
| Value | decimal(18,4) | NULL | Giá trị mã hoá (§0); NULL khi `Unavailable` |
| InitialValue | decimal(18,4) | NULL | Chỉ External: giá trị tại `JudgmentLockedAt`, giữ nguyên nếu sửa sau khi lộ bằng chứng — dữ liệu của RQ2 |
| Note | nvarchar(2000) | NULL | Bắt buộc khi sửa External sau khi khoá |
| EvidenceRefs | nvarchar(max) | NULL, JSON | File, dòng, mục tài liệu, commit SHA |
| RecordedByUserId | int | NULL, FK → `Users` | NULL với dòng dẫn xuất |
| RecordedAt | datetime2 | NOT NULL | |
| ConfirmedByLecturerId | int | NULL, FK → `Lecturers` | Internal: GVHD xác nhận khai báo của nhóm |
| ConfirmedAt | datetime2 | NULL | |
| AiRunId | int | NULL, FK → `AiAssessmentRuns` | Dòng Industry từ AI |
| SnapshotId | int | NULL, FK → `AnalyticsSnapshots` | Dòng Industry từ Analytics |
| RowVersion | rowversion | NOT NULL | 🆕 Sửa quan sát kèm `If-Match` (API §1.8) |

Index: UNIQUE (TeamId, RoundId, ClaimDefinitionId, StudentId, Source).
CHECK: `Status = 'Unavailable' OR Value IS NOT NULL` · `Source = 'External' OR InitialValue IS NULL`.
*(app)* Internal: `Declared → Confirmed` (hoặc `Recorded` khi GVHD ghi thẳng); External: `Recorded`; Industry: `Recorded` hoặc `Unavailable` (công cụ chưa chạy, AI tắt, lỗi — `BR-34`). Dòng Internal `Manual` **chỉ đọc** khi bộ minh chứng của nhóm đã niêm phong (`BR-40`). Dòng Industry **không trả** cho thành viên hội đồng khi `JudgmentLockedAt` còn null (`BR-31`).

### 8.2 `ContributionDeclarations` [audit]

Bảng đóng góp của nhóm theo mốc (hướng dẫn v1.3 §4.3). · Phục vụ: `FR-OBS-02`, nhận định `C4`, `A1`, `R2-05`
Khoá nghiệp vụ: `TeamId`, `RoundId`, `StudentId`

| Cột | Kiểu | Ràng buộc | Ý nghĩa |
| --- | --- | --- | --- |
| Id | int | PK | |
| TeamId | int | NOT NULL, FK → `Teams` | |
| RoundId | int | NOT NULL, FK → `AssessmentRounds` | |
| StudentId | int | NOT NULL, FK → `Students` | |
| RoleTitle | nvarchar(100) | NOT NULL | Ví dụ Team Leader, BA/Tester |
| DevelopmentWork | nvarchar(1000) | NULL | Module phụ trách |
| DocumentationWork | nvarchar(1000) | NULL | Mục báo cáo phụ trách |
| OwnedPaths | nvarchar(1000) | NULL | Mẫu glob, mỗi dòng một mẫu (ví dụ `backend/src/Scheduling/**`); dùng cho `A1` |
| ManHours | decimal(7,1) | NOT NULL | |
| SharePercent | decimal(5,2) | NOT NULL, CHECK 0–100 | *(app)* Tổng theo nhóm và mốc = 100 |
| Note | nvarchar(1000) | NULL | Giải thích chênh lệch lớn |
| SupervisorConfirmedAt | datetime2 | NULL | |

Index: UNIQUE (TeamId, RoundId, StudentId).

### 8.3 `DemoIssues` [audit]

Lỗi quan sát khi demo, do thư ký hoặc phản biện ghi. · Phục vụ: `FR-OBS-06`, nhận định `B3`, `B4`
Khoá nghiệp vụ: `ReviewSessionId`, `Sequence`

| Cột | Kiểu | Ràng buộc | Ý nghĩa |
| --- | --- | --- | --- |
| Id | int | PK | |
| ReviewSessionId | int | NOT NULL, FK → `ReviewSessions` | |
| Sequence | int | NOT NULL | |
| Severity | nvarchar(30) | NOT NULL | `Minor` · `LogicError` · `ShowStopper` |
| Title | nvarchar(300) | NOT NULL | |
| StepsToReproduce | nvarchar(2000) | NULL | |
| ScreenshotStorageKey | nvarchar(500) | NULL | |
| WorkflowId | int | NULL, FK → `DemoWorkflows` | |
| RecordedByLecturerId | int | NOT NULL, FK → `Lecturers` | |

Index: UNIQUE (ReviewSessionId, Sequence).

### 8.4 `OgaComponents` [audit]

Bảy phần OGA và trọng số của một kỳ, chép từ syllabus hiện hành. Chủ sở hữu: **PM** (SRS 1.1). · Phục vụ: `FR-ACD-07`, `BR-36`
Khoá nghiệp vụ: `TermId`, `ReportNo`

| Cột | Kiểu | Ràng buộc | Ý nghĩa |
| --- | --- | --- | --- |
| Id | int | PK | |
| TermId | int | NOT NULL, FK → `Terms` | |
| ReportNo | tinyint | NOT NULL, CHECK 1–7 | |
| Name | nvarchar(100) | NOT NULL | Ví dụ *Software Design (Report 4)* |
| WeightPercent | decimal(5,2) | NOT NULL | *(app)* Tổng theo kỳ = 100 |
| MinPartScore | decimal(4,2) | NOT NULL, default 2 | Syllabus: *"require grade ≥ 2 for each part"* |

Index: UNIQUE (TermId, ReportNo). Seed (syllabus ID 14085): Report 1 = 4 · Report 2 = 8 · Report 3 = 16 · Report 4 = 18 · Report 5 = 18 · Report 6 = 4 · Report 7 = 32. *(app)* Khoá khi kỳ có điểm OGA đầu tiên.

### 8.5 `OgaScores` [audit]

Điểm quá trình (OGA) 7 báo cáo của từng sinh viên, GVHD nhập. · Phục vụ: `FR-OBS-03`, nhận định `A3`, `B5`, `S1`, `BR-36`
Khoá nghiệp vụ: `TeamId`, `StudentId`, `ReportNo`

OGA hiện tại của một sinh viên = Σ(trọng số × điểm) / Σ(trọng số) **trên các phần đã chấm**.

| Cột | Kiểu | Ràng buộc | Ý nghĩa |
| --- | --- | --- | --- |
| Id | int | PK | |
| TeamId | int | NOT NULL, FK → `Teams` | |
| StudentId | int | NOT NULL, FK → `Students` | |
| ReportNo | tinyint | NOT NULL, CHECK 1–7 | |
| Score | decimal(4,2) | NOT NULL, CHECK 0–10 | |
| EnteredByLecturerId | int | NOT NULL, FK → `Lecturers` | *(app)* Một GVHD của nhóm |

Index: UNIQUE (TeamId, StudentId, ReportNo). *(app)* Report 1–6 khoá khi buổi Council 1.1 bắt đầu; Report 7 khoá khi buổi Council 1.2 bắt đầu ⚠ (SRS §5.3 #24).

### 8.6 `AttendanceRecords`

· Phục vụ: `FR-OBS-07`, nhận định `C5`
Khoá nghiệp vụ: `ReviewSessionId`, `StudentId`

| Cột | Kiểu | Ràng buộc | Ý nghĩa |
| --- | --- | --- | --- |
| ReviewSessionId | int | PK, FK → `ReviewSessions` | |
| StudentId | int | PK, FK → `Students` | |
| IsPresent | bit | NOT NULL | |
| AbsenceReason | nvarchar(500) | NULL | Tuỳ chọn |
| RecordedByLecturerId | int | NOT NULL, FK → `Lecturers` | |
| RecordedAt | datetime2 | NOT NULL | |

### 8.7 `SessionMinuteEntries` 🆕

Một dòng biên bản, gắn với người viết; nhiều thành viên hội đồng ghi đồng thời. · Phục vụ: `FR-OBS-11`, `FR-TRI-06`, `NFR-03`, `NFR-14`
Khoá nghiệp vụ: `ReviewSessionId`, `Sequence`

| Cột | Kiểu | Ràng buộc | Ý nghĩa |
| --- | --- | --- | --- |
| Id | int | PK | |
| ReviewSessionId | int | NOT NULL, FK → `ReviewSessions` | |
| Sequence | int | NOT NULL | Thứ tự dòng; gán max + 1 dưới khoá |
| AuthorUserId | int | NOT NULL, FK → `Users` | *(app)* Thành viên hội đồng của lượt |
| Content | nvarchar(4000) | NOT NULL | |
| CreatedAt | datetime2 | NOT NULL | |
| UpdatedAt | datetime2 | NOT NULL | |
| LastEditedByUserId | int | NULL, FK → `Users` | Ai sửa lần cuối — khác `AuthorUserId` khi `Chair`/`Secretary` sửa dòng người khác |
| DeletedAt | datetime2 | NULL | **Xoá mềm** |
| DeletedByUserId | int | NULL, FK → `Users` | |
| RowVersion | rowversion | NOT NULL | Hai người sửa cùng dòng → người sau nhận `409`, không ghi đè |

Index: UNIQUE (ReviewSessionId, Sequence) · (ReviewSessionId) WHERE DeletedAt IS NULL.
CHECK: `(DeletedAt IS NULL AND DeletedByUserId IS NULL) OR (DeletedAt IS NOT NULL AND DeletedByUserId IS NOT NULL)`.
*(app)* Mỗi thành viên sửa/xoá **dòng của mình**; `Chair` và `Secretary` sửa/xoá **mọi dòng**. Chỉ đọc khi lượt `Completed` hoặc quyết định đã `Approved`.

### 8.8 `DefenseScores` [audit] 🆕

Điểm thô của **một thành viên hội đồng** cho **một sinh viên** trên **một thành phần**. · Phục vụ: `FR-TRI-13`
Khoá nghiệp vụ: `ReviewSessionId`, `ScoredByUserId`, `StudentId`, `ScoreComponentId`

| Cột | Kiểu | Ràng buộc | Ý nghĩa |
| --- | --- | --- | --- |
| Id | int | PK | |
| ReviewSessionId | int | NOT NULL, FK → `ReviewSessions` | |
| ScoredByUserId | int | NOT NULL, FK → `Users` | *(app)* Thành viên hội đồng của lượt |
| StudentId | int | NULL, FK → `Students` | NULL khi thành phần có `ScoreScope = Team` — một điểm cho cả nhóm |
| ScoreComponentId | int | NOT NULL, FK → `ScoreComponents` | |
| Score | decimal(5,2) | NOT NULL, CHECK ≥ 0 | *(app)* ≤ `ScoreComponents.MaxScore` |
| Note | nvarchar(1000) | NULL | |

Index: UNIQUE (ReviewSessionId, ScoredByUserId, StudentId, ScoreComponentId).
*(app)* Chỉ ở mốc `OutcomeMode = ScoreMatrix` và **sau** `JudgmentLockedAt`; mỗi thành viên chỉ thấy và sửa điểm của mình tới khi lượt đóng, `Chair` thấy cả ma trận; `StudentId` NULL **khi và chỉ khi** thành phần là `Team`.

---

## 9. AI — AI Assessment Service

### 9.1 `AiAssessmentRuns`

Một lần chạy AI trên một bộ đã niêm phong. Model và phiên bản prompt làm kết quả giải thích được và lặp lại được. · Phục vụ: `FR-AI-01`, `FR-AI-05`, `NFR-15`, `NFR-22`…`27`
Khoá nghiệp vụ: `SubmissionId`, `StartedAt`

| Cột | Kiểu | Ràng buộc | Ý nghĩa |
| --- | --- | --- | --- |
| Id | int | PK | |
| SubmissionId | int | NOT NULL, FK → `Submissions` | *(app)* `Status = Sealed` (`BR-14`) |
| CommitSha | char(40) | NULL | Lấy từ submission |
| ModelName | nvarchar(100) | NOT NULL | |
| PromptVersion | nvarchar(30) | NOT NULL | Prompt có phiên bản trong repository |
| Status | nvarchar(30) | NOT NULL | `Queued` · `Running` · `Succeeded` · `Failed` |
| InputTokens | int | NULL | |
| OutputTokens | int | NULL | |
| CostUsd | decimal(10,4) | NULL | Chi phí ước tính (`NFR-27`) |
| RequestLogKey | nvarchar(500) | NULL | Log yêu cầu–phản hồi (`NFR-25`) |
| ErrorMessage | nvarchar(max) | NULL | |
| TriggeredByUserId | int | NOT NULL, FK → `Users` | |
| StartedAt | datetime2 | NOT NULL | |
| FinishedAt | datetime2 | NULL | |

Index: (SubmissionId, ModelName, PromptVersion, Status) — tìm run `Succeeded` để **dùng lại** (`FR-AI-01`).
*(app)* Chỉ chạy khi `Terms.AiEnabled = 1`; email và mã sinh viên bị loại khỏi prompt (`NFR-26`).

### 9.2 `AiClaimResults`

Câu trả lời của AI cho một kiểm tra nhận định; luôn gắn nhãn *AI-generated*. · Phục vụ: `FR-AI-02`, `BR-22`
Khoá nghiệp vụ: `RunId`, `ClaimDefinitionId`

| Cột | Kiểu | Ràng buộc | Ý nghĩa |
| --- | --- | --- | --- |
| Id | int | PK | |
| RunId | int | NOT NULL, FK → `AiAssessmentRuns` | |
| ClaimDefinitionId | int | NOT NULL, FK → `ClaimDefinitions` | *(app)* Nhận định `Team` (`BR-22`) |
| Value | decimal(18,4) | NOT NULL | Giá trị mã hoá |
| Confidence | decimal(3,2) | NOT NULL, CHECK 0–1 | |
| Rationale | nvarchar(max) | NOT NULL | |
| EvidenceRefs | nvarchar(max) | NOT NULL, JSON | **≥ 1** vị trí minh chứng |

Index: UNIQUE (RunId, ClaimDefinitionId).
*(app)* Không trả cho thành viên hội đồng khi `JudgmentLockedAt` của lượt nhóm đó còn null (`BR-31`). GVHD không bị giới hạn (trụ Internal đã khoá từ niêm phong — `BR-40`).

### 9.3 `AiFindings`

Mâu thuẫn tài liệu–code, rủi ro, khuyến nghị. · Phục vụ: `FR-AI-03`, `FR-AI-04`, `NFR-22`
Khoá nghiệp vụ: `RunId`, `Sequence`

| Cột | Kiểu | Ràng buộc | Ý nghĩa |
| --- | --- | --- | --- |
| Id | int | PK | |
| RunId | int | NOT NULL, FK → `AiAssessmentRuns` | |
| Sequence | int | NOT NULL | |
| ClaimDefinitionId | int | NULL, FK → `ClaimDefinitions` | Nhận định mà phát hiện hỗ trợ |
| FindingType | nvarchar(30) | NOT NULL | `DocCodeInconsistency` · `Risk` · `Recommendation` |
| Severity | nvarchar(30) | NOT NULL | `Low` · `Medium` · `High` |
| Title | nvarchar(200) | NOT NULL | |
| Description | nvarchar(max) | NOT NULL | |
| EvidenceRefs | nvarchar(max) | NOT NULL, JSON | |
| Status | nvarchar(30) | NOT NULL | `Open` · `Confirmed` · `Dismissed` — phán xét của người, dùng đo độ chính xác |
| ReviewedByUserId | int | NULL, FK → `Users` | |
| ReviewedAt | datetime2 | NULL | |

Index: UNIQUE (RunId, Sequence). CHECK: `Status = 'Open' OR (ReviewedByUserId IS NOT NULL AND ReviewedAt IS NOT NULL)`.
Độ chính xác (`NFR-22`) = `Confirmed / (Confirmed + Dismissed)`; `Open` không vào mẫu số.

---

## 10. ANL — Analytics Engine

### 10.1 `MetricDefinitions`

Danh mục metric, seed bằng `HasData`. **Định nghĩa công bố** của mỗi số đo (ISO/IEC/IEEE 15939). · Phục vụ: `FR-ANL-01`…`04`
Khoá nghiệp vụ: `Key`

| Cột | Kiểu | Ràng buộc | Ý nghĩa |
| --- | --- | --- | --- |
| Key | nvarchar(50) | PK | Ví dụ `commit_share`, `owned_path_commit_share`, `commit_week_concentration`, `active_weeks`, `pr_review_ratio`, `line_coverage` |
| Name | nvarchar(100) | NOT NULL | |
| Unit | nvarchar(20) | NULL | |
| Provider | nvarchar(30) | NOT NULL | `GitHub` · `SonarQube` · `Coverage` |
| Scope | nvarchar(30) | NOT NULL | `Team` · `Individual` |
| HigherIsBetter | bit | NOT NULL | Hướng tốt |
| Description | nvarchar(500) | NOT NULL | **Công thức** tính |

*"Nhận định nó nuôi"* không lưu ở đây mà **suy ra** từ `ClaimSources.CheckKey = Key` — vì nhận định thuộc từng phiên bản khung, cùng một metric nuôi nhận định khác nhau ở khung khác nhau.

### 10.2 `RepoCommits`

· Phục vụ: `FR-ANL-01`
Khoá nghiệp vụ: `RepositoryId`, `Sha`

| Cột | Kiểu | Ràng buộc | Ý nghĩa |
| --- | --- | --- | --- |
| RepositoryId | int | PK, FK → `TeamRepositories` | |
| Sha | char(40) | PK | |
| AuthorLogin | nvarchar(100) | NULL | Ghép với `Students.GitHubUsername` lúc truy vấn |
| AuthorEmail | nvarchar(256) | NULL | |
| CommittedAt | datetime2 | NOT NULL | |
| Additions | int | NOT NULL | |
| Deletions | int | NOT NULL | |
| IsMerge | bit | NOT NULL | Loại khỏi metric đóng góp |
| Message | nvarchar(1000) | NULL | |

Index: (RepositoryId, CommittedAt).

### 10.3 `RepoPullRequests`

· Phục vụ: `FR-ANL-01`
Khoá nghiệp vụ: `RepositoryId`, `Number`

| Cột | Kiểu | Ràng buộc | Ý nghĩa |
| --- | --- | --- | --- |
| RepositoryId | int | PK, FK → `TeamRepositories` | |
| Number | int | PK | |
| Title | nvarchar(300) | NOT NULL | |
| AuthorLogin | nvarchar(100) | NULL | |
| State | nvarchar(30) | NOT NULL | `Open` · `Merged` · `Closed` — trạng thái của GitHub, **không phải** vòng đời của TriAssess |
| ReviewCount | int | NOT NULL | |
| CommentCount | int | NOT NULL | |
| CreatedAt | datetime2 | NOT NULL | Trên GitHub |
| MergedAt | datetime2 | NULL | |
| ClosedAt | datetime2 | NULL | |
| SyncedAt | datetime2 | NOT NULL | |

### 10.4 `AnalyticsSnapshots`

Metric chụp tại một commit. · Phục vụ: `FR-ANL-02`
Khoá nghiệp vụ: `RepositoryId`, `CommitSha`, `CollectedAt`

| Cột | Kiểu | Ràng buộc | Ý nghĩa |
| --- | --- | --- | --- |
| Id | int | PK | |
| RepositoryId | int | NOT NULL, FK → `TeamRepositories` | |
| SubmissionId | int | NULL, FK → `Submissions` | Có giá trị với snapshot chụp lúc niêm phong |
| CommitSha | char(40) | NOT NULL | |
| Status | nvarchar(30) | NOT NULL | `Running` · `Succeeded` · `Failed` |
| ToolVersions | nvarchar(max) | NULL, JSON | Phiên bản công cụ (`FR-ANL-02`) |
| ErrorMessage | nvarchar(max) | NULL | |
| CollectedAt | datetime2 | NOT NULL | |

### 10.5 `MetricValues`

· Phục vụ: `FR-ANL-02`, `FR-TRI-01`
Khoá nghiệp vụ: `SnapshotId`, `MetricKey`, `StudentId`

| Cột | Kiểu | Ràng buộc | Ý nghĩa |
| --- | --- | --- | --- |
| Id | int | PK | |
| SnapshotId | int | NOT NULL, FK → `AnalyticsSnapshots` | |
| MetricKey | nvarchar(50) | NOT NULL, FK → `MetricDefinitions` | |
| StudentId | int | NULL, FK → `Students` | Với metric `Individual` |
| Value | decimal(18,4) | NOT NULL | |

Index: UNIQUE (SnapshotId, MetricKey, StudentId).
*(app)* Dashboard dựng trên các dòng này **không** phục vụ thành viên hội đồng khi lượt của nhóm chưa khoá đánh giá (`BR-31`, `FR-ANL-03`); GVHD và chính nhóm xem suốt kỳ.

---

## 11. TRI — Triangulation & decision

### 11.1 `ClaimResults` [audit]

Kết quả hợp nhất một nhận định cho một nhóm (hoặc sinh viên) ở một mốc. · Phục vụ: `FR-TRI-02`…`05`, `BR-28`, `BR-32`, `BR-33`, `BR-41`
Khoá nghiệp vụ: `TeamId`, `RoundId`, `ClaimDefinitionId`, `StudentId`

| Cột | Kiểu | Ràng buộc | Ý nghĩa |
| --- | --- | --- | --- |
| Id | int | PK | |
| TeamId | int | NOT NULL, FK → `Teams` | |
| RoundId | int | NOT NULL, FK → `AssessmentRounds` | |
| ClaimDefinitionId | int | NOT NULL, FK → `ClaimDefinitions` | |
| StudentId | int | NULL, FK → `Students` | |
| Status | nvarchar(30) | NOT NULL | `Pending` · `SingleSource` · `Consistent` · `Conflict` · `Resolved` |
| SourceCount | int | NOT NULL | Số nguồn có giá trị |
| Spread | decimal(18,4) | NULL | Max − min của các giá trị nguồn |
| FinalValue | decimal(18,4) | NULL | `Consistent`/`SingleSource`: giá trị External nếu có, rồi Internal, rồi Industry (`BR-33`); `Resolved`: do hội đồng chốt |
| Verdict | nvarchar(30) | NULL | `Met` · `NotMet` (YesNo, Number) · `Pass` · `NeedsRevision` · `Fail` (Level) |
| ResolutionNote | nvarchar(2000) | NULL | Bắt buộc khi `Resolved` |
| ResolvedByLecturerId | int | NULL, FK → `Lecturers` | Thành viên hội đồng |
| ResolvedAt | datetime2 | NULL | |
| AlgorithmVersion | nvarchar(20) | NOT NULL | TRI-2 |
| ComputedAt | datetime2 | NOT NULL | |

Index: UNIQUE (TeamId, RoundId, ClaimDefinitionId, StudentId).
CHECK: `Status <> 'Resolved' OR (ResolutionNote IS NOT NULL AND ResolvedByLecturerId IS NOT NULL)`.
Tính lại khi một quan sát đổi; quan sát mới sau khi đã chốt mà vẫn lệch thì mở lại (`Resolved → Conflict`).

### 11.2 `MilestoneDecisions` [audit] ✏️

Quyết định của hội đồng cho một nhóm ở một mốc. · Phục vụ: `FR-TRI-05`…`10`, `FR-FWK-07`, `BR-09`, `BR-23`, `BR-27`…`30`
Khoá nghiệp vụ: `TeamId`, `RoundId`

| Cột | Kiểu | Ràng buộc | Ý nghĩa |
| --- | --- | --- | --- |
| Id | int | PK | |
| TeamId | int | NOT NULL, FK → `Teams` | |
| RoundId | int | NOT NULL, FK → `AssessmentRounds` | |
| FrameworkId | int | NOT NULL, FK → `AssessmentFrameworks` | 🆕 Phiên bản khung **đã dùng**, chép lúc soạn — **không đọc lại** từ mốc (`FR-FWK-07`). Mốc `SecondDefense`: khung của quyết định nguồn |
| FrameworkVersion | int | NOT NULL | 🆕 Số phiên bản chép lại lúc soạn |
| Status | nvarchar(30) | NOT NULL | `Draft` · `PendingApproval` · `Approved` · `Published` |
| Summary | nvarchar(max) | NOT NULL | Biên bản; nạp từ `SessionMinuteEntries`, giữ tên người viết từng dòng |
| SuggestedOutcome | nvarchar(30) | NULL | Chỉ `ClaimCeiling`: mức trần xấu nhất (`BR-28`) |
| Outcome | nvarchar(30) | NULL | `Pass` · `PassWithRevisions` · `RetakeDefense2` · `Redo`; *(app)* không tốt hơn `SuggestedOutcome` |
| OutcomeNote | nvarchar(2000) | NULL | Bắt buộc khi xấu hơn gợi ý |
| RevisionDueAt | datetime2 | NULL | Bắt buộc khi `PassWithRevisions` |
| FollowUpResult | nvarchar(30) | NULL | `Completed` · `Failed` — đặt tại `RevisionDueAt` (`BR-30`) |
| EffectiveOutcome | nvarchar(30) | NULL | `Outcome`, hoặc `Redo` khi `FollowUpResult = Failed` |
| BasisSnapshot | nvarchar(max) | NULL, JSON | Kết quả nhận định tại lúc gửi duyệt |
| PreparedByLecturerId | int | NOT NULL, FK → `Lecturers` | |
| ApprovedAt | datetime2 | NULL | Chữ ký cuối |
| PublishedAt | datetime2 | NULL | |
| PublishedByLecturerId | int | NULL, FK → `Lecturers` | |
| RowVersion | rowversion | NOT NULL | 🆕 Sửa quyết định `Draft` kèm `If-Match` |

Index: UNIQUE (TeamId, RoundId).
CHECK: `Outcome IS NULL OR Outcome <> 'PassWithRevisions' OR RevisionDueAt IS NOT NULL` · `Status <> 'Published' OR PublishedAt IS NOT NULL`.
*(app)* `OutcomeMode = None` (Review 1/2): dòng vẫn được tạo, nhưng `SuggestedOutcome`, `Outcome`, `OutcomeNote`, `RevisionDueAt` để NULL và **không** sinh `DecisionStudentOutcomes` (`BR-27`). `OutcomeMode = ScoreMatrix`: kết quả từ `DefenseScoreAggregates`, không từ mức trần.

### 11.3 `DecisionApprovals`

Chữ ký của từng thành viên hội đồng. · Phục vụ: `FR-TRI-08`, `BR-09`
Khoá nghiệp vụ: `DecisionId`, `LecturerId`

| Cột | Kiểu | Ràng buộc | Ý nghĩa |
| --- | --- | --- | --- |
| DecisionId | int | PK, FK → `MilestoneDecisions` | |
| LecturerId | int | PK, FK → `Lecturers` | *(app)* Thành viên hội đồng của nhóm ở mốc đó |
| Decision | nvarchar(30) | NOT NULL | `Approved` · `Rejected` |
| Comment | nvarchar(1000) | NULL | Bắt buộc khi `Rejected` |
| SignedAt | datetime2 | NOT NULL | |

CHECK: `Decision <> 'Rejected' OR Comment IS NOT NULL`.
*(app)* `Approved` khi **mọi** thành viên duyệt; một lần từ chối hoặc sửa **xoá sạch** chữ ký và đưa về `Draft`. Xoá chữ ký là ngoại lệ có chủ ý của quy ước "không xoá cứng" — vết vẫn còn ở `AuditLogs`.

### 11.4 `DecisionStudentOutcomes` [audit] ✏️

Kết luận cho từng sinh viên. **Không bao giờ tốt hơn** kết luận nhóm; có thể xấu hơn vì điều kiện cá nhân (A3, S1, S2). · Phục vụ: `FR-TRI-05`, `06`, `13`, `FR-RPT-03`, `BR-35`
Khoá nghiệp vụ: `DecisionId`, `StudentId`

| Cột | Kiểu | Ràng buộc | Ý nghĩa |
| --- | --- | --- | --- |
| DecisionId | int | PK, FK → `MilestoneDecisions` | |
| StudentId | int | PK, FK → `Students` | |
| SuggestedOutcome | nvarchar(30) | NOT NULL | Xấu hơn giữa gợi ý nhóm và mức trần của chính sinh viên |
| Outcome | nvarchar(30) | NOT NULL | *(app)* Không tốt hơn `SuggestedOutcome`, không tốt hơn `Outcome` của nhóm |
| OutcomeNote | nvarchar(1000) | NULL | Bắt buộc khi xấu hơn gợi ý |
| EffectiveOutcome | nvarchar(30) | NOT NULL | `Outcome`, hoặc `Redo` khi nhóm trượt theo dõi |
| ReasonClaimCodes | nvarchar(200) | NULL | Nhận định gây ra mức trần riêng, ví dụ `S1` (`BR-39`) |
| TotalScore | decimal(18,4) | NULL | 🆕 Điểm tổng ở mốc `ScoreMatrix` |
| ScoreFormulaVersion | nvarchar(20) | NULL | 🆕 Phiên bản công thức tổng hợp |

CHECK: `TotalScore IS NULL OR ScoreFormulaVersion IS NOT NULL`.

### 11.5 `ActionItems` [audit]

Mục góp ý (Review 1/2) và yêu cầu chỉnh sửa (mốc binding), kèm phản hồi của nhóm và xác nhận. · Phục vụ: `FR-TRI-07`, `11`, `12`, `BR-30`
Khoá nghiệp vụ: `DecisionId`, `Code`

| Cột | Kiểu | Ràng buộc | Ý nghĩa |
| --- | --- | --- | --- |
| Id | int | PK | |
| DecisionId | int | NOT NULL, FK → `MilestoneDecisions` | |
| Code | nvarchar(20) | NOT NULL | Ví dụ `RQ-03` |
| Description | nvarchar(2000) | NOT NULL | |
| Priority | nvarchar(30) | NOT NULL | `Mandatory` · `Recommended` |
| ClaimDefinitionId | int | NULL, FK → `ClaimDefinitions` | Nhận định mà mục xử lý |
| DueAt | datetime2 | NULL | Mục Mandatory của quyết định `PassWithRevisions` mặc định bằng `RevisionDueAt` |
| Status | nvarchar(30) | NOT NULL | `Open` · `Submitted` · `Verified` · `Rejected` |
| TeamResponse | nvarchar(2000) | NULL | |
| ResponseArtifactId | int | NULL, FK → `SubmissionArtifacts` | Minh chứng đã sửa |
| SubmittedAt | datetime2 | NULL | |
| VerifiedByLecturerId | int | NULL, FK → `Lecturers` | Mốc binding: phản biện; Review 1/2: GVHD hoặc phản biện |
| VerifiedAt | datetime2 | NULL | |
| VerificationNote | nvarchar(1000) | NULL | Bắt buộc khi `Rejected` |

Index: UNIQUE (DecisionId, Code). CHECK: `Status <> 'Rejected' OR VerificationNote IS NOT NULL`.

### 11.6 `DefenseScoreAggregates` 🆕

Điểm đã tổng hợp theo thành phần cho một sinh viên — **dẫn xuất** từ `DefenseScores`, lưu lại để bảng điểm đã công bố không đổi khi dữ liệu thô đổi. · Phục vụ: `FR-TRI-13`
Khoá nghiệp vụ: `DecisionId`, `StudentId`, `ScoreComponentId`

| Cột | Kiểu | Ràng buộc | Ý nghĩa |
| --- | --- | --- | --- |
| Id | int | PK | |
| DecisionId | int | NOT NULL, FK → `MilestoneDecisions` | |
| StudentId | int | NOT NULL, FK → `Students` | Thành phần `Team` được áp cho **mọi** sinh viên |
| ScoreComponentId | int | NOT NULL, FK → `ScoreComponents` | |
| AvgScore | decimal(5,2) | NOT NULL | Trung bình điểm của các thành viên **đã chấm** |
| MinScore | decimal(5,2) | NOT NULL | |
| MaxScore | decimal(5,2) | NOT NULL | |
| ScorerCount | int | NOT NULL, CHECK ≥ 1 | |
| ComputedAt | datetime2 | NOT NULL | |

Index: UNIQUE (DecisionId, StudentId, ScoreComponentId).
*(app)* Điểm tổng = Σ(trọng số × `AvgScore`) / Σ(trọng số) trên các thành phần đã có điểm → `DecisionStudentOutcomes.TotalScore`. `Pass` khi tổng ≥ `PassScoreThreshold` **và** không thành phần nào dưới `PassFloor`; ngược lại `RetakeDefense2`. Gửi duyệt bị chặn khi còn thành phần chưa đủ điểm của **mọi** thành viên.

### 11.7 `MilestoneCarryOvers` [audit] 🆕

Một hạng mục không đạt được chuyển từ một quyết định sang mốc `SecondDefense`, kèm chuỗi minh chứng. · Phục vụ: `FR-TRI-14`, `BR-19`
Khoá nghiệp vụ: `TargetRoundId`, `TeamId`, `StudentId`, `ItemCode`

| Cột | Kiểu | Ràng buộc | Ý nghĩa |
| --- | --- | --- | --- |
| Id | int | PK | |
| TargetRoundId | int | NOT NULL, FK → `AssessmentRounds` | *(app)* Mốc `SecondDefense` |
| TeamId | int | NOT NULL, FK → `Teams` | |
| StudentId | int | NULL, FK → `Students` | NULL khi hạng mục phạm vi Team |
| SourceDecisionId | int | NOT NULL, FK → `MilestoneDecisions` | *(app)* Đã `Published`. Tiêu chí lấy từ `FrameworkId` của quyết định này |
| ItemKind | nvarchar(30) | NOT NULL | `Claim` · `ScoreComponent` |
| ItemCode | nvarchar(20) | NOT NULL | Mã nhận định hoặc mã thành phần điểm không đạt |
| Reason | nvarchar(1000) | NOT NULL | |
| Status | nvarchar(30) | NOT NULL | `Pending` · `Scheduled` · `Resolved` · `Failed` — chủ: `FR-TRI-14` |
| ResolvedByDecisionId | int | NULL, FK → `MilestoneDecisions` | Quyết định Council 2 đã kết luận hạng mục |
| CreatedByUserId | int | NULL, FK → `Users` | NULL khi job tạo |
| CreatedAt | datetime2 | NOT NULL | |

Index: UNIQUE (TargetRoundId, TeamId, StudentId, ItemCode).
*(app)* Bộ minh chứng đã `Sealed` của mốc nguồn vẫn truy cập được, **không mở lại** niêm phong (`BR-19`); Council 2 chỉ chấm hạng mục đã chuyển. ⚠ Hai mốc nguồn, `OutcomeMode` của Council 2, và nguồn `FR-TRI-10 = Failed` còn mở — SRS §5.3 #23.

### 11.8 `GeneratedReports` [technical] ✏️ ✅

File hệ thống sinh ra, và **job xuất bất đồng bộ** sinh ra chúng. · Phục vụ: `FR-OBS-08`, `FR-TRI-09`, `FR-TRI-13`, `FR-USR-06`, `FR-RPT-02`, `FR-RPT-05`

| Cột | Kiểu | Ràng buộc | Ý nghĩa |
| --- | --- | --- | --- |
| Id | int | PK | |
| ReportType | nvarchar(30) | NOT NULL | `EvidenceDossier` · `Minutes` · `RevisionRequests` · `RoundSummary` · `ResearchDataset` · 🆕 `PermissionReport` · 🆕 `ScoreSheet` |
| Status | nvarchar(30) | NOT NULL | 🆕 `Queued` · `Running` · `Succeeded` · `Failed` |
| Parameters | nvarchar(max) | NULL, JSON | 🆕 Bộ lọc của lần xuất (kỳ, mốc, nhóm, role, định dạng) |
| TeamId | int | NULL, FK → `Teams` | |
| RoundId | int | NULL, FK → `AssessmentRounds` | |
| FileName | nvarchar(255) | NULL | ✏️ NULL tới khi `Succeeded` |
| StorageKey | nvarchar(500) | NULL | ✏️ NULL tới khi `Succeeded` |
| ErrorMessage | nvarchar(max) | NULL | 🆕 |
| GeneratedByUserId | int | NULL, FK → `Users` | NULL khi job tự sinh |
| CreatedAt | datetime2 | NOT NULL | |
| CompletedAt | datetime2 | NULL | 🆕 |

CHECK: `Status <> 'Succeeded' OR (StorageKey IS NOT NULL AND FileName IS NOT NULL)`; `ReportType` và `Status` trong danh sách giá trị ở trên (khai đủ 7 loại ngay để module sau không phải đổi CHECK).
Index: (ReportType, CreatedAt) — liệt kê các lần xuất của một loại, mới nhất trước. FK `TeamId`, `RoundId`, `GeneratedByUserId` đều `Restrict`.
*Hiện thực (migration `UsrPermissionReport`)*: `FR-USR-06` là chủ đầu tiên. Với `PermissionReport`, `Parameters` = `{termId, roundId, teamId, role, format}`; `TeamId`, `RoundId` lấy từ bộ lọc.
*(app)* Lần tải file `PermissionReport` và `ResearchDataset` ghi `AuditLogs` với `Action = Export` (API §1.9).

---

## 12. SYS — System

### 12.1 `AuditLogs` [technical] ✅

Log thay đổi chỉ thêm, ghi bởi `SaveChangesInterceptor` của EF Core. · Phục vụ: `FR-USR-03`, `NFR-13`

| Cột | Kiểu | Ràng buộc | Ý nghĩa |
| --- | --- | --- | --- |
| Id | bigint | PK, IDENTITY | |
| UserId | int | NULL | NULL = hành động của hệ thống. **Cố ý không có FK** (v3.7 ghi FK → `Users`): audit log phải sống độc lập với dữ liệu nó ghi lại — `AuditLogConfiguration` |
| Action | nvarchar(50) | NOT NULL | `Create` · `Update` · `Delete` · `Login` · `Export` … |
| EntityType | nvarchar(100) | NOT NULL | |
| EntityId | nvarchar(64) | NOT NULL | Chuỗi vì có khoá kép |
| OldValues | nvarchar(max) | NULL, JSON | |
| NewValues | nvarchar(max) | NULL, JSON | |
| IpAddress | nvarchar(45) | NULL | |
| CreatedAt | datetime2 | NOT NULL | |

Index: `IX_AuditLogs_Entity` (EntityType, EntityId) · `IX_AuditLogs_UserId_CreatedAt` (UserId, CreatedAt).
Không có endpoint ghi (API §4.1). Mọi đường ghi đi vòng interceptor (raw SQL, `ExecuteUpdate`, bulk) là **lỗi** (`NFR-13`).

### 12.2 `Notifications` [technical]

· Phục vụ: `FR-RPT-04`, `FR-ANL-04`

| Cột | Kiểu | Ràng buộc | Ý nghĩa |
| --- | --- | --- | --- |
| Id | int | PK | |
| UserId | int | NOT NULL, FK → `Users` | |
| Type | nvarchar(50) | NOT NULL | Ví dụ `SchedulePublished`, `Sealed`, `DecisionPublished`, `CarriedOverToCouncil2` |
| Title | nvarchar(200) | NOT NULL | |
| Body | nvarchar(1000) | NULL | |
| LinkUrl | nvarchar(500) | NULL | |
| IsRead | bit | NOT NULL, default 0 | |
| CreatedAt | datetime2 | NOT NULL | |
| ReadAt | datetime2 | NULL | |

Index: (UserId, IsRead, CreatedAt).

### 12.3 `SystemSettings` [technical] ✅

Cấu hình khoá–giá trị. **Không bao giờ chứa secret** (`FR-USR-02`, `NFR-08`). · Phục vụ: `FR-USR-02`, `FR-USR-05`, `FR-AI-05`

| Cột | Kiểu | Ràng buộc | Ý nghĩa |
| --- | --- | --- | --- |
| Key | nvarchar(100) | PK | |
| Value | nvarchar(max) | NOT NULL | |
| Description | nvarchar(500) | NULL | |
| IsRequired | bit | NOT NULL | **Có trong code, không có ở v3.7**: khoá bắt buộc không xoá được, chỉ sửa giá trị |
| UpdatedByUserId | int | NULL | Migration hiện tại không khai FK |
| UpdatedAt | datetime2 | NOT NULL | |

Khoá đang được code đọc (`SystemSettingKeys`) và seed bởi `DatabaseSeeder`:

| Key | Ý nghĩa |
| --- | --- |
| `ai.enabled` | **Giá trị mặc định** của `Terms.AiEnabled` khi tạo kỳ mới. Công tắc thật theo kỳ nằm ở `Terms` (v3.8) |

Khoá dự kiến (chưa có trong code): `ai.model`, `ai.round_token_budget` (`NFR-27`) — cùng `FR-USR-02`, lùi tới module AI.

**v3.8 bỏ ba khoá `privacy.*`** (`notice_version`, `notice_text`, `notice_effective_at`): một khoá chỉ giữ được **một** phiên bản, nên nội dung cũ mất khi đăng phiên bản mới. Thay bằng bảng `PrivacyNoticeVersions` (§12.5).

### 12.4 `PrivacyNoticeAcknowledgements` [technical] ✅

Xác nhận của từng người với một phiên bản thông báo xử lý dữ liệu — bằng chứng người dùng được thông báo trước khi dữ liệu đi qua AI. · Phục vụ: `FR-USR-05`, `BR-38`

| Cột | Kiểu | Ràng buộc | Ý nghĩa |
| --- | --- | --- | --- |
| UserId | int | PK, FK → `Users` (cascade) | |
| NoticeVersion | int | PK, FK → `PrivacyNoticeVersions` (restrict) | ✏️ Phiên bản đã xác nhận. v3.7 là `nvarchar(20)` tự do, không trỏ vào đâu. ✅ Migration `PrivacyNoticeVersions` — migration đó **xoá** bản xác nhận và ba khoá `privacy.*` cũ thay vì chuyển đổi (chỉ chấp nhận được vì hệ thống chưa deploy; xem comment `ACID tradeoff` trong migration) |
| AcknowledgedAt | datetime2 | NOT NULL | |
| IpAddress | nvarchar(45) | NULL | |
| ResearchConsent | bit | NOT NULL, default 0 | 🆕 ✅ Migration `PrivacyNoticeResearchConsent`. Đồng ý cho dữ liệu dùng trong nghiên cứu (RQ2) — tuỳ chọn, **không** chặn việc dùng nền tảng; dòng có `AcknowledgedAt` mới nhất của người đó là hiệu lực; đổi ý thì sửa dòng đó (vết ở `AuditLogs`). Phục vụ `FR-USR-05`, `FR-RPT-05` |

### 12.5 `PrivacyNoticeVersions` [technical] 🆕 ✅

Mọi phiên bản của thông báo xử lý dữ liệu, lưu nguyên vẹn — bản xác nhận là bằng chứng người dùng đã được thông báo về **nội dung nào**, nên nội dung cũ không được mất. Thay ba khoá `privacy.*` của `SystemSettings`. · Phục vụ: `FR-USR-05`, `BR-38`
Khoá nghiệp vụ: `Version`

| Cột | Kiểu | Ràng buộc | Ý nghĩa |
| --- | --- | --- | --- |
| Version | int | PK (không IDENTITY) | 1, 2, 3… — nền tảng cấp `max + 1` trong transaction; PK chặn hai lần đăng song song cùng số |
| DataCollected | nvarchar(2000) | NOT NULL | Mục 1 — lưu những dữ liệu gì |
| Purposes | nvarchar(2000) | NOT NULL | Mục 2 — để làm gì |
| Retention | nvarchar(1000) | NOT NULL | Mục 3 — lưu bao lâu |
| LlmDisclosure | nvarchar(2000) | NOT NULL | Mục 4 — tài liệu và mã nguồn được gửi cho nhà cung cấp LLM nào |
| Contact | nvarchar(500) | NOT NULL | Mục 5 — liên hệ ai |
| ContentMarkdown | nvarchar(max) | NOT NULL | Nội dung hiển thị, nền tảng ghép từ 5 mục; lưu lại để bản hiển thị không đổi khi khuôn ghép đổi |
| EffectiveAt | datetime2 | NOT NULL | Bắt đầu hiệu lực; mặc định là lúc đăng |
| PublishedAt | datetime2 | NOT NULL | |
| PublishedByUserId | int | NULL, FK → `Users` | NULL với phiên bản seed lúc deploy |
| WithdrawnAt | datetime2 | NULL | Rút lại khi **chưa** hiệu lực. Không xoá dòng: số phiên bản đã cấp không bao giờ dùng lại |
| WithdrawnByUserId | int | NULL, FK → `Users` | |

CHECK: `(WithdrawnAt IS NULL AND WithdrawnByUserId IS NULL) OR (WithdrawnAt IS NOT NULL AND WithdrawnByUserId IS NOT NULL)` · `WithdrawnAt IS NULL OR WithdrawnAt < EffectiveAt`.
Index: (EffectiveAt) WHERE WithdrawnAt IS NULL.
*(app)* **Phiên bản hiện hành** = phiên bản chưa rút có `EffectiveAt` muộn nhất mà **đã tới**. **Phiên bản chờ** = phiên bản chưa rút có `EffectiveAt` trong tương lai — tối đa **một**. Phiên bản mới phải có `EffectiveAt` **sau** phiên bản hiện hành. Đã hiệu lực thì không sửa, không rút. Người dùng xác nhận được phiên bản **hiện hành** hoặc phiên bản **chờ**; rút phiên bản chờ không xoá các bản xác nhận sớm của nó.

---

## 13. Quan hệ (physical, không thuộc tính)

Chia theo cụm để đọc được. Bảng có mặt ở nhiều cụm là cùng một bảng. Bản số theo nullability của FK.

**Cụm 1 — Identity & academic setup**

```mermaid
erDiagram
    Users ||--o{ UserRoles : ""
    Roles ||--o{ UserRoles : ""
    Users ||--o| Students : ""
    Users ||--o| Lecturers : ""
    Users ||--o{ RefreshTokens : ""
    RefreshTokens |o--o| RefreshTokens : "ReplacedByTokenId"
    Users ||--o{ PasswordResetTokens : ""
    Users ||--o{ PrivacyNoticeAcknowledgements : ""
    PrivacyNoticeVersions ||--o{ PrivacyNoticeAcknowledgements : ""
    Terms ||--o{ Teams : ""
    Terms ||--o{ ImportBatches : ""
    ImportBatches |o--o{ Teams : ""
    Teams ||--|{ TeamMembers : ""
    Students ||--o{ TeamMembers : ""
    Teams ||--|{ TeamSupervisors : ""
    Lecturers ||--o{ TeamSupervisors : ""
    Terms ||--o{ AssessmentRounds : ""
    AssessmentRounds |o--o{ AssessmentRounds : "SourceRoundId"
    AssessmentRounds ||--|{ RoundCouncilRoles : ""
    AssessmentRounds ||--o{ RoundRequiredArtifactTypes : ""
    ArtifactTypes ||--o{ RoundRequiredArtifactTypes : ""
    Terms ||--o{ OgaComponents : ""
    Terms ||--o{ TermClones : "Source / Target"
```

**Cụm 2 — Scope & framework**

```mermaid
erDiagram
    Teams ||--o{ RegistrationFormVersions : ""
    RegistrationFormVersions ||--o{ RegistrationFormChanges : ""
    ActionItems |o--o{ RegistrationFormChanges : "ReasonActionItemId"
    RegistrationFormVersions ||--o{ RegisteredFeatures : ""
    Teams ||--o{ UseCases : ""
    RegisteredFeatures |o--o{ UseCases : ""
    Teams ||--o{ DemoWorkflows : ""
    DemoWorkflows ||--o{ DemoWorkflowUseCases : ""
    UseCases ||--o{ DemoWorkflowUseCases : ""
    AssessmentFrameworks |o--o{ AssessmentRounds : ""
    AssessmentFrameworks |o--o{ AssessmentFrameworks : "SupersedesFrameworkId"
    AssessmentFrameworks ||--o{ ClaimDefinitions : ""
    ClaimDefinitions ||--|{ ClaimSources : ""
    ClaimDefinitions ||--o{ ClaimStandardRefs : ""
    AssessmentFrameworks ||--o{ ScoreComponents : ""
```

**Cụm 3 — Scheduling & evidence**

```mermaid
erDiagram
    AssessmentRounds ||--o{ TimeSlots : ""
    Lecturers ||--o{ LecturerAvailabilities : ""
    TimeSlots ||--o{ LecturerAvailabilities : ""
    Teams ||--o{ TeamAvailabilities : ""
    TimeSlots ||--o{ TeamAvailabilities : ""
    AssessmentRounds ||--o{ ScheduleRuns : ""
    AssessmentRounds ||--o{ Councils : ""
    ScheduleRuns |o--o{ Councils : ""
    Councils ||--|{ CouncilMembers : ""
    Lecturers ||--o{ CouncilMembers : ""
    Councils ||--o{ CouncilSlots : ""
    TimeSlots ||--o{ CouncilSlots : ""
    Rooms |o--o{ CouncilSlots : ""
    CouncilSlots ||--o{ ReviewSessions : ""
    Teams ||--o{ ReviewSessions : ""
    Teams ||--o{ Submissions : ""
    AssessmentRounds ||--o{ Submissions : ""
    Submissions ||--o{ SubmissionArtifacts : ""
    ArtifactTypes ||--o{ SubmissionArtifacts : ""
    Teams ||--o{ TeamRepositories : ""
```

**Cụm 4 — Observations, AI, analytics**

```mermaid
erDiagram
    ClaimDefinitions ||--o{ ClaimObservations : ""
    Teams ||--o{ ClaimObservations : ""
    Students |o--o{ ClaimObservations : ""
    AiAssessmentRuns |o--o{ ClaimObservations : ""
    AnalyticsSnapshots |o--o{ ClaimObservations : ""
    Teams ||--o{ ContributionDeclarations : ""
    Students ||--o{ ContributionDeclarations : ""
    ReviewSessions ||--o{ DemoIssues : ""
    DemoWorkflows |o--o{ DemoIssues : ""
    Students ||--o{ OgaScores : ""
    ReviewSessions ||--o{ AttendanceRecords : ""
    ReviewSessions ||--o{ SessionMinuteEntries : ""
    ReviewSessions ||--o{ DefenseScores : ""
    ScoreComponents ||--o{ DefenseScores : ""
    Students |o--o{ DefenseScores : ""
    Submissions ||--o{ AiAssessmentRuns : ""
    AiAssessmentRuns ||--o{ AiClaimResults : ""
    AiAssessmentRuns ||--o{ AiFindings : ""
    TeamRepositories ||--o{ RepoCommits : ""
    TeamRepositories ||--o{ RepoPullRequests : ""
    TeamRepositories ||--o{ AnalyticsSnapshots : ""
    Submissions |o--o{ AnalyticsSnapshots : ""
    AnalyticsSnapshots ||--o{ MetricValues : ""
    MetricDefinitions ||--o{ MetricValues : ""
```

**Cụm 5 — Triangulation & decision**

```mermaid
erDiagram
    ClaimDefinitions ||--o{ ClaimResults : ""
    Teams ||--o{ ClaimResults : ""
    Teams ||--o{ MilestoneDecisions : ""
    AssessmentRounds ||--o{ MilestoneDecisions : ""
    AssessmentFrameworks ||--o{ MilestoneDecisions : "FrameworkId"
    MilestoneDecisions ||--o{ DecisionApprovals : ""
    Lecturers ||--o{ DecisionApprovals : ""
    MilestoneDecisions ||--o{ DecisionStudentOutcomes : ""
    Students ||--o{ DecisionStudentOutcomes : ""
    MilestoneDecisions ||--o{ ActionItems : ""
    SubmissionArtifacts |o--o{ ActionItems : "ResponseArtifactId"
    MilestoneDecisions ||--o{ DefenseScoreAggregates : ""
    ScoreComponents ||--o{ DefenseScoreAggregates : ""
    MilestoneDecisions ||--o{ MilestoneCarryOvers : "SourceDecisionId"
    AssessmentRounds ||--o{ MilestoneCarryOvers : "TargetRoundId"
    Teams ||--o{ GeneratedReports : ""
```

---

## 14. Trạng thái và quy tắc *(app)*

### 14.1 Cột trạng thái ↔ function làm chủ

Giá trị trong database **trùng đúng** tên trạng thái trong state machine diagram của Report 4 (SRS §3.1.6).

| Bảng.Cột | Giá trị | Chủ |
| --- | --- | --- |
| `AssessmentRounds.Status` | `Draft` · `SlotRegistration` · `Scheduling` · `Submission` · `Reviewing` · `Closed` | `FR-ACD-08`; `Scheduling → Submission`: `FR-SCH-10` |
| `AssessmentFrameworks.Status` | `Draft` · `Published` · `Archived` | `FR-FWK-04`, `05` |
| `RegistrationFormVersions.Status` | `Draft` · `Submitted` · `Approved` · `Baseline` | `FR-REG-02`…`05` |
| `Submissions.Status` | `Draft` · `Finalized` · `Sealed` | `FR-EVD-04`, `05`, `08` |
| `ReviewSessions.Status` | `Scheduled` · `InProgress` · `Completed` · `Cancelled` | `FR-OBS-10`; `FR-SCH-12` |
| `ClaimObservations.Status` | `Declared` · `Confirmed` · `Recorded` · `Unavailable` | `FR-OBS-01`…`07`; `FR-TRI-01`; `BR-34` |
| `ClaimResults.Status` | `Pending` · `SingleSource` · `Consistent` · `Conflict` · `Resolved` | `FR-TRI-02`, `04` |
| `AiAssessmentRuns.Status` | `Queued` · `Running` · `Succeeded` · `Failed` | `FR-AI-01`, `02` |
| `AiFindings.Status` | `Open` · `Confirmed` · `Dismissed` | `FR-AI-03`, `04` |
| `MilestoneDecisions.Status` | `Draft` · `PendingApproval` · `Approved` · `Published` | `FR-TRI-06`, `08`, `09` |
| `MilestoneDecisions.FollowUpResult` | `Completed` · `Failed` | `FR-TRI-10` |
| `ActionItems.Status` | `Open` · `Submitted` · `Verified` · `Rejected` | `FR-TRI-07`, `11`, `12` |
| `UseCases.TeamStatus` | `NotStarted` · `InProgress` · `Completed` · `Dropped` | `FR-REG-06`; `BR-33` |
| `MilestoneCarryOvers.Status` 🆕 | `Pending` · `Scheduled` · `Resolved` · `Failed` | `FR-TRI-14` |
| `GeneratedReports.Status` 🆕 | `Queued` · `Running` · `Succeeded` · `Failed` | job xuất của `FR-USR-06`, `FR-RPT-02`, `05`, `FR-OBS-08` |
| Kết luận (`SuggestedOutcome`, `Outcome`, `EffectiveOutcome`) | `Pass` · `PassWithRevisions` · `RetakeDefense2` · `Redo` | `FR-TRI-05`, `06`, `10`, `13`; `BR-28` |

### 14.2 Checklist quy tắc *(app)* — mỗi dòng một unit test

**45 quy tắc** (32 của v3.7 + 13 của v3.8). Danh sách tiếng Việt có đánh số ở `triassess-business-rules` §10 phải giữ **giống hệt** danh sách này.

| # | Quy tắc | Bảng |
| --- | --- | --- |
| 1 | `BR-02` GVHD không ngồi bất kỳ vai nào trong hội đồng của nhóm mình | `CouncilMembers`, `TeamSupervisors`, `ReviewSessions` |
| 2 | Số thành viên mỗi vai khớp `RoundCouncilRoles` | `CouncilMembers`, `RoundCouncilRoles` |
| 3 | `BR-12` `ReviewerPolicy` trên vai Reviewer (`KeepAtLeastOne`, `AllNew`) | `CouncilMembers`, `ReviewSessions` |
| 4 | `BR-04` Đúng `RequiredTeamSlots` slot, một transaction, trước hạn chung | `TeamAvailabilities`, `AssessmentRounds` |
| 5 | `BR-05` Thao tác ghi của nhóm chỉ leader làm | `TeamAvailabilities`, `Submissions`, `RegistrationFormVersions`, `UseCases`, `DemoWorkflows`, `ContributionDeclarations` |
| 6 | `BR-13` Tối đa 2 GVHD | `TeamSupervisors` |
| 7 | `BR-17` Version = max + 1 theo tag, dưới khoá dòng submission | `SubmissionArtifacts`, `Submissions` |
| 8 | `BR-18`/`19` Upload, finalize, huỷ finalize, job niêm phong (idempotent) | `Submissions` |
| 9 | `BR-21` Mốc chỉ trỏ khung `Published`; `Published` chỉ đọc | `AssessmentRounds`, `AssessmentFrameworks` |
| 10 | `BR-22` Không nguồn Industry AI cho nhận định `Individual` | `ClaimSources`, `ClaimDefinitions` |
| 11 | `BR-25` v1.0 bất biến; không phiên bản sau baseline; baseline trước hạn của kỳ | `RegistrationFormVersions`, `Terms` |
| 12 | `BR-26` 4–7 workflow, có nhánh ngoại lệ, chốt sau Review 2 | `DemoWorkflows` |
| 13 | TRI-2: đồng thuận theo kiểu giá trị và dung sai | `ClaimObservations`, `ClaimResults` |
| 14 | `BR-28` Gợi ý = mức trần xấu nhất; kết luận không tốt hơn | `ClaimResults`, `MilestoneDecisions` |
| 15 | `BR-35` Mức trần Team giới hạn mọi sinh viên; mức trần Student chỉ sinh viên đó; sinh viên không tốt hơn nhóm | `ClaimDefinitions`, `DecisionStudentOutcomes` |
| 16 | `BR-36` OGA hiện tại = trung bình có trọng số các phần đã chấm; tổng trọng số = 100 | `OgaComponents`, `OgaScores` |
| 17 | `BR-38` Mọi request trừ đăng nhập và chính thông báo bị chặn tới khi xác nhận phiên bản hiện hành | `PrivacyNoticeAcknowledgements`, `SystemSettings` |
| 18 | `BR-39` Điều kiện cá nhân tính lại khi OGA hoặc điểm danh đổi; lưu mã lý do | `ClaimResults`, `DecisionStudentOutcomes` |
| 19 | `BR-40` Quan sát Internal ghi tay chỉ đọc sau niêm phong | `ClaimObservations`, `Submissions` |
| 20 | `BR-41` Chỉ mục đã xác minh mới đổi giá trị External khi chốt | `ClaimResults` |
| 21 | `BR-42` SHA bản demo so với commit đã niêm phong | `ReviewSessions`, `Submissions` |
| 22 | `BR-29` Công bố trong `DecisionPublishHours` (cảnh báo khi trễ) | `MilestoneDecisions` |
| 23 | `BR-30` Theo dõi tại `RevisionDueAt` → `EffectiveOutcome = Redo` (nhóm và từng sinh viên) nếu mục Mandatory chưa `Verified` | `MilestoneDecisions`, `ActionItems`, `DecisionStudentOutcomes` |
| 24 | `BR-31` Bằng chứng Industry ẩn khỏi hội đồng tới `JudgmentLockedAt`; chụp `InitialValue` | `ReviewSessions`, `ClaimObservations` |
| 25 | `BR-32` Mốc binding: không nhận định bắt buộc nào `Conflict`/`Pending` khi gửi duyệt | `ClaimResults`, `MilestoneDecisions` |
| 26 | Duyệt = mọi thành viên; sửa hoặc từ chối xoá sạch chữ ký | `DecisionApprovals` |
| 27 | Tổng tỉ lệ đóng góp = 100 | `ContributionDeclarations` |
| 28 | `AssessmentRounds.FrameworkId` trỏ khung `Published` cùng `MilestoneType` | `AssessmentRounds`, `AssessmentFrameworks` |
| 29 | `FR-ACD-08` Trạng thái mốc đi theo thứ tự, không nhảy cóc; `Closed` chỉ khi mọi lượt `Completed`/`Cancelled` và mọi quyết định `Published` | `AssessmentRounds`, `ReviewSessions`, `MilestoneDecisions` |
| 30 | `BR-31` (mở rộng) Kết quả AI, phát hiện AI, dashboard Analytics giữ lại khỏi hội đồng tới `JudgmentLockedAt` | `AiClaimResults`, `AiFindings`, `MetricValues`, `ReviewSessions` |
| 31 | `BR-27` Quyết định `OutcomeMode = None` để trống phần kết luận và không có `DecisionStudentOutcomes`; không áp `BR-28` | `MilestoneDecisions`, `DecisionStudentOutcomes`, `AssessmentRounds` |
| 32 | `FR-SCH-12`/`13` Huỷ cần lý do, bị từ chối khi quyết định đã `Approved`/`Published`; thay người chỉ khi mọi lượt còn `Scheduled`; cả hai dùng chung validator `BR-02`/`BR-12` | `ReviewSessions`, `CouncilMembers`, `MilestoneDecisions` |
| 33 | `FR-FWK-01`/`04` Tổng `WeightPercent` của `ScoreComponents` một khung = 100; khung `DefenseCommittee` có ≥ 1 thành phần | `ScoreComponents`, `AssessmentFrameworks` |
| 34 | `FR-TRI-13` Chấm điểm bị từ chối khi `JudgmentLockedAt` null hoặc mốc không `ScoreMatrix` | `DefenseScores`, `ReviewSessions`, `AssessmentRounds` |
| 35 | `FR-TRI-13` Gửi duyệt bị chặn khi thành phần chưa đủ điểm của mọi thành viên; điểm tổng là trung bình **có trọng số** trên thành phần đã có điểm | `DefenseScores`, `DefenseScoreAggregates`, `DecisionStudentOutcomes` |
| 36 | `BR-35` vẫn áp ở `ScoreMatrix` | `DecisionStudentOutcomes`, `MilestoneDecisions` |
| 37 | `FR-TRI-14` Chỉ chuyển từ quyết định `Published`; Council 2 chỉ chấm hạng mục đã chuyển; không mở lại niêm phong cũ | `MilestoneCarryOvers`, `MilestoneDecisions`, `Submissions` |
| 38 | `FR-FWK-07` `MilestoneDecisions.FrameworkId` + `FrameworkVersion` chép lúc soạn, không đọc lại từ mốc | `MilestoneDecisions`, `AssessmentRounds` |
| 39 | `FR-OBS-11` Sửa dòng biên bản của người khác chỉ `Chair`/`Secretary`; xung đột `RowVersion` trả 409, không ghi đè | `SessionMinuteEntries` |
| 40 | `FR-ACD-09` Clone không mang ngày, slot, lịch rảnh, hội đồng, kết quả; `SourceRoundId` ánh xạ lại trong kỳ đích; kỳ đích chưa có mốc | `AssessmentRounds`, `TermClones` |
| 41 | `FR-USR-06` Báo cáo phân quyền phát hiện vi phạm `BR-02` và sai số lượng vai so với `RoundCouncilRoles` | `TeamSupervisors`, `CouncilMembers`, `RoundCouncilRoles` |
| 42 | `FR-EVD-05` Niêm phong đặt `IsIncomplete = 1` khi thiếu tag bắt buộc hoặc chưa có artifact; lượt review không bị huỷ vì thiếu tài liệu | `Submissions`, `SubmissionArtifacts`, `RoundRequiredArtifactTypes`, `ReviewSessions` |
| 43 | `FR-RPT-05` Bộ dữ liệu nghiên cứu loại mọi dòng có người liên quan chưa đồng ý (`ResearchConsent` của bản xác nhận mới nhất) | `PrivacyNoticeAcknowledgements`, `ClaimObservations`, `GeneratedReports` |
| 44 | `FR-USR-01` Luôn còn ít nhất một Admin đang hoạt động — kiểm và ghi trong **một transaction**; `Student`/`Lecturer` không cấp tay; `ProgramManager` cần hồ sơ giảng viên; `Admin` không cấp cho sinh viên | `UserRoles`, `Users`, `Lecturers` |
| 45 | `FR-USR-05` Số phiên bản = max + 1 trong transaction; thời điểm hiệu lực tăng dần; tối đa một phiên bản chờ; chỉ rút được phiên bản chưa hiệu lực; phiên bản hiện hành = phiên bản chưa rút có `EffectiveAt` muộn nhất đã tới | `PrivacyNoticeVersions`, `PrivacyNoticeAcknowledgements` |

---

## 15. Lệch giữa tài liệu và code đã hiện thực

Mười bảng của AUTH/USR, **13 bảng của đợt ACD**, **6 bảng của đợt REG**, **4 bảng của đợt FWK**, **11 bảng của đợt SCH** và **2 bảng của đợt EVD** đã có migration. So với v3.7 và với file này:

| Chỗ | Code (migration) | Tài liệu | Xử lý |
| --- | --- | --- | --- |
| `SystemSettings.IsRequired` | Có | v3.7 không có | **Đã ghi vào file này** — code đúng |
| FK của `AuditLogs.UserId`, `SystemSettings.UpdatedByUserId` | Không khai FK | v3.7 ghi FK → `Users` | **Code đúng, có chủ ý** với `AuditLogs` (log sống độc lập với dữ liệu); `SystemSettings` theo cùng cách. Không thêm FK |
| `RefreshTokens.RevokedAt` | Concurrency token | v3.7 không nói | Đã ghi ở §2.4 |
| `Users.FailedLoginCount`, `Users.LockoutEndAt` | Concurrency token (migration `UserLoginCountersConcurrencyTokens`) | v3.7 không nói | Đã ghi ở §2.1 — sửa lỗi bộ đếm sai bị ghi đè khi đăng nhập song song (`NFR-06`) |
| Tên index | `UX_*` (unique), `IX_*` | v3.7 không đặt tên | Theo tên trong code; bảng mới dùng cùng quy ước |
| CHECK constraint | Chưa có trên 10 bảng đã migrate | v3.7 khai vài CHECK cho bảng chưa làm | Bảng mới phải khai CHECK trong EF configuration (`ToTable(t => t.HasCheckConstraint(...))`) |
| `PrivacyNoticeVersions`; `PrivacyNoticeAcknowledgements.NoticeVersion` → `int` FK | ✅ Có (migration `PrivacyNoticeVersions`) | v3.8 (SRS 1.2) | Đã khớp. Index `IX_PrivacyNoticeAcknowledgements_NoticeVersion` do EF tạo cho FK — không có trong tài liệu nhưng cần cho truy vấn "ai đã xác nhận phiên bản N" |
| `PrivacyNoticeAcknowledgements.ResearchConsent` | ✅ Có (migration `PrivacyNoticeResearchConsent`) | v3.8 thêm (phiếu v1.1 §3.3c) | Đã khớp — kèm `POST /privacy-notice/acknowledge` nhận `researchConsent` và `PUT /me/research-consent` |

| **Đợt ACD** (migration `AcdAcademicSetup`) | 13 bảng: 9 bảng ACD (§3.1–3.9) **+ 4 bảng của module khác** — `AssessmentFrameworks` (FWK §5.1), `ArtifactTypes` (EVD §7.1), `OgaComponents` và `OgaScores` (OBS §8.4, §8.5) | Tài liệu xếp 4 bảng đó vào module khác | **Code đúng, có chủ ý**: `AssessmentRounds.FrameworkId` và `RoundRequiredArtifactTypes.ArtifactTypeCode` là khoá ngoại nên bảng đích phải tồn tại trước; `OgaComponents` là bảng của chính `FR-ACD-07`; `OgaScores` cần có để hiện thực được *"khoá cấu hình OGA khi kỳ đã có điểm đầu tiên"*. Sau đợt FWK thì `AssessmentFrameworks` đã có endpoint của module sở hữu (§1 đổi 🟡 → ✅); `ArtifactTypes` và `OgaScores` vẫn còn 🟡 |
| CHECK constraint trên cột `decimal` | `CAST([cột] AS REAL)` rồi mới so sánh — `CK_OgaComponents_WeightPercent`, `CK_OgaComponents_MinPartScore`, `CK_OgaScores_Score`, và cả nhóm `CK_ClaimDefinitions_Tolerance`, `CK_ScoreComponents_*` của đợt FWK | Tài liệu viết `BETWEEN 0 AND 10` trực tiếp | **Code đúng, bắt buộc**: SQL Server lưu `decimal` là số, nhưng SQLite (provider của test tích hợp) lưu nó là TEXT, và trong SQLite mọi TEXT đều **lớn hơn** mọi số — `'2' BETWEEN 0 AND 10` là FALSE. Không CAST thì constraint chặn đúng những dòng hợp lệ, và chỉ chặn ở test |
| `ArtifactTypes` | Seed đúng **13 tag** của §7.1 bằng `HasData` trong migration | §7.1 | **Đã khớp.** Bộ tag bắt buộc **theo từng mốc** thì vẫn chờ chốt (SRS §5.3 #22), nên mốc mới KHÔNG tự có tag nào — PM khai bằng `PUT /rounds/{id}/required-artifact-types` |
| **Đợt FWK** (migration `FwkClaimCatalog`) | 4 bảng: `ClaimDefinitions` (§5.2), `ClaimSources` (§5.3), `ClaimStandardRefs` (§5.4), `ScoreComponents` (§5.5). `AssessmentFrameworks` không đổi schema — chỉ chuyển EF configuration của nó sang `FrameworkConfigurations.cs` của module sở hữu | §5 | **Đã khớp §5.** Không đổi cột nào của `AssessmentFrameworks` so với lúc migrate ở đợt ACD |
| `ClaimSources` | Khoá chính GHÉP `(ClaimDefinitionId, Source)`, không có cột `Id` | §5.3 ghi `ClaimDefinitionId` và `Source` là PK | **Đã khớp.** Khoá ghép CHÍNH LÀ khoá nghiệp vụ, nên không cần cột `Id` riêng — đây là ngoại lệ có chủ ý với quy ước "khoá chính `int IDENTITY`" của §0 |
| `ClaimSources.CheckKey` | CHECK `CK_ClaimSources_DerivedHasCheckKey`: `Origin <> 'Derived' OR CheckKey IS NOT NULL` | §5.3 chỉ nêu bằng chữ | **Code chặt hơn tài liệu, có chủ ý**: nguồn `Derived` không có `CheckKey` sẽ không bao giờ sinh quan sát nào, và nhận định đứng ở `Pending` mà không ai biết tại sao |
| Danh mục `CheckKey` | Hằng số `FrameworkCheckKeys` ở Domain (15 rule key + 6 metric key + 6 AI check key) | §5.3 nói "không có bảng danh mục" | **Code đúng, có chủ ý.** Khi có `MetricDefinitions` (ANL) và bộ AI check key (`FR-AI-02`), chỉ `IsKnown` tra thêm hai nguồn đó; mã lỗi `CLAIM_SOURCE_CHECK_KEY_UNKNOWN` không đổi ⚠ hai key của `C1a` và `C3` còn là đề xuất (SRS §5.3 #5) |
| Xoá nhận định và nguồn | FK `ClaimDefinitions → AssessmentFrameworks`, `ClaimSources → ClaimDefinitions`, `ClaimStandardRefs → ClaimDefinitions`, `ScoreComponents → AssessmentFrameworks` đều `ON DELETE CASCADE` | Tài liệu không nói hành vi xoá | **Code đúng, có chủ ý**: bốn bảng này không sống ngoài khung của chúng, và `BR-21` chặn mọi đường xoá trước khi tới được dòng đã publish — nên không có đường nào xoá mất một nhận định mà `ClaimResults` đang trỏ tới |
| `AuditLogs.Action` | Thêm `RoundTransitioned`, `TermRoundsCloned` | §12.1 chỉ liệt kê 6 giá trị + `GitHubUsernameReleased` | **Code đúng**: hai thao tác này cần ghi **lý do** và **danh sách điều kiện chưa kiểm được**, mà dòng `Update` tự động của interceptor chỉ thấy cột `Status` đổi (`FR-ACD-08`, `FR-ACD-09`) |

| **Đợt REG** (migration `RegScopeAndTraceability`) | 6 bảng REG (§4.1–4.6) — **không** kéo thêm bảng của module khác | §4 | **Đã khớp.** Khác đợt ACD ở chỗ này: hai khoá ngoại đáng ra phải trỏ sang module chưa làm được **bỏ FK** thay vì migrate bảng đích sớm — xem dòng dưới |
| FK của `RegistrationFormChanges.ReasonActionItemId` và `UseCases.AiRunId` | Có cột, **không khai FK** | §4.2 ghi FK → `ActionItems`; §4.4 ghi FK → `AiAssessmentRuns` | **Code đúng, có chủ ý — tạm thời.** `ActionItems` (TRI) trỏ tiếp tới `MilestoneDecisions`, `ClaimDefinitions` và `SubmissionArtifacts` của ba module khác, nên migrate nó sớm chỉ để có FK sẽ kéo theo năm bảng mà REG không dùng; `AiAssessmentRuns` thuộc AI. Thêm FK cùng hai module đó (`FR-TRI-07`, `FR-AI-01`) — CHECK `CK_RegistrationFormChanges_HasReason` vẫn chặn dòng không có căn cứ |
| FK tới `Teams` của `RegistrationFormVersions`, `UseCases`, `DemoWorkflows` | `ON DELETE RESTRICT` | §4.1, §4.4, §4.5 chỉ ghi “FK → Teams” | **Code đúng, bắt buộc** vì hai lý do cộng lại: (1) §0 — không xoá cứng dữ liệu đánh giá, và phạm vi đã duyệt là căn cứ hội đồng đối chiếu; (2) `Cascade` ở đây cộng với `Cascade` của `RegisteredFeatures` và `SetNull` của `UseCases.FeatureId` tạo ra **nhiều đường cascade** cùng tới `Teams`, và SQL Server từ chối tạo bảng (lỗi 1785) — SQLite của test thì không, nên test sẽ xanh trong khi migration production đỏ |
| CHECK mới của `RegistrationFormVersions` | `CK_..._SubmittedHasFile`, `CK_..._ReturnedHasComment`, `CK_..._ApprovedMetadata`, `CK_..._BaselineAt`, `CK_..._Sequence` | §4.1 chỉ nêu bằng chữ | **Code đúng** — suỹ trực tiếp từ tiêu chí chấp nhận của `FR-REG-03` (bắt buộc file + SHA-256) và `FR-REG-04` (trả lại bắt buộc có nhận xét). Viết dài dòng chứ không so hai biểu thức boolean với nhau: SQL Server không có kiểu boolean nên `(a = b) = (c IS NOT NULL)` là lỗi cú pháp ở đó, dù SQLite chấp nhận |
| UNIQUE có điều kiện `UX_RegistrationFormVersions_TeamId_Baseline` | `WHERE [Status] = 'Baseline'` | §4.1 ghi “UNIQUE (TeamId) WHERE Status = 'Baseline'” | **Đã khớp.** Đây là thứ ép `BR-25` *mỗi nhóm một baseline* ở tầng database — `BR-13` cho mỗi nhóm hai GVHD nên hai người có thể cùng bấm chốt, và một lần kiểm trong code là không đủ |
| `AuditLogs.Action` | Thêm `DemoWorkflowsFrozen`, `DemoWorkflowChangedAfterFreeze` | §12.1 | **Code đúng**: chốt danh sách là thao tác trên **cả tập** (interceptor chỉ ghi n dòng `Update` rời rạc), và sửa sau khi chốt cần **căn cứ** của người sửa — cả hai là tiêu chí chấp nhận của `FR-REG-09` |

| **Đợt SCH** (migration `SchSchedulingSchema`) | 11 bảng: 10 bảng SCH (§6.1–6.10) **+ `Submissions` (EVD §7.2)** | Tài liệu xếp `Submissions` vào EVD | **Code đúng, có chủ ý — cùng lý do với `OgaScores` ở đợt ACD**: `LockAt` là tiêu chí chấp nhậ của `FR-SCH-06` (*"áp dụng thì tính LockAt"*), `FR-SCH-07` và `FR-SCH-12` (*"chuyển nhóm thì tính lại LockAt"*) — không có bảng này thì ba tiêu chí đó không hiện thực được và không test được. `Submissions` vẫn 🟡 ở §1 cho tới khi EVD có endpoint |
| `ScheduleRuns.ProposedPlan` | Có — `nvarchar(max)` NULL, JSON | §6.6 không có cột này | **Code đúng, bắt buộc.** `FR-SCH-06` là *"so sánh các lần chạy và áp dụng một"*: phương án phải được LƯU lại, vì hội đồng và lượt review chỉ được tạo thật khi áp dụng (`ReviewSessions` có UNIQUE `(RoundId, TeamId)` nên hai lần chạy không cùng tồn tại ở dạng bản ghi thật). Không lưu thì *"áp dụng lần chạy #3"* chỉ hiện thực được bằng cách chạy lại thuật toán, và PM áp dụng một phương án KHÁC với phương án họ vừa so sánh |
| `ScheduleRuns.AppliedAt` | Có — `datetime2` NULL, CHECK đi cùng `IsApplied` | §6.6 chỉ có `IsApplied` | **Code đúng**: `NFR-13` đòi truy vết, và *lúc nào* lịch được áp dụng là mốc để đọc lại `LockAt` đã tính từ đó |
| `Submissions.RowVersion` | `int` + concurrency token (interceptor tăng) | §0 và §7.2 ghi `rowversion` của SQL Server | **Code đúng, bắt buộc.** Provider SQLite — thứ cả hai bộ test chạy trên — KHÔNG sinh giá trị cho cột `rowversion`, nên cột luôn `NULL` và điều kiện `WHERE RowVersion IS NULL` luôn đúng: mọi test về `409 CONFLICT` sẽ XANH trong khi production thì không. Một `int` do `ConcurrencyTokenInterceptor` tăng cho ra cùng ngự nghĩa trên cả hai provider. Áp cho mọi bảng có `rowversion` ở tài liệu |
| `UX_ReviewSessions_CouncilSlotId_Position` | Có ĐIỀU KIỆN `WHERE [Status] <> 'Cancelled'` | §6.10 ghi UNIQUE không điều kiện | **Code đúng, bắt buộc.** Một lượt `Cancelled` không còn chiếm chỗ (BR-11 đếm theo lượt còn hiệu lực), nên nếu nó vẫn giữ `Position` thì vị trí trống không bao giờ lấp lại được và quy tắc *(app)* `Position ≤ TeamsPerCouncilSlot` bị phá ngay ở lần huỷ đầu tiên |
| `DailySlotTemplates` | Seed đúng **5 khuôn** của `BR-10` bằng `HasData` trong migration | §6.1 | **Đã khớp.** Đổi khuôn KHÔNG ảnh hưởng slot đã sinh — bảo đảm bằng cấu trúc: `TimeSlots` lưu giờ tuyệt đối và **không** có khoá ngoại trỏ về bảng khuôn |
| FK tới `Teams` và `Rooms` của SCH | `ReviewSessions → Teams` và `CouncilSlots → Rooms` là `ON DELETE RESTRICT`; `Councils → ScheduleRuns` là `SET NULL` | §6.7–6.10 chỉ ghi “FK → …” | **Code đúng**: lượt review là dự liệu đánh giá (§0 — không xoá cứng), phòng chỉ vô hiệu hoá (`FR-SCH-08`), và xoá một lần chạy không được xoá hội đồng đã áp dụng |

| **Đợt EVD** (migration `EvdEvidenceSchema`) | 2 bảng: `SubmissionArtifacts` (§7.3), `TeamRepositories` (§7.4). `Submissions` và `ArtifactTypes` không đổi schema — chúng đã được migrate ở đợt SCH và đợt ACD, và nay đều đổi 🟡 → ✅ vì module số hữu đã có endpoint | §7 | **Đã khớp §7** |
| `SubmissionArtifacts` — CHECK mới | `CK_SubmissionArtifacts_HasContent`, `CK_SubmissionArtifacts_SizeBytes`, `CK_SubmissionArtifacts_Version` | §7.3 chỉ nêu bằng chữ | **Code đúng** — suỹ trực tiếp từ §7.3 (phải có `StorageKey` HOẬC `ExternalUrl`) và từ NFR-07 (trần 50 MB). Một dòng không có cả hai thứ đó không chứng minh được gì |
| FK tới `ArtifactTypes` và `Students` của `SubmissionArtifacts` | `ON DELETE RESTRICT`; FK tới `Submissions` là `CASCADE` | §7.3 chỉ ghi “FK → …” | **Code đúng**: tag chỉ vô hiệu hoá (`FR-EVD-06`) nên không có đường xoá kéo theo; `CASCADE` từ `Submissions` là đúng vì một phiên bản tài liệu không sống ngoài bộ minh chứng của nó |
| `UX_TeamRepositories_TeamId_Active` | Có ĐIỀU KIỆN `WHERE [IsActive] = 1` | §7.4 ghi “UNIQUE (TeamId) WHERE IsActive = 1” | **Đã khớp.** Đây là thứ ép *mỗi nhóm một repository đang hoạt động* ở tầng database — và nó buộc command đăng ký phải TẮT bản cũ TRƯỚC khi bật bản mới, trong hai lần lưu của một transaction: index có điều kiện được kiểm theo TẪNG lệnh ghi, nên gộp vào một `SaveChanges` sẽ bị từ chối khi database tình cờ chạy lệnh bật trước |
| Loại và trần file | Hằng số `ArtifactFileRules` ở Domain: 6 phần mở rộng, 50 MB, và bảng CHỮ KÝ file | NFR-07 nêu bằng chữ | **Code đúng, có chủ ý không để thành cấu hình**: đây là cam kết BẢO MẬT, nới nó qua cấu hình sẽ cho phép một deployment nhận file thực thi mà không ai duyệt lại. Loại file được xác định bằng chữ ký chứ không bằng phần mở rộng, và hai nguyên nhân 415 có hai mã riêng |

**Đề xuất chưa áp** (chờ GVHD, SRS §5.3 #27): bảng `CouncilMemberJudgments` lưu đánh giá **của từng thành viên** hội đồng (`InitialValue`, `Value`) để RQ2 tính được Krippendorff's α. Nếu được duyệt, tổng thành 70 bảng.

---

## 16. Change log

| Phiên bản | Ngày | Thay đổi |
| --- | --- | --- |
| **v3.8 (đối chiếu đợt EVD)** | 2026-11-02 | Đánh dấu **Hiện thực** ✅ cho `SubmissionArtifacts` (§7.3) và `TeamRepositories` (§7.4) — migration `EvdEvidenceSchema` — và đổi `ArtifactTypes` cùng `Submissions` từ 🟡 sang ✅ vì module số hữu nay đã có endpoint. §15 thêm 4 dòng lệch của đợt này. **Không đổi cấu trúc bảng nào khác** |
| **v3.8 (đối chiếu đợt SCH)** | 2026-11-02 | Đánh dấu **Hiện thực** ✅ cho 10 bảng SCH (§6.1–6.10) — migration `SchSchedulingSchema` — và 🟡 cho `Submissions` (migrate sầm để có `LockAt`, endpoint đợi EVD). §15 thêm 7 dòng lệch của đợt này: hai cột mới của `ScheduleRuns` (`ProposedPlan`, `AppliedAt`), `RowVersion` là `int` chứ không phải `rowversion`, unique index của `ReviewSessions.Position` có điều kiện loại lượt đã huỷ, seed 5 khuôn slot, và hành vi xoá của các khoá ngoại. **Không đổi cấu trúc bảng nào khác** |
| **v3.8 (đối chiếu đợt FWK)** | 2026-10-26 | Đánh dấu **Hiện thực** ✅ cho 4 bảng FWK (`ClaimDefinitions`, `ClaimSources`, `ClaimStandardRefs`, `ScoreComponents`) — migration `FwkClaimCatalog` — và đổi `AssessmentFrameworks` từ 🟡 sang ✅ vì module sở hữu nó nay đã có endpoint. §15 thêm 5 dòng lệch của đợt này: khoá chính GHÉP của `ClaimSources`, CHECK `CK_ClaimSources_DerivedHasCheckKey`, danh mục `CheckKey` là hằng số ở Domain chứ không phải bảng, bốn FK `ON DELETE CASCADE`, và `CAST(... AS REAL)` áp thêm cho CHECK của `Tolerance` và của `ScoreComponents`. **Không đổi schema so với bản v3.8 đã khai** — đợt này chỉ hiện thực nó |
| **v3.8 (đối chiếu đợt REG)** | 2026-10-24 | Đánh dấu **Hiện thực** ✅ cho 6 bảng REG (`RegistrationFormVersions` … `DemoWorkflowUseCases`) — migration `RegScopeAndTraceability`. §15 thêm 6 dòng lệch của đợt này: hai cột **bỏ FK** vì bảng đích thuộc module chưa làm, ba FK tới `Teams` dùng `RESTRICT` (chống đa đường cascade của SQL Server), năm CHECK suỹ từ tiêu chí chấp nhận `FR-REG-03`/`04`, unique có điều kiện của baseline, và hai giá trị `AuditLogs.Action` mới. **Không đổi schema so với bản v3.8 đã khai** — đợt này chỉ hiện thực nó |
| **v3.8 (đối chiếu đợt ACD)** | 2026-10-23 | Đánh dấu **Hiện thực** cho 9 bảng ACD (`Terms` … `TermClones`) và `OgaComponents`; thêm ký hiệu 🟡 cho `AssessmentFrameworks`, `ArtifactTypes`, `OgaScores` — bảng đã migrate nhưng module sở hữu chưa làm. §15 thêm 4 dòng lệch của đợt này: 4 bảng tạo sớm vì khoá ngoại, `CAST(... AS REAL)` trong CHECK của cột `decimal`, xác nhận seed 13 tag `ArtifactTypes` khớp §7.1, hai giá trị `AuditLogs.Action` mới. **Không đổi schema so với bản v3.8 đã khai** — đợt này chỉ hiện thực nó |
| **v3.8 (bổ sung theo SRS 1.2)** | 2026-10-21 | Chi tiết hoá module USR: thêm `PrivacyNoticeVersions` (**70 bảng**), `PrivacyNoticeAcknowledgements.NoticeVersion` thành `int` FK, bỏ ba khoá `privacy.*` của `SystemSettings`; **bỏ** `Users.RowVersion`; `Students.GitHubUsername` lưu chữ thường; checklist **45** |
| **v3.8** | 2026-10-21 | **Áp delta SRS §3.2.14 (bản 1.1) lên v3.7**, viết lại bằng tiếng Việt theo quy ước của SRS và API doc. **7 bảng mới**: `ScoreComponents`, `DefenseScores`, `DefenseScoreAggregates`, `SessionMinuteEntries`, `MilestoneCarryOvers`, `TermClones` (6 bảng do 6 function thêm sau Review 1) và `RoundRequiredArtifactTypes` (phiếu v1.1: mỗi mốc khai *required documents*). **Cột mới / đổi**: `AssessmentRounds` 5 loại mốc + `OutcomeMode` + `SourceRoundId`, `FrameworkId` và `SlotRegistrationDeadline` thành NULL được; `AssessmentFrameworks` + `SupersedesFrameworkId`, `PassScoreThreshold`, `PublishedByUserId`; `MilestoneDecisions` + `FrameworkId`, `FrameworkVersion`, `RowVersion`; `DecisionStudentOutcomes` + `TotalScore`, `ScoreFormulaVersion`; `Terms.AiEnabled` (AI theo kỳ, `FR-AI-05`); `Submissions.IsIncomplete`; `RowVersion` cho `Users`, `ClaimObservations`; `GeneratedReports` thêm trạng thái job; `PrivacyNoticeAcknowledgements.ResearchConsent` (phiếu §3.3c: chỉ dữ liệu người đã đồng ý); `AssessmentRounds.Status` chuyển `Scheduling → Submission` khi **công bố lịch** (`FR-SCH-10`); `RegistrationFormVersions.ReturnComment` (nhận xét khi trả lại, `FR-REG-04`). **CHECK mới** suy từ tiêu chí chấp nhận đã có: lượt `Completed` phải đã khoá đánh giá (`FR-OBS-10`), chữ ký từ chối và mục bị từ chối phải có ghi chú (`FR-TRI-08`, `12`), kết quả `Resolved` phải có ghi chú (`FR-TRI-04`), Record of Changes phải có căn cứ (`FR-REG-02`). **UNIQUE** khai tường minh cho các khoá nghiệp vụ v3.7 chỉ nêu bằng chữ. **Đối chiếu code**: 10 bảng đã migrate được ghi đúng theo migration (§15). Checklist **32 → 43**. Tổng **62 → 69** bảng. |
| v3.7 | 2026-10-04 | Xem `docs/old/triassess-database-design-v3.7.md` §15 |
