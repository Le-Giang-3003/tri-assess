# TriAssess — SRS đã tách nhỏ để nạp context

**Nguồn yêu cầu: `../reports/Report3_Software_Requirement_Specification_v1.1.docx`** (Giang chốt 26/12/2026). Khi file ở đây lệch với bản đó thì Report 3 v1.1 đúng, trừ các chỗ ở bảng dưới.

26 file dưới đây ban đầu trích từ bản 29/10/2026 (`../reports/old/Report3_Software_Requirement_Specification.md`) nên **giữ cách đánh số § và mã `SCR-*` của bản đó**. Ngày 26/12/2026 các quy tắc lệch đã được sửa theo v1.1. Phần v1.1 không có (tiêu chí chấp nhận, đặc tả use case, §5.5, §5.6) vẫn hiệu lực ở đây cho tới khi được đưa vào Report 3.

**Chỗ cố ý chưa theo v1.1** — v1.1 đang cũ hơn code hoặc trái nguồn cao hơn, chờ sửa Report 3:

| Yêu cầu | v1.1 ghi | Giữ ở đây | Vì sao |
|---|---|---|---|
| `FR-ACD-01` | Ngày kỳ học bắt buộc | Tuỳ chọn | Code đã đổi ngày 26/12 |
| `FR-ACD-02` | Sai một dòng thì không ghi gì | Dòng hợp lệ vẫn được ghi | Code và Report 4 §3.4.4; chờ chốt |
| `FR-OBS-08` | Sinh viên xem được dossier | Sinh viên không xem được | Code chặn 403 từ 25/12; chờ chốt |
| `FR-OBS-11` | Biên bản còn sửa được sau `Approved` (ghi là hạn chế) | Khoá | Code đã khoá từ 25/12 |
| `FR-TRI-12` | Thành viên hội đồng bất kỳ xác nhận | Reviewer ở mốc ràng buộc | Student Guide §VIII |
| `BR-26` | Không nhắc actor | Phủ mọi actor chính | Guide v1.3 |
| `NFR-20` | Access token | GitHub App | Phiếu đăng ký v1.2 |

**Bản tiếng Việt:** mỗi file dưới đây có một digest tóm tắt ở `../vi/<cùng-tên>.vi.md`. Digest là để **hiểu nhanh**, **không phải căn cứ** — file tiếng Anh ở đây thắng khi lệch. Sửa một file ở thư mục này thì **viết lại digest của nó** rồi chạy `./check-sync.sh --write-hashes` ở gốc repo, nếu không script sẽ báo đỏ.

**Mục đích:** nạp đúng phần cần, thay vì nhồi cả SRS 63 trang vào context. Tổng bộ ~208 KB; file lớn nhất 13 KB.

## Cách nạp cho một phiên làm việc

| Việc đang làm | Nạp |
|---|---|
| Code một module cụ thể | `1x/2x-fr-<module>.md` + `31-business-rules.md` + `30-nfr.md` |
| Thiết kế endpoint / authorization | `02-actors.md` + `04-screens.md` + `30-nfr.md` (NFR-05) |
| Viết migration / entity | `06-erd-conceptual.md` + file FR của module |
| Background job | `05-non-screen-functions.md` + file FR liên quan |
| Thuật toán triangulation, mức trần, điểm | `35-assessment-model.md` + `36-claim-catalogue.md` + `20-fr-tri.md` |
| Seed khung đánh giá | `36-claim-catalogue.md` + `14-fr-fwk.md` + `34-constraints-assumptions.md` |
| Xếp lịch | `15-fr-sch.md` + `34-constraints-assumptions.md` (H1–H9) |
| Frontend màn hình | `04-screens.md` + `33-messages.md` + file FR của màn hình đó |
| Viết test | `31-business-rules.md` + `30-nfr.md` + `37-traceability.md` |

**Luôn kèm `31-business-rules.md`** khi viết logic nghiệp vụ: 42 BR là ràng buộc xuyên module, và phần lớn bug thiết kế là vi phạm một BR.

## Danh sách file

### Tổng quan và mô hình người dùng
| File | Nội dung | KB |
|---|---|---|
| `01-product-overview.md` | SRS §1 — nguyên tắc claim, 3 trụ, chuỗi 5 mốc, trụ Industry, phạm vi MVP | 4 |
| `02-actors.md` | SRS §2.1 — 4 role tài khoản + phân công, 5 secondary actor, phân cấp actor | 5 |
| `03-use-cases.md` | SRS §2.2 — 29 use case (UC-D01…UC-D31; UC-D16 và UC-D22 retired), 6 nhóm | 9 |

