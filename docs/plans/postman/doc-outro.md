---

## 4. Test case deny của `NFR-05`

Bảng của mỗi đợt chỉ ghi case **allow**. `NFR-05` đòi mỗi endpoint phải test **cả hai chiều**, nên sau
khi chạy hết một đợt, lấy mẫu theo bảng dưới — không cần làm cho cả 217 endpoint, nhưng **phải phủ đủ
ba mã 403** ở mỗi module có phân công.

| Thử gì | Cách làm | Phải nhận |
| --- | --- | --- |
| Thiếu token | Xoá header `Authorization` của một request bất kỳ | `401 UNAUTHENTICATED` |
| Token hết hạn | Chờ > 15 phút rồi gọi lại | `401 TOKEN_EXPIRED` |
| Sai role | Gọi `ACD-03` (`POST /terms`) bằng `tokenStudent` | `403 FORBIDDEN_ROLE` |
| Sai phân công — nhóm | Gọi `REG-02` của `FA26SE101` bằng token sinh viên nhóm khác | `403 FORBIDDEN_ASSIGNMENT` |
| Sai phân công — lượt | Gọi `OBS-10` bằng `tokenLecturer` khi người đó không ở hội đồng của lượt | `403 FORBIDDEN_ASSIGNMENT` |
| Chưa khoá đánh giá | Gọi `ANL-03` / `AI-04` / `TRI-03` bằng `tokenCouncil` trước `OBS-20` | `403 FORBIDDEN_BEFORE_JUDGMENT_LOCK` |
| Tài khoản bị vô hiệu hoá | Đăng nhập `tuanma@fpt.edu.vn` (demo seed đã tắt tài khoản này) | `401 INVALID_CREDENTIALS` ở `/auth/login`; nếu còn token cũ thì `403 ACCOUNT_INACTIVE` |
| Chưa xác nhận thông báo | Đăng nhập `linhcm@fpt.edu.vn` rồi gọi bất kỳ endpoint nào khác `/privacy-notice/*` | `403 PRIVACY_NOTICE_REQUIRED` |
| Id không tồn tại | Đổi một id trong path thành `999999` | `404 NOT_FOUND` |
| Body sai hình dạng | Bỏ một field bắt buộc | `400 VALIDATION_FAILED` kèm `errors.<field>` |

Hai mã cuối của bảng là chỗ **hay bị làm sai nhất ở BE**: trả `403` thay vì `404` khi người gọi không
được phép *biết* tài nguyên tồn tại là rò rỉ thông tin (`backend/CLAUDE.md` §3.5), còn gộp mọi lỗi nhập
vào một mã chung thì frontend không hiện được lỗi dưới đúng ô (§3.2).

---

## 5. Triệu chứng → nguyên nhân

Những thứ **không phải bug** nhưng trông như bug khi test:

| Triệu chứng | Nguyên nhân | Làm gì |
| --- | --- | --- |
| Gần như mọi request trả `404` | `Seed:DemoData` không bật, database trống | Bật rồi chạy lại app |
| `401 UNAUTHENTICATED` ở mọi request dù vừa đăng nhập | Environment chưa được chọn, hoặc token đã quá 15 phút | Chọn environment; chạy lại `AUTH-01`…`AUTH-05` |
| `403 FORBIDDEN_ASSIGNMENT` ở mọi endpoint của OBS/TRI | `councilEmail` không phải thành viên hội đồng của lượt đó | Xem §1.3 |
| `409 AI_PROVIDER_NOT_CONFIGURED` ở `AI-01` | `Ai:ApiKey` để trống — **mặc định ở máy dev**, hợp lệ | Điền `Ai:ApiKey` nếu muốn test luồng AI thật |
| `AI-*`, `TRI-*`, `RPT-02`/`06` không có dữ liệu | `DemoDataSeeder` **chưa phủ** AI, TRI, RPT | Tự tạo qua API theo đúng thứ tự của đợt 10–12 |
| `GET /me/results` trả mảng rỗng | Chưa quyết định nào `Published` (`BR-23`) — đúng thiết kế | Chạy hết đợt 11 (`TRI-11` publish) trước |
| `ANALYTICS_SNAPSHOT_NOT_AVAILABLE` ngay sau khi niêm phong | Snapshot do job 5 phút chụp, không đẩy ngay | Chờ ≤ 5 phút rồi gọi lại |
| Ma trận đối chiếu chưa đổi sau khi ghi đánh giá | Job tính lại chạy mỗi **5 phút** | Chờ một chu kỳ job rồi gọi lại `TRI-01` |
| Cột Industry toàn `null` kèm `masked: true` | `BR-31` — chưa `lock-judgments` | Chạy `OBS-20` trước |
| Biên bản của người khác không hiện | `FR-OBS-11` **chưa có SignalR hub** | Gọi lại `OBS-22` để nạp — xem mục khúc mắc §6 |
| `defense-scores` trả `409 OUTCOME_MODE_NOT_SCORE_MATRIX` | Khung `SE-DEFENSE-1.2` **chưa được seed**, FA26 không có mốc `ScoreMatrix` | Không test được tới khi GVHD chốt bộ thành phần điểm (Report 3 §5.4 #3) |
| `AUTH-08` trả `400 REDIRECT_URI_NOT_ALLOWED` với **mọi** URL | Chưa khai `Frontend:BaseUrl` nên allow-list callback RỖNG — có chủ ý, backend không đoán origin | Khai `Frontend:BaseUrl` (file mẫu đã có) rồi chạy lại app — xem §1.1 |
| `AUTH-08` đòi một `redirectUri` khác biến environment | `Development.json` của bạn còn khai tay `Google:AllowedRedirectUris`, và nó **ghi đè** giá trị dẫn xuất | Sửa biến `redirectUri` cho khớp file của mình, hoặc xoá key đó để nó dẫn xuất |
| Link đặt lại mật khẩu trong log trỏ sai host | Link nay dựng từ `Frontend:BaseUrl` + `Frontend:PasswordResetPath`; key cũ `Auth:PasswordResetLinkTemplate` **không còn tác dụng** | Sửa `Frontend:BaseUrl` |
| Frontend bị CORS chặn nhưng Postman vẫn chạy bình thường | Postman không áp CORS. CORS **đóng** khi không khai `Frontend:BaseUrl` | Không phải lỗi của test plan — khai `Frontend:BaseUrl` |
| Thời điểm trong `detail` của lỗi lệch 7 tiếng | BE in giờ **UTC** trong thông điệp lỗi | Lỗi đã biết — xem `be-issues-scenario-a-2026-11-27.md` mục 3 |

---

## 6. Khúc mắc của BE — đọc trước buổi demo

Danh sách đầy đủ kèm căn cứ dòng code ở **[`be-open-issues.md`](be-open-issues.md)**. Năm điều ảnh
hưởng trực tiếp tới việc test:

1. **`FR-OBS-11` chưa có kênh realtime** — mọi đường ghi biên bản đã qua REST đúng thiết kế, nhưng
   client phải tự nạp lại nên **ngưỡng 2 giây của `NFR-03` chưa đạt**. Demo nhiều người cùng ghi biên
   bản sẽ trông như treo.
2. **Nhận xét từ chối bị xoá khi gửi duyệt lại** (TRI) — sau một vòng *từ chối → sửa → gửi lại*, biên
   bản không còn dấu vết ai đã bác và vì sao.
3. **Khung `SE-DEFENSE-1.2` chưa seed** → không test được `TRI-20`…`TRI-22` (ma trận điểm) và
   `RPT` phần `scoreComponents`.
4. **Thư gửi đi không có hàng đợi gửi lại** — một đợt SMTP chết là một đợt thư mất; chỉ ghi log mức
   Error. 5/11 sự kiện có đường thứ hai qua `Notifications` (`RPT-11`).
5. **Snapshot Analytics `Succeeded` nhưng `values: []`** không nói vì sao (nhóm không hoạt động? chưa
   đồng bộ repository?).

---

## 7. Cập nhật file này khi BE đổi

```powershell
node docs/plans/postman/build.mjs
```

| Khi BE đổi gì | Sửa ở đâu |
| --- | --- |
| Thêm / đổi endpoint | `docs/plans/postman/spec/<module>.json` — thêm một phần tử vào `endpoints` |
| Đổi body hoặc query | Field `body` / `path` của endpoint đó |
| Thêm mã lỗi | Field `err` |
| Thêm biến id dùng chung | Mảng `ENV_VARS` trong `build.mjs` |
| Đổi thứ tự đợt | Field `wave` của module |
| Đổi khoá cấu hình (`appsettings`) | `doc-intro.md` §1.1, và bảng §5 ở trên nếu khoá đó sinh ra một triệu chứng mới |
| **Đổi tên hay tách file controller** | **Không phải sửa gì.** Mọi `[Route]` là chuỗi literal, không chỗ nào dùng token `[controller]` hay `nameof(XController)`, nên refactor file không đổi route (`backend/CLAUDE.md` §2.7) |

Đếm lại số action thật từ code để biết spec còn thiếu endpoint nào:

```powershell
Select-String -Path backend/src/TriAssess.Api/Controllers/*.cs -Pattern '^\s*\[Http(Get|Post|Put|Patch|Delete)' | Measure-Object | Select-Object -ExpandProperty Count
```

Con số chỉ nói **thiếu bao nhiêu**, không nói **thiếu cái nào**. Muốn biết tên route thì đối chiếu spec
với OpenAPI của chính bản đang chạy — chạy app rồi:

```powershell
curl.exe -sk https://localhost:7209/swagger/v1/swagger.json -o docs/notes/swagger.json
```

```powershell
node docs/plans/postman/check-routes.mjs docs/notes/swagger.json
```

Script in ra hai danh sách: route **spec có mà swagger không có** (endpoint đã bị xoá hoặc đổi path) và
route **swagger có mà spec không có** (endpoint mới chưa vào collection). `GET /health` luôn nằm ở danh
sách thứ hai — nó là minimal API ngoài `/api/v1`, không phải action của controller.
