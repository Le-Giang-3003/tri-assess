# SRS §5.5 — Assessment Model, Milestone Chain, Locks

*Nguồn: trích nguyên văn từ `Report3_Software_Requirement_Specification.docx`, Record of Changes 29/10/2026 (tài liệu không ghi số phiên bản bên trong). Không dịch, không diễn giải. Nếu lệch so với SRS thì SRS đúng.*

#### 5.5 Assessment Model


##### 5.5.1 Milestone Types and Outcome Modes

Each milestone declares a type (what is assessed) and an outcome mode (how the result is produced). Handlers read the outcome mode, so a new advisory milestone in a later term needs no code change.

| Milestone type | Fall 2026 milestone | Outcome mode | Output |
|---|---|---|---|
| Scope review | Review 1 | None | Minutes and action items; no outcome (BR-27) |
| Design review | Review 2 | None | Minutes, action items and the frozen demo workflow list |
| Eligibility committee | Council 1.1 | Claim ceiling | Suggested outcome = worst ceiling of the claims (BR-28); the council chooses the same or worse |
| Defense committee | Council 1.2 | Score matrix | Score sheet and final result (FR-TRI-13) |
| Second defense | Council 2 | Taken from the source milestone (claim ceiling after Council 1.1, score matrix after Council 1.2) | Final result for the transferred items, on the criteria of the source milestone (FR-TRI-14); no framework of its own |


##### 5.5.2 Common Procedure of Every Milestone

| Step | Milestone state | Activities | Functions |
|---|---|---|---|
| 0. Configuration | Draft | Framework, council roles, required documents, deadlines; slot generation | ACD-04, ACD-09, SCH-02 |
| 1. Scheduling | SlotRegistration → Scheduling | Availability, scheduling, applying a run, publication | SCH-03 to SCH-10 |
| 2. Submission and sealing | Submission | Upload and finalize; sealing at LockAt with the commit; incomplete seal if documents are missing | EVD-01 to EVD-05, EVD-08; OBS-08 |
| 3. Judgment recording | Reviewing | Supervisor records Internal judgments before sealing; council opens the session, records attendance, demo, defects, External judgments and minutes | OBS-01 to OBS-07, OBS-10, OBS-11 |
| 4. Lock, then tool evidence revealed | Reviewing | Judgments locked → initial values captured → Industry revealed, TRI-2 computed | OBS-10; TRI-01, TRI-02; AI-01 to AI-04; ANL-03 |
| 5. Conflict resolution | Reviewing | Matrix; final value with a note (mandatory at binding milestones) | TRI-03, TRI-04 |
| 6. Approval and publication | Reviewing → Closed | Draft, approve and publish; action items; scoring at defense milestones; transfer to the next milestone | TRI-05 to TRI-09, TRI-13, TRI-14; REG-09 |


##### 5.5.3 Fall 2026 Milestone Chain

| Milestone | Inputs | Criteria (framework) | Council | Reviewer policy |
|---|---|---|---|---|
| Review 1 | Registration form, Reports 1–2, repository, GitHub usernames | Scope clear, feasible, repository declared: SE-REVIEW-1 v1 (R1-01 to R1-12) | 2 Reviewers | Free |
| Review 2 | SRS, SDD, use case register, action item responses | Design matches requirements, items closed, code ownership confirmed: SE-REVIEW-2 v1 (R2-01 to R2-13) | 2 Reviewers | KeepAtLeastOne |
| Council 1.1 | Sealed evidence set with commit | 25 claims: mandatory A1–A3, scope B1–B5, submission C1a–C5, per-student S1–S2, technical TC1–TC9: SE-COMMITTEE-1.1 v1 | 3 Reviewers | AllNew |
| Council 1.2 | Consolidated record of the team | Configured scoring matrix; each member scores each student: SE-DEFENSE-1.2 v1 | 1 Chair, 1 Secretary, 3 Reviewers | Free (proposed) |
| Council 2 | Failed items with their evidence chain | Criteria of the failed milestone | 1 Chair, 1 Secretary, 3 Reviewers | KeepAtLeastOne (proposed) |


##### 5.5.4 Results Carried Between Milestones

| From | To | What is carried |
|---|---|---|
| Review 1 | Review 2 | Action items with team responses and verification; each Record of Changes line is linked to the action item that caused it; at least one Review 1 reviewer is kept. |
| Review 2 | Council 1.1 | The demo workflow list, frozen at the latest at publication of the Review 2 decision; mandatory features are those of the use cases in the frozen workflows. |
| Review 1–2 | Council 1.1 | Use case register, contribution tables, OGA scores of Reports 1–6. |
| Council 1.1 | Council 1.2 | Teams with Pass, or PassWithRevisions whose follow-up is Completed; each student’s outcome (a student with Redo does not enter Council 1.2). |
| Council 1.1, 1.2 | Council 2 | Failed items with their evidence chain and the framework version used. |
| Every milestone | Later milestones and terms | The framework version used by each decision, so earlier results remain explainable. |

Outcome order from best to worst: Pass → PassWithRevisions → RetakeDefense2 → Redo. A Council 1.1 team with PassWithRevisions goes through the revision follow-up; Completed continues to Council 1.2, Failed becomes Redo. RetakeDefense2 at Council 1.1 or Council 1.2 leads to Council 2. Redo means no defense in this term.

> [Diagram placeholder – to be drawn] Figure 14 – Flow Between Milestones
> • Review 1 → Review 2 → Council 1.1.
> • Council 1.1 outcomes: Pass → Council 1.2; PassWithRevisions → revision follow-up (Completed → Council 1.2, Failed → Redo); RetakeDefense2 → Council 2 (FR-TRI-14); Redo → no defense this term.
> • Council 1.2 results: Pass → final result; RetakeDefense2 → Council 2.

*Figure 14 – Flow Between Milestones*


##### 5.5.6 The Three Locks

| Lock | Time | Who is locked out of what | Rule |
|---|---|---|---|
| 1. Sealing | LockAt of the team | The team cannot change its documents or the assessed commit | BR-18, BR-19 |
| 2. Internal pillar | At sealing | The supervisor can no longer edit Internal judgments | BR-40 |
| 3. Initial judgments | Judgment lock of the session | Before: the council cannot see Industry evidence. After: everything is visible, but every edit keeps the initial value | BR-31 |

Locks 2 and 3 work in opposite directions for the same purpose: nobody can adjust their own pillar after seeing another pillar. Council 1.2 scoring also starts only after lock 3. The initial values captured at lock 3 are what the research question RQ2 measures: on how many claims, and in which direction, verdicts change once analytics and AI evidence is revealed.

