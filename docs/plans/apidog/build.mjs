// Sinh bộ test plan ApiDog từ MỘT nguồn: docs/plans/postman/spec/*.json (+ overrides của riêng ApiDog).
//
// Chạy:  node docs/plans/apidog/build.mjs
// Ra:    docs/plans/apidog/TriAssess.apidog_collection.json    — import vào ApiDog
//        docs/plans/apidog/TriAssess.apidog_environment.json   — import làm environment
//        docs/plans/apidog/scripts/pre-request.js              — để dán tay nếu import không giữ script
//        docs/plans/apidog/scripts/post-response.js
//        docs/plans/apidog-test-plan.md                        — tài liệu người đọc
//
// ── Vì sao DÙNG LẠI spec của Postman thay vì viết spec riêng ──────────────────────────────────
//
// 217 action của BE đã được mô tả đầy đủ một lần ở `docs/plans/postman/spec/*.json`: quyền, body,
// mã lỗi riêng, biến id, ghi chú nghiệp vụ. Viết bản thứ hai cho ApiDog là nhận hai nguồn sự thật
// cho cùng một hợp đồng HTTP, và nguồn thứ hai sẽ lệch ngay lần BE đổi endpoint đầu tiên. Nên:
//
//   - spec Postman   = hợp đồng của từng action (file này chỉ ĐỌC, không ghi vào đó),
//   - cases/*.json   = thứ CHỈ ApiDog cần: ca negative thêm tay, ca bị chặn, ca bỏ qua,
//   - build.mjs      = luật SINH RA ma trận ca test từ hai thứ trên.
//
// Bộ Postman giữ nguyên, chạy song song: `node docs/plans/postman/build.mjs` không đọc gì ở đây.
//
// ── Vì sao mỗi endpoint thành NHIỀU ca ───────────────────────────────────────────────────────
//
// `NFR-05` đòi mỗi endpoint phải test CẢ allow và deny, với ba mã 403 không được gộp. Một request
// một endpoint (cách của collection Postman) không ghi được điều đó: nó chỉ chứa ca allow, còn ca
// deny nằm ở một bảng cuối tài liệu để người test tự làm tay. Ở đây mỗi ca là một request RIÊNG
// trong ApiDog, có sẵn token sai vai, body thiếu field, id `999999` — bấm Send là ra kết quả.

import { readFileSync, writeFileSync, readdirSync, mkdirSync, existsSync } from 'node:fs';
import { dirname, join } from 'node:path';
import { fileURLToPath } from 'node:url';
import { MEMBERS, STEP_ZERO, SOLO_VS_SHARED, REPORT_BACK } from './members.mjs';

const here = dirname(fileURLToPath(import.meta.url));
const postmanSpecDir = join(here, '..', 'postman', 'spec');
const caseDir = join(here, 'cases');
const repoRoot = join(here, '..', '..', '..');

// ── Nạp spec ─────────────────────────────────────────────────────────────────────────────────
const allModules = readdirSync(postmanSpecDir)
  .filter((f) => f.endsWith('.json'))
  .map((f) => ({ file: f, ...JSON.parse(readFileSync(join(postmanSpecDir, f), 'utf8')) }))
  .sort((a, b) => a.wave - b.wave);

// Overrides của riêng ApiDog. Mỗi file `cases/<tên>.json` có hình dạng:
//   { "<endpoint id>": { "drop": ["403R"], "blocked": {...}, "add": [ {...} ], "cases": { "403A": {...} } } }
const overrides = {};
if (existsSync(caseDir)) {
  for (const f of readdirSync(caseDir).filter((x) => x.endsWith('.json')).sort()) {
    Object.assign(overrides, JSON.parse(readFileSync(join(caseDir, f), 'utf8')));
  }
}

// Tra endpoint theo id — cần cho việc giải tham chiếu `như \`AI-04\`` trong spec.
const byId = new Map();
for (const mod of allModules) for (const ep of mod.endpoints) byId.set(ep.id, { mod, ep });

// ── Biến ─────────────────────────────────────────────────────────────────────────────────────
//
// KHÁC bộ Postman một điểm có chủ ý: ở đây MỌI biến sống trong environment, và script ghi bằng
// `pm.environment.set`. Postman giải `{{x}}` theo thứ tự local → data → environment → collection
// nên bộ kia phải tách hai danh sách để environment không che giá trị script ghi vào collection.
// ApiDog ánh xạ collection variable của Postman thành "module variable" và environment vẫn thắng,
// nên cách an toàn duy nhất là KHÔNG khai biến ở hai chỗ: collection sinh ra ở đây không có mảng
// `variable` nào.

const ENV_INPUTS = [
  ['baseUrl', 'https://localhost:7209/api/v1', 'Gốc API. Đổi cổng theo profile đang chạy (https 7209 · http 5086).'],
  ['email', '', 'Tài khoản đăng nhập ở `SET-01`. Điền rồi Send `SET-01` — token tự gán cho mọi ca.'],
  ['password', '', 'Mật khẩu của tài khoản đó. Admin đầu tiên dùng `Seed:FirstAdminPassword`.'],
  ['adminEmail', '', 'Admin — chính `Seed:FirstAdminEmail` của bạn.'],
  ['pmEmail', '', 'Program Manager. Trên DB trống chưa có ai — xem §1.5.'],
  ['lecturerEmail', '', 'GVHD **của nhóm đang test**. Lấy từ file import giảng viên.'],
  ['councilEmail', '', 'Thành viên hội đồng THẬT của lượt đang test — lấy từ `SCH-14`.'],
  ['studentEmail', '', 'Leader **của nhóm đang test**. Lấy từ file import nhóm.'],
  [
    'otherLecturerEmail',
    '',
    'Giảng viên KHÔNG phải GVHD và KHÔNG ở hội đồng của lượt đang test. Dùng cho mọi ca `403 FORBIDDEN_ASSIGNMENT`.',
  ],
  [
    'otherStudentEmail',
    '',
    'Sinh viên của một nhóm KHÁC. Dùng cho ca `403 FORBIDDEN_ASSIGNMENT` của endpoint `+leader(team)` và `+member(team)`.',
  ],
  ['redirectUri', 'http://localhost:5173/auth/callback', 'Allow-list callback — dẫn xuất từ `Frontend:BaseUrl` + `Frontend:OAuthCallbackPath`.'],
  ['artifactTypeCode', 'Report3', 'Tag tài liệu dùng khi tải lên.'],
];

// Biến script tự ghi. Vẫn khai trong environment (để ApiDog hiện ô cho dễ nhìn) — khác bộ Postman
// vì ở đây chính environment là chỗ script ghi vào, nên không có chuyện che nhau.
const RUNTIME_VARS = [
  ['token', 'Access token của lần đăng nhập GẦN NHẤT. Ca nào để auth = *Inherit* thì đi bằng biến này.'],
  ['refreshToken', 'Refresh token của phiên hiện tại. Script pre-request dùng nó để tự xoay vòng token.'],
  ['activeEmail', 'Email của tài khoản đang đăng nhập — để biết `{{token}}` đang là của ai.'],
  ['activeRoles', 'Role của tài khoản đang đăng nhập, nối bằng dấu phẩy.'],
  ['tokenAdmin', 'Token gần nhất của một tài khoản role `Admin`.'],
  ['refreshTokenAdmin', 'Refresh token đi kèm `tokenAdmin` — để ca deny không chết vì token hết hạn.'],
  ['tokenPm', 'Token gần nhất của một tài khoản role `ProgramManager`.'],
  ['refreshTokenPm', 'Refresh token đi kèm `tokenPm`.'],
  ['tokenLecturer', 'Token gần nhất của một tài khoản role `Lecturer`.'],
  ['refreshTokenLecturer', 'Refresh token đi kèm `tokenLecturer`.'],
  ['tokenStudent', 'Token gần nhất của một tài khoản role `Student`.'],
  ['refreshTokenStudent', 'Refresh token đi kèm `tokenStudent`.'],
  ['tokenCouncil', 'Token của thành viên hội đồng — điền khi email đăng nhập trùng `{{councilEmail}}`.'],
  ['refreshTokenCouncil', 'Refresh token đi kèm `tokenCouncil`.'],
  ['tokenOtherLecturer', 'Token của giảng viên NGOÀI phân công — điền khi email trùng `{{otherLecturerEmail}}`.'],
  ['refreshTokenOtherLecturer', 'Refresh token đi kèm `tokenOtherLecturer`.'],
  ['tokenOtherStudent', 'Token của sinh viên nhóm KHÁC — điền khi email trùng `{{otherStudentEmail}}`.'],
  ['refreshTokenOtherStudent', 'Refresh token đi kèm `tokenOtherStudent`.'],
  ['userId', 'Người dùng đang xem ở USR. Tự điền sau khi đăng nhập (chính mình) hoặc sau `USR-01`.'],
  ['termId', 'Kỳ đang test. Tự điền sau `SET-08` hoặc `ACD-01`.'],
  ['importBatchId', 'Lần import gần nhất. Tự điền sau `SET-09` / `SET-11` / `ACD-08` / `ACD-09`.'],
  ['demoIssueId', 'Vấn đề ghi nhận lúc demo. Tự điền sau `OBS-13`.'],
  ['roundId', 'Mốc đang test. Tự điền sau `ACD-16`.'],
  ['teamId', 'Nhóm đang test. Tự điền sau `ACD-11`.'],
  [
    'otherTeamId',
    'Một nhóm KHÁC của cùng kỳ — ca `403 FORBIDDEN_ASSIGNMENT` nào cần một id ngoài phân công thì dùng nó. Lấy từ `ACD-11` (`data[1].id`).',
  ],
  ['studentId', 'Sinh viên trong nhóm. Lấy từ `ACD-13` (`members[].studentId`).'],
  ['lecturerId', 'Giảng viên cần thay trong hội đồng. Lấy từ `SCH-14`.'],
  ['newLecturerId', 'Giảng viên thay thế. Lấy từ `ACD-28` (people-lookup).'],
  ['frameworkId', 'Khung đang soạn. Tự điền sau `FWK-02`.'],
  ['claimId', 'Nhận định đang soạn. Tự điền sau `FWK-06`.'],
  ['claimDefinitionId', 'Nhận định của khung mốc. Lấy từ `OBS-01`.'],
  ['scoreComponentId', 'Thành phần điểm. Lấy từ `FWK-11`.'],
  ['registrationVersionId', 'Phiên bản phiếu đang soạn. Tự điền sau `REG-04`.'],
  ['useCaseId', 'Use case đang soạn. Tự điền sau `REG-11`.'],
  ['demoWorkflowId', 'Workflow đang soạn. Tự điền sau `REG-15`.'],
  ['timeSlotId', 'Slot thời gian. Tự điền sau `SCH-03`.'],
  ['scheduleRunId', 'Lần chạy xếp lịch. Tự điền sau `SCH-10`.'],
  ['councilId', 'Hội đồng. Tự điền sau `SCH-14`.'],
  ['councilSlotId', 'Council slot để gán phòng. Lấy từ `SCH-14`.'],
  ['roomId', 'Phòng. Tự điền sau `SCH-25`.'],
  ['reviewSessionId', 'Lượt review đang test. Lấy từ `SCH-14` hoặc `SCH-27` (`/me/schedule`).'],
  ['submissionId', 'Bộ minh chứng. Tự điền sau `EVD-04`.'],
  ['artifactId', 'Một phiên bản tài liệu. Tự điền sau `EVD-05`.'],
  ['minuteEntryId', 'Dòng biên bản. Tự điền sau `OBS-23`.'],
  ['minuteRowVersion', 'rowVersion của dòng biên bản — gửi qua `If-Match`.'],
  ['aiRunId', 'Lần chạy AI. Tự điền sau `AI-01`.'],
  ['aiFindingId', 'Nhận xét của AI. Lấy từ `AI-05`.'],
  ['claimResultId', 'Kết quả nhận định cần chốt. Lấy từ `TRI-02`.'],
  ['decisionId', 'Quyết định. Tự điền sau `TRI-06`.'],
  ['actionItemId', 'Mục cần xử lý. Tự điền sau `TRI-14`.'],
  ['notificationId', 'Thông báo. Tự điền sau `RPT-11`.'],
  ['reportId', 'Lần xuất báo cáo. Tự điền sau `RPT-02` / `RPT-06` / `USR-18`.'],
  ['privacyNoticeVersion', 'Phiên bản thông báo xử lý dữ liệu đang hiệu lực. Tự điền sau `SET-03`.'],
  ['sourceTermId', 'Kỳ nguồn khi clone chuỗi mốc.'],
  ['targetTermId', 'Kỳ đích khi clone chuỗi mốc (phải chưa có mốc nào).'],
];

