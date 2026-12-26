# REG — Phạm vi và truy vết

| | |
| --- | --- |
| Phiên bản | **1.4.1** · 2026-12-26 |
| Trạng thái | ✅ Đã hiện thực — 21/21 endpoint |
| FR | `FR-REG-01`…`10` |
| Quy ước chung | [README.md](README.md) — envelope, lỗi dùng chung, phân trang |

Phiếu đăng ký là **gốc của chuỗi truy vết** mà hội đồng kiểm: tính năng → use case → demo workflow →
kết quả demo. Module này giữ cả bốn mắt của chuỗi đó.

**Ba luật phân quyền, đừng trộn.** Mọi endpoint ở đây đều cần cả role **và** phân công với nhóm:

| Nhóm thao tác | Ai làm được | Sai thì nhận |
| --- | --- | --- |
| **Đọc** | thành viên nhóm · GVHD của nhóm · `ProgramManager` · `Admin` | `403 FORBIDDEN_ASSIGNMENT` |
| **Ghi của nhóm** — tạo phiên bản, sửa, gửi, khai use case, đăng ký workflow | `Student` **và là leader của chính nhóm đó** | `403 FORBIDDEN_ROLE` nếu sai role · `403 FORBIDDEN_ASSIGNMENT` nếu không phải leader |
| **Ghi của GVHD** — duyệt, trả lại, chốt baseline, xác nhận use case, chốt workflow | `Lecturer` **và là GVHD của chính nhóm đó** | như trên |

Trong tài liệu này, **`đọc`** ở cột Quyền nghĩa là nhóm thứ nhất ở bảng trên.

**Danh sách của module này không phân trang.** Mỗi danh sách giới hạn trong một nhóm và có trần tự
nhiên: vài phiên bản phiếu, vài chục use case, nhiều nhất 7 workflow. `meta.pagination` luôn `null`.

## Tóm tắt

| Method | Path | Quyền | Việc | Response | Màn hình |
| --- | --- | --- | --- | --- | --- |
| **Phiên bản phiếu đăng ký** | | | | | |
| `POST` | `/teams/{id}/registration-versions/v1` | `ProgramManager \| Lecturer +supervisor(team)` | Nạp file phiếu v1.0 *(multipart)* | `201` `RegistrationVersionDetail` | `SCR-33` |
| `GET` | `/teams/{id}/registration-versions` | `đọc` | Chuỗi phiên bản của nhóm, mới nhất trước | `200` `RegistrationVersion[]` | `SCR-33` `SCR-50` |
| `GET` | `/registration-versions/{id}` | `đọc` | Một phiên bản kèm tính năng và Record of Changes | `200` `RegistrationVersionDetail` | `SCR-33` `SCR-50` |
| `GET` | `/registration-versions/{id}/file` | `đọc` | Tải file phiếu của một phiên bản | `200` **file** | `SCR-33` `SCR-50` |
| `POST` | `/teams/{id}/registration-versions` | `Student +leader(team)` | Tạo phiên bản mới, chép tính năng bản trước | `201` `RegistrationVersionDetail` | `SCR-50` |
| `PATCH` | `/registration-versions/{id}` | `Student +leader(team)` | Sửa tính năng và Record of Changes | `200` `RegistrationVersionDetail` | `SCR-50` |
| `POST` | `/registration-versions/{id}/submit` | `Student +leader(team)` | Gửi GVHD kèm file *(multipart)* | `200` `RegistrationVersion` | `SCR-50` |
| `POST` | `/registration-versions/{id}/approve` | `Lecturer +supervisor(team)` | Duyệt | `200` `RegistrationVersion` | `SCR-33` |
| `POST` | `/registration-versions/{id}/return` | `Lecturer +supervisor(team)` | Trả lại kèm nhận xét | `200` `RegistrationVersion` | `SCR-33` |
| `POST` | `/registration-versions/{id}/baseline` | `Lecturer +supervisor(team)` | Chốt baseline | `200` `RegistrationVersion` | `SCR-33` |
| **Sổ use case** | | | | | |
| `GET` | `/teams/{id}/use-cases` | `đọc` | Sổ use case của nhóm | `200` `UseCase[]` | `SCR-51` `SCR-34` |
| `POST` | `/teams/{id}/use-cases` | `Student +leader(team)` | Thêm use case | `201` `UseCase` | `SCR-51` |
| `PATCH` | `/use-cases/{id}` | `Student +leader(team)` | Sửa use case | `200` `UseCase` | `SCR-51` |
| `POST` | `/teams/{id}/use-cases/confirm` | `Lecturer +supervisor(team)` | Xác nhận trạng thái — từng cái hoặc hàng loạt | `200` `UseCase[]` | `SCR-34` |
| **Demo workflow** | | | | | |
| `GET` | `/teams/{id}/demo-workflows` | `đọc` | Danh sách kèm trạng thái chốt và lý do chưa chốt được | `200` `DemoWorkflowSet` | `SCR-51` |
| `POST` | `/teams/{id}/demo-workflows` | `Student +leader(team)` | Đăng ký workflow | `201` `DemoWorkflow` | `SCR-51` |
| `PATCH` | `/demo-workflows/{id}` | `Student +leader(team)` *(trước khi chốt)* · `Lecturer +supervisor(team)` *(sau khi chốt)* | Sửa workflow | `200` `DemoWorkflow` | `SCR-51` |
| `DELETE` | `/demo-workflows/{id}` | `Student +leader(team)` | Xoá workflow chưa chốt | `204` | `SCR-51` |
| `POST` | `/teams/{id}/demo-workflows/freeze` | `Lecturer +supervisor(team)` | Chốt danh sách | `200` `DemoWorkflowSet` | `SCR-34` |
| **Ma trận truy vết** | | | | | |
| `GET` | `/teams/{id}/traceability-matrix` | `đọc` | Tính năng → use case → workflow → kết quả demo | `200` `TraceabilityMatrix` | `SCR-55` `SCR-32` `SCR-41` |
| `GET` | `/teams/{id}/traceability-matrix/export` | `đọc` | Xuất `.xlsx` | `200` **file** | `SCR-55` `SCR-41` |

---

## Giá trị enum

| Enum | Giá trị |
| --- | --- |
| `RegistrationVersionStatus` | `Draft` · `Submitted` · `Approved` · `Baseline` |
| `RegistrationChangeType` | `Added` · `Modified` · `Deleted` |
| `FeaturePriority` | `Must` · `Should` · `Nice` |
| `UseCaseTeamStatus` | `NotStarted` · `InProgress` · `Completed` · `Dropped` |
| `DemoResult` | `NotDemoed` · `Passed` · `Failed` |
| `AiCodeEvidence` | `Unknown` · `Found` · `NotFound` |

**Ba nguồn của một use case, và đừng gộp chúng trên giao diện.** `teamStatus` là nhóm **tự khai**;
`demoResult` là **hội đồng quan sát** tại buổi demo; `aiCodeEvidence` là **công cụ đọc code**. Khi chúng
nói khác nhau thì server quyết định, không phải frontend — xem `isCompleted` ở `UseCase`.

---

## Object

### `RegistrationVersion`

