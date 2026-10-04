# TriAssess — Review 1 và Review 2

| | |
| --- | --- |
| Mã đề tài | FA26SE121 |
| Tài liệu | 7/7 — Review 1 & Review 2: bộ nhận định, ba trụ, biên bản |
| Phiên bản | 1.1 · 2026-10-04 |
| Phạm vi | **11 nhận định `ScopeReview`** · **13 nhận định `DesignReview`** · không có mức trần, không có kết luận |

> Tài liệu này lấp lỗ hổng mà `triassess-database-design.md` §5 và §14 nêu ra: `FR-FWK-06` yêu cầu
> seed **ba** khung đánh giá, nhưng chỉ khung `SE-COMMITTEE-1.1` được viết ra. Khung Review 1 và
> Review 2 từng nằm ở Appendix D của SRS đã bỏ và không được chép sang bộ tài liệu mới.
>
> Hệ quả trước khi có file này: `AssessmentRounds.FrameworkId` là `NOT NULL` và *(app)* phải trỏ
> khung đã `Published` **cùng `MilestoneType`**, nên **không cấu hình được mốc Review 1** —
> `FR-ACD-08` không cho mốc rời `Draft`. Đó là thứ chặn sớm nhất trong giai đoạn 1 của
> `triassess-functional-requirements.md` §6 (tuần 4–5).

**Ký hiệu nguồn:** **[v1.3]** Hướng dẫn chuẩn bị Review & Hội đồng v1.3 của GVHD · **[SY]** Syllabus SEP490 ID 14085 · **[N]** Nhóm quyết định.

---

## 0. Cảnh báo về căn cứ — đọc trước khi seed

Khung Hội đồng 1.1 dựa trên **hai văn bản có hiệu lực**: syllabus SEP490 và hướng dẫn chuẩn bị bảo vệ 1.1. Khung Review 1 và Review 2 **không có nguồn tương đương**.

Trang 1 của [v1.3] ghi nguyên văn:

> *"Đây là tài liệu tham khảo do giảng viên hướng dẫn biên soạn… **không phải văn bản quy định chính thức** của Nhà trường hay Khoa KTPM… Các gợi ý về số lượng slide, thời lượng trình bày, cách tổ chức hồ sơ… **mang tính khuyến nghị, không phải tiêu chí chấm điểm**. Tiêu chí đánh giá chính thức nằm trong Syllabus (Assessment Matrix)."*

Vì vậy:

| | Khung 1.1 | Khung Review 1 / Review 2 |
| --- | --- | --- |
| Nguồn | [SY] + hướng dẫn 1.1 | **[v1.3] (tài liệu tham khảo) + [N]** |
| Mức trần | Có, ba cột `Ceiling*` | **Không — cả ba cột NULL** |
| Kết luận | Bốn giá trị, có hiệu lực | **Không có** (`BR-27`) |
| Rủi ro khi seed sai ngưỡng | Sinh viên chịu hậu quả thật | **Không ai chịu hậu quả** — chỉ là góp ý trong biên bản |

Cột cuối là lý do có thể seed hai khung này **trước khi** GVHD duyệt từng nhận định, trong khi khung 1.1 phải chốt §12 của `triassess-committee-1-1.md` trước. Nhưng vẫn phải nói rõ với GVHD rằng bộ nhận định là **đề xuất của nhóm đọc từ [v1.3]**, không phải tiêu chí trường ban hành.

---

## 1. Hai mốc này làm gì

[v1.3 §01] đặt mục tiêu khác hẳn Hội đồng 1.1:

| Mốc | `MilestoneType` | Mục tiêu theo [v1.3 §01] | Đầu ra trong TriAssess |
| --- | --- | --- | --- |
| Review 1 · tuần 4–5 | `ScopeReview` | *"giúp nhóm xác định được phạm vi đề tài phù hợp với số lượng thành viên và mục tiêu đề tài"* | Biên bản + mục cần xử lý |
| Review 2 · tuần 8–9 | `DesignReview` | *"đánh giá, cho ý kiến chuyên môn và đưa ra khuyến nghị điều chỉnh"* đối với SDD | Biên bản + mục cần xử lý + chốt danh sách demo workflow |
| Hội đồng 1.1 · tuần 14 | `EligibilityCommittee` | Xét điều kiện được bảo vệ | Một trong bốn kết luận, có hiệu lực |

