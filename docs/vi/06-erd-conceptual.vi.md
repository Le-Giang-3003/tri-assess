# TriAssess — ERD mức khái niệm, 48 entity và trạng thái (digest)

| | |
| --- | --- |
| Nguồn | `../srs/06-erd-conceptual.md` |
| Phiên bản nguồn | — (tài liệu không ghi số phiên bản bên trong) |
| Đồng bộ với | `06-erd-conceptual.md` · sha256 `f63e46ea65b52c9f14a41675e1a904dfb86edd0870f2ac8a9ce24b6e5e22f25d` |

> **Bản tóm tắt tiếng Việt — KHÔNG phải căn cứ.** Nguồn tiếng Anh thắng khi lệch. Nguồn đổi một byte thì `check-sync.sh` báo đỏ và digest này phải viết lại.

## Mức của mô hình

ERD trong SRS ở **mức khái niệm**: entity đặt tên bằng ngôn ngữ nghiệp vụ, quan hệ có tên và bội số, **chỉ liệt kê thuộc tính định danh**. Thuộc tính chi tiết, khoá ngoại, kiểu dữ liệu và bảng kỹ thuật (log, token, session, settings, import batch, generated report) để cho mức logical/physical ở **Report 4**. Mô hình vẽ thành **năm cụm**; một entity xuất hiện ở nhiều cụm vẫn là **cùng một entity**.

## Năm cụm

| Cụm | Nội dung | Quan hệ xương sống |
| --- | --- | --- |
| 1 — Identity & Academic Setup | USER, ACCOUNT_ROLE, STUDENT, LECTURER, TERM, TEAM, MILESTONE, OGA_COMPONENT | TERM chứa 0..\* TEAM, định nghĩa chuỗi 0..\* MILESTONE; TEAM có 1..\* STUDENT thành viên và **đúng 1** leader, được 1..\* LECTURER hướng dẫn |
| 2 — Scope & Assessment Framework | REGISTRATION_VERSION, FEATURE, CHANGE_RECORD, USE_CASE, DEMO_WORKFLOW, ASSESSMENT_FRAMEWORK, REQUIRED_DOCUMENT, CLAIM, CLAIM_SOURCE, STANDARD_REF, SCORE_COMPONENT | FEATURE hiện thực bởi 0..\* USE_CASE; USE_CASE ↔ DEMO_WORKFLOW **nhiều–nhiều**; FRAMEWORK định nghĩa 1..\* CLAIM và 0..\* SCORE_COMPONENT; CLAIM được 1..\* CLAIM_SOURCE kiểm |
| 3 — Scheduling & Session | TIME_SLOT, AVAILABILITY, COUNCIL, COUNCIL_SLOT, ROOM, REVIEW_SESSION, MINUTE_ENTRY | COUNCIL_SLOT xếp 1..\* REVIEW_SESSION, nằm trong 0..1 ROOM; REVIEW_SESSION được 0..\* MINUTE_ENTRY ghi biên bản |
| 4 — Evidence & Observations | SUBMISSION, ARTIFACT, REPOSITORY, COMMIT, PULL_REQUEST, ANALYTICS_SNAPSHOT, METRIC, METRIC_VALUE, AI_RUN, AI_CLAIM_RESULT, AI_FINDING, CLAIM_OBSERVATION, CONTRIBUTION_DECLARATION, OGA_SCORE, DEMO_ISSUE, ATTENDANCE | SUBMISSION chứa 1..\* ARTIFACT, được đo bởi 0..\* ANALYTICS_SNAPSHOT và phân tích bởi 0..\* AI_RUN; **TEAM và STUDENT đều là chủ thể** của CLAIM_OBSERVATION |
| 5 — Triangulation, Decision & Score | CLAIM_RESULT, MILESTONE_DECISION, DECISION_APPROVAL, STUDENT_OUTCOME, ACTION_ITEM, DEFENSE_SCORE, CARRY_OVER | 1..\* CLAIM_OBSERVATION gộp thành **đúng 1** CLAIM_RESULT; 1..\* DEFENSE_SCORE gộp thành **đúng 1** STUDENT_OUTCOME; MILESTONE_DECISION mang 0..\* CARRY_OVER sang mốc sau |

## 48 entity — những định danh và luật dễ quên

