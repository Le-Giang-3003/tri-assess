![image1.png](media/Report2_Project_Management_Plan_v1.3/image1.png)

**Capstone Project Report**

**Report 2 - Project Management Plan**

> \- Ho Chi Minh, October 2026 -

# I. Record of Changes

| Date | A* M, D | In charge | Change Description |
| --- | --- | --- | --- |
| 01/10/2026 | A | Lê Giang | Initial version. Scope and estimation derived from the project requirement baseline v2.1 (92 FR / 12 modules / 31 user-goal use cases / 62 tables); objectives, risk register, process model, quality plan, training plan, deliverable schedule, responsibility assignment matrix, communication plan and configuration management. |
| 29/10/2026 | M, A | Trương Gia Kiệt | v1.2. Updated after Review 1. Section 1.1: requirement baseline moved to Functional Requirements v2.4 (92 FR, 79 Must) plus six requirements added after Review 1; WBS re-estimated from 249 to 277 man-days (functions added for term-to-term chain cloning, criteria history, standards reference register and metric catalog, scoring matrix, permission report, concurrent minutes, Council 1.2 scoring and transfer to Council 2); Council 1.2 and Council 2 moved into scope. Section 1.2: objectives and acceptance targets cover the five-milestone chain; allocated effort 432 man-days, capacity gap 117 man-days (37%). Section 1.3: R01, R02, R04, R05, R08, R09, R12 and R13 revised; R15 and R16 added; de-scoping ladder limited to Should requirements. Section 2: gates, phase content and quality layers aligned with the new iteration content; SignalR training added. Section 3: Council 1.2, Council 2, Fall 2026 configuration package and research outputs added. Section 4: module ownership rebalanced. Section 6.3: SonarQube, SignalR, Playwright, k6 and Docker named. "Committee" renamed to "Council" throughout. |
| 01/11/2026 | M | Trương Gia Kiệt | v1.3. Use case, functional requirement, table and rule counts aligned with Report 3 and Report 4 (29 use cases, 98 FR, 70 tables, 45 application-enforced rules); risks R03 and R07 updated to their status after Review 1. |

\*A - Added M - Modified D - Deleted

# II. Project Management Plan

## 1. Overview

### 1.1 Scope & Estimation

The work breakdown below is derived from the project's own requirement baseline: 92 functional requirements over 12 modules (Functional Requirements v2.4), 79 of them with Must priority, plus six requirements added after Review 1 - term-to-term chain cloning, criteria history, concurrent minutes, permission report, Council 1.2 scoring and transfer to Council 2 - and 29 user-goal use cases in six functional groups (31 use case codes, two of them retired). The 79 Must requirements and the six added ones form the committed scope; the remaining Should requirements are extensions. A level-1 WBS item is one SRS module; a level-2 function groups the requirements that are designed, built and tested together, so one function equals one issue on the project board.

Complexity is assigned from three factors, not from screen count: the number of requirements the function covers, the number of business rules and invariants it must enforce, and whether it depends on an external service or on a concurrency / ordering constraint. Simple - operations over a single aggregate with no cross-entity rule. Medium - several requirements validated against stored state. Complex - a domain algorithm, a background job, an external integration, or an invariant that has to be enforced server-side (BR-28 no leniency, BR-31 blind-then-reveal, BR-40 internal lock).

Est. Effort is the effort to build and unit-test the function: detailed design, implementation, unit tests and review rework. Requirement analysis, architecture design, integration and system testing, project management and deployment are estimated separately in section 1.2, so the WBS total is not the total project effort.

