# TriAssess — Flow của hệ thống, nhìn từ phía Frontend

> **File này không thêm thông tin mới.** Nó gom các chỗ rời rạc trong tài liệu lại thành *đường đi của
> người dùng*, để khi dựng một màn hình bạn biết màn đó nằm ở đâu trong chuỗi, ai ghi được gì, và lúc nào
> dữ liệu mới xuất hiện. **Khi file này lệch tài liệu gốc thì tài liệu gốc đúng:**
>
> | Cần gì | Đọc gốc ở |
> | --- | --- |
> | Sitemap, mô tả màn, phân quyền màn | SRS §3.1.1–3.1.3 (`docs/srs/04-screens.md`) |
> | Tiêu chí chấp nhận của một function | SRS §3 (`docs/srs/1x-`/`2x-fr-<module>.md` — tìm `FR-xxx-nn`, đọc cả cột *Acceptance criteria*) |
> | Vòng đời mốc, 5 mốc, ba khoá | SRS §5.5 (`docs/srs/35-assessment-model.md`) |
> | Trạng thái của entity | SRS §3.1.5 (`docs/srs/06-erd-conceptual.md`) |
> | Request / response thật | `docs/api/README.md` rồi `docs/api/<module>.md` |

---

## 1. Ba luật nền — áp cho mọi màn hình

### 1.1 `/privacy-notice` là màn chặn, không phải màn tuỳ chọn

Sau khi có token, **mọi** request khác đều trả `403 PRIVACY_NOTICE_REQUIRED` cho tới khi người dùng xác nhận
**phiên bản thông báo hiện hành** (`BR-38`). Khi Admin đăng phiên bản mới, người đã xác nhận bản cũ **bị chặn
lại**. Nên:

- Router không được cho đi đâu khác ngoài `/privacy-notice` khi state nói là chưa xác nhận.
- Interceptor của `api-client` bắt `PRIVACY_NOTICE_REQUIRED` ở **bất kỳ** request nào và điều hướng về đó —
  kể cả giữa phiên, vì bản mới có thể được đăng khi người dùng đang mở app.
- Miễn trừ duy nhất phía server: `/auth/logout`.

### 1.2 Phân quyền hai lớp — ẩn nút là tiện lợi, không phải bảo mật

| Lớp | Câu hỏi | Dữ liệu FE đọc | Mã lỗi khi sai |
| --- | --- | --- | --- |
| 1. Account role | Vào được **khu** nào? | `roles` của `GET /auth/me` | `FORBIDDEN_ROLE` |
| 2. Assignment | Làm việc với **nhóm / mốc / vai** nào? | `assignments` của `GET /auth/me` | `FORBIDDEN_ASSIGNMENT` |
| 3. Khoá (riêng trụ Industry) | Lượt review đã khoá chưa? | `JudgmentLockedAt` của lượt | `403` theo `BR-31` |

Role là **thẻ ra vào toà nhà**; assignment là **chìa khoá từng phòng**. Có role `Lecturer` không có nghĩa là
chấm được mọi nhóm. **Ba mã 403 phải có ba thông điệp khác nhau trên giao diện** — dùng "Bạn không có quyền"
cho cả ba là một defect về trải nghiệm, vì cách xử lý của người dùng khác nhau: sai role thì đổi tài khoản,
sai phân công thì liên hệ PM, chưa khoá thì chờ.

Thứ tự server kiểm, và cũng là thứ tự FE nên đoán khi debug:
`401` → `ACCOUNT_INACTIVE` → `PRIVACY_NOTICE_REQUIRED` → `FORBIDDEN_ROLE` → `FORBIDDEN_ASSIGNMENT`.

### 1.3 Envelope cố định

Thành công luôn là `{ success, data, meta }`, phân trang ở `meta.pagination`. Lỗi là RFC 9457 kèm `code` và
`source`. Interface dùng chung ở `docs/api/README.md` §1.8 và đã có trong `src/types/api.ts`.
Endpoint chạy lâu trả `202` + `{ id, status }` → **poll** endpoint `GET` tương ứng tới khi `status` khác
`Processing` (import là ca duy nhất đang dùng).

---

## 2. Khung xương điều hướng — 5 khu

Sidebar chia theo **khu**, mỗi khu gắn với một account role. Một người giữ nhiều role thì thấy nhiều khu.

```text
/login ──► /privacy-notice ──► /  (Home, nội dung theo role)
                                 ├── /account, /notifications        ← mọi người
                                 ├── /admin/*     ← Admin          (kỹ thuật)
                                 ├── /pm/*        ← ProgramManager (nghiệp vụ)
                                 ├── /me/*        ← Lecturer       (lịch cá nhân)
                                 ├── /sup/*       ← Lecturer + assignment TeamSupervisors
                                 ├── /cnc/*       ← Lecturer + assignment CouncilMembers
                                 └── /team/*      ← Student
```

**Ranh giới Admin ↔ Program Manager là chỗ hay làm sai nhất.** Admin giữ cấu hình **kỹ thuật** (tài khoản,
role, tag tài liệu, khuôn slot, bật/tắt AI, audit log). Program Manager giữ cấu hình **nghiệp vụ** (kỳ, mốc,
khung đánh giá, ngưỡng, ma trận điểm, xếp lịch, công bố lịch). Tài liệu cũ trong `docs/archive/` giao khung đánh
giá cho Admin — **sai**, phiếu v1.1 đã chuyển cho PM.

`/sup/*` và `/cnc/*` đều là role `Lecturer`; thứ phân biệt là **assignment**. Cùng một giảng viên có thể là
GVHD của nhóm A và thành viên hội đồng của nhóm B — và `BR-02` bảo đảm **không bao giờ** là cả hai cho cùng
một nhóm. Sidebar nên hiện khu `/sup` khi `assignments.supervisedTeams` không rỗng, khu `/cnc` khi
`assignments.councilMemberships` không rỗng (hiện backend còn trả mảng rỗng cho `councilMemberships` — xem §8).

