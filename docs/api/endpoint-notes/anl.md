# Ghi chú endpoint — ANL · Phân tích repository

> **File này được SINH RA — đừng sửa tay.** Nguồn là XML doc comment của từng action trong
> `backend/src/TriAssess.Api/Controllers/`. Sửa comment trong code rồi sinh lại:
>
> ```powershell
> node docs/api/build-endpoint-notes.mjs
> ```

**1 controller class · 5 action.** Mục lục cả 217 action: [`endpoint-notes.md`](../endpoint-notes.md). Hợp đồng HTTP đầy đủ của module này — request body, response body, mã lỗi, TypeScript interface — ở [`docs/api/anl.md`](../anl.md), và **nó đúng khi hai bên lệch**.

| Controller | Route gốc | Action |
| --- | --- | ---: |
| [`AnalyticsController`](#analyticscontroller) | `/api/v1` | 5 |

## Chỗ chưa chuẩn của module này — 2 điểm

Lệch so với checklist PR §5 (#2 mã FR, #6 mã lỗi riêng, #7b `ProducesResponseType`). **Danh sách việc, không phải lỗi chặn.**

| Vị trí | Endpoint | Điểm lệch |
| --- | --- | --- |
| `AnalyticsController.GetMetricDefinitions` | `GET /api/v1/metric-definitions` | Chỉ khai 1 `[ProducesResponseType]` — thiếu nhánh lỗi |
| `AnalyticsController.GetMetricDefinitions` | `GET /api/v1/metric-definitions` | Remarks không liệt kê mã lỗi (`Lỗi: …`) |

---

## AnalyticsController

`/api/v1` · `AnalyticsController.cs` · 5 action · lớp 1: `đã đăng nhập`

ANL · Analytics Engine — số đo tất định của trụ Industry (`docs/api/anl.md`, FR-ANL-01…04).

**Đây là controller duy nhất của hệ thống có LỚP THỨ BA của `NFR-05`**: ngoài role (lớp 1) và phân công (lớp 2), ba endpoint đọc số liệu còn kiểm *đánh giá của lượt nhóm đó đã được khoá chưa* (BR-31) và trả mã riêng `403 FORBIDDEN_BEFORE_JUDGMENT_LOCK`. Phép kiểm đó sống ở `AnalyticsAccess`, không ở controller.

**GVHD KHÔNG chịu BR-31** và đó là có chủ ý, không phải lỗ hổng: FR-ANL-03 nói rõ GVHD xem dashboard suốt kỳ vì đánh giá Internal của họ đã bị đóng tại lúc niêm phong (BR-40), nên việc họ thấy số liệu Industry sau đó không làm hỏng tính độc lập của ba trụ.

`FR-ANL-01` và `FR-ANL-02` phần tự động **không có endpoint**: chúng là hai job nền (mỗi 6 giờ và sau khi niêm phong). Ở đây chỉ có đường kích hoạt theo yêu cầu và các đường đọc.

### `GET /api/v1/metric-definitions`

*Action* `GetMetricDefinitions` · *Quyền* kế thừa lớp controller

FR-ANL-03 · Danh mục số đo kèm công thức, đơn vị, hướng tốt và nhận định nó nuôi.

Mở cho mọi người đã đăng nhập: đây là ĐỊNH NGHĨA của số đo, không phải giá trị của một nhóm, nên BR-31 không áp. Che định nghĩa sẽ làm nhóm không phản biện được con số trước hội đồng — đúng thứ trụ Industry tồn tại để cho phép.

### `POST /api/v1/teams/{teamId:int}/repository/sync`

*Action* `SyncRepository` · *Quyền* `ProgramManager, Lecturer`

FR-ANL-01 · Đồng bộ ngay commit và pull request của một nhóm.

Chỉ `ProgramManager` hoặc GVHD của nhóm — hẹp hơn đường đọc vì mỗi lần bấm tiêu hạn mức API của GitHub dùng chung cho cả hệ thống. Lỗi: REPOSITORY_NOT_REGISTERED · REPOSITORY_SYNC_TOO_SOON · ANALYTICS_PROVIDER_UNAVAILABLE · NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT.

### `GET /api/v1/submissions/{submissionId:int}/analytics-snapshot`

*Action* `GetAnalyticsSnapshot` · *Quyền* kế thừa lớp controller

FR-ANL-02 · Snapshot số đo của một bộ minh chứng đã niêm phong, kèm phiên bản công cụ.

Snapshot `Failed` VẪN trả về kèm `errorMessage` — nó nói vì sao nhận định liên quan hiện "thiếu bằng chứng" (BR-34). Lỗi: ANALYTICS_SNAPSHOT_NOT_AVAILABLE · NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT · FORBIDDEN_BEFORE_JUDGMENT_LOCK.

### `GET /api/v1/teams/{teamId:int}/analytics`

*Action* `GetTeamAnalytics` · *Quyền* kế thừa lớp controller

FR-ANL-03 · Dashboard số liệu repository của một nhóm.

`roundId` là tuỳ chọn và chỉ dùng để đọc bảng đóng góp đã khai (bảng đó khai theo mốc); không truyền thì cột `declaredSharePercent` và `deltaPercent` trống, mọi số đo từ GitHub vẫn đầy đủ. Lỗi: NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT · FORBIDDEN_BEFORE_JUDGMENT_LOCK.

### `GET /api/v1/teams/{teamId:int}/early-warnings`

*Action* `GetEarlyWarnings` · *Quyền* kế thừa lớp controller

FR-ANL-04 · Cảnh báo sớm của một nhóm trước một mốc.

Mỗi cảnh báo mang số đo được VÀ ngưỡng đã so, để người nhận kiểm chứng được (BR-08). Quy tắc nào chưa có ngưỡng trong khung thì không chạy — hệ thống không đoán một con số (NFR-21). Lỗi: NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT · FORBIDDEN_BEFORE_JUDGMENT_LOCK.
