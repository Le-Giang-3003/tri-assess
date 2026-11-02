![image1.png](media/Report1_Project_Introduction_v1.4/image1.png)

**CAPSTONE PROJECT REPORT**

**Report 1 – Project Introduction**

> – Ho Chi Minh, October 2026 –

# I. Record of Changes

| Date | A* M, D | In charge | Change Description |
| --- | --- | --- | --- |
| 01/10/2026 | A | Lê Giang | Initial version (v1.0). All sections drafted from Capstone Project Register FA26SE121 v1.0 dated 19/08/2026. |
| 02/10/2026 | M | Lê Giang | v1.1. Section 2 corrected to the four SEP490 assessment milestones. Section 3 extended with references for the compared systems. Section 5 limits the outcome computation to Committee 1.1. Section 6: In Scope and Out of Scope lists added. Section 6.1: actors of FE-02 corrected; FE-10 split into FE-10 (triangulation and decision support) and FE-11 (reporting and notifications). Section 6.2: LI-7 to LI-10 added. Registration form version added to Section 1.1. |
| 29/10/2026 | M, A, D | Trương Gia Kiệt | v1.3. Updated after Review 1. Section 1.1: registration form version updated. Section 2: the five-milestone chain of the Fall 2026 term (Review 1, Review 2, Council 1.1, Council 1.2, Council 2) described as per-term configuration; two problems added (criteria and procedures not versioned per milestone; thresholds not anchored to published standards). "Committee" renamed to "Council" throughout. Section 3: current practice and compared systems aligned with the new scope. Section 4: per-term milestone chain with criteria history, standards-anchored thresholds, sealing of incomplete submissions and the research questions added. Section 5: outputs defined per milestone type (advisory, eligibility, defense). Section 6: In Scope and Out of Scope revised; Council 1.2 and Council 2 moved into scope; pilot moved to a binding milestone. Section 6.1: FE-01 to FE-11 revised (framework authoring moved to the Program Manager; term cloning, criteria history, concurrent minutes, permission report, defense scoring and transfer to Council 2 added; Analytics Engine defined as deterministic). Section 6.2: LI-1, LI-2, LI-4, LI-5, LI-6, LI-9 and LI-10 revised; LI-7 and LI-8 replaced; LI-11 added. |
| 01/11/2026 | D, M | Trương Gia Kiệt | v1.4. Section 3: GitHub Classroom removed from the compared systems because the service has been discontinued; Gradescope renumbered to 3.3; introduction and summary of Section 3 updated accordingly. |

\*A - Added M - Modified D - Deleted

# II. Project Introduction

## 1. Overview

### 1.1 Project Information

- Project name: ***TriAssess: A Human-AI-Analytics Triangulation Platform for Software Engineering Capstone Assessment***

- Project code: FA26SE121

- Group name: TriAssess

- Software type: Web application.

- Registration form: Capstone Project Register FA26SE121, version 1.1, dated 14/10/2026

### 1.2 Project Team

| **Full Name**        | **Role** | **Email**                   | **Mobile** |
|----------------------|----------|-----------------------------|------------|
| Lâm Hữu Khánh Phương | Lecturer | phuonglhk@fpt.edu.vn        |            |
| Lê Giang             | Leader   | gianglse184279@fpt.edu.vn   | 0914772464 |
| Lê Trần Bảo Duy      | Member   | duyltbse182424@fpt.edu.vn   | 0585376207 |
| Đỗ Hoàng Quốc Phong  | Member   | phongdhqse182291@fpt.edu.vn | 0931531935 |
| Trương Gia Kiệt      | Member   | kiettgse182356@fpt.edu.vn   | 0962367233 |
| Trương Hoàng Phát    | Member   | phatthse180698@fpt.edu.vn   | 0354542521 |

## 2. Product Background