| # | WBS Item | Complexity | Est. Effort (man-days) |
| --- | --- | --- | --- |
| 1 | AUTH - Authentication and account |  | 9 |
| 1.1 | Google OAuth (OIDC) sign-in, provisioned-account check, sign-out | Medium | 3 |
| 1.2 | Access token issuance and refresh-token rotation with chain revocation | Medium | 3 |
| 1.3 | Fallback password (set, change, sign-in with temporary lockout after five failed logins, reset by email) and data-processing notice gate | Medium | 3 |
| 2 | USR - Users and system administration |  | 13 |
| 2.1 | Import accounts, manage account roles and deactivation (no hard delete) | Medium | 3 |
| 2.2 | Audit interceptor over every business table and audit log search | Complex | 5 |
| 2.3 | System settings, artifact types (document tags) and student GitHub username | Simple | 2 |
| 2.4 | Permission report: account role and assignments of every account, with export | Medium | 3 |
| 3 | ACD - Academic setup and milestone chain |  | 24 |
| 3.1 | Manage terms, baseline deadline and process-score (OGA) components with syllabus weights | Medium | 3 |
| 3.2 | Import lecturer list (idempotent, per-row error report) | Medium | 3 |
| 3.3 | Import term team list: teams, members, leader, supervisors | Complex | 5 |
| 3.4 | Configure the term's milestone chain: type, order, required documents, framework version, council roles, deadlines, reviewer policy, slot rules | Complex | 5 |
| 3.5 | Milestone lifecycle transitions with per-transition entry criteria | Complex | 5 |
| 3.6 | Clone the milestone chain of a new term from the previous term and edit it | Medium | 3 |
| 4 | REG - Scope and traceability |  | 21 |
| 4.1 | Upload registration form v1.0 and browse the version history | Simple | 2 |
| 4.2 | Create a version, edit features, Record of Changes linked to action items | Complex | 5 |
| 4.3 | Submit, approve or return a version, and mark one version as the baseline | Medium | 3 |
| 4.4 | Use case register: code, feature, transaction count, team status, supervisor confirmation | Medium | 3 |
| 4.5 | Demo workflow registration, coverage warnings and freeze after Review 2 | Medium | 3 |
| 4.6 | Traceability matrix (feature → use case → workflow → demo result) and export | Complex | 5 |
| 5 | FWK - Assessment framework |  | 27 |
| 5.1 | Claim definitions and framework versioning (groups, value types, scope, ceilings) | Complex | 5 |
| 5.2 | Claim sources (pillars allowed to verify a claim), CheckKey mapping, thresholds and anchor documents | Complex | 5 |
| 5.3 | Publish validation, read-only published versions and deep clone into a new framework version | Medium | 3 |
| 5.4 | Criteria history: version list, differences between versions, version recorded on each decision | Medium | 3 |
| 5.5 | Standards reference register and metric catalog (formula, unit, better direction, claim fed) | Medium | 3 |
| 5.6 | Score components and scoring matrix for defense milestones | Medium | 3 |
| 5.7 | Seed the Fall 2026 configuration: five-milestone chain, Review 1 and Review 2 frameworks, Council 1.1 with its 25 claims, Council 1.2 and Council 2 | Complex | 5 |
| 6 | SCH - Scheduling |  | 30 |
| 6.1 | Daily slot templates, slot generation for review days and room catalogue | Medium | 3 |
| 6.2 | Lecturer availability and team availability (exact count, saved in one transaction) | Medium | 3 |
| 6.3 | Shared hard-constraint validator H1-H9 used by every scheduling path | Complex | 5 |
| 6.4 | Phase-1 solver: form councils, place teams, explain an infeasible run | Complex | 5 |
| 6.5 | Compare runs, apply one run, create sessions and compute LockAt | Complex | 5 |
| 6.6 | Manual council forming and adjustment of an applied schedule | Medium | 3 |
| 6.7 | Cancel or reschedule a single session; replace a council member with a reason | Medium | 3 |
| 6.8 | Phase-2 room assignment, schedule publication before the submission window and personal schedule view | Medium | 3 |
| 7 | EVD - Evidence |  | 18 |
| 7.1 | Register the team GitHub repository and verify access through the GitHub App | Medium | 3 |
| 7.2 | Tagged upload with auto-versioning, SHA-256, file-signature and size checks (at most 50 MB), row lock | Complex | 5 |
| 7.3 | List and download with generated file names and sealed-only visibility for councils | Medium | 3 |
| 7.4 | Finalize and unfinalize a submission before LockAt | Simple | 2 |
| 7.5 | Sealing job: auto-finalize drafts, seal an incomplete set and fail the submission claim when nothing was submitted, capture HEAD SHA, trigger snapshot and dossier | Complex | 5 |
| 8 | OBS - Observations of the three pillars |  | 39 |
| 8.1 | Internal judgments, confirmation of team declarations and meeting attendance | Complex | 5 |
| 8.2 | Contribution declaration with owned code paths and a 100% share check | Medium | 3 |
| 8.3 | Process score (OGA) entry for Reports 1-7 with component floor warnings | Medium | 3 |
| 8.4 | Session screen: record External judgments, keep the initial value after the lock | Complex | 5 |
| 8.5 | Demo results per workflow and per use case, plus the three-use-case transaction check | Complex | 5 |
| 8.6 | Defect logging with severity, reproduction steps and screenshots; attendance | Medium | 3 |
| 8.7 | Evidence dossier generation after sealing | Complex | 5 |
| 8.8 | Open, lock and close a session; reveal Industry evidence; individual eligibility | Complex | 5 |
| 8.9 | Concurrent minutes: several council members write on one screen in real time, each line tagged with its author | Complex | 5 |
| 9 | AI - AI assessment service |  | 23 |
| 9.1 | Deterministic structure extraction from the sealed code (routes, entities, use cases) | Complex | 5 |
| 9.2 | Versioned prompts, identifier stripping and an LLM provider behind an interface | Complex | 5 |
| 9.3 | Run orchestration: asynchronous, reuse, status, token and cost accounting, quota | Complex | 5 |
| 9.4 | Claim results with rationale, confidence, evidence locations and AI-generated label; JSON schema validation | Complex | 5 |
| 9.5 | Findings, confirm or dismiss after the lock, and the per-term AI switch | Medium | 3 |
| 10 | ANL - Analytics engine (deterministic, no AI) |  | 16 |
| 10.1 | Incremental, rate-limit-aware synchronization of commits and pull requests | Complex | 5 |
| 10.2 | Snapshot at the sealed commit: SonarQube code quality and test coverage | Medium | 3 |
| 10.3 | Metric computation from the metric catalog: per-student and per-team contribution, code ownership and regular work | Complex | 5 |
| 10.4 | Reference dashboards with reveal gating, and early warnings before each milestone | Medium | 3 |
| 11 | TRI - Triangulation and decision |  | 45 |
| 11.1 | Derived observation engine over structured data and tool output | Complex | 5 |
| 11.2 | TRI-2 agreement algorithm in the domain layer with a stored algorithm version | Complex | 5 |
| 11.3 | Claim-by-source triangulation matrix with evidence drill-down in at most three clicks | Complex | 5 |
| 11.4 | Conflict resolution with the partial-verification rule | Medium | 3 |
| 11.5 | Suggested outcome and ceilings for the team and for each student at the eligibility milestone | Complex | 5 |
| 11.6 | Decision drafting with server-side enforcement of the no-leniency rule (same or worse outcome only) | Complex | 5 |
| 11.7 | Action items, team responses and reviewer verification | Medium | 3 |
| 11.8 | Approval by every member, publication, minutes and revision-sheet generation | Medium | 3 |
| 11.9 | Revision follow-up job with automatic Redo for the team and every student | Medium | 3 |
| 11.10 | Defense scoring: each council member scores each student on the configured matrix, aggregation by the configured formula, score sheet | Complex | 5 |
| 11.11 | Carry results into the next milestone and transfer failed teams to Council 2 with their evidence chain | Medium | 3 |
| 12 | RPT - Reporting |  | 12 |
| 12.1 | Program manager milestone progress dashboard | Medium | 3 |
| 12.2 | Student view of the schedule, published decisions, claim results and own results, limited to own assignments | Medium | 3 |
| 12.3 | In-app notifications for the key lifecycle events | Medium | 3 |
| 12.4 | Milestone summary export and anonymized research dataset export | Medium | 3 |
| Total Estimated Effort (man-days) | Total Estimated Effort (man-days) | Total Estimated Effort (man-days) | 277 |

**Scope anchors and open points**

Size against the syllabus. The product is specified as 29 user-goal use cases, above the syllabus minimum of 20 medium use cases of 3-7 transactions each. The transaction count per use case is maintained in the use case register and is the figure the team reports at Council 1.1 for claim B2; the known risk is not too few use cases but a small number of over-large ones, which is tracked as risk R07.

Registration form version 1.1 and the six requirements added after Review 1 are pending supervisor approval, and four team-proposed requirements in the baseline (FR-ACD-08, FR-SCH-12, FR-SCH-13, FR-OBS-10) and the five use case grouping rules still need the supervisor's written decision. All of them are included in this estimate; if any is rejected the WBS is re-baselined and recorded in section I (risk R04).

Out of scope: capstone processes of other courses, repository hosts other than GitHub, integration with the university Learning Management System, plagiarism detection as a service, and AI or analytics making decisions or generating scores. Milestones, claims, thresholds, ceilings, council roles, slots, score weights and OGA weights are configuration data, not code, so a change in the regulation for the next term is a data change (NFR-21). This is accepted by building the five-milestone Fall 2026 chain and a chain with a different number of milestones through configuration only.

### 1.2 Project Objectives

TriAssess has to achieve two things by the end of the term. First, it must run the milestone chain of a real term end to end. The Fall 2026 chain has five milestones - Review 1 (week 4-5), Review 2 (week 8-9), Council 1.1 (week 14), Council 1.2 (week 15) and Council 2 for teams that do not pass - so that a council can hold a 45-minute session without leaving one screen, write the minutes together, and publish a decision that is traceable from the outcome back to the evidence in at most three clicks. Second, the program must be able to run the next term without a code change or a redeployment: the new term is cloned from the previous one and edited, which means every rule that can change between terms is stored as versioned data.

Each target below is stated as a number with a verification method, as the supervisor's guide requires for non-functional requirements. The three groups are quality, milestone timeliness and effort allocation.

**Quality**

