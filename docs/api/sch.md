# SCH — Xếp lịch

| | |
| --- | --- |
| Phiên bản | **1.1.2** · 2026-12-25 |
| Trạng thái | ✅ Đã hiện thực — 27 endpoint, `FR-SCH-01`…`FR-SCH-13` |
| Quy ước chung | [README.md](README.md) — envelope, lỗi dùng chung, phân trang |

Module này biến *"ai rảnh lúc nào"* thành một lịch review cụ thể: khuôn giờ trong ngày → slot của từng mốc →
lịch rảnh của giảng viên và của nhóm → hội đồng và lượt review → phòng → công bố.

**Ba chủ sở hữu khác nhau, đừng lẫn:**

| Phần | Ai ghi | Vì sao |
| --- | --- | --- |
| Khuôn giờ trong ngày | `Admin` | Giờ làm việc của cơ sở là vận hành kỹ thuật |
| Mọi thứ còn lại về xếp lịch | `ProgramManager` | Cấu hình nghiệp vụ đánh giá |
| Lịch rảnh | Chính giảng viên · leader của chính nhóm | Dữ liệu của người đó |

**Hai pha, tách nhau có chủ ý.** Pha 1 xếp *người* (hội đồng, nhóm, slot, vị trí) và phải thoả 9 ràng buộc
cứng. Pha 2 gán *phòng*. Phòng thường được cấp sau khi lịch người đã chốt, nên **lịch công bố được khi chưa
có phòng nào** — frontend không được chặn nút Công bố vì thiếu phòng.

**Thứ tự công việc của Program Manager:**

```
mốc ở SlotRegistration          mốc ở Scheduling                         mốc sang Submission
─────────────────────────       ──────────────────────────────────       ───────────────────
POST /time-slots          →     POST /schedule-runs      (202)     →     POST /schedule/publish
(giảng viên + nhóm khai         GET  /schedule-runs/{id} (poll)
 lịch rảnh)                     POST /schedule-runs/{id}/apply
                                POST /room-assignment-runs (202, tuỳ chọn)
```

**Xếp lịch KHÔNG phụ thuộc việc nộp tài liệu.** Mọi nhóm của mốc đều được xếp, kể cả nhóm chưa tải lên gì;
chỉ nhóm `Suspended` bị loại. Cửa sổ nộp mở **sau** khi lịch được công bố.

## Tóm tắt

| Method | Path | Quyền | Việc | Response | Màn hình |
| --- | --- | --- | --- | --- | --- |
| `GET` | `/slot-templates` | `any` | Khuôn giờ trong ngày | `200` `SlotTemplate[]` | `SCR-16` |
| `PUT` | `/slot-templates` | `Admin` | Thay cả khuôn giờ | `200` `SlotTemplate[]` | `SCR-16` |
| `GET` | `/rounds/{id}/time-slots` | `any` | Slot của một mốc | `200` `TimeSlot[]` | `SCR-25`, `SCR-30`, `SCR-52` |
| `POST` | `/rounds/{id}/time-slots` | `ProgramManager` | Sinh slot cho các ngày review | `200` `TimeSlot[]` | `SCR-25` |
| `GET` | `/rounds/{id}/my-availability` | `Lecturer +self` | Lịch rảnh của chính mình | `200` `LecturerAvailability` | `SCR-30` |
| `PUT` | `/rounds/{id}/my-availability` | `Lecturer +self` | Khai cả tập slot rảnh | `200` `LecturerAvailability` | `SCR-30` |
| `GET` | `/rounds/{id}/teams/{teamId}/availability` | `+member(team)` \| `+supervisor(team)` \| `ProgramManager` \| `Admin` | Lịch rảnh của nhóm | `200` `TeamAvailability` | `SCR-52` |
| `PUT` | `/rounds/{id}/teams/{teamId}/availability` | `Student +leader(team)` | Khai đúng `requiredSlotCount` slot | `200` `TeamAvailability` | `SCR-52` |
| `GET` | `/rounds/{id}/schedule-runs` | `ProgramManager` | Các lần chạy, mới nhất trước | `200` `ScheduleRun[]` | `SCR-25` |
| `POST` | `/rounds/{id}/schedule-runs` | `ProgramManager` | Chạy pha 1 | `202` `ScheduleRun` | `SCR-25` |
| `POST` | `/rounds/{id}/room-assignment-runs` | `ProgramManager` | Chạy pha 2 | `202` `ScheduleRun` | `SCR-25` |
| `GET` | `/schedule-runs/{id}` | `ProgramManager` | Chi tiết một lần chạy *(poll)* | `200` `ScheduleRun` | `SCR-25` |
| `POST` | `/schedule-runs/{id}/apply` | `ProgramManager` | Áp dụng một lần chạy | `200` `ScheduleRun` | `SCR-25` |
| `GET` | `/rounds/{id}/councils` | `ProgramManager` | Hội đồng của mốc kèm lượt | `200` `Council[]` | `SCR-26` |
| `POST` | `/rounds/{id}/councils` | `ProgramManager` | Lập hội đồng thủ công | `201` `Council` | `SCR-26` |
| `GET` | `/councils/{id}` | `ProgramManager` | Chi tiết một hội đồng | `200` `Council` | `SCR-26` |
| `PATCH` | `/councils/{id}` | `ProgramManager` | Sửa mã, hoặc thay cả thành viên | `200` `Council` | `SCR-26` |
| `DELETE` | `/councils/{id}` | `ProgramManager` | Xoá hội đồng chưa có lượt | `204` | `SCR-26` |
| `PUT` | `/councils/{id}/members/{lecturerId}` | `ProgramManager` | Thay một thành viên | `200` `Council` | `SCR-26` |
| `PUT` | `/council-slots/{id}/room` | `ProgramManager` | Gán hoặc bỏ phòng, đặt link họp | `200` `CouncilSlot` | `SCR-26` |
| `PUT` | `/review-sessions/{id}/slot` | `ProgramManager` | Chuyển một lượt sang slot khác | `200` `ReviewSessionChange` | `SCR-26` |
| `POST` | `/review-sessions/{id}/cancel` | `ProgramManager` | Huỷ một lượt, bắt buộc lý do | `200` `ReviewSessionChange` | `SCR-26` |
| `POST` | `/rounds/{id}/schedule/publish` | `ProgramManager` | Công bố lịch, mở cửa sổ nộp | `200` `SchedulePublishResult` | `SCR-26` |
| `GET` | `/rooms` | `any` | Danh mục phòng | `200` `Room[]` | `SCR-24` |
| `POST` | `/rooms` | `ProgramManager` | Thêm phòng | `201` `Room` | `SCR-24` |
| `PATCH` | `/rooms/{id}` | `ProgramManager` | Sửa hoặc vô hiệu hoá phòng | `200` `Room` | `SCR-24` |
| `GET` | `/me/schedule` | `any` | Lịch của chính người gọi | `200` `MyScheduleItem[]` | `SCR-31`, `SCR-40` |

**Mọi danh sách ở module này KHÔNG phân trang** (`meta.pagination = null`): tất cả đều có trần tự nhiên —
5 khuôn giờ, slot của một mốc, hội đồng của một mốc, lịch của một người. Màn hình so sánh các lần chạy cần
thấy tất cả cùng lúc mới so sánh được.

