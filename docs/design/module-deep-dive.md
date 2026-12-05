# TriAssess — Giải thích sâu 8 module: ACD · REG · FWK · EVD · OBS · ANL · AI · TRI

> **File này dùng để HIỂU, không dùng làm căn cứ.** Thứ tự ưu tiên vẫn là
> phiếu đăng ký v1.2 → Report 3 (SRS) → `docs/api/` → Report 4 §2 → `docs/design/`. Chỗ nào file này
> lệch với SRS thì **SRS đúng** — và hãy sửa file này.
>
> **Đối tượng:** thành viên đã hiểu AUTH, USR, RPT, SCH và cần nắm 8 module còn lại ở mức *giải thích
> được cho người khác*, không chỉ *gọi được API*.
>
> **Nguồn:** `docs/srs/12`…`20-fr-*.md`, `docs/srs/06-erd-conceptual.md`, `docs/srs/31-business-rules.md`,
> `docs/srs/35-assessment-model.md`, `docs/srs/36-claim-catalogue.md`,
> `docs/reports/Report4_Software_Design_Document.md` §2.3–2.4, và code ở
> `backend/src/TriAssess.Domain` + `backend/src/TriAssess.Application`.
>
> **Rà lại 2026-12-05** (bản đầu 2026-11-30), theo code tại commit `6247fa6`. Bốn thứ đã đổi kể từ bản
> đầu: ba khoá ngoại **xuất xứ** được nối (§7.2) · `FR-OBS-11` lộ ra **khoảng trống thứ hai** (§7.5) ·
> **bộ dữ liệu demo bị gỡ** nên test phải tự tạo dữ liệu (§14) · lịch sử migration gộp thành một
> `InitMigration` (§15).

---

## 0. Cách đọc file này

Mỗi module được giải thích theo **sáu câu hỏi**, và sáu câu đó có nghĩa cố định trong cả file:

| Câu hỏi | Nghĩa trong file này |
| --- | --- |
| **WHAT** | Module này là *cái gì* trong nghiệp vụ — một câu, không dùng từ kỹ thuật |
| **WHY** | Bỏ nó đi thì hệ thống **sai** ở đâu. Đây là phần quan trọng nhất: hầu hết thiết kế khó hiểu của TriAssess là vì nó chống lại một kiểu gian lận hoặc một kiểu thiên lệch cụ thể |
| **WHO** | Ai ghi, ai đọc — và **ai KHÔNG được**, vì phân quyền ở đây là hai lớp (`NFR-05`) |
| **WHEN** | Mốc thời gian / trạng thái mà thao tác được phép. Gần như mọi bug nghiệp vụ của dự án này là bug "đúng người, sai thời điểm" |
| **WHERE** | Bảng nào trong DB, file nào trong code, endpoint nào |
| **HOW** | Luồng dữ liệu: ai ghi gì → biến thành gì → ai đọc |

**Đọc theo thứ tự này nếu bạn mới vào**: §1 (khái niệm nền) → §2 (bản đồ dòng chảy) → module bạn sắp
code → §11 (workflow xuyên module) → §12 (bẫy).

**Đừng đọc hết trong một lần.** §1 và §2 là phần phải hiểu *trước khi* đọc bất kỳ module nào; 8 module
ở §3–§10 đọc được độc lập.

---

## 1. Chín khái niệm nền — hiểu sai một cái là hiểu sai cả hệ thống

### 1.1 Mốc (`AssessmentRound`) — không phải "kỳ thi", mà là một **thủ tục có cấu hình**

Hệ thống **không** biết "Review 1", "Hội đồng 1.1" là gì. Nó chỉ biết một **mốc** có:

| Thuộc tính | Nó quyết định điều gì |
| --- | --- |
| `MilestoneType` | **Đánh giá cái gì**: `ScopeReview` · `DesignReview` · `EligibilityCommittee` · `DefenseCommittee` · `SecondDefense` |
| `OutcomeMode` | **Kết quả sinh ra bằng cách nào**: `None` (chỉ biên bản) · `ClaimCeiling` (mức trần nhận định) · `ScoreMatrix` (ma trận điểm) |
| `FrameworkId` | **Tiêu chí nào** được dùng — trỏ tới một bản `Published` của khung |
| `Sequence` | Vị trí trong chuỗi mốc của kỳ |

Fall 2026 ánh xạ như sau (`docs/srs/35-assessment-model.md` §5.5.1):

| Mốc thực tế | `MilestoneType` | `OutcomeMode` | Sinh ra gì |
| --- | --- | --- | --- |
| Review 1 | `ScopeReview` | `None` | Biên bản + action item, **không có kết luận** (`BR-27`) |
| Review 2 | `DesignReview` | `None` | Biên bản + action item + **đóng băng** danh sách demo workflow |
| Hội đồng 1.1 | `EligibilityCommittee` | `ClaimCeiling` | Kết luận = mức trần xấu nhất của 25 nhận định |
| Hội đồng 1.2 | `DefenseCommittee` | `ScoreMatrix` | Bảng điểm + kết quả từng sinh viên |
| Hội đồng 2 | `SecondDefense` | `ScoreMatrix` | Kết quả cho **các hạng mục được chuyển sang**; **không có khung riêng** |

**Hệ quả phải thuộc:** handler đọc `OutcomeMode`, **không** đọc tên mốc. Thêm một mốc tư vấn ở kỳ sau
là **sửa dữ liệu**, không sửa code (`NFR-21`). Mọi chỗ bạn thấy `if (round.Name == "Review 1")` là bug.

Vòng đời mốc có **6 trạng thái, đi tuần tự, không nhảy** (`FR-ACD-08`,
`Domain/Academic/MilestoneLifecycle.cs`):

```
Draft → SlotRegistration → Scheduling → Submission → Reviewing → Closed
          └──── chỉ MỘT đường lùi: SlotRegistration → Draft ────┘
                (và chỉ khi chưa ai khai lịch rảnh)
```

### 1.2 Nhận định (`claim`) — **đơn vị nguyên tử** của toàn bộ việc đánh giá

Một **nhận định** là *một câu khẳng định kiểm được về sản phẩm hoặc về con người*. Ví dụ thật từ khung
Hội đồng 1.1:

- `B1` — "≥ 75% use case đăng ký ở Report 3 đã hoàn thành"
- `A3` — "không phần OGA nào dưới 2/10" (chấm **từng sinh viên**)
- `TC3` — "SRS khớp với sản phẩm" (nhận định **critical**)

Mọi thứ trong hệ thống chảy quanh nhận định: khung **định nghĩa** nhận định → ba trụ **quan sát** nhận
định → TRI-2 **gộp** quan sát thành kết quả → mức trần của kết quả **quyết định** kết luận.

Một nhận định có `ValueType` là một trong ba, và ba kiểu này được xử lý khác nhau ở mọi tầng:

| `ValueType` | Giá trị người ghi thấy | Lưu trong DB (`decimal`) | Dung sai |
| --- | --- | --- | --- |
| `Level` | `Pass` / `NeedsRevision` / `Fail` | `2` / `1` / `0` | **KHÔNG áp dụng** |
| `YesNo` | có / không | `1` / `0` | **KHÔNG áp dụng** |
| `Number` | con số thật (ví dụ `0.78`, `22`) | chính nó | **Có** — `Tolerance` |

Thang số chung này sống ở `Domain/Framework/ClaimValueCoding.cs`. Lý do có nó: **TRI-2 so sánh ba trụ
mà không cần biết nhận định thuộc kiểu nào**. Nếu mỗi kiểu lưu một dạng riêng thì thuật toán phải rẽ ba
nhánh, và ba nhánh đó sẽ lệch nhau ở phần dung sai.

### 1.3 Hai cột `Scope` và `ConsequenceScope` — **chỗ nhầm tốn kém nhất của dự án**

Hai cột trả lời **hai câu khác nhau**:

| Cột | Câu hỏi | Giá trị |
| --- | --- | --- |
| `Scope` | Nhận định này được **CHẤM** ở cấp nào? | `Team` / `Individual` |
| `ConsequenceScope` | Mức trần của nó **ÁP LÊN AI**? | `Team` / `Student` |

Các tổ hợp thật sự tồn tại trong khung 1.1:

| Nhận định | `Scope` | `ConsequenceScope` | Nghĩa |
| --- | --- | --- | --- |
| `B1` (75% use case) | `Team` | `Team` | Chấm cả nhóm, cả nhóm chịu |
| `A1` (tự làm sản phẩm) | **`Individual`** | **`Team`** | Chấm **từng người**, nhưng **cả nhóm chịu** |
| `TC9` (trả lời câu hỏi) | **`Individual`** | **`Team`** | Giống `A1` |
| `A3`, `S1`, `S2` (OGA, dự họp) | `Individual` | `Student` | Chấm từng người, **chỉ người đó chịu** |

`SuggestedOutcomeCalculator` phân nhóm theo **`ConsequenceScope`**. Dùng `Scope` ở đó nghĩa là một người
commit ít chỉ hạ kết luận của chính mình — trong khi SRS §5.5.5 nói **cả nhóm** chịu.

### 1.4 Ba trụ (`BR-07`) — và **vì sao không được bình quân chúng**

| Trụ | Ai / cái gì nói | Ví dụ |
| --- | --- | --- |
| **Internal** | Nhóm tự khai + GVHD phán định | Nhóm khai `UC-05` đã `Completed`; GVHD đánh giá `R1-08` là `Pass` |
| **External** | Hội đồng quan sát tại buổi chấm | Phản biện ghi demo `UC-05` **fail**; ghi 2 lỗi logic |
| **Industry** | Công cụ + quy tắc hệ thống | Analytics tính commit share = 8%; AI nói không tìm thấy code của `UC-05`; quy tắc hệ thống nói thiếu tag `Report5` |

Ba trụ cho **ba câu trả lời độc lập về CÙNG MỘT nhận định**. Đó là toàn bộ ý tưởng khoa học của đề tài
(tam giác hoá / triangulation).

**Ba điều TUYỆT ĐỐI không được làm** (`Domain/Triangulation/TriangulationAlgorithm.cs` ghi rõ cả ba):

1. **Bình quân.** Hai trụ nói `Pass`, một trụ nói `Fail` **không phải** `NeedsRevision`. Đó là một
   `Conflict` mà hội đồng phải đọc minh chứng rồi chốt. Bình quân làm **mất chính thứ đề tài muốn đo**.
2. **Coi `Unavailable` là 0.** `BR-34`: một nguồn không có số liệu là *thiếu bằng chứng*, không phải
   *không đạt*. Quy nó thành 0 là **phạt nhóm vì công cụ lỗi hoặc vì Admin tắt AI**.
3. **Lấy giá trị của trụ nào cũng được khi đã đồng thuận.** `BR-33` chỉ định trụ **External** — nó là
   phán định của người đọc hồ sơ, và nó phải là giá trị đi vào quyết định, *kể cả khi các trụ bằng nhau*
   (vì "bằng nhau theo dung sai" không có nghĩa là bằng nhau).

### 1.5 Hai tầng dữ liệu của nhận định: `ClaimObservation` → `ClaimResult`

Đây là chỗ mô hình dữ liệu dễ nhìn lẫn nhất:

| | `ClaimObservations` | `ClaimResults` |
| --- | --- | --- |
| **Một dòng là** | **MỘT trụ** nói gì về một nhận định | **Kết quả đã gộp** của một nhận định |
| **Khoá nghiệp vụ** | `TeamId + RoundId + ClaimDefinitionId + StudentId + Source` | `TeamId + RoundId + ClaimDefinitionId + StudentId` |
| **Số dòng cho một nhận định** | 1–3 (một cho mỗi trụ có nguồn) | **đúng 1** |
| **Ai ghi** | `ManualJudgmentWriter` (ghi tay) · `DerivedObservationEngine` (dẫn xuất) | **chỉ** TRI-2 và `FR-TRI-04` |
| **Trạng thái** | `Declared` · `Confirmed` · `Recorded` · `Unavailable` | `Pending` · `SingleSource` · `Consistent` · `Conflict` · `Resolved` |

`ClaimObservations.Origin` tách hai loại dòng không được lẫn nhau:

- `Manual` — người ghi. Có `RecordedByUserId`.
- `Derived` — máy tính ra. **`RecordedByUserId = null`**, vì gán một userId vào đây sẽ làm audit log nói
  một người đã ghi thứ họ không ghi.

### 1.6 Ba khoá (`docs/srs/35-assessment-model.md` §5.5.6) — **xương sống của tính độc lập**

| # | Khoá | Thời điểm | Ai bị khoá khỏi cái gì | BR |
| --- | --- | --- | --- | --- |
| 1 | **Niêm phong** (`SealedAt`) | `LockAt` = 00:00 (UTC+7) ngày nhóm chấm, **trừ `AssessmentRounds.FinalizeCutoffHours`** | **Nhóm** không đổi được tài liệu và commit được chấm | `BR-18`, `BR-19` |
| 2 | **Trụ Internal** | Ngay lúc niêm phong | **GVHD** không sửa được đánh giá Internal của mình nữa | `BR-40` |
| 3 | **Khoá đánh giá** (`JudgmentLockedAt`) | Chair bấm, trong buổi chấm | Trước: **hội đồng** không thấy bằng chứng Industry. Sau: thấy hết, nhưng mọi lần sửa đều giữ `InitialValue` | `BR-31` |

**Khoá 2 và khoá 3 chạy ngược chiều nhau cho CÙNG một mục đích: không ai được điều chỉnh trụ của chính
mình sau khi đã thấy trụ khác.**

Và `InitialValue` chụp tại khoá 3 **chính là dữ liệu của câu hỏi nghiên cứu RQ2**: trên bao nhiêu nhận
định, và theo chiều nào, hội đồng đổi ý sau khi thấy bằng chứng Industry. **Mất cột đó là mất một trong
hai câu hỏi nghiên cứu của cả đề tài.**

### 1.7 Mức trần (`Ceiling`) và bốn kết luận

Bốn kết luận, **từ tốt xuống xấu** (`Domain/Triangulation/MilestoneOutcomes.cs`):

```
Pass  >  PassWithRevisions  >  RetakeDefense2  >  Redo
```

Một nhận định **không đạt** không trực tiếp cho kết luận — nó **đặt một mức trần**: "nếu nhận định này
không đạt thì nhóm **không thể tốt hơn** mức này". Ví dụ từ khung 1.1:

- `A1`, `A2`, `A3` không đạt → trần `Redo`
- `B1`…`B5` không đạt → trần `RetakeDefense2`
- `C1a`…`C5` không đạt → trần `PassWithRevisions`

**Kết luận gợi ý = mức trần XẤU NHẤT trong các nhận định không đạt** (`BR-28`). Hội đồng được chọn **đúng
gợi ý hoặc xấu hơn (kèm ghi chú), TUYỆT ĐỐI không tốt hơn** — và SRS ghi nguyên văn *"enforced by the
backend"*, nên nó là một hàm `static` thuần có unit test riêng trong `DecisionWriteGuard`.

### 1.8 `AccountRole` vs `Assignment` — phân quyền **hai lớp** (`NFR-05`)

| | Lớp 1 — Account role | Lớp 2 — Assignment |
| --- | --- | --- |
| Là gì | `Admin` · `ProgramManager` · `Lecturer` · `Student` | GVHD của nhóm X · Phản biện của hội đồng Y · Leader của nhóm Z |
| Quyết định | **Vào được khu nào** của ứng dụng | **Làm việc với nhóm nào, mốc nào, vai nào** |
| Hiện thực | `[Authorize(Roles = "...")]` | `IAssignmentGuard` |
| Mã lỗi | `403 FORBIDDEN_ROLE` | `403 FORBIDDEN_ASSIGNMENT` |