---

## 3. Flow trục chính: vòng đời một mốc

**Cả 5 mốc chạy đúng một quy trình** (SRS §5.5). Thứ khác nhau giữa các mốc là **dữ liệu** (khung đánh
giá, vai hội đồng, tài liệu bắt buộc, cách ra kết quả), **không phải luồng**. Dựng UI một lần, tái dùng cho
cả 5 mốc — đừng viết `if (milestone === 'Council 1.1')`.

| Bước | `Milestone.Status` | Ai làm | Màn hình | Function |
| --- | --- | --- | --- | --- |
| 0. Cấu hình | `Draft` | PM | SCR-22, SCR-23 | `ACD-04`, `ACD-09`, `SCH-02` |
| 1. Xếp lịch | `SlotRegistration` → `Scheduling` | LEC khai lịch rảnh · LDR khai slot nhóm · PM xếp & **công bố** | SCR-30, SCR-52, SCR-24, SCR-25, SCR-26 | `SCH-03`…`SCH-10` |
| 2. Nộp & niêm phong | `Submission` | LDR tải tài liệu, finalize · job niêm phong tại `LockAt` | SCR-53, SCR-54 | `EVD-01`…`EVD-05`, `EVD-08`, `OBS-08` |
| 3. Ghi phán định | `Reviewing` | **GVHD ghi Internal trước niêm phong** · hội đồng mở lượt, điểm danh, demo, lỗi, External, biên bản | SCR-35, SCR-41, SCR-42 | `OBS-01`…`OBS-07`, `OBS-10`, `OBS-11` |
| 4. **Khoá** rồi lộ bằng chứng công cụ | `Reviewing` | Chủ tịch khoá → chụp `InitialValue` → hiện trụ Industry, tính TRI-2 | SCR-42 | `OBS-10`; `TRI-01`, `TRI-02`; `AI-01`…`AI-04`; `ANL-03` |
| 5. Xử lý xung đột | `Reviewing` | Hội đồng chốt giá trị cuối kèm ghi chú | SCR-42 tab ma trận | `TRI-03`, `TRI-04` |
| 6. Duyệt & công bố | `Reviewing` → `Closed` | Soạn quyết định, duyệt, công bố; mục cần xử lý; chấm điểm (mốc bảo vệ); chuyển hạng mục | SCR-42, SCR-57, SCR-58, SCR-29 | `TRI-05`…`TRI-09`, `TRI-13`, `TRI-14`, `REG-09` |

**Hai điểm FE hay bỏ sót ở bước 1 và 2:**

- **Xếp lịch không phụ thuộc việc nộp tài liệu** (`FR-SCH-05` `[v1.1]`). Mọi nhóm của mốc đều được xếp, kể cả
  nhóm chưa tải lên gì. Lịch được công bố **trước** cửa sổ nộp. Đừng thiết kế UI kiểu "nộp đủ mới thấy lịch".
- Thiếu tài liệu bắt buộc **không chặn** niêm phong — bản `Sealed` chỉ mang cờ `IsIncomplete` (`[v1.1]`).
  `IsIncomplete` **không phải một trạng thái**, nó là thuộc tính của bản đã niêm phong. Badge riêng, không
  phải badge thay thế `Sealed`.

### 3.1 Chuỗi 5 mốc và cái gì chuyền sang mốc sau

Mốc không khai `MilestoneType` để quyết định luồng, mà khai **`OutcomeMode`** — *"mốc này ra kết quả bằng cách
nào"*. Đây là thứ UI phải đọc để biết hiện cái gì ở bước 6:

| Mốc Fall 2026 | `MilestoneType` | `OutcomeMode` | Bước 6 hiện gì |
| --- | --- | --- | --- |
| Review 1 | `ScopeReview` | `None` | Biên bản + mục cần xử lý. **Không có kết luận** (`BR-27`) — đừng vẽ badge Đạt/Không đạt |
| Review 2 | `DesignReview` | `None` | Biên bản + mục cần xử lý + **chốt danh sách demo workflow** |
| Council 1.1 | `EligibilityCommittee` | `ClaimCeiling` | Kết luận **gợi ý** = mức trần xấu nhất; hội đồng chọn bằng hoặc xấu hơn |
| Council 1.2 | `DefenseCommittee` | `ScoreMatrix` | **Bảng điểm** từng sinh viên + kết quả cuối |
| Council 2 | `SecondDefense` | Theo mốc nguồn: `ClaimCeiling` sau 1.1, `ScoreMatrix` sau 1.2 | Kết quả cuối cho **các hạng mục đã chuyển** |

**Bốn kết luận, thứ tự từ tốt tới xấu:** `Pass` → `PassWithRevisions` → `RetakeDefense2` → `Redo`.

Quy tắc **"mức thấp nhất"** (`BR-28`) là chỗ ngược trực giác nhất của hệ thống: hội đồng chọn **bằng hoặc xấu
hơn** gợi ý, **không bao giờ tốt hơn**. Chọn xấu hơn thì bắt buộc có ghi chú. Backend chặn, nhưng UI không
nên bày ra lựa chọn sẽ bị từ chối — dropdown kết luận phải **cắt bỏ** các mức tốt hơn gợi ý.

```text
Review 1 ──► Review 2 ──► Council 1.1
                              │
          ┌──────────────┬────┴────────┬──────────────┐
        Pass    PassWithRevisions  RetakeDefense2   Redo
          │              │               │            │
          │     theo dõi hạn sửa         │      không bảo vệ kỳ này
          │     ┌────────┴────┐          │
          │  Completed      Failed       │
          │     │             └─► Redo   │
          ▼     ▼                        ▼
      Council 1.2                    Council 2
          │                              ▲
     ┌────┴────┐                         │
   Pass   RetakeDefense2 ────────────────┘
     │
 Kết quả cuối
```