## Giá trị enum

| Enum | Giá trị |
| --- | --- |
| `runType` | `TeamScheduling` *(pha 1)* · `RoomAssignment` *(pha 2)* |
| `algorithm` | `Greedy` · `ILP` · `GA` · `Hybrid` — hiện thực hiện tại luôn trả `Greedy` |
| Trạng thái lần chạy | `Running` · `Succeeded` · `Infeasible` · `Failed` |
| `councilRole` | `Chair` · `Reviewer` · `Secretary` |
| Trạng thái lượt review | `Scheduled` · `InProgress` · `Completed` · `Cancelled` |
| `role` của `MyScheduleItem` | `Chair` · `Reviewer` · `Secretary` · `TeamLeader` · `TeamMember` |
| Mã ràng buộc cứng | `H1`…`H9` — xem bảng dưới |

**Chín ràng buộc cứng.** Chúng xuất hiện trong `blockers` của `SCHEDULE_CONSTRAINT_VIOLATED` và trong `log`
của một lần chạy vô nghiệm. Frontend **nhóm theo mã**, hiện `message` cho người đọc.

| Mã | Nghĩa |
| --- | --- |
| `H1` | Một nhóm chỉ một lượt review trong một mốc |
| `H2` | Nhóm phải đăng ký rảnh ở slot được xếp |
| `H3` | Mọi thành viên hội đồng phải rảnh ở slot đó |
| `H4` | Một giảng viên không ngồi hai hội đồng cùng một slot |
| `H5` | Một hội đồng chấm tối đa số nhóm mà mốc cho phép trong một slot |
| `H6` | Giảng viên hướng dẫn không ngồi hội đồng của nhóm mình |
| `H7` | Thành phần phản biện phải thoả chính sách liên tục của mốc |
| `H8` | Vượt trần số lượt review của một giảng viên |
| `H9` | Số thành viên mỗi vai phải khớp thành phần hội đồng của mốc |

## Object

### `SlotTemplate`

| Field | Kiểu | Null | Ý nghĩa |
| --- | --- | --- | --- |
| `slotNumber` | `int` | — | 1–5 |
| `startTime` | `string` | — | `"HH:mm"` — giờ **địa phương** của cơ sở, không phải UTC |
| `endTime` | `string` | — | `"HH:mm"` |
| `isActive` | `bool` | — | Khuôn tắt không sinh slot mới; slot **đã sinh** không bị ảnh hưởng |

```json
{ "slotNumber": 1, "startTime": "07:00", "endTime": "09:15", "isActive": true }
```

### `TimeSlot`

| Field | Kiểu | Null | Ý nghĩa |
| --- | --- | --- | --- |
| `id` | `int` | — | |
| `slotNumber` | `int` | — | Vị trí trong ngày; dùng để biết slot nào liền kề |
| `startAt` | `datetime` | — | UTC |
| `endAt` | `datetime` | — | UTC |

```json
{ "id": 41, "slotNumber": 1, "startAt": "2026-11-10T00:00:00Z", "endAt": "2026-11-10T02:15:00Z" }
```

### `SlotAvailability`

Một slot kèm việc người gọi (hoặc nhóm của họ) có khai rảnh ở đó hay không. Frontend vẽ **nguyên bảng chọn**
từ danh sách này.

| Field | Kiểu | Null | Ý nghĩa |
| --- | --- | --- | --- |
| `timeSlotId` | `int` | — | |
| `slotNumber` | `int` | — | |
| `startAt` | `datetime` | — | |
| `endAt` | `datetime` | — | |
| `isAvailable` | `bool` | — | Ô đã tick hay chưa |

### `LecturerAvailability`

| Field | Kiểu | Null | Ý nghĩa |
| --- | --- | --- | --- |
| `roundId` | `int` | — | |
| `roundName` | `string` | — | |
| `roundStatus` | `enum` | — | Trạng thái mốc |
| `deadline` | `datetime` | ✔ | Hạn chung của mốc; `null` = mốc chưa đặt hạn |
| `isOpen` | `bool` | — | **Dùng field này để khoá nút Lưu** — đừng tự suy ra từ `roundStatus` và `deadline` |
| `selectedCount` | `int` | — | Số slot đã chọn. **Không có trần** |
| `slots` | `SlotAvailability[]` | — | Mọi slot của mốc, theo thứ tự thời gian |

```json
{
  "roundId": 7, "roundName": "EligibilityCommittee #3", "roundStatus": "SlotRegistration",
  "deadline": "2026-11-01T17:00:00Z", "isOpen": true, "selectedCount": 2,
  "slots": [
    { "timeSlotId": 41, "slotNumber": 1, "startAt": "2026-11-10T00:00:00Z", "endAt": "2026-11-10T02:15:00Z", "isAvailable": true },
    { "timeSlotId": 42, "slotNumber": 2, "startAt": "2026-11-10T02:30:00Z", "endAt": "2026-11-10T04:45:00Z", "isAvailable": false }
  ]
}
```

### `TeamAvailability`

Như `LecturerAvailability`, thêm bốn field. Khác biệt quan trọng: nhóm phải chọn **đúng**
`requiredSlotCount` slot.

| Field | Kiểu | Null | Ý nghĩa |
| --- | --- | --- | --- |
| `teamId` | `int` | — | |
| `projectCode` | `string` | — | |
| `requiredSlotCount` | `int` | — | **Đúng bằng** con số này. Đọc từ cấu hình mốc, đừng hard-code 10 |
| `selectedCount` | `int` | — | Hiện `selectedCount / requiredSlotCount` trên giao diện |
| `registeredByStudentId` | `int` | ✔ | Leader đã khai; `null` = nhóm chưa khai gì |
| `registeredAt` | `datetime` | ✔ | Lần khai gần nhất |

### `ScheduleRun`

| Field | Kiểu | Null | Ý nghĩa |
| --- | --- | --- | --- |
| `id` | `int` | — | |
| `roundId` | `int` | — | |
| `runType` | `enum` | — | `TeamScheduling` · `RoomAssignment` |
| `algorithm` | `enum` | — | |
| `status` | `enum` | — | `Running` → poll tiếp; `Succeeded` → cho phép Áp dụng |
| `objectiveValue` | `decimal` | ✔ | Tổng phạt các mục tiêu mềm — **càng nhỏ càng tốt**. Chỉ so sánh được giữa các lần chạy dùng cùng bộ trọng số |
| `unscheduledTeams` | `int` | ✔ | Số nhóm chưa xếp được; `0` ở lần chạy `Succeeded` |
| `roomChanges` | `int` | ✔ | Số lần đổi phòng — chỉ pha 2 |
| `log` | `string` | ✔ | Nhiều dòng. **Hiện nguyên văn** khi `status = Infeasible` |
| `isApplied` | `bool` | — | |
| `appliedAt` | `datetime` | ✔ | |
| `triggeredByUserId` | `int` | — | |
| `startedAt` | `datetime` | — | |
| `finishedAt` | `datetime` | ✔ | `null` khi còn `Running` |
| `councilCount` | `int` | — | Số hội đồng. Lần chạy chưa áp dụng thì đây là số của **phương án** |
| `sessionCount` | `int` | — | Số lượt review, cùng quy ước với `councilCount` |

