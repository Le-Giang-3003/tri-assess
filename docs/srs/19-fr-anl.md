# SRS §3.11 — ANL · Analytics Engine (4 FR)

*Nguồn: trích nguyên văn từ `Report3_Software_Requirement_Specification.docx`, Record of Changes 29/10/2026 (tài liệu không ghi số phiên bản bên trong). Không dịch, không diễn giải. Nếu lệch so với SRS thì SRS đúng.*

#### 3.11 Analytics Engine Feature (ANL)

The Analytics Engine is deterministic and uses no AI, which is why it can stand as evidence before the council.

| ID | Function | Actor | Priority | Requirement and Acceptance Criteria |
|---|---|---|---|---|
| FR-ANL-01 | Synchronize commits and pull requests | SYS | Must | Synchronize commits and pull requests.<br>• Every 6 hours and on demand; incremental; aware of rate limits.<br>• On demand by the supervisor, the Program Manager or the Student Leader, at most once every 10 minutes for each repository. |
| FR-ANL-02 | Snapshot at sealing | SYS | Must | Take a snapshot at sealing (GitHub, SonarQube, coverage).<br>• Records the tool versions. |
| FR-ANL-03 | Repository analytics dashboard | SUP, PM, LDR, MEM; CNC after lock | Must | Dashboard: weekly commit distribution per student, actual versus declared contribution, share of reviewed pull requests, quality and coverage trends.<br>• Merge commits are excluded.<br>• Council members cannot see the dashboard of the team they assess until the judgments are locked (BR-31); afterwards they see everything.<br>• Supervisors see it throughout the term on purpose (formative), because the Internal pillar is locked at sealing (BR-40).<br>• A team sees only its own dashboard. |
| FR-ANL-04 | Early warnings before milestone | SYS | Should | Send early warnings to the supervisor and the team before each milestone.<br>• Rules: commits concentrated on one person; commits concentrated in the last weeks; fewer than 20 use cases with 3 to 7 transactions; gap between declared and committed share. |


##### 3.11.1 Analytics Engine: Input, Processing and Output

Function trigger: Scheduled synchronization every 6 hours, on-demand synchronization by a Supervisor, the Program Manager or the Student Leader, and the snapshot at sealing.

Function description:

Actors/Roles: Platform module (Analytics Engine); GitHub API, SonarQube.

Purpose: Provide deterministic, reproducible measurements that serve as one of the three pillars of a claim; the same input always gives the same result.

Function Details:

Data Fields: Input: commits and pull requests of the registered repository, each student’s GitHub username, the contribution table (declared shares and owned code paths), SonarQube and coverage snapshots at the sealed commit. Output: per-student and per-team values for the contribution claims (C4, R2-05), code ownership (A1) and regular work (TC2), reference dashboards and early warnings.

Validation Rules: Each metric has a published definition (formula, unit, better direction, claim it feeds), following ISO/IEC/IEEE 15939. Merge commits are excluded. No threshold is hard-coded; thresholds live in the assessment framework (NFR-21).

Business Rules (Normal Case): Metric values become Industry observations of the claims through the derivation rules (FR-TRI-01). Analytics never scores and never concludes (BR-08); it does not penalise students automatically, the council reviews the data and asks questions.

Business Rules (Abnormal Case): If GitHub or SonarQube is unavailable, the affected Industry observations are Unavailable and the claims are shown as "Insufficient evidence"; sealing and decisions are not blocked (NFR-10, BR-34).

