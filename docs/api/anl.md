# ANL — Analytics Engine

| | |
| --- | --- |
| Phiên bản | **1.3.0** · 2026-12-26 |
| Trạng thái | ✅ **Đã hiện thực** — 5 endpoint, `FR-ANL-01`…`FR-ANL-04` |
| Quy ước chung | [README.md](README.md) — envelope, lỗi dùng chung, phân trang |

Analytics Engine đo **số liệu tất định** từ repository của nhóm: ai commit bao nhiêu, commit rơi vào
tuần nào, bao nhiêu pull request được review. Nó là một trong ba trụ của một nhận định (`BR-07`), và
**nó không bao giờ kết luận** — mọi phán định là của hội đồng (`BR-08`).

Ba điều áp cho **cả module**, đọc trước khi gọi endpoint đầu tiên:

1. **Commit merge bị loại khỏi mọi số đo đóng góp.** Vì vậy tổng số commit ở đây **không khớp** con số
   trên GitHub, và dashboard trả `mergeCommitCount` riêng để bạn hiện ra chỗ lệch đó.
2. **`null` không phải `0`.** Một số đo `null` nghĩa là *chưa đo được* (nhóm chưa khai GitHub username,
   chưa dùng pull request, chưa có nguồn phủ test); `0` nghĩa là *đo được và bằng 0*. Hai thứ dẫn tới hai
   câu hỏi khác nhau của hội đồng (`BR-34`), nên **đừng hiển thị `null` thành `0`**.
3. **Thành viên hội đồng bị chặn tới khi đánh giá ban đầu của lượt được khoá** (`BR-31`). Đây là mã `403`
   thứ ba của `NFR-05`: người gọi đúng role **và** đúng phân công, chỉ là chưa tới lúc được xem. **GVHD
   không chịu quy tắc này** — họ xem suốt kỳ, có chủ ý (`FR-ANL-03`, vì đánh giá Internal của họ đã bị
   đóng tại lúc niêm phong theo `BR-40`). **PM và Admin ngồi hội đồng chấm nhóm đó thì chịu** như mọi
   thành viên hội đồng khác.

**Hai phần tự động không có endpoint.** Đồng bộ định kỳ (`FR-ANL-01`) chạy mỗi 6 giờ, và chụp snapshot
(`FR-ANL-02`) chạy sau khi niêm phong. Ở đây chỉ có đường **kích hoạt theo yêu cầu** và các đường **đọc**.

## Tóm tắt

| Method | Path | Quyền | Việc | Response | Màn hình |
| --- | --- | --- | --- | --- | --- |
| `GET` | `/metric-definitions` | `any` | Danh mục số đo kèm **công thức** | `200` `MetricDefinition[]` | `SCR-36` |
| `POST` | `/teams/{teamId}/repository/sync` | `ProgramManager` \| `Lecturer +supervisor(team)` \| `Student +leader(team)` | Đồng bộ ngay commit và pull request | `200` `RepositorySyncResult` | `SCR-36`, `SCR-56` |
| `GET` | `/submissions/{submissionId}/analytics-snapshot` | `+member(team)` \| `+supervisor(team)` \| `ProgramManager`; `+council(session) +judgment-locked` | Số đo đã chụp tại lúc niêm phong | `200` `AnalyticsSnapshot` | `SCR-42` |
| `GET` | `/teams/{teamId}/analytics` | như trên | Dashboard số liệu sống | `200` `TeamAnalytics` | `SCR-36` |
| `GET` | `/teams/{teamId}/early-warnings` | như trên | Cảnh báo sớm trước một mốc | `200` `EarlyWarningSet` | `SCR-36` |

## Giá trị enum

| Enum | Giá trị |
| --- | --- |
| `provider` | `GitHub` · `SonarQube` · `Coverage` |
| `scope` *(của metric)* | `Team` · `Individual` |
| `status` *(của snapshot)* | `Running` · `Succeeded` · `Failed` |
| `metricKey` | `commit_share` · `owned_path_commit_share` · `commit_week_concentration` · `active_weeks` · `pr_review_ratio` · `line_coverage` |
| `warnings[].key` | `commits_concentrated_on_one_person` · `commits_concentrated_in_last_weeks` · `not_enough_medium_use_cases` · `declared_share_gap` |

