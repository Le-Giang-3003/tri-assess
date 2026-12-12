# Backend Audit — TriAssess, 2026-12-11

> **Đây là báo cáo RÀ SOÁT, không phải thay đổi code.** Không một file source, migration hay tài liệu nào
> đang có bị sửa, tạo hay xoá khi dựng báo cáo này; database không bị chạm. Sản phẩm duy nhất là file này
> cộng thư mục phụ `backend-audit-2026-12-11/` (12 file ma trận truy vết, một file một module).
>
> Báo cáo **bổ sung** cho `docs/plans/be-open-issues.md`, không thay nó. Mục nào đã có mã `A1`…`E1` ở đó thì
> báo cáo này trỏ tới chứ không kể lại.

| | |
| --- | --- |
| Phạm vi | `backend/TriAssess.slnx` — 4 project `src/` + 2 project `tests/`, ~128 000 dòng |
| Đối chiếu với | `docs/srs/` (Report 3 §3, §4, §5) · `docs/api/` · `docs/reports/Report4_Software_Design_Document.md` §2 · `docs/ops/deployment.md` |
| Phủ | **12/12 module · 98/98 FR · 28 NFR · 42 BR · 71 bảng · 217 action trên 40 controller** |
| Ngày | 2026-12-11 |

---

## 1. Executive Summary

Backend TriAssess **kỷ luật hơn mức bình thường của một đồ án**, và điều đó đo được chứ không phải cảm nhận:
`src/` có **0 `TODO`/`FIXME`/`HACK`/`NotImplementedException`**, **0 câu raw SQL hay `ExecuteUpdate`/
`ExecuteDelete`** (nên NFR-13 không có lỗ nào), **0 lời gọi EF async thiếu `CancellationToken`**, **0 hằng số
ngưỡng nghiệp vụ** trong Application/Infrastructure (NFR-21 sạch), và **71 bảng của migration khớp từng tên
với Report 4 §2.3, không lệch một bảng nào theo cả hai chiều**. Kiến trúc bốn tầng không bị xuyên: không
command nào ghi vòng qua interceptor audit, và 11 service guard/access giữ phân quyền ở một chỗ cho mỗi luật.

Ở mức FR: **81/98 IMPLEMENTED · 17/98 PARTIALLY_IMPLEMENTED · 0 NOT_IMPLEMENTED · 0 PLACEHOLDER**. Không FR
nào là lớp rỗng — mọi FR đều có controller/handler/Domain thật, và `FR-FWK-06` đúng là không có controller vì
nó là seeder.

**Nhưng "98 FR có code" không bằng "hệ thống chạy được một kỳ".** Audit tìm ra bốn thứ chặn đúng nghĩa:

1. **`[F16]` AI không bao giờ đọc nội dung tài liệu.** `AiPromptBuilder` hard-code `Excerpt: null`, nên **5
   trong 6 check AI** chỉ nhận được *tên file*. Đây là **thiếu nghiêm trọng nhất chưa được ghi ở bất kỳ tài
   liệu nào** — không có trong `CLAUDE.md` §6, không có trong `be-open-issues.md`.
2. **`[F1]` không khung nào ở trạng thái `Published`, và `SE-DEFENSE-1.2` chưa seed dòng nào.** Trên một
   database dựng từ migration, không mốc nào ra khỏi `Draft` và `FR-TRI-13` không thực thi được end-to-end.
3. **`[F2]` `GET /teams/{id}` trả email và mã của mọi sinh viên cho bất kỳ tài khoản đã đăng nhập** — không
   role, không assignment guard. Tám endpoint đọc cấu hình khác cũng trống cả hai lớp.
   **→ ĐÃ SỬA 2026-12-11** *(sau khi báo cáo này được viết)*: `TeamIdentifierVisibility` che
   `studentCode`, `lecturerCode` và `email` với người không có quan hệ với nhóm; `docs/api/acd.md`
   lên 2.0.0. Tám endpoint cấu hình còn lại **vẫn mở** — rủi ro thấp hơn nhiều, xem §6.
4. **`[F15]` 5 trong 12 sự kiện thông báo không bao giờ được gửi**, trong đó có hai sự kiện *có hạn*
   (24 h trước `LockAt`, action item đến hạn) mà không job nào quét. Cộng với `FR-OBS-09` và `FR-ANL-04` —
   hai FR mà SRS dùng động từ *"cảnh báo"* / *"gửi"* nhưng code chỉ có query — toàn bộ **cơ chế đẩy
   (push) của hệ thống chỉ hoàn thiện một nửa**.

Ngoài ra ba NFR vận hành chưa đạt: **NFR-02** (không benchmark 60 nhóm/40 GV/120 s), **NFR-17** (không test
ranh giới tầng, CI không thu coverage, 3 BR không test nào nêu tên), **NFR-19** (không `Dockerfile`,
không `docker-compose.yml` trong repo). Và mã 403 thứ ba của NFR-05 — `FORBIDDEN_BEFORE_JUDGMENT_LOCK`, được
ném ở 7 chỗ trong production — **không một test nào assert**.

**Đánh giá một câu:** phần *xây* đã xong và xong tốt; phần *vận hành được trên môi trường sạch* còn bốn việc
chặn, và phần *bảo đảm bằng test* còn một khoảng rõ rệt đúng ở những luật khó nhất.

---

## 2. Backend Architecture Overview

**Clean Architecture bốn tầng, và ranh giới không bị xuyên ở đâu cả.**

```
TriAssess.Api  (8 619 dòng)  →  Application
TriAssess.Application (48 481)  →  Domain
TriAssess.Domain (8 564)  →  không tham chiếu package nào
TriAssess.Infrastructure (28 986)  →  Application → Domain
```

| Thành phần | Hiện trạng |
| --- | --- |
| Controller | **41 file / 40 class / 217 action**, một class một file (checklist §7c); tất cả kế thừa `ApiControllerBase` và trả qua `Payload`/`PagedPayload`/`CreatedPayload`/`AcceptedPayload` |
| CQRS | MediatR, vertical slice: command/query + validator + response DTO + handler cùng file; 16 thư mục module trong `Application/` |
| Envelope | `{success, data, meta}` dựng ở `ApiControllerBase`; `traceId` lấy `Activity.Current?.Id ?? HttpContext.TraceIdentifier`, `timestamp` từ `IDateTimeProvider` |
| Lỗi | RFC 9457 qua `AddExceptionHandler<AppExceptionHandler>()` + `AddProblemDetails()`; **215 mã lỗi** khai ở `ErrorCodes.cs`, mỗi nguyên nhân một mã |
| Phân quyền | 3 lớp: `[Authorize(Roles)]` → `IAssignmentGuard` → `BR-31`; **11 service** guard/access |
| Pipeline | `UseExceptionHandler` → `UseForwardedHeaders` *(chỉ khi khai `KnownProxies`)* → Swagger *(Dev+Staging)* → HSTS → `UseHttpsRedirection` → `UseCors` → `UseRateLimiter` → `UseAuthentication` → `AccountGateMiddleware` → `UseAuthorization` → `MapControllers` → `/health` |
| Interceptor | `AuditLogInterceptor` (NFR-13) · `AuditableEntityInterceptor` · `ConcurrencyTokenInterceptor` (`int RowVersion`) |
| Job nền | **6 hosted service**: `BackgroundJobWorker`, `SubmissionSealingService`, `RepositorySyncBackgroundService`, `AnalyticsSnapshotBackgroundService`, `ClaimResultRecomputeBackgroundService`, `RevisionFollowUpBackgroundService` |
| Build | `net8.0`, `LangVersion 12.0` ghim có chủ ý, `Nullable enable`, **`TreatWarningsAsErrors true`** |
| Test | `TriAssess.Application.UnitTests` (1 083 fact) + `TriAssess.Api.IntegrationTests` (313 fact / 18 file), cả hai trên SQLite; EF InMemory **cố ý không dùng** |

**Điểm kiến trúc đáng giữ nhất**: mỗi luật nghiệp vụ khó có **đúng một** chỗ hiện thực — `ManualJudgmentWriter`
(hai trụ ghi tay), `DecisionWriteGuard` (BR-28/32/35), `FrameworkEditGuard` (BR-21), `NotificationWriter`
(thông báo), `AiPromptBuilder.Scrub` (NFR-26), `TriangulationAlgorithm` (TRI-2, thuần, ở Domain),
`SubmissionLockAt` (BR-19), `SchedulePublishReadiness` (dùng chung giữa ACD preflight và SCH publish).

---

## 3. Feature Implementation Overview

