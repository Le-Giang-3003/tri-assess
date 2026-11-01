// Khu sinh viên (nhóm FA26SE108): Leader ghi, Member chỉ xem — màn nói rõ vì sao không ghi được.
// GVHD, PM, hội đồng mở một số màn này ở chế độ chỉ xem (SRS §3.1.3).

const isLeader = () => S.persona === 'ldr';
const STUDENT_READ = ['sup', 'pm', 'cnc'];
function teamHead(ctx, scr, title, desc, extra = {}) {
  const lead = isLeader();
  const role = S.persona === 'mem' ? 'Bạn là Member — chỉ Leader ghi được ở màn này.' : STUDENT_READ.includes(S.persona) ? `Bạn đang xem nhóm FA26SE108 với vai ${P().label}.` : null;
  return { title, scr, desc: desc || 'FA26SE108 · CampusRide — Đi chung xe cho sinh viên', ...extra, pre: !lead && role && !extra.noRole ? `<div class="flash">${readOnly(role)}</div>` : '' };
}
const tpage = (o, body) => page({ ...o, body: (o.pre || '') + body });

route('/team/registration', { scr: 'SCR-50', title: 'Phiếu đăng ký', who: ['ldr'], read: ['mem', 'sup', 'pm'] }, (ctx) => {
  const sc = ui('tregSc', ctx.q.s === 'before' ? 'before' : 'now');
  const lead = isLeader();
  const before = sc === 'before';
  const draft = ui('draftV13');
  const versions = before ? [['v1.2', draft ? 'Nháp' : 'Đã gửi GVHD', '21:40 14/10/2026'], ['v1.1', 'Đã duyệt', '10:05 08/10/2026'], ['v1.0', 'Bản đăng ký', '09:00 10/09/2026']] : [['v1.2', 'Baseline', '16:20 16/10/2026'], ['v1.1', 'Đã duyệt', '10:05 08/10/2026'], ['v1.0', 'Bản đăng ký', '09:00 10/09/2026']];
  const o = teamHead(ctx, 'SCR-50', 'Phiếu đăng ký');
  return tpage(o, `<div class="row">${scenario('tregSc', [['before', 'Tuần 6 · trước baseline'], ['now', 'Hiện tại · đã baseline']], ctx.q.s === 'before' ? 'before' : 'now')}</div>
    <div class="grid mt6">
    ${section('Phiên bản', table([{ h: 'Bản', w: '4rem' }, 'Trạng thái', 'Lúc'], versions.map(([v, s, at]) => [fig(v), s === 'Baseline' ? tag(s, 'strong') : tag(s), fig(at)]), { caption: 'Phiên bản phiếu' })
      + (before ? (lead ? `<div class="mt4">${problem('Đang có một phiên bản chưa chốt (v1.2 chờ GVHD) — mở bản đó thay vì tạo mới.', 'REGISTRATION_VERSION_PENDING')}</div>` : '') : `<div class="mt4">${note('Phiếu đã chốt baseline v1.2 — phạm vi đã đóng, không tạo phiên bản mới được.', 'lock')}</div>`), { cls: 'c5', aside: 'hạn baseline 23:59 18/10/2026' })}
    ${section('v1.2 · tính năng', `${table([{ h: 'Mã', w: '4rem' }, 'Tính năng', 'Ưu tiên'], S.d.features.map((f) => [fig(f.code), f.title, f.pri]), { caption: 'Tính năng của phiếu' })}
      <p class="sub-h mt6">Record of Changes</p>
      <div class="mt2">${table([{ h: 'Loại', w: '4rem' }, 'Mục', 'Thay đổi', 'Căn cứ'], [[tag('Sửa'), fig('F-07'), 'Hạ ưu tiên Must → Nice', fig('AI-R1-03')], [tag('Bỏ'), fig('UC-13'), 'Bỏ theo dõi vị trí thời gian thực', fig('AI-R1-03')], [tag('Thêm'), fig('F-08'), 'Thêm kiểm duyệt báo cáo vi phạm', 'Góp ý GVHD 03/10'], ...(draft ? [[select(['Thêm', 'Sửa', 'Bỏ'], 'Sửa', { aria: 'Loại' }), `<input class="input" value="F-05" aria-label="Mục">`, `<input class="input" placeholder="Thay đổi" aria-label="Thay đổi">`, `<input class="input bad" placeholder="Mã mục cần xử lý hoặc căn cứ" aria-label="Căn cứ">`]] : [])], { caption: 'Record of Changes', stack: !draft })}</div>
      ${draft ? `<p class="xs danger mt2">Mỗi dòng Record of Changes cần mã mục cần xử lý hoặc căn cứ.</p>` : ''}
      ${before && lead ? `<div class="row mt4">${draft ? `${btn('Thêm dòng', { icon: 'plus', act: 'sim', arg: 'Đã thêm dòng (mô phỏng).' })}${confirmBox({ key: 'regSend', label: 'Gửi GVHD', v: 'primary', consequence: 'v1.2 khoá lại tới khi GVHD duyệt hoặc trả lại. Bạn không sửa được trong lúc chờ.', act: 'regSend' })}` : `${btn('Rút về nháp để sửa', { act: 'regDraft', icon: 'pencil' })}`}</div>` : ''}`, { cls: 'c7', aside: 'FR-REG-02, 03' })}
    </div>`);
});
ACT['regDraft'] = () => { S.ui.draftV13 = true; done('v1.2 đã về Nháp. Thêm dòng Record of Changes rồi gửi lại GVHD.'); };
ACT['regSend'] = () => { S.ui.draftV13 = false; done('Đã gửi v1.2 cho GVHD Lê Văn Phúc. GVHD nhận thông báo.'); };

