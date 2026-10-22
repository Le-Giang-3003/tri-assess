# TriAssess — Software Requirements Specification (SRS)

| | |
| --- | --- |
| Mã đề tài | FA26SE121 |
| Tài liệu | Report 3 — Software Requirements Specification |
| Phiên bản | 1.2 · 2026-10-21 |
| Căn cứ cao nhất | `FA26SE121_TRIASSESS_Capstone-Project-Register_v1.1_EN.md` (phiếu đăng ký v1.1, 14/10/2026) · biên bản Review 1 (`docs/notes/RV1_Notes.txt`) |
| Nguồn dẫn xuất | FR v2.4 (92 FR) · NFR v2.2 (28 NFR) · Business Rules v2.2 (42 BR) · Actors v2.2 · Use Cases v2.2 · Database Design **v3.8** (`triassess-database-design-v3.8.md`) · Committee 1.1 · Review 1–2 |
| Khuôn | Template Report 3 của Nhà trường; mục 3.1.3, 3.1.5 và 3.2 theo đúng cross-reference của Hướng dẫn Review & Hội đồng v1.3 §10 |
| Quy ước ngôn ngữ | Giải thích tiếng Việt; tên actor, use case, function, entity, screen và trạng thái để **tiếng Anh** để dán thẳng vào Report |
| Phạm vi chức năng | **98 function** · 12 module · **5 mốc đánh giá** |

> **File này là nguồn duy nhất của 6 FR thêm sau Review 1.** FR v2.4 là bản xuất nguyên văn của
> 92 FR cũ và **không chứa** 6 FR mà phiếu v1.1 khai thêm. Sáu FR đó được đặc tả lần đầu ở
> **§3.2** của tài liệu này, mang ID mới trong module có sẵn, và được tổng hợp ở §3.2.13.

> **Trạng thái.** Phiếu v1.1 đang *pending supervisor review and approval*. Mọi nội dung dẫn xuất
> từ phiếu v1.1 — đặc biệt **mô hình 5 mốc** và **Council 1.2 / Council 2** — mang trạng thái
> **đề xuất của nhóm, chờ GVHD duyệt**, và được đánh dấu **`[v1.1]`**.

---

## 1. Introduction

### 1.1 Purpose

Tài liệu này đặc tả đầy đủ yêu cầu của đề tài (tên lấy nguyên văn phiếu v1.1 §3.1):

| | |
| --- | --- |
| English | ***TriAssess: A Human-AI-Analytics Triangulation Platform for Software Engineering Capstone Assessment*** |
| Tiếng Việt | ***TriAssess – Nền tảng đánh giá đa nguồn dựa trên mô hình Tam giác hóa Người đánh giá – AI – Phân tích dữ liệu cho đồ án tốt nghiệp ngành Kỹ thuật phần mềm*** |

Tài liệu dùng chữ **nền tảng** (*platform*) đúng như tên đề tài trong phiếu (Review 1: *"xem lại tên: nền tảng hay hệ thống"* — phiếu v1.1 giữ "Platform"). Chữ "hệ thống" trong tài liệu chỉ dùng khi nói về phần mềm như một đối tượng kỹ thuật (ví dụ *"hệ thống trả 403"*).

Người đọc dự kiến: GVHD và hội đồng (để đối chiếu sản phẩm với cam kết), thành viên nhóm phát triển (để hiện thực backend và frontend), và người tiếp nhận hệ thống ở kỳ sau (để cấu hình lại mà không sửa code).

### 1.2 Scope

TriAssess là nền tảng do **chương trình Kỹ thuật phần mềm** vận hành. Nó **hỗ trợ** quy trình đánh giá, **không thay thế** quy định học vụ.

**Vấn đề mà nền tảng giải** — tám vấn đề của phiếu v1.1 §3.2a, và chỗ tài liệu này đáp ứng từng vấn đề:

| # | Vấn đề (phiếu v1.1 §3.2a) | Đáp ứng ở |
| --- | --- | --- |
| P1 | Nhiều người đánh giá dùng góc nhìn và tiêu chí khác nhau | Một khung nhận định chung cho mỗi mốc (`FR-FWK-01`…`05`); ba trụ trên cùng một nhận định (§4.4) |
| P2 | Bằng chứng nằm rải rác ở báo cáo, mã nguồn, slide, repository | Bộ minh chứng có tag và niêm phong kèm commit (`FR-EVD-01`…`05`); hồ sơ minh chứng (`FR-OBS-08`) |
| P3 | Đánh giá thủ công tốn thời gian, dễ thiếu nhất quán | Quan sát dẫn xuất tự động (`FR-TRI-01`), TRI-2 (`FR-TRI-02`), màn hình một buổi (`SCR-42`) |
| P4 | Ít dùng số liệu kỹ thuật phần mềm để hỗ trợ quyết định | Analytics Engine (`FR-ANL-01`…`04`), AI Assessment Service (`FR-AI-01`…`05`) |
| P5 | Thiếu một nền tảng thống nhất cho quản lý đánh giá và hỗ trợ quyết định | Toàn bộ 12 module; quyết định và mục cần xử lý (`FR-TRI-06`…`12`) |
| P6 | Khó bảo đảm minh bạch, truy vết, công bằng | Blind-then-reveal (`BR-31`), audit log (`NFR-13`), truy vết ≤ 3 lần bấm (`NFR-14`), báo cáo phân quyền (`FR-USR-06`) |
| P7 | **Số mốc, tiêu chí, thành phần hội đồng đổi theo kỳ** (Fall 2026 có 5 mốc), nhưng tiêu chí và quy trình không được định nghĩa và đánh phiên bản theo mốc, và **kết quả mốc trước không được chuyển sang mốc sau** | Chuỗi mốc cấu hình theo kỳ và clone (`FR-ACD-04`, `08`, `09`); lịch sử tiêu chí (`FR-FWK-07`); quy trình chung của mọi mốc (§4.1.1); kết quả nối giữa các mốc (§4.2.1); chuyển sang Council 2 (`FR-TRI-14`) |
| P8 | **Ngưỡng gọi là "chuẩn ngành" thực ra là mặc định của công cụ**, không neo vào chuẩn nào | Tách *chuẩn định nghĩa – công cụ đo – chương trình đặt ngưỡng* (bảng dưới); neo nhận định vào chuẩn (`FR-FWK-03`, `ClaimStandardRefs`) |

**Nguyên lý trung tâm.** Mọi thứ cần kiểm là một **claim** (nhận định), được xác minh bởi tối đa **ba trụ bằng chứng**:

| Trụ | Ai cung cấp | Điểm yếu riêng |
| --- | --- | --- |
| **Internal** | Nhóm khai, GVHD xác nhận; đánh giá và điểm quá trình của GVHD | GVHD hiểu nhóm nhất nhưng có thể thiên vị |
| **External** | Hội đồng quan sát trực tiếp: demo, lỗi, điểm danh, hỏi đáp | Khách quan nhưng chỉ có 45 phút |
| **Industry** | Analytics Engine (tất định), quy tắc hệ thống, AI Assessment Service | Không mệt, không thiên vị, nhưng có thể sai |

Một claim cho ra **trạng thái đồng thuận** giữa các trụ và một **phán định** đạt/không đạt so với ngưỡng của nó — **không phải một điểm tổng hợp**. Con người quyết định (`BR-08`).

**Trụ Industry dựa trên nguồn nào** (Review 1: *"bản chất industry là các tools, dựa trên nguồn nào để xác định"*). Theo phiếu v1.1 §3.2b(4), ba vai được tách rõ:

| Vai | Ai giữ | Ví dụ |
| --- | --- | --- |
| **Định nghĩa cái được đo** | Tiêu chuẩn đã công bố | ISO/IEC 25010:2023 (chất lượng sản phẩm), ISO/IEC/IEEE 29148:2018 (yêu cầu), 42010:2022 (kiến trúc), 29119-3:2021 (tài liệu kiểm thử); quy trình đánh giá và đo theo ISO/IEC 25040:2024 và ISO/IEC/IEEE 15939:2017 |
| **Đo** | Công cụ: GitHub, SonarQube, coverage, LLM | Công cụ **chỉ đo**; giá trị mặc định của công cụ **không** được gọi là "chuẩn ngành" |
| **Đặt ngưỡng** | Chương trình SE, qua khung đánh giá đã `Published` | Ngưỡng nằm ở `ClaimDefinitions` / `ClaimSources`, neo về chuẩn qua `ClaimStandardRefs` (`FR-FWK-03`) |

Mỗi metric của Analytics Engine có **định nghĩa công bố** (công thức, đơn vị, hướng tốt, nhận định nó nuôi) ở `MetricDefinitions`.

**In scope** — đúng năm *Key Features* của phiếu v1.1 §3.2b:

| # | Tính năng chính (phiếu) | Nội dung | Module |
| --- | --- | --- | --- |
| (1) | **Per-term milestone chain and assessment framework** | Mỗi kỳ một chuỗi mốc; mỗi mốc khai loại, thứ tự, tài liệu bắt buộc, vai hội đồng, các hạn và **một** phiên bản khung (nhận định, trụ được xác minh, ngưỡng, mức trần, văn bản neo). Kỳ mới clone từ kỳ trước rồi sửa, không đổi code. Khung đã `Published` chỉ đọc; mọi thay đổi tạo phiên bản mới trong lịch sử tiêu chí; mỗi quyết định ghi phiên bản đã dùng. Mọi mốc đi theo **một quy trình chung** (§4.1.1) | ACD, FWK |
| (2) | **Scheduling and council operation** | Giảng viên và nhóm đăng ký lịch rảnh; nền tảng lập hội đồng đủ vai, xếp slot và phòng; PM chỉnh tay, xếp lại, thay người kèm lý do. Lịch công bố **trước** cửa sổ nộp và **không phụ thuộc việc nộp**. Nhiều thành viên ghi biên bản đồng thời, mỗi dòng gắn tác giả | SCH, OBS |
| (3) | **Sealed evidence and blind-then-reveal** | Nhóm tải tài liệu có tag và phiên bản, finalize trước hạn; tại `LockAt` job niêm phong kèm commit được chấm. Hội đồng ghi đánh giá ban đầu trước; bằng chứng Industry chỉ hiện sau khi khoá; đánh giá ban đầu được giữ để so sánh | EVD, OBS |
| (4) | **Industry pillar** | Chuẩn định nghĩa cái được đo; công cụ chỉ đo; chương trình đặt ngưỡng. Analytics Engine tất định, không dùng AI. AI chạy theo yêu cầu trên bộ đã niêm phong, mọi phát hiện cần người xác nhận | ANL, AI, FWK |
| (5) | **Triangulation, decisions and traceability** | Ma trận nhận định × nguồn tô xung đột; hội đồng xử lý kèm ghi chú. Mốc tư vấn ra biên bản và mục cần xử lý; mốc điều kiện ra kết luận gợi ý, hội đồng chỉ chọn bằng hoặc xấu hơn; mốc bảo vệ tổng hợp điểm từng thành viên theo công thức cấu hình. Kết quả mốc trước nuôi mốc sau. Xem và xuất giới hạn theo phân công; có báo cáo phân quyền và audit log | TRI, REG, RPT, USR |

**MVP và Extensions** (phiếu v1.1 §3.2b). Phiếu định nghĩa MVP = *79 Must của FR v2.4 + 6 FR thêm sau Review 1* = **85 function `Must`** của tài liệu này. Mọi function `Should` thuộc một Extension:

| Extension (phiếu) | Function `Should` |
| --- | --- |
| Automatic room assignment | `FR-SCH-09`; kèm `FR-SCH-08` (quản lý phòng — chỉ cần khi có gán phòng) |
| Early warnings | `FR-ANL-04` |
| Summary and research-dataset export | `FR-RPT-02`, `FR-RPT-05` |
| Notifications | `FR-RPT-04` |
| Fallback password login | `FR-AUTH-03`, `04`, `05` |
| *Không được phiếu gọi tên* | `FR-USR-02` (sửa cấu hình qua UI — giá trị vẫn đọc được từ seed), `FR-ACD-03` (tạo nhóm tay — import đã đủ), `FR-FWK-03` (neo vào chuẩn — **lệch với tính năng (1) và (4)**, xem §5.3 #25) |

Phiếu §4: *"overload keeps Must FRs and defers Should FRs"* — khi quá tải, toàn bộ bảng trên được lùi trước.

**Out of scope** (theo phiếu v1.1 §3.2b)

Môn học khác · repository ngoài GitHub · tích hợp LMS · phát hiện sao chép như một dịch vụ · **AI hoặc analytics tự ra quyết định hoặc tự sinh điểm**.

**Sản phẩm bàn giao liên quan trực tiếp tới tài liệu này** (phiếu v1.1 §3.2f):

| Sản phẩm (phiếu) | Hiện thực bằng |
| --- | --- |
| Nền tảng: web app, RESTful API kèm OpenAPI, database kèm migration, môi trường demo đã deploy | `triassess-api-v1.0.md`, `triassess-database-design-v3.8.md`, `NFR-18`, `NFR-19`, `NFR-28` |
| **Gói cấu hình Fall 2026**: chuỗi 5 mốc · khung có phiên bản · **standards reference register** · **metric catalog** | Seed `AssessmentRounds` + `RoundCouncilRoles` + `RoundRequiredArtifactTypes` (§4.2) · `AssessmentFrameworks` + `ClaimDefinitions` + `ScoreComponents` (§4.3) · `ClaimStandardRefs` (`FR-FWK-03`) · `MetricDefinitions` (§3.2.10) |
| Tài liệu: SRS, SDD, test plan và test report **truy vết FR → test**, user guide và administrator guide | Tài liệu này; cột *Tiêu chí chấp nhận* của §3.2 là đầu vào của test case |
| Đầu ra nghiên cứu: bộ dữ liệu pilot ẩn danh kèm script phân tích (RQ2) | `FR-RPT-05`, §4.6 |

### 1.3 Definitions, acronyms and abbreviations

| Thuật ngữ | Nghĩa |
| --- | --- |
| **Claim** | Một điều cần kiểm, có kiểu giá trị, toán tử, ngưỡng, dung sai, phạm vi hệ quả và mức trần. Lưu ở `ClaimDefinitions` |
| **Pillar / Source** | Một trong ba trụ bằng chứng: `Internal`, `External`, `Industry` |
| **Assessment framework** | Một phiên bản bất biến của bộ claim cho một loại mốc. `Published` là chỉ đọc (`BR-21`) |
| **Milestone / Assessment round** | Một mốc đánh giá của một kỳ. Lưu ở `AssessmentRounds` |
| **Sealing / niêm phong** | Tại `LockAt`, job nền đóng băng bộ tài liệu và chụp commit được chấm (`BR-18`, `BR-19`) |
| **Blind-then-reveal** | Hội đồng ghi đánh giá ban đầu trước; bằng chứng Industry chỉ hiện sau khi khoá (`BR-31`) |
| **`JudgmentLockedAt`** | Mốc thời gian hội đồng khoá đánh giá ban đầu của một lượt review |
| **`InitialValue`** | Giá trị External ban đầu, được chụp lại tại thời điểm khoá, giữ nguyên để đo RQ2 |
| **OGA** | Overall Grade Average theo syllabus SEP490; trung bình **có trọng số** các phần đã chấm (`BR-36`) |
| **TRI-2** | Thuật toán hợp nhất quan sát của các trụ thành kết quả claim |
| **Assignment / phân công** | Vai trò theo nhóm và theo mốc (Supervisor, Reviewer, Chair, Secretary, Student Leader) — **không phải role tài khoản** (`BR-01`) |
| **Required documents** **`[v1.1]`** | Các tag tài liệu mà một mốc yêu cầu nhóm nộp; khai theo từng mốc ở `RoundRequiredArtifactTypes` |
| **Incomplete seal** **`[v1.1]`** | Bộ minh chứng được niêm phong khi còn thiếu tài liệu bắt buộc (hoặc chưa nộp gì); `Submissions.IsIncomplete = 1`. Nhóm **vẫn giữ lượt review** |
| **Insufficient evidence** | Thuật ngữ của phiếu v1.1 §3.2d: *"affected claims are marked 'Insufficient evidence'"* khi GitHub, SonarQube hoặc LLM lỗi. Trong dữ liệu: quan sát của trụ đó là `Unavailable` (`BR-34`); nếu vì thế nhận định thiếu nguồn bắt buộc thì `ClaimResults.Status = Pending` và giao diện **hiện nhãn "Insufficient evidence"** kèm lý do, không hiện như lỗi (§4.4 bước 2) |
| **Platform module** | Job nền, Analytics Engine, AI Assessment Service — **thành phần của hệ thống, không phải actor** (phiếu v1.1 §3.2c) |
| ADM · PM · LEC | Administrator · Program Manager · Lecturer |
| SUP · REV · CHR · SEC · CNC | Supervisor · Reviewer · Chair · Secretary · thành viên hội đồng bất kỳ |
| LDR · MEM | Student Leader · Student Member |
| SYS · All | Hệ thống (job nền, Analytics, AI) · mọi người dùng đã đăng nhập |
| FR · NFR · BR | Functional / Non-functional Requirement · Business Rule |

### 1.4 References

| # | Tài liệu | Vai trò |
| --- | --- | --- |
| R1 | Phiếu đăng ký đề tài **v1.1** (14/10/2026) | Căn cứ cao nhất về phạm vi |
| R2 | Syllabus SEP490, ID 14085, QĐ 377/QĐ-ĐHFPT ngày 04/09/2026 | Căn cứ cao nhất về quy định học vụ (OGA, điều kiện cá nhân, team size) |
| R3 | Hướng dẫn chuẩn bị Review & Hội đồng **v1.3** của GVHD | Khuôn tài liệu, danh mục sơ đồ, quy tắc nhất quán |
| R4 | Hướng dẫn chuẩn bị buổi bảo vệ **1.1** | 25 claim, bốn kết luận, quy tắc mức thấp nhất |
| R5 | `triassess-functional-requirements-v2.4` | 92 FR gốc kèm tên chức năng |
| R6 | `triassess-non-functional-requirements-v2.2` | 28 NFR |
| R7 | `triassess-business-rules-v2.2` | 42 BR, 32 quy tắc *(app)* |
| R8 | `triassess-actors-v2.2` | 4 role, 6 phân công, ma trận quyền |
| R9 | `triassess-use-cases-v2.2` | 31 use case, 8 use case specification |
| R10 | `triassess-database-design-v3.8` | **70 bảng**, data dictionary; đã áp delta §3.2.14 lên v3.7 |
| R11 | `triassess-committee-1-1`, `triassess-review-1-2` | Khung đánh giá của 3 mốc đầu |
| R12 | ISO/IEC 25010:2023 · ISO/IEC/IEEE 29148:2018 · 42010:2022 · 29119-3:2021 · ISO/IEC 25040:2024 · ISO/IEC/IEEE 15939:2017 | Chuẩn neo cho trụ Industry và cho quy trình đo |

### 1.5 Overview

§2 đặc tả yêu cầu người dùng: actor, use case, business rule, ràng buộc công nghệ. §3 đặc tả yêu cầu hệ thống: màn hình, phân quyền màn hình, ERD mức conceptual, 98 function và 28 NFR. §4 đặc tả mô hình đánh giá — quy trình chung của mọi mốc, chuỗi 5 mốc, nhận định, TRI-2, dữ liệu cho RQ2. §5 là phụ lục truy vết (tới use case, BR, NFR và gói công việc của phiếu), mapping ISO/IEC/IEEE 29148 và việc còn mở.

**Quan hệ với phiếu đăng ký v1.1.** Phiếu là **mốc tham chiếu**: mọi câu trong tài liệu này phải truy được về một mục của phiếu, hoặc là chi tiết hoá của nó. Chỗ tài liệu này đi xa hơn phiếu được đánh dấu `[v1.1]` kèm lý do; chỗ phiếu tự mâu thuẫn hoặc chưa đủ để đặc tả được ghi ở §5.3 chứ không tự quyết.

---

## 2. User requirement

### 2.1 Actors

#### 2.1.1 Phân quyền hai lớp — ràng buộc quan trọng nhất của tài liệu này

`NFR-05` yêu cầu **mọi** endpoint kiểm **cả hai lớp**:

| Lớp | Trả lời câu hỏi | Lưu ở |
| --- | --- | --- |
| **Account role** | Người này vào được **khu vực nào** của ứng dụng? | `Roles`, `UserRoles` |
| **Assignment** | Người này làm việc với **nhóm nào**, ở **mốc nào**, trong **vai gì**? | `TeamSupervisors`, `CouncilMembers`, `TeamMembers` |

Role là **thẻ ra vào toà nhà**; assignment là **chìa khoá từng phòng**. Có thẻ `Lecturer` không có nghĩa được chấm mọi nhóm.

Với các endpoint thuộc trụ Industry còn **lớp thứ ba**: `ReviewSessions.JudgmentLockedAt` của chính nhóm đó (`BR-31`).

#### 2.1.2 Account roles (4)

| Role | Là ai | Làm gì (phiếu v1.1 §3.2c) | Tạo bằng cách nào |
| --- | --- | --- | --- |
| `Admin` | **Vận hành kỹ thuật** của nền tảng | Import tài khoản, gán role; cấu hình hệ thống, khuôn slot, tag tài liệu; bật/tắt AI theo kỳ; tra audit log; xuất báo cáo phân quyền | Tài khoản đầu tiên **seed khi deploy** |
| `ProgramManager` | **Người điều phối đồ án của chương trình SE**; thường cũng là giảng viên | Cấu hình kỳ, chuỗi mốc và trạng thái mốc; soạn, publish, tạo phiên bản khung đánh giá; cấu hình ma trận điểm và các phần OGA; import giảng viên và nhóm; xếp lịch, lập hội đồng, công bố lịch; chuyển nhóm không đạt sang Council 2; xuất tổng hợp và dữ liệu nghiên cứu | Admin cấp thêm role cho một giảng viên đã import |
| `Lecturer` | Mọi giảng viên | Đăng ký lịch rảnh, xem lịch; mọi việc khác **theo assignment** | Import danh sách giảng viên, hoặc import danh sách nhóm nếu là GVHD |
| `Student` | Mọi sinh viên làm đồ án | Theo assignment `TeamMembers` | Import danh sách nhóm |

**Không có tự đăng ký và không tạo tay** (`BR-06`, `BR-20`). Một người giữ được nhiều role — `UserRoles` là quan hệ nhiều–nhiều.

**Ai vận hành hệ thống** (Review 1: *"ai vận hành hệ thống này"*, *"xác định lại PM — PĐT hay nội bộ SE"*). TriAssess do **chương trình Kỹ thuật phần mềm** vận hành, không phải Phòng Đào tạo. `ProgramManager` là người điều phối đồ án **trong nội bộ chương trình SE** và giữ toàn bộ cấu hình **nghiệp vụ** (kỳ, mốc, khung, ngưỡng, ma trận điểm); `Admin` chỉ giữ cấu hình **kỹ thuật**. Việc tách này là thay đổi của phiếu v1.1 so với FR v2.4 — xem §3.2.13. Người giữ tài khoản `ProgramManager` do chương trình xác nhận trước pilot (A5).

**Quyền nền của role `Lecturer`** (chỗ FR v2.4 để trống, chốt tại tài liệu này): một tài khoản `Lecturer` chưa có assignment nào chỉ làm được `FR-SCH-03` (đăng ký lịch rảnh) và `FR-SCH-11` (xem lịch của mình), cộng các function của nhóm `All`. Mọi function khác đều đòi assignment.

#### 2.1.3 Assignment roles (6)

| Vai trò | Nguồn phân công | Thuộc trụ |
| --- | --- | --- |
| **Supervisor** | `TeamSupervisors`, tối đa 2 người mỗi nhóm (`BR-13`) | Internal |
| **Reviewer** | `CouncilMembers`, `CouncilRole = Reviewer` | External |
| **Chair** | `CouncilMembers`, `CouncilRole = Chair` | External |
| **Secretary** | `CouncilMembers`, `CouncilRole = Secretary` | External |
| **Student Leader** | `TeamMembers.IsLeader`, đúng 1 người mỗi nhóm | Internal (phần khai báo) |
| **Student Member** | `TeamMembers` | — (chỉ xem) |

**Hai ràng buộc về con người trong hội đồng**

| Quy tắc | Nội dung |
| --- | --- |
| `BR-02` | **GVHD không bao giờ ngồi hội đồng của nhóm mình**, ở bất kỳ vai trò nào |
| `BR-12` | Review 1 tự do · Review 2 giữ ≥ 1 phản biện của Review 1 · phản biện ở Council 1.1 là **người mới** |

Cả hai phải được kiểm bởi **một service duy nhất**, dùng chung cho thuật toán xếp lịch, xếp thủ công, xếp lại một lượt và thay thành viên hội đồng.

#### 2.1.4 Platform modules (3) và secondary actors (5)

**`[v1.1]`** Phiếu v1.1 §3.2c: *"Background jobs, the Analytics Engine and the AI Assessment Service are platform modules, not actors."* Ba thành phần dưới đây **không** xuất hiện trên Use Case Diagram; việc chúng làm được đặc tả ở §3.1.4 (background functions). Hệ thống bên ngoài mà chúng gọi tới mới là **secondary actor**.

| Thành phần | Loại | Làm gì |
| --- | --- | --- |
| **System Scheduler** | Platform module | Job nền: niêm phong tại `LockAt`, theo dõi tại `RevisionDueAt`, đồng bộ định kỳ. Phải **idempotent** và tự bù sau khởi động lại (`NFR-09`) |
| **Analytics Engine** | Platform module | Đồng bộ GitHub, tính metric, chụp snapshot khi niêm phong, cảnh báo sớm. **Tất định, không dùng AI** |
| **AI Assessment Service** | Platform module | Đọc tài liệu, đối chiếu mã nguồn, trả kết quả kèm lý do và vị trí minh chứng. Chỉ chạy theo yêu cầu, chỉ trên bộ đã `Sealed` (`BR-14`); **không chấm cá nhân** (`BR-22`); **không quyết định** (`BR-08`) |

| Secondary actor | Use case |
| --- | --- |
| Google OAuth | `UC-D01` |
| GitHub API | `UC-D15`, `UC-D18`, `UC-D20` |
| SonarQube | `UC-D18`, `UC-D20` |
| LLM Provider | `UC-D21` |
| Email Service | `UC-D01`, `UC-D09`, `UC-D10`, `UC-D27`, `UC-D31` |

#### 2.1.5 Actor model (để vẽ Use Case Diagram)

```text
User (abstract)
├── Administrator
├── Program Manager
├── Lecturer
│   ├── Supervisor
│   └── Council Member (abstract)
│       ├── Reviewer
│       ├── Chair
│       └── Secretary
└── Student Member
    └── Student Leader          (kế thừa mọi use case của Member)

Secondary actors:  Google OAuth · GitHub API · SonarQube · LLM Provider · Email Service
(Không có system actor — xem §2.1.4)
```

Bốn lưu ý bắt buộc khi vẽ (Review 1: *"vẽ lại UC diagram"*):

1. **Ghi chú ngay trên sơ đồ** rằng Supervisor, Reviewer, Chair, Secretary là **assignment**, không phải account role — nếu thiếu, người đọc tưởng hệ thống có 8 role.
2. **Không vẽ Program Manager kế thừa Lecturer** — hai role tách biệt mà một người có thể cùng giữ.
3. **`[v1.1]` Không vẽ System Scheduler, Analytics Engine, AI Assessment Service thành actor.** Chúng là module bên trong hệ thống (phiếu v1.1 §3.2c), đúng với UML thuần. Trụ Industry được thể hiện bằng **secondary actor** mà module gọi tới: GitHub API, SonarQube, LLM Provider. Hai use case trước đây có primary actor là module (`UC-D16`, `UC-D22`) đã ngưng dùng — xem §2.2.
4. Actor **không phải người** vẽ hình chữ nhật với stereotype `«actor»`, không dùng hình người que (UML 2.5.1).

### 2.2 Use cases

31 mã use case ở mức user-goal (Cockburn), trong đó **29 đang dùng** và 2 đã ngưng (`UC-D16`, `UC-D22` — xem dưới). Mã `UC-Dnn`; `D` là *diagram*; mã không bao giờ dùng lại. 8 use case specification mang mã riêng `UC-01`…`UC-08`.

#### 2.2.1 Access & administration

| ID | Use case | Primary actor | Secondary | Function |
| --- | --- | --- | --- | --- |
| UC-D01 | Sign in and manage account | User | Google OAuth, Email Service | `AUTH-01`, `03`…`06`; `USR-04`, `05` |
| UC-D02 | Manage users and roles | Administrator | — | `USR-01`, `03`, **`06`** |
| UC-D03 | Configure system settings **`[v1.1]`** *(trước là "Configure terms and system settings")* | Administrator | — | `USR-02`, `05`; `AI-05`; `EVD-06`; `SCH-01` |
| UC-D04 | Manage assessment frameworks | **Program Manager `[v1.1]`** | — | `FWK-01`…`05`, **`07`** |

#### 2.2.2 Academic setup & scheduling

| ID | Use case | Primary actor | Secondary | Function |
| --- | --- | --- | --- | --- |
| UC-D05 | Import lecturers and teams | Program Manager; Administrator (lecturers only) | — | `ACD-02`, `03`, `06` |
| UC-D06 | Configure term and milestone chain **`[v1.1]`** *(trước là "Configure milestones")* | Program Manager | — | **`ACD-01`**, `04`, **`07`**, `08`, **`09`** |
| UC-D07 | Manage rooms | Program Manager | — | `SCH-08` |
| UC-D08 | Register availability | Lecturer, Student Leader | — | `SCH-03`, `04` · **UC-01** |
| UC-D09 | Generate and apply schedule | Program Manager | Email Service | `SCH-02`, `05`, `06`, `09`, `10` · **UC-02** |
| UC-D10 | Adjust schedule manually | Program Manager | Email Service | `SCH-07`, `12`, `13` |
| UC-D11 | View own schedule | Lecturer, Student Member | — | `SCH-11` |

#### 2.2.3 Scope & team declarations

| ID | Use case | Primary actor | Function |
| --- | --- | --- | --- |
| UC-D12 | Prepare and submit registration version | Student Leader | `REG-02`, `03` · **UC-03** |
| UC-D13 | Review registration versions and baseline | Supervisor; Program Manager (v1.0 only) | `REG-01`, `04`, `05` · **UC-03** |
| UC-D14 | Maintain team declarations | Student Leader; Supervisor and Reviewer (changes after freeze) | `ACD-05`; `REG-06`, `08`, `09`; `OBS-02` |

#### 2.2.4 Evidence

| ID | Use case | Primary actor | Secondary | Function |
| --- | --- | --- | --- | --- |
| UC-D15 | Manage team evidence | Student Leader | GitHub API | `EVD-01`, `04`, `07`, `08` · **UC-04** |
| ~~UC-D16~~ | ~~Seal submissions~~ — **ngưng dùng `[v1.1]`** | — | — | Primary actor cũ là System Scheduler, nay không còn là actor. `EVD-05`, `TRI-01` thành background function (§2.2.9, §3.1.4); `OBS-08` chuyển sang `UC-D23`. UC-04 vẫn mô tả việc niêm phong như **bước hệ thống** sau `UC-D15` |

#### 2.2.5 Internal pillar & monitoring

| ID | Use case | Primary actor | Secondary | Function |
| --- | --- | --- | --- | --- |
| UC-D17 | Record Internal assessment | Supervisor | — | `REG-07`; `OBS-01`, `03` (`OBS-09` bên trong) |
| UC-D18 | Monitor supervised teams | Supervisor | GitHub API, SonarQube | `REG-10`; `EVD-02`, `03`; **`ANL-01`** *(đồng bộ theo yêu cầu)*, `ANL-03`; `TRI-03` |
| UC-D19 | View team progress | Student Member | — | `REG-10`; `EVD-02`, `03`; `ANL-03` |
| UC-D20 | Monitor progress and export reports | Program Manager | GitHub API, SonarQube | `RPT-01`, `02`, `05`; **`ANL-01`** *(đồng bộ theo yêu cầu)*, `ANL-03`; `TRI-03` |

#### 2.2.6 Industry pillar

| ID | Use case | Primary actor | Secondary | Function |
| --- | --- | --- | --- | --- |
| UC-D21 | Run AI checks | Supervisor, Council Member | LLM Provider | `AI-01`…`04` · **UC-06** |
| ~~UC-D22~~ | ~~Collect repository analytics~~ — **ngưng dùng `[v1.1]`** | — | — | Primary actor cũ là Analytics Engine. `ANL-01` (phần theo yêu cầu) vào `UC-D18`, `UC-D20`; `ANL-01` (định kỳ), `ANL-02`, `ANL-04` thành background function |

#### 2.2.7 Council session

| ID | Use case | Primary actor | Function |
| --- | --- | --- | --- |
| UC-D23 | Review evidence dossier | Council Member | `EVD-02`, `03` (chỉ bản đã niêm phong); `OBS-08` *(hồ sơ do job sinh sẵn sau niêm phong)*; `REG-10` |
| UC-D24 | Conduct council session | Council Member (Chair ở Council 1.1, 1.2, 2) | `OBS-10`, **`11`**; `TRI-02` · **UC-05** |
| UC-D25 | Record council observations | Council Member (Reviewer và Secretary cho demo, lỗi, điểm danh) | `OBS-04`…`07` · **UC-05** |
| UC-D26 | Resolve claim conflicts | Council Member | `TRI-03`, `04` · **UC-05** |

#### 2.2.8 Decision & follow-up

| ID | Use case | Primary actor | Secondary | Function |
| --- | --- | --- | --- | --- |
| UC-D27 | Decide and publish outcome | Council Member | Email Service | `TRI-05`…`09`, **`13`**; `REG-09` · **UC-07** |
| UC-D28 | View published results | Student Member | — | `RPT-03` |
| UC-D29 | Respond to action items | Student Leader | — | `TRI-11` · **UC-08** |
| UC-D30 | Verify action item responses | Reviewer; Supervisor (Review 1/2) | — | `TRI-12` · **UC-08** |
| UC-D31 | Transfer failed items to Council 2 **`[v1.1]`** *(trước là "Run revision follow-up", primary actor System Scheduler)* | **Program Manager** | Email Service | **`TRI-14`** · **UC-08** |

#### 2.2.9 Function không vẽ thành ellipse

| Function | Lý do |
| --- | --- |
| `FR-AUTH-02` | Cơ chế kỹ thuật; không ai đặt mục tiêu "tôi muốn refresh token" |
| `FR-FWK-06` | Database seeder lúc deploy; không có actor tương tác |
| `FR-RPT-04` | Chức năng xuyên suốt; thể hiện bằng secondary actor Email Service |
| **`[v1.1]`** `FR-EVD-05`, `FR-TRI-01`, `FR-TRI-10`, `FR-ANL-02`, `FR-ANL-04`, `FR-ANL-01` *(phần định kỳ)* | **Background function** của platform module (§2.1.4, §3.1.4). Phiếu v1.1: module không phải actor, nên không có use case nào mà chúng là primary actor |
| `FR-TRI-02`, `FR-TRI-05`, `FR-OBS-09` | Bước tính toán **bên trong** một use case khác |

**Vì sao không phải 98 ellipse.** Một ellipse cho mỗi function là lỗi có tên trong ngành: *functional decomposition disguised as use cases*. Hệ cỡ TriAssess (98 function, ~70 bảng) ra 20–35 use case ở mức user-goal là bình thường.

#### 2.2.10 Quan hệ include và extend

| Quan hệ | Cặp | Lý do |
| --- | --- | --- |
| `«include»` | `UC-D09` → `UC-D10` validator dùng chung | Cùng bộ kiểm tra ràng buộc |
| `«include»` | `UC-D24` → `UC-D26` | Khoá đánh giá rồi mới hiện ma trận |
| `«extend»` | `UC-D10` extends `UC-D09` | Sửa lịch là nhánh của việc xếp lịch, nhưng **vẫn dùng độc lập được** nên nối trực tiếp với PM |
| `«extend»` | `UC-D28` extends `UC-D27` | Sinh viên chỉ thấy sau khi `Published` |

**Hai thứ KHÔNG vẽ**: generalization từ Program Manager sang Lecturer; và `«include»` cho mọi use case tới `UC-D01` (đăng nhập là tiền điều kiện, không phải quan hệ use case).

### 2.3 Business rules

42 BR. Bảng dưới liệt kê ID, nội dung một dòng và **tầng hiện thực** — chi tiết đầy đủ ở R7. Cột tầng quyết định code viết ở đâu, để cùng một quy tắc không bị viết hai nơi.

| ID | Quy tắc | Tầng |
| --- | --- | --- |
| `BR-01` | Lecturer là account role; supervisor/reviewer/chair/secretary là assignment | DB constraint |
| `BR-02` | GVHD không ngồi hội đồng của nhóm mình, ở bất kỳ vai trò nào | App — handler |
| `BR-03` | Giảng viên đăng ký lịch rảnh không giới hạn | — |
| `BR-04` | Mỗi nhóm đăng ký đúng `RequiredTeamSlots` (10) slot, một transaction, trước hạn chung; chỉ leader | App — validator + transaction |
| `BR-05` | Chỉ leader thực hiện mọi thao tác ghi của nhóm | App — handler |
| `BR-06` | Tài khoản chỉ sinh ra từ import | DB constraint |
| `BR-07` | Ba trụ Internal / External / Industry | FWK, TRI |
| `BR-08` | **Con người quyết định; công cụ chỉ cung cấp bằng chứng** — bất biến số một | TRI |
| `BR-09` | Thành phần hội đồng theo mốc; quyết định `Approved` chỉ khi **mọi** thành viên duyệt | Cấu hình + TRI |
| `BR-10` | 5 slot/ngày: 07:00–09:15 · 09:30–11:45 · 12:30–14:45 · 15:00–17:15 · 18:15–20:30 | Cấu hình |
| `BR-11` | Mỗi hội đồng tối đa 3 nhóm/slot, 45 phút mỗi nhóm, một phòng | Cấu hình |
| `BR-12` | Tính liên tục của phản biện (`Free` · `KeepAtLeastOne` · `AllNew`), chỉ áp vai Reviewer | App — handler |
| `BR-13` | Tối đa 2 GVHD mỗi nhóm, một người là chính | App — validator |
| `BR-14` | AI chỉ chạy khi có yêu cầu và chỉ trên bộ đã `Sealed` | App — handler |
| `BR-15` | Đăng nhập **Google**; mật khẩu dự phòng tuỳ chọn | AUTH |
| `BR-16` | Phòng có thể thêm sau khi đã xếp lịch | Pha 2 |
| `BR-17` | Một tag mỗi lần tải lên; version = max + 1 theo tag, **dưới khoá dòng** | Infra — transaction |
| `BR-18` | `LockAt` = 00:00 (UTC+7) ngày review; Finalize chỉ khoá tài liệu, **commit lấy tại `LockAt`** | Infra — job |
| `BR-19` | Bộ đã niêm phong **không bao giờ đổi**, kể cả khi lượt bị xếp lại sang slot muộn hơn | EVD, SCH |
| `BR-20` | Chỉ tài khoản **đã import và đang hoạt động** đăng nhập được; Admin đầu tiên seed lúc deploy | DB constraint + AUTH |
| `BR-21` | Khung đã `Published` là **bất biến**; mốc giữ nguyên phiên bản đã cấu hình | App — handler |
| `BR-22` | **AI kiểm sản phẩm, không bao giờ kiểm cá nhân** | FWK, AI |
| `BR-23` | Sinh viên thấy kết quả **chỉ sau khi `Published`** | App — handler |
| `BR-24` | GVHD thấy bản nháp; thành viên hội đồng chỉ thấy bộ đã niêm phong | App — query |
| `BR-25` | v1.0 không bao giờ sửa; **không tạo phiên bản sau baseline** | App — handler |
| `BR-26` | 4–7 demo workflow, ≥ 1 nhánh ngoại lệ, phủ hết main actor; chốt sau Review 2 | App — validator |
| `BR-27` | Review 1/2 ra **biên bản và mục cần xử lý, không có kết luận**; vẫn lưu ở `MilestoneDecisions` với phần kết luận để trống | App — handler |
| `BR-28` | Kết luận gợi ý = **mức trần xấu nhất**; hội đồng chọn bằng hoặc xấu hơn, **không bao giờ tốt hơn** | Domain |
| `BR-29` | Quyết định công bố trong `DecisionPublishHours` (48 h) | App — handler |
| `BR-30` | `PassWithRevisions`: mục Mandatory chưa `Verified` trước hạn → kết luận hiệu lực **tự động thành `Redo`** | Infra — job |
| `BR-31` | **Ghi nhận trước – xem minh chứng sau**: bằng chứng Industry ẩn khỏi hội đồng tới `JudgmentLockedAt`; gồm **cả ba đường** (quan sát Industry, kết quả/phát hiện AI, dashboard Analytics) | App — query |
| `BR-32` | Ở mốc binding, không claim bắt buộc nào còn `Pending`/`Conflict` khi gửi duyệt | App — handler |
| `BR-33` | Use case chỉ tính hoàn thành **khi demo đạt**; đồng thuận thì **External thắng** | Domain |
| `BR-34` | AI tắt hoặc lỗi → quan sát AI là `Unavailable`, **không phải lỗi** | Domain |
| `BR-35` | Phạm vi hệ quả Team vs Student; kết luận sinh viên **không bao giờ tốt hơn** nhóm | Domain |
| `BR-36` | OGA theo từng sinh viên, trung bình **có trọng số** các phần đã chấm; trọng số Report 1–7 = 4, 8, 16, 18, 18, 4, 32; mỗi phần ≥ 2 | Domain |
| `BR-37` | Sinh viên phải dự **≥ 80% buổi họp** với GVHD | Claim S2 |
| `BR-38` | Mọi người dùng xác nhận **thông báo xử lý dữ liệu hiện hành** trước khi dùng hệ thống | App — handler |
| `BR-39` | Điều kiện cá nhân (A3, S1, S2) tính và hiện **trước buổi**; ghi mã lý do | Infra — job |
| `BR-40` | Quan sát Internal thành **chỉ đọc khi niêm phong** | App — handler |
| `BR-41` | Chỉ mục **đã xác minh** mới làm đổi giá trị External | Domain |
| `BR-42` | Demo phải chạy **đúng commit đã niêm phong**; lệch thì hệ thống báo | App — handler |

**Ba quy tắc ràng buộc toàn hệ thống** — khi review code phải kiểm trước: `NFR-05` (mọi endpoint kiểm role **và** assignment) · `NFR-13` (mọi thay đổi vào audit log) · `NFR-21` (không hard-code ngưỡng, mức trần, giờ slot, trọng số, thành phần hội đồng).

`BR-40` và `BR-31` là **hai khoá ngược chiều, cùng mục đích**: không ai được chỉnh trụ của mình sau khi nhìn thấy trụ khác. GVHD bị khoá tại lúc niêm phong; hội đồng bị khoá tại `JudgmentLockedAt`.

### 2.4 Assumptions and dependencies

| # | Giả định / phụ thuộc | Hệ quả nếu sai |
| --- | --- | --- |
| A1 | Trường dùng tài khoản **Google Workspace** (`@fpt.edu.vn`) cho giảng viên và sinh viên | Mất đường đăng nhập chính; phải nâng mật khẩu dự phòng từ `Should` lên `Must` |
| A2 | Nhóm đặt repository trên **GitHub** và cài được GitHub App với quyền đọc | Trụ Industry mất nguồn commit/PR; các claim liên quan thành `Unavailable` |
| A3 | Có **SonarQube** (self-hosted hoặc SonarCloud) và coverage report theo commit | Claim chất lượng mã mất nguồn Industry |
| A4 | Có hạn mức **LLM provider** và ngân sách token cho kỳ | AI tắt theo kỳ (`FR-AI-05`), hệ thống vẫn chạy (`BR-34`) |
| A5 | Chương trình xác nhận **người giữ tài khoản Program Manager** trước pilot | Chặn pilot, không chặn phát triển |
| A6 | Dữ liệu pilot chỉ lấy từ **người tham gia đã đồng ý**, xuất ẩn danh | Chặn RQ2; phương án lùi là buổi mô phỏng trên bản ghi ẩn danh |
| A7 | Môi trường staging có SQL Server và Docker để chạy k6, Playwright | Không nghiệm thu được `NFR-01`, `NFR-02` |
| A8 | Khi chưa có dữ liệu thật, dùng **repository mẫu và dữ liệu seed** (phiếu v1.1 §3.2e) | Demo và test vẫn chạy được; RQ2 dùng buổi mô phỏng (A6) |

### 2.5 Design constraints — công nghệ đã cam kết

Phiếu v1.1 §3.2e (*Practice*) cam kết công nghệ cụ thể. Đây là **ràng buộc thiết kế**, không phải lựa chọn của người hiện thực; đổi một dòng là đổi phiếu.

| Lớp | Công nghệ (phiếu) | Đang dùng trong repo |
| --- | --- | --- |
| Backend | .NET 8 / ASP.NET Core, EF Core, SQL Server | `net8.0`, EF Core 8.0.11, SQL Server |
| Realtime | SignalR | Hub `/hubs/session` (API doc §5); `@microsoft/signalr` ở frontend |
| Frontend | React 18 + TypeScript | React 18.3.1, TypeScript, Vite |
| Tích hợp | GitHub App, SonarQube, **LLM đứng sau một interface** | `NFR-20` |
| Kiểm thử | xUnit, Playwright, k6 | xUnit 2.9 (backend), Playwright (e2e); k6 cho `NFR-01` |
| CI / triển khai | GitHub Actions, Docker | `NFR-19` |
| Kiến trúc | Clean Architecture, DDD (phiếu §3.2e *Theory*) | Bốn project Domain · Application · Infrastructure · Api; `NFR-17` |

---

## 3. System requirement

### 3.1 System functional overview

#### 3.1.1 Screen flow

Sitemap theo khu vực. Mỗi màn hình có mã `SCR-nn`; route là đường dẫn frontend.

```text
/login ─────────────────────────────── SCR-01 Sign in
   │ (sau khi phát token)
   ▼
/privacy-notice ────────────────────── SCR-02 Data-processing notice   ← MÀN CHẶN (BR-38)
   │ (đã xác nhận phiên bản hiện hành)
   ▼
/ ──────────────────────────────────── SCR-03 Home dashboard  (nội dung theo role)
   │
   ├── /account ───────────────────── SCR-04 My account  (mật khẩu dự phòng, GitHub username)
   ├── /notifications ─────────────── SCR-05 Notifications
   │
   ├── ADMIN AREA  (role Admin)
   │   ├── /admin/users ───────────── SCR-10 Users & roles
   │   ├── /admin/users/:id ──────── SCR-11 User detail
   │   ├── /admin/permission-report ─ SCR-12 Permission report        [v1.1]
   │   ├── /admin/audit ──────────── SCR-13 Audit log
   │   ├── /admin/settings ───────── SCR-14 System settings  (gồm AI switch theo kỳ, privacy notice)
   │   └── /admin/catalogs ───────── SCR-16 Artifact tags & slot templates
   │
   ├── PROGRAM MANAGER AREA  (role ProgramManager)
   │   ├── /pm/terms ─────────────── SCR-15 Terms & OGA components      [v1.1: chuyển từ Admin]
   │   ├── /pm/frameworks ────────── SCR-17 Framework list               [v1.1: chuyển từ Admin]
   │   ├── /pm/frameworks/:id ────── SCR-18 Framework editor  (claims, sources, standard refs, score components)
   │   ├── /frameworks/:id/history ─ SCR-19 Criteria history             [v1.1] (PM, SUP, CNC chỉ đọc)
   │   ├── /pm/imports ───────────── SCR-20 Import lecturers & teams
   │   ├── /pm/teams ─────────────── SCR-21 Teams
   │   ├── /pm/milestones ────────── SCR-22 Milestone chain  (gồm clone kỳ trước [v1.1])
   │   ├── /pm/milestones/:id ────── SCR-23 Milestone configuration & lifecycle
   │   ├── /pm/rooms ─────────────── SCR-24 Rooms
   │   ├── /pm/schedule/:roundId ─── SCR-25 Schedule runs & compare
   │   ├── /pm/schedule/:roundId/board ─ SCR-26 Schedule board  (sửa thủ công, huỷ, thay người)
   │   ├── /pm/progress/:roundId ─── SCR-27 Milestone progress dashboard
   │   ├── /pm/exports ───────────── SCR-28 Exports  (tổng hợp mốc, dữ liệu nghiên cứu)
   │   └── /pm/carry-over/:roundId ─ SCR-29 Carry-over to Council 2    [v1.1]
   │
   ├── LECTURER AREA  (role Lecturer)
   │   ├── /me/availability/:roundId ─ SCR-30 Register availability
   │   ├── /me/schedule ──────────── SCR-31 My schedule
   │   │
   │   ├── SUPERVISOR  (assignment TeamSupervisors)
   │   │   ├── /sup/teams ────────── SCR-32 Supervised teams
   │   │   ├── /sup/teams/:id/registration ─ SCR-33 Registration versions & baseline
   │   │   ├── /sup/teams/:id/declarations ─ SCR-34 Use cases & contribution confirm
   │   │   ├── /sup/teams/:id/internal/:roundId ─ SCR-35 Internal judgments & OGA
   │   │   └── /sup/teams/:id/analytics ─── SCR-36 Analytics dashboard
   │   │
   │   └── COUNCIL MEMBER  (assignment CouncilMembers)
   │       ├── /cnc/sessions ─────── SCR-40 My council sessions
   │       ├── /cnc/sessions/:id/dossier ─ SCR-41 Evidence dossier
   │       └── /cnc/sessions/:id ─── SCR-42 Council session workspace   ← màn hình quan trọng nhất
   │             tab: Attendance · Demo · Defects · Judgments · Minutes [v1.1]
   │                  · Triangulation matrix · Scores [v1.1] · Decision
   │
   └── STUDENT AREA  (role Student)
       ├── /team/registration ────── SCR-50 Registration versions        (ghi: Leader)
       ├── /team/declarations ─────── SCR-51 Use cases, workflows, contribution  (ghi: Leader)
       ├── /team/availability/:roundId ─ SCR-52 Register team slots       (ghi: Leader)
       ├── /team/evidence/:roundId ── SCR-53 Documents & finalize         (ghi: Leader)
       ├── /team/repository ───────── SCR-54 GitHub repository            (ghi: Leader)
       ├── /team/traceability ─────── SCR-55 Traceability matrix
       ├── /team/analytics ────────── SCR-56 Team analytics dashboard
       ├── /team/results ──────────── SCR-57 Published results            (BR-23)
       └── /team/action-items ─────── SCR-58 Action items & responses     (ghi: Leader)
```

**Hai luật điều hướng phải hiện thực ở backend, không chỉ ở router**

1. `SCR-02` là **màn chặn**: mọi request trừ đăng nhập và chính endpoint thông báo đều trả `403 PRIVACY_NOTICE_REQUIRED` tới khi người dùng xác nhận phiên bản hiện hành (`BR-38`). Thông báo lên phiên bản mới thì chặn lại.
2. `SCR-42` phải chạy trọn một buổi 45 phút **không rời trang** (`NFR-16`): điểm danh, demo, lỗi, đánh giá, biên bản, khoá, ma trận, xử lý xung đột, soạn quyết định đều là tab trong cùng màn hình.

#### 3.1.2 Screen descriptions

| Mã | Screen | Route | Actor chính | Function chính |
| --- | --- | --- | --- | --- |
| SCR-01 | Sign in | `/login` | All | `AUTH-01`, `04`, `05` |
| SCR-02 | Data-processing notice | `/privacy-notice` | All | `USR-05` |
| SCR-03 | Home dashboard | `/` | All | `RPT-01` (PM), `SCH-11` |
| SCR-04 | My account | `/account` | All | `AUTH-03`, `06`; `USR-04`; `USR-05` *(đổi ý đồng ý nghiên cứu `[v1.1]`)* |
| SCR-05 | Notifications | `/notifications` | All | `RPT-04` |
| SCR-10 | Users & roles | `/admin/users` | ADM | `USR-01` |
| SCR-11 | User detail | `/admin/users/:id` | ADM | `USR-01` *(trạng thái, role; gỡ GitHub username — `USR-04`)* |
| SCR-12 | Permission report **`[v1.1]`** | `/admin/permission-report` | ADM | `USR-06` |
| SCR-13 | Audit log | `/admin/audit` | ADM | `USR-03` |
| SCR-14 | System settings | `/admin/settings` | ADM | `USR-05` *(soạn, lịch sử phiên bản, ai chưa xác nhận)*; `AI-05`; `USR-02` *(lùi)* |
| SCR-15 | Terms & OGA components | `/pm/terms` **`[v1.1]`** | **PM** | `ACD-01`, `07` |
| SCR-16 | Artifact tags & slot templates | `/admin/catalogs` | ADM | `EVD-06`; `SCH-01` |
| SCR-17 | Framework list | `/pm/frameworks` **`[v1.1]`** | **PM** | `FWK-04`, `05` |
| SCR-18 | Framework editor | `/pm/frameworks/:id` **`[v1.1]`** | **PM** | `FWK-01`, `02`, `03` |
| SCR-19 | Criteria history **`[v1.1]`** | `/frameworks/:id/history` | PM, SUP, CNC | `FWK-07` |
| SCR-20 | Import lecturers & teams | `/pm/imports` | PM, ADM | `ACD-02`, `06` |
| SCR-21 | Teams | `/pm/teams` | PM | `ACD-03` |
| SCR-22 | Milestone chain | `/pm/milestones` | PM | `ACD-04`, **`09`** |
| SCR-23 | Milestone configuration & lifecycle | `/pm/milestones/:id` | PM | `ACD-04` *(gồm tài liệu bắt buộc `[v1.1]`)*, `08` |
| SCR-24 | Rooms | `/pm/rooms` | PM | `SCH-08` |
| SCR-25 | Schedule runs & compare | `/pm/schedule/:roundId` | PM | `SCH-02`, `05`, `06`, `09`, `10` |
| SCR-26 | Schedule board | `/pm/schedule/:roundId/board` | PM | `SCH-07`, `12`, `13` |
| SCR-27 | Milestone progress dashboard | `/pm/progress/:roundId` | PM | `RPT-01`; `ANL-03`; `TRI-03` |
| SCR-28 | Exports | `/pm/exports` | PM | `RPT-02`, `05` |
| SCR-29 | Carry-over to Council 2 **`[v1.1]`** | `/pm/carry-over/:roundId` | PM | `TRI-14` |
| SCR-30 | Register availability | `/me/availability/:roundId` | LEC | `SCH-03` |
| SCR-31 | My schedule | `/me/schedule` | LEC, LDR, MEM | `SCH-11` |
| SCR-32 | Supervised teams | `/sup/teams` | SUP | `REG-10`; `OBS-09` |
| SCR-33 | Registration versions & baseline | `/sup/teams/:id/registration` | SUP, PM | `REG-01`, `04`, `05` |
| SCR-34 | Use cases & contribution confirm | `/sup/teams/:id/declarations` | SUP | `REG-07`; `OBS-02` (xác nhận) |
| SCR-35 | Internal judgments & OGA | `/sup/teams/:id/internal/:roundId` | SUP | `OBS-01`, `03` |
| SCR-36 | Analytics dashboard (supervisor) | `/sup/teams/:id/analytics` | SUP | `ANL-03`, `04` |
| SCR-40 | My council sessions | `/cnc/sessions` | CNC | `SCH-11` |
| SCR-41 | Evidence dossier | `/cnc/sessions/:id/dossier` | CNC | `EVD-02`, `03`; `OBS-08`; `REG-10` |
| SCR-42 | Council session workspace | `/cnc/sessions/:id` | CNC | `OBS-04`…`07`, `10`, **`11`**; `AI-01`…`04`; `TRI-02`…`09`, **`13`** |
| SCR-50 | Registration versions (team) | `/team/registration` | LDR ghi, MEM xem | `REG-02`, `03` |
| SCR-51 | Declarations | `/team/declarations` | LDR ghi, MEM xem | `ACD-05`; `REG-06`, `08`; `OBS-02` |
| SCR-52 | Register team slots | `/team/availability/:roundId` | LDR | `SCH-04` |
| SCR-53 | Documents & finalize | `/team/evidence/:roundId` | LDR ghi, MEM xem | `EVD-01`…`04`, `08` |
| SCR-54 | GitHub repository | `/team/repository` | LDR | `EVD-07` |
| SCR-55 | Traceability matrix | `/team/traceability` | LDR, MEM | `REG-10` |
| SCR-56 | Team analytics dashboard | `/team/analytics` | LDR, MEM | `ANL-03` |
| SCR-57 | Published results | `/team/results` | LDR, MEM | `RPT-03` |
| SCR-58 | Action items & responses | `/team/action-items` | LDR ghi, MEM xem | `TRI-11` |

#### 3.1.3 Screen Authorization

✔ ghi và xem · 👁 chỉ xem · — không có quyền · ⊘ có quyền role nhưng bị chặn bởi assignment hoặc trạng thái

Cột **CNC** là thành viên hội đồng **của chính nhóm/lượt đang mở**. `BR-02` bảo đảm người đó không phải GVHD của nhóm.

| Screen | ADM | PM | LEC | SUP | CNC | LDR | MEM |
| --- | --- | --- | --- | --- | --- | --- | --- |
| SCR-01 Sign in | ✔ | ✔ | ✔ | ✔ | ✔ | ✔ | ✔ |
| SCR-02 Privacy notice | ✔ | ✔ | ✔ | ✔ | ✔ | ✔ | ✔ |
| SCR-03 Home dashboard | ✔ | ✔ | ✔ | ✔ | ✔ | ✔ | ✔ |
| SCR-04 My account | ✔ | ✔ | ✔ | ✔ | ✔ | ✔ | ✔ |
| SCR-05 Notifications | ✔ | ✔ | ✔ | ✔ | ✔ | ✔ | ✔ |
| SCR-10 Users & roles | ✔ | — | — | — | — | — | — |
| SCR-11 User detail | ✔ | — | — | — | — | — | — |
| SCR-12 Permission report | ✔ | — | — | — | — | — | — |
| SCR-13 Audit log | ✔ | — | — | — | — | — | — |
| SCR-14 System settings | ✔ | — | — | — | — | — | — |
| SCR-15 Terms & OGA **`[v1.1]`** | — | ✔ | — | — | — | — | — |
| SCR-16 Tags & slot templates | ✔ | — | — | — | — | — | — |
| SCR-17 Framework list **`[v1.1]`** | — | ✔ | — | — | — | — | — |
| SCR-18 Framework editor **`[v1.1]`** | — | ✔ | — | — | — | — | — |
| SCR-19 Criteria history | — | 👁 | — | 👁 | 👁 | — | — |
| SCR-20 Imports | ✔ *(giảng viên)* | ✔ | — | — | — | — | — |
| SCR-21 Teams | — | ✔ | — | — | — | — | — |
| SCR-22 Milestone chain | — | ✔ | — | — | — | — | — |
| SCR-23 Milestone config | — | ✔ | — | — | — | — | — |
| SCR-24 Rooms | — | ✔ | — | — | — | — | — |
| SCR-25 Schedule runs | — | ✔ | — | — | — | — | — |
| SCR-26 Schedule board | — | ✔ | — | — | — | — | — |
| SCR-27 PM progress | — | ✔ | — | — | — | — | — |
| SCR-28 Exports | — | ✔ | — | — | — | — | — |
| SCR-29 Carry-over | — | ✔ | — | — | — | — | — |
| SCR-30 My availability | — | — | ✔ | ✔ | ✔ | — | — |
| SCR-31 My schedule | — | — | ✔ | ✔ | ✔ | ✔ | ✔ |
| SCR-32 Supervised teams | — | — | ⊘ | ✔ | — | — | — |
| SCR-33 Registration & baseline | — | ✔ *(v1.0)* | ⊘ | ✔ | — | 👁 | 👁 |
| SCR-34 Declarations confirm | — | 👁 | ⊘ | ✔ | 👁 | — | — |
| SCR-35 Internal judgments & OGA | — | — | ⊘ | ✔ *(chỉ đọc sau niêm phong — `BR-40`)* | — | — | — |
| SCR-36 Analytics (supervisor) | — | ✔ | ⊘ | ✔ *(suốt kỳ, có chủ ý)* | — | — | — |
| SCR-40 My council sessions | — | — | ⊘ | — | ✔ | — | — |
| SCR-41 Evidence dossier | — | — | ⊘ | 👁 | ✔ *(chỉ bản đã `Sealed` — `BR-24`; phần Industry che tới khi khoá — `BR-31`)* | — | — |
| SCR-42 Council session workspace | — | 👁 *(ma trận)* | ⊘ | 👁 *(ma trận)* | ✔ | — | — |
| SCR-50 Registration (team) | — | 👁 | — | 👁 | — | ✔ | 👁 |
| SCR-51 Declarations | — | 👁 | — | 👁 *(xác nhận)* | 👁 | ✔ | 👁 |
| SCR-52 Team slots | — | 👁 | — | — | — | ✔ | 👁 |
| SCR-53 Documents & finalize | — | — | — | 👁 *(cả bản nháp)* | 👁 *(chỉ đã niêm phong)* | ✔ | 👁 |
| SCR-54 Repository | — | 👁 | — | 👁 | 👁 | ✔ | 👁 |
| SCR-55 Traceability | — | 👁 | — | 👁 | 👁 | ✔ | ✔ |
| SCR-56 Team analytics | — | ✔ | — | ✔ | ⊘ *(tới `JudgmentLockedAt`)* | ✔ *(nhóm mình)* | ✔ *(nhóm mình)* |
| SCR-57 Published results | — | ✔ | — | ✔ | ✔ | ✔ *(nhóm + chính mình)* | ✔ *(nhóm + chính mình)* |
| SCR-58 Action items | — | 👁 | — | ✔ *(xác nhận ở Review 1/2)* | ✔ *(xác nhận ở mốc binding)* | ✔ | 👁 |

**Cùng một màn hình, cùng một người, khác quyền trước và sau khi khoá đánh giá.** Đây là yêu cầu riêng của hướng dẫn v1.3 §10 và là chỗ hội đồng kiểm nhiều nhất:

| Màn hình / dữ liệu | Thành viên hội đồng **trước** `JudgmentLockedAt` | **Sau** khi khoá |
| --- | --- | --- |
| SCR-42 tab Judgments | Ghi được đánh giá External | Sửa được nhưng **giữ `InitialValue`** và bắt buộc ghi chú |
| SCR-42 tab Triangulation matrix | **Ẩn cột Industry** | Hiện đủ ba cột |
| SCR-42 kết quả AI | Chỉ thấy trạng thái run (`Queued`/`Running`/`Succeeded`/`Failed`) | Đọc đủ `AiClaimResults`, `AiFindings`; xác nhận / bác bỏ được |
| SCR-56 Analytics của nhóm đang chấm | **403** | Xem đầy đủ |
| SCR-41 phần Industry của dossier | Bị che | Hiện |

**Lỗi hay gặp**: frontend ẩn dữ liệu nhưng API vẫn trả về. Query ở backend **không được trả** quan sát `Source = Industry` cho thành viên hội đồng khi `JudgmentLockedAt` còn null — mở DevTools thấy được là **defect** (`NFR-05`).

#### 3.1.4 Background functions (không có màn hình)

Thực hiện bởi **platform module** — không phải actor (§2.1.4).

| Function | Module thực hiện | Kích hoạt | Ràng buộc |
| --- | --- | --- | --- |
| `FR-EVD-05` Seal submissions | System Scheduler | Mỗi 5 phút, tại `LockAt` của mỗi nhóm | **Idempotent**, tự bù sau khởi động lại (`NFR-09`); lỗi GitHub **không chặn** niêm phong (`NFR-10`); thiếu tài liệu bắt buộc → `IsIncomplete` **`[v1.1]`** |
| `FR-OBS-08` Generate evidence dossier | System Scheduler | Sau khi niêm phong | Phần Industry vẫn bị che theo `BR-31` |
| `FR-OBS-09` Compute individual eligibility | System Scheduler | Khi OGA hoặc điểm danh đổi | Cảnh báo GVHD và sinh viên **trước buổi** (`BR-39`) |
| `FR-TRI-01` Derive observations | System Scheduler | Khi dữ liệu gốc đổi | Theo bảng dẫn xuất của khung |
| `FR-TRI-02` Compute claim results (TRI-2) | System Scheduler | Khi quan sát đổi | Tính lại ≤ **2 s** cho một nhóm (`NFR-03`); lưu `AlgorithmVersion` |
| `FR-TRI-10` Revision follow-up | System Scheduler | Tại `RevisionDueAt` | Mục Mandatory chưa `Verified` → `EffectiveOutcome = Redo` cho **nhóm và từng sinh viên** (`BR-30`) |
| `FR-ANL-01` Sync commits & PRs | Analytics Engine | Mỗi 6 giờ và theo yêu cầu | Tăng dần; biết rate limit |
| `FR-ANL-02` Snapshot at sealing | Analytics Engine | Khi niêm phong | Ghi lại phiên bản công cụ |
| `FR-ANL-04` Early warnings | Analytics Engine | Trước mỗi mốc | `Should` |
| `FR-AI-02` Execute AI checks | AI Assessment Service | Khi có run được kích hoạt | Output phải khớp JSON schema; sai → run `Failed` |
| `FR-FWK-06` Seed frameworks | SYS | Lúc deploy | Seeder **idempotent** tra theo khoá nghiệp vụ |
| `FR-RPT-04` In-app notifications | SYS | Theo sự kiện | `Should` |

#### 3.1.5 Conceptual ERD và Entities Description

Mức **conceptual**: thực thể đặt tên theo ngôn ngữ nghiệp vụ, quan hệ có tên và bản số, chỉ vài thuộc tính định danh. **Không** đưa vào: thuộc tính chi tiết, khoá ngoại, kiểu dữ liệu, bảng kỹ thuật (log, token, session, cache). Mức logical và physical thuộc Report 4.

Chia thành năm cụm để đọc được; thực thể xuất hiện ở nhiều cụm là cùng một thực thể.

**Cụm 1 — Identity & academic setup**

```mermaid
erDiagram
    USER ||--o{ ACCOUNT_ROLE : holds
    USER ||--o| STUDENT : "is profile of"
    USER ||--o| LECTURER : "is profile of"
    TERM ||--o{ TEAM : contains
    TERM ||--o{ MILESTONE : "defines chain of"
    TERM ||--o{ OGA_COMPONENT : weights
    TEAM ||--|{ STUDENT : "has member"
    TEAM ||--|{ LECTURER : "is supervised by"
    TEAM ||--|| STUDENT : "has leader"
```

**Cụm 2 — Scope & assessment framework**

```mermaid
erDiagram
    TEAM ||--o{ REGISTRATION_VERSION : declares
    REGISTRATION_VERSION ||--o{ FEATURE : lists
    REGISTRATION_VERSION ||--o{ CHANGE_RECORD : "records change of"
    FEATURE ||--o{ USE_CASE : "is realized by"
    USE_CASE }o--o{ DEMO_WORKFLOW : "is covered by"
    ASSESSMENT_FRAMEWORK |o--o{ MILESTONE : "is used by"
    ASSESSMENT_FRAMEWORK |o--o{ ASSESSMENT_FRAMEWORK : supersedes
    MILESTONE ||--o{ REQUIRED_DOCUMENT : requires
    ASSESSMENT_FRAMEWORK ||--|{ CLAIM : defines
    ASSESSMENT_FRAMEWORK ||--o{ SCORE_COMPONENT : defines
    CLAIM ||--|{ CLAIM_SOURCE : "is verified by"
    CLAIM ||--o{ STANDARD_REF : "is anchored to"
```

**Cụm 3 — Scheduling & session**

```mermaid
erDiagram
    MILESTONE ||--o{ TIME_SLOT : offers
    LECTURER ||--o{ AVAILABILITY : registers
    TEAM ||--o{ AVAILABILITY : registers
    TIME_SLOT ||--o{ AVAILABILITY : "is chosen in"
    MILESTONE ||--o{ COUNCIL : forms
    COUNCIL ||--|{ LECTURER : "is staffed by"
    COUNCIL ||--o{ COUNCIL_SLOT : occupies
    COUNCIL_SLOT }o--o| ROOM : "is held in"
    COUNCIL_SLOT ||--|{ REVIEW_SESSION : schedules
    TEAM ||--o{ REVIEW_SESSION : "is reviewed in"
    REVIEW_SESSION ||--o{ MINUTE_ENTRY : "is minuted by"
```

**Cụm 4 — Evidence & observations**

```mermaid
erDiagram
    TEAM ||--o{ SUBMISSION : submits
    MILESTONE ||--o{ SUBMISSION : "collects for"
    SUBMISSION ||--|{ ARTIFACT : contains
    TEAM ||--o| REPOSITORY : registers
    SUBMISSION ||--o{ ANALYTICS_SNAPSHOT : "is measured by"
    REPOSITORY ||--o{ COMMIT : records
    REPOSITORY ||--o{ PULL_REQUEST : records
    ANALYTICS_SNAPSHOT ||--o{ METRIC_VALUE : yields
    METRIC ||--o{ METRIC_VALUE : defines
    SUBMISSION ||--o{ AI_RUN : "is analyzed by"
    AI_RUN ||--o{ AI_CLAIM_RESULT : produces
    AI_RUN ||--o{ AI_FINDING : reports
    CLAIM ||--o{ CLAIM_OBSERVATION : "is observed as"
    TEAM ||--o{ CLAIM_OBSERVATION : "is subject of"
    STUDENT ||--o{ CLAIM_OBSERVATION : "is subject of"
    TEAM ||--o{ CONTRIBUTION_DECLARATION : declares
    STUDENT ||--o{ OGA_SCORE : earns
    REVIEW_SESSION ||--o{ DEMO_ISSUE : finds
    REVIEW_SESSION ||--o{ ATTENDANCE : records
```

**Cụm 5 — Triangulation, decision & score**

```mermaid
erDiagram
    CLAIM_OBSERVATION }|--|| CLAIM_RESULT : "is consolidated into"
    MILESTONE ||--o{ MILESTONE_DECISION : produces
    TEAM ||--o{ MILESTONE_DECISION : receives
    MILESTONE_DECISION ||--o{ CLAIM_RESULT : cites
    MILESTONE_DECISION ||--|{ DECISION_APPROVAL : "is signed by"
    MILESTONE_DECISION ||--o{ STUDENT_OUTCOME : "concludes for"
    MILESTONE_DECISION ||--o{ ACTION_ITEM : requires
    STUDENT ||--o{ STUDENT_OUTCOME : receives
    SCORE_COMPONENT ||--o{ DEFENSE_SCORE : "is scored on"
    LECTURER ||--o{ DEFENSE_SCORE : awards
    STUDENT ||--o{ DEFENSE_SCORE : receives
    DEFENSE_SCORE }|--|| STUDENT_OUTCOME : "is aggregated into"
    MILESTONE_DECISION ||--o{ CARRY_OVER : "carries forward"
    MILESTONE ||--o{ CARRY_OVER : "receives into"
```

**Entities Description**

| Thực thể | Nghĩa nghiệp vụ | Thuộc tính định danh | Cụm |
| --- | --- | --- | --- |
| `USER` | Tài khoản đăng nhập; **không giữ dữ liệu nghiệp vụ** | Email | 1 |
| `ACCOUNT_ROLE` | Một trong 4 role tài khoản mà người dùng giữ | Role name | 1 |
| `STUDENT` | Hồ sơ sinh viên, 1–1 với `USER` | Student code | 1 |
| `LECTURER` | Hồ sơ giảng viên, 1–1 với `USER` | Lecturer code | 1 |
| `TERM` | Một kỳ đồ án, có hạn chốt baseline | Term code | 1 |
| `TEAM` | Một nhóm đồ án của một kỳ | Project code | 1 |
| `MILESTONE` | Một mốc đánh giá của một kỳ; **loại mốc quyết định đánh giá cái gì và có ra kết luận hay không** | Term + Sequence | 1, 2, 3, 5 |
| `OGA_COMPONENT` | Một phần OGA của kỳ kèm trọng số và điểm sàn, theo syllabus | Term + Component code | 1 |
| `REGISTRATION_VERSION` | Một phiên bản phiếu đăng ký; v1.0 bất biến, một bản là baseline | Team + Version | 2 |
| `FEATURE` | Một tính năng nhóm cam kết trong một phiên bản phiếu | Version + Feature code | 2 |
| `CHANGE_RECORD` | Một dòng Record of Changes (Added/Modified/Deleted) gắn với action item | Version + Line no | 2 |
| `USE_CASE` | Một use case trong sổ use case của nhóm, có số transaction và trạng thái | Team + UC code | 2 |
| `DEMO_WORKFLOW` | Một workflow nhóm sẽ demo; 4–7 cái, chốt sau Review 2 | Team + Workflow code | 2 |
| `ASSESSMENT_FRAMEWORK` | Một **phiên bản bất biến** của bộ tiêu chí cho một loại mốc; nhiều mốc (nhiều kỳ) dùng chung một phiên bản; mốc `SecondDefense` không có khung riêng (§4.1) | Framework code + Version | 2 |
| `REQUIRED_DOCUMENT` **`[v1.1]`** | Một loại tài liệu (tag) mà mốc yêu cầu nhóm nộp; phiếu v1.1: *"each milestone declares … required documents"* | Milestone + Tag | 2 |
| `CLAIM` | Một điều cần kiểm: kiểu giá trị, toán tử, ngưỡng, dung sai, phạm vi hệ quả, mức trần | Framework + Claim code | 2, 4, 5 |
| `CLAIM_SOURCE` | Một trụ được phép xác minh một claim; ghi tay hay dẫn xuất, khoá kiểm tra, ngưỡng quy đổi | Claim + Source | 2 |
| `STANDARD_REF` | Tiêu chuẩn hoặc văn bản chính thức neo một claim | Claim + Standard | 2 |
| `SCORE_COMPONENT` **`[v1.1]`** | Một thành phần của ma trận điểm bảo vệ: tên, điểm tối đa, trọng số, phạm vi chấm, điểm sàn | Framework + Component code | 2, 5 |
| `TIME_SLOT` | Một slot trong ngày review của một mốc | Milestone + Date + Slot no | 3 |
| `AVAILABILITY` | Khai báo rảnh của một giảng viên hoặc một nhóm cho một slot | Subject + Slot | 3 |
| `COUNCIL` | Một hội đồng của một mốc, đủ các vai theo cấu hình | Milestone + Council no | 3 |
| `COUNCIL_SLOT` | Một hội đồng làm việc trong một slot, tại một phòng | Council + Slot | 3 |
| `ROOM` | Phòng dùng cho buổi review; **vô hiệu hoá chứ không xoá** | Room code | 3 |
| `REVIEW_SESSION` | **Một lượt review của một nhóm**: trạng thái, thời điểm khoá đánh giá, SHA bản demo, lý do huỷ | Council slot + Team | 3, 4, 5 |
| `MINUTE_ENTRY` **`[v1.1]`** | Một dòng biên bản, **gắn với người viết**, nhiều người ghi đồng thời | Session + Sequence | 3 |
| `SUBMISSION` | Bộ minh chứng của một nhóm ở một mốc: trạng thái, commit được chấm | Team + Milestone | 4 |
| `ARTIFACT` | Một tài liệu đã tải lên, có tag và số phiên bản, kèm SHA-256 | Submission + Tag + Version | 4 |
| `REPOSITORY` | Repository GitHub của nhóm | Team | 4 |
| `COMMIT`, `PULL_REQUEST` | Hoạt động repository, quy cho sinh viên qua GitHub username | Repo + SHA / number | 4 |
| `ANALYTICS_SNAPSHOT` | Ảnh chụp số đo tại commit đã niêm phong, kèm phiên bản công cụ | Submission + Taken at | 4 |
| `METRIC` | Định nghĩa một số đo: công thức, đơn vị, hướng tốt, claim nó nuôi | Metric key | 4 |
| `METRIC_VALUE` | Giá trị một metric cho một nhóm hoặc một sinh viên tại một snapshot | Snapshot + Metric + Subject | 4 |
| `AI_RUN` | Một lần chạy AI trên một bộ đã niêm phong; model, phiên bản prompt, token, chi phí | Submission + Model + Prompt version | 4 |
| `AI_CLAIM_RESULT` | Kết quả AI cho một claim: giá trị, độ tự tin, lý do, **≥ 1 vị trí minh chứng** | Run + Claim | 4 |
| `AI_FINDING` | Một phát hiện của AI; trạng thái `Open`/`Confirmed`/`Dismissed` | Run + Finding no | 4 |
| `CLAIM_OBSERVATION` | **Một trụ nói gì về một claim** cho một nhóm hoặc một sinh viên; giữ `InitialValue` | Team/Student + Milestone + Claim + Source | 4 |
| `CONTRIBUTION_DECLARATION` | Khai báo đóng góp của một sinh viên ở một mốc; tổng tỉ lệ = 100 | Team + Milestone + Student | 4 |
| `OGA_SCORE` | Điểm một phần OGA của một sinh viên | Student + Component | 4 |
| `DEMO_ISSUE` | Lỗi phát hiện khi demo, có mức độ và bước tái hiện | Session + Issue no | 4 |
| `ATTENDANCE` | Điểm danh một sinh viên trong một lượt | Session + Student | 4 |
| `CLAIM_RESULT` | **Kết quả hợp nhất một claim**: trạng thái đồng thuận, giá trị cuối, phán định, mức trần | Team/Student + Milestone + Claim | 5 |
| `MILESTONE_DECISION` | Quyết định của một mốc cho một nhóm: biên bản, kết luận, hạn chỉnh sửa, **phiên bản khung đã dùng** | Team + Milestone | 5 |
| `DECISION_APPROVAL` | Chữ ký của một thành viên hội đồng; **xoá sạch khi từ chối hoặc khi sửa** | Decision + Member | 5 |
| `STUDENT_OUTCOME` | Kết luận cho một sinh viên, kèm mã lý do; **không bao giờ tốt hơn kết luận nhóm** | Decision + Student | 5 |
| `ACTION_ITEM` | Một mục cần xử lý (Mandatory/Recommended), có hạn và phản hồi | Decision + Item no | 5 |
| `DEFENSE_SCORE` **`[v1.1]`** | **Điểm một thành viên hội đồng cho một sinh viên trên một thành phần** | Session + Scorer + Student + Component | 5 |
| `CARRY_OVER` **`[v1.1]`** | Một hạng mục không đạt được chuyển từ mốc này sang mốc sau, kèm chuỗi minh chứng | Target milestone + Team + Source decision + Item | 5 |

**Truy vết ba mức.** Mỗi thực thể ở conceptual phải tìm được ở logical và ánh xạ được sang bảng ở physical (Report 4). Chỗ nào lệch — gộp bảng, tách bảng, cố tình phi chuẩn hoá — phải ghi rõ lý do trong Report 4.

**Thực thể bị loại khỏi mức conceptual** vì là bảng kỹ thuật: `RefreshTokens`, `PasswordResetTokens`, `AuditLogs`, `Notifications`, `SystemSettings`, `PrivacyNoticeAcknowledgements`, `ImportBatches`, `ScheduleRuns`, `GeneratedReports`, `DailySlotTemplates`, `ArtifactTypes`.

#### 3.1.6 Business states

Giá trị `Status` trong database **trùng đúng** tên trạng thái trong state machine diagram của Report 4. **Mọi chuyển trạng thái phải có một function làm chủ** — chuyển trạng thái không có chủ nghĩa là không ai thực hiện được.

| Thực thể | Trạng thái | Function làm chủ việc chuyển |
| --- | --- | --- |
| `MILESTONE` | `Draft` · `SlotRegistration` · `Scheduling` · `Submission` · `Reviewing` · `Closed` | `FR-ACD-08`; `Scheduling → Submission` do `FR-SCH-10` (công bố lịch) **`[v1.1]`** |
| `ASSESSMENT_FRAMEWORK` | `Draft` · `Published` · `Archived` | `FR-FWK-04`, `FR-FWK-05` |
| `REGISTRATION_VERSION` | `Draft` · `Submitted` · `Approved` · `Baseline` | `FR-REG-02`…`05` |
| `SUBMISSION` | `Draft` · `Finalized` · `Sealed` — **`[v1.1]`** cờ `IsIncomplete` **không phải trạng thái**, là thuộc tính của bản `Sealed` | `FR-EVD-04`, `FR-EVD-05`, `FR-EVD-08` |
| `REVIEW_SESSION` | `Scheduled` · `InProgress` · `Completed` · `Cancelled` | `FR-OBS-10` (mở/khoá/đóng); `FR-SCH-12` (huỷ) |
| `CLAIM_OBSERVATION` | `Declared` · `Confirmed` · `Recorded` · `Unavailable` | `FR-OBS-01`…`07`; `FR-TRI-01`; `BR-34` |
| `CLAIM_RESULT` | `Pending` · `SingleSource` · `Consistent` · `Conflict` · `Resolved` | `FR-TRI-02`, `FR-TRI-04` |
| `AI_RUN` | `Queued` · `Running` · `Succeeded` · `Failed` | `FR-AI-01`, `FR-AI-02` |
| `AI_FINDING` | `Open` · `Confirmed` · `Dismissed` | `FR-AI-03`, `FR-AI-04` |
| `MILESTONE_DECISION` | `Draft` · `PendingApproval` · `Approved` · `Published` | `FR-TRI-06`, `08`, `09` |
| `ACTION_ITEM` | `Open` · `Submitted` · `Verified` · `Rejected` | `FR-TRI-07`, `11`, `12` |
| `USE_CASE.TeamStatus` | `NotStarted` · `InProgress` · `Completed` · `Dropped` | `FR-REG-06`; `BR-33` |
| `MILESTONE_DECISION.FollowUpResult` | `Completed` · `Failed` | `FR-TRI-10` |
| **Kết luận** (3 cột) | `Pass` · `PassWithRevisions` · `RetakeDefense2` · `Redo` | `FR-TRI-05`, `FR-TRI-06`; `BR-28` |
| `CARRY_OVER` **`[v1.1]`** | `Pending` · `Scheduled` · `Resolved` · `Failed` | `FR-TRI-14` |

---

### 3.2 Functional requirement specification

**98 function · 12 module.** Mã function là **vĩnh viễn**: function bị bỏ thì ghi `Deprecated`, không dùng lại mã.

| Nguồn | Số function |
| --- | --- |
| FR v2.4 — giữ nguyên độ ưu tiên; nội dung chỉ đổi ở chỗ đánh dấu **`[v1.1]`** | **92** |
| Thêm sau Review 1, đặc tả lần đầu tại tài liệu này **`[v1.1]`** | **6** |
| **Tổng** | **98** — Must **85** · Should **12** · Could **1** |

**92 function cũ không còn "nguyên văn" FR v2.4.** Ba loại thay đổi, đều theo phiếu v1.1, đều được đánh dấu `[v1.1]` ngay tại chỗ và tổng hợp ở §3.2.13:

1. **Tổng quát hoá cho 5 mốc** — chỗ FR v2.4 viết "Hội đồng 1.1" được viết lại theo `MilestoneType` / `OutcomeMode` (`REG-06`, `OBS-03`, `OBS-10`, `TRI-04`, `TRI-05`, `TRI-06`, `TRI-12`, `ANL-04`, `FWK-06`).
2. **Đổi actor** — cấu hình nghiệp vụ chuyển từ `ADM` sang `PM` (`ACD-01`, `ACD-07`, `FWK-01`…`05`), vì phiếu v1.1 §3.2c giao Admin **chỉ** phần vận hành kỹ thuật.
3. **Thêm tiêu chí chấp nhận** cho các cam kết của phiếu v1.1 (`ACD-04`, `ACD-08`, `ACD-09`, `SCH-05`, `SCH-06`, `SCH-10`, `EVD-04`, `EVD-05`, `USR-05`, `RPT-05`).

File `FA26SE121_TRIASSESS_Functional-Requirements_full_VI_v1.1.md` là **bản xuất nguyên văn FR v2.4** (92 FR) để đính kèm phiếu; nó **không** phản ánh ba loại thay đổi trên. Khi hai tài liệu lệch nhau, **§3.2 của tài liệu này đúng**.

Phân bố sau khi thêm 6 function:

| Mã | Module | Thư mục code | Function | Thay đổi |
| --- | --- | --- | --- | --- |
| AUTH | Xác thực | `Auth` | 6 | — |
| USR | Người dùng và hệ thống | `Users` | **6** | +1 |
| ACD | Thiết lập học vụ | `Academic` | **9** | +1 |
| REG | Phạm vi và truy vết | `Registration` | 10 | — |
| FWK | Khung đánh giá | `Framework` | **7** | +1 |
| SCH | Xếp lịch | `Scheduling` | 13 | — |
| EVD | Minh chứng | `Evidence` | 8 | — |
| OBS | Ghi nhận của các nguồn | `Observations` | **11** | +1 |
| AI | AI Assessment Service | `Ai` | 5 | — |
| ANL | Analytics Engine | `Analytics` | 4 | — |
| TRI | Triangulation và quyết định | `Triangulation` | **14** | +2 |
| RPT | Báo cáo | `Reporting` | 5 | — |

**Cột "Tên chức năng"** là nhãn 2–6 từ, dùng làm tiêu đề mục trong Report, nhãn màn hình và menu ở frontend, và commit message. Cột **Yêu cầu** là văn bản yêu cầu và là **căn cứ nghiệp vụ duy nhất**; khi hai cột lệch nghĩa, Yêu cầu đúng và tên phải sửa.

#### 3.2.1 AUTH — Xác thực (6)

Trường dùng tài khoản Google, nên **Google là cách đăng nhập chính** (`BR-15`); mật khẩu chỉ là dự phòng.

| ID | Tên chức năng | Yêu cầu | Actor | Pri | Tiêu chí chấp nhận |
| --- | --- | --- | --- | --- | --- |
| `FR-AUTH-01` | Đăng nhập Google OAuth | Đăng nhập Google OAuth (OIDC) cho tài khoản đã được cấp | All | Must | • Email lạ → *"Tài khoản chưa được cấp quyền"* (`BR-20`)<br>• Lần đầu lưu `GoogleSubjectId`; các lần sau khớp theo nó, **không khớp theo email**<br>• Tài khoản `IsActive = 0` bị từ chối |
| `FR-AUTH-02` | Cấp và xoay vòng token | Access token ngắn hạn và refresh token xoay vòng | SYS | Must | • 15 phút / 7 ngày<br>• Dùng lại token đã thu hồi → **thu hồi cả chuỗi** |
| `FR-AUTH-03` | Tạo và đổi mật khẩu dự phòng | Tạo hoặc đổi mật khẩu dự phòng sau khi đã đăng nhập | All | Should | • Chính sách theo `NFR-06`; đổi mật khẩu **thu hồi các phiên khác** |
| `FR-AUTH-04` | Đăng nhập bằng mật khẩu | Đăng nhập bằng email và mật khẩu | All | Should | • 5 lần sai → khoá **15 phút**<br>• Thông báo lỗi **không tiết lộ** email có tồn tại hay không |
| `FR-AUTH-05` | Đặt lại mật khẩu qua email | Đặt lại mật khẩu qua link gửi email | All | Should | • Hiệu lực **30 phút**, dùng một lần, **chỉ khi tài khoản đã có mật khẩu** |
| `FR-AUTH-06` | Đăng xuất | Đăng xuất | All | Must | • Thu hồi refresh token hiện tại |

#### 3.2.2 USR — Người dùng và hệ thống (6)

Mọi tài khoản đến từ import; **không có tự đăng ký và không tạo tay** (`BR-06`, `BR-20`).

**Ai dùng module này.** Không chỉ Admin: `USR-04` là của **sinh viên**, `USR-05` là của **mọi người dùng** (Admin chỉ soạn nội dung). Program Manager và GVHD **đọc** dữ liệu người dùng nhưng qua module của việc họ làm (ACD, SCH, ANL), không qua màn hình quản trị.

**`[v1.1]` Nguồn của dữ liệu hồ sơ là import.** Họ tên, ngành, khoá, bộ môn đến từ file import và **chỉ** được sửa bằng cách import lại (`FR-ACD-02`, `06`). Email, mã sinh viên, mã giảng viên là khoá để import khớp dòng — **không bao giờ đổi**. Nhờ vậy dữ liệu hồ sơ chỉ có **một nguồn**: không có chuyện Admin sửa rồi lần import sau ghi đè hoặc bỏ qua.

| ID | Tên chức năng | Yêu cầu | Actor | Pri | Tiêu chí chấp nhận |
| --- | --- | --- | --- | --- | --- |
| `FR-USR-01` | Quản lý người dùng và role tài khoản | Tra cứu, vô hiệu hoá và kích hoạt lại người dùng; gán role tài khoản | ADM | Must | • Một người giữ nhiều role; ADM cấp `ProgramManager` cho giảng viên đã import<br>• Admin đầu tiên được **seed lúc deploy**<br>• **Không xoá cứng**<br>• **`[v1.1]`** "Sửa" người dùng là **đổi trạng thái hoạt động và role** — không sửa hồ sơ (xem đoạn trên)<br>• **`[v1.1]`** Role `Student` và `Lecturer` **chỉ do import gán**; ADM chỉ cấp và thu hồi `Admin`, `ProgramManager`<br>• **`[v1.1]`** `ProgramManager` chỉ cấp cho tài khoản **có hồ sơ giảng viên**; `Admin` **không** cấp cho tài khoản có role `Student` — sinh viên là đối tượng được đánh giá<br>• **`[v1.1]`** Luôn còn **ít nhất một Admin đang hoạt động**: chặn cả thu hồi role lẫn vô hiệu hoá Admin cuối cùng, kể cả khi Admin tự làm với chính mình; kiểm và ghi trong **cùng một transaction** để hai Admin thao tác song song không cùng vượt qua<br>• **`[v1.1]`** Vô hiệu hoá thì **thu hồi mọi refresh token** của người đó. Người đang có phân công (GVHD, thành viên hội đồng) **vẫn vô hiệu hoá được**; response liệt kê các phân công còn hiệu lực để ADM báo PM thay người (`FR-SCH-13`)<br>• **`[v1.1]`** Tra cứu: lọc theo từ khoá (email, họ tên, mã), role, trạng thái, GitHub username; phân trang |
| `FR-USR-02` | Quản lý cấu hình hệ thống | Quản lý cấu hình hệ thống | ADM | Should | • **Không lưu secret** dưới dạng setting<br>• **`[v1.1]`** **Lùi tới khi làm module AI.** Các thứ cấu hình được đã có chỗ riêng (thông báo — `USR-05`; AI theo kỳ — `Terms.AiEnabled`; khuôn slot, tag — `SCH-01`, `EVD-06`); thứ còn lại là model LLM và hạn mức token (`NFR-25`, `NFR-27`), thuộc module AI. Khi làm: chỉ sửa được **danh mục khoá do code khai**, có kiểu và giới hạn giá trị; không tạo, không xoá khoá |
| `FR-USR-03` | Tra cứu audit log | Tra cứu audit log | ADM | Must | • Lọc theo người dùng, entity, ngày; hiện **giá trị cũ và mới**<br>• **`[v1.1]`** Lọc entity theo **loại**, hoặc theo **loại + id** (lịch sử của một bản ghi); lọc theo hành động<br>• **`[v1.1]`** **Bắt buộc** khoảng thời gian, tối đa **31 ngày** — bảng lớn nhất hệ thống, truy vấn không giới hạn sẽ vượt `NFR-01`<br>• **`[v1.1]`** Giá trị cũ và mới trả dưới dạng **object**; kèm email và họ tên người thực hiện; mới nhất trước<br>• **`[v1.1]`** Chỉ ADM — audit log có IP và giá trị cũ của mọi bảng<br>• **`[v1.1]`** Thời hạn lưu audit log chưa chốt — §5.3 #28 |
| `FR-USR-04` | Khai GitHub username | Sinh viên tự khai GitHub username | LDR, MEM; ADM gỡ khi bị chiếm | Must | • **Duy nhất** trong toàn bộ sinh viên<br>• **`[v1.1]`** Đúng luật đặt tên của GitHub: 1–39 ký tự, chỉ chữ, số và gạch nối, không bắt đầu hay kết thúc bằng gạch nối, không có hai gạch nối liền nhau. **Không phân biệt hoa thường** — lưu chữ thường, ép trùng bằng unique index<br>• **`[v1.1]`** Đổi được **bất cứ lúc nào**, không khoá sau niêm phong: số đo đã niêm phong được **lưu** ở `MetricValues`, đổi username chỉ có hiệu lực cho lần đo sau. **Không** xoá về trống<br>• **`[v1.1]`** **Username bị chiếm**: ADM tra được tài khoản đang giữ một username và **gỡ** nó kèm **lý do bắt buộc**, ghi `AuditLogs`; sinh viên kia phải khai lại<br>• **`[v1.1]`** Chưa xác minh username có thật trên GitHub — §5.3 #29<br>• **`[v1.1]`** Người xem được dashboard của nhóm (`ANL-03`) thì xem được username của nhóm đó; không có endpoint tra username tự do cho người không phải ADM |
| `FR-USR-05` | Thông báo xử lý dữ liệu và ghi nhận xác nhận | Hiện thông báo xử lý dữ liệu và ghi nhận xác nhận của từng người trước lần dùng đầu và mỗi khi phiên bản thông báo đổi | All; ADM soạn | Must | • Thông báo nêu: lưu gì, để làm gì, bao lâu, **tài liệu và mã nguồn được gửi cho nhà cung cấp LLM nào**, liên hệ ai<br>• Chưa xác nhận thì **không vào được trang nào khác**<br>• Lưu xác nhận **theo từng phiên bản**<br>• **`[v1.1]`** Kèm một lựa chọn **tách riêng, không bắt buộc**: đồng ý cho dữ liệu của mình được dùng trong nghiên cứu (RQ2). Không đồng ý **không chặn** việc dùng nền tảng; đổi ý được ở `SCR-04`. Phiếu v1.1 §3.3c: *"Data come from platform logs of consenting participants"*<br>• **`[v1.1]`** ADM soạn bằng **5 trường bắt buộc** đúng 5 mục trên; nền tảng ghép thành nội dung hiển thị — nhờ vậy "nêu đủ" **kiểm được**<br>• **`[v1.1]`** Số phiên bản **do nền tảng tự tăng** (1, 2, 3…), cấp trong transaction<br>• **`[v1.1]`** Mỗi phiên bản có **thời điểm hiệu lực**, mặc định là lúc đăng. Trước thời điểm đó phiên bản cũ vẫn hiệu lực; người dùng **thấy nhắc** và **xác nhận trước được** phiên bản chờ, nhưng **chưa bị chặn** — tới giờ chuyển, ai đã xác nhận trước thì không bị gián đoạn; đăng phiên bản mới giữa tuần review không được làm hội đồng đang ngồi buổi nhận `403`. Tối đa **một** phiên bản chờ; phiên bản chờ **rút lại được** trước khi hiệu lực — bản xác nhận sớm của nó (nếu có) vẫn được giữ làm bằng chứng<br>• **`[v1.1]`** **Mọi phiên bản được lưu nguyên vẹn** (`PrivacyNoticeVersions`): bản xác nhận là bằng chứng người dùng đã được thông báo về **nội dung nào**<br>• **`[v1.1]`** ADM xem danh sách ai chưa xác nhận phiên bản hiện hành, lọc theo role |
| `FR-USR-06` **`[v1.1]`** | Xuất báo cáo phân quyền | Xuất báo cáo phân quyền: ai đang giữ role nào và assignment nào, ở nhóm nào và mốc nào | ADM; PM xem phần xung đột | Must | • Một dòng cho mỗi cặp *người × (role hoặc assignment)*, kèm nhóm, mốc, vai, ngày cấp, trạng thái tài khoản<br>• Có **mục kiểm tra xung đột**: người vừa là GVHD vừa là thành viên hội đồng của **cùng một nhóm** (vi phạm `BR-02`), số thành viên mỗi vai không khớp `RoundCouncilRoles`, nhóm không có đúng một leader, tài khoản `IsActive = 0` còn assignment đang hiệu lực<br>• Lọc được theo kỳ, mốc, nhóm, role<br>• Xuất **Excel và CSV**; lưu vào `GeneratedReports` kèm người xuất và thời điểm<br>• **Chỉ `Admin` xuất file**; mọi lần xuất ghi `AuditLogs` với `Action = Export`<br>• **`[v1.1]`** **PM xem được mục xung đột** của mốc mình đang xếp lịch (không xuất file): lỗi mà báo cáo phát hiện là lỗi xếp lịch, và PM là người sửa<br>• **`[v1.1]`** **Làm sau module ACD và SCH**: bốn trong năm mục kiểm tra đọc bảng của hai module đó (phiếu: TP5) |

**`FR-USR-06` là yêu cầu trực tiếp của Review 1** (*"xuất báo cáo phân quyền"*). Nó không chỉ là báo cáo để đọc — mục kiểm tra xung đột biến nó thành **công cụ phát hiện lỗi cấu hình trước buổi**, vì `BR-02` bị vi phạm thì toàn bộ tam giác hóa của nhóm đó mất giá trị.

**`[v1.1]` Thứ tự hiện thực của module:** `USR-05` phần người dùng đã làm cùng AUTH · đợt này: `USR-01`, `03`, `04`, `05` phần ADM · `USR-02` cùng module AI · `USR-06` sau ACD và SCH.

#### 3.2.3 ACD — Thiết lập học vụ (9)

Nơi khai báo quy trình của kỳ. Đây cũng là nơi hiện thực `NFR-21`: đổi mốc, thành phần hội đồng, trọng số OGA là **sửa dữ liệu**, không deploy lại.

| ID | Tên chức năng | Yêu cầu | Actor | Pri | Tiêu chí chấp nhận |
| --- | --- | --- | --- | --- | --- |
| `FR-ACD-01` | Quản lý kỳ học | Quản lý kỳ học, gồm hạn chốt baseline | **PM `[v1.1]`** | Must | • `EndDate > StartDate`<br>• **`[v1.1]`** PM đặt và gia hạn `BaselineDeadline` (chốt việc còn mở #7)<br>• Bật/tắt AI của kỳ vẫn là của ADM (`FR-AI-05`) |
| `FR-ACD-02` | Import danh sách nhóm | Import danh sách nhóm của kỳ (nhóm, sinh viên, leader, GVHD) | PM | Must | • **Idempotent**, khớp theo email, mã sinh viên, mã đề tài<br>• Báo lỗi **theo dòng**; dòng hợp lệ vẫn được import<br>• Dùng lại giảng viên đã import<br>• **`[v1.1]`** Import lại **cập nhật** họ tên, ngành, khoá của sinh viên đã có; **không bao giờ** đổi email, mã sinh viên — import là nguồn duy nhất của dữ liệu hồ sơ (`FR-USR-01`) |
| `FR-ACD-03` | Tạo và sửa nhóm thủ công | Tạo và sửa nhóm thủ công | PM | Should | • Đúng **một** leader; tối đa **2** GVHD |
| `FR-ACD-04` | Cấu hình mốc đánh giá | Tạo và cấu hình mốc: loại, khung đánh giá, vai trò hội đồng, các hạn, chính sách phản biện, quy tắc slot | PM | Must | • Khung phải `Published` và **cùng `MilestoneType`**<br>• Giá trị mặc định theo §4.2<br>• Sửa được khi mốc còn `Draft` hoặc `SlotRegistration`<br>• **`[v1.1]`** `MilestoneType` nhận **5 giá trị**; mốc khai thêm `OutcomeMode` và, với `SecondDefense`, `SourceRoundId` (§4.1)<br>• **`[v1.1]`** Mốc khai **thứ tự** trong chuỗi (`Sequence`) và **danh sách tài liệu bắt buộc** — tập tag ở `RoundRequiredArtifactTypes`, chỉ chọn tag đang hoạt động (phiếu v1.1: *"each milestone declares its type, order, required documents, council roles, deadlines and one version of the assessment framework"*) |
| `FR-ACD-05` | Sửa mô tả đề tài | Leader sửa mô tả đề tài | LDR | Could | |
| `FR-ACD-06` | Import danh sách giảng viên | Import danh sách giảng viên | ADM, PM | Must | • Idempotent; giảng viên thiếu thì báo, **không tự vô hiệu hoá**<br>• **`[v1.1]`** Import lại **cập nhật** họ tên, bộ môn của giảng viên đã có; **không bao giờ** đổi email, mã giảng viên — import là nguồn duy nhất của dữ liệu hồ sơ (`FR-USR-01`) |
| `FR-ACD-07` | Cấu hình các phần OGA | Cấu hình các phần OGA của kỳ (tên, trọng số, điểm sàn từng phần) theo syllabus hành dụng | **PM `[v1.1]`** | Must | • Seed từ syllabus; **tổng trọng số = 100**<br>• **Khoá lại** khi kỳ đã có điểm OGA đầu tiên |
| `FR-ACD-08` | Chuyển trạng thái mốc | Chuyển trạng thái của một mốc theo vòng đời đã định | PM | Must | • Thứ tự bắt buộc `Draft → SlotRegistration → Scheduling → Submission → Reviewing → Closed`; **không nhảy cóc**<br>• `Draft → SlotRegistration` yêu cầu: `FrameworkId` trỏ khung đã `Published` cùng `MilestoneType`, đã cấu hình `RoundCouncilRoles`, đã sinh `TimeSlots`, đã đặt `SlotRegistrationDeadline`. **`[v1.1]`** Riêng mốc `SecondDefense`: `FrameworkId` để trống, thay bằng `SourceRoundId` trỏ một mốc binding **cùng kỳ** (§4.1)<br>• `SlotRegistration → Scheduling` khi PM đóng đợt đăng ký; **liệt kê** nhóm chưa đủ `RequiredTeamSlots` và giảng viên chưa đăng ký slot nào trước khi cho chuyển<br>• `Scheduling → Submission` **tự động khi lịch được công bố** (`FR-SCH-10`) — **`[v1.1]`** phiếu v1.1: *"Schedules are published before the submission window"*. FR v2.4 chuyển ngay khi áp dụng lần chạy (`FR-SCH-06`), tức cửa sổ nộp có thể mở trước khi ai biết lịch<br>• `Submission → Reviewing` khi `TimeSlot` sớm nhất bắt đầu, hoặc PM chuyển sớm<br>• `Reviewing → Closed` **chỉ khi** mọi `ReviewSessions` ở `Completed`/`Cancelled` **và** mọi `MilestoneDecisions` ở `Published`; không thoả thì liệt kê mục còn thiếu<br>• Quay lui chỉ cho `SlotRegistration → Draft`, và chỉ khi chưa có availability nào<br>• Mốc `Closed` là **chỉ đọc**; mọi lần chuyển ghi `AuditLogs`<br>• **`[v1.1]`** Áp dụng **nguyên vẹn cho cả 5 loại mốc** |
| `FR-ACD-09` **`[v1.1]`** | Clone chuỗi mốc của kỳ trước | Tạo chuỗi mốc của một kỳ mới bằng cách clone từ một kỳ đã có, rồi sửa | PM | Must | • Chọn kỳ nguồn và kỳ đích; kỳ đích **phải chưa có mốc nào**<br>• Clone: toàn bộ `AssessmentRounds` (loại, thứ tự, `OutcomeMode`, `ReviewerPolicy`, `RequiredTeamSlots`, `TeamsPerCouncilSlot`, `MaxSessionsPerLecturer`, `DecisionPublishHours`, `FinalizeCutoffHours`), `RoundCouncilRoles`, **`RoundRequiredArtifactTypes`**, và **tham chiếu tới cùng phiên bản khung đã `Published`**<br>• **Không** clone: ngày và các hạn cụ thể, `TimeSlots`, availability, hội đồng, nhóm, kết quả — mọi mốc mới về `Draft` với các cột thời gian **null**, PM phải đặt lại<br>• `SourceRoundId` của mốc `SecondDefense` được **ánh xạ lại sang mốc tương ứng trong kỳ đích**, không trỏ sang kỳ cũ<br>• PM chọn **giữ phiên bản khung cũ** hoặc **trỏ sang phiên bản mới hơn** đã `Published` cùng `MilestoneType`; không bao giờ clone khung ở trạng thái `Draft`<br>• Số mốc sau clone **sửa được**: thêm, bớt, đổi thứ tự — nghiệm thu `NFR-21` bằng cách dựng được chuỗi 5 mốc của Fall 2026 **và** một chuỗi có số mốc khác, **chỉ bằng cấu hình**<br>• Một lần clone ghi lại kỳ nguồn, kỳ đích, người thực hiện, thời điểm và danh sách mốc đã tạo; ghi `AuditLogs`<br>• **Không cần đổi code, không cần redeploy** |

**`FR-ACD-09` là điều kiện tiên quyết của mục tiêu thứ hai của đề tài** — trường chạy pilot kỳ sau với quy định có thể đã đổi. Nếu phải sửa code để dựng chuỗi mốc kỳ mới thì hệ thống chết khi nhóm tốt nghiệp.

#### 3.2.4 REG — Phạm vi và truy vết (10)

Hướng dẫn v1.3 §01 đặt nguyên tắc xuyên suốt: *tính năng → use case → thiết kế → test case → kịch bản demo*, và hội đồng đối chiếu chính xác theo chuỗi này. Không có module REG, hệ thống không biết nhóm đã **hứa** gì để so với cái đã **làm**.

| ID | Tên chức năng | Yêu cầu | Actor | Pri | Tiêu chí chấp nhận |
| --- | --- | --- | --- | --- | --- |
| `FR-REG-01` | Nạp phiếu đăng ký v1.0 | Tải phiếu đăng ký v1.0 kèm danh sách tính năng | PM, SUP | Must | • Tạo thẳng ở trạng thái `Approved`; **không bao giờ sửa được** (`BR-25`) |
| `FR-REG-02` | Tạo phiên bản phiếu và Record of Changes | Tạo phiên bản mới từ bản gần nhất, sửa tính năng, viết Record of Changes | LDR | Must | • Tính năng được **chép từ phiên bản trước**<br>• Mỗi dòng thay đổi là Added/Modified/Deleted và **gắn với một action item của Review 1** hoặc ghi căn cứ khác<br>• Bị chặn khi đã có baseline |
| `FR-REG-03` | Gửi phiên bản phiếu cho GVHD | Gửi phiên bản cho GVHD | LDR | Must | • Bắt buộc có file đính kèm; lưu **SHA-256** |
| `FR-REG-04` | Duyệt hoặc trả lại phiên bản phiếu | Duyệt hoặc trả lại phiên bản đã gửi | SUP | Must | • Trả lại **bắt buộc có nhận xét** |
| `FR-REG-05` | Chốt baseline | Đánh dấu một phiên bản đã duyệt là baseline | SUP | Must | • Chỉ **trước** `Terms.BaselineDeadline`; mỗi nhóm **một** baseline; thông báo cho nhóm |
| `FR-REG-06` | Quản lý sổ use case | Quản lý sổ use case (mã, tên, tính năng, có đăng ký ở Report 3, số transaction, trạng thái) | LDR | Must | • Tính năng phải thuộc baseline khi baseline đã có<br>• Use case bị bỏ hoặc đổi **phải có ghi chú**<br>• Sửa được tới khi bộ minh chứng của mốc `EligibilityCommittee` (Council 1.1) bị niêm phong — **mốc binding đầu tiên** của chuỗi, nơi B1/B2 đếm use case **`[v1.1]`** |
| `FR-REG-07` | Xác nhận trạng thái use case | Xác nhận trạng thái use case của nhóm | SUP | Must | • Xác nhận từng cái hoặc hàng loạt; **đổi trạng thái sau đó thì xác nhận bị xoá** |
| `FR-REG-08` | Đăng ký demo workflow | Đăng ký demo workflow kèm use case bao phủ, actor, tiền điều kiện, kết quả mong đợi, người demo, thời lượng | LDR | Must | • **4–7 workflow**; ít nhất một có nhánh ngoại lệ; mọi main actor xuất hiện (cảnh báo nếu thiếu) |
| `FR-REG-09` | Chốt danh sách demo workflow | Chốt danh sách workflow khi quyết định Review 2 được công bố; sau đó chỉ đổi khi có ghi chú của GVHD hoặc phản biện | SYS, SUP, REV | Must | • Thay đổi sau khi chốt được ghi vào audit log |
| `FR-REG-10` | Ma trận truy vết | Ma trận truy vết: tính năng baseline → use case → workflow → kết quả demo, và các tính năng baseline **chưa có use case hoàn thành** | Người được phân công | Must | • **Xuất được**; dùng trong hồ sơ minh chứng |

#### 3.2.5 FWK — Khung đánh giá (7)

Module làm cho hệ thống dùng được nhiều kỳ. Đổi quy định mà không sửa code là điều kiện tiên quyết để trường chạy pilot kỳ sau.

| ID | Tên chức năng | Yêu cầu | Actor | Pri | Tiêu chí chấp nhận |
| --- | --- | --- | --- | --- | --- |
| `FR-FWK-01` | Tạo khung và định nghĩa nhận định | Tạo khung nháp cho một loại mốc và định nghĩa nhận định (nhóm, kiểu giá trị, phạm vi, toán tử, ngưỡng, dung sai, cờ trọng yếu, mức trần, hướng dẫn) | **PM `[v1.1]`** | Must | • Mã nhận định **duy nhất trong khung**<br>• **`[v1.1]`** Khung của `MilestoneType = DefenseCommittee` khai **`ScoreComponents`** thay cho mức trần: mã, tên, điểm tối đa, trọng số, phạm vi chấm (`Team`/`Individual`), điểm sàn; **tổng trọng số = 100** |
| `FR-FWK-02` | Khai nguồn bằng chứng của nhận định | Định nghĩa cho từng nhận định: các nguồn (Internal, External, Industry), bắt buộc hay không, ghi tay hay dẫn xuất, `CheckKey` và ngưỡng quy đổi mức cho nguồn dẫn xuất | **PM `[v1.1]`** | Must | • **Nhận định `Individual` không được có nguồn Industry AI** (`BR-22`)<br>• `CheckKey` phải tồn tại trong danh mục quy tắc, metric hoặc kiểm tra AI |
| `FR-FWK-03` | Neo nhận định vào tiêu chuẩn | Neo nhận định vào tiêu chuẩn hoặc văn bản chính thức | **PM `[v1.1]`** | Should | • Hiện **trên màn hình ghi nhận** |
| `FR-FWK-04` | Publish khung đánh giá | Publish khung sau khi kiểm tra hợp lệ | **PM `[v1.1]`** | Must | • Mọi nhận định có ≥ 1 nguồn; nhận định Number/YesNo có toán tử và ngưỡng; **mức trần chỉ có ở khung `EligibilityCommittee`**<br>• **`[v1.1]`** Khung `DefenseCommittee` phải có ≥ 1 `ScoreComponent` và tổng trọng số = 100; khung `SecondDefense` **không khai tiêu chí riêng** mà kế thừa từ mốc nguồn (§4.1)<br>• Đã `Published` là **chỉ đọc** (`BR-21`) |
| `FR-FWK-05` | Tạo phiên bản khung mới | Tạo phiên bản mới từ một khung đã có | **PM `[v1.1]`** | Must | • **Sao chép sâu**; version + 1; trạng thái `Draft` |
| `FR-FWK-06` | Seed khung cho các mốc | Cung cấp khung seed cho các mốc của Fall 2026 | SYS | Must | • Nạp bằng **database seeder idempotent**, tra theo khoá nghiệp vụ<br>• `SE-REVIEW-1 v1` (11 nhận định) · `SE-REVIEW-2 v1` (13 nhận định) · `SE-COMMITTEE-1.1 v1` (25 nhận định)<br>• **`[v1.1]`** `SE-DEFENSE-1.2 v1` (ma trận điểm) — **chờ GVHD duyệt bộ thành phần điểm** trước khi seed |
| `FR-FWK-07` **`[v1.1]`** | Lịch sử phiên bản tiêu chí | Cho xem lịch sử các phiên bản của một khung, khác biệt giữa hai phiên bản, và **phiên bản nào đã được dùng cho quyết định nào** | PM, SUP, CNC | Must | • Liệt kê mọi phiên bản của một mã khung theo thứ tự, kèm trạng thái, người publish, thời điểm, và `SupersedesFrameworkId` để thấy chuỗi kế thừa<br>• **So sánh hai phiên bản**: nhận định thêm / bỏ / đổi, và với mỗi nhận định đổi thì chỉ rõ cột nào đổi (ngưỡng, dung sai, mức trần, cờ trọng yếu, nguồn, `CheckKey`)<br>• Từ một phiên bản xem được **danh sách mốc đã dùng nó** và **các quyết định đã công bố dựa trên nó**<br>• Từ một `MilestoneDecisions` đã công bố **truy ngược được về đúng phiên bản khung đã dùng** — `MilestoneDecisions` lưu `FrameworkId` và `FrameworkVersion` tại thời điểm soạn, **không đọc lại từ mốc** (vì mốc có thể được PM trỏ sang khung khác về sau)<br>• **Chỉ đọc**: không có thao tác sửa hay xoá ở đây; mọi thay đổi vẫn phải qua `FR-FWK-05`<br>• Kết quả của kỳ trước **vẫn giải thích được** dù kỳ sau đã đổi ngưỡng (`BR-21`) |

**`FR-FWK-07` trả lời đúng hai yêu cầu của Review 1** (*"lịch sử tiêu chí"*, *"chú ý sync dữ liệu giữa các rev"*) và là điều kiện để phiếu v1.1 giữ được câu *"each decision records the version it used"*. Nó cũng vá một lỗ hổng thật: `AssessmentRounds.FrameworkId` **sửa được** khi mốc còn `Draft`/`SlotRegistration`, nên nếu quyết định không tự lưu phiên bản thì truy vết sẽ trỏ sai sau khi PM đổi cấu hình.

#### 3.2.6 SCH — Xếp lịch (13)

Hai pha: pha 1 giải ràng buộc cứng về con người, pha 2 gán phòng — vì phòng thường được cấp sau (`BR-16`).

| ID | Tên chức năng | Yêu cầu | Actor | Pri | Tiêu chí chấp nhận |
| --- | --- | --- | --- | --- | --- |
| `FR-SCH-01` | Quản lý khuôn slot trong ngày | Quản lý khuôn slot trong ngày | ADM | Must | • Slot **đã sinh** không bị ảnh hưởng |
| `FR-SCH-02` | Sinh slot cho ngày review | Sinh slot cho các ngày review được chọn | PM | Must | • **5 slot mỗi ngày**; không trùng |
| `FR-SCH-03` | Giảng viên đăng ký lịch rảnh | Giảng viên đăng ký lịch rảnh | LEC | Must | • **Không giới hạn** số slot; tới hạn chung của mốc |
| `FR-SCH-04` | Nhóm đăng ký lịch rảnh | Nhóm đăng ký lịch rảnh | LDR | Must | • **Đúng `RequiredTeamSlots`, lưu trong một transaction**, tới hạn chung |
| `FR-SCH-05` | Chạy xếp lịch pha 1 | Chạy xếp lịch pha 1: lập hội đồng đủ vai, xếp nhóm vào slot và vị trí | PM | Must | • Ràng buộc cứng **H1–H9** (§3.2.6.1)<br>• Ghi lại lần chạy; **giải thích được khi vô nghiệm**<br>• **`[v1.1]`** Xếp lịch **không phụ thuộc việc nộp tài liệu**: mọi nhóm của mốc (trừ nhóm `Suspended`) đều được xếp, kể cả nhóm chưa tải lên gì — lịch được áp dụng và công bố **trước** cửa sổ nộp (`Scheduling → Submission`). Trả lời Review 1: *"ko nộp doc thì có xếp lịch ko"* |
| `FR-SCH-06` | So sánh và áp dụng lần chạy | So sánh các lần chạy và áp dụng một lần | PM | Must | • Mỗi pha chỉ **một** lần chạy được áp dụng; áp dụng thì **tính `LockAt`**<br>• **`[v1.1]`** Áp dụng **không** chuyển trạng thái mốc — việc đó thuộc `FR-SCH-10` |
| `FR-SCH-07` | Lập hội đồng và xếp lịch thủ công | Lập hội đồng và xếp nhóm thủ công, hoặc điều chỉnh lịch đã áp dụng | PM | Must | • **Dùng chung bộ kiểm tra** với `FR-SCH-05`, `12`, `13`; chuyển nhóm thì **tính lại `LockAt`** |
| `FR-SCH-08` | Quản lý phòng | Quản lý phòng | PM | Should | • **Vô hiệu hoá, không xoá** |
| `FR-SCH-09` | Gán phòng pha 2 | Chạy gán phòng pha 2 hoặc gán thủ công | PM | Should | • Một hội đồng một phòng mỗi slot; báo **số lần đổi phòng** |
| `FR-SCH-10` | Công bố lịch | Công bố lịch và gửi thông báo | PM | Must | • Thông báo cho **mọi** thành viên hội đồng và **mọi** thành viên nhóm<br>• **`[v1.1]`** Yêu cầu mốc ở `Scheduling` và đã có lần chạy pha 1 được áp dụng (hoặc lịch lập tay đủ mọi nhóm); công bố thì **chuyển mốc sang `Submission`** — mở cửa sổ nộp (`FR-ACD-08`)<br>• Gán phòng (pha 2) **không** phải điều kiện: phòng thêm được sau khi công bố (`BR-16`) |
| `FR-SCH-11` | Xem lịch của mình | Xem lịch của mình kèm vai trò, giờ, phòng, hội đồng | LEC, LDR, MEM | Must | |
| `FR-SCH-12` | Huỷ hoặc xếp lại lượt review | Huỷ hoặc xếp lại một lượt review | PM | Must | • Huỷ đặt `Status = Cancelled` và **bắt buộc có lý do** (`CancellationReason`); lượt đã `Completed` **không huỷ được**<br>• Không huỷ được khi `MilestoneDecisions` của nhóm ở mốc đó đã `Approved`/`Published`<br>• Xếp lại = gán lượt sang `CouncilSlot` khác, **dùng chung bộ kiểm tra**, và **tính lại `LockAt`**<br>• Bộ minh chứng **đã `Sealed` thì giữ nguyên** dù `LockAt` mới muộn hơn (`BR-19`); cảnh báo PM rằng nhóm vẫn được chấm trên bản đã niêm phong<br>• Cả hai thao tác thông báo cho nhóm và hội đồng liên quan, ghi `AuditLogs` |
| `FR-SCH-13` | Thay thành viên hội đồng | Thay một thành viên hội đồng sau khi lịch đã áp dụng | PM | Must | • **Chỉ khi mọi `ReviewSessions` của hội đồng đó còn `Scheduled`**<br>• Dùng chung bộ kiểm tra: `BR-02` cho mọi vai, `BR-12` theo `ReviewerPolicy` cho vai `Reviewer`, số lượng mỗi vai theo `RoundCouncilRoles`, và `H3`<br>• **Bắt buộc có lý do**; ghi `AuditLogs`<br>• Thông báo cho người cũ, người mới và các nhóm liên quan |

##### 3.2.6.1 Ràng buộc cứng của pha 1

`H1` một nhóm một lượt mỗi mốc · `H2` nhóm rảnh · `H3` mọi thành viên hội đồng rảnh · `H4` một giảng viên chỉ ở một council slot tại một thời điểm · `H5` tối đa `TeamsPerCouncilSlot` nhóm mỗi council slot · `H6` `BR-02` cho **mọi vai trò** · `H7` `BR-12` cho vai Reviewer · `H8` `MaxSessionsPerLecturer` · `H9` số thành viên mỗi vai khớp `RoundCouncilRoles`.

**Mục tiêu mềm**: cân bằng khối lượng · lấp đầy council slot · slot liên tiếp cho một hội đồng trong ngày · ít ngày review hơn cho mỗi giảng viên.
**Pha 2**: một hội đồng một phòng mỗi slot · ít đổi phòng giữa các slot liên tiếp trong ngày · ưu tiên cùng toà nhà.

#### 3.2.7 EVD — Minh chứng (8)

Mọi bằng chứng của công cụ phải được tính trên **một bộ tài liệu cố định và một commit cố định**. Nếu nhóm còn sửa được thì AI, Analytics và hội đồng có thể đang nhìn ba thứ khác nhau.

| ID | Tên chức năng | Yêu cầu | Actor | Pri | Tiêu chí chấp nhận |
| --- | --- | --- | --- | --- | --- |
| `FR-EVD-01` | Tải tài liệu theo tag | Tải tài liệu lên với một tag; hệ thống tự gán số phiên bản | LDR | Must | • Chỉ khi `Draft` và **trước `LockAt`**<br>• Lưu SHA-256, kích thước, loại; loại và cỡ theo `NFR-07` |
| `FR-EVD-02` | Liệt kê và lọc tài liệu | Liệt kê tài liệu, lọc theo tag | LDR, MEM, SUP, CNC | Must | • Không lọc: mới nhất trước; theo tag: phiên bản cao nhất trước<br>• Có nhãn Latest/Final<br>• **Thành viên hội đồng chỉ thấy bộ đã `Sealed`** (`BR-24`) |
| `FR-EVD-03` | Tải xuống tài liệu | Tải xuống với tên file do hệ thống sinh | như trên | Must | • `{ProjectCode}_{Milestone}_{Tag}_v{N}.{ext}` |
| `FR-EVD-04` | Finalize bộ minh chứng | Finalize bộ minh chứng | LDR | Must | • Đang `Draft` và trước `LockAt`; liệt kê các phiên bản mới nhất<br>• **Chỉ khoá tài liệu**; commit được lấy lúc niêm phong<br>• **`[v1.1]`** Liệt kê **tag bắt buộc còn thiếu** theo `RoundRequiredArtifactTypes` và cảnh báo; **không chặn** finalize |
| `FR-EVD-05` | Niêm phong bộ minh chứng | Niêm phong bộ minh chứng của **mọi** nhóm đã có lịch, tại `LockAt` | SYS | Must | • Chạy **mỗi 5 phút, idempotent**<br>• Còn `Draft` hoặc chưa nộp gì → `Sealed` với `IsAutoFinalized`<br>• **`[v1.1]`** Thiếu ít nhất một tag bắt buộc, hoặc chưa nộp gì → `IsIncomplete = 1`. Nhóm **vẫn giữ lượt review**; các nhận định về nộp tài liệu (`R1-09`, `R2-02`, `C1a`, `C3`) nhận quan sát Industry **không đạt** từ quy tắc dẫn xuất (`FR-TRI-01`) — phiếu v1.1: *"its evidence set is sealed as incomplete and the submission claim is marked failed"*<br>• **Lấy HEAD SHA của nhánh mặc định** cho mọi submission<br>• Kích hoạt snapshot Analytics và sinh hồ sơ minh chứng<br>• **Lỗi GitHub không chặn niêm phong**<br>• Bỏ qua các lượt ở `Cancelled` |
| `FR-EVD-06` | Quản lý tag tài liệu | Quản lý tag tài liệu | ADM | Must | • **Chỉ vô hiệu hoá** |
| `FR-EVD-07` | Đăng ký repository GitHub | Đăng ký repository GitHub | LDR | Must | • Kiểm được quyền truy cập qua GitHub App; mỗi nhóm **một** repository đang hoạt động |
| `FR-EVD-08` | Huỷ Finalize | Huỷ Finalize | LDR | Must | • Đang `Finalized` và trước `LockAt`; xoá `FinalizedAt`; có audit |

#### 3.2.8 OBS — Ghi nhận của các nguồn (11)

Nơi con người ghi lại quan sát của mình. Không có module này thì không có gì để đối chiếu với công cụ, và hệ thống trở thành "AI chấm bài" — đúng thứ `BR-08` và `BR-22` cấm.

| ID | Tên chức năng | Yêu cầu | Actor | Pri | Tiêu chí chấp nhận |
| --- | --- | --- | --- | --- | --- |
| `FR-OBS-01` | Ghi đánh giá Internal | Ghi đánh giá Internal cho các nhận định Internal ghi tay của mốc, và xác nhận khai báo của nhóm | SUP | Must | • Trước `LockAt` của nhóm; **chỉ đọc sau khi niêm phong** (`BR-40`)<br>• Mức kèm ghi chú; xác nhận đóng dấu `ConfirmedAt`<br>• **Bao gồm tỉ lệ dự họp với GVHD của từng sinh viên** (nhận định S2) |
| `FR-OBS-02` | Khai bảng đóng góp | Khai bảng đóng góp cho mốc (vai trò, công việc, đường dẫn code phụ trách, giờ công, tỉ lệ) | LDR | Must | • **Tổng tỉ lệ = 100**<br>• `OwnedPaths` là mẫu glob, dùng cho nhận định A1<br>• GVHD xác nhận qua `FR-OBS-01` |
| `FR-OBS-03` | Nhập điểm OGA | Nhập điểm OGA của Report 1–7 cho từng sinh viên | SUP | Must | • Thang 0–10<br>• **`[v1.1]`** Report 1–6 sửa được tới khi buổi **Council 1.1** của nhóm bắt đầu; **Report 7** (Implementation, chưa chấm ở tuần 14) sửa được tới khi buổi **Council 1.2** bắt đầu — đề xuất, chờ GVHD (§5.3 #24). FR v2.4 khoá cả 7 phần tại buổi 1.1, nên khi thêm Council 1.2 thì Report 7 không còn chỗ để nhập<br>• Hiện OGA hiện tại (`BR-36`) và **cảnh báo phần dưới điểm sàn** |
| `FR-OBS-04` | Ghi đánh giá External | Ghi đánh giá External cho các nhận định External ghi tay | CNC | Must | • **Bằng chứng công cụ bị ẩn tới khi khoá** (`BR-31`); thao tác khoá thuộc `FR-OBS-10`<br>• Sửa sau khi khoá thì **giữ `InitialValue`** và bắt buộc ghi chú |
| `FR-OBS-05` | Ghi kết quả demo | Ghi kết quả demo theo workflow và theo use case, gồm kiểm transaction của 3 use case chọn ngẫu nhiên | REV, SEC | Must | • Hệ thống đề xuất 3 use case `Completed` **ngẫu nhiên**<br>• **Use case chỉ tính là hoàn thành khi demo đạt** (`BR-33`)<br>• Ghi SHA mà bản demo hiển thị và **cảnh báo khi khác commit đã niêm phong** (`BR-42`) |
| `FR-OBS-06` | Ghi lỗi phát hiện khi demo | Ghi lỗi phát hiện khi demo kèm mức độ, bước tái hiện, ảnh chụp màn hình | SEC, REV | Must | • Mức độ `Minor`, `LogicError`, `ShowStopper`; số đếm nuôi nhận định B3, B4 |
| `FR-OBS-07` | Điểm danh | Điểm danh | SEC | Must | • Lý do vắng là tuỳ chọn; nuôi nhận định C5 |
| `FR-OBS-08` | Sinh hồ sơ minh chứng | Sinh hồ sơ minh chứng cho hội đồng sau khi niêm phong | SYS | Must | • Ma trận truy vết, tỉ lệ use case, tỉ lệ đóng góp so với tỉ lệ commit, timeline commit, quan sát dẫn xuất; kết quả AI chỉ có nếu đã chạy<br>• Hội đồng xem được **trước buổi**; phần Industry vẫn bị che theo `BR-31` tới khi khoá |
| `FR-OBS-09` | Tính điều kiện cá nhân | Tính điều kiện cá nhân (A3, S1, S2) ngay khi có dữ liệu và cảnh báo GVHD lẫn sinh viên | SYS | Must | • Tính lại mỗi khi OGA hoặc điểm danh đổi<br>• Cảnh báo khi điều kiện không đạt; hiện trong hồ sơ minh chứng (`BR-39`) |
| `FR-OBS-10` | Mở, khoá và đóng lượt review | Mở và đóng một lượt review, và khoá đánh giá ban đầu của hội đồng | CNC | Must | • Mở yêu cầu bộ minh chứng ở `Sealed` và người thực hiện là thành viên hội đồng của lượt đó; đặt `Status = InProgress`<br>• Ở mốc có vai `Chair` (`EligibilityCommittee`, `DefenseCommittee`, `SecondDefense`) **chỉ `Chair`** mở, khoá và đóng; ở Review 1 và Review 2 **bất kỳ thành viên hội đồng nào**, và hành động được quy cho người đó<br>• Khoá đặt `JudgmentLockedAt`, **chụp `InitialValue`** cho mọi quan sát External ghi tay, rồi **mới hiện bằng chứng Industry** và tính kết quả nhận định (`BR-31`, `FR-TRI-02`)<br>• Đóng yêu cầu đã điểm danh và đã khoá đánh giá; lượt `Completed` **không mở lại được**<br>• Lượt `Cancelled` không mở được |
| `FR-OBS-11` **`[v1.1]`** | Biên bản đồng thời nhiều người | Nhiều thành viên hội đồng cùng ghi biên bản của một lượt review trên một màn hình, mỗi dòng gắn với người viết | CNC | Must | • Biên bản là **danh sách dòng có thứ tự**, không phải một ô văn bản; mỗi dòng lưu người viết, thời điểm tạo, thời điểm sửa cuối<br>• **Mọi thành viên hội đồng của lượt đó** thêm, sửa và xoá được **dòng của chính mình**; `Chair` và `Secretary` sửa và xoá được **mọi dòng**, và mỗi lần sửa dòng của người khác được ghi lại là của ai<br>• Thay đổi của một người hiện trên màn hình người khác trong **≤ 2 s** (`NFR-03` mở rộng); hiện danh sách người đang mở cùng lượt<br>• Hai người sửa **cùng một dòng**: dùng `RowVersion`, người sau bị từ chối với `409 CONFLICT` kèm nội dung hiện hành, **không ghi đè âm thầm**<br>• Mất kết nối: client giữ bản nháp cục bộ và gửi lại khi nối lại; hệ thống **không mất dòng đã được server nhận**<br>• Biên bản thành **chỉ đọc khi lượt `Completed`** hoặc khi quyết định của mốc đó đã `Approved`<br>• Nội dung biên bản được đưa vào `MilestoneDecisions.Summary` khi soạn quyết định (`FR-TRI-06`), **giữ nguyên tên người viết từng dòng** |

**`FR-OBS-11` đến trực tiếp từ Review 1** (*"2 người cùng note/comment real time"*). Nó không chỉ là tiện lợi: ở Review 1 và Review 2 **không có Thư ký**, hai phản biện phải tự ghi, nên biên bản một người sửa sẽ chặn người kia. Gắn tác giả vào từng dòng cũng phục vụ truy vết — `NFR-14` yêu cầu từ quyết định về được **người ghi**.

#### 3.2.9 AI — AI Assessment Service (5)

| ID | Tên chức năng | Yêu cầu | Actor | Pri | Tiêu chí chấp nhận |
| --- | --- | --- | --- | --- | --- |
| `FR-AI-01` | Kích hoạt một lần chạy AI | Kích hoạt một lần chạy AI trên bộ minh chứng **đã niêm phong** | SUP, CNC | Must | • Chỉ khi AI đang bật cho kỳ<br>• **Dùng lại** run đã `Succeeded` cùng submission, model và phiên bản prompt, trừ khi buộc chạy lại<br>• Chạy **bất đồng bộ**, hiện trạng thái<br>• **Thành viên hội đồng kích hoạt được bất cứ lúc nào sau khi niêm phong, nhưng không đọc được `AiClaimResults` và `AiFindings` của nhóm mình chấm khi `JudgmentLockedAt` còn null** (`BR-31`); họ chỉ thấy trạng thái run<br>• GVHD không bị giới hạn này vì trụ Internal đã bị khoá tại thời điểm niêm phong (`BR-40`) |
| `FR-AI-02` | Thực hiện các kiểm tra AI | Thực hiện các kiểm tra AI đã map trong khung và lưu một kết quả mỗi nhận định kèm giá trị, độ tự tin, lý do và **≥ 1 vị trí minh chứng** | SYS | Must | • Các kiểm tra: đếm use case và transaction trong SRS; đối chiếu use case ↔ code; SRS ↔ sản phẩm; SDD ↔ code; ngôn ngữ báo cáo; tính thật của test report<br>• **Output phải khớp JSON schema; sai → run `Failed`** |
| `FR-AI-03` | Báo phát hiện của AI | Báo phát hiện (mâu thuẫn tài liệu–code, rủi ro, khuyến nghị) gắn với nhận định | SYS | Must | • Có loại, mức độ, minh chứng |
| `FR-AI-04` | Xác nhận hoặc bác bỏ phát hiện | Xác nhận hoặc bác bỏ phát hiện | SUP; CNC **sau `JudgmentLockedAt`** | Must | • Ghi ai và lúc nào; dùng để đo độ chính xác (`NFR-22`)<br>• **Thành viên hội đồng chỉ xác nhận/bác bỏ được sau khi lượt của nhóm đó đã khoá đánh giá** (`BR-31`); trước đó endpoint trả **403** |
| `FR-AI-05` | Bật và tắt AI theo kỳ | Bật/tắt AI theo kỳ; hiện rõ dữ liệu nào được gửi cho nhà cung cấp | ADM | Must | • Mặc định bật; tắt → quan sát Industry AI là `Unavailable`, **không phải lỗi** (`BR-34`)<br>• Email và mã số sinh viên bị **loại khỏi prompt** |

**Thực hành để AI đáng tin hơn.** Đừng đưa nguyên repository cho AI. Trước tiên dùng code thường trích ra danh sách route, endpoint, màn hình, tên entity; sau đó mới đưa danh sách gọn này kèm tài liệu cho AI đối chiếu. Rẻ hơn, nhanh hơn, và giảm việc AI bịa vị trí code.

#### 3.2.10 ANL — Analytics Engine (4)

Tính toán **xác định, không dùng AI** — cùng đầu vào luôn ra cùng kết quả. Đây là lý do nó đứng được như bằng chứng trước hội đồng.

**Đầu vào – xử lý – đầu ra** (Review 1: *"phân tích dữ liệu đồ án cần làm rõ, tiêu chí là gì, in-out"*; phiếu v1.1 §3.2b(4)):

| | Nội dung | Lưu ở |
| --- | --- | --- |
| **Đầu vào** | Commit và pull request của repository đã đăng ký · GitHub username của từng sinh viên · bảng đóng góp (tỉ lệ khai, `OwnedPaths`) · snapshot SonarQube và coverage **tại commit đã niêm phong** | `RepoCommits`, `RepoPullRequests`, `Students.GitHubUsername`, `ContributionDeclarations`, `AnalyticsSnapshots` |
| **Xử lý** | Mỗi metric có **định nghĩa công bố**: công thức, đơn vị, hướng tốt, nhận định nó nuôi (ISO/IEC/IEEE 15939). Loại commit merge. **Không có ngưỡng trong code** — ngưỡng nằm ở khung đánh giá (`NFR-21`) | `MetricDefinitions` |
| **Đầu ra** | Giá trị theo **sinh viên** và theo **nhóm** cho các nhận định đóng góp (`C4`, `R2-05`), sở hữu mã (`A1`) và làm việc đều đặn (`TC2`) · dashboard tham khảo · cảnh báo sớm | `MetricValues` → `ClaimObservations` (`Source = Industry`, qua `FR-TRI-01`) |

**Analytics không chấm điểm và không kết luận** (`BR-08`): đầu ra của nó chỉ là **một trong ba trụ** của một nhận định.

| ID | Tên chức năng | Yêu cầu | Actor | Pri | Tiêu chí chấp nhận |
| --- | --- | --- | --- | --- | --- |
| `FR-ANL-01` | Đồng bộ commit và pull request | Đồng bộ commit và pull request | SYS | Must | • Mỗi 6 giờ và theo yêu cầu; **tăng dần**; biết rate limit |
| `FR-ANL-02` | Chụp snapshot lúc niêm phong | Chụp snapshot lúc niêm phong (GitHub, SonarQube, coverage) | SYS | Must | • **Ghi lại phiên bản công cụ** |
| `FR-ANL-03` | Dashboard phân tích repository | Dashboard: phân bố commit theo tuần của từng sinh viên, tỉ lệ đóng góp thực so với khai, tỉ lệ PR có review, xu hướng chất lượng và coverage | SUP, PM, LDR, MEM; CNC **sau `JudgmentLockedAt`** | Must | • **Loại trừ commit merge**<br>• **Thành viên hội đồng không xem được dashboard của nhóm mình chấm khi `JudgmentLockedAt` còn null** (`BR-31`); sau khi khoá thì xem đầy đủ<br>• GVHD xem suốt kỳ là **có chủ ý** (formative) vì trụ Internal đã bị khoá tại thời điểm niêm phong (`BR-40`)<br>• Nhóm xem dashboard của **chính nhóm mình**, không xem của nhóm khác |
| `FR-ANL-04` | Cảnh báo sớm trước mốc | Gửi cảnh báo sớm cho GVHD và nhóm trước mỗi mốc | SYS | Should | • Quy tắc: commit dồn vào một người · commit dồn vào các tuần cuối · dưới 20 use case có 3–7 transaction · chênh lệch giữa tỉ lệ khai và tỉ lệ commit |

#### 3.2.11 TRI — Triangulation và quyết định (14)

Lõi của đề tài. Mười một module kia tồn tại để module này có dữ liệu.

| ID | Tên chức năng | Yêu cầu | Actor | Pri | Tiêu chí chấp nhận |
| --- | --- | --- | --- | --- | --- |
| `FR-TRI-01` | Dẫn xuất quan sát | Dẫn xuất quan sát từ dữ liệu có cấu trúc và từ công cụ | SYS | Must | • Theo bảng dẫn xuất của khung; **tính lại khi dữ liệu gốc đổi** |
| `FR-TRI-02` | Tính kết quả nhận định (TRI-2) | Tính kết quả nhận định bằng thuật toán TRI-2 | SYS | Must | • Lưu `AlgorithmVersion`<br>• Tính lại cho một nhóm ≤ **2 s** (`NFR-03`) |
| `FR-TRI-03` | Ma trận triangulation | Hiện ma trận triangulation (nhận định × nguồn) kèm minh chứng và phán định | SUP, CNC, PM | Must | • Ô xung đột được **tô nổi**; mỗi ô mở được minh chứng trong **≤ 3 lần bấm** (`NFR-14`)<br>• **Cột Industry bị che** với thành viên hội đồng tới `JudgmentLockedAt` (`BR-31`) |
| `FR-TRI-04` | Xử lý xung đột giữa các nguồn | Xử lý xung đột bằng cách chốt giá trị cuối kèm ghi chú | CNC | Must | • **Bắt buộc trước khi gửi duyệt quyết định** ở mốc binding (`BR-32`); ở Review 1/2 là cảnh báo cần xác nhận<br>• Theo quy tắc **xác minh một phần** (`BR-41`) |
| `FR-TRI-05` | Tính kết luận gợi ý | Tính kết luận gợi ý cho nhóm và cho **từng sinh viên** | SYS | Must | • Nhóm: **mức trần xấu nhất** trong các nhận định phạm vi Team (`BR-28`)<br>• Sinh viên: **xấu hơn** giữa kết luận nhóm và mức trần của chính mình (`BR-35`)<br>• **Liệt kê các nhận định gây ra từng mức trần**<br>• **Chỉ chạy ở mốc có `OutcomeMode = ClaimCeiling`** (`BR-27`) |
| `FR-TRI-06` | Soạn quyết định mốc | Soạn quyết định: biên bản, kết luận nhóm và kết luận từng sinh viên, hạn chỉnh sửa, các mục cần xử lý | CNC | Must | • **Không được chọn tốt hơn gợi ý**; chọn xấu hơn phải có ghi chú<br>• Kết luận của sinh viên **không bao giờ tốt hơn** của nhóm<br>• `PassWithRevisions` bắt buộc có hạn và ≥ 1 mục Mandatory<br>• Ở `OutcomeMode = None` (Review 1/2, `BR-27`): bản ghi `MilestoneDecisions` vẫn được tạo, nhưng `SuggestedOutcome`, `Outcome`, `OutcomeNote`, `RevisionDueAt` **để trống** và **không sinh `DecisionStudentOutcomes`**; `BR-28` **không áp dụng**<br>• **`[v1.1]`** Ở `OutcomeMode = ScoreMatrix`: kết quả lấy từ `FR-TRI-13`, không từ `FR-TRI-05`<br>• **`[v1.1]`** Quyết định **lưu `FrameworkId` và `FrameworkVersion`** tại thời điểm soạn (`FR-FWK-07`)<br>• **`[v1.1]`** Biên bản được nạp từ `MINUTE_ENTRY` của lượt, **giữ tên người viết từng dòng** (`FR-OBS-11`) |
| `FR-TRI-07` | Tạo mục cần xử lý | Tạo mục cần xử lý (Mandatory/Recommended), gắn được với nhận định | CNC | Must | |
| `FR-TRI-08` | Duyệt quyết định | Duyệt hoặc từ chối quyết định | CNC | Must | • `Approved` khi **mọi** thành viên duyệt (`BR-09`); từ chối phải có nhận xét và **xoá sạch chữ ký** |
| `FR-TRI-09` | Công bố quyết định | Công bố quyết định; sinh biên bản hoặc bảng yêu cầu chỉnh sửa | CNC | Must | • Cảnh báo PM khi quá `DecisionPublishHours` (`BR-29`)<br>• Thông báo cho nhóm<br>• **`[v1.1]`** Ở `OutcomeMode = ScoreMatrix` thì sinh thêm **bảng điểm** (score sheet) |
| `FR-TRI-10` | Theo dõi hạn chỉnh sửa | Chạy theo dõi tại `RevisionDueAt` | SYS | Must | • Mọi mục Mandatory đã `Verified` → `Completed`; ngược lại → `Failed` và **`EffectiveOutcome = Redo` cho nhóm và từng sinh viên** (`BR-30`); thông báo cho nhóm và hội đồng |
| `FR-TRI-11` | Phản hồi mục cần xử lý | Phản hồi mục cần xử lý kèm minh chứng | LDR | Must | • Trước `DueAt` |
| `FR-TRI-12` | Xác nhận phản hồi | Xác nhận hoặc từ chối phản hồi | REV (mốc binding); SUP hoặc REV (Review 1/2) | Must | • Từ chối phải có ghi chú |
| `FR-TRI-13` **`[v1.1]`** | Chấm điểm và tổng hợp ở Council 1.2 | Mỗi thành viên hội đồng chấm từng sinh viên trên từng thành phần của ma trận điểm; hệ thống tổng hợp theo công thức đã cấu hình và ra bảng điểm cùng kết quả cuối | CNC chấm; SYS tổng hợp; PM xem | Must | • **Chỉ ở mốc `OutcomeMode = ScoreMatrix`**; ngoài mốc đó endpoint trả **403**<br>• Ma trận = `ScoreComponents` của khung × sinh viên của nhóm; mỗi ô là **một điểm của một thành viên hội đồng** cho một sinh viên trên một thành phần, kèm ghi chú tuỳ chọn<br>• Thành phần `ScoreScope = Team` nhận **một điểm cho cả nhóm**, hệ thống áp cho mọi sinh viên; `Individual` nhận điểm riêng từng người<br>• Chấm **chỉ mở sau `JudgmentLockedAt`** của lượt đó — cùng luật blind-then-reveal với `BR-31`, để điểm không bị neo theo bằng chứng công cụ<br>• **Mỗi thành viên chỉ thấy và sửa điểm của chính mình** trước khi lượt đóng; `Chair` thấy toàn bộ ma trận<br>• Tổng hợp: với mỗi sinh viên và mỗi thành phần, lấy **trung bình điểm của các thành viên đã chấm**; điểm tổng = Σ(trọng số × điểm thành phần) / Σ(trọng số), **chỉ trên các thành phần đã có điểm**; lưu `ScoreFormulaVersion`<br>• **Gửi duyệt bị chặn** khi còn thành phần nào chưa đủ điểm của **mọi** thành viên hội đồng, hoặc còn claim bắt buộc ở `Pending`/`Conflict` (`BR-32`)<br>• Kết quả cuối của một sinh viên: `Pass` khi điểm tổng ≥ ngưỡng đạt của khung **và** không thành phần nào dưới điểm sàn; ngược lại `RetakeDefense2`<br>• **Vẫn áp `BR-35`**: kết quả của sinh viên **không bao giờ tốt hơn** kết quả của nhóm<br>• **Không thay thế claim-based**: các claim của mốc vẫn được tính và vẫn hiện trong ma trận triangulation; điểm là **kết quả riêng của mốc defense**, không phải điểm tổng hợp ba trụ (giữ nguyên cam kết *"aggregated score removed"* của phiếu v1.1)<br>• Bảng điểm xuất được, lưu vào `GeneratedReports`; sinh viên chỉ thấy **điểm của chính mình** sau khi `Published` (`BR-23`, `BR-35`) |
| `FR-TRI-14` **`[v1.1]`** | Chuyển hạng mục không đạt sang Council 2 | Chuyển các hạng mục không đạt của một nhóm hoặc một sinh viên sang mốc `SecondDefense`, kèm chuỗi minh chứng | PM; SYS khi theo dõi thất bại | Must | • Nguồn chuyển: quyết định đã `Published` ở mốc `EligibilityCommittee` có `Outcome = RetakeDefense2`, hoặc kết quả `RetakeDefense2` ở mốc `DefenseCommittee`, hoặc `FR-TRI-10` kết luận `Failed`<br>• Mỗi `CARRY_OVER` ghi: mốc đích, nhóm, sinh viên (null nếu phạm vi Team), quyết định nguồn, **danh sách mã nhận định hoặc mã thành phần điểm không đạt**, lý do, người chuyển, thời điểm<br>• **Tiêu chí của Council 2 là tiêu chí của mốc không đạt**: mốc `SecondDefense` khai `SourceRoundId` và **đọc khung của mốc nguồn** cho các hạng mục được chuyển; không khai bộ tiêu chí riêng<br>• **Chuỗi minh chứng được giữ nguyên**: bộ minh chứng đã `Sealed` của mốc nguồn vẫn truy cập được từ hồ sơ của Council 2; `BR-19` áp dụng — **không mở lại niêm phong cũ**<br>• Nhóm được chuyển vào mốc `SecondDefense` thì tham gia đăng ký slot và xếp lịch của mốc đó như mọi nhóm khác<br>• Hội đồng Council 2 kiểm **chỉ các hạng mục đã chuyển**; hạng mục đã đạt ở mốc trước **không chấm lại**<br>• `CARRY_OVER` đi qua `Pending` → `Scheduled` → `Resolved` hoặc `Failed`; `Resolved` khi quyết định của Council 2 kết luận hạng mục đó đạt<br>• PM thấy danh sách nhóm và sinh viên phải vào Council 2, **lọc theo lý do**; mọi lần chuyển ghi `AuditLogs` và thông báo cho nhóm và GVHD |

**Ba luật trong soạn quyết định mà nhóm hay hiểu sai**

1. **Không có điểm trung bình ba trụ.** Không bao giờ cộng gộp ba trụ thành một con số. Kết quả của một claim là *trạng thái đồng thuận* + *phán định*. Điểm ở `FR-TRI-13` là **điểm bảo vệ của mốc defense**, một thứ khác hẳn.
2. **External thắng khi các nguồn đồng thuận** (`BR-33`) — hội đồng là người quan sát trực tiếp.
3. **Không khoan hồng** (`BR-28`): hội đồng chọn kết luận bằng hoặc xấu hơn gợi ý, **không bao giờ tốt hơn**. Luật này **phải ở backend** — chặn ở UI là lỗi.

#### 3.2.12 RPT — Báo cáo (5)

| ID | Tên chức năng | Yêu cầu | Actor | Pri | Tiêu chí chấp nhận |
| --- | --- | --- | --- | --- | --- |
| `FR-RPT-01` | Dashboard tiến độ mốc | Dashboard tiến độ theo mốc | PM | Must | • Slot, bộ minh chứng, quan sát, xung đột, quyết định, kết luận |
| `FR-RPT-02` | Xuất tổng hợp mốc | Xuất tổng hợp mốc | PM | Should | • File Excel các kết luận và mục cần xử lý |
| `FR-RPT-03` | Xem quyết định đã công bố | Nhóm xem quyết định đã công bố, mục cần xử lý và kết quả nhận định | LDR, MEM | Must | • **Không thấy gì trước khi `Published`** (`BR-23`)<br>• Mỗi sinh viên thấy kết luận của nhóm và của **chính mình**, không thấy của người khác<br>• **`[v1.1]`** Ở mốc `ScoreMatrix`, mỗi sinh viên thấy **điểm thành phần và điểm tổng của chính mình**, không thấy điểm từng thành viên hội đồng đã cho |
| `FR-RPT-04` | Thông báo trong ứng dụng | Thông báo trong ứng dụng cho các sự kiện chính | SYS | Should | • Mở đăng ký, công bố lịch, 24 h trước `LockAt`, đã niêm phong, công bố quyết định, tới hạn mục cần xử lý, kết quả theo dõi, huỷ hoặc đổi lịch lượt review, thay thành viên hội đồng<br>• **`[v1.1]`** Thêm: được chuyển sang Council 2 |
| `FR-RPT-05` | Xuất bộ dữ liệu nghiên cứu ẩn danh | Xuất bộ dữ liệu nghiên cứu ẩn danh | PM | Should | • Theo từng nhận định: giá trị các nguồn, trạng thái đồng thuận, **giá trị External ban đầu so với cuối**, xác nhận của AI; **không có tên hay mã số**<br>• Id số tuần tự cũng không được xuất thô — xem §5.3 việc còn mở<br>• **`[v1.1]`** Chỉ gồm dữ liệu mà **mọi người liên quan** (thành viên hội đồng ghi nhận định, sinh viên của nhóm) đã đồng ý tham gia nghiên cứu (`FR-USR-05`); dòng nào thiếu đồng ý thì bị loại và được đếm trong báo cáo kèm theo<br>• **`[v1.1]`** Mỗi dòng kèm **phiên bản khung, commit đã niêm phong, phiên bản prompt và model AI** (phiếu v1.1 §3.3c) |

#### 3.2.13 Tổng hợp 6 function thêm sau Review 1

Bảng đối chiếu để GVHD kiểm nhanh phiếu v1.1 §3.2b với tài liệu này.

| # | Hạng mục trong phiếu v1.1 | Function | Module | Nguồn yêu cầu | Pri |
| --- | --- | --- | --- | --- | --- |
| 1 | term-to-term chain cloning | `FR-ACD-09` Clone chuỗi mốc của kỳ trước | ACD | RV1: *"hội đồng động"*, *"lịch sử tiêu chí"* | Must |
| 2 | criteria history | `FR-FWK-07` Lịch sử phiên bản tiêu chí | FWK | RV1: *"lịch sử tiêu chí"*, *"sync dữ liệu giữa các rev"* | Must |
| 3 | concurrent minutes | `FR-OBS-11` Biên bản đồng thời nhiều người | OBS | RV1: *"2 người cùng note/comment real time"* | Must |
| 4 | permission report | `FR-USR-06` Xuất báo cáo phân quyền | USR | RV1: *"xuất báo cáo phân quyền"*, *"khi đã chốt chú ý phân quyền"* | Must |
| 5 | Council 1.2 scoring | `FR-TRI-13` Chấm điểm và tổng hợp ở Council 1.2 | TRI | RV1: *"mục đích là phục vụ cho final… phải cho ra kết quả cuối cùng"* | Must |
| 6 | transfer to Council 2 | `FR-TRI-14` Chuyển hạng mục không đạt sang Council 2 | TRI | RV1: *"bổ sung luồng final"*, *"có thể thầu luôn def 2"* | Must |

**Function cũ được mở rộng tiêu chí chấp nhận, không cấp ID mới.** Phần thêm được đánh dấu `[v1.1]` ngay trong bảng của từng module:

| Function | Mở rộng gì |
| --- | --- |
| `FR-ACD-01`, `07`; `FR-FWK-01`…`05` | **Actor `ADM` → `PM`**: cấu hình nghiệp vụ (kỳ, OGA, khung, ma trận điểm) thuộc người điều phối đồ án, Admin chỉ vận hành kỹ thuật (phiếu v1.1 §3.2c; Review 1: *"ai vận hành hệ thống"*, *"xác định lại PM"*). Chốt luôn việc còn mở #7 |
| `FR-ACD-04` | `MilestoneType` nhận 5 giá trị; thêm `OutcomeMode` và `SourceRoundId`; **thứ tự và tài liệu bắt buộc** của mốc |
| `FR-ACD-08` | Vòng đời áp dụng nguyên vẹn cho cả 5 loại mốc; mốc `SecondDefense` không có `FrameworkId` |
| `FR-ACD-09` | Clone cả `RoundRequiredArtifactTypes` |
| `FR-SCH-05` | Xếp lịch không phụ thuộc việc nộp tài liệu (Review 1: *"ko nộp doc thì có xếp lịch ko"*) |
| `FR-SCH-06`, `10`; `FR-ACD-08` | `Scheduling → Submission` chuyển khi **công bố lịch**, không khi áp dụng lần chạy (phiếu: *"Schedules are published before the submission window"*) |
| `FR-USR-05`, `FR-RPT-05` | Đồng ý tham gia nghiên cứu, tách khỏi xác nhận bắt buộc; bộ dữ liệu chỉ gồm người đã đồng ý, kèm phiên bản khung, commit, prompt, model (phiếu §3.3c) |
| `FR-EVD-04`, `05` | Cảnh báo tag bắt buộc còn thiếu; niêm phong **thiếu** → `IsIncomplete`, nhận định nộp tài liệu không đạt |
| `FR-OBS-03` | Report 7 nhập được tới Council 1.2 |
| `FR-REG-06` | Mốc khoá sổ use case là Council 1.1, nói rõ thay vì "mốc binding" |
| `FR-FWK-01`, `04`, `06` | Khung `DefenseCommittee` khai `ScoreComponents`; khung `SecondDefense` kế thừa từ mốc nguồn |
| `FR-OBS-10` | Mốc có vai `Chair` nay gồm cả `DefenseCommittee` và `SecondDefense` |
| `FR-TRI-05` | Điều kiện chạy chuyển từ `MilestoneType = EligibilityCommittee` sang `OutcomeMode = ClaimCeiling` |
| `FR-TRI-06` | Nhánh `ScoreMatrix`; lưu `FrameworkId` + `FrameworkVersion`; nạp biên bản từ `MINUTE_ENTRY` |
| `FR-TRI-09` | Sinh thêm bảng điểm ở mốc `ScoreMatrix` |
| `FR-RPT-03`, `04` | Sinh viên xem điểm của chính mình; thông báo chuyển Council 2 |

#### 3.2.14 Thay đổi schema mà §3.2 kéo theo

Thiết kế cơ sở dữ liệu đã được nâng **v3.7 → v3.8** và áp đủ delta dưới đây: **`triassess-database-design-v3.8.md`** (70 bảng, kèm phần đã hiện thực của module AUTH). Bảng dưới giữ lại để truy vết *function nào kéo theo cột nào*.

**Cột thêm**

| Bảng | Cột | Kiểu | Ý nghĩa |
| --- | --- | --- | --- |
| `AssessmentRounds` | `MilestoneType` | *(mở rộng CHECK)* | Thêm `DefenseCommittee`, `SecondDefense` |
| `AssessmentRounds` | `OutcomeMode` | `nvarchar(30) NOT NULL` | `None` · `ClaimCeiling` · `ScoreMatrix` |
| `AssessmentRounds` | `SourceRoundId` | `int NULL`, FK → `AssessmentRounds` | Mốc nguồn mà `SecondDefense` kế thừa tiêu chí |
| `AssessmentRounds` | `FrameworkId` | *(đổi `NOT NULL` → `NULL`)* | **`[v1.1]`** Null **khi và chỉ khi** `MilestoneType = SecondDefense` (CHECK) |
| `AssessmentFrameworks` | `MilestoneType` | *(mở rộng CHECK)* | Thêm `DefenseCommittee`; **không** có khung `SecondDefense` |
| `AssessmentRounds` | `SlotRegistrationDeadline` | *(đổi `NOT NULL` → `NULL`)* | **`[v1.1]`** Clone kỳ để trống mọi cột thời gian (`FR-ACD-09`); bắt buộc trước `Draft → SlotRegistration` (`FR-ACD-08`) |
| `AssessmentFrameworks` | `SupersedesFrameworkId` | `int NULL`, FK → `AssessmentFrameworks` | Chuỗi kế thừa phiên bản (`FR-FWK-07`) |
| `AssessmentFrameworks` | `PublishedByUserId` | `int NULL`, FK → `Users` | **`[v1.1]`** `FR-FWK-07` liệt kê *người publish* của từng phiên bản |
| `RegistrationFormVersions` | `ReturnComment` | `nvarchar(2000) NULL` | **`[v1.1]`** Nhận xét bắt buộc khi trả lại (`FR-REG-04`); v3.7 không có chỗ lưu |
| `Terms` | `AiEnabled` | `bit NOT NULL`, default 1 | **`[v1.1]`** Bật/tắt AI **theo kỳ** (`FR-AI-05`). v3.7 chỉ có setting toàn cục `ai.enabled`, không khớp chữ "theo kỳ" của FR; setting đó nay là **giá trị mặc định** khi tạo kỳ mới |
| `Submissions` | `IsIncomplete` | `bit NOT NULL`, default 0 | **`[v1.1]`** Niêm phong khi thiếu tài liệu bắt buộc (`FR-EVD-05`) |
| `PrivacyNoticeAcknowledgements` | `ResearchConsent` | `bit NOT NULL`, default 0 | **`[v1.1]`** Đồng ý tham gia nghiên cứu, ghi cùng lần xác nhận thông báo; dòng mới nhất của người đó là hiệu lực (`FR-USR-05`, `FR-RPT-05`). **Bảng đã migrate** — cần migration mới |
| `ClaimObservations`, `MilestoneDecisions` | `RowVersion` | `rowversion` | **`[v1.1]`** API doc §1.8 bắt `If-Match` khi sửa hai loại tài nguyên này; v3.7 thiếu cột. *(Bản 1.1 có cả `Users` — bản 1.2 bỏ: `FR-USR-01` không còn sửa hồ sơ, và cột này đổi ở mỗi lần đăng nhập nên mọi lần sửa của ADM sẽ `409` vô cớ)* |
| `GeneratedReports` | `Status`, `Parameters`, `ErrorMessage`, `CompletedAt` | xem v3.8 | **`[v1.1]`** Ba lần xuất bất đồng bộ (`FR-USR-06`, `FR-RPT-02`, `FR-RPT-05`) cần trạng thái job; `ReportType` thêm `PermissionReport`, `ScoreSheet`; `StorageKey` thành `NULL` tới khi xong |
| `AssessmentFrameworks` | `PassScoreThreshold` | `decimal(18,4) NULL` | Ngưỡng điểm đạt, chỉ khung `DefenseCommittee` |
| `MilestoneDecisions` | `FrameworkId` | `int NOT NULL`, FK | Phiên bản khung **đã dùng** để ra quyết định |
| `MilestoneDecisions` | `FrameworkVersion` | `int NOT NULL` | Chép lại số phiên bản tại thời điểm soạn |
| `DecisionStudentOutcomes` | `TotalScore` | `decimal(18,4) NULL` | Điểm tổng ở mốc `ScoreMatrix` |
| `DecisionStudentOutcomes` | `ScoreFormulaVersion` | `nvarchar(20) NULL` | Phiên bản công thức tổng hợp |

**Bảng thêm**

| Bảng | Module | Khoá nghiệp vụ | Vai trò |
| --- | --- | --- | --- |
| `ScoreComponents` | FWK | `FrameworkId`, `Code` | Thành phần ma trận điểm: tên, `MaxScore`, `WeightPercent`, `ScoreScope`, `PassFloor`, `DisplayOrder`. **Tổng `WeightPercent` = 100** *(app)* |
| `DefenseScores` | OBS | `ReviewSessionId`, `ScoredByUserId`, `StudentId`, `ScoreComponentId` | Điểm thô của một thành viên hội đồng; `Score`, `Note` |
| `DefenseScoreAggregates` | TRI | `DecisionId`, `StudentId`, `ScoreComponentId` | Điểm đã tổng hợp theo thành phần: `AvgScore`, `MinScore`, `MaxScore`, `ScorerCount` |
| `SessionMinuteEntries` | OBS | `ReviewSessionId`, `Sequence` | Dòng biên bản: `AuthorUserId`, `Content`, `CreatedAt`, `UpdatedAt`, `LastEditedByUserId`, `RowVersion` |
| `MilestoneCarryOvers` | TRI | `TargetRoundId`, `TeamId`, `StudentId`, `ItemCode` | Hạng mục chuyển sang Council 2: `SourceDecisionId`, `ItemKind` (`Claim`/`ScoreComponent`), `Reason`, `Status` |
| `TermClones` | ACD *(technical)* | `SourceTermId`, `TargetTermId` | Một lần clone: `ClonedByUserId`, `ClonedAt`, `CreatedRoundIds` (JSON) |
| `RoundRequiredArtifactTypes` **`[v1.1]`** | ACD | `RoundId`, `ArtifactTypeCode` | Tài liệu bắt buộc của một mốc (`FR-ACD-04`). Thay thế quyết định *"no required tags per milestone"* của v3.1, vì phiếu v1.1 đổi lại |
| `PrivacyNoticeVersions` **`[v1.2]`** | USR *(technical)* | `Version` | Mọi phiên bản thông báo xử lý dữ liệu: 5 mục nội dung, nội dung ghép, thời điểm hiệu lực, người đăng (`FR-USR-05`). Thay ba khoá `privacy.*` của `SystemSettings`; `PrivacyNoticeAcknowledgements.NoticeVersion` thành FK `int` trỏ vào bảng này |

`SessionMinuteEntries` thêm `DeletedAt`, `DeletedByUserId` (**xoá mềm**): `FR-OBS-11` cho xoá dòng của mình, nhưng quy ước "không xoá cứng dữ liệu đánh giá" vẫn áp.

Tổng bảng: **62 → 70**.

**`[v1.2]`** `Students.GitHubUsername` lưu **chữ thường**; unique index giữ nguyên — nhờ vậy "không phân biệt hoa thường" được ép ở database trên cả SQL Server lẫn SQLite.

**Quy tắc *(app)* thêm vào checklist** (mỗi dòng cần một unit test, theo `NFR-17`):

| # | Quy tắc | Bảng |
| --- | --- | --- |
| 33 | `FR-FWK-01`/`04` Tổng `WeightPercent` của `ScoreComponents` trong một khung = 100; khung `DefenseCommittee` phải có ≥ 1 thành phần | `ScoreComponents`, `AssessmentFrameworks` |
| 34 | `FR-TRI-13` Chấm điểm bị từ chối khi `JudgmentLockedAt` còn null, hoặc khi mốc không ở `OutcomeMode = ScoreMatrix` | `DefenseScores`, `ReviewSessions`, `AssessmentRounds` |
| 35 | `FR-TRI-13` Gửi duyệt bị chặn khi còn thành phần chưa đủ điểm của mọi thành viên hội đồng; điểm tổng là trung bình **có trọng số** trên các thành phần đã có điểm | `DefenseScores`, `DefenseScoreAggregates`, `DecisionStudentOutcomes` |
| 36 | `BR-35` vẫn áp ở `ScoreMatrix`: kết quả sinh viên không tốt hơn kết quả nhóm | `DecisionStudentOutcomes`, `MilestoneDecisions` |
| 37 | `FR-TRI-14` Chỉ chuyển được từ quyết định đã `Published`; Council 2 chỉ chấm hạng mục đã chuyển; niêm phong cũ **không mở lại** (`BR-19`) | `MilestoneCarryOvers`, `MilestoneDecisions`, `Submissions` |
| 38 | `FR-FWK-07` `MilestoneDecisions.FrameworkId` + `FrameworkVersion` được chép tại thời điểm soạn, **không đọc lại** từ `AssessmentRounds` | `MilestoneDecisions`, `AssessmentRounds` |
| 39 | `FR-OBS-11` Sửa dòng biên bản của người khác chỉ cho `Chair`/`Secretary`; xung đột `RowVersion` trả 409 **không ghi đè** | `SessionMinuteEntries` |
| 40 | `FR-ACD-09` Clone không mang theo ngày, slot, availability, hội đồng, kết quả; `SourceRoundId` được ánh xạ lại trong kỳ đích; kỳ đích phải chưa có mốc | `AssessmentRounds`, `TermClones` |
| 41 | `FR-USR-06` Báo cáo phân quyền phát hiện được vi phạm `BR-02` và sai số lượng vai so với `RoundCouncilRoles` | `TeamSupervisors`, `CouncilMembers`, `RoundCouncilRoles` |
| 42 | **`[v1.1]`** `FR-EVD-05` Niêm phong đặt `IsIncomplete = 1` khi thiếu một tag của `RoundRequiredArtifactTypes` hoặc chưa có artifact nào; lượt review **không** bị huỷ vì thiếu tài liệu (`FR-SCH-05`) | `Submissions`, `SubmissionArtifacts`, `RoundRequiredArtifactTypes`, `ReviewSessions` |

| 43 | **`[v1.1]`** `FR-RPT-05` Bộ dữ liệu nghiên cứu loại mọi dòng có người liên quan chưa đồng ý (`ResearchConsent` của bản xác nhận mới nhất) | `PrivacyNoticeAcknowledgements`, `ClaimObservations`, `GeneratedReports` |
| 44 | **`[v1.2]`** `FR-USR-01` Luôn còn ít nhất một Admin đang hoạt động — kiểm và ghi trong **một transaction**, hai thao tác song song không cùng vượt qua; `Student`/`Lecturer` không cấp tay; `ProgramManager` cần hồ sơ giảng viên; `Admin` không cấp cho sinh viên | `UserRoles`, `Users`, `Lecturers` |
| 45 | **`[v1.2]`** `FR-USR-05` Số phiên bản = max + 1, cấp trong transaction; thời điểm hiệu lực tăng dần; tối đa một phiên bản chờ; chỉ rút được phiên bản chưa hiệu lực; phiên bản hiện hành = phiên bản có thời điểm hiệu lực muộn nhất **đã tới** | `PrivacyNoticeVersions`, `PrivacyNoticeAcknowledgements` |

Checklist quy tắc *(app)*: **32 → 45**.

---

### 3.3 Non-functional requirements

**28 NFR theo ISO/IEC 25010:2023.** Mỗi NFR có **một con số** và **một cách kiểm chứng** — theo đúng yêu cầu của hướng dẫn v1.3 §03: *"Phi chức năng viết theo ngưỡng đo được… không viết 'hệ thống phải nhanh'."*

**"p95"** nghĩa là 95% số yêu cầu nhanh hơn ngưỡng. Dùng p95 thay vì trung bình vì trung bình giấu mất đuôi chậm — và đuôi chậm mới là thứ làm hỏng một buổi hội đồng 45 phút.

#### 3.3.1 Performance efficiency

| ID | Yêu cầu | Cách kiểm chứng | Pri |
| --- | --- | --- | --- |
| `NFR-01` | p95 ≤ **1 s** cho API đọc và ≤ **2 s** cho API ghi, ở **100 người dùng đồng thời** | k6 trên staging | Must |
| `NFR-02` | Xếp lịch pha 1 cho **60 nhóm, 40 giảng viên** hoàn tất ≤ **120 s** | Benchmark | Must |
| `NFR-03` | Kết quả nhận định của **một nhóm** tính lại ≤ **2 s** sau khi một quan sát đổi; **`[v1.1]`** một dòng biên bản hiện trên màn hình thành viên khác ≤ **2 s** | Integration test; test đồng thời 2 client | Must |

`NFR-03` là lý do thuật toán TRI-2 nằm ở tầng Domain và **nhận dữ liệu đã nạp sẵn**, không tự truy vấn database trong vòng lặp.

#### 3.3.2 Security

| ID | Yêu cầu | Cách kiểm chứng | Pri |
| --- | --- | --- | --- |
| `NFR-04` | Chỉ phục vụ qua **HTTPS**, bật **HSTS** | Rà soát cấu hình | Must |
| `NFR-05` | **Mọi endpoint kiểm cả role tài khoản và phân công** (nhóm, mốc, vai trò hội đồng); có test **cả trường hợp được phép lẫn bị từ chối** cho từng role | Integration test | Must |
| `NFR-06` | Mật khẩu ≥ **10 ký tự** có chữ và số; hash bằng `PasswordHasher`; **khoá tạm 15 phút sau 5 lần sai**; token lưu dạng **hash** | Unit test | Must |
| `NFR-07` | Upload: **pdf, docx, pptx, xlsx, md, zip**; ≤ **50 MB**; xác định loại bằng **chữ ký file**; **không bao giờ phục vụ từ web root** | Unit test | Must |
| `NFR-08` | Secret chỉ trong biến môi trường hoặc kho bí mật; **không có trong log** | Quét secret trong CI | Must |

**`NFR-05` là lỗi phổ biến nhất của hệ thống kiểu này**: kiểm "là Lecturer" mà quên "có phải phản biện của **nhóm này** không". Hai lớp, thiếu lớp nào cũng là lỗ hổng.

**Lớp thứ ba cho các endpoint Industry.** Với `FR-ANL-03`, `FR-AI-01`, `FR-AI-04`, `FR-TRI-03` và **`[v1.1]`** `FR-TRI-13`, đúng role và đúng phân công **vẫn chưa đủ**: còn phải kiểm `ReviewSessions.JudgmentLockedAt` của chính nhóm đó (`BR-31`). Một phản biện hợp lệ của nhóm K vẫn bị từ chối đọc kết quả AI của nhóm K trước khi khoá đánh giá. Test phải phủ **cả ba** chiều: sai role · đúng role sai phân công · đúng cả hai nhưng chưa khoá.

#### 3.3.3 Reliability và availability

| ID | Yêu cầu | Cách kiểm chứng | Pri |
| --- | --- | --- | --- |
| `NFR-09` | Job niêm phong và job theo dõi **idempotent** và **tự bù sau khi khởi động lại** | Integration test | Must |
| `NFR-10` | Mọi lời gọi ra ngoài có **timeout và retry**; lỗi của chúng **không chặn** niêm phong hay quyết định | Unit test với fake | Must |
| `NFR-11` | ≥ **99%** sẵn sàng trong tuần review, khung **07:00–21:00** | Uptime monitor | **Must `[v1.1]`** |
| `NFR-28` | **Sao lưu database hằng ngày**, đã diễn tập khôi phục, có hướng dẫn quản trị, có health endpoint | Diễn tập khôi phục **trước pilot** | Must |

Server khởi động lại lúc 23:59 **không được** làm một nhóm thoát niêm phong. Nhà cung cấp AI lỗi **không được** làm hỏng một buổi hội đồng có 3 giảng viên và 5 sinh viên đang ngồi chờ.

`NFR-28` phục vụ mục tiêu thứ hai của đề tài — trường dùng được hệ thống **sau khi nhóm tốt nghiệp**. Không phải thủ tục.

#### 3.3.4 Kiểm toán, truy vết, giải thích

Bốn NFR này trả lời câu hỏi *"làm sao chứng minh một kết luận là đúng"* — thứ mà một hệ quản lý đồ án thông thường không trả lời được.

| ID | Yêu cầu | Cách kiểm chứng | Pri |
| --- | --- | --- | --- |
| `NFR-12` | **SHA-256** cho mọi file, kiểm lại khi tải xuống | Unit test | Must |
| `NFR-13` | **Mọi thay đổi** trên bảng nghiệp vụ ghi vào `AuditLogs` | Integration test | Must |
| `NFR-14` | Từ một quyết định tới nhận định, giá trị từng nguồn, **người ghi**, lý do và minh chứng của AI, metric và commit — trong **≤ 3 lần bấm** | Đi thử trên UI | Must |
| `NFR-15` | Mọi giá trị do AI sinh hiện **lý do, độ tự tin, ≥ 1 vị trí minh chứng** và nhãn **"AI-generated"** | UI test | Must |

Không có `NFR-12` thì `BR-19` ("đã niêm phong thì không bao giờ đổi") chỉ là lời hứa. Không có vị trí minh chứng ở `NFR-15` thì hội đồng không kiểm lại được, và giá trị AI thành lời đồn.

#### 3.3.5 Usability, maintainability, portability

| ID | Yêu cầu | Cách kiểm chứng | Pri |
| --- | --- | --- | --- |
| `NFR-16` | Responsive từ **360 px**; ghi nhận một buổi **không cần rời màn hình** lượt review | Usability test với 5 giảng viên | **Must `[v1.1]`** |
| `NFR-17` | Architecture test cho ranh giới tầng; **coverage ≥ 70%** ở Domain và Application; **mọi quy tắc *(app)* có test** | CI gate | Must |
| `NFR-18` | Có **OpenAPI**; thay đổi phá vỡ tương thích phải tăng phiên bản | CI | Must |
| `NFR-19` | Chạy môi trường dev bằng **`docker compose up`** | Thủ công | Should |
| `NFR-20` | GitHub App; **LLM đứng sau một interface** để thay được nhà cung cấp | Code review | Must |
| `NFR-21` | Đổi **ngưỡng, mức trần, mốc, thành phần hội đồng**, **`[v1.1]`** **số mốc trong chuỗi và thành phần ma trận điểm** — **không cần deploy lại** | Acceptance test: dựng chuỗi 5 mốc Fall 2026 **và** một chuỗi có số mốc khác, chỉ bằng cấu hình | Must |

`NFR-16`: hội đồng thao tác trong 45 phút — điểm danh, demo, lỗi, đánh giá, biên bản, khoá, ma trận, xử lý xung đột, chấm điểm. Mỗi lần điều hướng là một lần mất ngữ cảnh. Đây là lý do `SCR-42` là một màn hình nhiều tab, không phải nhiều trang.

#### 3.3.6 Yêu cầu riêng cho AI

Hướng dẫn v1.3 §11.2 nói thẳng: tính năng AI *"phải được thiết kế, kiểm thử và bảo vệ như mọi thành phần khác của hệ thống — không được trình bày ở dạng 'gọi API và hiển thị kết quả'"*. Sáu NFR dưới đây đáp ứng **từng hạng mục** trong bảng của mục đó.

| ID | Yêu cầu | Cách kiểm chứng | Hạng mục trong v1.3 §11.2 |
| --- | --- | --- | --- |
| `NFR-22` | Trên mẫu pilot: **độ chính xác phát hiện AI ≥ 0.70**; giá trị AI của nhận định Number nằm trong dung sai của giá trị cuối ở **≥ 75%** nhận định | Đánh giá pilot | Tiêu chí chất lượng: thước đo và ngưỡng chấp nhận |
| `NFR-23` | **p95 một lần chạy AI ≤ 5 phút** cho bộ minh chứng ≤ 50 MB tài liệu | Benchmark | Độ trễ |
| `NFR-24` | Có test cho AI **trả sai, trả rỗng, trả chậm, dịch vụ không khả dụng, hết hạn mức**; hệ thống vẫn dùng được | Test report | Kiểm thử gồm cả trường hợp mô hình trả sai, rỗng, chậm |
| `NFR-25` | Lưu **model name, phiên bản prompt, log yêu cầu–phản hồi** trong suốt kỳ; nội dung AI được gắn nhãn; **con người xác nhận hoặc ghi đè** | Code review, UI test | Prompt có version · Minh bạch · Con người trong vòng lặp |
| `NFR-26` | **Loại email và mã số sinh viên** trước khi gửi cho LLM; dữ liệu gửi đi được nêu trong thông báo xử lý dữ liệu; **tắt được AI theo kỳ** | Code review | Nêu rõ dữ liệu có được gửi ra dịch vụ bên ngoài |
| `NFR-27` | Ghi **token và chi phí ước tính** mỗi lần chạy; **hạn mức theo mốc** chặn run mới khi vượt | Unit test | Chi phí vận hành và phương án khi vượt ngân sách |

**Định nghĩa "độ chính xác phát hiện".** Trong số các phát hiện AI mà **con người đã xem**, bao nhiêu phần được xác nhận là đúng: `Confirmed / (Confirmed + Dismissed)`. Phát hiện còn `Open` **không tính vào mẫu số** — chúng chưa được con người phán xét.

#### 3.3.7 Đối chiếu với 6 nhóm NFR của phiếu đăng ký v1.1

Phiếu v1.1 §3.2d gộp lại thành 6 nhóm để vừa độ dài. Bảng này chứng minh **không ngưỡng nào bị mất**.

| Nhóm trong phiếu v1.1 | Ngưỡng phiếu nêu | NFR tương ứng |
| --- | --- | --- |
| **Performance** | p95 ≤ 1 s đọc / ≤ 2 s ghi @ 100 concurrent; xếp lịch 60 nhóm 40 GV ≤ 120 s; biên bản sync ≤ 2 s; từ 360 px | `NFR-01`, `NFR-02`, `NFR-03`, `NFR-16` |
| **Security** | HTTPS + HSTS; mọi endpoint kiểm role và assignment, test allow/deny; trả data ngoài scope = defect; khoá tạm sau 5 lần sai; upload ≤ 50 MB + chữ ký file; loại PII trước khi gọi LLM | `NFR-04`, `NFR-05`, `NFR-06`, `NFR-07`, `NFR-08`, `NFR-26` |
| **Reliability** | Job niêm phong idempotent, tự bù; lỗi GitHub/SonarQube/LLM không chặn, claim thành "Insufficient evidence"; ≥ 99% trong 07:00–21:00 tuần mốc; backup hằng ngày | `NFR-09`, `NFR-10`, `NFR-11`, `NFR-28`; `BR-34` |
| **Integrity & traceability** | SHA-256 mọi file; audit log, không xoá cứng; từ quyết định về claim/nguồn/người ghi/minh chứng AI/commit ≤ 3 lần bấm | `NFR-12`, `NFR-13`, `NFR-14` |
| **Configurability** | Mốc, khung, ngưỡng, vai hội đồng, slot, trọng số điểm là **dữ liệu**; nghiệm thu bằng chuỗi 5 mốc Fall 2026 và một chuỗi khác số mốc; ≥ 70% coverage Domain và Application | `NFR-17`, `NFR-21`; `FR-ACD-09` |
| **AI** | Mỗi giá trị có lý do, độ tự tin, ≥ 1 vị trí minh chứng, nhãn AI; precision ≥ 0.70 trên mẫu pilot; p95 ≤ 5 phút; log token và chi phí; tắt được theo kỳ | `NFR-15`, `NFR-22`, `NFR-23`, `NFR-24`, `NFR-25`, `NFR-27` |

**Hai NFR không nằm trong §3.2d của phiếu** nhưng phiếu vẫn cam kết ở chỗ khác: `NFR-18` OpenAPI — §3.2f *"RESTful API with OpenAPI"*; `NFR-19` `docker compose up` — §3.2e *"GitHub Actions, Docker"*. `NFR-19` còn phục vụ chính nhận định **C2** mà nhóm sẽ bị chấm: phản biện tự cài phần mềm trên máy sạch.

**`[v1.1]` `NFR-11` và `NFR-16` nâng `Should → Must`.** Phiếu §3.2d nêu thẳng hai ngưỡng *"availability ≥ 99% during 07:00–21:00 in milestone weeks"* và *"usable from 360 px width"* như cam kết, không xếp vào Extensions. Phiếu chỉ cho lùi **FR** `Should` khi quá tải, không cho lùi ngưỡng NFR đã nêu. Sau thay đổi, `NFR-19` là NFR `Should` duy nhất trong các bảng có cột độ ưu tiên (§3.3.6 không khai cột này cho `NFR-22`…`27`).

#### 3.3.8 Ba NFR ràng buộc toàn hệ thống

Không gắn với màn hình nào mà ràng buộc **mọi** function. Khi review code, đây là ba thứ phải kiểm trước.

| ID | Ràng buộc | Dấu hiệu đã làm sai |
| --- | --- | --- |
| `NFR-05` | Mọi endpoint kiểm **role và phân công** | Controller chỉ có `[Authorize(Roles = "Lecturer")]` mà không gọi assignment guard |
| `NFR-13` | Mọi thay đổi vào audit log | Có đường ghi dữ liệu đi vòng qua interceptor (raw SQL, bulk update) |
| `NFR-21` | Không hard-code ngưỡng, mức trần, giờ slot, trọng số, thành phần hội đồng | Xuất hiện hằng số `0.75`, `20`, `"07:00"`, `0.32` trong code |

---

## 4. Assessment model

Phần làm nên khác biệt của đề tài. Mười một module kia tồn tại để phần này có dữ liệu.

### 4.1 Năm loại mốc và ba chế độ ra kết quả

**`[v1.1]`** Phiếu v1.1 mở rộng từ 3 lên 5 mốc. Thay vì rải `if (MilestoneType == ...)` khắp handler, mốc khai thêm một cột **`OutcomeMode`** — cái quyết định *mốc này ra kết quả bằng cách nào*.

| `MilestoneType` | Mốc Fall 2026 | `OutcomeMode` | Ra cái gì |
| --- | --- | --- | --- |
| `ScopeReview` | Review 1 | `None` | Biên bản + mục cần xử lý. **Không có kết luận** (`BR-27`) |
| `DesignReview` | Review 2 | `None` | Biên bản + mục cần xử lý + chốt danh sách demo workflow |
| `EligibilityCommittee` | Council 1.1 | `ClaimCeiling` | Kết luận gợi ý = **mức trần xấu nhất** của các claim (`BR-28`); hội đồng chọn bằng hoặc xấu hơn |
| `DefenseCommittee` **`[v1.1]`** | Council 1.2 | `ScoreMatrix` | **Bảng điểm** + kết quả cuối, từ ma trận điểm (`FR-TRI-13`) |
| `SecondDefense` **`[v1.1]`** | Council 2 | `ScoreMatrix` | Kết quả cuối cho **các hạng mục đã chuyển**, theo tiêu chí của mốc nguồn (`FR-TRI-14`) |

**Mốc `SecondDefense` không có khung riêng.** `AssessmentRounds.FrameworkId` của nó để trống; tiêu chí của từng hạng mục lấy từ khung **mà quyết định nguồn đã dùng** (`MilestoneDecisions.FrameworkId` của `MilestoneCarryOvers.SourceDecisionId`). Chỗ chưa khớp giữa `SourceRoundId` (một mốc) và việc Council 2 nhận hạng mục từ **hai** mốc nguồn — xem §5.3 #23.

**Vì sao tách `OutcomeMode` khỏi `MilestoneType`.** `MilestoneType` trả lời *"mốc này đánh giá cái gì"* và dùng để ghép mốc với khung. `OutcomeMode` trả lời *"mốc này ra kết quả bằng cách nào"* và là thứ handler phải đọc. Hai câu hỏi khác nhau: nếu kỳ sau trường thêm một mốc advisory nữa, nó có `MilestoneType` mới nhưng `OutcomeMode = None` — handler **không phải sửa**. Đây là cách giữ `NFR-21` khi số mốc đổi theo kỳ.

#### 4.1.1 Quy trình chung của mọi mốc **`[v1.1]`**

Phiếu v1.1 §3.2b(1): *"All milestones follow one procedure: scheduling; submission and sealing; judgment recording; lock, then tool evidence revealed; conflict resolution; approval and publication."* Review 1: *"cần định nghĩa các tiêu chí cho từng phase, quy trình cho từng phase"*. Quy trình **giống nhau cho cả 5 mốc**; thứ khác nhau giữa các mốc là **dữ liệu** (khung, vai hội đồng, tài liệu bắt buộc, `OutcomeMode`), không phải luồng.

| Bước (phiếu) | Trạng thái mốc | Việc | Function | Khác nhau theo mốc ở đâu |
| --- | --- | --- | --- | --- |
| 0. Cấu hình | `Draft` | Chọn khung, vai hội đồng, tài liệu bắt buộc, các hạn; sinh slot | `ACD-04`, `09`; `SCH-02` | Toàn bộ là dữ liệu của mốc |
| 1. **Scheduling** | `SlotRegistration` → `Scheduling` | Đăng ký lịch rảnh; xếp lịch; áp dụng; **công bố** | `SCH-03`…`10` | `RoundCouncilRoles`, `ReviewerPolicy`, `RequiredTeamSlots` |
| 2. **Submission and sealing** | `Submission` | Tải, finalize; job niêm phong tại `LockAt` kèm commit; thiếu tài liệu → `IsIncomplete` | `EVD-01`…`05`, `08`; `OBS-08` | `RoundRequiredArtifactTypes`, `FinalizeCutoffHours` |
| 3. **Judgment recording** | `Reviewing` | GVHD ghi Internal **trước niêm phong**; hội đồng mở lượt, điểm danh, ghi demo, lỗi, đánh giá External, biên bản | `OBS-01`…`07`, `10`, `11` | Nhận định của khung |
| 4. **Lock, then tool evidence revealed** | `Reviewing` | Khoá đánh giá → chụp `InitialValue` → hiện Industry, tính TRI-2 | `OBS-10`; `TRI-01`, `02`; `AI-01`…`04`; `ANL-03` | — |
| 5. **Conflict resolution** | `Reviewing` | Ma trận; chốt giá trị cuối kèm ghi chú | `TRI-03`, `04` | Bắt buộc ở mốc binding, cảnh báo ở mốc tư vấn (`BR-32`) |
| 6. **Approval and publication** | `Reviewing` → `Closed` | Soạn, duyệt, công bố quyết định; mục cần xử lý; chấm điểm ở mốc bảo vệ; chuyển hạng mục sang mốc sau | `TRI-05`…`09`, `13`, `14`; `REG-09` | `OutcomeMode` |

**Tiêu chí của từng mốc** là khung đánh giá của mốc đó (§4.3); **lịch sử tiêu chí** xem qua `FR-FWK-07`.

### 4.2 Chuỗi Fall 2026 và cấu hình mặc định

Bảng mốc của phiếu v1.1 §3.2b(1), kèm cách tài liệu này hiện thực từng ô.

| Mốc | Loại (phiếu) | Đầu vào | Tiêu chí (phiếu → nhận định) | Đầu ra | Thành phần hội đồng | `ReviewerPolicy` |
| --- | --- | --- | --- | --- | --- | --- |
| **Review 1** | Advisory: scope review | Phiếu đăng ký, Report 1–2, repository, GitHub username | *Scope clear* → `R1-01`…`R1-06`; *feasible* → `R1-07`, `R1-08`; *repository declared* → `R1-12` ⚠; kiểm hồ sơ và cá nhân → `R1-09`…`R1-11` — khung `SE-REVIEW-1 v1` | Biên bản, mục cần xử lý | **2 × Reviewer** | `Free` |
| **Review 2** | Advisory: design review | SRS, SDD, sổ use case, phản hồi mục cần xử lý | *Design matches requirements* → `R2-03`, `04`, `06`, `07`, `10`, `11`; *items closed* → `R2-02` ⚠; *code ownership confirmed* → `R2-05`; phạm vi đã chốt và demo workflow → `R2-01`, `R2-09`; hồ sơ kỹ thuật → `R2-08`, `R2-12`, `R2-13` — khung `SE-REVIEW-2 v1` | Biên bản, **danh sách demo workflow đã chốt** | **2 × Reviewer** | `KeepAtLeastOne` |
| **Council 1.1** | Binding: eligibility | Bộ minh chứng đã niêm phong kèm commit | **25 nhận định**: *mandatory* `A1`–`A3` · *scope* `B1`–`B5` · *submission* `C1a`–`C5` · *per-student* `S1`, `S2` · *technical* `TC1`–`TC9` — khung `SE-COMMITTEE-1.1 v1` | Kết luận gợi ý; quyết định | Chair, Reviewer, Secretary | `AllNew` |
| **Council 1.2** **`[v1.1]`** | Binding: defense | Hồ sơ hợp nhất của nhóm | *Configured scoring matrix; each member scores each student* → `ScoreComponents` của `SE-DEFENSE-1.2 v1`, `FR-TRI-13` | **Bảng điểm**, kết quả cuối | Chair, Reviewer, Secretary ⚠ | `Free` ⚠ |
| **Council 2** **`[v1.1]`** | Binding: second defense | Hạng mục không đạt kèm chuỗi minh chứng | *Criteria of the failed milestone* → khung của quyết định nguồn (`FR-TRI-14`) | Kết quả cuối | Chair, Reviewer, Secretary ⚠ | `KeepAtLeastOne` ⚠ |

⚠ ở cột tiêu chí: `R1-12` là nhận định đề xuất (§4.3.1). *"Items closed"* hiện chỉ được `R2-02` (*"Report 1–4 đã cập nhật theo biên bản Review 1"*) phủ gián tiếp; đề xuất thêm nguồn Internal dẫn xuất cho `R2-02` đọc **tỉ lệ mục cần xử lý của Review 1 đã `Verified`** — chờ GVHD cùng việc còn mở #6.

**Tài liệu bắt buộc theo mốc `[v1.1]`** — cột "Đầu vào" ở trên được cấu hình thành dữ liệu ở `RoundRequiredArtifactTypes`. Giá trị seed đề xuất, khớp với các quy tắc dẫn xuất đang có:

| Mốc | Tag bắt buộc | Nhận định dùng nó |
| --- | --- | --- |
| Review 1 | `Report1`, `Report2` | `R1-09` |
| Review 2 | `Report3`, `Report4` | `R2-02` |
| Council 1.1 | `Report1`…`Report6`, `Slide`, `DemoScript` | `C1a`, `C3` |
| Council 1.2 ⚠ | `Slide` | — |
| Council 2 ⚠ | — *(dùng bộ đã niêm phong của mốc nguồn, `BR-19`)* | — |

⚠ **Chưa có văn bản nào quy định thành phần hội đồng và chính sách phản biện của Council 1.2 và Council 2.** Giá trị trên là **đề xuất của nhóm**, cần GVHD chốt — xem §5.3 việc còn mở #1. Vì cả hai nằm trong `RoundCouncilRoles` và `AssessmentRounds.ReviewerPolicy` nên **đổi là sửa dữ liệu**, không sửa code.

#### 4.2.1 Kết quả mốc trước nuôi mốc sau **`[v1.1]`**

Phiếu v1.1 §3.2a nêu vấn đề *"results of one milestone are not carried into the next"*, và §3.2b(5) cam kết *"results of one milestone feed the next"*. Đây là đúng những gì được chuyển:

| Từ | Sang | Cái gì được chuyển | Lưu ở / function |
| --- | --- | --- | --- |
| Review 1 | Review 2 | Mục cần xử lý → nhóm phản hồi, GVHD/phản biện xác nhận; mỗi dòng Record of Changes của phiếu gắn với mục đã gây ra nó | `ActionItems`, `RegistrationFormChanges.ReasonActionItemId`; `FR-TRI-11`, `12`, `FR-REG-02` |
| Review 1 | Review 2 | Phản biện: Review 2 giữ ≥ 1 phản biện của Review 1 | `ReviewerPolicy = KeepAtLeastOne` (`BR-12`) |
| Review 2 | Council 1.1 | Danh sách demo workflow **chốt** khi quyết định Review 2 công bố; tính năng bắt buộc của 1.1 = tính năng của use case thuộc workflow đã chốt | `DemoWorkflows.FrozenAt`; `FR-REG-09` |
| Review 1–2 | Council 1.1 | Sổ use case, bảng đóng góp, OGA Report 1–6 | `UseCases`, `ContributionDeclarations`, `OgaScores` |
| Council 1.1 | Council 1.2 | Nhóm `Pass` hoặc `PassWithRevisions` đã `Completed`; kết luận từng sinh viên (sinh viên `Redo` không vào 1.2) | `MilestoneDecisions.EffectiveOutcome`, `DecisionStudentOutcomes` |
| Council 1.1, 1.2 | Council 2 | Hạng mục không đạt kèm chuỗi minh chứng và **phiên bản khung đã dùng** | `MilestoneCarryOvers`; `FR-TRI-14` ⚠ #23 |
| Mọi mốc | Mốc sau, kỳ sau | Phiên bản khung đã dùng cho từng quyết định — kết quả cũ vẫn giải thích được | `MilestoneDecisions.FrameworkId`, `FrameworkVersion`; `FR-FWK-07` |

**Luồng giữa các mốc:**

```text
Review 1 ──► Review 2 ──► Council 1.1
                              │
          ┌───────────────────┼────────────────────┬──────────────────┐
          │                   │                    │                  │
     Outcome = Pass    PassWithRevisions    RetakeDefense2         Redo
          │                   │                    │                  │
          │            FR-TRI-10 theo dõi          │            không bảo vệ
          │            ┌──────┴──────┐             │              kỳ này
          │       Completed       Failed           │
          │            │             └──► Redo     │
          ▼            ▼                           ▼
      Council 1.2  Council 1.2                 Council 2  ◄── FR-TRI-14
          │                                         ▲
     ┌────┴────┐                                    │
   Pass    RetakeDefense2 ───────────────────────────┘
     │
  Kết quả cuối
```

**Bốn kết luận và quy tắc "mức thấp nhất"** (`BR-28`). Thứ tự từ tốt tới xấu:

`Pass` → `PassWithRevisions` → `RetakeDefense2` → `Redo`

Kết luận gợi ý = **mức trần xấu nhất** trong các phán định. Hội đồng chọn **bằng hoặc xấu hơn**; xấu hơn phải có ghi chú; **không bao giờ tốt hơn**. Hướng dẫn 1.1 ghi nguyên văn hai câu: *"Hội đồng luôn chọn mức thấp nhất trong số các mức mà nhóm rơi vào"* và *"hội đồng không có quyền châm chước"*. **Chặn ở backend.**

### 4.3 Catalog nhận định

Ba khung của ba mốc đầu đã được đặc tả đầy đủ (R11). Bảng dưới là danh mục để đối chiếu; chi tiết ngưỡng, dung sai và bảng dẫn xuất ở R11.

#### 4.3.1 `SE-REVIEW-1 v1` — 11 nhận định (+ `R1-12` đề xuất `[v1.1]`)

| Mã | Nhận định | Kiểu · Scope | Nguồn |
| --- | --- | --- | --- |
| `R1-01` | Slide tổng quan đủ bốn phần: Context, Problems, FR, NFR | YesNo · Team | Internal · External |
| `R1-02` | Danh sách tính năng **có mã** và **phân loại** Must/Should/Nice | YesNo · Team | External |
| `R1-03` | Có mục **Out of scope** liệt kê rõ | YesNo · Team | Internal · External |
| `R1-04` | NFR viết ở dạng **ngưỡng đo được** | Level · Team | Internal · External |
| `R1-05` | Mỗi tính năng gắn được với một actor và một giá trị | Level · Team | Internal · External |
| `R1-06` | Khảo sát **2–3 hệ thống hiện có** và chỉ ra khoảng trống | Level · Team | External |
| `R1-07` | Ước lượng khối lượng, đối chiếu số thành viên × số tuần còn lại | Level · Team | Internal · External |
| `R1-08` | **Phạm vi phù hợp với 4–5 thành viên** — nhận định trung tâm của mốc | Level · Team | Internal · External |
| `R1-09` | Report 1 và 2 theo template Nhà trường | YesNo · Team | External · **Industry** (quy tắc hệ thống: có tag trong bộ đã niêm phong) |
| `R1-10` | Phiếu đăng ký v1.1 có Record of Changes A/M/D và GVHD đã xem | YesNo · Team | Internal (dẫn xuất) · External |
| `R1-11` | **Mọi thành viên nắm được nội dung slide** | Level · **Individual** | External |
| `R1-12` **`[v1.1]`** ⚠ | **Đã khai repository và mọi thành viên đã khai GitHub username** | YesNo · Team | **Industry** (quy tắc hệ thống: có `TeamRepositories` đang hoạt động, GitHub App truy cập được, mọi `TeamMembers` có `GitHubUsername`) |

**`R1-12` là đề xuất của tài liệu này**, chưa có trong `triassess-review-1-2`. Phiếu v1.1 ghi đầu vào Review 1 là *"Registration, Reports 1–2, repository, usernames"* và tiêu chí *"Scope clear, feasible; **repository declared**"*, nhưng 11 nhận định cũ không có nhận định nào kiểm repository. Cần một rule key mới (đề xuất `repository.declared_with_usernames`) và GVHD duyệt cùng việc còn mở #6.

**`R1-11` là nhận định `Individual` duy nhất của hai khung Review.** Nó sinh `ClaimResults` theo từng sinh viên và hiện trong ma trận, nhưng **không sinh `DecisionStudentOutcomes`** (`BR-27`) và không có mức trần — nên không có hệ quả nào với sinh viên ở tuần 4. Giá trị của nó là **cảnh báo sớm**: một sinh viên không giải thích được phần mình ở Review 1 là tín hiệu cho A1 và TC9 ở Council 1.1.

**Không có metric Analytics ở Review 1** — tuần 4–5 repository mới khai, chưa đủ lịch sử commit để đo. `R1-12` chỉ kiểm **repository đã khai**, bằng quy tắc hệ thống, không cần module ANL. Đây là lý do ANL không bị kéo lên giai đoạn 1.

#### 4.3.2 `SE-REVIEW-2 v1` — 13 nhận định

| Mã | Nhận định | Kiểu · Scope | Nguồn |
| --- | --- | --- | --- |
| `R2-01` | Phiếu đăng ký đã **baseline trước `BaselineDeadline`** | YesNo · Team | Internal (dẫn xuất) · External |
| `R2-02` | Report 1–4 đã cập nhật theo biên bản Review 1 | Level · Team | Internal · External · **Industry** |
| `R2-03` | **Component Diagram** kiến trúc, mỗi khối có giải thích | Level · Team | Internal · External |
| `R2-04` | **ERD đủ ba mức** Conceptual – Logical – Physical, đúng ranh giới | Level · Team | Internal · External |
| `R2-05` | **Bảng đóng góp Week 1–8 khớp bằng chứng**: chênh lệch lớn nhất ≤ ngưỡng | Number · Team | Internal · **Industry** (`commit_share`, **không bắt buộc**) |
| `R2-06` | **State Machine Diagram** cho mọi main entity có trường trạng thái | Level · Team | Internal · External |
| `R2-07` | **Activity Diagram có swimlane** cho mọi luồng nghiệp vụ chính | Level · Team | Internal · External |
| `R2-08` | Đủ bảng dịch vụ bên thứ ba · công nghệ · DevOps · môi trường | YesNo · Team | Internal · External |
| `R2-09` | **Danh sách Demo Workflows hợp lệ**: 4–7, ≥ 1 nhánh ngoại lệ, phủ main actor, 12–18 phút | YesNo · Team | Internal (dẫn xuất) · External |
| `R2-10` | **Mỗi workflow truy vết được** tới Activity Diagram, test case, User Manual | Level · Team | Internal · External |
| `R2-11` | **Nhất quán giữa các sơ đồ** theo 8 ràng buộc của v1.3 §10 | Level · Team | Internal · External |
| `R2-12` | Sơ đồ cùng một công cụ, đúng **UML 2.5.1**, file nguồn trong repository | Level · Team | Internal · External |
| `R2-13` | Có mục **AI Usage Declaration** trong Report 2 | YesNo · Team | Internal · External |

**Trụ Industry của `R2-05` là `IsRequired = 0`.** Nhóm chưa đăng ký repository thì quan sát Industry ở `Unavailable` và nhận định vẫn tính được từ trụ Internal — đúng cơ chế `BR-34`. Nghĩa là **Review 2 chạy được mà không cần module ANL**, và khi ANL lên thì nhận định này tự có triangulation thật mà không phải sửa khung.

#### 4.3.3 `SE-COMMITTEE-1.1 v1` — 25 nhận định

**Điều kiện bắt buộc A, B, C**

| Mã | Điều kiện | Scope · ConsequenceScope | Mức trần khi không đạt |
| --- | --- | --- | --- |
| **A1** | Tài liệu và phần mềm do chính nhóm làm, **từng người chứng minh được** | Individual · **Team** | **Redo** ⚠ |
| **A2** | Demo được **ít nhất một use case trọn vẹn** | Team · Team | **Redo** ⚠ |
| **A3** | **Không phần OGA nào dưới 2/10** | Individual · **Student** | Redo cho sinh viên đó |
| **B1** | Hoàn thành **≥ 75%** use case đăng ký ở Report 3 | Team · Team | RetakeDefense2 |
| **B2** | **≥ 20 use case cỡ trung bình** (3–7 transaction) đã hoàn thành | Team · Team | RetakeDefense2 |
| **B3** | **Không quá 3 lỗi logic** nghiêm trọng | Team · Team | RetakeDefense2 |
| **B4** | **Không quá 1 lỗi show-stopper** | Team · Team | RetakeDefense2 |
| **B5** | Không phải **cả nhóm** có OGA hiện tại dưới 5 | Team · Team | RetakeDefense2 |
| **C1a** | Đủ **Report 1–6** | Team · Team | PassWithRevisions |
| **C1b** | Report viết bằng **tiếng Anh** | Team · Team | PassWithRevisions |
| **C2** | **Cài được trên máy sạch** theo tài liệu của nhóm | Team · Team | PassWithRevisions |
| **C3** | Có **slide và kịch bản demo** nộp trước | Team · Team | PassWithRevisions |
| **C4** | Có **bảng phân công và minh chứng đóng góp** | Team · Team | PassWithRevisions |
| **C5** | Đủ **4–5 thành viên và tất cả có mặt** | Team · Team | PassWithRevisions |

⚠ Mức trần của **A1 và A2**: syllabus nói `RetakeDefense2`, hướng dẫn 1.1 nói `Redo`; đang seed `Redo`. **Chặn việc seed khung 1.1** — xem §5.3 việc còn mở #2.

**Hai điều kiện cá nhân chỉ có trong syllabus**

| Mã | Điều kiện | Scope · ConsequenceScope | Mức trần |
| --- | --- | --- | --- |
| **S1** | OGA hiện tại của sinh viên **≥ 5** | Individual · **Student** | Redo cho sinh viên đó |
| **S2** | Dự **≥ 80% số buổi họp** với GVHD | Individual · **Student** | Redo cho sinh viên đó |

Hướng dẫn 1.1 **không nhắc S1 và S2**. Nếu chỉ làm theo hướng dẫn, hệ thống sẽ thiếu hai điều kiện có thật trong syllabus. Đây là lý do syllabus được đặt làm **căn cứ cao nhất**.

**Chín tiêu chí đánh giá theo mức** — mỗi tiêu chí ở một trong ba mức Đạt / Cần sửa / Không đạt. **TC3, TC7, TC9 là trọng yếu** (`IsCritical = 1`).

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

**Hai cột dễ nhầm.** `Scope` = nhận định được **đánh giá** ở cấp nào. `ConsequenceScope` = mức trần của nó **áp lên ai**. A1 và TC9 là `Individual` + `Team`: chấm từng người, **cả nhóm chịu**. A3, S1, S2 là `Individual` + `Student`. Nhầm hai cột này là làm sai `BR-35`.

#### 4.3.4 `SE-DEFENSE-1.2 v1` — ma trận điểm **`[v1.1]`**

Khung của Council 1.2 **không khai nhận định có mức trần** mà khai `ScoreComponents`. Bộ thành phần cụ thể **chưa được văn bản nào quy định** — xem §5.3 việc còn mở #3. Hình dạng cấu hình:

| Cột | Ý nghĩa |
| --- | --- |
| `Code`, `Name` | Mã và tên thành phần, ví dụ trình bày, demo, hỏi đáp, chất lượng tài liệu |
| `MaxScore` | Điểm tối đa của thành phần |
| `WeightPercent` | Trọng số; **tổng = 100** |
| `ScoreScope` | `Team` — một điểm cho cả nhóm · `Individual` — điểm riêng từng sinh viên |
| `PassFloor` | Điểm sàn; dưới sàn thì không đạt dù điểm tổng cao |
| `AssessmentFrameworks.PassScoreThreshold` | Ngưỡng điểm tổng để `Pass` |

Khi GVHD chốt bộ thành phần, nó được **seed qua `FR-FWK-06`** và sau đó là dữ liệu cấu hình thuần — đổi không cần deploy (`NFR-21`).

### 4.4 Thuật toán TRI-2

**Thang số chung.** Mọi quan sát lưu ở `decimal(18,4)`. Level: `Pass` = 2 · `NeedsRevision` = 1 · `Fail` = 0. YesNo: 1 / 0. Number: giá trị thật. Một thang duy nhất nên **một thuật toán so sánh** xử lý được mọi kiểu nhận định.

**Năm trạng thái của `ClaimResults`**

| Trạng thái | Nghĩa |
| --- | --- |
| `Pending` | Chưa đủ quan sát để kết luận |
| `SingleSource` | Chỉ **một** trụ có giá trị — vẫn tính được nhưng **không có tam giác hóa** |
| `Consistent` | Nhiều trụ, các giá trị **đồng thuận** trong dung sai |
| `Conflict` | Nhiều trụ, **lệch nhau** quá dung sai → hội đồng phải xử lý |
| `Resolved` | Hội đồng đã chốt giá trị cuối kèm ghi chú (`FR-TRI-04`) |

**Các bước**

1. Gom mọi `ClaimObservation` của *(nhóm hoặc sinh viên) × mốc × nhận định*, bỏ các quan sát `Unavailable`.
2. Không còn quan sát nào, hoặc thiếu quan sát của một nguồn `IsRequired = 1` → `Pending`. **`[v1.1]`** Nếu nguyên nhân là quan sát `Unavailable` (công cụ lỗi, AI tắt) thì kết quả được hiện là **Insufficient evidence** — suy ra lúc đọc từ quan sát `Unavailable`, không cần cột riêng — để giao diện, hồ sơ minh chứng và báo cáo hiện đúng thuật ngữ của phiếu v1.1 §3.2d — khác với `Pending` vì *người chưa ghi*.
3. Một quan sát → `SingleSource`, giá trị cuối = giá trị đó.
4. Nhiều quan sát → so theo `ValueType` và `Tolerance`: Level và YesNo so **bằng nhau**; Number so **chênh lệch ≤ `Tolerance`**.
5. Đồng thuận → `Consistent`; **giá trị External được ưu tiên** làm giá trị cuối (`BR-33`) vì hội đồng là người quan sát trực tiếp.
6. Lệch → `Conflict`; giá trị cuối để trống tới khi hội đồng chốt. Ở mốc binding, `BR-32` **chặn gửi duyệt** khi còn `Conflict` hoặc `Pending` trên nhận định bắt buộc.
7. Áp toán tử và ngưỡng của nhận định lên giá trị cuối → **phán định** đạt / cần sửa / không đạt, và từ đó ra **mức trần**.
8. Lưu `AlgorithmVersion` để kết quả cũ giải thích được khi thuật toán đổi.

**`InitialValue` là thứ làm nên RQ2.** Khi hội đồng khoá đánh giá, mọi quan sát External ghi tay được **chụp lại** vào `InitialValue`. Sửa sau đó vẫn giữ giá trị ban đầu. Nhờ vậy đo được đúng hiện tượng mà RQ2 hỏi: *sau khi thấy bằng chứng analytics và AI, bao nhiêu phán định đổi và đổi theo hướng nào*.

### 4.5 Ba khoá — dòng thời gian của quyền xem

Thứ tự này là **bất biến** của hệ thống. Vi phạm một khoá là làm tam giác hóa thành giả.

| Khoá | Thời điểm | Khoá ai khỏi làm gì | Quy tắc |
| --- | --- | --- | --- |
| **1. Niêm phong** | `LockAt` của nhóm | Nhóm không sửa được tài liệu và không đổi được commit được chấm | `BR-18`, `BR-19` |
| **2. Trụ Internal** | Ngay khi niêm phong | **GVHD** không sửa được đánh giá Internal của mình nữa | `BR-40` |
| **3. Đánh giá ban đầu** | `JudgmentLockedAt` của lượt | Trước đó: **hội đồng** không thấy bằng chứng Industry. Sau đó: thấy đủ, nhưng mọi sửa đổi đều giữ `InitialValue` | `BR-31` |

**Khoá 2 và khoá 3 ngược chiều nhau, cùng một mục đích**: *không ai được chỉnh trụ của mình sau khi nhìn thấy trụ khác*. GVHD bị khoá sớm vì họ xem dashboard suốt kỳ (có chủ ý, formative). Hội đồng được xem dashboard muộn vì họ chỉ có 45 phút và dễ bị neo theo công cụ.

**`[v1.1]`** Chấm điểm ở Council 1.2 (`FR-TRI-13`) đứng **sau khoá 3** — cùng lý do: điểm không được neo theo bằng chứng công cụ.

### 4.6 Dữ liệu cho câu hỏi nghiên cứu **`[v1.1]`**

Phiếu v1.1 §3.3 giữ mục tiêu nghiên cứu của v1.0 và rút còn hai câu hỏi. RQ1 là tổng quan tài liệu, **không** đòi chức năng của nền tảng — đầu ra của nó đi vào khung đánh giá qua `ClaimStandardRefs`. RQ2 **đòi dữ liệu từ nền tảng**:

> **RQ2** — *khi bằng chứng analytics và AI được hiện ra sau một đánh giá ban đầu độc lập, phán định đổi trên bao nhiêu nhận định và theo hướng nào?*

| Thước đo của RQ2 (phiếu §3.3c) | Dữ liệu cần | Có chưa |
| --- | --- | --- |
| Tỉ lệ nhận định có phán định đổi | `ClaimObservations.InitialValue` vs `Value` (External), áp ngưỡng của nhận định | ✅ `FR-OBS-04`, `FR-OBS-10` |
| Hướng đổi so với bằng chứng công cụ | Giá trị quan sát Industry của cùng nhận định | ✅ `FR-TRI-01`, `FR-AI-02` |
| **Độ đồng thuận của hội đồng trước và sau khi lộ bằng chứng** (Krippendorff's α) | Đánh giá **của từng thành viên** hội đồng, trước và sau khoá | ❌ **Thiếu** — `ClaimObservations` chỉ có **một** dòng External cho mỗi nhận định (giá trị chung của hội đồng), nên không tính được α giữa các người chấm. Xem §5.3 #27 |
| Độ chính xác của AI so với xác nhận của người | `AiFindings.Status` | ✅ `FR-AI-04`, `NFR-22` |
| Chỉ dữ liệu của **người tham gia đã đồng ý** | Ghi nhận đồng ý tham gia nghiên cứu, tách khỏi xác nhận thông báo bắt buộc | ✅ **thêm ở v1.1**: `FR-USR-05`, `PrivacyNoticeAcknowledgements.ResearchConsent` |
| Xuất ẩn danh, kèm **phiên bản khung, commit, prompt và model** | `MilestoneDecisions.FrameworkVersion`, `Submissions.CommitSha`, `AiAssessmentRuns.PromptVersion`, `ModelName` | ✅ **thêm ở v1.1** vào tiêu chí `FR-RPT-05`; cách ẩn danh id còn mở (§5.3 #12) |

Nếu #27 chưa được giải trước pilot, RQ2 vẫn đo được ba thước đo còn lại; α phải bỏ hoặc đo bằng cách khác — cần ghi rõ trong phần *Limitations* của báo cáo nghiên cứu.

---

## 5. Appendices

### 5.1 Traceability

#### 5.1.1 Function → Use case

| Module | Function → Use case |
| --- | --- |
| **AUTH** | `01` → D01 · `02` → *không vẽ* · `03`…`06` → D01 |
| **USR** | `01` → D02 · `02` → D03 · `03` → D02 · `04` → D01 · `05` → D01 (xác nhận), D03 (soạn) · **`06` → D02** |
| **ACD** | `01` → **D06** · `02`, `03` → D05 · `04` → D06 · `05` → D14 · `06` → D05 · `07` → **D06** · `08` → D06 · **`09` → D06** |
| **REG** | `01` → D13 · `02`, `03` → D12 · `04`, `05` → D13 · `06` → D14 · `07` → D17 · `08`, `09` → D14 · `10` → D18, D19, D23 |
| **FWK** | `01`…`05` → D04 · `06` → *không vẽ* · **`07` → D04** |
| **SCH** | `01` → D03 · `02` → D09 · `03`, `04` → D08 · `05`, `06` → D09 · `07` → D10 · `08` → D07 · `09`, `10` → D09 · `11` → D11 · `12`, `13` → D10 |
| **EVD** | `01` → D15 · `02`, `03` → D18, D19, D23 · `04` → D15 · `05` → *background* · `06` → D03 · `07`, `08` → D15 |
| **OBS** | `01` → D17 · `02` → D14 · `03` → D17 · `04` → D25 · `05`…`07` → D25 · `08` → D23 · `09` → D17 *(bên trong)* · `10` → D24 · **`11` → D24** |
| **AI** | `01`…`04` → D21 · `05` → D03 |
| **ANL** | `01` → D18, D20 *(theo yêu cầu)*; *background (định kỳ)* · `02` → *background* · `03` → D18, D19, D20 · `04` → *background* |
| **TRI** | `01` → *background* · `02` → D24, D26 *(bên trong)* · `03` → D18, D20, D26 · `04` → D26 · `05`…`09` → D27 · `10` → *background* · `11` → D29 · `12` → D30 · **`13` → D27** · **`14` → D31** |
| **RPT** | `01`, `02` → D20 · `03` → D28 · `04` → *xuyên suốt* · `05` → D20 |

**`[v1.1]` 90/98 function nằm trong một ellipse cụ thể.** Tám function không vẽ (ba function kỹ thuật và năm background function của platform module) và ba function là bước tính toán bên trong — xem §2.2.9. Bản 1.0 là 95/98 vì còn vẽ System Scheduler và Analytics Engine thành actor.

**Sáu function mới không sinh ellipse mới.** `FR-USR-06` vào `UC-D02` theo quy tắc gộp R2 (cùng actor Admin, cùng nhóm dữ liệu phân quyền). `FR-ACD-09` vào `UC-D06` (cùng PM, cùng `AssessmentRounds`). `FR-FWK-07` vào `UC-D04` (chỉ đọc, cùng nhóm dữ liệu khung). `FR-OBS-11` vào `UC-D24` (là nội dung của việc điều hành một buổi). `FR-TRI-13` vào `UC-D27` (chấm điểm là đầu vào của việc ra kết quả). `FR-TRI-14` thành nội dung chính của `UC-D31`, nay do **Program Manager** thực hiện (phiếu v1.1: PM *"move failed teams to Council 2"*). **29 ellipse đang dùng** (31 mã, `D16` và `D22` ngưng).

#### 5.1.2 Function → Business rule

| BR | Function bị ràng buộc |
| --- | --- |
| `BR-02` | `FR-SCH-05`, `07`, `13`; **`FR-USR-06`** |
| `BR-04` | `FR-SCH-04` |
| `BR-05` | `FR-REG-02`/`03`/`06`/`08`, `FR-SCH-04`, `FR-EVD-01`/`04`/`07`/`08`, `FR-OBS-02`, `FR-TRI-11` |
| `BR-09` | `FR-ACD-04`, `FR-SCH-13`, `FR-TRI-08` |
| `BR-12` | `FR-SCH-05`, `07`, `13` |
| `BR-14` | `FR-AI-01` |
| `BR-17` | `FR-EVD-01` |
| `BR-18`, `BR-19` | `FR-EVD-04`, `05`, `08`, `FR-SCH-06`, `12`; **`FR-TRI-14`** |
| `BR-20` | `FR-AUTH-01`, `FR-USR-01` |
| `BR-21` | `FR-FWK-04`, `05`, `FR-ACD-08`; **`FR-FWK-07`**, **`FR-ACD-09`** |
| `BR-22` | `FR-FWK-02`, `FR-AI-02` |
| `BR-23` | `FR-RPT-03` |
| `BR-24` | `FR-EVD-02`, `03` |
| `BR-25` | `FR-REG-01`, `02`, `05` |
| `BR-26` | `FR-REG-08`, `09` |
| `BR-27` | `FR-TRI-05`, `06` |
| `BR-28` | `FR-TRI-05`, `06` |
| `BR-29` | `FR-TRI-09` |
| `BR-30` | `FR-TRI-10`, `12`; **`FR-TRI-14`** |
| `BR-31` | `FR-OBS-04`, `08`, `10`, `FR-TRI-03`, `FR-AI-01`, `04`, `FR-ANL-03`; **`FR-TRI-13`** |
| `BR-32` | `FR-TRI-04`, `06`; **`FR-TRI-13`** |
| `BR-33` | `FR-OBS-05`, `FR-TRI-02` |
| `BR-34` | `FR-AI-05`, `FR-TRI-02` |
| `BR-35` | `FR-TRI-05`, `06`; **`FR-TRI-13`** |
| `BR-36` | `FR-ACD-07`, `FR-OBS-03` |
| `BR-37` | `FR-OBS-01` |
| `BR-38` | `FR-USR-05` |
| `BR-39` | `FR-OBS-09` |
| `BR-40` | `FR-OBS-01`, `FR-EVD-05`, `FR-AI-01`, `FR-ANL-03` |
| `BR-41` | `FR-TRI-04` |
| `BR-42` | `FR-OBS-05` |

#### 5.1.3 Function → NFR

| NFR | Function bị ràng buộc |
| --- | --- |
| `NFR-02` | `FR-SCH-05` |
| `NFR-03` | `FR-TRI-02`; **`FR-OBS-11`** |
| `NFR-05` | **mọi function** |
| `NFR-06` | `FR-AUTH-03`…`06` |
| `NFR-07` | `FR-EVD-01` |
| `NFR-09` | `FR-EVD-05`, `FR-TRI-10` |
| `NFR-10` | `FR-EVD-05`, `FR-ANL-01`, `FR-AI-01` |
| `NFR-12` | `FR-EVD-01`, `03`, `FR-REG-03` |
| `NFR-13` | `FR-USR-03` + mọi function ghi dữ liệu |
| `NFR-14` | `FR-TRI-03`, `FR-REG-10`; **`FR-FWK-07`**, **`FR-OBS-11`** |
| `NFR-15` | `FR-AI-02` |
| `NFR-16` | `FR-OBS-04`…`07`, `10`, `FR-TRI-03`, `04`; **`FR-OBS-11`**, **`FR-TRI-13`** |
| `NFR-21` | `FR-ACD-04`, `07`, `FR-FWK-01`, `02`, `FR-SCH-01`; **`FR-ACD-09`** |
| `NFR-22`…`27` | `FR-AI-01`…`05` |
| `NFR-26` | `FR-AI-01`, `FR-USR-05`, `FR-RPT-05` |

#### 5.1.4 Quy tắc nhất quán giữa các sơ đồ (v1.3 §10)

Đây là nội dung hội đồng kiểm nhiều nhất. Bảng này nói **tài liệu nào chứa đầu nào của mỗi ràng buộc**.

| Ràng buộc | Đầu A | Đầu B | Kiểm bằng |
| --- | --- | --- | --- |
| Mỗi actor trong Use Case Diagram ↔ một cột role trong Screen Authorization | §2.1 | **§3.1.3** | Đối chiếu 7 cột của §3.1.3 với §2.1.5 |
| Mỗi use case ↔ ≥ 1 function trong §3.2 | §2.2 | §3.2 | **§5.1.1** |
| Mỗi use case chính ↔ ≥ 1 Sequence Diagram | §2.2 | Report 4 | Đối chiếu tên sơ đồ với `UC-D…` |
| Mỗi thực thể trong ERD logic ↔ bảng trong thiết kế CSDL ↔ mục trong Entities Description | §3.1.5 | Report 4 | Đối chiếu ba danh sách |
| Thực thể có trường trạng thái ↔ có State Machine Diagram, giá trị trùng nhau | **§3.1.6** | Report 4 | Liệt kê các cột `Status` |
| Mỗi Demo Workflow ↔ Activity Diagram có swimlane ↔ nhóm test case ↔ mục User Manual ↔ slide demo | `FR-REG-08` | Report 4, 5 | Dùng chung danh sách chốt ở Review 2 |
| Mỗi tính năng bắt buộc ↔ test case trong Report 5 ↔ mục user manual | `FR-REG-10` | Report 5 | Ma trận truy vết |

#### 5.1.5 Function → gói công việc của phiếu **`[v1.1]`**

Phiếu v1.1 §3.2g chia việc thành TP1–TP6. Bảng này cho biết **function nào phải xong ở iteration nào**, theo đúng chữ của phiếu.

| Gói (phiếu) | Tuần | Phiếu ghi | Function | Gate |
| --- | --- | --- | --- | --- |
| TP1 elicitation | 1–3 | Quy trình hiện hành, giao thức RQ1, mô hình mốc Fall 2026 | — *(tài liệu)* | — |
| TP2 specification & design | 3–5 | SRS, use case, ERD, kiến trúc, CI | — *(tài liệu này)* | Review 1, chốt baseline |
| **TP3** iteration 1 | 5–8 | *authentication, authorization, milestone chain configuration, versioned frameworks with history, scope traceability, submission and sealing* | `AUTH-*`; `USR-01`, `03`, `04`, `05`; `ACD-*`; `FWK-01`, `02`, `04`…`07`; `REG-*`; `EVD-*`; `SCH-01`, `02`, `07`, `10`, `11` *(lịch thủ công, đủ để có `LockAt`)* | Review 2 |
| **TP4** iteration 2 | 9–11 | *Internal and External recording, concurrent minutes, triangulation, decisions, action items, automatic scheduling* | `SCH-03`…`06`, `08`, `09`, `12`, `13`; `OBS-01`…`11` *(`OBS-10`: mở, khoá, chụp `InitialValue`, đóng)*; `TRI-01`…`12`; `RPT-01`, `03` | Thử RQ2 trên buổi mô phỏng |
| **TP5** iteration 3 | 11–13 | *Analytics Engine, standards register, AI, blind-then-reveal, exports, permission report, Councils 1.2 and 2* | `ANL-*`; `FWK-03`; `AI-*`; `OBS-10` (phần khoá → hiện Industry); `RPT-02`, `04`, `05`; `USR-06`; `TRI-13`, `14` | — |
| TP6 testing & pilot | 13–15 | System, E2E, load, AI robustness; pilot RQ2; deploy | `NFR-01`, `02`, `22`…`24`, `28` | Council 1.1 và 1.2 |

Hai chỗ thứ tự này ép thiết kế: (1) **TP3 đã có niêm phong** trong khi xếp lịch tự động ở TP4 — nên ở TP3 lịch được lập bằng `FR-SCH-07` (thủ công) để có `LockAt`; (2) **blind-then-reveal ở TP5** nhưng ghi nhận External ở TP4 — nên `InitialValue` phải được chụp ngay từ TP4 (`FR-OBS-10` phần khoá), chỉ phần *hiện Industry* đợi TP5, nếu không dữ liệu RQ2 của buổi mô phỏng TP4 sẽ thiếu. `USR-02` không có trong chữ của TP nào; `USR-05` (thông báo xử lý dữ liệu) đã làm cùng AUTH vì nó chặn luồng đăng nhập.

### 5.2 Mapping sang ISO/IEC/IEEE 29148:2018

Phiếu v1.1 §3.2b cam kết 29148:2018 là một trong các chuẩn neo. Bảng này chỉ ra mục nào của tài liệu đáp ứng mục nào của chuẩn — và chỗ nào **cố tình** nằm ngoài tài liệu này.

| 29148:2018 §9.5.x (SRS outline) | Mục của tài liệu này | Ghi chú |
| --- | --- | --- |
| 1.1 Purpose | §1.1 | |
| 1.2 Scope | §1.2 | In scope / out of scope lấy nguyên từ phiếu v1.1 |
| 1.3 Product overview — perspective, functions, user characteristics | §1.2, §2.1, §2.2 | |
| 1.3.4 Limitations | §2.4, §5.3 | |
| 1.4 Definitions | §1.3 | |
| 2 References | §1.4 | |
| 3.1 Functions | **§3.2** | 98 function kèm tiêu chí chấp nhận |
| 3.2 Performance requirements | §3.3.1 | `NFR-01`…`03` |
| 3.3 Usability requirements | §3.3.5 | `NFR-16` |
| 3.4 Interface requirements | §3.1.1–3.1.3, `NFR-18` | Giao diện người dùng ở §3.1; giao diện lập trình ở tài liệu API |
| 3.5 Logical database requirements | **§3.1.5**, §3.1.6 | Mức conceptual; logical và physical ở Report 4 |
| 3.6 Design constraints | §2.4, §3.3.5 | Stack, Clean Architecture, DDD, `NFR-17`…`21` |
| 3.7 Software system attributes — reliability, availability, security, maintainability, portability | §3.3.2–3.3.5 | Phân nhóm theo ISO/IEC 25010:2023 |
| 3.8 Supporting information | §4, §5 | Mô hình đánh giá và phụ lục |
| 4 Verification | Cột **Cách kiểm chứng** của mọi bảng NFR; cột **Tiêu chí chấp nhận** của mọi bảng function | Mỗi yêu cầu đi kèm cách nghiệm thu — đúng nguyên tắc "verifiable" của 29148 §5.2.5 |

**Ba đặc tính của yêu cầu tốt theo 29148 §5.2 mà tài liệu này tự kiểm**

| Đặc tính | Cách tài liệu này đáp ứng |
| --- | --- |
| *Verifiable* | Mọi NFR có **một con số** và **một cách kiểm chứng**. Mọi function có tiêu chí chấp nhận viết ở dạng kiểm được |
| *Unambiguous* | Thuật ngữ gom vào §1.3; mọi trạng thái liệt kê đủ giá trị ở §3.1.6; hai cột dễ nhầm (`Scope` vs `ConsequenceScope`) được giải thích riêng |
| *Traceable* | §5.1 truy vết function ↔ use case ↔ BR ↔ NFR; mỗi claim neo được vào tiêu chuẩn qua `FR-FWK-03` |

**Chuẩn khác và chỗ chúng được dùng**

| Chuẩn | Dùng ở đâu |
| --- | --- |
| **ISO/IEC 25010:2023** | Phân nhóm 28 NFR ở §3.3 |
| **ISO/IEC/IEEE 42010:2022** | Report 4 — mô tả kiến trúc theo stakeholder và viewpoint |
| **ISO/IEC/IEEE 29119-3:2021** | Report 5 — tài liệu kiểm thử |
| **ISO/IEC 25040:2024** | Quy trình đánh giá chất lượng — là **khung lý thuyết của chính nghiệp vụ TriAssess**, không chỉ của tài liệu |
| **ISO/IEC/IEEE 15939:2017** | Quy trình đo — nền của `MetricDefinitions` (công thức, đơn vị, hướng tốt, nhận định được nuôi) |

### 5.3 Việc còn mở

Chia theo cái nó **chặn**, để biết việc nào phải chốt trước.

#### 5.3.1 Chặn việc cấu hình và seed

| # | Việc | Chặn gì | Trạng thái |
| --- | --- | --- | --- |
| 1 | **Thành phần hội đồng và `ReviewerPolicy` của Council 1.2 và Council 2** — chưa có văn bản nào quy định | Chặn `FR-ACD-04` cho hai mốc mới; không chặn code vì là dữ liệu cấu hình | Đề xuất ở §4.2, **chờ GVHD** |
| 2 | **Mức trần của A1 và A2**: syllabus nói `RetakeDefense2`, hướng dẫn 1.1 nói `Redo`; đang seed `Redo`. Việc phiếu v1.1 thêm Council 2 làm `RetakeDefense2` **có đích thật**, nên lựa chọn này nay có hệ quả nghiệp vụ rõ ràng hơn trước | **Chặn seed khung `SE-COMMITTEE-1.1`** | Chờ GVHD |
| 3 | **Bộ `ScoreComponents` của `SE-DEFENSE-1.2`**: tên, điểm tối đa, trọng số, phạm vi chấm, điểm sàn, và ngưỡng điểm đạt | **Chặn seed khung Council 1.2** → chặn `FR-TRI-13` chạy thật | Chờ GVHD |
| 4 | **Ngưỡng quy đổi số → mức cho TC2** và các metric Industry; **dung sai của B1, B2, C4** | Chặn `FR-FWK-04` publish khung 1.1 | Chờ GVHD |
| 5 | **`CheckKey` cho hai nguồn quy tắc của C1a và C3** (kiểm tag `Report1`…`Report6`, `Slide`, `DemoScript`) — chưa văn bản nào đặt tên khoá | Chặn `FR-FWK-04` publish khung 1.1 | Nhóm đặt tên, **chờ GVHD xác nhận** |
| 6 | **Duyệt bộ 11 + 13 nhận định** của Review 1/2 và **ngưỡng của `R2-05`**; **`[v1.1]`** kèm nhận định đề xuất `R1-12` (repository đã khai) | Chặn seed hai khung Review → chặn cấu hình mốc Review 1 | Chờ GVHD |
| 22 | **`[v1.1]`** **Tag bắt buộc của từng mốc** (§4.2) — đặc biệt Council 1.2 và Council 2 | Chặn seed `RoundRequiredArtifactTypes`; không chặn code | Đề xuất ở §4.2, **chờ GVHD** |

#### 5.3.2 Chặn thiết kế endpoint hoặc luồng

| # | Việc | Chi tiết |
| --- | --- | --- |
| 7 | ~~**Ai gia hạn `Terms.BaselineDeadline`**~~ — **Đã chốt ở v1.1: Program Manager.** Phiếu v1.1 §3.2c giao Admin chỉ phần vận hành kỹ thuật, nên `FR-ACD-01` chuyển sang PM, khớp `UC-03` ngoại lệ 4a | — |
| 8 | **`ReviewerPolicy = AllNew` áp lên vai `Reviewer` hay mọi vai?** Tài liệu này đang theo **chỉ vai Reviewer** (§2.1.3) | Ràng buộc cứng `H7` |
| 9 | **Điểm danh có bắt buộc để đóng lượt ở Review 1/2 không?** `FR-OBS-10` nói có, không phân biệt mốc; tài liệu Review 1–2 nói điểm danh là *"tuỳ chọn"* ở hai mốc đó. **Tài liệu này đang theo `FR-OBS-10`** | Cần chốt: nới điều kiện đóng theo `MilestoneType`, hay sửa câu "(tuỳ chọn)" |
| 10 | **Thay thành viên hội đồng khi lượt đang `InProgress`** — `FR-SCH-13` cố ý không phủ | Hai câu chưa có lời: người mới có thấy ngay bằng chứng Industry không (nếu đã khoá), và quan sát External của người cũ tính ra sao |
| 11 | **Ai xác nhận mục cần xử lý nếu phản biện không còn?** `FR-TRI-12` giao cho `REV`; `FR-SCH-13` chỉ cho thay người khi mọi lượt còn `Scheduled`, nghĩa là **sau buổi thì không thay được** | Hạn `RevisionDueAt` tới mà không ai `Verified` → `FR-TRI-10` tự đặt `Redo` cho cả nhóm và từng sinh viên. Một lỗi vận hành biến thành hậu quả thật. **Đề xuất**: cho `Chair` xác nhận thay, hoặc PM chỉ định người thay, kèm lý do và audit |
| 12 | **`FR-RPT-05` nói bộ dữ liệu nghiên cứu "không có tên hay mã số"**, nhưng id số tuần tự lộ thứ tự và số lượng nhóm | Cần chốt cách ẩn danh id (hash có muối theo lần xuất) rồi sửa tiêu chí chấp nhận cho khớp |
| 23 | **`[v1.1]` Council 2 chưa tự nhất quán.** (a) `FR-TRI-14` nhận hạng mục từ **hai** mốc nguồn (Council 1.1 `RetakeDefense2` và Council 1.2 `RetakeDefense2`), nhưng `SourceRoundId` chỉ trỏ **một** mốc. (b) Council 2 có `OutcomeMode = ScoreMatrix`, trong khi hạng mục chuyển từ 1.1 là **claim có mức trần**, không phải thành phần điểm. (c) `FR-TRI-14` coi `FR-TRI-10 = Failed` là một nguồn chuyển, nhưng `BR-30` đặt `EffectiveOutcome = Redo` cho trường hợp đó — và §4.2 vẽ nhánh này dừng ở `Redo`, không vào Council 2. (d) Chưa nói **kết quả cuối khi trượt Council 2** là gì | **Đề xuất**, giữ đúng phiếu v1.1 (*"Council 2 — criteria of the failed milestone"*; *"defense milestones aggregate each member's scores"*): tiêu chí từng hạng mục đọc từ `MilestoneDecisions.FrameworkId` của quyết định nguồn (đã làm ở §4.1); `SourceRoundId` chỉ còn là mốc nguồn **mặc định** để hiển thị và clone; Council 2 **giữ `ScoreMatrix`** — hạng mục loại `Claim` được kiểm lại như **điều kiện tiên quyết** (đạt hết mới chấm), hạng mục loại `ScoreComponent` được chấm lại theo thành phần của khung nguồn; bỏ `FR-TRI-10 = Failed` khỏi danh sách nguồn chuyển để khớp `BR-30`; trượt Council 2 → `Redo`. **Chờ GVHD** — chặn chi tiết hoá API của `FR-TRI-14` |
| 27 | **`[v1.1]` RQ2 cần đánh giá của từng thành viên hội đồng, nhưng mô hình dữ liệu chỉ có một giá trị External chung.** Phiếu §3.3c đo *"council agreement before and after reveal (Krippendorff's α)"*; `ClaimObservations` có một dòng External cho mỗi nhóm × mốc × nhận định × sinh viên | **Đề xuất**: bảng `CouncilMemberJudgments` (lượt, thành viên, nhận định, sinh viên, `InitialValue`, `Value`, `RowVersion`); mỗi thành viên ghi **của mình** trước khoá; giá trị External của nhận định = giá trị hội đồng thống nhất (bằng nhau thì tự lấy, khác nhau thì `Chair` chốt kèm ghi chú). Cần GVHD chốt **quy tắc hợp nhất**; đổi `FR-OBS-04`, `FR-OBS-10`, thêm 1 bảng (70 → 71). Chưa áp vào database v3.8 |
| 28 | **`[v1.2]` Thời hạn lưu dữ liệu** — audit log, bản xác nhận, dữ liệu nghiên cứu. `FR-USR-05` bắt thông báo nêu *"lưu bao lâu"* nhưng chưa văn bản nào quy định | Chốt cùng nội dung thông báo phiên bản đầu (ví dụ "đến hết kỳ + 1 năm"); sau đó cần job dọn dữ liệu quá hạn. Không chặn code `USR-03` |
| 29 | **`[v1.2]` Xác minh GitHub username là của chính sinh viên** — hiện chỉ tự khai, ADM gỡ khi bị chiếm (`FR-USR-04`) | Làm cùng GitHub App (`FR-EVD-07`): đăng nhập GitHub để xác minh quyền sở hữu, hoặc cảnh báo username không có commit nào trong repository của nhóm |
| 24 | **`[v1.1]` Hạn nhập Report 7.** `FR-OBS-03` (v2.4) khoá OGA khi buổi 1.1 bắt đầu, nhưng Report 7 (Implementation, 32%) chưa chấm ở tuần 14. Tài liệu này đề xuất khoá Report 1–6 tại buổi 1.1 và Report 7 tại buổi 1.2 | Ảnh hưởng `A3`, `S1`, `B5` ở Council 1.2 nếu chúng được tính lại |

#### 5.3.3 Lỗi hành chính của phiếu v1.1 cần xử lý trước khi trình GVHD

Không chặn code, nhưng GVHD sẽ bắt được.

| # | Vấn đề | Chỗ |
| --- | --- | --- |
| 13 | Ô **`Class`** bỏ trống | Header phiếu v1.1 |
| 14 | **Số điện thoại GVHD** bỏ trống | §1 phiếu |
| 15 | Checkbox **`Kinds of person make registers`**: chỉ render một checkbox và đứng cạnh "Lecturer", nhưng người ký là Student Leader | Header phiếu |
| 16 | Dòng cuối **Record of Changes** trống ngày, trống cột A/M/D, trống reference; ô ký của GVHD trống | Record of Changes, khối ký |
| 17 | **`Abbreviation: TriAssess`** — đó là chính tên đề tài, không phải viết tắt | §3.1.3 phiếu |
| 18 | **Mâu thuẫn lockout vs fallback login**: §3.2d (MVP) yêu cầu khoá sau 5 lần sai, nhưng password login nằm ở Extensions. **Tài liệu này giải quyết bằng cách giữ `FR-AUTH-03`…`05` ở `Should`** — đúng nghĩa "Extension" — và `NFR-06` chỉ áp cho đường password. Nên sửa câu trong phiếu cho khớp | §3.2d phiếu |
| 19 | **`Report 2` không do task package nào sản xuất**: bảng mốc ghi input Review 1 gồm "Reports 1–2", nhưng TP1 chỉ output Report 1 và TP2 output SRS + SDD | §3.2b, §3.2g phiếu |
| 20 | **Duration 09/2026–03/2027 (~30 tuần) nhưng TP1–TP6 chỉ phủ tuần 1–15**; Council 2 không có TP nào nhận làm gate | §3.2g phiếu |
| 21 | **Tổng FR**: phiếu nêu "79 Must của 92 FR v2.4 **plus** 6 FR". FR v2.4 đã được xác thực là **đúng 92 FR, 79 Must**, và **không chứa** 6 FR đó. Vậy tổng là **98 / 85 Must** — nên viết rõ con số này trong phiếu thay vì để người đọc tự suy | §3.2b phiếu |
| 25 | **`[v1.1]` "Standards reference register" là sản phẩm bàn giao, nhưng `FR-FWK-03` (neo nhận định vào chuẩn) chỉ là `Should`.** Phiếu §3.2f liệt kê *standards reference register* trong gói cấu hình Fall 2026, và Review 1 nhấn mạnh *"cần làm rõ industry standard"*. Nếu `FR-FWK-03` bị lùi thì sản phẩm bàn giao đó không có | Nên nâng `FR-FWK-03` lên `Must` (tổng thành Must 86 · Should 11) hoặc ghi rõ trong phiếu rằng register là tài liệu, không phải chức năng | §3.2b, §3.2f phiếu |
| 26 | **`[v1.1]` Annex FR của phiếu lệch actor so với chính phiếu.** File `FA26SE121_TRIASSESS_Functional-Requirements_full_VI_v1.1.md` (bản xuất FR v2.4) vẫn ghi `ADM` cho `FR-ACD-01`, `07`, `FR-FWK-01`…`05`, trong khi §3.2c của phiếu giao các việc đó cho Program Manager | Xuất lại annex từ §3.2 của tài liệu này, hoặc ghi chú trong annex | Annex của phiếu |

### 5.4 Change log

| Phiên bản | Ngày | Thay đổi |
| --- | --- | --- |
| **1.2** | 2026-10-21 | **Chi tiết hoá module USR trước khi code** (chốt với nhóm). `FR-USR-01`: "sửa" = trạng thái và role, hồ sơ chỉ đến từ import (`FR-ACD-02`, `06` ghi rõ import lại cập nhật hồ sơ); ADM chỉ cấp `Admin`, `ProgramManager`; luôn còn một Admin hoạt động, kiểm trong transaction; vô hiệu hoá trả các phân công còn hiệu lực. `FR-USR-02` lùi tới module AI. `FR-USR-03`: lọc theo loại + id, bắt buộc khoảng ≤ 31 ngày. `FR-USR-04`: luật tên GitHub, không phân biệt hoa thường, không khoá sau niêm phong, ADM gỡ username bị chiếm kèm lý do. `FR-USR-05`: soạn bằng 5 trường, phiên bản tự tăng, thời điểm hiệu lực, lưu mọi phiên bản. `FR-USR-06`: PM xem phần xung đột; làm sau ACD và SCH. Schema: thêm `PrivacyNoticeVersions` (**70 bảng**), bỏ `Users.RowVersion`; checklist **45**. Việc còn mở #28, #29. Không đổi số function, độ ưu tiên, BR, NFR |
| **1.1** | 2026-10-21 | **Rà lại toàn bộ theo phiếu v1.1 và biên bản Review 1.** (1) **Actor**: cấu hình nghiệp vụ `FR-ACD-01`, `07`, `FR-FWK-01`…`05` chuyển `ADM → PM`; `SCR-15`, `17`, `18`, `19` chuyển sang khu vực PM; bảng role §2.1.2 nêu rõ ai vận hành hệ thống; chốt việc còn mở #7. (2) **Use case**: System Scheduler, Analytics Engine, AI Assessment Service **không còn là actor** (phiếu §3.2c); `UC-D16`, `UC-D22` ngưng dùng; `UC-D03`, `D06`, `D31` đổi tên và nội dung; 29 ellipse đang dùng; 90/98 function trong ellipse. (3) **Tiêu chí chấp nhận** thêm cho các cam kết của phiếu: tài liệu bắt buộc và thứ tự của mốc (`ACD-04`, `09`), xếp lịch không phụ thuộc nộp bài và niêm phong thiếu (`SCH-05`, `EVD-04`, `05`), mốc `SecondDefense` không có khung riêng (`ACD-08`, §4.1), hạn nhập Report 7 (`OBS-03`), mốc khoá sổ use case (`REG-06`). (4) **Giải thích thêm** trụ Industry dựa trên chuẩn nào (§1.2) và đầu vào/đầu ra của Analytics Engine (§3.2.10). (5) **Nhận định đề xuất** `R1-12` và tag bắt buộc theo mốc (§4.2, §4.3.1). (6) **Delta schema** thêm `RoundRequiredArtifactTypes`, `Submissions.IsIncomplete`, `Terms.AiEnabled`, `RowVersion` cho ba bảng, trạng thái job cho `GeneratedReports`; tổng **69 bảng**, checklist **42** quy tắc; database design **v3.8** đã được viết. (7) ERD conceptual: sửa bản số `MILESTONE`–`ASSESSMENT_FRAMEWORK`, thêm `REQUIRED_DOCUMENT`. (8) Việc còn mở thêm #22–#27. (9) **Đối chiếu từng mục của phiếu v1.1**: tên đề tài EN/VI nguyên văn (§1.1); tám vấn đề của phiếu → chỗ đáp ứng (§1.2); phạm vi viết lại theo đúng năm *Key Features*; bảng **MVP / Extensions** gán mọi function `Should` vào một Extension; sản phẩm bàn giao; ràng buộc công nghệ (§2.5); **quy trình chung của mọi mốc** (§4.1.1); bảng mốc kèm ánh xạ *tiêu chí phiếu → nhận định* (§4.2); **kết quả mốc trước nuôi mốc sau** (§4.2.1); dữ liệu cho RQ2 (§4.6); function → TP1–TP6 (§5.1.5). (10) `Scheduling → Submission` chuyển khi **công bố lịch** (`FR-SCH-10`), không khi áp dụng lần chạy. (11) Đồng ý tham gia nghiên cứu (`FR-USR-05`) và điều kiện của bộ dữ liệu nghiên cứu (`FR-RPT-05`); checklist **43**. (12) "Insufficient evidence" được định nghĩa trong TRI-2. (13) `NFR-11`, `NFR-16` nâng lên `Must` vì phiếu §3.2d nêu ngưỡng của chúng như cam kết. Không đổi số function (98), độ ưu tiên function, BR, hay số NFR (28). |
| **1.0** | 2026-10-19 | Phiên bản đầu, dựng trên phiếu đăng ký **v1.1**. Hợp nhất FR v2.4 (92 function), NFR v2.2 (28 NFR), Business Rules v2.2 (42 BR), Actors v2.2, Use Cases v2.2, Database Design v3.7 và hai tài liệu khung đánh giá. **Thêm mới so với bộ tài liệu cũ:** mô hình **5 mốc** với cột `OutcomeMode` (§4.1); **6 function** `FR-USR-06`, `FR-ACD-09`, `FR-FWK-07`, `FR-OBS-11`, `FR-TRI-13`, `FR-TRI-14` (§3.2, §3.2.13); **delta schema** 9 cột + 6 bảng + 9 quy tắc *(app)* (§3.2.14); danh sách **màn hình và Screen Authorization** (§3.1.1–3.1.3); **Conceptual ERD** 5 cụm kèm Entities Description (§3.1.5); mapping **ISO/IEC/IEEE 29148:2018** (§5.2); **quyền nền của role `Lecturer`** (§2.1.2) — chỗ FR v2.4 để trống. |

### 5.5 Việc kéo theo cho các tài liệu khác

Tài liệu này **không** sửa các file nguồn. Dưới đây là đúng phần cần cập nhật theo sau.

| Tài liệu | Cần làm gì |
| --- | --- |
| `triassess-database-design` | ✅ **Đã làm**: `triassess-database-design-v3.8.md` — 70 bảng, delta §3.2.14, checklist **45** quy tắc, phần AUTH đối chiếu với migration đã chạy |
| `triassess-erd` | **v2.3 → v2.4**: sinh lại mức logical và physical từ v3.8; mức conceptual lấy theo §3.1.5 của tài liệu này |
| `triassess-business-rules` | **v2.2 → v2.3**: checklist §10 từ 32 lên **43** dòng; không BR mới, nhưng `BR-31`, `BR-32`, `BR-35` cần thêm câu về mốc `ScoreMatrix` |
| `triassess-actors` | **v2.2 → v2.3**: thêm quyền nền của `Lecturer`; thêm vai ở Council 1.2 và Council 2; **chuyển cấu hình nghiệp vụ từ Admin sang Program Manager**; bỏ ba system actor; bảng Screen Authorization lấy theo §3.1.3 |
| Code đã hiện thực (AUTH, `FR-USR-05`) | ✅ **Đã làm** (2026-10-21): `researchConsent` ở `POST /privacy-notice/acknowledge` và trong trạng thái notice, endpoint `PUT /me/research-consent`, migration `PrivacyNoticeResearchConsent`. Bản 1.2 bỏ `Users.RowVersion` (§3.2.14) |
| `triassess-use-cases` | **v2.2 → v2.3**: vẽ lại diagram theo §2.1.5 (không system actor); `D16`, `D22` ngưng; cập nhật D02, D03, D04, D06, D18, D20, D21, D24, D27, D31; **29 ellipse**; UC-04 và UC-08 mô tả niêm phong và theo dõi như bước hệ thống |
| `triassess-functional-requirements` | **v2.4 → v2.5**: annex của phiếu (`FA26SE121_TRIASSESS_Functional-Requirements_full_VI_v1.1.md`) đang là bản xuất FR v2.4 — xuất lại từ §3.2 để annex khớp actor và tiêu chí `[v1.1]` (§5.3 #26) |
| Khung đánh giá | Viết `triassess-defense-1-2.md` cho bộ `ScoreComponents` sau khi GVHD chốt việc còn mở #3 |
| Phiếu đăng ký v1.1 | Xử lý các mục 13–21, 25, 26 ở §5.3.3 trước khi trình GVHD |