| Module | FR | ✅ | ⚠️ Partial | Action | Bảng | Việc chặn nặng nhất còn lại |
| --- | --- | --- | --- | --- | --- | --- |
| AUTH | 6 | 5 | 1 | 9 | — | Thư gửi đi không có hàng đợi gửi lại `[F9]` |
| USR | 6 | 5 | 1 | 25 | — | Chưa xác minh GitHub username; 2 sự kiện chưa vào chuông |
| ACD | 9 | 8 | 1 | 28 | 13 | ~~`GET /teams/{id}` rò email sinh viên~~ **đã sửa 2026-12-11** |
| REG | 10 | 8 | 2 | 20 | 6 | Thông báo baseline chỉ có một đường `[F9]` |
| FWK | 7 | 5 | 2 | 18 | 4 | **Không khung nào `Published`; `SE-DEFENSE-1.2` chưa seed `[F1]`** |
| SCH | 13 | 11 | 2 | 27 | 11 | Chưa benchmark NFR-02 `[F8]` |
| EVD | 8 | 6 | 2 | 11 | 2 | **Không có trần body của Kestrel `[F4]`**; PAT thay GitHub App |
| OBS | 11 | 9 | 2 | 26 | 5 | **Chưa có kênh realtime (NFR-03 chưa đạt)**; biên bản chưa khoá theo quyết định |
| ANL | 4 | 2 | 2 | 5 | 6 | **Cảnh báo sớm không được gửi `[F15]`**; thiếu nguồn SonarQube/coverage |
| AI | 5 | 4 | 1 | 9 | 3 | **AI không đọc nội dung tài liệu `[F16]`** |
| TRI | 14 | 14 | 0 | 25 | 8 | FR-TRI-13 không chạy được vì `[F1]`; FR-TRI-08 không test nào nêu tên |
| RPT | 5 | 4 | 1 | 14 | 1 | **5/12 sự kiện thông báo chưa gửi `[F15]`** |
| **Tổng** | **98** | **81** | **17** | **217** | **71** | |

Ma trận truy vết đầy đủ từng FR: **`backend-audit-2026-12-11/<module>.md`** (xem §4).

---

## 4. Requirement Traceability Matrix

Ma trận đầy đủ — mỗi FR một dòng với *hành vi SRS yêu cầu · trạng thái · hiện thực thật · thiếu/gap ·
evidence là đường dẫn file thật · priority* — nằm ở **thư mục phụ**, một file một module, theo đúng khuôn
`docs/plans/apidog/waves/*.md` dùng. File này giữ vai mục lục và bảng trạng thái.

| Module | File | FR | Trạng thái không phải IMPLEMENTED |
| --- | --- | --- | --- |
| AUTH | [`auth.md`](backend-audit-2026-12-11/auth.md) | 6 | FR-AUTH-05 ⚠️ |
| USR | [`usr.md`](backend-audit-2026-12-11/usr.md) | 6 | FR-USR-04 ⚠️ |
| ACD | [`acd.md`](backend-audit-2026-12-11/acd.md) | 9 | FR-ACD-03 ⚠️ |
| REG | [`reg.md`](backend-audit-2026-12-11/reg.md) | 10 | FR-REG-04 ⚠️ · FR-REG-05 ⚠️ |
| FWK | [`fwk.md`](backend-audit-2026-12-11/fwk.md) | 7 | FR-FWK-02 ⚠️ · FR-FWK-06 ⚠️ |
| SCH | [`sch.md`](backend-audit-2026-12-11/sch.md) | 13 | FR-SCH-05 ⚠️ · FR-SCH-13 ⚠️ |
| EVD | [`evd.md`](backend-audit-2026-12-11/evd.md) | 8 | FR-EVD-01 ⚠️ · FR-EVD-07 ⚠️ |
| OBS | [`obs.md`](backend-audit-2026-12-11/obs.md) | 11 | FR-OBS-09 ⚠️ · FR-OBS-11 ⚠️ |
| ANL | [`anl.md`](backend-audit-2026-12-11/anl.md) | 4 | FR-ANL-02 ⚠️ · FR-ANL-04 ⚠️ |
| AI | [`ai.md`](backend-audit-2026-12-11/ai.md) | 5 | FR-AI-02 ⚠️ |
| TRI | [`tri.md`](backend-audit-2026-12-11/tri.md) | 14 | — *(FR-TRI-13 có code đủ nhưng bị `[F1]` chặn khi chạy)* |
| RPT | [`rpt.md`](backend-audit-2026-12-11/rpt.md) | 5 | FR-RPT-04 ⚠️ |

**Sáu trạng thái dùng trong ma trận**

| Trạng thái | Nghĩa |
| --- | --- |
| `IMPLEMENTED` | Có đủ Controller → Command/Query + Handler → Domain → EF → migration, và mọi tiêu chí chấp nhận của FR được hiện thực |
| `PARTIALLY_IMPLEMENTED` | Luồng chính chạy nhưng **thiếu một tiêu chí chấp nhận cụ thể**, nêu rõ ở cột *Thiếu / Gap* |
| `NOT_IMPLEMENTED` | Không có đường code nào — **không FR nào của backend ở trạng thái này** |
| `PLACEHOLDER` | Có lớp/endpoint nhưng thân rỗng hoặc trả dữ liệu giả — **không FR nào ở trạng thái này** |
| `NEEDS_VERIFICATION` | Không kết luận được bằng đọc code, cần chạy thật — **không FR nào ở trạng thái này** |
| `OUT_OF_SCOPE` | Không thuộc backend |

---

## 5. Unimplemented Features

**Không FR nào của 98 FR là NOT_IMPLEMENTED.** Những thứ dưới đây là *thành phần* bị thiếu bên trong một FR
đã có code, hoặc là yêu cầu phi chức năng chưa có hiện thực nào.

### `[F16]` AI không bao giờ trích nội dung tài liệu — **Critical**

- **Nơi**: `backend/src/TriAssess.Application/AiAssessment/Common/AiPromptBuilder.cs:140-146,165` ·
  `backend/src/TriAssess.Application/Common/Abstractions/IAiAssessmentClient.cs:89-90` ·
  `backend/src/TriAssess.Infrastructure/Ai/ClaudeAiAssessmentClient.cs:335`
- **Mong đợi** (`FR-AI-02`): sáu check AI đọc được SRS, SDD, báo cáo test và sản phẩm để kết luận về số use
  case/transaction, khớp SRS ↔ sản phẩm, SDD ↔ code, ngôn ngữ báo cáo, độ tin cậy báo cáo test.
- **Thực tế**: `AiPromptBuilder` dựng `AiDocumentInput(ArtifactTypeCode, FileName, Excerpt)` với
  **`Excerpt: null` hard-code**; ghi chú ngay trên đó thừa nhận chưa trích được `.docx`/`.pdf`, và client nối
  thêm chuỗi `" (chưa trích được nội dung)"`. Nên **5 trong 6 check** (`ai.usecase_transaction_count` B2,
  `ai.srs_product_match` TC3, `ai.sdd_code_match` TC4, `ai.test_report_credibility` TC5,
  `ai.report_language_english` C1b) chỉ nhận được **tên file**. Chỉ `ai.usecase_code_found` (B1) chạy được vì
  nó đọc code inventory chứ không đọc tài liệu.
- **Hệ quả**: trụ Industry của AI cho ra kết quả không có căn cứ nhưng **vẫn mang `confidence`**, và NFR-22
  (precision ≥ ngưỡng) / NFR-23 không đo được trên dữ liệu thật.
- **Chưa được ghi ở đâu cả** — đây là khác biệt lớn nhất giữa `CLAUDE.md` §6 và code.

### `[F15]` Hệ thống không có đường ĐẨY hoàn chỉnh — **High**

Ba FR dùng động từ *gửi / cảnh báo* nhưng code chỉ có đường *đọc*:

| FR | SRS đòi | Code có | Nơi |
| --- | --- | --- | --- |
| `FR-RPT-04` | 12 sự kiện vào chuông | **7 sự kiện**; `RegistrationOpened`, `LockAtApproaching`, `SubmissionSealed`, `ActionItemDue`, `EarlyWarning` chỉ là hằng số, `grep` ra 0 chỗ dùng | `src/TriAssess.Domain/SystemConfig/Notification.cs:85-118` |
| `FR-ANL-04` | *gửi* cảnh báo sớm cho GVHD và nhóm **trước mỗi mốc** | một query `GET /teams/{id}/early-warnings`; không job, không email, `NotificationTypes.EarlyWarning` không dùng | `src/TriAssess.Application/Analytics/Queries/GetEarlyWarningsQuery.cs:26` |
| `FR-OBS-09` | tính A3/S1/S2 ngay khi có dữ liệu và **cảnh báo** GVHD + sinh viên | `IndividualEligibilityCalculator` chỉ được gọi từ hai chỗ ĐỌC; không command OGA/điểm danh nào gọi nó | `src/TriAssess.Application/Observations/Common/IndividualEligibilityCalculator.cs` |

