# SRS §3.1.4 — Non-Screen (Background) Functions

*Nguồn: trích nguyên văn từ `Report3_Software_Requirement_Specification.docx`, Record of Changes 29/10/2026 (tài liệu không ghi số phiên bản bên trong). Không dịch, không diễn giải. Nếu lệch so với SRS thì SRS đúng.*

##### 3.1.4 Non-Screen Functions

These functions are executed by platform modules, which are not actors.

| # | Feature | System Function | Description |
|---|---|---|---|
| 1 | Evidence | Seal submissions (FR-EVD-05) | System Scheduler. Runs every 5 minutes at the LockAt of each team; idempotent and catches up after a restart (NFR-09); a GitHub failure does not block sealing (NFR-10); a missing required document seals the set as incomplete. |
| 2 | Observations | Generate evidence dossier (FR-OBS-08) | System Scheduler. Runs after sealing; the Industry part stays hidden from council members until the judgments are locked (BR-31). |
| 3 | Observations | Compute individual eligibility (FR-OBS-09) | System Scheduler. Runs whenever OGA scores or attendance change; warns the supervisor and the student before the session (BR-39). |
| 4 | Triangulation | Derive observations (FR-TRI-01) | System Scheduler. Runs when the source data change, following the derivation rules of the framework. |
| 5 | Triangulation | Compute claim results – TRI-2 (FR-TRI-02) | System Scheduler. Runs when an observation changes; recomputation for one team within 2 s (NFR-03); stores the algorithm version. |
| 6 | Triangulation | Revision follow-up (FR-TRI-10) | System Scheduler. Runs at the revision due date; unverified mandatory items set the effective outcome to Redo for the team and every student (BR-30). |
| 7 | Analytics | Synchronize commits and pull requests (FR-ANL-01) | Analytics Engine. Every 6 hours and on demand; incremental; aware of rate limits. |
| 8 | Analytics | Snapshot at sealing (FR-ANL-02) | Analytics Engine. At sealing; records the tool versions. |
| 9 | Analytics | Early warnings (FR-ANL-04) | Analytics Engine. Before each milestone (extension). |
| 10 | AI | Execute AI checks (FR-AI-02) | AI Assessment Service. When a run is triggered; the output must match the JSON schema, otherwise the run is Failed. |
| 11 | Framework | Seed frameworks (FR-FWK-06) | Platform. At deployment; idempotent seeder keyed by business key. |
| 12 | Reporting | In-application notifications (FR-RPT-04) | Platform. On workflow events (extension). |

