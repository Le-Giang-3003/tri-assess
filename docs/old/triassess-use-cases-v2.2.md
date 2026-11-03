# TriAssess — Use case

| | |
| --- | --- |
| Mã đề tài | FA26SE121 |
| Tài liệu | 5/7 — Use Case Model & Specifications |
| Phiên bản | 2.2 · 2026-10-04 |
| Phạm vi | **31 use case** mức user-goal · **8 use case specification** |
| Mức chi tiết | User-goal level (Cockburn, *Writing Effective Use Cases*, 2001) |

> Tên use case, tên actor và cột Description viết **bằng tiếng Anh** để dán thẳng vào Report 3 §2.2. Phần giải thích viết tiếng Việt.

> **Về phiên bản 2.2.** Bộ tài liệu đánh số đi từ 6 lên **7 file** khi `triassess-review-1-2.md`
> ra đời (2026-10-02). Dòng `Tài liệu` ở header đổi `5/6` → `5/7`. Vẫn **31 ellipse**, vẫn 8 use
> case specification — không use case nào đổi. Các mục lịch sử cũ nói "bộ tài liệu 6 file"
> **giữ nguyên** — chúng mô tả đúng trạng thái lúc đó.

> **Về phiên bản 2.1.** Vẫn **31 ellipse** — bốn FR mới của `triassess-functional-requirements.md` v2.1
> (`FR-ACD-08`, `FR-SCH-12`, `FR-SCH-13`, `FR-OBS-10`) nằm gọn trong use case đã có. Thay đổi đáng kể
> nhất: **primary actor của `UC-D24` đổi thành Council Member (Chair ở Hội đồng 1.1)** để dùng được cho
> cả ba mốc. Chỗ nào đổi được đánh dấu **`[v2.1]`** — tất cả là **đề xuất của nhóm, chờ GVHD duyệt**.

---

## 0. Hai hệ đánh số — đừng lẫn

| Hệ | Ở đâu | Dùng để |
| --- | --- | --- |
| `UC-D01`…`UC-D31` | **§3 file này** | Vẽ use case diagram, điền Report 3 §2.2 |
| `UC-01`…`UC-08` | **§8 file này** | Luồng chi tiết của 8 ca phức tạp nhất |

Chữ `D` trong `UC-D01` là **diagram**. Trong slide bảo vệ, gọi `UC-D…` là *use case*, gọi `UC-01…08` là *use case specification*.

---

## 1. Năm quy tắc gộp — câu trả lời khi hội đồng hỏi

Hội đồng sẽ hỏi *"sao chỗ này gộp mà chỗ kia tách"*. Năm quy tắc dưới đây là câu trả lời, và **phải áp dụng nhất quán** — áp dụng lệch chính là chỗ dễ bị bắt lỗi nhất.

| # | Quy tắc | Ví dụ |
| --- | --- | --- |
| **R1** | Một use case = một mục tiêu mà **một actor hoàn thành trong một lần làm việc** và tạo ra kết quả có giá trị | `UC-D21 Run AI checks` gồm cả kích hoạt lẫn xác nhận/bác bỏ finding — một mục tiêu |
| **R2** | Tạo/sửa/xoá/xem trên **cùng nhóm dữ liệu, cùng actor** → gộp thành "Manage X" | `FR-FWK-01`…`05` → `UC-D04 Manage assessment frameworks` |
| **R3** | **Bước tính toán nội bộ không phải use case** — nó nằm trong use case kích hoạt nó | Thuật toán TRI-2 (`FR-TRI-02`) nằm trong `UC-D24` và `UC-D26` |
| **R4** | Tách khi **actor khác mục tiêu khác**, hoặc khi **thời điểm kích hoạt khác** (người làm vs job hệ thống) | Leader `UC-D15 Manage team evidence` tách khỏi System `UC-D16 Seal submissions` |
| **R5** | Mỗi `UC-01`…`UC-08` phải ánh xạ được sang **ít nhất một ellipse** | Xem cột "Spec" ở §3 |

### 1.1 Tại sao không phải 92 ellipse

Một ellipse cho mỗi FR là lỗi **có tên trong ngành**: *functional decomposition disguised as use cases*. Nó biến sơ đồ use case thành danh sách chức năng vẽ lại bằng hình oval. Hệ cỡ TriAssess (92 FR, 62 bảng) ra **20–35 use case** ở mức user-goal là bình thường.

Bảy FR sau **không phải use case theo bất kỳ định nghĩa nào** và cố ý không vẽ, hoặc đưa vào bên trong một use case khác:

| FR | Lý do |
| --- | --- |
| `FR-AUTH-02` (xoay token) | Cơ chế kỹ thuật; không ai đặt mục tiêu "tôi muốn refresh token" |
| `FR-FWK-06` (seed framework) | Chạy bằng database seeder lúc deploy; không có actor tương tác |
| `FR-RPT-04` (thông báo) | Chức năng xuyên suốt; thể hiện bằng secondary actor Email Service |
| `FR-TRI-01` (dẫn xuất observation) | R3 — nằm trong `UC-D16` |
| `FR-TRI-02` (thuật toán TRI-2) | R3 — nằm trong `UC-D24`, `UC-D26` |
| `FR-TRI-05` (tính kết luận gợi ý) | R3 — nằm trong `UC-D27` |
| `FR-OBS-09` (tính điều kiện cá nhân) | R3 — nằm trong `UC-D17` |

**89/92 FR nằm trong một ellipse cụ thể.**

**`[v2.1]` Bốn FR mới không sinh ellipse mới.** `FR-ACD-08` (chuyển trạng thái mốc) là một phần của `UC-D06 Configure milestones` theo **R2** — cùng actor, cùng nhóm dữ liệu `AssessmentRounds`. `FR-SCH-12` (huỷ / xếp lại một lượt) và `FR-SCH-13` (thay thành viên hội đồng) vào `UC-D10 Adjust schedule manually` theo **R2** — cùng PM, cùng bộ kiểm tra ràng buộc, cùng mục tiêu "sửa lịch đã áp dụng". `FR-OBS-10` (mở, khoá, đóng lượt) chính là nội dung `UC-D24`, trước đây chỉ có `FR-OBS-04` làm neo.

---

## 2. Mô hình actor

Chi tiết: `triassess-actors.md`. Tóm tắt để vẽ sơ đồ:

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
    └── Student Leader

