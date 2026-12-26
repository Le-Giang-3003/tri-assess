# TriAssess — USR — Người dùng và quản trị hệ thống (6 FR) (digest)

| | |
| --- | --- |
| Nguồn | `../srs/11-fr-usr.md` |
| Phiên bản nguồn | — (tài liệu không ghi số phiên bản bên trong) |
| Đồng bộ với | `11-fr-usr.md` · sha256 `49d749958e59d0fb181968184502bb975f412e33d72b7c2426d9af2821868684` |

> **Bản tóm tắt tiếng Việt — KHÔNG phải căn cứ.** Nguồn tiếng Anh thắng khi lệch. Nguồn đổi một byte thì `check-sync.sh` báo đỏ và digest này phải viết lại.

**Tài khoản sinh viên và giảng viên đến từ import**, không tự đăng ký. Chỉ tài khoản Administrator và Program Manager được tạo tay, do Administrator tạo (`BR-06`, `BR-20`). Module này của Administrator, nhưng `FR-USR-04` thuộc về sinh viên và `FR-USR-05` thuộc về **mọi** người dùng. Hồ sơ **chỉ được tạo bằng import**; email, mã sinh viên và mã giảng viên là khoá khớp. Administrator **sửa được** các dữ liệu này trên tài khoản đã có (`FR-USR-01`).

