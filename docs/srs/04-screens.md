# SRS §3.1.1–3.1.3 — Screens, Descriptions, Authorization

*Nguồn: trích nguyên văn từ `Report3_Software_Requirement_Specification.docx`, Record of Changes 29/10/2026 (tài liệu không ghi số phiên bản bên trong). Không dịch, không diễn giải. Nếu lệch so với SRS thì SRS đúng.*

### 3. Functional Requirements


#### 3.1 System Functional Overview


##### 3.1.1 Screens Flow

The screens are organised by area. After sign-in every user passes the data-processing notice screen, then reaches a home dashboard whose content depends on the account role. Each screen has a permanent code (SCR-nn).

> [Diagram placeholder – to be drawn] Figure 8 – Screens Flow
> • Sign in (SCR-01) → Data-processing notice (SCR-02, blocking until the current version is acknowledged) → Home dashboard (SCR-03).
> • Common: My account (SCR-04), Notifications (SCR-05).
> • Admin area: SCR-10 Users & roles → SCR-11 User detail; SCR-12 Permission report; SCR-13 Audit log; SCR-14 System settings; SCR-16 Artifact tags & slot templates.
> • Program Manager area: SCR-15 Terms & OGA; SCR-17 Framework list → SCR-18 Framework editor → SCR-19 Criteria history; SCR-20 Imports; SCR-21 Teams; SCR-22 Milestone chain → SCR-23 Milestone configuration; SCR-24 Rooms; SCR-25 Schedule runs → SCR-26 Schedule board; SCR-27 Progress; SCR-28 Exports; SCR-29 Carry-over to Council 2.
> • Lecturer area: SCR-30 Availability; SCR-31 My schedule; Supervisor: SCR-32 Supervised teams → SCR-33, SCR-34, SCR-35, SCR-36; Council Member: SCR-40 My sessions → SCR-41 Evidence dossier → SCR-42 Council session workspace.
> • Student area: SCR-50 to SCR-58.

*Figure 8 – Screens Flow*

Two navigation rules enforced by the backend, not only by the user interface

SCR-02 is a blocking screen. Every request except sign-in and the notice itself is refused until the user acknowledges the current notice version (BR-38). A new version blocks again once it becomes effective.

SCR-42 runs a whole 45-minute session on one page (NFR-16): attendance, demo, defects, judgments, minutes, lock, triangulation matrix, conflict resolution, scores and decision are tabs of the same screen.


##### 3.1.2 Screen Descriptions