Hai mốc đầu là **góp ý chuyên môn**, không phải cổng xét điều kiện. `BR-27` nói đúng điều đó, và `FR-TRI-06` quy định bản ghi `MilestoneDecisions` vẫn được tạo nhưng `SuggestedOutcome`, `Outcome`, `OutcomeNote`, `RevisionDueAt` để trống và **không sinh `DecisionStudentOutcomes`**.

**Vậy nhận định ở đây dùng để làm gì?** Ba việc:

1. **Cấu trúc hoá biên bản.** Thay vì một ô text tự do, hội đồng ghi phán định theo từng mục [v1.3] liệt kê — nên biên bản Review 1 của mọi nhóm so sánh được với nhau.
2. **Sinh mục cần xử lý có địa chỉ.** `ActionItems.ClaimDefinitionId` trỏ về nhận định gây ra nó. Đây là thứ cho phép `RegistrationFormChanges.ReasonActionItemId` trả lời câu *"góp ý nào dẫn đến thay đổi nào"* — đúng lỗi mà [v1.3 §02] liệt kê là hay gặp nhất.
3. **Cảnh báo sớm.** Một nhận định Review 2 không đạt là tín hiệu cho nhận định tương ứng ở 1.1 (xem §6).

---

## 2. Khung `SE-REVIEW-1` v1 — 11 nhận định

`MilestoneType = ScopeReview` · `SourceDocument = "Hướng dẫn Review & Hội đồng v1.3 §02, §03, §13 (tài liệu tham khảo của GVHD)"`

Nguồn: [v1.3 §03] (nội dung và cấu trúc slide), [v1.3 §13] (checklist "Trước Review 1" — 8 mục), [v1.3 §02] (phiếu đăng ký v1.1).

| Mã | Nhận định | ValueType · Scope | Nguồn | Căn cứ |
| --- | --- | --- | --- | --- |
| **R1-01** | Slide tổng quan có đủ bốn phần: Context, Problems, Functional Requirements, Non-Functional Requirements | YesNo · Team | Internal (GVHD) · External | [v1.3 §03] yêu cầu theo thông báo Khoa KTPM |
| **R1-02** | Danh sách tính năng **có mã** (`FR-01…`) và **phân loại** Must / Should / Nice | YesNo · Team | External | [v1.3 §03] slide 8–10 |
| **R1-03** | Có mục **Out of scope** liệt kê rõ những gì không làm | YesNo · Team | Internal · External | [v1.3 §03]: *"phần quan trọng nhất để chốt phạm vi"* |
| **R1-04** | Yêu cầu phi chức năng viết ở dạng **ngưỡng đo được** | Level · Team | Internal · External | [v1.3 §03]: *"'Danh sách 1.000 tài liệu tải xong dưới 2 giây ở môi trường staging', không viết 'hệ thống phải nhanh'"* |
| **R1-05** | Mỗi tính năng gắn được với **một actor và một giá trị**, viết theo hành vi của actor | Level · Team | Internal · External | [v1.3 §03]: *"tính năng không gắn được với actor nào thường là tính năng thừa"* |
| **R1-06** | Có khảo sát **2–3 hệ thống hiện có** và chỉ ra khoảng trống đề tài nhắm tới | Level · Team | External | [v1.3 §03] slide 6; lỗi hay gặp: *"chưa khảo sát hệ thống hiện có"* |
| **R1-07** | Ước lượng khối lượng theo tính năng, **đối chiếu số thành viên × số tuần còn lại** | Level · Team | Internal · External | [v1.3 §03]: *"căn cứ chính khi hội đồng đề nghị cắt bớt scope"* |
| **R1-08** | **Phạm vi đề tài phù hợp với 4–5 thành viên** | Level · Team | Internal · External | [v1.3 §01] mục tiêu của Review 1; [SY] *"Team size: 4–5 members"*. **Nhận định trung tâm của mốc này** |
| **R1-09** | Report 1 và Report 2 nộp theo template của Nhà trường | YesNo · Team | External · **Industry** (quy tắc hệ thống: có tag `Report1` và `Report2` trong bộ đã niêm phong) | [v1.3 §03], [v1.3 §13] |
| **R1-10** | Phiếu đăng ký **v1.1** có Record of Changes theo quy ước A/M/D và **GVHD đã xem** | YesNo · Team | Internal (dẫn xuất từ `RegistrationFormVersions`) · External | [v1.3 §02], [v1.3 §13] |
| **R1-11** | **Mọi thành viên nắm được nội dung slide** — trả lời được phần mình phụ trách | Level · **Individual** | External | [v1.3 §13]; là bản sớm của TC9 và A1 ở 1.1 |

