![image1.png](media/Report3_Software_Requirement_Specification/image1.png)

**CAPSTONE PROJECT REPORT**

**Report 3 – Software Requirement Specification**

> – Ho Chi Minh, October 2026 –

# I. Record of Changes

| Date | A* M, D | In charge | Change Description |
| --- | --- | --- | --- |
| 29/10/2026 | M, A, D | Trương Gia Kiệt | Revised after Review 1. Section 1: product overview rewritten around the per-term milestone chain (five milestones in Fall 2026), the claim model with three evidence pillars, the Industry pillar sources and the committed scope. Section 2: actors redefined as four account roles plus assignments; platform modules removed from the actors and five secondary actors added; use case model regrouped into one overview diagram and six group diagrams (29 use cases). Section 3: screens, screen authorization, non-screen functions, conceptual ERD in five clusters and entity states updated; 98 functions specified in 12 modules, including FR-USR-06, FR-ACD-09, FR-FWK-07, FR-OBS-11, FR-TRI-13 and FR-TRI-14; business configuration moved from Administrator to Program Manager. Section 4: external interfaces and 28 NFRs updated. Section 5: business rules, common requirements, messages, constraints, assumptions and open issues updated; assessment model and traceability added. Diagrams left as placeholders to be redrawn. "Committee" renamed to "Council". |

\*A - Added M - Modified D - Deleted

# II. Software Requirement Specification

## 1. Product Overview

TriAssess is a web-based Human-AI-Analytics triangulation platform operated by the Software Engineering program of FPT University. It supports the assessment of Software Engineering capstone projects across the milestone chain of a term without replacing academic regulations: the platform organises evidence, rules and decisions, while people make every decision.

**Central principle.** Everything that has to be checked is a **claim**. A claim is verified by up to three evidence pillars and yields an **agreement status** across the pillars and a **pass or fail verdict** against its threshold, not an aggregated score. Human evaluators make the decisions (BR-08).

| **Pillar**   | **Provided by**                                                                              | **Characteristic**                                   |
|--------------|----------------------------------------------------------------------------------------------|------------------------------------------------------|
| **Internal** | Team declarations confirmed by the supervisor; supervisor judgments and process (OGA) scores | The supervisor knows the team best but may be biased |
| **External** | Council observations: demo results, defects, attendance, questioning                         | Objective, but limited to a 45-minute session        |
| **Industry** | Analytics Engine (deterministic), system rules, AI Assessment Service                        | Tireless and unbiased, but may be wrong              |

**Per-term milestone chain.** Each term has its own chain of milestones. Each milestone declares its type, order, required documents, council roles, deadlines and one version of the assessment framework. A new term is cloned from the previous one and edited without a code change or redeployment. The Fall 2026 chain has five milestones:

| **Milestone** | **Type**                | **Output**                                                                                          |
|---------------|-------------------------|-----------------------------------------------------------------------------------------------------|
| Review 1      | Advisory: scope review  | Minutes and action items (no outcome)                                                               |
| Review 2      | Advisory: design review | Minutes, action items and the frozen demo workflow list                                             |
| Council 1.1   | Binding: eligibility    | Suggested outcome computed from 25 claims; the council chooses the same or a worse outcome          |
| Council 1.2   | Binding: defense        | Score sheet: each council member scores each student on the configured scoring matrix; final result |
| Council 2     | Binding: second defense | Final result for the failed items, assessed on the criteria of the failed milestone                 |

All milestones follow one common procedure: scheduling; submission and sealing; judgment recording; lock, then tool evidence revealed; conflict resolution; approval and publication. Results of one milestone feed the next (Appendix 5.5).

**Industry pillar.** Published standards define what is measured (ISO/IEC 25010:2023, ISO/IEC/IEEE 29148:2018, ISO/IEC/IEEE 42010:2022, ISO/IEC/IEEE 29119-3:2021); the evaluation and measurement process follows ISO/IEC 25040:2024 and ISO/IEC/IEEE 15939:2017. Tools (GitHub, SonarQube, coverage reports, LLM) only measure, and tool default values are never presented as industry standards. The program sets the thresholds in the published assessment framework. The Analytics Engine is deterministic and uses no AI; every metric has a published definition (formula, unit, better direction and the claim it feeds). AI runs only on request on a sealed evidence set, and every AI finding needs human confirmation.

**Scope of the product.** The committed scope (MVP) is the 85 Must functions of this specification (Section 3). The 12 Should functions and 1 Could function are extensions that are deferred first under overload: automatic room assignment and room management, early warnings, summary and research-dataset export, notifications, fallback password login, system settings editing through the user interface, manual team creation, standard references and editing the project description. **Out of scope:** other courses; repositories outside GitHub; integration with the Learning Management System; plagiarism detection as a service; AI or analytics making decisions or generating scores.

![image7.png](media/Report3_Software_Requirement_Specification/image7.png)

```mermaid
flowchart LR
    Admin["Administrator"]
    PM["Program Manager"]
    Lec["Lecturer"]
    Stu["Student"]

    Sys(("TriAssess<br/>Platform"))

    GitHub["GitHub API"]
    OAuth["Google OAuth / OIDC"]
    Mail["Email Service"]
    Sonar["SonarQube"]
    LLM["LLM Provider"]

    Admin -->|"role assignments · daily slot templates · lecturer import files<br/>system settings · AI configuration · document tags<br/>data-processing notice versions"| Sys
    Sys -->|"permission report · audit logs · system status<br/>import validation errors"| Admin

    PM -->|"milestone chain cloning · frameworks & scoring matrix<br/>term & OGA configuration · team import files<br/>schedule generation requests · manual council adjustments<br/>Council 2 transfer decisions"| Sys
    Sys -->|"milestone progress dashboards · scheduling conflict reports<br/>exportable assessment summaries · anonymised research datasets<br/>permission conflict report · criteria history · schedule publication"| PM

    Lec -->|"AI execution requests · defense scores · registration approvals<br/>availability schedules · demo results & defect reports<br/>internal judgments · OGA scores · attendance · session minutes<br/>judgment lock requests · conflict resolutions · action item verifications"| Sys
    Sys -->|"use case & contribution confirmations · evidence dossiers<br/>triangulation matrices · AI findings · GitHub analytics dashboards<br/>scheduling notifications · published schedule · early warnings"| Lec

    Stu -->|"notice acknowledgement & research consent · action item responses<br/>GitHub usernames · GitHub repository links · contribution declarations<br/>registration form versions · demo workflow declarations · availability<br/>deliverable files"| Sys
    Sys -->|"published decisions & action items · own outcome & scores<br/>GitHub analytics dashboards · system notifications"| Stu

    Sys <-->|"authorization request (PKCE) · code + verifier exchange<br/>ID token / access token · user identity claims"| OAuth
    Sys <-->|"repository data requests · repository access status<br/>commits & pull requests · HEAD commit SHA"| GitHub
    Sys -->|"notification emails (schedule, decisions, Council 2 transfer)<br/>requests for password reset links"| Mail
    Mail -->|"delivery status"| Sys
    Sys <-->|"quality measure queries · code quality & coverage measures"| Sonar
    Sys <-->|"anonymised document extracts · extracted code structure<br/>AI findings · confidence levels · evidence locations"| LLM
```

*Figure 1 – System Context Diagram*

## 2. User Requirements

### 2.1 Actors

TriAssess separates **account roles** from **assignments**. An account role decides which area of the application a person can enter; an assignment decides which team, which milestone and which council role the person works with. Every operation checks both layers (NFR-05). Supervisor, Reviewer, Chair, Secretary and Student Leader are assignments per team and milestone, not account roles. One person may hold several roles; accounts are created only by import, never by self-registration or manual creation (BR-06, BR-20).

| **\#** | **Actor**       | **Account Role / Assignment**                          | **Description**                                                                                                                                                                                                                                                                                                                                                                                          |
|--------|-----------------|--------------------------------------------------------|----------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| 1      | Administrator   | Admin (account role)                                   | Technical operation of the platform: imports accounts and assigns account roles; configures system settings, slot templates and document tags; switches AI on or off per term; searches the audit log; exports the permission report. The first Admin account is seeded at deployment.                                                                                                                   |
| 2      | Program Manager | ProgramManager (account role, usually also a lecturer) | Capstone coordinator of the Software Engineering program: configures the term, the milestone chain and milestone states; authors, publishes and versions assessment frameworks and the scoring matrix; configures OGA components; imports lecturers and teams; runs scheduling, forms councils and publishes schedules; moves failed teams to Council 2; exports summaries and anonymised research data. |
| 3      | Lecturer        | Lecturer (account role)                                | Any lecturer. Without an assignment a lecturer can only register availability and view own schedule; every other function requires an assignment.                                                                                                                                                                                                                                                        |
| 4      | Supervisor      | Assignment of a Lecturer (max. 2 per team)             | Internal pillar: approves registration versions and sets the baseline; confirms the use case register and contribution table; records Internal judgments, meeting attendance and process (OGA) scores; runs AI checks and confirms or dismisses findings; verifies action item responses at Review 1 and Review 2.                                                                                       |
| 5      | Reviewer        | Assignment of a Lecturer (council role)                | External pillar: reads the sealed evidence; records External judgments and demo results; verifies action item responses at binding milestones; scores students at defense milestones.                                                                                                                                                                                                                    |
| 6      | Chair           | Assignment of a Lecturer (council role)                | External pillar: at Council 1.1, Council 1.2 and Council 2 opens, locks and closes the session; resolves conflicts; drafts, approves and publishes the decision with the other members.                                                                                                                                                                                                                  |
| 7      | Secretary       | Assignment of a Lecturer (council role)                | External pillar: records attendance, demo results and defects; edits the session minutes; approves the decision with the other members.                                                                                                                                                                                                                                                                  |
| 8      | Student Leader  | Assignment of a Student (exactly one per team)         | Performs every write action of the team: registration versions with Record of Changes, use case register, demo workflows, contribution table, repository, availability, document upload and finalize, action item responses. Inherits every use case of Student Member.                                                                                                                                  |
| 9      | Student Member  | Student (account role)                                 | Declares own GitHub username; views schedule, documents, traceability, team analytics, published decisions and own results.                                                                                                                                                                                                                                                                              |
| 10     | Google OAuth    | Secondary actor (external system)                      | Authenticates users with their university Google account.                                                                                                                                                                                                                                                                                                                                                |
| 11     | GitHub API      | Secondary actor (external system)                      | Provides commits, pull requests, the HEAD SHA and repository access through the GitHub App.                                                                                                                                                                                                                                                                                                              |
| 12     | SonarQube       | Secondary actor (external system)                      | Provides code quality measures at the sealed commit.                                                                                                                                                                                                                                                                                                                                                     |
| 13     | LLM Provider    | Secondary actor (external system)                      | Executes AI document-to-code consistency checks behind an application interface.                                                                                                                                                                                                                                                                                                                         |
| 14     | Email Service   | Secondary actor (external system)                      | Delivers password reset links and workflow notifications.                                                                                                                                                                                                                                                                                                                                                |

**Platform modules are not actors.** Background jobs (System Scheduler), the Analytics Engine and the AI Assessment Service are modules of the platform. They do not appear as actors on the use case diagrams; their work is specified as non-screen functions in Section 3.1.4. The external systems they call are the secondary actors above.

**Actor hierarchy**

- **User** (abstract) is specialised into Administrator, Program Manager, Lecturer and Student Member.

- **Lecturer** is specialised into Supervisor and Council Member (abstract); Council Member is specialised into Reviewer, Chair and Secretary.

- **Student Leader** specialises Student Member and inherits all of its use cases.

- Program Manager does **not** inherit from Lecturer: they are separate roles that one person may hold together.

```mermaid
classDiagram
    class User {
        <<abstract>>
    }
    class CouncilMember {
        <<abstract>>
    }
    User <|-- Administrator
    User <|-- ProgramManager
    User <|-- Lecturer
    User <|-- StudentMember
    Lecturer <|-- Supervisor
    Lecturer <|-- CouncilMember
    CouncilMember <|-- Reviewer
    CouncilMember <|-- Chair
    CouncilMember <|-- Secretary
    StudentMember <|-- StudentLeader

    note for ProgramManager "Does NOT inherit from Lecturer:<br/>separate roles one person may hold together"
    note for Supervisor "Supervisor, Reviewer, Chair and Secretary<br/>are assignments, not account roles"
```

*Figure – Actor Hierarchy*

### 2.2 Use Cases

#### 2.2.1 Diagram(s)

The use case model contains 29 user-goal use cases. To keep each diagram readable, the model is drawn as one overview diagram and six group diagrams, one per functional area. Use case codes are permanent and are never reused; codes UC-D16 and UC-D22 are retired because their former primary actors were platform modules.

**Drawing rules applied to every diagram**

- A note on each diagram states that Supervisor, Reviewer, Chair and Secretary are assignments, not account roles.

- Program Manager is not drawn as a specialisation of Lecturer.

- System Scheduler, Analytics Engine and AI Assessment Service are not drawn as actors; non-human secondary actors are drawn as rectangles with the «actor» stereotype (UML 2.5.1).

- Sign-in is a precondition, not an «include» relationship from every use case to UC-D01.

![image9.png](media/Report3_Software_Requirement_Specification/image9.png)

```mermaid
flowchart LR
    Admin["Administrator"]
    PM["Program Manager"]
    Sup["Supervisor"]
    CM["Council Member<br/>(Chair / Reviewer / Secretary)"]
    SL["Student Leader"]
    SM["Student Member"]

    subgraph Boundary["The TriAssess platform"]
        A(["A — Access & Administration"])
        B(["B — Academic Setup & Scheduling"])
        C(["C — Scope, Declarations & Evidence"])
        D(["D — Monitoring & Industry Evidence"])
        E(["E — Council Session"])
        F(["F — Decision & Follow-up"])
    end

    OAuth["«actor»<br/>Google OAuth"]
    Mail["«actor»<br/>Email Service"]
    GitHub["«actor»<br/>GitHub API"]
    LLM["«actor»<br/>LLM Provider"]
    Sonar["«actor»<br/>SonarQube"]

    Admin --- A
    PM --- A
    PM --- B
    PM --- F
    Sup --- C
    Sup --- D
    Sup --- F
    CM --- D
    CM --- E
    CM --- F
    SL --- C
    SL --- B
    SL --- F
    SM --- A
    SM --- D

    A --- OAuth
    A --- Mail
    B --- Mail
    C --- GitHub
    D --- GitHub
    D --- LLM
    D --- Sonar
    F --- Mail
```

*Figure 2 – Use Case Overview Diagram*

![image6.png](media/Report3_Software_Requirement_Specification/image6.png)

*Figure 3 – Use Case Diagram, Group A: Access & Administration*

![image8.png](media/Report3_Software_Requirement_Specification/image8.png)

*Figure 4 – Use Case Diagram, Group B: Academic Setup & Scheduling*

![image4.png](media/Report3_Software_Requirement_Specification/image4.png)

*Figure 5 – Use Case Diagram, Group C: Scope, Declarations & Evidence*

![image5.png](media/Report3_Software_Requirement_Specification/image5.png)

*Figure 6 – Use Case Diagram, Group D: Monitoring & Industry Evidence*

![image2.png](media/Report3_Software_Requirement_Specification/image2.png)

*Figure 7 – Use Case Diagram, Group E: Council Session*

![image3.png](media/Report3_Software_Requirement_Specification/image3.png)

*Figure 8 – Use Case Diagram, Group F: Decision & Follow-up*

#### 2.2.2 Descriptions

| **ID**                                       | **Use Case**                              | **Actors**                                                               | **Use Case Description**                                                                                                                                                                                                                                                                                           |
|----------------------------------------------|-------------------------------------------|--------------------------------------------------------------------------|--------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| **Group A – Access & Administration**        |                                           |                                                                          |                                                                                                                                                                                                                                                                                                                    |
| UC-D01                                       | Sign in and manage account                | User (all actors); Google OAuth, Email Service                           | Sign in with the university Google account (fallback password as an extension), acknowledge the current data-processing notice and the optional research consent, declare the GitHub username (students), set, change or reset the fallback password, and sign out.                                                |
| UC-D02                                       | Manage users and roles                    | Administrator                                                            | Search, deactivate and reactivate users; grant and revoke the Admin and ProgramManager roles; search the audit log; export the permission report with its conflict checks.                                                                                                                                         |
| UC-D03                                       | Configure system settings                 | Administrator                                                            | Maintain system settings, author versions of the data-processing notice, switch AI on or off per term, and manage document tags and daily slot templates.                                                                                                                                                          |
| UC-D04                                       | Manage assessment frameworks              | Program Manager                                                          | Create a draft framework for a milestone type, define claims and their evidence sources, anchor claims to standards, define score components for defense milestones, publish, create a new version, and view the criteria history and the differences between versions.                                            |
| **Group B – Academic Setup & Scheduling**    |                                           |                                                                          |                                                                                                                                                                                                                                                                                                                    |
| UC-D05                                       | Import lecturers and teams                | Program Manager; Administrator (lecturers only)                          | Import the term team list and the lecturer list idempotently with a per-row error report; create and edit a team manually.                                                                                                                                                                                         |
| UC-D06                                       | Configure term and milestone chain        | Program Manager                                                          | Manage terms and the baseline deadline, configure OGA components, configure each milestone (type, order, required documents, framework version, council roles, deadlines, reviewer policy, slot rules), move milestones through their lifecycle, and clone the milestone chain of a new term from a previous term. |
| UC-D07                                       | Manage rooms                              | Program Manager                                                          | Add rooms and deactivate them (rooms are never deleted).                                                                                                                                                                                                                                                           |
| UC-D08                                       | Register availability                     | Lecturer, Student Leader                                                 | Lecturers register any number of free slots; the Student Leader registers exactly the required number of team slots in one transaction before the common deadline. Specification UC-01.                                                                                                                            |
| UC-D09                                       | Generate and apply schedule               | Program Manager; Email Service                                           | Generate slots for review days, run the phase-1 solver (councils with all roles, teams placed in slots), compare runs, apply one run (LockAt computed), run phase-2 room assignment, and publish the schedule, which opens the submission window. Specification UC-02.                                             |
| UC-D10                                       | Adjust schedule manually                  | Program Manager; Email Service                                           | Form councils and place teams manually or adjust an applied schedule, cancel or reschedule a single session with a reason, and replace a council member with a reason, all through the shared constraint validator. Extends UC-D09.                                                                                |
| UC-D11                                       | View own schedule                         | Lecturer, Student Member                                                 | View own sessions with role, time, room and council.                                                                                                                                                                                                                                                               |
| **Group C – Scope, Declarations & Evidence** |                                           |                                                                          |                                                                                                                                                                                                                                                                                                                    |
| UC-D12                                       | Prepare and submit registration version   | Student Leader                                                           | Create a new registration version from the previous one, edit features, write the Record of Changes linked to action items, and submit it with an attached file. Specification UC-03.                                                                                                                              |
| UC-D13                                       | Review registration versions and baseline | Supervisor; Program Manager (version 1.0 only)                           | Load registration version 1.0, approve or return a submitted version with a comment, and mark one approved version as the baseline before the baseline deadline. Specification UC-03.                                                                                                                              |
| UC-D14                                       | Maintain team declarations                | Student Leader; Supervisor and Reviewer (changes after freeze)           | Maintain the project description, the use case register, the demo workflows and the contribution table. The demo workflow list is frozen when the Review 2 decision is published; later changes need a note from the Supervisor or a Reviewer.                                                                     |
| UC-D15                                       | Manage team evidence                      | Student Leader; GitHub API                                               | Register the team repository through the GitHub App, upload tagged documents, and finalize or unfinalize the evidence set before LockAt. At LockAt the platform seals the evidence set together with the assessed commit. Specification UC-04.                                                                     |
| **Group D – Monitoring & Industry Evidence** |                                           |                                                                          |                                                                                                                                                                                                                                                                                                                    |
| UC-D17                                       | Record Internal assessment                | Supervisor                                                               | Confirm use case statuses, record Internal judgments including meeting attendance, confirm team declarations and enter OGA scores; individual eligibility is computed inside this use case.                                                                                                                        |
| UC-D18                                       | Monitor supervised teams                  | Supervisor; GitHub API, SonarQube                                        | View the traceability matrix, documents including drafts, the analytics dashboard (with on-demand synchronization) and the triangulation matrix of supervised teams.                                                                                                                                               |
| UC-D19                                       | View team progress                        | Student Member                                                           | View the traceability matrix, team documents and the team analytics dashboard.                                                                                                                                                                                                                                     |
| UC-D20                                       | Monitor progress and export reports       | Program Manager; GitHub API, SonarQube                                   | View the milestone progress dashboard, analytics (with on-demand synchronization) and the triangulation matrix; export the milestone summary and the anonymised research dataset.                                                                                                                                  |
| UC-D21                                       | Run AI checks                             | Supervisor, Council Member; LLM Provider                                 | Trigger an AI run on a sealed evidence set, read claim results and findings, and confirm or dismiss findings. Council members read results only after the judgments of the session are locked. Specification UC-06.                                                                                                |
| **Group E – Council Session**                |                                           |                                                                          |                                                                                                                                                                                                                                                                                                                    |
| UC-D23                                       | Review evidence dossier                   | Council Member                                                           | Read the sealed documents, the evidence dossier generated after sealing and the traceability matrix before the session; the Industry part stays hidden until the judgments are locked.                                                                                                                             |
| UC-D24                                       | Conduct council session                   | Council Member (Chair at Council 1.1, 1.2 and 2)                         | Open the session, write the minutes concurrently with the other members, lock the initial judgments (which reveals tool evidence and computes claim results) and close the session. Includes UC-D26. Specification UC-05.                                                                                          |
| UC-D25                                       | Record council observations               | Council Member (Reviewer and Secretary for demo, defects and attendance) | Record External judgments, demo results per workflow and use case (including the three random use cases), defects with severity and attendance. Specification UC-05.                                                                                                                                               |
| UC-D26                                       | Resolve claim conflicts                   | Council Member                                                           | Review the claim-by-source triangulation matrix and resolve each conflict by setting a final value with a note. Specification UC-05.                                                                                                                                                                               |
| **Group F – Decision & Follow-up**           |                                           |                                                                          |                                                                                                                                                                                                                                                                                                                    |
| UC-D27                                       | Decide and publish outcome                | Council Member; Email Service                                            | Review the suggested outcome (eligibility milestone) or score the students on the scoring matrix (defense milestones), draft the decision with minutes and action items, approve it with every member and publish it. Publishing the Review 2 decision freezes the demo workflows. Specification UC-07.            |
| UC-D28                                       | View published results                    | Student Member                                                           | View the published decision, action items, claim results and own outcome or own scores. Extends UC-D27.                                                                                                                                                                                                            |
| UC-D29                                       | Respond to action items                   | Student Leader                                                           | Submit a response with evidence to each action item before its due date. Specification UC-08.                                                                                                                                                                                                                      |
| UC-D30                                       | Verify action item responses              | Reviewer; Supervisor (Review 1 and Review 2)                             | Verify or reject each response; rejection requires a note. Specification UC-08.                                                                                                                                                                                                                                    |
| UC-D31                                       | Transfer failed items to Council 2        | Program Manager; Email Service                                           | Transfer the failed claims or score components of a team or a student to the Council 2 milestone together with their evidence chain. Specification UC-08.                                                                                                                                                          |

