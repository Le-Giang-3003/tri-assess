# FWK — Khung đánh giá

| | |
| --- | --- |
| Phiên bản | **1.1.0** · 2026-11-20 |
| Trạng thái | ✅ Đã hiện thực — 17 endpoint, `FR-FWK-01`…`05`, `07` |
| Quy ước chung | [README.md](README.md) — envelope, lỗi dùng chung, phân trang |

Một **khung đánh giá** là một *phiên bản bất biến* của bộ tiêu chí cho một loại mốc. Đổi ngưỡng ở kỳ sau
là **cấu hình**, không phải deploy. Chủ sở hữu: **`ProgramManager`**.

**Ba điều chi phối mọi màn hình của module này:**

| | |
| --- | --- |
| **Khung `Published` là CHỈ ĐỌC** (`BR-21`) | Mọi thao tác ghi trả `423 FRAMEWORK_NOT_EDITABLE`. Đọc `isEditable` của khung để **vô hiệu hoá form** thay vì chờ nhận `423`. Muốn đổi tiêu chí thì tạo phiên bản mới (`POST /frameworks/{id}/versions`). |
| **Publish là cửa một chiều** | Dùng `GET /frameworks/{id}/publish/preflight` để hiện danh sách việc còn thiếu **ngay trên màn hình soạn**, không chờ người dùng bấm Publish rồi nhận `400`. |
| **Mỗi loại mốc một bộ luật** | `allowsClaimCeilings` → hiện ba ô mức trần. `allowsScoreComponents` → hiện tab ma trận điểm. Hai cờ này **loại trừ nhau** và không bao giờ cùng `true`. |

## Tóm tắt

| Method | Path | Quyền | Việc | Response | Màn hình |
| --- | --- | --- | --- | --- | --- |
| **Khung** | | | | | |
| `GET` | `/frameworks` | `ProgramManager` | Danh sách khung | `200` `FrameworkListItem[]` *(phân trang)* | `SCR-17` |
| `POST` | `/frameworks` | `ProgramManager` | Tạo khung nháp | `201` `Framework` | `SCR-17` |
| `GET` | `/frameworks/{id}` | `ProgramManager \| Lecturer` | Một khung kèm toàn bộ nhận định | `200` `Framework` | `SCR-18` |
| `PATCH` | `/frameworks/{id}` | `ProgramManager` | Sửa tên, căn cứ, ngưỡng điểm tổng | `200` `Framework` | `SCR-18` |
| **Nhận định** | | | | | |
| `GET` | `/frameworks/{id}/claims` | `ProgramManager \| Lecturer` | Bộ nhận định *(không phân trang)* | `200` `Claim[]` | `SCR-18` |
| `POST` | `/frameworks/{id}/claims` | `ProgramManager` | Thêm nhận định kèm nguồn | `201` `Claim` | `SCR-18` |
| `PUT` | `/claims/{claimId}` | `ProgramManager` | Thay cả định nghĩa nhận định | `200` `Claim` | `SCR-18` |
| `DELETE` | `/claims/{claimId}` | `ProgramManager` | Xoá nhận định | `204` | `SCR-18` |
| `PUT` | `/claims/{claimId}/sources` | `ProgramManager` | Thay cả tập nguồn bằng chứng | `200` `Claim` | `SCR-18` |
| `PUT` | `/claims/{claimId}/standard-refs` | `ProgramManager` | Thay cả tập neo tiêu chuẩn | `200` `Claim` | `SCR-18` |
| **Ma trận điểm** | | | | | |
| `GET` | `/frameworks/{id}/score-components` | `ProgramManager \| Lecturer` | Ma trận điểm của khung | `200` `ScoreComponentSet` | `SCR-18` |
| `PUT` | `/frameworks/{id}/score-components` | `ProgramManager` | Thay cả bộ thành phần điểm | `200` `ScoreComponentSet` | `SCR-18` |
| **Publish và phiên bản** | | | | | |
| `GET` | `/frameworks/{id}/publish/preflight` | `ProgramManager` | Liệt kê lý do chưa publish được | `200` `PublishPreflight` | `SCR-18` |
| `POST` | `/frameworks/{id}/publish` | `ProgramManager` | Publish khung | `200` `Framework` | `SCR-18` |
| `POST` | `/frameworks/{id}/versions` | `ProgramManager` | Tạo phiên bản mới (sao chép sâu) | `201` `FrameworkVersionCreated` | `SCR-17` |
| **Lịch sử tiêu chí** | | | | | |
| `GET` | `/framework-codes/{code}/history` | `ProgramManager \| Lecturer` | Mọi phiên bản của một mã khung | `200` `FrameworkHistory` | `SCR-19` |
| `GET` | `/frameworks/{id}/diff?against={otherId}` | `ProgramManager \| Lecturer` | So sánh hai phiên bản | `200` `FrameworkDiff` | `SCR-19` |
| `GET` | `/frameworks/{id}/usages` | `ProgramManager \| Lecturer` | Mốc và quyết định đã dùng khung | `200` `FrameworkUsage` | `SCR-19` |

`FR-FWK-06` (seed khung) **không có endpoint** — chạy bằng database seeder lúc deploy. Nó nạp
`SE-REVIEW-1 v1` (12 nhận định) · `SE-REVIEW-2 v1` (13) · `SE-COMMITTEE-1.1 v1` (25), tất cả ở **`Draft`**:
PM phải rà ngưỡng rồi tự publish. `SE-DEFENSE-1.2` **chưa seed** vì bộ thành phần điểm chưa được chốt.

**Quyền đọc:** `Lecturer` xem được **một** khung, bộ nhận định, ma trận điểm và cả ba endpoint lịch sử — GVHD
và thành viên hội đồng phải thấy bộ tiêu chí họ sắp chấm theo. `Lecturer` **không** xem được *danh sách*
khung (`SCR-17` chỉ của PM). `Student` và `Admin` không xem được gì ở module này.

