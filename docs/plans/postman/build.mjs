// Sinh Postman collection + environment + tài liệu test plan từ MỘT nguồn: spec/*.json.
//
// Chạy:  node docs/plans/postman/build.mjs
// Ra:    docs/plans/postman/TriAssess.postman_collection.json
//        docs/plans/postman/TriAssess.postman_environment.json
//        docs/plans/postman-test-plan.md
//
// Vì sao sinh thay vì viết tay: 217 action trên 12 module, và mỗi lần BE thêm endpoint thì
// collection, environment và tài liệu đều phải đổi cùng nhau. Sửa một file spec rồi chạy lại
// là cách duy nhất giữ ba thứ đó không lệch nhau.

import { readFileSync, writeFileSync, readdirSync } from 'node:fs';
import { dirname, join } from 'node:path';
import { fileURLToPath } from 'node:url';

const here = dirname(fileURLToPath(import.meta.url));
const specDir = join(here, 'spec');
const repoRoot = join(here, '..', '..', '..');

// ── Nạp spec, sắp theo thứ tự đợt test ──────────────────────────────────────────────────────
// `wave` âm = folder dựng dữ liệu, luôn đứng đầu và KHÔNG tính vào 12 đợt module.
const allModules = readdirSync(specDir)
  .filter((f) => f.endsWith('.json'))
  .map((f) => JSON.parse(readFileSync(join(specDir, f), 'utf8')))
  .sort((a, b) => a.wave - b.wave);

const setupModules = allModules.filter((m) => m.wave < 0);
const modules = allModules.filter((m) => m.wave >= 0);

// ── Hai loại biến, CỐ Ý tách rời nhau ────────────────────────────────────────────────────────
//
// ENV_INPUTS   — thứ người test tự điền. Đi vào CẢ environment file và collection variable.
// RUNTIME_VARS — thứ script tự điền (token, id). CHỈ là collection variable.
//
// Vì sao phải tách: Postman giải `{{x}}` theo thứ tự local → data → ENVIRONMENT → collection.
// Một biến có mặt trong environment — dù giá trị là chuỗi RỖNG — vẫn che biến cùng tên ở
// collection. Bản trước khai `token` ở cả hai chỗ trong khi script ghi vào collection, nên ai
// chọn environment thì mọi request vẫn gửi `Authorization: Bearer ` rỗng và nhận `401`, trông
// y như token hết hạn. Nay environment KHÔNG còn chứa biến nào mà script ghi vào.
const ENV_INPUTS = [
  ['baseUrl', 'https://localhost:7209/api/v1', 'Gốc API. Đổi cổng theo profile đang chạy (https 7209 · http 5086).'],
  ['email', '', 'TÀI KHOẢN ĐANG TEST. Điền email rồi Send request `SET-01` — token tự gán cho cả collection.'],
  ['password', '', 'Mật khẩu của tài khoản đang test. Admin đầu tiên dùng `Seed:FirstAdminPassword` của appsettings.Development.json.'],
  ['adminEmail', '', 'Admin — chính `Seed:FirstAdminEmail` của bạn.'],
  ['pmEmail', '', 'Program Manager. Trên DB trống chưa có ai — xem §1.4.'],
  ['lecturerEmail', '', 'GVHD của nhóm đang test. Lấy từ file import giảng viên.'],
  ['councilEmail', '', 'Thành viên hội đồng THẬT của lượt đang test — lấy từ `SCH-14`.'],
  ['studentEmail', '', 'Leader của nhóm đang test. Lấy từ file import nhóm.'],
  ['redirectUri', 'http://localhost:5173/auth/callback', 'Allow-list callback. Mặc định DẪN XUẤT từ Frontend:BaseUrl + Frontend:OAuthCallbackPath, nên giá trị này đúng với appsettings.Development.json copy từ file mẫu.'],
  ['artifactTypeCode', 'Report3', 'Tag tài liệu dùng khi tải lên.'],
];

