# TriAssess — Quy tắc nghiệp vụ

| | |
| --- | --- |
| Mã đề tài | FA26SE121 |
| Tài liệu | 3/7 — Business Rules |
| Phiên bản | 2.2 · 2026-10-04 |
| Phạm vi | **42 BR** · **32 quy tắc *(app)* bắt buộc có unit test** |

> **Về phiên bản 2.1.** Không có BR mới. Ba quy tắc được **nói rõ hơn** (`BR-27`, `BR-31`, `BR-19`)
> và checklist §10 đi từ 28 lên **32** dòng, theo `triassess-functional-requirements.md` v2.1.
> Chỗ nào đổi được đánh dấu **`[v2.1]`** — tất cả là **đề xuất của nhóm, chờ GVHD duyệt**. Xem §14.
>
> **Đồng bộ:** khớp `triassess-functional-requirements.md` **v2.3** — v2.2 chỉ đổi §7 (quy ước
> khoá chính sang `int IDENTITY`) và v2.3 chỉ đổi số thứ tự bộ tài liệu ở header; không bản nào
> thêm bớt hay sửa FR nào, và checklist §10 giữ nguyên 32 dòng.

---

## 1. Quy ước

| Nguồn | Văn bản |
| --- | --- |
| **[SY]** | Syllabus SEP490, ID 14085, QĐ 377/QĐ-ĐHFPT ngày 04/09/2026 |
| **[1.1]** | Hướng dẫn chuẩn bị buổi bảo vệ 1.1 |
| **[v1.3]** | Hướng dẫn Review & Hội đồng v1.3 của GVHD |
| **[N]** | Nhóm quyết định |

Phân loại theo thông lệ SBVR: **ràng buộc** (cấm một trạng thái hoặc hành động) · **dẫn xuất** (một giá trị được tính từ giá trị khác) · **kích hoạt** (một sự kiện kéo theo một hành động).

| Nhóm | BR | Nguồn chủ đạo |
| --- | --- | --- |
| §2 Triangulation và kết luận | 07, 08, 21, 22, 27, 28, 31, 32, 33, 34, 35 | [1.1], [N] |
| §3 Quy định từ syllabus | 36, 37 | [SY] |
| §4 Vai trò và hội đồng | 01, 02, 09, 12, 13 | [1.1], [v1.3], [N] |
| §5 Lịch | 03, 04, 10, 11, 16 | [N] |
| §6 Phạm vi đề tài | 25, 26 | [v1.3] |
| §7 Minh chứng | 14, 17, 18, 19 | [1.1], [N] |
| §8 Tài khoản, quyền xem, dữ liệu | 05, 06, 15, 20, 23, 24, 29, 30, 38 | [1.1], [v1.3], [N] |
| §9 Bổ sung sau review chéo | 39, 40, 41, 42 | [SY], [1.1], [N] |

---

## 2. Triangulation và kết luận — lõi của đề tài

