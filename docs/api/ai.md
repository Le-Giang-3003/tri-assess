# AI — AI Assessment Service

| | |
| --- | --- |
| Phiên bản | **1.1.0** · 2026-12-16 |
| Trạng thái | ✅ **Đã hiện thực** — 10 endpoint, `FR-AI-01`…`FR-AI-05` |
| Quy ước chung | [README.md](README.md) — envelope, lỗi dùng chung, phân trang |

AI là **tư vấn**, không phải người chấm. Nó chạy theo yêu cầu, chỉ trên bộ minh chứng đã niêm phong,
và **mọi nhận xét của nó đều do một người xác nhận hoặc bỏ qua** (`FR-AI-04`). Kết quả của nó là
một trong ba trụ của nhận định — trụ Industry — không bao giờ là kết luận.

**Ba điều quyết định hình dạng của mọi endpoint ở đây:**

1. **GVHD và hội đồng chịu hai luật khác nhau.** Cả hai đều bấm chạy được bất cứ lúc nào sau niêm
   phong, nhưng **thành viên hội đồng chỉ thấy `status`** cho tới khi lượt của nhóm khoá đánh giá
   (`BR-31`); GVHD đọc kết quả ngay, vì trụ Internal của họ đã đóng ở lúc niêm phong (`BR-40`).
   Hai endpoint kết quả trả `403 FORBIDDEN_BEFORE_JUDGMENT_LOCK` cho hội đồng trước mốc đó.
2. **Một lần chạy lỗi KHÔNG phải lỗi HTTP.** Run về `Failed` kèm `error`, quan sát Industry thành
   *thiếu bằng chứng*, và nhận định vẫn được đối chiếu bằng các nguồn còn lại (`BR-34`,
   `MSG-AI-01`). Không endpoint nào ở đây trả `503`. Frontend hiện nhãn *"thiếu bằng chứng"* kèm
   `error`, **không** hiện như một lỗi hệ thống.
3. **AI đánh giá SẢN PHẨM, không đánh giá người** (`BR-22`). Mọi nhận định có nguồn AI đều là nhận
   định cấp nhóm; email và mã sinh viên bị bỏ khỏi prompt trước khi gửi (`NFR-26`).

`FR-AI-02` và `FR-AI-03` phần **thực thi không có endpoint**: chúng chạy trong hàng đợi nền sau khi
`POST /submissions/{id}/ai-runs` trả `202`. Ở đây chỉ có đường kích hoạt và các đường đọc.

## Tóm tắt

| Method | Path | Quyền | Việc | Response | Màn hình |
| --- | --- | --- | --- | --- | --- |
| `POST` | `/submissions/{id}/ai-runs` | `Lecturer` `+supervisor(team)` \| `+council(session)` | Kích hoạt một lần chạy | `202` `AiRun` | `SCR-37` |
| `GET` | `/submissions/{id}/ai-runs` | như trên | Các lần chạy, mới nhất trước | `200` `AiRun[]` | `SCR-37` |
| `GET` | `/ai-runs/{id}` | như trên | Trạng thái một lần chạy | `200` `AiRun` | `SCR-37` |
| `GET` | `/ai-runs/{id}/claim-results` | `+supervisor(team)` \| `+council(session) +judgment-locked` | Kết quả nhận định | `200` `AiClaimResult[]` | `SCR-37` |
| `GET` | `/ai-runs/{id}/process` | như `claim-results` | "AI đã làm gì": dữ liệu đã gửi, kiểm được hỏi / bị bỏ, code từng use case | `200` `AiRunProcess` | `SCR-37` |
| `GET` | `/ai-runs/{id}/findings` | như trên | Nhận xét, nặng trước | `200` `AiFinding[]` | `SCR-37` |
| `POST` | `/ai-findings/{id}/confirm` | như trên | Xác nhận một nhận xét | `200` `AiFinding` | `SCR-37` |
| `POST` | `/ai-findings/{id}/dismiss` | như trên | Bỏ qua một nhận xét | `200` `AiFinding` | `SCR-37` |
| `GET` | `/terms/{id}/ai-settings` | `Admin` | Cấu hình AI của kỳ | `200` `TermAiSettings` | `SCR-06` |
| `PUT` | `/terms/{id}/ai-settings` | `Admin` | Bật / tắt AI cho kỳ | `200` `TermAiSettings` | `SCR-06` |

