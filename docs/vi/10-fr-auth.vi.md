# TriAssess — AUTH — Xác thực (6 FR) (digest)

| | |
| --- | --- |
| Nguồn | `../srs/10-fr-auth.md` |
| Phiên bản nguồn | — (tài liệu không ghi số phiên bản bên trong) |
| Đồng bộ với | `10-fr-auth.md` · sha256 `e24bacafc913ff8341455fb4b90f2602cbf8e0022a1a2614ffcf95630d300bd3` |

> **Bản tóm tắt tiếng Việt — KHÔNG phải căn cứ.** Nguồn tiếng Anh thắng khi lệch. Nguồn đổi một byte thì `check-sync.sh` báo đỏ và digest này phải viết lại.

Trường dùng tài khoản Google, nên **đăng nhập Google là đường chính** (`BR-15`); mật khẩu **chỉ là dự phòng** và thuộc phần mở rộng.

| ID | Function | Actor | Ưu tiên | Yêu cầu và tiêu chí chấp nhận |
| --- | --- | --- | --- | --- |
| `FR-AUTH-01` | Đăng nhập bằng Google | All | **Must** | Đăng nhập bằng Google OAuth (OIDC) cho tài khoản **đã được cấp**.<br>• Email lạ bị từ chối với *"Account has not been granted access"* (`BR-20`).<br>• **Google subject identifier được lưu ở lần đăng nhập đầu**; các lần sau khớp theo **nó**, không theo email.<br>• Tài khoản không hoạt động bị từ chối |
| `FR-AUTH-02` | Cấp và xoay token | SYS | **Must** | Access token ngắn hạn + refresh token xoay vòng.<br>• Access **15 phút**; refresh **7 ngày**.<br>• **Dùng lại một refresh token đã thu hồi thì thu hồi CẢ CHUỖI token** |
| `FR-AUTH-03` | Đặt và đổi mật khẩu dự phòng | All | *Should* | Đặt hoặc đổi mật khẩu dự phòng sau khi đã đăng nhập.<br>• Theo chính sách mật khẩu của `NFR-06`; **đổi mật khẩu thu hồi các phiên khác** |
| `FR-AUTH-04` | Đăng nhập bằng mật khẩu | All | *Should* | Đăng nhập bằng email + mật khẩu.<br>• **5 lần sai khoá tài khoản 15 phút**.<br>• Thông báo lỗi **không bao giờ tiết lộ email có tồn tại hay không** |
| `FR-AUTH-05` | Đặt lại mật khẩu qua email | All | *Should* | Đặt lại mật khẩu bằng link gửi qua email.<br>• Link có hiệu lực **30 phút**, **dùng một lần**, và **chỉ cho tài khoản đã có mật khẩu** |
| `FR-AUTH-06` | Đăng xuất | All | **Must** | Đăng xuất.<br>• **Refresh token hiện tại bị thu hồi** |
