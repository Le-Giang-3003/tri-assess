# TriAssess — Test plan theo một luồng xuyên suốt

> ⚠️ **Fixture demo đã bị xoá khỏi backend (2026-11-30).** `DemoDataSeeder`, `Seed:DemoData`
> và bộ ~70 tài khoản dùng chung mật khẩu `TriAssess@2026` **không còn tồn tại trong code**.
> Phần *Chuẩn bị* và mọi email demo (`sonpt@`, `hoangnt@`, `khoatm@`, email sinh viên sinh theo
> công thức…) của tài liệu này **chưa được viết lại** — hãy tự tạo dữ liệu qua API, bắt đầu từ
> tài khoản `Seed:FirstAdminEmail`. Backend chỉ còn **seed bắt buộc**: thông báo xử lý dữ liệu
> phiên bản 1, khoá `ai.enabled`, Admin đầu tiên (`BR-20`), và 3 khung `Draft` của `FR-FWK-06`.

> **Cập nhật:** 2026-11-25 · **Đối tượng:** người test tay, người mới vào dự án, người review PR
>
> Plan này **khác** `be-manual-test-plan.md`. Tài liệu kia đi **ngang**: 11 đợt, mỗi đợt một module,
> mỗi endpoint một dòng — tốt để quét cho đủ. Tài liệu này đi **dọc**: **một nhóm, một mốc, đi từ
> lúc chưa có gì tới lúc sinh viên đọc được kết quả của mình**. Mỗi chặng ghi rõ **nhận dữ liệu gì
> từ chặng trước, ghi vào bảng nào, trao gì cho chặng sau** — đọc hết một lượt là hiểu dữ liệu chạy
> xuyên hệ thống thế nào.
>
> Hai tài liệu bù nhau, không thay nhau. Ngang để biết **có gì**; dọc để biết **vì sao có**.

---

## Mục lục