Cái gì thật sự chuyền sang mốc sau (`FR-TRI-14`, SRS §5.5) — UI của mốc sau phải đọc lại được:

| Từ | Sang | Cái gì |
| --- | --- | --- |
| Review 1 | Review 2 | Mục cần xử lý → nhóm phản hồi → GVHD/phản biện xác nhận; mỗi dòng Record of Changes gắn với mục đã gây ra nó |
| Review 2 | Council 1.1 | **Danh sách demo workflow đã chốt** — chốt đúng lúc quyết định Review 2 được công bố |
| Review 1–2 | Council 1.1 | Sổ use case, bảng đóng góp, điểm OGA Report 1–6 |
| Council 1.1 | Council 1.2 | Nhóm `Pass`/`PassWithRevisions` đã `Completed`; **sinh viên `Redo` không vào 1.2** |
| Council 1.1, 1.2 | Council 2 | Hạng mục không đạt + chuỗi minh chứng + **phiên bản khung đã dùng** |
| Mọi mốc | Mãi sau | `FrameworkId` + `FrameworkVersion` của từng quyết định — kết quả cũ vẫn giải thích được |

Màn SCR-03 (Home) nên hiện chuỗi này thành **stepper 5 bước** với trạng thái từng mốc; đây là chỗ sinh viên
nhìn đầu tiên mỗi lần vào.

---

## 4. Ba khoá — dòng thời gian của quyền xem

Đây là **bất biến quan trọng nhất** của hệ thống. Vi phạm một khoá là làm tam giác hoá thành giả.

| Khoá | Thời điểm | Khoá ai khỏi làm gì |
| --- | --- | --- |
| 1. **Niêm phong** | `LockAt` của nhóm | Nhóm không sửa tài liệu, không đổi commit được chấm (`BR-18`, `BR-19`) |
| 2. **Trụ Internal** | ngay khi niêm phong | **GVHD** không sửa được đánh giá Internal của mình nữa (`BR-40`) |
| 3. **Đánh giá ban đầu** | `JudgmentLockedAt` của lượt | Trước đó hội đồng **không thấy** bằng chứng Industry; sau đó thấy đủ nhưng mọi sửa đổi đều giữ `InitialValue` (`BR-31`) |

Khoá 2 và khoá 3 ngược chiều nhau nhưng cùng một mục đích: **không ai được chỉnh trụ của mình sau khi nhìn
thấy trụ khác.** GVHD bị khoá sớm vì họ xem dashboard suốt kỳ (có chủ ý, formative); hội đồng được xem
dashboard muộn vì họ chỉ có 45 phút và dễ bị neo theo công cụ.

**Bảng này là spec UI, không phải ghi chú** — cùng một màn, cùng một người, khác giao diện trước và sau khoá 3:

| Màn / dữ liệu | Hội đồng **trước** `JudgmentLockedAt` | **Sau** khi khoá |
| --- | --- | --- |
| SCR-42 tab Judgments | Ghi được đánh giá External | Sửa được, nhưng **giữ `InitialValue`** và **bắt buộc ghi chú** |
| SCR-42 tab Ma trận tam giác hoá | **Ẩn cột Industry** | Hiện đủ ba cột |
| SCR-42 kết quả AI | Chỉ thấy trạng thái run (`Queued`/`Running`/`Succeeded`/`Failed`) | Đọc đủ kết quả + phát hiện; xác nhận / bác bỏ được |
| SCR-56 Analytics của nhóm đang chấm | **403** | Xem đầy đủ |
| SCR-41 phần Industry của dossier | Bị che | Hiện |

> **Lỗi hay gặp, và là defect theo `NFR-05`:** FE ẩn cột nhưng API vẫn trả dữ liệu về. Backend **không được
> trả** quan sát `Source = Industry` cho thành viên hội đồng khi `JudgmentLockedAt` còn `null`. Khi dựng
> SCR-41 và SCR-42, hãy mở DevTools và **kiểm chính payload** — nếu thấy số liệu Industry trước khi khoá thì
> báo backend, đừng chỉ `display: none`.
>
> Hệ quả thiết kế: trước khi khoá, cột Industry **không có dữ liệu để ẩn**. Đừng dựng UI kiểu "fetch rồi blur"
> — hãy dựng kiểu "chưa có cột, hiện placeholder giải thích vì sao".

Chấm điểm ở Council 1.2 (`FR-TRI-13`) đứng **sau khoá 3**, cùng lý do: điểm không được neo theo bằng chứng
công cụ.

---

## 5. Hành trình từng vai

### 5.1 Sinh viên — Leader (`LDR`) ghi, Member (`MEM`) xem

Toàn bộ khu `/team/*`. **Chỉ leader ghi**; member thấy đúng các màn đó ở chế độ đọc. Đây là một quy tắc duy
nhất, nên tốt nhất là một guard dùng chung, không rải `isLeader &&` khắp component.