System actors:     System Scheduler · Analytics Engine · AI Assessment Service
Secondary actors:  Google OAuth · GitHub API · SonarQube · LLM Provider · Email Service
```

Bốn lưu ý khi vẽ (lý do đầy đủ ở `triassess-actors.md` §4.2): ghi chú trên sơ đồ rằng **Supervisor, Reviewer, Chair, Secretary là phân công** · **không vẽ PM kế thừa Lecturer** · Analytics Engine và AI Assessment Service **vẽ thành actor** · actor không phải người dùng **hình chữ nhật `«actor»`**.

---

## 3. Danh sách 31 use case

### 3.1 Access & administration

| ID | Use case | Primary actor | Secondary | FR | Spec | Description (English) |
| --- | --- | --- | --- | --- | --- | --- |
| UC-D01 | Sign in and manage account | User | Google OAuth, Email Service | `AUTH-01`, `03`…`06`; `USR-04`; `USR-05` (acknowledge) | — | Users sign in with Google or a fallback password, acknowledge the data-processing notice, reset or change their password, maintain their GitHub username (students), and sign out. |
| UC-D02 | Manage users and roles | Administrator | — | `USR-01`, `03` | — | Edit or deactivate imported users, grant or revoke account roles, and search the audit log. Users are never created manually. |
| UC-D03 | Configure terms and system settings | Administrator | — | `ACD-01`, `07`; `USR-02`, `05` (edit); `AI-05`; `EVD-06`; `SCH-01` | — | Manage terms and baseline deadlines, OGA components, document tags, slot templates, system settings, the per-term AI switch and the data-processing notice. |
| UC-D04 | Manage assessment frameworks | Administrator | — | `FWK-01`…`05` | — | Create versioned frameworks of claims with sources, thresholds, tolerances, ceilings and standard references, then publish them. |

`UC-D02` **không có "Create user"** — tài khoản chỉ sinh ra từ import (`BR-06`, `BR-20`).

`UC-D04` là nơi hiện thực `NFR-21`: đổi ngưỡng, mức trần, nhận định **không cần deploy**. Khung đã `Published` là bất biến (`BR-21`) — kỳ mới thì tạo version mới, không sửa.

### 3.2 Academic setup & scheduling

| ID | Use case | Primary actor | Secondary | FR | Spec | Description (English) |
| --- | --- | --- | --- | --- | --- | --- |
| UC-D05 | Import lecturers and teams | Program Manager; Administrator (lecturers only) | — | `ACD-02`, `03`, `06` | — | Import the lecturer list and the term's team list from Excel, and create or edit teams manually. |
| UC-D06 | Configure milestones | Program Manager | — | `ACD-04`, **`08`** | — | Create Review 1, Review 2 and Committee 1.1 milestones with their framework, council roles, deadlines, reviewer policy and slot rules, and move each milestone through its lifecycle. |
| UC-D07 | Manage rooms | Program Manager | — | `SCH-08` | — | Add, edit and deactivate the rooms available for review sessions. |
| UC-D08 | Register availability | Lecturer, Student Leader | — | `SCH-03`, `04` | **UC-01** | Lecturers register any number of available slots; the leader registers exactly the required number of team slots before the deadline. |
| UC-D09 | Generate and apply schedule | Program Manager | Email Service | `SCH-02`, `05`, `06`, `09`, `10` | **UC-02** | Generate slots, run two-phase scheduling (councils, then rooms), compare runs, apply one and publish the schedule. |
| UC-D10 | Adjust schedule manually | Program Manager | Email Service | `SCH-07`, **`12`**, **`13`** | UC-02 (3a) | Create councils and assign teams manually, adjust an applied schedule, cancel or reschedule a single review session, and replace a council member — all through the same constraint validator. |
| UC-D11 | View own schedule | Lecturer, Student Member | — | `SCH-11` | — | View one's sessions with role, time, room and council. |

**`UC-D07` là chỗ dễ bị bắt lỗi nhất về tính nhất quán.** Quản lý danh mục phòng là **bảo trì dữ liệu tham chiếu làm trước**, không phải một phần của việc sinh lịch trong một lần làm việc — nhét nó vào `UC-D09` là vi phạm R1. Nó cùng loại với `FR-SCH-01` (slot template) đang nằm ở `UC-D03`, nhưng **không gộp vào `UC-D03` được vì khác actor**. `BR-16` còn cho phép thêm phòng **sau khi đã xếp lịch**, nên nó độc lập về thời gian.

`UC-D10` vẫn nối trực tiếp với PM dù có `«extend»` với `UC-D09`: giai đoạn 1 chỉ có xếp lịch thủ công, nên nó **dùng độc lập được**, không chỉ là nhánh ngoại lệ.

**`[v2.1]` `UC-D10` nay gom cả ba thao tác sửa lịch**: xếp thủ công (`FR-SCH-07`), huỷ hoặc xếp lại một lượt (`FR-SCH-12`), thay một thành viên hội đồng (`FR-SCH-13`). Gộp theo **R2** chứ không tách, vì cùng actor, cùng mục tiêu "sửa lịch đã áp dụng" và **cùng một bộ kiểm tra ràng buộc** — tách ra sẽ có ba ellipse cùng gọi một validator, đúng kiểu phân rã chức năng mà §1.1 cảnh báo. Secondary actor Email Service được thêm vì cả `FR-SCH-12` và `FR-SCH-13` đều thông báo cho nhóm và hội đồng (`FR-RPT-04`).

### 3.3 Scope & team declarations

| ID | Use case | Primary actor | Secondary | FR | Spec | Description (English) |
| --- | --- | --- | --- | --- | --- | --- |
| UC-D12 | Prepare and submit registration version | Student Leader | — | `REG-02`, `03` | **UC-03** | Create a new registration version, edit features, write the Record of Changes linked to Review 1 action items, and submit it. |
| UC-D13 | Review registration versions and baseline | Supervisor; Program Manager (v1.0 only) | — | `REG-01`, `04`, `05` | **UC-03** | Upload v1.0, approve or return submitted versions, and mark one approved version as the baseline before the deadline. |
| UC-D14 | Maintain team declarations | Student Leader; Supervisor and Reviewer (changes after freeze) | — | `ACD-05`; `REG-06`, `08`, `09`; `OBS-02` | — | Maintain the team description, use case register, demo workflows and contribution table. Workflow changes after freezing need a supervisor or reviewer note. |

`UC-D12` và `UC-D13` tách theo **R4**: Leader soạn và gửi, Supervisor duyệt và chốt baseline.

**Ý nghĩa nghiệp vụ của baseline.** Hội đồng 1.1 cần **một bản phạm vi gốc cố định** để đối chiếu. Không có nó, nhóm có thể âm thầm thu hẹp phạm vi rồi tuyên bố "hoàn thành 100%". Sau baseline, mọi sai lệch giải trình **qua phản hồi mục cần xử lý, không qua phiên bản mới** (`BR-25`).

### 3.4 Evidence

| ID | Use case | Primary actor | Secondary | FR | Spec | Description (English) |
| --- | --- | --- | --- | --- | --- | --- |
| UC-D15 | Manage team evidence | Student Leader | GitHub API | `EVD-01`, `04`, `07`, `08` | **UC-04** | Register the GitHub repository, upload tagged documents, finalize the submission, and unfinalize it before LockAt if needed. |
| UC-D16 | Seal submissions | System Scheduler | GitHub API | `EVD-05`; `OBS-08`; `TRI-01` | **UC-04** | At LockAt, seal every scheduled submission, capture the HEAD commit, trigger the analytics snapshot and generate the evidence dossier. |

Tách theo **R4**: người làm vs job hệ thống. Đây là chỗ **tranh chấp đồng thời nguy hiểm nhất hệ thống** — leader upload hoặc unfinalize đúng lúc job niêm phong chạy. Giải pháp: `UPDLOCK` trên dòng `Submissions` ở **cả ba đường đi**.

Tách bạch **Finalize khoá tài liệu / Sealing chụp commit** là chủ ý (`BR-18`). Nếu chụp commit lúc Finalize, nhóm finalize sớm rồi commit tiếp cả đêm — minh chứng code và bản demo lệch nhau.

### 3.5 Internal pillar & monitoring

| ID | Use case | Primary actor | Secondary | FR | Spec | Description (English) |
| --- | --- | --- | --- | --- | --- | --- |
| UC-D17 | Record Internal assessment | Supervisor | — | `REG-07`; `OBS-01`, `03` (`OBS-09` inside) | — | Confirm use case statuses and the contribution table, record Internal judgments and meeting attendance, and enter OGA scores. |
| UC-D18 | Monitor supervised teams | Supervisor | — | `REG-10`; `EVD-02`, `03`; `ANL-03`; `TRI-03` | — | View traceability, documents including drafts, analytics dashboards, early warnings and the triangulation matrix of supervised teams. |
| UC-D19 | View team progress | Student Member | — | `REG-10`; `EVD-02`, `03`; `ANL-03` | — | View the team's registration versions, use cases, workflows, contribution table, documents, traceability matrix and analytics dashboards. |
| UC-D20 | Monitor progress and export reports | Program Manager | — | `RPT-01`, `02`, `05`; `ANL-03`; `TRI-03` | — | Track milestone progress, view analytics and triangulation results, export the milestone summary and the anonymized research dataset. |

`UC-D17` là **toàn bộ trụ Internal**. `BR-40`: quan sát Internal **chỉ đọc ngay khi bộ minh chứng bị niêm phong** — GVHD không được chỉnh trụ của mình sau khi tồn tại bằng chứng công cụ.

`UC-D19` và `UC-D28` tách nhau **có chủ ý**: xem tiến độ **lúc nào cũng được**, xem kết quả **chỉ sau khi `Published`** (`BR-23`).

`FR-RPT-05` (bộ dữ liệu nghiên cứu ẩn danh) trong `UC-D20` phục vụ phần nghiên cứu của capstone — **đừng cắt khi thiếu thời gian**.

### 3.6 Industry pillar

| ID | Use case | Primary actor | Secondary | FR | Spec | Description (English) |
| --- | --- | --- | --- | --- | --- | --- |
| UC-D21 | Run AI checks | Supervisor, Council Member | AI Assessment Service, LLM Provider | `AI-01`…`04` | **UC-06** | Trigger AI checks on a sealed submission, then — once that team's judgments are locked — view AI results with rationale and evidence and confirm or dismiss findings. |
| UC-D22 | Collect repository analytics | Analytics Engine | GitHub API, SonarQube | `ANL-01`, `02`, `04` | — | Synchronize commits and pull requests, snapshot quality metrics at sealing, and send early warnings before each milestone. |

AI chỉ sinh **bằng chứng**, không bao giờ quyết định (`BR-08`), không bao giờ chấm cá nhân (`BR-22`), chỉ chạy **theo yêu cầu** và chỉ trên submission đã `Sealed` (`BR-14`).

`FR-AI-05` (bật/tắt AI theo kỳ) nằm ở `UC-D03` chứ không tách riêng: đó là một **system setting do Administrator đổi**, đúng R2. Hệ quả nghiệp vụ của nó lớn (`BR-34`), nhưng **hệ quả lớn không phải tiêu chí chia use case** — tiêu chí là actor + mục tiêu + một lần làm việc.

Analytics là **tất định, không có AI**. Supervisor xem dashboard suốt kỳ là **có chủ ý** (formative), khác với bằng chứng Industry tại phiên họp bị che theo `BR-31`.

**`[v2.1]` Thành viên hội đồng kích hoạt được AI trước buổi, nhưng không đọc được kết quả.** `FR-AI-01` cho phép bấm chạy bất cứ lúc nào sau khi niêm phong — họ chỉ thấy trạng thái run. `AiClaimResults`, `AiFindings` và dashboard Analytics của nhóm mình chấm chỉ mở sau `ReviewSessions.JudgmentLockedAt` (`FR-AI-04`, `FR-ANL-03`). GVHD không bị giới hạn này vì trụ Internal của họ đã khoá lúc niêm phong (`BR-40`). Bản 2.0 cho hội đồng xem cả hai thứ trước buổi — **mâu thuẫn trực tiếp với `BR-31`**, và đó là lý do bản 2.1 sửa.

### 3.7 Council session

| ID | Use case | Primary actor | Secondary | FR | Spec | Description (English) |
| --- | --- | --- | --- | --- | --- | --- |
| UC-D23 | Review evidence dossier | Council Member | — | `EVD-02`, `03` (sealed only); `OBS-08`; `REG-10` | — | Before the session, review sealed documents and the evidence dossier; Industry evidence stays hidden until judgments are locked. |
| UC-D24 | Conduct council session | Council Member (Chair at Committee 1.1) | — | `OBS-10`; `TRI-02` | **UC-05** | Open the session, lock the council's initial judgments to reveal Industry evidence, and close the session. |
| UC-D25 | Record council observations | Council Member (Reviewer and Secretary for demo, defects, attendance) | — | `OBS-04`…`07` | **UC-05** | Record External judgments, workflow and use case demo results, the transaction check of three random use cases, defects and attendance. |
| UC-D26 | Resolve claim conflicts | Council Member | — | `TRI-03`, `04` | **UC-05** | Review the triangulation matrix and resolve conflicting claims by setting a final value with a note. |

`UC-D23` → `UC-D26` hợp thành `UC-05` — màn hình quan trọng nhất, phải chạy trọn trong **45 phút không rời trang** (`NFR-16`).

`BR-40` và `BR-31` là **hai khoá ngược chiều, cùng mục đích**: không ai được chỉnh trụ của mình sau khi nhìn thấy trụ khác. Supervisor bị khoá tại lúc niêm phong, hội đồng bị khoá tại `ReviewSessions.JudgmentLockedAt`.

Tên use case để là "Conduct **council** session" (không phải "Committee 1.1 session") vì nó phải dùng được cho **cả ba mốc**.

**`[v2.1]` Primary actor đổi từ `Chair` sang `Council Member (Chair at Committee 1.1)`.** Đây là chỗ sửa theo việc còn mở số 2 ở `triassess-actors.md` §8, nay đã đóng bằng `FR-OBS-10`: Review 1 và Review 2 **không có Chủ tịch**, nên nếu actor là `Chair` thì hai mốc đó không ai mở được lượt. Luật mới: ở Hội đồng 1.1 **chỉ Chủ tịch** mở, khoá và đóng; ở Review 1/2 **bất kỳ thành viên hội đồng nào**, và hành động được quy cho người đó. Trên sơ đồ, đường nối chuyển từ `Chair` lên `Council Member`; `Chair` vẫn kế thừa nó.

### 3.8 Decision & follow-up

| ID | Use case | Primary actor | Secondary | FR | Spec | Description (English) |
| --- | --- | --- | --- | --- | --- | --- |
| UC-D27 | Decide and publish outcome | Council Member | Email Service | `TRI-05`…`09`; `REG-09` (freeze) | **UC-07** | Draft the decision from the suggested outcome with action items, collect every member's approval, and publish it within 48 hours. |
| UC-D28 | View published results | Student Member | — | `RPT-03` | UC-07 (post) | View the published decision, claim results, action items and one's own outcome, only after publication. |
| UC-D29 | Respond to action items | Student Leader | — | `TRI-11` | **UC-08** | Respond to each action item with evidence before its due date. |
| UC-D30 | Verify action item responses | Reviewer; Supervisor (Review 1/2 only) | — | `TRI-12` | **UC-08** | Verify or reject the team's responses; rejection requires a note. |
| UC-D31 | Run revision follow-up | System Scheduler | Email Service | `TRI-10` | **UC-08** | At the revision due date, mark the follow-up Completed or Failed and set Redo for the team and every student when it fails. |

**Ba luật trong `UC-D27` mà nhóm hay hiểu sai:**

1. **Không có điểm trung bình.** Không bao giờ cộng gộp ba trụ thành một con số. Kết quả của nhận định là *trạng thái đồng thuận* + *phán định*.
2. **External thắng khi các nguồn đồng thuận** (`BR-33`) — hội đồng là người quan sát trực tiếp.
3. **Không khoan hồng** (`BR-28`): hội đồng chọn kết luận bằng hoặc xấu hơn gợi ý, **không bao giờ tốt hơn**. Luật này **phải ở backend** — chặn ở UI là lỗi.

`BR-27`: Review 1/2 **không có kết luận**, chỉ có biên bản và mục cần xử lý.

---

## 4. Actor → use case

Actor con kế thừa đường nối của actor cha — **chỉ vẽ đường nối cho cột "Nối trực tiếp"**.

**`[v2.1]`** `D24` chuyển từ `Chair` lên `Council Member` (lý do ở §3.7), nên `Chair` không còn đường nối riêng. Ghi chú trên sơ đồ: *"Ở Hội đồng 1.1, chỉ Chủ tịch thực hiện UC-D24."* `D10` có thêm secondary actor Email Service.

| Actor | Nối trực tiếp | Kế thừa từ |
| --- | --- | --- |
| User | D01 | — |
| Administrator | D02, D03, D04, D05 *(lecturers only)* | User |
| Program Manager | D05, D06, D07, D09, D10, D13 *(v1.0 only)*, D20 | User |
| Lecturer | D08, D11 | User |
| Supervisor | D13, D14 *(after freeze)*, D17, D18, D21, D30 *(Review 1/2)* | Lecturer |
| Council Member | D21, D23, D24, D25, D26, D27 | Lecturer |
| Reviewer | D14 *(after freeze)*, D30 | Council Member |
| Chair | — *(D24 inherited; only the Chair may run it at Committee 1.1)* | Council Member |
| Secretary | — *(vai riêng nằm trong D25)* | Council Member |
| Student Member | D11, D19, D28 | User |
| Student Leader | D08, D12, D14, D15, D29 | Student Member |
| System Scheduler | D16, D31 | — |
| Analytics Engine | D22 | — |
| AI Assessment Service | D21 | — |
| Google OAuth | D01 | — |
| GitHub API | D15, D16, D22 | — |
| SonarQube | D22 | — |
| LLM Provider | D21 | — |
| Email Service | D01, D09, **D10**, D27, D31 | — |

---

## 5. Quan hệ include và extend

Ở mức user-goal chỉ giữ quan hệ **có ý nghĩa nghiệp vụ**, không vẽ quan hệ kỹ thuật.

| Quan hệ | Điều kiện / lý do |
| --- | --- |
| `UC-D24` **«include»** `UC-D25` | Phiên họp luôn gồm ghi nhận của hội đồng |
| `UC-D24` **«include»** `UC-D26` | Sau khi khoá và hiện minh chứng, hội đồng xử lý xung đột |
| `UC-D21` **«extend»** `UC-D24` | Điều kiện: AI chưa được chạy trước buổi |
| `UC-D10` **«extend»** `UC-D09` | Điều kiện: lần chạy bị `Infeasible`. D10 vẫn nối trực tiếp với PM vì dùng độc lập được |

### 5.1 Hai thứ KHÔNG vẽ

- **Không `«include» Sign in`** vào bất kỳ use case nào. Đăng nhập là **tiền điều kiện**, không phải một phần của use case. Lỗi kinh điển, vẽ vào là bị bắt ngay.
- **`UC-D16` → `UC-D22`** (niêm phong kích hoạt snapshot) và **`UC-D23` → `UC-D24`** (xem dossier trước buổi) là **thứ tự thời gian, không phải include**. Muốn thể hiện thì dùng note.

Hướng dẫn v1.3 §09 cũng nhắc: *"Không vẽ mũi tên trình tự thời gian giữa các use case; sơ đồ use case không mô tả thứ tự thực hiện."*

### 5.2 Ký hiệu đúng chuẩn UML 2.5.1

| Thành phần | Ký hiệu bắt buộc |
| --- | --- |
| Actor là người | Hình người que |
| Actor **không phải người** | **Hình chữ nhật với stereotype `«actor»`** |
| Use case | Hình elip, tên theo **động từ + bổ ngữ**, **không** đặt tên theo màn hình |
| System boundary | Hình chữ nhật bao quanh, ghi tên hệ thống |
| Quan hệ actor – use case | **Association: đường liền, không mũi tên** |
| `«include»` | Mũi tên nét đứt **từ use case cơ sở → use case được gộp** |
| `«extend»` | Mũi tên nét đứt **từ use case mở rộng → use case cơ sở** |
| Generalization | Đường liền, **đầu tam giác rỗng** |

---

## 6. Trạng thái dùng trong các luồng

Giá trị `Status` trong database **trùng đúng** tên trạng thái trong state machine — đây cũng là tên phải vẽ trong state machine diagram của Report 4. **`[v2.1]`** Mỗi chuyển trạng thái phải có **một FR làm chủ**; cột dưới ghi FR đó ở những bảng mà v2.1 vừa lấp chỗ trống.

| Bảng | Giá trị |
| --- | --- |
| `Submissions` | `Draft` · `Finalized` · `Sealed` |
| `ReviewSessions` | `Scheduled` · `InProgress` · `Completed` · `Cancelled` — mở/khoá/đóng do `FR-OBS-10`, huỷ do `FR-SCH-12` **`[v2.1]`** |
| `RegistrationFormVersions` | `Draft` · `Submitted` · `Approved` · `Baseline` |
| `MilestoneDecisions` | `Draft` · `PendingApproval` · `Approved` · `Published` |
| `ClaimResults` | `Pending` · `SingleSource` · `Consistent` · `Conflict` · `Resolved` |
| `ClaimObservations` | `Declared` · `Confirmed` · `Recorded` · `Unavailable` |
| `AiAssessmentRuns` | `Queued` · `Running` · `Succeeded` · `Failed` |
| `AiFindings` | `Open` · `Confirmed` · `Dismissed` |
| `ActionItems` | `Open` · `Submitted` · `Verified` · `Rejected` |
| `AssessmentFrameworks` | `Draft` · `Published` · `Archived` |
| `AssessmentRounds` | `Draft` · `SlotRegistration` · `Scheduling` · `Submission` · `Reviewing` · `Closed` — chuyển trạng thái do `FR-ACD-08` **`[v2.1]`** |
| `UseCases.TeamStatus` | `NotStarted` · `InProgress` · `Completed` · `Dropped` |
| `MilestoneDecisions.FollowUpResult` | `Completed` · `Failed` |
| Kết luận (3 cột) | `Pass` · `PassWithRevisions` · `RetakeDefense2` · `Redo` |

---

## 7. Truy vết FR → use case

| Module | FR → Use case |
| --- | --- |
| **AUTH** | `01` → D01 · `02` → *không vẽ* · `03`…`06` → D01 |
| **USR** | `01` → D02 · `02` → D03 · `03` → D02 · `04` → D01 · `05` → D01 (acknowledge), D03 (edit) |
| **ACD** | `01` → D03 · `02`, `03` → D05 · `04` → D06 · `05` → D14 · `06` → D05 · `07` → D03 · **`08` → D06** |
| **REG** | `01` → D13 · `02`, `03` → D12 · `04`, `05` → D13 · `06` → D14 · `07` → D17 · `08`, `09` → D14 · `10` → D18, D19, D23 |
| **FWK** | `01`…`05` → D04 · `06` → *không vẽ* |
| **SCH** | `01` → D03 · `02` → D09 · `03`, `04` → D08 · `05`, `06` → D09 · `07` → D10 · `08` → **D07** · `09`, `10` → D09 · `11` → D11 · **`12`, `13` → D10** |
| **EVD** | `01` → D15 · `02`, `03` → D18, D19, D23 · `04` → D15 · `05` → D16 · `06` → D03 · `07`, `08` → D15 |
| **OBS** | `01` → D17 · `02` → D14 · `03` → D17 · `04` → D25 · `05`…`07` → D25 · `08` → D16 (sinh), D23 (xem) · `09` → D17 *(bên trong)* · **`10` → D24** |
| **AI** | `01`…`04` → D21 · `05` → D03 |
| **ANL** | `01`, `02` → D22 · `03` → D18, D19, D20 · `04` → D22 |
| **TRI** | `01` → D16 *(bên trong)* · `02` → D24, D26 *(bên trong)* · `03` → D18, D20, D26 · `04` → D26 · `05`…`09` → D27 · `10` → D31 · `11` → D29 · `12` → D30 |
| **RPT** | `01`, `02` → D20 · `03` → D28 · `04` → *xuyên suốt* · `05` → D20 |

### 7.1 Ánh xạ sang 8 use case specification

| Spec | Tên | Use case |
| --- | --- | --- |
| UC-01 | Register team availability | UC-D08 |
| UC-02 | Generate and apply the schedule | UC-D09, UC-D10 |
| UC-03 | Register scope and reach a baseline | UC-D12, UC-D13 |
| UC-04 | Upload, finalize and seal evidence | UC-D15, UC-D16 |
| UC-05 | Conduct a Committee 1.1 session | UC-D23, UC-D24, UC-D25, UC-D26 |
| UC-06 | Run AI checks | UC-D21 |
| UC-07 | Decide, approve and publish | UC-D27, UC-D28 |
| UC-08 | Follow up a PassWithRevisions decision | UC-D29, UC-D30, UC-D31 |

**R5 thoả:** cả 8 đều ánh xạ được.

---

## 8. Use case specification

### UC-01 Register team availability — `FR-SCH-04`

| Mục | Nội dung |
| --- | --- |
| **Actor** | Student Leader |
| **Tiền điều kiện** | Mốc ở trạng thái `SlotRegistration`; trước hạn chung của mốc |
| **Luồng chính** | 1. Hệ thống hiện slot theo ngày và lựa chọn hiện tại kèm bộ đếm "n/10".<br>2. Leader chọn slot và lưu.<br>3. Hệ thống kiểm số lượng = `RequiredTeamSlots` và **thay thế cả bộ trong một transaction**. |
| **Luồng thay thế** | 3a. Số lượng ≠ 10 → **từ chối, không lưu gì cả**. |
| **Ngoại lệ** | Không phải leader, hoặc đã quá hạn → 403 kèm giải thích. |

**Chỗ khó khi code:** lưu **cả bộ** trong một transaction. Lỗi điển hình là loop insert từng dòng rồi mới validate — khi đó một lỗi giữa chừng để lại trạng thái nửa vời.

---

### UC-02 Generate and apply the schedule — `FR-SCH-05`, `FR-SCH-06`

| Mục | Nội dung |
| --- | --- |
| **Actor** | Program Manager |
| **Tiền điều kiện** | Mốc ở trạng thái `Scheduling`; đã cấu hình vai trò hội đồng |
| **Luồng chính** | 1. PM đặt tham số.<br>2. Hệ thống chạy pha 1 và ghi lại lần chạy.<br>3. Hệ thống hiện hội đồng kèm vai trò, các lượt, nhóm chưa xếp được, giá trị hàm mục tiêu, báo cáo ràng buộc.<br>4. PM áp dụng một lần chạy; hệ thống tạo `Councils`, `CouncilSlots`, `ReviewSessions`, **tính `LockAt`**, chuyển mốc sang `Submission`. |
| **Luồng thay thế** | 3a. **Vô nghiệm** → liệt kê ràng buộc chặn, ví dụ *"không có slot nào mà phản biện mới của nhóm X rảnh"*; PM điều chỉnh thủ công (`FR-SCH-07`). |

**Chỗ khó khi code:**
- **Giải thích được vì sao vô nghiệm** — không chỉ trả "no solution". Đây là thứ PM thực sự cần.
- **Một bộ kiểm tra ràng buộc duy nhất**, dùng chung cho `FR-SCH-05`, `FR-SCH-07`, `FR-SCH-12` và `FR-SCH-13` **`[v2.1]`**.
- Áp dụng xong **phải tính `LockAt`** — quên bước này thì job niêm phong không có gì để làm. Xếp lại một lượt sau đó cũng phải tính lại, nhưng **không mở lại bộ đã `Sealed`** (`BR-19`).

---

### UC-03 Register scope and reach a baseline — `FR-REG-01`…`05`

| Mục | Nội dung |
| --- | --- |
| **Actor** | Supervisor, Student Leader |
| **Tiền điều kiện** | Nhóm đã được import; v1.0 đã tải lên |
| **Luồng chính** | 1. Leader tạo v1.1 từ v1.0, sửa tính năng (actor, độ ưu tiên, out of scope) và viết Record of Changes.<br>2. Leader gửi; GVHD duyệt.<br>3. Sau khi quyết định Review 1 được công bố, leader tạo v1.2, **gắn mỗi thay đổi với mục cần xử lý của Review 1 đã gây ra nó**.<br>4. GVHD duyệt và đánh dấu v1.2 là baseline **trước hạn**.<br>5. Hệ thống khoá việc tạo phiên bản mới và thông báo cho nhóm. |
| **Luồng thay thế** | 2a. GVHD trả lại kèm nhận xét → về `Draft`. |
| **Ngoại lệ** | 4a. Đã quá hạn → chỉ PM gia hạn được hạn của kỳ, có audit. |
| **Hậu điều kiện** | Tính năng trong baseline là **phạm vi chính thức** cho Review 2 và Hội đồng 1.1. |

**Chỗ khó khi code:** mỗi dòng Record of Changes phải gắn được với một mục cần xử lý của Review 1 — đây là thứ cho phép trả lời câu *"góp ý nào dẫn đến thay đổi nào"*, mà hướng dẫn v1.3 §02 liệt kê là lỗi thường gặp khi thiếu.

---

### UC-04 Upload, finalize and seal evidence — `FR-EVD-01`…`05`, `08`

| Mục | Nội dung |
| --- | --- |
| **Actor** | Student Leader; System Scheduler |
| **Luồng chính** | 1. Leader tải file lên kèm tag; hệ thống **khoá dòng `Submissions`**, kiểm trạng thái `Draft` và `LockAt`, gán số phiên bản tiếp theo, lưu file và SHA-256.<br>2. Leader Finalize; **tài liệu bị khoá**.<br>3. Tại `LockAt` job niêm phong, **lấy HEAD SHA**, chụp snapshot metric tại commit đó và sinh hồ sơ minh chứng. |
| **Luồng thay thế** | 2a. Cần sửa gấp → leader huỷ Finalize trước `LockAt`, tải lên, Finalize lại.<br>2b. Leader không bao giờ Finalize → job **tự chốt** các phiên bản mới nhất. |
| **Ví dụ** | Lượt review 07:00 ngày 30/09 → `LockAt` 00:00 ngày 30/09. Finalize 20:00 ngày 29/09, huỷ Finalize, sửa, Finalize lại 22:30 — hợp lệ; niêm phong lúc 00:00. |

**State machine `Submissions.Status`:**

| Trạng thái | Ý nghĩa | Chuyển tới bởi |
| --- | --- | --- |
| `Draft` | Nhóm còn tải lên, sửa được | Lần tải lên đầu tiên; hoặc leader huỷ Finalize |
| `Finalized` | Leader tuyên bố tài liệu đã xong; **chỉ khoá tài liệu, không khoá code**; huỷ được trước `LockAt` | Leader bấm Finalize |
| `Sealed` | **Khoá vĩnh viễn**; **commit HEAD được lấy tại đây**; AI, Analytics, hội đồng làm việc trên trạng thái này | Job tại `LockAt`; còn `Draft` thì tự chốt (`IsAutoFinalized`) |

**Chỗ khó khi code — use case nguy hiểm nhất hệ thống:**
- Ba đường đi (upload, huỷ Finalize, job seal) đụng cùng một dòng `Submissions` → **cả ba phải lấy `UPDLOCK`**.
- Job phải **idempotent** và tự bù sau khởi động lại: server restart lúc 23:59 không được làm một nhóm thoát niêm phong.
- **Commit chỉ lấy trong job, không lấy lúc Finalize.** Đây là chỗ dễ làm sai nhất vì Finalize "có vẻ" là thời điểm tự nhiên hơn.
- **Lỗi GitHub không chặn niêm phong.** Seal vẫn hoàn tất, `CommitSha` để null, ghi lỗi, thử lại sau.

---

### UC-05 Conduct a Committee 1.1 session — `FR-OBS-04`…`07`, `FR-OBS-10`, `FR-TRI-03`, `04`

> Use case quan trọng nhất của đề tài. Đây là màn hình sẽ được demo ở chính Hội đồng 1.1 của nhóm. `NFR-16`: chạy trọn trong **45 phút không rời trang**, responsive từ 360 px.

| Mục | Nội dung |
| --- | --- |
| **Actor** | Chair, Reviewer, Secretary |
| **Tiền điều kiện** | Bộ minh chứng đã `Sealed`; thành viên hội đồng đã được phân công vào lượt này |
| **Hậu điều kiện** | Mọi nhận định bắt buộc ở trạng thái `Consistent`, `SingleSource` hoặc `Resolved` |

**Luồng chính — thứ tự BẮT BUỘC, không được đảo**

| # | Bước | Ghi vào | Neo |
| --- | --- | --- | --- |
| 1 | **Chủ tịch mở lượt** (`InProgress`). Hội đồng thấy hồ sơ minh chứng **không có phần Industry** | `ReviewSessions.Status` | `FR-OBS-10`, `BR-31` |
| 2 | **Thư ký điểm danh** | `AttendanceRecords` → nhận định **C5** | `FR-OBS-07` |
| 3 | **Nhóm trình bày và demo** các workflow đã chốt. Phản biện ghi kết quả từng workflow và từng use case, **kiểm transaction của 3 use case ngẫu nhiên**; thư ký ghi lỗi | `DemoWorkflows.DemoResult`, `UseCases.DemoResult`, `DemoIssues` → **B1, B2, A2, B3, B4** | `FR-OBS-05`, `06` |
| 4 | **Hỏi đáp.** Hội đồng ghi đánh giá External cho **TC1–TC9**, **A1 cho từng người**, và **C1a, C1b, C2, C3** | `ClaimObservations` (`Source = External`) | `FR-OBS-04` |
| 5 | **Chủ tịch khoá đánh giá ban đầu** → hệ thống chụp `InitialValue`, **mới** hiện bằng chứng Analytics và AI, rồi tính kết quả nhận định | `ReviewSessions.JudgmentLockedAt` | `FR-OBS-10`, `BR-31`, `FR-TRI-02` |
| 6 | Hội đồng xem **ma trận triangulation**, có thể sửa đánh giá (**giá trị ban đầu vẫn được giữ**) và xử lý nốt xung đột kèm ghi chú | `ClaimResults.FinalValue`, `.ResolutionNote` | `FR-TRI-03`, `04`, `BR-41` |
| 7 | **Chủ tịch đóng lượt** (`Completed`) | `ReviewSessions.Status` | `FR-OBS-10` |

**`[v2.1]` Ở Review 1 và Review 2** không có Chủ tịch, nên bước 1, 5 và 7 do **bất kỳ thành viên hội đồng nào** thực hiện, và hệ thống ghi tên người đó (`FR-OBS-10`). Phần còn lại của luồng giữ nguyên.

**Luồng thay thế**

| # | Điều kiện | Xử lý |
| --- | --- | --- |
| 5a | **AI chưa được chạy trước buổi** | Phản biện kích hoạt chạy tại chỗ (UC-06), hoặc tiếp tục với AI ở trạng thái `Unavailable`. **`[v2.1]`** Kể cả khi đã chạy từ trước, hội đồng **chưa đọc được kết quả** — nó chỉ mở ở bước 5 |
| 6a | Hội đồng chỉ xác minh **một phần** các mục bị gắn cờ | `BR-41`: **chỉ mục đã xác minh** mới làm đổi giá trị External; nếu phán định còn phụ thuộc mục chưa xác minh thì phải xác minh tiếp hoặc ghi lý do |
| 3a | Phản biện yêu cầu demo use case **ngoài kịch bản** | Hướng dẫn 1.1 §5.2 cho phép; ghi vào `UseCases.DemoResult` như bình thường. Danh sách chốt ở Review 2 là **mức tối thiểu** |

**Ngoại lệ**

| # | Điều kiện | Xử lý |
| --- | --- | --- |
| 5b | AI tắt, lỗi hoặc hết quota | Quan sát AI = `Unavailable`; nhận định tính từ các trụ còn lại (`BR-34`). **Buổi vẫn chạy bình thường** |
| 5c | Nhóm chưa khai GitHub username hoặc chưa đăng ký repository | Trụ Analytics = `Unavailable` cho A1, C4, TC2 |
| 3b | `DemoBuildSha` **khác** `Submissions.CommitSha` | Hệ thống cảnh báo; hội đồng quyết định xử lý, ghi vào biên bản (`BR-42`) |
| 7a | Còn `Conflict` chưa xử lý | Ở 1.1: **chặn gửi duyệt quyết định** (`BR-32`). Ở Review 1/2: chỉ cảnh báo, hội đồng ghi nhận trong biên bản |

**Chỗ khó khi code:**
- **Thứ tự bước 4 → 5 → 6 là bất biến**, chặn ở backend. Trước `JudgmentLockedAt`, query **không trả** quan sát `Source = Industry` cho thành viên hội đồng. FE ẩn mà API vẫn trả là **defect** — mở DevTools là thấy.
- **`[v2.1]` Che đủ ba đường, không chỉ `ClaimObservations`**: `AiClaimResults`, `AiFindings` và dashboard Analytics (`FR-ANL-03`) cũng phải bị từ chối cho thành viên hội đồng khi `JudgmentLockedAt` còn null. Đây là lỗ hổng bản 2.0 bỏ sót.
- Khi hội đồng sửa đánh giá sau bước 5, **giữ `InitialValue`** — đó là dữ liệu để đo chính hiện tượng neo theo AI trong pilot.
- `NFR-03`: sửa một quan sát → ma trận tính lại ≤ 2 s. Chậm hơn thì hội đồng sẽ bỏ qua tính năng.

---

### UC-06 Run AI checks — `FR-AI-01`…`04`

| Mục | Nội dung |
| --- | --- |
| **Actor** | Supervisor hoặc thành viên hội đồng |
| **Tiền điều kiện** | Bộ minh chứng đã `Sealed`; AI đang bật cho kỳ |
| **Luồng chính** | 1. Người dùng kích hoạt; hệ thống **dùng lại** run đã `Succeeded` khớp đầu vào nếu có.<br>2. Nếu không: thu thập tài liệu bản Final và code **tại SHA đã niêm phong**, **loại bỏ định danh cá nhân**, dựng prompt phiên bản hiện hành, gọi nhà cung cấp, **kiểm JSON output**.<br>3. Lưu kết quả theo nhận định, minh chứng code theo từng use case, và các phát hiện — tất cả **gắn nhãn AI-generated**.<br>4. Người dùng xác nhận hoặc bác bỏ từng phát hiện. |
| **Ngoại lệ** | 2a. Provider lỗi, timeout, hết quota, hoặc output không hợp lệ → run `Failed`; quan sát giữ `Unavailable`; cho phép chạy lại. |

**`[v2.1]` Bước 3 và 4 hiển thị khác nhau tuỳ người dùng.** GVHD đọc được kết quả ngay (trụ Internal của họ đã khoá lúc niêm phong — `BR-40`). **Thành viên hội đồng** chỉ thấy **trạng thái run**; `AiClaimResults`, `AiFindings` và nút xác nhận/bác bỏ chỉ mở sau `JudgmentLockedAt` của lượt nhóm đó (`FR-AI-01`, `FR-AI-04`, `BR-31`). Trước đó endpoint trả **403**, không phải danh sách rỗng — rỗng sẽ bị hiểu nhầm là AI không tìm thấy gì.

**Chỗ khó khi code:**
- **Bước 2 là chìa khoá độ tin cậy.** Đừng đưa nguyên repository cho AI — trích cấu trúc bằng code thường trước, rồi để AI đối chiếu tài liệu với danh sách gọn đó. Rẻ hơn, nhanh hơn, và **giảm việc AI bịa vị trí code**.
- **Output sai JSON schema → `Failed`, không bao giờ "sửa cho hợp lệ".** Một giá trị đã bị sửa tay không còn là bằng chứng.
- `NFR-24` yêu cầu test cả 5 trường hợp: sai, rỗng, chậm, không khả dụng, hết quota.
- `BR-22`: AI **không bao giờ** chạy trên nhận định có `Scope = Individual`.

---

### UC-07 Decide, approve and publish — `FR-TRI-05`…`09`

| Mục | Nội dung |
| --- | --- |
| **Actor** | Thành viên hội đồng |
| **Tiền điều kiện** | Lượt review `Completed`; **không nhận định bắt buộc nào ở `Pending` hay `Conflict`** (1.1) |
| **Luồng chính** | 1. Một thành viên mở quyết định; hệ thống hiện **kết luận gợi ý** và **các nhận định gây ra nó**.<br>2. Thành viên viết biên bản, chọn kết luận cho nhóm và cho **từng sinh viên** (không tốt hơn gợi ý), đặt hạn chỉnh sửa nếu cần, thêm mục cần xử lý.<br>3. Gửi duyệt; hệ thống **chụp lại kết quả nhận định** làm căn cứ.<br>4. **Mọi** thành viên duyệt → `Approved`.<br>5. Một thành viên công bố **trong 48 giờ**; hệ thống sinh biên bản hoặc bảng yêu cầu chỉnh sửa và thông báo cho nhóm. |
| **Luồng thay thế** | 4a. Một thành viên từ chối kèm nhận xét → về `Draft`, **xoá sạch chữ ký**. |
| **Hậu điều kiện** | Nhóm thấy quyết định, kết quả nhận định và mục cần xử lý. |

**State machine `MilestoneDecisions.Status`:** `Draft` → `PendingApproval` → `Approved` → `Published`. Từ `PendingApproval` quay về `Draft` khi có người từ chối **hoặc khi kết quả nhận định thay đổi** — để không ai ký cho một bản đã bị đổi.

**Chỗ khó khi code:**
- `BR-28` **phải ở backend**. Đây là bất biến mà hội đồng chấm chính nhóm sẽ hỏi.
- Sửa bất cứ gì khi đang `PendingApproval` → **xoá toàn bộ `DecisionApprovals`, về `Draft`**. Dễ quên, và hậu quả là một quyết định mang chữ ký cho nội dung khác.
- `BasisSnapshot` là bản chụp JSON của `ClaimResults` tại thời điểm gửi duyệt — để sau này chứng minh hội đồng ký cho **cái gì**.
- Một sinh viên **không được** có kết luận tốt hơn kết luận của nhóm (`BR-35`).
- **`[v2.1]` Luồng này chỉ đầy đủ ở Hội đồng 1.1.** Ở Review 1/2, cùng màn hình nhưng **không có kết luận**: `MilestoneDecisions` vẫn được tạo để lưu biên bản và mục cần xử lý, còn `SuggestedOutcome`, `Outcome` và `DecisionStudentOutcomes` để trống, `BR-28` không chạy (`BR-27`, `FR-TRI-06`). Handler phải đọc `AssessmentRounds.MilestoneType` trước — gọi thẳng bộ tính kết luận cho Review 1 là nổ.

---

### UC-08 Follow up a PassWithRevisions decision — `FR-TRI-10`…`12`

| Mục | Nội dung |
| --- | --- |
| **Actor** | Student Leader, Reviewer, System Scheduler |
| **Tiền điều kiện** | Quyết định `Published` với `Outcome = PassWithRevisions`; đã đặt `RevisionDueAt` |
| **Luồng chính** | 1. Leader phản hồi từng mục Mandatory kèm minh chứng, trước hạn.<br>2. Phản biện xác nhận hoặc từ chối từng phản hồi.<br>3. Tại `RevisionDueAt` hệ thống đặt `FollowUpResult`: `Completed` nếu **mọi** mục Mandatory đã `Verified`. |
| **Luồng thay thế** | 3a. Còn mục Mandatory chưa `Verified` → `Failed`; **`EffectiveOutcome = Redo`** cho nhóm và từng sinh viên; gửi thông báo (`BR-30`). |

**State machine `ActionItems.Status`:** `Open` → `Submitted` → `Verified` / `Rejected`; `Rejected` được phản hồi lại trước hạn.

Mục `Recommended` chưa làm **không ảnh hưởng** kết quả — hướng dẫn 1.1 §VIII: *"Các mục Khuyến nghị nên làm nhưng không ràng buộc thời hạn."*

**Chỗ khó khi code:** job phải đổi `EffectiveOutcome` cho **cả `MilestoneDecisions` và mọi dòng `DecisionStudentOutcomes`**. Lỗi điển hình là chỉ đổi của nhóm, để sinh viên vẫn mang `PassWithRevisions`.

---

## 9. Điểm yếu đã biết — chuẩn bị câu trả lời

Đọc mục này trước buổi bảo vệ.

1. **Bốn use case khá rộng: `UC-D03`, `UC-D09`, `UC-D14`, `UC-D25`.** Nếu hội đồng hỏi *"use case này có bao nhiêu transaction"*, câu trả lời sẽ dài. `UC-D03` là chỗ rộng nhất — gom 7 FR qua 4 module, chỉ gắn với nhau bằng "Administrator làm". **Nếu phải tách một cái, tách `UC-D03` trước.**

   Lưu ý ngược lại: tiêu chí B2 yêu cầu **≥ 20 use case cỡ trung bình, mỗi cái 3–7 transaction**, và hướng dẫn 1.1 §VII cảnh báo lỗi *"kê nhiều use case nhỏ để đủ số lượng"*. 31 use case ở mức user-goal thoả số lượng; **rủi ro của nhóm là vài use case quá to**. Khi lập bảng đối chiếu use case, phải đếm transaction thật cho từng cái.

2. **Năm quy tắc gộp ở §1 là đề xuất của nhóm**, chưa được GVHD xác nhận. Nếu mẫu FPT hoặc GVHD yêu cầu mức chi tiết khác, phải điều chỉnh cả 31 use case.

3. **Analytics Engine và AI Assessment Service vẽ thành actor** là lựa chọn có chủ ý, không phải UML thuần — câu trả lời đã chuẩn bị ở §2.

4. **Hai hệ đánh số tồn tại song song.** Thống nhất cách gọi trong slide bảo vệ (§0).

5. ~~**Mở và đóng lượt review chưa có FR nào phủ**~~ — **đã đóng ở v2.1** bằng `FR-OBS-10`, và primary actor của `UC-D24` đổi thành Council Member (Chair ở 1.1). Nếu hội đồng hỏi, đây là ví dụ tốt: nhóm tự rà luồng, phát hiện một trạng thái không ai chuyển được, rồi vá.

6. **`[v2.1]` `UC-D10` to thêm**: nay gồm `FR-SCH-07`, `12`, `13`. Lý do gộp ở §3.2 — nếu GVHD muốn tách, tách `FR-SCH-13` (thay thành viên hội đồng) ra trước vì nó là thao tác về **con người**, không phải về **lịch**.

---

## Phụ lục. Checklist rà soát sơ đồ

- [ ] Đúng **31 ellipse** theo §3, hoặc có lý do ghi lại cho từng chỗ khác
- [ ] **Không có ellipse nào `«include» Sign in`**
- [ ] Không có ellipse riêng cho bước tính toán nội bộ (`FR-TRI-01`, `02`, `05`; `FR-OBS-09`), xoay token (`FR-AUTH-02`), seed framework (`FR-FWK-06`), gửi thông báo (`FR-RPT-04`)
- [ ] Trên sơ đồ **có ghi chú**: Supervisor, Reviewer, Chair, Secretary là **phân công**, không phải role tài khoản
- [ ] **Program Manager KHÔNG kế thừa Lecturer**
- [ ] Actor không phải người dùng **hình chữ nhật `«actor»`**
- [ ] Lecturer có nối với `UC-D08` và `UC-D11`
- [ ] Administrator **không có** "Create user"
- [ ] **`[v2.1]`** `UC-D24` nối với **Council Member**, không phải `Chair`; có ghi chú *"ở Hội đồng 1.1 chỉ Chủ tịch thực hiện"*
- [ ] Actor **System Scheduler** đã được khai báo ở Report 3 §2.1
- [ ] `UC-D07 Manage rooms` và `UC-D23 Review evidence dossier` có trên sơ đồ
- [ ] Quan hệ actor – use case là **đường liền, không mũi tên**
- [ ] `«include»` trỏ **từ use case cơ sở → use case được gộp**; `«extend»` trỏ **ngược lại**
- [ ] Tên use case là **động từ + bổ ngữ**, không phải tên màn hình
- [ ] Sơ đồ vẽ bằng **cùng một công cụ** với các sơ đồ khác, file nguồn lưu trong repository
