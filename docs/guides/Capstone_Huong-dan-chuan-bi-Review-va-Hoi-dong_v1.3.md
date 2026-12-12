# Chuẩn bị cho Review 1, Review 2 và Hội đồng 1.1–1.2

> **Nguồn:** `Capstone_Huong-dan-chuan-bi-Review-va-Hoi-dong_v1.3.pdf`  
> **Cách chuyển đổi:** Trích xuất theo thứ tự từng trang PDF; giữ nguyên nội dung văn bản, số liệu, tiêu đề và thứ tự các dòng. Bảng được giữ dưới dạng văn bản theo dòng để hạn chế thất lạc ô/cột trong quá trình trích xuất.

---

## Trang PDF 1/24

C A P STO N E P R O J EC T  · N G À N H K Ỹ T H UẬT P H ẦN M ỀM  · TÀ I L I ỆU T H A M K H ẢO
Chuẩn bị cho Review 1, Review 2
và Hội đồng 1.1 – 1.2
Nội dung cần chuẩn bị ở từng mốc, danh mục sơ đồ UML trong các Report và quy tắc vẽ UML
theo chuẩn UML 2.5.

Phiên bản 1.3   Ban hành 09/2026    Người biên soạn: GVHD    Đối tượng: các nhóm sinh viên



  DISCLAIMER — MIỄN TRỪ TRÁCH NHIỆM
     Đây là tài liệu tham khảo do giảng viên hướng dẫn biên soạn nhằm giúp các nhóm chuẩn bị tốt hơn cho các buổi
      Review và Hội đồng. Tài liệu không phải văn bản quy định chính thức của Nhà trường hay Khoa KTPM.
      Khi có khác biệt, căn cứ cuối cùng là thông báo chính thức của Khoa KTPM, quy chế của Nhà trường và bộ template
      Capstone Project (Report 1–7, Project Tracking, Test Report) đang hành dụng.
      Các gợi ý về số lượng slide, thời lượng trình bày, cách tổ chức hồ sơ… mang tính khuyến nghị, không phải tiêu chí
     chấm điểm. Tiêu chí đánh giá chính thức nằm trong Syllabus (Assessment Matrix).
       Ví dụ minh họa được trích từ tài liệu mẫu của một đồ án đã thực hiện, chỉ nhằm minh họa cách trình bày. Nhóm
     không sao chép nội dung và tự chịu trách nhiệm về tính chính xác của tài liệu mình nộp.
      Thời gian, phòng và thứ tự trình bày của từng nhóm theo file lịch Excel do Khoa KTPM phát hành; tài liệu này không
      thay thế file lịch đó.


01 Bốn mốc đánh giá — nhìn tổng thể

                THỜI
 MỐC          GIAN     MỤC TIÊU                                     TRỌNG TÂM HỒ SƠ

 Review 1       Tuần 4–5    Xác định phạm vi đề tài phù hợp với số lượng thành viên      Slides tổng quan (Context,
                             và mục tiêu đề tài                                        Problems, FR, NFR); Report 1–2
                                                                                   (nếu có); phiếu đăng ký v1.1

 Review 2       Tuần 8–9   Đánh giá, cho ý kiến chuyên môn và khuyến nghị điều      Document 1–4 + sơ đồ thiết kế;
                              chỉnh nội dung Software Design Document (SDD)            Product/Tech; Bảng đóng góp
                                                                  Week 1–8; danh sách Demo
                                                                                Workflows

 Hội đồng 1.1    Tuần 14     Xác định sản phẩm và tài liệu có đạt yêu cầu theo phiếu     Đầy đủ Report 1–6, bộ sản phẩm,
                          đăng ký, SRS và Design kèm theo                    demo

 Hội đồng 1.2    Tuần 15    Bảo vệ chính thức trước Hội đồng                         Report 7, slide bảo vệ, demo, Q&A

Nhóm không đạt ở Hội đồng 1.1 hoặc 1.2 chuyển sang Hội đồng 2 (khoảng 4 tuần sau tuần 15, học kỳ kế tiếp).

   Nguyên tắc xuyên suốt
  Mọi thứ nhóm trình bày ở một mốc phải truy vết được về phiếu đăng ký đề tài: tính năng trong slide → use case trong
   SRS → thiết kế trong SDD → test case trong Report 5 → kịch bản demo trước Hội đồng. Hội đồng 1.1 đối chiếu chính xác
   theo chuỗi này.





Capstone Project · Chuẩn bị Review & Hội đồng · v1.3 · Tài liệu tham khảo                                                                 Trang 1/24

---

## Trang PDF 2/24

02 Các phiên bản của Phiếu đăng ký đề tài

Phiếu đăng ký đề tài là văn bản gốc mà Hội đồng 1.1 dùng để đối chiếu sản phẩm và tài liệu. Vì phiếu được điều chỉnh
vài lần trong nửa đầu học kỳ, nhóm phải quản lý phiên bản rõ ràng và ghi lại mọi thay đổi bằng Record of Changes
ngay trong phiếu — giống cách các Report 1–7 đang làm.



           v1.0                        v1.1                  Review 1               v1.2 · v1.3 …           Bản chính thức
                                                                                                                          chốt trước cuối tuần 6   GVHD nộp · Trường duyệt      nhóm cập nhật · tuần 1–3             tuần 4–5                gửi lại sau Review 1
                                                                                                            không đổi đến hết kỳ

                              nộp kèm hồ sơ Review 1                                    theo biên bản góp ý         căn cứ cho Hội đồng 1.1




                AI TẠO · KHI
 PHIÊN BẢN   NÀO            NỘI DUNG VÀ ĐIỀU KIỆN

 v1.0       GVHD nộp, Nhà   Bản đăng ký đã được phê duyệt. Giữ nguyên, không sửa lên file này. Mọi phiên bản sau đều
 bản gốc      trường duyệt       là bản sao có đánh số mới và phải nằm trong mục tiêu đã được duyệt ở v1.0.
             đầu học kỳ

 v1.1       Nhóm · GVHD   Nhóm điều chỉnh, cập nhật sau khi làm việc với GVHD: chi tiết hóa danh sách chức năng và
            xem trước       yêu cầu phi chức năng, bổ sung mục Out of scope, cập nhật danh sách thành viên và vai trò,
              tuần 1–3, nộp    làm rõ sản phẩm bàn giao. Đây là bản mà 2 giảng viên phản biện đọc ở Review 1.
              cùng hồ sơ
              Review 1

  v1.2, v1.3   Nhóm · GVHD    Bản chỉnh sửa theo biên bản góp ý của Review 1: cắt hoặc hoãn tính năng, điều chỉnh phạm
 …            xác nhận             vi, bổ sung ràng buộc. Mỗi lần gửi lại tăng một số sau dấu chấm. Trong Record of Changes
 bản gửi lại    tuần 5–6         phải ghi rõ góp ý nào dẫn đến thay đổi nào.

 Bản chính   GVHD xác nhận   Là phiên bản v1.x cuối cùng, được đánh dấu trạng thái Approved – Baseline kèm ngày
 thức       chậm nhất cuối   chốt trong Record of Changes. Bản này không thay đổi trong suốt phần còn lại của Capstone
 baseline      tuần 6            Project và là căn cứ đối chiếu ở Review 2, Hội đồng 1.1, 1.2 và Hội đồng 2.

Record of Changes trong phiếu đăng ký
Chèn bảng sau vào đầu phiếu đăng ký, ngay trước mục 1 (Register information for supervisor), theo đúng quy ước
A/M/D đang dùng trong các Report của Nhà trường:

                           A*, M,
 VERSION   DATE       D        IN CHARGE     CHANGE DESCRIPTION                          REFERENCE

 1.0       29/08/2026    A    GVHD         Bản đăng ký gốc được Nhà trường phê duyệt       Quyết định giao
                                                                                     đề tài

 1.1       …/…/2026   M    Nhóm trưởng   Bổ sung 5 yêu cầu phi chức năng đo được; làm rõ   Họp GVHD tuần 3
                                       mục Out of scope; cập nhật vai trò thành viên

 1.2       …/…/2026    M, D   Nhóm trưởng   Bỏ FR-12, FR-13 do vượt phạm vi 5 thành viên; gộp   Biên bản Review 1
                                                 FR-07 và FR-08; bổ sung ràng buộc dữ liệu mẫu

 1.2       …/…/2026   —    GVHD         Approved – Baseline. Chốt phạm vi đề tài, áp dụng   Xác nhận cuối
                                            đến hết Capstone Project                         tuần 6

* A – Added · M – Modified · D – Deleted. Mỗi dòng mô tả một thay đổi có ý nghĩa với phạm vi đề tài; không ghi các sửa lỗi chính tả hay
định dạng.




Capstone Project · Chuẩn bị Review & Hội đồng · v1.3 · Tài liệu tham khảo                                                                 Trang 2/24

---

## Trang PDF 3/24