| Entity | Định danh | Luật phải nhớ |
| --- | --- | --- |
| USER | email | **Không giữ dữ liệu nghiệp vụ** |
| STUDENT · LECTURER | mã sinh viên · mã giảng viên | Một–một với USER |
| MILESTONE | kỳ + thứ tự | **Loại mốc** quyết định đánh giá cái gì và có sinh kết luận không |
| OGA_COMPONENT | kỳ + mã thành phần | Trọng số và **sàn** lấy từ syllabus |
| REGISTRATION_VERSION | nhóm + phiên bản | **Bản 1.0 bất biến**; **một** bản là baseline |
| CHANGE_RECORD | phiên bản + số dòng | Added / Modified / Deleted, **nối với một action item** |
| DEMO_WORKFLOW | nhóm + mã workflow | **4–7 workflow**, đóng băng sau Review 2 |
| ASSESSMENT_FRAMEWORK | mã khung + phiên bản | **Bất biến**; nhiều mốc của nhiều kỳ dùng chung một bản; **mốc Council 2 không có khung riêng** |
| CLAIM | khung + mã nhận định | Kiểu giá trị, toán tử, ngưỡng, dung sai, **phạm vi hệ quả**, **mức trần** |
| CLAIM_SOURCE | nhận định + nguồn | Ghi tay hay dẫn xuất, check key, ngưỡng quy đổi mức |
| SCORE_COMPONENT | khung + mã thành phần | Tên, điểm tối đa, trọng số, phạm vi chấm, **sàn** |
| ROOM | mã phòng | **Vô hiệu hoá, không bao giờ xoá** |
| REVIEW_SESSION | council slot + nhóm | Giữ **thời điểm khoá đánh giá**, demo SHA, lý do huỷ |
| MINUTE_ENTRY | buổi + thứ tự | Gắn với tác giả; **nhiều thành viên viết cùng lúc** |
| SUBMISSION | nhóm + mốc | Giữ **commit được đánh giá** |
| ARTIFACT | bộ nộp + tag + phiên bản | Có **SHA-256** |
| COMMIT · PULL_REQUEST | repository + SHA / số | **Quy về sinh viên qua GitHub username** |
| ANALYTICS_SNAPSHOT | bộ nộp + thời điểm | Ghi kèm **phiên bản công cụ** |
| METRIC | metric key | Công thức, đơn vị, **hướng tốt**, nhận định nó nuôi |
| AI_RUN | bộ nộp + model + phiên bản prompt | Ghi model, tokens, chi phí |
| AI_CLAIM_RESULT | lượt chạy + nhận định | Bắt buộc **ít nhất một vị trí minh chứng** |
| CLAIM_OBSERVATION | nhóm/sinh viên + mốc + nhận định + nguồn | **Giữ lại giá trị ban đầu** |
| CONTRIBUTION_DECLARATION | nhóm + mốc + sinh viên | Các phần **cộng đủ 100** |
| CLAIM_RESULT | nhóm/sinh viên + mốc + nhận định | Trạng thái đồng thuận, giá trị cuối, kết luận, **mức trần** |
| MILESTONE_DECISION | nhóm + mốc | Giữ **phiên bản khung đã dùng** và hạn sửa |
| DECISION_APPROVAL | quyết định + thành viên | **Mọi chữ ký bị xoá khi từ chối hoặc sửa** |
| STUDENT_OUTCOME | quyết định + sinh viên | **Không bao giờ tốt hơn kết luận của nhóm** |
| DEFENSE_SCORE | buổi + người chấm + sinh viên + thành phần | Một thành viên chấm một sinh viên một thành phần |
| CARRY_OVER | mốc đích + nhóm + quyết định nguồn + hạng mục | Mang theo **chuỗi minh chứng** |

## Trạng thái entity — mỗi chuyển trạng thái có một FR làm chủ

| Entity | Các trạng thái | FR làm chủ |
| --- | --- | --- |
| MILESTONE | Draft · SlotRegistration · Scheduling · Submission · Reviewing · Closed | `FR-ACD-08`; **Scheduling → Submission do `FR-SCH-10`** (công bố lịch) |
| ASSESSMENT_FRAMEWORK | Draft · Published · Archived | `FR-FWK-04`, `FR-FWK-05` |
| REGISTRATION_VERSION | Draft · Submitted · Approved · Baseline | `FR-REG-02`…`05` |
| SUBMISSION | Draft · Finalized · Sealed | `FR-EVD-04`, `05`, `08` — **niêm phong thiếu là một CỜ của Sealed, không phải một trạng thái** |
| REVIEW_SESSION | Scheduled · InProgress · Completed · Cancelled | `FR-OBS-10` (mở, khoá, đóng); `FR-SCH-12` (huỷ) |
| CLAIM_OBSERVATION | Declared · Confirmed · Recorded · Unavailable | `FR-OBS-01`…`07`; `FR-TRI-01`; `BR-34` |
| CLAIM_RESULT | Pending · SingleSource · Consistent · Conflict · Resolved | `FR-TRI-02`, `FR-TRI-04` |
| AI_RUN | Queued · Running · Succeeded · Failed | `FR-AI-01`, `FR-AI-02` |
| AI_FINDING | Open · Confirmed · Dismissed | `FR-AI-03`, `FR-AI-04` |
| MILESTONE_DECISION | Draft · PendingApproval · Approved · Published | `FR-TRI-06`, `08`, `09` |
| ACTION_ITEM | Open · Submitted · Verified · Rejected | `FR-TRI-07`, `11`, `12` |
| USE_CASE (trạng thái của nhóm) | NotStarted · InProgress · Completed · Dropped | `FR-REG-06`; `BR-33` |
| MILESTONE_DECISION (kết quả theo dõi sau) | Completed · Failed | `FR-TRI-10` |
| Outcome (nhóm, sinh viên, hiệu lực) | Pass · PassWithRevisions · RetakeDefense2 · Redo | `FR-TRI-05`, `06`; `BR-28` |
| CARRY_OVER | Pending · Scheduled · Resolved · Failed | `FR-TRI-14` |

## Quy ước mã và viết tắt

§3.2–3.13 đặc tả **98 function** trong **12 module**: **85 Must · 12 Should · 1 Could**. Mã function là **vĩnh viễn**; function bị bỏ được đánh dấu *deprecated* và **mã không bao giờ dùng lại**.

Viết tắt actor: `ADM` Administrator · `PM` Program Manager · `LEC` Lecturer · `SUP` Supervisor · `REV` Reviewer · `CHR` Chair · `SEC` Secretary · `CNC` thành viên hội đồng bất kỳ của buổi · `LDR` Student Leader · `MEM` Student Member · `SYS` module nền tảng · `All` người dùng đã đăng nhập bất kỳ.
