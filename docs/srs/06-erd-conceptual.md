# SRS §3.1.5 — Conceptual ERD, Entities & Entity States

*Nguồn: trích nguyên văn từ `Report3_Software_Requirement_Specification.docx`, Record of Changes 29/10/2026 (tài liệu không ghi số phiên bản bên trong). Không dịch, không diễn giải. Nếu lệch so với SRS thì SRS đúng.*

##### 3.1.5 Entity Relationship Diagram

The ERD in this report is at the conceptual level: entities are named in business language, relationships have names and multiplicities, and only identifying attributes are listed. Detailed attributes, foreign keys, data types and technical tables (logs, tokens, sessions, settings, import batches, generated reports) are left to the logical and physical levels in Report 4. The model is drawn in five clusters; an entity that appears in several clusters is the same entity.

> [Diagram placeholder – to be drawn] Figure 9 – Conceptual ERD, Cluster 1: Identity & Academic Setup
> • USER holds 0..* ACCOUNT_ROLE; USER is profile of 0..1 STUDENT and 0..1 LECTURER.
> • TERM contains 0..* TEAM; TERM defines the chain of 0..* MILESTONE; TERM weights 0..* OGA_COMPONENT.
> • TEAM has 1..* STUDENT (member) and exactly 1 STUDENT (leader); TEAM is supervised by 1..* LECTURER.

*Figure 9 – Conceptual ERD, Cluster 1: Identity & Academic Setup*

> [Diagram placeholder – to be drawn] Figure 10 – Conceptual ERD, Cluster 2: Scope & Assessment Framework
> • TEAM declares 0..* REGISTRATION_VERSION; REGISTRATION_VERSION lists 0..* FEATURE and records 0..* CHANGE_RECORD.
> • FEATURE is realized by 0..* USE_CASE; USE_CASE is covered by 0..* DEMO_WORKFLOW (many-to-many).
> • ASSESSMENT_FRAMEWORK (0..1) is used by 0..* MILESTONE; ASSESSMENT_FRAMEWORK supersedes 0..* ASSESSMENT_FRAMEWORK; MILESTONE requires 0..* REQUIRED_DOCUMENT.
> • ASSESSMENT_FRAMEWORK defines 1..* CLAIM and 0..* SCORE_COMPONENT; CLAIM is verified by 1..* CLAIM_SOURCE and anchored to 0..* STANDARD_REF.

*Figure 10 – Conceptual ERD, Cluster 2: Scope & Assessment Framework*

> [Diagram placeholder – to be drawn] Figure 11 – Conceptual ERD, Cluster 3: Scheduling & Session
> • MILESTONE offers 0..* TIME_SLOT; LECTURER and TEAM register 0..* AVAILABILITY; TIME_SLOT is chosen in 0..* AVAILABILITY.
> • MILESTONE forms 0..* COUNCIL; COUNCIL is staffed by 1..* LECTURER and occupies 0..* COUNCIL_SLOT; COUNCIL_SLOT is held in 0..1 ROOM.
> • COUNCIL_SLOT schedules 1..* REVIEW_SESSION; TEAM is reviewed in 0..* REVIEW_SESSION; REVIEW_SESSION is minuted by 0..* MINUTE_ENTRY.

*Figure 11 – Conceptual ERD, Cluster 3: Scheduling & Session*

> [Diagram placeholder – to be drawn] Figure 12 – Conceptual ERD, Cluster 4: Evidence & Observations
> • TEAM submits 0..* SUBMISSION; MILESTONE collects 0..* SUBMISSION; SUBMISSION contains 1..* ARTIFACT.
> • TEAM registers 0..1 REPOSITORY; REPOSITORY records 0..* COMMIT and 0..* PULL_REQUEST.
> • SUBMISSION is measured by 0..* ANALYTICS_SNAPSHOT; ANALYTICS_SNAPSHOT yields 0..* METRIC_VALUE; METRIC defines 0..* METRIC_VALUE.
> • SUBMISSION is analyzed by 0..* AI_RUN; AI_RUN produces 0..* AI_CLAIM_RESULT and reports 0..* AI_FINDING.
> • CLAIM is observed as 0..* CLAIM_OBSERVATION; TEAM and STUDENT are subjects of 0..* CLAIM_OBSERVATION.
> • TEAM declares 0..* CONTRIBUTION_DECLARATION; STUDENT earns 0..* OGA_SCORE; REVIEW_SESSION finds 0..* DEMO_ISSUE and records 0..* ATTENDANCE.

*Figure 12 – Conceptual ERD, Cluster 4: Evidence & Observations*

