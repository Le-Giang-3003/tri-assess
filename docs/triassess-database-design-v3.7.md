# TriAssess — Database Design (v3.7)

> Physical data model and data dictionary. DBMS: SQL Server · ORM: EF Core 8 · 62 tables in 11 modules.
> Source of requirements: `triassess-functional-requirements.md` v2.3 (FR) and
> `triassess-business-rules.md` v2.2 (BR). Every table states the requirements it serves.
> v3 replaces numeric scoring with **claim-based triangulation** and adds the milestone model of the
> supervisor's guide v1.3 (Review 1, Review 2, Committee 1.1). v3.1 aligns OGA and individual eligibility with the
> SEP490 syllabus (ID 14085, decision 377/QĐ-ĐHFPT, 04/09/2026).
> v3.4 adds `ReviewSessions.CancellationReason` for `FR-SCH-12`, names the FR that owns each
> status transition, and extends the §13 checklist to 32 rules.
> v3.5 replaces the sequential-GUID primary key with `int IDENTITY`: 56 tables change their
> primary key, and 155 key columns across 58 tables change type. It also records that ids are
> guessable, so the assignment check is the only barrier.
> v3.6 corrects the syllabus citations only — no schema change, no seed-value change.
> **v3.7** corrects §5 and §14 about the Review 1 and Review 2 seed frameworks, which exist, and
> documents what `ClaimSources.CheckKey` resolves against — no schema change either.
> See §15 for the change log.

---

## 0. Conventions

| Convention | Decision | Reason |
| --- | --- | --- |
| Table names | PascalCase, plural (`Teams`, `ClaimResults`) | EF Core default |
| Primary key | `Id int IDENTITY(1,1)` | Narrow clustered key: 4 bytes instead of 16, and every nonclustered index carries it |
| Id exposure | Ids are sequential and **guessable**. No id is a secret: every endpoint checks account role **and** assignment (`NFR-05`), and the Industry endpoints also check `ReviewSessions.JudgmentLockedAt` (`BR-31`) | Replaces the retired "safe to expose in URLs" rationale of the GUID key |
| PK exceptions | Seeded lookups (`Roles`, `MetricDefinitions`, `SystemSettings`, `DailySlotTemplates`, `ArtifactTypes`) use `int`/`tinyint` or a natural key; `AuditLogs` uses `bigint IDENTITY` | Lookups are seeded; the audit log is append-only and large |
| Business key | Every business table declares a **business key** (natural identifier), enforced by a UNIQUE index | Used as the identifier in the logical ERD; prevents duplicates on re-import |
| Foreign keys | `<Entity>Id`; profile references use domain names (`StudentId`, `LecturerId`) | Column name tells the target |
| Enums | `nvarchar(30)` + `CHECK`, mapped by EF Core value conversion | Readable in the database; adding a value only changes the CHECK |
| Time | `datetime2`, always **UTC**, column names end with `At` | Deployment-independent |
| Dates | `date` for term boundaries only | No time meaning |
| Claim values | `decimal(18,4)` for every observation value; levels encoded Pass = 2, NeedsRevision = 1, Fail = 0; Yes = 1, No = 0 | One comparison algorithm for all claim types |
| JSON | `nvarchar(max)` + `CHECK (ISJSON(col) = 1)` | Only for semi-structured data never queried by column (evidence locations, algorithm parameters) |
| Audit columns | Tables marked **[audit]** also have `CreatedAt` and `UpdatedAt` (`datetime2 NOT NULL`) | Written once here |
| Deletion | No hard delete of assessment data; use `Status` / `IsActive` | Auditability and traceability |
| Immutability | Published frameworks, baseline registration forms, sealed submissions and approved decisions are never edited; changes create a new version or a new record | Every judgment traces back to the exact inputs used |
| Change history | All changes to business tables are written to `AuditLogs` by an EF Core interceptor | One mechanism instead of `*_History` tables |
| Status ↔ state machine | Every `Status` column has a state machine whose values match exactly (`triassess-use-cases.md` §6), and **every transition is owned by one FR** | Required by the supervisor's guide (§9, §10); an unowned transition means nobody can perform it |

**Consequences of the integer key.** EF Core assigns no key before `SaveChanges`, so imports and seeds correlate rows by **business key**, never by `Id`: the Excel import inserts the object graph in one `SaveChanges` and does not use `SqlBulkCopy`; `HasData` is used only for the fixed lookups (`Roles`, `DailySlotTemplates`, `ArtifactTypes`, `MetricDefinitions`), while frameworks, `ClaimDefinitions` and `OgaComponents` are seeded by an idempotent runtime seeder that looks rows up by business key. Ids are never matched between environments, and the anonymized research dataset (`FR-RPT-05`) must not export raw ids, because a sequential id leaks ordering and volume.

**Application-level rules.** Rules spanning several tables cannot be SQL constraints. They are marked *(app)* and each one has a unit test (checklist in §13).

**Technical tables** are marked **[technical]**: they support operation (tokens, logs, jobs) and are excluded from the logical ERD.

---

## 1. Modules

| # | Module | Tables | Role |
| --- | --- | --- | --- |
| 1 | IAM — Identity & access | 7 | Who is who, which area of the app they may enter |
| 2 | ACD — Academic setup | 7 | Terms, teams, supervisors, milestones and their council composition |
| 3 | REG — Scope & traceability | 6 | Registration form versions and baseline, features, use cases, demo workflows |
| 4 | FWK — Assessment framework | 4 | Claims to verify, which sources verify them, thresholds, consequences |
| 5 | SCH — Scheduling | 10 | Slots, availability, councils, rooms, review sessions |
| 6 | EVD — Evidence | 4 | Tagged, versioned documents; repository; sealing |
| 7 | OBS — Observations | 6 | What each source recorded: judgments, contributions, demo issues, OGA, attendance |
| 8 | AI — AI Assessment Service | 3 | AI runs, AI claim checks, AI findings |
| 9 | ANL — Analytics Engine | 5 | Commits, pull requests, snapshots, metrics |
| 10 | TRI — Triangulation & decision | 6 | Claim results, team and per-student decisions, approvals, action items, generated reports |
| 11 | SYS — System | 4 | Audit log, notifications, settings, notice acknowledgements |

### The core idea in data

```
ClaimDefinitions ──► ClaimSources            (which sources verify a claim, how tools measure it)
       │
       ▼
ClaimObservations  (one row per team × round × claim × [student] × source)
   Internal  ◄── team declaration confirmed by the supervisor (UseCases, ContributionDeclarations, OgaScores, judgments)
   External  ◄── council observation (judgments, DemoIssues, AttendanceRecords, demo results)
   Industry  ◄── tools (MetricValues via AnalyticsSnapshots, AiClaimResults via AiAssessmentRuns)
       │
       ▼
ClaimResults       (agreement: SingleSource / Consistent / Conflict → Resolved; verdict against the threshold)
       │
       ▼
MilestoneDecisions (suggested outcome = worst ceiling of all verdicts) ──► DecisionApprovals, ActionItems
```

From any decision a user can trace back to the claim, each source's value, who recorded it, the AI rationale with evidence locations, and the commit the metrics were measured at.

---
## 2. IAM — Identity & access

### Users [audit]
Login account; holds no business data. Sign-in with Google OAuth; an optional fallback password. · Serves: FR-AUTH-01…05, FR-USR-01, BR-15, BR-20
Business key: `Email`

| Column | Type | Constraints | Meaning |
| --- | --- | --- | --- |
| Id | int | PK | |
| Email | nvarchar(256) | NOT NULL, UNIQUE | Google account email; match key for imports |
| GoogleSubjectId | nvarchar(64) | NULL, UNIQUE (filtered) | Google `sub` claim, stored at first sign-in; later sign-ins match on it |
| FullName | nvarchar(150) | NOT NULL | |
| PasswordHash | nvarchar(255) | NULL | NULL = no fallback password; hashed with ASP.NET Core `PasswordHasher<T>` |
| PasswordSetAt | datetime2 | NULL | |
| FailedLoginCount | int | NOT NULL, default 0 | Consecutive failed password attempts |
| LockoutEndAt | datetime2 | NULL | Temporary lockout after too many failures |
| IsActive | bit | NOT NULL, default 1 | Deactivate instead of delete |
| LastLoginAt | datetime2 | NULL | |

### Roles
Fixed account roles, seeded. · Serves: FR-USR-01
Business key: `Name`

| Column | Type | Constraints | Meaning |
| --- | --- | --- | --- |
| Id | int | PK | 1 Admin · 2 ProgramManager · 3 Lecturer · 4 Student |
| Name | nvarchar(30) | NOT NULL, UNIQUE | Used by authorization policies |

### UserRoles
Account role assignment; many-to-many because a PM is also a Lecturer. · Serves: FR-USR-01
Business key: `UserId`, `RoleId`

| Column | Type | Constraints | Meaning |
| --- | --- | --- | --- |
| UserId | int | PK, FK → Users | |
| RoleId | int | PK, FK → Roles | |
| AssignedAt | datetime2 | NOT NULL | |

### RefreshTokens [technical]
Rotating refresh tokens for JWT sessions. · Serves: FR-AUTH-02, NFR-06

| Column | Type | Constraints | Meaning |
| --- | --- | --- | --- |
| Id | int | PK | |
| UserId | int | NOT NULL, FK → Users | |
| TokenHash | char(64) | NOT NULL, UNIQUE | SHA-256 of the token; the raw token is never stored |
| ExpiresAt | datetime2 | NOT NULL | |
| CreatedAt | datetime2 | NOT NULL | |
| RevokedAt | datetime2 | NULL | Set on sign-out or rotation |
| ReplacedByTokenId | int | NULL, FK → RefreshTokens | Detects reuse of a rotated token |

### PasswordResetTokens [technical]
Single-use password reset links. · Serves: FR-AUTH-05

| Column | Type | Constraints | Meaning |
| --- | --- | --- | --- |
| Id | int | PK | |
| UserId | int | NOT NULL, FK → Users | |
| TokenHash | char(64) | NOT NULL, UNIQUE | SHA-256 of the emailed token |
| ExpiresAt | datetime2 | NOT NULL | 30 minutes after creation |
| UsedAt | datetime2 | NULL | Set on use; cannot be reused |
| CreatedAt | datetime2 | NOT NULL | |

### Students [audit]
Student profile, 1-1 with Users. · Serves: FR-ACD-02, FR-USR-04, FR-ANL-01
Business key: `StudentCode`

| Column | Type | Constraints | Meaning |
| --- | --- | --- | --- |
| UserId | int | PK, FK → Users | Shared primary key |
| StudentCode | nvarchar(20) | NOT NULL, UNIQUE | e.g. SE184279 |
| Major | nvarchar(50) | NULL | |
| Cohort | nvarchar(10) | NULL | e.g. K18 |
| GitHubUsername | nvarchar(100) | NULL, UNIQUE (filtered) | Attributes commits and pull requests to the student |

