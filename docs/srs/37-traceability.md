# SRS §5.6 — Requirements Traceability (UC → FR)

*Nguồn: trích nguyên văn từ `Report3_Software_Requirement_Specification.docx`, Record of Changes 29/10/2026 (tài liệu không ghi số phiên bản bên trong). Không dịch, không diễn giải. Nếu lệch so với SRS thì SRS đúng.*

#### 5.6 Requirements Traceability

Every use case is realised by at least one function, and 90 of the 98 functions belong to a use case. The other eight are not drawn as use cases: three technical functions (FR-AUTH-02 token mechanism, FR-FWK-06 seeder, FR-RPT-04 cross-cutting notifications) and five background functions of platform modules (FR-EVD-05, FR-TRI-01, FR-TRI-10, FR-ANL-02, FR-ANL-04); the scheduled part of FR-ANL-01 also runs in the background. FR-TRI-02 and FR-OBS-09 are computation steps inside other use cases.

| Use Case | Name | Functions (FR-) |
|---|---|---|
| UC-D01 | Sign in and manage account | AUTH-01, AUTH-03 to AUTH-06; USR-04, USR-05 |
| UC-D02 | Manage users and roles | USR-01, USR-03, USR-06 |
| UC-D03 | Configure system settings | USR-02, USR-05; AI-05; EVD-06; SCH-01 |
| UC-D04 | Manage assessment frameworks | FWK-01 to FWK-05, FWK-07 |
| UC-D05 | Import lecturers and teams | ACD-02, ACD-03, ACD-06 |
| UC-D06 | Configure term and milestone chain | ACD-01, ACD-04, ACD-07, ACD-08, ACD-09 |
| UC-D07 | Manage rooms | SCH-08 |
| UC-D08 | Register availability | SCH-03, SCH-04 |
| UC-D09 | Generate and apply schedule | SCH-02, SCH-05, SCH-06, SCH-09, SCH-10 |
| UC-D10 | Adjust schedule manually | SCH-07, SCH-12, SCH-13 |
| UC-D11 | View own schedule | SCH-11 |
| UC-D12 | Prepare and submit registration version | REG-02, REG-03 |
| UC-D13 | Review registration versions and baseline | REG-01, REG-04, REG-05 |
| UC-D14 | Maintain team declarations | ACD-05; REG-06, REG-08, REG-09; OBS-02 |
| UC-D15 | Manage team evidence | EVD-01, EVD-04, EVD-07, EVD-08 |
| UC-D17 | Record Internal assessment | REG-07; OBS-01, OBS-03 (OBS-09 inside) |
| UC-D18 | Monitor supervised teams | REG-10; EVD-02, EVD-03; ANL-01 (on demand), ANL-03; TRI-03 |
| UC-D19 | View team progress | REG-10; EVD-02, EVD-03; ANL-03 |
| UC-D20 | Monitor progress and export reports | RPT-01, RPT-02, RPT-05; ANL-01 (on demand), ANL-03; TRI-03 |
| UC-D21 | Run AI checks | AI-01 to AI-04 |
| UC-D23 | Review evidence dossier | EVD-02, EVD-03 (sealed only); OBS-08; REG-10 |
| UC-D24 | Conduct council session | OBS-10, OBS-11; TRI-02 (inside) |
| UC-D25 | Record council observations | OBS-04 to OBS-07 |
| UC-D26 | Resolve claim conflicts | TRI-03, TRI-04 (TRI-02 inside) |
| UC-D27 | Decide and publish outcome | TRI-05 to TRI-09, TRI-13; REG-09 |
| UC-D28 | View published results | RPT-03 |
| UC-D29 | Respond to action items | TRI-11 |
| UC-D30 | Verify action item responses | TRI-12 |
| UC-D31 | Transfer failed items to Council 2 | TRI-14 |

