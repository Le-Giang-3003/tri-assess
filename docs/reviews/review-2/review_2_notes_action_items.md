# Biên bản tổng hợp ý kiến Review 2 (Đồ án)

Tài liệu này chuẩn hóa và phân loại các góp ý từ hội đồng trong đợt Review 2, chia thành các nhóm vấn đề trọng tâm và hành động cần thực hiện tiếp theo cho đồ án.

---

## I. Phạm vi & Nghiệp vụ (Scope & Business Logic)

*   **Làm rõ vai trò nghiệp vụ (Business Analysis):** 
    *   Hiện tại nghiệp vụ chưa rõ ràng khi đứng trên nhiều vai trò khác nhau trong hệ thống.
    *   *Hành động:* Cần xác định lại các flow chính, tập trung sâu vào các flow cốt lõi đó.
*   **Phân định ranh giới với F-Cap:** 
    *   Cần xem xét lại scope và các flow để thấy sự khác biệt rõ rệt so với F-Cap. Có thể đối chiếu trực tiếp với F-Cap để xác định lại tính năng (func) và phạm vi (scope) của đồ án nhóm.
*   **Thiếu module:** 
    *   Hệ thống F-Cap hiện tại chưa có module upload biên bản review.
*   **Lựa chọn giải pháp AI:** 
    *   Cần đưa ra quyết định cuối cùng giữa việc tự build AI hay sử dụng API của bên thứ ba (tiêu chí đánh giá quan trọng nhất là **tốc độ phản hồi**).
*   **Điều chỉnh góc nhìn đề tài:** 
    *   Đang có xu hướng nhìn nhận vấn đề bị thái quá, cường điệu hóa so với một đồ án thông thường. Cần đưa về mức độ thực tế, minh bạch và có khả năng giải thích (explainable) tốt.

---

## II. Kỹ thuật Trình bày & Slide (Presentation & Slides)

*   **Đơn giản hóa Flow:** 
    *   Các flow hiện tại đang có vấn đề, chưa hoàn chỉnh về mặt nghiệp vụ và bị lặp lại không cần thiết.
    *   *Hành động:* Cần thiết kế lại flow theo hướng đơn giản, cơ bản, dễ hiểu; tránh quá dài dòng gây tốn thời gian demo.
*   **Bố cục Slide:** 
    *   Mỗi slide cần thiết kế sao cho người xem có thể nhìn rõ toàn bộ quá trình từ lúc bắt đầu đến khi kết thúc.
*   **Xác định Flow demo:** 
    *   Note và chuẩn bị trước các flow sẽ thực hiện demo ngoài phiên bản 1.1.

---

## III. Kỹ năng Thuyết trình & Bảo vệ (Pitching & Demo)

*   **Làm nổi bật cốt lõi:** 
    *   Chưa làm nổi bật được phần cốt lõi của đề tài (ví dụ: mô hình tam giác).
*   **Chứng minh năng lực kỹ thuật AI:** 
    *   Cần nhấn mạnh và làm nổi bật phần AI do **nhóm tự build** để hội đồng thấy rõ nỗ lực và sản phẩm thật sự của nhóm.

---

## IV. Danh sách việc cần làm (Action Items)

1. [ ] Rà soát và chuẩn hóa lại toàn bộ business flow (tránh lặp, hoàn thiện nghiệp vụ).
2. [ ] So sánh scope với F-Cap để làm nổi bật điểm khác biệt của đồ án.
3. [ ] Quyết định phương án AI (Tự build vs API bên thứ 3) dựa trên benchmark tốc độ phản hồi.
4. [ ] Bổ sung module upload biên bản review (nếu thuộc scope).
5. [ ] Thiết kế lại slide theo hướng trực quan, mạch lạc từ đầu đến cuối một flow.
6. [ ] Luyện tập phần thuyết trình, tập trung mạnh vào mô hình tam giác và phần AI tự build.