| ID | Quy tắc | Nguồn | Thực thi ở | Lý do |
| --- | --- | --- | --- | --- |
| `BR-07` | Ba trụ: **Internal** = nhóm khai được GVHD xác nhận + đánh giá của GVHD; **External** = quan sát của hội đồng; **Industry** = Analytics Engine và AI Assessment Service | [N] | FWK, TRI | Ba nguồn có **điểm yếu khác nhau** nên kiểm chứng lẫn nhau được. GVHD hiểu nhóm nhất nhưng có thể thiên vị; hội đồng khách quan nhưng chỉ có 45 phút; công cụ không mệt không thiên vị nhưng có thể sai |
| `BR-08` | **Con người quyết định; công cụ chỉ cung cấp bằng chứng** | [N]; [v1.3 §11.2] | TRI | v1.3 nguyên văn: *"người dùng biết kết quả do AI sinh ra và có thể sửa hoặc duyệt lại trước khi kết quả được ghi nhận chính thức"*. **Bất biến số một** của hệ thống |
| `BR-21` | Khung đánh giá đã Published là **bất biến**; mốc giữ nguyên phiên bản đã cấu hình | [N] | FWK | Kết luận của kỳ trước vẫn giải thích được dù kỳ sau đổi ngưỡng |
| `BR-22` | **AI kiểm sản phẩm, không bao giờ kiểm cá nhân** | [N] | FWK | AI đọc sản phẩm, không biết **ai hiểu gì**. Đây là lý do A1 luôn có thêm trụ External: hội đồng hỏi trực tiếp |
| `BR-27` **`[v2.1]`** | Review 1 và 2 ra **biên bản và mục cần xử lý, không có kết luận**; Hội đồng 1.1 ra một trong bốn kết luận. **Biên bản Review 1/2 vẫn lưu ở `MilestoneDecisions`**, nhưng `SuggestedOutcome`, `Outcome`, `OutcomeNote`, `RevisionDueAt` để trống và **không sinh dòng `DecisionStudentOutcomes`** | [1.1 §1.2]; [v1.3 §01] | TRI, `FR-TRI-05`, `06` | Review là góp ý chuyên môn; 1.1 là xét điều kiện và có hiệu lực thật. Câu bổ sung ở v2.1 trả lời câu hỏi *"vậy biên bản Review 1 lưu ở đâu"* — trước đó không tài liệu nào nói, và một handler áp `BR-28` cho Review 1 sẽ hỏng |
| `BR-28` | **Kết luận gợi ý = mức trần xấu nhất** trong các phán định (thứ tự Pass < PassWithRevisions < RetakeDefense2 < Redo); hội đồng chọn bằng hoặc xấu hơn (xấu hơn phải ghi chú), **không bao giờ tốt hơn** | [1.1 §1.2, §II] | `FR-TRI-05`, `06` | [1.1] nguyên văn hai câu: *"Hội đồng luôn chọn mức thấp nhất trong số các mức mà nhóm rơi vào"* và *"hội đồng không có quyền châm chước"*. **Chặn ở backend** |
| `BR-31` **`[v2.1]`** | **Ghi nhận trước – xem minh chứng sau**: bằng chứng Industry bị ẩn khỏi thành viên hội đồng tới khi họ khoá đánh giá ban đầu; sửa sau đó vẫn giữ giá trị ban đầu. **"Bằng chứng Industry" gồm cả ba đường**: quan sát `Source = Industry`, kết quả và phát hiện của AI (`AiClaimResults`, `AiFindings`), và **dashboard Analytics của nhóm đang chấm** | [N] | `FR-OBS-04`, `FR-OBS-10`, `FR-AI-01`, `FR-AI-04`, `FR-ANL-03`, `FR-TRI-03` | Nếu hội đồng thấy kết quả AI trước, họ dễ đồng ý theo AI → **trụ External mất tính độc lập** và triangulation thành giả. `InitialValue` cho phép **đo chính hiện tượng này** trong pilot.<br>v2.1 liệt kê đủ ba đường vì bản 2.0 chỉ neo vào `FR-OBS-04`: phản biện vẫn mở được dashboard Analytics và đọc được finding của AI trước buổi — **đúng thứ quy tắc này cấm**. Thành viên hội đồng vẫn **kích hoạt** được AI trước buổi, chỉ không đọc kết quả |
| `BR-32` | Ở 1.1 **không nhận định bắt buộc nào được `Pending` hay `Conflict`** khi gửi duyệt quyết định; ở Review 1/2 xung đột là cảnh báo, hội đồng ghi nhận trong biên bản | [N] | `FR-TRI-04` | 1.1 có hệ quả thật nên không ra quyết định khi còn bằng chứng mâu thuẫn chưa giải thích |
| `BR-33` | Use case và workflow **chỉ tính là hoàn thành khi demo đạt**; khi các nguồn đồng thuận thì **giá trị External được ưu tiên** làm giá trị cuối | [1.1 §5.2]; [SY] | TRI-2 | [1.1]: *"Chức năng không demo được thì không được tính là hoàn thành"*; *"'chạy được trên máy em' không thay thế được việc chạy thật"* |
| `BR-34` | AI tắt hoặc lỗi → quan sát AI là **`Unavailable`**, nhận định được tính từ các nguồn còn lại | [N]; [v1.3 §11.2] | `FR-AI-05` | Lỗi của nhà cung cấp AI **không được làm hỏng buổi hội đồng** |
| `BR-35` | Mỗi nhận định có **phạm vi hệ quả**. Phạm vi Team giới hạn kết luận cả nhóm (A1: một người gian lận thì cả nhóm chịu); phạm vi Student chỉ giới hạn người đó (A3, S1, S2). **TC9 chấm từng người nhưng phạm vi Team**. Kết luận của sinh viên là mức xấu hơn giữa của nhóm và của chính mình, **không bao giờ tốt hơn nhóm** | [SY]; [1.1 §IV, §VII] | `FR-TRI-05`, `06` | [1.1 §VII]: *"Thành viên không giải thích nổi phần mang tên mình sẽ khiến hội đồng chuyển sang kiểm tra điều kiện A1 — hệ quả áp dụng cho cả nhóm"* |

---

## 3. Quy định từ syllabus

| ID | Quy tắc | Nguồn | Thực thi ở | Câu chữ gốc |
| --- | --- | --- | --- | --- |
| `BR-36` | OGA tính **theo từng sinh viên**; OGA hiện tại = Σ(trọng số × điểm) / Σ(trọng số) **trên các phần đã chấm**, trọng số Report 1–7 = **4, 8, 16, 18, 18, 4, 32**; mỗi phần phải **≥ 2** | [SY] | `FR-ACD-07`, `FR-OBS-03` | Bảng *Report Weighting*; *"The student(s) must re-do the capstone project … if there is **one OGA with a grade less than 2/10**"* |
| `BR-37` | Sinh viên phải dự **≥ 80% số buổi họp** với GVHD mới đủ điều kiện bảo vệ | [SY] | Nhận định S2 | *"Students are required to attend at least **80% of scheduled meetings** with their supervisor(s) to be eligible for the thesis/capstone defense"* |

**Ví dụ `BR-36`.** Ở tuần 14 Report 7 chưa chấm → chỉ tính Report 1–6, tổng trọng số **68**. Điểm 7, 6, 5, 6, 5, 8 → (7·4 + 6·8 + 5·16 + 6·18 + 5·18 + 8·4) / 68 = **5.68**.

**Lỗi hay gặp:** tính **trung bình cộng**. Phải là trung bình **có trọng số**, chia cho tổng trọng số của các phần **có điểm**, không chia cho 100.

