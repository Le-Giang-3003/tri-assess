# TriAssess — Danh mục nhận định và ma trận điểm (digest)

| | |
| --- | --- |
| Nguồn | `../srs/36-claim-catalogue.md` |
| Phiên bản nguồn | — (tài liệu không ghi số phiên bản bên trong) |
| Đồng bộ với | `36-claim-catalogue.md` · sha256 `71edafb65259230dee686949fd9a32d3c09d1a5f2b965fc901837520d346f662` |

> **Bản tóm tắt tiếng Việt — KHÔNG phải căn cứ.** Nguồn tiếng Anh thắng khi lệch. Nguồn đổi một byte thì `check-sync.sh` báo đỏ và digest này phải viết lại.

## `SE-REVIEW-1 v1` — 11 nhận định (+ `R1-12` đề xuất)

| Mã | Nhận định | Kiểu · Phạm vi | Nguồn |
| --- | --- | --- | --- |
| `R1-01` | Slide tổng quan phủ Context, Problems, FR và NFR | YesNo · Nhóm | Internal · External |
| `R1-02` | Danh sách feature có mã và phân loại Must/Should/Nice | YesNo · Nhóm | External |
| `R1-03` | Có mục **Out of scope** tường minh | YesNo · Nhóm | Internal · External |
| `R1-04` | NFR viết thành **ngưỡng đo được** | Level · Nhóm | Internal · External |
| `R1-05` | Mỗi feature ánh xạ tới một actor và một giá trị | Level · Nhóm | Internal · External |
| `R1-06` | Khảo sát **2–3 hệ thống** đang có và chỉ ra khoảng trống | Level · Nhóm | External |
| `R1-07` | Ước lượng công sức theo **số thành viên × số tuần còn lại** | Level · Nhóm | Internal · External |
| `R1-08` | **Phạm vi vừa cho 4–5 thành viên** — *nhận định trung tâm của mốc* | Level · Nhóm | Internal · External |
| `R1-09` | Report 1 và 2 theo template của trường | YesNo · Nhóm | External · **Industry** *(luật hệ thống: tag trong bộ đã niêm phong)* |
| `R1-10` | Phiếu đăng ký có Record of Changes (A/M/D) **đã được GVHD rà** | YesNo · Nhóm | Internal *(dẫn xuất)* · External |
| `R1-11` | **Mọi thành viên hiểu nội dung slide** | Level · **Cá nhân** | External |
| `R1-12` *(đề xuất)* | Repository đã khai và **mọi thành viên đã khai GitHub username** | YesNo · Nhóm | **Industry** *(luật hệ thống)* |

## `SE-REVIEW-2 v1` — 13 nhận định

| Mã | Nhận định | Kiểu · Phạm vi | Nguồn |
| --- | --- | --- | --- |
| `R2-01` | Phiếu đăng ký đã **baseline trước hạn baseline** *(chưa chốt mà chưa tới hạn thì chưa kết luận)* | YesNo · Nhóm | Internal *(dẫn xuất)* · External |
| `R2-02` | Report 1–4 đã cập nhật **theo biên bản Review 1** | Level · Nhóm | Internal · External · **Industry** |
| `R2-03` | Có sơ đồ component kiến trúc, **giải thích từng khối** | Level · Nhóm | Internal · External |
| `R2-04` | ERD **đủ ba mức** (conceptual, logical, physical) | Level · Nhóm | Internal · External |
| `R2-05` | Bảng đóng góp **tuần 1–8 khớp minh chứng** (khoảng lệch lớn nhất ≤ ngưỡng) | **Number** · Nhóm | Internal · **Industry** *(tỉ lệ commit, không bắt buộc)* |
| `R2-06` | Có state machine diagram cho **mọi entity chính có trạng thái** | Level · Nhóm | Internal · External |
| `R2-07` | Activity diagram **có swimlane** cho mọi luồng nghiệp vụ chính | Level · Nhóm | Internal · External |
| `R2-08` | Bảng dịch vụ bên thứ ba, công nghệ, DevOps và môi trường **đầy đủ** | YesNo · Nhóm | Internal · External |
| `R2-09` | Danh sách demo workflow hợp lệ: **4–7, ít nhất một luồng ngoại lệ, phủ actor chính, 12–18 phút** | YesNo · Nhóm | Internal *(dẫn xuất)* · External |
| `R2-10` | Mỗi workflow truy vết được tới activity diagram, test case và user manual | Level · Nhóm | Internal · External |
| `R2-11` | **Nhất quán giữa các sơ đồ** | Level · Nhóm | Internal · External |
| `R2-12` | Sơ đồ vẽ bằng **một** công cụ, **UML 2.5.1**, file nguồn nằm trong repository | Level · Nhóm | Internal · External |
| `R2-13` | Có mục **AI Usage Declaration** trong Report 2 | YesNo · Nhóm | Internal · External |