route('/team/declarations', { scr: 'SCR-51', title: 'Use case & demo', who: ['ldr'], read: ['mem', 'sup', 'pm', 'cnc'] }, (ctx) => {
  const lead = isLeader();
  const tab = ui('tdTab', ctx.q.tab || 'uc');
  const o = teamHead(ctx, 'SCR-51', 'Use case & demo');
  const body = tab === 'topic' ? section('Mô tả đề tài', `<form data-sub="topic" class="stack" style="--gap:.75rem">${field('Tên đề tài', input({ value: 'CampusRide — Đi chung xe cho sinh viên', dis: true }), 'Tên và mã đề tài do PM quản lý')}${field('Mô tả', `<textarea class="textarea" rows="5" ${lead ? '' : 'disabled'}>Ứng dụng web và di động giúp sinh viên FPTU tìm người đi chung xe theo tuyến và giờ học, chia phí minh bạch, đánh giá sau chuyến. Phạm vi: xác thực bằng email trường, đăng và ghép chuyến, đặt chỗ, chia phí, kiểm duyệt.</textarea>`, 'Tối đa 2.000 ký tự · hội đồng đọc mô tả này trong hồ sơ')}${lead ? `<div>${btn('Lưu mô tả', { type: 'submit' })}</div>` : ''}</form>`, { aside: 'FR-ACD-05' })
    : tab === 'uc' ? section('Sổ use case', `${lead ? `<div class="row between">${check('Hiện cả use case đã bỏ', { chg: 'showDropped', on: !!ui('dropped') })}${btn('Thêm use case', { icon: 'plus', act: 'toggle', arg: 'ucForm' })}</div>` : check('Hiện cả use case đã bỏ', { chg: 'showDropped', on: !!ui('dropped') })}
      ${ui('ucForm') ? `<form data-sub="uc" class="iconfirm mt4" style="max-width:none"><div class="cols3">${field('Mã', input({ name: 'code', req: true, ph: 'UC-23' }), 'Không sửa được sau khi tạo')}${field('Tên use case', input({ name: 'name', req: true }), null, 'span2')}${field('Tính năng của phiếu', select([['', 'Chưa gắn'], ...S.d.features.map((f) => [f.code, f.code + ' · ' + f.title])], '', { name: 'ft' }), 'Chưa gắn tính năng là lỗ hổng truy vết')}${field('Số transaction', input({ type: 'number', name: 'tr', value: 3, cls: 'figures' }))}${field('Trạng thái nhóm khai', select(['Chưa làm', 'Đang làm', 'Đã xong', 'Đã bỏ'], 'Đang làm', { name: 'st' }))}</div><div class="row">${btn('Thêm use case', { type: 'submit', v: 'primary' })}${btn('Huỷ', { act: 'toggle', arg: 'ucForm' })}</div></form>` : ''}
      <div class="mt4">${ucLedger({ dropped: !!ui('dropped'), edit: lead })}</div>
      <p class="xs muted mt3">Use case không bao giờ bị xoá — bỏ là chuyển sang "Đã bỏ" kèm lý do. Đổi trạng thái sau khi GVHD xác nhận thì GVHD phải xác nhận lại. Sổ khoá khi bộ minh chứng Hội đồng 1.1 niêm phong.</p>`, { aside: 'FR-REG-06 · 21 use case' })
    : tab === 'wf' ? section('Demo workflow', `${note('Danh sách đã chốt lúc 10:15 02/11/2026 khi quyết định Review 2 công bố — chỉ đọc với nhóm.', 'lock')}<div class="mt4">${wfTable()}</div><div class="mt6"><p class="sub-h">Điều kiện hợp lệ</p><div class="mt2">${wfChecks()}</div></div>`, { aside: 'FR-REG-08' })
    : section('Bảng đóng góp tuần 1–8', `${contribTable({ edit: lead && false, hideInd: false })}<p class="xs muted mt3">Đã khai lúc 21:10 28/10/2026, GVHD xác nhận 16:20 30/10/2026. Cột commit_share do Analytics Engine đo — nhóm thấy để tự đối chiếu, không sửa được.</p>${lead ? `<div class="mt4">${btn('Khai lại', { act: 'sim', arg: 'Mở bảng để khai lại (mô phỏng). Khai lại thì GVHD phải xác nhận lại.' })}</div>` : ''}`, { aside: 'FR-OBS-02' });
  return tpage(o, `${tabs([{ label: 'Mô tả đề tài', act: 'ui', arg: 'tdTab|topic', on: tab === 'topic' }, { label: 'Sổ use case', act: 'ui', arg: 'tdTab|uc', on: tab === 'uc', cnt: 21 }, { label: 'Demo workflow', act: 'ui', arg: 'tdTab|wf', on: tab === 'wf', cnt: 5 }, { label: 'Bảng đóng góp', act: 'ui', arg: 'tdTab|contrib', on: tab === 'contrib' }], 'Khai báo của nhóm')}<div class="mt6">${body}</div>`);
});
CHG['showDropped'] = (v) => { S.ui.dropped = v; render(); };
SUB['topic'] = () => done('Đã lưu mô tả đề tài.');
SUB['uc'] = (f) => { S.d.useCases.push([esc(f.get('code')).toUpperCase(), esc(f.get('name')), f.get('ft') || null, +f.get('tr'), f.get('st'), false, 'Chưa demo', 'Chưa đọc']); S.ui.ucForm = false; done(`Đã thêm ${esc(f.get('code'))}. GVHD sẽ thấy use case này ở danh sách chờ xác nhận.`); };

