# EVD — Minh chứng

| | |
| --- | --- |
| Phiên bản | **2.0.1** · 2026-12-26 |
| Trạng thái | ✅ Đã hiện thực — 11 endpoint, `FR-EVD-01`…`FR-EVD-04`, `FR-EVD-06`…`FR-EVD-08` |
| Quy ước chung | [README.md](README.md) — envelope, lỗi dùng chung, phân trang |

Module này giữ **một bộ tài liệu cố định và một commit cố định** cho mỗi nhóm ở mỗi mốc. Nếu nhóm còn sửa
được sau hạn thì AI, Analytics và hội đồng có thể đang nhìn ba thứ khác nhau — và toàn bộ giá trị của hệ
thống nằm ở chỗ họ nhìn cùng một thứ.

**Vòng đời một bộ minh chứng:**

```
lịch được công bố          nhóm tải tài liệu            tại LockAt (job nền)
──────────────────         ──────────────────           ────────────────────
bộ minh chứng được tạo  →  Draft ⇄ Finalized         →  Sealed
LockAt được tính            (tải lên / finalize /        (+ CommitSha, IsIncomplete)
(BR-18)                      huỷ finalize)               KHÔNG BAO GIỜ đổi nữa (BR-19)
```

**Ba khoá, đừng lẫn:**

| Khoá | Thời điểm | Chặn cái gì |
| --- | --- | --- |
| `LockAt` (BR-18) | 00:00 giờ cơ sở ngày review − `finalizeCutoffHours` | Mọi đường ghi của nhóm |
| Niêm phong (BR-19) | Job nền chạy tại `LockAt` | Mọi đường ghi, **vĩnh viễn** |
| BR-24 | Niêm phong | Thành viên **hội đồng** đọc bộ minh chứng |

**`FR-EVD-05` (niêm phong) không có endpoint nào.** Nó là job nền chạy **mỗi 5 phút**, idempotent, tự bù sau
khi hệ thống khởi động lại. Frontend biết nó đã chạy qua `status = "Sealed"` của bộ minh chứng.

**Hai chủ sở hữu:**

| Phần | Ai ghi |
| --- | --- |
| Danh mục tag tài liệu | `Admin` — cấu hình vận hành dùng chung cho mọi kỳ |
| Bộ minh chứng và repository | `Student +leader(team)` (BR-05) |

Việc *mốc nào **bắt buộc** tag nào* là cấu hình nghiệp vụ và thuộc Program Manager —
`PUT /rounds/{id}/required-artifact-types` ở [acd.md](acd.md). Đừng lẫn hai thứ.

## Tóm tắt

| Method | Path | Quyền | Việc | Response | Màn hình |
| --- | --- | --- | --- | --- | --- |
| `GET` | `/artifact-types` | `any` | Danh mục tag tài liệu | `200` `ArtifactType[]` | `SCR-16` |
| `POST` | `/artifact-types` | `Admin` | Thêm tag | `201` `ArtifactType` | `SCR-16` |
| `PATCH` | `/artifact-types/{code}` | `Admin` | Sửa hoặc vô hiệu hoá tag | `200` `ArtifactType` | `SCR-16` |
| `GET` | `/rounds/{roundId}/teams/{teamId}/submission` | `+member(team)` \| `+supervisor(team)` \| `+council(session)` \| `Admin` | Bộ minh chứng kèm mọi phiên bản | `200` `Submission` | `SCR-53`, `SCR-41` |
| `POST` | `/rounds/{roundId}/teams/{teamId}/submission/artifacts` | `Student +leader(team)` | Tải một tài liệu lên với một tag | `201` `SubmissionArtifact` | `SCR-53` |
| `GET` | `/submissions/{id}/artifacts` | như `GET submission` | Các phiên bản, lọc được theo tag | `200` `SubmissionArtifact[]` | `SCR-53`, `SCR-41` |
| `GET` | `/artifacts/{id}/file` | như trên | Tải file, tên do hệ thống sinh | `200` *(file)* | `SCR-53`, `SCR-41` |
| `POST` | `/submissions/{id}/finalize` | `Student +leader(team)` | Chốt danh sách tài liệu | `200` `Submission` | `SCR-53` |
| `POST` | `/submissions/{id}/unfinalize` | `Student +leader(team)` | Huỷ finalize | `200` `Submission` | `SCR-53` |
| `GET` | `/teams/{teamId}/repository` | `+member(team)` \| `+supervisor(team)` \| `ProgramManager` \| `Admin` | Repository đang hoạt động | `200` `TeamRepository` *(có thể `null`)* | `SCR-54` |
| `POST` | `/teams/{teamId}/repository` | `Student +leader(team)` | Đăng ký repository GitHub | `200` `TeamRepository` | `SCR-54` |