| # | Feature | Screen | Description |
|---|---|---|---|
| 1 | Common | SCR-01 Sign in | Google sign-in for provisioned accounts; fallback password sign-in and password reset (extension). |
| 2 | Common | SCR-02 Data-processing notice | Shows the current notice and records the acknowledgement per version, with the optional research consent; blocks every other screen until acknowledged. |
| 3 | Common | SCR-03 Home dashboard | Role-dependent landing page: own schedule; milestone progress for the Program Manager. |
| 4 | Common | SCR-04 My account | Set or change the fallback password, declare the GitHub username (students), change the research consent. |
| 5 | Common | SCR-05 Notifications | In-application notifications for the main workflow events. |
| 6 | Administration | SCR-10 Users & roles | Search users by keyword, role, status and GitHub username; grant or revoke Admin and ProgramManager. |
| 7 | Administration | SCR-11 User detail | Edit the profile, reset the password, deactivate or reactivate a user, manage account roles, release a GitHub username that is taken, list active assignments. |
| 8 | Administration | SCR-12 Permission report | Who holds which role and assignment, with conflict checks; export to Excel and CSV. |
| 9 | Administration | SCR-13 Audit log | Search the audit log by user, entity type or record, action and period (max. 31 days); old and new values. |
| 10 | Administration | SCR-14 System settings | Author data-processing notice versions and see who has not acknowledged; switch AI per term; system settings (extension). |
| 11 | Administration | SCR-16 Artifact tags & slot templates | Manage document tags (deactivate only) and the daily slot templates. |
| 12 | Program configuration | SCR-15 Terms & OGA components | Manage terms and the baseline deadline; configure OGA components with weights and floors. |
| 13 | Program configuration | SCR-17 Framework list | List frameworks by milestone type and status; publish; create a new version. |
| 14 | Program configuration | SCR-18 Framework editor | Edit claims, evidence sources, standard references and score components of a draft framework. |
| 15 | Program configuration | SCR-19 Criteria history | Read-only version history of a framework, comparison of two versions, milestones and decisions that used each version. |
| 16 | Program configuration | SCR-20 Import lecturers & teams | Upload the lecturer list and the team list; per-row error report. |
| 17 | Program configuration | SCR-21 Teams | View teams; create and edit a team manually (extension). |
| 18 | Program configuration | SCR-22 Milestone chain | View and order the milestones of a term; clone the chain from a previous term. |
| 19 | Program configuration | SCR-23 Milestone configuration & lifecycle | Configure one milestone (type, outcome mode, framework, required documents, council roles, deadlines, policies) and move it through its lifecycle. |
| 20 | Scheduling | SCR-24 Rooms | Add and deactivate rooms (extension). |
| 21 | Scheduling | SCR-25 Schedule runs & compare | Generate slots, run the solver, explain an infeasible run, compare runs, apply one, run room assignment, publish. |
| 22 | Scheduling | SCR-26 Schedule board | Manual council forming and adjustment, cancel or reschedule a session, replace a council member. |
| 23 | Monitoring | SCR-27 Milestone progress dashboard | Slots, evidence sets, observations, conflicts, decisions and outcomes of a milestone; analytics; triangulation matrix. |
| 24 | Monitoring | SCR-28 Exports | Export the milestone summary and the anonymised research dataset (extension). |
| 25 | Monitoring | SCR-29 Carry-over to Council 2 | Teams and students whose failed items must go to Council 2, filtered by reason; transfer with the evidence chain. |
| 26 | Lecturer | SCR-30 Register availability | Lecturer selects free slots of a milestone before the common deadline. |
| 27 | Lecturer | SCR-31 My schedule | Own sessions with role, time, room and council (also for students). |
| 28 | Supervisor | SCR-32 Supervised teams | List of supervised teams with individual eligibility warnings and traceability. |
| 29 | Supervisor | SCR-33 Registration versions & baseline | Review, approve or return registration versions; mark the baseline; the Program Manager loads version 1.0. |
| 30 | Supervisor | SCR-34 Use cases & contribution confirm | Confirm use case statuses and the contribution table. |
| 31 | Supervisor | SCR-35 Internal judgments & OGA | Record Internal judgments and meeting attendance; enter OGA scores; read-only after sealing. |
| 32 | Supervisor | SCR-36 Analytics dashboard | Repository analytics and early warnings of a supervised team throughout the term. |
| 33 | Council | SCR-40 My council sessions | Sessions in which the lecturer is a council member. |
| 34 | Council | SCR-41 Evidence dossier | Sealed documents, traceability, use case ratio, contribution versus commits, commit timeline, derived observations; Industry part hidden until lock. |
| 35 | Council | SCR-42 Council session workspace | Tabs: Attendance, Demo, Defects, Judgments, Minutes, Triangulation matrix, Scores, Decision; AI runs and findings. |
| 36 | Team | SCR-50 Registration versions | Create, edit and submit registration versions (Leader); view (Member). |
| 37 | Team | SCR-51 Declarations | Project description, use case register, demo workflows, contribution table (Leader writes). |
| 38 | Team | SCR-52 Register team slots | Leader selects exactly the required number of team slots. |
| 39 | Team | SCR-53 Documents & finalize | Upload tagged documents, list and download versions, finalize and unfinalize; missing required tags are warned. |
| 40 | Team | SCR-54 GitHub repository | Register the team repository and check GitHub App access. |
| 41 | Team | SCR-55 Traceability matrix | Baseline feature → use case → workflow → demo result, and features without a completed use case; export. |
| 42 | Team | SCR-56 Team analytics dashboard | Weekly commit distribution, actual versus declared contribution, reviewed pull requests, quality and coverage trends of the own team. |
| 43 | Team | SCR-57 Published results | Published decision, action items, claim results, own outcome or own scores. |
| 44 | Team | SCR-58 Action items & responses | Respond to action items with evidence (Leader); view (Member). |


##### 3.1.3 Screen Authorization

Columns: ADM Administrator, PM Program Manager, LEC Lecturer, SUP Supervisor, CNC Council Member, LDR Student Leader, MEM Student Member. Legend: X = view and act; R = read only; blank = no access; E = the Lecturer account role alone is not enough, the screen requires the Supervisor or council assignment for that team and milestone. Column CNC means a council member of the team and milestone being reviewed; BR-02 guarantees that this person is not the team’s supervisor.

Important Conditional Access Rules:

Condition A: Council members see only evidence that has been sealed at LockAt (BR-24); supervisors also see drafts.

