# Barem Council 1.1: xét điều kiện bảo vệ

**Ký hiệu:** **(a)** tài liệu trường quy định · **(b)** nhóm đã chốt trong SRS · **(c)** đề xuất, chờ GVHD duyệt.

Council 1.1 **không chấm điểm số** (a). Hội đồng xét 13 điều kiện bắt buộc và 9 tiêu chí, rồi chọn một trong bốn kết luận. Những chỗ các tài liệu nói khác nhau nằm ở phần 7.

## 1. Bốn kết luận

| Mức | Kết luận | Mã trong hệ thống | Bước tiếp theo |
| --- | --- | --- | --- |
| 1 | Được bảo vệ lần 1 | `Pass` | Vào Defense 1.2 |
| 2 | Được bảo vệ lần 1, phải chỉnh sửa và gửi lại | `PassWithRevisions` | Sửa đạt đúng hạn thì vào 1.2; trễ hạn hoặc sửa chưa đạt thành mức 4 |
| 3 | Sửa lại để bảo vệ lần 2 | `RetakeDefense2` | Sang Defense 2 |
| 4 | Không đạt, làm lại đồ án | `Redo` | Làm lại đồ án |

**Quy tắc chọn (a):** lấy mức **xấu nhất** trong các mức mà nhóm rơi vào. Hội đồng không được châm chước.

## 2. Điều kiện bắt buộc của nhóm

| Mã | Điều kiện phải đạt (a) | Cách kiểm tra (a) | Không đạt thì | Đạt | Không |
| --- | --- | --- | --- | --- | --- |
| A1 | Tài liệu và phần mềm do chính nhóm làm, từng thành viên chứng minh được | Hỏi ngẫu nhiên về mã nguồn hoặc tài liệu, đối chiếu lịch sử commit | Mức 4 | ☐ | ☐ |
| A2 | Demo được ít nhất một use case hoàn chỉnh từ đầu đến cuối | Chạy trực tiếp trong buổi | Mức 4 | ☐ | ☐ |
| A3 | Không đầu điểm OGA nào dưới 2/10 | Đối chiếu bảng điểm 7 đầu báo cáo của GVHD | Mức 4 | ☐ | ☐ |
| B1 | Hoàn thành từ 75% số use case đăng ký ở Report 3 | Đối chiếu bảng use case với Report 3 gốc; chỉ tính use case demo được | Mức 3 | ☐ | ☐ |
| B2 | Ít nhất 20 use case cỡ trung bình đã hoàn thành, mỗi use case 3–7 transaction | Đếm theo bảng đối chiếu, kiểm ngẫu nhiên 3 use case | Mức 3 | ☐ | ☐ |
| B3 | Không quá 3 lỗi logic nghiêm trọng | Phản biện đếm khi demo, có ảnh hoặc bước tái hiện | Mức 3 | ☐ | ☐ |
| B4 | Không quá 1 lỗi show-stopper | Ghi nhận khi demo: chặn đăng nhập, chặn luồng chính, treo ứng dụng | Mức 3 | ☐ | ☐ |
| B5 | OGA hiện tại từ 5/10 | Lấy từ GVHD trước buổi | Mức 3 | ☐ | ☐ |
| C1 | Đủ báo cáo, viết bằng tiếng Anh | Kiểm hồ sơ nộp | Tốt nhất là mức 2 | ☐ | ☐ |
| C2 | Cài được trên máy sạch theo tài liệu của nhóm | Phản biện tự cài trước buổi | Tốt nhất là mức 2 | ☐ | ☐ |
| C3 | Nộp slide và kịch bản demo trước buổi | Kiểm hồ sơ nộp | Tốt nhất là mức 2 | ☐ | ☐ |
| C4 | Có bảng phân công và minh chứng đóng góp | Đối chiếu commit, task, biên bản họp | Tốt nhất là mức 2 | ☐ | ☐ |
| C5 | Đủ 4–5 thành viên, tất cả có mặt | Điểm danh | Tốt nhất là mức 2 | ☐ | ☐ |

## 3. Điều kiện của từng sinh viên

Hai điều kiện này lấy từ syllabus (a), Student Guide 1.1 không nhắc tới. Chỉ sinh viên vi phạm chịu hệ quả (b).

| Mã | Điều kiện phải đạt | Không đạt thì |
| --- | --- | --- |
| S1 | OGA của sinh viên từ 5/10 | Không được bảo vệ, trượt môn |
| S2 | Dự từ 80% số buổi họp với GVHD | Không được bảo vệ |

## 4. Chín tiêu chí

Mỗi tiêu chí chọn một mức: **Đạt**, **Cần sửa** hoặc **Không đạt** (a). Cách phân mức chung (c): *Đạt* khi đủ mọi ý ở cột “Đạt khi”; *Cần sửa* khi thiếu một phần và sửa được trong hạn ngắn; *Không đạt* khi thiếu phần cốt lõi hoặc sai với sản phẩm.

