# TriAssess — TRI — Tam giác hoá và quyết định (14 FR) (digest)

| | |
| --- | --- |
| Nguồn | `../srs/20-fr-tri.md` |
| Phiên bản nguồn | — (tài liệu không ghi số phiên bản bên trong) |
| Đồng bộ với | `20-fr-tri.md` · sha256 `00d61183100dac4fab870376a12fdebd402a0766d0b003ea0539d2b6f02f984e` |

> **Bản tóm tắt tiếng Việt — KHÔNG phải căn cứ.** Nguồn tiếng Anh thắng khi lệch. Nguồn đổi một byte thì `check-sync.sh` báo đỏ và digest này phải viết lại.

Đây là **lõi của nền tảng**; mười một module kia tồn tại để **cấp dữ liệu cho nó**. **Ba luật:**

1. **KHÔNG có trung bình của ba trụ.**
2. **Giá trị External thắng khi các nguồn đồng thuận** (`BR-33`).
3. **KHÔNG có khoan nhượng:** hội đồng chọn kết luận **bằng hoặc xấu hơn** gợi ý, **không bao giờ tốt hơn** — và điều này **do BACKEND ép** (`BR-28`).

| ID | Function | Actor | Ưu tiên | Yêu cầu và tiêu chí chấp nhận |
| --- | --- | --- | --- | --- |
| `FR-TRI-01` | Suy ra quan sát | SYS | **Must** | Suy ra quan sát từ dữ liệu có cấu trúc và đầu ra của công cụ.<br>• **Theo bảng dẫn xuất của khung**; **tính lại khi dữ liệu nguồn đổi** |
| `FR-TRI-02` | Tính kết quả nhận định (**TRI-2**) | SYS | **Must** | Tính kết quả nhận định bằng thuật toán **TRI-2**.<br>• **Lưu phiên bản thuật toán**.<br>• **Tính lại cho một nhóm trong 2 giây** (`NFR-03`) |
| `FR-TRI-03` | Ma trận tam giác hoá | SUP, CNC, PM | **Must** | Hiện ma trận **nhận định × nguồn** kèm minh chứng và kết luận.<br>• **Ô xung đột được tô sáng**; **mỗi ô mở được minh chứng của nó trong tối đa ba cú nhấp** (`NFR-14`).<br>• **Cột Industry ẩn với thành viên hội đồng tới khi đánh giá bị khoá** (`BR-31`).<br>• **Cột Internal ẩn với PM** không có phân công với nhóm hay lượt review; sinh viên bị từ chối |
| `FR-TRI-04` | Xử lý xung đột nguồn | CNC | **Must** | Xử lý một xung đột bằng cách **chốt giá trị cuối kèm ghi chú**.<br>• **BẮT BUỘC trước khi gửi quyết định đi duyệt ở mốc ràng buộc** (`BR-32`); ở Review 1 và 2 **chỉ là cảnh báo cần xác nhận**.<br>• Giá trị cuối nằm **giữa giá trị thấp nhất và cao nhất các trụ đã ghi** (`BR-41`) |
| `FR-TRI-05` | Tính kết luận gợi ý | SYS | **Must** | Tính kết luận gợi ý **cho nhóm và cho từng sinh viên**.<br>• **Nhóm:** mức trần **xấu nhất** trong các nhận định phạm vi nhóm (`BR-28`).<br>• **Sinh viên:** cái **xấu hơn** giữa kết luận của nhóm và mức trần của chính sinh viên đó (`BR-35`).<br>• **Liệt kê các nhận định gây ra từng mức trần**.<br>• **CHỈ chạy ở mốc có chế độ kết luận là claim ceiling** (`BR-27`) |
| `FR-TRI-06` | Soạn quyết định của mốc | CNC | **Must** | Soạn quyết định: biên bản, kết luận của nhóm và của từng sinh viên, hạn sửa, action item.<br>• **KHÔNG BAO GIỜ tốt hơn gợi ý**; **xấu hơn thì cần ghi chú**; **kết luận của sinh viên không bao giờ tốt hơn kết luận của nhóm**.<br>• **`PassWithRevisions` đòi một hạn VÀ ít nhất một hạng mục bắt buộc**.<br>• **Ở mốc tư vấn (Review 1 và 2), bản ghi quyết định được tạo với ô kết luận TRỐNG và KHÔNG có kết luận của sinh viên**; **`BR-28` không áp dụng**.<br>• **Ở mốc bảo vệ, kết quả đến từ `FR-TRI-13`, KHÔNG từ `FR-TRI-05`**.<br>• Quyết định **lưu định danh và phiên bản khung NGAY LÚC SOẠN** (`FR-FWK-07`) và **nạp biên bản kèm TÊN từng tác giả** (`FR-OBS-11`) |
| `FR-TRI-07` | Tạo action item | CNC | **Must** | Tạo action item (`Mandatory` hoặc `Recommended`), **tuỳ chọn nối với một nhận định** |
| `FR-TRI-08` | Duyệt quyết định | CNC | **Must** | Duyệt hoặc từ chối quyết định.<br>• **`Approved` khi MỌI thành viên duyệt** (`BR-09`); **từ chối bắt buộc có nhận xét và XOÁ TOÀN BỘ chữ ký** |
| `FR-TRI-09` | Công bố quyết định | CNC | **Must** | Công bố quyết định và sinh biên bản hoặc phiếu sửa.<br>• **PM được cảnh báo khi vượt khung giờ công bố** (`BR-29`); **nhóm được thông báo**.<br>• **Ở mốc bảo vệ còn sinh thêm bảng điểm** |
| `FR-TRI-10` | Theo dõi hạn sửa | SYS | **Must** | Chạy theo dõi **tại hạn sửa**.<br>• **Mọi hạng mục bắt buộc đã `Verified` → `Completed`**; **không thì `Failed` và kết luận hiệu lực thành `Redo` cho CẢ NHÓM lẫn TỪNG sinh viên** (`BR-30`); **nhóm và hội đồng được thông báo** |
| `FR-TRI-11` | Phản hồi action item | LDR | **Must** | Phản hồi một action item kèm minh chứng.<br>• **Trước hạn** |
| `FR-TRI-12` | Kiểm phản hồi | REV (mốc ràng buộc); SUP hoặc REV (Review 1/2) | **Must** | Duyệt hoặc từ chối một phản hồi.<br>• **Từ chối bắt buộc có ghi chú** |
| `FR-TRI-13` | Chấm điểm và tổng hợp Council 1.2 | CNC chấm; SYS tổng hợp; PM xem | **Must** | **Từng thành viên hội đồng chấm từng sinh viên trên từng thành phần** của ma trận điểm; nền tảng **tổng hợp theo công thức đã cấu hình** và sinh **bảng điểm + kết quả cuối**.<br>• **CHỈ ở mốc có chế độ kết luận score matrix**; nơi khác **request bị từ chối**.<br>• **Ma trận = thành phần điểm của khung × sinh viên của nhóm**; **mỗi ô là điểm của MỘT thành viên cho MỘT sinh viên trên MỘT thành phần**, kèm ghi chú tuỳ chọn. **Thành phần phạm vi Nhóm nhận MỘT điểm cho cả nhóm**.<br>• **Chấm điểm CHỈ mở sau khi đánh giá của buổi bị khoá** (cùng luật với `BR-31`), **để điểm không bị neo vào minh chứng công cụ**.<br>• **Trước khi buổi đóng, mỗi thành viên CHỈ thấy và sửa điểm của chính mình; Chair thấy toàn bộ ma trận**.<br>• **Tổng hợp:** theo từng sinh viên và từng thành phần, **trung bình của các thành viên đã chấm**; **tổng = Σ(trọng số × điểm thành phần) / Σ(trọng số)** trên các thành phần **đã có điểm**; **lưu phiên bản công thức**.<br>• **Gửi đi duyệt bị CHẶN khi còn một thành phần thiếu điểm của bất kỳ thành viên nào**, hoặc còn một nhận định bắt buộc ở `Pending` / `Conflict` (`BR-32`).<br>• **Kết quả cuối theo từng sinh viên:** `Pass` khi **tổng đạt ngưỡng đạt của khung VÀ không thành phần nào dưới sàn của nó**; **không thì `RetakeDefense2`**. **`BR-35` vẫn áp dụng**.<br>• **Nhận định của mốc VẪN được tính và vẫn hiện trong ma trận tam giác hoá**; **điểm là KẾT QUẢ của mốc bảo vệ, KHÔNG phải một điểm tổng hợp ba trụ**.<br>• **Bảng điểm xuất được**; sau khi công bố **mỗi sinh viên chỉ thấy điểm của mình** (`BR-23`, `BR-35`) |
| `FR-TRI-14` | Chuyển hạng mục trượt sang Council 2 | PM; SYS | **Must** | Chuyển hạng mục trượt của một nhóm hoặc một sinh viên sang mốc second-defense **kèm chuỗi minh chứng**.<br>• **Nguồn:** một quyết định Council 1.1 **đã công bố** với kết luận `RetakeDefense2`, **hoặc** một kết quả `RetakeDefense2` ở Council 1.2 (không hoàn thành chỉnh sửa thì thành `Redo` và **không** chuyển, `BR-30`; *chờ GVHD xác nhận*). Server **chỉ nhận** hạng mục được đề nghị từ mốc nguồn; hạng mục của sinh viên đóng theo kết quả của **sinh viên đó**, hạng mục của nhóm đóng theo **nhóm**.<br>• **Mỗi carry-over ghi:** mốc đích, nhóm, sinh viên (**trống nếu phạm vi nhóm**), quyết định nguồn, **mã nhận định hoặc mã thành phần điểm bị trượt**, lý do, người, thời điểm.<br>• **Council 2 dùng TIÊU CHÍ CỦA MỐC ĐÃ TRƯỢT, đọc từ phiên bản khung mà quyết định nguồn đã dùng**; **nó KHÔNG có tiêu chí riêng**.<br>• **Chuỗi minh chứng được giữ:** minh chứng đã niêm phong của mốc nguồn **vẫn truy cập được từ hồ sơ Council 2** và **con niêm phong cũ KHÔNG BAO GIỜ bị mở lại** (`BR-19`).<br>• **Nhóm được chuyển vẫn đăng ký slot và được xếp lịch như mọi nhóm khác**; **Council 2 CHỈ xét các hạng mục được chuyển**.<br>• Trạng thái `Pending` → `Scheduled` → `Resolved` hoặc `Failed`; **PM xem danh sách lọc theo lý do**; **mọi lần chuyển đều được audit** và **báo cho nhóm lẫn GVHD** |