---

## Giá trị enum

| Enum | Giá trị |
| --- | --- |
| `MilestoneType` *(của khung)* | `ScopeReview` · `DesignReview` · `EligibilityCommittee` · `DefenseCommittee` — **không nhận `SecondDefense`**: mốc Council 2 kế thừa tiêu chí từ mốc nguồn |
| `FrameworkStatus` | `Draft` · `Published` · `Archived` |
| `ClaimCategory` | `Condition` *(nhận định YesNo/Number)* · `Criterion` *(nhận định Level)* |
| `ClaimValueType` | `Level` *(Đạt / Cần sửa / Không đạt)* · `YesNo` · `Number` |
| `ClaimScope` | `Team` · `Individual` |
| `ClaimConsequenceScope` | `Team` · `Student` |
| `ClaimComparator` | `Gte` · `Lte` |
| `CeilingOutcome` | `Pass` · `PassWithRevisions` · `RetakeDefense2` · `Redo` — thứ tự từ **tốt** xuống **xấu** |
| `ClaimSourcePillar` | `Internal` *(GVHD)* · `External` *(hội đồng)* · `Industry` *(dữ liệu và công cụ)* |
| `ClaimSourceOrigin` | `Manual` *(người ghi)* · `Derived` *(tính từ dữ liệu, cần `checkKey`)* |
| `ScoreComponentScope` | `Team` · `Individual` |

### Hai cột **cực dễ nhầm** — nhầm là sai nghiệp vụ

| Cột | Trả lời câu gì | Ví dụ |
| --- | --- | --- |
| `scope` | Nhận định được **ĐÁNH GIÁ** ở cấp nào | `A1` là `Individual`: chấm từng sinh viên |
| `consequenceScope` | Mức trần của nó **ÁP LÊN AI** | `A1` là `Team`: **cả nhóm** chịu hệ quả |

`A1` và `TC9` là `Individual` + `Team` (chấm từng người, cả nhóm chịu). `A3`, `S1`, `S2` là
`Individual` + `Student`. Giao diện nên hiện hai cột này **cạnh nhau** kèm nhãn khác nhau rõ rệt.

---

## Object

### `FrameworkListItem`

| Field | Kiểu | Null | Ý nghĩa |
| --- | --- | --- | --- |
| `id` | `int` | | |
| `code` | `string` | | Ví dụ `"SE-COMMITTEE-1.1"`, **luôn chữ hoa** |
| `version` | `int` | | ≥ 1 |
| `milestoneType` | `MilestoneType` | | |
| `name` | `string` | | |
| `status` | `FrameworkStatus` | | |
| `supersedesFrameworkId` | `int` | ✔ | Phiên bản mà bản này thay thế; `null` ở bản đầu |
| `claimCount` | `int` | | |
| `scoreComponentCount` | `int` | | Luôn `0` ở khung không phải `DefenseCommittee` |
| `usedByRoundCount` | `int` | | `> 0` → cảnh báo trước khi PM trỏ mốc sang khung khác |
| `publishedAt` | `datetime` | ✔ | |
| `isEditable` | `bool` | | `false` → **vô hiệu hoá mọi form sửa** |
| `createdAt` | `datetime` | | |

### `Framework`

Gồm mọi field của `FrameworkListItem` *(trừ `claimCount`, `scoreComponentCount`)*, thêm:

| Field | Kiểu | Null | Ý nghĩa |
| --- | --- | --- | --- |
| `sourceDocument` | `string` | ✔ | Văn bản căn cứ, ví dụ `"Syllabus SEP490 ID 14085"` |
| `passScoreThreshold` | `decimal` | ✔ | Ngưỡng điểm tổng để `Pass`. **Chỉ** khung `DefenseCommittee`, còn lại luôn `null` |
| `publishedByUserId` | `int` | ✔ | |
| `publishedByName` | `string` | ✔ | Tên người publish — hiện ở lịch sử |
| `createdByUserId` | `int` | | |
| `allowsClaimCeilings` | `bool` | | `true` **chỉ** với `EligibilityCommittee` → hiện ba ô mức trần |
| `allowsScoreComponents` | `bool` | | `true` **chỉ** với `DefenseCommittee` → hiện tab ma trận điểm |
| `claims` | `Claim[]` | | Theo đúng thứ tự hiển thị |
| `scoreComponents` | `ScoreComponent[]` | | Rỗng ở khung không phải `DefenseCommittee` |

### `Claim`

| Field | Kiểu | Null | Ý nghĩa |
| --- | --- | --- | --- |
| `id` | `int` | | |
| `code` | `string` | | Ví dụ `"A1"`, `"TC3"`, `"R1-04"`. **Duy nhất trong khung** |
| `category` | `ClaimCategory` | | |
| `title` | `string` | | Nội dung nhận định |
| `description` | `string` | ✔ | Giải thích thêm, kể cả cảnh báo *"ngưỡng chưa chốt"* |
| `guidanceForTeams` | `string` | ✔ | Nhóm cần chuẩn bị gì — **hiện trên màn hình ghi nhận** |
| `valueType` | `ClaimValueType` | | |
| `scope` | `ClaimScope` | | Nhận định được **đánh giá** ở cấp nào |
| `comparator` | `ClaimComparator` | ✔ | `null` ở nhận định `Level` |
| `threshold` | `decimal` | ✔ | `null` ở `Level`; `null` ở YesNo/Number nghĩa là **chưa chốt** → chặn publish |
| `tolerance` | `decimal` | | Chênh lệch tối đa giữa các nguồn vẫn tính là đồng thuận |
| `isCritical` | `bool` | | Tiêu chí trọng yếu — chỉ có nghĩa ở khung có mức trần |
| `consequenceScope` | `ClaimConsequenceScope` | | Mức trần **áp lên ai** |
| `ceilingOnNotMet` | `CeilingOutcome` | ✔ | Kết luận tốt nhất được phép khi YesNo/Number **không đạt** |
| `ceilingOnNeedsRevision` | `CeilingOutcome` | ✔ | … khi `Level` là *Cần sửa*. Chỉ nhận định `Level` |
| `ceilingOnFail` | `CeilingOutcome` | ✔ | … khi `Level` là *Không đạt*. Chỉ nhận định `Level` |
| `sortOrder` | `int` | | |
| `sources` | `ClaimSource[]` | | Sắp theo tên trụ |
| `standardRefs` | `ClaimStandardRef[]` | | |