const RUNTIME_VARS = [
  ['token', 'Access token của lần đăng nhập GẦN NHẤT. Collection auth dùng biến này, nên mọi request có token đều tự theo tài khoản vừa đăng nhập.'],
  ['refreshToken', 'Refresh token của phiên đang dùng. Script pre-request dùng nó để tự xin token mới khi access token hết hạn.'],
  ['activeEmail', 'Email của tài khoản đang đăng nhập — để biết `{{token}}` đang là của ai.'],
  ['activeRoles', 'Role của tài khoản đang đăng nhập, nối bằng dấu phẩy.'],
  ['tokenAdmin', 'Token gần nhất của một tài khoản có role Admin. Script tự điền theo `data.user.roles`.'],
  ['tokenPm', 'Token gần nhất của một tài khoản có role ProgramManager.'],
  ['tokenLecturer', 'Token gần nhất của một tài khoản có role Lecturer.'],
  ['tokenStudent', 'Token gần nhất của một tài khoản có role Student.'],
  ['tokenCouncil', 'Token của thành viên hội đồng — script điền khi đăng nhập bằng `{{councilEmail}}`.'],
  ['userId', 'Người dùng đang xem ở USR. Tự điền sau khi đăng nhập (chính mình) hoặc sau USR-01.'],
  ['termId', 'Kỳ đang test. Tự điền sau SET-08 hoặc ACD-01.'],
  ['importBatchId', 'Lần import gần nhất. Tự điền sau SET-09 / SET-11 / ACD-08 / ACD-09.'],
  ['demoIssueId', 'Vấn đề ghi nhận lúc demo. Tự điền sau OBS-13.'],
  ['roundId', 'Mốc đang test. Tự điền sau ACD-16.'],
  ['teamId', 'Nhóm đang test. Tự điền sau ACD-11.'],
  ['studentId', 'Sinh viên trong nhóm. Lấy từ ACD-13 (members[].studentId).'],
  ['lecturerId', 'Giảng viên cần thay trong hội đồng. Lấy từ SCH-14.'],
  ['newLecturerId', 'Giảng viên thay thế. Lấy từ ACD-28 (people-lookup).'],
  ['frameworkId', 'Khung đang soạn. Tự điền sau FWK-02.'],
  ['claimId', 'Nhận định đang soạn. Tự điền sau FWK-06.'],
  ['claimDefinitionId', 'Nhận định của khung mốc. Lấy từ OBS-01.'],
  ['scoreComponentId', 'Thành phần điểm. Lấy từ FWK-11.'],
  ['registrationVersionId', 'Phiên bản phiếu đang soạn. Tự điền sau REG-04.'],
  ['useCaseId', 'Use case đang soạn. Tự điền sau REG-11.'],
  ['demoWorkflowId', 'Workflow đang soạn. Tự điền sau REG-15.'],
  ['timeSlotId', 'Slot thời gian. Tự điền sau SCH-03.'],
  ['scheduleRunId', 'Lần chạy xếp lịch. Tự điền sau SCH-10.'],
  ['councilId', 'Hội đồng. Tự điền sau SCH-14.'],
  ['councilSlotId', 'Council slot để gán phòng. Lấy từ SCH-14.'],
  ['roomId', 'Phòng. Tự điền sau SCH-25.'],
  ['reviewSessionId', 'Lượt review đang test. Lấy từ SCH-14 hoặc SCH-24 (/me/schedule).'],
  ['submissionId', 'Bộ minh chứng. Tự điền sau EVD-04.'],
  ['artifactId', 'Một phiên bản tài liệu. Tự điền sau EVD-05.'],
  ['minuteEntryId', 'Dòng biên bản. Tự điền sau OBS-23.'],
  ['minuteRowVersion', 'rowVersion của dòng biên bản — gửi qua If-Match.'],
  ['aiRunId', 'Lần chạy AI. Tự điền sau AI-01.'],
  ['aiFindingId', 'Nhận xét của AI. Lấy từ AI-05.'],
  ['claimResultId', 'Kết quả nhận định cần chốt. Lấy từ TRI-02.'],
  ['decisionId', 'Quyết định. Tự điền sau TRI-06.'],
  ['actionItemId', 'Mục cần xử lý. Tự điền sau TRI-14.'],
  ['notificationId', 'Thông báo. Tự điền sau RPT-11.'],
  ['reportId', 'Lần xuất báo cáo. Tự điền sau RPT-02 / RPT-06 / USR-18.'],
  ['privacyNoticeVersion', 'Phiên bản thông báo xử lý dữ liệu đang hiệu lực. Tự điền sau SET-03.'],
  ['sourceTermId', 'Kỳ nguồn khi clone chuỗi mốc.'],
  ['targetTermId', 'Kỳ đích khi clone chuỗi mốc (phải chưa có mốc nào).'],
];

