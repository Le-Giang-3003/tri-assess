# TriAssess — Chức năng chạy nền (không màn hình) (digest)

| | |
| --- | --- |
| Nguồn | `../srs/05-non-screen-functions.md` |
| Phiên bản nguồn | — (tài liệu không ghi số phiên bản bên trong) |
| Đồng bộ với | `05-non-screen-functions.md` · sha256 `3eee4174ac7b9933dd1dc2d6385aec5ef94004bf882a6a5bd36ff66bbe19d78f` |

> **Bản tóm tắt tiếng Việt — KHÔNG phải căn cứ.** Nguồn tiếng Anh thắng khi lệch. Nguồn đổi một byte thì `check-sync.sh` báo đỏ và digest này phải viết lại.

12 chức năng do **module nền tảng** chạy, không phải actor.

| # | Mảng | Chức năng | Chạy khi nào, ràng buộc gì |
| --- | --- | --- | --- |
| 1 | Evidence | Niêm phong bộ nộp (`FR-EVD-05`) | *System Scheduler.* Mỗi **5 phút**, tại `LockAt` của từng nhóm; **idempotent**, tự bù sau khởi động lại (`NFR-09`); GitHub lỗi **không chặn** niêm phong (`NFR-10`); thiếu tài liệu bắt buộc thì niêm phong ở trạng thái **incomplete** |
| 2 | Observations | Dựng hồ sơ minh chứng (`FR-OBS-08`) | *System Scheduler.* Sau niêm phong; phần **Industry vẫn ẩn** với thành viên hội đồng tới khi đánh giá bị khoá (`BR-31`) |
| 3 | Observations | Tính đủ điều kiện cá nhân (`FR-OBS-09`) | *System Scheduler.* Mỗi khi điểm OGA hoặc điểm danh đổi; **cảnh báo GVHD và sinh viên trước buổi** (`BR-39`) |
| 4 | Triangulation | Suy ra quan sát (`FR-TRI-01`) | *System Scheduler.* Khi dữ liệu nguồn đổi, theo luật dẫn xuất của khung |
| 5 | Triangulation | Tính kết quả nhận định — **TRI-2** (`FR-TRI-02`) | *System Scheduler.* Khi một quan sát đổi; tính lại cho một nhóm **trong 2 giây** (`NFR-03`); **lưu phiên bản thuật toán** |
| 6 | Triangulation | Theo dõi hạn sửa (`FR-TRI-10`) | *System Scheduler.* Tại hạn sửa; hạng mục bắt buộc chưa kiểm đẩy kết luận hiệu lực về **Redo** cho cả nhóm và từng sinh viên (`BR-30`) |
| 7 | Analytics | Đồng bộ commit và pull request (`FR-ANL-01`) | *Analytics Engine.* Mỗi **6 giờ** và khi được gọi; **incremental**; biết tránh rate limit |
| 8 | Analytics | Chụp snapshot lúc niêm phong (`FR-ANL-02`) | *Analytics Engine.* Tại thời điểm niêm phong; **ghi lại phiên bản công cụ** |
| 9 | Analytics | Cảnh báo sớm (`FR-ANL-04`) | *Analytics Engine.* Trước mỗi mốc — **phần mở rộng** |
| 10 | AI | Chạy kiểm AI (`FR-AI-02`) | *AI Assessment Service.* Khi một lượt chạy được kích hoạt; đầu ra **phải khớp JSON schema**, không khớp thì lượt chạy là `Failed` |
| 11 | Framework | Seed khung đánh giá (`FR-FWK-06`) | *Nền tảng.* Lúc deploy; seeder **idempotent**, khoá theo business key |
| 12 | Reporting | Thông báo trong ứng dụng (`FR-RPT-04`) | *Nền tảng.* Theo sự kiện quy trình — **phần mở rộng** |