**Ký hiệu quyền**: `+supervisor(team)` = phải là GVHD của nhóm · `+council(session)` = phải ở hội
đồng của lượt chấm nhóm đó · `+judgment-locked` = lượt đó đã khoá đánh giá (`BR-31`).

## Giá trị enum

| Enum | Giá trị |
| --- | --- |
| `AiRun.status` | `Queued` · `Running` · `Succeeded` · `Failed` |
| `AiFinding.findingType` | `DocCodeInconsistency` · `Risk` · `Recommendation` |
| `AiFinding.severity` | `Low` · `Medium` · `High` |
| `AiFinding.status` | `Open` · `Confirmed` · `Dismissed` |
| `AiClaimResult.valueType` | `Level` · `YesNo` · `Number` |
| `AiClaimResult.level` | `Pass` · `NeedsRevision` · `Fail` |

## Object

### `AiRun`

**DTO này an toàn với `BR-31`**: nó không mang kết quả nhận định hay nhận xét nào, nên cùng một
hình dạng trả được cho cả GVHD lẫn thành viên hội đồng trước khi khoá đánh giá.

| Field | Kiểu | Null | Ý nghĩa |
| --- | --- | --- | --- |
| `id` | `number` | | Khoá lần chạy — dùng cho ba endpoint đọc kết quả |
| `submissionId` | `number` | | Bộ minh chứng đã niêm phong mà lần chạy đọc |
| `teamId` | `number` | | Nhóm |
| `roundId` | `number` | | Mốc — đơn vị của hạn mức token (`NFR-27`) |
| `commitSha` | `string` | ✓ | Commit mà lần chạy đã đọc; `null` khi nhóm chưa khai repository |
| `model` | `string` | | Tên model của nhà cung cấp |
| `promptVersion` | `string` | | Phiên bản bộ prompt |
| `status` | `string` | | Xem enum. Frontend poll `GET /ai-runs/{id}` khi còn `Queued`/`Running` |
| `triggeredByUserId` | `number` | | Người bấm chạy |
| `startedAt` | `string` | | ISO 8601 UTC |
| `completedAt` | `string` | ✓ | `null` khi chưa xong |
| `promptTokens` | `number` | ✓ | Token đầu vào đã dùng |
| `completionTokens` | `number` | ✓ | Token đầu ra đã dùng |
| `estimatedCostUsd` | `number` | ✓ | Chi phí ước tính, USD. Chỉ để hiện, không chặn gì |
| `error` | `string` | ✓ | Lý do `Failed`. **Hiện như nhãn "thiếu bằng chứng", không như lỗi** (`BR-34`) |
| `reused` | `boolean` | | `true` khi request được đáp bằng một lần chạy ĐÃ CÓ. Hiện *"dùng lại kết quả trước"* để người dùng không bấm tiếp |
| `claimResultCount` | `number` | | Số nhận định có kết quả; luôn `0` khi chưa xong |
| `findingCount` | `number` | | Số nhận xét; luôn `0` khi chưa xong |

### `AiClaimResult`