**Hai metric chưa có dữ liệu trong bản này**: `line_coverage` cần nguồn báo cáo Cobertura XML của CI nhóm
(chưa có đường nhận file đó), và chưa metric nào của SonarQube tồn tại vì SonarQube chưa được nối. Cả hai
vắng mặt khỏi response thay vì trả `0` — xem điều 2 ở đầu file.

## Object

### `MetricDefinition`

Định nghĩa **công bố** của một số đo, theo ISO/IEC/IEEE 15939. Đây là thứ cho phép nhóm phản biện một con
số trước hội đồng, nên nó mở cho mọi người đã đăng nhập.

| Field | Kiểu | Null | Ý nghĩa |
| --- | --- | --- | --- |
| `key` | `string` | | Khoá metric; cũng là giá trị mà PM khai ở nguồn dẫn xuất của khung |
| `name` | `string` | | Tên hiển thị |
| `unit` | `string` | ✓ | `percent`, `week`; `null` = số không đơn vị |
| `provider` | `string` | | Công cụ nào đo |
| `scope` | `string` | | `Team` = một giá trị cho cả nhóm; `Individual` = một giá trị mỗi sinh viên |
| `higherIsBetter` | `boolean` | | Hướng tốt. Dùng để chọn màu và chiều mũi tên, **không** để kết luận đạt/không đạt |
| `description` | `string` | | **Công thức tính**, viết cho người đọc. Hiện nguyên văn ở tooltip của số đo |
| `feedsClaimCodes` | `string[]` | | Mã nhận định đang dùng metric này, theo các khung **đã publish**. Rỗng = chưa khung nào dùng |

### `RepositorySyncResult`

| Field | Kiểu | Null | Ý nghĩa |
| --- | --- | --- | --- |
| `repositoryId` | `number` | | |
| `fullName` | `string` | | `owner/name` |
| `newCommitCount` | `number` | | Commit **mới** của lần này. `0` là kết quả bình thường, không phải lỗi |
| `newCommitFileCount` | `number` | | Số dòng đường dẫn file mới thêm |
| `pullRequestCount` | `number` | | Pull request đã ghi hoặc cập nhật |
| `syncedAt` | `string` *(date-time)* | ✓ | Mốc đồng bộ mới. `null` khi lần đồng bộ không chạy được |
| `unavailableReason` | `string` | ✓ | **Luôn `null` ở endpoint này** — lỗi nhà cung cấp trả `503` thay vì field này. Field tồn tại vì job nền dùng cùng hình dạng dữ liệu |

### `AnalyticsSnapshot`

Số đo **đóng băng** tại thời điểm niêm phong. Khác dashboard: dashboard đọc số liệu sống nên con số của nó
đổi theo từng commit mới, còn snapshot phải giải thích được quyết định của một mốc đã đóng (`BR-19`).

| Field | Kiểu | Null | Ý nghĩa |
| --- | --- | --- | --- |
| `snapshotId` | `number` | | |
| `repositoryId` | `number` | | |
| `teamId` | `number` | | |
| `submissionId` | `number` | ✓ | `null` = snapshot chụp theo yêu cầu, không gắn bộ minh chứng |
| `commitSha` | `string` | | Commit đo tại đó. Toàn số `0` nghĩa là niêm phong không lấy được HEAD (GitHub lỗi — `NFR-10`); số đo theo tuần và theo tác giả vẫn đúng |
| `status` | `string` | | |
| `collectedAt` | `string` *(date-time)* | | |
| `toolVersions` | `object` | ✓ | `{"GitHub":"rest-2022-11-28"}`. Hiện nguyên văn ở phần "số liệu này đo bằng gì" |
| `errorMessage` | `string` | ✓ | Có giá trị **khi và chỉ khi** `status = Failed`. Hiện như một **ghi chú**, không như một lỗi hệ thống |
| `values` | `MetricValue[]` | | Rỗng khi `status = Failed` |

### `MetricValue`

