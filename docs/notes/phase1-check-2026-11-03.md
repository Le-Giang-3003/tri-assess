# Rà soát Implementation phase 1 (TP3) — 2026-11-03

Phạm vi theo `Report2_Project_Management_Plan_v1.3.md` (P2 Iteration 1) và SRS v1.0 §5.1.5 (TP3):
*authentication, authorization by role and assignment, milestone chain configuration with term-to-term cloning,
versioned assessment frameworks with criteria history, scope and traceability, submission and sealing.*

Function của TP3 (48): `AUTH-*`; `USR-01, 03, 04, 05`; `ACD-*`; `FWK-01, 02, 04…07`; `REG-*`; `EVD-*`;
`SCH-01, 02, 07, 10, 11`.

## 1. Kết luận

| | Backend | Frontend |
| --- | --- | --- |
| Function có code | 48/48 | 129/129 endpoint của 7 module đều có lời gọi |
| Build / lint | 0 warning | tsc, eslint sạch |
| Test | 1028 xanh (784 unit + 244 integration) | 95 xanh (14 file) |
| Lỗi thật còn mở | 1 (job niêm phong, §2.1) | 1 nhỏ (§3.2) |

> **Mọi con số ở đây là ảnh chụp ngày 2026-11-03.** Con số đang đúng nằm ở `/CLAUDE.md` §6 (1031 test =
> 786 unit + 245 integration). `docs/notes/` là ghi chú, **không phải căn cứ** — đừng sửa số cũ ở đây cho
> khớp hiện tại, nó là bản ghi của hôm đó.

**Đáp ứng đủ về chức năng.** Phần chưa đạt là quy trình của gate Review 2 (§4).

## 2. Backend

| Hạng mục | Function | Kết quả |
| --- | --- | --- |
| Authentication | `AUTH-01`…`06` | ✅ Access token 15 phút / refresh 7 ngày, xoay vòng, dùng lại token → thu hồi cả chuỗi, khoá sau 5 lần sai |
| Authorization theo role + phân công | `NFR-05` | ✅ Mọi handler REG/EVD gọi assignment guard (trừ tag tài liệu — cấu hình toàn hệ thống). Có test `FORBIDDEN_ASSIGNMENT` ở ACD, REG, SCH, EVD |
| Chuỗi mốc + clone kỳ | `ACD-*`, `ACD-09` | ✅ Kỳ đích phải trống; ánh xạ lại `SourceRoundId` của `SecondDefense`; `KeepVersion` / `LatestPublished`; không bao giờ dùng khung `Draft` |
| Khung có phiên bản + lịch sử | `FWK-01, 02, 04…07` | ✅ Diff từng cột (ngưỡng, dung sai, mức trần, cờ trọng yếu, nguồn, `CheckKey`); sao chép sâu; `Published` chỉ đọc |
| Scope + traceability | `REG-01`…`10` | ✅ Đổi trạng thái use case xoá xác nhận GVHD; ma trận truy vết xuất `.xlsx` |
| Submission + sealing | `EVD-*`, `SCH-01, 02, 07, 10, 11` | ✅ Job 5 phút, idempotent, lỗi GitHub không chặn, `IsIncomplete`, BR-24 |

### 2.1 Lỗi cần sửa — job niêm phong có thể kẹt hàng đợi

`backend/src/TriAssess.Application/Evidence/Common/SubmissionSealer.cs:72`

- Câu truy vấn lấy 100 bộ quá hạn có `LockAt` sớm nhất, **rồi mới** bỏ qua bộ có lượt `Cancelled`.
- Huỷ lượt (`CancelReviewSessionCommand`) không xoá `LockAt`, nên các bộ đó không bao giờ được niêm phong và luôn
  đứng đầu hàng đợi.
- Khi đủ 100 bộ như vậy (tích luỹ qua nhiều kỳ), mọi lần chạy chỉ lấy đúng 100 bộ đó → **nhóm thật không bao giờ bị
  niêm phong** (vi phạm `FR-EVD-05`). Test không bắt được vì dữ liệu test < 100.
- **Sửa:** lọc lượt đã huỷ ngay trong câu `due` (`&& db.ReviewSessions.Any(... Status != Cancelled)`), kèm một test.

### 2.2 Thiếu sót đã biết — chờ module sau

| Chỗ | Chờ |
| --- | --- |
| `FWK-07`: "quyết định nào đã dùng phiên bản này" luôn rỗng | Bảng `MilestoneDecisions` (TRI) |
| `EVD-05`: chưa kích hoạt snapshot Analytics và hồ sơ minh chứng | `ANL-02`, `OBS-08` (TP5) |
| `EVD-07`: dùng personal access token thay GitHub App | SRS §5.4 #11 |
| `FWK-06`: SRS ghi `SE-REVIEW-1` có 11 nhận định, seeder nạp 12 (`R1-12` đề xuất ở SRS §5.5.5) | Sửa con số trong dòng `FR-FWK-06` của SRS |

## 3. Frontend