```text
/team/registration  (SCR-50)  khai phiên bản phiếu đăng ký, Record of Changes, gửi GVHD duyệt
        │  khi PM chốt baseline v1.0 → phạm vi đóng băng
        ▼
/team/declarations  (SCR-51)  sổ use case, demo workflow, bảng đóng góp (tổng = 100%)
        │  Review 2 công bố → demo workflow bị CHỐT, không sửa được nữa
        ▼
/team/repository    (SCR-54)  đăng ký repository GitHub      ─┐
/team/availability  (SCR-52)  khai đúng RequiredTeamSlots     ─┤ trước mỗi mốc
/team/evidence      (SCR-53)  tải tài liệu theo tag, finalize ─┘
        │  LockAt → job niêm phong (khoá 1). Sau đây không sửa được gì.
        ▼
/team/traceability  (SCR-55)  tính năng → use case → workflow → kết quả demo  (MEM cũng ghi được)
/team/analytics     (SCR-56)  commit theo tuần, đóng góp thực so với khai
        │  quyết định được công bố
        ▼
/team/results       (SCR-57)  kết luận nhóm + kết luận của chính mình (BR-23)
/team/action-items  (SCR-58)  phản hồi mục cần xử lý kèm minh chứng, chờ xác nhận
```

Hai chỗ UI phải nói rõ bằng chữ, không chỉ bằng icon:

- **SCR-53 trước khi finalize**: niêm phong là **bất biến**. Nút "Niêm phong" cần modal xác nhận, và phải nói
  rõ thiếu tài liệu bắt buộc thì vẫn niêm phong nhưng hồ sơ bị đánh dấu `IsIncomplete`.
- **SCR-57**: sinh viên chỉ xem được kết luận của **nhóm mình và chính mình**, không xem của bạn cùng nhóm.

### 5.2 GVHD (`SUP`) — role `Lecturer` + assignment `TeamSupervisors`

```text
/sup/teams                            (SCR-32)  nhóm mình hướng dẫn + cảnh báo sớm + điều kiện cá nhân
   ├── :id/registration               (SCR-33)  duyệt phiên bản phiếu đăng ký
   ├── :id/declarations               (SCR-34)  xác nhận sổ use case và bảng đóng góp của nhóm
   ├── :id/internal/:roundId          (SCR-35)  ghi phán định Internal + nhập điểm OGA Report 1–7
   │        ▲ PHẢI xong TRƯỚC khi nhóm bị niêm phong — sau đó read-only vĩnh viễn (BR-40)
   └── :id/analytics                  (SCR-36)  dashboard repository, xem suốt kỳ (có chủ ý)
/frameworks/:id/history               (SCR-19)  chỉ đọc — bộ tiêu chí mình sắp chấm theo
/me/availability/:roundId, /me/schedule  (SCR-30, SCR-31)
```

**SCR-35 là màn có áp lực thời gian cao nhất của GVHD** và UI phải phản ánh điều đó: đếm ngược tới `LockAt`,
cảnh báo khi còn nhận định chưa ghi, và sau khi niêm phong thì chuyển sang read-only kèm giải thích *vì sao*
(không phải "bạn không có quyền" — mà "đánh giá đã niêm phong lúc …, theo `BR-40`").

### 5.3 Thành viên hội đồng (`CNC`) — role `Lecturer` + assignment `CouncilMembers`

```text
/cnc/sessions                (SCR-40)  các buổi mình được xếp, kèm vai (Chủ tịch / Phản biện / Thư ký)
   └── :id/dossier           (SCR-41)  nghiên cứu trước buổi: CHỈ bản đã Sealed; phần Industry bị che
       └── :id               (SCR-42)  không gian chấm 45 phút  ← MÀN QUAN TRỌNG NHẤT
```

### 5.4 Program Manager (`PM`) — chủ cấu hình nghiệp vụ

```text
/pm/terms       (SCR-15)  kỳ học, hạn chốt baseline, 7 phần điểm OGA
/pm/imports     (SCR-20)  import giảng viên, rồi nhóm & sinh viên  (không có tự đăng ký — BR-06, BR-20)
/pm/teams       (SCR-21)  nhóm của kỳ, nhóm thiếu leader / thiếu GVHD
/pm/frameworks  (SCR-17 → SCR-18)  soạn nhận định, nguồn, chuẩn tham chiếu, thành phần điểm → publish
/pm/milestones  (SCR-22 → SCR-23)  chuỗi mốc, clone từ kỳ trước, cấu hình & chuyển trạng thái mốc
/pm/rooms       (SCR-24)  phòng (vô hiệu hoá, không xoá)
/pm/schedule/:roundId        (SCR-25)  chạy xếp lịch pha 1, so sánh các lần chạy, áp dụng
   └── /board                (SCR-26)  sửa thủ công, huỷ lượt, thay thành viên hội đồng
/pm/progress/:roundId        (SCR-27)  dashboard tiến độ mốc
/pm/carry-over/:roundId      (SCR-29)  chuyển hạng mục không đạt sang Council 2
/pm/exports                  (SCR-28)  tổng hợp mốc, bộ dữ liệu nghiên cứu ẩn danh
```

Hai chỗ UI phải khoá cứng:

- **Khung đã `Published` là chỉ đọc** (`BR-21`). Muốn sửa thì tạo **phiên bản mới**. Nếu UI để nút Sửa sáng
  trên khung đã publish, người dùng sẽ bấm rồi nhận lỗi — hãy đổi thành nút "Tạo phiên bản mới".
- **Xếp lịch có hai pha**: pha 1 giải ràng buộc về **con người**, pha 2 gán **phòng** — vì phòng thường được
  cấp sau (`BR-16`). UI đừng gộp hai pha thành một nút.

### 5.5 Admin (`ADM`) — chỉ cấu hình kỹ thuật

```text
/admin/users (SCR-10) → /admin/users/:id (SCR-11)   tài khoản, role, gỡ GitHub username bị chiếm
/admin/audit             (SCR-13)   ai đổi gì lúc nào, giá trị cũ và mới; mỗi lần tra tối đa 31 ngày
/admin/settings          (SCR-14)   đăng phiên bản thông báo, xem ai chưa xác nhận; bật/tắt AI theo kỳ
/admin/catalogs          (SCR-16)   tag tài liệu, khuôn slot trong ngày
/admin/permission-report (SCR-12)   ai giữ role & phân công nào; kiểm xung đột (GVHD ngồi hội đồng nhóm mình)
/pm/imports              (SCR-20)   phần import giảng viên (dùng chung với PM)
```