route('/team/availability', { scr: 'SCR-52', title: 'Đăng ký slot', who: ['ldr'], read: ['mem', 'pm'] }, (ctx) => {
  const lead = isLeader();
  const picked = ui('teamSlots', ['1-5']);
  const o = teamHead(ctx, 'SCR-52', 'Đăng ký slot', 'Hội đồng 1.2 · 07–11/12/2026. Chọn các slot cả nhóm có mặt được. Hạn 23:59 28/11/2026.');
  return tpage(o, section('Slot của nhóm', `${slotPicker('teamSlots', ['1-5'], 3, !lead)}
    ${picked.length < 3 ? `<p class="xs danger mt1">Cần chọn ít nhất 3 slot — còn thiếu ${3 - picked.length}.</p>` : ''}
    ${lead ? `<div class="row mt4">${btn('Lưu đăng ký', { act: 'sim', arg: `Đã lưu ${picked.length} slot. Sửa được tới hạn.`, dis: picked.length < 3 })}<span class="xs muted">Xếp lịch không phụ thuộc việc nộp tài liệu — nhóm chưa nộp vẫn được xếp.</span></div>` : ''}`, { aside: 'FR-SCH-04' }));
});

route('/team/evidence', { scr: 'SCR-53', title: 'Minh chứng', who: ['ldr'], read: ['mem', 'sup', 'cnc'] }, (ctx) => {
  const lead = isLeader();
  const sc = ui('evSc', ctx.q.s || 'sealed');
  const req = ['Report1', 'Report2', 'Report3', 'Report4', 'Report5', 'Report6', 'Slide', 'DemoScript'];
  const docs = S.d.documents;
  const draft = sc === 'before', fin = sc === 'finalized', sealed = sc === 'sealed';
  const o = teamHead(ctx, 'SCR-53', 'Minh chứng', 'Hội đồng 1.1 · nộp theo tag bắt buộc, finalize trước giờ chốt, hệ thống niêm phong kèm commit.');
  const stage = ['Đang nộp', 'Đã finalize', 'Đã niêm phong'];
  return tpage(o, `<div class="row">${scenario('evSc', [['before', 'Đang nộp'], ['finalized', 'Đã finalize'], ['sealed', 'Đã niêm phong']], ctx.q.s || 'sealed')}${select(['Hội đồng 1.1', 'Review 2', 'Review 1'], 'Hội đồng 1.1', { aria: 'Mốc' })}</div>
    <div class="grid mt6">
    ${section('Trạng thái', `${ladder(stage, draft ? 0 : fin ? 1 : 2, 'Trạng thái bộ minh chứng')}
      <div class="mt6">${sealed ? `${dl([['Niêm phong', `${fig('08:00 24/11/2026')} · ${tag('Chưa đủ', 'alert')}`], ['Thiếu', fig('Report6')], ['Commit được chấm', fig('a41c9e2 · main · 23:58 21/11/2026')], ['Snapshot phân tích', fig('357 commit · 58 PR · 08:00 24/11/2026')]])}<p class="xs muted mt2">Thiếu tài liệu bắt buộc không chặn niêm phong và không chặn buổi hội đồng — hội đồng thấy C1a "Đủ Report 1–6" không đạt. GitHub lỗi lúc niêm phong cũng không chặn.</p>`
        : fin ? `${dl([['Finalize', `${fig('23:58 21/11/2026')} bởi Đỗ Gia Huy`], ['Niêm phong lúc', fig('08:00 24/11/2026 · 12 giờ trước buổi')], ['Commit sẽ chấm', fig('a41c9e2 (HEAD main lúc finalize)')]])}${lead ? `<div class="mt4">${confirmBox({ key: 'unfin', label: 'Huỷ finalize', icon: 'rotate-ccw', consequence: 'Bộ minh chứng mở lại để sửa. Phải finalize lại trước 08:00 24/11/2026, nếu không hệ thống niêm phong bản đang có.', act: 'evUnfin' })}</div>` : ''}`
        : `${dl([['Giờ chốt', `${fig('08:00 24/11/2026')} · còn ${fig('2 ngày 9 giờ')}`], ['Đã nộp', fig(`${docs.length} / ${req.length} tag bắt buộc`)]])}${lead ? `<div class="mt4">${confirmBox({ key: 'fin', label: 'Finalize bộ minh chứng', v: 'primary', consequence: 'Khoá tài liệu và ghi commit HEAD hiện tại. Còn thiếu Report6 — finalize vẫn được nhưng hội đồng sẽ thấy bộ minh chứng chưa đủ. Huỷ finalize được tới giờ chốt.', act: 'evFin' })}</div>` : ''}`}</div>`, { cls: 'c5', aside: 'FR-EVD-04, 05, 08' })}
    ${section('Tài liệu theo tag', `${table(['Tag', 'Tài liệu', { h: 'Bản', num: true }, 'Nộp bởi', { h: 'Thao tác', w: '10rem' }], req.map((t) => {
      const d = docs.find((x) => x.tag === t);
      return d ? [`<span class="figures m">${t}</span>`, `${d.name}<span class="meta figures">${d.size}</span>`, d.ver, np(d.by, d.at), `<div class="row">${btn('Tải xuống', { v: 'sm', icon: 'download', iconOnly: true, act: 'sim', arg: `Đã tải ${d.name} (mô phỏng).` })}${draft && lead ? btn('Thay bản', { v: 'sm', act: 'sim', arg: `Đã tải bản ${d.ver + 1} của ${t}. Bản cũ được giữ.` }) : ''}</div>`]
        : [`<span class="figures m">${t}</span>`, `<span class="danger">Chưa nộp</span>`, '—', '—', draft && lead ? btn('Tải lên', { v: 'sm', icon: 'upload', act: 'sim', arg: `Đã tải ${t} lên (mô phỏng).` }) : ''];
    }), { caption: 'Tài liệu theo tag' })}
      ${draft && lead ? `<form data-sub="upload" class="row gap3 mt4" style="align-items:flex-end"><div style="width:11rem">${field('Tag', select(req, 'Report6'))}</div><div style="flex:1;min-width:14rem">${field('File', `<input class="input" type="file" style="padding-top:.375rem">`, 'PDF, tối đa 50 MB')}</div>${btn('Tải lên', { type: 'submit', icon: 'upload' })}</form>` : ''}
      ${S.persona === 'sup' ? `<p class="xs muted mt3">GVHD thấy cả bản nháp; hội đồng chỉ thấy bản đã niêm phong.</p>` : ''}`, { cls: 'c7', aside: 'FR-EVD-01, 02, 03' })}
    </div>`);
});
ACT['evFin'] = () => { S.ui.evSc = 'finalized'; done('Đã finalize. Commit a41c9e2 được ghi lại.'); };
ACT['evUnfin'] = () => { S.ui.evSc = 'before'; done('Đã huỷ finalize. Nhớ finalize lại trước giờ chốt.'); };
SUB['upload'] = () => done('Đã tải Report6 lên (mô phỏng). Nhớ finalize lại.');

