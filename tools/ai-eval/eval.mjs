#!/usr/bin/env node
// Đo độ đúng và độ ổn định của module AI trên dữ liệu seed. Xem tools/ai-eval/README.md.
// Gọi API như GVHD thật (không ghi DB); chỉ ĐỌC SQL để tìm id bộ minh chứng (như tools/seed).
import { execFileSync } from 'node:child_process';
import fs from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';

const HERE = path.dirname(fileURLToPath(import.meta.url));
const API = process.env.EVAL_API ?? 'http://localhost:5086/api/v1';
const SQL_SERVER = process.env.EVAL_SQL_SERVER ?? '.\\SQLEXPRESS';
const SQL_DB = process.env.EVAL_DB ?? 'TriAssess';
const RUNS = Number(process.env.EVAL_RUNS ?? 3);
const OUT = process.env.EVAL_OUT ?? path.join(HERE, 'out');
const cfg = fs.readFileSync(path.resolve(HERE, '../../backend/src/TriAssess.Api/appsettings.Development.json'), 'utf8');
const PASSWORD = process.env.SEED_PASSWORD ?? cfg.match(/"FirstAdminPassword":\s*"([^"]+)"/)?.[1];
if (!PASSWORD) throw new Error('Thiếu Seed:FirstAdminPassword (mật khẩu chung của tài khoản seed)');
const labels = JSON.parse(fs.readFileSync(path.join(HERE, 'labels.json'), 'utf8'));

const sleep = ms => new Promise(r => setTimeout(r, ms));
const sql = q => execFileSync('sqlcmd', ['-S', SQL_SERVER, '-d', SQL_DB, '-E', '-b', '-I', '-h', '-1', '-W', '-s', '|', '-Q', `SET NOCOUNT ON; ${q}`], { encoding: 'utf8' }).trim();

const tokens = {};
async function call(who, method, url, body) {
  const h = { Authorization: `Bearer ${tokens[who]}` };
  if (body !== undefined) h['Content-Type'] = 'application/json';
  const r = await fetch(API + url, { method, headers: h, body: body === undefined ? undefined : JSON.stringify(body) });
  const text = await r.text(); let json; try { json = JSON.parse(text); } catch { json = text; }
  return { status: r.status, data: json?.data, code: json?.code, json };
}
async function login(email) {
  const r = await fetch(API + '/auth/login', { method: 'POST', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify({ email, password: PASSWORD }) });
  if (r.status !== 200) throw new Error(`login ${email} → ${r.status}`);
  tokens[email] = (await r.json()).data.accessToken;
  const n = await call(email, 'GET', '/privacy-notice/current');
  if (n.status === 200) await call(email, 'POST', '/privacy-notice/acknowledge', { version: n.data.version ?? n.data.id, researchConsent: true });
}

// Bộ minh chứng ĐÃ niêm phong mới nhất của từng nhóm, tìm theo mã nhóm.
const rows = sql(`SELECT t.ProjectCode, t.Id, s.Id, s.RoundId, s.Status FROM Submissions s JOIN Teams t ON t.Id=s.TeamId ORDER BY s.Id`)
  .split(/\r?\n/).filter(Boolean).map(l => l.split('|')).map(([code, teamId, id, roundId, status]) => ({ code, teamId: +teamId, id: +id, roundId: +roundId, status }));
const subOf = code => rows.filter(r => r.code === code).at(-1);

// ---- chạy ----
const raw = { startedAt: new Date().toISOString(), api: API, runsPerTeam: RUNS, controls: {}, teams: {} };

for (const [code, c] of Object.entries(labels.controls ?? {})) {
  const s = subOf(code);
  if (!s) { raw.controls[code] = { error: 'không tìm thấy bộ minh chứng' }; continue; }
  await login(c.supervisor);
  const r = await call(c.supervisor, 'POST', `/submissions/${s.id}/ai-runs`, {});
  raw.controls[code] = { status: r.status, code: r.code, ok: r.status === c.expect.http && r.code === c.expect.code };
}

