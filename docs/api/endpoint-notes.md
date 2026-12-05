# Ghi chú endpoint — bản trích từ code

> **File này được SINH RA — đừng sửa tay.** Nguồn là XML doc comment của từng action trong
> `backend/src/TriAssess.Api/Controllers/`. Sửa comment trong code rồi sinh lại:
>
> ```powershell
> node docs/api/build-endpoint-notes.mjs
> ```

Swagger UI **không còn hiển thị** ghi chú của endpoint: `SwaggerNotesFilter` gỡ `summary` và
`description` khỏi mọi operation để danh sách endpoint đọc được bằng mắt. Ghi chú vẫn sống trong
code (IDE tooltip, và checklist PR §5 #2 vẫn bắt mọi handler nêu mã FR), và được gom về đây để
đối chiếu khi làm. Muốn xem lại ghi chú ngay trên Swagger thì đặt `Swagger:ShowOperationNotes` = `true`.

**File này KHÔNG phải hợp đồng HTTP.** Request body, response body, mã lỗi đầy đủ và TypeScript
interface vẫn ở `docs/api/<module>.md`; khi hai bên lệch thì file module đúng, vì nó được cập nhật
từ code trong cùng PR (checklist §5 #12). Ở đây chỉ có ghi chú ngắn kèm ràng buộc phân quyền.

Tính tới 2026-12-04 (commit cuối chạm vào `Controllers/`): **217 action** trên **40 controller class** trong 36 file có action (`ApiControllerBase.cs` không khai action nào nên không được đếm).

**Ghi chú của từng module nằm ở file riêng** — `docs/api/endpoint-notes/<module>.md`. File này chỉ còn
mục lục và bảng *Chỗ chưa chuẩn*: người đọc ghi chú bao giờ cũng đang làm đúng một module, nên NaN phần còn lại chỉ làm trôi thanh cuộn.

## Mục lục

| Module | Ghi chú | Hợp đồng HTTP | Class | Action | Chỗ chưa chuẩn |
| --- | --- | --- | ---: | ---: | ---: |
| **AUTH** | [`endpoint-notes/auth.md`](endpoint-notes/auth.md) | [`auth.md`](auth.md) | 1 | 9 | — |
| **USR** | [`endpoint-notes/usr.md`](endpoint-notes/usr.md) | [`usr.md`](usr.md) | 7 | 31 | 2 |
| **ACD** | [`endpoint-notes/acd.md`](endpoint-notes/acd.md) | [`acd.md`](acd.md) | 5 | 29 | — |
| **REG** | [`endpoint-notes/reg.md`](endpoint-notes/reg.md) | [`reg.md`](reg.md) | 4 | 20 | — |
| **FWK** | [`endpoint-notes/fwk.md`](endpoint-notes/fwk.md) | [`fwk.md`](fwk.md) | 2 | 18 | — |
| **SCH** | [`endpoint-notes/sch.md`](endpoint-notes/sch.md) | [`sch.md`](sch.md) | 7 | 26 | 4 |
| **EVD** | [`endpoint-notes/evd.md`](endpoint-notes/evd.md) | [`evd.md`](evd.md) | 3 | 11 | 2 |
| **OBS** | [`endpoint-notes/obs.md`](endpoint-notes/obs.md) | [`obs.md`](obs.md) | 3 | 26 | — |
| **ANL** | [`endpoint-notes/anl.md`](endpoint-notes/anl.md) | [`anl.md`](anl.md) | 1 | 5 | 2 |
| **AI** | [`endpoint-notes/ai.md`](endpoint-notes/ai.md) | [`ai.md`](ai.md) | 1 | 9 | — |
| **TRI** | [`endpoint-notes/tri.md`](endpoint-notes/tri.md) | [`tri.md`](tri.md) | 4 | 25 | — |
| **RPT** | [`endpoint-notes/rpt.md`](endpoint-notes/rpt.md) | [`rpt.md`](rpt.md) | 2 | 8 | — |
| | | | **40** | **217** | **10** |

### 40 controller class, tra theo tên

| Module | Controller | Route gốc | Action |
| --- | --- | --- | ---: |
| **AUTH** | [`AuthController`](endpoint-notes/auth.md#authcontroller) | `/api/v1/auth` | 9 |
| **USR** | [`AuditLogsController`](endpoint-notes/usr.md#auditlogscontroller) | `/api/v1/audit-logs` | 1 |
|  | [`MeController`](endpoint-notes/usr.md#mecontroller) | `/api/v1/me` | 8 |
|  | [`PrivacyNoticeAdminController`](endpoint-notes/usr.md#privacynoticeadmincontroller) | `/api/v1/privacy-notice` | 5 |
|  | [`PrivacyNoticeController`](endpoint-notes/usr.md#privacynoticecontroller) | `/api/v1/privacy-notice` | 2 |
|  | [`PermissionReportsController`](endpoint-notes/usr.md#permissionreportscontroller) | `/api/v1/reports/permission` | 5 |
|  | [`SystemSettingsController`](endpoint-notes/usr.md#systemsettingscontroller) | `/api/v1/settings` | 3 |
|  | [`UsersController`](endpoint-notes/usr.md#userscontroller) | `/api/v1/users` | 7 |
| **ACD** | [`ImportBatchesController`](endpoint-notes/acd.md#importbatchescontroller) | `/api/v1/import-batches` | 1 |
|  | [`PeopleLookupController`](endpoint-notes/acd.md#peoplelookupcontroller) | `/api/v1/people-lookup` | 1 |
|  | [`RoundsController`](endpoint-notes/acd.md#roundscontroller) | `/api/v1/rounds` | 8 |
|  | [`TeamsController`](endpoint-notes/acd.md#teamscontroller) | `/api/v1/teams` | 3 |
|  | [`TermsController`](endpoint-notes/acd.md#termscontroller) | `/api/v1/terms` | 16 |
| **REG** | [`DemoWorkflowsController`](endpoint-notes/reg.md#demoworkflowscontroller) | `/api/v1/demo-workflows` | 2 |
|  | [`RegistrationVersionsController`](endpoint-notes/reg.md#registrationversionscontroller) | `/api/v1/registration-versions` | 6 |
|  | [`TeamRegistrationController`](endpoint-notes/reg.md#teamregistrationcontroller) | `/api/v1/teams` | 11 |
|  | [`UseCasesController`](endpoint-notes/reg.md#usecasescontroller) | `/api/v1/use-cases` | 1 |
| **FWK** | [`ClaimsController`](endpoint-notes/fwk.md#claimscontroller) | `/api/v1/claims` | 4 |
|  | [`FrameworksController`](endpoint-notes/fwk.md#frameworkscontroller) | `/api/v1/frameworks` | 14 |
| **SCH** | [`CouncilSlotsController`](endpoint-notes/sch.md#councilslotscontroller) | `/api/v1/council-slots` | 1 |
|  | [`CouncilsController`](endpoint-notes/sch.md#councilscontroller) | `/api/v1/councils` | 4 |
|  | [`ReviewSessionsController`](endpoint-notes/sch.md#reviewsessionscontroller) | `/api/v1/review-sessions` | 2 |
|  | [`RoomsController`](endpoint-notes/sch.md#roomscontroller) | `/api/v1/rooms` | 3 |
|  | [`RoundSchedulingController`](endpoint-notes/sch.md#roundschedulingcontroller) | `/api/v1/rounds` | 12 |
|  | [`ScheduleRunsController`](endpoint-notes/sch.md#schedulerunscontroller) | `/api/v1/schedule-runs` | 2 |
|  | [`SlotTemplatesController`](endpoint-notes/sch.md#slottemplatescontroller) | `/api/v1/slot-templates` | 2 |
| **EVD** | [`SubmissionsController`](endpoint-notes/evd.md#submissionscontroller) | `/api/v1` | 6 |
|  | [`ArtifactTypesController`](endpoint-notes/evd.md#artifacttypescontroller) | `/api/v1/artifact-types` | 3 |
|  | [`TeamRepositoryController`](endpoint-notes/evd.md#teamrepositorycontroller) | `/api/v1/teams/{teamId:int}/repository` | 2 |
| **OBS** | [`ObservationsController`](endpoint-notes/obs.md#observationscontroller) | `/api/v1` | 9 |
|  | [`MinutesController`](endpoint-notes/obs.md#minutescontroller) | `/api/v1/minutes` | 2 |
|  | [`CouncilSessionController`](endpoint-notes/obs.md#councilsessioncontroller) | `/api/v1/review-sessions/{reviewSessionId:int}` | 15 |
| **ANL** | [`AnalyticsController`](endpoint-notes/anl.md#analyticscontroller) | `/api/v1` | 5 |
| **AI** | [`AiRunsController`](endpoint-notes/ai.md#airunscontroller) | `/api/v1` | 9 |
| **TRI** | [`DecisionsController`](endpoint-notes/tri.md#decisionscontroller) | `/api/v1` | 10 |
|  | [`TriangulationController`](endpoint-notes/tri.md#triangulationcontroller) | `/api/v1` | 7 |
|  | [`ActionItemsController`](endpoint-notes/tri.md#actionitemscontroller) | `/api/v1/action-items` | 5 |
|  | [`CarryOversController`](endpoint-notes/tri.md#carryoverscontroller) | `/api/v1/rounds/{roundId:int}` | 3 |
| **RPT** | [`ResearchDatasetReportsController`](endpoint-notes/rpt.md#researchdatasetreportscontroller) | `/api/v1/reports/research-dataset` | 4 |
|  | [`RoundSummaryReportsController`](endpoint-notes/rpt.md#roundsummaryreportscontroller) | `/api/v1/reports/round-summary` | 4 |

## Chỗ chưa chuẩn

10 điểm lệch so với checklist PR §5 (#2 mã FR, #6 mã lỗi riêng, #7b `ProducesResponseType`). Đây là DANH SÁCH VIỆC, không phải lỗi chặn — script chỉ báo, không sửa. Mỗi dòng còn xuất hiện lại ở file ghi chú của chính module đó, để chủ sở hữu không phải lọc bảng này.

| Vị trí | Endpoint | Điểm lệch |
| --- | --- | --- |
| `AnalyticsController.GetMetricDefinitions` | `GET /api/v1/metric-definitions` | Chỉ khai 1 `[ProducesResponseType]` — thiếu nhánh lỗi |
| `AnalyticsController.GetMetricDefinitions` | `GET /api/v1/metric-definitions` | Remarks không liệt kê mã lỗi (`Lỗi: …`) |
| `ArtifactTypesController.List` | `GET /api/v1/artifact-types` | Chỉ khai 1 `[ProducesResponseType]` — thiếu nhánh lỗi |
| `ArtifactTypesController.List` | `GET /api/v1/artifact-types` | Remarks không liệt kê mã lỗi (`Lỗi: …`) |
| `MeController.GetUnreadCount` | `GET /api/v1/me/notifications/unread-count` | Remarks không liệt kê mã lỗi (`Lỗi: …`) |
| `MeController.MarkAllNotificationsRead` | `POST /api/v1/me/notifications/read-all` | Remarks không liệt kê mã lỗi (`Lỗi: …`) |
| `SlotTemplatesController.List` | `GET /api/v1/slot-templates` | Chỉ khai 1 `[ProducesResponseType]` — thiếu nhánh lỗi |
| `SlotTemplatesController.List` | `GET /api/v1/slot-templates` | Remarks không liệt kê mã lỗi (`Lỗi: …`) |
| `RoomsController.List` | `GET /api/v1/rooms` | Chỉ khai 1 `[ProducesResponseType]` — thiếu nhánh lỗi |
| `RoomsController.List` | `GET /api/v1/rooms` | Remarks không liệt kê mã lỗi (`Lỗi: …`) |
