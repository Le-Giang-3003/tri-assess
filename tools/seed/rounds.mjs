#!/usr/bin/env node
// Chuỗi 5 mốc cho kỳ FA26: Review 1, 2 chạy trọn tới Closed; Council 1.2, 2 mở đăng ký slot.
// Chạy lại được: mốc đã có / bước đã qua thì bỏ qua. seed.mjs gọi ở cuối;
// với database đã seed sẵn thì chạy riêng: node tools/seed/rounds.mjs
import { execFileSync } from 'node:child_process';
import fs from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';

const HERE = path.dirname(fileURLToPath(import.meta.url));
const API = process.env.SEED_API ?? 'http://localhost:5086/api/v1';
const PASSWORD = process.env.SEED_PASSWORD ?? fs.readFileSync(path.resolve(HERE, '../../backend/src/TriAssess.Api/appsettings.Development.json'), 'utf8').match(/"FirstAdminPassword":\s*"([^"]+)"/)?.[1];

let token;
const tokens = {};
async function call(method, url, body, who, form) {
  const auth = who ? tokens[who] : token;
  const r = await fetch(API + url, {
    method,
    headers: { ...(!form && { 'Content-Type': 'application/json' }), ...(auth && { Authorization: `Bearer ${auth}` }) },
    body: form ?? (body && JSON.stringify(body)),
  });
  const json = await r.json().catch(() => null);
  if (r.status === 429) { await new Promise(ok => setTimeout(ok, ((json?.retryAfterSeconds ?? 60) + 1) * 1000)); return call(method, url, body, who, form); }
  if (!r.ok) throw Object.assign(new Error(`${method} ${url} (${who ?? 'pm'}) → ${r.status} ${JSON.stringify(json).slice(0, 600)}`), { status: r.status });
  return json?.data;
}
const list = d => (Array.isArray(d) ? d : d.items);
async function login(key) {
  if (tokens[key]) return key;
  tokens[key] = (await call('POST', '/auth/login', { email: `${key}@fpt.edu.vn`, password: PASSWORD })).accessToken;
  const notice = await call('GET', '/privacy-notice/current', undefined, key);
  await call('POST', '/privacy-notice/acknowledge', { version: notice.version ?? notice.id, researchConsent: true }, key).catch(() => {});
  return key;
}
// Xác thực giống seed.mjs: mặc định Windows auth, khai SEED_SQL_USER + SEED_SQL_PASSWORD thì dùng SQL login.
const sqlAuth = process.env.SEED_SQL_USER ? ['-U', process.env.SEED_SQL_USER, '-P', process.env.SEED_SQL_PASSWORD ?? '', '-C'] : ['-E'];
const sql = q => execFileSync('sqlcmd', ['-S', process.env.SEED_SQL_SERVER ?? '.\\SQLEXPRESS', '-d', process.env.SEED_DB ?? 'TriAssess', ...sqlAuth, '-b', '-I', '-Q', q]);
const sleep = ms => new Promise(r => setTimeout(r, ms));
async function waitFor(what, fn, max = 8 * 60 * 1000) {
  for (const t0 = Date.now(); ; await sleep(5000)) {
    const v = await fn();
    if (v) return v;
    if (Date.now() - t0 > max) throw new Error(`hết giờ chờ: ${what}`);
  }
}
const day = n => new Date(Date.now() + n * 864e5);
const iso = d => d.toISOString().replace(/\.\d+Z$/, 'Z');

token = (await call('POST', '/auth/login', { email: 'pm@fpt.edu.vn', password: PASSWORD })).accessToken;
const term = list(await call('GET', '/terms')).find(t => t.code === 'FA26');
const rounds = list(await call('GET', `/terms/${term.id}/rounds`));
const frameworks = list(await call('GET', '/frameworks?pageSize=100'));
const published = type => frameworks.find(f => f.milestoneType === type && f.status === 'Published');