Eight use cases have a detailed specification (UC-01 to UC-08); they are described as function specifications in Sections 3.5, 3.7, 3.8, 3.9, 3.10 and 3.12. The mapping from use cases to functions is given in Appendix 5.6.

## 3. Functional Requirements

### 3.1 System Functional Overview

#### 3.1.1 Screens Flow

The screens are organised by area. After sign-in every user passes the data-processing notice screen, then reaches a home dashboard whose content depends on the account role. Each screen has a permanent code (SCR-nn).

[Diagram placeholder – to be drawn] Figure 8 – Screens Flow • Sign in (SCR-01) → Data-processing notice (SCR-02, blocking until the current version is acknowledged) → Home dashboard (SCR-03). • Common: My account (SCR-04), Notifications (SCR-05). • Admin area: SCR-10 Users & roles → SCR-11 User detail; SCR-12 Permission report; SCR-13 Audit log; SCR-14 System settings; SCR-16 Artifact tags & slot templates. • Program Manager area: SCR-15 Terms & OGA; SCR-17 Framework list → SCR-18 Framework editor → SCR-19 Criteria history; SCR-20 Imports; SCR-21 Teams; SCR-22 Milestone chain → SCR-23 Milestone configuration; SCR-24 Rooms; SCR-25 Schedule runs → SCR-26 Schedule board; SCR-27 Progress; SCR-28 Exports; SCR-29 Carry-over to Council 2. • Lecturer area: SCR-30 Availability; SCR-31 My schedule; Supervisor: SCR-32 Supervised teams → SCR-33, SCR-34, SCR-35, SCR-36; Council Member: SCR-40 My sessions → SCR-41 Evidence dossier → SCR-42 Council session workspace. • Student area: SCR-50 to SCR-58.

```mermaid
flowchart TB
    S01["SCR-01 Sign in"]
    S02["SCR-02 Data-processing notice<br/>(blocks until the current version<br/>is acknowledged)"]
    S03["SCR-03 Home dashboard"]
    S04["SCR-04 My account"]
    S05["SCR-05 Notifications"]

    S01 --> S02 --> S03
    S03 --- S04
    S03 --- S05

    subgraph AdminArea["Admin area"]
        S10["SCR-10 Users & roles"] --> S11["SCR-11 User detail"]
        S12["SCR-12 Permission report"]
        S13["SCR-13 Audit log"]
        S14["SCR-14 System settings"]
        S16["SCR-16 Artifact tags & slot templates"]
    end

    subgraph PmArea["Program Manager area"]
        S15["SCR-15 Terms & OGA"]
        S17["SCR-17 Framework list"] --> S18["SCR-18 Framework editor"] --> S19["SCR-19 Criteria history"]
        S20["SCR-20 Imports"]
        S21["SCR-21 Teams"]
        S22["SCR-22 Milestone chain"] --> S23["SCR-23 Milestone configuration"]
        S24["SCR-24 Rooms"]
        S25["SCR-25 Schedule runs"] --> S26["SCR-26 Schedule board"]
        S27["SCR-27 Progress"]
        S28["SCR-28 Exports"]
        S29["SCR-29 Carry-over to Council 2"]
    end

    subgraph LecArea["Lecturer area"]
        S30["SCR-30 Availability"]
        S31["SCR-31 My schedule"]
        S32["SCR-32 Supervised teams<br/>(Supervisor)"] --> S33["SCR-33 … SCR-36"]
        S40["SCR-40 My sessions<br/>(Council Member)"] --> S41["SCR-41 Evidence dossier"] --> S42["SCR-42 Council session workspace"]
    end

    subgraph StuArea["Student area"]
        S50["SCR-50 … SCR-58"]
    end

    S03 --> AdminArea
    S03 --> PmArea
    S03 --> LecArea
    S03 --> StuArea
```

*Figure 8 – Screens Flow*

**Two navigation rules enforced by the backend, not only by the user interface**

- **SCR-02 is a blocking screen.** Every request except sign-in and the notice itself is refused until the user acknowledges the current notice version (BR-38). A new version blocks again once it becomes effective.

- **SCR-42 runs a whole 45-minute session on one page** (NFR-16): attendance, demo, defects, judgments, minutes, lock, triangulation matrix, conflict resolution, scores and decision are tabs of the same screen.

#### 3.1.2 Screen Descriptions

| **\#** | **Feature**           | **Screen**                                 | **Description**                                                                                                                                         |
|--------|-----------------------|--------------------------------------------|---------------------------------------------------------------------------------------------------------------------------------------------------------|
| 1      | Common                | SCR-01 Sign in                             | Google sign-in for provisioned accounts; fallback password sign-in and password reset (extension).                                                      |
| 2      | Common                | SCR-02 Data-processing notice              | Shows the current notice and records the acknowledgement per version, with the optional research consent; blocks every other screen until acknowledged. |
| 3      | Common                | SCR-03 Home dashboard                      | Role-dependent landing page: own schedule; milestone progress for the Program Manager.                                                                  |
| 4      | Common                | SCR-04 My account                          | Set or change the fallback password, declare the GitHub username (students), change the research consent.                                               |
| 5      | Common                | SCR-05 Notifications                       | In-application notifications for the main workflow events.                                                                                              |
| 6      | Administration        | SCR-10 Users & roles                       | Search users by keyword, role, status and GitHub username; grant or revoke Admin and ProgramManager.                                                    |
| 7      | Administration        | SCR-11 User detail                         | Deactivate or reactivate a user, manage account roles, release a GitHub username that is taken, list active assignments.                                |
| 8      | Administration        | SCR-12 Permission report                   | Who holds which role and assignment, with conflict checks; export to Excel and CSV.                                                                     |
| 9      | Administration        | SCR-13 Audit log                           | Search the audit log by user, entity type or record, action and period (max. 31 days); old and new values.                                              |
| 10     | Administration        | SCR-14 System settings                     | Author data-processing notice versions and see who has not acknowledged; switch AI per term; system settings (extension).                               |
| 11     | Administration        | SCR-16 Artifact tags & slot templates      | Manage document tags (deactivate only) and the daily slot templates.                                                                                    |
| 12     | Program configuration | SCR-15 Terms & OGA components              | Manage terms and the baseline deadline; configure OGA components with weights and floors.                                                               |
| 13     | Program configuration | SCR-17 Framework list                      | List frameworks by milestone type and status; publish; create a new version.                                                                            |
| 14     | Program configuration | SCR-18 Framework editor                    | Edit claims, evidence sources, standard references and score components of a draft framework.                                                           |
| 15     | Program configuration | SCR-19 Criteria history                    | Read-only version history of a framework, comparison of two versions, milestones and decisions that used each version.                                  |
| 16     | Program configuration | SCR-20 Import lecturers & teams            | Upload the lecturer list and the team list; per-row error report.                                                                                       |
| 17     | Program configuration | SCR-21 Teams                               | View teams; create and edit a team manually (extension).                                                                                                |
| 18     | Program configuration | SCR-22 Milestone chain                     | View and order the milestones of a term; clone the chain from a previous term.                                                                          |
| 19     | Program configuration | SCR-23 Milestone configuration & lifecycle | Configure one milestone (type, outcome mode, framework, required documents, council roles, deadlines, policies) and move it through its lifecycle.      |
| 20     | Scheduling            | SCR-24 Rooms                               | Add and deactivate rooms (extension).                                                                                                                   |
| 21     | Scheduling            | SCR-25 Schedule runs & compare             | Generate slots, run the solver, explain an infeasible run, compare runs, apply one, run room assignment, publish.                                       |
| 22     | Scheduling            | SCR-26 Schedule board                      | Manual council forming and adjustment, cancel or reschedule a session, replace a council member.                                                        |
| 23     | Monitoring            | SCR-27 Milestone progress dashboard        | Slots, evidence sets, observations, conflicts, decisions and outcomes of a milestone; analytics; triangulation matrix.                                  |
| 24     | Monitoring            | SCR-28 Exports                             | Export the milestone summary and the anonymised research dataset (extension).                                                                           |
| 25     | Monitoring            | SCR-29 Carry-over to Council 2             | Teams and students whose failed items must go to Council 2, filtered by reason; transfer with the evidence chain.                                       |
| 26     | Lecturer              | SCR-30 Register availability               | Lecturer selects free slots of a milestone before the common deadline.                                                                                  |
| 27     | Lecturer              | SCR-31 My schedule                         | Own sessions with role, time, room and council (also for students).                                                                                     |
| 28     | Supervisor            | SCR-32 Supervised teams                    | List of supervised teams with individual eligibility warnings and traceability.                                                                         |
| 29     | Supervisor            | SCR-33 Registration versions & baseline    | Review, approve or return registration versions; mark the baseline; the Program Manager loads version 1.0.                                              |
| 30     | Supervisor            | SCR-34 Use cases & contribution confirm    | Confirm use case statuses and the contribution table.                                                                                                   |
| 31     | Supervisor            | SCR-35 Internal judgments & OGA            | Record Internal judgments and meeting attendance; enter OGA scores; read-only after sealing.                                                            |
| 32     | Supervisor            | SCR-36 Analytics dashboard                 | Repository analytics and early warnings of a supervised team throughout the term.                                                                       |
| 33     | Council               | SCR-40 My council sessions                 | Sessions in which the lecturer is a council member.                                                                                                     |
| 34     | Council               | SCR-41 Evidence dossier                    | Sealed documents, traceability, use case ratio, contribution versus commits, commit timeline, derived observations; Industry part hidden until lock.    |
| 35     | Council               | SCR-42 Council session workspace           | Tabs: Attendance, Demo, Defects, Judgments, Minutes, Triangulation matrix, Scores, Decision; AI runs and findings.                                      |
| 36     | Team                  | SCR-50 Registration versions               | Create, edit and submit registration versions (Leader); view (Member).                                                                                  |
| 37     | Team                  | SCR-51 Declarations                        | Project description, use case register, demo workflows, contribution table (Leader writes).                                                             |
| 38     | Team                  | SCR-52 Register team slots                 | Leader selects exactly the required number of team slots.                                                                                               |
| 39     | Team                  | SCR-53 Documents & finalize                | Upload tagged documents, list and download versions, finalize and unfinalize; missing required tags are warned.                                         |
| 40     | Team                  | SCR-54 GitHub repository                   | Register the team repository and check GitHub App access.                                                                                               |
| 41     | Team                  | SCR-55 Traceability matrix                 | Baseline feature → use case → workflow → demo result, and features without a completed use case; export.                                                |
| 42     | Team                  | SCR-56 Team analytics dashboard            | Weekly commit distribution, actual versus declared contribution, reviewed pull requests, quality and coverage trends of the own team.                   |
| 43     | Team                  | SCR-57 Published results                   | Published decision, action items, claim results, own outcome or own scores.                                                                             |
| 44     | Team                  | SCR-58 Action items & responses            | Respond to action items with evidence (Leader); view (Member).                                                                                          |

#### 3.1.3 Screen Authorization

Columns: ADM Administrator, PM Program Manager, LEC Lecturer, SUP Supervisor, CNC Council Member, LDR Student Leader, MEM Student Member. Legend: **X** = view and act; **R** = read only; blank = no access; **E** = the Lecturer account role alone is not enough, the screen requires the Supervisor or council assignment for that team and milestone. Column **CNC** means a council member of the team and milestone being reviewed; BR-02 guarantees that this person is not the team’s supervisor.

**Important Conditional Access Rules:**

- **Condition A:** Council members see only evidence that has been sealed at LockAt (BR-24); supervisors also see drafts.

- **Condition B:** Industry evidence (observations, AI results and findings, analytics dashboard) is hidden from council members until the initial judgments of the session are locked (BR-31). The backend must not return it; hiding it only in the user interface is a defect (NFR-05).

- **Condition C:** Students see decisions, claim results and action items only after publication, and only the team outcome and their own outcome or scores (BR-23, BR-35).

- **Condition D:** Internal judgments become read-only once the evidence set is sealed (BR-40).

| **Screen**                       | **ADM**       | **PM**     | **LEC** | **SUP**        | **CNC**     | **LDR**      | **MEM**      |
|----------------------------------|---------------|------------|---------|----------------|-------------|--------------|--------------|
| SCR-01 Sign in                   | X             | X          | X       | X              | X           | X            | X            |
| SCR-02 Data-processing notice    | X             | X          | X       | X              | X           | X            | X            |
| SCR-03 Home dashboard            | X             | X          | X       | X              | X           | X            | X            |
| SCR-04 My account                | X             | X          | X       | X              | X           | X            | X            |
| SCR-05 Notifications             | X             | X          | X       | X              | X           | X            | X            |
| SCR-10 Users & roles             | X             |            |         |                |             |              |              |
| SCR-11 User detail               | X             |            |         |                |             |              |              |
| SCR-12 Permission report         | X             |            |         |                |             |              |              |
| SCR-13 Audit log                 | X             |            |         |                |             |              |              |
| SCR-14 System settings           | X             |            |         |                |             |              |              |
| SCR-15 Terms & OGA components    |               | X          |         |                |             |              |              |
| SCR-16 Tags & slot templates     | X             |            |         |                |             |              |              |
| SCR-17 Framework list            |               | X          |         |                |             |              |              |
| SCR-18 Framework editor          |               | X          |         |                |             |              |              |
| SCR-19 Criteria history          |               | R          |         | R              | R           |              |              |
| SCR-20 Imports                   | X (lecturers) | X          |         |                |             |              |              |
| SCR-21 Teams                     |               | X          |         |                |             |              |              |
| SCR-22 Milestone chain           |               | X          |         |                |             |              |              |
| SCR-23 Milestone configuration   |               | X          |         |                |             |              |              |
| SCR-24 Rooms                     |               | X          |         |                |             |              |              |
| SCR-25 Schedule runs             |               | X          |         |                |             |              |              |
| SCR-26 Schedule board            |               | X          |         |                |             |              |              |
| SCR-27 Milestone progress        |               | X          |         |                |             |              |              |
| SCR-28 Exports                   |               | X          |         |                |             |              |              |
| SCR-29 Carry-over to Council 2   |               | X          |         |                |             |              |              |
| SCR-30 Register availability     |               |            | X       | X              | X           |              |              |
| SCR-31 My schedule               |               |            | X       | X              | X           | X            | X            |
| SCR-32 Supervised teams          |               |            | E       | X              |             |              |              |
| SCR-33 Registration & baseline   |               | X (v1.0)   | E       | X              |             | R            | R            |
| SCR-34 Declarations confirm      |               | R          | E       | X              | R           |              |              |
| SCR-35 Internal judgments & OGA  |               |            | E       | X (D)          |             |              |              |
| SCR-36 Analytics (supervisor)    |               | X          | E       | X              |             |              |              |
| SCR-40 My council sessions       |               |            | E       |                | X           |              |              |
| SCR-41 Evidence dossier          |               |            | E       | R              | X (A, B)    |              |              |
| SCR-42 Council session workspace |               | R (matrix) | E       | R (matrix)     | X (B)       |              |              |
| SCR-50 Registration (team)       |               | R          |         | R              |             | X            | R            |
| SCR-51 Declarations              |               | R          |         | R              | R           | X            | R            |
| SCR-52 Team slots                |               | R          |         |                |             | X            | R            |
| SCR-53 Documents & finalize      |               |            |         | R (drafts)     | R (A)       | X            | R            |
| SCR-54 Repository                |               | R          |         | R              | R           | X            | R            |
| SCR-55 Traceability              |               | R          |         | R              | R           | X            | X            |
| SCR-56 Team analytics            |               | X          |         | X              | R (B)       | X (own team) | X (own team) |
| SCR-57 Published results         |               | X          |         | X              | X           | X (C)        | X (C)        |
| SCR-58 Action items              |               | R          |         | X (Review 1/2) | X (binding) | X            | R            |

**Same screen, same person, different rights before and after the judgments are locked**

| **Screen / data**                         | **Council member before lock**                           | **Council member after lock**                                               |
|-------------------------------------------|----------------------------------------------------------|-----------------------------------------------------------------------------|
| SCR-42 Judgments tab                      | Records External judgments                               | May edit, but the initial value is kept and a note is mandatory             |
| SCR-42 Triangulation matrix               | Industry column hidden                                   | All three columns shown                                                     |
| SCR-42 AI results                         | Only the run status (Queued, Running, Succeeded, Failed) | Claim results and findings readable; findings can be confirmed or dismissed |
| SCR-56 Analytics of the team under review | Access refused                                           | Full view                                                                   |
| SCR-41 Industry part of the dossier       | Hidden                                                   | Shown                                                                       |

#### 3.1.4 Non-Screen Functions

These functions are executed by platform modules, which are not actors.

