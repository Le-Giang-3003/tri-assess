# TriAssess — Khai báo Demo Workflow (WF-01 … WF-03)

| | |
| --- | --- |
| Nhóm | FA26SE121 · TriAssess |
| Mục đích | Khai báo workflow nghiệp vụ end-to-end demo trước hội đồng (form "Workflow demo", Hội đồng 1. · Nhóm GFA26SE12) |
| Ngày lập | 2026-12-12 |
| Nguồn tham chiếu | `Report3_Software_Requirement_Specification.docx` §3.8 (EVD/UC-04), §3.9 (OBS/UC-05), §3.12 (TRI/UC-07), §5.3 (messages), §5.5 (entity states, BR-17…BR-42); `Capstone_Huong-dan-chuan-bi-Review-va-Hoi-dong_v1.3.md` (Bảng đăng ký Demo Workflows); `SWP490_FA26SE121_R2_SelfReview.pdf` (D-01…D-05); `Report2_Project_Management_Plan_v1.5.docx` §2.2 |
| Khung đặc tả | `Workflow_La_Gi_Dinh_Nghia_Va_Dac_Ta.pdf` — W04 (7 thành phần), W05 (5 câu kiểm tra), W08 (3–7 bước), W09 (đặt tên), W10 (mẫu đặc tả), W14 (checklist) |

**Lưu ý về nguồn.** Bộ tài liệu đánh số `triassess-functional-requirements-*.md`, `triassess-business-rules-*.md`, `triassess-database-design-*.md` **không có trong project knowledge** tại thời điểm lập file này. Mọi ID `FR-*`, `BR-*`, `NFR-*`, `MSG-*`, tên trạng thái và tên bảng dưới đây lấy từ SRS (Report 3). Trước khi nộp, đối chiếu lại với bộ tài liệu gốc nếu nó đã được đưa vào project knowledge.

**Nhãn phát biểu.** (a) = bắt buộc bởi tài liệu trường · (b) = đã chốt trong tài liệu dự án · (c) = đề xuất của trợ lý, chưa chốt.

---

## Phần 1 — Nội dung điền vào form

Mỗi mục dưới đây khớp 1-1 với các trường của form. Copy nguyên khối theo từng trường.

---

### WF-01 · Nộp và niêm phong bộ minh chứng của nhóm

**Tên workflow**

```
Nộp và niêm phong bộ minh chứng của nhóm
```

**Mục tiêu nghiệp vụ / kết quả đầu ra**

```
Khóa vĩnh viễn bộ tài liệu đã gắn tag và commit được chấm của nhóm tại thời điểm LockAt, để AI, Analytics Engine và hội đồng cùng đánh giá trên MỘT bộ dữ liệu không thể thay đổi.
Kết quả quan sát được: SUBMISSION chuyển sang trạng thái Sealed và có SealedCommitSha; analytics snapshot và evidence dossier được sinh ra; từ thời điểm này hội đồng mới nhìn thấy bộ minh chứng, còn nhóm không sửa được nữa.
```

**Sự kiện bắt đầu (trigger)**

```
Student Leader tải tài liệu có tag lên cho một milestone. Nhánh niêm phong được kích hoạt bởi sự kiện thời gian: sealing job quét mỗi 5 phút và phát hiện LockAt (00:00 UTC+7 ngày hội đồng của nhóm) đã tới (FR-EVD-05, BR-18).
```

**Vai trò tham gia (actors)**

```
Student Leader (LDR); Supervisor (SUP — xem bản draft, BR-24); TriAssess sealing job (SYS); GitHub API
```

**Business rules / trạng thái quan trọng**