**Về R1-11.** Đây là nhận định `Individual` duy nhất của hai khung. Nó sinh `ClaimResults` theo từng sinh viên và hiện trong ma trận triangulation, nhưng **không sinh `DecisionStudentOutcomes`** (`BR-27`) và không có mức trần — nên không có hệ quả nào với sinh viên ở tuần 4. Giá trị của nó là **cảnh báo sớm**: một sinh viên không giải thích được phần mình ở Review 1 là tín hiệu cho A1 và TC9 ở tuần 14. `BR-22` được thoả vì nhận định này không có nguồn Industry AI.

**Không có trụ Analytics ở Review 1.** Tuần 4–5 nhiều nhóm chưa đăng ký repository và chưa khai `GitHubUsername`. [v1.3 §03] cũng không yêu cầu bằng chứng repository ở mốc này. Đây là lý do module ANL **không bị kéo lên giai đoạn 1** (`FR` §6 giữ nguyên).

---

## 3. Khung `SE-REVIEW-2` v1 — 13 nhận định

`MilestoneType = DesignReview` · `SourceDocument = "Hướng dẫn Review & Hội đồng v1.3 §04, §08, §10, §13 (tài liệu tham khảo của GVHD)"`

Nguồn: [v1.3 §04] (bốn phần hồ sơ: Document · Product/Tech · Team Contribution · Demo Workflows), [v1.3 §08] (danh mục sơ đồ UML bắt buộc), [v1.3 §10] (quy tắc nhất quán giữa các sơ đồ), [v1.3 §13] (checklist "Trước Review 2" — 13 mục).

