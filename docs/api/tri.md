# TRI — Triangulation và quyết định

| | |
| --- | --- |
| Phiên bản | **2.0.0** · 2026-12-26 |
| Trạng thái | ✅ **Đã hiện thực** — 24 mục tài liệu (28 action), `FR-TRI-01`…`FR-TRI-14` |
| Quy ước chung | [README.md](README.md) — envelope, lỗi dùng chung, phân trang |

Đây là lõi của hệ thống; mười một module kia tồn tại để cấp dữ liệu cho nó. **Ba luật của module,
và cả ba được ép ở backend** (SRS §3.12):

1. **Không bình quân ba trụ.** Hai trụ nói `Pass` và một trụ nói `Fail` KHÔNG thành
   `NeedsRevision` — đó là một **xung đột** mà hội đồng phải đọc minh chứng rồi chốt (`FR-TRI-04`).
2. **Giá trị `External` thắng khi các nguồn đồng thuận** (`BR-33`).
3. **Hội đồng không chọn kết luận tốt hơn gợi ý** (`BR-28`) — `400 OUTCOME_BETTER_THAN_SUGGESTED`.
   SRS nói nguyên văn *"enforced by the backend"*, nên giao diện **không** được biến nó thành cảnh
   báo bỏ qua được.

**Ba điều quyết định hình dạng giao diện:**

- **Cột Industry bị che với thành viên hội đồng tới khi khoá đánh giá** (`BR-31`). Ô vẫn được trả
  ra với `masked: true` và mọi field giá trị `null` — hiện nó như một ô *"mở sau khi khoá"*, đừng
  bỏ hẳn, nếu không hội đồng tưởng nhận định chỉ có hai nguồn.
- **PM không hướng dẫn nhóm thì không thấy trụ Internal** (`SCR-35`), tức đánh giá của GVHD và điểm OGA. Ô
  `Internal` trả `masked: true`, ma trận trả `internalMasked: true`; ở `result` thì `spread` là `null`, và khi
  `finalValueSource = "Internal"` thì `finalValue`, `verdict`, `ceiling` cũng là `null` vì chúng nói lại đúng trụ đó.
  PM là GVHD của nhóm hoặc ngồi hội đồng của lượt thì đọc đủ.
- **Sinh viên chỉ thấy quyết định ĐÃ `Published`** (`BR-23`). Quyết định chưa công bố trả `404`
  với họ, không phải `403`: biết rằng *"đang có một quyết định nhưng bạn chưa được xem"* đã là một
  phần thông tin về kết quả.

`FR-TRI-01`, `FR-TRI-02` phần tính lại và `FR-TRI-10` **không có endpoint**: chúng là hai job nền
(tính lại mỗi 5 phút; theo dõi hạn sửa mỗi 15 phút). Kết quả nhận định
còn được tính **ngay** (`NFR-03`) sau khi khoá đánh giá, ghi đánh giá External / Internal, kết quả và lỗi demo, điểm
danh, điểm OGA, và sau một lần chạy AI thành công — nạp lại ma trận sau các thao tác đó là thấy số mới.

## Tóm tắt

| Method | Path | Quyền | Việc | Response | Màn hình |
| --- | --- | --- | --- | --- | --- |
| `GET` | `/review-sessions/{id}/triangulation-matrix` | `+council(session)` \| `+supervisor(team)` \| `ProgramManager` \| `Admin` | Ma trận nhận định × nguồn | `200` `TriangulationMatrix` | `SCR-41` |
| `GET` | `/review-sessions/{id}/claim-results` | như trên | Kết quả đã gộp | `200` `ClaimResult[]` | `SCR-41` |
| `POST` | `/claim-results/{id}/resolve` | `+council(session) +judgment-locked` | Chốt một xung đột | `200` `ClaimResult` | `SCR-41` |
| `GET` | `/review-sessions/{id}/suggested-outcome` | `+council(session)` | Kết luận gợi ý | `200` `SuggestedOutcome` | `SCR-42` |
| `GET` | `/review-sessions/{id}/decision` | `+council(session)` \| `+supervisor(team)` \| `ProgramManager` \| `+member(team) +published` | Quyết định của lượt | `200` `Decision` | `SCR-42` |
| `POST` | `/review-sessions/{id}/decision` | `+council(session)` | Tạo nháp | `201` `Decision` | `SCR-42` |
| `PATCH` | `/decisions/{id}` | `+council(session)` | Điền kết luận | `200` `Decision` | `SCR-42` |
| `POST` | `/decisions/{id}/submit-for-approval` | `+council(session)` | Gửi duyệt | `200` `Decision` | `SCR-42` |
| `POST` | `/decisions/{id}/approve` | `+council(session)` | Ký duyệt | `200` `Decision` | `SCR-42` |
| `POST` | `/decisions/{id}/reject` | `+council(session)` | Từ chối kèm nhận xét | `200` `Decision` | `SCR-42` |
| `POST` | `/decisions/{id}/publish` | `+council(session)` | Công bố | `200` `Decision` | `SCR-42` |
| `GET` | `/decisions/{id}/minutes-document` | `+council(session)` \| `+supervisor(team)` \| `ProgramManager` \| `+member(team) +published` | Biên bản và bảng yêu cầu sửa | `200` `DecisionDocument` | `SCR-42` |
| `GET` | `/decisions/{id}/score-sheet` | như trên | Bảng điểm đã chụp | `200` `DefenseScoreAggregate` | `SCR-43` |
| `POST` | `/decisions/{id}/action-items` | `+council(session)` | Thêm mục cần xử lý | `201` `ActionItem` | `SCR-42` |
| `PATCH` · `DELETE` | `/action-items/{id}` | `+council(session)` | Sửa · xoá mục khỏi nháp | `200` `ActionItem` · `204` | `SCR-42` |
| `POST` | `/action-items/{id}/responses` | `Student +leader(team)` | Trả lời mục | `200` `ActionItem` | `SCR-44` |
| `POST` | `/action-items/{id}/verify` · `/reject` | `+council(session)`; `+supervisor(team)` ở Review 1/2 | Xác minh · từ chối trả lời | `200` `ActionItem` | `SCR-44` |
| `GET` · `PUT` | `/review-sessions/{id}/defense-scores` | `+council(session) +judgment-locked` | Ma trận điểm (đã lọc) · nhập điểm của CHÍNH mình | `200` `DefenseScoreMatrix` | `SCR-43` |
| `GET` | `/review-sessions/{id}/defense-scores/aggregate` | `+chair(session)` \| `ProgramManager` | Điểm tổng hợp | `200` `DefenseScoreAggregate` | `SCR-43` |
| `GET` | `/rounds/{roundId}/carry-over-candidates` | `ProgramManager` | Ứng viên Council 2 | `200` `CarryOverCandidate[]` | `SCR-45` |
| `GET` | `/rounds/{roundId}/carry-overs` | `ProgramManager` \| `Lecturer` | Hạng mục đã chuyển | `200` `CarryOver[]` | `SCR-45` |
| `POST` | `/rounds/{roundId}/carry-overs` | `ProgramManager` | Chuyển hạng mục | `201` `CarryOver[]` | `SCR-45` |