## Thuật toán TRI-2 chi tiết (chức năng chạy nền)

**Kích hoạt:** **tự động**, mỗi khi một quan sát nhận định được ghi, được suy ra hoặc bị sửa.

**Mục đích:** gộp quan sát của ba trụ Internal, External và Industry thành **MỘT kết quả nhận định**, **KHÔNG BAO GIỜ lấy trung bình ba trụ thành một điểm số**.

**Thang quy về một:** `Level` — `Pass` = **2**, `NeedsRevision` = **1**, `Fail` = **0**; `YesNo` — **1** hoặc **0**; `Number` — **giữ nguyên**. Kết quả gồm: trạng thái, giá trị cuối, kết luận, mức trần, **phiên bản thuật toán**.

**Luật kiểm:** quan sát **`Unavailable` bị BỎ QUA**; **dung sai CHỈ áp cho nhận định kiểu `Number`**.

**Tám bước:**

1. Gom quan sát của **nhóm hoặc sinh viên × mốc × nhận định**.
2. **Không có quan sát nào, hoặc thiếu một nguồn BẮT BUỘC → `Pending`**, hiện là **"Insufficient evidence"** khi nguyên nhân là **công cụ không dùng được**.
3. **Một quan sát → `SingleSource`**.
4. **Nhiều quan sát → so sánh:** `Level` và `YesNo` **phải BẰNG NHAU**, `Number` **phải trong dung sai**.
5. **Đồng thuận → `Consistent`**, và **giá trị External được ưu tiên làm giá trị cuối** (`BR-33`).
6. **Bất đồng → `Conflict`**, **giá trị cuối TRỐNG tới khi hội đồng xử lý**.
7. **Áp toán tử và ngưỡng → kết luận và mức trần.**
8. **Lưu phiên bản thuật toán.**