| Mã | Nhận định | ValueType · Scope | Nguồn | Căn cứ |
| --- | --- | --- | --- | --- |
| **R2-01** | Phiếu đăng ký đã được đánh dấu **baseline trước `Terms.BaselineDeadline`** | YesNo · Team | Internal (dẫn xuất từ `RegistrationFormVersions.Status = 'Baseline'`) · External | [v1.3 §02]: chốt chậm nhất cuối tuần 6; `BR-25` |
| **R2-02** | Report 1–4 đã cập nhật theo biên bản góp ý Review 1 | Level · Team | Internal · External · **Industry** (quy tắc hệ thống: có tag `Report1`…`Report4`) | [v1.3 §4.1], [v1.3 §13] |
| **R2-03** | **Component Diagram** kiến trúc tổng thể: sub-system, hệ thống ngoài, interface, giao thức — **mỗi khối có giải thích** | Level · Team | Internal · External | [v1.3 §4.1], [v1.3 §08] (bắt buộc trong Report 4 mục 1.1) |
| **R2-04** | **ERD đủ ba mức** Conceptual – Logical – Physical, đúng ranh giới từng mức; quan hệ n–n đã phân rã ở mức Logical | Level · Team | Internal · External | [v1.3 §4.1] bảng ba mức; lỗi hay gặp: *"vẽ thẳng sơ đồ bảng của cơ sở dữ liệu rồi gọi đó là ERD mức logic"* |
| **R2-05** | **Bảng đóng góp Week 1–8 khớp bằng chứng**: chênh lệch lớn nhất giữa tỉ lệ khai và tỉ lệ commit ≤ ngưỡng | Number · Team | Internal (bảng đóng góp) · **Industry** (`commit_share`, **không bắt buộc**) | [v1.3 §4.3]: *"Số giờ phải khớp với bằng chứng: commit log, issue/task…"* |
| **R2-06** | **State Machine Diagram cho mọi main entity có trường trạng thái**, và giá trị trạng thái trùng đúng giá trị lưu trong CSDL | Level · Team | Internal · External | [v1.3 §4.1], [v1.3 §10] |
| **R2-07** | **Activity Diagram có swimlane** cho mọi luồng nghiệp vụ chính, mô tả đến mức nghiệp vụ chứ không mức lập trình | Level · Team | Internal · External | [v1.3 §4.1]; lỗi hay gặp: *"activity diagram vẽ như flowchart lập trình, không có swimlane"* |
| **R2-08** | Có đủ bảng **dịch vụ bên thứ ba · công nghệ và phiên bản · repository và quy ước DevOps · môi trường Dev/Staging/Production** | YesNo · Team | Internal · External | [v1.3 §4.2] |
| **R2-09** | **Danh sách Demo Workflows hợp lệ**: 4–7 workflow, ít nhất một có nhánh ngoại lệ, mọi main actor xuất hiện, tổng thời lượng 12–18 phút | YesNo · Team | Internal (dẫn xuất từ `DemoWorkflows`) · External | [v1.3 §4.4]; `BR-26` |
| **R2-10** | **Mỗi workflow truy vết được**: workflow ↔ Activity Diagram có swimlane ↔ nhóm test case ↔ mục trong User Manual | Level · Team | Internal · External | [v1.3 §4.4]: *"Thiếu mắt xích nào, hội đồng sẽ hỏi ngay ở mắt xích đó"* |
| **R2-11** | **Nhất quán giữa các sơ đồ** theo 8 ràng buộc ở [v1.3 §10] | Level · Team | Internal · External | [v1.3 §10]: *"nội dung hội đồng kiểm tra nhiều nhất, vì nó cho thấy nhóm thực sự thiết kế chứ không vẽ hình đối phó"* |
| **R2-12** | Sơ đồ vẽ **cùng một công cụ**, đúng ký hiệu **UML 2.5.1**, file nguồn lưu trong repository | Level · Team | Internal · External | [v1.3 §09], [v1.3 §13] |
| **R2-13** | Có mục **AI Usage Declaration** trong Report 2 (phần Tools & Infrastructures) | YesNo · Team | Internal · External | [v1.3 §11.1] |

### 3.1 Ba điểm cần nói rõ về R2-05

**Trụ Industry của R2-05 là `IsRequired = 0`.** Nếu nhóm chưa đăng ký repository hoặc chưa khai `GitHubUsername`, quan sát Industry ở trạng thái `Unavailable` và nhận định vẫn tính được từ trụ Internal — đúng cơ chế `BR-34` dùng cho AI. Nghĩa là **Review 2 chạy được mà không cần module ANL**, và khi ANL lên thì nhận định này tự có triangulation thật mà không phải sửa khung.

**Đây là nhận định duy nhất ở hai mốc có bằng chứng Industry từ GitHub**, nên cũng là chỗ duy nhất mà `BR-31` (ghi nhận trước – xem minh chứng sau) có ý nghĩa thật ở Review 2: hội đồng ghi đánh giá của mình về bảng đóng góp **trước**, rồi mới thấy tỉ lệ commit. `ClaimObservations.InitialValue` ghi lại giá trị ban đầu — và đó là **dữ liệu nghiên cứu sớm nhất** mà đề tài thu được, từ tuần 8 chứ không phải tuần 14.