```
SUBMISSION: Draft -> Finalized -> Sealed (incomplete là CỜ của Sealed, không phải state riêng).
BR-17  version = max + 1 theo từng tag.
BR-18  LockAt = 00:00 UTC+7 ngày hội đồng; finalize/unfinalize tùy ý trước LockAt và chỉ khóa tài liệu; commit chỉ được chụp lúc niêm phong, không phải lúc Finalize.
BR-19  bộ đã Sealed không bao giờ đổi, kể cả khi dời lịch sang slot muộn hơn.
BR-24  Supervisor thấy bản draft; hội đồng chỉ thấy bộ đã Sealed.
BR-40  Internal observation của Supervisor thành read-only khi niêm phong.
NFR-07 pdf/docx/pptx/xlsx/md/zip, tối đa 50 MB, kiểm kiểu bằng file signature.
```

**Luồng chính (mỗi bước một dòng)**

```
1. Student Leader tải tài liệu kèm tag; hệ thống lưu SHA-256, gán version = max + 1 theo tag (FR-EVD-01, BR-17).
2. Student Leader bấm Finalize; hệ thống liệt kê bản mới nhất, cảnh báo các tag bắt buộc còn thiếu nhưng KHÔNG chặn (FR-EVD-04, MSG-EVD-03) -> Draft chuyển Finalized.
3. Student Leader bấm Unfinalize để nộp bổ sung trước LockAt; dấu thời gian finalize bị xóa và ghi audit (FR-EVD-08) -> quay về Draft.
4. Tới LockAt, sealing job quét mọi nhóm có lịch và tự finalize bộ còn Draft kèm cờ auto-finalized (FR-EVD-05).
5. Job chốt bản mới nhất của từng tag và lấy HEAD SHA nhánh mặc định qua GitHub App -> Finalized chuyển Sealed (BR-18).
6. Job kích hoạt analytics snapshot tại commit đã niêm phong và sinh evidence dossier; Internal observation chuyển read-only (BR-40).
7. Hội đồng mở bộ minh chứng và chỉ thấy bộ đã Sealed (BR-24).
```

**Nhánh lỗi / ngoại lệ sẽ demo**

```
- Upload / Finalize / Unfinalize SAU LockAt -> từ chối với MSG-EVD-01.
- Thiếu tag bắt buộc hoặc không nộp gì -> niêm phong incomplete, nhóm VẪN GIỮ slot, claim submission nhận quan sát Industry fail (FR-EVD-05).
- GitHub API lỗi lúc niêm phong -> vẫn niêm phong xong, không chặn (NFR-10).
- Job restart giữa chừng -> idempotent, chạy lại không niêm phong hai lần.
- File sai định dạng hoặc lớn hơn 50 MB -> MSG-EVD-02.
```

**Minh chứng (link diagram, test, traceability)**

```
Use case: UC-04 (SRS §3.8.1)
FR: FR-EVD-01, FR-EVD-02, FR-EVD-03, FR-EVD-04, FR-EVD-05, FR-EVD-08
BR: BR-17, BR-18, BR-19, BR-24, BR-40 | NFR: NFR-07, NFR-10
Activity diagram có swimlane: Report 4 — Figure [CONFIRM]
Code: SubmissionSealingService (background job)
Test: integration "sealing job including a restart"; "empty submission sealed as incomplete"; "upload vs unfinalize vs sealing job trên cùng một submission row" (Report 2 §2.2)
```

---

### WF-02 · Chấm phiên hội đồng theo cơ chế khóa phán quyết rồi mở bằng chứng công cụ

**Tên workflow**

```
Chấm phiên hội đồng theo cơ chế khóa phán quyết rồi mở bằng chứng công cụ
```

**Mục tiêu nghiệp vụ / kết quả đầu ra**

```
Buộc hội đồng ghi phán quyết của con người một cách độc lập TRƯỚC, chỉ sau khi khóa mới được xem bằng chứng Industry (analytics + AI); hệ thống giữ nguyên giá trị ban đầu để đo RQ2 (bằng chứng công cụ làm đổi phán quyết ở bao nhiêu claim và theo chiều nào).
Kết quả quan sát được: phiên ở trạng thái Completed; mỗi claim có một CLAIM_RESULT; mọi Conflict đã được giải quyết kèm ghi chú; initial value được lưu nguyên vẹn bên cạnh giá trị cuối.
```

