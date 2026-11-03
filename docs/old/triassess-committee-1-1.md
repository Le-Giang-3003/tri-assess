# TriAssess — Hội đồng 1.1

| | |
| --- | --- |
| Mã đề tài | FA26SE121 |
| Tài liệu | 6/7 — Committee 1.1: bộ nhận định, ba trụ, thuật toán, kết luận |
| Phiên bản | 2.1 · 2026-10-04 |
| Phạm vi | **25 nhận định** · 3 trụ · 4 kết luận |

> **Về phiên bản 2.1.** Dòng `Tài liệu` đổi `6/6` → `6/7` (bộ tài liệu đánh số đi từ 6 lên 7 khi
> `triassess-review-1-2.md` ra đời). Không nhận định nào, ngưỡng nào, mức trần nào đổi.
> `triassess-database-design.md` §14 mục 5 ghi nhận một việc còn mở phát sinh từ file này: hai
> nguồn quy tắc của `C1a` và `C3` (§7, §7.2) chưa được đặt tên `CheckKey` ở bất kỳ tài liệu nào.
>
> Tài liệu quan trọng nhất của bộ. Nó trả lời ba câu hỏi:
> 1. Hội đồng 1.1 phải kiểm tra những gì, theo văn bản nào?
> 2. Với từng thứ phải kiểm tra, ai cung cấp bằng chứng: con người, Analytics hay AI?
> 3. Một buổi 1.1 chạy trong TriAssess từ đầu tới cuối trông như thế nào?

**Ký hiệu nguồn:** **[SY]** Syllabus SEP490 ID 14085 · **[1.1]** Hướng dẫn chuẩn bị bảo vệ 1.1 · **[v1.3]** Hướng dẫn Review & Hội đồng v1.3.

---

## 1. Ý tưởng trong một câu

Hội đồng 1.1 **không chấm điểm**. Hội đồng trả lời đúng một câu hỏi: *"nhóm này đã đủ điều kiện ra bảo vệ chính thức chưa"* — bằng cách **đối chiếu nhiều nguồn**.

TriAssess không thay hội đồng quyết định. Nó **chuẩn bị sẵn bằng chứng từ công cụ**, **so bằng chứng đó với nhận định của con người**, và **chỉ ra chỗ lệch** để hội đồng hỏi đúng chỗ. Cuối cùng hệ thống **tính kết luận tốt nhất còn được phép** theo đúng quy tắc của trường, để hội đồng không vô tình châm chước.

[1.1 §1.1] mô tả đúng bản chất này: *"Hội đồng không chấm điểm học phần; hội đồng trả lời một câu hỏi duy nhất: nhóm này đã đủ điều kiện ra bảo vệ chính thức chưa?"* và *"đây không phải là buổi 'diễn tập cho vui'. Kết luận của hội đồng có hiệu lực."*

---

## 2. Hai mươi lăm nhận định

Mỗi thứ hội đồng phải kiểm là một **nhận định** (claim), lưu trong `ClaimDefinitions` của khung `SE-COMMITTEE-1.1 v1`.

### 2.1 Điều kiện bắt buộc A, B, C

| Mã | Điều kiện | Nguồn | Scope · ConsequenceScope | Mức trần khi không đạt |
| --- | --- | --- | --- | --- |
| **A1** | Tài liệu và phần mềm do chính nhóm làm, **từng người chứng minh được** | [1.1 §2.1]; [SY] | Individual · **Team** | **Redo** |
| **A2** | Demo được **ít nhất một use case trọn vẹn** | [1.1 §2.1] | Team · Team | **Redo** |
| **A3** | **Không phần OGA nào dưới 2/10** | [1.1 §2.1]; [SY] *"one OGA with a grade less than 2/10"* | Individual · **Student** | Redo cho sinh viên đó |
| **B1** | Hoàn thành **≥ 75%** use case đăng ký ở Report 3 | [1.1 §2.2]; [SY] *"less than 75% … submitted in Report 3 at the end of week 3"* | Team · Team | **RetakeDefense2** |
| **B2** | **≥ 20 use case cỡ trung bình** (3–7 transaction) đã hoàn thành | [1.1 §2.2]; [SY] *"fewer than 20 average use cases … 3–7 transactions"* | Team · Team | RetakeDefense2 |
| **B3** | **Không quá 3 lỗi logic** lập trình nghiêm trọng | [1.1 §2.2]; [SY] | Team · Team | RetakeDefense2 |
| **B4** | **Không quá 1 lỗi show-stopper** | [1.1 §2.2]; [SY] *"prevents an end user from completing their use case"* | Team · Team | RetakeDefense2 |
| **B5** | Không phải **cả nhóm** có OGA hiện tại dưới 5 | [SY] *"the **whole team** has OGA less than 5/10"* | Team · Team | RetakeDefense2 |
| **C1a** | Đủ **Report 1–6** | [SY] Course Schedule session 15; [v1.3 §01, §05] | Team · Team | **PassWithRevisions** |
| **C1b** | Report viết bằng **tiếng Anh** | [1.1 §2.3]; [SY] *"required to be written in English"* | Team · Team | PassWithRevisions |
| **C2** | **Cài được trên máy sạch** theo tài liệu của nhóm | [1.1 §2.3] | Team · Team | PassWithRevisions |
| **C3** | Có **slide và kịch bản demo** nộp trước | [1.1 §2.3] | Team · Team | PassWithRevisions |
| **C4** | Có **bảng phân công và minh chứng đóng góp** | [1.1 §2.3, Phụ lục C]; [v1.3 §4.3] | Team · Team | PassWithRevisions |
| **C5** | Đủ **4–5 thành viên và tất cả có mặt** | [1.1 §2.3]; [SY] *"Team size: 4–5 members"* | Team · Team | PassWithRevisions |