const overlap = RUNTIME_VARS.map(([k]) => k).filter((k) => ENV_INPUTS.some(([e]) => e === k));
if (overlap.length) {
  throw new Error(`Biến khai hai lần: ${overlap.join(', ')}. Chọn ENV_INPUTS hoặc RUNTIME_VARS, không cả hai.`);
}

// Cặp (token, refresh token) mà script pre-request tự xoay vòng. Bộ Postman chỉ xoay cặp đang
// hoạt động, nên ca deny ghim `{{tokenStudent}}` sẽ trả `401 TOKEN_EXPIRED` sau 15 phút — tức là
// ca test `403 FORBIDDEN_ROLE` trông như PASS/FAIL ngẫu nhiên theo đồng hồ. Ở đây mọi cặp đều được
// xoay, vì ca deny là phần lớn bộ này.
const TOKEN_PAIRS = [
  ['token', 'refreshToken'],
  ['tokenAdmin', 'refreshTokenAdmin'],
  ['tokenPm', 'refreshTokenPm'],
  ['tokenLecturer', 'refreshTokenLecturer'],
  ['tokenStudent', 'refreshTokenStudent'],
  ['tokenCouncil', 'refreshTokenCouncil'],
  ['tokenOtherLecturer', 'refreshTokenOtherLecturer'],
  ['tokenOtherStudent', 'refreshTokenOtherStudent'],
];

// ── Script dùng chung ────────────────────────────────────────────────────────────────────────
const SAVE_HELPER = [
  '// Ghi biến. Viết vào environment TRƯỚC (ApiDog và Postman đều cho environment thắng),',
  '// rồi thử collection scope cho trường hợp bộ này chạy mà không chọn environment nào.',
  'const triSave = (k, v) => {',
  '    if (!k || v === undefined || v === null || v === "") return;',
  '    const s = String(v);',
  '    try { pm.environment.set(k, s); } catch (e) { /* không có environment đang chọn */ }',
  '    try { pm.collectionVariables.set(k, s); } catch (e) { /* ApiDog: module variable */ }',
  '};',
  'const triGet = (k) => {',
  '    try { const v = pm.variables.get(k); if (v) return String(v); } catch (e) { /* bỏ qua */ }',
  '    try { const v = pm.environment.get(k); if (v) return String(v); } catch (e) { /* bỏ qua */ }',
  '    return "";',
  '};',
];

const JWT_EXPIRY_FN = [
  'function triJwtExpiry(value) {',
  '    try {',
  '        const payload = value.split(".")[1].replace(/-/g, "+").replace(/_/g, "/");',
  '        const json = typeof atob === "function"',
  '            ? atob(payload)',
  '            : require("buffer").Buffer.from(payload, "base64").toString("utf8");',
  '        const exp = JSON.parse(json).exp;',
  '        return typeof exp === "number" ? exp * 1000 : null;',
  '    } catch (e) {',
  '        return null; // không phải JWT đọc được — để backend tự từ chối',
  '    }',
  '}',
];

const PRE_REQUEST = [
  '// TỰ GÁN TOKEN — phần 1/2: giữ cho MỌI token còn sống.',
  '//',
  '// Access token sống 15 phút (FR-AUTH-02). Bộ ApiDog này ghim token theo vai ở các ca deny của',
  '// NFR-05 (`{{tokenStudent}}` gọi endpoint của PM để lấy 403 FORBIDDEN_ROLE), nên một token hết',
  '// hạn không làm ca đó đỏ — nó làm ca đó trả 401 TOKEN_EXPIRED, tức là PASS/FAIL theo đồng hồ.',
  '// Vì vậy script xoay vòng CẢ TÁM cặp token, không chỉ cặp đang hoạt động.',
  ...SAVE_HELPER,
  '',
  ...JWT_EXPIRY_FN,
  '',
  'const url = pm.request.url.toString();',
  '',
  '// Request xác thực tự lo token của chúng — refresh ở đây sẽ thành đệ quy.',
  'if (/\\/auth\\/(login|refresh|google)/.test(url)) return;',
  '',
  'const PAIRS = ' + JSON.stringify(TOKEN_PAIRS) + ';',
  '',
  'PAIRS.forEach(function (pair) {',
  '    const tokenVar = pair[0];',
  '    const refreshVar = pair[1];',
  '',
  '    const token = triGet(tokenVar);',
  '    if (!token) return;                         // vai này chưa đăng nhập lần nào',
  '',
  '    const expiresAt = triJwtExpiry(token);',
  '    if (expiresAt === null) return;             // không đọc được exp — để server từ chối',
  '    if (expiresAt - Date.now() > 60000) return; // còn > 60 giây',
  '',
  '    const refreshToken = triGet(refreshVar);',
  '    if (!refreshToken) {',
  '        console.warn("⚠ {{" + tokenVar + "}} hết hạn và không có {{" + refreshVar + "}} — đăng nhập lại vai đó.");',
  '        return;',
  '    }',
  '',
  '    console.log("↻ " + tokenVar + " hết hạn — đang tự refresh…");',
  '',
  '    pm.sendRequest({',
  '        url: pm.variables.replaceIn("{{baseUrl}}/auth/refresh"),',
  '        method: "POST",',
  '        header: { "Content-Type": "application/json" },',
  '        body: { mode: "raw", raw: JSON.stringify({ refreshToken: refreshToken }) },',
  '    }, function (err, res) {',
  '        if (err || !res || res.code !== 200) {',
  '            console.warn("⚠ Refresh " + tokenVar + " thất bại — đăng nhập lại vai đó.");',
  '            return;',
  '        }',
  '',
  '        try {',
  '            const data = res.json().data;',
  '            triSave(tokenVar, data.accessToken);',
  '            triSave(refreshVar, data.refreshToken);',
  '            // Cặp đang hoạt động cũng là {{token}} — giữ cho hai chỗ không lệch.',
  '            if (tokenVar === "token") triSave("refreshToken", data.refreshToken);',
  '            console.log("✓ Đã refresh " + tokenVar);',
  '        } catch (e) {',
  '            console.warn("⚠ Không đọc được response của /auth/refresh.");',
  '        }',
  '    });',
  '});',
];

