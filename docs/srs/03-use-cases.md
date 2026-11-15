# SRS §2.2 — Use Case Model (29 UC)

*Nguồn: trích nguyên văn từ `Report3_Software_Requirement_Specification.docx`, Record of Changes 29/10/2026 (tài liệu không ghi số phiên bản bên trong). Không dịch, không diễn giải. Nếu lệch so với SRS thì SRS đúng.*

#### 2.2 Use Cases


##### 2.2.1 Diagram(s)

The use case model contains 29 user-goal use cases. To keep each diagram readable, the model is drawn as one overview diagram and six group diagrams, one per functional area. Use case codes are permanent and are never reused; codes UC-D16 and UC-D22 are retired because their former primary actors were platform modules.

Drawing rules applied to every diagram

A note on each diagram states that Supervisor, Reviewer, Chair and Secretary are assignments, not account roles.

Program Manager is not drawn as a specialisation of Lecturer.

System Scheduler, Analytics Engine and AI Assessment Service are not drawn as actors; non-human secondary actors are drawn as rectangles with the «actor» stereotype (UML 2.5.1).

Sign-in is a precondition, not an «include» relationship from every use case to UC-D01.

> 

*Figure 2 – Use Case Overview Diagram*

> 

*Figure 3 – Use Case Diagram, Group A: Access & Administration*

> 

*Figure 4 – Use Case Diagram, Group B: Academic Setup & Scheduling*

> 

*Figure 5 – Use Case Diagram, Group C: Scope, Declarations & Evidence*

> 

*Figure 6 – Use Case Diagram, Group D: Monitoring & Industry Evidence*

> 

*Figure 7 – Use Case Diagram, Group E: Council Session*

> 

*Figure 8 – Use Case Diagram, Group F: Decision & Follow-up*


##### 2.2.2 Descriptions

