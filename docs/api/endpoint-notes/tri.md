# Ghi chú endpoint — TRI · Tam giác hoá và quyết định

> **File này được SINH RA — đừng sửa tay.** Nguồn là XML doc comment của từng action trong
> `backend/src/TriAssess.Api/Controllers/`. Sửa comment trong code rồi sinh lại:
>
> ```powershell
> node docs/api/build-endpoint-notes.mjs
> ```

**4 controller class · 28 action.** Mục lục cả 225 action: [`endpoint-notes.md`](../endpoint-notes.md). Hợp đồng HTTP đầy đủ của module này — request body, response body, mã lỗi, TypeScript interface — ở [`docs/api/tri.md`](../tri.md), và **nó đúng khi hai bên lệch**.

| Controller | Route gốc | Action |
| --- | --- | ---: |
| [`TriangulationController`](#triangulationcontroller) | `/api/v1` | 7 |
| [`ActionItemsController`](#actionitemscontroller) | `/api/v1/action-items` | 6 |
| [`DecisionsController`](#decisionscontroller) | `/api/v1/decisions` | 12 |
| [`CarryOversController`](#carryoverscontroller) | `/api/v1/rounds/{roundId:int}` | 3 |

---

## TriangulationController

`/api/v1` · `TriangulationController.cs` · 7 action · lớp 1: `đã đăng nhập`

TRI · Ma trận truy vết, chốt xung đột, gợi ý kết luận và ma trận điểm (`docs/api/tri.md`, FR-TRI-02…05, FR-TRI-13).

**Ba luật của module, và cả ba được ép ở backend** (SRS §3.12): không bình quân ba trụ · giá trị External thắng khi các nguồn đồng thuận (BR-33) · hội đồng không chọn kết luận tốt hơn gợi ý (BR-28). Luật thứ ba sống ở `DecisionWriteGuard` và thuộc `DecisionsController`.

**Cột Industry bị che với thành viên hội đồng tới khi khoá đánh giá** (BR-31) — ô vẫn được trả ra với `masked = true` để họ biết có một trụ sẽ hiện sau đó.

`FR-TRI-01`, `FR-TRI-02` phần tính lại và `FR-TRI-10` **không có endpoint**: chúng là hai job nền (tính lại mỗi 5 phút, theo dõi hạn sửa mỗi 15 phút).

### `GET /api/v1/review-sessions/{id:int}/triangulation-matrix`

*Action* `GetMatrix` · *Quyền* `Lecturer, ProgramManager, Admin`

FR-TRI-03 · Ma trận truy vết của một lượt: nhận định × nguồn.

Thành viên hội đồng, GVHD của nhóm, Program Manager và Admin đọc được; **sinh viên thì không** (SCR-42, BR-23), vì ma trận mang đánh giá của GVHD và điểm OGA của cả nhóm. Cột Industry bị che theo BR-31, và mỗi ô mang sẵn tham chiếu minh chứng (NFR-14). **PM không hướng dẫn nhóm thì cột Internal bị che** (SCR-35), trừ khi họ ngồi hội đồng của lượt. Lỗi: NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT.

### `GET /api/v1/review-sessions/{id:int}/claim-results`

*Action* `GetClaimResults` · *Quyền* `Lecturer, ProgramManager, Admin`

FR-TRI-02 · Kết quả nhận định đã gộp của một lượt, kèm phiên bản thuật toán.

Rẻ hơn ma trận nhiều: dùng cho dashboard và cho nút gửi duyệt, nơi chỉ cần biết còn bao nhiêu xung đột. PM không phụ trách nhóm không nhận kết quả lấy từ trụ Internal (SCR-35); sinh viên không đọc được (SCR-42). Lỗi: NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT.

### `POST /api/v1/claim-results/{id:int}/resolve`

*Action* `ResolveConflict` · *Quyền* `Lecturer`

FR-TRI-04 · Hội đồng chốt giá trị cuối của một nhận định đang xung đột.

**Chỉ SAU khi lượt khoá đánh giá** (BR-31), và giá trị chốt phải nằm trong khoảng các trụ đã ghi (BR-41): hội đồng chọn GIỮA các bằng chứng, không đưa thêm một giá trị thứ tư. Ghi chú là BẮT BUỘC — cặp giá trị trước/sau mà không có lý do thì không giải thích được gì. Lỗi: CLAIM_RESULT_NOT_IN_CONFLICT · RESOLUTION_VALUE_OUT_OF_RANGE · CLAIM_VALUE_INVALID · CONFLICT · VALIDATION_FAILED · NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT · FORBIDDEN_BEFORE_JUDGMENT_LOCK.

### `GET /api/v1/review-sessions/{id:int}/suggested-outcome`

*Action* `GetSuggestedOutcome` · *Quyền* `Lecturer`

FR-TRI-05 · Kết luận GỢI Ý của nhóm và của từng sinh viên.

Chỉ mốc `outcomeMode = ClaimCeiling` (BR-27), và chỉ thành viên hội đồng của lượt: gợi ý nói trước kết quả của nhóm, nên sinh viên không được thấy nó trước khi công bố (BR-23). Response kèm danh sách nhận định bắt buộc chưa chốt và cờ `unsettledBlocksApproval` — ở Review 1 và Review 2 đó chỉ là cảnh báo (BR-32). Lỗi: OUTCOME_MODE_NOT_CLAIM_CEILING · NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT.

### `GET /api/v1/review-sessions/{id:int}/defense-scores`

*Action* `GetDefenseScores` · *Quyền* `Lecturer`

FR-TRI-13 · Ma trận điểm của một lượt, đã lọc theo người gọi.

Chỉ mốc `outcomeMode = ScoreMatrix` và chỉ SAU khi khoá đánh giá — FR-TRI-13 nói rõ *"so that scores are not anchored on tool evidence"*. Trước khi buổi đóng, mỗi thành viên chỉ thấy điểm của chính mình; Chủ tịch thấy cả ma trận. Lỗi: OUTCOME_MODE_NOT_SCORE_MATRIX · NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT · FORBIDDEN_BEFORE_JUDGMENT_LOCK.

### `PUT /api/v1/review-sessions/{id:int}/defense-scores`

*Action* `SaveDefenseScores` · *Quyền* `Lecturer`

FR-TRI-13 · Nhập hoặc sửa điểm của CHÍNH người gọi.

`scoredByUserId` lấy từ access token, không từ body: một field trong body nghĩa là một thành viên ghi được điểm thay người khác. Lỗi: OUTCOME_MODE_NOT_SCORE_MATRIX · DEFENSE_SCORE_OUT_OF_RANGE · SCORE_COMPONENT_NOT_IN_FRAMEWORK · SCORE_COMPONENT_SCOPE_MISMATCH · VALIDATION_FAILED · NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT · FORBIDDEN_BEFORE_JUDGMENT_LOCK.

### `GET /api/v1/review-sessions/{id:int}/defense-scores/aggregate`

*Action* `GetDefenseScoreAggregate` · *Quyền* `Lecturer, ProgramManager`

FR-TRI-13 · Điểm tổng hợp của một lượt, kèm phiên bản công thức.

Hẹp hơn đường đọc ma trận: chỉ Chủ tịch và Program Manager, vì tổng hợp cho thấy kết quả cuối của từng sinh viên trước khi quyết định được công bố. Lỗi: OUTCOME_MODE_NOT_SCORE_MATRIX · NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT · FORBIDDEN_BEFORE_JUDGMENT_LOCK.

---

## ActionItemsController

`/api/v1/action-items` · `ActionItemsController.cs` · 6 action · lớp 1: `đã đăng nhập`

TRI · Mục cần xử lý sau quyết định (`docs/api/tri.md`, FR-TRI-07, FR-TRI-11, FR-TRI-12).

**Ba vai, ba việc khác nhau**: hội đồng TẠO và SỬA mục khi quyết định còn nháp (FR-TRI-07), leader của nhóm TRẢ LỜI sau khi công bố (FR-TRI-11, BR-05), người chấm XÁC MINH hoặc TỪ CHỐI (FR-TRI-12).

**Mục `Mandatory` là thứ quyết định kết quả theo dõi hạn sửa** (BR-30): tới `revisionDueAt`, nếu còn mục bắt buộc chưa `Verified` thì kết luận hiệu lực của nhóm và của mọi sinh viên thành `Redo` — job FR-TRI-10 làm việc đó, không có ai bấm nút nào.

⚠ SRS §5.4 #10 còn mở: *ai xác nhận khi phản biện không còn*. Hiện thực theo FR-TRI-12 nguyên văn — ở mốc ràng buộc chỉ hội đồng của lượt, ở Review 1 và Review 2 thì GVHD của nhóm cũng được.

### `PATCH /api/v1/action-items/{id:int}`

*Action* `Update` · *Quyền* `Lecturer`

FR-TRI-07 · Sửa một mục cần xử lý.

Chỉ khi quyết định còn `Draft`. Mã của mục KHÔNG đổi: nó đã xuất hiện trong biên bản và trong thư gửi nhóm. Lỗi: DECISION_NOT_EDITABLE · VALIDATION_FAILED · NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT.

### `DELETE /api/v1/action-items/{id:int}`

*Action* `Delete` · *Quyền* `Lecturer`

FR-TRI-07 · Xoá một mục cần xử lý khỏi nháp.

Xoá CỨNG, khác với dòng biên bản (xoá mềm): một mục chưa bao giờ ra khỏi nháp thì chưa có ai dựa vào nó. Nháp đã gửi duyệt thì không xoá được nữa. Lỗi: DECISION_NOT_EDITABLE · NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT.

### `POST /api/v1/action-items/{id:int}/responses`

*Action* `Respond` · *Quyền* `Student`

FR-TRI-11 · Leader của nhóm trả lời một mục cần xử lý.

Chỉ leader (BR-05): một trả lời là lời của cả nhóm, nên nó phải có một người chịu trách nhiệm. Trước HẠN của mục — hạn riêng nếu có, nếu không thì hạn sửa của quyết định. Một mục bị từ chối nhận trả lời LẠI được nếu còn hạn. Lỗi: ACTION_ITEM_NOT_OPEN_FOR_RESPONSE · ACTION_ITEM_PAST_DUE · DECISION_STATUS_INVALID · VALIDATION_FAILED · NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT.

### `GET /api/v1/action-items/{id:int}/response-artifact/file`

*Action* `DownloadResponseArtifact` · *Quyền* kế thừa lớp controller

FR-TRI-11, FR-TRI-12 · Tải minh chứng mà nhóm đính kèm khi trả lời.

Hội đồng của lượt, GVHD và thành viên nhóm; PM không phụ trách nhóm bị chặn (SCR-53). Quyền đi theo quyết định chứ không theo bộ minh chứng chứa tài liệu, vì nhóm thường đính tài liệu của mốc sau. Trả TỆP nên không có envelope. Lỗi: ARTIFACT_HAS_NO_FILE · ARTIFACT_CHECKSUM_MISMATCH · NOT_FOUND · FORBIDDEN_ASSIGNMENT.

### `POST /api/v1/action-items/{id:int}/verify`

*Action* `Verify` · *Quyền* `Lecturer`

FR-TRI-12 · Xác minh một trả lời.

Một mục `Verified` không còn chặn kết quả theo dõi hạn sửa (BR-30). Lỗi: ACTION_ITEM_NOT_SUBMITTED · NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT.

### `POST /api/v1/action-items/{id:int}/reject`

*Action* `RejectResponse` · *Quyền* `Lecturer`

FR-TRI-12 · Từ chối một trả lời kèm ghi chú.

Ghi chú là BẮT BUỘC ⚠ SRS §5.4 #10: nhóm gửi lại được nếu còn hạn, nên ghi chú là thứ duy nhất nói cho họ biết còn thiếu gì. Lỗi: ACTION_ITEM_NOT_SUBMITTED · VERIFICATION_NOTE_REQUIRED · VALIDATION_FAILED · NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT.

---

## DecisionsController

`/api/v1/decisions` · `DecisionsController.cs` · 12 action · lớp 1: `đã đăng nhập`

TRI · Quyết định mốc, mục cần xử lý và bảng điểm (`docs/api/tri.md`, FR-TRI-06…09, FR-TRI-11…13).

**Đây là nơi BR-28 được ép**: hội đồng chọn kết luận BẰNG hoặc XẤU HƠN gợi ý, không bao giờ tốt hơn — SRS §3.12 nói nguyên văn *"enforced by the backend"*. Phép kiểm sống ở `DecisionWriteGuard`, cùng với BR-32 (nhận định bắt buộc chưa chốt) và BR-35 (kết luận sinh viên không tốt hơn kết luận nhóm).

**Vòng đời `Draft → PendingApproval → Approved → Published` không có đường đi ngược từ `Published`**: một quyết định đã công bố là bản ghi cuối. Kết luận đổi được về sau chỉ qua `effectiveOutcome` (BR-30, job FR-TRI-10) hoặc qua một mốc Council 2 riêng (FR-TRI-14).

**Sinh viên chỉ thấy quyết định ĐÃ CÔNG BỐ** (BR-23), và quyết định chưa công bố trả `404` với họ — biết rằng "đang có một quyết định nhưng bạn chưa được xem" đã là một phần thông tin về kết quả.

**Hai action khai template TUYỆT ĐỐI, nằm ngoài prefix của class**: `GET` và `POST /api/v1/review-sessions/{id}/decision` (FR-TRI-06). Tạo một quyết định phải đi qua LƯỢT vì lúc đó quyết định chưa có id — cùng khuôn với `POST /decisions/{id}/action-items` ở dưới. Chúng ở lại đây chứ không sang `ReviewSessionsController`, `CouncilSessionController` hay `TriangulationController` (ba class còn lại cũng phục vụ `review-sessions`): cả mười action ở đây ghi `MilestoneDecisions` qua cùng một `DecisionWriteGuard`, tách ra là tách luôn chỗ ép BR-28. Precedent của template tuyệt đối: `FrameworksController` (`/api/v1/framework-codes/{code}/history`).

### `GET /api/v1/review-sessions/{id:int}/decision`

*Action* `GetDecision` · *Quyền* kế thừa lớp controller

FR-TRI-06 · Quyết định của một lượt review.

Thành viên hội đồng, GVHD, Program Manager đọc mọi trạng thái; sinh viên của nhóm chỉ đọc được sau khi công bố (BR-23), và `studentOutcomes` chỉ có dòng của chính họ (SCR-57). Lỗi: NOT_FOUND · FORBIDDEN_ROLE.

### `POST /api/v1/review-sessions/{id:int}/decision`

*Action* `CreateDecision` · *Quyền* `Lecturer`

FR-TRI-06 · Tạo nháp quyết định cho một lượt review.

Nháp được tạo với gợi ý đã tính sẵn (FR-TRI-05) và biên bản đã ghép từ các dòng biên bản kèm tên tác giả (FR-OBS-11). Ở mốc không ra kết luận thì mọi cột kết luận trống và BR-28 không áp. Lỗi: DECISION_ALREADY_EXISTS · CONFLICT · NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT.

### `PATCH /api/v1/decisions/{id:int}`

*Action* `UpdateDecision` · *Quyền* `Lecturer`

FR-TRI-06 · Điền hoặc sửa nháp quyết định.

**Chỗ BR-28 chặn.** Kết luận tốt hơn gợi ý bị từ chối; xấu hơn thì phải có lý do; kết luận của từng sinh viên không được tốt hơn kết luận của nhóm (BR-35). Gợi ý được đọc LẠI từ dữ liệu hiện tại, không dùng giá trị đã lưu ở nháp. Lỗi: DECISION_NOT_EDITABLE · OUTCOME_BETTER_THAN_SUGGESTED · OUTCOME_NOTE_REQUIRED · STUDENT_OUTCOME_BETTER_THAN_TEAM · REVISION_PLAN_REQUIRED · OUTCOME_MODE_NOT_CLAIM_CEILING · VALIDATION_FAILED · NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT.

### `POST /api/v1/decisions/{id:int}/submit-for-approval`

*Action* `SubmitForApproval` · *Quyền* `Lecturer`

FR-TRI-06 · Gửi quyết định cho hội đồng duyệt.

**Chỗ BR-32 chặn**: ở mốc ràng buộc, còn nhận định bắt buộc ở `Pending` hoặc `Conflict` thì không gửi duyệt được; ở Review 1 và Review 2 đó chỉ là cảnh báo. Ở mốc ma trận điểm còn phải đủ điểm của MỌI thành viên hội đồng (MSG-TRI-05). Gửi duyệt lại sau một lần từ chối bắt đầu từ bảng chữ ký TRỐNG (BR-09). Lỗi: DECISION_NOT_EDITABLE · MANDATORY_CLAIMS_UNSETTLED · STUDENT_OUTCOMES_INCOMPLETE · REVISION_PLAN_REQUIRED · DEFENSE_SCORES_INCOMPLETE · PASS_THRESHOLD_NOT_CONFIGURED · ROUND_CRITERIA_NOT_CONFIGURED · NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT.

### `POST /api/v1/decisions/{id:int}/approve`

*Action* `Approve` · *Quyền* `Lecturer`

FR-TRI-08 · Duyệt quyết định.

Quyết định thành `Approved` khi MỌI thành viên hội đồng đã duyệt (BR-09) — không phải khi Chủ tịch duyệt, và không theo đa số. Lỗi: DECISION_STATUS_INVALID · DECISION_ALREADY_SIGNED · NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT.

### `POST /api/v1/decisions/{id:int}/reject`

*Action* `Reject` · *Quyền* `Lecturer`

FR-TRI-08 · Từ chối quyết định kèm nhận xét.

Một lần từ chối XOÁ SẠCH mọi chữ ký và trả quyết định về `Draft`: một chữ ký là chữ ký trên MỘT nội dung cụ thể. Nhận xét là BẮT BUỘC — nó là thứ duy nhất nói cho hội đồng biết phải sửa gì. Lỗi: DECISION_STATUS_INVALID · REJECTION_COMMENT_REQUIRED · VALIDATION_FAILED · NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT.

### `POST /api/v1/decisions/{id:int}/publish`

*Action* `Publish` · *Quyền* `Lecturer`

FR-TRI-09 · Công bố quyết định.

Thao tác KHÔNG hoàn lại. Nó đặt kết luận hiệu lực, (ở mốc ma trận điểm) chụp bảng điểm và kết quả từng sinh viên, (ở Review 2) chốt danh sách demo workflow (FR-REG-09), khép các hạng mục Council 2 đã xử lý, rồi thông báo cho nhóm. Công bố muộn hơn hạn của mốc vẫn thành công nhưng cảnh báo Program Manager (BR-29). Lỗi: DECISION_STATUS_INVALID · PASS_THRESHOLD_NOT_CONFIGURED · ROUND_CRITERIA_NOT_CONFIGURED · NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT.

### `GET /api/v1/decisions/{id:int}/minutes-document`

*Action* `GetMinutesDocument` · *Quyền* kế thừa lớp controller

FR-TRI-09 · Biên bản và bảng yêu cầu chỉnh sửa của một quyết định.

Trả văn bản đã dựng để frontend hiện và in; sinh viên chỉ đọc được sau khi công bố (BR-23). Lỗi: NOT_FOUND · FORBIDDEN_ROLE.

### `GET /api/v1/decisions/{id:int}/score-sheet`

*Action* `GetScoreSheet` · *Quyền* kế thừa lớp controller

FR-TRI-13 · Bảng điểm của một quyết định đã công bố.

Đọc từ bảng điểm ĐÃ CHỤP lúc công bố, không tính lại — nhờ vậy con số trên tay sinh viên và con số trong hệ thống là một. Sinh viên chỉ thấy điểm của CHÍNH MÌNH, và không thấy từng thành viên hội đồng đã cho bao nhiêu (BR-23). Lỗi: DECISION_STATUS_INVALID · NOT_FOUND · FORBIDDEN_ROLE.

### `GET /api/v1/decisions/{id:int}/minutes-document/file`

*Action* `DownloadMinutesDocument` · *Quyền* kế thừa lớp controller

FR-TRI-09 · Tải biên bản và bảng yêu cầu chỉnh sửa ra tệp Word.

Cùng dữ liệu và cùng quyền với `GET /decisions/{id}/minutes-document`. Trả TỆP nên không có envelope. Quyết định chưa công bố thì tệp ghi rõ là chưa có hiệu lực. Lỗi: NOT_FOUND · FORBIDDEN_ROLE.

### `GET /api/v1/decisions/{id:int}/score-sheet/file`

*Action* `DownloadScoreSheet` · *Quyền* kế thừa lớp controller

FR-TRI-13 · Tải phiếu điểm của một quyết định đã công bố ra tệp Excel.

Cùng dữ liệu và cùng quyền với `GET /decisions/{id}/score-sheet`: tệp của sinh viên chỉ có dòng của chính họ (BR-23). Trả TỆP nên không có envelope. Lỗi: DECISION_STATUS_INVALID · NOT_FOUND · FORBIDDEN_ROLE.

### `POST /api/v1/decisions/{id:int}/action-items`

*Action* `CreateActionItem` · *Quyền* `Lecturer`

FR-TRI-07 · Thêm một mục cần xử lý vào nháp quyết định.

Mã của mục do server sinh (`AI-01`, `AI-02`…): nó là khoá nghiệp vụ cùng quyết định, nên để client chọn nghĩa là hai người thêm mục cùng lúc sẽ đụng khoá. Chỉ mục `Mandatory` quyết định kết quả theo dõi hạn sửa (BR-30). Lỗi: DECISION_NOT_EDITABLE · VALIDATION_FAILED · NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT.

---

## CarryOversController

`/api/v1/rounds/{roundId:int}` · `CarryOversController.cs` · 3 action · lớp 1: `đã đăng nhập`

TRI · Chuyển hạng mục trượt sang mốc bảo vệ lần hai (`docs/api/tri.md`, FR-TRI-14).

**Council 2 không có tiêu chí riêng.** Nó đánh giá lại ĐÚNG các hạng mục đã trượt, theo khung của mốc NGUỒN — mỗi dòng mang theo `sourceFrameworkId` và phiên bản của nó, đọc qua quyết định nguồn.

**Chuỗi minh chứng được GIỮ, không chép**: hồ sơ Council 2 đọc lại bộ minh chứng đã niêm phong của mốc nguồn, và niêm phong cũ không bao giờ được mở (BR-19).

⚠ Report 3 §5.4 #7 còn mở: Council 2 nhận hạng mục từ HAI mốc nguồn trong khi `AssessmentRounds.SourceRoundId` chỉ trỏ MỘT. Hiện thực không dựa vào cột đó — mỗi hạng mục mang `sourceDecisionId` riêng, nên khi GVHD chốt thì không phải đổi schema.

### `GET /api/v1/rounds/{roundId:int}/carry-over-candidates`

*Action* `GetCandidates` · *Quyền* `ProgramManager`

FR-TRI-14 · Các ứng viên CHƯA chuyển sang Council 2, lọc theo lý do.

Quét các quyết định ĐÃ CÔNG BỐ của cùng kỳ và tìm hai nguồn hợp lệ: kết luận `RetakeDefense2` ở Council 1.1, và kết quả `RetakeDefense2` theo ma trận điểm ở Council 1.2. Dòng đã chuyển rồi vẫn hiện ra với `alreadyTransferred = true` — bỏ hẳn sẽ làm Program Manager không biết nó đã được xử lý hay chưa bao giờ xuất hiện. Lỗi: ROUND_NOT_SECOND_DEFENSE · NOT_FOUND · FORBIDDEN_ROLE.

### `GET /api/v1/rounds/{roundId:int}/carry-overs`

*Action* `List` · *Quyền* `ProgramManager, Lecturer`

FR-TRI-14 · Các hạng mục ĐÃ chuyển sang một mốc Council 2.

Program Manager quản danh sách; hội đồng của mốc Council 2 cũng đọc được để biết họ đánh giá lại những gì. Lỗi: NOT_FOUND · FORBIDDEN_ROLE.

### `POST /api/v1/rounds/{roundId:int}/carry-overs`

*Action* `Create` · *Quyền* `ProgramManager`

FR-TRI-14 · Chuyển các hạng mục trượt sang mốc Council 2.

Chỉ `ProgramManager`: chuyển hạng mục là quyết định vận hành của chương trình, không phải của một hội đồng cụ thể. Nguồn phải là một quyết định ĐÃ CÔNG BỐ — trước khi công bố thì kết luận còn sửa được. Trạng thái ban đầu là `Pending`, hoặc `Scheduled` nếu nhóm đã có lượt ở mốc đích. Nhóm và GVHD được thông báo. Lỗi: ROUND_NOT_SECOND_DEFENSE · SOURCE_DECISION_NOT_PUBLISHED · CARRY_OVER_ALREADY_EXISTS · VALIDATION_FAILED · NOT_FOUND · FORBIDDEN_ROLE.
