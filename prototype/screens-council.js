// SCR-42 — Phiên hội đồng: cả buổi 45 phút chạy trên một màn (NFR-16). Tám tab; khoá đánh giá là bản lề:
// trước khoá hội đồng không thấy Industry (BR-31), sau khoá mọi sửa External giữ giá trị ban đầu.

const OUTCOMES = [
  ['Pass', 'Đạt'],
  ['PassWithRevisions', 'Đạt có chỉnh sửa'],
  ['RetakeDefense2', 'Bảo vệ lại ở Hội đồng 2'],
  ['Redo', 'Làm lại (Redo)'],
];
const OUT_IDX = Object.fromEntries(OUTCOMES.map(([k], i) => [k, i]));
const ST_LABEL = { Pending: 'Chờ', SingleSource: 'Một nguồn', Consistent: 'Đồng thuận', Conflict: 'Xung đột', Resolved: 'Đã xử lý' };
const res = () => S.ui.resolved || (S.ui.resolved = {});

// Phán định từ giá trị cuối mà hội đồng chốt cho bốn nhận định đang lệch
function verdictOf(code, v) {
  if (code === 'B1') return parseInt(v, 10) >= 75 ? ['Đạt', null] : ['Không đạt', 'RetakeDefense2'];
  if (code === 'C1a') return v === 'Có' ? ['Đạt', null] : ['Không đạt', 'PassWithRevisions'];
  if (code === 'C4') return ['Không đạt', 'PassWithRevisions'];
  if (code === 'TC4') return v === 'Đạt' ? ['Đạt', null] : ['Cần sửa', 'PassWithRevisions'];
  return ['Đạt', null];
}
function conflictOptions(c) {
  return {
    B1: [['90%', 'Internal'], ['71%', 'External'], ['86%', 'Industry · AI']],
    C1a: [['Có', 'External'], ['Không', 'Industry · quy tắc']],
    C4: [['chênh 8%', 'Internal'], ['chênh 13%', 'Industry · commit_share']],
    TC4: [['Đạt', 'Internal'], ['Cần sửa', 'External, Industry · AI']],
  }[c.code] || [];
}
function suggestion() {
  const open = S.d.claims.filter((c) => c.status === 'Conflict' && !res()[c.code]);
  if (open.length) return { open };
  let worst = 0; const why = [];
  S.d.claims.forEach((c) => {
    const r = res()[c.code];
    const ceil = r ? verdictOf(c.code, r.v)[1] : null;
    if (ceil && OUT_IDX[ceil] > worst) worst = OUT_IDX[ceil];
    if (ceil) why.push([c.code, r.v, ceil]);
  });
  return { team: OUTCOMES[worst][0], why, student: [['Cao Minh Trí', 'Redo', 'S2 · dự 72% buổi họp']] };
}

const sess = () => ui('sess', 'open'); // open | locked | closed
const isLocked = () => sess() !== 'open';

function tabAtt() {
  const st = S.d.teams[2].members;
  return section('Điểm danh', `${table(['Sinh viên', 'Vai', 'Có mặt', 'Ghi chú'], st.map(([n, l]) => [n, l ? 'Leader' : 'Member', radios('att-' + n, ['Có mặt', 'Muộn', 'Vắng'], ui('att-' + n, 'Có mặt'), { chg: 'att', arg: n, aria: 'Điểm danh ' + n }), `<input class="input" placeholder="Tuỳ chọn" aria-label="Ghi chú ${n}">`]), { caption: 'Điểm danh sinh viên' })}
    <div class="mt6">${table(['Thành viên hội đồng', 'Vai', 'Có mặt'], [['Phạm Thị Lan', 'Chủ tịch', tag('Có mặt')], ['Ngô Quốc Bảo', 'Phản biện', tag('Có mặt')], ['Vũ Khánh Linh', 'Thư ký', tag('Có mặt')]], { caption: 'Điểm danh hội đồng' })}</div>
    <p class="xs muted mt3">Điểm danh nuôi C5 ("đủ 4–5 thành viên và tất cả có mặt") và tính lại điều kiện cá nhân.</p>`, { aside: 'FR-OBS-07 · lưu tự động' });
}
CHG['att'] = (v, n) => { S.ui['att-' + n] = v; S.flash = `Đã ghi ${n}: ${v}.`; render(); };