route('/team/repository', { scr: 'SCR-54', title: 'Repository', who: ['ldr'], read: ['mem', 'pm', 'sup', 'cnc'] }, (ctx) => {
  const lead = isLeader();
  const o = teamHead(ctx, 'SCR-54', 'Repository', 'Repository GitHub của nhóm và GitHub username của từng thành viên — Analytics Engine dùng để khớp commit.');
  return tpage(o, `<div class="grid">
    ${section('Repository', `${dl([['URL', `<a class="link figures" href="#/team/repository">github.com/campusride-fa26/campusride</a>`], ['GitHub App', tag('Truy cập được')], ['Nhánh chính', fig('main')], ['Đăng ký', `${fig('20:15 02/10/2026')} bởi Đỗ Gia Huy`], ['Đồng bộ gần nhất', `${fig('09:30 24/11/2026')} · ${fig('357 commit · 58 PR')}`]])}
      ${lead ? `<div class="row mt4">${btn('Đổi repository', { act: 'sim', arg: 'Đổi repository sau khi đã niêm phong không đổi commit đã chấm (mô phỏng).' })}${btn('Đồng bộ ngay', { icon: 'refresh-cw', act: 'sim', arg: 'Đã xếp lần đồng bộ (mô phỏng).' })}</div>` : ''}`, { cls: 'c7', aside: 'FR-EVD-07 · FR-ANL-01' })}
    ${section('GitHub username', `${table(['Thành viên', 'Username', { h: 'Commit khớp', num: true }], S.d.contributions.map((c) => { const gh = S.d.users.find((u) => u.name === c.name)?.gh; return [c.name, gh ? fig(gh) : tag('Chưa khai', 'alert'), gh ? Math.round(357 * c.commit / 100) : fig('0')]; }), { caption: 'GitHub username của thành viên' })}
      <p class="xs muted mt3">Mỗi người tự khai ở Tài khoản của tôi. Cao Minh Trí bị Admin gỡ username ngày 23/11 vì trùng người khác — 12 commit chưa khớp ai.</p>`, { cls: 'c5' })}
    </div>`);
});