**Ngưỡng chưa chốt.** Dùng chung ngưỡng với C4 của khung 1.1, hiện là giá trị khởi đầu — xem `triassess-committee-1-1.md` §13 mục 3.

### 3.2 R2-11 kiểm 8 ràng buộc nào

Ghi vào `ClaimDefinitions.GuidanceForTeams` để hiện ngay trên màn hình ghi nhận:

1. Mỗi actor trong Use Case Diagram ↔ một role trong bảng Screen Authorization (SRS 3.1.3)
2. Mỗi use case ↔ ít nhất một function mô tả chi tiết trong SRS 3.2
3. Mỗi use case chính ↔ ít nhất một Sequence Diagram trong SDD
4. Mọi lớp trong Sequence Diagram có trong Class Diagram; mọi message là operation của lớp nhận
5. Mỗi thực thể trong ERD logic ↔ bảng trong thiết kế CSDL ↔ mục trong bảng Entities Description
6. Thực thể có trường trạng thái ↔ có State Machine Diagram, giá trị trùng nhau
7. Mỗi workflow trong danh sách Demo ↔ Activity Diagram ↔ nhóm test case ↔ mục User Manual ↔ slide demo
8. Mỗi tính năng bắt buộc ↔ test case trong Report 5 ↔ mục trong user manual

Ràng buộc 6 trùng R2-06 và ràng buộc 7 trùng R2-10 — **có chủ ý**: R2-06 và R2-10 kiểm sự tồn tại, R2-11 kiểm tính nhất quán của toàn bộ tập sơ đồ. Nếu GVHD thấy trùng lặp, bỏ R2-11 và giữ hai cái kia.

---

## 4. Cấu hình `ClaimDefinitions` cho cả hai khung

Những cột dưới đây giống nhau ở **tất cả 24 nhận định** — đây là chỗ hai khung này khác khung 1.1 nhiều nhất.

| Cột | Giá trị | Vì sao |
| --- | --- | --- |
| `CeilingOnNotMet` | **NULL** | `FR-FWK-04`: mức trần chỉ có ở khung `EligibilityCommittee` |
| `CeilingOnNeedsRevision` | **NULL** | như trên |
| `CeilingOnFail` | **NULL** | như trên |
| `IsCritical` | **0** | Cờ trọng yếu chỉ có nghĩa khi có mức trần để nâng lên |
| `ConsequenceScope` | **`Team`** | Cột `NOT NULL`, mặc định `Team`; ở hai mốc này **không có hệ quả nào**, nên giá trị không được dùng tới |
| `Category` | `Condition` cho YesNo/Number · `Criterion` cho Level | Giữ đúng ngữ nghĩa cột; lưu ý `Condition` ở đây **không phải cổng xét điều kiện** vì không có mức trần |
| `Comparator` · `Threshold` | YesNo: `Gte` / `1` — Number: xem bảng | `FR-FWK-04` bắt buộc nhận định Number và YesNo phải có toán tử và ngưỡng mới `Published` được |
| `Tolerance` | **1** cho nhận định Level · 0 cho YesNo · theo C4 cho R2-05 | xem §4.1 |

### 4.1 **(c) Đề xuất:** `Tolerance = 1` cho nhận định Level ở Review 1 và Review 2

Thang Level là Đạt 2 · Cần sửa 1 · Không đạt 0. Với `Tolerance = 0` (mặc định của khung 1.1), GVHD chấm *Đạt* còn hội đồng chấm *Cần sửa* đã thành `Conflict`.

Ở Hội đồng 1.1 điều đó đúng — một mức lệch làm đổi mức trần, nên phải hỏi cho rõ. Ở Review 1/2, lệch một mức giữa người theo nhóm suốt kỳ và người đọc tài liệu lần đầu là **chuyện bình thường**, và `BR-32` nói ở hai mốc này `Conflict` chỉ là cảnh báo. Để `Tolerance = 0` thì gần như mọi nhận định sẽ `Conflict`, cảnh báo mất hết ý nghĩa.