**Sự kiện bắt đầu (trigger)**

```
Chair (ở Review 1 và Review 2: bất kỳ thành viên hội đồng nào của phiên) mở phiên chấm của một nhóm trên màn hình phiên hội đồng SCR-42.
```

**Vai trò tham gia (actors)**

```
Chair; Reviewer; Secretary (CNC); Supervisor (đã ghi Internal TRƯỚC khi niêm phong); AI Assessment Service và Analytics Engine (SYS)
```

**Business rules / trạng thái quan trọng**

```
REVIEW_SESSION: Scheduled -> InProgress -> Completed. Phiên Cancelled không mở được; phiên Completed không mở lại được.
CLAIM_OBSERVATION: Declared | Confirmed | Recorded | Unavailable.
CLAIM_RESULT: Pending -> SingleSource / Consistent / Conflict -> Resolved.
BR-31  blind-then-reveal trên cả ba đường (Industry observation, AI result và finding, analytics dashboard); chặn ở tầng query, KHÔNG phải ẩn ở UI.
BR-33  use case chỉ tính Completed khi demo pass; khi các nguồn đồng thuận thì External là giá trị cuối.
BR-41  chỉ item hội đồng thực sự kiểm mới làm đổi giá trị External.
BR-42  demo SHA khác commit đã niêm phong thì cảnh báo.
BR-34  AI tắt theo kỳ hoặc lỗi -> quan sát Unavailable, không phạt nhóm.
BR-08, BR-22  AI chỉ sinh bằng chứng, không bao giờ chấm điểm cá nhân.
```

**Luồng chính (mỗi bước một dòng)**

```
1. Chair mở phiên -> Scheduled chuyển InProgress; hệ thống kiểm tra bộ minh chứng đã Sealed và người mở đúng là thành viên hội đồng của phiên (UC-05).
2. Secretary/Reviewer ghi điểm danh, kết quả demo theo từng workflow và từng use case (gồm 3 use case bốc ngẫu nhiên) và defect theo mức Minor / LogicError / ShowStopper (FR-OBS-04, FR-OBS-05, FR-OBS-06).
3. Các thành viên ghi phán quyết External cho từng claim và viết biên bản đồng thời trên một màn hình, mỗi dòng gắn tác giả, đồng bộ trong 2 giây (FR-OBS-11, NFR-03).
4. Chair khóa phán quyết: hệ thống chụp lại initial value của mọi claim (FR-OBS-10, BR-31).
5. Cột Industry mới được API trả về; hệ thống tính CLAIM_RESULT từ ba trụ Internal / External / Industry (FR-TRI-01, FR-TRI-02).
6. Hội đồng đọc ma trận claim x nguồn, confirm hoặc dismiss từng AI finding, và giải quyết từng Conflict bằng final value kèm ghi chú (FR-AI-04, FR-TRI-03, FR-TRI-04).
7. Chair đóng phiên -> Completed; mọi chỉnh sửa sau đó vẫn giữ initial value và bắt buộc ghi chú.
```

**Nhánh lỗi / ngoại lệ sẽ demo**

```
- Gọi thẳng endpoint lấy bằng chứng Industry TRƯỚC khi khóa -> bị từ chối ở tầng query (BR-31). Đây là nhánh đáng demo nhất: nó chứng minh chặn ở server chứ không phải ẩn ở UI.
- AI trả JSON sai schema, timeout, hết quota, hoặc AI bị tắt theo kỳ -> run Failed, quan sát AI là Unavailable, claim vẫn tam giác hóa bằng hai trụ còn lại, nhóm không bị phạt (BR-34, FR-AI-02). Đây chính là trường hợp "mô hình trả kết quả không đúng" mà hướng dẫn Review 2 bắt buộc phải có trong danh sách demo.
- Demo SHA khác commit đã niêm phong -> cảnh báo MSG-OBS-01, phiên vẫn tiếp tục (BR-42).
- Hai thành viên sửa cùng một dòng biên bản -> lần sau bị từ chối và nạp lại nội dung hiện tại, không ghi đè im lặng (MSG-OBS-02).
- Đóng phiên khi chưa điểm danh hoặc chưa khóa phán quyết -> bị chặn.
```