[1.1] không nhắc S2 — nếu chỉ làm theo [1.1], hệ thống sẽ thiếu điều kiện này. Đây chính là lý do syllabus được đặt làm căn cứ cao nhất.

---

## 4. Vai trò và hội đồng

| ID | Quy tắc | Nguồn | Thực thi ở | Lý do |
| --- | --- | --- | --- | --- |
| `BR-01` | **Lecturer là role tài khoản; supervisor, reviewer, chair, secretary là phân công** theo nhóm hoặc theo hội đồng | [N] | Mô hình dữ liệu | Cùng một giảng viên có thể là GVHD của nhóm này **và** phản biện của nhóm khác, vai trò đổi theo từng mốc. Nếu làm thành role tài khoản, hệ thống không biết "phản biện của **nhóm nào**" |
| `BR-02` | **GVHD không bao giờ ngồi hội đồng của nhóm mình**, ở bất kỳ vai trò nào | [N] | Bộ kiểm tra xếp lịch | GVHD đã là trụ Internal; ngồi hội đồng thì trụ External **mất tính độc lập** |
| `BR-09` | Thành phần hội đồng theo mốc: Review 1 và 2 — **2 phản biện**; Hội đồng 1.1 — **chủ tịch, phản biện, thư ký**. Quyết định chỉ `Approved` khi **mọi** thành viên duyệt | [v1.3]; [1.1 §1.3] | ACD, TRI | [1.1 §1.3] mô tả đúng ba vai: Chủ tịch điều hành và chốt kết luận; Phản biện đã đọc báo cáo và **tự cài phần mềm trước buổi**, chủ trì kiểm demo; Thư ký ghi biên bản và **chụp màn hình lỗi** |
| `BR-12` | **Tính liên tục của phản biện (chỉ vai Reviewer)**: Review 1 tự do; Review 2 giữ ≥ 1 phản biện của Review 1; phản biện ở 1.1 **chưa từng review nhóm đó** | [N] | Bộ kiểm tra xếp lịch | Review 2 cần người theo dõi được góp ý cũ; 1.1 cần **góc nhìn mới** |
| `BR-13` | Tối đa **2 GVHD** mỗi nhóm, một người là chính | [N] | ACD | |

**`BR-02` và `BR-12` phải được kiểm bởi cùng một service**, dùng chung cho thuật toán xếp lịch (`FR-SCH-05`), thao tác thủ công (`FR-SCH-07`), xếp lại một lượt (`FR-SCH-12`) và thay thành viên hội đồng (`FR-SCH-13`). Viết bốn lần là bảo đảm sẽ lệch nhau.

---

## 5. Lịch

| ID | Quy tắc | Nguồn | Thực thi ở | Lý do |
| --- | --- | --- | --- | --- |
| `BR-03` | Giảng viên đăng ký lịch rảnh **không giới hạn** | [N] | — | Càng nhiều lựa chọn, bài toán xếp lịch càng dễ có nghiệm |
| `BR-04` | Mỗi nhóm đăng ký **đúng `RequiredTeamSlots` (10) slot** mỗi mốc, trước một hạn chung; chỉ leader làm | [N] | `FR-SCH-04` | Đủ dữ liệu cho thuật toán và công bằng giữa các nhóm. **Lưu cả bộ trong một transaction** |
| `BR-10` | **5 slot/ngày**: 07:00–09:15 · 09:30–11:45 · 12:30–14:45 · 15:00–17:15 · 18:15–20:30 | [N] | `DailySlotTemplates` | Là **dữ liệu cấu hình**, không phải hằng số trong code |
| `BR-11` | Mỗi hội đồng tối đa **3 nhóm/slot**, **45 phút** mỗi nhóm, một phòng; nhiều hội đồng chạy song song | [N] | Xếp lịch | 3 × 45 phút = 135 phút, khớp độ dài một slot. 45 phút là lý do `NFR-16` yêu cầu ghi nhận cả buổi không rời màn hình |
| `BR-16` | **Phòng có thể thêm sau khi đã xếp lịch**; gán phòng tối ưu theo hướng ít đổi phòng nhất cho một hội đồng trong ngày | [N] | Pha 2 | Phòng thường được cấp muộn — đây là lý do xếp lịch tách hai pha |

---

## 6. Phạm vi đề tài

| ID | Quy tắc | Nguồn | Thực thi ở | Lý do |
| --- | --- | --- | --- | --- |
| `BR-25` | **v1.0 không bao giờ sửa**; số phiên bản tăng dần; GVHD đánh dấu một bản đã duyệt là **baseline trước hạn của kỳ**; **không tạo phiên bản sau baseline** — sai lệch được giải trình qua phản hồi mục cần xử lý | [v1.3 §02] | REG | [v1.3] liệt kê đúng các lỗi này: *"Sửa đè lên file v1.0 nên không còn bản gốc để đối chiếu"*, *"tiếp tục sửa phiếu sau tuần 6 để 'khớp' với sản phẩm — đây là lỗi bị Hội đồng 1.1 đánh giá nặng"* |
| `BR-26` | **4–7 demo workflow** mỗi nhóm, ít nhất một có nhánh ngoại lệ, phủ hết main actor; **chốt khi quyết định Review 2 được công bố**; sau đó chỉ đổi khi có ghi chú của GVHD hoặc phản biện | [v1.3 §4.4] | REG | Hội đồng 1.1 chấm demo theo danh sách này, nên nhóm **biết trước phải hoàn thành gì đến tuần 13**. Danh sách chốt là **mức tối thiểu** — [1.1 §5.2] cho phép phản biện yêu cầu use case ngoài kịch bản, và `UseCases.DemoResult` ghi được cả những cái đó |