[1.1 §2.3] nói rõ hệ quả của nhóm C: *"Thiếu các mục dưới đây, kết luận tốt nhất nhóm có thể nhận là 'Được bảo vệ lần 1 (chỉnh sửa gửi lại)' — nghĩa là nhóm **mất quyền được kết luận sạch, chỉ vì hồ sơ**."*

**Vì sao C1 tách thành C1a và C1b.** Hai phép kiểm tra đo **hai thứ khác nhau**: có đủ tài liệu hay không, và viết bằng ngôn ngữ nào. Mỗi nhận định chỉ có **một giá trị cho mỗi trụ**; gộp chung thì khi AI lỗi, cả phần kiểm tra tài liệu cũng mất theo. Vì kết luận lấy mức trần xấu nhất, hai nhận định con tự động mang nghĩa "cả hai phải đạt".

**Vì sao C1a là Report 1–6, không phải 1–7.** [1.1 §2.3] ghi "đủ 7 báo cáo". Nhưng syllabus Course Schedule session 15 ghi Report 7 là *"Final Project Report, including completed Reports No. 1–6"*, nộp **tuần 15** — sau Hội đồng 1.1 tuần 14. [v1.3 §01] và [v1.3 §05] cũng chỉ liệt kê Report 1–6 trong hồ sơ 1.1. **3/3 văn bản ủng hộ cách của nhóm.**

### 2.2 Hai điều kiện cá nhân chỉ có trong syllabus

| Mã | Điều kiện | Nguồn | Scope · ConsequenceScope | Mức trần khi không đạt |
| --- | --- | --- | --- | --- |
| **S1** | OGA hiện tại của sinh viên **≥ 5** | [SY] *"not allowed to join the thesis defense (and therefore fail the subject) if: Their OGA is less than 5/10"* | Individual · **Student** | Redo cho sinh viên đó (không được bảo vệ, trượt môn) |
| **S2** | Dự **≥ 80% số buổi họp** với GVHD | [SY] *"attend at least 80% of scheduled meetings with their supervisor(s) to be eligible for the thesis/capstone defense"* | Individual · **Student** | Redo cho sinh viên đó |

**[1.1] không nhắc S1 và S2.** Nếu chỉ làm theo [1.1], hệ thống sẽ thiếu hai điều kiện có thật trong syllabus. Đây là lý do syllabus được đặt làm căn cứ cao nhất, và là một luận điểm mạnh khi bảo vệ: nhóm đọc văn bản gốc, không chỉ đọc hướng dẫn.

Hệ thống không có giá trị kết luận riêng cho "trượt môn" — nó dùng `Redo` ở phạm vi Student và phân biệt bằng `DecisionStudentOutcomes.ReasonClaimCodes` = `S1` hoặc `S2`.

### 2.3 Chín tiêu chí đánh giá theo mức

Mỗi tiêu chí ở một trong ba mức: **Đạt / Cần sửa / Không đạt**. **TC3, TC7, TC9 là trọng yếu** (`IsCritical = 1`).

| Mã | Tiêu chí | Cần sửa → | Không đạt → | Scope · ConsequenceScope |
| --- | --- | --- | --- | --- |
| TC1 | Giới thiệu đồ án, phát biểu bài toán | PassWithRevisions | RetakeDefense2 | Team · Team |
| TC2 | Kế hoạch và quản trị dự án | PassWithRevisions | RetakeDefense2 | Team · Team |
| **TC3** | **Đặc tả yêu cầu (SRS) khớp sản phẩm** | **RetakeDefense2** | **RetakeDefense2** | Team · Team |
| TC4 | Thiết kế (SDD) khớp mã nguồn | PassWithRevisions | RetakeDefense2 | Team · Team |
| TC5 | Kiểm thử | PassWithRevisions | RetakeDefense2 | Team · Team |
| TC6 | Tài liệu hướng dẫn sử dụng và cài đặt | PassWithRevisions | RetakeDefense2 | Team · Team |
| **TC7** | **Hiện thực và demo sản phẩm** | **RetakeDefense2** | **RetakeDefense2** | Team · Team |
| TC8 | Kỹ năng thuyết trình | PassWithRevisions | RetakeDefense2 | Team · Team |
| **TC9** | **Hỏi đáp và trách nhiệm cá nhân** | **RetakeDefense2** | **RetakeDefense2** | **Individual · Team** |

**Cách hiểu tiêu chí trọng yếu.** [1.1 §IV] ghi: *"chỉ cần một trong ba không ở mức Đạt, nhóm không thể nhận kết luận 'Được bảo vệ lần 1'."* Nhóm chốt cách hiểu: không được cả kết luận 1 lẫn kết luận 2, nên rơi xuống **RetakeDefense2**. Đây là **suy luận của nhóm, không phải câu chữ của hướng dẫn** — phải chuẩn bị bảo vệ cách hiểu này.

**Vì sao TC9 chấm từng người nhưng hệ quả cả nhóm.** Đúng câu chữ [1.1 §IV] (*"**nhóm** không thể nhận kết luận…"*) và [1.1 §6.2]: *"Thành viên không giải thích nổi phần mang tên mình sẽ khiến hội đồng chuyển sang kiểm tra điều kiện A1 về liêm chính học thuật — **hệ quả áp dụng cho cả nhóm**."*

