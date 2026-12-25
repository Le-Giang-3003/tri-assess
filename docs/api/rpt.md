# RPT — Báo cáo

| | |
| --- | --- |
| Phiên bản | **1.1.0** · 2026-12-25 |
| Trạng thái | ✅ Đã hiện thực — 13 mục / 14 action, `FR-RPT-01`…`05` |
| Quy ước chung | [README.md](README.md) — envelope, lỗi dùng chung, phân trang |

Module cuối của hệ thống: nó **chỉ đọc** dữ liệu mà 11 module kia đã sinh ra, trừ một bảng của riêng nó
(thông báo trong ứng dụng). Ba nhóm người dùng, ba mức quyền khác nhau:

- **Program Manager** — bảng tiến độ của một mốc (`FR-RPT-01`) và hai lần xuất file (`FR-RPT-02`, `FR-RPT-05`).
- **Sinh viên** — kết quả đã công bố của chính mình (`FR-RPT-03`).
- **Mọi vai đã đăng nhập** — thông báo trong ứng dụng của chính mình (`FR-RPT-04`).

**Hai quy tắc của cả module, đọc trước khi dựng màn hình:**

| Quy tắc | Nghĩa với frontend |
| --- | --- |
| `BR-23` | Sinh viên **không thấy gì** trước khi quyết định được công bố. `GET /me/results` trả **mảng rỗng** khi quyết định còn `Draft`, `PendingApproval` hoặc **cả `Approved`** — "hội đồng đã ký" vẫn chưa phải "đã công bố" |
| Phạm vi theo phân công | Mọi màn hình của module chỉ thấy dữ liệu trong phạm vi của người gọi. Với `/me/*` thì phạm vi là **chính người đó**, không có tham số nào mở rộng được nó |

**Hai lần xuất file đều bất đồng bộ.** Luồng luôn là ba bước: `POST` nhận `202` kèm `id` → poll
`GET /{id}` tới khi `status` là `Succeeded` → `GET /{id}/file` để tải. Đừng gọi `/file` ngay sau `POST`:
nó trả `409 REPORT_NOT_READY`.

## Tóm tắt

| Method | Path | Quyền | Việc | Response | Màn hình |
| --- | --- | --- | --- | --- | --- |
| `GET` | `/rounds/{id}/progress` | `ProgramManager` | Bảng tiến độ của một mốc | `200` `RoundProgress` | `SCR-27` |
| `POST` | `/reports/round-summary` | `ProgramManager` | Yêu cầu xuất tổng hợp mốc | `202` `ReportJob` | `SCR-27` |
| `GET` | `/reports/round-summary` | `ProgramManager` | Các lần xuất đã yêu cầu | `200` `ReportJob[]` | `SCR-27` |
| `GET` | `/reports/round-summary/{id}` | `ProgramManager` | Trạng thái một lần xuất | `200` `ReportJob` | `SCR-27` |
| `GET` | `/reports/round-summary/{id}/file` | `ProgramManager` | Tải file | `200` file | `SCR-27` |
| `POST` | `/reports/research-dataset` | `ProgramManager` | Yêu cầu xuất bộ dữ liệu nghiên cứu | `202` `ReportJob` | `SCR-27` |
| `GET` | `/reports/research-dataset` | `ProgramManager` | Các lần xuất đã yêu cầu | `200` `ReportJob[]` | `SCR-27` |
| `GET` | `/reports/research-dataset/{id}` | `ProgramManager` | Trạng thái một lần xuất | `200` `ReportJob` | `SCR-27` |
| `GET` | `/reports/research-dataset/{id}/file` | `ProgramManager` | Tải file | `200` file | `SCR-27` |
| `GET` | `/me/results` | `Student` +self | Kết quả đã công bố của chính mình | `200` `MyResult[]` | `SCR-03` |
| `GET` | `/me/notifications` | `any` +self | Thông báo của chính mình | `200` `Notification[]` | mọi màn |
| `GET` | `/me/notifications/unread-count` | `any` +self | Số chưa đọc, cho chuông | `200` `UnreadCount` | mọi màn |
| `POST` | `/me/notifications/{id}/read` · `/read-all` | `any` +self | Đánh dấu đã đọc | `200` | mọi màn |