**Mọi danh sách ở module này KHÔNG phân trang** (`meta.pagination = null`): danh mục tag có trần tự nhiên
(13 tag seed), và số phiên bản tài liệu của một nhóm ở một mốc cũng vậy.

**Không có `DELETE` nào trong cả module.** Tag chỉ vô hiệu hoá (FR-EVD-06); tài liệu đã tải lên là bảng
**chỉ thêm** — tải lên lần nữa cùng một tag sinh ra phiên bản mới, không sửa dòng cũ; repository cũ bị
`isActive = false`, không bị xoá.

## Giá trị enum

| Enum | Giá trị |
| --- | --- |
| Trạng thái bộ minh chứng | `Draft` · `Finalized` · `Sealed` |
| `provider` của repository | `GitHub` — repository ngoài GitHub là **out of scope** |
| Loại file được nhận (NFR-07) | `.pdf` · `.docx` · `.pptx` · `.xlsx` · `.md` · `.zip`; ≤ **50 MB** |

**Loại file được xác định bằng CHỮ KÝ FILE, không bằng phần mở rộng** (NFR-07). Phần mở rộng do client đặt,
nên `virus.exe` đổi tên thành `report.pdf` vẫn lọt nếu chỉ kiểm đuôi. Hệ quả cho frontend: hai mã lỗi 415
khác nhau — `UNSUPPORTED_MEDIA_TYPE` (loại không nằm trong danh sách) và `ARTIFACT_SIGNATURE_MISMATCH` (loại
hợp lệ nhưng nội dung không phải thứ nó khai).

## Object

### `ArtifactType`

| Field | Kiểu | Null | Ý nghĩa |
| --- | --- | --- | --- |
| `code` | `string` | — | Khoá tự nhiên, ví dụ `Report3`. Chỉ chữ, số và `. _ -` — mã này đi vào **tên file tải xuống** |
| `name` | `string` | — | |
| `sortOrder` | `int` | — | Thứ tự hiển thị |
| `isActive` | `bool` | — | Tag tắt **không chọn được khi tải lên**, nhưng tài liệu cũ vẫn giữ nhãn |

```json
{ "code": "Report3", "name": "Report 3 — Software Requirement Specification", "sortOrder": 4, "isActive": true }
```

### `SubmissionArtifact`

| Field | Kiểu | Null | Ý nghĩa |
| --- | --- | --- | --- |
| `id` | `int` | — | |
| `artifactTypeCode` | `string` | — | Tag |
| `artifactTypeName` | `string` | — | |
| `version` | `int` | — | **Hệ thống gán**, từ 1 (BR-17). Client không gửi field này |
| `fileName` | `string` | ✔ | Tên gốc nhóm gửi lên; `null` với tài liệu là liên kết |
| `downloadFileName` | `string` | — | Tên **hệ thống sinh** — `{ProjectCode}_{Milestone}_{Tag}_v{N}.{ext}` |
| `externalUrl` | `string` | ✔ | Liên kết ngoài, ví dụ video demo |
| `contentType` | `string` | ✔ | Loại MIME, xác định bằng chữ ký file |
| `sizeBytes` | `int` | ✔ | |
| `sha256` | `string` | ✔ | 64 ký tự hex. Hiện cho hội đồng để họ đối chiếu bản đang xem (NFR-12) |
| `changeNote` | `string` | ✔ | Nhóm giải thích bản này khác bản trước ở đâu |
| `uploadedByStudentId` | `int` | — | |
| `uploadedByFullName` | `string` | — | |
| `createdAt` | `datetime` | — | |
| `isLatestOfTag` | `bool` | — | Bản mới nhất của tag này **ngay lúc này** |
| `isFinal` | `bool` | — | Bản **sẽ được chấm** — mới nhất tại thời điểm niêm phong |
| `hasFile` | `bool` | — | `false` = tài liệu là liên kết, không tải xuống được |