function tabDemo() {
  return section('Kết quả demo', `${table(['Workflow', 'Use case', 'Kết quả', 'Đã kiểm số transaction'], S.d.workflows.map((w) => [`<span class="figures m">${w.code}</span> ${w.name}<span class="meta">${w.actor} · ${w.minutes} phút${w.exception ? ' · có nhánh ngoại lệ' : ''}</span>`, `<span class="figures xs">${w.ucs.join(', ')}</span>`, radios('demo-' + w.code, ['Đạt', 'Không đạt', 'Chưa demo'], ui('demo-' + w.code, w.result), { chg: 'demo', arg: w.code, aria: 'Kết quả ' + w.code }), check('đã kiểm', { on: w.result === 'Đạt' })]), { caption: 'Kết quả demo theo workflow', min: '760px' })}
    <p class="xs muted mt3">Demo theo danh sách workflow đã chốt ở Review 2. Kết quả nuôi A2, B1, B2 và cột External của sổ use case. Use case nhóm khai "Đã xong" mà demo "Không đạt" hiện "Demo mâu thuẫn".</p>`, { aside: 'FR-OBS-05' });
}
CHG['demo'] = (v, w) => { S.ui['demo-' + w] = v; render(); };

function tabDefects() {
  const ds = S.d.defects;
  const logic = ds.filter((d) => d.sev === 'Lỗi logic nghiêm trọng').length, stop = ds.filter((d) => d.sev === 'Show-stopper').length;
  return section('Lỗi phát hiện khi demo', `<p>${fig(logic)} lỗi logic nghiêm trọng <span class="muted">(B3 cho phép tối đa 3)</span> · ${fig(stop)} show-stopper <span class="muted">(B4 cho phép tối đa 1)</span></p>
    <div class="mt4">${table([{ h: 'Mã', w: '3rem' }, 'Mức', 'Use case', 'Mô tả', 'Người ghi'], ds.map((d) => [fig(d.id), d.sev === 'Lỗi nhỏ' ? tag(d.sev) : tag(d.sev, 'strong'), fig(d.uc), d.text, np(d.by, d.at)]), { caption: 'Lỗi phát hiện' })}</div>
    <form data-sub="defect" class="cols3 mt6">${field('Mức', select(['Lỗi logic nghiêm trọng', 'Show-stopper', 'Lỗi nhỏ'], 'Lỗi nhỏ', { name: 'sev' }))}${field('Use case', select(S.d.useCases.map((u) => u[0]), 'UC-05', { name: 'uc' }))}${field('Mô tả', input({ name: 'text', req: true, ph: 'Hành vi sai và bước tái hiện' }))}<div>${btn('Ghi lỗi', { type: 'submit', icon: 'plus' })}</div></form>`, { aside: 'FR-OBS-06' });
}
SUB['defect'] = (f) => { S.d.defects.push({ id: 'D-' + (S.d.defects.length + 1), sev: f.get('sev'), uc: f.get('uc'), text: esc(f.get('text')), by: P().name, at: '10:02' }); done('Đã ghi lỗi. Ba thành viên cùng thấy ngay.'); };

