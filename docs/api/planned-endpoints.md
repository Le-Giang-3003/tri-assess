# Endpoint dự kiến — chưa hiện thực

> **⚠ Đây KHÔNG phải hợp đồng cho frontend.** Đây là danh sách endpoint *dự kiến* ở mức signature
> (method, path, quyền, FR, ràng buộc chính), chuyển nguyên từ `triassess-api-v1.0.md` bản 1.5 để backend
> lên kế hoạch. Hình dạng có thể đổi khi hiện thực. Dấu ⚠ = còn phụ thuộc việc chưa chốt với GVHD (SRS §5.3).
>
> **Khi hiện thực một module:** viết file `<module>.md` theo [\_template.md](_template.md) **từ code**, rồi
> **xoá** phần của module đó khỏi file này. Ký hiệu quyền ở đây theo bản cũ: `+supervisor(team)`,
> `+council(session)`, `+chair(session)`, `+member(team)`, `+judgment-locked` (phải là GVHD / thành viên hội
> đồng / Chair / thành viên nhóm; lượt đã khoá đánh giá).

## USR — hai function lùi lại

| Function | Endpoint dự kiến | Làm khi |
| --- | --- | --- |
| `FR-USR-02` cấu hình (`Should`) | `GET /settings` · `GET /settings/{key}` · `PUT /settings/{key}` | Module AI — khi biết đủ khoá (`ai.model`, `ai.round_token_budget`) |
| `FR-USR-06` báo cáo phân quyền | `POST /reports/permission` · `GET /reports/permission/{id}` · `GET /reports/permission/{id}/file`; PM xem mục xung đột ở màn hình xếp lịch | Sau module ACD và SCH |

**Endpoint đã bỏ so với API 1.3** — frontend **không** dựng: `PATCH /users/{id}` (hồ sơ chỉ đến từ import) · `PUT /users/{id}/roles` thay cả tập (thay bằng cấp/thu hồi từng role, usr.md) · `PUT /privacy-notice` (thay bằng `/privacy-notice/versions`, usr.md). Và như trước: `POST /users`, `DELETE /users/{id}`, sửa email, mọi endpoint ghi vào audit log hay token.

## REG — Phạm vi và truy vết (10 function)

| Method | Path | Auth | FR | Pri | Ghi chú |
| --- | --- | --- | --- | --- | --- |
| `POST` | `/teams/{id}/registration-versions/v1` | `ProgramManager` \| `Lecturer +supervisor(team)` | `FR-REG-01` | Must | Tạo thẳng ở `Approved`; **không bao giờ sửa được** (`BR-25`) |
| `GET` | `/teams/{id}/registration-versions` | `+member(team)` \| `+supervisor(team)` \| `ProgramManager` | `FR-REG-01`…`05` | Must | |
| `POST` | `/teams/{id}/registration-versions` | `Student +leader(team)` | `FR-REG-02` | Must | Chép tính năng từ bản trước; **chặn khi đã có baseline** |
| `PATCH` | `/registration-versions/{id}` | `Student +leader(team)` | `FR-REG-02` | Must | Chỉ khi `Draft`; mỗi dòng Record of Changes là A/M/D **gắn với một action item** |
| `POST` | `/registration-versions/{id}/submit` | `Student +leader(team)` | `FR-REG-03` | Must | `multipart`; **bắt buộc có file**, lưu SHA-256 (`NFR-12`) |
| `POST` | `/registration-versions/{id}/approve` · `/return` | `Lecturer +supervisor(team)` | `FR-REG-04` | Must | Trả lại **bắt buộc có nhận xét** |
| `POST` | `/registration-versions/{id}/baseline` | `Lecturer +supervisor(team)` | `FR-REG-05` | Must | Chỉ **trước** `BaselineDeadline`; mỗi nhóm **một** baseline |
| `GET` · `POST` · `PATCH` | `/teams/{id}/use-cases` · `/use-cases/{ucId}` | `Student +leader(team)` ghi | `FR-REG-06` | Must | Bỏ (`Dropped`) **chứ không xoá**; sửa tới khi niêm phong |
| `POST` | `/teams/{id}/use-cases/confirm` | `Lecturer +supervisor(team)` | `FR-REG-07` | Must | **Đổi trạng thái sau đó thì xác nhận bị xoá** |
| `GET` · `POST` · `PATCH` · `DELETE` | `/teams/{id}/demo-workflows` · `/demo-workflows/{wfId}` | `Student +leader(team)` | `FR-REG-08` | Must | **4–7 workflow**, ≥ 1 nhánh ngoại lệ, phủ main actor (`BR-26`) |
| `POST` | `/teams/{id}/demo-workflows/freeze` | `SYS`; `+supervisor(team)` \| `+council(session)` | `FR-REG-09` | Must | Tự chạy khi quyết định Review 2 `Published` |
| `GET` | `/teams/{id}/traceability-matrix` · `/export` | `+member(team)` \| `+supervisor(team)` \| `+council(session)` \| `ProgramManager` | `FR-REG-10` | Must | Xlsx |