**`isLatestOfTag` và `isFinal` là hai nhãn khác nhau.** Trước khi niêm phong chúng trùng nhau. Sau khi niêm
phong, `isFinal` **đóng băng** ở bản mới nhất tại `sealedAt` (BR-19), còn `isLatestOfTag` vẫn là bản mới
nhất — và chỗ chúng khác nhau chính là thông tin hội đồng cần.

```json
{
  "id": 88, "artifactTypeCode": "Report3", "artifactTypeName": "Report 3 — Software Requirement Specification",
  "version": 2, "fileName": "SRS_v2.docx",
  "downloadFileName": "FA26SE121_EligibilityCommittee_Report3_v2.docx",
  "externalUrl": null,
  "contentType": "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
  "sizeBytes": 1843200, "sha256": "9f2c…", "changeNote": "Bổ sung mục 3.2 theo Review 1",
  "uploadedByStudentId": 41, "uploadedByFullName": "Lê Giang",
  "createdAt": "2026-11-02T08:15:00Z",
  "isLatestOfTag": true, "isFinal": true, "hasFile": true
}
```

### `Submission`

| Field | Kiểu | Null | Ý nghĩa |
| --- | --- | --- | --- |
| `id` | `int` | — | |
| `teamId` | `int` | — | |
| `projectCode` | `string` | — | |
| `roundId` | `int` | — | |
| `roundName` | `string` | — | |
| `milestoneType` | `enum` | — | |
| `status` | `enum` | — | `Draft` · `Finalized` · `Sealed` |
| `lockAt` | `datetime` | ✔ | Hạn nộp (BR-18). `null` = lịch chưa áp dụng nên chưa có hạn |
| `canUpload` | `bool` | — | **Dùng field này để khoá nút Tải lên** — đừng tự suy ra từ `status` và `lockAt` |
| `finalizedAt` | `datetime` | ✔ | Lần finalize **còn hiệu lực**; huỷ finalize thì về `null` |
| `finalizedByStudentId` | `int` | ✔ | |
| `sealedAt` | `datetime` | ✔ | |
| `isAutoFinalized` | `bool` | — | Job niêm phong tự chốt vì leader chưa finalize |
| `isIncomplete` | `bool` | — | Niêm phong khi thiếu tag bắt buộc hoặc chưa nộp gì. **Không phải một trạng thái** — nhóm **vẫn giữ lượt review** |
| `commitSha` | `string` | ✔ | HEAD nhánh mặc định, chụp **tại lúc niêm phong** (BR-18). `null` nếu GitHub lỗi — không phải lỗi của nhóm |
| `note` | `string` | ✔ | |
| `rowVersion` | `int` | — | Concurrency token |
| `requiredTags` | `string[]` | — | Tag **bắt buộc** của mốc — vẽ checklist từ đây |
| `missingRequiredTags` | `string[]` | — | Tag bắt buộc nhóm **còn thiếu**. Cảnh báo, **không chặn** finalize |
| `artifacts` | `SubmissionArtifact[]` | — | Mọi phiên bản, mới nhất trước |

```json
{
  "id": 17, "teamId": 14, "projectCode": "FA26SE121",
  "roundId": 7, "roundName": "EligibilityCommittee #3", "milestoneType": "EligibilityCommittee",
  "status": "Draft", "lockAt": "2026-11-08T17:00:00Z", "canUpload": true,
  "finalizedAt": null, "finalizedByStudentId": null, "sealedAt": null,
  "isAutoFinalized": false, "isIncomplete": false, "commitSha": null, "note": null,
  "rowVersion": 3,
  "requiredTags": ["Report3", "Slide"], "missingRequiredTags": ["Slide"],
  "artifacts": []
}
```

### `TeamRepository`