| **\#** | **Feature**   | **System Function**                               | **Description**                                                                                                                                                                                                                   |
|--------|---------------|---------------------------------------------------|-----------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| 1      | Evidence      | Seal submissions (FR-EVD-05)                      | System Scheduler. Runs every 5 minutes at the LockAt of each team; idempotent and catches up after a restart (NFR-09); a GitHub failure does not block sealing (NFR-10); a missing required document seals the set as incomplete. |
| 2      | Observations  | Generate evidence dossier (FR-OBS-08)             | System Scheduler. Runs after sealing; the Industry part stays hidden from council members until the judgments are locked (BR-31).                                                                                                 |
| 3      | Observations  | Compute individual eligibility (FR-OBS-09)        | System Scheduler. Runs whenever OGA scores or attendance change; warns the supervisor and the student before the session (BR-39).                                                                                                 |
| 4      | Triangulation | Derive observations (FR-TRI-01)                   | System Scheduler. Runs when the source data change, following the derivation rules of the framework.                                                                                                                              |
| 5      | Triangulation | Compute claim results – TRI-2 (FR-TRI-02)         | System Scheduler. Runs when an observation changes; recomputation for one team within 2 s (NFR-03); stores the algorithm version.                                                                                                 |
| 6      | Triangulation | Revision follow-up (FR-TRI-10)                    | System Scheduler. Runs at the revision due date; unverified mandatory items set the effective outcome to Redo for the team and every student (BR-30).                                                                             |
| 7      | Analytics     | Synchronize commits and pull requests (FR-ANL-01) | Analytics Engine. Every 6 hours and on demand; incremental; aware of rate limits.                                                                                                                                                 |
| 8      | Analytics     | Snapshot at sealing (FR-ANL-02)                   | Analytics Engine. At sealing; records the tool versions.                                                                                                                                                                          |
| 9      | Analytics     | Early warnings (FR-ANL-04)                        | Analytics Engine. Before each milestone (extension).                                                                                                                                                                              |
| 10     | AI            | Execute AI checks (FR-AI-02)                      | AI Assessment Service. When a run is triggered; the output must match the JSON schema, otherwise the run is Failed.                                                                                                               |
| 11     | Framework     | Seed frameworks (FR-FWK-06)                       | Platform. At deployment; idempotent seeder keyed by business key.                                                                                                                                                                 |
| 12     | Reporting     | In-application notifications (FR-RPT-04)          | Platform. On workflow events (extension).                                                                                                                                                                                         |

#### 3.1.5 Entity Relationship Diagram

The ERD in this report is at the **conceptual** level: entities are named in business language, relationships have names and multiplicities, and only identifying attributes are listed. Detailed attributes, foreign keys, data types and technical tables (logs, tokens, sessions, settings, import batches, generated reports) are left to the logical and physical levels in Report 4. The model is drawn in five clusters; an entity that appears in several clusters is the same entity.

[Diagram placeholder – to be drawn] Figure 9 – Conceptual ERD, Cluster 1: Identity & Academic Setup • USER holds 0..* ACCOUNT_ROLE; USER is profile of 0..1 STUDENT and 0..1 LECTURER. • TERM contains 0..* TEAM; TERM defines the chain of 0..* MILESTONE; TERM weights 0..* OGA_COMPONENT. • TEAM has 1..* STUDENT (member) and exactly 1 STUDENT (leader); TEAM is supervised by 1..* LECTURER.

```mermaid
erDiagram
    USER ||--o{ ACCOUNT_ROLE : "holds"
    USER ||--o| STUDENT : "is profile of"
    USER ||--o| LECTURER : "is profile of"
    TERM ||--o{ TEAM : "contains"
    TERM ||--o{ MILESTONE : "defines the chain of"
    TERM ||--o{ OGA_COMPONENT : "weights"
    TEAM ||--|{ STUDENT : "has member"
    TEAM ||--|| STUDENT : "has leader"
    TEAM }|--|{ LECTURER : "is supervised by"
```

*Figure 9 – Conceptual ERD, Cluster 1: Identity & Academic Setup*

[Diagram placeholder – to be drawn] Figure 10 – Conceptual ERD, Cluster 2: Scope & Assessment Framework • TEAM declares 0..* REGISTRATION_VERSION; REGISTRATION_VERSION lists 0..* FEATURE and records 0..* CHANGE_RECORD. • FEATURE is realized by 0..* USE_CASE; USE_CASE is covered by 0..* DEMO_WORKFLOW (many-to-many). • ASSESSMENT_FRAMEWORK (0..1) is used by 0..* MILESTONE; ASSESSMENT_FRAMEWORK supersedes 0..* ASSESSMENT_FRAMEWORK; MILESTONE requires 0..* REQUIRED_DOCUMENT. • ASSESSMENT_FRAMEWORK defines 1..* CLAIM and 0..* SCORE_COMPONENT; CLAIM is verified by 1..* CLAIM_SOURCE and anchored to 0..* STANDARD_REF.

```mermaid
erDiagram
    TEAM ||--o{ REGISTRATION_VERSION : "declares"
    REGISTRATION_VERSION ||--o{ FEATURE : "lists"
    REGISTRATION_VERSION ||--o{ CHANGE_RECORD : "records"
    FEATURE ||--o{ USE_CASE : "is realized by"
    USE_CASE }o--o{ DEMO_WORKFLOW : "is covered by"
    ASSESSMENT_FRAMEWORK |o--o{ MILESTONE : "is used by"
    ASSESSMENT_FRAMEWORK ||--o{ ASSESSMENT_FRAMEWORK : "supersedes"
    MILESTONE ||--o{ REQUIRED_DOCUMENT : "requires"
    ASSESSMENT_FRAMEWORK ||--|{ CLAIM : "defines"
    ASSESSMENT_FRAMEWORK ||--o{ SCORE_COMPONENT : "defines"
    CLAIM ||--|{ CLAIM_SOURCE : "is verified by"
    CLAIM ||--o{ STANDARD_REF : "is anchored to"
```

*Figure 10 – Conceptual ERD, Cluster 2: Scope & Assessment Framework*

[Diagram placeholder – to be drawn] Figure 11 – Conceptual ERD, Cluster 3: Scheduling & Session • MILESTONE offers 0..* TIME_SLOT; LECTURER and TEAM register 0..* AVAILABILITY; TIME_SLOT is chosen in 0..* AVAILABILITY. • MILESTONE forms 0..* COUNCIL; COUNCIL is staffed by 1..* LECTURER and occupies 0..* COUNCIL_SLOT; COUNCIL_SLOT is held in 0..1 ROOM. • COUNCIL_SLOT schedules 1..* REVIEW_SESSION; TEAM is reviewed in 0..* REVIEW_SESSION; REVIEW_SESSION is minuted by 0..* MINUTE_ENTRY.

```mermaid
erDiagram
    MILESTONE ||--o{ TIME_SLOT : "offers"
    LECTURER ||--o{ AVAILABILITY : "registers"
    TEAM ||--o{ AVAILABILITY : "registers"
    TIME_SLOT ||--o{ AVAILABILITY : "is chosen in"
    MILESTONE ||--o{ COUNCIL : "forms"
    COUNCIL }|--|{ LECTURER : "is staffed by"
    COUNCIL ||--o{ COUNCIL_SLOT : "occupies"
    ROOM |o--o{ COUNCIL_SLOT : "hosts"
    COUNCIL_SLOT ||--|{ REVIEW_SESSION : "schedules"
    TEAM ||--o{ REVIEW_SESSION : "is reviewed in"
    REVIEW_SESSION ||--o{ MINUTE_ENTRY : "is minuted by"
```

*Figure 11 – Conceptual ERD, Cluster 3: Scheduling & Session*

[Diagram placeholder – to be drawn] Figure 12 – Conceptual ERD, Cluster 4: Evidence & Observations • TEAM submits 0..* SUBMISSION; MILESTONE collects 0..* SUBMISSION; SUBMISSION contains 1..* ARTIFACT. • TEAM registers 0..1 REPOSITORY; REPOSITORY records 0..* COMMIT and 0..* PULL_REQUEST. • SUBMISSION is measured by 0..* ANALYTICS_SNAPSHOT; ANALYTICS_SNAPSHOT yields 0..* METRIC_VALUE; METRIC defines 0..* METRIC_VALUE. • SUBMISSION is analyzed by 0..* AI_RUN; AI_RUN produces 0..* AI_CLAIM_RESULT and reports 0..* AI_FINDING. • CLAIM is observed as 0..* CLAIM_OBSERVATION; TEAM and STUDENT are subjects of 0..* CLAIM_OBSERVATION. • TEAM declares 0..* CONTRIBUTION_DECLARATION; STUDENT earns 0..* OGA_SCORE; REVIEW_SESSION finds 0..* DEMO_ISSUE and records 0..* ATTENDANCE.

```mermaid
erDiagram
    TEAM ||--o{ SUBMISSION : "submits"
    MILESTONE ||--o{ SUBMISSION : "collects"
    SUBMISSION ||--|{ ARTIFACT : "contains"
    TEAM ||--o| REPOSITORY : "registers"
    REPOSITORY ||--o{ COMMIT : "records"
    REPOSITORY ||--o{ PULL_REQUEST : "records"
    SUBMISSION ||--o{ ANALYTICS_SNAPSHOT : "is measured by"
    ANALYTICS_SNAPSHOT ||--o{ METRIC_VALUE : "yields"
    METRIC ||--o{ METRIC_VALUE : "defines"
    SUBMISSION ||--o{ AI_RUN : "is analyzed by"
    AI_RUN ||--o{ AI_CLAIM_RESULT : "produces"
    AI_RUN ||--o{ AI_FINDING : "reports"
    CLAIM ||--o{ CLAIM_OBSERVATION : "is observed as"
    TEAM ||--o{ CLAIM_OBSERVATION : "is subject of"
    STUDENT ||--o{ CLAIM_OBSERVATION : "is subject of"
    TEAM ||--o{ CONTRIBUTION_DECLARATION : "declares"
    STUDENT ||--o{ OGA_SCORE : "earns"
    REVIEW_SESSION ||--o{ DEMO_ISSUE : "finds"
    REVIEW_SESSION ||--o{ ATTENDANCE : "records"
```

*Figure 12 – Conceptual ERD, Cluster 4: Evidence & Observations*

[Diagram placeholder – to be drawn] Figure 13 – Conceptual ERD, Cluster 5: Triangulation, Decision & Score • CLAIM_OBSERVATION (1..*) is consolidated into exactly 1 CLAIM_RESULT. • MILESTONE produces and TEAM receives 0..* MILESTONE_DECISION; MILESTONE_DECISION cites 0..* CLAIM_RESULT, is signed by 1..* DECISION_APPROVAL, concludes for 0..* STUDENT_OUTCOME and requires 0..* ACTION_ITEM; STUDENT receives 0..* STUDENT_OUTCOME. • SCORE_COMPONENT is scored on, LECTURER awards and STUDENT receives 0..* DEFENSE_SCORE; DEFENSE_SCORE (1..*) is aggregated into exactly 1 STUDENT_OUTCOME. • MILESTONE_DECISION carries forward and MILESTONE receives 0..* CARRY_OVER.

```mermaid
erDiagram
    CLAIM_OBSERVATION }|--|| CLAIM_RESULT : "is consolidated into"
    MILESTONE ||--o{ MILESTONE_DECISION : "produces"
    TEAM ||--o{ MILESTONE_DECISION : "receives"
    MILESTONE_DECISION ||--o{ CLAIM_RESULT : "cites"
    MILESTONE_DECISION ||--|{ DECISION_APPROVAL : "is signed by"
    MILESTONE_DECISION ||--o{ STUDENT_OUTCOME : "concludes for"
    MILESTONE_DECISION ||--o{ ACTION_ITEM : "requires"
    STUDENT ||--o{ STUDENT_OUTCOME : "receives"
    SCORE_COMPONENT ||--o{ DEFENSE_SCORE : "is scored on"
    LECTURER ||--o{ DEFENSE_SCORE : "awards"
    STUDENT ||--o{ DEFENSE_SCORE : "receives"
    DEFENSE_SCORE }|--|| STUDENT_OUTCOME : "is aggregated into"
    MILESTONE_DECISION ||--o{ CARRY_OVER : "carries forward"
    MILESTONE ||--o{ CARRY_OVER : "receives"
```

*Figure 13 – Conceptual ERD, Cluster 5: Triangulation, Decision & Score*

**Entities Description**

| **\#** | **Entity**               | **Description**                                                                                                                                                                                                       |
|--------|--------------------------|-----------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| 1      | USER                     | Login account; holds no business data. Identifier: email.                                                                                                                                                             |
| 2      | ACCOUNT_ROLE             | One of the four account roles held by a user. Identifier: role name.                                                                                                                                                  |
| 3      | STUDENT                  | Student profile, one-to-one with USER. Identifier: student code.                                                                                                                                                      |
| 4      | LECTURER                 | Lecturer profile, one-to-one with USER. Identifier: lecturer code.                                                                                                                                                    |
| 5      | TERM                     | A capstone term with its baseline deadline. Identifier: term code.                                                                                                                                                    |
| 6      | TEAM                     | A capstone team of a term. Identifier: project code.                                                                                                                                                                  |
| 7      | MILESTONE                | An assessment milestone of a term; its type decides what is assessed and whether an outcome is produced. Identifier: term + sequence.                                                                                 |
| 8      | OGA_COMPONENT            | One OGA component of a term with its weight and floor, as set by the syllabus. Identifier: term + component code.                                                                                                     |
| 9      | REGISTRATION_VERSION     | A version of the registration form; version 1.0 is immutable and one version is the baseline. Identifier: team + version.                                                                                             |
| 10     | FEATURE                  | A feature committed in a registration version. Identifier: version + feature code.                                                                                                                                    |
| 11     | CHANGE_RECORD            | One Record of Changes line (Added, Modified, Deleted) linked to an action item. Identifier: version + line number.                                                                                                    |
| 12     | USE_CASE                 | A use case in the team’s use case register, with its transaction count and status. Identifier: team + use case code.                                                                                                  |
| 13     | DEMO_WORKFLOW            | A workflow the team will demonstrate; 4 to 7 workflows, frozen after Review 2. Identifier: team + workflow code.                                                                                                      |
| 14     | ASSESSMENT_FRAMEWORK     | An immutable version of the criteria for one milestone type; several milestones of several terms can use the same version; the Council 2 milestone has no framework of its own. Identifier: framework code + version. |
| 15     | REQUIRED_DOCUMENT        | A document tag that a milestone requires the team to submit. Identifier: milestone + tag.                                                                                                                             |
| 16     | CLAIM                    | One check: value type, operator, threshold, tolerance, consequence scope and ceiling. Identifier: framework + claim code.                                                                                             |
| 17     | CLAIM_SOURCE             | One pillar allowed to verify a claim: manual or derived, check key, level conversion thresholds. Identifier: claim + source.                                                                                          |
| 18     | STANDARD_REF             | A standard or official document that anchors a claim. Identifier: claim + standard.                                                                                                                                   |
| 19     | SCORE_COMPONENT          | A component of the defense scoring matrix: name, maximum score, weight, scoring scope, floor. Identifier: framework + component code.                                                                                 |
| 20     | TIME_SLOT                | A slot of a review day of a milestone. Identifier: milestone + date + slot number.                                                                                                                                    |
| 21     | AVAILABILITY             | A free slot declared by a lecturer or a team. Identifier: subject + slot.                                                                                                                                             |
| 22     | COUNCIL                  | A council of a milestone with every configured role. Identifier: milestone + council number.                                                                                                                          |
| 23     | COUNCIL_SLOT             | A council working in one slot in one room. Identifier: council + slot.                                                                                                                                                |
| 24     | ROOM                     | A room used for review sessions; deactivated, never deleted. Identifier: room code.                                                                                                                                   |
| 25     | REVIEW_SESSION           | One review of one team: status, time of judgment lock, demo SHA, cancellation reason. Identifier: council slot + team.                                                                                                |
| 26     | MINUTE_ENTRY             | One line of the session minutes, tied to its author; several members write at the same time. Identifier: session + sequence.                                                                                          |
| 27     | SUBMISSION               | The evidence set of a team at a milestone: status and assessed commit. Identifier: team + milestone.                                                                                                                  |
| 28     | ARTIFACT                 | An uploaded document with tag, version number and SHA-256. Identifier: submission + tag + version.                                                                                                                    |
| 29     | REPOSITORY               | The GitHub repository of a team. Identifier: team.                                                                                                                                                                    |
| 30     | COMMIT, PULL_REQUEST     | Repository activity, attributed to students through their GitHub username. Identifier: repository + SHA / number.                                                                                                     |
| 31     | ANALYTICS_SNAPSHOT       | Measures taken at the sealed commit, with the tool versions. Identifier: submission + time taken.                                                                                                                     |
| 32     | METRIC                   | Definition of a measure: formula, unit, better direction, claim it feeds. Identifier: metric key.                                                                                                                     |
| 33     | METRIC_VALUE             | Value of a metric for a team or a student at a snapshot. Identifier: snapshot + metric + subject.                                                                                                                     |
| 34     | AI_RUN                   | One AI run on a sealed evidence set: model, prompt version, tokens, cost. Identifier: submission + model + prompt version.                                                                                            |
| 35     | AI_CLAIM_RESULT          | AI result for a claim: value, confidence, rationale, at least one evidence location. Identifier: run + claim.                                                                                                         |
| 36     | AI_FINDING               | A finding reported by AI; status Open, Confirmed or Dismissed. Identifier: run + finding number.                                                                                                                      |
| 37     | CLAIM_OBSERVATION        | What one pillar says about one claim for a team or a student; keeps the initial value. Identifier: team or student + milestone + claim + source.                                                                      |
| 38     | CONTRIBUTION_DECLARATION | Contribution of one student at a milestone; shares total 100. Identifier: team + milestone + student.                                                                                                                 |
| 39     | OGA_SCORE                | Score of one OGA component for one student. Identifier: student + component.                                                                                                                                          |
| 40     | DEMO_ISSUE               | A defect found during the demo, with severity and reproduction steps. Identifier: session + issue number.                                                                                                             |
| 41     | ATTENDANCE               | Attendance of one student in one session. Identifier: session + student.                                                                                                                                              |
| 42     | CLAIM_RESULT             | Consolidated result of a claim: agreement status, final value, verdict, ceiling. Identifier: team or student + milestone + claim.                                                                                     |
| 43     | MILESTONE_DECISION       | Decision of a milestone for a team: minutes, outcome, revision deadline and the framework version used. Identifier: team + milestone.                                                                                 |
| 44     | DECISION_APPROVAL        | Signature of one council member; all signatures are cleared on rejection or edit. Identifier: decision + member.                                                                                                      |
| 45     | STUDENT_OUTCOME          | Outcome of one student with reason codes; never better than the team outcome. Identifier: decision + student.                                                                                                         |
| 46     | ACTION_ITEM              | A mandatory or recommended item with due date and response. Identifier: decision + item number.                                                                                                                       |
| 47     | DEFENSE_SCORE            | Score given by one council member to one student on one component. Identifier: session + scorer + student + component.                                                                                                |
| 48     | CARRY_OVER               | A failed item carried from one milestone to Council 2 with its evidence chain. Identifier: target milestone + team + source decision + item.                                                                          |

**Entity States**

The status values below are the business states of the main entities; the state machine diagrams of Report 4 use exactly the same names. Every state transition has an owning function.