**Minh chứng (link diagram, test, traceability)**

```
Use case: UC-05 (SRS §3.9.1, §3.9.2)
FR: FR-OBS-04, FR-OBS-05, FR-OBS-06, FR-OBS-07, FR-OBS-10, FR-OBS-11; FR-TRI-01..FR-TRI-04; FR-AI-01..FR-AI-04
BR: BR-31, BR-33, BR-34, BR-41, BR-42 | NFR: NFR-03
Activity diagram có swimlane: Report 4 — Figure 63 (council session / blind-then-reveal)
Test: integration "blind-then-reveal verified by calling the endpoints directly"; "concurrent minutes edits from several members"; bộ AI robustness (malformed / empty / timeout / provider unavailable / quota)
```

---

### WF-03 · Chốt, phê duyệt và công bố quyết định của milestone

**Tên workflow**

```
Chốt, phê duyệt và công bố quyết định của milestone
```

**Mục tiêu nghiệp vụ / kết quả đầu ra**

```
Biến kết quả claim thành một quyết định có chữ ký của ĐỦ thành viên hội đồng và công bố cho nhóm, với ràng buộc hội đồng không được chọn kết quả tốt hơn mức hệ thống đề xuất.
Kết quả quan sát được: MILESTONE_DECISION ở trạng thái Published; biên bản hoặc phiếu chỉnh sửa được sinh; action item được mở; nhóm và từng sinh viên thấy kết quả của mình, không thấy kết quả của sinh viên khác.
```

**Sự kiện bắt đầu (trigger)**

```
Sau khi phán quyết của phiên đã được khóa, một thành viên hội đồng mở tab Decision của phiên đó.
```

**Vai trò tham gia (actors)**

```
Chair; Reviewer; Secretary (CNC); Email/Notification Service; Student Leader và Student Member (bên nhận); Program Manager (được cảnh báo khi quá hạn công bố)
```

**Business rules / trạng thái quan trọng**

```
MILESTONE_DECISION: Draft -> PendingApproval -> Approved -> Published.
Outcome: Pass < PassWithRevisions < RetakeDefense2 < Redo.
BR-28  suggested outcome = ceiling xấu nhất trong các claim không đạt; hội đồng chỉ được chọn đúng mức đó hoặc xấu hơn kèm ghi chú, KHÔNG BAO GIỜ tốt hơn; chặn server-side.
BR-32  không gửi duyệt khi còn mandatory claim ở Pending hoặc Conflict (milestone binding); ở Review 1 và Review 2 chỉ là cảnh báo.
BR-35  outcome của sinh viên không bao giờ tốt hơn outcome của nhóm.
BR-09  Approved khi mọi thành viên duyệt.
BR-29  công bố trong khung giờ cấu hình, mặc định 48 giờ.
BR-23  sinh viên chỉ thấy quyết định sau khi công bố.
BR-27  Review 1 và Review 2 không sinh outcome; bản ghi quyết định để trống phần outcome.
BR-30  tới hạn chỉnh sửa còn mandatory action item chưa Verified -> effective outcome tự động thành Redo.
```

**Luồng chính (mỗi bước một dòng)**