---

## 6. SCR-42 — không gian chấm hội đồng 45 phút

Màn hình quan trọng nhất, và là màn có ràng buộc kỹ thuật riêng: **phải chạy trọn một buổi 45 phút mà không
rời trang** (`NFR-16`). Điểm danh, demo, lỗi, đánh giá, biên bản, khoá, ma trận, xử lý xung đột, soạn quyết
định — tất cả là **tab trong cùng một route**. Không điều hướng, không reload, không mất dữ liệu đang nhập.

| Tab | Ai ghi | Function | Ghi chú cho FE |
| --- | --- | --- | --- |
| 1. Điểm danh | Thư ký | `OBS-07` | Vắng ảnh hưởng điều kiện cá nhân (`BR-39`) |
| 2. Demo | Phản biện, Thư ký | `OBS-05` | Theo workflow **đã chốt ở Review 2** + kiểm transaction của **3 use case chọn ngẫu nhiên** |
| 3. Bắt lỗi | Thư ký, Phản biện | `OBS-06` | Mức độ + bước tái hiện + ảnh chụp màn hình |
| 4. Đánh giá | Mọi thành viên | `OBS-04` | Chỉ các nhận định **External ghi tay** của khung |
| 5. Biên bản | Mọi thành viên, **đồng thời** | `OBS-11` | Biên bản là **danh sách dòng có thứ tự**, mỗi dòng gắn với người viết — không phải một textarea chung |
| 6. Ma trận tam giác hoá | Xem; chốt giá trị cuối | `TRI-03`, `TRI-04` | Cột Industry **ẩn tới khi khoá**. 5 trạng thái: `Pending` · `SingleSource` · `Consistent` · `Conflict` · `Resolved` |
| 7. Bảng điểm | Mọi thành viên (Council 1.2) | `TRI-13` | Mỗi người chấm **từng sinh viên** trên từng thành phần; hệ thống tổng hợp |
| 8. Quyết định | Soạn → duyệt → công bố | `TRI-05`…`TRI-09` | Dropdown kết luận **chỉ cho chọn bằng hoặc xấu hơn** gợi ý |

Ba thứ phải nằm ở **sticky header**, luôn thấy ở mọi tab: đồng hồ đếm ngược 45 phút, trạng thái khoá của lượt,
và nút **Khoá đánh giá** (hành động một chiều → cần modal xác nhận nói rõ là không hoàn tác được).

**Thuật ngữ phải hiện đúng** ở tab 6: `Pending` nghĩa là *người chưa ghi*. Khi nguyên nhân là quan sát
`Unavailable` (công cụ lỗi, AI đang tắt) thì phải hiện là **"Insufficient evidence"**, không phải "Pending" —
hai chuyện khác nhau, và hội đồng cần phân biệt được để biết nên chờ ai.

---

## 7. Bảng 44 màn hình — route, quyền, trạng thái

`✔` ghi và xem · `👁` chỉ xem · `—` không có quyền · `⊘` có role nhưng bị chặn bởi assignment hoặc trạng thái.
Cột **API** và **Màn** là trạng thái hiện tại (theo `AGENTS.md` §6 và `frontend/src/app/router`).