Quy tắc sử dụng
  Một người chỉnh sửa: nhóm trưởng là người duy nhất cập nhật phiếu; các thành viên góp ý qua kênh của nhóm
   để tránh nhiều bản song song.
   Đặt tên file theo phiên bản: <MãĐềTài>_Phieu-dang-ky_v1.2.docx , kèm bản PDF cùng tên. Lưu toàn bộ các
   phiên bản trong thư mục tài liệu của nhóm (không xóa bản cũ) để chứng minh quá trình điều chỉnh.
   Luôn dẫn chiếu phiên bản: Report 1–7, slide Review 2 và slide bảo vệ đều ghi rõ đang bám theo phiếu đăng ký
   phiên bản nào, ngày nào.
   Sau khi chốt baseline: nếu thực tế triển khai khác với phiếu, nhóm không sửa phiếu mà giải trình bằng văn bản
   (biên bản họp với GVHD, bảng giải trình nộp kèm hồ sơ Hội đồng 1.1), nêu rõ phần nào không làm được và lý do.
   Thay đổi lớn (đổi tên đề tài, đổi hướng giải pháp, thay đổi thành viên) vượt quá phạm vi điều chỉnh thông thường:
  GVHD báo cáo Khoa KTPM để xử lý theo quy định, không tự cập nhật trong phiếu.

   Lỗi thường gặp
   Sửa đè lên file v1.0 nên không còn bản gốc để đối chiếu · không có Record of Changes nên không chứng minh được thay
   đổi nào là do góp ý của Review 1 · mỗi thành viên giữ một bản khác nhau · tiếp tục sửa phiếu sau tuần 6 để “khớp” với
   sản phẩm — đây là lỗi bị Hội đồng 1.1 đánh giá nặng.





Capstone Project · Chuẩn bị Review & Hội đồng · v1.3 · Tài liệu tham khảo                                                                 Trang 3/24

---

## Trang PDF 4/24

03 Review 1 — Phạm vi đề tài

  Yêu cầu theo thông báo của Khoa KTPM                                     Tuần 4 – 5 · Offline
  Mục tiêu: giúp nhóm xác định được phạm vi đề tài phù hợp với số lượng thành viên và mục tiêu của đề tài.

       Slides tổng quan về đề tài, gồm: Ngữ cảnh của dự án (Context) · Vấn đề cần giải quyết (Problems) · Danh
      sách các tính năng cần có (Functional Requirements) · Danh sách các yêu cầu phi chức năng (Non-Functional
      Requirements).
      Report 1 – Project Introduction và Report 2 – Project Management Plan theo mẫu Capstone Project của
     Nhà trường (nếu có).


Cấu trúc slide gợi ý (12–15 slide)

 SLIDE   NỘI DUNG                CẦN THỂ HIỆN

   1     Trang bìa                    Tên đề tài (EN/VN), mã đề tài, GVHD, danh sách thành viên và vai trò

  2–3    Context                       Bối cảnh lĩnh vực, đối tượng người dùng, quy trình hiện tại; nếu có căn cứ pháp lý/tiêu
                                   chuẩn ngành thì trích dẫn rõ

  4–5   Problems                  2–4 vấn đề cốt lõi, mỗi vấn đề kèm bằng chứng (khảo sát, phỏng vấn, số liệu, hệ thống
                                       hiện có); nêu rõ vấn đề nào phần mềm giải quyết được

   6      Existing systems             2–3 giải pháp đang có, so sánh và chỉ ra khoảng trống mà đề tài nhắm tới

   7     Solution overview        Mô tả giải pháp 3–5 dòng, kèm sơ đồ ngữ cảnh (context diagram) với các bên liên
                                  quan

  8–10   Functional Requirements     Nhóm tính năng theo actor/role, đánh mã (FR-01…); phân biệt rõ Must-have / Should-
                                    have / Nice-to-have

   11    Use Case Diagram           Sơ đồ use case mức tổng quan (khuyến nghị) để hội đồng thấy ranh giới hệ thống

   12    Non-Functional             Bảo mật, hiệu năng, khả dụng, triển khai, chuẩn dữ liệu… viết dưới dạng đo được
         Requirements

   13    Out of scope               Danh sách những gì không làm — phần quan trọng nhất để chốt phạm vi

   14     Effort & phân công          Ước lượng khối lượng theo tính năng, số thành viên, phân công sơ bộ

   15    Kế hoạch                Mốc chính đến tuần 15, công nghệ dự kiến

Cách viết yêu cầu để hội đồng đánh giá được phạm vi
   Chức năng viết theo hành vi của actor: “Project Manager tạo bid package và gán đối tác kèm thông tin hợp đồng”,
   không viết “Quản lý dự án” chung chung.
   Phi chức năng viết theo ngưỡng đo được: “Danh sách 1.000 tài liệu tải xong dưới 2 giây ở môi trường staging”,
   không viết “hệ thống phải nhanh”.
   Gắn mỗi tính năng với một actor và một giá trị; tính năng không gắn được với actor nào thường là tính năng thừa.
  Ước lượng thô theo tính năng (S/M/L hoặc man-day) rồi đối chiếu với số thành viên × số tuần còn lại. Đây là căn
   cứ chính khi hội đồng đề nghị cắt bớt scope.





Capstone Project · Chuẩn bị Review & Hội đồng · v1.3 · Tài liệu tham khảo                                                                 Trang 4/24

---

## Trang PDF 5/24

Lỗi thường gặp ở Review 1
  Phạm vi quá rộng so với 4–5 thành viên · nhầm tính năng với màn hình · không có mục Out of scope · yêu cầu phi chức
   năng chung chung · chưa khảo sát hệ thống hiện có · slide liệt kê công nghệ nhiều hơn nghiệp vụ · chưa xác định được ai
    là người dùng thật của sản phẩm.

Sau Review 1
   Ghi lại toàn bộ góp ý vào biên bản; nhóm thống nhất với GVHD danh mục tính năng giữ – cắt – hoãn.
   Nếu có điều chỉnh, gửi lại phiếu đăng ký ở phiên bản mới (v1.2, v1.3…) kèm Record of Changes, chậm nhất cuối
   tuần 6; xem mục 02.
   Phiên bản được GVHD xác nhận Approved – Baseline là căn cứ để Hội đồng 1.1 đối chiếu và không thay đổi
   đến hết học kỳ.





Capstone Project · Chuẩn bị Review & Hội đồng · v1.3 · Tài liệu tham khảo                                                                 Trang 5/24

---

## Trang PDF 6/24

04 Review 2 — Software Design Document

  Yêu cầu theo thông báo của Khoa KTPM                                     Tuần 8 – 9 · Offline
  Mục tiêu: đánh giá, cho ý kiến chuyên môn và đưa ra khuyến nghị điều chỉnh đối với các nội dung trong tài liệu
   Software Design Document (SDD). Hồ sơ gồm bốn phần: Document — Product/Tech — Team Contribution —
   Danh sách Demo Workflows sẽ trình diễn ở Hội đồng 1.1.


4.1 Phần Document

 NỘI DUNG YÊU CẦU             CẦN CHUẨN BỊ CỤ THỂ

 Document 1–4                     Report 1 (Project Introduction), Report 2 (Project Management Plan), Report 3 (SRS),
                                   Report 4 (SDD) theo template Nhà trường, đã cập nhật theo góp ý Review 1

 System Overview Diagrams        Sơ đồ kiến trúc tổng thể: các sub-system, hệ thống ngoài, quan hệ và giao thức giữa
 Tổng quan kiến trúc hệ thống       chúng (UML Component Diagram); kèm sơ đồ triển khai (Deployment) nếu kiến trúc có
                                   nhiều môi trường. Mỗi khối phải có phần giải thích.

  Logical ERD và Database          ERD mức logic và thiết kế cơ sở dữ liệu mức vật lý kèm bảng mô tả từng bảng theo mẫu
                                   Report 4 mục 2. Phân biệt ba mức Conceptual – Logical – Physical như bảng ngay bên
                                     dưới.

 State machine diagrams          Mỗi thực thể nghiệp vụ chính có vòng đời trạng thái (ví dụ: tài liệu, yêu cầu phê duyệt,
 cho các main entity                  phiếu, đơn hàng…) cần một sơ đồ máy trạng thái: các trạng thái, sự kiện chuyển, điều
                                      kiện canh (guard), hành động kèm theo

  Activity Diagrams / Flowcharts     Mỗi luồng nghiệp vụ chính của toàn hệ thống một sơ đồ, có phân làn (swimlane) theo
 cho các luồng nghiệp vụ chính        actor để thấy ai làm gì. Theo yêu cầu của Khoa KTPM: mô tả đến mức nghiệp vụ hoàn
                                     thành, không đi vào luồng xử lý chi tiết bên trong ứng dụng.

Ba mức mô hình dữ liệu: Conceptual → Logical → Physical
Yêu cầu “Logical ERD và Database” ở Review 2 nằm giữa một chuỗi ba mức. Nhóm cần phân biệt rõ, vì đây là chỗ hay
bị hội đồng nhắc nhất: nhiều nhóm vẽ thẳng sơ đồ bảng của cơ sở dữ liệu rồi gọi đó là ERD mức logic.

 MỨC          TRẢ LỜI CÂU HỎI        THÀNH PHẦN BẮT BUỘC                        KHÔNG ĐƯA VÀO

 Conceptual    Hệ thống quản lý những   Thực thể đặt tên theo ngôn ngữ nghiệp vụ (Project,      Thuộc tính chi tiết,
 ERD            thực thể nghiệp vụ nào    Document, Approval…), quan hệ có tên và bản số, một    khóa chính/khóa
 SRS 3.1.5 · từ    và chúng liên quan với      vài thuộc tính định danh; kèm bảng Entities Description    ngoại, kiểu dữ liệu,
 Review 1       nhau ra sao?                                                            bảng kỹ thuật (log,
                                                                                                            session, cache)

  Logical ERD    Dữ liệu được tổ chức     Đầy đủ thuộc tính nghiệp vụ, khóa định danh (business    Kiểu dữ liệu cụ thể của
 nộp ở Review    thế nào, độc lập với hệ     key), quan hệ nhiều–nhiều đã phân rã thành thực thể    DBMS, index, partition,
 2             quản trị CSDL sẽ dùng?     trung gian, ràng buộc nghiệp vụ, chuẩn hóa tới 3NF,      sequence, tên bảng
                                         thực thể con/kế thừa nếu có                                 viết tắt kiểu kỹ thuật

  Physical      Mô hình được cài đặt      Tên bảng và cột thật, kiểu dữ liệu và độ dài, PK/FK, NOT  —
 Database       thế nào trên DBMS đã     NULL, UNIQUE, DEFAULT, index, ràng buộc toàn vẹn,
 Report 4 mục   chọn?                  bảng kỹ thuật cần cho vận hành; kèm bảng mô tả từng
 2 + script                              bảng

   Truy vết ba mức: mỗi thực thể ở Conceptual phải tìm được ở Logical và ánh xạ được sang bảng ở Physical. Chỗ nào
   lệch — gộp bảng, tách bảng, cố tình phi chuẩn hóa để tăng tốc độ — phải ghi rõ lý do trong Report 4.