| Field | Kiểu | Null | Ý nghĩa |
| --- | --- | --- | --- |
| `id` | `number` | | |
| `runId` | `number` | | |
| `claimDefinitionId` | `number` | | |
| `claimCode` | `string` | | Mã nhận định, ví dụ `B1` |
| `claimTitle` | `string` | | Nội dung nhận định |
| `valueType` | `string` | | Xem enum — quyết định đọc `level`, `yesNo` hay `number` |
| `value` | `number` | ✓ | Giá trị trên thang chung. Frontend thường **không** hiện field này |
| `level` | `string` | ✓ | Chỉ với `valueType = Level` |
| `yesNo` | `boolean` | ✓ | Chỉ với `valueType = YesNo` |
| `number` | `number` | ✓ | Chỉ với `valueType = Number` |
| `confidence` | `number` | ✓ | 0–1. **Chỉ để sắp thứ tự soi**, không phải trọng số của kết quả |
| `rationale` | `string` | ✓ | Lý do, viết cho người đọc |
| `evidenceLocations` | `string[]` | | **Luôn có ít nhất một phần tử** (`FR-AI-02`). Mỗi phần tử là một chỗ để mở |
| `isAiGenerated` | `boolean` | | Luôn `true` — nhãn bắt buộc của `NFR-15`. Frontend **phải** hiện nhãn này |

### `AiFinding`

| Field | Kiểu | Null | Ý nghĩa |
| --- | --- | --- | --- |
| `id` | `number` | | |
| `runId` | `number` | | |
| `sequence` | `number` | | Thứ tự trong lần chạy, ≥ 1 |
| `claimDefinitionId` | `number` | ✓ | `null` khi nhận xét nói về cả hồ sơ |
| `claimCode` | `string` | ✓ | Mã nhận định liên quan |
| `findingType` | `string` | | Xem enum |
| `severity` | `string` | | Xem enum. Danh sách đã sắp **nặng trước** |
| `title` | `string` | | |
| `detail` | `string` | | |
| `evidenceLocations` | `string[]` | | Vị trí minh chứng |
| `status` | `string` | | Xem enum. `Open` = còn nút *Xác nhận* / *Bỏ qua* |
| `reviewedByUserId` | `number` | ✓ | |
| `reviewedAt` | `string` | ✓ | ISO 8601 UTC |
| `reviewNote` | `string` | ✓ | Ghi chú của người xét — **tuỳ chọn ở cả hai hướng** |
| `isAiGenerated` | `boolean` | | Luôn `true` (`NFR-15`) |

### `TermAiSettings`

| Field | Kiểu | Null | Ý nghĩa |
| --- | --- | --- | --- |
| `termId` | `number` | | |
| `termCode` | `string` | | |
| `aiEnabled` | `boolean` | | Công tắc AI của kỳ (`FR-AI-05`) |
| `model` | `string` | ✓ | `null` khi hệ thống chưa nối nhà cung cấp |
| `promptVersion` | `string` | | |
| `roundTokenBudget` | `number` | | Hạn mức token của một mốc (`NFR-27`) |
| `providerConfigured` | `boolean` | | `false` = người vận hành chưa khai khoá. Hiện cảnh báo cho Admin |
| `dataSentToProvider` | `string[]` | | Loại dữ liệu **được** gửi — `FR-AI-05` yêu cầu hiện danh sách này |
| `dataNeverSent` | `string[]` | | Loại dữ liệu **không bao giờ** gửi (`NFR-26`). Hiện cạnh công tắc |

## `POST /submissions/{id}/ai-runs`

**Quyền** `Lecturer` + (`+supervisor(team)` hoặc `+council(session)`) · `FR-AI-01`

**Body** *(tuỳ chọn — bỏ trống cũng được)*

| Field | Kiểu | Bắt buộc | Ràng buộc |
| --- | --- | --- | --- |
| `forceRerun` | `boolean` | | Mặc định `false`. `true` = chạy mới dù đã có lần chạy dùng lại được |

**Response `202`** — `AiRun`

Một lần chạy `Succeeded` **cùng model và cùng `promptVersion`** được **dùng lại** (`reused = true`,
HTTP vẫn `202`) trừ khi gửi `forceRerun`. Chạy thật thì `status = Queued` và frontend poll
`GET /ai-runs/{id}`.