| ID | Function | Actor | Ưu tiên | Yêu cầu và tiêu chí chấp nhận |
| --- | --- | --- | --- | --- |
| `FR-USR-01` | Quản lý người dùng và vai tài khoản | ADM | **Must** | Tìm, vô hiệu hoá, kích hoạt lại; gán vai tài khoản.<br>• Một người giữ nhiều vai được; ADM cấp `ProgramManager` cho một giảng viên **đã import**. Admin đầu tiên seed lúc deploy. **Không xoá cứng**.<br>• Administrator **sửa được** email, họ tên, mã số và hồ sơ của tài khoản đã có; đổi email thì **gỡ liên kết Google và đăng xuất** người đó; import sau **ghi đè** họ tên, ngành, khoá, bộ môn (chờ GVHD xác nhận).<br>• Vai `Student` và `Lecturer` **chỉ gán bằng import**; ADM chỉ cấp/thu `Admin` và `ProgramManager`.<br>• `ProgramManager` **chỉ cấp cho tài khoản có hồ sơ giảng viên**; `Admin` **không bao giờ** cấp cho tài khoản có vai `Student`.<br>• **Luôn còn ít nhất một Administrator hoạt động**: thu vai hoặc vô hiệu hoá Admin cuối cùng bị từ chối, **kể cả khi tự làm với chính mình**; **kiểm và ghi trong MỘT transaction**.<br>• Vô hiệu hoá **thu hồi mọi refresh token**. Người còn phân công vẫn vô hiệu hoá được; **response liệt kê các phân công đó** để PM thay người (`FR-SCH-13`).<br>• Tìm theo từ khoá (email, tên, mã), vai, trạng thái, GitHub username, **có phân trang** |
| `FR-USR-02` | Quản lý system settings | ADM | *Should* | Quản lý system settings.<br>• **Không secret nào lưu làm setting**.<br>• Dời sang module AI: **chỉ sửa được danh mục khoá do CODE khai**, kèm kiểu và giới hạn giá trị; **không tạo và không xoá khoá** |
| `FR-USR-03` | Tra audit log | ADM | **Must** | Tra audit log.<br>• Lọc theo người dùng, loại entity hoặc **một bản ghi**, hành động và khoảng thời gian; hiện **giá trị cũ và mới**.<br>• **Bắt buộc có khoảng thời gian, tối đa 31 ngày**.<br>• Kết quả hiện email và tên người thao tác, **mới nhất trước**.<br>• **Chỉ Administrator**, vì audit log giữ địa chỉ IP và giá trị cũ của **mọi** bảng |
| `FR-USR-04` | Khai GitHub username | LDR, MEM; ADM gỡ | **Must** | Sinh viên tự khai GitHub username của mình.<br>• **Duy nhất trên toàn bộ sinh viên, không phân biệt hoa thường**; theo luật đặt tên của GitHub (**1–39 ký tự**, chữ, số và dấu gạch nối đơn, **không mở đầu hay kết thúc bằng gạch nối**).<br>• **Đổi lúc nào cũng được nhưng KHÔNG xoá trống được**; số đo đã niêm phong được giữ, đổi tên chỉ áp cho **lần đo sau**.<br>• Username bị tài khoản khác chiếm thì **ADM gỡ, kèm lý do BẮT BUỘC**, ghi vào audit log.<br>• **Ai xem được dashboard của một nhóm thì xem được username của nhóm đó**; **không có tra cứu username tự do** cho người không phải ADM |
| `FR-USR-05` | Thông báo xử lý dữ liệu và xác nhận | All; ADM soạn | **Must** | Hiện thông báo và ghi xác nhận của từng người **trước lần dùng đầu tiên và mỗi khi phiên bản đổi**.<br>• Thông báo nêu **lưu gì, vì sao, bao lâu, tài liệu và mã nguồn nào gửi tới nhà cung cấp LLM nào, và liên hệ ai**; ADM viết trong **năm trường bắt buộc**.<br>• **Chưa xác nhận thì không trang nào khác tới được**; xác nhận lưu **theo từng phiên bản** và **mọi phiên bản được giữ nguyên không đổi**.<br>• **Đồng ý nghiên cứu là một mục RIÊNG, tuỳ chọn**, cho hoặc rút ở *My account*; **từ chối không bao giờ chặn việc dùng nền tảng**.<br>• **Số phiên bản do nền tảng cấp**; mỗi phiên bản có **thời điểm hiệu lực**. Trước thời điểm đó người dùng được nhắc và **xác nhận sớm được nhưng không bị chặn**; **tối đa một phiên bản đang chờ**, rút được trước khi có hiệu lực.<br>• ADM **xem được ai chưa xác nhận** phiên bản hiện hành, lọc theo vai |
| `FR-USR-06` | Xuất báo cáo phân quyền | ADM; PM đọc phần xung đột | **Must** | Xuất báo cáo: ai giữ vai nào và phân công nào, ở nhóm nào, mốc nào.<br>• **Một dòng cho mỗi người × vai hoặc phân công**, kèm nhóm, mốc, vai, ngày cấp, trạng thái tài khoản.<br>• **Bốn phép kiểm xung đột**: GVHD đồng thời là thành viên hội đồng **của chính nhóm đó** (`BR-02`); **số lượng vai không khớp** vai hội đồng đã cấu hình; nhóm **không có đúng một leader**; **tài khoản không hoạt động mà còn phân công**.<br>• Lọc theo kỳ, mốc, nhóm, vai; xuất **Excel và CSV**; **mọi lần xuất đều được lưu và ghi vào audit log**.<br>• **Chỉ ADM xuất file**; PM chỉ **đọc phần xung đột** của mốc đang xếp lịch |

## `FR-USR-06` chi tiết — Xuất báo cáo phân quyền

**Kích hoạt:** ADM mở màn *Permission report* (`SCR-12`) và yêu cầu xuất; PM mở phần xung đột khi đang xếp lịch một mốc.

**Mục đích:** đưa mọi vai và phân công về **một chỗ nhìn thấy được** và **phát hiện lỗi cấu hình TRƯỚC buổi**, vì **một vi phạm `BR-02` làm vô hiệu việc tam giác hoá của nhóm đó**.

**Trường dữ liệu:** người, vai tài khoản hoặc phân công, nhóm, mốc, vai hội đồng, ngày cấp, trạng thái tài khoản; loại xung đột và mô tả.

**Luồng bình thường:** nền tảng liệt kê một dòng mỗi người × vai/phân công, chạy **bốn phép kiểm xung đột**, lưu file sinh ra kèm người xuất và thời điểm, và ghi một mục *Export* vào audit log.

**Luồng ngoại lệ:** xung đột tìm thấy được **tô sáng kèm quy tắc bị vi phạm**; PM sửa bằng xếp lịch thủ công hoặc thay thành viên (`FR-SCH-07`, `FR-SCH-13`). **PM KHÔNG xuất được file.**