### `ClaimSource`

| Field | Kiểu | Null | Ý nghĩa |
| --- | --- | --- | --- |
| `source` | `ClaimSourcePillar` | | **Khoá** của dòng này trong nhận định |
| `isRequired` | `bool` | | `false` = nhận định vẫn tính được khi nguồn này chưa có giá trị |
| `origin` | `ClaimSourceOrigin` | | |
| `checkKey` | `string` | ✔ | Bắt buộc khi `origin = "Derived"` |
| `passThreshold` | `decimal` | ✔ | Chỉ `Derived` + `Level`: giá trị số quy thành *Đạt* từ mức này |
| `failThreshold` | `decimal` | ✔ | … quy thành *Không đạt* |
| `inputHint` | `string` | ✔ | Người ghi nên nhìn vào đâu — **hiện trên màn hình ghi nhận** |

### `ClaimStandardRef`

| Field | Kiểu | Null | Ý nghĩa |
| --- | --- | --- | --- |
| `id` | `int` | | Dùng làm key của danh sách; **không đổi** khi chỉ sửa `note` |
| `standard` | `string` | | Ví dụ `"ISO/IEC 25010:2023"`, `"UML 2.5.1"` |
| `reference` | `string` | | Điều khoản hoặc mục |
| `note` | `string` | ✔ | |

### `ScoreComponentSet`

| Field | Kiểu | Null | Ý nghĩa |
| --- | --- | --- | --- |
| `frameworkId` | `int` | | |
| `components` | `ScoreComponent[]` | | |
| `totalWeightPercent` | `decimal` | | Luôn `100` sau một lần ghi thành công |
| `passScoreThreshold` | `decimal` | ✔ | Ngưỡng điểm tổng của chính khung đó |
| `isEditable` | `bool` | | |

### `ScoreComponent`

| Field | Kiểu | Null | Ý nghĩa |
| --- | --- | --- | --- |
| `id` | `int` | | |
| `code` | `string` | | Duy nhất trong khung |
| `name` | `string` | | |
| `description` | `string` | ✔ | Hướng dẫn chấm |
| `maxScore` | `decimal` | | `> 0` |
| `weightPercent` | `decimal` | | Tổng cả bộ `= 100` |
| `scoreScope` | `ScoreComponentScope` | | |
| `passFloor` | `decimal` | ✔ | Điểm sàn; dưới sàn là không đạt dù tổng cao |
| `displayOrder` | `int` | | |

### `PublishPreflight`

| Field | Kiểu | Ý nghĩa |
| --- | --- | --- |
| `frameworkId`, `code`, `version`, `milestoneType`, `status` | | |
| `canPublish` | `bool` | `true` → bật nút Publish |
| `blockers` | `Blocker[]` | Rỗng khi `canPublish` |

### `Blocker`

| Field | Kiểu | Null | Ý nghĩa |
| --- | --- | --- | --- |
| `key` | `string` | | **Hợp đồng** — bắt theo field này, không bắt theo `message` |
| `claimCode` | `string` | ✔ | Mã nhận định liên quan; `null` khi lý do thuộc cả khung |
| `message` | `string` | | Câu giải thích cho người đọc |

**Giá trị `key`:** `CLAIMS_REQUIRED` · `CLAIM_WITHOUT_SOURCE` · `CLAIM_MISSING_COMPARATOR` ·
`CLAIM_MISSING_THRESHOLD` · `CLAIM_CEILING_NOT_ALLOWED` · `CLAIM_INDIVIDUAL_WITH_AI_SOURCE` ·
`SOURCE_CHECK_KEY_REQUIRED` · `SOURCE_CHECK_KEY_UNKNOWN` · `SCORE_COMPONENTS_REQUIRED` ·
`SCORE_COMPONENTS_NOT_ALLOWED` · `SCORE_COMPONENT_WEIGHT_SUM_INVALID`.

### `FrameworkHistory`

| Field | Kiểu | Ý nghĩa |
| --- | --- | --- |
| `code` | `string` | Luôn chữ hoa |
| `versions` | `HistoryVersion[]` | Theo thứ tự `version` **tăng dần** |

### `HistoryVersion`

| Field | Kiểu | Null | Ý nghĩa |
| --- | --- | --- | --- |
| `id`, `version`, `milestoneType`, `name`, `status` | | | |
| `supersedesFrameworkId` | `int` | ✔ | Vẽ chuỗi kế thừa từ field này |
| `publishedAt` | `datetime` | ✔ | |
| `publishedByUserId` | `int` | ✔ | |
| `publishedByName` | `string` | ✔ | |
| `claimCount` | `int` | | |
| `usedByRoundCount` | `int` | | |
| `createdAt` | `datetime` | | |

### `FrameworkDiff`

| Field | Kiểu | Ý nghĩa |
| --- | --- | --- |
| `code` | `string` | |
| `from`, `to` | `DiffSide` | `{ id, version, status, publishedAt }`. **`from` luôn là phiên bản cũ hơn** — server tự sắp lại, nên `5/diff?against=3` và `3/diff?against=5` cho cùng kết quả |
| `addedClaims` | `ClaimSummary[]` | Chỉ có ở `to`. `{ code, title, valueType, scope }` |
| `removedClaims` | `ClaimSummary[]` | Chỉ có ở `from` |
| `changedClaims` | `ClaimDiff[]` | `{ code, title, changes[] }` |
| `frameworkChanges` | `FieldChange[]` | Thay đổi ở cấp khung và ma trận điểm |

