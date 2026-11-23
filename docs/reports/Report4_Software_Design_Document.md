![image1.png](media/Report4_Software_Design_Document/image1.png)

**CAPSTONE PROJECT REPORT**

**Report 4 – Software Design Document**

> – Ho Chi Minh, November 2026 –

# I. Record of Changes

| Date | A* M, D | In charge | Change Description |
| --- | --- | --- | --- |
| 01/11/2026 | M, A, D | Trương Gia Kiệt | Revised after Review 1. Section 1: system architecture rewritten as Clean Architecture (Api, Application, Domain, Infrastructure) with twelve modules, platform modules (System Scheduler, Analytics Engine, AI Assessment Service) and the external systems actually used (Google OAuth, GitHub App, SonarQube, LLM provider, Email Service); LMS integration, GitLab, rubric scoring and the aggregated score removed. Package diagram and descriptions updated; technology, DevOps and deployment environments added. Section 2: database redesigned to 70 tables with logical and physical ERDs in five clusters, table descriptions with primary, foreign and business keys, design conventions, status columns and 45 application-enforced rules. Section 3: detailed design reorganised into 11 features with class and sequence diagrams, including the five-milestone chain, term cloning, criteria history, concurrent minutes, permission report, Council 1.2 scoring and transfer to Council 2; state machine and activity diagrams added. Diagrams left as placeholders to be redrawn. |

\*A - Added M - Modified D - Deleted

# II. Software Design Document

## 1. System Design

### 1.1 System Architecture

TriAssess is a web application built as a single-page frontend and a RESTful backend that follows Clean Architecture and Domain-Driven Design. The backend is one deployable application organised in four layers (Domain, Application, Infrastructure, Api) and twelve business modules; background jobs, the Analytics Engine and the AI Assessment Service are modules inside the platform, not separate systems. Every external tool is reached through an interface, so a tool can fail or be replaced without blocking sealing, sessions or decisions.

**System Architecture Diagram:**

Figure 1 – System Architecture (Component Diagram) • Client: React 18 + TypeScript single-page application with four areas (Administration, Program Manager, Lecturer with Supervisor and Council Member views, Student); SignalR client for the live session. • Backend (ASP.NET Core, .NET 8): Api layer (REST controllers per module, OpenAPI, authentication and authorization, data-processing notice gate, SignalR session hub) → Application layer (use cases per module, validators, assignment guard) → Domain layer (entities, rules, TRI-2, outcome ceiling, score aggregation) ← Infrastructure layer (EF Core persistence with audit interceptor, integration adapters, background jobs). • Platform modules inside the backend: System Scheduler (sealing, revision follow-up, synchronization jobs), Analytics Engine, AI Assessment Service. • Data: SQL Server database (70 tables) and file storage behind an interface. • External systems (secondary actors): Google OAuth, GitHub API (GitHub App), SonarQube and coverage reports, LLM Provider, Email Service (SMTP). • Show provided and required interfaces between components.

```mermaid
flowchart TB
    subgraph Client["Client — React 18 + TypeScript SPA"]
        AdminUI["Administration area"]
        PmUI["Program Manager area"]
        LecUI["Lecturer area<br/>(Supervisor / Council Member views)"]
        StuUI["Student area"]
        Hub["SignalR client<br/>(live council session)"]
    end

    subgraph Backend["Backend — ASP.NET Core, .NET 8"]
        Api["Api layer<br/>REST controllers per module · OpenAPI<br/>AuthN/AuthZ · data-processing notice gate · SignalR session hub"]
        App["Application layer<br/>use cases per module · validators · assignment guard"]
        Dom["Domain layer<br/>entities · rules · TRI-2 · outcome ceiling · score aggregation"]
        Inf["Infrastructure layer<br/>EF Core + audit interceptor · integration adapters · background jobs"]

        subgraph Platform["Platform modules"]
            Sched["System Scheduler<br/>sealing · revision follow-up · sync jobs"]
            Analytics["Analytics Engine<br/>deterministic, no AI"]
            AiSvc["AI Assessment Service"]
        end
    end

    subgraph Data["Data"]
        DB[("SQL Server — 70 tables")]
        Files[("File storage<br/>behind an interface")]
    end

    subgraph Ext["External systems (secondary actors)"]
        GOAuth["Google OAuth"]
        GitHub["GitHub API<br/>(GitHub App)"]
        Sonar["SonarQube<br/>+ coverage reports"]
        LLM["LLM Provider"]
        Mail["Email Service (SMTP)"]
    end

    Client -->|HTTPS / JSON| Api
    Hub <-->|WebSocket| Api
    Api --> App
    App --> Dom
    Inf --> App
    Inf --> Dom
    Platform --> Inf
    Inf --> DB
    Inf --> Files
    Inf --> GOAuth
    Inf --> GitHub
    Inf --> Sonar
    Inf --> LLM
    Inf --> Mail
```

*Figure 1 – System Architecture (Component Diagram)*

Below is a detailed explanation of the structural layers, sub-systems, external systems, and their interconnections:

**1. Client Layer** A responsive web application (React 18, TypeScript, Vite) usable from 360 px width. The screens are grouped by role area and every route is also protected by the backend.

- **Administration area:** users and roles, permission report, audit log, system settings and data-processing notice, document tags and slot templates.

- **Program Manager area:** terms and OGA components, assessment frameworks and criteria history, imports, teams, milestone chain, rooms, scheduling, progress, exports, carry-over to Council 2.

- **Lecturer area:** availability and own schedule; supervisor views (registration and baseline, declarations, Internal judgments and OGA, analytics); council views (sessions, evidence dossier and the council session workspace, which runs a whole 45-minute session on one page).

- **Student area:** registration versions, declarations, team slots, documents and finalize, repository, traceability, team analytics, published results, action items. Only the Student Leader writes.

**2. API Layer (TriAssess.Api)**

- **REST controllers** per module, documented with OpenAPI; a breaking change increments the API version (NFR-18).

- **Authentication:** Google OAuth (OIDC) sign-in issues a short-lived JWT access token and a rotating refresh token; fallback password sign-in is an extension.

- **Authorization:** every endpoint checks the account role and the assignment (team, milestone, council role); Industry endpoints also check that the judgments of that team’s session are locked (NFR-05, BR-31).

- **Data-processing notice gate:** every request except sign-in and the notice itself is refused until the current notice version is acknowledged (BR-38).

- **Session hub (SignalR):** broadcasts minute lines and presence between council members of the same session within 2 s (FR-OBS-11, NFR-03).

**3. Application Layer (TriAssess.Application)** Use cases of the twelve modules (Auth, Users, Academic, Registration, Framework, Scheduling, Evidence, Observations, Ai, Analytics, Triangulation, Reporting), written as commands and queries with input validators. It holds the shared services that must exist only once:

- **Assignment guard:** resolves supervisor, council member and leader assignments for every request.

- **Scheduling constraint validator:** one validator for BR-02, BR-12 and the hard constraints H1 to H9, shared by the solver, manual scheduling, rescheduling and member replacement.

- **Derived observation engine:** turns structured data, metric values, system rules and AI results into Industry or derived observations (FR-TRI-01).

**4. Domain Layer (TriAssess.Domain)** Entities and invariants that do not depend on any framework: the TRI-2 algorithm and the outcome-ceiling rule work on data already loaded (NFR-03), defense score aggregation, state transitions of every entity with a status, and the catalogue of check keys.

**5. Infrastructure Layer (TriAssess.Infrastructure)**

- **Persistence:** EF Core 8 on SQL Server; schema changes only through migrations; an interceptor writes every change of a business table to the audit log (NFR-13).

- **Integration adapters:** Google OAuth, GitHub App client, SonarQube and coverage readers, LLM provider behind an interface (NFR-20), SMTP email sender, file storage behind an interface (local disk in development, object storage in deployment). Every outbound call has a timeout and retries (NFR-10).

- **Reusable tool libraries:** repository activity (GitHub) and code quality (SonarQube, coverage) are separate libraries that do not reference the TriAssess domain.

- **Background jobs (System Scheduler):** sealing every 5 minutes at LockAt, evidence dossier generation, revision follow-up at the due date, repository synchronization every 6 hours, analytics snapshot at sealing, early warnings and notifications. Jobs are idempotent and catch up after a restart (NFR-09).

**6. Intelligence & Analytics Modules**

- **Analytics Engine:** deterministic, no AI. Reads commits, pull requests, GitHub usernames, the contribution table and SonarQube and coverage snapshots at the sealed commit; computes metrics from the published metric catalog; produces Industry observations, dashboards and early warnings.

- **AI Assessment Service:** runs only on request and only on sealed evidence; first extracts code structure deterministically, then asks the LLM to match documents against it; validates the JSON output; stores rationale, confidence and evidence locations; strips student emails and codes from prompts; logs tokens and cost.

**7. External Systems**

- **Google OAuth 2.0 / OpenID Connect:** sign-in with university Google accounts.

- **GitHub API through a GitHub App:** commits, pull requests, HEAD SHA and access checks; repositories outside GitHub are out of scope.

- **SonarQube and coverage reports:** code quality measures and Cobertura coverage at the sealed commit, produced by the team’s CI pipeline.

- **LLM Provider:** AI document-to-code checks; replaceable behind an interface.

- **Email Service (SMTP over TLS):** password reset links and notifications.

### 1.2 Package Diagram

Figure 2 – Package Diagram • Packages: frontend, TriAssess.Api, TriAssess.Application, TriAssess.Domain, TriAssess.Infrastructure, Tools.GitHubActivity, Tools.CodeQuality, Test projects. • Dependencies: frontend → TriAssess.Api (HTTP/JSON, SignalR); Api → Application, Infrastructure (composition root); Application → Domain; Infrastructure → Application, Domain, Tools.GitHubActivity, Tools.CodeQuality; Tools.* → no TriAssess package. • Inside Application and Domain, show the twelve module sub-packages: Auth, Users, Academic, Registration, Framework, Scheduling, Evidence, Observations, Ai, Analytics, Triangulation, Reporting.

```mermaid
flowchart LR
    FE["frontend"]
    Api["TriAssess.Api<br/>(composition root)"]
    App["TriAssess.Application"]
    Dom["TriAssess.Domain"]
    Inf["TriAssess.Infrastructure"]
    TGit["Tools.GitHubActivity"]
    TCode["Tools.CodeQuality"]
    Tests["Test projects"]

    FE -->|HTTP/JSON · SignalR| Api
    Api --> App
    Api --> Inf
    App --> Dom
    Inf --> App
    Inf --> Dom
    Inf --> TGit
    Inf --> TCode
    Tests -.-> Api
    Tests -.-> App
    Tests -.-> Dom
```

Tools.* depend on no TriAssess package. Application and Domain each contain the same twelve module sub-packages: Auth, Users, Academic, Registration, Framework, Scheduling, Evidence, Observations, Ai, Analytics, Triangulation, Reporting.

*Figure 2 – Package Diagram*

**Package Descriptions**

| **No** | **Package**              | **Description**                                                                                                                                                                                                                                                                                              |
|--------|--------------------------|--------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| 01     | frontend (React SPA)     | Single-page application in React 18 and TypeScript, built with Vite. Contains the role areas, the shared API client generated from the OpenAPI contract, route permissions and the SignalR client of the session workspace.                                                                                  |
| 02     | TriAssess.Api            | Entry point of the backend and composition root. REST controllers per module, authentication (JWT from Google sign-in), authorization filters (role, assignment, judgment lock), data-processing notice gate, error handling, OpenAPI, SignalR session hub, hosting of background jobs.                      |
| 03     | TriAssess.Application    | Use cases of the twelve modules as commands and queries, validators, DTOs, the assignment guard, the shared scheduling constraint validator, the derived observation engine, and the interfaces of every outbound dependency (repositories, file storage, LLM provider, GitHub, code quality, email, clock). |
| 04     | TriAssess.Domain         | Entities, value objects and invariants: milestone lifecycle, framework immutability, sealing rules, TRI-2 algorithm, outcome ceilings, defense score aggregation, check key catalogue. No dependency on any other package.                                                                                   |
| 05     | TriAssess.Infrastructure | EF Core DbContext, entity configurations, migrations and the audit interceptor; implementations of the Application interfaces (GitHub App client, SonarQube and coverage readers, LLM adapter, SMTP sender, file storage); background job implementations.                                                   |
| 06     | Tools.GitHubActivity     | Reusable library that reads repository activity (commits, pull requests, HEAD SHA) through the GitHub App; does not reference the TriAssess domain.                                                                                                                                                          |
| 07     | Tools.CodeQuality        | Reusable library that reads SonarQube measures and coverage reports at a commit; does not reference the TriAssess domain.                                                                                                                                                                                    |
| 08     | Test projects            | xUnit unit tests (Domain and Application, coverage ≥ 70%, one test per application-enforced rule), integration tests against a containerized SQL Server, architecture tests for layer boundaries, Playwright end-to-end tests and k6 load scripts.                                                           |

**Module Sub-packages**

| **No** | **Module** | **Folder**    | **Responsibility**                                                                                                                                        |
|--------|------------|---------------|-----------------------------------------------------------------------------------------------------------------------------------------------------------|
| 01     | AUTH       | Auth          | Google sign-in, tokens, fallback password, sign-out.                                                                                                      |
| 02     | USR        | Users         | Users and account roles, audit log search, GitHub username, data-processing notice, permission report.                                                    |
| 03     | ACD        | Academic      | Terms, imports, teams, milestone chain and lifecycle, OGA components, term cloning.                                                                       |
| 04     | REG        | Registration  | Registration versions and baseline, use case register, demo workflows, traceability.                                                                      |
| 05     | FWK        | Framework     | Frameworks, claims, sources, standard references, score components, criteria history, seeding.                                                            |
| 06     | SCH        | Scheduling    | Slots, availability, solver, councils, rooms, publication, rescheduling, member replacement.                                                              |
| 07     | EVD        | Evidence      | Tagged documents, finalize, sealing, repository registration.                                                                                             |
| 08     | OBS        | Observations  | Internal and External observations, demo, defects, attendance, OGA, session lifecycle, concurrent minutes, evidence dossier, eligibility.                 |
| 09     | AI         | Ai            | AI runs, checks, claim results, findings, AI switch per term.                                                                                             |
| 10     | ANL        | Analytics     | Synchronization, snapshots, metrics, dashboards, early warnings.                                                                                          |
| 11     | TRI        | Triangulation | Derived observations, TRI-2, matrix, conflicts, suggested outcome, decisions, approvals, action items, follow-up, defense scoring, transfer to Council 2. |
| 12     | RPT        | Reporting     | Progress dashboard, exports, published results, notifications.                                                                                            |

### 1.3 Technology and Third-party Services