> Dòng cuối gộp **hai** action cùng chia một hợp đồng (`{id}/read` và `read-all`), nên bảng này có 13 mục
> trong khi code có 14 action. Hai cách đếm đều đúng — xem `AGENTS.md` §6.

## Giá trị enum

| Enum | Giá trị |
| --- | --- |
| `ReportJob.status` | `Queued` · `Running` · `Succeeded` · `Failed` |
| `ReportJob.format` | `Xlsx` (mặc định) · `Csv` |
| `ReportJob.reportType` | `RoundSummary` · `ResearchDataset` |
| `Notification.type` | `RegistrationOpened` · `SchedulePublished` · `LockAtApproaching` · `SubmissionSealed` · `DecisionPublished` · `ActionItemDue` · `RevisionFollowUp` · `SessionCancelled` · `SessionRescheduled` · `CouncilMemberReplaced` · `CarriedOverToCouncil2` · `EarlyWarning` *(điều kiện cá nhân mới không đạt, `FR-OBS-09` — xem [obs.md](obs.md); và hai lúc ở bảng dưới)* |
| kết luận (`outcome`) | `Pass` · `PassWithRevisions` · `RetakeDefense2` · `Redo` — thứ tự này là thứ tự **mức trần**, tốt → xấu |
| `MyClaimResult.verdict` | `Met` · `NeedsRevision` · `NotMet` |
| `MyActionItem.status` | `Open` · `Submitted` · `Verified` · `Rejected` |
| `MyActionItem.priority` | `Mandatory` · `Recommended` — chỉ `Mandatory` ảnh hưởng kết quả theo dõi |
| `agreementStatus` | `Pending` · `SingleSource` · `Consistent` · `Conflict` · `Resolved` |

**Khi nào thông báo theo thời gian được gửi.** Một job quét mỗi 15 phút (cảnh báo sớm: mỗi 6 giờ), ngưỡng ở
section `Reminders` của `appsettings.json`. Mỗi người nhận mỗi thông báo đúng một lần.

| `type` | Gửi khi | Người nhận |
| --- | --- | --- |
| `RegistrationOpened` | Mốc đang ở `SlotRegistration` | Thành viên các nhóm `Active` của kỳ, mọi giảng viên |
| `LockAtApproaching` | Còn dưới 24 giờ tới `LockAt`; lượt bị dời thì nhắc lại với hạn mới | Nhóm, GVHD |
| `SubmissionSealed` | Bộ minh chứng vừa niêm phong | Nhóm, GVHD |
| `ActionItemDue` | Mục `Open` / `Rejected` của quyết định đã công bố còn dưới 24 giờ tới hạn | Nhóm |
| `EarlyWarning` | Còn dưới 7 ngày tới `LockAt` và nhóm chạm ít nhất một cảnh báo của `FR-ANL-04` | Nhóm, GVHD — hội đồng không nhận (`BR-31`) |
| `EarlyWarning` | Quyết định đã gửi duyệt quá `decisionPublishHours` mà chưa công bố (`BR-29`), kèm email | Program Manager |

## Object

### `RoundProgress`

Sáu nhóm số của `SCR-27`, trả **cùng một lúc** trong một response — chúng được vẽ cạnh nhau, và sáu lần gọi
sẽ cho một ảnh ghép từ sáu thời điểm khác nhau.

| Field | Kiểu | Null | Ý nghĩa |
| --- | --- | --- | --- |
| `roundId` | `number` | — | |
| `roundName` | `string` | — | |
| `roundStatus` | `string` | — | Trạng thái vòng đời mốc |
| `outcomeMode` | `string` | — | `Claims` hoặc `ScoreMatrix` |
| `totalTeams` | `number` | — | **Mẫu số của mọi tỉ lệ**: số nhóm không bị treo của kỳ. Đừng tự tính mẫu số từ nguồn khác |
| `slots` | `SlotProgress` | — | |
| `submissions` | `SubmissionProgress` | — | |
| `observations` | `ObservationProgress` | — | |
| `conflicts` | `ConflictProgress` | — | |
| `decisions` | `DecisionProgress` | — | |
| `outcomes` | `OutcomeCount[]` | — | Luôn **đủ 4 mức** kể cả mức 0 nhóm, theo thứ tự mức trần |
| `generatedAt` | `string` | — | ISO-8601 UTC |