### `FieldChange`

| Field | Kiểu | Null | Ý nghĩa |
| --- | --- | --- | --- |
| `field` | `string` | | Tên field theo đúng cách API gọi nó |
| `from` | `string` | ✔ | Giá trị cũ, đã về chuỗi. `null` = chưa có |
| `to` | `string` | ✔ | Giá trị mới |

Tên `field` có thể là một cột của nhận định (`threshold`, `tolerance`, `ceilingOnNotMet`, `isCritical`, …),
một cột của một trụ (`sources.Industry.checkKey`, `sources.Internal.isRequired`), cả trụ đó
(`sources.Industry`, với giá trị dạng `"Derived:commit_share"` — nghĩa là trụ được thêm hoặc bỏ hẳn),
tập neo tiêu chuẩn (`standardRefs`), hoặc một cột của thành phần điểm
(`scoreComponents.PRESENT.weightPercent`).

### `FrameworkUsage`

| Field | Kiểu | Ý nghĩa |
| --- | --- | --- |
| `frameworkId`, `code`, `version` | | |
| `rounds` | `UsageRound[]` | `{ roundId, termId, termCode, name, milestoneType, sequence, status }` |
| `decisions` | `UsageDecision[]` | `{ decisionId, roundId, teamId, teamProjectCode, frameworkVersion, publishedAt }`, **mới nhất trước**. Chỉ quyết định đã `Published` |
| `decisionsNotAvailableYet` | `bool` | **LUÔN `false`** từ 1.1.0. Field được giữ để `SCR-19` không phải sửa cùng lúc với backend; `decisions` rỗng nay nghĩa là *thật sự chưa có quyết định nào* |

### `UsageDecision`

| Field | Kiểu | Ý nghĩa |
| --- | --- | --- |
| `decisionId`, `roundId`, `teamId` | `number` | |
| `teamProjectCode` | `string` | Mã dự án của nhóm, để hiện tên thay vì id |
| `frameworkVersion` | `number` | Phiên bản khung **được chép lúc soạn quyết định**, không đọc lại từ mốc (`FR-TRI-06`) |
| `publishedAt` | `string` | ISO-8601 UTC |

### `FrameworkVersionCreated`

| Field | Kiểu | Ý nghĩa |
| --- | --- | --- |
| `framework` | `Framework` | Khung vừa tạo, đã có đủ bản sao sâu |
| `sourceFrameworkId` | `int` | |
| `copiedClaimCount`, `copiedSourceCount`, `copiedStandardRefCount`, `copiedScoreComponentCount` | `int` | Hiện trong thông báo xác nhận |

---

## `GET /frameworks`

**Quyền** `ProgramManager` · `FR-FWK-01` · *có phân trang*

**Query**

| Field | Kiểu | Bắt buộc | Ràng buộc |
| --- | --- | --- | --- |
| `q` | `string` | | Tìm trong `code` và `name` |
| `milestoneType` | `MilestoneType` | | Không nhận `SecondDefense` |
| `status` | `FrameworkStatus` | | |
| `page` | `int` | | ≥ 1, mặc định `1` |
| `pageSize` | `int` | | 1–200, mặc định `20` |
| `sort` | `string` | | `code` · `version` · `publishedAt` · `createdAt`, thêm `-` để giảm dần. Mặc định: mọi phiên bản của một mã nằm liền nhau, bản mới nhất trên |

**Response `200`** — `FrameworkListItem[]`, phần đếm ở `meta.pagination`.

## `POST /frameworks`

**Quyền** `ProgramManager` · `FR-FWK-01`

**Body**

| Field | Kiểu | Bắt buộc | Ràng buộc |
| --- | --- | --- | --- |
| `code` | `string` | ✔ | ≤ 30, chữ/số/`.`/`-`. Server lưu **chữ hoa** |
| `milestoneType` | `MilestoneType` | ✔ | **Không nhận `SecondDefense`** |
| `name` | `string` | ✔ | ≤ 200 |
| `sourceDocument` | `string` | | ≤ 300 |
| `passScoreThreshold` | `decimal` | | ≥ 0. **Chỉ** khung `DefenseCommittee` |

Khung mới **luôn** là `version: 1`, `status: "Draft"`, và **không có nhận định nào** — không có bộ mặc
định nào đúng cho cả bốn loại mốc. Phiên bản 2 trở đi tạo qua `POST /frameworks/{id}/versions`.

**Response `201`** — `Framework`, kèm header `Location`.

```json
{
  "success": true,
  "data": {
    "id": 4, "code": "SE-COMMITTEE-1.1", "version": 1,
    "milestoneType": "EligibilityCommittee", "name": "Hội đồng 1.1 — Xét điều kiện bảo vệ",
    "sourceDocument": "Syllabus SEP490 ID 14085", "supersedesFrameworkId": null,
    "passScoreThreshold": null, "status": "Draft",
    "publishedAt": null, "publishedByUserId": null, "publishedByName": null,
    "createdByUserId": 7, "createdAt": "2026-10-26T08:15:00Z",
    "isEditable": true, "allowsClaimCeilings": true, "allowsScoreComponents": false,
    "claims": [], "scoreComponents": [], "usedByRoundCount": 0
  },
  "meta": { "traceId": "00-4bf9…", "timestamp": "2026-10-26T08:15:00Z", "pagination": null }
}
```

**Lỗi riêng**

| HTTP | `code` | Khi nào | Frontend nên làm gì |
| --- | --- | --- | --- |
| `409` | `FRAMEWORK_CODE_VERSION_TAKEN` | Mã đã tồn tại. Kèm `frameworkCode`, `frameworkVersion` | Báo ở ô mã; gợi ý mở khung đó và tạo phiên bản mới |
| `400` | `FRAMEWORK_PASS_SCORE_THRESHOLD_NOT_ALLOWED` | Gửi `passScoreThreshold` ở khung không phải `DefenseCommittee`. Kèm `milestoneType` | Ẩn ô đó khi loại mốc đã chọn không phải `DefenseCommittee` |