const POST_RESPONSE = [
  '// TỰ GÁN TOKEN — phần 2/2: bắt mọi response có phiên đăng nhập.',
  '//',
  '// Chạy sau MỌI ca, nên bất kỳ response nào mang `data.accessToken` — /auth/login, /auth/refresh,',
  '// /auth/google/callback — đều ghi lại {{token}} và cặp refresh của nó. Đổi tài khoản = đăng nhập',
  '// lại, không dán tay vào đâu.',
  '//',
  '// Token theo VAI được điền thêm theo `data.user.roles`, và ba biến "người ngoài phân công"',
  '// (tokenCouncil, tokenOtherLecturer, tokenOtherStudent) điền theo EMAIL — vì "ở hội đồng của lượt',
  '// này" và "không phải GVHD của nhóm này" là PHÂN CÔNG, không phải role, nên không đọc được từ JWT.',
  ...SAVE_HELPER,
  '',
  'let session = null;',
  'try {',
  '    const body = pm.response.json();',
  '    if (body && body.data && body.data.accessToken) session = body.data;',
  '} catch (e) {',
  '    session = null; // response không phải JSON (file tải về, 204, ProblemDetails)',
  '}',
  '',
  'if (session) {',
  '    triSave("token", session.accessToken);',
  '    triSave("refreshToken", session.refreshToken);',
  '',
  '    const user = session.user || {};',
  '    const roles = Array.isArray(user.roles) ? user.roles : [];',
  '    const email = String(user.email || "").toLowerCase();',
  '',
  '    triSave("activeEmail", user.email);',
  '    triSave("activeRoles", roles.join(","));',
  '    triSave("userId", user.id);',
  '',
  '    const pin = function (variable) {',
  '        triSave(variable, session.accessToken);',
  '        triSave("refresh" + variable.charAt(0).toUpperCase() + variable.slice(1), session.refreshToken);',
  '    };',
  '',
  '    // Một tài khoản có thể kiêm nhiều vai (PM thường kiêm Lecturer) — điền hết.',
  '    const byRole = {',
  '        Admin: "tokenAdmin",',
  '        ProgramManager: "tokenPm",',
  '        Lecturer: "tokenLecturer",',
  '        Student: "tokenStudent",',
  '    };',
  '    roles.forEach(function (role) { if (byRole[role]) pin(byRole[role]); });',
  '',
  '    // Ba biến theo EMAIL — phân công, không phải role.',
  '    const byEmail = {',
  '        councilEmail: "tokenCouncil",',
  '        otherLecturerEmail: "tokenOtherLecturer",',
  '        otherStudentEmail: "tokenOtherStudent",',
  '    };',
  '    Object.keys(byEmail).forEach(function (inputVar) {',
  '        const want = String(triGet(inputVar) || "").toLowerCase();',
  '        if (!want || !email || want !== email) return;',
  '        pin(byEmail[inputVar]);',
  '    });',
  '',
  '    console.log("🔑 Token đã gán cho " + user.email + " [" + roles.join(", ") + "]");',
  '}',
];

// ── Giải tham chiếu trong spec ───────────────────────────────────────────────────────────────
//
// Spec Postman viết tắt bằng tiếng người: `role: "như \`AI-04\`"`, `err: "… · các mã của \`ACD-17\`"`.
// Con người đọc hiểu ngay; máy sinh ma trận ca test thì không, và một endpoint `như AI-04` mà bị
// bỏ qua là một endpoint KHÔNG có ca deny nào. Nên giải tham chiếu trước khi sinh.
const REF = /`([A-Z]{3,4}-\d{2})`/;

function resolveRole(ep, depth = 0) {
  const raw = ep.role ?? '';
  if (depth > 3 || !/^như\s/.test(raw)) return raw;
  const m = raw.match(REF);
  const target = m && byId.get(m[1]);
  return target ? resolveRole(target.ep, depth + 1) : raw;
}

function resolveErr(ep, depth = 0) {
  const raw = ep.err ?? '';
  if (depth > 3) return raw;
  const m = raw.match(/các mã (?:của|thành phần nhóm như) `([A-Z]{3,4}-\d{2})`/);
  if (!m) return raw;
  const target = byId.get(m[1]);
  if (!target) return raw;
  return raw.replace(m[0], resolveErr(target.ep, depth + 1));
}

/** Tách `err` thành danh sách mã lỗi có cấu trúc. Phần không phải mã lỗi trả ở `prose`. */
function parseErr(text) {
  const codes = [];
  const prose = [];
  for (const piece of String(text ?? '')
    .split('·')
    .map((s) => s.trim())
    .filter(Boolean)) {
    if (/^—/.test(piece)) continue; // "— (chỉ mã dùng chung)"
    const m = piece.match(/^(\d{3})\s+([A-Z][A-Z0-9_]+)\s*(.*)$/);
    if (m) codes.push({ status: Number(m[1]), code: m[2], when: m[3].trim().replace(/^\((.*)\)$/, '$1') });
    else prose.push(piece);
  }
  return { codes, prose };
}

// ── Nhận dạng phân quyền từ cột `role` ──────────────────────────────────────────────────────
const ROLE_NAMES = ['Admin', 'ProgramManager', 'Lecturer', 'Student'];

function roleFacts(roleText) {
  const text = String(roleText ?? '');
  return {
    text,
    required: ROLE_NAMES.filter((r) => new RegExp(`\\b${r}\\b`).test(text)),
    isPublic: /^public\b/.test(text),
    isOpenRead: /^(any|đọc)\b/.test(text) || /nhiều vai/.test(text) || /\+member\(team\)\s*\|/.test(text),
    leader: /\+leader\(team\)/.test(text),
    supervisor: /\+supervisor\(team\)/.test(text),
    reviewer: /\+reviewer\(team\)/.test(text),
    member: /\+member\(team\)/.test(text),
    council: /\+council\(session\)|\+chair\(session\)/.test(text),
    self: /\+self/.test(text),
    judgmentLocked: /\+judgment-locked/.test(text),
  };
}

/** Token của một vai KHÔNG được phép — để lấy `403 FORBIDDEN_ROLE`. */
function denyRoleToken(facts) {
  if (facts.required.length === 1 && facts.required[0] === 'Student') {
    return { variable: 'tokenLecturer', who: 'giảng viên (không có role `Student`)' };
  }
  // Sinh viên cũng gọi được thì token sinh viên không cho ra ca bị chặn.
  if (facts.required.includes('Student') && !facts.required.includes('Admin')) {
    return { variable: 'tokenAdmin', who: 'Admin (không có role của endpoint)' };
  }
  if (facts.required.length) return { variable: 'tokenStudent', who: 'sinh viên (không có role của endpoint)' };
  return null;
}

/**
 * Token của người ĐÚNG role nhưng SAI phân công — để lấy `403 FORBIDDEN_ASSIGNMENT`.
 *
 * `path` chỉ dùng cho nhánh cuối: 25 endpoint ĐỌC của REG, OBS và TRI ghi cột *Quyền* là
 * `"đọc: nhiều vai"` — không có ký hiệu `+xxx(...)` nào để máy nhận ra — nhưng bảng lỗi của
 * chúng VẪN liệt kê `403 FORBIDDEN_ASSIGNMENT`. Bỏ qua nhánh đó là bỏ mất ca lớp 2 của đúng
 * những endpoint mà người ngoài nhóm hay gọi nhất, nên suy tài nguyên từ chính path.
 */
function denyAssignmentToken(facts, path = '') {
  if (facts.leader || facts.member) {
    return { variable: 'tokenOtherStudent', who: 'sinh viên của một nhóm KHÁC', what: 'chính nhóm của ca `OK`' };
  }
  if (facts.council) {
    return { variable: 'tokenOtherLecturer', who: 'giảng viên KHÔNG ở hội đồng của lượt này', what: 'chính lượt của ca `OK`' };
  }
  if (facts.supervisor || facts.reviewer) {
    return { variable: 'tokenOtherLecturer', who: 'giảng viên KHÔNG phải GVHD/phản biện của nhóm này', what: 'chính nhóm của ca `OK`' };
  }
  if (/\/teams\//.test(path)) {
    return { variable: 'tokenOtherStudent', who: 'sinh viên của một nhóm KHÁC', what: 'chính nhóm của ca `OK`' };
  }
  if (/\/(review-sessions|councils|decisions|submissions|artifacts|ai-runs|ai-findings)\//.test(path)) {
    return {
      variable: 'tokenOtherLecturer',
      who: 'giảng viên KHÔNG được phân công (không phải GVHD, không ở hội đồng của lượt)',
      what: 'chính tài nguyên của ca `OK`',
    };
  }
  return null;
}

/** Token của ca OK, suy từ cột `auth` của spec. */
const OK_TOKEN = {
  public: { variable: 'noauth', label: '`No Auth` — không gửi `Authorization`' },
  token: { variable: null, label: '*Inherit* — `Bearer {{token}}` của tài khoản vừa đăng nhập' },
  admin: { variable: 'tokenAdmin', label: '`{{tokenAdmin}}`' },
  pm: { variable: 'tokenPm', label: '`{{tokenPm}}`' },
  lecturer: { variable: 'tokenLecturer', label: '`{{tokenLecturer}}`' },
  student: { variable: 'tokenStudent', label: '`{{tokenStudent}}`' },
  council: { variable: 'tokenCouncil', label: '`{{tokenCouncil}}`' },
};

const KIND_LABEL = {
  ok: 'Happy path',
  auth: '401 — thiếu token',
  role: '403 — lớp 1 `NFR-05` (role)',
  assign: '403 — lớp 2 `NFR-05` (phân công)',
  lock: '403 — lớp 3 `NFR-05` (`BR-31`)',
  validation: '400 — validation',
  notfound: '404 — không tồn tại',
  paging: 'Phân trang',
  filter: 'Tham số query',
  error: 'Mã lỗi riêng',
  extra: 'Ca thêm tay',
};

// ── Tiện ích path / query ────────────────────────────────────────────────────────────────────
const pathOf = (p) => p.split('?')[0];
const queryOf = (p) => (p.includes('?') ? p.slice(p.indexOf('?') + 1) : '');

/** Tham số `{{var}}` cuối cùng của path — chỗ đổi thành `999999` để lấy `404`. */
function lastPathVar(p) {
  const vars = pathOf(p).match(/\{\{\w+\}\}/g);
  if (!vars) return null;
  const last = vars[vars.length - 1];
  // Biến không phải id số (ví dụ `{{artifactTypeCode}}`) thì không dùng cho ca 404.
  return /(Id|Version)\}\}$/.test(last) ? last : null;
}

const queryKeys = (p) =>
  queryOf(p)
    .split('&')
    .filter(Boolean)
    .map((kv) => kv.split('=')[0]);

function replaceQuery(p, changes) {
  const base = pathOf(p);
  const pairs = queryOf(p)
    .split('&')
    .filter(Boolean)
    .map((kv) => {
      const i = kv.indexOf('=');
      return [kv.slice(0, i), kv.slice(i + 1)];
    });
  for (const [k, v] of Object.entries(changes)) {
    const hit = pairs.find(([key]) => key === k);
    if (v === null) {
      if (hit) pairs.splice(pairs.indexOf(hit), 1);
    } else if (hit) hit[1] = v;
    else pairs.push([k, v]);
  }
  return pairs.length ? `${base}?${pairs.map(([k, v]) => `${k}=${v}`).join('&')}` : base;
}

