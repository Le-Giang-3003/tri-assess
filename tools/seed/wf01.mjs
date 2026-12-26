#!/usr/bin/env node
// WF-01 "Nộp và niêm phong bộ minh chứng của nhóm" chạy TRỌN VẸN, có commit thật.
//
// Vì sao cần script riêng: seed.mjs dừng ở chỗ "cấu hình repository GitHub" (README, mục "Chưa
// có"), nên mọi bộ đã niêm phong trên máy dev đều có CommitSha = NULL — tức bước 5 của WF-01
// chưa bao giờ chạy và hậu điều kiện của workflow chưa bao giờ đạt.
//
// ⚠ SCRIPT NÀY CHỈ DÙNG Ở MÁY DEV. Nó MỞ NIÊM PHONG một bộ đã Sealed bằng SQL, việc mà BR-19 cấm
//   ("bộ đã Sealed không bao giờ đổi"). Lý do chấp nhận được ở đây: Council 1.2 là mốc sạch duy
//   nhất để diễn lại WF-01, nhưng chuỗi mốc không cho mở nó khi Council 1.1 còn mở
//   (roundChain.previousClosed), mà đóng Council 1.1 thì mất trạng thái phiên đang diễn ra dùng
//   cho WF-02. Trên dữ liệu thật thì KHÔNG BAO GIỜ làm thế — niêm phong một bộ mới.
//
// Chạy:  node tools/seed/wf01.mjs [owner/repo]
//        SEED_API=https://localhost:7209/api/v1 NODE_TLS_REJECT_UNAUTHORIZED=0 node tools/seed/wf01.mjs
// Thiếu tham số repo thì lấy từ `git remote get-url origin`.
//
// ĐIỀU KIỆN: GitHub:AccessToken trong appsettings.Development.json. Không có token thì GitHub chỉ
// cho 60 request/giờ TÍNH THEO IP của cả máy, và lời gọi của backend sẽ trượt vào đúng hạn mức đó.
import { execFileSync } from 'node:child_process';
import fs from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';

const HERE = path.dirname(fileURLToPath(import.meta.url));
const ROOT = path.resolve(HERE, '../..');
const SETTINGS = path.resolve(ROOT, 'backend/src/TriAssess.Api/appsettings.Development.json');
const API = process.env.SEED_API ?? 'http://localhost:5086/api/v1';
const settings = fs.readFileSync(SETTINGS, 'utf8');
const PASSWORD = process.env.SEED_PASSWORD ?? settings.match(/"FirstAdminPassword":\s*"([^"]+)"/)?.[1];

const TEAM_CODE = process.env.WF01_TEAM ?? 'FA26SE103';
const MILESTONE = process.env.WF01_MILESTONE ?? 'EligibilityCommittee';   // Council 1.1
const LEADER = { FA26SE101: 'sv101', FA26SE102: 'sv201', FA26SE103: 'sv301', FA26SE104: 'sv401' };
const SUPERVISOR = { FA26SE101: 'gv01', FA26SE102: 'gv05', FA26SE103: 'gv06', FA26SE104: 'gv07' };

const repoArg = process.argv[2]
  ?? execFileSync('git', ['remote', 'get-url', 'origin'], { cwd: ROOT })
      .toString().trim().replace(/^.*github\.com[/:]/, '').replace(/\.git$/, '');