**Ký hiệu quyền**: `+council(session)` = ở hội đồng của lượt · `+chair(session)` = là Chủ tịch ·
`+supervisor(team)` = GVHD của nhóm · `+leader(team)` = leader của nhóm · `+member(team)` = thành
viên nhóm · `+judgment-locked` = lượt đã khoá đánh giá · `+published` = quyết định đã công bố.

## Giá trị enum

| Enum | Giá trị |
| --- | --- |
| `ClaimResult.status` | `Pending` · `SingleSource` · `Consistent` · `Conflict` · `Resolved` |
| `ClaimResult.verdict` | `Met` · `NeedsRevision` · `NotMet` |
| `ClaimResult.ceiling`, `Decision.*Outcome` | `Pass` · `PassWithRevisions` · `RetakeDefense2` · `Redo` *(từ TỐT xuống XẤU)* |
| `ClaimResult.finalValueSource` | `Internal` · `External` · `Industry` · `Council` |
| `Decision.status` | `Draft` · `PendingApproval` · `Approved` · `Published` |
| `Decision.followUpResult` | `Completed` · `Failed` |
| `DecisionApproval.decision` | `Approved` · `Rejected` |
| `ActionItem.priority` | `Mandatory` · `Recommended` |
| `ActionItem.status` | `Open` · `Submitted` · `Verified` · `Rejected` |
| `CarryOver.itemKind` | `Claim` · `ScoreComponent` |
| `CarryOver.status` | `Pending` · `Scheduled` · `Resolved` · `Failed` |
| `CarryOverCandidate.reason` | `EligibilityRetake` · `DefenseRetake` · `FailedRevisionFollowUp` |
| `TriangulationMatrix.outcomeMode` | `None` · `ClaimCeiling` · `ScoreMatrix` |

## Object

### `TriangulationMatrix`

| Field | Kiểu | Null | Ý nghĩa |
| --- | --- | --- | --- |
| `reviewSessionId` · `teamId` · `roundId` | `number` | | |
| `teamCode` · `roundName` | `string` | | Tiêu đề màn hình |
| `outcomeMode` | `string` | | Xem enum — quyết định hiện tab *Kết luận* hay tab *Điểm* |
| `judgmentLockedAt` | `string` | ✓ | `null` = chưa khoá đánh giá |
| `industryMasked` | `boolean` | | `true` = cột Industry bị che với người gọi (`BR-31`) |
| `internalMasked` | `boolean` | | `true` = cột Internal bị che với người gọi: PM không phụ trách nhóm (`SCR-35`) |
| `algorithmVersion` | `string` | | Phiên bản TRI-2 của lần tính gần nhất |
| `conflictCount` | `number` | | Số ô xung đột — **tô sáng** chúng (`FR-TRI-03`) |
| `pendingCount` | `number` | | Số kết quả còn thiếu nguồn |
| `rows` | `TriangulationRow[]` | | Một dòng cho mỗi nhận định (× mỗi sinh viên nếu nhận định cá nhân) |

### `TriangulationRow`

| Field | Kiểu | Null | Ý nghĩa |
| --- | --- | --- | --- |
| `claimDefinitionId` · `claimCode` · `title` | | | Nhận định |
| `category` | `string` | | `Condition` = nhận định **bắt buộc** mà `BR-32` kiểm; `Criterion` thì không |
| `valueType` · `scope` · `comparator` · `threshold` · `tolerance` | | ✓ | Cách đo của nhận định |
| `consequenceScope` | `string` | | `Team` \| `Student` — mức trần **áp lên ai** (`BR-35`) |
| `isCritical` | `boolean` | | Nhận định then chốt của khung 1.1 |
| `requiredSources` | `string[]` | | Trụ BẮT BUỘC phải có giá trị |
| `studentId` · `studentName` | | ✓ | `null` = dòng của cả nhóm |
| `result` | `ClaimResult` | ✓ | `null` khi chưa tính lần nào |
| `cells` | `TriangulationCell[]` | | Một ô cho mỗi trụ mà **khung** khai cho nhận định này |

### `TriangulationCell`

| Field | Kiểu | Null | Ý nghĩa |
| --- | --- | --- | --- |
| `source` | `string` | | `Internal` · `External` · `Industry` |
| `origin` | `string` | ✓ | `Manual` = người ghi · `Derived` = hệ thống tính |
| `status` | `string` | ✓ | `Declared` · `Confirmed` · `Recorded` · `Unavailable`; `null` = chưa có gì |
| `value` · `level` · `yesNo` · `number` | | ✓ | Một giá trị hiện ba cách theo `valueType` của dòng |
| `initialValue` | `number` | ✓ | CHỈ trụ `External`: giá trị tại lúc khoá đánh giá — dữ liệu nghiên cứu |
| `note` · `evidenceRefs` | `string` | ✓ | `evidenceRefs` là JSON; **mở minh chứng từ đây** (`NFR-14`) |
| `recordedByUserId` · `recordedAt` | | ✓ | |
| `aiRunId` · `snapshotId` | `number` | ✓ | Nguồn đã sinh ô này — mở kết quả AI hoặc snapshot Analytics |
| `masked` | `boolean` | | `true` = ô bị che (`BR-31` ở Industry, `SCR-35` ở Internal); mọi field giá trị là `null` |

### `ClaimResult`

| Field | Kiểu | Null | Ý nghĩa |
| --- | --- | --- | --- |
| `id` · `claimDefinitionId` · `claimCode` · `studentId` | | ✓ | `studentId` `null` = cấp nhóm |
| `status` | `string` | | Xem enum. `Conflict` = còn nút *Chốt giá trị* |
| `sourceCount` | `number` | | Số trụ CÓ số liệu |
| `spread` | `number` | ✓ | Khoảng cách giữa giá trị lớn nhất và nhỏ nhất |
| `finalValue` | `number` | ✓ | `null` ở `Pending` và `Conflict` chưa chốt |
| `finalValueSource` | `string` | ✓ | Trụ đã cho giá trị cuối (`BR-33`), hoặc `Council` khi hội đồng chốt |
| `verdict` | `string` | ✓ | Xem enum |
| `ceiling` | `string` | ✓ | Mức trần nhận định này áp; `null` = không hạ kết luận |
| `insufficientEvidence` | `boolean` | | Nhãn *thiếu bằng chứng* của `BR-34` — **khác** với "chưa ai ghi" |
| `resolutionNote` · `resolvedByLecturerId` · `resolvedAt` | | ✓ | Dấu vết của `FR-TRI-04` |
| `algorithmVersion` · `computedAt` | | | |
| `rowVersion` | `number` | | **Gửi lại qua body khi chốt xung đột** |