### Lecturers [audit]
Lecturer profile, 1-1 with Users. Supervisor, reviewer, chair and secretary are assignments, not profiles (BR-01). · Serves: FR-ACD-06, FR-SCH-03
Business key: `LecturerCode`

| Column | Type | Constraints | Meaning |
| --- | --- | --- | --- |
| UserId | int | PK, FK → Users | |
| LecturerCode | nvarchar(20) | NOT NULL, UNIQUE | |
| Department | nvarchar(100) | NULL | |

---

## 3. ACD — Academic setup

### Terms [audit]
Academic term. · Serves: FR-ACD-01, FR-REG-05
Business key: `Code`

| Column | Type | Constraints | Meaning |
| --- | --- | --- | --- |
| Id | int | PK | |
| Code | nvarchar(10) | NOT NULL, UNIQUE | e.g. FA26 |
| Name | nvarchar(100) | NOT NULL | |
| StartDate | date | NOT NULL | |
| EndDate | date | NOT NULL, CHECK > StartDate | |
| BaselineDeadline | datetime2 | NULL | Latest time a registration form can be marked baseline (end of week 6, BR-25) |
| Status | nvarchar(30) | NOT NULL | Upcoming · Active · Closed |

### ImportBatches [technical]
One Excel import: a term's team list or the lecturer list. · Serves: FR-ACD-02, FR-ACD-06, BR-20

| Column | Type | Constraints | Meaning |
| --- | --- | --- | --- |
| Id | int | PK | |
| ImportType | nvarchar(30) | NOT NULL | TeamList · LecturerList |
| TermId | int | NULL, FK → Terms | Required for TeamList |
| FileName | nvarchar(255) | NOT NULL | |
| StorageKey | nvarchar(500) | NOT NULL | Original file kept for disputes |
| ImportedByUserId | int | NOT NULL, FK → Users | |
| Status | nvarchar(30) | NOT NULL | Processing · Completed · Failed |
| TotalRows | int | NOT NULL | |
| SucceededRows | int | NOT NULL | |
| FailedRows | int | NOT NULL | |
| ErrorDetails | nvarchar(max) | NULL, JSON | Row number and reason for each failed row |
| CreatedAt | datetime2 | NOT NULL | |
| CompletedAt | datetime2 | NULL | |

CHECK: `ImportType = 'LecturerList' OR TermId IS NOT NULL`.

### Teams [audit]
A registered capstone project and its team (1-1 within a term). · Serves: FR-ACD-02, FR-ACD-03, FR-ACD-05
Business key: `TermId`, `ProjectCode`

| Column | Type | Constraints | Meaning |
| --- | --- | --- | --- |
| Id | int | PK | |
| TermId | int | NOT NULL, FK → Terms | |
| ProjectCode | nvarchar(20) | NOT NULL | e.g. FA26SE121 |
| NameEn | nvarchar(300) | NOT NULL | |
| NameVi | nvarchar(300) | NULL | |
| Description | nvarchar(max) | NULL | |
| Status | nvarchar(30) | NOT NULL | Active · Suspended · Completed |
| ImportBatchId | int | NULL, FK → ImportBatches | Import that created the team |

Index: UNIQUE (TermId, ProjectCode).

### TeamMembers
Team membership and leader. · Serves: FR-ACD-02, BR-05
Business key: `TeamId`, `StudentId`

| Column | Type | Constraints | Meaning |
| --- | --- | --- | --- |
| TeamId | int | PK, FK → Teams | |
| StudentId | int | PK, FK → Students | |
| IsLeader | bit | NOT NULL, default 0 | |
| JoinedAt | datetime2 | NOT NULL | |

Index: UNIQUE (TeamId) WHERE IsLeader = 1. *(app)* A student belongs to one team per term.

### TeamSupervisors
Supervisor assignment — the **Internal** pillar's human source. · Serves: BR-01, BR-02, BR-13
Business key: `TeamId`, `LecturerId`

| Column | Type | Constraints | Meaning |
| --- | --- | --- | --- |
| TeamId | int | PK, FK → Teams | |
| LecturerId | int | PK, FK → Lecturers | |
| IsPrimary | bit | NOT NULL | |

Index: UNIQUE (TeamId) WHERE IsPrimary = 1. *(app)* At most 2 supervisors per team (BR-13).

### AssessmentRounds [audit]
One milestone of a term. Its type decides what is assessed and whether an outcome is produced. · Serves: FR-ACD-04, BR-04, BR-12, BR-27
Business key: `TermId`, `Sequence`

| Column | Type | Constraints | Meaning |
| --- | --- | --- | --- |
| Id | int | PK | |
| TermId | int | NOT NULL, FK → Terms | |
| MilestoneType | nvarchar(30) | NOT NULL | ScopeReview (Review 1) · DesignReview (Review 2) · EligibilityCommittee (Committee 1.1) |
| Name | nvarchar(100) | NOT NULL | |
| Sequence | int | NOT NULL | Order within the term |
| FrameworkId | int | NOT NULL, FK → AssessmentFrameworks | *(app)* Published, and of the same milestone type |
| SlotRegistrationDeadline | datetime2 | NOT NULL | One deadline for all teams (BR-04) |
| FinalizeCutoffHours | int | NOT NULL, default 0 | `LockAt` = 00:00 of the review day minus this value |
| RequiredTeamSlots | int | NOT NULL, default 10 | Exact number of slots each team registers (BR-04) |
| TeamsPerCouncilSlot | int | NOT NULL, default 3 | Teams a council reviews in one slot (BR-11) |
| MaxSessionsPerLecturer | int | NULL | Workload cap for scheduling |
| ReviewerPolicy | nvarchar(30) | NOT NULL | Free · KeepAtLeastOne · AllNew — applies to council members with role Reviewer (BR-12) |
| DecisionPublishHours | int | NOT NULL, default 48 | Decision must be published within this time after the session (BR-29) |
| Status | nvarchar(30) | NOT NULL | Draft · SlotRegistration · Scheduling · Submission · Reviewing · Closed — transitions owned by `FR-ACD-08`; `Scheduling → Submission` is set by `FR-SCH-06` when a run is applied |

Index: UNIQUE (TermId, Sequence).

Default configuration:

| Milestone | Council roles | ReviewerPolicy |
| --- | --- | --- |
| Review 1 (ScopeReview) | 2 × Reviewer | Free |
| Review 2 (DesignReview) | 2 × Reviewer | KeepAtLeastOne |
| Committee 1.1 (EligibilityCommittee) | Chair, Reviewer, Secretary | AllNew |

### RoundCouncilRoles
Council composition of a milestone. · Serves: FR-ACD-04, FR-SCH-05, BR-09
Business key: `RoundId`, `CouncilRole`

| Column | Type | Constraints | Meaning |
| --- | --- | --- | --- |
| RoundId | int | PK, FK → AssessmentRounds | |
| CouncilRole | nvarchar(30) | PK | Chair · Reviewer · Secretary |
| MemberCount | int | NOT NULL, CHECK ≥ 1 | e.g. 2 reviewers |

---
## 4. REG — Scope & traceability

The registration form is the root of the traceability chain the committee checks: **feature → use case → demo workflow → demo result** (guide v1.3, §01, §10).

### RegistrationFormVersions [audit]
Versions of a team's registration form (v1.0 original, v1.1, v1.2 … baseline). · Serves: FR-REG-01…05, BR-25
Business key: `TeamId`, `VersionLabel`

| Column | Type | Constraints | Meaning |
| --- | --- | --- | --- |
| Id | int | PK | |
| TeamId | int | NOT NULL, FK → Teams | |
| VersionLabel | nvarchar(10) | NOT NULL | 1.0, 1.1, 1.2 … |
| Sequence | int | NOT NULL | Ordering; 1 for v1.0 |
| Status | nvarchar(30) | NOT NULL | Draft · Submitted · Approved · Baseline |
| FileName | nvarchar(255) | NULL | Uploaded document (.docx or .pdf) |
| StorageKey | nvarchar(500) | NULL | |
| Sha256 | char(64) | NULL | Integrity of the uploaded file |
| SubmittedAt | datetime2 | NULL | Leader sends to the supervisor |
| ApprovedByLecturerId | int | NULL, FK → Lecturers | Supervisor |
| ApprovedAt | datetime2 | NULL | |
| BaselineAt | datetime2 | NULL | Set when marked baseline |

Index: UNIQUE (TeamId, VersionLabel) · UNIQUE (TeamId, Sequence) · UNIQUE (TeamId) WHERE Status = 'Baseline'.
*(app)* v1.0 is created by the PM or supervisor and is never edited; a new version copies the previous version's features; no new version after a baseline exists; baseline only before `Terms.BaselineDeadline` (BR-25).

### RegistrationFormChanges
Record of Changes of a version, using the university's A/M/D convention. · Serves: FR-REG-02, BR-25
Business key: `FormVersionId`, `Sequence`

| Column | Type | Constraints | Meaning |
| --- | --- | --- | --- |
| Id | int | PK | |
| FormVersionId | int | NOT NULL, FK → RegistrationFormVersions | |
| Sequence | int | NOT NULL | Order within the version |
| ChangeType | nvarchar(30) | NOT NULL | Added · Modified · Deleted |
| Description | nvarchar(1000) | NOT NULL | One meaningful scope change |
| ReasonActionItemId | int | NULL, FK → ActionItems | The Review 1 feedback item that caused this change — answers "which feedback led to which change" |
| Reference | nvarchar(200) | NULL | Free-text reference when not from an action item (e.g. supervisor meeting week 3) |

### RegisteredFeatures [audit]
Features listed in a registration form version. The baseline version's features are the official scope. · Serves: FR-REG-02, FR-REG-10
Business key: `FormVersionId`, `Code`

| Column | Type | Constraints | Meaning |
| --- | --- | --- | --- |
| Id | int | PK | |
| FormVersionId | int | NOT NULL, FK → RegistrationFormVersions | |
| Code | nvarchar(20) | NOT NULL | e.g. FR-07 |
| Title | nvarchar(300) | NOT NULL | Written as actor behaviour |
| ActorName | nvarchar(100) | NOT NULL | |
| Priority | nvarchar(30) | NOT NULL | Must · Should · Nice |
| IsOutOfScope | bit | NOT NULL, default 0 | Explicit out-of-scope item |

Index: UNIQUE (FormVersionId, Code).

### UseCases [audit]
The team's use case register (Report 3) with the three sources of its completion status. · Serves: FR-REG-06, FR-REG-07, FR-OBS-05, FR-AI-02, BR-33
Business key: `TeamId`, `Code`