---

## 7. Minh chứng

| ID | Quy tắc | Nguồn | Thực thi ở | Lý do |
| --- | --- | --- | --- | --- |
| `BR-14` | AI **chỉ chạy khi có yêu cầu** và **chỉ trên bộ minh chứng đã `Sealed`** | [N] | `FR-AI-01` | Kiểm soát chi phí, và bảo đảm **AI với hội đồng xem cùng một bộ** |
| `BR-17` | **Một tag mỗi lần tải lên**; số phiên bản do hệ thống đánh theo tag; giữ lại bản cũ | [N] | `FR-EVD-01` | Tên file không đáng tin. Số phiên bản = max + 1 theo tag, tính **bên trong** transaction có khoá dòng `Submissions` |
| `BR-18` | `LockAt` = **00:00 (UTC+7) ngày review** của nhóm; Finalize và huỷ Finalize tuỳ ý trước đó; tới `LockAt` thì niêm phong, tự Finalize bản mới nhất nếu còn `Draft`. **Finalize chỉ khoá tài liệu; commit được lấy tại `LockAt` cho mọi nhóm** | [N] | EVD | Nhóm review 07:00 ngày 30/09 → khoá 00:00 ngày 30/09. Nhóm Finalize lúc 20:00 rồi push tới 23:00 thì **code được chấm là bản 23:00** — cũng chính là bản họ demo sáng hôm sau. Nếu chụp commit lúc Finalize, minh chứng code và bản demo lệch nhau |
| `BR-19` **`[v2.1]`** | **Bộ minh chứng đã niêm phong không bao giờ đổi** — kể cả khi lượt review bị **xếp lại sang slot muộn hơn**: `LockAt` được tính lại nhưng bộ đã `Sealed` giữ nguyên | [1.1 §5.2] | EVD, `FR-SCH-12` | *"Hội đồng đánh giá bản nhóm nộp, không phải bản đang chạy dở trên máy cá nhân"*. Nếu đổi lịch mà mở lại niêm phong, nhóm được thêm thời gian code một cách không công bằng |

---

## 8. Tài khoản, quyền xem và dữ liệu

| ID | Quy tắc | Nguồn | Thực thi ở | Lý do |
| --- | --- | --- | --- | --- |
| `BR-05` | **Chỉ leader** đăng ký slot, tạo phiên bản phiếu, duy trì sổ use case và workflow, khai đóng góp, tải lên, Finalize, huỷ Finalize và phản hồi mục cần xử lý; thành viên khác **chỉ xem** | [N]; [v1.3 §02] | Phân quyền | [v1.3] đặt nguyên tắc **"một người chỉnh sửa"**: *"nhóm trưởng là người duy nhất cập nhật phiếu; các thành viên góp ý qua kênh của nhóm để tránh nhiều bản song song"* |
| `BR-06` | Nhóm, sinh viên, leader và GVHD đến từ **import danh sách nhóm**; giảng viên đến từ **import danh sách giảng viên** | [N] | `FR-ACD-02`, `06` | Một nguồn duy nhất cho mỗi loại tài khoản |
| `BR-15` | Đăng nhập **Google**; mật khẩu dự phòng tuỳ chọn | [N] | AUTH | Trường đã dùng tài khoản Google |
| `BR-20` | **Chỉ tài khoản đã import và đang hoạt động mới đăng nhập được**; Admin đầu tiên được seed lúc deploy | [N] | AUTH | Google xác thực thành công mà email không có trong hệ thống thì **vẫn từ chối** |
| `BR-23` | Sinh viên thấy quyết định, kết quả nhận định và mục cần xử lý **chỉ sau khi `Published`** | [N] | RPT | Quyết định đang `Draft` hay `PendingApproval` chưa phải quyết định |
| `BR-24` | **GVHD thấy bản nháp; thành viên hội đồng chỉ thấy bộ đã niêm phong** | [N] | EVD | GVHD cần theo dõi tiến độ trong kỳ; hội đồng chấm **bản chính thức** |
| `BR-29` | Quyết định được công bố **trong 48 giờ** sau buổi | [1.1 §VIII]; [N] mở rộng | `FR-TRI-09` | [1.1] quy định 48 giờ **cho bảng yêu cầu chỉnh sửa**; nhóm mở rộng cho **mọi quyết định** để thống nhất — khác biệt này phải ghi rõ, không trình bày như thể trường quy định |
| `BR-30` | **PassWithRevisions**: mọi mục Mandatory phải được phản biện của hội đồng `Verified` trước hạn; nếu không, kết luận hiệu lực **tự động thành Redo** | [1.1 §1.2, §VIII] | `FR-TRI-10` | [1.1]: *"Quá hạn hoặc sửa chưa đạt thì kết quả tự động chuyển thành Không đạt"*; *"Giảng viên phản biện là người xác nhận nhóm đã khắc phục đạt yêu cầu"* |
| `BR-38` | Mọi người dùng **xác nhận thông báo xử lý dữ liệu hiện hành** — có nêu việc dùng nhà cung cấp AI bên ngoài — trước khi dùng hệ thống. AI chạy mà không cần xin phép từng nhóm, một khi người dùng đã được thông báo | [N] | `FR-USR-05` | Lưu được **bằng chứng** từng người đã đọc phiên bản nào. Đáp ứng [v1.3 §11.2]: *"nêu rõ dữ liệu người dùng có được gửi ra dịch vụ bên ngoài hay không"* |

