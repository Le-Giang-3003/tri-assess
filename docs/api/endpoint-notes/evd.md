# Ghi chú endpoint — EVD · Minh chứng và bài nộp

> **File này được SINH RA — đừng sửa tay.** Nguồn là XML doc comment của từng action trong
> `backend/src/TriAssess.Api/Controllers/`. Sửa comment trong code rồi sinh lại:
>
> ```powershell
> node docs/api/build-endpoint-notes.mjs
> ```

**3 controller class · 11 action.** Mục lục cả 225 action: [`endpoint-notes.md`](../endpoint-notes.md). Hợp đồng HTTP đầy đủ của module này — request body, response body, mã lỗi, TypeScript interface — ở [`docs/api/evd.md`](../evd.md), và **nó đúng khi hai bên lệch**.

| Controller | Route gốc | Action |
| --- | --- | ---: |
| [`SubmissionsController`](#submissionscontroller) | `/api/v1` | 6 |
| [`ArtifactTypesController`](#artifacttypescontroller) | `/api/v1/artifact-types` | 3 |
| [`TeamRepositoryController`](#teamrepositorycontroller) | `/api/v1/teams/{teamId:int}/repository` | 2 |

---

## SubmissionsController

`/api/v1` · `SubmissionsController.cs` · 6 action · lớp 1: `đã đăng nhập`

EVD · Bộ minh chứng của một nhóm ở một mốc — `docs/api/evd.md` (FR-EVD-01…04, FR-EVD-08).

**Phân quyền hai lớp** (NFR-05): mọi đường GHI là `Student` ở lớp 1 và `+leader(team)` ở lớp 2 (BR-05). Đường ĐỌC mở hơn — thành viên nhóm, GVHD, thành viên hội đồng và Admin, KHÔNG có PM (SCR-53) — nhưng thành viên hội đồng **chỉ thấy bộ đã niêm phong** (BR-24), và đó là một mã lỗi riêng chứ không phải `404`.

`FR-EVD-05` (niêm phong) **không có endpoint nào ở đây**: nó là job nền chạy mỗi 5 phút.

### `GET /api/v1/rounds/{roundId:int}/teams/{teamId:int}/submission`

*Action* `GetSubmission` · *Quyền* `Student, Lecturer, Admin`

FR-EVD-02 · Bộ minh chứng của một nhóm ở một mốc, kèm mọi phiên bản tài liệu.

Trả kèm `missingRequiredTags` và, khi đã niêm phong, `isIncomplete`. Lỗi: NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT.

### `POST /api/v1/rounds/{roundId:int}/teams/{teamId:int}/submission/artifacts`

*Action* `UploadArtifact` · *Quyền* `Student`

FR-EVD-01 · Leader tải một tài liệu lên với MỘT tag. `multipart/form-data`.

Hệ thống tự gán số phiên bản (BR-17). Gửi `file`, hoặc `externalUrl` cho tài liệu là liên kết (ví dụ video demo). Lỗi: VALIDATION_FAILED · ARTIFACT_CONTENT_REQUIRED · ARTIFACT_TYPE_INACTIVE_FOR_UPLOAD · ARTIFACT_SIGNATURE_MISMATCH · UNSUPPORTED_MEDIA_TYPE · PAYLOAD_TOO_LARGE · SUBMISSION_NOT_DRAFT · SUBMISSION_SEALED · SUBMISSION_LOCK_PASSED · SUBMISSION_WINDOW_NOT_OPEN · NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT.

### `GET /api/v1/submissions/{id:int}/artifacts`

*Action* `ListArtifacts` · *Quyền* `Student, Lecturer, Admin`

FR-EVD-02 · Các phiên bản tài liệu của một bộ, lọc được theo tag.

Thứ tự ĐỔI theo `artifactTypeCode`: bỏ trống thì mới nhất trước, có tag thì phiên bản cao nhất trước. Lỗi: NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT.

### `GET /api/v1/artifacts/{id:int}/file`

*Action* `DownloadArtifact` · *Quyền* `Student, Lecturer, Admin`

FR-EVD-03 · Tải một file minh chứng, với tên do hệ thống sinh và SHA-256 đã KIỂM LẠI.

Tên file là `{ProjectCode}_{Milestone}_{Tag}_v{N}.{ext}`. File **không** được phục vụ từ web root (NFR-07); nó đi qua đây sau khi phân quyền đã kiểm. Lỗi: ARTIFACT_HAS_NO_FILE · ARTIFACT_CHECKSUM_MISMATCH · NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT.

### `POST /api/v1/submissions/{id:int}/finalize`

*Action* `Finalize` · *Quyền* `Student`

FR-EVD-04 · Leader chốt danh sách tài liệu. CHỈ khoá tài liệu — commit lấy lúc niêm phong.

Thiếu tag bắt buộc **không chặn**: response trả `missingRequiredTags` để frontend cảnh báo (FR-EVD-04 [v1.1]). Lỗi: SUBMISSION_STATE_CONFLICT · SUBMISSION_SEALED · SUBMISSION_LOCK_PASSED · SUBMISSION_EMPTY · NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT.

### `POST /api/v1/submissions/{id:int}/unfinalize`

*Action* `Unfinalize` · *Quyền* `Student`

FR-EVD-08 · Leader huỷ finalize để tiếp tục tải tài liệu.

Chỉ được khi đang `Finalized` và TRƯỚC `LockAt` — sau hạn thì bộ đang chờ niêm phong và mở lại nó là cho nhóm đổi tài liệu sau hạn (BR-18). Lỗi: SUBMISSION_STATE_CONFLICT · SUBMISSION_SEALED · SUBMISSION_LOCK_PASSED · NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT.

---

## ArtifactTypesController

`/api/v1/artifact-types` · `ArtifactTypesController.cs` · 3 action · lớp 1: `đã đăng nhập`

EVD · Danh mục tag tài liệu — `docs/api/evd.md` (FR-EVD-06, BR-17).

Ghi là của **Admin**: danh mục tag là cấu hình vận hành dùng chung cho mọi kỳ. Việc *mốc nào BẮT BUỘC tag nào* là cấu hình nghiệp vụ và thuộc Program Manager (`PUT /rounds/{id}/required-artifact-types`, FR-ACD-04) — đừng lẫn hai thứ.

Đọc mở cho mọi người đăng nhập: nhóm cần danh mục để chọn tag khi tải lên, hội đồng cần tên tag để đọc hồ sơ minh chứng.

**Không có `DELETE`** — FR-EVD-06 là *"chỉ vô hiệu hoá"*.

### `GET /api/v1/artifact-types`

*Action* `List` · *Quyền* kế thừa lớp controller

FR-EVD-06 · Danh mục tag tài liệu.

`400` ở đây chỉ đến từ model binding — `includeInactive` không phải boolean. Không có validator nào khác, vì endpoint không nhận gì ngoài một cờ.

Không có `FORBIDDEN_ROLE` và cũng không có `FORBIDDEN_ASSIGNMENT`: endpoint mở cho mọi người đã đăng nhập nên lớp 1 không chặn ai, và không có phân công nào để kiểm. Ma trận allow/deny của NFR-05 cho endpoint này vì vậy chỉ có hai ô, không phải bốn. Lỗi: VALIDATION_FAILED · ACCOUNT_INACTIVE · PRIVACY_NOTICE_REQUIRED.

### `POST /api/v1/artifact-types`

*Action* `Create` · *Quyền* `Admin`

FR-EVD-06 · Thêm một tag tài liệu.

Lỗi: VALIDATION_FAILED · ARTIFACT_TYPE_CODE_TAKEN · FORBIDDEN_ROLE.

### `PATCH /api/v1/artifact-types/{code}`

*Action* `Update` · *Quyền* `Admin`

FR-EVD-06 · Sửa hoặc VÔ HIỆU HOÁ một tag.

Lỗi: VALIDATION_FAILED · NOT_FOUND · FORBIDDEN_ROLE.

---

## TeamRepositoryController

`/api/v1/teams/{teamId:int}/repository` · `TeamRepositoryController.cs` · 2 action · lớp 1: `đã đăng nhập`

EVD · Repository mã nguồn của một nhóm — `docs/api/evd.md` (FR-EVD-07).

### `GET /api/v1/teams/{teamId:int}/repository`

*Action* `Get` · *Quyền* kế thừa lớp controller

FR-EVD-07 · Repository đang hoạt động của nhóm.

Trả `data: null` khi nhóm chưa khai — **không** phải `404`: "chưa khai" là trạng thái bình thường mà frontend phải vẽ được. Lỗi: NOT_FOUND · FORBIDDEN_ROLE.

### `POST /api/v1/teams/{teamId:int}/repository`

*Action* `Register` · *Quyền* `Student`

FR-EVD-07 · Leader đăng ký repository GitHub của nhóm. Hệ thống kiểm quyền truy cập trước khi lưu.

Mỗi nhóm MỘT repository đang hoạt động; đăng ký lần nữa thì bản cũ bị vô hiệu hoá, không bị xoá. Lỗi: VALIDATION_FAILED · REPOSITORY_URL_INVALID · REPOSITORY_NOT_ACCESSIBLE · REPOSITORY_TAKEN_BY_ANOTHER_TEAM · DEPENDENCY_UNAVAILABLE · NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT.