### 2.4 Hai cột dễ nhầm

| Cột | Trả lời | Giá trị |
| --- | --- | --- |
| `Scope` | Nhận định được **đánh giá** ở cấp nào | `Team` · `Individual` |
| `ConsequenceScope` | Mức trần của nó **áp lên ai** | `Team` · `Student` |

**A1 và TC9 là `Individual` + `Team`**: chấm từng người, nhưng cả nhóm chịu hệ quả. A3, S1, S2 là `Individual` + `Student`. Nhầm hai cột này là làm sai `BR-35`.

---

## 3. Bốn kết luận và quy tắc "mức thấp nhất"

| Kết luận [1.1 §1.2] | Trong hệ thống | Thứ tự | Nhóm làm gì tiếp |
| --- | --- | --- | --- |
| Được bảo vệ lần 1 | `Pass` | 1 (tốt nhất) | Ra bảo vệ chính thức theo lịch |
| Được bảo vệ lần 1 (chỉnh sửa gửi lại) | `PassWithRevisions` | 2 | Sửa đúng các mục **Bắt buộc** và nộp lại đúng hạn |
| Sửa lại để bảo vệ lần 2 | `RetakeDefense2` | 3 | Không ra bảo vệ đợt này; bảo vệ lần 2 theo lịch Khảo thí |
| Không đạt (làm lại khoá luận) | `Redo` | 4 (xấu nhất) | Thực hiện lại đồ án |

[1.1] ghi hai câu quyết định toàn bộ thiết kế của module Triangulation:

> *"Hội đồng luôn chọn **mức thấp nhất** trong số các mức mà nhóm rơi vào."* — [1.1 §1.2]
>
> *"Hội đồng **không có quyền châm chước**."* — [1.1 §II]

TriAssess hiện thực đúng hai câu này:

- Mỗi nhận định không đạt có một **mức trần**.
- **Kết luận gợi ý = mức trần xấu nhất** trong tất cả các phán định.
- Hội đồng chọn **bằng hoặc xấu hơn** gợi ý (xấu hơn phải ghi chú), **không bao giờ tốt hơn** (`BR-28`). **Chặn ở backend**, không chỉ ẩn nút ở UI.

Với điều kiện cá nhân (A3, S1, S2), mức trần chỉ áp lên **sinh viên đó**; **kết luận của một sinh viên không bao giờ tốt hơn kết luận của nhóm** (`BR-35`).

Ba điều kiện này được **tính ngay khi GVHD nhập dữ liệu** và cảnh báo trước buổi (`BR-39`). Sinh viên **vẫn dự buổi 1.1** — syllabus cấm dự *thesis defense*, và 1.1 chính là nơi xét điều kiện đó.

---

## 4. Ba trụ cung cấp bằng chứng

| Trụ | Gồm | Điểm mạnh | Điểm yếu |
| --- | --- | --- | --- |
| **Internal** | Nhóm khai (sổ use case, bảng đóng góp) → GVHD xác nhận; đánh giá của GVHD; điểm OGA; tỉ lệ dự họp | Người hiểu nhóm nhất, theo dõi suốt kỳ | Có thể thiên vị |
| **External** | Hội đồng: kết quả demo, lỗi khi demo, điểm danh, hỏi đáp, đánh giá theo mức | Quan sát trực tiếp, độc lập | Chỉ có 45 phút |
| **Industry** | **Analytics** (GitHub, SonarQube, coverage), **quy tắc hệ thống** (kiểm hồ sơ), **AI** (đối chiếu tài liệu–code) | Nhanh, không mệt, không thiên vị, quét được 100% | Có thể sai |

**Vì sao triangulation có giá trị.** Mỗi trụ có điểm yếu riêng, và **ba điểm yếu đó không trùng nhau**. Khi cả ba đồng ý, kết luận đáng tin. Khi lệch, **đó chính là chỗ cần hỏi**.

---

## 5. Analytics làm gì — cụ thể từng con số

Analytics là **tính toán xác định** (cùng đầu vào luôn ra cùng kết quả), **không dùng AI**. Nguồn dữ liệu: commit và pull request đồng bộ từ GitHub **suốt kỳ**, và snapshot chụp **đúng commit đã niêm phong**.

| Metric | Cách tính | Dùng cho | Vì sao đúng tinh thần văn bản |
| --- | --- | --- | --- |
| `commit_share` | Tỉ lệ commit (**không tính commit merge**) của từng sinh viên, khớp qua `Students.GitHubUsername` | **C4** | [v1.3 §4.3]: *"Số giờ phải khớp với bằng chứng: commit log, issue/task trên công cụ quản lý, lịch sử chỉnh sửa tài liệu, biên bản họp tuần."* So tỉ lệ khai với tỉ lệ commit; lệch quá ngưỡng thì gắn cờ |
| `owned_path_commit_share` | Trong các đường dẫn code sinh viên khai là mình phụ trách (`OwnedPaths`, mẫu glob), tỉ lệ commit do chính người đó tạo | **A1** | [1.1 §2.1]: *"đối chiếu lịch sử commit với người khai là tác giả"* |
| `commit_week_concentration` | Tỉ lệ commit rơi vào **3 tuần cuối** trước khi niêm phong | **TC2** | [1.1 §VII]: *"Toàn bộ commit dồn vào 2–3 tuần cuối → TC2 bị đánh giá thấp và hội đồng sẽ hỏi sâu về liêm chính học thuật"* |
| `active_weeks` | Số tuần có commit, tính từ tuần 1 | TC2, cảnh báo sớm | [1.1 §III]: hồ sơ phải có *"lịch sử commit đầy đủ từ tuần 1 đến hiện tại"* |
| `pr_review_ratio` | Tỉ lệ pull request có ít nhất một review | TC2 (tham khảo) | Quy trình PR nhóm cam kết ở [v1.3 §4.2] |
| `line_coverage`, lỗi SonarQube | Từ báo cáo CI của nhóm | TC5 (tham khảo) | Đối trọng với lỗi [1.1 §VII] nêu: *"Test report toàn bộ 'pass', không có nhật ký lỗi nào"* |