## `PATCH /frameworks/{id}`

**Quyền** `ProgramManager` · `FR-FWK-01`

**Body** — field `null` = **không đổi**.

| Field | Kiểu | Ràng buộc |
| --- | --- | --- |
| `name` | `string` | ≤ 200, không rỗng khi có gửi |
| `sourceDocument` | `string` | ≤ 300 |
| `clearSourceDocument` | `bool` | `true` để **gỡ**. Không gửi cùng `sourceDocument` |
| `passScoreThreshold` | `decimal` | ≥ 0 |
| `clearPassScoreThreshold` | `bool` | `true` để **gỡ** |

`code` và `milestoneType` **không sửa được**: mã là khoá nghiệp vụ mà chuỗi phiên bản bám vào, còn loại
mốc quyết định bộ luật của cả khung.

**Response `200`** — `Framework`.

**Lỗi riêng:** `423 FRAMEWORK_NOT_EDITABLE` · `400 FRAMEWORK_PASS_SCORE_THRESHOLD_NOT_ALLOWED`.

## `POST /frameworks/{id}/claims`

**Quyền** `ProgramManager` · `FR-FWK-01`, `FR-FWK-02`

**Body** — hình dạng `ClaimRequest`:

| Field | Kiểu | Bắt buộc | Ràng buộc |
| --- | --- | --- | --- |
| `code` | `string` | ✔ | ≤ 20, chữ/số/`.`/`-`. Duy nhất trong khung |
| `category` | `ClaimCategory` | ✔ | |
| `title` | `string` | ✔ | ≤ 300 |
| `description`, `guidanceForTeams` | `string` | | |
| `valueType` | `ClaimValueType` | ✔ | |
| `scope` | `ClaimScope` | ✔ | |
| `comparator` | `ClaimComparator` | | |
| `threshold` | `decimal` | | |
| `tolerance` | `decimal` | | ≥ 0, mặc định `0` |
| `isCritical` | `bool` | | mặc định `false` |
| `consequenceScope` | `ClaimConsequenceScope` | | mặc định `"Team"` |
| `ceilingOnNotMet` | `CeilingOutcome` | | **Chỉ** YesNo/Number, **chỉ** khung `EligibilityCommittee` |
| `ceilingOnNeedsRevision`, `ceilingOnFail` | `CeilingOutcome` | | **Chỉ** `Level`, **chỉ** khung `EligibilityCommittee` |
| `sortOrder` | `int` | | ≥ 0. Bỏ trống → xếp **xuống cuối** khung |
| `sources` | `ClaimSourceRequest[]` | | Mỗi trụ xuất hiện **một lần**. Bỏ trống = nhận định chưa có nguồn (chặn publish) |

`ClaimSourceRequest`: `source` ✔ · `isRequired` *(mặc định `false`)* · `origin` ✔ · `checkKey` *(bắt buộc
khi `origin = "Derived"`, ≤ 50)* · `passThreshold` · `failThreshold` · `inputHint` *(≤ 300)*.

**Response `201`** — `Claim`, kèm `Location: /api/v1/claims/{id}`.

**Lỗi riêng**

| HTTP | `code` | Khi nào | Frontend nên làm gì |
| --- | --- | --- | --- |
| `409` | `CLAIM_CODE_TAKEN` | Mã nhận định đã có trong khung | Báo ở ô mã |
| `400` | `CLAIM_CEILING_NOT_ALLOWED` | Khai mức trần ở khung không phải `EligibilityCommittee` | Ẩn ba ô mức trần theo `allowsClaimCeilings` |
| `400` | `CLAIM_SOURCE_CHECK_KEY_REQUIRED` | Nguồn `Derived` không có `checkKey`. Kèm `claimSource` | Bắt buộc ô `checkKey` khi chọn `Derived` |
| `400` | `CLAIM_SOURCE_CHECK_KEY_UNKNOWN` | `checkKey` không có trong danh mục. Kèm `claimSource`, `checkKey`, **`knownCheckKeys`** | Dùng `knownCheckKeys` làm **ô chọn** thay vì để người dùng gõ tay |
| `400` | `CLAIM_SOURCE_AI_NOT_ALLOWED_FOR_INDIVIDUAL` | Nguồn Industry **AI** cho nhận định `Individual` (`BR-22`). Kèm `claimCode`, `checkKey` | Lọc `knownCheckKeys` bỏ các key `ai.*` khi `scope = "Individual"`. **Metric vẫn dùng được** |
| `423` | `FRAMEWORK_NOT_EDITABLE` | Khung đã `Published`/`Archived` | |

## `PUT /claims/{claimId}`

**Quyền** `ProgramManager` · `FR-FWK-01`

Thay **cả** định nghĩa nhận định — gửi toàn bộ `ClaimRequest`. Field `sources` trong body **bị bỏ qua** ở
endpoint này; sửa nguồn qua `PUT /claims/{claimId}/sources`. Nhờ vậy sửa một ngưỡng không vô tình xoá cả
tập nguồn.

**Response `200`** — `Claim`. **Lỗi riêng:** như `POST .../claims`, trừ hai mã về `checkKey`.

> Đổi `scope` sang `Individual` khi nhận định **đang có** nguồn AI sẽ bị
> `400 CLAIM_SOURCE_AI_NOT_ALLOWED_FOR_INDIVIDUAL` — gỡ nguồn AI trước.

## `DELETE /claims/{claimId}`

**Quyền** `ProgramManager` · `FR-FWK-01` → `204`. Nguồn và neo tiêu chuẩn của nhận định bị xoá theo.
**Lỗi riêng:** `423 FRAMEWORK_NOT_EDITABLE`.

## `PUT /claims/{claimId}/sources`

**Quyền** `ProgramManager` · `FR-FWK-02`

