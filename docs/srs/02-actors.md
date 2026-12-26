# SRS §2.1 — Actors & Authorization Layers

*Nguồn: trích nguyên văn từ `Report3_Software_Requirement_Specification.docx`, Record of Changes 29/10/2026 (tài liệu không ghi số phiên bản bên trong). Không dịch, không diễn giải. Nếu lệch so với SRS thì SRS đúng.*

### 2. User Requirements


#### 2.1 Actors

TriAssess separates account roles from assignments. An account role decides which area of the application a person can enter; an assignment decides which team, which milestone and which council role the person works with. Every operation checks both layers (NFR-05). Supervisor, Reviewer, Chair, Secretary and Student Leader are assignments per team and milestone, not account roles. One person may hold several roles; accounts are created only by import, never by self-registration or manual creation (BR-06, BR-20).

| # | Actor | Account Role / Assignment | Description |
|---|---|---|---|
| 1 | Administrator | Admin (account role) | Technical operation of the platform: imports accounts and assigns account roles; configures system settings, slot templates and document tags; switches AI on or off per term; searches the audit log; exports the permission report. The first Admin account is seeded at deployment. |
| 2 | Program Manager | ProgramManager (account role, usually also a lecturer) | Capstone coordinator of the Software Engineering program: configures the term, the milestone chain and milestone states; authors, publishes and versions assessment frameworks and the scoring matrix; configures OGA components; imports lecturers and teams; runs scheduling, forms councils and publishes schedules; moves failed teams to Council 2; exports summaries and anonymised research data. |
| 3 | Lecturer | Lecturer (account role) | Any lecturer. Without an assignment a lecturer can only register availability and view own schedule; every other function requires an assignment. |
| 4 | Supervisor | Assignment of a Lecturer (max. 2 per team) | Internal pillar: approves registration versions and sets the baseline; confirms the use case register and contribution table; records Internal judgments, meeting attendance and process (OGA) scores; runs AI checks and confirms or dismisses findings; verifies action item responses at Review 1 and Review 2. |
| 5 | Reviewer | Assignment of a Lecturer (council role) | External pillar: reads the sealed evidence; records External judgments and demo results; verifies action item responses at binding milestones; scores students at defense milestones. |
| 6 | Chair | Assignment of a Lecturer (council role) | External pillar: at Council 1.2 and Council 2 opens, locks and closes the session; resolves conflicts; drafts, approves and publishes the decision with the other members. |
| 7 | Secretary | Assignment of a Lecturer (council role) | External pillar: records attendance, demo results and defects together with the other members; edits the session minutes; approves the decision with the other members. |
| 8 | Student Leader | Assignment of a Student (exactly one per team) | Performs every write action of the team: registration versions with Record of Changes, use case register, demo workflows, contribution table, repository, availability, document upload and finalize, action item responses. Inherits every use case of Student Member. |
| 9 | Student Member | Student (account role) | Declares own GitHub username; views schedule, documents, traceability, team analytics, published decisions and own results. |
| 10 | Google OAuth | Secondary actor (external system) | Authenticates users with their university Google account. |
| 11 | GitHub API | Secondary actor (external system) | Provides commits, pull requests, the HEAD SHA and repository access through the GitHub App. |
| 12 | SonarQube | Secondary actor (external system) | Provides code quality measures at the sealed commit. |
| 13 | LLM Provider | Secondary actor (external system) | Executes AI document-to-code consistency checks behind an application interface. |
| 14 | Email Service | Secondary actor (external system) | Delivers password reset links and workflow notifications. |

Platform modules are not actors. Background jobs (System Scheduler), the Analytics Engine and the AI Assessment Service are modules of the platform. They do not appear as actors on the use case diagrams; their work is specified as non-screen functions in Section 3.1.4. The external systems they call are the secondary actors above.

Actor hierarchy

User (abstract) is specialised into Administrator, Program Manager, Lecturer and Student Member.

Lecturer is specialised into Supervisor and Council Member (abstract); Council Member is specialised into Reviewer, Chair and Secretary.

Student Leader specialises Student Member and inherits all of its use cases.

Program Manager does not inherit from Lecturer: they are separate roles that one person may hold together.

