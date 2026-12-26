# Ghi chú endpoint — REG · Đăng ký đề tài và use case

> **File này được SINH RA — đừng sửa tay.** Nguồn là XML doc comment của từng action trong
> `backend/src/TriAssess.Api/Controllers/`. Sửa comment trong code rồi sinh lại:
>
> ```powershell
> node docs/api/build-endpoint-notes.mjs
> ```

**4 controller class · 21 action.** Mục lục cả 225 action: [`endpoint-notes.md`](../endpoint-notes.md). Hợp đồng HTTP đầy đủ của module này — request body, response body, mã lỗi, TypeScript interface — ở [`docs/api/reg.md`](../reg.md), và **nó đúng khi hai bên lệch**.

| Controller | Route gốc | Action |
| --- | --- | ---: |
| [`DemoWorkflowsController`](#demoworkflowscontroller) | `/api/v1/demo-workflows` | 2 |
| [`RegistrationVersionsController`](#registrationversionscontroller) | `/api/v1/registration-versions` | 7 |
| [`TeamRegistrationController`](#teamregistrationcontroller) | `/api/v1/teams` | 11 |
| [`UseCasesController`](#usecasescontroller) | `/api/v1/use-cases` | 1 |

---

## DemoWorkflowsController

`/api/v1/demo-workflows` · `DemoWorkflowsController.cs` · 2 action · lớp 1: `đã đăng nhập`

REG · Một demo workflow — api doc §4.3 (FR-REG-08, FR-REG-09).

### `PATCH /api/v1/demo-workflows/{id:int}`

*Action* `Update` · *Quyền* `Student, Lecturer`

FR-REG-08, 09 · Sửa một demo workflow.

**Người được sửa đổi theo trạng thái chốt.** Trước khi chốt: chỉ leader (BR-05). Sau khi chốt: leader nhận `423 DEMO_WORKFLOWS_FROZEN`, còn GVHD của nhóm **hoặc phản biện của nhóm** sửa được nhưng phải kèm `changeNote` — đúng FR-REG-09 ("sau đó chỉ đổi khi có ghi chú của GVHD hoặc phản biện"), và ghi chú đó đi vào `AuditLogs`.

Phản biện = giảng viên có vai `Reviewer` ở hội đồng của một lượt review nào của nhóm (`CouncilMembers` của module SCH). Giảng viên không thuộc hai vai đó nhận `403 FORBIDDEN_ASSIGNMENT`.

Lỗi: VALIDATION_FAILED · DEMO_WORKFLOW_USE_CASE_NOT_IN_TEAM · DEMO_WORKFLOW_CHANGE_NOTE_REQUIRED · DEMO_WORKFLOWS_FROZEN · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT · NOT_FOUND.

### `DELETE /api/v1/demo-workflows/{id:int}`

*Action* `Delete` · *Quyền* `Student`

FR-REG-08 · Leader xoá một demo workflow CHƯA chốt.

Xoá cứng — khác use case, vốn dùng trạng thái `Dropped` (FR-REG-06): một workflow chưa chốt thì chưa ai ngoài nhóm nhìn thấy nó.

Sau khi chốt thì KHÔNG xoá được, kể cả GVHD: danh sách đã chốt là tập hạng mục mà quyết định Review 2 công bố dựa trên, nên bỏ một workflow khỏi nó là làm hẹp phạm vi sau khi đã công bố. Sửa cho đúng thì được (`PATCH`), bỏ đi thì không.

Lỗi: DEMO_WORKFLOWS_FROZEN · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT · NOT_FOUND.

---

## RegistrationVersionsController

`/api/v1/registration-versions` · `RegistrationVersionsController.cs` · 7 action · lớp 1: `đã đăng nhập`

REG · Một phiên bản phiếu đăng ký — api doc §4.3 (FR-REG-02…05).

Tách khỏi `TeamRegistrationController` vì api doc đặt bốn endpoint này ở `/registration-versions/{id}`: chúng tác động lên MỘT phiên bản, và nhóm của phiên bản được suy ra từ chính nó. Phân quyền vẫn áp theo NHÓM — id phiên bản là số tuần tự đoán được (api doc §1.7).

### `GET /api/v1/registration-versions/{id:int}`

*Action* `Get` · *Quyền* kế thừa lớp controller

FR-REG-01…05 · Một phiên bản kèm tính năng và Record of Changes.

Lỗi: FORBIDDEN_ASSIGNMENT · NOT_FOUND.

### `GET /api/v1/registration-versions/{id:int}/file`

*Action* `DownloadFile` · *Quyền* kế thừa lớp controller

FR-REG-04 · Tải file phiếu của một phiên bản, để GVHD đọc trước khi duyệt hoặc trả lại.

Ai xem được phiên bản thì tải được file của nó. Trả CHÍNH file, không có envelope; tên file là tên gốc lúc gửi, và SHA-256 được kiểm lại trước khi phục vụ (NFR-12). Lỗi: REGISTRATION_VERSION_HAS_NO_FILE · REGISTRATION_FILE_CHECKSUM_MISMATCH · FORBIDDEN_ASSIGNMENT · NOT_FOUND.

### `PATCH /api/v1/registration-versions/{id:int}`

*Action* `Update` · *Quyền* `Student`

FR-REG-02 · Leader sửa tính năng và Record of Changes của một bản `Draft`.

Mỗi dòng Record of Changes phải gắn với một action item của Review 1 (`reasonActionItemId`) hoặc ghi một căn cứ khác (`reference`) — FR-REG-02.

Hai mã lỗi khác nhau cho hai lý do không sửa được: `REGISTRATION_INITIAL_VERSION_IMMUTABLE` (`423`, bản v1.0 — thử lại vô ích) và `REGISTRATION_VERSION_NOT_DRAFT` (`409`, bản đã gửi — GVHD trả lại là sửa được tiếp).

Lỗi: VALIDATION_FAILED · REGISTRATION_CHANGE_REASON_REQUIRED · REGISTRATION_INITIAL_VERSION_IMMUTABLE · REGISTRATION_VERSION_NOT_DRAFT · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT · NOT_FOUND.

### `POST /api/v1/registration-versions/{id:int}/submit`

*Action* `Submit` · *Quyền* `Student`

FR-REG-03 · Leader gửi phiên bản cho GVHD. `multipart/form-data`.

Bắt buộc có file; server lưu SHA-256 của nó (NFR-12) để về sau trả lời được câu "bản GVHD duyệt có đúng là bản nhóm gửi không".

Lỗi: VALIDATION_FAILED · REGISTRATION_FILE_REQUIRED · PAYLOAD_TOO_LARGE · UNSUPPORTED_MEDIA_TYPE · REGISTRATION_INITIAL_VERSION_IMMUTABLE · REGISTRATION_VERSION_NOT_DRAFT · REGISTRATION_FEATURES_REQUIRED · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT · NOT_FOUND.

### `POST /api/v1/registration-versions/{id:int}/approve`

*Action* `Approve` · *Quyền* `Lecturer`

FR-REG-04 · GVHD duyệt một phiên bản đã gửi.

Lỗi: REGISTRATION_VERSION_NOT_SUBMITTED · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT · NOT_FOUND.

### `POST /api/v1/registration-versions/{id:int}/return`

*Action* `Return` · *Quyền* `Lecturer`

FR-REG-04 · GVHD trả lại một phiên bản đã gửi. BẮT BUỘC kèm nhận xét.

Nhận xét có mã lỗi riêng `REGISTRATION_RETURN_COMMENT_REQUIRED`, không gộp vào `VALIDATION_FAILED`: nó là một quy tắc nghiệp vụ của FR-REG-04, không phải một lỗi hình dạng đầu vào (CLAUDE.md §3.2).

Lỗi: VALIDATION_FAILED · REGISTRATION_RETURN_COMMENT_REQUIRED · REGISTRATION_VERSION_NOT_SUBMITTED · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT · NOT_FOUND.

### `POST /api/v1/registration-versions/{id:int}/baseline`

*Action* `SetBaseline` · *Quyền* `Lecturer`

FR-REG-05 · GVHD chốt một phiên bản đã duyệt làm baseline.

Chỉ TRƯỚC `Terms.BaselineDeadline`, và mỗi nhóm đúng một baseline (BR-25). Kỳ chưa đặt hạn thì bị từ chối bằng mã riêng `BASELINE_DEADLINE_NOT_SET` — coi "không có hạn" là "lúc nào cũng được" sẽ bỏ hẳn một nửa của BR-25.

Sau khi chốt, nhóm được thông báo và KHÔNG tạo được phiên bản phiếu nào nữa.

Lỗi: REGISTRATION_VERSION_NOT_APPROVED · REGISTRATION_FEATURES_REQUIRED · BASELINE_DEADLINE_NOT_SET · BASELINE_DEADLINE_PASSED · REGISTRATION_BASELINE_EXISTS · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT · NOT_FOUND · CONFLICT.

---

## TeamRegistrationController

`/api/v1/teams` · `TeamRegistrationController.cs` · 11 action · lớp 1: `đã đăng nhập`

REG · Phạm vi và truy vết của MỘT NHÓM — api doc §4.3 (FR-REG-01…10).

Mọi endpoint ở đây là LỚP 2 của NFR-05: role mở cửa, phân công quyết định. Ba luật phân quyền khác nhau và đừng trộn:

• **Đọc** — thành viên nhóm, GVHD của nhóm, hoặc `ProgramManager` (`RegistrationAccess.EnsureCanReadAsync`). Nội dung phiếu đăng ký là dữ liệu riêng của nhóm, nên sinh viên nhóm khác nhận `403 FORBIDDEN_ASSIGNMENT`.

• **Ghi của nhóm** — chỉ LEADER (`BR-05`): tạo phiên bản, sửa, gửi, khai use case, đăng ký workflow.

• **Ghi của GVHD** — chỉ GVHD CỦA CHÍNH NHÓM ĐÓ (`BR-01`): duyệt, trả lại, chốt baseline, xác nhận use case, chốt danh sách workflow.

`[Authorize(Roles = ...)]` ở đây là lớp 1 và nó KHÔNG đủ — handler luôn gọi thêm assignment guard, và hai lớp trả hai mã lỗi khác nhau: `FORBIDDEN_ROLE` và `FORBIDDEN_ASSIGNMENT` (NFR-05 yêu cầu test phủ cả hai).

### FR-REG-01…05 · Phiên bản phiếu đăng ký

#### `POST /api/v1/teams/{id:int}/registration-versions/v1`

*Action* `LoadInitialVersion` · *Quyền* `ProgramManager, Lecturer`

FR-REG-01 · Nạp file phiếu đăng ký v1.0 của nhóm. `multipart/form-data`.

Bản v1.0 được tạo thẳng ở trạng thái `Approved` và **không bao giờ sửa được** (BR-25): nó là tờ phiếu đã đăng ký với Nhà trường, không phải thứ nhóm soạn trong hệ thống. Không bắt khai tính năng: trưởng nhóm khai ở phiên bản sau (FR-REG-02).

Người thực hiện: `ProgramManager` (nạp hàng loạt), hoặc GVHD của chính nhóm đó.

Lỗi: VALIDATION_FAILED · REGISTRATION_FILE_REQUIRED · PAYLOAD_TOO_LARGE · UNSUPPORTED_MEDIA_TYPE · REGISTRATION_INITIAL_VERSION_EXISTS · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT · NOT_FOUND.

#### `GET /api/v1/teams/{id:int}/registration-versions`

*Action* `ListVersions` · *Quyền* kế thừa lớp controller

FR-REG-01…05 · Chuỗi phiên bản phiếu đăng ký của nhóm, mới nhất trước.

Lỗi: FORBIDDEN_ASSIGNMENT · NOT_FOUND.

#### `POST /api/v1/teams/{id:int}/registration-versions`

*Action* `CreateVersion` · *Quyền* `Student`

FR-REG-02 · Leader tạo phiên bản phiếu mới từ bản gần nhất.

Tính năng được CHÉP từ bản trước; sửa chúng và viết Record of Changes là việc của `PATCH /registration-versions/{id}`. Bị chặn khi nhóm đã có baseline (BR-25).

Lỗi: REGISTRATION_INITIAL_VERSION_MISSING · REGISTRATION_BASELINE_EXISTS · REGISTRATION_VERSION_PENDING · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT · NOT_FOUND · CONFLICT.

### FR-REG-06, 07 · Sổ use case

#### `GET /api/v1/teams/{id:int}/use-cases`

*Action* `ListUseCases` · *Quyền* kế thừa lớp controller

FR-REG-06 · Sổ use case của nhóm.

Lỗi: VALIDATION_FAILED · FORBIDDEN_ASSIGNMENT · NOT_FOUND.

#### `POST /api/v1/teams/{id:int}/use-cases`

*Action* `CreateUseCase` · *Quyền* `Student`

FR-REG-06 · Leader thêm một use case vào sổ use case của nhóm.

Lỗi: VALIDATION_FAILED · USE_CASE_CODE_TAKEN · USE_CASE_FEATURE_NOT_IN_BASELINE · USE_CASE_CHANGE_NOTE_REQUIRED · USE_CASES_LOCKED · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT · NOT_FOUND.

#### `POST /api/v1/teams/{id:int}/use-cases/confirm`

*Action* `ConfirmUseCases` · *Quyền* `Lecturer`

FR-REG-07 · GVHD xác nhận trạng thái use case — từng cái hoặc hàng loạt.

Để trống `useCaseIds` là xác nhận MỌI use case chưa bị bỏ của nhóm. Use case đã `Dropped` bị bỏ qua: thứ cần GVHD xem ở chúng là ghi chú lý do, không phải trạng thái.

Xác nhận bị XOÁ nếu nhóm đổi trạng thái sau đó (FR-REG-07).

Lỗi: USE_CASES_LOCKED · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT · NOT_FOUND.

### FR-REG-08, 09 · Demo workflow

#### `GET /api/v1/teams/{id:int}/demo-workflows`

*Action* `ListDemoWorkflows` · *Quyền* kế thừa lớp controller

FR-REG-08, 09 · Danh sách demo workflow của nhóm, kèm trạng thái chốt và lý do chưa chốt được.

Trả kèm `freezeBlockers` (điều kiện BR-26 còn thiếu) và `uncoveredActors` (main actor chưa workflow nào có — BR-26 chỉ CẢNH BÁO, không chặn), để màn hình của leader thấy ngay còn thiếu gì thay vì chờ GVHD bấm chốt mới biết.

Lỗi: FORBIDDEN_ASSIGNMENT · NOT_FOUND.

#### `POST /api/v1/teams/{id:int}/demo-workflows`

*Action* `CreateDemoWorkflow` · *Quyền* `Student`

FR-REG-08 · Leader đăng ký một demo workflow.

Trần **7 workflow** được áp ngay ở đây; sàn **4 workflow** và luật "ít nhất một nhánh ngoại lệ" chỉ áp LÚC CHỐT (BR-26) — nhóm phải tạo được cái thứ nhất trước khi có cái thứ tư.

Lỗi: VALIDATION_FAILED · DEMO_WORKFLOW_CODE_TAKEN · DEMO_WORKFLOW_LIMIT_REACHED · DEMO_WORKFLOW_USE_CASE_NOT_IN_TEAM · DEMO_WORKFLOWS_FROZEN · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT · NOT_FOUND.

#### `POST /api/v1/teams/{id:int}/demo-workflows/freeze`

*Action* `FreezeDemoWorkflows` · *Quyền* `Lecturer`

FR-REG-09 · Chốt danh sách demo workflow của nhóm.

Kiểm BR-26 trước khi chốt — 4–7 workflow, ít nhất một nhánh ngoại lệ, mỗi workflow bao phủ ít nhất một use case — và trả về danh sách thiếu gì nếu chưa đủ.

Hiện chỉ GVHD của nhóm chốt bằng tay. Đường TỰ ĐỘNG khi quyết định Review 2 được công bố thuộc `FR-TRI-06` và sẽ gọi chính lệnh này; nhánh của phản biện mở được khi module SCH có `CouncilMembers`.

Lỗi: DEMO_WORKFLOWS_ALREADY_FROZEN · DEMO_WORKFLOWS_NOT_READY_TO_FREEZE · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT · NOT_FOUND · CONFLICT.

### FR-REG-10 · Ma trận truy vết

#### `GET /api/v1/teams/{id:int}/traceability-matrix`

*Action* `GetTraceabilityMatrix` · *Quyền* kế thừa lớp controller

FR-REG-10 · Ma trận truy vết: tính năng baseline → use case → workflow → kết quả demo.

Kèm danh sách tính năng **chưa có use case hoàn thành**. "Hoàn thành" theo BR-33 — chỉ khi demo đạt, không theo lời khai của nhóm; khoảng cách giữa hai thứ đó nằm ở `claimedButNotVerifiedCount`.

Nhóm chưa chốt baseline thì ma trận dựng trên phiên bản mới nhất và `baselineVersionLabel` là `null`.

Lỗi: FORBIDDEN_ASSIGNMENT · NOT_FOUND.

#### `GET /api/v1/teams/{id:int}/traceability-matrix/export`

*Action* `ExportTraceabilityMatrix` · *Quyền* kế thừa lớp controller

FR-REG-10 · Xuất ma trận truy vết ra `.xlsx` để đưa vào hồ sơ minh chứng.

**Endpoint này KHÔNG dùng envelope `{success, data, meta}`**, và đó là có chủ ý: nó trả về một TỆP, không phải JSON. Bọc một file xlsx trong envelope sẽ buộc client giải base64 trước khi mở được, và `204 No Content` cũng không có envelope vì cùng lý do — hình dạng do ngữ nghĩa HTTP quyết định (api doc §1.4a).

Lỗi: FORBIDDEN_ASSIGNMENT · NOT_FOUND.

---

## UseCasesController

`/api/v1/use-cases` · `UseCasesController.cs` · 1 action · lớp 1: `đã đăng nhập`

REG · Một use case — api doc §4.3 (FR-REG-06).

### `PATCH /api/v1/use-cases/{id:int}`

*Action* `Update` · *Quyền* `Student`

FR-REG-06 · Leader sửa một use case.

`code` KHÔNG sửa được: nó là khoá nghiệp vụ và đã in trong Report 3 mà hội đồng đọc. `demoResult` và `aiCodeEvidence` cũng không: chúng là trụ External và Industry, do hội đồng và công cụ AI ghi (FR-OBS-05, FR-AI-02).

Đổi `teamStatus` thì xác nhận của GVHD bị XOÁ (FR-REG-07).

Lỗi: VALIDATION_FAILED · USE_CASE_FEATURE_NOT_IN_BASELINE · USE_CASE_CHANGE_NOTE_REQUIRED · USE_CASES_LOCKED · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT · NOT_FOUND.