```
1. Hệ thống tính suggested outcome cho nhóm và cho từng sinh viên, liệt kê các claim gây ra mức trần đó (FR-TRI-05, BR-28, BR-35).
2. Hội đồng soạn quyết định: nạp biên bản kèm tên tác giả từng dòng, chọn outcome nhóm và outcome từng sinh viên, hạn chỉnh sửa, action item Mandatory hoặc Recommended (FR-TRI-06, FR-TRI-07).
3. Gửi duyệt -> Draft chuyển PendingApproval; hệ thống chặn nếu còn mandatory claim ở Pending hoặc Conflict (BR-32, MSG-TRI-01).
4. Từng thành viên ký duyệt; đủ chữ ký -> Approved (FR-TRI-08, BR-09).
5. Công bố -> Published: sinh biên bản hoặc phiếu chỉnh sửa và thông báo nhóm; công bố quyết định Review 2 làm ĐÓNG BĂNG danh sách demo workflow (FR-TRI-09, FR-REG-09, BR-26).
6. Student Leader và Student Member xem quyết định, claim result, action item và kết quả của chính mình (FR-RPT-03, BR-23).
```

**Nhánh lỗi / ngoại lệ sẽ demo**

```
- Chọn outcome TỐT HƠN mức đề xuất -> chặn server-side với MSG-TRI-02; demo bằng cách gọi API trực tiếp, không qua UI.
- Chọn outcome xấu hơn mà không ghi chú -> bị chặn (MSG-TRI-03).
- Một thành viên từ chối kèm bình luận -> XÓA TOÀN BỘ chữ ký, quyết định quay về Draft.
- PassWithRevisions mà thiếu hạn chỉnh sửa hoặc thiếu ít nhất một mandatory item -> không gửi duyệt được.
- Quá khung giờ công bố -> cảnh báo Program Manager (BR-29).
- Tới hạn chỉnh sửa còn mandatory action item chưa Verified -> effective outcome TỰ ĐỘNG thành Redo cho nhóm và mọi sinh viên (BR-30, FR-TRI-10).
```

**Minh chứng (link diagram, test, traceability)**

```
Use case: UC-07 (SRS §3.12.2)
FR: FR-TRI-05, FR-TRI-06, FR-TRI-07, FR-TRI-08, FR-TRI-09, FR-TRI-10; FR-RPT-03; FR-REG-09
BR: BR-09, BR-23, BR-26, BR-27, BR-28, BR-29, BR-30, BR-32, BR-35
MSG: MSG-TRI-01, MSG-TRI-02, MSG-TRI-03
Activity diagram có swimlane: Report 4 — Figure 64 (decision / approval / publication)
Test: integration "outcome ceiling enforcement"; "automatic Redo when a mandatory action item is not verified by its due date"
```

---

## Phần 2 — Bảng đặc tả theo mẫu W10

| Trường | WF-01 | WF-02 | WF-03 |
| --- | --- | --- | --- |
| Mã & tên | WF-01 · Nộp và niêm phong bộ minh chứng của nhóm | WF-02 · Chấm phiên hội đồng theo cơ chế khóa phán quyết rồi mở bằng chứng công cụ | WF-03 · Chốt, phê duyệt và công bố quyết định của milestone |
| Actor | LDR, SUP, SYS, GitHub API | Chair, Reviewer, Secretary, SUP, SYS (AI + Analytics) | Chair, Reviewer, Secretary, Email Service, LDR, MEM, PM |
| Trigger | LDR tải tài liệu; sealing job tới LockAt | Chair mở phiên trên SCR-42 | Thành viên hội đồng mở tab Decision sau khi khóa phán quyết |
| Precondition | Nhóm đã có lịch; milestone ở trạng thái Submission; repository đã đăng ký (FR-EVD-07) | Bộ minh chứng đã Sealed; người mở là thành viên hội đồng của phiên | Phán quyết của phiên đã khóa; không còn mandatory claim Pending/Conflict (BR-32) |
| Bước & quyết định | 7 bước; quyết định: đủ tag bắt buộc hay không (BR-18, MSG-EVD-03) | 7 bước; quyết định: đã khóa phán quyết hay chưa (BR-31); claim Consistent hay Conflict | 6 bước; quyết định: outcome có tốt hơn đề xuất không (BR-28); đủ chữ ký chưa (BR-09) |
| Kết quả | SUBMISSION = Sealed, có SealedCommitSha, dossier + snapshot | REVIEW_SESSION = Completed, CLAIM_RESULT đủ cho mọi claim, initial value được giữ | MILESTONE_DECISION = Published, action item mở, nhóm nhận kết quả |
| Exception | sau LockAt, incomplete seal, GitHub lỗi, job restart, file sai | gọi API trước reveal, AI fail, SHA lệch, đụng dòng biên bản, đóng phiên thiếu điều kiện | outcome tốt hơn đề xuất, thiếu ghi chú, từ chối xóa chữ ký, trễ 48h, BR-30 Redo |
| Truy vết | UC-04 · FR-EVD-01..05, 08 · BR-17..19, 24, 40 | UC-05 · FR-OBS-04..07, 10, 11 · FR-TRI-01..04 · FR-AI-01..04 · BR-31, 33, 34, 41, 42 | UC-07 · FR-TRI-05..10 · FR-RPT-03 · BR-09, 23, 26..30, 32, 35 |

