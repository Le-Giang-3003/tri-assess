#!/usr/bin/env node
// Seed local cho TriAssess — dựng dữ liệu bằng cách GỌI API như người dùng thật (không ghi thẳng DB),
// nên mọi luật nghiệp vụ và AuditLogs đều chạy. Xem tools/seed/README.md.
//
// Chỗ phải ghi SQL vì API không có đường (đánh dấu `sql(` ở từng chỗ): hồ sơ giảng viên của Admin,
// mật khẩu của tài khoản import, LockAt của nộp bài. Bỏ khi backend có đường API cho chúng.
import { execFileSync } from 'node:child_process';
import fs from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';

const HERE = path.dirname(fileURLToPath(import.meta.url));
const API = process.env.SEED_API ?? 'http://localhost:5086/api/v1';
const SQL_SERVER = process.env.SEED_SQL_SERVER ?? '.\\SQLEXPRESS';
const SQL_DB = process.env.SEED_DB ?? 'TriAssess';
const cfg = fs.readFileSync(path.resolve(HERE, '../../backend/src/TriAssess.Api/appsettings.Development.json'), 'utf8');
const ADMIN_EMAIL = process.env.SEED_ADMIN_EMAIL ?? cfg.match(/"FirstAdminEmail":\s*"([^"]+)"/)?.[1];
const PASSWORD = process.env.SEED_PASSWORD ?? cfg.match(/"FirstAdminPassword":\s*"([^"]+)"/)?.[1];
if (!ADMIN_EMAIL || !PASSWORD) throw new Error('Thiếu Seed:FirstAdminEmail / Seed:FirstAdminPassword trong appsettings.Development.json');

// Ngày tương đối: seed chạy ngày nào cũng đúng, không mốc tuyệt đối nào hết hạn.
const day = n => new Date(Date.now() + n * 864e5);
const ymd = d => d.toISOString().slice(0, 10);
const iso = d => d.toISOString().replace(/\.\d+Z$/, 'Z');

// Xác thực: mặc định Windows auth (-E). Máy nào dùng SQL login thì khai SEED_SQL_USER +
// SEED_SQL_PASSWORD — `ConnectionStrings:Default` có thể đăng nhập bằng `sa` trong khi tài khoản
// Windows không có quyền trên database đó, và khi ấy `-E` chết với "Login failed for user".
const SQL_USER = process.env.SEED_SQL_USER;
const SQL_AUTH = SQL_USER ? ['-U', SQL_USER, '-P', process.env.SEED_SQL_PASSWORD ?? '', '-C'] : ['-E'];
const sql = q => execFileSync('sqlcmd', ['-S', SQL_SERVER, '-d', SQL_DB, ...SQL_AUTH, '-b', '-I', '-h', '-1', '-W', '-Q', `SET NOCOUNT ON; ${q}`], { encoding: 'utf8' }).trim();
const sleep = ms => new Promise(r => setTimeout(r, ms));
const log = (...a) => console.log(...a);
const stage = t => log(`\n== ${t}`);

// ---- HTTP ----
const tokens = {};
async function call(who, method, url, body, form) {
  const h = {};
  if (who) h.Authorization = `Bearer ${tokens[who]}`;
  let b;
  if (form) b = form; else if (body !== undefined) { h['Content-Type'] = 'application/json'; b = JSON.stringify(body); }
  const r = await fetch(API + url, { method, headers: h, body: b });
  const text = await r.text(); let json; try { json = JSON.parse(text); } catch { json = text; }
  return { status: r.status, json, data: json?.data, code: json?.code };
}
// Sai là dừng ngay và in body: seed dở dang tệ hơn seed không chạy.
async function must(what, who, method, url, body, ok = [200, 201, 202, 204], form) {
  const r = await call(who, method, url, body, form);
  if (!ok.includes(r.status)) throw new Error(`${what}: ${method} ${url} → ${r.status} ${r.code ?? ''}\n${JSON.stringify(r.json).slice(0, 800)}`);
  return r;
}
async function login(key, email) {
  const r = await call(null, 'POST', '/auth/login', { email, password: PASSWORD });
  if (r.status !== 200) throw new Error(`login ${email} → ${r.status} ${JSON.stringify(r.json).slice(0, 300)}`);
  tokens[key] = r.data.accessToken;
  const n = await call(key, 'GET', '/privacy-notice/current');
  if (n.status === 200) await call(key, 'POST', '/privacy-notice/acknowledge', { version: n.data.version ?? n.data.id, researchConsent: true });
}
const pdf = () => new Blob(['%PDF-1.4\nseed\n%%EOF'], { type: 'application/pdf' });
const zip = () => new Blob([Buffer.from([0x50, 0x4b, 0x03, 0x04, ...new Array(20).fill(0)])], { type: 'application/zip' });
const fileForm = (name, mk = pdf) => { const f = new FormData(); f.append('file', mk(), name); return f; };
const csvForm = (name, text) => { const f = new FormData(); f.append('file', new Blob([text], { type: 'text/csv' }), name); return f; };