| # | Testing Stage | Test Coverage | No. of Defects | % of Defect | Notes |
| --- | --- | --- | --- | --- | --- |
| 1 | Reviewing | 100% of documents cross-reviewed; 100% of pull requests reviewed before merge | 90 | 30% | Defect prevention; per-layer review checklist (section 2.2) |
| 2 | Unit Test | Line coverage ≥ 70% on Domain and Application; a test for each of the 45 application-enforced rules and for the agreement, outcome-ceiling and defense score aggregation functions | 120 | 40% | CI gate: the build fails below the threshold (NFR-17) |
| 3 | Integration Test | 100% of authorization paths (role × assignment × reveal state) with allowed and denied cases, the sealing job including incomplete sets, blind-then-reveal, outcome ceiling, concurrent minutes, follow-up auto-Redo | 45 | 15% | NFR-05, NFR-09; BR-28, BR-30, BR-31 |
| 4 | System Test | 100% of the 29 use cases, 98 FR and 28 NFR; end-to-end tests with Playwright; load run with k6 at 100 concurrent users; the five AI failure modes | 36 | 12% | NFR-01, NFR-02, NFR-03, NFR-23, NFR-24 |
| 5 | Acceptance Test | 100% of the frozen demo workflows, the 25 Council 1.1 claims and the Council 1.2 scoring matrix; the five-milestone chain and a chain with a different number of milestones built through configuration only | 9 | 3% | Supervisor acceptance, then Councils 1.1 and 1.2 |
|  | Total |  | 300 | 100% |  |

Release exit criteria. Zero show-stopper defects and at most three open coding-logic defects in the submitted package - the same thresholds the SEP490 syllabus uses as a failure condition, so the team measures itself with the instrument it will be measured with. At least 90% of all defects removed before system test (rows 1-3 above). No open Blocker or Critical issue on the default branch in the code quality gate. The defect severity scale used internally is the council's own scale: Minor, LogicError, ShowStopper.

Milestone Timeliness (%): 100% for the four university gates of this term - Review 1, Review 2, Council 1.1 and Council 1.2. These dates are set by the department and cannot slip, so they are treated as fixed constraints and iteration content is planned backwards from them. At least 90% for the internal deliverables in section 3, meaning at most one iteration release delivered late by no more than three days.

**Allocated Effort (man-days):**

| **Project Activity**                                                                                                             | **Effort (man-days)** | **% of Total** |
|----------------------------------------------------------------------------------------------------------------------------------|-----------------------|----------------|
| Requirement analysis and research - literature review, triangulation framework, SRS, business rules, non-functional requirements | 45                    | 10%            |
| Architecture and detailed design - SDD, database design, ERDs, state machines, API contracts                                     | 40                    | 9%             |
| Implementation - coding and unit test (total of the WBS in section 1.1)                                                          | 277                   | 64%            |
| Integration and system testing - test document, performance, AI robustness                                                       | 35                    | 8%             |
| Project management and reporting - Reports 1-7, meetings, board tracking                                                         | 25                    | 6%             |
| Deployment and pilot preparation - CI/CD, backup and restore drill, administration guide                                         | 10                    | 2%             |
| **Total**                                                                                                                        | **432**               | **100%**       |

Capacity check - the number this plan turns on. The syllabus allocates about 503 hours per student for this subject (38.75 contact hours plus 464.78 self-study hours), which is roughly 63 man-days each and about 315 man-days for a five-member team over 15 weeks. The allocation above needs 432 man-days, that is about 5.8 man-days per member per week (roughly 46 hours) instead of the 4.2 the syllabus assumes.

The team is not hiding this gap of 117 man-days (37%). It grew from 89 man-days in the previous version of this plan because the requirements added after Review 1 add 28 man-days of implementation. It is recorded as risk R01 and its response is the de-scoping ladder at the end of section 1.3, with a measured trigger rather than a guessed one: at the end of iteration 1 (week 8) the team computes the actual velocity in man-days per member per week from the board, and if it is below 5.4 the ladder is applied from step 1 with the supervisor's agreement and this document is re-baselined.

The ladder recovers about 11 man-days, so it does not close the gap on its own and this plan does not claim that it does. The ladder only defers Should requirements; every Must requirement is kept. The remainder is absorbed by working above the syllabus baseline during weeks 5 to 14. If the week-8 measurement shows that this is not happening, the only honest option left is to ask the supervisor to narrow the committed Must scope formally and to re-baseline this plan. Either way the decision is taken at week 8, not discovered at week 13.

### 1.3 Project Risks

Impact is the effect on the committed scope, the schedule or the assessment outcome if the risk happens; possibility is the team's judgement of how likely it is given the current state of the project. Risks are reviewed in the weekly team meeting and any change of status is reported at the next supervisor meeting.

