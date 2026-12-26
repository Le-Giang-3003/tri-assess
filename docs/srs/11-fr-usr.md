# SRS §3.3 — USR · Users & System Administration (6 FR)

*Nguồn: trích nguyên văn từ `Report3_Software_Requirement_Specification.docx`, Record of Changes 29/10/2026 (tài liệu không ghi số phiên bản bên trong). Không dịch, không diễn giải. Nếu lệch so với SRS thì SRS đúng.*

#### 3.3 Users & System Administration Feature (USR)

Accounts of students and lecturers come from import; there is no self-registration. The only accounts created by hand are Administrator and Program Manager accounts, by the Administrator (BR-06, BR-20). The module is used by the Administrator, but FR-USR-04 belongs to students and FR-USR-05 to every user. Profiles are created only by import; email, student code and lecturer code are the matching keys. The Administrator can correct these data on an existing account (FR-USR-01).

| ID | Function | Actor | Priority | Requirement and Acceptance Criteria |
|---|---|---|---|---|
| FR-USR-01 | Manage users and account roles | ADM | Must | Search, deactivate and reactivate users; assign account roles.<br>• One person may hold several roles; the Administrator grants ProgramManager to an imported lecturer. The first Administrator is seeded at deployment. No hard delete.<br>• Profiles are created only by import. The Administrator can correct the email, name, codes and profile fields of an existing account; a new email removes the Google link and signs the user out. A later import overwrites the name, major, cohort and department (pending supervisor confirmation).<br>• Student and Lecturer roles are assigned only by import; the Administrator grants and revokes only Admin and ProgramManager.<br>• ProgramManager is granted only to an account with a lecturer profile; Admin is never granted to an account with the Student role.<br>• At least one active Administrator always remains: revoking the role from or deactivating the last Administrator is refused, also when done on oneself; the check and the write happen in one transaction.<br>• Deactivation revokes every refresh token of the user. A user with active assignments can still be deactivated; the response lists those assignments so that the Program Manager can replace the person (FR-SCH-13).<br>• Search by keyword (email, name, code), role, status and GitHub username, with paging. |
| FR-USR-02 | Manage system settings | ADM | Should | Manage system settings.<br>• No secret is stored as a setting.<br>• Deferred to the AI module: only a catalogue of keys declared by the code can be edited, with types and value limits; keys cannot be created or deleted. |
| FR-USR-03 | Search audit log | ADM | Must | Search the audit log.<br>• Filter by user, entity type or a single record, action and period; old and new values are shown.<br>• A period of at most 31 days is mandatory.<br>• Results show the email and name of the actor, newest first.<br>• Administrator only, because the audit log holds IP addresses and old values of every table. |
| FR-USR-04 | Declare GitHub username | LDR, MEM; ADM releases | Must | A student declares own GitHub username.<br>• Unique across all students, case-insensitive; follows the GitHub naming rules (1 to 39 characters, letters, digits and single hyphens, no leading or trailing hyphen).<br>• Can be changed at any time but not cleared; sealed measures are kept, a change applies to the next measurement.<br>• A username taken by another account can be released by the Administrator with a mandatory reason, recorded in the audit log.<br>• Whoever can see a team’s dashboard can see the usernames of that team; there is no free username lookup for non-administrators. |
| FR-USR-05 | Data-processing notice and acknowledgement | All; ADM authors | Must | Show the data-processing notice and record each person’s acknowledgement before first use and whenever the notice version changes.<br>• The notice states what is stored, why, for how long, which documents and source code are sent to which LLM provider, and whom to contact; the Administrator writes it in five mandatory fields.<br>• Until acknowledged, no other page is reachable; acknowledgements are stored per version and every version is kept unchanged.<br>• A separate, optional research consent can be given or withdrawn on My account; refusing it never blocks use of the platform.<br>• Version numbers are assigned by the platform; each version has an effective time. Before that time users are reminded and may acknowledge early but are not blocked; at most one pending version, which can be withdrawn before it takes effect.<br>• The Administrator sees who has not acknowledged the current version, filtered by role. |
| FR-USR-06 | Export permission report | ADM; PM reads conflicts | Must | Export the permission report: who holds which role and which assignment, in which team and milestone.<br>• One line per person × role or assignment, with team, milestone, role, grant date and account status.<br>• A conflict section detects: a supervisor who is also a council member of the same team (BR-02); a role count that does not match the configured council roles; a team without exactly one leader; an inactive account with active assignments.<br>• Filter by term, milestone, team and role; export to Excel and CSV; every export is stored and logged in the audit log.<br>• Only the Administrator exports the file; the Program Manager reads the conflict section of the milestone being scheduled. |


##### 3.3.1 Export Permission Report (FR-USR-06)

Function trigger: The Administrator opens the Permission report screen (SCR-12) and requests an export; the Program Manager opens the conflict section while scheduling a milestone.

Function description:

Actors/Roles: Administrator; Program Manager (conflict section only).

Purpose: Make every role and assignment visible in one place and detect configuration errors before the sessions, because a violation of BR-02 invalidates the triangulation of that team.

Function Details:

Data Fields: Person, account role or assignment, team, milestone, council role, grant date, account status; conflict type and description.

Validation Rules: Filters: term, milestone, team, role. Export formats: Excel and CSV.

Business Rules (Normal Case): The platform lists one line per person and role or assignment, evaluates the four conflict checks, stores the generated file with the exporting user and time, and records an Export entry in the audit log.

Business Rules (Abnormal Case): Conflicts found are highlighted with the rule they break; the Program Manager corrects them through manual scheduling or member replacement (FR-SCH-07, FR-SCH-13). A Program Manager cannot export the file.