| SCR | Route | Khu | ADM | PM | LEC | SUP | CNC | LDR | MEM | Function chính | API | Màn |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 01 | `/login` | chung | ✔ | ✔ | ✔ | ✔ | ✔ | ✔ | ✔ | `AUTH-01`, `04`, `05` | ✅ | ✅ |
| 02 | `/privacy-notice` | chung | ✔ | ✔ | ✔ | ✔ | ✔ | ✔ | ✔ | `USR-05` | ✅ | ✅ |
| 03 | `/` | chung | ✔ | ✔ | ✔ | ✔ | ✔ | ✔ | ✔ | `RPT-01`, `SCH-11` | ⬜ | 🟡 tạm |
| 04 | `/account` | chung | ✔ | ✔ | ✔ | ✔ | ✔ | ✔ | ✔ | `AUTH-03`, `06`; `USR-04`, `05` | ✅ | ✅ |
| 05 | `/notifications` | chung | ✔ | ✔ | ✔ | ✔ | ✔ | ✔ | ✔ | `RPT-04` | ✅ | ✅ |
| 10 | `/admin/users` | admin | ✔ | — | — | — | — | — | — | `USR-01` | ✅ | ✅ |
| 11 | `/admin/users/:id` | admin | ✔ | — | — | — | — | — | — | `USR-01`, `USR-04` | ✅ | ✅ |
| 12 | `/admin/permission-report` | admin | ✔ | — | — | — | — | — | — | `USR-06` | ✅ | ✅ |
| 13 | `/admin/audit` | admin | ✔ | — | — | — | — | — | — | `USR-03` | ✅ | ✅ |
| 14 | `/admin/settings` | admin | ✔ | — | — | — | — | — | — | `USR-05`; `AI-05`; `USR-02` | ✅ | ✅ |
| 15 | `/pm/terms` | pm | — | ✔ | — | — | — | — | — | `ACD-01`, `07` | ✅ | ✅ |
| 16 | `/admin/catalogs` | admin | ✔ | — | — | — | — | — | — | `EVD-06`; `SCH-01` | ✅ | ✅ |
| 17 | `/pm/frameworks` | pm | — | ✔ | — | — | — | — | — | `FWK-04`, `05` | ✅ | ✅ |
| 18 | `/pm/frameworks/:id` | pm | — | ✔ | — | — | — | — | — | `FWK-01`, `02`, `03` | ✅ | ✅ |
| 19 | `/frameworks/:id/history` | chung | — | 👁 | — | 👁 | 👁 | — | — | `FWK-07` | ✅ | ✅ |
| 20 | `/pm/imports` | pm + admin | ✔ *(GV)* | ✔ | — | — | — | — | — | `ACD-02`, `06` | ✅ | ✅ |
| 21 | `/pm/teams` | pm | — | ✔ | — | — | — | — | — | `ACD-03` | ✅ | ✅ |
| 22 | `/pm/milestones` | pm | — | ✔ | — | — | — | — | — | `ACD-04`, `09` | ✅ | ✅ |
| 23 | `/pm/milestones/:id` | pm | — | ✔ | — | — | — | — | — | `ACD-04`, `08` | ✅ | ✅ |
| 24 | `/pm/rooms` | pm | — | ✔ | — | — | — | — | — | `SCH-08` | ✅ | ✅ |
| 25 | `/pm/schedule/:roundId` | pm | — | ✔ | — | — | — | — | — | `SCH-02`, `05`, `06`, `09`, `10` | ✅ | ✅ |
| 26 | `/pm/schedule/:roundId/board` | pm | — | ✔ | — | — | — | — | — | `SCH-07`, `12`, `13` | ✅ | ✅ |
| 27 | `/pm/progress/:roundId` | pm | — | ✔ | — | — | — | — | — | `RPT-01`; `ANL-03`; `TRI-03` | ✅ | ✅ |
| 28 | `/pm/exports` | pm | — | ✔ | — | — | — | — | — | `RPT-02`, `05` | ✅ | ✅ |
| 29 | `/pm/carry-over/:roundId` | pm | — | ✔ | — | — | — | — | — | `TRI-14` | ✅ | ✅ |
| 30 | `/me/availability/:roundId` | me | — | — | ✔ | ✔ | ✔ | — | — | `SCH-03` | ✅ | ✅ |
| 31 | `/me/schedule` | me | — | — | ✔ | ✔ | ✔ | ✔ | ✔ | `SCH-11` | ✅ | ✅ |
| 32 | `/sup/teams` | sup | — | — | ⊘ | ✔ | — | — | — | `REG-10`; `OBS-09` | ✅ | ✅ |
| 33 | `/sup/teams/:id/registration` | sup | — | ✔ *(v1.0)* | ⊘ | ✔ | — | 👁 | 👁 | `REG-01`, `04`, `05` | ✅ | ✅ |
| 34 | `/sup/teams/:id/declarations` | sup | — | 👁 | ⊘ | ✔ | 👁 | — | — | `REG-07`; `OBS-02` | ✅ | ✅ |
| 35 | `/sup/teams/:id/internal/:roundId` | sup | — | — | ⊘ | ✔ *(read-only sau niêm phong)* | — | — | — | `OBS-01`, `03` | ✅ | ✅ |
| 36 | `/sup/teams/:id/analytics` | sup | — | ✔ | ⊘ | ✔ | — | — | — | `ANL-03`, `04` | ✅ | ✅ |
| 40 | `/cnc/sessions` | cnc | — | — | ⊘ | — | ✔ | — | — | `SCH-11` | ✅ | ✅ |
| 41 | `/cnc/sessions/:id/dossier` | cnc | — | — | ⊘ | 👁 | ✔ *(chỉ `Sealed`; Industry bị che)* | — | — | `EVD-02`, `03`; `OBS-08`; `REG-10` | ✅ | ✅ |
| 42 | `/cnc/sessions/:id` | cnc | — | 👁 *(ma trận, che cột Internal)* | ⊘ | 👁 *(ma trận)* | ✔ | — | — | `OBS-04`…`07`, `10`, `11`; `AI-01`…`04`; `TRI-02`…`09`, `13` | ✅ | ✅ |
| 50 | `/team/registration` | team | — | 👁 | — | 👁 | — | ✔ | 👁 | `REG-02`, `03` | ✅ | ✅ |
| 51 | `/team/declarations` | team | — | 👁 | — | 👁 | 👁 | ✔ | 👁 | `ACD-05`; `REG-06`, `08`; `OBS-02` | ✅ | ✅ |
| 52 | `/team/availability/:roundId` | team | — | 👁 | — | — | — | ✔ | 👁 | `SCH-04` | ✅ | ✅ |
| 53 | `/team/evidence/:roundId` · GVHD: `/sup/teams/:id/evidence?round=` | team | — | — | — | 👁 *(cả nháp)* | 👁 *(chỉ `Sealed`)* | ✔ | 👁 | `EVD-01`…`04`, `08` | ✅ | ✅ |
| 54 | `/team/repository` | team | — | 👁 | — | 👁 | 👁 | ✔ | 👁 | `EVD-07` | ✅ | ✅ |
| 55 | `/team/traceability` | team | — | 👁 | — | 👁 | 👁 | ✔ | ✔ | `REG-10` | ✅ | ✅ |
| 56 | `/team/analytics` | team | — | ✔ | — | ✔ | ⊘ *(tới khoá)* | ✔ | ✔ | `ANL-03` | ✅ | ✅ |
| 57 | `/team/results` | team | — | ✔ | — | ✔ | ✔ | ✔ *(nhóm + chính mình)* | ✔ *(nhóm + chính mình)* | `RPT-03` | ✅ | ✅ |
| 58 | `/team/action-items` | team | — | 👁 | — | ✔ *(R1/R2)* | ✔ *(mốc binding)* | ✔ | 👁 | `TRI-11`; **`TRI-12`** | ✅ | ✅ *(gộp vào `/team/results`)* |

**Đọc bảng:** `✅` xong · `🟡` có một phần (xem cột Function để biết phần nào) · `⬜` chưa có.
**43/44 màn đã dựng**, 1 màn có một phần: SCR-03 dashboard (panel tiến độ PM đã có, chưa có dạng 5 mốc).