| Field | Kiểu | Null | Ý nghĩa |
| --- | --- | --- | --- |
| `id`, `teamId` | `int` | | |
| `versionLabel` | `string` | | `"1.0"`, `"1.1"`, `"1.2"`… — thứ tự 1 là `1.0` |
| `sequence` | `int` | | Thứ tự trong chuỗi; `1` là phiếu gốc |
| `status` | `RegistrationVersionStatus` | | |
| `fileName` | `string` | ✔ | `null` khi chưa gửi lần nào |
| `sha256` | `string` | ✔ | 64 ký tự hex chữ thường — hiện cho người dùng đối chiếu bản họ đang giữ |
| `submittedAt` | `datetime` | ✔ | **`status = Draft` mà field này có giá trị → bản này ĐÃ BỊ TRẢ LẠI**, hiện `returnComment` |
| `approvedByLecturerId` | `int` | ✔ | `id` người dùng của GVHD đã duyệt |
| `approvedAt` | `datetime` | ✔ | |
| `returnComment` | `string` | ✔ | Nhận xét GVHD để lại khi trả lại; **giữ nguyên** sau khi nhóm gửi lại, là lịch sử |
| `baselineAt` | `datetime` | ✔ | Có giá trị khi và chỉ khi `status = Baseline` |
| `featureCount`, `changeCount` | `int` | | Số tính năng và số dòng Record of Changes |
| `isEditable` | `bool` | | **`false` → khoá form.** Dùng field này, đừng tự suy từ `status`: bản `1.0` ở `Approved` và bản bị trả lại ở `Draft` là hai chỗ dễ đoán sai nhất |
| `createdAt` | `datetime` | | |

### `RegistrationVersionDetail`

| Field | Kiểu | Ý nghĩa |
| --- | --- | --- |
| `version` | `RegistrationVersion` | |
| `features[]` | `RegisteredFeature[]` | Sắp theo `code` |
| `changes[]` | `RegistrationFormChange[]` | Sắp theo `sequence` |

### `RegisteredFeature`

| Field | Kiểu | Null | Ý nghĩa |
| --- | --- | --- | --- |
| `id` | `int` | | Dùng làm `featureId` khi gắn use case |
| `code` | `string` | | Ví dụ `"FR-07"`, luôn chữ hoa |
| `title` | `string` | | Viết theo hành vi của actor |
| `actorName` | `string` | | |
| `priority` | `FeaturePriority` | | |
| `isOutOfScope` | `bool` | | Mục nhóm chủ động khai là **ngoài phạm vi** — ma trận truy vết không đòi use case cho nó |

### `RegistrationFormChange`

| Field | Kiểu | Null | Ý nghĩa |
| --- | --- | --- | --- |
| `id` | `int` | | |
| `sequence` | `int` | | Thứ tự dòng, `1..n` theo đúng thứ tự gửi lên |
| `changeType` | `RegistrationChangeType` | | |
| `description` | `string` | | Một thay đổi phạm vi có nghĩa |
| `reasonActionItemId` | `int` | ✔ | Mục cần xử lý của Review 1 đã gây ra thay đổi |
| `reference` | `string` | ✔ | Căn cứ dạng chữ khi không đến từ một mục cần xử lý |

**Mỗi dòng phải có `reasonActionItemId` hoặc `reference`** — form phải chặn trước khi gửi, server từ chối
cả request nếu một dòng thiếu cả hai.

> `reasonActionItemId` **được kiểm từ 1.1.0**: mục đó phải tồn tại **và thuộc chính nhóm này**. Id không
> dẫn về được thì cả request bị từ chối với `REGISTRATION_CHANGE_REASON_NOT_FOUND` — khác
> `REGISTRATION_CHANGE_REASON_REQUIRED`, nơi dòng không có căn cứ nào cả.

### `UseCase`

| Field | Kiểu | Null | Ý nghĩa |
| --- | --- | --- | --- |
| `id`, `teamId` | `int` | | |
| `code` | `string` | | Ví dụ `"UC-12"`, luôn chữ hoa. **Không sửa được** sau khi tạo |
| `name` | `string` | | |
| `featureId` | `int` | ✔ | `null` = nhóm chưa gắn tính năng — **lỗ hổng truy vết, nên tô cảnh báo** |
| `featureCode` | `string` | ✔ | Mã tính năng, có sẵn để không phải tra thêm |
| `registeredInReport3` | `bool` | | Có đăng ký ở Report 3 |
| `transactionCount` | `int` | | Nhóm khai, `≥ 1` |
| `teamStatus` | `UseCaseTeamStatus` | | Nguồn **Internal** — nhóm tự khai |
| `changeNote` | `string` | ✔ | Bắt buộc khi `teamStatus = Dropped` |
| `supervisorConfirmedAt` | `datetime` | ✔ | `null` = GVHD chưa xác nhận, **hoặc** xác nhận đã bị xoá vì nhóm đổi trạng thái sau đó |
| `demoResult` | `DemoResult` | | Nguồn **External** — hội đồng ghi, module này không nhận từ client |
| `demoTransactionsVerified` | `bool` | ✔ | Hội đồng đã kiểm số transaction đã khai |
| `aiCodeEvidence` | `AiCodeEvidence` | | Nguồn **Industry** — công cụ AI ghi |
| `isCompleted` | `bool` | | **Kết luận của server**: hoàn thành ⟺ `demoResult = Passed`. Dùng field này để đếm, đừng tự suy |
| `isClaimedButNotVerified` | `bool` | | Nhóm khai `Completed` mà demo chưa xác nhận |
| `isContradictedByDemo` | `bool` | | Nhóm khai `Completed` mà demo `Failed` — **dòng cần tô đỏ trước tiên** |
| `workflowCount` | `int` | | Số workflow bao phủ use case này |

### `DemoWorkflow`

| Field | Kiểu | Null | Ý nghĩa |
| --- | --- | --- | --- |
| `id`, `teamId` | `int` | | |
| `code` | `string` | | `"WF01"`…, luôn chữ hoa. **Không sửa được** sau khi tạo |
| `title` | `string` | | |
| `actors` | `string` | | Các actor cách nhau bằng dấu phẩy |
| `preconditions` | `string` | ✔ | Tài khoản và dữ liệu mẫu đã chuẩn bị |
| `expectedResult` | `string` | | Kết quả **quan sát được** |
| `hasExceptionBranch` | `bool` | | |
| `durationMinutes` | `int` | | `1..60` |
| `presenterStudentId` | `int` | ✔ | `id` người dùng của sinh viên demo |
| `sortOrder` | `int` | | Thứ tự demo |
| `frozenAt` | `datetime` | ✔ | `null` = chưa chốt. **Có giá trị → leader chỉ đọc** |
| `demoResult` | `DemoResult` | | Hội đồng ghi |
| `demoNote` | `string` | ✔ | Ghi chú của hội đồng về buổi demo |
| `useCases[]` | array | | `{ id, code, name }` — use case được workflow này bao phủ, sắp theo `code` |

### `DemoWorkflowSet`

| Field | Kiểu | Null | Ý nghĩa |
| --- | --- | --- | --- |
| `teamId` | `int` | | |
| `workflows[]` | `DemoWorkflow[]` | | Sắp theo `sortOrder` rồi `code` |
| `frozenAt` | `datetime` | ✔ | Thời điểm **cả tập** được chốt; `null` = chưa chốt |
| `minWorkflows`, `maxWorkflows` | `int` | | `4` và `7` — lấy từ đây, **đừng hard-code trên frontend** |
| `freezeBlockers[]` | `string[]` | | Điều kiện còn thiếu để chốt được, câu tiếng Việt hiển thị trực tiếp. **Rỗng = chốt được ngay** |
| `uncoveredActors[]` | `string[]` | | Actor của phạm vi mà chưa workflow nào có. **Chỉ CẢNH BÁO — không chặn chốt** |

`freezeBlockers` là thứ cho leader biết còn thiếu gì **trước** khi GVHD bấm chốt: hiện nó như checklist
trên `SCR-51`.

