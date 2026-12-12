# SRS §4 — Non-Functional Requirements (28 NFR) & External Interfaces

*Nguồn: trích nguyên văn từ `Report3_Software_Requirement_Specification.docx`, Record of Changes 29/10/2026 (tài liệu không ghi số phiên bản bên trong). Không dịch, không diễn giải. Nếu lệch so với SRS thì SRS đúng.*

### 4. Non-Functional Requirements


#### 4.1 External Interfaces

This section specifies how TriAssess interacts with users, external software systems and data files.

User interface: responsive web application usable from 360 px width (NFR-16); a whole council session is run on one page (SCR-42); user interface labels are in Vietnamese while technical terms stay in English. Minute lines are synchronized between council members in real time through a SignalR channel.

Interface 1 – Google OAuth 2.0 / OpenID Connect: user authentication with the authorization code flow and PKCE.

Interface 2 – GitHub API (through a GitHub App): commits, pull requests, HEAD SHA and access checks; HTTPS and JSON.

Interface 3 – SonarQube Web API: code quality measures at a given commit; HTTPS and JSON.

Interface 4 – Coverage reports: line and branch coverage parsed from Cobertura XML files produced by the team’s CI pipeline.

Interface 5 – LLM Provider: AI consistency checks on documents and code; HTTPS and JSON with strict structured output validated against a schema; the provider sits behind an application interface (NFR-20).

Interface 6 – Email Service (SMTP over TLS): password reset links and notifications.

Interface 7 – Team list Excel file: project code, project name, student code, full name, email, leader flag, supervisor code and supervisor email.

Interface 8 – Lecturer list Excel file: lecturer code, full name, email and department.

Interface 9 – File storage: uploaded documents and generated reports, behind an interface (local disk in development, object storage in deployment); files are never served from the web root.

Integrations with GitLab or other repository hosts, the university Learning Management System and SAML are out of scope.


#### 4.2 Quality Attributes

The 28 non-functional requirements are grouped according to ISO/IEC 25010:2023. Each one has a measurable threshold and a verification method. "p95" means that 95% of requests are faster than the threshold; it is used instead of the average because the slow tail is what disrupts a 45-minute council session.


###### 4.2.1 Performance Efficiency

| ID | Requirement | Verification Method | Priority |
|---|---|---|---|
| NFR-01 | p95 ≤ 1 s for read APIs and ≤ 2 s for write APIs with 100 concurrent users. | k6 load test on staging | Must |
| NFR-02 | Phase-1 scheduling for 60 teams and 40 lecturers completes within 120 s. | Benchmark | Must |
| NFR-03 | Claim results of one team are recomputed within 2 s after an observation changes; a minute line appears on the other members’ screens within 2 s. | Integration test; concurrency test with two clients | Must |


###### 4.2.2 Security

| ID | Requirement | Verification Method | Priority |
|---|---|---|---|
| NFR-04 | Served only over HTTPS with HSTS enabled. | Configuration review | Must |
| NFR-05 | Every endpoint checks both the account role and the assignment (team, milestone, council role), with tests for allowed and denied cases of each role. Returning data outside the requester’s scope is a defect. Industry endpoints (FR-ANL-03, FR-AI-01, FR-AI-04, FR-TRI-03, FR-TRI-13) additionally check that the judgments of that team’s session are locked. | Integration tests covering wrong role, right role with wrong assignment, and both right but not yet locked | Must |
| NFR-06 | Passwords of at least 10 characters with letters and digits, hashed with PasswordHasher; temporary 15-minute lockout after 5 failed attempts; tokens stored as hashes. | Unit tests | Must |
| NFR-07 | Uploads limited to pdf, docx, pptx, xlsx, md and zip, at most 50 MB; type determined by file signature; never served from the web root. | Unit tests | Must |
| NFR-08 | Secrets only in environment variables or a secret store; never in the database, the repository or logs. | Secret scanning in CI | Must |


###### 4.2.3 Reliability and Availability

