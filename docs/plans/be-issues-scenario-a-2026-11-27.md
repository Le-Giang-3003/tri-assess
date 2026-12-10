# Lỗi BE phát hiện khi chạy tay Kịch bản A — 2026-11-27

> Nguồn: chạy tay Kịch bản A (`docs/plans/defense-demo-three-workflows.md`) trên dữ liệu demo.
> Các lỗi **FE** đã sửa trên nhánh `Feature/FE_Fix_ScenarioA_Findings_2026-11-27` (xem Phụ lục) — file này
> chỉ giữ phần **BE cần sửa**. Đường dẫn tính từ `backend/src/`.

| # | Mức | Việc | Module |
| --- | --- | --- | --- |
| 1 | **Cao** | Nhận xét từ chối bị xoá khi gửi duyệt lại — mất lịch sử từ chối | TRI |
| 2 | Trung bình | Snapshot số đo `Succeeded` nhưng `values: []`, không nói vì sao | ANL |
| 3 | Trung bình | Thông điệp lỗi in giờ **UTC** — người dùng đọc lệch 7 tiếng | Chung |
| 4 | — | Ba lỗi đã biết, nhắc lại vì Kịch bản A đụng phải | TRI, OBS |

---

## 1. Nhận xét từ chối bị xoá khi gửi duyệt lại (Cao)

> ✅ **Đã sửa 2026-12-09** theo phương án (a): `ClearSignaturesAsync` chỉ xoá dòng `Approved`; người đang từ chối được cập nhật tại chỗ, người từng từ chối ký duyệt thì dòng của họ đổi thành `Approved` (khoá duy nhất `DecisionId`+`LecturerId`). Đã chạy lại trên SQL Server thật ở bước *gửi duyệt lại* — `approvals[]` còn dòng `Rejected` kèm nhận xét. `docs/api/tri.md` 1.0.1. Phần mô tả dưới đây giữ nguyên làm lịch sử.

**Hiện tượng.** Thành viên hội đồng bấm *Từ chối* kèm nhận xét → quyết định về `Draft`, nhận xét còn đó.
Chủ tịch sửa rồi bấm *Gửi ký duyệt* → nhận xét **biến mất**. Không còn dấu vết ai đã từ chối, vì sao, lúc nào.

**Căn cứ.**

- `TriAssess.Application/Triangulation/Common/DecisionWriteGuard.cs:156` — `ClearSignaturesAsync` `RemoveRange`
  **mọi** dòng `DecisionApprovals` của quyết định, không phân biệt `Approved` / `Rejected`.
- `TriAssess.Application/Triangulation/Commands/DecisionApprovalCommands.cs:92` — nhánh từ chối: xoá sạch rồi thêm
  một dòng `Rejected` mang `Comment` ("giữ lại như chữ ký duy nhất còn lại, để hội đồng biết phải sửa gì").
- `TriAssess.Application/Triangulation/Commands/DecisionCommands.cs:464` — `submit-for-approval` gọi lại
  `ClearSignaturesAsync` → dòng `Rejected` vừa giữ bị xoá luôn.

**Vì sao là lỗi.** FR-TRI-08 bắt nhận xét khi từ chối chính là để có lý do lưu lại; sau một vòng từ chối → sửa →
gửi lại, biên bản không còn chứng cứ rằng quyết định từng bị bác. `AuditLogs` có ghi thao tác xoá nhưng không
có API nào đọc ra cho hội đồng.

**Đề xuất (chọn một).**

- **(a) Nhỏ nhất:** `ClearSignaturesAsync` chỉ xoá dòng `Approved`; dòng `Rejected` giữ lại. Kiểm lại mọi chỗ đếm
  chữ ký cho BR-09 — phải đếm `Decision == Approved`, không đếm `Count()`. Lưu ý khoá duy nhất
  (`DecisionId`, `LecturerId`) nếu có: người từng từ chối ký lại sẽ đụng khoá → cần cập nhật dòng thay vì thêm.
- **(b) Đúng hơn:** thêm bảng / cột lịch sử (`DecisionRejections` hoặc `RejectedRound`) và trả ra trong
  `GET /review-sessions/{id}/decision` dưới một field mới, ví dụ `rejections[]`.

Đổi response thì tăng phiên bản `docs/api/tri.md`. FE hiện đã hiển thị dòng `Rejected` có `comment` (xem Phụ lục),
nên với (a) FE không phải sửa gì.

**Test cần thêm:** từ chối → sửa → gửi lại → `GET decision` vẫn thấy nhận xét; BR-09 vẫn đếm đúng.

---

## 2. Snapshot số đo `Succeeded` nhưng rỗng (Trung bình)

**Hiện tượng.** Tab *Số đo* (FR-ANL-02) của một nhóm đã niêm phong trả `status: "Succeeded"`, `values: []`.
Người xem không biết là "nhóm không có hoạt động" hay "hệ thống chưa lấy được dữ liệu".

**Căn cứ.** `TriAssess.Application/Analytics/Common/AnalyticsSnapshotService.cs:164–175` — vòng `foreach` qua
`result.Values` rồi đặt `Succeeded` vô điều kiện. Khi repository chưa từng đồng bộ (hoặc `GitHub:AccessToken`
để trống ở máy dev), `result.Values` rỗng mà vẫn ra `Succeeded`.

**Đề xuất.** Khi không có số đo nào, hoặc ghi `Failed` kèm lý do (job tự thử lại, đúng ý thiết kế "tự bù"),
hoặc giữ `Succeeded` nhưng thêm field `emptyReason` (`RepositoryNeverSynced` / `ProviderNotConfigured` /
`NoActivity`). Phương án đầu không đổi hợp đồng API.

