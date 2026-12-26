# TriAssess — 42 quy tắc nghiệp vụ (BR-01…BR-42) (digest)

| | |
| --- | --- |
| Nguồn | `../srs/31-business-rules.md` |
| Phiên bản nguồn | — (tài liệu không ghi số phiên bản bên trong) |
| Đồng bộ với | `31-business-rules.md` · sha256 `0efe6521e53b0f38c5fd7a52d84cbcaa6216963ca3db44130ef4424a017bf386` |

> **Bản tóm tắt tiếng Việt — KHÔNG phải căn cứ.** Nguồn tiếng Anh thắng khi lệch. Nguồn đổi một byte thì `check-sync.sh` báo đỏ và digest này phải viết lại.

> Bảng này **không còn cột Tầng**. Muốn biết một quy tắc sống ở Domain / Application / Infrastructure thì tra `docs/archive/triassess-srs-v1.0.md` §2.3. Danh sách quy tắc *(app)* cần unit test nằm ở `docs/reports/Report4_Software_Design_Document.md` §2.4.

## Vai và phân công

| ID | Quy tắc |
| --- | --- |
| `BR-01` | `Lecturer` là **vai tài khoản**; Supervisor, Reviewer, Chair, Secretary là **phân công** theo ngữ cảnh nhóm hoặc hội đồng |
| `BR-02` | GVHD **không bao giờ** ngồi hội đồng của nhóm mình hướng dẫn, **ở bất kỳ vai nào** |
| `BR-05` | **Chỉ Student Leader** làm mọi thao tác ghi của nhóm (slot, phiên bản đăng ký, use case và workflow, đóng góp, tài liệu, finalize/bỏ finalize, phản hồi action item); thành viên **chỉ đọc** |
| `BR-06` | Tài khoản sinh viên và giảng viên **chỉ sinh ra bằng import**: nhóm, sinh viên, leader và GVHD từ file nhóm; giảng viên từ file giảng viên; không tự đăng ký. **Ngoại lệ hẹp:** Administrator tạo được tài khoản Administrator và Program Manager. Administrator **sửa được** email, họ tên, mã số và hồ sơ của tài khoản đã có; mọi lần sửa đều có audit |
| `BR-13` | Một nhóm có **tối đa hai GVHD**, một người là chính |
| `BR-15` | Đăng nhập bằng Google; mật khẩu dự phòng là **tuỳ chọn** |
| `BR-20` | **Chỉ tài khoản đã import và đang hoạt động** mới đăng nhập được; Admin đầu tiên được seed lúc deploy |

## Xếp lịch

| ID | Quy tắc |
| --- | --- |
| `BR-03` | Giảng viên khai lịch rảnh **không giới hạn số slot** |
| `BR-04` | Mỗi nhóm khai **đúng** số slot yêu cầu (mặc định **10**) cho từng mốc, **trong một transaction**, trước hạn chung; **chỉ Student Leader** |
| `BR-09` | Thành phần hội đồng cấu hình **theo từng mốc** (Fall 2026: Review 1 và 2 — hai reviewer; Council 1.1 — ba reviewer; Council 1.2 và 2 — một chair, một secretary, ba reviewer). Quyết định chỉ `Approved` khi **mọi** thành viên duyệt |
| `BR-10` | Mẫu slot ngày: **07:00–09:15 · 09:30–11:45 · 12:30–14:45 · 15:00–17:15 · 18:15–20:30** |
| `BR-11` | Mỗi hội đồng xét **tối đa 3 nhóm một slot** (45 phút/nhóm) trong **một** phòng; các hội đồng chạy **song song** |
| `BR-12` | **Liên tục reviewer**, chỉ áp cho vai Reviewer: Review 1 tự do; Review 2 **giữ ít nhất một** reviewer của Review 1; reviewer của Council 1.1 **chưa từng** review nhóm đó |
| `BR-16` | Phòng gán hoặc thêm **sau** xếp lịch pha 1 (pha 2) |

## Minh chứng và niêm phong

| ID | Quy tắc |
| --- | --- |
| `BR-17` | Tài liệu upload **từng tag một**; phiên bản = bản cao nhất của tag đó **+ 1**, cấp **dưới row lock**; bản cũ được giữ |
| `BR-18` | `LockAt` là **00:00 (UTC+7) ngày diễn ra buổi của nhóm, trừ số giờ cut-off cấu hình ở mốc**. Finalize và bỏ finalize **bao nhiêu lần cũng được** trước `LockAt` và **chỉ khoá tài liệu**; tại `LockAt` bản mới nhất được niêm phong và **HEAD commit bị chụp lại** |
| `BR-19` | Bộ minh chứng đã niêm phong **không bao giờ đổi**, kể cả khi buổi bị dời sang slot muộn hơn |
| `BR-24` | GVHD thấy bộ nộp **nháp**; thành viên hội đồng **chỉ** thấy bộ **đã niêm phong** |
| `BR-42` | Demo chạy **đúng commit đã niêm phong tại `LockAt`**; reviewer ghi lại SHA hiện trong buổi, **lệch là một cảnh báo** |

## Ba trụ, AI và analytics

