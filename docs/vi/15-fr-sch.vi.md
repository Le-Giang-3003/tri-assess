# TriAssess — SCH — Xếp lịch (13 FR) (digest)

| | |
| --- | --- |
| Nguồn | `../srs/15-fr-sch.md` |
| Phiên bản nguồn | — (tài liệu không ghi số phiên bản bên trong) |
| Đồng bộ với | `15-fr-sch.md` · sha256 `16c0b276c49248ed6a2d0ca4d7634029579fe1063300f354771dbbfc6526a70e` |

> **Bản tóm tắt tiếng Việt — KHÔNG phải căn cứ.** Nguồn tiếng Anh thắng khi lệch. Nguồn đổi một byte thì `check-sync.sh` báo đỏ và digest này phải viết lại.

Xếp lịch có **hai pha**: **pha 1 giải ràng buộc cứng về CON NGƯỜI**, **pha 2 gán PHÒNG** — vì phòng thường được cấp muộn hơn (`BR-16`).

| ID | Function | Actor | Ưu tiên | Yêu cầu và tiêu chí chấp nhận |
| --- | --- | --- | --- | --- |
| `FR-SCH-01` | Quản lý mẫu slot ngày | ADM | **Must** | Quản lý mẫu slot ngày.<br>• **Slot đã sinh rồi KHÔNG bị ảnh hưởng** |
| `FR-SCH-02` | Sinh slot cho ngày review | PM | **Must** | Sinh slot cho các ngày review đã chọn.<br>• **Năm slot mỗi ngày**; **không trùng** |
| `FR-SCH-03` | Đăng ký lịch rảnh của giảng viên | LEC | **Must** | Giảng viên khai slot rảnh.<br>• **Không giới hạn số slot**; tới **hạn chung của mốc** |
| `FR-SCH-04` | Đăng ký lịch rảnh của nhóm | LDR | **Must** | Nhóm khai slot rảnh.<br>• **ĐÚNG** số slot yêu cầu, lưu **trong MỘT transaction**, trước hạn chung |
| `FR-SCH-05` | Chạy xếp lịch pha 1 | PM | **Must** | Lập hội đồng **đủ mọi vai** và xếp nhóm vào slot và vị trí.<br>• Ràng buộc cứng **`H1`…`H9`**; **mọi lượt chạy đều được ghi lại** và **lượt bất khả thi được GIẢI THÍCH**.<br>• **Xếp lịch KHÔNG phụ thuộc việc nộp bài**: mọi nhóm **dự mốc đó** (Council 1.2: nhóm đạt 1.1 hoặc đã hoàn thành chỉnh sửa; Council 2: nhóm có hạng mục chuyển sang; mốc khác: mọi nhóm không bị đình chỉ) **đều được xếp lịch, kể cả nhóm chưa upload gì**; lịch được áp và công bố **trước** cửa sổ nộp |
| `FR-SCH-06` | So sánh và áp một lượt chạy | PM | **Must** | So các lượt chạy và áp một lượt.<br>• **Chỉ một lượt được áp cho mỗi pha**; **áp thì tính `LockAt`**.<br>• **Áp KHÔNG đổi trạng thái mốc** — việc đó thuộc `FR-SCH-10` |
| `FR-SCH-07` | Lập hội đồng và xếp lịch thủ công | PM | **Must** | Lập hội đồng và xếp nhóm bằng tay, hoặc chỉnh một lịch đã áp.<br>• **Dùng CÙNG constraint validator** với `FR-SCH-05`, `12` và `13`; **dời một nhóm thì tính lại `LockAt`** |
| `FR-SCH-08` | Quản lý phòng | PM | *Should* | Quản lý phòng.<br>• **Vô hiệu hoá, không bao giờ xoá** |
| `FR-SCH-09` | Gán phòng pha 2 | PM | *Should* | Chạy gán phòng pha 2 hoặc gán tay.<br>• **Một phòng cho một hội đồng mỗi slot**; **báo số lần đổi phòng** |
| `FR-SCH-10` | Công bố lịch | PM | **Must** | Công bố lịch và gửi thông báo.<br>• **Mọi thành viên hội đồng và mọi thành viên nhóm đều được báo**.<br>• Đòi mốc đang ở `Scheduling` **có một lượt pha 1 đã áp hoặc một lịch thủ công hoàn chỉnh**; **công bố đẩy mốc sang `Submission` và MỞ cửa sổ nộp** (`FR-ACD-08`).<br>• **Gán phòng KHÔNG phải tiền điều kiện**; phòng thêm được sau khi công bố (`BR-16`) |
| `FR-SCH-11` | Xem lịch của mình | LEC, LDR, MEM | **Must** | Xem lịch của mình kèm vai, giờ, phòng và hội đồng |
| `FR-SCH-12` | Huỷ hoặc dời một buổi | PM | **Must** | Huỷ hoặc dời một buổi review.<br>• Huỷ đặt `Cancelled` **kèm lý do BẮT BUỘC**; **buổi `Completed` KHÔNG huỷ được**, **buổi có quyết định `Approved` hoặc `Published` cũng không**.<br>• Dời chuyển buổi sang council slot khác **qua validator dùng chung** và **tính lại `LockAt`**.<br>• **Bộ minh chứng đã `Sealed` giữ nguyên dù `LockAt` mới muộn hơn** (`BR-19`); **PM được cảnh báo**.<br>• Cả hai **đều báo cho nhóm và hội đồng** và **đều được audit** |
| `FR-SCH-13` | Thay thành viên hội đồng | PM | **Must** | Thay một thành viên hội đồng **sau khi lịch đã áp**.<br>• **CHỈ khi mọi buổi của hội đồng đó còn `Scheduled`**.<br>• Validator dùng chung: `BR-02` cho **mọi** vai, `BR-12` cho **vai Reviewer theo reviewer policy**, **số lượng vai** theo vai hội đồng đã cấu hình, và **`H3`**.<br>• **Lý do bắt buộc**; **có audit**; **người cũ, người mới và các nhóm liên quan đều được báo** |