| **Category**    | **Technology / Service**                                                   | **Use in TriAssess**                                               |
|-----------------|----------------------------------------------------------------------------|--------------------------------------------------------------------|
| Backend         | .NET 8, ASP.NET Core Web API, C#                                           | REST API, authentication, background jobs, SignalR hub             |
| Persistence     | SQL Server, Entity Framework Core 8                                        | Relational database; migrations only; audit interceptor            |
| Real-time       | ASP.NET Core SignalR                                                       | Concurrent minutes and presence in a session                       |
| Frontend        | React 18, TypeScript (strict), Vite                                        | Single-page application                                            |
| Identity        | Google OAuth 2.0 / OpenID Connect; JWT                                     | Sign-in with university Google accounts; access and refresh tokens |
| Repository data | GitHub App (REST and GraphQL APIs)                                         | Commits, pull requests, HEAD SHA, access checks                    |
| Code quality    | SonarQube (self-hosted or SonarCloud); Cobertura coverage reports          | Quality measures and coverage at the sealed commit                 |
| AI              | LLM provider behind an application interface                               | Document-to-code consistency checks with structured JSON output    |
| Email           | SMTP service over TLS                                                      | Password reset and notifications                                   |
| File storage    | Local disk (development); object storage (deployment), behind an interface | Uploaded documents and generated reports                           |
| Testing         | xUnit, containerized SQL Server, Playwright, k6                            | Unit, integration, end-to-end and load tests                       |
| Quality gate    | Roslyn analyzers with .editorconfig, ESLint, SonarQube                     | Static analysis; build fails on warnings                           |
| Documentation   | OpenAPI and Swagger; Markdown; draw.io and Mermaid                         | API contract; documents; diagrams                                  |

**DevOps**

| **Practice**           | **Description**                                                                                                                                                                                                                |
|------------------------|--------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| Source control         | One GitHub monorepo (backend, frontend, documents); protected main branch; short-lived feature branches named after the module and requirement; pull requests with one mandatory review.                                       |
| Continuous integration | GitHub Actions: build, analyzers, unit tests, coverage gate ≥ 70% on Domain and Application, architecture tests, code quality gate, secret scan on every push; path filters so documentation changes do not run backend tests. |
| Continuous delivery    | Backend and frontend deploy independently; each iteration release is a tag with release notes and the deployed commit.                                                                                                         |
| Containers             | Docker and Docker Compose: the development environment runs with one command (NFR-19).                                                                                                                                         |
| Operations             | Daily database backup, rehearsed restore, administration guide and health endpoint (NFR-28); secrets only in environment variables or pipeline secrets (NFR-08).                                                               |

### 1.4 Deployment Environments

| **Environment**             | **Composition**                                                                                         | **Purpose**                                                                        |
|-----------------------------|---------------------------------------------------------------------------------------------------------|------------------------------------------------------------------------------------|
| Local                       | Docker Compose: API, SQL Server, frontend dev server; local disk storage                                | Development and debugging                                                          |
| Staging                     | Deployed API with SQL Server and Docker; test data and sample repositories                              | Integration, end-to-end (Playwright), load (k6), usability and AI robustness tests |
| Production (demo and pilot) | Backend and SQL Server hosted on MonsterASP; frontend hosted on Vercel; object storage; HTTPS with HSTS | Deployed demo environment and pilot on a binding milestone                         |

Figure 3 – Deployment Diagram • Nodes: user browser; frontend host (Vercel); backend host (MonsterASP) running the ASP.NET Core application with background jobs and SignalR hub; SQL Server; object storage. • External nodes: Google OAuth, GitHub API, SonarQube, LLM Provider, Email Service. • Label communication paths with protocols (HTTPS, WebSocket for SignalR, SMTP over TLS).

```mermaid
flowchart TB
    Browser["User browser"]

    subgraph FeHost["Frontend host — Vercel"]
        SPA["React SPA (static assets)"]
    end

    subgraph BeHost["Backend host — MonsterASP"]
        AspNet["ASP.NET Core application"]
        Jobs["Background jobs"]
        SignalR["SignalR hub"]
    end

    DB[("SQL Server")]
    Blob[("Object storage")]

    GOAuth["Google OAuth"]
    GitHub["GitHub API"]
    Sonar["SonarQube"]
    LLM["LLM Provider"]
    Mail["Email Service"]

    Browser -->|HTTPS| SPA
    Browser -->|HTTPS| AspNet
    Browser <-->|WebSocket| SignalR
    AspNet -->|TDS| DB
    Jobs -->|TDS| DB
    AspNet --> Blob
    AspNet -->|HTTPS| GOAuth
    Jobs -->|HTTPS| GitHub
    Jobs -->|HTTPS| Sonar
    AspNet -->|HTTPS| LLM
    AspNet -->|SMTP over TLS| Mail
```

*Figure 3 – Deployment Diagram*

## 2. Database Design

The database runs on SQL Server through Entity Framework Core 8 and contains 70 tables in 11 groups. The conceptual ERD is in Report 3; this section gives the logical and physical levels and the description of every table. Each conceptual entity maps to one or more tables; technical tables (tokens, logs, jobs, settings) appear only at the physical level.

**Design Conventions**

| **Convention**             | **Decision**                                                                                                                                                                                        |
|----------------------------|-----------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| Table names                | PascalCase, plural (Teams, ClaimResults).                                                                                                                                                           |
| Primary keys               | Id int IDENTITY; lookup tables use natural or small keys; AuditLogs uses bigint; join tables use composite keys.                                                                                    |
| Business keys              | Every business table declares a business key enforced by a UNIQUE index; imports and seeders match rows by business key, never by Id.                                                               |
| Foreign keys               | \<Entity\>Id; profile references use domain names (StudentId, LecturerId), both pointing to the UserId of the profile table.                                                                        |
| Enumerations               | nvarchar(30) with a CHECK constraint, mapped by EF Core value conversion.                                                                                                                           |
| Time                       | datetime2 in UTC, column names ending in At; date only for term dates.                                                                                                                              |
| Claim values               | decimal(18,4) for every observed value: Level Pass = 2, NeedsRevision = 1, Fail = 0; YesNo 1 or 0; Number as is.                                                                                    |
| JSON                       | nvarchar(max) with CHECK (ISJSON = 1), only for semi-structured data never queried by column.                                                                                                       |
| Concurrency                | RowVersion (rowversion) on tables edited with If-Match; the later writer receives a conflict instead of overwriting.                                                                                |
| Deletion and immutability  | No hard delete of assessment data (Status, IsActive or DeletedAt instead); a Published framework, a baseline registration version, a Sealed submission and an Approved decision are never modified. |
| Change history             | Every change of a business table is written to AuditLogs by the EF Core interceptor; there are no \*\_History tables.                                                                               |
| Application-enforced rules | Rules spanning several tables are enforced in the application and each has a unit test (Section 2.4).                                                                                               |

### 2.1 Logical ERD

The logical ERD shows entities with their identifiers and relationships with multiplicities, without physical data types. It is drawn in the same five clusters as the conceptual ERD.

Figure 4 – Logical ERD, Identity & Academic Setup • Entities: Users, Roles, UserRoles, Students, Lecturers, Terms, Teams, TeamMembers, TeamSupervisors, AssessmentRounds (self-reference SourceRoundId), RoundCouncilRoles, RoundRequiredArtifactTypes, ArtifactTypes, OgaComponents. • Show identifiers (business keys) and relationship multiplicities; no data types.

```mermaid
erDiagram
    Users ||--o{ UserRoles : "User"
    Roles ||--o{ UserRoles : "Role"
    Users ||--|| Students : "User"
    Users ||--|| Lecturers : "User"
    Terms ||--o{ Teams : "Term"
    ImportBatches ||--o{ Teams : "ImportBatch"
    Teams ||--o{ TeamMembers : "Team"
    Students ||--o{ TeamMembers : "Student"
    Teams ||--o{ TeamSupervisors : "Team"
    Lecturers ||--o{ TeamSupervisors : "Lecturer"
    Terms ||--o{ AssessmentRounds : "Term"
    AssessmentFrameworks ||--o{ AssessmentRounds : "Framework"
    AssessmentRounds ||--o{ AssessmentRounds : "SourceRound"
    AssessmentRounds ||--o{ RoundCouncilRoles : "Round"
    AssessmentRounds ||--o{ RoundRequiredArtifactTypes : "Round"
    ArtifactTypes ||--o{ RoundRequiredArtifactTypes : "ArtifactTypeCode"
    Terms ||--o{ OgaComponents : "Term"
```

*Figure 4 – Logical ERD, Identity & Academic Setup*

Figure 5 – Logical ERD, Scope & Assessment Framework • Entities: RegistrationFormVersions, RegistrationFormChanges (→ ActionItems), RegisteredFeatures, UseCases, DemoWorkflows, DemoWorkflowUseCases, AssessmentFrameworks (self-reference SupersedesFrameworkId; used by AssessmentRounds), ClaimDefinitions, ClaimSources, ClaimStandardRefs, ScoreComponents. • Show identifiers (business keys) and relationship multiplicities; no data types.

```mermaid
erDiagram
    Teams ||--o{ RegistrationFormVersions : "Team"
    Lecturers ||--o{ RegistrationFormVersions : "ApprovedByLecturer"
    RegistrationFormVersions ||--o{ RegistrationFormChanges : "FormVersion"
    ActionItems ||--o{ RegistrationFormChanges : "ReasonActionItem"
    RegistrationFormVersions ||--o{ RegisteredFeatures : "FormVersion"
    Teams ||--o{ UseCases : "Team"
    RegisteredFeatures ||--o{ UseCases : "Feature"
    AiAssessmentRuns ||--o{ UseCases : "AiRun"
    Teams ||--o{ DemoWorkflows : "Team"
    Students ||--o{ DemoWorkflows : "PresenterStudent"
    DemoWorkflows ||--o{ DemoWorkflowUseCases : "Workflow"
    UseCases ||--o{ DemoWorkflowUseCases : "UseCase"
    AssessmentFrameworks ||--o{ AssessmentFrameworks : "SupersedesFramework"
    Users ||--o{ AssessmentFrameworks : "PublishedByUser"
    Users ||--o{ AssessmentFrameworks : "CreatedByUser"
    AssessmentFrameworks ||--o{ ClaimDefinitions : "Framework"
    ClaimDefinitions ||--o{ ClaimSources : "ClaimDefinition"
    ClaimDefinitions ||--o{ ClaimStandardRefs : "ClaimDefinition"
    AssessmentFrameworks ||--o{ ScoreComponents : "Framework"
```

*Figure 5 – Logical ERD, Scope & Assessment Framework*

Figure 6 – Logical ERD, Scheduling & Evidence • Entities: TimeSlots, LecturerAvailabilities, TeamAvailabilities, Councils, CouncilMembers, CouncilSlots, Rooms, ReviewSessions, Submissions, SubmissionArtifacts, ArtifactTypes, TeamRepositories. • Show identifiers (business keys) and relationship multiplicities; no data types.

```mermaid
erDiagram
    AssessmentRounds ||--o{ TimeSlots : "Round"
    Lecturers ||--o{ LecturerAvailabilities : "Lecturer"
    TimeSlots ||--o{ LecturerAvailabilities : "TimeSlot"
    Teams ||--o{ TeamAvailabilities : "Team"
    TimeSlots ||--o{ TeamAvailabilities : "TimeSlot"
    Students ||--o{ TeamAvailabilities : "RegisteredByStudent"
    AssessmentRounds ||--o{ Councils : "Round"
    ScheduleRuns ||--o{ Councils : "ScheduleRun"
    Councils ||--o{ CouncilMembers : "Council"
    Lecturers ||--o{ CouncilMembers : "Lecturer"
    Councils ||--o{ CouncilSlots : "Council"
    TimeSlots ||--o{ CouncilSlots : "TimeSlot"
    Rooms ||--o{ CouncilSlots : "Room"
    AssessmentRounds ||--o{ ReviewSessions : "Round"
    CouncilSlots ||--o{ ReviewSessions : "CouncilSlot"
    Teams ||--o{ ReviewSessions : "Team"
    Teams ||--o{ Submissions : "Team"
    AssessmentRounds ||--o{ Submissions : "Round"
    Students ||--o{ Submissions : "FinalizedByStudent"
    Submissions ||--o{ SubmissionArtifacts : "Submission"
    ArtifactTypes ||--o{ SubmissionArtifacts : "ArtifactTypeCode"
    Students ||--o{ SubmissionArtifacts : "UploadedByStudent"
    Teams ||--o{ TeamRepositories : "Team"
    Students ||--o{ TeamRepositories : "RegisteredByStudent"
```

*Figure 6 – Logical ERD, Scheduling & Evidence*

Figure 7 – Logical ERD, Observations, AI & Analytics • Entities: ClaimObservations (→ AiAssessmentRuns, AnalyticsSnapshots), ContributionDeclarations, DemoIssues, OgaScores, AttendanceRecords, SessionMinuteEntries, DefenseScores, AiAssessmentRuns, AiClaimResults, AiFindings, RepoCommits, RepoPullRequests, AnalyticsSnapshots, MetricValues, MetricDefinitions. • Show identifiers (business keys) and relationship multiplicities; no data types.

```mermaid
erDiagram
    Teams ||--o{ ClaimObservations : "Team"
    AssessmentRounds ||--o{ ClaimObservations : "Round"
    ClaimDefinitions ||--o{ ClaimObservations : "ClaimDefinition"
    Students ||--o{ ClaimObservations : "Student"
    Users ||--o{ ClaimObservations : "RecordedByUser"
    Lecturers ||--o{ ClaimObservations : "ConfirmedByLecturer"
    AiAssessmentRuns ||--o{ ClaimObservations : "AiRun"
    AnalyticsSnapshots ||--o{ ClaimObservations : "Snapshot"
    Teams ||--o{ ContributionDeclarations : "Team"
    AssessmentRounds ||--o{ ContributionDeclarations : "Round"
    Students ||--o{ ContributionDeclarations : "Student"
    ReviewSessions ||--o{ DemoIssues : "ReviewSession"
    DemoWorkflows ||--o{ DemoIssues : "Workflow"
    Lecturers ||--o{ DemoIssues : "RecordedByLecturer"
    Teams ||--o{ OgaScores : "Team"
    Students ||--o{ OgaScores : "Student"
    Lecturers ||--o{ OgaScores : "EnteredByLecturer"
    ReviewSessions ||--o{ AttendanceRecords : "ReviewSession"
    Students ||--o{ AttendanceRecords : "Student"
    Lecturers ||--o{ AttendanceRecords : "RecordedByLecturer"
    ReviewSessions ||--o{ SessionMinuteEntries : "ReviewSession"
    Users ||--o{ SessionMinuteEntries : "DeletedByUser"
    ReviewSessions ||--o{ DefenseScores : "ReviewSession"
    Users ||--o{ DefenseScores : "ScoredByUser"
    Students ||--o{ DefenseScores : "Student"
    ScoreComponents ||--o{ DefenseScores : "ScoreComponent"
    Submissions ||--o{ AiAssessmentRuns : "Submission"
    Users ||--o{ AiAssessmentRuns : "TriggeredByUser"
    AiAssessmentRuns ||--o{ AiClaimResults : "Run"
    ClaimDefinitions ||--o{ AiClaimResults : "ClaimDefinition"
    AiAssessmentRuns ||--o{ AiFindings : "Run"
    ClaimDefinitions ||--o{ AiFindings : "ClaimDefinition"
    Users ||--o{ AiFindings : "ReviewedByUser"
    TeamRepositories ||--o{ RepoCommits : "Repository"
    TeamRepositories ||--o{ RepoPullRequests : "Repository"
    TeamRepositories ||--o{ AnalyticsSnapshots : "Repository"
    Submissions ||--o{ AnalyticsSnapshots : "Submission"
    AnalyticsSnapshots ||--o{ MetricValues : "Snapshot"
    MetricDefinitions ||--o{ MetricValues : "MetricKey"
    Students ||--o{ MetricValues : "Student"
```