function tabJudg() {
  const locked = isLocked();
  const ext = S.d.claims.filter((c) => c.ext);
  return section('Đánh giá External', `${locked ? note('<span class="m">Đã khoá đánh giá lúc 10:05.</span> Bạn vẫn sửa được, nhưng giá trị ban đầu được giữ và mỗi lần sửa bắt buộc ghi chú — dữ liệu này đo xem bằng chứng công cụ làm đổi bao nhiêu phán định.', 'lock') : note('Ghi đánh giá độc lập. Bằng chứng Industry còn che tới khi Chủ tịch khoá đánh giá.', 'eye-off')}
    <div class="mt4">${table([{ h: 'Mã', w: '3.5rem' }, 'Nhận định', 'Giá trị', locked ? 'Ban đầu' : 'Ghi chú'], ext.map((c) => {
      const v = ui('ext-' + c.code, c.ext.split(' ·')[0]);
      const ctrl = c.type === 'Level' ? radios('ext-' + c.code, ['Đạt', 'Cần sửa', 'Không đạt'], v, { chg: 'ext', arg: c.code, aria: c.code }) : c.type === 'YesNo' ? radios('ext-' + c.code, ['Có', 'Không'], v, { chg: 'ext', arg: c.code, aria: c.code }) : `<input class="input" style="width:7rem" value="${esc(v)}" data-chg="ext" data-arg="${c.code}" aria-label="${c.code}">`;
      const changed = locked && v !== c.ext.split(' ·')[0];
      return [`<span class="figures m">${c.code}</span>`, `${c.name}${c.scope.startsWith('Cá nhân') ? '<span class="meta">chấm từng sinh viên · xem chi tiết</span>' : ''}`, ctrl, locked ? `${fig(c.ext.split(' ·')[0])}${changed ? `<input class="input mt1 ${ui('extnote-' + c.code) ? '' : 'bad'}" placeholder="Vì sao đổi? (bắt buộc)" data-inp="extnote-${c.code}" aria-label="Lý do đổi ${c.code}">` : ''}` : `<input class="input" placeholder="Tuỳ chọn" aria-label="Ghi chú ${c.code}">`];
    }), { caption: 'Đánh giá External', min: '760px' })}</div><p class="xs muted mt3">Lưu tự động. Ba thành viên cùng ghi một bộ đánh giá của hội đồng; người ghi cuối cùng được lưu kèm tên.</p>`, { aside: `FR-OBS-04 · ${ext.length} nhận định` });
}
CHG['ext'] = (v, code) => { S.ui['ext-' + code] = v; render(); };

function tabMinutes() {
  return section('Biên bản', `<div class="row between"><span class="typing" aria-live="polite">Vũ Khánh Linh đang gõ<i></i><i></i><i></i></span><span class="xs muted">3 người đang mở biên bản</span></div>
    <ul class="list mt3">${S.d.minutes.map((m) => `<li style="display:grid;grid-template-columns:3.5rem minmax(0,1fr);gap:.75rem"><span class="figures muted">${m.at}</span><span><span class="row"><span class="m">${m.by}</span><span class="xs muted">${m.role}</span>${m.kind === 'Mục cần xử lý' ? tag('Mục cần xử lý', 'strong') : tag(m.kind)}</span><span class="block mt1">${m.text}</span>${m.kind === 'Mục cần xử lý' ? '<span class="block xs muted mt1">tự nạp vào tab Quyết định</span>' : ''}</span></li>`).join('')}</ul>
    <form data-sub="minute" class="stack mt4" style="--gap:.75rem"><div class="cols3">${field('Loại', select(['Ghi chú', 'Câu hỏi', 'Mục cần xử lý'], 'Ghi chú', { name: 'kind' }))}</div>${field('Nội dung', textarea({ name: 'text', rows: 2, ph: 'Mọi người trong hội đồng thấy ngay khi bạn gửi' }))}<div>${btn('Thêm vào biên bản', { type: 'submit', icon: 'send' })}</div></form>`, { aside: 'FR-OBS-11 · nhiều người cùng ghi' });
}
SUB['minute'] = (f) => { if (!f.get('text')) return; S.d.minutes.push({ at: '10:03', by: P().name, role: 'Chủ tịch', kind: f.get('kind'), text: esc(f.get('text')) }); done('Đã thêm vào biên bản.'); };

// Đếm trạng thái 25 nhận định của FA26SE108; xung đột đã chốt giá trị cuối tính là "Đã xử lý". PM đọc cùng hàm này.
function claimCounts() {
  const c = { Consistent: 0, SingleSource: 0, Conflict: 0, Resolved: 0 };
  S.d.claims.forEach((x) => { c[res()[x.code] ? 'Resolved' : x.status]++; });
  return c;
}
const claimParts = (c) => [{ label: 'Đồng thuận', n: c.Consistent, tone: 't1' }, { label: 'Một nguồn', n: c.SingleSource, tone: 't3' }, { label: 'Đã xử lý', n: c.Resolved, tone: 't2' }, { label: 'Xung đột', n: c.Conflict, tone: 'bad' }];