**`Supervisor`, `Reviewer`, `Chair`, `Secretary`, `Student Leader` KHÔNG phải account role** — chúng là
phân công (`BR-01`). Một `Lecturer` không có phân công nào thì chỉ khai được lịch rảnh và xem lịch của
mình.

Có **mã lỗi thứ ba** mà chỉ ANL/AI/TRI dùng: `403 FORBIDDEN_BEFORE_JUDGMENT_LOCK` — đúng role, đúng
phân công, nhưng **chưa tới lúc** (`BR-31`). Đây là lớp thứ ba của `NFR-05`.

### 1.9 "Mỗi quy tắc có MỘT cửa" — mẫu thiết kế lặp lại ở 6 module

Dự án này cố ý tập trung mỗi quy tắc quan trọng vào **đúng một class**:

| Cửa | Module | Ép quy tắc gì | Nếu viết lại ở handler thì sao |
| --- | --- | --- | --- |
| `IAssignmentGuard` | dùng chung | `BR-02`, `BR-05`, `BR-12` | `/auth/me` và backend nói khác nhau về phân công |
| `FrameworkEditGuard` | FWK | `BR-21` (khung `Published` là chỉ đọc) | Sửa được ngưỡng của kỳ đã đóng → kết quả cũ không giải thích được |
| `SubmissionWriteGuard` | EVD | `BR-18`, `BR-19` | Nhóm sửa được tài liệu sau niêm phong |
| `ManualJudgmentWriter` | OBS | 5 phép kiểm giá trị + `InitialValue` | Hai trụ nhận hai tập giá trị khác luật nhau |
| `DecisionWriteGuard` | TRI | `BR-28`, `BR-32`, `BR-35`, `BR-09` | Hội đồng nới được kết luận |
| `DerivedObservationEngine` | TRI | `BR-34` (khi nào là `Unavailable`) | Hai bộ luật lệch nhau ở đúng chỗ nguy hiểm nhất |

**Thêm một command ghi mới thì GỌI cửa, đừng tự kiểm.** Một chỗ quên = một đường lách.

---

## 2. Bản đồ dòng chảy dữ liệu — 8 module nối với nhau thế nào

```mermaid
flowchart TD
    FWK["<b>FWK</b> Khung đánh giá<br/>ClaimDefinitions + ClaimSources + ScoreComponents"]
    ACD["<b>ACD</b> Kỳ · Nhóm · Chuỗi mốc<br/>AssessmentRounds"]
    REG["<b>REG</b> Phiếu đăng ký · Baseline<br/>Use case · Demo workflow"]
    EVD["<b>EVD</b> Tài liệu có tag<br/>Repository GitHub"]
    SEAL["<b>EVD job 5 phút</b> — tại LockAt<br/>Submission → Sealed + chụp HEAD SHA"]
    ANL["<b>ANL</b> Commit · PR · Sonar<br/>→ MetricValues"]
    AI["<b>AI</b> LLM trên bộ đã niêm phong<br/>→ AiClaimResults + AiFindings"]
    OBS["<b>OBS</b> — trụ Internal + External<br/>GVHD: đánh giá Internal, OGA<br/>Hội đồng: External, demo, lỗi, điểm danh, biên bản"]
    DERIVE["<b>TRI</b> FR-TRI-01 DerivedObservationEngine<br/>→ ClaimObservations (Derived)"]
    TRI2["<b>TRI</b> FR-TRI-02 thuật toán TRI-2<br/>→ ClaimResults"]
    DEC["<b>TRI</b> FR-TRI-05…09<br/>Gợi ý → Nháp → Ký → Công bố"]

    FWK -->|"FrameworkId, chỉ bản Published"| ACD
    ACD --> REG
    ACD --> EVD
    REG --> SEAL
    EVD --> SEAL
    SEAL --> ANL
    SEAL --> AI
    SEAL -->|"BR-24: hội đồng chỉ thấy bộ đã niêm phong"| OBS
    REG -->|"use case, workflow, baseline"| DERIVE
    ANL --> DERIVE
    AI --> DERIVE
    OBS -->|"ClaimObservations Manual"| TRI2
    DERIVE --> TRI2
    FWK -->|"ValueType · Comparator · Threshold · Tolerance · Ceiling"| TRI2
    TRI2 --> DEC
    DEC -->|"FR-REG-09 đóng băng workflow sau Review 2"| REG
    DEC -->|"CarryOver sang Hội đồng 2"| ACD
```

**Đọc sơ đồ này theo một câu:** *FWK nói đo cái gì, ACD nói đo khi nào, REG + EVD nói đo trên cái gì,
ANL + AI + OBS nói kết quả đo là bao nhiêu, TRI nói cuối cùng kết luận là gì.*

**Hai mũi tên quay ngược** là chỗ hay bị bỏ sót khi vẽ lại kiến trúc: quyết định của Review 2 **ghi ngược**
vào REG (đóng băng workflow), và quyết định `RetakeDefense2` **ghi ngược** vào ACD (sinh carry-over cho
mốc Hội đồng 2).

---

## 3. ACD — Academic Setup & Milestone Chain (9 FR, 28 endpoint)

**Tài liệu gốc:** `docs/srs/12-fr-acd.md` · `docs/api/acd.md` · Report 4 §2.3 bảng 08–16

### 3.1 Sáu câu hỏi

| | |
| --- | --- |
| **WHAT** | Module khai báo **thủ tục của một kỳ**: kỳ học có mấy mốc, mỗi mốc loại gì, dùng khung nào, hội đồng gồm vai nào, mốc nào cần tài liệu gì, OGA tính theo trọng số nào. |
| **WHY** | Vì **quy định của trường đổi theo kỳ**. Nếu chuỗi mốc nằm trong code thì kỳ sau đổi từ 5 mốc thành 4 mốc là một lần deploy, và kết quả của kỳ trước không còn giải thích được bằng cấu hình đang chạy. Tiêu chí chấp nhận của `NFR-21` nói nguyên văn: dựng được chuỗi 5 mốc của Fall 2026 **và** một chuỗi có số mốc khác **chỉ bằng cấu hình**. |
| **WHO** | **Ghi:** Program Manager (toàn bộ). `FR-ACD-06` (import giảng viên) thêm Admin. `FR-ACD-05` (sửa mô tả đề tài) là của Student Leader. **Đọc:** mọi người đã đăng nhập — vì đây là *khung thời gian* mà ai cũng cần biết. |
| **WHEN** | Cấu hình mốc sửa được khi mốc còn `Draft` hoặc `SlotRegistration`. OGA components **khoá vĩnh viễn** khi kỳ có điểm OGA đầu tiên. Mốc `Closed` là chỉ đọc. |
| **WHERE** | **Bảng:** `Terms` · `Teams` · `TeamMembers` · `TeamSupervisors` · `AssessmentRounds` · `RoundCouncilRoles` · `RoundRequiredArtifactTypes` · `OgaComponents` · `ImportBatches` · `TermClones`. **Code:** `Application/Academic/*`, `Domain/Academic/MilestoneLifecycle.cs`, `Application/Academic/Common/AssignmentGuard.cs`. |
| **HOW** | PM tạo kỳ → import nhóm (Excel) → clone hoặc tạo chuỗi mốc → gắn khung `Published` → khai vai hội đồng + tag tài liệu bắt buộc → sinh slot → đẩy mốc qua 6 trạng thái. Mọi module khác đọc `AssessmentRounds` để biết *mình đang ở giai đoạn nào*. |

### 3.2 Entity và properties

**`AssessmentRounds`** — entity trung tâm của cả hệ thống, hầu hết bảng khác đều có `RoundId`.