// ── hạ tầng gọi API, cùng quy ước với rounds.mjs ─────────────────────────────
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
  if (r.status === 429) { await sleep(((json?.retryAfterSeconds ?? 60) + 1) * 1000); return call(method, url, body, who, form); }
  if (!r.ok) throw Object.assign(new Error(`${method} ${url} (${who ?? 'pm'}) → ${r.status} ${json?.code ?? ''} ${json?.detail ?? ''}`), { status: r.status, code: json?.code });
  return json?.data;
}
const list = d => (Array.isArray(d) ? d : d.items);
const sleep = ms => new Promise(r => setTimeout(r, ms));
async function login(key) {
  if (tokens[key]) return key;
  tokens[key] = (await call('POST', '/auth/login', { email: `${key}@fpt.edu.vn`, password: PASSWORD })).accessToken;
  const notice = await call('GET', '/privacy-notice/current', undefined, key);
  await call('POST', '/privacy-notice/acknowledge', { version: notice.version ?? notice.id, researchConsent: true }, key).catch(() => {});
  return key;
}
const sqlAuth = process.env.SEED_SQL_USER ? ['-U', process.env.SEED_SQL_USER, '-P', process.env.SEED_SQL_PASSWORD ?? '', '-C'] : ['-E'];
const sql = q => execFileSync('sqlcmd', ['-S', process.env.SEED_SQL_SERVER ?? '.\\SQLEXPRESS', '-d', process.env.SEED_DB ?? 'TriAssess_Dev', ...sqlAuth, '-b', '-I', '-Q', q]);
async function waitFor(what, fn, max = 10 * 60 * 1000) {
  for (const t0 = Date.now(); ; await sleep(5000)) {
    const v = await fn();
    if (v) return v;
    if (Date.now() - t0 > max) throw new Error(`hết giờ chờ: ${what}`);
    process.stdout.write('.');
  }
}
const step = (n, s) => console.log(`\n[${n}] ${s}`);

// Tài liệu .md có NỘI DUNG THẬT, không phải file rỗng: từ 2026-12-12 prompt của AI mang nội dung
// tài liệu, nên file giả làm bốn kiểm ai.* không có căn cứ và WF-02 diễn ra toàn dấu "—".
const DOC = {
  Report3: '# Report 3 - Software Requirement Specification\n\nTriAssess manages capstone assessment for a software engineering programme.\n\n## Functional requirements\n\n- FR-01 Upload tagged evidence before the lock time.\n- FR-02 Seal the submission and capture the head commit.\n- FR-03 Record council judgments on every claim.\n\n## Use cases\n\n- UC-01 Submit evidence\n- UC-02 Score a council session\n- UC-03 Publish a milestone decision\n',
  Report4: '# Report 4 - Software Design Description\n\n## Layers\n\nApi depends on Application; Infrastructure depends on Application; both depend on Domain.\n\n## Key classes\n\n- SubmissionSealer captures the commit SHA at LockAt.\n- TriangulationAlgorithm combines the internal, external and industry pillars.\n- AssignmentGuard enforces the second authorization layer.\n',
  Report5: '# Report 5 - Software Testing Documentation\n\n## Summary\n\n1595 automated tests, 0 failed: 1245 unit and 350 integration.\n\n## Covered scenarios\n\n- Sealing job including a restart, proven idempotent.\n- Blind-then-reveal enforced at the query layer, not hidden in the UI.\n- Allow and deny cases for every role.\n',
  Report6: '# Report 6 - Installation Guide\n\n1. Restore the database from the migrations.\n2. Copy appsettings.Example.json to appsettings.Development.json and fill it in.\n3. Run the API, then the frontend.\n',
};

// ── bắt đầu ──────────────────────────────────────────────────────────────────
if (!/^[\w.-]+\/[\w.-]+$/.test(repoArg)) throw new Error(`repository phải có dạng owner/name, nhận được: ${repoArg}`);
if (!/"AccessToken"\s*:\s*"[^"]+"/.test(settings.split('"GitHub"')[1]?.slice(0, 400) ?? ''))
  console.log('⚠  GitHub:AccessToken chưa khai — bước chụp commit nhiều khả năng trả NULL. Xem phần cuối.\n');
console.log('repository dùng cho demo:', repoArg);

token = (await call('POST', '/auth/login', { email: 'pm@fpt.edu.vn', password: PASSWORD })).accessToken;
const term = list(await call('GET', '/terms')).find(t => t.code === 'FA26');
const round = list(await call('GET', `/terms/${term.id}/rounds`)).find(r => r.milestoneType === MILESTONE);
if (!round) throw new Error(`không thấy mốc ${MILESTONE}`);
const R = round.id;
if (round.status !== 'Submission') throw new Error(`mốc ${round.name} đang ở ${round.status}, cần Submission để nhóm nộp được`);