*Figure 7 – Logical ERD, Observations, AI & Analytics*

Figure 8 – Logical ERD, Triangulation & Decision • Entities: ClaimResults, MilestoneDecisions (→ AssessmentFrameworks used), DecisionApprovals, DecisionStudentOutcomes, ActionItems (→ SubmissionArtifacts), DefenseScoreAggregates, MilestoneCarryOvers (source decision, target milestone). • Show identifiers (business keys) and relationship multiplicities; no data types.

```mermaid
erDiagram
    Teams ||--o{ ClaimResults : "Team"
    AssessmentRounds ||--o{ ClaimResults : "Round"
    ClaimDefinitions ||--o{ ClaimResults : "ClaimDefinition"
    Students ||--o{ ClaimResults : "Student"
    Lecturers ||--o{ ClaimResults : "ResolvedByLecturer"
    Teams ||--o{ MilestoneDecisions : "Team"
    AssessmentRounds ||--o{ MilestoneDecisions : "Round"
    AssessmentFrameworks ||--o{ MilestoneDecisions : "Framework"
    Lecturers ||--o{ MilestoneDecisions : "PublishedByLecturer"
    MilestoneDecisions ||--o{ DecisionApprovals : "Decision"
    Lecturers ||--o{ DecisionApprovals : "Lecturer"
    MilestoneDecisions ||--o{ DecisionStudentOutcomes : "Decision"
    Students ||--o{ DecisionStudentOutcomes : "Student"
    MilestoneDecisions ||--o{ ActionItems : "Decision"
    ClaimDefinitions ||--o{ ActionItems : "ClaimDefinition"
    SubmissionArtifacts ||--o{ ActionItems : "ResponseArtifact"
    Lecturers ||--o{ ActionItems : "VerifiedByLecturer"
    MilestoneDecisions ||--o{ DefenseScoreAggregates : "Decision"
    Students ||--o{ DefenseScoreAggregates : "Student"
    ScoreComponents ||--o{ DefenseScoreAggregates : "ScoreComponent"
    AssessmentRounds ||--o{ MilestoneCarryOvers : "TargetRound"
    Teams ||--o{ MilestoneCarryOvers : "Team"
    Students ||--o{ MilestoneCarryOvers : "Student"
    MilestoneDecisions ||--o{ MilestoneCarryOvers : "ResolvedByDecision"
    Users ||--o{ MilestoneCarryOvers : "CreatedByUser"
```

*Figure 8 – Logical ERD, Triangulation & Decision*

### 2.2 Physical ERD

The physical ERD shows every table with its columns, data types, primary keys, foreign keys and unique indexes, including the technical tables. Technical tables: RefreshTokens, PasswordResetTokens, ImportBatches, TermClones, DailySlotTemplates, ScheduleRuns, GeneratedReports, AuditLogs, Notifications, SystemSettings, PrivacyNoticeAcknowledgements, PrivacyNoticeVersions.

[Diagram placeholder – to be drawn] Figure 9 – Physical ERD, Identity & Academic Setup • Tables: Users, Roles, UserRoles, Students, Lecturers, Terms, Teams, TeamMembers, TeamSupervisors, AssessmentRounds (self-reference SourceRoundId), RoundCouncilRoles, RoundRequiredArtifactTypes, ArtifactTypes, OgaComponents. Technical: RefreshTokens (self-reference ReplacedByTokenId), PasswordResetTokens, PrivacyNoticeVersions, PrivacyNoticeAcknowledgements, ImportBatches, TermClones. • Show all columns with SQL Server data types, PK, FK and UNIQUE indexes.

*Figure 9 – Physical ERD, Identity & Academic Setup*

[Diagram placeholder – to be drawn] Figure 10 – Physical ERD, Scope & Assessment Framework • Tables: RegistrationFormVersions, RegistrationFormChanges (→ ActionItems), RegisteredFeatures, UseCases, DemoWorkflows, DemoWorkflowUseCases, AssessmentFrameworks (self-reference SupersedesFrameworkId; used by AssessmentRounds), ClaimDefinitions, ClaimSources, ClaimStandardRefs, ScoreComponents. • Show all columns with SQL Server data types, PK, FK and UNIQUE indexes.

*Figure 10 – Physical ERD, Scope & Assessment Framework*

[Diagram placeholder – to be drawn] Figure 11 – Physical ERD, Scheduling & Evidence • Tables: TimeSlots, LecturerAvailabilities, TeamAvailabilities, Councils, CouncilMembers, CouncilSlots, Rooms, ReviewSessions, Submissions, SubmissionArtifacts, ArtifactTypes, TeamRepositories. Technical: DailySlotTemplates, ScheduleRuns. • Show all columns with SQL Server data types, PK, FK and UNIQUE indexes.

*Figure 11 – Physical ERD, Scheduling & Evidence*

[Diagram placeholder – to be drawn] Figure 12 – Physical ERD, Observations, AI & Analytics • Tables: ClaimObservations (→ AiAssessmentRuns, AnalyticsSnapshots), ContributionDeclarations, DemoIssues, OgaScores, AttendanceRecords, SessionMinuteEntries, DefenseScores, AiAssessmentRuns, AiClaimResults, AiFindings, RepoCommits, RepoPullRequests, AnalyticsSnapshots, MetricValues, MetricDefinitions. • Show all columns with SQL Server data types, PK, FK and UNIQUE indexes.

*Figure 12 – Physical ERD, Observations, AI & Analytics*

[Diagram placeholder – to be drawn] Figure 13 – Physical ERD, Triangulation & Decision • Tables: ClaimResults, MilestoneDecisions (→ AssessmentFrameworks used), DecisionApprovals, DecisionStudentOutcomes, ActionItems (→ SubmissionArtifacts), DefenseScoreAggregates, MilestoneCarryOvers (source decision, target milestone). Technical: GeneratedReports, AuditLogs (no foreign key on UserId by design), Notifications, SystemSettings. • Show all columns with SQL Server data types, PK, FK and UNIQUE indexes.

*Figure 13 – Physical ERD, Triangulation & Decision*

### 2.3 Table Descriptions