---

## 9. Bổ sung sau review chéo

Bốn quy tắc này vá bốn lỗ hổng thật trong thiết kế ban đầu. Đây là nội dung đáng kể khi bảo vệ: nhóm tự tìm ra và vá, không đợi hội đồng chỉ.

| ID | Quy tắc | Nguồn | Thực thi ở | Lỗ hổng nó vá |
| --- | --- | --- | --- | --- |
| `BR-39` | Điều kiện cá nhân (A3, S1, S2) được **tính và hiện trước buổi**. Sinh viên **vẫn dự** Hội đồng 1.1: syllabus cấm dự *thesis defense*, và 1.1 chính là nơi xét điều kiện đó. Kết luận từng sinh viên ghi **mã lý do** | [SY] | `FR-OBS-09` | Ban đầu: phát hiện sinh viên không đủ điều kiện **ngay tại buổi 1.1**, quá muộn để làm gì |
| `BR-40` | **Quan sát Internal thành chỉ đọc khi bộ minh chứng bị niêm phong**, để trụ của GVHD không đổi được sau khi đã có bằng chứng công cụ. GVHD xem dashboard Analytics trong kỳ là **có chủ ý** (formative) | [N] | `FR-OBS-01` | Ban đầu: GVHD vẫn sửa được đánh giá của mình **sau khi thấy kết quả AI** — đúng thứ `BR-31` cấm với hội đồng. Hai khoá ngược chiều, cùng mục đích: **không ai được chỉnh trụ của mình sau khi nhìn thấy trụ khác** |
| `BR-41` | Khi xử lý xung đột bằng cách kiểm lại các mục bị lệch, **chỉ mục hội đồng đã xác minh mới làm đổi giá trị External**; nếu phán định còn phụ thuộc mục chưa xác minh thì phải xác minh tiếp hoặc ghi lý do | [N] | `FR-TRI-04` | Ban đầu: không có quy tắc nào nói giá trị cuối tính thế nào sau khi hội đồng kiểm **một phần** |
| `BR-42` | Demo tại buổi phải chạy **đúng commit đã niêm phong**; phản biện ghi SHA mà bản demo hiển thị, **lệch thì hệ thống báo cho hội đồng** | [1.1 §5.2] | `FR-OBS-05` | Ban đầu: không có cách phát hiện nhóm demo bản khác bản nộp |

---

## 10. Checklist quy tắc *(app)* — test plan tối thiểu

Quy tắc *(app)* trải qua nhiều bảng nên **không ép được bằng constraint SQL** — phải viết ở tầng ứng dụng và phải có test, nếu không sẽ âm thầm sai. `NFR-17` yêu cầu **mỗi dòng dưới đây có một unit test**.

Cùng danh sách này, bằng tiếng Anh, nằm ở `triassess-database-design.md` §13 — **hai bản phải trùng nhau**.