Software Engineering capstone projects at FPT University involve multiple assessment activities across a semester. Under the SEP490 capstone process, a team passes through a chain of assessment milestones. In the Fall 2026 term the chain has five milestones: Review 1 in weeks 4-5 and Review 2 in weeks 8-9 are advisory milestones, while Council 1.1 in week 14, Council 1.2 in week 15 and Council 2 are binding milestones. Review 1 focuses on the project's scope and Review 2 on the proposed design and selected demonstration workflows; both produce minutes and action items rather than an outcome. Council 1.1 evaluates whether the team and individual students satisfy the required conditions to proceed to the formal defense and produces one of four defined outcomes for the team and, where applicable, for individual students. Council 1.2 is the formal defense, at which each council member scores each student on the configured scoring matrix. A team that does not pass Council 1.1 or Council 1.2 is referred to Council 2, a second defense on the criteria of the failed milestone. Because the number of milestones, the criteria and the council composition change from term to term, TriAssess supports the whole milestone chain of a term as configuration rather than as fixed code.

The current assessment process already requires the council to compare evidence from multiple sources. For example, contribution declarations may be checked against GitHub commit history, registered use cases may be compared with demonstrated workflows, and requirements or design documents may be compared with the implemented product. The council may also need to consider supervisor observations, process scores (OGA), attendance, demonstration results, defects, meeting records, and other supporting evidence. These checks are performed across documents and tools that are not centrally connected, and the results of one milestone are not formally carried into the next.

This process creates several practical challenges. First, cross-checking evidence manually during a limited review session makes it difficult to verify every relevant claim in sufficient depth. Second, inconsistencies between registered scope, documentation, source code, and demonstrated functionality may be difficult to identify when evidence is distributed across different sources. Third, the order in which evidence is reviewed can affect the evaluation process, particularly when tool-generated information is seen before the council records its initial judgment. Fourth, although the number of milestones, the criteria and the council composition change from term to term, criteria and procedures are not defined or versioned per milestone. Fifth, thresholds labelled as industry standards are in practice tool defaults rather than values anchored to a published standard. Finally, applying rules such as mandatory conditions, individual process-score (OGA) conditions, attendance requirements, the lowest-permitted outcome and the aggregation of defense scores consistently requires careful manual checking. These challenges are particularly relevant to the binding milestones, Council 1.1 and Council 1.2, where decisions must be supported by traceable evidence and unresolved conflicts must be addressed by the council.

TriAssess is therefore proposed as a Design Science research project rather than as a replacement for the existing academic process. The platform is operated by the Software Engineering program and supports the assessment process without replacing academic regulations. It represents each required check as a claim and verifies it with evidence from up to three pillars: Internal, External, and Industry. A claim yields an agreement status across the pillars and a pass or fail verdict against its threshold, not an aggregated score, and people make the decisions. The system is also intended to support a pilot on a binding milestone with consenting participants, allowing the research team to evaluate the triangulation approach and to measure how council verdicts change when analytics and AI evidence is revealed after an independent initial judgment.

## 3. Existing Systems

No single existing tool in the project context provides the complete set of capabilities required by TriAssess. Existing systems generally address individual parts of the workflow, such as course administration, automated assessment, or rubric-based evaluation. TriAssess focuses instead on connecting evidence across the capstone assessment workflow and supporting claim-based triangulation.

### 3.1 Current Practice at FPT University

The current capstone assessment process at FPT University relies on several separate artifacts and tools. Review schedules are managed through spreadsheets, while meeting records and assessment evidence may be maintained in documents. During review activities, council members manually cross-check project information across registration documents, use case records, repositories, demonstrations, supervisor observations, process scores (OGA), and other evidence. Criteria and procedures are not defined or versioned per milestone, and the result of one milestone is not formally carried into the next.

The current practice provides flexibility and allows academic staff to apply their professional judgment. However, the evidence is distributed across different sources, and the cross-checking process is largely manual. There is no centralized mechanism that represents each assessment check as a claim, records observations from different pillars, highlights conflicts, keeps the version of the criteria used for each decision, and preserves a complete trace from the final decision to its supporting evidence. This current practice is therefore the closest reference point for the proposed TriAssess platform.

### 3.2 Canvas / Moodle

Canvas and Moodle are Learning Management Systems used by universities to manage courses, learning activities, submissions, and academic records. Their typical users include instructors, students, and administrators. Product information is available at https://www.instructure.com/canvas and https://moodle.org.

These systems support functions such as assignment submission, assessment setup, course management, gradebook management, and feedback. They are suitable for general academic administration and centralized management of standard course workflows.