| No | Table | Description |
| --- | --- | --- |
| 01 | Users | Login account; holds no business data. Google sign-in (Google subject identifier stored at first sign-in), optional fallback password hash, failed-login counter and lockout end time (concurrency tokens), active flag, last login. - Primary keys: Id - Foreign keys: None - Business key (unique): Email |
| 02 | Roles | The four account roles, seeded: Admin, ProgramManager, Lecturer, Student. - Primary keys: Id - Foreign keys: None - Business key (unique): Name |
| 03 | UserRoles | Account roles held by a user (many-to-many). - Primary keys: UserId, RoleId - Foreign keys: UserId → Users; RoleId → Roles - Business key (unique): UserId, RoleId |
| 04 | RefreshTokens [technical] | Rotating refresh tokens stored as SHA-256 hashes; 7-day expiry; reuse of a replaced token revokes the chain. - Primary keys: Id - Foreign keys: UserId → Users; ReplacedByTokenId → RefreshTokens |
| 05 | PasswordResetTokens [technical] | Single-use password reset tokens (hash), valid 30 minutes. - Primary keys: Id - Foreign keys: UserId → Users |
| 06 | Students | Student profile, one-to-one with Users: student code, major, cohort, GitHub username (unique, stored in lower case). - Primary keys: UserId - Foreign keys: UserId → Users - Business key (unique): StudentCode |
| 07 | Lecturers | Lecturer profile, one-to-one with Users: lecturer code, department. Supervisor and council roles are assignments, not profiles. - Primary keys: UserId - Foreign keys: UserId → Users - Business key (unique): LecturerCode |
| 08 | Terms | A capstone term: code, name, dates, baseline deadline (set by the Program Manager), per-term AI switch, status (Upcoming, Active, Closed). - Primary keys: Id - Foreign keys: None - Business key (unique): Code |
| 09 | ImportBatches [technical] | One Excel import (TeamList or LecturerList) with file, row counts and per-row errors. - Primary keys: Id - Foreign keys: TermId → Terms; ImportedByUserId → Users |
| 10 | Teams | A registered project and its team in a term: English and Vietnamese names, description, status (Active, Suspended, Completed); suspended teams are not scheduled. - Primary keys: Id - Foreign keys: TermId → Terms; ImportBatchId → ImportBatches - Business key (unique): TermId, ProjectCode |
| 11 | TeamMembers | Team membership with the leader flag; exactly one leader per team. - Primary keys: TeamId, StudentId - Foreign keys: TeamId → Teams; StudentId → Students - Business key (unique): TeamId, StudentId |
| 12 | TeamSupervisors | Supervisor assignments (Internal pillar); at most two per team, one primary. - Primary keys: TeamId, LecturerId - Foreign keys: TeamId → Teams; LecturerId → Lecturers - Business key (unique): TeamId, LecturerId |
| 13 | AssessmentRounds | A milestone of a term: milestone type (ScopeReview, DesignReview, EligibilityCommittee, DefenseCommittee, SecondDefense), outcome mode (None, ClaimCeiling, ScoreMatrix), order, framework, source milestone for a second defense, slot registration deadline, finalize cut-off, required team slots, teams per council slot, maximum sessions per lecturer, reviewer policy, publication hours, status. - Primary keys: Id - Foreign keys: TermId → Terms; FrameworkId → AssessmentFrameworks (empty only for SecondDefense); SourceRoundId → AssessmentRounds - Business key (unique): TermId, Sequence |
| 14 | RoundCouncilRoles | Council composition of a milestone: role (Chair, Reviewer, Secretary) and member count. - Primary keys: RoundId, CouncilRole - Foreign keys: RoundId → AssessmentRounds - Business key (unique): RoundId, CouncilRole |
| 15 | RoundRequiredArtifactTypes | Required document tags of a milestone; a missing tag at LockAt seals the set as incomplete. - Primary keys: RoundId, ArtifactTypeCode - Foreign keys: RoundId → AssessmentRounds; ArtifactTypeCode → ArtifactTypes - Business key (unique): RoundId, ArtifactTypeCode |
| 16 | TermClones [technical] | One cloning of a milestone chain: source term, target term, framework strategy (KeepVersion, LatestPublished), milestones created, user and time. - Primary keys: Id - Foreign keys: SourceTermId → Terms; TargetTermId → Terms; ClonedByUserId → Users - Business key (unique): TargetTermId |
| 17 | RegistrationFormVersions | Versions of the registration form of a team: label, order, status (Draft, Submitted, Approved, Baseline), file with SHA-256, submission, approval, return comment, baseline time; one baseline per team. - Primary keys: Id - Foreign keys: TeamId → Teams; ApprovedByLecturerId → Lecturers - Business key (unique): TeamId, VersionLabel |
| 18 | RegistrationFormChanges | Record of Changes lines of a version (Added, Modified, Deleted), each with the action item that caused it or another reference. - Primary keys: Id - Foreign keys: FormVersionId → RegistrationFormVersions; ReasonActionItemId → ActionItems - Business key (unique): FormVersionId, Sequence |
| 19 | RegisteredFeatures | Features of a registration version: code, title, actor, priority (Must, Should, Nice), out-of-scope flag; the baseline features are the official scope. - Primary keys: Id - Foreign keys: FormVersionId → RegistrationFormVersions - Business key (unique): FormVersionId, Code |
| 20 | UseCases | The team’s use case register with transaction count and the three sources of completion: team status (Internal), demo result and verified transactions (External), AI code evidence (Industry); supervisor confirmation. - Primary keys: Id - Foreign keys: TeamId → Teams; FeatureId → RegisteredFeatures; AiRunId → AiAssessmentRuns - Business key (unique): TeamId, Code |
| 21 | DemoWorkflows | Demo workflows of a team: actors, preconditions, expected result, exception branch flag, duration, presenter, freeze time, demo result and note. - Primary keys: Id - Foreign keys: TeamId → Teams; PresenterStudentId → Students - Business key (unique): TeamId, Code |
| 22 | DemoWorkflowUseCases | Use cases covered by a demo workflow. - Primary keys: WorkflowId, UseCaseId - Foreign keys: WorkflowId → DemoWorkflows; UseCaseId → UseCases - Business key (unique): WorkflowId, UseCaseId |
| 23 | AssessmentFrameworks | Immutable version of the criteria for one milestone type (no framework for SecondDefense): code, version, source document, superseded version, pass score threshold (defense only), status (Draft, Published, Archived), publisher and time. - Primary keys: Id - Foreign keys: SupersedesFrameworkId → AssessmentFrameworks; PublishedByUserId → Users; CreatedByUserId → Users - Business key (unique): Code, Version |
| 24 | ClaimDefinitions | One claim: category, title, guidance, value type (Level, YesNo, Number), scope, comparator, threshold, tolerance, critical flag, consequence scope, ceilings on not met, needs revision and fail. - Primary keys: Id - Foreign keys: FrameworkId → AssessmentFrameworks - Business key (unique): FrameworkId, Code |
| 25 | ClaimSources | A pillar allowed to verify a claim: required flag, origin (Manual, Derived), check key (rule, metric or AI check), level conversion thresholds, input hint. - Primary keys: ClaimDefinitionId, Source - Foreign keys: ClaimDefinitionId → ClaimDefinitions - Business key (unique): ClaimDefinitionId, Source |
| 26 | ClaimStandardRefs | Standard or official document anchoring a claim; together these rows form the standards reference register. - Primary keys: Id - Foreign keys: ClaimDefinitionId → ClaimDefinitions - Business key (unique): ClaimDefinitionId, Standard, Reference |
| 27 | ScoreComponents | Component of the defense scoring matrix: name, description, maximum score, weight (total 100), scope (Team, Individual), floor, display order. - Primary keys: Id - Foreign keys: FrameworkId → AssessmentFrameworks - Business key (unique): FrameworkId, Code |
| 28 | DailySlotTemplates [technical] | The five daily slot times used to generate slots. - Primary keys: SlotNumber - Foreign keys: None - Business key (unique): SlotNumber |
| 29 | TimeSlots | A concrete slot of a milestone with its position in the day. - Primary keys: Id - Foreign keys: RoundId → AssessmentRounds - Business key (unique): RoundId, StartAt |
| 30 | Rooms | Rooms for review sessions; deactivated, never deleted. - Primary keys: Id - Foreign keys: None - Business key (unique): Code |
| 31 | LecturerAvailabilities | Free slots registered by a lecturer. - Primary keys: LecturerId, TimeSlotId - Foreign keys: LecturerId → Lecturers; TimeSlotId → TimeSlots - Business key (unique): LecturerId, TimeSlotId |
| 32 | TeamAvailabilities | Free slots registered for a team by the leader (exactly the required number, in one transaction). - Primary keys: TeamId, TimeSlotId - Foreign keys: TeamId → Teams; TimeSlotId → TimeSlots; RegisteredByStudentId → Students - Business key (unique): TeamId, TimeSlotId |
| 33 | ScheduleRuns [technical] | Each run of the scheduler (TeamScheduling or RoomAssignment): algorithm, parameters, status (Running, Succeeded, Infeasible, Failed), objective value, unscheduled teams, room changes, log, applied flag. - Primary keys: Id - Foreign keys: RoundId → AssessmentRounds; TriggeredByUserId → Users |
| 34 | Councils | A council of a milestone, formed manually or by a schedule run. - Primary keys: Id - Foreign keys: RoundId → AssessmentRounds; ScheduleRunId → ScheduleRuns - Business key (unique): RoundId, Code |
| 35 | CouncilMembers | A lecturer in a council with a role (Chair, Reviewer, Secretary); source of the External pillar. - Primary keys: CouncilId, LecturerId - Foreign keys: CouncilId → Councils; LecturerId → Lecturers - Business key (unique): CouncilId, LecturerId |
| 36 | CouncilSlots | A council working in a slot, in a room assigned in phase 2 or manually, with an optional meeting URL. - Primary keys: Id - Foreign keys: CouncilId → Councils; TimeSlotId → TimeSlots; RoomId → Rooms - Business key (unique): CouncilId, TimeSlotId |
| 37 | ReviewSessions | The review of one team in a council slot: position, status (Scheduled, InProgress, Completed, Cancelled), judgment lock time, demo build SHA, cancellation reason. - Primary keys: Id - Foreign keys: RoundId → AssessmentRounds; CouncilSlotId → CouncilSlots; TeamId → Teams - Business key (unique): RoundId, TeamId |
| 38 | ArtifactTypes | Document tags (Slide, Report1 to Report6, TestReport, ProjectTracking, DemoScript, Diagrams, SourcePackage, DemoVideo); deactivated only. - Primary keys: Code - Foreign keys: None - Business key (unique): Code |
| 39 | Submissions | Evidence set of a team for a milestone: status (Draft, Finalized, Sealed), auto-finalized and incomplete flags, LockAt, finalize time and student, seal time, sealed commit SHA, row version. - Primary keys: Id - Foreign keys: TeamId → Teams; RoundId → AssessmentRounds; FinalizedByStudentId → Students - Business key (unique): TeamId, RoundId |
| 40 | SubmissionArtifacts | Append-only uploaded versions of tagged documents: version, file name, storage key or external URL, content type, size, SHA-256, change note, uploader. - Primary keys: Id - Foreign keys: SubmissionId → Submissions; ArtifactTypeCode → ArtifactTypes; UploadedByStudentId → Students - Business key (unique): SubmissionId, ArtifactTypeCode, Version |
| 41 | TeamRepositories | GitHub repository of a team: owner, name, default branch, active flag, last synchronization; one active repository per team. - Primary keys: Id - Foreign keys: TeamId → Teams; RegisteredByStudentId → Students - Business key (unique): Provider, Owner, Name |
| 42 | ClaimObservations | What one pillar says about one claim for a team or a student at a milestone: source, origin, status (Declared, Confirmed, Recorded, Unavailable), value, initial value (External), note, evidence references, recorder, confirmation, AI run or snapshot, row version. - Primary keys: Id - Foreign keys: TeamId → Teams; RoundId → AssessmentRounds; ClaimDefinitionId → ClaimDefinitions; StudentId → Students; RecordedByUserId → Users; ConfirmedByLecturerId → Lecturers; AiRunId → AiAssessmentRuns; SnapshotId → AnalyticsSnapshots - Business key (unique): TeamId, RoundId, ClaimDefinitionId, StudentId, Source |
| 43 | ContributionDeclarations | Contribution of each student per milestone: role, development and documentation work, owned code paths, hours, share (total 100), supervisor confirmation. - Primary keys: Id - Foreign keys: TeamId → Teams; RoundId → AssessmentRounds; StudentId → Students - Business key (unique): TeamId, RoundId, StudentId |
| 44 | DemoIssues | Defects found during the demo: severity (Minor, LogicError, ShowStopper), title, reproduction steps, screenshot, workflow, recorder. - Primary keys: Id - Foreign keys: ReviewSessionId → ReviewSessions; WorkflowId → DemoWorkflows; RecordedByLecturerId → Lecturers - Business key (unique): ReviewSessionId, Sequence |
| 45 | OgaComponents | The seven OGA components of a term with weights (4, 8, 16, 18, 18, 4, 32) and minimum part score. - Primary keys: Id - Foreign keys: TermId → Terms - Business key (unique): TermId, ReportNo |
| 46 | OgaScores | OGA score (0 to 10) of each report for each student, entered by a supervisor. - Primary keys: Id - Foreign keys: TeamId → Teams; StudentId → Students; EnteredByLecturerId → Lecturers - Business key (unique): TeamId, StudentId, ReportNo |
| 47 | AttendanceRecords | Attendance of each student in a session with an optional absence reason. - Primary keys: ReviewSessionId, StudentId - Foreign keys: ReviewSessionId → ReviewSessions; StudentId → Students; RecordedByLecturerId → Lecturers - Business key (unique): ReviewSessionId, StudentId |
| 48 | SessionMinuteEntries | One line of the session minutes tied to its author; last editor, soft delete and row version for concurrent editing. - Primary keys: Id - Foreign keys: ReviewSessionId → ReviewSessions; AuthorUserId, LastEditedByUserId, DeletedByUserId → Users - Business key (unique): ReviewSessionId, Sequence |
| 49 | DefenseScores | Raw score given by one council member to one student (or the team) on one score component, with a note. - Primary keys: Id - Foreign keys: ReviewSessionId → ReviewSessions; ScoredByUserId → Users; StudentId → Students; ScoreComponentId → ScoreComponents - Business key (unique): ReviewSessionId, ScoredByUserId, StudentId, ScoreComponentId |
| 50 | AiAssessmentRuns | One AI run on a sealed submission: commit, model, prompt version, status (Queued, Running, Succeeded, Failed), tokens, estimated cost, request log, error. - Primary keys: Id - Foreign keys: SubmissionId → Submissions; TriggeredByUserId → Users - Business key (unique): SubmissionId, StartedAt |
| 51 | AiClaimResults | AI answer for a claim: value, confidence, rationale and at least one evidence location; always labelled AI-generated. - Primary keys: Id - Foreign keys: RunId → AiAssessmentRuns; ClaimDefinitionId → ClaimDefinitions - Business key (unique): RunId, ClaimDefinitionId |
| 52 | AiFindings | AI findings (DocCodeInconsistency, Risk, Recommendation) with severity, evidence and human review status (Open, Confirmed, Dismissed). - Primary keys: Id - Foreign keys: RunId → AiAssessmentRuns; ClaimDefinitionId → ClaimDefinitions; ReviewedByUserId → Users - Business key (unique): RunId, Sequence |
| 53 | MetricDefinitions | Metric catalog: key, name, unit, provider (GitHub, SonarQube, Coverage), scope, better direction, formula. - Primary keys: Key - Foreign keys: None - Business key (unique): Key |
| 54 | RepoCommits | Synchronized commits: author login and email, time, additions, deletions, merge flag, message. - Primary keys: RepositoryId, Sha - Foreign keys: RepositoryId → TeamRepositories - Business key (unique): RepositoryId, Sha |
| 54a | RepoCommitFiles | Paths touched by each synchronized commit, matched against the glob patterns a student declares in the contribution table. Added while implementing FR-ANL-01: without it claim A1 cannot be computed at all, because RepoCommits stores only line counts and never says which files a commit changed. - Primary keys: RepositoryId, Sha, Path - Foreign keys: RepositoryId, Sha → RepoCommits - Business key (unique): RepositoryId, Sha, Path |
| 55 | RepoPullRequests | Synchronized pull requests: title, author, GitHub state, review and comment counts, dates. - Primary keys: RepositoryId, Number - Foreign keys: RepositoryId → TeamRepositories - Business key (unique): RepositoryId, Number |
| 56 | AnalyticsSnapshots | Measures taken at a commit, linked to the submission when taken at sealing, with tool versions and status. - Primary keys: Id - Foreign keys: RepositoryId → TeamRepositories; SubmissionId → Submissions - Business key (unique): RepositoryId, CommitSha, CollectedAt |
| 57 | MetricValues | Value of a metric for the team or a student in a snapshot. - Primary keys: Id - Foreign keys: SnapshotId → AnalyticsSnapshots; MetricKey → MetricDefinitions; StudentId → Students - Business key (unique): SnapshotId, MetricKey, StudentId |
| 58 | ClaimResults | Consolidated result of a claim: status (Pending, SingleSource, Consistent, Conflict, Resolved), source count, spread, final value, verdict, resolution note and author, algorithm version. - Primary keys: Id - Foreign keys: TeamId → Teams; RoundId → AssessmentRounds; ClaimDefinitionId → ClaimDefinitions; StudentId → Students; ResolvedByLecturerId → Lecturers - Business key (unique): TeamId, RoundId, ClaimDefinitionId, StudentId |
| 59 | MilestoneDecisions | Decision of a milestone for a team: framework and version used, status (Draft, PendingApproval, Approved, Published), minutes, suggested, final and effective outcome, outcome note, revision deadline, follow-up result, basis snapshot, preparer, publication, row version. - Primary keys: Id - Foreign keys: TeamId → Teams; RoundId → AssessmentRounds; FrameworkId → AssessmentFrameworks; PreparedByLecturerId, PublishedByLecturerId → Lecturers - Business key (unique): TeamId, RoundId |
| 60 | DecisionApprovals | Signature of each council member (Approved or Rejected with a comment); all signatures are cleared on rejection or edit. - Primary keys: DecisionId, LecturerId - Foreign keys: DecisionId → MilestoneDecisions; LecturerId → Lecturers - Business key (unique): DecisionId, LecturerId |
| 61 | DecisionStudentOutcomes | Outcome of each student: suggested, final and effective outcome, note, reason claim codes, total score and formula version at defense milestones. - Primary keys: DecisionId, StudentId - Foreign keys: DecisionId → MilestoneDecisions; StudentId → Students - Business key (unique): DecisionId, StudentId |
| 62 | ActionItems | Action items of a decision: priority (Mandatory, Recommended), linked claim, due date, status (Open, Submitted, Verified, Rejected), team response and response artifact, verification and note. - Primary keys: Id - Foreign keys: DecisionId → MilestoneDecisions; ClaimDefinitionId → ClaimDefinitions; ResponseArtifactId → SubmissionArtifacts; VerifiedByLecturerId → Lecturers - Business key (unique): DecisionId, Code |
| 63 | DefenseScoreAggregates | Aggregated score per student and component (average, minimum, maximum, number of scorers), derived from DefenseScores and kept so that a published score sheet never changes. - Primary keys: Id - Foreign keys: DecisionId → MilestoneDecisions; StudentId → Students; ScoreComponentId → ScoreComponents - Business key (unique): DecisionId, StudentId, ScoreComponentId |
| 64 | MilestoneCarryOvers | A failed item carried to Council 2: item kind (Claim, ScoreComponent) and code, reason, status (Pending, Scheduled, Resolved, Failed), source decision and resolving decision. - Primary keys: Id - Foreign keys: TargetRoundId → AssessmentRounds; TeamId → Teams; StudentId → Students; SourceDecisionId, ResolvedByDecisionId → MilestoneDecisions; CreatedByUserId → Users - Business key (unique): TargetRoundId, TeamId, StudentId, ItemCode |
| 65 | GeneratedReports [technical] | Generated files and asynchronous export jobs: type (EvidenceDossier, Minutes, RevisionRequests, RoundSummary, ResearchDataset, PermissionReport, ScoreSheet), status, parameters, file, error. - Primary keys: Id - Foreign keys: TeamId → Teams; RoundId → AssessmentRounds; GeneratedByUserId → Users |
| 66 | AuditLogs [technical] | Append-only change log written by the EF Core interceptor: user, action, entity type and id, old and new values, IP address. UserId has no foreign key on purpose, so the log survives independently of the data it records. - Primary keys: Id (bigint) - Foreign keys: None |
| 67 | Notifications [technical] | In-application notifications per user with type, title, body, link and read status. - Primary keys: Id - Foreign keys: UserId → Users |
| 68 | SystemSettings [technical] | Key–value settings, never secrets; required keys can only be edited (for example the default AI switch of a new term). - Primary keys: Key - Foreign keys: None - Business key (unique): Key |
| 69 | PrivacyNoticeAcknowledgements [technical] | Acknowledgement of a notice version by a user, with time, IP address and the optional research consent. - Primary keys: UserId, NoticeVersion - Foreign keys: UserId → Users; NoticeVersion → PrivacyNoticeVersions - Business key (unique): UserId, NoticeVersion |
| 70 | PrivacyNoticeVersions [technical] | Every version of the data-processing notice kept unchanged: five content sections, composed content, effective time, publication and withdrawal. - Primary keys: Version - Foreign keys: PublishedByUserId, WithdrawnByUserId → Users - Business key (unique): Version |

### 2.4 Status Columns and Application-enforced Rules

The status values stored in the database are exactly the states of the state machine diagrams in Section 3.12, and every transition has an owning function.

| **Table.Column**                         | **Values**                                                              | **Owning function(s)**                                    |
|------------------------------------------|-------------------------------------------------------------------------|-----------------------------------------------------------|
| AssessmentRounds.Status                  | Draft · SlotRegistration · Scheduling · Submission · Reviewing · Closed | FR-ACD-08; FR-SCH-10                                      |
| AssessmentFrameworks.Status              | Draft · Published · Archived                                            | FR-FWK-04, FR-FWK-05                                      |
| RegistrationFormVersions.Status          | Draft · Submitted · Approved · Baseline                                 | FR-REG-02 to FR-REG-05                                    |
| Submissions.Status                       | Draft · Finalized · Sealed                                              | FR-EVD-04, FR-EVD-05, FR-EVD-08                           |
| ReviewSessions.Status                    | Scheduled · InProgress · Completed · Cancelled                          | FR-OBS-10; FR-SCH-12                                      |
| ClaimObservations.Status                 | Declared · Confirmed · Recorded · Unavailable                           | FR-OBS-01 to FR-OBS-07; FR-TRI-01                         |
| ClaimResults.Status                      | Pending · SingleSource · Consistent · Conflict · Resolved               | FR-TRI-02, FR-TRI-04                                      |
| AiAssessmentRuns.Status                  | Queued · Running · Succeeded · Failed                                   | FR-AI-01, FR-AI-02                                        |
| AiFindings.Status                        | Open · Confirmed · Dismissed                                            | FR-AI-03, FR-AI-04                                        |
| MilestoneDecisions.Status                | Draft · PendingApproval · Approved · Published                          | FR-TRI-06, FR-TRI-08, FR-TRI-09                           |
| MilestoneDecisions.FollowUpResult        | Completed · Failed                                                      | FR-TRI-10                                                 |
| ActionItems.Status                       | Open · Submitted · Verified · Rejected                                  | FR-TRI-07, FR-TRI-11, FR-TRI-12                           |
| UseCases.TeamStatus                      | NotStarted · InProgress · Completed · Dropped                           | FR-REG-06                                                 |
| MilestoneCarryOvers.Status               | Pending · Scheduled · Resolved · Failed                                 | FR-TRI-14                                                 |
| GeneratedReports.Status                  | Queued · Running · Succeeded · Failed                                   | Export jobs of FR-USR-06, FR-RPT-02, FR-RPT-05, FR-OBS-08 |
| Outcomes (Suggested, Outcome, Effective) | Pass · PassWithRevisions · RetakeDefense2 · Redo                        | FR-TRI-05, FR-TRI-06, FR-TRI-10, FR-TRI-13                |

