# Nối module AI với một nhà cung cấp LLM thật — hướng dẫn thực hiện

> **Trạng thái code tính tới 2026-12-12.** Client đã đầy đủ (header, parse, timeout, không ném),
> 9 endpoint và FE `AiPanel` đã có, và từ đợt này có **hai** hiện thực chọn bằng config. Vì vậy
> việc còn lại **không phải viết client**, mà là: (A) chọn nhà cung cấp + khai khoá + sửa vài tham
> số cho khớp model thật, (B) ✅ đã làm — AI đọc được nội dung tài liệu, và (C) hai việc siết độ
> tin cậy.
>
> Căn cứ: `FR-AI-01`…`05` (`docs/srs/2x-fr-ai.md`), `BR-34`, `NFR-08`, `NFR-10`, `NFR-26`, `NFR-27`,
> `docs/api/ai.md`.

---

## A. Nối khoá — 20 phút, không sửa code

### A.0 Chọn nhà cung cấp

`Ai:Provider` nhận đúng **hai** giá trị, và nó quyết định hiện thực nào được nối vào DI
(`DependencyInjection.cs`). Đọc **một lần lúc khởi động**, nên đổi nó cần khởi động lại API.
Bỏ trống là `Claude`; giá trị khác hai giá trị này thì API **báo lỗi và không khởi động**.

| `Ai:Provider` | Hiện thực | `Ai:BaseUrl` mặc định | Xác thực |
| --- | --- | --- | --- |
| `Claude` *(mặc định)* | `ClaudeAiAssessmentClient` | `https://api.anthropic.com/` | `x-api-key` |
| `OpenAiCompatible` | `OpenAiCompatibleAiAssessmentClient` | `https://openrouter.ai/api/v1/` | `Authorization: Bearer` |

**`OpenAiCompatible` là tên một GIAO THỨC, không phải tên một nhà cung cấp.** OpenRouter, Groq,
DeepSeek, Together, endpoint tương thích OpenAI của Google và cả Ollama chạy ở máy đều nói
`chat/completions` và khác nhau đúng ở `Ai:BaseUrl`:

```jsonc
"BaseUrl": "https://api.groq.com/openai/v1/"   // Groq
"BaseUrl": "https://api.deepseek.com/v1/"      // DeepSeek
"BaseUrl": "http://localhost:11434/v1/"        // Ollama ở máy — ApiKey điền gì cũng được
```

Lỗi 429/502/503/504 được thử lại theo `Ai:MaxRetries` cho **cả hai** nhà cung cấp. Đừng khai `Ai:BaseUrl` trong
`appsettings.json` dùng chung: nó đè địa chỉ mặc định của cả hai.

Vì vậy thêm một nhà cung cấp mới cùng giao thức **không cần viết code**, và `AiProviders` cố tình
chỉ có hai hằng số.

Hai thứ **dùng chung cho cả hai nhà cung cấp**, và đó là chủ đích: `AiPromptTexts` (câu hỏi) và
`AiResponseParser` (cách đọc câu trả lời). Nếu mỗi client tự dựng prompt hay tự phân tích thì hai
lần chạy không còn so sánh được với nhau, trong khi `AiAssessmentRun.IsReusableFor` giả định là so
sánh được.

### A.1 Khai khoá ở file của riêng mình

`backend/src/TriAssess.Api/appsettings.Development.json` (đã `.gitignore`), thêm/sửa section `Ai`.

**Dùng Claude:**

```jsonc
"Ai": {
  "ApiKey": "sk-ant-...",          // KHÔNG commit (NFR-08)
  "MaxTokensPerRun": 8000,         // xem A.2
  "RequestTimeoutSeconds": 180,    // xem A.2
  "InputCostPerMillionTokensUsd": 2,
  "OutputCostPerMillionTokensUsd": 10
}
```

**Dùng OpenRouter (hoặc bất kỳ dịch vụ nào cùng giao thức):**

```jsonc
"Ai": {
  "Provider": "OpenAiCompatible",
  "Model": "<id-model-lay-tu-openrouter>",   // BẮT BUỘC đổi — xem bên dưới
  "ApiKey": "sk-or-v1-...",
  "MaxTokensPerRun": 8000,
  "RequestTimeoutSeconds": 180,
  "InputCostPerMillionTokensUsd": 0,
  "OutputCostPerMillionTokensUsd": 0
}
```

**Đổi `Provider` thì BẮT BUỘC đổi `Model` theo** — tên model của hai bên không giao nhau, và một
tên model sai cho **đúng cùng mã `400`** với hết credit, nên nhìn mã lỗi không đoán được. Danh sách
model miễn phí của OpenRouter đổi theo tháng: xem <https://openrouter.ai/models> và lọc *Free*;
model miễn phí có hậu tố `:free` ở cuối id. Model free có hạn mức số lượt/ngày và hay quá tải — khi
đó nhà cung cấp trả `200` kèm một đối tượng `error`, và client xử lý đúng trường hợp đó thành
*thiếu bằng chứng* (`BR-34`) chứ không phải một lần chạy thành công rỗng.