**Body** `{ "sources": ClaimSourceRequest[] }` — thay **cả tập**, gộp theo **trụ**: trụ đã có thì sửa, trụ
mới thì thêm, trụ không còn trong request thì xoá. Tập rỗng được phép.

**Response `200`** — `Claim`.

```json
{
  "sources": [
    { "source": "Internal", "isRequired": true,  "origin": "Manual",
      "inputHint": "Bảng đóng góp đã được GVHD xác nhận." },
    { "source": "External", "isRequired": true,  "origin": "Manual" },
    { "source": "Industry", "isRequired": false, "origin": "Derived",
      "checkKey": "commit_share" }
  ]
}
```

**Lỗi riêng:** `400 CLAIM_SOURCE_CHECK_KEY_REQUIRED` · `400 CLAIM_SOURCE_CHECK_KEY_UNKNOWN` ·
`400 CLAIM_SOURCE_AI_NOT_ALLOWED_FOR_INDIVIDUAL` · `423 FRAMEWORK_NOT_EDITABLE`.

## `PUT /claims/{claimId}/standard-refs`

**Quyền** `ProgramManager` · `FR-FWK-03`

**Body** `{ "standardRefs": [{ "standard", "reference", "note" }] }` — thay **cả tập**, gộp theo
`(standard, reference)`. `standard` ≤ 50 ✔ · `reference` ≤ 100 ✔ · `note` ≤ 500. Mỗi cặp xuất hiện một lần.

**Response `200`** — `Claim`. **Lỗi riêng:** `423 FRAMEWORK_NOT_EDITABLE`.

## `GET` · `PUT /frameworks/{id}/score-components`

**Quyền** `ProgramManager \| Lecturer` *(đọc)* · `ProgramManager` *(ghi)* · `FR-FWK-01` `[v1.1]`

`GET` trả bộ **rỗng** ở khung không phải `DefenseCommittee` chứ không trả lỗi — đọc
`allowsScoreComponents` của khung để biết có hiện tab này không.

**Body của `PUT`** `{ "components": ScoreComponentRequest[] }`:

| Field | Kiểu | Bắt buộc | Ràng buộc |
| --- | --- | --- | --- |
| `code` | `string` | ✔ | ≤ 20, duy nhất trong khung |
| `name` | `string` | ✔ | ≤ 200 |
| `description` | `string` | | ≤ 1000 |
| `maxScore` | `decimal` | ✔ | `> 0` |
| `weightPercent` | `decimal` | ✔ | `> 0` và ≤ 100; **tổng cả bộ = 100** |
| `scoreScope` | `ScoreComponentScope` | ✔ | |
| `passFloor` | `decimal` | | 0 ≤ `passFloor` ≤ `maxScore` |
| `displayOrder` | `int` | | Bỏ trống → theo thứ tự trong request |

Bộ **rỗng** được phép khi khung còn `Draft` (xoá hết để khai lại).

**Response `200`** — `ScoreComponentSet`.

**Lỗi riêng**

| HTTP | `code` | Khi nào |
| --- | --- | --- |
| `400` | `SCORE_COMPONENTS_NOT_ALLOWED` | Khung không phải `DefenseCommittee`. Kèm `milestoneType` |
| `400` | `SCORE_COMPONENT_WEIGHT_SUM_INVALID` | Tổng `weightPercent` ≠ 100. Kèm `actualSum` |
| `423` | `FRAMEWORK_NOT_EDITABLE` | |

## `GET /frameworks/{id}/publish/preflight`

**Quyền** `ProgramManager` · `FR-FWK-04` · chỉ đọc, gọi bao nhiêu lần cũng được.

**Response `200`** — `PublishPreflight`.

```json
{
  "success": true,
  "data": {
    "frameworkId": 4, "code": "SE-COMMITTEE-1.1", "version": 1,
    "milestoneType": "EligibilityCommittee", "status": "Draft",
    "canPublish": false,
    "blockers": [
      { "key": "CLAIM_MISSING_THRESHOLD", "claimCode": "C4",
        "message": "Nhận định kiểu Number phải có ngưỡng (FR-FWK-04)." }
    ]
  },
  "meta": { "traceId": "00-4bf9…", "timestamp": "2026-10-26T08:15:00Z", "pagination": null }
}
```

## `POST /frameworks/{id}/publish`

**Quyền** `ProgramManager` · `FR-FWK-04`

Không có body. **Cửa một chiều**: sau đó khung là chỉ đọc vĩnh viễn (`BR-21`), và chỉ khung `Published`
mới gán được cho một mốc. Nên hỏi xác nhận trước khi gọi.

**Response `200`** — `Framework` *(đã `Published`, kèm `publishedAt`, `publishedByName`)*.

**Lỗi riêng**

| HTTP | `code` | Khi nào | Frontend nên làm gì |
| --- | --- | --- | --- |
| `400` | `FRAMEWORK_NOT_READY_TO_PUBLISH` | Còn lý do. Kèm **`blockers`** *(cùng hình dạng với preflight)* | Hiện danh sách lý do; dùng preflight để tránh gặp lỗi này |
| `409` | `FRAMEWORK_ALREADY_PUBLISHED` | Khung không còn `Draft`. Kèm `frameworkId`, `frameworkStatus` | Tải lại khung |

## `POST /frameworks/{id}/versions`

**Quyền** `ProgramManager` · `FR-FWK-05`

**Body** *(tuỳ chọn, cả hai field tuỳ chọn)*: `name` ≤ 200 · `sourceDocument` ≤ 300. Bỏ trống thì giữ giá
trị của phiên bản nguồn.

Sao chép **sâu** mọi nhận định, nguồn, neo tiêu chuẩn và thành phần điểm; `version = max + 1`;
`status = "Draft"`; `supersedesFrameworkId` trỏ về bản nguồn. Đây là **đường duy nhất** để đổi tiêu chí
sau khi đã publish.

**Response `201`** — `FrameworkVersionCreated`, kèm header `Location`.