### `TraceabilityMatrix`

| Field | Kiểu | Null | Ý nghĩa |
| --- | --- | --- | --- |
| `teamId` | `int` | | |
| `projectCode` | `string` | | |
| `baselineVersionLabel` | `string` | ✔ | **`null` = nhóm chưa chốt baseline** → ma trận chỉ để nhóm tự soi, chưa phải căn cứ chính thức. Hiện rõ điều này |
| `sourceVersionLabel` | `string` | ✔ | Phiên bản phiếu mà ma trận dựa vào (baseline nếu có, nếu không thì bản mới nhất); `null` = nhóm chưa có phiếu nào |
| `generatedAt` | `datetime` | | |
| `features[]` | `TraceabilityFeature[]` | | Sắp theo `code` |
| `unlinkedUseCases[]` | `TraceabilityUseCase[]` | | Use case **chưa gắn tính năng nào** — lỗ hổng của chuỗi truy vết |
| `summary` | `TraceabilitySummary` | | |

### `TraceabilityFeature`

| Field | Kiểu | Ý nghĩa |
| --- | --- | --- |
| `featureId` | `int` | |
| `code`, `title`, `actorName` | `string` | |
| `priority` | `FeaturePriority` | |
| `isOutOfScope` | `bool` | |
| `useCases[]` | `TraceabilityUseCase[]` | |
| `hasCompletedUseCase` | `bool` | **`false` và `isOutOfScope = false` → tính năng chưa chứng minh được gì.** Use case đã `Dropped` không tính |

### `TraceabilityUseCase`

| Field | Kiểu | Null | Ý nghĩa |
| --- | --- | --- | --- |
| `useCaseId` | `int` | | |
| `code`, `name` | `string` | | |
| `teamStatus` | `UseCaseTeamStatus` | | |
| `demoResult` | `DemoResult` | | |
| `aiCodeEvidence` | `AiCodeEvidence` | | |
| `isCompleted`, `isClaimedButNotVerified`, `isContradictedByDemo` | `bool` | | Như `UseCase` |
| `supervisorConfirmedAt` | `datetime` | ✔ | |
| `workflows[]` | array | | `{ workflowId, code, title, demoResult, frozenAt }` |

### `TraceabilitySummary`

| Field | Kiểu | Ý nghĩa |
| --- | --- | --- |
| `featureCount` | `int` | Tổng số tính năng |
| `inScopeFeatureCount` | `int` | Không tính mục khai ngoài phạm vi — **mẫu số của mọi con số dưới** |
| `featuresWithoutUseCase` | `int` | Tính năng trong phạm vi chưa có use case nào |
| `featuresWithoutCompletedUseCase` | `int` | Tính năng trong phạm vi chưa có use case hoàn thành — **con số trung tâm của `FR-REG-10`** |
| `useCaseCount`, `completedUseCaseCount` | `int` | |
| `claimedButNotVerifiedCount` | `int` | Khoảng cách giữa lời nhóm khai và thứ đã chứng minh được |
| `workflowCount`, `frozenWorkflowCount` | `int` | |

---

## Phiên bản phiếu đăng ký

Đường đi của một phiên bản:

```
v1.0  — PM / GVHD nạp  ──────────────────────────────►  Approved  (không bao giờ sửa được)

v1.x  — leader tạo  ──►  Draft  ──submit──►  Submitted  ──approve──►  Approved  ──baseline──►  Baseline
                          ▲                      │
                          └──── return ──────────┘   (bắt buộc kèm nhận xét)
```

Ba luật ảnh hưởng trực tiếp tới giao diện:

1. **Bản `1.0` không bao giờ sửa được** — nó là tờ phiếu đã đăng ký với Nhà trường. Ẩn nút sửa.
2. **Một bản chưa chốt tại một thời điểm.** Đang có bản `Draft` hoặc `Submitted` thì nút *tạo phiên bản mới*
   phải bị khoá.
3. **Sau khi có baseline, không tạo được phiên bản nào nữa.** Phạm vi đã đóng — ẩn nút tạo và nói rõ lý do.

---

### `POST /teams/{id}/registration-versions/v1`

**Quyền** `ProgramManager` hoặc `Lecturer +supervisor(team)` · `FR-REG-01` · **`multipart/form-data`**

Chỉ `file` là bắt buộc. Danh sách tính năng do trưởng nhóm khai ở phiên bản sau
(`POST /teams/{id}/registration-versions` rồi `PATCH`). Muốn gửi kèm tính năng thì phải gửi trong **cùng lần gọi
này**, vì bản `1.0` vào thẳng `Approved` và không sửa được sau đó.

**Form**

| Field | Kiểu | Bắt buộc | Ràng buộc |
| --- | --- | --- | --- |
| `file` | file | ✔ | `.docx` hoặc `.pdf`; ≤ 50 MB |
| `features[n].code` | `string` | ✔ *(nếu gửi dòng `n`)* | ≤ 20; duy nhất trong phiên bản; server đổi sang chữ hoa |
| `features[n].title` | `string` | ✔ *(nếu gửi dòng `n`)* | ≤ 300 |
| `features[n].actorName` | `string` | ✔ *(nếu gửi dòng `n`)* | ≤ 100 |
| `features[n].priority` | `FeaturePriority` | | Bỏ trống → `Must` |
| `features[n].isOutOfScope` | `bool` | | Bỏ trống → `false` |

Không gửi tính năng nào thì `features` của response là `[]` và `featureCount` là `0`. Bản đó **chưa chốt baseline
được** (`REGISTRATION_FEATURES_REQUIRED`).

**Response `201`** — `RegistrationVersionDetail`, header `Location: /api/v1/registration-versions/{id}`

```json
{
  "version": {
    "id": 12, "teamId": 4, "versionLabel": "1.0", "sequence": 1, "status": "Approved",
    "fileName": "FA26SE121-phieu-dang-ky.pdf",
    "sha256": "9f2c4e1a7b308d55ef6c0a9d4b1e8f73c25a6d90be47213fa8c5d6e0b93741ac",
    "submittedAt": "2026-10-26T03:12:40Z", "approvedByLecturerId": 3,
    "approvedAt": "2026-10-26T03:12:40Z", "returnComment": null, "baselineAt": null,
    "featureCount": 2, "changeCount": 0, "isEditable": false,
    "createdAt": "2026-10-26T03:12:40Z"
  },
  "features": [
    { "id": 30, "code": "FR-01", "title": "Sinh viên nộp minh chứng", "actorName": "Student", "priority": "Must", "isOutOfScope": false },
    { "id": 31, "code": "FR-02", "title": "Hội đồng chấm theo nhận định", "actorName": "Council", "priority": "Must", "isOutOfScope": false }
  ],
  "changes": []
}
```

**Lỗi riêng**

| HTTP | `code` | Khi nào | Frontend nên làm gì |
| --- | --- | --- | --- |
| 400 | `REGISTRATION_FILE_REQUIRED` | Không có file ở field `file` | Nhắc chọn file |
| 409 | `REGISTRATION_INITIAL_VERSION_EXISTS` | Nhóm đã có phiếu gốc | Ẩn nút nạp; chuyển sang xem chuỗi phiên bản |

---

### `GET /teams/{id}/registration-versions`

**Quyền** `đọc` · `FR-REG-01`…`05` · *không phân trang*

**Response `200`** — `RegistrationVersion[]`, **mới nhất trước** (`sequence` giảm dần). Dùng làm dòng thời
gian của phiếu.

---