function tabMatrix() {
  const locked = isLocked();
  const rv = S.ui.reveal; S.ui.reveal = false; // chỉ lần vẽ đầu sau khi khoá
  const ai = ui('aiRun', 'Succeeded');
  const rows = S.d.claims.map((c, idx) => {
    const r = res()[c.code];
    let status = locked ? (r ? 'Resolved' : c.status) : null;
    const stTag = !locked ? `<span class="xs muted">tính sau khi khoá</span>` : status === 'Conflict' ? tag('Xung đột', 'alert') : status === 'Resolved' ? tag('Đã xử lý', 'strong') : tag(ST_LABEL[status]);
    const verdict = !locked ? '—' : r ? verdictOf(c.code, r.v)[0] : c.verdict || missing('—');
    const val = (x, derived) => (x ? `${esc(x)}${derived ? '' : ''}` : missing('—'));
    const cells = [`<span class="figures m">${c.code}</span>${c.critical ? '<span class="meta">trọng yếu</span>' : ''}`, `${c.name}<span class="meta">${c.scope} · trần ${c.ceiling}</span>`, val(c.int), val(c.ext), locked ? (rv && c.ind ? `<span class="reveal" style="--i:${idx}">${val(c.ind)}</span>` : val(c.ind)) : (c.ind ? `<span class="xs muted">ẩn</span>` : missing('—')), stTag,
      `${verdict}${r ? `<span class="meta">chốt ${esc(r.v)} · ${esc(r.note)}</span>` : ''}`];
    const out = [{ cls: status === 'Conflict' && S.ui.resolving === c.code ? 'sel' : '', cells: [...cells, locked && status === 'Conflict' ? btn('Xử lý', { v: 'sm', act: 'ui', arg: 'resolving|' + c.code }) : ''] }];
    if (locked && S.ui.resolving === c.code && !r) {
      out.push({ span: 8, cells: [`<form data-sub="resolve" class="iconfirm" style="max-width:none"><input type="hidden" name="code" value="${c.code}"><p><span class="m">${c.code} lệch giữa các nguồn${c.tol ? ` (dung sai ${c.tol})` : ''}.</span> Chọn giá trị cuối; ghi chú là bắt buộc và hiện trong quyết định.</p>
        <div class="row">${conflictOptions(c).map(([v, src], i) => `<label class="check"><input type="radio" name="v" value="${esc(v)}" ${i === 0 ? '' : ''} required><span>${esc(v)} <span class="muted xs">· ${src}</span></span></label>`).join('')}</div>
        ${field('Ghi chú', `<textarea class="textarea" name="note" rows="2" required placeholder="Ví dụ: hội đồng xem lại demo UC-06 và UC-10, giữ giá trị External"></textarea>`)}
        <div class="row">${btn('Chốt giá trị cuối', { type: 'submit', v: 'primary' })}${btn('Huỷ', { act: 'ui', arg: 'resolving|' })}</div></form>`] });
    }
    return out;
  }).flat();
  const conflicts = S.d.claims.filter((c) => c.status === 'Conflict' && !res()[c.code]).length;
  return `<div class="stack" style="--gap:3rem">
    ${section('Ma trận triangulation', `${locked ? (conflicts ? problem(`Còn ${conflicts} xung đột ở nhận định bắt buộc. Đây là mốc binding — không gửi duyệt quyết định được tới khi xử lý hết (BR-32).`, 'TRIANGULATION_CONFLICTS_OPEN') : note('Không còn xung đột. Kết luận gợi ý đã tính xong ở tab Quyết định.', 'circle-check')) : gate('FORBIDDEN_BEFORE_JUDGMENT_LOCK', 'Cột Industry đang che', 'Hội đồng ghi đánh giá ban đầu độc lập trước. Khi Chủ tịch khoá đánh giá, giá trị External được chụp lại, cột Industry hiện ra và TRI-2 tính trạng thái từng nhận định.')}
      ${locked ? `<div class="mt4">${stackBar(claimParts(claimCounts()), { label: '25 nhận định' })}</div>` : ''}
      <div class="mt6">${table([{ h: 'Mã', w: '3.5rem' }, 'Nhận định', { h: pillar('internal', 'nhóm + GVHD'), hl: 'Internal', w: '9rem' }, { h: pillar('external', 'hội đồng'), hl: 'External', w: '9rem' }, { h: pillar('industry', 'analytics · quy tắc · AI'), hl: 'Industry', w: '10rem' }, { h: 'Trạng thái', w: '7.5rem' }, { h: 'Phán định', w: '10rem' }, { h: 'Xử lý', sr: true, w: '4.5rem' }], rows, { caption: 'Ma trận triangulation 25 nhận định', min: '1000px' })}</div>
      <p class="xs muted mt3">Đồng thuận thì giá trị External được ưu tiên làm giá trị cuối. Ô ghi "dẫn xuất" do hệ thống tính từ OGA, điểm danh, baseline (FR-TRI-01). Thuật toán TRI-2 v1.</p>`, { aside: 'FR-TRI-01…04' })}
    ${section('AI Assessment', `${dl([['Lần chạy', `${fig('#27')} · kích hoạt 09:36 bởi Phạm Thị Lan`], ['Trạng thái', ai === 'Succeeded' ? tag('Xong', 'strong') : tag(ai === 'Running' ? 'Đang chạy' : 'Đang chờ')], ['Kiểm tra', fig('6 check · 41.200 token')]])}
      ${locked ? `<div class="mt4">${table(['Phát hiện', 'Nhận định', 'Độ tin cậy', 'Hội đồng'], S.d.aiFindings.map((f) => { const st = ui('ai-' + f.id, f.state); return [`${f.text}<span class="meta figures">${f.check}</span>`, fig(f.claim), f.conf, st === 'Chờ hội đồng' ? `<div class="row">${btn('Xác nhận', { v: 'sm', act: 'aiJudge', arg: f.id + '|Đã xác nhận' })}${btn('Bác bỏ', { v: 'sm', act: 'aiJudge', arg: f.id + '|Đã bác bỏ' })}</div>` : tag(st)]; }), { caption: 'Phát hiện của AI' })}</div><p class="xs muted mt3">AI chỉ là một nguồn bằng chứng của trụ Industry — không bao giờ ra quyết định. Xác nhận hay bác bỏ được ghi kèm tên người.</p>`
        : `<div class="mt4">${note('Trước khi khoá, hội đồng chỉ thấy trạng thái lần chạy. Nội dung phát hiện mở sau khi khoá đánh giá.', 'eye-off')}</div><div class="row mt4">${btn('Chạy lại AI', { icon: 'sparkles', act: 'aiRun' })}</div>`}`, { aside: 'FR-AI-01…04' })}
  </div>`;
}
SUB['resolve'] = (f) => { res()[f.get('code')] = { v: f.get('v'), note: esc(f.get('note')) }; S.ui.resolving = null; done(`Đã chốt giá trị cuối cho ${f.get('code')}.`); };
ACT['aiJudge'] = (a) => { const [id, st] = a.split('|'); S.ui['ai-' + id] = st; done(`${st} phát hiện ${id}.`); };
ACT['aiRun'] = () => { S.ui.aiRun = 'Running'; done('Đã xếp lần chạy AI #28 vào hàng đợi (mô phỏng).'); };