async function waitFor(what, fn, { every = 5000, max = 8 * 60 * 1000 } = {}) {
  const t0 = Date.now();
  for (;;) {
    const v = await fn();
    if (v) return v;
    if (Date.now() - t0 > max) throw new Error(`hết giờ chờ: ${what}`);
    process.stdout.write('.'); await sleep(every);
  }
}

// ============================ dữ liệu mẫu ============================
const LECTURERS = [1, 2, 3, 4, 5, 6, 7, 8].map(i => ({ key: `gv0${i}`, email: `gv0${i}@fpt.edu.vn`, code: `GV00${i}`, name: `Giang Vien ${i}` }));
const TEAMS = [
  { code: 'FA26SE101', en: 'StockWise RFID Warehouse', vi: 'Quan ly kho RFID', sup: 'gv01', students: ['sv101', 'sv102', 'sv103', 'sv104', 'sv105'], scenario: 'A' },
  { code: 'FA26SE102', en: 'CampusMeet Room Booking', vi: 'Dat phong hop truong', sup: 'gv05', students: ['sv201', 'sv202', 'sv203', 'sv204'], scenario: 'B' },
  { code: 'FA26SE103', en: 'HealthTrack Wellness App', vi: 'Ung dung suc khoe', sup: 'gv06', students: ['sv301', 'sv302', 'sv303'], scenario: 'C' },
  { code: 'FA26SE104', en: 'LabBooking Platform', vi: 'Dat lich phong lab', sup: 'gv07', students: ['sv401', 'sv402', 'sv403'], scenario: 'D' },
];
const mode = process.argv[2];
if (process.argv.length > 3 || (mode && !['--practice', '--seal-wf1'].includes(mode)))
  throw new Error('Dùng seed.mjs [--practice | --seal-wf1]');
const practice = mode === '--practice';
const practiceTerm = 'Fall 2026 - WF practice';
const SCENARIOS = practice ? {
  A: 'WF-03 · Đã khóa phán quyết, có biên bản. Mở Decision để soạn, ký và công bố.',
  B: 'WF-02 · Đã niêm phong. Chair mở phiên, điểm danh, demo, ghi External rồi khóa.',
  C: 'WF-01 · Draft. Thử nộp lại Report5, chốt và mở lại. Khi sẵn sàng chạy node tools/seed/seed.mjs --seal-wf1',
  D: 'WF-01 ngoại lệ · Không nộp, tự chốt và niêm phong thiếu tag.',
} : {
  A: 'Đi tới cùng: niêm phong → phiên họp → khoá đánh giá → quyết định Published → phiên Completed. Còn 1 action item chờ leader trả lời.',
  B: 'Đã niêm phong, phiên hội đồng ĐANG DIỄN RA: đã điểm danh, ghi demo, nhập nhận định External, có biên bản — CHƯA khoá đánh giá.',
  C: 'Nộp dở: mới tải 1/6 tài liệu, chưa chốt. Còn tải thêm + chốt được ngay.',
  D: 'Mới đăng ký slot xong, chưa nộp gì. Điểm bắt đầu của luồng sinh viên.',
};
const byScenario = s => TEAMS.find(t => t.scenario === s);

// ============================ chạy ============================
const probe = await fetch(API + '/privacy-notice/current').catch(() => null);
if (!probe) throw new Error(`Không gọi được API ở ${API}. Khởi động backend trước (xem README).`);

if (mode && !['localhost', '127.0.0.1', '[::1]'].includes(new URL(API).hostname))
  throw new Error('Chỉ dùng chế độ thực hành với API local.');
if (mode === '--seal-wf1') {
  // Chỉ dời hạn của đúng bộ mẫu, job thật vẫn chịu trách nhiệm chốt và chụp SHA.
  const t = byScenario('C');
  const ids = sql(`SELECT s.RoundId, s.TeamId, s.Id FROM Submissions s
    JOIN Teams t ON t.Id=s.TeamId JOIN AssessmentRounds r ON r.Id=s.RoundId
    JOIN Terms p ON p.Id=r.TermId AND p.Id=t.TermId
    WHERE p.Code='FA26' AND p.Name=N'${practiceTerm}' AND t.ProjectCode='${t.code}'
      AND r.MilestoneType='EligibilityCommittee'`);
  if (!/^\d+\s+\d+\s+\d+$/.test(ids)) throw new Error('Không tìm được duy nhất một bộ WF-01 trên DB practice.');
  const [round, team, id] = ids.split(/\s+/).map(Number);
  const leader = t.students[0];
  await login(leader, leader + '@fpt.edu.vn');
  const read = async () => (await must('WF-01', leader, 'GET', `/rounds/${round}/teams/${team}/submission`)).data;
  const before = await read();
  if (before.id !== id) throw new Error('Kiểm tra lại SEED_API và SEED_DB.');
  if (before.status !== 'Sealed') {
    sql(`UPDATE s SET LockAt=DATEADD(minute,-1,SYSUTCDATETIME()) FROM Submissions s
      WHERE s.Id=${id} AND s.RoundId=${round} AND s.TeamId=${team}
        AND s.Status IN ('Draft','Finalized') AND s.LockAt>SYSUTCDATETIME()`);
  }
  const sealed = await waitFor('WF-01 Sealed', async () => {
    const current = await read();
    return current.status === 'Sealed' ? current : null;
  });
  log(t.code, sealed.status, { auto: sealed.isAutoFinalized, incomplete: sealed.isIncomplete, sha: sealed.commitSha });
  process.exit(0);
}
stage('1. Admin mượn ProgramManager tạm để dựng kỳ (sẽ trả lại ở chặng 3b)');
await login('admin', ADMIN_EMAIL);
const terms = (await must('terms', 'admin', 'GET', '/terms')).data;
if ((terms.items ?? terms).length || (practice && sql('SELECT COUNT(*) FROM Terms') !== '0'))
  throw new Error('Database đã có kỳ học — seed chỉ chạy trên DB TRỐNG. Hãy dùng DB dev mới.');