### Tổng quan chức năng hệ thống
| File | Nội dung | KB |
|---|---|---|
| `04-screens.md` | SRS §3.1.1–3.1.3 — luồng màn hình, mô tả SCR-*, **bảng phân quyền màn hình** và 4 điều kiện truy cập A–D | 13 |
| `05-non-screen-functions.md` | SRS §3.1.4 — 12 chức năng chạy nền, module nào chạy, chu kỳ | 2 |
| `06-erd-conceptual.md` | SRS §3.1.5 — ERD conceptual 5 cluster, mô tả entity, **trạng thái của từng entity** | 13 |

### Yêu cầu chức năng theo module (98 FR)
| File | Module | FR | KB |
|---|---|---|---|
| `10-fr-auth.md` | AUTH — Authentication | 6 | 2 |
| `11-fr-usr.md` | USR — Users & System Administration | 6 | 6 |
| `12-fr-acd.md` | ACD — Academic Setup & Milestone Chain | 9 | 7 |
| `13-fr-reg.md` | REG — Scope & Traceability | 10 | 5 |
| `14-fr-fwk.md` | FWK — Assessment Framework | 7 | 6 |
| `15-fr-sch.md` | SCH — Scheduling | 13 | 6 |
| `16-fr-evd.md` | EVD — Evidence Management | 8 | 5 |
| `17-fr-obs.md` | OBS — Council Session & Observations | 11 | 8 |
| `18-fr-ai.md` | AI — AI Assessment | 5 | 4 |
| `19-fr-anl.md` | ANL — Analytics Engine | 4 | 3 |
| `20-fr-tri.md` | TRI — Triangulation & Decision | 14 | 12 |
| `21-fr-rpt.md` | RPT — Reporting | 5 | 2 |

Mỗi file FR chứa bảng FR của module **và** các mục đặc tả chi tiết đi kèm (UC-01…UC-08, các non-screen function của module đó) đúng như thứ tự trong SRS.

### Phi chức năng và phụ lục
| File | Nội dung | KB |
|---|---|---|
| `30-nfr.md` | SRS §4 — 9 external interface + **28 NFR** theo ISO/IEC 25010:2023 + 3 ràng buộc kiểm trong mọi code review | 8 |
| `31-business-rules.md` | SRS §5.1 — **42 business rule** BR-01…BR-42 | 7 |
| `32-common-requirements.md` | SRS §5.2 — quy ước chung: xoá, timezone, audit, identifier, upload, export, config-as-data, API design | 2 |
| `33-messages.md` | SRS §5.3 — **19 thông báo** MSG-* kèm loại và ngữ cảnh | 3 |
| `34-constraints-assumptions.md` | SRS §5.4 — C-1…C-9, A-1…A-9, **ràng buộc xếp lịch H1–H9**, 11 open issue chờ GVHD | 5 |
| `35-assessment-model.md` | SRS §5.5.1–5.5.4, 5.5.6 — loại mốc và **outcome mode**, quy trình chung 7 bước, chuỗi Fall 2026, kết quả chuyển giữa các mốc, **3 khoá** | 6 |
| `36-claim-catalogue.md` | SRS §5.5.5 — `SE-REVIEW-1` 12 nhận định · `SE-REVIEW-2` 13 · `SE-COMMITTEE-1.1` 25 · `SE-DEFENSE-1.2` ma trận điểm | 6 |
| `37-traceability.md` | SRS §5.6 — mapping use case → FR, và 8 FR không thuộc use case nào | 3 |

## Lưu ý khi dùng

- **Không có hình.** Mọi figure trong SRS là ảnh hoặc placeholder; file trích chỉ giữ caption và phần chữ của placeholder. ERD và use case diagram xem ở `.drawio` trong project knowledge.
- **Phần bìa, mục lục và Record of Changes của SRS bị bỏ** có chủ ý — không mang thông tin yêu cầu.
- **Không sinh ra con số mới.** Mọi con số trong các file này đều có trong SRS. Nếu cần một con số không có ở đây (số bảng dữ liệu, ví dụ) thì đọc `../reports/Report4_Software_Design_Document.md` §2.
- **Khi SRS được sửa**, sinh lại cả bộ thay vì sửa tay từng file; sửa tay là cách nhanh nhất để bộ này lệch khỏi SRS. Script tách (`scripts/split_srs.py`) **chưa có trong repo** — bộ này được tách bằng tay lần đầu, nên khi sinh lại phải viết script trước, hoặc tách lại cả 26 file chứ không sửa lẻ.
