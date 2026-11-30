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
const modules = readdirSync(specDir)
  .filter((f) => f.endsWith('.json'))
  .map((f) => JSON.parse(readFileSync(join(specDir, f), 'utf8')))
  .sort((a, b) => a.wave - b.wave);

// ── Token theo vai: mỗi request tự dùng đúng token của vai nó cần ────────────────────────────
const TOKENS = {
  public: null,
  token: 'token',
  admin: 'tokenAdmin',
  pm: 'tokenPm',
  lecturer: 'tokenLecturer',
  council: 'tokenCouncil',
  student: 'tokenStudent',
};

const ENV_VARS = [
  ['baseUrl', 'https://localhost:7209/api/v1', 'Gốc API. Đổi cổng theo profile đang chạy (https 7209 · http 5086).'],
  ['password', 'TriAssess@2026', 'Mật khẩu chung của mọi tài khoản trong bộ dữ liệu demo (DemoDataSeeder).'],
  ['adminEmail', 'sonpt@fpt.edu.vn', 'Admin — Phan Thanh Sơn.'],
  ['pmEmail', 'hoangnt@fpt.edu.vn', 'Program Manager — Nguyễn Thế Hoàng (kiêm Lecturer).'],
  ['lecturerEmail', 'khoatm@fpt.edu.vn', 'GVHD chính của FA26SE101 — Trần Minh Khoa.'],
  ['councilEmail', 'halt@fpt.edu.vn', 'Giảng viên dùng cho vai hội đồng. Đổi theo thành viên thật của lượt đang test.'],
  ['studentEmail', 'longhqse182101@fpt.edu.vn', 'Leader của FA26SE101 — SE182101. Kiểm lại bằng GET /users?q=SE182101.'],
  ['token', '', 'Token của lần đăng nhập gần nhất. Mọi request `any` dùng biến này.'],
  ['tokenAdmin', '', 'Tự điền sau AUTH-01.'],
  ['tokenPm', '', 'Tự điền sau AUTH-02.'],
  ['tokenLecturer', '', 'Tự điền sau AUTH-03.'],
  ['tokenCouncil', '', 'Tự điền sau AUTH-04.'],
  ['tokenStudent', '', 'Tự điền sau AUTH-05.'],
  ['refreshToken', '', 'Tự điền sau mỗi lần đăng nhập.'],
  ['redirectUri', 'http://localhost:5173/auth/callback', 'Allow-list callback. Mặc định DẪN XUẤT từ Frontend:BaseUrl + Frontend:OAuthCallbackPath, nên giá trị này đúng với appsettings.Development.json copy từ file mẫu.'],
  ['termId', '', 'Kỳ FA26. Tự điền sau ACD-01.'],
  ['roundId', '', 'Mốc đang test. Tự điền sau ACD-16 (mốc đầu của FA26).'],
  ['teamId', '', 'Nhóm FA26SE101. Tự điền sau ACD-11.'],
  ['userId', '', 'Người dùng đang xem ở USR. Tự điền sau USR-01.'],
  ['frameworkId', '', 'Khung đang soạn. Tự điền sau FWK-02.'],
  ['claimId', '', 'Nhận định đang soạn. Tự điền sau FWK-06.'],
  ['registrationVersionId', '', 'Phiên bản phiếu đang soạn. Tự điền sau REG-04.'],
  ['useCaseId', '', 'Use case đang soạn. Tự điền sau REG-11.'],
  ['demoWorkflowId', '', 'Workflow đang soạn. Tự điền sau REG-15.'],
  ['timeSlotId', '', 'Slot thời gian. Tự điền sau SCH-03.'],
  ['scheduleRunId', '', 'Lần chạy xếp lịch. Tự điền sau SCH-10.'],
  ['councilId', '', 'Hội đồng. Tự điền sau SCH-14.'],
  ['councilSlotId', '', 'Council slot để gán phòng. Lấy từ SCH-14.'],
  ['roomId', '', 'Phòng. Tự điền sau SCH-25.'],
  ['lecturerId', '', 'Giảng viên cần thay trong hội đồng. Lấy từ SCH-14.'],
  ['newLecturerId', '', 'Giảng viên thay thế. Lấy từ ACD-28 (people-lookup).'],
  ['reviewSessionId', '', 'Lượt review đang test. Lấy từ SCH-14.hoặc SCH-24 (/me/schedule).'],
  ['submissionId', '', 'Bộ minh chứng. Tự điền sau EVD-04.'],
  ['artifactId', '', 'Một phiên bản tài liệu. Tự điền sau EVD-05.'],
  ['artifactTypeCode', 'Report3', 'Tag tài liệu dùng khi tải lên.'],
  ['studentId', '', 'Sinh viên trong nhóm. Lấy từ ACD-13 (members[].studentId).'],
  ['claimDefinitionId', '', 'Nhận định của khung mốc. Lấy từ OBS-01.'],
  ['minuteEntryId', '', 'Dòng biên bản. Tự điền sau OBS-23.'],
  ['minuteRowVersion', '', 'rowVersion của dòng biên bản — gửi qua If-Match.'],
  ['aiRunId', '', 'Lần chạy AI. Tự điền sau AI-01.'],
  ['aiFindingId', '', 'Nhận xét của AI. Lấy từ AI-05.'],
  ['claimResultId', '', 'Kết quả nhận định cần chốt. Lấy từ TRI-02.'],
  ['decisionId', '', 'Quyết định. Tự điền sau TRI-06.'],
  ['actionItemId', '', 'Mục cần xử lý. Tự điền sau TRI-14.'],
  ['scoreComponentId', '', 'Thành phần điểm. Lấy từ FWK-11.'],
  ['notificationId', '', 'Thông báo. Tự điền sau RPT-11.'],
  ['reportId', '', 'Lần xuất báo cáo. Tự điền sau RPT-02 / RPT-06 / USR-18.'],
  ['sourceTermId', '', 'Kỳ nguồn khi clone chuỗi mốc.'],
  ['targetTermId', '', 'Kỳ đích khi clone chuỗi mốc (phải chưa có mốc nào).'],
];

