# SRS §3.13 — RPT · Reporting (5 FR)

*Nguồn: trích nguyên văn từ `Report3_Software_Requirement_Specification.docx`, Record of Changes 29/10/2026 (tài liệu không ghi số phiên bản bên trong). Không dịch, không diễn giải. Nếu lệch so với SRS thì SRS đúng.*

#### 3.13 Reporting Feature (RPT)

Views and exports are always limited to the requester’s assignments.

| ID | Function | Actor | Priority | Requirement and Acceptance Criteria |
|---|---|---|---|---|
| FR-RPT-01 | Milestone progress dashboard | PM | Must | Progress dashboard per milestone.<br>• Slots, evidence sets, observations, conflicts, decisions, outcomes. |
| FR-RPT-02 | Export milestone summary | PM | Should | Export the milestone summary.<br>• Excel file of outcomes and action items. |
| FR-RPT-03 | View published decision | LDR, MEM | Must | The team views the published decision, action items and claim results.<br>• Nothing is visible before publication (BR-23).<br>• Each student sees the team outcome and own outcome, not other students’.<br>• At score-matrix milestones each student sees own component scores and total, not the score given by each council member. |
| FR-RPT-04 | In-application notifications | SYS | Should | In-application notifications for the main events.<br>• Registration opened, schedule published, 24 h before LockAt, sealed, decision published, action item due, follow-up result, session cancelled or moved, council member replaced, transfer to Council 2. |
| FR-RPT-05 | Export anonymised research dataset | PM | Should | Export the anonymised research dataset.<br>• Per claim: source values, agreement status, initial versus final External value, AI confirmation; no names or codes, and raw sequential identifiers are not exported.<br>• Contains only data of people who have all given research consent (FR-USR-05); excluded lines are counted in the accompanying report.<br>• Each line includes the framework version, sealed commit, prompt version and AI model. |