**Quy đổi số sang mức.** Ví dụ TC2: `commit_week_concentration` ≤ `PassThreshold` → Đạt; ≥ `FailThreshold` → Không đạt; ở giữa → Cần sửa. Hai ngưỡng này là **cấu hình** trong `ClaimSources`, không nằm trong code (`NFR-21`).

**Analytics không thay được hội đồng ở A1.** Tỉ lệ commit cao **không chứng minh** sinh viên hiểu code (có thể copy). Tỉ lệ thấp **không chứng minh** họ không làm (có thể pair-programming). Vì vậy A1 luôn có thêm trụ External: hội đồng hỏi trực tiếp — đúng cách [1.1 §6.2] mô tả: *"Hãy mở đoạn mã xử lý chức năng Y và giải thích luồng chạy."*

---

## 6. AI làm gì — cụ thể từng kiểm tra

AI được dùng cho những việc **đọc hiểu** mà tính toán xác định không làm được.

| Kiểm tra | Đầu vào | Đầu ra | Dùng cho |
| --- | --- | --- | --- |
| Đếm use case và transaction trong SRS | Report 3 bản Final | Danh sách use case, số transaction mỗi cái | **B2** |
| Tìm code cho từng use case | Sổ use case + code tại commit niêm phong | Mỗi use case: Found / NotFound + vị trí file | **B1** |
| SRS khớp sản phẩm | Report 3 + danh sách màn hình, endpoint trong code | Chỗ SRS mô tả mà code không có, và ngược lại | **TC3** |
| SDD khớp code | Report 4 + tên class, bảng, migration trong code | Chỗ lệch giữa thiết kế và hiện thực | **TC4** |
| Test report có thật không | Report 5 + Test Report | Cờ khi toàn bộ pass, không có defect, ngày chạy dồn một lúc | **TC5** |
| Ngôn ngữ báo cáo | Report 1–6 | Có đoạn tiếng Việt lẫn vào không | **C1b** |

Mỗi kết quả AI **bắt buộc** có: giá trị, **độ tự tin (0–1)**, **lý do**, và **≥ 1 vị trí minh chứng** (file và dòng, hoặc mục trong tài liệu). Luôn gắn nhãn **"AI-generated"** (`NFR-15`).

**Thực hành để AI đáng tin hơn.** Đừng đưa nguyên repository cho AI. Trước tiên dùng code thường trích ra danh sách route, endpoint, màn hình, tên entity; **sau đó** mới đưa danh sách gọn này kèm tài liệu cho AI đối chiếu. Rẻ hơn, nhanh hơn, và **giảm việc AI bịa vị trí code**.

**Những gì AI không làm:**

| AI không làm | Căn cứ |
| --- | --- |
| **Không chấm nhận định `Scope = Individual`** | `BR-22` — AI đọc sản phẩm, không biết **ai hiểu gì** |
| **Không quyết định kết luận** | `BR-08`; [v1.3 §11.2]: *"người dùng… có thể sửa hoặc duyệt lại trước khi kết quả được ghi nhận chính thức"* |
| **Không kiểm sơ đồ UML nhúng trong tài liệu** | Không đủ tin cậy để cam kết — quyết định của nhóm |

---

## 7. Ma trận: mỗi nhận định lấy bằng chứng từ đâu

| Nhận định | Internal | External | Analytics / quy tắc hệ thống | AI | Số trụ |
| --- | --- | --- | --- | --- | --- |
| **A1** (từng người) | ✔ bảng đóng góp đã xác nhận | ✔ giải thích code của mình | ✔ `owned_path_commit_share` | — | 3 |
| **A2** | — | ✔ ≥ 1 workflow demo đạt | — | — | 1 |
| **A3** (từng người) | ✔ điểm OGA thấp nhất | — | — | — | 1 |
| **B1** | ✔ đã xác nhận Completed / đăng ký ở Report 3 | ✔ demo đạt / đăng ký | — | ✔ AI tìm thấy code / đăng ký | 3 |
| **B2** | ✔ Completed có 3–7 transaction | ✔ demo đạt có 3–7 transaction, **trừ use case bị kiểm transaction không đạt** | — | ✔ AI đếm | 3 |
| **B3**, **B4** | — | ✔ số lỗi `LogicError` · `ShowStopper` | — | — | 1 |
| **B5** | ✔ OGA hiện tại **cao nhất** trong nhóm | — | — | — | 1 |
| **C1a** | — | ✔ kiểm hồ sơ | ✔ quy tắc: có đủ tag `Report1`…`Report6` | — | 2 |
| **C1b** | — | ✔ kiểm ngôn ngữ | — | ✔ báo cáo bằng tiếng Anh | 2 |
| **C2** | — | ✔ cài trên máy sạch | — | — | 1 |
| **C3** | — | ✔ | ✔ quy tắc: có tag `Slide` và `DemoScript` | — | 2 |
| **C4** | ✔ bảng đóng góp đã xác nhận | — | ✔ chênh lệch lớn nhất giữa tỉ lệ khai và `commit_share` ≤ ngưỡng | — | 2 |
| **C5** | — | ✔ mọi thành viên có mặt hoặc có lý do vắng | — | — | 1 |
| **S1**, **S2** (từng người) | ✔ OGA hiện tại · tỉ lệ dự họp | — | — | — | 1 |
| **TC1, TC6, TC7, TC8, TC9** | ✔ GVHD | ✔ hội đồng | — | — | 2 |
| **TC2** | ✔ | ✔ | ✔ độ đều của commit | — | 3 |
| **TC3, TC4, TC5** | ✔ | ✔ | — | ✔ | 3 |