async function oneRun(who, s) {
  const t = await call(who, 'POST', `/submissions/${s.id}/ai-runs`, { forceRerun: true });
  if (t.status !== 202) return { error: `trigger ${t.status} ${t.code ?? ''}` };
  let run = t.data;
  for (const t0 = Date.now(); !['Succeeded', 'Failed'].includes(run.status); ) {
    if (Date.now() - t0 > 6 * 60 * 1000) return { error: `hết giờ chờ run ${run.id} (${run.status})` };
    await sleep(3000);
    run = (await call(who, 'GET', `/ai-runs/${run.id}`)).data;
  }
  const results = run.status === 'Succeeded' ? (await call(who, 'GET', `/ai-runs/${run.id}/claim-results`)).data : [];
  const findings = run.status === 'Succeeded' ? (await call(who, 'GET', `/ai-runs/${run.id}/findings`)).data : [];
  return { run, results, findings };
}

for (const [code, t] of Object.entries(labels.teams)) {
  const s = subOf(code);
  if (!s || s.status !== 'Sealed') { raw.teams[code] = { error: `chưa có bộ Sealed (${s?.status ?? 'không thấy'})` }; continue; }
  await login(t.supervisor);
  // Vũ trụ "thứ AI được phép trích dẫn" — để kiểm xem minh chứng AI trả về có thật không.
  const sub = (await call(t.supervisor, 'GET', `/rounds/${s.roundId}/teams/${s.teamId}/submission`)).data;
  const ucs = (await call(t.supervisor, 'GET', `/teams/${s.teamId}/use-cases`)).data;
  const known = [...(sub.artifacts ?? []).flatMap(a => [a.artifactTypeCode, a.fileName, a.fileName?.replace(/\.[^.]+$/, '')]),
    ...(Array.isArray(ucs) ? ucs : ucs?.items ?? []).map(u => u.code)].filter(x => x && x.length >= 3).map(x => x.toLowerCase());
  raw.teams[code] = { submissionId: s.id, known: known.length, runs: [] };
  for (let i = 1; i <= RUNS; i++) {
    process.stdout.write(`${code} lần ${i}/${RUNS} ... `);
    const r = await oneRun(t.supervisor, s);
    raw.teams[code].runs.push(r);
    console.log(r.error ?? r.run.status);
  }
  raw.teams[code].knownTokens = known;
}

// ---- chấm ----
const outcome = r => {
  const v = r.level ?? r.yesNo ?? r.number;
  if (v === null || v === undefined) return 'abstain';
  return r.level ? (r.level === 'Pass' ? 'positive' : 'negative') : typeof r.yesNo === 'boolean' ? (r.yesNo ? 'positive' : 'negative') : (r.number > 0 ? 'positive' : 'negative');
};
const sig = r => (r ? JSON.stringify([r.level ?? null, r.yesNo ?? null, r.number ?? null]) : 'omitted');
const verifiable = (e, known) => known.some(k => e.toLowerCase().includes(k));