| # | Risk Description | Impact | Possibility | Response Plans |
| --- | --- | --- | --- | --- |
| R01 | Planned effort (432 man-days) exceeds the syllabus capacity baseline (315 man-days) by 37%, so the committed scope does not fit the term. | High | High | Measure actual velocity at the end of iteration 1 (week 8). Below 5.4 man-days per member per week, apply the de-scoping ladder below from step 1, agree it with the supervisor and re-baseline this plan. Build the Must requirements before the Should requirements so that what is dropped is always an extension, never assessment logic. |
| R02 | 98 requirements across 12 modules invite breadth over depth: many half-finished features instead of a working core, which fails the 75% completed-scope condition. | High | High | Vertical slices only: a function is Done when its requirement acceptance criteria pass, not when the screen renders. Phases 1 to 3 (the Must requirements of iterations 1 to 3) must be demonstrable before week 14; Should extensions are pulled in only after an iteration closes green. |
| R03 | The ceiling for claims A1 and A2 conflicts between two university documents (the syllabus says RetakeDefense2, the Council 1.1 guide says Redo). The question is still open after Review 1 and blocks publishing the Council 1.1 assessment framework. | High | High | Ask the supervisor for a written decision at the next supervisor meeting; the Council 1.1 framework must be published before the iteration 3 demo (week 13). Until then the stricter value (Redo) is seeded and the ceiling is kept as configuration (NFR-21), so the final answer is a data change rather than a code change. |
| R04 | Registration form version 1.1 with the six requirements added after Review 1, four team-proposed requirements and the use case grouping rules are pending supervisor approval; a rejection changes the WBS and the use case diagram. | Medium | High | Ask for a written decision at the next supervisor meeting, presenting the gap each item fixes. Keep each item in its own WBS function so a rejection removes code rather than rewriting it. |
| R05 | Members have no prior experience with some of the required technologies (GitHub App, LLM integration, constraint-based scheduling, container-based integration tests, real-time collaboration with SignalR), so first estimates for those functions are unreliable. | High | High | Training plan in section 2.3, scheduled before the iteration that needs each skill. Each of these five areas gets a one-day spike before its estimate is committed, and the estimate is revised on the board after the spike. |
| R06 | Work concentrates on the team leader, who owns the architecture, the two core domain modules and most documents; illness or overload stops the critical path. | High | Medium | Every line of the responsibility matrix has a named backup owner in the R column who is also the mandatory pull request reviewer, so no module has a single point of knowledge. The analytics early-warning rule for commit concentration is run against the team's own repository every week. |
| R07 | A few use cases are too large (notably the administrator configuration, schedule generation, team declarations and council observation use cases), and the council will ask for the transaction count of each one. | Medium | Medium | After Review 1 the use case model was regrouped into 29 user-goal use cases drawn in six group diagrams. The transaction count of each use case is counted in the register rather than estimated; if the supervisor asks for a finer granularity, the widest use case is split first and the change is recorded in Report 3. |
| R08 | An external tool fails during a council session or an assessment run: the LLM provider fails, throttles, changes its model or costs more than budgeted, or GitHub or SonarQube is unavailable. | Medium | Medium | The LLM provider sits behind one interface (NFR-20), every call has a timeout and retry, a failed run marks the affected claims "Insufficient evidence" instead of blocking the session (BR-34), token and cost are recorded per run with a per-milestone quota (NFR-27), and the five failure modes are covered by tests (NFR-24). GitHub and SonarQube failures follow the same rule. |
| R09 | AI finding precision falls below the target of 0.70 on the pilot sample, which weakens the research contribution of the project. | Medium | Medium | Extract code structure deterministically first and let the model only match documents against that list, which is the main accuracy lever. Measure precision against human confirmation as ground truth on the pilot sample and report the measured value honestly as a research result, with the sample size and a 95% confidence interval, rather than tuning the threshold to fit. |
| R10 | A concurrency defect on the submission row (upload or unfinalize racing the sealing job) loses evidence or lets a sealed submission change, breaking the whole chain of evidence. | High | Medium | All three paths take an update lock on the same row; score sheets and editable observations use a row version. An integration test runs the race on a real database in a container, including a simulated restart in the middle of the sealing job (NFR-09). |
| R11 | An endpoint returns Industry evidence to a council member before the session judgments are locked, which invalidates the anchoring measurement the research depends on. | High | Medium | Enforce it server-side on all four paths (observations, AI claim results, AI findings, analytics dashboard) and test by calling the endpoints directly, not through the UI. Hiding the data only in the frontend is treated as a defect, not a fix. |
| R12 | The phase-1 scheduling solver is infeasible for real data or misses the 120-second target for 60 teams and 40 lecturers. | Medium | Medium | Manual council forming is built first in iteration 2 and is the permanent fallback: the program manager can always form councils and adjust slots by hand. The solver must explain which constraint blocked it, which is what the program manager actually needs when a run fails, and a missed time target is reported as a measured result rather than hidden. |
| R13 | No real pilot data exists before Council 1.1 and too few participants may consent, so the research questions cannot be validated on a realistic sample. | Medium | Medium | Run the RQ2 measurement first as a trial on a simulated session in iteration 2, then as a pilot on a binding milestone with consenting participants. If too few consent, run it on a simulated session built from anonymized records. State the sample size and the single institution as limitations in the final report instead of generalizing from them. |
| R14 | A member is unavailable at a university gate (illness, other subject, personal reasons), or attendance at supervisor meetings falls below the 80% the syllabus requires, which affects individual eligibility. | High | Low | Attendance is tracked from week 1 and reviewed in the weekly meeting. A member who must miss a meeting reports it in advance and catches up from the minutes in the repository. The backup owner in section 4 presents the affected module if its owner is absent. |
| R15 | Minutes edited by several council members at the same time lose or overwrite a line, or reach the other members later than two seconds, so the minutes of a binding session are unreliable. | Medium | Medium | Each line is a separate record tagged with its author and a row version, so edits are merged per line, never per document. An integration test runs concurrent edits from several members on one session, and the two-second synchronization target is measured in the load run. |
| R16 | The program has not yet confirmed who holds the Program Manager account, so nobody owns the milestone chain and the frameworks for the pilot. | High | Low | Ask the supervisor to obtain the program's confirmation before the end of week 12 and track it as an action item. Until then the team prepares and tests the Fall 2026 configuration on staging and hands it over once the account holder is confirmed. |

**De-scoping ladder - the response plan for risk R01**

Steps are applied in this order, only with the supervisor's agreement, and each application is recorded in section I of this document. The order is chosen so that the project's contribution survives: only Should requirements (extensions) are removed, never a Must requirement or an assessment invariant.

Step 1 - automatic room assignment (the phase-2 room assignment). Saves about 2 man-days. Rooms are then assigned manually by the program manager on the applied schedule; council formation and slot assignment stay automatic.

Step 2 - in-application notifications and early warnings. Saves about 4 man-days. Workflow events remain visible in the progress views, and the analytics dashboards remain available without the warning rules.

Step 3 - the milestone summary export and the research-dataset export screen. Saves about 3 man-days. The anonymized pilot dataset is then produced by the analysis scripts directly from the database, with the same anonymization rules.

Step 4 - the fallback password login. Saves about 2 man-days. Google sign-in then becomes the only authentication path, which matches the university account situation anyway; the data-processing notice gate is kept.

Never de-scoped, because these are the contribution of the project and the invariants the council will test: the per-term milestone chain with criteria history, the agreement algorithm, blind-then-reveal, the no-leniency rule, the sealing job, per-student outcomes, defense scoring by the configured formula, concurrent minutes, role-and-assignment checks with the permission report, the audit trail and three-click traceability, and the anonymized pilot data needed for RQ2.

## 2. Management Approach

The project is run as a 15-week term with four fixed university gates - Review 1, Review 2, Council 1.1 and Council 1.2 - and three timeboxed internal iterations; Council 2 is held only for teams that do not pass. Work is tracked on the GitHub Projects board of the monorepo, where one issue is one WBS function from section 1.1, so the plan, the board, the branch name and the commit message all carry the same requirement identifier. That is also what makes the traceability matrix the team shows at Council 1.1 verifiable rather than asserted.

There are two control points. The weekly team meeting adjusts the current iteration: what is blocked, what moves, who pairs with whom. The weekly meeting with the supervisor confirms scope and quality decisions and is itself an assessment input, since attendance feeds an individual eligibility claim.

### 2.1 Project Process

The team applies an iterative and incremental process: a short sequential front end (research, requirements, architecture), then three three-week iterations, then a system test and acceptance phase, then pilot preparation. It is deliberately not pure Scrum. The university milestones are external gates with their own entry criteria and fixed dates, so iteration content is planned backwards from the gates rather than purely by team priority.

**Process flow**

**Stage 1 - sequential front end (week 1-5)**

P0 inception and research → P1 requirements (SRS with acceptance criteria, 29 use cases) → P1 architecture and database design → baseline scope frozen at the end of week 6. This part is sequential on purpose: nothing is built before there is a requirement baseline to build against.

**Stage 2 - three timeboxed iterations (3 weeks each, week 5-13)**

Iteration planning → detailed design → implement on a feature branch → unit and integration test → internal demo and retrospective → back to iteration planning for the next iteration. An increment accepted at the demo opens the next iteration; anything not Done returns to planning rather than being carried silently into the next three weeks.

**Stage 3 - system test, acceptance and pilot preparation (week 13-15)**

P5 system test and defect fixing → P5 acceptance at Council 1.1 → P6 RQ2 pilot, deployment and pilot seed data → Report 7 and the defense at Council 1.2.

**Fixed university gates, cutting across all three stages**