Hai trong năm sự kiện thiếu (`LockAtApproaching` 24 h trước `LockAt`, `ActionItemDue`) là sự kiện **có hạn**,
tức bắt buộc cần một job quét — hiện không có job nào.

### `[F1]` Không khung nào ở trạng thái `Published`; `SE-DEFENSE-1.2` chưa seed — **Critical**

- **Nơi**: `backend/src/TriAssess.Infrastructure/Persistence/DatabaseSeeder.cs:147` ·
  `backend/src/TriAssess.Domain/Framework/FrameworkCatalog.cs:17-32,62`
- Seeder nạp `SE-REVIEW-1 v1`, `SE-REVIEW-2 v1`, `SE-COMMITTEE-1.1 v1` ở `Status = Draft` và **không
  publish**; khung `SE-DEFENSE-1.2` **không có dòng nào**. Vì khung `DefenseCommittee` rỗng không publish
  được, `FR-TRI-13` (ma trận điểm Council 1.2) không thực thi được end-to-end trên database sạch.
- **Đây là quyết định có chủ ý**, chờ Report 3 §5.4 #2, #3, #4, #5 — nhưng hệ quả là *hệ thống không chạy
  được một kỳ nào* cho tới khi GVHD chốt và PM publish. Cần GVHD/nhóm trưởng chốt.