```json
{
  "id": 12, "roundId": 7, "runType": "TeamScheduling", "algorithm": "Greedy",
  "status": "Succeeded", "objectiveValue": 4.3, "unscheduledTeams": 0, "roomChanges": null,
  "log": "Đã lập 4 hội đồng, xếp 11/11 nhóm. Giá trị hàm mục tiêu (càng nhỏ càng tốt): 4.3.\n",
  "isApplied": false, "appliedAt": null, "triggeredByUserId": 3,
  "startedAt": "2026-11-02T08:00:00Z", "finishedAt": "2026-11-02T08:00:01Z",
  "councilCount": 4, "sessionCount": 11
}
```

### `CouncilMember`

| Field | Kiểu | Null | Ý nghĩa |
| --- | --- | --- | --- |
| `lecturerId` | `int` | — | Cũng là `userId` của người đó |
| `lecturerCode` | `string` | — | |
| `fullName` | `string` | — | |
| `councilRole` | `enum` | — | `Chair` · `Reviewer` · `Secretary` |

### `ReviewSession`

| Field | Kiểu | Null | Ý nghĩa |
| --- | --- | --- | --- |
| `id` | `int` | — | |
| `roundId` | `int` | — | |
| `teamId` | `int` | — | |
| `projectCode` | `string` | — | |
| `councilSlotId` | `int` | — | |
| `position` | `int` | — | Thứ tự trong slot, từ 1 |
| `startAt` | `datetime` | — | Giờ của **chính lượt này**, đã tính theo `position` |
| `endAt` | `datetime` | — | |
| `status` | `enum` | — | |
| `judgmentLockedAt` | `datetime` | ✔ | `null` = hội đồng chưa khoá đánh giá → **ẩn mọi tab Industry** |
| `cancellationReason` | `string` | ✔ | Luôn có giá trị khi `status = Cancelled` |

### `CouncilSlot`

| Field | Kiểu | Null | Ý nghĩa |
| --- | --- | --- | --- |
| `id` | `int` | — | |
| `timeSlotId` | `int` | — | |
| `slotNumber` | `int` | — | |
| `startAt` | `datetime` | — | Giờ của cả slot |
| `endAt` | `datetime` | — | |
| `roomId` | `int` | ✔ | `null` = chưa gán phòng. **Hợp lệ**, không phải lỗi |
| `roomCode` | `string` | ✔ | |
| `building` | `string` | ✔ | |
| `meetingUrl` | `string` | ✔ | |
| `sessions` | `ReviewSession[]` | — | Theo `position` tăng dần |

### `Council`

| Field | Kiểu | Null | Ý nghĩa |
| --- | --- | --- | --- |
| `id` | `int` | — | |
| `roundId` | `int` | — | |
| `code` | `string` | — | Ví dụ `C3-01` |
| `scheduleRunId` | `int` | ✔ | `null` = Program Manager lập thủ công |
| `members` | `CouncilMember[]` | — | |
| `slots` | `CouncilSlot[]` | — | Theo thời gian tăng dần |

```json
{
  "id": 5, "roundId": 7, "code": "C3-01", "scheduleRunId": 12,
  "members": [
    { "lecturerId": 21, "lecturerCode": "LEC0021", "fullName": "Trần An", "councilRole": "Reviewer" },
    { "lecturerId": 22, "lecturerCode": "LEC0022", "fullName": "Lê Bình", "councilRole": "Reviewer" },
    { "lecturerId": 23, "lecturerCode": "LEC0023", "fullName": "Phạm Cường", "councilRole": "Reviewer" }
  ],
  "slots": [
    {
      "id": 9, "timeSlotId": 41, "slotNumber": 1,
      "startAt": "2026-11-10T00:00:00Z", "endAt": "2026-11-10T02:15:00Z",
      "roomId": 2, "roomCode": "BE-301", "building": "Beta", "meetingUrl": null,
      "sessions": [
        {
          "id": 31, "roundId": 7, "teamId": 14, "projectCode": "FA26SE121",
          "councilSlotId": 9, "position": 1,
          "startAt": "2026-11-10T00:00:00Z", "endAt": "2026-11-10T00:45:00Z",
          "status": "Scheduled", "judgmentLockedAt": null, "cancellationReason": null
        }
      ]
    }
  ]
}
```

### `ReviewSessionChange`

Kết quả của việc chuyển hoặc huỷ một lượt.

| Field | Kiểu | Null | Ý nghĩa |
| --- | --- | --- | --- |
| `session` | `ReviewSession` | — | Trạng thái sau thao tác |
| `lockAt` | `datetime` | ✔ | Hạn nộp mới của nhóm |
| `submissionKeptSealed` | `bool` | — | `true` = bộ minh chứng đã niêm phong nên `lockAt` **giữ nguyên**. **Phải hiện cảnh báo**: nhóm vẫn được chấm trên bản đã niêm phong |
| `notifiedUserCount` | `int` | — | Số người đã được thông báo |

### `Room`

| Field | Kiểu | Null | Ý nghĩa |
| --- | --- | --- | --- |
| `id` | `int` | — | |
| `code` | `string` | — | |
| `building` | `string` | ✔ | |
| `isActive` | `bool` | — | Phòng tắt không gán được, nhưng lịch cũ vẫn trỏ về được |

### `MyScheduleItem`

| Field | Kiểu | Null | Ý nghĩa |
| --- | --- | --- | --- |
| `roundId` | `int` | — | |
| `roundName` | `string` | — | |
| `milestoneType` | `enum` | — | |
| `role` | `enum` | — | Vai của **người gọi** trong lượt này |
| `councilId` | `int` | — | |
| `councilCode` | `string` | — | |
| `reviewSessionId` | `int` | — | Dùng để mở `SCR-42` khi `role` là vai hội đồng |
| `teamId` | `int` | — | |
| `projectCode` | `string` | — | |
| `startAt` | `datetime` | — | Giờ của chính lượt này |
| `endAt` | `datetime` | — | |
| `roomCode` | `string` | ✔ | `null` = chưa có phòng |
| `building` | `string` | ✔ | |
| `meetingUrl` | `string` | ✔ | |
| `status` | `enum` | — | |
| `councilMembers` | `CouncilMember[]` | — | Cả hội đồng của lượt — nhóm cũng thấy, để nêu xung đột lợi ích nếu có |

### `SchedulePublishResult`

| Field | Kiểu | Null | Ý nghĩa |
| --- | --- | --- | --- |
| `roundId` | `int` | — | |
| `roundStatus` | `enum` | — | Sau khi công bố là `Submission` |
| `publishedAt` | `datetime` | — | |
| `sessionCount` | `int` | — | Số lượt còn hiệu lực |
| `notifiedLecturerCount` | `int` | — | Số thư gửi cho thành viên hội đồng |
| `notifiedStudentCount` | `int` | — | Số thư gửi cho thành viên nhóm |
| `councilSlotsWithoutRoom` | `int` | — | **Không phải lỗi**: hiện lời nhắc "còn N buổi chưa có phòng" |
| `submissionsWithLockAt` | `int` | — | Số nhóm đã có hạn nộp |

---

## `GET /slot-templates`

**Quyền** `any` · `FR-SCH-01` · *không phân trang*