route('/team/traceability', { scr: 'SCR-55', title: 'Ma trận truy vết', who: ['ldr', 'mem'], read: ['pm', 'sup', 'cnc'] }, (ctx) => {
  const o = teamHead(ctx, 'SCR-55', 'Ma trận truy vết', 'Tính năng của baseline → use case → demo workflow → kết quả demo. Lỗ hổng hiện trước.', { noRole: S.persona === 'mem' });
  const rows = [];
  S.d.features.forEach((f) => {
    const ucs = S.d.useCases.filter((u) => u[2] === f.code && u[4] !== 'Đã bỏ');
    if (!ucs.length) rows.push([`${fig(f.code)} ${f.title}<span class="meta">${f.pri}</span>`, tag('Không có use case', 'alert'), '—', '—']);
    ucs.forEach((u, i) => {
      const wfs = S.d.workflows.filter((w) => w.ucs.includes(u[0])).map((w) => w.code);
      rows.push([i === 0 ? `${fig(f.code)} ${f.title}<span class="meta">${f.pri}</span>` : '', `${fig(u[0])} ${u[1]}`, wfs.length ? fig(wfs.join(', ')) : missing('Không thuộc workflow'), u[6] === 'Không đạt' ? `<span class="danger">${u[6]}</span>` : u[6]]);
    });
  });
  const orphan = S.d.useCases.filter((u) => !u[2]);
  const live = S.d.useCases.filter((u) => u[4] !== 'Đã bỏ'), inWf = new Set(S.d.workflows.flatMap((w) => w.ucs));
  const fWithUc = S.d.features.filter((f) => live.some((u) => u[2] === f.code)).length;
  const cov = (label, k, n) => ({ label, name: label, v: Math.round((k / n) * 100), disp: `${k}/${n}`, tone: k < n ? 't2' : 't1', tip: `${label}: ${k}/${n} (${Math.round((k / n) * 100)}%)` });
  return tpage(o, `<div class="grid">
    ${section('Độ phủ', barRows([cov('Tính năng có use case', fWithUc, S.d.features.length), cov('Use case gắn tính năng', live.filter((u) => u[2]).length, live.length), cov('Use case thuộc demo workflow', live.filter((u) => inWf.has(u[0])).length, live.length), cov('Use case demo đạt', live.filter((u) => u[6] === 'Đạt').length, live.length)], { max: 100, label: 'Độ phủ truy vết' }) + `<p class="xs muted mt2">Không có ngưỡng chung — độ phủ giúp thấy lỗ hổng trước khi hội đồng thấy.</p>`, { cls: 'c12', aside: 'baseline v1.2' })}
    ${section('Lỗ hổng', `<ul class="list tight"><li class="row between"><span>${fig('F-07')} Theo dõi chuyến theo thời gian thực — không còn use case nào</span>${tag('Tính năng trống', 'alert')}</li>${orphan.map((u) => `<li class="row between"><span>${fig(u[0])} ${u[1]} — chưa gắn tính năng</span>${tag('Chưa gắn', 'alert')}</li>`).join('')}<li class="row between"><span>${fig('UC-06')} Gợi ý chuyến phù hợp — nhóm khai xong, demo không đạt</span>${tag('Demo mâu thuẫn', 'alert')}</li></ul>`, { cls: 'c12', aside: '3 lỗ hổng' })}
    ${section('Ma trận', table(['Tính năng', 'Use case', 'Workflow', 'Demo HĐ 1.1'], rows, { caption: 'Ma trận truy vết', min: '760px' }), { cls: 'c12', aside: 'FR-REG-10' })}
    </div>`);
});

