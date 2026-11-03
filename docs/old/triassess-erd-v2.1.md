# TriAssess — ERD ba mức (conceptual · logical · physical)

> Ba mức theo yêu cầu của hướng dẫn v1.3 §4.1: conceptual trả lời "hệ thống quản lý khái niệm
> nghiệp vụ nào", logical trả lời "dữ liệu tổ chức thế nào, độc lập DBMS" (khoá nghiệp vụ,
> không có bảng kỹ thuật), physical trả lời "cài trên SQL Server thế nào" (đủ 62 bảng, kiểu
> dữ liệu, PK/FK/UK).
>
> **Nguồn của từng mức — khác nhau, đọc kỹ trước khi sửa:**
>
> | Mức | Nguồn chính thức | Cách cập nhật |
> | --- | --- | --- |
> | Conceptual | khối Mermaid ở §1 dưới đây | sửa tay, chỉ khi khái niệm nghiệp vụ đổi |
> | **Logical** | **`triassess-erd-logical.drawio`** | **vẽ tay trong draw.io — xem §2** |
> | Physical | `triassess-database-design.md` | sửa database design rồi sinh lại khối ở §3 |
>
> Khối Mermaid logical ở §2 **không còn là hình nộp**. Nó chỉ dùng để import vào draw.io lần
> đầu (Arrange → Insert → Advanced → Mermaid) nhằm khỏi gõ tay 52 hộp. Hình thật nằm ở file
> `.drawio`.
>
> **Cảnh báo đồng bộ:** file `.drawio` không tự cập nhật theo `triassess-database-design.md`.
> Mỗi lần thêm/bớt bảng, cột khoá nghiệp vụ hoặc quan hệ, phải sửa hình bằng tay. Trước khi
> nộp, đối chiếu: 52 bảng logical và 103 quan hệ (78 `||--o{`, 23 `|o--o{`, 2 `||--o|`).
>
> **Cập nhật 2026-10-01 — theo database design v3.4.** `ReviewSessions` có thêm cột
> `CancellationReason nvarchar(500) NULL` (`FR-SCH-12`). Khối physical ở §3 đã được sinh lại.
> **Mức logical và conceptual không đổi**: cột này không phải khoá nghiệp vụ và không tạo quan hệ
> mới, nên **không phải sửa file `.drawio`** — số bảng và số quan hệ giữ nguyên.

---

## 1. Conceptual ERD

```mermaid
%% TriAssess — Conceptual ERD (v3)
%% Business concepts and named relationships with cardinality only: no attributes, no technical tables.
%% Many-to-many relationships are shown directly; the logical ERD decomposes them into associative entities.
erDiagram
    %% Identity
    User }o--o{ Role : "holds"
    User ||--o| Student : "is a"
    User ||--o| Lecturer : "is a"

    %% Academic structure
    Term ||--o{ Team : "contains"
    Term ||--o{ Milestone : "schedules"
    Team }o--|{ Student : "has member"
    Team }o--|{ Lecturer : "supervised by"

    %% Scope and traceability
    Team ||--|{ RegistrationForm : "versions"
    RegistrationForm ||--o{ FormChange : "records"
    RegistrationForm ||--|{ Feature : "lists"
    Feature ||--o{ UseCase : "realized by"
    Team ||--o{ UseCase : "registers"
    Team ||--o{ DemoWorkflow : "registers"
    DemoWorkflow }o--|{ UseCase : "demonstrates"

    %% Assessment framework
    AssessmentFramework ||--o{ Milestone : "applied in"
    AssessmentFramework ||--|{ Claim : "defines"
    Claim }o--o{ Standard : "anchored to"

    %% Scheduling
    Milestone ||--o{ TimeSlot : "offers"
    Lecturer }o--o{ TimeSlot : "available in"
    Team }o--o{ TimeSlot : "available in"
    Milestone ||--o{ Council : "forms"
    Council }o--|{ Lecturer : "has member"
    Council ||--o{ ReviewSession : "conducts"
    Team ||--o{ ReviewSession : "attends"
    TimeSlot ||--o{ ReviewSession : "hosts"
    Room |o--o{ ReviewSession : "hosts"
    ReviewSession }o--o{ Student : "records attendance of"

    %% Evidence
    Team ||--o{ Submission : "submits"
    Milestone ||--o{ Submission : "collects"
    Submission ||--o{ Document : "contains"
    DocumentTag ||--o{ Document : "classifies"
    Team ||--o{ Repository : "owns"

    %% Sources: Internal (team + supervisor), External (council), Industry (tools)
    Team ||--o{ Observation : "is observed by"
    Claim ||--o{ Observation : "is observed in"
    Team ||--o{ ContributionDeclaration : "declares"
    Student ||--o{ OgaScore : "receives"
    Term ||--|{ OgaComponent : "defines"
    OgaComponent ||--o{ OgaScore : "weights"
    ReviewSession ||--o{ DemoIssue : "reveals"
    Submission ||--o{ AIAssessment : "analysed by"
    AIAssessment }o--o{ Claim : "checks"
    AIAssessment ||--o{ AIFinding : "reports"
    Repository ||--o{ Commit : "records"
    Repository ||--o{ PullRequest : "records"
    Repository ||--o{ AnalyticsSnapshot : "measured in"
    AnalyticsSnapshot }o--o{ Metric : "has value of"

    %% Triangulation and decision
    Claim ||--o{ ClaimResult : "triangulated as"
    Team ||--o{ ClaimResult : "has"
    Team ||--o{ Decision : "receives"
    Milestone ||--o{ Decision : "concludes"
    Decision }o--|{ Lecturer : "approved by"
    Decision ||--o{ ActionItem : "requests"
    Decision ||--o{ StudentOutcome : "sets"
    Student ||--o{ StudentOutcome : "receives"
    ActionItem |o--o{ FormChange : "causes"
```

---

## 2. Logical ERD

52 thực thể nghiệp vụ. Khoá nghiệp vụ được đánh dấu PK; khoá ngoại thể hiện bằng đường quan hệ;
bảng kỹ thuật (token, audit log, thông báo, cấu hình, job, import, file sinh ra) không xuất hiện ở mức này.

**Bố cục hình:** 52 bảng xếp trong 10 container trên một canvas — 9 cụm nghiệp vụ
(Identity, Academic, Registration & Scope, Framework, Scheduling, Evidence, Observations,
AI & Analytics, Triangulation & Decision) và một dải hub ở giữa chứa `AssessmentRounds`,
`Teams`, `Students`, `Lecturers`, `ClaimDefinitions` — năm bảng toả nhiều quan hệ nhất.
Quan hệ liên cụm nối trực tiếp, không qua boundary entity.

Nhãn quan hệ giữ đủ cho cả 103 đường: ở mức logical, cột FK không hiện trong hộp, nên nhãn
là chỗ duy nhất tên FK xuất hiện. Nhãn bằng tên cột FK đã bỏ hậu tố `Id`.

`DemoWorkflowUseCases` là bảng nối thuần tuý (chỉ hai FK), nên ở mức logical nó là hộp rỗng
chỉ có tên — không phải lỗi render.