Review 1 - scope (week 4-5) → Review 2 - design (week 8-9) → Council 1.1 - eligibility (week 14) → Council 1.2 - defense (week 15); Council 2 - second defense, only for teams that do not pass. These dates are set by the department, so the iteration boundaries are placed around them: every gate is entered with a demonstrable increment on staging, never with a partially merged branch.

**Phases, content and gate criteria**

| **Phase**                            | **Week** | **Main content**                                                                                                                                                                                                                                                             | **Exit criteria / gate**                                                                                                                                          |
|--------------------------------------|----------|------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|-------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| **P0 Inception and research**        | 1-3      | Topic registration, elicitation of the program's current assessment procedure (council guidelines, minutes, interviews with the supervisor and the coordinator), RQ1 protocol, Fall 2026 milestone model, Report 1, requirement baseline, the 25 Council 1.1 claims modelled | Report 1 submitted; RQ1 protocol and Fall 2026 milestone model ready                                                                                              |
| **P1 Requirements and architecture** | 3-5      | SRS with acceptance criteria (98 FR, 42 BR, 28 NFR), use case model (29 use cases in six groups), database design (70 tables), ERDs, Clean Architecture skeleton, CI pipeline                                                                                                | Review 1 gate (week 4-5): scope accepted, action items received; registration form updated from the action items and the baseline frozen before the end of week 6 |
| **P2 Iteration 1**                   | 5-8      | Implementation phase 1: authentication, authorization by role and assignment, milestone chain configuration with term-to-term cloning, versioned assessment frameworks with criteria history, scope and traceability, submission and sealing                                 | Review 2 gate (week 8-9): design accepted, demo workflow list frozen; iteration 1 demo passes on staging                                                          |
| **P3 Iteration 2**                   | 9-11     | Implementation phase 2: observations of the Internal and External pillars, concurrent minutes, triangulation, decisions and action items, council scheduling (manual forming and the solver); RQ2 trial on a simulated session                                               | Iteration 2 demo: a complete Review 1 session can be run inside the system                                                                                        |
| **P4 Iteration 3**                   | 11-13    | Implementation phase 3: Analytics Engine, standards reference register, AI assessment service, evidence dossier, blind-then-reveal, exports, permission report, Council 1.2 scoring and transfer to Council 2; RQ1 report; Should extensions only if capacity allows         | Iteration 3 demo: a complete Council 1.1 session - judgments locked, matrix computed, decision published - and a Council 1.2 score sheet                          |
| **P5 System test and defense**       | 13-14    | Test document and execution: system, end-to-end, load and AI robustness tests; user and administrator guides, deployment, backup and restore drill                                                                                                                           | Council 1.1 gate (week 14); zero show-stopper and at most three logic defects                                                                                     |
| **P6 Pilot and defense**             | 14-15    | RQ2 pilot on a binding milestone with consenting participants, data-processing notice, seed data for the next term, paper draft, final report and presentation                                                                                                               | Council 1.2 gate (week 15); Report 7, software package, presentation and pilot data submitted                                                                     |

Every iteration is three weeks and runs the same cycle: iteration planning (half a day - the WBS functions for the iteration are pulled onto the board and each one is given a primary owner and a backup owner), detailed design, implementation on feature branches, pull request with a mandatory review, unit and integration tests in CI, integration on the develop branch, internal demo on staging, retrospective.

Definition of Done for one WBS function: the acceptance criteria of every requirement it covers are met; every application-enforced rule it touches has a passing test; coverage on Domain and Application has not fallen below 70%; the OpenAPI document is regenerated; and the affected requirement and design documents are updated in the same pull request. A function that is coded but whose documents are stale is not Done.

### 2.2 Quality Management

Quality is managed as five layers, each with its own owner, its own gate and its own measurable target from section 1.2. The principle behind all five is the same: make the rule fail the build rather than rely on someone remembering it.

- **Defect Prevention**

• Every requirement has written acceptance criteria in the baseline, and a function is not started before its requirements, the business rules it touches and the relevant application-enforced rules have been read. Most defects in a system like this are misread rules, not bad code.

• Coding standards are enforced mechanically rather than by reminder: analyzers and an .editorconfig in the backend, ESLint with TypeScript in strict mode in the frontend, and the build fails on warnings.

• Architecture tests assert the layer boundaries (Domain, then Application, then Infrastructure and Api) and that the reusable tool libraries do not reference the project domain, so a design violation fails the build instead of waiting for a reviewer to notice.

• The three invariants that are easiest to break silently - no leniency, blind-then-reveal and the internal lock - are enforced server-side and each has its own test. Hiding data in the frontend is recorded as a defect, not accepted as a fix.

• No hard-coded threshold, ceiling, slot time, OGA weight, score weight, milestone or council composition. A literal of that kind in the code is a review rejection, because it breaks the configurability requirement the pilot depends on. Thresholds come from the program's configuration and the standards reference register, never from a tool's default value.

- **Reviewing**

• Every pull request needs one approval from a reviewer who is not the author; the module's backup owner in section 4 is the default reviewer. No self-merge, enforced by branch protection rather than by agreement.

• Review checklist per layer: dependency registration present; validator present for input shape; cancellation token passed through; reads without tracking; a DTO returned instead of an entity; a project exception instead of an error string; the authorization guard called for both account role and assignment; and no write path that bypasses the audit interceptor.

• Documents are cross-reviewed: the SRS, the database design and the ERDs are reviewed by a member who did not write them, and the review outcome is recorded as a change row in that document's own Record of Changes.

- **Unit Testing**

• xUnit, with line coverage of at least 70% on the Domain and Application layers enforced as a CI gate.

• The 45 application-enforced rules of the database design are the minimum test list. The agreement algorithm, the outcome-ceiling rule and the defense score aggregation are tested as pure domain functions with table-driven cases that cover every agreement status and every ceiling combination, including a student outcome that would otherwise end up better than the team outcome.

- **Integration Testing**

• SQL Server in a container, against the real migrations - not an in-memory provider, because the concurrency behaviour (row locks and row versions) is exactly what is under test.

• Mandatory scenarios: authorization allow and deny per role, per assignment and per reveal state; the sealing job including a restart in the middle of a run; upload against unfinalize against the sealing job on the same submission row; blind-then-reveal verified by calling the endpoints directly; outcome ceiling enforcement; an empty submission sealed as incomplete with the submission claim failed; concurrent minutes edits from several members on one session, each line keeping its author; and the automatic Redo when a mandatory action item is not verified by its due date.

• External services are replaced by fakes that can return an error, an empty body, a timeout, a rate-limit response and invalid JSON, so that the failure paths are tested rather than assumed.

- **System Testing**

• Test cases are written from the use case specifications; each of the 29 use cases has at least one main flow and one exception flow. End-to-end tests with Playwright cover the main flow of every milestone type, and every functional requirement is traced to its test cases.

• Performance is measured on staging with k6: read requests at or under one second and write requests at or under two seconds at the 95th percentile with 100 concurrent users; phase-1 scheduling for 60 teams and 40 lecturers within 120 seconds; claim recomputation for one team within two seconds; minutes synchronized between council members within two seconds; an AI run within five minutes at the 95th percentile.

• A usability pass on the session screen with five lecturers: a whole Council 1.1 session completed without leaving the page, usable down to 360 pixels wide.

