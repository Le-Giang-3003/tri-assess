# Barem Defense 1.2: bảo vệ chính thức

**Ký hiệu:** **(a)** tài liệu trường quy định · **(b)** nhóm đã chốt trong SRS · **(c)** đề xuất, chờ GVHD duyệt.

Mỗi sinh viên có điểm riêng. Đạt thì hoàn thành đồ án, không đạt thì sang Defense 2.

## 1. Điều kiện vào phòng

| Điều kiện | Áp dụng cho | Không đạt thì | Căn cứ |
| --- | --- | --- | --- |
| Kết quả 1.1 là `Pass`, hoặc `PassWithRevisions` đã sửa xong đúng hạn | Nhóm | Chưa được vào 1.2 | (b) SRS §5.5.4 |
| OGA từ 5/10, tính cả Report 7 | Sinh viên | Không được bảo vệ, trượt môn | (a) Syllabus |
| Không đầu điểm OGA nào dưới 2/10 | Sinh viên | Làm lại đồ án | (a) Syllabus |
| Dự từ 80% số buổi họp với GVHD | Sinh viên | Không được bảo vệ | (a) Syllabus |
| Nộp Report 7, slide và bộ sản phẩm cuối | Nhóm | Hội đồng quyết định có hoãn buổi hay không | Hồ sơ (a) Hướng dẫn v1.3; cách xử lý (c) |

## 2. Bảng điểm

| Mã | Thành phần | Trọng số (a) | Chấm theo (c) | Điểm sàn (c) | Tiêu chí 1.1 tương ứng |
| --- | --- | --- | --- | --- | --- |
| TDA1 | Giới thiệu đồ án | 5% | Nhóm | Không | TC1 |
| TDA2 | Kế hoạch và quản trị dự án | 5% | Nhóm | Không | TC2 |
| TDA3 | Đặc tả yêu cầu (SRS) | 15% | Nhóm | 4,0 | TC3, trọng yếu |
| TDA4 | Thiết kế phần mềm (SDD) | 10% | Nhóm | Không | TC4 |
| TDA5 | Kiểm thử | 10% | Nhóm | Không | TC5 |
| TDA6 | Tài liệu hướng dẫn | 5% | Nhóm | Không | TC6 |
| TDA7 | Hiện thực và demo sản phẩm | 35% | Từng sinh viên | 4,0 | TC7, trọng yếu |
| TDA8 | Kỹ năng thuyết trình | 5% | Từng sinh viên | Không | TC8 |
| TDA9 | Hỏi đáp | 10% | Từng sinh viên | 4,0 | TC9, trọng yếu |
|  | **Tổng** | **100%** | Nhóm 50%, cá nhân 50% |  |  |

## 3. Cách tính và điều kiện đạt

1. Mỗi thành viên hội đồng chấm từng thành phần trên thang 10.
2. Lấy trung bình điểm của các thành viên cho từng thành phần (a).
3. Điểm bảo vệ = tổng của (trọng số × điểm trung bình) (a).
4. Trung bình môn = 50% OGA + 50% điểm bảo vệ (a).

Sinh viên **đạt** khi đủ cả ba điều kiện:

- Điểm bảo vệ từ 4,0 trở lên (a).
- Trung bình môn từ 5,0 trở lên (a).
- TDA3, TDA7 và TDA9 đều từ 4,0 trở lên (c).

Các thành phần còn lại không có điểm sàn. Syllabus không quy định sàn; ba điểm sàn theo ba tiêu chí trọng yếu của Council 1.1.

## 4. Lỗi làm sinh viên không đạt dù tổng điểm cao

Ba lỗi do syllabus quy định (a). Cách ghi điểm là đề xuất (c), để điểm rơi dưới sàn 4,0.

| Mã | Lỗi | Cách ghi điểm |
| --- | --- | --- |
| K1 | Sinh viên không demo được chức năng hay use case nào | TDA7 của sinh viên đó tối đa 3,0 |
| K2 | Sinh viên không chứng minh được mình làm ra tài liệu hoặc phần mềm | TDA9 của sinh viên đó tối đa 3,0 |
| K3 | Bản nộp có hơn 3 lỗi logic rõ ràng, hoặc hơn 1 lỗi show-stopper | TDA7 của các thành viên tối đa 3,0 |

Hội đồng thống nhất có lỗi K hay không trước, rồi mọi thành viên cùng áp mức 3,0. Gian lận bị phát hiện thì cả nhóm không được bảo vệ (a), không xử lý bằng điểm.

## 5. Cách chấm từng thành phần