// sql: Admin cần hồ sơ giảng viên mới cấp được ProgramManager; hồ sơ chỉ do import tạo; import cần một kỳ (vòng lặp chết).
sql(`IF NOT EXISTS(SELECT 1 FROM Lecturers WHERE UserId=1) INSERT INTO Lecturers (UserId, LecturerCode, Department, CreatedAt, UpdatedAt) VALUES (1,'ADMIN01',N'SE',SYSUTCDATETIME(),SYSUTCDATETIME())`);
await must('grant PM', 'admin', 'PUT', '/users/1/roles/ProgramManager');
await login('admin', ADMIN_EMAIL); // vai nằm trong claim

stage('3. Kỳ học + import giảng viên, nhóm');
const termId = (await must('term', 'admin', 'POST', '/terms', {
  code: 'FA26', name: practice ? practiceTerm : 'Fall 2026', startDate: ymd(day(-70)), endDate: ymd(day(90)), baselineDeadline: iso(day(30)), status: 'Active',
})).data.id;
const lecCsv = ['email,lecturerCode,fullName,department', ...LECTURERS.map(l => `${l.email},${l.code},${l.name},SE`), 'pm@fpt.edu.vn,PM001,Program Manager,SE'].join('\n');
const teamCsv = ['projectCode,nameEn,nameVi,studentEmail,studentCode,studentFullName,isLeader,major,cohort,supervisorEmail,secondSupervisorEmail'];
TEAMS.forEach((t, ti) => t.students.forEach((s, i) => teamCsv.push(`${t.code},${t.en},${t.vi},${s}@fpt.edu.vn,SE18${ti + 1}${String(i + 1).padStart(3, '0')},Sinh Vien ${s.slice(2)},${i === 0},SE,K18,${t.sup}@fpt.edu.vn,`)));
const importAndWait = async (kind, csv) => {
  const before = ((await call('admin', 'GET', `/terms/${termId}/imports`)).data ?? []).length;
  await must(`import ${kind}`, 'admin', 'POST', `/terms/${termId}/imports/${kind}`, undefined, [202], csvForm(`${kind}.csv`, csv));
  const r = await waitFor(`import ${kind}`, async () => {
    const items = (await call('admin', 'GET', `/terms/${termId}/imports`)).data ?? [];
    const j = items.length > before ? items.reduce((m, x) => (x.id > m.id ? x : m)) : null;
    return j && ['Completed', 'Failed', 'PartiallyCompleted'].includes(j.status) ? j : null;
  }, { every: 1500, max: 90000 });
  if (r.failedRows || r.status !== 'Completed') throw new Error(`import ${kind} ${r.status}, lỗi ${r.failedRows} dòng: ${JSON.stringify(r.errors).slice(0, 600)}`);
};
await importAndWait('lecturers', lecCsv);
await importAndWait('teams', teamCsv.join('\n'));
// sql: tài khoản do import tạo KHÔNG có mật khẩu, và /auth/password/forgot thoát im lặng với họ → dùng chung mật khẩu Admin.
sql(`UPDATE u SET u.PasswordHash=(SELECT PasswordHash FROM Users WHERE Id=1), u.PasswordSetAt=SYSUTCDATETIME() FROM Users u WHERE u.PasswordHash IS NULL`);