| Field | Kiểu | Null | Ý nghĩa |
| --- | --- | --- | --- |
| `metricKey` | `string` | | |
| `studentId` | `number` | ✓ | `null` = giá trị của **cả nhóm** |
| `studentName` | `string` | ✓ | `null` = giá trị của cả nhóm |
| `value` | `number` | | 4 chữ số thập phân |
| `unit` | `string` | ✓ | Chép từ định nghĩa metric để không phải gọi `/metric-definitions` |

### `TeamAnalytics`

| Field | Kiểu | Null | Ý nghĩa |
| --- | --- | --- | --- |
| `teamId` | `number` | | |
| `projectCode` | `string` | | |
| `repositoryFullName` | `string` | ✓ | `null` = **nhóm chưa khai repository**. Không phải lỗi: hiện lời nhắc khai repository (`FR-EVD-07`) |
| `lastSyncedAt` | `string` *(date-time)* | ✓ | `null` = chưa đồng bộ lần nào. Hiện cạnh nút đồng bộ để người dùng biết số liệu cũ bao lâu |
| `contributingCommitCount` | `number` | | Commit **không** merge — mẫu số của mọi tỉ lệ |
| `mergeCommitCount` | `number` | | Hiện riêng để giải thích vì sao tổng không khớp GitHub |
| `weeklyCommits` | `WeeklyCommit[]` | | Phân bố theo tuần của cả nhóm |
| `students` | `StudentContribution[]` | | **Luôn đủ** thành viên, kể cả người chưa có số liệu |
| `pullRequestReviewRatioPercent` | `number` | ✓ | `null` = nhóm chưa có pull request nào |
| `pullRequestCount` | `number` | | |
| `qualityTrend` | `QualityTrendPoint[]` | | Rỗng khi chưa có snapshot nào chụp xong |

### `StudentContribution`

Đây là **bảng quan trọng nhất của dashboard**: nó đặt lời khai của nhóm cạnh số đo thật.

| Field | Kiểu | Null | Ý nghĩa |
| --- | --- | --- | --- |
| `studentId` | `number` | | |
| `studentName` | `string` | | |
| `studentCode` | `string` | ✓ | |
| `gitHubUsername` | `string` | ✓ | `null` = **chưa khai**, nên commit của người này không ghép được. Hiện lời nhắc khai (`FR-USR-04`) |
| `declaredSharePercent` | `number` | ✓ | Tỉ lệ **khai** ở bảng đóng góp; `null` = chưa khai, hoặc request không truyền `roundId` |
| `commitSharePercent` | `number` | ✓ | Tỉ lệ commit **thật**; `null` = chưa đo được |
| `deltaPercent` | `number` | ✓ | `khai − thật`, tính sẵn ở server. `null` khi thiếu một trong hai — **đừng tự trừ**, vì cùng con số này phải khớp với hồ sơ minh chứng và quan sát của nhận định `C4` |
| `ownedPathCommitSharePercent` | `number` | ✓ | Trong các commit chạm vào vùng người đó khai phụ trách, bao nhiêu phần trăm do chính họ viết (nhận định `A1`). `null` = chưa khai `ownedPaths`, hoặc không commit nào chạm vùng đó |
| `commitCount` | `number` | | Commit không merge |
| `weeklyCommits` | `WeeklyCommit[]` | | Phân bố theo tuần của riêng người này |

### `WeeklyCommit`

| Field | Kiểu | Null | Ý nghĩa |
| --- | --- | --- | --- |
| `isoWeek` | `number` | | Số tuần ISO trong năm |
| `weekStart` | `date` | | Thứ Hai đầu tuần. **Ghi nhãn bằng field này**: `isoWeek` không nói năm, và người đọc dễ tưởng nó là ngày |
| `commitCount` | `number` | | |

### `QualityTrendPoint`

| Field | Kiểu | Null | Ý nghĩa |
| --- | --- | --- | --- |
| `collectedAt` | `string` *(date-time)* | | |
| `commitSha` | `string` | | |
| `metricKey` | `string` | | |
| `value` | `number` | | |
| `unit` | `string` | ✓ | |

### `EarlyWarningSet`