### `SuggestedOutcome`

| Field | Kiểu | Null | Ý nghĩa |
| --- | --- | --- | --- |
| `reviewSessionId` · `teamId` · `roundId` | `number` | | |
| `teamOutcome` | `string` | ✓ | Mức trần thấp nhất của các nhận định cấp nhóm; `null` = gợi ý là `Pass` |
| `teamReasonClaimCodes` | `string[]` | | Nhận định gây ra đúng mức đó |
| `students` | `StudentSuggestedOutcome[]` | | `{ studentId, fullName, studentCode, outcome, reasonClaimCodes }` — đã áp `BR-35` |
| `unsettledMandatoryClaimCodes` | `string[]` | | Nhận định **điều kiện** còn `Pending`/`Conflict` |
| `unsettledBlocksApproval` | `boolean` | | `true` = CHẶN gửi duyệt (`BR-32`); `false` ở Review 1/2 = chỉ **cảnh báo** để hội đồng xác nhận |

### `Decision`

| Field | Kiểu | Null | Ý nghĩa |
| --- | --- | --- | --- |
| `id` · `teamId` · `roundId` | `number` | | |
| `frameworkId` · `frameworkVersion` | `number` | | Khung đã dùng, chép lúc tạo nháp (`FR-FWK-07`) |
| `status` | `string` | | Xem enum. Chỉ `Draft` mới sửa được |
| `minutes` | `string` | ✓ | Biên bản đã ghép kèm tên tác giả từng dòng (`FR-OBS-11`) |
| `suggestedOutcome` | `string` | ✓ | Hệ thống tính — **người không sửa được**; mốc so của `BR-28` |
| `suggestedOutcomeClaimCodes` | `string[]` | | Nhận định gây ra gợi ý |
| `finalOutcome` | `string` | ✓ | Hội đồng chọn |
| `effectiveOutcome` | `string` | ✓ | Kết luận **đang có hiệu lực**; job `FR-TRI-10` hạ nó xuống `Redo` khi quá hạn sửa (`BR-30`) |
| `outcomeNote` | `string` | ✓ | BẮT BUỘC khi chọn xấu hơn gợi ý |
| `revisionDueAt` | `string` | ✓ | BẮT BUỘC với `PassWithRevisions` |
| `followUpResult` · `followUpAt` | | ✓ | `null` khi job theo dõi chưa chạy |
| `preparedByLecturerId` | `number` | | |
| `submittedForApprovalAt` | `string` | ✓ | Mốc tính hạn công bố của `BR-29` |
| `approvedAt` · `publishedByLecturerId` · `publishedAt` | | ✓ | |
| `publishedLate` | `boolean` | | `true` = công bố muộn hơn hạn của mốc (`BR-29`) |
| `rowVersion` | `number` | | |
| `studentOutcomes` | `DecisionStudentOutcome[]` | | Xem TypeScript. **Sinh viên chỉ nhận dòng của chính mình** (`SCR-57`); vai khác nhận cả nhóm |
| `approvals` | `DecisionApproval[]` | | |
| `actionItems` | `ActionItem[]` | | |
| `councilMemberCount` | `number` | | **Mẫu số của `BR-09`**: hiện *"đã ký 1/3"* từ đây, không từ `approvals.length` |

### `ActionItem`

| Field | Kiểu | Null | Ý nghĩa |
| --- | --- | --- | --- |
| `id` · `decisionId` · `code` | | | `code` do server sinh (`AI-01`, `AI-02`…) |
| `priority` | `string` | | Xem enum. **Chỉ `Mandatory` quyết định kết quả theo dõi** (`BR-30`) |
| `claimDefinitionId` · `claimCode` | | ✓ | Nhận định liên quan |
| `title` · `description` | | ✓ | |
| `dueAt` | `string` | ✓ | **Hạn THỰC TẾ**: hạn riêng của mục, nếu không thì hạn sửa của quyết định |
| `status` | `string` | | Xem enum |
| `response` · `responseArtifactId` · `respondedByUserId` · `respondedAt` | | ✓ | Trả lời của nhóm |
| `verifiedByLecturerId` · `verifiedAt` · `verificationNote` | | ✓ | Dấu vết xác minh |
| `sortOrder` | `number` | | |

### `DefenseScoreMatrix`

**Đã LỌC theo người gọi**: trước khi buổi đóng, mỗi thành viên chỉ thấy `cells` của chính mình;
Chủ tịch thấy cả ma trận (`FR-TRI-13`). `seesAllScorers` nói rõ người gọi đang ở chế độ nào.

| Field | Kiểu | Null | Ý nghĩa |
| --- | --- | --- | --- |
| `reviewSessionId` · `teamId` · `roundId` | `number` | | |
| `judgmentLockedAt` | `string` | ✓ | |
| `councilRole` | `string` | | Vai của người gọi |
| `seesAllScorers` | `boolean` | | `false` = chỉ thấy điểm của chính mình |
| `components` | `ScoreComponent[]` | | Thành phần của khung (cùng kiểu với [fwk.md](fwk.md)) |
| `students` | `{ studentId, fullName, studentCode }[]` | | |
| `cells` | `DefenseScoreCell[]` | | |
| `councilMemberCount` | `number` | | |
| `missingCellCount` | `number` | | Số ô còn thiếu điểm — **khoá nút gửi duyệt khi > 0** (`MSG-TRI-05`) |

### `DefenseScoreAggregate`

| Field | Kiểu | Null | Ý nghĩa |
| --- | --- | --- | --- |
| `reviewSessionId` · `teamId` | `number` | | `reviewSessionId` là `0` ở `score-sheet` |
| `passScoreThreshold` | `number` | ✓ | Ngưỡng đạt của khung |
| `scoreFormulaVersion` | `string` | | |
| `councilMemberCount` · `missingCellCount` | `number` | | |
| `students[].totalScore` | `number` | ✓ | Tổng có trọng số trên các thành phần ĐÃ có điểm |
| `students[].finalResult` | `string` | ✓ | `Pass` \| `RetakeDefense2`; `null` khi chưa kết luận được |
| `students[].componentsBelowFloor` | `string[]` | | Thành phần dưới sàn — **lý do không đạt dù tổng cao** |
| `students[].components` | — | | Xem TypeScript |

### `CarryOver` và `CarryOverCandidate`

| Field | Kiểu | Null | Ý nghĩa |
| --- | --- | --- | --- |
| `itemKind` · `itemCode` | `string` | | Mã nhận định hoặc mã thành phần điểm |
| `reason` | `string` | | `CarryOver`: văn bản tự do · `CarryOverCandidate`: xem enum (bộ **lọc** của PM) |
| `sourceDecisionId` · `sourceRoundId` | `number` | | |
| `sourceFrameworkId` · `sourceFrameworkVersion` | `number` | | **Khung mà Council 2 đọc tiêu chí từ** — của quyết định NGUỒN |
| `status` | `string` | | Chỉ `CarryOver`. Xem enum |
| `alreadyTransferred` | `boolean` | | Chỉ `CarryOverCandidate`. `true` = đã chuyển; vẫn hiện để PM biết nó đã được xử lý |