However, they are not designed specifically for Software Engineering capstone assessment. They do not natively model a per-term chain of assessment milestones, or assessment checks as claims with thresholds, ceilings and anchor documents. They also do not provide integrated cross-source triangulation between team declarations, supervisor observations, council observations, GitHub evidence, AI findings, and demonstration results. In addition, they do not provide the specific registration-version, baseline, evidence-sealing, or council-decision workflow required by TriAssess.

### 3.3 Gradescope

Gradescope is an assessment platform designed to support rubric-based evaluation and automated or semi-automated assessment for academic work. Its typical users include instructors, teaching assistants, and students. Product information is available at https://www.gradescope.com.

Gradescope provides submission management, rubric-based assessment, answer grouping, and automated grading for supported assignment types. These functions can help streamline structured academic assessment activities.

However, Gradescope is not designed around the multi-milestone workflow of Software Engineering capstone projects. It does not provide a claim-based model that combines internal declarations, council observations, GitHub analytics, AI-assisted findings, demo results, attendance information, and evidence traceability into a single assessment decision process, and its rubric scores are not tied to council roles, a sealed evidence set or a versioned assessment framework.

Overall, the existing systems address different parts of the problem. Canvas and Moodle focus on general academic management, and Gradescope focuses on structured assessment. The current FPT University practice provides the academic workflow but relies heavily on manual cross-checking. TriAssess addresses the gap between these separate capabilities by connecting the capstone milestone chain, multi-source evidence, software engineering analytics, AI-assisted checks, conflict resolution, and traceable council decisions in one platform.

## 4. Business Opportunity

The primary opportunity for TriAssess is to improve the consistency, traceability, and efficiency of the existing Software Engineering capstone assessment process at FPT University without replacing human decision-making.

TriAssess can encode the milestone chain of each term and its assessment rules into versioned assessment frameworks. Each milestone declares its type, order, required documents, council roles, deadlines and the framework version it uses, and each required check is represented as a claim with the pillars allowed to verify it, a threshold, an anchor document and, where applicable, a ceiling. A new term is cloned from the previous one and edited without a code change or a redeployment. Published frameworks are read-only, every change creates a new version kept in the criteria history, and each decision records the version it used. This provides a structured way to apply the same assessment rules across teams and milestones and to explain them afterwards.

Thresholds can also be anchored to published standards instead of tool defaults. ISO/IEC 25010:2023, ISO/IEC/IEEE 29148:2018, ISO/IEC/IEEE 42010:2022 and ISO/IEC/IEEE 29119-3:2021 define what is measured, while the evaluation and measurement process follows ISO/IEC 25040:2024 and ISO/IEC/IEEE 15939:2017. Tools such as GitHub, SonarQube and the LLM only measure; the program sets the thresholds.

TriAssess can also connect a council decision with its supporting evidence. A decision can be traced to the corresponding claims, the observations provided by each source, the person who recorded the observation, AI rationale and evidence locations, software engineering metrics, the framework version applied, and the repository commit used for the assessment. The SRS defines traceability from the decision to the relevant evidence as a quality requirement. Views and exports are limited to the requester's assignments, and a permission report and an audit log show who can see and change what.

Another opportunity is early detection of potential issues before formal milestones. TriAssess can provide early warnings based on the Analytics Engine and registered project information. This allows supervisors and teams to identify potential inconsistencies before Review 1, Review 2, or Council 1.1 instead of discovering all issues during the final assessment session.

The platform can also preserve a reliable evidence baseline. At LockAt, the system seals the evidence set and records the repository commit associated with the assessment. This ensures that the council evaluates the version of the project that was actually submitted for the milestone rather than a later version of the repository. Schedules are published before the submission window and do not depend on submission: a team that has not submitted keeps its slot, its evidence set is sealed as incomplete and the submission claim is marked failed.

Finally, TriAssess provides research value as a Design Science artifact. A systematic literature review can establish which dimensions published Software Engineering capstone assessment instruments cover, how each is operationalized into an observable check, and which standard or document anchors it. The planned pilot can then measure on how many claims, and in which direction, council verdicts change when analytics and AI evidence is revealed after an independent initial judgment, together with the agreement between council members and the precision of AI findings. These results can be used to evaluate the proposed triangulation approach in the actual Software Engineering capstone context.