| Column | Type | Constraints | Meaning |
| --- | --- | --- | --- |
| Id | int | PK | |
| TeamId | int | NOT NULL, FK → Teams | |
| Code | nvarchar(20) | NOT NULL | e.g. UC-12 |
| Name | nvarchar(300) | NOT NULL | Verb + object |
| FeatureId | int | NULL, FK → RegisteredFeatures | *(app)* A feature of the baseline version |
| RegisteredInReport3 | bit | NOT NULL | Counts in the denominator of B1 |
| TransactionCount | int | NOT NULL, CHECK ≥ 1 | Declared by the team; B2 counts 3–7 |
| TeamStatus | nvarchar(30) | NOT NULL | NotStarted · InProgress · Completed · Dropped — **Internal** source |
| ChangeNote | nvarchar(1000) | NULL | *(app)* Required when Dropped or changed versus Report 3 |
| SupervisorConfirmedAt | datetime2 | NULL | Supervisor confirmed the team's status |
| DemoResult | nvarchar(30) | NOT NULL, default 'NotDemoed' | NotDemoed · Passed · Failed — **External** source, recorded at Committee 1.1 |
| DemoTransactionsVerified | bit | NULL | Council checked the declared transaction count on this use case (3 random checks) |
| AiCodeEvidence | nvarchar(30) | NOT NULL, default 'Unknown' | Unknown · Found · NotFound — **Industry** source |
| AiRunId | int | NULL, FK → AiAssessmentRuns | Run that produced `AiCodeEvidence` |

Index: UNIQUE (TeamId, Code).

### DemoWorkflows [audit]
Demo workflows registered at Review 2 and demonstrated at Committee 1.1. · Serves: FR-REG-08, FR-REG-09, FR-OBS-05, BR-26
Business key: `TeamId`, `Code`

| Column | Type | Constraints | Meaning |
| --- | --- | --- | --- |
| Id | int | PK | |
| TeamId | int | NOT NULL, FK → Teams | |
| Code | nvarchar(10) | NOT NULL | WF01 … |
| Title | nvarchar(200) | NOT NULL | |
| Actors | nvarchar(300) | NOT NULL | |
| Preconditions | nvarchar(1000) | NULL | Accounts and sample data prepared |
| ExpectedResult | nvarchar(1000) | NOT NULL | Observable result (new state, notification…) |
| HasExceptionBranch | bit | NOT NULL | *(app)* At least one workflow per team has one |
| DurationMinutes | int | NOT NULL | |
| PresenterStudentId | int | NULL, FK → Students | |
| SortOrder | int | NOT NULL | |
| FrozenAt | datetime2 | NULL | Set when the Review 2 decision is published (BR-26) |
| DemoResult | nvarchar(30) | NOT NULL, default 'NotDemoed' | NotDemoed · Passed · Failed — recorded at Committee 1.1 |
| DemoNote | nvarchar(1000) | NULL | |

Index: UNIQUE (TeamId, Code). *(app)* 4–7 workflows per team when frozen; changes after freezing need a note from the supervisor or a reviewer (recorded in `AuditLogs`).

### DemoWorkflowUseCases
Use cases covered by a workflow (many-to-many decomposed). · Serves: FR-REG-08, FR-REG-10
Business key: `WorkflowId`, `UseCaseId`

| Column | Type | Constraints | Meaning |
| --- | --- | --- | --- |
| WorkflowId | int | PK, FK → DemoWorkflows | |
| UseCaseId | int | PK, FK → UseCases | |

The mandatory features of the committee = features of the use cases covered by frozen workflows.

---

## 5. FWK — Assessment framework

A framework is a versioned, published catalog of **claims** for one milestone type. Changing thresholds or conditions in a later term is configuration, not code.

### AssessmentFrameworks [audit]
· Serves: FR-FWK-01, FR-FWK-04, FR-FWK-05, BR-21
Business key: `Code`, `Version`

| Column | Type | Constraints | Meaning |
| --- | --- | --- | --- |
| Id | int | PK | |
| Code | nvarchar(30) | NOT NULL | e.g. SE-COMMITTEE-1.1 |
| Version | int | NOT NULL | |
| MilestoneType | nvarchar(30) | NOT NULL | ScopeReview · DesignReview · EligibilityCommittee |
| Name | nvarchar(200) | NOT NULL | |
| SourceDocument | nvarchar(300) | NULL | e.g. Syllabus SEP490 ID 14085, guide v1.3 |
| Status | nvarchar(30) | NOT NULL | Draft · Published · Archived |
| PublishedAt | datetime2 | NULL | |
| CreatedByUserId | int | NOT NULL, FK → Users | |

Index: UNIQUE (Code, Version).

### ClaimDefinitions [audit]
A statement to verify for each team (or each student), its measurement and its consequence. · Serves: FR-FWK-01, FR-TRI-02, FR-TRI-05, BR-28
Business key: `FrameworkId`, `Code`

| Column | Type | Constraints | Meaning |
| --- | --- | --- | --- |
| Id | int | PK | |
| FrameworkId | int | NOT NULL, FK → AssessmentFrameworks | |
| Code | nvarchar(20) | NOT NULL | e.g. A1, B1, TC3, R1-04 |
| Category | nvarchar(30) | NOT NULL | Condition · Criterion |
| Title | nvarchar(300) | NOT NULL | |
| Description | nvarchar(max) | NULL | |
| GuidanceForTeams | nvarchar(max) | NULL | What the team should prepare |
| ValueType | nvarchar(30) | NOT NULL | Level · YesNo · Number |
| Scope | nvarchar(30) | NOT NULL | Team · Individual |
| Comparator | nvarchar(30) | NULL | Gte · Lte — for YesNo and Number |
| Threshold | decimal(18,4) | NULL | e.g. 0.75 for B1, 20 for B2, 3 for B3 |
| Tolerance | decimal(18,4) | NOT NULL, default 0 | Maximum spread between sources still counted as consistent |
| IsCritical | bit | NOT NULL, default 0 | TC3, TC7, TC9 |
| ConsequenceScope | nvarchar(30) | NOT NULL, default 'Team' | Team · Student — whether a ceiling limits the whole team's outcome or only the student's (e.g. cheating → team; OGA < 5 → that student) |
| CeilingOnNotMet | nvarchar(30) | NULL | Best outcome allowed when a YesNo/Number claim is not met |
| CeilingOnNeedsRevision | nvarchar(30) | NULL | Best outcome allowed when a Level claim is NeedsRevision |
| CeilingOnFail | nvarchar(30) | NULL | Best outcome allowed when a Level claim is Fail |
| SortOrder | int | NOT NULL | |

Index: UNIQUE (FrameworkId, Code). Ceiling values: Pass · PassWithRevisions · RetakeDefense2 · Redo (NULL = no effect; always NULL for feedback milestones).
*(app)* `Individual` claims cannot have an IndustryAI source (BR-22).

### ClaimSources
Which pillars verify a claim and how the Industry pillar measures it. · Serves: FR-FWK-02, BR-07
Business key: `ClaimDefinitionId`, `Source`

| Column | Type | Constraints | Meaning |
| --- | --- | --- | --- |
| ClaimDefinitionId | int | PK, FK → ClaimDefinitions | |
| Source | nvarchar(30) | PK | Internal · External · Industry |
| IsRequired | bit | NOT NULL | Result stays Pending until a required source is recorded |
| Origin | nvarchar(30) | NOT NULL | Manual (a person records a judgment) · Derived (computed from structured data or a tool) |
| CheckKey | nvarchar(50) | NULL | For Derived: a rule key (e.g. `artifact.tags_present.review1`), a metric key, or an AI check key — see the note below this table |
| PassThreshold | decimal(18,4) | NULL | Derived Level only: numeric value mapped to Pass at or beyond this |
| FailThreshold | decimal(18,4) | NULL | Derived Level only: mapped to Fail at or beyond this |
| InputHint | nvarchar(300) | NULL | What the person should look at when recording |

**What `CheckKey` resolves against.** `FR-FWK-02` requires every `Derived` source to name a key that
exists, and `FR-FWK-04` refuses to publish a framework whose keys do not. There is no catalog table:
a key is valid when it is one of

1. a **rule key** implemented in the derivation engine (`FR-TRI-01`) — the list below,
2. a `MetricDefinitions.Key` (Analytics), or
3. an AI check key implemented by `FR-AI-02`.

Group 1 is deliberately code, not data: a key with no computation behind it would seed cleanly and
then silently produce no observation. `NFR-21` is unaffected — it forbids hard-coding thresholds,
ceilings, slot times, weights and council composition, not the set of computations that exist.

Rule keys in use:

| Key | Claim | Source tables |
| --- | --- | --- |
| `artifact.tags_present.review1` | R1-09 | `SubmissionArtifacts` |
| `artifact.tags_present.review2` | R2-02 | `SubmissionArtifacts` |
| `registration.version_reviewed` | R1-10 | `RegistrationFormVersions`, `RegistrationFormChanges` |
| `registration.baseline_before_deadline` | R2-01 | `RegistrationFormVersions`, `Terms` |
| `workflow.registration_valid` | R2-09 | `DemoWorkflows` |

Definitions of the five keys above: `triassess-review-1-2.md` §5. They are the only rule keys any
document names so far.

**The Committee 1.1 framework still needs two.** Its `C1a` and `C3` claims each take an Industry
observation from a sealed-artifact tag rule — `Report1`…`Report6` present for `C1a`, `Slide` and
`DemoScript` present for `C3` — and §5 seeds those sources above. Both are described in prose only
(`triassess-committee-1-1.md` §7 and §7.2); **neither has been given a key name in any document**,
so `FR-FWK-04` has nothing to resolve for them and the 1.1 framework cannot be published as it
stands. See §14 item 5.

### ClaimStandardRefs
Anchors a claim to an industry standard or official document — the basis of the "industry standard" pillar and of RQ1. · Serves: FR-FWK-03
Business key: `ClaimDefinitionId`, `Standard`, `Reference`

| Column | Type | Constraints | Meaning |
| --- | --- | --- | --- |
| Id | int | PK | |
| ClaimDefinitionId | int | NOT NULL, FK → ClaimDefinitions | |
| Standard | nvarchar(50) | NOT NULL | e.g. ISO/IEC 25010, UML 2.5.1, Syllabus SEP490 |
| Reference | nvarchar(100) | NOT NULL | Clause or section |
| Note | nvarchar(500) | NULL | |

### Seed: framework SE-COMMITTEE-1.1 v1 (from the Defense 1.1 guide)

