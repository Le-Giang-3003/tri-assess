# TriAssess — 19 thông báo ứng dụng (MSG-*) (digest)

| | |
| --- | --- |
| Nguồn | `../srs/33-messages.md` |
| Phiên bản nguồn | — (tài liệu không ghi số phiên bản bên trong) |
| Đồng bộ với | `33-messages.md` · sha256 `64e646f8202b55063aa885f79fe68cfe17d01c52b2d9f8991932a6728d27dee0` |

> **Bản tóm tắt tiếng Việt — KHÔNG phải căn cứ.** Nguồn tiếng Anh thắng khi lệch. Nguồn đổi một byte thì `check-sync.sh` báo đỏ và digest này phải viết lại.

| # | Mã | Kiểu | Bối cảnh | Nội dung |
| --- | --- | --- | --- | --- |
| 1 | `MSG-AUTH-01` | Inline (Error) | Email chưa được cấp quyền | *Account has not been granted access.* |
| 2 | `MSG-AUTH-02` | Inline (Error) | Sai email hoặc mật khẩu | *Email or password is incorrect.* |
| 3 | `MSG-AUTH-03` | Inline (Error) | Tài khoản bị khoá tạm | *Too many failed attempts. Please try again in 15 minutes.* |
| 4 | `MSG-USR-01` | **Modal** | Chưa xác nhận thông báo | *Please acknowledge the data-processing notice to continue.* |
| 5 | `MSG-USR-02` | Toast (Error) | Admin hoạt động **cuối cùng** | *At least one active Administrator must remain.* |
| 6 | `MSG-ACD-01` | Toast (Error) | Nhân bản vào kỳ **đã có mốc** | *The target term already has milestones. Choose a term without milestones.* |
| 7 | `MSG-SCH-01` | Toast (Error) | Đăng ký slot nhóm **sai số lượng** | *You must select exactly the required number of slots for the team.* |
| 8 | `MSG-EVD-01` | Toast (Error) | Thao tác **sau `LockAt`** | *Action denied. The submission has passed LockAt and is sealed.* |
| 9 | `MSG-EVD-02` | Toast (Error) | File không hợp lệ | *Upload failed: only pdf, docx, pptx, xlsx, md and zip files up to 50 MB are supported.* |
| 10 | `MSG-EVD-03` | Inline (**Warning**) | Thiếu tài liệu bắt buộc lúc finalize | *Some required documents are missing. The evidence set will be sealed as incomplete if they are not uploaded before LockAt.* |
| 11 | `MSG-REG-01` | Toast (Error) | **Quá hạn baseline** | *The baseline deadline has passed. Please justify changes through action items.* |
| 12 | `MSG-OBS-01` | **Alert** (Warning) | Demo SHA **lệch** commit đã niêm phong | *Warning: the demo SHA does not match the sealed repository commit.* |
| 13 | `MSG-OBS-02` | Toast (Warning) | Dòng biên bản bị thành viên khác sửa | *This line was changed by another member. The latest content has been loaded.* |
| 14 | `MSG-TRI-01` | Inline (Warning) | Còn nhận định `Pending` / `Conflict` | *Cannot submit for approval while mandatory claims are Pending or in Conflict.* |
| 15 | `MSG-TRI-02` | Inline (Error) | Chọn kết luận **tốt hơn gợi ý** | *Invalid outcome. You cannot select an outcome better than the suggested ceiling.* |
| 16 | `MSG-TRI-03` | Inline (Error) | Chọn kết luận **xấu hơn mà không ghi chú** | *You must provide a justification note when selecting an outcome worse than suggested.* |
| 17 | `MSG-TRI-04` | Inline (Error) | Chưa được phép chấm điểm | *Scoring is available only at defense milestones after the judgments are locked.* |
| 18 | `MSG-TRI-05` | Inline (Warning) | Ma trận điểm **chưa đủ** | *Cannot submit for approval: every council member must score every component.* |
| 19 | `MSG-AI-01` | Toast (Warning) | AI tắt hoặc lỗi | *AI is disabled or the run failed. Triangulation continues with the remaining sources.* |