**25 nhận định · 16 được triangulation (≥ 2 trụ) · 11 có trụ Industry · 9 một nguồn.**

### 7.1 Vì sao 9 nhận định chỉ một nguồn

Đó là các **sự kiện quan sát trực tiếp** (số lỗi khi demo, điểm danh, cài máy sạch, demo được hay không) hoặc **số liệu chính thức** (OGA). **Không có nguồn thứ hai nào có ý nghĩa để đối chiếu** — ép thêm nguồn chỉ làm **giả triangulation**.

Hệ thống ghi rõ trạng thái `SingleSource` để không ai nhầm là đã được kiểm chứng chéo. Đây là lựa chọn thiết kế trung thực, và nên nói thẳng khi bảo vệ.

### 7.2 Quan sát nào ghi tay, quan sát nào dẫn xuất

Người dùng **không nhập trực tiếp** vào `ClaimObservations` cho phần lớn nhận định. Họ nhập ở bảng tự nhiên với nghiệp vụ, hệ thống tự dẫn xuất (`FR-TRI-01`):

| Người dùng nhập ở | Hệ thống dẫn xuất ra |
| --- | --- |
| `UseCases` (nhóm khai trạng thái, hội đồng ghi demo, AI ghi có code) | **B1, B2** cho cả ba trụ |
| `DemoIssues` | **B3, B4** |
| `OgaScores` + `OgaComponents` | **A3, B5, S1** |
| `AttendanceRecords` | **C5** |
| `ContributionDeclarations` + dữ liệu GitHub | **A1** (phần Analytics), **C4** |
| `MetricValues` | **TC2** |
| `AiClaimResults` | **TC3, TC4, TC5, C1b, B1, B2** |
| `SubmissionArtifacts` (tag của tài liệu đã niêm phong) | **C1a, C3** — quy tắc hệ thống, thuộc trụ Industry nhưng **không dùng GitHub** |

**Nhờ vậy không con số nào phải nhập hai lần**, và sửa dữ liệu gốc thì kết quả tự tính lại.

Các quan sát **ghi tay trực tiếp**: đánh giá theo mức TC1–TC9 của GVHD và hội đồng; A1 phía hội đồng; C1a, C1b, C2, C3 phía hội đồng; và **S2 (tỉ lệ dự họp do GVHD nhập)**.

> **Lưu ý dễ sai:** S2 **không** lấy từ `AttendanceRecords`. Bảng đó là điểm danh **trong buổi review**, dùng cho C5. Tỉ lệ dự họp với GVHD là dữ liệu khác, GVHD nhập tay.

**B5 được mô hình hoá khéo.** Điều kiện "không phải **cả nhóm** có OGA < 5" được cấu hình thành **`OGA hiện tại cao nhất trong nhóm ≥ 5`**. Chỉ cần một thành viên đạt 5 là nhóm qua B5. Cách này biến một mệnh đề phủ định về cả nhóm thành một phép so sánh số đơn giản, dùng chung được thuật toán TRI-2.

---

## 8. Thuật toán TRI-2

### 8.1 Thang số chung

Mọi giá trị đưa về **một thang duy nhất**, lưu ở `ClaimObservations.Value` kiểu `decimal(18,4)`:

| Kiểu | Quy đổi |
| --- | --- |
| **Level** | Đạt = **2** · Cần sửa = **1** · Không đạt = **0** |
| **YesNo** | Có = **1** · Không = **0** |
| **Number** | Giữ nguyên (tỉ lệ, số đếm) |

Nhờ thang chung này, **một thuật toán xử lý mọi loại nhận định**.

### 8.2 Thuật toán

Với mỗi nhận định *c*, nhóm *t*, mốc *r* (và sinh viên *s* khi nhận định là `Individual`):