Mỗi ý chỉ có ba mức: đủ điểm khi đạt trọn mô tả, nửa điểm khi đạt một phần, 0 khi không có hoặc sai. Các ý trong một thành phần cộng lại bằng 10. Mục này là đề xuất (c).

### TDA1. Giới thiệu đồ án (5%)

| Ý chấm | Điểm | Đủ điểm khi |
| --- | --- | --- |
| Vấn đề có thật | 3 | Có số liệu, khảo sát hoặc trao đổi với người dùng thật |
| Người dùng | 2 | Nêu rõ ai gặp vấn đề và hiện họ xử lý ra sao |
| So sánh | 2 | Chỉ ra điểm khác với giải pháp đang có |
| Phạm vi và kết quả | 3 | Khớp phiếu đăng ký baseline, nêu rõ phần làm được và chưa làm được |

### TDA2. Kế hoạch và quản trị dự án (5%)

| Ý chấm | Điểm | Đủ điểm khi |
| --- | --- | --- |
| Kế hoạch | 3 | Có WBS, mốc thời gian, phân công và rủi ro |
| Cập nhật theo thực tế | 3 | Chỉ được mốc đã trễ, lý do và cách xử lý |
| Minh chứng | 3 | Biên bản họp, task board và lịch sử commit khớp nhau, trải đều các tuần |
| Bài học | 1 | Nêu bài học cụ thể của chính nhóm |

### TDA3. Đặc tả yêu cầu (15%, sàn 4,0)

| Ý chấm | Điểm | Đủ điểm khi |
| --- | --- | --- |
| Use case | 3 | Đủ 20–25 use case cỡ trung bình, có luồng chính và luồng ngoại lệ |
| Khớp sản phẩm | 4 | Kiểm ngẫu nhiên 3 use case, cả 3 đúng với sản phẩm đang chạy |
| Yêu cầu phi chức năng | 2 | Có ngưỡng đo được và cách kiểm chứng |
| Truy vết | 1 | Lần được từ yêu cầu sang thiết kế và test case |

### TDA4. Thiết kế phần mềm (10%)

| Ý chấm | Điểm | Đủ điểm khi |
| --- | --- | --- |
| Kiến trúc | 3 | Giải thích được lý do chọn và phương án đã loại |
| Khớp mã nguồn | 4 | Class và sequence diagram của luồng được hỏi đúng với mã nguồn |
| Dữ liệu và giao diện | 2 | ERD và thiết kế màn hình đúng với hệ thống thật |
| Trạng thái và quy trình | 1 | State machine và activity diagram đúng với luồng demo |

### TDA5. Kiểm thử (10%)

| Ý chấm | Điểm | Đủ điểm khi |
| --- | --- | --- |
| Độ phủ | 3 | Test case phủ cả luồng chính và luồng ngoại lệ |
| Chạy lại tại chỗ | 3 | Chạy một test case do hội đồng chọn, kết quả đúng như báo cáo |
| Nhật ký lỗi | 2 | Có lỗi thật, cách phát hiện, cách sửa, mức ảnh hưởng của lỗi còn lại |
| Unit test và số liệu | 2 | Unit test chạy được, số liệu Report 5 và Report 7 khớp nhau |

### TDA6. Tài liệu hướng dẫn (5%)

| Ý chấm | Điểm | Đủ điểm khi |
| --- | --- | --- |
| Cài đặt | 4 | Cài được trên máy sạch, chỉ dùng tài liệu |
| Hướng dẫn sử dụng | 4 | Có hướng dẫn cho từng vai trò, đúng màn hình hiện tại |
| Tài khoản và dữ liệu mẫu | 2 | Đủ tài khoản cho từng quyền và dữ liệu để demo |

### TDA7. Hiện thực và demo sản phẩm (35%, sàn 4,0)

| Ý chấm | Điểm | Đủ điểm khi |
| --- | --- | --- |
| Workflow hoàn chỉnh | 3 | 1–2 workflow chạy từ đầu đến cuối, nhiều vai trò, trên bản build đã nộp |
| Ngoài kịch bản | 2 | Chạy đúng luồng ngoại lệ và một use case do hội đồng chọn |
| Độ ổn định | 1 | Không phát sinh lỗi logic hay show-stopper khi demo |
| Phân quyền và đầu vào | 1 | Chặn được truy cập trái quyền và dữ liệu sai |
| Phần cá nhân | 3 | Sinh viên tự demo được chức năng mình phụ trách, có commit tương ứng |

Bốn ý đầu cho điểm chung cả nhóm, ý cuối chấm riêng từng người. Video hoặc ảnh chụp không thay cho demo trực tiếp.

### TDA8. Kỹ năng thuyết trình (5%)