## `GET /review-sessions/{id}/triangulation-matrix`

**Quyền** `+council(session)` \| `+supervisor(team)` \| `ProgramManager` \| `Admin` · `FR-TRI-03`

**Sinh viên nhận `403 FORBIDDEN_ROLE`, kể cả với lượt của chính nhóm mình** (`SCR-42`, `BR-23`): ma trận mang đánh
giá của GVHD và điểm OGA của cả nhóm. Màn của họ là `GET /me/results` ([rpt.md](rpt.md)).

Mỗi ô mang sẵn `evidenceRefs`, `aiRunId`, `snapshotId` và `provenance` để mở minh chứng trong **tối đa
ba lần bấm** (`NFR-14`) — đừng gọi thêm một endpoint cho mỗi ô.

`provenance` = `{ recordedByName, checkKey, aiRationale, aiEvidenceLocations, commitSha }`. Nó là `null`
khi ô bị che (`BR-31`, `SCR-35`) và khi chưa ai ghi.
PM và Admin ngồi hội đồng của lượt thì trụ Industry cũng bị che tới khi khoá đánh giá.

Endpoint này **không** tính lại: kết quả do job `FR-TRI-02` cập nhật khi dữ liệu gốc đổi.

## `GET /review-sessions/{id}/claim-results`

**Quyền** như trên, sinh viên cũng nhận `403 FORBIDDEN_ROLE` · `FR-TRI-02` · *không phân trang*

**Query**: `status` — lọc theo `ClaimResult.status`; bỏ trống = mọi trạng thái.

Rẻ hơn ma trận nhiều: dùng cho dashboard và cho nút gửi duyệt, nơi chỉ cần biết còn bao nhiêu
xung đột.

## `POST /claim-results/{id}/resolve`

**Quyền** `+council(session) +judgment-locked` · `FR-TRI-04`

**Body**

| Field | Kiểu | Bắt buộc | Ràng buộc |
| --- | --- | --- | --- |
| `rowVersion` | `number` | ✓ | Lấy từ `ClaimResult.rowVersion` đang nhìn |
| `level` | `string` | | Chỉ nhận định `Level` |
| `yesNo` | `boolean` | | Chỉ nhận định `YesNo` |
| `number` | `number` | | Chỉ nhận định `Number` |
| `note` | `string` | ✓ | ≤ 2000 ký tự, **không được rỗng** |

**Response `200`** — `ClaimResult` với `status = Resolved`, `finalValueSource = Council`.

**Lỗi riêng**

| HTTP | `code` | Khi nào | Frontend nên làm gì |
| --- | --- | --- | --- |
| 409 | `CLAIM_RESULT_NOT_IN_CONFLICT` | Kết quả không ở `Conflict`; `extensions.claimResultStatus` | Nạp lại ma trận; ẩn nút chốt của ô đó |
| 400 | `RESOLUTION_VALUE_OUT_OF_RANGE` | Giá trị ngoài khoảng các trụ đã ghi (`BR-41`); `extensions.minObservedValue`, `maxObservedValue` | **Giới hạn ô nhập trong khoảng đó**: hội đồng chọn GIỮA các bằng chứng, không đưa thêm giá trị thứ tư |
| 400 | `CLAIM_VALUE_INVALID` | Giá trị không đúng `valueType` | Gửi đúng một trong `level`/`yesNo`/`number` |
| 409 | `CONFLICT` | `rowVersion` lệch; `extensions.currentRowVersion` | Nạp lại rồi chốt trên bản mới nhất |
| 403 | `FORBIDDEN_BEFORE_JUDGMENT_LOCK` | Lượt chưa khoá đánh giá (`BR-31`) | Khoá nút chốt tới khi khoá đánh giá |

## `GET /review-sessions/{id}/suggested-outcome`

**Quyền** `+council(session)` · `FR-TRI-05`

Hẹp hơn ma trận: gợi ý **nói trước kết quả của nhóm**, nên GVHD và sinh viên không đọc được.

**Lỗi riêng**: `409 OUTCOME_MODE_NOT_CLAIM_CEILING` khi mốc không ra kết luận bằng mức trần
(`BR-27`) — ẩn hẳn tab *Kết luận* ở mốc đó.

## `POST /review-sessions/{id}/decision` · `PATCH /decisions/{id}`

**Quyền** `+council(session)` · `FR-TRI-06`

Nháp được tạo với **gợi ý đã tính sẵn** và **biên bản đã ghép**; `finalOutcome` để trống cho hội
đồng điền.

**Body của `PATCH`**

| Field | Kiểu | Bắt buộc | Ràng buộc |
| --- | --- | --- | --- |
| `finalOutcome` | `string` | | Một trong bốn kết luận; bỏ trống = chưa chọn |
| `outcomeNote` | `string` | | ≤ 2000. BẮT BUỘC khi chọn **xấu hơn** gợi ý |
| `revisionDueAt` | `string` | | ISO 8601 UTC. BẮT BUỘC với `PassWithRevisions` |
| `studentOutcomes` | `{ studentId, finalOutcome, outcomeNote }[]` | | Chỉ sửa những người có trong mảng |

> **Gợi ý được đọc LẠI từ dữ liệu hiện tại ở mỗi lần `PATCH`**, không lấy giá trị đã lưu: một xung
> đột vừa được chốt có thể đã đổi gợi ý, và `BR-28` phải so với gợi ý ĐANG đúng.

**Lỗi riêng**

| HTTP | `code` | Khi nào | Frontend nên làm gì |
| --- | --- | --- | --- |
| 409 | `DECISION_ALREADY_EXISTS` | Nhóm đã có quyết định ở mốc; `extensions.decisionId` | Chuyển sang nháp đã có |
| 409 | `DECISION_NOT_EDITABLE` | Không còn `Draft`; `extensions.decisionStatus` | Khoá form; để sửa thì một thành viên phải **từ chối** trước |
| 400 | `OUTCOME_BETTER_THAN_SUGGESTED` | `BR-28`; `extensions.suggestedOutcome`, `reasonClaimCodes` | **Chỉ cho chọn từ gợi ý xuống**; hiện nhận định gây ra mức trần |
| 400 | `OUTCOME_NOTE_REQUIRED` | Chọn xấu hơn gợi ý mà không ghi lý do | Mở ô lý do và đánh dấu bắt buộc |
| 400 | `STUDENT_OUTCOME_BETTER_THAN_TEAM` | `BR-35`; `extensions.teamOutcome` | Giới hạn lựa chọn của từng sinh viên theo kết luận nhóm |
| 400 | `REVISION_PLAN_REQUIRED` | `PassWithRevisions` thiếu hạn hoặc mục bắt buộc | Mở ô hạn sửa và yêu cầu thêm ít nhất một mục `Mandatory` |
| 409 | `OUTCOME_MODE_NOT_CLAIM_CEILING` | Gửi kết luận cho mốc không ra kết luận | Ẩn form kết luận ở Review 1/2 |

