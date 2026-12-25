![image1.png](media/Report6_Software_User_Guides/image1.png)

**CAPSTONE PROJECT REPORT**

**Report 6 – Software User Guides**

> – Ho Chi Minh, December 2026 –

## Table of Contents

- I. Record of Changes
- II. Release Package & User Guides
  - 1. Deliverable Package
  - 2. Installation Guides
    - 2.1 System Requirements
    - 2.2 Installation Instruction
  - 3. User Manual
    - 3.1 Overview
    - 3.2 Workflow 1: Sign-in and First-time Access
    - 3.3 Workflow 2: Account Administration and System Configuration
    - 3.4 Workflow 3: Term, Milestone Chain and Assessment Framework Setup
    - 3.5 Workflow 4: Availability Registration and Scheduling
    - 3.6 Workflow 5: Team Declarations, Evidence Submission and Sealing
    - 3.7 Workflow 6: Supervisor Review and Internal Judgment
    - 3.8 Workflow 7: Running a Council Session
    - 3.9 Workflow 8: Results, Action Items, Carry-over and Reporting

# I. Record of Changes

| Date | A* M, D | In charge | Change Description |
| --- | --- | --- | --- |
| 07/12/2026 | A | Trương Gia Kiệt | Initial draft (v1.0): deliverable package, system requirements, installation instructions and eleven workflows. |
| 10/12/2026 | M | Trương Gia Kiệt | v1.1. Rewritten on the structure of the faculty template. Installation guide aligned with the current source: demonstration seeder removed from the backend and replaced by the API-driven seed script `tools/seed`; development ports (5173 for the web client, 7209 / 5086 for the API); Node.js 22.12; staging and production environments added. User manual regrouped into eight workflows that follow the real screens of the web client, including the nine tabs of the council session workspace and the four-step scheduling screen. |

\*A - Added M - Modified D - Deleted

# II. Release Package & User Guides

## 1. Deliverable Package

| No. | Deliverable Item | Description |
| --- | --- | --- |
| 1 | Schedule/Task Tracking | Work is tracked on the GitHub Projects board of the repository, where one issue is one function of the work breakdown structure, grouped by iteration. Meetings with the supervisor are held on campus or on Google Meet, and their minutes are committed to the repository (`docs/reviews/`). |
| 2 | Project Backlog | The product backlog contains the 98 functions of the 12 modules specified in Report 3 (AUTH, USR, ACD, REG, FWK, SCH, EVD, OBS, ANL, AI, TRI, RPT), each with its acceptance criteria. It is managed as GitHub Issues on the project board. |
| 3 | Source Codes | One monorepo on GitHub: `https://github.com/Le-Giang-3003/tri-assess`.<br>● Backend (`backend/`): ASP.NET Core (.NET 8) solution `TriAssess.slnx` with four layers — Domain, Application, Infrastructure, Api — and two test projects.<br>● Frontend (`frontend/`): React 18 + TypeScript single-page application built with Vite, organised per module under `src/features`.<br>● Tools (`tools/seed/`): script that builds a demonstration data set through the public API. |
| 4 | Database Script(s) | The database is Microsoft SQL Server. The schema (71 tables) is created by the Entity Framework Core migrations in `backend/src/TriAssess.Infrastructure/Persistence/Migrations` (`InitMigration` and `UseCaseAndObservationProvenanceForeignKeys`). The API applies every pending migration at startup and seeds the reference data (metric definitions, system setting catalogue, the three assessment frameworks of the term and the first administrator), so no script has to be run by hand. |
| 5 | Final Report Document | Reports 1–7 are written in Markdown in `docs/reports/` and exported to Word (`.docx`) for submission. |
| 6 | Test Cases Document | 1,518 automated tests (1,175 unit tests and 343 integration tests) in `backend/tests/`, plus the manual test plans in `docs/plans/`: the Postman plan (222 requests for 217 API actions) and the ApiDog plan (1,394 test cases covering the 12 modules), with importable collections. |
| 7 | Issues List | Defects and open issues are managed as GitHub Issues. The open backend issues and the configuration values still awaiting a decision from the supervisor are listed in `docs/plans/be-open-issues.md`. |
| 8 | API Reference | REST API contract in `docs/api/`: the common response envelope, error codes and authorization rules, then one document per module with the request, response and specific error codes of every endpoint. |
| 9 | Slide | Presentation slides for the final defense. |