### `GET /registration-versions/{id}`

**Quyền** `đọc` · **Response `200`** — `RegistrationVersionDetail`

---

### `GET /registration-versions/{id}/file`

**Quyền** `đọc` · `FR-REG-04` — GVHD đọc file gốc trước khi duyệt hoặc trả lại

**Response `200`** — **chính file** `.docx` hoặc `.pdf`, tên gốc lúc gửi ở `Content-Disposition`. Endpoint
này **không** dùng envelope: đọc bằng `blob`. SHA-256 được **kiểm lại** trước khi phục vụ (`NFR-12`).

**Lỗi riêng**

| HTTP | `code` | Khi nào | Frontend nên làm gì |
| --- | --- | --- | --- |
| 409 | `REGISTRATION_VERSION_HAS_NO_FILE` | Bản chưa gửi lần nào | Ẩn nút tải khi `fileName` là `null` |
| 409 | `REGISTRATION_FILE_CHECKSUM_MISMATCH` | File không còn khớp SHA-256 đã lưu; kèm `versionId` | Hiện lỗi và yêu cầu báo nhóm phát triển |

---

### `POST /teams/{id}/registration-versions`

**Quyền** `Student +leader(team)` · `FR-REG-02` · **không có body**

Tính năng được **chép từ phiên bản gần nhất**; Record of Changes bắt đầu rỗng. Sửa chúng bằng `PATCH` ở dưới.

**Response `201`** — `RegistrationVersionDetail` (`status = Draft`, `isEditable = true`), header `Location`

**Lỗi riêng**

| HTTP | `code` | Khi nào | Field phụ | Frontend nên làm gì |
| --- | --- | --- | --- | --- |
| 409 | `REGISTRATION_INITIAL_VERSION_MISSING` | Nhóm chưa có phiếu gốc | | Nói rõ PM/GVHD phải nạp v1.0 trước |
| 409 | `REGISTRATION_BASELINE_EXISTS` | Nhóm đã chốt baseline | `baselineVersionLabel` | Ẩn nút; nói phạm vi đã đóng |
| 409 | `REGISTRATION_VERSION_PENDING` | Đang có bản chưa chốt | `versionLabel`, `currentStatus` | Mở bản đó thay vì tạo mới |

---

### `PATCH /registration-versions/{id}`

**Quyền** `Student +leader(team)` · `FR-REG-02`. Chỉ khi `isEditable = true`.

**Body** — field **không gửi hoặc `null` = không đổi**. Gửi `features` hoặc `changes` là **thay cả tập đó**.

| Field | Kiểu | Bắt buộc | Ràng buộc |
| --- | --- | --- | --- |
| `features[]` | array | | Gửi thì phải có ≥ 1 phần tử; mã duy nhất trong phiên bản |
| `features[].code` | `string` | ✔ | ≤ 20; server đổi sang chữ hoa |
| `features[].title` | `string` | ✔ | ≤ 300 |
| `features[].actorName` | `string` | ✔ | ≤ 100 |
| `features[].priority` | `FeaturePriority` | | Bỏ trống → giữ giá trị cũ của tính năng cùng mã |
| `features[].isOutOfScope` | `bool` | | |
| `changes[]` | array | | Thứ tự trong mảng **là** thứ tự dòng; server đánh lại `sequence` `1..n` |
| `changes[].changeType` | `RegistrationChangeType` | ✔ | |
| `changes[].description` | `string` | ✔ | ≤ 1000 |
| `changes[].reasonActionItemId` | `int` | | `> 0`. Phải có field này **hoặc** `reference` |
| `changes[].reference` | `string` | | ≤ 200 |

```json
{
  "features": [
    { "code": "FR-01", "title": "Sinh viên nộp minh chứng theo tag", "actorName": "Student", "priority": "Must", "isOutOfScope": false }
  ],
  "changes": [
    { "changeType": "Modified", "description": "Thu hẹp FR-01: chỉ nộp theo tag bắt buộc của mốc", "reference": "Biên bản Review 1, mục 3" }
  ]
}
```

**Gửi `features` giữ nguyên mã của tính năng không đổi.** Tính năng được gộp theo `code`, nên use case đã
gắn vào tính năng đó vẫn giữ liên kết. Đổi `code` = bỏ tính năng cũ và thêm tính năng mới, và use case nào
đang trỏ tới nó sẽ **mất liên kết** (`featureId` về `null`).

**Response `200`** — `RegistrationVersionDetail`

**Lỗi riêng**

| HTTP | `code` | Khi nào | Field phụ | Frontend nên làm gì |
| --- | --- | --- | --- | --- |
| 423 | `REGISTRATION_INITIAL_VERSION_IMMUTABLE` | Đang sửa bản `1.0` | | **Vĩnh viễn** — ẩn form, đừng cho thử lại |
| 409 | `REGISTRATION_VERSION_NOT_DRAFT` | Bản không còn `Draft` | `currentStatus` | **Tạm thời** — GVHD trả lại thì sửa được tiếp. Tải lại và hiện trạng thái mới |
| 400 | `REGISTRATION_CHANGE_REASON_REQUIRED` | Một dòng thiếu cả `reasonActionItemId` và `reference` | `sequence` | Tô đỏ **đúng dòng** `sequence` |
| 400 | `REGISTRATION_CHANGE_REASON_NOT_FOUND` | `reasonActionItemId` không tồn tại, hoặc là mục cần xử lý của nhóm khác | `sequence`, `reasonActionItemId` | Tô đỏ **đúng dòng** `sequence`; chỉ cho chọn từ danh sách mục cần xử lý của chính nhóm |

---

### `POST /registration-versions/{id}/submit`

**Quyền** `Student +leader(team)` · `FR-REG-03` · **`multipart/form-data`**

**Form**

| Field | Kiểu | Bắt buộc | Ràng buộc |
| --- | --- | --- | --- |
| `file` | file | ✔ | `.docx` hoặc `.pdf`; ≤ 50 MB |

Server lưu `sha256` của file. Hiện nó cho nhóm để họ đối chiếu được bản mình đang giữ.

**Response `200`** — `RegistrationVersion` (`status = Submitted`)

**Lỗi riêng**

| HTTP | `code` | Khi nào | Frontend nên làm gì |
| --- | --- | --- | --- |
| 400 | `REGISTRATION_FILE_REQUIRED` | Không có file | Nhắc chọn file |
| 400 | `REGISTRATION_FEATURES_REQUIRED` | Bản chưa có tính năng nào; kèm `versionLabel` | Khoá nút gửi tới khi có ít nhất một tính năng đã lưu |
| 423 | `REGISTRATION_INITIAL_VERSION_IMMUTABLE` | Đang gửi bản `1.0` | Ẩn nút |
| 409 | `REGISTRATION_VERSION_NOT_DRAFT` | Bản không còn `Draft` | Tải lại |

---

### `POST /registration-versions/{id}/approve`

**Quyền** `Lecturer +supervisor(team)` · `FR-REG-04` · **không có body**

**Response `200`** — `RegistrationVersion` (`status = Approved`, `approvedByLecturerId` = chính người gọi)

**Lỗi riêng**

| HTTP | `code` | Khi nào | Field phụ |
| --- | --- | --- | --- |
| 409 | `REGISTRATION_VERSION_NOT_SUBMITTED` | Bản không ở `Submitted` | `currentStatus` |

---

### `POST /registration-versions/{id}/return`

**Quyền** `Lecturer +supervisor(team)` · `FR-REG-04`

**Body**