| Hạng mục | Kết quả |
| --- | --- |
| Authentication | ✅ Google, mật khẩu, quên/đặt lại, đổi mật khẩu, đăng xuất, thông báo quyền riêng tư, đồng ý nghiên cứu; refresh khoá chéo tab |
| Authorization | ✅ Chặn route theo role phía client; mỗi mã 403 có thông điệp riêng; phân công do server kiểm |
| Chuỗi mốc + clone kỳ | ✅ Chọn kỳ nguồn + chiến lược khung, xem trước, khoá nút khi kỳ đích đã có mốc |
| Khung + lịch sử | ✅ Soạn, publish, phiên bản mới; trang lịch sử có chuỗi kế thừa, diff từng cột, "Đã dùng ở đâu" |
| Scope + traceability | ✅ Phiếu v1.0 → phiên bản → gửi → duyệt / trả lại (bắt buộc nhận xét) → baseline; sổ use case, xác nhận hàng loạt; demo workflow + lý do chưa chốt được; xuất ma trận |
| Submission + sealing | ✅ Sinh viên: tải theo tag, hạn `LockAt`, cảnh báo thiếu tag, finalize / huỷ, `Sealed`, repository. **GVHD/PM: đã bổ sung hôm nay** (§3.1) |

### 3.1 Đã sửa hôm nay — GVHD xem minh chứng của nhóm (`FR-EVD-02`, `03`)

Trước đây route `/team/evidence` chỉ mở cho `Student`, GVHD không có màn nào dù BE cho phép.

- Tab mới **"Minh chứng"** tại `/sup/teams/:id/evidence?round=` cho GVHD và PM, chỉ đọc: chọn mốc, trạng thái, hạn,
  tag thiếu, commit, mọi phiên bản tài liệu + tải về; ghi rõ "chưa niêm phong — hội đồng chưa thấy" hoặc thời điểm
  niêm phong.
- Tách phần hiển thị dùng chung ra `frontend/src/features/evd/components/SubmissionDetails.tsx`; màn sinh viên gọn đi
  ~170 dòng. Màn mới: `TeamEvidenceScreen.tsx` + 2 test.
- `TeamTabs` chỉ hiện tab có đường dẫn (GVHD 4 tab, sinh viên giữ 3). Cập nhật dòng SCR-53 ở `docs/design/frontend-flows.md`.
- Đã thử trên trình duyệt với `tungvt@fpt.edu.vn`, nhóm FA26SE105: Review 2 (Đã chốt, đủ 5/5 tag), Review 1 (đã niêm
  phong, commit `c61eb86f91`), tải file 200, nhóm không hướng dẫn → 404.
- **Chưa commit.** Màn sinh viên sau khi tách chưa được thử lại bằng tài khoản sinh viên.

### 3.2 Còn mở

- GVHD và hội đồng **không có link** vào trang lịch sử tiêu chí (`FWK-07`): route cho phép Lecturer nhưng mọi link chỉ
  nằm trên màn của PM.
- Không tính là thiếu của TP3: hội đồng xem bộ đã niêm phong ở `SCR-41` (OBS, TP4/TP5); PM/GVHD xem repository
  (`SCR-54` 👁) chưa có màn nhưng không phải tiêu chí chấp nhận.

## 4. Rủi ro cho gate Review 2

| Rủi ro | Căn cứ |
| --- | --- |
| Repo **không có CI** (`.github/workflows` trống), không có cấu hình deploy backend lên staging | Gate: *"iteration 1 demo passes on staging"* |
| Chưa đo coverage | DoD: Domain + Application ≥ 70% |
| ACD, REG, FWK, SCH, EVD **chưa chạy E2E trên SQL Server thật** | Lỗi deadlock chỉ lộ trên SQL Server (bẫy #9 `backend/CLAUDE.md`) |
| FE test mỏng: **ACD, REG không có test nào** (EVD mới có 2) | Ba luồng demo chính: clone chuỗi mốc, duyệt phiếu, nộp minh chứng |

## 5. Việc tiếp theo, theo thứ tự

1. Sửa lỗi kẹt hàng đợi niêm phong (§2.1) — ~3 dòng + 1 test.
2. Commit phần FE đã làm hôm nay (§3.1); thử lại màn sinh viên.
3. Thêm link lịch sử tiêu chí cho GVHD/hội đồng (§3.2).
4. Dựng CI (build + test) và deploy staging trước Review 2.
5. Chạy E2E trên SQL Server thật cho ACD → EVD; thêm test FE cho ACD, REG.

## Phương pháp và giới hạn

- Đối chiếu mã FR trong code và test cho cả 48 function; đọc kỹ tiêu chí chấp nhận của `ACD-09`, `FWK-07`,
  `EVD-05`, `REG-07`, `REG-10`, token. Các FR còn lại chỉ xác nhận có code + test, chưa đối chiếu từng dòng tiêu chí.
- FE: so 129 endpoint trong `docs/api/*.md` với lời gọi trong `frontend/src`, đọc các màn chính. Ngoài tab Minh chứng
  mới, chưa chạy lại từng luồng trên trình duyệt.