const PROBLEM_NOTE = 'ProblemDetails RFC 9457 — bắt theo field `code`, KHÔNG theo `title` (§1.4).';

/**
 * Giá trị SAI KIỂU cho một field, để ca `400 VALIDATION_FAILED` luôn đúng.
 *
 * Vì sao phá KIỂU thay vì xoá field: spec ghi field bắt buộc bằng tiếng người ở cột `in`
 * (*"`members[]` ≥ 1 … — bắt buộc; `nameVi`, `description` …"*), nên máy không biết field nào
 * bắt buộc. Xoá một field TUỲ CHỌN thì request vẫn `200` và ca test đỏ oan — đã thấy ở `AI-01`,
 * nơi field đầu tiên của body là `forceRerun` tuỳ chọn. Sai kiểu thì model binding của ASP.NET
 * từ chối **bất kể** field bắt buộc hay không, và `InvalidModelStateResponseFactory` của
 * `Program.cs` map nó thành đúng `400 VALIDATION_FAILED` kèm `errors.<field>`.
 */
function breakType(value) {
  if (typeof value === 'number') return 'khong-phai-so';
  if (typeof value === 'boolean') return 'khong-phai-bool';
  if (typeof value === 'string') return 123456;
  if (Array.isArray(value)) return {};
  if (value && typeof value === 'object') return [];
  return undefined; // `null` — không suy ra được kiểu, thử field khác
}