const perClaim = {}; const failed = []; const evid = { total: 0, ok: 0 }; const tok = { prompt: 0, completion: 0, cost: 0, runs: 0 };
const bump = (code, k) => { (perClaim[code] ??= { n: 0, abstain: 0, positive: 0, negative: 0, omitted: 0, hit: 0, bad: 0, exactN: 0, stable: 0, groups: 0 })[k]++; };
for (const [team, t] of Object.entries(raw.teams)) {
  if (t.error) continue;
  const bySig = {};
  for (const r of t.runs) {
    if (r.error) { failed.push(`${team}: ${r.error}`); continue; }
    tok.runs++; tok.prompt += r.run.promptTokens ?? 0; tok.completion += r.run.completionTokens ?? 0; tok.cost += r.run.estimatedCostUsd ?? 0;
    if (r.run.status === 'Failed') { failed.push(`${team}: ${(r.run.error ?? '').slice(0, 160)}`); continue; }
    for (const claim of Object.keys(labels.teams[team].checks)) {
      const x = r.results.find(q => q.claimCode === claim); const lab = labels.teams[team].checks[claim];
      bump(claim, 'n'); (bySig[claim] ??= []).push(sig(x));
      if (!x) { bump(claim, 'omitted'); if (lab.kind === 'exact') bump(claim, 'exactN'); continue; }
      const o = outcome(x); bump(claim, o);
      if (lab.kind === 'exact') { bump(claim, 'exactN'); bump(claim, (lab.number !== undefined ? x.number === lab.number : x.yesNo === lab.yesNo) ? 'hit' : 'bad'); }
      else if (lab.kind === 'positive' || lab.kind === 'negative') { bump(claim, 'exactN'); bump(claim, o === lab.kind ? 'hit' : 'bad'); } // chỉ chấm HƯỚNG (số > 0 hay = 0), vì ý nghĩa của con số B1 do model quyết
      else if (o === 'positive') bump(claim, 'bad'); // kết luận dương tính khi không có căn cứ
    }
    for (const e of [...r.results, ...r.findings].flatMap(q => q.evidenceLocations ?? [])) { evid.total++; if (verifiable(e, t.knownTokens)) evid.ok++; }
  }
  for (const [claim, sigs] of Object.entries(bySig)) if (sigs.length > 1) { bump(claim, 'groups'); if (new Set(sigs).size === 1) bump(claim, 'stable'); }
}

const pct = (a, b) => (b ? `${Math.round((100 * a) / b)}% (${a}/${b})` : 'n/a');
const L = [];
L.push(`# Baseline AI — ${raw.startedAt}`, '', `API ${API} · ${RUNS} lần/nhóm · nhóm: ${Object.keys(labels.teams).join(', ')}`, '');
L.push('## Control (không tốn token)', ...Object.entries(raw.controls).map(([c, v]) => `- ${c}: ${v.error ?? `HTTP ${v.status} ${v.code ?? ''} → ${v.ok ? 'ĐÚNG' : 'SAI'}`}`), '');
L.push('## Theo nhận định', '| Claim | Nhãn | Số lượt chấm | Không kết luận | Dương tính | Âm tính | Thiếu | Đúng nhãn | Sai nhãn / kết luận không căn cứ | Ổn định giữa các lần |', '|---|---|---|---|---|---|---|---|---|---|');
for (const [c, v] of Object.entries(perClaim)) {
  const kind = Object.values(labels.teams).map(t => t.checks[c]?.kind).filter(Boolean);
  L.push(`| ${c} | ${[...new Set(kind)].join('/')} | ${v.n} | ${v.abstain} | ${v.positive} | ${v.negative} | ${v.omitted} | ${v.exactN ? pct(v.hit, v.exactN) : '—'} | ${v.bad} | ${pct(v.stable, v.groups)} |`);
}
L.push('', '"Đúng nhãn" chỉ tính trên lượt có nhãn exact. Với nhãn abstain, "Sai nhãn" đếm lượt AI kết luận dương tính (Pass / yes / số > 0) dù không có căn cứ.', '');
L.push(`## Minh chứng AI trả về có tồn tại trong thứ đã gửi: ${pct(evid.ok, evid.total)}`, '(heuristic: chứa tên tag, tên file hoặc mã use case đã gửi; đường dẫn code luôn là không kiểm được vì danh sách code của seed rỗng)', '');
L.push(`## Run Failed / lỗi (${failed.length})`, ...failed.map(f => `- ${f}`), '');
L.push(`## Token: ${tok.runs} run thành công/đã hoàn tất · prompt ${tok.prompt} · completion ${tok.completion} · chi phí ước tính của hệ thống ${tok.cost.toFixed(4)} USD (giá Sonnet cấu hình sẵn, KHÔNG phản ánh nhà cung cấp thật nếu dùng proxy)`);
fs.mkdirSync(OUT, { recursive: true });
fs.writeFileSync(path.join(OUT, 'report.md'), L.join('\n'));
fs.writeFileSync(path.join(OUT, 'raw.json'), JSON.stringify(raw, null, 1));
console.log('\n' + L.join('\n'));