**Lý do thật của mọi mã lỗi nằm ở LOG của API, không ở response** — response của FR-AI-01 cố tình
không mang nội dung nhà cung cấp trả về, vì nó có thể chứa lại phần prompt đã gửi. Gặp `400` thì
đọc log, đừng đoán.

Khoá được đọc qua `IConfiguration` ở client (không qua `AiOptions`), nên cũng có thể đặt bằng biến
môi trường `Ai__ApiKey` nếu không muốn ghi ra file.

**Kiểm nhanh**: khởi động API, gọi `POST /api/v1/submissions/{id}/ai-runs`. Còn trả
`409 AI_PROVIDER_NOT_CONFIGURED` nghĩa là khoá chưa được đọc (sai tên file, sai thứ tự section, hoặc
đang chạy môi trường không phải `Development`).

### A.2 Ba tham số phải sửa cho khớp model thật

| Khoá | Đang là | Nên là | Vì sao |
| --- | --- | --- | --- |
| `MaxTokensPerRun` | `64000` | `8000` | Đây là `max_tokens` của **một lời gọi** (`AiRunService` → `AiPromptBuilder` → `Math.Min(..., MaxTokensPerRun)`), tức chặn trên **đầu ra**. Đầu ra của FR-AI-02 là một JSON vài chục dòng; 64 000 chỉ làm lời gọi dài hơn và dễ đụng timeout. Khuyến nghị của Anthropic cho lời gọi **không streaming** là giữ `max_tokens` quanh ~16k — client này không streaming. |
| `RequestTimeoutSeconds` | `120` | `180` | `claude-sonnet-5-5` **bật thinking (adaptive) theo mặc định**, nên một lần gọi với hồ sơ lớn có thể vượt 120 giây và `NFR-10` sẽ cắt thành `Failed`. |
| `…CostPerMillionTokensUsd` | `3` / `15` | `2` / `10` | Giá công bố hiện tại của `claude-sonnet-5-5` là $2 / $10 mỗi triệu token. Giá trị cũ là giá của model cũ; nó chỉ ảnh hưởng con số **chi phí ước tính** hiện cho người vận hành (không chặn gì), nhưng để sai thì bảng chi phí lệch ~50%. |

Ba dòng trong bảng trên nói về Claude; với một model miễn phí thì hai dòng giá đặt `0`, còn
`MaxTokensPerRun` và `RequestTimeoutSeconds` vẫn giữ nguyên lý do (model nhỏ đôi khi chậm hơn vì
hàng đợi của bên miễn phí, không phải vì nó nghĩ lâu).

`Model` mặc định là `claude-sonnet-5-5` — đúng ID, đang phục vụ, 1M context. Lưu ý: **đổi `Model`
làm mọi run cũ không dùng lại được** (`AiAssessmentRun.IsReusableFor`), nên đừng đổi giữa kỳ test.
`RoundTokenBudget = 2 000 000` là hạn mức `NFR-27` cho **một mốc**; với giá trên, một mốc chạm trần
tốn khoảng $4 đầu vào — đặt thấp hơn (ví dụ `200000`) khi test bằng khoá của người khác.

### A.3 Bốn điều kiện để một lần chạy đi được đến hết

`TriggerAiRunCommand` + `AiAccess` chặn theo thứ tự này; thiếu cái nào cũng không phải lỗi cấu hình AI:

1. **AI bật cho kỳ** — Admin gọi `PUT /api/v1/terms/{id}/ai-settings`; thiếu → `AI_DISABLED_FOR_TERM`.
2. **Bộ minh chứng đã niêm phong** (`Sealed`, `BR-14`); thiếu → `SUBMISSION_NOT_SEALED`. Niêm phong
   do job 5 phút của `FR-EVD-05` làm sau `LockAt`.
3. **Khung của mốc đã `Published` và có nguồn `ai.*`** — `AiPromptBuilder` chỉ lấy `ClaimSources` có
   `CheckKey` bắt đầu bằng `ai.`. Ba khung seed đứng ở `Draft`, nên **PM phải publish** trước
   (`docs/api/fwk.md`). Sáu khoá đang được seed dùng: `ai.usecase_code_found` (A3/TC1),
   `ai.usecase_transaction_count`, `ai.report_language_english` (C1b), `ai.srs_product_match` (TC3),
   `ai.sdd_code_match` (TC4), `ai.test_report_credibility` (TC5).
4. **Người gọi là `Lecturer`** có phân công với nhóm (GVHD hoặc thành viên hội đồng) — `NFR-05` lớp 2.

Chạy: `POST /submissions/{id}/ai-runs` trả run ở `Queued`, job nền chạy tiếp; theo dõi bằng
`GET /ai-runs/{id}` tới khi `Succeeded` / `Failed`, rồi `GET /ai-runs/{id}/claim-results` và
`/findings`. Hội đồng **chỉ thấy `status`** tới khi khoá đánh giá (`BR-31`) — đó là thiết kế, không
phải lỗi phân quyền.

