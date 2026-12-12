# SRS §3.10 — AI · AI Assessment (5 FR)

*Nguồn: trích nguyên văn từ `Report3_Software_Requirement_Specification.docx`, Record of Changes 29/10/2026 (tài liệu không ghi số phiên bản bên trong). Không dịch, không diễn giải. Nếu lệch so với SRS thì SRS đúng.*

#### 3.10 AI Assessment Feature (AI)

AI is advisory only: it runs on request, on sealed evidence, and every finding is confirmed or dismissed by a person.

| ID | Function | Actor | Priority | Requirement and Acceptance Criteria |
|---|---|---|---|---|
| FR-AI-01 | Trigger AI run | SUP, CNC | Must | Trigger an AI run on a sealed evidence set.<br>• Only while AI is enabled for the term.<br>• A Succeeded run with the same submission, model and prompt version is reused unless a rerun is forced; runs are asynchronous with a visible status.<br>• Council members may trigger a run at any time after sealing but cannot read the claim results and findings of the team they assess until the judgments are locked (BR-31); they only see the run status.<br>• Supervisors are not limited this way, because the Internal pillar is locked at sealing (BR-40). |
| FR-AI-02 | Execute AI checks | SYS | Must | Execute the AI checks mapped in the framework and store one result per claim with value, confidence, rationale and at least one evidence location.<br>• Checks: use case and transaction count in the SRS; use case ↔ code; SRS ↔ product; SDD ↔ code; report language; authenticity of the test report.<br>• The output must match the JSON schema; otherwise the run is Failed. |
| FR-AI-03 | Report AI findings | SYS | Must | Report findings (document–code inconsistencies, risks, recommendations) linked to claims.<br>• Each finding has a type, a severity and evidence. |
| FR-AI-04 | Confirm or dismiss finding | SUP; CNC after lock | Must | Confirm or dismiss a finding.<br>• Records who and when; used to measure precision (NFR-22).<br>• Council members can confirm or dismiss only after the judgments of that team’s session are locked; before that the request is refused (BR-31). |
| FR-AI-05 | Switch AI per term | ADM | Must | Switch AI on or off per term and show which data are sent to the provider.<br>• On by default; when off, AI Industry observations are Unavailable, not a failure (BR-34).<br>• Student emails and student codes are removed from prompts. |


##### 3.10.1 Run AI Checks (UC-06)

Function trigger: A Supervisor or a council member clicks Run AI check on a sealed evidence set.

Function description:

Actors/Roles: Supervisor, Council Member; LLM Provider (through the AI Assessment Service).

Purpose: Check document-to-code consistency (for example whether the use cases of the SRS exist in the code) and provide the AI part of the Industry pillar.

Function Details:

Data Fields: Run status, model name, prompt version, tokens and estimated cost; per claim: value, confidence, rationale, evidence locations, AI-generated label; findings with type, severity, evidence and status (Open, Confirmed, Dismissed).

Validation Rules: Only on Sealed evidence (BR-14) and only when AI is enabled for the term. The response must match the JSON schema, otherwise the run is Failed. Student emails and codes are stripped from the prompt (NFR-26). A milestone budget blocks new runs when exceeded (NFR-27).

Business Rules (Normal Case): States: Queued → Running → Succeeded or Failed. AI evaluates artifacts, never individual students (BR-22). Code structure is first extracted deterministically and the model only matches documents against that list. Every finding needs human confirmation or dismissal (FR-AI-04).

Business Rules (Abnormal Case): If AI is disabled or the provider fails or times out, the AI observation is Unavailable; the claim is triangulated with the remaining sources and is shown as "Insufficient evidence" if a required source is missing, without penalising the team (BR-34, MSG-AI-01).