_Table 6.1: Deliverable Package_

## 2. Installation Guides

TriAssess is a web application made of three parts: a REST API (ASP.NET Core), a single-page web client (React) and a relational database (SQL Server). End users only need a web browser. The requirements below concern the machines that build and run the system.

### 2.1 System Requirements

#### _2.1.1 Hardware Requirements_

| | **Minimum** | **Recommended** |
| --- | --- | --- |
| CPU | Dual-core 2.0 GHz, 64-bit | Quad-core 2.5 GHz or higher |
| RAM | 8 GB | 16 GB or higher |
| Storage | 10 GB free (SDK, Node modules, SQL Server, uploaded evidence) | 20 GB free on SSD |
| Screen | 1366 × 768 | 1920 × 1080 (the council session workspace and the schedule grid are designed for 1440 px and wider) |
| Network | Wi-Fi or LAN, 5 Mbps | Wi-Fi or LAN, 20 Mbps; a stable connection for the whole 45-minute council session |

_Table 6.2.1: Hardware Requirements_

#### _2.1.2 Software Requirements_

| | **Name/Version** | **Description** |
| --- | --- | --- |
| Operating System | Windows 10/11 (development); Windows Server or Linux supported by .NET 8 (hosting) | OS for PC and server |
| Browser | Chrome / Edge / Firefox (latest version) | Browser for the web application |
| .NET SDK | .NET 8 SDK (the solution targets `net8.0`, C# 12) | Runtime and build tool of the backend |
| Node.js Runtime | Node.js 22.12.0 or higher, with npm | Build and development server of the frontend |
| Database | SQL Server 2019 or higher; SQL Server Express LocalDB is enough for a development machine | Database for storing data |
| Database tool | SQL Server Management Studio (optional) | Inspect the database |
| IDEs | Visual Studio 2022, Visual Studio Code, JetBrains Rider | Code editors |
| Version Control | Git, GitHub | Source control |
| External services (optional) | Google OAuth client, SMTP server, GitHub personal access token, LLM API key | Each is optional: an unconfigured service disables one feature without blocking the others |
| Deployment Servers | MonsterASP.NET (API + SQL Server), Vercel (web client) | Production: `https://triassess.id.vn` and `https://api.triassess.id.vn`. Staging: `https://staging.triassess.id.vn` and `https://api-staging.triassess.id.vn` |

_Table 6.2.1: Software Requirements_

### 2.2 Installation Instruction

#### _2.2.1 Backend Setup_

- Step 1: Download & Install Git, the .NET 8 SDK and SQL Server (or SQL Server Express LocalDB).

- Step 2: Move to the folder you would like to store the code.
  - Right click on the folder, choose "Open in Terminal" and enter the command line: `git clone https://github.com/Le-Giang-3003/tri-assess.git`.

![](media/Report6_Software_User_Guides/fig-6.2.1.png)

_Figure 6.2.1: Backend – clone the repository_

- Step 3: Create the local configuration file. Go to `backend/src/TriAssess.Api` and copy the example file:
  - `copy appsettings.Example.json appsettings.Development.json`
  - Open `appsettings.Development.json` and fill in every value still written between `<...>`:

| Setting | Value |
| --- | --- |
| `ConnectionStrings:Default` | Connection string of SQL Server. The default value points at LocalDB and needs no change on a Windows development machine. |
| `Jwt:SigningKey` | A random string of at least 32 characters. |
| `Seed:FirstAdminEmail` | Email of the first administrator — the only account the system creates by itself (there is no self-registration). |
| `Seed:FirstAdminPassword` | Password of the first administrator (at least 10 characters with letters and digits). Required when Google sign-in is not configured, and also used as the common password of the demonstration accounts. |
| `Google:ClientId`, `Google:ClientSecret` | OAuth client of type *Web application* from Google Cloud Console (optional). |
| `Frontend:BaseUrl` | `http://localhost:5173`. CORS, the Google callback allow-list and the password-reset link are all derived from this one value. |

  The file `appsettings.Development.json` is ignored by Git; secrets must never be written into the shared `appsettings.json`.

![](media/Report6_Software_User_Guides/fig-6.2.2.png)

_Figure 6.2.2: Backend – appsettings.Development.json_

- Step 4: Open the solution `backend/TriAssess.slnx` in Visual Studio / Rider, or open the `backend` folder in Visual Studio Code.

- Step 5: Run the API with the `https` profile (press F5 in the IDE, or run `dotnet run --project src/TriAssess.Api --launch-profile https` from the `backend` folder). On the first run the API creates the database, applies the migrations, seeds the reference data and the first administrator, and starts the background jobs. The API listens on `https://localhost:7209` and `http://localhost:5086`.

![](media/Report6_Software_User_Guides/fig-6.2.3.png)

_Figure 6.2.3: Backend – API started_

- Step 6: Go to Swagger at `https://localhost:7209/swagger` to see the API of the 12 modules.

![](media/Report6_Software_User_Guides/fig-6.2.4.png)

_Figure 6.2.4: Backend – Swagger UI_

- Step 7 (optional): Load the demonstration data set. With an empty database and the API running, run `node tools/seed/seed.mjs` from the repository root (requires `sqlcmd`). The script calls the API as real users would and creates the term `FA26`, four published frameworks, the five-milestone chain, eight lecturers (`gv01…gv08@fpt.edu.vn`), the program manager (`pm@fpt.edu.vn`) and four teams (`FA26SE101…104`) stopped at four different points of the process. All seeded accounts use the password `Seed:FirstAdminPassword`.

![](media/Report6_Software_User_Guides/fig-6.2.5.png)

_Figure 6.2.5: Backend – output of the seed script_

#### _2.2.2 Frontend Setup_

- Step 1: Download & Install Visual Studio Code (or another IDE) and Node.js 22.12 or higher.

- Step 2: Go to the `frontend` folder of the cloned repository, right click at a blank space, choose "Open in Terminal", enter `code .` and press Enter.

- Step 3: Create the environment file: `copy .env.example .env.local`, then fill in:
  - `VITE_API_BASE_URL` = `https://localhost:7209/api/v1` (the address the API printed in step 5 of 2.2.1).
  - `VITE_GOOGLE_CLIENT_ID` = the OAuth client ID (a public value; the client secret never goes here).

![](media/Report6_Software_User_Guides/fig-6.2.6.png)

_Figure 6.2.6: Front-end – .env.local_

- Step 4: To install the library packages (`node_modules`), enter the command line `npm ci`.

- Step 5: Run the command line `npm run dev` to run the frontend at `http://localhost:5173/`. The port is fixed: the backend allows only this origin for CORS and for the Google callback.

![](media/Report6_Software_User_Guides/fig-6.2.7.png)

_Figure 6.2.7: Front-end – development server started_

- Step 6: Open `http://localhost:5173/` and sign in with the first administrator account.

> If the browser refuses the development certificate of the API, run `dotnet dev-certs https --trust` once.

#### _2.2.3 Deployment_

| Environment | Git branch | Web client | API | Database |
| --- | --- | --- | --- | --- |
| Production | `main` | `https://triassess.id.vn` (Vercel, deployed on push) | `https://api.triassess.id.vn` (MonsterASP, deployed manually from GitHub Actions) | `triassess-prod` |
| Staging | `develop` | `https://staging.triassess.id.vn` (Vercel, deployed on push) | `https://api-staging.triassess.id.vn` (MonsterASP, deployed on push) | `triassess-staging` |

The two environments share no database, signing key or file storage. Environment configuration is supplied as environment variables of the hosting site, never committed to Git. The full runbook is in `docs/ops/deployment.md`.

_Table 6.2.2: Deployment environments_

## 3. User Manual

### 3.1 Overview

**TriAssess** is a web platform that supports the assessment of Software Engineering capstone projects at FPT University. It does not replace the academic process and decides nothing by itself: it collects the evidence a milestone needs, shows where that evidence agrees or disagrees, and records the decision that people make. Every requirement checked at a milestone is a **claim**, verified against up to three independent **pillars**: **Internal** (the supervisor), **External** (the council) and **Industry** (repository analytics and AI consistency checks).

- **Term and Milestone Chain Configuration**: Each term declares its own chain of milestones — Review 1, Review 2, Council 1.1, Council 1.2 and Council 2 in Fall 2026 — with its criteria, council composition, required documents and deadlines, cloned from a previous term when needed.
- **Versioned Assessment Frameworks**: The program manager authors claims, sources, thresholds, outcome ceilings and score components; a published framework is read-only, and every decision records the version it used.
- **Registration and Scope Control**: Versioned registration forms with a record of changes, a use case register, demonstration workflows, a contribution table and a traceability matrix from feature to demonstration result.
- **Automatic Scheduling**: Lecturers and teams register their availability; the scheduler places teams and councils under the conflict-of-interest rules, then rooms are assigned and the schedule is published.
- **Evidence Submission and Sealing**: Teams upload documents per required tag; at the deadline the platform seals the evidence set and records the assessed commit, so nothing can be changed afterwards.
- **Repository Analytics and AI Checks**: Commits per week and per member against the declared contribution, and AI document-to-code consistency findings that people confirm or dismiss.
- **Council Session Workspace**: Attendance, demonstration, judgments, measurements, concurrent minutes, triangulation matrix, scoring, AI advisory and decision on one page.
- **Triangulation and Decision Support**: Each claim is shown as pending, single source, consistent, conflict or resolved, with a pass/fail verdict against its threshold; the platform suggests the outcome and the council may choose it or a worse one, never a better one.
- **Results, Action Items and Notifications**: Published results per team and per student, action items with responses and verification, carry-over to Council 2, in-app notifications and exports.

##### **User Roles:**

- **Admin**: Technical administration — accounts and roles, imports, document tags, slot templates, system settings, the data-processing notice, permission report and audit log.
- **Program Manager**: Academic configuration — terms, process-score (OGA) components, teams, milestone chain, assessment frameworks, scheduling, progress monitoring, carry-over and research export.
- **Lecturer**: Declares availability. Depending on the **assignment**, a lecturer works as **Supervisor** of a team, or as **Chair**, **Reviewer** or **Secretary** of a council session.
- **Student**: Member of a team. The **team leader** writes the team's declarations and submits evidence; the other members read them.

Permission is checked in two layers on every operation: the **account role** decides which area of the application a person may enter, and the **assignment** decides which team, milestone and council role that person works with. A lecturer never sits on the council of a team they supervise.

The sidebar is organised by area: **Admin**, **Program Manager**, **Giảng viên** (Lecturer) and **Nhóm của tôi** (My team). Everyone also has Home, My account and Notifications.

### 3.2 Workflow 1: Sign-in and First-time Access

This workflow applies to every user: obtaining a session, acknowledging the data-processing notice and reaching the area of one's role. Accounts are never created from the sign-in screen; they come from the first-administrator seed or from an import.

##### **Steps**

1. **Sign in.** Open the web application and choose **Sign in with Google** with the university account, or enter the email and password.

![](media/Report6_Software_User_Guides/fig-6.3.1.png)

_Figure 6.3.1_

2. **Acknowledge the data-processing notice.** On the first sign-in — and whenever a new version is published — the system opens the notice. Every other screen is refused until it is acknowledged.

![](media/Report6_Software_User_Guides/fig-6.3.2.png)

_Figure 6.3.2_

The system then opens the Home screen, whose content depends on the role: the milestone chain of the term and the work waiting for this person.

![](media/Report6_Software_User_Guides/fig-6.3.3.png)

_Figure 6.3.3_

3. **Manage the account.** Open **My account** to change the password, declare the GitHub username (students) and see which notice version was acknowledged.

![](media/Report6_Software_User_Guides/fig-6.3.4.png)

_Figure 6.3.4_

4. **Reset a forgotten password.** On the sign-in screen choose **Forgot password**; the link sent by email is valid for 30 minutes and can be used once.

> Repeated failed sign-in attempts lock the account temporarily. Opening a screen the role does not allow shows which role the screen belongs to instead of an empty page.

### 3.3 Workflow 2: Account Administration and System Configuration

The administrator brings lecturers, teams and students into the system, assigns account roles, prepares the catalogues used by milestones, and checks that nobody holds a combination of assignments that would compromise an assessment.

##### **Steps**

1. **Import lecturers, then teams and students.** Open **Import**, download the template, fill it in and upload the lecturer list first, then the team and student list. The result lists every accepted and rejected row with the reason per row; a row that already exists is not duplicated.

![](media/Report6_Software_User_Guides/fig-6.3.5.png)

_Figure 6.3.5_

2. **Manage users and roles.** Open **Người dùng & role** (Users & roles) to search accounts by name, email, role or status.

![](media/Report6_Software_User_Guides/fig-6.3.6.png)

_Figure 6.3.6_

Open one user to grant or withdraw the Admin or Program Manager role, deactivate the account, or remove a GitHub username claimed by the wrong person. Deactivation shows the assignments the account still holds.

3. **Prepare the catalogues.** Open **Tag tài liệu & khuôn slot** (Document tags & slot templates) to declare the document tags milestones may require and the time templates of council slots.

![](media/Report6_Software_User_Guides/fig-6.3.7.png)

_Figure 6.3.7_

4. **Configure the system.** Open **Cài đặt hệ thống** (System settings) to publish a new version of the data-processing notice, see who has not acknowledged it, switch the AI assessment on or off per term, and edit the system setting catalogue.

![](media/Report6_Software_User_Guides/fig-6.3.8.png)

_Figure 6.3.8_

5. **Check the permissions.** Open **Báo cáo phân quyền** (Permission report) and request the report: who holds which role and assignment, and which combinations conflict — for example a supervisor sitting on the council of their own team. The report is produced in the background and offered as a file.

![](media/Report6_Software_User_Guides/fig-6.3.9.png)

_Figure 6.3.9_

6. **Review the audit log.** Open **Audit log** to see who changed what and when, with the old and new values. One query covers at most 31 days.

![](media/Report6_Software_User_Guides/fig-6.3.10.png)

_Figure 6.3.10_

### 3.4 Workflow 3: Term, Milestone Chain and Assessment Framework Setup

The program manager declares the term, prepares the teams, builds the milestone chain and publishes the assessment framework that each milestone uses.

##### **Steps**

1. **Create the term.** Open **Kỳ học & OGA** (Terms & OGA), create the term with its dates and the baseline deadline of the registration forms, and declare the seven process-score (OGA) components.

![](media/Report6_Software_User_Guides/fig-6.3.11.png)

_Figure 6.3.11_

2. **Review the teams.** Open **Nhóm** (Teams). Teams without a leader or without a supervisor are highlighted. Open a team to assign its supervisors (at most two) and set the baseline of the approved registration version.

![](media/Report6_Software_User_Guides/fig-6.3.12.png)

_Figure 6.3.12_

3. **Author the assessment framework.** Open **Khung đánh giá** (Assessment frameworks) to see the frameworks per milestone type and their status (Draft, Published).

Open a framework to edit its claims — key, statement, outcome ceiling, sources per pillar and threshold — and, for a defense milestone, the score matrix with its components and weights.

![](media/Report6_Software_User_Guides/fig-6.3.13.png)

_Figure 6.3.13_

4. **Publish the framework.** The **Publish** section lists everything still blocking publication. A published framework is read-only forever; changing the criteria means creating a new version. The criteria history screen shows the difference between versions.

5. **Build the milestone chain.** Open **Chuỗi mốc** (Milestone chain) to create the milestones of the term or clone the chain of a previous term. The chain shows each milestone with its state and, for Council 2, its source milestone.

![](media/Report6_Software_User_Guides/fig-6.3.14.png)

_Figure 6.3.14_

6. **Configure a milestone.** Open a milestone to set its configuration (framework version, deadlines, slot length), its council composition and its required documents.

7. **Move the milestone through its lifecycle.** In **Vòng đời** (Lifecycle), move the milestone along Draft → Slot registration → Scheduling → Submission → Reviewing → Closed. Each transition is checked first, and every check reports Passed, Failed (blocks), Warning (does not block) or Deferred.

![](media/Report6_Software_User_Guides/fig-6.3.15.png)

_Figure 6.3.15_

### 3.5 Workflow 4: Availability Registration and Scheduling

Lecturers and teams declare when they are available; the program manager generates the slots, runs the scheduler, assigns the rooms and publishes the schedule.

##### **Steps**

1. **Lecturers declare availability.** While the milestone is in Slot registration, each lecturer opens **Lịch của tôi** (My schedule) → availability and marks the slots they can attend on the grid.

![](media/Report6_Software_User_Guides/fig-6.3.16.png)

_Figure 6.3.16_

2. **Teams declare availability.** The team leader opens **Lịch rảnh nhóm** (Team availability) and selects the number of slots the milestone requires.

![](media/Report6_Software_User_Guides/fig-6.3.17.png)

_Figure 6.3.17_

3. **Run the scheduling.** The program manager opens **Xếp lịch** (Scheduling). The screen shows four steps — **Slot**, **Xếp nhóm** (Place teams), **Gán phòng** (Assign rooms), **Công bố** (Publish) — and the next action. Generate the slots, then run the team placement with the chosen preferences (balance the load of lecturers, consecutive slots, fewer days, etc.). Several runs can be compared before one is applied.

![](media/Report6_Software_User_Guides/fig-6.3.18.png)

_Figure 6.3.18_

4. **Assign rooms and correct the grid.** Assign rooms to the council slots (rooms are managed on the same screen), then correct the schedule grid by hand where needed. Every change is checked against the same constraints, and the conflict section lists any permission conflicts.

![](media/Report6_Software_User_Guides/fig-6.3.19.png)

_Figure 6.3.19_

5. **Publish the schedule.** Choose **Công bố lịch** (Publish schedule). Everyone scheduled is notified and sees the session in **Lịch của tôi**, with their council role.

### 3.6 Workflow 5: Team Declarations, Evidence Submission and Sealing

The student team fixes the scope of its project, declares its use cases, demonstration workflows and contributions, registers its repository, then submits the documents a milestone requires. Only the leader writes; other members see the same screens in read-only mode.

##### **Steps**

1. **Write the registration form.** Open **Phiếu đăng ký** (Registration form), create a version with its record of changes and submit it to the supervisor. Each change line can be linked to the action item that caused it.

![](media/Report6_Software_User_Guides/fig-6.3.20.png)

_Figure 6.3.20_

2. **Declare the use cases, workflows and contributions.** Open **Use case & demo**: fill the **Sổ use case** (use case register), choose the **Demo workflow** list and fill the **Bảng đóng góp** (contribution table), whose percentages must total 100%.

![](media/Report6_Software_User_Guides/fig-6.3.21.png)

_Figure 6.3.21_

3. **Register the repository.** Open **Repository GitHub** and declare the team repository; the system verifies that it can read it. Each student also declares their GitHub username in **My account**, otherwise their commits cannot be attributed.

4. **Maintain the traceability matrix.** Open **Ma trận truy vết** (Traceability matrix) to link feature → use case → demonstration workflow → demonstration result, and export it to Excel.

![](media/Report6_Software_User_Guides/fig-6.3.22.png)

_Figure 6.3.22_

5. **Upload the evidence.** Open **Minh chứng** (Evidence), choose the milestone, see which required tags are still missing and upload a file per tag (up to 50 MB; the type is checked against the file content, not its name).

![](media/Report6_Software_User_Guides/fig-6.3.23.png)

_Figure 6.3.23_

6. **Finalize and seal.** Choose finalize and confirm; this cannot be undone. At the deadline the platform seals the evidence set of every team — finalized or not — and records the commit at the head of the default branch. A set with missing documents is still sealed and flagged as incomplete.

7. **Follow the contribution analytics.** Open **Phân tích đóng góp** (Contribution analytics) to see commits per week and per member next to the contribution declared by the team.

### 3.7 Workflow 6: Supervisor Review and Internal Judgment

The supervisor approves the team's declarations and records the Internal pillar before the submission is sealed. After sealing, their own judgments become read-only: nobody may adjust their pillar after the other pillars appear.

##### **Steps**

1. **Open the supervised teams.** Open **Nhóm hướng dẫn** (Supervised teams) to see each team with its early warnings: low repository activity, unattributed commits, missing documents, per-student conditions not met.

![](media/Report6_Software_User_Guides/fig-6.3.24.png)

_Figure 6.3.24_

2. **Approve the registration form and declarations.** From the team card, open the registration form to approve the submitted version or return it with comments, then confirm the use case register and the contribution table.

3. **Record the Internal judgments.** Open the internal screen of the team. In **Nhận định** (Judgments), record a judgment with a note on each manually judged claim; a countdown to the sealing deadline is shown.

![](media/Report6_Software_User_Guides/fig-6.3.25.png)

_Figure 6.3.25_

4. **Enter the process scores and per-student conditions.** In **Điểm OGA**, enter the process scores of the reports; in **Điều kiện cá nhân** (Individual conditions), review the conditions of each student.

5. **Run the AI checks.** On the team's evidence screen, choose **Chạy AI** (Run AI) to start the document-to-code consistency checks, then confirm or dismiss each finding with a reason.

![](media/Report6_Software_User_Guides/fig-6.3.26.png)

_Figure 6.3.26_

6. **Consult the analytics.** The supervisor sees the contribution analytics of their teams all term as formative feedback.

![](media/Report6_Software_User_Guides/fig-6.3.27.png)

_Figure 6.3.27_

### 3.8 Workflow 7: Running a Council Session

The chair, reviewers and secretary conduct the whole session on one page. Before the chair locks the judgments, the Industry pillar is hidden from the council; after the lock, every change keeps the initial value and requires a note.

##### **Steps**

1. **Open my sessions.** Open **Lịch của tôi** to see the sessions of the lecturer and their council role in each.

![](media/Report6_Software_User_Guides/fig-6.3.28.png)

_Figure 6.3.28_

2. **Read the evidence dossier.** Before the session, open the dossier: the sealed documents, declarations and repository commit of the team.

![](media/Report6_Software_User_Guides/fig-6.3.29.png)

_Figure 6.3.29_

3. **Open the session.** In the session workspace the sticky bar shows the session status, the slot countdown and the lifecycle actions (open, lock, close). Where the milestone declares a Chair, only the Chair opens, locks and closes the session.

4. **Record attendance.** Tab **Điểm danh** (Attendance): mark each student present or absent with a reason.

![](media/Report6_Software_User_Guides/fig-6.3.30.png)

_Figure 6.3.30_

5. **Record the demonstration and defects.** Tab **Demo**: record the result of each frozen demonstration workflow and log the defects found with their severity.

![](media/Report6_Software_User_Guides/fig-6.3.31.png)

_Figure 6.3.31_

6. **Record the External judgments.** Tab **Nhận định** (Judgments): each member records a judgment with a note on every manually judged claim.

![](media/Report6_Software_User_Guides/fig-6.3.32.png)

_Figure 6.3.32_

7. **Write the minutes.** Tab **Biên bản** (Minutes): several members write at the same time; every line carries its author.

8. **Lock the judgments.** The chair chooses lock and confirms. The initial value of every judgment is captured, the Industry pillar is revealed and the triangulation is computed.

![](media/Report6_Software_User_Guides/fig-6.3.33.png)

_Figure 6.3.33_

9. **Read the measurements and the triangulation matrix.** Tab **Số đo** (Measurements) shows the repository analytics; tab **Ma trận** (Matrix) shows each claim across the three pillars with its state. Resolve every conflict by fixing a final value with a note.

![](media/Report6_Software_User_Guides/fig-6.3.34.png)

_Figure 6.3.34_

10. **Read the AI advisory.** Tab **AI tư vấn** (AI advisory) shows the AI findings of the submission, available to the council only after the lock.

11. **Score the students (defense milestones).** Tab **Điểm** (Scores) appears only at a milestone that uses a score matrix: each member scores each student on each component, and the platform aggregates the scores.

12. **Draft, approve and publish the decision.** Tab **Quyết định** (Decision): the platform shows the suggested outcome — the worst ceiling among the failed claims. The council may choose it or a worse outcome (with a note), never a better one. The chair adds the action items and submits the draft; every member approves; the chair publishes and closes the session.

![](media/Report6_Software_User_Guides/fig-6.3.35.png)

_Figure 6.3.35_

### 3.9 Workflow 8: Results, Action Items, Carry-over and Reporting

After a decision is published, the team reads its results and responds to the action items, the program manager follows the milestone and carries failed items over to Council 2, and everybody is kept informed by notifications.

##### **Steps**

1. **Read the results.** The student opens **Kết quả của tôi** (My results): the outcome of the team, their own outcome, the claims with their verdict and, at a defense milestone, their own scores.

![](media/Report6_Software_User_Guides/fig-6.3.36.png)

_Figure 6.3.36_

2. **Respond to the action items.** In **Mục cần xử lý** (Action items), the leader submits a response with its evidence for each item. The supervisor (review milestones) or a reviewer (binding milestones) accepts it or returns it with a reason.

![](media/Report6_Software_User_Guides/fig-6.3.37.png)

_Figure 6.3.37_

3. **Read the notifications.** The bell in the header and the **Notifications** screen list schedule publications, decision publications and action-item events.

4. **Follow the milestone.** The program manager opens **Tiến độ mốc** (Milestone progress): schedule, evidence, claims, decisions and outcomes of the milestone, with an export of the summary.

![](media/Report6_Software_User_Guides/fig-6.3.38.png)

_Figure 6.3.38_

5. **Carry over to Council 2.** From the Council 2 milestone in **Chuỗi mốc** (or the link on the Home dashboard), open **Chuyển sang Council 2** (Carry-over) to transfer the items of teams whose outcome is Retake at the second defense, together with their evidence chain and framework version.

![](media/Report6_Software_User_Guides/fig-6.3.39.png)

_Figure 6.3.39_

6. **Export the research data set.** Open **Dữ liệu nghiên cứu** (Research data) to export the anonymised data set of the participants who consented to the research.