`Tolerance = 1` nghĩa là chỉ **lệch hai mức** (Đạt ↔ Không đạt) mới thành `Conflict` — đúng những chỗ thật sự cần hội đồng hỏi lại.

Đây là đề xuất của nhóm, chưa chốt với GVHD.

---

## 5. `CheckKey` của các nguồn dẫn xuất

`FR-FWK-02` yêu cầu *"`CheckKey` phải tồn tại trong danh mục quy tắc, metric hoặc kiểm tra AI"*. Năm key dưới đây **là key mới**, phải được thêm vào danh mục quy tắc hệ thống cùng lúc với seed hai khung — nếu không, `FR-FWK-04` sẽ từ chối Publish.

| `CheckKey` | Dùng cho | Tính thế nào | Bảng nguồn |
| --- | --- | --- | --- |
| `artifact.tags_present.review1` | R1-09 Industry | Bộ đã niêm phong của mốc có đủ tag `Report1`, `Report2` | `SubmissionArtifacts` |
| `artifact.tags_present.review2` | R2-02 Industry | Có đủ tag `Report1`…`Report4` | `SubmissionArtifacts` |
| `registration.version_reviewed` | R1-10 Internal | Có bản `RegistrationFormVersions` nhãn `1.1` ở trạng thái ≥ `Submitted`, và có ≥ 1 dòng `RegistrationFormChanges` | `RegistrationFormVersions`, `RegistrationFormChanges` |
| `registration.baseline_before_deadline` | R2-01 Internal | Có đúng một bản `Status = 'Baseline'` và `BaselineAt ≤ Terms.BaselineDeadline` | `RegistrationFormVersions`, `Terms` |
| `workflow.registration_valid` | R2-09 Internal | 4 ≤ số workflow ≤ 7 **và** ≥ 1 có `HasExceptionBranch = 1` **và** mọi actor trong `Actors` xuất hiện **và** tổng `DurationMinutes` trong 12–18 | `DemoWorkflows` |

R2-05 Industry dùng metric **đã có sẵn** trong `MetricDefinitions`: `commit_share`. Không cần key mới.

---

## 6. Nhận định Review 2 nào cảnh báo cho nhận định 1.1 nào

Đây là giá trị thật của việc cấu trúc hoá Review 2, và là một luận điểm mạnh khi bảo vệ: hệ thống **nối được ba mốc với nhau**, thay vì ba buổi rời rạc.

| Review 2 không đạt | Cảnh báo cho 1.1 | Vì sao |
| --- | --- | --- |
| R2-04 ERD ba mức | **TC4** SDD khớp mã nguồn | Thiết kế dữ liệu sai từ tuần 8 thì tuần 14 code đã đi theo |
| R2-05 Bảng đóng góp vs commit | **C4**, **A1** | Chính hai nhận định đó, chỉ khác thời điểm |
| R2-06 State machine | **TC4**, và `BR-27`/`BR-40` khi code | [v1.3 §10] ràng buộc 6 |
| R2-09, R2-10 Demo workflow | **A2**, **B1**, **TC7** | Danh sách chốt ở Review 2 là thứ hội đồng 1.1 chấm demo theo (`BR-26`) |
| R2-11 Nhất quán sơ đồ | **TC3** (trọng yếu) | SRS mô tả một hệ thống khác sản phẩm thật là lỗi [1.1 §VII] liệt kê |
| R1-08 Phạm vi vs số thành viên | **B1**, **B2** | Nhận scope quá rộng ở tuần 4 là nguyên nhân gốc của *"hoàn thành < 75%"* |

**(c) Đề xuất, chưa có FR nào phủ:** `FR-ANL-04` (cảnh báo sớm) đọc thêm bảng này để nhắc nhóm trước Hội đồng 1.1. Nếu không làm, bảng vẫn là nội dung tốt cho slide bảo vệ.

---

## 7. Một buổi Review chạy thế nào

