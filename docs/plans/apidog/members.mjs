// Chia 1 394 ca test của bộ ApiDog cho 5 thành viên.
//
// Dùng bởi `docs/plans/apidog/build.mjs` — file này chỉ mang DỮ LIỆU, không đọc/ghi file nào.
// Ra: docs/plans/apidog/members/<slug>.md, một file một người.
//
// ── Vì sao chia theo BẢNG PHÂN CÔNG của nhóm, không chia đều số ca ───────────────────────────
//
// `docs/archive/Report2_Project_Management_Plan_v1.3.md` §4 đã chốt chủ sở hữu từng module (cột
// `D`), và nói nguyên văn rằng mỗi người sở hữu module của mình **end to end — kể cả test**. Chia
// lại cho đều số ca sẽ đẩy người test vào module họ chưa đọc business rule, tức là đúng thứ
// `CLAUDE.md` §0.1 gọi là "nguồn lỗi lớn nhất của dự án này". Nên bảng dưới đây **sao lại** cột `D`
// của Report 2 §4, không phát minh cách chia mới:
//
//   AUTH · USR · EVD · ANL          → Phong    (4 dòng `D` trong RACI)
//   ACD · AI · TRI(defense, Cl.2)   → Duy      (3 dòng `D`)
//   REG · SCH                       → Phát     (2 dòng `D`)
//   OBS · RPT                       → Kiệt     (2 dòng `D` + Software Test Document)
//   FWK · TRI(algorithm, decision)  → Giang    (2 dòng `D`)
//
// Hệ quả: số ca KHÔNG đều (227…310, trung bình 265). Đó là đánh đổi có chủ ý — chênh lệch lớn
// nhất là 83 ca ≈ một buổi, trong khi đổi chủ sở hữu một module đổi lấy cả tuần đọc lại SRS.
// Muốn phẳng hơn thì chuyển theo ĐƠN VỊ MODULE và sửa `own` ở đây, đừng cắt đôi một module:
// `Điều kiện trước` của một module là của cả module.
//
// ── TRI bị cắt làm hai, và chỉ TRI ──────────────────────────────────────────────────────────
//
// RACI có HAI dòng cho TRI với hai chủ sở hữu khác nhau: "agreement algorithm, matrix, decision"
// (Giang) và "defense scoring, transfer to Council 2" (Duy). Đó là ranh giới của chính nhóm, và
// nó cắt theo FR: `FR-TRI-13` (ma trận điểm Council 1.2) + `FR-TRI-14` (chuyển Council 2) là của
// Duy, phần còn lại của Giang.
//
// Chú ý: mã endpoint KHÔNG trùng số FR. `TRI-13` là `GET /decisions/{id}/score-sheet` — bảng điểm,
// tức là `FR-TRI-13`, nên nó thuộc Duy dù số 13 nằm giữa dãy quyết định của Giang. Cắt theo số
// endpoint cho gọn mắt sẽ giao bảng điểm cho người không sở hữu ma trận điểm sinh ra nó.
const triDefense = (id) => {
  const n = Number(id.slice(4));
  return n === 13 || n >= 20; // FR-TRI-13: score-sheet + defense-scores · FR-TRI-14: carry-over
};

// Bước 0 giống nhau cho cả năm người, nên viết MỘT lần ở đây: mỗi file sinh ra chèn lại khối này.
// Mỗi người một database riêng thì mỗi người phải tự chạy nó — xem `SOLO_VS_SHARED`.
export const STEP_ZERO = `## 2. Bước 0 — việc ai cũng phải tự làm

Bốn việc dưới đây **không thuộc phần của ai**: chúng là điều kiện để ApiDog gọi được request đầu tiên.
Làm xong một lần rồi quên.

| # | Việc | Ở đâu |
| --- | --- | --- |
| 1 | Dựng backend + database trống, điền \`Seed:FirstAdminEmail\` và \`Seed:FirstAdminPassword\` | [\`apidog-test-plan.md\`](../../apidog-test-plan.md) §1.1 |
| 2 | Import collection + environment vào ApiDog, điền 12 giá trị của environment | [\`apidog/README.md\`](../README.md) §2–3 |
| 3 | Chạy folder \`_SETUP\` từ trên xuống — **14 request, 67 ca** | [\`waves/_setup.md\`](../waves/_setup.md) |
| 4 | Chạy **hai câu SQL** ở \`SET-05\` và \`SET-14\` | [\`apidog-test-plan.md\`](../../apidog-test-plan.md) §1.5 |

> ⚠️ **Hai câu SQL là bắt buộc, không phải tuỳ chọn.** Database trống có đúng MỘT tài khoản và
> không có hồ sơ giảng viên nào, nên không có đường API nào tạo được \`ProgramManager\` đầu tiên; và
> tài khoản do import tạo **không có mật khẩu**, trong khi \`/auth/password/forgot\` thoát im lặng khi
> \`!user.HasPassword\`. Cả hai là hệ quả của \`BR-06\` + \`BR-20\`, không phải bug — đừng mở issue.
> Câu SQL thứ hai phải chạy **lại sau mỗi lần import** để tài khoản mới đăng nhập được.

**67 ca của \`_SETUP\` thuộc về ai?** Thuộc chủ sở hữu FR mà nó gọi: \`SET-01\`…\`SET-07\` và \`SET-14\`
là \`FR-AUTH-04\` · \`FR-USR-01\`, \`05\` → **Đỗ Hoàng Quốc Phong**; \`SET-08\`…\`SET-13\` là \`FR-ACD-01\`,
\`02\`, \`03\`, \`06\` → **Lê Trần Bảo Duy**. Ai cũng *chạy* chúng, nhưng chỉ hai người đó *báo lỗi* của
chúng.`;

