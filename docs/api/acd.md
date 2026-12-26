# ACD — Thiết lập học vụ

| | |
| --- | --- |
| Phiên bản | **3.0.0** · 2026-12-26 |
| Trạng thái | ✅ Đã hiện thực — 28 endpoint, `FR-ACD-01`…`09` và tra cứu người để phân công |
| Quy ước chung | [README.md](README.md) — envelope, lỗi dùng chung, phân trang, việc chạy nền |

Kỳ học, phần OGA, import, nhóm và chuỗi mốc là **cấu hình nghiệp vụ** nên thuộc `ProgramManager`. Ngoại
lệ: import danh sách giảng viên và xem lịch sử import thì `Admin` cũng làm được. Các endpoint **đọc** kỳ,
mốc, phần OGA và một nhóm mở cho mọi người đã đăng nhập — nhưng ở `GET /teams/{id}` thì **định danh cá
nhân bị che** với người không có quan hệ với nhóm, xem [`GET /teams/{id}`](#get-teamsid).

## Tóm tắt

### Tra cứu người để phân công

`GET /people-lookup?q={từ khoá}&kind=Student|Lecturer` — chỉ `ProgramManager`.
Tìm theo họ tên, email hoặc mã hồ sơ; `q` bắt buộc, tối đa 100 ký tự. Trả tối đa 10 tài khoản
đang hoạt động có đúng loại hồ sơ, sắp theo tên rồi ID. Envelope `data` là mảng
`{ id, fullName, email, code }`; không chứa role, thông tin đăng nhập hay GitHub.
Endpoint này phục vụ chọn thành viên, GVHD và người thay thế trong hội đồng; không thay đổi quyền của `/users`.

| Method | Path | Quyền | Việc | Response | Màn hình |
| --- | --- | --- | --- | --- | --- |
| **Kỳ học** | | | | | |
| `GET` | `/terms` | `any` | Danh sách kỳ | `200` `Term[]` *(phân trang)* | `SCR-15` |
| `GET` | `/terms/{id}` | `any` | Một kỳ | `200` `Term` | `SCR-15` |
| `POST` | `/terms` | `ProgramManager` | Tạo kỳ | `201` `Term` | `SCR-15` |
| `PATCH` | `/terms/{id}` | `ProgramManager` | Sửa kỳ, đặt/gia hạn hạn baseline | `200` `Term` | `SCR-15` |
| `DELETE` | `/terms/{id}` | `ProgramManager` | Xoá kỳ chưa có nhóm | `204` | `SCR-15` |
| `GET` | `/terms/{id}/oga-components` | `any` | Bảy phần OGA của kỳ | `200` `OgaComponentSet` | `SCR-15` |
| `PUT` | `/terms/{id}/oga-components` | `ProgramManager` | Thay cả bộ phần OGA | `200` `OgaComponentSet` | `SCR-15` |
| **Import** | | | | | |
| `POST` | `/terms/{id}/imports/lecturers` | `Admin \| ProgramManager` | Import giảng viên | `202` `ImportBatch` | `SCR-20` |
| `POST` | `/terms/{id}/imports/teams` | `ProgramManager` | Import nhóm + sinh viên | `202` `ImportBatch` | `SCR-20` |
| `GET` | `/terms/{id}/imports` | `Admin \| ProgramManager` | Lịch sử import của kỳ | `200` `ImportBatch[]` | `SCR-20` |
| `GET` | `/import-batches/{id}` | `Admin \| ProgramManager` | Kết quả một lần import (poll) | `200` `ImportBatch` | `SCR-20` |
| **Nhóm** | | | | | |
| `GET` | `/terms/{id}/teams` | `ProgramManager` | Danh sách nhóm của kỳ | `200` `TeamListItem[]` *(phân trang)* | `SCR-21` |
| `POST` | `/terms/{id}/teams` | `ProgramManager` | Tạo nhóm bằng tay | `201` `TeamDetail` | `SCR-21` |
| `GET` | `/teams/{id}` | `any` *(mã và email bị che với người ngoài nhóm)* | Một nhóm kèm thành viên, GVHD | `200` `TeamDetail` | `SCR-21` |
| `PATCH` | `/teams/{id}` | `ProgramManager` | Sửa tên, trạng thái, thành phần nhóm | `200` `TeamDetail` | `SCR-21` |
| `PATCH` | `/teams/{id}/description` | `Student +leader(team)` | Leader sửa mô tả đề tài | `200` `TeamDetail` | |
| **Chuỗi mốc** | | | | | |
| `GET` | `/terms/{id}/rounds` | `any` | Chuỗi mốc của kỳ | `200` `Round[]` | `SCR-22` |
| `POST` | `/terms/{id}/rounds` | `ProgramManager` | Thêm một mốc | `201` `Round` | `SCR-22` |
| `POST` | `/terms/{id}/rounds/delete` | `ProgramManager` | Xóa một hoặc nhiều mốc Nháp | `204` | `SCR-22` |
| `GET` | `/rounds/{id}` | `any` | Một mốc | `200` `Round` | `SCR-23` |
| `PATCH` | `/rounds/{id}` | `ProgramManager` | Sửa cấu hình mốc | `200` `Round` | `SCR-23` |
| `PUT` | `/rounds/{id}/council-roles` | `ProgramManager` | Thay thành phần hội đồng | `200` `Round` | `SCR-23` |
| `GET` | `/rounds/{id}/required-artifact-types` | `any` | Tài liệu bắt buộc + tag để chọn | `200` `RoundRequiredArtifactTypes` | `SCR-23` |
| `PUT` | `/rounds/{id}/required-artifact-types` | `ProgramManager` | Thay tập tài liệu bắt buộc | `200` `Round` | `SCR-23` |
| `GET` | `/rounds/{id}/transitions/preflight` | `ProgramManager` | Kiểm trước điều kiện chuyển trạng thái | `200` `TransitionPreflight` | `SCR-23` |
| `POST` | `/rounds/{id}/transitions` | `ProgramManager` | Chuyển trạng thái mốc | `200` `TransitionResult` | `SCR-23` |
| `GET` | `/terms/{id}/rounds/clone-preview` | `ProgramManager` | Xem trước clone chuỗi mốc | `200` `ClonePreview` | `SCR-22` |
| `POST` | `/terms/{id}/rounds/clone` | `ProgramManager` | Clone chuỗi mốc từ kỳ khác | `201` `CloneResult` | `SCR-22` |

---

## Giá trị enum

| Enum | Giá trị |
| --- | --- |
| `TermStatus` | `Upcoming` · `Active` · `Closed` |
| `TeamStatus` | `Active` · `Suspended` · `Completed` |
| `MilestoneType` | `ScopeReview` · `DesignReview` · `EligibilityCommittee` · `DefenseCommittee` · `SecondDefense` |
| `OutcomeMode` | `None` · `ClaimCeiling` · `ScoreMatrix` |
| `ReviewerPolicy` | `Free` · `KeepAtLeastOne` · `AllNew` |
| `CouncilRole` | `Chair` · `Reviewer` · `Secretary` |
| `RoundStatus` | `Draft` → `SlotRegistration` → `Scheduling` → `Submission` → `Reviewing` → `Closed` |
| `FrameworkStatus` | `Draft` · `Published` · `Archived` |
| `ImportType` | `TeamList` · `LecturerList` |
| `ImportStatus` | `Processing` · `Completed` · `Failed` |
| `FrameworkStrategy` | `KeepVersion` · `LatestPublished` |
| `CheckStatus` | `Passed` · `Failed` · `Warning` · `Deferred` |

---

## Object

### `Term`

| Field | Kiểu | Null | Ý nghĩa |
| --- | --- | --- | --- |
| `id` | `int` | | |
| `code` | `string` | | Ví dụ `"FA26"`, luôn chữ hoa |
| `name` | `string` | | |
| `startDate`, `endDate` | `date` | ✔ | Tuỳ chọn, giao diện không dùng; `null` = kỳ không khai ngày |
| `baselineDeadline` | `datetime` | ✔ | Hạn chốt baseline phiếu đăng ký; `null` = chưa đặt |
| `aiEnabled` | `bool` | | Công tắc AI của kỳ (Admin sửa ở module AI) |
| `status` | `TermStatus` | | |
| `teamCount` | `int` | | `> 0` → **ẩn nút xoá kỳ** |
| `roundCount` | `int` | | `> 0` → kỳ này không làm đích clone được |
| `createdAt` | `datetime` | | |

### `OgaComponentSet`

| Field | Kiểu | Ý nghĩa |
| --- | --- | --- |
| `termId` | `int` | |
| `components[]` | array | `{ id, reportNo (1–7), name, weightPercent, minPartScore }` — sắp theo `reportNo` |
| `totalWeightPercent` | `decimal` | Luôn `100` sau một lần ghi thành công |
| `isLocked` | `bool` | **`true` → khoá form**: kỳ đã có điểm OGA nên không sửa được nữa |
| `ogaScoreCount` | `int` | Số điểm OGA đã nhập — lý do bị khoá |

### `ImportBatch`

| Field | Kiểu | Null | Ý nghĩa |
| --- | --- | --- | --- |
| `id` | `int` | | Dùng để poll `GET /import-batches/{id}` |
| `importType` | `ImportType` | | |
| `termId` | `int` | ✔ | |
| `fileName` | `string` | | |
| `status` | `ImportStatus` | | `Processing` → còn chạy, poll tiếp |
| `totalRows`, `succeededRows`, `failedRows` | `int` | | |
| `errors[]` | array | | `{ rowNumber, code, message }` — xem *Lỗi theo dòng* ở mục import |
| `createdAt` | `datetime` | | |
| `completedAt` | `datetime` | ✔ | `null` khi còn `Processing` |

### `TeamListItem`

| Field | Kiểu | Null | Ý nghĩa |
| --- | --- | --- | --- |
| `id`, `termId` | `int` | | |
| `projectCode` | `string` | | Ví dụ `"FA26SE121"`, luôn chữ hoa |
| `nameEn` | `string` | | |
| `nameVi` | `string` | ✔ | |
| `status` | `TeamStatus` | | |
| `memberCount`, `supervisorCount` | `int` | | |
| `leaderStudentCode` | `string` | ✔ | **`null` = nhóm chưa có leader** — lỗi dữ liệu cần PM sửa |

### `TeamDetail`

| Field | Kiểu | Null | Ý nghĩa |
| --- | --- | --- | --- |
| `id`, `termId`, `projectCode`, `nameEn`, `nameVi`, `status` | | | Như `TeamListItem` |
| `description` | `string` | ✔ | Leader sửa được |
| `importBatchId` | `int` | ✔ | Lần import đã tạo nhóm; `null` = PM tạo tay |
| `members[]` | array | | `{ studentId, studentCode (✔), fullName, email (✔), major (✔), cohort (✔), isLeader }` |
| `supervisors[]` | array | | `{ lecturerId, lecturerCode (✔), fullName, email (✔), department (✔), isPrimary }` |
| `createdAt` | `datetime` | | |

`studentId` / `lecturerId` chính là **`id` của người dùng** (như ở `GET /users`).

`studentCode`, `lecturerCode` và `email` là **`null` khi người gọi không có quan hệ với nhóm** — xem
[`GET /teams/{id}`](#get-teamsid). Ở `PATCH /teams/{id}` và `PATCH /teams/{id}/description` ba field này
**luôn có giá trị**, vì người gọi hai endpoint đó đã là PM hoặc leader của nhóm.

### `Round`

| Field | Kiểu | Null | Ý nghĩa |
| --- | --- | --- | --- |
| `id`, `termId` | `int` | | |
| `milestoneType` | `MilestoneType` | | Không đổi được sau khi tạo |
| `outcomeMode` | `OutcomeMode` | | |
| `name` | `string` | | Ví dụ `"Review 1"` |
| `sequence` | `int` | | Thứ tự trong chuỗi mốc, duy nhất trong kỳ |
| `framework` | object | ✔ | `{ id, code, version, name, status }`. **`null` khi và chỉ khi** mốc là `SecondDefense` |
| `sourceRoundId` | `int` | ✔ | Chỉ mốc `SecondDefense`: mốc nguồn cùng kỳ |
| `slotRegistrationDeadline` | `datetime` | ✔ | Hạn đăng ký slot |
| `finalizeCutoffHours` | `int` | | |
| `requiredTeamSlots` | `int` | | Số slot mỗi nhóm phải đăng ký |
| `teamsPerCouncilSlot` | `int` | | |
| `maxSessionsPerLecturer` | `int` | ✔ | `null` = không giới hạn |
| `reviewerPolicy` | `ReviewerPolicy` | | |
| `decisionPublishHours` | `int` | | |
| `status` | `RoundStatus` | | |
| `councilRoles[]` | array | | `{ councilRole, memberCount }` |
| `requiredArtifactTypes` | `string[]` | | Mã tag tài liệu bắt buộc |
| `isConfigurable` | `bool` | | **`false` → khoá form cấu hình** (mốc đã qua `SlotRegistration`) |
| `createdAt` | `datetime` | | |

### `TransitionCheck`

Một điều kiện của một bước chuyển trạng thái.

| Field | Kiểu | Null | Ý nghĩa |
| --- | --- | --- | --- |
| `key` | `string` | | Khoá ổn định — **neo thông điệp/biểu tượng theo field này** |
| `description` | `string` | | Điều kiện là gì |
| `status` | `CheckStatus` | | `Passed` đạt · `Failed` chưa đạt (**chặn**) · `Warning` chưa đạt nhưng **không chặn**, danh sách còn thiếu nằm ở `detail` · `Deferred` chưa kiểm được vì module liên quan chưa có (**không chặn**; hiện không mục nào dùng) |
| `detail` | `string` | ✔ | Đã có gì, hoặc thiếu đúng cái gì |
| `pendingFunction` | `string` | ✔ | Chỉ ở `Deferred`: FR sẽ cấp dữ liệu. **Nay luôn `null`** — không mục nào còn `Deferred` |

---

## Kỳ học

### `GET /terms`

**Quyền** `any` · `FR-ACD-01` · **có phân trang**

**Query** *(cộng `page`, `pageSize`)*

| Tham số | Kiểu | Bắt buộc | Ràng buộc |
| --- | --- | --- | --- |
| `q` | `string` | | Tìm trong mã và tên kỳ |
| `status` | `TermStatus` | | |
| `sort` | `string` | | `code` · `name` · `startDate`, thêm `-` để giảm dần. Mặc định: **kỳ mới tạo trước** |

**Response `200`** — `data: Term[]`

```json
[
  {
    "id": 2, "code": "FA26", "name": "Fall 2026",
    "startDate": null, "endDate": null,
    "baselineDeadline": "2026-11-16T16:59:00Z", "aiEnabled": true, "status": "Active",
    "teamCount": 42, "roundCount": 5, "createdAt": "2026-08-20T02:00:00Z"
  }
]
```

### `GET /terms/{id}`

**Quyền** `any` · **Response `200`** — `Term`.

### `POST /terms`

**Quyền** `ProgramManager` · `FR-ACD-01`. Kỳ mới được **tạo sẵn 7 phần OGA** theo syllabus.

**Body**

| Field | Kiểu | Bắt buộc | Ràng buộc |
| --- | --- | --- | --- |
| `code` | `string` | ✔ | ≤ 10, chỉ chữ và số; server đổi sang chữ hoa |
| `name` | `string` | ✔ | ≤ 100 |
| `startDate` | `date` | | |
| `endDate` | `date` | | Gửi cả hai thì phải sau `startDate` |
| `baselineDeadline` | `datetime` | | Đặt sau cũng được. Kỳ có khai ngày thì phải nằm trong khoảng đó |
| `status` | `TermStatus` | | Mặc định `Upcoming` |

```json
{ "code": "SP27", "name": "Spring 2027" }
```

**Response `201`** — `Term`.

**Lỗi riêng**

| HTTP | `code` | Khi nào | Frontend nên làm gì |
| --- | --- | --- | --- |
| 409 | `TERM_CODE_TAKEN` | Mã kỳ đã có | Báo lỗi ở ô `code` |
| 400 | `BASELINE_DEADLINE_OUTSIDE_TERM` | Kỳ có khai ngày và `baselineDeadline` nằm ngoài khoảng đó | Báo lỗi ở ô hạn baseline |

### `PATCH /terms/{id}`

**Quyền** `ProgramManager` · `FR-ACD-01` — gồm cả **đặt** và **gia hạn** hạn baseline.

**Body** — field **không gửi hoặc `null` = không đổi**.

| Field | Kiểu | Ràng buộc |
| --- | --- | --- |
| `name` | `string` | ≤ 100, không rỗng |
| `startDate`, `endDate` | `date` | Sau khi áp mà có đủ hai ngày thì `endDate` phải sau `startDate` |
| `baselineDeadline` | `datetime` | Đặt hoặc gia hạn |
| `clearBaselineDeadline` | `bool` | `true` = **gỡ** hạn baseline. Không gửi cùng `baselineDeadline` |
| `status` | `TermStatus` | |

**Response `200`** — `Term`. **Lỗi riêng:** `400 BASELINE_DEADLINE_OUTSIDE_TERM`.

### `DELETE /terms/{id}`

**Quyền** `ProgramManager` · **Response `204`.**

**Lỗi riêng**

| HTTP | `code` | Khi nào | Frontend nên làm gì |
| --- | --- | --- | --- |
| 409 | `TERM_HAS_TEAMS` | Kỳ đã có nhóm; kèm `teamCount` | Gợi ý đặt `status = Closed` thay vì xoá |

### `GET /terms/{id}/oga-components`

**Quyền** `any` · `FR-ACD-07` · **Response `200`** — `OgaComponentSet`

```json
{
  "termId": 2,
  "components": [
    { "id": 11, "reportNo": 1, "name": "Project Introduction (Report 1)", "weightPercent": 4, "minPartScore": 2 },
    { "id": 12, "reportNo": 2, "name": "Project Management Plan (Report 2)", "weightPercent": 8, "minPartScore": 2 }
  ],
  "totalWeightPercent": 100,
  "isLocked": false,
  "ogaScoreCount": 0
}
```

### `PUT /terms/{id}/oga-components`

**Quyền** `ProgramManager` · `FR-ACD-07` — **thay cả bộ**, gửi đủ mọi phần.

**Body**

| Field | Kiểu | Bắt buộc | Ràng buộc |
| --- | --- | --- | --- |
| `components[]` | array | ✔ | ≥ 1 phần; mỗi `reportNo` một lần; **tổng `weightPercent` = 100** |
| `components[].reportNo` | `int` | ✔ | 1–7 |
| `components[].name` | `string` | ✔ | ≤ 100 |
| `components[].weightPercent` | `decimal` | ✔ | 0–100 |
| `components[].minPartScore` | `decimal` | | 0–10; bỏ trống = `2` |

**Response `200`** — `OgaComponentSet`.

**Lỗi riêng**

| HTTP | `code` | Khi nào | Frontend nên làm gì |
| --- | --- | --- | --- |
| 400 | `OGA_WEIGHT_SUM_INVALID` | Tổng trọng số khác 100; kèm `actualSum` | Hiện tổng hiện tại. Nên tự cộng và chặn nút Lưu trước khi gửi |
| 423 | `OGA_COMPONENTS_LOCKED` | Kỳ đã có điểm OGA; kèm `ogaScoreCount` | Khoá form (đọc trước từ `isLocked`) |

---

## Import

Hai endpoint import nhận `multipart/form-data` với **một file ở field `file`**, định dạng `.xlsx` hoặc
`.csv`, ≤ 50 MB. Chúng chạy **nền**: trả `202` kèm `ImportBatch` (`status = Processing`), frontend poll
`GET /import-batches/{id}` tới khi `status` là `Completed` hoặc `Failed` (README §1.7).

**Lỗi riêng khi gửi file** (trả ngay, trước khi chạy nền)

| HTTP | `code` | Khi nào |
| --- | --- | --- |
| 400 | `IMPORT_FILE_REQUIRED` | Không có file ở field `file`, hoặc file rỗng |
| 415 | `UNSUPPORTED_MEDIA_TYPE` | Không phải `.xlsx` / `.csv` |
| 413 | `PAYLOAD_TOO_LARGE` | File > 50 MB |

### Đọc kết quả import

- **`Completed` KHÔNG có nghĩa mọi dòng đều vào được** — luôn hiện `succeededRows`, `failedRows` và bảng `errors`.
- **`Failed`** = cả file không xử lý được; lý do ở `errors[0]` với **`rowNumber = 0`**.
- `rowNumber` là số dòng **trong file** (1-based, tính cả dòng tiêu đề) — người dùng mở Excel là thấy.
- Luật thành phần nhóm áp cho **cả nhóm**: một nhóm vi phạm thì **mọi dòng** của nhóm đó đều báo lỗi.

| `errors[].code` | Nghĩa |
| --- | --- |
| `IMPORT_FILE_EMPTY` | *(cả file, `Failed`)* Không có dòng dữ liệu nào |
| `IMPORT_FILE_MISSING_COLUMNS` | *(cả file, `Failed`)* Thiếu cột bắt buộc — `message` nêu tên cột |
| `INTERNAL_ERROR` | *(cả file, `Failed`)* Lỗi hệ thống khi xử lý — cho người dùng import lại |
| `MISSING_VALUE` | Thiếu giá trị ở cột bắt buộc |
| `INVALID_VALUE` | Giá trị sai định dạng |
| `IDENTITY_MISMATCH` | Email / mã số không khớp với tài khoản đã có |
| `LECTURER_NOT_IMPORTED` | GVHD trong file nhóm chưa được import giảng viên |
| `STUDENT_IN_ANOTHER_TEAM` | Sinh viên đã thuộc nhóm khác của cùng kỳ |
| `TEAM_COMPOSITION_INVALID` | Nhóm không đúng một leader, hoặc quá 2 GVHD |
| `DUPLICATE_IN_FILE` | Dòng trùng trong cùng file |

**Cột của file.** Tên cột không phân biệt hoa thường, bỏ qua khoảng trắng, `_` và `-` (`Student Code`,
`student_code`, `studentcode` đều được).

| File | Cột bắt buộc | Cột tuỳ chọn |
| --- | --- | --- |
| Giảng viên | `email`, `lecturerCode`, `fullName` | `department` |
| Nhóm — **một dòng = một sinh viên**, cột của nhóm lặp lại ở mọi dòng của nhóm | `projectCode`, `nameEn`, `studentEmail`, `studentCode`, `studentFullName`, `isLeader` | `nameVi`, `description`, `major`, `cohort`, `supervisorEmail`, `secondSupervisorEmail` |

`isLeader` nhận `true/false`, `1/0`, `yes/no`, `x`, `có/không`. **Phải import giảng viên trước** — file
nhóm không tạo tài khoản giảng viên.

### `POST /terms/{id}/imports/lecturers`

**Quyền** `Admin | ProgramManager` · `FR-ACD-06` · **Response `202`** — `ImportBatch`.

### `POST /terms/{id}/imports/teams`

**Quyền** `ProgramManager` · `FR-ACD-02` · **Response `202`** — `ImportBatch`.

```json
{
  "id": 31, "importType": "TeamList", "termId": 2, "fileName": "fa26-teams.xlsx",
  "status": "Processing", "totalRows": 0, "succeededRows": 0, "failedRows": 0,
  "errors": [], "createdAt": "2026-10-23T02:00:00Z", "completedAt": null
}
```

### `GET /import-batches/{id}`

**Quyền** `Admin | ProgramManager` · **Response `200`** — `ImportBatch`

```json
{
  "id": 31, "importType": "TeamList", "termId": 2, "fileName": "fa26-teams.xlsx",
  "status": "Completed", "totalRows": 120, "succeededRows": 117, "failedRows": 3,
  "errors": [
    { "rowNumber": 14, "code": "LECTURER_NOT_IMPORTED", "message": "GVHD nguyenvana@fpt.edu.vn chưa được import." }
  ],
  "createdAt": "2026-10-23T02:00:00Z", "completedAt": "2026-10-23T02:00:07Z"
}
```

### `GET /terms/{id}/imports`

**Quyền** `Admin | ProgramManager` · **Response `200`** — `data: ImportBatch[]`, mới nhất trước,
**không phân trang**.

---

## Nhóm

### `GET /terms/{id}/teams`

**Quyền** `ProgramManager` · `FR-ACD-03` · **có phân trang**

**Query** *(cộng `page`, `pageSize`)*

| Tham số | Kiểu | Bắt buộc | Ràng buộc |
| --- | --- | --- | --- |
| `q` | `string` | | Tìm trong mã đề tài và tên đề tài |
| `status` | `TeamStatus` | | |
| `missingLeader` | `bool` | | `true` = chỉ nhóm **chưa có leader** |
| `missingSupervisor` | `bool` | | `true` = chỉ nhóm **chưa có GVHD** |
| `sort` | `string` | | `projectCode` *(mặc định)* · `nameEn`, thêm `-` để giảm dần |

**Response `200`** — `data: TeamListItem[]`.

### `POST /terms/{id}/teams`

**Quyền** `ProgramManager` · `FR-ACD-03`. Nhóm mới có `status = Active`.

**Body**

| Field | Kiểu | Bắt buộc | Ràng buộc |
| --- | --- | --- | --- |
| `projectCode` | `string` | ✔ | ≤ 20; duy nhất trong kỳ; server đổi sang chữ hoa |
| `nameEn` | `string` | ✔ | ≤ 300 |
| `nameVi` | `string` | | ≤ 300 |
| `description` | `string` | | |
| `members[]` | array | ✔ | ≥ 1; mỗi sinh viên một lần; **đúng một** `isLeader = true` |
| `members[].studentId` | `int` | ✔ | `id` người dùng có hồ sơ sinh viên |
| `members[].isLeader` | `bool` | ✔ | |
| `supervisors[]` | array | | Tối đa 2; nếu có thì **đúng một** `isPrimary = true` |
| `supervisors[].lecturerId` | `int` | ✔ | `id` người dùng có hồ sơ giảng viên |
| `supervisors[].isPrimary` | `bool` | ✔ | |

```json
{
  "projectCode": "FA26SE121", "nameEn": "TriAssess", "nameVi": null,
  "members": [ { "studentId": 17, "isLeader": true }, { "studentId": 18, "isLeader": false } ],
  "supervisors": [ { "lecturerId": 3, "isPrimary": true } ]
}
```

**Response `201`** — `TeamDetail`.

**Lỗi riêng**

| HTTP | `code` | Khi nào | Field phụ |
| --- | --- | --- | --- |
| 409 | `TEAM_PROJECT_CODE_TAKEN` | Mã đề tài đã có trong kỳ | |
| 400 | `TEAM_LEADER_REQUIRED` | Không có đúng một leader | `leaderCount` |
| 400 | `TEAM_TOO_MANY_SUPERVISORS` | Quá 2 GVHD | `maxSupervisors`, `actual` |
| 400 | `TEAM_PRIMARY_SUPERVISOR_REQUIRED` | Có GVHD nhưng không đúng một GVHD chính | |
| 409 | `STUDENT_ALREADY_IN_TEAM` | Sinh viên đã thuộc nhóm khác của cùng kỳ | `studentCode`, `teamProjectCode` |
| 404 | `NOT_FOUND` | Một `studentId` / `lecturerId` không có hồ sơ tương ứng | |

### `GET /teams/{id}`

**Quyền** `any` · **Response `200`** — `TeamDetail`

**Định danh cá nhân bị che với người ngoài nhóm.** Endpoint mở cho mọi người đăng nhập vì thành viên cần
xem nhóm mình, hội đồng cần xem nhóm mình chấm, và danh sách đề tài của một kỳ không phải thông tin bí mật
trong trường. Nhưng `id` nhóm là số **tuần tự**, nên một endpoint mở mà trả email là một endpoint xuất được
danh bạ của cả trường bằng một vòng lặp — đây là lớp 2 của `NFR-05` cho `FR-ACD-03`.

| Người gọi | `studentCode`, `lecturerCode`, `email` |
| --- | --- |
| `ProgramManager`, `Admin` | giá trị thật |
| Thành viên nhóm *(mọi thành viên, không chỉ leader)* | giá trị thật |
| GVHD của nhóm | giá trị thật |
| Thành viên hội đồng của một lượt **còn hiệu lực** của nhóm | giá trị thật — `BR-31` **không** áp: mã và email không phải chứng cứ tool |
| Mọi người khác | **`null`** |

**Che chứ không chặn**: người ngoài vẫn nhận `200` với đủ `projectCode`, `nameEn`, `description`,
`members[].fullName` và `supervisors[].fullName`. Không có mã lỗi mới, không có `403`.

```json
{
  "id": 4, "termId": 2, "projectCode": "FA26SE121", "nameEn": "TriAssess", "nameVi": null,
  "description": "Hệ thống đánh giá đồ án ba nguồn.", "status": "Active", "importBatchId": 31,
  "members": [
    { "studentId": 17, "studentCode": "SE184279", "fullName": "Lê Giang", "email": "gianglse184279@fpt.edu.vn", "major": "SE", "cohort": "K18", "isLeader": true }
  ],
  "supervisors": [
    { "lecturerId": 3, "lecturerCode": "LEC0042", "fullName": "Lâm Hữu Khánh Phương", "email": "phuonglhk@fpt.edu.vn", "department": "SE", "isPrimary": true }
  ],
  "createdAt": "2026-10-23T02:00:07Z"
}
```

### `PATCH /teams/{id}`

**Quyền** `ProgramManager` · `FR-ACD-03`. **Chỉ sửa được khi mọi mốc của kỳ còn `Draft`.**

**Body** — field **không gửi hoặc `null` = không đổi**.

| Field | Kiểu | Ràng buộc |
| --- | --- | --- |
| `nameEn` | `string` | ≤ 300, không rỗng |
| `nameVi` | `string` | ≤ 300 |
| `status` | `TeamStatus` | |
| `members[]` | array | Gửi lên là **thay cả danh sách**; luật như `POST /terms/{id}/teams` |
| `supervisors[]` | array | Gửi lên là **thay cả danh sách**; `[]` = bỏ hết GVHD |

**Response `200`** — `TeamDetail`.

**Lỗi riêng:** các mã thành phần nhóm như `POST /terms/{id}/teams`, cộng:

| HTTP | `code` | Khi nào | Frontend nên làm gì |
| --- | --- | --- | --- |
| 423 | `TEAM_COMPOSITION_LOCKED` | Một mốc của kỳ đã rời `Draft`; kèm `roundName` | Khoá form, hiện tên mốc đã mở |

### `PATCH /teams/{id}/description`

**Quyền** `Student +leader(team)` · `FR-ACD-05`

**Body**

| Field | Kiểu | Bắt buộc | Ràng buộc |
| --- | --- | --- | --- |
| `description` | `string` | | Không giới hạn độ dài. `null` hoặc rỗng = **gỡ** mô tả |

**Response `200`** — `TeamDetail`. Sinh viên không phải leader của nhóm này → `403 FORBIDDEN_ASSIGNMENT`.

---

## Chuỗi mốc

### `GET /terms/{id}/rounds`

**Quyền** `any` · `FR-ACD-04` · **không phân trang**, sắp theo `sequence`

**Query**

| Tham số | Kiểu | Bắt buộc | Ràng buộc |
| --- | --- | --- | --- |
| `status` | `RoundStatus` | | |

**Response `200`** — `data: Round[]`.

### `POST /terms/{id}/rounds`

**Quyền** `ProgramManager` · `FR-ACD-04`

**Body** — field tuỳ chọn để trống thì nhận **mặc định của loại mốc** (bảng dưới).

| Field | Kiểu | Bắt buộc | Ràng buộc |
| --- | --- | --- | --- |
| `milestoneType` | `MilestoneType` | ✔ | Không đổi được sau khi tạo |
| `name` | `string` | ✔ | ≤ 100 |
| `sequence` | `int` | ✔ | ≥ 1, duy nhất trong kỳ |
| `frameworkId` | `int` | ✔ trừ `SecondDefense` | Khung đã `Published`, **cùng `milestoneType`**. **Không gửi** với `SecondDefense` |
| `sourceRoundId` | `int` | ✔ chỉ với `SecondDefense` | Mốc cùng kỳ, có `outcomeMode ≠ None`. **Không gửi** với loại khác |
| `outcomeMode` | `OutcomeMode` | | |
| `reviewerPolicy` | `ReviewerPolicy` | | |
| `slotRegistrationDeadline` | `datetime` | | Mặc định `null` |
| `finalizeCutoffHours` | `int` | | ≥ 0; mặc định `0` |
| `requiredTeamSlots` | `int` | | ≥ 1; mặc định `10` |
| `teamsPerCouncilSlot` | `int` | | ≥ 1; mặc định `3` |
| `maxSessionsPerLecturer` | `int` | | ≥ 1; mặc định `null` = không giới hạn |
| `decisionPublishHours` | `int` | | ≥ 1; mặc định `48` |
| `requiredArtifactTypes` | `string[]` | | Mã tag đang hoạt động; mặc định `[]` |

**Mặc định theo loại mốc** (thành phần hội đồng được tạo sẵn; sửa bằng `PUT /rounds/{id}/council-roles`):

| `milestoneType` | `outcomeMode` | `reviewerPolicy` | Hội đồng |
| --- | --- | --- | --- |
| `ScopeReview` | `None` | `Free` | 2 `Reviewer` |
| `DesignReview` | `None` | `KeepAtLeastOne` | 2 `Reviewer` |
| `EligibilityCommittee` | `ClaimCeiling` | `AllNew` | 3 `Reviewer` |
| `DefenseCommittee` | `ScoreMatrix` | `Free` | 1 `Chair`, 1 `Secretary`, 3 `Reviewer` |
| `SecondDefense` | `ScoreMatrix` | `KeepAtLeastOne` | 1 `Chair`, 1 `Secretary`, 3 `Reviewer` |

Cột *Hội đồng* theo `BR-09`. Mặc định chỉ áp cho mốc **tạo mới**: mốc đã có giữ thành phần đang lưu, và mốc
clone từ kỳ trước (`FR-ACD-09`) chép thành phần của mốc gốc.

```json
{ "milestoneType": "ScopeReview", "name": "Review 1", "sequence": 1, "frameworkId": 5 }
```

**Response `201`** — `Round` (`status = Draft`)

```json
{
  "id": 7, "termId": 2, "milestoneType": "ScopeReview", "outcomeMode": "None",
  "name": "Review 1", "sequence": 1,
  "framework": { "id": 5, "code": "SE-REVIEW-1", "version": 1, "name": "Review 1 — Scope", "status": "Published" },
  "sourceRoundId": null, "slotRegistrationDeadline": null,
  "finalizeCutoffHours": 0, "requiredTeamSlots": 10, "teamsPerCouncilSlot": 3, "maxSessionsPerLecturer": null,
  "reviewerPolicy": "Free", "decisionPublishHours": 48, "status": "Draft",
  "councilRoles": [ { "councilRole": "Reviewer", "memberCount": 2 } ],
  "requiredArtifactTypes": [], "isConfigurable": true, "createdAt": "2026-10-23T03:00:00Z"
}
```

**Lỗi riêng** (dùng chung cho `PATCH /rounds/{id}`)

| HTTP | `code` | Khi nào |
| --- | --- | --- |
| 409 | `ROUND_SEQUENCE_TAKEN` | Kỳ đã có mốc ở `sequence` này |
| 400 | `FRAMEWORK_NOT_PUBLISHED` | Khung chưa `Published` |
| 400 | `FRAMEWORK_MILESTONE_TYPE_MISMATCH` | Khung thuộc loại mốc khác |
| 400 | `FRAMEWORK_NOT_ALLOWED_FOR_SECOND_DEFENSE` | Mốc `SecondDefense` mà gửi `frameworkId` |
| 400 | `SOURCE_ROUND_REQUIRED` | Mốc `SecondDefense` thiếu `sourceRoundId` |
| 400 | `SOURCE_ROUND_NOT_ALLOWED` | Mốc khác `SecondDefense` mà gửi `sourceRoundId` |
| 400 | `SOURCE_ROUND_NOT_IN_SAME_TERM` | Mốc nguồn thuộc kỳ khác |
| 400 | `SOURCE_ROUND_NOT_BINDING` | Mốc nguồn có `outcomeMode = None` |
| 400 | `ARTIFACT_TYPE_INACTIVE` | Có tag tài liệu đang bị vô hiệu hoá |
| 404 | `NOT_FOUND` | `frameworkId`, `sourceRoundId` hoặc mã tag không tồn tại |

Loại mốc thường mà thiếu `frameworkId` → `400 VALIDATION_FAILED` với `errors.frameworkId`.

**Gợi ý form:** chọn `milestoneType = SecondDefense` thì ẩn ô khung và hiện ô mốc nguồn (chỉ liệt kê
mốc cùng kỳ có `outcomeMode ≠ None`); loại khác thì ngược lại, và chỉ liệt kê khung `Published` cùng loại.

### `POST /terms/{id}/rounds/delete`

**Quyền** `ProgramManager` · `FR-ACD-09`. Body: `{ "roundIds": [7, 8] }`; một ID cũng hợp lệ.
Tất cả ID phải thuộc kỳ trên URL và còn `Draft`. Nếu mốc được chọn là nguồn của một mốc khác,
phải chọn xóa cả mốc phụ thuộc. Xóa cả tập trong một lần lưu, gồm vai hội đồng, tag bắt buộc
và slot đã sinh. Không xóa mốc đã mở hoặc slot đã có lịch rảnh đăng ký.

**Response `204`**. Lỗi `400 VALIDATION_FAILED` khi danh sách rỗng, `404 NOT_FOUND`
khi có ID không thuộc kỳ, `409 ROUND_DELETE_BLOCKED` khi vi phạm điều kiện xóa.

### `GET /rounds/{id}`

**Quyền** `any` · **Response `200`** — `Round`.

### `PATCH /rounds/{id}`

**Quyền** `ProgramManager` · `FR-ACD-04`. **Chỉ khi `isConfigurable = true`** (mốc `Draft` hoặc `SlotRegistration`).

**Body** — field **không gửi hoặc `null` = không đổi**. Nhận các field như `POST` **trừ**
`milestoneType` và `requiredArtifactTypes`, cộng hai cờ gỡ giá trị:

| Field | Kiểu | Ý nghĩa |
| --- | --- | --- |
| `clearSlotRegistrationDeadline` | `bool` | `true` = gỡ hạn đăng ký slot. Không gửi cùng `slotRegistrationDeadline` |
| `clearMaxSessionsPerLecturer` | `bool` | `true` = bỏ giới hạn. Không gửi cùng `maxSessionsPerLecturer` |

**Response `200`** — `Round`.

**Lỗi riêng:** như `POST /terms/{id}/rounds`, cộng:

| HTTP | `code` | Khi nào | Frontend nên làm gì |
| --- | --- | --- | --- |
| 409 | `ROUND_NOT_CONFIGURABLE` | Mốc đã qua `SlotRegistration`; kèm `status` | Khoá form (đọc trước từ `isConfigurable`) |
| 423 | `ROUND_CLOSED` | Mốc `Closed` — chỉ đọc | Khoá form |

### `PUT /rounds/{id}/council-roles`

**Quyền** `ProgramManager` · `FR-ACD-04` — **thay cả thành phần hội đồng**. Chỉ khi `isConfigurable = true`.

**Body**

| Field | Kiểu | Bắt buộc | Ràng buộc |
| --- | --- | --- | --- |
| `roles[]` | array | ✔ | ≥ 1; mỗi `councilRole` một lần |
| `roles[].councilRole` | `CouncilRole` | ✔ | |
| `roles[].memberCount` | `int` | ✔ | ≥ 1 |

```json
{ "roles": [ { "councilRole": "Chair", "memberCount": 1 }, { "councilRole": "Secretary", "memberCount": 1 }, { "councilRole": "Reviewer", "memberCount": 3 } ] }
```

**Response `200`** — `Round`. **Lỗi riêng:** `409 ROUND_NOT_CONFIGURABLE` · `423 ROUND_CLOSED`.

### `GET /rounds/{id}/required-artifact-types`

**Quyền** `any` · `FR-ACD-04` · **Response `200`** — `RoundRequiredArtifactTypes`

| Field | Kiểu | Ý nghĩa |
| --- | --- | --- |
| `roundId` | `int` | |
| `required[]` | array | Tag đang bắt buộc: `{ code, name, sortOrder, isActive }` |
| `available[]` | array | **Mọi tag đang hoạt động** — dùng làm danh sách chọn |
| `isConfigurable` | `bool` | `false` → khoá ô chọn |

### `PUT /rounds/{id}/required-artifact-types`

**Quyền** `ProgramManager` · `FR-ACD-04` — **thay cả tập**. Chỉ khi `isConfigurable = true`.

**Body**

| Field | Kiểu | Bắt buộc | Ràng buộc |
| --- | --- | --- | --- |
| `artifactTypeCodes` | `string[]` | ✔ | Mã tag ≤ 20, không trùng. `[]` hợp lệ = không bắt buộc tài liệu nào |

**Response `200`** — `Round`. **Lỗi riêng:** `400 ARTIFACT_TYPE_INACTIVE` · `404 NOT_FOUND` (mã tag
không tồn tại) · `409 ROUND_NOT_CONFIGURABLE` · `423 ROUND_CLOSED`.

---

## Vòng đời mốc

```
Draft → SlotRegistration → Scheduling → Submission → Reviewing → Closed
          │
          └─► Draft   (quay lui duy nhất được phép — bắt buộc có lý do)
```

Mỗi lần chỉ đi **một bước**. `Closed` là trạng thái cuối, chỉ đọc. **Luồng giao diện gợi ý:** gọi
`preflight` để vẽ nút và danh sách điều kiện → người dùng bấm → gọi `transitions`.

Với mọi bước tiến, tất cả mốc có `sequence` nhỏ hơn **trong cùng kỳ** phải `Closed`.
Điều kiện này không so sánh ngày kết thúc kỳ và không chặn mốc thuộc kỳ khác; vì vậy mốc cuối
của kỳ trước có thể còn chạy khi kỳ mới bắt đầu. Bước quay lui `SlotRegistration → Draft`
không bị điều kiện chuỗi chặn.

### `GET /rounds/{id}/transitions/preflight`

**Quyền** `ProgramManager` · `FR-ACD-08` — kiểm trước, **không đổi gì**.

**Response `200`** — `TransitionPreflight`

| Field | Kiểu | Ý nghĩa |
| --- | --- | --- |
| `roundId` | `int` | |
| `currentStatus` | `RoundStatus` | |
| `isReadOnly` | `bool` | `true` = mốc `Closed` |
| `targets[]` | array | Các bước đi được (bước tiến, và bước quay lui nếu có); rỗng khi `Closed` |
| `targets[].to` | `RoundStatus` | |
| `targets[].isRollback` | `bool` | `true` → bắt người dùng nhập lý do |
| `targets[].canTransition` | `bool` | **`false` → khoá nút**; xem mục `Failed` trong `checks` |
| `targets[].checks[]` | `TransitionCheck[]` | |

```json
{
  "roundId": 7, "currentStatus": "Draft", "isReadOnly": false,
  "targets": [
    {
      "to": "SlotRegistration", "isRollback": false, "canTransition": false,
      "checks": [
        { "key": "framework.publishedAndMatching", "description": "Khung đánh giá đã Published và cùng loại mốc", "status": "Passed", "detail": "SE-REVIEW-1 v1.", "pendingFunction": null },
        { "key": "councilRoles.configured", "description": "Đã cấu hình thành phần hội đồng", "status": "Passed", "detail": "1 vai hội đồng.", "pendingFunction": null },
        { "key": "slotRegistrationDeadline.set", "description": "Đã đặt hạn đăng ký slot", "status": "Failed", "detail": "Chưa đặt `slotRegistrationDeadline`.", "pendingFunction": null },
        { "key": "timeSlots.generated", "description": "Đã sinh slot thời gian cho mốc", "status": "Failed", "detail": "Mốc chưa có slot thời gian nào nên không ai đăng ký được. Sinh bằng POST /rounds/{id}/time-slots (FR-SCH-02).", "pendingFunction": null }
      ]
    }
  ]
}
```

**Các `key` theo bước chuyển**

| Bước | `key` |
| --- | --- |
| Mọi bước tiến nếu còn mốc trước chưa đóng | `roundChain.previousClosed` (`Failed`) |
| `Draft → SlotRegistration` | `framework.publishedAndMatching` *(hoặc `sourceRound.bindingInSameTerm` với `SecondDefense`)* · `councilRoles.configured` · `slotRegistrationDeadline.set` · `timeSlots.generated` |
| `SlotRegistration → Scheduling` | `teams.slotQuotaMet` · `lecturers.availabilityDeclared` |
| `SlotRegistration → Draft` | `availabilities.none` |
| `Scheduling → Submission` | `schedule.published` |
| `Submission → Reviewing` | `submissionWindow.closable` |
| `Reviewing → Closed` | `reviewSessions.allCompletedOrCancelled` · `milestoneDecisions.allPublished` |

**Không mục nào còn `Deferred`.** Bảy mục từng phụ thuộc module SCH và TRI nay đọc dữ liệu thật, đúng
như bản 1.0.0 đã hứa — **`key` không đổi**. Chúng chia làm hai nhóm theo việc có chặn hay không:

| Mục | Chặn? | Đọc gì |
| --- | --- | --- |
| `timeSlots.generated` | **Có** (`Failed`) | Mốc phải có ít nhất một slot (`FR-SCH-02`) |
| `availabilities.none` | **Có** (`Failed`) | Quay lui chỉ khi chưa có dòng lịch rảnh nào |
| `schedule.published` | **Có** (`Failed`) | Chính bộ điều kiện công bố lịch của `FR-SCH-10` |
| `reviewSessions.allCompletedOrCancelled` | **Có** (`Failed`) | Không còn lượt `Scheduled`/`InProgress` |
| `milestoneDecisions.allPublished` | **Có** (`Failed`) | Không còn quyết định chưa `Published`, và mọi nhóm có lượt đều đã có quyết định |
| `teams.slotQuotaMet` | **Không** (`Warning`) | Nhóm chưa khai đủ `requiredTeamSlots` |
| `lecturers.availabilityDeclared` | **Không** (`Warning`) | GVHD của kỳ chưa khai slot nào |

Hai mục cuối là `Warning` chứ không `Failed` vì `FR-ACD-08` nói bước `SlotRegistration → Scheduling` đi khi
**PM đóng đợt đăng ký**, và hai danh sách này chỉ được *liệt kê*. Hiện chúng bằng nhãn cảnh báo (*"còn
thiếu"*) — **không** phải dấu ✔ và **không** khoá nút. `detail` chứa danh sách mã nhóm / mã giảng viên còn
thiếu, cắt ở 10 phần tử kèm `…`.

### `POST /rounds/{id}/transitions`

**Quyền** `ProgramManager` · `FR-ACD-08`

**Body**

| Field | Kiểu | Bắt buộc | Ràng buộc |
| --- | --- | --- | --- |
| `to` | `RoundStatus` | ✔ | Bước tiến kế tiếp, hoặc `Draft` khi đang `SlotRegistration` |
| `reason` | `string` | Khi quay lui về `Draft` | ≤ 500 |

**Response `200`** — `TransitionResult`

| Field | Kiểu | Ý nghĩa |
| --- | --- | --- |
| `roundId` | `int` | |
| `from`, `to` | `RoundStatus` | |
| `transitionedAt` | `datetime` | |
| `deferredChecks[]` | `TransitionCheck[]` | Điều kiện **chưa kiểm được** lúc chuyển. **Nay luôn rỗng**; field được giữ để màn hình không phải sửa cùng lúc với backend |
| `warningChecks[]` | `TransitionCheck[]` | Điều kiện **chưa đạt nhưng không chặn** lúc chuyển — không phải lỗi, nên cho người dùng xem. Cũng được ghi vào `AuditLogs` |
| `round` | `Round` | Mốc sau khi chuyển — dùng để cập nhật màn hình |

**Lỗi riêng**

| HTTP | `code` | Khi nào | Field phụ | Frontend nên làm gì |
| --- | --- | --- | --- | --- |
| 423 | `ROUND_CLOSED` | Mốc đã `Closed` | | Khoá mọi nút chuyển |
| 409 | `TRANSITION_NOT_ALLOWED` | Nhảy cóc, hoặc quay lui ngoài chỗ cho phép | `from`, `to`, `allowedNext` (✔ null) | Tải lại `preflight` |
| 409 | `TRANSITION_PRECONDITIONS_NOT_MET` | Còn điều kiện `Failed` | `from`, `to`, `blockers: TransitionCheck[]` | Hiện danh sách `blockers` |

Quay lui mà thiếu `reason` → `400 VALIDATION_FAILED` với `errors.reason`.

---

## Clone chuỗi mốc sang kỳ mới

Clone **có**: loại mốc, thứ tự, `outcomeMode`, các tham số, vai hội đồng, tài liệu bắt buộc, tham chiếu
khung; `sourceRoundId` của `SecondDefense` được ánh xạ sang mốc tương ứng trong kỳ mới. Clone **không**
có: mọi ngày và hạn (về `null` — PM phải đặt lại), slot, lịch rảnh, hội đồng, nhóm, minh chứng, điểm,
quyết định. Mọi mốc mới ở `Draft`.

`frameworkStrategy`: `KeepVersion` = giữ đúng phiên bản khung kỳ nguồn đang dùng · `LatestPublished` =
dùng phiên bản `Published` mới nhất của cùng khung.

### `GET /terms/{id}/rounds/clone-preview`

**Quyền** `ProgramManager` · `FR-ACD-09` — `{id}` là **kỳ đích**. Không đổi gì, và **không trả lỗi khi
chưa clone được** — xem `canClone`.

**Query**

| Tham số | Kiểu | Bắt buộc | Ràng buộc |
| --- | --- | --- | --- |
| `sourceTermId` | `int` | ✔ | Khác kỳ đích |
| `frameworkStrategy` | `FrameworkStrategy` | | Mặc định `KeepVersion` |

**Response `200`** — `ClonePreview`

| Field | Kiểu | Null | Ý nghĩa |
| --- | --- | --- | --- |
| `sourceTermId`, `targetTermId` | `int` | | |
| `frameworkStrategy` | `FrameworkStrategy` | | |
| `canClone` | `bool` | | `false` → khoá nút clone, hiện `blockers` |
| `blockers` | `string[]` | | Lý do chưa clone được, viết sẵn để hiển thị |
| `rounds[]` | array | | Mốc sẽ được tạo — xem dưới |
| `notCloned` | `string[]` | | Những thứ **không** được clone, viết sẵn — **nội dung chính của hộp xác nhận** |

`rounds[]`: `{ sourceRoundId, sequence, milestoneType, outcomeMode, name, councilRoleCount,
requiredArtifactTypes: string[], framework (✔ null): { id, code, version, changedFromSource },
mappedSourceRoundSequence (✔ null) }` — `changedFromSource = true` nghĩa là sẽ dùng phiên bản khung
**khác** kỳ nguồn; nên làm nổi bật.

### `POST /terms/{id}/rounds/clone`

**Quyền** `ProgramManager` · `FR-ACD-09` — `{id}` là **kỳ đích**, phải **chưa có mốc nào**.

**Body**

| Field | Kiểu | Bắt buộc | Ràng buộc |
| --- | --- | --- | --- |
| `sourceTermId` | `int` | ✔ | Khác kỳ đích |
| `frameworkStrategy` | `FrameworkStrategy` | ✔ | |

**Response `201`** — `CloneResult`: `{ id, sourceTermId, targetTermId, frameworkStrategy, clonedAt,
createdRounds: Round[] }`.

**Lỗi riêng**

| HTTP | `code` | Khi nào | Field phụ |
| --- | --- | --- | --- |
| 409 | `TARGET_TERM_HAS_ROUNDS` | Kỳ đích đã có mốc | `roundCount` |
| 400 | `SOURCE_TERM_HAS_NO_ROUNDS` | Kỳ nguồn không có mốc nào | |
| 409 | `FRAMEWORK_NO_PUBLISHED_VERSION` | `LatestPublished` nhưng một khung không có phiên bản `Published` nào | `frameworkCode`, `milestoneType` |

Gọi `clone-preview` trước thì gần như không gặp ba lỗi này.

---

## TypeScript

```ts
import type { MilestoneType, OutcomeMode, CouncilRole } from './auth';

export type TermStatus = 'Upcoming' | 'Active' | 'Closed';
export type TeamStatus = 'Active' | 'Suspended' | 'Completed';
export type ReviewerPolicy = 'Free' | 'KeepAtLeastOne' | 'AllNew';
export type RoundStatus = 'Draft' | 'SlotRegistration' | 'Scheduling' | 'Submission' | 'Reviewing' | 'Closed';
export type FrameworkStatus = 'Draft' | 'Published' | 'Archived';
export type ImportType = 'TeamList' | 'LecturerList';
export type ImportStatus = 'Processing' | 'Completed' | 'Failed';
export type FrameworkStrategy = 'KeepVersion' | 'LatestPublished';
export type CheckStatus = 'Passed' | 'Failed' | 'Warning' | 'Deferred';

export interface Term {
  id: number; code: string; name: string; startDate: string | null; endDate: string | null;
  baselineDeadline: string | null; aiEnabled: boolean; status: TermStatus;
  teamCount: number; roundCount: number; createdAt: string;
}

export interface OgaComponent { id: number; reportNo: number; name: string; weightPercent: number; minPartScore: number; }
export interface OgaComponentSet {
  termId: number; components: OgaComponent[]; totalWeightPercent: number; isLocked: boolean; ogaScoreCount: number;
}

export interface ImportRowError { rowNumber: number; code: string; message: string; }
export interface ImportBatch {
  id: number; importType: ImportType; termId: number | null; fileName: string; status: ImportStatus;
  totalRows: number; succeededRows: number; failedRows: number; errors: ImportRowError[];
  createdAt: string; completedAt: string | null;
}

export interface TeamListItem {
  id: number; termId: number; projectCode: string; nameEn: string; nameVi: string | null; status: TeamStatus;
  memberCount: number; supervisorCount: number; leaderStudentCode: string | null;
}

// studentCode / lecturerCode / email = null khi người gọi không có quan hệ với nhóm
// (chỉ xảy ra ở GET /teams/{id}).
export interface TeamMember {
  studentId: number; studentCode: string | null; fullName: string; email: string | null;
  major: string | null; cohort: string | null; isLeader: boolean;
}
export interface TeamSupervisor {
  lecturerId: number; lecturerCode: string | null; fullName: string; email: string | null;
  department: string | null; isPrimary: boolean;
}
export interface TeamDetail {
  id: number; termId: number; projectCode: string; nameEn: string; nameVi: string | null;
  description: string | null; status: TeamStatus; importBatchId: number | null;
  members: TeamMember[]; supervisors: TeamSupervisor[]; createdAt: string;
}

export interface Round {
  id: number; termId: number; milestoneType: MilestoneType; outcomeMode: OutcomeMode; name: string; sequence: number;
  framework: { id: number; code: string; version: number; name: string; status: FrameworkStatus } | null;
  sourceRoundId: number | null; slotRegistrationDeadline: string | null;
  finalizeCutoffHours: number; requiredTeamSlots: number; teamsPerCouncilSlot: number;
  maxSessionsPerLecturer: number | null; reviewerPolicy: ReviewerPolicy; decisionPublishHours: number;
  status: RoundStatus; councilRoles: Array<{ councilRole: CouncilRole; memberCount: number }>;
  requiredArtifactTypes: string[]; isConfigurable: boolean; createdAt: string;
}

export interface ArtifactTypeOption { code: string; name: string; sortOrder: number; isActive: boolean; }
export interface RoundRequiredArtifactTypes {
  roundId: number; required: ArtifactTypeOption[]; available: ArtifactTypeOption[]; isConfigurable: boolean;
}

export interface TransitionCheck {
  key: string; description: string; status: CheckStatus; detail: string | null; pendingFunction: string | null;
}
export interface TransitionPreflight {
  roundId: number; currentStatus: RoundStatus; isReadOnly: boolean;
  targets: Array<{ to: RoundStatus; isRollback: boolean; canTransition: boolean; checks: TransitionCheck[] }>;
}
export interface TransitionResult {
  roundId: number; from: RoundStatus; to: RoundStatus; transitionedAt: string;
  deferredChecks: TransitionCheck[]; warningChecks: TransitionCheck[]; round: Round;
}

export interface ClonePreview {
  sourceTermId: number; targetTermId: number; frameworkStrategy: FrameworkStrategy;
  canClone: boolean; blockers: string[]; notCloned: string[];
  rounds: Array<{
    sourceRoundId: number; sequence: number; milestoneType: MilestoneType; outcomeMode: OutcomeMode; name: string;
    councilRoleCount: number; requiredArtifactTypes: string[];
    framework: { id: number; code: string; version: number; changedFromSource: boolean } | null;
    mappedSourceRoundSequence: number | null;
  }>;
}
export interface CloneResult {
  id: number; sourceTermId: number; targetTermId: number; frameworkStrategy: FrameworkStrategy;
  clonedAt: string; createdRounds: Round[];
}

export type AcdErrorCode =
  | 'TERM_CODE_TAKEN' | 'TERM_HAS_TEAMS' | 'BASELINE_DEADLINE_OUTSIDE_TERM'
  | 'OGA_WEIGHT_SUM_INVALID' | 'OGA_COMPONENTS_LOCKED' | 'IMPORT_FILE_REQUIRED'
  | 'TEAM_PROJECT_CODE_TAKEN' | 'TEAM_LEADER_REQUIRED' | 'TEAM_TOO_MANY_SUPERVISORS'
  | 'TEAM_PRIMARY_SUPERVISOR_REQUIRED' | 'STUDENT_ALREADY_IN_TEAM' | 'TEAM_COMPOSITION_LOCKED'
  | 'ROUND_SEQUENCE_TAKEN' | 'FRAMEWORK_NOT_PUBLISHED' | 'FRAMEWORK_MILESTONE_TYPE_MISMATCH'
  | 'FRAMEWORK_NOT_ALLOWED_FOR_SECOND_DEFENSE' | 'SOURCE_ROUND_REQUIRED' | 'SOURCE_ROUND_NOT_ALLOWED'
  | 'SOURCE_ROUND_NOT_IN_SAME_TERM' | 'SOURCE_ROUND_NOT_BINDING' | 'ROUND_NOT_CONFIGURABLE' | 'ROUND_CLOSED'
  | 'ARTIFACT_TYPE_INACTIVE' | 'TRANSITION_NOT_ALLOWED' | 'TRANSITION_PRECONDITIONS_NOT_MET'
  | 'TARGET_TERM_HAS_ROUNDS' | 'SOURCE_TERM_HAS_NO_ROUNDS' | 'FRAMEWORK_NO_PUBLISHED_VERSION';
```

---

## Lịch sử phiên bản

| Phiên bản | Ngày | Thay đổi | Frontend cần làm |
| --- | --- | --- | --- |
| 3.0.0 | 2026-12-26 | **⚠ Phá vỡ tương thích** — `startDate` và `endDate` của `Term` đổi kiểu thành **nullable**, và là tuỳ chọn ở `POST /terms`: kỳ đồ án kéo tới Hội đồng 2 (khoảng tuần 19) nên không khớp ngày của một học kỳ. Hai phép kiểm theo ngày chỉ chạy khi kỳ có khai ngày. `GET /terms` mặc định xếp kỳ mới tạo trước | Đổi kiểu hai field sang `string \| null`; bỏ ô nhập và chỗ hiện ngày kỳ |
| 2.1.0 | 2026-12-24 | **Thành phần hội đồng mặc định của mốc mới theo `BR-09`**: `EligibilityCommittee` có 3 `Reviewer` (không còn `Chair`, `Secretary`); `DefenseCommittee` và `SecondDefense` có 1 `Chair`, 1 `Secretary`, 3 `Reviewer`. Hình dạng request và response không đổi; mốc đã tạo giữ nguyên thành phần đang lưu | Không phải sửa kiểu dữ liệu. Đừng giả định Hội đồng 1.1 có Chủ tịch hay Thư ký: đọc `councilRoles` của mốc |
| 2.0.0 | 2026-12-11 | **⚠ Phá vỡ tương thích** — `members[].studentCode`, `members[].email`, `supervisors[].lecturerCode` và `supervisors[].email` của `TeamDetail` đổi kiểu thành **nullable**. Ở `GET /teams/{id}` chúng là `null` với người không có quan hệ với nhóm (không phải PM/Admin, không phải thành viên, không phải GVHD của nhóm, không ngồi hội đồng của một lượt còn hiệu lực của nhóm) — trước đây endpoint trả email và mã của mọi sinh viên cho **bất kỳ** tài khoản đã đăng nhập, mà `id` nhóm là số tuần tự (`NFR-05` lớp 2). Quyền vẫn là `any`, không thêm mã lỗi, không thêm `403`; `fullName` **không** bị che. `PATCH /teams/{id}` và `PATCH /teams/{id}/description` không đổi hành vi | Khai lại bốn field là `string \| null` ở `TeamMember` / `TeamSupervisor`. Màn `SCR-21` phải chịu được `null`: ẩn ô mã và email, hoặc hiện `—`. Chỗ nào dùng `email` để dựng link `mailto:` phải kiểm `null` trước |
| 1.2.0 | 2026-11-24 | Thêm `GET /people-lookup` — tra cứu người để phân công, chỉ `ProgramManager` *(endpoint này vào `develop` ở PR #33 mà **không** tăng phiên bản; dòng này ghi lại nó khi merge)* | Dùng được cho picker chọn thành viên, GVHD và người thay thế trong hội đồng |
| 1.1.0 | 2026-11-23 | **Bảy điều kiện của `FR-ACD-08` nay đọc dữ liệu thật** thay vì trả `Deferred` (module SCH và TRI đã hiện thực): năm mục CHẶN (`timeSlots.generated`, `availabilities.none`, `schedule.published`, `reviewSessions.allCompletedOrCancelled`, `milestoneDecisions.allPublished`), hai mục chỉ cảnh báo. Thêm giá trị `CheckStatus = 'Warning'` (chưa đạt nhưng **không** chặn) và field `warningChecks[]` ở `TransitionResult`. `deferredChecks[]` giữ nguyên nhưng **nay luôn rỗng**; `pendingFunction` nay luôn `null`. **`key` của mọi điều kiện KHÔNG đổi** | Thêm nhánh hiển thị cho `status = 'Warning'`: nhãn cảnh báo kèm `detail`, **không** khoá nút chuyển. Đọc `warningChecks[]` thay cho `deferredChecks[]` ở màn kết quả chuyển trạng thái. Mốc chưa sinh slot nay **không** chuyển được sang `SlotRegistration` — màn hình phải dẫn PM sang `POST /rounds/{id}/time-slots` trước |
| 1.0.0 | 2026-10-25 | Tách từ `triassess-api-v1.0.md` bản 1.5 (§4.2). **Lần đầu có đủ input/output** cho 27 endpoint (bản 1.5 chỉ ở mức signature), viết theo code hiện thực. **Sửa cho khớp code:** `IMPORT_FILE_EMPTY` và `IMPORT_FILE_MISSING_COLUMNS` **không** phải lỗi HTTP mà là `errors[0]` (`rowNumber = 0`) của một `ImportBatch` có `status = Failed`; `TEAM_COMPOSITION_LOCKED` khoá **cả** `PATCH /teams/{id}` khi một mốc bất kỳ của kỳ rời `Draft`; path clone ghi thống nhất là `/terms/{id}/rounds/clone` (`{id}` = kỳ đích) | Không — bắt đầu tích hợp theo bản này |