## `POST /decisions/{id}/submit-for-approval`

**Quyền** `+council(session)` · `FR-TRI-06`

Gửi duyệt lại sau một lần từ chối **bắt đầu từ bảng chữ ký TRỐNG** (`BR-09`).

**Lỗi riêng**

| HTTP | `code` | Khi nào | Frontend nên làm gì |
| --- | --- | --- | --- |
| 400 | `MANDATORY_CLAIMS_UNSETTLED` | `BR-32`; `extensions.pendingClaimCodes`, `conflictClaimCodes` | Dẫn người dùng tới đúng ô cần chốt ở ma trận |
| 400 | `STUDENT_OUTCOMES_INCOMPLETE` | Thiếu kết luận của một sinh viên; `extensions.missingStudentIds` | Tô sáng các dòng còn trống |
| 400 | `DEFENSE_SCORES_INCOMPLETE` | Mốc ma trận điểm còn ô thiếu; `extensions.missingCellCount` | Dẫn sang tab *Điểm* |
| 409 | `PASS_THRESHOLD_NOT_CONFIGURED` | Khung chưa khai ngưỡng đạt ⚠ Report 3 §5.4 #3 | Nói rõ đây là việc của Program Manager |
| 409 | `ROUND_CRITERIA_NOT_CONFIGURED` | Mốc ra kết luận nhưng không có khung riêng để chấm; `extensions.roundId`. **Hiện mọi quyết định ở Council 2 đều rơi vào đây** ⚠ Report 3 §5.4 #7 | Nói rõ mốc chưa có tiêu chí để chấm. Người dùng không tự xử lý được, nên đừng mời thử lại |

## `POST /decisions/{id}/approve` · `POST /decisions/{id}/reject`

**Quyền** `+council(session)` · `FR-TRI-08`

Quyết định thành `Approved` khi **MỌI** thành viên hội đồng đã ký (`BR-09`) — dùng
`councilMemberCount` làm mẫu số. Một lần **từ chối xoá mọi chữ ký duyệt** và trả quyết định về
`Draft`; dòng `Rejected` (kèm `comment`) **được giữ lại** qua lần gửi duyệt sau, và người từng từ chối vẫn
ký duyệt được (dòng của họ đổi thành `Approved`). `approvals[]` vì vậy có thể chứa dòng `Rejected` khi quyết
định đang `PendingApproval` — đếm chữ ký theo `decision == "Approved"`.

**Body của `reject`**: `comment` — BẮT BUỘC.

**Lỗi riêng**

| HTTP | `code` | Khi nào | Frontend nên làm gì |
| --- | --- | --- | --- |
| 409 | `DECISION_STATUS_INVALID` | Không ở `PendingApproval`; `extensions.requiredStatus` | Nạp lại; ẩn hai nút |
| 409 | `DECISION_ALREADY_SIGNED` | Người gọi đã ký; `extensions.signedAt` | Ẩn nút duyệt, giữ nút từ chối |
| 400 | `REJECTION_COMMENT_REQUIRED` | Từ chối không có nhận xét | Đánh dấu ô nhận xét là bắt buộc |

## `POST /decisions/{id}/publish`

**Quyền** `+council(session)` · `FR-TRI-09`

**Thao tác KHÔNG hoàn lại** — hỏi lại trước khi gọi. Nó đặt `effectiveOutcome`, (ở mốc ma trận
điểm) **chụp bảng điểm** và kết quả từng sinh viên, (ở Review 2) chốt danh sách demo workflow
(`FR-REG-09`), khép các hạng mục Council 2 đã xử lý, rồi thông báo cho nhóm.

Công bố muộn hơn hạn của mốc **vẫn thành công** nhưng đặt `publishedLate = true` và cảnh báo
Program Manager (`BR-29`) — chặn nó sẽ để nhóm vĩnh viễn không biết kết luận của mình.

**Lỗi riêng**: `409 DECISION_STATUS_INVALID` (chưa `Approved`) ·
`409 PASS_THRESHOLD_NOT_CONFIGURED` · `409 ROUND_CRITERIA_NOT_CONFIGURED` (như ở `submit-for-approval`;
kiểm lại vì công bố không hoàn lại).

## `GET /decisions/{id}/minutes-document`

**Quyền** `+council(session)` \| `+supervisor(team)` \| `ProgramManager` \| `+member(team) +published` · `FR-TRI-09`

Trả `DecisionDocument`. `revisionSheet` là `null` khi quyết định không có mục cần xử lý nào.

## `GET /decisions/{id}/minutes-document/file` · `GET /decisions/{id}/score-sheet/file`

**Quyền** như `minutes-document` · `FR-TRI-09`, `FR-TRI-13`

Trả **tệp**, không có envelope: biên bản kèm bảng yêu cầu chỉnh sửa là `.docx`, phiếu điểm là `.xlsx`.
Nội dung đúng bằng hai endpoint JSON cùng tên, nên tệp phiếu điểm của sinh viên chỉ có dòng của chính
họ (`BR-23`). Tên tệp ở `Content-Disposition`. Mọi giờ trong tệp là giờ Việt Nam. Biên bản tải trước khi
công bố ghi rõ là chưa có hiệu lực.

**Lỗi riêng** (chỉ `score-sheet/file`): `409 DECISION_STATUS_INVALID` — chưa công bố.

## `POST /decisions/{id}/action-items` · `PATCH` / `DELETE /action-items/{id}`

**Quyền** `+council(session)` · `FR-TRI-07`

Chỉ khi quyết định còn `Draft`. **`code` do server sinh**, không gửi lên. `priority` quyết định kết
quả theo dõi hạn sửa (`BR-30`), nên nhãn của nó phải rõ trên giao diện.

**Body** (`POST` và `PATCH` cùng hình dạng)

| Field | Kiểu | Bắt buộc | Ràng buộc |
| --- | --- | --- | --- |
| `priority` | `string` | ✓ | `Mandatory` \| `Recommended` |
| `title` | `string` | ✓ | ≤ 300 |
| `description` | `string` | | ≤ 4000 |
| `claimDefinitionId` | `number` | | |
| `dueAt` | `string` | | Bỏ trống = theo hạn sửa của quyết định |

**Lỗi riêng**: `409 DECISION_NOT_EDITABLE`.

## `POST /action-items/{id}/responses`

**Quyền** `Student +leader(team)` · `FR-TRI-11`

Chỉ **leader** (`BR-05`), chỉ khi quyết định đã `Published`, và chỉ **trước hạn**. Mục bị
`Rejected` nhận trả lời **lại** được nếu còn hạn — và lần gửi lại xoá dấu vết của lần xác minh
trước.

