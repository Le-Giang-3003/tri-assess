# SRS §3.12 — TRI · Triangulation & Decision (14 FR)

*Nguồn: trích nguyên văn từ `Report3_Software_Requirement_Specification.docx`, Record of Changes 29/10/2026 (tài liệu không ghi số phiên bản bên trong). Không dịch, không diễn giải. Nếu lệch so với SRS thì SRS đúng.*

#### 3.12 Triangulation & Decision Feature (TRI)

This is the core of the platform; the other eleven modules exist to give it data. Three rules: there is no average of the three pillars; the External value wins when sources agree (BR-33); and there is no leniency: the council chooses an outcome equal to or worse than the suggestion, never better, enforced by the backend (BR-28).

| ID | Function | Actor | Priority | Requirement and Acceptance Criteria |
|---|---|---|---|---|
| FR-TRI-01 | Derive observations | SYS | Must | Derive observations from structured data and tool output.<br>• Follows the derivation table of the framework; recomputed when source data change. |
| FR-TRI-02 | Compute claim results (TRI-2) | SYS | Must | Compute claim results with the TRI-2 algorithm.<br>• Stores the algorithm version.<br>• Recomputation for one team within 2 s (NFR-03). |
| FR-TRI-03 | Triangulation matrix | SUP, CNC, PM | Must | Show the triangulation matrix (claim × source) with evidence and verdict.<br>• Conflict cells are highlighted; each cell opens its evidence in at most three clicks (NFR-14).<br>• The Industry column is hidden from council members until the judgments are locked (BR-31).<br>• The Internal column is hidden from a Program Manager who has no assignment to the team or the session; students are refused. |
| FR-TRI-04 | Resolve source conflict | CNC | Must | Resolve a conflict by setting the final value with a note.<br>• Mandatory before the decision is sent for approval at binding milestones (BR-32); a warning to confirm at Review 1 and Review 2.<br>• The final value lies between the lowest and the highest value recorded by the pillars (BR-41). |
| FR-TRI-05 | Compute suggested outcome | SYS | Must | Compute the suggested outcome for the team and for each student.<br>• Team: the worst ceiling among the team-scoped claims (BR-28).<br>• Student: the worse of the team outcome and the student’s own ceiling (BR-35).<br>• Lists the claims that cause each ceiling.<br>• Runs only at milestones whose outcome mode is claim ceiling (BR-27). |
| FR-TRI-06 | Draft milestone decision | CNC | Must | Draft the decision: minutes, team outcome and each student’s outcome, revision deadline, action items.<br>• Never better than the suggestion; a worse outcome needs a note; a student outcome is never better than the team outcome.<br>• PassWithRevisions requires a deadline and at least one mandatory item.<br>• At advisory milestones (Review 1 and Review 2) the decision record is created with outcome fields empty and no student outcomes; BR-28 does not apply.<br>• At defense milestones the result comes from FR-TRI-13, not from FR-TRI-05.<br>• The decision stores the framework identifier and version at drafting time (FR-FWK-07) and loads the minutes with each author’s name (FR-OBS-11). |
| FR-TRI-07 | Create action item | CNC | Must | Create action items (Mandatory or Recommended), optionally linked to a claim. |
| FR-TRI-08 | Approve decision | CNC | Must | Approve or reject the decision.<br>• Approved when every member approves (BR-09); a rejection requires a comment and clears all signatures. |
| FR-TRI-09 | Publish decision | CNC | Must | Publish the decision and generate the minutes or the revision sheet.<br>• The Program Manager is warned when the publication hours are exceeded (BR-29); the team is notified.<br>• At defense milestones a score sheet is also generated. |
| FR-TRI-10 | Revision follow-up | SYS | Must | Run the follow-up at the revision due date.<br>• All mandatory items Verified → Completed; otherwise Failed and the effective outcome becomes Redo for the team and every student (BR-30); the team and council are notified. |
| FR-TRI-11 | Respond to action item | LDR | Must | Respond to an action item with evidence.<br>• Before the due date. |
| FR-TRI-12 | Verify response | REV (binding); SUP or REV (Review 1/2) | Must | Verify or reject a response.<br>• Rejection requires a note. |
| FR-TRI-13 | Council 1.2 scoring and aggregation | CNC scores; SYS aggregates; PM views | Must | Each council member scores each student on each component of the scoring matrix; the platform aggregates with the configured formula and produces the score sheet and the final result.<br>• Only at milestones whose outcome mode is score matrix; elsewhere the request is refused.<br>• Matrix = score components of the framework × students of the team; each cell is one member’s score for one student on one component, with an optional note. Team-scoped components receive one score for the whole team.<br>• Scoring opens only after the judgments of the session are locked (same rule as BR-31), so that scores are not anchored on tool evidence.<br>• Before the session closes each member sees and edits only own scores; the Chair sees the whole matrix.<br>• Aggregation: per student and component, the average of the members who scored; total = Σ(weight × component score) / Σ(weight) over components with scores; the formula version is stored.<br>• Sending for approval is blocked while any component lacks the score of every member, or a mandatory claim is Pending or Conflict (BR-32).<br>• Final result per student: Pass when the total reaches the pass threshold of the framework and no component is below its floor; otherwise RetakeDefense2. BR-35 still applies.<br>• Claims of the milestone are still computed and shown in the triangulation matrix; the score is the result of the defense milestone, not an aggregated three-pillar score.<br>• The score sheet is exportable; after publication each student sees only own scores (BR-23, BR-35). |
| FR-TRI-14 | Transfer failed items to Council 2 | PM; SYS | Must | Transfer the failed items of a team or a student to the second-defense milestone with their evidence chain.<br>• Sources: a published Council 1.1 decision with outcome RetakeDefense2, or a RetakeDefense2 result at Council 1.2 (a failed revision follow-up gives Redo and is not transferred, BR-30; pending supervisor decision). The server accepts only items offered for the source milestone.<br>• An item of a student is closed by the outcome of that student, an item of the team by the outcome of the team.<br>• Each carry-over records target milestone, team, student (empty for team scope), source decision, the failed claim or score component codes, reason, user and time.<br>• Council 2 uses the criteria of the failed milestone, read from the framework version used by the source decision; it has no criteria of its own.<br>• The evidence chain is kept: the sealed evidence of the source milestone remains accessible from the Council 2 dossier and the old seal is never reopened (BR-19).<br>• Transferred teams register slots and are scheduled like any other team; Council 2 assesses only the transferred items.<br>• Status Pending → Scheduled → Resolved or Failed; the Program Manager sees the list filtered by reason; every transfer is audited and notifies the team and the supervisor. |


