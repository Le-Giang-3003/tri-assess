# SRS §5.2 — Common Requirements

*Nguồn: trích nguyên văn từ `Report3_Software_Requirement_Specification.docx`, Record of Changes 29/10/2026 (tài liệu không ghi số phiên bản bên trong). Không dịch, không diễn giải. Nếu lệch so với SRS thì SRS đúng.*

#### 5.2 Common Requirements

Data deletion: no hard delete of assessment data; records are deactivated or soft-deleted to preserve history.

Time zone: timestamps are stored in UTC and displayed in UTC+7.

Audit trail: every change to a business table is captured by the persistence interceptor and written to the audit log (NFR-13).

Identifiers: every business entity has a unique business key in addition to its technical key; requirement, rule and use case codes are never reused.

Password policy: at least 10 characters with letters and digits; 5 failed attempts lock the account for 15 minutes (NFR-06).

Session management: access tokens expire after 15 minutes; refresh tokens after 7 days, with rotation and chain revocation (FR-AUTH-02).

File uploads: pdf, docx, pptx, xlsx, md and zip, at most 50 MB, type checked by file signature, never served from the web root, SHA-256 recorded and checked on download (NFR-07, NFR-12).

Data export: milestone summary (FR-RPT-02), traceability matrix (FR-REG-10), permission report (FR-USR-06), score sheet (FR-TRI-09) and anonymised research dataset (FR-RPT-05).

Configuration as data: thresholds, ceilings, slot times, weights, council composition and milestones are never hard-coded (NFR-21).

API design: list and read operations share common query patterns; create, update and delete operations are explicit business commands; concurrent edits of observations and decisions are detected and never silently overwritten.