const t = list(await call('GET', `/terms/${term.id}/teams?pageSize=100`)).find(x => x.projectCode === TEAM_CODE);
const team = { code: TEAM_CODE, id: t.id, leader: await login(LEADER[TEAM_CODE]) };
await login(SUPERVISOR[TEAM_CODE]);
console.log(`mốc: ${round.name} (id ${R}) · nhóm: ${TEAM_CODE} (id ${team.id})`);

const submission = () => call('GET', `/rounds/${R}/teams/${team.id}/submission`, undefined, team.leader);
const upload = async code => {
  const form = new FormData();
  form.append('artifactTypeCode', code);
  if (DOC[code]) form.append('file', new Blob([DOC[code]], { type: 'text/markdown' }), `${code}.md`);
  else form.append('externalUrl', `https://example.com/${code.toLowerCase()}`);
  return call('POST', `/rounds/${R}/teams/${team.id}/submission/artifacts`, undefined, team.leader, form);
};

// ── FR-EVD-07 · đăng ký repository. Đây là mắt xích đang thiếu ──────────────
step('0', 'FR-EVD-07 · đăng ký repository của nhóm (precondition của WF-01)');
const existing = await call('GET', `/teams/${team.id}/repository`, undefined, team.leader).catch(() => null);
if (existing?.owner) console.log(`  đã có: ${existing.fullName} @ ${existing.defaultBranch}`);
else {
  const reg = await call('POST', `/teams/${team.id}/repository`, { repository: repoArg }, team.leader);
  console.log(`  đăng ký xong: ${reg.fullName} @ ${reg.defaultBranch}`);
}

// ── mở niêm phong để diễn lại từ đầu ────────────────────────────────────────
step('reset', 'mở niêm phong bộ cũ bằng SQL — chỉ hợp lệ trên máy dev, xem cảnh báo đầu file');
let sub = await submission();
if (sub.status === 'Sealed') {
  sql(`UPDATE Submissions SET Status = 'Draft', SealedAt = NULL, CommitSha = NULL, FinalizedAt = NULL,`
    + ` FinalizedByStudentId = NULL, IsIncomplete = 0, IsAutoFinalized = 0,`
    + ` LockAt = DATEADD(day, 2, SYSUTCDATETIME()) WHERE Id = ${sub.id}`);
  console.log(`  submission ${sub.id} về Draft, LockAt dời tới 2 ngày nữa`);
} else console.log(`  submission ${sub.id} đang ở ${sub.status}, không cần reset`);

// ── Bước 1 · tải tài liệu có tag ────────────────────────────────────────────
step('1', 'FR-EVD-01 · leader tải tài liệu kèm tag — BR-17 version = max + 1 theo từng tag');
sub = await submission();
const before = new Map((sub.artifacts ?? []).map(a => [a.artifactTypeCode, a.version]));
for (const code of Object.keys(DOC)) {
  const a = await upload(code);
  const prev = before.get(code);
  console.log(`  ${code} → version ${a.version}${prev ? ` (bản trước ${prev}, BR-17)` : ''}`);
}

// ── Bước 2 · finalize ───────────────────────────────────────────────────────
step('2', 'FR-EVD-04 · finalize — tag còn thiếu chỉ CẢNH BÁO, không chặn (MSG-EVD-03)');
sub = await submission();
if (sub.status === 'Draft') await call('POST', `/submissions/${sub.id}/finalize`, undefined, team.leader);
sub = await submission();
console.log(`  trạng thái: ${sub.status} · đủ ${sub.requiredTags.length - sub.missingRequiredTags.length}/${sub.requiredTags.length} tag`
  + (sub.missingRequiredTags.length ? ` · CÒN THIẾU: ${sub.missingRequiredTags.join(', ')}` : ''));

// ── Bước 3 · unfinalize rồi nộp bổ sung ─────────────────────────────────────
step('3', 'FR-EVD-08 · unfinalize để nộp bổ sung trước LockAt, rồi finalize lại');
await call('POST', `/submissions/${sub.id}/unfinalize`, undefined, team.leader);
console.log('  về Draft, dấu thời gian finalize bị xoá và ghi audit');
await upload('Report6');
await call('POST', `/submissions/${sub.id}/finalize`, undefined, team.leader);
console.log('  finalize lại');