stage('3b. Bàn giao: PM là tài khoản riêng, Admin chỉ còn role Admin');
const pmId = Number(sql(`SELECT Id FROM Users WHERE Email='pm@fpt.edu.vn'`));
await must('grant PM → pm', 'admin', 'PUT', `/users/${pmId}/roles/ProgramManager`);
await must('revoke PM ← admin', 'admin', 'DELETE', '/users/1/roles/ProgramManager');
// sql: PM bắt buộc có hồ sơ giảng viên nên import gán luôn role Lecturer, mà API khoá việc thu hồi role do import gán.
// FE chưa xử lý tài khoản nhiều role, nên gỡ dòng role Lecturer (giữ hồ sơ giảng viên) để tài khoản chỉ còn ProgramManager.
sql(`DELETE ur FROM UserRoles ur JOIN Roles r ON r.Id=ur.RoleId WHERE ur.UserId=${pmId} AND r.Name='Lecturer'`);
await login('pm', 'pm@fpt.edu.vn');
stage('3c. Khung đánh giá (PM publish)');
// Ngưỡng còn trống vì đang chờ GVHD chốt (Report 3 §5.4 #4, #5): điền giá trị đề xuất rồi publish.
for (const [fw, code, threshold] of [[3, 'C4', 0.2], [2, 'R2-05', 1]]) {
  const c = (await must('claims', 'pm', 'GET', `/frameworks/${fw}/claims`)).data.find(x => x.code === code);
  const { id, sources, standardRefs, ...rest } = c;
  await must(`threshold ${code}`, 'pm', 'PUT', `/claims/${id}`, { ...rest, threshold });
}
for (const id of [1, 2, 3]) await must(`publish fw${id}`, 'pm', 'POST', `/frameworks/${id}/publish`);

stage('4. Đăng nhập mọi tài khoản');
for (const l of LECTURERS) await login(l.key, l.email);
for (const t of TEAMS) for (const s of t.students) await login(s, `${s}@fpt.edu.vn`);
for (const t of TEAMS) {
  t.leader = t.students[0];
  t.id = Number(sql(`SELECT Id FROM Teams WHERE ProjectCode='${t.code}'`));
  const d = (await must('team', t.leader, 'GET', `/teams/${t.id}`)).data;
  t.members = d.members.map(m => ({ id: m.studentId ?? m.id, code: m.studentCode, leader: m.isLeader }));
}

stage('5. Mốc Council 1.1, OGA, phòng, slot');
const R = (await must('round', 'pm', 'POST', `/terms/${termId}/rounds`, { milestoneType: 'EligibilityCommittee', name: 'Council 1.1 - Eligibility Committee', sequence: 3, frameworkId: 3 })).data.id;
await must('round config', 'pm', 'PATCH', `/rounds/${R}`, { slotRegistrationDeadline: iso(day(5)), requiredTeamSlots: 3, finalizeCutoffHours: 0 });
await must('required tags', 'pm', 'PUT', `/rounds/${R}/required-artifact-types`, { artifactTypeCodes: ['Report5', 'Report6', 'TestReport', 'SourcePackage', 'DemoVideo', 'Slide'] });
await must('oga components', 'pm', 'PUT', `/terms/${termId}/oga-components`, {
  components: [[1, 'Project Introduction', 4], [2, 'Project Management Plan', 8], [3, 'SRS', 20], [4, 'SDD', 20], [5, 'Implementation and Test', 20], [6, 'Final Report', 20], [7, 'Capstone Defense', 8]]
    .map(([n, name, w]) => ({ reportNo: n, name, weightPercent: w, minPartScore: 2 })),
});
await must('time slots', 'pm', 'POST', `/rounds/${R}/time-slots`, { reviewDates: [ymd(day(7)), ymd(day(8)), ymd(day(9))] });
const slotIds = (await must('slots', 'pm', 'GET', `/rounds/${R}/time-slots`)).data.map(s => s.id);
for (const [c, b] of [['BE-101', 'Beta'], ['BE-102', 'Beta'], ['AL-201', 'Alpha'], ['AL-202', 'Alpha']]) await must('room', 'pm', 'POST', '/rooms', { code: c, building: b });