| **Entity**                            | **States**                                                                       | **Owning function(s)**                                                 |
|---------------------------------------|----------------------------------------------------------------------------------|------------------------------------------------------------------------|
| MILESTONE                             | Draft · SlotRegistration · Scheduling · Submission · Reviewing · Closed          | FR-ACD-08; Scheduling → Submission by FR-SCH-10 (schedule publication) |
| ASSESSMENT_FRAMEWORK                  | Draft · Published · Archived                                                     | FR-FWK-04, FR-FWK-05                                                   |
| REGISTRATION_VERSION                  | Draft · Submitted · Approved · Baseline                                          | FR-REG-02 to FR-REG-05                                                 |
| SUBMISSION                            | Draft · Finalized · Sealed (an incomplete seal is a flag of Sealed, not a state) | FR-EVD-04, FR-EVD-05, FR-EVD-08                                        |
| REVIEW_SESSION                        | Scheduled · InProgress · Completed · Cancelled                                   | FR-OBS-10 (open, lock, close); FR-SCH-12 (cancel)                      |
| CLAIM_OBSERVATION                     | Declared · Confirmed · Recorded · Unavailable                                    | FR-OBS-01 to FR-OBS-07; FR-TRI-01; BR-34                               |
| CLAIM_RESULT                          | Pending · SingleSource · Consistent · Conflict · Resolved                        | FR-TRI-02, FR-TRI-04                                                   |
| AI_RUN                                | Queued · Running · Succeeded · Failed                                            | FR-AI-01, FR-AI-02                                                     |
| AI_FINDING                            | Open · Confirmed · Dismissed                                                     | FR-AI-03, FR-AI-04                                                     |
| MILESTONE_DECISION                    | Draft · PendingApproval · Approved · Published                                   | FR-TRI-06, FR-TRI-08, FR-TRI-09                                        |
| ACTION_ITEM                           | Open · Submitted · Verified · Rejected                                           | FR-TRI-07, FR-TRI-11, FR-TRI-12                                        |
| USE_CASE (team status)                | NotStarted · InProgress · Completed · Dropped                                    | FR-REG-06; BR-33                                                       |
| MILESTONE_DECISION (follow-up result) | Completed · Failed                                                               | FR-TRI-10                                                              |
| Outcome (team, student, effective)    | Pass · PassWithRevisions · RetakeDefense2 · Redo                                 | FR-TRI-05, FR-TRI-06; BR-28                                            |
| CARRY_OVER                            | Pending · Scheduled · Resolved · Failed                                          | FR-TRI-14                                                              |

Sections 3.2 to 3.13 specify the 98 functions of the platform in 12 modules: 85 Must, 12 Should and 1 Could. Function codes are permanent; a dropped function is marked deprecated and its code is never reused. Actor abbreviations: ADM Administrator, PM Program Manager, LEC Lecturer, SUP Supervisor, REV Reviewer, CHR Chair, SEC Secretary, CNC any council member of the session, LDR Student Leader, MEM Student Member, SYS platform module, All any signed-in user. Each module table is followed by the detailed specification of its key functions.

### 3.2 Authentication Feature (AUTH)

The university uses Google accounts, so Google sign-in is the primary way to sign in (BR-15); the password is only a fallback and belongs to the extensions.

| ID | Function | Actor | Priority | Requirement and Acceptance Criteria |
| --- | --- | --- | --- | --- |
| FR-AUTH-01 | Sign in with Google | All | Must | Sign in with Google OAuth (OIDC) for an account that has been provisioned. • An unknown email is refused with "Account has not been granted access" (BR-20). • The Google subject identifier is stored at the first sign-in; later sign-ins match on it, not on the email. • An inactive account is refused. |
| FR-AUTH-02 | Issue and rotate tokens | SYS | Must | Short-lived access token and rotating refresh token. • Access token 15 minutes; refresh token 7 days. • Reuse of a revoked refresh token revokes the whole token chain. |
| FR-AUTH-03 | Set and change fallback password | All | Should | Set or change a fallback password after signing in. • Password policy of NFR-06; changing the password revokes the other sessions. |
| FR-AUTH-04 | Sign in with password | All | Should | Sign in with email and password. • Five failed attempts lock the account for 15 minutes. • The error message never reveals whether the email exists. |
| FR-AUTH-05 | Reset password by email | All | Should | Reset the password through a link sent by email. • The link is valid for 30 minutes, single use, and only for an account that already has a password. |
| FR-AUTH-06 | Sign out | All | Must | Sign out. • The current refresh token is revoked. |

### 3.3 Users & System Administration Feature (USR)

Every account comes from import; there is no self-registration and no manual account creation (BR-06, BR-20). The module is used by the Administrator, but FR-USR-04 belongs to students and FR-USR-05 to every user. Profile data (name, major, cohort, department) come only from the import files; email, student code and lecturer code are the matching keys and never change.

| ID | Function | Actor | Priority | Requirement and Acceptance Criteria |
| --- | --- | --- | --- | --- |
| FR-USR-01 | Manage users and account roles | ADM | Must | Search, deactivate and reactivate users; assign account roles. • One person may hold several roles; the Administrator grants ProgramManager to an imported lecturer. The first Administrator is seeded at deployment. No hard delete. • "Editing" a user means changing the active status and the roles; profile data come only from import and are changed only by re-import. • Student and Lecturer roles are assigned only by import; the Administrator grants and revokes only Admin and ProgramManager. • ProgramManager is granted only to an account with a lecturer profile; Admin is never granted to an account with the Student role. • At least one active Administrator always remains: revoking the role from or deactivating the last Administrator is refused, also when done on oneself; the check and the write happen in one transaction. • Deactivation revokes every refresh token of the user. A user with active assignments can still be deactivated; the response lists those assignments so that the Program Manager can replace the person (FR-SCH-13). • Search by keyword (email, name, code), role, status and GitHub username, with paging. |
| FR-USR-02 | Manage system settings | ADM | Should | Manage system settings. • No secret is stored as a setting. • Deferred to the AI module: only a catalogue of keys declared by the code can be edited, with types and value limits; keys cannot be created or deleted. |
| FR-USR-03 | Search audit log | ADM | Must | Search the audit log. • Filter by user, entity type or a single record, action and period; old and new values are shown. • A period of at most 31 days is mandatory. • Results show the email and name of the actor, newest first. • Administrator only, because the audit log holds IP addresses and old values of every table. |
| FR-USR-04 | Declare GitHub username | LDR, MEM; ADM releases | Must | A student declares own GitHub username. • Unique across all students, case-insensitive; follows the GitHub naming rules (1 to 39 characters, letters, digits and single hyphens, no leading or trailing hyphen). • Can be changed at any time but not cleared; sealed measures are kept, a change applies to the next measurement. • A username taken by another account can be released by the Administrator with a mandatory reason, recorded in the audit log. • Whoever can see a team’s dashboard can see the usernames of that team; there is no free username lookup for non-administrators. |
| FR-USR-05 | Data-processing notice and acknowledgement | All; ADM authors | Must | Show the data-processing notice and record each person’s acknowledgement before first use and whenever the notice version changes. • The notice states what is stored, why, for how long, which documents and source code are sent to which LLM provider, and whom to contact; the Administrator writes it in five mandatory fields. • Until acknowledged, no other page is reachable; acknowledgements are stored per version and every version is kept unchanged. • A separate, optional research consent can be given or withdrawn on My account; refusing it never blocks use of the platform. • Version numbers are assigned by the platform; each version has an effective time. Before that time users are reminded and may acknowledge early but are not blocked; at most one pending version, which can be withdrawn before it takes effect. • The Administrator sees who has not acknowledged the current version, filtered by role. |
| FR-USR-06 | Export permission report | ADM; PM reads conflicts | Must | Export the permission report: who holds which role and which assignment, in which team and milestone. • One line per person × role or assignment, with team, milestone, role, grant date and account status. • A conflict section detects: a supervisor who is also a council member of the same team (BR-02); a role count that does not match the configured council roles; a team without exactly one leader; an inactive account with active assignments. • Filter by term, milestone, team and role; export to Excel and CSV; every export is stored and logged in the audit log. • Only the Administrator exports the file; the Program Manager reads the conflict section of the milestone being scheduled. |

#### 3.3.1 Export Permission Report (FR-USR-06)

- **Function trigger:** The Administrator opens the Permission report screen (SCR-12) and requests an export; the Program Manager opens the conflict section while scheduling a milestone.

- **Function description:**

  - **Actors/Roles:** Administrator; Program Manager (conflict section only).

  - **Purpose:** Make every role and assignment visible in one place and detect configuration errors before the sessions, because a violation of BR-02 invalidates the triangulation of that team.

- **Function Details:**

  - **Data Fields:** Person, account role or assignment, team, milestone, council role, grant date, account status; conflict type and description.

  - **Validation Rules:** Filters: term, milestone, team, role. Export formats: Excel and CSV.

  - **Business Rules (Normal Case):** The platform lists one line per person and role or assignment, evaluates the four conflict checks, stores the generated file with the exporting user and time, and records an Export entry in the audit log.

  - **Business Rules (Abnormal Case):** Conflicts found are highlighted with the rule they break; the Program Manager corrects them through manual scheduling or member replacement (FR-SCH-07, FR-SCH-13). A Program Manager cannot export the file.

### 3.4 Academic Setup & Milestone Chain Feature (ACD)

This module declares the procedure of the term. Changing milestones, council composition or OGA weights is a change of data, not a redeployment (NFR-21).

| ID | Function | Actor | Priority | Requirement and Acceptance Criteria |
| --- | --- | --- | --- | --- |
| FR-ACD-01 | Manage terms | PM | Must | Manage terms, including the baseline deadline. • End date after start date. • The Program Manager sets and extends the baseline deadline. • Switching AI per term stays with the Administrator (FR-AI-05). |
| FR-ACD-02 | Import team list | PM | Must | Import the team list of the term (teams, students, leader, supervisors). • Idempotent, matched on email, student code and project code; errors are reported per row and valid rows are still imported; existing lecturers are reused. • Re-import updates the name, major and cohort of existing students but never changes the email or student code. |
| FR-ACD-03 | Create and edit team manually | PM | Should | Create and edit a team manually. • Exactly one leader; at most two supervisors. |
| FR-ACD-04 | Configure milestone | PM | Must | Create and configure a milestone: type, outcome mode, assessment framework, council roles, deadlines, reviewer policy, slot rules. • The framework must be Published and of the same milestone type; defaults follow the Fall 2026 configuration (Appendix 5.5). • Editable while the milestone is Draft or SlotRegistration. • Milestone type takes five values (scope review, design review, eligibility, defense, second defense); a second-defense milestone declares its source milestone instead of a framework. • The milestone declares its order in the chain and its list of required documents (active document tags only). |
| FR-ACD-05 | Edit project description | LDR | Could | The Student Leader edits the project description. |
| FR-ACD-06 | Import lecturer list | ADM, PM | Must | Import the lecturer list. • Idempotent; missing lecturers are reported, never deactivated automatically. • Re-import updates the name and department of existing lecturers but never changes the email or lecturer code. |
| FR-ACD-07 | Configure OGA components | PM | Must | Configure the OGA components of the term (name, weight, floor) according to the syllabus in force. • Seeded from the syllabus; total weight = 100. • Locked once the term has its first OGA score. |
| FR-ACD-08 | Move milestone through lifecycle | PM | Must | Move a milestone through its lifecycle. • Mandatory order Draft → SlotRegistration → Scheduling → Submission → Reviewing → Closed, without skipping, for all five milestone types. • Draft → SlotRegistration requires a Published framework of the same type (or a source milestone of the same term for a second-defense milestone), configured council roles, generated time slots and a slot registration deadline. • SlotRegistration → Scheduling when the Program Manager closes registration; teams without the required slots and lecturers without any slot are listed first. • Scheduling → Submission happens automatically when the schedule is published (FR-SCH-10), so the submission window never opens before the schedule is known. • Submission → Reviewing when the earliest slot starts, or earlier by the Program Manager. • Reviewing → Closed only when every session is Completed or Cancelled and every decision is Published; otherwise the missing items are listed. • The only backward move is SlotRegistration → Draft, and only without availability. A Closed milestone is read-only; every transition is audited. |
| FR-ACD-09 | Clone milestone chain from previous term | PM | Must | Create the milestone chain of a new term by cloning it from an existing term, then edit it. • The target term must have no milestone yet. • Cloned: every milestone (type, order, outcome mode, reviewer policy, required team slots, teams per council slot, maximum sessions per lecturer, publication hours, finalize cut-off), its council roles, its required documents and the reference to the same Published framework version. • Not cloned: dates and deadlines, time slots, availability, councils, teams and results; every new milestone starts in Draft with empty dates. • The source milestone of a second-defense milestone is remapped to the corresponding milestone of the target term. • The Program Manager keeps the old framework version or points to a newer Published version of the same type; a Draft framework is never cloned. • After cloning, milestones can be added, removed or reordered; acceptance of NFR-21 is building the five-milestone Fall 2026 chain and a chain with a different number of milestones through configuration only. • Each clone records source term, target term, user, time and the milestones created, and is audited. No code change and no redeployment. |

#### 3.4.1 Clone Milestone Chain from Previous Term (FR-ACD-09)

- **Function trigger:** The Program Manager selects a source term and a target term on the Milestone chain screen (SCR-22) and starts the clone.

- **Function description:**

  - **Actors/Roles:** Program Manager.

  - **Purpose:** Let the program run the next term, whose regulation may have changed, without a code change: the chain is copied and then edited as data.

- **Function Details:**

  - **Data Fields:** Source term, target term, list of milestones with type, order, outcome mode, policies, council roles, required documents and framework version.

  - **Validation Rules:** The target term has no milestone. Only Published frameworks are referenced. Dates, slots, availability, councils, teams and results are not copied.

  - **Business Rules (Normal Case):** The platform copies every milestone in order, remaps the source milestone of the second-defense milestone into the target term, leaves every date empty and sets every milestone to Draft. The Program Manager may then keep or upgrade the framework version, and add, remove or reorder milestones.

  - **Business Rules (Abnormal Case):** If the target term already has a milestone, the clone is refused (MSG-ACD-01). If a referenced framework has been archived, the Program Manager must point the milestone to a Published version before Draft → SlotRegistration.

### 3.5 Scope & Traceability Feature (REG)

Assessment follows the chain feature → use case → design → test case → demo script. Without this module the platform would not know what the team promised in order to compare it with what was built.

| ID | Function | Actor | Priority | Requirement and Acceptance Criteria |
| --- | --- | --- | --- | --- |
| FR-REG-01 | Load registration form version 1.0 | PM, SUP | Must | Upload registration form version 1.0 with its feature list. • Created directly as Approved; can never be edited (BR-25). |
| FR-REG-02 | Create registration version and Record of Changes | LDR | Must | Create a new version from the latest one, edit features and write the Record of Changes. • Features are copied from the previous version. • Each change line is Added, Modified or Deleted and is linked to a Review 1 action item or states another reason. • Blocked once a baseline exists. |
| FR-REG-03 | Submit registration version | LDR | Must | Submit a version to the supervisor. • An attached file is mandatory; its SHA-256 is stored. |
| FR-REG-04 | Approve or return registration version | SUP | Must | Approve or return a submitted version. • Returning requires a comment. |
| FR-REG-05 | Mark baseline | SUP | Must | Mark an approved version as the baseline. • Only before the baseline deadline of the term; one baseline per team; the team is notified. |
| FR-REG-06 | Manage use case register | LDR | Must | Manage the use case register (code, name, feature, registered in Report 3, transaction count, status). • Once a baseline exists, the feature must belong to it. • A dropped or changed use case needs a note. • Editable until the evidence set of Council 1.1, the first binding milestone of the chain where claims B1 and B2 count use cases, is sealed. |
| FR-REG-07 | Confirm use case status | SUP | Must | Confirm the use case statuses of the team. • One by one or in bulk; a later status change clears the confirmation. |
| FR-REG-08 | Register demo workflows | LDR | Must | Register demo workflows with covered use cases, actor, precondition, expected result, presenter and duration. • 4 to 7 workflows; at least one with an exception path; every main actor appears (warning otherwise). |
| FR-REG-09 | Freeze demo workflow list | SYS, SUP, REV | Must | Freeze the workflow list when the Review 2 decision is published; afterwards changes need a note from the supervisor or a reviewer. • Changes after the freeze are recorded in the audit log. |
| FR-REG-10 | Traceability matrix | Assigned users | Must | Traceability matrix: baseline feature → use case → workflow → demo result, and baseline features without a completed use case. • Exportable; used in the evidence dossier. |

#### 3.5.1 Manage Registration Versions and Baseline (UC-03)

- **Function trigger:** The Student Leader creates a new registration version from the latest one; the Supervisor reviews a submitted version; the Program Manager or Supervisor loads version 1.0.

- **Function description:**

  - **Actors/Roles:** Student Leader, Supervisor; Program Manager (version 1.0 only).

  - **Purpose:** Manage the successive versions of the project scope until the Supervisor approves the baseline, which becomes the reference for the later milestones.

- **Function Details:**

  - **Data Fields:** Version number, feature list (code, actor, priority, in or out of scope), Record of Changes lines (Added, Modified, Deleted, linked action item or reason), attached file with SHA-256, return comment.

  - **Validation Rules:** An attached file is mandatory to submit. Returning requires a comment. No new version can be created once a baseline exists. Features in the use case register must belong to the baseline.

  - **Business Rules (Normal Case):** States: Draft → Submitted → Approved → Baseline. Version 1.0 is created as Approved and is immutable (BR-25). The Supervisor marks one approved version as the baseline before the baseline deadline, and the team is notified.

  - **Business Rules (Abnormal Case):** After the baseline deadline the baseline cannot be set (MSG-REG-01); the Program Manager may extend the deadline (FR-ACD-01). Deviations discovered after the baseline are not edited in the form; the team explains them through action item responses (BR-25).

### 3.6 Assessment Framework Feature (FWK)

This module makes the platform reusable across terms: changing the regulation without changing the code is the condition for running the next term.

| ID | Function | Actor | Priority | Requirement and Acceptance Criteria |
| --- | --- | --- | --- | --- |
| FR-FWK-01 | Create framework and define claims | PM | Must | Create a draft framework for a milestone type and define its claims (group, value type, scope, operator, threshold, tolerance, critical flag, ceiling, guidance). • Claim code unique within the framework. • A framework for the defense milestone type declares score components instead of ceilings: code, name, maximum score, weight, scoring scope (Team or Individual), floor; total weight = 100. |
| FR-FWK-02 | Define claim evidence sources | PM | Must | Define for each claim its sources (Internal, External, Industry), whether each is required, manual or derived, the check key and the level conversion thresholds of derived sources. • An Individual claim cannot have an AI Industry source (BR-22). • The check key must exist in the catalogue of rules, metrics or AI checks. |
| FR-FWK-03 | Anchor claim to standards | PM | Should | Anchor a claim to a standard or official document. • Shown on the recording screen. |
| FR-FWK-04 | Publish framework | PM | Must | Publish a framework after validation. • Every claim has at least one source; Number and YesNo claims have an operator and a threshold; ceilings only exist in eligibility frameworks. • A defense framework has at least one score component and total weight = 100; second-defense milestones have no framework of their own and reuse the criteria of the source milestone. • A Published framework is read-only (BR-21). |
| FR-FWK-05 | Create new framework version | PM | Must | Create a new version from an existing framework. • Deep copy; version + 1; status Draft. |
| FR-FWK-06 | Seed frameworks | SYS | Must | Provide the seed frameworks of the Fall 2026 milestones. • Loaded by an idempotent database seeder keyed by business key. • SE-REVIEW-1 v1 (11 claims) · SE-REVIEW-2 v1 (13 claims) · SE-COMMITTEE-1.1 v1 (25 claims). • SE-DEFENSE-1.2 v1 (scoring matrix) is seeded once the supervisor has confirmed the score components. |
| FR-FWK-07 | Criteria history | PM, SUP, CNC | Must | Show the version history of a framework, the differences between two versions, and which version was used for which decision. • Lists every version of a framework code in order with status, publisher, time and the version it supersedes. • Compares two versions: claims added, removed or changed, and for each changed claim the changed attributes (threshold, tolerance, ceiling, critical flag, sources, check key). • From a version: the milestones that used it and the published decisions based on it. From a published decision: the exact framework version used, stored when the decision was drafted, not re-read from the milestone. • Read-only; every change still goes through FR-FWK-05. Results of an earlier term remain explainable after thresholds change (BR-21). |

#### 3.6.2 Manage Assessment Framework (FR-FWK-01 to FR-FWK-05)

