# SRS §5.5.5 — Claim Catalogue (R1-*, R2-*, Council 1.1, Defense 1.2)

*Nguồn: trích nguyên văn từ `Report3_Software_Requirement_Specification.docx`, Record of Changes 29/10/2026 (tài liệu không ghi số phiên bản bên trong). Không dịch, không diễn giải. Nếu lệch so với SRS thì SRS đúng.*

##### 5.5.5 Claim Catalogue

SE-REVIEW-1 v1 – 11 claims (and R1-12 proposed)

| Code | Claim | Type · Scope | Sources |
|---|---|---|---|
| R1-01 | Overview slide covers Context, Problems, FR and NFR | YesNo · Team | Internal · External |
| R1-02 | Feature list has codes and Must/Should/Nice classification | YesNo · Team | External |
| R1-03 | An explicit Out of scope section exists | YesNo · Team | Internal · External |
| R1-04 | NFRs are written as measurable thresholds | Level · Team | Internal · External |
| R1-05 | Each feature maps to an actor and a value | Level · Team | Internal · External |
| R1-06 | 2–3 existing systems surveyed and the gap identified | Level · Team | External |
| R1-07 | Effort estimated against members × remaining weeks | Level · Team | Internal · External |
| R1-08 | Scope fits 4–5 members (central claim of the milestone) | Level · Team | Internal · External |
| R1-09 | Reports 1 and 2 follow the university template | YesNo · Team | External · Industry (system rule: tags in the sealed set) |
| R1-10 | Registration form has a Record of Changes (A/M/D) reviewed by the supervisor | YesNo · Team | Internal (derived) · External |
| R1-11 | Every member understands the slide content | Level · Individual | External |
| R1-12 (proposed) | Repository declared and every member has declared a GitHub username | YesNo · Team | Industry (system rule) |

SE-REVIEW-2 v1 – 13 claims

| Code | Claim | Type · Scope | Sources |
|---|---|---|---|
| R2-01 | Registration form baselined before the baseline deadline (not concluded while there is no baseline and the deadline has not passed) | YesNo · Team | Internal (derived) · External |
| R2-02 | Reports 1–4 updated according to the Review 1 minutes | Level · Team | Internal · External · Industry |
| R2-03 | Architecture component diagram, each block explained | Level · Team | Internal · External |
| R2-04 | ERD at all three levels (conceptual, logical, physical) | Level · Team | Internal · External |
| R2-05 | Contribution table of weeks 1–8 matches the evidence (largest gap ≤ threshold) | Number · Team | Internal · Industry (commit share, not required) |
| R2-06 | State machine diagram for every main entity with a status | Level · Team | Internal · External |
| R2-07 | Activity diagrams with swimlanes for every main business flow | Level · Team | Internal · External |
| R2-08 | Third-party services, technology, DevOps and environment tables complete | YesNo · Team | Internal · External |
| R2-09 | Valid demo workflow list: 4–7, at least one exception path, main actors covered, 12–18 minutes | YesNo · Team | Internal (derived) · External |
| R2-10 | Each workflow traceable to activity diagram, test cases and user manual | Level · Team | Internal · External |
| R2-11 | Consistency between diagrams | Level · Team | Internal · External |
| R2-12 | Diagrams made with one tool, UML 2.5.1, source files in the repository | Level · Team | Internal · External |
| R2-13 | AI Usage Declaration section in Report 2 | YesNo · Team | Internal · External |

SE-COMMITTEE-1.1 v1 – 25 claims

| Code | Condition | Scope · Consequence scope | Ceiling if not met |
|---|---|---|---|
| A1 | Documents and software made by the team; each member can prove it | Individual · Team | Redo (pending) |
| A2 | At least one complete use case demonstrated | Team · Team | Redo (pending) |
| A3 | No OGA component below 2/10 | Individual · Student | Redo for that student |
| B1 | ≥ 75% of the use cases registered in Report 3 completed | Team · Team | RetakeDefense2 |
| B2 | ≥ 20 medium use cases (3–7 transactions) completed | Team · Team | RetakeDefense2 |
| B3 | At most 3 serious logic errors | Team · Team | RetakeDefense2 |
| B4 | At most 1 show-stopper | Team · Team | RetakeDefense2 |
| B5 | Not the whole team with current OGA below 5 | Team · Team | RetakeDefense2 |
| C1a | Reports 1–6 complete | Team · Team | PassWithRevisions |
| C1b | Reports written in English | Team · Team | PassWithRevisions |
| C2 | Installable on a clean machine following the team’s guide | Team · Team | PassWithRevisions |
| C3 | Slides and demo script submitted in advance | Team · Team | PassWithRevisions |
| C4 | Task assignment table and contribution evidence | Team · Team | PassWithRevisions |
| C5 | 4–5 members, all present | Team · Team | PassWithRevisions |
| S1 | Student’s current OGA ≥ 5 | Individual · Student | Redo for that student |
| S2 | Attendance ≥ 80% of supervisor meetings | Individual · Student | Redo for that student |
| TC1 | Project introduction and problem statement | Team · Team | Revise → PassWithRevisions; Fail → RetakeDefense2 |
| TC2 | Project plan and management | Team · Team | Revise → PassWithRevisions; Fail → RetakeDefense2 |
| TC3 (critical) | SRS matches the product | Team · Team | Revise or Fail → RetakeDefense2 |
| TC4 | SDD matches the source code | Team · Team | Revise → PassWithRevisions; Fail → RetakeDefense2 |
| TC5 | Testing | Team · Team | Revise → PassWithRevisions; Fail → RetakeDefense2 |
| TC6 | User and installation guides | Team · Team | Revise → PassWithRevisions; Fail → RetakeDefense2 |
| TC7 (critical) | Implementation and product demo | Team · Team | Revise or Fail → RetakeDefense2 |
| TC8 | Presentation skills | Team · Team | Revise → PassWithRevisions; Fail → RetakeDefense2 |
| TC9 (critical) | Questions and individual responsibility | Individual · Team | Revise or Fail → RetakeDefense2 |

Scope is the level at which a claim is assessed; consequence scope is who bears its ceiling. A1 and TC9 are assessed per student but the whole team bears the ceiling; A3, S1 and S2 are assessed per student and only that student bears it (BR-35).

SE-DEFENSE-1.2 v1 – scoring matrix

The Council 1.2 framework declares score components instead of claims with ceilings: code and name (for example presentation, demo, questions, document quality), maximum score, weight (total 100), scoring scope (Team or Individual), floor, and the pass threshold of the total. The concrete components are pending supervisor confirmation and are then seeded as configuration data (FR-FWK-06).