**`SlotProgress`**

| Field | Kiểu | Ý nghĩa |
| --- | --- | --- |
| `councilSlots` | `number` | Số slot hội đồng đã mở |
| `teamsScheduled` | `number` | Số nhóm đã có một lượt chưa bị huỷ |
| `teamsUnscheduled` | `number` | **Việc còn phải làm** — hiện nó nổi bật nhất trên màn hình |
| `sessionsScheduled` · `sessionsInProgress` · `sessionsCompleted` · `sessionsCancelled` | `number` | Số lượt theo trạng thái |

**`SubmissionProgress`** — `draft`, `finalized`, `sealed`, `missing` (số nhóm chưa có bộ minh chứng nào).

**`ObservationProgress`** — `internal`, `industry`, `external`, `total`. Tách theo trụ vì một `total` lớn có
thể che việc một trụ hoàn toàn trống, và đó đúng là tình huống thuật toán sẽ trả `SingleSource`.

**`ConflictProgress`** — `pending`, `singleSource`, `consistent`, `conflict`, `resolved`,
`insufficientEvidence`. `insufficientEvidence` là **một chiều độc lập**, không phải một trạng thái: một
nhận định vừa `SingleSource` vừa thiếu bằng chứng sẽ được đếm ở cả hai (`BR-34`).

**`DecisionProgress`** — `draft`, `pendingApproval`, `approved`, `published`, `missing`, `publishedLate`,
`openMandatoryActionItems`.

**`OutcomeCount`** — `{ outcome, teams }`. Chỉ tính quyết định đã `Published`.

### `ReportJob`

| Field | Kiểu | Null | Ý nghĩa |
| --- | --- | --- | --- |
| `id` | `number` | — | Dùng để poll và tải |
| `reportType` | `string` | — | `RoundSummary` hoặc `ResearchDataset` |
| `status` | `string` | — | Poll tới khi `Succeeded` |
| `format` | `string` | — | `Xlsx` hoặc `Csv` |
| `parameters` | `string` | ✓ | JSON phạm vi đã chọn, nguyên văn — hiện lại cho người dùng biết họ đã xuất gì |
| `roundId` | `number` | ✓ | |
| `fileName` | `string` | ✓ | **Chỉ có khi `Succeeded`** |
| `errorMessage` | `string` | ✓ | **Chỉ có khi `Failed`** — hiện nó để PM biết vì sao phải xuất lại |
| `generatedByUserId` | `number` | ✓ | |
| `createdAt` | `string` | — | |
| `completedAt` | `string` | ✓ | |

### `MyResult`

| Field | Kiểu | Null | Ý nghĩa |
| --- | --- | --- | --- |
| `roundId` · `roundName` · `milestoneType` | | — | Mốc của kết quả |
| `outcomeMode` | `string` | — | `ScoreMatrix` thì `scoreComponents` có dữ liệu, `Claims` thì rỗng |
| `teamId` · `projectCode` | | — | |
| `frameworkCode` · `frameworkVersion` | | — | Phiên bản khung đã dùng — hiện nó để một kết quả cũ vẫn giải thích được |
| `teamOutcome` | `string` | ✓ | Kết luận của **cả nhóm** |
| `teamOutcomeNote` | `string` | ✓ | |
| `myOutcome` | `MyStudentOutcome` | ✓ | Kết luận của **chính người gọi**. `null` khi mốc không kết luận theo cá nhân |
| `revisionDueAt` | `string` | ✓ | Hạn sửa — luôn có khi kết luận là `PassWithRevisions` |
| `followUpResult` | `string` | ✓ | `Completed` hoặc `Failed`, chỉ có sau khi job theo dõi đã chạy |
| `publishedAt` | `string` | — | |
| `claimResults` | `MyClaimResult[]` | — | |
| `actionItems` | `MyActionItem[]` | — | |
| `scoreComponents` | `MyScoreComponent[]` | — | Của **chính người gọi** |
| `myTotalScore` | `number` | ✓ | Điểm tổng có trọng số của chính người gọi |
| `scoreFormulaVersion` | `string` | ✓ | |