• Defects are reported as issues with the severity scale the council itself uses - Minor, LogicError, ShowStopper - and the release exit criteria in section 1.2 are checked against that list before submission.

### 2.3 Training Plan

Training is scheduled immediately before the iteration that needs the skill, not at the start of the term, so that it is applied while it is fresh. Each session has a named lead who prepares a worked example from the project itself rather than a generic tutorial.

| Training Area | Participants | When, Duration | Waiver Criteria |
| --- | --- | --- | --- |
| .NET 8 and ASP.NET Core Web API, Clean Architecture, command and query separation | Lê Giang, Lê Trần Bảo Duy | Week 1-2, 8 h (4 h workshop + 4 h exercise) | Mandatory |
| EF Core 8 and SQL Server: migrations, value conversions, change interceptors, update locks and row versions | Lê Giang | Week 2-3, 6 h | Waived for a member who has already implemented optimistic concurrency with a row version |
| React 18 and TypeScript in strict mode, shared API client, role and assignment aware routes | Trương Gia Kiệt, Trương Hoàng Phát, Đỗ Hoàng Quốc Phong | Week 2-3, 8 h | Mandatory for the frontend shell owner and the two heaviest UI modules |
| SignalR real-time collaboration for the concurrent minutes screen: hubs, groups per session, reconnection, per-line author tagging | Trương Gia Kiệt, Lê Giang | Week 8-9, 4 h + 1 day spike | Mandatory for the observations module owner; the spike happens before the estimate is committed |
| Git and pull request flow, GitHub Projects | All members | Week 1, 4 h | Waived for a member who has reviewed and merged pull requests in a shared repository |
| GitHub App integration (installation tokens, REST and GraphQL, rate limits) and the SonarQube web API | Lê Trần Bảo Duy, Lê Giang | Week 7-8, 6 h + 1 day spike | Mandatory for the analytics owner; the spike happens before the estimate is committed |
| LLM integration: prompt versioning, JSON schema validation, identifier stripping, token and cost accounting, failure modes | Lê Trần Bảo Duy, Lê Giang | Week 9-10, 8 h + 1 day spike | Mandatory for the AI module owner |
| Constraint-based scheduling and explaining an infeasible run | Lê Giang | Week 8-9, 8 h + 1 day spike | Mandatory; the spike happens before the solver estimate is committed |
| Testing: xUnit, containerized integration tests, end-to-end tests with Playwright, load testing with k6 | All members; led by Lê Trần Bảo Duy | Week 5-6, 6 h | Waived for a member who has written integration tests against a containerized database |
| CI/CD to the hosting providers | Lê Trần Bảo Duy | Week 4, 4 h | Mandatory for the deployment owner |

The participant lists above and in section 4 are the team leader's proposal based on the modules each member owns. They are confirmed in the week-2 team meeting; any change is recorded in section I. Training for the areas the team has least experience with (scheduling, real-time minutes, analytics, AI) is deliberately placed immediately before the iteration that needs it, and each of those four areas gets a one-day spike before its WBS estimate is committed (risk R05).

## 3. Project Deliverables

External deliverables are the submissions the university assesses; internal deliverables are the iteration releases the team uses to control its own progress. Dates are given as the end of a term week, with the calendar date computed from the assumption stated below, so that only one value has to be corrected if the term calendar differs.

*Assumption to confirm with the supervisor: week 1 of the term is the week beginning 08/09/2026. Every calendar date in the table is derived from it (end of week N = Sunday of that week). The gate dates are set by the department and replace the computed values as soon as the review schedule is published.*

| # | Deliverable | Due Date | Notes |
| --- | --- | --- | --- |
| 1 | Report 1 - Project Introduction | End of week 1 (14/09/2026) | External; 4% of the on-going assessment. Submitted; revised after Review 1. |
| 2 | Report 2 - Project Management Plan (this document) | End of week 2 (21/09/2026) | External; 8% of the on-going assessment. Updated at every gate and whenever the plan is re-baselined. |
| 3 | Report 3 - Software Requirements Specification | End of week 3 (28/09/2026) | External; 16%. 98 FR in 12 modules, 42 BR, 28 NFR, 29 use cases in six group diagrams, 8 use case specifications, acceptance criteria per requirement. |
| 4 | Review 1 - scope council (advisory) | Week 4-5 (29/09/2026 - 12/10/2026) | University gate. Two reviewers. Output: minutes and action items. |
| 5 | Report 4 - Software Design Document | End of week 5 (12/10/2026) | External; 18%. Architecture, database design, ERDs, state machines, API contracts. |
| 6 | Registration form version 1.1 - scope updated after Review 1 | Week 6 (14/10/2026) | External; scope updated from the Review 1 action items and submitted to the supervisor for approval. |
| 7 | Baseline registration version | End of week 6 (19/10/2026) | External; the scope is frozen after this date and later deviations are explained through action item responses, not through a new version. |
| 8 | Iteration 1 release (v0.1.0) - implementation phase 1 | End of week 8 (02/11/2026) | Internal; authentication, authorization, milestone chain configuration with term-to-term cloning, versioned frameworks with criteria history, scope and traceability, submission and sealing. Deployed to staging and demonstrated. |
| 9 | Report 5 - iteration 1 progress report | End of week 8 (02/11/2026) | External; one report per iteration. |
| 10 | Review 2 - design council (advisory) | Week 8-9 (27/10/2026 - 09/11/2026) | University gate. Two reviewers, at least one from Review 1. Output: minutes and action items; the demo workflow list is frozen. |
| 11 | Iteration 2 release (v0.2.0) - implementation phase 2 | End of week 11 (23/11/2026) | Internal; Internal and External observations, concurrent minutes, triangulation, decisions and action items, council scheduling. Acceptance criterion: a complete Review 1 session can be run inside the system. |
| 12 | RQ2 trial on a simulated session | End of week 11 (23/11/2026) | Internal; trial of the RQ2 measurement (verdict changes after reveal, council agreement, AI precision) before the pilot. |
| 13 | Report 5 - iteration 2 progress report | End of week 11 (23/11/2026) | External. |
| 14 | Software Test Document - test plan and test cases | End of week 12 (30/11/2026) | External; 18% (testing). Test report with FR-to-test traceability added after system test execution. |
| 15 | Iteration 3 release (v0.3.0) - implementation phase 3 | End of week 13 (07/12/2026) | Internal; Analytics Engine, standards reference register, AI assessment service, evidence dossier, blind-then-reveal, exports, permission report, Council 1.2 scoring and transfer to Council 2. Acceptance criterion: a complete Council 1.1 session and a Council 1.2 score sheet can be run inside the system. |
| 16 | Fall 2026 configuration package | End of week 13 (07/12/2026) | Internal; five-milestone chain, versioned frameworks, standards reference register, metric catalog. |
| 17 | RQ1 literature review report | End of week 13 (07/12/2026) | Internal; research output: map of assessment dimensions, observable checks and anchor documents. |
| 18 | Report 5 - iteration 3 progress report | End of week 13 (07/12/2026) | External. |
| 19 | Deployment package, administration guide, backup and restore drill | End of week 13 (07/12/2026) | Internal; deployed demo environment, local development with one command, daily database backup and a rehearsed restore. |
| 20 | Sealed evidence dossier for Council 1.1 | 00:00 of the session day, week 14 | Generated by the sealing job at LockAt; after this moment neither the documents nor the captured commit can change. |
| 21 | Council 1.1 - eligibility council (binding) | End of week 14 (14/12/2026) | University gate. Chair, reviewer and secretary. Output: one of four outcomes for the team and for each student, published within 48 hours. |
| 22 | Software user guides | End of week 14 (14/12/2026) | External; 4%. Installation guide, user guide and administrator guide. |
| 23 | Action item responses, if the outcome is pass with revisions | By the revision due date | A mandatory action item that is not verified by the due date makes the effective outcome redo for the team and for every student. |
| 24 | Council 1.2 - defense council (binding) | Week 15 (15/12/2026 - 21/12/2026) | University gate. Each council member scores each student on the configured scoring matrix. Output: score sheet and final result. |
| 25 | Report 7 - final report, software package and presentation slides | End of week 15 (21/12/2026) | External; 32% (implementation). Includes Reports 1-6 consolidated, source code, deployment package and slides. |
| 26 | Anonymized pilot dataset with analysis scripts (RQ2), paper draft and pilot seed data | End of week 15 (21/12/2026) | Internal; data from the platform logs of consenting participants, stored with framework version, commit, prompt and model; the input to the research contribution and to the next term. |
| 27 | Council 2 - second defense (binding) | As scheduled by the department | Only for a team that does not pass Council 1.1 or Council 1.2; assessed on the criteria of the failed milestone with its evidence chain. Output: final result. |