Capstone Project · Chuẩn bị Review & Hội đồng · v1.3 · Tài liệu tham khảo                                                                 Trang 6/24

---

## Trang PDF 7/24

Một hệ ký hiệu duy nhất cho cả ba mức (khuyến nghị crow’s foot) và cùng một công cụ, để hội đồng đối chiếu
   nhanh.
   Trạng thái của thực thể xuất hiện ở Logical dưới dạng thuộc tính status, và phải có State Machine Diagram tương
   ứng với đúng danh sách giá trị đó.
    Lỗi hay gặp: bỏ qua mức Conceptual · đặt tên bảng kỹ thuật ngay ở mức Conceptual · giữ nguyên quan hệ nhiều–
   nhiều ở mức Logical · thiếu bản số ở hai đầu quan hệ · sơ đồ vật lý không khớp database script nộp kèm.

  Ranh giới “nghiệp vụ” và “kỹ thuật” trong Activity Diagram
  Nên có: người dùng gửi hồ sơ → hệ thống kiểm tra điều kiện → người duyệt phê duyệt/từ chối → hệ thống cập nhật
   trạng thái và thông báo. Không nên có: gọi API nào, hàm nào, truy vấn bảng nào, xử lý try/catch ra sao — phần đó thuộc
   Sequence Diagram trong mục Detailed Design.


4.2 Phần Product / Tech

 DANH MỤC                      TRÌNH BÀY DƯỚI DẠNG BẢNG, MỖI DÒNG GHI RÕ

 Dịch vụ bên thứ ba                Tên dịch vụ · mục đích sử dụng · gói/chi phí · giới hạn (quota, rate limit) · rủi ro và phương
  Authentication, Storage, AI APIs…    án thay thế nếu dịch vụ không khả dụng

 Công nghệ phát triển              Tên và phiên bản cụ thể · lý do chọn · thành viên phụ trách · mức độ thành thạo hiện tại
 Front-end, Back-end, Mobile,        của nhóm
 Database

 Quản lý mã nguồn & DevOps        GitHub/GitLab/Azure DevOps: đường dẫn repository · quy ước nhánh (branching) · quy
                                        tắc commit và pull request · pipeline CI/CD (nếu có) · nơi lưu tài liệu

 Môi trường triển khai            Dev / Staging / Production: hạ tầng, URL, cách truy cập, dữ liệu mẫu, tài khoản demo cho
                                 từng role

4.3 Phần Team Contribution & Effort Tracking (Week 1 → Week 8)

Bảng tổng hợp tỷ lệ đóng góp của các thành viên, dùng để đối chiếu trong buổi Review 2 nhằm đánh giá tính công
bằng, tiến độ và mức độ tham gia. Mẫu trình bày:

                                                               MAN-
 HỌ TÊN · MSSV    VAI TRÒ      DEVELOPMENT        DOCUMENTATION     HOUR    %      GHI CHÚ KẾT QUẢ

 Nguyễn Văn A    Team Leader   Module Auth, phân      Report 2, mục 1.1–1.3     120     22%   Hoàn thành, đã
 SE1800xx                     quyền theo folder       Report 4                              merge nhánh main

 Trần Thị B       BA / Tester    Màn hình quản lý tài     Report 3 mục 2–3,        105     19%   Đang hoàn thiện
 SE1800yy                             liệu                        test plan                                        test case M03

                                                                   Tổng     545    100%

   Số giờ phải khớp với bằng chứng: commit log, issue/task trên công cụ quản lý, lịch sử chỉnh sửa tài liệu, biên bản
   họp tuần. Hội đồng có thể yêu cầu mở repository để đối chiếu.
   Chênh lệch lớn giữa các thành viên cần được giải thích trong ghi chú, kèm phương án cân bằng ở các tuần còn lại.
   Nên kèm biểu đồ tiến độ theo tuần (số giờ hoặc số task hoàn thành) và cập nhật Project Tracking (WBS, Issues,
   Defects, Q&A).





Capstone Project · Chuẩn bị Review & Hội đồng · v1.3 · Tài liệu tham khảo                                                                 Trang 7/24

---

## Trang PDF 8/24

4.4 Danh sách Demo Workflows cho Hội đồng 1.1

Ở Review 2, ngoài tài liệu thiết kế, nhóm phải liệt kê và chốt các workflow sẽ demo ở Hội đồng 1.1. Danh sách này
gắn liền với danh sách tính năng bắt buộc: hội đồng sẽ dựa vào đúng các workflow đã chốt để đánh giá sản phẩm, nên
nhóm biết trước phải hoàn thành gì đến tuần 13.

Cách chọn workflow
   Từ 4 đến 7 workflow cho toàn hệ thống — đủ để bao phủ giá trị cốt lõi, không dàn trải theo menu.
   Mỗi workflow là một chuỗi nghiệp vụ hoàn chỉnh: bắt đầu từ một sự kiện của người dùng, đi qua các bước xử lý
   và phê duyệt, kết thúc bằng một kết quả quan sát được (trạng thái mới, tài liệu được ký, thông báo gửi đi).
   Bao phủ toàn bộ main actor: mỗi vai trò chính phải xuất hiện ở ít nhất một workflow.
   Đi qua vòng đời trạng thái của các main entity đã vẽ State Machine; nêu rõ workflow nào chạm tới trạng thái nào.
   Có ít nhất một workflow chứa nhánh ngoại lệ (từ chối, trả lại, hết hạn, dữ liệu không hợp lệ) và một workflow có
   nhiều vai trò cùng tham gia.
   Workflow có tính năng AI (nếu có) phải nằm trong danh sách, kèm trường hợp mô hình trả kết quả không đúng.

Bảng đăng ký Demo Workflows — nộp ở Review 2, cập nhật trước Hội đồng 1.1

                                              TÍNH NĂNG BẮT BUỘC LIÊN QUAN · KẾT QUẢ      THỜI     NGƯỜI
  ID     WORKFLOW          ACTORS        QUAN SÁT ĐƯỢC                        LƯỢNG   DEMO

 WF-     Khởi tạo dự án và      Admin, Project    FR-01, FR-02, FR-05 · dự án được tạo, thành viên        3’     A
 01      phân quyền thành     Manager        nhận được lời mời và truy cập đúng phạm vi
           viên

 WF-      Tải tài liệu lên và       Member,          FR-08, FR-09, FR-11 · tài liệu chuyển trạng thái          5’     B
 02       trình duyệt phê duyệt   Reviewer       WIP → Shared → Published, có lịch sử phiên bản

 WF-    Từ chối và yêu cầu      Reviewer,         FR-11, FR-12 · tài liệu quay lại trạng thái trước,          3’     B
 03      chỉnh sửa (nhánh     Member         người nộp nhận thông báo kèm lý do
          ngoại lệ)

 WF-     Tra cứu và xuất báo      Project           FR-18, FR-20 · báo cáo đúng số liệu, xuất được          3’     C
 04      cáo                 Manager         tệp

Ví dụ minh họa. Nhóm thay bằng workflow của đề tài mình, giữ nguyên các cột.

  Mỗi workflow phải truy vết được
  Một workflow trong danh sách ↔ một Activity Diagram có swimlane trong Report 4 ↔ nhóm test case tương ứng
   trong Report 5 ↔ một mục trong User Manual (Report 6) ↔ một slide demo ở Hội đồng 1.1. Thiếu mắt xích nào, hội
   đồng sẽ hỏi ngay ở mắt xích đó.

  Kèm theo mỗi workflow: tiền điều kiện và dữ liệu mẫu (tài khoản nào, dữ liệu nào đã có sẵn) để buổi demo không
   mất thời gian nhập liệu.
   Tổng thời lượng demo dự kiến nên nằm trong khoảng 12–18 phút; ghi rõ workflow nào sẽ rút gọn nếu hội đồng
   yêu cầu.
   Sau Review 2, danh sách này chỉ được thay đổi khi có ý kiến của GV phản biện hoặc GVHD, ghi lại trong biên bản
   họp tuần.





Capstone Project · Chuẩn bị Review & Hội đồng · v1.3 · Tài liệu tham khảo                                                                 Trang 8/24

---

## Trang PDF 9/24

Lỗi thường gặp ở Review 2
  SDD chỉ có kiến trúc mà thiếu class/sequence cho tính năng chính · ERD logic lẫn với ERD vật lý · thực thể có trường trạng
   thái nhưng không có state machine · activity diagram vẽ như flowchart lập trình, không có swimlane · sơ đồ vẽ mỗi người
  một công cụ, ký hiệu không thống nhất · tên class/bảng/thực thể khác nhau giữa SRS và SDD · bảng đóng góp làm đối
   phó, không khớp commit log.