// Chặn ngay lúc build nếu hai danh sách lại trùng tên — đó đúng là cái bug ở trên.
const overlap = RUNTIME_VARS.map(([k]) => k).filter((k) => ENV_INPUTS.some(([e]) => e === k));
if (overlap.length) {
  throw new Error(
    `Biến vừa ở ENV_INPUTS vừa ở RUNTIME_VARS: ${overlap.join(', ')}. `
    + 'Environment sẽ che giá trị script ghi vào collection — chọn một trong hai chỗ.'
  );
}

// ── Script dùng chung ở cấp COLLECTION ───────────────────────────────────────────────────────
//
// Hai script này chạy cho MỌI request trong collection, nên chúng là chỗ duy nhất phải sửa khi
// muốn đổi cách token được gán. Viết ở request-level là 222 chỗ phải sửa.

// Helper nhúng vào mọi script cần ghi biến. Script Postman chạy trong sandbox riêng từng
// request nên không chia sẻ được function — nhúng lại vài dòng là cách rẻ nhất mà đúng.
const SAVE_HELPER = [
  'const triSave = (k, v) => {',
  '    if (!k || v === undefined || v === null || v === "") return;',
  '    pm.collectionVariables.set(k, String(v));',
  '};',
];

const COLLECTION_PRE_REQUEST = [
  '// TỰ GÁN TOKEN — phần 1/2: giữ cho {{token}} còn sống.',
  '//',
  '// Access token sống 15 phút (FR-AUTH-02). Script này giải JWT đang giữ, và nếu nó hết hạn',
  '// (hoặc còn dưới 60 giây) thì tự gọi /auth/refresh bằng {{refreshToken}} rồi ghi lại cặp',
  '// token mới TRƯỚC KHI request thật được gửi. Nhờ vậy một buổi test dài không bị ngắt bởi',
  '// một chuỗi 401 mà phải tự đi đăng nhập lại.',
  ...SAVE_HELPER,
  '',
  'const url = pm.request.url.toString();',
  '',
  '// Request xác thực tự lo token của chúng — refresh ở đây sẽ thành đệ quy.',
  'if (/\\/auth\\/(login|refresh|google)/.test(url)) return;',
  '',
  '// Request public khai noauth thì không cần token.',
  'if (pm.request.auth && pm.request.auth.type === "noauth") return;',
  '',
  'const token = pm.collectionVariables.get("token");',
  'const refreshToken = pm.collectionVariables.get("refreshToken");',
  '',
  'if (!token) {',
  '    console.warn("⚠ Chưa có {{token}} — chạy SET-01 (đăng nhập) trước.");',
  '    return;',
  '}',
  '',
  'function jwtExpiry(value) {',
  '    try {',
  '        const payload = value.split(".")[1].replace(/-/g, "+").replace(/_/g, "/");',
  '        const json = typeof atob === "function"',
  '            ? atob(payload)',
  '            : require("buffer").Buffer.from(payload, "base64").toString("utf8");',
  '        const exp = JSON.parse(json).exp;',
  '        return typeof exp === "number" ? exp * 1000 : null;',
  '    } catch (e) {',
  '        return null; // token không phải JWT đọc được — để backend tự từ chối',
  '    }',
  '}',
  '',
  'const expiresAt = jwtExpiry(token);',
  'if (expiresAt === null) return;',
  '',
  'if (expiresAt - Date.now() > 60000) return;',
  '',
  'if (!refreshToken) {',
  '    console.warn("⚠ Token đã hết hạn và không có {{refreshToken}} — đăng nhập lại (SET-01).");',
  '    return;',
  '}',
  '',
  'console.log("↻ Access token hết hạn — đang tự refresh…");',
  '',
  'pm.sendRequest({',
  '    url: pm.variables.replaceIn("{{baseUrl}}/auth/refresh"),',
  '    method: "POST",',
  '    header: { "Content-Type": "application/json" },',
  '    body: { mode: "raw", raw: JSON.stringify({ refreshToken: refreshToken }) },',
  '}, function (err, res) {',
  '    if (err || !res || res.code !== 200) {',
  '        console.warn("⚠ Refresh thất bại — đăng nhập lại bằng SET-01.");',
  '        return;',
  '    }',
  '',
  '    try {',
  '        const data = res.json().data;',
  '        triSave("token", data.accessToken);',
  '        triSave("refreshToken", data.refreshToken);',
  '        console.log("✓ Đã refresh token cho " + pm.collectionVariables.get("activeEmail"));',
  '    } catch (e) {',
  '        console.warn("⚠ Không đọc được response của /auth/refresh.");',
  '    }',
  '});',
];

