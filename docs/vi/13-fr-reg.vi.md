# TriAssess — REG — Phạm vi và truy vết (10 FR) (digest)

| | |
| --- | --- |
| Nguồn | `../srs/13-fr-reg.md` |
| Phiên bản nguồn | — (tài liệu không ghi số phiên bản bên trong) |
| Đồng bộ với | `13-fr-reg.md` · sha256 `51aeb7499d6f33f0117d657135bcfaecdde177b1694dae9be111d2d0b4fd5bb8` |

> **Bản tóm tắt tiếng Việt — KHÔNG phải căn cứ.** Nguồn tiếng Anh thắng khi lệch. Nguồn đổi một byte thì `check-sync.sh` báo đỏ và digest này phải viết lại.

Đánh giá đi theo chuỗi **feature → use case → thiết kế → test case → demo script**. **Không có module này thì nền tảng không biết nhóm đã hứa gì** để so với thứ đã làm ra.

| ID | Function | Actor | Ưu tiên | Yêu cầu và tiêu chí chấp nhận |
| --- | --- | --- | --- | --- |
| `FR-REG-01` | Nạp phiên bản đăng ký 1.0 | PM, SUP | **Must** | Upload **file** phiếu đăng ký bản 1.0.<br>• **Tạo thẳng ở trạng thái `Approved`; KHÔNG BAO GIỜ sửa được** (`BR-25`).<br>• **Không bắt khai danh sách feature**; LDR khai ở bản sau (`FR-REG-02`) |
| `FR-REG-02` | Tạo phiên bản và Record of Changes | LDR | **Must** | Tạo bản mới từ bản mới nhất, sửa feature, viết Record of Changes.<br>• Feature **được chép từ bản trước**.<br>• Mỗi dòng thay đổi là `Added`, `Modified` hoặc `Deleted` và **nối với một action item của Review 1** hoặc **nêu lý do khác**.<br>• **Bị chặn ngay khi đã có baseline** |
| `FR-REG-03` | Nộp phiên bản đăng ký | LDR | **Must** | Nộp một bản cho GVHD.<br>• **File đính kèm là BẮT BUỘC**; lưu **SHA-256** của nó.<br>• Bản đó **có ít nhất một feature** |
| `FR-REG-04` | Duyệt hoặc trả lại phiên bản | SUP | **Must** | Duyệt hoặc trả lại một bản đã nộp.<br>• **Trả lại bắt buộc có nhận xét** |
| `FR-REG-05` | Đánh dấu baseline | SUP | **Must** | Đánh dấu một bản đã duyệt làm baseline.<br>• Bản đó **có ít nhất một feature**.<br>• **Chỉ trước hạn baseline của kỳ**; **một baseline mỗi nhóm**; **nhóm được thông báo** |
| `FR-REG-06` | Quản lý use case register | LDR | **Must** | Quản lý use case register (mã, tên, feature, có đăng ký trong Report 3 không, số transaction, trạng thái).<br>• **Đã có baseline thì feature phải thuộc về baseline đó**.<br>• Use case bị bỏ hoặc bị đổi **cần ghi chú**.<br>• **Sửa được tới khi bộ minh chứng của Council 1.1 bị niêm phong** — mốc ràng buộc đầu tiên của chuỗi, nơi nhận định `B1` và `B2` **đếm** use case |
| `FR-REG-07` | Xác nhận trạng thái use case | SUP | **Must** | Xác nhận trạng thái use case của nhóm.<br>• Từng cái hoặc hàng loạt; **đổi trạng thái về sau XOÁ xác nhận** |
| `FR-REG-08` | Đăng ký demo workflow | LDR | **Must** | Đăng ký demo workflow kèm use case được phủ, actor, tiền điều kiện, kết quả mong đợi, người trình bày và thời lượng.<br>• **4–7 workflow**; **ít nhất một có luồng ngoại lệ**; **mọi actor chính đều xuất hiện** (không thì cảnh báo) |
| `FR-REG-09` | Đóng băng danh sách demo workflow | SYS, SUP, REV | **Must** | Đóng băng danh sách: **GVHD đóng băng khi danh sách đạt `BR-26`**, và **công bố quyết định Review 2 sẽ đóng băng nếu còn mở**; sau đó sửa **cần ghi chú của GVHD hoặc một reviewer**.<br>• Thay đổi sau đóng băng **được ghi vào audit log** |
| `FR-REG-10` | Ma trận truy vết | Người có phân công | **Must** | Ma trận: **feature baseline → use case → workflow → kết quả demo**, và **feature baseline chưa có use case hoàn thành**.<br>• **Xuất được**; **dùng trong hồ sơ minh chứng** |

## `UC-03` chi tiết — Phiên bản đăng ký và baseline

**Kích hoạt:** LDR tạo bản mới từ bản mới nhất; SUP rà một bản đã nộp; PM hoặc SUP nạp bản 1.0.

**Mục đích:** quản lý các phiên bản kế tiếp của phạm vi đề tài **tới khi GVHD duyệt baseline** — bản trở thành **mốc tham chiếu cho các mốc sau**.

**Trường dữ liệu:** số phiên bản; danh sách feature (mã, actor, ưu tiên, trong hay ngoài phạm vi); dòng Record of Changes (`Added` / `Modified` / `Deleted`, action item được nối hoặc lý do); file đính kèm kèm **SHA-256**; nhận xét khi trả lại.

**Luật kiểm:** nộp thì **bắt buộc có file và ít nhất một feature**. Bản không có feature nào **không chốt baseline được**. Trả lại **bắt buộc có nhận xét**. **Đã có baseline thì không tạo bản mới được.** Feature trong use case register **phải thuộc baseline**.

**Luồng bình thường:** `Draft` → `Submitted` → `Approved` → `Baseline`. **Bản 1.0 tạo ra đã là `Approved` và bất biến** (`BR-25`). GVHD đánh dấu **một** bản đã duyệt làm baseline **trước hạn baseline**, và nhóm được thông báo.

**Luồng ngoại lệ:** **quá hạn baseline thì không đặt được baseline** (`MSG-REG-01`); **PM gia hạn được** (`FR-ACD-01`). Lệch phát hiện sau baseline **KHÔNG sửa trong phiếu**; nhóm giải thích qua **phản hồi action item** (`BR-25`).