```json
{
  "id": 41,
  "submissionId": 128,
  "teamId": 12,
  "roundId": 3,
  "commitSha": "a1b2c3d4e5f60718293a4b5c6d7e8f9012345678",
  "model": "claude-sonnet-5-5",
  "promptVersion": "v1",
  "status": "Queued",
  "triggeredByUserId": 77,
  "startedAt": "2026-11-20T08:15:00Z",
  "completedAt": null,
  "promptTokens": null,
  "completionTokens": null,
  "estimatedCostUsd": null,
  "error": null,
  "reused": false,
  "claimResultCount": 0,
  "findingCount": 0
}
```

**Lỗi riêng**

| HTTP | `code` | Khi nào | Frontend nên làm gì |
| --- | --- | --- | --- |
| 409 | `AI_DISABLED_FOR_TERM` | Admin đã tắt AI cho kỳ (`FR-AI-05`) | Nói rõ AI đang tắt và quan sát Industry sẽ là *thiếu bằng chứng* — **không** phải lỗi của nhóm. Khoá nút chạy |
| 409 | `AI_PROVIDER_NOT_CONFIGURED` | Hệ thống chưa khai khoá nhà cung cấp | Nói đây là việc của người vận hành. Khoá nút chạy |
| 409 | `AI_SUBMISSION_NOT_SEALED` | Bộ minh chứng chưa niêm phong (`BR-14`); `extensions.submissionStatus` | Khoá nút chạy tới khi niêm phong; hiện trạng thái hiện tại |
| 409 | `AI_RUN_IN_PROGRESS` | Đã có lần chạy `Queued`/`Running`; `extensions.runId`, `runStatus` | Chuyển người dùng sang theo dõi lần chạy đó |
| 409 | `AI_BUDGET_EXCEEDED` | Mốc hết hạn mức token (`NFR-27`); `extensions.usedTokens`, `budgetTokens` | Hiện số đã dùng trên hạn mức; khoá nút chạy |
| 409 | `AI_NO_CHECKS_IN_FRAMEWORK` | Khung của mốc không khai nhận định nào có nguồn `ai.*` | Ẩn hẳn nút chạy ở mốc đó — đây **không** phải lỗi dữ liệu |

## `GET /submissions/{id}/ai-runs`

**Quyền** như trên · `FR-AI-01` · *không phân trang*

Trả mảng `AiRun`, mới nhất trước. **Thành viên hội đồng đọc được trước khi khoá đánh giá**: danh
sách chỉ mang trạng thái, và họ cần biết kết quả đã sẵn sàng chưa khi buổi bắt đầu.

## `GET /ai-runs/{id}`

**Quyền** như trên · `FR-AI-01`

Trả `AiRun`. Đây là đường frontend **poll** sau khi nhận `202`; dừng poll khi `status` là
`Succeeded` hoặc `Failed`.

## `GET /ai-runs/{id}/claim-results`

**Quyền** `+supervisor(team)` \| `+council(session) +judgment-locked` · `FR-AI-02` · *không phân trang*

Trả mảng `AiClaimResult`, sắp theo thứ tự nhận định của khung. Lần chạy chưa xong thì trả **mảng
rỗng**, không phải lỗi.

**Lỗi riêng**

| HTTP | `code` | Khi nào | Frontend nên làm gì |
| --- | --- | --- | --- |
| 403 | `FORBIDDEN_BEFORE_JUDGMENT_LOCK` | Người gọi ở hội đồng và lượt chưa khoá đánh giá (`BR-31`) | Hiện *"kết quả AI mở sau khi khoá đánh giá"*. **Không** hiện như lỗi quyền |

## `GET /ai-runs/{id}/process`

**Quyền** như `claim-results` · `FR-AI-05` · *không phân trang*