Rules that span several tables and cannot be expressed as SQL constraints are enforced in the application; each of the 46 rules below has its own unit test (NFR-17).

| **\#** | **Rule**                                                                                                                                                                                                                  | **Tables**                                                                                                   |
|--------|---------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|--------------------------------------------------------------------------------------------------------------|
| 1      | BR-02: a supervisor never sits in any role on the council of their own team                                                                                                                                               | CouncilMembers, TeamSupervisors, ReviewSessions                                                              |
| 2      | Member count per role matches the configured council roles                                                                                                                                                                | CouncilMembers, RoundCouncilRoles                                                                            |
| 3      | BR-12: reviewer policy on the Reviewer role (KeepAtLeastOne, AllNew)                                                                                                                                                      | CouncilMembers, ReviewSessions                                                                               |
| 4      | BR-04: exactly the required team slots, one transaction, before the common deadline                                                                                                                                       | TeamAvailabilities, AssessmentRounds                                                                         |
| 5      | BR-05: team write actions only by the leader                                                                                                                                                                              | TeamAvailabilities, Submissions, RegistrationFormVersions, UseCases, DemoWorkflows, ContributionDeclarations |
| 6      | BR-13: at most two supervisors                                                                                                                                                                                            | TeamSupervisors                                                                                              |
| 7      | BR-17: version = highest + 1 per tag under a row lock of the submission                                                                                                                                                   | SubmissionArtifacts, Submissions                                                                             |
| 8      | BR-18/19: upload, finalize, unfinalize and the idempotent sealing job                                                                                                                                                     | Submissions                                                                                                  |
| 9      | BR-21: milestones point only to Published frameworks; Published is read-only                                                                                                                                              | AssessmentRounds, AssessmentFrameworks                                                                       |
| 10     | BR-22: no AI Industry source for an Individual claim                                                                                                                                                                      | ClaimSources, ClaimDefinitions                                                                               |
| 11     | BR-25: version 1.0 immutable; no version after the baseline; baseline before the term deadline                                                                                                                            | RegistrationFormVersions, Terms                                                                              |
| 12     | BR-26: 4 to 7 workflows with an exception branch, frozen after Review 2                                                                                                                                                   | DemoWorkflows                                                                                                |
| 13     | TRI-2: agreement by value type and tolerance                                                                                                                                                                              | ClaimObservations, ClaimResults                                                                              |
| 14     | BR-28: suggestion = worst ceiling; outcome never better                                                                                                                                                                   | ClaimResults, MilestoneDecisions                                                                             |
| 15     | BR-35: team ceilings limit every student, student ceilings only that student; a student is never better than the team                                                                                                     | ClaimDefinitions, DecisionStudentOutcomes                                                                    |
| 16     | BR-36: current OGA = weighted average of graded parts; total weight = 100                                                                                                                                                 | OgaComponents, OgaScores                                                                                     |
| 17     | BR-38: every request except sign-in and the notice is blocked until the current version is acknowledged                                                                                                                   | PrivacyNoticeAcknowledgements, PrivacyNoticeVersions                                                         |
| 18     | BR-39: personal conditions recomputed when OGA or attendance changes; reason codes stored                                                                                                                                 | ClaimResults, DecisionStudentOutcomes                                                                        |
| 19     | BR-40: manual Internal observations read-only after sealing                                                                                                                                                               | ClaimObservations, Submissions                                                                               |
| 20     | BR-41: only verified items change the External value when resolving                                                                                                                                                       | ClaimResults                                                                                                 |
| 21     | BR-42: demo SHA compared with the sealed commit                                                                                                                                                                           | ReviewSessions, Submissions                                                                                  |
| 22     | BR-29: publication within the configured hours (warning when late)                                                                                                                                                        | MilestoneDecisions                                                                                           |
| 23     | BR-30: follow-up at the revision due date sets the effective outcome to Redo for the team and every student if a mandatory item is not Verified                                                                           | MilestoneDecisions, ActionItems, DecisionStudentOutcomes                                                     |
| 24     | BR-31: Industry evidence hidden from the council until the judgment lock; initial values captured                                                                                                                         | ReviewSessions, ClaimObservations                                                                            |
| 25     | BR-32: at binding milestones no mandatory claim Conflict or Pending when sending for approval                                                                                                                             | ClaimResults, MilestoneDecisions                                                                             |
| 26     | Approval by every member; edit or rejection clears all signatures                                                                                                                                                         | DecisionApprovals                                                                                            |
| 27     | Total contribution share = 100                                                                                                                                                                                            | ContributionDeclarations                                                                                     |
| 28     | A milestone framework is Published and of the same milestone type                                                                                                                                                         | AssessmentRounds, AssessmentFrameworks                                                                       |
| 29     | FR-ACD-08: milestone states in order without skipping; Closed only when every session is Completed or Cancelled and every decision Published                                                                              | AssessmentRounds, ReviewSessions, MilestoneDecisions                                                         |
| 30     | BR-31 (extended): AI results, findings and the analytics dashboard withheld from the council until the judgment lock                                                                                                      | AiClaimResults, AiFindings, MetricValues, ReviewSessions                                                     |
| 31     | BR-27: decisions with outcome mode None keep the outcome empty and have no student outcomes; BR-28 not applied                                                                                                            | MilestoneDecisions, DecisionStudentOutcomes, AssessmentRounds                                                |
| 32     | FR-SCH-12/13: cancellation needs a reason and is refused once the decision is Approved or Published; replacement only while every session is Scheduled; both use the shared validator                                     | ReviewSessions, CouncilMembers, MilestoneDecisions                                                           |
| 33     | FR-FWK-01/04: score component weights of a framework total 100; a defense framework has at least one component                                                                                                            | ScoreComponents, AssessmentFrameworks                                                                        |
| 34     | FR-TRI-13: scoring refused before the judgment lock or outside score-matrix milestones                                                                                                                                    | DefenseScores, ReviewSessions, AssessmentRounds                                                              |
| 35     | FR-TRI-13: approval blocked while a component lacks the score of every member; total = weighted average over scored components                                                                                            | DefenseScores, DefenseScoreAggregates, DecisionStudentOutcomes                                               |
| 36     | BR-35 still applies at score-matrix milestones                                                                                                                                                                            | DecisionStudentOutcomes, MilestoneDecisions                                                                  |
| 37     | FR-TRI-14: transfer only from a Published decision; Council 2 assesses only transferred items; the old seal is never reopened                                                                                             | MilestoneCarryOvers, MilestoneDecisions, Submissions                                                         |
| 38     | FR-FWK-07: framework identifier and version copied into the decision at drafting, never re-read from the milestone                                                                                                        | MilestoneDecisions, AssessmentRounds                                                                         |
| 39     | FR-OBS-11: only the Chair or Secretary edits other members’ minute lines; a row version conflict is refused, never overwritten                                                                                            | SessionMinuteEntries                                                                                         |
| 40     | FR-ACD-09: cloning copies no dates, slots, availability, councils or results; the source milestone is remapped; the target term has no milestone                                                                          | AssessmentRounds, TermClones                                                                                 |
| 41     | FR-USR-06: the permission report detects BR-02 violations and wrong role counts                                                                                                                                           | TeamSupervisors, CouncilMembers, RoundCouncilRoles                                                           |
| 42     | FR-EVD-05: sealing sets the incomplete flag when a required tag or every artifact is missing; the session is not cancelled                                                                                                | Submissions, SubmissionArtifacts, RoundRequiredArtifactTypes, ReviewSessions                                 |
| 43     | FR-RPT-05: the research dataset excludes every line whose people have not all given research consent                                                                                                                      | PrivacyNoticeAcknowledgements, ClaimObservations, GeneratedReports                                           |
| 44     | FR-USR-01: at least one active Administrator remains (checked and written in one transaction); Student and Lecturer roles not granted manually; ProgramManager needs a lecturer profile; Admin never granted to a student | UserRoles, Users, Lecturers                                                                                  |
| 45     | FR-USR-05: notice version = highest + 1 in a transaction; increasing effective times; at most one pending version; only a pending version can be withdrawn                                                                | PrivacyNoticeVersions, PrivacyNoticeAcknowledgements                                                         |
| 46     | FR-REG-02: a Record of Changes line referencing an action item resolves to an action item of that same team; the foreign key alone cannot express the team, which is known only through the decision                      | RegistrationFormChanges, ActionItems, MilestoneDecisions                                                     |
| 47     | FR-RPT-03 (BR-23): a student sees a decision only once it is Published, and within it only the team outcome, their own student outcome and their own component averages — never another student's outcome and never the score given by an individual council member | MilestoneDecisions, DecisionStudentOutcomes, ClaimResults, DefenseScoreAggregates                             |

## 3. Detailed Design

The detailed design is organised by feature, following the modules of the requirement specification. Each feature has a class diagram (domain entities, application services and the interfaces they use) and sequence diagrams for its main use cases. Section 3.12 gives the state machine diagrams of every entity with a status, and Section 3.13 the activity diagrams of the main business flows.

### 3.1 Authentication & User Administration

Signs users in with their university Google account, keeps short-lived access tokens and rotating refresh tokens, enforces the data-processing notice, and lets the Administrator manage account roles, search the audit log and export the permission report. Every endpoint of the platform relies on this feature for the account role layer of authorization; the assignment layer is resolved by the assignment guard.

#### 3.1.1 Class Diagram

[Diagram placeholder – to be drawn] Figure 14 – Class Diagram: Authentication & User Administration • Entities: User, Role, UserRole, Student, Lecturer, RefreshToken, PasswordResetToken, PrivacyNoticeVersion, PrivacyNoticeAcknowledgement, AuditLog, GeneratedReport. • Services: authentication service (Google OIDC sign-in, token issue and rotation, fallback password), user administration service (roles, deactivation, last-Administrator rule), notice service (versions, acknowledgement, research consent), permission report service (lines and conflict checks), assignment guard. • Interfaces: Google OAuth client, password hasher, email sender, clock.

*Figure 14 – Class Diagram: Authentication & User Administration*

#### 3.1.2 Sign In with Google and Acknowledge Notice Sequence Diagram

[Diagram placeholder – to be drawn] Figure 15 – Sequence Diagram: Sign In with Google and Acknowledge Notice • Participants: User, Frontend, Auth API, Authentication service, Google OAuth, Users table, Notice service. • Frontend redirects to Google (authorization code + PKCE) → Google returns the code → Auth API exchanges it and reads the subject identifier. • Find the account by Google subject (first sign-in: by email, then store the subject); refuse unknown or inactive accounts (MSG-AUTH-01). • Issue access token (15 min) and refresh token (7 days, stored as hash). • Next request: notice gate checks the current version; if not acknowledged → 403 notice required → Frontend shows SCR-02 → user acknowledges (optional research consent) → acknowledgement stored → access granted.

*Figure 15 – Sequence Diagram: Sign In with Google and Acknowledge Notice*

#### 3.1.3 Export Permission Report Sequence Diagram

![image2.png](media/Report4_Software_Design_Document/image2.png)

*Figure 16 – Sequence Diagram: Export Permission Report*

### 3.2 Academic Setup & Milestone Chain

Lets the Program Manager configure the term, import lecturers and teams, configure each milestone of the chain (type, outcome mode, order, required documents, framework version, council roles, deadlines and policies), move milestones through their lifecycle, and clone the whole chain into a new term without a code change.

#### 3.2.1 Class Diagram

[Diagram placeholder – to be drawn] Figure 17 – Class Diagram: Academic Setup & Milestone Chain • Entities: Term, ImportBatch, Team, TeamMember, TeamSupervisor, AssessmentRound (milestone), RoundCouncilRole, RoundRequiredArtifactType, OgaComponent, TermClone. • Services: import service (idempotent, per-row errors, match by business key), milestone configuration service, milestone lifecycle service (transition preconditions), term clone service (copy rules, source milestone remapping), OGA configuration service. • Enumerations: MilestoneType, OutcomeMode, ReviewerPolicy, milestone Status.

*Figure 17 – Class Diagram: Academic Setup & Milestone Chain*

#### 3.2.2 Configure Milestone and Move Through Lifecycle Sequence Diagram

[Diagram placeholder – to be drawn] Figure 18 – Sequence Diagram: Configure Milestone and Move Through Lifecycle • Participants: Program Manager, Frontend, Academic API, Milestone service, Framework repository, Database, Audit log. • PM creates a milestone (type, outcome mode, order, framework, council roles, required documents, deadlines) → service checks the framework is Published and of the same type (second defense: source milestone of the same term instead). • PM requests Draft → SlotRegistration → service checks framework, council roles, generated slots and slot registration deadline → transition saved and audited. • Later transitions: SlotRegistration → Scheduling (lists teams and lecturers without slots); Scheduling → Submission is triggered by schedule publication; Reviewing → Closed only when all sessions and decisions are finished; otherwise the missing items are returned.

*Figure 18 – Sequence Diagram: Configure Milestone and Move Through Lifecycle*

#### 3.2.3 Clone Milestone Chain from Previous Term Sequence Diagram

[Diagram placeholder – to be drawn] Figure 19 – Sequence Diagram: Clone Milestone Chain from Previous Term • Participants: Program Manager, Frontend, Academic API, Term clone service, Database, Audit log. • PM selects source term, target term and framework strategy (keep version or latest Published) → service checks the target term has no milestone (else MSG-ACD-01). • For each source milestone in order: copy type, order, outcome mode and policies, council roles, required documents and framework reference; leave every date empty; status Draft. • Remap the source milestone of the second-defense milestone into the target term → record the clone (source, target, user, time, milestones created) → audit entry → return the new chain for editing.

*Figure 19 – Sequence Diagram: Clone Milestone Chain from Previous Term*

### 3.3 Scope & Traceability

Manages the registration versions of a team up to the supervisor-approved baseline, the use case register, the demo workflows and their freeze after Review 2, and the traceability matrix from baseline features to demo results that the council uses to compare what was promised with what was built.

#### 3.3.1 Class Diagram

[Diagram placeholder – to be drawn] Figure 20 – Class Diagram: Scope & Traceability • Entities: RegistrationFormVersion, RegistrationFormChange, RegisteredFeature, UseCase, DemoWorkflow, DemoWorkflowUseCase. • Services: registration version service (copy features, Record of Changes, submit, approve or return, baseline), use case register service, demo workflow service (4 to 7 rule, freeze), traceability matrix service and export. • Associations: a change line references the action item that caused it; a use case references a baseline feature.

*Figure 20 – Class Diagram: Scope & Traceability*

#### 3.3.2 Submit and Approve Registration Version and Baseline Sequence Diagram

