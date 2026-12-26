# OBS — Ghi nhận của các nguồn

| | |
| --- | --- |
| Phiên bản | **3.0.0** · 2026-12-26 |
| Trạng thái | ✅ **Đã hiện thực** — 20 endpoint, `FR-OBS-01`…`FR-OBS-11` |
| Quy ước chung | [README.md](README.md) — envelope, lỗi dùng chung, phân trang |

Đây là nơi **con người ghi lại thứ họ quan sát được**. Không có module này thì không còn gì để đối chiếu
với công cụ, và nền tảng trở thành "AI chấm điểm" — đúng thứ `BR-08` và `BR-22` cấm.

**Ba khoá chi phối cả module, và chúng xảy ra ở ba thời điểm khác nhau.** Đọc kỹ phần này trước khi gọi
endpoint đầu tiên: phần lớn mã lỗi của module là một trong ba khoá đang có hiệu lực.

| Khoá | Khi nào | Khoá cái gì | Mã lỗi |
| --- | --- | --- | --- |
| **Niêm phong** (`BR-40`) | Bộ minh chứng chuyển sang `Sealed` | Đánh giá **Internal** và bảng đóng góp thành chỉ đọc | `423 OBSERVATION_SEALED` |
| **Buổi hội đồng bắt đầu** (SRS §5.4 #9) | Lượt của nhóm chuyển sang `InProgress` | Điểm OGA: báo cáo 1–6 ở Hội đồng 1.1, báo cáo 7 ở Hội đồng 1.2 | `423 OGA_SCORES_LOCKED` |
| **Khoá đánh giá** (`BR-31`) | Hội đồng gọi `lock-judgments` | **Mở** bằng chứng Industry, và từ đó mỗi lần sửa đánh giá External phải kèm ghi chú | `400 JUDGMENT_NOTE_REQUIRED` |

Hai khoá đầu **đóng** dữ liệu lại; khoá thứ ba **mở** dữ liệu ra. Chúng bảo vệ cùng một điều từ hai phía:
không ai được sửa trụ của mình sau khi đã nhìn thấy trụ khác. Bỏ một trong ba thì ba nguồn không còn độc
lập, và mọi con số đồng thuận của TRI-2 chỉ còn là hai người nhìn cùng một dữ liệu.

**Ba chủ sở hữu khác nhau, đừng gộp.** Đánh giá Internal và điểm OGA là của `Lecturer +supervisor(team)`;
bảng đóng góp là của `Student +leader(team)` (`BR-05`); mọi thứ trong một buổi là của
`Lecturer +council(session)`. Đường **đọc** rộng hơn đường ghi, nhưng không như nhau với mọi vai:

| `GET` | Sinh viên của nhóm | GVHD của nhóm | Hội đồng của lượt | `ProgramManager` | `Admin` |
| --- | --- | --- | --- | --- | --- |
| `…/internal-judgments` | ✗ `403 FORBIDDEN_ROLE` | ✓ | ✓ | ✗ `403 FORBIDDEN_ROLE` | ✓ |
| `…/oga-scores` | ✗ `403 FORBIDDEN_ROLE` | ✓ | ✗ `404` — đọc qua hồ sơ minh chứng | ✗ `403 FORBIDDEN_ROLE` | ✓ |
| `…/dossier` | ✗ `403 FORBIDDEN_ROLE` | ✓ | ✓ phần `industry` bị che tới khi khoá đánh giá | ✗ `403 FORBIDDEN_ROLE` | ✓ |
| `…/individual-eligibility` | ✓ **chỉ dòng của chính mình**, kể cả leader | ✓ cả nhóm | ✓ cả nhóm | ✗ `403 FORBIDDEN_ROLE` | ✓ cả nhóm |
| `…/contributions` | ✓ cả nhóm | ✓ | ✓ | ✓ | ✓ |

Giảng viên không có phân công nào với nhóm nhận `404`, không phải `403`. Người mang cả hai role
`ProgramManager` và `Lecturer` thì ở bốn dòng PM bị chặn, và ở các đường đọc trong buổi (`external-judgments`,
`demo-results`, `demo-issues`, `attendance`), được xét như một giảng viên: đọc được khi là GVHD của nhóm hoặc ở
hội đồng của lượt theo đúng cột tương ứng, còn lại nhận `404`.

> ⚠ **Kênh realtime (SignalR) chưa hiện thực.** Mọi đường ghi biên bản đi qua REST như mô tả dưới đây —
> đó là thiết kế, không phải thiếu sót ([planned-endpoints.md](planned-endpoints.md): hub chỉ *phát lại*
> thay đổi, không ghi gì). Hệ quả cho frontend: **client phải tự nạp lại** `GET …/minutes` để thấy dòng
> của người khác, nên ngưỡng 2 giây của `NFR-03` chưa đạt được.

## Tóm tắt

| Method | Path | Quyền | Việc | Response | Màn hình |
| --- | --- | --- | --- | --- | --- |
| `GET` · `PUT` | `/rounds/{roundId}/teams/{teamId}/internal-judgments` | đọc: nhiều vai, **trừ sinh viên và `ProgramManager`** · ghi: `Lecturer +supervisor(team)` | Đánh giá trụ Internal | `200` `InternalJudgmentSet` | `SCR-35` |
| `GET` · `PUT` | `/rounds/{roundId}/teams/{teamId}/contributions` | đọc: nhiều vai · ghi: `Student +leader(team)` | Bảng đóng góp | `200` `ContributionSet` | `SCR-51` |
| `POST` | `/rounds/{roundId}/teams/{teamId}/contributions/confirm` | `Lecturer +supervisor(team)` | GVHD xác nhận bảng | `200` `ContributionSet` | `SCR-34` |
| `GET` · `PUT` | `/teams/{teamId}/oga-scores` | đọc: `+supervisor(team)` \| `Admin` · ghi: `Lecturer +supervisor(team)` | Điểm OGA | `200` `OgaScoreSet` | `SCR-35` |
| `GET` | `/rounds/{roundId}/teams/{teamId}/individual-eligibility` | nhiều vai, **trừ `ProgramManager`**; sinh viên chỉ nhận dòng của mình | Điều kiện cá nhân `A3`, `S1`, `S2` | `200` `IndividualEligibility[]` | `SCR-35` |
| `GET` | `/submissions/{submissionId}/dossier` | nhiều vai, **trừ sinh viên và `ProgramManager`** | Hồ sơ minh chứng | `200` `EvidenceDossier` | `SCR-42` |
| `GET` · `PUT` | `/review-sessions/{id}/external-judgments` | đọc: nhiều vai · ghi: `+council(session)` | Đánh giá trụ External | `200` `ExternalJudgmentSet` | `SCR-42` |
| `GET` · `PUT` | `/review-sessions/{id}/demo-results` | đọc: nhiều vai · ghi: `+council(session)` | Kết quả demo | `200` `DemoResultSet` | `SCR-42` |
| `GET` · `POST` · `PATCH` · `DELETE` | `/review-sessions/{id}/demo-issues` | đọc: nhiều vai · ghi: `+council(session)` | Lỗi demo | `200`/`201`/`204` | `SCR-42` |
| `GET` · `PUT` | `/review-sessions/{id}/attendance` | đọc: nhiều vai · ghi: `+council(session)` | Điểm danh | `200` `AttendanceSet` | `SCR-42` |
| `POST` | `/review-sessions/{id}/open` | `+council(session)`, Chủ tịch nếu mốc có vai đó | Mở buổi | `200` `ReviewSessionState` | `SCR-42` |
| `POST` | `/review-sessions/{id}/lock-judgments` | như trên | **Khoá đánh giá ban đầu** | `200` `ReviewSessionState` | `SCR-42` |
| `POST` | `/review-sessions/{id}/close` | như trên | Đóng buổi | `200` `ReviewSessionState` | `SCR-42` |
| `GET` · `POST` | `/review-sessions/{id}/minutes` | `+council(session)` | Biên bản | `200`/`201` | `SCR-42` |
| `PATCH` · `DELETE` | `/minutes/{entryId}` | `+council(session)` | Sửa, xoá một dòng biên bản | `200`/`204` | `SCR-42` |

`FR-OBS-09` (điều kiện cá nhân) **không có endpoint ghi**: nó được tính lại mỗi lần đọc từ điểm OGA và tỉ
lệ dự họp mà GVHD đã nhập.

Hai lệnh ghi nuôi nó — `PUT …/oga-scores` và `PUT …/internal-judgments` — còn **gửi cảnh báo** (`BR-39`): lưu xong mà
một sinh viên có điều kiện **mới** thành `false` thì chính sinh viên đó và mọi GVHD của nhóm nhận một thông báo
`EarlyWarning` ([rpt.md](rpt.md)). Lưu lại khi lý do không đổi thì không báo lặp; `null` (chưa đủ dữ liệu) không cảnh
báo; buổi Hội đồng 1.1 của nhóm đã bắt đầu thì thôi. Response của hai lệnh không đổi.

## Giá trị enum

| Enum | Giá trị |
| --- | --- |
| `status` *(của một ô đánh giá)* | `Declared` · `Confirmed` · `Recorded` · `Unavailable` · `null` *(chưa ghi gì)* |
| `valueType` | `Level` · `YesNo` · `Number` |
| `level` | `Pass` · `NeedsRevision` · `Fail` |
| `scope` *(của nhận định)* | `Team` · `Individual` |
| `sessionStatus` | `Scheduled` · `InProgress` · `Completed` · `Cancelled` |
| `demoResult` | `NotDemoed` · `Passed` · `Failed` |
| `severity` *(lỗi demo)* | `Minor` · `LogicError` · `ShowStopper` |
| `reasonCodes` | `oga_part_below_floor` · `oga_average_below_threshold` · `meeting_attendance_below_threshold` · `insufficient_data` |
| `myCouncilRole`, `actedByCouncilRole` | `Chair` · `Reviewer` · `Secretary` |

## Object

### `ClaimObservationSlot`

**Một Ô** trên màn hình ghi nhận: một nhận định × một sinh viên nếu nhận định là `Individual`.

> **Biểu mẫu do KHUNG quyết định, không do dữ liệu đã ghi quyết định.** Ô được trả về **cả khi chưa ai ghi
> gì** (`status = null`, `rowVersion = 0`) — nếu chỉ trả các dòng đã có thì người ghi không biết mình còn
> thiếu nhận định nào, và một nhận định bị bỏ quên sẽ đứng ở `Pending` cho tới giữa buổi hội đồng.

| Field | Kiểu | Null | Ý nghĩa |
| --- | --- | --- | --- |
| `claimDefinitionId` | `number` | | Gửi lại khi ghi |
| `claimCode` | `string` | | Ví dụ `C4` |
| `title` | `string` | | Nội dung nhận định |
| `category` | `string` | | `Condition` · `Criterion` |
| `valueType` | `string` | | Quyết định dùng `level`, `yesNo` hay `number` |
| `scope` | `string` | | `Individual` thì ô này gắn một sinh viên |
| `comparator`, `threshold` | `string`, `number` | ✓ | Ngưỡng của nhận định; hiện cạnh ô để người ghi biết mức đạt |
| `inputHint` | `string` | ✓ | **Người ghi nên nhìn vào đâu** — hiện làm placeholder |
| `standardRefs` | `array` | | Tiêu chuẩn nhận định neo vào: `{ id, standard, reference, note }` (`FR-FWK-03`). Rỗng khi không có |
| `studentId`, `studentName` | `number`, `string` | ✓ | `null` với nhận định cấp nhóm |
| `status` | `string` | ✓ | **`null` = chưa ghi gì** |
| `value` | `number` | ✓ | Giá trị đã mã hoá; dùng `level`/`yesNo`/`number` thay vì đọc nó |
| `level`, `yesNo`, `number` | | ✓ | **Một giá trị hiện ba cách** theo `valueType` — đúng một trong ba có giá trị |
| `note` | `string` | ✓ | Bắt buộc khi sửa đánh giá External đã khoá |
| `evidenceRefs` | `string` | ✓ | JSON: file, dòng, mục tài liệu, commit SHA |
| `recordedAt`, `recordedByUserId` | | ✓ | Ai ghi, lúc nào — phần "ai ghi nhận" của chuỗi 3 click (`NFR-14`) |
| `confirmedAt` | `string` *(date-time)* | ✓ | GVHD xác nhận lời khai của nhóm |
| `initialValue` | `number` | ✓ | **Chỉ trụ External, chỉ sau khi khoá** — giá trị trước khi thấy Industry (dữ liệu RQ2) |
| `rowVersion` | `number` | | `0` khi ô còn trống |

### `InternalJudgmentSet`

| Field | Kiểu | Null | Ý nghĩa |
| --- | --- | --- | --- |
| `roundId`, `teamId` | `number` | | |
| `isReadOnly` | `boolean` | | `true` = đã niêm phong (`BR-40`). Khoá toàn bộ biểu mẫu |
| `sealedAt` | `string` *(date-time)* | ✓ | |
| `claims` | `ClaimObservationSlot[]` | | |

### `ExternalJudgmentSet`

| Field | Kiểu | Null | Ý nghĩa |
| --- | --- | --- | --- |
| `reviewSessionId`, `roundId`, `teamId` | `number` | | |
| `sessionStatus` | `string` | | Ghi được chỉ khi `InProgress` |
| `judgmentLockedAt` | `string` *(date-time)* | ✓ | `null` = chưa khoá |
| `isIndustryVisible` | `boolean` | | `BR-31` |
| `claims` | `ClaimObservationSlot[]` | | |
| `industryEvidence` | `IndustryObservation[]` | ✓ | **`null` = chưa tới lúc bạn xem**; mảng rỗng = công cụ chưa tìm thấy gì. **Hai thứ khác nhau** |

### `IndustryObservation`

| Field | Kiểu | Null | Ý nghĩa |
| --- | --- | --- | --- |
| `claimDefinitionId`, `claimCode` | | | |
| `studentId` | `number` | ✓ | |
| `status`, `value`, `level` | | ✓ | `Unavailable` = công cụ không có số liệu (`BR-34`), **không phải** không đạt |
| `evidenceRefs` | `string` | ✓ | |
| `recordedAt` | `string` *(date-time)* | | |

### `ContributionSet` và `ContributionRow`

| Field | Kiểu | Null | Ý nghĩa |
| --- | --- | --- | --- |
| `roundId`, `teamId` | `number` | | |
| `totalSharePercent` | `number` | | Phải bằng `100` thì GVHD mới xác nhận được |
| `isConfirmed` | `boolean` | | `true` khi **mọi** dòng có dấu xác nhận |
| `supervisorConfirmedAt` | `string` *(date-time)* | ✓ | |
| `rows[].studentId`, `studentName`, `studentCode` | | ✓ | |
| `rows[].roleTitle` | `string` | | Ví dụ `Team Leader`, `BA/Tester` |
| `rows[].developmentWork`, `documentationWork` | `string` | ✓ | |
| `rows[].ownedPaths` | `string[]` | | Mẫu glob đã tách dòng. **Rỗng = nhận định `A1` không có bằng chứng Industry** |
| `rows[].manHours`, `sharePercent` | `number` | | |
| `rows[].note` | `string` | ✓ | Giải thích chênh lệch lớn giữa các thành viên |

### `OgaScoreSet`

| Field | Kiểu | Null | Ý nghĩa |
| --- | --- | --- | --- |
| `teamId` | `number` | | |
| `components[]` | | | `reportNo`, `name`, `weightPercent`, `minPartScore` — trọng số và điểm sàn **của kỳ** (`FR-ACD-07`) |
| `students[].currentOga` | `number` | ✓ | `BR-36`: Σ(trọng số × điểm) / Σ(trọng số) trên phần **đã chấm**. **`null` = chưa chấm phần nào**, không phải 0 |
| `students[].parts[]` | | | `reportNo`, `score` (`null` = chưa chấm), `isBelowMinimum`, `isLocked` |
| `students[].partsBelowMinimum` | `number[]` | | **Cảnh báo của `FR-OBS-03`** — hiện nổi bật |
| `lock.eligibilityCommitteeStartedAt` | `string` *(date-time)* | ✓ | Buổi Hội đồng 1.1 đã mở lúc nào |
| `lock.defenseCommitteeStartedAt` | `string` *(date-time)* | ✓ | Buổi Hội đồng 1.2 đã mở lúc nào |
| `lock.lockedReportNumbers` | `number[]` | | Phần **không sửa được nữa**. Khoá ô nhập theo danh sách này |

### `IndividualEligibility`

Ba điều kiện cá nhân của `SE-COMMITTEE-1.1`: `A3` (không phần OGA nào dưới sàn), `S1` (OGA hiện tại đạt
mức), `S2` (dự đủ buổi họp với GVHD — `BR-37`).

> **Mỗi điều kiện có BA kết quả, không hai**: `true` đạt, `false` không đạt, **`null` chưa đủ dữ liệu để
> kết luận**. Đừng hiển thị `null` thành "không đạt" — nó sẽ làm sinh viên nhận cảnh báo trượt chỉ vì GVHD
> chưa nhập xong. Và theo `BR-39`, sinh viên không đạt **vẫn dự Hội đồng 1.1**, nơi điều kiện được xét
> chính thức: đây là **cảnh báo**, không phải phán định.

**Sinh viên nhận mảng chỉ có dòng của chính mình**; các vai khác nhận một dòng cho mỗi thành viên nhóm.

| Field | Kiểu | Null | Ý nghĩa |
| --- | --- | --- | --- |
| `studentId`, `studentName`, `studentCode` | | ✓ | |
| `meetsOgaPartFloor` | `boolean` | ✓ | `A3` |
| `currentOga` | `number` | ✓ | |
| `meetsOgaAverage` | `boolean` | ✓ | `S1`; `null` khi khung chưa khai ngưỡng |
| `supervisorMeetingRate` | `number` | ✓ | Tỉ lệ dự họp **GVHD nhập tay** qua `FR-OBS-01`, không suy từ điểm danh buổi review |
| `meetsMeetingAttendance` | `boolean` | ✓ | `S2` |
| `isEligible` | `boolean` | | `true` khi **không** điều kiện nào `false`. Thiếu dữ liệu **không** làm mất tư cách |
| `reasonCodes` | `string[]` | | Mã lý do ổn định; dùng chung bởi thư và giao diện (`BR-39`) |

### `DemoResultSet`

| Field | Kiểu | Null | Ý nghĩa |
| --- | --- | --- | --- |
| `reviewSessionId`, `teamId` | `number` | | |
| `demoBuildSha` | `string` | ✓ | SHA bản demo hiển thị |
| `sealedCommitSha` | `string` | ✓ | Commit đã niêm phong |
| `isCommitMismatch` | `boolean` | ✓ | `BR-42`. **`null` = chưa so được** (thiếu một trong hai SHA) — khác `false` |
| `transactionCheckUseCaseIds` | `number[]` | | Ba use case hệ thống đề xuất kiểm transaction. **CỐ ĐỊNH cho một lượt** |
| `workflows[]` | | | `workflowId`, `code`, `title`, `demoResult`, `demoNote` |
| `useCases[].teamStatus` | `string` | | Trụ **Internal** — lời khai của nhóm |
| `useCases[].demoResult` | `string` | | Trụ **External** — thứ hội đồng thấy |
| `useCases[].isCompleted` | `boolean` | | `BR-33`: **chỉ `true` khi demo ĐẠT**, bất kể nhóm khai gì |
| `useCases[].isContradictedByDemo` | `boolean` | | Nhóm khai xong nhưng demo không đạt — **dòng đọc trước tiên** |
| `useCases[].isSelectedForTransactionCheck` | `boolean` | | |

### `DemoIssueSet`

| Field | Kiểu | Null | Ý nghĩa |
| --- | --- | --- | --- |
| `minorCount` | `number` | | Không nuôi nhận định nào |
| `logicErrorCount` | `number` | | Nuôi `B3` |
| `showStopperCount` | `number` | | Nuôi `B4` |
| `items[]` | | | `id`, `sequence`, `severity`, `title`, `stepsToReproduce`, `screenshotStorageKey`, `workflowId`, `recordedByLecturerId`, `recordedByName`, `createdAt`, `updatedAt` |

### `AttendanceSet`

| Field | Kiểu | Null | Ý nghĩa |
| --- | --- | --- | --- |
| `reviewSessionId`, `teamId` | `number` | | |
| `isComplete` | `boolean` | | **Điều kiện đóng buổi** — dùng để bật/tắt nút đóng |
| `rows[].isPresent` | `boolean` | ✓ | **`null` = chưa điểm danh người này** |
| `rows[].absenceReason` | `string` | ✓ | **Tuỳ chọn** — vắng không lý do vẫn ghi nhận được |
| `rows[].recordedAt` | `string` *(date-time)* | ✓ | |

### `ReviewSessionState`

| Field | Kiểu | Null | Ý nghĩa |
| --- | --- | --- | --- |
| `reviewSessionId`, `roundId`, `teamId` | `number` | | |
| `status` | `string` | | |
| `judgmentLockedAt` | `string` *(date-time)* | ✓ | |
| `actedByCouncilRole` | `string` | | Hành động được **quy cho** người vừa thực hiện |
| `snapshotCount` | `number` | | Số quan sát External vừa được chụp `initialValue`. `0` ở mở và đóng |
| `isIndustryVisible` | `boolean` | | `true` sau khi khoá — **client nạp lại** ma trận, dashboard Analytics và kết quả AI |

### `MinuteSet` và `MinuteEntry`

| Field | Kiểu | Null | Ý nghĩa |
| --- | --- | --- | --- |
| `isReadOnly` | `boolean` | | Lượt đã `Completed` hoặc `Cancelled`, **hoặc** quyết định của nhóm ở mốc đã `Approved` hay `Published` |
| `myCouncilRole` | `string` | | Vai của người đang đọc |
| `entries[].sequence` | `number` | | Thứ tự; **có thể có khoảng trống** (dòng đã xoá mềm) — hiển thị theo thứ tự mảng, đừng hiện số |
| `entries[].authorUserId`, `authorName` | | | Tác giả — `FR-TRI-06` nạp vào quyết định kèm tên |
| `entries[].lastEditedByUserId`, `lastEditedByName` | | ✓ | Khác tác giả = Chủ tịch/Thư ký đã sửa. **Hiện rõ** (`NFR-14`) |
| `entries[].rowVersion` | `number` | | Gửi lại qua `If-Match` |
| `entries[].canEdit` | `boolean` | | **Tính sẵn ở server** — đừng tự suy từ vai |

### `EvidenceDossier`

| Field | Kiểu | Null | Ý nghĩa |
| --- | --- | --- | --- |
| `submissionId`, `roundId`, `teamId`, `projectCode`, `milestoneType` | | | |
| `sealedAt`, `commitSha`, `isIncomplete` | | ✓ | `isIncomplete` = niêm phong khi còn thiếu tài liệu bắt buộc |
| `generatedAt` | `string` *(date-time)* | | |
| `traceability` | `TraceabilityMatrix` | | Dựng lại từ `FR-REG-10` — xem [reg.md](reg.md) |
| `useCases.registeredCount` | `number` | | Mẫu số là use case **đăng ký ở Report 3** (`B1`) |
| `useCases.completedCount`, `completionRate` | | ✓ | `BR-33`. **`null` = chưa đăng ký use case nào** (0/0 không phải 0%) |
| `useCases.mediumCompletedCount` | `number` | | 3–7 transaction, đã demo đạt (`B2`) |
| `useCases.claimedButNotVerifiedCount` | `number` | | Khoảng cách giữa lời hứa và thứ đã chứng minh được |
| `contributions` | `ContributionRow[]` | | |
| `observations` | `DossierObservation[]` | | Quan sát **đã chốt** của Internal và External |
| `individualEligibility` | `IndividualEligibility[]` | | `BR-39` |
| `isIndustryMasked` | `boolean` | | `BR-31` |
| `industry` | `DossierIndustry` | ✓ | **`null` khi bị che** |

### `DossierIndustry`

| Field | Kiểu | Null | Ý nghĩa |
| --- | --- | --- | --- |
| `observations` | `DossierObservation[]` | | Quan sát trụ Industry |
| `commitTimeline` | `{isoWeek, weekStart, commitCount}[]` | ✓ | Tính tới `sealedAt`, **không tới hiện tại** (`BR-19`). `weekStart` là `date` của thứ Hai đầu tuần — dùng nó để ghi nhãn |
| `commitShares` | `{studentId, declaredSharePercent, commitSharePercent, deltaPercent}[]` | ✓ | `deltaPercent` `null` khi thiếu một trong hai phía |
| `aiFindings` | `{checkKey, severity, summary}[]` | ✓ | Phát hiện của **lần chạy AI `Succeeded` gần nhất** của bộ (`FR-AI-03`), bỏ phát hiện đã `Dismissed`. **Mảng rỗng ≠ `null`**: rỗng = AI chạy xong và không nêu gì; `null` = chưa có lần chạy nào thành công, lý do ở `unavailableReason` (`BR-34`) |
| `unavailableReason` | `string` | ✓ | Nói rõ vì sao phần nào trống. Hiện như **ghi chú**, không như lỗi |

## `PUT /rounds/{roundId}/teams/{teamId}/internal-judgments`

**Quyền** `Lecturer +supervisor(team)` · `FR-OBS-01`

**Body**

| Field | Kiểu | Bắt buộc | Ràng buộc |
| --- | --- | --- | --- |
| `claims[].claimDefinitionId` | `number` | **Có** | Phải thuộc khung của mốc và có nguồn **ghi tay** ở trụ Internal |
| `claims[].studentId` | `number` | Tuỳ nhận định | Bắt buộc với `Individual`, **phải bỏ trống** với `Team` |
| `claims[].level` \| `yesNo` \| `number` | | Một trong ba | Theo `valueType` của nhận định |
| `claims[].unavailable` | `boolean` | Không | `true` = trụ này không có số liệu (`BR-34`). Khi đó ba field giá trị **phải bỏ trống** |
| `claims[].note`, `evidenceRefs` | `string` | Không | |

Gửi lại **cả bộ**, nhưng ô không có trong request thì **không bị xoá** — chỉ ô được gửi mới ghi.

**Response `200`** — `InternalJudgmentSet`

```json
{
  "success": true,
  "data": {
    "roundId": 3,
    "teamId": 7,
    "isReadOnly": false,
    "sealedAt": null,
    "claims": [
      {
        "claimDefinitionId": 41, "claimCode": "S2", "title": "Dự ≥ 80% buổi họp với GVHD",
        "category": "Condition", "valueType": "Number", "scope": "Individual",
        "comparator": "Gte", "threshold": 80, "inputHint": "Sổ điểm danh buổi họp",
        "studentId": 101, "studentName": "Lê Giang",
        "status": "Recorded", "value": 92, "level": null, "yesNo": null, "number": 92,
        "note": null, "evidenceRefs": null,
        "recordedAt": "2026-11-19T05:12:00Z", "recordedByUserId": 55,
        "confirmedAt": null, "initialValue": null, "rowVersion": 1
      }
    ]
  },
  "meta": { "traceId": "00-4bf9…", "timestamp": "2026-11-19T05:12:00Z", "pagination": null }
}
```

**Lỗi riêng**

| HTTP | `code` | Khi nào | Frontend nên làm gì |
| --- | --- | --- | --- |
| `423` | `OBSERVATION_SEALED` | Bộ minh chứng đã niêm phong (`BR-40`) | Chuyển cả biểu mẫu sang chỉ đọc và nói rõ **vì sao**: đánh giá Internal đóng tại niêm phong để không ai sửa trụ của mình sau khi thấy trụ khác. `extensions.sealedAt` có mốc |
| `400` | `CLAIM_NOT_IN_ROUND_FRAMEWORK` | Nhận định không thuộc khung của mốc | Nạp lại biểu mẫu — khung của mốc có thể vừa đổi |
| `400` | `CLAIM_SOURCE_NOT_MANUAL` | Trụ này của nhận định là nguồn dẫn xuất | Không hiện ô cho nhận định đó |
| `400` | `CLAIM_VALUE_INVALID` | Giá trị không đúng `valueType` | `extensions.claimValueType` nói kiểu cần gửi |
| `400` | `CLAIM_STUDENT_SCOPE_MISMATCH` | `studentId` không khớp `scope` | |

## `POST /rounds/{roundId}/teams/{teamId}/contributions/confirm`

**Quyền** `Lecturer +supervisor(team)` · `FR-OBS-01`

Không có body. Đóng dấu xác nhận lên **mọi** dòng của bảng.

**Lỗi riêng**

| HTTP | `code` | Khi nào | Frontend nên làm gì |
| --- | --- | --- | --- |
| `400` | `CONTRIBUTION_SHARE_SUM_INVALID` | Tổng tỉ lệ ≠ 100 (bảng rỗng cũng vào đây) | Hiện tổng hiện tại từ `extensions.totalSharePercent` và nhắc nhóm sửa trước |
| `423` | `OBSERVATION_SEALED` | Đã niêm phong | Như trên |

## `PUT /rounds/{roundId}/teams/{teamId}/contributions`

**Quyền** `Student +leader(team)` · `FR-OBS-02`

**Body**

| Field | Kiểu | Bắt buộc | Ràng buộc |
| --- | --- | --- | --- |
| `rows[].studentId` | `number` | **Có** | Bảng phải phủ **đúng** danh sách thành viên: không thiếu ai, không có người ngoài |
| `rows[].roleTitle` | `string` | **Có** | ≤ 100 ký tự |
| `rows[].developmentWork`, `documentationWork` | `string` | Không | ≤ 1000 ký tự |
| `rows[].ownedPaths` | `string` | Không | Mẫu glob, **mỗi dòng một mẫu**; ≤ 2000 ký tự |
| `rows[].manHours` | `number` | **Có** | ≥ 0 |
| `rows[].sharePercent` | `number` | **Có** | 0–100; **tổng phải bằng 100** |
| `rows[].note` | `string` | Không | ≤ 1000 ký tự |

Thay **cả bảng**: sửa từng dòng sẽ để bảng ở trạng thái tổng ≠ 100 giữa hai request. Dấu xác nhận của GVHD
mất theo — đúng, vì bảng đã đổi thì lời xác nhận cũ không còn nói về bảng này nữa.

**Lỗi riêng**

| HTTP | `code` | Khi nào | Frontend nên làm gì |
| --- | --- | --- | --- |
| `400` | `VALIDATION_FAILED` | Tổng ≠ 100, dòng trùng sinh viên, field quá dài | `errors` nói đúng field |
| `400` | `CONTRIBUTION_MEMBERS_MISMATCH` | Thiếu thành viên hoặc có người ngoài | `extensions.missingStudentIds` và `unexpectedStudentIds` |
| `423` | `OBSERVATION_SEALED` | Đã niêm phong | |

## `PUT /teams/{teamId}/oga-scores`

**Quyền** `Lecturer +supervisor(team)` · `FR-OBS-03`

**Body**

| Field | Kiểu | Bắt buộc | Ràng buộc |
| --- | --- | --- | --- |
| `scores[].studentId` | `number` | **Có** | Phải là thành viên nhóm |
| `scores[].reportNo` | `number` | **Có** | 1–7, và phải có trong cấu hình OGA của **kỳ** |
| `scores[].score` | `number` | **Có** | 0–10 |

> **Gửi một điểm thuộc phần đã khoá thì CẢ request bị từ chối**, không phải chỉ bỏ qua điểm đó: GVHD đang
> nhập một bảng, và lưu một phần trong khi im lặng bỏ phần còn lại sẽ để họ tin là đã nhập xong.

**Lỗi riêng**

| HTTP | `code` | Khi nào | Frontend nên làm gì |
| --- | --- | --- | --- |
| `423` | `OGA_SCORES_LOCKED` | Buổi hội đồng của nhóm đã bắt đầu | `extensions.lockedReportNumbers` và `ogaLockedAt` — khoá đúng những ô đó, giữ các ô còn lại |
| `409` | `OGA_COMPONENTS_NOT_CONFIGURED` | Kỳ chưa khai bảy phần OGA | Dẫn sang màn hình cấu hình kỳ; đây là việc của **Program Manager** (`FR-ACD-07`) |
| `400` | `OGA_COMPONENT_NOT_IN_TERM` | Gửi phần không có trong cấu hình kỳ | Nạp lại `components` |
| `400` | `ATTENDANCE_STUDENT_NOT_IN_TEAM` | Gửi điểm cho người ngoài nhóm | |

## `PUT /review-sessions/{id}/external-judgments`

**Quyền** `Lecturer +council(session)` · `FR-OBS-04`

Body giống `internal-judgments`. Ghi được **cả trước và sau** khi khoá, nhưng hai bên khác nhau:

- **Trước khi khoá** — ghi tự do.
- **Sau khi khoá** — mỗi lần đổi giá trị **phải kèm `note`**, và `initialValue` giữ nguyên. Cặp
  `initialValue` / `value` cộng ghi chú chính là dữ liệu RQ2 của đề tài.

**Lỗi riêng**

| HTTP | `code` | Khi nào | Frontend nên làm gì |
| --- | --- | --- | --- |
| `409` | `REVIEW_SESSION_NOT_IN_PROGRESS` | Lượt chưa mở hoặc đã đóng | Nhắc mở buổi trước; `extensions.sessionStatus` nói trạng thái hiện tại |
| `400` | `JUDGMENT_NOTE_REQUIRED` | Sửa sau khi khoá mà không ghi chú | **Mở ô ghi chú và bắt buộc nhập**, nói rõ: bằng chứng nào làm hội đồng đổi phán định |

## `PUT /review-sessions/{id}/demo-results`

**Quyền** `Lecturer +council(session)` · `FR-OBS-05`

**Body**

| Field | Kiểu | Bắt buộc | Ràng buộc |
| --- | --- | --- | --- |
| `demoBuildSha` | `string` | Không | 40 ký tự hex. Bỏ trống thì **giữ giá trị cũ** |
| `workflows[].workflowId`, `demoResult`, `demoNote` | | | `demoResult` ∈ `NotDemoed`/`Passed`/`Failed` |
| `useCases[].useCaseId`, `demoResult`, `demoTransactionsVerified` | | | |

**Lệch SHA không bị chặn** (`BR-42`): response trả `isCommitMismatch = true` để hội đồng hỏi nhóm, nhưng
họ vẫn phải ghi được thứ họ thấy.

**Lỗi riêng**

| HTTP | `code` | Khi nào | Frontend nên làm gì |
| --- | --- | --- | --- |
| `400` | `DEMO_TARGET_NOT_IN_TEAM` | Use case hoặc workflow không thuộc nhóm của lượt | Nạp lại danh sách |
| `409` | `REVIEW_SESSION_NOT_IN_PROGRESS` | | |

## `POST` · `PATCH` · `DELETE` `/review-sessions/{id}/demo-issues`

**Quyền** `Lecturer +council(session)` · `FR-OBS-06`

**Body** (`POST` và `PATCH`)

| Field | Kiểu | Bắt buộc | Ràng buộc |
| --- | --- | --- | --- |
| `severity` | `string` | **Có** | `Minor` · `LogicError` · `ShowStopper` |
| `title` | `string` | **Có** | ≤ 300 ký tự |
| `stepsToReproduce` | `string` | Không | ≤ 2000 ký tự |
| `screenshotStorageKey` | `string` | Không | ≤ 500 ký tự |
| `workflowId` | `number` | Không | Phải thuộc nhóm của lượt |

**Mọi thành viên hội đồng của lượt** sửa và xoá được, không chỉ người đã ghi: một buổi demo diễn ra nhanh,
và nâng mức độ một lỗi sau khi thấy nó lặp lại là chuyện thường. `DELETE` là xoá **cứng** — một lỗi ghi
nhầm chưa bao giờ là phán định, và giữ nó lại sẽ làm số đếm của `B3`/`B4` sai; nội dung vẫn còn trong
`AuditLogs`.

## `PUT /review-sessions/{id}/attendance`

**Quyền** `Lecturer +council(session)` · `FR-OBS-07`

| Field | Kiểu | Bắt buộc | Ràng buộc |
| --- | --- | --- | --- |
| `rows[].studentId` | `number` | **Có** | Phải là thành viên nhóm của lượt |
| `rows[].isPresent` | `boolean` | **Có** | |
| `rows[].absenceReason` | `string` | Không | ≤ 500 ký tự. **Vắng không lý do vẫn ghi nhận được** |

> **Đừng nhầm với nhận định `S2`.** Đây là điểm danh **buổi review** (dữ liệu của `C5`, trụ External). Tỉ
> lệ dự họp với GVHD của `S2` là một con số GVHD nhập tay qua `FR-OBS-01`, thuộc trụ Internal.

## `POST /review-sessions/{id}/open` · `/lock-judgments` · `/close`

**Quyền** `Lecturer +council(session)`; ở mốc khai có vai `Chair` thì **chỉ Chủ tịch** · `FR-OBS-10`

Không có body. **Thứ tự không đảo được**: mở → khoá đánh giá → đóng.

| Thao tác | Điều kiện | Làm gì |
| --- | --- | --- |
| `open` | Bộ minh chứng đã `Sealed`; lượt đang `Scheduled` | → `InProgress` |
| `lock-judgments` | Lượt `InProgress`; chưa khoá lần nào | Ghi mốc khoá → **chụp `initialValue`** → **mới** mở bằng chứng Industry |
| `close` | Đã khoá **và** đã điểm danh đủ | → `Completed`. **Không mở lại được** |

Ở mốc không khai vai `Chair` (mặc định: Review 1, Review 2, Council 1.1) thì **mọi thành viên hội đồng** điều khiển được,
và hành động được quy cho chính người đó qua `actedByCouncilRole`.

**Lỗi riêng**

| HTTP | `code` | Khi nào | Frontend nên làm gì |
| --- | --- | --- | --- |
| `409` | `SUBMISSION_NOT_SEALED` | Mở buổi khi bộ chưa niêm phong | Nói rõ `BR-19`: hội đồng, công cụ và nhóm phải nhìn cùng một bộ tài liệu |
| `409` | `REVIEW_SESSION_NOT_OPENABLE` | Lượt đã `Completed` hoặc `Cancelled` | `detail` phân biệt hai trường hợp |
| `409` | `JUDGMENTS_ALREADY_LOCKED` | Khoá lần thứ hai | Nạp lại trạng thái buổi — ai đó vừa khoá |
| `409` | `JUDGMENTS_NOT_LOCKED` | Đóng buổi khi chưa khoá | Khoá trước |
| `409` | `ATTENDANCE_INCOMPLETE` | Đóng buổi khi chưa điểm danh đủ | `extensions.missingStudentIds` — nhảy tới tab điểm danh |
| `403` | `FORBIDDEN_ASSIGNMENT` | Không phải Chủ tịch ở mốc có vai đó | Ẩn ba nút này với vai khác |

**Sau `lock-judgments` thành công**, client **nạp lại ba thứ vừa được mở** (`BR-31`): ma trận triangulation,
dashboard Analytics ([anl.md](anl.md)) và kết quả AI.

## `GET` · `POST` `/review-sessions/{id}/minutes` · `PATCH` · `DELETE` `/minutes/{entryId}`

**Quyền** `Lecturer +council(session)` · `FR-OBS-11`

**Body** (`POST`, `PATCH`)

| Field | Kiểu | Bắt buộc | Ràng buộc |
| --- | --- | --- | --- |
| `content` | `string` | **Có** | ≤ 2000 ký tự |

**`If-Match` là BẮT BUỘC ở `PATCH` và `DELETE`** — gửi `rowVersion` của dòng bạn đang nhìn. Chấp nhận cả
`"3"` lẫn `3`.

| Ai | Sửa, xoá được dòng nào |
| --- | --- |
| Tác giả | Dòng của chính mình |
| `Chair`, `Secretary` | **Mọi** dòng — và mỗi lần như vậy được ghi vào `lastEditedByUserId` |

Xoá là **xoá mềm**: dòng biến mất khỏi biên bản nhưng còn trong `AuditLogs`. Một dòng đã bị người khác đọc
trong buổi không được biến mất khỏi dấu vết.

**Lỗi riêng**

| HTTP | `code` | Khi nào | Frontend nên làm gì |
| --- | --- | --- | --- |
| `428` | `PRECONDITION_REQUIRED` | Thiếu `If-Match` | Lỗi lập trình phía client — luôn gửi `rowVersion` nhận được từ `GET` |
| `409` | `MINUTE_ENTRY_CONFLICT` | Dòng đã bị người khác sửa | **Không ghi đè.** `extensions.currentContent` và `currentRowVersion` có nội dung hiện hành — hiện cạnh bản của người dùng để họ đối chiếu rồi gửi lại |
| `409` | `MINUTES_READ_ONLY` | Lượt đã `Completed` hoặc `Cancelled` | Chuyển biên bản sang chỉ đọc |
| `423` | `MINUTES_LOCKED_BY_DECISION` | Quyết định của nhóm ở mốc đã `Approved` hoặc `Published`, kể cả khi lượt còn `InProgress` | Chuyển biên bản sang chỉ đọc và nói rõ quyết định đã được duyệt |
| `403` | `FORBIDDEN_ASSIGNMENT` | Sửa dòng của người khác mà không phải Chủ tịch/Thư ký | Dùng `canEdit` của từng dòng để ẩn nút trước |

## `GET /submissions/{submissionId}/dossier`

**Quyền** `+supervisor(team)` \| `+council(session)` \| `Admin` · `FR-OBS-08`

**Sinh viên nhận `403 FORBIDDEN_ROLE`, kể cả với bộ của chính nhóm mình**: hồ sơ mang phát hiện của AI và quan
sát đã chốt, thứ họ chỉ được thấy sau khi quyết định công bố (`BR-23`). Màn của họ là `GET /me/results`
([rpt.md](rpt.md)). **PM cũng nhận `403 FORBIDDEN_ROLE`** (`SCR-41`): hồ sơ mang cả đánh giá Internal và OGA.

**Lỗi riêng**

| HTTP | `code` | Khi nào | Frontend nên làm gì |
| --- | --- | --- | --- |
| `409` | `DOSSIER_NOT_AVAILABLE` | Bộ chưa niêm phong | Nói rõ hồ sơ được sinh **sau** niêm phong, để mọi người đọc cùng một bản |

**Thành viên hội đồng chưa khoá đánh giá VẪN nhận hồ sơ**, chỉ thiếu phần `industry` (`null`, kèm
`isIndustryMasked = true`). Khác ba endpoint của [anl.md](anl.md), nơi họ nhận `403` — ở đây hồ sơ là thứ
họ **phải** đọc để chuẩn bị buổi, nên chặn cả hồ sơ sẽ làm họ không chuẩn bị được gì.

## TypeScript

```ts
export type ClaimValueType = 'Level' | 'YesNo' | 'Number';
export type ClaimLevel = 'Pass' | 'NeedsRevision' | 'Fail';
export type ClaimScope = 'Team' | 'Individual';
export type ObservationStatus = 'Declared' | 'Confirmed' | 'Recorded' | 'Unavailable';
export type ReviewSessionStatus = 'Scheduled' | 'InProgress' | 'Completed' | 'Cancelled';
export type DemoResult = 'NotDemoed' | 'Passed' | 'Failed';
export type DemoIssueSeverity = 'Minor' | 'LogicError' | 'ShowStopper';
export type CouncilRole = 'Chair' | 'Reviewer' | 'Secretary';

export type EligibilityReasonCode =
  | 'oga_part_below_floor'
  | 'oga_average_below_threshold'
  | 'meeting_attendance_below_threshold'
  | 'insufficient_data';

export interface ClaimObservationSlot {
  claimDefinitionId: number;
  claimCode: string;
  title: string;
  category: string;
  valueType: ClaimValueType;
  scope: ClaimScope;
  comparator: string | null;
  threshold: number | null;
  inputHint: string | null;
  standardRefs: { id: number; standard: string; reference: string; note: string | null }[];
  studentId: number | null;
  studentName: string | null;
  status: ObservationStatus | null;
  value: number | null;
  level: ClaimLevel | null;
  yesNo: boolean | null;
  number: number | null;
  note: string | null;
  evidenceRefs: string | null;
  recordedAt: string | null;
  recordedByUserId: number | null;
  confirmedAt: string | null;
  initialValue: number | null;
  rowVersion: number;
}

/** Gửi lên khi ghi một ô (FR-OBS-01, FR-OBS-04). */
export interface ManualJudgmentInput {
  claimDefinitionId: number;
  studentId?: number | null;
  level?: ClaimLevel | null;
  yesNo?: boolean | null;
  number?: number | null;
  unavailable: boolean;
  note?: string | null;
  evidenceRefs?: string | null;
}

export interface InternalJudgmentSet {
  roundId: number;
  teamId: number;
  isReadOnly: boolean;
  sealedAt: string | null;
  claims: ClaimObservationSlot[];
}

export interface IndustryObservation {
  claimDefinitionId: number;
  claimCode: string;
  studentId: number | null;
  status: ObservationStatus;
  value: number | null;
  level: ClaimLevel | null;
  evidenceRefs: string | null;
  recordedAt: string;
}

export interface ExternalJudgmentSet {
  reviewSessionId: number;
  roundId: number;
  teamId: number;
  sessionStatus: ReviewSessionStatus;
  judgmentLockedAt: string | null;
  isIndustryVisible: boolean;
  claims: ClaimObservationSlot[];
  /** null = chưa tới lúc được xem (BR-31); [] = công cụ chưa tìm thấy gì. */
  industryEvidence: IndustryObservation[] | null;
}

export interface ContributionRow {
  studentId: number;
  studentName: string;
  studentCode: string | null;
  roleTitle: string;
  developmentWork: string | null;
  documentationWork: string | null;
  ownedPaths: string[];
  manHours: number;
  sharePercent: number;
  note: string | null;
}

export interface ContributionSet {
  roundId: number;
  teamId: number;
  totalSharePercent: number;
  isConfirmed: boolean;
  supervisorConfirmedAt: string | null;
  rows: ContributionRow[];
}

export interface ContributionInput {
  studentId: number;
  roleTitle: string;
  developmentWork?: string | null;
  documentationWork?: string | null;
  ownedPaths?: string | null;
  manHours: number;
  sharePercent: number;
  note?: string | null;
}

export interface OgaScoreSet {
  teamId: number;
  components: {
    reportNo: number;
    name: string;
    weightPercent: number;
    minPartScore: number;
  }[];
  students: {
    studentId: number;
    studentName: string;
    studentCode: string | null;
    parts: { reportNo: number; score: number | null; isBelowMinimum: boolean; isLocked: boolean }[];
    currentOga: number | null;
    partsBelowMinimum: number[];
  }[];
  lock: {
    eligibilityCommitteeStartedAt: string | null;
    defenseCommitteeStartedAt: string | null;
    lockedReportNumbers: number[];
  };
}

export interface OgaScoreInput {
  studentId: number;
  reportNo: number;
  score: number;
}

export interface IndividualEligibility {
  studentId: number;
  studentName: string;
  studentCode: string | null;
  meetsOgaPartFloor: boolean | null;
  currentOga: number | null;
  meetsOgaAverage: boolean | null;
  supervisorMeetingRate: number | null;
  meetsMeetingAttendance: boolean | null;
  isEligible: boolean;
  reasonCodes: EligibilityReasonCode[];
}

export interface DemoResultSet {
  reviewSessionId: number;
  teamId: number;
  demoBuildSha: string | null;
  sealedCommitSha: string | null;
  /** null = chưa so được (thiếu một trong hai SHA) — khác false. */
  isCommitMismatch: boolean | null;
  transactionCheckUseCaseIds: number[];
  workflows: {
    workflowId: number;
    code: string;
    title: string;
    demoResult: DemoResult;
    demoNote: string | null;
  }[];
  useCases: {
    useCaseId: number;
    code: string;
    name: string;
    teamStatus: string;
    demoResult: DemoResult;
    demoTransactionsVerified: boolean | null;
    transactionCount: number;
    isSelectedForTransactionCheck: boolean;
    isCompleted: boolean;
    isContradictedByDemo: boolean;
  }[];
}

export interface DemoIssueSet {
  reviewSessionId: number;
  minorCount: number;
  logicErrorCount: number;
  showStopperCount: number;
  items: {
    id: number;
    sequence: number;
    severity: DemoIssueSeverity;
    title: string;
    stepsToReproduce: string | null;
    screenshotStorageKey: string | null;
    workflowId: number | null;
    recordedByLecturerId: number;
    recordedByName: string;
    createdAt: string;
    updatedAt: string;
  }[];
}

export interface AttendanceSet {
  reviewSessionId: number;
  teamId: number;
  isComplete: boolean;
  rows: {
    studentId: number;
    studentName: string;
    studentCode: string | null;
    isPresent: boolean | null;
    absenceReason: string | null;
    recordedAt: string | null;
  }[];
}

export interface AttendanceInput {
  studentId: number;
  isPresent: boolean;
  absenceReason?: string | null;
}

export interface ReviewSessionState {
  reviewSessionId: number;
  roundId: number;
  teamId: number;
  status: ReviewSessionStatus;
  judgmentLockedAt: string | null;
  actedByCouncilRole: CouncilRole;
  snapshotCount: number;
  isIndustryVisible: boolean;
}

export interface MinuteEntry {
  id: number;
  sequence: number;
  authorUserId: number;
  authorName: string;
  content: string;
  createdAt: string;
  updatedAt: string;
  lastEditedByUserId: number | null;
  lastEditedByName: string | null;
  rowVersion: number;
  canEdit: boolean;
}

export interface MinuteSet {
  reviewSessionId: number;
  isReadOnly: boolean;
  myCouncilRole: CouncilRole;
  entries: MinuteEntry[];
}

export interface DossierObservation {
  claimCode: string;
  title: string;
  source: 'Internal' | 'External' | 'Industry';
  origin: string;
  status: ObservationStatus;
  studentId: number | null;
  value: number | null;
  level: ClaimLevel | null;
  note: string | null;
}

export interface DossierIndustry {
  observations: DossierObservation[];
  commitTimeline: { isoWeek: number; weekStart: string; commitCount: number }[] | null;
  commitShares: {
    studentId: number;
    declaredSharePercent: number;
    commitSharePercent: number | null;
    deltaPercent: number | null;
  }[] | null;
  /** Lần chạy AI Succeeded gần nhất; `[]` = đã chạy, không nêu gì; `null` = chưa chạy được. */
  aiFindings: { checkKey: string; severity: string; summary: string }[] | null;
  unavailableReason: string | null;
}

export interface EvidenceDossier {
  submissionId: number;
  roundId: number;
  teamId: number;
  projectCode: string;
  milestoneType: string;
  sealedAt: string;
  commitSha: string | null;
  isIncomplete: boolean;
  generatedAt: string;
  traceability: unknown; // TraceabilityMatrix — xem reg.md
  useCases: {
    registeredCount: number;
    completedCount: number;
    completionRate: number | null;
    mediumCompletedCount: number;
    claimedButNotVerifiedCount: number;
  };
  contributions: ContributionRow[];
  observations: DossierObservation[];
  individualEligibility: IndividualEligibility[];
  isIndustryMasked: boolean;
  /** null khi bị che (BR-31). */
  industry: DossierIndustry | null;
}
```

## Lịch sử phiên bản

| Phiên bản | Ngày | Thay đổi | Frontend cần làm |
| --- | --- | --- | --- |
| 1.0.0 | 2026-11-19 | Hiện thực 20 endpoint đầu tiên của module (`FR-OBS-01`…`11`). Kênh realtime của `FR-OBS-11` chưa có — client tự nạp lại biên bản | Không |
| 1.0.1 | 2026-11-19 | PATCH: sửa cột *Màn hình* của bảng Tóm tắt cho khớp SRS §3.1.2 (trước đó lệch mã SCR) | Không — chỉ đổi mã màn trong tài liệu |
| 1.1.0 | 2026-11-23 | `aiFindings` của hồ sơ minh chứng (`FR-OBS-08`) **không còn luôn `null`**: nó đọc phát hiện của lần chạy AI `Succeeded` gần nhất của bộ (`FR-AI-03`), bỏ phát hiện đã `Dismissed`. `unavailableReason` nay tách hai phần — số liệu commit và kết quả AI có lý do riêng, vì AI chạy được cả khi nhóm chưa khai repository. `BR-31` không đổi: cả phần `industry` vẫn bị che với hội đồng trước khi khoá đánh giá | Hiện danh sách `aiFindings` ở phần Industry, và phân biệt **mảng rỗng** (*"AI đã chạy, không nêu vấn đề"*) với **`null`** (*hiện `unavailableReason`*). Gộp hai thứ đó là nói sai với hội đồng |
| 1.1.1 | 2026-12-24 | PATCH: Council 1.1 nay mặc định không có vai `Chair` (`BR-09`), nên mọi thành viên hội đồng mở, khoá và đóng được buổi — như Review 1 và Review 2. Luật không đổi: vẫn đọc `councilRoles` của mốc | Không, nếu nút điều khiển đã ẩn hiện theo `councilRoles` |
| 1.2.0 | 2026-12-24 | `commitTimeline` của hồ sơ minh chứng (`FR-OBS-08`) có thêm `weekStart`, thứ Hai đầu tuần | Ghi nhãn biểu đồ bằng `weekStart` thay cho `isoWeek` |
| 2.0.0 | 2026-12-25 | **⚠ Phá vỡ tương thích** với tài khoản sinh viên, theo bảng quyền màn hình của SRS §3.1.3 (`SCR-35`, `SCR-41`): `GET …/internal-judgments`, `GET …/oga-scores` và `GET …/dossier` trả `403 FORBIDDEN_ROLE` thay vì `200`; `GET …/individual-eligibility` chỉ còn dòng của chính người gọi thay vì cả nhóm. Các vai khác không đổi. Thêm mã `423 MINUTES_LOCKED_BY_DECISION` cho `POST` · `PATCH` · `DELETE` biên bản, và `isReadOnly` của `MinuteSet` tính cả quyết định đã duyệt (`FR-OBS-11`). Ghi điểm OGA hoặc tỉ lệ dự họp nay gửi thông báo `EarlyWarning` khi điều kiện cá nhân mới không đạt (`FR-OBS-09`) | Màn của sinh viên đừng gọi ba endpoint đầu (tính tới bản này chưa màn nào gọi). Màn biên bản: xử lý `423` như `MINUTES_READ_ONLY` nhưng hiện lý do riêng |
| 2.1.0 | 2026-12-25 | Ô ghi nhận Internal và External thêm `standardRefs` (`FR-FWK-03`) | Hiện ở hộp thoại ghi nhận |
| 3.0.0 | 2026-12-26 | **⚠ Phá vỡ tương thích** với `ProgramManager`, theo bảng quyền màn hình của SRS §3.1.3 (`SCR-35`, `SCR-41`, `SCR-42`): `GET …/internal-judgments`, `GET …/oga-scores`, `GET …/individual-eligibility` và `GET …/dossier` trả `403 FORBIDDEN_ROLE` thay vì `200`. PM kiêm giảng viên không có phân công với nhóm nhận `404` ở bốn đường đó và ở `external-judgments`, `demo-results`, `demo-issues`, `attendance`; PM kiêm GVHD của nhóm vẫn đọc được. Các vai khác không đổi | Bỏ màn *Đánh giá Internal* khỏi khu của PM (đã làm) |
