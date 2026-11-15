# TRAIL — 2026-11-04 — Review 2 registration package: supervisor approval of v1.1

Session scope: correct the factual statement that registration form v1.1 was not approved.
Fact applied: the supervisor approved registration form **version 1.1 on 01/11/2026**.

## Completed work

| # | File | Location | Status |
| --- | --- | --- | --- |
| 1 | `FA26SE121_TRIASSESS_Capstone-Project-Register_v1.2_EN.docx` | §4 Other comments, version lineage | Done |
| 2 | `FA26SE121_TRIASSESS_Capstone-Project-Register_v1.2_EN.docx` | Record of Changes table, last row | Done |
| 3 | `review-2/SWP490_FA26SE121_R2_BM03.docx` | §1 Project Information, "Current registration version" | Done |
| 4 | `review-2/SWP490_FA26SE121_R2_BM03.docx` | §2 Changes, "Reason" cell of change row 1 | Done |
| 5 | repository hygiene (editor temp/backup files + `.gitignore`) | repo root | **NOT DONE — cannot be done from this session** |

### Change 1 — register §4 lineage
- Before: `Version 1.2 updates version 1.1 (14/10/2026), which updated approved version 1.0 (19/08/2026) after Review 1; the Context paragraph is unchanged. Version 1.1 was not approved by the supervisor, so version 1.2 is submitted as the proposed final version for Review 2. Attached: Functional Requirements v2.4, the Record of Changes (BM03) and an annex (Change Log, comment mapping, traceability, added FRs).`
- After: `Version 1.2 updates version 1.1 (14/10/2026), approved by the supervisor on 01/11/2026, which updated approved version 1.0 (19/08/2026) after Review 1; the Context paragraph is unchanged. Version 1.2 restates the committed MVP baseline to match Report 3 (SRS); it adds no requirement and removes none. Attached: Functional Requirements v2.4, the Record of Changes (BM03) and an annex (Change Log, comment mapping, traceability, added FRs).`

### Change 2 — register Record of Changes
- Before (1 row): `1.1, 1.2 | | | Supervisor | Pending supervisor review and approval. | `
- After (2 rows):
  - `1.1 | 01/11/2026 | | Supervisor | Approved by the supervisor. | `
  - `1.2 | | | Supervisor | Pending supervisor review and approval. | `

### Change 3 — BM03 §1
- Before: `1.1, dated 14/10/2026 (pending supervisor review and approval; last supervisor-approved version: 1.0, dated 19/08/2026)`
- After: `1.1, dated 14/10/2026, approved by the supervisor on 01/11/2026`

### Change 4 — BM03 §2 Reason
- Before: `findings from Iteration 1`
- After: `Findings from Iteration 1 - FR counts reconciled across Report 2 v1.3 and Report 3 during Iteration 1 (98 FRs in 12 modules). Restatement only: no requirement added, none removed, no change to committed scope.`

## Files modified
- `docs/FA26SE121_TRIASSESS_Capstone-Project-Register_v1.2_EN.docx`
- `docs/review-2/SWP490_FA26SE121_R2_BM03.docx`

No file created or deleted other than this trail file. No PDF exported (Giang exports from Word).

## Key decisions
1. **`<<APPROVAL_DATE>>` resolved to `01/11/2026`**, in the `dd/mm/yyyy` form used throughout both documents.
2. **Change 1 replaced the lineage sentences only, not the whole paragraph.** §4 is a single paragraph that also carries the page-count note, the risk list and the Program Manager confirmation. The replacement text supplied ends at the attachment list and carried no instruction to drop those sentences, so they were kept verbatim. Deleting them would have removed content outside the scope of the fix.
3. **The 1.2 row from change 2 kept its empty DATE, `A*/M/D` and REFERENCE cells**, as the instruction gave no values for them and v1.2 is not yet approved.
4. **The annex list was preserved verbatim** (`Change Log, comment mapping, traceability, added FRs`) per the placeholder instruction.
5. **The new table row was produced by deep-copying the existing row**, so cell widths, borders and run properties are identical; its `w14:paraId` values were re-stamped to stay unique.
6. Edits were made run-by-run on single-run paragraphs/cells, so no style, font or numbering was rewritten.

