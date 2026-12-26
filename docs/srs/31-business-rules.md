# SRS §5.1 — Business Rules (BR-01…BR-42)

*Nguồn: trích nguyên văn từ `Report3_Software_Requirement_Specification.docx`, Record of Changes 29/10/2026 (tài liệu không ghi số phiên bản bên trong). Không dịch, không diễn giải. Nếu lệch so với SRS thì SRS đúng.*

### 5. Requirement Appendix


#### 5.1 Business Rules

| ID | Rule Definition |
|---|---|
| BR-01 | Lecturer is the account role; Supervisor, Reviewer, Chair and Secretary are assignments based on the team or council context. |
| BR-02 | A supervisor never sits on the council of a team they supervise, in any role. |
| BR-03 | Lecturers register their availability without any limit on the number of slots. |
| BR-04 | Each team registers exactly the required number of team slots (10 by default) for each milestone, in one transaction, before the common deadline; only the Student Leader does this. |
| BR-05 | Only the Student Leader performs the write actions of the team (slots, registration versions, use cases and workflows, contributions, documents, finalize and unfinalize, action item responses); members have read-only access. |
| BR-06 | Accounts of students and lecturers are created only by import: teams, students, leaders and supervisors from the team file; lecturers from the lecturer file; there is no self-registration. As a narrow exception the Administrator can create Administrator and Program Manager accounts. The Administrator can correct the email, name, code and profile fields of an existing account; every change is audited. |
| BR-07 | The three assessment pillars are Internal (team declarations and supervisor judgments), External (council observations) and Industry (Analytics Engine, system rules and AI Assessment Service). |
| BR-08 | People make every decision; tools (AI and analytics) only provide evidence. |
| BR-09 | Council composition is configured per milestone (Fall 2026: Review 1 and Review 2 two reviewers; Council 1.1 three reviewers; Council 1.2 and Council 2 a chair, a secretary and three reviewers). A decision is Approved only when every council member approves. |
| BR-10 | Daily slot templates: 07:00–09:15, 09:30–11:45, 12:30–14:45, 15:00–17:15, 18:15–20:30. |
| BR-11 | Each council assesses at most 3 teams per slot (45 minutes per team) in one room; councils run in parallel. |
| BR-12 | Reviewer continuity, applied to the Reviewer role only: Review 1 free; Review 2 keeps at least one reviewer of Review 1; Council 1.1 reviewers have not reviewed the team before. |
| BR-13 | A team has at most two supervisors, one of them primary. |
| BR-14 | AI checks run only on explicit request and only on sealed evidence. |
| BR-15 | Users sign in with Google; a fallback password is optional. |
| BR-16 | Rooms can be assigned or added after phase-1 scheduling (phase 2). |
| BR-17 | Documents are uploaded one tag at a time; the version is the highest version of that tag + 1, assigned under a row lock; earlier versions are kept. |
| BR-18 | LockAt is 00:00 (UTC+7) on the day of the team’s session minus the evidence cut-off hours configured for the milestone. Finalize and unfinalize are allowed any number of times before LockAt and lock the documents only; at LockAt the latest versions are sealed and the HEAD commit is captured. |
| BR-19 | A sealed evidence set never changes, even if the session is moved to a later slot. |
| BR-20 | Only imported, active accounts can sign in; the first Administrator is seeded at deployment. |
| BR-21 | A Published framework is immutable; a milestone keeps the framework version configured for it. |
| BR-22 | AI assesses products and artifacts, never individual students. |
| BR-23 | Students see decisions, claim results and action items only after the decision is published. |
| BR-24 | Supervisors see draft submissions; council members see only sealed submissions. |
| BR-25 | Registration form version 1.0 is never edited; the supervisor marks an approved version as the baseline before the term’s deadline; no version is created after the baseline, and later deviations are explained through action item responses. |
| BR-26 | Teams register 4 to 7 demo workflows, at least one with an exception path, each covering at least one use case and together covering every main actor; the supervisor can freeze a complete list, and publishing the Review 2 decision freezes it at the latest; later changes need a note from the supervisor or a reviewer. |
| BR-27 | Advisory milestones (Review 1 and Review 2) produce minutes and action items, not outcomes; the decision record is kept with the outcome left empty. |
| BR-28 | The suggested outcome is the worst ceiling among the unmet claims (Pass < PassWithRevisions < RetakeDefense2 < Redo). The council may choose the suggested outcome or a worse one with a note, never a better one. |
| BR-29 | An approved decision is published within the configured publication hours (48 h by default). |
| BR-30 | For PassWithRevisions, every mandatory action item must be Verified before the revision due date; otherwise the effective outcome becomes Redo automatically. |
| BR-31 | Blind-then-reveal: Industry evidence is hidden from council members until the initial judgments of the session are locked, on all three paths (Industry observations, AI results and findings, analytics dashboard). |
| BR-32 | At binding milestones a decision cannot be sent for approval while a mandatory claim is Pending or Conflict; at advisory milestones this is a warning. Mandatory claims are the claims of the category Condition (groups A, B, C and S at Council 1.1). |
| BR-33 | A use case counts as completed only if its live demo passes; when sources agree, the External value is the final value. |
| BR-34 | If AI is disabled or fails, its observation is Unavailable, not a failure; the claim is triangulated with the remaining sources without penalising the team. A source that depends on an external tool is declared as not required, so the claim is never left waiting because of it. |
| BR-35 | Claim consequences are scoped: team-scoped ceilings limit the whole team, student-scoped ceilings limit only that student; a student’s outcome is never better than the team outcome. |
| BR-36 | OGA is computed per student as the weighted average of the graded components: Σ(weight × score) / Σ(weight); Report 1–7 weights 4, 8, 16, 18, 18, 4, 32; every component must be ≥ 2. |
| BR-37 | A student must attend at least 80% of the meetings with the supervisor (claim S2). |
| BR-38 | Every user acknowledges the current data-processing notice, which describes the use of external AI providers, before using the platform. |
| BR-39 | Personal conditions (A3, S1, S2) are computed and shown before the session with a reason code; students who fail them still attend Council 1.1, where eligibility is formally assessed. |
| BR-40 | Internal observations (supervisor judgments) become read-only when the evidence set is sealed. |
| BR-41 | The value that settles a conflict lies between the lowest and the highest value recorded by the pillars. |
| BR-42 | The live demo runs on exactly the commit sealed at LockAt; reviewers record the SHA shown during the demo and a difference raises a warning. |

