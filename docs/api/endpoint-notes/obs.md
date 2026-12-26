# Ghi chú endpoint — OBS · Ghi nhận quan sát và biên bản

> **File này được SINH RA — đừng sửa tay.** Nguồn là XML doc comment của từng action trong
> `backend/src/TriAssess.Api/Controllers/`. Sửa comment trong code rồi sinh lại:
>
> ```powershell
> node docs/api/build-endpoint-notes.mjs
> ```

**3 controller class · 26 action.** Mục lục cả 225 action: [`endpoint-notes.md`](../endpoint-notes.md). Hợp đồng HTTP đầy đủ của module này — request body, response body, mã lỗi, TypeScript interface — ở [`docs/api/obs.md`](../obs.md), và **nó đúng khi hai bên lệch**.

| Controller | Route gốc | Action |
| --- | --- | ---: |
| [`ObservationsController`](#observationscontroller) | `/api/v1` | 9 |
| [`MinutesController`](#minutescontroller) | `/api/v1/minutes` | 2 |
| [`CouncilSessionController`](#councilsessioncontroller) | `/api/v1/review-sessions/{reviewSessionId:int}` | 15 |

---

## ObservationsController

`/api/v1` · `ObservationsController.cs` · 9 action · lớp 1: `đã đăng nhập`

OBS · Ghi nhận theo NHÓM và MỐC — trụ Internal, bảng đóng góp, điểm OGA, hồ sơ minh chứng và điều kiện cá nhân (`docs/api/obs.md`, FR-OBS-01, 02, 03, 08, 09).

**Module này có ba chủ sở hữu khác nhau trên ba nhóm endpoint**, và đó là chỗ dễ sai nhất của phân quyền hai lớp: đánh giá Internal và điểm OGA là của `Lecturer +supervisor(team)`, còn bảng đóng góp là của `Student +leader(team)` (BR-05). Lớp 1 ở đây, lớp 2 ở `ObservationAccess`.

Đường ĐỌC mở hơn đường ghi: thành viên nhóm, GVHD, thành viên hội đồng của lượt và Admin. **Sinh viên chỉ đọc bảng đóng góp và điều kiện CỦA MÌNH; PM chỉ đọc bảng đóng góp**. Đánh giá Internal, bảng điểm OGA (SCR-35) và hồ sơ minh chứng (SCR-41) chặn cả hai ở lớp 1.

Endpoint của một LƯỢT REVIEW (đánh giá External, demo, điểm danh, biên bản, vòng đời buổi) nằm ở `CouncilSessionController`: chúng gắn với lượt, không gắn với nhóm-mốc.

### FR-OBS-01 · đánh giá trụ Internal

#### `GET /api/v1/rounds/{roundId:int}/teams/{teamId:int}/internal-judgments`

*Action* `GetInternalJudgments` · *Quyền* `Lecturer, Admin`

FR-OBS-01 · Biểu mẫu đánh giá trụ Internal của một nhóm ở một mốc.

Biểu mẫu do KHUNG của mốc quyết định, nên ô chưa ghi vẫn trả về với `status = null` — người ghi cần thấy mình còn thiếu nhận định nào. **Sinh viên và PM KHÔNG đọc được**, kể cả sinh viên của chính nhóm đó (SCR-35). PM kiêm GVHD của nhóm thì đọc bằng tư cách GVHD. Lỗi: NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT.

#### `PUT /api/v1/rounds/{roundId:int}/teams/{teamId:int}/internal-judgments`

*Action* `ReplaceInternalJudgments` · *Quyền* `Lecturer`

FR-OBS-01 · GVHD ghi đánh giá trụ Internal.

**Chỉ đọc sau khi bộ minh chứng được niêm phong** (BR-40) — lúc đó trả `423 OBSERVATION_SEALED`, không phải `403`: người gọi vẫn đúng vai, chỉ là dữ liệu đã đóng. Tỉ lệ dự họp làm `S2` mới không đạt thì sinh viên đó và GVHD nhận thông báo (FR-OBS-09). Lỗi: VALIDATION_FAILED · OBSERVATION_SEALED · CLAIM_NOT_IN_ROUND_FRAMEWORK · CLAIM_VALUE_INVALID · CLAIM_STUDENT_SCOPE_MISMATCH · NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT.

### FR-OBS-02 · bảng đóng góp

#### `GET /api/v1/rounds/{roundId:int}/teams/{teamId:int}/contributions`

*Action* `GetContributions` · *Quyền* kế thừa lớp controller

FR-OBS-02 · Bảng đóng góp nhóm đã khai cho một mốc.

Lỗi: NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT.

#### `PUT /api/v1/rounds/{roundId:int}/teams/{teamId:int}/contributions`

*Action* `ReplaceContributions` · *Quyền* `Student`

FR-OBS-02 · Leader khai lại CẢ bảng đóng góp.

Tổng tỉ lệ phải bằng 100 và bảng phải phủ đúng danh sách thành viên. Thay cả bảng chứ không từng dòng, vì sửa lẻ sẽ để bảng ở trạng thái tổng ≠ 100 giữa hai request. Lỗi: VALIDATION_FAILED · OBSERVATION_SEALED · CONTRIBUTION_MEMBERS_MISMATCH · NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT.

#### `POST /api/v1/rounds/{roundId:int}/teams/{teamId:int}/contributions/confirm`

*Action* `ConfirmContributions` · *Quyền* `Lecturer`

FR-OBS-01 · GVHD xác nhận bảng đóng góp của nhóm.

Bảng tổng khác 100 bị từ chối: nhận định `C4` so tỉ lệ khai với tỉ lệ commit thật, nên một tổng sai làm mẫu số của phép so sai. Lỗi: OBSERVATION_SEALED · CONTRIBUTION_SHARE_SUM_INVALID · NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT.

### FR-OBS-03 · điểm OGA

#### `GET /api/v1/teams/{teamId:int}/oga-scores`

*Action* `GetOgaScores` · *Quyền* `Lecturer, Admin`

FR-OBS-03 · Điểm OGA của một nhóm, kèm OGA hiện tại và cảnh báo dưới điểm sàn.

Không gắn mốc: điểm OGA là của cả KỲ. Response nói rõ phần nào đã khoá và vì buổi nào. **Sinh viên và PM KHÔNG đọc được** (SCR-35): bảng này mang điểm của cả nhóm. Lỗi: NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT.

#### `PUT /api/v1/teams/{teamId:int}/oga-scores`

*Action* `ReplaceOgaScores` · *Quyền* `Lecturer`

FR-OBS-03 · GVHD nhập điểm OGA.

**Khoá của điểm OGA KHÁC niêm phong**: báo cáo 1–6 sửa được tới khi buổi Hội đồng 1.1 của nhóm bắt đầu, báo cáo 7 tới khi buổi Hội đồng 1.2 bắt đầu. Gửi một điểm thuộc phần đã khoá thì CẢ request bị từ chối, không phải chỉ bỏ qua điểm đó. Điểm làm `A3` hoặc `S1` mới không đạt thì sinh viên đó và GVHD nhận thông báo (FR-OBS-09). Lỗi: VALIDATION_FAILED · OGA_COMPONENTS_NOT_CONFIGURED · OGA_COMPONENT_NOT_IN_TERM · OGA_SCORES_LOCKED · ATTENDANCE_STUDENT_NOT_IN_TEAM · NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT.

### FR-OBS-08, 09 · hồ sơ minh chứng và điều kiện cá nhân

#### `GET /api/v1/submissions/{submissionId:int}/dossier`

*Action* `GetDossier` · *Quyền* `Lecturer, Admin`

FR-OBS-08 · Hồ sơ minh chứng của một bộ đã niêm phong.

**Phần Industry bị CHE với thành viên hội đồng tới khi họ khoá đánh giá** (BR-31): `industry = null` và `isIndustryMasked = true`. Họ vẫn nhận hồ sơ — chặn cả hồ sơ sẽ làm họ không chuẩn bị được buổi. **Sinh viên KHÔNG đọc được**, kể cả hồ sơ của chính nhóm mình: nó mang phát hiện của AI và quan sát đã chốt, thứ họ chỉ được thấy sau khi quyết định công bố (BR-23). **PM KHÔNG đọc được** (SCR-41): hồ sơ mang cả đánh giá Internal và OGA của nhóm. Lỗi: DOSSIER_NOT_AVAILABLE · NOT_FOUND · FORBIDDEN_ROLE.

#### `GET /api/v1/rounds/{roundId:int}/teams/{teamId:int}/individual-eligibility`

*Action* `GetIndividualEligibility` · *Quyền* `Student, Lecturer, Admin`

FR-OBS-09 · Điều kiện cá nhân `A3`, `S1`, `S2` của từng sinh viên.

Kết quả là CẢNH BÁO, không phải phán định (BR-39): sinh viên không đạt vẫn dự Hội đồng 1.1. Mỗi điều kiện có ba kết quả — đạt, không đạt, và `null` khi chưa đủ dữ liệu. **Sinh viên chỉ nhận dòng của chính mình**, kể cả leader; các vai khác nhận cả nhóm. PM KHÔNG gọi được (SCR-35). Lỗi: NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT.

---

## MinutesController

`/api/v1/minutes` · `MinutesController.cs` · 2 action · lớp 1: `Lecturer`

OBS · Sửa và xoá MỘT dòng biên bản (`docs/api/obs.md`, FR-OBS-11).

Tách khỏi `CouncilSessionController` vì tài nguyên ở đây là **dòng**, không phải lượt: id của dòng đã xác định lượt, nên bắt client gửi lại `reviewSessionId` trong đường dẫn chỉ tạo ra một cách để hai giá trị mâu thuẫn nhau.

**`If-Match` là BẮT BUỘC ở cả hai thao tác.** Nhiều thành viên hội đồng ghi cùng lúc, nên không có nó thì không phân biệt được "sửa trên bản mới nhất" với "ghi đè bản của người khác" — thiếu header thì `428`, lệch phiên bản thì `409` kèm nội dung hiện hành.

### `PATCH /api/v1/minutes/{entryId:int}`

*Action* `UpdateMinuteEntry` · *Quyền* kế thừa lớp controller

FR-OBS-11 · Sửa nội dung một dòng biên bản.

Tác giả sửa dòng của mình; Chủ tịch và Thư ký sửa được mọi dòng, và mỗi lần như vậy được ghi lại ở `lastEditedByUserId` — quyền đó không được là quyền vô hình. Lỗi: VALIDATION_FAILED · PRECONDITION_REQUIRED · MINUTE_ENTRY_CONFLICT · MINUTES_READ_ONLY · MINUTES_LOCKED_BY_DECISION · NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT.

### `DELETE /api/v1/minutes/{entryId:int}`

*Action* `DeleteMinuteEntry` · *Quyền* kế thừa lớp controller

FR-OBS-11 · Xoá MỀM một dòng biên bản.

Xoá mềm vì một dòng đã bị người khác đọc trong buổi không được biến mất khỏi dấu vết (Report 4 §2, NFR-13). Lỗi: PRECONDITION_REQUIRED · MINUTE_ENTRY_CONFLICT · MINUTES_READ_ONLY · MINUTES_LOCKED_BY_DECISION · NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT.

---

## CouncilSessionController

`/api/v1/review-sessions/{reviewSessionId:int}` · `CouncilSessionController.cs` · 15 action · lớp 1: `Lecturer`

OBS · Mọi thứ diễn ra TRONG một lượt review — đánh giá External, demo, lỗi demo, điểm danh, vòng đời buổi và biên bản (`docs/api/obs.md`, FR-OBS-04…07, 10, 11).

**Mọi endpoint ở đây là `Lecturer +council(session)`** — lớp 1 ở đây, lớp 2 ở `ObservationAccess` qua `IAssignmentGuard.EnsureCouncilMemberOfSessionAsync`. Guard trả về VAI chứ không `bool`, vì ba quy tắc hỏi *ở vai nào*: ai điều khiển buổi (FR-OBS-10), ai sửa được dòng biên bản của người khác (FR-OBS-11), và `actedByCouncilRole` của response.

**Thứ tự ba thao tác vòng đời không đảo được** (FR-OBS-10): mở → khoá đánh giá → đóng. Khoá là mốc chụp `initialValue` và mở bằng chứng Industry (BR-31); đóng cần đã điểm danh và đã khoá. Buổi đã đóng KHÔNG mở lại được.

⚠ Biên bản ở đây là đường REST; **kênh realtime (SignalR) chưa hiện thực**, nên client phải tự nạp lại để thấy dòng của người khác và ngưỡng 2 giây của `NFR-03` chưa đạt. Mọi đường GHI vẫn đi qua REST theo đúng thiết kế (`docs/api/planned-endpoints.md`).

### FR-OBS-04 · đánh giá trụ External

#### `GET /api/v1/review-sessions/{reviewSessionId:int}/external-judgments`

*Action* `GetExternalJudgments` · *Quyền* `đã đăng nhập`

FR-OBS-04 · Biểu mẫu đánh giá trụ External, kèm bằng chứng Industry nếu đã tới lúc.

**Cùng URL trả hai hình dạng cho hai nhóm người** (BR-31): thành viên hội đồng chưa khoá đánh giá nhận `industryEvidence = null` và `isIndustryVisible = false`; GVHD luôn nhận đầy đủ. `null` khác mảng rỗng — rỗng là "công cụ chưa tìm thấy gì". Lỗi: NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT.

#### `PUT /api/v1/review-sessions/{reviewSessionId:int}/external-judgments`

*Action* `ReplaceExternalJudgments` · *Quyền* kế thừa lớp controller

FR-OBS-04 · Hội đồng ghi đánh giá trụ External.

Ghi được cả trước và sau khi khoá, nhưng hai bên khác nhau: trước khi khoá là ghi tự do, **sau khi khoá mỗi lần đổi giá trị phải kèm ghi chú** và `initialValue` được giữ nguyên — đó là dữ liệu của RQ2. Lỗi: REVIEW_SESSION_NOT_IN_PROGRESS · CLAIM_NOT_IN_ROUND_FRAMEWORK · CLAIM_VALUE_INVALID · CLAIM_STUDENT_SCOPE_MISMATCH · JUDGMENT_NOTE_REQUIRED · NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT.

### FR-OBS-05 · kết quả demo

#### `GET /api/v1/review-sessions/{reviewSessionId:int}/demo-results`

*Action* `GetDemoResults` · *Quyền* `đã đăng nhập`

FR-OBS-05 · Kết quả demo của lượt, kèm ba use case được chọn kiểm transaction.

`transactionCheckUseCaseIds` CỐ ĐỊNH cho một lượt: nhóm không đoán trước được, nhưng hai phản biện của cùng buổi luôn thấy cùng một bộ ba. Lỗi: NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT.

#### `PUT /api/v1/review-sessions/{reviewSessionId:int}/demo-results`

*Action* `ReplaceDemoResults` · *Quyền* kế thừa lớp controller

FR-OBS-05 · Hội đồng ghi kết quả demo theo workflow và theo use case.

**Lệch SHA KHÔNG bị chặn** (BR-42): response trả `isCommitMismatch` để hội đồng hỏi nhóm, nhưng họ vẫn phải ghi được thứ họ thấy. Lỗi: VALIDATION_FAILED · REVIEW_SESSION_NOT_IN_PROGRESS · DEMO_TARGET_NOT_IN_TEAM · NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT.

### FR-OBS-06 · lỗi demo

#### `GET /api/v1/review-sessions/{reviewSessionId:int}/demo-issues`

*Action* `ListDemoIssues` · *Quyền* `đã đăng nhập`

FR-OBS-06 · Danh sách lỗi demo, kèm số đếm nuôi `B3` và `B4`.

Lỗi: NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT.

#### `POST /api/v1/review-sessions/{reviewSessionId:int}/demo-issues`

*Action* `CreateDemoIssue` · *Quyền* kế thừa lớp controller

FR-OBS-06 · Ghi một lỗi phát hiện trong buổi demo.

Lỗi: VALIDATION_FAILED · REVIEW_SESSION_NOT_IN_PROGRESS · DEMO_TARGET_NOT_IN_TEAM · NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT · CONFLICT.

#### `PATCH /api/v1/review-sessions/{reviewSessionId:int}/demo-issues/{issueId:int}`

*Action* `UpdateDemoIssue` · *Quyền* kế thừa lớp controller

FR-OBS-06 · Sửa một lỗi demo đã ghi.

Mọi thành viên hội đồng của lượt sửa được, không chỉ người đã ghi — một buổi demo diễn ra nhanh, và nâng mức độ một lỗi sau khi thấy nó lặp lại là chuyện thường. Lỗi: VALIDATION_FAILED · REVIEW_SESSION_NOT_IN_PROGRESS · DEMO_TARGET_NOT_IN_TEAM · NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT.

#### `DELETE /api/v1/review-sessions/{reviewSessionId:int}/demo-issues/{issueId:int}`

*Action* `DeleteDemoIssue` · *Quyền* kế thừa lớp controller

FR-OBS-06 · Xoá một lỗi demo ghi nhầm.

Xoá CỨNG, khác dòng biên bản: một lỗi ghi nhầm chưa bao giờ là phán định, và giữ nó lại sẽ làm số đếm của `B3`/`B4` sai. Nội dung vẫn còn trong `AuditLogs` (NFR-13). Lỗi: REVIEW_SESSION_NOT_IN_PROGRESS · NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT.

### FR-OBS-07 · điểm danh

#### `GET /api/v1/review-sessions/{reviewSessionId:int}/attendance`

*Action* `GetAttendance` · *Quyền* `đã đăng nhập`

FR-OBS-07 · Điểm danh của lượt; `isComplete` là điều kiện đóng buổi.

Lỗi: NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT.

#### `PUT /api/v1/review-sessions/{reviewSessionId:int}/attendance`

*Action* `ReplaceAttendance` · *Quyền* kế thừa lớp controller

FR-OBS-07 · Hội đồng điểm danh.

Lý do vắng là TUỲ CHỌN — vắng không lý do vẫn phải ghi nhận được, vì đó chính là thông tin hội đồng cần. Lỗi: VALIDATION_FAILED · REVIEW_SESSION_NOT_IN_PROGRESS · ATTENDANCE_STUDENT_NOT_IN_TEAM · NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT.

### FR-OBS-10 · vòng đời buổi

#### `POST /api/v1/review-sessions/{reviewSessionId:int}/open`

*Action* `Open` · *Quyền* kế thừa lớp controller

FR-OBS-10 · Mở buổi review.

Yêu cầu bộ minh chứng đã NIÊM PHONG (BR-19). Ở mốc có vai Chủ tịch thì chỉ Chủ tịch mở được; ở mốc không có (Review 1, Review 2, Council 1.1) thì mọi thành viên hội đồng. Lỗi: REVIEW_SESSION_NOT_OPENABLE · SUBMISSION_NOT_SEALED · NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT.

#### `POST /api/v1/review-sessions/{reviewSessionId:int}/lock-judgments`

*Action* `LockJudgments` · *Quyền* kế thừa lớp controller

FR-OBS-10 · Khoá đánh giá ban đầu của hội đồng.

**Thao tác quan trọng nhất của module, và nó chỉ xảy ra MỘT LẦN.** Nó ghi mốc khoá, chụp `initialValue` của mọi quan sát External, rồi MỚI mở bằng chứng Industry (BR-31). Sau khi gọi, client nạp lại ma trận, dashboard Analytics và kết quả AI. Lỗi: REVIEW_SESSION_NOT_IN_PROGRESS · JUDGMENTS_ALREADY_LOCKED · NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT.

#### `POST /api/v1/review-sessions/{reviewSessionId:int}/close`

*Action* `Close` · *Quyền* kế thừa lớp controller

FR-OBS-10 · Đóng buổi review.

Yêu cầu đã điểm danh đủ nhóm và đã khoá đánh giá. **Buổi đã đóng KHÔNG mở lại được** — frontend nên hỏi lại trước khi gọi. Lỗi: REVIEW_SESSION_NOT_IN_PROGRESS · JUDGMENTS_NOT_LOCKED · ATTENDANCE_INCOMPLETE · NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT.

### FR-OBS-11 · biên bản

#### `GET /api/v1/review-sessions/{reviewSessionId:int}/minutes`

*Action* `GetMinutes` · *Quyền* kế thừa lớp controller

FR-OBS-11 · Biên bản của lượt — danh sách DÒNG có thứ tự.

Mỗi dòng mang `rowVersion` để gửi lại qua `If-Match` khi sửa, và `canEdit` tính sẵn ở server theo vai của người đọc. Lỗi: NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT.

#### `POST /api/v1/review-sessions/{reviewSessionId:int}/minutes`

*Action* `AddMinuteEntry` · *Quyền* kế thừa lớp controller

FR-OBS-11 · Thêm một dòng biên bản.

Lỗi: VALIDATION_FAILED · MINUTES_READ_ONLY · MINUTES_LOCKED_BY_DECISION · NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT · CONFLICT.