**`MyStudentOutcome`** — `{ outcome, effectiveOutcome, outcomeNote, reasonClaimCodes[] }`.
`effectiveOutcome` khác `outcome` sau khi theo dõi hạn sửa thất bại; **hiện `effectiveOutcome`** vì đó là
thứ có hiệu lực.

**`MyClaimResult`** — `{ claimCode, claimName, verdict, ceiling, insufficientEvidence, isPersonal }`.
`isPersonal = true` là nhận định mức cá nhân của chính người gọi; `false` là mức nhóm.

**`MyActionItem`** — `{ id, code, priority, title, description, dueAt, status, verificationNote }`.
`dueAt` đã được điền từ `revisionDueAt` của quyết định khi mục không có hạn riêng, nên frontend **không
cần** tự suy ra.

**`MyScoreComponent`** — `{ code, name, maxScore, weightPercent, averageScore, passFloor, belowFloor }`.

> ⚠ **Chỉ có `averageScore`.** Không có `minScore`, `maxScore` hay `scorerCount` — và đừng xin thêm:
> `FR-RPT-03` nói sinh viên không thấy điểm **do từng thành viên hội đồng cho**, và với một hội đồng hai
> người thì `min` + `max` chính là hai điểm đó. Bảng điểm đầy đủ của hội đồng nằm ở `FR-TRI-13`, cho người
> đọc khác.

### `Notification`

| Field | Kiểu | Null | Ý nghĩa |
| --- | --- | --- | --- |
| `id` | `number` | — | |
| `type` | `string` | — | **Frontend chọn icon và nhóm theo field này**, không theo `title` |
| `title` | `string` | — | Tối đa 200 ký tự, cắt kèm `…` nếu dài hơn |
| `body` | `string` | ✓ | Tối đa 1000 ký tự |
| `linkUrl` | `string` | ✓ | Đường dẫn **tương đối** của frontend (ví dụ `/team/results`). `null` = thông báo không dẫn đi đâu |
| `isRead` | `boolean` | — | |
| `createdAt` | `string` | — | |
| `readAt` | `string` | ✓ | |

Không có `userId`: mọi endpoint là `+self` nên người nhận luôn là người đang gọi.

### `UnreadCount`

`{ "unread": number }`

---

## `GET /rounds/{id}/progress`

**Quyền** `ProgramManager` · `FR-RPT-01` · *không phân trang*

**Response `200`** — `RoundProgress`

```json
{
  "success": true,
  "data": {
    "roundId": 12,
    "roundName": "Hội đồng 1.1 — Fall 2026",
    "roundStatus": "Reviewing",
    "outcomeMode": "Claims",
    "totalTeams": 24,
    "slots": {
      "councilSlots": 8, "teamsScheduled": 22, "teamsUnscheduled": 2,
      "sessionsScheduled": 14, "sessionsInProgress": 2, "sessionsCompleted": 6, "sessionsCancelled": 1
    },
    "submissions": { "draft": 3, "finalized": 2, "sealed": 18, "missing": 1 },
    "observations": { "internal": 310, "industry": 144, "external": 96, "total": 550 },
    "conflicts": {
      "pending": 12, "singleSource": 30, "consistent": 180,
      "conflict": 5, "resolved": 9, "insufficientEvidence": 7
    },
    "decisions": {
      "draft": 4, "pendingApproval": 2, "approved": 1, "published": 15,
      "missing": 2, "publishedLate": 1, "openMandatoryActionItems": 11
    },
    "outcomes": [
      { "outcome": "Pass", "teams": 9 },
      { "outcome": "PassWithRevisions", "teams": 5 },
      { "outcome": "RetakeDefense2", "teams": 1 },
      { "outcome": "Redo", "teams": 0 }
    ],
    "generatedAt": "2026-11-22T07:10:00Z"
  },
  "meta": null
}
```