function tabScores() {
  const comps = [['P1', 'Trình bày', 20, 'Nhóm'], ['P2', 'Demo sản phẩm', 35, 'Nhóm'], ['P3', 'Hỏi đáp', 30, 'Cá nhân'], ['P4', 'Tài liệu', 15, 'Nhóm']];
  const st = S.d.teams[0].members.map((m) => m[0]);
  const sc = { P1: 7.5, P2: 8, P4: 7 };
  const p3 = [8, 7, 6.5, 3.5, 7.5];
  const totals = st.map((n, i) => ({ n, t: (sc.P1 * 20 + sc.P2 * 35 + p3[i] * 30 + sc.P4 * 15) / 100, floor: p3[i] < 4, p3: p3[i] }));
  const chart = barRows(totals.map((x) => ({ label: x.n, name: x.n, v: x.t, disp: x.t.toFixed(2).replace('.', ','), tone: x.floor ? 'bad' : 't1',
    tip: `${x.n}: tổng ${x.t.toFixed(2).replace('.', ',')} = P1 ${(sc.P1 * 0.2).toFixed(2)} + P2 ${(sc.P2 * 0.35).toFixed(2)} + P3 ${(x.p3 * 0.3).toFixed(2)} + P4 ${(sc.P4 * 0.15).toFixed(2)}${x.floor ? ' · P3 dưới sàn 4,0' : ''}`.replace(/(\d)\.(\d)/g, '$1,$2') })),
    { max: 10, label: 'Tổng điểm theo sinh viên', mark: { v: 5, label: 'Ngưỡng tổng 5,0', short: 'ngưỡng 5,0' } });
  return `${note('Buổi này là Hội đồng 1.1 — ra kết quả bằng trần nhận định, không chấm điểm. Bên dưới là <span class="m">mẫu xem trước</span> tab Điểm của một buổi Hội đồng 1.2 (FA26SE101), mở ở cùng màn này.', 'info')}
  <div class="mt6">${section('Bảng điểm · Hội đồng 1.2', `${chart}<p class="xs muted mt2">Đỏ là trượt vì một thành phần dưới điểm sàn, dù tổng vượt ngưỡng.</p><div class="mt6"></div>${table(['Sinh viên', ...comps.map(([c, n, w, s]) => ({ h: `${c} ${n}<span class="block" style="font-weight:400">${w}% · ${s}</span>`, hl: `${c} ${n}`, num: true })), { h: 'Tổng', num: true }, 'Kết quả'], st.map((n, i) => {
    const tot = (sc.P1 * 20 + sc.P2 * 35 + p3[i] * 30 + sc.P4 * 15) / 100;
    const floor = p3[i] < 4;
    return [n, fig('7,5'), fig('8,0'), `<input class="input num ${floor ? 'bad' : ''}" value="${String(p3[i]).replace('.', ',')}" aria-label="Hỏi đáp ${n}">`, fig('7,0'), `<span class="figures b">${tot.toFixed(2).replace('.', ',')}</span>`, floor ? tag('Dưới sàn P3', 'alert') : tag('Đạt')];
  }), { caption: 'Bảng điểm', min: '820px', stack: false })}
    <p class="xs muted mt3">Mỗi thành viên chấm riêng; bảng hiện điểm trung bình của ba thành viên. Ngưỡng tổng 5,0; dưới điểm sàn của một thành phần thì không đạt dù tổng cao. Chấm sau khoá đánh giá để điểm không neo theo bằng chứng công cụ.</p>
    <div class="row mt4">${btn('Xem điểm từng thành viên', { act: 'sim', arg: 'Mở bảng điểm theo từng thành viên (mô phỏng).' })}${btn('Lưu điểm của tôi', { act: 'sim', arg: 'Đã lưu điểm của bạn.' })}</div>`, { aside: 'FR-TRI-13 · SE-DEFENSE-1.2 v1' })}</div>`;
}

