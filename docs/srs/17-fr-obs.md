# SRS §3.9 — OBS · Council Session & Observations (11 FR)

*Nguồn: trích nguyên văn từ `Report3_Software_Requirement_Specification.docx`, Record of Changes 29/10/2026 (tài liệu không ghi số phiên bản bên trong). Không dịch, không diễn giải. Nếu lệch so với SRS thì SRS đúng.*

#### 3.9 Council Session & Observations Feature (OBS)

People record their observations here. Without this module there would be nothing to compare with the tools, and the platform would become "AI grading", which BR-08 and BR-22 forbid.

| ID | Function | Actor | Priority | Requirement and Acceptance Criteria |
|---|---|---|---|---|
| FR-OBS-01 | Record Internal judgments | SUP | Must | Record Internal judgments for the manual Internal claims of the milestone and confirm the team’s declarations.<br>• Before the team’s LockAt; read-only after sealing (BR-40).<br>• Level with a note; confirmation is time-stamped.<br>• Includes each student’s attendance rate at supervisor meetings (claim S2). |
| FR-OBS-02 | Declare contribution table | LDR | Must | Declare the contribution table of the milestone (role, tasks, owned code paths, hours, share).<br>• Total share = 100.<br>• Owned code paths are glob patterns used by claim A1.<br>• The supervisor confirms through FR-OBS-01. |
| FR-OBS-03 | Enter OGA scores | SUP | Must | Enter the OGA scores of Reports 1 to 7 for each student.<br>• Scale 0 to 10.<br>• Reports 1 to 6 are editable until the team’s Council 1.1 session starts; Report 7 until the Council 1.2 session starts (pending supervisor confirmation).<br>• Shows the current OGA (BR-36) and warns about components below the floor. |
| FR-OBS-04 | Record External judgments | CNC | Must | Record External judgments for the manual External claims.<br>• Tool evidence is hidden until the lock (BR-31); the lock itself belongs to FR-OBS-10.<br>• An edit after the lock keeps the initial value and requires a note. |
| FR-OBS-05 | Record demo results | CNC | Must | Record demo results per workflow and per use case, including the transaction check of three random use cases.<br>• The platform proposes three random Completed use cases.<br>• A use case counts as completed only if its demo passes (BR-33).<br>• Records the SHA shown by the demo build and warns when it differs from the sealed commit (BR-42). |
| FR-OBS-06 | Record demo defects | CNC | Must | Record defects found during the demo with severity, reproduction steps and screenshots.<br>• Severity Minor, LogicError or ShowStopper; counts feed claims B3 and B4. |
| FR-OBS-07 | Record attendance | CNC | Must | Record attendance.<br>• The absence reason is optional; feeds claim C5. |
| FR-OBS-08 | Generate evidence dossier | SYS | Must | Generate the evidence dossier for the council after sealing.<br>• Traceability matrix, use case ratio, contribution share versus commit share, commit timeline, derived observations; AI results only if a run exists.<br>• Readable by the council before the session; the Industry part stays hidden until the lock (BR-31).<br>• Also readable by the supervisor; students and the Program Manager are refused. |
| FR-OBS-09 | Compute individual eligibility | SYS | Must | Compute the personal conditions (A3, S1, S2) as soon as data exist and warn the supervisor and the student.<br>• Recomputed whenever OGA or attendance changes.<br>• Warns when a condition fails; shown in the evidence dossier (BR-39). |
| FR-OBS-10 | Open, lock and close session | CNC | Must | Open and close a review session, and lock the initial judgments of the council.<br>• Opening requires a Sealed evidence set and a council member of that session; status becomes InProgress.<br>• At milestones with a Chair (defense, second defense) only the Chair opens, locks and closes; at Review 1, Review 2 and Council 1.1 any council member, and the action is attributed to that person.<br>• Locking records the lock time, captures the initial value of every manual External observation, then reveals the Industry evidence and computes claim results (BR-31, FR-TRI-02).<br>• Closing requires recorded attendance and locked judgments; a Completed session cannot be reopened; a Cancelled session cannot be opened. |
| FR-OBS-11 | Concurrent minutes | CNC | Must | Several council members write the minutes of one session on one screen at the same time, each line tied to its author.<br>• The minutes are an ordered list of lines, each with author, creation time and last edit time.<br>• Every council member of the session adds, edits and deletes own lines; the Chair and the Secretary may edit and delete every line, and each such edit records who made it.<br>• A change appears on the other members’ screens within 2 s; the people currently in the session are shown.<br>• Two people editing the same line: the second is refused with the current content, never silently overwritten.<br>• On loss of connection the client keeps a local draft and resends it; no line already accepted by the server is lost.<br>• The minutes become read-only when the session is Completed or its decision is Approved; they are loaded into the decision with each author’s name (FR-TRI-06). |


##### 3.9.1 Conduct Council Session (UC-05)

Function trigger: The Chair (or, at Review 1, Review 2 and Council 1.1, any council member) opens the session of a team from the Council session workspace (SCR-42).

Function description:

Actors/Roles: Chair, Reviewer, Secretary.

Purpose: Run the live assessment: record attendance, demo results, defects, minutes and independent human judgments before triangulating with tool evidence.

Function Details:

Data Fields: Attendance status, demo result per workflow and use case (passed or failed, transactions), defect severity (Minor, LogicError, ShowStopper) and reproduction steps, demo SHA, External judgments (level and note), minute lines with authors, initial values.

Validation Rules: The evidence set must be Sealed; the actor must be a council member of the session. Use cases count as completed only if their demo passes (BR-33).

Business Rules (Normal Case): States: Scheduled → InProgress → Completed. Blind-then-reveal: Industry evidence (AI and analytics) is hidden from the council until the initial judgments are locked (BR-31); locking captures the initial values, reveals the Industry column and computes the claim results. Any later edit keeps the initial value and requires a note. Closing requires attendance and locked judgments.

Business Rules (Abnormal Case): If the demo SHA differs from the sealed commit, the council is warned (BR-42, MSG-OBS-01). If two members edit the same minute line, the second edit is refused with the current content (MSG-OBS-02). A Cancelled session cannot be opened.


##### 3.9.2 Concurrent Minutes (FR-OBS-11)

Function trigger: A council member opens the Minutes tab of SCR-42 for a session.

Function description:

Actors/Roles: Council Member (Reviewer, Chair, Secretary).

Purpose: Let several members take notes in real time without blocking each other; at Review 1, Review 2 and Council 1.1 there is no Secretary and all reviewers write the minutes.

Function Details:

Data Fields: Line sequence, content, author, creation time, last edit time, last editor.

Validation Rules: Own lines only, except Chair and Secretary who may edit every line; optimistic concurrency per line; soft delete.

Business Rules (Normal Case): Each added or edited line is broadcast to the other members within 2 s (NFR-03) and the members present are shown. When the decision is drafted, the minutes are copied into it with each author’s name, giving the "who recorded it" step of the three-click trace (NFR-14).

Business Rules (Abnormal Case): Concurrent edits of the same line: the later one is refused with the current content. Connection loss: the local draft is resent on reconnection. After the session is Completed or the decision is Approved the minutes are read-only.