## Verification performed
- Both files round-tripped from disk after writing and are byte-identical to what was produced.
- ZIP integrity: clean. All XML parts parse (A: 11, B: 15).
- Full before/after structural diff: only the four intended changes appear; no other paragraph, table, row or cell differs.
- Pre-existing duplicate `w14:paraId` values in the register template (8) were present before the edit and were not added to.
- Protected content confirmed unchanged: project code `FA26SE121`, both project titles, register §3.2 b) MVP item, BM03 §1 `Version` = `1.0` and `Date` = `04/11/2026`, BM03 §3 "Decision at Review 2" still empty.

## Open items

### O1 — Change 5 could not be performed (blocked, needs Giang)
This session has no shell on the device (`device_bash` absent) and no delete capability, and only `docs/` is shared — the repository root and `.gitignore` are outside the shared folder. `git rm --cached`, the on-disk deletion and the `.gitignore` append must all be run manually:

```powershell
cd D:\Coding\01_Projects\School\tri-assess
git rm --cached '.\docs\.$TriAssess_Diagrams.drawio.dtmp' `
                '.\docs\.$TriAssess_Logical_ERD_ Diagrams.drawio.bkp' `
                '.\docs\.$TriAssess_Physical_ERD_ Diagrams.drawio.bkp' `
                '.\docs\.$TriAssesss_System_Architecture_Diagrams.drawio.bkp'
Remove-Item '.\docs\.$TriAssess_Diagrams.drawio.dtmp', `
            '.\docs\.$TriAssess_Logical_ERD_ Diagrams.drawio.bkp', `
            '.\docs\.$TriAssess_Physical_ERD_ Diagrams.drawio.bkp', `
            '.\docs\.$TriAssesss_System_Architecture_Diagrams.drawio.bkp'
@'

~$*
.$*.bkp
.$*.dtmp
'@ | Add-Content -Path .gitignore
```
All four files were confirmed present in `docs/`. If `git rm --cached` reports "did not match any files", they were never tracked — delete and ignore only.

### O2 — Report 2 v1.3 still states v1.1 is pending approval (reported, NOT fixed)
- `Report2_Project_Management_Plan_v1.3.md` line 123: "Registration form version 1.1 and the six requirements added after Review 1 are pending supervisor approval…"
- `Report2_Project_Management_Plan_v1.3.md` line 175, risk **R04**: "Registration form version 1.1 … are pending supervisor approval; a rejection changes the WBS and the use case diagram."

Both now contradict the approved fact. R04's probability/impact and mitigation are affected: the registration-form part of the risk has closed, while the four team-proposed requirements and the use case grouping rules may still be open. Both the `.md` and the `.docx` of Report 2 need the same edit, and Report 2 would need a version bump.

### O3 — Previous trail file's open item is now resolved
`review-2/TRAIL_2026-11-04_BM03.md` line 33 records "Baseline ambiguity: registration form v1.1 is still 'Pending supervisor review and approval'". The underlying question — whether reviewers treat v1.0 or v1.1 as the current form — is settled by the 01/11/2026 approval: v1.1 is the current approved form, so BM03 §2 correctly carries only the v1.1 → v1.2 change.

### O4 — BM03 §2 quotes the register's §3.2 b) with a small wording drift
BM03's "Proposed content" cell reads "…out of the 98 FRs in 12 modules specified in Report 3 (SRS)". The register's actual §3.2 b) text reads "…out of the 98 FRs in 12 modules **with acceptance criteria** specified in Report 3 (SRS)". Not touched — it changes no count and no scope, but the two should match if BM03 is read as a quotation.

### O5 — Orphan temp file
`.$TriAssess_Diagrams.drawio.dtmp` has no corresponding `TriAssess_Diagrams.drawio` in `docs/` — a leftover from a renamed or deleted diagram.

## Suggested next actions
1. Run the O1 commands and commit the four document/hygiene changes together.
2. Decide on Report 2: edit lines 123 and 175 and re-scope risk R04 to the items that genuinely remain open, then bump Report 2's version and update its Record of Changes.
3. Export both `.docx` files to PDF from Word (as planned) and re-generate `SWP490_FA26SE121_R2_Registration.pdf`, which was produced from the pre-fix register.
4. Optionally align the O4 wording so BM03 quotes §3.2 b) exactly.