**Luồng ngoại lệ:** ở mốc **ràng buộc**, quyết định **không gửi đi duyệt được** khi còn một nhận định bắt buộc ở `Pending` hoặc `Conflict` (`BR-32`, `MSG-TRI-01`); ở **Review 1 và 2** điều này **chỉ là cảnh báo**.

## `UC-07` chi tiết — Quyết định, ký và công bố

**Kích hoạt:** sau khi xử lý xong xung đột, hội đồng mở tab *Decision* của `SCR-42`.

**Trường dữ liệu:** biên bản kèm tác giả; kết luận gợi ý **và các nhận định gây ra nó**; kết luận của nhóm; kết luận của từng sinh viên **kèm mã lý do**; ghi chú kết luận; hạn sửa; action item (`Mandatory` / `Recommended`, hạn, nhận định được nối); chữ ký; **phiên bản khung đã dùng**; bảng điểm.

**Luật kiểm:** ở mốc ràng buộc **không được còn nhận định bắt buộc `Pending` hay `Conflict`** (`BR-32`); **kết luận không bao giờ tốt hơn gợi ý** (`BR-28`, `MSG-TRI-02`); **xấu hơn thì cần ghi chú** (`MSG-TRI-03`); **kết luận của sinh viên không bao giờ tốt hơn của nhóm** (`BR-35`); **`PassWithRevisions` cần một hạn và một hạng mục bắt buộc**.