Trả cả khuôn đã tắt, để Admin bật lại được; frontend lọc theo `isActive`.

**Response `200`** — `SlotTemplate[]`

## `PUT /slot-templates`

**Quyền** `Admin` · `FR-SCH-01`

Thay **cả tập** khuôn. Khuôn không gửi lên thì bị **tắt**, không bị xoá.

**Body**

| Field | Kiểu | Bắt buộc | Ràng buộc |
| --- | --- | --- | --- |
| `slots` | array | ✔ | 1–5 phần tử; `slotNumber` không trùng |
| `slots[].slotNumber` | `int` | ✔ | 1–5 |
| `slots[].startTime` | `string` | ✔ | `"HH:mm"` |
| `slots[].endTime` | `string` | ✔ | `"HH:mm"`, phải sau `startTime` |
| `slots[].isActive` | `bool` | — | Mặc định `true` |

**Response `200`** — `SlotTemplate[]` *(cả 5 khuôn, kể cả khuôn vừa bị tắt)*

**Lỗi riêng**

| HTTP | `code` | Khi nào | Frontend nên làm gì |
| --- | --- | --- | --- |
| 400 | `SLOT_TEMPLATE_OVERLAP` | Hai khuôn **đang hoạt động** chồng giờ nhau; kèm `slotNumbers` | Tô đỏ hai slot đó |

**Lưu ý quan trọng:** sửa khuôn **không** đổi slot đã sinh. Nếu PM muốn đổi giờ của một mốc đang mở đăng ký
thì phải sinh lại slot, và việc đó bị chặn khi mốc đã qua `SlotRegistration`.

## `GET /rounds/{id}/time-slots`

**Quyền** `any` · `FR-SCH-02` · *không phân trang*

**Response `200`** — `TimeSlot[]` *(theo thời gian tăng dần)*

## `POST /rounds/{id}/time-slots`

**Quyền** `ProgramManager` · `FR-SCH-02`

Nhận **danh sách ngày**, không nhận giờ: giờ đến từ khuôn của Admin. Mỗi ngày sinh ra đúng số khuôn đang
hoạt động (bình thường là 5).

**Idempotent:** gửi lại một ngày đã có slot thì ngày đó được bỏ qua. PM thêm một ngày vào danh sách cũ là
chuyện thường.

**Body**

| Field | Kiểu | Bắt buộc | Ràng buộc |
| --- | --- | --- | --- |
| `reviewDates` | `date[]` | ✔ | Không rỗng, không trùng; `yyyy-MM-dd`, giờ **địa phương** |

**Response `200`** — `TimeSlot[]` *(toàn bộ slot của mốc sau khi sinh, không chỉ phần mới)*

**Lỗi riêng**

| HTTP | `code` | Khi nào | Frontend nên làm gì |
| --- | --- | --- | --- |
| 409 | `NO_ACTIVE_SLOT_TEMPLATE` | Mọi khuôn đều đã tắt | Dẫn Admin tới `SCR-16` |
| 409 | `TIME_SLOTS_LOCKED` | Mốc đã qua `SlotRegistration`; kèm `roundStatus` | Khoá nút, giải thích rằng nhóm và giảng viên đã khai lịch trên tập slot hiện tại |

## `GET /rounds/{id}/my-availability`

**Quyền** `Lecturer +self` · `FR-SCH-03` · *không phân trang*

Không có tham số nào chỉ sang người khác — endpoint này chỉ trả lịch rảnh của chính người gọi.

**Response `200`** — `LecturerAvailability`

## `PUT /rounds/{id}/my-availability`

**Quyền** `Lecturer +self` · `FR-SCH-03`

Thay **cả tập**. Tập **rỗng là hợp lệ** — "bận cả kỳ review" là một câu trả lời có thật, và Program Manager
cần thấy nó thay vì thấy "chưa khai".

**Body**

| Field | Kiểu | Bắt buộc | Ràng buộc |
| --- | --- | --- | --- |
| `timeSlotIds` | `int[]` | ✔ | Không trùng; mỗi slot phải thuộc mốc này. **Không có trần số lượng** |

**Response `200`** — `LecturerAvailability`

**Lỗi riêng**

| HTTP | `code` | Khi nào | Frontend nên làm gì |
| --- | --- | --- | --- |
| 400 | `SLOT_REGISTRATION_DEADLINE_PASSED` | Quá hạn chung của mốc; kèm `deadline` | Hiện *"Đã quá hạn — liên hệ Program Manager"* |
| 400 | `TIME_SLOT_NOT_IN_ROUND` | Có slot thuộc mốc khác; kèm `timeSlotIds` | Tải lại bảng slot |
| 409 | `SLOT_REGISTRATION_CLOSED` | Mốc không ở `SlotRegistration`; kèm `roundStatus` | Hiện *"Cửa sổ đăng ký chưa mở"* hoặc *"đã đóng"* |

## `GET /rounds/{id}/teams/{teamId}/availability`

**Quyền** `+member(team)` \| `+supervisor(team)` \| `ProgramManager` \| `Admin` · `FR-SCH-04`

Thành viên **thường** cũng đọc được dù chỉ leader ghi được: cả nhóm cần biết nhóm đã khai gì để nhắc leader.
Người ngoài nhóm nhận `404`, không phải `403`.

**Response `200`** — `TeamAvailability`

## `PUT /rounds/{id}/teams/{teamId}/availability`

**Quyền** `Student +leader(team)` · `FR-SCH-04`

Nhóm phải chọn **đúng** `requiredSlotCount` slot, và cả tập được lưu trong **một** lần — nửa tập là trạng
thái vô nghĩa với thuật toán xếp lịch.

**Body**

| Field | Kiểu | Bắt buộc | Ràng buộc |
| --- | --- | --- | --- |
| `timeSlotIds` | `int[]` | ✔ | **Đúng** `requiredSlotCount` phần tử, không trùng, cùng mốc |

**Response `200`** — `TeamAvailability`

**Lỗi riêng**

| HTTP | `code` | Khi nào | Frontend nên làm gì |
| --- | --- | --- | --- |
| 400 | `TEAM_SLOT_COUNT_INVALID` | Thiếu hoặc thừa slot; kèm `submittedCount`, `requiredCount` | Hiện *"Đã chọn X/Y slot"*, **khoá nút Lưu** tới khi đủ |
| 400 | `SLOT_REGISTRATION_DEADLINE_PASSED` | Quá hạn chung | Như trên |
| 400 | `TIME_SLOT_NOT_IN_ROUND` | Slot thuộc mốc khác | Tải lại bảng slot |
| 409 | `SLOT_REGISTRATION_CLOSED` | Mốc không ở `SlotRegistration` | Như trên |

## `GET /rounds/{id}/schedule-runs`

**Quyền** `ProgramManager` · `FR-SCH-06` · *không phân trang*

Màn hình **so sánh phương án**: mới nhất trước, cả hai pha nếu không lọc.

**Query**

| Field | Kiểu | Bắt buộc | Ràng buộc |
| --- | --- | --- | --- |
| `runType` | `enum` | — | `TeamScheduling` · `RoomAssignment`; bỏ trống = cả hai |

**Response `200`** — `ScheduleRun[]`

## `POST /rounds/{id}/schedule-runs`

**Quyền** `ProgramManager` · `FR-SCH-05`

