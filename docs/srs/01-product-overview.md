# SRS §1 — Product Overview

*Nguồn: trích nguyên văn từ `Report3_Software_Requirement_Specification.docx`, Record of Changes 29/10/2026 (tài liệu không ghi số phiên bản bên trong). Không dịch, không diễn giải. Nếu lệch so với SRS thì SRS đúng.*

### 1. Product Overview

TriAssess is a web-based Human-AI-Analytics triangulation platform operated by the Software Engineering program of FPT University. It supports the assessment of Software Engineering capstone projects across the milestone chain of a term without replacing academic regulations: the platform organises evidence, rules and decisions, while people make every decision.

Central principle. Everything that has to be checked is a claim. A claim is verified by up to three evidence pillars and yields an agreement status across the pillars and a pass or fail verdict against its threshold, not an aggregated score. Human evaluators make the decisions (BR-08).

| Pillar | Provided by | Characteristic |
|---|---|---|
| Internal | Team declarations confirmed by the supervisor; supervisor judgments and process (OGA) scores | The supervisor knows the team best but may be biased |
| External | Council observations: demo results, defects, attendance, questioning | Objective, but limited to a 45-minute session |
| Industry | Analytics Engine (deterministic), system rules, AI Assessment Service | Tireless and unbiased, but may be wrong |

Per-term milestone chain. Each term has its own chain of milestones. Each milestone declares its type, order, required documents, council roles, deadlines and one version of the assessment framework. A new term is cloned from the previous one and edited without a code change or redeployment. The Fall 2026 chain has five milestones:

| Milestone | Type | Output |
|---|---|---|
| Review 1 | Advisory: scope review | Minutes and action items (no outcome) |
| Review 2 | Advisory: design review | Minutes, action items and the frozen demo workflow list |
| Council 1.1 | Binding: eligibility | Suggested outcome computed from 25 claims; the council chooses the same or a worse outcome |
| Council 1.2 | Binding: defense | Score sheet: each council member scores each student on the configured scoring matrix; final result |
| Council 2 | Binding: second defense | Final result for the failed items, assessed on the criteria of the failed milestone |

All milestones follow one common procedure: scheduling; submission and sealing; judgment recording; lock, then tool evidence revealed; conflict resolution; approval and publication. Results of one milestone feed the next (Appendix 5.5).

Industry pillar. Published standards define what is measured (ISO/IEC 25010:2023, ISO/IEC/IEEE 29148:2018, ISO/IEC/IEEE 42010:2022, ISO/IEC/IEEE 29119-3:2021); the evaluation and measurement process follows ISO/IEC 25040:2024 and ISO/IEC/IEEE 15939:2017. Tools (GitHub, SonarQube, coverage reports, LLM) only measure, and tool default values are never presented as industry standards. The program sets the thresholds in the published assessment framework. The Analytics Engine is deterministic and uses no AI; every metric has a published definition (formula, unit, better direction and the claim it feeds). AI runs only on request on a sealed evidence set, and every AI finding needs human confirmation.

Scope of the product. The committed scope (MVP) is the 85 Must functions of this specification (Section 3). The 12 Should functions and 1 Could function are extensions that are deferred first under overload: automatic room assignment and room management, early warnings, summary and research-dataset export, notifications, fallback password login, system settings editing through the user interface, manual team creation, standard references and editing the project description. Out of scope: other courses; repositories outside GitHub; integration with the Learning Management System; plagiarism detection as a service; AI or analytics making decisions or generating scores.

> 

*Figure 1 – System Context Diagram*