**FE đã che tạm:** `features/obs/components/SessionTabs.tsx` hiện ghi chú *"repository có thể chưa được đồng bộ
trước lúc niêm phong"* khi `values` rỗng — xoá được khi BE trả lý do thật.

---

## 3. Thông điệp lỗi in giờ UTC (Trung bình)

**Hiện tượng.** `detail` của lỗi 409 in giờ dạng `2026-11-20 02:00 UTC`, trong khi mọi chỗ khác của UI hiện giờ
Việt Nam. Người dùng đọc "02:00" và tưởng hạn đã qua / chưa tới — lệch 7 tiếng.

**Căn cứ** — 15 thông điệp ở `TriAssess.Application/Common/Errors/`:

| File | Dòng |
| --- | --- |
| `AiErrors.cs` | 101 |
| `AnalyticsErrors.cs` | 60 |
| `EvidenceErrors.cs` | 42, 50 |
| `ObservationErrors.cs` | 30, 141, 241 |
| `RegistrationErrors.cs` | 138, 173, 211, 219 |
| `SchedulingErrors.cs` | 29, 61 |
| `TriangulationErrors.cs` | 253, 289 |

Cùng kiểu, ngoài `Errors/`: `Scheduling/Common/Phase2RoomAssigner.cs:67`,
`TriAssess.Infrastructure/Email/SmtpEmailSender.cs:167, 215`, `LoggingEmailSender.cs:68` — **email gửi sinh viên
cũng in UTC**, đáng sửa nhất vì người nhận không có UI nào quy đổi hộ.

**Đề xuất.** Một helper dùng chung (ví dụ `DisplayTime.Format(DateTime utc)`) đổi sang `Asia/Ho_Chi_Minh` và in
`HH:mm dd/MM/yyyy (GMT+7)`, đọc múi giờ từ cấu hình chứ không hard-code (NFR-21; SRS §5.2 quy ước timezone).
Tốt hơn nữa: đưa thời điểm vào `extensions` của ProblemDetails (ví dụ `"lockAt": "2026-11-20T02:00:00Z"`) để FE tự
định dạng — khi đó tăng phiên bản các file `docs/api/*.md` liên quan.

---

## 4. Lỗi đã biết, Kịch bản A đụng phải

Đã có trong `CLAUDE.md` §6 — nhắc lại vì chúng làm demo trông như hỏng:

- **Ma trận tam giác tính lại mỗi 5 phút.** Chốt nhận định xong, gợi ý kết luận và nút *Gửi ký duyệt* có thể còn
  đọc dữ liệu cũ tới 5 phút; BR-28/BR-32 kiểm trên ma trận cũ. Khi demo: chờ một chu kỳ job.
- **Chưa có SignalR hub của `FR-OBS-11`** — ba thành viên cùng ghi biên bản không thấy dòng của nhau tới khi tải
  lại; NFR-03 (2 giây) chưa đạt.
- **Nhận định thiếu trụ Internal kẹt ở `Pending`** — nếu GVHD chưa nhập đánh giá nội bộ trước khoá thì nhận định
  không bao giờ ra `Agreement`/`Conflict`. Cần quyết định: coi là `InsufficientEvidence` sau khoá, hay chặn khoá.

---

## 5. Không phải lỗi — đừng sửa

- `MyClaimResultDto` (`Reporting/Common/MyResultDtos.cs:95–120`) **cố ý** không có giá trị từng trụ: đó là dữ
  liệu RQ2, chỉ xuất ẩn danh.
- Sửa nhận định sau khi khoá đánh giá là **đúng** FR-OBS-04. Chỗ sai là tài liệu:
  `docs/plans/manual-test-by-role.md` dòng 113 (bước A7) ghi "Tab Nhận định không sửa được nữa" — cần sửa câu đó.
- Mốc `OutcomeMode = None` trả 409 khi gửi `finalOutcome` (`DecisionCommands.cs:274`) là đúng BR-27; FE nay không
  vẽ ô kết luận cho mốc đó nữa.

---

## Phụ lục — FE đã sửa trên nhánh `Feature/FE_Fix_ScenarioA_Findings_2026-11-27`

Để BE biết FE đã che những gì, tránh sửa trùng:

| Sửa | File |
| --- | --- |
| Mutation của TRI nạp lại cả màn *Kết quả của tôi* (key `['rpt','my-results']`) — trước đây trả lời mục cần xử lý xong phải F5 | `features/tri/api/tri-api.ts` |
| Chỉ nhóm trưởng thấy form trả lời mục cần xử lý (BR-05) — trước đây thành viên thấy form rồi ăn 403 | `features/rpt/pages/MyResultsPage.tsx` (+ test) |
| Mốc `None` không còn ô kết luận; bỏ ô sửa biên bản (PATCH không nhận `minutes`), biên bản hiện chỉ đọc | `features/tri/components/DecisionTab.tsx`, `features/tri/types/index.ts` |
| Người đã ký không còn thấy nút *Ký duyệt* (tránh 409 "đã ký") | `features/tri/components/DecisionTab.tsx` |
| Hiện nhận xét của người từ chối khi quyết định về nháp | `features/tri/components/DecisionTab.tsx` |
| Dashboard sinh viên chỉ hiện buổi **sắp tới**, bỏ buổi đã huỷ / đã qua | `features/sch/components/DashboardPanels.tsx` |
| Ghi chú khi snapshot số đo rỗng (mục 2) | `features/obs/components/SessionTabs.tsx` |