Chạy **pha 1**. Bất đồng bộ: trả `202`, frontend **poll** `GET /schedule-runs/{id}` tới khi `status` khác
`Running`.

Chạy **bao nhiêu lần cũng được** — mỗi lần là một phương án. Chỉ việc *áp dụng* bị giới hạn một lần mỗi pha.

**Body** — toàn bộ tuỳ chọn; body rỗng `{}` dùng bộ trọng số mặc định.

| Field | Kiểu | Bắt buộc | Ràng buộc |
| --- | --- | --- | --- |
| `workloadBalanceWeight` | `decimal` | — | ≥ 0 · mặc định `1.0` · phạt độ lệch khối lượng giữa các giảng viên |
| `slotFillWeight` | `decimal` | — | ≥ 0 · mặc định `0.5` · phạt mỗi chỗ trống trong một council slot đã mở |
| `consecutiveSlotWeight` | `decimal` | — | ≥ 0 · mặc định `0.3` · phạt mỗi khoảng trống giữa hai slot của một hội đồng trong ngày |
| `reviewDaySpreadWeight` | `decimal` | — | ≥ 0 · mặc định `0.8` · phạt mỗi ngày review thêm của một giảng viên |
| `roomChangeWeight` | `decimal` | — | ≥ 0 · mặc định `1.0` · **chỉ pha 2** |
| `sameBuildingWeight` | `decimal` | — | ≥ 0 · mặc định `0.4` · **chỉ pha 2** |

**Response `202`** — `ScheduleRun` *(với `status = "Running"`)*

**Lỗi riêng**

| HTTP | `code` | Khi nào | Frontend nên làm gì |
| --- | --- | --- | --- |
| 409 | `ROUND_NOT_SCHEDULING` | Mốc không ở `Scheduling`; kèm `roundStatus` | Khoá nút, hiện bước còn thiếu của vòng đời mốc |

**Khi `status = Infeasible`:** `unscheduledTeams > 0` và `log` nói **ràng buộc nào** chặn **nhóm nào**. Hiện
`log` nguyên văn — đó là thứ giúp PM biết phải sửa gì (thêm slot rảnh, nới trần khối lượng, bỏ tạm một
nhóm). Lần chạy vô nghiệm **không** áp dụng được.

## `POST /rounds/{id}/room-assignment-runs`

**Quyền** `ProgramManager` · `FR-SCH-09`

Chạy **pha 2**. Bất đồng bộ như pha 1. Chạy được **cả sau khi lịch đã công bố** — phòng thêm được sau.

**Body** — như pha 1; chỉ `roomChangeWeight` và `sameBuildingWeight` có tác dụng.

**Response `202`** — `ScheduleRun`

**Lỗi riêng**

| HTTP | `code` | Khi nào | Frontend nên làm gì |
| --- | --- | --- | --- |
| 409 | `SCHEDULE_PHASE1_NOT_APPLIED` | Mốc chưa có council slot nào | Dẫn PM áp dụng pha 1 trước |
| 423 | `ROUND_CLOSED` | Mốc đã đóng | Ẩn mọi nút ghi của mốc |

`status = Infeasible` ở pha 2 nghĩa là **còn council slot chưa có phòng** — không chặn việc công bố lịch.

## `GET /schedule-runs/{id}`

**Quyền** `ProgramManager` · `FR-SCH-05` · *endpoint để **poll***

**Response `200`** — `ScheduleRun`

## `POST /schedule-runs/{id}/apply`

**Quyền** `ProgramManager` · `FR-SCH-06`

Biến phương án thành lịch thật: tạo hội đồng, council slot, lượt review, và **tính `LockAt`** cho mọi nhóm
được xếp.

**Áp dụng KHÔNG chuyển trạng thái mốc** — việc đó thuộc `POST /rounds/{id}/schedule/publish`. PM còn sửa tay
được trước khi mọi người nhận thông báo.

**Response `200`** — `ScheduleRun` *(với `isApplied = true`)*

**Lỗi riêng**

| HTTP | `code` | Khi nào | Frontend nên làm gì |
| --- | --- | --- | --- |
| 400 | `SCHEDULE_CONSTRAINT_VIOLATED` | Phương án hết hợp lệ với dữ liệu hiện tại, hoặc có nhóm đã có lượt; kèm `blockers` | Hiện `blockers`, mời PM chạy lại |
| 409 | `SCHEDULE_RUN_NOT_SUCCEEDED` | Lần chạy chưa `Succeeded`; kèm `currentStatus` | Chỉ bật nút Áp dụng khi `status = "Succeeded"` |
| 409 | `SCHEDULE_RUN_ALREADY_APPLIED` | Lần chạy này đã áp dụng | Tải lại danh sách lần chạy |
| 409 | `SCHEDULE_PHASE_ALREADY_APPLIED` | Pha này đã có lần chạy khác được áp dụng; kèm `runType`, `appliedRunId` | Hiện link tới lần chạy đã áp dụng |

**`blockers`** là mảng `{ constraint, message }`, trong đó `constraint` là `H1`…`H9`.

## `GET /rounds/{id}/councils`

**Quyền** `ProgramManager` · `FR-SCH-05`, `FR-SCH-07` · *không phân trang*

Dữ liệu của **bảng lịch** (`SCR-26`): hội đồng → slot → lượt, kèm phòng và giờ đã tính sẵn.

**Response `200`** — `Council[]`

## `POST /rounds/{id}/councils`

**Quyền** `ProgramManager` · `FR-SCH-07`

Lập hội đồng và xếp nhóm **thủ công**, qua **cùng bộ kiểm tra** với pha 1 — lập tay không phải đường tránh
ràng buộc cứng.

**Body**

| Field | Kiểu | Bắt buộc | Ràng buộc |
| --- | --- | --- | --- |
| `code` | `string` | — | ≤ 20 ký tự; bỏ trống = server sinh `C{thứ tự mốc}-{số hiệu}` |
| `members` | array | ✔ | Số người mỗi vai **khớp** thành phần hội đồng của mốc (`H9`); một người một vai |
| `members[].lecturerId` | `int` | ✔ | |
| `members[].councilRole` | `enum` | ✔ | `Chair` · `Reviewer` · `Secretary` |
| `assignments` | array | — | Bỏ trống = lập hội đồng trước, xếp nhóm sau |
| `assignments[].timeSlotId` | `int` | ✔ | Slot của chính mốc này; mỗi slot khai một lần |
| `assignments[].teamIds` | `int[]` | ✔ | **Thứ tự trong mảng là vị trí trong slot**; một nhóm chỉ xuất hiện một lần |

**Response `201`** — `Council` · header `Location: /api/v1/councils/{id}`

**Lỗi riêng**

| HTTP | `code` | Khi nào | Frontend nên làm gì |
| --- | --- | --- | --- |
| 400 | `SCHEDULE_CONSTRAINT_VIOLATED` | Vi phạm `H1`…`H9`; kèm `blockers` | Hiện từng blocker cạnh người hoặc nhóm gây ra nó |
| 400 | `TIME_SLOT_NOT_IN_ROUND` | Slot thuộc mốc khác | Tải lại bảng slot |
| 409 | `COUNCIL_CODE_TAKEN` | Mã đã có trong mốc; kèm `councilCode` | Gợi ý mã khác |
| 423 | `ROUND_CLOSED` | Mốc đã đóng | Ẩn mọi nút ghi |