**Lỗi riêng** — không có. `NOT_FOUND` khi mốc không tồn tại, `FORBIDDEN_ROLE` khi không phải PM.

---

## `POST /reports/round-summary`

**Quyền** `ProgramManager` · `FR-RPT-02`

**Body**

| Field | Kiểu | Bắt buộc | Ràng buộc |
| --- | --- | --- | --- |
| `roundId` | `number` | ✓ | `> 0`, mốc phải tồn tại |
| `format` | `string` | — | `Xlsx` \| `Csv`. Bỏ trống = `Xlsx`. **Phân biệt chữ hoa chữ thường** — `"xlsx"` bị từ chối |

**Response `202`** — `ReportJob` với `status: "Queued"`.

File `.xlsx` có ba sheet: **Kết luận** (một dòng mỗi nhóm), **Mục cần xử lý** (một dòng mỗi mục),
**Thông tin** (phạm vi và thời điểm xuất). File chỉ chứa quyết định **đã công bố** — một nhóm còn ở `Draft`
không có dòng nào; số nhóm chưa công bố thì đọc ở `FR-RPT-01`.

## `GET /reports/round-summary`

**Quyền** `ProgramManager` · `FR-RPT-02` · *có phân trang*

**Query** — `page` (mặc định `1`), `pageSize` (mặc định `20`, tối đa `200`).

**Response `200`** — `ReportJob[]`, mới nhất trước, `meta.pagination` theo README §1.5.

## `GET /reports/round-summary/{id}`

**Quyền** `ProgramManager` · `FR-RPT-02` — poll tới khi `status` là `Succeeded`.

## `GET /reports/round-summary/{id}/file`

**Quyền** `ProgramManager` · `FR-RPT-02`

Trả **file**, không trả envelope. `Content-Type` là
`application/vnd.openxmlformats-officedocument.spreadsheetml.sheet` hoặc `text/csv`.

**Lỗi riêng**

| HTTP | `code` | Khi nào | Frontend nên làm gì |
| --- | --- | --- | --- |
| `409` | `REPORT_NOT_READY` | `status` còn `Queued` hoặc `Running` | Tiếp tục poll `GET /{id}`, đừng hiện lỗi |
| `409` | `REPORT_FAILED` | `status` là `Failed` | Hiện `errorMessage` và nút xuất lại |
| `404` | `NOT_FOUND` | Id không tồn tại **hoặc thuộc loại báo cáo khác** | Không đoán sang endpoint kia |

---

## `POST /reports/research-dataset`

**Quyền** `ProgramManager` · `FR-RPT-05`

**Body**

| Field | Kiểu | Bắt buộc | Ràng buộc |
| --- | --- | --- | --- |
| `termId` | `number` | — | `> 0`, kỳ phải tồn tại. Bỏ trống = mọi kỳ |
| `roundId` | `number` | — | `> 0`, mốc phải tồn tại. Bỏ trống = mọi mốc |
| `format` | `string` | — | `Xlsx` \| `Csv`. Bỏ trống = `Xlsx` |

**Response `202`** — `ReportJob` với `status: "Queued"`.

File có hai sheet: **Dữ liệu** (một dòng mỗi nhận định) và **Loại trừ** (đã bỏ bao nhiêu dòng, vì sao).

**Bốn tính chất của file mà màn hình nên nói rõ cho PM trước khi họ bấm xuất:**

1. **Chỉ dữ liệu của người đã đồng ý nghiên cứu.** Điều kiện là phép **AND** trên mọi người liên quan tới
   một dòng — mọi thành viên nhóm **và** mọi người đã ghi một quan sát cho nhận định đó. Một người chưa
   đồng ý là đủ để bỏ cả dòng. Không có bản xác nhận cũng tính là **chưa** đồng ý.