### State machine chạm tới

| Workflow | Entity | Chuyển trạng thái |
| --- | --- | --- |
| WF-01 | SUBMISSION | Draft -> Finalized -> Sealed (cờ incomplete) |
| WF-02 | REVIEW_SESSION | Scheduled -> InProgress -> Completed |
| WF-02 | CLAIM_OBSERVATION | Declared / Confirmed / Recorded / Unavailable |
| WF-02 | CLAIM_RESULT | Pending -> SingleSource / Consistent / Conflict -> Resolved |
| WF-02 | AI_RUN, AI_FINDING | Queued -> Running -> Succeeded / Failed; Open -> Confirmed / Dismissed |
| WF-03 | MILESTONE_DECISION | Draft -> PendingApproval -> Approved -> Published |
| WF-03 | ACTION_ITEM | Open -> Submitted -> Verified / Rejected |
| WF-03 | Outcome | Pass / PassWithRevisions / RetakeDefense2 / Redo |

### Checklist W14

| Mục | WF-01 | WF-02 | WF-03 |
| --- | --- | --- | --- |
| Đạt 5/5 câu kiểm tra W05 | đạt | đạt | đạt |
| Tên theo mẫu động từ + đối tượng | đạt | đạt | đạt |
| 3–7 bước | 7 | 7 | 6 |
| Có ít nhất một exception | 5 nhánh | 5 nhánh | 6 nhánh |
| Điểm quyết định ghi mã BR | đạt | đạt | đạt |
| Postcondition khớp state machine | đạt | đạt | đạt |
| Mỗi nhánh rẽ có test case | đạt | đạt | đạt |
| WF trong demo trùng WF đã thiết kế | **xem rủi ro 2** | **xem rủi ro 2** | **xem rủi ro 2** |

### Thời lượng demo đề xuất (c)

| WF | Thời lượng | Rút gọn nếu hội đồng yêu cầu |
| --- | --- | --- |
| WF-01 | 4 phút | Có — cắt bước 3 (unfinalize) |
| WF-02 | 7 phút | Không — là workflow lõi |
| WF-03 | 5 phút | Có — cắt bước 6 (view của sinh viên) |
| **Tổng** | **16 phút** | Nằm trong khoảng 12–18 phút mà hướng dẫn yêu cầu (a) |

---

## Phần 3 — Bốn điểm phải xử lý trước khi bấm Nộp khai báo

### 1. Ba workflow là mức tối thiểu của form, nhưng mâu thuẫn với chính BR-26 của nhóm

`BR-26` (b) quy định nhóm đăng ký **4–7** demo workflow, phủ **mọi main actor**, có ít nhất một nhánh ngoại lệ. Nộp đúng 3 thì hội đồng sẽ hỏi ngay: "sản phẩm của em bắt buộc 4–7, sao em khai 3?". Ba workflow trên **không phủ Program Manager** — một main actor lớn (lập lịch, hình thành hội đồng, chuyển Council 2).