| # | Quy tắc | Bảng |
| --- | --- | --- |
| 1 | `BR-02` GVHD không giữ vai trò nào trong hội đồng của nhóm mình | `CouncilMembers`, `TeamSupervisors`, `ReviewSessions` |
| 2 | Số thành viên mỗi vai khớp `RoundCouncilRoles` | `CouncilMembers`, `RoundCouncilRoles` |
| 3 | `BR-12` Chính sách phản biện (`Free` · `KeepAtLeastOne` · `AllNew`) áp lên vai Reviewer | `CouncilMembers`, `ReviewSessions` |
| 4 | `BR-04` Đúng `RequiredTeamSlots` slot, một transaction, trước hạn | `TeamAvailabilities`, `AssessmentRounds` |
| 5 | `BR-05` Chỉ leader thực hiện các thao tác ghi của nhóm | `TeamAvailabilities`, `Submissions`, `RegistrationFormVersions`, `UseCases`, `DemoWorkflows`, `ContributionDeclarations` |
| 6 | `BR-13` Tối đa 2 GVHD | `TeamSupervisors` |
| 7 | `BR-17` Version = max + 1 theo tag, **dưới khoá dòng** `Submissions` | `SubmissionArtifacts`, `Submissions` |
| 8 | `BR-18`/`BR-19` Tải lên, Finalize, huỷ Finalize, job niêm phong **idempotent** | `Submissions` |
| 9 | `BR-21` Chỉ khung `Published` được gán vào mốc; `Published` là chỉ đọc | `AssessmentRounds`, `AssessmentFrameworks` |
| 10 | `BR-22` Nhận định `Individual` **không được có nguồn Industry AI** | `ClaimSources`, `ClaimDefinitions` |
| 11 | `BR-25` v1.0 bất biến; không tạo phiên bản sau baseline; baseline trước hạn của kỳ | `RegistrationFormVersions`, `Terms` |
| 12 | `BR-26` 4–7 workflow, có nhánh ngoại lệ, chốt sau Review 2 | `DemoWorkflows` |
| 13 | **TRI-2** tính đồng thuận theo từng `ValueType` và `Tolerance` | `ClaimObservations`, `ClaimResults` |
| 14 | `BR-28` Kết luận gợi ý = mức trần xấu nhất; kết luận **không được tốt hơn** | `ClaimResults`, `MilestoneDecisions` |
| 15 | `BR-35` Mức trần Team áp lên mọi sinh viên; mức trần Student chỉ áp người đó; kết luận sinh viên **không bao giờ tốt hơn** nhóm | `ClaimDefinitions`, `DecisionStudentOutcomes` |
| 16 | `BR-36` OGA hiện tại = trung bình có trọng số các phần **đã chấm**; tổng trọng số = 100 | `OgaComponents`, `OgaScores` |
| 17 | `BR-38` Mọi request trừ đăng nhập và chính thông báo đều bị từ chối tới khi xác nhận phiên bản thông báo hiện hành | `PrivacyNoticeAcknowledgements`, `SystemSettings` |
| 18 | `BR-39` Điều kiện cá nhân tính lại khi OGA hoặc điểm danh đổi; lưu mã lý do | `ClaimResults`, `DecisionStudentOutcomes` |
| 19 | `BR-40` Quan sát Internal ghi tay **chỉ đọc sau khi niêm phong** | `ClaimObservations`, `Submissions` |
| 20 | `BR-41` Chỉ mục **đã xác minh** mới làm đổi giá trị External | `ClaimResults` |
| 21 | `BR-42` SHA bản demo được so với commit đã niêm phong | `ReviewSessions`, `Submissions` |
| 22 | `BR-29` Công bố trong `DecisionPublishHours`, cảnh báo khi trễ | `MilestoneDecisions` |
| 23 | `BR-30` Theo dõi tại `RevisionDueAt` → `EffectiveOutcome = Redo` cho **nhóm và từng sinh viên** nếu còn mục Mandatory chưa `Verified` | `MilestoneDecisions`, `ActionItems`, `DecisionStudentOutcomes` |
| 24 | `BR-31` Bằng chứng Industry bị che tới `JudgmentLockedAt`; `InitialValue` được giữ | `ReviewSessions`, `ClaimObservations` |
| 25 | `BR-32` Ở 1.1 không còn `Conflict`/`Pending` trên nhận định bắt buộc khi gửi duyệt | `ClaimResults`, `MilestoneDecisions` |
| 26 | Duyệt = **mọi** thành viên hội đồng; sửa hoặc từ chối **xoá sạch** chữ ký | `DecisionApprovals` |
| 27 | Tổng tỉ lệ đóng góp = 100 | `ContributionDeclarations` |
| 28 | `AssessmentRounds.FrameworkId` trỏ tới khung đã `Published` **và cùng `MilestoneType`** | `AssessmentRounds`, `AssessmentFrameworks` |
| 29 **`[v2.1]`** | `FR-ACD-08` Mốc chuyển trạng thái **đúng thứ tự, không nhảy cóc**; `Closed` chỉ khi mọi `ReviewSessions` ở `Completed`/`Cancelled` **và** mọi `MilestoneDecisions` ở `Published` | `AssessmentRounds`, `ReviewSessions`, `MilestoneDecisions` |
| 30 **`[v2.1]`** | `BR-31` mở rộng: **kết quả AI, phát hiện AI và dashboard Analytics** cũng bị che với thành viên hội đồng tới `JudgmentLockedAt` của lượt đó | `AiClaimResults`, `AiFindings`, `MetricValues`, `ReviewSessions` |
| 31 **`[v2.1]`** | `BR-27` Quyết định Review 1/2 để trống `SuggestedOutcome`, `Outcome` và **không sinh** `DecisionStudentOutcomes`; `BR-28` không áp dụng ở hai mốc này | `MilestoneDecisions`, `DecisionStudentOutcomes`, `AssessmentRounds` |
| 32 **`[v2.1]`** | `FR-SCH-12`/`13` Huỷ lượt bắt buộc có lý do và bị từ chối khi quyết định đã `Approved`/`Published`; thay thành viên hội đồng **chỉ khi mọi lượt còn `Scheduled`**; cả hai dùng chung bộ kiểm tra `BR-02`/`BR-12` | `ReviewSessions`, `CouncilMembers`, `MilestoneDecisions` |

---

## 11. Quy tắc hay bị code sai

Danh sách kiểm khi review PR. Mỗi dòng là một lỗi đã được dự đoán trước.