const COLLECTION_TEST = [
  '// TỰ GÁN TOKEN — phần 2/2: bắt mọi response có phiên đăng nhập.',
  '//',
  '// Chạy cho MỌI request, nên bất kỳ response nào mang `data.accessToken` — /auth/login,',
  '// /auth/refresh, /auth/google/callback — đều ghi lại {{token}}. Đổi tài khoản chỉ là đăng',
  '// nhập lại: token, refreshToken, activeEmail, activeRoles và userId đổi theo, và mọi request',
  '// sau đó đi bằng tài khoản mới mà không phải dán gì vào đâu.',
  '//',
  '// Token theo VAI (tokenAdmin, tokenPm, …) được điền thêm theo `data.user.roles`, để test',
  '// case deny của NFR-05 có sẵn token của một vai khác mà không phải đăng nhập lại.',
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
  '',
  '    triSave("activeEmail", user.email);',
  '    triSave("activeRoles", roles.join(","));',
  '    triSave("userId", user.id);',
  '',
  '    // Một tài khoản có thể kiêm nhiều vai (PM thường kiêm Lecturer) — điền hết.',
  '    const byRole = {',
  '        Admin: "tokenAdmin",',
  '        ProgramManager: "tokenPm",',
  '        Lecturer: "tokenLecturer",',
  '        Student: "tokenStudent",',
  '    };',
  '    roles.forEach(function (role) { triSave(byRole[role], session.accessToken); });',
  '',
  '    // councilEmail là một GIẢNG VIÊN cụ thể, không phải một role — khớp theo email.',
  '    const councilEmail = pm.variables.get("councilEmail");',
  '    if (councilEmail && user.email && String(user.email).toLowerCase() === String(councilEmail).toLowerCase()) {',
  '        triSave("tokenCouncil", session.accessToken);',
  '    }',
  '',
  '    console.log("🔑 Token đã gán cho " + user.email + " [" + roles.join(", ") + "]");',
  '}',
];

// ── Collection ───────────────────────────────────────────────────────────────────────────────
function testScript(ep) {
  const lines = [`pm.test("HTTP ${ep.ok}", function () { pm.response.to.have.status(${ep.ok}); });`];
  // Envelope chỉ áp cho 2xx có body. Request cố ý mong một mã lỗi (ví dụ AUTH-10 → 401)
  // trả ProblemDetails của RFC 9457, không có `success`.
  const isSuccessWithBody = ep.ok >= 200 && ep.ok < 300 && ep.ok !== 204 && !ep.file;
  if (isSuccessWithBody) {
    lines.push(
      'pm.test("Envelope {success,data,meta}", function () {',
      '    const b = pm.response.json();',
      '    pm.expect(b.success).to.eql(true);',
      '    pm.expect(b).to.have.property("data");',
      '    pm.expect(b).to.have.property("meta");',
      '});'
    );
  }
  // Request cố ý mong một mã lỗi thì kiểm luôn `code` — hợp đồng với frontend là field đó,
  // không phải `title` (backend/CLAUDE.md §3.1).
  if (ep.ok >= 400 && ep.code) {
    lines.push(
      `pm.test("code = ${ep.code}", function () {`,
      `    pm.expect(pm.response.json().code).to.eql("${ep.code}");`,
      '});'
    );
  }

  const captures = Object.entries(ep.capture ?? {});
  if (captures.length) {
    lines.push('', ...SAVE_HELPER);
    for (const [varName, pathExpr] of captures) {
      lines.push(
        `// lưu ${varName} cho các request sau`,
        'try {',
        `    triSave("${varName}", pm.response.json().${pathExpr});`,
        '} catch (e) { /* response không phải JSON */ }'
      );
    }
  }
  if (ep.script) lines.push('', ...ep.script);
  return lines;
}