stage('6. Hồ sơ đăng ký (REG)');
const FEATURES = [['FR-01', 'Nop minh chung', 'Student'], ['FR-02', 'Cham diem', 'Lecturer'], ['FR-03', 'Xep lich', 'Admin']];
const v1Form = () => { const f = fileForm('phieu.pdf'); FEATURES.forEach(([c, ti, a], i) => { f.append(`features[${i}].code`, c); f.append(`features[${i}].title`, ti); f.append(`features[${i}].actorName`, a); f.append(`features[${i}].priority`, 'Must'); }); return f; };
async function registration(t) {
  await must('REG v1', t.sup, 'POST', `/teams/${t.id}/registration-versions/v1`, undefined, [201], v1Form());
  await must('REG v2', t.leader, 'POST', `/teams/${t.id}/registration-versions`, undefined, [201]);
  const v2 = (await must('REG list', t.leader, 'GET', `/teams/${t.id}/registration-versions`)).data.find(v => v.status === 'Draft');
  await must('REG patch', t.leader, 'PATCH', `/registration-versions/${v2.id}`, {
    features: FEATURES.map(([c, ti, a]) => ({ code: c, title: ti, actorName: a, priority: 'Must', isOutOfScope: false })),
    changes: [{ changeType: 'Modified', description: 'Thu hep FR-01', reference: 'Bien ban Review 1' }],
  });
  await must('REG submit', t.leader, 'POST', `/registration-versions/${v2.id}/submit`, undefined, [200], fileForm('p2.pdf'));
  await must('REG approve', t.sup, 'POST', `/registration-versions/${v2.id}/approve`);
  await must('REG baseline', t.sup, 'POST', `/registration-versions/${v2.id}/baseline`);
  const ucs = [];
  for (let i = 1; i <= (practice ? 20 : 5); i++) ucs.push((await must('UC', t.leader, 'POST', `/teams/${t.id}/use-cases`, { code: `UC-${String(i).padStart(2, '0')}`, name: `Use case ${i}`, registeredInReport3: true, transactionCount: 3, teamStatus: practice ? 'Completed' : 'InProgress' })).data.id);
  await must('UC confirm', t.sup, 'POST', `/teams/${t.id}/use-cases/confirm`, { useCaseIds: [] });
  const wfs = [];
  for (let i = 1; i <= 4; i++) wfs.push((await must('WF', t.leader, 'POST', `/teams/${t.id}/demo-workflows`, {
    code: `WF0${i}`, title: practice ? ['Create request', 'Review and approve', 'Process request', 'View results'][i - 1] : `Workflow ${i}`, actors: 'Student', preconditions: 'Co tai khoan', expectedResult: 'Thanh cong', hasExceptionBranch: i === 1,
    durationMinutes: 8, presenterStudentId: t.members[i % t.members.length].id, sortOrder: i, useCaseIds: practice ? ucs.slice((i - 1) * 5, i * 5) : [ucs[i - 1], ucs[i]],
  })).data.id);
  await must('WF freeze', t.sup, 'POST', `/teams/${t.id}/demo-workflows/freeze`);
  t.ucs = ucs; t.wfs = wfs;
}
for (const t of TEAMS) {
  if (practice || 'AB'.includes(t.scenario)) await registration(t);
  else await must('REG v1', t.sup, 'POST', `/teams/${t.id}/registration-versions/v1`, undefined, [201], v1Form()); // C, D: dừng ở v1.0
  log(' ', t.code, 'ok');
}

stage('7. Đăng ký slot → xếp lịch → công bố');
await must('→SlotRegistration', 'pm', 'POST', `/rounds/${R}/transitions`, { to: 'SlotRegistration' });
for (const l of LECTURERS) await must('availability', l.key, 'PUT', `/rounds/${R}/my-availability`, { timeSlotIds: slotIds });
TEAMS.forEach((t, i) => t.slots = [0, 1, 2].map(j => slotIds[(i * 3 + j) % slotIds.length]));
for (const t of TEAMS) await must('team slots', t.leader, 'PUT', `/rounds/${R}/teams/${t.id}/availability`, { timeSlotIds: t.slots });
await must('→Scheduling', 'pm', 'POST', `/rounds/${R}/transitions`, { to: 'Scheduling' });
const runDone = async (url, label) => {
  const run = (await must(label, 'pm', 'POST', url, {})).data;
  const d = await waitFor(label, async () => { const r = (await call('pm', 'GET', `/schedule-runs/${run.id}`)).data; return r.status !== 'Running' ? r : null; }, { every: 1500, max: 60000 });
  return { id: run.id, ...d };
};
const sched = await runDone(`/rounds/${R}/schedule-runs`, 'schedule run');
if (sched.status !== 'Succeeded') throw new Error(`xếp lịch ${sched.status}: ${sched.log}`);
await must('apply', 'pm', 'POST', `/schedule-runs/${sched.id}/apply`);
const rooms = await runDone(`/rounds/${R}/room-assignment-runs`, 'room run');
if (rooms.status === 'Succeeded') await must('apply rooms', 'pm', 'POST', `/schedule-runs/${rooms.id}/apply`);
await must('publish schedule', 'pm', 'POST', `/rounds/${R}/schedule/publish`);

stage('8. Phiên + vai hội đồng của từng nhóm');
const councils = (await must('councils', 'pm', 'GET', `/rounds/${R}/councils`)).data;
log(JSON.stringify(councils).slice(0, 1500));

// Khoá tài khoản theo tên: council trả fullName "Giang Vien N" → khoá gv0N.
const keyOfName = n => `gv0${n.match(/(\d+)$/)[1]}`;
for (const t of TEAMS) {
  for (const c of councils) {
    const sess = c.slots.flatMap(sl => sl.sessions).find(x => x.teamId === t.id);
    if (!sess) continue;
    t.sessionId = sess.id;
    t.role = Object.fromEntries(c.members.map(m => [m.councilRole, keyOfName(m.fullName)]));
  }
  t.submissionId = (await must('submission', t.leader, 'GET', `/rounds/${R}/teams/${t.id}/submission`)).data.id;
}

if (practice) {
  for (const [i, scenario] of ['C', 'B', 'A'].entries()) {
    const t = byScenario(scenario);
    const repository = process.env[`SEED_WF${i + 1}_REPO`]?.trim();
    if (!repository) continue;
    const result = await call(t.leader, 'POST', `/teams/${t.id}/repository`, { repository });
    if (result.status !== 200) console.warn(t.code, 'Chưa liên kết GitHub', result.status, result.code);
  }
}