function tabDecision() {
  const locked = isLocked();
  if (!locked) return gate('FORBIDDEN_BEFORE_JUDGMENT_LOCK', 'Soạn quyết định sau khi khoá đánh giá', 'Kết luận gợi ý cần đủ ba trụ. Khoá đánh giá ở đầu trang, xử lý xung đột ở tab Ma trận, rồi quay lại đây.');
  const sg = suggestion();
  const dec = ui('dec', 'draft');
  const pick = ui('outcome', sg.team || 'PassWithRevisions');
  const worse = sg.team && OUT_IDX[pick] > OUT_IDX[sg.team];
  const items = [...S.d.minutes.filter((m) => m.kind === 'Mục cần xử lý').map((m) => m.text), 'Viết lại SDD §4 cho khớp cấu trúc service thực tế (TC4).', 'Bổ sung minh chứng đóng góp của Cao Minh Trí tuần 6–11 (C4).'];
  const ladderSteps = ['Nháp', 'Chờ duyệt', 'Đã duyệt', 'Đã công bố'];
  const at = { draft: 0, submitted: 1, approved: 2, published: 3 }[dec];
  const ro = dec !== 'draft';
  return `<div class="grid">
    ${section('Quyết định', ladder(ladderSteps, at, 'Vòng đời quyết định'), { cls: 'c12', aside: 'Thư ký soạn · Chủ tịch duyệt và công bố' })}
    ${section('Kết luận gợi ý', sg.open ? problem(`Chưa tính được — còn ${sg.open.length} xung đột: ${sg.open.map((c) => c.code).join(', ')}.`, 'TRIANGULATION_CONFLICTS_OPEN', btn('Mở ma trận', { href: '#/cnc/sessions/311?tab=matrix', v: 'sm' }))
      : `<p class="b" style="font-size:1.25rem">${OUTCOMES[OUT_IDX[sg.team]][1]}</p><p class="muted mt1">mức trần xấu nhất trong các phán định của nhóm</p>
        <div class="mt4">${table(['Nhận định', 'Giá trị cuối', 'Mức trần'], sg.why.length ? sg.why.map(([c, v, ce]) => [fig(c), esc(v), OUTCOMES[OUT_IDX[ce]][1]]) : [[missing('Không nhận định nào không đạt'), '', '']], { caption: 'Vì sao ra kết luận này' })}</div>
        <p class="sub-h mt6">Riêng từng sinh viên</p><div class="mt2">${table(['Sinh viên', 'Kết luận', 'Vì sao'], sg.student.map(([n, o, w]) => [n, tag(OUTCOMES[OUT_IDX[o]][1], 'alert'), w]), { caption: 'Kết luận riêng sinh viên' })}</div>`, { cls: 'c5', aside: 'FR-TRI-05' })}
    ${section('Soạn quyết định', sg.open ? '<p class="muted">Xử lý hết xung đột để soạn.</p>' : `<fieldset ${ro ? 'disabled' : ''} class="stack" style="--gap:1rem">
      ${field('Kết luận của hội đồng', select(OUTCOMES.map(([k, l]) => [k, l + (OUT_IDX[k] < OUT_IDX[sg.team] ? ' — tốt hơn gợi ý, không được chọn' : ''), OUT_IDX[k] < OUT_IDX[sg.team]]), pick, { chg: 'outcome' }), 'Bằng hoặc xấu hơn gợi ý; không bao giờ tốt hơn (BR-28). Hội đồng không có quyền châm chước.')}
      ${worse ? field('Vì sao xấu hơn gợi ý (bắt buộc)', textarea({ rows: 2, inp: 'worseNote' })) : ''}
      ${pick === 'PassWithRevisions' ? field('Hạn chỉnh sửa', input({ type: 'datetime-local', value: '2026-12-02T23:59' }), 'Quá hạn mà chưa đủ mục được xác nhận thì thành Redo (FR-TRI-10)') : ''}
      <div><p class="sub-h">Mục cần xử lý</p><ul class="list tight mt2">${items.map((t, i) => `<li class="row between" style="flex-wrap:nowrap"><span>${fig('MCXL-' + (i + 1))} ${t}</span>${ro ? '' : btn('Bỏ', { v: 'ghost', act: 'sim', arg: 'Đã bỏ mục (mô phỏng).' })}</li>`).join('')}</ul>${ro ? '' : `<div class="row mt2">${input({ ph: 'Thêm mục cần xử lý', aria: 'Mục mới' })}${btn('Thêm', { icon: 'plus', act: 'sim', arg: 'Đã thêm mục cần xử lý.' })}</div>`}</div>
      ${field('Nhận xét chung', textarea({ rows: 3, value: 'Nhóm hoàn thành phạm vi đã baseline. Cần khớp lại thiết kế với mã nguồn và bổ sung Report 6 trước khi vào Hội đồng 1.2.' }))}
      </fieldset>
      <div class="row mt4">${dec === 'draft' ? btn('Gửi Chủ tịch duyệt', { act: 'decSubmit', dis: worse && !ui('worseNote') }) : ''}
        ${dec === 'submitted' ? `${btn('Duyệt', { act: 'decApprove' })}${confirmBox({ key: 'decReturn', label: 'Trả lại thư ký', consequence: 'Quyết định về Nháp để sửa.', reason: true, act: 'decBack' })}` : ''}
        ${dec === 'approved' ? confirmBox({ key: 'decPub', label: 'Công bố quyết định', v: 'primary', consequence: 'Nhóm, GVHD và PM thấy quyết định ngay và nhận email. Không sửa được sau khi công bố. Hạn công bố: 10:15 26/11/2026 (48 giờ).', act: 'decPublish' }) : ''}
        ${dec === 'published' ? note('Đã công bố lúc 10:20 24/11/2026. Hạn chỉnh sửa được theo dõi ở Tiến độ mốc.', 'circle-check') : ''}</div>`, { cls: 'c7', aside: 'FR-TRI-06…09' })}
  </div>`;
}
CHG['outcome'] = (v) => { S.ui.outcome = v; render(); };
ACT['decSubmit'] = () => { S.ui.dec = 'submitted'; done('Đã gửi Chủ tịch duyệt.'); };
ACT['decApprove'] = () => { S.ui.dec = 'approved'; done('Đã duyệt quyết định.'); };
ACT['decBack'] = () => { S.ui.dec = 'draft'; done('Đã trả lại thư ký.'); };
ACT['decPublish'] = () => { S.ui.dec = 'published'; done('Đã công bố quyết định Hội đồng 1.1 cho FA26SE108.'); };