2. **Số dòng bị bỏ nằm trong chính file**, ở sheet *Loại trừ* — không chỉ ở response API.
3. **Không tên, không email, không mã sinh viên, không mã nhóm, không id tuần tự.** Mọi thực thể chỉ xuất
   hiện qua bút danh (`T001`, `S001`).
4. **Bút danh sinh lại mỗi lần xuất**, nên **không ghép được hai lần xuất với nhau**. Một nghiên cứu theo
   dõi dọc phải xuất **một lần** cho cả phạm vi cần, không xuất từng mốc rồi ghép.

> ⚠ Cách ẩn danh đang theo một lựa chọn mặc định an toàn trong khi Report 3 §5.4 #11 còn chờ GVHD chốt.
> Khi chốt khác, hợp đồng của endpoint **không đổi** — chỉ nội dung cột bút danh đổi.

## `GET /reports/research-dataset` · `/{id}` · `/{id}/file`

Giống ba endpoint tương ứng của `round-summary` về hợp đồng, phân trang và bộ mã lỗi. Hai route **riêng
biệt** và một id **không** đi qua endpoint của loại kia: hai lần xuất có mức nhạy cảm khác nhau.

Mỗi lần tải ghi một dòng `AuditLogs` với `Action = Export` — với bộ dữ liệu nghiên cứu, đó là bằng chứng
dữ liệu của người đã ký đồng ý đã rời hệ thống bao nhiêu lần.

---

## `GET /me/results`

**Quyền** `Student` +self · `FR-RPT-03` · *không phân trang*

**Query**

| Field | Kiểu | Bắt buộc | Ràng buộc |
| --- | --- | --- | --- |
| `roundId` | `number` | — | Bỏ trống = mọi mốc đã công bố |

**Response `200`** — `MyResult[]`, mốc mới công bố trước.

```json
{
  "success": true,
  "data": [
    {
      "decisionId": 41,
      "roundId": 12,
      "roundName": "Hội đồng 1.1 — Fall 2026",
      "milestoneType": "EligibilityCommittee",
      "outcomeMode": "Claims",
      "teamId": 7,
      "projectCode": "FA26SE199",
      "frameworkCode": "SE-COMMITTEE-1.1",
      "frameworkVersion": 1,
      "teamOutcome": "PassWithRevisions",
      "teamOutcomeNote": "Cần bổ sung minh chứng kiểm thử.",
      "myOutcome": {
        "outcome": "PassWithRevisions",
        "effectiveOutcome": "PassWithRevisions",
        "outcomeNote": "Đóng góp đạt yêu cầu.",
        "reasonClaimCodes": ["C3"]
      },
      "revisionDueAt": "2026-12-01T17:00:00Z",
      "followUpResult": null,
      "publishedAt": "2026-11-20T09:00:00Z",
      "claimResults": [
        {
          "claimCode": "C1a", "claimName": "Có repository hoạt động",
          "verdict": "Met", "ceiling": null,
          "insufficientEvidence": false, "isPersonal": false
        }
      ],
      "actionItems": [
        {
          "id": 41, "code": "AI-01", "priority": "Mandatory",
          "title": "Bổ sung test cho module thanh toán", "description": null,
          "dueAt": "2026-12-01T17:00:00Z", "status": "Open", "verificationNote": null
        }
      ],
      "scoreComponents": [],
      "myTotalScore": null,
      "scoreFormulaVersion": null
    }
  ],
  "meta": null
}
```

**Lỗi riêng** — không có. **Mảng rỗng là câu trả lời hợp lệ**, không phải lỗi: nó nghĩa là chưa có quyết
định nào của nhóm được công bố (`BR-23`), hoặc người gọi chưa thuộc nhóm nào.

---

## `GET /me/notifications`

**Quyền** `any` +self · `FR-RPT-04` · *có phân trang*

**Query** — `unreadOnly` (`boolean`, mặc định `false`), `page`, `pageSize`.

**Response `200`** — `Notification[]`, mới nhất trước.

## `GET /me/notifications/unread-count`

