# SRS §5.4 — Constraints, Assumptions, Scheduling Constraints, Open Issues

*Nguồn: trích nguyên văn từ `Report3_Software_Requirement_Specification.docx`, Record of Changes 29/10/2026 (tài liệu không ghi số phiên bản bên trong). Không dịch, không diễn giải. Nếu lệch so với SRS thì SRS đúng.*

#### 5.4 Other Requirements

Constraints:

C-1: Clean Architecture with four projects (Domain, Application, Infrastructure, Api) and Domain-Driven Design; one monorepo containing backend, frontend and documents.

C-2: The reusable libraries for repository activity and code quality do not reference the TriAssess domain.

C-3: Schema changes only through Entity Framework Core migrations.

C-4: Secrets are never stored in the database or the repository.

C-5: OpenAPI contracts are defined before the frontend implementation.

C-6: User interface labels are written in Vietnamese and translated into English; technical terms remain in English.

C-7: All submitted academic documents and diagrams are in English.

C-8: AI prompts, model parameters and model versions are version-controlled in the repository.

C-9 Technology: .NET 8 / ASP.NET Core, EF Core and SQL Server; SignalR for real-time minutes; React 18 with TypeScript; GitHub App, SonarQube and an LLM behind an interface; xUnit, Playwright and k6 for testing; GitHub Actions and Docker for CI and deployment.

Assumptions & Dependencies:

A-1: Lecturers and students use university Google Workspace accounts; otherwise the fallback password becomes Must.

A-2: Teams host their repository on GitHub and can install the GitHub App with read access; otherwise repository-based claims become Unavailable.

A-3: SonarQube (self-hosted or SonarCloud) and coverage reports per commit are produced by the team’s CI pipeline.

A-4: An LLM provider quota and a token budget exist for the term; otherwise AI is switched off for the term and the platform keeps working (BR-34).

A-5: The program confirms the holder of the Program Manager account before the pilot; this blocks the pilot, not development.

A-6: Pilot data come only from consenting participants and are exported anonymised; the fallback is a simulated session on anonymised records.

A-7: A staging environment with SQL Server and Docker is available to run k6 and Playwright.

A-8: Where real data are not yet available, sample repositories and seed data are used.

A-9: The structure of the team and lecturer import files is stable.

Scheduling Constraints:

H1: one session per team per milestone.

H2: the team is available.

H3: every assigned council member is available.

H4: a lecturer is in only one council slot at a time.

H5: at most the configured number of teams per council slot (3 by default).

H6: BR-02 for every council role.

H7: BR-12 for the Reviewer role.

H8: at most the configured maximum number of sessions per lecturer.

H9: the number of members per role matches the configured council roles of the milestone.

Soft goals: balanced workload, filled council slots, consecutive slots for a council in one day, fewer review days per lecturer. Phase 2: one room per council per slot, few room changes between consecutive slots, same building preferred.

Open Issues Pending Supervisor Decision:

| # | Issue | Impact |
|---|---|---|
| 1 | Reviewer policy of Council 1.2 and Council 2 (proposed: Free and KeepAtLeastOne). | Configuration data of the two milestones; no code impact. |
| 2 | Ceiling of claims A1 and A2: the syllabus states RetakeDefense2, the Council 1.1 guideline states Redo (currently Redo). | Blocks seeding of SE-COMMITTEE-1.1. |
| 3 | Score components and pass threshold of SE-DEFENSE-1.2. | Blocks seeding of the Council 1.2 framework and real use of FR-TRI-13. |
| 4 | Level conversion thresholds for TC2 and Industry metrics; tolerances of B1, B2 and C4; check keys of C1a and C3. | Blocks publishing SE-COMMITTEE-1.1. |
| 5 | Approval of the 12 + 13 Review claims and the threshold of R2-05. | Blocks seeding the two Review frameworks. |
| 6 | Required document tags of each milestone (proposed: Review 1 Report1–2; Review 2 Report3–4; Council 1.1 Report1–6, Slide, DemoScript; Council 1.2 Slide; Council 2 the sealed set of the source milestone). | Seed of required documents; no code impact. |
| 7 | Council 2 consistency: items from two source milestones, claims versus score components, whether a failed revision follow-up is transferred, and the final result when Council 2 is failed. | Detailed API of FR-TRI-14. |
| 8 | Per-member judgments needed to compute council agreement (Krippendorff’s α) for RQ2; the current model keeps one External value per claim. | One additional table and changes to FR-OBS-04 and FR-OBS-10 if adopted. |
| 9 | Deadline for entering the Report 7 OGA score (proposed: until the Council 1.2 session starts). | Claims A3, S1 and B5 at Council 1.2. |
| 10 | Who verifies action items when the reviewer is no longer available after the session (proposed: the Chair, or a replacement named by the Program Manager with a reason). | Avoids an automatic Redo caused by an operational gap. |
| 11 | Anonymisation of identifiers in the research dataset; data retention period; verification that a GitHub username belongs to the student. | FR-RPT-05, FR-USR-05, FR-USR-04. |
| 12 | Rights of the Administrator to edit an account and to reset a password (specified as built). | FR-USR-01, FR-AUTH-05, BR-06. |
| 13 | Outcomes that Council 2 can give; items transferred when Council 1.2 is failed on the total only, when Council 1.1 chooses the second defense without a claim, or when one student gets it while the team passes. | FR-TRI-14. |

