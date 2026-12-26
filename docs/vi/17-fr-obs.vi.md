# TriAssess — OBS — Buổi hội đồng và quan sát (11 FR) (digest)

| | |
| --- | --- |
| Nguồn | `../srs/17-fr-obs.md` |
| Phiên bản nguồn | — (tài liệu không ghi số phiên bản bên trong) |
| Đồng bộ với | `17-fr-obs.md` · sha256 `99427093fdecb390cb3b909b06717299881995d6c3ff9360a179f305010180aa` |

> **Bản tóm tắt tiếng Việt — KHÔNG phải căn cứ.** Nguồn tiếng Anh thắng khi lệch. Nguồn đổi một byte thì `check-sync.sh` báo đỏ và digest này phải viết lại.

**Con người ghi quan sát của mình ở đây.** Không có module này thì **không còn gì để đối chiếu với công cụ**, và nền tảng trở thành *"AI chấm điểm"* — điều mà `BR-08` và `BR-22` **cấm**.

| ID | Function | Actor | Ưu tiên | Yêu cầu và tiêu chí chấp nhận |
| --- | --- | --- | --- | --- |
| `FR-OBS-01` | Ghi đánh giá Internal | SUP | **Must** | Ghi đánh giá Internal cho các nhận định Internal **ghi tay** của mốc và xác nhận khai báo của nhóm.<br>• **Trước `LockAt` của nhóm; CHỈ ĐỌC sau khi niêm phong** (`BR-40`).<br>• `Level` kèm ghi chú; **xác nhận có dấu thời gian**.<br>• **Gồm tỉ lệ dự họp với GVHD của từng sinh viên** (nhận định `S2`) |
| `FR-OBS-02` | Khai bảng đóng góp | LDR | **Must** | Khai bảng đóng góp của mốc (vai, công việc, **đường dẫn mã sở hữu**, số giờ, tỉ lệ).<br>• **Tổng tỉ lệ = 100**.<br>• **Đường dẫn mã sở hữu là glob pattern mà nhận định `A1` dùng**.<br>• **GVHD xác nhận qua `FR-OBS-01`** |
| `FR-OBS-03` | Nhập điểm OGA | SUP | **Must** | Nhập điểm OGA của Report 1–7 cho từng sinh viên.<br>• **Thang 0–10**.<br>• **Report 1–6 sửa được tới khi buổi Council 1.1 của nhóm bắt đầu; Report 7 tới khi buổi Council 1.2 bắt đầu** *(chờ GVHD xác nhận)*.<br>• **Hiện OGA hiện tại** (`BR-36`) và **cảnh báo thành phần dưới sàn** |
| `FR-OBS-04` | Ghi đánh giá External | CNC | **Must** | Ghi đánh giá External cho các nhận định External ghi tay.<br>• **Minh chứng công cụ ẩn tới khi khoá** (`BR-31`); **bản thân việc khoá thuộc `FR-OBS-10`**.<br>• **Sửa sau khi khoá thì GIỮ LẠI giá trị ban đầu và BẮT BUỘC có ghi chú** |
| `FR-OBS-05` | Ghi kết quả demo | CNC | **Must** | Ghi kết quả demo **theo từng workflow và từng use case**, kể cả **phép kiểm transaction của ba use case bốc ngẫu nhiên**.<br>• **Nền tảng đề xuất ba use case `Completed` ngẫu nhiên**.<br>• **Use case chỉ tính là hoàn thành nếu demo PASS** (`BR-33`).<br>• **Ghi lại SHA mà bản demo hiện ra** và **cảnh báo khi lệch commit đã niêm phong** (`BR-42`) |
| `FR-OBS-06` | Ghi lỗi demo | CNC | **Must** | Ghi lỗi tìm thấy khi demo kèm mức nghiêm trọng, các bước tái hiện và ảnh chụp.<br>• Mức `Minor`, `LogicError`, `ShowStopper`; **số lượng nuôi nhận định `B3` và `B4`** |
| `FR-OBS-07` | Ghi điểm danh | CNC | **Must** | Ghi điểm danh.<br>• **Lý do vắng là tuỳ chọn**; **nuôi nhận định `C5`** |
| `FR-OBS-08` | Dựng hồ sơ minh chứng | SYS | **Must** | Dựng hồ sơ minh chứng cho hội đồng **sau khi niêm phong**.<br>• Ma trận truy vết, tỉ lệ use case, **tỉ lệ đóng góp so với tỉ lệ commit**, timeline commit, quan sát dẫn xuất; **kết quả AI chỉ có nếu đã có một lượt chạy**.<br>• **Hội đồng đọc được TRƯỚC buổi**; **phần Industry vẫn ẩn tới khi khoá** (`BR-31`).<br>• GVHD của nhóm cũng đọc được; **sinh viên và PM bị từ chối** |
| `FR-OBS-09` | Tính đủ điều kiện cá nhân | SYS | **Must** | Tính các điều kiện cá nhân (`A3`, `S1`, `S2`) **ngay khi có dữ liệu** và **cảnh báo GVHD lẫn sinh viên**.<br>• **Tính lại mỗi khi OGA hoặc điểm danh đổi**.<br>• Cảnh báo khi một điều kiện không đạt; **hiện trong hồ sơ minh chứng** (`BR-39`) |
| `FR-OBS-10` | Mở, khoá và đóng buổi | CNC | **Must** | Mở và đóng một buổi review, và **khoá đánh giá ban đầu** của hội đồng.<br>• **Mở đòi bộ minh chứng đã `Sealed`** và người mở **là thành viên hội đồng của chính buổi đó**; trạng thái thành `InProgress`.<br>• **Ở mốc có Chair** (defense, second defense) **CHỈ Chair mở, khoá và đóng**; ở **Review 1, Review 2 và Council 1.1 thì thành viên hội đồng bất kỳ**, và **hành động được quy cho chính người đó**.<br>• **Khoá** ghi lại thời điểm khoá, **chụp giá trị ban đầu của MỌI quan sát External ghi tay**, rồi **mới lộ minh chứng Industry và tính kết quả nhận định** (`BR-31`, `FR-TRI-02`).<br>• **Đóng đòi đã ghi điểm danh và đã khoá đánh giá**; **buổi `Completed` KHÔNG mở lại được**; **buổi `Cancelled` KHÔNG mở được** |
| `FR-OBS-11` | Biên bản đồng thời | CNC | **Must** | **Nhiều thành viên hội đồng viết biên bản của một buổi trên một màn CÙNG LÚC**, **mỗi dòng gắn với tác giả của nó**.<br>• Biên bản là **danh sách dòng có thứ tự**, mỗi dòng có tác giả, thời điểm tạo và thời điểm sửa cuối.<br>• **Mọi thành viên hội đồng của buổi thêm, sửa, xoá DÒNG CỦA MÌNH**; **Chair và Secretary sửa và xoá được MỌI dòng**, và **mỗi lần sửa như vậy ghi lại ai đã làm**.<br>• **Một thay đổi hiện trên màn các thành viên khác trong 2 giây**; **hiện ai đang ở trong buổi**.<br>• **Hai người sửa cùng một dòng: người sau BỊ TỪ CHỐI kèm nội dung hiện tại, KHÔNG BAO GIỜ bị ghi đè im lặng**.<br>• **Mất kết nối thì client giữ bản nháp cục bộ và gửi lại**; **không mất dòng nào server đã nhận**.<br>• **Biên bản thành chỉ đọc khi buổi `Completed` HOẶC quyết định của nó `Approved`**; **được nạp vào quyết định kèm TÊN từng tác giả** (`FR-TRI-06`) |