| Quy tắc | Sai thường gặp | Làm đúng |
| --- | --- | --- |
| `BR-28` | Chỉ **ẩn nút "Pass"** trên giao diện | Backend **từ chối** request có kết luận tốt hơn gợi ý, trả `BusinessRuleException` |
| `BR-31` | FE ẩn dữ liệu AI nhưng **API vẫn trả về** | Query ở backend **không trả** quan sát `Source = Industry` cho thành viên hội đồng khi `JudgmentLockedAt` còn null. Mở DevTools thấy được là **defect** |
| `BR-31` **`[v2.1]`** | Chỉ che quan sát `Source = Industry`, **quên dashboard Analytics và endpoint `AiFindings`** | Che **cả ba đường** cho thành viên hội đồng của nhóm đó: `ClaimObservations` Industry, `AiClaimResults`/`AiFindings`, và dashboard `FR-ANL-03`. Kích hoạt AI thì vẫn cho |
| `BR-27` **`[v2.1]`** | Handler quyết định chạy `BR-28` cho **mọi mốc** → Review 1 nổ vì không có `SuggestedOutcome` | Kiểm `AssessmentRounds.MilestoneType`: chỉ `EligibilityCommittee` mới tính kết luận gợi ý và áp `BR-28` |
| `BR-35` | Áp OGA < 5 của **một người** thành kết luận **cả nhóm** | Đọc `ClaimDefinitions.ConsequenceScope`; Team-scope vào `MilestoneDecisions`, Student-scope vào `DecisionStudentOutcomes` |
| `BR-36` | Tính OGA bằng **trung bình cộng** | Trung bình **có trọng số**, chia cho tổng trọng số của các phần **đã chấm** |
| `BR-04` | Lưu **từng slot một** | Lưu cả bộ trong **một transaction**; validate số lượng trước khi commit |
| `BR-17` | Tính `max + 1` **ngoài** transaction | Tính **bên trong** transaction có `UPDLOCK` trên dòng `Submissions` |
| `BR-18` | Job niêm phong chạy hai lần **tạo dữ liệu trùng**; hoặc lấy commit **lúc Finalize** | Job **idempotent**; commit **chỉ** lấy trong job niêm phong |
| `BR-40` | Cho GVHD sửa đánh giá tới khi hội đồng gửi duyệt | Khoá quan sát Internal **ngay khi niêm phong** |
| `BR-21` | Cho sửa `ClaimDefinitions` của khung đã Published "vì chỉ sửa chính tả" | Mọi thay đổi → **version mới** |
| `BR-30` | Job theo dõi chỉ đổi kết luận của **nhóm** | Đổi `EffectiveOutcome` cho **nhóm và từng sinh viên** |
| `BR-09` | Cho công bố khi **thiếu một chữ ký** | Kiểm đủ số `DecisionApprovals` = số `CouncilMembers` của hội đồng đó |
| `BR-19` **`[v2.1]`** | Xếp lại lượt sang slot muộn hơn rồi **mở lại bộ đã niêm phong** cho nhóm nộp thêm | `LockAt` tính lại, nhưng `Status = Sealed` **giữ nguyên**; cảnh báo PM rằng nhóm vẫn bị chấm trên bản cũ |
| — | Sửa quyết định khi đang `PendingApproval` mà **giữ nguyên chữ ký** | Mọi sửa đổi → **xoá toàn bộ `DecisionApprovals`, về `Draft`** |

---

## 12. Mỗi quy tắc sống ở tầng nào

Để tránh cùng một quy tắc bị viết hai nơi.

| Tầng | Quy tắc | Vì sao ở đây |
| --- | --- | --- |
| **Domain** | `BR-28`, `BR-33`, `BR-34`, `BR-35`, `BR-36`, `BR-41` | Logic thuần, không cần database, test được bằng unit test không cần hạ tầng |
| **Application — validator** | `BR-04`, `BR-13`, `BR-26` | Kiểm hình dạng đầu vào |
| **Application — handler** | `BR-02`, `BR-05`, `BR-12`, `BR-14`, `BR-21`, `BR-23`, `BR-25`, `BR-27`, `BR-29`, `BR-32`, `BR-40` | Cần truy vấn database: phân công, trạng thái, deadline. `BR-27` ở đây vì handler phải đọc `MilestoneType` trước khi quyết định có tính kết luận hay không |
| **Application — query** | `BR-31`, `BR-24` | Phải lọc **tại chỗ sinh dữ liệu**, không lọc ở frontend |
| **Infrastructure — transaction** | `BR-04`, `BR-17`, `BR-18` | Chống tranh chấp đồng thời; `UPDLOCK` trên dòng `Submissions` |
| **Infrastructure — job** | `BR-18`, `BR-30`, `BR-39` | Kích hoạt theo thời gian, phải idempotent |
| **Database — constraint** | `BR-01`, `BR-06`, `BR-20` | Bảo đảm ở mức dữ liệu, không phụ thuộc đường ghi |
| **Cấu hình, không phải code** | `BR-09`, `BR-10`, `BR-11`, `BR-16`, trọng số của `BR-36`, ngưỡng và mức trần mọi nhận định | `NFR-21` — đổi không cần deploy |

---

## 13. Mỗi quy tắc đụng bảng nào