Trả lời đúng câu hỏi *"AI đã đọc gì và kết luận thế nào"* mà người xét hay hỏi. **Bị `BR-31` che** như
`claim-results`: nó tiết lộ kết luận của AI về từng use case, nên thành viên hội đồng nhận
`403 FORBIDDEN_BEFORE_JUDGMENT_LOCK` cho tới khi lượt của nhóm khoá đánh giá.

**Chỉ trả mã và cờ** — không có nội dung tài liệu hay đường dẫn file code. Frontend tự dịch `reason`
sang lời. Lần chạy tạo trước `1.1.0` không có các field mới, nên `documents`, `askedChecks`,
`droppedChecks` rỗng; `useCases` vẫn đọc được vì lấy từ dữ liệu của REG.

```json
{
  "runId": 41,
  "status": "Succeeded",
  "promptVersion": "v1",
  "codeFileCount": 142,
  "useCaseCount": 20,
  "documents": [
    { "type": "Report3", "contentRead": true },
    { "type": "SlideDeck", "contentRead": false }
  ],
  "askedChecks": [
    { "claimCode": "B1", "skipped": false },
    { "claimCode": "TC3", "skipped": true }
  ],
  "droppedChecks": [
    { "claimCode": "TC4", "reason": "NO_CODE_INVENTORY" }
  ],
  "useCases": [
    { "code": "UC-01", "name": "Đăng ký tài khoản", "codeEvidence": "Found", "judgedByThisRun": true },
    { "code": "UC-02", "name": "Đăng nhập", "codeEvidence": "NotFound", "judgedByThisRun": true },
    { "code": "UC-03", "name": "Đăng xuất", "codeEvidence": "Unknown", "judgedByThisRun": false }
  ]
}
```

| Field | Ý nghĩa cho frontend |
| --- | --- |
| `documents[].contentRead` | `false` → AI **không** đọc nội dung tài liệu đó (định dạng chưa hỗ trợ, file hỏng, hoặc chạm trần ký tự). Hiện rõ để không ai tưởng AI đã đọc |
| `askedChecks[].skipped` | `true` → model được hỏi nhưng **không kết luận có căn cứ** nên kiểm đó là *thiếu bằng chứng* (`BR-34`) |
| `droppedChecks[].reason` | `NO_CODE_INVENTORY` (chưa khai hoặc chưa đồng bộ repo) · `NO_USE_CASES` · `NO_DOCUMENT_TEXT`. Kiểm này **không được hỏi** — hỏi một câu không thể trả lời chỉ mời model bịa |
| `useCases[].codeEvidence` | `Found` chỉ khi AI dẫn được một file có thật; `Unknown` khác `NotFound` — `Unknown` là *chưa đủ căn cứ*, không phải *không có code* |
| `useCases[].judgedByThisRun` | `false` → trạng thái này là kết quả của một lần chạy KHÁC (lần chạy này không kết luận về use case đó) |

**Lỗi riêng** — giống `claim-results`.

## `GET /ai-runs/{id}/findings`

**Quyền** như `claim-results` · `FR-AI-03` · *không phân trang*

**Query**

| Field | Kiểu | Bắt buộc | Ràng buộc |
| --- | --- | --- | --- |
| `status` | `string` | | Lọc theo `Open` · `Confirmed` · `Dismissed`; bỏ trống = mọi trạng thái |

Trả mảng `AiFinding`, **nặng trước** rồi tới thứ tự gốc.

```json
{
  "id": 310,
  "runId": 41,
  "sequence": 1,
  "claimDefinitionId": 88,
  "claimCode": "B1",
  "findingType": "DocCodeInconsistency",
  "severity": "High",
  "title": "UC-07 không có code tương ứng",
  "detail": "Report 3 khai UC-07 Quản lý phiếu nhập, nhưng danh sách đường dẫn không có module nào khớp.",
  "evidenceLocations": ["Report3_SRS.docx §3.2.7", "src/Modules/"],
  "status": "Open",
  "reviewedByUserId": null,
  "reviewedAt": null,
  "reviewNote": null,
  "isAiGenerated": true
}
```