## 5. Software Product Vision

For Software Engineering capstone councils, including Supervisors, Reviewers, Chairs, and Secretaries, and for Program Managers at FPT University who must assess teams across the milestone chain of a term (in Fall 2026: Review 1, Review 2, Council 1.1, Council 1.2 and Council 2), TriAssess is a web-based Human-AI-Analytics triangulation platform that models each required check as a claim and verifies it with evidence from up to three pillars: Internal, External, and Industry.

TriAssess brings together team declarations confirmed by the supervisor, supervisor judgments and process scores, council observations, deterministic software engineering analytics, and AI-assisted analysis of the sealed evidence. It identifies where sources agree or disagree, provides the supporting evidence and rationale needed for review, and produces the output that each milestone type requires: minutes and action items at the advisory milestones (Review 1 and Review 2), a suggested outcome at the eligibility milestone (Council 1.1) that the council may only keep or make worse, and a score sheet aggregated from each council member's scores by the configured formula at the defense milestones (Council 1.2 and Council 2). The results of one milestone feed the next.

Unlike a conventional LMS gradebook or a repository analytics tool, TriAssess does not combine human, AI, and analytics values into an aggregated score, and AI and analytics never make decisions or generate scores. Human evaluators remain responsible for resolving conflicts and making the final decisions. Every published decision is linked to the claims, observations, evidence, framework version and repository commit that support it, providing a traceable assessment record.

## 6. Project Scope & Limitations

TriAssess focuses on the assessment workflow for Software Engineering capstone projects at FPT University across the milestone chain of a term, which is configured per term; in Fall 2026 the chain has five milestones. The system is intended to support the people, evidence, rules, analytics, AI-assisted checks, and decision processes associated with these milestones. The boundary of the project is summarised below, and is detailed in the major features and the limitations that follow.

**In Scope**

- The milestone chain of the SEP490 capstone process at FPT University, configured per term and cloned from the previous term; in Fall 2026: Review 1 and Review 2 (advisory), Council 1.1 (eligibility), Council 1.2 (defense) and Council 2 (second defense).

- Administrator, Program Manager, Lecturer and Student accounts, with Supervisor, Reviewer, Chair, Secretary and Student Leader handled as assignments per team and milestone rather than as account roles; every operation checks both the account role and the assignment.

- Versioned registration forms with a Record of Changes up to the supervisor-approved baseline, the use case register, the demo workflow register, and the traceability matrix from baseline features to demo results.

- Versioned assessment frameworks authored and published by the Program Manager: claims, the pillars allowed to verify them, thresholds, ceilings and anchor documents, read-only once published and kept in a criteria history; score components and the scoring matrix for defense milestones; a standards reference register and a metric catalog.

- Council preparation and operation: availability collection, council formation with all roles, slot and room assignment, manual adjustment by the Program Manager, schedule publication before the submission window, the session screen used during a review slot, and minutes written concurrently by several council members.

- Evidence management: tagged, versioned document upload, Finalize before LockAt, and automatic sealing of the evidence set together with the assessed repository commit at LockAt, including sealing an incomplete set when a team has not submitted.

- The three evidence pillars: Internal (team declarations confirmed by the supervisor, supervisor judgments, process scores (OGA) and meeting attendance), External (council observations, demo results, defects, attendance and blind-then-reveal judgments), and Industry (the deterministic Analytics Engine over GitHub, SonarQube and coverage data, system rules over the evidence dossier, and AI document-to-code checks).

- Triangulation and decision support: the claim-by-source matrix and the agreement status of each claim, conflict resolution by the council, minutes and action items at advisory milestones, the suggested outcome and its ceilings at the eligibility milestone, score aggregation at defense milestones, decision approval and publication, carrying results into the next milestone, and transfer of failed teams to Council 2.

- Reporting: milestone progress views, published decisions, action items and own results for the team, in-application notifications, milestone exports, an anonymised research dataset, and a permission report; every view and export is limited to the requester's assignments.

- Deployment of the platform to a demo environment and a pilot on a binding milestone with consenting participants.

**Out of Scope**

- Capstone projects and assessment processes of other courses (LI-7).