// Khung Council 1.2 chưa được seed vì GVHD chưa chốt ma trận điểm — đây là bộ MẪU chỉ để test local.
async function defenseFramework() {
  const found = published('DefenseCommittee');
  if (found) return found;
  const f = frameworks.find(x => x.milestoneType === 'DefenseCommittee' && x.status === 'Draft')
    ?? await call('POST', '/frameworks', { code: 'SE-DEFENSE-1.2', milestoneType: 'DefenseCommittee', name: 'Council 1.2 - Defense (mẫu seed, chưa chốt)', sourceDocument: 'Dữ liệu mẫu để test local', passScoreThreshold: 5 });
  await call('PUT', `/frameworks/${f.id}/score-components`, {
    components: [['PRODUCT', 'Sản phẩm và demo', 40, 'Team'], ['DOCUMENT', 'Tài liệu', 30, 'Team'], ['PRESENT', 'Trình bày và trả lời', 30, 'Individual']]
      .map(([code, name, weightPercent, scoreScope]) => ({ code, name, maxScore: 10, weightPercent, scoreScope })),
  });
  await call('POST', `/frameworks/${f.id}/publish`);
  return f;
}

async function ensure(milestoneType, sequence, name, extra) {
  const found = rounds.find(r => r.milestoneType === milestoneType);
  if (found) return found;
  const r = await call('POST', `/terms/${term.id}/rounds`, { milestoneType, sequence, name, ...(await extra()) });
  console.log(' thêm mốc', sequence, name);
  return r;
}
await ensure('ScopeReview', 1, 'Review 1 - Scope', async () => ({ frameworkId: published('ScopeReview').id }));
await ensure('DesignReview', 2, 'Review 2 - Design', async () => ({ frameworkId: published('DesignReview').id }));
const c11 = await ensure('EligibilityCommittee', 3, 'Council 1.1 - Eligibility Committee', async () => ({ frameworkId: published('EligibilityCommittee').id }));
await ensure('DefenseCommittee', 4, 'Council 1.2 - Defense Committee', async () => ({ frameworkId: (await defenseFramework()).id }));
await ensure('SecondDefense', 5, 'Council 2 - Second Defense', async () => ({ sourceRoundId: c11.id }));

// ---- đưa mốc đi tới ----
const lecturers = [];
for (let i = 1; i <= 8; i++) lecturers.push(await login(`gv0${i}`));
const teams = [];
for (const [code, leader] of [['FA26SE101', 'sv101'], ['FA26SE102', 'sv201'], ['FA26SE103', 'sv301'], ['FA26SE104', 'sv401']]) {
  const t = list(await call('GET', `/terms/${term.id}/teams?pageSize=100`)).find(x => x.projectCode === code);
  teams.push({ code, id: t.id, leader: await login(leader) });
}
const roundNow = async id => list(await call('GET', `/terms/${term.id}/rounds`)).find(r => r.id === id);
const move = async (id, to) => { if ((await roundNow(id)).status === to) return; console.log('  →', to); await call('POST', `/rounds/${id}/transitions`, { to }); };

async function openRegistration(id, firstDay) {
  if ((await roundNow(id)).status !== 'Draft') return;
  await call('PATCH', `/rounds/${id}`, { slotRegistrationDeadline: iso(day(5)), requiredTeamSlots: 3, finalizeCutoffHours: 0 });
  if (!(await call('GET', `/rounds/${id}/time-slots`)).length)
    await call('POST', `/rounds/${id}/time-slots`, { reviewDates: [0, 1, 2].map(n => day(firstDay + n).toISOString().slice(0, 10)) });
  await move(id, 'SlotRegistration');
}