Condition B: Industry evidence (observations, AI results and findings, analytics dashboard) is hidden from council members until the initial judgments of the session are locked (BR-31). The backend must not return it; hiding it only in the user interface is a defect (NFR-05).

Condition C: Students see decisions, claim results and action items only after publication, and only the team outcome and their own outcome or scores (BR-23, BR-35).

Condition D: Internal judgments become read-only once the evidence set is sealed (BR-40).

| Screen | ADM | PM | LEC | SUP | CNC | LDR | MEM |
|---|---|---|---|---|---|---|---|
| SCR-01 Sign in | X | X | X | X | X | X | X |
| SCR-02 Data-processing notice | X | X | X | X | X | X | X |
| SCR-03 Home dashboard | X | X | X | X | X | X | X |
| SCR-04 My account | X | X | X | X | X | X | X |
| SCR-05 Notifications | X | X | X | X | X | X | X |
| SCR-10 Users & roles | X |  |  |  |  |  |  |
| SCR-11 User detail | X |  |  |  |  |  |  |
| SCR-12 Permission report | X |  |  |  |  |  |  |
| SCR-13 Audit log | X |  |  |  |  |  |  |
| SCR-14 System settings | X |  |  |  |  |  |  |
| SCR-15 Terms & OGA components |  | X |  |  |  |  |  |
| SCR-16 Tags & slot templates | X |  |  |  |  |  |  |
| SCR-17 Framework list |  | X |  |  |  |  |  |
| SCR-18 Framework editor |  | X |  |  |  |  |  |
| SCR-19 Criteria history |  | R |  | R | R |  |  |
| SCR-20 Imports | X (lecturers) | X |  |  |  |  |  |
| SCR-21 Teams |  | X |  |  |  |  |  |
| SCR-22 Milestone chain |  | X |  |  |  |  |  |
| SCR-23 Milestone configuration |  | X |  |  |  |  |  |
| SCR-24 Rooms |  | X |  |  |  |  |  |
| SCR-25 Schedule runs |  | X |  |  |  |  |  |
| SCR-26 Schedule board |  | X |  |  |  |  |  |
| SCR-27 Milestone progress |  | X |  |  |  |  |  |
| SCR-28 Exports |  | X |  |  |  |  |  |
| SCR-29 Carry-over to Council 2 |  | X |  |  |  |  |  |
| SCR-30 Register availability |  |  | X | X | X |  |  |
| SCR-31 My schedule |  |  | X | X | X | X | X |
| SCR-32 Supervised teams |  |  | E | X |  |  |  |
| SCR-33 Registration & baseline |  | X (v1.0) | E | X |  | R | R |
| SCR-34 Declarations confirm |  | R | E | X | R |  |  |
| SCR-35 Internal judgments & OGA |  |  | E | X (D) |  |  |  |
| SCR-36 Analytics (supervisor) |  | X | E | X |  |  |  |
| SCR-40 My council sessions |  |  | E |  | X |  |  |
| SCR-41 Evidence dossier |  |  | E | R | X (A, B) |  |  |
| SCR-42 Council session workspace |  | R (matrix) | E | R (matrix) | X (B) |  |  |
| SCR-50 Registration (team) |  | R |  | R |  | X | R |
| SCR-51 Declarations |  | R |  | R | R | X | R |
| SCR-52 Team slots |  | R |  |  |  | X | R |
| SCR-53 Documents & finalize |  |  |  | R (drafts) | R (A) | X | R |
| SCR-54 Repository |  | R |  | R | R | X | R |
| SCR-55 Traceability |  | R |  | R | R | X | X |
| SCR-56 Team analytics |  | X |  | X | R (B) | X (own team) | X (own team) |
| SCR-57 Published results |  | X |  | X | X | X (C) | X (C) |
| SCR-58 Action items |  | R |  | X (Review 1/2) | X (binding) | X | R |

Same screen, same person, different rights before and after the judgments are locked

| Screen / data | Council member before lock | Council member after lock |
|---|---|---|
| SCR-42 Judgments tab | Records External judgments | May edit, but the initial value is kept and a note is mandatory |
| SCR-42 Triangulation matrix | Industry column hidden | All three columns shown |
| SCR-42 AI results | Only the run status (Queued, Running, Succeeded, Failed) | Claim results and findings readable; findings can be confirmed or dismissed |
| SCR-56 Analytics of the team under review | Access refused | Full view |
| SCR-41 Industry part of the dossier | Hidden | Shown |