stage('9. Nộp minh chứng (EVD)');
const upload = async (t, tag, kind) => {
  const f = new FormData(); f.append('artifactTypeCode', tag);
  if (practice && kind === 'zip') {
    // ZIP nhỏ chứa demo.js để có thể tải xuống và giải nén khi tập.
    f.append('file', new Blob([Buffer.from('UEsDBBQAAAAIALRzjF1Fa7J+SwAAAFAAAAAHAAAAZGVtby5qc0qtKMgvKlFIzs8rLlEoyS9JzFGwVcgsSc0tVrC1gzD0ilJTSpNTNTSKS3N1wEKaILni0lwFbTBXr6AoMzlVR8FAk5cLAAAA//8DAFBLAQIUABQAAAAIALRzjF1Fa7J+SwAAAFAAAAAHAAAAAAAAAAAAAAAAAAAAAABkZW1vLmpzUEsFBgAAAAABAAEANQAAAHAAAAAAAA==', 'base64')], { type: 'application/zip' }), 'src.zip');
  } else if (practice && tag !== 'DemoVideo') {
    const content = `# ${t.en} / ${tag}\n\nPractice submission for ${t.code}.\n\n` +
      t.wfs.map((_, i) => `- WF0${i + 1}: UC ${i * 5 + 1} to ${i * 5 + 5} — verify input, save, check result.`).join('\n');
    f.append('file', new Blob([content], { type: 'text/markdown' }), tag + '.md');
  } else if (kind === 'url') f.append('externalUrl', 'https://youtu.be/seed-demo'); else f.append('file', kind === 'zip' ? zip() : pdf(), kind === 'zip' ? 'src.zip' : `${tag}.pdf`);
  await must(`upload ${tag}`, t.leader, 'POST', `/rounds/${R}/teams/${t.id}/submission/artifacts`, undefined, [201], f);
};
const TAGS = [['Report5', 'pdf'], ['Report6', 'pdf'], ['TestReport', 'pdf'], ['SourcePackage', 'zip'], ['DemoVideo', 'url'], ['Slide', 'url']];
if (practice) {
  for (const tag of ['Report1', 'Report2', 'Report3', 'Report4', 'DemoScript']) TAGS.push([tag, 'pdf']);
}
for (const t of TEAMS.filter(t => 'AB'.includes(t.scenario))) {
  for (const [tag, kind] of TAGS) await upload(t, tag, kind);
  await must('finalize', t.leader, 'POST', `/submissions/${t.submissionId}/finalize`);
  log(' ', t.code, 'đã chốt');
}
await upload(byScenario('C'), 'Report5', 'pdf');
if (practice) {
  // Còn thiếu Slide để thấy cảnh báo khi chốt, tải lại Report5 sẽ tạo v2.
  for (const [tag, kind] of TAGS)
    if (!['Report5', 'Slide'].includes(tag)) await upload(byScenario('C'), tag, kind);
} else log(' ', byScenario('C').code, 'tải dở 1/6');

stage('10. Chấm Internal của GVHD + đóng góp + OGA');
const claimVal = c => c.valueType === 'YesNo' ? { yesNo: true } : c.valueType === 'Number' ? { number: c.comparator === 'Lte' ? (c.threshold ?? 0) * 0.5 : Math.max((c.threshold ?? 0) * 1.2, 1) } : { level: 'Pass' };
for (const t of TEAMS.filter(t => practice || 'AB'.includes(t.scenario))) {
  const S = t.members.map(m => m.id);
  await must('contributions', t.leader, 'PUT', `/rounds/${R}/teams/${t.id}/contributions`, { rows: S.map((id, i) => ({ studentId: id, roleTitle: i === 0 ? 'Team Leader' : 'Developer', developmentWork: 'Module ' + (i + 1), documentationWork: 'Report ' + (i + 1), ownedPaths: `src/m${i + 1}/**`, manHours: 100, sharePercent: Math.floor(100 / S.length) + (i === 0 ? 100 % S.length : 0), note: null })) });
  await must('confirm contributions', t.sup, 'POST', `/rounds/${R}/teams/${t.id}/contributions/confirm`);
  await must('oga', t.sup, 'PUT', `/teams/${t.id}/oga-scores`, { scores: S.flatMap(id => [1, 2, 3, 4, 5, 6].map(n => ({ studentId: id, reportNo: n, score: 8 }))) });
  const cur = (await must('internal get', t.sup, 'GET', `/rounds/${R}/teams/${t.id}/internal-judgments`)).data.claims;
  await must('internal put', t.sup, 'PUT', `/rounds/${R}/teams/${t.id}/internal-judgments`, {
    claims: cur.map(c => ({ claimDefinitionId: c.claimDefinitionId, studentId: c.studentId, unavailable: false, note: 'GVHD ghi', ...claimVal(c) })),
  });
  log(' ', t.code, 'ok');
}