export const SOLO_VS_SHARED = `## 3. Một database riêng, hay một database dùng chung?

Hai cách, và chúng cho hai thứ khác nhau. **Mặc định: cách A.**

| | **A — mỗi người một database** | **B — cả nhóm một database** |
| --- | --- | --- |
| Chờ nhau | **Không.** Ai cũng chạy được ngay sau Bước 0 | Có. Người sau chờ người trước niêm phong / khoá / công bố |
| Việc thêm | Tự chạy **mồi dữ liệu** ở §4 (bấm Send, không soi ca) | Không |
| Bắt được lỗi | Lỗi của từng endpoint | Thêm lỗi **xuyên module**: trạng thái, thứ tự, khoá |
| Dùng khi | **Chạy phần của mình** — tức là 90% thời gian | Một lượt E2E cuối cùng, cả nhóm cùng ngồi |

Cách A dùng được vì mỗi người đã có \`appsettings.Development.json\` riêng với LocalDB riêng
(\`CLAUDE.md\` §0.2) — không ai đạp dữ liệu của ai. Ca \`403\` và \`404\` thì **chỉ cách A** cho kết quả
sạch: trên database dùng chung, một người vừa xoá \`teamId\` là ca \`404\` của người khác thành \`200\`.

> **Mồi dữ liệu KHÔNG phải test.** Ở §4 bạn chạy request của module người khác chỉ để có \`termId\`,
> \`roundId\`, \`submissionId\`… Chúng FAIL thì đó là việc của chủ sở hữu module đó, không phải của bạn:
> ghi lại mã ca rồi nhắn người đó, đừng tự sửa.`;

export const REPORT_BACK = `## 7. Báo lại gì, cho ai

**Chủ sở hữu Software Test Document là Trương Gia Kiệt** (Report 2 §4, dòng *Software Test Document
and system test execution*), nên kết quả của cả năm người gom về một chỗ.

| Báo gì | Khi nào |
| --- | --- |
| Số ca PASS / FAIL / chưa chạy của từng module trong phần của bạn | Cuối mỗi buổi test |
| Mỗi ca FAIL: **mã ca** + HTTP status thật + \`code\` thật + body lỗi | Ngay khi gặp |
| Ca FAIL vì **mồi dữ liệu** của module người khác | Nhắn trực tiếp chủ sở hữu module đó |
| Ca \`⛔\` FAIL | **Không báo** — chúng được thiết kế để FAIL (§6) |

**Trước khi mở issue, đọc §6 của [\`apidog-test-plan.md\`](../../apidog-test-plan.md)**: gần một nửa
triệu chứng ở bảng đó là dữ liệu chưa dựng hoặc cấu hình chưa khai, không phải bug của backend.

Một ca PASS cần **cả bốn** điều kiện ở §4 của tài liệu chính, không phải chỉ HTTP status đúng — và
ba thứ ApiDog không tự kiểm được (\`NFR-13\` audit log, \`NFR-21\` ngưỡng không hard-code, nội dung
nghiệp vụ) vẫn phải tự nhìn.`;