[Diagram placeholder – to be drawn] Figure 21 – Sequence Diagram: Submit and Approve Registration Version and Baseline • Participants: Student Leader, Supervisor, Frontend, Registration API, Registration service, File storage, Database, Notification. • Leader creates a new version from the latest one (blocked if a baseline exists) → features copied → Leader edits features and Record of Changes lines (each linked to an action item or a reference). • Leader submits with an attached file → SHA-256 stored → status Submitted → Supervisor notified. • Supervisor approves (Approved) or returns with a mandatory comment (Draft). • Supervisor marks an approved version as Baseline → check before the baseline deadline and one baseline per team → team notified.

*Figure 21 – Sequence Diagram: Submit and Approve Registration Version and Baseline*

### 3.4 Assessment Framework

Holds the assessment rules as versioned data: claims, the pillars allowed to verify them, thresholds, ceilings and anchor documents, the scoring matrix of defense milestones, and the criteria history that keeps every decision explainable with the version it used.

#### 3.4.1 Class Diagram

[Diagram placeholder – to be drawn] Figure 22 – Class Diagram: Assessment Framework • Entities: AssessmentFramework, ClaimDefinition, ClaimSource, ClaimStandardRef, ScoreComponent, MetricDefinition (check key target). • Services: framework editor service (draft claims, sources, standard references, score components), publish validator, version service (deep copy, version + 1), criteria history service (version list, comparison, usage by milestones and decisions), seeder. • Value objects: claim value type, comparator, ceiling levels, consequence scope; check key catalogue (rule, metric and AI check keys).

*Figure 22 – Class Diagram: Assessment Framework*

#### 3.4.2 Create, Publish and Version Framework Sequence Diagram

[Diagram placeholder – to be drawn] Figure 23 – Sequence Diagram: Create, Publish and Version Framework • Participants: Program Manager, Frontend, Framework API, Framework service, Publish validator, Database, Audit log. • PM creates a draft for a milestone type → adds claims, sources (with check keys), standard references and, for defense frameworks, score components. • PM publishes → validator checks: every claim has a source; Number and YesNo claims have operator and threshold; ceilings only in eligibility frameworks; Individual claims without AI source; defense components total 100 → status Published (read-only). • PM creates a new version → deep copy, version + 1, Draft, superseded version recorded.

*Figure 23 – Sequence Diagram: Create, Publish and Version Framework*

#### 3.4.3 View Criteria History Sequence Diagram

[Diagram placeholder – to be drawn] Figure 24 – Sequence Diagram: View Criteria History • Participants: Program Manager / Supervisor / Council Member, Frontend, Framework API, Criteria history service, Database. • Open a framework code → list versions with status, publisher, time and superseded version. • Compare two versions → claims added, removed and changed with the changed attributes. • From a published decision → read the framework identifier and version stored in the decision → open that exact version.

*Figure 24 – Sequence Diagram: View Criteria History*

### 3.5 Scheduling

Collects availability, forms councils with every configured role, places teams in slots, assigns rooms, publishes the schedule before the submission window, and supports manual adjustment, rescheduling and member replacement through one shared constraint validator.

#### 3.5.1 Class Diagram

[Diagram placeholder – to be drawn] Figure 25 – Class Diagram: Scheduling • Entities: DailySlotTemplate, TimeSlot, LecturerAvailability, TeamAvailability, ScheduleRun, Council, CouncilMember, CouncilSlot, Room, ReviewSession. • Services: slot generation service, availability service, phase-1 solver, phase-2 room assignment, run comparison and apply service (LockAt computation), publication service, manual schedule service, reschedule and replacement service. • Shared: scheduling constraint validator (H1 to H9, BR-02, BR-12) used by every scheduling path.

*Figure 25 – Class Diagram: Scheduling*

#### 3.5.2 Register Availability Sequence Diagram

[Diagram placeholder – to be drawn] Figure 26 – Sequence Diagram: Register Availability • Participants: Lecturer / Student Leader, Frontend, Scheduling API, Availability service, Database. • Lecturer selects any number of free slots before the deadline → saved. • Leader selects team slots → service checks exactly the required number (MSG-SCH-01 otherwise) and the deadline → all rows saved in one transaction.

*Figure 26 – Sequence Diagram: Register Availability*

#### 3.5.3 Generate, Apply and Publish Schedule Sequence Diagram

[Diagram placeholder – to be drawn] Figure 27 – Sequence Diagram: Generate, Apply and Publish Schedule • Participants: Program Manager, Frontend, Scheduling API, Solver, Constraint validator, Database, Notification / Email Service. • PM runs phase 1 → solver forms councils and places every non-suspended team (submission not required) → validator checks H1–H9 → run stored (Succeeded or Infeasible with explanation). • PM compares runs and applies one → sessions created → LockAt computed for each team. • Optional phase 2 room assignment. • PM publishes → milestone moves Scheduling → Submission → every council member and team member notified.

*Figure 27 – Sequence Diagram: Generate, Apply and Publish Schedule*

#### 3.5.4 Reschedule Session and Replace Council Member Sequence Diagram

[Diagram placeholder – to be drawn] Figure 28 – Sequence Diagram: Reschedule Session and Replace Council Member • Participants: Program Manager, Frontend, Scheduling API, Schedule service, Constraint validator, Database, Notification. • Reschedule: check the session is not Completed and its decision not Approved or Published → validator → move to another council slot → recompute LockAt (a sealed set stays unchanged) → notify and audit. • Replace member: check every session of the council is Scheduled → validator (BR-02 all roles, BR-12 for Reviewer, role counts, availability) → save with mandatory reason → notify old member, new member and teams → audit.

*Figure 28 – Sequence Diagram: Reschedule Session and Replace Council Member*

### 3.6 Evidence Management

Collects tagged, versioned documents and the team repository, lets the leader finalize before LockAt, and seals the evidence set with the assessed commit at LockAt, also when documents are missing.

#### 3.6.1 Class Diagram

[Diagram placeholder – to be drawn] Figure 29 – Class Diagram: Evidence Management • Entities: Submission, SubmissionArtifact, ArtifactType, RoundRequiredArtifactType, TeamRepository. • Services: upload service (row lock, version = highest + 1, SHA-256, file signature, size), finalize and unfinalize service (missing required tags warning), sealing job, repository registration service. • Interfaces: file storage, GitHub activity client (HEAD SHA, access check).

*Figure 29 – Class Diagram: Evidence Management*

#### 3.6.2 Upload and Finalize Evidence Sequence Diagram

[Diagram placeholder – to be drawn] Figure 30 – Sequence Diagram: Upload and Finalize Evidence • Participants: Student Leader, Frontend, Evidence API, Upload service, File storage, Database. • Leader uploads a file with a tag → check Draft and before LockAt (MSG-EVD-01) → check type by signature and size (MSG-EVD-02) → lock the submission row → version = highest + 1 → store file and SHA-256. • Leader finalizes → list latest versions and missing required tags (MSG-EVD-03 warning) → status Finalized. • Leader may unfinalize before LockAt → status Draft, finalize time cleared, audited.

*Figure 30 – Sequence Diagram: Upload and Finalize Evidence*

#### 3.6.3 Seal Evidence at LockAt Sequence Diagram

[Diagram placeholder – to be drawn] Figure 31 – Sequence Diagram: Seal Evidence at LockAt • Participants: System Scheduler (sealing job), Database, GitHub API, Analytics Engine, Dossier generator. • Every 5 minutes: select submissions whose LockAt has passed and are not Sealed, skipping cancelled sessions (idempotent). • For each: lock row → set auto-finalized if still Draft → set incomplete if a required tag or every artifact is missing → read HEAD SHA of the default branch (a GitHub failure does not block) → status Sealed. • Trigger the analytics snapshot and the evidence dossier.

*Figure 31 – Sequence Diagram: Seal Evidence at LockAt*

### 3.7 Council Session & Observations

Records the Internal pillar (supervisor judgments, attendance at meetings, OGA) and the External pillar (judgments, demo results, defects, attendance) and runs the session lifecycle with blind-then-reveal: the council locks its initial judgments before any tool evidence is shown. Minutes are written concurrently by several members.

#### 3.7.1 Class Diagram

[Diagram placeholder – to be drawn] Figure 32 – Class Diagram: Council Session & Observations • Entities: ClaimObservation, ContributionDeclaration, DemoIssue, OgaScore, AttendanceRecord, SessionMinuteEntry, ReviewSession, UseCase (demo result), DemoWorkflow (demo result). • Services: Internal recording service (read-only after sealing), External recording service, demo service (three random use cases, demo SHA check), session lifecycle service (open, lock with initial value capture, close), minutes service, evidence dossier generator, eligibility calculator. • Real-time: session hub (SignalR) broadcasting minute lines and presence.

*Figure 32 – Class Diagram: Council Session & Observations*

#### 3.7.2 Conduct Council Session (Blind-then-Reveal) Sequence Diagram

[Diagram placeholder – to be drawn] Figure 33 – Sequence Diagram: Conduct Council Session (Blind-then-Reveal) • Participants: Chair, Reviewer, Secretary, Frontend, Observations API, Session service, Triangulation service, Database. • Chair opens the session → check sealed evidence and council membership → InProgress. • Secretary records attendance; Reviewer and Secretary record demo results (warning if demo SHA differs from the sealed commit) and defects; members record External judgments — Industry data are not returned. • Chair locks → lock time set → initial values captured → Industry observations revealed → TRI-2 computed → matrix shown. • Edits after the lock keep the initial value and need a note → Chair closes (attendance recorded and judgments locked) → Completed.

*Figure 33 – Sequence Diagram: Conduct Council Session (Blind-then-Reveal)*

#### 3.7.3 Write Concurrent Minutes Sequence Diagram

[Diagram placeholder – to be drawn] Figure 34 – Sequence Diagram: Write Concurrent Minutes • Participants: Council Member A, Council Member B, Frontend clients, Session hub, Minutes service, Database. • A adds a line → server assigns sequence, stores author and time → hub broadcasts to B within 2 s. • A and B edit the same line → first write succeeds → second write fails on row version → second client receives the current content (MSG-OBS-02). • Connection lost → client keeps a local draft → resends on reconnection. • When the decision is drafted, the minutes are loaded into it with each author’s name.

*Figure 34 – Sequence Diagram: Write Concurrent Minutes*

### 3.8 AI Assessment

Runs AI checks on request on a sealed evidence set, stores claim results with rationale, confidence and evidence locations, and lets people confirm or dismiss findings; council members read the results only after their judgments are locked.

#### 3.8.1 Class Diagram

[Diagram placeholder – to be drawn] Figure 35 – Class Diagram: AI Assessment • Entities: AiAssessmentRun, AiClaimResult, AiFinding, Submission, Term (AI switch). • Services: AI run orchestrator (asynchronous, reuse of a Succeeded run, quota), code structure extractor (deterministic), prompt builder (versioned prompts, identifier stripping), output validator (JSON schema), finding review service. • Interfaces: LLM provider (replaceable), file storage, clock.

*Figure 35 – Class Diagram: AI Assessment*

#### 3.8.2 Run AI Checks Sequence Diagram

[Diagram placeholder – to be drawn] Figure 36 – Sequence Diagram: Run AI Checks • Participants: Supervisor / Council Member, Frontend, AI API, Orchestrator, Code structure extractor, LLM Provider, Database. • User triggers a run → check AI enabled for the term, submission Sealed and budget → reuse a Succeeded run with the same model and prompt version unless forced → run Queued. • Worker: Running → extract routes, entities and use cases from the sealed code → build prompt without student emails and codes → call the LLM with timeout and retry. • Validate JSON → store claim results and findings with evidence locations, tokens and cost → Succeeded; invalid output or failure → Failed and observation Unavailable (MSG-AI-01). • Council member reads results only after the judgment lock; Supervisor confirms or dismisses findings at any time.

*Figure 36 – Sequence Diagram: Run AI Checks*

### 3.9 Analytics Engine

Synchronizes commits and pull requests, takes a snapshot of repository, SonarQube and coverage measures at the sealed commit, computes metrics from the published metric catalog, and turns them into Industry observations, dashboards and early warnings. It is deterministic and uses no AI.

#### 3.9.1 Class Diagram

[Diagram placeholder – to be drawn] Figure 37 – Class Diagram: Analytics Engine • Entities: TeamRepository, RepoCommit, RepoPullRequest, AnalyticsSnapshot, MetricDefinition, MetricValue, ContributionDeclaration, Student (GitHub username). • Services: synchronization service (incremental, rate-limit aware), snapshot service (tool versions), metric calculator (per student and per team, merge commits excluded), dashboard query (reveal gating for council members), early warning rules. • Interfaces: GitHub activity client, code quality client (SonarQube, coverage).

*Figure 37 – Class Diagram: Analytics Engine*

#### 3.9.2 Synchronize Repository and Take Snapshot at Sealing Sequence Diagram

[Diagram placeholder – to be drawn] Figure 38 – Sequence Diagram: Synchronize Repository and Take Snapshot at Sealing • Participants: System Scheduler / Supervisor (on demand), Analytics Engine, GitHub API, SonarQube, Database, Derived observation engine. • Every 6 hours or on demand: read commits and pull requests since the last synchronization → store → update last synchronization time. • At sealing: read SonarQube measures and coverage at the sealed commit → snapshot with tool versions → compute metric values per student and per team. • Derived observation engine converts metric values into Industry observations of the claims that use them; failures leave the observations Unavailable.

*Figure 38 – Sequence Diagram: Synchronize Repository and Take Snapshot at Sealing*

### 3.10 Triangulation & Decision

Consolidates the three pillars of every claim with the TRI-2 algorithm, supports conflict resolution, computes the suggested outcome at the eligibility milestone, aggregates council scores at defense milestones, and manages decisions, approvals, publication, action items, the revision follow-up and the transfer of failed items to Council 2.

#### 3.10.1 Class Diagram

[Diagram placeholder – to be drawn] Figure 39 – Class Diagram: Triangulation & Decision • Entities: ClaimResult, MilestoneDecision, DecisionApproval, DecisionStudentOutcome, ActionItem, DefenseScore, DefenseScoreAggregate, MilestoneCarryOver. • Domain services: TRI-2 calculator, outcome ceiling calculator (team and student), defense score aggregator. • Application services: derived observation engine, conflict resolution service, decision service (draft, send for approval, approve, reject, publish), action item service, revision follow-up job, carry-over service.

*Figure 39 – Class Diagram: Triangulation & Decision*

#### 3.10.2 Compute Claim Results and Resolve Conflict Sequence Diagram

[Diagram placeholder – to be drawn] Figure 40 – Sequence Diagram: Compute Claim Results and Resolve Conflict • Participants: Observation change, Triangulation service, TRI-2 calculator, Database, Council Member, Frontend. • An observation changes → load observations of the team, milestone and claim → TRI-2: ignore Unavailable; Pending (Insufficient evidence when caused by a tool); SingleSource; Consistent (External value preferred); Conflict → verdict and ceiling → store with algorithm version (≤ 2 s per team). • Council member opens the matrix → selects a Conflict cell → enters final value and note (partial-verification rule) → Resolved.

*Figure 40 – Sequence Diagram: Compute Claim Results and Resolve Conflict*

