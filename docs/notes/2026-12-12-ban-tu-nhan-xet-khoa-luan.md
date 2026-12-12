# Tự nhận xét khoá luận — TriAssess (bản chính thức để điền vào form)

> Mỗi mục dưới đây là **nội dung cuối cùng**, dán thẳng vào ô tương ứng. Không còn chỗ trống nào.
> Số liệu tra từ `docs/reports/backend-audit-2026-12-11.md`, `docs/plans/be-open-issues.md`,
> `docs/design/frontend-flows.md`, `CLAUDE.md` §6, Report 2 §4 và `git log` (ngày 2026-12-12).

---

## 1. Tên khoá luận (Tiếng Việt)

TriAssess – Nền tảng đánh giá đa nguồn dựa trên mô hình Tam giác hoá Người đánh giá – AI – Phân tích dữ liệu cho đồ án tốt nghiệp ngành Kỹ thuật phần mềm

## 1. Tên khoá luận (Tiếng Anh)

TriAssess: A Human–AI–Analytics Triangulation Platform for Software Engineering Capstone Assessment

---

## 3.1 Nội dung khoá luận

Khoá luận đạt phần lớn mục tiêu đề ra. Hệ thống hiện thực đầy đủ 12/12 module với 98/98 yêu cầu chức năng đã có mã nguồn thật (81 hoàn chỉnh, 17 hoàn thiện một phần, không yêu cầu nào bỏ trống), gồm 217 endpoint trên 40 controller, 71 bảng dữ liệu và 43/44 màn hình giao diện. Đóng góp chính là mô hình tam giác hoá ba trụ Người đánh giá – AI – Phân tích dữ liệu: thuật toán đối chiếu TRI-2 được đặt ở tầng Domain thuần, có bộ kiểm thử riêng, và là nơi duy nhất quyết định mức đồng thuận giữa ba nguồn đánh giá. Cơ chế phân quyền ba lớp (vai tài khoản – phân công cụ thể – khoá đánh giá) được áp đồng nhất qua 11 service dùng chung thay vì viết lại ở từng chức năng. Kiến trúc Clean Architecture bốn tầng kết hợp tách lệnh – truy vấn được giữ nhất quán và kiểm chứng được: toàn bộ mã nguồn không có truy vấn SQL thô, không có đường ghi dữ liệu đi vòng qua lớp ghi nhật ký kiểm toán, không có ngưỡng nghiệp vụ nào bị cố định trong mã.

Phần còn hoàn thiện một phần gồm: kênh cộng tác thời gian thực cho biên bản hội đồng (chưa dựng SignalR nên giao diện phải tự tải lại), việc trích nội dung tài liệu đưa vào mô hình ngôn ngữ (hiện AI mới nhận tên tệp nên 5/6 phép kiểm thiếu dữ liệu đầu vào), 5/12 sự kiện thông báo đẩy, và khung chấm điểm SE-DEFENSE-1.2 chưa được nạp dữ liệu.

Cơ sở lý thuyết về tam giác hoá và độ đồng thuận giữa người đánh giá đã được gắn trực tiếp vào thiết kế thuật toán, nhưng hai câu hỏi nghiên cứu RQ1 (tổng quan tài liệu) và RQ2 (phân tích thí điểm) chưa được viết thành báo cáo riêng. Về số liệu kiểm thử: 1 518 kiểm thử tự động đang xanh (1 175 đơn vị + 343 tích hợp) cùng 35 bộ kiểm thử phía giao diện, nhưng kiểm thử đầu – cuối trên SQL Server thật mới chạy cho 2/12 module. Tính ứng dụng ở mức khả quan nhưng chưa được xác nhận bằng một kỳ vận hành thật.

---

## 3.2 Hình thức khoá luận

Báo cáo có đủ các phần chính theo yêu cầu (Report 1 đến Report 4 cùng bộ tài liệu đặc tả tách theo mục và hợp đồng API theo từng module), nhưng trình bày chưa thống nhất giữa các báo cáo do được viết ở những thời điểm khác nhau và bởi nhiều người. Một số mục còn sơ sài: phần nghiên cứu RQ1 và RQ2 chưa có báo cáo riêng; phần kiểm thử phi chức năng chưa có số liệu đo cho yêu cầu về hiệu năng khi vận hành 60 nhóm và 40 giảng viên trong 120 giây, cho ngưỡng phản hồi 2 giây của màn hình cộng tác, và cho độ phủ mã nguồn.

