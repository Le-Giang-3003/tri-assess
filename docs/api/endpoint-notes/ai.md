# Ghi chú endpoint — AI · Kiểm tra bằng mô hình ngôn ngữ

> **File này được SINH RA — đừng sửa tay.** Nguồn là XML doc comment của từng action trong
> `backend/src/TriAssess.Api/Controllers/`. Sửa comment trong code rồi sinh lại:
>
> ```powershell
> node docs/api/build-endpoint-notes.mjs
> ```

**1 controller class · 10 action.** Mục lục cả 221 action: [`endpoint-notes.md`](../endpoint-notes.md). Hợp đồng HTTP đầy đủ của module này — request body, response body, mã lỗi, TypeScript interface — ở [`docs/api/ai.md`](../ai.md), và **nó đúng khi hai bên lệch**.

| Controller | Route gốc | Action |
| --- | --- | ---: |
| [`AiRunsController`](#airunscontroller) | `/api/v1` | 10 |

---

## AiRunsController

`/api/v1` · `AiRunsController.cs` · 10 action · lớp 1: `đã đăng nhập`

AI · AI Assessment — tư vấn, chạy trên bộ minh chứng đã niêm phong, mọi nhận xét do người chốt (`docs/api/ai.md`, FR-AI-01…05).

**Hai nhóm người dùng chịu hai luật khác nhau**, và đó là cốt lõi của mô hình blind-then-reveal: GVHD đọc kết quả ngay sau khi chạy (trụ Internal của họ đã đóng ở niêm phong — BR-40), còn thành viên hội đồng chỉ thấy `status` tới khi lượt khoá đánh giá (BR-31). Phép kiểm đó sống ở `AiAccess`, không ở controller.

`FR-AI-02` và `FR-AI-03` phần thực thi **không có endpoint**: chúng chạy trong `AiRunService` ở hàng đợi nền. Ở đây chỉ có đường kích hoạt và các đường đọc.

**Một lần chạy lỗi KHÔNG phải lỗi HTTP.** Run về `Failed` kèm lý do, quan sát Industry thành *thiếu bằng chứng*, và nhận định vẫn được đối chiếu bằng các nguồn còn lại (BR-34, MSG-AI-01). Vì vậy không endpoint nào ở đây trả `503`.

### `POST /api/v1/submissions/{id:int}/ai-runs`

*Action* `TriggerRun` · *Quyền* `Lecturer`

FR-AI-01 · Kích hoạt một lần chạy AI trên bộ minh chứng đã niêm phong.

GVHD của nhóm hoặc thành viên hội đồng của lượt. Trả `202` và chạy nền — một lời gọi LLM mất hàng chục giây tới vài phút. Một lần chạy `Succeeded` cùng model và cùng phiên bản prompt được DÙNG LẠI (`reused = true`) trừ khi gửi `forceRerun`. Lỗi: AI_DISABLED_FOR_TERM · AI_PROVIDER_NOT_CONFIGURED · AI_SUBMISSION_NOT_SEALED · AI_RUN_IN_PROGRESS · AI_BUDGET_EXCEEDED · AI_NO_CHECKS_IN_FRAMEWORK · NOT_FOUND · FORBIDDEN_ROLE.

### `GET /api/v1/submissions/{id:int}/ai-runs`

*Action* `ListRuns` · *Quyền* `Lecturer`

FR-AI-01 · Các lần chạy của một bộ minh chứng, mới nhất trước.

Thành viên hội đồng ĐƯỢC đọc danh sách này trước khi khoá đánh giá: nó chỉ mang trạng thái, không mang kết quả nào (BR-31), và họ cần biết kết quả đã sẵn sàng chưa khi buổi bắt đầu. Lỗi: NOT_FOUND · FORBIDDEN_ROLE.

### `GET /api/v1/ai-runs/{id:int}`

*Action* `GetRun` · *Quyền* `Lecturer`

FR-AI-01 · Trạng thái của một lần chạy.

Đường mà frontend poll sau khi nhận `202`. Lỗi: NOT_FOUND · FORBIDDEN_ROLE.

### `GET /api/v1/ai-runs/{id:int}/claim-results`

*Action* `GetClaimResults` · *Quyền* `Lecturer`

FR-AI-02 · Kết quả nhận định của một lần chạy, kèm lý do, độ tự tin và vị trí minh chứng.

**Bị BR-31 che**: thành viên hội đồng nhận `403 FORBIDDEN_BEFORE_JUDGMENT_LOCK` tới khi lượt của nhóm khoá đánh giá. GVHD đọc được ngay. Mỗi dòng mang nhãn `isAiGenerated` (NFR-15). Lỗi: NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_BEFORE_JUDGMENT_LOCK.

### `GET /api/v1/ai-runs/{id:int}/process`

*Action* `GetProcess` · *Quyền* `Lecturer`

FR-AI-05 · "AI đã làm gì": dữ liệu đã gửi, kiểm được hỏi hoặc bị bỏ, và kết luận code từng use case.

Bị BR-31 che giống endpoint kết quả nhận định: nó tiết lộ kết luận của AI về từng use case. Chỉ trả mã và cờ, không trả nội dung tài liệu hay đường dẫn code. Lỗi: NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_BEFORE_JUDGMENT_LOCK.

### `GET /api/v1/ai-runs/{id:int}/findings`

*Action* `GetFindings` · *Quyền* `Lecturer`

FR-AI-03 · Nhận xét của một lần chạy, nặng trước.

Bị BR-31 che giống endpoint kết quả nhận định. Lỗi: NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_BEFORE_JUDGMENT_LOCK.

### `POST /api/v1/ai-findings/{id:int}/confirm`

*Action* `ConfirmFinding` · *Quyền* `Lecturer`

FR-AI-04 · Xác nhận một nhận xét của AI.

**Đây là vòng người-chốt mà cả mô hình AI đứng trên**: tỉ lệ nhận xét được xác nhận trên tổng số đã xét là số đo độ chính xác của NFR-22. Một lần đã xét thì không xét lại. Lỗi: AI_FINDING_ALREADY_REVIEWED · NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_BEFORE_JUDGMENT_LOCK.

### `POST /api/v1/ai-findings/{id:int}/dismiss`

*Action* `DismissFinding` · *Quyền* `Lecturer`

FR-AI-04 · Bỏ qua một nhận xét của AI.

Ghi chú KHÔNG bắt buộc, khác với việc từ chối một trả lời (FR-TRI-12): bỏ qua một nhận xét tư vấn không hạ kết luận của ai, nên bắt ghi chú mỗi lần sẽ làm người dùng bỏ hẳn việc xét và NFR-22 mất dữ liệu. Lỗi: AI_FINDING_ALREADY_REVIEWED · NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_BEFORE_JUDGMENT_LOCK.

### `GET /api/v1/terms/{id:int}/ai-settings`

*Action* `GetTermAiSettings` · *Quyền* `Admin`

FR-AI-05 · Cấu hình AI của một kỳ, kèm danh sách dữ liệu được gửi.

Chỉ `Admin`: bật AI là quyết định về việc gửi dữ liệu ra một dịch vụ ngoài, không phải một tham số học vụ — FR-AI-05 cột Actor ghi `ADM`. Lỗi: NOT_FOUND · FORBIDDEN_ROLE.

### `PUT /api/v1/terms/{id:int}/ai-settings`

*Action* `UpdateTermAiSettings` · *Quyền* `Admin`

FR-AI-05 · Bật hoặc tắt AI cho một kỳ.

Tắt AI KHÔNG xoá gì: các lần chạy đã có vẫn đọc được vì chúng là bằng chứng của một đợt chấm đã xảy ra. Hệ quả là quan sát Industry do AI cung cấp thành *thiếu bằng chứng* ở những lần tính sau (BR-34). Lỗi: VALIDATION_FAILED · NOT_FOUND · FORBIDDEN_ROLE.