- Any aggregated score that combines human, AI and analytics values, and any score generated by AI or analytics (LI-10).

- Assessment decisions made by AI or analytics, and AI evaluation of an individual student (LI-1).

- Repository hosts other than GitHub, and integration with the university Learning Management System or student records system (LI-9).

- Plagiarism detection as a service (LI-8).

- Automated analysis of UML diagrams embedded in submitted documents (LI-3).

- A native mobile application; the product is delivered as a responsive web application.

- Migration of assessment records from previous terms; the platform is populated from the term in which it is deployed onwards.

- Replacement of the official university grading and record-keeping process. TriAssess supports the assessment workflow and does not issue official grades.

### 6.1 Major Features

**FE-01 (Authentication and User Administration):** Users sign in with their university Google account and acknowledge the data-processing notice; a fallback password login is provided as an extension, and an account is temporarily locked after five failed logins. Administrators import accounts, assign account roles, configure system settings, slot templates and document tags, search the audit log, and export the permission report.

**FE-02 (Academic Configuration):** Program Managers configure the milestone chain of the term (the type, order, required documents, council roles, deadlines and framework version of each milestone) and move milestones through their states. A new term is cloned from the previous one and edited without a code change or a redeployment. Program Managers also import lecturer and team information, and the process-score (OGA) components of the term are stored as configuration data.

**FE-03 (Registration and Traceability):** Student Leaders create registration form versions with a Record of Changes, maintain the use case register and the demo workflows, and declare the team's contributions, repository and availability. Supervisors approve registration versions, set the baseline, and confirm the use case register and the contribution table. The system traces baseline features through use cases and workflows to demo results.

**FE-04 (Assessment Framework Management):** Program Managers author, publish and version the assessment framework of each milestone: claims, the pillars allowed to verify them, thresholds, ceilings and anchor documents, and, for defense milestones, the score components and scoring matrix. Published frameworks are read-only; every change creates a new version kept in the criteria history, and each decision records the version it used. Thresholds are anchored in a standards reference register and a metric catalog.

**FE-05 (Council Scheduling):** Lecturers and Student Leaders register availability; the platform forms councils with all roles and assigns slots and rooms, and the Program Manager can adjust the result manually, reschedule a session or replace a council member with a reason. Schedules are published before the submission window and do not depend on submission.

**FE-06 (Evidence Management):** Student Leaders upload tagged and versioned documents and Finalize the evidence set before LockAt. At LockAt a background job seals the evidence set together with the assessed repository commit; a team that has not submitted keeps its slot, its evidence set is sealed as incomplete and the submission claim is marked failed.

**FE-07 (Observation Management):** Supervisors record Internal judgments and process scores and confirm team declarations. Council members read the sealed record, open, lock and close sessions, and record attendance, demo results, defects and their initial judgments before any tool evidence appears; initial judgments are kept for comparison after the reveal. Several members write the minutes on one screen at the same time, each line tagged with its author. The system also maintains the evidence dossier associated with the assessment.

**FE-08 (AI-Assisted Assessment):** Authorized users run AI checks on request on the sealed evidence set to compare documents with code. Each finding shows its rationale, confidence, at least one evidence location and an AI-generated label, and must be confirmed or dismissed by a person. Administrators can switch AI on or off per term.

**FE-09 (Software Engineering Analytics):** The deterministic Analytics Engine, which uses no AI, reads commits, pull requests, GitHub usernames, the contribution table, and SonarQube and coverage snapshots at the sealed commit. Each metric has a published definition (formula, unit, better direction and the claim it feeds), and the engine produces per-student and per-team values for the contribution, code ownership and regular-work claims, together with reference dashboards and early warnings before assessment milestones.

**FE-10 (Triangulation and Decision Support):** The system builds a claim-by-source matrix, flags conflicts for the council to resolve with a note, and produces the output of each milestone type: minutes and action items at advisory milestones, a suggested outcome at the eligibility milestone that the council may only keep or make worse, and, at defense milestones, each council member's scores for each student aggregated by the configured formula. It supports the approval and publication of decisions, carries results into the next milestone, and moves failed teams to Council 2.