async function finishReview(round, firstDay) {
  const R = round.id;
  console.log(`== ${round.name}`);
  await openRegistration(R, firstDay);
  const status = async () => (await roundNow(R)).status;

  if (await status() === 'SlotRegistration') {
    const slotIds = (await call('GET', `/rounds/${R}/time-slots`)).map(x => x.id);
    for (const l of lecturers) await call('PUT', `/rounds/${R}/my-availability`, { timeSlotIds: slotIds }, l);
    for (const [i, t] of teams.entries()) await call('PUT', `/rounds/${R}/teams/${t.id}/availability`, { timeSlotIds: [0, 1, 2].map(j => slotIds[(i * 3 + j) % slotIds.length]) }, t.leader);
    await move(R, 'Scheduling');
  }
  if (await status() === 'Scheduling') {
    for (const [url, required] of [[`/rounds/${R}/schedule-runs`, true], [`/rounds/${R}/room-assignment-runs`, false]]) {
      const run = await call('POST', url, {});
      const done = await waitFor(url, async () => { const r = await call('GET', `/schedule-runs/${run.id}`); return r.status !== 'Running' && r; });
      if (done.status === 'Succeeded') await call('POST', `/schedule-runs/${run.id}/apply`);
      else if (required) throw new Error(`xếp lịch ${done.status}: ${done.log}`);
    }
    await call('POST', `/rounds/${R}/schedule/publish`);
    await move(R, 'Submission');
  }

  const submission = t => call('GET', `/rounds/${R}/teams/${t.id}/submission`, undefined, t.leader);
  if (await status() === 'Submission') {
    for (const t of teams) {
      const sub = await submission(t);
      if (sub.status === 'Draft') {
        const form = new FormData();
        form.append('artifactTypeCode', 'Slide');
        form.append('externalUrl', 'https://youtu.be/seed-demo');
        await call('POST', `/rounds/${R}/teams/${t.id}/submission/artifacts`, undefined, t.leader, form);
        await call('POST', `/submissions/${sub.id}/finalize`, undefined, t.leader);
      }
      // API không có đường dời LockAt về quá khứ — ghi SQL rồi chờ job niêm phong (chu kỳ 5 phút).
      if (sub.status !== 'Sealed') sql(`UPDATE Submissions SET LockAt = DATEADD(minute,-5,SYSUTCDATETIME()) WHERE Id = ${sub.id}`);
    }
    console.log('  chờ job niêm phong…');
    await waitFor('niêm phong', async () => { for (const t of teams) if ((await submission(t)).status !== 'Sealed') return false; return true; });
    await move(R, 'Reviewing');
  }
  if (await status() === 'Reviewing') {
    const councils = await call('GET', `/rounds/${R}/councils`);
    for (const council of councils) {
      const members = council.members.map(m => `gv0${m.fullName.match(/(\d+)$/)[1]}`);
      for (const session of council.slots.flatMap(sl => sl.sessions)) await runSession(R, session, teams.find(t => t.id === session.teamId), members);
    }
    await move(R, 'Closed');
  }
}

const value = c => c.valueType === 'YesNo' ? { yesNo: true } : c.valueType === 'Number' ? { number: c.comparator === 'Lte' ? 0 : Math.max((c.threshold ?? 0) * 1.2, 1) } : { level: 'Pass' };
const rows = claims => claims.map(c => ({ claimDefinitionId: c.claimDefinitionId, studentId: c.studentId, unavailable: false, note: 'seed', ...value(c) }));

async function runSession(R, session, team, members) {
  const { id: sid, status: state } = session;
  const [first] = members;
  if (state === 'Completed' || state === 'Cancelled') return;
  const students = (await call('GET', `/teams/${team.id}`, undefined, team.leader)).members.map(m => m.studentId ?? m.id);
  const supervisor = { FA26SE101: 'gv01', FA26SE102: 'gv05', FA26SE103: 'gv06', FA26SE104: 'gv07' }[team.code];
  const internal = await call('GET', `/rounds/${R}/teams/${team.id}/internal-judgments`, undefined, supervisor);
  if (internal.claims.length) {
    // GVHD không ghi được sau niêm phong (423). Mốc seed đã niêm phong nên mở khoá tạm bằng SQL rồi trả lại.
    const where = `WHERE RoundId = ${R} AND TeamId = ${team.id}`;
    sql(`UPDATE Submissions SET Status = 'Draft' ${where}`);
    try { await call('PUT', `/rounds/${R}/teams/${team.id}/internal-judgments`, { claims: rows(internal.claims) }, supervisor); }
    finally { sql(`UPDATE Submissions SET Status = 'Sealed' ${where}`); }
  }
  if (state === 'Scheduled') await call('POST', `/review-sessions/${sid}/open`, undefined, first);
  await call('PUT', `/review-sessions/${sid}/attendance`, { rows: students.map(id => ({ studentId: id, isPresent: true, absenceReason: null })) }, first);
  const external = await call('GET', `/review-sessions/${sid}/external-judgments`, undefined, first);
  await call('PUT', `/review-sessions/${sid}/external-judgments`, { claims: rows(external.claims) }, first).catch(e => console.log('  (bỏ qua external)', e.message.slice(0, 150)));
  await call('POST', `/review-sessions/${sid}/lock-judgments`, undefined, first).catch(e => { if (e.status !== 409 && e.status !== 423) throw e; });
  const started = Date.now();
  await waitFor('ma trận chốt hết', async () => {
    const matrix = await call('GET', `/review-sessions/${sid}/triangulation-matrix`, undefined, first);
    for (const r of matrix.rows.filter(r => r.result?.status === 'Conflict')) {
      const cell = r.cells.find(c => c.status === 'Recorded');
      await call('POST', `/claim-results/${r.result.id}/resolve`, { rowVersion: r.result.rowVersion, ...(r.valueType === 'YesNo' ? { yesNo: cell.yesNo } : r.valueType === 'Number' ? { number: cell.number } : { level: cell.level }), note: 'Hội đồng chốt (seed).' }, first);
    }
    // Pending còn lại sau 30 giây là nguồn không bao giờ có (vd. AI chưa cấu hình) — không chờ nữa.
    return matrix.rows.every(r => r.result?.status !== 'Conflict' && (r.result?.status !== 'Pending' || Date.now() - started > 30000));
  });
  let decision = await call('GET', `/review-sessions/${sid}/decision`, undefined, first).catch(() => null);
  decision ??= await call('POST', `/review-sessions/${sid}/decision`, {}, first);
  const D = decision.id;
  if (decision.status === 'Draft') {
    await call('PATCH', `/decisions/${D}`, { outcomeNote: 'Đã review, nhóm tiếp tục mốc sau.' }, first);
    await call('POST', `/decisions/${D}/submit-for-approval`, undefined, first);
  }
  if (decision.status !== 'Published') {
    if (decision.status !== 'Approved') for (const m of members) await call('POST', `/decisions/${D}/approve`, undefined, m);
    await call('POST', `/decisions/${D}/publish`, undefined, first);
  }
  await call('POST', `/review-sessions/${sid}/close`, undefined, first);
  console.log('  phiên', sid, team.code, 'xong');
}

