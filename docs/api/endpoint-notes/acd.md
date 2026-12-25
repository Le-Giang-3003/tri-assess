# Ghi chú endpoint — ACD · Kỳ học, lớp, nhóm, mốc

> **File này được SINH RA — đừng sửa tay.** Nguồn là XML doc comment của từng action trong
> `backend/src/TriAssess.Api/Controllers/`. Sửa comment trong code rồi sinh lại:
>
> ```powershell
> node docs/api/build-endpoint-notes.mjs
> ```

**5 controller class · 30 action.** Mục lục cả 223 action: [`endpoint-notes.md`](../endpoint-notes.md). Hợp đồng HTTP đầy đủ của module này — request body, response body, mã lỗi, TypeScript interface — ở [`docs/api/acd.md`](../acd.md), và **nó đúng khi hai bên lệch**.

| Controller | Route gốc | Action |
| --- | --- | ---: |
| [`ImportBatchesController`](#importbatchescontroller) | `/api/v1/import-batches` | 1 |
| [`PeopleLookupController`](#peoplelookupcontroller) | `/api/v1/people-lookup` | 1 |
| [`RoundsController`](#roundscontroller) | `/api/v1/rounds` | 8 |
| [`TeamsController`](#teamscontroller) | `/api/v1/teams` | 3 |
| [`TermsController`](#termscontroller) | `/api/v1/terms` | 17 |

---

## ImportBatchesController

`/api/v1/import-batches` · `ImportBatchesController.cs` · 1 action · lớp 1: `Admin, ProgramManager`

ACD · Tra cứu trạng thái một lần import — api doc §4.2 (FR-ACD-02, FR-ACD-06).

Tách khỏi `TermsController` vì api doc đặt nó ở `/import-batches/{id}`: một lần import danh sách giảng viên không thuộc kỳ nào, nên route theo kỳ sẽ sai với FR-ACD-06.

### `GET /api/v1/import-batches/{id:int}`

*Action* `Get` · *Quyền* kế thừa lớp controller

FR-ACD-02, 06 · Trạng thái một lần import kèm LỖI THEO DÒNG. Đây là endpoint client poll sau khi nhận `202`.

`status = Completed` KHÔNG có nghĩa là mọi dòng đều vào được: xem `succeededRows`, `failedRows` và `errors`. Lỗi: FORBIDDEN_ROLE · NOT_FOUND.

---

## PeopleLookupController

`/api/v1/people-lookup` · `PeopleLookupController.cs` · 1 action · lớp 1: `ProgramManager`

ACD · Tra cứu người để phân công — docs/api/acd.md (FR-ACD-03 bổ trợ).

Tách khỏi `/users` có chủ ý. `/users` là danh bạ QUẢN TRỊ của Admin: nó trả role, trạng thái tài khoản, GitHub username. Picker của PM chỉ cần đủ để chọn một người, nên endpoint này trả bốn field `{ id, fullName, email, code }` và không mở thêm gì — mở rộng nó là cấp cho PM một phần danh bạ quản trị mà `/users` đang chặn bằng lớp 1.

### `GET /api/v1/people-lookup`

*Action* `Find` · *Quyền* kế thừa lớp controller

FR-ACD-03 · Tìm sinh viên hoặc giảng viên theo tên, email hoặc mã hồ sơ.

Chỉ tài khoản đang hoạt động và có đúng loại hồ sơ (`kind`). Trả TỐI ĐA 10 dòng, sắp theo tên rồi ID — không phân trang, vì đây là picker gõ-để-tìm chứ không phải danh sách: gõ thêm ký tự là cách thu hẹp, không phải lật trang. Không khớp thì `data` là mảng rỗng, KHÔNG phải 404. Lỗi: VALIDATION_FAILED · FORBIDDEN_ROLE.

---

## RoundsController

`/api/v1/rounds` · `RoundsController.cs` · 8 action · lớp 1: `đã đăng nhập`

ACD · Cấu hình và vòng đời của một mốc — api doc §4.2 (FR-ACD-04, FR-ACD-08).

Ghi là của `ProgramManager` (SRS 1.1: cấu hình nghiệp vụ thuộc PM, Admin chỉ vận hành kỹ thuật). Đọc mở cho mọi người đăng nhập, vì "mốc nào đang mở" là thứ mọi vai cần biết.

Vòng đời mốc áp dụng NGUYÊN VẸN cho cả 5 loại mốc (FR-ACD-08 [v1.1]): không có endpoint nào ở đây rẽ nhánh theo `MilestoneType`.

### `GET /api/v1/rounds/{id:int}`

*Action* `Get` · *Quyền* kế thừa lớp controller

FR-ACD-04 · Chi tiết một mốc kèm vai hội đồng, tài liệu bắt buộc và khung.

Lỗi: NOT_FOUND.

### `PATCH /api/v1/rounds/{id:int}`

*Action* `Update` · *Quyền* `ProgramManager`

FR-ACD-04 · Sửa cấu hình một mốc. CHỈ khi mốc còn `Draft` hoặc `SlotRegistration`.

Mốc `SecondDefense` KHÔNG có `frameworkId` mà có `sourceRoundId` (SRS §5.5.1) ⚠ SRS §5.4 #7. Lỗi: VALIDATION_FAILED · ROUND_NOT_CONFIGURABLE · ROUND_CLOSED · ROUND_SEQUENCE_TAKEN · FRAMEWORK_NOT_PUBLISHED · FRAMEWORK_MILESTONE_TYPE_MISMATCH · FRAMEWORK_NOT_ALLOWED_FOR_SECOND_DEFENSE · SOURCE_ROUND_REQUIRED · SOURCE_ROUND_NOT_ALLOWED · SOURCE_ROUND_NOT_IN_SAME_TERM · SOURCE_ROUND_NOT_BINDING · FORBIDDEN_ROLE · NOT_FOUND.

### `PUT /api/v1/rounds/{id:int}/council-roles`

*Action* `ReplaceCouncilRoles` · *Quyền* `ProgramManager`

FR-ACD-04 · Thay cả thành phần hội đồng của mốc — chỗ hiện thực *"hội đồng động"*.

Mốc mới nhận mặc định của BR-09: Review 1 và Review 2 hai phản biện, Council 1.1 ba phản biện, Council 1.2 và Council 2 một Chủ tịch, một Thư ký và ba phản biện. Đó là dữ liệu nên PM sửa được ở đây mà không cần redeploy (NFR-21). Lỗi: VALIDATION_FAILED · ROUND_NOT_CONFIGURABLE · ROUND_CLOSED · FORBIDDEN_ROLE · NOT_FOUND.

### `GET /api/v1/rounds/{id:int}/required-artifact-types`

*Action* `GetRequiredArtifactTypes` · *Quyền* kế thừa lớp controller

FR-ACD-04 · Tập tài liệu bắt buộc của mốc, kèm danh mục tag đang hoạt động để chọn.

Lỗi: NOT_FOUND.

### `PUT /api/v1/rounds/{id:int}/required-artifact-types`

*Action* `ReplaceRequiredArtifactTypes` · *Quyền* `ProgramManager`

FR-ACD-04 [v1.1] · Thay CẢ tập tài liệu bắt buộc của mốc. Chỉ tag đang hoạt động.

Tập này quyết định `Submissions.IsIncomplete` tại `LockAt` (FR-EVD-05), nên nó chỉ sửa được khi mốc còn `Draft`/`SlotRegistration` ⚠ SRS §5.4 #6. Lỗi: VALIDATION_FAILED · ARTIFACT_TYPE_INACTIVE · ROUND_NOT_CONFIGURABLE · ROUND_CLOSED · FORBIDDEN_ROLE · NOT_FOUND.

### FR-ACD-08 · Vòng đời mốc

#### `GET /api/v1/rounds/{id:int}/transitions/preflight`

*Action* `PreflightTransition` · *Quyền* `ProgramManager`

FR-ACD-08 · Kiểm TRƯỚC điều kiện chuyển trạng thái. KHÔNG chuyển gì.

Trả về các bước đi được từ trạng thái hiện tại, mỗi bước kèm danh sách điều kiện. Mục có `status = Deferred` là điều kiện CHƯA KIỂM ĐƯỢC vì thuộc module SCH hoặc TRI chưa hiện thực — chúng không chặn bước chuyển, và `pendingFunction` nói FR nào sẽ cấp dữ liệu. Lỗi: FORBIDDEN_ROLE · NOT_FOUND.

#### `POST /api/v1/rounds/{id:int}/transitions`

*Action* `Transition` · *Quyền* `ProgramManager`

FR-ACD-08 · Chuyển trạng thái mốc. KHÔNG nhảy cóc; quay lui chỉ `SlotRegistration → Draft` và phải có lý do.

Ba lý do từ chối có ba mã riêng: `423 ROUND_CLOSED` (mốc đã khoá sổ), `409 TRANSITION_NOT_ALLOWED` (nhảy cóc), và `409 TRANSITION_PRECONDITIONS_NOT_MET` kèm `blockers` liệt kê mục còn thiếu. Lỗi: VALIDATION_FAILED · ROUND_CLOSED · TRANSITION_NOT_ALLOWED · TRANSITION_PRECONDITIONS_NOT_MET · FORBIDDEN_ROLE · NOT_FOUND.

#### `GET /api/v1/rounds/{id:int}/progress`

*Action* `GetProgress` · *Quyền* `ProgramManager`

FR-RPT-01 · Bảng tiến độ của một mốc: slot, bộ minh chứng, quan sát, xung đột, quyết định, kết luận (`SCR-27`).

Chỉ `ProgramManager` — `SCR-27` trong bảng Screen Authorization chỉ có một dấu X. Không có lớp 2 của `NFR-05`, và đó là đúng: bảng tiến độ là cái nhìn toàn mốc, không thuộc nhóm hay hội đồng nào, nên không có phân công nào để kiểm. Lỗi: NOT_FOUND · FORBIDDEN_ROLE.

---

## TeamsController

`/api/v1/teams` · `TeamsController.cs` · 3 action · lớp 1: `đã đăng nhập`

ACD · Một nhóm — api doc §4.2 (FR-ACD-03, FR-ACD-05).

Controller này có HAI mức phân quyền khác nhau, và đó là chỗ LỚP 2 của NFR-05 xuất hiện lần đầu trong hệ thống:

• `PATCH /teams/{id}` là của `ProgramManager` — lớp 1 (account role) là đủ.

• `PATCH /teams/{id}/description` là của `Student` **và** phải là LEADER của chính nhóm đó (BR-05). Role mở cửa, phân công mới quyết định — hai lớp trả hai mã lỗi khác nhau, `FORBIDDEN_ROLE` và `FORBIDDEN_ASSIGNMENT`, và NFR-05 yêu cầu test phủ cả hai.

### `GET /api/v1/teams/{id:int}`

*Action* `Get` · *Quyền* kế thừa lớp controller

FR-ACD-03 · Chi tiết một nhóm kèm thành viên và GVHD.

Mở cho mọi người đăng nhập: thành viên nhóm cần xem nhóm mình, hội đồng cần xem nhóm mình chấm, và danh sách đề tài của một kỳ không phải thông tin bí mật trong trường.

**Nhưng định danh cá nhân thì có.** `studentCode`, `lecturerCode` và `email` chỉ trả cho PM, Admin, thành viên nhóm, GVHD của nhóm và thành viên hội đồng của một lượt còn hiệu lực của nhóm; người khác nhận `null` ở ba field đó. Đây là LỚP 2 của `NFR-05` cho FR-ACD-03, hiện thực ở `TeamIdentifierVisibility` — che chứ không chặn, nên hợp đồng `any` của `docs/api/acd.md` không đổi.

Lỗi: NOT_FOUND.

### `PATCH /api/v1/teams/{id:int}`

*Action* `Update` · *Quyền* `ProgramManager`

FR-ACD-03 · Sửa tên, trạng thái và thành phần nhóm. CHỈ trước khi mốc đầu tiên của kỳ mở đăng ký slot.

Lỗi: VALIDATION_FAILED · TEAM_COMPOSITION_LOCKED · TEAM_LEADER_REQUIRED · TEAM_TOO_MANY_SUPERVISORS · TEAM_PRIMARY_SUPERVISOR_REQUIRED · STUDENT_ALREADY_IN_TEAM · FORBIDDEN_ROLE · NOT_FOUND.

### `PATCH /api/v1/teams/{id:int}/description`

*Action* `UpdateDescription` · *Quyền* `Student`

FR-ACD-05 · Leader sửa mô tả đề tài của nhóm mình. Độ ưu tiên `Could`.

Endpoint ĐẦU TIÊN của hệ thống dùng assignment guard: role `Student` là lớp 1, "phải là leader của chính nhóm này" là lớp 2 (BR-05). Lỗi: FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT · NOT_FOUND.

---

## TermsController

`/api/v1/terms` · `TermsController.cs` · 17 action · lớp 1: `đã đăng nhập`

ACD · Kỳ học và những gì khai theo kỳ: các phần OGA, import, nhóm, chuỗi mốc — api doc §4.2 (FR-ACD-01, 02, 03, 04, 06, 07, 09).

**Phân quyền của controller này là `ProgramManager`, không phải `Admin`** — SRS 1.1 chuyển cấu hình nghiệp vụ (kỳ, OGA, khung, chuỗi mốc) từ ADM sang PM, vì phiếu v1.1 §3.2c giao Admin CHỈ phần vận hành kỹ thuật. Ngoại lệ duy nhất là import danh sách giảng viên: FR-ACD-06 cho cả `Admin` và `ProgramManager`.

Các endpoint ĐỌC mở cho mọi người đã đăng nhập: GVHD cần trọng số OGA để hiểu điểm mình nhập (FR-OBS-03), sinh viên cần biết mốc nào đang mở. Lọc dữ liệu vẫn áp tại chỗ sinh dữ liệu (NFR-05) — ở đây không có gì để lọc vì kỳ và mốc là cấu hình công khai trong trường.

### FR-ACD-01 · Kỳ học

#### `GET /api/v1/terms`

*Action* `List` · *Quyền* kế thừa lớp controller

FR-ACD-01 · Danh sách kỳ học. Mọi người đăng nhập đều đọc được.

Lỗi: VALIDATION_FAILED.

#### `GET /api/v1/terms/{id:int}`

*Action* `Get` · *Quyền* kế thừa lớp controller

FR-ACD-01 · Chi tiết một kỳ.

Lỗi: NOT_FOUND.

#### `POST /api/v1/terms`

*Action* `Create` · *Quyền* `ProgramManager`

FR-ACD-01 · Tạo một kỳ. Bảy phần OGA của syllabus được SEED luôn cho kỳ đó (FR-ACD-07).

Lỗi: VALIDATION_FAILED · TERM_CODE_TAKEN · BASELINE_DEADLINE_OUTSIDE_TERM · FORBIDDEN_ROLE.

#### `PATCH /api/v1/terms/{id:int}`

*Action* `Update` · *Quyền* `ProgramManager`

FR-ACD-01 · Sửa một kỳ, gồm ĐẶT và GIA HẠN hạn chốt baseline.

Lỗi: VALIDATION_FAILED · BASELINE_DEADLINE_OUTSIDE_TERM · FORBIDDEN_ROLE · NOT_FOUND.

#### `DELETE /api/v1/terms/{id:int}`

*Action* `Delete` · *Quyền* `ProgramManager`

FR-ACD-01 · Xoá một kỳ. CHỈ khi kỳ chưa có nhóm nào.

Lỗi: TERM_HAS_TEAMS · FORBIDDEN_ROLE · NOT_FOUND.

### FR-ACD-07 · Các phần OGA

#### `GET /api/v1/terms/{id:int}/oga-components`

*Action* `GetOgaComponents` · *Quyền* kế thừa lớp controller

FR-ACD-07 · Bảy phần OGA của kỳ kèm trạng thái khoá. Mọi người đăng nhập đọc được: GVHD cần trọng số và điểm sàn để hiểu điểm mình nhập (FR-OBS-03).

Lỗi: NOT_FOUND.

#### `PUT /api/v1/terms/{id:int}/oga-components`

*Action* `ReplaceOgaComponents` · *Quyền* `ProgramManager`

FR-ACD-07 · Thay cả bộ phần OGA. Tổng trọng số phải bằng 100.

Lỗi: VALIDATION_FAILED · OGA_WEIGHT_SUM_INVALID · OGA_COMPONENTS_LOCKED · FORBIDDEN_ROLE · NOT_FOUND.

### FR-ACD-02, 06 · Import

#### `POST /api/v1/terms/{id:int}/imports/lecturers`

*Action* `ImportLecturers` · *Quyền* `Admin, ProgramManager`

FR-ACD-06 · Import danh sách giảng viên. BẤT ĐỒNG BỘ: trả `202` kèm id của lần import, client poll `GET /import-batches/{id}`.

Cả `Admin` và `ProgramManager` — đây là ngoại lệ duy nhất trong controller này, theo đúng actor của FR-ACD-06.

Cột bắt buộc trong file: `email`, `lecturerCode`, `fullName`; tuỳ chọn `department`. Tên cột được so sau khi bỏ khoảng trắng và hạ chữ thường.

Lỗi: VALIDATION_FAILED · IMPORT_FILE_REQUIRED · UNSUPPORTED_MEDIA_TYPE · PAYLOAD_TOO_LARGE · FORBIDDEN_ROLE · NOT_FOUND.

#### `POST /api/v1/terms/{id:int}/imports/teams`

*Action* `ImportTeams` · *Quyền* `ProgramManager`

FR-ACD-02 · Import danh sách nhóm của một kỳ. BẤT ĐỒNG BỘ như trên; báo lỗi THEO DÒNG và dòng hợp lệ vẫn được import.

MỘT DÒNG = MỘT SINH VIÊN. Cột bắt buộc: `projectCode`, `nameEn`, `studentEmail`, `studentCode`, `studentFullName`, `isLeader`; tuỳ chọn `nameVi`, `description`, `major`, `cohort`, `supervisorEmail`, `secondSupervisorEmail`.

GVHD phải ĐÃ được import bằng FR-ACD-06 — file nhóm không tạo tài khoản giảng viên.

Lỗi: như endpoint trên.

#### `GET /api/v1/terms/{id:int}/imports`

*Action* `ListImports` · *Quyền* `Admin, ProgramManager`

FR-ACD-02, 06 · Lịch sử import của một kỳ, mới nhất trước.

Lỗi: FORBIDDEN_ROLE · NOT_FOUND.

### FR-ACD-03 · Nhóm

#### `GET /api/v1/terms/{id:int}/teams`

*Action* `ListTeams` · *Quyền* `ProgramManager`

FR-ACD-03 · Danh sách nhóm của một kỳ.

Lỗi: VALIDATION_FAILED · FORBIDDEN_ROLE · NOT_FOUND.

#### `POST /api/v1/terms/{id:int}/teams`

*Action* `CreateTeam` · *Quyền* `ProgramManager`

FR-ACD-03 · Tạo một nhóm bằng tay. Đúng một leader, tối đa 2 GVHD.

Lỗi: VALIDATION_FAILED · TEAM_PROJECT_CODE_TAKEN · TEAM_LEADER_REQUIRED · TEAM_TOO_MANY_SUPERVISORS · TEAM_PRIMARY_SUPERVISOR_REQUIRED · STUDENT_ALREADY_IN_TEAM · FORBIDDEN_ROLE · NOT_FOUND.

### FR-ACD-04 · Chuỗi mốc

#### `GET /api/v1/terms/{id:int}/rounds`

*Action* `ListRounds` · *Quyền* kế thừa lớp controller

FR-ACD-04 · Chuỗi mốc của một kỳ, theo thứ tự. Mọi người đăng nhập đọc được: mỗi vai cần biết mốc nào đang mở để biết việc của mình.

Lỗi: VALIDATION_FAILED · NOT_FOUND.

#### `POST /api/v1/terms/{id:int}/rounds`

*Action* `CreateRound` · *Quyền* `ProgramManager`

FR-ACD-04 · Tạo một mốc trong chuỗi mốc của kỳ.

Lỗi: VALIDATION_FAILED · ROUND_SEQUENCE_TAKEN · FRAMEWORK_NOT_PUBLISHED · FRAMEWORK_MILESTONE_TYPE_MISMATCH · FRAMEWORK_NOT_ALLOWED_FOR_SECOND_DEFENSE · SOURCE_ROUND_REQUIRED · SOURCE_ROUND_NOT_ALLOWED · SOURCE_ROUND_NOT_IN_SAME_TERM · SOURCE_ROUND_NOT_BINDING · ARTIFACT_TYPE_INACTIVE · FORBIDDEN_ROLE · NOT_FOUND.

#### `POST /api/v1/terms/{id:int}/rounds/delete`

*Action* `DeleteRounds` · *Quyền* `ProgramManager`

FR-ACD-09 · Xóa một hoặc nhiều mốc Nháp trong kỳ.

Lỗi: VALIDATION_FAILED · ROUND_DELETE_BLOCKED · FORBIDDEN_ROLE · NOT_FOUND.

### FR-ACD-09 · Clone chuỗi mốc

#### `POST /api/v1/terms/{id:int}/rounds/clone`

*Action* `CloneRounds` · *Quyền* `ProgramManager`

FR-ACD-09 · Clone chuỗi mốc từ một kỳ đã có sang kỳ này. Kỳ đích phải CHƯA CÓ MỐC nào.

Lỗi: VALIDATION_FAILED · TARGET_TERM_HAS_ROUNDS · SOURCE_TERM_HAS_NO_ROUNDS · FRAMEWORK_NO_PUBLISHED_VERSION · FORBIDDEN_ROLE · NOT_FOUND · CONFLICT.

#### `GET /api/v1/terms/{id:int}/rounds/clone-preview`

*Action* `CloneRoundsPreview` · *Quyền* `ProgramManager`

FR-ACD-09 · Xem trước cái gì được clone và cái gì KHÔNG. Không thay đổi gì.

Lỗi: VALIDATION_FAILED · FORBIDDEN_ROLE · NOT_FOUND.