Capstone Project · Chuẩn bị Review & Hội đồng · v1.3 · Tài liệu tham khảo                                                                 Trang 9/24

---

## Trang PDF 10/24

05 Hội đồng 1.1 — Đầy đủ tài liệu và demo sản phẩm

  Hội đồng xác định điều kiện được bảo vệ                                 Tuần 14 · 3 thành viên
   Đối chiếu sản phẩm và tài liệu với phiếu đăng ký đề tài (bản chốt cuối tuần 6), SRS, Design và danh sách tính
   năng bắt buộc đã thống nhất ở Review 2.


Bộ hồ sơ nộp

 THÀNH PHẦN           YÊU CẦU

 Report 1 – 2            Bản cập nhật cuối, có mục Record of Changes ghi rõ các lần chỉnh sửa

 Report 3 – SRS           Đầy đủ actor, use case, system functional overview (screen flow, screen descriptions, screen
                              authorization, non-screen functions, ERD), chi tiết từng function, NFR, business rules, message list

 Report 4 – SDD           System architecture, package diagram, database design, detailed design (class + sequence) cho các
                              tính năng bắt buộc; bổ sung state machine và activity diagram đã trình bày ở Review 2

 Report 5 – Test             Test documentation (scope, strategy, plan) và file Test Report: danh sách test case theo module, kết
                       quả qua các round, thống kê Passed/Failed/Pending/N/A, defect list

 Report 6 – User Guides     Deliverable package, hướng dẫn cài đặt, user manual theo luồng nghiệp vụ

 Sản phẩm                Source code + database script chạy được, hệ thống đã deploy, tài khoản demo cho từng role, dữ
                                liệu mẫu đủ để diễn tả nghiệp vụ

 Hồ sơ đối chiếu           Phiếu đăng ký bản baseline (kèm Record of Changes đầy đủ từ v1.0), biên bản Review 1 và Review
                                2, bảng giải trình các góp ý đã xử lý, bảng đóng góp cập nhật đến tuần 13

Chuẩn bị demo
    Viết kịch bản demo theo luồng nghiệp vụ, không demo theo menu. Mỗi kịch bản đi hết một vòng đời: tạo → xử lý
  → phê duyệt → kết thúc, thể hiện được việc chuyển trạng thái trong state machine đã thiết kế.
   Chuẩn bị bảng ánh xạ tính năng bắt buộc → màn hình demo → test case. Hội đồng thường hỏi theo bảng này.
   Đăng nhập sẵn nhiều trình duyệt/tài khoản cho các role khác nhau; chuẩn bị dữ liệu trước để không mất thời gian
   nhập liệu.
  Dự phòng: bản ghi màn hình toàn bộ kịch bản demo, dùng khi mạng hoặc môi trường triển khai gặp sự cố.
   Phân công rõ: một người điều khiển demo, một người thuyết minh, các thành viên còn lại sẵn sàng trả lời phần
   mình phụ trách.

Hội đồng thường kiểm tra
   Tính năng trong phiếu đăng ký có mặt trong sản phẩm không; tính năng nào thiếu, lý do và đã báo cáo ở mốc nào.
   SRS và SDD có mô tả đúng sản phẩm đang chạy không (sơ đồ cũ, màn hình đã đổi nhưng tài liệu chưa cập nhật là
    lỗi hay gặp).
  Dữ liệu kiểm thử có thật không: test case có chạy được, defect có được ghi nhận và xử lý không.
  Mức độ tham gia của từng thành viên qua commit log và bảng đóng góp.





Capstone Project · Chuẩn bị Review & Hội đồng · v1.3 · Tài liệu tham khảo                                                                Trang 10/24

---

## Trang PDF 11/24

06 Hội đồng 1.2 — Bảo vệ chính thức

  Trình bày, demo và trả lời câu hỏi                                                      Tuần 15
   Dành cho nhóm đã đạt ở Hội đồng 1.1. Hồ sơ: Report 7 – Final Project Report, slide bảo vệ và bộ sản phẩm cuối
   cùng.


Cấu trúc bài trình bày gợi ý

 PHẦN                      TỶ TRỌNG    NỘI DUNG

  Giới thiệu & bối cảnh       ~10%       Vấn đề, người dùng, mục tiêu, phạm vi đã chốt

 Yêu cầu & thiết kế         ~25%       Use case tổng quan, kiến trúc, ERD, một vài quyết định thiết kế đáng chú ý và lý do

 Demo sản phẩm           ~40%       1–2 luồng nghiệp vụ hoàn chỉnh, có xử lý ngoại lệ, đa vai trò

 Kiểm thử & chất lượng      ~10%      Phạm vi kiểm thử, số liệu test, defect còn tồn và mức độ ảnh hưởng

 Quản lý dự án & kết luận    ~15%         Tiến độ so với kế hoạch, đóng góp thành viên, bài học, hướng phát triển

   Report 7 là bản hợp nhất của Report 1–6, phải thống nhất số liệu và sơ đồ với các report thành phần.
   Chuẩn bị trước cho các câu hỏi hay gặp: vì sao chọn kiến trúc/công nghệ này; xử lý đồng thời và phân quyền ra sao;
   dữ liệu lớn thì hiệu năng thế nào; phần nào tự làm, phần nào dùng thư viện/dịch vụ ngoài; nếu làm lại sẽ thay đổi
     gì.
   Mỗi thành viên nắm được tổng thể hệ thống, không chỉ phần mình làm — hội đồng chấm điểm từng cá nhân.





Capstone Project · Chuẩn bị Review & Hội đồng · v1.3 · Tài liệu tham khảo                                                                Trang 11/24

---

## Trang PDF 12/24

07 Cấu trúc slide cho Review 2 và các buổi bảo vệ

Slide cho Review 1 đã nêu ở mục 03. Phần này áp dụng cho Review 2 và cho cả ba buổi Hội đồng 1.1, 1.2, Hội đồng 2.
Dùng chung một bộ slide gốc, mỗi buổi chỉ điều chỉnh mức độ chi tiết — cách này giúp nhóm không phải làm lại từ đầu
và giữ số liệu thống nhất giữa các lần trình bày.

7.1 Slide Review 2 — khoảng 18–22 slide

 #     MỤC                      NỘI DUNG CẦN THỂ HIỆN

   1      Title                        Tên đề tài (EN/VN) đúng phiếu đăng ký, mã đề tài, GVHD, thành viên và vai trò, phiên
                                  bản phiếu đang áp dụng

   2     Problem                   2–4 vấn đề cốt lõi, mỗi vấn đề một dòng, có bằng chứng

   3     Context                       Lĩnh vực, người dùng, quy trình hiện tại; sơ đồ ngữ cảnh

   4     Proposed Solutions              Giải pháp tổng thể và những điểm khác biệt so với hệ thống hiện có

   5     Scope updates after Review   Góp ý Review 1 → cách xử lý → phiên bản phiếu đăng ký baseline
         1

   6    Main Actors                 Các vai trò chính và quyền hạn tương ứng

  7–8   Main Features              Danh sách tính năng theo actor, đánh mã, đánh dấu tính năng bắt buộc đề nghị chốt

   9     System Architecture         Component Diagram: sub-system, hệ thống ngoài, interface, giao thức

   10    Technology                    Front-end, Back-end, Mobile, Database kèm phiên bản; dịch vụ bên thứ ba; repository
                                      và DevOps; môi trường Dev/Staging/Production

 11–12   Data Design                  Conceptual ERD và Logical ERD; nêu các quyết định thiết kế đáng chú ý

   13     State Machines             Vòng đời trạng thái của các main entity

 14–15   Business Workflows             Activity Diagram có swimlane cho các luồng nghiệp vụ chính

   16   Demo Workflows for         Bảng đăng ký workflow ở mục 4.4: ID, workflow, actors, tính năng liên quan, thời
         Committee 1.1                lượng, người demo

   17     Progress & Team               Tiến độ so với kế hoạch; bảng đóng góp Week 1–8 kèm man-hour và %
          Contribution

   18     Risks & Open Issues            Rủi ro kỹ thuật, vấn đề đang chờ quyết định, câu hỏi dành cho GV phản biện

   19     Plan to Week 14                 Iteration còn lại, mốc hoàn thành từng tính năng bắt buộc

   20    Thank you · Q&A            Thông tin liên hệ nhóm trưởng, đường dẫn repository và hệ thống demo

7.2 Slide bảo vệ — Hội đồng 1.1, 1.2 và Hội đồng 2

Thứ tự dưới đây dùng chung cho cả ba buổi. Cột bên phải ghi mức độ chi tiết khác nhau ở từng buổi.

 #    MỤC                    NỘI DUNG CẦN THỂ HIỆN                            KHÁC BIỆT GIỮA CÁC BUỔI

  1     Title                     Tên đề tài EN/VN, mã đề tài, GVHD, thành viên, ngày bảo    Giống nhau ở cả ba buổi
                                 vệ

  2    Problem                 Vấn đề cốt lõi, ngắn gọn, có bằng chứng                     1.2 và HĐ2: rút còn 1 slide





Capstone Project · Chuẩn bị Review & Hội đồng · v1.3 · Tài liệu tham khảo                                                                Trang 12/24

---

## Trang PDF 13/24