| Field | Kiểu | Null | Ý nghĩa |
| --- | --- | --- | --- |
| `teamId` | `number` | | |
| `roundId` | `number` | | |
| `milestoneType` | `string` | | |
| `evaluatedAgainstFrameworkCode` | `string` | ✓ | Khung đã dùng để tra ngưỡng; `null` = mốc chưa gắn khung, nên **không cảnh báo nào tính được**. Hiện khác hẳn danh sách rỗng vì nhóm đang ổn |
| `generatedAt` | `string` *(date-time)* | | |
| `warnings` | `EarlyWarning[]` | | |

### `EarlyWarning`

| Field | Kiểu | Null | Ý nghĩa |
| --- | --- | --- | --- |
| `key` | `string` | | Mã lý do ổn định; dùng để chọn câu chữ |
| `value` | `number` | | Số **đo được** |
| `threshold` | `number` | | Ngưỡng đã so, lấy từ khung đánh giá |
| `studentId` | `number` | ✓ | `null` = cảnh báo cấp nhóm |
| `studentName` | `string` | ✓ | |

**Luôn hiện cả `value` và `threshold`**, không chỉ câu chữ: `BR-08` đòi người nhận cảnh báo kiểm chứng được
nó. Một cảnh báo không nói nó so với cái gì thì không khác một lời phán.

## `GET /metric-definitions`

**Quyền** `any` *(mọi người đã đăng nhập)* · `FR-ANL-03` · *(không phân trang — danh mục cố định 6 dòng)*

Không có tham số.

**Response `200`** — `MetricDefinition[]`

```json
{
  "success": true,
  "data": [
    {
      "key": "commit_share",
      "name": "Tỉ lệ commit của sinh viên",
      "unit": "percent",
      "provider": "GitHub",
      "scope": "Individual",
      "higherIsBetter": true,
      "description": "Số commit KHÔNG phải merge của sinh viên (ghép theo GitHub username) chia tổng số commit không phải merge của nhóm, × 100. Commit merge bị loại vì chúng không mang thay đổi của riêng ai (FR-ANL-03). Nuôi nhận định C4 và R2-05.",
      "feedsClaimCodes": ["C4", "R2-05"]
    }
  ],
  "meta": { "traceId": "00-4bf9…", "timestamp": "2026-11-19T05:12:00Z", "pagination": null }
}
```

**Lỗi riêng** — không có.

## `POST /teams/{teamId}/repository/sync`

**Quyền** `ProgramManager` \| `Lecturer +supervisor(team)` \| `Student +leader(team)` · `FR-ANL-01`

**Hẹp hơn đường đọc có chủ ý**: mỗi lần bấm tiêu hạn mức API của GitHub dùng chung cho cả hệ thống. Trong
nhóm chỉ **leader** gọi được; thành viên thường nhận `403 FORBIDDEN_ASSIGNMENT` (`BR-05`). Thời gian chờ
giữa hai lần tính theo **repository**, nên leader và GVHD dùng chung một lượt chờ.

Không có body.

**Response `200`** — `RepositorySyncResult`

```json
{
  "success": true,
  "data": {
    "repositoryId": 12,
    "fullName": "fa26se121/triassess",
    "newCommitCount": 17,
    "newCommitFileCount": 43,
    "pullRequestCount": 4,
    "syncedAt": "2026-11-19T05:12:00Z",
    "unavailableReason": null
  },
  "meta": { "traceId": "00-4bf9…", "timestamp": "2026-11-19T05:12:00Z", "pagination": null }
}
```

**Lỗi riêng**

| HTTP | `code` | Khi nào | Frontend nên làm gì |
| --- | --- | --- | --- |
| `409` | `REPOSITORY_NOT_REGISTERED` | Nhóm chưa khai repository đang hoạt động | Dẫn sang màn hình khai repository (`FR-EVD-07`); đây là việc của **leader**, không phải của GVHD |
| `429` | `REPOSITORY_SYNC_TOO_SOON` | Lần bấm trước còn quá gần | Khoá nút và đếm ngược theo `extensions.retryAfterSeconds`. **Không** hiện như lỗi — số liệu cũ vẫn dùng được |
| `503` | `ANALYTICS_PROVIDER_UNAVAILABLE` | GitHub lỗi hoặc quá hạn mức | Nói rõ **số liệu đã đồng bộ trước đó vẫn hiện đúng**, chỉ là chưa mới; mời thử lại sau. Không xoá dashboard đang hiện |