| Code | Category | ValueType · Scope | Threshold | Sources (Industry check) | Ceiling |
| --- | --- | --- | --- | --- | --- |
| A1 | Condition | YesNo · Individual, consequence Team | = Yes | Internal (declared ownership) · External (explains own code) · Industry (commit share on owned modules) | NotMet → Redo (whole team: syllabus "in case of cheating found, the whole team is not allowed to defend") |
| A2 | Condition | YesNo · Team | = Yes | External (at least one complete use case demoed) | NotMet → Redo |
| A3 | Condition | Number · Individual, consequence Student | lowest OGA part ≥ 2 | Internal (OGA scores) | NotMet → Redo for that student |
| B1 | Condition | Number · Team | ≥ 0.75 | Internal (declared completed / registered) · External (demo passed / registered) · Industry (AI code found / registered) | NotMet → RetakeDefense2 |
| B2 | Condition | Number · Team | ≥ 20 | Internal · External · Industry (AI transaction count) — use cases with 3–7 transactions | NotMet → RetakeDefense2 |
| B3 | Condition | Number · Team | ≤ 3 | External (logic errors logged) | NotMet → RetakeDefense2 |
| B4 | Condition | Number · Team | ≤ 1 | External (show-stoppers logged) | NotMet → RetakeDefense2 |
| B5 | Condition | Number · Team | highest current OGA among members ≥ 5 (i.e. not the whole team below 5) | Internal (OGA scores) | NotMet → RetakeDefense2 |
| S1 | Condition | Number · Individual, consequence Student | current OGA ≥ 5 | Internal (OGA scores) | NotMet → Redo for that student (not allowed to defend, fails the subject) |
| S2 | Condition | Number · Individual, consequence Student | supervisor-meeting attendance ≥ 0.80 | Internal (supervisor records the rate) | NotMet → Redo for that student (not eligible for the defense) |
| C1a | Condition | YesNo · Team | = Yes | External (dossier check) · Industry (system rule: tags Report1–Report6 present) | NotMet → PassWithRevisions |
| C1b | Condition | YesNo · Team | = Yes | External (language check) · Industry (AI: reports in English) | NotMet → PassWithRevisions |
| C2 | Condition | YesNo · Team | = Yes | External (reviewer installed on a clean machine) | NotMet → PassWithRevisions |
| C3 | Condition | YesNo · Team | = Yes | Industry (Slide and DemoScript tags present) · External | NotMet → PassWithRevisions |
| C4 | Condition | YesNo · Team | = Yes | Internal (contribution table) · Industry (declared share vs commit share within tolerance) | NotMet → PassWithRevisions |
| C5 | Condition | YesNo · Team | = Yes | External (attendance) | NotMet → PassWithRevisions |
| TC1…TC9 | Criterion | Level · Team (TC9 Individual, consequence Team) | — | Internal (supervisor pre-assessment) · External (council) · Industry where a check exists (TC2 commit regularity, TC3 SRS–code, TC4 SDD–code, TC5 test report realism) | Critical TC3, TC7, TC9: NeedsRevision or Fail → RetakeDefense2 · others: NeedsRevision → PassWithRevisions, Fail → RetakeDefense2 |

S1 and S2 come from the syllabus, not from the Defense 1.1 guide. The ceilings of the TC criteria follow the team's reading that a critical criterion below Pass forces RetakeDefense2 (`triassess-committee-1-1.md` §2.3) — configuration, not code.

### Seed: frameworks SE-REVIEW-1 v1 and SE-REVIEW-2 v1

Both frameworks are defined in `triassess-review-1-2.md` v1.1 and are not repeated here:
claims and sources in §2 and §3, the shared `ClaimDefinitions` configuration in §4, and the
derived-source `CheckKey` values in §5. `FR-FWK-06` can seed all three frameworks.

Two things in that document bind this schema:

- All 24 claims carry `CeilingOnNotMet`, `CeilingOnNeedsRevision` and `CeilingOnFail` as NULL and
  `IsCritical = 0` — ceilings exist only in an `EligibilityCommittee` framework (`FR-FWK-04`,
  `BR-27`). `ConsequenceScope` stays at its `Team` default and is never read at these milestones.
- The five new rule keys in `triassess-review-1-2.md` §5 must resolve under `ClaimSources.CheckKey`
  before either framework can be published (`FR-FWK-02`, `FR-FWK-04`).

Still open with the supervisor, carried from `triassess-review-1-2.md` §9: approval of the 11 + 13
claims, and the `R2-05` threshold, which is shared with C4 above.

---
## 6. SCH — Scheduling