- **Function trigger:** The Program Manager opens the Framework list (SCR-17) and the Framework editor (SCR-18).

- **Function description:**

  - **Actors/Roles:** Program Manager.

  - **Purpose:** Define the assessment rules of each milestone type as versioned data.

- **Function Details:**

  - **Data Fields:** Claims (code, group, value type Level/YesNo/Number, scope, consequence scope, operator, threshold, tolerance, critical flag, ceiling, guidance); sources (pillar, required, manual or derived, check key, conversion thresholds); standard references; score components (code, name, maximum score, weight, scope, floor) and pass threshold for defense frameworks.

  - **Validation Rules:** Publish checks of FR-FWK-04; an Individual claim cannot use an AI source (BR-22); total component weight = 100.

  - **Business Rules (Normal Case):** States: Draft → Published → Archived. A Published framework is immutable (BR-21); changes are made in a new Draft version created by deep copy.

  - **Business Rules (Abnormal Case):** Publishing is refused while any validation fails, and the failing claims or components are listed.

#### 3.6.1 Criteria History (FR-FWK-07)

- **Function trigger:** The Program Manager, a Supervisor or a council member opens Criteria history (SCR-19) from a framework or from a published decision.

- **Function description:**

  - **Actors/Roles:** Program Manager, Supervisor, Council Member (read only).

  - **Purpose:** Keep every decision explainable with the criteria in force when it was made, even after the program changes the criteria for a later term.

- **Function Details:**

  - **Data Fields:** Framework code, version, status, publisher, publication time, superseded version; claim-level differences; milestones and decisions using a version.

  - **Validation Rules:** Read-only screen; no edit or delete action exists here.

  - **Business Rules (Normal Case):** The platform lists the versions of a framework, compares any two versions attribute by attribute, and links each version to the milestones and published decisions that used it. Each decision stores the framework identifier and version at drafting time.

  - **Business Rules (Abnormal Case):** If a milestone is later pointed to another framework version, decisions already drafted keep their stored version, so traceability is not broken.

### 3.7 Scheduling Feature (SCH)

Scheduling has two phases: phase 1 solves the hard constraints on people, phase 2 assigns rooms, because rooms are often allocated later (BR-16).

| ID | Function | Actor | Priority | Requirement and Acceptance Criteria |
| --- | --- | --- | --- | --- |
| FR-SCH-01 | Manage daily slot templates | ADM | Must | Manage the daily slot templates. • Already generated slots are not affected. |
| FR-SCH-02 | Generate slots for review days | PM | Must | Generate slots for the selected review days. • Five slots per day; no duplicates. |
| FR-SCH-03 | Register lecturer availability | LEC | Must | A lecturer registers free slots. • No limit on the number of slots; until the common deadline of the milestone. |
| FR-SCH-04 | Register team availability | LDR | Must | The team registers free slots. • Exactly the required number of team slots, saved in one transaction, before the common deadline. |
| FR-SCH-05 | Run phase-1 scheduling | PM | Must | Run phase-1 scheduling: form councils with all roles and place teams in slots and positions. • Hard constraints H1 to H9 (Appendix 5.4); every run is recorded and an infeasible run is explained. • Scheduling does not depend on submission: every team of the milestone except suspended teams is scheduled, also a team that has uploaded nothing; the schedule is applied and published before the submission window. |
| FR-SCH-06 | Compare and apply run | PM | Must | Compare runs and apply one run. • Only one applied run per phase; applying computes LockAt. • Applying does not change the milestone state; that belongs to FR-SCH-10. |
| FR-SCH-07 | Form councils and schedule manually | PM | Must | Form councils and place teams manually, or adjust an applied schedule. • Uses the same constraint validator as FR-SCH-05, 12 and 13; moving a team recomputes LockAt. |
| FR-SCH-08 | Manage rooms | PM | Should | Manage rooms. • Deactivate, never delete. |
| FR-SCH-09 | Phase-2 room assignment | PM | Should | Run phase-2 room assignment or assign rooms manually. • One room per council per slot; reports the number of room changes. |
| FR-SCH-10 | Publish schedule | PM | Must | Publish the schedule and send notifications. • Every council member and every team member is notified. • Requires the milestone in Scheduling with an applied phase-1 run or a complete manual schedule; publishing moves the milestone to Submission and opens the submission window (FR-ACD-08). • Room assignment is not a precondition; rooms can be added after publication (BR-16). |
| FR-SCH-11 | View own schedule | LEC, LDR, MEM | Must | View own schedule with role, time, room and council. |
| FR-SCH-12 | Cancel or reschedule session | PM | Must | Cancel or reschedule one review session. • Cancelling sets Cancelled with a mandatory reason; a Completed session cannot be cancelled, nor a session whose decision is Approved or Published. • Rescheduling moves the session to another council slot through the shared validator and recomputes LockAt. • An evidence set already Sealed stays unchanged even if the new LockAt is later (BR-19); the Program Manager is warned. • Both actions notify the team and the council and are audited. |
| FR-SCH-13 | Replace council member | PM | Must | Replace a council member after the schedule is applied. • Only while every session of that council is Scheduled. • Shared validator: BR-02 for every role, BR-12 for the Reviewer role according to the reviewer policy, role counts of the configured council roles, and H3. • Mandatory reason; audited; the old member, the new member and the teams concerned are notified. |

#### 3.7.1 Register Availability (UC-01)

- **Function trigger:** A lecturer or a Student Leader opens the availability screen (SCR-30 or SCR-52) while the milestone is in SlotRegistration.

- **Function description:**

  - **Actors/Roles:** Lecturer, Student Leader.

  - **Purpose:** Collect the free slots that the scheduler needs.

- **Function Details:**

  - **Data Fields:** Milestone, time slots selected, registration deadline.

  - **Validation Rules:** Lecturers: no limit (BR-03). Team: exactly the required number of slots (default 10), saved in one transaction (BR-04); only the Student Leader (BR-05).

  - **Business Rules (Normal Case):** The selection is saved before the common deadline and can be changed until then.

  - **Business Rules (Abnormal Case):** A team selection with a different number of slots is refused (MSG-SCH-01). After the deadline the selection is read-only; when the Program Manager closes registration, teams and lecturers that have not registered are listed.

#### 3.7.2 Generate and Apply Schedule (UC-02)

- **Function trigger:** The Program Manager runs the scheduler from Schedule runs & compare (SCR-25).

- **Function description:**

  - **Actors/Roles:** Program Manager; Email Service.

  - **Purpose:** Form councils with every configured role and assign teams to slots according to availability and the academic constraints.

- **Function Details:**

  - **Data Fields:** Review dates, time slots, councils and council roles (Reviewer, Chair, Secretary), teams per council slot, rooms, LockAt.

  - **Validation Rules:** Hard constraints H1 to H9; the council must match the configured composition of the milestone; every team of the milestone is scheduled regardless of submission.

  - **Business Rules (Normal Case):** Phase 1 forms councils and places teams; the Program Manager compares runs and applies one, which computes the LockAt of each team (00:00 UTC+7 on the review day, BR-18). Phase 2 assigns rooms (extension). Publishing notifies everyone and moves the milestone to Submission. Supervisors never sit on their own team’s council (BR-02); reviewer continuity follows the reviewer policy (BR-12).

  - **Business Rules (Abnormal Case):** An infeasible run names the blocking constraint. Manual council forming (FR-SCH-07) is always available as the fallback.

### 3.8 Evidence Management Feature (EVD)

Every tool evidence must be computed on one fixed set of documents and one fixed commit; if the team could still change them, AI, analytics and the council might be looking at three different things.

| ID | Function | Actor | Priority | Requirement and Acceptance Criteria |
| --- | --- | --- | --- | --- |
| FR-EVD-01 | Upload tagged document | LDR | Must | Upload a document with a tag; the platform assigns the version number. • Only while Draft and before LockAt. • SHA-256, size and type are stored; type and size follow NFR-07. |
| FR-EVD-02 | List and filter documents | LDR, MEM, SUP, CNC | Must | List documents, filtered by tag. • Unfiltered: newest first; by tag: highest version first; Latest and Final labels. • Council members see only Sealed sets (BR-24). |
| FR-EVD-03 | Download document | LDR, MEM, SUP, CNC | Must | Download with a file name generated by the platform. • {ProjectCode}_{Milestone}_{Tag}_v{N}.{ext} |
| FR-EVD-04 | Finalize evidence set | LDR | Must | Finalize the evidence set. • While Draft and before LockAt; lists the latest versions. • Locks documents only; the commit is captured at sealing. • Lists the required document tags that are still missing and warns, without blocking the finalize. |
| FR-EVD-05 | Seal evidence set | SYS | Must | Seal the evidence set of every scheduled team at LockAt. • Runs every 5 minutes; idempotent. • A set still Draft or empty is sealed with the auto-finalized flag. • If at least one required tag is missing or nothing was submitted, the set is sealed as incomplete; the team keeps its session and the submission claims receive a failing Industry observation from the derivation rules. • Captures the HEAD SHA of the default branch; triggers the analytics snapshot and the dossier. • A GitHub failure does not block sealing; cancelled sessions are skipped. |
| FR-EVD-06 | Manage document tags | ADM | Must | Manage document tags. • Deactivate only. |
| FR-EVD-07 | Register GitHub repository | LDR | Must | Register the GitHub repository. • Access is verified through the GitHub App; one active repository per team. |
| FR-EVD-08 | Unfinalize evidence set | LDR | Must | Unfinalize the evidence set. • While Finalized and before LockAt; the finalize time is cleared; audited. |

#### 3.8.1 Manage Team Evidence and Sealing (UC-04)

- **Function trigger:** The Student Leader uploads a document, finalizes or unfinalizes the set; the platform seals the set at LockAt.

- **Function description:**

  - **Actors/Roles:** Student Leader; GitHub API; sealing is a platform step.

  - **Purpose:** Collect, version and permanently seal the team’s tagged documents and the assessed commit, so that AI, analytics and the council all look at the same fixed evidence.

- **Function Details:**

  - **Data Fields:** Document tag (e.g. Report1, DemoScript), file, version number, SHA-256, size, type; finalize time; sealed commit SHA; incomplete flag.

  - **Validation Rules:** Accepted formats pdf, docx, pptx, xlsx, md, zip; at most 50 MB; type checked by file signature (NFR-07). One tag per upload; version = highest + 1 per tag (BR-17).

  - **Business Rules (Normal Case):** States: Draft → Finalized → Sealed. The Student Leader may finalize and unfinalize any number of times before LockAt; finalize locks the documents only. At LockAt the set is sealed, the latest versions are fixed and the HEAD commit is captured (BR-18). A sealed set never changes (BR-19).

  - **Business Rules (Abnormal Case):** Actions after LockAt are refused (MSG-EVD-01). A missing required document gives a warning at finalize (MSG-EVD-03) and an incomplete seal at LockAt; the team keeps its session. If the GitHub API fails during sealing, sealing still completes (NFR-10).

#### 3.8.2 Register GitHub Repository (FR-EVD-07)

- **Function trigger:** The Student Leader opens GitHub repository (SCR-54) and registers the team repository.

- **Function description:**

  - **Actors/Roles:** Student Leader; GitHub API.

  - **Purpose:** Link exactly one active repository per team through the GitHub App, which the Analytics Engine and the sealing job use.

- **Function Details:**

  - **Data Fields:** Repository owner and name, installation status, verification time.

  - **Validation Rules:** Access must be verified through the GitHub App, not a personal access token; one active repository per team. Students declare their GitHub usernames separately (FR-USR-04) so that commits are attributed to individuals.

  - **Business Rules (Normal Case):** The repository becomes active and is synchronized every 6 hours and on demand (FR-ANL-01).

  - **Business Rules (Abnormal Case):** If the GitHub App cannot access the repository, registration is refused with the reason; Industry claims depending on the repository become Unavailable until it is fixed (BR-34).

### 3.9 Council Session & Observations Feature (OBS)

People record their observations here. Without this module there would be nothing to compare with the tools, and the platform would become "AI grading", which BR-08 and BR-22 forbid.

| ID | Function | Actor | Priority | Requirement and Acceptance Criteria |
| --- | --- | --- | --- | --- |
| FR-OBS-01 | Record Internal judgments | SUP | Must | Record Internal judgments for the manual Internal claims of the milestone and confirm the team’s declarations. • Before the team’s LockAt; read-only after sealing (BR-40). • Level with a note; confirmation is time-stamped. • Includes each student’s attendance rate at supervisor meetings (claim S2). |
| FR-OBS-02 | Declare contribution table | LDR | Must | Declare the contribution table of the milestone (role, tasks, owned code paths, hours, share). • Total share = 100. • Owned code paths are glob patterns used by claim A1. • The supervisor confirms through FR-OBS-01. |
| FR-OBS-03 | Enter OGA scores | SUP | Must | Enter the OGA scores of Reports 1 to 7 for each student. • Scale 0 to 10. • Reports 1 to 6 are editable until the team’s Council 1.1 session starts; Report 7 until the Council 1.2 session starts (pending supervisor confirmation). • Shows the current OGA (BR-36) and warns about components below the floor. |
| FR-OBS-04 | Record External judgments | CNC | Must | Record External judgments for the manual External claims. • Tool evidence is hidden until the lock (BR-31); the lock itself belongs to FR-OBS-10. • An edit after the lock keeps the initial value and requires a note. |
| FR-OBS-05 | Record demo results | REV, SEC | Must | Record demo results per workflow and per use case, including the transaction check of three random use cases. • The platform proposes three random Completed use cases. • A use case counts as completed only if its demo passes (BR-33). • Records the SHA shown by the demo build and warns when it differs from the sealed commit (BR-42). |
| FR-OBS-06 | Record demo defects | SEC, REV | Must | Record defects found during the demo with severity, reproduction steps and screenshots. • Severity Minor, LogicError or ShowStopper; counts feed claims B3 and B4. |
| FR-OBS-07 | Record attendance | SEC | Must | Record attendance. • The absence reason is optional; feeds claim C5. |
| FR-OBS-08 | Generate evidence dossier | SYS | Must | Generate the evidence dossier for the council after sealing. • Traceability matrix, use case ratio, contribution share versus commit share, commit timeline, derived observations; AI results only if a run exists. • Readable by the council before the session; the Industry part stays hidden until the lock (BR-31). |
| FR-OBS-09 | Compute individual eligibility | SYS | Must | Compute the personal conditions (A3, S1, S2) as soon as data exist and warn the supervisor and the student. • Recomputed whenever OGA or attendance changes. • Warns when a condition fails; shown in the evidence dossier (BR-39). |
| FR-OBS-10 | Open, lock and close session | CNC | Must | Open and close a review session, and lock the initial judgments of the council. • Opening requires a Sealed evidence set and a council member of that session; status becomes InProgress. • At milestones with a Chair (eligibility, defense, second defense) only the Chair opens, locks and closes; at Review 1 and Review 2 any council member, and the action is attributed to that person. • Locking records the lock time, captures the initial value of every manual External observation, then reveals the Industry evidence and computes claim results (BR-31, FR-TRI-02). • Closing requires recorded attendance and locked judgments; a Completed session cannot be reopened; a Cancelled session cannot be opened. |
| FR-OBS-11 | Concurrent minutes | CNC | Must | Several council members write the minutes of one session on one screen at the same time, each line tied to its author. • The minutes are an ordered list of lines, each with author, creation time and last edit time. • Every council member of the session adds, edits and deletes own lines; the Chair and the Secretary may edit and delete every line, and each such edit records who made it. • A change appears on the other members’ screens within 2 s; the people currently in the session are shown. • Two people editing the same line: the second is refused with the current content, never silently overwritten. • On loss of connection the client keeps a local draft and resends it; no line already accepted by the server is lost. • The minutes become read-only when the session is Completed or its decision is Approved; they are loaded into the decision with each author’s name (FR-TRI-06). |

#### 3.9.1 Conduct Council Session (UC-05)

- **Function trigger:** The Chair (or, at Review 1 and Review 2, any council member) opens the session of a team from the Council session workspace (SCR-42).

- **Function description:**

  - **Actors/Roles:** Chair, Reviewer, Secretary.

  - **Purpose:** Run the live assessment: record attendance, demo results, defects, minutes and independent human judgments before triangulating with tool evidence.

- **Function Details:**

  - **Data Fields:** Attendance status, demo result per workflow and use case (passed or failed, transactions), defect severity (Minor, LogicError, ShowStopper) and reproduction steps, demo SHA, External judgments (level and note), minute lines with authors, initial values.

  - **Validation Rules:** The evidence set must be Sealed; the actor must be a council member of the session. Use cases count as completed only if their demo passes (BR-33).

  - **Business Rules (Normal Case):** States: Scheduled → InProgress → Completed. Blind-then-reveal: Industry evidence (AI and analytics) is hidden from the council until the initial judgments are locked (BR-31); locking captures the initial values, reveals the Industry column and computes the claim results. Any later edit keeps the initial value and requires a note. Closing requires attendance and locked judgments.

  - **Business Rules (Abnormal Case):** If the demo SHA differs from the sealed commit, the council is warned (BR-42, MSG-OBS-01). If two members edit the same minute line, the second edit is refused with the current content (MSG-OBS-02). A Cancelled session cannot be opened.

#### 3.9.2 Concurrent Minutes (FR-OBS-11)

- **Function trigger:** A council member opens the Minutes tab of SCR-42 for a session.

- **Function description:**

  - **Actors/Roles:** Council Member (Reviewer, Chair, Secretary).

  - **Purpose:** Let several members take notes in real time without blocking each other; at Review 1 and Review 2 there is no Secretary and both reviewers write the minutes.

- **Function Details:**

  - **Data Fields:** Line sequence, content, author, creation time, last edit time, last editor.

  - **Validation Rules:** Own lines only, except Chair and Secretary who may edit every line; optimistic concurrency per line; soft delete.

  - **Business Rules (Normal Case):** Each added or edited line is broadcast to the other members within 2 s (NFR-03) and the members present are shown. When the decision is drafted, the minutes are copied into it with each author’s name, giving the "who recorded it" step of the three-click trace (NFR-14).

  - **Business Rules (Abnormal Case):** Concurrent edits of the same line: the later one is refused with the current content. Connection loss: the local draft is resent on reconnection. After the session is Completed or the decision is Approved the minutes are read-only.

### 3.10 AI Assessment Feature (AI)

AI is advisory only: it runs on request, on sealed evidence, and every finding is confirmed or dismissed by a person.

| ID | Function | Actor | Priority | Requirement and Acceptance Criteria |
| --- | --- | --- | --- | --- |
| FR-AI-01 | Trigger AI run | SUP, CNC | Must | Trigger an AI run on a sealed evidence set. • Only while AI is enabled for the term. • A Succeeded run with the same submission, model and prompt version is reused unless a rerun is forced; runs are asynchronous with a visible status. • Council members may trigger a run at any time after sealing but cannot read the claim results and findings of the team they assess until the judgments are locked (BR-31); they only see the run status. • Supervisors are not limited this way, because the Internal pillar is locked at sealing (BR-40). |
| FR-AI-02 | Execute AI checks | SYS | Must | Execute the AI checks mapped in the framework and store one result per claim with value, confidence, rationale and at least one evidence location. • Checks: use case and transaction count in the SRS; use case ↔︎ code; SRS ↔︎ product; SDD ↔︎ code; report language; authenticity of the test report. • The output must match the JSON schema; otherwise the run is Failed. |
| FR-AI-03 | Report AI findings | SYS | Must | Report findings (document–code inconsistencies, risks, recommendations) linked to claims. • Each finding has a type, a severity and evidence. |
| FR-AI-04 | Confirm or dismiss finding | SUP; CNC after lock | Must | Confirm or dismiss a finding. • Records who and when; used to measure precision (NFR-22). • Council members can confirm or dismiss only after the judgments of that team’s session are locked; before that the request is refused (BR-31). |
| FR-AI-05 | Switch AI per term | ADM | Must | Switch AI on or off per term and show which data are sent to the provider. • On by default; when off, AI Industry observations are Unavailable, not a failure (BR-34). • Student emails and student codes are removed from prompts. |