stage('11. Niêm phong (đưa LockAt về quá khứ rồi chờ job)');
// sql: API không có đường dời LockAt về quá khứ; production thì LockAt tới hạn tự nhiên, job niêm phong tự bắt.
const sealTeams = TEAMS.filter(t => (practice ? 'ABD' : 'AB').includes(t.scenario));
sql(`UPDATE Submissions SET LockAt = DATEADD(minute,-5,SYSUTCDATETIME()) WHERE Id IN (${sealTeams.map(t => t.submissionId).join(',')})`);
await waitFor('niêm phong', async () => {
  for (const t of sealTeams) if ((await call(t.leader, 'GET', `/rounds/${R}/teams/${t.id}/submission`)).data.status !== 'Sealed') return null;
  return true;
}, { every: 10000, max: 8 * 60 * 1000 });
log('\n đã niêm phong:', sealTeams.map(t => t.code).join(', '));

// C2 chưa đạt để luyện PassWithRevisions và kiểm tra điều kiện gửi duyệt.
function practiceJudgment(c) {
  if (c.claimCode === 'C2') return { yesNo: false };
  if (c.claimCode === 'B2') return { number: 20 };
  return claimVal(c);
}
stage('12. Mở phiên, điểm danh, demo, External, biên bản');
const extVal = (c, n) => c.valueType === 'YesNo' ? { yesNo: n % 4 !== 0 } : c.valueType === 'Number' ? { number: c.comparator === 'Lte' ? (c.threshold ?? 0) * 0.5 : Math.max((c.threshold ?? 0) * 1.2, 1) } : { level: n % 5 === 0 ? 'Fail' : n % 3 === 0 ? 'NeedsRevision' : 'Pass' };
for (const t of practice ? [byScenario('A')] : sealTeams) {
  const sid = t.sessionId, S = t.members.map(m => m.id), { Chair, Secretary, Reviewer } = t.role;
  await must('open', Chair, 'POST', `/review-sessions/${sid}/open`);
  await must('attendance', Chair, 'PUT', `/review-sessions/${sid}/attendance`, { rows: S.map((id, i) => ({ studentId: id, isPresent: practice || i !== S.length - 1, absenceReason: !practice && i === S.length - 1 ? 'Om' : null })) });
  await must('demo', Chair, 'PUT', `/review-sessions/${sid}/demo-results`, {
    demoBuildSha: '7fd1a60b01f91b314f59955a4e4d4e80d8edf11d',
    workflows: t.wfs.map(w => ({ workflowId: w, demoResult: 'Passed', demoNote: 'ok' })),
    useCases: (practice ? t.ucs : t.ucs.slice(0, 4)).map(u => ({ useCaseId: u, demoResult: 'Passed', demoTransactionsVerified: true })),
  });
  await must('demo issue', Reviewer, 'POST', `/review-sessions/${sid}/demo-issues`, { severity: 'LogicError', title: 'Tinh sai tong tien', stepsToReproduce: '1. them 2 sp 2. ap ma', screenshotStorageKey: null, workflowId: t.wfs[0] }, [201]);
  const slots = (await must('ext get', Chair, 'GET', `/review-sessions/${sid}/external-judgments`)).data.claims;
  let n = 0;
  await must('ext put', Reviewer, 'PUT', `/review-sessions/${sid}/external-judgments`, {
    claims: slots.map(c => ({ claimDefinitionId: c.claimDefinitionId, studentId: c.studentId, unavailable: false, note: practice && c.claimCode === 'C2' ? 'Thiếu bước cấu hình khi cài đặt trên máy sạch.' : 'HD ghi', ...(practice ? practiceJudgment(c) : extVal(c, ++n)) })),
  });
  await must('minute', Secretary, 'POST', `/review-sessions/${sid}/minutes`, { content: practice ? 'C2: bổ sung hướng dẫn cài đặt trên máy sạch và minh chứng chạy thử.' : 'Hoi dong yeu cau bo sung minh chung kiem thu.' }, [201]);
  await must('minute', Reviewer, 'POST', `/review-sessions/${sid}/minutes`, { content: 'Reviewer ghi chu them ve module thanh toan.' }, [201]);
  log(' ', t.code, 'phiên', sid, `Chair=${Chair} Secretary=${Secretary} Reviewer=${Reviewer}`);
}