```mermaid
%% TriAssess — Logical ERD (import source only; the submitted figure is triassess-erd-logical.drawio)
%% DBMS-neutral types; identifiers are business keys (PK); foreign keys are shown as relationships;
%% technical tables (tokens, logs, jobs, imports, generated files, settings) are excluded.
erDiagram
    Users {
        string Email PK
        string GoogleSubjectId
        string FullName
        string PasswordHash
        datetime PasswordSetAt
        integer FailedLoginCount
        datetime LockoutEndAt
        boolean IsActive
        datetime LastLoginAt
    }
    Roles {
        string Name PK
    }
    UserRoles {
        datetime AssignedAt
    }
    Students {
        string StudentCode PK
        string Major
        string Cohort
        string GitHubUsername
    }
    Lecturers {
        string LecturerCode PK
        string Department
    }
    Terms {
        string Code PK
        string Name
        date StartDate
        date EndDate
        datetime BaselineDeadline
        string Status
    }
    Teams {
        string ProjectCode PK
        string NameEn
        string NameVi
        string Description
        string Status
    }
    TeamMembers {
        boolean IsLeader
        datetime JoinedAt
    }
    TeamSupervisors {
        boolean IsPrimary
    }
    AssessmentRounds {
        string MilestoneType
        string Name
        integer Sequence PK
        datetime SlotRegistrationDeadline
        integer FinalizeCutoffHours
        integer RequiredTeamSlots
        integer TeamsPerCouncilSlot
        integer MaxSessionsPerLecturer
        string ReviewerPolicy
        integer DecisionPublishHours
        string Status
    }
    RoundCouncilRoles {
        string CouncilRole PK
        integer MemberCount
    }
    RegistrationFormVersions {
        string VersionLabel PK
        integer Sequence
        string Status
        string FileName
        string StorageKey
        string Sha256
        datetime SubmittedAt
        datetime ApprovedAt
        datetime BaselineAt
    }
    RegistrationFormChanges {
        integer Sequence PK
        string ChangeType
        string Description
        string Reference
    }
    RegisteredFeatures {
        string Code PK
        string Title
        string ActorName
        string Priority
        boolean IsOutOfScope
    }
    UseCases {
        string Code PK
        string Name
        boolean RegisteredInReport3
        integer TransactionCount
        string TeamStatus
        string ChangeNote
        datetime SupervisorConfirmedAt
        string DemoResult
        boolean DemoTransactionsVerified
        string AiCodeEvidence
    }
    DemoWorkflows {
        string Code PK
        string Title
        string Actors
        string Preconditions
        string ExpectedResult
        boolean HasExceptionBranch
        integer DurationMinutes
        integer SortOrder
        datetime FrozenAt
        string DemoResult
        string DemoNote
    }
    AssessmentFrameworks {
        string Code PK
        integer Version PK
        string MilestoneType
        string Name
        string SourceDocument
        string Status
        datetime PublishedAt
    }
    ClaimDefinitions {
        string Code PK
        string Category
        string Title
        string Description
        string GuidanceForTeams
        string ValueType
        string Scope
        string Comparator
        decimal Threshold
        decimal Tolerance
        boolean IsCritical
        string ConsequenceScope
        string CeilingOnNotMet
        string CeilingOnNeedsRevision
        string CeilingOnFail
        integer SortOrder
    }
    ClaimSources {
        string Source PK
        boolean IsRequired
        string Origin
        string CheckKey
        decimal PassThreshold
        decimal FailThreshold
        string InputHint
    }
    ClaimStandardRefs {
        string Standard PK
        string Reference PK
        string Note
    }
    TimeSlots {
        integer SlotNumber
        datetime StartAt PK
        datetime EndAt
        datetime CreatedAt
    }
    Rooms {
        string Code PK
        string Building
        boolean IsActive
    }
    LecturerAvailabilities {
        datetime CreatedAt
    }
    TeamAvailabilities {
        datetime CreatedAt
    }
    Councils {
        string Code PK
    }
    CouncilMembers {
        string CouncilRole
    }
    CouncilSlots {
        string MeetingUrl
    }
    ReviewSessions {
        integer Position
        string Status
        datetime JudgmentLockedAt
        string DemoBuildSha
    }
    ArtifactTypes {
        string Code PK
        string Name
        integer SortOrder
        boolean IsActive
    }
    Submissions {
        string Status
        boolean IsAutoFinalized
        datetime LockAt
        datetime FinalizedAt
        datetime SealedAt
        string CommitSha
        string Note
    }
    SubmissionArtifacts {
        integer Version PK
        string FileName
        string StorageKey
        string ExternalUrl
        string ContentType
        integer SizeBytes
        string Sha256
        string ChangeNote
        datetime CreatedAt
    }
    TeamRepositories {
        string Provider PK
        string Owner PK
        string Name PK
        string DefaultBranch
        boolean IsActive
        datetime LastSyncedAt
    }
    ClaimObservations {
        string Source PK
        string Origin
        string Status
        decimal Value
        decimal InitialValue
        string Note
        json EvidenceRefs
        datetime RecordedAt
        datetime ConfirmedAt
    }
    ContributionDeclarations {
        string RoleTitle
        string DevelopmentWork
        string DocumentationWork
        string OwnedPaths
        decimal ManHours
        decimal SharePercent
        string Note
        datetime SupervisorConfirmedAt
    }
    DemoIssues {
        integer Sequence PK
        string Severity
        string Title
        string StepsToReproduce
        string ScreenshotStorageKey
    }
    OgaComponents {
        integer ReportNo PK
        string Name
        decimal WeightPercent
        decimal MinPartScore
    }
    OgaScores {
        integer ReportNo PK
        decimal Score
    }
    AttendanceRecords {
        boolean IsPresent
        string AbsenceReason
        datetime RecordedAt
    }
    AiAssessmentRuns {
        string CommitSha
        string ModelName
        string PromptVersion
        string Status
        integer InputTokens
        integer OutputTokens
        decimal CostUsd
        string RequestLogKey
        string ErrorMessage
        datetime StartedAt PK
        datetime FinishedAt
    }
    AiClaimResults {
        decimal Value
        decimal Confidence
        string Rationale
        json EvidenceRefs
    }
    AiFindings {
        integer Sequence PK
        string FindingType
        string Severity
        string Title
        string Description
        json EvidenceRefs
        string Status
        datetime ReviewedAt
    }
    MetricDefinitions {
        string Key PK
        string Name
        string Unit
        string Provider
        string Scope
        boolean HigherIsBetter
        string Description
    }
    RepoCommits {
        string Sha PK
        string AuthorLogin
        string AuthorEmail
        datetime CommittedAt
        integer Additions
        integer Deletions
        boolean IsMerge
        string Message
    }
    RepoPullRequests {
        integer Number PK
        string Title
        string AuthorLogin
        string State
        integer ReviewCount
        integer CommentCount
        datetime CreatedAt
        datetime MergedAt
        datetime ClosedAt
        datetime SyncedAt
    }
    AnalyticsSnapshots {
        string CommitSha PK
        string Status
        json ToolVersions
        string ErrorMessage
        datetime CollectedAt PK
    }
    MetricValues {
        decimal Value
    }
    ClaimResults {
        string Status
        integer SourceCount
        decimal Spread
        decimal FinalValue
        string Verdict
        string ResolutionNote
        datetime ResolvedAt
        string AlgorithmVersion
        datetime ComputedAt
    }
    MilestoneDecisions {
        string Status
        string Summary
        string SuggestedOutcome
        string Outcome
        string OutcomeNote
        datetime RevisionDueAt
        string FollowUpResult
        string EffectiveOutcome
        json BasisSnapshot
        datetime ApprovedAt
        datetime PublishedAt
    }
    DecisionApprovals {
        string Decision
        string Comment
        datetime SignedAt
    }
    DecisionStudentOutcomes {
        string SuggestedOutcome
        string Outcome
        string OutcomeNote
        string EffectiveOutcome
        string ReasonClaimCodes
    }
    ActionItems {
        string Code PK
        string Description
        string Priority
        datetime DueAt
        string Status
        string TeamResponse
        datetime SubmittedAt
        datetime VerifiedAt
        string VerificationNote
    }

    Users ||--o{ UserRoles : "User"
    Roles ||--o{ UserRoles : "Role"
    Users ||--o| Students : "User"
    Users ||--o| Lecturers : "User"
    Terms ||--o{ Teams : "Term"
    Teams ||--o{ TeamMembers : "Team"
    Students ||--o{ TeamMembers : "Student"
    Teams ||--o{ TeamSupervisors : "Team"
    Lecturers ||--o{ TeamSupervisors : "Lecturer"
    Terms ||--o{ AssessmentRounds : "Term"
    AssessmentFrameworks ||--o{ AssessmentRounds : "Framework"
    AssessmentRounds ||--o{ RoundCouncilRoles : "Round"
    Teams ||--o{ RegistrationFormVersions : "Team"
    Lecturers |o--o{ RegistrationFormVersions : "ApprovedByLecturer"
    RegistrationFormVersions ||--o{ RegistrationFormChanges : "FormVersion"
    ActionItems |o--o{ RegistrationFormChanges : "ReasonActionItem"
    RegistrationFormVersions ||--o{ RegisteredFeatures : "FormVersion"
    Teams ||--o{ UseCases : "Team"
    RegisteredFeatures |o--o{ UseCases : "Feature"
    AiAssessmentRuns |o--o{ UseCases : "AiRun"
    Teams ||--o{ DemoWorkflows : "Team"
    Students |o--o{ DemoWorkflows : "PresenterStudent"
    DemoWorkflows ||--o{ DemoWorkflowUseCases : "Workflow"
    UseCases ||--o{ DemoWorkflowUseCases : "UseCase"
    Users ||--o{ AssessmentFrameworks : "CreatedByUser"
    AssessmentFrameworks ||--o{ ClaimDefinitions : "Framework"
    ClaimDefinitions ||--o{ ClaimSources : "ClaimDefinition"
    ClaimDefinitions ||--o{ ClaimStandardRefs : "ClaimDefinition"
    AssessmentRounds ||--o{ TimeSlots : "Round"
    Lecturers ||--o{ LecturerAvailabilities : "Lecturer"
    TimeSlots ||--o{ LecturerAvailabilities : "TimeSlot"
    Teams ||--o{ TeamAvailabilities : "Team"
    TimeSlots ||--o{ TeamAvailabilities : "TimeSlot"
    Students ||--o{ TeamAvailabilities : "RegisteredByStudent"
    AssessmentRounds ||--o{ Councils : "Round"
    Councils ||--o{ CouncilMembers : "Council"
    Lecturers ||--o{ CouncilMembers : "Lecturer"
    Councils ||--o{ CouncilSlots : "Council"
    TimeSlots ||--o{ CouncilSlots : "TimeSlot"
    Rooms |o--o{ CouncilSlots : "Room"
    AssessmentRounds ||--o{ ReviewSessions : "Round"
    CouncilSlots ||--o{ ReviewSessions : "CouncilSlot"
    Teams ||--o{ ReviewSessions : "Team"
    Teams ||--o{ Submissions : "Team"
    AssessmentRounds ||--o{ Submissions : "Round"
    Students |o--o{ Submissions : "FinalizedByStudent"
    Submissions ||--o{ SubmissionArtifacts : "Submission"
    ArtifactTypes ||--o{ SubmissionArtifacts : "ArtifactTypeCode"
    Students ||--o{ SubmissionArtifacts : "UploadedByStudent"
    Teams ||--o{ TeamRepositories : "Team"
    Students ||--o{ TeamRepositories : "RegisteredByStudent"
    Teams ||--o{ ClaimObservations : "Team"
    AssessmentRounds ||--o{ ClaimObservations : "Round"
    ClaimDefinitions ||--o{ ClaimObservations : "ClaimDefinition"
    Students |o--o{ ClaimObservations : "Student"
    Users |o--o{ ClaimObservations : "RecordedByUser"
    Lecturers |o--o{ ClaimObservations : "ConfirmedByLecturer"
    AiAssessmentRuns |o--o{ ClaimObservations : "AiRun"
    AnalyticsSnapshots |o--o{ ClaimObservations : "Snapshot"
    Teams ||--o{ ContributionDeclarations : "Team"
    AssessmentRounds ||--o{ ContributionDeclarations : "Round"
    Students ||--o{ ContributionDeclarations : "Student"
    ReviewSessions ||--o{ DemoIssues : "ReviewSession"
    DemoWorkflows |o--o{ DemoIssues : "Workflow"
    Lecturers ||--o{ DemoIssues : "RecordedByLecturer"
    Terms ||--o{ OgaComponents : "Term"
    Teams ||--o{ OgaScores : "Team"
    Students ||--o{ OgaScores : "Student"
    Lecturers ||--o{ OgaScores : "EnteredByLecturer"
    ReviewSessions ||--o{ AttendanceRecords : "ReviewSession"
    Students ||--o{ AttendanceRecords : "Student"
    Lecturers ||--o{ AttendanceRecords : "RecordedByLecturer"
    Submissions ||--o{ AiAssessmentRuns : "Submission"
    Users ||--o{ AiAssessmentRuns : "TriggeredByUser"
    AiAssessmentRuns ||--o{ AiClaimResults : "Run"
    ClaimDefinitions ||--o{ AiClaimResults : "ClaimDefinition"
    AiAssessmentRuns ||--o{ AiFindings : "Run"
    ClaimDefinitions |o--o{ AiFindings : "ClaimDefinition"
    Users |o--o{ AiFindings : "ReviewedByUser"
    TeamRepositories ||--o{ RepoCommits : "Repository"
    TeamRepositories ||--o{ RepoPullRequests : "Repository"
    TeamRepositories ||--o{ AnalyticsSnapshots : "Repository"
    Submissions |o--o{ AnalyticsSnapshots : "Submission"
    AnalyticsSnapshots ||--o{ MetricValues : "Snapshot"
    MetricDefinitions ||--o{ MetricValues : "MetricKey"
    Students |o--o{ MetricValues : "Student"
    Teams ||--o{ ClaimResults : "Team"
    AssessmentRounds ||--o{ ClaimResults : "Round"
    ClaimDefinitions ||--o{ ClaimResults : "ClaimDefinition"
    Students |o--o{ ClaimResults : "Student"
    Lecturers |o--o{ ClaimResults : "ResolvedByLecturer"
    Teams ||--o{ MilestoneDecisions : "Team"
    AssessmentRounds ||--o{ MilestoneDecisions : "Round"
    Lecturers ||--o{ MilestoneDecisions : "PreparedByLecturer"
    Lecturers |o--o{ MilestoneDecisions : "PublishedByLecturer"
    MilestoneDecisions ||--o{ DecisionApprovals : "Decision"
    Lecturers ||--o{ DecisionApprovals : "Lecturer"
    MilestoneDecisions ||--o{ DecisionStudentOutcomes : "Decision"
    Students ||--o{ DecisionStudentOutcomes : "Student"
    MilestoneDecisions ||--o{ ActionItems : "Decision"
    ClaimDefinitions |o--o{ ActionItems : "ClaimDefinition"
    SubmissionArtifacts |o--o{ ActionItems : "ResponseArtifact"
    Lecturers |o--o{ ActionItems : "VerifiedByLecturer"
```

