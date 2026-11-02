// Lõi prototype: trạng thái, component dựng sẵn theo DESIGN.md, router hash, khung app, ủy quyền sự kiện.
// Không framework — mỗi lần đổi trạng thái thì vẽ lại cả trang (đủ nhanh cho dữ liệu giả).

/* ---------------- trạng thái ---------------- */
const store = {
  get(k, d) { try { const v = localStorage.getItem('ta-proto.' + k); return v === null ? d : JSON.parse(v); } catch { return d; } },
  set(k, v) { try { localStorage.setItem('ta-proto.' + k, JSON.stringify(v)); } catch { /* chế độ riêng tư */ } },
};
const S = {
  persona: store.get('persona', 'pm'),
  theme: store.get('theme', 'system'),
  collapsed: store.get('collapsed', false),
  drawer: false,
  menu: false,
  flash: null,
  confirm: null,
  ui: {},
  d: structuredClone(window.DB),
};
const P = () => S.d.personas[S.persona];
const ui = (k, d) => (k in S.ui ? S.ui[k] : d);

/* ---------------- tiện ích chuỗi ---------------- */
const esc = (s) => String(s ?? '').replace(/[&<>"']/g, (c) => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' }[c]));
const j = (arr, sep = '') => (arr || []).filter((x) => x !== false && x != null).join(sep);
const attr = (o) => j(Object.entries(o).map(([k, v]) => (v === false || v == null ? '' : v === true ? ` ${k}` : ` ${k}="${esc(v)}"`)));
const initials = (name) => name.split(' ').slice(-1)[0][0];

/* ---------------- component ---------------- */
const ic = (name, cls = '') => `<i data-lucide="${name}" class="ic ${cls}" aria-hidden="true"></i>`;
const tag = (t, tone = '') => `<span class="tag ${tone}">${t}</span>`;
const missing = (t = 'Chưa có') => `<span class="muted">${t}</span>`;
const fig = (t) => `<span class="figures">${t}</span>`;
const note = (body, icon = 'info', cls = '') => `<div class="note ${cls}">${ic(icon)}<div>${body}</div></div>`;
const problem = (msg, code, action = '') => `<div class="problem" role="alert">${ic('circle-alert')}<div><p>${msg}</p>${code ? `<p class="xs muted figures mt1">${code} · traceId 7f3a9c2e41b0</p>` : ''}${action ? `<div class="mt2">${action}</div>` : ''}</div></div>`;

function btn(label, o = {}) {
  const cls = j(['btn', o.v, o.cls], ' ');
  const inner = `${o.icon ? ic(o.icon) : ''}${o.iconOnly ? `<span class="sr-only">${label}</span>` : label}`;
  if (o.href) return `<a class="${cls}" href="${o.href}"${attr({ 'data-persona': o.persona, title: o.title })}>${inner}</a>`;
  return `<button type="${o.type || 'button'}" class="${cls}"${attr({ 'data-act': o.act, 'data-arg': o.arg, disabled: !!o.dis, title: o.title || (o.iconOnly ? label : null), 'aria-pressed': o.pressed })}>${inner}</button>`;
}

function section(title, body, o = {}) {
  const id = o.id || 's-' + title.toLowerCase().replace(/[^a-z0-9]+/gi, '-');
  return `<section class="section ${o.cls || ''}" aria-labelledby="${id}"><header><h2 id="${id}">${title}</h2>${o.aside ? `<div class="aside">${o.aside}</div>` : ''}</header><div class="body">${body}</div></section>`;
}

function page(o) {
  return `<div class="page ${o.narrow ? 'narrow' : ''}">
    ${o.back ? `<a class="back" href="${o.back.href}">${ic('chevron-left')}${o.back.label}</a>` : ''}
    <div class="page-head"><div style="min-width:0"><h1>${o.title}${o.scr ? `<span class="scr figures">${o.scr}</span>` : ''}</h1>${o.desc ? `<p class="desc">${o.desc}</p>` : ''}</div>
    ${o.actions ? `<div class="row">${o.actions}</div>` : ''}</div>
    <div class="page-body">${flashNote()}${o.body}</div></div>`;
}

function flashNote() {
  if (!S.flash) return '';
  const f = S.flash; S.flash = null;
  return `<div class="flash" role="status">${note(f, 'circle-check')}</div>`;
}

// cols: chuỗi hoặc {h, num, w, sr}; rows: mảng ô hoặc {cells, cls, attrs}
function table(cols, rows, o = {}) {
  const C = cols.map((c) => (typeof c === 'string' ? { h: c } : c));
  const head = C.map((c) => `<th scope="col" class="${c.num ? 'num' : ''}"${c.w ? ` style="width:${c.w}"` : ''}>${c.sr ? `<span class="sr-only">${c.h}</span>` : c.h}</th>`).join('');
  const body = rows.map((r) => {
    const R = Array.isArray(r) ? { cells: r } : r;
    const label = (i) => (C[i] && !C[i].sr ? String(C[i].hl ?? C[i].h).replace(/<[^>]+>/g, ' ').replace(/\s+/g, ' ').trim() : '');
    return `<tr class="${R.cls || ''}"${R.attrs || ''}>${R.cells.map((cell, i) => `<td class="${C[i]?.num ? 'num' : ''}" data-label="${esc(label(i))}"${R.span && i === 0 ? ` colspan="${R.span}"` : ''}>${cell ?? missing('—')}</td>`).join('')}</tr>`;
  }).join('');
  return `<div class="tbl-wrap"><table class="ledger ${o.stack === false ? '' : 'stack'}"${o.min ? ` style="min-width:${o.min}"` : ''}>${o.caption ? `<caption class="sr-only">${o.caption}</caption>` : ''}<thead><tr>${head}</tr></thead><tbody>${body}</tbody></table></div>`;
}

const dl = (pairs) => `<dl class="dl">${pairs.filter(Boolean).map(([k, v]) => `<div><dt>${k}</dt><dd>${v ?? missing()}</dd></div>`).join('')}</dl>`;
const np = (name, meta, sys) => `<span class="np ${sys ? 'sys' : ''}"><span class="n">${name || 'Hệ thống'}</span>${meta ? `<span class="e">${meta}</span>` : ''}</span>`;
const PILLAR_NAME = { internal: 'Internal', external: 'External', industry: 'Industry' };
const pillar = (p, n, draw) => `<span class="pillar"><span class="line bg-${p}${draw ? ' line-draw' : ''}" aria-hidden="true"${draw ? ` style="animation-delay:${draw}ms"` : ''}></span><span class="pn">${PILLAR_NAME[p]}</span>${n ? `<span class="pnote">${n}</span>` : ''}</span>`;

function ladder(steps, at, label = 'Vòng đời') {
  return `<ol class="ladder" style="--n:${steps.length}" aria-label="${label}">${steps.map((s, i) => {
    const st = i < at ? 'done' : i === at ? 'now' : '';
    return `<li class="${st}" style="--i:${i}"${i === at ? ' aria-current="step"' : ''}><span class="bar" aria-hidden="true"></span><span class="t">${s}</span><span class="s">${i === at ? 'đang ở đây' : i < at ? 'đã qua' : 'chưa tới'}</span></li>`;
  }).join('')}</ol>`;
}

// items: {label, href?|act/arg, on, cnt}
const tabs = (items, label = 'Các màn của nhóm') => `<nav class="tabs" aria-label="${label}">${items.map((t) => t.href
  ? `<a href="${t.href}"${t.on ? ' aria-current="page"' : ''}>${t.label}${t.cnt != null ? ` <span class="cnt figures">${t.cnt}</span>` : ''}</a>`
  : `<button type="button" role="tab" aria-selected="${!!t.on}" data-act="${t.act}" data-arg="${t.arg}">${t.label}${t.cnt != null ? ` <span class="cnt figures">${t.cnt}</span>` : ''}</button>`).join('')}</nav>`;

// Inline Confirm — hành động khó đảo ngược nở thành khung kẻ tóc, không mở hộp thoại.
function confirmBox(o) {
  if (S.confirm !== o.key) return btn(o.label, { v: o.v || '', icon: o.icon, act: 'confirm-open', arg: o.key, dis: o.dis, title: o.title });
  return `<div class="iconfirm" role="group" aria-label="${esc(o.label)}"><p>${o.consequence}</p>
    ${o.reason ? field(o.reasonLabel || 'Lý do', `<textarea class="textarea" data-inp="reason-${o.key}" rows="2" maxlength="500">${esc(ui('reason-' + o.key, ''))}</textarea>`, 'Tối đa 500 ký tự · được ghi vào audit log') : ''}
    ${o.extra || ''}
    <div class="row">${btn(o.confirmLabel || o.label, { v: 'primary', act: o.act, arg: o.arg })}${btn('Huỷ', { act: 'confirm-close' })}</div></div>`;
}

const field = (label, ctrl, hint, cls = '') => `<label class="field ${cls}"><span class="fl">${label}</span>${ctrl}${hint ? `<span class="hint">${hint}</span>` : ''}</label>`;
const input = (o = {}) => `<input class="input ${o.cls || ''}"${attr({ type: o.type || 'text', name: o.name, value: o.value, placeholder: o.ph, disabled: o.dis, min: o.min, max: o.max, step: o.step, required: o.req, maxlength: o.maxlength, 'data-inp': o.inp, 'aria-label': o.aria })}>`;
const select = (opts, val, o = {}) => `<select class="select"${attr({ name: o.name, disabled: o.dis, 'data-chg': o.chg, 'aria-label': o.aria })}>${opts.map((x) => { const [v, l, d] = Array.isArray(x) ? x : [x, x]; return `<option value="${esc(v)}"${v === val ? ' selected' : ''}${d ? ' disabled' : ''}>${l}</option>`; }).join('')}</select>`;
const textarea = (o = {}) => `<textarea class="textarea"${attr({ name: o.name, rows: o.rows || 3, disabled: o.dis, placeholder: o.ph, 'data-inp': o.inp, maxlength: o.maxlength })}>${esc(o.value || '')}</textarea>`;
const check = (label, o = {}) => `<label class="check ${o.cls || ''}"><input type="checkbox"${attr({ name: o.name, checked: o.on, disabled: o.dis, 'data-chg': o.chg, 'data-arg': o.arg })}><span>${label}</span></label>`;
const radios = (name, opts, val, o = {}) => `<div class="radio-row" role="radiogroup"${o.aria ? ` aria-label="${esc(o.aria)}"` : ''}>${opts.map((x) => `<label><input type="radio" name="${name}" value="${esc(x)}"${x === val ? ' checked' : ''}${o.dis ? ' disabled' : ''}${o.chg ? ` data-chg="${o.chg}" data-arg="${esc(o.arg ?? '')}"` : ''}>${x}</label>`).join('')}</div>`;
const ratio = (parts) => `<div class="ratio" role="img" aria-label="${esc(parts.map((p) => p.label).join(', '))}">${parts.map((p) => `<span class="${p.cls || ''}" style="width:${p.pct}%"></span>`).join('')}</div>`;
const hbar = (pct, label, bad) => `<div class="hbar"><span class="trk"><span class="${bad ? 'bad' : ''}" style="width:${Math.min(100, pct)}%"></span></span><span class="figures xs" style="min-width:2.75rem;text-align:right">${label ?? pct + '%'}</span></div>`;
const colsChart = (vals, xs, label, o = {}) => {
  const max = Math.max(...vals) || 1;
  const avg = vals.slice(0, -1).reduce((a, b) => a + b, 0) / Math.max(1, vals.length - 1);
  return `<figure class="chart" aria-label="${esc(label)}"><div class="cols-chart">${o.ref ? `<span class="ref" style="bottom:${(avg / max) * 100}%" data-tt="Trung bình các tuần đã xong: ${avg.toFixed(1).replace('.', ',')}"><span>TB ${avg.toFixed(0)}</span></span>` : ''}${vals.map((v, i) => `<div><span class="v">${v}</span><span class="col mk ${i === vals.length - 1 ? 'mute' : ''}" tabindex="0" role="img" aria-label="${esc(`${xs[i]}: ${v} ${o.unit || ''}`)}" style="height:${(v / max) * 100}%;--i:${i}" data-tt="${esc(`${xs[i]}: ${v} ${o.unit || ''}${i === vals.length - 1 ? ' · tuần đang chạy' : ''}`)}"></span></div>`).join('')}</div><div class="cols-x">${xs.map((x) => `<span>${x}</span>`).join('')}</div></figure>`;
};

// Biểu đồ đơn sắc mực (DESIGN.md: màu trụ chỉ ở vạch tuyến, đỏ chỉ cho lỗi hoặc đang bị chặn).
// Tone: t1 mực đặc · t2 mực vừa · t3 mực nhạt · t0 rãnh · bad đỏ. Mỗi mark có data-tt cho tooltip; số luôn có ở chú giải hoặc bảng.
const legend = (parts, o = {}) => `<ul class="legend">${parts.map((p) => `<li><span class="sw ${p.shape || p.tone || 't1'}" aria-hidden="true"></span>${p.label}${o.counts === false || p.n == null ? '' : ` <span class="figures muted">${p.n}</span>`}</li>`).join('')}</ul>`;
const segs = (parts, max, name) => parts.filter((p) => p.n).map((p, i) => `<span class="mk ${p.tone || 't1'}" tabindex="0" role="img" aria-label="${esc(`${name ? name + ' · ' : ''}${p.label}: ${p.disp ?? p.n}`)}" style="width:${(p.n / max) * 100}%;--i:${i}" data-tt="${esc(`${name ? name + ' · ' : ''}${p.label}: ${p.disp ?? p.n}`)}"></span>`).join('');
function stackBar(parts, o = {}) {
  const total = o.total || parts.reduce((a, p) => a + p.n, 0) || 1;
  return `<div class="chart"><div class="sbar" role="img" aria-label="${esc((o.label ? o.label + ': ' : '') + parts.map((p) => `${p.label} ${p.n}`).join(', '))}">${segs(parts, total, o.label)}</div>${o.legend === false ? '' : legend(parts)}</div>`;
}
// rows: {label, v | parts, disp, tone, tip, legend}; o: {max, mark: {v, label}, unit, label}
function barRows(rows, o = {}) {
  const max = o.max || Math.max(...rows.map((r) => r.v ?? r.parts.reduce((a, p) => a + p.n, 0))) || 1;
  const mark = o.mark ? `<span class="mark" style="left:${(o.mark.v / max) * 100}%" data-tt="${esc(o.mark.label)}"></span>` : '';
  return `<figure class="chart brows" aria-label="${esc(o.label || '')}">${rows.map((r, i) => `<div class="brow"><div class="bl">${r.label}</div><div class="btrack">${r.parts
    ? `<span class="bfill">${segs(r.parts, max, r.name)}</span>`
    : `<span class="bfill"><span class="mk ${r.tone || 't1'}" style="width:${(Math.min(r.v, max) / max) * 100}%;--i:${i}" data-tt="${esc(r.tip || `${r.name || ''}: ${r.disp ?? r.v}${o.unit || ''}`)}"></span></span>`}${mark}</div><div class="bv figures">${r.disp ?? r.v + (o.unit || '')}</div>${r.legend ? `<div class="bleg">${legend(r.parts)}</div>` : ''}</div>`).join('')}
    ${o.mark ? `<div class="brow axis"><div></div><div class="btrack bare"><span class="mlabel" style="left:${(o.mark.v / max) * 100}%">${o.mark.short || o.mark.label}</span></div><div></div></div>` : ''}</figure>`;
}
// Hai giá trị của cùng một người trên một thang: tròn rỗng = a, tròn đặc = b; chênh quá dung sai thì nối đỏ.
function dumbbell(rows, o) {
  const x = (v) => `${(v / o.max) * 100}%`;
  return `<figure class="chart dumb" aria-label="${esc(o.label)}">${legend([{ label: o.aLabel, shape: 'dot-o' }, { label: o.bLabel, shape: 'dot' }], { counts: false })}
    ${rows.map((r, i) => { const lo = Math.min(r.a, r.b), hi = Math.max(r.a, r.b), bad = hi - lo > o.tol; return `<div class="brow"><div class="bl">${r.label}</div><div class="btrack bare"><span class="dl ${bad ? 'bad' : ''}" style="left:${x(lo)};width:${(hi - lo) / o.max * 100}%;--i:${i}"></span><span class="dot o" tabindex="0" role="img" aria-label="${esc(`${r.name} · ${o.aLabel}: ${r.a}${o.unit}`)}" style="left:${x(r.a)};--i:${i}" data-tt="${esc(`${r.name} · ${o.aLabel}: ${r.a}${o.unit}`)}"></span><span class="dot" tabindex="0" role="img" aria-label="${esc(`${r.name} · ${o.bLabel}: ${r.b}${o.unit}`)}" style="left:${x(r.b)};--i:${i}" data-tt="${esc(`${r.name} · ${o.bLabel}: ${r.b}${o.unit}`)}"></span></div><div class="bv figures ${bad ? 'danger' : ''}">${bad ? `chênh ${hi - lo}` : hi - lo}</div></div>`; }).join('')}
    <div class="brow axis"><div></div><div class="btrack bare ticks">${o.ticks.map((t) => `<span style="left:${x(t)}">${t}${o.unit}</span>`).join('')}</div><div></div></div></figure>`;
}

// Công tắc kịch bản — chrome của prototype để xem trạng thái khác của cùng một màn.
const scenario = (key, opts, def) => `<div class="scenario" role="group" aria-label="Kịch bản mô phỏng">${ic('flask-conical')}<span>Kịch bản mô phỏng</span>${opts.map(([v, l]) => `<button type="button" data-act="scenario" data-arg="${key}|${v}" aria-pressed="${ui(key, def) === v}">${l}</button>`).join('')}</div>`;

// Ba mã 403 hiện khác nhau (PRODUCT.md): role, phân công, hay chưa khoá đánh giá.
function gate(code, title, body, action = '') {
  const icon = { FORBIDDEN_ROLE: 'shield-x', FORBIDDEN_ASSIGNMENT: 'key-round', FORBIDDEN_BEFORE_JUDGMENT_LOCK: 'lock', READ_ONLY: 'eye' }[code] || 'lock';
  return `<div class="gate">${`<p class="row b">${ic(icon)}${title}</p>`}<p class="muted">${body}</p>${code !== 'READ_ONLY' ? `<p class="code">${code}</p>` : ''}${action ? `<div class="row mt2">${action}</div>` : ''}</div>`;
}
const readOnly = (why) => note(`<span class="m">Chỉ xem.</span> ${why}`, 'eye');

/* ---------------- logo ---------------- */
const GLYPHS = [
  [0, 'M269 0V622H41V740H633V622H405V0Z'],
  [18.574, 'M62 0V530H194V457H199Q213 488 245.0 514.0Q277 540 341 540Q361 540 374.0 537.5Q387 535 387 535V406Q387 406 372.5 408.0Q358 410 337 410Q267 410 231.0 371.0Q195 332 195 245V0Z'],
  [29.82, 'M142 612Q107 612 84.5 635.0Q62 658 62 690Q62 722 84.5 745.0Q107 768 142 768Q177 768 200.0 745.0Q223 722 223 690Q223 658 200.0 635.0Q177 612 142 612ZM76 0V530H209V0Z'],
  [37.346, 'M35 0 290 740H467L723 0H581L528 156H230L177 0ZM269 274H489L379 601Z'],
];
const G4 = 'M276 -10Q211 -10 169.0 7.5Q127 25 102.5 51.5Q78 78 66.0 104.0Q54 130 50.5 147.5Q47 165 47 165H173Q173 165 176.5 154.0Q180 143 190.5 128.5Q201 114 223.0 103.0Q245 92 281 92Q324 92 343.0 110.5Q362 129 362 152Q362 174 345.5 187.5Q329 201 297 208L224 223Q180 232 142.0 249.5Q104 267 80.0 297.5Q56 328 56 376Q56 447 110.0 493.5Q164 540 257 540Q316 540 354.5 524.0Q393 508 416.5 484.0Q440 460 451.5 436.0Q463 412 466.5 395.5Q470 379 470 379H348Q348 379 345.0 388.5Q342 398 332.5 410.0Q323 422 304.5 431.5Q286 441 255 441Q213 441 195.5 423.0Q178 405 178 385Q178 363 197.0 351.0Q216 339 246 333L315 318Q389 303 436.5 266.0Q484 229 484 159Q484 112 459.5 73.5Q435 35 388.5 12.5Q342 -10 276 -10Z';
const G5 = 'M318 -10Q250 -10 200.5 13.5Q151 37 118.5 76.5Q86 116 70.0 165.0Q54 214 54 265Q54 316 69.5 364.5Q85 413 116.5 453.0Q148 493 197.0 516.5Q246 540 313 540Q385 540 440.0 508.0Q495 476 526.0 414.5Q557 353 557 262V228H188Q191 174 225.0 134.5Q259 95 318 95Q352 95 374.0 106.0Q396 117 408.0 131.5Q420 146 425.0 156.5Q430 167 430 167H553Q553 167 548.0 149.5Q543 132 529.5 105.5Q516 79 490.0 52.5Q464 26 422.0 8.0Q380 -10 318 -10ZM188 315H429Q426 377 392.0 407.0Q358 437 312 437Q261 437 227.0 404.5Q193 372 188 315Z';
GLYPHS.push([58.305, G4], [72.704, G4], [87.103, G5], [103.887, G4], [118.286, G4]);
const MARK = '<path d="M22.24 4.33 L2.00 40.55 L22.24 28.48 Z" fill="#9A3E0A" class="logo-source-internal"/><path d="M3.64 43.67 L44.36 43.67 L24.00 31.53 Z" fill="#005A9E" class="logo-source-industry"/><path d="M46.00 40.55 L25.76 4.33 L25.76 28.48 Z" fill="#087A35" class="logo-source-external"/>';
const brandMark = (h = 28) => `<svg viewBox="0 0 48 48" width="${h}" height="${h}" aria-hidden="true">${MARK}</svg>`;
const brandLogo = (h = 28) => `<svg viewBox="0 0 192.25 48" height="${h}" style="width:auto;color:var(--foreground)" role="img" aria-label="TriAssess">${MARK}<g fill="currentColor" transform="translate(59 34.508)">${GLYPHS.map(([x, d]) => `<path transform="translate(${x} 0) scale(0.0284 -0.0284)" d="${d}"/>`).join('')}</g></svg>`;
const GOOGLE_G = '<svg width="18" height="18" viewBox="0 0 48 48" aria-hidden="true"><path fill="#FFC107" d="M43.6 20.5H42V20H24v8h11.3C33.7 32.7 29.2 36 24 36c-6.6 0-12-5.4-12-12s5.4-12 12-12c3.1 0 5.8 1.2 7.9 3.1l5.7-5.7C34 6.1 29.3 4 24 4 12.9 4 4 12.9 4 24s8.9 20 20 20 20-8.9 20-20c0-1.3-.1-2.4-.4-3.5z"/><path fill="#FF3D00" d="m6.3 14.7 6.6 4.8C14.7 15.1 19 12 24 12c3.1 0 5.8 1.2 7.9 3.1l5.7-5.7C34 6.1 29.3 4 24 4 16.3 4 9.7 8.3 6.3 14.7z"/><path fill="#4CAF50" d="M24 44c5.2 0 9.9-2 13.4-5.2l-6.2-5.2C29.2 35.1 26.7 36 24 36c-5.2 0-9.6-3.3-11.3-8l-6.5 5C9.5 39.6 16.2 44 24 44z"/><path fill="#1976D2" d="M43.6 20.5H42V20H24v8h11.3c-.8 2.2-2.2 4.2-4.1 5.6l6.2 5.2C37 39.2 44 34 44 24c0-1.3-.1-2.4-.4-3.5z"/></svg>';

/* ---------------- router ---------------- */
const ROUTES = [];
// m: { scr, title, who: personas được vào, read: personas chỉ xem, assign: lớp 2 (phân công), bare: không khung }
function route(pattern, m, render) {
  const keys = [];
  const rx = new RegExp('^' + pattern.replace(/:(\w+)/g, (_, k) => { keys.push(k); return '([^/]+)'; }) + '$');
  ROUTES.push({ pattern, rx, keys, m, render });
}
function parseHash() {
  const raw = location.hash.replace(/^#/, '') || '/map';
  const [path, qs] = raw.split('?');
  return { path, q: Object.fromEntries(new URLSearchParams(qs || '')) };
}
function match(path) {
  for (const r of ROUTES) {
    const mm = path.match(r.rx);
    if (mm) return { r, params: Object.fromEntries(r.keys.map((k, i) => [k, decodeURIComponent(mm[i + 1])])) };
  }
  return null;
}
const go = (href) => { location.hash = href.replace(/^#/, ''); };

/* ---------------- điều hướng theo vai ---------------- */
const NAV = {
  admin: [
    { label: 'Khu Admin', items: [
      ['#/admin/users', 'users', 'Người dùng & role'],
      ['#/admin/permission-report', 'key-round', 'Báo cáo phân quyền'],
      ['#/admin/audit', 'scroll-text', 'Audit log'],
      ['#/admin/settings', 'settings', 'Cấu hình & thông báo'],
      ['#/admin/catalogs', 'tags', 'Tag tài liệu & khuôn slot'],
      ['#/pm/imports', 'file-up', 'Import giảng viên'],
    ] },
  ],
  pm: [
    { label: 'Thiết lập kỳ', items: [
      ['#/pm/terms', 'landmark', 'Kỳ học & OGA'],
      ['#/pm/imports', 'file-up', 'Import'],
      ['#/pm/teams', 'users-round', 'Nhóm'],
      ['#/pm/milestones', 'milestone', 'Chuỗi mốc'],
      ['#/pm/frameworks', 'list-checks', 'Khung đánh giá'],
    ] },
    { label: 'Xếp lịch hội đồng', items: [
      ['#/pm/rooms', 'door-open', 'Phòng'],
      ['#/pm/schedule', 'calendar-clock', 'Lượt xếp lịch'],
      ['#/pm/schedule/board', 'calendar-range', 'Bảng lịch'],
    ] },
    { label: 'Theo dõi & kết quả', items: [
      ['#/pm/progress', 'activity', 'Tiến độ mốc'],
      ['#/pm/carry-over', 'arrow-right-left', 'Chuyển sang Hội đồng 2'],
      ['#/pm/exports', 'download', 'Xuất dữ liệu'],
    ] },
  ],
  sup: [
    { label: 'Giảng viên', items: [
      ['#/me/availability', 'calendar-check', 'Lịch rảnh'],
      ['#/me/schedule', 'calendar-days', 'Lịch của tôi'],
    ] },
    { label: 'Hướng dẫn', items: [
      ['#/sup/teams', 'users-round', 'Nhóm hướng dẫn'],
      ['#/frameworks/3/history', 'history', 'Lịch sử tiêu chí'],
    ] },
  ],
  cnc: [
    { label: 'Giảng viên', items: [
      ['#/me/availability', 'calendar-check', 'Lịch rảnh'],
      ['#/me/schedule', 'calendar-days', 'Lịch của tôi'],
    ] },
    { label: 'Hội đồng', items: [
      ['#/cnc/sessions', 'gavel', 'Buổi hội đồng'],
      ['#/frameworks/3/history', 'history', 'Lịch sử tiêu chí'],
    ] },
  ],
  ldr: 'student', mem: 'student',
  student: [
    { label: 'Nhóm của tôi', items: [
      ['#/team/registration', 'file-stack', 'Phiếu đăng ký'],
      ['#/team/declarations', 'clipboard-list', 'Use case & demo'],
      ['#/team/traceability', 'git-branch', 'Ma trận truy vết'],
      ['#/team/repository', 'folder-git-2', 'Repository'],
    ] },
    { label: 'Theo mốc', items: [
      ['#/team/availability', 'calendar-check', 'Đăng ký slot'],
      ['#/me/schedule', 'calendar-days', 'Lịch của nhóm'],
      ['#/team/evidence', 'file-up', 'Minh chứng'],
      ['#/team/analytics', 'activity', 'Phân tích repository'],
      ['#/team/results', 'flag', 'Kết quả đã công bố'],
      ['#/team/action-items', 'list-todo', 'Mục cần xử lý'],
    ] },
  ],
};
const navFor = (p) => (typeof NAV[p] === 'string' ? NAV[NAV[p]] : NAV[p]);

function navItem(href, icon, label, path, sub) {
  const h = href.slice(1);
  const on = h === '/' ? path === '/' : path === h || (path.startsWith(h + '/') && !(h === '/pm/schedule' && path.startsWith('/pm/schedule/board')));
  return `<li><a class="nav-item" href="${href}" data-tip="${esc(label)}"${on ? ' aria-current="page"' : ''}>${ic(icon)}<span class="lbl" style="min-width:0"><span class="t">${label}</span>${sub ? `<span class="s">${sub}</span>` : ''}</span></a></li>`;
}
function sideNav(path) {
  const unread = S.d.notifications.filter((n) => n.unread).length;
  return `<nav aria-label="Điều hướng chính">
    <div class="nav-group"><ul>${navItem('#/', 'layout-dashboard', 'Bảng vận hành', path)}</ul></div>
    ${navFor(S.persona).map((g) => `<div class="nav-group"><p>${g.label}</p><hr><ul>${g.items.map(([h, i, l]) => navItem(h, i, l, path)).join('')}</ul></div>`).join('')}
    <div class="nav-group"><p>Cá nhân</p><hr><ul>${navItem('#/notifications', 'bell', 'Thông báo', path, unread ? `${unread} chưa đọc` : 'Đã đọc hết')}${navItem('#/account', 'user', 'Tài khoản của tôi', path)}</ul></div>
  </nav>`;
}
function userMenu() {
  const p = P();
  const themes = [['system', 'monitor', 'Theo hệ thống'], ['light', 'sun', 'Sáng'], ['dark', 'moon', 'Tối']];
  return `<button type="button" class="user-trigger" data-act="menu" aria-haspopup="menu" aria-expanded="${S.menu}" title="${esc(p.name)}">
      <span class="avatar">${initials(p.name)}</span><span class="who"><span class="n">${p.name}</span><span class="r">${p.roles.join(' · ')}</span></span>${ic('chevrons-up-down', 'chev muted')}</button>
    ${S.menu ? `<div class="menu" role="menu">
      <div class="hd"><p class="m">${p.name}</p><p class="xs muted">${p.email}</p><p class="xs muted">${p.roles.join(' · ')}${p.assignment ? ' · ' + p.assignment : ''}</p></div>
      <a class="it" role="menuitem" href="#/account">${ic('user')}Tài khoản của tôi</a>
      <a class="it" role="menuitem" href="#/account?focus=pw">${ic('key-round')}${p.hasPassword ? 'Đổi mật khẩu' : 'Đặt mật khẩu dự phòng'}</a>
      <hr><p class="lab">Giao diện</p>
      ${themes.map(([v, i, l]) => `<button type="button" class="it" role="menuitemradio" aria-checked="${S.theme === v}" data-act="theme" data-arg="${v}">${ic(i)}${l}${S.theme === v ? ic('check', 'chk') : ''}</button>`).join('')}
      <hr><a class="it" role="menuitem" href="#/login" data-act="logout">${ic('log-out')}Đăng xuất</a>
    </div>` : ''}`;
}
function shell(path, title, content) {
  return `<a href="#main" class="sr-only">Bỏ qua điều hướng</a>
  <div class="shell">
    <aside class="sidebar ${S.collapsed ? 'collapsed' : ''}">
      <div class="sb-head"><a href="#/" aria-label="TriAssess — Bảng vận hành">${S.collapsed ? brandMark(28) : brandLogo(28)}</a></div>
      <div class="sb-nav">${sideNav(path)}</div>
      <div class="sb-foot">${userMenu()}</div>
      <button type="button" class="sb-toggle" data-act="collapse" aria-expanded="${!S.collapsed}" aria-label="${S.collapsed ? 'Mở rộng thanh bên' : 'Thu gọn thanh bên'}" title="${S.collapsed ? 'Mở rộng thanh bên' : 'Thu gọn thanh bên'}">${ic(S.collapsed ? 'panel-left-open' : 'panel-left-close')}</button>
    </aside>
    <div class="main-col">
      <header class="mhead">${btn('Menu', { icon: 'menu', act: 'drawer' })}<a href="#/" aria-label="TriAssess">${brandLogo(24)}</a><span class="vr" aria-hidden="true"></span><p class="ttl">${title}</p></header>
      <main id="main" tabindex="-1">${content}</main>
    </div>
  </div>
  ${S.drawer ? `<div class="drawer-bg" data-act="drawer"></div><div class="drawer" role="dialog" aria-modal="true" aria-label="Điều hướng">
    <div class="sb-head">${brandLogo(24)}${btn('Đóng', { icon: 'x', act: 'drawer' })}</div>
    <div class="sb-nav">${sideNav(path)}</div><div class="sb-foot">${userMenu()}</div></div>` : ''}`;
}

function protobar(path) {
  const ps = Object.values(S.d.personas);
  return `<div class="protobar" role="region" aria-label="Thanh điều khiển prototype">
    <span class="lbl">${ic('flask-conical')}</span><span class="lbl">Prototype · xem với vai</span>
    <span class="seg" role="group" aria-label="Chọn vai">${ps.map((p) => `<button type="button" data-act="persona" data-arg="${p.key}" aria-pressed="${S.persona === p.key}" title="${esc(p.name)}">${p.label}</button>`).join('')}</span>
    <span class="sep"></span>
    <a href="#/map"${path === '/map' ? ' aria-current="page" style="color:var(--foreground);font-weight:500"' : ''}>${ic('map')}Bản đồ FR</a>
    <a href="#/login">${ic('log-in')}Màn đăng nhập</a>
    <a href="#/privacy-notice">${ic('shield-check')}Màn chặn thông báo</a>
    <span class="grow"></span>
    <span class="lbl figures">${ic('clock')} giờ mô phỏng ${S.d.now}</span>
  </div>`;
}

/* ---------------- render ---------------- */
let lastPath = null, enterTimer = 0, tip = null;
function render() {
  const { path, q } = parseHash();
  const hit = match(path);
  document.documentElement.toggleAttribute('data-theme', S.theme !== 'system');
  if (S.theme !== 'system') document.documentElement.dataset.theme = S.theme;
  let title = 'Không có màn này', content;
  if (!hit) {
    content = page({ title: 'Không có màn này', body: gate('NOT_FOUND', 'Đường dẫn không tồn tại', 'Quay về bảng vận hành hoặc mở Bản đồ FR để chọn màn.', btn('Bản đồ FR', { href: '#/map', icon: 'map' })) });
  } else {
    const { r, params } = hit;
    title = r.m.title;
    const p = S.persona;
    const ok = !r.m.who || r.m.who.includes(p) || (r.m.read || []).includes(p);
    const ctx = { params, q, p, ro: (r.m.read || []).includes(p) && !(r.m.who || []).includes(p) };
    content = ok ? r.render(ctx) : denied(r.m);
    if (r.m.bare) { finish(protobar(path) + content, path); document.title = `${title} · TriAssess prototype`; return; }
  }
  document.title = `${title} · TriAssess prototype`;
  finish(protobar(path) + shell(path, title, content), path);
}
function denied(m) {
  const lecturer = ['sup', 'cnc'].includes(S.persona) || (S.persona === 'pm' && m.assign);
  const who = (m.who || []).map((k) => S.d.personas[k].label).join(', ');
  const body = m.assign && lecturer
    ? gate('FORBIDDEN_ASSIGNMENT', 'Bạn có role phù hợp nhưng không được phân công vào việc này', `Màn ${m.scr} mở cho ${who}. Role tài khoản là thẻ ra vào toà nhà; phân công theo nhóm, theo mốc là chìa khoá từng phòng.`, btn('Về bảng vận hành', { href: '#/' }))
    : gate('FORBIDDEN_ROLE', `Màn này dành cho ${who}`, `Tài khoản của bạn (${P().roles.join(', ')}) không có role cần cho ${m.scr} · ${m.title}. Đổi vai ở thanh prototype phía trên để xem màn này.`, btn('Về bảng vận hành', { href: '#/' }));
  return page({ title: m.title, scr: m.scr, body });
}
function finish(html, path) {
  const app = document.getElementById('app');
  const fk = focusKey(document.activeElement);
  app.innerHTML = html;
  if (tip) tip.hidden = true;
  if (window.lucide) lucide.createIcons({ attrs: { 'stroke-width': 1.75 } });
  if (path !== lastPath) {
    window.scrollTo(0, 0); lastPath = path;
    // Animation vào màn chỉ chạy khi đổi màn, không chạy lại mỗi lần vẽ lại vì một cú bấm.
    app.setAttribute('data-enter', ''); clearTimeout(enterTimer); enterTimer = setTimeout(() => app.removeAttribute('data-enter'), 1400);
    const h = app.querySelector('h1'); if (h) { h.tabIndex = -1; h.focus({ preventScroll: true }); }
  }
  else if (fk) { const el = app.querySelector(fk); if (el) el.focus({ preventScroll: true }); }
}
function focusKey(el) {
  if (!el || el === document.body) return null;
  const a = el.getAttribute('data-act'), g = el.getAttribute('data-arg');
  if (a) return `[data-act="${CSS.escape(a)}"]${g != null ? `[data-arg="${CSS.escape(g)}"]` : ''}`;
  return null;
}

/* ---------------- sự kiện ---------------- */
const ACT = {};   // click
const CHG = {};   // change
const SUB = {};   // submit
const done = (msg) => { S.flash = msg; S.confirm = null; render(); };

ACT['persona'] = (a) => { S.persona = a; store.set('persona', a); S.menu = false; S.confirm = null; render(); };
ACT['theme'] = (a) => { S.theme = a; store.set('theme', a); render(); };
ACT['collapse'] = () => { S.collapsed = !S.collapsed; store.set('collapsed', S.collapsed); S.menu = false; render(); };
ACT['drawer'] = () => { S.drawer = !S.drawer; S.menu = false; render(); };
ACT['menu'] = () => { S.menu = !S.menu; render(); };
ACT['logout'] = () => { S.menu = false; S.ui.loginMode = 'closed'; S.ui.ended = 'Bạn đã đăng xuất. Phiên và refresh token đã bị thu hồi.'; };
ACT['confirm-open'] = (a) => { S.confirm = a; render(); };
ACT['confirm-close'] = () => { S.confirm = null; render(); };
ACT['scenario'] = (a) => { const [k, v] = a.split('|'); S.ui[k] = v; S.confirm = null; render(); };
ACT['ui'] = (a) => { const [k, v] = a.split('|'); S.ui[k] = v === 'true' ? true : v === 'false' ? false : v; render(); };
ACT['toggle'] = (a) => { S.ui[a] = !S.ui[a]; render(); };
ACT['sim'] = (a) => done(a); // hành động mô phỏng thuần: chỉ hiện ghi chú kết quả

document.addEventListener('click', (e) => {
  const pl = e.target.closest('[data-persona]');
  if (pl) { S.persona = pl.dataset.persona; store.set('persona', S.persona); S.menu = false; S.drawer = false; }
  const el = e.target.closest('[data-act]');
  if (el && !el.disabled) {
    const fn = ACT[el.dataset.act];
    if (fn) { if (el.tagName !== 'A') e.preventDefault(); fn(el.dataset.arg, el, e); return; }
  }
  if (S.menu && !e.target.closest('.menu')) { S.menu = false; render(); }
  if (e.target.closest('a[href^="#"]') && S.drawer) S.drawer = false;
});
document.addEventListener('change', (e) => {
  const el = e.target.closest('[data-chg]');
  if (el && CHG[el.dataset.chg]) CHG[el.dataset.chg](el.type === 'checkbox' ? el.checked : el.value, el.dataset.arg, el);
});
document.addEventListener('input', (e) => { const el = e.target.closest('[data-inp]'); if (el) S.ui[el.dataset.inp] = el.value; });
document.addEventListener('submit', (e) => {
  const f = e.target.closest('form[data-sub]');
  if (f) { e.preventDefault(); SUB[f.dataset.sub]?.(new FormData(f), f); }
});
document.addEventListener('keydown', (e) => {
  if (e.key === 'Escape' && (S.menu || S.drawer || S.confirm)) { S.menu = false; S.drawer = false; S.confirm = null; render(); }
});
// Tooltip của mark biểu đồ: hỗ trợ cả chuột (pointerover) lẫn bàn phím (focusin/focusout).
function showTip(el) {
  if (!el) { if (tip) tip.hidden = true; return; }
  if (!tip) { tip = document.createElement('div'); tip.className = 'tt'; tip.setAttribute('role', 'tooltip'); document.body.appendChild(tip); }
  const r = el.getBoundingClientRect();
  tip.textContent = el.dataset.tt;
  tip.hidden = false;
  const half = tip.offsetWidth / 2;
  tip.style.left = Math.min(window.innerWidth - 8 - half, Math.max(8 + half, r.left + r.width / 2)) + 'px';
  tip.style.top = r.top + 'px';
}
document.addEventListener('pointerover', (e) => {
  const el = e.target.closest?.('[data-tt]');
  showTip(el);
});
document.addEventListener('focusin', (e) => {
  const el = e.target.closest?.('[data-tt]');
  if (el) showTip(el);
});
document.addEventListener('focusout', (e) => {
  const el = e.target.closest?.('[data-tt]');
  if (el && tip) tip.hidden = true;
});
window.addEventListener('scroll', () => { if (tip) tip.hidden = true; }, { passive: true });
window.addEventListener('hashchange', () => { S.confirm = null; S.menu = false; S.drawer = false; render(); });
