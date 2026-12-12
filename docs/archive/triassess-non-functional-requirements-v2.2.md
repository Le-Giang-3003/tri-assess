# TriAssess — Yêu cầu phi chức năng

| | |
| --- | --- |
| Mã đề tài | FA26SE121 |
| Tài liệu | 2/7 — Non-Functional Requirements |
| Phiên bản | 2.2 · 2026-10-04 |
| Đồng bộ với | `triassess-functional-requirements-v2.3.md` (v2.3 · 2026-10-04) — v2.2 chỉ đổi §7 (quy ước khoá chính `int IDENTITY`) và tự tuyên bố file này không đổi; v2.3 chỉ đổi số thứ tự bộ tài liệu ở header |
| Phạm vi | **28 NFR** theo ISO/IEC 25010 |

> **Về phiên bản 2.2.** Bộ tài liệu đánh số đi từ 6 lên **7 file** khi `triassess-review-1-2.md`
> ra đời (2026-10-02). Dòng `Tài liệu` ở header đổi `2/6` → `2/7`, và header có thêm dòng
> `Đồng bộ với` vốn thiếu. Không NFR nào, không ngưỡng nào đổi.

> **Về phiên bản 2.1.** Không có NFR mới và không NFR nào đổi ngưỡng. Hai sửa nhỏ: `NFR-17` trỏ
> đúng mục chứa danh sách quy tắc *(app)* (§10 chứ không phải §6) và cập nhật số **28 → 32**;
> `NFR-05` và §9 nói rõ `BR-31` ràng buộc những endpoint nào, theo
> `triassess-functional-requirements.md` v2.1.

---

## 1. Quy ước

Hướng dẫn v1.3 §03 đặt yêu cầu rất cụ thể: *"Phi chức năng viết theo ngưỡng đo được: 'Danh sách 1.000 tài liệu tải xong dưới 2 giây ở môi trường staging', không viết 'hệ thống phải nhanh'."* Vì vậy mỗi NFR dưới đây có **một con số** và **một cách kiểm chứng**.

**"p95"** nghĩa là 95% số yêu cầu nhanh hơn ngưỡng. Dùng p95 thay vì trung bình vì trung bình giấu mất đuôi chậm — và đuôi chậm mới là thứ làm hỏng một buổi hội đồng 45 phút.

| Nhóm | Đặc tính ISO/IEC 25010 | NFR |
| --- | --- | --- |
| §2 Hiệu năng | Performance efficiency | 01–03 |
| §3 Bảo mật | Security | 04–08 |
| §4 Độ tin cậy và vận hành | Reliability · Availability | 09–11, 28 |
| §5 Kiểm toán, truy vết, giải thích | Security (accountability) + đặc tính riêng của đề tài | 12–15 |
| §6 Khả dụng, bảo trì, cấu hình | Usability · Maintainability · Portability | 16–21 |
| §7 Yêu cầu riêng cho AI | theo hướng dẫn v1.3 §11.2 | 22–27 |

**Ba nhóm làm nên khác biệt của đề tài** là §5 và §7. Chúng không phải NFR "cho đủ mục" — chúng là thứ phân biệt TriAssess với một hệ CRUD quản lý đồ án.

---

## 2. Hiệu năng

| ID | Yêu cầu | Cách kiểm chứng | Pri |
| --- | --- | --- | --- |
| `NFR-01` | p95 ≤ **1 s** cho API đọc và ≤ **2 s** cho API ghi, ở **100 người dùng đồng thời** | k6 trên staging | Must |
| `NFR-02` | Xếp lịch pha 1 cho **60 nhóm, 40 giảng viên** hoàn tất ≤ **120 s** | Benchmark | Must |
| `NFR-03` | Kết quả nhận định của **một nhóm** tính lại ≤ **2 s** sau khi một quan sát đổi | Integration test | Must |

**Vì sao ngưỡng này.** Cao điểm là tuần review: nhiều hội đồng chạy song song, đồng thời sinh viên các nhóm khác nộp bài sát hạn. PM phải chạy thử xếp lịch nhiều lần để so sánh — quá 2 phút thì không ai chạy lần thứ ba. Trong buổi 1.1, hội đồng sửa một quan sát là phải thấy ma trận đổi ngay; chậm hơn thì hội đồng bỏ qua tính năng.

`NFR-03` là lý do thuật toán TRI-2 nằm ở tầng Domain và nhận dữ liệu đã nạp sẵn, không tự truy vấn database trong vòng lặp.