#### 3.10.1 Run AI Checks (UC-06)

- **Function trigger:** A Supervisor or a council member clicks Run AI check on a sealed evidence set.

- **Function description:**

  - **Actors/Roles:** Supervisor, Council Member; LLM Provider (through the AI Assessment Service).

  - **Purpose:** Check document-to-code consistency (for example whether the use cases of the SRS exist in the code) and provide the AI part of the Industry pillar.

- **Function Details:**

  - **Data Fields:** Run status, model name, prompt version, tokens and estimated cost; per claim: value, confidence, rationale, evidence locations, AI-generated label; findings with type, severity, evidence and status (Open, Confirmed, Dismissed).

  - **Validation Rules:** Only on Sealed evidence (BR-14) and only when AI is enabled for the term. The response must match the JSON schema, otherwise the run is Failed. Student emails and codes are stripped from the prompt (NFR-26). A milestone budget blocks new runs when exceeded (NFR-27).

  - **Business Rules (Normal Case):** States: Queued → Running → Succeeded or Failed. AI evaluates artifacts, never individual students (BR-22). Code structure is first extracted deterministically and the model only matches documents against that list. Every finding needs human confirmation or dismissal (FR-AI-04).

  - **Business Rules (Abnormal Case):** If AI is disabled or the provider fails or times out, the AI observation is Unavailable; the claim is triangulated with the remaining sources and is shown as "Insufficient evidence" if a required source is missing, without penalising the team (BR-34, MSG-AI-01).

### 3.11 Analytics Engine Feature (ANL)

The Analytics Engine is deterministic and uses no AI, which is why it can stand as evidence before the council.

| ID | Function | Actor | Priority | Requirement and Acceptance Criteria |
| --- | --- | --- | --- | --- |
| FR-ANL-01 | Synchronize commits and pull requests | SYS | Must | Synchronize commits and pull requests. • Every 6 hours and on demand; incremental; aware of rate limits. |
| FR-ANL-02 | Snapshot at sealing | SYS | Must | Take a snapshot at sealing (GitHub, SonarQube, coverage). • Records the tool versions. |
| FR-ANL-03 | Repository analytics dashboard | SUP, PM, LDR, MEM; CNC after lock | Must | Dashboard: weekly commit distribution per student, actual versus declared contribution, share of reviewed pull requests, quality and coverage trends. • Merge commits are excluded. • Council members cannot see the dashboard of the team they assess until the judgments are locked (BR-31); afterwards they see everything. • Supervisors see it throughout the term on purpose (formative), because the Internal pillar is locked at sealing (BR-40). • A team sees only its own dashboard. |
| FR-ANL-04 | Early warnings before milestone | SYS | Should | Send early warnings to the supervisor and the team before each milestone. • Rules: commits concentrated on one person; commits concentrated in the last weeks; fewer than 20 use cases with 3 to 7 transactions; gap between declared and committed share. |

#### 3.11.1 Analytics Engine: Input, Processing and Output

- **Function trigger:** Scheduled synchronization every 6 hours, on-demand synchronization by a Supervisor or the Program Manager, and the snapshot at sealing.

- **Function description:**

  - **Actors/Roles:** Platform module (Analytics Engine); GitHub API, SonarQube.

  - **Purpose:** Provide deterministic, reproducible measurements that serve as one of the three pillars of a claim; the same input always gives the same result.

- **Function Details:**

  - **Data Fields:** Input: commits and pull requests of the registered repository, each student’s GitHub username, the contribution table (declared shares and owned code paths), SonarQube and coverage snapshots at the sealed commit. Output: per-student and per-team values for the contribution claims (C4, R2-05), code ownership (A1) and regular work (TC2), reference dashboards and early warnings.

  - **Validation Rules:** Each metric has a published definition (formula, unit, better direction, claim it feeds), following ISO/IEC/IEEE 15939. Merge commits are excluded. No threshold is hard-coded; thresholds live in the assessment framework (NFR-21).

  - **Business Rules (Normal Case):** Metric values become Industry observations of the claims through the derivation rules (FR-TRI-01). Analytics never scores and never concludes (BR-08); it does not penalise students automatically, the council reviews the data and asks questions.

  - **Business Rules (Abnormal Case):** If GitHub or SonarQube is unavailable, the affected Industry observations are Unavailable and the claims are shown as "Insufficient evidence"; sealing and decisions are not blocked (NFR-10, BR-34).

### 3.12 Triangulation & Decision Feature (TRI)

This is the core of the platform; the other eleven modules exist to give it data. Three rules: there is no average of the three pillars; the External value wins when sources agree (BR-33); and there is no leniency: the council chooses an outcome equal to or worse than the suggestion, never better, enforced by the backend (BR-28).

| ID | Function | Actor | Priority | Requirement and Acceptance Criteria |
| --- | --- | --- | --- | --- |
| FR-TRI-01 | Derive observations | SYS | Must | Derive observations from structured data and tool output. • Follows the derivation table of the framework; recomputed when source data change. |
| FR-TRI-02 | Compute claim results (TRI-2) | SYS | Must | Compute claim results with the TRI-2 algorithm. • Stores the algorithm version. • Recomputation for one team within 2 s (NFR-03). |
| FR-TRI-03 | Triangulation matrix | SUP, CNC, PM | Must | Show the triangulation matrix (claim × source) with evidence and verdict. • Conflict cells are highlighted; each cell opens its evidence in at most three clicks (NFR-14). • The Industry column is hidden from council members until the judgments are locked (BR-31). |
| FR-TRI-04 | Resolve source conflict | CNC | Must | Resolve a conflict by setting the final value with a note. • Mandatory before the decision is sent for approval at binding milestones (BR-32); a warning to confirm at Review 1 and Review 2. • Follows the partial-verification rule (BR-41). |
| FR-TRI-05 | Compute suggested outcome | SYS | Must | Compute the suggested outcome for the team and for each student. • Team: the worst ceiling among the team-scoped claims (BR-28). • Student: the worse of the team outcome and the student’s own ceiling (BR-35). • Lists the claims that cause each ceiling. • Runs only at milestones whose outcome mode is claim ceiling (BR-27). |
| FR-TRI-06 | Draft milestone decision | CNC | Must | Draft the decision: minutes, team outcome and each student’s outcome, revision deadline, action items. • Never better than the suggestion; a worse outcome needs a note; a student outcome is never better than the team outcome. • PassWithRevisions requires a deadline and at least one mandatory item. • At advisory milestones (Review 1 and Review 2) the decision record is created with outcome fields empty and no student outcomes; BR-28 does not apply. • At defense milestones the result comes from FR-TRI-13, not from FR-TRI-05. • The decision stores the framework identifier and version at drafting time (FR-FWK-07) and loads the minutes with each author’s name (FR-OBS-11). |
| FR-TRI-07 | Create action item | CNC | Must | Create action items (Mandatory or Recommended), optionally linked to a claim. |
| FR-TRI-08 | Approve decision | CNC | Must | Approve or reject the decision. • Approved when every member approves (BR-09); a rejection requires a comment and clears all signatures. |
| FR-TRI-09 | Publish decision | CNC | Must | Publish the decision and generate the minutes or the revision sheet. • The Program Manager is warned when the publication hours are exceeded (BR-29); the team is notified. • At defense milestones a score sheet is also generated. |
| FR-TRI-10 | Revision follow-up | SYS | Must | Run the follow-up at the revision due date. • All mandatory items Verified → Completed; otherwise Failed and the effective outcome becomes Redo for the team and every student (BR-30); the team and council are notified. |
| FR-TRI-11 | Respond to action item | LDR | Must | Respond to an action item with evidence. • Before the due date. |
| FR-TRI-12 | Verify response | REV (binding); SUP or REV (Review 1/2) | Must | Verify or reject a response. • Rejection requires a note. |
| FR-TRI-13 | Council 1.2 scoring and aggregation | CNC scores; SYS aggregates; PM views | Must | Each council member scores each student on each component of the scoring matrix; the platform aggregates with the configured formula and produces the score sheet and the final result. • Only at milestones whose outcome mode is score matrix; elsewhere the request is refused. • Matrix = score components of the framework × students of the team; each cell is one member’s score for one student on one component, with an optional note. Team-scoped components receive one score for the whole team. • Scoring opens only after the judgments of the session are locked (same rule as BR-31), so that scores are not anchored on tool evidence. • Before the session closes each member sees and edits only own scores; the Chair sees the whole matrix. • Aggregation: per student and component, the average of the members who scored; total = Σ(weight × component score) / Σ(weight) over components with scores; the formula version is stored. • Sending for approval is blocked while any component lacks the score of every member, or a mandatory claim is Pending or Conflict (BR-32). • Final result per student: Pass when the total reaches the pass threshold of the framework and no component is below its floor; otherwise RetakeDefense2. BR-35 still applies. • Claims of the milestone are still computed and shown in the triangulation matrix; the score is the result of the defense milestone, not an aggregated three-pillar score. • The score sheet is exportable; after publication each student sees only own scores (BR-23, BR-35). |
| FR-TRI-14 | Transfer failed items to Council 2 | PM; SYS | Must | Transfer the failed items of a team or a student to the second-defense milestone with their evidence chain. • Sources: a published Council 1.1 decision with outcome RetakeDefense2, or a RetakeDefense2 result at Council 1.2 (handling of a failed revision follow-up pending supervisor decision). • Each carry-over records target milestone, team, student (empty for team scope), source decision, the failed claim or score component codes, reason, user and time. • Council 2 uses the criteria of the failed milestone, read from the framework version used by the source decision; it has no criteria of its own. • The evidence chain is kept: the sealed evidence of the source milestone remains accessible from the Council 2 dossier and the old seal is never reopened (BR-19). • Transferred teams register slots and are scheduled like any other team; Council 2 assesses only the transferred items. • Status Pending → Scheduled → Resolved or Failed; the Program Manager sees the list filtered by reason; every transfer is audited and notifies the team and the supervisor. |

#### 3.12.1 Execute Triangulation Algorithm TRI-2 (Non-Screen Function)

- **Function trigger:** Automatically, whenever a claim observation is recorded, derived or modified.

- **Function description:**

  - **Actors/Roles:** Platform module (System Scheduler).

  - **Purpose:** Consolidate the observations of the Internal, External and Industry pillars into one claim result, without ever averaging the pillars into a score.

- **Function Details:**

  - **Data Fields:** Observations on one scale: Level Pass = 2, NeedsRevision = 1, Fail = 0; YesNo 1 or 0; Number as is. Result: status, final value, verdict, ceiling, algorithm version.

  - **Validation Rules:** Unavailable observations are ignored; tolerance applies to Number claims only.

  - **Business Rules (Normal Case):** Steps: (1) gather the observations of team or student × milestone × claim; (2) none, or a required source missing → Pending, shown as "Insufficient evidence" when caused by an unavailable tool; (3) one observation → SingleSource; (4) several → compare: Level and YesNo must be equal, Number within the tolerance; (5) agreement → Consistent, the External value is preferred as final value (BR-33); (6) disagreement → Conflict, final value empty until the council resolves it; (7) apply operator and threshold → verdict and ceiling; (8) store the algorithm version.

  - **Business Rules (Abnormal Case):** At binding milestones a decision cannot be sent for approval while a mandatory claim is Pending or Conflict (BR-32, MSG-TRI-01); at Review 1 and Review 2 this is a warning.

#### 3.12.2 Decide, Approve and Publish (UC-07)

- **Function trigger:** After conflicts are resolved, the council opens the Decision tab of SCR-42.

- **Function description:**

  - **Actors/Roles:** Chair, Reviewer, Secretary; Email Service.

  - **Purpose:** Draft the outcomes of the team and each student (or the score sheet at defense milestones), add action items, collect every signature and publish.

- **Function Details:**

  - **Data Fields:** Minutes with authors, suggested outcome and causing claims, team outcome, student outcomes with reason codes, outcome note, revision deadline, action items (Mandatory or Recommended, due date, linked claim), signatures, framework version used, score sheet.

  - **Validation Rules:** No mandatory claim Pending or Conflict at binding milestones (BR-32); outcome never better than the suggestion (BR-28, MSG-TRI-02); a worse outcome needs a note (MSG-TRI-03); student outcome never better than the team outcome (BR-35); PassWithRevisions needs a deadline and a mandatory item.

  - **Business Rules (Normal Case):** States: Draft → PendingApproval → Approved → Published. The decision is Approved when every member approves (BR-09) and must be published within the configured hours (default 48, BR-29). Publishing notifies the team; at Review 2 it freezes the demo workflows (FR-REG-09).

  - **Business Rules (Abnormal Case):** A rejection with a comment clears every signature and returns the decision to Draft. If publication is late the Program Manager is warned.

#### 3.12.3 Council 1.2 Scoring and Aggregation (FR-TRI-13)

- **Function trigger:** After the judgments of a defense session are locked, council members open the Scores tab of SCR-42.

- **Function description:**

  - **Actors/Roles:** Council Member (scores); platform (aggregates); Program Manager (views).

  - **Purpose:** Produce the final result of the defense milestone from the configured scoring matrix, where each member scores each student.

- **Function Details:**

  - **Data Fields:** Score components (code, name, maximum score, weight, scope, floor), pass threshold, member scores and notes, per-component averages, total score, formula version, final result.

  - **Validation Rules:** Only at score-matrix milestones (MSG-TRI-04 otherwise or before the lock); every component must have the score of every member before sending for approval (MSG-TRI-05).

  - **Business Rules (Normal Case):** Each member sees only own scores until the session closes; the Chair sees the whole matrix. The platform aggregates by the configured formula, computes Pass or RetakeDefense2 per student and generates the score sheet at publication.

  - **Business Rules (Abnormal Case):** A student whose result is RetakeDefense2 becomes a candidate for transfer to Council 2 (FR-TRI-14).

#### 3.12.4 Action Items, Follow-up and Transfer to Council 2 (UC-08)

- **Function trigger:** The Student Leader responds to an action item; a Reviewer or Supervisor verifies it; the platform runs the follow-up at the revision due date; the Program Manager transfers failed items.

- **Function description:**

  - **Actors/Roles:** Student Leader, Reviewer, Supervisor (Review 1 and Review 2), Program Manager; Email Service.

  - **Purpose:** Track mandatory revisions to closure and carry failed items into Council 2 with their evidence chain.

- **Function Details:**

  - **Data Fields:** Action item, response with evidence, verification result and note, revision due date, follow-up result (Completed or Failed), carry-over items.

  - **Validation Rules:** Responses before the due date; rejection requires a note; transfers only from published decisions.

  - **Business Rules (Normal Case):** States of an action item: Open → Submitted → Verified or Rejected. At the revision due date, if every mandatory item is Verified the follow-up is Completed; transferred items follow Pending → Scheduled → Resolved or Failed.

  - **Business Rules (Abnormal Case):** If a mandatory item is not Verified by the due date, the effective outcome becomes Redo for the team and every student automatically (BR-30).

### 3.13 Reporting Feature (RPT)

Views and exports are always limited to the requester’s assignments.

| ID | Function | Actor | Priority | Requirement and Acceptance Criteria |
| --- | --- | --- | --- | --- |
| FR-RPT-01 | Milestone progress dashboard | PM | Must | Progress dashboard per milestone. • Slots, evidence sets, observations, conflicts, decisions, outcomes. |
| FR-RPT-02 | Export milestone summary | PM | Should | Export the milestone summary. • Excel file of outcomes and action items. |
| FR-RPT-03 | View published decision | LDR, MEM | Must | The team views the published decision, action items and claim results. • Nothing is visible before publication (BR-23). • Each student sees the team outcome and own outcome, not other students’. • At score-matrix milestones each student sees own component scores and total, not the score given by each council member. |
| FR-RPT-04 | In-application notifications | SYS | Should | In-application notifications for the main events. • Registration opened, schedule published, 24 h before LockAt, sealed, decision published, action item due, follow-up result, session cancelled or moved, council member replaced, transfer to Council 2. |
| FR-RPT-05 | Export anonymised research dataset | PM | Should | Export the anonymised research dataset. • Per claim: source values, agreement status, initial versus final External value, AI confirmation; no names or codes, and raw sequential identifiers are not exported. • Contains only data of people who have all given research consent (FR-USR-05); excluded lines are counted in the accompanying report. • Each line includes the framework version, sealed commit, prompt version and AI model. |

## 4. Non-Functional Requirements

### 4.1 External Interfaces

This section specifies how TriAssess interacts with users, external software systems and data files.

- **User interface:** responsive web application usable from 360 px width (NFR-16); a whole council session is run on one page (SCR-42); user interface labels are in Vietnamese while technical terms stay in English. Minute lines are synchronized between council members in real time through a SignalR channel.

- **Interface 1 – Google OAuth 2.0 / OpenID Connect:** user authentication with the authorization code flow and PKCE.

- **Interface 2 – GitHub API (through a GitHub App):** commits, pull requests, HEAD SHA and access checks; HTTPS and JSON.

- **Interface 3 – SonarQube Web API:** code quality measures at a given commit; HTTPS and JSON.

- **Interface 4 – Coverage reports:** line and branch coverage parsed from Cobertura XML files produced by the team’s CI pipeline.

- **Interface 5 – LLM Provider:** AI consistency checks on documents and code; HTTPS and JSON with strict structured output validated against a schema; the provider sits behind an application interface (NFR-20).

- **Interface 6 – Email Service (SMTP over TLS):** password reset links and notifications.

- **Interface 7 – Team list Excel file:** project code, project name, student code, full name, email, leader flag, supervisor code and supervisor email.

- **Interface 8 – Lecturer list Excel file:** lecturer code, full name, email and department.

- **Interface 9 – File storage:** uploaded documents and generated reports, behind an interface (local disk in development, object storage in deployment); files are never served from the web root.

Integrations with GitLab or other repository hosts, the university Learning Management System and SAML are out of scope.

### 4.2 Quality Attributes

The 28 non-functional requirements are grouped according to ISO/IEC 25010:2023. Each one has a measurable threshold and a verification method. "p95" means that 95% of requests are faster than the threshold; it is used instead of the average because the slow tail is what disrupts a 45-minute council session.

##### 4.2.1 Performance Efficiency

| **ID** | **Requirement**                                                                                                                                   | **Verification Method**                             | **Priority** |
|--------|---------------------------------------------------------------------------------------------------------------------------------------------------|-----------------------------------------------------|--------------|
| NFR-01 | p95 ≤ 1 s for read APIs and ≤ 2 s for write APIs with 100 concurrent users.                                                                       | k6 load test on staging                             | Must         |
| NFR-02 | Phase-1 scheduling for 60 teams and 40 lecturers completes within 120 s.                                                                          | Benchmark                                           | Must         |
| NFR-03 | Claim results of one team are recomputed within 2 s after an observation changes; a minute line appears on the other members’ screens within 2 s. | Integration test; concurrency test with two clients | Must         |

##### 4.2.2 Security

| **ID** | **Requirement**                                                                                                                                                                                                                                                                                                                                                   | **Verification Method**                                                                                    | **Priority** |
|--------|-------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|------------------------------------------------------------------------------------------------------------|--------------|
| NFR-04 | Served only over HTTPS with HSTS enabled.                                                                                                                                                                                                                                                                                                                         | Configuration review                                                                                       | Must         |
| NFR-05 | Every endpoint checks both the account role and the assignment (team, milestone, council role), with tests for allowed and denied cases of each role. Returning data outside the requester’s scope is a defect. Industry endpoints (FR-ANL-03, FR-AI-01, FR-AI-04, FR-TRI-03, FR-TRI-13) additionally check that the judgments of that team’s session are locked. | Integration tests covering wrong role, right role with wrong assignment, and both right but not yet locked | Must         |
| NFR-06 | Passwords of at least 10 characters with letters and digits, hashed with PasswordHasher; temporary 15-minute lockout after 5 failed attempts; tokens stored as hashes.                                                                                                                                                                                            | Unit tests                                                                                                 | Must         |
| NFR-07 | Uploads limited to pdf, docx, pptx, xlsx, md and zip, at most 50 MB; type determined by file signature; never served from the web root.                                                                                                                                                                                                                           | Unit tests                                                                                                 | Must         |
| NFR-08 | Secrets only in environment variables or a secret store; never in the database, the repository or logs.                                                                                                                                                                                                                                                           | Secret scanning in CI                                                                                      | Must         |