Khác Hội đồng 1.1 ở **ba chỗ**, phần còn lại dùng chung màn hình và chung luồng `FR-OBS-10`.

| # | Bước | Khác 1.1 ở đâu |
| --- | --- | --- |
| 1 | **Bất kỳ thành viên hội đồng nào** mở lượt (`Status = InProgress`) | 1.1 **chỉ Chair**. Review 1/2 có 2 người, đều vai `Reviewer`, không có Chủ tịch (`FR-OBS-10`, `triassess-actors.md` §3.3) |
| 2 | Điểm danh (tuỳ chọn) | Không có nhận định C5 ở hai mốc này; `AttendanceRecords` vẫn ghi được |
| 3 | Nhóm trình bày; hội đồng ghi đánh giá External cho từng nhận định | Không ghi `DemoWorkflows.DemoResult` hay `UseCases.DemoResult` — **không demo ở Review 1/2** ([v1.3 §07] bảng phân bổ thời gian: Review 2 *"Demo: Không bắt buộc"*) |
| 4 | **Khoá đánh giá ban đầu** → `JudgmentLockedAt`, chụp `InitialValue`, hiện bằng chứng Industry | Giống 1.1. Ở Review 1 bằng chứng Industry chỉ là quy tắc tag; ở Review 2 có thêm `commit_share` |
| 5 | Xem ma trận, xử lý `Conflict` | **`Conflict` không chặn** việc gửi duyệt quyết định (`BR-32`); hội đồng ghi nhận trong biên bản |
| 6 | Soạn biên bản + mục cần xử lý, **không chọn kết luận** | `SuggestedOutcome`, `Outcome`, `OutcomeNote`, `RevisionDueAt` để trống; không sinh `DecisionStudentOutcomes` (`BR-27`, `FR-TRI-06`) |
| 7 | Cả hai thành viên duyệt → `Approved` → công bố | Giống 1.1 (`BR-09`, `BR-29`) |
| 8 | Đóng lượt (`Completed`) | Giống 1.1 |

**Sau khi công bố quyết định Review 2**, `FR-REG-09` tự chốt danh sách demo workflow (`DemoWorkflows.FrozenAt`) — đây là tác dụng phụ duy nhất có hiệu lực thật của một quyết định Review.

### 7.1 Phán định → mục cần xử lý

Hai mốc này không có mức trần, nên phán định phải dẫn tới **việc phải làm**, nếu không nó chỉ là một ô màu trên màn hình.

**(c) Đề xuất, không phải quy tắc đã chốt:** hệ thống **gợi ý** (không tự tạo) mục cần xử lý theo phán định, hội đồng sửa và xác nhận:

| Phán định | Gợi ý `ActionItems.Priority` |
| --- | --- |
| `NotMet` (YesNo, Number) hoặc `Fail` (Level) | `Mandatory` |
| `NeedsRevision` (Level) | `Recommended` |
| `Met` / `Pass` | không gợi ý |

Mục được tạo mang `ClaimDefinitionId` của nhận định gây ra nó. Ở Review 1, chính các mục này là thứ `RegistrationFormChanges.ReasonActionItemId` trỏ tới khi nhóm tạo phiếu đăng ký v1.2 (`FR-REG-02`, `UC-03`).

Lưu ý: `ActionItems.DueAt` ở Review 1/2 **không mặc định theo `RevisionDueAt`** như ở 1.1, vì cột đó để trống. Hội đồng đặt tay, hoặc để trống và hạn thực tế là hạn chốt baseline cuối tuần 6.

---

## 8. Giới hạn — chuẩn bị câu trả lời

