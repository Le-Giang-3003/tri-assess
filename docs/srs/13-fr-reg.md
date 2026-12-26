# SRS §3.5 — REG · Scope & Traceability (10 FR)

*Nguồn: trích nguyên văn từ `Report3_Software_Requirement_Specification.docx`, Record of Changes 29/10/2026 (tài liệu không ghi số phiên bản bên trong). Không dịch, không diễn giải. Nếu lệch so với SRS thì SRS đúng.*

*Cập nhật 2026-12-26 (`FR-REG-01`, `03`, `05`): version 1.0 chỉ cần file, danh sách tính năng do trưởng nhóm khai ở phiên bản sau. Report 3 v1.1 chưa ghi thay đổi này.*

#### 3.5 Scope & Traceability Feature (REG)

Assessment follows the chain feature → use case → design → test case → demo script. Without this module the platform would not know what the team promised in order to compare it with what was built.

| ID | Function | Actor | Priority | Requirement and Acceptance Criteria |
|---|---|---|---|---|
| FR-REG-01 | Load registration form version 1.0 | PM, SUP | Must | Upload the registration form version 1.0 as a file.<br>• Created directly as Approved; can never be edited (BR-25).<br>• The feature list is not required here; the Student Leader enters it in the next version (FR-REG-02). |
| FR-REG-02 | Create registration version and Record of Changes | LDR | Must | Create a new version from the latest one, edit features and write the Record of Changes.<br>• Features are copied from the previous version.<br>• Each change line is Added, Modified or Deleted and is linked to a Review 1 action item or states another reason.<br>• Blocked once a baseline exists. |
| FR-REG-03 | Submit registration version | LDR | Must | Submit a version to the supervisor.<br>• An attached file is mandatory; its SHA-256 is stored.<br>• The version has at least one feature. |
| FR-REG-04 | Approve or return registration version | SUP | Must | Approve or return a submitted version.<br>• Returning requires a comment. |
| FR-REG-05 | Mark baseline | SUP | Must | Mark an approved version as the baseline.<br>• The version has at least one feature.<br>• Only before the baseline deadline of the term; one baseline per team; the team is notified. |
| FR-REG-06 | Manage use case register | LDR | Must | Manage the use case register (code, name, feature, registered in Report 3, transaction count, status).<br>• Once a baseline exists, the feature must belong to it.<br>• A dropped or changed use case needs a note.<br>• Editable until the evidence set of Council 1.1, the first binding milestone of the chain where claims B1 and B2 count use cases, is sealed. |
| FR-REG-07 | Confirm use case status | SUP | Must | Confirm the use case statuses of the team.<br>• One by one or in bulk; a later status change clears the confirmation. |
| FR-REG-08 | Register demo workflows | LDR | Must | Register demo workflows with covered use cases, actor, precondition, expected result, presenter and duration.<br>• 4 to 7 workflows; at least one with an exception path; every main actor appears (warning otherwise). |
| FR-REG-09 | Freeze demo workflow list | SYS, SUP, REV | Must | Freeze the workflow list: the supervisor freezes it once it satisfies BR-26, and publishing the Review 2 decision freezes it if it is still open; afterwards changes need a note from the supervisor or a reviewer.<br>• Changes after the freeze are recorded in the audit log. |
| FR-REG-10 | Traceability matrix | Assigned users | Must | Traceability matrix: baseline feature → use case → workflow → demo result, and baseline features without a completed use case.<br>• Exportable; used in the evidence dossier. |


##### 3.5.1 Manage Registration Versions and Baseline (UC-03)

Function trigger: The Student Leader creates a new registration version from the latest one; the Supervisor reviews a submitted version; the Program Manager or Supervisor loads version 1.0.

Function description:

Actors/Roles: Student Leader, Supervisor; Program Manager (version 1.0 only).

Purpose: Manage the successive versions of the project scope until the Supervisor approves the baseline, which becomes the reference for the later milestones.

Function Details:

Data Fields: Version number, feature list (code, actor, priority, in or out of scope), Record of Changes lines (Added, Modified, Deleted, linked action item or reason), attached file with SHA-256, return comment.

Validation Rules: An attached file and at least one feature are mandatory to submit. A version without features cannot become the baseline. Returning requires a comment. No new version can be created once a baseline exists. Features in the use case register must belong to the baseline.

Business Rules (Normal Case): States: Draft → Submitted → Approved → Baseline. Version 1.0 is created as Approved and is immutable (BR-25). The Supervisor marks one approved version as the baseline before the baseline deadline, and the team is notified.

Business Rules (Abnormal Case): After the baseline deadline the baseline cannot be set (MSG-REG-01); the Program Manager may extend the deadline (FR-ACD-01). Deviations discovered after the baseline are not edited in the form; the team explains them through action item responses (BR-25).

