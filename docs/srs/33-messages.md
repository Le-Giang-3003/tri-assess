# SRS §5.3 — Application Messages (MSG-*)

*Nguồn: trích nguyên văn từ `Report3_Software_Requirement_Specification.docx`, Record of Changes 29/10/2026 (tài liệu không ghi số phiên bản bên trong). Không dịch, không diễn giải. Nếu lệch so với SRS thì SRS đúng.*

#### 5.3 Application Messages List

| # | Message code | Message Type | Context | Content |
|---|---|---|---|---|
| 1 | MSG-AUTH-01 | Inline (Error) | Email not provisioned | Account has not been granted access. |
| 2 | MSG-AUTH-02 | Inline (Error) | Wrong email or password | Email or password is incorrect. |
| 3 | MSG-AUTH-03 | Inline (Error) | Account temporarily locked | Too many failed attempts. Please try again in 15 minutes. |
| 4 | MSG-USR-01 | Modal | Notice not acknowledged | Please acknowledge the data-processing notice to continue. |
| 5 | MSG-USR-02 | Toast (Error) | Last active Administrator | At least one active Administrator must remain. |
| 6 | MSG-ACD-01 | Toast (Error) | Clone into a term that has milestones | The target term already has milestones. Choose a term without milestones. |
| 7 | MSG-SCH-01 | Toast (Error) | Invalid team slot registration | You must select exactly the required number of slots for the team. |
| 8 | MSG-EVD-01 | Toast (Error) | Action after LockAt | Action denied. The submission has passed LockAt and is sealed. |
| 9 | MSG-EVD-02 | Toast (Error) | Invalid file | Upload failed: only pdf, docx, pptx, xlsx, md and zip files up to 50 MB are supported. |
| 10 | MSG-EVD-03 | Inline (Warning) | Required documents missing at finalize | Some required documents are missing. The evidence set will be sealed as incomplete if they are not uploaded before LockAt. |
| 11 | MSG-REG-01 | Toast (Error) | Baseline deadline passed | The baseline deadline has passed. Please justify changes through action items. |
| 12 | MSG-OBS-01 | Alert (Warning) | Demo SHA differs from sealed commit | Warning: the demo SHA does not match the sealed repository commit. |
| 13 | MSG-OBS-02 | Toast (Warning) | Minute line edited by another member | This line was changed by another member. The latest content has been loaded. |
| 14 | MSG-TRI-01 | Inline (Warning) | Pending or conflicting claims | Cannot submit for approval while mandatory claims are Pending or in Conflict. |
| 15 | MSG-TRI-02 | Inline (Error) | Outcome better than suggested | Invalid outcome. You cannot select an outcome better than the suggested ceiling. |
| 16 | MSG-TRI-03 | Inline (Error) | Worse outcome without note | You must provide a justification note when selecting an outcome worse than suggested. |
| 17 | MSG-TRI-04 | Inline (Error) | Scoring not available | Scoring is available only at defense milestones after the judgments are locked. |
| 18 | MSG-TRI-05 | Inline (Warning) | Incomplete score matrix | Cannot submit for approval: every council member must score every component. |
| 19 | MSG-AI-01 | Toast (Warning) | AI unavailable or failed | AI is disabled or the run failed. Triangulation continues with the remaining sources. |