**Lỗi riêng:** `409 FRAMEWORK_DRAFT_VERSION_EXISTS` *(mã này đã có một phiên bản `Draft` — sửa bản đó;
kèm `frameworkCode`, `draftVersion`)*.

## `GET /framework-codes/{code}/history`

**Quyền** `ProgramManager \| Lecturer` · `FR-FWK-07` · chỉ đọc

`{code}` không phân biệt hoa thường. **Response `200`** — `FrameworkHistory`.
**Lỗi riêng:** `404 NOT_FOUND` khi mã không có phiên bản nào.

## `GET /frameworks/{id}/diff?against={otherId}`

**Quyền** `ProgramManager \| Lecturer` · `FR-FWK-07` · chỉ đọc

**Query:** `against` `int` ✔ — id của phiên bản để so.

**Response `200`** — `FrameworkDiff`.

```json
{
  "code": "SE-COMMITTEE-1.1",
  "from": { "id": 4, "version": 1, "status": "Published", "publishedAt": "2026-10-26T08:15:00Z" },
  "to":   { "id": 9, "version": 2, "status": "Draft",     "publishedAt": null },
  "addedClaims":   [{ "code": "C6", "title": "…", "valueType": "YesNo", "scope": "Team" }],
  "removedClaims": [],
  "changedClaims": [
    { "code": "B1", "title": "Hoàn thành ít nhất 75% use case đăng ký ở Report 3",
      "changes": [
        { "field": "threshold", "from": "0.75", "to": "0.8" },
        { "field": "sources.Industry.checkKey", "from": "commit_share", "to": "active_weeks" }
      ] }
  ],
  "frameworkChanges": []
}
```

**Lỗi riêng**

| HTTP | `code` | Khi nào |
| --- | --- | --- |
| `400` | `FRAMEWORK_DIFF_SAME_VERSION` | `against` trùng `id` |
| `400` | `FRAMEWORK_DIFF_CODE_MISMATCH` | Hai khung khác mã |

## `GET /frameworks/{id}/usages`

**Quyền** `ProgramManager \| Lecturer` · `FR-FWK-07` · chỉ đọc

**Response `200`** — `FrameworkUsage`.

`decisions` chỉ đếm quyết định đã **`Published`**: một quyết định còn `Draft` hay `PendingApproval` vẫn sửa
được sang khung khác, nên nó chưa là bằng chứng rằng phiên bản này *đã được dùng*. Bộ lọc đi theo
`MilestoneDecisions.FrameworkId` **chứ không qua mốc** — PM đổi được `AssessmentRounds.FrameworkId` khi mốc
còn `Draft`/`SlotRegistration`, nên đi qua mốc sẽ gán quyết định cũ cho phiên bản khung mới.

---

## TypeScript