**Backend (2026-11-23): 12/12 module xong.** FE đã theo kịp các bản API mới nhất (2026-11-24): `acd.md` 1.1.0
(điều kiện `Warning` không chặn, `warningChecks[]`, dẫn PM sang sinh slot), `obs.md` 1.1.0 (`aiFindings` của hồ sơ
minh chứng — rỗng ≠ `null`), `reg.md` 1.2.0 (phản biện của nhóm sửa workflow đã chốt, lối vào từ SCR-42),
`usr.md` 1.2.0 (khoá cấu hình hệ thống ở SCR-14), `fwk.md` 1.1.0 (bảng quyết định ở SCR-19), `sch.md` 1.1.0
(`SESSION_DECISION_ALREADY_APPROVED`). Còn thiếu: kênh realtime `FR-OBS-11` (SignalR — backend chưa có hub, FE
poll `GET …/minutes`).

**Cột Function là *function chính* của màn, không phải danh sách đủ.** Nó lấy nguyên từ SRS §3.1.2, nên một
màn có thể còn function phụ không ghi ở đây. Bản đối chiếu đủ hai chiều là **SRS §5.6**
(`docs/srs/37-traceability.md`, use case → FR) — khi dựng một màn, đọc nó để chắc không bỏ sót function nào
thuộc màn đó. §7.2 dưới đây là phần
đối chiếu tổng để biết **mọi** function đều đã có chỗ.

### 7.1 Function không có màn hình

Đừng đi tìm chỗ đặt các function này — chúng chạy nền, FE chỉ **hiện kết quả** của chúng:

`AUTH-02` xoay vòng token · `EVD-05` niêm phong · `OBS-08` sinh hồ sơ minh chứng · `OBS-09` tính điều kiện cá
nhân · `TRI-01` dẫn xuất quan sát · `TRI-02` tính TRI-2 · `TRI-10` theo dõi hạn sửa · `ANL-01` đồng bộ GitHub ·
`ANL-02` snapshot lúc niêm phong · `ANL-04` cảnh báo sớm · `AI-02` chạy kiểm tra AI · `AI-03` báo phát hiện
của AI · `FWK-06` seed khung · `RPT-04` thông báo.

`AUTH-02` là ngoại lệ duy nhất **có việc cho FE**: không có màn hình, nhưng `api-client` phải tự làm mới
access token (15 phút) bằng refresh token (7 ngày). Dùng lại token đã thu hồi thì server **thu hồi cả chuỗi** —
nên đừng retry mù một request `401`, và đừng gọi refresh song song từ nhiều tab.

Hệ quả cho UI của các function còn lại: có những trạng thái **tự đổi mà không do ai bấm nút**. Niêm phong xảy
ra lúc `LockAt` dù không ai mở app. UI phải chịu được việc dữ liệu đổi dưới chân mình — ưu tiên refetch theo
mốc thời gian thay vì giả định "state chỉ đổi khi tôi mutate".

### 7.2 Đối chiếu 98 function

Mọi function của SRS §3 đều có chỗ: **44 màn ở §7** + **14 function chạy nền ở §7.1**. SRS §3.1.4 chỉ liệt
kê **12** function chạy nền; §7.1 thêm hai cái nữa. Ba chỗ file này ghi **khác** SRS §3.1.2 / §3.1.4, có chủ ý:

| Function | SRS §3.1.2 | File này | Vì sao |
| --- | --- | --- | --- |
| `TRI-12` xác nhận phản hồi | không gắn màn nào | SCR-58 | SRS §3.1.3 cho SUP và CNC quyền **ghi** ở SCR-58 — tức là chính việc xác nhận/từ chối phản hồi. Không có màn khác để làm việc đó |
| `AUTH-02` xoay vòng token | không gắn màn nào | §7.1, có ghi chú | Không có màn, nhưng `api-client` phải hiện thực |
| `AI-03` báo phát hiện của AI | §3.1.4 không liệt kê, §3.1.2 không gắn màn nào | §7.1 | Actor là `SYS` và không màn nào nhận nó; kết quả hiện ở SCR-42 cùng `AI-01`…`04`. Để ngoài §7.1 thì function này không có chỗ nào |

---

## 8. Chỗ còn mở — đừng khoá UI vào

Các mục dưới đây backend **chưa có hoặc trả rỗng có chủ ý**. Hợp đồng API sẽ **không đổi** khi chúng được điền,
nên hãy dựng UI đọc đúng field ngay từ đầu, chỉ cần xử lý trường hợp rỗng:

| Chỗ | Hiện tại | Khi nào có |
| --- | --- | --- |
| `assignments.councilMemberships` của `/auth/me` | ✅ **đã có dữ liệu thật** (SCH xong) — khu `/cnc` mở được | — |
| `decisions` của `GET /frameworks/{id}/usages` | **luôn rỗng** + cờ `decisionsNotAvailableYet` | cùng `FR-TRI-06` |
| Cửa sổ sửa sổ use case (`USE_CASES_LOCKED`) | ✅ **đã chặn** (EVD xong) — SCR-51 phải xử mã lỗi này | — |
| Chốt danh sách demo workflow | chỉ GVHD chốt bằng tay | cùng `FR-TRI-06` |
| Kênh realtime của biên bản (`OBS-11`) | **chưa có SignalR** — REST đủ, FE tự nạp lại | khi dựng hub `session` |
| Snapshot Analytics sau niêm phong | xuất hiện **vài phút sau** (job 5 phút); `ANALYTICS_SNAPSHOT_NOT_AVAILABLE` = "đang chụp" | giữ nguyên |
| `line_coverage` và metric SonarQube | **chưa có dữ liệu** | khi nối SonarQube / báo cáo Cobertura |
| Khung `SE-DEFENSE-1.2` (ma trận điểm Council 1.2) | **chưa seed** | khi GVHD chốt bộ thành phần điểm |
| 3 khung đã seed | đứng ở `Draft`, **chưa khung nào `Published`** | khi GVHD chốt ngưỡng, rồi PM publish qua API |