function requestItem(mod, ep) {
  const raw = ep.path.split('?')[0];
  const headers = [];
  if (ep.body) headers.push({ key: 'Content-Type', value: 'application/json' });
  for (const [key, value] of Object.entries(ep.headers ?? {})) headers.push({ key, value });

  const request = {
    method: ep.method,
    header: headers,
    // URL dạng CHUỖI: Postman tự tách path và query khi import, và `{{baseUrl}}`
    // (đã chứa cả `/api/v1`) không bị hiểu thành host rồi bị cắt mất.
    url: `{{baseUrl}}${ep.path}`,
    description: [
      `**${ep.id} — ${ep.name}**`,
      '',
      `- Quyền: ${ep.role}${ep.fr ? ` · ${ep.fr}` : ''}`,
      `- Token: ${ep.auth === 'public' ? '`noauth` — không gửi Authorization' : ep.tokenVar ? `ghim \`{{${ep.tokenVar}}}\`` : 'thừa hưởng collection — `Bearer {{token}}`'}`,
      `- Gửi: ${ep.in}`,
      `- Nhận \`${ep.ok}\`: ${ep.out}`,
      `- Lỗi cần thử: ${ep.err}`,
      ...(ep.note ? ['', `> ${ep.note}`] : []),
      '',
      `Hợp đồng đầy đủ: \`docs/api/${mod.doc}\``,
    ].join('\n'),
  };

  // Ba cách khai token, theo đúng thứ tự ưu tiên:
  //
  //   auth: "public"        → noauth. Không gửi Authorization.
  //   tokenVar: "tokenPm"   → ghim token của MỘT vai. Chỉ dùng cho case deny của NFR-05, nơi
  //                           request cố ý đi bằng vai sai; ghim ở đó mới là điều phải test.
  //   còn lại               → KHÔNG khai auth ⇒ thừa hưởng collection auth = Bearer {{token}}.
  //
  // Bản trước ghim token theo vai cho CẢ 222 request. Hệ quả: muốn test một endpoint bằng tài
  // khoản khác thì phải sửa auth của chính request đó, và trên DB trống — nơi chỉ có một Admin —
  // gần như mọi request gửi một biến token rỗng.
  if (ep.auth === 'public') {
    request.auth = { type: 'noauth' };
  } else if (ep.tokenVar) {
    request.auth = { type: 'bearer', bearer: [{ key: 'token', value: `{{${ep.tokenVar}}}`, type: 'string' }] };
  }

  if (ep.body) {
    request.body = { mode: 'raw', raw: JSON.stringify(ep.body, null, 2), options: { raw: { language: 'json' } } };
  } else if (ep.form) {
    request.body = {
      mode: 'formdata',
      formdata: ep.form.map((f) =>
        f.type === 'file' ? { key: f.key, type: 'file', src: [] } : { key: f.key, value: f.value, type: 'text' }
      ),
    };
  }

  return {
    name: `${ep.id} · ${ep.method} ${raw}`,
    event: [{ listen: 'test', script: { type: 'text/javascript', exec: testScript(ep) } }],
    request,
  };
}

function folder(name, mod) {
  return {
    name,
    description: [
      `**${mod.code} — ${mod.name}** · ${mod.frs} · ${mod.endpoints.length} request`,
      '',
      `Điều kiện trước: ${mod.pre}`,
      ...(mod.note ? ['', mod.note] : []),
    ].join('\n'),
    item: mod.endpoints.map((ep) => requestItem(mod, ep)),
  };
}

const collection = {
  info: {
    _postman_id: '7a1e0c20-3f4b-4d58-9a21-triassess0001',
    name: 'TriAssess API v1 — test plan 12 module',
    description: [
      'Sinh tự động từ `docs/plans/postman/spec/*.json` — **đừng sửa trực tiếp trong Postman**,',
      'sửa spec rồi chạy `node docs/plans/postman/build.mjs` và import lại.',
      '',
      '**Token tự gán.** Collection auth là `Bearer {{token}}` và mọi request thừa hưởng nó.',
      'Script ở cấp collection ghi `{{token}}` từ bất kỳ response đăng nhập nào, và tự gọi',
      '`/auth/refresh` khi token sắp hết hạn. Đổi tài khoản = đăng nhập lại, không dán tay.',
      '',
      '**Thứ tự chạy:** folder `_SETUP` trước (DB trống thì đây là đường duy nhất có dữ liệu),',
      'rồi 12 folder module từ trên xuống.',
      '',
      'Tài liệu kèm theo: `docs/plans/postman-test-plan.md`.',
    ].join('\n'),
    schema: 'https://schema.getpostman.com/json/collection/v2.1.0/collection.json',
  },
  auth: { type: 'bearer', bearer: [{ key: 'token', value: '{{token}}', type: 'string' }] },
  event: [
    { listen: 'prerequest', script: { type: 'text/javascript', exec: COLLECTION_PRE_REQUEST } },
    { listen: 'test', script: { type: 'text/javascript', exec: COLLECTION_TEST } },
  ],
  item: [
    ...setupModules.map((mod) => folder(`_SETUP — ${mod.name}`, mod)),
    ...modules.map((mod, i) => folder(`${String(i).padStart(2, '0')} — ${mod.code} · ${mod.name}`, mod)),
  ],
  variable: [
    ...ENV_INPUTS.map(([key, value]) => ({ key, value, type: 'string' })),
    ...RUNTIME_VARS.map(([key]) => ({ key, value: '', type: 'string' })),
  ],
};

