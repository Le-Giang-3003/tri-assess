# TriAssess — EVD — Quản lý minh chứng (8 FR) (digest)

| | |
| --- | --- |
| Nguồn | `../srs/16-fr-evd.md` |
| Phiên bản nguồn | — (tài liệu không ghi số phiên bản bên trong) |
| Đồng bộ với | `16-fr-evd.md` · sha256 `f68db22569971bc6de7d38f6bf1841e8c592b622d08477105d704c20347fad39` |

> **Bản tóm tắt tiếng Việt — KHÔNG phải căn cứ.** Nguồn tiếng Anh thắng khi lệch. Nguồn đổi một byte thì `check-sync.sh` báo đỏ và digest này phải viết lại.

Mọi minh chứng công cụ **phải tính trên MỘT bộ tài liệu cố định và MỘT commit cố định**; nếu nhóm còn đổi được, thì **AI, analytics và hội đồng có thể đang nhìn ba thứ khác nhau**.

| ID | Function | Actor | Ưu tiên | Yêu cầu và tiêu chí chấp nhận |
| --- | --- | --- | --- | --- |
| `FR-EVD-01` | Upload tài liệu có tag | LDR | **Must** | Upload một tài liệu kèm tag; **nền tảng cấp số phiên bản**.<br>• **Chỉ khi còn `Draft` và trước `LockAt`**.<br>• Lưu **SHA-256**, kích thước và kiểu; kiểu và kích thước theo `NFR-07` |
| `FR-EVD-02` | Liệt kê và lọc tài liệu | LDR, MEM, SUP, CNC | **Must** | Liệt kê tài liệu, lọc theo tag.<br>• **Không lọc:** mới nhất trước; **theo tag:** phiên bản cao nhất trước; có nhãn **Latest** và **Final**.<br>• **Thành viên hội đồng CHỈ thấy bộ đã `Sealed`** (`BR-24`) |
| `FR-EVD-03` | Tải tài liệu | LDR, MEM, SUP, CNC | **Must** | Tải về với **tên file do nền tảng sinh**.<br>• `{ProjectCode}_{Milestone}_{Tag}_v{N}.{ext}` |
| `FR-EVD-04` | Finalize bộ minh chứng | LDR | **Must** | Finalize bộ minh chứng.<br>• Khi còn `Draft` và trước `LockAt`; **liệt kê các phiên bản mới nhất**.<br>• **CHỈ khoá tài liệu**; **commit được chụp lúc niêm phong**.<br>• **Liệt kê tag tài liệu bắt buộc còn thiếu và CẢNH BÁO, nhưng KHÔNG chặn finalize** |
| `FR-EVD-05` | Niêm phong bộ minh chứng | SYS | **Must** | Niêm phong bộ minh chứng của **mọi nhóm đã có lịch** tại `LockAt`.<br>• Chạy **mỗi 5 phút**; **idempotent**.<br>• Bộ còn `Draft` hoặc **rỗng vẫn được niêm phong**, gắn **cờ auto-finalized**.<br>• Thiếu **ít nhất một tag bắt buộc** hoặc **không nộp gì** thì niêm phong ở trạng thái **incomplete**; **nhóm GIỮ NGUYÊN buổi của mình** và các nhận định về bộ nộp **nhận một quan sát Industry không đạt** từ luật dẫn xuất.<br>• **Chụp HEAD SHA của nhánh mặc định**; **kích hoạt analytics snapshot và hồ sơ minh chứng**.<br>• **GitHub lỗi KHÔNG chặn niêm phong**; **buổi đã huỷ thì bỏ qua** |
| `FR-EVD-06` | Quản lý tag tài liệu | ADM | **Must** | Quản lý tag tài liệu.<br>• **Chỉ vô hiệu hoá** |
| `FR-EVD-07` | Đăng ký repository GitHub | LDR | **Must** | Đăng ký repository GitHub.<br>• **Quyền truy cập xác minh qua GitHub App**; **một repository đang hoạt động mỗi nhóm** |
| `FR-EVD-08` | Bỏ finalize bộ minh chứng | LDR | **Must** | Bỏ finalize bộ minh chứng.<br>• Khi đang `Finalized` và trước `LockAt`; **xoá thời điểm finalize**; **có audit** |

## `UC-04` chi tiết — Minh chứng của nhóm và niêm phong

**Mục đích:** thu thập, đánh phiên bản và **niêm phong vĩnh viễn** tài liệu có tag của nhóm cùng commit được đánh giá, để **AI, analytics và hội đồng đều nhìn CÙNG MỘT bộ minh chứng cố định**.

**Trường dữ liệu:** tag tài liệu (ví dụ `Report1`, `DemoScript`), file, số phiên bản, SHA-256, kích thước, kiểu; thời điểm finalize; **SHA commit đã niêm phong**; **cờ incomplete**.

**Luật kiểm:** định dạng nhận `pdf` `docx` `pptx` `xlsx` `md` `zip`; **≤ 50 MB**; kiểu **kiểm bằng chữ ký file** (`NFR-07`). **Một tag mỗi lần upload**; **phiên bản = cao nhất + 1 theo từng tag** (`BR-17`).

**Luồng bình thường:** `Draft` → `Finalized` → `Sealed`. LDR **finalize và bỏ finalize bao nhiêu lần cũng được trước `LockAt`**; finalize **chỉ khoá tài liệu**. Tại `LockAt` bộ được niêm phong, **phiên bản mới nhất được chốt và HEAD commit được chụp** (`BR-18`). **Bộ đã niêm phong KHÔNG BAO GIỜ đổi** (`BR-19`).

**Luồng ngoại lệ:** thao tác sau `LockAt` **bị từ chối** (`MSG-EVD-01`). Thiếu tài liệu bắt buộc → **cảnh báo lúc finalize** (`MSG-EVD-03`) và **niêm phong incomplete tại `LockAt`**; **nhóm vẫn giữ buổi của mình**. **GitHub API lỗi khi đang niêm phong thì niêm phong VẪN hoàn tất** (`NFR-10`).

## `FR-EVD-07` chi tiết — Đăng ký repository

**Mục đích:** nối **đúng một repository đang hoạt động cho mỗi nhóm** qua **GitHub App**, thứ mà Analytics Engine và job niêm phong dùng.

**Luật kiểm:** quyền **phải xác minh qua GitHub App, KHÔNG phải personal access token**; **một repository hoạt động mỗi nhóm**. Sinh viên khai GitHub username **riêng** (`FR-USR-04`) để **commit quy được về từng cá nhân**.

**Luồng bình thường:** repository thành hoạt động và được **đồng bộ mỗi 6 giờ và khi được gọi** (`FR-ANL-01`).

**Luồng ngoại lệ:** GitHub App **không truy cập được** thì **đăng ký bị từ chối kèm lý do**; nhận định Industry phụ thuộc repository **thành `Unavailable` tới khi sửa xong** (`BR-34`).