route('/team/analytics', { scr: 'SCR-56', title: 'Phân tích repository', who: ['ldr', 'mem', 'pm', 'sup'], read: [] }, (ctx) => tpage(teamHead(ctx, 'SCR-56', 'Phân tích repository', 'FA26SE108 · số đo từ repository của nhóm. Đây là bằng chứng, không phải điểm.', { noRole: true }), analytics()));

route('/team/results', { scr: 'SCR-57', title: 'Kết quả đã công bố', who: ['ldr', 'mem', 'pm', 'sup', 'cnc'] }, (ctx) => {
  const r = ui('resSel', 'R2');
  const o = teamHead(ctx, 'SCR-57', 'Kết quả đã công bố', 'Chỉ quyết định đã công bố. Kết luận cá nhân chỉ hiện của chính bạn.', { noRole: true });
  return tpage(o, `${tabs([{ label: 'Review 1', act: 'ui', arg: 'resSel|R1', on: r === 'R1' }, { label: 'Review 2', act: 'ui', arg: 'resSel|R2', on: r === 'R2' }, { label: 'Hội đồng 1.1', act: 'ui', arg: 'resSel|C11', on: r === 'C11' }], 'Chọn mốc')}
    <div class="grid mt6">${r === 'C11' ? section('Hội đồng 1.1', `<p class="muted">Chưa công bố. Hội đồng họp 09:30 24/11/2026; quyết định công bố chậm nhất 48 giờ sau buổi. Bạn sẽ nhận thông báo và email.</p>`, { cls: 'c12' })
      : `${section(r === 'R1' ? 'Review 1' : 'Review 2', `${dl([['Công bố', fig(r === 'R1' ? '16:30 12/10/2026' : '10:15 02/11/2026')], ['Khung', fig(r === 'R1' ? 'SE-REVIEW-1 v1' : 'SE-REVIEW-2 v1')], ['Kết luận', `${missing('Review là mốc tư vấn — không có kết luận đạt/không đạt')}`], ['Phản biện', r === 'R1' ? 'Ngô Quốc Bảo · Đặng Thị Mai' : 'Ngô Quốc Bảo · Trịnh Hữu Nghĩa']])}
        <p class="sub-h mt6">Nhận xét chung</p><p class="mt2 measure">${r === 'R1' ? 'Phạm vi rõ, có mã tính năng và phân loại. Cần viết NFR dạng ngưỡng đo được và thu hẹp F-07 cho vừa 5 người.' : 'Thiết kế khớp yêu cầu ở mức tốt. Bổ sung State Machine cho Booking và swimlane thanh toán. Danh sách demo workflow hợp lệ và đã được chốt.'}</p>`, { cls: 'c7' })}
        ${section('Mục cần xử lý', `<ul class="list tight">${S.d.actionItems.filter((a) => a.round === (r === 'R1' ? 'Review 1' : 'Review 2')).map((a) => `<li><span class="block">${fig(a.code)} ${a.text}</span><span class="block xs muted">${a.status}</span></li>`).join('')}</ul><div class="mt3">${btn('Mở mục cần xử lý', { href: '#/team/action-items', v: 'sm' })}</div>`, { cls: 'c5' })}`}</div>`);
});