| Field | Kiểu | Bắt buộc | Ràng buộc |
| --- | --- | --- | --- |
| `comment` | `string` | ✔ | ≤ 2000; không được chỉ gồm khoảng trắng |

```json
{ "comment": "Thiếu Record of Changes cho FR-02 và chưa nêu căn cứ của việc bỏ FR-05." }
```

**Response `200`** — `RegistrationVersion` (`status = Draft`, `returnComment` = nhận xét, `submittedAt`
**giữ nguyên**)

**Lỗi riêng**

| HTTP | `code` | Khi nào | Field phụ | Frontend nên làm gì |
| --- | --- | --- | --- | --- |
| 400 | `REGISTRATION_RETURN_COMMENT_REQUIRED` | `comment` rỗng | | Form phải bắt buộc ô nhận xét **trước khi** gửi |
| 409 | `REGISTRATION_VERSION_NOT_SUBMITTED` | Bản không ở `Submitted` | `currentStatus` | Tải lại |

---

### `POST /registration-versions/{id}/baseline`

**Quyền** `Lecturer +supervisor(team)` · `FR-REG-05` · **không có body**

Mỗi nhóm **một** baseline, và chỉ chốt được **trước** hạn chốt baseline của kỳ (`Term.baselineDeadline`,
xem [acd.md](acd.md)). Sau khi chốt, **mọi thành viên nhóm** nhận thông báo và nhóm không tạo được phiên
bản phiếu nào nữa.

**Response `200`** — `RegistrationVersion` (`status = Baseline`, `baselineAt` có giá trị)

**Lỗi riêng**

| HTTP | `code` | Khi nào | Field phụ | Frontend nên làm gì |
| --- | --- | --- | --- | --- |
| 409 | `REGISTRATION_VERSION_NOT_APPROVED` | Bản chưa `Approved` | `currentStatus` | Duyệt trước đã |
| 400 | `REGISTRATION_FEATURES_REQUIRED` | Bản chưa có tính năng nào, thường là `1.0` chỉ có file | `versionLabel` | Khoá nút khi `featureCount = 0`; nói rõ trưởng nhóm phải khai ở phiên bản mới |
| 409 | `BASELINE_DEADLINE_NOT_SET` | Kỳ chưa đặt hạn chốt baseline | `termCode` | Nói rõ Program Manager phải đặt hạn ở màn hình kỳ |
| 400 | `BASELINE_DEADLINE_PASSED` | Đã quá hạn của kỳ | `baselineDeadline` | Hiện hạn đã qua; gia hạn là việc của Program Manager |
| 409 | `REGISTRATION_BASELINE_EXISTS` | Nhóm đã có baseline | `baselineVersionLabel` | Tải lại; ẩn nút |

---

## Sổ use case

Use case **không bao giờ bị xoá** — nó đã nằm trong Report 3 mà hội đồng đọc. Bỏ một use case là đổi
`teamStatus` sang `Dropped` **kèm `changeNote`**.

---

### `GET /teams/{id}/use-cases`

**Quyền** `đọc` · `FR-REG-06` · *không phân trang*

**Query**

| Tham số | Kiểu | Bắt buộc | Ràng buộc |
| --- | --- | --- | --- |
| `teamStatus` | `UseCaseTeamStatus` | | Lọc theo trạng thái nhóm khai |
| `includeDropped` | `bool` | | Mặc định `false` — **che** use case đã bỏ. Hồ sơ minh chứng thì gửi `true` |

Gửi `teamStatus=Dropped` thì `includeDropped` bị bỏ qua.

**Response `200`** — `UseCase[]`, sắp theo `code`

---

### `POST /teams/{id}/use-cases`

**Quyền** `Student +leader(team)` · `FR-REG-06`

**Body**

| Field | Kiểu | Bắt buộc | Ràng buộc |
| --- | --- | --- | --- |
| `code` | `string` | ✔ | ≤ 20; duy nhất trong nhóm; server đổi sang chữ hoa |
| `name` | `string` | ✔ | ≤ 300 |
| `featureId` | `int` | | `id` của một `RegisteredFeature`; khi nhóm **đã có baseline** thì phải thuộc chính bản baseline |
| `registeredInReport3` | `bool` | | Mặc định `true` |
| `transactionCount` | `int` | | `≥ 1`; mặc định `1` |
| `teamStatus` | `UseCaseTeamStatus` | | Mặc định `NotStarted` |
| `changeNote` | `string` | | ≤ 1000; **bắt buộc** khi `teamStatus = Dropped` |

```json
{ "code": "UC-12", "name": "Nộp minh chứng theo tag", "featureId": 30, "registeredInReport3": true, "transactionCount": 4, "teamStatus": "InProgress" }
```

`demoResult` và `aiCodeEvidence` **không nhận từ client** — chúng là nguồn External và Industry.

**Response `201`** — `UseCase`, header `Location: /api/v1/use-cases/{id}`

**Lỗi riêng**

| HTTP | `code` | Khi nào | Field phụ | Frontend nên làm gì |
| --- | --- | --- | --- | --- |
| 409 | `USE_CASE_CODE_TAKEN` | Mã đã có trong nhóm | | Tô đỏ ô mã |
| 400 | `USE_CASE_FEATURE_NOT_IN_BASELINE` | Tính năng không thuộc baseline của nhóm | `featureId` | Nạp lại danh sách tính năng từ bản baseline |
| 400 | `USE_CASE_CHANGE_NOTE_REQUIRED` | `Dropped` mà không có `changeNote` | | Bắt buộc ô ghi chú khi chọn *Dropped* |
| 423 | `USE_CASES_LOCKED` | Bộ minh chứng Hội đồng 1.1 đã niêm phong | `sealedAt` | Chuyển cả sổ sang chỉ đọc |

---

### `PATCH /use-cases/{id}`

**Quyền** `Student +leader(team)` · `FR-REG-06`

**Body** — field **không gửi hoặc `null` = không đổi**.

| Field | Kiểu | Ràng buộc |
| --- | --- | --- |
| `name` | `string` | ≤ 300; không rỗng nếu gửi |
| `featureId` | `int` | Như khi tạo |
| `clearFeature` | `bool` | `true` để **gỡ** tính năng. Không gửi cùng `featureId` |
| `registeredInReport3` | `bool` | |
| `transactionCount` | `int` | `≥ 1` |
| `teamStatus` | `UseCaseTeamStatus` | |
| `changeNote` | `string` | ≤ 1000 |

`code` **không** sửa được — nó đã in trong Report 3.

**Đổi `teamStatus` thì `supervisorConfirmedAt` bị xoá về `null`.** Nói trước điều đó cho leader: nhóm đổi
trạng thái là GVHD phải xác nhận lại.

**Response `200`** — `UseCase`

**Lỗi riêng** — như `POST` ở trên, trừ `USE_CASE_CODE_TAKEN`.

---

### `POST /teams/{id}/use-cases/confirm`

**Quyền** `Lecturer +supervisor(team)` · `FR-REG-07`

**Body**

| Field | Kiểu | Bắt buộc | Ràng buộc |
| --- | --- | --- | --- |
| `useCaseIds[]` | `int[]` | | Bỏ trống hoặc rỗng = **xác nhận mọi use case chưa bị bỏ** của nhóm |

```json
{ "useCaseIds": [41, 42] }
```

Use case đang `Dropped` **bị bỏ qua**, kể cả khi id của nó được gửi lên — với chúng, thứ GVHD cần xem là
`changeNote`, không phải trạng thái. Nút *xác nhận tất cả* vì vậy không bị chặn vì nhóm có use case đã bỏ.