## FWK — Khung đánh giá (7 function)

**`[SRS 1.1]`** Soạn, publish và tạo phiên bản khung là việc của **`ProgramManager`** (phiếu v1.1 §3.2c: *"author, publish and version frameworks; configure score components and matrix"*). `Admin` không còn quyền ở module này.

| Method | Path | Auth | FR | Pri | Ghi chú |
| --- | --- | --- | --- | --- | --- |
| `GET` · `POST` | `/frameworks` | `ProgramManager` | `FR-FWK-01`, `04`, `05` | Must | Lọc `milestoneType`, `status`. `milestoneType` của khung **không** nhận `SecondDefense` |
| `GET` | `/frameworks/{id}` | `ProgramManager`; `+supervisor`, `+council` chỉ đọc | `FR-FWK-01` | Must | |
| `GET` · `POST` · `PATCH` · `DELETE` | `/frameworks/{id}/claims` · `/claims/{claimId}` | `ProgramManager` | `FR-FWK-01` | Must | Chỉ khi `Draft`; mã nhận định **duy nhất trong khung** |
| `PUT` | `/claims/{claimId}/sources` | `ProgramManager` | `FR-FWK-02` | Must | **Nhận định `Individual` không được có nguồn Industry AI** (`BR-22`) ⚠ `CheckKey` (SRS §5.3 #5) |
| `PUT` | `/claims/{claimId}/standard-refs` | `ProgramManager` | `FR-FWK-03` | Should | ⚠ Độ ưu tiên so với sản phẩm bàn giao *standards reference register* (SRS §5.3 #25) |
| `GET` · `PUT` | `/frameworks/{id}/score-components` | `ProgramManager` | `FR-FWK-01` `[v1.1]` | Must | Chỉ khung `DefenseCommittee`; **tổng `weightPercent` = 100** ⚠ (SRS §5.3 #3) |
| `POST` | `/frameworks/{id}/publish` | `ProgramManager` | `FR-FWK-04` | Must | Mọi nhận định có ≥ 1 nguồn; mức trần **chỉ** ở `EligibilityCommittee`. `Published` là **chỉ đọc** (`BR-21`) |
| `GET` | `/frameworks/{id}/publish/preflight` | `ProgramManager` | `FR-FWK-04` | Must | Liệt kê lý do chưa publish được |
| `POST` | `/frameworks/{id}/versions` | `ProgramManager` | `FR-FWK-05` | Must | Sao chép sâu; version + 1; về `Draft` |
| `GET` | `/framework-codes/{code}/history` | `ProgramManager` \| `+supervisor` \| `+council` | **`FR-FWK-07`** | Must | Mọi phiên bản + chuỗi `supersedesFrameworkId` |
| `GET` | `/frameworks/{id}/diff?against={otherId}` | như trên | **`FR-FWK-07`** | Must | Nhận định thêm / bỏ / đổi, và **cột nào đổi** |
| `GET` | `/frameworks/{id}/usages` | như trên | **`FR-FWK-07`** | Must | Mốc đã dùng + **quyết định đã công bố** dựa trên nó |

`FR-FWK-06` (seed khung) **không có endpoint** — chạy bằng database seeder lúc deploy.

## SCH — Xếp lịch (13 function)

| Method | Path | Auth | FR | Pri | Ghi chú |
| --- | --- | --- | --- | --- | --- |
| `GET` · `PUT` | `/slot-templates` | `Admin` | `FR-SCH-01` | Must | 5 slot/ngày (`BR-10`); slot **đã sinh** không bị ảnh hưởng |
| `GET` · `POST` | `/rounds/{id}/time-slots` | `any` đọc · `ProgramManager` ghi | `FR-SCH-02` | Must | |
| `GET` · `PUT` | `/rounds/{id}/my-availability` | `Lecturer +self` | `FR-SCH-03` | Must | **Không giới hạn** số slot (`BR-03`) |
| `GET` · `PUT` | `/rounds/{id}/teams/{teamId}/availability` | `Student +leader(team)` | `FR-SCH-04` | Must | **Đúng `RequiredTeamSlots`, một transaction** (`BR-04`) |
| `POST` · `GET` | `/rounds/{id}/schedule-runs` · `/schedule-runs/{id}` | `ProgramManager` | `FR-SCH-05` | Must | **Bất đồng bộ** `202`; ≤ **120 s** cho 60 nhóm / 40 GV (`NFR-02`); vô nghiệm thì **giải thích được** |
| `POST` | `/schedule-runs/{id}/apply` | `ProgramManager` | `FR-SCH-06` | Must | Mỗi pha **một** lần chạy; **tính `LockAt`**. **`[SRS 1.1]`** Không chuyển trạng thái mốc |
| `POST` · `PATCH` · `DELETE` | `/rounds/{id}/councils` · `/councils/{cId}` | `ProgramManager` | `FR-SCH-07` | Must | **Dùng chung validator** với `FR-SCH-05`, `12`, `13` |
| `PUT` | `/review-sessions/{id}/slot` | `ProgramManager` | `FR-SCH-07`, `12` | Must | Xếp lại; **tính lại `LockAt`**; bộ đã `Sealed` **giữ nguyên** (`BR-19`) |
| `POST` | `/review-sessions/{id}/cancel` | `ProgramManager` | `FR-SCH-12` | Must | **Bắt buộc `reason`**; `409` khi lượt `Completed` hoặc quyết định đã `Approved`/`Published` |
| `PUT` | `/councils/{id}/members/{memberId}` | `ProgramManager` | `FR-SCH-13` | Must | **Chỉ khi mọi lượt còn `Scheduled`**; kiểm `BR-02`, `BR-12`, `RoundCouncilRoles`, `H3` ⚠ (SRS §5.3 #10) |
| `GET` · `POST` · `PATCH` | `/rooms` · `/rooms/{id}` | `ProgramManager` | `FR-SCH-08` | Should | **Vô hiệu hoá, không xoá** |
| `POST` | `/rounds/{id}/room-assignment-runs` | `ProgramManager` | `FR-SCH-09` | Should | Pha 2; một hội đồng một phòng mỗi slot |
| `PUT` | `/council-slots/{id}/room` | `ProgramManager` | `FR-SCH-09` | Should | Gán thủ công |
| `POST` | `/rounds/{id}/schedule/publish` | `ProgramManager` | `FR-SCH-10` | Must | Thông báo **mọi** thành viên hội đồng và **mọi** thành viên nhóm. **`[SRS 1.1]`** Chuyển mốc `Scheduling → Submission` (mở cửa sổ nộp); `409 STATE_CONFLICT` khi chưa có lần chạy được áp dụng |
| `GET` | `/me/schedule` | `any` | `FR-SCH-11` | Must | Vai trò, giờ, phòng, hội đồng |

## EVD — Minh chứng (8 function)

| Method | Path | Auth | FR | Pri | Ghi chú |
| --- | --- | --- | --- | --- | --- |
| `GET` · `POST` · `PATCH` | `/artifact-types` | `Admin` | `FR-EVD-06` | Must | **Chỉ vô hiệu hoá** |
| `GET` · `POST` | `/teams/{id}/repository` | `Student +leader(team)` | `FR-EVD-07` | Must | Kiểm quyền qua GitHub App; mỗi nhóm **một** repository hoạt động |
| `GET` | `/rounds/{roundId}/teams/{teamId}/submission` | `+member(team)` \| `+supervisor(team)` \| `+council(session)` \| `ProgramManager` | `FR-EVD-02` | Must | **Hội đồng chỉ thấy bộ đã `Sealed`** (`BR-24`). **`[v1.1]`** Trả kèm `missingRequiredTags` và, khi đã niêm phong, `isIncomplete` |
| `POST` | `/rounds/{roundId}/teams/{teamId}/submission/artifacts` | `Student +leader(team)` | `FR-EVD-01` | Must | `multipart`; **một tag mỗi lần**; version = max + 1 **dưới khoá dòng** (`BR-17`); ≤ 50 MB + **chữ ký file** (`NFR-07`) |
| `GET` | `/submissions/{id}/artifacts` | như `FR-EVD-02` | `FR-EVD-02` | Must | Lọc theo tag; nhãn Latest/Final |
| `GET` | `/artifacts/{id}/file` | như trên | `FR-EVD-03` | Must | Tên `{ProjectCode}_{Milestone}_{Tag}_v{N}.{ext}`; **kiểm lại SHA-256** (`NFR-12`) |
| `POST` | `/submissions/{id}/finalize` · `/unfinalize` | `Student +leader(team)` | `FR-EVD-04`, `08` | Must | Trước `LockAt`; **chỉ khoá tài liệu**, commit lấy lúc niêm phong. **`[v1.1]`** Thiếu tag bắt buộc **không chặn** finalize — response kèm `missingRequiredTags` để frontend cảnh báo |
| `GET` | `/submissions/{id}/dossier` | `+council(session)` \| `+supervisor(team)` | `FR-OBS-08` | Must | Phần Industry **bị che** tới `JudgmentLockedAt` (`BR-31`) |

`FR-EVD-05` (niêm phong) **không có endpoint người dùng** — job nền mỗi 5 phút, **idempotent**, lấy HEAD SHA nhánh mặc định; **lỗi GitHub không chặn niêm phong**. **`[v1.1]`** Nhóm chưa nộp gì hoặc thiếu tag bắt buộc vẫn được niêm phong với `isIncomplete = true` và **vẫn giữ lượt review** — xếp lịch không phụ thuộc việc nộp (SRS `FR-SCH-05`).

## OBS — Ghi nhận của các nguồn (11 function)

| Method | Path | Auth | FR | Pri | Ghi chú |
| --- | --- | --- | --- | --- | --- |
| `GET` · `PUT` | `/rounds/{roundId}/teams/{teamId}/internal-judgments` | `Lecturer +supervisor(team)` | `FR-OBS-01` | Must | **`423 LOCKED` sau khi niêm phong** (`BR-40`); gồm tỉ lệ dự họp (claim S2) |
| `GET` · `PUT` | `/rounds/{roundId}/teams/{teamId}/contributions` | `Student +leader(team)` | `FR-OBS-02` | Must | **Tổng tỉ lệ = 100**; `ownedPaths` là glob, nuôi claim A1 |
| `POST` | `/rounds/{roundId}/teams/{teamId}/contributions/confirm` | `Lecturer +supervisor(team)` | `FR-OBS-01` | Must | |
| `GET` · `PUT` | `/teams/{teamId}/oga-scores` | `Lecturer +supervisor(team)` | `FR-OBS-03` | Must | Thang 0–10; hiện OGA hiện tại (`BR-36`), **cảnh báo dưới điểm sàn** |
| `GET` · `PUT` | `/review-sessions/{id}/external-judgments` | `Lecturer +council(session)` | `FR-OBS-04` | Must | Bằng chứng công cụ **ẩn tới khi khoá**; sửa sau khi khoá **giữ `initialValue`** + bắt buộc ghi chú |
| `GET` · `PUT` | `/review-sessions/{id}/demo-results` | `Lecturer +council(session)` | `FR-OBS-05` | Must | Đề xuất **3 use case `Completed` ngẫu nhiên**; **cảnh báo khi SHA bản demo lệch commit đã niêm phong** (`BR-42`) |
| `GET` · `POST` · `PATCH` · `DELETE` | `/review-sessions/{id}/demo-issues` | `Lecturer +council(session)` | `FR-OBS-06` | Must | `Minor` · `LogicError` · `ShowStopper`; nuôi claim B3, B4 |
| `GET` · `PUT` | `/review-sessions/{id}/attendance` | `Lecturer +council(session)` | `FR-OBS-07` | Must | Nuôi claim C5 |
| `POST` | `/review-sessions/{id}/open` | `Lecturer +chair(session)` | `FR-OBS-10` | Must | Bộ minh chứng phải `Sealed`; `409` khi lượt `Cancelled` |
| `POST` | `/review-sessions/{id}/lock-judgments` | `Lecturer +chair(session)` | `FR-OBS-10` | Must | Đặt `judgmentLockedAt`, **chụp `initialValue`**, rồi **mới** hiện Industry (`BR-31`) |
| `POST` | `/review-sessions/{id}/close` | `Lecturer +chair(session)` | `FR-OBS-10` | Must | Yêu cầu **đã điểm danh và đã khoá**; `Completed` **không mở lại được** ⚠ (SRS §5.3 #9) |
| `GET` · `POST` | `/review-sessions/{id}/minutes` | `Lecturer +council(session)` | **`FR-OBS-11`** | Must | Danh sách **dòng có thứ tự**, mỗi dòng có `authorUserId` và `rowVersion` |
| `PATCH` · `DELETE` | `/minutes/{entryId}` | `Lecturer +council(session)` | **`FR-OBS-11`** | Must | `If-Match` **bắt buộc**; `409 CONFLICT` kèm nội dung hiện hành, **không ghi đè**. Dòng người khác: chỉ `Chair`/`Secretary` |

`FR-OBS-09` (điều kiện cá nhân) **không có endpoint ghi** — job nền tính lại khi OGA hoặc điểm danh đổi.

## AI — AI Assessment Service (5 function)

| Method | Path | Auth | FR | Pri | Ghi chú |
| --- | --- | --- | --- | --- | --- |
| `POST` · `GET` | `/submissions/{id}/ai-runs` · `/ai-runs/{id}` | `+supervisor(team)` \| `+council(session)` | `FR-AI-01` | Must | Chỉ khi AI bật và bộ đã `Sealed` (`BR-14`); **dùng lại** run `Succeeded` cùng model + prompt version; `202`. **Hội đồng chỉ thấy `status`** khi chưa khoá |
| `GET` | `/ai-runs/{id}/claim-results` | `+supervisor(team)`; `+council(session) +judgment-locked` | `FR-AI-02` | Must | Mỗi kết quả có **lý do, độ tự tin, ≥ 1 vị trí minh chứng**, nhãn AI-generated (`NFR-15`) |
| `GET` | `/ai-runs/{id}/findings` | như trên | `FR-AI-03` | Must | `403 FORBIDDEN_BEFORE_JUDGMENT_LOCK` cho hội đồng trước khi khoá |
| `POST` | `/ai-findings/{id}/confirm` · `/dismiss` | `+supervisor(team)`; `+council(session) +judgment-locked` | `FR-AI-04` | Must | Ghi ai và lúc nào; nuôi `NFR-22` |
| `GET` · `PUT` | `/terms/{id}/ai-settings` | `Admin` | `FR-AI-05` | Must | Lưu ở `Terms.AiEnabled` (DB v3.8). Tắt → quan sát Industry AI là `Unavailable`, **không phải lỗi** (`BR-34`) |

## ANL — Analytics Engine (4 function)

| Method | Path | Auth | FR | Pri | Ghi chú |
| --- | --- | --- | --- | --- | --- |
| `POST` | `/teams/{id}/repository/sync` | `ProgramManager` \| `+supervisor(team)` | `FR-ANL-01` | Must | Theo yêu cầu; job nền mỗi 6 giờ; **tăng dần**, biết rate limit |
| `GET` | `/submissions/{id}/analytics-snapshot` | `+supervisor(team)` \| `ProgramManager`; `+council(session) +judgment-locked` | `FR-ANL-02` | Must | Ghi lại **phiên bản công cụ** |
| `GET` | `/teams/{id}/analytics` | `+supervisor(team)` \| `ProgramManager` \| `+member(team)`; `+council(session) +judgment-locked` | `FR-ANL-03` | Must | **Loại trừ commit merge**; nhóm chỉ xem nhóm mình. **`403 FORBIDDEN_BEFORE_JUDGMENT_LOCK`** cho hội đồng của nhóm chưa khoá (`BR-31`) |
| `GET` | `/metric-definitions` | `any` | `FR-ANL-03` | Must | Công thức, đơn vị, hướng tốt, nhận định được nuôi (ISO/IEC/IEEE 15939) |
| `GET` | `/teams/{id}/early-warnings` | `+supervisor(team)` \| `+member(team)` \| `ProgramManager` | `FR-ANL-04` | Should | |

## TRI — Triangulation và quyết định (14 function)

| Method | Path | Auth | FR | Pri | Ghi chú |
| --- | --- | --- | --- | --- | --- |
| `GET` | `/review-sessions/{id}/triangulation-matrix` | `+council(session)` \| `+supervisor(team)` \| `ProgramManager` | `FR-TRI-03` | Must | **Cột Industry bị che** với hội đồng tới `judgmentLockedAt`; mỗi ô mở minh chứng ≤ 3 lần bấm (`NFR-14`) |
| `GET` | `/review-sessions/{id}/claim-results` | như trên | `FR-TRI-02` | Must | `Pending` · `SingleSource` · `Consistent` · `Conflict` · `Resolved`; kèm `algorithmVersion` |
| `POST` | `/claim-results/{id}/resolve` | `+council(session) +judgment-locked` | `FR-TRI-04` | Must | Chốt giá trị cuối **kèm ghi chú**; theo `BR-41` |
| `GET` | `/review-sessions/{id}/suggested-outcome` | `+council(session)` | `FR-TRI-05` | Must | **Chỉ mốc `outcomeMode = ClaimCeiling`**; liệt kê nhận định gây ra từng mức trần |
| `GET` · `POST` · `PATCH` | `/review-sessions/{id}/decision` | `+council(session)` | `FR-TRI-06` | Must | **Không chọn tốt hơn gợi ý** → `400 BUSINESS_RULE_VIOLATED` (`BR-28`); lưu `frameworkId` + `frameworkVersion` |
| `GET` · `POST` · `PATCH` · `DELETE` | `/decisions/{id}/action-items` | `+council(session)` | `FR-TRI-07` | Must | Chỉ khi quyết định `Draft`; `Mandatory` / `Recommended` |
| `POST` | `/decisions/{id}/submit-for-approval` | `+council(session)` | `FR-TRI-06` | Must | `400` khi còn claim bắt buộc ở `Pending`/`Conflict` (`BR-32`) |
| `POST` | `/decisions/{id}/approve` · `/reject` | `+council(session)` | `FR-TRI-08` | Must | `Approved` khi **mọi** thành viên duyệt (`BR-09`); từ chối hoặc sửa **xoá sạch chữ ký** |
| `POST` | `/decisions/{id}/publish` | `+council(session)` | `FR-TRI-09` | Must | Cảnh báo PM khi quá `decisionPublishHours` (`BR-29`) |
| `GET` | `/decisions/{id}/minutes-document` | `+council(session)` \| `+supervisor(team)` \| `ProgramManager` | `FR-TRI-09` | Must | Biên bản hoặc bảng yêu cầu chỉnh sửa |
| `POST` | `/action-items/{id}/responses` | `Student +leader(team)` | `FR-TRI-11` | Must | Trước `dueAt`; kèm minh chứng |
| `POST` | `/action-items/{id}/verify` · `/reject` | `+council(session)`; `+supervisor(team)` ở Review 1/2 | `FR-TRI-12` | Must | Từ chối **phải có ghi chú** ⚠ (SRS §5.3 #11) |
| `GET` · `PUT` | `/review-sessions/{id}/defense-scores` | `+council(session) +judgment-locked` | **`FR-TRI-13`** | Must | **Chỉ mốc `outcomeMode = ScoreMatrix`**; **mỗi người chỉ thấy và sửa điểm của chính mình**, `Chair` thấy cả ma trận ⚠ (SRS §5.3 #3) |
| `GET` | `/review-sessions/{id}/defense-scores/aggregate` | `+chair(session)` \| `ProgramManager` | **`FR-TRI-13`** | Must | Trung bình **có trọng số** trên các thành phần đã có điểm; kèm `scoreFormulaVersion` |
| `GET` | `/decisions/{id}/score-sheet` | `+council(session)` \| `ProgramManager`; nhóm sau `Published` | **`FR-TRI-13`** | Must | Sinh viên chỉ thấy **điểm của chính mình**, không thấy điểm từng thành viên hội đồng đã cho |
| `GET` | `/rounds/{id}/carry-over-candidates` | `ProgramManager` | **`FR-TRI-14`** | Must | Nhóm và sinh viên phải vào Council 2, **lọc theo lý do** ⚠ (SRS §5.3 #23) |
| `POST` · `GET` | `/rounds/{targetRoundId}/carry-overs` | `ProgramManager`; `+council(session)` đọc | **`FR-TRI-14`** | Must | Nguồn phải là quyết định đã `Published`; `Pending` · `Scheduled` · `Resolved` · `Failed`. Tiêu chí của mỗi hạng mục đọc từ `frameworkId` của **quyết định nguồn** ⚠ (SRS §5.3 #23) |

`FR-TRI-01`, `FR-TRI-02`, `FR-TRI-05`, `FR-TRI-10` chạy ở tầng trong: `01` và `02` là job tính lại khi dữ liệu gốc đổi, `05` là phép tính đọc, `10` là job tại `RevisionDueAt`.

## RPT — Báo cáo (5 function)

| Method | Path | Auth | FR | Pri | Ghi chú |
| --- | --- | --- | --- | --- | --- |
| `GET` | `/rounds/{id}/progress` | `ProgramManager` | `FR-RPT-01` | Must | Slot, bộ minh chứng, quan sát, xung đột, quyết định, kết luận |
| `POST` · `GET` | `/reports/round-summary` · `/{id}` · `/{id}/file` | `ProgramManager` | `FR-RPT-02` | Should | Xlsx các kết luận và mục cần xử lý |
| `GET` | `/me/results` | `Student +self` | `FR-RPT-03` | Must | **Không thấy gì trước `Published`** (`BR-23`); chỉ kết luận của nhóm và **của chính mình** |
| `GET` · `POST` | `/me/notifications` · `/{id}/read` | `any +self` | `FR-RPT-04` | Should | |
| `POST` · `GET` | `/reports/research-dataset` · `/{id}` · `/{id}/file` | `ProgramManager` | `FR-RPT-05` | Should | Giá trị các nguồn, trạng thái đồng thuận, **External ban đầu so với cuối**, xác nhận AI; **không tên, không mã số** ⚠ (SRS §5.3 #12) |

## OBS — Realtime (SignalR hub) cho `FR-OBS-11`

Chỉ **một** hub, phục vụ `FR-OBS-11` (biên bản đồng thời) và cập nhật ma trận triangulation sau khi khoá đánh giá. **Không thuộc phạm vi giai đoạn 1** — ghi ở đây để frontend biết trước hình dạng.

### Kết nối

```
wss://{host}/hubs/session?access_token={accessToken}
```

Hub xác thực bằng **cùng access token** của REST API. Kết nối bị từ chối khi token sai, hết hạn, hoặc chưa xác nhận privacy notice.

### Group và phân quyền

Một group cho mỗi lượt review: `session:{reviewSessionId}`.

**Tham gia group phải qua cùng assignment guard với REST** — `EnsureCouncilMemberOfSessionAsync`. **Đây là chỗ dễ quên nhất**: hub không đi qua middleware của controller, nên phải gọi guard tường minh.

### Client → server

| Phương thức | Tham số | Tác dụng |
| --- | --- | --- |
| `JoinSession` | `sessionId: number` | Vào group; server trả danh sách người đang mở cùng lượt |
| `LeaveSession` | `sessionId: number` | Rời group |
| `SetTyping` | `sessionId: number`, `isTyping: boolean` | Chỉ báo đang nhập |

**Không có phương thức nào ghi dữ liệu qua hub.** Thêm, sửa, xoá dòng biên bản đều qua REST (mục OBS ở trên) — để một đường ghi duy nhất đi qua handler, validator và audit interceptor (`NFR-13`). Hub chỉ **phát lại** thay đổi.

### Server → client

| Sự kiện | Payload | Khi nào |
| --- | --- | --- |
| `PresenceChanged` | `{ sessionId, users: [{ userId, fullName, councilRole }] }` | Có người vào hoặc rời group |
| `MinuteEntryAdded` | `{ sessionId, entry: { id, sequence, authorUserId, authorName, content, createdAt, rowVersion } }` | Sau `POST /review-sessions/{id}/minutes` |
| `MinuteEntryUpdated` | `{ sessionId, entry: {…} }` | Sau `PATCH /minutes/{entryId}` |
| `MinuteEntryDeleted` | `{ sessionId, entryId }` | Sau `DELETE /minutes/{entryId}` |
| `TypingChanged` | `{ sessionId, userId, isTyping }` | |
| `JudgmentsLocked` | `{ sessionId, judgmentLockedAt }` | Sau `POST /review-sessions/{id}/lock-judgments`. Client **nạp lại** ma trận, dashboard Analytics và kết quả AI — ba thứ vừa được mở (`BR-31`) |
| `ClaimResultsRecomputed` | `{ sessionId, changedClaimCodes: string[] }` | Sau khi TRI-2 tính lại (`FR-TRI-02`) |
| `SessionStatusChanged` | `{ sessionId, status }` | Mở, đóng, hoặc huỷ lượt |

**Ngưỡng ≤ 2 s** (`NFR-03` mở rộng) áp cho ba sự kiện `MinuteEntry*`: từ lúc server nhận request REST tới lúc client khác nhận sự kiện.

### Mất kết nối

Client dùng **automatic reconnect** của SignalR. Sau khi nối lại, client **không** dựa vào sự kiện đã mất mà gọi lại `GET /review-sessions/{id}/minutes` để đồng bộ toàn bộ. Bản nháp chưa gửi được giữ ở local và gửi lại — `FR-OBS-11` yêu cầu **không mất dòng đã được server nhận**.

## Function không có endpoint

| Function | Vì sao |
| --- | --- |
| `FR-AUTH-02` | Cơ chế kỹ thuật bên trong `/auth/google/callback` và `/auth/refresh` |
| `FR-EVD-05` | Job nền niêm phong, mỗi 5 phút |
| `FR-FWK-06` | Database seeder lúc deploy |
| `FR-OBS-09` | Job nền tính điều kiện cá nhân |
| `FR-TRI-01` | Job nền dẫn xuất quan sát |
| `FR-TRI-10` | Job nền tại `RevisionDueAt` |
| `FR-ANL-01`, `FR-ANL-02` *(phần tự động)* | Job nền; chỉ có endpoint kích hoạt theo yêu cầu và endpoint đọc |
| `FR-AI-02`, `FR-AI-03` *(phần thực thi)* | Chạy trong `AiAssessmentService`; chỉ có endpoint đọc kết quả |

## Việc còn mở làm đổi hình dạng endpoint (SRS §5.3)

| # | Việc | Endpoint bị ảnh hưởng |
| --- | --- | --- |
| 1 | Thành phần hội đồng và `ReviewerPolicy` của Council 1.2, Council 2 | `PUT /rounds/{id}/council-roles` |
| 3 | Bộ `ScoreComponents` của `SE-DEFENSE-1.2` | `PUT /frameworks/{id}/score-components`, `PUT /review-sessions/{id}/defense-scores`, `GET /decisions/{id}/score-sheet` |
| 5 | `CheckKey` cho C1a và C3 | `PUT /claims/{claimId}/sources` |
| 9 | Điểm danh có bắt buộc để đóng lượt ở Review 1/2 | `POST /review-sessions/{id}/close` |
| 10 | Thay thành viên hội đồng khi lượt `InProgress` | `PUT /councils/{id}/members/{memberId}` |
| 11 | Ai xác nhận action item khi phản biện không còn | `POST /action-items/{id}/verify` |
| 12 | Cách ẩn danh id trong bộ dữ liệu nghiên cứu | `POST /reports/research-dataset` |
| 22 | Tag bắt buộc của từng mốc | `PUT /rounds/{id}/required-artifact-types` (chỉ giá trị seed, không đổi hình dạng) |
| 23 | Council 2: nhiều mốc nguồn, `OutcomeMode`, nguồn `FR-TRI-10 = Failed` | `PATCH /rounds/{id}` (`sourceRoundId`), `GET /rounds/{id}/carry-over-candidates`, `POST /rounds/{targetRoundId}/carry-overs` |
| 25 | Độ ưu tiên của `FR-FWK-03` | `PUT /claims/{claimId}/standard-refs` |

Việc #7 (*ai gia hạn `BaselineDeadline`*) **đã chốt** ở SRS 1.1: Program Manager.
