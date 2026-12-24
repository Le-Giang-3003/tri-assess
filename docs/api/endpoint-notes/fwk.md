# Ghi chú endpoint — FWK · Khung đánh giá

> **File này được SINH RA — đừng sửa tay.** Nguồn là XML doc comment của từng action trong
> `backend/src/TriAssess.Api/Controllers/`. Sửa comment trong code rồi sinh lại:
>
> ```powershell
> node docs/api/build-endpoint-notes.mjs
> ```

**2 controller class · 18 action.** Mục lục cả 221 action: [`endpoint-notes.md`](../endpoint-notes.md). Hợp đồng HTTP đầy đủ của module này — request body, response body, mã lỗi, TypeScript interface — ở [`docs/api/fwk.md`](../fwk.md), và **nó đúng khi hai bên lệch**.

| Controller | Route gốc | Action |
| --- | --- | ---: |
| [`ClaimsController`](#claimscontroller) | `/api/v1/claims` | 4 |
| [`FrameworksController`](#frameworkscontroller) | `/api/v1/frameworks` | 14 |

---

## ClaimsController

`/api/v1/claims` · `ClaimsController.cs` · 4 action · lớp 1: `ProgramManager`

FWK · Một nhận định đã tồn tại: sửa định nghĩa, sửa nguồn bằng chứng, neo vào tiêu chuẩn, xoá — `docs/api/fwk.md` (FR-FWK-01, 02, 03).

Tách khỏi `FrameworksController` vì tài nguyên ở đây là NHẬN ĐỊNH, không phải khung: frontend giữ `claimId` trong tay sau khi tạo và không phải mang theo cả `frameworkId` cho mỗi lần sửa. Khung của nhận định được tra từ chính nhận định, và lần kiểm BR-21 chạy trên khung đó.

Mọi endpoint là `ProgramManager`: đây đều là thao tác GHI cấu hình nghiệp vụ (SRS 1.1). ĐỌC một nhận định thì qua `GET /frameworks/{id}/claims`, nơi `Lecturer` cũng xem được.

### `PUT /api/v1/claims/{claimId:int}`

*Action* `Update` · *Quyền* kế thừa lớp controller

FR-FWK-01 · Thay CẢ định nghĩa của một nhận định. Khung phải còn `Draft` (BR-21).

`PUT` chứ không `PATCH`: nhận định có 15 cột và 8 trong số đó nhận `null` như một giá trị có nghĩa, nên `PATCH` sẽ cần tám cờ `clear*`. Gửi cả nhận định. `sources` trong body bị BỎ QUA ở đây — sửa nguồn qua `PUT .../sources`. Lỗi: VALIDATION_FAILED · FRAMEWORK_NOT_EDITABLE · CLAIM_CODE_TAKEN · CLAIM_CEILING_NOT_ALLOWED · CLAIM_SOURCE_AI_NOT_ALLOWED_FOR_INDIVIDUAL · FORBIDDEN_ROLE · NOT_FOUND.

### `DELETE /api/v1/claims/{claimId:int}`

*Action* `Delete` · *Quyền* kế thừa lớp controller

FR-FWK-01 · Xoá một nhận định. Nguồn và neo tiêu chuẩn của nó đi theo.

Lỗi: FRAMEWORK_NOT_EDITABLE · FORBIDDEN_ROLE · NOT_FOUND.

### `PUT /api/v1/claims/{claimId:int}/sources`

*Action* `ReplaceSources` · *Quyền* kế thừa lớp controller

FR-FWK-02 · Thay CẢ tập nguồn bằng chứng của nhận định: trụ nào xác minh nó, ghi tay hay dẫn xuất, và trụ dẫn xuất đo bằng `checkKey` nào.

Nhận định `Individual` KHÔNG được có nguồn Industry AI (BR-22) — metric của Analytics thì được. `checkKey` phải tồn tại trong danh mục quy tắc, metric hoặc kiểm tra AI; mã lỗi `CLAIM_SOURCE_CHECK_KEY_UNKNOWN` kèm `knownCheckKeys` để frontend hiện danh sách chọn ⚠ hai key của C1a và C3 còn là đề xuất (SRS §5.4 #4). Lỗi: VALIDATION_FAILED · FRAMEWORK_NOT_EDITABLE · CLAIM_SOURCE_CHECK_KEY_REQUIRED · CLAIM_SOURCE_CHECK_KEY_UNKNOWN · CLAIM_SOURCE_AI_NOT_ALLOWED_FOR_INDIVIDUAL · FORBIDDEN_ROLE · NOT_FOUND.

### `PUT /api/v1/claims/{claimId:int}/standard-refs`

*Action* `ReplaceStandardRefs` · *Quyền* kế thừa lớp controller

FR-FWK-03 · Thay CẢ tập neo tiêu chuẩn của nhận định — nền của trụ "industry standard".

Tập dòng này trên toàn hệ thống CHÍNH LÀ *standards reference register* mà phiếu v1.1 §3.2f bàn giao ⚠ SRS v1.0 §5.3 #25 (Report 3 bỏ) ghi nhận FR-FWK-03 chỉ là `Should` trong khi register là cam kết. Nội dung hiện trên màn hình ghi nhận. Lỗi: VALIDATION_FAILED · FRAMEWORK_NOT_EDITABLE · FORBIDDEN_ROLE · NOT_FOUND.

---

## FrameworksController

`/api/v1/frameworks` · `FrameworksController.cs` · 14 action · lớp 1: `ReadRoles`

FWK · Khung đánh giá: nhận định, nguồn bằng chứng, ma trận điểm, publish và lịch sử phiên bản — `docs/api/fwk.md` (FR-FWK-01…05, 07).

**Chủ sở hữu là `ProgramManager`**, không còn `Admin`: SRS 1.1 chuyển cấu hình nghiệp vụ sang người điều phối đồ án, Admin chỉ vận hành kỹ thuật (phiếu v1.1 §3.2c). Mọi endpoint GHI ở đây là PM.

**Đọc mở thêm cho `Lecturer`** vì GVHD và thành viên hội đồng phải xem được bộ tiêu chí họ sắp chấm theo (Screen Authorization: SCR-19 cho PM, SUP, CNC). `Lecturer` là account ROLE NỀN của cả hai phân công đó — supervisor và council member là PHÂN CÔNG, không phải role (BR-01). KHÔNG mở cho `Student`: SCR-17, 18, 19 đều không có Student, và nội dung nhóm cần biết (`guidanceForTeams`) đến với họ qua màn hình ghi nhận của module OBS.

**Không có lớp 2 của NFR-05 ở module này.** Một khung không thuộc nhóm hay mốc nào — nó là cấu hình toàn hệ thống, nên không có phân công nào để kiểm. Lớp 2 xuất hiện khi dữ liệu gắn với một nhóm hoặc một lượt cụ thể, như `PATCH /teams/{id}/description` của FR-ACD-05.

**BR-31 cũng không áp ở đây**, dù module có nói tới trụ Industry. BR-31 chặn việc XEM MINH CHỨNG Industry của một nhóm trước khi lượt khoá đánh giá; `ClaimSources` chỉ khai *trụ nào xác minh nhận định này và đo bằng phép tính nào* — không có giá trị quan sát nào của nhóm nào trong đó. Lớp 3 sẽ xuất hiện ở OBS và TRI, nơi có `ClaimObservations` thật.

### FR-FWK-01 · Khung

#### `GET /api/v1/frameworks`

*Action* `List` · *Quyền* `WriteRole`

FR-FWK-01 · Danh sách khung, lọc theo loại mốc và trạng thái (SCR-17).

Lỗi: VALIDATION_FAILED · FORBIDDEN_ROLE.

#### `GET /api/v1/frameworks/{id:int}`

*Action* `Get` · *Quyền* kế thừa lớp controller

FR-FWK-01 · Một khung kèm toàn bộ nhận định và ma trận điểm (SCR-18).

Lỗi: FORBIDDEN_ROLE · NOT_FOUND.

#### `POST /api/v1/frameworks`

*Action* `Create` · *Quyền* `WriteRole`

FR-FWK-01 · Tạo một khung NHÁP. Luôn ra phiên bản 1 ở `Draft`; phiên bản sau tạo qua `POST /frameworks/{id}/versions` (FR-FWK-05).

`milestoneType` KHÔNG nhận `SecondDefense`: mốc Council 2 kế thừa tiêu chí từ mốc nguồn (SRS §5.5.1). Lỗi: VALIDATION_FAILED · FRAMEWORK_CODE_VERSION_TAKEN · FRAMEWORK_PASS_SCORE_THRESHOLD_NOT_ALLOWED · FORBIDDEN_ROLE.

#### `PATCH /api/v1/frameworks/{id:int}`

*Action* `Update` · *Quyền* `WriteRole`

FR-FWK-01 · Sửa tên, văn bản căn cứ và ngưỡng điểm tổng của một khung còn `Draft`.

Mã và loại mốc KHÔNG sửa được — tạo khung mới thay vì sửa. Lỗi: VALIDATION_FAILED · FRAMEWORK_NOT_EDITABLE · FRAMEWORK_PASS_SCORE_THRESHOLD_NOT_ALLOWED · FORBIDDEN_ROLE · NOT_FOUND.

### FR-FWK-01, 02 · Nhận định

#### `GET /api/v1/frameworks/{id:int}/claims`

*Action* `ListClaims` · *Quyền* kế thừa lớp controller

FR-FWK-01 · Bộ nhận định của khung, kèm nguồn và neo tiêu chuẩn (SCR-18).

Không phân trang — một khung có nhiều nhất vài chục nhận định. Lỗi: FORBIDDEN_ROLE · NOT_FOUND.

#### `POST /api/v1/frameworks/{id:int}/claims`

*Action* `CreateClaim` · *Quyền* `WriteRole`

FR-FWK-01 · Thêm một nhận định vào khung còn `Draft`, kèm cả tập nguồn (FR-FWK-02).

Mức trần CHỈ khai được ở khung `EligibilityCommittee` (FR-FWK-04); nhận định `Individual` KHÔNG được có nguồn Industry AI (BR-22). Lỗi: VALIDATION_FAILED · FRAMEWORK_NOT_EDITABLE · CLAIM_CODE_TAKEN · CLAIM_CEILING_NOT_ALLOWED · CLAIM_SOURCE_CHECK_KEY_REQUIRED · CLAIM_SOURCE_CHECK_KEY_UNKNOWN · CLAIM_SOURCE_AI_NOT_ALLOWED_FOR_INDIVIDUAL · FORBIDDEN_ROLE · NOT_FOUND.

### FR-FWK-01 [v1.1] · Ma trận điểm

#### `GET /api/v1/frameworks/{id:int}/score-components`

*Action* `GetScoreComponents` · *Quyền* kế thừa lớp controller

FR-FWK-01 [v1.1] · Ma trận điểm của khung, kèm tổng trọng số và trạng thái khoá.

Khung không phải `DefenseCommittee` trả bộ RỖNG chứ không trả lỗi — đọc `allowsScoreComponents` của khung để biết có hiện tab này không. Lỗi: FORBIDDEN_ROLE · NOT_FOUND.

#### `PUT /api/v1/frameworks/{id:int}/score-components`

*Action* `ReplaceScoreComponents` · *Quyền* `WriteRole`

FR-FWK-01 [v1.1] · Thay CẢ BỘ thành phần điểm. Chỉ khung `DefenseCommittee`, và tổng `weightPercent` phải bằng 100.

⚠ Bộ thành phần cụ thể của Council 1.2 chưa được văn bản nào quy định (SRS §5.4 #3); vì nó là dữ liệu nên PM sửa được ở đây mà không cần redeploy (NFR-21). Lỗi: VALIDATION_FAILED · FRAMEWORK_NOT_EDITABLE · SCORE_COMPONENTS_NOT_ALLOWED · SCORE_COMPONENT_WEIGHT_SUM_INVALID · FORBIDDEN_ROLE · NOT_FOUND.

### FR-FWK-04 · Publish

#### `GET /api/v1/frameworks/{id:int}/publish/preflight`

*Action* `PreflightPublish` · *Quyền* `WriteRole`

FR-FWK-04 · Liệt kê mọi lý do khung chưa publish được. CHỈ ĐỌC, gọi bao nhiêu lần cũng được.

Dùng ngay ở màn hình soạn khung để hiện danh sách việc còn thiếu, không chờ người dùng bấm Publish rồi nhận `400`. Cùng bộ luật với `POST .../publish`. Lỗi: FORBIDDEN_ROLE · NOT_FOUND.

#### `POST /api/v1/frameworks/{id:int}/publish`

*Action* `Publish` · *Quyền* `WriteRole`

FR-FWK-04 · Publish khung. CỬA MỘT CHIỀU: sau đó khung là CHỈ ĐỌC vĩnh viễn (BR-21).

Chỉ khung `Published` mới gán được cho một mốc (FR-ACD-04). Muốn đổi tiêu chí sau khi publish thì tạo phiên bản mới (FR-FWK-05). Lỗi: FRAMEWORK_ALREADY_PUBLISHED · FRAMEWORK_NOT_READY_TO_PUBLISH (kèm `blockers`) · FORBIDDEN_ROLE · NOT_FOUND · CONFLICT.

### FR-FWK-05 · Phiên bản mới

#### `POST /api/v1/frameworks/{id:int}/versions`

*Action* `CreateVersion` · *Quyền* `WriteRole`

FR-FWK-05 · Tạo phiên bản mới từ khung này: sao chép SÂU, `version + 1`, về `Draft`, `supersedesFrameworkId` trỏ về bản nguồn.

Đây là đường DUY NHẤT để đổi tiêu chí sau khi publish. Lỗi: VALIDATION_FAILED · FRAMEWORK_DRAFT_VERSION_EXISTS · FORBIDDEN_ROLE · NOT_FOUND · CONFLICT.

### FR-FWK-07 · Lịch sử phiên bản tiêu chí

#### `GET /api/v1/framework-codes/{code}/history`

*Action* `GetHistory` · *Quyền* kế thừa lớp controller

FR-FWK-07 · Mọi phiên bản của một MÃ khung, kèm người publish và chuỗi kế thừa (SCR-19).

Route tuyệt đối vì tài nguyên ở đây là MÃ khung, không phải một phiên bản cụ thể. CHỈ ĐỌC — mọi thay đổi vẫn phải qua FR-FWK-05. Lỗi: FORBIDDEN_ROLE · NOT_FOUND.

#### `GET /api/v1/frameworks/{id:int}/diff`

*Action* `GetDiff` · *Quyền* kế thừa lớp controller

FR-FWK-07 · So sánh hai phiên bản của cùng một mã khung: nhận định thêm / bỏ / đổi, và với mỗi nhận định đổi thì CỘT NÀO đổi (SCR-19).

Hai phía được sắp lại theo `version`, nên `5/diff?against=3` và `3/diff?against=5` cho cùng kết quả. Lỗi: FRAMEWORK_DIFF_SAME_VERSION · FRAMEWORK_DIFF_CODE_MISMATCH · FORBIDDEN_ROLE · NOT_FOUND.

#### `GET /api/v1/frameworks/{id:int}/usages`

*Action* `GetUsages` · *Quyền* kế thừa lớp controller

FR-FWK-07 · Phiên bản khung này đã được dùng ở đâu: mốc nào, và quyết định nào (SCR-19).

`decisions` LUÔN rỗng và `decisionsNotAvailableYet = true` tới khi module TRI được hiện thực — bảng `MilestoneDecisions` chưa tồn tại. Hợp đồng không đổi khi TRI lên. Lỗi: FORBIDDEN_ROLE · NOT_FOUND.