**Lỗi riêng** — giống `claim-results`.

## `POST /ai-findings/{id}/confirm` · `POST /ai-findings/{id}/dismiss`

**Quyền** `+supervisor(team)` \| `+council(session) +judgment-locked` · `FR-AI-04`

**Body** *(tuỳ chọn)*

| Field | Kiểu | Bắt buộc | Ràng buộc |
| --- | --- | --- | --- |
| `note` | `string` | | ≤ 2000 ký tự. **Không bắt buộc ở cả hai hướng** |

**Response `200`** — `AiFinding` đã đổi trạng thái.

Ghi chú không bắt buộc là có chủ ý: bỏ qua một nhận xét tư vấn không hạ kết luận của ai, nên bắt
ghi chú mỗi lần sẽ làm người dùng bỏ hẳn việc xét — và số đo của `NFR-22` mất dữ liệu.

**Lỗi riêng**

| HTTP | `code` | Khi nào | Frontend nên làm gì |
| --- | --- | --- | --- |
| 409 | `AI_FINDING_ALREADY_REVIEWED` | Nhận xét đã `Confirmed`/`Dismissed`; `extensions.findingStatus`, `reviewedAt` | Nạp lại danh sách; ẩn hai nút của dòng đó. **Một lần đã xét thì không xét lại** |
| 403 | `FORBIDDEN_BEFORE_JUDGMENT_LOCK` | Hội đồng xét trước khi khoá đánh giá (`BR-31`) | Khoá hai nút tới khi khoá đánh giá |

## `GET /terms/{id}/ai-settings` · `PUT /terms/{id}/ai-settings`

**Quyền** `Admin` · `FR-AI-05`

Chỉ `Admin`, khác với mọi cấu hình học vụ khác (thuộc Program Manager): bật AI là quyết định về
việc **gửi dữ liệu của sinh viên ra một dịch vụ ngoài**, không phải một tham số học vụ.

**Body của `PUT`**

| Field | Kiểu | Bắt buộc | Ràng buộc |
| --- | --- | --- | --- |
| `aiEnabled` | `boolean` | ✓ | |

**Response `200`** — `TermAiSettings`

```json
{
  "termId": 2,
  "termCode": "FA26",
  "aiEnabled": true,
  "model": "claude-sonnet-5-5",
  "promptVersion": "v1",
  "roundTokenBudget": 2000000,
  "providerConfigured": true,
  "dataSentToProvider": [
    "Mã và nội dung nhận định của khung đánh giá",
    "Tag và tên file của tài liệu đã niêm phong",
    "Danh sách đường dẫn file trong repository của nhóm",
    "Mã, tên và số transaction của use case đã đăng ký"
  ],
  "dataNeverSent": [
    "Email của sinh viên và giảng viên",
    "Mã sinh viên",
    "Điểm OGA và điểm bảo vệ",
    "Đánh giá của giảng viên hướng dẫn và của hội đồng",
    "Bảng tỉ lệ đóng góp của từng thành viên"
  ]
}
```

**Tắt AI không xoá gì**: các lần chạy đã có vẫn đọc được, vì chúng là bằng chứng của một đợt chấm
đã xảy ra. Hệ quả là quan sát Industry do AI cung cấp thành *thiếu bằng chứng* ở những lần tính sau
(`BR-34`).

## TypeScript

