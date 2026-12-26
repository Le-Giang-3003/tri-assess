# SRS §3.4 — ACD · Academic Setup & Milestone Chain (9 FR)

*Nguồn: trích nguyên văn từ `Report3_Software_Requirement_Specification.docx`, Record of Changes 29/10/2026 (tài liệu không ghi số phiên bản bên trong). Không dịch, không diễn giải. Nếu lệch so với SRS thì SRS đúng.*

#### 3.4 Academic Setup & Milestone Chain Feature (ACD)

This module declares the procedure of the term. Changing milestones, council composition or OGA weights is a change of data, not a redeployment (NFR-21).

| ID | Function | Actor | Priority | Requirement and Acceptance Criteria |
|---|---|---|---|---|
| FR-ACD-01 | Manage terms | PM | Must | Manage terms, including the baseline deadline.<br>• Start and end dates are optional; when both are given, the end date is after the start date.<br>• The Program Manager sets and extends the baseline deadline.<br>• Switching AI per term stays with the Administrator (FR-AI-05). |
| FR-ACD-02 | Import team list | PM | Must | Import the team list of the term (teams, students, leader, supervisors).<br>• Idempotent, matched on email, student code and project code; errors are reported per row and valid rows are still imported; existing lecturers are reused.<br>• Re-import updates the name, major and cohort of existing students but never changes the email or student code. |
| FR-ACD-03 | Create and edit team manually | PM | Should | Create and edit a team manually.<br>• Exactly one leader; at most two supervisors.<br>• Members and supervisors can be changed only while every milestone of the term is still Draft. |
| FR-ACD-04 | Configure milestone | PM | Must | Create and configure a milestone: type, outcome mode, assessment framework, council roles, deadlines, reviewer policy, slot rules.<br>• The framework must be Published and of the same milestone type; defaults follow the Fall 2026 configuration (Appendix 5.5).<br>• Editable while the milestone is Draft or SlotRegistration.<br>• Milestone type takes five values (scope review, design review, eligibility, defense, second defense); a second-defense milestone declares its source milestone instead of a framework.<br>• The milestone declares its order in the chain and its list of required documents (active document tags only). |
| FR-ACD-05 | Edit project description | LDR | Could | The Student Leader edits the project description. |
| FR-ACD-06 | Import lecturer list | ADM, PM | Must | Import the lecturer list.<br>• Idempotent; missing lecturers are reported, never deactivated automatically.<br>• Re-import updates the name and department of existing lecturers but never changes the email or lecturer code. |
| FR-ACD-07 | Configure OGA components | PM | Must | Configure the OGA components of the term (name, weight, floor) according to the syllabus in force.<br>• Seeded from the syllabus; total weight = 100.<br>• Locked once the term has its first OGA score. |
| FR-ACD-08 | Move milestone through lifecycle | PM | Must | Move a milestone through its lifecycle.<br>• Mandatory order Draft → SlotRegistration → Scheduling → Submission → Reviewing → Closed, without skipping, for all five milestone types; every forward step requires that all earlier milestones of the term are Closed.<br>• Draft → SlotRegistration requires a Published framework of the same type (or a source milestone of the same term for a second-defense milestone), configured council roles, generated time slots and a slot registration deadline.<br>• SlotRegistration → Scheduling when the Program Manager closes registration; teams without the required slots and lecturers without any slot are listed first.<br>• Scheduling → Submission happens automatically when the schedule is published (FR-SCH-10), so the submission window never opens before the schedule is known.<br>• Submission → Reviewing when the earliest slot starts, or earlier by the Program Manager.<br>• Reviewing → Closed only when every session is Completed or Cancelled and every decision is Published; otherwise the missing items are listed.<br>• The only backward move is SlotRegistration → Draft, and only without availability. A Closed milestone is read-only; every transition is audited. |
| FR-ACD-09 | Clone milestone chain from previous term | PM | Must | Create the milestone chain of a new term by cloning it from an existing term, then edit it.<br>• The target term must have no milestone yet.<br>• Cloned: every milestone (type, order, outcome mode, reviewer policy, required team slots, teams per council slot, maximum sessions per lecturer, publication hours, finalize cut-off), its council roles, its required documents and the reference to the same Published framework version.<br>• Not cloned: dates and deadlines, time slots, availability, councils, teams and results; every new milestone starts in Draft with empty dates.<br>• The source milestone of a second-defense milestone is remapped to the corresponding milestone of the target term.<br>• The Program Manager keeps the old framework version or points to a newer Published version of the same type; a Draft framework is never cloned.<br>• After cloning, milestones can be added, removed or reordered; acceptance of NFR-21 is building the five-milestone Fall 2026 chain and a chain with a different number of milestones through configuration only.<br>• Each clone records source term, target term, user, time and the milestones created, and is audited. No code change and no redeployment. |


##### 3.4.1 Clone Milestone Chain from Previous Term (FR-ACD-09)

Function trigger: The Program Manager selects a source term and a target term on the Milestone chain screen (SCR-22) and starts the clone.

Function description:

Actors/Roles: Program Manager.

Purpose: Let the program run the next term, whose regulation may have changed, without a code change: the chain is copied and then edited as data.

Function Details:

Data Fields: Source term, target term, list of milestones with type, order, outcome mode, policies, council roles, required documents and framework version.

Validation Rules: The target term has no milestone. Only Published frameworks are referenced. Dates, slots, availability, councils, teams and results are not copied.

Business Rules (Normal Case): The platform copies every milestone in order, remaps the source milestone of the second-defense milestone into the target term, leaves every date empty and sets every milestone to Draft. The Program Manager may then keep or upgrade the framework version, and add, remove or reorder milestones.

Business Rules (Abnormal Case): If the target term already has a milestone, the clone is refused (MSG-ACD-01). If a referenced framework has been archived, the Program Manager must point the milestone to a Published version before Draft → SlotRegistration.