#    MỤC                    NỘI DUNG CẦN THỂ HIỆN                            KHÁC BIỆT GIỮA CÁC BUỔI

  3    Context                    Bối cảnh, người dùng, phạm vi theo phiếu đăng ký            1.1: nêu rõ số phiên bản
                                     baseline                                               phiếu

  4    Proposed Solutions           Giải pháp và điểm khác biệt chính             —

  5    Main Actors                 Vai trò và quyền hạn; khớp với bảng Screen Authorization  —

 6–7   Main Features              Tính năng theo actor, đánh dấu tính năng bắt buộc đã        1.1: bắt buộc có cột trạng
                                  chốt ở Review 2 và trạng thái hoàn thành                     thái hoàn thành

  8    System Architecture         Kiến trúc thực tế đã triển khai, không phải bản dự kiến        1.2: giữ 1 slide tổng quan

  9    Technology              Công nghệ, dịch vụ bên thứ ba, môi trường triển khai    —

  10   Demo Workflows         Danh sách workflow sẽ demo, actor tham gia, tính năng       1.1: demo đầy đủ danh sách;
                                          liên quan — đúng danh sách đã chốt ở Review 2               1.2: chọn 1–2 workflow tiêu
                                                                                            biểu

 11…   Workflow 1, Workflow 2   Mỗi workflow một slide: mục tiêu, actor, tiền điều kiện,     Số lượng slide bằng số
     …                          các bước, kết quả quan sát được — rồi demo trực tiếp      workflow demo ở buổi đó
                                    trên hệ thống, không trình chiếu ảnh chụp

 n+1   Testing & Quality          Số test case theo module, kết quả các round, defect còn       1.1: bắt buộc; 1.2: 1 slide số
                                  tồn và mức ảnh hưởng                                           liệu

 n+2   Achievements              Kết quả đạt được đối chiếu với phiếu đăng ký và tính năng    1.2 và HĐ2: phần được nhấn
                                   bắt buộc; đóng góp nổi bật về kỹ thuật                mạnh nhất

 n+3   Limitations               Phần chưa làm được và lý do; giới hạn về hiệu năng, dữ   —
                                             liệu, phạm vi — nêu chủ động, trung thực

 n+4   Future Plans            Hướng phát triển tiếp theo, có thể triển khai thật hay    —
                               không

 n+5   Thank you · Q&A            Lời cảm ơn ngắn, thông tin liên hệ, đường dẫn hệ thống và —
                                     repository


   Riêng Hội đồng 2
   Chèn thêm một slide “Response to previous committee comments” ngay sau slide Title: bảng ba cột — góp ý của hội
   đồng trước · cách nhóm đã xử lý · minh chứng (workflow, test case, trang tài liệu). Đây là slide hội đồng xem kỹ nhất ở
   buổi này.

Phân bổ thời gian gợi ý

 BUỔI                TRÌNH BÀY      DEMO           GHI CHÚ

 Review 2             ~20 phút        Không bắt buộc   Dành thời gian cho phần góp ý của 2 GV phản biện

 Hội đồng 1.1          ~10 phút        ~15–18 phút    Demo là phần chính; đi hết danh sách workflow đã chốt

 Hội đồng 1.2          ~12 phút        ~10 phút        Nhấn Achievements, Limitations, Future Plans; Q&A dài hơn

 Hội đồng 2           ~12 phút        ~12 phút      Mở đầu bằng slide phản hồi góp ý của hội đồng trước

    Slide dùng tiếng Anh, một mẫu thống nhất; đánh số slide; mỗi slide một ý chính, tối đa 6–7 dòng chữ.
   Sơ đồ trên slide xuất từ file nguồn, đủ lớn để đọc từ cuối phòng; không chèn ảnh chụp tài liệu.





Capstone Project · Chuẩn bị Review & Hội đồng · v1.3 · Tài liệu tham khảo                                                                Trang 13/24

---

## Trang PDF 14/24

Phân công người trình bày từng phần ngay trên ghi chú slide; mọi thành viên phải trả lời được câu hỏi về phần
   mình.





Capstone Project · Chuẩn bị Review & Hội đồng · v1.3 · Tài liệu tham khảo                                                                Trang 14/24

---

## Trang PDF 15/24

08 Danh mục sơ đồ UML trong các Report
Bắt buộc = có trong template hoặc trong thông báo của Khoa KTPM. Khuyến nghị = nên có để bảo vệ thuyết phục hơn.

 REPORT · MỤC     SƠ ĐỒ              MỨC ĐỘ      GHI CHÚ VỀ CHUẨN

 Report 3 – SRS       Context Diagram          Khuyến nghị  Không thuộc UML. Có thể thay bằng UML Use Case Diagram
  1. Product                                                 có system boundary, hoặc Component Diagram mức ngữ
 Overview                                                     cảnh.

  2.2.1 Use Cases –    Use Case Diagram           Bắt buộc    Có thể tách nhiều sơ đồ theo nhóm chức năng/actor. Đi kèm
 Diagram(s)                                              bảng mô tả use case ở mục 2.2.2.

  3.1.1 Screens Flow   Sơ đồ luồng màn hình        Bắt buộc    Không phải sơ đồ UML chuẩn. Nếu muốn dùng UML, thể
                                                               hiện bằng State Machine (mỗi màn hình là một state) hoặc
                                                                         Activity Diagram; khi đó phải theo đúng ký hiệu của loại sơ
                                                    đồ đã chọn.

  3.1.5 Entity        ERD mức Conceptual         Bắt buộc    ERD không thuộc UML. Mức Conceptual: thực thể nghiệp vụ,
  Relationship                                           quan hệ, bản số. Dùng ký hiệu crow’s foot (hoặc Chen) nhất
 Diagram                                                    quán, hoặc UML Class Diagram với stereotype «entity».

  3.2.x Function         Activity Diagram cho       Khuyến nghị  Dùng khi function có nhiều nhánh nghiệp vụ hoặc nhiều
  details              luồng phức tạp                             actor tham gia.

 Report 4 – SDD     Component Diagram         Bắt buộc    Thể hiện sub-system, hệ thống ngoài, interface và giao thức.
 1.1 System         (kèm Deployment                     Đây chính là “System Overview Diagrams” yêu cầu ở Review
  Architecture        Diagram)                                      2.

 1.2 Package         Package Diagram            Bắt buộc    Mỗi sub-system một sơ đồ; kèm bảng mô tả package theo
 Diagram                                                       template.

  2. Database        ERD mức Logical và          Bắt buộc     Logical: thuộc tính đầy đủ, khóa nghiệp vụ, quan hệ n–n đã
 Design                Physical                             phân rã, chuẩn hóa 3NF. Physical: bảng, PK/FK, kiểu dữ liệu,
                                                              ràng buộc, index; kèm bảng mô tả từng bảng.

  3.x Detailed          Class Diagram               Bắt buộc    Cho từng feature; các feature có cấu trúc giống nhau có thể
 Design                                                gộp và ghi chú rõ.

  3.x Detailed        Sequence Diagram           Bắt buộc       Ít nhất một sơ đồ cho mỗi luồng chính của feature; message
 Design                                                        phải trùng tên với operation trong class diagram.

 Bổ sung theo         State Machine Diagram      Bắt buộc    Cho mọi main entity có vòng đời trạng thái.
 Review 2

 Bổ sung theo         Activity Diagram có          Bắt buộc    Cho các luồng nghiệp vụ chính của toàn hệ thống, có sự
 Review 2           swimlane                           tham gia của các actor.

 Khi có nhiều dịch    Deployment Diagram       Khuyến nghị   Thể hiện node, artifact, môi trường Dev/Staging/Production.
 vụ

 Report 5 – Test       Activity Diagram cho quy    Khuyến nghị  Không bắt buộc; ưu tiên bảng test case và số liệu theo
  3. Test Plan           trình kiểm thử                            round.

 Report 6 – User       Activity Diagram theo      Khuyến nghị   Giúp phần User Manual mạch lạc theo nghiệp vụ.
 Guides             luồng người dùng

 Report 7 – Final    Hợp nhất sơ đồ của          Bắt buộc    Dùng bản sơ đồ mới nhất, thống nhất với sản phẩm cuối
                     Report 1–6                               cùng.




Capstone Project · Chuẩn bị Review & Hội đồng · v1.3 · Tài liệu tham khảo                                                                Trang 15/24

---

## Trang PDF 16/24

09 Quy tắc vẽ UML theo chuẩn UML 2

Các sơ đồ trong đồ án tuân thủ đặc tả OMG UML 2.5.1. Phần này tóm tắt ký hiệu bắt buộc và những lỗi hay gặp ở từng
loại sơ đồ.

Quy tắc chung cho mọi sơ đồ
   Mỗi sơ đồ có tên, mã và phiên bản, được tham chiếu từ phần văn bản: “Hình 4.3 – Sequence Diagram: Approve
   Document”. Không chèn hình mà không giải thích.
   Cả nhóm dùng một công cụ thống nhất (StarUML, Visual Paradigm, draw.io với thư viện UML, PlantUML…) và lưu
     file nguồn trong repository, không chỉ lưu ảnh.
   Xuất ảnh dạng vector (SVG/PDF) hoặc PNG tối thiểu 200 dpi; chữ trong hình phải đọc được khi in A4 đen trắng.
   Ngôn ngữ trong sơ đồ dùng tiếng Anh, thống nhất với tên trong mã nguồn và cơ sở dữ liệu.
   Không trộn ký hiệu của các loại sơ đồ khác nhau trong cùng một hình; không dùng hình khối “tự chế”.
   Sơ đồ quá lớn thì tách theo sub-system hoặc theo feature, không thu nhỏ đến mức không đọc được.