---

## B. ✅ Đã làm 2026-12-12 — AI nay đọc được nội dung tài liệu

Trước đợt này `AiPromptBuilder.ReadDocumentsAsync` trả `Excerpt: null` cho mọi tài liệu nên model
chỉ nhận **tên file**: bốn khoá `ai.srs_product_match`, `ai.sdd_code_match`,
`ai.test_report_credibility`, `ai.report_language_english` không bao giờ có căn cứ. Nay prompt mang
nội dung thật, nên nối khoá API mới thay đổi được kết quả.

Những gì đã thêm:

| Chỗ | Việc |
| --- | --- |
| `Application/Common/Abstractions/IDocumentTextExtractor.cs` | Hợp đồng mới: trả văn bản **thô**, và **không bao giờ ném** — file mất / hỏng / định dạng lạ đều là `null`, để `BR-34` xử lý thành *thiếu bằng chứng* thay vì làm cả lần chạy `Failed` |
| `Infrastructure/Ai/DocumentTextExtractor.cs` | Đọc qua `IArtifactStore.OpenAsync`: `.docx` bằng `DocumentFormat.OpenXml` (đi theo từng `Paragraph`, không dùng `Body.InnerText` vì nó dán mọi đoạn thành một dòng), `.pdf` bằng `UglyToad.PdfPig`, `.md` đọc thẳng; gộp khoảng trắng để không trả tiền token cho tab và dấu cách của bảng |
| `AiOptions.MaxDocumentChars` · `MaxTotalDocumentChars` | Hai trần 40 000 / 160 000 ký tự, cắt **ngay trong lúc đọc**. Khai mặc định ở `appsettings.json`, giải thích ở `appsettings.Example.json` |
| `AiPromptBuilder` | Trích → `Scrub(excerpt)` → đưa vào prompt. Thứ tự đó là `NFR-26`: thân tài liệu chứa nhiều email và mã sinh viên hơn cả tên file |
| 2 file test mới | `DocumentTextExtractorTests` (dựng `.docx` thật trong bộ nhớ; file hỏng, file mất, định dạng không đọc được, cắt độ dài, và ranh giới "lớp này KHÔNG lọc") · `AiPromptDocumentTests` (lọc sau khi trích, hai trần, tài liệu liên kết ngoài, chỉ bản mới nhất mỗi tag) |

Hợp đồng HTTP **không đổi**, nên `docs/api/ai.md` giữ nguyên phiên bản.

**Ba giới hạn còn lại** — ghi thành mục `B10` ở `docs/plans/be-open-issues.md`: `.pptx` / `.xlsx` /
`.zip` vẫn không trích được; chỉ **phần đầu** tài liệu được gửi (một yêu cầu ở trang 80 của Report 3
không đến tay model); và `UglyToad.PdfPig` phải ghim bản prerelease `1.7.0-custom-5` vì nhà phát
hành không công bố bản stable nào trên NuGet.

---

## C. Hai việc siết độ tin cậy (làm sau, khi A và B đã chạy)

| Việc | Hiện tại | Nên thành |
| --- | --- | --- |
| Ép JSON | Prompt yêu cầu "chỉ JSON", rồi `ExtractJson` cắt từ `{` đầu tới `}` cuối. Chạy được, nhưng một câu dẫn nhập có dấu `{` là một run `Failed`. | Dùng **structured outputs**: `output_config.format` với JSON schema của FR-AI-02. Khi đó nhà cung cấp bảo đảm hình dạng, và `ExtractJson` thành đường dự phòng. |
| `stop_reason` | Không đọc. | Kiểm trước khi parse: `max_tokens` → lý do "kết quả bị cắt" (rõ hơn "không khớp schema"); `refusal` → lý do riêng. Cả hai vẫn phải thành `Failure` có lý do đọc được, không phải exception. |

Hai thứ **không cần sửa**: header `anthropic-version: 2023-06-01` vẫn là bản baseline hợp lệ, và
việc client dùng `HttpClient` thay vì SDK là lựa chọn có chủ ý (`IAiAssessmentClient` đã tách để
test không gọi mạng) — đừng đổi sang SDK chỉ để "cho đúng chuẩn".

---

## Nhắc về tiền và về khoá

- Mỗi lần chạy tiêu token **thật** trên tài khoản của người cho khoá, **kể cả run `Failed`**
  (`NFR-27` cộng dồn cả run lỗi, đúng như thực tế bị tính phí). Hạ `RoundTokenBudget` khi test.
- Khoá là bí mật của người khác: chỉ ở `appsettings.Development.json` hoặc biến môi trường. Trước
  commit đầu tiên chạy lại phép kiểm ở `AGENTS.md` §0.3.
- `AiAssessmentResult.Failure` đi thẳng vào response API, nên **không bao giờ** nhét nội dung
  response của nhà cung cấp hay prompt vào lý do lỗi — client hiện đang làm đúng, giữ nguyên.