## `UC-05` chi tiết — Điều hành buổi hội đồng

**Kích hoạt:** Chair (hoặc, ở Review 1, Review 2 và Council 1.1, thành viên hội đồng bất kỳ) mở buổi của một nhóm từ *Council session workspace* (`SCR-42`).

**Mục đích:** chạy phần đánh giá **trực tiếp**: ghi điểm danh, kết quả demo, lỗi, biên bản và **đánh giá độc lập của con người TRƯỚC KHI** tam giác hoá với minh chứng công cụ.

**Luật kiểm:** bộ minh chứng **phải `Sealed`**; người thao tác **phải là thành viên hội đồng của buổi**. Use case **chỉ tính hoàn thành nếu demo PASS** (`BR-33`).

**Luồng bình thường:** `Scheduled` → `InProgress` → `Completed`. **Blind-then-reveal:** minh chứng Industry (AI và analytics) **ẩn với hội đồng tới khi đánh giá ban đầu bị khoá** (`BR-31`); **khoá chụp lại giá trị ban đầu, lộ cột Industry và tính kết quả nhận định**. **Mọi lần sửa về sau giữ giá trị ban đầu và bắt buộc có ghi chú.** Đóng buổi đòi đã điểm danh và đã khoá đánh giá.

**Luồng ngoại lệ:** **SHA demo lệch commit đã niêm phong → cảnh báo hội đồng** (`BR-42`, `MSG-OBS-01`). **Hai thành viên sửa cùng một dòng biên bản → lần sửa thứ hai bị từ chối kèm nội dung hiện tại** (`MSG-OBS-02`). **Buổi `Cancelled` không mở được.**

## `FR-OBS-11` chi tiết — Biên bản đồng thời

**Mục đích:** để nhiều thành viên ghi chép **thời gian thực mà không chặn nhau**; **ở Review 1, Review 2 và Council 1.1 KHÔNG có Secretary** nên **mọi reviewer cùng viết biên bản**.

**Trường dữ liệu:** thứ tự dòng, nội dung, tác giả, thời điểm tạo, thời điểm sửa cuối, người sửa cuối.

**Luật kiểm:** **chỉ dòng của mình**, trừ **Chair và Secretary sửa được mọi dòng**; **optimistic concurrency theo từng dòng**; **xoá mềm**.

**Luồng bình thường:** mỗi dòng thêm hoặc sửa được **phát tới các thành viên khác trong 2 giây** (`NFR-03`) và **hiện những người đang có mặt**. Khi quyết định được soạn, **biên bản được chép vào đó kèm tên từng tác giả**, cho ra bước *"ai đã ghi"* của chuỗi truy vết ba cú nhấp (`NFR-14`).

**Luồng ngoại lệ:** sửa đồng thời cùng một dòng → **lần sau bị từ chối kèm nội dung hiện tại**. Mất kết nối → **bản nháp cục bộ được gửi lại khi nối lại**. Sau khi buổi `Completed` **hoặc** quyết định `Approved` → **biên bản chỉ đọc**.