> [Diagram placeholder – to be drawn] Figure 13 – Conceptual ERD, Cluster 5: Triangulation, Decision & Score
> • CLAIM_OBSERVATION (1..*) is consolidated into exactly 1 CLAIM_RESULT.
> • MILESTONE produces and TEAM receives 0..* MILESTONE_DECISION; MILESTONE_DECISION cites 0..* CLAIM_RESULT, is signed by 1..* DECISION_APPROVAL, concludes for 0..* STUDENT_OUTCOME and requires 0..* ACTION_ITEM; STUDENT receives 0..* STUDENT_OUTCOME.
> • SCORE_COMPONENT is scored on, LECTURER awards and STUDENT receives 0..* DEFENSE_SCORE; DEFENSE_SCORE (1..*) is aggregated into exactly 1 STUDENT_OUTCOME.
> • MILESTONE_DECISION carries forward and MILESTONE receives 0..* CARRY_OVER.

*Figure 13 – Conceptual ERD, Cluster 5: Triangulation, Decision & Score*

Entities Description

| # | Entity | Description |
|---|---|---|
| 1 | USER | Login account; holds no business data. Identifier: email. |
| 2 | ACCOUNT_ROLE | One of the four account roles held by a user. Identifier: role name. |
| 3 | STUDENT | Student profile, one-to-one with USER. Identifier: student code. |
| 4 | LECTURER | Lecturer profile, one-to-one with USER. Identifier: lecturer code. |
| 5 | TERM | A capstone term with its baseline deadline. Identifier: term code. |
| 6 | TEAM | A capstone team of a term. Identifier: project code. |
| 7 | MILESTONE | An assessment milestone of a term; its type decides what is assessed and whether an outcome is produced. Identifier: term + sequence. |
| 8 | OGA_COMPONENT | One OGA component of a term with its weight and floor, as set by the syllabus. Identifier: term + component code. |
| 9 | REGISTRATION_VERSION | A version of the registration form; version 1.0 is immutable and one version is the baseline. Identifier: team + version. |
| 10 | FEATURE | A feature committed in a registration version. Identifier: version + feature code. |
| 11 | CHANGE_RECORD | One Record of Changes line (Added, Modified, Deleted) linked to an action item. Identifier: version + line number. |
| 12 | USE_CASE | A use case in the team’s use case register, with its transaction count and status. Identifier: team + use case code. |
| 13 | DEMO_WORKFLOW | A workflow the team will demonstrate; 4 to 7 workflows, frozen after Review 2. Identifier: team + workflow code. |
| 14 | ASSESSMENT_FRAMEWORK | An immutable version of the criteria for one milestone type; several milestones of several terms can use the same version; the Council 2 milestone has no framework of its own. Identifier: framework code + version. |
| 15 | REQUIRED_DOCUMENT | A document tag that a milestone requires the team to submit. Identifier: milestone + tag. |
| 16 | CLAIM | One check: value type, operator, threshold, tolerance, consequence scope and ceiling. Identifier: framework + claim code. |
| 17 | CLAIM_SOURCE | One pillar allowed to verify a claim: manual or derived, check key, level conversion thresholds. Identifier: claim + source. |
| 18 | STANDARD_REF | A standard or official document that anchors a claim. Identifier: claim + standard. |
| 19 | SCORE_COMPONENT | A component of the defense scoring matrix: name, maximum score, weight, scoring scope, floor. Identifier: framework + component code. |
| 20 | TIME_SLOT | A slot of a review day of a milestone. Identifier: milestone + date + slot number. |
| 21 | AVAILABILITY | A free slot declared by a lecturer or a team. Identifier: subject + slot. |
| 22 | COUNCIL | A council of a milestone with every configured role. Identifier: milestone + council number. |
| 23 | COUNCIL_SLOT | A council working in one slot in one room. Identifier: council + slot. |
| 24 | ROOM | A room used for review sessions; deactivated, never deleted. Identifier: room code. |
| 25 | REVIEW_SESSION | One review of one team: status, time of judgment lock, demo SHA, cancellation reason. Identifier: council slot + team. |
| 26 | MINUTE_ENTRY | One line of the session minutes, tied to its author; several members write at the same time. Identifier: session + sequence. |
| 27 | SUBMISSION | The evidence set of a team at a milestone: status and assessed commit. Identifier: team + milestone. |
| 28 | ARTIFACT | An uploaded document with tag, version number and SHA-256. Identifier: submission + tag + version. |
| 29 | REPOSITORY | The GitHub repository of a team. Identifier: team. |
| 30 | COMMIT, PULL_REQUEST | Repository activity, attributed to students through their GitHub username. Identifier: repository + SHA / number. |
| 31 | ANALYTICS_SNAPSHOT | Measures taken at the sealed commit, with the tool versions. Identifier: submission + time taken. |
| 32 | METRIC | Definition of a measure: formula, unit, better direction, claim it feeds. Identifier: metric key. |
| 33 | METRIC_VALUE | Value of a metric for a team or a student at a snapshot. Identifier: snapshot + metric + subject. |
| 34 | AI_RUN | One AI run on a sealed evidence set: model, prompt version, tokens, cost. Identifier: submission + model + prompt version. |
| 35 | AI_CLAIM_RESULT | AI result for a claim: value, confidence, rationale, at least one evidence location. Identifier: run + claim. |
| 36 | AI_FINDING | A finding reported by AI; status Open, Confirmed or Dismissed. Identifier: run + finding number. |
| 37 | CLAIM_OBSERVATION | What one pillar says about one claim for a team or a student; keeps the initial value. Identifier: team or student + milestone + claim + source. |
| 38 | CONTRIBUTION_DECLARATION | Contribution of one student at a milestone; shares total 100. Identifier: team + milestone + student. |
| 39 | OGA_SCORE | Score of one OGA component for one student. Identifier: student + component. |
| 40 | DEMO_ISSUE | A defect found during the demo, with severity and reproduction steps. Identifier: session + issue number. |
| 41 | ATTENDANCE | Attendance of one student in one session. Identifier: session + student. |
| 42 | CLAIM_RESULT | Consolidated result of a claim: agreement status, final value, verdict, ceiling. Identifier: team or student + milestone + claim. |
| 43 | MILESTONE_DECISION | Decision of a milestone for a team: minutes, outcome, revision deadline and the framework version used. Identifier: team + milestone. |
| 44 | DECISION_APPROVAL | Signature of one council member; all signatures are cleared on rejection or edit. Identifier: decision + member. |
| 45 | STUDENT_OUTCOME | Outcome of one student with reason codes; never better than the team outcome. Identifier: decision + student. |
| 46 | ACTION_ITEM | A mandatory or recommended item with due date and response. Identifier: decision + item number. |
| 47 | DEFENSE_SCORE | Score given by one council member to one student on one component. Identifier: session + scorer + student + component. |
| 48 | CARRY_OVER | A failed item carried from one milestone to Council 2 with its evidence chain. Identifier: target milestone + team + source decision + item. |