**Response `200`** — `UseCase[]`: **chỉ những use case thực sự được xác nhận**. Mảng rỗng nghĩa là không có
gì để xác nhận.

**Lỗi riêng**

| HTTP | `code` | Khi nào | Frontend nên làm gì |
| --- | --- | --- | --- |
| 404 | `NOT_FOUND` | Một `useCaseId` không thuộc nhóm này | Tải lại danh sách — đừng bỏ qua im lặng |
| 423 | `USE_CASES_LOCKED` | Đã niêm phong | Chuyển sang chỉ đọc |

---

## Demo workflow

Danh sách workflow là **hợp đồng demo**. Trước khi chốt nó là bản nháp của nhóm; sau khi chốt
(`frozenAt` có giá trị) nó là tập hạng mục mà hội đồng sẽ đối chiếu, nên quyền sửa đổi chủ:

| | Trước khi chốt | Sau khi chốt |
| --- | --- | --- |
| Tạo | leader | ✖ `423` |
| Sửa | leader | **GVHD**, bắt buộc `changeNote` |
| Xoá | leader | ✖ `423` cho mọi người |

**Ba điều kiện để chốt được** (`freezeBlockers` nói chính xác cái nào còn thiếu): `4..7` workflow · ít nhất
một workflow có nhánh ngoại lệ · mỗi workflow bao phủ ít nhất một use case. Trần `7` được áp **ngay khi
tạo**; sàn `4` và nhánh ngoại lệ chỉ áp **lúc chốt** — nhóm phải tạo được cái thứ nhất trước khi có cái thứ tư.

---

### `GET /teams/{id}/demo-workflows`

**Quyền** `đọc` · `FR-REG-08`, `FR-REG-09` · *không phân trang*

**Response `200`** — `DemoWorkflowSet`

```json
{
  "teamId": 4,
  "workflows": [
    {
      "id": 7, "teamId": 4, "code": "WF01", "title": "Nộp minh chứng và niêm phong",
      "actors": "Student, Lecturer", "preconditions": "Đã có tài khoản mẫu và 3 file minh chứng",
      "expectedResult": "Bộ minh chứng chuyển sang Sealed, hiện SHA của commit",
      "hasExceptionBranch": true, "durationMinutes": 8, "presenterStudentId": 17, "sortOrder": 1,
      "frozenAt": null, "demoResult": "NotDemoed", "demoNote": null,
      "useCases": [ { "id": 41, "code": "UC-12", "name": "Nộp minh chứng theo tag" } ]
    }
  ],
  "frozenAt": null,
  "minWorkflows": 4, "maxWorkflows": 7,
  "freezeBlockers": ["Cần ít nhất 4 demo workflow, hiện có 1."],
  "uncoveredActors": ["Council"]
}
```

---

### `POST /teams/{id}/demo-workflows`

**Quyền** `Student +leader(team)` · `FR-REG-08`

**Body**

| Field | Kiểu | Bắt buộc | Ràng buộc |
| --- | --- | --- | --- |
| `code` | `string` | ✔ | ≤ 10; duy nhất trong nhóm; server đổi sang chữ hoa |
| `title` | `string` | ✔ | ≤ 200 |
| `actors` | `string` | ✔ | ≤ 300; các actor cách nhau bằng dấu phẩy |
| `preconditions` | `string` | | ≤ 1000 |
| `expectedResult` | `string` | ✔ | ≤ 1000 |
| `hasExceptionBranch` | `bool` | | Mặc định `false` |
| `durationMinutes` | `int` | ✔ | `1..60` |
| `presenterStudentId` | `int` | | `id` người dùng |
| `sortOrder` | `int` | | Bỏ trống → đặt cuối danh sách |
| `useCaseIds[]` | `int[]` | ✔ | ≥ 1; mỗi id một lần; phải thuộc **cùng nhóm** |

**Response `201`** — `DemoWorkflow`, header `Location: /api/v1/demo-workflows/{id}`

**Lỗi riêng**

| HTTP | `code` | Khi nào | Field phụ | Frontend nên làm gì |
| --- | --- | --- | --- | --- |
| 409 | `DEMO_WORKFLOW_CODE_TAKEN` | Mã đã có trong nhóm | | Tô đỏ ô mã |
| 400 | `DEMO_WORKFLOW_LIMIT_REACHED` | Đã có `maxWorkflows` workflow | `current`, `maxWorkflows` | Ẩn nút thêm khi đạt trần |
| 400 | `DEMO_WORKFLOW_USE_CASE_NOT_IN_TEAM` | Có use case không thuộc nhóm | `useCaseIds` | Tải lại danh sách use case |
| 423 | `DEMO_WORKFLOWS_FROZEN` | Danh sách đã chốt | `frozenAt` | Chuyển sang chỉ đọc |

---

### `PATCH /demo-workflows/{id}`

**Quyền** `Student +leader(team)` khi **chưa** chốt · `Lecturer +supervisor(team)` \| `+reviewer(team)` khi
**đã** chốt · `FR-REG-08`, `FR-REG-09`

`+reviewer(team)` = giảng viên có vai `Reviewer` ở hội đồng của một lượt review nào của nhóm, **lượt đã huỷ
không tính**. Phạm vi là **nhóm**, không phải một buổi: phản biện của Review 2 vẫn là người đã đọc danh sách
đó dù buổi của họ đã đóng. `Chair` và `Secretary` **không** nằm trong hai vai này.

**Body** — field **không gửi hoặc `null` = không đổi**. `code` không sửa được.

| Field | Kiểu | Ràng buộc |
| --- | --- | --- |
| `title` | `string` | ≤ 200; không rỗng nếu gửi |
| `actors` | `string` | ≤ 300; không rỗng nếu gửi |
| `preconditions` | `string` | ≤ 1000 |
| `expectedResult` | `string` | ≤ 1000; không rỗng nếu gửi |
| `hasExceptionBranch` | `bool` | |
| `durationMinutes` | `int` | `1..60` |
| `presenterStudentId` | `int` | |
| `clearPresenter` | `bool` | `true` để **gỡ** người demo. Không gửi cùng `presenterStudentId` |
| `sortOrder` | `int` | |
| `useCaseIds[]` | `int[]` | Gửi là **thay cả tập**; ≥ 1 phần tử; phải thuộc cùng nhóm |
| `changeNote` | `string` | ≤ 1000. **Bắt buộc khi danh sách đã chốt**; bỏ qua khi chưa chốt |

**Response `200`** — `DemoWorkflow`

**Lỗi riêng**

| HTTP | `code` | Khi nào | Field phụ | Frontend nên làm gì |
| --- | --- | --- | --- | --- |
| 423 | `DEMO_WORKFLOWS_FROZEN` | Sinh viên sửa sau khi chốt | `frozenAt` | Chuyển sang chỉ đọc. Lỗi này là **trạng thái dữ liệu**, không phải thiếu quyền |
| 400 | `DEMO_WORKFLOW_CHANGE_NOTE_REQUIRED` | GVHD hoặc phản biện sửa sau khi chốt mà không ghi chú | | Khi `frozenAt` có giá trị, form phải **bắt buộc** ô ghi chú |
| 403 | `FORBIDDEN_ASSIGNMENT` | Giảng viên sửa sau khi chốt nhưng không phải GVHD cũng không phải phản biện của nhóm | | Ẩn nút sửa; `assignments` ở `/auth/me` đủ để biết trước |
| 400 | `DEMO_WORKFLOW_USE_CASE_NOT_IN_TEAM` | Use case không thuộc nhóm | `useCaseIds` | Tải lại |