// ── Collection ───────────────────────────────────────────────────────────────────────────────
function splitPath(path) {
  const [raw, query = ''] = path.split('?');
  const segments = raw.replace(/^\//, '').split('/');
  const queryItems = query
    ? query.split('&').map((pair) => {
        const idx = pair.indexOf('=');
        return idx === -1 ? { key: pair, value: null } : { key: pair.slice(0, idx), value: pair.slice(idx + 1) };
      })
    : [];
  return { segments, queryItems, raw };
}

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
  for (const [varName, pathExpr] of Object.entries(ep.capture ?? {})) {
    lines.push(
      `// lưu ${varName} cho các request sau`,
      'try {',
      `    const v = pm.response.json().${pathExpr};`,
      `    if (v !== undefined && v !== null) pm.collectionVariables.set("${varName}", v);`,
      '} catch (e) { /* response không phải JSON */ }'
    );
  }
  if (ep.script) lines.push(...ep.script);
  return lines;
}

function requestItem(mod, ep) {
  const { raw } = splitPath(ep.path);
  const tokenVar = TOKENS[ep.auth];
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
      `- Gửi: ${ep.in}`,
      `- Nhận \`${ep.ok}\`: ${ep.out}`,
      `- Lỗi cần thử: ${ep.err}`,
      ...(ep.note ? ['', `> ${ep.note}`] : []),
      '',
      `Hợp đồng đầy đủ: \`docs/api/${mod.doc}\``,
    ].join('\n'),
  };

  request.auth = tokenVar
    ? { type: 'bearer', bearer: [{ key: 'token', value: `{{${tokenVar}}}`, type: 'string' }] }
    : { type: 'noauth' };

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

const collection = {
  info: {
    _postman_id: '7a1e0c20-3f4b-4d58-9a21-triassess0001',
    name: 'TriAssess API v1 — test plan 12 module',
    description: [
      'Sinh tự động từ `docs/plans/postman/spec/*.json` — **đừng sửa trực tiếp trong Postman**,',
      'sửa spec rồi chạy `node docs/plans/postman/build.mjs` và import lại.',
      '',
      'Thứ tự test: chạy folder theo đúng thứ tự từ trên xuống. Mỗi folder là một đợt;',
      'folder `00 — AUTH` phải chạy trước để điền token của năm vai.',
      '',
      'Tài liệu kèm theo: `docs/plans/postman-test-plan.md`.',
    ].join('\n'),
    schema: 'https://schema.getpostman.com/json/collection/v2.1.0/collection.json',
  },
  item: modules.map((mod, i) => ({
    name: `${String(i).padStart(2, '0')} — ${mod.code} · ${mod.name}`,
    description: [
      `**${mod.code} — ${mod.name}** · ${mod.frs} · ${mod.endpoints.length} request`,
      '',
      `Điều kiện trước: ${mod.pre}`,
      ...(mod.note ? ['', mod.note] : []),
    ].join('\n'),
    item: mod.endpoints.map((ep) => requestItem(mod, ep)),
  })),
  variable: ENV_VARS.map(([key, value]) => ({ key, value, type: 'string' })),
};

writeFileSync(join(here, 'TriAssess.postman_collection.json'), JSON.stringify(collection, null, 2) + '\n', 'utf8');

const environment = {
  id: 'b2c4d6e8-0a1b-4c3d-8e5f-triassessenv01',
  name: 'TriAssess — Local (demo data)',
  values: ENV_VARS.map(([key, value, description]) => ({ key, value, type: 'default', enabled: true, description })),
  _postman_variable_scope: 'environment',
};

writeFileSync(join(here, 'TriAssess.postman_environment.json'), JSON.stringify(environment, null, 2) + '\n', 'utf8');

// ── Tài liệu test plan ───────────────────────────────────────────────────────────────────────
const esc = (s) => String(s ?? '').replace(/\|/g, '\\|').replace(/\n/g, ' ');
const total = modules.reduce((n, m) => n + m.endpoints.length, 0);

const head = readFileSync(join(here, 'doc-intro.md'), 'utf8')
  .replace('{{TOTAL}}', String(total))
  .replace(
    '{{WAVES}}',
    modules
      .map((m, i) => `| Đợt ${i} | **${m.code}** — ${m.name} | ${m.endpoints.length} | ${m.frs} |`)
      .join('\n')
  );

const body = modules
  .map((mod, i) => {
    const rows = mod.endpoints
      .map(
        (ep) =>
          `| ${ep.id} | \`${ep.method} ${ep.path.split('?')[0]}\` | ${esc(ep.role)} | ${esc(ep.in)} | \`${ep.ok}\` ${esc(
            ep.out
          )} | ${esc(ep.err)} | ☐ |`
      )
      .join('\n');
    return [
      `## Đợt ${i} — ${mod.code} · ${mod.name}`,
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
  })
  .join('\n---\n\n');

const tail = readFileSync(join(here, 'doc-outro.md'), 'utf8');

writeFileSync(join(repoRoot, 'docs', 'plans', 'postman-test-plan.md'), [head, body, tail].join('\n'), 'utf8');

console.log(`Đã sinh: ${modules.length} module, ${total} request.`);
console.log('  docs/plans/postman/TriAssess.postman_collection.json');
console.log('  docs/plans/postman/TriAssess.postman_environment.json');
console.log('  docs/plans/postman-test-plan.md');