## `GET /submissions/{submissionId}/analytics-snapshot`

**Quyền** `+member(team)` \| `+supervisor(team)` \| `ProgramManager`; `+council(session) +judgment-locked`
· `FR-ANL-02`

Trả snapshot **mới nhất** của bộ minh chứng đó. Một bộ có nhiều snapshot khi lần chụp đầu thất bại vì công
cụ lỗi rồi job thử lại.

**Response `200`** — `AnalyticsSnapshot`

```json
{
  "success": true,
  "data": {
    "snapshotId": 31,
    "repositoryId": 12,
    "teamId": 7,
    "submissionId": 19,
    "commitSha": "9f1c2a7b4e6d8f0a1b3c5d7e9f0a1b2c3d4e5f60",
    "status": "Succeeded",
    "collectedAt": "2026-11-19T00:05:00Z",
    "toolVersions": { "GitHub": "rest-2022-11-28" },
    "errorMessage": null,
    "values": [
      { "metricKey": "commit_share", "studentId": 101, "studentName": "Lê Giang", "value": 34.2105, "unit": "percent" },
      { "metricKey": "active_weeks", "studentId": null, "studentName": null, "value": 11, "unit": "week" }
    ]
  },
  "meta": { "traceId": "00-4bf9…", "timestamp": "2026-11-19T05:12:00Z", "pagination": null }
}
```

**Lỗi riêng**

| HTTP | `code` | Khi nào | Frontend nên làm gì |
| --- | --- | --- | --- |
| `409` | `ANALYTICS_SNAPSHOT_NOT_AVAILABLE` | Bộ chưa niêm phong, **hoặc** đã niêm phong mà snapshot chưa chụp xong | Đọc `detail` — nó phân biệt hai trường hợp. Trường hợp thứ hai là **tạm thời**: snapshot được chụp nền vài phút sau niêm phong, nên hiện "đang chuẩn bị số liệu" và cho thử lại |
| `403` | `FORBIDDEN_BEFORE_JUDGMENT_LOCK` | Thành viên hội đồng gọi khi lượt của nhóm chưa khoá đánh giá | Hiện lý do của `BR-31`: *đánh giá của hội đồng phải được ghi trước khi thấy kết quả công cụ*. **Không** hiện như lỗi hệ thống |

## `GET /teams/{teamId}/analytics`

**Quyền** như endpoint trên · `FR-ANL-03`

**Query**

| Field | Kiểu | Bắt buộc | Ràng buộc |
| --- | --- | --- | --- |
| `roundId` | `number` | Không | Mốc dùng để đọc bảng đóng góp đã khai. Bỏ trống thì `declaredSharePercent` và `deltaPercent` là `null`, mọi số đo từ GitHub vẫn đầy đủ |

**Response `200`** — `TeamAnalytics`

```json
{
  "success": true,
  "data": {
    "teamId": 7,
    "projectCode": "FA26SE121",
    "repositoryFullName": "fa26se121/triassess",
    "lastSyncedAt": "2026-11-19T05:12:00Z",
    "contributingCommitCount": 412,
    "mergeCommitCount": 38,
    "weeklyCommits": [
      { "isoWeek": 37, "weekStart": "2026-09-07", "commitCount": 21 },
      { "isoWeek": 38, "weekStart": "2026-09-14", "commitCount": 34 }
    ],
    "students": [
      {
        "studentId": 101,
        "studentName": "Lê Giang",
        "studentCode": "SE170001",
        "gitHubUsername": "legiang",
        "declaredSharePercent": 30,
        "commitSharePercent": 34.2105,
        "deltaPercent": -4.2105,
        "ownedPathCommitSharePercent": 88.8889,
        "commitCount": 141,
        "weeklyCommits": [ { "isoWeek": 37, "weekStart": "2026-09-07", "commitCount": 8 } ]
      }
    ],
    "pullRequestReviewRatioPercent": 62.5,
    "pullRequestCount": 24,
    "qualityTrend": []
  },
  "meta": { "traceId": "00-4bf9…", "timestamp": "2026-11-19T05:12:00Z", "pagination": null }
}
```