const all = list(await call('GET', `/terms/${term.id}/rounds`));
const of = type => all.find(r => r.milestoneType === type);
await finishReview(of('ScopeReview'), 14);
await finishReview(of('DesignReview'), 21);
// Nhóm FA26SE104 trượt TC1, TC3 ở Council 1.1 → "Bảo vệ lại", để màn chuyển Council 2 có dữ liệu.
// Use case, workflow, đóng góp, OGA — các nhận định Derived của Council 1.1 đọc từ đây.
// Sổ use case, đóng góp bị khoá sau niêm phong (423) — mở khoá tạm bằng SQL rồi trả lại.
async function registration(R, team, supervisor) {
  const where = `WHERE RoundId = ${R} AND TeamId = ${team.id}`;
  sql(`UPDATE Submissions SET Status = 'Draft' ${where}`);
  try { return await fill(); } finally { sql(`UPDATE Submissions SET Status = 'Sealed' ${where}`); }

  async function fill() {
  const students = (await call('GET', `/teams/${team.id}`, undefined, team.leader)).members.map(m => m.studentId ?? m.id);
  let workflows = (await call('GET', `/teams/${team.id}/demo-workflows`, undefined, team.leader)).workflows;
  let useCases = list(await call('GET', `/teams/${team.id}/use-cases`, undefined, team.leader));
  const pdf = () => new Blob(['%PDF-1.4\nseed\n%%EOF'], { type: 'application/pdf' });
  const versions = list(await call('GET', `/teams/${team.id}/registration-versions`, undefined, team.leader));
  const FEATURES = [['FR-01', 'Nop minh chung', 'Student'], ['FR-02', 'Cham diem', 'Lecturer'], ['FR-03', 'Xep lich', 'Admin']];
  if (versions.length === 1) {
    await call('POST', `/teams/${team.id}/registration-versions`, undefined, team.leader);
    const v2 = list(await call('GET', `/teams/${team.id}/registration-versions`, undefined, team.leader)).find(v => v.status === 'Draft');
    await call('PATCH', `/registration-versions/${v2.id}`, { features: FEATURES.map(([code, title, actorName]) => ({ code, title, actorName, priority: 'Must', isOutOfScope: false })), changes: [{ changeType: 'Modified', description: 'Thu hep FR-01', reference: 'Review 1' }] }, team.leader);
    const form = new FormData();
    form.append('file', pdf(), 'p2.pdf');
    await call('POST', `/registration-versions/${v2.id}/submit`, undefined, team.leader, form);
    await call('POST', `/registration-versions/${v2.id}/approve`, undefined, supervisor);
    await call('POST', `/registration-versions/${v2.id}/baseline`, undefined, supervisor);
  }
  if (!useCases.length) {
    for (let i = 1; i <= 5; i++) await call('POST', `/teams/${team.id}/use-cases`, { code: `UC-0${i}`, name: `Use case ${i}`, registeredInReport3: true, transactionCount: 3, teamStatus: 'InProgress' }, team.leader);
    await call('POST', `/teams/${team.id}/use-cases/confirm`, { useCaseIds: [] }, supervisor);
    useCases = list(await call('GET', `/teams/${team.id}/use-cases`, undefined, team.leader));
  }
  if (!workflows.length) {
    for (let i = 1; i <= 4; i++) await call('POST', `/teams/${team.id}/demo-workflows`, { code: `WF0${i}`, title: `Workflow ${i}`, actors: 'Student', preconditions: 'Co tai khoan', expectedResult: 'Thanh cong', hasExceptionBranch: i === 1, durationMinutes: 8, presenterStudentId: students[i % students.length], sortOrder: i, useCaseIds: [useCases[i - 1].id, useCases[i].id] }, team.leader);
    await call('POST', `/teams/${team.id}/demo-workflows/freeze`, undefined, supervisor);
    workflows = (await call('GET', `/teams/${team.id}/demo-workflows`, undefined, team.leader)).workflows;
  }
    await call('PUT', `/rounds/${R}/teams/${team.id}/contributions`, { rows: students.map((id, i) => ({ studentId: id, roleTitle: i === 0 ? 'Team Leader' : 'Developer', developmentWork: `Module ${i + 1}`, documentationWork: `Report ${i + 1}`, ownedPaths: `src/m${i + 1}/**`, manHours: 100, sharePercent: i === 0 ? 100 - Math.floor(100 / students.length) * (students.length - 1) : Math.floor(100 / students.length), note: null })) }, team.leader);
    await call('POST', `/rounds/${R}/teams/${team.id}/contributions/confirm`, undefined, supervisor);
    await call('PUT', `/teams/${team.id}/oga-scores`, { scores: students.flatMap(id => [1, 2, 3, 4, 5, 6].map(n => ({ studentId: id, reportNo: n, score: 8 }))) }, supervisor).catch(e => { if (e.status !== 423) throw e; });  // buổi đã mở thì OGA khoá
  return { workflows, useCases };
  }
}