// ── Sinh ma trận ca test ─────────────────────────────────────────────────────────────────────
function deriveCases(mod, ep) {
  const roleText = resolveRole(ep);
  const facts = roleFacts(roleText);
  const { codes, prose } = parseErr(resolveErr(ep));
  const ov = overrides[ep.id] ?? {};
  const dropped = new Set(ov.drop ?? []);
  const cases = [];

  // Mã lỗi nào đã được một ca derive phủ thì không sinh ca riêng nữa — gộp điều kiện vào `input`.
  const claimed = new Set();
  const claim = (status, code) => {
    const hit = codes.find((c) => c.status === status && c.code === code);
    if (hit) claimed.add(`${status} ${code}`);
    return hit?.when ?? '';
  };

  const push = (c) => {
    if (dropped.has(c.key)) return;
    const extra = (ov.cases ?? {})[c.key] ?? {};
    cases.push({ ...c, ...extra, id: `${ep.id}.${c.key}` });
  };

  const okToken = OK_TOKEN[ep.auth] ?? OK_TOKEN.token;

  // ── 1. Ca OK ───────────────────────────────────────────────────────────────────────────────
  push({
    key: 'OK',
    kind: 'ok',
    name: ep.name,
    status: ep.ok,
    code: ep.code ?? null,
    token: okToken.variable,
    tokenLabel: okToken.label,
    path: ep.path,
    body: ep.body,
    form: ep.form,
    headers: ep.headers,
    file: ep.file,
    capture: ep.capture,
    input: [
      ep.body ? 'Body JSON mẫu đã có trong request.' : ep.form ? 'Body `multipart/form-data` — chọn file ở part `file`.' : null,
      ep.in,
    ]
      .filter(Boolean)
      .join(' '),
    output:
      ep.ok === 204
        ? '`204 No Content` — **không có body**, nên cũng không có envelope.'
        : ep.file
          ? `\`${ep.ok}\` — **file nhị phân**, không bọc envelope. Kiểm \`Content-Disposition\` và kích thước > 0.`
          : ep.ok >= 400
            ? `\`${ep.ok}\`${ep.code ? ` \`${ep.code}\`` : ''} — ${ep.out}`
            : `\`${ep.ok}\` · \`data\` = ${ep.out}`,
    notes: [ep.fr, ep.note].filter(Boolean).join(' · '),
  });

  // ── 2. 401 — không có token ────────────────────────────────────────────────────────────────
  if (!facts.isPublic) {
    push({
      key: '401',
      kind: 'auth',
      name: 'Không gửi token',
      status: 401,
      code: 'UNAUTHENTICATED',
      token: 'noauth',
      tokenLabel: '`No Auth`',
      path: ep.path,
      body: ep.body,
      form: ep.form,
      headers: ep.headers,
      input: 'Y hệt ca `OK` nhưng **bỏ** header `Authorization` (ApiDog: tab *Auth* → `No Auth`).',
      output: '`401` `UNAUTHENTICATED` · ' + PROBLEM_NOTE,
      notes:
        'Lớp 0 của `NFR-05`. Token **hết hạn** cho mã `TOKEN_EXPIRED`, không phải mã này — hai mã khác nhau vì frontend xử lý khác nhau (`docs/api/README.md` §1.4).',
    });
  }

  // ── 3. 403 FORBIDDEN_ROLE — lớp 1 của NFR-05 ──────────────────────────────────────────────
  // `isOpenRead` (cột *Quyền* ghi `any` / `đọc` / `nhiều vai`) nghĩa là không có role nào bị
  // thiếu — trừ khi bảng lỗi của chính endpoint đó nói ngược lại.
  const roleDeny =
    facts.isPublic || (facts.isOpenRead && !codes.some((c) => c.code === 'FORBIDDEN_ROLE')) ? null : denyRoleToken(facts);
  if (roleDeny) {
    const when = claim(403, 'FORBIDDEN_ROLE');
    push({
      key: '403R',
      kind: 'role',
      name: 'Sai role tài khoản',
      status: 403,
      code: 'FORBIDDEN_ROLE',
      token: roleDeny.variable,
      tokenLabel: `\`{{${roleDeny.variable}}}\``,
      path: ep.path,
      body: ep.body,
      form: ep.form,
      headers: ep.headers,
      input: `Y hệt ca \`OK\` nhưng token là \`{{${roleDeny.variable}}}\` — ${roleDeny.who}.${when ? ` Spec ghi điều kiện: ${when}.` : ''}`,
      output: '`403` `FORBIDDEN_ROLE` · ' + PROBLEM_NOTE,
      notes: `Lớp 1 của \`NFR-05\` — role tài khoản. Endpoint đòi \`${facts.required.join(
        '` | `'
      )}\`. Trả \`404\` ở đây là **sai**: sai role thì người gọi vẫn được biết endpoint tồn tại.`,
    });
  }

  // ── 4. 403 FORBIDDEN_ASSIGNMENT — lớp 2 của NFR-05 ────────────────────────────────────────
  const assignDeny =
    denyAssignmentToken(facts, pathOf(ep.path)) ??
    // Bảng lỗi nói có `FORBIDDEN_ASSIGNMENT` nhưng path không cho biết tài nguyên nào — vẫn phải
    // có ca, chỉ là người test tự chọn người ngoài phân công.
    (codes.some((c) => c.code === 'FORBIDDEN_ASSIGNMENT')
      ? { variable: 'tokenOtherLecturer', who: 'người KHÔNG được phân công cho tài nguyên này', what: 'chính tài nguyên của ca `OK`' }
      : null);
  if (assignDeny) {
    const when = claim(403, 'FORBIDDEN_ASSIGNMENT');
    push({
      key: '403A',
      kind: 'assign',
      name: 'Đúng role, sai phân công',
      status: 403,
      code: 'FORBIDDEN_ASSIGNMENT',
      token: assignDeny.variable,
      tokenLabel: `\`{{${assignDeny.variable}}}\``,
      path: ep.path,
      body: ep.body,
      form: ep.form,
      headers: ep.headers,
      input: `Y hệt ca \`OK\` nhưng token là \`{{${assignDeny.variable}}}\` — ${assignDeny.who}, trong khi path vẫn trỏ ${assignDeny.what}.${
        when ? ` Spec ghi điều kiện: ${when}.` : ''
      }`,
      output: '`403` `FORBIDDEN_ASSIGNMENT` · ' + PROBLEM_NOTE,
      notes: `Lớp 2 của \`NFR-05\` — phân công (\`IAssignmentGuard\`). **Mã này khác \`FORBIDDEN_ROLE\`, đừng gộp.** Endpoint nào cố ý che sự tồn tại của tài nguyên thì \`404 NOT_FOUND\` mới đúng; bảng lỗi ở \`docs/api/${mod.doc}\` nói endpoint này thuộc loại nào.`,
    });
  }

  // ── 5. 403 FORBIDDEN_BEFORE_JUDGMENT_LOCK — lớp 3 của NFR-05 (BR-31) ──────────────────────
  if (facts.judgmentLocked || codes.some((c) => c.code === 'FORBIDDEN_BEFORE_JUDGMENT_LOCK')) {
    const when = claim(403, 'FORBIDDEN_BEFORE_JUDGMENT_LOCK');
    push({
      key: '403J',
      kind: 'lock',
      name: 'Hội đồng gọi trước khi khoá đánh giá',
      status: 403,
      code: 'FORBIDDEN_BEFORE_JUDGMENT_LOCK',
      token: 'tokenCouncil',
      tokenLabel: '`{{tokenCouncil}}`',
      path: ep.path,
      body: ep.body,
      form: ep.form,
      headers: ep.headers,
      input: `Y hệt ca \`OK\` nhưng chạy **trước** \`OBS-20\` (\`POST /review-sessions/{id}/lock-judgments\`), bằng \`{{tokenCouncil}}\`.${
        when ? ` Spec ghi điều kiện: ${when}.` : ''
      }`,
      output: '`403` `FORBIDDEN_BEFORE_JUDGMENT_LOCK` · ' + PROBLEM_NOTE,
      notes:
        'Lớp 3 của `NFR-05`, và là lớp **chỉ** `AnalyticsAccess` / `AiAccess` hiện thực (`BR-31`). GVHD **không** bị luật này chặn — trụ Internal của họ đã đóng tại lúc niêm phong (`BR-40`), nên gọi lại bằng `{{tokenLecturer}}` phải ra `200`.',
    });
  }

  // ── 6. 400 VALIDATION_FAILED ──────────────────────────────────────────────────────────────
  const bodyKeys = ep.body && !Array.isArray(ep.body) ? Object.keys(ep.body) : [];
  const requiredQuery = queryKeys(ep.path).filter((k) => /^(q|fromAt|sourceTermId)$/.test(k));
  const victimKey = bodyKeys.find((k) => breakType(ep.body[k]) !== undefined);
  if (victimKey) {
    const when = claim(400, 'VALIDATION_FAILED');
    push({
      key: '400',
      kind: 'validation',
      name: `Sai kiểu dữ liệu ở \`${victimKey}\``,
      status: 400,
      code: 'VALIDATION_FAILED',
      token: okToken.variable,
      tokenLabel: okToken.label,
      path: ep.path,
      body: { ...ep.body, [victimKey]: breakType(ep.body[victimKey]) },
      headers: ep.headers,
      input: `Body ca \`OK\` nhưng \`${victimKey}\` gửi **sai kiểu** (đã đặt sẵn trong request). Hai biến thể nữa cần thử: **xoá** từng field **bắt buộc** (danh sách ở cột *Gửi* của endpoint), và gửi body **rỗng** \`{}\`.${
        when ? ` Spec ghi điều kiện: ${when}.` : ''
      }`,
      output: `\`400\` \`VALIDATION_FAILED\`, và \`errors.${victimKey}\` là **mảng không rỗng**. ${PROBLEM_NOTE}`,
      notes:
        'Sai kiểu bị `InvalidModelStateResponseFactory` của `Program.cs` từ chối **trước khi** vào validator, nên ca này đúng kể cả khi field đó tuỳ chọn. `errors` là `{ tênField: [thông điệp] }`, tên field **camelCase** (field lồng ghi `components[0].weightPercent`). Mỗi nguyên nhân một mã riêng — gộp vào một mã chung là lỗi checklist PR §5 #6.',
    });
  } else if (requiredQuery.length) {
    const victim = requiredQuery[0];
    const when = claim(400, 'VALIDATION_FAILED');
    push({
      key: '400',
      kind: 'validation',
      name: `Thiếu query bắt buộc \`${victim}\``,
      status: 400,
      code: 'VALIDATION_FAILED',
      token: okToken.variable,
      tokenLabel: okToken.label,
      path: replaceQuery(ep.path, { [victim]: null }),
      headers: ep.headers,
      input: `Bỏ query \`${victim}\` khỏi URL ca \`OK\`.${when ? ` Spec ghi điều kiện: ${when}.` : ''}`,
      output: `\`400\` \`VALIDATION_FAILED\` kèm \`errors.${victim}\`. ${PROBLEM_NOTE}`,
      notes: 'Query thiếu đi qua cùng một pipeline validation với body, nên hình dạng `errors` giống hệt.',
    });
  }

  // ── 7. 404 NOT_FOUND ──────────────────────────────────────────────────────────────────────
  const victimVar = lastPathVar(ep.path);
  if (victimVar) {
    const when = claim(404, 'NOT_FOUND');
    push({
      key: '404',
      kind: 'notfound',
      name: `Id không tồn tại (${victimVar.replace(/[{}]/g, '')})`,
      status: 404,
      code: 'NOT_FOUND',
      token: okToken.variable,
      tokenLabel: okToken.label,
      path: ep.path.replace(victimVar, '999999'),
      body: ep.body,
      form: ep.form,
      headers: ep.headers,
      input: `Đổi \`${victimVar}\` trong path thành \`999999\`, giữ nguyên token và body ca \`OK\`.${when ? ` Spec ghi điều kiện: ${when}.` : ''}`,
      output: '`404` `NOT_FOUND` · ' + PROBLEM_NOTE,
      notes:
        'Mã này còn là câu trả lời cho *"không được phép biết nó tồn tại"* — id là số tuần tự nên không ai được dò sự tồn tại của nhóm khác (`backend/CLAUDE.md` §3.5).',
    });
  }

  // ── 8. Phân trang ─────────────────────────────────────────────────────────────────────────
  const qk = queryKeys(ep.path);
  if (qk.includes('pageSize')) {
    push({
      key: 'PAGE',
      kind: 'paging',
      name: 'Biên phân trang',
      status: 200,
      code: null,
      token: okToken.variable,
      tokenLabel: okToken.label,
      path: replaceQuery(ep.path, { page: '1', pageSize: '1' }),
      input: 'Ba lần Send: `page=1&pageSize=1` → `page=2&pageSize=1` → `page=9999&pageSize=1`.',
      output:
        '`200` cả ba lần. Lần 1 và 2: `data.length = 1`, và hai lần trả **phần tử khác nhau**. Lần 3: `data = []` nhưng `meta.pagination.totalItems` **không đổi**. `totalPages = ceil(totalItems / pageSize)` ở cả ba.',
      notes: '`docs/api/README.md` §1.5 — mặc định `page=1`, `pageSize=20`. Danh sách KHÔNG phân trang có `meta.pagination = null`.',
    });
    push({
      key: 'LIMIT',
      kind: 'paging',
      name: 'Vượt trần `pageSize`',
      status: 400,
      code: 'VALIDATION_FAILED',
      token: okToken.variable,
      tokenLabel: okToken.label,
      path: replaceQuery(ep.path, { page: '1', pageSize: '201' }),
      input: '`pageSize=201` (trần là 200). Thử thêm `pageSize=0` và `page=0`.',
      output: '`400` `VALIDATION_FAILED` kèm `errors.pageSize` (hoặc `errors.page`). ' + PROBLEM_NOTE,
      notes: 'Trần 200 là ràng buộc của §1.5 và phải nằm ở MỘT chỗ dùng chung, không hard-code ở từng handler (`NFR-21`).',
    });
  }

  // ── 9. Bộ lọc ─────────────────────────────────────────────────────────────────────────────
  // Chỉ `GET`: tham số query của một endpoint ghi (`POST /auth/logout?allSessions=true`) đổi dữ
  // liệu thật, nên nó thuộc ca nghiệp vụ của endpoint đó, không thuộc một ca "thử từng giá trị".
  const filters = qk.filter((k) => !['page', 'pageSize', 'sort'].includes(k));
  if (filters.length && ep.method === 'GET') {
    const isList = qk.includes('pageSize') || /\[\]/.test(ep.out ?? '');
    push({
      key: 'QUERY',
      kind: 'filter',
      name: `Tham số query \`${filters.join('`, `')}\``,
      status: 200,
      code: null,
      token: okToken.variable,
      tokenLabel: okToken.label,
      path: ep.path,
      input: `Lần lượt đổi từng giá trị của \`${filters.join('`, `')}\`${
        isList ? ', rồi Send một lần **bỏ hết** bộ lọc' : ', và thử một giá trị sai định dạng'
      }.`,
      output: isList
        ? '`200` mỗi lần. Số phần tử khi bỏ hết bộ lọc ≥ số phần tử khi có bộ lọc, và mọi phần tử trả về **thoả** bộ lọc đang gửi. Giá trị enum sai → `400 VALIDATION_FAILED`.'
        : '`200` với mỗi giá trị hợp lệ, và `data` **đổi theo** tham số. Giá trị sai định dạng hoặc ngoài enum → `400 VALIDATION_FAILED`; bỏ một tham số **bắt buộc** → `400` kèm `errors.<tên>`.',
      notes: isList
        ? 'Danh sách rỗng là một câu trả lời hợp lệ, không phải lỗi — đừng báo đỏ ca này khi `data = []`.'
        : 'Tham số ở đây **chọn** dữ liệu chứ không lọc danh sách, nên `data` phải đổi khi tham số đổi; không đổi là dấu hiệu tham số bị bỏ qua.',
    });
  }

  // ── 10. Mã lỗi riêng còn lại ──────────────────────────────────────────────────────────────
  let n = 0;
  for (const c of codes) {
    if (claimed.has(`${c.status} ${c.code}`)) continue;
    n += 1;
    push({
      key: `C${n}`,
      kind: 'error',
      name: c.code,
      status: c.status,
      code: c.code,
      token: okToken.variable,
      tokenLabel: okToken.label,
      path: ep.path,
      body: ep.body,
      form: ep.form,
      headers: ep.headers,
      input: c.when
        ? `Tạo điều kiện: ${c.when}. Giữ nguyên token và body ca \`OK\`.`
        : `Điều kiện gây ra mã này ở bảng lỗi của endpoint trong \`docs/api/${mod.doc}\`. Giữ nguyên token và body ca \`OK\`.`,
      output: `\`${c.status}\` \`${c.code}\`${c.when ? ` — ${c.when}` : ''}. ${PROBLEM_NOTE}`,
      notes: `Mã **riêng** của endpoint, không phải mã dùng chung.${ep.fr ? ` ${ep.fr}` : ''}`,
    });
  }

  // ── 11. Ca thêm tay từ cases/*.json ───────────────────────────────────────────────────────
  for (const extra of ov.add ?? []) {
    cases.push({
      kind: 'extra',
      token: okToken.variable,
      tokenLabel: extra.token ? `\`{{${extra.token}}}\`` : okToken.label,
      path: ep.path,
      ...extra,
      id: `${ep.id}.${extra.key}`,
    });
  }

  // Ca bị chặn. `blocked` ở cấp endpoint áp cho mọi ca, TRỪ những key ở `blockedExcept` — và
  // danh sách miễn trừ đó là thứ bắt buộc phải có, không phải tiện nghi: phân quyền chạy TRƯỚC
  // quy tắc nghiệp vụ, nên một endpoint bị chặn vì dữ liệu chưa có (`TRI-20` thiếu khung
  // `ScoreMatrix`) vẫn trả đúng `401`, `403` và `404` — đánh dấu cả chúng là "chưa test được" thì
  // mất 15 ca lớp `NFR-05` mà thật ra chạy được ngay. Một ca lẻ cũng miễn trừ được bằng
  // `cases.<key>.blocked = null`.
  if (ov.blocked) {
    const except = new Set(ov.blockedExcept ?? []);
    for (const c of cases) if (c.blocked === undefined && !except.has(c.key)) c.blocked = ov.blocked;
  }

  return { cases, prose, facts, roleText };
}