---

## 3. Bảo mật

| ID | Yêu cầu | Cách kiểm chứng | Pri |
| --- | --- | --- | --- |
| `NFR-04` | Chỉ phục vụ qua **HTTPS**, bật **HSTS** | Rà soát cấu hình | Must |
| `NFR-05` | **Mọi endpoint kiểm tra cả role tài khoản và phân công** (nhóm, mốc, vai trò hội đồng); có test cả trường hợp được phép lẫn bị từ chối cho từng role | Integration test | Must |
| `NFR-06` | Mật khẩu ≥ **10 ký tự** có chữ và số; hash bằng `PasswordHasher`; khoá tạm sau 5 lần sai; token lưu dạng hash | Unit test | Must |
| `NFR-07` | Upload: **pdf, docx, pptx, xlsx, md, zip**; ≤ **50 MB**; xác định loại bằng **chữ ký file**; không bao giờ phục vụ từ web root | Unit test | Must |
| `NFR-08` | Secret chỉ trong biến môi trường hoặc kho bí mật; **không có trong log** | Quét secret trong CI | Must |

**`NFR-05` là lỗi phổ biến nhất của hệ thống kiểu này**: kiểm "là Lecturer" mà quên "có phải phản biện của **nhóm này** không". Hai lớp, thiếu lớp nào cũng là lỗ hổng.

**`[v2.1]` Lớp thứ ba cho các endpoint Industry.** Với `FR-ANL-03`, `FR-AI-01`, `FR-AI-04` và `FR-TRI-03`, đúng role và đúng phân công **vẫn chưa đủ**: còn phải kiểm `ReviewSessions.JudgmentLockedAt` của chính nhóm đó (`BR-31`). Một phản biện hợp lệ của nhóm K vẫn bị từ chối đọc kết quả AI của nhóm K trước khi khoá đánh giá. Test phải phủ **cả ba** chiều: sai role, đúng role sai phân công, đúng cả hai nhưng chưa khoá.

Hướng dẫn 1.1 §6.2 có câu hỏi mẫu nguyên văn *"Mật khẩu người dùng được lưu như thế nào?"* — hội đồng sẽ hỏi `NFR-06`.

---

## 4. Độ tin cậy và vận hành

| ID | Yêu cầu | Cách kiểm chứng | Pri |
| --- | --- | --- | --- |
| `NFR-09` | Job niêm phong và job theo dõi **idempotent** và **tự bù sau khi khởi động lại** | Integration test | Must |
| `NFR-10` | Mọi lời gọi ra ngoài có **timeout và retry**; lỗi của chúng **không chặn** niêm phong hay quyết định | Unit test với fake | Must |
| `NFR-11` | ≥ **99%** sẵn sàng trong tuần review, khung **07:00–21:00** | Uptime monitor | Should |
| `NFR-28` | **Sao lưu database hằng ngày**, đã diễn tập khôi phục, có hướng dẫn quản trị, có health endpoint | Diễn tập khôi phục trước pilot | Must |

Server khởi động lại lúc 23:59 **không được** làm một nhóm thoát niêm phong. Nhà cung cấp AI lỗi **không được** làm hỏng một buổi hội đồng có 3 giảng viên và 5 sinh viên đang ngồi chờ.

`NFR-28` phục vụ mục tiêu thứ hai của đề tài — trường dùng được hệ thống **sau khi nhóm tốt nghiệp**. Không phải thủ tục.

---

## 5. Kiểm toán, truy vết, giải thích

Bốn NFR này trả lời câu hỏi *"làm sao chứng minh một kết luận là đúng"* — thứ mà một hệ quản lý đồ án thông thường không trả lời được.

| ID | Yêu cầu | Cách kiểm chứng | Pri |
| --- | --- | --- | --- |
| `NFR-12` | **SHA-256** cho mọi file, kiểm lại khi tải xuống | Unit test | Must |
| `NFR-13` | **Mọi thay đổi** trên bảng nghiệp vụ ghi vào `AuditLogs` | Integration test | Must |
| `NFR-14` | Từ một quyết định tới nhận định, giá trị từng nguồn, người ghi, lý do và minh chứng của AI, metric và commit — trong **≤ 3 lần bấm** | Đi thử trên UI | Must |
| `NFR-15` | Mọi giá trị do AI sinh hiện **lý do, độ tự tin, ≥ 1 vị trí minh chứng** và nhãn **"AI-generated"** | UI test | Must |