// ── Nhánh ngoại lệ · file sai định dạng ─────────────────────────────────────
step('ngoại lệ', 'NFR-07 · file sai định dạng bị từ chối (MSG-EVD-02)');
try {
  const form = new FormData();
  form.append('artifactTypeCode', 'Report3');
  form.append('file', new Blob(['MZ\x90\x00 giả làm exe'], { type: 'application/octet-stream' }), 'virus.exe');
  await call('POST', `/rounds/${R}/teams/${team.id}/submission/artifacts`, undefined, team.leader, form);
  console.log('  ⚠ KHÔNG bị từ chối — cần xem lại NFR-07');
} catch (e) { console.log('  bị từ chối đúng như mong đợi:', e.code ?? e.message.slice(0, 140)); }

// ── Bước 4, 5 · job niêm phong và chụp commit ───────────────────────────────
step('4+5', 'FR-EVD-05 · tới LockAt job tự chốt và chụp HEAD SHA của nhánh mặc định (BR-18)');
sql(`UPDATE Submissions SET LockAt = DATEADD(minute,-1,SYSUTCDATETIME()) WHERE Id = ${sub.id}`);
console.log('  LockAt đã về quá khứ; job chạy theo chu kỳ Sealing:IntervalMinutes (mặc định 5 phút)');
const sealed = await waitFor('niêm phong', async () => { const s = await submission(); return s.status === 'Sealed' && s; });
console.log(`\n  trạng thái: ${sealed.status} · commit: ${sealed.commitSha ?? '(NULL — xem phần cuối)'}`);

// ── Bước 6 · analytics snapshot ─────────────────────────────────────────────
step('6', 'FR-ANL-02 · snapshot tại commit đã niêm phong (job riêng, vài phút)');
const snap = await waitFor('snapshot', async () => {
  const s = await call('GET', `/submissions/${sealed.id}/analytics-snapshot`, undefined, SUPERVISOR[TEAM_CODE]).catch(() => null);
  return s?.status === 'Succeeded' ? s : false;
}).catch(() => null);
console.log(`\n  snapshot: ${snap ? `${snap.status} @ ${(snap.commitSha ?? '').slice(0, 7)}` : 'chưa có sau 10 phút'}`);

// ── Nhánh ngoại lệ · upload sau LockAt ──────────────────────────────────────
step('ngoại lệ', 'BR-18 · upload SAU LockAt bị từ chối (MSG-EVD-01)');
try { await upload('Report3'); console.log('  ⚠ KHÔNG bị từ chối — cần xem lại BR-18'); }
catch (e) { console.log('  bị từ chối đúng như mong đợi:', e.code ?? e.message.slice(0, 140)); }

// ── Kết ─────────────────────────────────────────────────────────────────────
const ok = Boolean(sealed.commitSha) && Boolean(snap);
console.log('\n── Hậu điều kiện WF-01 ────────────────────────────────');
console.log('submission   :', sealed.id);
console.log('trạng thái   :', sealed.status);
console.log('CommitSha    :', sealed.commitSha ?? 'NULL');
console.log('snapshot     :', snap?.status ?? 'chưa có');
console.log('kết luận     :', ok ? 'ĐẠT' : 'CHƯA ĐẠT');
if (!sealed.commitSha) {
  console.log('\nCommitSha vẫn NULL — ba nguyên nhân, theo thứ tự hay gặp:');
  console.log('  1. GitHub:AccessToken thiếu hoặc hết hạn → GitHub chặn vì quá 60 request/giờ theo IP.');
  console.log('  2. Repository riêng tư và token không có quyền đọc nó.');
  console.log('  3. GitHub lỗi đúng lúc niêm phong. Theo NFR-10 thì niêm phong KHÔNG bị chặn, nên đây là');
  console.log('     hành vi ĐÚNG; chạy lại script để niêm phong lại.');
  console.log('  Đọc log của API, dòng "Không lấy được HEAD của repository nhóm".');
}