#### 3.10.3 Decide, Approve and Publish Sequence Diagram

[Diagram placeholder – to be drawn] Figure 41 – Sequence Diagram: Decide, Approve and Publish • Participants: Chair, Reviewer, Secretary, Frontend, Triangulation API, Decision service, Database, Email Service. • Draft: load minutes with authors, suggested outcome and causing claims (eligibility) or score results (defense); store framework version used. • Send for approval → check no mandatory claim Pending or Conflict (MSG-TRI-01), outcome not better than suggested (MSG-TRI-02), note for a worse outcome (MSG-TRI-03) → PendingApproval. • Each member approves → when all approve → Approved; a rejection with comment clears all signatures → Draft. • Publish → Published → minutes, revision sheet or score sheet generated → team notified; Review 2 publication freezes the demo workflows.

*Figure 41 – Sequence Diagram: Decide, Approve and Publish*

#### 3.10.4 Score Students at Council 1.2 Sequence Diagram

[Diagram placeholder – to be drawn] Figure 42 – Sequence Diagram: Score Students at Council 1.2 • Participants: Council Member, Chair, Frontend, Triangulation API, Scoring service, Aggregator, Database. • After the judgment lock, each member enters scores per student and component (team components once) → stored per member; each member sees only own scores; the Chair sees the matrix. • Aggregator computes the average per component and the weighted total over scored components; Pass if total ≥ pass threshold and no component below its floor, else RetakeDefense2. • Send for approval blocked while a component lacks a score from every member (MSG-TRI-05).

*Figure 42 – Sequence Diagram: Score Students at Council 1.2*

#### 3.10.5 Action Items and Revision Follow-up Sequence Diagram

[Diagram placeholder – to be drawn] Figure 43 – Sequence Diagram: Action Items and Revision Follow-up • Participants: Student Leader, Reviewer / Supervisor, Frontend, Triangulation API, Follow-up job, Database, Notification. • Leader submits a response with evidence before the due date → Submitted. • Reviewer (or Supervisor at Review 1/2) verifies → Verified, or rejects with a note → Rejected. • At the revision due date the job checks mandatory items: all Verified → Completed; otherwise Failed → effective outcome Redo for the team and every student → notifications.

*Figure 43 – Sequence Diagram: Action Items and Revision Follow-up*

#### 3.10.6 Transfer Failed Items to Council 2 Sequence Diagram

[Diagram placeholder – to be drawn] Figure 44 – Sequence Diagram: Transfer Failed Items to Council 2 • Participants: Program Manager, Frontend, Carry-over service, Database, Notification. • PM opens the carry-over list filtered by reason → selects a team or student with RetakeDefense2 in a published decision. • Service creates carry-over items (claim or score component codes, reason, source decision) with status Pending; the sealed evidence of the source milestone stays linked and is never reopened. • Team joins slot registration and scheduling of Council 2 → Scheduled → Council 2 decision marks each item Resolved or Failed; team and supervisor notified, audited.

*Figure 44 – Sequence Diagram: Transfer Failed Items to Council 2*

### 3.11 Reporting

Provides the milestone progress dashboard, the published results of each team and student, in-application notifications, and the exports of the milestone summary and the anonymised research dataset.

#### 3.11.1 Class Diagram

[Diagram placeholder – to be drawn] Figure 45 – Class Diagram: Reporting • Entities: GeneratedReport, Notification, MilestoneDecision, DecisionStudentOutcome, ClaimResult, ClaimObservation, PrivacyNoticeAcknowledgement (research consent). • Services: progress dashboard query, published results query (own outcome and scores only), notification service, export job service (summary, research dataset). • Rules: nothing visible to students before publication; research dataset only with consent, without names, codes or raw identifiers.

*Figure 45 – Class Diagram: Reporting*

#### 3.11.2 Export Anonymised Research Dataset Sequence Diagram

[Diagram placeholder – to be drawn] Figure 46 – Sequence Diagram: Export Anonymised Research Dataset • Participants: Program Manager, Frontend, Reporting API, Export job, Database, File storage, Audit log. • PM requests the export for a milestone → job queued. • Job reads claim observations (source values, initial and final External value), claim results, AI confirmations → excludes lines whose people have not all given research consent and counts them. • Adds framework version, sealed commit, prompt version and model → removes names, codes and raw identifiers → stores the file → Succeeded → download audited with action Export.

*Figure 46 – Sequence Diagram: Export Anonymised Research Dataset*

### 3.12 State Machine Diagrams

One state machine diagram is drawn for every main entity with a status; the state names are exactly the values stored in the database (Section 2.4).

Figure 47 – State Machine Diagram: Milestone (AssessmentRounds) • Transitions: Draft → SlotRegistration (framework, council roles, slots and deadline set); SlotRegistration → Draft (only without availability); SlotRegistration → Scheduling (registration closed); Scheduling → Submission (schedule published); Submission → Reviewing (earliest slot starts or PM); Reviewing → Closed (all sessions Completed or Cancelled and all decisions Published).

```mermaid
stateDiagram-v2
    [*] --> Draft
    Draft --> SlotRegistration : framework, council roles,<br/>slots and deadline set
    SlotRegistration --> Draft : only while no availability<br/>has been registered
    SlotRegistration --> Scheduling : registration closed
    Scheduling --> Submission : schedule published
    Submission --> Reviewing : earliest slot starts,<br/>or Program Manager opens it
    Reviewing --> Closed : all sessions Completed or Cancelled<br/>and all decisions Published
    Closed --> [*]
```

*Figure 47 – State Machine Diagram: Milestone (AssessmentRounds)*

Figure 48 – State Machine Diagram: Assessment Framework • Transitions: Draft → Published (validation passed); Published → Archived (version retired). A new version starts in Draft.

```mermaid
stateDiagram-v2
    [*] --> Draft : a new version starts in Draft
    Draft --> Published : validation passed
    Published --> Archived : version retired
    Archived --> [*]
```

*Figure 48 – State Machine Diagram: Assessment Framework*

Figure 49 – State Machine Diagram: Registration Version • Transitions: Draft → Submitted (with file); Submitted → Approved; Submitted → Draft (returned with comment); Approved → Baseline (before the deadline). Version 1.0 is created directly as Approved.

```mermaid
stateDiagram-v2
    [*] --> Draft
    [*] --> Approved : version 1.0 is created<br/>directly as Approved
    Draft --> Submitted : submitted with file
    Submitted --> Approved : approved
    Submitted --> Draft : returned with comment
    Approved --> Baseline : before the deadline
    Baseline --> [*]
```

*Figure 49 – State Machine Diagram: Registration Version*

Figure 50 – State Machine Diagram: Submission • Transitions: Draft → Finalized (finalize); Finalized → Draft (unfinalize before LockAt); Draft or Finalized → Sealed (sealing job at LockAt; auto-finalized and incomplete are flags, not states).

```mermaid
stateDiagram-v2
    [*] --> Draft
    Draft --> Finalized : finalize
    Finalized --> Draft : unfinalize before LockAt
    Draft --> Sealed : sealing job at LockAt
    Finalized --> Sealed : sealing job at LockAt
    Sealed --> [*]
    note right of Sealed
        Auto-finalized and incomplete
        are flags, not states.
    end note
```

*Figure 50 – State Machine Diagram: Submission*

Figure 51 – State Machine Diagram: Review Session • Transitions: Scheduled → InProgress (open); InProgress → Completed (close after attendance and judgment lock); Scheduled or InProgress → Cancelled (with reason, not after the decision is Approved or Published).

```mermaid
stateDiagram-v2
    [*] --> Scheduled
    Scheduled --> InProgress : open
    InProgress --> Completed : close after attendance<br/>and judgment lock
    Scheduled --> Cancelled : cancelled with reason<br/>(not after the decision is<br/>Approved or Published)
    InProgress --> Cancelled : cancelled with reason<br/>(not after the decision is<br/>Approved or Published)
    Completed --> [*]
    Cancelled --> [*]
```

*Figure 51 – State Machine Diagram: Review Session*

Figure 52 – State Machine Diagram: Claim Observation • Transitions: Internal: Declared → Confirmed (supervisor confirms) or Recorded directly; External: Recorded; Industry: Recorded or Unavailable (tool not run, AI off, failure).

```mermaid
stateDiagram-v2
    state "Internal source" as Internal {
        state "Recorded" as Recorded_I
        [*] --> Declared
        Declared --> Confirmed : supervisor confirms
        [*] --> Recorded_I : recorded directly
    }
    state "External source" as External {
        state "Recorded" as Recorded_E
        [*] --> Recorded_E : recorded
    }
    state "Industry source" as Industry {
        state "Recorded" as Recorded_X
        state "Unavailable" as Unavail
        [*] --> Recorded_X : tool ran
        [*] --> Unavail : tool not run,<br/>AI off, or failure
    }
```

*Figure 52 – State Machine Diagram: Claim Observation*

Figure 53 – State Machine Diagram: Claim Result • Transitions: Pending → SingleSource, Consistent or Conflict (TRI-2); Conflict → Resolved (council note); Resolved → Conflict (new observation still deviating).

```mermaid
stateDiagram-v2
    [*] --> Pending
    Pending --> SingleSource : TRI-2 — only one source reported
    Pending --> Consistent : TRI-2 — sources agree
    Pending --> Conflict : TRI-2 — sources deviate
    Conflict --> Resolved : council records a note
    Resolved --> Conflict : a new observation still deviates
```

*Figure 53 – State Machine Diagram: Claim Result*

Figure 54 – State Machine Diagram: AI Run • Transitions: Queued → Running → Succeeded or Failed.

```mermaid
stateDiagram-v2
    [*] --> Queued
    Queued --> Running : run picked up
    Running --> Succeeded : output valid against the JSON schema
    Running --> Failed : error, timeout or invalid output
    Succeeded --> [*]
    Failed --> [*]
```

*Figure 54 – State Machine Diagram: AI Run*

Figure 55 – State Machine Diagram: AI Finding • Transitions: Open → Confirmed or Dismissed (human review).

```mermaid
stateDiagram-v2
    [*] --> Open
    Open --> Confirmed : human review
    Open --> Dismissed : human review
    Confirmed --> [*]
    Dismissed --> [*]
```

*Figure 55 – State Machine Diagram: AI Finding*

Figure 56 – State Machine Diagram: Milestone Decision • Transitions: Draft → PendingApproval (send for approval); PendingApproval → Draft (rejection or edit clears signatures); PendingApproval → Approved (all members approve); Approved → Published.

```mermaid
stateDiagram-v2
    [*] --> Draft
    Draft --> PendingApproval : send for approval
    PendingApproval --> Draft : rejection or edit<br/>clears all signatures
    PendingApproval --> Approved : all members approve
    Approved --> Published : published
    Published --> [*]
```

*Figure 56 – State Machine Diagram: Milestone Decision*

Figure 57 – State Machine Diagram: Action Item • Transitions: Open → Submitted (team response) → Verified or Rejected.

```mermaid
stateDiagram-v2
    [*] --> Open
    Open --> Submitted : team response
    Submitted --> Verified : verified
    Submitted --> Rejected : rejected
    Verified --> [*]
    Rejected --> [*]
```

*Figure 57 – State Machine Diagram: Action Item*

Figure 58 – State Machine Diagram: Use Case (team status) • Transitions: NotStarted → InProgress → Completed; any state → Dropped (note required).

```mermaid
stateDiagram-v2
    [*] --> NotStarted
    NotStarted --> InProgress : work started
    InProgress --> Completed : completed
    NotStarted --> Dropped : note required
    InProgress --> Dropped : note required
    Completed --> Dropped : note required
    Completed --> [*]
    Dropped --> [*]
```

*Figure 58 – State Machine Diagram: Use Case (team status)*

Figure 59 – State Machine Diagram: Carry-over • Transitions: Pending → Scheduled (team scheduled in Council 2) → Resolved or Failed (Council 2 decision).

```mermaid
stateDiagram-v2
    [*] --> Pending
    Pending --> Scheduled : team scheduled in Council 2
    Scheduled --> Resolved : Council 2 decision
    Scheduled --> Failed : Council 2 decision
    Resolved --> [*]
    Failed --> [*]
```

*Figure 59 – State Machine Diagram: Carry-over*

### 3.13 Activity Diagrams

Activity diagrams with swimlanes describe the main business flows; each demo workflow of the team is also traced to one of these flows.

Figure 60 – Activity Diagram: Common Procedure of a Milestone • Swimlanes: Program Manager, Lecturer, Student Leader, Platform, Council, Supervisor. • Flow: Configure milestone → register availability → schedule and publish → upload and finalize → seal at LockAt → record judgments → lock and reveal → resolve conflicts → decide, approve and publish → follow-up or transfer.

```mermaid
flowchart TB
    subgraph PM["Program Manager"]
        P1["Configure milestone"]
        P2["Generate and publish schedule"]
        P6["Transfer failed items<br/>to Council 2"]
    end
    subgraph Lec["Lecturer"]
        L1["Register availability"]
    end
    subgraph Stu["Student Leader"]
        S1["Register team availability"]
        S2["Upload and finalize evidence"]
    end
    subgraph Plat["Platform"]
        T1["Seal evidence at LockAt"]
        T2["Lock and reveal"]
        T3["Run TRI-2"]
    end
    subgraph Cou["Council"]
        C1["Record judgments"]
        C2["Resolve conflicts"]
        C3["Decide, approve and publish"]
    end
    subgraph Sup["Supervisor"]
        V1["Verify revision follow-up"]
    end

    P1 --> L1
    P1 --> S1
    L1 --> P2
    S1 --> P2
    P2 --> S2 --> T1 --> C1 --> T2 --> T3 --> C2 --> C3
    C3 -->|PassWithRevisions| V1
    C3 -->|RetakeDefense2| P6
```

*Figure 60 – Activity Diagram: Common Procedure of a Milestone*

Figure 61 – Activity Diagram: Scheduling • Swimlanes: Program Manager, Lecturer, Student Leader, Platform. • Flow: Generate slots → open registration → lecturers and leaders register → close registration → run solver → infeasible? (explain, adjust, rerun or form manually) → apply → room assignment (optional) → publish → submission window opens.

```mermaid
flowchart TB
    subgraph PM["Program Manager"]
        P1["Generate slots"]
        P2["Open registration"]
        P3["Close registration"]
        P4["Run solver"]
        P5["Adjust and rerun,<br/>or form councils manually"]
        P6["Apply schedule"]
        P7["Run room assignment<br/>(optional)"]
        P8["Publish schedule"]
    end
    subgraph Lec["Lecturer"]
        L1["Register availability"]
    end
    subgraph Stu["Student Leader"]
        S1["Register team availability"]
    end
    subgraph Plat["Platform"]
        T1{"Infeasible?"}
        T2["Explain unscheduled teams<br/>and conflicts"]
        T3["Submission window opens"]
    end

    P1 --> P2
    P2 --> L1
    P2 --> S1
    L1 --> P3
    S1 --> P3
    P3 --> P4 --> T1
    T1 -->|yes| T2 --> P5 --> P4
    T1 -->|no| P6 --> P7 --> P8 --> T3
```

*Figure 61 – Activity Diagram: Scheduling*

