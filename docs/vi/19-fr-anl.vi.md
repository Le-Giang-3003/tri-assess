# TriAssess — ANL — Analytics Engine (4 FR) (digest)

| | |
| --- | --- |
| Nguồn | `../srs/19-fr-anl.md` |
| Phiên bản nguồn | — (tài liệu không ghi số phiên bản bên trong) |
| Đồng bộ với | `19-fr-anl.md` · sha256 `6ce1933cb6abf8920b2ea45c42e1e8fd6a71e2478325398ba041854b6b8b6f39` |

> **Bản tóm tắt tiếng Việt — KHÔNG phải căn cứ.** Nguồn tiếng Anh thắng khi lệch. Nguồn đổi một byte thì `check-sync.sh` báo đỏ và digest này phải viết lại.

Analytics Engine **tất định và KHÔNG dùng AI** — chính vì vậy nó **đứng được như một minh chứng trước hội đồng**.

| ID | Function | Actor | Ưu tiên | Yêu cầu và tiêu chí chấp nhận |
| --- | --- | --- | --- | --- |
| `FR-ANL-01` | Đồng bộ commit và pull request | SYS | **Must** | Đồng bộ commit và pull request.<br>• **Mỗi 6 giờ và khi được gọi**; **incremental**; **biết tránh rate limit**.<br>• Gọi tay: GVHD, PM hoặc **trưởng nhóm**, tối đa một lần mỗi 10 phút cho mỗi repository |
| `FR-ANL-02` | Chụp snapshot lúc niêm phong | SYS | **Must** | Chụp snapshot tại thời điểm niêm phong (GitHub, SonarQube, coverage).<br>• **Ghi lại phiên bản công cụ** |
| `FR-ANL-03` | Dashboard analytics repository | SUP, PM, LDR, MEM; CNC sau khi khoá | **Must** | Dashboard: phân bố commit theo tuần **của từng sinh viên**, **đóng góp thực so với khai**, tỉ lệ pull request được review, xu hướng chất lượng và coverage.<br>• **Merge commit bị loại trừ**.<br>• **Thành viên hội đồng KHÔNG xem được dashboard của nhóm mình đang xét tới khi đánh giá bị khoá** (`BR-31`); sau đó **thấy hết**.<br>• **GVHD xem được suốt kỳ — CÓ CHỦ Ý** (mục đích *formative*), **vì trụ Internal đã khoá lúc niêm phong** (`BR-40`).<br>• **Một nhóm chỉ thấy dashboard của chính mình** |
| `FR-ANL-04` | Cảnh báo sớm trước mốc | SYS | *Should* | Gửi cảnh báo sớm cho GVHD và nhóm trước mỗi mốc.<br>• **Bốn luật:** commit **dồn vào một người** · commit **dồn vào những tuần cuối** · **dưới 20 use case** có 3–7 transaction · **khoảng lệch giữa tỉ lệ khai và tỉ lệ commit** |

## Analytics Engine chi tiết — vào, xử lý, ra

**Kích hoạt:** đồng bộ **theo lịch mỗi 6 giờ**, đồng bộ **theo yêu cầu** của GVHD hoặc PM, và **snapshot lúc niêm phong**.

**Mục đích:** cấp các **phép đo tất định, tái lập được** để làm **một trong ba trụ** của một nhận định; **cùng đầu vào luôn cho cùng kết quả**.

**Đầu vào:** commit và pull request của repository đã đăng ký · GitHub username của từng sinh viên · bảng đóng góp (tỉ lệ đã khai và **đường dẫn mã sở hữu**) · snapshot SonarQube và coverage **tại commit đã niêm phong**.

**Đầu ra:** giá trị theo từng sinh viên và theo nhóm cho các nhận định đóng góp (`C4`, `R2-05`), **sở hữu mã** (`A1`) và **làm việc đều đặn** (`TC2`); dashboard tham chiếu; cảnh báo sớm.

**Luật kiểm:** **mỗi metric có định nghĩa công bố** (công thức, đơn vị, hướng tốt, nhận định nó nuôi), theo **ISO/IEC/IEEE 15939**. **Merge commit bị loại trừ.** **KHÔNG hard-code ngưỡng nào — ngưỡng sống trong khung đánh giá** (`NFR-21`).

**Luồng bình thường:** giá trị metric **trở thành quan sát Industry của các nhận định thông qua luật dẫn xuất** (`FR-TRI-01`). **Analytics KHÔNG BAO GIỜ chấm điểm và KHÔNG BAO GIỜ kết luận** (`BR-08`); **nó không tự động phạt sinh viên** — hội đồng **xem dữ liệu rồi đặt câu hỏi**.

**Luồng ngoại lệ:** GitHub hoặc SonarQube không dùng được → quan sát Industry bị ảnh hưởng thành **`Unavailable`** và nhận định hiện là **"Insufficient evidence"**; **niêm phong và quyết định KHÔNG bị chặn** (`NFR-10`, `BR-34`).