## `SE-COMMITTEE-1.1 v1` — 25 nhận định

> **`Scope` là mức ĐÁNH GIÁ nhận định; `ConsequenceScope` là AI GÁNH mức trần của nó.** `A1` và `TC9` đánh giá **theo từng sinh viên** nhưng **cả nhóm gánh** mức trần; `A3`, `S1`, `S2` đánh giá theo sinh viên và **chỉ sinh viên đó gánh** (`BR-35`).

### Bắt buộc — `A1`…`A3`

| Mã | Điều kiện | Scope · Consequence | Mức trần nếu không đạt |
| --- | --- | --- | --- |
| `A1` | Tài liệu và phần mềm **do chính nhóm làm**; từng thành viên chứng minh được | Cá nhân · **Nhóm** | `Redo` *(chờ GVHD chốt)* |
| `A2` | **Ít nhất một use case hoàn chỉnh** được demo | Nhóm · Nhóm | `Redo` *(chờ GVHD chốt)* |
| `A3` | **Không thành phần OGA nào dưới 2/10** | Cá nhân · **Sinh viên** | `Redo` cho sinh viên đó |

### Phạm vi — `B1`…`B5`

| Mã | Điều kiện | Mức trần |
| --- | --- | --- |
| `B1` | **≥ 75%** use case đã đăng ký trong Report 3 **hoàn thành** | `RetakeDefense2` |
| `B2` | **≥ 20 use case mức trung bình** (3–7 transaction) hoàn thành | `RetakeDefense2` |
| `B3` | **Tối đa 3 lỗi logic nghiêm trọng** | `RetakeDefense2` |
| `B4` | **Tối đa 1 show-stopper** | `RetakeDefense2` |
| `B5` | **Không phải cả nhóm** có OGA hiện tại dưới 5 | `RetakeDefense2` |

### Bộ nộp — `C1a`…`C5` (đều trần `PassWithRevisions`)

`C1a` Report 1–6 đầy đủ · `C1b` báo cáo viết bằng **tiếng Anh** · `C2` **cài được trên máy sạch** theo hướng dẫn của nhóm · `C3` slide và demo script **nộp trước** · `C4` bảng phân công và minh chứng đóng góp · `C5` **4–5 thành viên, có mặt đủ**.

### Theo sinh viên — `S1`, `S2` (đều trần `Redo` cho chính sinh viên đó)

`S1` OGA hiện tại của sinh viên **≥ 5** · `S2` **dự ≥ 80%** buổi họp với GVHD.

### Kỹ thuật — `TC1`…`TC9`

| Mã | Điều kiện | Mức trần |
| --- | --- | --- |
| `TC1` | Giới thiệu đề tài và phát biểu vấn đề | Revise → `PassWithRevisions`; Fail → `RetakeDefense2` |
| `TC2` | Kế hoạch và quản lý dự án | Revise → `PassWithRevisions`; Fail → `RetakeDefense2` |
| **`TC3`** *(critical)* | **SRS khớp sản phẩm** | **Revise HOẶC Fail → `RetakeDefense2`** |
| `TC4` | SDD khớp mã nguồn | Revise → `PassWithRevisions`; Fail → `RetakeDefense2` |
| `TC5` | Kiểm thử | Revise → `PassWithRevisions`; Fail → `RetakeDefense2` |
| `TC6` | Hướng dẫn sử dụng và cài đặt | Revise → `PassWithRevisions`; Fail → `RetakeDefense2` |
| **`TC7`** *(critical)* | **Hiện thực và demo sản phẩm** | **Revise HOẶC Fail → `RetakeDefense2`** |
| `TC8` | Kỹ năng trình bày | Revise → `PassWithRevisions`; Fail → `RetakeDefense2` |
| **`TC9`** *(critical)* | **Phản vấn và trách nhiệm cá nhân** | Cá nhân · **Nhóm gánh** — **Revise HOẶC Fail → `RetakeDefense2`** |

## `SE-DEFENSE-1.2 v1` — ma trận điểm

Khung Council 1.2 khai **thành phần điểm thay cho nhận định có mức trần**: mã và tên (ví dụ trình bày, demo, phản vấn, chất lượng tài liệu), **điểm tối đa**, **trọng số (tổng 100)**, **phạm vi chấm** (Nhóm hoặc Cá nhân), **sàn**, và **ngưỡng đạt của tổng**.

> Bộ thành phần cụ thể **đang chờ GVHD xác nhận**, sau đó được seed như **dữ liệu cấu hình** (`FR-FWK-06`).