| ID | Quy tắc |
| --- | --- |
| `BR-07` | Ba trụ: **Internal** (nhóm khai + đánh giá GVHD) · **External** (quan sát hội đồng) · **Industry** (Analytics Engine, luật hệ thống, AI Assessment Service) |
| `BR-08` | **Con người quyết định mọi thứ**; công cụ (AI và analytics) **chỉ cung cấp minh chứng** |
| `BR-14` | Kiểm AI **chỉ chạy khi được yêu cầu tường minh** và **chỉ trên minh chứng đã niêm phong** |
| `BR-22` | AI đánh giá **sản phẩm và tài liệu**, **không bao giờ** đánh giá từng sinh viên |
| `BR-31` | **Blind-then-reveal**: minh chứng Industry **ẩn** với thành viên hội đồng tới khi đánh giá ban đầu của buổi bị khoá, trên **cả ba đường** (quan sát Industry, kết quả và phát hiện AI, dashboard analytics) |
| `BR-34` | AI bị tắt hoặc lỗi thì quan sát của nó là **`Unavailable`, KHÔNG phải một thất bại**; nhận định vẫn tam giác hoá với các nguồn còn lại, **không phạt nhóm**. Nguồn dựa vào công cụ ngoài phải khai **không bắt buộc**, để công cụ hỏng không làm nhận định bị treo |

## Phạm vi và khai báo của nhóm

| ID | Quy tắc |
| --- | --- |
| `BR-21` | Khung đã `Published` là **bất biến**; một mốc **giữ nguyên** phiên bản khung đã cấu hình cho nó |
| `BR-25` | Phiên bản đăng ký **1.0 không bao giờ được sửa**; GVHD đánh dấu một bản đã duyệt làm **baseline** trước hạn của kỳ; **sau baseline không tạo bản mới**, lệch về sau giải thích qua phản hồi action item |
| `BR-26` | Nhóm khai **4–7 demo workflow**, **ít nhất một có luồng ngoại lệ**, mỗi workflow phủ **ít nhất một use case** và cả danh sách phủ **mọi actor chính**; GVHD đóng băng được khi danh sách đủ, **chậm nhất là khi quyết định Review 2 được công bố**; sửa sau đó cần ghi chú của GVHD hoặc reviewer |
| `BR-33` | Một use case chỉ tính là **hoàn thành nếu demo trực tiếp PASS**; khi các nguồn đồng thuận, **giá trị External là giá trị cuối** |

## Quyết định và kết luận

| ID | Quy tắc |
| --- | --- |
| `BR-23` | Sinh viên thấy quyết định, kết quả nhận định và action item **chỉ sau khi quyết định được công bố** |
| `BR-27` | Mốc **tư vấn** (Review 1 và 2) sinh biên bản và action item, **không sinh kết luận**; bản ghi quyết định vẫn được giữ với **ô kết luận để trống** |
| `BR-28` | Kết luận gợi ý là **mức trần xấu nhất trong các nhận định không đạt** (`Pass` < `PassWithRevisions` < `RetakeDefense2` < `Redo`). Hội đồng chọn **đúng mức gợi ý hoặc xấu hơn kèm ghi chú — KHÔNG BAO GIỜ tốt hơn** |
| `BR-29` | Quyết định đã duyệt được công bố **trong khung giờ công bố đã cấu hình** (mặc định **48 giờ**) |
| `BR-30` | Với `PassWithRevisions`, **mọi** action item bắt buộc phải `Verified` **trước hạn sửa**; không thì kết luận hiệu lực **tự động thành `Redo`** |
| `BR-32` | Ở mốc **ràng buộc**, quyết định **không gửi duyệt được** khi còn một nhận định bắt buộc ở `Pending` hoặc `Conflict`; ở mốc **tư vấn** điều này chỉ là **cảnh báo**. Nhận định bắt buộc là nhận định loại `Condition` (nhóm A, B, C, S ở Council 1.1) |
| `BR-35` | Hệ quả của nhận định **có phạm vi**: mức trần phạm vi **nhóm** giới hạn cả nhóm, phạm vi **sinh viên** chỉ giới hạn sinh viên đó; **kết luận của một sinh viên không bao giờ tốt hơn kết luận của nhóm** |
| `BR-41` | Giá trị chốt một xung đột phải nằm **giữa giá trị thấp nhất và cao nhất mà các trụ đã ghi** |

## Cá nhân: OGA, điểm danh, đồng ý

| ID | Quy tắc |
| --- | --- |
| `BR-36` | OGA tính **theo từng sinh viên** là trung bình có trọng số của các thành phần đã chấm: **Σ(trọng số × điểm) / Σ(trọng số)**; trọng số Report 1–7 là **4, 8, 16, 18, 18, 4, 32**; **mọi thành phần phải ≥ 2** |
| `BR-37` | Sinh viên phải dự **ít nhất 80%** số buổi họp với GVHD (nhận định **S2**) |
| `BR-38` | **Mọi** người dùng xác nhận thông báo xử lý dữ liệu hiện hành — thông báo mô tả việc dùng nhà cung cấp AI bên ngoài — **trước khi dùng nền tảng** |
| `BR-39` | Điều kiện cá nhân (**A3, S1, S2**) được tính và hiện **trước buổi** kèm mã lý do; sinh viên trượt các điều kiện này **vẫn dự Council 1.1**, nơi tính đủ điều kiện được xét chính thức |
| `BR-40` | Quan sát Internal (đánh giá của GVHD) thành **chỉ đọc khi bộ minh chứng được niêm phong** |
