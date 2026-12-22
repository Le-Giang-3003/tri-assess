# TriAssess — AI — Đánh giá bằng AI (5 FR) (digest)

| | |
| --- | --- |
| Nguồn | `../srs/18-fr-ai.md` |
| Phiên bản nguồn | — (tài liệu không ghi số phiên bản bên trong) |
| Đồng bộ với | `18-fr-ai.md` · sha256 `e87670951d6d958255f5f56ee338604e3e4c57b0c867d49824df0b42d55426a8` |

> **Bản tóm tắt tiếng Việt — KHÔNG phải căn cứ.** Nguồn tiếng Anh thắng khi lệch. Nguồn đổi một byte thì `check-sync.sh` báo đỏ và digest này phải viết lại.

**AI chỉ có vai trò tư vấn:** chạy **khi được yêu cầu**, trên **minh chứng đã niêm phong**, và **mọi phát hiện đều do con người xác nhận hoặc bác bỏ**.

| ID | Function | Actor | Ưu tiên | Yêu cầu và tiêu chí chấp nhận |
| --- | --- | --- | --- | --- |
| `FR-AI-01` | Kích hoạt một lượt chạy AI | SUP, CNC | **Must** | Kích hoạt lượt chạy AI trên bộ minh chứng đã niêm phong.<br>• **Chỉ khi AI đang bật cho kỳ đó**.<br>• **Lượt `Succeeded` có cùng bộ nộp, cùng model và cùng phiên bản prompt thì được DÙNG LẠI** trừ khi ép chạy lại; **lượt chạy là bất đồng bộ, trạng thái nhìn thấy được**.<br>• **Thành viên hội đồng kích hoạt được bất cứ lúc nào sau niêm phong NHƯNG không đọc được kết quả nhận định và phát hiện của chính nhóm mình đang xét tới khi đánh giá bị khoá** (`BR-31`); **họ chỉ thấy TRẠNG THÁI lượt chạy**.<br>• **GVHD KHÔNG bị giới hạn kiểu đó, vì trụ Internal đã bị khoá ngay lúc niêm phong** (`BR-40`) |
| `FR-AI-02` | Chạy các phép kiểm AI | SYS | **Must** | Chạy các phép kiểm AI đã ánh xạ trong khung và lưu **một kết quả cho mỗi nhận định** kèm **giá trị, độ tin cậy, lý giải và ÍT NHẤT MỘT vị trí minh chứng**.<br>• **Sáu phép kiểm:** số use case và số transaction trong SRS · use case ↔ code · SRS ↔ sản phẩm · SDD ↔ code · ngôn ngữ của báo cáo · tính xác thực của báo cáo kiểm thử.<br>• **Đầu ra PHẢI khớp JSON schema; không khớp thì lượt chạy là `Failed`** |
| `FR-AI-03` | Báo phát hiện của AI | SYS | **Must** | Báo các phát hiện (lệch giữa tài liệu và code, rủi ro, khuyến nghị) **nối với nhận định**.<br>• Mỗi phát hiện có **loại, mức nghiêm trọng và minh chứng** |
| `FR-AI-04` | Xác nhận hoặc bác phát hiện | SUP; CNC sau khi khoá | **Must** | Xác nhận hoặc bác một phát hiện.<br>• **Ghi lại ai và khi nào**; **dùng để đo precision** (`NFR-22`).<br>• **Thành viên hội đồng CHỈ xác nhận/bác được SAU khi đánh giá của buổi nhóm đó đã khoá**; trước đó **request bị từ chối** (`BR-31`) |
| `FR-AI-05` | Bật/tắt AI theo kỳ | ADM | **Must** | Bật hoặc tắt AI theo từng kỳ và **hiện rõ dữ liệu nào được gửi tới nhà cung cấp**.<br>• **Mặc định BẬT**; khi tắt, quan sát Industry kiểu AI là **`Unavailable`, KHÔNG phải một thất bại** (`BR-34`).<br>• **Email và mã sinh viên bị loại khỏi prompt** |

## `UC-06` chi tiết — Chạy kiểm AI

**Mục đích:** kiểm **nhất quán giữa tài liệu và code** (ví dụ: các use case của SRS **có thật sự tồn tại trong code không**) và cung cấp **phần AI của trụ Industry**.

**Trường dữ liệu:** trạng thái lượt chạy, tên model, phiên bản prompt, tokens và chi phí ước tính; **theo từng nhận định:** giá trị, độ tin cậy, lý giải, vị trí minh chứng, **nhãn "AI-generated"**; phát hiện kèm loại, mức nghiêm trọng, minh chứng và trạng thái (`Open` · `Confirmed` · `Dismissed`).

**Luật kiểm:** **chỉ trên minh chứng `Sealed`** (`BR-14`) và **chỉ khi AI đang bật cho kỳ**. **Response phải khớp JSON schema, không thì lượt chạy `Failed`.** **Email và mã sinh viên bị bóc khỏi prompt** (`NFR-26`). **Vượt ngân sách của mốc thì chặn lượt chạy mới** (`NFR-27`).

**Luồng bình thường:** `Queued` → `Running` → `Succeeded` hoặc `Failed`. **AI đánh giá tài liệu và sản phẩm, KHÔNG BAO GIỜ đánh giá từng sinh viên** (`BR-22`). **Cấu trúc code được trích TẤT ĐỊNH trước, và model chỉ đối chiếu tài liệu với danh sách đó.** **Mọi phát hiện đều cần người xác nhận hoặc bác** (`FR-AI-04`).

**Luồng ngoại lệ:** AI tắt, hoặc nhà cung cấp lỗi hay quá hạn → **quan sát AI là `Unavailable`**; nhận định **vẫn tam giác hoá với các nguồn còn lại** và hiện là **"Insufficient evidence"** nếu thiếu một nguồn bắt buộc, **KHÔNG phạt nhóm** (`BR-34`, `MSG-AI-01`).