### 2.1 Phân cụm 52 bảng trong hình

Danh sách để đối chiếu khi sửa hình. Số trong ngoặc là số bảng.

| Cụm | Bảng |
| --- | --- |
| HUB (5) | `AssessmentRounds`, `Teams`, `Students`, `Lecturers`, `ClaimDefinitions` |
| C1 Identity (3) | `Users`, `Roles`, `UserRoles` |
| C2 Academic (3) | `Terms`, `TeamMembers`, `TeamSupervisors` |
| C3 Registration & Scope (6) | `RegistrationFormVersions`, `RegistrationFormChanges`, `RegisteredFeatures`, `UseCases`, `DemoWorkflows`, `DemoWorkflowUseCases` |
| C4 Assessment Framework (4) | `AssessmentFrameworks`, `ClaimSources`, `ClaimStandardRefs`, `RoundCouncilRoles` |
| C5 Scheduling (8) | `TimeSlots`, `Rooms`, `LecturerAvailabilities`, `TeamAvailabilities`, `Councils`, `CouncilMembers`, `CouncilSlots`, `ReviewSessions` |
| C6 Evidence (4) | `ArtifactTypes`, `Submissions`, `SubmissionArtifacts`, `TeamRepositories` |
| C7 Observations (6) | `ClaimObservations`, `ContributionDeclarations`, `DemoIssues`, `OgaComponents`, `OgaScores`, `AttendanceRecords` |
| C8 AI & Analytics (8) | `AiAssessmentRuns`, `AiClaimResults`, `AiFindings`, `MetricDefinitions`, `RepoCommits`, `RepoPullRequests`, `AnalyticsSnapshots`, `MetricValues` |
| C9 Triangulation & Decision (5) | `ClaimResults`, `MilestoneDecisions`, `DecisionApprovals`, `DecisionStudentOutcomes`, `ActionItems` |