| Field | Kiểu | Null | Ý nghĩa |
| --- | --- | --- | --- |
| `id` | `int` | — | |
| `teamId` | `int` | — | |
| `provider` | `enum` | — | `GitHub` |
| `owner` | `string` | — | Chủ repository: người dùng hoặc tổ chức |
| `name` | `string` | — | |
| `fullName` | `string` | — | `owner/name` — dùng để hiển thị và dựng URL |
| `defaultBranch` | `string` | — | Nhánh mà niêm phong lấy HEAD từ đó (BR-18) |
| `isActive` | `bool` | — | Mỗi nhóm **một** repository đang hoạt động |
| `lastSyncedAt` | `datetime` | ✔ | Mốc đồng bộ của `FR-ANL-01`; `null` = chưa đồng bộ lần nào, hoặc nhóm vừa đổi nhánh |
| `registeredByStudentId` | `int` | — | |
| `createdAt` | `datetime` | — | |

---

## `GET /artifact-types`

**Quyền** `any` · `FR-EVD-06` · *không phân trang*

**Query**

| Field | Kiểu | Bắt buộc | Ràng buộc |
| --- | --- | --- | --- |
| `includeInactive` | `bool` | — | Mặc định `false`. Màn hình **tải lên** để mặc định; màn hình **quản lý tag** gửi `true` |

**Response `200`** — `ArtifactType[]` *(theo `sortOrder`)*

## `POST /artifact-types`

**Quyền** `Admin` · `FR-EVD-06`

**Body**

| Field | Kiểu | Bắt buộc | Ràng buộc |
| --- | --- | --- | --- |
| `code` | `string` | ✔ | ≤ 20 ký tự; **chỉ** chữ, số và `. _ -` |
| `name` | `string` | ✔ | ≤ 100 ký tự |
| `sortOrder` | `int` | — | ≥ 0; bỏ trống = xếp cuối danh mục |

**Response `201`** — `ArtifactType` · header `Location: /api/v1/artifact-types/{code}`

**Lỗi riêng**

| HTTP | `code` | Khi nào | Frontend nên làm gì |
| --- | --- | --- | --- |
| 409 | `ARTIFACT_TYPE_CODE_TAKEN` | Mã đã có; kèm `artifactTypeCode` | Gợi ý bật lại tag cũ nếu nó đang bị tắt |

**Vì sao mã tag bị giới hạn ký tự:** nó đi vào **tên file tải xuống** (FR-EVD-03). Một mã chứa dấu gạch chéo
hay dấu nháy sẽ làm header `Content-Disposition` sai.

## `PATCH /artifact-types/{code}`

**Quyền** `Admin` · `FR-EVD-06`

**Không có `DELETE`** — FR-EVD-06 là *"chỉ vô hiệu hoá"*: một tag đã dùng trong một mốc đã đóng vẫn phải đọc
được tên, nếu không thì hồ sơ minh chứng của kỳ cũ mất nhãn và hội đồng không biết file nào là báo cáo nào.

**Body** — field `null` = **không đổi**.

| Field | Kiểu | Bắt buộc | Ràng buộc |
| --- | --- | --- | --- |
| `name` | `string` | — | ≤ 100 ký tự, không rỗng |
| `sortOrder` | `int` | — | ≥ 0 |
| `isActive` | `bool` | — | `false` = **vô hiệu hoá**; `true` = bật lại |

**Response `200`** — `ArtifactType`

## `GET /rounds/{roundId}/teams/{teamId}/submission`

**Quyền** `+member(team)` \| `+supervisor(team)` \| `+council(session)` \| `Admin` · `FR-EVD-02`

**PM nhận `403 FORBIDDEN_ROLE`** (`SCR-53`) ở cả ba đường đọc tài liệu, trừ khi họ là GVHD hoặc ở hội đồng của
nhóm; mang thêm role `Lecturer` mà không có phân công thì nhận `404`.

**BR-24 — nhánh dễ làm sai nhất của module này.** GVHD thấy **bản nháp** (họ phải thấy để hướng dẫn); thành
viên hội đồng **chỉ thấy bộ đã niêm phong**. Hội đồng gọi trước khi niêm phong nhận
`403 FORBIDDEN_ASSIGNMENT`, **không** phải `404` — họ được phép biết nhóm có bộ minh chứng, chỉ chưa được
xem nội dung.

**Response `200`** — `Submission`

**Lỗi riêng**