**Quyền** `any` +self · `FR-RPT-04`

Endpoint **riêng** vì frontend gọi nó ở mọi màn hình cho chỉ số trên chuông; gộp vào danh sách sẽ buộc mọi
màn hình tải cả một trang thông báo chỉ để lấy một con số.

## `POST /me/notifications/{id}/read`

**Quyền** `any` +self · `FR-RPT-04`

**Response `200`** — `Notification` đã cập nhật. **Idempotent**: gọi lại không đổi `readAt`, vẫn trả `200` —
một lần bấm đôi không phải lỗi.

**Lỗi riêng**

| HTTP | `code` | Khi nào | Frontend nên làm gì |
| --- | --- | --- | --- |
| `404` | `NOT_FOUND` | Id không tồn tại **hoặc thuộc người khác** | Nạp lại danh sách. Hai trường hợp cố tình không phân biệt |

## `POST /me/notifications/read-all`

**Quyền** `any` +self · `FR-RPT-04`

**Response `200`** — `{ "markedRead": number }`. Có endpoint riêng để không phải bắn N request khi người
dùng bỏ qua cả chuông.

## TypeScript

```ts
export type ReportStatus = 'Queued' | 'Running' | 'Succeeded' | 'Failed';
export type ReportFormat = 'Xlsx' | 'Csv';
export type ReportType = 'RoundSummary' | 'ResearchDataset';

export type MilestoneOutcome = 'Pass' | 'PassWithRevisions' | 'RetakeDefense2' | 'Redo';
export type ClaimVerdict = 'Met' | 'NeedsRevision' | 'NotMet';
export type ActionItemStatus = 'Open' | 'Submitted' | 'Verified' | 'Rejected';
export type ActionItemPriority = 'Mandatory' | 'Recommended';

export type NotificationType =
  | 'RegistrationOpened' | 'SchedulePublished' | 'LockAtApproaching' | 'SubmissionSealed'
  | 'DecisionPublished' | 'ActionItemDue' | 'RevisionFollowUp' | 'SessionCancelled'
  | 'SessionRescheduled' | 'CouncilMemberReplaced' | 'CarriedOverToCouncil2' | 'EarlyWarning';

export interface ReportJob {
  id: number;
  reportType: ReportType;
  status: ReportStatus;
  format: ReportFormat;
  parameters: string | null;
  roundId: number | null;
  fileName: string | null;
  errorMessage: string | null;
  generatedByUserId: number | null;
  createdAt: string;
  completedAt: string | null;
}

export interface RoundSlotProgress {
  councilSlots: number;
  teamsScheduled: number;
  teamsUnscheduled: number;
  sessionsScheduled: number;
  sessionsInProgress: number;
  sessionsCompleted: number;
  sessionsCancelled: number;
}

export interface RoundSubmissionProgress {
  draft: number; finalized: number; sealed: number; missing: number;
}

export interface RoundObservationProgress {
  internal: number; industry: number; external: number; total: number;
}

export interface RoundConflictProgress {
  pending: number;
  singleSource: number;
  consistent: number;
  conflict: number;
  resolved: number;
  /** Chiều ĐỘC LẬP với trạng thái, không phải một trạng thái (BR-34). */
  insufficientEvidence: number;
}

export interface RoundDecisionProgress {
  draft: number;
  pendingApproval: number;
  approved: number;
  published: number;
  missing: number;
  publishedLate: number;
  openMandatoryActionItems: number;
}

export interface RoundProgress {
  roundId: number;
  roundName: string;
  roundStatus: string;
  outcomeMode: string;
  /** Mẫu số của mọi tỉ lệ: số nhóm không bị treo của kỳ. */
  totalTeams: number;
  slots: RoundSlotProgress;
  submissions: RoundSubmissionProgress;
  observations: RoundObservationProgress;
  conflicts: RoundConflictProgress;
  decisions: RoundDecisionProgress;
  /** Luôn đủ 4 mức, theo thứ tự mức trần (tốt → xấu). */
  outcomes: { outcome: MilestoneOutcome; teams: number }[];
  generatedAt: string;
}

export interface MyStudentOutcome {
  outcome: MilestoneOutcome | null;
  /** Thứ CÓ HIỆU LỰC — hiện field này, không hiện `outcome`. */
  effectiveOutcome: MilestoneOutcome | null;
  outcomeNote: string | null;
  reasonClaimCodes: string[];
}

export interface MyClaimResult {
  claimCode: string;
  claimName: string;
  verdict: ClaimVerdict | null;
  ceiling: MilestoneOutcome | null;
  insufficientEvidence: boolean;
  /** true = nhận định mức cá nhân của chính người gọi. */
  isPersonal: boolean;
}

export interface MyActionItem {
  id: number;
  code: string;
  priority: ActionItemPriority;
  title: string;
  description: string | null;
  /** Đã điền từ `revisionDueAt` khi mục không có hạn riêng. */
  dueAt: string | null;
  status: ActionItemStatus;
  verificationNote: string | null;
}

/**
 * Chỉ có `averageScore`. KHÔNG có minScore / maxScore / scorerCount: FR-RPT-03 cấm lộ điểm do từng
 * thành viên hội đồng cho, và với hội đồng hai người thì min + max chính là hai điểm đó.
 */
export interface MyScoreComponent {
  code: string;
  name: string;
  maxScore: number;
  weightPercent: number;
  averageScore: number;
  passFloor: number | null;
  belowFloor: boolean;
}

export interface MyResult {
  /** Dùng cho hai đường tải tệp của tri.md: `/decisions/{id}/minutes-document/file` và `/score-sheet/file`. */
  decisionId: number;
  roundId: number;
  roundName: string;
  milestoneType: string;
  outcomeMode: string;
  teamId: number;
  projectCode: string;
  frameworkCode: string;
  frameworkVersion: number;
  teamOutcome: MilestoneOutcome | null;
  teamOutcomeNote: string | null;
  myOutcome: MyStudentOutcome | null;
  revisionDueAt: string | null;
  followUpResult: 'Completed' | 'Failed' | null;
  publishedAt: string;
  claimResults: MyClaimResult[];
  actionItems: MyActionItem[];
  scoreComponents: MyScoreComponent[];
  myTotalScore: number | null;
  scoreFormulaVersion: string | null;
}

export interface AppNotification {
  id: number;
  /** Frontend chọn icon và nhóm theo field này. */
  type: NotificationType;
  title: string;
  body: string | null;
  /** Đường dẫn TƯƠNG ĐỐI của frontend, hoặc null. */
  linkUrl: string | null;
  isRead: boolean;
  createdAt: string;
  readAt: string | null;
}

export interface UnreadNotificationCount {
  unread: number;
}

export interface MarkAllNotificationsReadResult {
  markedRead: number;
}
```

## Lịch sử phiên bản

| Phiên bản | Ngày | Thay đổi | Frontend cần làm |
| --- | --- | --- | --- |
| 1.0.0 | 2026-11-22 | Hiện thực 13 mục / 14 action đầu tiên: `FR-RPT-01`…`05` | Không — module mới |
| 1.0.1 | 2026-12-25 | PATCH: ghi rõ `EarlyWarning` phát khi nào. Loại này có từ 1.0.0 nhưng tới nay mới có chỗ gửi (`FR-OBS-09`) | Không |
| 1.0.2 | 2026-12-25 | PATCH: bốn loại `RegistrationOpened`, `LockAtApproaching`, `SubmissionSealed`, `ActionItemDue` nay có job gửi (trước đó chỉ có tên trong danh mục); `EarlyWarning` thêm hai lúc phát: trước mốc (`FR-ANL-04`) và khi quyết định quá hạn công bố (`BR-29`). Bảng *Khi nào thông báo theo thời gian được gửi* | Không |
| 1.1.0 | 2026-12-25 | Thêm field `decisionId` vào mỗi dòng của `GET /me/results` để tải biên bản và phiếu điểm (`tri.md` 1.2.0) | Tuỳ chọn: hiện nút tải |