Không có `NFR-12` thì `BR-19` ("đã niêm phong thì không bao giờ đổi") chỉ là lời hứa. Không có vị trí minh chứng ở `NFR-15` thì hội đồng không kiểm lại được, và giá trị AI thành lời đồn.

---

## 6. Khả dụng, bảo trì, cấu hình

| ID | Yêu cầu | Cách kiểm chứng | Pri |
| --- | --- | --- | --- |
| `NFR-16` | Responsive từ **360 px**; ghi nhận một buổi (UC-05) **không cần rời màn hình lượt review** | Usability test với 5 giảng viên | Should |
| `NFR-17` | Architecture test cho ranh giới tầng; **coverage ≥ 70%** ở Domain và Application; **mọi quy tắc *(app)* có test** | CI gate | Must |
| `NFR-18` | Có **OpenAPI**; thay đổi phá vỡ tương thích phải tăng phiên bản | CI | Must |
| `NFR-19` | Chạy môi trường dev bằng **`docker compose up`** | Thủ công | Should |
| `NFR-20` | GitHub App; **LLM đứng sau một interface** để thay được nhà cung cấp | Code review | Must |
| `NFR-21` | Đổi **ngưỡng, mức trần, mốc, thành phần hội đồng** **không cần deploy lại** | Acceptance test | Must |

`NFR-16`: hội đồng thao tác trong 45 phút — điểm danh, demo, lỗi, đánh giá, khoá, ma trận, xử lý xung đột. Mỗi lần điều hướng là một lần mất ngữ cảnh.

`NFR-19` phục vụ chính nhận định **C2** và tiêu chí **TC6** mà nhóm sẽ bị chấm: phản biện tự cài trên máy sạch.

`NFR-21` là **điều kiện tiên quyết của mục tiêu thứ hai**: trường chạy pilot kỳ sau với quy định có thể đã đổi. Nếu phải sửa code thì hệ thống chết khi nhóm tốt nghiệp.

Danh sách **32 quy tắc *(app)*** mà `NFR-17` yêu cầu nằm ở `triassess-business-rules.md` **§10** (bản tiếng Anh: `triassess-database-design.md` §13). Bản 2.0 của file này trỏ nhầm sang §6.

---

## 7. Yêu cầu riêng cho AI

Hướng dẫn v1.3 §11.2 nói thẳng: tính năng AI *"phải được thiết kế, kiểm thử và bảo vệ như mọi thành phần khác của hệ thống — không được trình bày ở dạng 'gọi API và hiển thị kết quả'"*. Sáu NFR dưới đây đáp ứng **từng hạng mục** trong bảng của mục đó; cột cuối chép đúng tên hạng mục để đối chiếu khi bảo vệ.

| ID | Yêu cầu | Cách kiểm chứng | Hạng mục trong v1.3 §11.2 |
| --- | --- | --- | --- |
| `NFR-22` | Trên mẫu pilot: **độ chính xác phát hiện AI ≥ 0.70**; giá trị AI của nhận định Number nằm trong dung sai của giá trị cuối ở **≥ 75%** nhận định | Đánh giá pilot | "Tiêu chí chất lượng: định nghĩa thước đo và ngưỡng chấp nhận" |
| `NFR-23` | **p95 một lần chạy AI ≤ 5 phút** cho bộ minh chứng ≤ 50 MB tài liệu | Benchmark | "độ trễ" |
| `NFR-24` | Có test cho AI **trả sai, trả rỗng, trả chậm, dịch vụ không khả dụng, hết hạn mức**; hệ thống vẫn dùng được | Test report | "Kiểm thử: gồm cả trường hợp mô hình trả kết quả sai, rỗng, chậm hoặc dịch vụ không khả dụng" |
| `NFR-25` | Lưu **model name, phiên bản prompt, log yêu cầu–phản hồi** trong suốt kỳ; nội dung AI được gắn nhãn; **con người xác nhận hoặc ghi đè** | Code review, UI test | "Prompt và cấu hình … có version" · "Minh bạch và an toàn" · "Con người trong vòng lặp" |
| `NFR-26` | **Loại email và mã số sinh viên** trước khi gửi cho LLM; dữ liệu gửi đi được nêu trong thông báo xử lý dữ liệu; **tắt được AI theo kỳ** | Code review | "Nêu rõ dữ liệu người dùng có được gửi ra dịch vụ bên ngoài hay không" |
| `NFR-27` | Ghi **token và chi phí ước tính** mỗi lần chạy; **hạn mức theo mốc** chặn run mới khi vượt | Unit test | "Chi phí vận hành … phương án khi vượt ngân sách" |