Entity States

The status values below are the business states of the main entities; the state machine diagrams of Report 4 use exactly the same names. Every state transition has an owning function.

| Entity | States | Owning function(s) |
|---|---|---|
| MILESTONE | Draft · SlotRegistration · Scheduling · Submission · Reviewing · Closed | FR-ACD-08; Scheduling → Submission by FR-SCH-10 (schedule publication) |
| ASSESSMENT_FRAMEWORK | Draft · Published · Archived | FR-FWK-04, FR-FWK-05 |
| REGISTRATION_VERSION | Draft · Submitted · Approved · Baseline | FR-REG-02 to FR-REG-05 |
| SUBMISSION | Draft · Finalized · Sealed (an incomplete seal is a flag of Sealed, not a state) | FR-EVD-04, FR-EVD-05, FR-EVD-08 |
| REVIEW_SESSION | Scheduled · InProgress · Completed · Cancelled | FR-OBS-10 (open, lock, close); FR-SCH-12 (cancel) |
| CLAIM_OBSERVATION | Declared · Confirmed · Recorded · Unavailable | FR-OBS-01 to FR-OBS-07; FR-TRI-01; BR-34 |
| CLAIM_RESULT | Pending · SingleSource · Consistent · Conflict · Resolved | FR-TRI-02, FR-TRI-04 |
| AI_RUN | Queued · Running · Succeeded · Failed | FR-AI-01, FR-AI-02 |
| AI_FINDING | Open · Confirmed · Dismissed | FR-AI-03, FR-AI-04 |
| MILESTONE_DECISION | Draft · PendingApproval · Approved · Published | FR-TRI-06, FR-TRI-08, FR-TRI-09 |
| ACTION_ITEM | Open · Submitted · Verified · Rejected | FR-TRI-07, FR-TRI-11, FR-TRI-12 |
| USE_CASE (team status) | NotStarted · InProgress · Completed · Dropped | FR-REG-06; BR-33 |
| MILESTONE_DECISION (follow-up result) | Completed · Failed | FR-TRI-10 |
| Outcome (team, student, effective) | Pass · PassWithRevisions · RetakeDefense2 · Redo | FR-TRI-05, FR-TRI-06; BR-28 |
| CARRY_OVER | Pending · Scheduled · Resolved · Failed | FR-TRI-14 |

Sections 3.2 to 3.13 specify the 98 functions of the platform in 12 modules: 85 Must, 12 Should and 1 Could. Function codes are permanent; a dropped function is marked deprecated and its code is never reused. Actor abbreviations: ADM Administrator, PM Program Manager, LEC Lecturer, SUP Supervisor, REV Reviewer, CHR Chair, SEC Secretary, CNC any council member of the session, LDR Student Leader, MEM Student Member, SYS platform module, All any signed-in user. Each module table is followed by the detailed specification of its key functions.