```
values   = { v_k : k là nguồn đã cấu hình của c, trạng thái quan sát ∈ {Confirmed, Recorded} }
           (giá trị Internal đang Declared mà chưa Confirmed thì KHÔNG tính)
missing  = các nguồn bắt buộc của c chưa có giá trị

nếu missing ≠ ∅                     → Status = Pending
ngược lại nếu |values| = 1          → Status = SingleSource
ngược lại spread = max(values) − min(values)
     Status = Consistent  nếu spread ≤ Tolerance_c
              Conflict    nếu ngược lại

FinalValue = External, nếu không có thì Internal, nếu không có thì Industry   (Consistent, SingleSource)
           = giá trị hội đồng chốt                                            (Resolved)

Verdict    = Level:        2 → Pass · 1 → NeedsRevision · 0 → Fail
             YesNo/Number: FinalValue (Comparator) Threshold → Met, ngược lại NotMet

Ceiling    = CeilingOnNotMet | CeilingOnNeedsRevision | CeilingOnFail theo Verdict

SuggestedOutcome(t, r)    = mức trần xấu nhất trong các nhận định của t ở r có ConsequenceScope = Team,
                            mặc định Pass
SuggestedOutcome(t, r, s) = xấu hơn giữa SuggestedOutcome(t, r) và các mức trần của nhận định
                            ConsequenceScope = Student của s
```

### 8.3 Năm trạng thái của `ClaimResults.Status`

| Trạng thái | Ý nghĩa |
| --- | --- |
| `Pending` | Còn thiếu nguồn bắt buộc |
| `SingleSource` | Nhận định chỉ có một nguồn **theo định nghĩa** — không phải lỗi, nhưng không được coi là đã kiểm chứng chéo |
| `Consistent` | Các nguồn lệch nhau **trong** dung sai |
| `Conflict` | Các nguồn lệch **quá** dung sai — cần hội đồng xem |
| `Resolved` | Hội đồng đã chốt giá trị cuối kèm ghi chú |

Một quan sát mới sau khi đã `Resolved` mà vẫn lệch thì **mở lại thành `Conflict`**. Ở Hội đồng 1.1, **không gửi duyệt quyết định khi còn `Conflict` hoặc `Pending` trên nhận định bắt buộc** (`BR-32`).

### 8.4 Ví dụ

**B1** (Number, `Gte` 0.75, `Tolerance` 0.05) cho một nhóm có 30 use case đăng ký ở Report 3:

| Nguồn | Giá trị |
| --- | --- |
| Internal — nhóm khai 24/30, GVHD đã xác nhận | 0.80 |
| External — demo đạt 21/30 | 0.70 |
| Industry — AI tìm thấy code 22/30 | 0.73 |

`spread` = 0.80 − 0.70 = **0.10 > 0.05** → **`Conflict`**.

Hội đồng kiểm ba use case bị lệch, quyết định thêm một cái được tính sau khi chạy lại, chốt `FinalValue` = **0.73** kèm ghi chú → `Resolved`. Verdict **NotMet** (0.73 < 0.75) → mức trần **RetakeDefense2** → kết luận gợi ý tốt nhất chỉ còn RetakeDefense2.

### 8.5 Bốn điểm cần nhớ

1. Kết quả của nhận định là **trạng thái đồng thuận + phán định**, **không phải điểm trộn**. Không bao giờ cộng gộp ba trụ thành một con số.
2. Thang số chung cho phép **một thuật toán** xử lý mọi loại nhận định.
3. **Ghi nhận trước – xem minh chứng sau**: hội đồng khoá đánh giá rồi mới thấy kết quả công cụ, để trụ External không bị neo theo AI. Sửa sau đó thì **giá trị ban đầu vẫn giữ** ở `ClaimObservations.InitialValue`.
4. Sửa nhận định, ngưỡng hay mức trần cho kỳ sau: **sửa cấu hình khung đánh giá, không sửa code** (`NFR-21`).

---

## 9. Một buổi 1.1 từ đầu tới cuối

```mermaid
flowchart TD
    W[Tuần 13: cảnh báo sớm gửi GVHD và nhóm<br/>ví dụ commit của một thành viên dồn vào 2 tuần cuối] --> P[Trước buổi: GVHD xác nhận sổ use case,<br/>bảng đóng góp, nhập OGA, đánh giá TC1–TC9;<br/>hệ thống cảnh báo điều kiện cá nhân]
    P --> L[00:00 ngày review: niêm phong bộ minh chứng,<br/>lấy commit HEAD, chụp snapshot Analytics]
    L --> D[Sinh hồ sơ minh chứng cho hội đồng<br/>phần Analytics và AI tạm ẩn]
    D --> A[Phản biện chạy AI trên bộ đã niêm phong]
    A --> S[Lượt review: điểm danh, trình bày,<br/>ghi SHA bản demo, demo, ghi kết quả, ghi lỗi, hỏi đáp]
    S --> K[Hội đồng ghi đánh giá của mình rồi khoá]
    K --> R[Mở minh chứng Analytics và AI;<br/>hệ thống tính nhất quán / xung đột]
    R --> C[Hội đồng xử lý xung đột kèm ghi chú]
    C --> O[Hệ thống tính kết luận gợi ý<br/>cho nhóm và từng sinh viên]
    O --> F[Hội đồng chọn kết luận, ký đủ, công bố trong 48 giờ]
```

### 9.1 Ví dụ nhóm G

Nhóm G: 5 thành viên, 30 use case đăng ký ở Report 3.