Thêm nữa, Report 3 §5.4 còn **11 việc mở** (`docs/srs/34-constraints-assumptions.md`). Ba việc ảnh hưởng trực tiếp tới UI sắp dựng: thành phần hội đồng của
Council 1.2 và Council 2, bộ tag tài liệu bắt buộc theo mốc, và việc Council 2 nhận hạng mục từ **hai** mốc
nguồn trong khi schema còn trỏ **một**. Cả ba đều là **dữ liệu cấu hình** — UI đọc từ API, không hard-code.

Và đây cũng là luật chung: **`NFR-21` cấm hard-code** ngưỡng, mức trần, giờ slot, trọng số, thành phần hội
đồng. Nếu trong code FE xuất hiện `0.75`, `20`, `"07:00"`, `0.32`, hay một danh sách vai hội đồng viết tay —
đó là chỗ phải sửa. Các giá trị đó đến từ khung đánh giá và cấu hình mốc.

---

## 9. Thứ tự dựng màn đề xuất

Xếp theo **backend đã có endpoint hay chưa**, vì dựng màn trước khi có API là dựng hai lần.

**Làm được ngay** — API đã có, chỉ thiếu phần màn (EVD, SCH đã xong từ trước; OBS, ANL xong 2026-11-19):

1. **OBS** → bảng đóng góp của **SCR-34** + **SCR-51** (`OBS-02`), rồi **SCR-35** (Internal + OGA + điều kiện
   cá nhân), **SCR-41** (dossier), và **khung SCR-42 + sticky header + tab 1–5** (điểm danh, demo, lỗi, đánh giá,
   biên bản).
2. **ANL** → **SCR-36** (GVHD) và **SCR-56** (nhóm) — cùng một `GET /teams/{id}/analytics`, khác quyền.
3. Thay bản tạm của **SCR-03** bằng stepper 5 mốc thật; hoàn thiện `AI-05` của **SCR-14** *(chờ AI)*.

**Chờ backend** — theo thứ tự vòng đời, vì màn sau cần dữ liệu màn trước:

1. **TRI** → tab 6–8 của SCR-42, rồi SCR-57, SCR-58, SCR-29.
2. **AI** → phần lộ bằng chứng AI của SCR-42, `AI-05` của SCR-14.
3. **RPT** → SCR-05, SCR-27, SCR-28.

**SCR-42 nên tách thành nhiều PR theo tab**, không dựng một lần. Khung màn + sticky header + tab shell là PR
đầu; từng tab là một PR, theo đúng thứ tự module ở trên.

---

## 10. Checklist khi dựng một màn mới

| # | Việc |
| --- | --- |
| 1 | Đã đọc đúng `FR-xxx-nn` trong `docs/srs/1x-`/`2x-fr-<module>.md` (SRS §3), **cả cột Acceptance criteria**? |
| 2 | Đã đọc `docs/api/<module>.md` của module đó? *(File trống = backend **chưa có** endpoint. `planned-endpoints.md` chỉ là dự kiến, đừng code theo.)* |
| 3 | Route khớp SRS §3.1.1 và đã khai trong `src/constants/routes.ts`? |
| 4 | Guard role (lớp 1) trong router, và màn tự xử `FORBIDDEN_ASSIGNMENT` (lớp 2) với **thông điệp riêng**? |
| 5 | Ba mã 403 có ba thông điệp khác nhau? |
| 6 | Màn có dữ liệu Industry: đã kiểm **payload thật** trong DevTools trước khi khoá? |
| 7 | Không hard-code ngưỡng, giờ slot, trọng số, thành phần hội đồng (`NFR-21`)? |
| 8 | Màn có trạng thái đổi do job nền: đã refetch thay vì giả định state chỉ đổi khi mutate? |
| 9 | Thêm biến môi trường: đã sửa **cả ba** chỗ — `.env.example` → `src/vite-env.d.ts` → `src/config/env.ts`? |
| 10 | Đã đổi `status` của màn đó trong `src/constants/nav.ts` thành `ready`? |

---

## Phụ lục — bộ prototype 16 màn ↔ màn thật

`docs/design/triassess-16-screens-master-prompt.md` là prompt sinh prototype, **không phải spec**. Đối chiếu để khỏi
lẫn mã màn:

| Prototype | Màn thật | Lệch cần biết |
| --- | --- | --- |
| 01, 02, 03 | SCR-01, SCR-02, SCR-03 | — |
| 04 | SCR-50 | — |
| 05 | SCR-51 | — |
| 06 | SCR-53 | — |
| 07 | SCR-55 | — |
| 08 | SCR-57 | — |
| 09 | SCR-32 | — |
| 10 | SCR-35 | — |
| 11 | SCR-41 | — |
| 12 | SCR-42 | Prototype vẽ 8 tab — khớp. Nhưng tab Biên bản phải là **danh sách dòng gắn người viết** (`OBS-11`), không phải một textarea |
| 13 | SCR-18 | — |
| 14 | SCR-22 + SCR-23 | Prototype gộp hai màn |
| 15 | SCR-26 | — |
| 16 | SCR-10 + SCR-13 | Prototype gộp hai màn |

**28 màn còn lại không có trong prototype**, trong đó có cả những màn bắt buộc của vòng đời: SCR-24…SCR-31
(toàn bộ khu xếp lịch và lịch cá nhân), SCR-52, SCR-54, SCR-56, SCR-58. Đừng dùng prototype làm căn cứ phạm vi.