route('/team/action-items', { scr: 'SCR-58', title: 'Mục cần xử lý', who: ['ldr', 'sup', 'cnc'], read: ['mem', 'pm'] }, (ctx) => {
  const lead = isLeader(), sup = S.persona === 'sup';
  const o = teamHead(ctx, 'SCR-58', 'Mục cần xử lý', 'Mục do Review 1 và 2 giao. Leader phản hồi; GVHD hoặc phản biện xác nhận ở Review, hội đồng xác nhận ở mốc binding.', { noRole: sup || S.persona === 'cnc' });
  return tpage(o, section('Mục cần xử lý', table([{ h: 'Mã', w: '6.5rem' }, 'Mục', 'Phản hồi của nhóm', { h: 'Trạng thái', w: '8rem' }, { h: 'Thao tác', w: '13rem' }], S.d.actionItems.map((a) => {
    const st = ui('ai-st-' + a.code, a.status);
    const action = lead && (st === 'Mở' || st === 'Bị bác') ? btn('Phản hồi', { v: 'sm', act: 'ui', arg: 'responding|' + a.code })
      : sup && st === 'Đã phản hồi' ? `<div class="row">${btn('Xác nhận', { v: 'sm', act: 'aiVerify', arg: a.code + '|Đã xác nhận' })}${btn('Bác', { v: 'sm', act: 'aiVerify', arg: a.code + '|Bị bác' })}</div>` : '';
    return [fig(a.code) + `<span class="meta">${a.round}</span>`, a.text,
      ui('responding') === a.code ? `<form data-sub="aiResp" class="stack" style="--gap:.5rem"><input type="hidden" name="code" value="${a.code}">${textarea({ name: 'resp', rows: 2, ph: 'Đã làm gì, minh chứng ở đâu' })}<div class="row">${btn('Gửi phản hồi', { type: 'submit', v: 'sm' })}${btn('Huỷ', { v: 'sm', act: 'ui', arg: 'responding|' })}</div></form>`
        : a.resp ? `${a.resp}<span class="meta">${a.by}${a.reject && st === 'Bị bác' ? ` · <span class="danger">bị bác: ${a.reject}</span>` : ''}</span>` : missing('Chưa phản hồi'),
      st === 'Đã xác nhận' ? tag(st, 'strong') + (a.verify ? `<span class="meta">${a.verify}</span>` : '') : st === 'Bị bác' ? tag(st, 'alert') : tag(st), action];
  }), { caption: 'Mục cần xử lý', min: '820px' }), { aside: 'FR-TRI-11, 12 · 7 mục' }));
});
SUB['aiResp'] = (f) => { const a = S.d.actionItems.find((x) => x.code === f.get('code')); a.resp = esc(f.get('resp')) || 'Đã xử lý.'; a.by = P().name; S.ui['ai-st-' + a.code] = 'Đã phản hồi'; S.ui.responding = null; done(`Đã gửi phản hồi ${a.code}. GVHD nhận thông báo.`); };
ACT['aiVerify'] = (arg) => { const [c, st] = arg.split('|'); S.ui['ai-st-' + c] = st; done(`${c}: ${st}.`); };
