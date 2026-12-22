# TriAssess — RPT — Báo cáo (5 FR) (digest)

| | |
| --- | --- |
| Nguồn | `../srs/21-fr-rpt.md` |
| Phiên bản nguồn | — (tài liệu không ghi số phiên bản bên trong) |
| Đồng bộ với | `21-fr-rpt.md` · sha256 `1e51c64200442ad4fbd3709e641d7120b0ee9dc68965bef02ba390f88aa0d1dd` |

> **Bản tóm tắt tiếng Việt — KHÔNG phải căn cứ.** Nguồn tiếng Anh thắng khi lệch. Nguồn đổi một byte thì `check-sync.sh` báo đỏ và digest này phải viết lại.

**Mọi khung nhìn và mọi lần xuất đều bị giới hạn trong phân công của chính người yêu cầu.**

| ID | Function | Actor | Ưu tiên | Yêu cầu và tiêu chí chấp nhận |
| --- | --- | --- | --- | --- |
| `FR-RPT-01` | Dashboard tiến độ mốc | PM | **Must** | Dashboard tiến độ **theo từng mốc**.<br>• Slot, bộ minh chứng, quan sát, xung đột, quyết định, kết luận |
| `FR-RPT-02` | Xuất tổng hợp mốc | PM | *Should* | Xuất bản tổng hợp của mốc.<br>• **File Excel** gồm kết luận và action item |
| `FR-RPT-03` | Xem quyết định đã công bố | LDR, MEM | **Must** | Nhóm xem quyết định đã công bố, action item và kết quả nhận định.<br>• **KHÔNG thấy gì trước khi công bố** (`BR-23`).<br>• **Mỗi sinh viên thấy kết luận của NHÓM và kết luận CỦA MÌNH, không thấy của sinh viên khác**.<br>• **Ở mốc ma trận điểm, mỗi sinh viên thấy điểm từng thành phần và tổng CỦA MÌNH, KHÔNG thấy điểm mà TỪNG thành viên hội đồng đã chấm** |
| `FR-RPT-04` | Thông báo trong ứng dụng | SYS | *Should* | Thông báo trong ứng dụng cho các sự kiện chính.<br>• **11 sự kiện:** mở đợt đăng ký · công bố lịch · **24 giờ trước `LockAt`** · đã niêm phong · công bố quyết định · action item tới hạn · kết quả theo dõi sau · buổi bị huỷ hoặc dời · thay thành viên hội đồng · chuyển sang Council 2 |
| `FR-RPT-05` | Xuất bộ dữ liệu nghiên cứu ẩn danh | PM | *Should* | Xuất bộ dữ liệu nghiên cứu đã ẩn danh.<br>• **Theo từng nhận định:** giá trị của từng nguồn, trạng thái đồng thuận, **giá trị External ban đầu so với giá trị cuối**, việc xác nhận của AI; **không tên, không mã**, và **KHÔNG xuất định danh tuần tự thô**.<br>• **CHỈ chứa dữ liệu của những người đã ĐỒNG Ý nghiên cứu HẾT** (`FR-USR-05`); **số dòng bị loại được ĐẾM trong báo cáo đi kèm**.<br>• **Mỗi dòng gồm phiên bản khung, commit đã niêm phong, phiên bản prompt và model AI** |