| BR | Bảng |
| --- | --- |
| `BR-02` | `CouncilMembers`, `TeamSupervisors`, `ReviewSessions` |
| `BR-03` | `LecturerAvailabilities` |
| `BR-04` | `TeamAvailabilities`, `AssessmentRounds` |
| `BR-05` | `TeamAvailabilities`, `Submissions`, `RegistrationFormVersions`, `UseCases`, `DemoWorkflows`, `ContributionDeclarations` |
| `BR-06` | `ImportBatches`, `Teams`, `Students`, `Lecturers` |
| `BR-09` | `CouncilMembers`, `RoundCouncilRoles`, `DecisionApprovals` |
| `BR-10` | `DailySlotTemplates` |
| `BR-11` | `AssessmentRounds.TeamsPerCouncilSlot`, `ReviewSessions.Position` |
| `BR-12` | `CouncilMembers`, `AssessmentRounds.ReviewerPolicy` |
| `BR-13` | `TeamSupervisors` |
| `BR-14` | `AiAssessmentRuns`, `Submissions` |
| `BR-15`, `BR-20` | `Users` |
| `BR-16` | `Rooms`, `CouncilSlots` |
| `BR-17` | `SubmissionArtifacts`, `Submissions` |
| `BR-18`, `BR-19` | `Submissions`; `ReviewSessions` (xếp lại lượt thì tính lại `LockAt`) |
| `BR-21` | `AssessmentRounds`, `AssessmentFrameworks` |
| `BR-22` | `ClaimSources`, `ClaimDefinitions` |
| `BR-23` | `MilestoneDecisions.Status` |
| `BR-24` | `SubmissionArtifacts`, `Submissions.Status` |
| `BR-25` | `RegistrationFormVersions`, `Terms` |
| `BR-26` | `DemoWorkflows` |
| `BR-27` | `MilestoneDecisions` (Review 1/2: `SuggestedOutcome`, `Outcome`, `OutcomeNote`, `RevisionDueAt` để trống), `DecisionStudentOutcomes`, `AssessmentRounds.MilestoneType` |
| `BR-28` | `ClaimResults`, `MilestoneDecisions` |
| `BR-29` | `MilestoneDecisions`, `AssessmentRounds.DecisionPublishHours` |
| `BR-30` | `MilestoneDecisions`, `ActionItems`, `DecisionStudentOutcomes` |
| `BR-31` | `ReviewSessions.JudgmentLockedAt`, `ClaimObservations.InitialValue`, `AiClaimResults`, `AiFindings`, `MetricValues` |
| `BR-32` | `ClaimResults`, `MilestoneDecisions` |
| `BR-33` | `UseCases.DemoResult`, `ClaimResults.FinalValue` |
| `BR-34` | `ClaimObservations.Status` |
| `BR-35` | `ClaimDefinitions.ConsequenceScope`, `DecisionStudentOutcomes` |
| `BR-36` | `OgaComponents`, `OgaScores` |
| `BR-37` | `ClaimObservations` (S2, GVHD nhập tay) |
| `BR-38` | `PrivacyNoticeAcknowledgements`, `SystemSettings` |
| `BR-39` | `ClaimResults`, `DecisionStudentOutcomes.ReasonClaimCodes` |
| `BR-40` | `ClaimObservations`, `Submissions` |
| `BR-41` | `ClaimResults` |
| `BR-42` | `ReviewSessions.DemoBuildSha`, `Submissions.CommitSha` |

**Hai cột dễ nhầm trong `ClaimDefinitions`.** `Scope` = nhận định được **đánh giá** ở cấp nào (`Team` · `Individual`); `ConsequenceScope` = mức trần của nó **áp lên ai** (`Team` · `Student`). A1 và TC9 là `Individual` + `Team`: chấm từng người, cả nhóm chịu. A3, S1, S2 là `Individual` + `Student`. Nhầm hai cột này là làm sai `BR-35`.

---

## 14. Lịch sử thay đổi

### 14.1 v2.2 · 2026-10-04 — đồng bộ số thứ tự bộ tài liệu

Bộ tài liệu đánh số đi từ 6 lên **7 file** khi `triassess-review-1-2.md` ra đời (2026-10-02).
Dòng `Tài liệu` ở header đổi `x/6` → `x/7`. Không nội dung nào khác đổi.
Các mục lịch sử cũ nói "bộ tài liệu 6 file" **giữ nguyên** — chúng mô tả đúng trạng thái lúc đó.

### 14.2 v2.1 · 2026-10-01

Đi kèm `triassess-functional-requirements.md` v2.1. **Không thêm BR mới** — bốn FR mới ở bản đó không sinh quy tắc nghiệp vụ mới, chúng chỉ lấp chỗ trống về *ai được làm gì*. Ba quy tắc được nói rõ hơn vì bản 2.0 để hở chỗ mà code chắc chắn làm sai:

| Quy tắc | Nói thêm gì | Vì sao |
| --- | --- | --- |
| `BR-27` | Review 1/2 **vẫn lưu biên bản ở `MilestoneDecisions`** với phần kết luận để trống | Bản 2.0 nói "không có kết luận" nhưng không nói lưu ở đâu; handler áp `BR-28` cho Review 1 sẽ hỏng |
| `BR-31` | "Bằng chứng Industry" gồm **cả ba đường**: quan sát Industry, kết quả/phát hiện AI, và dashboard Analytics | Bản 2.0 chỉ neo vào `FR-OBS-04`, nên `FR-ANL-03` và `FR-AI-04` vẫn cho phản biện xem trước buổi — đúng thứ `BR-31` cấm |
| `BR-19` | Xếp lại lượt review **không mở lại** bộ đã niêm phong | `FR-SCH-12` mới cho phép đổi lịch sau khi áp dụng, tạo ra tình huống bản 2.0 chưa gặp |

Checklist §10 đi từ **28 → 32** dòng (thêm 29–32), và được tuyên bố trùng với `triassess-database-design.md` §13. `BR-02`/`BR-12` nay dùng chung validator với bốn FR thay vì hai.

**Trạng thái: đề xuất của nhóm, chưa được GVHD duyệt.** Việc còn mở nằm ở `triassess-functional-requirements.md` §8.3.

### 14.3 v2.0 · 2026-10-01

Phiên bản đầu của bộ tài liệu 6 file, tách từ SRS: 42 BR · 28 quy tắc *(app)*.
