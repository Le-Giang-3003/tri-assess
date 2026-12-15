# Ghi chú endpoint — SCH · Xếp lịch hội đồng

> **File này được SINH RA — đừng sửa tay.** Nguồn là XML doc comment của từng action trong
> `backend/src/TriAssess.Api/Controllers/`. Sửa comment trong code rồi sinh lại:
>
> ```powershell
> node docs/api/build-endpoint-notes.mjs
> ```

**7 controller class · 26 action.** Mục lục cả 220 action: [`endpoint-notes.md`](../endpoint-notes.md). Hợp đồng HTTP đầy đủ của module này — request body, response body, mã lỗi, TypeScript interface — ở [`docs/api/sch.md`](../sch.md), và **nó đúng khi hai bên lệch**.

| Controller | Route gốc | Action |
| --- | --- | ---: |
| [`CouncilSlotsController`](#councilslotscontroller) | `/api/v1/council-slots` | 1 |
| [`CouncilsController`](#councilscontroller) | `/api/v1/councils` | 4 |
| [`ReviewSessionsController`](#reviewsessionscontroller) | `/api/v1/review-sessions` | 2 |
| [`RoomsController`](#roomscontroller) | `/api/v1/rooms` | 3 |
| [`RoundSchedulingController`](#roundschedulingcontroller) | `/api/v1/rounds` | 12 |
| [`ScheduleRunsController`](#schedulerunscontroller) | `/api/v1/schedule-runs` | 2 |
| [`SlotTemplatesController`](#slottemplatescontroller) | `/api/v1/slot-templates` | 2 |

---

## CouncilSlotsController

`/api/v1/council-slots` · `CouncilSlotsController.cs` · 1 action · lớp 1: `ProgramManager`

SCH · Một council slot — `docs/api/sch.md` (FR-SCH-09).

### `PUT /api/v1/council-slots/{id:int}/room`

*Action* `AssignRoom` · *Quyền* kế thừa lớp controller

FR-SCH-09 · Gán hoặc bỏ phòng của một council slot, và đặt link họp.

Gán tay tồn tại song song với pha 2 tự động vì phòng được cấp dần (BR-16). Lỗi: VALIDATION_FAILED · ROOM_INACTIVE · ROOM_OCCUPIED · ROUND_CLOSED · NOT_FOUND · FORBIDDEN_ROLE.

---

## CouncilsController

`/api/v1/councils` · `CouncilsController.cs` · 4 action · lớp 1: `ProgramManager`

SCH · Một hội đồng — `docs/api/sch.md` (FR-SCH-07, FR-SCH-13).

### `GET /api/v1/councils/{id:int}`

*Action* `Get` · *Quyền* kế thừa lớp controller

FR-SCH-07 · Chi tiết một hội đồng.

Lỗi: NOT_FOUND · FORBIDDEN_ROLE.

### `PATCH /api/v1/councils/{id:int}`

*Action* `Update` · *Quyền* kế thừa lớp controller

FR-SCH-07 · Sửa mã hội đồng, hoặc thay CẢ tập thành viên khi hội đồng chưa có lượt nào.

Hội đồng ĐÃ CÓ lượt thì thay người qua `PUT /councils/{id}/members/{lecturerId}` (FR-SCH-13) — đường đó bắt buộc có lý do và gửi thông báo. Lỗi: VALIDATION_FAILED · COUNCIL_CODE_TAKEN · COUNCIL_HAS_SESSIONS · SCHEDULE_CONSTRAINT_VIOLATED · ROUND_CLOSED · NOT_FOUND · FORBIDDEN_ROLE.

### `DELETE /api/v1/councils/{id:int}`

*Action* `Delete` · *Quyền* kế thừa lớp controller

FR-SCH-07 · Xoá một hội đồng CHƯA có lượt review nào.

Lỗi: COUNCIL_HAS_SESSIONS · ROUND_CLOSED · NOT_FOUND · FORBIDDEN_ROLE.

### `PUT /api/v1/councils/{id:int}/members/{lecturerId:int}`

*Action* `ReplaceMember` · *Quyền* kế thừa lớp controller

FR-SCH-13 · Thay MỘT thành viên hội đồng. Chỉ khi MỌI lượt của hội đồng còn `Scheduled`.

Bắt buộc có lý do; thông báo cho người cũ, người mới và các nhóm liên quan ⚠ SRS v1.0 §5.3 #10 (Report 3 bỏ). Lỗi: VALIDATION_FAILED · COUNCIL_NOT_REPLACEABLE · SCHEDULE_CONSTRAINT_VIOLATED · ROUND_CLOSED · NOT_FOUND · FORBIDDEN_ROLE.

---

## ReviewSessionsController

`/api/v1/review-sessions` · `ReviewSessionsController.cs` · 2 action · lớp 1: `ProgramManager`

SCH · Một lượt review — `docs/api/sch.md` (FR-SCH-07, FR-SCH-12).

Các thao tác MỞ, KHOÁ và ĐÓNG một lượt thuộc FR-OBS-10 (module OBS), không ở đây: chúng do thành viên hội đồng thực hiện, còn mọi thứ ở controller này là của PM.

### `PUT /api/v1/review-sessions/{id:int}/slot`

*Action* `MoveToSlot` · *Quyền* kế thừa lớp controller

FR-SCH-07, FR-SCH-12 · Chuyển một lượt sang council slot khác và TÍNH LẠI `LockAt`.

Response bật `submissionKeptSealed` khi bộ minh chứng đã niêm phong nên `LockAt` giữ nguyên (BR-19) — frontend phải cảnh báo PM rằng nhóm vẫn được chấm trên bản đã niêm phong. Lỗi: VALIDATION_FAILED · SESSION_ALREADY_COMPLETED · SESSION_ALREADY_CANCELLED · SCHEDULE_CONSTRAINT_VIOLATED · TIME_SLOT_NOT_IN_ROUND · ROUND_CLOSED · NOT_FOUND · FORBIDDEN_ROLE.

### `POST /api/v1/review-sessions/{id:int}/cancel`

*Action* `Cancel` · *Quyền* kế thừa lớp controller

FR-SCH-12 · Huỷ một lượt review, BẮT BUỘC kèm lý do.

Điều kiện *"không huỷ khi quyết định của mốc đã Approved/Published"* được ép ở `CancelReviewSessionCommandHandler`, tra `MilestoneDecisions` theo khoá nghiệp vụ `(TeamId, RoundId)` chứ không theo lượt: một mốc có nhiều lượt nhưng một quyết định. Lỗi: VALIDATION_FAILED · SESSION_ALREADY_COMPLETED · SESSION_ALREADY_CANCELLED · SESSION_DECISION_ALREADY_APPROVED · ROUND_CLOSED · NOT_FOUND · FORBIDDEN_ROLE.

---

## RoomsController

`/api/v1/rooms` · `RoomsController.cs` · 3 action · lớp 1: `đã đăng nhập`

SCH · Danh mục phòng review — `docs/api/sch.md` (FR-SCH-08, BR-16).

Không có endpoint xoá: tiêu chí chấp nhận của FR-SCH-08 là *"vô hiệu hoá, không xoá"* — lịch của một mốc đã đóng vẫn phải đọc được tên phòng.

### `GET /api/v1/rooms`

*Action* `List` · *Quyền* kế thừa lớp controller

FR-SCH-08 · Danh mục phòng.

`400` ở đây chỉ đến từ model binding — `includeInactive` không phải boolean.

Không có `FORBIDDEN_ROLE` và cũng không có `FORBIDDEN_ASSIGNMENT`: endpoint mở cho mọi người đã đăng nhập nên lớp 1 không chặn ai, và không có phân công nào để kiểm. Ma trận allow/deny của NFR-05 cho endpoint này vì vậy chỉ có hai ô, không phải bốn. Lỗi: VALIDATION_FAILED · ACCOUNT_INACTIVE · PRIVACY_NOTICE_REQUIRED.

### `POST /api/v1/rooms`

*Action* `Create` · *Quyền* `ProgramManager`

FR-SCH-08 · Thêm một phòng. Thêm được bất kỳ lúc nào, kể cả sau khi công bố lịch (BR-16).

Lỗi: VALIDATION_FAILED · ROOM_CODE_TAKEN · FORBIDDEN_ROLE.

### `PATCH /api/v1/rooms/{id:int}`

*Action* `Update` · *Quyền* `ProgramManager`

FR-SCH-08 · Sửa hoặc VÔ HIỆU HOÁ một phòng.

Lỗi: VALIDATION_FAILED · ROOM_CODE_TAKEN · NOT_FOUND · FORBIDDEN_ROLE.

---

## RoundSchedulingController

`/api/v1/rounds` · `RoundSchedulingController.cs` · 12 action · lớp 1: `đã đăng nhập`

SCH · Mọi thứ của việc xếp lịch mà gắn với MỘT MỐC — `docs/api/sch.md` (FR-SCH-02…07, 09, 10).

Tách khỏi `RoundsController` (cấu hình và vòng đời mốc, FR-ACD-04 và FR-ACD-08) dù cùng tiền tố `/rounds`: hai nhóm endpoint này thuộc hai module, hai chủ sở hữu tài liệu và hai tập quy tắc. Routing của ASP.NET theo TEMPLATE nên hai controller chia một tiền tố là bình thường.

**Phân quyền hai lớp** (NFR-05): lớp 1 là `[Authorize(Roles = …)]` ở từng action, lớp 2 là assignment guard trong handler — `+leader(team)` cho lịch rảnh của nhóm, và `+member/+supervisor` cho đường đọc.

### `GET /api/v1/rounds/{id:int}/time-slots`

*Action* `ListTimeSlots` · *Quyền* kế thừa lớp controller

FR-SCH-02 · Slot của một mốc. Mọi người đăng nhập đọc được.

Lỗi: NOT_FOUND.

### `POST /api/v1/rounds/{id:int}/time-slots`

*Action* `GenerateTimeSlots` · *Quyền* `ProgramManager`

FR-SCH-02 · Sinh slot cho các ngày review được chọn — 5 slot mỗi ngày (BR-10).

Idempotent: gọi lại với một ngày đã có slot thì ngày đó được bỏ qua, không sinh trùng. Lỗi: VALIDATION_FAILED · NO_ACTIVE_SLOT_TEMPLATE · TIME_SLOTS_LOCKED · NOT_FOUND · FORBIDDEN_ROLE.

### `GET /api/v1/rounds/{id:int}/my-availability`

*Action* `GetMyAvailability` · *Quyền* `Lecturer`

FR-SCH-03 · Lịch rảnh của CHÍNH người gọi ở một mốc.

Lỗi: NOT_FOUND · FORBIDDEN_ROLE.

### `PUT /api/v1/rounds/{id:int}/my-availability`

*Action* `ReplaceMyAvailability` · *Quyền* `Lecturer`

FR-SCH-03 · Khai CẢ tập slot rảnh của mình. KHÔNG giới hạn số slot (BR-03).

Lỗi: VALIDATION_FAILED · SLOT_REGISTRATION_CLOSED · SLOT_REGISTRATION_DEADLINE_PASSED · TIME_SLOT_NOT_IN_ROUND · NOT_FOUND · FORBIDDEN_ROLE.

### `GET /api/v1/rounds/{id:int}/teams/{teamId:int}/availability`

*Action* `GetTeamAvailability` · *Quyền* kế thừa lớp controller

FR-SCH-04 · Lịch rảnh của một nhóm. Thành viên nhóm, GVHD và PM đọc được.

Lỗi: NOT_FOUND · FORBIDDEN_ROLE.

### `PUT /api/v1/rounds/{id:int}/teams/{teamId:int}/availability`

*Action* `ReplaceTeamAvailability` · *Quyền* `Student`

FR-SCH-04 · Leader khai lịch rảnh của nhóm: ĐÚNG `requiredSlotCount` slot, một transaction (BR-04).

Lỗi: VALIDATION_FAILED · TEAM_SLOT_COUNT_INVALID · SLOT_REGISTRATION_CLOSED · SLOT_REGISTRATION_DEADLINE_PASSED · TIME_SLOT_NOT_IN_ROUND · NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT.

### `GET /api/v1/rounds/{id:int}/schedule-runs`

*Action* `ListScheduleRuns` · *Quyền* `ProgramManager`

FR-SCH-06 · Các lần chạy xếp lịch của một mốc — màn hình SO SÁNH phương án.

Lỗi: NOT_FOUND · FORBIDDEN_ROLE.

### `POST /api/v1/rounds/{id:int}/schedule-runs`

*Action* `StartScheduleRun` · *Quyền* `ProgramManager`

FR-SCH-05 · Chạy xếp lịch pha 1. BẤT ĐỒNG BỘ: trả `202`, client poll `GET /schedule-runs/{id}`.

Chạy bao nhiêu lần cũng được — mỗi lần là một PHƯƠNG ÁN. Chỉ việc áp dụng mới bị giới hạn một lần mỗi pha (FR-SCH-06). Lỗi: VALIDATION_FAILED · ROUND_NOT_SCHEDULING · NOT_FOUND · FORBIDDEN_ROLE.

### `POST /api/v1/rounds/{id:int}/room-assignment-runs`

*Action* `StartRoomAssignmentRun` · *Quyền* `ProgramManager`

FR-SCH-09 · Chạy gán phòng pha 2. BẤT ĐỒNG BỘ như pha 1.

Chạy được cả sau khi lịch đã công bố — phòng thêm được sau (BR-16). Lỗi: SCHEDULE_PHASE1_NOT_APPLIED · ROUND_CLOSED · NOT_FOUND · FORBIDDEN_ROLE.

### `GET /api/v1/rounds/{id:int}/councils`

*Action* `ListCouncils` · *Quyền* `ProgramManager`

FR-SCH-05, FR-SCH-07 · Hội đồng của một mốc kèm thành viên, slot, phòng và lượt.

Lỗi: NOT_FOUND · FORBIDDEN_ROLE.

### `POST /api/v1/rounds/{id:int}/councils`

*Action* `CreateCouncil` · *Quyền* `ProgramManager`

FR-SCH-07 · Lập một hội đồng và xếp nhóm THỦ CÔNG, qua cùng bộ kiểm tra với FR-SCH-05.

Lỗi: VALIDATION_FAILED · COUNCIL_CODE_TAKEN · SCHEDULE_CONSTRAINT_VIOLATED · TIME_SLOT_NOT_IN_ROUND · ROUND_CLOSED · NOT_FOUND · FORBIDDEN_ROLE.

### `POST /api/v1/rounds/{id:int}/schedule/publish`

*Action* `PublishSchedule` · *Quyền* `ProgramManager`

FR-SCH-10 · Công bố lịch: thông báo cho MỌI người liên quan và chuyển mốc `Scheduling → Submission` (mở cửa sổ nộp).

Gán phòng KHÔNG phải điều kiện (BR-16) — response trả `councilSlotsWithoutRoom` để frontend nhắc, không để chặn. Lỗi: ROUND_NOT_SCHEDULING · SCHEDULE_NOT_READY_TO_PUBLISH · NOT_FOUND · FORBIDDEN_ROLE.

---

## ScheduleRunsController

`/api/v1/schedule-runs` · `ScheduleRunsController.cs` · 2 action · lớp 1: `ProgramManager`

SCH · Một lần chạy xếp lịch — `docs/api/sch.md` (FR-SCH-05, FR-SCH-06).

### `GET /api/v1/schedule-runs/{id:int}`

*Action* `Get` · *Quyền* kế thừa lớp controller

FR-SCH-05 · Chi tiết một lần chạy. Client POLL endpoint này tới khi `status` khác `Running`.

`log` được hiện NGUYÊN VĂN cho PM khi `status = Infeasible`: FR-SCH-05 đòi *"giải thích được khi vô nghiệm"*. Lỗi: NOT_FOUND · FORBIDDEN_ROLE.

### `POST /api/v1/schedule-runs/{id:int}/apply`

*Action* `Apply` · *Quyền* kế thừa lớp controller

FR-SCH-06 · Áp dụng MỘT lần chạy: biến phương án thành lịch thật và tính `LockAt` (BR-18).

Áp dụng KHÔNG chuyển trạng thái mốc — việc đó thuộc `POST /rounds/{id}/schedule/publish` (FR-SCH-10 [v1.1]). Lỗi: SCHEDULE_RUN_NOT_SUCCEEDED · SCHEDULE_RUN_ALREADY_APPLIED · SCHEDULE_PHASE_ALREADY_APPLIED · SCHEDULE_CONSTRAINT_VIOLATED · NOT_FOUND · FORBIDDEN_ROLE · CONFLICT.

---

## SlotTemplatesController

`/api/v1/slot-templates` · `SlotTemplatesController.cs` · 2 action · lớp 1: `đã đăng nhập`

SCH · Khuôn giờ của một ngày review — `docs/api/sch.md` (FR-SCH-01, BR-10).

Ghi là của **Admin**, không phải PM: giờ làm việc của cơ sở là cấu hình VẬN HÀNH KỸ THUẬT, không phải cấu hình nghiệp vụ đánh giá (phiếu v1.1 §3.2c). Đây là một trong rất ít chỗ của hệ thống mà Admin ghi dữ liệu nghiệp vụ.

Đọc mở cho mọi người đăng nhập: PM cần biết khuôn nào đang bật để chọn ngày review (FR-SCH-02), và giảng viên thấy giờ của từng slot khi khai lịch rảnh.

### `GET /api/v1/slot-templates`

*Action* `List` · *Quyền* kế thừa lớp controller

FR-SCH-01 · Khuôn slot trong ngày, kể cả khuôn đã tắt.

Không nhận tham số nào nên không có `400`.

Không có `FORBIDDEN_ROLE` và cũng không có `FORBIDDEN_ASSIGNMENT`: endpoint mở cho mọi người đã đăng nhập nên lớp 1 không chặn ai, và không có phân công nào để kiểm. Ma trận allow/deny của NFR-05 cho endpoint này vì vậy chỉ có hai ô, không phải bốn. Lỗi: ACCOUNT_INACTIVE · PRIVACY_NOTICE_REQUIRED.

### `PUT /api/v1/slot-templates`

*Action* `Replace` · *Quyền* `Admin`

FR-SCH-01 · Thay CẢ khuôn slot. Slot ĐÃ SINH không bị ảnh hưởng.

Lỗi: VALIDATION_FAILED · SLOT_TEMPLATE_OVERLAP · FORBIDDEN_ROLE · PRIVACY_NOTICE_REQUIRED.