Figure 62 – Activity Diagram: Evidence Submission and Sealing • Swimlanes: Student Leader, Platform, GitHub. • Flow: Register repository → upload tagged documents → finalize (warning on missing tags) → unfinalize if needed → LockAt → seal (incomplete if documents missing) → capture commit → snapshot and dossier.

```mermaid
flowchart TB
    subgraph Stu["Student Leader"]
        S1["Register repository"]
        S2["Upload tagged documents"]
        S3["Finalize<br/>(warning on missing tags)"]
        S4["Unfinalize if needed"]
    end
    subgraph Plat["Platform"]
        T1["LockAt reached"]
        T2["Seal submission<br/>(incomplete if documents<br/>are missing)"]
        T3["Take analytics snapshot<br/>and generate dossier"]
    end
    subgraph GH["GitHub"]
        G1["Capture commit SHA"]
    end

    S1 --> S2 --> S3
    S3 --> S4 --> S2
    S3 --> T1
    S4 --> T1
    T1 --> T2 --> G1 --> T3
```

*Figure 62 – Activity Diagram: Evidence Submission and Sealing*

Figure 63 – Activity Diagram: Council Session with Blind-then-Reveal • Swimlanes: Chair, Reviewer, Secretary, Platform. • Flow: Open session → attendance → demo and defects → External judgments and minutes → lock → reveal Industry → TRI-2 → resolve conflicts → (defense: scoring) → close session.

```mermaid
flowchart TB
    subgraph Chair
        A1["Open session"]
        A2["Lock judgments"]
        A3["Resolve conflicts"]
        A4["Close session"]
    end
    subgraph Reviewer
        B1["Record attendance"]
        B2["Watch demo,<br/>record defects"]
        B3["Enter External judgments"]
    end
    subgraph Secretary
        C1["Write minutes"]
    end
    subgraph Platform
        D1["Reveal Industry observations"]
        D2["Run TRI-2"]
        D3["Open defense scoring<br/>(defense milestones only)"]
    end

    A1 --> B1 --> B2 --> B3
    B3 --> C1
    C1 --> A2
    A2 --> D1 --> D2 --> A3
    A3 --> D3 --> A4
    A3 -->|advisory milestone| A4
```

*Figure 63 – Activity Diagram: Council Session with Blind-then-Reveal*

[Diagram placeholder – to be drawn] Figure 64 – Activity Diagram: Decision, Approval and Publication • Swimlanes: Chair, Council Members, Platform, Student. • Flow: Draft decision → validate (pending or conflict claims, outcome ceiling, notes) → send for approval → all approve? (no: reject clears signatures, back to draft) → publish → generate minutes, revision sheet or score sheet → notify team → students view results.

*Figure 64 – Activity Diagram: Decision, Approval and Publication*

[Diagram placeholder – to be drawn] Figure 65 – Activity Diagram: Revision Follow-up and Transfer to Council 2 • Swimlanes: Student Leader, Reviewer or Supervisor, Platform, Program Manager. • Flow: Respond to action items → verify or reject → due date reached → all mandatory verified? (yes: Completed; no: Failed, effective outcome Redo) → RetakeDefense2 items → Program Manager transfers to Council 2 → schedule → Council 2 decision resolves items.

*Figure 65 – Activity Diagram: Revision Follow-up and Transfer to Council 2*

### 3.14 Logical ERD (Mermaid source)

This subsection holds the logical ERD as Mermaid source so that every diagram of the
document is versioned in the repository. It is the same schema as Section 2.1 and the
same 70 tables as Section 2.3, regrouped per detailed-design module (Sections 3.1 to
3.11) instead of the five conceptual clusters of Section 2.1; a schema change must be
applied in both places. Each diagram shows only the relationships whose two ends are
in the same module; the sentence under each diagram names the foreign keys that leave
the module. Every table appears in exactly one diagram.

#### 3.14.1 Authentication & User Administration

```mermaid
erDiagram
    Users ||--o{ UserRoles : "User"
    Roles ||--o{ UserRoles : "Role"
    Users ||--|| Students : "User"
    Users ||--|| Lecturers : "User"
    Users ||--o{ RefreshTokens : "User"
    RefreshTokens ||--o{ RefreshTokens : "ReplacedByToken"
    Users ||--o{ PasswordResetTokens : "User"
    Users ||--o{ Notifications : "User"
    Users ||--o{ PrivacyNoticeVersions : "PublishedByUser"
    Users ||--o{ PrivacyNoticeVersions : "WithdrawnByUser"
    Users ||--o{ PrivacyNoticeAcknowledgements : "User"
    PrivacyNoticeVersions ||--o{ PrivacyNoticeAcknowledgements : "NoticeVersion"
    AuditLogs {
    }
    SystemSettings {
    }
```

No foreign key leaves this module. Users, Students and Lecturers are the targets of
almost every other module instead; AuditLogs holds no foreign key on purpose
(Section 2.3, table 66) and SystemSettings none at all.

*Figure 66 – Logical ERD per module: Authentication & User Administration*

#### 3.14.2 Academic Setup & Milestone Chain

```mermaid
erDiagram
    Terms ||--o{ ImportBatches : "Term"
    Terms ||--o{ Teams : "Term"
    ImportBatches ||--o{ Teams : "ImportBatch"
    Teams ||--o{ TeamMembers : "Team"
    Teams ||--o{ TeamSupervisors : "Team"
    Terms ||--o{ AssessmentRounds : "Term"
    AssessmentRounds ||--o{ AssessmentRounds : "SourceRound"
    AssessmentRounds ||--o{ RoundCouncilRoles : "Round"
    AssessmentRounds ||--o{ RoundRequiredArtifactTypes : "Round"
    ArtifactTypes ||--o{ RoundRequiredArtifactTypes : "ArtifactTypeCode"
    Terms ||--o{ OgaComponents : "Term"
    Terms ||--o{ TermClones : "SourceTerm"
    Terms ||--o{ TermClones : "TargetTerm"
```

Foreign keys leaving the module: AssessmentRounds.FrameworkId → AssessmentFrameworks
(3.4, empty only for SecondDefense); TeamMembers.StudentId → Students,
TeamSupervisors.LecturerId → Lecturers, ImportBatches.ImportedByUserId → Users and
TermClones.ClonedByUserId → Users (3.1). ArtifactTypes is also the target of
SubmissionArtifacts.ArtifactTypeCode (3.6).

*Figure 67 – Logical ERD per module: Academic Setup & Milestone Chain*

#### 3.14.3 Scope & Traceability

```mermaid
erDiagram
    RegistrationFormVersions ||--o{ RegistrationFormChanges : "FormVersion"
    RegistrationFormVersions ||--o{ RegisteredFeatures : "FormVersion"
    RegisteredFeatures ||--o{ UseCases : "Feature"
    DemoWorkflows ||--o{ DemoWorkflowUseCases : "Workflow"
    UseCases ||--o{ DemoWorkflowUseCases : "UseCase"
```

Foreign keys leaving the module: RegistrationFormVersions.TeamId, UseCases.TeamId and
DemoWorkflows.TeamId → Teams (3.2); RegistrationFormVersions.ApprovedByLecturerId →
Lecturers and DemoWorkflows.PresenterStudentId → Students (3.1);
RegistrationFormChanges.ReasonActionItemId → ActionItems (3.10); UseCases.AiRunId →
AiAssessmentRuns (3.8).

*Figure 68 – Logical ERD per module: Scope & Traceability*

#### 3.14.4 Assessment Framework

```mermaid
erDiagram
    AssessmentFrameworks ||--o{ AssessmentFrameworks : "SupersedesFramework"
    AssessmentFrameworks ||--o{ ClaimDefinitions : "Framework"
    ClaimDefinitions ||--o{ ClaimSources : "ClaimDefinition"
    ClaimDefinitions ||--o{ ClaimStandardRefs : "ClaimDefinition"
    AssessmentFrameworks ||--o{ ScoreComponents : "Framework"
```

Foreign keys leaving the module: AssessmentFrameworks.CreatedByUserId and
.PublishedByUserId → Users (3.1). The module is read by many others:
AssessmentRounds.FrameworkId (3.2), MilestoneDecisions.FrameworkId (3.10),
ClaimDefinitionId from ClaimObservations (3.7), AiClaimResults and AiFindings (3.8),
ClaimResults and ActionItems (3.10), and ScoreComponentId from DefenseScores (3.7)
and DefenseScoreAggregates (3.10).

*Figure 69 – Logical ERD per module: Assessment Framework*

#### 3.14.5 Scheduling

```mermaid
erDiagram
    TimeSlots ||--o{ LecturerAvailabilities : "TimeSlot"
    TimeSlots ||--o{ TeamAvailabilities : "TimeSlot"
    ScheduleRuns ||--o{ Councils : "ScheduleRun"
    Councils ||--o{ CouncilMembers : "Council"
    Councils ||--o{ CouncilSlots : "Council"
    TimeSlots ||--o{ CouncilSlots : "TimeSlot"
    Rooms ||--o{ CouncilSlots : "Room"
    DailySlotTemplates {
    }
```

Foreign keys leaving the module: TimeSlots.RoundId, ScheduleRuns.RoundId and
Councils.RoundId → AssessmentRounds, TeamAvailabilities.TeamId → Teams (3.2);
LecturerAvailabilities.LecturerId and CouncilMembers.LecturerId → Lecturers,
TeamAvailabilities.RegisteredByStudentId → Students, ScheduleRuns.TriggeredByUserId →
Users (3.1). CouncilSlots is the target of ReviewSessions.CouncilSlotId (3.7).
DailySlotTemplates holds no foreign key.

*Figure 70 – Logical ERD per module: Scheduling*

#### 3.14.6 Evidence Management

```mermaid
erDiagram
    Submissions ||--o{ SubmissionArtifacts : "Submission"
    TeamRepositories {
    }
```

Foreign keys leaving the module: Submissions.TeamId and TeamRepositories.TeamId →
Teams, Submissions.RoundId → AssessmentRounds, SubmissionArtifacts.ArtifactTypeCode →
ArtifactTypes (3.2); Submissions.FinalizedByStudentId,
SubmissionArtifacts.UploadedByStudentId and TeamRepositories.RegisteredByStudentId →
Students (3.1). The module is read by AiAssessmentRuns.SubmissionId (3.8),
RepoCommits, RepoPullRequests and AnalyticsSnapshots (3.9), and
ActionItems.ResponseArtifactId (3.10).

*Figure 71 – Logical ERD per module: Evidence Management*

#### 3.14.7 Council Session & Observations

```mermaid
erDiagram
    ReviewSessions ||--o{ AttendanceRecords : "ReviewSession"
    ReviewSessions ||--o{ DemoIssues : "ReviewSession"
    ReviewSessions ||--o{ SessionMinuteEntries : "ReviewSession"
    ReviewSessions ||--o{ DefenseScores : "ReviewSession"
    ClaimObservations {
    }
    ContributionDeclarations {
    }
    OgaScores {
    }
```

Foreign keys leaving the module: ReviewSessions.CouncilSlotId → CouncilSlots (3.5);
ReviewSessions.RoundId, ClaimObservations.RoundId and ContributionDeclarations.RoundId
→ AssessmentRounds, and the TeamId of ReviewSessions, ClaimObservations,
ContributionDeclarations and OgaScores → Teams (3.2);
ClaimObservations.ClaimDefinitionId → ClaimDefinitions and
DefenseScores.ScoreComponentId → ScoreComponents (3.4); DemoIssues.WorkflowId →
DemoWorkflows (3.3); ClaimObservations.AiRunId → AiAssessmentRuns (3.8);
ClaimObservations.SnapshotId → AnalyticsSnapshots (3.9); and the StudentId, LecturerId
and UserId columns of all seven tables → Students, Lecturers and Users (3.1).
OgaScores matches its OgaComponents row (3.2) by ReportNo, without a foreign key.

*Figure 72 – Logical ERD per module: Council Session & Observations*

#### 3.14.8 AI Assessment

```mermaid
erDiagram
    AiAssessmentRuns ||--o{ AiClaimResults : "Run"
    AiAssessmentRuns ||--o{ AiFindings : "Run"
```

Foreign keys leaving the module: AiAssessmentRuns.SubmissionId → Submissions (3.6);
AiClaimResults.ClaimDefinitionId and AiFindings.ClaimDefinitionId → ClaimDefinitions
(3.4); AiAssessmentRuns.TriggeredByUserId and AiFindings.ReviewedByUserId → Users
(3.1). AiAssessmentRuns is also the target of ClaimObservations.AiRunId (3.7) and
UseCases.AiRunId (3.3).

*Figure 73 – Logical ERD per module: AI Assessment*

#### 3.14.9 Analytics Engine

```mermaid
erDiagram
    AnalyticsSnapshots ||--o{ MetricValues : "Snapshot"
    MetricDefinitions ||--o{ MetricValues : "MetricKey"
    RepoCommits {
    }
    RepoPullRequests {
    }
```

Foreign keys leaving the module: the RepositoryId of RepoCommits, RepoPullRequests and
AnalyticsSnapshots → TeamRepositories and AnalyticsSnapshots.SubmissionId →
Submissions (3.6); MetricValues.StudentId → Students (3.1). AnalyticsSnapshots is the
target of ClaimObservations.SnapshotId (3.7).

*Figure 74 – Logical ERD per module: Analytics Engine*

#### 3.14.10 Triangulation & Decision

```mermaid
erDiagram
    MilestoneDecisions ||--o{ DecisionApprovals : "Decision"
    MilestoneDecisions ||--o{ DecisionStudentOutcomes : "Decision"
    MilestoneDecisions ||--o{ ActionItems : "Decision"
    MilestoneDecisions ||--o{ DefenseScoreAggregates : "Decision"
    MilestoneDecisions ||--o{ MilestoneCarryOvers : "SourceDecision"
    MilestoneDecisions ||--o{ MilestoneCarryOvers : "ResolvedByDecision"
    ClaimResults {
    }
```

Foreign keys leaving the module: the TeamId of ClaimResults, MilestoneDecisions and
MilestoneCarryOvers → Teams, ClaimResults.RoundId and MilestoneDecisions.RoundId and
MilestoneCarryOvers.TargetRoundId → AssessmentRounds (3.2);
MilestoneDecisions.FrameworkId → AssessmentFrameworks, ClaimResults.ClaimDefinitionId
and ActionItems.ClaimDefinitionId → ClaimDefinitions,
DefenseScoreAggregates.ScoreComponentId → ScoreComponents (3.4);
ActionItems.ResponseArtifactId → SubmissionArtifacts (3.6); and the StudentId,
LecturerId and UserId columns of all seven tables → Students, Lecturers and Users
(3.1). ActionItems is also the target of RegistrationFormChanges.ReasonActionItemId
(3.3).

*Figure 75 – Logical ERD per module: Triangulation & Decision*

#### 3.14.11 Reporting

```mermaid
erDiagram
    GeneratedReports {
    }
```

The module holds one table, so it has no internal relationship. Foreign keys leaving
the module: GeneratedReports.TeamId → Teams and .RoundId → AssessmentRounds (3.2),
.GeneratedByUserId → Users (3.1).

*Figure 76 – Logical ERD per module: Reporting*