**Luồng bình thường:** `Draft` → `PendingApproval` → `Approved` → `Published`. Quyết định **`Approved` khi MỌI thành viên duyệt** (`BR-09`) và **phải công bố trong khung giờ đã cấu hình** (mặc định **48**, `BR-29`). **Công bố báo cho nhóm; ở Review 2 nó ĐÓNG BĂNG demo workflow** nếu chưa đóng băng (`FR-REG-09`).

**Luồng ngoại lệ:** **một lần từ chối kèm nhận xét XOÁ MỌI chữ ký và trả quyết định về `Draft`**. **Công bố trễ thì PM được cảnh báo.**

## `FR-TRI-13` chi tiết — Chấm điểm và tổng hợp Council 1.2

**Kích hoạt:** **sau khi đánh giá của một buổi bảo vệ bị khoá**, thành viên hội đồng mở tab *Scores* của `SCR-42`.

**Trường dữ liệu:** thành phần điểm (mã, tên, điểm tối đa, trọng số, phạm vi, sàn), **ngưỡng đạt**, điểm và ghi chú của từng thành viên, **trung bình theo từng thành phần**, tổng điểm, **phiên bản công thức**, kết quả cuối.

**Luật kiểm:** **chỉ ở mốc score-matrix** (nơi khác, hoặc trước khi khoá → `MSG-TRI-04`); **mọi thành phần phải có điểm của MỌI thành viên trước khi gửi đi duyệt** (`MSG-TRI-05`).

**Luồng bình thường:** **mỗi thành viên chỉ thấy điểm của mình tới khi buổi đóng**; **Chair thấy toàn bộ ma trận**. Nền tảng tổng hợp theo công thức đã cấu hình, tính **`Pass` hoặc `RetakeDefense2` theo từng sinh viên** và **sinh bảng điểm lúc công bố**.

**Luồng ngoại lệ:** sinh viên có kết quả `RetakeDefense2` **trở thành ứng viên chuyển sang Council 2** (`FR-TRI-14`).

## `UC-08` chi tiết — Action item, theo dõi sau và chuyển sang Council 2

**Kích hoạt:** LDR phản hồi một action item; REV hoặc SUP kiểm nó; **nền tảng chạy theo dõi tại hạn sửa**; PM chuyển các hạng mục trượt.

**Mục đích:** **theo việc sửa bắt buộc tới khi đóng được** và **mang hạng mục trượt vào Council 2 kèm chuỗi minh chứng**.

**Luật kiểm:** phản hồi **trước hạn**; **từ chối bắt buộc có ghi chú**; **chỉ chuyển từ quyết định đã công bố**.

**Luồng bình thường:** action item đi `Open` → `Submitted` → `Verified` hoặc `Rejected`. **Tại hạn sửa, nếu mọi hạng mục bắt buộc đã `Verified` thì theo dõi là `Completed`**; hạng mục được chuyển đi theo `Pending` → `Scheduled` → `Resolved` hoặc `Failed`.

**Luồng ngoại lệ:** **một hạng mục bắt buộc chưa `Verified` tới hạn → kết luận hiệu lực TỰ ĐỘNG thành `Redo` cho cả nhóm và từng sinh viên** (`BR-30`).