| ID | Requirement | Verification Method | Priority |
|---|---|---|---|
| NFR-09 | The sealing job and the follow-up job are idempotent and catch up after a restart. | Integration tests | Must |
| NFR-10 | Every outbound call has a timeout and retries; a failure of GitHub, SonarQube or the LLM never blocks sealing or decisions, and the affected claims are shown as "Insufficient evidence". | Unit tests with fakes | Must |
| NFR-11 | Availability ≥ 99% during milestone weeks between 07:00 and 21:00. | Uptime monitoring | Must |
| NFR-28 | Daily database backup, a rehearsed restore, an administration guide and a health endpoint. | Restore drill before the pilot | Must |


###### 4.2.4 Integrity, Auditability and Traceability

| ID | Requirement | Verification Method | Priority |
|---|---|---|---|
| NFR-12 | SHA-256 for every file, checked again on download. | Unit tests | Must |
| NFR-13 | Every change to a business table is recorded in the audit log; no hard delete. | Integration tests | Must |
| NFR-14 | From a published decision to the claim, the value of each source, the person who recorded it, the AI rationale and evidence, the metric and the commit in at most 3 clicks. | Walk-through on the user interface | Must |
| NFR-15 | Every AI-generated value shows its rationale, confidence, at least one evidence location and an "AI-generated" label. | UI tests | Must |


###### 4.2.5 Usability, Maintainability and Portability

| ID | Requirement | Verification Method | Priority |
|---|---|---|---|
| NFR-16 | Responsive from 360 px; a whole council session is recorded without leaving the session screen. | Usability test with 5 lecturers | Must |
| NFR-17 | Architecture tests for layer boundaries; line coverage ≥ 70% in the Domain and Application layers; every application-enforced rule has a test. | CI quality gate | Must |
| NFR-18 | OpenAPI documentation; a breaking change increments the API version. | CI | Must |
| NFR-19 | The development environment runs with docker compose up. | Manual check | Should |
| NFR-20 | GitHub integration through a GitHub App; the LLM sits behind an interface so that the provider can be replaced. | Code review | Must |
| NFR-21 | Thresholds, ceilings, milestones, council composition, the number of milestones in the chain and the scoring matrix components can be changed without redeployment. | Acceptance test: build the five-milestone Fall 2026 chain and a chain with a different number of milestones through configuration only | Must |


###### 4.2.6 Artificial Intelligence Quality and Ethics

| ID | Requirement | Verification Method | Priority |
|---|---|---|---|
| NFR-22 | On the pilot sample, AI finding precision ≥ 0.70, where precision = Confirmed / (Confirmed + Dismissed) among findings reviewed by a person; AI values of Number claims fall within the tolerance of the final value for ≥ 75% of claims. | Pilot evaluation | Must |
| NFR-23 | p95 duration of one AI run ≤ 5 minutes for evidence sets up to 50 MB of documents. | Benchmark | Must |
| NFR-24 | Tests cover AI returning wrong data, empty output, slow responses, service unavailability and quota exhaustion; the platform stays usable. | Test report | Must |
| NFR-25 | Model name, prompt version and request/response logs are kept for the term; AI content is labelled; a person confirms or overrides it. | Code review, UI tests | Must |
| NFR-26 | Student emails and codes are removed before sending to the LLM; the data sent are stated in the data-processing notice; AI can be switched off per term. | Code review | Must |
| NFR-27 | Tokens and estimated cost are logged per run; a milestone budget blocks new runs when exceeded. | Unit tests | Must |

Three system-wide constraints checked first in every code review

| ID | Constraint | Sign of a violation |
|---|---|---|
| NFR-05 | Every endpoint checks role and assignment | A controller that checks only the Lecturer role without the assignment guard |
| NFR-13 | Every change goes to the audit log | A write path that bypasses the interceptor (raw SQL, bulk update) |
| NFR-21 | No hard-coded threshold, ceiling, slot time, weight or council composition | Constants such as 0.75, 20, "07:00" or 0.32 in the code |