Đề xuất (c): thêm **WF-04 · Lập lịch và công bố lịch hội đồng** — `FR-SCH-03`…`FR-SCH-10`, milestone `SlotRegistration -> Scheduling -> Submission`, ngoại lệ: run bất khả thi nêu đúng ràng buộc chặn; supervisor không được ngồi hội đồng nhóm mình (`BR-02`).

Nếu muốn đủ 5: **WF-05 · Phản hồi và nghiệm thu action item** (`FR-TRI-11`, `FR-TRI-12`, `BR-30`, Figure 65) — nhưng nhánh `BR-30` đã nằm trong WF-03, thêm WF-05 sẽ trùng.

### 2. Rủi ro lớn nhất: hai trong ba workflow này chưa có code (tại thời điểm Review 2)

Self-review Review 2 ghi:

| ID | Nội dung |
| --- | --- |
| D-02 | Figure 63 (council session / blind-then-reveal), Figure 64 (decision / approval / publication), Figure 65 (revision / follow-up) **không có code tương ứng**; chưa có `ObservationsController` và `TriangulationController`; Figure 60 mới implement một phần |
| D-03 | Chưa có SignalR hub trong `backend/src`; frontend khai báo `@microsoft/signalr` nhưng không dùng `HubConnection` -> biên bản đồng thời 2 giây của WF-02 chưa chạy được |
| D-05 | `SubmissionSealingService` là background job duy nhất đã có |
| D-01 | Thiếu 17/70 bảng, trong đó có `ClaimResults`, `MilestoneDecisions`, `DecisionApprovals`, `ActionItems` — tức là WF-03 chưa có schema |

Nghĩa là tính tới Review 2, **chỉ WF-01 demo được**. WF-02 và WF-03 nằm ở TP4 (tuần 9–11). Checklist W14 cảnh báo đúng chỗ này: "Demo khác workflow đã thiết kế -> mất tính truy vết".

**Hành động:** xác nhận trạng thái OBS/TRI hiện tại trước khi nộp. Nếu TP4 chưa xong, cân nhắc thay WF-03 bằng một workflow đã có code và dời WF-03 vào lần cập nhật trước Hội đồng 1.1 (`BR-26` cho phép đổi khi có ý kiến GVHD/GV phản biện, ghi vào biên bản họp tuần).

### 3. Số figure của activity diagram WF-01 còn để `[CONFIRM]`

Figure 63/64/65 là số lấy từ self-review. Figure của luồng submission/sealing chưa được đối chiếu trong Report 4 — phải mở Report 4 §3 và điền trước khi nộp.

### 4. Mỗi workflow phải đủ chuỗi truy vết 5 mắt xích

Hướng dẫn Review & Hội đồng yêu cầu (a): một workflow <-> một Activity Diagram có swimlane trong Report 4 <-> nhóm test case trong Report 5 <-> một mục trong User Manual (Report 6) <-> một slide demo ở Hội đồng 1.1.

Self-review D-06 ghi **User Manual và Software Test Document đang thiếu**. Hai mắt xích cuối của cả ba workflow hiện chưa tồn tại — đây là thứ hội đồng sẽ hỏi ngay nếu nhóm khai báo workflow mà không có test case và mục user manual tương ứng.

---

## Open items

| # | Việc | Phụ thuộc |
| --- | --- | --- |
| 1 | Chốt có thêm WF-04 (lập lịch) để phủ Program Manager và thỏa `BR-26` 4–7 workflow hay không | Quyết định của nhóm |
| 2 | Xác nhận trạng thái implement thực tế của module OBS và TRI tính tới hôm nay | Source code |
| 3 | Điền số figure activity diagram của WF-01 | Report 4 §3 |
| 4 | Đối chiếu lại toàn bộ ID với bộ tài liệu `triassess-*.md` khi bộ này được đưa vào project knowledge | Project knowledge |
| 5 | Lập test case (Report 5) và mục User Manual (Report 6) cho từng workflow — hiện cả hai tài liệu đều thiếu (D-06) | TP6 |