Use Case Diagram
   Actor: hình người que; actor không phải người (hệ thống ngoài, thiết bị, lịch chạy tự động) dùng hình chữ nhật với
   stereotype «actor» .
   Use case: hình elip, đặt tên theo động từ + bổ ngữ (“Approve Document”), không đặt tên theo màn hình
   (“Document Screen”).
   System boundary: hình chữ nhật bao quanh các use case, ghi tên hệ thống.
   Quan hệ actor – use case là association: đường liền, không mũi tên (mũi tên nếu dùng chỉ thể hiện chiều khởi tạo,
   không phải luồng dữ liệu).
   «include» : mũi tên nét đứt từ use case cơ sở → use case được gộp. «extend» : mũi tên nét đứt từ use case
  mở rộng → use case cơ sở, nêu extension point khi cần.
   Generalization: đường liền, đầu tam giác rỗng, dùng cho actor hoặc use case cùng loại.
   Không vẽ mũi tên trình tự thời gian giữa các use case; sơ đồ use case không mô tả thứ tự thực hiện.

Class Diagram
   Lớp gồm ba ngăn: tên · thuộc tính · phương thức. Lớp trừu tượng viết nghiêng, thành phần static gạch chân.
    Visibility: + public, − private, # protected, ~ package.
   Cú pháp thuộc tính: - name: Type [multiplicity] = default . Cú pháp phương thức: + approve(doc:
   Document): Result .
    Association: đường liền, ghi bản số ở cả hai đầu ( 1 , 0..1 , 1..* , * ) và role name khi cần; navigability là mũi
   tên mở.
   Aggregation: kim cương rỗng ở phía “tổng thể”. Composition: kim cương đặc (phần tử con không tồn tại độc lập).
   Generalization: đường liền + tam giác rỗng. Realization (implement interface): đường nét đứt + tam giác rỗng.
   Dependency: nét đứt + mũi tên mở.
    Lỗi hay gặp: dùng mũi tên đặc cho kế thừa · thiếu bản số · lớp chỉ có tên mà không có thuộc tính/phương thức ở
   phần Detailed Design · vẽ lại bảng CSDL thay vì lớp thiết kế.

Sequence Diagram
    Lifeline: hình chữ nhật đầu (đối tượng :ClassName hoặc obj:ClassName ) và đường nét đứt đi xuống; thanh
   execution (activation) đặt trên lifeline khi đối tượng đang xử lý.
   Thông điệp đồng bộ: đường liền, đầu mũi tên đặc. Bất đồng bộ: đường liền, đầu mũi tên mở. Trả về: đường nét
   đứt, đầu mũi tên mở (chỉ vẽ khi giá trị trả về có ý nghĩa).




Capstone Project · Chuẩn bị Review & Hội đồng · v1.3 · Tài liệu tham khảo                                                                Trang 16/24

---

## Trang PDF 17/24

Tạo đối tượng: thông điệp nét đứt «create» trỏ tới đầu lifeline. Hủy đối tượng: dấu X ở cuối lifeline.
   Khối kết hợp (combined fragment): alt (rẽ nhánh), opt (tùy chọn), loop , par , break , ref (tham chiếu sơ
   đồ khác); điều kiện đặt trong ngoặc vuông [condition] .
   Tên thông điệp phải là operation có thật của lớp nhận trong class diagram, kèm tham số.
    Lỗi hay gặp: vẽ như flowchart · trộn actor với đối tượng kỹ thuật mà không phân lớp (boundary/control/entity) ·
   dùng if/else bằng chữ thay vì khối alt .

State Machine Diagram
   Trạng thái khởi đầu: chấm tròn đặc. Trạng thái kết thúc: vòng tròn có chấm bên trong. Trạng thái: chữ nhật bo góc.
   Nhãn chuyển trạng thái theo cú pháp trigger [guard] / effect , ví dụ submit [isComplete] /
   notifyReviewer() .
   Hoạt động bên trong trạng thái: entry / … , do / … , exit / … .
   Dùng choice pseudostate (kim cương) khi rẽ nhánh theo điều kiện; composite state khi nhóm nhiều trạng thái con.
   Mọi trạng thái phải đến được từ trạng thái khởi đầu và thoát được (trừ trạng thái kết thúc). Trạng thái trong sơ đồ
   phải trùng với giá trị status lưu trong cơ sở dữ liệu.

Activity Diagram
   Node khởi đầu: chấm tròn đặc. Activity final: vòng tròn có chấm. Flow final: vòng tròn có dấu X. Action: chữ nhật
   bo góc, tên là động từ.
   Decision và merge: hình kim cương — decision có một luồng vào, nhiều luồng ra kèm guard […] ; merge có nhiều
   luồng vào, một luồng ra. Các guard phải loại trừ nhau và phủ hết trường hợp (dùng [else] ).
   Fork và join: thanh đen đậm, dùng cho các nhánh chạy song song; đã fork thì phải join.
    Partition (swimlane) theo actor hoặc hệ thống — bắt buộc với các luồng nghiệp vụ nộp ở Review 2.
   Object node (chữ nhật) khi cần thể hiện dữ liệu/tài liệu đi qua luồng, kèm trạng thái: Document [Published] .
    Lỗi hay gặp: dùng ký hiệu flowchart cổ điển (hình thoi kèm mũi tên Yes/No không có guard) · mô tả lệnh lập trình
   thay vì bước nghiệp vụ · không có swimlane nên không biết ai thực hiện.

Component & Deployment Diagram
   Component: chữ nhật có stereotype «component» hoặc biểu tượng component; giao diện cung cấp/yêu cầu vẽ
   theo ký hiệu ball-and-socket; ghi rõ giao thức trên connector (REST/HTTPS, gRPC, AMQP…).
   Deployment: node dạng khối hộp với «device» / «executionEnvironment» , artifact triển khai lên node bằng
   quan hệ «deploy» , communication path giữa các node.
   Dịch vụ bên thứ ba vẽ thành component/node riêng, ghi rõ ranh giới hệ thống của nhóm.

Package Diagram
   Package: biểu tượng thư mục; quan hệ phụ thuộc là nét đứt + mũi tên mở, có thể ghi «import» hoặc
   «access» .
   Tổ chức theo tầng (presentation – application – domain – infrastructure) hoặc theo module nghiệp vụ; tránh phụ
   thuộc vòng giữa các package.

ERD — lưu ý vì không thuộc UML
   Ba mức Conceptual → Logical → Physical và ranh giới giữa chúng được mô tả ở mục 4.1; phần này chỉ nói về ký
    hiệu.
   Chọn một hệ ký hiệu (crow’s foot hoặc Chen) và dùng thống nhất cho cả ba mức, trong toàn bộ tài liệu.
   Bản số ghi ở cả hai đầu quan hệ; quan hệ nhiều–nhiều ở mức Logical phải được phân rã thành thực thể trung gian
   có ý nghĩa nghiệp vụ.




Capstone Project · Chuẩn bị Review & Hội đồng · v1.3 · Tài liệu tham khảo                                                                Trang 17/24

---

## Trang PDF 18/24

Nếu muốn dùng UML thay cho ERD: vẽ Class Diagram với stereotype «entity» , dùng association kèm bản số
   thay cho ký hiệu crow’s foot — nhưng đã chọn thì dùng nhất quán, không trộn hai kiểu trong một sơ đồ.

10 Quy tắc nhất quán giữa các sơ đồ

Đây là nội dung hội đồng kiểm tra nhiều nhất, vì nó cho thấy nhóm thực sự thiết kế chứ không vẽ hình đối phó.

 RÀNG BUỘC                           KIỂM TRA BẰNG CÁCH

 Mỗi actor trong Use Case Diagram ↔       Đối chiếu danh sách actor và danh sách cột role
 một role trong bảng Screen Authorization
 (SRS 3.1.3)

 Mỗi use case ↔ ít nhất một function       Lập bảng ánh xạ UC-ID → Function
 được mô tả chi tiết trong SRS 3.2

 Mỗi use case chính ↔ ít nhất một          Đối chiếu tên sơ đồ với UC-ID
 Sequence Diagram trong SDD

 Mọi lớp xuất hiện trong Sequence         Rà theo từng sequence
 Diagram phải có trong Class Diagram; mọi
 message phải là operation của lớp nhận

 Mỗi thực thể trong ERD logic ↔ bảng       Đối chiếu ba danh sách
 trong thiết kế CSDL ↔ mục trong bảng
  Entities Description

 Thực thể có trường trạng thái ↔ có State    Liệt kê các cột status trong CSDL
 Machine Diagram; giá trị trạng thái trùng
 nhau

 Mỗi workflow trong danh sách Demo      Dùng chung một danh sách workflow từ Review 2
 Workflows ↔ một Activity Diagram có
 swimlane ↔ nhóm test case ↔ một mục
 User Manual ↔ một slide demo

 Mỗi tính năng bắt buộc (chốt ở Review 2)   Bảng truy vết tính năng – test – tài liệu
↔ test case trong Report 5 ↔ mục trong
 user manual





Capstone Project · Chuẩn bị Review & Hội đồng · v1.3 · Tài liệu tham khảo                                                                Trang 18/24

---

## Trang PDF 19/24

11 Nguyên tắc sử dụng AI

Phần này phân biệt hai việc khác hẳn nhau: dùng AI như công cụ hỗ trợ trong quá trình làm đồ án, và tích hợp AI
thành tính năng của sản phẩm. Cả hai đều được phép, nhưng đi kèm trách nhiệm khác nhau.