| Mã | Tiêu chí | Đạt khi (a) | Dấu hiệu bị hạ mức (a) | Mức chọn |
| --- | --- | --- | --- | --- |
| TC1 | Giới thiệu đồ án và bài toán | Bài toán có thật, rõ người dùng và phạm vi, có so sánh với giải pháp đang có | | |
| TC2 | Kế hoạch và quản trị dự án | Có WBS, mốc thời gian, phân công, rủi ro, biên bản họp; kế hoạch được cập nhật theo thực tế | Commit dồn vào 2–3 tuần cuối | |
| **TC3** | **Đặc tả yêu cầu (SRS)**, trọng yếu | Đủ 20–25 use case cỡ trung bình có luồng chính và ngoại lệ, có yêu cầu phi chức năng, khớp sản phẩm | SRS mô tả hệ thống khác sản phẩm thật: Không đạt | |
| TC4 | Thiết kế phần mềm (SDD) | Có sơ đồ lớp, sơ đồ tuần tự, thiết kế dữ liệu và giao diện, khớp mã nguồn | SDD mô tả hệ thống khác sản phẩm thật: Không đạt | |
| TC5 | Kiểm thử | Có kế hoạch, test case phủ luồng ngoại lệ, unit test, kết quả pass/fail, nhật ký lỗi | Báo cáo toàn “pass”, không có nhật ký lỗi: Cần sửa | |
| TC6 | Hướng dẫn sử dụng và cài đặt | Người ngoài nhóm cài và dùng được chỉ bằng tài liệu | Phản biện không cài được: Cần sửa | |
| **TC7** | **Hiện thực và demo sản phẩm**, trọng yếu | Demo được các use case, xử lý được yêu cầu ngoài kịch bản, có bảo mật cơ bản | Phần chỉ chiếu video hoặc ảnh tính là chưa hoàn thành | |
| TC8 | Kỹ năng thuyết trình | Bố cục rõ, đúng giờ, slide tốt, mọi thành viên đều trình bày | Đọc nguyên văn slide: Cần sửa. Chỉ một người trình bày: Cần sửa hoặc Không đạt | |
| **TC9** | **Hỏi đáp và trách nhiệm cá nhân**, trọng yếu | Từng người nắm phần mình ở mức mã nguồn, hiểu tổng thể, thẳng thắn về hạn chế | Có người không giải thích được phần mang tên mình: Không đạt, đồng thời kiểm tra A1 | |

## 5. Từ mức tiêu chí ra kết luận

| Tiêu chí | Cần sửa | Không đạt | Căn cứ |
| --- | --- | --- | --- |
| TC3, TC7, TC9 (trọng yếu) | Mức 3 | Mức 3 | (a) không được mức 1; (b) nhóm hiểu là xuống mức 3 |
| TC1, TC2, TC4, TC5, TC6, TC8 | Mức 2 | Mức 3 | (b) |

TC9 xét từng người nhưng cả nhóm chịu kết quả (b).

**Ví dụ:** nhóm đạt mọi điều kiện, TC5 ở mức Cần sửa và B2 chỉ có 18 use case. TC5 cho mức 2, B2 cho mức 3, nên kết luận là mức 3: sang Defense 2.

## 6. Phiếu kết luận

| Mục | Nội dung |
| --- | --- |
| Nhóm / đề tài | |
| Mức xấu nhất rơi vào, do mục nào | |
| Kết luận của nhóm (mức 1–4) | |
| Sinh viên có kết luận riêng (A3, S1, S2) | |
| Mục **Bắt buộc** sửa và hạn nộp | |
| Mục **Khuyến nghị** | |
| Chữ ký hội đồng | |

Bảng yêu cầu chỉnh sửa gửi cho nhóm và GVHD trong 48 giờ sau buổi (a). Phản biện xác nhận phần sửa đã đạt (a).

## 7. Chỗ các tài liệu nói khác nhau, cần GVHD chốt

| Mục | Student Guide 1.1 | Tài liệu khác | File này đang theo |
| --- | --- | --- | --- |
| A1 | Mức 4 | Syllabus: chờ bảo vệ đợt 2 (mức 3) | Student Guide |
| A2 | Mức 4 | Syllabus chỉ nêu lỗi này sau buổi bảo vệ; SRS ghi là chưa chốt | Student Guide |
| A3 | Áp dụng như điều kiện của nhóm | SRS: chỉ sinh viên đó phải làm lại | Student Guide ở bảng 2; phiếu có chỗ ghi riêng từng sinh viên |
| B5 | OGA từ 5/10, không nói của nhóm hay cá nhân | Syllabus: chờ đợt 2 khi **cả nhóm** dưới 5; từng người dưới 5 theo S1 | Đọc B5 là cả nhóm dưới 5 |
| C1 | Đủ Report 1–7 | Syllabus: Report 7 nộp tuần 15; SRS chỉ yêu cầu Report 1–6 ở 1.1 | Chưa chọn, ghi “đủ báo cáo” |

## Nguồn

- *Hướng dẫn chuẩn bị buổi bảo vệ 1.1* (Student Guide): phần I, II, IV, V, VII, VIII.
- Syllabus SEP490 số 14065: §1, §6.
- SRS của nhóm: `docs/srs/36-claim-catalogue.md` (mục mang ký hiệu (b)).