## 4. Responsibility Assignments

Each member owns their modules end to end - domain and application code, API, the frontend feature folder and the tests - rather than splitting the team into a backend group and a frontend group. With five people and twelve modules that keeps the number of hand-offs low and it is also what the contribution declaration inside the product itself measures. Two cross-cutting owners exist: the frontend shell and shared API client, and the deployment pipeline and infrastructure.

Module ownership is balanced by estimated effort from section 1.1, not by module count: triangulation and framework 61 man-days (Lê Giang), AI, academic setup, defense scoring and transfer to Council 2 55 (Lê Trần Bảo Duy), analytics, metric catalog and standards register, evidence, authentication and users 59 (Đỗ Hoàng Quốc Phong), observations and reporting 51 (Trương Gia Kiệt), scheduling and scope 51 (Trương Hoàng Phát).

> **D~Do; R~Review; S~Support; I~Informed; \<blank\>- Omitted**

| Responsibility | GiangLSE184279 | DuyLTBSE182424 | PhongDHQSE182291 | KietTGSE182356 | PhatTHSE180698 |
| --- | --- | --- | --- | --- | --- |
| Project planning and tracking | D | R | R | R | R |
| Report 1 - Project Introduction | R | S | S | S | D |
| Report 2 - Project Management Plan | D | R | S | R | S |
| Report 3 - requirements, business rules, non-functional requirements | D | R | S | S | S |
| Report 3 - use case model and specifications | R | S | S | D | S |
| Report 4 - software architecture | D | R | S | S | R |
| Report 4 - database design and ERDs | R | S | D | S | S |
| Research - RQ1 literature review, triangulation framework, RQ2 pilot analysis, paper draft | D | R | I | I | S |
| Module AUTH and USR - authentication, users, audit, permission report | R | I | D | R | I |
| Module ACD - terms, imports, milestone chain, term cloning | R | D | R | I | S |
| Module REG - scope, use case register, traceability | S | I | I | R | D |
| Module FWK - frameworks, criteria history, Fall 2026 seed configuration | D | R | I | S | I |
| Module FWK - standards reference register, metric catalog | R | S | D | I | I |
| Module SCH - availability, constraint validator, solver | R | I | S | I | D |
| Module EVD - upload, finalize, sealing job | S | I | D | I | R |
| Module OBS - observations, council session recording, concurrent minutes | R | S | I | D | S |
| Module AI - AI assessment service | R | D | S | I | I |
| Module ANL - analytics engine and external integrations | S | R | D | I | I |
| Module TRI - agreement algorithm, matrix, decision | D | S | I | S | R |
| Module TRI - defense scoring, transfer to Council 2 | R | D | I | S | I |
| Module RPT - dashboards, exports, notifications | S | I | R | D | I |
| Frontend shell, shared API client, route permissions | R | S | S | D | S |
| Session screen - the 45-minute council screen | R | I | I | D | S |
| Unit and integration tests, CI quality gate | R | S | S | D | S |
| Software Test Document and system test execution | S | R | S | D | R |
| Performance and AI robustness testing | S | D | R | R | S |
| Deployment, CI/CD, backup and restore drill | R | I | D | S | S |
| Software user guides | S | S | S | R | D |
| Report 7 - final report, package and presentation | D | R | R | R | R |

The leader carries the architecture, the two core domain modules and most of the requirement and design documents. That concentration is deliberate but it is also the single point of failure recorded as risk R06, which is why the R column is not decorative: it names the backup owner for that line, and that person is the mandatory pull request reviewer for it, so every line has a second person who can carry it.

## 5. Project Communications

| **Communication Item**               | **Who / Target**                                  | **Purpose**                                                                                                                                                          | **When, Frequency**                                | **Type, Tool, Method(s)**                                                                 |
|--------------------------------------|---------------------------------------------------|----------------------------------------------------------------------------------------------------------------------------------------------------------------------|----------------------------------------------------|-------------------------------------------------------------------------------------------|
| Supervisor meeting                   | Whole team and the supervisor                     | Report progress, confirm scope and quality decisions, receive guidance; attendance is itself an assessment input, with at least 80% required for defense eligibility | Weekly, 60 minutes, fixed slot                     | On campus or Google Meet; minutes committed to the repository                             |
| Team weekly meeting                  | All five members                                  | Plan the week, walk the board, surface blockers, re-pair owners                                                                                                      | Weekly, 45-60 minutes, Monday                      | On campus or Google Meet; notes on the project board                                      |
| Daily check-in                       | All five members                                  | What moved yesterday, what is planned today, what is blocked                                                                                                         | Daily, under 10 minutes, asynchronous              | Written thread in the team chat channel                                                   |
| Iteration planning and retrospective | All five members; supervisor invited              | Pull the WBS functions for the iteration, assign primary and backup owner, record what to change next iteration                                                      | Start and end of each three-week iteration         | On campus; project board plus a retrospective note in the repository                      |
| Iteration demo                       | All five members and the supervisor               | Demonstrate the increment against its acceptance criteria on staging, not on a developer machine                                                                     | End of weeks 8, 11 and 13                          | Live demo on the staging deployment; recorded                                             |
| Code review                          | Pull request author and the named backup owner    | Apply the review checklist in section 2.2; no self-merge                                                                                                             | Every pull request, first response within 24 hours | Pull request on GitHub                                                                    |
| Task and defect tracking             | All five members                                  | One issue per WBS function or defect, with severity Minor, LogicError or ShowStopper                                                                                 | Continuous                                         | GitHub Issues and the GitHub Projects board                                               |
| Build and quality alerts             | All five members                                  | Failing build, coverage below the threshold, failing quality gate, secret detected                                                                                   | On every push to the integration and main branches | CI pipeline notification into the team chat channel                                       |
| Document review request              | Author to the assigned cross-reviewer             | Cross-review of the SRS, database design and ERDs before a gate, including the identifier parity check between the English and Vietnamese versions                   | Before each university gate                        | Pull request against the documents folder                                                 |
| Milestone submission                 | Team leader to the supervisor and program manager | Submit the reports and the registration form versions                                                                                                                | Per the dates in section 3                         | University system and email; through TriAssess itself once the evidence module is running |
| Risk escalation                      | Any member, to the leader, then to the supervisor | Raise a risk whose response plan is no longer sufficient, in particular a slip against R01                                                                           | Within 24 hours of detection                       | Team chat, then the next supervisor meeting                                               |
| Council feedback follow-up           | Team leader to the whole team                     | Turn each Review 1, Review 2, Council 1.1 and Council 1.2 action item into a board item and, where it changes scope, into a registration form change row             | Within 48 hours of each council                    | GitHub issues linked to the action item identifier                                        |