11.1 Dùng AI trong quá trình phát triển

   Nguyên tắc gốc
  Nhóm chịu trách nhiệm cuối cùng về mọi dòng code và mọi câu trong tài liệu, bất kể chúng được viết ra thế nào. Trước
   hội đồng, thành viên phải giải thích được bất kỳ đoạn nào trong phần mình phụ trách. Không giải thích được thì phần đó
   coi như không phải sản phẩm của nhóm.


 VIỆC             HƯỚNG DẪN

 Thường được chấp    Gợi ý và giải thích code, refactor, sinh unit test, dò lỗi, viết script tiện ích; rà chính tả và văn phong
 nhận                    tiếng Anh; tóm tắt tài liệu kỹ thuật; sinh dữ liệu mẫu cho demo (ghi rõ là dữ liệu giả lập)

 Không được chấp     Nộp báo cáo hoặc phần bảo vệ do AI viết mà nhóm không hiểu và không kiểm chứng; nhờ AI “tạo” kết
 nhận                quả kiểm thử, số liệu thống kê, biên bản họp; trích dẫn tài liệu tham khảo do AI bịa ra; khai khống giờ
                      công trong bảng đóng góp cho phần việc AI làm phần lớn

 Tuyệt đối tránh       Đưa vào prompt: khóa API, chuỗi kết nối cơ sở dữ liệu, dữ liệu cá nhân của người dùng thật, tài liệu nội
                    bộ hoặc dữ liệu của doanh nghiệp đối tác khi chưa được cho phép

 Bắt buộc kiểm chứng   Code do AI sinh phải qua review chéo của một thành viên khác và có test đi kèm; mọi tài liệu tham
                      khảo phải được mở và đọc bản gốc trước khi trích dẫn; số liệu phải lấy từ lần chạy thật

Khai báo sử dụng AI
Nhóm ghi một mục AI Usage Declaration trong Report 2 (phần Tools & Infrastructures) và nhắc lại ở phụ lục Report 7,
theo bảng:

 CÔNG CỤ · PHIÊN
 BẢN           MỤC ĐÍCH SỬ DỤNG   PHẠM VI ÁP DỤNG                THÀNH VIÊN    CÁCH KIỂM CHỨNG

 <Tên trợ lý lập       Gợi ý code, sinh unit    Module M03, M05                      A, B           Review chéo + unit
  trình>                 test                                                                                     test đạt

 <Tên công cụ ngôn   Rà văn phong tiếng     Report 3, Report 4                 C             Đọc lại toàn bộ, đối
 ngữ>             Anh                                                                          chiếu thuật ngữ

Khai báo trung thực không làm giảm điểm. Ngược lại, phát hiện nội dung AI không kiểm chứng hoặc đạo văn sẽ bị xử lý theo quy chế liêm
chính học thuật của Nhà trường.

11.2 Tích hợp AI vào sản phẩm
Nếu đề tài có tính năng AI, phần này phải được thiết kế, kiểm thử và bảo vệ như mọi thành phần khác của hệ thống —
không được trình bày ở dạng “gọi API và hiển thị kết quả”.

 HẠNG MỤC           YÊU CẦU TỐI THIỂU KHI TRÌNH BÀY Ở REVIEW 2 VÀ HỘI ĐỒNG

 Bài toán và phạm vi    Nêu rõ tính năng AI giải quyết việc gì cho người dùng nào, đầu vào – đầu ra là gì, trường hợp nào
                      không dùng AI. Tính năng AI phải nằm trong phiếu đăng ký đã chốt.

 Lựa chọn giải pháp     Gọi API mô hình sẵn có, dùng thư viện/mô hình mã nguồn mở, hay tự huấn luyện: nêu lý do, chi phí,
                         quota, độ trễ, khả năng thay thế. So sánh ít nhất hai phương án.





Capstone Project · Chuẩn bị Review & Hội đồng · v1.3 · Tài liệu tham khảo                                                                Trang 19/24

---

## Trang PDF 20/24

HẠNG MỤC           YÊU CẦU TỐI THIỂU KHI TRÌNH BÀY Ở REVIEW 2 VÀ HỘI ĐỒNG

 Kiến trúc             Thành phần AI xuất hiện như một component trong System Architecture và trong Sequence Diagram
                       của tính năng, có interface rõ ràng để thay thế được nhà cung cấp.

 Dữ liệu             Nguồn dữ liệu, quyền sử dụng, cách làm sạch, cách tách tập huấn luyện/kiểm thử (nếu có huấn luyện).
                     Không dùng dữ liệu cá nhân chưa được phép. Ghi trong SRS và SDD.

 Prompt và cấu hình     Prompt, tham số mô hình và phiên bản mô hình được quản lý trong repository như mã nguồn, có
                           version. Khóa API đặt trong biến môi trường hoặc kho bí mật, không hard-code, không commit.

 Tiêu chí chất lượng     Định nghĩa thước đo và ngưỡng chấp nhận trong phần Non-Functional Requirements: độ chính xác
                           (accuracy, precision/recall, F1 hoặc tiêu chí do nhóm định nghĩa và giải thích được), độ trễ, chi phí mỗi
                      yêu cầu.

 Kiểm thử                Test case riêng cho tính năng AI, gồm cả trường hợp mô hình trả kết quả sai, rỗng, chậm hoặc dịch vụ
                     không khả dụng. Kết quả ghi trong Test Report như các module khác.

 Xử lý lỗi và con          Fallback khi API lỗi, hết quota hay timeout; người dùng biết kết quả do AI sinh ra và có thể sửa hoặc
 người trong vòng lặp   duyệt lại trước khi kết quả được ghi nhận chính thức.

 Minh bạch và an      Gắn nhãn nội dung do AI tạo; lọc nội dung nhạy cảm; lưu log yêu cầu – phản hồi phục vụ truy vết; nêu
 toàn                   rõ dữ liệu người dùng có được gửi ra dịch vụ bên ngoài hay không.

 Chi phí vận hành      Ước lượng chi phí cho giai đoạn demo và cho vận hành thật, kèm phương án khi vượt ngân sách.


  Lưu ý khi bảo vệ
   Hội đồng thường yêu cầu demo cả trường hợp AI trả kết quả không đúng và xem hệ thống xử lý ra sao. Ngoài ra, tính
   năng AI không thay thế phần kỹ thuật phần mềm: nghiệp vụ, thiết kế, kiểm thử và chất lượng mã nguồn vẫn được chấm
  như bình thường.





Capstone Project · Chuẩn bị Review & Hội đồng · v1.3 · Tài liệu tham khảo                                                                Trang 20/24

---

## Trang PDF 21/24

12 Lỗi thường gặp trong tài liệu

Đây là các lỗi hình thức và trình bày bị nhắc lại nhiều nhất qua các kỳ. Chúng không liên quan đến độ khó của đề tài
nhưng làm giảm đáng kể ấn tượng của hội đồng và thường bị trừ điểm ngay ở phần tài liệu.

 LỖI                        BIỂU HIỆN                           CÁCH LÀM ĐÚNG

  Sai tên đề tài, mã đề tài      Tên trên bìa khác tên trong phiếu đăng ký;   Chép nguyên văn tên đề tài (cả hai ngôn ngữ), mã
                               thiếu tên tiếng Anh hoặc tiếng Việt; mã đề   đề tài và abbreviation từ phiếu đăng ký bản
                                      tài ghi sai hoặc mỗi report một kiểu          baseline; thống nhất ở bìa, header, tên file và slide

  Sai tên GVHD và thành       Thiếu dấu, sai thứ tự họ tên, sai học hàm    Ghi đúng họ tên đầy đủ có dấu, đúng danh xưng
 viên                      học vị, thiếu mã số sinh viên, thành viên     của GVHD, đủ MSSV và vai trò; đối chiếu với phiếu
                          đã rời nhóm vẫn còn tên                 đăng ký và danh sách lớp

 Acknowledgement viết sai    Viết như lời cảm ơn cá nhân, dài dòng,     Một đoạn ngắn 5–10 dòng, trang trọng, tiếng Anh:
 cách                   cảm ơn cả bạn bè và gia đình theo văn     cảm ơn GVHD (đúng tên và danh xưng), Khoa
                          phong mạng xã hội; hoặc để trống mục     KTPM và Nhà trường, đơn vị/khách hàng đã hỗ trợ
                           này trong Report 7                   dữ liệu hoặc khảo sát; nêu rõ sự hỗ trợ cụ thể;
                                                               không hứa hẹn, không cảm thán

 Không đánh số trang         Thiếu số trang hoặc đánh lại từ 1 ở mỗi     Đánh số liên tục toàn tài liệu ở footer, cập nhật
                           chương; mục lục không khớp số trang     mục lục tự động trước khi xuất PDF

 Không đánh số hình và       Hình chèn vào không có chú thích; trong    Mọi hình đánh số và có caption dưới hình (Figure
 bảng                      văn bản viết “như hình dưới đây”; hình bị    4.3 – Sequence Diagram: Approve Document), mọi
                                cắt hoặc chụp màn hình mờ              bảng có caption trên bảng (Table 3.2 – Actors);
                                                                        trong văn bản dẫn chiếu theo số; hình xuất từ file
                                                                   nguồn, không chụp màn hình

 Đánh số mục sai chuẩn      Nhảy cóc 1 → 3, có mục 3.1 mà không có    Giữ nguyên hệ thống đánh số của template Report
                                   3.2, lồng quá bốn cấp, dùng dấu gạch đầu    1–7; một mục con chỉ tồn tại khi có ít nhất hai mục
                          dòng thay cho số mục của template        cùng cấp; tối đa bốn cấp (1 → 1.1 → 1.1.1 →
                                                                                  1.1.1.1)

  Lỗi layout                   Lề mỗi trang một khác, hình tràn ra ngoài   Dùng đúng style của template, không tự chỉnh lề
                                        lề, bảng vỡ giữa hai trang, dòng trống lớn    từng trang; đặt bảng và hình ở chế độ không tách
                               cuối trang, tiêu đề nằm cuối trang còn nội    trang; kiểm tra lại toàn bộ tài liệu ở chế độ xem hai
                          dung sang trang sau, header/footer lẫn      trang trước khi nộp
                               lộn

 Font và viết hoa không       Trộn nhiều font do chép từ nhiều nguồn,    Một font cho toàn tài liệu theo template; dùng
 nhất quán                 cỡ chữ khác nhau trong cùng một mục,       Styles thay vì định dạng thủ công; thống nhất quy
                                   viết hoa tùy tiện giữa câu, tên chức năng     tắc viết hoa cho tên chức năng, tên thực thể, tên
                                  lúc hoa lúc thường, tiêu đề dùng toàn chữ   module ngay từ đầu và dùng xuyên suốt
                          hoa ở chỗ này và chữ thường ở chỗ khác

 Dùng tiếng Việt trong tài     Câu tiếng Việt lẫn trong phần tiếng Anh,     Toàn bộ tài liệu, sơ đồ, ảnh chụp màn hình và phần
  liệu                      chú thích hình bằng tiếng Việt, nhãn trên     trình bày bằng tiếng Anh theo quy định; dữ liệu
                           sơ đồ và tên cột trong bảng bằng tiếng     mẫu tiếng Việt thì giữ nhưng nhãn giao diện và chú
                                   Việt, văn bản dịch máy đọc không tự         thích vẫn tiếng Anh; đọc soát lại sau khi dịch
                             nhiên

 Thuật ngữ và từ khóa      Đưa hàng loạt buzzword (blockchain, big     Chỉ dùng thuật ngữ mà nhóm giải thích được và hệ
 không liên quan              data, microservices…) dù hệ thống không    thống thực sự có; mọi từ viết tắt đưa vào mục
                            dùng; thuật ngữ xuất hiện một lần rồi biến   Definition and Acronyms và giải nghĩa ở lần xuất
                            mất; viết tắt không định nghĩa              hiện đầu tiên




