# ANL — Repository Analytics (4 FR)

Căn cứ: `docs/srs/19-fr-anl.md` (Report 3 §3) · `docs/api/anl.md` · SRS §4.1 interface 3, 4 · BR-31, BR-34 · NFR-05, NFR-09.
Mọi đường dẫn tính từ `backend/`.

| FR | Hành vi SRS yêu cầu | Trạng thái | Hiện thực thật | Thiếu / Gap | Evidence | Pri |
| --- | --- | --- | --- | --- | --- | --- |
| FR-ANL-01 | Đồng bộ commit và pull request; mỗi 6 giờ và theo yêu cầu; **incremental**; biết hạn mức API | IMPLEMENTED | `POST /repositories/{id}/sync` + `AnalyticsBackgroundService` (6 giờ, tắt được bằng `Analytics:JobsEnabled`); incremental thật: `LastSyncedAt` làm `since` của lần hỏi sau và **chỉ dời SAU khi dữ liệu đã lưu**, nên một lần hỏng giữa đường được thử lại nguyên vẹn thay vì mất một khoảng; `GitHubActivityClient` xử lý hạn mức | — | `src/TriAssess.Application/Analytics/Commands/SyncRepositoryCommand.cs` · `src/TriAssess.Application/Analytics/Common/RepositorySyncService.cs:23,48,75,180` · `src/TriAssess.Infrastructure/Analytics/AnalyticsBackgroundService.cs` | — |
| FR-ANL-02 | Chụp snapshot lúc niêm phong (GitHub, SonarQube, coverage); **ghi lại phiên bản tool** | **PARTIALLY_IMPLEMENTED** | `AnalyticsSnapshotService` quét theo điều kiện *"đã `Sealed` mà chưa có snapshot `Succeeded`"* (job độc lập nên tự bù sau khởi động lại và tự thử lại bộ `Failed` — hai tính chất mà cách đẩy việc lúc niêm phong không có); `AnalyticsSnapshot.ToolVersions` có thật và trả ra DTO | **Chỉ một trong ba nguồn có dữ liệu.** `MetricProviders` khai GitHub · SonarQube · Coverage, nhưng seed chỉ có **5 metric GitHub + 1 Coverage, 0 SonarQube**, và `line_coverage` được seed nhưng **không bao giờ được điền** — `MetricCalculator` không có đường nhận báo cáo Cobertura XML của CI. SRS §4.1 interface 3 (SonarQube) và 4 (coverage) là NOT_IMPLEMENTED. Đã ghi trong `CLAUDE.md` §6, không phải phát hiện mới | `src/TriAssess.Application/Analytics/Common/AnalyticsSnapshotService.cs` · `src/TriAssess.Application/Analytics/Common/MetricCalculator.cs:111` · `src/TriAssess.Domain/Analytics/MetricDefinition.cs` · `src/TriAssess.Domain/Analytics/AnalyticsSnapshot.cs:17,58` | Medium |
| FR-ANL-03 | Dashboard: phân bố commit theo tuần của từng sinh viên, đóng góp thực vs khai, tỷ lệ PR được review, xu hướng chất lượng và coverage; **loại merge commit**; hội đồng không thấy dashboard của nhóm mình đánh giá tới khi khoá (BR-31); GVHD thấy xuyên kỳ (BR-40); nhóm chỉ thấy của mình | IMPLEMENTED | `GET /teams/{id}/analytics` trả đúng năm phần: `WeeklyCommits`, `Students` (thực vs khai), `PullRequestReviewRatioPercent`, `QualityTrend`, cộng `MergeCommitCount` hiện riêng để nhóm hiểu vì sao tổng không khớp GitHub. Loại merge đúng: `.Where(c => !c.IsMerge …)`. `AnalyticsAccess` là chỗ **duy nhất** của cả hệ thống hiện thực lớp thứ ba của NFR-05 (`FORBIDDEN_BEFORE_JUDGMENT_LOCK`) | Phần `QualityTrend` sẽ rỗng cho tới khi FR-ANL-02 có nguồn SonarQube/coverage — hệ quả của dòng trên, không phải lỗi riêng | `src/TriAssess.Api/Controllers/AnalyticsController.cs` · `src/TriAssess.Application/Analytics/Queries/GetTeamAnalyticsQuery.cs:79` · `src/TriAssess.Application/Analytics/Common/AnalyticsDtos.cs:132-161` · `src/TriAssess.Application/Analytics/Common/AnalyticsAccess.cs:151` | Low |
| FR-ANL-04 | **Gửi** cảnh báo sớm cho GVHD và nhóm **trước mỗi mốc**; bốn luật: commit dồn một người, commit dồn mấy tuần cuối, dưới 20 use case có 3–7 transaction, lệch tỷ lệ khai vs commit | **PARTIALLY_IMPLEMENTED** | Bốn luật đủ và **không hằng số nào trong code** — `EarlyWarningRules` nhận mọi ngưỡng làm tham số, `EarlyWarningThresholds` đọc cấu hình (đúng NFR-21); `GET /teams/{id}/early-warnings` trả đủ `Warnings` kèm `MilestoneType` | **Không GỬI gì cả.** Toàn bộ FR là một **query** — không có job nào quét trước mốc, không có email, và `NotificationTypes.EarlyWarning` **tồn tại trong danh mục nhưng không chỗ nào trong `src/` dùng tới**. GVHD và nhóm chỉ thấy cảnh báo nếu tự mở màn hình, nên "trước mỗi mốc" không được bảo đảm. Xem `[F15]` | `src/TriAssess.Application/Analytics/Queries/GetEarlyWarningsQuery.cs:26,45` · `src/TriAssess.Domain/Analytics/EarlyWarningRules.cs` · `src/TriAssess.Domain/SystemConfig/Notification.cs:118` (hằng số) **vs** `grep -r "NotificationTypes.EarlyWarning" src/` → chỉ chính dòng khai | **High** |

## Ghi chú riêng của module

**`AnalyticsAccess` là nơi duy nhất lớp thứ ba của NFR-05 tồn tại.** `FORBIDDEN_BEFORE_JUDGMENT_LOCK` của
BR-31 được ném ở 7 chỗ trong `src/` (`AiAccess.cs:127`, `AnalyticsAccess.cs:151`, `ObservationAccess.cs:217`,
`DefenseScoreCommands.cs:111`, `ResolveClaimConflictCommand.cs:109`, `TriangulationQueries.cs:423` và `:488`)
nhưng **không test nào trong cả hai bộ assert mã này** — xem §9 của báo cáo chính.

**Snapshot KHÔNG được đẩy từ lúc niêm phong, và đó là lựa chọn đúng.** `SubmissionSealer` giữ nguyên;
`AnalyticsSnapshotService` quét theo điều kiện. Hệ quả phải biết khi test: snapshot xuất hiện SAU niêm phong
vài phút, nên `GET /submissions/{id}/analytics-snapshot` có mã riêng `ANALYTICS_SNAPSHOT_NOT_AVAILABLE` nghĩa
là "đang chụp", không phải lỗi.

**`EarlyWarningRules` là ví dụ tốt nhất của NFR-21 trong repo.** Cả file không có một con số nghiệp vụ nào —
ngưỡng 20 use case, 3–7 transaction, phần trăm dồn người đều là tham số do `EarlyWarningThresholds` cấp.
Thêm luật mới thì làm theo đúng khuôn này.