| Ý chấm | Điểm | Đủ điểm khi |
| --- | --- | --- |
| Nội dung | 4 | Rõ, đúng trọng tâm, người nghe theo được |
| Cách nói | 2 | Không đọc nguyên văn slide |
| Thời lượng | 2 | Nằm trong thời gian được giao |
| Slide | 2 | Phần mình phụ trách ngắn gọn, sơ đồ đọc được |

Sinh viên không trình bày phần nào thì TDA8 bằng 0.

### TDA9. Hỏi đáp (10%, sàn 4,0)

| Ý chấm | Điểm | Đủ điểm khi |
| --- | --- | --- |
| Phần mình phụ trách | 4 | Mở mã nguồn và giải thích đúng luồng chạy |
| Tổng thể | 2 | Hiểu phần của người khác nối với phần mình ra sao |
| Cách trả lời | 2 | Trả lời thẳng, có dẫn chứng từ sản phẩm |
| Trách nhiệm | 2 | Tự nêu hạn chế, không đổ lỗi cho thành viên khác |

## 6. Phiếu chấm

Mỗi thành viên hội đồng điền một phiếu.

**Điểm chung của nhóm**

| Mã | Thành phần | Trọng số | Điểm /10 | Ghi chú |
| --- | --- | --- | --- | --- |
| TDA1 | Giới thiệu đồ án | 5% | | |
| TDA2 | Kế hoạch và quản trị dự án | 5% | | |
| TDA3 | Đặc tả yêu cầu (SRS) | 15% | | |
| TDA4 | Thiết kế phần mềm (SDD) | 10% | | |
| TDA5 | Kiểm thử | 10% | | |
| TDA6 | Tài liệu hướng dẫn | 5% | | |

**Điểm từng sinh viên**

| Mã | Thành phần | Trọng số | SV1 | SV2 | SV3 | SV4 | SV5 |
| --- | --- | --- | --- | --- | --- | --- | --- |
| TDA7 | Hiện thực và demo sản phẩm | 35% | | | | | |
| TDA8 | Kỹ năng thuyết trình | 5% | | | | | |
| TDA9 | Hỏi đáp | 10% | | | | | |
| | Lỗi K1, K2, K3 (nếu có) | | | | | | |

**Tổng hợp** (sau khi lấy trung bình các thành viên hội đồng)

| | SV1 | SV2 | SV3 | SV4 | SV5 |
| --- | --- | --- | --- | --- | --- |
| Điểm bảo vệ (từ 4,0) | | | | | |
| OGA (từ 5,0) | | | | | |
| Trung bình môn (từ 5,0) | | | | | |
| Thành phần dưới sàn 4,0 | | | | | |
| Kết quả: Đạt / Sang Defense 2 | | | | | |

## 7. Ví dụ

Số liệu giả định. A và B cùng nhóm nên TDA1–TDA6 giống nhau.

| | TDA1 | TDA2 | TDA3 | TDA4 | TDA5 | TDA6 | TDA7 | TDA8 | TDA9 | Điểm bảo vệ | OGA | Trung bình môn | Kết quả |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| A | 8,0 | 7,0 | 7,5 | 7,0 | 6,5 | 8,0 | 7,5 | 8,0 | 7,0 | 7,35 | 7,0 | 7,18 | Đạt |
| B | 8,0 | 7,0 | 7,5 | 7,0 | 6,5 | 8,0 | **3,5** | 7,0 | **3,0** | 5,50 | 6,0 | 5,75 | Sang Defense 2, vì TDA7 và TDA9 dưới sàn |

Nếu OGA là 5,2 và điểm bảo vệ là 4,5 thì trung bình môn chỉ 4,85: không đạt, dù điểm bảo vệ đã qua 4,0.

## 8. Cần GVHD chốt

| Câu hỏi | Đề xuất |
| --- | --- |
| Có đặt điểm sàn không? | Sàn 4,0 cho TDA3, TDA7, TDA9 |
| TDA1–TDA6 có được chấm một điểm chung cả nhóm? | Có |
| Điểm bảo vệ từ 4,0 nhưng trung bình môn dưới 5,0 thì có được sang Defense 2? | Có |
| Lỗi K1–K3 có được sang Defense 2? | Có |
| Mỗi nhóm có bao nhiêu phút? | Theo syllabus: khoảng 30 phút trình bày, 60 phút demo và hỏi đáp |

## Nguồn

- Syllabus SEP490 số 14065: §1, §6.
- *Đề xuất barem Defense 1.2 và Defense 2*, bản ngày 26/12/2026.
- *Hướng dẫn chuẩn bị buổi bảo vệ 1.1*: phần IV, V, VI (nguồn của các ý chấm).