Capstone Project · Chuẩn bị Review & Hội đồng · v1.3 · Tài liệu tham khảo                                                                Trang 21/24

---

## Trang PDF 22/24

LỖI                        BIỂU HIỆN                           CÁCH LÀM ĐÚNG

 Test case viết chung chung   “Kiểm tra chức năng đăng nhập”, “Test     Mỗi test case đủ: ID có quy tắc, tiền điều kiện, dữ
                            upload file OK”; không có dữ liệu đầu vào,    liệu đầu vào cụ thể, các bước đánh số, kết quả
                          không có bước thực hiện, kết quả mong    mong đợi quan sát được, kết quả thực tế theo
                             đợi ghi “thành công”; chỉ có test case       từng round, người kiểm thử và ngày; có cả trường
                            trường hợp đúng                     hợp biên và trường hợp lỗi; test case truy vết được
                                                                   về yêu cầu

  Tài liệu tham khảo không     Trích blog cá nhân, bài giới thiệu sản      Ưu tiên tiêu chuẩn, đặc tả chính thức, tài liệu nhà
 phù hợp               phẩm hoặc nội dung do AI sinh; dẫn link     cung cấp, bài báo có phản biện; mỗi tài liệu trong
                          không còn truy cập được; liệt kê tài liệu     danh mục phải được trích dẫn ít nhất một lần
                          không hề được nhắc trong nội dung; thiếu   trong nội dung; trình bày theo một chuẩn thống
                            ngày truy cập                            nhất (IEEE hoặc APA) kèm ngày truy cập với nguồn
                                                                          trực tuyến

 Dẫn chứng không đầy đủ    Khẳng định “hệ thống hiện tại tốn nhiều    Mỗi nhận định về thực trạng đi kèm nguồn: kết quả
                                thời gian”, “người dùng gặp khó khăn” mà   khảo sát của nhóm (nêu số mẫu, thời gian, cách
                          không có số liệu hay nguồn; số liệu nêu      thu thập), phỏng vấn, tài liệu ngành; số liệu chỉ lấy
                              trong slide khác số liệu trong báo cáo       từ một nguồn duy nhất và dùng thống nhất ở mọi
                                                                                            tài liệu


  Một lần soát trước khi nộp
   Xuất PDF và đọc lại toàn bộ: bìa và tên đề tài · mục lục và số trang · caption hình, bảng · số thứ tự các mục · font và viết
   hoa · phần còn sót tiếng Việt · Record of Changes · danh mục tài liệu tham khảo. Nên để một thành viên không viết phần
  đó thực hiện việc soát này.





Capstone Project · Chuẩn bị Review & Hội đồng · v1.3 · Tài liệu tham khảo                                                                Trang 22/24

---

## Trang PDF 23/24

13 Checklist tự kiểm trước mỗi mốc

Trước Review 1                                      Trước Hội đồng 1.1
    Slide đủ Context, Problems, FR, NFR                          Report 1–6 đầy đủ, Record of Changes cập nhật
   Danh sách FR có mã và phân loại Must/Should/Nice               Tài liệu mô tả đúng sản phẩm đang chạy
   Có mục Out of scope rõ ràng                           Hệ thống đã deploy, có tài khoản demo từng role
   NFR viết dưới dạng đo được                         Dữ liệu mẫu đủ để diễn tả nghiệp vụ
   Ước lượng khối lượng đối chiếu số thành viên             Demo đúng danh sách workflow đã chốt ở Review 2
   Report 1, Report 2 theo đúng template (nếu có)                   Slide theo cấu trúc ở mục 7.2
   Phiếu đăng ký v1.1 có Record of Changes, GVHD đã xem        Bảng ánh xạ tính năng bắt buộc → demo → test case
   Toàn bộ thành viên nắm được nội dung slide                     Test Report có số liệu theo round và defect list
                                                             Phiếu đăng ký baseline + toàn bộ phiên bản từ v1.0
Trước Review 2
                                                   Đã soát hình thức: số trang, caption hình/bảng, font,
   Phiếu đăng ký đã chốt baseline trước cuối tuần 6
                                                                     tiếng Anh
   Report 1–4 cập nhật theo góp ý Review 1
                                                        Bảng giải trình góp ý Review 1, Review 2 và phần lệch so
   Sơ đồ kiến trúc tổng quan kèm giải thích                                                                    với phiếu
   ERD logic và thiết kế CSDL vật lý                                                       Bản ghi màn hình demo dự phòng
    State machine cho mọi main entity
                                                   Trước Hội đồng 1.2    Activity diagram có swimlane cho luồng chính
                                                             Report 7 hợp nhất, số liệu thống nhất   Bảng dịch vụ bên thứ ba, công nghệ, repo, môi trường
                                                                        Slide bảo vệ theo cấu trúc ở mục 7.2   Bảng đóng góp Week 1–8 khớp commit log
                                              Demo rút gọn 1–2 luồng, đã chạy thử đúng thời lượng   ERD đủ ba mức Conceptual – Logical – Physical
                                                       Phân công người trình bày từng phần   Mục AI Usage Declaration trong Report 2 (nếu có dùng
    AI)                                                 Chuẩn bị câu trả lời cho các câu hỏi thường gặp
   Bảng đăng ký Demo Workflows cho Hội đồng 1.1             Bộ sản phẩm cuối cùng: source, script, tài liệu, tracking
    Slide theo cấu trúc ở mục 7.1
   Sơ đồ vẽ cùng công cụ, đúng ký hiệu UML 2.5


14 Phụ lục

A. Cấu trúc bộ hồ sơ nộp — gợi ý
Đặt tên thư mục và file theo mã đề tài để hội đồng dễ tra cứu, ví dụ:

   <MãĐềTài>_Phieu-dang-ky_v1.0.docx , …_v1.1.docx , …_v1.2_Baseline.docx (giữ đủ các phiên bản)
   <MãĐềTài>_Report1_ProjectIntroduction_v1.2.docx … đến Report7
   <MãĐềTài>_TestReport_v1.0.xlsx , <MãĐềTài>_ProjectTracking_v1.0.xlsx
   /SourceCode , /DatabaseScript , /Diagrams  (file nguồn sơ đồ), /DemoScript , /Slides
   Một file README  liệt kê thành phần, phiên bản, đường dẫn hệ thống và tài khoản demo.

B. Tài liệu tham chiếu
    Student’s Guide of Capstone Project và bộ template Report 1–7, Project Tracking, Test Report (Nhà trường phát hành).
   Thông báo Review 1, Review 2 của Khoa KTPM và file lịch Excel kèm theo.
   Phiếu đăng ký đề tài mẫu và Test Report mẫu do GVHD cung cấp (dùng để tham khảo cách trình bày).
  OMG Unified Modeling Language (UML), phiên bản 2.5.1 — đặc tả ký hiệu chuẩn.





Capstone Project · Chuẩn bị Review & Hội đồng · v1.3 · Tài liệu tham khảo                                                                Trang 23/24

---

## Trang PDF 24/24

Nhóm có thắc mắc về nội dung chuẩn bị, liên hệ GVHD trong buổi họp tuần. Tài liệu có thể được cập nhật sau mỗi đợt review; phiên
bản mới sẽ được thông báo tới các nhóm.





Capstone Project · Chuẩn bị Review & Hội đồng · v1.3 · Tài liệu tham khảo                                                                Trang 24/24

---