**Body**: `response` (≤ 4000, bắt buộc) · `responseArtifactId` (tuỳ chọn) — một tài liệu nhóm đã nộp ở
**bất kỳ mốc nào**; tài liệu của nhóm khác trả `404 NOT_FOUND`.

**Lỗi riêng**

| HTTP | `code` | Khi nào | Frontend nên làm gì |
| --- | --- | --- | --- |
| 409 | `ACTION_ITEM_NOT_OPEN_FOR_RESPONSE` | Mục đang `Submitted` hoặc `Verified` | Khoá form của dòng đó |
| 400 | `ACTION_ITEM_PAST_DUE` | Đã qua hạn; `extensions.dueAt` | Hiện hạn đã qua; khoá form |

## `GET /action-items/{id}/response-artifact/file`

**Quyền** `+council(session)` \| `+supervisor(team)` \| `Admin` \| `+member(team)` · `FR-TRI-11`, `FR-TRI-12`

PM không phụ trách nhóm nhận `403 FORBIDDEN_ASSIGNMENT`: họ thấy mục cần xử lý nhưng không mở được tài liệu của
nhóm (`SCR-53`).

Trả **tệp** minh chứng nhóm đính kèm, không có envelope. Dùng đường này thay cho `GET /artifacts/{id}/file`:
tài liệu thường nằm ở bộ của mốc sau, nơi hội đồng của quyết định này không có quyền đọc.

**Lỗi riêng**: `404 NOT_FOUND` (mục chưa có tài liệu đính kèm) · `409 ARTIFACT_HAS_NO_FILE` (tài liệu là link).

## `POST /action-items/{id}/verify` · `POST /action-items/{id}/reject`

**Quyền** `+council(session)`; ở Review 1/2 thì `+supervisor(team)` cũng được · `FR-TRI-12`
⚠ Report 3 §5.4 #10

**Body**: `note` — **BẮT BUỘC khi từ chối**, tuỳ chọn khi xác minh.

**Lỗi riêng**: `409 ACTION_ITEM_NOT_SUBMITTED` · `400 VERIFICATION_NOTE_REQUIRED`.

## `GET` / `PUT /review-sessions/{id}/defense-scores`

**Quyền** `+council(session) +judgment-locked` · `FR-TRI-13` ⚠ Report 3 §5.4 #3

Chỉ mốc `outcomeMode = ScoreMatrix`, và chỉ **sau khi khoá đánh giá** — FR-TRI-13 nói rõ *"so that
scores are not anchored on tool evidence"*.

**Body của `PUT`**: `scores` — mảng `{ scoreComponentId, studentId, score, note }`.
`scoredByUserId` lấy từ token, **không** gửi lên: mỗi người chỉ ghi điểm của chính mình.

**Lỗi riêng**

| HTTP | `code` | Khi nào | Frontend nên làm gì |
| --- | --- | --- | --- |
| 409 | `OUTCOME_MODE_NOT_SCORE_MATRIX` | Mốc không dùng ma trận điểm | Ẩn hẳn tab *Điểm* |
| 400 | `DEFENSE_SCORE_OUT_OF_RANGE` | Vượt `maxScore`; `extensions.maxScore` | Giới hạn ô nhập theo `maxScore` của thành phần |
| 400 | `SCORE_COMPONENT_SCOPE_MISMATCH` | `studentId` không khớp `scoreScope` | Thành phần `Team` thì gửi `studentId: null` |
| 400 | `SCORE_COMPONENT_NOT_IN_FRAMEWORK` | Thành phần không thuộc khung của mốc | Nạp lại `components` |
| 403 | `FORBIDDEN_BEFORE_JUDGMENT_LOCK` | Lượt chưa khoá đánh giá | Khoá tab *Điểm* tới khi khoá đánh giá |

## `GET /review-sessions/{id}/defense-scores/aggregate` · `GET /decisions/{id}/score-sheet`

**Quyền** `aggregate`: `+chair(session)` \| `ProgramManager` · `score-sheet`: như
`minutes-document` · `FR-TRI-13`

`aggregate` hẹp hơn vì nó cho thấy **kết quả cuối của từng sinh viên trước khi công bố**.
`score-sheet` đọc từ bảng điểm **đã chụp lúc công bố**, không tính lại — nhờ vậy con số trên tay
sinh viên và con số trong hệ thống là một. Sinh viên chỉ thấy điểm của **chính mình**, và không
thấy từng thành viên hội đồng đã cho bao nhiêu (`BR-23`).

**Lỗi riêng**: `409 OUTCOME_MODE_NOT_SCORE_MATRIX` · `409 DECISION_STATUS_INVALID` (bảng điểm chỉ
có sau khi công bố) · `403 FORBIDDEN_ASSIGNMENT` (không phải Chủ tịch và không phải PM) ·
`403 FORBIDDEN_BEFORE_JUDGMENT_LOCK` (`aggregate`, người gọi ở hội đồng của lượt — kể cả khi là PM — mà lượt
chưa khoá đánh giá).

## `GET /rounds/{roundId}/carry-over-candidates` · `GET` / `POST /rounds/{roundId}/carry-overs`

**Quyền** candidates và `POST`: `ProgramManager` · `GET carry-overs`: `ProgramManager` \|
`Lecturer` · `FR-TRI-14` ⚠ Report 3 §5.4 #7

**Query của candidates**: `reason` — lọc theo `CarryOverCandidate.reason`.
**Query của carry-overs**: `status` — lọc theo `CarryOver.status`.

**Body của `POST`**: `items` — mảng `{ sourceDecisionId, studentId, itemKind, itemCode, reason }`.

Nguồn phải là một quyết định **đã `Published`**. Trạng thái ban đầu là `Pending`, hoặc `Scheduled`
nếu nhóm đã có lượt ở mốc đích.

**Lỗi riêng**

| HTTP | `code` | Khi nào | Frontend nên làm gì |
| --- | --- | --- | --- |
| 409 | `ROUND_NOT_SECOND_DEFENSE` | Mốc đích không phải Council 2; `extensions.milestoneType` | Chỉ hiện màn này ở mốc `SecondDefense` |
| 409 | `SOURCE_DECISION_NOT_PUBLISHED` | Quyết định nguồn chưa công bố | Loại dòng đó khỏi lựa chọn |
| 409 | `CARRY_OVER_ALREADY_EXISTS` | Hạng mục đã chuyển; `extensions.itemCodes` | Bỏ tick các dòng có `alreadyTransferred` |

## TypeScript