route('/cnc/sessions/:id', { scr: 'SCR-42', title: 'Phiên hội đồng', who: ['cnc'], assign: true }, ({ q }) => {
  const tab = q.tab || 'att';
  const s = sess();
  const at = { open: 1, locked: 2, closed: 3 }[s];
  const conflicts = S.d.claims.filter((c) => c.status === 'Conflict' && !res()[c.code]).length;
  const T = [['att', 'Điểm danh'], ['demo', 'Demo'], ['defects', 'Lỗi', S.d.defects.length], ['judg', 'Đánh giá'], ['min', 'Biên bản', S.d.minutes.length], ['matrix', 'Ma trận', isLocked() && conflicts ? conflicts + ' xung đột' : null], ['scores', 'Điểm'], ['decision', 'Quyết định']];
  const body = { att: tabAtt, demo: tabDemo, defects: tabDefects, judg: tabJudg, min: tabMinutes, matrix: tabMatrix, scores: tabScores, decision: tabDecision }[tab]();
  return page({ title: 'FA26SE108 · Hội đồng 1.1', scr: 'SCR-42', back: { href: '#/cnc/sessions', label: 'Buổi hội đồng' },
    desc: `CampusRide · ${fig('P.502')} · ${fig('09:30–10:15 24/11/2026')} · Phạm Thị Lan (Chủ tịch, bạn) · Ngô Quốc Bảo · Vũ Khánh Linh`,
    actions: `<span class="timer muted">${ic('timer')} phút <span class="b" style="color:var(--foreground)">32</span> / 45</span>${btn('Hồ sơ minh chứng', { href: '#/cnc/sessions/311/dossier', icon: 'folder-open' })}`,
    body: `<div class="grid">${section('Lượt review', `<div class="grid" style="align-items:end"><div class="c8">${ladder(['Đã xếp', 'Đang mở', 'Đã khoá đánh giá', 'Đã đóng'], at, 'Vòng đời lượt review')}</div>
      <div class="c4">${s === 'open' ? confirmBox({ key: 'lock', label: 'Khoá đánh giá', icon: 'lock', v: 'primary', consequence: 'Mọi đánh giá External được chụp thành giá trị ban đầu; cột Industry và kết quả AI hiện ra; TRI-2 tính trạng thái. Không mở khoá lại được.', act: 'lockJudg' })
        : s === 'locked' ? confirmBox({ key: 'close', label: 'Đóng lượt', icon: 'square', dis: ui('dec', 'draft') === 'draft', title: ui('dec', 'draft') === 'draft' ? 'Gửi duyệt quyết định trước khi đóng lượt' : null, consequence: 'Lượt đóng: điểm danh, demo, lỗi, biên bản thành chỉ đọc. Quyết định vẫn đi tiếp luồng duyệt và công bố.', act: 'closeSess' })
        : note('Lượt đã đóng — chỉ đọc.', 'lock')}</div></div>`, { cls: 'c12', aside: 'FR-OBS-10 · mở lúc 09:31' })}</div>
      <div class="mt6 sticky-tabs">${tabs(T.map(([k, l, c]) => ({ label: l, href: `#/cnc/sessions/311?tab=${k}`, on: tab === k, cnt: c })), 'Tab của phiên hội đồng')}</div>
      <div class="mt6">${body}</div>` });
});
ACT['lockJudg'] = () => { S.ui.sess = 'locked'; S.ui.locked = true; S.ui.reveal = true; done('Đã khoá đánh giá lúc 10:05. Cột Industry và kết quả AI đã hiện; có 4 xung đột cần xử lý ở tab Ma trận.'); };
ACT['closeSess'] = () => { S.ui.sess = 'closed'; done('Đã đóng lượt review.'); };