| HTTP | `code` | Khi nào | Frontend nên làm gì |
| --- | --- | --- | --- |
| 403 | `FORBIDDEN_ASSIGNMENT` | Thành viên hội đồng gọi khi bộ **chưa niêm phong** (BR-24) | Hiện *"Bộ minh chứng chưa được niêm phong"* kèm `lockAt` nếu có |
| 404 | `NOT_FOUND` | Nhóm chưa có bộ minh chứng (lịch chưa công bố), hoặc người gọi không liên quan | Hiện *"Nhóm chưa có bộ minh chứng cho mốc này"* |

## `POST /rounds/{roundId}/teams/{teamId}/submission/artifacts`

**Quyền** `Student +leader(team)` · `FR-EVD-01` · `multipart/form-data`

**Một tag mỗi lần** (BR-17) — endpoint không nhận nhiều file. Số phiên bản được gán theo **từng tag**, nên
gửi năm file một lượt sẽ cần năm lần khoá dòng trong một request, và một lỗi ở file thứ ba để lại hai file
đã lưu mà nhóm không biết.

**Form**

| Field | Kiểu | Bắt buộc | Ràng buộc |
| --- | --- | --- | --- |
| `artifactTypeCode` | `string` | ✔ | Tag; phải đang `isActive` |
| `file` | file | — | ≤ 50 MB, loại trong danh sách, **chữ ký khớp phần mở rộng** (NFR-07) |
| `externalUrl` | `string` | — | URL `http`/`https`, ≤ 500 ký tự. Dùng cho tài liệu là liên kết (video demo) |
| `changeNote` | `string` | — | ≤ 500 ký tự |

Phải có **`file` hoặc `externalUrl`**; không có cả hai thì `400`.

**Response `201`** — `SubmissionArtifact` · header `Location: /api/v1/artifacts/{id}`

**Lỗi riêng**

| HTTP | `code` | Khi nào | Frontend nên làm gì |
| --- | --- | --- | --- |
| 400 | `ARTIFACT_CONTENT_REQUIRED` | Không có `file` cũng không có `externalUrl` | Nhắc chọn file hoặc dán liên kết |
| 400 | `ARTIFACT_TYPE_INACTIVE_FOR_UPLOAD` | Tag đang bị tắt; kèm `artifactTypeCode` | Lọc danh sách chọn theo `isActive` |
| 409 | `SUBMISSION_NOT_DRAFT` | Bộ đã `Finalized`; kèm `submissionStatus` | Gợi ý **Huỷ finalize** để tải thêm |
| 409 | `SUBMISSION_WINDOW_NOT_OPEN` | Nhóm chưa có bộ minh chứng; kèm `roundStatus` | Hiện *"Chờ Program Manager công bố lịch review"* |
| 413 | `PAYLOAD_TOO_LARGE` | File > 50 MB | Báo trần dung lượng |
| 415 | `UNSUPPORTED_MEDIA_TYPE` | Loại file ngoài danh sách | Liệt kê sáu loại được nhận |
| 415 | `ARTIFACT_SIGNATURE_MISMATCH` | Nội dung **không khớp** phần mở rộng | Hiện *"File có vẻ không phải định dạng như tên gọi"* — đây là dấu hiệu file bị đổi tên |
| 423 | `SUBMISSION_LOCK_PASSED` | Đã quá `lockAt`; kèm `lockAt` | Khoá nút, hiện hạn đã qua |
| 423 | `SUBMISSION_SEALED` | Bộ đã niêm phong; kèm `sealedAt` | Khoá nút, hiện *"Bộ minh chứng đã niêm phong"* |

**Thứ tự hai mã 423 có nghĩa:** một bộ đã niêm phong trả `SUBMISSION_SEALED` kể cả khi cũng đã quá hạn —
người dùng cần biết dữ liệu đã **chốt**, không chỉ biết mình nộp muộn.

## `GET /submissions/{id}/artifacts`

**Quyền** như `GET submission` · `FR-EVD-02` · *không phân trang*

**Query**

| Field | Kiểu | Bắt buộc | Ràng buộc |
| --- | --- | --- | --- |
| `artifactTypeCode` | `string` | — | Lọc theo tag |