```ts
export type ClaimResultStatus =
  | 'Pending' | 'SingleSource' | 'Consistent' | 'Conflict' | 'Resolved';
export type ClaimVerdict = 'Met' | 'NeedsRevision' | 'NotMet';
/** Từ TỐT xuống XẤU — mọi phép so sánh của BR-28/BR-30/BR-35 dựa vào thứ tự này. */
export type MilestoneOutcome = 'Pass' | 'PassWithRevisions' | 'RetakeDefense2' | 'Redo';
export type ClaimSource = 'Internal' | 'External' | 'Industry';
export type FinalValueSource = ClaimSource | 'Council';
export type DecisionStatus = 'Draft' | 'PendingApproval' | 'Approved' | 'Published';
export type ActionItemPriority = 'Mandatory' | 'Recommended';
export type ActionItemStatus = 'Open' | 'Submitted' | 'Verified' | 'Rejected';
export type CarryOverStatus = 'Pending' | 'Scheduled' | 'Resolved' | 'Failed';
export type OutcomeMode = 'None' | 'ClaimCeiling' | 'ScoreMatrix';

export interface TriangulationCell {
  source: ClaimSource;
  origin: 'Manual' | 'Derived' | null;
  status: 'Declared' | 'Confirmed' | 'Recorded' | 'Unavailable' | null;
  value: number | null;
  level: 'Pass' | 'NeedsRevision' | 'Fail' | null;
  yesNo: boolean | null;
  number: number | null;
  /** CHỈ trụ External: giá trị tại lúc khoá đánh giá. */
  initialValue: number | null;
  note: string | null;
  evidenceRefs: string | null;
  recordedByUserId: number | null;
  recordedAt: string | null;
  aiRunId: number | null;
  snapshotId: number | null;
  /** true = ô bị che theo BR-31; mọi field giá trị là null. */
  masked: boolean;
}

export interface ClaimResult {
  id: number;
  claimDefinitionId: number;
  claimCode: string;
  studentId: number | null;
  status: ClaimResultStatus;
  sourceCount: number;
  spread: number | null;
  finalValue: number | null;
  finalValueSource: FinalValueSource | null;
  verdict: ClaimVerdict | null;
  ceiling: MilestoneOutcome | null;
  /** Nhãn "thiếu bằng chứng" của BR-34 — khác với "chưa ai ghi". */
  insufficientEvidence: boolean;
  resolutionNote: string | null;
  resolvedByLecturerId: number | null;
  resolvedAt: string | null;
  algorithmVersion: string;
  computedAt: string;
  rowVersion: number;
}

export interface TriangulationRow {
  claimDefinitionId: number;
  claimCode: string;
  title: string;
  category: 'Condition' | 'Criterion';
  valueType: 'Level' | 'YesNo' | 'Number';
  scope: 'Team' | 'Individual';
  /** Mức trần áp lên NHÓM hay lên SINH VIÊN (BR-35) — khác với `scope`. */
  consequenceScope: 'Team' | 'Student';
  comparator: 'Gte' | 'Lte' | null;
  threshold: number | null;
  tolerance: number;
  isCritical: boolean;
  requiredSources: ClaimSource[];
  studentId: number | null;
  studentName: string | null;
  result: ClaimResult | null;
  cells: TriangulationCell[];
}

export interface TriangulationMatrix {
  reviewSessionId: number;
  teamId: number;
  teamCode: string;
  roundId: number;
  roundName: string;
  outcomeMode: OutcomeMode;
  judgmentLockedAt: string | null;
  industryMasked: boolean;
  internalMasked: boolean;
  algorithmVersion: string;
  conflictCount: number;
  pendingCount: number;
  rows: TriangulationRow[];
}

export interface StudentSuggestedOutcome {
  studentId: number;
  fullName: string;
  studentCode: string | null;
  outcome: MilestoneOutcome | null;
  reasonClaimCodes: string[];
}

export interface SuggestedOutcome {
  reviewSessionId: number;
  teamId: number;
  roundId: number;
  teamOutcome: MilestoneOutcome | null;
  teamReasonClaimCodes: string[];
  students: StudentSuggestedOutcome[];
  unsettledMandatoryClaimCodes: string[];
  /** true = CHẶN gửi duyệt (BR-32); false ở Review 1/2 = chỉ cảnh báo. */
  unsettledBlocksApproval: boolean;
}

export interface ActionItem {
  id: number;
  decisionId: number;
  code: string;
  priority: ActionItemPriority;
  claimDefinitionId: number | null;
  claimCode: string | null;
  title: string;
  description: string | null;
  /** Hạn THỰC TẾ: hạn riêng của mục, nếu không thì hạn sửa của quyết định. */
  dueAt: string | null;
  status: ActionItemStatus;
  response: string | null;
  responseArtifactId: number | null;
  respondedByUserId: number | null;
  respondedAt: string | null;
  verifiedByLecturerId: number | null;
  verifiedAt: string | null;
  verificationNote: string | null;
  sortOrder: number;
}

export interface DecisionStudentOutcome {
  studentId: number;
  fullName: string;
  studentCode: string | null;
  suggestedOutcome: MilestoneOutcome | null;
  finalOutcome: MilestoneOutcome | null;
  effectiveOutcome: MilestoneOutcome | null;
  outcomeNote: string | null;
  reasonClaimCodes: string[];
  totalScore: number | null;
  scoreFormulaVersion: string | null;
}

export interface DecisionApproval {
  lecturerId: number;
  fullName: string;
  councilRole: 'Chair' | 'Reviewer' | 'Secretary';
  decision: 'Approved' | 'Rejected';
  comment: string | null;
  signedAt: string;
}

export interface Decision {
  id: number;
  teamId: number;
  roundId: number;
  frameworkId: number;
  frameworkVersion: number;
  status: DecisionStatus;
  minutes: string | null;
  /** Hệ thống tính — người KHÔNG sửa được; mốc so của BR-28. */
  suggestedOutcome: MilestoneOutcome | null;
  suggestedOutcomeClaimCodes: string[];
  finalOutcome: MilestoneOutcome | null;
  /** Kết luận đang CÓ HIỆU LỰC; job FR-TRI-10 hạ nó xuống Redo khi quá hạn sửa (BR-30). */
  effectiveOutcome: MilestoneOutcome | null;
  outcomeNote: string | null;
  revisionDueAt: string | null;
  followUpResult: 'Completed' | 'Failed' | null;
  followUpAt: string | null;
  preparedByLecturerId: number;
  submittedForApprovalAt: string | null;
  approvedAt: string | null;
  publishedByLecturerId: number | null;
  publishedAt: string | null;
  publishedLate: boolean;
  rowVersion: number;
  studentOutcomes: DecisionStudentOutcome[];
  approvals: DecisionApproval[];
  actionItems: ActionItem[];
  /** Mẫu số của BR-09 — dùng cái này, không dùng approvals.length. */
  councilMemberCount: number;
}

export interface DefenseScoreCell {
  id: number;
  scoredByUserId: number;
  scoredByName: string;
  studentId: number | null;
  scoreComponentId: number;
  score: number;
  note: string | null;
  scoredAt: string;
  rowVersion: number;
}

export interface DefenseScoreMatrix {
  reviewSessionId: number;
  teamId: number;
  roundId: number;
  judgmentLockedAt: string | null;
  councilRole: string;
  /** false = chỉ thấy điểm của chính mình (FR-TRI-13). */
  seesAllScorers: boolean;
  /** Cùng kiểu `ScoreComponent` với fwk.md. */
  components: {
    id: number;
    code: string;
    name: string;
    description: string | null;
    maxScore: number;
    weightPercent: number;
    scoreScope: 'Team' | 'Individual';
    passFloor: number | null;
    displayOrder: number;
  }[];
  students: { studentId: number; fullName: string; studentCode: string | null }[];
  cells: DefenseScoreCell[];
  councilMemberCount: number;
  /** > 0 = khoá nút gửi duyệt (MSG-TRI-05). */
  missingCellCount: number;
}

export interface DefenseScoreAggregate {
  reviewSessionId: number;
  teamId: number;
  passScoreThreshold: number | null;
  scoreFormulaVersion: string;
  councilMemberCount: number;
  missingCellCount: number;
  students: {
    studentId: number;
    fullName: string;
    studentCode: string | null;
    totalScore: number | null;
    finalResult: MilestoneOutcome | null;
    componentsBelowFloor: string[];
    components: {
      scoreComponentId: number;
      code: string;
      weightPercent: number;
      passFloor: number | null;
      averageScore: number | null;
      minScore: number | null;
      maxScore: number | null;
      scorerCount: number;
    }[];
  }[];
}

export interface CarryOver {
  id: number;
  targetRoundId: number;
  teamId: number;
  teamCode: string;
  studentId: number | null;
  studentName: string | null;
  itemKind: 'Claim' | 'ScoreComponent';
  itemCode: string;
  reason: string;
  status: CarryOverStatus;
  sourceDecisionId: number;
  sourceRoundId: number;
  /** Khung mà Council 2 đọc tiêu chí từ — của quyết định NGUỒN. */
  sourceFrameworkId: number;
  sourceFrameworkVersion: number;
  resolvedByDecisionId: number | null;
  createdByUserId: number;
  createdAt: string;
}

export interface CarryOverCandidate {
  teamId: number;
  teamCode: string;
  studentId: number | null;
  studentName: string | null;
  itemKind: 'Claim' | 'ScoreComponent';
  itemCode: string;
  reason: 'EligibilityRetake' | 'DefenseRetake' | 'FailedRevisionFollowUp';
  sourceDecisionId: number;
  sourceRoundId: number;
  sourceRoundName: string;
  alreadyTransferred: boolean;
}

export interface DecisionDocument {
  decisionId: number;
  teamCode: string;
  roundName: string;
  status: DecisionStatus;
  publishedAt: string | null;
  minutes: string | null;
  revisionSheet: string | null;
  finalOutcome: MilestoneOutcome | null;
  effectiveOutcome: MilestoneOutcome | null;
  revisionDueAt: string | null;
  frameworkVersion: number;
}
```

