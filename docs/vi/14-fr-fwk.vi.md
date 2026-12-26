# TriAssess — FWK — Khung đánh giá (7 FR) (digest)

| | |
| --- | --- |
| Nguồn | `../srs/14-fr-fwk.md` |
| Phiên bản nguồn | — (tài liệu không ghi số phiên bản bên trong) |
| Đồng bộ với | `14-fr-fwk.md` · sha256 `b68f7989949c8b8683595c3af699a57ed3c7092b839826376ab190f3e958f8e4` |

> **Bản tóm tắt tiếng Việt — KHÔNG phải căn cứ.** Nguồn tiếng Anh thắng khi lệch. Nguồn đổi một byte thì `check-sync.sh` báo đỏ và digest này phải viết lại.

Module này là thứ làm nền tảng **dùng lại được qua nhiều kỳ**: **đổi quy chế mà không đổi code** là điều kiện để chạy kỳ sau.

| ID | Function | Actor | Ưu tiên | Yêu cầu và tiêu chí chấp nhận |
| --- | --- | --- | --- | --- |
| `FR-FWK-01` | Tạo khung và định nghĩa nhận định | PM | **Must** | Tạo khung nháp cho **một loại mốc** và khai nhận định (nhóm, kiểu giá trị, phạm vi, toán tử, ngưỡng, dung sai, cờ critical, mức trần, hướng dẫn).<br>• **Mã nhận định duy nhất trong khung**.<br>• Khung cho loại mốc **bảo vệ** khai **thành phần điểm thay cho mức trần**: mã, tên, điểm tối đa, trọng số, phạm vi chấm (Nhóm hoặc Cá nhân), sàn; **tổng trọng số = 100** |
| `FR-FWK-02` | Khai nguồn minh chứng của nhận định | PM | **Must** | Khai cho từng nhận định các nguồn (Internal, External, Industry), **từng nguồn có bắt buộc không**, **ghi tay hay dẫn xuất**, **check key** và **ngưỡng quy đổi mức** của nguồn dẫn xuất.<br>• **Nhận định phạm vi Cá nhân KHÔNG được có nguồn Industry kiểu AI** (`BR-22`).<br>• Nguồn dựa vào công cụ ngoài (GitHub, SonarQube, AI) phải khai **không bắt buộc** (`BR-34`).<br>• **Check key phải tồn tại** trong danh mục rule, metric hoặc AI check |
| `FR-FWK-03` | Neo nhận định vào chuẩn | PM | *Should* | Neo một nhận định vào một chuẩn hoặc tài liệu chính thức.<br>• **Hiện trên màn ghi đánh giá** |
| `FR-FWK-04` | Công bố khung | PM | **Must** | Công bố một khung **sau khi validate**.<br>• **Mọi nhận định có ít nhất một nguồn**; nhận định kiểu `Number` và `YesNo` **có toán tử và ngưỡng**; **mức trần CHỈ tồn tại trong khung eligibility**.<br>• Khung bảo vệ có **ít nhất một thành phần điểm và tổng trọng số = 100**; **mốc second-defense KHÔNG có khung riêng** và **dùng lại tiêu chí của mốc nguồn**.<br>• **Khung `Published` là chỉ đọc** (`BR-21`) |
| `FR-FWK-05` | Tạo phiên bản khung mới | PM | **Must** | Tạo bản mới từ một khung đã có.<br>• **Deep copy**; **phiên bản + 1**; trạng thái **`Draft`** |
| `FR-FWK-06` | Seed khung đánh giá | SYS | **Must** | Cấp các khung seed của các mốc Fall 2026.<br>• Nạp bằng **seeder database idempotent, khoá theo business key**.<br>• `SE-REVIEW-1 v1` (**12 nhận định**) · `SE-REVIEW-2 v1` (**13**) · `SE-COMMITTEE-1.1 v1` (**25**).<br>• `SE-DEFENSE-1.2 v1` (ma trận điểm) **chỉ seed sau khi GVHD xác nhận bộ thành phần điểm** |
| `FR-FWK-07` | Lịch sử tiêu chí | PM, SUP, CNC | **Must** | Hiện lịch sử phiên bản của một khung, **khác biệt giữa hai bản**, và **bản nào đã dùng cho quyết định nào**.<br>• Liệt kê **mọi phiên bản của một mã khung theo thứ tự** kèm trạng thái, người công bố, thời điểm và **bản mà nó thay thế**.<br>• So hai bản: nhận định **thêm, bớt, đổi**, và với mỗi nhận định đổi thì **thuộc tính nào đã đổi** (ngưỡng, dung sai, mức trần, cờ critical, nguồn, check key).<br>• **Từ một phiên bản:** các mốc đã dùng nó và các quyết định đã công bố dựa trên nó. **Từ một quyết định đã công bố:** **ĐÚNG phiên bản khung đã dùng, lưu lúc soạn quyết định, KHÔNG đọc lại từ mốc**.<br>• **Chỉ đọc**; mọi thay đổi vẫn đi qua `FR-FWK-05`. **Kết quả của kỳ trước vẫn giải thích được sau khi ngưỡng đổi** (`BR-21`) |

## `FR-FWK-01`…`05` chi tiết — Quản lý khung

**Kích hoạt:** PM mở *Framework list* (`SCR-17`) và *Framework editor* (`SCR-18`). **Mục đích:** khai **quy tắc đánh giá của từng loại mốc như DỮ LIỆU CÓ PHIÊN BẢN**.

**Trường dữ liệu:** nhận định (mã, nhóm, kiểu giá trị `Level`/`YesNo`/`Number`, phạm vi, phạm vi hệ quả, toán tử, ngưỡng, dung sai, cờ critical, mức trần, hướng dẫn); nguồn (trụ, bắt buộc, ghi tay hay dẫn xuất, check key, ngưỡng quy đổi); tham chiếu chuẩn; thành phần điểm (mã, tên, điểm tối đa, trọng số, phạm vi, sàn) và **ngưỡng đạt** cho khung bảo vệ.

**Luồng bình thường:** `Draft` → `Published` → `Archived`. **Khung `Published` là BẤT BIẾN** (`BR-21`); muốn đổi thì **tạo bản `Draft` mới bằng deep copy**.

**Luồng ngoại lệ:** **công bố bị từ chối khi còn một phép validate không qua**, và **liệt kê nhận định hoặc thành phần bị lỗi**.

## `FR-FWK-07` chi tiết — Lịch sử tiêu chí

**Mục đích:** giữ cho **mọi quyết định vẫn giải thích được bằng ĐÚNG bộ tiêu chí đang hiệu lực lúc nó được ra**, kể cả sau khi chương trình đổi tiêu chí cho kỳ sau.

**Luật kiểm:** **màn chỉ đọc** — ở đây **không tồn tại** hành động sửa hay xoá.

**Luồng bình thường:** liệt kê các phiên bản của một khung, **so bất kỳ hai bản nào theo từng thuộc tính**, và nối mỗi phiên bản tới các mốc và quyết định đã công bố đã dùng nó. **Mỗi quyết định lưu định danh và phiên bản khung ngay lúc soạn.**

**Luồng ngoại lệ:** nếu một mốc **về sau** được trỏ sang phiên bản khung khác, **các quyết định đã soạn vẫn giữ phiên bản đã lưu của chúng**, nên **truy vết không bị đứt**.