**FE-11 (Reporting and Notifications):** The system provides milestone progress views for the Program Manager, makes the schedule, published decisions, action items and own results available to the team, sends in-application notifications for the main workflow events, and exports milestone summaries and an anonymised research dataset. Every view and export is limited to the requester's assignments.

![image2.png](media/Report1_Project_Introduction_v1.4/image2.png)

```mermaid
mindmap
  root((TriAssess Platform))
    System & Configuration
      FE-01 Authentication & Admin
        Google Sign-in
        Manage Users & Roles
      FE-02 Academic Config
        Milestone Chain & Term Cloning
      FE-04 Assessment Frameworks
        Versioned Criteria & History
    Preparation & Scheduling
      FE-03 Registration & Traceability
        Version Forms & Use Cases
      FE-05 Council Scheduling
        Form Councils & Schedule
      FE-06 Evidence Management
        Seal Evidence at LockAt
    Assessment & Analytics
      FE-07 Observation Management
        Judgments & Minutes
      FE-08 AI-Assisted Assessment
        Trigger AI Checks
      FE-09 SE Analytics
        Metrics & Dashboards
    Triangulation & Outcomes
      FE-10 Triangulation
        Identify & Resolve Conflicts
        Outcomes & Scores
      FE-11 Reporting
        Publish Decisions
```

*Figure 1 – Major Features of the TriAssess Platform*

### 6.2 Limitations & Exclusions

**LI-1:** The AI Assessment Service is advisory only. AI does not make decisions, does not generate scores and does not independently evaluate individual students, and every AI finding requires human confirmation. Human council members remain responsible for resolving conflicts, scoring at defense milestones, making decisions, and publishing outcomes.

**LI-2:** AI assessment is performed only when an authorized user requests it and only on an evidence set that has already been sealed. Administrators can disable AI for a term. When AI is unavailable or disabled, the affected claims are marked "Insufficient evidence" rather than failed, and the assessment process is not blocked.

**LI-3:** The initial AI Assessment Service does not analyze UML diagrams embedded in submitted documents. UML diagrams therefore remain subject to human evaluation and other available evidence.

**LI-4:** The Analytics Engine is deterministic and measures observable repository activity and contribution behavior only. Its metrics are evidence for the contribution, code ownership and regular-work claims, but they are not direct measurements of a student's technical ability or overall performance. The council must interpret analytics together with other assessment evidence.

**LI-5:** Industry-pillar evidence depends on external project information and tools. Teams must provide the required GitHub information, including each member's GitHub username and the contribution table. SonarQube and coverage results also depend on the team's CI pipeline producing the required reports at the sealed commit. If GitHub or SonarQube is unavailable, the affected claims are marked "Insufficient evidence" and the process is not blocked. Each assessed team is assumed to use one GitHub repository.

**LI-6:** Thresholds, ceilings, milestones, council roles, slots and score weights are configurable values set by the program, and thresholds are anchored to published standards rather than to tool defaults; tools only measure. The initial Fall 2026 configuration may be refined through the planned pilot and subsequent research evaluation. Any such change creates a new framework version kept in the criteria history, and each decision records the version it used, so historical assessment records remain traceable.

**LI-7:** TriAssess covers the Software Engineering capstone only. Capstone and assessment processes of other courses are not supported, although the Software Engineering milestone chain can be configured with a different number of milestones in another term.

**LI-8:** TriAssess does not provide plagiarism detection as a service. AI checks compare a team's own documents with its own sealed code and are not a substitute for a plagiarism checker.

**LI-9:** The Industry pillar is integrated with GitHub only. Integration with other repository hosts and with the university Learning Management System is not included in this project, and each assessed team must host its repository on GitHub.

**LI-10:** TriAssess does not combine human, AI, and analytics values into an aggregated score, and neither AI nor analytics generates a score. Each required check is recorded as a claim with an agreement status across the pillars and a pass or fail verdict against its threshold, and the council decides the outcome. At defense milestones, scores are given only by council members on the configured scoring matrix and are aggregated by the configured formula.

**LI-11:** The pilot depends on consenting participants and is run at one institution with a small sample. If too few participants consent, the measurement is run on a simulated session built from anonymised records, and the results are reported with this limitation. The program confirms the holder of the Program Manager account before the pilot.