export const MEMBERS = [
  {
    slug: 'do-hoang-quoc-phong',
    name: 'Đỗ Hoàng Quốc Phong',
    code: 'PhongDHQSE182291',
    role: 'Member',
    own: [{ code: 'AUTH' }, { code: 'USR' }, { code: 'EVD' }, { code: 'ANL' }],
    raci: '`Module AUTH and USR` · `Module EVD` · `Module ANL` · `Module FWK — standards reference register, metric catalog` — bốn dòng `D` ở Report 2 §4',
    headline:
      'Bạn giữ **cửa vào** của hệ thống (token, tài khoản, quyền) và **cửa ra** của minh chứng (niêm phong, số liệu repository). Hai nửa đó nằm ở hai đầu đối diện của chuỗi: AUTH + USR chạy được ngay, EVD + ANL chạy cuối.',
    startNow:
      'AUTH (53 ca) và USR (121 ca) — **174 trong {{MY_CASES}} ca của bạn** — cần đúng Bước 0 và không cần gì của ai. Bạn là người duy nhất khởi động được ngay sau `_SETUP`, nên làm xong hai module này trước khi chuỗi dữ liệu của người khác kịp hình thành.',
    prime: [
      ['AUTH · USR', '— **không cần mồi gì.** Bước 0 là đủ.'],
      [
        'EVD',
        'Cần một mốc **đã công bố lịch** mới có bộ minh chứng và `lockAt`. Chạy theo thứ tự: `FWK-01` → `FWK-13` → `FWK-14` (publish một khung) → `ACD-17` (tạo mốc trỏ khung đó) → `ACD-20` · `ACD-22` → `ACD-24` (sang `SlotRegistration`) → `SCH-04` · `SCH-06` · `SCH-08` → `ACD-24` (sang `Scheduling`) → `SCH-10` · `SCH-13` → `SCH-15` · `SCH-19` → `SCH-23` (công bố lịch).',
      ],
      [
        'ANL',
        'Cần nhóm đã khai repository và một bộ **đã niêm phong**: `EVD-11` (khai repository GitHub thật, public) → `EVD-05` (nộp tài liệu) → `EVD-08` (niêm phong) → `ANL-02` (chạy tay job đồng bộ, đừng chờ job 6 giờ).',
      ],
    ],
    blockedBy: [
      ['Lê Giang', '`FWK-14` — mốc bắt buộc phải trỏ tới một khung đã `Published`, nên không có nó thì `ACD-17` không chạy'],
      ['Lê Trần Bảo Duy', '`ACD-17`…`ACD-24` — chuỗi mốc của kỳ'],
      ['Trương Hoàng Phát', '`SCH-23` — công bố lịch mới mở cửa sổ nộp bài (`FR-ACD-08`)'],
    ],
    blocks: [
      ['Cả bốn người', 'Bước 0 đi qua `FR-AUTH-04` và `FR-USR-01` của bạn: `_SETUP` hỏng là cả nhóm đứng'],
      ['Trương Gia Kiệt', '`EVD-08` niêm phong — OBS chỉ mở được lượt khi bộ minh chứng đã `Sealed`'],
      ['Lê Trần Bảo Duy', '`EVD-08` — AI chỉ chạy trên bộ đã niêm phong'],
    ],
    notes: [
      [
        '`BR-40` khoá trụ Internal tại thời điểm niêm phong',
        'Nếu Kiệt cần ghi `OBS-01`…`OBS-08` (đánh giá của GVHD, đóng góp, OGA) thì phải ghi **trước** `EVD-08`. Niêm phong rồi mới nhớ thì dùng `EVD-09` (unfinalize) — đó là đường duy nhất, và nó có ca test riêng trong phần của bạn.',
      ],
      [
        'Bộ đếm đăng nhập sai của `NFR-06`',
        'Đã sửa để đúng cả khi gửi song song. Muốn thử thật thì bật Run song song trong ApiDog, gửi nhiều request đăng nhập sai cùng lúc — số lần còn lại phải giảm đúng từng nhịp, không được nhảy.',
      ],
      [
        '`SystemSettingCatalog` là danh mục khoá **ĐÓNG**',
        '`FR-USR-02` không có đường tạo khoá mới qua API. Ca gửi một khoá lạ phải trả lỗi, không phải `201`.',
      ],
      [
        'Snapshot Analytics đến **sau** niêm phong vài phút',
        'Job quét mỗi 5 phút. `ANL-03` trả `ANALYTICS_SNAPSHOT_NOT_AVAILABLE` ngay sau khi niêm phong là **đúng thiết kế**, không phải FAIL. Chờ một nhịp job rồi Send lại.',
      ],
      [
        '`line_coverage` và mọi metric SonarQube **chưa có dữ liệu**',
        'SonarQube chưa nối và chưa có đường nhận Cobertura XML của CI. `ANL-04` trả dashboard thiếu đúng những metric đó — ca liên quan được đánh `⛔`.',
      ],
      [
        'Bốn định dạng `.docx` / `.pptx` / `.xlsx` / `.zip` dùng **cùng** chữ ký `PK`',
        'Nên `EVD-05` không phân biệt được chúng. Mục tiêu của `NFR-07` là chặn file thực thi đổi tên, không phải phân loại ba biến thể của một container — đừng viết ca đòi nó tách ba.',
      ],
    ],
  },

  {
    slug: 'le-giang',
    name: 'Lê Giang',
    code: 'GiangLSE184279',
    role: 'Leader',
    own: [
      { code: 'FWK' },
      { code: 'TRI', only: (id) => !triDefense(id), label: 'TRI — `TRI-01`…`TRI-12`, `TRI-14`…`TRI-19` (quyết định, mục cần xử lý)' },
    ],
    raci: '`Module FWK — frameworks, criteria history, Fall 2026 seed configuration` · `Module TRI — agreement algorithm, matrix, decision` — hai dòng `D` ở Report 2 §4',
    headline:
      'Bạn giữ **hai đầu của sợi dây**: khung đánh giá định nghĩa mọi nhận định, và thuật toán đối chiếu dùng chúng để ra quyết định. Không có khung đã `Published` thì không ai tạo được mốc; không có quyết định đã `Published` thì RPT không có gì đọc.',
    startNow:
      'FWK — **110 trong {{MY_CASES}} ca của bạn** — cần đúng một token `ProgramManager` từ Bước 0. Và `FWK-14` (publish một khung) là **request chặn cả bốn người còn lại**, nên nó phải là việc đầu tiên bạn làm, trước khi test tử tế bất cứ thứ gì.',
    prime: [
      ['FWK', '— **không cần mồi gì** ngoài token `ProgramManager` của Bước 0. `FWK-01` sẽ thấy 3 khung do seeder nạp, cả ba ở trạng thái `Draft`.'],
      [
        '`TRI-01`…`TRI-19`',
        'Cần một lượt **đã khoá đánh giá** với đủ ba trụ — tức là gần như toàn bộ chuỗi. Chạy: `FWK-14` → `ACD-17` · `ACD-20` · `ACD-22` · `ACD-24` → `SCH-04` · `SCH-06` · `SCH-08` · `SCH-10` · `SCH-13` · `SCH-15` · `SCH-19` · `SCH-23` → `OBS-02` · `OBS-04` · `OBS-07` (trụ Internal, **trước** khi niêm phong theo `BR-40`) → `EVD-05` · `EVD-11` · `EVD-08` → `ACD-24` (sang `Reviewing`) → `OBS-19` · `OBS-10` · `OBS-12` · `OBS-18` → `OBS-20` (khoá đánh giá).',
      ],
    ],
    blockedBy: [
      ['Trương Gia Kiệt', '`OBS-20` khoá đánh giá — `BR-31` chặn mọi thứ của TRI cho tới lúc đó, và cột Industry bị che'],
      ['Trương Hoàng Phát', '`SCH-14` · `SCH-23` — phải có `reviewSessionId` và lịch đã công bố'],
      ['Đỗ Hoàng Quốc Phong', '`EVD-08` niêm phong — không niêm phong thì không mở được lượt'],
    ],
    blocks: [
      ['Cả bốn người', '`FWK-14` — mốc bắt buộc trỏ tới khung đã `Published`, nên đây là request chặn nhiều nhất cả bộ'],
      ['Trương Gia Kiệt', '`TRI-11` công bố quyết định — RPT không có dữ liệu trước đó (`BR-23`)'],
      ['Lê Trần Bảo Duy', '`TRI-06`…`TRI-11` — `TRI-20`…`TRI-25` của Duy cần một quyết định tồn tại'],
    ],
    notes: [
      [
        'FWK **không có** lớp 2 của `NFR-05`, và đó là đúng',
        'Khung đánh giá là cấu hình toàn hệ thống, không thuộc nhóm hay mốc nào, nên không có phân công nào để kiểm. Phần của bạn vì vậy **không có ca `403 FORBIDDEN_ASSIGNMENT`** trong FWK — đừng coi đó là thiếu sót và đừng thêm.',
      ],
      [
        '`BR-21` — khung đã `Published` là **chỉ đọc**',
        'Tám command ghi đều đi qua `FrameworkEditGuard`. Ca quan trọng nhất của FWK: publish một khung rồi thử `FWK-04` · `FWK-07` · `FWK-09` lên chính khung đó — cả ba phải bị chặn. Một chỗ lọt là kết quả của một kỳ đã đóng không còn giải thích được bằng bộ ngưỡng đã dùng.',
      ],
      [
        'Ba khung seed đứng ở `Draft`, **chưa khung nào `Published`**',
        'Seeder nạp `SE-REVIEW-1 v1` (12 nhận định), `SE-REVIEW-2 v1` (13), `SE-COMMITTEE-1.1 v1` (25) nhưng không publish, vì ngưỡng còn chờ GVHD chốt (Report 3 §5.4 #2, #4, #5). Để test thì bạn **tự sửa ngưỡng rồi publish** — giá trị đúng hay không là việc của GVHD, không phải của test plan.',
      ],
      [
        '`BR-28` — hội đồng **không được** chọn kết luận tốt hơn gợi ý',
        'SRS nói nguyên văn *enforced by the backend* → `400 OUTCOME_BETTER_THAN_SUGGESTED`. Đây là một trong ba ca ngược trực giác nhất cả bộ; nếu nó trả `200` thì không phải lỗi nhỏ.',
      ],
      [
        'Ô bị che vẫn phải **được trả ra**',
        '`TRI-01` với token hội đồng trước khi khoá: ô Industry phải có `masked: true` và mọi field giá trị `null`, **không được biến mất**. Bỏ hẳn ô thì hội đồng tưởng nhận định chỉ có hai nguồn.',
      ],
      [
        'Không bình quân ba trụ',
        'Hai trụ `Pass` + một trụ `Fail` KHÔNG thành `NeedsRevision` — đó là một **xung đột** mà hội đồng phải đọc minh chứng rồi chốt bằng `TRI-03`. Ca nào thấy backend tự hoà giải là bug thật.',
      ],
    ],
  },

  {
    slug: 'le-tran-bao-duy',
    name: 'Lê Trần Bảo Duy',
    code: 'DuyLTBSE182424',
    role: 'Member',
    own: [
      { code: 'ACD' },
      { code: 'AI' },
      { code: 'TRI', only: triDefense, label: 'TRI — `TRI-13`, `TRI-20`…`TRI-25` (ma trận điểm, carry-over)' },
    ],
    raci: '`Module ACD` · `Module AI` · `Module TRI — defense scoring, transfer to Council 2` — ba dòng `D` ở Report 2 §4',
    headline:
      'Bạn dựng **cái sân** mà mọi module khác chơi trên đó: kỳ, nhóm, chuỗi mốc. 183 trong {{MY_CASES}} ca của bạn là ACD, và nó là module được mồi lại nhiều nhất cả bộ — bốn người kia đều phải chạy `ACD-17`…`ACD-24` trước phần của họ.',
    startNow:
      '`ACD-01`…`ACD-15` (kỳ, import, nhóm) chạy được ngay sau Bước 0. Chỉ từ `ACD-16` trở đi mới cần khung đã `Published` của Giang — nên đừng chờ, làm nửa đầu ACD trước.',
    prime: [
      ['`ACD-01`…`ACD-15`', '— **không cần mồi gì** ngoài Bước 0.'],
      ['`ACD-16`…`ACD-28`', 'Cần một khung đã `Published`: nhờ Giang chạy `FWK-14`, hoặc tự chạy `FWK-01` → `FWK-13` → `FWK-14`.'],
      [
        'AI',
        'Cần một bộ **đã niêm phong**: `FWK-14` → `ACD-17` · `ACD-24` → `SCH-04`…`SCH-23` → `EVD-05` · `EVD-08`. Thêm `AI-09` để bật AI cho kỳ — `AI-01` bị chặn nếu kỳ chưa bật.',
      ],
      [
        '`TRI-20`…`TRI-22` (ma trận điểm)',
        'Cần một mốc có `OutcomeMode = Score matrix` trỏ tới khung `SE-DEFENSE-1.2`, **và** lượt đã khoá đánh giá (`OBS-20`). Khung đó **chưa được seed** — xem ghi chú dưới.',
      ],
      ['`TRI-23`…`TRI-25` (carry-over)', 'Cần `tokenPm` và một mốc đã có quyết định `Failed` để có ứng viên chuyển Council 2.'],
    ],
    blockedBy: [
      ['Lê Giang', '`FWK-14` — `ACD-17` không tạo được mốc nếu không có khung đã `Published`'],
      ['Đỗ Hoàng Quốc Phong', '`EVD-08` niêm phong — AI chỉ chạy trên bộ đã niêm phong'],
      ['Trương Gia Kiệt', '`OBS-20` khoá đánh giá — `BR-31` chặn hội đồng đọc kết quả AI và chặn cả `TRI-20`…`TRI-22`'],
    ],
    blocks: [
      ['Trương Hoàng Phát', '`ACD-04` (`baselineDeadline`) · `ACD-11`/`ACD-12` (nhóm) · `ACD-17`/`ACD-24` (mốc) — REG và SCH đều đứng nếu thiếu'],
      ['Đỗ Hoàng Quốc Phong', '`ACD-17`…`ACD-24` — EVD cần một mốc đã mở cửa sổ nộp bài'],
      ['Cả nhóm', '`ACD-24` là cửa chuyển trạng thái mốc: mọi module sau đều đọc trạng thái đó'],
    ],
    notes: [
      [
        '`ACD-15` là **mẫu** của phân quyền hai lớp — test nó kỹ nhất',
        '`PATCH /teams/{id}/description` là endpoint đầu tiên dùng lớp 2 của `NFR-05`: role `Student` là lớp 1, "phải là leader của **chính nhóm này**" là lớp 2, và hai mã lỗi **khác nhau** — `FORBIDDEN_ROLE` khi sai role, `FORBIDDEN_ASSIGNMENT` khi đúng role nhưng là leader của nhóm khác. Gộp hai mã là lỗi checklist PR §5 #6.',
      ],
      [
        'Chuyển trạng thái mốc có **BỐN** kết quả, không hai',
        '`Passed` · `Failed` (chặn) · **`Warning`** (chưa đạt nhưng KHÔNG chặn) · `Deferred`. Hai mục của bước `SlotRegistration → Scheduling` là `Warning` chứ không `Failed` — chúng vào `warningChecks` của response và vào `AuditLogs`. Thấy `Warning` mà tưởng FAIL là lỗi đọc, không phải lỗi code.',
      ],
      [
        '`Ai:ApiKey` để trống là **mặc định ở máy dev**',
        '`AI-01` sẽ trả `409 AI_PROVIDER_NOT_CONFIGURED`. Ca đó được đánh `⛔` và **phải** FAIL — đừng đi tìm key để nó xanh. Các endpoint còn lại của AI vẫn test được bình thường vì chúng chỉ đọc.',
      ],
      [
        'Khung `SE-DEFENSE-1.2` **chưa có dòng nào trong database**',
        'Nên `TRI-20`…`TRI-22` (ma trận điểm) hiện không có mốc score-matrix nào để chạy. Muốn thử thật thì tự tạo khung qua `POST /frameworks` rồi `PUT .../score-components` — bộ thành phần điểm còn chờ GVHD chốt (Report 3 §5.4 #3), nên giá trị bạn điền chỉ để test đường đi.',
      ],
      [
        'Bất đối xứng của `AiAccess` — **không phải bug**',
        'GVHD đọc kết quả AI ngay (`BR-40` đã đóng trụ của họ); thành viên hội đồng chỉ thấy `status` tới khi khoá đánh giá (`BR-31`). Cùng một `aiRunId`, hai token, hai response khác nhau — cả hai đều đúng.',
      ],
      [
        'Cho điểm chỉ mở **sau** khi khoá đánh giá',
        'Cùng quy tắc `BR-31`, để điểm không bị neo vào bằng chứng công cụ. Trước khi lượt đóng, mỗi thành viên chỉ thấy và sửa điểm của mình; **Chair thấy toàn ma trận** — nên `TRI-22` cần token Chair, token thành viên thường phải bị chặn.',
      ],
    ],
  },

  {
    slug: 'truong-hoang-phat',
    name: 'Trương Hoàng Phát',
    code: 'PhatTHSE180698',
    role: 'Member',
    own: [{ code: 'REG' }, { code: 'SCH' }],
    raci: '`Module REG — scope, use case register, traceability` · `Module SCH — availability, constraint validator, solver` — hai dòng `D` ở Report 2 §4',
    headline:
      'Bạn giữ **phần nặng nhất của bộ: {{MY_CASES}} ca** — và cũng là phần duy nhất chứa một bộ giải ràng buộc. SCH biến cấu hình của PM thành lượt review thật, nên `SCH-23` của bạn là request mở đường cho EVD, OBS và TRI.',
    startNow:
      'REG (139 ca) chỉ cần nhóm và `baselineDeadline` — tức là chạy được ngay sau khi Duy xong `ACD-04` và `ACD-12`, **không** phải chờ khung hay mốc. Làm REG trong lúc chờ chuỗi mốc hình thành, đừng ngồi không.',
    prime: [
      [
        'REG',
        'Cần `teamId` và đúng người: `ACD-04` (đặt `baselineDeadline` cho kỳ) → `ACD-12` (tạo nhóm) hoặc `ACD-11` (lấy nhóm do import tạo) → `ACD-13` (xem nhóm, lấy leader và GVHD). `tokenStudent` phải là leader của **chính nhóm đó**, `tokenLecturer` phải là GVHD của nhóm đó.',
      ],
      [
        '`SCH-01`…`SCH-08`',
        'Cần một mốc đang `SlotRegistration`: `FWK-14` → `ACD-17` → `ACD-20` (vai hội đồng) → `ACD-22` (tag bắt buộc) → `ACD-24`.',
      ],
      [
        '`SCH-09`…`SCH-23`',
        'Cần mốc đã sang `Scheduling`: chạy tiếp `SCH-04` (tạo slot) → `SCH-06` (GVHD khai rảnh) → `SCH-08` (nhóm đăng ký slot) → `ACD-24` lần nữa. Thiếu khai rảnh thì `SCH-10` chạy ra lịch rỗng, và đó **không** phải bug của solver.',
      ],
    ],
    blockedBy: [
      ['Lê Trần Bảo Duy', '`ACD-04` · `ACD-11`/`ACD-12` cho REG; `ACD-17`…`ACD-24` cho SCH'],
      ['Lê Giang', '`FWK-14` — `ACD-17` cần khung đã `Published`, nên nó chặn bạn qua một bước trung gian'],
    ],
    blocks: [
      ['Đỗ Hoàng Quốc Phong', '`SCH-23` công bố lịch — mở cửa sổ nộp bài, không có nó thì EVD không có bộ minh chứng nào'],
      ['Trương Gia Kiệt', '`SCH-14` · `SCH-15` · `SCH-19` — OBS cần `reviewSessionId` và `councilEmail` đúng là thành viên hội đồng của lượt đó'],
      ['Lê Giang', 'qua Kiệt: không có lượt thì không khoá được đánh giá, không khoá thì TRI không chạy'],
    ],
    notes: [
      [
        'Phần của bạn là phần **nặng nhất** cả nhóm',
        'Bạn {{MY_CASES}} ca, trung bình cả nhóm {{AVG}} ca/người. Chênh lệch này đến từ việc giữ nguyên ranh giới module của Report 2 §4 thay vì cắt module cho đều. Nếu cần san thì **chuyển cả REG** cho Kiệt (anh ấy là backup owner của REG ở cột `R`), đừng cắt đôi một module — `Điều kiện trước` của một module là của cả module.',
      ],
      [
        'Gán phòng **không** là tiền điều kiện của công bố lịch',
        '`BR-16`: `SCH-23` chạy được khi chưa gán phòng nào, và phòng thêm sau bằng `SCH-20`. Ca kiểm điều này quan trọng vì trực giác nói ngược lại.',
      ],
      [
        'Thay thành viên hội đồng khi lượt đang `InProgress` bị **chặn** — và `409` ở đó là PASS',
        '`SCH-19` trả `COUNCIL_NOT_REPLACEABLE`. Đây **không** phải ca `⛔`: mã lỗi đó là hành vi đang được chọn, nên trả đúng nó là ca PASS. Chỉ khi **mọi** lượt của hội đồng còn ở `Scheduled` thì mới thay được. Việc "có nên cho thay khi đang `InProgress`" còn chờ GVHD chốt (nội dung ở `docs/archive/triassess-srs-v1.0.md` §5.3 #10) — nếu GVHD đổi ý thì ca này đổi kết quả mong đợi, không phải đổi code test.',
      ],
      [
        '`FR-REG-09` có một nhánh **phản biện** dễ bỏ sót',
        'Sửa workflow đã chốt mở cho cả GVHD **và** phản biện của nhóm, qua `IsTeamReviewerAsync` — hàm này hỏi theo **NHÓM**, không theo lượt. Nên một người là phản biện của nhóm ở mốc nào cũng qua được cửa này; ca test phải có token phản biện, không chỉ token GVHD.',
      ],
      [
        'Mốc mới **không tự có tag tài liệu nào**',
        'Bộ tag bắt buộc còn chờ GVHD chốt (Report 3 §5.4 #6), nên `ACD-22` phải khai tay trước khi EVD của Phong test được ca "thiếu tài liệu bắt buộc". Không khai thì mọi bộ đều đủ điều kiện niêm phong.',
      ],
      [
        '`SCH-10` gọi **cùng bộ luật** mà `ACD-23` dùng',
        '`SchedulePublishReadiness` dùng chung giữa preflight của ACD và lệnh công bố lịch, nên hai bên không bao giờ lệch. Nếu `ACD-23` nói sẵn sàng mà `SCH-23` từ chối (hay ngược lại) thì đó là bug thật, không phải hai bộ luật khác nhau.',
      ],
    ],
  },

  {
    slug: 'truong-gia-kiet',
    name: 'Trương Gia Kiệt',
    code: 'KietTGSE182356',
    role: 'Member',
    own: [{ code: 'OBS' }, { code: 'RPT' }],
    raci: '`Module OBS — observations, council session recording, concurrent minutes` · `Module RPT — dashboards, exports, notifications` · `Software Test Document and system test execution` — ba dòng `D` ở Report 2 §4',
    headline:
      'Bạn ở **cuối chuỗi dữ liệu nhưng giữa chuỗi phụ thuộc**: OBS cần gần như mọi module trước nó, và `OBS-20` của bạn mở đường cho TRI, AI và dashboard của ANL. Bạn cũng là chủ sở hữu Software Test Document, nên kết quả của bốn người kia gom về bạn.',
    startNow:
      '`RPT-11`…`RPT-14` (chuông thông báo, 4 endpoint) chạy được với **bất kỳ** token nào ngay sau Bước 0 — không cần quyết định, không cần lượt. Làm chúng trước, rồi mồi dữ liệu cho phần còn lại.',
    prime: [
      ['`RPT-11`…`RPT-14`', '— **không cần mồi gì.** Token bất kỳ là đủ; danh sách rỗng là kết quả hợp lệ.'],
      [
        '`OBS-01`…`OBS-08` (trụ Internal, ghi theo nhóm)',
        'Cần `roundId` + `teamId` + `studentId`: `FWK-14` → `ACD-17` · `ACD-24` → `ACD-11`/`ACD-13`. **Ghi chúng TRƯỚC khi niêm phong** — `BR-40` khoá trụ Internal tại thời điểm `EVD-08`.',
      ],
      [
        '`OBS-09`…`OBS-26` (trụ External, biên bản, hồ sơ)',
        'Cần một lượt có bộ minh chứng đã `Sealed`: tiếp tục `SCH-04`…`SCH-23` → `EVD-05` · `EVD-08` → `ACD-24` (sang `Reviewing`) → `SCH-14` để lấy `reviewSessionId` → `OBS-19` (mở lượt). `councilEmail` trong environment phải **đúng là** thành viên hội đồng của lượt đó, nếu không mọi ca allow thành `403 FORBIDDEN_ASSIGNMENT`.',
      ],
      [
        '`RPT-01`…`RPT-10`',
        'Cần ít nhất **một quyết định đã `Published`**: `OBS-20` (khoá) → `OBS-21` (đóng lượt) → `TRI-06` → `TRI-08` → `TRI-09` (mọi thành viên duyệt, `BR-09`) → `TRI-11` (công bố).',
      ],
    ],
    blockedBy: [
      ['Trương Hoàng Phát', '`SCH-14`/`SCH-15`/`SCH-19` — không có lượt và hội đồng thì OBS không có gì để mở'],
      ['Đỗ Hoàng Quốc Phong', '`EVD-08` niêm phong — `OBS-19` đòi bộ minh chứng ở `Sealed`'],
      ['Lê Giang', '`TRI-11` công bố quyết định — `RPT-10` trả mảng rỗng trước đó (`BR-23`)'],
      ['Lê Trần Bảo Duy', '`ACD-24` — lượt chỉ mở được khi mốc đã sang `Reviewing`'],
    ],
    blocks: [
      ['Lê Giang', '`OBS-20` khoá đánh giá — **request chặn nhiều thứ nhì cả bộ**, sau `FWK-14`. `BR-31` giữ cả TRI phía sau nó'],
      ['Lê Trần Bảo Duy', '`OBS-20` — hội đồng chỉ đọc được kết quả AI và cho điểm defense sau khi khoá'],
      ['Đỗ Hoàng Quốc Phong', '`OBS-20` — dashboard ANL của nhóm bị che với hội đồng tới khi khoá (`BR-31`)'],
    ],
    notes: [
      [
        'Bạn là người bị chặn lâu nhất — **hãy tự mồi, đừng chờ**',
        'Cả bốn người kia đều ở phía trước bạn trong chuỗi. Nếu chạy cách B (database dùng chung) thì bạn là người cuối cùng có việc. Cách A (database riêng) biến bốn lần chờ người thành khoảng 25 request bấm Send — chọn cách A.',
      ],
      [
        '`FR-OBS-11` **chưa có kênh realtime (SignalR hub)**',
        'Mọi đường GHI biên bản đã qua REST đúng thiết kế, nhưng client phải tự nạp lại mới thấy dòng của người khác, nên **ngưỡng 2 giây của `NFR-03` chưa đạt**. ApiDog không test được hub này, nên đừng tìm cách — phần đó chờ hub được dựng.',
      ],
      [
        'Biên bản vẫn ghi được sau khi quyết định đã `Approved` — **lỗ đã biết**',
        '`MinuteEntryRights.IsEditable` chỉ đọc trạng thái lượt, chưa kiểm `MilestoneDecisions`. Luật thiếu này chỉ SIẾT nên nó không mở quyền cho ai, nhưng nếu bạn thử `OBS-23` sau khi quyết định đã `Approved` thì nó trả `201` thay vì `423`. Ghi vào Software Test Document, đừng mở issue mới — `CLAUDE.md` §6 đã có mục cho nó.',
      ],
      [
        'RPT **chỉ đọc** — mảng rỗng là PASS',
        'Không có quyết định `Published` thì `RPT-10` trả mảng rỗng, đúng thiết kế (`BR-23`). Sinh viên **không thấy gì** trước khi công bố: quyết định chưa công bố trả `404` với họ, **không phải `403`** — hai mã này dễ nhầm và chúng có ý nghĩa khác nhau.',
      ],
      [
        'Chair và Secretary sửa được **mọi** dòng biên bản',
        'Thành viên thường chỉ sửa dòng của mình. Ba token khác nhau cho cùng `OBS-24`: tác giả → `200`, Chair → `200` (và ghi lại ai sửa), thành viên khác → `403`. Thiếu token Chair thì ca này không chứng minh được gì.',
      ],
      [
        'Hai người sửa cùng một dòng: người thứ hai **bị từ chối kèm nội dung hiện tại**',
        'Không bao giờ ghi đè âm thầm. Ca này cần hai request `OBS-24` cùng `minuteEntryId` chạy sát nhau — dùng Run song song của ApiDog.',
      ],
      [
        'Ở mốc có Chair thì **chỉ Chair** mở, khoá và đóng lượt',
        'Review 1 và Review 2 thì thành viên hội đồng nào cũng được, và hành động được quy cho người đó. Nên `OBS-19`/`OBS-20`/`OBS-21` có kết quả **khác nhau theo mốc** với cùng một token — đọc `FR-OBS-10` trước khi kết luận FAIL.',
      ],
    ],
  },
];