## 6. Configuration Management

### 6.1 Document Management

All project documents live in the documents folder of the monorepo and are version controlled together with the source code, so a requirement change and the code change that implements it sit in the same history and can be reviewed as one pull request.

Naming and format. Requirement and design documents are written in Markdown so that changes are reviewable as diffs; the versions submitted to the university are exported to the required office formats from that source and kept under a separate submitted folder with the submission date in the file name. File names follow report number, short name and version, for example 03-srs-v2.1.

Versioning. The major version increases at a university gate - that is the version a council has seen - and the minor version increases for every approved change in between. Every document carries a Record of Changes table in the same format as section I of this plan, with the date, the kind of change, the person in charge and the description.

Change control. A document change is a pull request reviewed by a member who is not the author. A requirement or schema change is not done until every affected document is consistent: the English SRS, the Vietnamese SRS with identical identifiers, the database design including its application-enforced rule checklist, the regenerated logical and physical ERDs, and the explanation set. The pull request description lists the affected files and the result of the identifier parity check.

Identifiers are permanent. Requirement, business rule, non-functional requirement and use case identifiers are never reused; a dropped item is marked deprecated. This is what lets a commit message from week 6 still be resolved at Council 1.1.

Generated artefacts are never hand-edited. The logical and physical ERDs are regenerated from the database design; the diagram sources are committed next to the generated output. Editing a generated file by hand is treated as a defect because it silently breaks the single source of truth.

Working copies. Shared online documents are used only for drafting and for filling in the university templates; the repository copy is the source of truth, and a draft is merged back into the repository before the end of the iteration in which it was written.

Immutability. A document version that a council has already seen - a submitted report, a baseline registration version - is never edited. A new version is created instead, which is the same rule the product enforces on its own registration versions.

### 6.2 Source Code Management

The project is a single GitHub monorepo with a backend folder, a frontend folder and a documents folder. The CI pipeline is filtered by path so a documentation change does not run the backend test suite, and the backend and frontend deploy independently.

Branching. A simplified pull request flow: the main branch is always deployable and protected, an integration branch collects completed work, and all work happens on short-lived branches named after the module and the requirement identifier, for example a feature branch for the sealing job carries the evidence module and the requirement number. The branch name therefore maps directly to a WBS function in section 1.1.

Commits. Conventional commit messages with the module and the requirement identifier in the subject line, for example a feature commit on the evidence module referencing the sealing requirement. The identifier in the history is what makes the traceability matrix at Council 1.1 checkable instead of asserted, and it is also what the product's own analytics module reads.

Pull requests. No direct push to the integration or main branch. A pull request needs a green pipeline - build, analyzers, unit tests, coverage at or above 70% on Domain and Application, architecture tests, code quality gate, secret scan - and one approval from the module's backup owner in section 4. Squash merge, so one function becomes one commit on the integration branch.

Releases. Each iteration release is a tag on the main branch with a release note listing the changes and the deployed commit identifier. The identifier of the build used for a council demo is recorded, because the product itself compares the demonstrated build against the sealed commit and warns when they differ - the team will be measured by that check as well.

Schema changes go through migrations only, one migration per pull request, and the database design document is updated in the same pull request. A migration that is not accompanied by a document update is rejected at review.

Secrets are never committed. Configuration is supplied through environment variables and pipeline secrets, and the pipeline runs a secret scan on every push.

The team's own repository is also the first dataset for the analytics engine, so the commit and pull request conventions above were chosen to be exactly the ones the product measures: commit distribution per member per week, declared versus actual contribution, and the proportion of pull requests that were reviewed.

### 6.3 Tools & Infrastructures

| **Category**                        | **Tools / Infrastructure**                                                                                                                                                                                                                                                                  |
|-------------------------------------|---------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| **Technology**                      | Backend: .NET 8, C#, ASP.NET Core Web API, Clean Architecture; ASP.NET Core SignalR for the concurrent minutes. Frontend: React 18 with TypeScript (single page application, Vite). Reusable libraries for repository activity and code quality that must not reference the project domain. |
| **Database**                        | SQL Server, accessed through Entity Framework Core 8; schema changes through migrations only.                                                                                                                                                                                               |
| **IDEs/Editors**                    | Visual Studio 2022 for the backend; Visual Studio Code for the frontend and the documents.                                                                                                                                                                                                  |
| **Diagramming**                     | draw.io for the use case, ERD and architecture diagrams; Mermaid inside Markdown for state machines and generated ERDs.                                                                                                                                                                     |
| **Documentation**                   | Markdown in the repository as the source of truth; Ms Office and Google Docs for the university templates; OpenAPI and Swagger for the API contract.                                                                                                                                        |
| **Version Control**                 | GitHub monorepo for both source code and documents; GitHub Actions for CI and CD.                                                                                                                                                                                                           |
| **Deployment server**               | Backend and SQL Server hosted on MonsterASP; frontend hosted on Vercel; Docker and Docker Compose for a one-command local environment.                                                                                                                                                      |
| **Project management**              | GitHub Projects for the board and the iterations (one issue per WBS function); GitHub Issues for tasks and defects.                                                                                                                                                                         |
| **Authentication and integrations** | Google OAuth (OIDC) with JWT access and refresh tokens; GitHub App for repository access; SonarQube web API for code quality; coverage reports; an LLM provider behind an application interface so the provider can be replaced.                                                            |
| **Testing and quality**             | xUnit for unit and integration tests; containerized SQL Server for integration tests; Playwright for end-to-end tests; k6 for the performance targets; SonarQube for static code quality analysis; Roslyn analyzers with an .editorconfig; ESLint with TypeScript in strict mode.           |

Pending team decisions, listed here as proposals and not yet used in the codebase: the command dispatcher library versus a hand-written dispatcher, the validation library, the logging library, file storage behind an interface (local disk on the host versus object storage), the background job host (an in-process hosted service versus a job framework), the frontend data-fetching layer and the UI component kit. Each one is recorded in the design document with its trade-off, and none is introduced before the decision is taken in a team meeting and added to section I of this plan.