Sơ đồ còn thiếu hoặc chưa khớp hoàn toàn với sản phẩm: chưa có sơ đồ triển khai vì kho mã nguồn chưa có tệp cấu hình đóng gói container; danh mục thông điệp trong tài liệu đặc tả nhiều hơn số sự kiện thực tế được gửi; và bảng trạng thái khung đánh giá có giá trị "ngưng dùng" nhưng chưa chức năng nào đặt được giá trị đó. Phần tiếng Anh trong các báo cáo còn một số lỗi diễn đạt và thuật ngữ chưa thống nhất giữa bản Việt và bản Anh. Trích dẫn tài liệu tham khảo chưa đầy đủ và chưa đúng quy cách, đặc biệt ở phần cơ sở lý thuyết về tam giác hoá.

---

## 3.3 Thái độ của sinh viên

Nhóm làm việc nghiêm túc, cơ bản đúng tiến độ. Có một giai đoạn chậm là giai đoạn đặc tả – thiết kế trong tháng 10/2026, do sau Review 1 nhóm phải dựng lại toàn bộ phạm vi: phiếu đăng ký nâng lên phiên bản 1.2, số yêu cầu chức năng tăng từ 92 lên 98, và Hội đồng 1.2 cùng Hội đồng 2 được đưa vào phạm vi. Nhóm đã khắc phục trong tháng 11 — 168 trên tổng số 304 lần cập nhật mã nguồn của cả dự án rơi vào tháng này. Mức đóng góp giữa các thành viên chưa đều:

- Lê Giang (trưởng nhóm) – chịu trách nhiệm kiến trúc hệ thống; hiện thực module Tam giác hoá (thuật toán đối chiếu, ma trận đồng thuận, quyết định mốc) và module Khung đánh giá (khung, lịch sử tiêu chí, cấu hình kỳ Fall 2026); chủ biên Report 2, Report 3 và Report 4; phụ trách phần nghiên cứu RQ1 và RQ2. Đóng góp khoảng 30%.
- Lê Trần Bảo Duy – hiện thực module AI (dịch vụ đánh giá bằng mô hình ngôn ngữ, lọc định danh, kiểm soát chi phí) và module Thiết lập học thuật (kỳ, nhập dữ liệu, chuỗi 5 mốc, nhân bản kỳ); phần chấm điểm bảo vệ và chuyển hạng mục sang Hội đồng 2; kiểm thử hiệu năng và độ bền của AI. Đóng góp khoảng 28%.
- Đỗ Hoàng Quốc Phong – hiện thực module Phân tích dữ liệu (động cơ phân tích và tích hợp kho mã nguồn ngoài), module Minh chứng (tải lên, chốt, tác vụ niêm phong), module Xác thực và module Người dùng; thiết kế cơ sở dữ liệu và các sơ đồ thực thể – quan hệ; phụ trách triển khai, tích hợp liên tục và diễn tập sao lưu – phục hồi. Đóng góp khoảng 16%.
- Trương Gia Kiệt – hiện thực module Quan sát (ghi nhận quan sát, ghi buổi hội đồng, biên bản đồng thời) và module Báo cáo (bảng điều khiển, xuất báo cáo, thông báo); dựng khung giao diện và lớp gọi API dùng chung; màn hình hội đồng 45 phút; phụ trách cổng chất lượng kiểm thử đơn vị và tích hợp; mô hình ca sử dụng. Đóng góp khoảng 13%.
- Trương Hoàng Phát – hiện thực module Xếp lịch (khai báo thời gian rảnh, bộ kiểm ràng buộc, bộ xếp lịch tự động) và module Đăng ký phạm vi (phạm vi đồ án, sổ ca sử dụng, truy vết); chủ biên Report 1; biên soạn tài liệu hướng dẫn sử dụng. Đóng góp khoảng 13%.

---

## 4.1 Mức độ đạt được so với mục tiêu

Hoàn thành phần lớn mục tiêu đề ra trong đề cương, ước tính khoảng 85%.