| ID | Use Case | Actors | Use Case Description |
|---|---|---|---|
| Group A – Access & Administration |  |  |  |
| UC-D01 | Sign in and manage account | User (all actors); Google OAuth, Email Service | Sign in with the university Google account (fallback password as an extension), acknowledge the current data-processing notice and the optional research consent, declare the GitHub username (students), set, change or reset the fallback password, and sign out. |
| UC-D02 | Manage users and roles | Administrator | Search, deactivate and reactivate users; grant and revoke the Admin and ProgramManager roles; search the audit log; export the permission report with its conflict checks. |
| UC-D03 | Configure system settings | Administrator | Maintain system settings, author versions of the data-processing notice, switch AI on or off per term, and manage document tags and daily slot templates. |
| UC-D04 | Manage assessment frameworks | Program Manager | Create a draft framework for a milestone type, define claims and their evidence sources, anchor claims to standards, define score components for defense milestones, publish, create a new version, and view the criteria history and the differences between versions. |
| Group B – Academic Setup & Scheduling |  |  |  |
| UC-D05 | Import lecturers and teams | Program Manager; Administrator (lecturers only) | Import the term team list and the lecturer list idempotently with a per-row error report; create and edit a team manually. |
| UC-D06 | Configure term and milestone chain | Program Manager | Manage terms and the baseline deadline, configure OGA components, configure each milestone (type, order, required documents, framework version, council roles, deadlines, reviewer policy, slot rules), move milestones through their lifecycle, and clone the milestone chain of a new term from a previous term. |
| UC-D07 | Manage rooms | Program Manager | Add rooms and deactivate them (rooms are never deleted). |
| UC-D08 | Register availability | Lecturer, Student Leader | Lecturers register any number of free slots; the Student Leader registers exactly the required number of team slots in one transaction before the common deadline. Specification UC-01. |
| UC-D09 | Generate and apply schedule | Program Manager; Email Service | Generate slots for review days, run the phase-1 solver (councils with all roles, teams placed in slots), compare runs, apply one run (LockAt computed), run phase-2 room assignment, and publish the schedule, which opens the submission window. Specification UC-02. |
| UC-D10 | Adjust schedule manually | Program Manager; Email Service | Form councils and place teams manually or adjust an applied schedule, cancel or reschedule a single session with a reason, and replace a council member with a reason, all through the shared constraint validator. Extends UC-D09. |
| UC-D11 | View own schedule | Lecturer, Student Member | View own sessions with role, time, room and council. |
| Group C – Scope, Declarations & Evidence |  |  |  |
| UC-D12 | Prepare and submit registration version | Student Leader | Create a new registration version from the previous one, edit features, write the Record of Changes linked to action items, and submit it with an attached file. Specification UC-03. |
| UC-D13 | Review registration versions and baseline | Supervisor; Program Manager (version 1.0 only) | Load registration version 1.0, approve or return a submitted version with a comment, and mark one approved version as the baseline before the baseline deadline. Specification UC-03. |
| UC-D14 | Maintain team declarations | Student Leader; Supervisor and Reviewer (changes after freeze) | Maintain the project description, the use case register, the demo workflows and the contribution table. The demo workflow list is frozen when the Review 2 decision is published; later changes need a note from the Supervisor or a Reviewer. |
| UC-D15 | Manage team evidence | Student Leader; GitHub API | Register the team repository through the GitHub App, upload tagged documents, and finalize or unfinalize the evidence set before LockAt. At LockAt the platform seals the evidence set together with the assessed commit. Specification UC-04. |
| Group D – Monitoring & Industry Evidence |  |  |  |
| UC-D17 | Record Internal assessment | Supervisor | Confirm use case statuses, record Internal judgments including meeting attendance, confirm team declarations and enter OGA scores; individual eligibility is computed inside this use case. |
| UC-D18 | Monitor supervised teams | Supervisor; GitHub API, SonarQube | View the traceability matrix, documents including drafts, the analytics dashboard (with on-demand synchronization) and the triangulation matrix of supervised teams. |
| UC-D19 | View team progress | Student Member | View the traceability matrix, team documents and the team analytics dashboard. |
| UC-D20 | Monitor progress and export reports | Program Manager; GitHub API, SonarQube | View the milestone progress dashboard, analytics (with on-demand synchronization) and the triangulation matrix; export the milestone summary and the anonymised research dataset. |
| UC-D21 | Run AI checks | Supervisor, Council Member; LLM Provider | Trigger an AI run on a sealed evidence set, read claim results and findings, and confirm or dismiss findings. Council members read results only after the judgments of the session are locked. Specification UC-06. |
| Group E – Council Session |  |  |  |
| UC-D23 | Review evidence dossier | Council Member | Read the sealed documents, the evidence dossier generated after sealing and the traceability matrix before the session; the Industry part stays hidden until the judgments are locked. |
| UC-D24 | Conduct council session | Council Member (Chair at Council 1.1, 1.2 and 2) | Open the session, write the minutes concurrently with the other members, lock the initial judgments (which reveals tool evidence and computes claim results) and close the session. Includes UC-D26. Specification UC-05. |
| UC-D25 | Record council observations | Council Member (Reviewer and Secretary for demo, defects and attendance) | Record External judgments, demo results per workflow and use case (including the three random use cases), defects with severity and attendance. Specification UC-05. |
| UC-D26 | Resolve claim conflicts | Council Member | Review the claim-by-source triangulation matrix and resolve each conflict by setting a final value with a note. Specification UC-05. |
| Group F – Decision & Follow-up |  |  |  |
| UC-D27 | Decide and publish outcome | Council Member; Email Service | Review the suggested outcome (eligibility milestone) or score the students on the scoring matrix (defense milestones), draft the decision with minutes and action items, approve it with every member and publish it. Publishing the Review 2 decision freezes the demo workflows. Specification UC-07. |
| UC-D28 | View published results | Student Member | View the published decision, action items, claim results and own outcome or own scores. Extends UC-D27. |
| UC-D29 | Respond to action items | Student Leader | Submit a response with evidence to each action item before its due date. Specification UC-08. |
| UC-D30 | Verify action item responses | Reviewer; Supervisor (Review 1 and Review 2) | Verify or reject each response; rejection requires a note. Specification UC-08. |
| UC-D31 | Transfer failed items to Council 2 | Program Manager; Email Service | Transfer the failed claims or score components of a team or a student to the Council 2 milestone together with their evidence chain. Specification UC-08. |

Eight use cases have a detailed specification (UC-01 to UC-08); they are described as function specifications in Sections 3.5, 3.7, 3.8, 3.9, 3.10 and 3.12. The mapping from use cases to functions is given in Appendix 5.6.