| Giới hạn | Nói thế nào |
| --- | --- |
| **Căn cứ là tài liệu tham khảo, không phải quy định** | Nói thẳng ngay, đừng để hội đồng tự phát hiện. Xem §0. Đổi lại, sai ngưỡng ở đây **không gây hậu quả cho ai** vì không có mức trần |
| **Nhiều nhận định do con người chấm cả hai nguồn** | 18/24 nhận định chỉ có Internal + External; trong đó 15 cái **cả hai nguồn đều ghi tay** (3 cái còn lại — `R1-10`, `R2-01`, `R2-09` — có Internal là nguồn dẫn xuất). Đó là bản chất của việc đánh giá tài liệu thiết kế — không có cách đo tự động nào thay được |
| **Chỉ R2-05 có bằng chứng từ GitHub** | Nên triangulation ở hai mốc này **mỏng hơn hẳn** 1.1. Đừng trình bày như thể ba trụ hoạt động đầy đủ từ tuần 4 |
| **R2-11 chồng lấn R2-06 và R2-10** | Có chủ ý, đã nêu ở §3.2; nếu GVHD muốn gọn thì bỏ R2-11 |
| **Không demo ở Review 1/2** | Nên `BR-33` (use case chỉ tính hoàn thành khi demo đạt) không áp dụng ở hai mốc này |
| **Bộ nhận định do nhóm đọc từ [v1.3] mà ra** | Giống năm quy tắc gộp use case ở `triassess-use-cases.md` §9 — đề xuất của nhóm, chờ GVHD |

---

## 9. Việc phải chốt với GVHD

| # | Việc | Chặn cái gì |
| --- | --- | --- |
| 1 | **Duyệt bộ 11 + 13 nhận định**, hoặc cắt bớt | Chặn seed hai khung, chặn cấu hình mốc Review 1 |
| 2 | `Tolerance = 1` cho nhận định Level ở Review 1/2 (§4.1) | Không chặn seed; đổi sau được vì chỉ là một cột cấu hình |
| 3 | Ngưỡng chênh lệch của **R2-05** — dùng chung với C4 ở khung 1.1 | Chặn `FR-FWK-04` Publish của khung Review 2 (Number phải có `Threshold`) |
| 4 | Có giữ **R2-11** hay bỏ vì trùng R2-06 và R2-10 | Không chặn |
| 5 | Có để hệ thống **gợi ý mục cần xử lý** theo phán định (§7.1) hay hội đồng tự viết | Không chặn seed; ảnh hưởng `FR-TRI-07` |

---

## 10. Lịch sử thay đổi

### 10.2 v1.1 · 2026-10-04

Sửa một con số ở §8: "15/24 nhận định chỉ có Internal + External" → **18/24**, trong đó 15 cái cả
hai nguồn đều ghi tay. Con số 15 cũ không tái tạo được từ bảng §2 và §3 vì nó đã lặng lẽ loại ba
nhận định có Internal là nguồn dẫn xuất (`R1-10`, `R2-01`, `R2-09`). Không nhận định nào, nguồn
nào, `CheckKey` nào đổi.

### 10.1 v1.0 · 2026-10-02

Phiên bản đầu. Lấp lỗ hổng `FR-FWK-06` nêu ở `triassess-database-design.md` §5 và §14 mục 4.

| Nội dung | Nguồn |
| --- | --- |
| 11 nhận định `ScopeReview` (`R1-01`…`R1-11`) | [v1.3 §02, §03, §13] |
| 13 nhận định `DesignReview` (`R2-01`…`R2-13`) | [v1.3 §04, §08, §10, §11.1, §13] |
| 5 `CheckKey` mới cho nguồn dẫn xuất | [N] |
| `Tolerance = 1` cho nhận định Level | [N] — đề xuất |
| Bảng Review 2 → Hội đồng 1.1 (§6) | [N] |

**Hai mã đã được tài liệu khác tham chiếu trước khi file này tồn tại, và đã được giữ đúng:**

- `R1-04` — `triassess-database-design.md` §5 dùng làm ví dụ cho `ClaimDefinitions.Code`
- `R2-05` — `triassess-database-design.md` §8 ghi `ContributionDeclarations` phục vụ *"claims C4, A1, R2-05"*. Trong file này `R2-05` **đúng là** nhận định về bảng đóng góp

**Trạng thái: đề xuất của nhóm, chưa được GVHD duyệt.**
