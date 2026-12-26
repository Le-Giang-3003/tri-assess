# Ghi chú endpoint — RPT · Báo cáo và thông báo

> **File này được SINH RA — đừng sửa tay.** Nguồn là XML doc comment của từng action trong
> `backend/src/TriAssess.Api/Controllers/`. Sửa comment trong code rồi sinh lại:
>
> ```powershell
> node docs/api/build-endpoint-notes.mjs
> ```

**2 controller class · 8 action.** Mục lục cả 227 action: [`endpoint-notes.md`](../endpoint-notes.md). Hợp đồng HTTP đầy đủ của module này — request body, response body, mã lỗi, TypeScript interface — ở [`docs/api/rpt.md`](../rpt.md), và **nó đúng khi hai bên lệch**.

| Controller | Route gốc | Action |
| --- | --- | ---: |
| [`ResearchDatasetReportsController`](#researchdatasetreportscontroller) | `/api/v1/reports/research-dataset` | 4 |
| [`RoundSummaryReportsController`](#roundsummaryreportscontroller) | `/api/v1/reports/round-summary` | 4 |

---

## ResearchDatasetReportsController

`/api/v1/reports/research-dataset` · `ResearchDatasetReportsController.cs` · 4 action · lớp 1: `ProgramManager`

RPT · Xuất bộ dữ liệu nghiên cứu đã ẩn danh (FR-RPT-05) — `docs/api/rpt.md`.

Chỉ `ProgramManager`. **Controller riêng, không gộp vào `RoundSummaryReportsController`**: hai lần xuất có mức nhạy cảm khác nhau — bản tổng hợp mốc là dữ liệu vận hành, bộ dữ liệu nghiên cứu là dữ liệu của những người đã ký đồng ý. Hai route riêng để về sau siết quyền một bên mà không phải siết bên kia, và để một id của loại này không tải được qua endpoint của loại kia.

⚠ Cách ẩn danh đang theo một lựa chọn mặc định an toàn trong khi Report 3 §5.4 #11 còn chờ GVHD chốt — xem `ResearchPseudonymMap`.

### `POST /api/v1/reports/research-dataset`

*Action* `Start` · *Quyền* kế thừa lớp controller

FR-RPT-05 · Yêu cầu xuất bộ dữ liệu nghiên cứu. Trả 202, client poll trạng thái.

Lỗi: VALIDATION_FAILED · NOT_FOUND · FORBIDDEN_ROLE.

### `GET /api/v1/reports/research-dataset`

*Action* `List` · *Quyền* kế thừa lớp controller

FR-RPT-05 · Các lần xuất đã yêu cầu, mới nhất trước.

Lỗi: VALIDATION_FAILED · FORBIDDEN_ROLE.

### `GET /api/v1/reports/research-dataset/{id:int}`

*Action* `Get` · *Quyền* kế thừa lớp controller

FR-RPT-05 · Trạng thái một lần xuất.

Lỗi: NOT_FOUND · FORBIDDEN_ROLE.

### `GET /api/v1/reports/research-dataset/{id:int}/file`

*Action* `Download` · *Quyền* kế thừa lớp controller

FR-RPT-05 · Tải file đã xong. Mỗi lần tải ghi `AuditLogs` (`Export`).

Dấu vết của lần tải quan trọng hơn ở đây so với FR-RPT-02: đây là dữ liệu của người đã đồng ý cho nghiên cứu, và họ có quyền biết nó đã rời hệ thống bao nhiêu lần. Lỗi: REPORT_NOT_READY · REPORT_FAILED · NOT_FOUND · FORBIDDEN_ROLE.

---

## RoundSummaryReportsController

`/api/v1/reports/round-summary` · `RoundSummaryReportsController.cs` · 4 action · lớp 1: `ProgramManager`

RPT · Xuất bản tổng hợp mốc (FR-RPT-02) — `docs/api/rpt.md`.

Chỉ `ProgramManager`. Không có lớp 2 của `NFR-05`: bản tổng hợp là cái nhìn toàn mốc, PM không được phân công theo nhóm hay hội đồng — xem ghi chú của handler.

### `POST /api/v1/reports/round-summary`

*Action* `Start` · *Quyền* kế thừa lớp controller

FR-RPT-02 · Yêu cầu xuất bản tổng hợp mốc. Trả 202, client poll trạng thái.

Lỗi: VALIDATION_FAILED · NOT_FOUND · FORBIDDEN_ROLE.

### `GET /api/v1/reports/round-summary`

*Action* `List` · *Quyền* kế thừa lớp controller

FR-RPT-02 · Các lần xuất đã yêu cầu, mới nhất trước.

Lỗi: VALIDATION_FAILED · FORBIDDEN_ROLE.

### `GET /api/v1/reports/round-summary/{id:int}`

*Action* `Get` · *Quyền* kế thừa lớp controller

FR-RPT-02 · Trạng thái một lần xuất.

Lỗi: NOT_FOUND · FORBIDDEN_ROLE.

### `GET /api/v1/reports/round-summary/{id:int}/file`

*Action* `Download` · *Quyền* kế thừa lớp controller

FR-RPT-02 · Tải file đã xong. Mỗi lần tải ghi `AuditLogs` (`Export`).

Lỗi: REPORT_NOT_READY · REPORT_FAILED · NOT_FOUND · FORBIDDEN_ROLE.