Các chức năng cốt lõi đã xong: xác thực và phân quyền ba lớp; thiết lập học thuật và chuỗi 5 mốc đánh giá; khung đánh giá và danh mục nhận định; xếp lịch hội đồng tự động theo ràng buộc; nộp, chốt và niêm phong minh chứng; ghi nhận quan sát của hội đồng và biên bản buổi chấm; phân tích dữ liệu kho mã nguồn; đánh giá bằng AI; thuật toán tam giác hoá TRI-2 và ra quyết định mốc; xuất báo cáo và gửi thông báo.

Các phần chưa hoàn thành: kênh thời gian thực cho biên bản hội đồng, khiến ngưỡng phản hồi 2 giây chưa đạt; việc trích nội dung tài liệu đưa vào AI, khiến 5 trên 6 phép kiểm của AI hiện chỉ nhận được tên tệp; 5 trên 12 sự kiện thông báo đẩy, trong đó có hai sự kiện theo hạn chưa có tác vụ quét; khung chấm điểm SE-DEFENSE-1.2 chưa nạp dữ liệu và chưa khung nào được công bố nên chuỗi chấm điểm Hội đồng 1.2 chưa chạy trọn vẹn; kết nối SonarQube để lấy độ phủ mã nguồn; xác minh kho mã nguồn bằng GitHub App (hiện dùng token tĩnh nên chưa đọc được kho riêng tư của nhóm khác); hàng đợi gửi lại thư khi máy chủ thư lỗi; và kiểm thử đầu – cuối trên SQL Server thật cho 10 trên 12 module.

---

## 4.2 Hạn chế

Nhiều chức năng còn thiếu hoặc mới ở mức đơn giản. Kênh thời gian thực của biên bản hội đồng chưa có nên khi nhiều thành viên cùng ghi, mỗi người phải tự tải lại trang mới thấy dòng của người khác. AI chưa đọc nội dung tài liệu mà chỉ đọc tên tệp, nên 5 trên 6 phép kiểm của AI thiếu dữ liệu đầu vào và kết quả chưa phản ánh đúng chất lượng tài liệu. Cơ chế đẩy thông báo mới hoàn thiện một nửa: 5 trên 12 sự kiện chưa được gửi và chưa có tác vụ nền quét hai sự kiện theo hạn. Hệ thống chưa phân biệt sâu các định dạng tài liệu dùng chung vỏ nén. Khung đánh giá có trạng thái ngưng dùng nhưng chưa chức năng nào đặt được. Chưa có tác vụ dọn dữ liệu theo thời hạn lưu trữ.

Hệ thống còn lỗi ở một số chức năng. Nhận xét từ chối của thành viên hội đồng bị xoá khi chủ tịch chỉnh sửa rồi gửi duyệt lại, làm mất dấu vết ai đã bác quyết định và vì sao. Ảnh chụp số đo của nhóm trả về trạng thái thành công nhưng danh sách rỗng mà không nêu lý do, khiến người xem không phân biệt được là nhóm không có hoạt động hay hệ thống chưa lấy được dữ liệu. Thông điệp lỗi và thư gửi đi in theo giờ UTC, lệch 7 tiếng so với giờ hiển thị trên giao diện, dễ khiến sinh viên hiểu sai hạn nộp.

Phân quyền và bảo mật chưa đầy đủ. Tám endpoint đọc dữ liệu cấu hình chưa có đủ cả hai lớp kiểm quyền. Mã lỗi từ chối thứ ba của cơ chế phân quyền tuy được dùng ở 7 vị trí trong mã nguồn nhưng chưa có kiểm thử nào xác nhận, nên không bảo đảm được rằng dữ liệu của trụ Phân tích thực sự bị che trước thời điểm khoá đánh giá.

Tài liệu còn thiếu. Chưa có báo cáo nghiên cứu cho RQ1 và RQ2. Chưa có số liệu đo cho yêu cầu hiệu năng 60 nhóm – 40 giảng viên – 120 giây và cho ngưỡng phản hồi 2 giây. Quy trình tích hợp liên tục chưa thu thập độ phủ mã nguồn, và ba quy tắc nghiệp vụ chưa có kiểm thử nào nêu đích danh. Kho mã nguồn chưa có tệp cấu hình đóng gói container nên môi trường chưa dựng lại được tự động, việc triển khai vẫn phụ thuộc thao tác tay.

Cuối cùng, hệ thống chưa được chạy thử trọn một kỳ trên dữ liệu thật, nên tính ứng dụng mới được chứng minh trên dữ liệu dựng sẵn chứ chưa qua kiểm nghiệm vận hành.