stage('13. Nhóm A: khóa đánh giá và xử lý xung đột');
{
  const t = byScenario('A'), sid = t.sessionId, S = t.members.map(m => m.id), { Chair, Secretary, Reviewer } = t.role;
  await must('lock', Chair, 'POST', `/review-sessions/${sid}/lock-judgments`);
  const pick = r => {
    const recorded = r.cells.filter(c => c.status === 'Recorded');
    const c = recorded.find(c => practice && c.source === 'External')
      ?? recorded.find(c => c.source !== 'Industry') ?? recorded[0];
    return r.valueType === 'YesNo' ? { yesNo: c.yesNo } : r.valueType === 'Number' ? { number: c.number } : { level: c.level };
  };
  await waitFor('ma trận chốt hết', async () => {
    const mx = (await must('matrix', Chair, 'GET', `/review-sessions/${sid}/triangulation-matrix`)).data;
    for (const r of mx.rows.filter(r => r.result?.status === 'Conflict'))
      await must('resolve', Chair, 'POST', `/claim-results/${r.result.id}/resolve`, { rowVersion: r.result.rowVersion, ...pick(r), note: 'Hoi dong doc lai minh chung va chot.' });
    return mx.rows.length && mx.rows.every(r => r.result && !['Pending', 'Conflict'].includes(r.result.status)) ? true : null;
  }, { every: 20000, max: 8 * 60 * 1000 });
  const so = (await must('suggested', Chair, 'GET', `/review-sessions/${sid}/suggested-outcome`)).data;
  const sug = so.teamOutcome;
  if (practice) {
    log('WF-03 · Kết quả gợi ý', sug, '· Chưa tạo quyết định');
    if (sug !== 'PassWithRevisions') console.warn('Kiểm tra mức trần trên ma trận trước khi chọn kết quả.');
  } else {
    let dec = await call(Chair, 'GET', `/review-sessions/${sid}/decision`);
    if (dec.status !== 200) dec = await must('create decision', Chair, 'POST', `/review-sessions/${sid}/decision`, {}, [200, 201]);
    const D = dec.data.id;
    await must('decision edit', Chair, 'PATCH', `/decisions/${D}`, {
      finalOutcome: sug, outcomeNote: 'Theo goi y cua he thong', revisionDueAt: sug === 'PassWithRevisions' ? iso(day(14)) : undefined,
      studentOutcomes: S.map(id => ({ studentId: id, finalOutcome: sug, outcomeNote: 'ok' })),
    });
    await must('action item', Chair, 'POST', `/decisions/${D}/action-items`, { priority: 'Mandatory', title: 'Bo sung test module thanh toan', description: 'Them unit test.', claimDefinitionId: null, dueAt: iso(day(14)) }, [201]);
    await must('submit approval', Chair, 'POST', `/decisions/${D}/submit-for-approval`);
    for (const k of [Chair, Secretary, Reviewer]) await must('approve', k, 'POST', `/decisions/${D}/approve`);
    await must('publish', Chair, 'POST', `/decisions/${D}/publish`);
    await must('close', Chair, 'POST', `/review-sessions/${sid}/close`);
    log(' kết quả công bố:', sug);
  }
}

if (!practice) {
  stage('14. Đủ chuỗi 5 mốc');
  await import('./rounds.mjs');
} else {
  stage('14. Kiểm tra các điểm bắt đầu Council 1.1');
  const sessions = (await must('councils', 'pm', 'GET', `/rounds/${R}/councils`)).data
    .flatMap(c => c.slots.flatMap(slot => slot.sessions));
  for (const t of TEAMS) {
    const sub = (await must('submission', t.leader, 'GET', `/rounds/${R}/teams/${t.id}/submission`)).data;
    const session = sessions.find(s => s.id === t.sessionId);
    const ready = t.scenario === 'A';
    const draft = t.scenario === 'C';
    const empty = t.scenario === 'D';
    if (!session || session.status !== (ready ? 'InProgress' : 'Scheduled')
        || Boolean(session.judgmentLockedAt) !== ready
        || sub.status !== (draft ? 'Draft' : 'Sealed')
        || (draft && (!sub.canUpload || !sub.missingRequiredTags.includes('Slide')))
        || (!draft && sub.isIncomplete !== empty) || (empty && !sub.isAutoFinalized)
        || !t.role.Chair || !t.role.Secretary || !t.role.Reviewer)
      throw new Error(`${t.code} chưa sẵn sàng: kiểm tra phiên ${t.sessionId}, submission ${sub.id}`);
    log(t.code, 'submission', sub.id, sub.status, 'LockAt', sub.lockAt, 'SHA', sub.commitSha ?? '—');
  }
}

// ---- kết quả ----
stage('XONG — tài khoản (mật khẩu chung: giá trị Seed:FirstAdminPassword trong appsettings.Development.json)');
log(` Admin (chỉ role Admin)  : ${ADMIN_EMAIL}`);
log(' Program Manager        : pm@fpt.edu.vn');
for (const l of LECTURERS) log(` ${l.email.padEnd(20)} ${l.name}`);
for (const t of TEAMS) {
  log(`\n Nhóm ${t.code} (${t.en}) — kịch bản ${t.scenario}`);
  log(`   GVHD: ${t.sup}@fpt.edu.vn · phiên #${t.sessionId} · hội đồng: Chair ${t.role.Chair}, Secretary ${t.role.Secretary}, Reviewer ${t.role.Reviewer}`);
  log(`   SV  : ${t.students.map((s, i) => s + (i ? '' : '(leader)')).join(', ')}  @fpt.edu.vn`);
  log(`   ${SCENARIOS[t.scenario]}`);
}