async function retakeDefense(round, team) {
  const R = round.id;
  const councils = await call('GET', `/rounds/${R}/councils`);
  const council = councils.find(c => c.slots.some(sl => sl.sessions.some(x => x.teamId === team.id)));
  const session = council.slots.flatMap(sl => sl.sessions).find(x => x.teamId === team.id);
  if (session.status === 'Completed') return;
  console.log('== Council 1.1: FA26SE104 → Bảo vệ lại');
  // API trả Chair trước, nên người đầu luôn điều khiển được phiên, kể cả ở database seed theo thành phần cũ.
  const members = council.members.map(m => `gv0${m.fullName.match(/(\d+)$/)[1]}`);
  const [first] = members;
  const sid = session.id, supervisor = 'gv07';
  const FAIL = ['TC1', 'TC3'];
  const judge = claims => rows(claims).map((row, i) => FAIL.includes(claims[i].claimCode ?? claims[i].code) ? { ...row, level: 'Fail' } : row);
  const submission = () => call('GET', `/rounds/${R}/teams/${team.id}/submission`, undefined, team.leader);
  const sub = await submission();
  if (sub.status !== 'Sealed') {
    const internal = await call('GET', `/rounds/${R}/teams/${team.id}/internal-judgments`, undefined, supervisor);
    await call('PUT', `/rounds/${R}/teams/${team.id}/internal-judgments`, { claims: judge(internal.claims) }, supervisor);
    if (sub.status === 'Draft') {
      for (const tag of ['Report5', 'Report6', 'TestReport', 'SourcePackage', 'DemoVideo', 'Slide']) {
        const form = new FormData();
        form.append('artifactTypeCode', tag);
        if (tag === 'DemoVideo' || tag === 'Slide') form.append('externalUrl', 'https://youtu.be/seed-demo');
        else if (tag === 'SourcePackage') form.append('file', new Blob([Buffer.from([0x50, 0x4b, 0x03, 0x04, ...new Array(20).fill(0)])]), 'src.zip');
        else form.append('file', new Blob(['%PDF-1.4\nseed\n%%EOF'], { type: 'application/pdf' }), `${tag}.pdf`);
        await call('POST', `/rounds/${R}/teams/${team.id}/submission/artifacts`, undefined, team.leader, form);
      }
      await call('POST', `/submissions/${sub.id}/finalize`, undefined, team.leader);
    }
    sql(`UPDATE Submissions SET LockAt = DATEADD(minute,-5,SYSUTCDATETIME()) WHERE Id = ${sub.id}`);
    console.log('  chờ job niêm phong…');
    await waitFor('niêm phong', async () => (await submission()).status === 'Sealed');
  }
  const { workflows, useCases } = await registration(R, team, supervisor);
  const students = (await call('GET', `/teams/${team.id}`, undefined, team.leader)).members.map(m => m.studentId ?? m.id);
  if (session.status === 'Scheduled') await call('POST', `/review-sessions/${sid}/open`, undefined, first);
  await call('PUT', `/review-sessions/${sid}/attendance`, { rows: students.map(id => ({ studentId: id, isPresent: true, absenceReason: null })) }, first);
  await call('PUT', `/review-sessions/${sid}/demo-results`, {
    demoBuildSha: '7fd1a60b01f91b314f59955a4e4d4e80d8edf11d',
    workflows: workflows.map(w => ({ workflowId: w.id, demoResult: 'Passed', demoNote: 'ok' })),
    useCases: useCases.slice(0, 4).map(u => ({ useCaseId: u.id, demoResult: 'Passed', demoTransactionsVerified: true })),
  }, first).catch(e => { if (e.status !== 423 && e.status !== 409) throw e; console.log('  (demo đã khoá)'); });
  const external = await call('GET', `/review-sessions/${sid}/external-judgments`, undefined, first);
  await call('PUT', `/review-sessions/${sid}/external-judgments`, { claims: judge(external.claims) }, members.at(-1));
  await call('POST', `/review-sessions/${sid}/lock-judgments`, undefined, first).catch(e => { if (e.status !== 409 && e.status !== 423) throw e; });
  await waitFor('ma trận chốt hết', async () => {
    const matrix = await call('GET', `/review-sessions/${sid}/triangulation-matrix`, undefined, first);
    // Pending = mọi nguồn của nhận định đều không có (nhóm này không khai use case, đóng góp) — hội đồng chốt tay.
    for (const r of matrix.rows.filter(r => r.result?.status === 'Conflict')) {
      const value = r.valueType === 'Level' ? { level: FAIL.includes(r.claimCode) ? 'Fail' : 'Pass' }
        : (c => r.valueType === 'YesNo' ? { yesNo: c?.yesNo ?? true } : { number: c?.number ?? rows([r])[0].number ?? 1 })(r.cells.find(c => c.status === 'Recorded'));
      await call('POST', `/claim-results/${r.result.id}/resolve`, { rowVersion: r.result.rowVersion, ...value, note: 'Hội đồng chốt (seed).' }, first);
    }
    return matrix.rows.every(r => !['Pending', 'Conflict'].includes(r.result?.status));
  });
  let decision = await call('GET', `/review-sessions/${sid}/decision`, undefined, first).catch(() => null);
  decision ??= await call('POST', `/review-sessions/${sid}/decision`, {}, first);
  const D = decision.id;
  if (decision.status === 'Draft') {
    await call('PATCH', `/decisions/${D}`, {
      finalOutcome: 'RetakeDefense2', outcomeNote: 'Chưa đạt TC1, TC3 — bảo vệ lại ở Council 2.',
      studentOutcomes: students.map(id => ({ studentId: id, finalOutcome: 'RetakeDefense2', outcomeNote: 'Theo kết luận của nhóm' })),
    }, first);
    await call('POST', `/decisions/${D}/submit-for-approval`, undefined, first);
  }
  if (decision.status !== 'Published') {
    if (decision.status !== 'Approved') for (const m of members) await call('POST', `/decisions/${D}/approve`, undefined, m);
    await call('POST', `/decisions/${D}/publish`, undefined, first);
  }
  await call('POST', `/review-sessions/${sid}/close`, undefined, first);
}
await retakeDefense(of('EligibilityCommittee'), teams[3]);

console.log('== Council 1.2, Council 2: mở đăng ký slot');
await openRegistration(of('DefenseCommittee').id, 35);
await openRegistration(of('SecondDefense').id, 49);
console.log('XONG chuỗi mốc FA26.');