| Property | Ý nghĩa / bẫy |
| --- | --- |
| `TermId`, `Sequence` | Khoá nghiệp vụ. `Sequence` là **vị trí trong chuỗi**, không phải id |
| `MilestoneType` | 1 trong 5 giá trị — quyết định khung nào gắn được vào |
| `OutcomeMode` | `None` / `ClaimCeiling` / `ScoreMatrix` — **handler rẽ nhánh theo cột này** |
| `FrameworkId` | `null` **chỉ khi** `MilestoneType = SecondDefense` |
| `SourceRoundId` | Mốc nguồn của Hội đồng 2 — thay cho khung riêng. ⚠ Hiện trỏ **một** mốc, trong khi Hội đồng 2 nhận hạng mục từ **hai** mốc (SRS §5.4 #7 còn mở) |
| `SlotRegistrationDeadline` | Hạn chung để nhóm/GV khai lịch rảnh (`BR-04`) |
| `FinalizeCutoffHours` | ⚠ **`LockAt` = 00:00 (UTC+7) ngày buổi chấm TRỪ giá trị này.** Để `0` thì `LockAt` đúng là 00:00 như `BR-18` phát biểu |
| `RequiredTeamSlots` | Mặc định **10** (`BR-04`) — nhóm phải khai đúng số này, trong **một** transaction |
| `TeamsPerCouncilSlot` | Mặc định **3** (`BR-11`, 45 phút/nhóm) |
| `MaxSessionsPerLecturer` | Trần khối lượng khi xếp lịch (ràng buộc H8); `null` = không giới hạn |
| `ReviewerPolicy` | `Free` / `KeepAtLeastOne` / `AllNew` — `BR-12`, **chỉ áp cho vai Reviewer** |
| `DecisionPublishHours` | Mặc định **48** (`BR-29`) |
| `Status` | 6 trạng thái vòng đời |

**`RoundCouncilRoles`** (`RoundId` + `CouncilRole` → `MemberCount`): Review 1/2 = 2 `Reviewer`;
Hội đồng = 1 `Chair` + 1 `Reviewer` + 1 `Secretary`. Đây là nguồn của phép kiểm "số thành viên theo vai
khớp cấu hình" (Report 4 §2.4 rule #2).

**`RoundRequiredArtifactTypes`** (`RoundId` + `ArtifactTypeCode`): tag tài liệu bắt buộc. ⚠ **Mốc mới
KHÔNG tự có tag nào** — PM phải khai (SRS §5.4 #6 còn mở). Hệ quả thật trong code: nếu bảng này rỗng thì
`DerivedObservationEngine` trả `null` (= `Unavailable`) cho các khoá `artifact.tags_present.*`, **không**
trả "đủ tag".

**`OgaComponents`** (`TermId` + `ReportNo` → `WeightPercent`, `MinPartScore`): 7 phần, trọng số
**4 · 8 · 16 · 18 · 18 · 4 · 32** = 100 (`BR-36`).

### 3.3 Workflow: vòng đời một mốc

```mermaid
stateDiagram-v2
    [*] --> Draft
    Draft --> SlotRegistration: cần khung Published cùng loại,<br/>vai hội đồng, slot đã sinh, hạn đăng ký
    SlotRegistration --> Draft: CHỈ khi chưa ai khai lịch rảnh
    SlotRegistration --> Scheduling: PM đóng đợt đăng ký<br/>(liệt kê nhóm thiếu slot, GV chưa khai → Warning)
    Scheduling --> Submission: TỰ ĐỘNG khi lịch được công bố (FR-SCH-10)
    Submission --> Reviewing: slot sớm nhất bắt đầu, hoặc PM đẩy sớm
    Reviewing --> Closed: mọi lượt Completed/Cancelled<br/>VÀ mọi quyết định Published
    Closed --> [*]
```

**Điều kiện chuyển có BỐN kết quả, không hai** (`docs/api/acd.md`, *Vòng đời mốc*):

| Kết quả | Nghĩa | Ví dụ |
| --- | --- | --- |
| `Passed` | Đạt | Khung đã `Published` |
| `Failed` | **Chặn** chuyển trạng thái | Chưa khai vai hội đồng |
| `Warning` | Chưa đạt nhưng **KHÔNG chặn** | Nhóm thiếu slot ở bước `SlotRegistration → Scheduling` — `FR-ACD-08` nói hai danh sách này chỉ được *liệt kê* |
| `Deferred` | Phụ thuộc phần chưa hiện thực | **Hiện không mục nào** — giữ trong enum cho tương lai |

### 3.4 Ba bẫy của ACD

1. **`Scheduling → Submission` KHÔNG phải một lệnh của PM** — nó xảy ra tự động khi `FR-SCH-10` công bố
   lịch. Lý do: cửa sổ nộp bài không được mở trước khi biết lịch, vì `LockAt` của mỗi nhóm **suy ra từ
   ngày chấm của nhóm đó**.
2. **`FR-ACD-09` (clone chuỗi mốc) KHÔNG copy ngày tháng, slot, lịch rảnh, hội đồng, nhóm, kết quả.**
   Chỉ copy *cấu hình thủ tục* + trỏ về **cùng bản khung `Published`**. Khung `Draft` không bao giờ được
   clone.
3. **`IAssignmentGuard` sinh ra ở ACD nhưng là của cả hệ thống.** Nó cũng là nguồn của mảng `assignments`
   ở `/auth/me`, nên **thứ frontend thấy và thứ backend dùng để chặn không bao giờ lệch**. Đừng viết
   guard thứ hai.

---

## 4. REG — Scope & Traceability (10 FR, 20 endpoint)

**Tài liệu gốc:** `docs/srs/13-fr-reg.md` · `docs/api/reg.md` · Report 4 §2.3 bảng 17–22

### 4.1 Sáu câu hỏi

| | |
| --- | --- |
| **WHAT** | Module ghi lại **nhóm đã hứa làm gì**, và giữ chuỗi truy vết: **feature → use case → demo workflow → kết quả demo**. |
| **WHY** | Không có module này thì hệ thống **không biết nhóm hứa gì để so với thứ đã làm**. Nhận định `B1` ("≥75% use case đăng ký đã hoàn thành") cần một mẫu số, và mẫu số đó phải bị **đóng băng** trước — nếu nhóm sửa được danh sách use case sau khi biết mình làm được bao nhiêu, thì `B1` luôn đạt 100%. |
| **WHO** | **Ghi:** Student **Leader** (`BR-05` — thành viên thường chỉ đọc) cho phiếu đăng ký, use case, workflow. **Supervisor** approve/return/baseline + xác nhận trạng thái use case. **PM hoặc SUP** nạp bản 1.0. **Phản biện** được thêm ghi chú sau khi workflow bị đóng băng (`FR-REG-09`). |
| **WHEN** | Phiếu: không tạo bản mới sau khi có baseline; baseline phải đặt **trước `Terms.BaselineDeadline`**. Use case: sửa tới khi bộ minh chứng của **Hội đồng 1.1** được niêm phong. Workflow: đóng băng khi quyết định Review 2 được **công bố**. |
| **WHERE** | **Bảng:** `RegistrationFormVersions` · `RegistrationFormChanges` · `RegisteredFeatures` · `UseCases` · `DemoWorkflows` · `DemoWorkflowUseCases`. **Code:** `Application/Registration/*`, `RegistrationAccess.cs`. |
| **HOW** | Leader tạo bản phiếu mới từ bản mới nhất → ghi Record of Changes → submit → GVHD approve → GVHD đánh dấu **baseline** → từ đó use case phải thuộc feature của baseline → workflow phủ use case → kết quả demo ghi ngược vào `UseCases.DemoResult`. |

### 4.2 Entity và properties

**`RegistrationFormVersions`** — các bản của phiếu đăng ký đề tài.

| Property | Ý nghĩa / bẫy |
| --- | --- |
| `VersionLabel`, `Sequence` | `1.0`, `1.1`, … — `VersionLabel` + `TeamId` là khoá nghiệp vụ |
| `Status` | `Draft → Submitted → Approved → Baseline` |
| `FileName`, `StorageKey`, `Sha256` | File đính kèm **bắt buộc khi submit**; SHA-256 để chứng minh file không bị đổi |
| `SubmittedAt`, `ApprovedByLecturerId`, `ApprovedAt` | Dấu vết người duyệt |
| `ReturnComment` | **Bắt buộc khi trả lại** (`FR-REG-04`) |
| `BaselineAt` | ⚠ **Một nhóm chỉ có MỘT bản `Baseline`**, và `BaselineAt ≤ Terms.BaselineDeadline` (`BR-25`). Đây là đầu vào của khoá dẫn xuất `registration.baseline_before_deadline` (nhận định `R2-01`) |

**`RegistrationFormChanges`** — Record of Changes. Mỗi dòng là `Added` / `Modified` / `Deleted`, nối tới
**action item đã gây ra nó** (`ReasonActionItemId` → `ActionItems`) hoặc nêu lý do khác.

> **Đây là một vòng phụ thuộc có chủ ý:** REG → `ActionItems` (của TRI) → `MilestoneDecisions` → REG.
> Report 4 §2.4 rule #46 nói rõ: *khoá ngoại một mình không diễn tả được "action item này phải thuộc
> chính nhóm đó"*, vì nhóm chỉ biết được qua `MilestoneDecisions`. Phép kiểm đó nằm ở Application.

**`RegisteredFeatures`** (`FormVersionId` + `Code`): `Title`, `Actor`, `Priority` (`Must`/`Should`/`Nice`),
`IsOutOfScope`. **Feature của bản `Baseline` = phạm vi chính thức của đề tài.**

**`UseCases`** — bảng thú vị nhất của REG, vì nó mang **ba trụ trong chính một hàng**:

| Property | Trụ | Ai ghi |
| --- | --- | --- |
| `TeamStatus` (`NotStarted`/`InProgress`/`Completed`/`Dropped`) | **Internal** | Leader khai (`FR-REG-06`) |
| `SupervisorConfirmedAt` | **Internal** | GVHD xác nhận (`FR-REG-07`) — ⚠ **đổi `TeamStatus` sau đó sẽ XOÁ xác nhận** |
| `DemoResult` + `DemoTransactionsVerified` | **External** | Phản biện/Thư ký ghi trong buổi demo (`FR-OBS-05`) |
| `AiCodeEvidence` + `AiRunId` | **Industry** | AI tìm code của use case tại commit đã niêm phong (`FR-AI-02`) |

Thêm `TransactionCount` (số transaction, nuôi nhận định `B2`: "≥ 20 use case cỡ trung 3–7 transaction"),
`RegisteredInReport3` (phân biệt use case *đã đăng ký* — mẫu số của `B1` — với use case thêm sau),
`ChangeNote` (bắt buộc khi drop hoặc đổi).

**`BR-33` hiện thực ở đây:** *một use case chỉ tính là hoàn thành nếu demo của nó pass*. `TeamStatus`
khai `Completed` mà `DemoResult` là fail thì **trụ External thắng**.

**`DemoWorkflows`** (`TeamId` + `Code`): `Actors`, `Preconditions`, `ExpectedResult`,
`HasExceptionBranch`, `DurationMinutes`, `PresenterStudentId`, `FrozenAt`, `DemoResult`.
`BR-26`: **4–7 workflow**, ít nhất một có nhánh ngoại lệ, phủ mọi actor chính; nhận định `R2-09` thêm
điều kiện **tổng 12–18 phút**.

### 4.3 Workflow: phiếu đăng ký đi tới baseline

```mermaid
sequenceDiagram
    participant PM as PM / GVHD
    participant LDR as Leader
    participant SUP as GVHD
    participant SYS as Hệ thống

    PM->>SYS: POST .../registration-versions/v1
    Note over SYS: Bản 1.0 tạo trực tiếp ở Approved<br/>VĨNH VIỄN không sửa được (BR-25)
    LDR->>SYS: POST .../registration-versions
    Note over SYS: Copy feature từ bản mới nhất
    LDR->>SYS: PATCH — sửa feature + Record of Changes
    Note over SYS: Mỗi dòng A/M/D nối tới<br/>action item của Review 1
    LDR->>SYS: POST .../submit (file đính kèm BẮT BUỘC)
    SUP->>SYS: POST .../approve  (hoặc /return + comment)
    SUP->>SYS: POST .../baseline
    SYS->>SYS: Kiểm BaselineAt <= Terms.BaselineDeadline
    SYS-->>LDR: Thông báo cho nhóm
    Note over SYS: Từ đây: KHÔNG tạo bản mới nữa.<br/>Lệch so với baseline giải trình<br/>qua action item response, KHÔNG sửa phiếu
```

### 4.4 Hai bẫy của REG

1. **Sau baseline, nhóm KHÔNG sửa phiếu nữa** — lệch phạm vi được giải trình qua *action item response*
   (`BR-25`). Nếu bạn làm một endpoint "sửa baseline", bạn đã phá mẫu số của `B1`.
2. **`FR-REG-09` mở nhánh phản biện.** Sau khi workflow bị đóng băng, **GVHD *hoặc* phản biện của nhóm**
   mới được ghi chú thay đổi — hiện thực bằng `IAssignmentGuard.IsTeamReviewerAsync`, hỏi theo **NHÓM**
   chứ không theo lượt chấm, vì `FR-REG-09` nói về *con người của nhóm*, không về một buổi cụ thể.

---

## 5. FWK — Assessment Framework (7 FR, 18 endpoint)

**Tài liệu gốc:** `docs/srs/14-fr-fwk.md` · `docs/srs/36-claim-catalogue.md` · `docs/api/fwk.md` ·
Report 4 §2.3 bảng 23–27

### 5.1 Sáu câu hỏi

| | |
| --- | --- |
| **WHAT** | Module biến **quy chế đánh giá thành dữ liệu có phiên bản**: mỗi loại mốc có một khung, mỗi khung có danh sách nhận định (hoặc thành phần điểm), mỗi nhận định khai trụ nào được phép xác minh nó và với ngưỡng nào. |
| **WHY** | Hai lý do, và cả hai đều là *điều kiện sống* của đề tài: (1) **`NFR-21`** — đổi ngưỡng, mức trần, trọng số là đổi dữ liệu, không deploy; (2) **`BR-21` + `FR-FWK-07`** — khung đã `Published` là **bất biến**, và mỗi quyết định **chép lại** `FrameworkId + FrameworkVersion` lúc dựng nháp. Nhờ vậy kết quả của một kỳ đã đóng **vẫn giải thích được** bằng đúng bộ ngưỡng đã dùng, dù kỳ sau có đổi ngưỡng. |
| **WHO** | **Ghi:** **chỉ Program Manager** (không phải Admin — đây là thay đổi của SRS 1.1 đã áp vào code). **Đọc:** PM, GVHD, thành viên hội đồng (`FR-FWK-07` chỉ đọc). |
| **WHEN** | Sửa được **chỉ khi `Status = Draft`**. `Published` và `Archived` là chỉ đọc. Muốn đổi thì `FR-FWK-05` tạo bản mới bằng **deep copy**, version + 1, status `Draft`. |
| **WHERE** | **Bảng:** `AssessmentFrameworks` · `ClaimDefinitions` · `ClaimSources` · `ClaimStandardRefs` · `ScoreComponents`. **Code:** `Application/Frameworks/*`, `FrameworkEditGuard.cs`, `FrameworkPublishPreflight.cs`, `Domain/Framework/FrameworkCheckKeys.cs`, `Domain/Framework/FrameworkCatalog.cs` (seeder). |
| **HOW** | PM tạo khung `Draft` → thêm nhận định → với mỗi nhận định khai **nguồn** (trụ nào, bắt buộc không, ghi tay hay dẫn xuất, `CheckKey` nào, ngưỡng quy đổi mức) → neo chuẩn (tuỳ chọn) → preflight → publish → gắn vào mốc ở ACD. |

### 5.2 Entity và properties

**`AssessmentFrameworks`** (`Code` + `Version` là khoá nghiệp vụ):

| Property | Ý nghĩa |
| --- | --- |
| `Code`, `Version` | `SE-REVIEW-1` v1, `SE-COMMITTEE-1.1` v1, … |
| `MilestoneType` | Khung chỉ gắn được vào mốc **cùng loại** |
| `SourceDocument` | Văn bản gốc của quy chế |
| `SupersedesFrameworkId` | Bản mà nó thay thế — dựng chuỗi lịch sử của `FR-FWK-07` |
| `PassScoreThreshold` | **Chỉ khung defense**: tổng điểm tối thiểu để `Pass` |
| `Status` | `Draft → Published → Archived`. ⚠ `Archived` **chưa có endpoint nào đặt nó** |

**`ClaimDefinitions`** (`FrameworkId` + `Code`) — bảng mà bạn phải nắm từng cột:

| Property | Ý nghĩa / bẫy |
| --- | --- |
| `Code` | `B1`, `A3`, `TC3`, `R1-08`… |
| `Category` | Nhóm hiển thị: mandatory / scope / submission / per-student / technical |
| `Title`, `Description`, `GuidanceForTeams` | Nội dung cho người đọc |
| `ValueType` | `Level` / `YesNo` / `Number` |
| `Scope` | Chấm ở cấp nào — `Team` / `Individual` |
| `ConsequenceScope` | Trần áp lên ai — `Team` / `Student`. **Xem §1.3** |
| `Comparator`, `Threshold` | `Gte` / `Lte` + ngưỡng. **Bắt buộc** với `YesNo` và `Number`; `Level` không dùng |
| `Tolerance` | Chênh lệch vẫn tính là đồng thuận — **CHỈ áp cho `Number`** |
| `IsCritical` | Nhận định then chốt (`TC3`, `TC7`, `TC9`) |
| `CeilingOnNotMet` | Trần khi `YesNo`/`Number` **không đạt** |
| `CeilingOnNeedsRevision` | Trần khi `Level` = `NeedsRevision` |
| `CeilingOnFail` | Trần khi `Level` = `Fail` |

> **Ba cột trần, không một cột.** Cùng một mức "không đạt" kéo theo hai hệ quả khác nhau tuỳ cách đo:
> `TC1` nếu `Revise` → `PassWithRevisions`, nếu `Fail` → `RetakeDefense2`. `TriangulationAlgorithm.CeilingFor`
> chọn cột theo `ValueType`.

**`ClaimSources`** (`ClaimDefinitionId` + `Source`) — **bảng quyết định trụ nào nói được gì**:

| Property | Ý nghĩa / bẫy |
| --- | --- |
| `Source` | `Internal` / `External` / `Industry` |
| `IsRequired` | ⚠ Thiếu một nguồn **bắt buộc** thì kết quả đứng ở `Pending`, **không** ra `SingleSource`. Đây là bước 2 của TRI-2 và nó phải chạy **trước** bước 3 |
| `Origin` | `Manual` (người ghi) / `Derived` (máy tính) |
| `CheckKey` | **Chỉ với `Derived`** — tên phép tính. Phải thuộc danh mục `FrameworkCheckKeys` |
| `PassThreshold`, `FailThreshold` | Ngưỡng **quy đổi số → mức** cho nguồn dẫn xuất. Ví dụ commit share ≥ 15% → `Pass`, < 8% → `Fail` |
| `InputHint` | Gợi ý hiển thị cho người ghi |

**`BR-22` ép ở đây:** một nhận định `Scope = Individual` **không được** có nguồn Industry kiểu AI
(`FrameworkCheckKeys.IsAiCheckKey` nhận biết bằng **tiền tố `ai.`**, không chỉ bằng danh sách — để một
key AI thêm sau này không lọt qua `BR-22` chỉ vì ai đó quên cập nhật danh sách).

**`ScoreComponents`** (`FrameworkId` + `Code`) — **chỉ khung defense**: `Name`, `MaxScore`,
`WeightPercent` (**tổng = 100**), `ScoreScope` (`Team`/`Individual`), `PassFloor` (điểm sàn),
`DisplayOrder`.

### 5.3 Ba họ `CheckKey` — "máy biết làm phép tính nào"

`Domain/Framework/FrameworkCheckKeys.cs` khai **15 rule key + 6 metric key + 6 AI check key**:

| Họ | Nguồn dữ liệu | Ví dụ | Nuôi nhận định |
| --- | --- | --- | --- |
| **Rule key** | Dữ liệu có cấu trúc của chính TriAssess | `artifact.tags_present.review1` · `registration.baseline_before_deadline` · `usecase.completion_rate` · `demo.logic_error_count` · `oga.current_average` | `R1-09`, `R2-01`, `B1`, `B3`, `S1` |
| **Metric key** | `MetricValues` của snapshot ANL | `commit_share` · `owned_path_commit_share` · `commit_week_concentration` · `line_coverage` | `C4`, `A1`, `TC2`, `TC5` |
| **AI check key** | `AiClaimResults` của lần chạy `Succeeded` gần nhất | `ai.usecase_code_found` · `ai.srs_product_match` · `ai.sdd_code_match` · `ai.report_language_english` | `B1`, `TC3`, `TC4`, `C1b` |

**Vì sao danh mục này là CODE chứ không phải bảng:** một `CheckKey` không có phép tính phía sau sẽ khai
được rồi **âm thầm không sinh quan sát nào** — nghĩa là nhận định đứng ở `Pending` mãi mà không ai biết
tại sao. Phép kiểm `IsKnown` chặn chuyện đó **ngay lúc PM khai nguồn**, chứ không để nó lộ ra giữa buổi
hội đồng. `NFR-21` không bị vi phạm vì **ngưỡng** vẫn là dữ liệu ở `ClaimSources`.

### 5.4 Workflow: tạo → publish → tạo bản mới

```mermaid
stateDiagram-v2
    state "Draft (bản mới, version+1)" as DraftNext
    [*] --> Draft: POST /frameworks
    Draft --> Draft: thêm/sửa claim, source,<br/>standard ref, score component<br/>(qua FrameworkEditGuard)
    Draft --> Published: POST /frameworks/{id}/publish<br/>sau khi preflight xanh
    Published --> DraftNext: POST /frameworks/{id}/versions<br/>deep copy
    Published --> Archived: CHƯA CÓ ENDPOINT NÀO ĐẶT TRẠNG THÁI NÀY
    Published --> [*]: gắn vào mốc ở ACD
```

**Preflight (`FR-FWK-04`) kiểm:** mọi nhận định có ≥1 nguồn · `Number`/`YesNo` có `Comparator` +
`Threshold` · mức trần **chỉ tồn tại** trong khung eligibility · khung defense có ≥1 thành phần điểm và
**tổng trọng số = 100** · `CheckKey` của mọi nguồn `Derived` nằm trong danh mục.

`FrameworkPublishPreflight` được **dùng chung** bởi endpoint preflight và command publish, nên hai bên
không bao giờ lệch.

### 5.5 Trạng thái hiện tại (phải biết khi test)

| Khung | Trạng thái | Chặn bởi |
| --- | --- | --- |
| `SE-REVIEW-1` v1 (11 nhận định + `R1-12` đề xuất) | **`Draft`**, chưa publish | SRS §5.4 #5 (duyệt bộ nhận định) |
| `SE-REVIEW-2` v1 (13 nhận định) | **`Draft`** | SRS §5.4 #4, #5 (ngưỡng `R2-05`, dung sai) |
| `SE-COMMITTEE-1.1` v1 (25 nhận định) | **`Draft`** | SRS §5.4 #2, #4 (mức trần A1/A2, ngưỡng TC2, tên `CheckKey` của C1a và C3) |
| `SE-DEFENSE-1.2` v1 | **chưa seed dòng nào** | SRS §5.4 #3 (bộ thành phần điểm) |

**Hệ quả khi test:** chưa khung nào `Published` → chưa gắn được vào mốc → `Draft → SlotRegistration`
sẽ `Failed`. `FR-FWK-06` là **seeder, không có endpoint**; PM phải sửa ngưỡng qua API rồi tự publish.

---

## 6. EVD — Evidence Management (8 FR, 11 endpoint)

**Tài liệu gốc:** `docs/srs/16-fr-evd.md` · `docs/api/evd.md` · Report 4 §2.3 bảng 38–41

### 6.1 Sáu câu hỏi

| | |
| --- | --- |
| **WHAT** | Module **đóng băng bằng chứng**: thu tài liệu có tag theo phiên bản, khai repository GitHub, và tại `LockAt` **niêm phong** bộ tài liệu + chụp lại commit được chấm. |
| **WHY** | Một câu trong SRS giải thích hết: *"nếu nhóm còn đổi được tài liệu và commit thì AI, analytics và hội đồng có thể đang nhìn ba thứ khác nhau"*. Ba trụ chỉ so sánh được với nhau khi **cả ba đo trên cùng một vật**. Niêm phong là thứ tạo ra "cùng một vật" đó. |
| **WHO** | **Ghi:** Student **Leader** (upload, finalize, unfinalize, khai repository). **Admin** quản lý danh mục tag (`FR-EVD-06`, **chỉ deactivate**). **Hệ thống** niêm phong (`FR-EVD-05`). **Đọc:** Leader, thành viên, GVHD (thấy cả bản nháp), hội đồng (**chỉ bộ đã `Sealed`** — `BR-24`). |
| **WHEN** | Upload/finalize/unfinalize: **chỉ khi `Draft`/`Finalized` và TRƯỚC `LockAt`**. `LockAt` = **00:00 (UTC+7) ngày buổi chấm của nhóm, trừ `FinalizeCutoffHours` của mốc** (`BR-18`). Sau niêm phong: **không gì đổi được, kể cả khi buổi chấm bị dời sang slot muộn hơn** (`BR-19`). |
| **WHERE** | **Bảng:** `ArtifactTypes` · `Submissions` · `SubmissionArtifacts` · `TeamRepositories`. **Code:** `Application/Evidence/*`, `SubmissionWriteGuard.cs`, `EvidenceAccess.cs`, `IArtifactStore`, `IGitHubRepositoryClient`, job niêm phong `SubmissionSealer`. |
| **HOW** | Leader upload từng tag → hệ thống tự gán `Version = max + 1` → Leader finalize (khoá tài liệu, **chưa khoá commit**) → tại `LockAt` job 5 phút niêm phong: chốt bản mới nhất của mỗi tag + chụp `HEAD SHA` của default branch → kích hoạt snapshot ANL và hồ sơ minh chứng. |

### 6.2 Entity và properties

**`Submissions`** (`TeamId` + `RoundId`) — **một bộ minh chứng cho một nhóm ở một mốc**:

| Property | Ý nghĩa / bẫy |
| --- | --- |
| `Status` | `Draft → Finalized → Sealed` |
| `IsAutoFinalized` | Bộ còn `Draft` lúc `LockAt` vẫn bị niêm phong, kèm cờ này |
| `IsIncomplete` | ⚠ **Một CỜ, không phải một trạng thái.** Bật khi thiếu tag bắt buộc hoặc không nộp gì. Nhóm **vẫn giữ buổi chấm**; các nhận định về nộp bài nhận quan sát Industry **không đạt** từ luật dẫn xuất |
| `LockAt` | Suy ra từ ngày buổi chấm — **vì vậy cửa sổ nộp bài không mở trước khi có lịch** |
| `FinalizedAt`, `FinalizedByStudentId` | Xoá khi unfinalize |
| `SealedAt` | **Thời điểm khoá 1 và khoá 2** (`BR-18`, `BR-40`) |
| `CommitSha` | Commit được chấm. `null` nếu GitHub lỗi lúc niêm phong — **lỗi GitHub KHÔNG chặn niêm phong** (`NFR-10`) |
| `RowVersion` | Concurrency token — job niêm phong là **idempotent**, chạy lại bao nhiêu lần cũng được |

**`SubmissionArtifacts`** (`SubmissionId` + `ArtifactTypeCode` + `Version`) — **append-only**:

`FileName`, `StorageKey` hoặc `ExternalUrl`, `ContentType`, `SizeBytes`, `Sha256`, `ChangeNote`,
`UploadedByStudentId`.

`BR-17`: **upload một tag mỗi lần**, `Version` = bản cao nhất của tag đó **+ 1**, gán **dưới row lock của
`Submissions`**. Bản cũ **được giữ lại** — không ai xoá bằng chứng.

`NFR-07`: chấp nhận `pdf` `docx` `pptx` `xlsx` `md` `zip`, ≤ 50 MB, **kiểm kiểu bằng chữ ký file** chứ
không bằng phần mở rộng. ⚠ `docx`/`pptx`/`xlsx`/`zip` dùng **cùng chữ ký `PK`** nên không tách được —
mục tiêu của `NFR-07` là chặn file thực thi đổi tên, không phải phân loại ba biến thể của một container.

**`TeamRepositories`** (`Provider` + `Owner` + `Name`): `DefaultBranch`, `IsActive`
(**một repository active mỗi nhóm**), `LastSyncedAt`, `RegisteredByStudentId`.

⚠ **Hiện dùng personal access token tĩnh**, chưa phải GitHub App như `FR-EVD-07` yêu cầu — repository
riêng tư chỉ đọc được nếu token có quyền. Hợp đồng `IGitHubRepositoryClient` giữ nguyên khi chuyển sang
GitHub App (SRS §5.4 #11).

### 6.3 Workflow: upload → finalize → niêm phong

```mermaid
sequenceDiagram
    participant LDR as Leader
    participant API as TriAssess
    participant JOB as Job niêm phong (5 phút)
    participant GH as GitHub API

    LDR->>API: POST .../submission/artifacts (tag=Report3, file)
    API->>API: row lock Submissions<br/>Version = max(tag) + 1<br/>lưu SHA-256, size, kiểm chữ ký file
    LDR->>API: POST /submissions/{id}/finalize
    API-->>LDR: Cảnh báo tag bắt buộc còn thiếu<br/>(KHÔNG chặn — MSG-EVD-03)
    Note over API: Status = Finalized. CHỈ khoá tài liệu.<br/>Commit chưa chốt.
    LDR->>API: POST .../unfinalize (bao nhiêu lần cũng được, trước LockAt)

    JOB->>API: Quét Submissions có LockAt <= now, chưa Sealed
    JOB->>GH: Lấy HEAD SHA của default branch
    GH--xJOB: (nếu lỗi → bỏ qua, KHÔNG chặn)
    JOB->>API: Status = Sealed, SealedAt, CommitSha<br/>IsIncomplete nếu thiếu tag bắt buộc<br/>IsAutoFinalized nếu còn Draft
    Note over API: KHOÁ 1 (nhóm) + KHOÁ 2 (trụ Internal của GVHD)
    JOB->>API: Mở đường cho snapshot ANL + hồ sơ minh chứng OBS
```

### 6.4 Ba bẫy của EVD

1. **`finalize` ≠ `seal`.** `finalize` là *nhóm nói đã xong*, khoá **tài liệu**, và **gỡ lại được**.
   `seal` là *hệ thống chốt*, khoá **cả tài liệu và commit**, **không gỡ được**. Nhóm finalize/unfinalize
   bao nhiêu lần cũng được trước `LockAt`.
2. **Thiếu tài liệu không làm mất buổi chấm.** `IsIncomplete` chỉ là cờ; nhóm vẫn ra hội đồng và bị
   trượt các nhận định về nộp bài. Đây là lựa chọn nghiệp vụ, không phải bug.
3. **`FR-EVD-05` là job nền, KHÔNG có endpoint.** Chạy mỗi 5 phút, **idempotent**, **tự bù** sau khi
   server khởi động lại, **bỏ qua** lượt đã `Cancelled`. Đừng tìm `POST /seal`.

---

## 7. OBS — Council Session & Observations (11 FR, 26 endpoint)

**Tài liệu gốc:** `docs/srs/17-fr-obs.md` · `docs/api/obs.md` · Report 4 §2.3 bảng 42–48

### 7.1 Sáu câu hỏi

| | |
| --- | --- |
| **WHAT** | Module **người ghi nhận xét của mình**: GVHD ghi trụ Internal + điểm OGA; hội đồng mở buổi chấm, điểm danh, ghi kết quả demo, ghi lỗi, ghi trụ External, viết biên bản; và **bấm khoá đánh giá**. |
| **WHY** | Không có module này thì **không có gì để so với công cụ**, và hệ thống trở thành "AI chấm điểm" — đúng thứ mà `BR-08` (*người quyết định, công cụ chỉ cấp bằng chứng*) và `BR-22` (*AI đánh giá sản phẩm, không đánh giá sinh viên*) tồn tại để ngăn. Nó cũng là nơi hiện thực **blind-then-reveal**, cơ chế chống thiên lệch neo (anchoring bias) của cả đề tài. |
| **WHO** | **Ba nhóm chủ sở hữu khác nhau, không suy ra được từ nhau:** <br/>• **GVHD của nhóm** → `FR-OBS-01` (trụ Internal), `FR-OBS-03` (OGA) <br/>• **Leader của nhóm** → `FR-OBS-02` (bảng đóng góp) <br/>• **Thành viên hội đồng của LƯỢT đó** → `FR-OBS-04`…`07`, `10`, `11` — và **vai cụ thể** còn quyết định ai mở/khoá/đóng buổi và ai sửa được dòng biên bản của người khác |
| **WHEN** | Trụ Internal: **trước `LockAt`**, chỉ đọc sau niêm phong (`BR-40`). Trụ External: trong buổi chấm; sau `JudgmentLockedAt` mọi lần sửa **giữ `InitialValue`** và **đòi ghi chú**. OGA: Report 1–6 tới khi buổi Hội đồng 1.1 bắt đầu, Report 7 tới khi buổi 1.2 bắt đầu. Biên bản: chỉ đọc khi lượt `Completed` hoặc quyết định `Approved`. |
| **WHERE** | **Bảng:** `ClaimObservations` · `ContributionDeclarations` · `OgaScores` · `DemoIssues` · `AttendanceRecords` · `SessionMinuteEntries`. **Code:** `Application/Observations/*`, `ObservationAccess.cs` (ba cửa phân quyền), `ManualJudgmentWriter.cs` (**đường ghi DUY NHẤT** của hai trụ ghi tay), `ClaimSlotReader.cs`. |
| **HOW** | Xem workflow §7.4. |

### 7.2 Entity và properties

**`ClaimObservations`** — bảng **quan trọng nhất** của toàn hệ thống về mặt dữ liệu nghiên cứu:

| Property | Ý nghĩa / bẫy |
| --- | --- |
| `TeamId` + `RoundId` + `ClaimDefinitionId` + `StudentId` + `Source` | Khoá nghiệp vụ. `StudentId = null` → quan sát **cấp nhóm** |
| `Source` | `Internal` / `External` / `Industry` |
| `Origin` | `Manual` / `Derived` |
| `Status` | `Declared` (nhóm khai, chưa chốt) · `Confirmed` (GVHD xác nhận) · `Recorded` (đã ghi) · `Unavailable` (**nguồn đã chạy nhưng không có số liệu** — `BR-34`) |
| `Value` | Giá trị đã mã hoá theo thang chung. `null` ⇔ `Unavailable` |
| **`InitialValue`** | ⚠ **Giá trị của trụ External tại đúng lúc khoá đánh giá.** Chỉ cột này đo được RQ2. Mọi lần sửa sau khoá **không được ghi đè nó** |
| `Note` | **Bắt buộc** khi sửa sau khoá |
| `EvidenceRefs` | Tham chiếu minh chứng — phục vụ "ba cú click tới bằng chứng" (`NFR-14`) |
| `RecordedByUserId` | `null` với dòng `Derived` |
| `ConfirmedByLecturerId`, `ConfirmedAt` | Dấu vết GVHD xác nhận khai báo của nhóm |
| `AiRunId`, `SnapshotId` | Dòng `Derived` trỏ về **đúng lần chạy AI / snapshot** đã cho giá trị. Từ 2026-12-04 cả hai là **khoá ngoại thật** (`OnDelete(Restrict)`, migration `UseCaseAndObservationProvenanceForeignKeys`): xoá một lần chạy AI mà còn nhận định trỏ về nó thì **database chặn** — một kết luận phải luôn truy được nguồn. `UseCases.AiRunId` cũng vậy |
| `RowVersion` | Chống ghi đè khi hai phản biện ghi cùng lúc |

> **`Declared` vs `Recorded` không phải chuyện thẩm mỹ.** `ClaimObservationFact` đưa vào TRI-2 **không
> mang trạng thái**, nên phía gọi **phải lọc bỏ dòng `Declared`** trước khi gọi `Compute`. Một dòng nhóm
> tự khai mà chưa ai chốt không được đi vào kết quả như một trụ hợp lệ.

**`ContributionDeclarations`** (`TeamId` + `RoundId` + `StudentId`): `RoleTitle`, `DevelopmentWork`,
`DocumentationWork`, **`OwnedPaths`**, `ManHours`, `SharePercent` (**tổng = 100**),
`SupervisorConfirmedAt`.

⚠ **`OwnedPaths` là danh sách glob pattern**, và nó là đầu vào của metric `owned_path_commit_share`
(nhận định `A1`). Nói cách khác: *sinh viên tự khai mình phụ trách những đường dẫn nào, rồi Analytics
Engine kiểm xem commit trong những đường dẫn đó có thật là của người đó không.* Đây là một trong những
phép đối chiếu sắc nhất của hệ thống.

**`OgaScores`** (`TeamId` + `StudentId` + `ReportNo`): điểm 0–10 của từng phần, do GVHD nhập.
`BR-36`: **OGA hiện tại = Σ(trọng số × điểm) / Σ(trọng số)** trên các phần **đã chấm**, và mọi phần phải
≥ 2. Nuôi ba nhận định cá nhân `A3`, `S1`, `B5`.

**`DemoIssues`** (`ReviewSessionId` + `Sequence`): `Severity` (`Minor` / `LogicError` / `ShowStopper`),
`Title`, `StepsToReproduce`, `ScreenshotStorageKey`, `WorkflowId`, `RecordedByLecturerId`.
**Đếm số lỗi nuôi `B3`** (≤ 3 lỗi logic) và **`B4`** (≤ 1 show-stopper).

**`AttendanceRecords`** (`ReviewSessionId` + `StudentId`): `IsPresent`, `AbsenceReason` (tuỳ chọn),
`RecordedByLecturerId`. Nuôi nhận định `C5`. **Điểm danh là điều kiện để ĐÓNG buổi.**

**`SessionMinuteEntries`** (`ReviewSessionId` + `Sequence`): `Content`, `AuthorUserId`,
`LastEditedByUserId`, `DeletedAt` + `DeletedByUserId` (**soft delete**), `RowVersion`.

| Ai | Được làm gì với dòng biên bản |
| --- | --- |
| Thành viên hội đồng của lượt | Thêm · sửa · xoá **dòng của chính mình** |
| Chair, Secretary | Sửa · xoá **mọi dòng** — và mỗi lần sửa ghi lại ai sửa |

Hai người sửa cùng một dòng: **người thứ hai bị TỪ CHỐI kèm nội dung hiện tại**, không bao giờ bị ghi đè
âm thầm (`RowVersion` + `MSG-OBS-02`).

### 7.3 Năm cửa phân quyền của OBS — ba cửa chủ sở hữu + hai cửa phụ

`ObservationAccess` có **ba cửa chủ sở hữu** (`/CLAUDE.md` §6 đếm ba cửa này), **hai cửa phụ** và **hai
phép kiểm trạng thái**, vì OBS có nhiều chủ sở hữu hơn bất kỳ module nào:

```
# ba cửa CHỦ SỞ HỮU — "ai được ghi"
EnsureTeamSupervisorAsync     → FR-OBS-01, FR-OBS-03   (GVHD của nhóm)
EnsureTeamLeaderAsync         → FR-OBS-02              (Leader của nhóm)
EnsureCouncilMemberAsync      → FR-OBS-04…07, 11       (trả về (UserId, CouncilRole), KHÔNG trả bool)

# hai cửa PHỤ — dựng trên ba cửa trên
EnsureCanControlSessionAsync  → FR-OBS-10              (mở / khoá / đóng buổi)
EnsureCanReadTeamRecordsAsync → các đường ĐỌC

# hai phép kiểm TRẠNG THÁI — không phải phân quyền, nên KHÔNG trả 403
EnsureNotSealed               → BR-40                  (423 OBSERVATION_SEALED)
EnsureIndustryVisible         → BR-31                  (403 FORBIDDEN_BEFORE_JUDGMENT_LOCK)
```

`EnsureCouncilMemberAsync` trả về **vai**, không trả `bool`, vì `FR-OBS-10`, `FR-OBS-11` và `FR-TRI-13`
đều hỏi *ở vai nào*; một hàm trả `bool` sẽ buộc từng chỗ truy vấn lại `CouncilMembers`.

**Niêm phong là một cửa RIÊNG, không phải một phần của phân quyền** (`BR-40`): GVHD vẫn đúng người, chỉ
là dữ liệu đã đóng. Vì vậy nó trả **`423 OBSERVATION_SEALED`** chứ không phải `403` — frontend hiện
*"đã khoá"* thay vì *"bạn không có quyền"*.

### 7.4 Workflow: một buổi hội đồng, từ mở tới khoá

```mermaid
sequenceDiagram
    participant SUP as GVHD
    participant CHR as Chair
    participant SEC as Thư ký / Phản biện
    participant SYS as Hệ thống

    Note over SUP,SYS: TRƯỚC LockAt — trụ Internal
    SUP->>SYS: PUT .../internal-judgments (mức + ghi chú)
    SUP->>SYS: POST .../contributions/confirm
    SUP->>SYS: PUT /teams/{id}/oga-scores
    Note over SYS: LockAt → Sealed → KHOÁ 2:<br/>GVHD không sửa Internal được nữa (BR-40)

    Note over CHR,SYS: BUỔI CHẤM — trụ External
    CHR->>SYS: POST /review-sessions/{id}/open
    SYS->>SYS: Kiểm: bộ minh chứng đã Sealed<br/>+ người gọi là thành viên hội đồng của lượt<br/>→ Status = InProgress
    SEC->>SYS: PUT .../attendance
    SEC->>SYS: PUT .../demo-results (+ kiểm 3 use case ngẫu nhiên)
    SYS-->>SEC: Cảnh báo nếu demo SHA != CommitSha đã niêm phong (BR-42)
    SEC->>SYS: POST .../demo-issues (severity)
    CHR->>SYS: PUT .../external-judgments
    Note over CHR,SEC: Suốt buổi: GET/POST .../minutes — nhiều người viết song song

    CHR->>SYS: POST /review-sessions/{id}/lock-judgments
    SYS->>SYS: 1. Ghi JudgmentLockedAt<br/>2. CHỤP InitialValue của MỌI quan sát External ghi tay<br/>3. MỞ bằng chứng Industry (ANL + AI)<br/>4. Gọi TRI-2 tính ClaimResults
    Note over SYS: KHOÁ 3 (BR-31). Từ đây hội đồng thấy hết,<br/>nhưng mọi lần sửa giữ InitialValue + đòi ghi chú.<br/>Hội đồng 1.2: chấm điểm CHỈ MỞ sau bước này.

    CHR->>SYS: POST /review-sessions/{id}/close
    SYS->>SYS: Kiểm: đã điểm danh + đã khoá đánh giá<br/>→ Status = Completed (KHÔNG mở lại được)
```

**Ai được mở/khoá/đóng buổi:**

| Loại mốc | Ai |
| --- | --- |
| Có Chair (eligibility, defense, second defense) | **chỉ Chair** |
| Review 1, Review 2 (không có Chair) | **bất kỳ thành viên hội đồng**, và hành động được ghi tên người đó |

### 7.5 Bốn bẫy của OBS

1. **`lock-judgments` làm BỐN việc, không một.** Ghi thời điểm → **chụp `InitialValue`** → mở bằng chứng
   Industry → gọi TRI-2. Bỏ bước 2 là mất dữ liệu RQ2; bỏ bước 3 là phá `BR-31`.
2. **`FR-OBS-05` chọn "3 use case ngẫu nhiên" nhưng phép chọn là TẤT ĐỊNH theo lượt.**
   `DemoTransactionCheck.Select` trộn bằng hàm băm của `(ReviewSessionId, UseCaseId)` — **không dùng
   `HashCode`**, vì .NET gieo lại nó mỗi lần chạy tiến trình, nên bộ ba sẽ đổi sau mỗi lần khởi động
   server. "Ngẫu nhiên" ở đây nghĩa là *nhóm không đoán trước được*, **không** phải *mỗi lần mở màn hình
   lại một bộ khác*.
3. **`FR-OBS-11` còn thiếu HAI thứ, không một.**
   - **Kênh realtime (SignalR hub).** Mọi đường **ghi** biên bản đã qua REST đúng thiết kế, nhưng client
     phải tự nạp lại để thấy dòng của người khác → **ngưỡng 2 giây của `NFR-03` chưa đạt**. Khi dựng hub:
     `JoinSession` **phải gọi `EnsureCouncilMemberOfSessionAsync` tường minh** — hub **không** đi qua
     middleware của controller.
   - **Điều kiện khoá thứ hai: *"quyết định của mốc đã `Approved`"*** (xác nhận 2026-12-04).
     `SessionMinuteEntry.IsEditable` chỉ cho ghi khi lượt ở `Scheduled` hoặc `InProgress`, và **trạng thái
     lượt KHÔNG che được điều kiện này**: `SignDecisionCommandHandler` và `PublishDecisionCommandHandler`
     chỉ lọc lượt `Status != Cancelled`, nên một quyết định ký và duyệt được **trong khi lượt còn
     `InProgress`** — tức biên bản vẫn ghi được sau khi quyết định đã `Approved`. Luật này chỉ **siết**
     nên thiếu nó không mở quyền cho ai, nhưng nó là một tiêu chí chấp nhận chưa đạt. Khi làm: phép kiểm
     phải đặt ở **Application** — chỗ truy vấn được `MilestoneDecisions`; **đừng nối database vào Domain**
     để làm nó.
4. **`FR-OBS-09` (điều kiện cá nhân) có mã lý do `insufficient_data` RIÊNG.** "Chưa có dữ liệu" không
   phải "không đạt" — gộp lại sẽ làm sinh viên nhận cảnh báo trượt chỉ vì GVHD chưa nhập xong.

---

## 8. ANL — Analytics Engine (4 FR, 5 endpoint)

**Tài liệu gốc:** `docs/srs/19-fr-anl.md` · `docs/api/anl.md` · Report 4 §2.3 bảng 53–57

### 8.1 Sáu câu hỏi

| | |
| --- | --- |
| **WHAT** | Module **đo** repository: đồng bộ commit và pull request, chụp snapshot tại commit đã niêm phong, tính ra các con số (tỉ lệ commit từng người, mức dồn commit vào tuần cuối, tỉ lệ PR được review, độ phủ dòng), và gửi cảnh báo sớm. |
| **WHY** | **Nó tất định và KHÔNG dùng AI** — đó là lý do nó đứng được làm bằng chứng trước hội đồng. Cùng một input luôn cho cùng một output, nên một con số nó đưa ra có thể bị chất vấn và kiểm lại. Nếu nó dùng LLM thì nó mất đúng tính chất này. |
| **WHO** | **Chạy:** hệ thống (job 6 giờ + job snapshot). **Đồng bộ theo yêu cầu:** GVHD, PM. **Đọc dashboard:** PM/Admin (mọi nhóm, mọi lúc) · GVHD của nhóm (**suốt kỳ, có chủ ý**) · thành viên nhóm (**chỉ nhóm mình**) · thành viên hội đồng (**bị chặn tới khi khoá đánh giá**). |
| **WHEN** | Đồng bộ: **mỗi 6 giờ** + theo yêu cầu, **incremental**, biết tránh rate limit. Snapshot: sau khi `Submissions` chuyển `Sealed` — job quét mỗi 5 phút theo điều kiện *"đã `Sealed` mà chưa có snapshot `Succeeded`"*. |
| **WHERE** | **Bảng:** `MetricDefinitions` · `RepoCommits` · `RepoCommitFiles` · `RepoPullRequests` · `AnalyticsSnapshots` · `MetricValues`. **Code:** `Application/Analytics/*`, `AnalyticsAccess.cs`, `Domain/Analytics/ContributionMetrics.cs`, `Domain/Analytics/EarlyWarningRules.cs`. |
| **HOW** | GitHub → `RepoCommits` + `RepoCommitFiles` + `RepoPullRequests` → tại niêm phong tạo `AnalyticsSnapshots` → tính `MetricValues` (theo nhóm và theo từng sinh viên) → `DerivedObservationEngine` đọc `MetricValues` của snapshot mới nhất → quan sát Industry. |

### 8.2 Entity và properties

**`MetricDefinitions`** (khoá chính là `Key`) — **danh mục phép đo, seed 6 dòng**:

| Property | Ý nghĩa |
| --- | --- |
| `Key` | `commit_share`, `owned_path_commit_share`, `commit_week_concentration`, `active_weeks`, `pr_review_ratio`, `line_coverage` |
| `Name`, `Unit`, `Description` | Định nghĩa công bố — theo ISO/IEC/IEEE 15939 |
| `Provider` | `GitHub` / `SonarQube` / `Coverage` |
| `Scope` | `Team` / `Student` |
| `HigherIsBetter` | Chiều tốt — để dashboard vẽ đúng hướng |

⚠ **`line_coverage` và mọi metric SonarQube hiện CHƯA CÓ DỮ LIỆU** — SonarQube chưa nối và chưa có đường
nhận báo cáo Cobertura XML của CI. `AnalyticsQueryDefaults.QualityProviders` đã lọc theo provider nên
metric mới tự vào dashboard khi nối xong.

**`RepoCommits`** (`RepositoryId` + `Sha`): `AuthorLogin`, `AuthorEmail`, `CommittedAt`, `Additions`,
`Deletions`, **`IsMerge`**, `Message`.

> **`IsMerge` là cột quyết định tính đúng của mọi metric đóng góp.** `FR-ANL-03` nói rõ *merge commit bị
> loại*, vì một merge commit không phản ánh công sức viết code nhưng lại làm phồng số commit của người
> bấm merge (thường là leader).

**`RepoCommitFiles`** (`RepositoryId` + `Sha` + `Path`) — bảng **được thêm trong lúc hiện thực**
`FR-ANL-01`, và Report 4 ghi lý do: *không có nó thì nhận định `A1` không tính được chút nào*, vì
`RepoCommits` chỉ lưu số dòng, **không bao giờ nói commit đó sửa file nào**. Đây là bảng mà
`OwnedPaths` (glob của sinh viên) được đối chiếu với.

**`RepoPullRequests`** (`RepositoryId` + `Number`): `Title`, `AuthorLogin`, `State`, `ReviewCount`,
`CommentCount`, `CreatedAt`, `MergedAt`, `ClosedAt`, `SyncedAt`.

**`AnalyticsSnapshots`** (`RepositoryId` + `CommitSha` + `CollectedAt`): `SubmissionId` (**chỉ có khi
chụp tại niêm phong**), `Status`, `ToolVersions` (**phiên bản công cụ — để sau này tái lập được con
số**), `ErrorMessage`.

**`MetricValues`** (`SnapshotId` + `MetricKey` + `StudentId`): `Value`. `StudentId = null` → giá trị
**cấp nhóm**.

### 8.3 Sáu metric và nhận định chúng nuôi

| Metric | Công thức (rút gọn) | Nuôi nhận định |
| --- | --- | --- |
| `commit_share` | % commit không-merge của từng sinh viên | `C4`, `R2-05` |
| `owned_path_commit_share` | % commit của chính người đó **trong các đường dẫn họ khai phụ trách** | **`A1`** |
| `commit_week_concentration` | % commit rơi vào **3 tuần cuối** trước niêm phong | `TC2` |
| `active_weeks` | Số tuần có commit, tính từ tuần 1 | `TC2`, cảnh báo sớm |
| `pr_review_ratio` | % PR có ít nhất một review | `TC2` (tham khảo) |
| `line_coverage` | Độ phủ dòng từ CI của nhóm | `TC5` (tham khảo) |

Mọi giá trị làm tròn **4 chữ số thập phân** — đúng bằng `decimal(18,4)` của cột
(`ContributionMetrics.ValueDecimals`).

### 8.4 Bốn luật cảnh báo sớm (`FR-ANL-04`)

| Khoá | Phát hiện gì | Nuôi nhận định |
| --- | --- | --- |
| `commits_concentrated_on_one_person` | Commit dồn vào một người — mâu thuẫn với bảng đóng góp đã khai | `C4`, `A1` |
| `commits_concentrated_in_last_weeks` | Commit dồn vào những tuần cuối | `TC2` |
| `not_enough_medium_use_cases` | Chưa đủ use case cỡ trung đã hoàn thành | `B2` |
| `declared_share_gap` | Tỉ lệ khai lệch tỉ lệ commit thật | `C4`, `R2-05` |

Cảnh báo gửi **GVHD và nhóm trước mỗi mốc** — mục đích là **formative** (để sửa còn kịp), không phải để
trừ điểm.

### 8.5 Ba bẫy của ANL

1. **`AnalyticsAccess` là chỗ DUY NHẤT trong hệ thống hiện thực lớp thứ ba của `NFR-05`** (`BR-31`), với
   **ba mã lỗi không gộp**: người không liên quan → `404` (id là số tuần tự, không ai được dò sự tồn tại
   của nhóm khác); đúng role sai phân công → `403 FORBIDDEN_ASSIGNMENT`; đúng cả hai nhưng chưa tới lúc →
   `403 FORBIDDEN_BEFORE_JUDGMENT_LOCK`. `NFR-05` đòi test phủ **cả ba**.
2. **GVHD KHÔNG chịu `BR-31`, và đó là CHỦ Ý.** `FR-ANL-03` ghi nguyên văn *"supervisors see it throughout
   the term on purpose (formative), because the Internal pillar is locked at sealing (BR-40)"*. Trụ
   Internal của họ đã đóng ở lúc niêm phong, nên họ thấy số liệu Industry sau đó không làm hỏng tính độc
   lập của ba trụ.
3. **Snapshot xuất hiện SAU niêm phong vài phút, không tức thì.** Vì vậy
   `GET /submissions/{id}/analytics-snapshot` có mã riêng `ANALYTICS_SNAPSHOT_NOT_AVAILABLE` nói *"đang
   chụp"*. Giữ nguyên cách job độc lập: nó **tự bù** sau khởi động lại và **tự thử lại** bộ `Failed` —
   hai tính chất mà cách "đẩy việc ngay lúc niêm phong" không có.

---

## 9. AI — AI Assessment (5 FR, 9 endpoint)

**Tài liệu gốc:** `docs/srs/18-fr-ai.md` · `docs/api/ai.md` · Report 4 §2.3 bảng 50–52

### 9.1 Sáu câu hỏi

| | |
| --- | --- |
| **WHAT** | Module gọi LLM để **đối chiếu tài liệu với mã nguồn** trên bộ minh chứng đã niêm phong, trả về một kết quả cho mỗi nhận định (giá trị + độ tin cậy + lý giải + **ít nhất một vị trí bằng chứng**) và một danh sách **nhận xét** (finding) mà người phải xác nhận hoặc bỏ. |
| **WHY** | AI ở đây là **tư vấn, không phải người chấm** (`BR-08`). Nó làm được một việc mà người không làm kịp trong 45 phút: đọc hết SRS, SDD và mã nguồn rồi chỉ ra chỗ lệch. Nhưng **mọi nhận xét đều phải được một người xác nhận hoặc bỏ** (`FR-AI-04`) — và chính tỉ lệ xác nhận/bỏ đó là thước đo precision của `NFR-22`. |
| **WHO** | **Kích hoạt:** GVHD **và** thành viên hội đồng — cả hai, bất cứ lúc nào sau niêm phong. **Xác nhận/bỏ nhận xét:** GVHD bất cứ lúc nào; hội đồng **chỉ sau khoá đánh giá**. **Bật/tắt AI theo kỳ:** Admin (`FR-AI-05`). |
| **WHEN** | **Chỉ trên bộ đã `Sealed`** (`BR-14`) và **chỉ khi AI đang bật cho kỳ đó**. Lần chạy `Succeeded` có cùng `(submission, model, promptVersion)` được **dùng lại** trừ khi buộc chạy lại. |
| **WHERE** | **Bảng:** `AiAssessmentRuns` · `AiClaimResults` · `AiFindings`. **Code:** `Application/AiAssessment/*`, `AiAccess.cs`, `AiPromptBuilder.cs` (**`Scrub` là chỗ DUY NHẤT lọc email và mã sinh viên** — `NFR-26`). |
| **HOW** | Người bấm chạy → `Queued` → worker trích **cấu trúc code bằng phép tất định trước**, rồi LLM chỉ việc **đối chiếu tài liệu với danh sách đã trích** → output phải khớp **JSON schema**, sai schema thì `Failed` → `AiClaimResults` + `AiFindings` → `DerivedObservationEngine` đọc kết quả của lần `Succeeded` gần nhất → quan sát Industry. |

### 9.2 Entity và properties

**`AiAssessmentRuns`** (`SubmissionId` + `StartedAt`):

| Property | Ý nghĩa / bẫy |
| --- | --- |
| `CommitSha` | Commit được phân tích — **bằng `Submissions.CommitSha`** |
| `Model`, `PromptVersion` | ⚠ **Hai cột này là phần của khoá dùng-lại**: đổi prompt là đổi kết quả, nên không được coi hai lần chạy khác prompt là cùng một lần |
| `Status` | `Queued → Running → Succeeded` / `Failed` |
| `TriggeredByUserId` | Người bấm — **không phải** người chịu trách nhiệm về kết quả |
| `PromptTokens`, `CompletionTokens`, `EstimatedCostUsd` | Hạn mức ngân sách theo mốc (`NFR-27`) chặn lần chạy mới khi vượt |
| `RequestLog`, `Error` | Dấu vết để tái lập |

**`AiClaimResults`** (`RunId` + `ClaimDefinitionId`):

| Property | Ý nghĩa |
| --- | --- |
| `Value` | Giá trị trên thang chung — `null` nghĩa là AI **không kết luận được** |
| `Confidence` | Độ tin cậy do model khai |
| `Rationale` | Lý giải — hiện cho người đọc, **không** đưa vào phép tính |
| `EvidenceLocations` | ⚠ **Bắt buộc ít nhất một vị trí.** Một kết luận AI không chỉ được chỗ nào trong tài liệu/code là một kết luận không kiểm được |
| `IsAiGenerated` | Luôn `true` — nhãn bắt buộc hiển thị |

**`AiFindings`** (`RunId` + `Sequence`):

| Property | Ý nghĩa |
| --- | --- |
| `FindingType` | `DocCodeInconsistency` / `Risk` / `Recommendation` |
| `Severity` | Mức nghiêm trọng |
| `Title`, `Detail`, `Evidence` | Nội dung + bằng chứng |
| `Status` | `Open → Confirmed` / `Dismissed` |
| `ReviewedByUserId`, `ReviewedAt`, `ReviewNote` | **Ai đã phán và khi nào** — dữ liệu đo precision của `NFR-22` |

### 9.3 Sáu phép kiểm của AI

| `CheckKey` | Kiểm gì | Nuôi nhận định |
| --- | --- | --- |
| `ai.usecase_transaction_count` | Đếm use case và transaction trong Report 3 | `B2` |
| `ai.usecase_code_found` | Tìm code cho từng use case tại commit đã niêm phong | `B1` |
| `ai.srs_product_match` | Đối chiếu SRS với sản phẩm | **`TC3`** (critical) |
| `ai.sdd_code_match` | Đối chiếu SDD với mã nguồn | `TC4` |
| `ai.test_report_credibility` | Soi dấu hiệu test report không có thật | `TC5` |
| `ai.report_language_english` | Kiểm ngôn ngữ Report 1–6 | `C1b` |

### 9.4 Bất đối xứng GVHD vs hội đồng — **cốt lõi, không phải ngoại lệ**

```mermaid
flowchart LR
    SEAL["Submission = Sealed"] --> RUN["Cả GVHD và hội đồng<br/>đều bấm chạy được"]
    RUN --> SUP["<b>GVHD</b><br/>đọc kết quả + nhận xét NGAY<br/>vì BR-40 đã đóng trụ của họ"]
    RUN --> CNC["<b>Hội đồng</b><br/>chỉ thấy status<br/>(BR-31)"]
    CNC --> LOCK["JudgmentLockedAt"]
    LOCK --> CNC2["Hội đồng thấy hết<br/>+ xác nhận/bỏ nhận xét được"]
```

`AiAccess` mang bất đối xứng này và **không handler nào được hiện thực lại nó**. Lý do: *hai khoá
`BR-40` và `BR-31` bảo vệ cùng một điều từ hai phía* — bỏ một trong hai làm ba nguồn mất tính độc lập.
Vì vậy các hàm của `AiAccess` trả về **người gọi là ai**, không trả `bool`: ba endpoint sau đó cần biết
để **che hay không che**.

### 9.5 Ba bẫy của AI

1. **AI tắt hoặc lỗi KHÔNG phải "không đạt".** `BR-34`: quan sát là `Unavailable`, nhận định được tam
   giác hoá với các trụ còn lại, hiển thị *"Insufficient evidence"* nếu thiếu nguồn bắt buộc — **không
   phạt nhóm**.
2. **`BR-22`: AI đánh giá sản phẩm, KHÔNG đánh giá sinh viên.** Hiện thực ở FWK (`ClaimSources` không cho
   nguồn `ai.*` với nhận định `Individual`), nhưng hệ quả phải nhớ ở AI: đừng tạo prompt sinh ra kết luận
   về một người.
3. **`Ai:ApiKey` để trống là mặc định ở dev** → `POST /submissions/{id}/ai-runs` trả
   `409 AI_PROVIDER_NOT_CONFIGURED`. Đây là hành vi đúng, không phải lỗi cấu hình của bạn.

---

## 10. TRI — Triangulation & Decision (14 FR, 25 action)

**Tài liệu gốc:** `docs/srs/20-fr-tri.md` · `docs/api/tri.md` · Report 4 §2.3 bảng 58–64

> **Đây là lõi của cả đề tài. 11 module kia tồn tại để cấp dữ liệu cho nó.**

### 10.1 Sáu câu hỏi

| | |
| --- | --- |
| **WHAT** | Module **gộp ba trụ thành một kết quả cho mỗi nhận định**, tính **kết luận gợi ý**, để hội đồng **chốt – ký – công bố** quyết định, theo dõi hạn sửa, chấm điểm ở mốc bảo vệ, và chuyển hạng mục trượt sang Hội đồng 2. |
| **WHY** | Ba luật của SRS §3.12, học thuộc: (1) **không có bình quân ba trụ**; (2) **đồng thuận thì giá trị External thắng** (`BR-33`); (3) **không có sự nương tay** — hội đồng chọn kết luận bằng hoặc xấu hơn gợi ý, **không bao giờ tốt hơn**, và điều này **do backend ép**, không phải do giao diện (`BR-28`). |
| **WHO** | **Hệ thống:** `FR-TRI-01` (dẫn xuất), `02` (TRI-2), `05` (gợi ý), `10` (theo dõi hạn sửa), `13` (tổng hợp điểm). **Thành viên hội đồng:** `03` (xem ma trận), `04` (chốt xung đột), `06`…`09` (nháp, action item, ký, công bố), `13` (chấm). **Leader:** `11` (trả lời action item). **Phản biện** (mốc ràng buộc) **hoặc GVHD/phản biện** (Review 1/2): `12` (xác minh). **PM:** `14` (chuyển sang Hội đồng 2). |
| **WHEN** | TRI-2 chạy **tự động mỗi khi một quan sát được ghi/dẫn xuất/sửa**, và job tính lại chạy **mỗi 5 phút**; `NFR-03` cho một nhóm **2 giây**. Chấm điểm `FR-TRI-13` **chỉ mở sau khoá đánh giá**. Job theo dõi hạn sửa chạy **mỗi 15 phút**. |
| **WHERE** | **Bảng:** `ClaimResults` · `MilestoneDecisions` · `DecisionApprovals` · `DecisionStudentOutcomes` · `ActionItems` · `DefenseScores` · `DefenseScoreAggregates` · `MilestoneCarryOvers`. **Code:** `Domain/Triangulation/TriangulationAlgorithm.cs` (**thuần, test riêng**), `Domain/Triangulation/SuggestedOutcome.cs`, `Domain/Triangulation/MilestoneOutcomes.cs`, `Application/Triangulation/Common/DerivedObservationEngine.cs`, `DecisionWriteGuard.cs`, `TriangulationAccess.cs`. |
| **HOW** | Xem §10.3 và §10.5. |

### 10.2 Entity và properties

**`ClaimResults`** (`TeamId` + `RoundId` + `ClaimDefinitionId` + `StudentId`) — **đúng một dòng cho một
nhận định ở một phạm vi**:

| Property | Ý nghĩa / bẫy |
| --- | --- |
| `Status` | `Pending` · `SingleSource` · `Consistent` · `Conflict` · `Resolved` |
| `SourceCount` | **Số trụ CÓ số liệu** — mẫu số của mọi phép đối chiếu, không đếm trụ `Unavailable` |
| `Spread` | `max − min` của các giá trị có số liệu |
| `FinalValue` | ⚠ **`null` ở `Pending` và `Conflict`** — để trống tới khi hội đồng chốt |
| `FinalValueSource` | Trụ nào đã cho giá trị cuối (`BR-33`) |
| `Verdict` | `Met` / `NeedsRevision` / `NotMet` — kết quả của **bước 7** (áp toán tử + ngưỡng) |
| `Ceiling` | Mức trần mà verdict này kéo theo; `null` khi đạt hoặc khung không khai trần |
| `InsufficientEvidence` | ⚠ Nhãn `BR-34`: ở `Pending` **vì một nguồn đã chạy mà không có số liệu**, khác hẳn *"chưa ai ghi gì"* |
| `ResolutionNote`, `ResolvedByLecturerId`, `ResolvedAt` | Dấu vết chốt xung đột (`FR-TRI-04`) |
| `AlgorithmVersion` | **`TRI-2/v1`** — ⚠ **phải tăng mỗi khi bất kỳ bước nào của `Compute` đổi**, nếu không về sau không ai giải thích được vì sao hai kỳ cho hai kết quả khác nhau trên cùng dữ liệu |
| `RowVersion` | Chống hai lần tính lại song song ghi đè nhau |

**`MilestoneDecisions`** (`TeamId` + `RoundId`):

| Property | Ý nghĩa / bẫy |
| --- | --- |
| `FrameworkId` + **`FrameworkVersion`** | ⚠ **Chép lại lúc dựng nháp, KHÔNG đọc lại từ mốc** (`FR-FWK-07`, Report 4 §2.4 rule #38). Nếu mốc sau này bị trỏ sang bản khung khác, quyết định đã dựng **vẫn giữ bản của nó** |
| `Status` | `Draft → PendingApproval → Approved → Published` |
| `Minutes` | Biên bản **đã nạp kèm tên từng tác giả** từ `SessionMinuteEntries` — đây là bước *"ai đã ghi điều đó"* của chuỗi ba cú click (`NFR-14`) |
| `SuggestedOutcome` + `SuggestedOutcomeClaimCodes` | Gợi ý của hệ thống + **danh sách nhận định gây ra đúng mức đó** |
| `FinalOutcome` | Hội đồng chọn. **Không được tốt hơn gợi ý**; xấu hơn thì đòi `OutcomeNote` |
| **`EffectiveOutcome`** | ⚠ **Cột thứ ba, và nó là cột quan trọng nhất.** Nó bằng `FinalOutcome`, **trừ khi** `FR-TRI-10` hạ nó thành `Redo` vì hạn sửa trôi qua mà còn action item bắt buộc chưa `Verified` (`BR-30`) |
| `RevisionDueAt` | **Bắt buộc** khi `PassWithRevisions` |
| `FollowUpResult` | `Completed` / `Failed` — kết quả của job theo dõi hạn sửa |
| `PreparedByLecturerId`, `SubmittedForApprovalAt`, `ApprovedAt`, `PublishedByLecturerId`, `PublishedAt` | Dấu vết đầy đủ |
| `PublishedLate` | Cờ cảnh báo PM khi vượt `DecisionPublishHours` (`BR-29`) |

**`DecisionApprovals`** (`DecisionId` + `LecturerId`): `Decision` (`Approved`/`Rejected`), `Comment`
(**bắt buộc khi từ chối**), `CouncilRole`, `SignedAt`.

> **`BR-09`: quyết định `Approved` chỉ khi MỌI thành viên ký.** Và **một lần từ chối, hoặc một lần sửa
> nội dung, XOÁ TOÀN BỘ chữ ký** — vì một chữ ký trên nội dung đã đổi không còn là chữ ký.

**`DecisionStudentOutcomes`** (`DecisionId` + `StudentId`): `SuggestedOutcome`, `FinalOutcome`,
`EffectiveOutcome`, `OutcomeNote`, `ReasonClaimCodes`, và ở mốc bảo vệ thêm `TotalScore` +
`ScoreFormulaVersion`.

> **`BR-35`: kết luận của sinh viên KHÔNG BAO GIỜ tốt hơn kết luận nhóm.**

**`ActionItems`** (`DecisionId` + `Code`): `Priority` (`Mandatory`/`Recommended`), `ClaimDefinitionId`
(tuỳ chọn), `DueAt`, `Status` (`Open → Submitted → Verified`/`Rejected`), `Response`,
`ResponseArtifactId`, `RespondedByUserId`, `VerifiedByLecturerId`, `VerificationNote`
(**bắt buộc khi từ chối**).

**`DefenseScores`** (`ReviewSessionId` + `ScoredByUserId` + `StudentId` + `ScoreComponentId`): `Score`,
`Note`. **Một ô = một thành viên cho một sinh viên trên một thành phần.** `StudentId = null` với thành
phần `ScoreScope = Team`.

**`DefenseScoreAggregates`** (`DecisionId` + `StudentId` + `ScoreComponentId`): `AverageScore`,
`MinScore`, `MaxScore`, `ScorerCount` — **lưu lại để bảng điểm đã công bố không bao giờ đổi**, dù
`DefenseScores` có thay đổi về sau.

**`MilestoneCarryOvers`** (`TargetRoundId` + `TeamId` + `StudentId` + `ItemCode`): `ItemKind`
(`Claim`/`ScoreComponent`), `ItemCode`, `Reason`, `Status`
(`Pending → Scheduled → Resolved`/`Failed`), `SourceDecisionId`, `ResolvedByDecisionId`,
`CreatedByUserId`.

### 10.3 Thuật toán TRI-2 — tám bước, và thứ tự có ý nghĩa

`Domain/Triangulation/TriangulationAlgorithm.cs`, phiên bản `TRI-2/v1`:

```mermaid
flowchart TD
    S1["<b>1.</b> Gom quan sát của<br/>(nhóm hoặc sinh viên) × mốc × nhận định<br/><i>dòng Declared đã bị lọc ở phía gọi</i>"]
    S2{"<b>2.</b> Có quan sát nào có giá trị?<br/>Có thiếu nguồn BẮT BUỘC?"}
    S3{"<b>3.</b> Chỉ MỘT nguồn?"}
    S4["<b>4.</b> So sánh: spread = max − min<br/>dung sai CHỈ áp cho Number"]
    S5{"spread > dung sai?"}
    S6["<b>Conflict</b><br/>FinalValue = null<br/>chờ hội đồng chốt"]
    S7["<b>Consistent</b><br/>FinalValue = giá trị trụ External<br/>(BR-33)"]
    S8["<b>SingleSource</b><br/>FinalValue = giá trị duy nhất"]
    SP["<b>Pending</b><br/>+ InsufficientEvidence nếu nguyên nhân là<br/>nguồn đã chạy mà không có số liệu"]
    V["<b>7.</b> Áp Comparator + Threshold<br/>→ Verdict → Ceiling<br/><b>8.</b> Lưu AlgorithmVersion"]

    S1 --> S2
    S2 -->|"không có, hoặc thiếu nguồn bắt buộc"| SP
    S2 -->|"đủ"| S3
    S3 -->|"có"| S8
    S3 -->|"không"| S4
    S4 --> S5
    S5 -->|"có"| S6
    S5 -->|"không"| S7
    S8 --> V
    S7 --> V
```

**Ba điều về thuật toán này phải thuộc:**

1. **Bước 2 phải chạy TRƯỚC bước 3.** Nếu không, một nhận định thiếu nguồn bắt buộc sẽ ra `SingleSource`
   và đi vào quyết định **như một kết quả đầy đủ**.
2. **`Conflict` không có `FinalValue`.** Chọn sẵn một trụ ở đó là *tự quyết định thay hội đồng đúng thứ
   họ phải quyết định*.
3. **Hàm `Verdict` là `public` và được DÙNG LẠI bởi `FR-TRI-04`.** Khi hội đồng chốt một `Conflict`,
   verdict và mức trần phải được tính bằng **đúng phép tính này**, không phải một bản chép tay ở handler
   giải quyết xung đột.

**Thứ tự ưu tiên khi không có trụ External** (ví dụ nhận định chỉ có Internal + Industry):
`External → Internal → phần tử đầu`. Mọi giá trị đã nằm trong dung sai nên chọn nào cũng cho cùng
verdict, **nhưng thứ tự phải tiền định** để hai lần tính cho cùng một con số.

### 10.4 `FR-TRI-01` — engine dẫn xuất, chủ sở hữu DUY NHẤT của dòng `Derived`

`DerivedObservationEngine` là **chủ sở hữu duy nhất** của các dòng `ClaimObservations` có
`Origin = Derived`. Module AI và ANL **chỉ ghi bảng của chính chúng**; lớp này **đọc ba nguồn** và quy
chúng về một dòng quan sát trên thang chung.

| Họ khoá | Đọc từ đâu |
| --- | --- |
| Rule key | Dữ liệu có cấu trúc của chính TriAssess (tag tài liệu, baseline, use case, OGA, lỗi demo, điểm danh) |
| Metric key | `MetricValues` của **snapshot gần nhất** |
| AI check key | `AiClaimResults` của **lần chạy `Succeeded` gần nhất** |

**Đặc tính quan trọng:**

- **`null` nghĩa là `Unavailable`, không phải 0.** Ví dụ thật trong code: chưa có buổi review nào thì
  `demo.logic_error_count` trả `null` — vì *"0 lỗi vì chưa demo"* khác hẳn *"0 lỗi sau khi đã demo"*, và
  `B3` là nhận định **về buổi demo**.
- **`Upsert` theo khoá nghiệp vụ, không xoá-rồi-ghi.** Xoá-rồi-ghi sinh hai dòng audit cho mỗi lần tính
  lại (`NFR-13`) và **mất `CreatedAt`** — thứ trả lời *"lần đầu công cụ nói điều này là khi nào"*.
- **Đọc MỘT LẦN gom cho cả bộ khoá.** Khung 1.1 có 25 nhận định; một truy vấn cho mỗi nhận định × mỗi
  sinh viên là hàng trăm vòng tới database, trong khi `NFR-03` cho **2 giây**.
- **Không gọi `SaveChangesAsync`** — người gọi gom nó với TRI-2 vào **một lần lưu**, nên một lỗi ở giữa
  không để lại quan sát mới mà kết quả cũ.

### 10.5 Workflow: từ khoá đánh giá tới công bố

```mermaid
sequenceDiagram
    participant SYS as Hệ thống
    participant CNC as Hội đồng
    participant CHR as Chair
    participant LDR as Leader
    participant REV as Phản biện

    Note over SYS: Ngay sau lock-judgments
    SYS->>SYS: FR-TRI-01 dẫn xuất quan sát Industry
    SYS->>SYS: FR-TRI-02 TRI-2 → ClaimResults
    SYS->>SYS: FR-TRI-05 gợi ý cho nhóm + từng sinh viên

    CNC->>SYS: GET .../triangulation-matrix
    Note over CNC: Ô Conflict được tô đậm.<br/>Mỗi ô mở được bằng chứng trong ≤3 click (NFR-14)
    CNC->>SYS: POST /claim-results/{id}/resolve (giá trị cuối + ghi chú)
    Note over SYS: Dùng LẠI TriangulationAlgorithm.Verdict<br/>BR-41: chỉ hạng mục ĐÃ XÁC MINH mới đổi giá trị External

    CHR->>SYS: POST /review-sessions/{id}/decision
    Note over SYS: CHÉP FrameworkId + FrameworkVersion<br/>NẠP biên bản kèm tên tác giả
    CHR->>SYS: PATCH /decisions/{id} (kết luận + ghi chú)
    SYS->>SYS: DecisionWriteGuard: BR-28 (không tốt hơn gợi ý)<br/>BR-35 (sinh viên không tốt hơn nhóm)
    CHR->>SYS: POST .../action-items (Mandatory/Recommended)
    CHR->>SYS: POST /decisions/{id}/submit-for-approval
    SYS->>SYS: BR-32: ở mốc ràng buộc, CHẶN nếu còn<br/>nhận định bắt buộc ở Pending hoặc Conflict

    CNC->>SYS: POST /decisions/{id}/approve (từng người)
    Note over SYS: BR-09: Approved khi MỌI người ký.<br/>Một /reject + comment → XOÁ hết chữ ký, về Draft
    CHR->>SYS: POST /decisions/{id}/publish
    SYS-->>LDR: Thông báo cho nhóm (BR-23: sinh viên thấy từ đây)
    Note over SYS: Review 2 → đóng băng demo workflow (FR-REG-09)<br/>Mốc bảo vệ → sinh bảng điểm

    LDR->>SYS: POST /action-items/{id}/responses (kèm minh chứng)
    REV->>SYS: POST /action-items/{id}/verify (hoặc /reject + ghi chú)
    SYS->>SYS: FR-TRI-10 job 15 phút, tại RevisionDueAt:<br/>mọi mục Mandatory Verified → Completed<br/>ngược lại → Failed + EffectiveOutcome = Redo (BR-30)
```

### 10.6 `FR-TRI-13` — chấm điểm Hội đồng 1.2 (mốc `ScoreMatrix`)

**Khác hẳn mốc `ClaimCeiling`:** kết quả **không** đến từ mức trần nhận định, mà từ **ma trận điểm**.

| Khía cạnh | Luật |
| --- | --- |
| **Ma trận** | thành phần điểm của khung × sinh viên của nhóm. Mỗi ô = **một thành viên** cho **một sinh viên** trên **một thành phần** |
| **Thành phần `Team`** | nhận **một** điểm cho cả nhóm |
| **Khi nào mở** | **chỉ sau khoá đánh giá** — cùng tinh thần `BR-31`, để điểm không bị neo vào bằng chứng công cụ |
| **Ai thấy gì** | trước khi đóng buổi: mỗi người **chỉ thấy và sửa điểm của mình**; **Chair thấy cả ma trận** |
| **Tổng hợp** | mỗi (sinh viên, thành phần) = **trung bình của những người đã chấm**; tổng = `Σ(trọng số × điểm) / Σ(trọng số)` **trên các thành phần đã có điểm**; lưu `ScoreFormulaVersion` |
| **Chặn gửi duyệt** | khi còn thành phần **thiếu điểm của bất kỳ thành viên nào**, hoặc còn nhận định bắt buộc ở `Pending`/`Conflict` (`BR-32`) |
| **Kết quả từng sinh viên** | `Pass` khi tổng ≥ `PassScoreThreshold` **và** không thành phần nào dưới `PassFloor`; ngược lại **`RetakeDefense2`**. `BR-35` **vẫn áp** |
| **Sau công bố** | mỗi sinh viên **chỉ thấy điểm của mình** (`BR-23`, `BR-35`) — **không** thấy điểm của bạn khác, **không** thấy điểm từng thành viên hội đồng đã cho (Report 4 §2.4 rule #47) |

⚠ **Nhận định của mốc vẫn được tính và vẫn hiện trong ma trận tam giác hoá** — điểm là *kết quả của mốc
bảo vệ*, **không phải** một điểm tổng hợp từ ba trụ.

### 10.7 `FR-TRI-14` — chuyển hạng mục trượt sang Hội đồng 2

| Khía cạnh | Luật |
| --- | --- |
| **Nguồn** | quyết định Hội đồng 1.1 **đã `Published`** với kết luận `RetakeDefense2`, **hoặc** kết quả `RetakeDefense2` ở Hội đồng 1.2 |
| **Tiêu chí dùng ở Hội đồng 2** | **tiêu chí của mốc đã trượt**, đọc từ **bản khung mà quyết định nguồn đã dùng**. Hội đồng 2 **không có khung riêng** |
| **Chuỗi bằng chứng** | bộ minh chứng đã niêm phong của mốc nguồn **vẫn truy cập được** từ hồ sơ Hội đồng 2, và **con dấu cũ không bao giờ được mở lại** (`BR-19`) |
| **Xếp lịch** | nhóm được chuyển **đăng ký slot và xếp lịch như mọi nhóm khác**; Hội đồng 2 **chỉ chấm các hạng mục được chuyển** |
| **Trạng thái** | `Pending → Scheduled → Resolved`/`Failed` |

### 10.8 Bốn bẫy của TRI

1. **Ba cột kết luận, không một:** `SuggestedOutcome` (máy tính) → `FinalOutcome` (hội đồng chọn) →
   `EffectiveOutcome` (**sau khi job theo dõi hạn sửa chạy**). Hiển thị sai cột là hiển thị sai kết quả
   học tập của một người.
2. **`MilestoneOutcomes.Rank` xếp `null` TỐT HƠN cả `Pass`** — vì nó phục vụ phép tìm mức trần thấp nhất
   của `FR-TRI-05`, nơi *"nhận định này không hạ kết luận"* phải thua mọi mức trần thật. Nhưng ở
   `DecisionWriteGuard`, `suggested = null` được **chuẩn hoá thành `Pass` TRƯỚC khi so sánh**, vì ở đó ngữ
   nghĩa ngược lại. **Đây là chỗ dễ viết sai nhất của module.**
3. **Mốc tư vấn (`OutcomeMode = None`) vẫn CÓ bản ghi quyết định** — nhưng các cột kết luận **để trống**,
   **không có** `DecisionStudentOutcomes`, và `BR-28` **không áp** (`BR-27`).
4. **`BR-41` (xác minh một phần):** khi chốt một xung đột bằng cách kiểm lại các hạng mục lệch, **chỉ
   hạng mục đã xác minh mới đổi giá trị External**; một verdict dựa vào hạng mục chưa xác minh **đòi xác
   minh hoặc một lời giải trình**.

---

## 11. Workflow xuyên module — một mốc đi từ đầu tới cuối

### 11.1 Thủ tục chung của MỌI mốc (SRS §5.5.2)

Bảy bước này **giống nhau cho cả năm loại mốc**; chỉ bước 6 khác nhau theo `OutcomeMode`.

| Bước | Mốc ở trạng thái | Việc xảy ra | Module · FR |
| --- | --- | --- | --- |
| **0. Cấu hình** | `Draft` | Khung, vai hội đồng, tag tài liệu bắt buộc, hạn; sinh slot | ACD-04, ACD-09, SCH-02 |
| **1. Xếp lịch** | `SlotRegistration` → `Scheduling` | Khai lịch rảnh, xếp lịch, áp kết quả, công bố | SCH-03…10 |
| **2. Nộp và niêm phong** | `Submission` | Upload, finalize; **niêm phong tại `LockAt`** kèm commit; cờ incomplete nếu thiếu tag | EVD-01…05, 08; OBS-08 |
| **3. Ghi nhận xét** | `Reviewing` | GVHD ghi Internal **trước niêm phong**; hội đồng mở buổi, điểm danh, demo, lỗi, External, biên bản | OBS-01…07, 10, 11 |
| **4. Khoá rồi mở bằng chứng công cụ** | `Reviewing` | **Khoá đánh giá** → chụp `InitialValue` → mở Industry → tính TRI-2 | OBS-10; TRI-01, 02; AI-01…04; ANL-03 |
| **5. Chốt xung đột** | `Reviewing` | Ma trận; giá trị cuối + ghi chú (**bắt buộc ở mốc ràng buộc**) | TRI-03, 04 |
| **6. Duyệt và công bố** | `Reviewing` → `Closed` | Nháp, ký, công bố; action item; **chấm điểm ở mốc bảo vệ**; chuyển sang mốc sau | TRI-05…09, 13, 14; REG-09 |

### 11.2 Chuỗi 5 mốc của Fall 2026 và thứ được mang theo

```mermaid
flowchart TD
    R1["<b>Review 1</b> — ScopeReview<br/>Khung SE-REVIEW-1 v1 · 11 nhận định<br/>Hội đồng: 2 Reviewer · policy Free<br/>OutcomeMode = None"]
    R2["<b>Review 2</b> — DesignReview<br/>Khung SE-REVIEW-2 v1 · 13 nhận định<br/>Hội đồng: 2 Reviewer · policy KeepAtLeastOne<br/>OutcomeMode = None"]
    C11["<b>Hội đồng 1.1</b> — EligibilityCommittee<br/>Khung SE-COMMITTEE-1.1 v1 · 25 nhận định<br/>Chair + Reviewer + Secretary · policy AllNew<br/>OutcomeMode = ClaimCeiling"]
    C12["<b>Hội đồng 1.2</b> — DefenseCommittee<br/>Khung SE-DEFENSE-1.2 v1 · ma trận điểm<br/>OutcomeMode = ScoreMatrix"]
    C2["<b>Hội đồng 2</b> — SecondDefense<br/>KHÔNG có khung riêng<br/>dùng tiêu chí của mốc đã trượt"]
    REDO["<b>Redo</b><br/>không bảo vệ trong kỳ này"]
    FU["Theo dõi hạn sửa<br/>(FR-TRI-10)"]

    R1 -->|"action item + phản hồi đã xác minh<br/>mỗi dòng Record of Changes nối tới action item<br/>GIỮ ít nhất 1 phản biện của Review 1"| R2
    R2 -->|"ĐÓNG BĂNG danh sách demo workflow<br/>→ feature bắt buộc = use case của workflow đã đóng băng"| C11
    R1 -.->|"sổ use case · bảng đóng góp · OGA Report 1–6"| C11
    C11 -->|"Pass"| C12
    C11 -->|"PassWithRevisions"| FU
    FU -->|"Completed"| C12
    FU -->|"Failed → Redo"| REDO
    C11 -->|"RetakeDefense2"| C2
    C11 -->|"Redo"| REDO
    C12 -->|"Pass → kết quả cuối"| C12
    C12 -->|"RetakeDefense2"| C2
```

**Thứ được mang theo, chính xác** (SRS §5.5.4):

| Từ | Tới | Mang theo cái gì |
| --- | --- | --- |
| Review 1 | Review 2 | Action item kèm phản hồi và kết quả xác minh; **mỗi dòng Record of Changes nối tới action item đã gây ra nó**; giữ **ít nhất một** phản biện của Review 1 |
| Review 2 | Hội đồng 1.1 | **Danh sách demo workflow đã đóng băng** lúc công bố quyết định Review 2 → *feature bắt buộc là feature của các use case trong workflow đã đóng băng* |
| Review 1–2 | Hội đồng 1.1 | Sổ use case, bảng đóng góp, điểm OGA của Report 1–6 |
| Hội đồng 1.1 | Hội đồng 1.2 | Nhóm `Pass`, hoặc `PassWithRevisions` mà theo dõi hạn sửa đã `Completed`; **kết luận của từng sinh viên** — sinh viên `Redo` **không vào** Hội đồng 1.2 |
| Hội đồng 1.1, 1.2 | Hội đồng 2 | Hạng mục trượt **kèm chuỗi bằng chứng** và **bản khung đã dùng** |
| Mọi mốc | Mốc sau, kỳ sau | **Bản khung mà mỗi quyết định đã dùng** — để kết quả cũ luôn giải thích được |

### 11.3 Ví dụ xuyên module cụ thể: nhận định `B1` của Hội đồng 1.1

Lấy **một** nhận định và theo nó qua **tất cả 8 module** — nếu bạn hiểu ví dụ này, bạn hiểu hệ thống.

> ⚠ **Các con số và cấu hình nguồn dưới đây là VÍ DỤ MINH HOẠ**, không phải dữ liệu seed thật: ngưỡng,
> dung sai và bộ nguồn của `B1` do PM khai trong khung và **SRS §5.4 #4 còn chờ GVHD chốt**. Mã nhận
> định, ngưỡng 75% và mức trần thì lấy từ `docs/srs/36-claim-catalogue.md`.

> **`B1` — "≥ 75% use case đăng ký ở Report 3 đã hoàn thành"**
> `ValueType = Number` · `Comparator = Gte` · `Threshold = 0.75` · `Tolerance = 0.05` *(ví dụ)* ·
> `Scope = Team` · `ConsequenceScope = Team` · `CeilingOnNotMet = RetakeDefense2`

| Module | Đóng góp gì vào `B1` |
| --- | --- |
| **FWK** | PM khai `B1` trong khung `SE-COMMITTEE-1.1`: kiểu số, toán tử `Gte`, ngưỡng `0.75`, dung sai, trần `RetakeDefense2`. Khai **ba nguồn**: Internal (`Derived`, `usecase.completion_rate`), External (`Manual`), Industry (`Derived`, `ai.usecase_code_found`) |
| **ACD** | PM gắn khung đó vào mốc Hội đồng 1.1 và đẩy mốc tới `Submission` |
| **REG** | Leader khai 30 use case với `RegisteredInReport3 = true` (**mẫu số**), đánh dấu 25 cái `Completed` (**tử số**); GVHD xác nhận |
| **EVD** | Tại `LockAt`, bộ tài liệu + commit được niêm phong — **tử số và mẫu số đóng băng từ đây** |
| **AI** | Chạy trên bộ đã niêm phong, với mỗi use case tìm code tại commit đó → `ai.usecase_code_found` |
| **ANL** | *(không trực tiếp cho `B1`, nhưng `RepoCommitFiles` là thứ AI dùng để biết code ở đâu)* |
| **OBS** | Phản biện ghi kết quả demo từng use case; **`BR-33`: use case chỉ tính `Completed` nếu demo pass**. Giả sử demo chỉ pass 20/30 → trụ External nói `0.667`. Chair bấm **khoá đánh giá** |
| **TRI** | `FR-TRI-01` dẫn xuất: Internal `= 25/30 = 0.833`, Industry `= 0.70` (AI chỉ tìm thấy code 21 use case). TRI-2 so sánh: spread `= 0.833 − 0.667 = 0.166 > 0.05` → **`Conflict`**, `FinalValue = null`. Hội đồng đọc bằng chứng, chốt `FinalValue = 0.667` kèm ghi chú → `Verdict = NotMet` → `Ceiling = RetakeDefense2` → gợi ý của nhóm **không thể tốt hơn** `RetakeDefense2` |

**Cái gì xảy ra nếu AI bị tắt?** Industry = `Unavailable`. TRI-2 **bỏ qua nó**, so Internal với External:
spread vẫn `0.166 > 0.05` → vẫn `Conflict`. **Nhóm không bị phạt thêm, cũng không được lợi** — đúng
`BR-34`.

**Cái gì xảy ra nếu nguồn Internal được khai `IsRequired = true` mà nhóm chưa khai use case nào?**
`usecase.completion_rate` trả `null` (**không mẫu số**), nguồn bắt buộc thiếu → `Pending` kèm
`InsufficientEvidence` → **`BR-32` chặn gửi duyệt quyết định** ở mốc ràng buộc.

---

## 12. Bảng bẫy — 20 chỗ dễ hiểu sai nhất

| # | Chỗ dễ sai | Sự thật |
| --- | --- | --- |
| 1 | `Scope` và `ConsequenceScope` | Hai câu hỏi khác nhau. Gợi ý kết luận phân nhóm theo **`ConsequenceScope`** |
| 2 | Bình quân ba trụ | **Không bao giờ.** Hai `Pass` + một `Fail` là `Conflict`, không phải `NeedsRevision` |
| 3 | `Unavailable` = 0 | **Không.** `BR-34`: bỏ qua nó, đừng phạt nhóm vì công cụ lỗi |
| 4 | Đồng thuận thì lấy trụ nào cũng được | **Không.** `BR-33` chỉ định **External**, kể cả khi các trụ bằng nhau |
| 5 | `Tolerance` áp cho mọi kiểu | **Chỉ `Number`.** `NeedsRevision` không phải `Pass` lệch 1 đơn vị |
| 6 | `finalize` = `seal` | `finalize` gỡ lại được và chỉ khoá tài liệu; `seal` khoá cả commit và không gỡ được |
| 7 | Thiếu tài liệu thì mất buổi chấm | **Không.** `IsIncomplete` là **cờ**, nhóm vẫn ra hội đồng |
| 8 | `lock-judgments` chỉ ghi một timestamp | Nó làm **bốn** việc: ghi thời điểm · chụp `InitialValue` · mở Industry · gọi TRI-2 |
| 9 | GVHD cũng bị `BR-31` | **Không**, và đó là chủ ý: trụ Internal của họ đã đóng ở niêm phong (`BR-40`) |
| 10 | Hội đồng không được bấm chạy AI trước khoá | **Được bấm**, chỉ **không đọc được** kết quả (thấy `status`) |
| 11 | Sửa khung đã `Published` | **Không được** (`BR-21`). Tạo bản mới bằng `FR-FWK-05` |
| 12 | Quyết định đọc khung từ mốc | **Không.** Nó **chép** `FrameworkId + FrameworkVersion` lúc dựng nháp |
| 13 | Một cột kết luận | **Ba cột:** `SuggestedOutcome` → `FinalOutcome` → **`EffectiveOutcome`** |
| 14 | Hội đồng chọn kết luận tốt hơn gợi ý | **Backend chặn** (`BR-28`). Xấu hơn thì đòi ghi chú |
| 15 | Mốc tư vấn không có bản ghi quyết định | **Có**, nhưng cột kết luận để trống và không có student outcome (`BR-27`) |
| 16 | `Scheduling → Submission` do PM bấm | **Tự động** khi `FR-SCH-10` công bố lịch |
| 17 | "3 use case ngẫu nhiên" đổi mỗi lần mở màn hình | **Tất định theo lượt** — cùng lượt luôn cùng bộ ba |
| 18 | Merge commit tính vào đóng góp | **Bị loại** (`FR-ANL-03`) |
| 19 | `RecordedByUserId` luôn có giá trị | **`null`** với dòng `Derived` — máy tính ra, không ai ghi |
| 20 | Sinh viên thấy kết quả ngay sau buổi chấm | **Chỉ sau khi quyết định `Published`** (`BR-23`), và chỉ thấy phần của mình |

---

## 13. Tự kiểm — trả lời được 12 câu này là đã hiểu

Dùng trong buổi review nội bộ, hoặc tự hỏi trước khi code một module.

| # | Câu hỏi | Trả lời ở |
| --- | --- | --- |
| 1 | Hệ thống phân biệt Review 1 với Hội đồng 1.1 **bằng cột nào**, và vì sao không bằng tên? | §1.1 |
| 2 | Một nhận định `Scope = Individual`, `ConsequenceScope = Team` nghĩa là gì? Kể một ví dụ thật | §1.3 |
| 3 | Hai trụ nói `Pass`, một trụ nói `Fail`. Kết quả là gì, và **ai** quyết định giá trị cuối? | §1.4, §10.3 |
| 4 | Admin tắt AI giữa kỳ. Nhóm có bị bất lợi không? Vì sao? | §1.4 (3), §9.5 (1) |
| 5 | Ba khoá là gì, xảy ra lúc nào, và khoá nào tạo ra dữ liệu của RQ2? | §1.6 |
| 6 | `finalize` khác `seal` ở đâu? Nhóm unfinalize được mấy lần? | §6.4 (1) |
| 7 | `lock-judgments` làm mấy việc? Kể hết | §7.5 (1) |
| 8 | Vì sao GVHD xem được dashboard analytics suốt kỳ mà hội đồng thì không? | §8.5 (2) |
| 9 | Nhận định bắt buộc còn ở `Conflict`. Hội đồng gửi duyệt quyết định được không? Ở mốc nào thì chỉ là cảnh báo? | `BR-32`, §10.5 |
| 10 | Nhóm `PassWithRevisions`, hạn sửa trôi qua mà còn 1 action item `Mandatory` chưa `Verified`. Cột nào đổi, đổi thành gì? | §10.2 (`EffectiveOutcome`), `BR-30` |
| 11 | Hội đồng 2 dùng tiêu chí của ai? Lấy từ đâu? | §10.7 |
| 12 | Vì sao `AlgorithmVersion` phải tăng khi sửa TRI-2? | §10.2 |

---

## 14. Phần CHƯA LÀM / CHƯA CHỐT — đọc trước khi test hoặc hứa với GVHD

Chi tiết đầy đủ ở `/CLAUDE.md` §6 và `docs/plans/be-open-issues.md`. Những mục ảnh hưởng trực tiếp tới
8 module này:

| Mục | Ảnh hưởng tới |
| --- | --- |
| **Chưa khung nào `Published`** (4 khung seed ở `Draft`, `SE-DEFENSE-1.2` chưa seed dòng nào) | Chặn `Draft → SlotRegistration` ở ACD; chặn mọi thứ phía sau khi test end-to-end |
| **`FR-OBS-11` chưa có SignalR hub** | Biên bản đồng thời: ghi được qua REST nhưng **không realtime** → `NFR-03` (2 giây) chưa đạt |
| **`FR-OBS-11` chưa kiểm điều kiện khoá thứ hai** (xác nhận 2026-12-04) | Biên bản vẫn ghi được sau khi quyết định của mốc đã `Approved` — `IsEditable` chỉ đọc trạng thái lượt. Luật này chỉ **siết**, nên thiếu nó không mở quyền cho ai → §7.5 (3) |
| **Không còn bộ dữ liệu demo** (gỡ 2026-11-30: không `DemoDataSeeder`, không khoá `Seed:DemoData`) | Mọi dữ liệu test phải **tự tạo qua API**. Seed còn đúng **bốn** thứ: Admin đầu tiên · thông báo xử lý dữ liệu v1 · khoá `ai.enabled` · 3 khung của `FR-FWK-06` (ở `Draft`). Hai vòng lặp chết khi dựng từ DB trống: `docs/plans/be-manual-test-plan.md` §B.0 |
| **`line_coverage` và metric SonarQube chưa có dữ liệu** | Nhận định `TC5` thiếu một nguồn Industry |
| **GitHub App chưa thay token tĩnh** | Repository riêng tư; xác minh GitHub username là của chính sinh viên |
| **Tag tài liệu bắt buộc theo mốc chưa chốt** (SRS §5.4 #6) | `artifact.tags_present.*` trả `Unavailable` nếu PM chưa khai |
| **`SourceRoundId` của Hội đồng 2 trỏ MỘT mốc** (SRS §5.4 #7) | Hội đồng 2 nhận hạng mục từ **hai** mốc — chưa tự nhất quán |
| **Tên `CheckKey` của `C1a` và `C3` là ĐỀ XUẤT của nhóm** (SRS §5.4 #4) | Đổi tên key = đổi dữ liệu khung, không đổi code |
| **`Archived` của khung chưa có endpoint** | Chưa ngưng dùng được một khung cho mốc mới |
| **10 module chưa chạy E2E trên SQL Server thật** (chỉ AUTH + USR đã chạy) | Mọi kết luận "chạy được" hiện dựa trên **1518** test với SQLite (1175 unit + 343 integration, 2026-12-02) |
| **Thư gửi đi chưa có hàng đợi gửi lại** | Thông báo công bố quyết định có thể mất nếu SMTP chết — `FR-RPT-04` cho 5/11 sự kiện một đường thứ hai qua `Notifications` |

---

## 15. Đọc tiếp cái gì

| Muốn gì | Đọc |
| --- | --- |
| Đặc tả chính xác một FR | `docs/srs/1x-`/`2x-fr-<module>.md` — **đọc cả cột Acceptance criteria** |
| Gọi API | `docs/api/README.md` một lần, rồi `docs/api/<module>.md` |
| Ghi chú của một endpoint cụ thể | `docs/api/endpoint-notes/<module>.md` — **bản sinh ra** từ XML doc comment của cả 217 action (`node docs/api/build-endpoint-notes.mjs`). Tra nó thay Swagger: từ 2026-12-02 `SwaggerNotesFilter` đã gỡ ghi chú khỏi OpenAPI. `endpoint-notes.md` ở ngoài **chỉ là mục lục** |
| Cột và kiểu dữ liệu chính xác | Report 4 §2.3 (mô tả bảng) · `docs/archive/triassess-database-design-v3.8.md` (kiểu từng cột, **đã đóng băng**). **Bảng đã migrate thì migration thắng cả hai** |
| Bảng nào lên cùng đợt nào | `git log` **trước** commit gộp (2026-12-01): 15 migration cũ đã bị thay bằng một `InitMigration` dựng cả 71 bảng, snapshot trùng từng byte nên schema không đổi. Môi trường còn lịch sử cũ phải **xoá database rồi dựng lại**; môi trường đã ở `InitMigration` chỉ cần `dotnet ef database update` cho migration FK xuất xứ (2026-12-04) |
| 42 business rule, nguyên văn | `docs/srs/31-business-rules.md` |
| Danh mục nhận định đầy đủ | `docs/srs/36-claim-catalogue.md` · ngưỡng và rule key ở `docs/archive/triassess-committee-1-1.md`, `triassess-review-1-2.md` |
| Màn hình, route, phân quyền màn | `docs/srs/04-screens.md` · `docs/design/frontend-flows.md` |
| Test tay | `docs/plans/be-manual-test-plan.md` (12 đợt, ~300 ca) · `docs/plans/postman-test-plan.md` (222 request / 217 action) · `docs/plans/apidog-test-plan.md` (**1 394 ca**, bảng ca ở `docs/plans/apidog/waves/*.md`, phần việc của từng người ở `docs/plans/apidog/members/*.md`). Cả ba viết cho **database trống**. ⚠ Ba plan còn lại — `e2e-flow-test-plan.md`, `manual-test-by-role.md`, `fe-ai-tri-rpt-test-cases.md` — vẫn theo bộ fixture cũ, phần *Chuẩn bị* của chúng đã lạc hậu |
| Deploy, hoặc staging/production hỏng | `docs/ops/deployment.md` — biến môi trường, 3 workflow, bảng triệu chứng → cách sửa |
| Quy ước code backend | `backend/CLAUDE.md` |





