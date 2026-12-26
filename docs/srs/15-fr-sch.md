# SRS §3.7 — SCH · Scheduling (13 FR)

*Nguồn: trích nguyên văn từ `Report3_Software_Requirement_Specification.docx`, Record of Changes 29/10/2026 (tài liệu không ghi số phiên bản bên trong). Không dịch, không diễn giải. Nếu lệch so với SRS thì SRS đúng.*

#### 3.7 Scheduling Feature (SCH)

Scheduling has two phases: phase 1 solves the hard constraints on people, phase 2 assigns rooms, because rooms are often allocated later (BR-16).

| ID | Function | Actor | Priority | Requirement and Acceptance Criteria |
|---|---|---|---|---|
| FR-SCH-01 | Manage daily slot templates | ADM | Must | Manage the daily slot templates.<br>• Already generated slots are not affected. |
| FR-SCH-02 | Generate slots for review days | PM | Must | Generate slots for the selected review days.<br>• Five slots per day; no duplicates. |
| FR-SCH-03 | Register lecturer availability | LEC | Must | A lecturer registers free slots.<br>• No limit on the number of slots; until the common deadline of the milestone. |
| FR-SCH-04 | Register team availability | LDR | Must | The team registers free slots.<br>• Exactly the required number of team slots, saved in one transaction, before the common deadline. |
| FR-SCH-05 | Run phase-1 scheduling | PM | Must | Run phase-1 scheduling: form councils with all roles and place teams in slots and positions.<br>• Hard constraints H1 to H9 (Appendix 5.4); every run is recorded and an infeasible run is explained.<br>• Scheduling does not depend on submission: every team that takes part in the milestone is scheduled (Council 1.2: teams that passed Council 1.1 or completed their revisions; Council 2: teams with transferred items; otherwise every team that is not suspended), also a team that has uploaded nothing; the schedule is applied and published before the submission window. |
| FR-SCH-06 | Compare and apply run | PM | Must | Compare runs and apply one run.<br>• Only one applied run per phase; applying computes LockAt.<br>• Applying does not change the milestone state; that belongs to FR-SCH-10. |
| FR-SCH-07 | Form councils and schedule manually | PM | Must | Form councils and place teams manually, or adjust an applied schedule.<br>• Uses the same constraint validator as FR-SCH-05, 12 and 13; moving a team recomputes LockAt. |
| FR-SCH-08 | Manage rooms | PM | Should | Manage rooms.<br>• Deactivate, never delete. |
| FR-SCH-09 | Phase-2 room assignment | PM | Should | Run phase-2 room assignment or assign rooms manually.<br>• One room per council per slot; reports the number of room changes. |
| FR-SCH-10 | Publish schedule | PM | Must | Publish the schedule and send notifications.<br>• Every council member and every team member is notified.<br>• Requires the milestone in Scheduling with an applied phase-1 run or a complete manual schedule; publishing moves the milestone to Submission and opens the submission window (FR-ACD-08).<br>• Room assignment is not a precondition; rooms can be added after publication (BR-16). |
| FR-SCH-11 | View own schedule | LEC, LDR, MEM | Must | View own schedule with role, time, room and council. |
| FR-SCH-12 | Cancel or reschedule session | PM | Must | Cancel or reschedule one review session.<br>• Cancelling sets Cancelled with a mandatory reason; a Completed session cannot be cancelled, nor a session whose decision is Approved or Published.<br>• Rescheduling moves the session to another council slot through the shared validator and recomputes LockAt.<br>• An evidence set already Sealed stays unchanged even if the new LockAt is later (BR-19); the Program Manager is warned.<br>• Both actions notify the team and the council and are audited. |
| FR-SCH-13 | Replace council member | PM | Must | Replace a council member after the schedule is applied.<br>• Only while every session of that council is Scheduled.<br>• Shared validator: BR-02 for every role, BR-12 for the Reviewer role according to the reviewer policy, role counts of the configured council roles, and H3.<br>• Mandatory reason; audited; the old member, the new member and the teams concerned are notified. |


##### 3.7.1 Register Availability (UC-01)

Function trigger: A lecturer or a Student Leader opens the availability screen (SCR-30 or SCR-52) while the milestone is in SlotRegistration.

Function description:

Actors/Roles: Lecturer, Student Leader.

Purpose: Collect the free slots that the scheduler needs.

Function Details:

Data Fields: Milestone, time slots selected, registration deadline.

Validation Rules: Lecturers: no limit (BR-03). Team: exactly the required number of slots (default 10), saved in one transaction (BR-04); only the Student Leader (BR-05).

Business Rules (Normal Case): The selection is saved before the common deadline and can be changed until then.

Business Rules (Abnormal Case): A team selection with a different number of slots is refused (MSG-SCH-01). After the deadline the selection is read-only; when the Program Manager closes registration, teams and lecturers that have not registered are listed.


##### 3.7.2 Generate and Apply Schedule (UC-02)

Function trigger: The Program Manager runs the scheduler from Schedule runs & compare (SCR-25).

Function description:

Actors/Roles: Program Manager; Email Service.

Purpose: Form councils with every configured role and assign teams to slots according to availability and the academic constraints.

Function Details:

Data Fields: Review dates, time slots, councils and council roles (Reviewer, Chair, Secretary), teams per council slot, rooms, LockAt.

Validation Rules: Hard constraints H1 to H9; the council must match the configured composition of the milestone; every team of the milestone is scheduled regardless of submission.

Business Rules (Normal Case): Phase 1 forms councils and places teams; the Program Manager compares runs and applies one, which computes the LockAt of each team (00:00 UTC+7 on the review day minus the configured cut-off hours, BR-18). Phase 2 assigns rooms (extension). Publishing notifies everyone and moves the milestone to Submission. Supervisors never sit on their own team’s council (BR-02); reviewer continuity follows the reviewer policy (BR-12).

Business Rules (Abnormal Case): An infeasible run names the blocking constraint. Manual council forming (FR-SCH-07) is always available as the fallback.