**Thứ tự ĐỔI theo tham số này** (tiêu chí chấp nhận của FR-EVD-02): bỏ trống thì **mới nhất trước**; có tag
thì **phiên bản cao nhất trước**.

**Response `200`** — `SubmissionArtifact[]`

## `GET /artifacts/{id}/file`

**Quyền** như `GET submission` · `FR-EVD-03`

Trả **chính file**, không phải envelope. Tên file do hệ thống sinh:
`{ProjectCode}_{Milestone}_{Tag}_v{N}.{ext}` — tên gốc do nhóm đặt, nên hội đồng tải 30 file về một thư mục
sẽ thấy tất cả đều tên `Report3.docx`.

**SHA-256 được KIỂM LẠI trước khi phục vụ** (NFR-12). File không còn khớp mã băm đã lưu thì hệ thống **từ
chối** thay vì trả một file đã khác — toàn bộ giá trị của BR-19 nằm ở chỗ bản đã niêm phong là bản hội đồng
xem.

File **không bao giờ** được phục vụ như file tĩnh (NFR-07): nó đi qua endpoint này sau khi phân quyền đã kiểm.

**Response `200`** — nội dung file, `Content-Disposition: attachment; filename="…"`

**Lỗi riêng**

| HTTP | `code` | Khi nào | Frontend nên làm gì |
| --- | --- | --- | --- |
| 409 | `ARTIFACT_HAS_NO_FILE` | Tài liệu là liên kết ngoài; kèm `externalUrl` | Mở `externalUrl` thay vì tải xuống — kiểm `hasFile` trước |
| 409 | `ARTIFACT_CHECKSUM_MISMATCH` | File không còn khớp SHA-256; kèm `artifactId` | Hiện lỗi kèm `traceId` và yêu cầu báo nhóm phát triển |

## `POST /submissions/{id}/finalize`

**Quyền** `Student +leader(team)` · `FR-EVD-04`

**Finalize CHỈ khoá tài liệu.** Commit được lấy lúc **niêm phong**, không lúc này (BR-18) — chụp commit sớm
thì minh chứng code và bản demo lệch nhau: nhóm còn đẩy code tới hạn nộp, và hội đồng phải thấy đúng commit
mà bản demo chạy trên đó. Vì vậy `commitSha` vẫn `null` sau khi finalize.