writeFileSync(join(here, 'TriAssess.postman_collection.json'), JSON.stringify(collection, null, 2) + '\n', 'utf8');

const environment = {
  id: 'b2c4d6e8-0a1b-4c3d-8e5f-triassessenv01',
  name: 'TriAssess — Local',
  values: ENV_INPUTS.map(([key, value, description]) => ({ key, value, type: 'default', enabled: true, description })),
  _postman_variable_scope: 'environment',
};

writeFileSync(join(here, 'TriAssess.postman_environment.json'), JSON.stringify(environment, null, 2) + '\n', 'utf8');

// ── Tài liệu test plan ───────────────────────────────────────────────────────────────────────
const esc = (s) => String(s ?? '').replace(/\|/g, '\\|').replace(/\n/g, ' ');
const moduleTotal = modules.reduce((n, m) => n + m.endpoints.length, 0);
const setupTotal = setupModules.reduce((n, m) => n + m.endpoints.length, 0);

function moduleSection(heading, mod) {
  const rows = mod.endpoints
    .map(
      (ep) =>
        `| ${ep.id} | \`${ep.method} ${ep.path.split('?')[0]}\` | ${esc(ep.role)} | ${esc(ep.in)} | \`${ep.ok}\` ${esc(
          ep.out
        )} | ${esc(ep.err)} | ☐ |`
    )
    .join('\n');

  return [
    heading,
    '',
    '| | |',
    '| --- | --- |',
    `| Function | ${mod.frs} |`,
    `| Số request | **${mod.endpoints.length}** |`,
    `| Hợp đồng đầy đủ | [\`docs/api/${mod.doc}\`](../api/${mod.doc}) |`,
    `| Điều kiện trước | ${mod.pre} |`,
    '',
    ...(mod.note ? [mod.note, ''] : []),
    '| Mã | Endpoint | Quyền | Gửi gì | Nhận gì | Lỗi cần thử | ✔ |',
    '| --- | --- | --- | --- | --- | --- | --- |',
    rows,
    '',
    ...(mod.after ? [mod.after, ''] : []),
  ].join('\n');
}

const head = readFileSync(join(here, 'doc-intro.md'), 'utf8')
  .replaceAll('{{TOTAL}}', String(moduleTotal))
  .replaceAll('{{SETUP_TOTAL}}', String(setupTotal))
  .replaceAll(
    '{{WAVES}}',
    modules
      .map((m, i) => `| Đợt ${i} | **${m.code}** — ${m.name} | ${m.endpoints.length} | ${m.frs} |`)
      .join('\n')
  );

const body = [
  ...setupModules.map((mod) => moduleSection(`## Folder \`_SETUP\` — ${mod.name}`, mod)),
  ...modules.map((mod, i) => moduleSection(`## Đợt ${i} — ${mod.code} · ${mod.name}`, mod)),
].join('\n---\n\n');

const tail = readFileSync(join(here, 'doc-outro.md'), 'utf8');

writeFileSync(join(repoRoot, 'docs', 'plans', 'postman-test-plan.md'), [head, body, tail].join('\n'), 'utf8');

console.log(`Đã sinh: ${modules.length} module (${moduleTotal} request) + setup (${setupTotal} request).`);
console.log('  docs/plans/postman/TriAssess.postman_collection.json');
console.log('  docs/plans/postman/TriAssess.postman_environment.json');
console.log('  docs/plans/postman-test-plan.md');