// ── Dựng collection (Postman v2.1 — đường import của ApiDog) ─────────────────────────────────
function assertions(c) {
  const lines = [`pm.test("HTTP ${c.status}", function () { pm.response.to.have.status(${c.status}); });`];

  const successWithBody = c.status >= 200 && c.status < 300 && c.status !== 204 && !c.file;
  if (successWithBody) {
    lines.push(
      'pm.test("Envelope {success,data,meta}", function () {',
      '    const b = pm.response.json();',
      '    pm.expect(b.success).to.eql(true);',
      '    pm.expect(b).to.have.property("data");',
      '    pm.expect(b).to.have.property("meta");',
      '});'
    );
  }
  if (c.status >= 400) {
    lines.push(
      'pm.test("ProblemDetails RFC 9457", function () {',
      '    const b = pm.response.json();',
      '    pm.expect(b).to.have.property("code");',
      '    pm.expect(b).to.have.property("traceId");',
      '    pm.expect(b.status).to.eql(pm.response.code);',
      '});'
    );
  }
  if (c.status >= 400 && c.code) {
    lines.push(`pm.test("code = ${c.code}", function () {`, `    pm.expect(pm.response.json().code).to.eql("${c.code}");`, '});');
  }
  if (c.code === 'VALIDATION_FAILED' && /errors\.(\w+)/.test(c.output ?? '')) {
    const field = c.output.match(/errors\.(\w+)/)[1];
    lines.push(
      `pm.test("errors.${field} không rỗng", function () {`,
      '    const e = pm.response.json().errors || {};',
      `    pm.expect(e).to.have.property("${field}");`,
      `    pm.expect(e["${field}"]).to.be.an("array").that.is.not.empty;`,
      '});'
    );
  }
  if (c.kind === 'paging' && c.status === 200) {
    lines.push(
      'pm.test("meta.pagination tự nhất quán", function () {',
      '    const p = pm.response.json().meta.pagination;',
      '    pm.expect(p, "endpoint phân trang phải có meta.pagination").to.not.be.null;',
      '    pm.expect(p.totalPages).to.eql(Math.ceil(p.totalItems / p.pageSize));',
      '});'
    );
  }

  const captures = Object.entries(c.capture ?? {});
  if (captures.length) {
    lines.push('', ...SAVE_HELPER);
    for (const [varName, expr] of captures) {
      lines.push(
        `// lưu ${varName} cho các ca sau`,
        'try {',
        `    triSave("${varName}", pm.response.json().${expr});`,
        '} catch (e) { /* response không phải JSON */ }'
      );
    }
  }
  if (c.script) lines.push('', ...c.script);
  return lines;
}

function caseRequest(mod, ep, c) {
  const headers = [];
  if (c.body) headers.push({ key: 'Content-Type', value: 'application/json' });
  for (const [key, value] of Object.entries(c.headers ?? {})) headers.push({ key, value });

  const request = {
    method: ep.method,
    header: headers,
    // URL dạng CHUỖI: ApiDog và Postman đều tự tách path/query khi import, và `{{baseUrl}}`
    // (đã chứa `/api/v1`) không bị hiểu thành host rồi bị cắt mất.
    url: `{{baseUrl}}${c.path ?? ep.path}`,
    // Mô tả giữ ngắn CÓ CHỦ Ý: nó được nhân ra 1 400 lần trong một file JSON, và những gì đúng
    // cho cả endpoint (quyền, hợp đồng, ghi chú nghiệp vụ) đã nằm ở mô tả của folder endpoint
    // ngay phía trên — ApiDog hiện cả hai.
    description: [
      `**${c.id}** · ${KIND_LABEL[c.kind] ?? c.kind} · mong đợi \`${c.status}\`${c.code ? ` \`${c.code}\`` : ''} · token ${c.tokenLabel}`,
      ...(c.blocked ? ['', `> ⛔ **Chưa test được:** ${c.blocked.why} (${c.blocked.ref})`] : []),
      '',
      `**Data input.** ${c.input}`,
      '',
      `**Expected output.** ${c.output}`,
      ...(c.notes ? ['', `**Notes.** ${c.notes}`] : []),
    ].join('\n'),
  };

  if (c.token === 'noauth') request.auth = { type: 'noauth' };
  else if (c.token) request.auth = { type: 'bearer', bearer: [{ key: 'token', value: `{{${c.token}}}`, type: 'string' }] };
  // c.token == null ⇒ không khai auth ⇒ thừa hưởng collection auth = Bearer {{token}}

  if (c.body) {
    request.body = { mode: 'raw', raw: JSON.stringify(c.body, null, 2), options: { raw: { language: 'json' } } };
  } else if (c.form) {
    request.body = {
      mode: 'formdata',
      formdata: c.form.map((f) => (f.type === 'file' ? { key: f.key, type: 'file', src: [] } : { key: f.key, value: f.value, type: 'text' })),
    };
  }

  // Ca `kind: "error"` có `name` = chính mã lỗi, nên đừng in mã hai lần trong một tiêu đề.
  const title = [`${c.id}`, `${c.status}${c.code ? ` ${c.code}` : ''}`, c.name === c.code ? null : c.name]
    .filter(Boolean)
    .join(' · ');

  return {
    name: title,
    event: [{ listen: 'test', script: { type: 'text/javascript', exec: assertions(c) } }],
    request,
  };
}

const built = allModules.map((mod) => ({
  mod,
  endpoints: mod.endpoints.map((ep) => ({ ep, ...deriveCases(mod, ep) })),
}));

const setupGroups = built.filter((g) => g.mod.wave < 0);
const moduleGroups = built.filter((g) => g.mod.wave >= 0);

const caseCount = (group) => group.endpoints.reduce((n, e) => n + e.cases.length, 0);

function endpointFolder(mod, entry) {
  const { ep, cases } = entry;
  return {
    name: `${ep.id} · ${ep.method} ${pathOf(ep.path)}`,
    description: [
      `**${ep.id} — ${ep.name}** · ${cases.length} ca`,
      '',
      `- Quyền: ${resolveRole(ep)}${ep.fr ? ` · ${ep.fr}` : ''}`,
      `- Gửi: ${ep.in}`,
      `- Nhận \`${ep.ok}\`: ${ep.out}`,
      ...(ep.note ? ['', `> ${ep.note}`] : []),
      '',
      `Hợp đồng đầy đủ: \`docs/api/${mod.doc}\` · ghi chú từ code: \`docs/api/endpoint-notes.md\``,
    ].join('\n'),
    item: cases.map((c) => caseRequest(mod, ep, c)),
  };
}

function moduleFolder(name, group) {
  return {
    name,
    description: [
      `**${group.mod.code} — ${group.mod.name}** · ${group.mod.frs} · ${group.endpoints.length} endpoint · **${caseCount(group)} ca**`,
      '',
      `Điều kiện trước: ${group.mod.pre}`,
      ...(group.mod.note ? ['', group.mod.note] : []),
    ].join('\n'),
    item: group.endpoints.map((e) => endpointFolder(group.mod, e)),
  };
}

const collection = {
  info: {
    _postman_id: 'c3f7a914-6b28-4e71-9d04-triassessapidog',
    name: 'TriAssess API v1 — ApiDog test plan (217 action)',
    description: [
      'Sinh tự động từ `docs/plans/postman/spec/*.json` + `docs/plans/apidog/cases/*.json` —',
      '**đừng sửa trực tiếp trong ApiDog**, sửa spec rồi chạy `node docs/plans/apidog/build.mjs`',
      'và import lại.',
      '',
      '**Cây thư mục ba tầng:** module → endpoint → **ca test**. Mỗi ca là một request riêng đã có',
      'sẵn token đúng/sai vai, body thiếu field, id `999999` — bấm Send là ra kết quả, không phải',
      'sửa gì.',
      '',
      '**Token tự gán.** Collection auth là `Bearer {{token}}`; ca nào cần một vai cụ thể thì ghim',
      '`{{tokenPm}}`, `{{tokenStudent}}`, `{{tokenOtherLecturer}}`… Script cấp collection ghi các',
      'biến đó từ mọi response đăng nhập, và tự `/auth/refresh` **cả tám** cặp token khi chúng sắp',
      'hết hạn — nếu không thì ca `403 FORBIDDEN_ROLE` sẽ trả `401 TOKEN_EXPIRED` sau 15 phút.',
      '',
      '**Nếu ApiDog không giữ script cấp collection sau khi import** (tài liệu của ApiDog không',
      'khẳng định điều đó), dán tay hai file `docs/plans/apidog/scripts/*.js` vào Pre/Post Processor',
      'cấp project — xem `docs/plans/apidog/README.md` §3.',
      '',
      '**Thứ tự chạy:** `_SETUP` trước (DB trống thì đây là đường duy nhất có dữ liệu), rồi 12 folder',
      'module từ trên xuống. Tài liệu kèm theo: `docs/plans/apidog-test-plan.md`.',
    ].join('\n'),
    schema: 'https://schema.getpostman.com/json/collection/v2.1.0/collection.json',
  },
  auth: { type: 'bearer', bearer: [{ key: 'token', value: '{{token}}', type: 'string' }] },
  event: [
    { listen: 'prerequest', script: { type: 'text/javascript', exec: PRE_REQUEST } },
    { listen: 'test', script: { type: 'text/javascript', exec: POST_RESPONSE } },
  ],
  item: [
    ...setupGroups.map((g) => moduleFolder(`_SETUP — ${g.mod.name}`, g)),
    ...moduleGroups.map((g, i) => moduleFolder(`${String(i).padStart(2, '0')} — ${g.mod.code} · ${g.mod.name}`, g)),
  ],
};

writeFileSync(join(here, 'TriAssess.apidog_collection.json'), JSON.stringify(collection, null, 2) + '\n', 'utf8');

// ── Environment ──────────────────────────────────────────────────────────────────────────────
const environment = {
  id: 'e5d7c9b1-2a4f-4c6e-8b0d-triassessapidogen',
  name: 'TriAssess — Local (ApiDog)',
  values: [
    ...ENV_INPUTS.map(([key, value, description]) => ({ key, value, type: 'default', enabled: true, description })),
    ...RUNTIME_VARS.map(([key, description]) => ({
      key,
      value: '',
      type: 'default',
      enabled: true,
      description: `(script tự ghi) ${description}`,
    })),
  ],
  _postman_variable_scope: 'environment',
};