**Định nghĩa "độ chính xác phát hiện".** Trong số các phát hiện AI mà **con người đã xem**, bao nhiêu phần được xác nhận là đúng: `Confirmed / (Confirmed + Dismissed)`. Phát hiện còn `Open` không tính vào mẫu số — chúng chưa được con người phán xét.

### 7.1 Hạng mục v1.3 §11.2 không do NFR phủ

| Hạng mục | Phủ ở đâu |
| --- | --- |
| Bài toán và phạm vi | `FR-AI-01`…`04`; `triassess-committee-1-1.md` §5 |
| **Lựa chọn giải pháp** (so sánh ≥ 2 phương án) | **Chưa viết** — thuộc Report 4, không thuộc SRS |
| Kiến trúc (AI là component, có interface) | `NFR-20` + `IAiAssessmentService` |
| Dữ liệu (nguồn, quyền dùng, làm sạch) | `NFR-26`, `FR-USR-05`, `BR-38` |
| Xử lý lỗi và con người trong vòng lặp | `NFR-10`, `NFR-24`, `NFR-25`, `BR-08`, `BR-34` |

---

## 8. Ba NFR ràng buộc toàn hệ thống

Không gắn với màn hình nào mà ràng buộc **mọi** FR. Khi review code, đây là ba thứ phải kiểm trước.

| ID | Ràng buộc | Dấu hiệu đã làm sai |
| --- | --- | --- |
| `NFR-05` | Mọi endpoint kiểm **role và phân công** | Controller chỉ có `[Authorize(Roles = "Lecturer")]` mà không gọi assignment guard |
| `NFR-13` | Mọi thay đổi vào audit log | Có đường ghi dữ liệu đi vòng qua interceptor (raw SQL, bulk update) |
| `NFR-21` | Không hard-code ngưỡng, mức trần, giờ slot, trọng số OGA, thành phần hội đồng | Xuất hiện hằng số `0.75`, `20`, `"07:00"`, `0.32` trong code |

---

## 9. Cột dữ liệu mà NFR dựa vào

| NFR | Cột / bảng |
| --- | --- |
| `NFR-06` | `Users.PasswordHash`, `.FailedLoginCount`, `.LockoutEndAt`; `RefreshTokens.TokenHash` `char(64)`; `PasswordResetTokens.TokenHash`, `.UsedAt` |
| `NFR-09` | `Submissions.Status`, `.IsAutoFinalized`, `.RowVersion`; `MilestoneDecisions.FollowUpResult` |
| **`[v2.1]`** `NFR-05` (lớp blind-then-reveal) | `ReviewSessions.JudgmentLockedAt` + `AiClaimResults`, `AiFindings`, `MetricValues`, `ClaimObservations` (`Source = Industry`) |
| `NFR-12` | `SubmissionArtifacts.Sha256`, `RegistrationFormVersions.Sha256` |
| `NFR-13` | `AuditLogs` (append-only) + EF Core interceptor |
| `NFR-14` | `MilestoneDecisions` → `ClaimResults` → `ClaimObservations` → `EvidenceRefs` / `AiClaimResults` / `MetricValues` |
| `NFR-15` | `AiClaimResults.Confidence`, `.Rationale`, `.EvidenceRefs` |
| `NFR-21` | `ClaimDefinitions.Threshold`, `.Tolerance`, ba cột `Ceiling*`; `OgaComponents.WeightPercent`; `DailySlotTemplates`; `RoundCouncilRoles` |
| `NFR-22` | `AiFindings.Status` |
| `NFR-25` | `AiAssessmentRuns.ModelName`, `.PromptVersion`, `.RequestLogKey` |
| `NFR-27` | `AiAssessmentRuns.InputTokens`, `.OutputTokens`, `.CostUsd` |

**Phân quyền lớp hai không có bảng riêng.** Nó được suy ra từ `TeamSupervisors`, `CouncilMembers`, `TeamMembers.IsLeader`. Assignment guard phải tự nối ba bảng này — nên gom vào một service duy nhất thay vì viết lại ở từng handler.