## `UC-01` chi tiết — Đăng ký lịch rảnh

**Kích hoạt:** giảng viên hoặc LDR mở màn lịch rảnh (`SCR-30` hoặc `SCR-52`) khi mốc đang ở `SlotRegistration`. **Mục đích:** thu thập **slot rảnh mà bộ xếp lịch cần**.

**Luật kiểm:** giảng viên **không giới hạn** (`BR-03`). Nhóm: **ĐÚNG** số slot yêu cầu (**mặc định 10**), lưu **trong một transaction** (`BR-04`); **chỉ Student Leader** (`BR-05`).

**Luồng bình thường:** lựa chọn được lưu trước hạn chung và **đổi được tới lúc đó**.

**Luồng ngoại lệ:** nhóm chọn **sai số lượng slot thì bị từ chối** (`MSG-SCH-01`). Sau hạn, lựa chọn thành **chỉ đọc**; khi PM đóng đợt đăng ký, **nhóm và giảng viên chưa khai được liệt kê**.

## `UC-02` chi tiết — Sinh và áp lịch

**Kích hoạt:** PM chạy bộ xếp lịch từ *Schedule runs & compare* (`SCR-25`). **Mục đích:** lập hội đồng **đủ mọi vai đã cấu hình** và gán nhóm vào slot theo lịch rảnh và ràng buộc học vụ.

**Luật kiểm:** ràng buộc cứng `H1`…`H9`; **hội đồng phải khớp thành phần đã cấu hình của mốc**; **mọi nhóm của mốc đều được xếp lịch bất kể đã nộp bài hay chưa**.

**Luồng bình thường:** pha 1 lập hội đồng và xếp nhóm; PM so các lượt chạy và **áp một lượt, việc này tính `LockAt` của từng nhóm** (**00:00 UTC+7 ngày review trừ số giờ cut-off đã cấu hình**, `BR-18`). Pha 2 gán phòng (*mở rộng*). **Công bố báo cho mọi người và đẩy mốc sang `Submission`.** GVHD **không bao giờ** ngồi hội đồng của nhóm mình (`BR-02`); liên tục reviewer theo reviewer policy (`BR-12`).

**Luồng ngoại lệ:** **lượt bất khả thi NÊU TÊN ràng buộc đang chặn**. **Lập hội đồng thủ công (`FR-SCH-07`) LUÔN có sẵn làm đường lui.**