| Nhận định | Internal | External | Industry | Trạng thái | Hội đồng xử lý |
| --- | --- | --- | --- | --- | --- |
| **B1** | 24/30 = 0.80 | 21/30 = 0.70 | AI: 22/30 = 0.73 | `Conflict` (lệch 0.10 > 0.05) | Kiểm 3 use case lệch, chốt **0.73** → **NotMet** |
| **B2** | 22 use case | 21 (demo đạt) | AI: 18 | `Conflict` | AI gắn cờ 4 use case chỉ có 2 transaction. Phản biện kiểm **2 trong 4**, xác nhận đúng. Theo `BR-41` chỉ mục đã xác minh làm đổi giá trị External: **21 − 2 = 19**. Hai mục chưa xác minh không làm đổi phán định (tính thêm cũng chỉ còn 17) → **19 < 20, không đạt** |
| **A1 — Lan** | Khai phụ trách module Import | Giải thích được code | 12% commit trong `backend/src/Import/**` là của Lan | `Conflict` | Hỏi thêm: Lan pair-programming với Minh, có biên bản họp; chốt **Đạt** kèm ghi chú |
| **TC2** | Đạt | Đạt | 72% commit dồn 3 tuần cuối → Không đạt | `Conflict` | Hội đồng xem timeline, đồng ý **Cần sửa** |
| **TC3** | Đạt | Đạt (ban đầu) | AI: 5 màn hình trong SRS không có trong code | `Conflict` | Hội đồng kiểm, thấy **3 màn hình thật sự thiếu**; **sửa đánh giá thành Cần sửa** (giá trị ban đầu `Đạt` vẫn lưu ở `InitialValue`) |
| **S1 — Hùng** | OGA hiện tại 4.6 | — | — | `SingleSource` | Đã được cảnh báo từ khi GVHD nhập OGA; Hùng **vẫn dự 1.1**; không đạt → riêng Hùng `Redo`, mã lý do `S1` |

**Kết luận gợi ý:**

| Nhận định không đạt | Mức trần |
| --- | --- |
| B1 NotMet | RetakeDefense2 |
| B2 NotMet | RetakeDefense2 |
| TC3 (trọng yếu) Cần sửa | RetakeDefense2 |
| TC2 Cần sửa | PassWithRevisions |

→ **Nhóm: `RetakeDefense2`** (mức xấu nhất). **Hùng: `Redo`** (S1, riêng cá nhân).

Hội đồng **không được** chọn `Pass` hay `PassWithRevisions` cho nhóm G — backend từ chối. Hội đồng soạn bảng yêu cầu chỉnh sửa, cả ba thành viên ký, công bố trong 48 giờ.

### 9.2 Giá trị TriAssess tạo ra trong ví dụ này

Không có TriAssess, rất có thể hội đồng đã **không phát hiện** hai thứ:

- **4 use case chỉ có 2 transaction** — [1.1 §2.2] chỉ yêu cầu *"kiểm tra ngẫu nhiên 3 use case"*, nên xác suất bỏ sót cao.
- **3 màn hình thiếu trong SRS** — không ai đọc hết 30 use case trong 45 phút.

Và đây đúng là **hai lỗi [1.1 §VII] liệt kê là nhóm hay vướng nhất**: *"Kê nhiều use case nhỏ (1–2 transaction) để đủ số lượng"* và *"Tài liệu SRS, SDD mô tả một hệ thống khác với sản phẩm thật"*.

---

## 10. Vì sao thiết kế này đạt chuẩn — bảng đối chiếu để bảo vệ

| Yêu cầu của văn bản | TriAssess đáp ứng bằng |
| --- | --- |
| *"Hội đồng không có quyền châm chước"* [1.1 §II] | Mức trần theo từng nhận định; kết luận **không được tốt hơn gợi ý** (`BR-28`), chặn ở backend |
| *"Luôn chọn mức thấp nhất"* [1.1 §1.2] | Kết luận gợi ý = **mức trần xấu nhất** |
| Điều kiện cá nhân vs cả nhóm [SY] | `ClaimDefinitions.ConsequenceScope` = Team / Student (`BR-35`) |
| OGA từng phần ≥ 2, OGA < 5 [SY] | `OgaComponents` với trọng số syllabus; nhận định A3, S1, B5 |
| Dự ≥ 80% buổi họp [SY] | Nhận định S2, GVHD nhập qua `FR-OBS-01` |
| *"Chức năng chỉ tính là hoàn thành khi demo được"* [1.1 §5.2] | **Giá trị External được ưu tiên** (`BR-33`) |
| *"Demo trên chính bản build đã nộp"* [1.1 §5.2] | Commit lấy tại `LockAt` cho mọi nhóm; ghi và so `ReviewSessions.DemoBuildSha` (`BR-18`, `BR-42`) |
| *"Hội đồng 1.1 đối chiếu chính xác theo chuỗi"* tính năng → use case → thiết kế → test → demo [v1.3 §01] | Chuỗi truy vết `RegisteredFeatures` → `UseCases` → `DemoWorkflows` → `DemoResult` (`FR-REG-10`) |
| Phiếu đăng ký baseline là căn cứ đối chiếu [v1.3 §02] | `RegistrationFormVersions.Status = Baseline`, bất biến sau tuần 6 (`BR-25`) |
| Bảng đối chiếu use case, bảng đóng góp [1.1 Phụ lục B, C] | **Sinh tự động** vào hồ sơ minh chứng (`FR-OBS-08`) |
| Bảng yêu cầu chỉnh sửa trong 48 giờ; phản biện xác nhận; quá hạn thành Không đạt [1.1 §VIII] | `BR-29`, `BR-30`, job theo dõi (`FR-TRI-10`) |
| AI: có thước đo chất lượng, test khi AI sai/chậm/lỗi, con người duyệt lại, gắn nhãn, log [v1.3 §11.2] | `NFR-22`…`NFR-27`; phát hiện AI được xác nhận/bác bỏ để **đo độ chính xác** |
| *"Thực thể có trường trạng thái ↔ có State Machine Diagram; giá trị trạng thái trùng nhau"* [v1.3 §10] | Giá trị `Status` trong database **trùng đúng** tên trạng thái trong state machine |