- Phụ: seeder tạo **12** nhận định cho `SE-REVIEW-1` trong khi `FR-FWK-06` nói **11** (dòng thứ 12 là `R1-12`
  đề xuất, Report 3 §5.4 #5) — xem §10.

### `[F12]` Không có `Dockerfile` hay `docker-compose.yml` — **Low**

- NFR-19 đòi môi trường dựng lại được. `find` cả repo không ra file nào. Deploy hiện dựa hoàn toàn vào
  MonsterASP + 3 workflow ở `.github/workflows/` (`docs/ops/deployment.md`).

### Hai interface ngoài của SRS §4.1 chưa nối — **Medium**

- **Interface 3 (SonarQube)** và **4 (coverage)**: `MetricProviders` khai cả ba provider, nhưng seed chỉ có
  **5 metric GitHub + 1 Coverage, 0 SonarQube**, và `line_coverage` được seed nhưng không bao giờ điền —
  `MetricCalculator.cs:111` không có đường nhận Cobertura XML. Hệ quả: `QualityTrend` của `FR-ANL-03` rỗng.

---

## 6. Incomplete Features

17 FR `PARTIALLY_IMPLEMENTED`; chi tiết từng dòng ở thư mục phụ. Dưới đây là phần thiếu, nhóm theo nguyên
nhân, **không kể lại** những gì §5 đã nói.

### `[F2]` Chín endpoint đọc trống **cả hai** lớp của NFR-05 — **Critical**

> **ĐÃ SỬA 2026-12-11, phần nặng nhất.** `GET /teams/{id}` nay đi qua
> `backend/src/TriAssess.Application/Academic/Common/TeamIdentifierVisibility.cs` — cửa duy nhất che
> `studentCode`, `lecturerCode` và `email`; chỉ PM, Admin, thành viên nhóm, GVHD của nhóm và thành viên
> hội đồng của một lượt còn hiệu lực của nhóm thấy giá trị thật, người khác nhận `null`. Che chứ không
> chặn, nên hợp đồng `any` không đổi; `docs/api/acd.md` lên **2.0.0** (⚠ phá vỡ tương thích vì bốn field
> thành nullable). 8 unit test + 2 integration test phủ allow+deny của từng vai
> (`TeamIdentifierVisibilityTests.cs`, `AcdEndpointTests.cs`). **Tám endpoint đọc cấu hình còn lại
> (`TermsController`, `RoundsController`, `RoomsController`, `SlotTemplatesController`) vẫn trống cả hai
> lớp** — chúng chỉ trả cấu hình kỳ/mốc/phòng/mẫu slot, không trả định danh cá nhân.

- **Nơi**: `backend/src/TriAssess.Api/Controllers/TeamsController.cs:31,40` ·
  `backend/src/TriAssess.Application/Academic/Queries/ListTeamsQuery.cs:118` ·
  `backend/src/TriAssess.Application/Academic/Common/AcademicProjections.cs:102-140`
- **Mong đợi**: NFR-05 — mọi endpoint kiểm **cả** account role **và** phân công.
- **Thực tế**: trong 217 action, 6 là `[AllowAnonymous]` (đều của `AuthController`, đúng thiết kế) và **47
  không giới hạn role**. Đối chiếu từng cái với guard ở handler cho thấy **38 cái an toàn** (guard nằm ở
  handler: `EvidenceAccess`, `ObservationAccess`, `RegistrationAccess`, `TriangulationAccess`,
  `IAssignmentGuard`), nhưng **9 cái không có cả hai**:
  `TeamsController.Get` · `TermsController.List`/`Get`/`GetOgaComponents`/`ListRounds` ·
  `RoundsController.Get`/`GetRequiredArtifactTypes` · `RoomsController.List` · `SlotTemplatesController.List`.
- **Nặng nhất là `GET /teams/{id}`**: class chỉ có `[Authorize]` (`:31`), action không có `[Authorize(Roles)]`
  (`:40`), và `GetTeamQueryHandler` (`:118`) **không gọi guard nào** — chỉ
  `db.Teams.Where(...).ProjectToDetail()`. `ProjectToDetail` trả `TeamMemberDto { StudentCode, FullName,
  Email, … }` và `TeamSupervisorDto { LecturerCode, FullName, Email, … }`. Nghĩa là **bất kỳ tài khoản đã
  đăng nhập nào — kể cả một sinh viên của nhóm khác — đọc được email và mã của toàn bộ sinh viên và giảng
  viên của mọi nhóm**, chỉ cần đoán `id` tuần tự.
- **Hai tài liệu xung đột thật về chính endpoint này** — xem §10. Tám endpoint còn lại chỉ trả cấu hình
  (kỳ, mốc, phòng, mẫu slot), rủi ro thấp hơn nhiều.

### `[F4]` Không có trần body ở tầng host — **High**

- **Nơi**: `backend/src/TriAssess.Api/Program.cs` (không có `ConfigureKestrel` / `MaxRequestBodySize`), không
  `[RequestSizeLimit]` ở controller nào, không `MultipartBodyLengthLimit` trong `appsettings*.json` ·
  `backend/src/TriAssess.Application/Evidence/Commands/UploadArtifactCommand.cs:129`
- NFR-07 cho phép file tới **50 MB** (`ArtifactFileRules.MaxFileBytes`), nhưng mặc định của Kestrel là
  **30 MB**. File 30–50 MB bị chặn ở host **trước khi** vào handler, và Kestrel trả `413` **thô, ngoài
  envelope RFC 9457**, nên FE không có mã lỗi để hiển thị.

### `[F5]` File mồ côi khi từ chối stream quá cỡ — **Medium**

- **Nơi**: `backend/src/TriAssess.Application/Evidence/Commands/UploadArtifactCommand.cs:133-138`
- Với stream không `CanSeek`, trần dung lượng chỉ biết được **sau** khi `artifactStore.SaveAsync` đã ghi.
  Comment trong code thừa nhận đánh đổi này. Không có job dọn file mồ côi, nên một client gửi lặp file quá cỡ
  làm đầy đĩa mà không để lại dòng `SubmissionArtifacts` nào.

### `[F6]` Hàng đợi job nằm trong bộ nhớ, không có phục hồi job treo — **Medium**

- **Nơi**: `backend/src/TriAssess.Infrastructure/Imports/BackgroundJobQueue.cs:14-19`
- `Channel.CreateBounded(100, FullMode.Wait)`. Comment thừa nhận: khởi động lại giữa đường để
  `ImportBatches` (và `GeneratedReports` của `FR-RPT-02`, `FR-RPT-05`) **đứng mãi ở `Processing`**. Không job
  nào quét job treo, nên người dùng phải sửa database bằng tay.

### `[F9]` Thư gửi đi không có hàng đợi gửi lại — **High**

- **Nơi**: `backend/src/TriAssess.Infrastructure/Email/SmtpEmailSender.cs:320-352`
- `catch (Exception ex) when (ex is not OperationCanceledException)` → log mức Error và **không ném**. Một
  đợt SMTP chết là một đợt thư mất, im lặng. `FR-RPT-04` làm giảm nhẹ cho 5 sự kiện (đường thứ hai qua
  `Notifications`), nhưng những sự kiện còn lại — đặt lại mật khẩu (`FR-AUTH-05`), baseline (`FR-REG-05`),
  cảnh báo BR-29 cho PM — **chỉ có email**.

### `[F7]` Mã 403 thứ ba của NFR-05 không có một test nào — **High**

- **Nơi production**: `AiAccess.cs:127` · `AnalyticsAccess.cs:151` · `ObservationAccess.cs:217` ·
  `DefenseScoreCommands.cs:111` · `ResolveClaimConflictCommand.cs:109` · `TriangulationQueries.cs:423`
  và `:488`
- Đếm assertion trong `tests/`: `FORBIDDEN_ROLE` **26** · `FORBIDDEN_ASSIGNMENT` **14** ·
  **`FORBIDDEN_BEFORE_JUDGMENT_LOCK` = 0**.
- NFR-05 đòi test cho **cả case allow và case deny của từng role**, và BR-31 là luật *"đúng vai nhưng chưa
  tới lúc"* — đúng loại luật dễ hỏng im lặng nhất khi refactor.

### `[F3]` FR chỉ có unit test, không có test HTTP allow+deny — **Medium**

- Tổng: **53 assertion 403** cho **217 action**. Ba FR **không file test nào nêu tên**: `FR-AI-02`,
  `FR-TRI-07`, `FR-TRI-08`. Trong đó `FR-TRI-08` đáng lo nhất: luật *"từ chối quyết định thì xoá sạch mọi chữ
  ký"* (BR-09) chỉ sống trong một handler và không có test nào bảo vệ.
- `[F11]` `FR-USR-02` cũng không có test.

### `[F8]` Không có phép đo nào cho NFR-01, NFR-02, NFR-03 — **High**

- `Phase1SchedulerTests.cs` có 14 fact nhưng **không fact nào** dùng bộ dữ liệu 60 nhóm / 40 giảng viên hay
  bấm thời gian 120 s (NFR-02). Không có k6 hay script tải nào cho NFR-01. Ngưỡng 2 s của NFR-03 chưa đo ở cả
  hai chỗ nó áp (`FR-TRI-02` tính lại claim, `FR-OBS-11` realtime).

### `[F10]` NFR-17 chưa đạt ở ba điểm — **Medium**

- Không có test ranh giới tầng (không NetArchTest, không test tham chiếu assembly); `AuthorizationLayerTests`
  là về phân quyền, không về tầng.
- `.github/workflows/ci.yml` **không thu coverage và không có quality gate**; nó restore/build chỉ
  `backend/src/TriAssess.Api/TriAssess.Api.csproj` chứ không phải cả solution.
- **`[F17]`** 3 trong 42 BR không test nào nêu tên: `BR-07`, `BR-15` (định nghĩa, chấp nhận được) và
  **`BR-27`** — luật *"mốc tư vấn không sinh kết luận"*, hoàn toàn test được và chưa test.

### `[F13]` N+1 trong job niêm phong — **Low**

- **Nơi**: `backend/src/TriAssess.Application/Evidence/Common/SubmissionSealer.cs:89`
- `BatchSize = 100`, và trong `foreach` có `db.ReviewSessions.AnyAsync(...)` cho **từng** candidate → tới 100
  round-trip mỗi vòng job. Đây là N+1 **duy nhất** còn lại trong `src/` sau khi loại 4 vòng lặp retry/seeder.

---

## 7. Technical & Architectural Issues

### 7.1 Đã xác nhận bằng code

Những mục `[F…]` ở §5–§6 là các vấn đề đã xác nhận; dưới đây là phần **kiến trúc/vận hành** chưa nêu ở trên.

#### `[F18]` Sáu hosted service không có leader election — **Medium**

- **Nơi**: `backend/src/TriAssess.Infrastructure/Evidence/SubmissionSealingService.cs:18-52` ·
  `backend/src/TriAssess.Infrastructure/Triangulation/TriangulationBackgroundServices.cs:15-153` ·
  `backend/src/TriAssess.Infrastructure/Analytics/AnalyticsBackgroundService.cs`
- Cả ba nhóm job có công tắc (`Sealing:Enabled`, `Triangulation:JobsEnabled`, `Analytics:JobsEnabled`, mặc
  định bật) nhưng **không có khoá phân tán**. Chạy hai instance là chạy hai lần cùng một việc: niêm phong
  trùng, snapshot trùng, theo dõi sửa gửi thông báo hai lần.
- An toàn hiện tại dựa vào **quy ước vận hành**, không dựa vào code: `docs/ops/deployment.md:274` nói mỗi môi
  trường chạy đúng một instance. Scale ngang một lần là vỡ.
- Đi kèm: **`Triangulation__JobsEnabled` không có trong bảng biến môi trường của `docs/ops/deployment.md`**
  (hai cái kia có) — xem §10.

#### `[F19]` Hai mã lỗi khai mà không dùng — **Low**

- `ErrorCodes.StateConflict` và `ErrorCodes.Locked` không được tham chiếu ở đâu ngoài chính file khai. 213/215
  mã còn lại đều có chỗ dùng. Nguy cơ: ai đó dùng mã chung này thay vì tạo mã riêng, phá nguyên tắc *một
  nguyên nhân một mã* (`backend/CLAUDE.md` §3.2).

#### `[F20]` `NFR-12` đọc file hai lần mỗi lần tải — **Low**

- **Nơi**: `backend/src/TriAssess.Application/Evidence/Queries/EvidenceQueries.cs:160-176`
- Mỗi lần tải, handler gọi `artifactStore.ComputeSha256Async` rồi so với giá trị đã lưu. Đúng NFR-12 về mặt
  đảm bảo toàn vẹn, nhưng với file 50 MB thì mỗi lượt tải là hai lần đọc toàn bộ file. Chấp nhận được ở quy mô
  một kỳ; cần biết trước khi tăng tải.

### 7.2 Rủi ro tiềm ẩn — chưa phải lỗi, nhưng sẽ thành lỗi

#### `[F14]` Khai lại bảng đóng góp xoá xác nhận của GVHD, âm thầm

- **Nơi**: `backend/src/TriAssess.Application/Observations/Commands/ContributionCommands.cs:95-135`
- `ReplaceContributionsCommand` làm `RemoveRange(existing)` rồi `Add` lại, nên `ConfirmedByLecturerId` của
  `FR-OBS-01` **trở về null**. Cửa duy nhất là `EnsureNotSealed`, nghĩa là trước `LockAt` leader khai lại bao
  nhiêu lần cũng được và mỗi lần đều huỷ xác nhận của GVHD mà **không thông báo cho GVHD**.
- SRS `FR-OBS-02` **không nói** đây là hành vi đúng hay sai. Hai cách đọc đều hợp lý (khai lại thì xác nhận cũ
  vô nghĩa / hoặc chỉ nên reset khi số liệu thực sự đổi). ***Cần GVHD/nhóm trưởng chốt.***

#### `[F21]` `NotificationWriter` dọn `ChangeTracker` khi lỗi

- **Nơi**: `backend/src/TriAssess.Application/Reporting/Common/NotificationWriter.cs:70-110`
- Khi ghi thông báo thất bại, nó log rồi `db.ChangeTracker.Clear()` và trả 0 — tức **xoá mọi thay đổi chưa
  lưu** của cùng `DbContext`.
- **Đã kiểm tận gốc là an toàn hiện tại**: mọi chỗ gọi (`ScheduleNotifier`, `DecisionNotifier`) chạy **sau**
  `SaveChangesAsync` — ví dụ `PublishScheduleCommand.cs:77` lưu rồi `:79` mới gọi notifier.
- Nhưng hợp đồng này **không được ép bằng gì cả**. Thêm một chỗ gọi notifier *trước* khi lưu là mất dữ liệu
  im lặng, không exception, không log về phần bị mất.

#### `[F22]` Bốn định dạng chia cùng chữ ký `PK`

- **Nơi**: `backend/src/TriAssess.Domain/Evidence/SubmissionArtifact.cs` (`ArtifactFileRules.SignatureMatches`)
- `.docx`/`.pptx`/`.xlsx`/`.zip` đều là container ZIP nên không tách được bằng 512 byte đầu. **Đây không phải
  lỗi**: mục tiêu NFR-07 là chặn file thực thi đổi tên, không phải phân loại ba biến thể của một container.
  Ghi lại để không ai "sửa" nó thành phân loại sâu mà không mở gói đọc `[Content_Types].xml`.

#### `[F23]` `RowVersion` là `int` do interceptor tăng, không phải `rowversion` của SQL Server

- **Nơi**: `backend/src/TriAssess.Infrastructure/Persistence/Interceptors/ConcurrencyTokenInterceptor.cs`
- 7 entity (`Submission`, `ClaimObservation`, `SessionMinuteEntry`, `Notification`, `ClaimResult`,
  `DefenseScore`, `MilestoneDecision`) dùng `IVersioned` với `int RowVersion`, `IsConcurrencyToken()`,
  `HasDefaultValue(1)`; interceptor đặt `Added → 1`, `Modified → OriginalValue + 1`.
- **Hệ quả phải biết**: cơ chế này chỉ bảo vệ khi ghi **đi qua EF**. Mọi câu `UPDATE` chạy bằng tay ở database
  sẽ không tăng token, nên hai client vẫn ghi đè nhau. Report 4 quy ước ghi `rowversion` — xem §10.
- `If-Match` chỉ được đọc ở **một** controller: `MinutesController.ReadIfMatch()` (`:91-93`). Sáu entity
  `IVersioned` còn lại không có endpoint nào nhận `If-Match`, nên chống ghi đè của chúng chỉ hoạt động trong
  một request, không giữa hai request của hai người.

#### `[F24]` `ExecuteInTransactionAsync` có thể chạy lambda nhiều lần

- Bẫy đã ghi ở `backend/CLAUDE.md` §4.2. Các chỗ dùng hiện tại (`UploadArtifactCommand`,
  `ReplaceAvailabilityCommands`, `RevokeRoleCommand`, `SetUserActiveCommand`) đều **đọc lại dữ liệu bên trong
  lambda** nên đúng. Rủi ro là người sau không biết: một lambda tăng biến đếm ngoài scope hay gửi email bên
  trong transaction sẽ chạy hai lần sau một lần retry.

---

## 8. Database & API Audit

### 8.1 Database — **khớp hoàn toàn, không lệch một bảng nào**

| Phép đếm | Kết quả |
| --- | --- |
| `DbSet<>` trong `IApplicationDbContext` | **71** |
| `DbSet<>` trong `ApplicationDbContext` | **71** |
| `CreateTable` trong `InitMigration` (`20261202070808`) | **71** |
| Bảng mô tả ở Report 4 §2.3 | **71** (dòng 01–70 **cộng** 54a `RepoCommitFiles`) |
| Diff tên bảng migration ↔ Report 4 §2.3, **cả hai chiều** | **0 lệch** |
| File EF configuration | 12 |

- Migration thứ hai `20261204122754_UseCaseAndObservationProvenanceForeignKeys` có đúng như `CLAUDE.md` §6
  mô tả: thêm 3 index + 3 constraint `OnDelete(Restrict)`, không câu SQL nào chạm dữ liệu.
- **Xoá cứng**: 35 chỗ trong `Application/`, đã soi từng chỗ — tất cả là thay thế bảng cấu hình/join hoặc có
  cửa chặn (`DeleteDemoIssueCommandHandler` chỉ cho xoá khi `session.Status == InProgress` và sau
  `EnsureCouncilMemberAsync`; `DeleteTermCommandHandler` từ chối khi `teamCount > 0` với mã riêng
  `TERM_HAS_TEAMS`). **Không chỗ nào xoá dữ liệu đánh giá đã niêm phong hay đã công bố.**
- `DeleteTermCommandHandler` xoá **tường minh** từng bảng con thay vì dựa vào cascade của database — có chủ ý,
  để `AuditLogInterceptor` nhìn thấy các dòng bị xoá (NFR-13). Đừng "tối giản" thành cascade.

### 8.2 NFR-13 — audit không có lỗ nào

- `grep` `ExecuteUpdate|ExecuteDelete|FromSqlRaw|FromSqlInterpolated|ExecuteSqlRaw|Database.Execute` trên
  `src/`: **0 lời gọi thật** (chỉ 5 lần được nhắc trong comment). Mọi thay đổi dữ liệu đi qua
  `SaveChangesAsync`, nên `AuditLogInterceptor` thấy hết.
- Interceptor loại đúng ba bảng (`AuditLog`, `RefreshToken`, `PasswordResetToken`) và che hai cột
  (`PasswordHash`, `TokenHash`); chỉ ghi cột **đã đổi**; chụp danh sách entry **trước khi** thêm log của chính
  mình nên không tự ghi đệ quy.
- Hệ quả cần nhớ: `Notifications` cũng được audit, nên một đợt gửi cho cả kỳ sinh ra lượng `AuditLogs` tương
  ứng. Liên quan tới thời hạn lưu dữ liệu (Report 3 §5.4 #11), hiện chưa có job dọn.

### 8.3 API

| Phép kiểm | Kết quả |
| --- | --- |
| Action trên controller | **217** trên **40 class / 41 file** — khớp `backend/CLAUDE.md` |
| Kế thừa `ApiControllerBase` | 40/40 |
| `return Ok(dto)` trần | **0** — tất cả qua `Payload`/`PagedPayload`/`CreatedPayload`/`AcceptedPayload` |
| Entity ra response hoặc vào input | **0** — DTO/Entity tách đúng `backend/CLAUDE.md` §2.3 |
| `[AllowAnonymous]` | 6, tất cả ở `AuthController` (google/start, google/callback, refresh, login, password/forgot, password/reset) — đúng thiết kế |
| Controller còn `[Route("api/v1")]` trần | **5** — `AiRunsController`, `AnalyticsController`, `ObservationsController`, `SubmissionsController`, `TriangulationController`; **khớp đúng danh sách nợ đã ghi** ở `backend/CLAUDE.md` §2.7, không phát sinh thêm |
| Rate limit | **chỉ 2 policy**: `AuthController.cs:104` (`LoginPolicy`), `:149` (`PasswordResetPolicy`) |
| `ForwardedHeaders` | chỉ bật khi `KnownProxies` không rỗng; comment ghi rõ chưa hỗ trợ CIDR (`KnownNetworks`) |

---

## 9. Security & Testing Audit

### 9.1 Bảo mật — đạt ở mọi điểm kiểm được, trừ hai chỗ

| Hạng mục | Kết quả |
| --- | --- |
| Băm mật khẩu | `PasswordHasher<User>` — PBKDF2-HMAC-SHA512, **100 000 vòng** ✅ |
| JWT | `SigningKey` `[Required]` + `[MinLength(32)]`, đọc **ngay lúc đăng ký service** nên cấu hình sai là chết lúc khởi động, không phải lúc có request ✅ |
| Refresh token | lưu dạng băm SHA-256 **tất định** (có chủ ý — phải tra được), bảng `RefreshTokens` bị loại khỏi audit ✅ |
| Khoá tài khoản | `MaxFailedLoginAttempts = 5`, `LockoutMinutes = 15`; bộ đếm đúng cả khi gửi song song (NFR-06) ✅ |
| CORS | dẫn xuất từ `Frontend:BaseUrl`; **không khai thì CORS ĐÓNG** — có chủ ý, để không đoán sai origin ✅ |
| HSTS + HTTPS redirect | bật ở Staging/Production, bỏ ở dev (NFR-04) ✅ |
| SQL injection | **0 raw SQL**; mọi field sort/filter là allow-list hữu hạn (`TeamSorting.Supported`) ✅ |
| NFR-07 chữ ký file | kiểm ở Domain trước khi ghi: `%PDF`, `PK` với byte 2–3 hợp lệ, `.md` không chứa byte 0; 512 byte đầu ✅ *(xem `[F22]`)* |
| NFR-12 toàn vẹn | tính lại SHA-256 và so khi tải ✅ *(xem `[F20]`)* |
| NFR-26 lọc PII | `AiPromptBuilder.Scrub` — **chỗ duy nhất**, hàm thuần ở Application ✅ |
| Secret trong repo | không tìm thấy; `appsettings.Development.json`, `.env.local` đã bị `.gitignore`; **không secret nào xuất hiện trong báo cáo này** ✅ |
| **Trần body** | ❌ `[F4]` — không có ở tầng host |
| **Rate limit** | ⚠️ chỉ 2 endpoint; 215 action còn lại không có hạn mức nào |

### 9.2 Test

| Phép đếm | Kết quả |
| --- | --- |
| Unit test | **1 083 `[Fact]`/`[Theory]`** (`CLAUDE.md` ghi 1 175 test — chênh do `[Theory]` nở ra nhiều case; nhất quán) |
| Integration test | **313 fact / 18 file** (`CLAUDE.md` ghi 343 test — cùng lý do) |
| `FORBIDDEN_ROLE` | 26 assertion |
| `FORBIDDEN_ASSIGNMENT` | 14 assertion |
| **`FORBIDDEN_BEFORE_JUDGMENT_LOCK`** | **0 assertion** — `[F7]` |
| Tổng assertion 403 | **53** cho **217 action** |
| BR được code tham chiếu | **42/42**, 0 BR mồ côi theo cả hai chiều |
| BR không test nào nêu tên | `BR-07`, `BR-15` *(định nghĩa)*, **`BR-27`** *(test được, chưa test)* — `[F17]` |
| FR không file test nào nêu tên | `FR-AI-02`, `FR-TRI-07`, `FR-TRI-08` — `[F3]` |
| Test ranh giới tầng | **không có** — `[F10]` |
| Coverage / quality gate trong CI | **không có** — `[F10]` |
| E2E trên SQL Server thật | chỉ AUTH + USR (2026-10-21); **10 module còn lại chưa chạy** |

**Phân bố theo file integration** (fact / assertion 403): Acd 41/10 · Ai 11/8 · Anl 17/6 · Auth 21/1 ·
AuthorizationLayer 15/8 · Evd 23/10 · Fwk 36/14 · Obs 18/14 · OpenApi 4/0 · PeopleLookup 2/2 ·
RateLimiting 4/0 · Reg 29/22 · ResearchConsent 4/2 · Rpt 13/14 · Sch 31/26 · Tri 24/13 · Usr 12/6 ·
UsrPermissionReport 8/7.

> `dotnet test` **không được chạy** trong audit này (audit là chỉ đọc, và `CLAUDE.md` §6 đã ghi 1 518 test
> xanh ngày 2026-12-02). Các con số trên là **đếm tĩnh từ source test**, không phải kết quả chạy.

---

## 10. Documentation Inconsistencies

Mỗi dòng dưới đây là **lệch giữa tài liệu và code**, hoặc giữa hai tài liệu. Cột *Nên sửa đâu* theo thứ tự ưu
tiên ở `CLAUDE.md` §1.

| # | Lệch | Code/tài liệu thật | Nên sửa đâu |
| --- | --- | --- | --- |
| 1 | **`docs/api/acd.md:41` nói `GET /teams/{id}` quyền `any`; `docs/srs/04-screens.md:114` nói `SCR-21 Teams` là **PM only** | Code theo `docs/api` (không role, không guard) | **Xung đột thật.** `CLAUDE.md` §1 cho SRS thắng về phân quyền, nhưng `docs/api` thắng về hợp đồng HTTP — hai quy tắc chỉ cùng một endpoint. ***Cần GVHD/nhóm trưởng chốt***, và cùng dạng cho `SCR-15`, `SCR-16`, `SCR-23`, `SCR-24` |
| 2 | `backend/CLAUDE.md` §3.1 nói có `ExceptionHandlingMiddleware` | Lớp thật là `src/TriAssess.Api/Errors/AppExceptionHandler.cs`, đăng ký bằng `AddExceptionHandler<AppExceptionHandler>()` + `AddProblemDetails()` | `backend/CLAUDE.md` |
| 3 | `CLAUDE.md` §6 đánh dấu 🟡 cho `OgaScores` *(migrate sớm, chưa có endpoint)* | `ObservationsController.cs:143` `GetOgaScores` và `:161` `ReplaceOgaScores` đã có | `CLAUDE.md` §6 — **không còn bảng 🟡 nào** |
| 4 | Tài liệu và brief nói `backend/TriAssess.sln` và project `TriAssess.UnitTests` | Thật là **`TriAssess.slnx`** và **`TriAssess.Application.UnitTests`** | Nơi nào còn ghi tên cũ |
| 5 | Report 4 §2 mở đầu nói **"70 bảng"** | §2.3 của chính nó liệt kê **71** (01–70 + 54a `RepoCommitFiles`), migration cũng 71 | Report 4 §2 câu mở đầu |
| 6 | Report 4 bảng quy ước ghi concurrency token là `rowversion` của SQL Server | Code dùng `int RowVersion` do `ConcurrencyTokenInterceptor` tăng — xem `[F23]` | Report 4 §2 quy ước *(migration thắng)* |
| 7 | `FR-FWK-06` nói `SE-REVIEW-1` có **11** nhận định | Seeder tạo **12** (`FrameworkCatalog.cs:62` ghi rõ "11 + R1-12 đề xuất") | Đúng theo Report 3 §5.4 #5 — ***cần GVHD chốt*** rồi sửa một trong hai |
| 8 | Bảng biến môi trường của `docs/ops/deployment.md` có `Analytics__JobsEnabled` và `Sealing__Enabled` | Còn **`Triangulation__JobsEnabled`** (mặc định `true`) không được liệt kê | `docs/ops/deployment.md` |
| 9 | `CLAUDE.md` §6 ghi `FR-RPT-04` là ✅ **Xong** | 5 trong 12 sự kiện không bao giờ gửi — `[F15]` | `CLAUDE.md` §6 |
| 10 | `CLAUDE.md` §6 ghi `FR-AI-02`/`FR-AI-03` trong module AI là ✅ **Xong** | Nội dung tài liệu không bao giờ được trích — `[F16]`, **chưa ghi ở bất kỳ đâu** | `CLAUDE.md` §6 **và** `docs/plans/be-open-issues.md` |
| 11 | `CLAUDE.md` §6 ghi `FR-ANL-04` là ✅ **Xong** | Chỉ có query, không gửi gì — `[F15]` | `CLAUDE.md` §6 |

**Không file nào trong phạm vi audit bị lỗi đọc.** Mọi file `.cs`, `.json`, `.md`, `.slnx`, `.props` và hai
migration đều đọc được bình thường; `.docx` của phiếu đăng ký không được mở (nằm ngoài phạm vi backend).

---

## 11. Prioritized Outstanding Tasks

Hai loại việc được tách rõ: **(Y)** = yêu cầu có trong tài liệu, **(K)** = khuyến nghị kỹ thuật của riêng
báo cáo này, không phải yêu cầu của SRS. **(C)** = cần GVHD/nhóm trưởng chốt trước khi code.

### Critical

| Mã | Việc | Loại |
| --- | --- | --- |
| `[F16]` | Trích nội dung `.docx`/`.pdf` vào `AiPromptBuilder` để 5 check AI có dữ liệu | **(Y)** `FR-AI-02` |
| ~~`[F2]`~~ | ~~Đóng `GET /teams/{id}`~~ — **đã sửa 2026-12-11** bằng cách che định danh, không chặn | **(Y)** `NFR-05` |
| `[F1]` | Chốt ngưỡng rồi publish 3 khung + seed `SE-DEFENSE-1.2` | **(C)** Report 3 §5.4 #2–#5 |

### High

| Mã | Việc | Loại |
| --- | --- | --- |
| `[F15]` | Năm sự kiện thông báo còn thiếu + job quét hai sự kiện có hạn; cảnh báo của `FR-OBS-09` và `FR-ANL-04` | **(Y)** `FR-RPT-04`, `FR-OBS-09`, `FR-ANL-04` |
| `[F7]` | Test cho `FORBIDDEN_BEFORE_JUDGMENT_LOCK` ở cả 7 chỗ ném | **(Y)** `NFR-05` |
| `[F4]` | Đặt trần body ở Kestrel = 50 MB và trả 413 trong envelope | **(Y)** `NFR-07` |
| `[F9]` | Hàng đợi gửi lại cho email | **(Y)** `FR-AUTH-05`, `FR-REG-05` |
| `[F8]` | Benchmark NFR-02 (60 nhóm / 40 GV / 120 s) và phép đo NFR-03 | **(Y)** `NFR-02`, `NFR-03` |
| `[F3]` | Test HTTP allow+deny cho `FR-TRI-08` (BR-09 xoá chữ ký), `FR-TRI-07`, `FR-AI-02` | **(Y)** `NFR-05`, `NFR-17` |
| — | **Kênh realtime của `FR-OBS-11`** (hub `session`, `JoinSession` gọi `EnsureCouncilMemberOfSessionAsync` tường minh) | **(Y)** `FR-OBS-11`, `NFR-03` |
| — | **Điều kiện khoá biên bản thứ hai** của `FR-OBS-11` (quyết định đã `Approved`) | **(Y)** `FR-OBS-11` |

### Medium

| Mã | Việc | Loại |
| --- | --- | --- |
| `[F6]` | Phục hồi job treo ở `Processing` sau khởi động lại | **(K)** |
| `[F5]` | Job dọn file mồ côi của `IArtifactStore` | **(K)** |
| `[F10]`/`[F17]` | Test ranh giới tầng · coverage gate trong CI · test cho `BR-27` | **(Y)** `NFR-17` |
| `[F18]` | Leader election (hoặc ghi rõ ràng buộc một instance vào `docs/ops/deployment.md` + bảng biến môi trường) | **(K)** |
| `[F11]` | Test cho `FR-USR-02` | **(Y)** `NFR-17` |
| — | Nối SonarQube và nhận Cobertura XML để `line_coverage` có dữ liệu | **(Y)** SRS §4.1 interface 3, 4 |
| — | `SourceRoundId` của carry-over cần hai mốc nguồn | **(C)** Report 3 §5.4 #7 |
| `[F14]` | Khai lại bảng đóng góp có nên xoá xác nhận GVHD? | **(C)** |
| `[F12]` | `Dockerfile` + `docker-compose.yml` | **(Y)** `NFR-19` |
| — | Xác minh repository bằng GitHub App thay PAT | **(C)** Report 3 §5.4 #11 |
| — | `CheckKey` tra bảng thay vì tra hằng số *(chuyển phép tra sang validator ở Application)* | **(K)** |

### Low

| Mã | Việc | Loại |
| --- | --- | --- |
| `[F13]` | Gộp truy vấn N+1 ở `SubmissionSealer.cs:89` | **(K)** |
| `[F19]` | Xoá `ErrorCodes.StateConflict` và `Locked`, hoặc dùng chúng | **(K)** |
| `[F20]` | Cache SHA-256 khi tải cùng file nhiều lần | **(K)** |
| `[F21]` | Ép hợp đồng "gọi notifier sau khi lưu" bằng test hoặc bằng chữ ký | **(K)** |
| — | Endpoint đặt trạng thái `Archived` cho khung | **(K)** |
| — | Rate limit cho nhóm endpoint ghi nặng | **(K)** |
| — | 11 dòng ở §10 (lệch tài liệu) | **(Y)** |

---

## 12. Recommended Development Roadmap

Thứ tự: **sửa ngay → chức năng lõi còn thiếu → hoàn thiện phần dở → kiến trúc/độ tin cậy → test → tài liệu**.
Mỗi việc ghi *module · lý do · priority · phụ thuộc · file · kết quả mong đợi*.

### Giai đoạn A — Sửa ngay (không phụ thuộc gì, làm được hôm nay)

**A1. Đóng rò rỉ email ở `GET /teams/{id}`** · ACD · Critical · ✅ **ĐÃ LÀM 2026-12-11** — che định danh
thay vì chặn, nên không cần chờ quyết định ở §10 #1
- *Lý do*: bất kỳ tài khoản đã đăng nhập nào cũng đọc được email + mã của mọi sinh viên, chỉ bằng `id` tuần tự.
- *File*: `backend/src/TriAssess.Application/Academic/Queries/ListTeamsQuery.cs:118` ·
  `backend/src/TriAssess.Application/Academic/Common/AcademicProjections.cs:102-140` ·
  `backend/src/TriAssess.Api/Controllers/TeamsController.cs:40`
- *Kết quả*: người không thuộc nhóm và không phải PM/GVHD/hội đồng nhận `403 FORBIDDEN_ASSIGNMENT`, hoặc nhận
  bản projection không có `Email`/`StudentCode`. Có test allow+deny cho từng role.

**A2. Trần body của Kestrel = 50 MB + 413 trong envelope** · EVD · High · phụ thuộc: không
- *Lý do*: NFR-07 cho 50 MB nhưng host chặn ở 30 MB và trả 413 thô ngoài RFC 9457.
- *File*: `backend/src/TriAssess.Api/Program.cs` *(thêm `ConfigureKestrel`)* ·
  `backend/src/TriAssess.Domain/Evidence/SubmissionArtifact.cs` *(nguồn của con số, không sửa)*
- *Kết quả*: file 49 MB lên được; file 51 MB nhận mã lỗi riêng trong envelope.

**A3. Liệt kê `Triangulation__JobsEnabled` + ghi rõ ràng buộc một instance** · ops · Medium · phụ thuộc: không
- *File*: `docs/ops/deployment.md` *(bảng biến môi trường, và §ngay dưới dòng 274)*
- *Kết quả*: ba công tắc job đều có trong bảng; ràng buộc "đúng một instance" là một dòng bắt buộc đọc, không
  phải một câu nằm giữa runbook.

### Giai đoạn B — Chức năng lõi còn thiếu

**B1. Trích nội dung tài liệu cho AI** · AI · Critical · phụ thuộc: không
- *Lý do*: `[F16]` — 5 trong 6 check AI đang chạy trên tên file. Đây là thiếu lớn nhất của hệ thống.
- *File*: `backend/src/TriAssess.Application/AiAssessment/Common/AiPromptBuilder.cs:140-165` ·
  `backend/src/TriAssess.Application/Common/Abstractions/IAiAssessmentClient.cs:89` ·
  một `IDocumentTextExtractor` mới ở Infrastructure *(Open XML cho `.docx`/`.pptx`/`.xlsx`, một thư viện PDF
  cho `.pdf`)*
- *Kết quả*: `AiDocumentInput.Excerpt` có nội dung thật, đã đi qua `Scrub`; B2/TC3/TC4/TC5/C1b cho kết quả có
  `evidenceLocation` trỏ vào tài liệu. **Lưu ý NFR-26**: trích xong phải qua `Scrub` trước khi vào prompt.

**B2. Khung đánh giá lên `Published` + seed `SE-DEFENSE-1.2`** · FWK · Critical · phụ thuộc: **GVHD chốt**
Report 3 §5.4 #2, #3, #4, #5
- *File*: `backend/src/TriAssess.Domain/Framework/FrameworkCatalog.cs` ·
  `backend/src/TriAssess.Infrastructure/Persistence/DatabaseSeeder.cs:147` *(hoặc PM tự sửa qua API, không sửa
  seeder)*
- *Kết quả*: trên database sạch có ít nhất một khung mỗi loại mốc ở `Published`; mốc ra khỏi `Draft` được;
  `FR-TRI-13` chạy end-to-end.

**B3. Kênh realtime của `FR-OBS-11`** · OBS · High · phụ thuộc: không *(mọi đường ghi REST đã xong)*
- *Lý do*: ngưỡng 2 s của NFR-03 không đạt được bằng polling.
- *File*: hub mới `session` ở `backend/src/TriAssess.Api/` · `backend/src/TriAssess.Api/Program.cs` *(map hub)*
  · `docs/api/planned-endpoints.md`
- *Kết quả*: dòng biên bản của người khác hiện trong 2 s; danh sách người đang trong lượt có thật.
  **`JoinSession` phải gọi `EnsureCouncilMemberOfSessionAsync` TƯỜNG MINH** — hub không đi qua middleware của
  controller.

**B4. Năm sự kiện thông báo còn thiếu + hai job có hạn** · RPT · High · phụ thuộc: không
- *File*: `backend/src/TriAssess.Application/Reporting/Common/NotificationWriter.cs` *(không sửa, chỉ gọi)* ·
  chỗ gọi mới ở `Registration`, `Evidence` *(sealed)*, `Triangulation` *(action item due)*, `Analytics`
  *(early warning)* · một hosted service quét `LockAt - 24h` và `ActionItem.DueAt`
- *Kết quả*: cả 12 loại của `NotificationTypes` đều có chỗ dùng; `grep -L` không còn loại nào mồ côi.

**B5. Cảnh báo điều kiện cá nhân và cảnh báo sớm** · OBS, ANL · High · phụ thuộc: **B4**
- *File*: `backend/src/TriAssess.Application/Observations/Common/IndividualEligibilityCalculator.cs` *(gọi từ
  command OGA và điểm danh)* · `backend/src/TriAssess.Application/Analytics/Queries/GetEarlyWarningsQuery.cs`
  *(tách phần tính ra service dùng chung cho job)* · migration đổi CHECK của `NotificationTypes` nếu thêm loại
- *Kết quả*: GVHD và sinh viên nhận cảnh báo mà không cần tự mở màn hình.

### Giai đoạn C — Hoàn thiện phần dở

**C1. Điều kiện khoá biên bản thứ hai** · OBS · High · phụ thuộc: không
- *Lý do*: biên bản vẫn ghi được sau khi quyết định của mốc đã `Approved`.
- *File*: `backend/src/TriAssess.Application/Observations/Commands/MinuteCommands.cs` *(bốn chỗ gọi)* ·
  `backend/src/TriAssess.Domain/Observations/SessionMinuteEntry.cs:128-133` *(giữ nguyên)*
- *Kết quả*: thêm **một mã 423** ở bốn chỗ gọi; hợp đồng API không đổi. **Phép kiểm phải ở Application** —
  chỗ truy vấn được `MilestoneDecisions`; **đừng nối database vào Domain** để làm nó.

**C2. Hàng đợi gửi lại cho email** · AUTH, REG, SCH, TRI · High · phụ thuộc: không
- *File*: `backend/src/TriAssess.Infrastructure/Email/SmtpEmailSender.cs:320-352` · bảng `OutboundEmails` mới
  + migration + một hosted service
- *Kết quả*: SMTP chết không làm mất thư; có số đếm thử lại và trạng thái cuối.

**C3. Nguồn SonarQube + Cobertura XML** · ANL · Medium · phụ thuộc: CI của nhóm xuất báo cáo
- *File*: `backend/src/TriAssess.Application/Analytics/Common/MetricCalculator.cs:111` · seed
  `MetricDefinitions` · `.github/workflows/ci.yml`
- *Kết quả*: `line_coverage` có số thật; `QualityTrend` của `FR-ANL-03` không còn rỗng.

**C4. Phục hồi job treo + dọn file mồ côi** · USR, EVD, RPT · Medium · phụ thuộc: không
- *File*: `backend/src/TriAssess.Infrastructure/Imports/BackgroundJobQueue.cs:14-19` ·
  `backend/src/TriAssess.Application/Evidence/Commands/UploadArtifactCommand.cs:133-138`
- *Kết quả*: job `Processing` quá ngưỡng tự chuyển `Failed` kèm lý do; file không có dòng
  `SubmissionArtifacts` tương ứng bị dọn theo chu kỳ.

### Giai đoạn D — Kiến trúc và độ tin cậy

**D1. Leader election cho 6 hosted service** · Infrastructure · Medium · phụ thuộc: không
- *File*: 3 file hosted service ở `backend/src/TriAssess.Infrastructure/` · một bảng khoá hoặc
  `IDistributedLock`
- *Kết quả*: chạy hai instance không làm việc hai lần. Nếu quyết định **không** làm, thì A3 là bắt buộc.

**D2. `CheckKey` tra bảng** · FWK · Medium · phụ thuộc: không
- *File*: `backend/src/TriAssess.Domain/Framework/FrameworkCheckKeys.cs` *(giữ vai bộ hằng số tối thiểu)* +
  validator mới ở Application
- *Kết quả*: thêm metric không cần deploy. **`FrameworkCheckKeys` ở Domain nên KHÔNG truy vấn database được**
  — phép tra phải nằm ở Application.

**D3. `Dockerfile` + `docker-compose.yml`** · repo · Low · phụ thuộc: không — NFR-19.

### Giai đoạn E — Test

**E1. 7 test cho `FORBIDDEN_BEFORE_JUDGMENT_LOCK`** · High · phụ thuộc: **B2** *(cần khung `Published` để dựng
được dữ liệu tới lúc khoá)*
- *File*: `backend/tests/TriAssess.Api.IntegrationTests/` — Ai, Anl, Obs, Tri
- *Kết quả*: mỗi chỗ ném trong production có một test deny; mã 403 thứ ba của NFR-05 được bảo vệ.

**E2. Test cho `FR-TRI-08`, `FR-TRI-07`, `FR-AI-02`, `FR-USR-02`, `BR-27`** · High/Medium · phụ thuộc: B2
- *Kết quả*: không FR/BR nào còn thiếu test; đặc biệt "từ chối quyết định xoá sạch chữ ký" có test.

**E3. Benchmark NFR-02 và phép đo NFR-03** · High · phụ thuộc: không
- *File*: `backend/tests/TriAssess.Application.UnitTests/.../Phase1SchedulerTests.cs` + một project benchmark
- *Kết quả*: một test khẳng định xếp lịch 60 nhóm / 40 GV xong dưới 120 s, và tính lại claim một nhóm dưới 2 s.

**E4. Test ranh giới tầng + coverage gate** · Medium · phụ thuộc: không
- *File*: một test project/assembly-reference test mới · `.github/workflows/ci.yml` *(restore cả solution, thu
  coverage)*
- *Kết quả*: tham chiếu sai tầng làm CI đỏ; coverage có số và có ngưỡng.

**E5. E2E trên SQL Server thật cho 10 module còn lại** · Medium · phụ thuộc: **B2**, `tools/seed/`
- *Kết quả*: `docs/plans/e2e-flow-test-plan.md` chạy được hết, không chỉ AUTH + USR.

### Giai đoạn F — Tài liệu

**F1. 11 dòng lệch ở §10** · Low · phụ thuộc: các việc tương ứng ở trên
- *File*: `CLAUDE.md` §6 *(4 dòng)* · `backend/CLAUDE.md` §3.1 · `docs/ops/deployment.md` ·
  Report 4 §2 *(hai dòng, và xuất lại `.docx`)* · `docs/plans/be-open-issues.md` *(thêm `[F16]`)*
- *Kết quả*: `CLAUDE.md` §6 nói đúng trạng thái; `be-open-issues.md` có mục cho AI excerpt.

---

## 13. Overall Assessment

**Chất lượng kỹ thuật: cao, và cao một cách đo được.** Những chỉ số thường dùng để bắt lỗi một codebase cỡ
này đều sạch: không `TODO`, không raw SQL vòng qua audit, không thiếu `CancellationToken`, không hằng số
nghiệp vụ, không entity lọt ra HTTP, không `return Ok(dto)` phá envelope, 42/42 BR được tham chiếu, 71/71
bảng khớp thiết kế. Mỗi luật khó có đúng một chỗ hiện thực, và các comment giải thích *vì sao* — kể cả vì sao
một chỗ cố ý không dùng `HashCode.Combine`, vì sao một chỗ cố ý đánh đổi ACID. Đây là loại codebase mà người
mới vào đọc được, và đó là tài sản lớn hơn bất kỳ con số test nào.

**Mức độ hoàn thiện so với SRS: 81/98 FR đạt đủ tiêu chí chấp nhận, 17/98 thiếu một tiêu chí cụ thể, 0 FR
rỗng.** Nhưng con số đó che một điều: ba trong bốn việc chặn không nằm ở FR nào cả. `[F1]` là *dữ liệu
cấu hình* chờ GVHD; `[F16]` là *một dòng `Excerpt: null`* làm rỗng 5 trong 6 check AI; `[F15]` là *động từ*
— SRS viết "gửi", code chỉ có "đọc". Loại thiếu thứ ba này đáng lo nhất về mặt phương pháp, vì nó không hiện
ra ở bất kỳ phép đếm nào: endpoint có, bảng có, test có, mà hệ thống vẫn im lặng khi đáng ra phải nhắc.

**Rủi ro lớn nhất không phải lỗi, mà là khoảng cách giữa `CLAUDE.md` §6 và thực tế.** §6 ghi AI, ANL và RPT là
✅ **Xong**; audit cho thấy cả ba đều thiếu một phần có thật và `[F16]` chưa được ghi ở bất kỳ tài liệu nào.
Một bảng trạng thái nói "xong" khi chưa xong sẽ làm người tiếp theo không đi tìm — và `CLAUDE.md` chính là
file mọi người đọc trước khi viết dòng code đầu tiên.

**Việc nên làm trước mọi việc khác**: `[F2]` *(rò rỉ email — một lỗ bảo mật thật, sửa được trong một buổi)*,
`[F16]` *(AI đang chạy trên tên file)*, `[F1]` *(không có khung `Published` thì không kỳ nào chạy được)*. Ba
việc này mở đường cho phần còn lại: `[F1]` là điều kiện của hầu hết test E2E và của `FR-TRI-13`, `[F16]` là
điều kiện để NFR-22 và NFR-23 có nghĩa.

**Một câu cho GVHD/nhóm trưởng**: backend đã **xây xong**, nhưng chưa **chạy được một kỳ** trên môi trường
sạch, và bốn mục cần người quyết định chứ không cần người code — Report 3 §5.4 #2–#5 *(ngưỡng khung)*, #7
*(hai mốc nguồn của Council 2)*, #11 *(GitHub App, thời hạn lưu dữ liệu)*, cộng xung đột `docs/api` ↔ SRS về
quyền của `GET /teams/{id}` và câu hỏi `[F14]` về việc khai lại bảng đóng góp.

---

*Báo cáo dựng ngày 2026-12-11 bằng cách đọc source, migration và tài liệu; không chạy `dotnet test`, không
chạm database, không sửa file nào đang có. Mọi con số đếm trong báo cáo đều đếm tĩnh từ repo ở commit hiện
tại của nhánh `develop`.*