**Lỗi riêng**

| HTTP | `code` | Khi nào | Frontend nên làm gì |
| --- | --- | --- | --- |
| `403` | `FORBIDDEN_BEFORE_JUDGMENT_LOCK` | Thành viên hội đồng gọi khi lượt chưa khoá đánh giá | Như trên. Sau khi khoá, client **nạp lại** dashboard — đó là một trong ba thứ vừa được mở (`BR-31`) |

Nhóm chưa khai repository **không** phải lỗi: response trả về với `repositoryFullName = null`, mọi số đếm
bằng `0`, và `students` vẫn đủ thành viên để nhóm thấy ai chưa khai GitHub username.

## `GET /teams/{teamId}/early-warnings`

**Quyền** như trên · `FR-ANL-04` *(ưu tiên `Should`)*

**Query**

| Field | Kiểu | Bắt buộc | Ràng buộc |
| --- | --- | --- | --- |
| `roundId` | `number` | **Có** | Mốc cần cảnh báo. Ngưỡng được tra từ khung của chính mốc này |

**Response `200`** — `EarlyWarningSet`

```json
{
  "success": true,
  "data": {
    "teamId": 7,
    "roundId": 3,
    "milestoneType": "EligibilityCommittee",
    "evaluatedAgainstFrameworkCode": "SE-COMMITTEE-1.1",
    "generatedAt": "2026-11-19T05:12:00Z",
    "warnings": [
      { "key": "commits_concentrated_on_one_person", "value": 78.5, "threshold": 70, "studentId": 101, "studentName": "Lê Giang" },
      { "key": "not_enough_medium_use_cases", "value": 12, "threshold": 20, "studentId": null, "studentName": null }
    ]
  },
  "meta": { "traceId": "00-4bf9…", "timestamp": "2026-11-19T05:12:00Z", "pagination": null }
}
```

**Lỗi riêng**

| HTTP | `code` | Khi nào | Frontend nên làm gì |
| --- | --- | --- | --- |
| `403` | `FORBIDDEN_BEFORE_JUDGMENT_LOCK` | Thành viên hội đồng gọi khi lượt chưa khoá đánh giá | Như hai endpoint trên |

**Quy tắc nào chưa có ngưỡng trong khung thì không chạy** (`NFR-21`) — hệ thống không đoán một con số, vì
một cảnh báo dựa trên ngưỡng bịa ra sẽ làm nhóm sửa theo một mức mà hội đồng không dùng. Hệ quả cho giao
diện: `warnings` rỗng **không** có nghĩa là nhóm đang ổn; kiểm `evaluatedAgainstFrameworkCode` trước khi
nói điều đó.

Ngưỡng của từng quy tắc đến từ đâu:

| `key` | Ngưỡng lấy từ |
| --- | --- |
| `commits_concentrated_on_one_person` | `SystemSettings` khoá `anl.warning.max_commit_share_percent` — không nhận định nào định nghĩa mức này, vì nó là dấu hiệu để GVHD hỏi, không phải điều kiện đạt |
| `commits_concentrated_in_last_weeks` | Mức đạt của nguồn dẫn xuất `commit_week_concentration` trong khung *(nhận định `TC2`)* |
| `not_enough_medium_use_cases` | Ngưỡng của nhận định dùng `usecase.medium_completed_count` *(`B2`)* |
| `declared_share_gap` | Dung sai của nhận định dùng `commit_share` *(`C4`, `R2-05`)* |

## TypeScript