---

## 11. Giới hạn cần nói thẳng khi bảo vệ

[1.1 §5.1] ghi slide 11 là *"Hạn chế và hướng phát triển: tự nêu hạn chế trước khi hội đồng chỉ ra. Điều này được đánh giá cao ở TC9."*

| Giới hạn | Nói thế nào |
| --- | --- |
| **AI có thể sai** | Vì vậy AI **không bao giờ tự quyết**; mọi xung đột đều qua con người. Độ chính xác của AI được **đo trong pilot** (`NFR-22`: ≥ 0.70), không phải khẳng định suông |
| **Analytics đo hành vi trên GitHub, không đo năng lực** | Nó là **bằng chứng hỗ trợ** cho A1, C4, TC2, không phải kết luận |
| **Chất lượng triangulation phụ thuộc dữ liệu đầu vào** | Nếu sinh viên không khai `GitHubUsername` hoặc `OwnedPaths`, trụ Analytics ở trạng thái `Unavailable` cho các nhận định đó |
| **Ngưỡng dung sai là giá trị khởi đầu** | Ví dụ 0.05 cho B1 — pilot sẽ cho số liệu để điều chỉnh |
| **9/25 nhận định chỉ một nguồn** | Không ép thêm nguồn để làm đẹp con số; trạng thái `SingleSource` nói rõ điều đó |
| **Cách hiểu "tiêu chí trọng yếu → RetakeDefense2"** | Là **suy luận của nhóm**, không phải câu chữ [1.1]. Chuẩn bị giải thích |
| **Mức trần của nhóm A chưa chốt dứt điểm** | Xem §12. Nếu hội đồng hỏi, nói thẳng là đã phát hiện và đang chốt với GVHD |
| **Hệ thống dừng ở Hội đồng 1.1** | Hội đồng 1.2 và Hội đồng 2 **ngoài phạm vi** — nói thẳng, đừng để hội đồng tự phát hiện |

---

## 12. Ba câu phải chốt với GVHD

Syllabus và hướng dẫn 1.1 xếp cùng một điều kiện vào hai mức kết luận khác nhau. Syllabus là nguồn cao hơn, nhưng đổi theo syllabus sẽ **làm nhẹ** kết luận cho nhiều nhóm — không được tự ý đổi.

| # | Điều kiện | Syllabus nói | [1.1] nói | Đang seed |
| --- | --- | --- | --- | --- |
| 1 | **A1** không chứng minh được quyền tác giả | *"Cannot Prove Project Ownership"* nằm trong danh sách **"must wait until the second round of thesis defense"** → **RetakeDefense2** | Nhóm điều kiện *"khiến nhóm phải làm lại đồ án"* → **Redo** | **Redo** |
| 2 | **A2** không demo được use case nào | *"The student cannot demonstrate any function or use case"* nằm ở mục **"Failure After Thesis Defense"** — điều kiện đánh trượt **sau** buổi bảo vệ chính thức | Điều kiện trước buổi → **Redo** | **Redo** |
| 3 | Định nghĩa **Redo** | *"must re-do the capstone project if the above cases occur **with the assessments for the second thesis defense**, or if there is one OGA with a grade less than 2/10"* → ở lần bảo vệ **đầu tiên**, chỉ **A3** dẫn thẳng tới Redo | A1, A2, A3 cùng → Redo | A1, A2, A3 → Redo |

**Gốc của cả ba:** hướng dẫn 1.1 ghi căn cứ là **Syllabus SWP490 ID 4901, QĐ 1341 ngày 22/11/2021**; syllabus hành dụng là **SEP490 ID 14085, QĐ 377 ngày 04/09/2026**. Hai văn bản cách nhau 5 năm. **Câu hỏi thứ tư, và là câu quan trọng nhất: hướng dẫn 1.1 đã được cập nhật theo SEP490 chưa?**

**Lập luận giữ nguyên nếu GVHD chọn [1.1]:** hướng dẫn 1.1 là bản cụ thể hoá cho **buổi 1.1**, trong khi syllabus mô tả quy trình bảo vệ chính thức; hướng dẫn chuyên biệt hơn cho đúng mốc này. Điểm yếu của lập luận: nó dựa trên một văn bản căn cứ cũ hơn 5 năm.

**Nếu theo syllabus:** `CeilingOnNotMet` của A1 và A2 đổi từ `Redo` sang `RetakeDefense2`; chỉ A3 giữ `Redo`.

---

## 13. Việc chuẩn bị còn lại

| # | Việc |
| --- | --- |
| 1 | Chốt ba câu ở §12 với GVHD **trước khi seed khung đánh giá vào database** |
| 2 | Chốt **ngưỡng quy đổi số → mức** cho TC2 và các metric Industry khác, đưa vào seed `ClaimSources` |
| 3 | Chốt **dung sai** của từng nhận định Number (B1, B2, C4) — hiện 0.05 là giá trị khởi đầu |
| 4 | Soạn nội dung **thông báo xử lý dữ liệu** và nhờ GVHD xem trước pilot (`BR-38`, `NFR-26`, `FR-USR-05`) |
| 5 | Ghi rõ trong SRS rằng cách hiểu *"trọng yếu không Đạt → RetakeDefense2"* là suy luận của nhóm, kèm lập luận |