```ts
export type MilestoneTypeWithFramework =
  | 'ScopeReview' | 'DesignReview' | 'EligibilityCommittee' | 'DefenseCommittee';
export type FrameworkStatus = 'Draft' | 'Published' | 'Archived';
export type ClaimCategory = 'Condition' | 'Criterion';
export type ClaimValueType = 'Level' | 'YesNo' | 'Number';
export type ClaimScope = 'Team' | 'Individual';
export type ClaimConsequenceScope = 'Team' | 'Student';
export type ClaimComparator = 'Gte' | 'Lte';
export type CeilingOutcome = 'Pass' | 'PassWithRevisions' | 'RetakeDefense2' | 'Redo';
export type ClaimSourcePillar = 'Internal' | 'External' | 'Industry';
export type ClaimSourceOrigin = 'Manual' | 'Derived';
export type ScoreComponentScope = 'Team' | 'Individual';

export interface FrameworkListItem {
  id: number;
  code: string;
  version: number;
  milestoneType: MilestoneTypeWithFramework;
  name: string;
  status: FrameworkStatus;
  supersedesFrameworkId: number | null;
  claimCount: number;
  scoreComponentCount: number;
  usedByRoundCount: number;
  publishedAt: string | null;
  isEditable: boolean;
  createdAt: string;
}

export interface Framework {
  id: number;
  code: string;
  version: number;
  milestoneType: MilestoneTypeWithFramework;
  name: string;
  sourceDocument: string | null;
  supersedesFrameworkId: number | null;
  passScoreThreshold: number | null;
  status: FrameworkStatus;
  publishedAt: string | null;
  publishedByUserId: number | null;
  publishedByName: string | null;
  createdByUserId: number;
  createdAt: string;
  isEditable: boolean;
  allowsClaimCeilings: boolean;
  allowsScoreComponents: boolean;
  claims: Claim[];
  scoreComponents: ScoreComponent[];
  usedByRoundCount: number;
}

export interface Claim {
  id: number;
  code: string;
  category: ClaimCategory;
  title: string;
  description: string | null;
  guidanceForTeams: string | null;
  valueType: ClaimValueType;
  /** Nhận định được ĐÁNH GIÁ ở cấp nào. */
  scope: ClaimScope;
  comparator: ClaimComparator | null;
  threshold: number | null;
  tolerance: number;
  isCritical: boolean;
  /** Mức trần ÁP LÊN AI — khác `scope`. */
  consequenceScope: ClaimConsequenceScope;
  ceilingOnNotMet: CeilingOutcome | null;
  ceilingOnNeedsRevision: CeilingOutcome | null;
  ceilingOnFail: CeilingOutcome | null;
  sortOrder: number;
  sources: ClaimSource[];
  standardRefs: ClaimStandardRef[];
}

export interface ClaimSource {
  source: ClaimSourcePillar;
  isRequired: boolean;
  origin: ClaimSourceOrigin;
  checkKey: string | null;
  passThreshold: number | null;
  failThreshold: number | null;
  inputHint: string | null;
}

export interface ClaimStandardRef {
  id: number;
  standard: string;
  reference: string;
  note: string | null;
}

export interface ScoreComponent {
  id: number;
  code: string;
  name: string;
  description: string | null;
  maxScore: number;
  weightPercent: number;
  scoreScope: ScoreComponentScope;
  passFloor: number | null;
  displayOrder: number;
}

export interface ScoreComponentSet {
  frameworkId: number;
  components: ScoreComponent[];
  totalWeightPercent: number;
  passScoreThreshold: number | null;
  isEditable: boolean;
}

export type BlockerKey =
  | 'CLAIMS_REQUIRED' | 'CLAIM_WITHOUT_SOURCE' | 'CLAIM_MISSING_COMPARATOR'
  | 'CLAIM_MISSING_THRESHOLD' | 'CLAIM_CEILING_NOT_ALLOWED' | 'CLAIM_INDIVIDUAL_WITH_AI_SOURCE'
  | 'SOURCE_CHECK_KEY_REQUIRED' | 'SOURCE_CHECK_KEY_UNKNOWN' | 'SCORE_COMPONENTS_REQUIRED'
  | 'SCORE_COMPONENTS_NOT_ALLOWED' | 'SCORE_COMPONENT_WEIGHT_SUM_INVALID';

export interface Blocker {
  key: BlockerKey;
  claimCode: string | null;
  message: string;
}

export interface PublishPreflight {
  frameworkId: number;
  code: string;
  version: number;
  milestoneType: MilestoneTypeWithFramework;
  status: FrameworkStatus;
  canPublish: boolean;
  blockers: Blocker[];
}

export interface HistoryVersion {
  id: number;
  version: number;
  milestoneType: MilestoneTypeWithFramework;
  name: string;
  status: FrameworkStatus;
  supersedesFrameworkId: number | null;
  publishedAt: string | null;
  publishedByUserId: number | null;
  publishedByName: string | null;
  claimCount: number;
  usedByRoundCount: number;
  createdAt: string;
}

export interface FrameworkHistory {
  code: string;
  versions: HistoryVersion[];
}

export interface FieldChange {
  field: string;
  from: string | null;
  to: string | null;
}

export interface FrameworkDiff {
  code: string;
  from: { id: number; version: number; status: FrameworkStatus; publishedAt: string | null };
  to: { id: number; version: number; status: FrameworkStatus; publishedAt: string | null };
  addedClaims: { code: string; title: string; valueType: ClaimValueType; scope: ClaimScope }[];
  removedClaims: { code: string; title: string; valueType: ClaimValueType; scope: ClaimScope }[];
  changedClaims: { code: string; title: string; changes: FieldChange[] }[];
  frameworkChanges: FieldChange[];
}

export interface FrameworkUsage {
  frameworkId: number;
  code: string;
  version: number;
  rounds: {
    roundId: number; termId: number; termCode: string; name: string;
    milestoneType: string; sequence: number; status: string;
  }[];
  /** Quyết định đã `Published` dựa trên phiên bản này, mới nhất trước. */
  decisions: {
    decisionId: number; roundId: number; teamId: number;
    teamProjectCode: string; frameworkVersion: number; publishedAt: string;
  }[];
  /** Luôn `false` từ 1.1.0 — rỗng nghĩa là thật sự chưa có quyết định nào. */
  decisionsNotAvailableYet: boolean;
}

export interface FrameworkVersionCreated {
  framework: Framework;
  sourceFrameworkId: number;
  copiedClaimCount: number;
  copiedSourceCount: number;
  copiedStandardRefCount: number;
  copiedScoreComponentCount: number;
}
```

---

## Việc còn mở ảnh hưởng tới giao diện

| # (SRS §5.4) | Việc | Biểu hiện trên API |
| --- | --- | --- |
| **#2** | Mức trần của `A1`, `A2` — syllabus nói `RetakeDefense2`, hướng dẫn 1.1 nói `Redo` | Bộ seed dùng `Redo`; `description` của hai nhận định ghi cảnh báo |
| **#3** | Bộ thành phần điểm của Council 1.2 | `SE-DEFENSE-1.2` **chưa được seed**; PM tự tạo qua `POST /frameworks` |
| **#4** | Ngưỡng của `R2-05`, `C4` và ngưỡng quy đổi số → mức của `TC2` | `threshold` của hai nhận định đó là `null`; preflight trả `CLAIM_MISSING_THRESHOLD` cho đúng chúng |
| **#5** | Tên `checkKey` của `C1a`, `C3` | Đang dùng `artifact.tags_present.committee11.reports` và `.demo` — **đề xuất của nhóm** |
| **#25** | `FR-FWK-03` chỉ là `Should` trong khi *standards reference register* là sản phẩm bàn giao | `PUT /claims/{id}/standard-refs` đã hiện thực đầy đủ |

## Lịch sử phiên bản

| Phiên bản | Ngày | Thay đổi | Frontend cần làm |
| --- | --- | --- | --- |
| 1.1.0 | 2026-11-20 | `GET /frameworks/{id}/usages` trả **dữ liệu thật** ở `decisions` sau khi module TRI có bảng `MilestoneDecisions`; `decisionsNotAvailableYet` nay luôn `false`. Thêm object `UsageDecision` | `SCR-19` bỏ ghi chú *"phần này chưa hiện thực"* và vẽ bảng quyết định đã dùng phiên bản này. Danh sách rỗng nay hiện câu *"chưa có quyết định nào"* |
| 1.0.0 | 2026-10-26 | Hiện thực 17 endpoint đầu tiên của module: `FR-FWK-01`…`05` và `FR-FWK-07`. `FR-FWK-06` là seeder, không có endpoint. So với `planned-endpoints.md`: thêm `PATCH /frameworks/{id}` *(sửa tên, căn cứ, ngưỡng điểm tổng của khung `Draft`)*, và lệnh sửa nhận định là `PUT /claims/{claimId}` chứ không `PATCH` *(nhận định có 15 cột, 8 trong số đó nhận `null` như một giá trị có nghĩa)* | Không — module mới |