Three levels of time: a **slot** (2h15), a **council slot** (a council in one slot and one room), and a **review session** (one team's 45-minute turn). The room is attached to the council slot, so the teams of a slot share the council's room. Scheduling runs in two phases: teams–councils–slots (hard constraints), then rooms (minimize room changes, BR-16).

### DailySlotTemplates [technical]
Slot times of a review day; used to generate `TimeSlots`. · Serves: FR-SCH-01, BR-10

| Column | Type | Constraints | Meaning |
| --- | --- | --- | --- |
| SlotNumber | tinyint | PK | 1–5 |
| StartTime | time(0) | NOT NULL | |
| EndTime | time(0) | NOT NULL, CHECK > StartTime | |
| IsActive | bit | NOT NULL, default 1 | |

Seed: 07:00–09:15 · 09:30–11:45 · 12:30–14:45 · 15:00–17:15 · 18:15–20:30.

### TimeSlots
Concrete slots of a milestone. · Serves: FR-SCH-02…04
Business key: `RoundId`, `StartAt`

| Column | Type | Constraints | Meaning |
| --- | --- | --- | --- |
| Id | int | PK | |
| RoundId | int | NOT NULL, FK → AssessmentRounds | |
| SlotNumber | tinyint | NOT NULL | Position in the day; tells the algorithm which slots are consecutive |
| StartAt | datetime2 | NOT NULL | |
| EndAt | datetime2 | NOT NULL, CHECK > StartAt | |
| CreatedAt | datetime2 | NOT NULL | |

Index: UNIQUE (RoundId, StartAt).

### Rooms [audit]
Rooms, which may be added after scheduling. · Serves: FR-SCH-08, BR-16
Business key: `Code`

| Column | Type | Constraints | Meaning |
| --- | --- | --- | --- |
| Id | int | PK | |
| Code | nvarchar(20) | NOT NULL, UNIQUE | |
| Building | nvarchar(50) | NULL | |
| IsActive | bit | NOT NULL, default 1 | |

### LecturerAvailabilities
· Serves: FR-SCH-03, BR-03
Business key: `LecturerId`, `TimeSlotId`

| Column | Type | Constraints | Meaning |
| --- | --- | --- | --- |
| LecturerId | int | PK, FK → Lecturers | |
| TimeSlotId | int | PK, FK → TimeSlots | |
| CreatedAt | datetime2 | NOT NULL | |

### TeamAvailabilities
· Serves: FR-SCH-04, BR-04
Business key: `TeamId`, `TimeSlotId`

| Column | Type | Constraints | Meaning |
| --- | --- | --- | --- |
| TeamId | int | PK, FK → Teams | |
| TimeSlotId | int | PK, FK → TimeSlots | |
| RegisteredByStudentId | int | NOT NULL, FK → Students | *(app)* The leader |
| CreatedAt | datetime2 | NOT NULL | |

*(app)* Saved as one set of exactly `RequiredTeamSlots` rows in one transaction, until the round-wide deadline.

### ScheduleRuns [technical]
Each run of the scheduling algorithm, both phases. · Serves: FR-SCH-05, FR-SCH-06, FR-SCH-09

| Column | Type | Constraints | Meaning |
| --- | --- | --- | --- |
| Id | int | PK | |
| RoundId | int | NOT NULL, FK → AssessmentRounds | |
| RunType | nvarchar(30) | NOT NULL | TeamScheduling · RoomAssignment |
| Algorithm | nvarchar(30) | NOT NULL | ILP · GA · Hybrid · Greedy |
| Parameters | nvarchar(max) | NOT NULL, JSON | Parameters and soft-constraint weights |
| Status | nvarchar(30) | NOT NULL | Running · Succeeded · Infeasible · Failed |
| ObjectiveValue | decimal(18,4) | NULL | |
| UnscheduledTeams | int | NULL | |
| RoomChanges | int | NULL | Phase 2 measure for BR-16 |
| Log | nvarchar(max) | NULL | Infeasibility reasons, warnings |
| IsApplied | bit | NOT NULL, default 0 | |
| TriggeredByUserId | int | NOT NULL, FK → Users | |
| StartedAt | datetime2 | NOT NULL | |
| FinishedAt | datetime2 | NULL | |

Index: UNIQUE (RoundId, RunType) WHERE IsApplied = 1.

### Councils [audit]
· Serves: FR-SCH-05, FR-SCH-07
Business key: `RoundId`, `Code`

| Column | Type | Constraints | Meaning |
| --- | --- | --- | --- |
| Id | int | PK | |
| RoundId | int | NOT NULL, FK → AssessmentRounds | |
| Code | nvarchar(20) | NOT NULL | e.g. C11-03 |
| ScheduleRunId | int | NULL, FK → ScheduleRuns | NULL = created manually |

Index: UNIQUE (RoundId, Code).

### CouncilMembers
A lecturer in a council with a council role — the **External** pillar's source. · Serves: BR-01, BR-02, BR-09, BR-12
Business key: `CouncilId`, `LecturerId`

| Column | Type | Constraints | Meaning |
| --- | --- | --- | --- |
| CouncilId | int | PK, FK → Councils | |
| LecturerId | int | PK, FK → Lecturers | |
| CouncilRole | nvarchar(30) | NOT NULL | Chair · Reviewer · Secretary |

*(app)* Members per role match `RoundCouncilRoles`; BR-02 for every role; `ReviewerPolicy` for role Reviewer.

### CouncilSlots [audit]
A council occupying one slot in one room. · Serves: FR-SCH-05, FR-SCH-09, BR-11, BR-16
Business key: `CouncilId`, `TimeSlotId`

| Column | Type | Constraints | Meaning |
| --- | --- | --- | --- |
| Id | int | PK | |
| CouncilId | int | NOT NULL, FK → Councils | |
| TimeSlotId | int | NOT NULL, FK → TimeSlots | |
| RoomId | int | NULL, FK → Rooms | NULL until phase 2 or manual assignment |
| MeetingUrl | nvarchar(500) | NULL | |

Index: UNIQUE (CouncilId, TimeSlotId) · UNIQUE (TimeSlotId, RoomId) WHERE RoomId IS NOT NULL.

### ReviewSessions [audit]
One team's turn in a council slot. · Serves: FR-SCH-05, FR-SCH-07, FR-SCH-12, FR-OBS-04, FR-OBS-10, BR-31
Business key: `RoundId`, `TeamId`

| Column | Type | Constraints | Meaning |
| --- | --- | --- | --- |
| Id | int | PK | |
| RoundId | int | NOT NULL, FK → AssessmentRounds | Repeated on purpose for the unique index; *(app)* equals the council's round |
| CouncilSlotId | int | NOT NULL, FK → CouncilSlots | |
| TeamId | int | NOT NULL, FK → Teams | |
| Position | tinyint | NOT NULL, CHECK ≥ 1 | Turn in the slot; *(app)* ≤ `TeamsPerCouncilSlot` |
| Status | nvarchar(30) | NOT NULL | Scheduled · InProgress · Completed · Cancelled — opened, locked and closed by `FR-OBS-10`; cancelled by `FR-SCH-12` |
| JudgmentLockedAt | datetime2 | NULL | Council locked its initial judgments; Industry evidence is revealed after this (BR-31) |
| DemoBuildSha | nvarchar(40) | NULL | SHA shown by the team's demo build; compared with `Submissions.CommitSha` (BR-42) |
| CancellationReason | nvarchar(500) | NULL | Why the PM cancelled this turn; required when `Status = 'Cancelled'` (FR-SCH-12). The audit log only stores old/new values, so the free-text reason needs its own column |

Index: UNIQUE (RoundId, TeamId) · UNIQUE (CouncilSlotId, Position). Start time = slot start + (Position − 1) × slot length / `TeamsPerCouncilSlot`.
CHECK: `Status <> 'Cancelled' OR CancellationReason IS NOT NULL`.
*(app)* A `Completed` session is never reopened or cancelled; a `Cancelled` session is never opened (FR-OBS-10, FR-SCH-12).

---

## 7. EVD — Evidence

### ArtifactTypes [audit]
Document tags. · Serves: FR-EVD-06, BR-17
Business key: `Code`

| Column | Type | Constraints | Meaning |
| --- | --- | --- | --- |
| Code | nvarchar(20) | PK | e.g. SRS, SDD |
| Name | nvarchar(100) | NOT NULL | |
| SortOrder | int | NOT NULL | |
| IsActive | bit | NOT NULL, default 1 | |

Seed: Slide · Report1 · Report2 · Report3 · Report4 · Report5 · Report6 · TestReport · ProjectTracking · DemoScript · Diagrams · SourcePackage · DemoVideo.

### Submissions [audit]
A team's evidence package for one milestone — exactly one per team per round. · Serves: FR-EVD-01, FR-EVD-04, FR-EVD-05, FR-EVD-08, BR-18, BR-19
Business key: `TeamId`, `RoundId`

| Column | Type | Constraints | Meaning |
| --- | --- | --- | --- |
| Id | int | PK | |
| TeamId | int | NOT NULL, FK → Teams | |
| RoundId | int | NOT NULL, FK → AssessmentRounds | |
| Status | nvarchar(30) | NOT NULL | Draft · Finalized · Sealed |
| IsAutoFinalized | bit | NOT NULL, default 0 | Sealed from Draft by the job (leader never finalized) |
| LockAt | datetime2 | NULL | 00:00 (UTC+7) of the team's review day − `FinalizeCutoffHours`; recomputed when the session moves |
| FinalizedAt | datetime2 | NULL | Last effective finalize; cleared on unfinalize |
| FinalizedByStudentId | int | NULL, FK → Students | |
| SealedAt | datetime2 | NULL | |
| CommitSha | char(40) | NULL | HEAD of the default branch captured at sealing (`LockAt`) for every submission (BR-18) |
| Note | nvarchar(1000) | NULL | |
| RowVersion | rowversion | NOT NULL | Guards uploads and unfinalize against the sealing job |

Index: UNIQUE (TeamId, RoundId) · (Status, LockAt).
CHECK: `Status <> 'Finalized' OR FinalizedAt IS NOT NULL` · `Status <> 'Sealed' OR SealedAt IS NOT NULL`.
*(app)* Upload only in Draft before `LockAt`; unfinalize only in Finalized before `LockAt`; all under an `UPDLOCK` on the row; the sealing job is idempotent and captures `CommitSha`. The job skips teams whose `ReviewSessions` row is `Cancelled` (FR-EVD-05); when a turn is rescheduled, `LockAt` is recomputed but an already `Sealed` submission stays sealed (BR-19, FR-SCH-12).

### SubmissionArtifacts
One uploaded version of one tagged document; append-only. · Serves: FR-EVD-01…03, BR-17
Business key: `SubmissionId`, `ArtifactTypeCode`, `Version`

| Column | Type | Constraints | Meaning |
| --- | --- | --- | --- |
| Id | int | PK | |
| SubmissionId | int | NOT NULL, FK → Submissions | |
| ArtifactTypeCode | nvarchar(20) | NOT NULL, FK → ArtifactTypes | Tag chosen at upload |
| Version | int | NOT NULL, CHECK ≥ 1 | Assigned by the system: max of the tag + 1 |
| FileName | nvarchar(255) | NULL | Original name |
| StorageKey | nvarchar(500) | NULL | |
| ExternalUrl | nvarchar(500) | NULL | e.g. demo video link |
| ContentType | nvarchar(100) | NULL | |
| SizeBytes | bigint | NULL | |
| Sha256 | char(64) | NULL | |
| ChangeNote | nvarchar(500) | NULL | |
| UploadedByStudentId | int | NOT NULL, FK → Students | |
| CreatedAt | datetime2 | NOT NULL | |

Index: UNIQUE (SubmissionId, ArtifactTypeCode, Version) · (SubmissionId, CreatedAt DESC). CHECK: `StorageKey IS NOT NULL OR ExternalUrl IS NOT NULL`.

### TeamRepositories [audit]
· Serves: FR-EVD-07, FR-ANL-01
Business key: `Provider`, `Owner`, `Name`

| Column | Type | Constraints | Meaning |
| --- | --- | --- | --- |
| Id | int | PK | |
| TeamId | int | NOT NULL, FK → Teams | |
| Provider | nvarchar(30) | NOT NULL | GitHub |
| Owner | nvarchar(100) | NOT NULL | |
| Name | nvarchar(100) | NOT NULL | |
| DefaultBranch | nvarchar(100) | NOT NULL | |
| IsActive | bit | NOT NULL | |
| LastSyncedAt | datetime2 | NULL | |
| RegisteredByStudentId | int | NOT NULL, FK → Students | |

Index: UNIQUE (Provider, Owner, Name) · UNIQUE (TeamId) WHERE IsActive = 1.

---
## 8. OBS — Observations

### ClaimObservations [audit]
What one source says about one claim for one team (or one student) in one milestone. Manual rows are recorded by people; derived rows are computed by the system from structured data or tools. · Serves: FR-OBS-01, FR-OBS-04, FR-TRI-01, BR-07, BR-31
Business key: `TeamId`, `RoundId`, `ClaimDefinitionId`, `StudentId`, `Source`

| Column | Type | Constraints | Meaning |
| --- | --- | --- | --- |
| Id | int | PK | |
| TeamId | int | NOT NULL, FK → Teams | |
| RoundId | int | NOT NULL, FK → AssessmentRounds | |
| ClaimDefinitionId | int | NOT NULL, FK → ClaimDefinitions | |
| StudentId | int | NULL, FK → Students | Required for Individual claims |
| Source | nvarchar(30) | NOT NULL | Internal · External · Industry |
| Origin | nvarchar(30) | NOT NULL | Manual · Derived |
| Status | nvarchar(30) | NOT NULL | Declared · Confirmed · Recorded · Unavailable |
| Value | decimal(18,4) | NULL | Encoded value (see §0); NULL when Unavailable |
| InitialValue | decimal(18,4) | NULL | External only: value at `JudgmentLockedAt`, kept if changed after reveal — measures anchoring |
| Note | nvarchar(2000) | NULL | |
| EvidenceRefs | nvarchar(max) | NULL, JSON | Files, lines, document sections, commit SHAs |
| RecordedByUserId | int | NULL, FK → Users | NULL for derived rows |
| RecordedAt | datetime2 | NOT NULL | |
| ConfirmedByLecturerId | int | NULL, FK → Lecturers | Internal: supervisor confirmation of a team declaration |
| ConfirmedAt | datetime2 | NULL | |
| AiRunId | int | NULL, FK → AiAssessmentRuns | Industry rows from AI |
| SnapshotId | int | NULL, FK → AnalyticsSnapshots | Industry rows from analytics |

Index: UNIQUE (TeamId, RoundId, ClaimDefinitionId, StudentId, Source).
Status by source: Internal Declared → Confirmed (or Recorded when the supervisor records directly); External Recorded; Industry Recorded or Unavailable (tool not run, AI disabled, or failed). *(app)* Manual Internal rows are read-only once the team's submission is sealed (BR-40).

### ContributionDeclarations [audit]
Team contribution table per milestone (guide v1.3 §4.3). · Serves: FR-OBS-02, claims C4, A1, R2-05
Business key: `TeamId`, `RoundId`, `StudentId`

| Column | Type | Constraints | Meaning |
| --- | --- | --- | --- |
| Id | int | PK | |
| TeamId | int | NOT NULL, FK → Teams | |
| RoundId | int | NOT NULL, FK → AssessmentRounds | |
| StudentId | int | NOT NULL, FK → Students | |
| RoleTitle | nvarchar(100) | NOT NULL | e.g. Team Leader, BA/Tester |
| DevelopmentWork | nvarchar(1000) | NULL | Modules owned |
| DocumentationWork | nvarchar(1000) | NULL | Report sections owned |
| OwnedPaths | nvarchar(1000) | NULL | Repository path patterns the student owns, one per line (e.g. `backend/src/Scheduling/**`); used for A1 |
| ManHours | decimal(7,1) | NOT NULL | |
| SharePercent | decimal(5,2) | NOT NULL | *(app)* Sum per team and round = 100 |
| Note | nvarchar(1000) | NULL | Explanation of large imbalances |
| SupervisorConfirmedAt | datetime2 | NULL | |

### DemoIssues [audit]
Defects observed during the demo, recorded by the secretary or reviewer. · Serves: FR-OBS-06, claims B3, B4
Business key: `ReviewSessionId`, `Sequence`

| Column | Type | Constraints | Meaning |
| --- | --- | --- | --- |
| Id | int | PK | |
| ReviewSessionId | int | NOT NULL, FK → ReviewSessions | |
| Sequence | int | NOT NULL | |
| Severity | nvarchar(30) | NOT NULL | Minor · LogicError · ShowStopper |
| Title | nvarchar(300) | NOT NULL | |
| StepsToReproduce | nvarchar(2000) | NULL | |
| ScreenshotStorageKey | nvarchar(500) | NULL | |
| WorkflowId | int | NULL, FK → DemoWorkflows | |
| RecordedByLecturerId | int | NOT NULL, FK → Lecturers | |

### OgaComponents [audit]
The seven OGA parts and their weights for a term, copied from the syllabus in force. · Serves: FR-ACD-07, BR-36
Business key: `TermId`, `ReportNo`

| Column | Type | Constraints | Meaning |
| --- | --- | --- | --- |
| Id | int | PK | |
| TermId | int | NOT NULL, FK → Terms | |
| ReportNo | tinyint | NOT NULL, CHECK 1–7 | |
| Name | nvarchar(100) | NOT NULL | e.g. Software Design (Report 4) |
| WeightPercent | decimal(5,2) | NOT NULL | *(app)* Sum per term = 100 |
| MinPartScore | decimal(4,2) | NOT NULL, default 2 | Syllabus: "require grade ≥ 2 for each part" |

Index: UNIQUE (TermId, ReportNo). Seed (syllabus ID 14085): Report 1 Project Introduction 4 · Report 2 Project Management Plan 8 · Report 3 Software Requirement 16 · Report 4 Software Design 18 · Report 5 Testing 18 · Report 6 User Guides 4 · Report 7 Implementation 32.

The Report Weighting table in the OCR'd syllabus PDF labels the Testing row "Report 6"; the Course Schedule (sessions 12 and 14) shows that Testing is Report 5 and User Guides is Report 6, so the seed above reads it that way. The seven weights sum to 100 either way.

### OgaScores [audit]
Process scores (OGA) of the 7 reports per student, entered by the supervisor. · Serves: FR-OBS-03, claims A3, B5, S1, BR-36
Business key: `TeamId`, `StudentId`, `ReportNo`

Current OGA of a student = Σ(weight × score) / Σ(weight) over the parts already graded. At Committee 1.1 (week 14) Report 7 is not graded yet, so the current OGA is computed from Reports 1–6 (or fewer).

| Column | Type | Constraints | Meaning |
| --- | --- | --- | --- |
| Id | int | PK | |
| TeamId | int | NOT NULL, FK → Teams | |
| StudentId | int | NOT NULL, FK → Students | |
| ReportNo | tinyint | NOT NULL, CHECK 1–7 | |
| Score | decimal(4,2) | NOT NULL, CHECK 0–10 | |
| EnteredByLecturerId | int | NOT NULL, FK → Lecturers | *(app)* A supervisor of the team |

### AttendanceRecords
· Serves: FR-OBS-07, claim C5
Business key: `ReviewSessionId`, `StudentId`

| Column | Type | Constraints | Meaning |
| --- | --- | --- | --- |
| ReviewSessionId | int | PK, FK → ReviewSessions | |
| StudentId | int | PK, FK → Students | |
| IsPresent | bit | NOT NULL | |
| AbsenceReason | nvarchar(500) | NULL | |
| RecordedByLecturerId | int | NOT NULL, FK → Lecturers | |
| RecordedAt | datetime2 | NOT NULL | |

---

## 9. AI — AI Assessment Service

### AiAssessmentRuns
One AI run on a sealed submission. Model and prompt version make results explainable and reproducible. · Serves: FR-AI-01, FR-AI-05, NFR-15, NFR-22…26
Business key: `SubmissionId`, `StartedAt`

| Column | Type | Constraints | Meaning |
| --- | --- | --- | --- |
| Id | int | PK | |
| SubmissionId | int | NOT NULL, FK → Submissions | *(app)* Status = Sealed |
| CommitSha | char(40) | NULL | From the submission |
| ModelName | nvarchar(100) | NOT NULL | |
| PromptVersion | nvarchar(30) | NOT NULL | Prompts are versioned in the repository |
| Status | nvarchar(30) | NOT NULL | Queued · Running · Succeeded · Failed |
| InputTokens | int | NULL | |
| OutputTokens | int | NULL | |
| CostUsd | decimal(10,4) | NULL | Estimated cost of the run |
| RequestLogKey | nvarchar(500) | NULL | Stored request/response log for traceability |
| ErrorMessage | nvarchar(max) | NULL | |
| TriggeredByUserId | int | NOT NULL, FK → Users | |
| StartedAt | datetime2 | NOT NULL | |
| FinishedAt | datetime2 | NULL | |

### AiClaimResults
The AI's answer for one claim check. Always labelled as AI-generated. · Serves: FR-AI-02, BR-22
Business key: `RunId`, `ClaimDefinitionId`

| Column | Type | Constraints | Meaning |
| --- | --- | --- | --- |
| Id | int | PK | |
| RunId | int | NOT NULL, FK → AiAssessmentRuns | |
| ClaimDefinitionId | int | NOT NULL, FK → ClaimDefinitions | |
| Value | decimal(18,4) | NOT NULL | Encoded value |
| Confidence | decimal(3,2) | NOT NULL, CHECK 0–1 | |
| Rationale | nvarchar(max) | NOT NULL | |
| EvidenceRefs | nvarchar(max) | NOT NULL, JSON | At least one location |

*(app)* Not returned to a council member for a team whose `ReviewSessions.JudgmentLockedAt` is still NULL (BR-31, FR-AI-01). The supervisor is not restricted: their pillar was frozen at sealing (BR-40).

### AiFindings
Document–code inconsistencies, risks, recommendations. · Serves: FR-AI-03, FR-AI-04
Business key: `RunId`, `Sequence`

| Column | Type | Constraints | Meaning |
| --- | --- | --- | --- |
| Id | int | PK | |
| RunId | int | NOT NULL, FK → AiAssessmentRuns | |
| Sequence | int | NOT NULL | |
| ClaimDefinitionId | int | NULL, FK → ClaimDefinitions | Claim the finding supports |
| FindingType | nvarchar(30) | NOT NULL | DocCodeInconsistency · Risk · Recommendation |
| Severity | nvarchar(30) | NOT NULL | Low · Medium · High |
| Title | nvarchar(200) | NOT NULL | |
| Description | nvarchar(max) | NOT NULL | |
| EvidenceRefs | nvarchar(max) | NOT NULL, JSON | |
| Status | nvarchar(30) | NOT NULL | Open · Confirmed · Dismissed — the human verdict used to measure AI precision |
| ReviewedByUserId | int | NULL, FK → Users | |
| ReviewedAt | datetime2 | NULL | |

*(app)* Same visibility rule as `AiClaimResults`: a council member neither reads a finding nor confirms or dismisses it before `JudgmentLockedAt` of that team's session (BR-31, FR-AI-04).

---

## 10. ANL — Analytics Engine

### MetricDefinitions
Seeded metric catalog. · Serves: FR-ANL-01…04
Business key: `Key`

| Column | Type | Constraints | Meaning |
| --- | --- | --- | --- |
| Key | nvarchar(50) | PK | e.g. `commit_share`, `owned_path_commit_share`, `commit_week_concentration`, `active_weeks`, `pr_review_ratio`, `line_coverage` |
| Name | nvarchar(100) | NOT NULL | |
| Unit | nvarchar(20) | NULL | |
| Provider | nvarchar(30) | NOT NULL | GitHub · SonarQube · Coverage |
| Scope | nvarchar(30) | NOT NULL | Team · Individual |
| HigherIsBetter | bit | NOT NULL | |
| Description | nvarchar(500) | NOT NULL | How it is computed |

### RepoCommits
· Serves: FR-ANL-01
Business key: `RepositoryId`, `Sha`

| Column | Type | Constraints | Meaning |
| --- | --- | --- | --- |
| RepositoryId | int | PK, FK → TeamRepositories | |
| Sha | char(40) | PK | |
| AuthorLogin | nvarchar(100) | NULL | Joined to `Students.GitHubUsername` at query time |
| AuthorEmail | nvarchar(256) | NULL | |
| CommittedAt | datetime2 | NOT NULL | |
| Additions | int | NOT NULL | |
| Deletions | int | NOT NULL | |
| IsMerge | bit | NOT NULL | Excluded from contribution metrics |
| Message | nvarchar(1000) | NULL | |

Index: (RepositoryId, CommittedAt).

### RepoPullRequests
· Serves: FR-ANL-01
Business key: `RepositoryId`, `Number`

| Column | Type | Constraints | Meaning |
| --- | --- | --- | --- |
| RepositoryId | int | PK, FK → TeamRepositories | |
| Number | int | PK | |
| Title | nvarchar(300) | NOT NULL | |
| AuthorLogin | nvarchar(100) | NULL | |
| State | nvarchar(30) | NOT NULL | Open · Merged · Closed (GitHub's state, not a TriAssess lifecycle) |
| ReviewCount | int | NOT NULL | |
| CommentCount | int | NOT NULL | |
| CreatedAt | datetime2 | NOT NULL | On GitHub |
| MergedAt | datetime2 | NULL | |
| ClosedAt | datetime2 | NULL | |
| SyncedAt | datetime2 | NOT NULL | |

### AnalyticsSnapshots
Metrics captured at one commit. · Serves: FR-ANL-02
Business key: `RepositoryId`, `CommitSha`, `CollectedAt`

| Column | Type | Constraints | Meaning |
| --- | --- | --- | --- |
| Id | int | PK | |
| RepositoryId | int | NOT NULL, FK → TeamRepositories | |
| SubmissionId | int | NULL, FK → Submissions | Set for the snapshot taken at sealing |
| CommitSha | char(40) | NOT NULL | |
| Status | nvarchar(30) | NOT NULL | Running · Succeeded · Failed |
| ToolVersions | nvarchar(max) | NULL, JSON | |
| ErrorMessage | nvarchar(max) | NULL | |
| CollectedAt | datetime2 | NOT NULL | |

### MetricValues
· Serves: FR-ANL-02, FR-TRI-01
Business key: `SnapshotId`, `MetricKey`, `StudentId`

| Column | Type | Constraints | Meaning |
| --- | --- | --- | --- |
| Id | int | PK | |
| SnapshotId | int | NOT NULL, FK → AnalyticsSnapshots | |
| MetricKey | nvarchar(50) | NOT NULL, FK → MetricDefinitions | |
| StudentId | int | NULL, FK → Students | For Individual metrics |
| Value | decimal(18,4) | NOT NULL | |

Index: UNIQUE (SnapshotId, MetricKey, StudentId).
*(app)* The analytics dashboard built on these rows is not served to a council member for a team whose session has not locked its judgments (BR-31, FR-ANL-03); supervisors and the team itself see it throughout the term.

---
## 11. TRI — Triangulation & decision

### ClaimResults [audit]
Triangulated result of one claim for one team (or student) in one milestone. · Serves: FR-TRI-02…05, BR-28, BR-32, BR-33
Business key: `TeamId`, `RoundId`, `ClaimDefinitionId`, `StudentId`

| Column | Type | Constraints | Meaning |
| --- | --- | --- | --- |
| Id | int | PK | |
| TeamId | int | NOT NULL, FK → Teams | |
| RoundId | int | NOT NULL, FK → AssessmentRounds | |
| ClaimDefinitionId | int | NOT NULL, FK → ClaimDefinitions | |
| StudentId | int | NULL, FK → Students | |
| Status | nvarchar(30) | NOT NULL | Pending · SingleSource · Consistent · Conflict · Resolved |
| SourceCount | int | NOT NULL | Sources with a value |
| Spread | decimal(18,4) | NULL | Max − min of the source values |
| FinalValue | decimal(18,4) | NULL | Consistent/SingleSource: the External value if present, else Internal, else Industry; Resolved: set by the council |
| Verdict | nvarchar(30) | NULL | Met · NotMet (YesNo, Number) · Pass · NeedsRevision · Fail (Level) |
| ResolutionNote | nvarchar(2000) | NULL | Required when Resolved |
| ResolvedByLecturerId | int | NULL, FK → Lecturers | Council member |
| ResolvedAt | datetime2 | NULL | |
| AlgorithmVersion | nvarchar(20) | NOT NULL | TRI-2 |
| ComputedAt | datetime2 | NOT NULL | |

Index: UNIQUE (TeamId, RoundId, ClaimDefinitionId, StudentId). Recomputed when an observation changes; a new observation after resolution reopens the result (Resolved → Conflict) if it still disagrees.

### MilestoneDecisions [audit]
The council's decision for one team at one milestone: minutes for Review 1/2, outcome for Committee 1.1. · Serves: FR-TRI-05…10, BR-09, BR-23, BR-27…30
Business key: `TeamId`, `RoundId`

| Column | Type | Constraints | Meaning |
| --- | --- | --- | --- |
| Id | int | PK | |
| TeamId | int | NOT NULL, FK → Teams | |
| RoundId | int | NOT NULL, FK → AssessmentRounds | |
| Status | nvarchar(30) | NOT NULL | Draft · PendingApproval · Approved · Published |
| Summary | nvarchar(max) | NOT NULL | Minutes: overall comments of the council |
| SuggestedOutcome | nvarchar(30) | NULL | Committee 1.1 only: worst ceiling of all verdicts (BR-28) |
| Outcome | nvarchar(30) | NULL | Pass · PassWithRevisions · RetakeDefense2 · Redo; *(app)* not better than SuggestedOutcome |
| OutcomeNote | nvarchar(2000) | NULL | Required when Outcome is worse than suggested |
| RevisionDueAt | datetime2 | NULL | Required when Outcome = PassWithRevisions |
| FollowUpResult | nvarchar(30) | NULL | Completed · Failed — set at RevisionDueAt (BR-30) |
| EffectiveOutcome | nvarchar(30) | NULL | Outcome, or Redo when FollowUpResult = Failed |
| BasisSnapshot | nvarchar(max) | NULL, JSON | Claim results at the time of sending for approval |
| PreparedByLecturerId | int | NOT NULL, FK → Lecturers | Council member |
| ApprovedAt | datetime2 | NULL | Last approval |
| PublishedAt | datetime2 | NULL | |
| PublishedByLecturerId | int | NULL, FK → Lecturers | |

Index: UNIQUE (TeamId, RoundId). CHECK: `Outcome IS NULL OR Outcome <> 'PassWithRevisions' OR RevisionDueAt IS NOT NULL`.
*(app)* At `ScopeReview` and `DesignReview` the row is still created, but `SuggestedOutcome`, `Outcome`, `OutcomeNote` and `RevisionDueAt` stay NULL and no `DecisionStudentOutcomes` rows are generated: those milestones produce minutes and action items only (BR-27, FR-TRI-06). BR-28 is therefore not evaluated for them.

### DecisionApprovals
Each council member's approval. · Serves: FR-TRI-08, BR-09
Business key: `DecisionId`, `LecturerId`

| Column | Type | Constraints | Meaning |
| --- | --- | --- | --- |
| DecisionId | int | PK, FK → MilestoneDecisions | |
| LecturerId | int | PK, FK → Lecturers | *(app)* Member of the team's council in that round |
| Decision | nvarchar(30) | NOT NULL | Approved · Rejected |
| Comment | nvarchar(1000) | NULL | Required when Rejected |
| SignedAt | datetime2 | NOT NULL | |

*(app)* Approved when every council member approved; any rejection or edit clears all approvals and returns to Draft.

### DecisionStudentOutcomes [audit]
Committee 1.1 outcome of each student. A student's outcome is never better than the team's and can be worse because of individual conditions (A3, S1, S2). · Serves: FR-TRI-05, FR-TRI-06, FR-RPT-03, BR-35
Business key: `DecisionId`, `StudentId`

| Column | Type | Constraints | Meaning |
| --- | --- | --- | --- |
| DecisionId | int | PK, FK → MilestoneDecisions | |
| StudentId | int | PK, FK → Students | |
| SuggestedOutcome | nvarchar(30) | NOT NULL | Worst of the team's suggested outcome and the student's own ceilings |
| Outcome | nvarchar(30) | NOT NULL | *(app)* Not better than SuggestedOutcome, nor than the team's Outcome |
| OutcomeNote | nvarchar(1000) | NULL | Required when worse than suggested |
| EffectiveOutcome | nvarchar(30) | NOT NULL | Outcome, or Redo when the team's follow-up fails |
| ReasonClaimCodes | nvarchar(200) | NULL | Claims that caused the student's own ceiling, e.g. `S1` (BR-39) |

### ActionItems [audit]
Feedback items (Review 1/2) and revision requests (Committee 1.1), with the team's response and verification. · Serves: FR-TRI-07, FR-TRI-11, FR-TRI-12, BR-30
Business key: `DecisionId`, `Code`

| Column | Type | Constraints | Meaning |
| --- | --- | --- | --- |
| Id | int | PK | |
| DecisionId | int | NOT NULL, FK → MilestoneDecisions | |
| Code | nvarchar(20) | NOT NULL | e.g. RQ-03 |
| Description | nvarchar(2000) | NOT NULL | |
| Priority | nvarchar(30) | NOT NULL | Mandatory · Recommended |
| ClaimDefinitionId | int | NULL, FK → ClaimDefinitions | Claim the item addresses |
| DueAt | datetime2 | NULL | Mandatory items of a PassWithRevisions decision default to `RevisionDueAt` |
| Status | nvarchar(30) | NOT NULL | Open · Submitted · Verified · Rejected |
| TeamResponse | nvarchar(2000) | NULL | |
| ResponseArtifactId | int | NULL, FK → SubmissionArtifacts | Evidence of the fix |
| SubmittedAt | datetime2 | NULL | |
| VerifiedByLecturerId | int | NULL, FK → Lecturers | Committee 1.1: the council member with role Reviewer |
| VerifiedAt | datetime2 | NULL | |
| VerificationNote | nvarchar(1000) | NULL | Required when Rejected |

Index: UNIQUE (DecisionId, Code).

### GeneratedReports [technical]
Files generated by the system: evidence dossier before a session, minutes, revision request table, round summary. · Serves: FR-OBS-08, FR-TRI-09, FR-RPT-02

| Column | Type | Constraints | Meaning |
| --- | --- | --- | --- |
| Id | int | PK | |
| ReportType | nvarchar(30) | NOT NULL | EvidenceDossier · Minutes · RevisionRequests · RoundSummary · ResearchDataset |
| TeamId | int | NULL, FK → Teams | |
| RoundId | int | NULL, FK → AssessmentRounds | |
| FileName | nvarchar(255) | NOT NULL | |
| StorageKey | nvarchar(500) | NOT NULL | |
| GeneratedByUserId | int | NULL, FK → Users | NULL when generated by a job |
| CreatedAt | datetime2 | NOT NULL | |

---

## 12. SYS — System

### AuditLogs [technical]
Append-only change log, written by an EF Core `SaveChangesInterceptor`. · Serves: FR-USR-03, NFR-13

| Column | Type | Constraints | Meaning |
| --- | --- | --- | --- |
| Id | bigint | PK, IDENTITY | |
| UserId | int | NULL, FK → Users | NULL = system action |
| Action | nvarchar(50) | NOT NULL | Create · Update · Delete · Login · Export … |
| EntityType | nvarchar(100) | NOT NULL | |
| EntityId | nvarchar(64) | NOT NULL | String because some keys are composite |
| OldValues | nvarchar(max) | NULL, JSON | |
| NewValues | nvarchar(max) | NULL, JSON | |
| IpAddress | nvarchar(45) | NULL | |
| CreatedAt | datetime2 | NOT NULL | |

Index: (EntityType, EntityId) · (UserId, CreatedAt).

### Notifications [technical]
· Serves: FR-RPT-04, FR-ANL-04

| Column | Type | Constraints | Meaning |
| --- | --- | --- | --- |
| Id | int | PK | |
| UserId | int | NOT NULL, FK → Users | |
| Type | nvarchar(50) | NOT NULL | |
| Title | nvarchar(200) | NOT NULL | |
| Body | nvarchar(1000) | NULL | |
| LinkUrl | nvarchar(500) | NULL | |
| IsRead | bit | NOT NULL, default 0 | |
| CreatedAt | datetime2 | NOT NULL | |
| ReadAt | datetime2 | NULL | |

Index: (UserId, IsRead, CreatedAt).

### SystemSettings [technical]
· Serves: FR-USR-02, FR-AI-05

| Column | Type | Constraints | Meaning |
| --- | --- | --- | --- |
| Key | nvarchar(100) | PK | e.g. `ai.enabled`, `ai.model`, `ai.round_token_budget` |
| Value | nvarchar(max) | NOT NULL | |
| Description | nvarchar(500) | NULL | |
| UpdatedByUserId | int | NULL, FK → Users | |
| UpdatedAt | datetime2 | NOT NULL | |

Secrets are never stored here. The data-processing notice is stored as `privacy.notice_version` and `privacy.notice_text` (Markdown).

### PrivacyNoticeAcknowledgements [technical]
Each user's acknowledgement of a version of the data-processing notice; evidence that users were informed before AI processing. · Serves: FR-USR-05, BR-38

| Column | Type | Constraints | Meaning |
| --- | --- | --- | --- |
| UserId | int | PK, FK → Users | |
| NoticeVersion | nvarchar(20) | PK | Version acknowledged |
| AcknowledgedAt | datetime2 | NOT NULL | |
| IpAddress | nvarchar(45) | NULL | |

---

## 13. Design decisions and rule checklist

### Key decisions

1. **Claim-based triangulation instead of numeric scoring.** TriAssess stops at Committee 1.1, which decides eligibility, not grades. Every check the committee performs becomes a claim verified by up to three independent sources; disagreement is surfaced, never silently averaged.
2. **One value encoding for all claims** (`decimal`, levels 0–2, yes/no 0–1) so a single comparison algorithm (TRI-2) handles every claim type.
3. **Framework as configuration.** Conditions, thresholds, tolerances and outcome ceilings live in `ClaimDefinitions`; a new syllabus or guide becomes a new framework version, not a code change.
4. **Structured sources feed derived observations.** Use cases, demo issues, OGA, attendance, contributions and analytics are captured in their own tables; claim observations are derived from them, so no number is typed twice.
5. **Blind-then-reveal** (`ReviewSessions.JudgmentLockedAt`, `ClaimObservations.InitialValue`) keeps the External pillar independent of the tools, and records how often tools change the council's mind.
6. **Versions pinned wherever inputs change:** registration form versions and baseline, framework version, sealed submission with commit SHA, AI model and prompt version, analytics tool versions, decision basis snapshot.
7. **Traceability chain stored, not inferred:** feature (baseline) → use case → demo workflow → demo result; Record of Changes → the feedback item that caused it.
8. **Status values equal state-machine states** for every status column (`triassess-use-cases.md` §6), and every transition is owned by a named FR.

### Rule checklist — each needs a unit test

32 rules. The same list, in Vietnamese and numbered, is `triassess-business-rules.md` §10; the two must stay identical.

| Rule | Tables |
| --- | --- |
| BR-02 Supervisor in no council role for their team | CouncilMembers, TeamSupervisors, ReviewSessions |
| Council members per role match `RoundCouncilRoles` | CouncilMembers, RoundCouncilRoles |
| BR-12 Reviewer policy on role Reviewer (KeepAtLeastOne, AllNew) | CouncilMembers, ReviewSessions |
| BR-04 Exactly `RequiredTeamSlots` slots, one transaction, before the deadline | TeamAvailabilities, AssessmentRounds |
| BR-05 Leader-only actions | TeamAvailabilities, Submissions, RegistrationFormVersions, UseCases, DemoWorkflows, ContributionDeclarations |
| BR-13 At most 2 supervisors | TeamSupervisors |
| BR-17 Version = max + 1 per tag, under the submission row lock | SubmissionArtifacts, Submissions |
| BR-18/19 Upload, finalize, unfinalize, sealing job (idempotent) | Submissions |
| BR-21 Only Published frameworks in rounds; Published is read-only | AssessmentRounds, AssessmentFrameworks |
| BR-22 No IndustryAI source on Individual claims | ClaimSources, ClaimDefinitions |
| BR-25 v1.0 immutable; no version after baseline; baseline before the term deadline | RegistrationFormVersions, Terms |
| BR-26 4–7 workflows, exception branch present, frozen after Review 2 | DemoWorkflows |
| TRI-2 agreement per value type and tolerance | ClaimObservations, ClaimResults |
| BR-28 Suggested outcome = worst ceiling; outcome not better | ClaimResults, MilestoneDecisions |
| BR-35 Team-scope ceilings limit every student; student-scope ceilings only that student; student outcome never better than the team's | ClaimDefinitions, DecisionStudentOutcomes |
| BR-36 Current OGA = weighted average of graded parts; weights sum to 100 | OgaComponents, OgaScores |
| BR-38 Every request except sign-in and the notice itself is refused until the current notice version is acknowledged | PrivacyNoticeAcknowledgements, SystemSettings |
| BR-39 Individual conditions recomputed on OGA or attendance change; reason codes stored | ClaimResults, DecisionStudentOutcomes |
| BR-40 Internal manual observations read-only after sealing | ClaimObservations, Submissions |
| BR-41 Only verified items change the External value when resolving | ClaimResults |
| BR-42 Demo build SHA compared with the sealed commit | ReviewSessions, Submissions |
| BR-29 Publish within `DecisionPublishHours` (alert when late) | MilestoneDecisions |
| BR-30 Follow-up at `RevisionDueAt` → EffectiveOutcome Redo (team and every student) if a mandatory item is not Verified | MilestoneDecisions, ActionItems, DecisionStudentOutcomes |
| BR-31 Industry evidence hidden from the council until `JudgmentLockedAt`; `InitialValue` captured | ReviewSessions, ClaimObservations |
| BR-32 1.1: no Conflict/Pending on required claims when sending for approval | ClaimResults, MilestoneDecisions |
| Approval = all council members; edit or rejection clears approvals | DecisionApprovals |
| Contribution shares sum to 100 | ContributionDeclarations |
| `AssessmentRounds.FrameworkId` points at a Published framework of the same `MilestoneType` | AssessmentRounds, AssessmentFrameworks |
| FR-ACD-08 Milestone status moves in order, never skipping; `Closed` only when every session is Completed or Cancelled and every decision is Published | AssessmentRounds, ReviewSessions, MilestoneDecisions |
| BR-31 (extended) AI claim results, AI findings and the analytics dashboard are withheld from a council member until that session's `JudgmentLockedAt` | AiClaimResults, AiFindings, MetricValues, ReviewSessions |
| BR-27 Review 1/2 decisions keep `SuggestedOutcome`, `Outcome` and `DecisionStudentOutcomes` empty; BR-28 is not applied there | MilestoneDecisions, DecisionStudentOutcomes, AssessmentRounds |
| FR-SCH-12/13 Cancel needs a reason and is refused once a decision is Approved or Published; a council member is replaced only while every session is still Scheduled; both reuse the BR-02/BR-12 validator | ReviewSessions, CouncilMembers, MilestoneDecisions |

---

## 14. Open issues affecting the schema

Nothing here changes a column. Closed in v3.1: OGA is per student with syllabus weights (OgaComponents); any council member drafts the decision; no required tags per milestone; document versions restart per milestone; criteria ceilings as seeded in §5.

Items 1–3 are carried from `triassess-functional-requirements.md` §8.3; items 4 and 5 were raised
here. None of them changes a column. Item 1 changes **seed values**, and item 5 **blocks
`FR-FWK-04` from publishing the Committee 1.1 framework**:

| # | Item | Effect on this document |
| --- | --- | --- |
| 1 | Ceiling of claims **A1 and A2**: the syllabus says `RetakeDefense2`, the Defense 1.1 guide says `Redo`; §5 currently seeds `Redo` | Seed values in §5 only — **settle before the framework is seeded** |
| 2 | Threshold-to-level mapping for TC2 and the other Industry metrics; tolerance of B1, B2 and C4 | `ClaimSources.PassThreshold` / `.FailThreshold` and `ClaimDefinitions.Tolerance` seed values |
| 3 | Replacing a council member **while a session is `InProgress`** — `FR-SCH-13` deliberately does not cover it | No column today; a decision to support it would need one |
| 4 | Review 1 and Review 2 frameworks — **closed** by `triassess-review-1-2.md` v1.0 (2026-10-02). What remains is the supervisor's approval of the 11 + 13 claims and the `R2-05` threshold | No column change. Seed values live in that document, referenced from §5; `FR-FWK-06` can seed all three frameworks |
| 5 | **The two Committee 1.1 rule sources have no key name.** The sealed-artifact tag checks behind `C1a` (tags `Report1`…`Report6`) and `C3` (tags `Slide`, `DemoScript`) are described in prose in `triassess-committee-1-1.md` §7 and §7.2, but no document names a `CheckKey` for them | No column change. `FR-FWK-04` has nothing to resolve for those two sources, so the 1.1 framework cannot be published until the keys are named — see the `CheckKey` note in §5 |

---

## 15. Change log

| Version | Date | Change |
| --- | --- | --- |
| v3.7 | 2026-10-04 | §5 and §14 corrected: the Review 1 and Review 2 seed frameworks are no longer missing — `triassess-review-1-2.md` v1.0 (2026-10-02) defines all 24 claims, and §5 now points there instead of declaring them unwritten. Both stale statements had been telling readers that the Review 1 milestone could not be configured, which blocked phase 1 on paper after the blocker was already gone. §5 also gains the paragraph explaining what `ClaimSources.CheckKey` resolves against, with the five rule keys the two Review frameworks need (`FR-FWK-02`, `FR-FWK-04`) — documentation only, no catalog table, no schema change. The `ClaimSources.CheckKey` column comment now cites a key that exists instead of `usecase.completion_ratio.demo`, which no document defines. §14 item 4 closed; what remains there is the supervisor's approval of the 11 + 13 claims and the `R2-05` threshold. New §14 item 5: the Committee 1.1 rule sources behind `C1a` and `C3` have never been given a `CheckKey`, so that framework cannot pass `FR-FWK-04` as it stands. No column, no seed value, no checklist row changed; ERD not regenerated. |
| v3.6 | 2026-10-02 | Citation fixes only; no schema change, no seed-value change, no checklist change. Syllabus ID corrected from 14065 to **14085** in the header and in the `OgaComponents` seed line, matching `Syllabus_SEP490_FPT.md`, `triassess-business-rules.md` §1 and `triassess-committee-1-1.md`. The `SWP490` examples in `AssessmentFrameworks.SourceDocument` and `ClaimStandardRefs.Standard` replaced with `SEP490 ID 14085`: SWP490 ID 4901 (decision 1341, 22/11/2021) is the 2021 syllabus that the Defense 1.1 guide cites as its own basis — see `triassess-committee-1-1.md` §12, which is the only place that code should still appear. Added a note that the OCR'd Report Weighting table mislabels Report 5 as "Report 6". ERD not regenerated: no column changed. |
| v3.5 | 2026-10-02 | Primary keys changed from sequential GUID (`uniqueidentifier`) to `int IDENTITY`: 56 tables change their primary key, and 155 key columns across 58 tables change type; the four seeded lookups (`Roles`, `DailySlotTemplates`, `ArtifactTypes`, `MetricDefinitions`), `SystemSettings` and `AuditLogs` keep their keys, and `AuditLogs.EntityId` stays `nvarchar(64)` because composite keys remain. §0 drops the "safe to expose in URLs" rationale, adds the **Id exposure** row and the consequences paragraph (import and seed by business key, no raw ids in the research dataset). No FR, BR or NFR text changes and the §13 checklist is untouched: no rule depends on the key type. `NFR-05` already required the two authorization layers. Physical ERD regenerated. **The integer key is a team decision; `triassess-functional-requirements.md` §7 is updated in the same change.** |
| v3.4 | 2026-10-01 | Added `ReviewSessions.CancellationReason` with its CHECK, required by `FR-SCH-12`. Named the FR that owns each transition of `AssessmentRounds.Status` and `ReviewSessions.Status`. Recorded the BR-31 visibility rule on `AiClaimResults`, `AiFindings` and `MetricValues`, and the BR-27 rule on `MilestoneDecisions`. Checklist in §13 goes from 27 to 32 rules and is now declared identical to `triassess-business-rules.md` §10. Source-of-requirements pointer moved from the retired `triassess-srs.md` to the six-file set. **The schema change and the four new checklist rows follow `triassess-functional-requirements.md` v2.1, which is still a team proposal awaiting the supervisor.** |
| v3.3 | — | Baseline of the 62-table dictionary. |

---
