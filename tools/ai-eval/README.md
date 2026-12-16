# AI eval — đo độ đúng và độ ổn định của module AI

Gọi API như GVHD thật trên dữ liệu **seed giả** (không ghi DB, chỉ đọc SQL để tìm id bộ minh chứng), mỗi nhóm
chạy `EVAL_RUNS` lần (mặc định 3, `forceRerun`), rồi chấm theo `labels.json`.

## Chạy

1. DB **trống** riêng cho việc đo, API chạy với DB đó, rồi seed chế độ thực hành (nhóm A, B, D niêm phong, C còn Draft):
   ```powershell
   $env:SEED_API='http://localhost:5099/api/v1'; $env:SEED_DB='triassess-ai-eval'
   node tools/seed/seed.mjs --practice
   ```
2. Cần `Ai:ApiKey` trong `appsettings.Development.json`. Nếu nhà cung cấp từ chối `Ai:MaxTokensPerRun` mặc định (64000),
   hạ nó bằng biến môi trường `Ai__MaxTokensPerRun` khi chạy API — xem `baseline-2026-12-16.md`.
3. ```powershell
   $env:EVAL_API='http://localhost:5099/api/v1'; $env:EVAL_DB='triassess-ai-eval'
   node tools/ai-eval/eval.mjs
   ```
   Biến khác: `EVAL_SQL_SERVER`, `EVAL_RUNS`, `EVAL_OUT` (mặc định `tools/ai-eval/out/`, đã `.gitignore`).
   Mỗi lần chạy tốn token thật: 3 nhóm x 3 lần = 9 run. Stdout chỉ in thống kê, không in khoá.

## Nhãn (`labels.json`) — đọc kỹ trước khi tin con số

Nhãn dẫn xuất từ **nội dung seed**, không từ đầu ra của AI. Seed không có use case khai ảo, không nối repository và tài
liệu chỉ vài dòng, nên chỉ có hai loại nhãn đáng tin:

- `exact`: đáp án tính được từ seed (B2 = 20 use case cỡ trung bình; C1b = báo cáo tiếng Anh).
- `abstain`: không có bằng chứng nên đúng nhất là không kết luận; Pass / yes / số > 0 bị đếm là kết luận không căn cứ.

**Không đo được** với seed hiện tại: AI có phát hiện use case khai ảo không, và có nhận ra code khớp use case không.
Muốn đo thì seed phải thêm (đề xuất, chưa làm): (1) một nhóm có repository thật hoặc dòng `RepoCommitFiles` đặt sẵn, trong đó
biết chính xác use case nào có file tương ứng; (2) một nhóm khai use case mà repo không có dấu vết; (3) tài liệu SRS/SDD
đủ dài, một bản cố tình lệch với code.

## Báo cáo

Bảng theo nhận định (không kết luận / dương tính / âm tính / đúng nhãn / sai nhãn / ổn định giữa các lần), tỉ lệ minh chứng
AI trả về có tồn tại trong thứ đã gửi (heuristic), run `Failed` kèm lý do, và token. `out/raw.json` giữ kết quả từng run.