## Lịch sử phiên bản

| Phiên bản | Ngày | Thay đổi | Frontend cần làm |
| --- | --- | --- | --- |
| 1.0.0 | 2026-11-20 | Hiện thực 22 mục tài liệu (25 action) của `FR-TRI-01`…`FR-TRI-14` | Dựng `SCR-41`…`SCR-45`. Ba điều bắt buộc: giới hạn lựa chọn kết luận theo `suggestedOutcome` (`BR-28`) và theo kết luận nhóm (`BR-35`); hiện ô `masked` như *"mở sau khi khoá"* chứ không bỏ hẳn (`BR-31`); đếm chữ ký theo `councilMemberCount` chứ không theo `approvals.length` (`BR-09`) |
| 1.0.1 | 2026-12-09 | Dòng `Rejected` của `approvals[]` không còn bị xoá khi gửi duyệt lại; người từng từ chối ký duyệt được. Không đổi field | Nếu đang đếm chữ ký bằng `approvals.length` thì đổi sang đếm `decision === 'Approved'` (đã là yêu cầu của `BR-09`). Hiện `comment` của dòng `Rejected` cả khi quyết định đã `PendingApproval` |
| 1.1.0 | 2026-12-25 | Thêm mã `409 ROUND_CRITERIA_NOT_CONFIGURED` ở `submit-for-approval` và `publish`: mốc ra kết luận mà không có khung riêng (Council 2) thì không gửi duyệt hay công bố được. Trước đó một quyết định không có gì để chấm vẫn đi qua. Phép chặn này là **tạm**, chờ chốt cách chấm Council 2 (Report 3 §5.4 #7) | Hiện thông điệp riêng cho mã này; đừng mời người dùng thử lại |
| 1.1.1 | 2026-12-25 | PATCH: kết quả nhận định được tính ngay sau khi khoá đánh giá và sau mỗi lần ghi quan sát, không còn chờ job 5 phút (`FR-OBS-10`, `NFR-03`) | Nạp lại ma trận sau khi khoá |
| 1.2.0 | 2026-12-25 | Thêm `GET /decisions/{id}/minutes-document/file` (`.docx`) và `GET /decisions/{id}/score-sheet/file` (`.xlsx`). Hai endpoint JSON giữ nguyên | Gọi bằng hàm tải tệp, không đọc envelope |
| 1.3.0 | 2026-12-25 | Ô ma trận thêm `provenance` (người ghi, phép đo, lý do và bằng chứng AI, commit). Thêm `GET /action-items/{id}/response-artifact/file`. `responseArtifactId` phải là tài liệu của chính nhóm, nếu không trả `404` | Hiện nguồn gốc ngay tại ô; cho nhóm trưởng chọn tài liệu đính kèm |
| 1.4.0 | 2026-12-26 | PM và Admin ngồi hội đồng của lượt chịu `BR-31` như thành viên khác: trụ Industry của ma trận bị che, `defense-scores/aggregate` trả `403 FORBIDDEN_BEFORE_JUDGMENT_LOCK`, tới khi khoá đánh giá | Không, nếu đã xử lý `masked` và mã này |
| 2.0.0 | 2026-12-26 | **⚠ Phá vỡ tương thích.** *Sinh viên*, theo `SCR-42` và `BR-23`: `triangulation-matrix` và `claim-results` trả `403 FORBIDDEN_ROLE` thay vì `200`; theo `SCR-57`: `studentOutcomes` của `GET /review-sessions/{id}/decision` chỉ còn dòng của chính người gọi. *PM không phụ trách nhóm*, theo `SCR-35` và `SCR-53`: ma trận che cột Internal (thêm field `internalMasked`), ma trận và `claim-results` trả `null` ở `spread` và ở kết quả lấy từ trụ Internal, `GET /action-items/{id}/response-artifact/file` trả `403 FORBIDDEN_ASSIGNMENT` thay vì `200`. Các vai khác không đổi | Màn sinh viên dùng `GET /me/results`, không gọi hai đường này. Khi `internalMasked` thì nói rõ cột chỉ dành cho GVHD và hội đồng (đã làm) |