##### 4.2.3 Reliability and Availability

| **ID** | **Requirement**                                                                                                                                                                           | **Verification Method**        | **Priority** |
|--------|-------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|--------------------------------|--------------|
| NFR-09 | The sealing job and the follow-up job are idempotent and catch up after a restart.                                                                                                        | Integration tests              | Must         |
| NFR-10 | Every outbound call has a timeout and retries; a failure of GitHub, SonarQube or the LLM never blocks sealing or decisions, and the affected claims are shown as "Insufficient evidence". | Unit tests with fakes          | Must         |
| NFR-11 | Availability ≥ 99% during milestone weeks between 07:00 and 21:00.                                                                                                                        | Uptime monitoring              | Must         |
| NFR-28 | Daily database backup, a rehearsed restore, an administration guide and a health endpoint.                                                                                                | Restore drill before the pilot | Must         |

##### 4.2.4 Integrity, Auditability and Traceability

| **ID** | **Requirement**                                                                                                                                                             | **Verification Method**            | **Priority** |
|--------|-----------------------------------------------------------------------------------------------------------------------------------------------------------------------------|------------------------------------|--------------|
| NFR-12 | SHA-256 for every file, checked again on download.                                                                                                                          | Unit tests                         | Must         |
| NFR-13 | Every change to a business table is recorded in the audit log; no hard delete.                                                                                              | Integration tests                  | Must         |
| NFR-14 | From a published decision to the claim, the value of each source, the person who recorded it, the AI rationale and evidence, the metric and the commit in at most 3 clicks. | Walk-through on the user interface | Must         |
| NFR-15 | Every AI-generated value shows its rationale, confidence, at least one evidence location and an "AI-generated" label.                                                       | UI tests                           | Must         |

##### 4.2.5 Usability, Maintainability and Portability

| **ID** | **Requirement**                                                                                                                                                     | **Verification Method**                                                                                                                | **Priority** |
|--------|---------------------------------------------------------------------------------------------------------------------------------------------------------------------|----------------------------------------------------------------------------------------------------------------------------------------|--------------|
| NFR-16 | Responsive from 360 px; a whole council session is recorded without leaving the session screen.                                                                     | Usability test with 5 lecturers                                                                                                        | Must         |
| NFR-17 | Architecture tests for layer boundaries; line coverage ≥ 70% in the Domain and Application layers; every application-enforced rule has a test.                      | CI quality gate                                                                                                                        | Must         |
| NFR-18 | OpenAPI documentation; a breaking change increments the API version.                                                                                                | CI                                                                                                                                     | Must         |
| NFR-19 | The development environment runs with docker compose up.                                                                                                            | Manual check                                                                                                                           | Should       |
| NFR-20 | GitHub integration through a GitHub App; the LLM sits behind an interface so that the provider can be replaced.                                                     | Code review                                                                                                                            | Must         |
| NFR-21 | Thresholds, ceilings, milestones, council composition, the number of milestones in the chain and the scoring matrix components can be changed without redeployment. | Acceptance test: build the five-milestone Fall 2026 chain and a chain with a different number of milestones through configuration only | Must         |

##### 4.2.6 Artificial Intelligence Quality and Ethics

| **ID** | **Requirement**                                                                                                                                                                                                                           | **Verification Method** | **Priority** |
|--------|-------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|-------------------------|--------------|
| NFR-22 | On the pilot sample, AI finding precision ≥ 0.70, where precision = Confirmed / (Confirmed + Dismissed) among findings reviewed by a person; AI values of Number claims fall within the tolerance of the final value for ≥ 75% of claims. | Pilot evaluation        | Must         |
| NFR-23 | p95 duration of one AI run ≤ 5 minutes for evidence sets up to 50 MB of documents.                                                                                                                                                        | Benchmark               | Must         |
| NFR-24 | Tests cover AI returning wrong data, empty output, slow responses, service unavailability and quota exhaustion; the platform stays usable.                                                                                                | Test report             | Must         |
| NFR-25 | Model name, prompt version and request/response logs are kept for the term; AI content is labelled; a person confirms or overrides it.                                                                                                    | Code review, UI tests   | Must         |
| NFR-26 | Student emails and codes are removed before sending to the LLM; the data sent are stated in the data-processing notice; AI can be switched off per term.                                                                                  | Code review             | Must         |
| NFR-27 | Tokens and estimated cost are logged per run; a milestone budget blocks new runs when exceeded.                                                                                                                                           | Unit tests              | Must         |

**Three system-wide constraints checked first in every code review**

| **ID** | **Constraint**                                                             | **Sign of a violation**                                                      |
|--------|----------------------------------------------------------------------------|------------------------------------------------------------------------------|
| NFR-05 | Every endpoint checks role and assignment                                  | A controller that checks only the Lecturer role without the assignment guard |
| NFR-13 | Every change goes to the audit log                                         | A write path that bypasses the interceptor (raw SQL, bulk update)            |
| NFR-21 | No hard-coded threshold, ceiling, slot time, weight or council composition | Constants such as 0.75, 20, "07:00" or 0.32 in the code                      |

## 5. Requirement Appendix

### 5.1 Business Rules

| **ID** | **Rule Definition**                                                                                                                                                                                                                                                                        |
|--------|--------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| BR-01  | Lecturer is the account role; Supervisor, Reviewer, Chair and Secretary are assignments based on the team or council context.                                                                                                                                                              |
| BR-02  | A supervisor never sits on the council of a team they supervise, in any role.                                                                                                                                                                                                              |
| BR-03  | Lecturers register their availability without any limit on the number of slots.                                                                                                                                                                                                            |
| BR-04  | Each team registers exactly the required number of team slots (10 by default) for each milestone, in one transaction, before the common deadline; only the Student Leader does this.                                                                                                       |
| BR-05  | Only the Student Leader performs the write actions of the team (slots, registration versions, use cases and workflows, contributions, documents, finalize and unfinalize, action item responses); members have read-only access.                                                           |
| BR-06  | Accounts are created only by import: teams, students, leaders and supervisors from the team file; lecturers from the lecturer file.                                                                                                                                                        |
| BR-07  | The three assessment pillars are Internal (team declarations and supervisor judgments), External (council observations) and Industry (Analytics Engine, system rules and AI Assessment Service).                                                                                           |
| BR-08  | People make every decision; tools (AI and analytics) only provide evidence.                                                                                                                                                                                                                |
| BR-09  | Council composition is configured per milestone (Fall 2026: Review 1 and Review 2 two reviewers; Council 1.1 Chair, Reviewer and Secretary; Council 1.2 and Council 2 proposed the same, pending supervisor confirmation). A decision is Approved only when every council member approves. |
| BR-10  | Daily slot templates: 07:00–09:15, 09:30–11:45, 12:30–14:45, 15:00–17:15, 18:15–20:30.                                                                                                                                                                                                     |
| BR-11  | Each council assesses at most 3 teams per slot (45 minutes per team) in one room; councils run in parallel.                                                                                                                                                                                |
| BR-12  | Reviewer continuity, applied to the Reviewer role only: Review 1 free; Review 2 keeps at least one reviewer of Review 1; Council 1.1 reviewers have not reviewed the team before.                                                                                                          |
| BR-13  | A team has at most two supervisors, one of them primary.                                                                                                                                                                                                                                   |
| BR-14  | AI checks run only on explicit request and only on sealed evidence.                                                                                                                                                                                                                        |
| BR-15  | Users sign in with Google; a fallback password is optional.                                                                                                                                                                                                                                |
| BR-16  | Rooms can be assigned or added after phase-1 scheduling (phase 2).                                                                                                                                                                                                                         |
| BR-17  | Documents are uploaded one tag at a time; the version is the highest version of that tag + 1, assigned under a row lock; earlier versions are kept.                                                                                                                                        |
| BR-18  | LockAt is 00:00 (UTC+7) on the day of the team’s session. Finalize and unfinalize are allowed any number of times before LockAt and lock the documents only; at LockAt the latest versions are sealed and the HEAD commit is captured.                                                     |
| BR-19  | A sealed evidence set never changes, even if the session is moved to a later slot.                                                                                                                                                                                                         |
| BR-20  | Only imported, active accounts can sign in; the first Administrator is seeded at deployment.                                                                                                                                                                                               |
| BR-21  | A Published framework is immutable; a milestone keeps the framework version configured for it.                                                                                                                                                                                             |
| BR-22  | AI assesses products and artifacts, never individual students.                                                                                                                                                                                                                             |
| BR-23  | Students see decisions, claim results and action items only after the decision is published.                                                                                                                                                                                               |
| BR-24  | Supervisors see draft submissions; council members see only sealed submissions.                                                                                                                                                                                                            |
| BR-25  | Registration form version 1.0 is never edited; the supervisor marks an approved version as the baseline before the term’s deadline; no version is created after the baseline, and later deviations are explained through action item responses.                                            |
| BR-26  | Teams register 4 to 7 demo workflows, at least one with an exception path, covering every main actor; the list is frozen when the Review 2 decision is published, and later changes need a note from the supervisor or a reviewer.                                                         |
| BR-27  | Advisory milestones (Review 1 and Review 2) produce minutes and action items, not outcomes; the decision record is kept with the outcome left empty.                                                                                                                                       |
| BR-28  | The suggested outcome is the worst ceiling among the unmet claims (Pass \< PassWithRevisions \< RetakeDefense2 \< Redo). The council may choose the suggested outcome or a worse one with a note, never a better one.                                                                      |
| BR-29  | An approved decision is published within the configured publication hours (48 h by default).                                                                                                                                                                                               |
| BR-30  | For PassWithRevisions, every mandatory action item must be Verified before the revision due date; otherwise the effective outcome becomes Redo automatically.                                                                                                                              |
| BR-31  | Blind-then-reveal: Industry evidence is hidden from council members until the initial judgments of the session are locked, on all three paths (Industry observations, AI results and findings, analytics dashboard).                                                                       |
| BR-32  | At binding milestones a decision cannot be sent for approval while a mandatory claim is Pending or Conflict; at advisory milestones this is a warning.                                                                                                                                     |
| BR-33  | A use case counts as completed only if its live demo passes; when sources agree, the External value is the final value.                                                                                                                                                                    |
| BR-34  | If AI is disabled or fails, its observation is Unavailable, not a failure; the claim is triangulated with the remaining sources without penalising the team.                                                                                                                               |
| BR-35  | Claim consequences are scoped: team-scoped ceilings limit the whole team, student-scoped ceilings limit only that student; a student’s outcome is never better than the team outcome.                                                                                                      |
| BR-36  | OGA is computed per student as the weighted average of the graded components: Σ(weight × score) / Σ(weight); Report 1–7 weights 4, 8, 16, 18, 18, 4, 32; every component must be ≥ 2.                                                                                                      |
| BR-37  | A student must attend at least 80% of the meetings with the supervisor (claim S2).                                                                                                                                                                                                         |
| BR-38  | Every user acknowledges the current data-processing notice, which describes the use of external AI providers, before using the platform.                                                                                                                                                   |
| BR-39  | Personal conditions (A3, S1, S2) are computed and shown before the session with a reason code; students who fail them still attend Council 1.1, where eligibility is formally assessed.                                                                                                    |
| BR-40  | Internal observations (supervisor judgments) become read-only when the evidence set is sealed.                                                                                                                                                                                             |
| BR-41  | When a conflict is resolved by checking deviating items, only verified items change the External value; a verdict relying on unverified items requires verification or a justification.                                                                                                    |
| BR-42  | The live demo runs on exactly the commit sealed at LockAt; reviewers record the SHA shown during the demo and a difference raises a warning.                                                                                                                                               |

### 5.2 Common Requirements

- **Data deletion:** no hard delete of assessment data; records are deactivated or soft-deleted to preserve history.

- **Time zone:** timestamps are stored in UTC and displayed in UTC+7.

- **Audit trail:** every change to a business table is captured by the persistence interceptor and written to the audit log (NFR-13).

- **Identifiers:** every business entity has a unique business key in addition to its technical key; requirement, rule and use case codes are never reused.

- **Password policy:** at least 10 characters with letters and digits; 5 failed attempts lock the account for 15 minutes (NFR-06).

- **Session management:** access tokens expire after 15 minutes; refresh tokens after 7 days, with rotation and chain revocation (FR-AUTH-02).

- **File uploads:** pdf, docx, pptx, xlsx, md and zip, at most 50 MB, type checked by file signature, never served from the web root, SHA-256 recorded and checked on download (NFR-07, NFR-12).

- **Data export:** milestone summary (FR-RPT-02), traceability matrix (FR-REG-10), permission report (FR-USR-06), score sheet (FR-TRI-09) and anonymised research dataset (FR-RPT-05).

- **Configuration as data:** thresholds, ceilings, slot times, weights, council composition and milestones are never hard-coded (NFR-21).

- **API design:** list and read operations share common query patterns; create, update and delete operations are explicit business commands; concurrent edits of observations and decisions are detected and never silently overwritten.

### 5.3 Application Messages List

| **\#** | **Message code** | **Message Type** | **Context**                            | **Content**                                                                                                                |
|--------|------------------|------------------|----------------------------------------|----------------------------------------------------------------------------------------------------------------------------|
| 1      | MSG-AUTH-01      | Inline (Error)   | Email not provisioned                  | Account has not been granted access.                                                                                       |
| 2      | MSG-AUTH-02      | Inline (Error)   | Wrong email or password                | Email or password is incorrect.                                                                                            |
| 3      | MSG-AUTH-03      | Inline (Error)   | Account temporarily locked             | Too many failed attempts. Please try again in 15 minutes.                                                                  |
| 4      | MSG-USR-01       | Modal            | Notice not acknowledged                | Please acknowledge the data-processing notice to continue.                                                                 |
| 5      | MSG-USR-02       | Toast (Error)    | Last active Administrator              | At least one active Administrator must remain.                                                                             |
| 6      | MSG-ACD-01       | Toast (Error)    | Clone into a term that has milestones  | The target term already has milestones. Choose a term without milestones.                                                  |
| 7      | MSG-SCH-01       | Toast (Error)    | Invalid team slot registration         | You must select exactly the required number of slots for the team.                                                         |
| 8      | MSG-EVD-01       | Toast (Error)    | Action after LockAt                    | Action denied. The submission has passed LockAt and is sealed.                                                             |
| 9      | MSG-EVD-02       | Toast (Error)    | Invalid file                           | Upload failed: only pdf, docx, pptx, xlsx, md and zip files up to 50 MB are supported.                                     |
| 10     | MSG-EVD-03       | Inline (Warning) | Required documents missing at finalize | Some required documents are missing. The evidence set will be sealed as incomplete if they are not uploaded before LockAt. |
| 11     | MSG-REG-01       | Toast (Error)    | Baseline deadline passed               | The baseline deadline has passed. Please justify changes through action items.                                             |
| 12     | MSG-OBS-01       | Alert (Warning)  | Demo SHA differs from sealed commit    | Warning: the demo SHA does not match the sealed repository commit.                                                         |
| 13     | MSG-OBS-02       | Toast (Warning)  | Minute line edited by another member   | This line was changed by another member. The latest content has been loaded.                                               |
| 14     | MSG-TRI-01       | Inline (Warning) | Pending or conflicting claims          | Cannot submit for approval while mandatory claims are Pending or in Conflict.                                              |
| 15     | MSG-TRI-02       | Inline (Error)   | Outcome better than suggested          | Invalid outcome. You cannot select an outcome better than the suggested ceiling.                                           |
| 16     | MSG-TRI-03       | Inline (Error)   | Worse outcome without note             | You must provide a justification note when selecting an outcome worse than suggested.                                      |
| 17     | MSG-TRI-04       | Inline (Error)   | Scoring not available                  | Scoring is available only at defense milestones after the judgments are locked.                                            |
| 18     | MSG-TRI-05       | Inline (Warning) | Incomplete score matrix                | Cannot submit for approval: every council member must score every component.                                               |
| 19     | MSG-AI-01        | Toast (Warning)  | AI unavailable or failed               | AI is disabled or the run failed. Triangulation continues with the remaining sources.                                      |

### 5.4 Other Requirements

**Constraints:**

- **C-1:** Clean Architecture with four projects (Domain, Application, Infrastructure, Api) and Domain-Driven Design; one monorepo containing backend, frontend and documents.

- **C-2:** The reusable libraries for repository activity and code quality do not reference the TriAssess domain.

- **C-3:** Schema changes only through Entity Framework Core migrations.

- **C-4:** Secrets are never stored in the database or the repository.

- **C-5:** OpenAPI contracts are defined before the frontend implementation.

- **C-6:** User interface labels are in Vietnamese; technical terms remain in English.

- **C-7:** All submitted academic documents and diagrams are in English.

- **C-8:** AI prompts, model parameters and model versions are version-controlled in the repository.

- **C-9 Technology:** .NET 8 / ASP.NET Core, EF Core and SQL Server; SignalR for real-time minutes; React 18 with TypeScript; GitHub App, SonarQube and an LLM behind an interface; xUnit, Playwright and k6 for testing; GitHub Actions and Docker for CI and deployment.

**Assumptions & Dependencies:**

- **A-1:** Lecturers and students use university Google Workspace accounts; otherwise the fallback password becomes Must.

- **A-2:** Teams host their repository on GitHub and can install the GitHub App with read access; otherwise repository-based claims become Unavailable.

- **A-3:** SonarQube (self-hosted or SonarCloud) and coverage reports per commit are produced by the team’s CI pipeline.

- **A-4:** An LLM provider quota and a token budget exist for the term; otherwise AI is switched off for the term and the platform keeps working (BR-34).

- **A-5:** The program confirms the holder of the Program Manager account before the pilot; this blocks the pilot, not development.

- **A-6:** Pilot data come only from consenting participants and are exported anonymised; the fallback is a simulated session on anonymised records.

- **A-7:** A staging environment with SQL Server and Docker is available to run k6 and Playwright.

- **A-8:** Where real data are not yet available, sample repositories and seed data are used.

- **A-9:** The structure of the team and lecturer import files is stable.

**Scheduling Constraints:**

- **H1:** one session per team per milestone.

- **H2:** the team is available.

- **H3:** every assigned council member is available.

- **H4:** a lecturer is in only one council slot at a time.

- **H5:** at most the configured number of teams per council slot (3 by default).

- **H6:** BR-02 for every council role.

- **H7:** BR-12 for the Reviewer role.

- **H8:** at most the configured maximum number of sessions per lecturer.

- **H9:** the number of members per role matches the configured council roles of the milestone.

- **Soft goals:** balanced workload, filled council slots, consecutive slots for a council in one day, fewer review days per lecturer. **Phase 2:** one room per council per slot, few room changes between consecutive slots, same building preferred.

**Open Issues Pending Supervisor Decision:**