---

### `DELETE /demo-workflows/{id}`

**Quyền** `Student +leader(team)` · `FR-REG-08` · **Response `204`**

Chỉ xoá được **trước** khi chốt. Sau khi chốt thì không ai xoá được, kể cả GVHD: bỏ một hạng mục khỏi tập
đã công bố là làm hẹp phạm vi demo. Sửa cho đúng thì được, bỏ đi thì không.

**Lỗi riêng**

| HTTP | `code` | Khi nào | Field phụ |
| --- | --- | --- | --- |
| 423 | `DEMO_WORKFLOWS_FROZEN` | Danh sách đã chốt | `frozenAt` |

---

### `POST /teams/{id}/demo-workflows/freeze`

**Quyền** `Lecturer +supervisor(team)` · `FR-REG-09` · **không có body**

Đặt **một** `frozenAt` cho cả tập. Trước khi gọi, đọc `freezeBlockers` của
`GET /teams/{id}/demo-workflows` và chỉ bật nút khi mảng đó rỗng.

**Response `200`** — `DemoWorkflowSet` (`frozenAt` có giá trị, mọi workflow cùng một mốc thời gian)

**Lỗi riêng**

| HTTP | `code` | Khi nào | Field phụ | Frontend nên làm gì |
| --- | --- | --- | --- | --- |
| 400 | `DEMO_WORKFLOWS_NOT_READY_TO_FREEZE` | Chưa thoả điều kiện | `blockers` *(`string[]`)* | Hiện từng dòng `blockers` — chúng là câu tiếng Việt đọc được |
| 409 | `DEMO_WORKFLOWS_ALREADY_FROZEN` | Đã chốt rồi | `frozenAt` | Tải lại |

> Hiện chỉ GVHD chốt **bằng tay**. Theo đặc tả, việc này sẽ **tự chạy** khi quyết định Review 2 được công
> bố, và phản biện cũng chốt được — hai nhánh đó cần module TRI và SCH. Endpoint và response **không đổi**
> khi chúng lên.

---

## Ma trận truy vết

---

### `GET /teams/{id}/traceability-matrix`

**Quyền** `đọc` · `FR-REG-10` · **Response `200`** — `TraceabilityMatrix`

```json
{
  "teamId": 4, "projectCode": "FA26SE121",
  "baselineVersionLabel": "1.1", "sourceVersionLabel": "1.1",
  "generatedAt": "2026-10-26T04:20:00Z",
  "features": [
    {
      "featureId": 30, "code": "FR-01", "title": "Sinh viên nộp minh chứng",
      "actorName": "Student", "priority": "Must", "isOutOfScope": false,
      "hasCompletedUseCase": true,
      "useCases": [
        {
          "useCaseId": 41, "code": "UC-12", "name": "Nộp minh chứng theo tag",
          "teamStatus": "Completed", "demoResult": "Passed", "aiCodeEvidence": "Found",
          "isCompleted": true, "isClaimedButNotVerified": false, "isContradictedByDemo": false,
          "supervisorConfirmedAt": "2026-10-25T08:00:00Z",
          "workflows": [ { "workflowId": 7, "code": "WF01", "title": "Nộp minh chứng và niêm phong", "demoResult": "Passed", "frozenAt": "2026-10-25T09:00:00Z" } ]
        }
      ]
    },
    {
      "featureId": 31, "code": "FR-02", "title": "Hội đồng chấm theo nhận định",
      "actorName": "Council", "priority": "Must", "isOutOfScope": false,
      "hasCompletedUseCase": false, "useCases": []
    }
  ],
  "unlinkedUseCases": [],
  "summary": {
    "featureCount": 2, "inScopeFeatureCount": 2,
    "featuresWithoutUseCase": 1, "featuresWithoutCompletedUseCase": 1,
    "useCaseCount": 1, "completedUseCaseCount": 1, "claimedButNotVerifiedCount": 0,
    "workflowCount": 1, "frozenWorkflowCount": 1
  }
}
```

**Use case nối với tính năng theo `code`, không theo id.** Mỗi phiên bản phiếu chép tính năng thành dòng mới,
nên `UseCase.featureId` có thể là id của bản cũ, khác `featureId` ở đây. Chọn sẵn tính năng cho form sửa use
case thì so `featureCode`. Use case của một tính năng đã bỏ khỏi phiếu nằm ở `unlinkedUseCases`.

**"Hoàn thành" không phải lời nhóm khai.** `isCompleted` chỉ `true` khi `demoResult = Passed`. Một use case
nhóm khai `Completed` mà chưa demo vẫn **không** tính — nó rơi vào `claimedButNotVerifiedCount`. Đó là con
số đáng hiện nổi bật cho GVHD và hội đồng.

**Nhóm chưa có phiếu nào** thì `features` rỗng và `sourceVersionLabel` là `null` — hiện trạng thái rỗng,
không coi là lỗi.

---

### `GET /teams/{id}/traceability-matrix/export`

**Quyền** `đọc` · `FR-REG-10`

**Response `200`** — **file `.xlsx`**, `Content-Type:
application/vnd.openxmlformats-officedocument.spreadsheetml.sheet`, tên gợi ý ở
`Content-Disposition` (`traceability-{projectCode}-{yyyyMMdd-HHmm}.xlsx`).

**Endpoint này KHÔNG dùng envelope `{success, data, meta}`** — nó trả về tệp, không trả JSON. Đọc nó bằng
`blob`, đừng `response.json()`.

Ba sheet: **Tổng hợp** (các con số của `summary`) · **Ma trận** (một dòng cho mỗi cặp tính năng × use case ×
workflow, có auto-filter) · **Chưa hoàn thành** (tính năng trong phạm vi chưa có use case hoàn thành).

---

## TypeScript