Bố trí trên canvas: cột trái C1 → C2 → C3 → C6 → C8, dải HUB ở giữa, cột phải C4 → C5 → C7 → C9.

### 2.2 Ba loại quan hệ

| Ký hiệu | Số lượng | Nghĩa | Style draw.io |
| --- | --- | --- | --- |
| `\|\|--o{` | 78 | Cha bắt buộc — con 0..n (FK NOT NULL) | `startArrow=ERmandOne;endArrow=ERzeroToMany` |
| `\|o--o{` | 23 | Cha tuỳ chọn — con 0..n (FK NULL được) | `startArrow=ERzeroToOne;endArrow=ERzeroToMany` |
| `\|\|--o\|` | 2 | 1 ↔ 0..1 (`Users→Students`, `Users→Lecturers`) | `startArrow=ERmandOne;endArrow=ERzeroToOne` |

Đầu `o{` luôn là phía chứa FK; khi vẽ, kéo từ bảng cha sang bảng con. Style đầy đủ:
`edgeStyle=entityRelationEdgeStyle;html=1;rounded=0;startArrow=…;startFill=0;endArrow=…;endFill=0;`

23 đường `|o--o{` (FK nullable) — nhóm dễ vẽ nhầm nhất, FK null vì chưa xảy ra, vì claim ở
phạm vi team nên không có student, hoặc vì nguồn là AI/analytics nên không có người ghi:

`Lecturers→RegistrationFormVersions`, `ActionItems→RegistrationFormChanges`,
`RegisteredFeatures→UseCases`, `AiAssessmentRuns→UseCases`, `Students→DemoWorkflows`,
`Rooms→CouncilSlots`, `Students→Submissions`, `Students→ClaimObservations`,
`Users→ClaimObservations`, `Lecturers→ClaimObservations`, `AiAssessmentRuns→ClaimObservations`,
`AnalyticsSnapshots→ClaimObservations`, `DemoWorkflows→DemoIssues`, `ClaimDefinitions→AiFindings`,
`Users→AiFindings`, `Submissions→AnalyticsSnapshots`, `Students→MetricValues`,
`Students→ClaimResults`, `Lecturers→ClaimResults`, `Lecturers→MilestoneDecisions (PublishedByLecturer)`,
`ClaimDefinitions→ActionItems`, `SubmissionArtifacts→ActionItems`, `Lecturers→ActionItems`.

Lưu ý: `Lecturers → MilestoneDecisions` có hai đường khác loại — `PreparedByLecturer` là
`||--o{` (mọi quyết định đều có người soạn), `PublishedByLecturer` là `|o--o{` (chưa công bố
thì null). Cả hai bắt buộc có nhãn.

---

## 3. Physical ERD

Đủ 62 bảng với kiểu dữ liệu SQL Server. Độ chính xác của `decimal` được lược bỏ trong sơ đồ vì cú pháp
Mermaid không cho phép dấu phẩy trong kiểu; số chính xác nằm ở `triassess-database-design.md`.

Sinh lại từ **database design v3.4**.