| | Chặng | Module | Vai chính |
| --- | --- | --- | --- |
| [0](#0-chuẩn-bị) | Chuẩn bị | — | — |
| [★](#bảng-gậy-tiếp-sức) | **Bảng gậy tiếp sức** — xem trước khi đọc chặng | — | — |
| [1](#chặng-1--người-và-kỳ-ở-đâu-ra) | Người và kỳ ở đâu ra | USR · ACD | ADM · PM |
| [2](#chặng-2--khung-đánh-giá-là-gốc-của-mọi-thứ-sau) | Khung đánh giá là gốc của mọi thứ sau | FWK | PM |
| [3](#chặng-3--nhóm-khai-mình-làm-gì) | Nhóm khai mình làm gì | REG | LDR · GVHD |
| [4](#chặng-4--xếp-lịch-sinh-ra-lượt-chấm-và-hạn-nộp) | Xếp lịch sinh ra lượt chấm **và hạn nộp** | SCH | LEC · LDR · PM |
| [5](#chặng-5--nộp-minh-chứng-rồi-niêm-phong-khoá-1) | Nộp minh chứng rồi niêm phong — **khoá 1** | EVD | LDR · job nền |
| [6](#chặng-6--trụ-internal-của-gvhd-khoá-2) | Trụ Internal của GVHD — **khoá 2** | OBS | GVHD |
| [7](#chặng-7--hai-nguồn-industry-chạy-ngầm) | Hai nguồn Industry chạy ngầm | ANL · AI | job nền |
| [8](#chặng-8--45-phút-của-hội-đồng) | 45 phút của hội đồng | OBS | CNC |
| [9](#chặng-9--khoá-đánh-giá-khoá-3) | Khoá đánh giá — **khoá 3** | OBS · TRI | Chair |
| [10](#chặng-10--ba-trụ-gặp-nhau-rồi-ra-quyết-định) | Ba trụ gặp nhau rồi ra quyết định | TRI | CNC |
| [11](#chặng-11--kết-quả-tới-tay-sinh-viên) | Kết quả tới tay sinh viên | RPT | SV |
| [12](#chặng-12--cái-gì-chuyền-sang-mốc-sau) | Cái gì chuyền sang mốc sau | TRI · REG | PM · LDR |
| [A](#phụ-lục-a--ba-khoá-kiểm-riêng) | Ba khoá — kiểm riêng | | |
| [B](#phụ-lục-b--ma-trận-allowdeny-của-nfr-05) | Ma trận allow/deny của `NFR-05` | | |
| [C](#phụ-lục-c--triệu-chứng--chỗ-cần-xem) | Triệu chứng → chỗ cần xem | | |

---

## 0. Chuẩn bị

### 0.1 Môi trường

Làm theo `be-manual-test-plan.md` §B.0 rồi quay lại đây. Tối thiểu:

```powershell
cd "D:\Study\Cousre 9\tri-assess\backend\src\TriAssess.Api"; Copy-Item appsettings.Example.json appsettings.Development.json
```

Trong `appsettings.Development.json` phải có:

| Field | Giá trị | Không có thì sao |
| --- | --- | --- |
| `Jwt:SigningKey` | ≥ 32 ký tự | App **không khởi động** |
| `Seed:FirstAdminEmail` | email của bạn | Không có ai đăng nhập được lần đầu |
| `Seed:FirstAdminPassword` | ví dụ `TriAssess@2026` | Phải cấu hình Google OAuth mới vào được |
| `Seed:DemoData` | **`true`** | Không có kỳ, nhóm, lịch nào — plan này không chạy được |

```powershell
dotnet run --project "D:\Study\Cousre 9\tri-assess\backend\src\TriAssess.Api"
```

```powershell
cd "D:\Study\Cousre 9\tri-assess\frontend"; npm run dev
```

Swagger `http://localhost:5086/swagger` · giao diện `http://localhost:5173`.

> ⚠️ Seed **chỉ chạy khi DB chưa có kỳ `FA26`**. Muốn chạy lại plan này từ đầu: drop database dev rồi
> khởi động lại API. Không có đường "reset một phần".

### 0.2 Nhóm được theo dõi suốt plan

Cả plan bám **một nhóm** và **một mốc**, để gậy tiếp sức nhìn thấy được:

| | |
| --- | --- |
| **Nhóm** | `FA26SE105` — StockWise, RFID Warehouse Management |
| **Mốc** | `Council 1.1 – Eligibility Committee` |
| **Vì sao chọn mốc này** | Nó đang ở `SlotRegistration` — tức **điểm bắt đầu thật**, chưa có hội đồng, chưa có minh chứng. Review 1 đã `Closed` và Review 2 đang `Reviewing`, hai mốc đó chỉ dùng để **đối chiếu**. |
| **`OutcomeMode`** | `ClaimCeiling` — có gợi ý kết luận, có `BR-28`. Review 1/2 là `None` nên không ra kết luận, chạy chúng sẽ không thấy được nửa sau của hệ thống. |

Tài khoản dùng trong plan — **mật khẩu chung `TriAssess@2026`**:

| Vai trong plan | Tài khoản | Vì sao là người này |
| --- | --- | --- |
| ADM | `sonpt@fpt.edu.vn` | Admin demo |
| PM | `hoangnt@fpt.edu.vn` | Program Manager, kiêm cả role `Lecturer` |
| GVHD của SE105 | `tungvt@fpt.edu.vn` | GVHD chính, duy nhất của nhóm |
| LDR (nhóm trưởng) | `kienndse182121@fpt.edu.vn` | Nguyễn Đức Kiên, `SE182121` |
| MEM | `locvvse182122@` `mydgse182123@` `nganhbse182124@` `phathtse182125@` | 4 thành viên còn lại |
| Hội đồng Council 1.1 | **bạn tự xếp ở chặng 4** | Xem ràng buộc `BR-02` và `BR-12` ở chặng đó |

> Email sinh viên sinh theo thuật toán của `DemoDataCatalog`. Không chắc thì đăng nhập Admin và mở
> màn **Người dùng & role**, lọc `role=Student` — danh sách thật ở đó.

### 0.3 Bản đồ luồng

```text
 ADM/PM          LDR + GVHD        LEC/LDR/PM        LDR          job nền
┌────────┐      ┌──────────┐      ┌──────────┐    ┌────────┐   ┌──────────┐
│ Người  │      │ Phiếu    │      │ Lịch rảnh│    │ Tải    │   │ Niêm     │
│ Kỳ     │─────▶│ Use case │─────▶│ Xếp lịch │───▶│ tài    │──▶│ phong    │
│ Mốc    │      │ Workflow │      │ Công bố  │    │ liệu   │   │ tại LockAt│
│ Khung  │      └──────────┘      └──────────┘    └────────┘   └────┬─────┘
└────────┘       chặng 3           chặng 4         chặng 5          │ KHOÁ 1
 chặng 1-2                              │                           │ KHOÁ 2
                                        │ sinh ReviewSessions       ▼
                                        │ sinh LockAt         ┌───────────┐
                                        │                     │ GVHD ghi  │
                                        │                     │ Internal  │ chặng 6
                                        │                     └─────┬─────┘
                                        ▼                           │
                              ┌───────────────────┐                 │
                              │ 45 phút hội đồng  │◀────────────────┘
                              │ điểm danh · demo  │  chặng 8
                              │ External · biên bản│
                              └─────────┬─────────┘
                                        │  Chair bấm "Khoá đánh giá"   KHOÁ 3
                                        ▼                              chặng 9
             ┌──────────────────────────────────────────────┐
             │  Ba trụ gặp nhau — TRI-2 chạy                │
             │                                              │
    Internal │  GVHD ────┐                                  │
    External │  Hội đồng ┼──▶ ClaimResults ──▶ gợi ý ──▶    │ chặng 10
    Industry │  ANL + AI ┘      (xung đột)      (BR-28)     │
             │                                   │          │
             └───────────────────────────────────┼──────────┘
                                                 ▼
                                    ┌─────────────────────┐
                                    │ Quyết định          │
                                    │ duyệt → công bố     │ chặng 10
                                    └──────────┬──────────┘
                                               │
                        ┌──────────────────────┼─────────────────────┐
                        ▼                      ▼                     ▼
                  Thông báo             Kết quả của SV        Mục cần xử lý
                  + báo cáo             (SCR-57, 58)          + chuyển Council 2
                   chặng 11               chặng 11               chặng 12
```

---

## Bảng gậy tiếp sức

Đây là **cột sống của plan**. Mỗi dòng: chặng này đọc gì, ghi gì, và chặng sau sống nhờ cái gì.

| Chặng | Đọc từ | Ghi vào bảng | Trao cho chặng sau |
| --- | --- | --- | --- |
| **1** Người và kỳ | file import | `Users` `Students` `Lecturers` `UserRoles` `Teams` `TeamMembers` `TeamSupervisors` `Terms` `AssessmentRounds` `RoundRequiredArtifactTypes` `ImportBatches` | **Ai là ai**, nhóm nào của ai, mốc nào đòi tag tài liệu gì |
| **2** Khung | PM nhập | `AssessmentFrameworks` `ClaimDefinitions` `ClaimSources` `ScoreComponents` | **Nhận định nào tồn tại**, mỗi nhận định nhận bằng chứng từ trụ nào, ngưỡng bao nhiêu |
| **3** Phiếu đăng ký | ch.1 | `RegistrationFormVersions` `RegisteredFeatures` `UseCases` `DemoWorkflows` `DemoWorkflowUseCases` `RegistrationFormChanges` | **Nhóm hứa làm gì** → mẫu số của mọi tỉ lệ truy vết, và danh sách workflow hội đồng sẽ bắt demo |
| **4** Xếp lịch | ch.1, ch.2 | `TimeSlots` `LecturerAvailabilities` `TeamAvailabilities` `ScheduleRuns` `Councils` `CouncilMembers` `CouncilSlots` `ReviewSessions` | **`ReviewSessions.Id`** (mọi thứ của hội đồng treo vào đây) và **`LockAt`** (hạn nộp của nhóm) |
| **5** Minh chứng | ch.4 (`LockAt`) | `Submissions` `SubmissionArtifacts` `TeamRepositories` | **`Submissions.Id`** + `SealedAt` + `HeadSha` — mốc thời gian mà mọi bằng chứng sau phải trỏ về |
| **6** Internal | ch.2 (nhận định), ch.5 (niêm phong) | `ClaimObservations` (Source=Internal) `OgaScores` `ContributionDeclarations` | **Trụ 1** của ma trận ba trụ |
| **7** Industry | ch.5 (`HeadSha`), ch.2 (CheckKey) | `RepoCommits` `RepoCommitFiles` `RepoPullRequests` `AnalyticsSnapshots` `MetricValues` `AiAssessmentRuns` `AiClaimResults` `AiFindings` | **Trụ 3** — bị che tới khoá 3 |
| **8** Phiên hội đồng | ch.4 (session), ch.3 (workflow) | `AttendanceRecords` `DemoIssues` `SessionMinuteEntries` `ClaimObservations` (Source=External) | **Trụ 2** + biên bản |
| **9** Khoá 3 | cả ba trụ | `ReviewSessions.JudgmentLockedAt` · `ClaimObservations.InitialValue` | Mở trụ 3 cho hội đồng; bật `ClaimResults` |
| **10** Đối chiếu | ba trụ | `ClaimResults` `MilestoneDecisions` `DecisionApprovals` `DecisionStudentOutcomes` `ActionItems` `DefenseScores` | **Kết luận** của nhóm và của từng sinh viên |
| **11** Báo cáo | ch.10 | `Notifications` `GeneratedReports` | Sinh viên đọc được kết quả; PM tải được file |
| **12** Mốc sau | ch.10 | `MilestoneCarryOvers` `RegistrationFormChanges` | Hạng mục chưa đạt + khung đã dùng, cho Council 2 |

**Ba thứ xuyên suốt, không thuộc chặng nào:**

| | Bảng | Luật |
| --- | --- | --- |
| Nhật ký | `AuditLogs` | `NFR-13` — **mọi** thay đổi dữ liệu đi qua EF interceptor. Thấy đường ghi nào không có dòng audit là bug |
| Phân công | `TeamSupervisors` + `CouncilMembers` + `TeamMembers` | `NFR-05` lớp 2 — `IAssignmentGuard` đọc đúng ba bảng này, và `/auth/me` trả lại chính chúng cho FE |
| Khung đã dùng | `MilestoneDecisions.FrameworkId` + `FrameworkVersion` | Kết quả của một kỳ đã đóng vẫn giải thích được bằng bộ ngưỡng đã dùng lúc đó |

---

## Chặng 1 — Người và kỳ ở đâu ra

| | |
| --- | --- |
| **Vai** | ADM `sonpt@` · PM `hoangnt@` |
| **Màn** | SCR-10 `/admin/users` · SCR-15 `/pm/terms` · SCR-20 `/pm/imports` · SCR-22 `/pm/milestones` |
| **Nhận gậy** | — (đây là gốc) |

### Làm gì

Seed đã làm hết chặng này. Việc của bạn là **đọc để hiểu**, không phải tạo lại.

1. Đăng nhập ADM → **Người dùng & role**. Lọc `role=Student`: 54 tài khoản. Không có nút "Thêm người dùng".
2. Đăng nhập PM → **Kỳ học & OGA** → kỳ `FA26`. Mở **Nhập danh sách** (`/pm/imports`): hai lần import đã chạy.
3. Vào **Chuỗi mốc** → `Council 1.1`. Ghi lại **id của mốc** trên URL, cả plan sẽ dùng.

### Luật phải hiểu ở đây

> **Không có tự đăng ký** (`BR-06`). Mọi tài khoản `Student` và `Lecturer` **chỉ đến từ import**.
> Đó là lý do `POST /terms/{id}/imports/teams` là endpoint duy nhất sinh ra sinh viên, và vì sao màn
> Người dùng không có nút tạo.

Import là **job nền**: `POST` trả `202` kèm `ImportBatches.Id`, rồi bạn poll `GET /terms/{id}/imports`.
Dòng hợp lệ vẫn vào được dù dòng khác lỗi — `Completed` nghĩa là *đã chạy hết file*, không phải *mọi
dòng đều vào*.

### Ghi vào bảng

`Users` → `Students`/`Lecturers` → `UserRoles` → `Teams` → `TeamMembers` (`IsLeader`) → `TeamSupervisors`
(`IsPrimary`), cộng `ImportBatches` giữ file gốc để đối chiếu khi có tranh chấp.

### Trao gậy

- **`TeamMembers.IsLeader`** → chặng 3: chỉ leader ghi được phiếu đăng ký
- **`TeamSupervisors`** → chặng 6: chỉ GVHD ghi được trụ Internal
- **`RoundRequiredArtifactTypes`** của Council 1.1 → chặng 5: 6 tag bắt buộc
  (`Report5`, `Report6`, `TestReport`, `SourcePackage`, `DemoVideo`, `Slide`)

### Kiểm

```
GET /rounds/{c11Id}/required-artifact-types   → đúng 6 tag
GET /users?role=Student&page=1                → 54 dòng
GET /auth/me  (token của tungvt@)             → assignments.supervisedTeams có FA26SE105
```

### Bẫy

- `tuanma@fpt.edu.vn` **đã bị vô hiệu hoá** mà vẫn là GVHD của `FA26SE108`. Đăng nhập trả
  `401 INVALID_CREDENTIALS`, **không** phải `ACCOUNT_INACTIVE` — mã đó chỉ xuất hiện khi đã có token.
  Đây là ca xung đột cố ý của `FR-USR-06`, không phải lỗi dữ liệu.
- `linhcm@fpt.edu.vn` chưa xác nhận thông báo xử lý dữ liệu → đăng nhập được nhưng mọi endpoint khác
  trả `403 PRIVACY_NOTICE_REQUIRED`. Dùng tài khoản này khi muốn test màn chặn.

---

## Chặng 2 — Khung đánh giá là gốc của mọi thứ sau

| | |
| --- | --- |
| **Vai** | PM `hoangnt@` |
| **Màn** | SCR-17 `/pm/frameworks` → SCR-18 `/pm/frameworks/{id}` → SCR-19 `/frameworks/{id}/history` |
| **Nhận gậy** | Mốc `Council 1.1` từ chặng 1 |

### Vì sao chặng này quan trọng nhất mà lại ngắn nhất

Khung đánh giá **định nghĩa ma trận ba trụ**. Không có nó thì chặng 6, 7, 8 không biết phải ghi gì, và
chặng 10 không biết đối chiếu cái gì. Mỗi `ClaimDefinition` khai:

| Cột | Nghĩa | Ảnh hưởng tới chặng nào |
| --- | --- | --- |
| `Code`, `Title` | `R1-01`, `C3`… | 6, 8 — tên dòng trong bảng nhập tay |
| `ValueType` | `Level` · `YesNo` · `Number` | 6, 8 — kiểu ô nhập |
| `Scope` | `Team` · `Individual` | 6, 8 — một dòng hay một dòng mỗi sinh viên |
| `Comparator` + `Threshold` | `Gte 1` | 7, 10 — đổi số đo thành đạt/không đạt |
| **`ClaimSources`** | Internal · External · Industry | **10 — quyết định nhận định này có mấy trụ** |
| `IsMandatory` | | 10 — nhận định điều kiện phải chốt xong mới gửi duyệt |
| `Ceiling` | mức trần khi không đạt | 10 — đầu vào của `BR-28` |

### Làm gì

1. PM → **Khung đánh giá** → `SE-COMMITTEE-1.1 v1`. Trạng thái phải là **`Published`**.
2. Mở danh sách nhận định: **25 nhận định**.
3. Chọn một nhận định có đủ ba nguồn, ghi lại `Code`. Chặng 10 sẽ theo dõi đúng dòng đó.
4. Bấm **Preflight** (`GET /frameworks/{id}/publish/preflight`) để thấy hệ thống tự kiểm gì trước khi
   cho publish.

### Luật phải hiểu

> **Khung đã `Published` là chỉ đọc** (`BR-21`). Sửa = tạo phiên bản mới
> (`POST /frameworks/{id}/versions`). Backend ép qua `FrameworkEditGuard` — **một cửa duy nhất**,
> tám command ghi đều đi qua đó.
>
> Vì sao nghiêm thế: quyết định đã công bố lưu `FrameworkId` + `FrameworkVersion`. Sửa khung đã dùng
> là làm kết quả của một kỳ đã đóng **không còn giải thích được** bằng bộ ngưỡng đã dùng.

### Bẫy

- `SE-DEFENSE-1.2` **chưa được seed** → Council 1.2 không chạy được trong plan này. Chỗ tắc đó ghi ở
  chặng 12.
- Ba khung seed đứng ở `Draft` nếu bạn chỉ chạy `DatabaseSeeder`; `DemoDataSeeder` mới publish chúng.
  Thấy `Draft` nghĩa là `Seed:DemoData` chưa bật.

---

## Chặng 3 — Nhóm khai mình làm gì

| | |
| --- | --- |
| **Vai** | LDR `kienndse182121@` · GVHD `tungvt@` |
| **Màn** | SCR-50 `/team/registration` · SCR-51 `/team/declarations` · SCR-34 `/sup/teams/{id}/declarations` |
| **Nhận gậy** | `TeamMembers.IsLeader`, `TeamSupervisors` từ chặng 1 |

### Chuỗi ba tầng

```
RegisteredFeatures  ──1:n──▶  UseCases  ──n:m──▶  DemoWorkflows
   "tính năng"                "use case"          "kịch bản demo"
        │                          │                      │
        └──────────── ma trận truy vết ────────────────────┘
                 (FR-REG-10, bảng tỉ lệ phủ)
```

### Làm gì

Seed đã làm. Đọc và kiểm:

1. LDR → **Phiếu đăng ký**: bản mới nhất `v1.2 · Đã gửi GVHD`, baseline `v1.0`.
2. LDR → **Use case & demo**: 5 tính năng, 10 use case, **4/4 workflow đã chốt**.
3. GVHD `tungvt@` → `/sup/teams/{SE105}/declarations`: thấy cùng màn, khác nút.
4. Mở **Ma trận truy vết** (`/team/traceability`).

### Luật phải hiểu

> **Demo workflow đổi chủ theo trạng thái chốt** — đây là chỗ phân quyền tinh nhất của dự án:
>
> | | Trước khi chốt | Sau khi chốt |
> | --- | --- | --- |
> | Leader | tạo · sửa · xoá | `423 DEMO_WORKFLOWS_FROZEN` |
> | GVHD | — | sửa được, **bắt buộc `changeNote`** |
> | Phản biện của nhóm | — | sửa được, **bắt buộc `changeNote`** |
>
> "Phản biện" tính theo **nhóm**, không theo buổi: giảng viên có vai `Reviewer` ở hội đồng của **bất kỳ**
> lượt review chưa huỷ nào của nhóm. Lối vào của họ **không** ở khu GVHD mà ở SCR-42 — link
> *"Demo workflow"* trên đầu trang phiên hội đồng.
>
> Sàn 4 / trần 7 workflow áp **khác lúc**: trần áp ngay khi tạo (`409 DEMO_WORKFLOW_LIMIT_REACHED`),
> sàn và luật "ít nhất một nhánh ngoại lệ" chỉ áp **lúc chốt** (`BR-26`).

### Thử một ca có thật

Xoá một workflow của `FA26SE103` (chưa chốt) cho còn 3, rồi để `baopq@` bấm **Chốt**. Phải bị chặn vì
sàn 4. Đây là cách nhanh nhất thấy hai ngưỡng áp ở hai thời điểm khác nhau.

### Trao gậy

- **`DemoWorkflows` đã `FrozenAt`** → chặng 8: hội đồng chấm demo đúng danh sách này, không thêm bớt
- **`UseCases`** → chặng 6, 10: nguồn của nhận định về phạm vi (`C1a`, `C3`…)
- **Ma trận truy vết** → chặng 10: một trong các bằng chứng của trụ Internal

---

## Chặng 4 — Xếp lịch sinh ra lượt chấm **và hạn nộp**

| | |
| --- | --- |
| **Vai** | LEC (mọi giảng viên) · LDR · PM |
| **Màn** | SCR-30 `/me/availability/{roundId}` · SCR-52 `/team/availability/{roundId}` · SCR-25 `/pm/schedule/{roundId}` · SCR-26 board |
| **Nhận gậy** | Mốc + khung (ch.1, ch.2), nhóm + giảng viên (ch.1) |

> **Chặng này là bản lề của cả plan.** Nó sinh ra `ReviewSessions.Id` — thứ mà **mọi** bảng của OBS,
> AI, TRI đều treo vào — và `LockAt`, hạn nộp của nhóm. Trước chặng này hệ thống chưa biết "buổi chấm"
> là cái gì.

### Làm gì (đây là chặng **bạn phải tự làm**, seed không làm hộ)

**4.1 — Giảng viên khai lịch rảnh.** Đăng nhập lần lượt vài giảng viên → **Lịch rảnh** →
`Council 1.1` → tick slot. Seed đã khai một phần (`everyone: false`) nên sẽ thiếu; thiếu bao nhiêu thì
bước 4.3 báo đúng bấy nhiêu.

**4.2 — Nhóm chọn slot.** LDR `kienndse182121@` → **Đăng ký lịch rảnh nhóm** → chọn đủ
`requiredTeamSlots`.

**4.3 — PM chạy thuật toán.** PM → `/pm/schedule/{c11Id}` → **Chạy pha 1**.

```
POST /rounds/{id}/schedule-runs      → ScheduleRuns (Hybrid | Greedy)
POST /rounds/{id}/room-assignment-runs → gán phòng
```

Kết quả có thể là `Infeasible` — và **đó là thông tin, không phải lỗi**. Seed có sẵn một lần chạy
`Infeasible` ở Review 2 với lý do đọc được: *"ngày đầu chỉ có 3 giảng viên rảnh ở slot 1"*. Xem nó để
biết hệ thống giải thích thất bại thế nào.

**4.4 — Lập hội đồng.** `POST /rounds/{id}/councils`. Council 1.1 là `EligibilityCommittee` nên khai
**đủ ba vai**: `Chair` 1 · `Reviewer` 1 · `Secretary` 1.

> ⚠️ **Hai ràng buộc sẽ chặn bạn, và chúng đúng:**
>
> - **`BR-02`** — GVHD **không được** ngồi hội đồng nhóm mình. Với `FA26SE105`, loại `tungvt@`.
> - **`BR-12` + `ReviewerPolicy = AllNew`** — Council 1.1 đòi phản biện **mới hoàn toàn** so với
>   Review 1 và Review 2 của nhóm. `FA26SE105` đã gặp `hanhg@`, `baopq@` (R1-C03) và `baopq@`,
>   `hoangnt@` (R2-C03) → loại cả bốn.
>
> Chọn trong số còn lại, ví dụ `khoatm@` (Chair) · `halt@` (Reviewer) · `thaonp@` (Secretary). Sai thì
> API nói rõ sai luật nào — đọc mã lỗi, đừng đoán.

**4.5 — Công bố lịch.** `POST /rounds/{id}/schedule/publish`.

### Hai lệnh khác nhau, đừng nhầm

Chỗ này hay bị gộp làm một. Thực ra là hai bước, mỗi bước một hệ quả:

| | **Áp dụng lịch** (`FR-SCH-06`) | **Công bố lịch** (`FR-SCH-10`) |
| --- | --- | --- |
| Sinh gì | `ReviewSessions`, mỗi nhóm một dòng, `Scheduled` | — |
| Tính gì | **`Submissions.LockAt`** = giờ bắt đầu lượt − `FinalizeCutoffHours` | — |
| Đổi gì | — | Mốc `Scheduling` → **`Submission`** |
| Gửi gì | — | `Notifications` kiểu `SchedulePublished` cho nhóm **và** hội đồng |

> **Công bố lịch và mở cửa sổ nộp là MỘT việc, không hai** (`FR-SCH-10` [v1.1]). Lý do nghiệp vụ nằm
> ngay trong code: *nhóm chỉ biết `LockAt` của mình sau khi biết giờ review, nên mở cửa sổ nộp trước
> khi công bố lịch là bắt nhóm nộp mà không biết hạn.*

`SubmissionLockAt` là **một chỗ duy nhất** tính `LockAt`, dùng chung bởi `FR-SCH-06`, `07` và `12`.
Ba công thức chép tay là ba chỗ sẽ lệch, và hệ quả của lệch ở đây là nhóm bị niêm phong sai hạn.

### Ba luật phải hiểu

> **Xếp lịch không phụ thuộc việc nộp tài liệu** (`FR-SCH-05`). Nhóm chưa tải lên gì vẫn được xếp, và
> lịch công bố **trước** cửa sổ nộp. Đừng test theo giả định "nộp đủ mới có lịch".

> **Gán phòng không phải điều kiện để công bố** (`BR-16`). Council slot chưa có phòng chỉ là một con
> số trong response để giao diện nhắc PM — không chặn.

> **Bộ đã niêm phong không bao giờ đổi `LockAt`** (`BR-19`), kể cả khi lượt bị xếp lại sang slot muộn
> hơn. Nhóm vẫn được chấm trên bản đã niêm phong, và `FR-SCH-12` cảnh báo PM đúng những nhóm đó.

### Trao gậy

- **`ReviewSessions.Id`** → chặng 8, 9, 10: ghi lại số này
- **`Submissions.LockAt`** → chặng 5: job niêm phong canh đúng mốc này
- **`CouncilMembers`** → chặng 8: ai mở được phiên, ai chỉ ngồi xem

### Kiểm

```
GET /rounds/{c11Id}/councils          → hội đồng + thành viên + vai
GET /me/schedule   (token khoatm@)    → thấy buổi của mình
GET /rounds/{c11Id}/teams/{se105}/submission → đã có LockAt
```

---

## Chặng 5 — Nộp minh chứng rồi niêm phong (**khoá 1**)

| | |
| --- | --- |
| **Vai** | LDR `kienndse182121@` · rồi **job nền** |
| **Màn** | SCR-53 `/team/evidence/{roundId}` · SCR-54 `/team/repository` |
| **Nhận gậy** | `LockAt` + 6 tag bắt buộc |

### Làm gì

1. LDR → **Minh chứng** → chọn mốc `Council 1.1`. Thấy đúng 6 tag bắt buộc của chặng 1.
2. Tải file cho từng tag: `POST /rounds/{id}/teams/{teamId}/submission/artifacts`.
3. **Cố tình bỏ trống một tag** — chặng này cần thấy cờ `IsIncomplete` hoạt động.
4. Kiểm repository đã khai: `GET /teams/{teamId}/repository`.
5. `POST /submissions/{id}/finalize` → `Draft` → `Finalized`.

### Rồi chờ job

`FR-EVD-05` chạy **mỗi 5 phút**, niêm phong mọi nhóm tới `LockAt`. Nó:

- đặt `SealedAt`, chuyển `Sealed`
- **chụp `HeadSha`** của nhánh mặc định — số commit được chấm đóng băng từ đây
- bật snapshot Analytics và dựng hồ sơ minh chứng
- bộ còn `Draft` hoặc rỗng vẫn bị niêm phong, kèm cờ **tự finalize**
- thiếu tag bắt buộc → niêm phong kèm cờ **`IsIncomplete`**

> **`IsIncomplete` không phải một trạng thái.** Nó là thuộc tính của bản đã `Sealed`. UI phải vẽ badge
> **riêng**, không phải badge thay thế `Sealed`. Nhầm chỗ này là nhầm cả mô hình.

> **Lỗi GitHub không chặn niêm phong** (`NFR-10`). Mất mạng lúc chụp `HeadSha` thì bộ vẫn `Sealed`,
> chỉ là không có commit để chấm — và nhận định Industry sẽ thành *"thiếu bằng chứng"*, không thành lỗi.

### Không đợi được 5 phút?

Sửa `LockAt` về quá khứ qua API của SCH rồi đợi vòng job kế tiếp. **Đừng** `UPDATE` thẳng DB — bạn sẽ
đi vòng qua EF interceptor và mất dòng `AuditLogs`, tức là test trên một trạng thái mà hệ thống thật
không bao giờ tạo ra được.

### Khoá 1 đóng lại

| Ai | Mất quyền gì |
| --- | --- |
| Nhóm | Không sửa, không thêm, không xoá tài liệu (`BR-18`) |
| Nhóm | Không đổi commit được chấm — `HeadSha` đã chốt (`BR-19`) |

### Trao gậy

`Submissions.Id` + `SealedAt` + `HeadSha` → chặng 6 (khoá 2 đóng theo), chặng 7 (ANL đo đúng `HeadSha`,
AI đọc đúng bộ này), chặng 8 (hồ sơ minh chứng SCR-41).

---

## Chặng 6 — Trụ Internal của GVHD (**khoá 2**)

| | |
| --- | --- |
| **Vai** | GVHD `tungvt@` |
| **Màn** | SCR-35 `/sup/teams/{teamId}/internal?round={c11Id}` |
| **Nhận gậy** | Nhận định từ ch.2, niêm phong từ ch.5 |

> ⚠️ **Chặng này phải làm TRƯỚC chặng 5 niêm phong.** Khoá 2 đóng **ngay khi niêm phong**. Đọc theo
> thứ tự plan nhưng khi chạy thật thì ghi Internal trong lúc bộ minh chứng còn `Draft`.

### Làm gì

1. GVHD → **Đánh giá Internal**. Bảng dựng từ `ClaimDefinitions` của khung — dòng nào `Scope=Individual`
   thì có một dòng mỗi sinh viên.
2. Ghi từng ô. Ô không có số liệu thì tick **"Không có số liệu"**.
3. Vào **Điểm OGA** (`/sup/teams/{id}/internal`, mục OGA): nhập Report 1–6 cho 5 sinh viên.
4. Mở **Điều kiện cá nhân** — A3/S1/S2 tính lại mỗi lần đọc từ OGA và tỉ lệ dự họp (`FR-OBS-09`).

### Luật phải hiểu

> **Tick "Không có số liệu" phải XOÁ giá trị đã nhập khỏi payload.** Nếu gửi lên `unavailable: true`
> mà vẫn kèm số cũ, backend ghi một quan sát `Unavailable` **mang theo bằng chứng** — và chặng 10 sẽ
> coi trụ này là có bằng chứng. Đây là bug âm thầm nhất của cả luồng; frontend có unit test khoá nó
> (`obs-components.test.tsx`).

> **GVHD bị khoá sớm hơn hội đồng** (`BR-40`). Lý do không phải kỹ thuật: GVHD xem dashboard suốt kỳ,
> nên nếu được sửa sau khi niêm phong thì đánh giá của họ không còn độc lập với dữ liệu công cụ. Hội
> đồng ngược lại — bị che tới khoá 3 vì họ chỉ có 45 phút và dễ bị neo theo số.

### Bảng đóng góp

LDR khai (`PUT /rounds/{r}/teams/{t}/contributions`), GVHD xác nhận
(`POST .../contributions/confirm`). Tổng `sharePercent` phải đúng **100%**. Con số này đi vào chặng 7:
`declared_share_gap` là cảnh báo sớm so tỉ lệ khai với tỉ lệ commit thật.

### Trao gậy

`ClaimObservations` với `Source = Internal` → **trụ 1** của ma trận chặng 10.

---

## Chặng 7 — Hai nguồn Industry chạy ngầm

| | |
| --- | --- |
| **Vai** | Không ai — **job nền** |
| **Màn** | SCR-56 `/team/analytics` · SCR-36 `/sup/teams/{id}/analytics` — **bị che với hội đồng tới khoá 3** |
| **Nhận gậy** | `HeadSha` + `Submissions.Id` từ ch.5 |

### Hai đường, một trụ

```
TeamRepositories ──▶ RepoCommits ──▶ MetricValues ──┐
(đồng bộ mỗi 6 giờ)   RepoCommitFiles                │
                      RepoPullRequests               ├──▶ ClaimObservations
                                                     │     Source = Industry
Submissions ──▶ AiAssessmentRuns ──▶ AiClaimResults ─┘
(FR-AI-01)                           AiFindings
```

| | ANL | AI |
| --- | --- | --- |
| Chạy khi | mỗi 6 giờ + bấm tay | PM/GVHD bấm `POST /submissions/{id}/ai-runs` |
| Đo gì | commit, PR, độ phủ | đọc tài liệu, đối chiếu nhận định |
| Đổi thành quan sát qua | `Comparator` + `Threshold` của khung | `AiClaimResults` |
| Hỏng thì sao | `ANALYTICS_PROVIDER_UNAVAILABLE`, số cũ vẫn dùng | run `Failed` nhưng **HTTP vẫn 200** |

### Làm gì

1. PM hoặc GVHD → `/team/analytics` của SE105 → **Đồng bộ repository**.
   Bấm lần hai ngay: `429 REPOSITORY_SYNC_TOO_SOON` — **không phải lỗi**, màn hiện như ghi chú.
2. `POST /submissions/{id}/ai-runs`. Máy bạn chưa khai `Ai:ApiKey` nên sẽ trả
   `409 AI_PROVIDER_NOT_CONFIGURED` — **đúng mặc định dev**, không phải bug.
3. `GET /submissions/{id}/analytics-snapshot` ngay sau niêm phong →
   `ANALYTICS_SNAPSHOT_NOT_AVAILABLE`, nghĩa là *"đang chụp"*. Đợi ≤ 5 phút.

### Luật phải hiểu

> **Run `Failed` không làm hỏng mốc** (`BR-34`, `MSG-AI-01`). Nhận định mất trụ Industry sẽ được đối
> chiếu bằng hai trụ còn lại, và quan sát Industry thành *"thiếu bằng chứng"*. Không endpoint nào của
> AI trả `503`.

> **Analytics không bao giờ chấm và không bao giờ kết luận** (`BR-08`). Nó chỉ đưa số để hội đồng hỏi.

### Trao gậy

**Trụ 3** — nhưng **bị che**. Hội đồng gọi API lúc này nhận `403 FORBIDDEN_BEFORE_JUDGMENT_LOCK`. Đây
không phải lỗi phân quyền mà là *"chưa tới lúc"*, nên UI hiện màu trung tính chứ không hiện màu lỗi.

---

## Chặng 8 — 45 phút của hội đồng

| | |
| --- | --- |
| **Vai** | CNC — Chair `khoatm@`, Reviewer `halt@`, Secretary `thaonp@` |
| **Màn** | SCR-40 `/cnc/sessions` · SCR-42 `/cnc/sessions/{sessionId}` · SCR-41 `/cnc/sessions/{sessionId}/dossier` |
| **Nhận gậy** | `ReviewSessions.Id` (ch.4), workflow đã chốt (ch.3), hồ sơ minh chứng (ch.5) |

### Màn SCR-42 có 9 tab, theo đúng thứ tự một buổi chấm

| Tab | Ghi vào | Luật |
| --- | --- | --- |
| Điểm danh | `AttendanceRecords` | Phải đủ mọi thành viên mới đóng được phiên |
| Demo | `DemoIssues` + kết quả demo | Đúng danh sách workflow đã chốt ở ch.3 |
| Nhận định | `ClaimObservations` (External) | **Trụ 2** |
| Số đo | — (chỉ đọc) | Bị che tới khoá 3 |
| Biên bản | `SessionMinuteEntries` | Chair và Secretary sửa được mọi dòng |
| Ma trận · Điểm · AI · Quyết định | chặng 9–10 | Khoá rồi mới có nghĩa |

### Làm gì

1. Đăng nhập **Chair** `khoatm@` → **Buổi hội đồng của tôi** → mở phiên của SE105.
2. **Mở phiên** (`POST /review-sessions/{id}/open`) → `Scheduled` → `InProgress`.
3. Điểm danh đủ 5 sinh viên.
4. Tab **Demo**: ghi kết quả từng workflow, thêm một `DemoIssue` mức `LogicError`.
5. Tab **Nhận định**: ghi trụ External. Để trống vài ô để chặng 10 có xung đột thật mà xem.
6. Tab **Biên bản**: thêm vài dòng. Mở **cửa sổ thứ hai** đăng nhập `halt@` cùng phiên.

### Luật phải hiểu

> **Mốc nào khai vai `Chair` thì CHỈ Chair mở, khoá và đóng buổi** (`FR-OBS-10`). Council 1.1 có Chair,
> nên `halt@` bấm "Mở phiên" sẽ nhận `403 FORBIDDEN_ASSIGNMENT`. Review 1 và Review 2 **không** khai
> Chair (chỉ `Reviewer: 2`) nên ở hai mốc đó **mọi phản biện** đều mở được. Cùng một nút, hai hành vi,
> và khác biệt nằm ở **dữ liệu cấu hình** chứ không ở code.

> **Biên bản của người khác không tự hiện.** `FR-OBS-11` chưa có SignalR hub, nên màn tự nạp lại mỗi
> 5 giây. Ngưỡng 2 giây của `NFR-03` **chưa đạt** — đây là khuyết đã biết, đừng báo lỗi.

### Trao gậy

`ClaimObservations` với `Source = External` → **trụ 2**.

---

## Chặng 9 — Khoá đánh giá (**khoá 3**)

| | |
| --- | --- |
| **Vai** | Chair `khoatm@` |
| **Thao tác** | Một nút: **Khoá đánh giá** |

> Đây là **một lệnh đổi nghĩa cả màn hình**. Trước và sau nó, cùng một người, cùng một URL, thấy hai
> thứ khác nhau.

### Chuyện gì xảy ra

1. `ReviewSessions.JudgmentLockedAt` được đặt
2. **`ClaimObservations.InitialValue` được chụp** — mọi ô ghi tay đóng băng giá trị tại thời điểm này
3. Trụ Industry **mở ra** cho hội đồng
4. `TriangulationAlgorithm` (TRI-2) bắt đầu tính `ClaimResults`

### Bảng trước/sau — đây là spec UI, không phải ghi chú

| Màn / dữ liệu | **Trước** khoá | **Sau** khoá |
| --- | --- | --- |
| Tab Nhận định | Ghi được | Sửa được nhưng **giữ `InitialValue`** và **bắt buộc ghi chú** |
| Tab Ma trận | **Không có cột Industry** | Đủ ba cột |
| Tab AI | Chỉ thấy `status` của run | Đọc đủ kết quả, xác nhận / bác bỏ được |
| SCR-56 Analytics của nhóm đang chấm | **403** | Xem đầy đủ |
| SCR-41 phần Industry | Bị che | Hiện |

> **Đây là defect theo `NFR-05` nếu làm sai:** backend **không được trả** quan sát `Source = Industry`
> cho thành viên hội đồng khi `JudgmentLockedAt` còn `null`. Mở DevTools và **kiểm chính payload** —
> thấy số Industry trước khi khoá thì báo backend, đừng chỉ `display: none` ở frontend.
>
> Hệ quả thiết kế: trước khi khoá, cột Industry **không có dữ liệu để ẩn**. UI đúng là "chưa có cột,
> hiện lời giải thích", không phải "tải về rồi làm mờ".

### Một bất đối xứng cố ý

| | Thấy kết quả AI khi nào |
| --- | --- |
| GVHD | **Ngay** — trụ của họ đã đóng từ lúc niêm phong (`BR-40`), không còn gì để neo |
| Hội đồng | **Sau khoá 3** (`BR-31`) |

`AiAccess` hiện thực bất đối xứng này ở **một chỗ duy nhất**; không handler nào được viết lại.

### Kiểm

```
GET /review-sessions/{id}/triangulation-matrix   (token khoatm@)
   trước khoá → ô Industry có masked:true, mọi giá trị null
   sau  khoá → đủ ba trụ
GET /teams/{se105}/analytics                     (token khoatm@)
   trước khoá → 403 FORBIDDEN_BEFORE_JUDGMENT_LOCK
   sau  khoá → 200
```

---

## Chặng 10 — Ba trụ gặp nhau rồi ra quyết định

| | |
| --- | --- |
| **Vai** | CNC |
| **Màn** | SCR-42, tab **Ma trận** → **Quyết định** |
| **Nhận gậy** | Ba trụ |

### 10.1 Ma trận đối chiếu

Mỗi dòng là một `ClaimDefinition`, mỗi cột là một trụ. `TriangulationAlgorithm` ở tầng Domain — **thuần,
có test riêng** — cho ra `ClaimResults` với một trong các trạng thái:

| Trạng thái | Nghĩa | Hội đồng làm gì |
| --- | --- | --- |
| Đồng thuận | Ba trụ nói cùng một thứ | Không phải làm gì |
| **Xung đột** | Các trụ nói khác nhau | **Phải chốt** giá trị cuối kèm ghi chú |
| Thiếu bằng chứng | Trụ vắng mặt | Đối chiếu bằng các trụ còn lại |

> **Chốt xung đột phải chọn GIỮA các giá trị mà các trụ đã ghi** — không được thêm giá trị mới
> (`RESOLUTION_VALUE_OUT_OF_RANGE`). Hội đồng chọn giữa các bằng chứng, không sáng tác bằng chứng.

### 10.2 Gợi ý kết luận — chỗ ngược trực giác nhất

`Council 1.1` có `OutcomeMode = ClaimCeiling`: hệ thống tính **mức trần xấu nhất** trong các nhận định
không đạt, ra một **gợi ý**.

```
Pass  ──▶  PassWithRevisions  ──▶  RetakeDefense2  ──▶  Redo
 tốt ◀─────────────────────────────────────────────────▶ xấu
```

> ### `BR-28` — hội đồng chọn **bằng hoặc xấu hơn** gợi ý, **không bao giờ tốt hơn**
>
> Chọn xấu hơn thì **bắt buộc ghi lý do**. Backend chặn qua `DecisionWriteGuard` — **cửa duy nhất** ép
> `BR-28`, `BR-32`, `BR-35`. Giao diện cũng không được bày ra lựa chọn sẽ bị từ chối: dropdown phải
> **cắt bỏ** mọi mức tốt hơn gợi ý.
>
> Thử sai cho biết: gọi thẳng API chọn mức tốt hơn → `OUTCOME_BETTER_THAN_SUGGESTED`.

### 10.3 Vòng đời quyết định

```
          tạo                gửi duyệt            mọi thành viên ký         công bố
Draft ──────────▶ Draft ──────────────▶ PendingApproval ──────────▶ Approved ──────▶ Published
                     ▲                        │
                     └────── từ chối ─────────┘
                        xoá SẠCH mọi chữ ký
```

| Bước | Endpoint | Luật |
| --- | --- | --- |
| Tạo | `POST /review-sessions/{id}/decision` | Mỗi nhóm **đúng một** quyết định mỗi mốc |
| Sửa nháp | `PATCH /decisions/{id}` | Hết nháp là hết sửa |
| Gửi duyệt | `POST /decisions/{id}/submit-for-approval` | **Mọi** thành viên phải có kết luận (`BR-35`) — thiếu một người là `STUDENT_OUTCOMES_INCOMPLETE` |
| Duyệt | `POST /decisions/{id}/approve` | Đủ chữ ký mới sang `Approved` (`BR-09`) |
| Từ chối | `POST /decisions/{id}/reject` | **Bắt buộc nhận xét** — nó xoá sạch chữ ký, nhận xét là thứ duy nhất nói cho hội đồng biết phải sửa gì |
| Công bố | `POST /decisions/{id}/publish` | Từ đây sinh viên đọc được |

### 10.4 Kết luận của từng sinh viên

`DecisionStudentOutcomes` — và **kết luận của sinh viên không được tốt hơn kết luận của nhóm**
(`STUDENT_OUTCOME_BETTER_THAN_TEAM`).

### Làm gì

1. Tab **Ma trận**: chốt mọi xung đột.
2. Tab **Quyết định**: tạo nháp, viết biên bản, chọn kết luận nhóm, điền kết luận từng sinh viên.
3. Thêm vài **mục cần xử lý** (`ActionItems`) — chặng 12 sẽ dùng.
4. Gửi duyệt → đăng nhập từng thành viên hội đồng ký → công bố.
5. **Thử từ chối một lần** để thấy chữ ký bị xoá sạch.

### Trao gậy

`MilestoneDecisions` đã `Published` + `DecisionStudentOutcomes` + `ActionItems` → chặng 11 và 12.

---

## Chặng 11 — Kết quả tới tay sinh viên

| | |
| --- | --- |
| **Vai** | SV `kienndse182121@` · PM |
| **Màn** | SCR-57/58 `/team/results` · SCR-05 `/notifications` · SCR-27 `/pm/progress` · SCR-28 `/pm/research-export` |

### Làm gì

1. SV → **chuông thông báo**: có `DecisionPublished`.
2. SV → **Kết quả của tôi**: kết luận nhóm, kết luận của chính mình, mục cần xử lý, hạn phản hồi.
3. PM → **Tiến độ mốc**: sáu nhóm số của `FR-RPT-01` đã đổi.
4. PM → **Xuất báo cáo**: `POST /reports/round-summary` → poll → tải file.

### Luật phải hiểu

> **`GET /me/results` trả mảng rỗng là câu trả lời HỢP LỆ** (`BR-23`), không phải lỗi. Chưa mốc nào
> công bố thì rỗng.

> **Không lộ điểm của từng thành viên hội đồng** (`FR-RPT-03`). `MyScoreComponent` chỉ có
> `averageScore` — không `minScore`, không `maxScore`, không `scorerCount`. Với hội đồng hai người thì
> min và max **chính là** hai điểm đó.

> **Thư không tới hộp thư là bình thường ở máy dev.** `Email:SmtpHost` trống →
> `LoggingEmailSender` in nội dung ra console. Và hàng đợi gửi lại **chưa có**: một đợt SMTP chết là
> một đợt thư mất. Bù lại, 5 trong 11 sự kiện có đường thứ hai qua `Notifications` — chuông vẫn kêu.

---

## Chặng 12 — Cái gì chuyền sang mốc sau

| | |
| --- | --- |
| **Vai** | LDR · GVHD · PM |
| **Màn** | SCR-58 · SCR-34 · SCR-29 `/pm/carry-over` |

### 12.1 Mục cần xử lý — vòng phản hồi

```
Hội đồng tạo ──▶ Open ──▶ nhóm trả lời ──▶ Submitted ──▶ GVHD/phản biện xác minh
                                                              │
                                                    ┌─────────┴─────────┐
                                                 Verified          Rejected
                                                                 (phải trả lời lại)
```

Mỗi dòng **Record of Changes** của phiếu đăng ký gắn với mục đã gây ra nó —
`RegistrationFormChanges.ReasonActionItemId`. Đó là cách hệ thống trả lời được câu *"vì sao nhóm sửa
chỗ này"* sáu tháng sau.

### 12.2 Chuyển sang Council 2

```
GET  /rounds/{c2Id}/carry-over-candidates
POST /rounds/{c2Id}/carry-overs
```

Chuyển theo **hạng mục**, không theo nhóm: mỗi dòng mang `sourceDecisionId`, `itemCode`, lý do, và
**phiên bản khung đã dùng** — để Council 2 đọc tiêu chí từ đúng bộ ngưỡng của quyết định gốc.

### ⚠️ Chỗ tắc trong môi trường demo

| | |
| --- | --- |
| **Hiện tượng** | `/pm/carry-over` báo *"Kỳ chưa có mốc Council 2"* |
| **Vì sao** | Seed chỉ có 3 mốc. Mốc `SecondDefense` cần khung loại `SecondDefense` đã publish — mà `SE-DEFENSE-1.2` **chưa được seed** |
| **Gỡ thế nào** | PM tạo khung mới (`POST /frameworks` → `PUT .../score-components` → publish), rồi tạo mốc. Chỉ làm khi cần test riêng phần này |
| **Căn cứ** | Report 3 §5.4 #3 — bộ thành phần điểm còn chờ GVHD chốt |

Hệ quả: **Council 1.2 và Council 2 chưa chạy được end-to-end**. Chặng 12 đọc để hiểu mô hình; phần
chạy thật dừng ở Council 1.1.

---

## Phụ lục A — Ba khoá, kiểm riêng

Nếu chỉ có 30 phút, test đúng ba thứ này. Vi phạm một khoá là **làm tam giác hoá thành giả**.

| | Khoá | Đóng lúc | Chặn ai | Kiểm nhanh |
| --- | --- | --- | --- | --- |
| 1 | Niêm phong | `LockAt` | Nhóm sửa tài liệu / đổi commit | Sau `Sealed`, `POST .../artifacts` → phải bị chặn |
| 2 | Trụ Internal | ngay khi niêm phong | **GVHD** sửa đánh giá của mình | Sau `Sealed`, `PUT .../internal-judgments` (token `tungvt@`) → phải bị chặn |
| 3 | Đánh giá ban đầu | `JudgmentLockedAt` | **Hội đồng** thấy trụ Industry | Trước khoá, `GET /teams/{id}/analytics` (token Chair) → `403` |

> Khoá 2 và khoá 3 **ngược chiều nhau nhưng cùng mục đích**: không ai được chỉnh trụ của mình sau khi
> đã nhìn thấy trụ khác.

---

## Phụ lục B — Ma trận allow/deny của `NFR-05`

Mỗi endpoint kiểm **hai lớp**. Test một lớp là chưa test gì.

| Mã 403 | Nghĩa | Ví dụ dựng được từ plan này |
| --- | --- | --- |
| `FORBIDDEN_ROLE` | Sai role tài khoản | SV gọi `POST /rounds/{id}/schedule/publish` |
| `FORBIDDEN_ASSIGNMENT` | Đúng role, sai phân công | `halt@` (Reviewer) bấm **Mở phiên** ở mốc có Chair · `baopq@` sửa Internal của nhóm không phải của mình · thành viên không phải leader sửa phiếu |
| `FORBIDDEN_BEFORE_JUDGMENT_LOCK` | Đúng cả hai lớp, **sai thời điểm** | Chair đọc Analytics trước khoá 3 |

Mã thứ ba **không phải lỗi phân quyền** mà là *"chưa tới lúc"*. Giao diện hiện nó màu trung tính kèm
đồng hồ, không hiện màu đỏ — và đó là yêu cầu, không phải thẩm mỹ.

**Mỗi chức năng test cả hai chiều**: một ca cho phép, một ca từ chối, cho **từng** role liên quan.

---

## Phụ lục C — Triệu chứng → chỗ cần xem

| Triệu chứng | Gần như chắc là | Xem ở đâu |
| --- | --- | --- |
| Không nhóm nào, không mốc nào | `Seed:DemoData` chưa bật, hoặc DB đã có kỳ `FA26` từ trước | `appsettings.Development.json`; drop DB rồi chạy lại |
| App không khởi động | `Jwt:SigningKey` < 32 ký tự | log console |
| `401 INVALID_CREDENTIALS` với tài khoản đúng | Khoá tạm 15 phút sau 5 lần sai | Đợi, hoặc dùng tài khoản khác. **Đừng thử sai trên Admin của bạn** |
| `429 RATE_LIMITED` | > 30 request login/phút/IP | Đợi 1 phút |
| Bộ minh chứng không tự niêm phong | Job 5 phút chưa tới lượt, hoặc `LockAt` còn ở tương lai | `GET .../submission` xem `LockAt` |
| `ANALYTICS_SNAPSHOT_NOT_AVAILABLE` | Snapshot chạy bằng job, không đẩy ngay | Đợi ≤ 5 phút |
| `409 AI_PROVIDER_NOT_CONFIGURED` | `Ai:ApiKey` trống — **mặc định ở dev** | Điền khoá nếu cần test luồng AI thật |
| Cột Industry trống trơn | Chưa khoá đánh giá (`BR-31`) | Đúng thiết kế |
| Không bấm được "Mở phiên" | Mốc có vai `Chair`, bạn không phải Chair | `GET /rounds/{id}/council-roles` |
| Biên bản người khác không tự hiện | `FR-OBS-11` chưa có SignalR hub | Khuyết đã biết, F5 |
| Không tạo được mốc Council 2 | Khung `SE-DEFENSE-1.2` chưa seed | Chặng 12 |
| Thư không tới | `Email:SmtpHost` trống | Đọc nội dung thư ở log console |

---

## Nguồn tra khi cần đào sâu

| Cần gì | Đọc gì |
| --- | --- |
| Đặc tả một function | `docs/srs/1x-`/`2x-fr-<module>.md` — đọc **cả cột Acceptance criteria** |
| Hợp đồng HTTP của một endpoint | `docs/api/<module>.md` |
| Bảng, cột, khoá nghiệp vụ | `docs/reports/Report4_Software_Design_Document.md` §2 |
| 42 quy tắc nghiệp vụ | `docs/srs/31-business-rules.md` |
| Luồng nhìn từ frontend | `docs/design/frontend-flows.md` §3, §4, §6 |
| **Mã SCR ↔ route ↔ quyền từng vai** | `docs/design/frontend-flows.md` §7 — **bảng 44 màn là căn cứ**, số SCR trong plan này lấy từ đó |
| Test theo từng module | `docs/plans/be-manual-test-plan.md` |
| Test case frontend của AI/TRI/RPT | `docs/plans/fe-ai-tri-rpt-test-cases.md` |