## `GET /councils/{id}`

**Quyền** `ProgramManager` · `FR-SCH-07`

**Response `200`** — `Council`

## `PATCH /councils/{id}`

**Quyền** `ProgramManager` · `FR-SCH-07`

Sửa mã, hoặc thay **cả tập** thành viên — nhưng việc thay cả tập **chỉ được khi hội đồng chưa có lượt review
nào**. Hội đồng đã có lượt thì dùng `PUT /councils/{id}/members/{lecturerId}`: đường đó bắt buộc có lý do và
gửi thông báo.

**Body** — field `null` = **không đổi**.

| Field | Kiểu | Bắt buộc | Ràng buộc |
| --- | --- | --- | --- |
| `code` | `string` | — | ≤ 20 ký tự, không rỗng |
| `members` | array | — | Như `POST`; phải thoả `H9` |

**Response `200`** — `Council`

**Lỗi riêng**

| HTTP | `code` | Khi nào | Frontend nên làm gì |
| --- | --- | --- | --- |
| 400 | `SCHEDULE_CONSTRAINT_VIOLATED` | Tập thành viên mới không thoả `H9`; kèm `blockers` | Hiện blockers |
| 409 | `COUNCIL_CODE_TAKEN` | Mã đã có | Gợi ý mã khác |
| 409 | `COUNCIL_HAS_SESSIONS` | Hội đồng đã có lượt; kèm `sessionCount` | Dẫn sang đường thay một thành viên |
| 423 | `ROUND_CLOSED` | Mốc đã đóng | Ẩn nút |

## `DELETE /councils/{id}`

**Quyền** `ProgramManager` · `FR-SCH-07`

Chỉ xoá được hội đồng **chưa có lượt review nào**.

**Response `204`** — không có body

**Lỗi riêng**

| HTTP | `code` | Khi nào | Frontend nên làm gì |
| --- | --- | --- | --- |
| 409 | `COUNCIL_HAS_SESSIONS` | Còn lượt treo vào; kèm `sessionCount` | Yêu cầu chuyển hoặc huỷ các lượt đó trước |
| 423 | `ROUND_CLOSED` | Mốc đã đóng | Ẩn nút |

## `PUT /councils/{id}/members/{lecturerId}`

**Quyền** `ProgramManager` · `FR-SCH-13`

Thay **một** thành viên; người mới **giữ nguyên vai** của người cũ. Chỉ được khi **mọi** lượt của hội đồng
còn `Scheduled`. Hệ thống thông báo cho người cũ, người mới và các nhóm liên quan.