##### 3.12.1 Execute Triangulation Algorithm TRI-2 (Non-Screen Function)

Function trigger: Automatically, whenever a claim observation is recorded, derived or modified.

Function description:

Actors/Roles: Platform module (System Scheduler).

Purpose: Consolidate the observations of the Internal, External and Industry pillars into one claim result, without ever averaging the pillars into a score.

Function Details:

Data Fields: Observations on one scale: Level Pass = 2, NeedsRevision = 1, Fail = 0; YesNo 1 or 0; Number as is. Result: status, final value, verdict, ceiling, algorithm version.

Validation Rules: Unavailable observations are ignored; tolerance applies to Number claims only.

Business Rules (Normal Case): Steps: (1) gather the observations of team or student × milestone × claim; (2) none, or a required source missing → Pending, shown as "Insufficient evidence" when caused by an unavailable tool; (3) one observation → SingleSource; (4) several → compare: Level and YesNo must be equal, Number within the tolerance; (5) agreement → Consistent, the External value is preferred as final value (BR-33); (6) disagreement → Conflict, final value empty until the council resolves it; (7) apply operator and threshold → verdict and ceiling; (8) store the algorithm version.

Business Rules (Abnormal Case): At binding milestones a decision cannot be sent for approval while a mandatory claim is Pending or Conflict (BR-32, MSG-TRI-01); at Review 1 and Review 2 this is a warning.


##### 3.12.2 Decide, Approve and Publish (UC-07)

Function trigger: After conflicts are resolved, the council opens the Decision tab of SCR-42.

Function description:

Actors/Roles: Chair, Reviewer, Secretary; Email Service.

Purpose: Draft the outcomes of the team and each student (or the score sheet at defense milestones), add action items, collect every signature and publish.

Function Details:

Data Fields: Minutes with authors, suggested outcome and causing claims, team outcome, student outcomes with reason codes, outcome note, revision deadline, action items (Mandatory or Recommended, due date, linked claim), signatures, framework version used, score sheet.

Validation Rules: No mandatory claim Pending or Conflict at binding milestones (BR-32); outcome never better than the suggestion (BR-28, MSG-TRI-02); a worse outcome needs a note (MSG-TRI-03); student outcome never better than the team outcome (BR-35); PassWithRevisions needs a deadline and a mandatory item.

Business Rules (Normal Case): States: Draft → PendingApproval → Approved → Published. The decision is Approved when every member approves (BR-09) and must be published within the configured hours (default 48, BR-29). Publishing notifies the team; at Review 2 it freezes the demo workflows if they are not frozen yet (FR-REG-09).

Business Rules (Abnormal Case): A rejection with a comment clears every signature and returns the decision to Draft. If publication is late the Program Manager is warned.


##### 3.12.3 Council 1.2 Scoring and Aggregation (FR-TRI-13)

Function trigger: After the judgments of a defense session are locked, council members open the Scores tab of SCR-42.

Function description:

Actors/Roles: Council Member (scores); platform (aggregates); Program Manager (views).

Purpose: Produce the final result of the defense milestone from the configured scoring matrix, where each member scores each student.

Function Details:

Data Fields: Score components (code, name, maximum score, weight, scope, floor), pass threshold, member scores and notes, per-component averages, total score, formula version, final result.

Validation Rules: Only at score-matrix milestones (MSG-TRI-04 otherwise or before the lock); every component must have the score of every member before sending for approval (MSG-TRI-05).

Business Rules (Normal Case): Each member sees only own scores until the session closes; the Chair sees the whole matrix. The platform aggregates by the configured formula, computes Pass or RetakeDefense2 per student and generates the score sheet at publication.

Business Rules (Abnormal Case): A student whose result is RetakeDefense2 becomes a candidate for transfer to Council 2 (FR-TRI-14).


##### 3.12.4 Action Items, Follow-up and Transfer to Council 2 (UC-08)

Function trigger: The Student Leader responds to an action item; a Reviewer or Supervisor verifies it; the platform runs the follow-up at the revision due date; the Program Manager transfers failed items.

Function description:

Actors/Roles: Student Leader, Reviewer, Supervisor (Review 1 and Review 2), Program Manager; Email Service.

Purpose: Track mandatory revisions to closure and carry failed items into Council 2 with their evidence chain.

Function Details:

Data Fields: Action item, response with evidence, verification result and note, revision due date, follow-up result (Completed or Failed), carry-over items.

Validation Rules: Responses before the due date; rejection requires a note; transfers only from published decisions.

Business Rules (Normal Case): States of an action item: Open → Submitted → Verified or Rejected. At the revision due date, if every mandatory item is Verified the follow-up is Completed; transferred items follow Pending → Scheduled → Resolved or Failed.

Business Rules (Abnormal Case): If a mandatory item is not Verified by the due date, the effective outcome becomes Redo for the team and every student automatically (BR-30).