**Thiếu tag bắt buộc KHÔNG chặn** (FR-EVD-04 [v1.1]): response trả `missingRequiredTags` để frontend cảnh
báo, và nhóm vẫn chốt được. ⚠ Bộ tag bắt buộc của từng mốc còn chưa chốt với GVHD (SRS §5.4 #6), nên chặn
theo một bộ đoán trước sẽ khoá nhóm khỏi việc nộp.

**Response `200`** — `Submission` *(với `status = "Finalized"`)*

**Lỗi riêng**

| HTTP | `code` | Khi nào | Frontend nên làm gì |
| --- | --- | --- | --- |
| 400 | `SUBMISSION_EMPTY` | Chưa tải lên tài liệu nào | Khoá nút Finalize tới khi có ít nhất một tài liệu |
| 409 | `SUBMISSION_STATE_CONFLICT` | Bộ không ở `Draft`; kèm `submissionStatus`, `expectedStatus` | Tải lại trạng thái |
| 423 | `SUBMISSION_LOCK_PASSED` · `SUBMISSION_SEALED` | Như endpoint tải lên | Như trên |

## `POST /submissions/{id}/unfinalize`

**Quyền** `Student +leader(team)` · `FR-EVD-08`

Chỉ được khi đang `Finalized` và **trước** `lockAt`. Sau hạn thì bộ đang chờ niêm phong, và mở lại nó là cho
nhóm đổi tài liệu sau hạn — đúng thứ BR-18 tồn tại để ngăn.

`finalizedAt` và `finalizedByStudentId` bị **xoá**, không giữ lại: hai cột đó mang nghĩa *"lần finalize còn
hiệu lực"*, và lịch sử các lần chốt trước nằm trong audit log.

**Response `200`** — `Submission` *(với `status = "Draft"`)*

**Lỗi riêng**

| HTTP | `code` | Khi nào | Frontend nên làm gì |
| --- | --- | --- | --- |
| 409 | `SUBMISSION_STATE_CONFLICT` | Bộ không ở `Finalized` | Tải lại trạng thái |
| 423 | `SUBMISSION_LOCK_PASSED` · `SUBMISSION_SEALED` | Như trên | Khoá nút |

## `GET /teams/{teamId}/repository`

**Quyền** `+member(team)` \| `+supervisor(team)` \| `ProgramManager` \| `Admin` · `FR-EVD-07`

**`data` là `null` khi nhóm chưa khai** — **không** phải `404`. "Chưa khai" là một trạng thái bình thường mà
frontend phải vẽ được.

**Response `200`** — `TeamRepository` hoặc `null`

```json
{ "success": true, "data": null, "meta": { "traceId": "00-…", "timestamp": "…", "pagination": null } }
```

## `POST /teams/{teamId}/repository`

**Quyền** `Student +leader(team)` · `FR-EVD-07`

Hệ thống **kiểm quyền truy cập** trước khi lưu: một repository mà hệ thống không đọc được sẽ làm niêm phong
không lấy được commit (FR-EVD-05) và Analytics không đồng bộ được gì (FR-ANL-01) — hai thứ đó chỉ lộ ra ở
hạn nộp, quá muộn để nhóm sửa.

**Mỗi nhóm MỘT repository đang hoạt động.** Đăng ký lần nữa thì bản cũ bị `isActive = false`, **không** bị
xoá: những commit đã dùng để chấm ở mốc trước phải còn truy được.

**Body**

| Field | Kiểu | Bắt buộc | Ràng buộc |
| --- | --- | --- | --- |
| `repository` | `string` | ✔ | ≤ 300 ký tự. Nhận `owner/name`, `https://github.com/owner/name`, dạng có `.git`, và dạng có đường dẫn con (`/tree/main`) |
| `defaultBranch` | `string` | — | ≤ 100 ký tự; bỏ trống = dùng nhánh mặc định mà GitHub báo |

**Response `200`** — `TeamRepository`

**Lỗi riêng**

| HTTP | `code` | Khi nào | Frontend nên làm gì |
| --- | --- | --- | --- |
| 400 | `REPOSITORY_URL_INVALID` | Không tách được `owner/name` | Hiện ví dụ đúng dạng |
| 400 | `REPOSITORY_NOT_ACCESSIBLE` | Hệ thống không đọc được repository; kèm `repository` | Hướng dẫn cấp quyền cho GitHub App, hoặc sửa đường dẫn |
| 409 | `REPOSITORY_TAKEN_BY_ANOTHER_TEAM` | Một nhóm **khác** đã khai; kèm `repository` | Hiện *"Liên hệ Program Manager"* — hệ thống **không nói** là nhóm nào |
| 503 | `DEPENDENCY_UNAVAILABLE` | GitHub đang lỗi **hoặc đã hết hạn mức** | Cho **thử lại**; đây không phải lỗi của nhóm |

GitHub trả `403` cho **cả hai** trường hợp "không có quyền" và "hết hạn mức", nên backend phân biệt
chúng bằng header `x-ratelimit-remaining` / `Retry-After` chứ không bằng mã HTTP: hết hạn mức ra
`503 DEPENDENCY_UNAVAILABLE`, không có quyền ra `400 REPOSITORY_NOT_ACCESSIBLE`. Khi chưa khai
`GitHub:AccessToken` thì hạn mức chỉ là 60 lượt/giờ, nên `503` ở màn này thường có nghĩa là **thiếu
token**, không phải GitHub sập.

**Hai mã 400 và 503 tách nhau có chủ ý:** "không thấy repository" và "GitHub đang lỗi" dẫn tới hai việc khác
nhau cho nhóm — một bên phải sửa đường dẫn hoặc cấp quyền, bên kia chỉ cần thử lại sau.

⚠ Xác thực hiện dùng một token tĩnh, chưa phải GitHub App (SRS §5.4 #11). Hệ quả thực tế: repository riêng
tư của nhóm chỉ đọc được nếu token của hệ thống có quyền trên đó.

## TypeScript

```ts
// ── Enum ────────────────────────────────────────────────────────────────────────
export type SubmissionStatus = 'Draft' | 'Finalized' | 'Sealed';
export type RepositoryProvider = 'GitHub';

/** Sáu loại file mà NFR-07 cho phép. */
export const ALLOWED_ARTIFACT_EXTENSIONS = ['.pdf', '.docx', '.pptx', '.xlsx', '.md', '.zip'] as const;

/** Trần dung lượng một file (NFR-07). */
export const MAX_ARTIFACT_BYTES = 50 * 1024 * 1024;

// ── Object ──────────────────────────────────────────────────────────────────────
export interface ArtifactType {
  code: string;
  name: string;
  sortOrder: number;
  isActive: boolean;
}

export interface SubmissionArtifact {
  id: number;
  artifactTypeCode: string;
  artifactTypeName: string;
  version: number;
  fileName: string | null;
  downloadFileName: string;
  externalUrl: string | null;
  contentType: string | null;
  sizeBytes: number | null;
  sha256: string | null;
  changeNote: string | null;
  uploadedByStudentId: number;
  uploadedByFullName: string;
  createdAt: string;
  isLatestOfTag: boolean;
  isFinal: boolean;
  hasFile: boolean;
}

export interface Submission {
  id: number;
  teamId: number;
  projectCode: string;
  roundId: number;
  roundName: string;
  milestoneType: string;
  status: SubmissionStatus;
  lockAt: string | null;
  canUpload: boolean;
  finalizedAt: string | null;
  finalizedByStudentId: number | null;
  sealedAt: string | null;
  isAutoFinalized: boolean;
  isIncomplete: boolean;
  commitSha: string | null;
  note: string | null;
  rowVersion: number;
  requiredTags: string[];
  missingRequiredTags: string[];
  artifacts: SubmissionArtifact[];
}

export interface TeamRepository {
  id: number;
  teamId: number;
  provider: RepositoryProvider;
  owner: string;
  name: string;
  fullName: string;
  defaultBranch: string;
  isActive: boolean;
  lastSyncedAt: string | null;
  registeredByStudentId: number;
  createdAt: string;
}

// ── Request ─────────────────────────────────────────────────────────────────────
export interface CreateArtifactTypeRequest { code: string; name: string; sortOrder?: number; }

export interface UpdateArtifactTypeRequest {
  name?: string;
  sortOrder?: number;
  isActive?: boolean;
}

/** `POST …/submission/artifacts` là `multipart/form-data`, không phải JSON. */
export interface UploadArtifactForm {
  artifactTypeCode: string;
  file?: File;
  externalUrl?: string;
  changeNote?: string;
}

export interface RegisterTeamRepositoryRequest { repository: string; defaultBranch?: string; }
```

## Lịch sử phiên bản

| Phiên bản | Ngày | Thay đổi | Frontend cần làm |
| --- | --- | --- | --- |
| 1.0.0 | 2026-11-02 | Hiện thực 11 endpoint đầu tiên của module (`FR-EVD-01`…`04`, `06`…`08`). `FR-EVD-05` là job nền, không có endpoint. Sổ use case của REG nay **bị khoá thật** khi bộ minh chứng Hội đồng 1.1 niêm phong — `USE_CASES_LOCKED` của [reg.md](reg.md) trước đây không bao giờ xảy ra | Dựng `SCR-16` *(phần tag)*, `SCR-53` và `SCR-54`. Xử lý `USE_CASES_LOCKED` ở màn hình sổ use case — nó nay xảy ra thật |
| 2.0.0 | 2026-12-26 | **⚠ Phá vỡ tương thích** với `ProgramManager`, theo bảng quyền màn hình của SRS §3.1.3 (`SCR-53`) và Actor của `FR-EVD-02`, `03`: `GET …/submission`, `GET …/artifacts` và `GET /artifacts/{id}/file` trả `403 FORBIDDEN_ROLE` thay vì `200`. PM kiêm GVHD của nhóm vẫn đọc được. Các vai khác không đổi | Bỏ tab *Minh chứng* khỏi khu của PM (đã làm) |
| 2.0.1 | 2026-12-26 | PATCH: đăng ký lại cùng repository với **nhánh khác** thì `lastSyncedAt` về `null`, để lần đồng bộ sau đọc nhánh mới từ đầu (`FR-EVD-07`, `FR-ANL-01`) | Không |