```ts
export type MetricProvider = 'GitHub' | 'SonarQube' | 'Coverage';
export type MetricScope = 'Team' | 'Individual';
export type AnalyticsSnapshotStatus = 'Running' | 'Succeeded' | 'Failed';

export type MetricKey =
  | 'commit_share'
  | 'owned_path_commit_share'
  | 'commit_week_concentration'
  | 'active_weeks'
  | 'pr_review_ratio'
  | 'line_coverage';

export type EarlyWarningKey =
  | 'commits_concentrated_on_one_person'
  | 'commits_concentrated_in_last_weeks'
  | 'not_enough_medium_use_cases'
  | 'declared_share_gap';

export interface MetricDefinition {
  key: MetricKey;
  name: string;
  unit: string | null;
  provider: MetricProvider;
  scope: MetricScope;
  higherIsBetter: boolean;
  description: string;
  feedsClaimCodes: string[];
}

export interface RepositorySyncResult {
  repositoryId: number;
  fullName: string;
  newCommitCount: number;
  newCommitFileCount: number;
  pullRequestCount: number;
  syncedAt: string | null;
  unavailableReason: string | null;
}

export interface MetricValue {
  metricKey: MetricKey;
  studentId: number | null;
  studentName: string | null;
  value: number;
  unit: string | null;
}

export interface AnalyticsSnapshot {
  snapshotId: number;
  repositoryId: number;
  teamId: number;
  submissionId: number | null;
  commitSha: string;
  status: AnalyticsSnapshotStatus;
  collectedAt: string;
  toolVersions: Record<string, string> | null;
  errorMessage: string | null;
  values: MetricValue[];
}

export interface WeeklyCommit {
  isoWeek: number;
  weekStart: string;
  commitCount: number;
}

export interface StudentContribution {
  studentId: number;
  studentName: string;
  studentCode: string | null;
  gitHubUsername: string | null;
  declaredSharePercent: number | null;
  commitSharePercent: number | null;
  deltaPercent: number | null;
  ownedPathCommitSharePercent: number | null;
  commitCount: number;
  weeklyCommits: WeeklyCommit[];
}

export interface QualityTrendPoint {
  collectedAt: string;
  commitSha: string;
  metricKey: MetricKey;
  value: number;
  unit: string | null;
}

export interface TeamAnalytics {
  teamId: number;
  projectCode: string;
  repositoryFullName: string | null;
  lastSyncedAt: string | null;
  contributingCommitCount: number;
  mergeCommitCount: number;
  weeklyCommits: WeeklyCommit[];
  students: StudentContribution[];
  pullRequestReviewRatioPercent: number | null;
  pullRequestCount: number;
  qualityTrend: QualityTrendPoint[];
}

export interface EarlyWarning {
  key: EarlyWarningKey;
  value: number;
  threshold: number;
  studentId: number | null;
  studentName: string | null;
}

export interface EarlyWarningSet {
  teamId: number;
  roundId: number;
  milestoneType: string;
  evaluatedAgainstFrameworkCode: string | null;
  generatedAt: string;
  warnings: EarlyWarning[];
}
```

## Lịch sử phiên bản

| Phiên bản | Ngày | Thay đổi | Frontend cần làm |
| --- | --- | --- | --- |
| 1.0.0 | 2026-11-19 | Hiện thực 5 endpoint đầu tiên của module (`FR-ANL-01`…`04`) | Không |
| 1.0.1 | 2026-11-19 | PATCH: sửa cột *Màn hình* của bảng Tóm tắt thành `SCR-36` cho khớp SRS §3.1.2 (trước đó ghi `SCR-34`) | Không — chỉ đổi mã màn trong tài liệu |
| 1.1.0 | 2026-12-24 | `WeeklyCommit` có thêm `weekStart`, thứ Hai đầu tuần (`FR-ANL-03`) | Ghi nhãn biểu đồ bằng `weekStart` thay cho `isoWeek` |
| 1.2.0 | 2026-12-26 | PM và Admin ngồi hội đồng chấm nhóm nay nhận `403 FORBIDDEN_BEFORE_JUDGMENT_LOCK` tới khi khoá đánh giá (`BR-31`). Trước đó họ xem được sớm | Không, nếu đã xử lý mã này |
| 1.3.0 | 2026-12-26 | `POST /teams/{teamId}/repository/sync` mở thêm cho **leader** của nhóm. Trước đó sinh viên nhận `403 FORBIDDEN_ROLE`. SRS chỉ ghi "on demand", không nói ai được bấm | Hiện nút đồng bộ cho leader khi nhóm đã khai repository |