```ts
export type AiRunStatus = 'Queued' | 'Running' | 'Succeeded' | 'Failed';
export type AiFindingType = 'DocCodeInconsistency' | 'Risk' | 'Recommendation';
export type AiFindingSeverity = 'Low' | 'Medium' | 'High';
export type AiFindingStatus = 'Open' | 'Confirmed' | 'Dismissed';
export type ClaimValueType = 'Level' | 'YesNo' | 'Number';
export type ClaimLevel = 'Pass' | 'NeedsRevision' | 'Fail';

export interface AiRun {
  id: number;
  submissionId: number;
  teamId: number;
  roundId: number;
  commitSha: string | null;
  model: string;
  promptVersion: string;
  status: AiRunStatus;
  triggeredByUserId: number;
  startedAt: string;
  completedAt: string | null;
  promptTokens: number | null;
  completionTokens: number | null;
  estimatedCostUsd: number | null;
  /** Lý do `Failed` — hiện như nhãn "thiếu bằng chứng" (BR-34), không như lỗi. */
  error: string | null;
  /** `true` khi request được đáp bằng một lần chạy đã có. */
  reused: boolean;
  claimResultCount: number;
  findingCount: number;
}

export interface AiRunProcess {
  runId: number;
  status: AiRunStatus;
  promptVersion: string;
  codeFileCount: number;
  useCaseCount: number;
  documents: { type: string; contentRead: boolean }[];
  askedChecks: { claimCode: string; skipped: boolean }[];
  droppedChecks: { claimCode: string; reason: 'NO_CODE_INVENTORY' | 'NO_USE_CASES' | 'NO_DOCUMENT_TEXT' }[];
  useCases: {
    code: string;
    name: string;
    codeEvidence: 'Found' | 'NotFound' | 'Unknown';
    judgedByThisRun: boolean;
  }[];
}

export interface AiClaimResult {
  id: number;
  runId: number;
  claimDefinitionId: number;
  claimCode: string;
  claimTitle: string;
  valueType: ClaimValueType;
  value: number | null;
  level: ClaimLevel | null;
  yesNo: boolean | null;
  number: number | null;
  /** 0–1. Chỉ để sắp thứ tự soi, KHÔNG phải trọng số của kết quả. */
  confidence: number | null;
  rationale: string | null;
  /** Luôn có ít nhất một phần tử (FR-AI-02). */
  evidenceLocations: string[];
  /** Luôn true — nhãn bắt buộc của NFR-15. */
  isAiGenerated: boolean;
}

export interface AiFinding {
  id: number;
  runId: number;
  sequence: number;
  claimDefinitionId: number | null;
  claimCode: string | null;
  findingType: AiFindingType;
  severity: AiFindingSeverity;
  title: string;
  detail: string;
  evidenceLocations: string[];
  status: AiFindingStatus;
  reviewedByUserId: number | null;
  reviewedAt: string | null;
  reviewNote: string | null;
  isAiGenerated: boolean;
}

export interface TermAiSettings {
  termId: number;
  termCode: string;
  aiEnabled: boolean;
  model: string | null;
  promptVersion: string;
  roundTokenBudget: number;
  providerConfigured: boolean;
  dataSentToProvider: string[];
  dataNeverSent: string[];
}

export interface TriggerAiRunRequest {
  forceRerun?: boolean;
}

export interface ReviewAiFindingRequest {
  note?: string | null;
}

export interface UpdateTermAiSettingsRequest {
  aiEnabled: boolean;
}
```

## Lịch sử phiên bản

| Phiên bản | Ngày | Thay đổi | Frontend cần làm |
| --- | --- | --- | --- |
| 1.1.0 | 2026-12-16 | Thêm `GET /ai-runs/{id}/process`; không đổi endpoint cũ | Thêm khối "AI đã làm gì" vào `SCR-37`: tài liệu nào đọc được, kiểm nào bị bỏ và vì sao, code từng use case. Gọi endpoint này **cùng lúc** `claim-results` và xử lý `403 FORBIDDEN_BEFORE_JUDGMENT_LOCK` giống nhau |
| 1.0.0 | 2026-11-20 | Hiện thực 9 endpoint của `FR-AI-01`…`FR-AI-05` | Dựng mới `SCR-37`; hiện nhãn `isAiGenerated` ở mọi nội dung AI (`NFR-15`); hiện `error` như nhãn *thiếu bằng chứng*, không như lỗi (`BR-34`) |