writeFileSync(join(here, 'TriAssess.apidog_environment.json'), JSON.stringify(environment, null, 2) + '\n', 'utf8');

// ── Hai script để dán tay ────────────────────────────────────────────────────────────────────
const scriptDir = join(here, 'scripts');
mkdirSync(scriptDir, { recursive: true });

const SCRIPT_HEADER = [
  '// ⚠ FILE NÀY ĐƯỢC SINH RA bởi docs/plans/apidog/build.mjs — đừng sửa tay.',
  '//',
  '// Dán vào ApiDog khi import không giữ được script cấp collection:',
  '//   Project Settings → Pre/Post Processors → Custom Script.',
  '// Xem docs/plans/apidog/README.md §3.',
  '',
];

writeFileSync(join(scriptDir, 'pre-request.js'), [...SCRIPT_HEADER, ...PRE_REQUEST].join('\n') + '\n', 'utf8');
writeFileSync(join(scriptDir, 'post-response.js'), [...SCRIPT_HEADER, ...POST_RESPONSE].join('\n') + '\n', 'utf8');

// ── Tài liệu ─────────────────────────────────────────────────────────────────────────────────
const esc = (s) =>
  String(s ?? '')
    .replace(/\|/g, '\\|')
    .replace(/\n+/g, ' ')
    .trim();

const moduleCaseTotal = moduleGroups.reduce((n, g) => n + caseCount(g), 0);
const setupCaseTotal = setupGroups.reduce((n, g) => n + caseCount(g), 0);
const moduleEpTotal = moduleGroups.reduce((n, g) => n + g.endpoints.length, 0);
const setupEpTotal = setupGroups.reduce((n, g) => n + g.endpoints.length, 0);

const allCases = built.flatMap((g) => g.endpoints.flatMap((e) => e.cases.map((c) => ({ ...c, mod: g.mod, ep: e.ep }))));
const blockedCases = allCases.filter((c) => c.blocked);

const kindTotals = {};
for (const c of allCases) kindTotals[c.kind] = (kindTotals[c.kind] ?? 0) + 1;

const kindsOf = (group) => {
  const t = {};
  for (const e of group.endpoints) for (const c of e.cases) t[c.kind] = (t[c.kind] ?? 0) + 1;
  return t;
};

/**
 * Tên file bảng ca của một đợt. Bảng ca được tách ra file riêng, KHÔNG nằm trong
 * `apidog-test-plan.md`: 1 395 ca × một dòng là ~800 KB, và GitHub ngừng render markdown ở
 * khoảng 512 KB — tức là đúng cái file mà người test cần mở lại là file không mở được trên web.
 * Tách theo ĐỢT cũng khớp cách dùng: một buổi test chạy một đợt, không chạy cả 12.
 */
const waveFile = (group, i) => (group.mod.wave < 0 ? '_setup.md' : `${String(i).padStart(2, '0')}-${group.mod.code.toLowerCase()}.md`);

/**
 * Một mục module: bảng tóm tắt + bảng endpoint + bảng ca test.
 *
 * `apiPrefix` là đường tới `docs/api/` TÍNH TỪ thư mục của file sẽ chứa mục này. Nó phải là tham
 * số chứ không hằng số vì mục này được chèn vào hai nơi ở hai độ sâu khác nhau (`waves/` và
 * `members/`), và một link `../api/x.md` viết cứng sẽ trỏ vào `docs/plans/apidog/api/` — một
 * thư mục không tồn tại.
 */
function moduleSection(heading, group, apiPrefix = '../../../api') {
  const { mod } = group;
  const rows = group.endpoints
    .flatMap((e) =>
      e.cases.map(
        (c) =>
          `| ${c.blocked ? '⛔ ' : ''}\`${c.id}\` | ${KIND_LABEL[c.kind] ?? c.kind} | ${c.tokenLabel} | ${esc(c.input)} | ${esc(
            c.output
          )} | ${esc(c.blocked ? `⛔ ${c.blocked.why} (${c.blocked.ref}) · ${c.notes ?? ''}` : c.notes)} | ☐ |`
      )
    )
    .join('\n');

  const epRows = group.endpoints
    .map((e) => `| \`${e.ep.id}\` | \`${e.ep.method} ${pathOf(e.ep.path)}\` | ${esc(resolveRole(e.ep))} | ${e.cases.length} |`)
    .join('\n');

  return [
    heading,
    '',
    '| | |',
    '| --- | --- |',
    `| Function | ${mod.frs} |`,
    `| Endpoint | **${group.endpoints.length}** |`,
    `| Ca test | **${caseCount(group)}** — ${Object.entries(kindsOf(group))
      .map(([k, v]) => `${v} ${KIND_LABEL[k] ?? k}`)
      .join(' · ')} |`,
    `| Hợp đồng đầy đủ | [\`docs/api/${mod.doc}\`](${apiPrefix}/${mod.doc}) |`,
    `| Điều kiện trước | ${esc(mod.pre)} |`,
    '',
    ...(mod.note ? [mod.note, ''] : []),
    '**Endpoint của đợt này:**',
    '',
    '| Mã | Endpoint | Quyền | Số ca |',
    '| --- | --- | --- | --- |',
    epRows,
    '',
    '**Ca test:**',
    '',
    '| Ca | Loại | Token | Data input | Expected output | Notes | ✔ |',
    '| --- | --- | --- | --- | --- | --- | --- |',
    rows,
    '',
    ...(mod.after ? [mod.after, ''] : []),
  ].join('\n');
}

// Cùng một bộ placeholder áp cho CẢ doc-intro và doc-outro: con số nào xuất hiện ở hai chỗ thì
// không có đường nào để chúng lệch nhau.
const fill = (template) =>
  template
    .replaceAll('{{CASE_TOTAL}}', String(moduleCaseTotal))
  .replaceAll('{{SETUP_CASE_TOTAL}}', String(setupCaseTotal))
  .replaceAll('{{EP_TOTAL}}', String(moduleEpTotal))
  .replaceAll('{{SETUP_EP_TOTAL}}', String(setupEpTotal))
  .replaceAll('{{GRAND_TOTAL}}', String(moduleCaseTotal + setupCaseTotal))
  .replaceAll('{{BLOCKED_COUNT}}', String(blockedCases.length))
  .replaceAll(
    '{{KIND_TABLE}}',
    Object.entries(KIND_LABEL)
      .filter(([k]) => kindTotals[k])
      .map(([k, label]) => `| ${label} | ${kindTotals[k]} |`)
      .join('\n')
  )
  .replaceAll(
    '{{BLOCKED_TABLE}}',
    blockedCases.length
      ? blockedCases
          .map((c) => `| \`${c.id}\` | \`${c.ep.method} ${pathOf(c.ep.path)}\` | ${esc(c.blocked.why)} | ${c.blocked.ref} |`)
          .join('\n')
      : '| — | — | Không có ca nào bị chặn | — |'
  );

const head = fill(readFileSync(join(here, 'doc-intro.md'), 'utf8'));
const tail = fill(readFileSync(join(here, 'doc-outro.md'), 'utf8'));

// ── Một file bảng ca cho mỗi đợt ─────────────────────────────────────────────────────────────
const waveDir = join(here, 'waves');
mkdirSync(waveDir, { recursive: true });

const WAVE_HEADER = (title) =>
  [
    `# ${title}`,
    '',
    '> **File này được SINH RA** bởi `node docs/plans/apidog/build.mjs` — sửa spec rồi chạy lại,',
    '> đừng sửa tay. Quy ước đọc bảng, cách import và bảy tài khoản cần có ở',
    '> [`apidog-test-plan.md`](../../apidog-test-plan.md).',
    '',
  ].join('\n');

const waveLinks = [];

for (const [i, g] of [...setupGroups, ...moduleGroups].entries()) {
  const isSetup = g.mod.wave < 0;
  const waveIndex = isSetup ? -1 : i - setupGroups.length;
  const file = waveFile(g, waveIndex);
  const title = isSetup ? `Folder \`_SETUP\` — ${g.mod.name}` : `Đợt ${waveIndex} — ${g.mod.code} · ${g.mod.name}`;

  writeFileSync(join(waveDir, file), WAVE_HEADER(title) + moduleSection('## Bảng ca test', g), 'utf8');
  waveLinks.push({ group: g, file, waveIndex, isSetup });
}

// Bảng mục lục trong tài liệu chính — con số lấy từ chính dữ liệu vừa sinh, không gõ tay.
const waveIndexTable = waveLinks
  .map(({ group, file, waveIndex, isSetup }) => {
    const t = kindsOf(group);
    const deny = (t.auth ?? 0) + (t.role ?? 0) + (t.assign ?? 0) + (t.lock ?? 0);
    return `| ${isSetup ? '`_SETUP`' : `Đợt ${waveIndex}`} | **${group.mod.code}** — ${group.mod.name} | [\`waves/${file}\`](apidog/waves/${file}) | ${
      group.endpoints.length
    } | ${caseCount(group)} | ${t.ok ?? 0} | ${deny} | ${group.mod.frs} |`;
  })
  .join('\n');

writeFileSync(
  join(repoRoot, 'docs', 'plans', 'apidog-test-plan.md'),
  [head.replaceAll('{{WAVE_INDEX}}', waveIndexTable), tail].join('\n'),
  'utf8'
);

// ── Một file cho mỗi thành viên ───────────────────────────────────────────────────────────────
//
// Năm file này KHÔNG mang hợp đồng HTTP nào của riêng mình: chúng cắt cùng một ma trận ca test
// theo chủ sở hữu module ở `members.mjs`. Nên đổi một endpoint là sửa spec một chỗ, và cả bảng
// chung, 13 file đợt lẫn 5 file thành viên đổi theo trong cùng một lần chạy.
const memberDir = join(here, 'members');
mkdirSync(memberDir, { recursive: true });