```ts
export type RegistrationVersionStatus = 'Draft' | 'Submitted' | 'Approved' | 'Baseline';
export type RegistrationChangeType = 'Added' | 'Modified' | 'Deleted';
export type FeaturePriority = 'Must' | 'Should' | 'Nice';
export type UseCaseTeamStatus = 'NotStarted' | 'InProgress' | 'Completed' | 'Dropped';
export type DemoResult = 'NotDemoed' | 'Passed' | 'Failed';
export type AiCodeEvidence = 'Unknown' | 'Found' | 'NotFound';

export interface RegistrationVersion {
  id: number; teamId: number; versionLabel: string; sequence: number;
  status: RegistrationVersionStatus;
  fileName: string | null; sha256: string | null; submittedAt: string | null;
  approvedByLecturerId: number | null; approvedAt: string | null;
  returnComment: string | null; baselineAt: string | null;
  featureCount: number; changeCount: number; isEditable: boolean; createdAt: string;
}

export interface RegisteredFeature {
  id: number; code: string; title: string; actorName: string;
  priority: FeaturePriority; isOutOfScope: boolean;
}

export interface RegistrationFormChange {
  id: number; sequence: number; changeType: RegistrationChangeType; description: string;
  reasonActionItemId: number | null; reference: string | null;
}

export interface RegistrationVersionDetail {
  version: RegistrationVersion;
  features: RegisteredFeature[];
  changes: RegistrationFormChange[];
}

export interface UseCase {
  id: number; teamId: number; code: string; name: string;
  featureId: number | null; featureCode: string | null;
  registeredInReport3: boolean; transactionCount: number;
  teamStatus: UseCaseTeamStatus; changeNote: string | null;
  supervisorConfirmedAt: string | null;
  demoResult: DemoResult; demoTransactionsVerified: boolean | null;
  aiCodeEvidence: AiCodeEvidence;
  isCompleted: boolean; isClaimedButNotVerified: boolean; isContradictedByDemo: boolean;
  workflowCount: number;
}

export interface WorkflowUseCase { id: number; code: string; name: string; }

export interface DemoWorkflow {
  id: number; teamId: number; code: string; title: string; actors: string;
  preconditions: string | null; expectedResult: string; hasExceptionBranch: boolean;
  durationMinutes: number; presenterStudentId: number | null; sortOrder: number;
  frozenAt: string | null; demoResult: DemoResult; demoNote: string | null;
  useCases: WorkflowUseCase[];
}

export interface DemoWorkflowSet {
  teamId: number; workflows: DemoWorkflow[]; frozenAt: string | null;
  minWorkflows: number; maxWorkflows: number;
  freezeBlockers: string[]; uncoveredActors: string[];
}

export interface TraceabilityWorkflow {
  workflowId: number; code: string; title: string; demoResult: DemoResult; frozenAt: string | null;
}

export interface TraceabilityUseCase {
  useCaseId: number; code: string; name: string;
  teamStatus: UseCaseTeamStatus; demoResult: DemoResult; aiCodeEvidence: AiCodeEvidence;
  isCompleted: boolean; isClaimedButNotVerified: boolean; isContradictedByDemo: boolean;
  supervisorConfirmedAt: string | null; workflows: TraceabilityWorkflow[];
}

export interface TraceabilityFeature {
  featureId: number; code: string; title: string; actorName: string;
  priority: FeaturePriority; isOutOfScope: boolean;
  useCases: TraceabilityUseCase[]; hasCompletedUseCase: boolean;
}

export interface TraceabilitySummary {
  featureCount: number; inScopeFeatureCount: number;
  featuresWithoutUseCase: number; featuresWithoutCompletedUseCase: number;
  useCaseCount: number; completedUseCaseCount: number; claimedButNotVerifiedCount: number;
  workflowCount: number; frozenWorkflowCount: number;
}

export interface TraceabilityMatrix {
  teamId: number; projectCode: string;
  baselineVersionLabel: string | null; sourceVersionLabel: string | null;
  generatedAt: string;
  features: TraceabilityFeature[]; unlinkedUseCases: TraceabilityUseCase[];
  summary: TraceabilitySummary;
}

export type RegErrorCode =
  | 'REGISTRATION_FILE_REQUIRED' | 'REGISTRATION_FEATURES_REQUIRED'
  | 'REGISTRATION_INITIAL_VERSION_EXISTS'
  | 'REGISTRATION_INITIAL_VERSION_MISSING' | 'REGISTRATION_INITIAL_VERSION_IMMUTABLE'
  | 'REGISTRATION_BASELINE_EXISTS' | 'REGISTRATION_VERSION_PENDING'
  | 'REGISTRATION_VERSION_NOT_DRAFT' | 'REGISTRATION_VERSION_NOT_SUBMITTED'
  | 'REGISTRATION_VERSION_HAS_NO_FILE' | 'REGISTRATION_FILE_CHECKSUM_MISMATCH'
  | 'REGISTRATION_VERSION_NOT_APPROVED' | 'REGISTRATION_CHANGE_REASON_REQUIRED'
  | 'REGISTRATION_CHANGE_REASON_NOT_FOUND'
  | 'REGISTRATION_RETURN_COMMENT_REQUIRED' | 'BASELINE_DEADLINE_NOT_SET' | 'BASELINE_DEADLINE_PASSED'
  | 'USE_CASE_CODE_TAKEN' | 'USE_CASE_FEATURE_NOT_IN_BASELINE' | 'USE_CASE_CHANGE_NOTE_REQUIRED'
  | 'USE_CASES_LOCKED'
  | 'DEMO_WORKFLOW_CODE_TAKEN' | 'DEMO_WORKFLOW_LIMIT_REACHED' | 'DEMO_WORKFLOW_USE_CASE_NOT_IN_TEAM'
  | 'DEMO_WORKFLOW_CHANGE_NOTE_REQUIRED' | 'DEMO_WORKFLOWS_FROZEN' | 'DEMO_WORKFLOWS_ALREADY_FROZEN'
  | 'DEMO_WORKFLOWS_NOT_READY_TO_FREEZE';
```

---

## Lịch sử phiên bản

| Phiên bản | Ngày | Thay đổi | Frontend cần làm |
| --- | --- | --- | --- |
| 1.4.1 | 2026-12-26 | Ma trận truy vết nối use case với tính năng theo **mã**. Trước đó có phiên bản phiếu mới là use case đã gắn biến mất khỏi cả `features` lẫn `unlinkedUseCases` | Form sửa use case chọn sẵn tính năng theo `featureCode` thay vì `featureId` |
| 1.4.0 | 2026-12-26 | `POST .../registration-versions/v1` **không còn bắt** `features`: GVHD chỉ nạp file, trưởng nhóm khai tính năng ở phiên bản sau. Thêm mã `REGISTRATION_FEATURES_REQUIRED` *(400)* ở `submit` và `baseline` khi phiên bản chưa có tính năng nào | Bỏ bảng tính năng khỏi form nạp `1.0`; khoá nút chốt baseline khi `featureCount = 0` |
| 1.3.0 | 2026-12-24 | Thêm `GET /registration-versions/{id}/file` để tải file phiếu của một phiên bản, kèm hai mã *(409)* `REGISTRATION_VERSION_HAS_NO_FILE` và `REGISTRATION_FILE_CHECKSUM_MISMATCH`. Trước đó file được lưu nhưng không ai mở lại được | Hiện nút **Tải về** cạnh tên file khi `fileName` khác `null` |
| 1.2.0 | 2026-11-23 | `PATCH /demo-workflows/{id}` sau khi chốt nay mở cho **phản biện của nhóm** chứ không chỉ GVHD — đúng `FR-REG-09` (*"a note from the supervisor **or a reviewer**"*, actor `SYS, SUP, REV`). Giảng viên không thuộc hai vai đó nhận `403 FORBIDDEN_ASSIGNMENT` với thông điệp riêng | Mở nút sửa (kèm ô ghi chú bắt buộc) cho giảng viên là phản biện của nhóm, không chỉ GVHD; bắt thêm mã 403 ở màn hình đó |
| 1.1.0 | 2026-11-20 | `PATCH /registration-versions/{id}` thêm mã `REGISTRATION_CHANGE_REASON_NOT_FOUND` *(400)*: `reasonActionItemId` nay được kiểm có thật **và thuộc chính nhóm**, sau khi module TRI có bảng `ActionItems` *(khoá ngoại + migration `RegFormChangeActionItemFk`)* | Form Record of Changes nên cho **chọn** mục cần xử lý từ `GET /decisions/{id}/action-items` của nhóm thay vì gõ id; bắt thêm một mã 400 |
| 1.0.0 | 2026-10-26 | Hiện thực 20 endpoint của `FR-REG-01`…`10`, viết theo code. So với mức signature ở `planned-endpoints.md`: `approve` và `return` là **hai** endpoint riêng; thêm `GET /registration-versions/{id}`; `POST .../registration-versions/v1` là **`multipart`** (file và tính năng trong cùng một lần gọi); `GET /teams/{id}/demo-workflows` trả thêm `freezeBlockers` và `uncoveredActors`; `.../traceability-matrix/export` **không** dùng envelope. Nhánh `+council(session)` và việc chốt workflow tự động chờ SCH, TRI — endpoint không đổi khi chúng lên | Không — bắt đầu tích hợp theo bản này |