⚠ Việc thay người khi lượt đang `InProgress` **chưa được chốt** (SRS v1.0 §5.3 #10 (Report 3 bỏ)); hiện tại bị chặn.

**Body**

| Field | Kiểu | Bắt buộc | Ràng buộc |
| --- | --- | --- | --- |
| `newLecturerId` | `int` | ✔ | Khác `lecturerId` trong path |
| `reason` | `string` | ✔ | **Bắt buộc**, ≤ 500 ký tự |

**Response `200`** — `Council`

**Lỗi riêng**

| HTTP | `code` | Khi nào | Frontend nên làm gì |
| --- | --- | --- | --- |
| 400 | `SCHEDULE_CONSTRAINT_VIOLATED` | Người mới không rảnh (`H3`), trùng slot (`H4`), là GVHD của nhóm hội đồng chấm (`H6`), hoặc phá chính sách phản biện (`H7`); kèm `blockers` | Hiện blockers cạnh người được chọn |
| 409 | `COUNCIL_NOT_REPLACEABLE` | Hội đồng đã có lượt không còn `Scheduled`; kèm `blockingStatuses` | Khoá nút, giải thích rằng buổi đã bắt đầu |
| 423 | `ROUND_CLOSED` | Mốc đã đóng | Ẩn nút |

## `PUT /council-slots/{id}/room`

**Quyền** `ProgramManager` · `FR-SCH-09`

Gán hoặc bỏ phòng của **một** council slot, và đặt link họp. Tồn tại song song với pha 2 tự động vì phòng
được cấp dần, đôi khi từng phòng một.

**Body**

| Field | Kiểu | Bắt buộc | Ràng buộc |
| --- | --- | --- | --- |
| `roomId` | `int` | — | Phòng cần gán; phải `isActive` |
| `clearRoom` | `bool` | — | `true` = bỏ phòng. Không gửi cùng `roomId` |
| `meetingUrl` | `string` | — | ≤ 500 ký tự; `null` = không đổi |
| `clearMeetingUrl` | `bool` | — | `true` = bỏ link họp |

**Response `200`** — `CouncilSlot`

**Lỗi riêng**

| HTTP | `code` | Khi nào | Frontend nên làm gì |
| --- | --- | --- | --- |
| 400 | `ROOM_INACTIVE` | Phòng đang bị vô hiệu hoá; kèm `roomCode` | Lọc danh sách chọn theo `isActive` |
| 409 | `ROOM_OCCUPIED` | Phòng đã có hội đồng khác ở slot đó; kèm `roomCode` | Tải lại, hiện phòng còn trống |
| 423 | `ROUND_CLOSED` | Mốc đã đóng | Ẩn nút |

## `PUT /review-sessions/{id}/slot`

**Quyền** `ProgramManager` · `FR-SCH-07`, `FR-SCH-12`

Chuyển một lượt sang council slot khác và **tính lại `LockAt`** của nhóm. Dùng cùng bộ kiểm tra với pha 1.

**Body**

| Field | Kiểu | Bắt buộc | Ràng buộc |
| --- | --- | --- | --- |
| `councilId` | `int` | ✔ | Hội đồng đích, cùng mốc |
| `timeSlotId` | `int` | ✔ | Slot đích, cùng mốc |

**Response `200`** — `ReviewSessionChange`

**Lỗi riêng**

| HTTP | `code` | Khi nào | Frontend nên làm gì |
| --- | --- | --- | --- |
| 400 | `SCHEDULE_CONSTRAINT_VIOLATED` | Vi phạm `H1`…`H9` ở chỗ đến; kèm `blockers` | Hiện blockers, không cho kéo thả vào ô đó |
| 400 | `TIME_SLOT_NOT_IN_ROUND` | Slot thuộc mốc khác | Tải lại |
| 409 | `SESSION_ALREADY_COMPLETED` | Lượt đã đóng | Khoá ô đó trên bảng lịch |
| 409 | `SESSION_ALREADY_CANCELLED` | Lượt đã huỷ | Như trên |
| 409 | `COUNCIL_SLOT_CAPACITY_REACHED` | Slot đích đã đủ nhóm; kèm `capacity` | Hiện số chỗ còn lại của từng ô |
| 423 | `ROUND_CLOSED` | Mốc đã đóng | Ẩn nút |

**Bắt buộc xử lý `submissionKeptSealed = true`:** bộ minh chứng đã niêm phong nên `lockAt` **không đổi**.
Hiện cảnh báo rằng nhóm vẫn được chấm trên bản đã niêm phong, dù buổi review đã lùi lại.

## `POST /review-sessions/{id}/cancel`

**Quyền** `ProgramManager` · `FR-SCH-12`

Huỷ một lượt. **Lý do là bắt buộc** — nhóm bị huỷ lượt phải giải thích được tại sao mình không có kết quả ở
mốc đó. Hệ thống thông báo cho nhóm và hội đồng liên quan.

Điều kiện *"không huỷ khi quyết định của mốc đã `Approved`/`Published`"* **đã áp từ phiên bản 1.1.0**: một
quyết định đã chốt được giải thích bằng các quan sát ghi trong lượt này, nên huỷ lượt sẽ để lại một quyết
định không còn nguồn. Quyết định còn `Draft` hay `PendingApproval` **không** chặn.

**Body**

| Field | Kiểu | Bắt buộc | Ràng buộc |
| --- | --- | --- | --- |
| `reason` | `string` | ✔ | **Bắt buộc**, ≤ 500 ký tự |

**Response `200`** — `ReviewSessionChange` *(với `session.status = "Cancelled"`)*

**Lỗi riêng**

| HTTP | `code` | Khi nào | Frontend nên làm gì |
| --- | --- | --- | --- |
| 409 | `SESSION_ALREADY_COMPLETED` | Lượt đã đóng | Ẩn nút Huỷ |
| 409 | `SESSION_ALREADY_CANCELLED` | Lượt đã huỷ | Ẩn nút Huỷ |
| 409 | `SESSION_DECISION_ALREADY_APPROVED` | Quyết định của mốc cho nhóm này đã `Approved`/`Published`. `extensions.decisionStatus` nói trạng thái nào | Ẩn nút Huỷ và dẫn sang quyết định — phải mở lại quyết định trước |
| 423 | `ROUND_CLOSED` | Mốc đã đóng | Ẩn nút |

## `POST /rounds/{id}/schedule/publish`

**Quyền** `ProgramManager` · `FR-SCH-10`

Công bố lịch: thông báo cho **mọi** thành viên hội đồng và **mọi** thành viên nhóm, bảo đảm mọi nhóm có
`LockAt`, rồi chuyển mốc `Scheduling → Submission` — **đây là lúc cửa sổ nộp minh chứng mở ra**.

**Điều kiện về lịch:** mốc phải có lịch (một lần chạy pha 1 đã áp dụng, hoặc lịch lập tay), và lịch đó phải phủ
**mọi** nhóm không bị `Suspended`. Gán phòng **không** phải điều kiện.
Mọi mốc đứng trước trong cùng kỳ cũng phải `Closed` trước khi công bố lịch; nếu chưa,
`blockers` có `constraint = "roundChain.previousClosed"`.

**Response `200`** — `SchedulePublishResult`

**Lỗi riêng**

| HTTP | `code` | Khi nào | Frontend nên làm gì |
| --- | --- | --- | --- |
| 409 | `ROUND_NOT_SCHEDULING` | Mốc không ở `Scheduling`; kèm `roundStatus` | Khoá nút |
| 409 | `SCHEDULE_NOT_READY_TO_PUBLISH` | Chưa đủ điều kiện; kèm `blockers` | Hiện từng blocker |

`blockers` ở endpoint này dùng hai mã riêng, **không** phải `H1`…`H9`:

| `constraint` | Nghĩa |
| --- | --- |
| `SCHEDULE_MISSING` | Mốc chưa có lịch nào |
| `TEAMS_WITHOUT_SESSION` | Còn nhóm chưa có lượt; `message` liệt kê tối đa 10 mã đề tài |
| `roundChain.previousClosed` | Còn mốc đứng trước trong cùng kỳ chưa đóng |

## `GET /rooms`

**Quyền** `any` · `FR-SCH-08` · *không phân trang*

**Query**

| Field | Kiểu | Bắt buộc | Ràng buộc |
| --- | --- | --- | --- |
| `includeInactive` | `bool` | — | Mặc định `false`. Màn hình **gán phòng** để mặc định; màn hình **quản lý phòng** gửi `true` |

**Response `200`** — `Room[]` *(theo toà nhà rồi mã phòng)*

## `POST /rooms`

**Quyền** `ProgramManager` · `FR-SCH-08`

Thêm phòng được **bất kỳ lúc nào**, kể cả sau khi lịch đã công bố.

**Body**

| Field | Kiểu | Bắt buộc | Ràng buộc |
| --- | --- | --- | --- |
| `code` | `string` | ✔ | ≤ 20 ký tự; server cắt khoảng trắng hai đầu |
| `building` | `string` | — | ≤ 50 ký tự; chuỗi rỗng lưu thành `null` |

**Response `201`** — `Room` · header `Location: /api/v1/rooms/{id}`

**Lỗi riêng**

| HTTP | `code` | Khi nào | Frontend nên làm gì |
| --- | --- | --- | --- |
| 409 | `ROOM_CODE_TAKEN` | Mã phòng đã có; kèm `roomCode` | Hiện lỗi dưới ô mã |

## `PATCH /rooms/{id}`

**Quyền** `ProgramManager` · `FR-SCH-08`

**Không có `DELETE`** — FR-SCH-08 là *"vô hiệu hoá, không xoá"*: lịch của một mốc đã đóng vẫn phải đọc được
tên phòng.

**Body** — field `null` = **không đổi**.

| Field | Kiểu | Bắt buộc | Ràng buộc |
| --- | --- | --- | --- |
| `code` | `string` | — | ≤ 20 ký tự, không rỗng |
| `building` | `string` | — | ≤ 50 ký tự |
| `clearBuilding` | `bool` | — | `true` = gỡ toà nhà |
| `isActive` | `bool` | — | `false` = **vô hiệu hoá** |

**Response `200`** — `Room`

**Lỗi riêng**

| HTTP | `code` | Khi nào | Frontend nên làm gì |
| --- | --- | --- | --- |
| 409 | `ROOM_CODE_TAKEN` | Mã mới đã có; kèm `roomCode` | Hiện lỗi dưới ô mã |

## `GET /me/schedule`

**Quyền** `any` · `FR-SCH-11` · *không phân trang*

**Một** endpoint cho cả giảng viên và sinh viên: người dùng chỉ hỏi *"tôi phải có mặt ở đâu, lúc nào"*, và
`role` nói họ có mặt với vai gì. Không có tham số nào chỉ sang người khác.

**Query**

| Field | Kiểu | Bắt buộc | Ràng buộc |
| --- | --- | --- | --- |
| `roundId` | `int` | — | Lọc theo mốc; bỏ trống = mọi mốc |
| `includeCancelled` | `bool` | — | Mặc định `false`. Gửi `true` để người dùng hiểu vì sao một buổi họ từng thấy đã biến mất |

**Response `200`** — `MyScheduleItem[]` *(theo `startAt` tăng dần)*

Một người xuất hiện ở hai vai trong cùng một lượt sẽ nhận **hai dòng** — đó là hai việc khác nhau.

## TypeScript

```ts
// ── Enum ────────────────────────────────────────────────────────────────────────
export type ScheduleRunType = 'TeamScheduling' | 'RoomAssignment';
export type ScheduleAlgorithm = 'Greedy' | 'ILP' | 'GA' | 'Hybrid';
export type ScheduleRunStatus = 'Running' | 'Succeeded' | 'Infeasible' | 'Failed';
export type CouncilRole = 'Chair' | 'Reviewer' | 'Secretary';
export type ReviewSessionStatus = 'Scheduled' | 'InProgress' | 'Completed' | 'Cancelled';
export type ScheduleRole = CouncilRole | 'TeamLeader' | 'TeamMember';
export type HardConstraint = 'H1' | 'H2' | 'H3' | 'H4' | 'H5' | 'H6' | 'H7' | 'H8' | 'H9';

// ── Object ──────────────────────────────────────────────────────────────────────
export interface SlotTemplate {
  slotNumber: number;
  startTime: string; // "HH:mm", giờ địa phương
  endTime: string;
  isActive: boolean;
}

export interface TimeSlot {
  id: number;
  slotNumber: number;
  startAt: string;
  endAt: string;
}

export interface SlotAvailability extends TimeSlot {
  timeSlotId: number;
  isAvailable: boolean;
}

export interface LecturerAvailability {
  roundId: number;
  roundName: string;
  roundStatus: string;
  deadline: string | null;
  isOpen: boolean;
  selectedCount: number;
  slots: SlotAvailability[];
}

export interface TeamAvailability extends LecturerAvailability {
  teamId: number;
  projectCode: string;
  requiredSlotCount: number;
  registeredByStudentId: number | null;
  registeredAt: string | null;
}

export interface ScheduleRun {
  id: number;
  roundId: number;
  runType: ScheduleRunType;
  algorithm: ScheduleAlgorithm;
  status: ScheduleRunStatus;
  objectiveValue: number | null;
  unscheduledTeams: number | null;
  roomChanges: number | null;
  log: string | null;
  isApplied: boolean;
  appliedAt: string | null;
  triggeredByUserId: number;
  startedAt: string;
  finishedAt: string | null;
  councilCount: number;
  sessionCount: number;
}

export interface CouncilMember {
  lecturerId: number;
  lecturerCode: string;
  fullName: string;
  councilRole: CouncilRole;
}

export interface ReviewSession {
  id: number;
  roundId: number;
  teamId: number;
  projectCode: string;
  councilSlotId: number;
  position: number;
  startAt: string;
  endAt: string;
  status: ReviewSessionStatus;
  judgmentLockedAt: string | null;
  cancellationReason: string | null;
}

export interface CouncilSlot {
  id: number;
  timeSlotId: number;
  slotNumber: number;
  startAt: string;
  endAt: string;
  roomId: number | null;
  roomCode: string | null;
  building: string | null;
  meetingUrl: string | null;
  sessions: ReviewSession[];
}

export interface Council {
  id: number;
  roundId: number;
  code: string;
  scheduleRunId: number | null;
  members: CouncilMember[];
  slots: CouncilSlot[];
}

export interface ReviewSessionChange {
  session: ReviewSession;
  lockAt: string | null;
  submissionKeptSealed: boolean;
  notifiedUserCount: number;
}

export interface Room {
  id: number;
  code: string;
  building: string | null;
  isActive: boolean;
}

export interface MyScheduleItem {
  roundId: number;
  roundName: string;
  milestoneType: string;
  role: ScheduleRole;
  councilId: number;
  councilCode: string;
  reviewSessionId: number;
  teamId: number;
  projectCode: string;
  startAt: string;
  endAt: string;
  roomCode: string | null;
  building: string | null;
  meetingUrl: string | null;
  status: ReviewSessionStatus;
  councilMembers: CouncilMember[];
}

export interface SchedulePublishResult {
  roundId: number;
  roundStatus: string;
  publishedAt: string;
  sessionCount: number;
  notifiedLecturerCount: number;
  notifiedStudentCount: number;
  councilSlotsWithoutRoom: number;
  submissionsWithLockAt: number;
}

// ── Field phụ của envelope lỗi ──────────────────────────────────────────────────
export interface ScheduleBlocker {
  constraint: HardConstraint | 'SCHEDULE_MISSING' | 'TEAMS_WITHOUT_SESSION';
  message: string;
}

/** `SCHEDULE_CONSTRAINT_VIOLATED` và `SCHEDULE_NOT_READY_TO_PUBLISH`. */
export interface ScheduleConstraintProblem extends ApiProblem {
  blockers: ScheduleBlocker[];
}

// ── Request ─────────────────────────────────────────────────────────────────────
export interface ReplaceSlotTemplatesRequest { slots: SlotTemplate[]; }
export interface GenerateTimeSlotsRequest { reviewDates: string[]; }
export interface ReplaceAvailabilityRequest { timeSlotIds: number[]; }

export interface StartScheduleRunRequest {
  workloadBalanceWeight?: number;
  slotFillWeight?: number;
  consecutiveSlotWeight?: number;
  reviewDaySpreadWeight?: number;
  roomChangeWeight?: number;
  sameBuildingWeight?: number;
}

export interface CreateCouncilRequest {
  code?: string;
  members: { lecturerId: number; councilRole: CouncilRole }[];
  assignments: { timeSlotId: number; teamIds: number[] }[];
}

export interface UpdateCouncilRequest {
  code?: string;
  members?: { lecturerId: number; councilRole: CouncilRole }[];
}

export interface ReplaceCouncilMemberRequest { newLecturerId: number; reason: string; }
export interface MoveReviewSessionRequest { councilId: number; timeSlotId: number; }
export interface CancelReviewSessionRequest { reason: string; }

export interface AssignCouncilSlotRoomRequest {
  roomId?: number;
  clearRoom?: boolean;
  meetingUrl?: string;
  clearMeetingUrl?: boolean;
}

export interface CreateRoomRequest { code: string; building?: string; }

export interface UpdateRoomRequest {
  code?: string;
  building?: string;
  clearBuilding?: boolean;
  isActive?: boolean;
}
```

## Lịch sử phiên bản

| Phiên bản | Ngày | Thay đổi | Frontend cần làm |
| --- | --- | --- | --- |
| 1.1.2 | 2026-12-25 | PATCH: dời lượt sang hội đồng khác thì hội đồng **cũ** cũng nhận email và thông báo (`FR-SCH-12`); `notifiedUserCount` đếm cả họ | Không |
| 1.1.1 | 2026-12-24 | PATCH: ví dụ `Council` của Council 1.1 đổi sang 3 `Reviewer` cho khớp `BR-09` | Không |
| 1.1.0 | 2026-11-20 | `POST /review-sessions/{id}/cancel` thêm mã `SESSION_DECISION_ALREADY_APPROVED` *(409)* — tiêu chí của `FR-SCH-12` đã áp được sau khi module TRI có bảng `MilestoneDecisions` | Bắt thêm một mã 409 ở màn huỷ lượt *(`SCR-26`)*; ẩn nút Huỷ khi nhóm đã có quyết định đã chốt ở mốc đó |
| 1.0.0 | 2026-11-02 | Hiện thực 27 endpoint đầu tiên của module (`FR-SCH-01`…`13`). `assignments.councilMemberships` của `GET /auth/me` nay mang **dữ liệu thật** thay vì mảng rỗng | Dựng `SCR-16` *(phần khuôn slot)*, `SCR-24`, `SCR-25`, `SCR-26`, `SCR-30`, `SCR-31`, `SCR-52`. Dùng `councilMemberships` của `/auth/me` để vẽ menu của vai hội đồng |
