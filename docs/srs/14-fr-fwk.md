# SRS §3.6 — FWK · Assessment Framework (7 FR)

*Nguồn: trích nguyên văn từ `Report3_Software_Requirement_Specification.docx`, Record of Changes 29/10/2026 (tài liệu không ghi số phiên bản bên trong). Không dịch, không diễn giải. Nếu lệch so với SRS thì SRS đúng.*

#### 3.6 Assessment Framework Feature (FWK)

This module makes the platform reusable across terms: changing the regulation without changing the code is the condition for running the next term.

| ID | Function | Actor | Priority | Requirement and Acceptance Criteria |
|---|---|---|---|---|
| FR-FWK-01 | Create framework and define claims | PM | Must | Create a draft framework for a milestone type and define its claims (group, value type, scope, operator, threshold, tolerance, critical flag, ceiling, guidance).<br>• Claim code unique within the framework.<br>• A framework for the defense milestone type declares score components instead of ceilings: code, name, maximum score, weight, scoring scope (Team or Individual), floor; total weight = 100. |
| FR-FWK-02 | Define claim evidence sources | PM | Must | Define for each claim its sources (Internal, External, Industry), whether each is required, manual or derived, the check key and the level conversion thresholds of derived sources.<br>• An Individual claim cannot have an AI Industry source (BR-22).<br>• A source that depends on an external tool (GitHub, SonarQube or AI) is declared as not required (BR-34).<br>• The check key must exist in the catalogue of rules, metrics or AI checks. |
| FR-FWK-03 | Anchor claim to standards | PM | Should | Anchor a claim to a standard or official document.<br>• Shown on the recording screen. |
| FR-FWK-04 | Publish framework | PM | Must | Publish a framework after validation.<br>• Every claim has at least one source; Number and YesNo claims have an operator and a threshold; ceilings only exist in eligibility frameworks.<br>• A defense framework has at least one score component and total weight = 100; second-defense milestones have no framework of their own and reuse the criteria of the source milestone.<br>• A Published framework is read-only (BR-21). |
| FR-FWK-05 | Create new framework version | PM | Must | Create a new version from an existing framework.<br>• Deep copy; version + 1; status Draft. |
| FR-FWK-06 | Seed frameworks | SYS | Must | Provide the seed frameworks of the Fall 2026 milestones.<br>• Loaded by an idempotent database seeder keyed by business key.<br>• SE-REVIEW-1 v1 (12 claims) · SE-REVIEW-2 v1 (13 claims) · SE-COMMITTEE-1.1 v1 (25 claims).<br>• SE-DEFENSE-1.2 v1 (scoring matrix) is seeded once the supervisor has confirmed the score components. |
| FR-FWK-07 | Criteria history | PM, SUP, CNC | Must | Show the version history of a framework, the differences between two versions, and which version was used for which decision.<br>• Lists every version of a framework code in order with status, publisher, time and the version it supersedes.<br>• Compares two versions: claims added, removed or changed, and for each changed claim the changed attributes (threshold, tolerance, ceiling, critical flag, sources, check key).<br>• From a version: the milestones that used it and the published decisions based on it. From a published decision: the exact framework version used, stored when the decision was drafted, not re-read from the milestone.<br>• Read-only; every change still goes through FR-FWK-05. Results of an earlier term remain explainable after thresholds change (BR-21). |


##### 3.6.2 Manage Assessment Framework (FR-FWK-01 to FR-FWK-05)

Function trigger: The Program Manager opens the Framework list (SCR-17) and the Framework editor (SCR-18).

Function description:

Actors/Roles: Program Manager.

Purpose: Define the assessment rules of each milestone type as versioned data.

Function Details:

Data Fields: Claims (code, group, value type Level/YesNo/Number, scope, consequence scope, operator, threshold, tolerance, critical flag, ceiling, guidance); sources (pillar, required, manual or derived, check key, conversion thresholds); standard references; score components (code, name, maximum score, weight, scope, floor) and pass threshold for defense frameworks.

Validation Rules: Publish checks of FR-FWK-04; an Individual claim cannot use an AI source (BR-22); total component weight = 100.

Business Rules (Normal Case): States: Draft → Published → Archived. A Published framework is immutable (BR-21); changes are made in a new Draft version created by deep copy.

Business Rules (Abnormal Case): Publishing is refused while any validation fails, and the failing claims or components are listed.


##### 3.6.1 Criteria History (FR-FWK-07)

Function trigger: The Program Manager, a Supervisor or a council member opens Criteria history (SCR-19) from a framework or from a published decision.

Function description:

Actors/Roles: Program Manager, Supervisor, Council Member (read only).

Purpose: Keep every decision explainable with the criteria in force when it was made, even after the program changes the criteria for a later term.

Function Details:

Data Fields: Framework code, version, status, publisher, publication time, superseded version; claim-level differences; milestones and decisions using a version.

Validation Rules: Read-only screen; no edit or delete action exists here.

Business Rules (Normal Case): The platform lists the versions of a framework, compares any two versions attribute by attribute, and links each version to the milestones and published decisions that used it. Each decision stores the framework identifier and version at drafting time.

Business Rules (Abnormal Case): If a milestone is later pointed to another framework version, decisions already drafted keep their stored version, so traceability is not broken.