/** Lọc endpoint của một module theo phần một người sở hữu. Trả `null` nếu người đó không giữ gì. */
const sliceGroup = (want) => {
  const g = built.find((x) => x.mod.code === want.code);
  if (!g) throw new Error(`members.mjs trỏ tới module không có trong spec: ${want.code}`);
  const endpoints = want.only ? g.endpoints.filter((e) => want.only(e.ep.id)) : g.endpoints;
  if (!endpoints.length) throw new Error(`members.mjs: ${want.code} lọc ra 0 endpoint`);
  return { mod: g.mod, endpoints, label: want.label };
};

const shares = MEMBERS.map((m) => {
  const groups = m.own.map(sliceGroup);
  return { ...m, groups, cases: groups.reduce((n, g) => n + caseCount(g), 0), eps: groups.reduce((n, g) => n + g.endpoints.length, 0) };
});

// Mọi ca phải thuộc đúng MỘT người. Một endpoint bị bỏ sót là một endpoint không ai test, và
// không có cách nào nhìn ra điều đó bằng mắt trên 236 endpoint — nên để build đỏ ngay ở đây.
const assignedEp = shares.flatMap((s) => s.groups.flatMap((g) => g.endpoints.map((e) => e.ep.id)));
const dupEp = assignedEp.filter((id, i) => assignedEp.indexOf(id) !== i);
if (dupEp.length) throw new Error(`endpoint được chia cho nhiều người: ${[...new Set(dupEp)].join(', ')}`);
const missingEp = moduleGroups.flatMap((g) => g.endpoints.map((e) => e.ep.id)).filter((id) => !assignedEp.includes(id));
if (missingEp.length) throw new Error(`endpoint không thuộc về ai: ${missingEp.join(', ')}`);

const avgCases = Math.round(shares.reduce((n, s) => n + s.cases, 0) / shares.length);

// Bảng "ai giữ gì" — chèn vào CẢ năm file, để ai cũng biết nhắn ai khi mồi dữ liệu hỏng. Ở bảng
// này chỉ cần MÃ module: ranh giới chi tiết của phần bị cắt đã có ở §1 của chính người đó.
const whoOwnsWhat = shares
  .map((s) => {
    const codes = s.groups.map((g) => `**${g.mod.code}**${g.label ? ' *(một phần)*' : ''}`).join(' · ');
    return `| ${s.name} | ${codes} | ${s.eps} | **${s.cases}** |`;
  })
  .join('\n');

const memberFiles = [];

for (const [i, s] of shares.entries()) {
  const blocked = s.groups.flatMap((g) => g.endpoints.flatMap((e) => e.cases.filter((c) => c.blocked).map((c) => ({ ...c, ep: e.ep }))));

  // Con số trong prose của `members.mjs` đi qua đây, không gõ tay: chia lại phần cho ai thì mọi
  // câu "bạn N ca" tự đổi theo. Một câu nói sai số ca là một câu người test tin rồi tính sai việc.
  const fillMine = (t) => String(t ?? '').replaceAll('{{MY_CASES}}', String(s.cases)).replaceAll('{{AVG}}', String(avgCases));

  const body = [
    `# Test plan ApiDog — ${s.name}`,
    '',
    '> **File này được SINH RA** bởi `node docs/plans/apidog/build.mjs` — sửa `docs/plans/apidog/members.mjs`',
    '> rồi chạy lại, đừng sửa tay. Quy ước đọc bảng ca, cách import và bảy tài khoản cần có ở',
    '> [`apidog-test-plan.md`](../../apidog-test-plan.md).',
    '',
    `**${s.name}** · \`${s.code}\` · ${s.role} · phần của bạn: **${s.eps} endpoint · ${s.cases} ca test**`,
    `(trung bình cả nhóm ${avgCases} ca/người)`,
    '',
    fillMine(s.headline),
    '',
    '---',
    '',
    '## 1. Phần của bạn',
    '',
    `**Căn cứ chia:** ${s.raci}. Bảng phân công đó nói mỗi người sở hữu module của mình *end to end, kể cả test* — nên người test một module là người đã đọc business rule của nó.`,
    '',
    '| Module | Bảng ca đầy đủ của cả đợt | Endpoint | Ca | Allow | Deny |',
    '| --- | --- | --- | --- | --- | --- |',
    ...s.groups.map((g) => {
      const t = kindsOf(g);
      const deny = (t.auth ?? 0) + (t.role ?? 0) + (t.assign ?? 0) + (t.lock ?? 0);
      const wave = waveLinks.find((w) => w.group.mod.code === g.mod.code);
      return `| ${g.label ?? `**${g.mod.code}** — ${g.mod.name}`} | [\`waves/${wave.file}\`](../waves/${wave.file}) | ${
        g.endpoints.length
      } | **${caseCount(g)}** | ${t.ok ?? 0} | ${deny} |`;
    }),
    '',
    '**Bắt đầu được ngay:** ' + fillMine(s.startNow),
    '',
    '**Cả nhóm giữ gì:**',
    '',
    '| Người | Module | Endpoint | Ca |',
    '| --- | --- | --- | --- |',
    whoOwnsWhat,
    `| | **\`_SETUP\`** (ai cũng chạy) | ${setupEpTotal} | ${setupCaseTotal} |`,
    '',
    '---',
    '',
    STEP_ZERO,
    '',
    '---',
    '',
    SOLO_VS_SHARED,
    '',
    '---',
    '',
    '## 4. Mồi dữ liệu cho phần của bạn',
    '',
    'Chạy các request dưới đây **chỉ để có id**, không soi ca test của chúng. Thứ tự là bắt buộc.',
    '',
    '| Phần của bạn | Chạy trước những gì |',
    '| --- | --- |',
    ...s.prime.map(([what, how]) => `| ${what} | ${how} |`),
    '',
    '---',
    '',
    '## 5. Ai chặn bạn · bạn chặn ai',
    '',
    '**Người khác phải xong trước bạn** (chỉ áp dụng khi chạy cách B — database dùng chung):',
    '',
    '| Người | Request bạn cần của họ |',
    '| --- | --- |',
    ...s.blockedBy.map(([who, what]) => `| ${who} | ${what} |`),
    '',
    '**Bạn chặn ai** — làm xong thì nhắn họ:',
    '',
    '| Người | Request họ chờ của bạn |',
    '| --- | --- |',
    ...s.blocks.map(([who, what]) => `| ${who} | ${what} |`),
    '',
    '---',
    '',
    `## 6. Notes — ${s.notes.length} thứ phải biết trước khi báo FAIL`,
    '',
    ...s.notes.flatMap(([title, text]) => [`### ${fillMine(title)}`, '', fillMine(text), '']),
    blocked.length
      ? [
          `### ${blocked.length} ca \`⛔\` trong phần của bạn — chúng FAIL là ĐÚNG`,
          '',
          'Chúng được giữ trong collection làm tài liệu về chỗ hệ thống còn hở; ngày điều kiện được tháo',
          'thì chỉ cần bấm Send. **Đừng sửa để chúng xanh, đừng mở issue.**',
          '',
          '| Ca | Endpoint | Vì sao chưa test được | Căn cứ |',
          '| --- | --- | --- | --- |',
          blocked.map((c) => `| \`${c.id}\` | \`${c.ep.method} ${pathOf(c.ep.path)}\` | ${esc(c.blocked.why)} | ${c.blocked.ref} |`).join('\n'),
          '',
        ].join('\n')
      : ['### Không ca nào bị chặn trong phần của bạn', '', 'Cả ' + s.cases + ' ca đều chạy được ngay khi dữ liệu mồi đã có.', ''].join('\n'),
    '---',
    '',
    REPORT_BACK,
    '',
    '---',
    '',
    `## 8. Bảng ca test của bạn — ${s.cases} ca`,
    '',
    'Cột **Data input** chỉ ghi *khác gì* so với ca `OK` của cùng endpoint; body đầy đủ nằm trong chính',
    'request của ApiDog. Tick ô **✔** khi đã chạy xong.',
    '',
    ...s.groups.map((g) => moduleSection(`### ${g.label ?? `${g.mod.code} — ${g.mod.name}`}`, g, '../../../api')),
  ].join('\n');

  const file = `${String(i + 1).padStart(2, '0')}-${s.slug}.md`;
  writeFileSync(join(memberDir, file), body, 'utf8');
  memberFiles.push({ file, name: s.name, cases: s.cases, eps: s.eps });
}

// ── Báo cáo ──────────────────────────────────────────────────────────────────────────────────
console.log(`Đã sinh từ ${allModules.length} file spec của Postman (chỉ đọc) + ${Object.keys(overrides).length} endpoint có override:`);
console.log(`  ${moduleEpTotal} endpoint của 12 module → ${moduleCaseTotal} ca test`);
console.log(`  ${setupEpTotal} endpoint của _SETUP      → ${setupCaseTotal} ca test`);
console.log(`  tổng ${moduleCaseTotal + setupCaseTotal} ca · ${blockedCases.length} ca bị chặn`);
for (const [k, label] of Object.entries(KIND_LABEL)) if (kindTotals[k]) console.log(`    ${String(kindTotals[k]).padStart(4)} ${label}`);
console.log('');
console.log('  docs/plans/apidog/TriAssess.apidog_collection.json');
console.log('  docs/plans/apidog/TriAssess.apidog_environment.json');
console.log('  docs/plans/apidog/scripts/pre-request.js');
console.log('  docs/plans/apidog/scripts/post-response.js');
console.log('  docs/plans/apidog-test-plan.md');
console.log(`  docs/plans/apidog/waves/*.md  (${waveLinks.length} file: ${waveLinks.map((w) => w.file).join(' ')})`);
console.log(`  docs/plans/apidog/members/*.md (${memberFiles.length} file — chia theo Report 2 §4, trung bình ${avgCases} ca/người):`);
for (const m of memberFiles) console.log(`    ${m.file.padEnd(28)} ${m.name.padEnd(22)} ${String(m.eps).padStart(3)} endpoint · ${String(m.cases).padStart(4)} ca`);