```mermaid
%% TriAssess — Physical ERD (generated from triassess-database-design.md; SQL Server types,
%% decimal precision omitted because Mermaid attribute types cannot contain commas)
erDiagram
    Users {
        uniqueidentifier Id PK
        nvarchar(256) Email UK
        nvarchar(64) GoogleSubjectId UK
        nvarchar(150) FullName
        nvarchar(255) PasswordHash
        datetime2 PasswordSetAt
        int FailedLoginCount
        datetime2 LockoutEndAt
        bit IsActive
        datetime2 LastLoginAt
        datetime2 CreatedAt
        datetime2 UpdatedAt
    }
    Roles {
        int Id PK
        nvarchar(30) Name UK
    }
    UserRoles {
        uniqueidentifier UserId PK, FK
        int RoleId PK, FK
        datetime2 AssignedAt
    }
    RefreshTokens {
        uniqueidentifier Id PK
        uniqueidentifier UserId FK
        char(64) TokenHash UK
        datetime2 ExpiresAt
        datetime2 CreatedAt
        datetime2 RevokedAt
        uniqueidentifier ReplacedByTokenId FK
    }
    PasswordResetTokens {
        uniqueidentifier Id PK
        uniqueidentifier UserId FK
        char(64) TokenHash UK
        datetime2 ExpiresAt
        datetime2 UsedAt
        datetime2 CreatedAt
    }
    Students {
        uniqueidentifier UserId PK, FK
        nvarchar(20) StudentCode UK
        nvarchar(50) Major
        nvarchar(10) Cohort
        nvarchar(100) GitHubUsername UK
        datetime2 CreatedAt
        datetime2 UpdatedAt
    }
    Lecturers {
        uniqueidentifier UserId PK, FK
        nvarchar(20) LecturerCode UK
        nvarchar(100) Department
        datetime2 CreatedAt
        datetime2 UpdatedAt
    }
    Terms {
        uniqueidentifier Id PK
        nvarchar(10) Code UK
        nvarchar(100) Name
        date StartDate
        date EndDate
        datetime2 BaselineDeadline
        nvarchar(30) Status
        datetime2 CreatedAt
        datetime2 UpdatedAt
    }
    ImportBatches {
        uniqueidentifier Id PK
        nvarchar(30) ImportType
        uniqueidentifier TermId FK
        nvarchar(255) FileName
        nvarchar(500) StorageKey
        uniqueidentifier ImportedByUserId FK
        nvarchar(30) Status
        int TotalRows
        int SucceededRows
        int FailedRows
        nvarchar(max) ErrorDetails
        datetime2 CreatedAt
        datetime2 CompletedAt
    }
    Teams {
        uniqueidentifier Id PK
        uniqueidentifier TermId FK
        nvarchar(20) ProjectCode
        nvarchar(300) NameEn
        nvarchar(300) NameVi
        nvarchar(max) Description
        nvarchar(30) Status
        uniqueidentifier ImportBatchId FK
        datetime2 CreatedAt
        datetime2 UpdatedAt
    }
    TeamMembers {
        uniqueidentifier TeamId PK, FK
        uniqueidentifier StudentId PK, FK
        bit IsLeader
        datetime2 JoinedAt
    }
    TeamSupervisors {
        uniqueidentifier TeamId PK, FK
        uniqueidentifier LecturerId PK, FK
        bit IsPrimary
    }
    AssessmentRounds {
        uniqueidentifier Id PK
        uniqueidentifier TermId FK
        nvarchar(30) MilestoneType
        nvarchar(100) Name
        int Sequence
        uniqueidentifier FrameworkId FK
        datetime2 SlotRegistrationDeadline
        int FinalizeCutoffHours
        int RequiredTeamSlots
        int TeamsPerCouncilSlot
        int MaxSessionsPerLecturer
        nvarchar(30) ReviewerPolicy
        int DecisionPublishHours
        nvarchar(30) Status
        datetime2 CreatedAt
        datetime2 UpdatedAt
    }
    RoundCouncilRoles {
        uniqueidentifier RoundId PK, FK
        nvarchar(30) CouncilRole PK
        int MemberCount
    }
    RegistrationFormVersions {
        uniqueidentifier Id PK
        uniqueidentifier TeamId FK
        nvarchar(10) VersionLabel
        int Sequence
        nvarchar(30) Status
        nvarchar(255) FileName
        nvarchar(500) StorageKey
        char(64) Sha256
        datetime2 SubmittedAt
        uniqueidentifier ApprovedByLecturerId FK
        datetime2 ApprovedAt
        datetime2 BaselineAt
        datetime2 CreatedAt
        datetime2 UpdatedAt
    }
    RegistrationFormChanges {
        uniqueidentifier Id PK
        uniqueidentifier FormVersionId FK
        int Sequence
        nvarchar(30) ChangeType
        nvarchar(1000) Description
        uniqueidentifier ReasonActionItemId FK
        nvarchar(200) Reference
    }
    RegisteredFeatures {
        uniqueidentifier Id PK
        uniqueidentifier FormVersionId FK
        nvarchar(20) Code
        nvarchar(300) Title
        nvarchar(100) ActorName
        nvarchar(30) Priority
        bit IsOutOfScope
        datetime2 CreatedAt
        datetime2 UpdatedAt
    }
    UseCases {
        uniqueidentifier Id PK
        uniqueidentifier TeamId FK
        nvarchar(20) Code
        nvarchar(300) Name
        uniqueidentifier FeatureId FK
        bit RegisteredInReport3
        int TransactionCount
        nvarchar(30) TeamStatus
        nvarchar(1000) ChangeNote
        datetime2 SupervisorConfirmedAt
        nvarchar(30) DemoResult
        bit DemoTransactionsVerified
        nvarchar(30) AiCodeEvidence
        uniqueidentifier AiRunId FK
        datetime2 CreatedAt
        datetime2 UpdatedAt
    }
    DemoWorkflows {
        uniqueidentifier Id PK
        uniqueidentifier TeamId FK
        nvarchar(10) Code
        nvarchar(200) Title
        nvarchar(300) Actors
        nvarchar(1000) Preconditions
        nvarchar(1000) ExpectedResult
        bit HasExceptionBranch
        int DurationMinutes
        uniqueidentifier PresenterStudentId FK
        int SortOrder
        datetime2 FrozenAt
        nvarchar(30) DemoResult
        nvarchar(1000) DemoNote
        datetime2 CreatedAt
        datetime2 UpdatedAt
    }
    DemoWorkflowUseCases {
        uniqueidentifier WorkflowId PK, FK
        uniqueidentifier UseCaseId PK, FK
    }
    AssessmentFrameworks {
        uniqueidentifier Id PK
        nvarchar(30) Code
        int Version
        nvarchar(30) MilestoneType
        nvarchar(200) Name
        nvarchar(300) SourceDocument
        nvarchar(30) Status
        datetime2 PublishedAt
        uniqueidentifier CreatedByUserId FK
        datetime2 CreatedAt
        datetime2 UpdatedAt
    }
    ClaimDefinitions {
        uniqueidentifier Id PK
        uniqueidentifier FrameworkId FK
        nvarchar(20) Code
        nvarchar(30) Category
        nvarchar(300) Title
        nvarchar(max) Description
        nvarchar(max) GuidanceForTeams
        nvarchar(30) ValueType
        nvarchar(30) Scope
        nvarchar(30) Comparator
        decimal Threshold
        decimal Tolerance
        bit IsCritical
        nvarchar(30) ConsequenceScope
        nvarchar(30) CeilingOnNotMet
        nvarchar(30) CeilingOnNeedsRevision
        nvarchar(30) CeilingOnFail
        int SortOrder
        datetime2 CreatedAt
        datetime2 UpdatedAt
    }
    ClaimSources {
        uniqueidentifier ClaimDefinitionId PK, FK
        nvarchar(30) Source PK
        bit IsRequired
        nvarchar(30) Origin
        nvarchar(50) CheckKey
        decimal PassThreshold
        decimal FailThreshold
        nvarchar(300) InputHint
    }
    ClaimStandardRefs {
        uniqueidentifier Id PK
        uniqueidentifier ClaimDefinitionId FK
        nvarchar(50) Standard
        nvarchar(100) Reference
        nvarchar(500) Note
    }
    DailySlotTemplates {
        tinyint SlotNumber PK
        time(0) StartTime
        time(0) EndTime
        bit IsActive
    }
    TimeSlots {
        uniqueidentifier Id PK
        uniqueidentifier RoundId FK
        tinyint SlotNumber
        datetime2 StartAt
        datetime2 EndAt
        datetime2 CreatedAt
    }
    Rooms {
        uniqueidentifier Id PK
        nvarchar(20) Code UK
        nvarchar(50) Building
        bit IsActive
        datetime2 CreatedAt
        datetime2 UpdatedAt
    }
    LecturerAvailabilities {
        uniqueidentifier LecturerId PK, FK
        uniqueidentifier TimeSlotId PK, FK
        datetime2 CreatedAt
    }
    TeamAvailabilities {
        uniqueidentifier TeamId PK, FK
        uniqueidentifier TimeSlotId PK, FK
        uniqueidentifier RegisteredByStudentId FK
        datetime2 CreatedAt
    }
    ScheduleRuns {
        uniqueidentifier Id PK
        uniqueidentifier RoundId FK
        nvarchar(30) RunType
        nvarchar(30) Algorithm
        nvarchar(max) Parameters
        nvarchar(30) Status
        decimal ObjectiveValue
        int UnscheduledTeams
        int RoomChanges
        nvarchar(max) Log
        bit IsApplied
        uniqueidentifier TriggeredByUserId FK
        datetime2 StartedAt
        datetime2 FinishedAt
    }
    Councils {
        uniqueidentifier Id PK
        uniqueidentifier RoundId FK
        nvarchar(20) Code
        uniqueidentifier ScheduleRunId FK
        datetime2 CreatedAt
        datetime2 UpdatedAt
    }
    CouncilMembers {
        uniqueidentifier CouncilId PK, FK
        uniqueidentifier LecturerId PK, FK
        nvarchar(30) CouncilRole
    }
    CouncilSlots {
        uniqueidentifier Id PK
        uniqueidentifier CouncilId FK
        uniqueidentifier TimeSlotId FK
        uniqueidentifier RoomId FK
        nvarchar(500) MeetingUrl
        datetime2 CreatedAt
        datetime2 UpdatedAt
    }
    ReviewSessions {
        uniqueidentifier Id PK
        uniqueidentifier RoundId FK
        uniqueidentifier CouncilSlotId FK
        uniqueidentifier TeamId FK
        tinyint Position
        nvarchar(30) Status
        datetime2 JudgmentLockedAt
        nvarchar(40) DemoBuildSha
        nvarchar(500) CancellationReason
        datetime2 CreatedAt
        datetime2 UpdatedAt
    }
    ArtifactTypes {
        nvarchar(20) Code PK
        nvarchar(100) Name
        int SortOrder
        bit IsActive
        datetime2 CreatedAt
        datetime2 UpdatedAt
    }
    Submissions {
        uniqueidentifier Id PK
        uniqueidentifier TeamId FK
        uniqueidentifier RoundId FK
        nvarchar(30) Status
        bit IsAutoFinalized
        datetime2 LockAt
        datetime2 FinalizedAt
        uniqueidentifier FinalizedByStudentId FK
        datetime2 SealedAt
        char(40) CommitSha
        nvarchar(1000) Note
        rowversion RowVersion
        datetime2 CreatedAt
        datetime2 UpdatedAt
    }
    SubmissionArtifacts {
        uniqueidentifier Id PK
        uniqueidentifier SubmissionId FK
        nvarchar(20) ArtifactTypeCode FK
        int Version
        nvarchar(255) FileName
        nvarchar(500) StorageKey
        nvarchar(500) ExternalUrl
        nvarchar(100) ContentType
        bigint SizeBytes
        char(64) Sha256
        nvarchar(500) ChangeNote
        uniqueidentifier UploadedByStudentId FK
        datetime2 CreatedAt
    }
    TeamRepositories {
        uniqueidentifier Id PK
        uniqueidentifier TeamId FK
        nvarchar(30) Provider
        nvarchar(100) Owner
        nvarchar(100) Name
        nvarchar(100) DefaultBranch
        bit IsActive
        datetime2 LastSyncedAt
        uniqueidentifier RegisteredByStudentId FK
        datetime2 CreatedAt
        datetime2 UpdatedAt
    }
    ClaimObservations {
        uniqueidentifier Id PK
        uniqueidentifier TeamId FK
        uniqueidentifier RoundId FK
        uniqueidentifier ClaimDefinitionId FK
        uniqueidentifier StudentId FK
        nvarchar(30) Source
        nvarchar(30) Origin
        nvarchar(30) Status
        decimal Value
        decimal InitialValue
        nvarchar(2000) Note
        nvarchar(max) EvidenceRefs
        uniqueidentifier RecordedByUserId FK
        datetime2 RecordedAt
        uniqueidentifier ConfirmedByLecturerId FK
        datetime2 ConfirmedAt
        uniqueidentifier AiRunId FK
        uniqueidentifier SnapshotId FK
        datetime2 CreatedAt
        datetime2 UpdatedAt
    }
    ContributionDeclarations {
        uniqueidentifier Id PK
        uniqueidentifier TeamId FK
        uniqueidentifier RoundId FK
        uniqueidentifier StudentId FK
        nvarchar(100) RoleTitle
        nvarchar(1000) DevelopmentWork
        nvarchar(1000) DocumentationWork
        nvarchar(1000) OwnedPaths
        decimal ManHours
        decimal SharePercent
        nvarchar(1000) Note
        datetime2 SupervisorConfirmedAt
        datetime2 CreatedAt
        datetime2 UpdatedAt
    }
    DemoIssues {
        uniqueidentifier Id PK
        uniqueidentifier ReviewSessionId FK
        int Sequence
        nvarchar(30) Severity
        nvarchar(300) Title
        nvarchar(2000) StepsToReproduce
        nvarchar(500) ScreenshotStorageKey
        uniqueidentifier WorkflowId FK
        uniqueidentifier RecordedByLecturerId FK
        datetime2 CreatedAt
        datetime2 UpdatedAt
    }
    OgaComponents {
        uniqueidentifier Id PK
        uniqueidentifier TermId FK
        tinyint ReportNo
        nvarchar(100) Name
        decimal WeightPercent
        decimal MinPartScore
        datetime2 CreatedAt
        datetime2 UpdatedAt
    }
    OgaScores {
        uniqueidentifier Id PK
        uniqueidentifier TeamId FK
        uniqueidentifier StudentId FK
        tinyint ReportNo
        decimal Score
        uniqueidentifier EnteredByLecturerId FK
        datetime2 CreatedAt
        datetime2 UpdatedAt
    }
    AttendanceRecords {
        uniqueidentifier ReviewSessionId PK, FK
        uniqueidentifier StudentId PK, FK
        bit IsPresent
        nvarchar(500) AbsenceReason
        uniqueidentifier RecordedByLecturerId FK
        datetime2 RecordedAt
    }
    AiAssessmentRuns {
        uniqueidentifier Id PK
        uniqueidentifier SubmissionId FK
        char(40) CommitSha
        nvarchar(100) ModelName
        nvarchar(30) PromptVersion
        nvarchar(30) Status
        int InputTokens
        int OutputTokens
        decimal CostUsd
        nvarchar(500) RequestLogKey
        nvarchar(max) ErrorMessage
        uniqueidentifier TriggeredByUserId FK
        datetime2 StartedAt
        datetime2 FinishedAt
    }
    AiClaimResults {
        uniqueidentifier Id PK
        uniqueidentifier RunId FK
        uniqueidentifier ClaimDefinitionId FK
        decimal Value
        decimal Confidence
        nvarchar(max) Rationale
        nvarchar(max) EvidenceRefs
    }
    AiFindings {
        uniqueidentifier Id PK
        uniqueidentifier RunId FK
        int Sequence
        uniqueidentifier ClaimDefinitionId FK
        nvarchar(30) FindingType
        nvarchar(30) Severity
        nvarchar(200) Title
        nvarchar(max) Description
        nvarchar(max) EvidenceRefs
        nvarchar(30) Status
        uniqueidentifier ReviewedByUserId FK
        datetime2 ReviewedAt
    }
    MetricDefinitions {
        nvarchar(50) Key PK
        nvarchar(100) Name
        nvarchar(20) Unit
        nvarchar(30) Provider
        nvarchar(30) Scope
        bit HigherIsBetter
        nvarchar(500) Description
    }
    RepoCommits {
        uniqueidentifier RepositoryId PK, FK
        char(40) Sha PK
        nvarchar(100) AuthorLogin
        nvarchar(256) AuthorEmail
        datetime2 CommittedAt
        int Additions
        int Deletions
        bit IsMerge
        nvarchar(1000) Message
    }
    RepoPullRequests {
        uniqueidentifier RepositoryId PK, FK
        int Number PK
        nvarchar(300) Title
        nvarchar(100) AuthorLogin
        nvarchar(30) State
        int ReviewCount
        int CommentCount
        datetime2 CreatedAt
        datetime2 MergedAt
        datetime2 ClosedAt
        datetime2 SyncedAt
    }
    AnalyticsSnapshots {
        uniqueidentifier Id PK
        uniqueidentifier RepositoryId FK
        uniqueidentifier SubmissionId FK
        char(40) CommitSha
        nvarchar(30) Status
        nvarchar(max) ToolVersions
        nvarchar(max) ErrorMessage
        datetime2 CollectedAt
    }
    MetricValues {
        uniqueidentifier Id PK
        uniqueidentifier SnapshotId FK
        nvarchar(50) MetricKey FK
        uniqueidentifier StudentId FK
        decimal Value
    }
    ClaimResults {
        uniqueidentifier Id PK
        uniqueidentifier TeamId FK
        uniqueidentifier RoundId FK
        uniqueidentifier ClaimDefinitionId FK
        uniqueidentifier StudentId FK
        nvarchar(30) Status
        int SourceCount
        decimal Spread
        decimal FinalValue
        nvarchar(30) Verdict
        nvarchar(2000) ResolutionNote
        uniqueidentifier ResolvedByLecturerId FK
        datetime2 ResolvedAt
        nvarchar(20) AlgorithmVersion
        datetime2 ComputedAt
        datetime2 CreatedAt
        datetime2 UpdatedAt
    }
    MilestoneDecisions {
        uniqueidentifier Id PK
        uniqueidentifier TeamId FK
        uniqueidentifier RoundId FK
        nvarchar(30) Status
        nvarchar(max) Summary
        nvarchar(30) SuggestedOutcome
        nvarchar(30) Outcome
        nvarchar(2000) OutcomeNote
        datetime2 RevisionDueAt
        nvarchar(30) FollowUpResult
        nvarchar(30) EffectiveOutcome
        nvarchar(max) BasisSnapshot
        uniqueidentifier PreparedByLecturerId FK
        datetime2 ApprovedAt
        datetime2 PublishedAt
        uniqueidentifier PublishedByLecturerId FK
        datetime2 CreatedAt
        datetime2 UpdatedAt
    }
    DecisionApprovals {
        uniqueidentifier DecisionId PK, FK
        uniqueidentifier LecturerId PK, FK
        nvarchar(30) Decision
        nvarchar(1000) Comment
        datetime2 SignedAt
    }
    DecisionStudentOutcomes {
        uniqueidentifier DecisionId PK, FK
        uniqueidentifier StudentId PK, FK
        nvarchar(30) SuggestedOutcome
        nvarchar(30) Outcome
        nvarchar(1000) OutcomeNote
        nvarchar(30) EffectiveOutcome
        nvarchar(200) ReasonClaimCodes
        datetime2 CreatedAt
        datetime2 UpdatedAt
    }
    ActionItems {
        uniqueidentifier Id PK
        uniqueidentifier DecisionId FK
        nvarchar(20) Code
        nvarchar(2000) Description
        nvarchar(30) Priority
        uniqueidentifier ClaimDefinitionId FK
        datetime2 DueAt
        nvarchar(30) Status
        nvarchar(2000) TeamResponse
        uniqueidentifier ResponseArtifactId FK
        datetime2 SubmittedAt
        uniqueidentifier VerifiedByLecturerId FK
        datetime2 VerifiedAt
        nvarchar(1000) VerificationNote
        datetime2 CreatedAt
        datetime2 UpdatedAt
    }
    GeneratedReports {
        uniqueidentifier Id PK
        nvarchar(30) ReportType
        uniqueidentifier TeamId FK
        uniqueidentifier RoundId FK
        nvarchar(255) FileName
        nvarchar(500) StorageKey
        uniqueidentifier GeneratedByUserId FK
        datetime2 CreatedAt
    }
    AuditLogs {
        bigint Id PK
        uniqueidentifier UserId FK
        nvarchar(50) Action
        nvarchar(100) EntityType
        nvarchar(64) EntityId
        nvarchar(max) OldValues
        nvarchar(max) NewValues
        nvarchar(45) IpAddress
        datetime2 CreatedAt
    }
    Notifications {
        uniqueidentifier Id PK
        uniqueidentifier UserId FK
        nvarchar(50) Type
        nvarchar(200) Title
        nvarchar(1000) Body
        nvarchar(500) LinkUrl
        bit IsRead
        datetime2 CreatedAt
        datetime2 ReadAt
    }
    SystemSettings {
        nvarchar(100) Key PK
        nvarchar(max) Value
        nvarchar(500) Description
        uniqueidentifier UpdatedByUserId FK
        datetime2 UpdatedAt
    }
    PrivacyNoticeAcknowledgements {
        uniqueidentifier UserId PK, FK
        nvarchar(20) NoticeVersion PK
        datetime2 AcknowledgedAt
        nvarchar(45) IpAddress
    }

    Users ||--o{ UserRoles : "User"
    Roles ||--o{ UserRoles : "Role"
    Users ||--o{ RefreshTokens : "User"
    RefreshTokens |o--o{ RefreshTokens : "ReplacedByToken"
    Users ||--o{ PasswordResetTokens : "User"
    Users ||--o| Students : "User"
    Users ||--o| Lecturers : "User"
    Terms |o--o{ ImportBatches : "Term"
    Users ||--o{ ImportBatches : "ImportedByUser"
    Terms ||--o{ Teams : "Term"
    ImportBatches |o--o{ Teams : "ImportBatch"
    Teams ||--o{ TeamMembers : "Team"
    Students ||--o{ TeamMembers : "Student"
    Teams ||--o{ TeamSupervisors : "Team"
    Lecturers ||--o{ TeamSupervisors : "Lecturer"
    Terms ||--o{ AssessmentRounds : "Term"
    AssessmentFrameworks ||--o{ AssessmentRounds : "Framework"
    AssessmentRounds ||--o{ RoundCouncilRoles : "Round"
    Teams ||--o{ RegistrationFormVersions : "Team"
    Lecturers |o--o{ RegistrationFormVersions : "ApprovedByLecturer"
    RegistrationFormVersions ||--o{ RegistrationFormChanges : "FormVersion"
    ActionItems |o--o{ RegistrationFormChanges : "ReasonActionItem"
    RegistrationFormVersions ||--o{ RegisteredFeatures : "FormVersion"
    Teams ||--o{ UseCases : "Team"
    RegisteredFeatures |o--o{ UseCases : "Feature"
    AiAssessmentRuns |o--o{ UseCases : "AiRun"
    Teams ||--o{ DemoWorkflows : "Team"
    Students |o--o{ DemoWorkflows : "PresenterStudent"
    DemoWorkflows ||--o{ DemoWorkflowUseCases : "Workflow"
    UseCases ||--o{ DemoWorkflowUseCases : "UseCase"
    Users ||--o{ AssessmentFrameworks : "CreatedByUser"
    AssessmentFrameworks ||--o{ ClaimDefinitions : "Framework"
    ClaimDefinitions ||--o{ ClaimSources : "ClaimDefinition"
    ClaimDefinitions ||--o{ ClaimStandardRefs : "ClaimDefinition"
    AssessmentRounds ||--o{ TimeSlots : "Round"
    Lecturers ||--o{ LecturerAvailabilities : "Lecturer"
    TimeSlots ||--o{ LecturerAvailabilities : "TimeSlot"
    Teams ||--o{ TeamAvailabilities : "Team"
    TimeSlots ||--o{ TeamAvailabilities : "TimeSlot"
    Students ||--o{ TeamAvailabilities : "RegisteredByStudent"
    AssessmentRounds ||--o{ ScheduleRuns : "Round"
    Users ||--o{ ScheduleRuns : "TriggeredByUser"
    AssessmentRounds ||--o{ Councils : "Round"
    ScheduleRuns |o--o{ Councils : "ScheduleRun"
    Councils ||--o{ CouncilMembers : "Council"
    Lecturers ||--o{ CouncilMembers : "Lecturer"
    Councils ||--o{ CouncilSlots : "Council"
    TimeSlots ||--o{ CouncilSlots : "TimeSlot"
    Rooms |o--o{ CouncilSlots : "Room"
    AssessmentRounds ||--o{ ReviewSessions : "Round"
    CouncilSlots ||--o{ ReviewSessions : "CouncilSlot"
    Teams ||--o{ ReviewSessions : "Team"
    Teams ||--o{ Submissions : "Team"
    AssessmentRounds ||--o{ Submissions : "Round"
    Students |o--o{ Submissions : "FinalizedByStudent"
    Submissions ||--o{ SubmissionArtifacts : "Submission"
    ArtifactTypes ||--o{ SubmissionArtifacts : "ArtifactTypeCode"
    Students ||--o{ SubmissionArtifacts : "UploadedByStudent"
    Teams ||--o{ TeamRepositories : "Team"
    Students ||--o{ TeamRepositories : "RegisteredByStudent"
    Teams ||--o{ ClaimObservations : "Team"
    AssessmentRounds ||--o{ ClaimObservations : "Round"
    ClaimDefinitions ||--o{ ClaimObservations : "ClaimDefinition"
    Students |o--o{ ClaimObservations : "Student"
    Users |o--o{ ClaimObservations : "RecordedByUser"
    Lecturers |o--o{ ClaimObservations : "ConfirmedByLecturer"
    AiAssessmentRuns |o--o{ ClaimObservations : "AiRun"
    AnalyticsSnapshots |o--o{ ClaimObservations : "Snapshot"
    Teams ||--o{ ContributionDeclarations : "Team"
    AssessmentRounds ||--o{ ContributionDeclarations : "Round"
    Students ||--o{ ContributionDeclarations : "Student"
    ReviewSessions ||--o{ DemoIssues : "ReviewSession"
    DemoWorkflows |o--o{ DemoIssues : "Workflow"
    Lecturers ||--o{ DemoIssues : "RecordedByLecturer"
    Terms ||--o{ OgaComponents : "Term"
    Teams ||--o{ OgaScores : "Team"
    Students ||--o{ OgaScores : "Student"
    Lecturers ||--o{ OgaScores : "EnteredByLecturer"
    ReviewSessions ||--o{ AttendanceRecords : "ReviewSession"
    Students ||--o{ AttendanceRecords : "Student"
    Lecturers ||--o{ AttendanceRecords : "RecordedByLecturer"
    Submissions ||--o{ AiAssessmentRuns : "Submission"
    Users ||--o{ AiAssessmentRuns : "TriggeredByUser"
    AiAssessmentRuns ||--o{ AiClaimResults : "Run"
    ClaimDefinitions ||--o{ AiClaimResults : "ClaimDefinition"
    AiAssessmentRuns ||--o{ AiFindings : "Run"
    ClaimDefinitions |o--o{ AiFindings : "ClaimDefinition"
    Users |o--o{ AiFindings : "ReviewedByUser"
    TeamRepositories ||--o{ RepoCommits : "Repository"
    TeamRepositories ||--o{ RepoPullRequests : "Repository"
    TeamRepositories ||--o{ AnalyticsSnapshots : "Repository"
    Submissions |o--o{ AnalyticsSnapshots : "Submission"
    AnalyticsSnapshots ||--o{ MetricValues : "Snapshot"
    MetricDefinitions ||--o{ MetricValues : "MetricKey"
    Students |o--o{ MetricValues : "Student"
    Teams ||--o{ ClaimResults : "Team"
    AssessmentRounds ||--o{ ClaimResults : "Round"
    ClaimDefinitions ||--o{ ClaimResults : "ClaimDefinition"
    Students |o--o{ ClaimResults : "Student"
    Lecturers |o--o{ ClaimResults : "ResolvedByLecturer"
    Teams ||--o{ MilestoneDecisions : "Team"
    AssessmentRounds ||--o{ MilestoneDecisions : "Round"
    Lecturers ||--o{ MilestoneDecisions : "PreparedByLecturer"
    Lecturers |o--o{ MilestoneDecisions : "PublishedByLecturer"
    MilestoneDecisions ||--o{ DecisionApprovals : "Decision"
    Lecturers ||--o{ DecisionApprovals : "Lecturer"
    MilestoneDecisions ||--o{ DecisionStudentOutcomes : "Decision"
    Students ||--o{ DecisionStudentOutcomes : "Student"
    MilestoneDecisions ||--o{ ActionItems : "Decision"
    ClaimDefinitions |o--o{ ActionItems : "ClaimDefinition"
    SubmissionArtifacts |o--o{ ActionItems : "ResponseArtifact"
    Lecturers |o--o{ ActionItems : "VerifiedByLecturer"
    Teams |o--o{ GeneratedReports : "Team"
    AssessmentRounds |o--o{ GeneratedReports : "Round"
    Users |o--o{ GeneratedReports : "GeneratedByUser"
    Users |o--o{ AuditLogs : "User"
    Users ||--o{ Notifications : "User"
    Users |o--o{ SystemSettings : "UpdatedByUser"
    Users ||--o{ PrivacyNoticeAcknowledgements : "User"
```