| **\#** | **Issue**                                                                                                                                                                                                   | **Impact**                                                              |
|--------|-------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|-------------------------------------------------------------------------|
| 1      | Council composition and reviewer policy of Council 1.2 and Council 2 (proposed: Chair, Reviewer, Secretary; Free and KeepAtLeastOne).                                                                       | Configuration data of the two milestones; no code impact.               |
| 2      | Ceiling of claims A1 and A2: the syllabus states RetakeDefense2, the Council 1.1 guideline states Redo (currently Redo).                                                                                    | Blocks seeding of SE-COMMITTEE-1.1.                                     |
| 3      | Score components and pass threshold of SE-DEFENSE-1.2.                                                                                                                                                      | Blocks seeding of the Council 1.2 framework and real use of FR-TRI-13.  |
| 4      | Level conversion thresholds for TC2 and Industry metrics; tolerances of B1, B2 and C4; check keys of C1a and C3.                                                                                            | Blocks publishing SE-COMMITTEE-1.1.                                     |
| 5      | Approval of the 11 + 13 Review claims, the threshold of R2-05 and the proposed claim R1-12 (repository declared with usernames).                                                                            | Blocks seeding the two Review frameworks.                               |
| 6      | Required document tags of each milestone (proposed: Review 1 Report1–2; Review 2 Report3–4; Council 1.1 Report1–6, Slide, DemoScript; Council 1.2 Slide; Council 2 the sealed set of the source milestone). | Seed of required documents; no code impact.                             |
| 7      | Council 2 consistency: items from two source milestones, claims versus score components, whether a failed revision follow-up is transferred, and the final result when Council 2 is failed.                 | Detailed API of FR-TRI-14.                                              |
| 8      | Per-member judgments needed to compute council agreement (Krippendorff’s α) for RQ2; the current model keeps one External value per claim.                                                                  | One additional table and changes to FR-OBS-04 and FR-OBS-10 if adopted. |
| 9      | Deadline for entering the Report 7 OGA score (proposed: until the Council 1.2 session starts).                                                                                                              | Claims A3, S1 and B5 at Council 1.2.                                    |
| 10     | Who verifies action items when the reviewer is no longer available after the session (proposed: the Chair, or a replacement named by the Program Manager with a reason).                                    | Avoids an automatic Redo caused by an operational gap.                  |
| 11     | Anonymisation of identifiers in the research dataset; data retention period; verification that a GitHub username belongs to the student.                                                                    | FR-RPT-05, FR-USR-05, FR-USR-04.                                        |

### 5.5 Assessment Model

#### 5.5.1 Milestone Types and Outcome Modes

Each milestone declares a type (what is assessed) and an outcome mode (how the result is produced). Handlers read the outcome mode, so a new advisory milestone in a later term needs no code change.

| **Milestone type**    | **Fall 2026 milestone** | **Outcome mode** | **Output**                                                                                                           |
|-----------------------|-------------------------|------------------|----------------------------------------------------------------------------------------------------------------------|
| Scope review          | Review 1                | None             | Minutes and action items; no outcome (BR-27)                                                                         |
| Design review         | Review 2                | None             | Minutes, action items and the frozen demo workflow list                                                              |
| Eligibility committee | Council 1.1             | Claim ceiling    | Suggested outcome = worst ceiling of the claims (BR-28); the council chooses the same or worse                       |
| Defense committee     | Council 1.2             | Score matrix     | Score sheet and final result (FR-TRI-13)                                                                             |
| Second defense        | Council 2               | Score matrix     | Final result for the transferred items, on the criteria of the source milestone (FR-TRI-14); no framework of its own |

#### 5.5.2 Common Procedure of Every Milestone

| **Step**                              | **Milestone state**           | **Activities**                                                                                                                                     | **Functions**                                  |
|---------------------------------------|-------------------------------|----------------------------------------------------------------------------------------------------------------------------------------------------|------------------------------------------------|
| 0\. Configuration                     | Draft                         | Framework, council roles, required documents, deadlines; slot generation                                                                           | ACD-04, ACD-09, SCH-02                         |
| 1\. Scheduling                        | SlotRegistration → Scheduling | Availability, scheduling, applying a run, publication                                                                                              | SCH-03 to SCH-10                               |
| 2\. Submission and sealing            | Submission                    | Upload and finalize; sealing at LockAt with the commit; incomplete seal if documents are missing                                                   | EVD-01 to EVD-05, EVD-08; OBS-08               |
| 3\. Judgment recording                | Reviewing                     | Supervisor records Internal judgments before sealing; council opens the session, records attendance, demo, defects, External judgments and minutes | OBS-01 to OBS-07, OBS-10, OBS-11               |
| 4\. Lock, then tool evidence revealed | Reviewing                     | Judgments locked → initial values captured → Industry revealed, TRI-2 computed                                                                     | OBS-10; TRI-01, TRI-02; AI-01 to AI-04; ANL-03 |
| 5\. Conflict resolution               | Reviewing                     | Matrix; final value with a note (mandatory at binding milestones)                                                                                  | TRI-03, TRI-04                                 |
| 6\. Approval and publication          | Reviewing → Closed            | Draft, approve and publish; action items; scoring at defense milestones; transfer to the next milestone                                            | TRI-05 to TRI-09, TRI-13, TRI-14; REG-09       |

#### 5.5.3 Fall 2026 Milestone Chain

| **Milestone** | **Inputs**                                                   | **Criteria (framework)**                                                                                              | **Council**                           | **Reviewer policy**       |
|---------------|--------------------------------------------------------------|-----------------------------------------------------------------------------------------------------------------------|---------------------------------------|---------------------------|
| Review 1      | Registration form, Reports 1–2, repository, GitHub usernames | Scope clear, feasible, repository declared: SE-REVIEW-1 v1 (R1-01 to R1-11; R1-12 proposed)                           | 2 Reviewers                           | Free                      |
| Review 2      | SRS, SDD, use case register, action item responses           | Design matches requirements, items closed, code ownership confirmed: SE-REVIEW-2 v1 (R2-01 to R2-13)                  | 2 Reviewers                           | KeepAtLeastOne            |
| Council 1.1   | Sealed evidence set with commit                              | 25 claims: mandatory A1–A3, scope B1–B5, submission C1a–C5, per-student S1–S2, technical TC1–TC9: SE-COMMITTEE-1.1 v1 | Chair, Reviewer, Secretary            | AllNew                    |
| Council 1.2   | Consolidated record of the team                              | Configured scoring matrix; each member scores each student: SE-DEFENSE-1.2 v1                                         | Chair, Reviewer, Secretary (proposed) | Free (proposed)           |
| Council 2     | Failed items with their evidence chain                       | Criteria of the failed milestone                                                                                      | Chair, Reviewer, Secretary (proposed) | KeepAtLeastOne (proposed) |

#### 5.5.4 Results Carried Between Milestones

| **From**         | **To**                     | **What is carried**                                                                                                                                                 |
|------------------|----------------------------|---------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| Review 1         | Review 2                   | Action items with team responses and verification; each Record of Changes line is linked to the action item that caused it; at least one Review 1 reviewer is kept. |
| Review 2         | Council 1.1                | The demo workflow list frozen at publication of the Review 2 decision; mandatory features are those of the use cases in the frozen workflows.                       |
| Review 1–2       | Council 1.1                | Use case register, contribution tables, OGA scores of Reports 1–6.                                                                                                  |
| Council 1.1      | Council 1.2                | Teams with Pass, or PassWithRevisions whose follow-up is Completed; each student’s outcome (a student with Redo does not enter Council 1.2).                        |
| Council 1.1, 1.2 | Council 2                  | Failed items with their evidence chain and the framework version used.                                                                                              |
| Every milestone  | Later milestones and terms | The framework version used by each decision, so earlier results remain explainable.                                                                                 |

Outcome order from best to worst: Pass → PassWithRevisions → RetakeDefense2 → Redo. A Council 1.1 team with PassWithRevisions goes through the revision follow-up; Completed continues to Council 1.2, Failed becomes Redo. RetakeDefense2 at Council 1.1 or Council 1.2 leads to Council 2. Redo means no defense in this term.

[Diagram placeholder – to be drawn] Figure 14 – Flow Between Milestones • Review 1 → Review 2 → Council 1.1. • Council 1.1 outcomes: Pass → Council 1.2; PassWithRevisions → revision follow-up (Completed → Council 1.2, Failed → Redo); RetakeDefense2 → Council 2 (FR-TRI-14); Redo → no defense this term. • Council 1.2 results: Pass → final result; RetakeDefense2 → Council 2.

```mermaid
flowchart TB
    R1["Review 1<br/>(advisory)"]
    R2["Review 2<br/>(advisory)"]
    C11["Council 1.1<br/>(eligibility)"]
    Follow{"Revision<br/>follow-up"}
    C12["Council 1.2<br/>(defense)"]
    C2["Council 2<br/>(retake defense)"]
    Redo["Redo<br/>no defense this term"]
    Final["Final result"]

    R1 --> R2 --> C11

    C11 -->|Pass| C12
    C11 -->|PassWithRevisions| Follow
    C11 -->|"RetakeDefense2 (FR-TRI-14)"| C2
    C11 -->|Redo| Redo

    Follow -->|Completed| C12
    Follow -->|Failed| Redo

    C12 -->|Pass| Final
    C12 -->|RetakeDefense2| C2
```

*Figure 14 – Flow Between Milestones*

#### 5.5.5 Claim Catalogue

**SE-REVIEW-1 v1 – 11 claims (and R1-12 proposed)**

| **Code**         | **Claim**                                                                    | **Type · Scope**   | **Sources**                                               |
|------------------|------------------------------------------------------------------------------|--------------------|-----------------------------------------------------------|
| R1-01            | Overview slide covers Context, Problems, FR and NFR                          | YesNo · Team       | Internal · External                                       |
| R1-02            | Feature list has codes and Must/Should/Nice classification                   | YesNo · Team       | External                                                  |
| R1-03            | An explicit Out of scope section exists                                      | YesNo · Team       | Internal · External                                       |
| R1-04            | NFRs are written as measurable thresholds                                    | Level · Team       | Internal · External                                       |
| R1-05            | Each feature maps to an actor and a value                                    | Level · Team       | Internal · External                                       |
| R1-06            | 2–3 existing systems surveyed and the gap identified                         | Level · Team       | External                                                  |
| R1-07            | Effort estimated against members × remaining weeks                           | Level · Team       | Internal · External                                       |
| R1-08            | Scope fits 4–5 members (central claim of the milestone)                      | Level · Team       | Internal · External                                       |
| R1-09            | Reports 1 and 2 follow the university template                               | YesNo · Team       | External · Industry (system rule: tags in the sealed set) |
| R1-10            | Registration form has a Record of Changes (A/M/D) reviewed by the supervisor | YesNo · Team       | Internal (derived) · External                             |
| R1-11            | Every member understands the slide content                                   | Level · Individual | External                                                  |
| R1-12 (proposed) | Repository declared and every member has declared a GitHub username          | YesNo · Team       | Industry (system rule)                                    |

**SE-REVIEW-2 v1 – 13 claims**

| **Code** | **Claim**                                                                                      | **Type · Scope** | **Sources**                                      |
|----------|------------------------------------------------------------------------------------------------|------------------|--------------------------------------------------|
| R2-01    | Registration form baselined before the baseline deadline                                       | YesNo · Team     | Internal (derived) · External                    |
| R2-02    | Reports 1–4 updated according to the Review 1 minutes                                          | Level · Team     | Internal · External · Industry                   |
| R2-03    | Architecture component diagram, each block explained                                           | Level · Team     | Internal · External                              |
| R2-04    | ERD at all three levels (conceptual, logical, physical)                                        | Level · Team     | Internal · External                              |
| R2-05    | Contribution table of weeks 1–8 matches the evidence (largest gap ≤ threshold)                 | Number · Team    | Internal · Industry (commit share, not required) |
| R2-06    | State machine diagram for every main entity with a status                                      | Level · Team     | Internal · External                              |
| R2-07    | Activity diagrams with swimlanes for every main business flow                                  | Level · Team     | Internal · External                              |
| R2-08    | Third-party services, technology, DevOps and environment tables complete                       | YesNo · Team     | Internal · External                              |
| R2-09    | Valid demo workflow list: 4–7, at least one exception path, main actors covered, 12–18 minutes | YesNo · Team     | Internal (derived) · External                    |
| R2-10    | Each workflow traceable to activity diagram, test cases and user manual                        | Level · Team     | Internal · External                              |
| R2-11    | Consistency between diagrams                                                                   | Level · Team     | Internal · External                              |
| R2-12    | Diagrams made with one tool, UML 2.5.1, source files in the repository                         | Level · Team     | Internal · External                              |
| R2-13    | AI Usage Declaration section in Report 2                                                       | YesNo · Team     | Internal · External                              |

**SE-COMMITTEE-1.1 v1 – 25 claims**

| **Code**       | **Condition**                                                     | **Scope · Consequence scope** | **Ceiling if not met**                            |
|----------------|-------------------------------------------------------------------|-------------------------------|---------------------------------------------------|
| A1             | Documents and software made by the team; each member can prove it | Individual · Team             | Redo (pending)                                    |
| A2             | At least one complete use case demonstrated                       | Team · Team                   | Redo (pending)                                    |
| A3             | No OGA component below 2/10                                       | Individual · Student          | Redo for that student                             |
| B1             | ≥ 75% of the use cases registered in Report 3 completed           | Team · Team                   | RetakeDefense2                                    |
| B2             | ≥ 20 medium use cases (3–7 transactions) completed                | Team · Team                   | RetakeDefense2                                    |
| B3             | At most 3 serious logic errors                                    | Team · Team                   | RetakeDefense2                                    |
| B4             | At most 1 show-stopper                                            | Team · Team                   | RetakeDefense2                                    |
| B5             | Not the whole team with current OGA below 5                       | Team · Team                   | RetakeDefense2                                    |
| C1a            | Reports 1–6 complete                                              | Team · Team                   | PassWithRevisions                                 |
| C1b            | Reports written in English                                        | Team · Team                   | PassWithRevisions                                 |
| C2             | Installable on a clean machine following the team’s guide         | Team · Team                   | PassWithRevisions                                 |
| C3             | Slides and demo script submitted in advance                       | Team · Team                   | PassWithRevisions                                 |
| C4             | Task assignment table and contribution evidence                   | Team · Team                   | PassWithRevisions                                 |
| C5             | 4–5 members, all present                                          | Team · Team                   | PassWithRevisions                                 |
| S1             | Student’s current OGA ≥ 5                                         | Individual · Student          | Redo for that student                             |
| S2             | Attendance ≥ 80% of supervisor meetings                           | Individual · Student          | Redo for that student                             |
| TC1            | Project introduction and problem statement                        | Team · Team                   | Revise → PassWithRevisions; Fail → RetakeDefense2 |
| TC2            | Project plan and management                                       | Team · Team                   | Revise → PassWithRevisions; Fail → RetakeDefense2 |
| TC3 (critical) | SRS matches the product                                           | Team · Team                   | Revise or Fail → RetakeDefense2                   |
| TC4            | SDD matches the source code                                       | Team · Team                   | Revise → PassWithRevisions; Fail → RetakeDefense2 |
| TC5            | Testing                                                           | Team · Team                   | Revise → PassWithRevisions; Fail → RetakeDefense2 |
| TC6            | User and installation guides                                      | Team · Team                   | Revise → PassWithRevisions; Fail → RetakeDefense2 |
| TC7 (critical) | Implementation and product demo                                   | Team · Team                   | Revise or Fail → RetakeDefense2                   |
| TC8            | Presentation skills                                               | Team · Team                   | Revise → PassWithRevisions; Fail → RetakeDefense2 |
| TC9 (critical) | Questions and individual responsibility                           | Individual · Team             | Revise or Fail → RetakeDefense2                   |

**Scope** is the level at which a claim is assessed; **consequence scope** is who bears its ceiling. A1 and TC9 are assessed per student but the whole team bears the ceiling; A3, S1 and S2 are assessed per student and only that student bears it (BR-35).

**SE-DEFENSE-1.2 v1 – scoring matrix**

The Council 1.2 framework declares score components instead of claims with ceilings: code and name (for example presentation, demo, questions, document quality), maximum score, weight (total 100), scoring scope (Team or Individual), floor, and the pass threshold of the total. The concrete components are pending supervisor confirmation and are then seeded as configuration data (FR-FWK-06).

#### 5.5.6 The Three Locks

| **Lock**              | **Time**                     | **Who is locked out of what**                                                                                          | **Rule**     |
|-----------------------|------------------------------|------------------------------------------------------------------------------------------------------------------------|--------------|
| 1\. Sealing           | LockAt of the team           | The team cannot change its documents or the assessed commit                                                            | BR-18, BR-19 |
| 2\. Internal pillar   | At sealing                   | The supervisor can no longer edit Internal judgments                                                                   | BR-40        |
| 3\. Initial judgments | Judgment lock of the session | Before: the council cannot see Industry evidence. After: everything is visible, but every edit keeps the initial value | BR-31        |

Locks 2 and 3 work in opposite directions for the same purpose: nobody can adjust their own pillar after seeing another pillar. Council 1.2 scoring also starts only after lock 3. The initial values captured at lock 3 are what the research question RQ2 measures: on how many claims, and in which direction, verdicts change once analytics and AI evidence is revealed.

### 5.6 Requirements Traceability

Every use case is realised by at least one function, and 90 of the 98 functions belong to a use case. The other eight are not drawn as use cases: three technical functions (FR-AUTH-02 token mechanism, FR-FWK-06 seeder, FR-RPT-04 cross-cutting notifications) and five background functions of platform modules (FR-EVD-05, FR-TRI-01, FR-TRI-10, FR-ANL-02, FR-ANL-04); the scheduled part of FR-ANL-01 also runs in the background. FR-TRI-02 and FR-OBS-09 are computation steps inside other use cases.

| **Use Case** | **Name**                                  | **Functions (FR-)**                                        |
|--------------|-------------------------------------------|------------------------------------------------------------|
| UC-D01       | Sign in and manage account                | AUTH-01, AUTH-03 to AUTH-06; USR-04, USR-05                |
| UC-D02       | Manage users and roles                    | USR-01, USR-03, USR-06                                     |
| UC-D03       | Configure system settings                 | USR-02, USR-05; AI-05; EVD-06; SCH-01                      |
| UC-D04       | Manage assessment frameworks              | FWK-01 to FWK-05, FWK-07                                   |
| UC-D05       | Import lecturers and teams                | ACD-02, ACD-03, ACD-06                                     |
| UC-D06       | Configure term and milestone chain        | ACD-01, ACD-04, ACD-07, ACD-08, ACD-09                     |
| UC-D07       | Manage rooms                              | SCH-08                                                     |
| UC-D08       | Register availability                     | SCH-03, SCH-04                                             |
| UC-D09       | Generate and apply schedule               | SCH-02, SCH-05, SCH-06, SCH-09, SCH-10                     |
| UC-D10       | Adjust schedule manually                  | SCH-07, SCH-12, SCH-13                                     |
| UC-D11       | View own schedule                         | SCH-11                                                     |
| UC-D12       | Prepare and submit registration version   | REG-02, REG-03                                             |
| UC-D13       | Review registration versions and baseline | REG-01, REG-04, REG-05                                     |
| UC-D14       | Maintain team declarations                | ACD-05; REG-06, REG-08, REG-09; OBS-02                     |
| UC-D15       | Manage team evidence                      | EVD-01, EVD-04, EVD-07, EVD-08                             |
| UC-D17       | Record Internal assessment                | REG-07; OBS-01, OBS-03 (OBS-09 inside)                     |
| UC-D18       | Monitor supervised teams                  | REG-10; EVD-02, EVD-03; ANL-01 (on demand), ANL-03; TRI-03 |
| UC-D19       | View team progress                        | REG-10; EVD-02, EVD-03; ANL-03                             |
| UC-D20       | Monitor progress and export reports       | RPT-01, RPT-02, RPT-05; ANL-01 (on demand), ANL-03; TRI-03 |
| UC-D21       | Run AI checks                             | AI-01 to AI-04                                             |
| UC-D23       | Review evidence dossier                   | EVD-02, EVD-03 (sealed only); OBS-08; REG-10               |
| UC-D24       | Conduct council session                   | OBS-10, OBS-11; TRI-02 (inside)                            |
| UC-D25       | Record council observations               | OBS-04 to OBS-07                                           |
| UC-D26       | Resolve claim conflicts                   | TRI-03, TRI-04 (TRI-02 inside)                             |
| UC-D27       | Decide and publish outcome                | TRI-05 to TRI-09, TRI-13; REG-09                           |
| UC-D28       | View published results                    | RPT-03                                                     |
| UC-D29       | Respond to action items                   | TRI-11                                                     |
| UC-D30       | Verify action item responses              | TRI-12                                                     |
| UC-D31       | Transfer failed items to Council 2        | TRI-14                                                     |
