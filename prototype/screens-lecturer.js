// Khu giảng viên: SCR-30 lịch rảnh, SCR-31 lịch của tôi, SCR-32…36 (GVHD), SCR-40, 41 (hội đồng).

function slotPicker(key, preset, need, ro) {
  if (!(key in S.ui)) S.ui[key] = preset;
  const picked = S.ui[key];
  return `<div class="tbl-wrap"><table class="slotgrid"><caption class="sr-only">Chọn slot rảnh</caption><thead><tr><th>Slot</th>${S.d.reviewDays.map((d) => `<th>${d}</th>`).join('')}</tr></thead><tbody>${S.d.slotTemplate.map((s, si) => `<tr><th class="figures">${s.from}–${s.to}</th>${S.d.reviewDays.map((_, di) => {
    const k = `${di}-${si}`, on = picked.includes(k), off = di === 2 && si >= 4;
    return `<td><button type="button" class="slot" ${off ? 'disabled title="Ngày nghỉ của khoa"' : ''} aria-pressed="${on}" data-act="slot" data-arg="${key}|${k}" ${ro ? 'disabled' : ''}><span class="figures">${s.code}</span><span class="muted">${off ? 'không mở' : on ? 'rảnh' : '—'}</span></button></td>`;
  }).join('')}</tr>`).join('')}</tbody></table></div>
  <p class="xs muted figures mt2">Đã chọn ${picked.length}${need ? ` / tối thiểu ${need}` : ''} slot.</p>`;
}
ACT['slot'] = (a) => { const [k, s] = a.split('|'); const cur = S.ui[k] || []; S.ui[k] = cur.includes(s) ? cur.filter((x) => x !== s) : [...cur, s]; render(); };

route('/me/availability', { scr: 'SCR-30', title: 'Lịch rảnh', who: ['sup', 'cnc'] }, () => page({
  title: 'Lịch rảnh', scr: 'SCR-30', desc: 'Hội đồng 1.2 · 07–11/12/2026. Chọn các slot bạn có thể ngồi hội đồng. Hạn 23:59 28/11/2026.',
  actions: select(['Hội đồng 1.2'], 'Hội đồng 1.2', { aria: 'Mốc' }),
  body: section('Chọn slot', `${slotPicker('lecSlots-' + S.persona, S.persona === 'sup' ? [] : ['0-2', '0-3', '1-4', '3-0', '3-1', '4-5'])}
    <div class="row mt4">${btn('Lưu lịch rảnh', { act: 'sim', arg: 'Đã lưu lịch rảnh. Sửa được tới 23:59 28/11/2026.' })}<span class="xs muted">Không khai thì bị coi là rảnh mọi slot khi xếp lịch. Tối đa 4 buổi mỗi giảng viên ở mốc này.</span></div>`, { aside: 'FR-SCH-03' }),
}));

route('/me/schedule', { scr: 'SCR-31', title: 'Lịch của tôi', who: ['sup', 'cnc', 'ldr', 'mem'] }, ({ p }) => {
  const student = p === 'ldr' || p === 'mem';
  const list = student ? S.d.sessions.filter((s) => s.team === 'FA26SE108') : p === 'cnc' ? S.d.sessions.filter((s) => s.myRole) : S.d.sessions.filter((s) => s.id === 314).map((s) => ({ ...s, myRole: 'Phản biện' }));
  return page({ title: student ? 'Lịch của nhóm' : 'Lịch của tôi', scr: 'SCR-31', desc: 'Lịch đã công bố. Giờ hiển thị theo giờ Việt Nam.', actions: btn('Thêm vào lịch Google', { icon: 'calendar-plus', act: 'sim', arg: 'Đã tải file .ics (mô phỏng).' }),
    body: `<div class="stack" style="--gap:3rem">${section('Hội đồng 1.1', table([{ h: 'Giờ', w: '9rem' }, 'Nhóm', 'Phòng', student ? 'Hội đồng' : 'Vai của bạn', 'Trạng thái'], list.map((s) => [`${fig(s.time)}<span class="meta figures">${s.date}</span>`, `<span class="figures m">${s.team}</span>`, fig(s.room), student ? s.council.join(' · ') : s.myRole, s.status === 'Đang mở' ? tag('Đang mở', 'strong') : tag(s.status)]), { caption: 'Lịch Hội đồng 1.1' }), { aside: 'đã công bố 20/11/2026' })}
    ${section('Hội đồng 1.2', `<p class="muted">Chưa công bố. ${student ? 'Leader đăng ký slot của nhóm trước 23:59 28/11/2026.' : 'Khai lịch rảnh trước 23:59 28/11/2026.'}</p><div class="mt3">${btn(student ? 'Đăng ký slot' : 'Khai lịch rảnh', { href: student ? '#/team/availability' : '#/me/availability', v: 'sm' })}</div>`)}</div>` });
});

/* ---------------- GVHD ---------------- */
function supTeamsTable() {
  return table(['Nhóm', 'Phiếu', 'Use case chờ xác nhận', 'Internal HĐ 1.1', 'Điều kiện cá nhân', 'Cảnh báo sớm', { h: 'Màn', w: '18rem' }], [
    [np('FA26SE108', 'CampusRide · 5 SV'), tag('Baseline', 'strong'), fig('1'), tag('Đã niêm phong'), tag('1 SV không đạt S2', 'alert'), 'commit_share lệch', 'FA26SE108'],
    [np('FA26SE112', 'LabBook · 4 SV'), tag('Baseline', 'strong'), fig('0'), tag('Đã niêm phong'), tag('Đạt'), '9 ngày không commit', 'FA26SE112'],
    [np('FA26SE115', 'FinPocket · 5 SV · đồng hướng dẫn'), tag('Baseline', 'strong'), fig('4'), tag('Đang ghi'), tag('Đạt'), missing('Không có'), 'FA26SE115'],
  ].map((r) => [...r.slice(0, 6), `<div class="row">${btn('Phiếu', { href: `#/sup/teams/${r[6]}/registration`, v: 'sm' })}${btn('Use case', { href: `#/sup/teams/${r[6]}/declarations`, v: 'sm' })}${btn('Internal', { href: `#/sup/teams/${r[6]}/internal`, v: 'sm' })}${btn('Phân tích', { href: `#/sup/teams/${r[6]}/analytics`, v: 'sm' })}</div>`]), { caption: 'Nhóm hướng dẫn' });
}
const supTabs = (id, on) => tabs([
  { label: 'Phiếu đăng ký', href: `#/sup/teams/${id}/registration`, on: on === 'reg' },
  { label: 'Use case & đóng góp', href: `#/sup/teams/${id}/declarations`, on: on === 'dec' },
  { label: 'Internal & OGA', href: `#/sup/teams/${id}/internal`, on: on === 'int' },
  { label: 'Phân tích', href: `#/sup/teams/${id}/analytics`, on: on === 'anl' },
  { label: 'Ma trận truy vết', href: `#/team/traceability`, on: false },
  { label: 'Mục cần xử lý', href: `#/team/action-items`, on: false },
]);
const teamName = (id) => (S.d.teams.find((t) => t.code === id) || S.d.teams[2]);

route('/sup/teams', { scr: 'SCR-32', title: 'Nhóm hướng dẫn', who: ['sup'], assign: true }, () => page({
  title: 'Nhóm hướng dẫn', scr: 'SCR-32', desc: 'Ba nhóm bạn là GVHD trong Fall 2026. Bạn xem dashboard phân tích suốt kỳ — đánh giá Internal của bạn khoá ngay khi bộ minh chứng niêm phong.',
  body: `<div class="grid">${section('Nhóm', supTeamsTable(), { cls: 'c12', aside: 'FR-REG-10' })}
    ${section('Điều kiện cá nhân trước buổi', `${problem('Cao Minh Trí (FA26SE108) không đủ S2: dự 72% buổi họp với GVHD, cần ≥ 80%. Mức trần: Redo cho riêng sinh viên này. Sinh viên đã được báo lúc 08:00 24/11.', 'ELIGIBILITY_S2_FAILED')}
      <div class="mt4">${table(['Sinh viên', 'Nhóm', 'OGA hiện tại', 'Dự họp', 'Tính lúc'], [[np('Cao Minh Trí', 'tricmse181345@fpt.edu.vn'), fig('FA26SE108'), fig('5,2'), `<span class="danger figures">72%</span>`, fig('08:00 24/11/2026')], [np('Hà Phương Nam', 'FA26SE112'), fig('FA26SE112'), fig('6,1'), fig('81%'), fig('08:00 24/11/2026')]], { caption: 'Điều kiện cá nhân' })}</div>
      <p class="xs muted mt2">Tính lại tự động khi OGA hoặc điểm danh đổi (FR-OBS-09). Bạn sửa được bằng cách cập nhật OGA trước khi niêm phong.</p>`, { cls: 'c12', aside: 'FR-OBS-09' })}</div>`,
}));

route('/sup/teams/:id/registration', { scr: 'SCR-33', title: 'Phiếu & baseline', who: ['sup', 'pm'], assign: true }, ({ params, q, p }) => {
  const t = teamName(params.id);
  const sc = ui('regSc', q.s === 'before' ? 'before' : 'now');
  const noV1 = params.id === 'FA26SE119';
  const before = sc === 'before';
  const versions = before
    ? [['v1.2', 'Đã gửi GVHD', '21:40 14/10/2026', '3 dòng'], ['v1.1', 'Đã duyệt', '10:05 08/10/2026', '4 dòng'], ['v1.0', 'Bản đăng ký', '09:00 10/09/2026', '—']]
    : [['v1.2', 'Baseline', '16:20 16/10/2026', '3 dòng'], ['v1.1', 'Đã duyệt', '10:05 08/10/2026', '4 dòng'], ['v1.0', 'Bản đăng ký', '09:00 10/09/2026', '—']];
  const vt = (s) => (s === 'Baseline' ? tag(s, 'strong') : tag(s));
  return page({ title: t.code, scr: 'SCR-33', back: p === 'pm' ? { href: '#/pm/teams', label: 'Nhóm' } : { href: '#/sup/teams', label: 'Nhóm hướng dẫn' }, desc: t.name,
    body: `${p === 'sup' ? supTabs(params.id, 'reg') : ''}<div class="row mt4">${scenario('regSc', [['before', 'Tuần 6 · v1.2 chờ duyệt'], ['now', 'Hiện tại · đã baseline']], q.s === 'before' ? 'before' : 'now')}</div>
    <div class="grid mt6">
    ${noV1 ? section('Phiếu gốc v1.0', `<div class="stack" style="--gap:.75rem">${note('Nhóm chưa có phiếu gốc v1.0. Program Manager hoặc GVHD nạp bản đã đăng ký với Nhà trường — bản này không bao giờ sửa được.')}${field('File phiếu (.docx hoặc .pdf)', `<input class="input" type="file" style="padding-top:.375rem">`)}${field('Tính năng của phiếu', textarea({ rows: 4, ph: 'Mỗi dòng: mã · tên · Must/Should/Nice' }))}<div>${btn('Nạp phiếu v1.0', { act: 'sim', arg: 'Đã nạp phiếu v1.0 cho FA26SE119.' })}</div></div>`, { cls: 'c12', aside: 'FR-REG-01' }) : `
    ${section('Phiên bản', table([{ h: 'Bản', w: '4rem' }, 'Trạng thái', 'Lúc', 'Record of Changes'], versions.map(([v, s, at, rc]) => [fig(v), vt(s), fig(at), rc]), { caption: 'Phiên bản phiếu' }) + `<p class="xs muted mt2">Hạn chốt baseline của kỳ: ${fig('23:59 18/10/2026')}${before ? ' · còn 4 ngày' : ' · đã qua'}</p>`, { cls: 'c5' })}
    ${section(`v1.2 · Record of Changes`, `${table([{ h: 'Loại', w: '4rem' }, 'Mục', 'Thay đổi', 'Căn cứ'], [[tag('Sửa'), fig('F-07'), 'Hạ ưu tiên Must → Nice', fig('AI-R1-03')], [tag('Bỏ'), fig('UC-13'), 'Bỏ theo dõi vị trí thời gian thực', fig('AI-R1-03')], [tag('Thêm'), fig('F-08'), 'Thêm kiểm duyệt báo cáo vi phạm', 'Góp ý GVHD 03/10']], { caption: 'Record of Changes v1.2' })}
      ${before && p === 'sup' ? `<div class="stack mt6" style="--gap:.75rem"><p class="sub-h">Duyệt v1.2</p><div class="row">${btn('Duyệt', { act: 'regApprove' })}${confirmBox({ key: 'regReturn', label: 'Trả lại', consequence: 'v1.2 về Nháp để nhóm sửa. Nhận xét hiện cho cả nhóm.', reason: true, reasonLabel: 'Nhận xét (bắt buộc)', act: 'sim', arg: 'Đã trả lại v1.2 kèm nhận xét.' })}</div>
        ${ui('regApproved') ? confirmBox({ key: 'baseline', label: 'Chốt baseline v1.2', v: 'primary', consequence: 'v1.2 thành baseline: phạm vi đóng, nhóm không tạo phiên bản mới được nữa. Tính năng của baseline là cơ sở cho sổ use case và Hội đồng 1.1.', act: 'regBaseline' }) : `<p class="xs muted">Duyệt trước rồi mới chốt baseline.</p>`}</div>` : before ? readOnly('Program Manager xem phiếu; duyệt và chốt baseline là việc của GVHD.') : `<div class="mt4">${note('Đã chốt baseline v1.2 lúc 16:20 16/10/2026 — phạm vi đã đóng.', 'lock')}</div>`}`, { cls: 'c7', aside: 'FR-REG-04, 05' })}`}
    </div>` });
});
ACT['regApprove'] = () => { S.ui.regApproved = true; done('Đã duyệt v1.2. Có thể chốt baseline.'); };
ACT['regBaseline'] = () => { S.ui.regSc = 'now'; S.ui.regApproved = false; done('Đã chốt baseline v1.2. Phạm vi của nhóm đã đóng.'); };

// Ba nguồn nói gì về mức hoàn thành, so với ngưỡng B1 — cùng dữ liệu với sổ bên dưới.
function ucChart() {
  const live = S.d.useCases.filter((u) => u[4] !== 'Đã bỏ'), n = live.length;
  const row = (p, note, k) => ({ label: pillar(p, note), name: PILLAR_NAME[p], v: Math.round((k / n) * 100), disp: `${k}/${n}`, tone: k / n < 0.75 ? 'bad' : 't1', tip: `${PILLAR_NAME[p]} · ${note}: ${k}/${n} use case (${Math.round((k / n) * 100)}%)` });
  return barRows([row('internal', 'nhóm khai xong', live.filter((u) => u[4] === 'Đã xong').length), row('external', 'hội đồng demo đạt', live.filter((u) => u[6] === 'Đạt').length), row('industry', 'AI thấy trong code', live.filter((u) => u[7] === 'Thấy trong code').length)],
    { max: 100, label: 'Tỉ lệ use case hoàn thành theo ba nguồn', mark: { v: 75, label: 'Ngưỡng B1: hoàn thành ≥ 75% use case đăng ký', short: 'B1 ≥ 75%' } });
}
function ucLedger(o = {}) {
  const ucs = S.d.useCases.filter((u) => o.dropped || u[4] !== 'Đã bỏ');
  return ucChart() + '<div class="mt6"></div>' + table([...(o.confirm ? [{ h: 'Chọn', sr: true, w: '2rem' }] : []), 'Use case', { h: 'Tính năng', w: '6rem' }, { h: 'Trans.', num: true, w: '4rem' },
    { h: pillar('internal', 'nhóm khai'), hl: 'Internal · nhóm khai', w: '11rem' }, { h: pillar('external', 'hội đồng demo'), hl: 'External · hội đồng demo', w: '9rem' }, { h: pillar('industry', 'đọc code'), hl: 'Industry · đọc code', w: '9rem' }, { h: 'Kết luận', w: '10rem' }, ...(o.edit ? [{ h: 'Sửa', sr: true, w: '3rem' }] : [])],
  ucs.map((u) => {
    const [code, name, ft, tr, st, conf, demo, ai, why] = u;
    const contra = st === 'Đã xong' && demo === 'Không đạt';
    return { cls: st === 'Đã bỏ' ? 'dim' : '', cells: [
      ...(o.confirm ? [`<input type="checkbox" aria-label="Chọn ${code}" ${conf || st === 'Đã bỏ' ? 'disabled' : ''} style="accent-color:var(--foreground);width:1rem;height:1rem">`] : []),
      `<span class="figures m">${code}</span> ${name}${why ? `<span class="meta">Lý do bỏ: ${why}</span>` : ''}`,
      ft ? fig(ft) : tag('Chưa gắn', 'alert'), tr, `${st}<span class="meta">${conf ? 'GVHD đã xác nhận' : 'GVHD chưa xác nhận'}</span>`,
      contra ? `<span class="danger m">${demo}</span>` : demo, ai,
      contra ? tag('Demo mâu thuẫn', 'alert') : st === 'Đã xong' && demo === 'Đạt' ? tag('Hoàn thành', 'strong') : st === 'Đã xong' ? tag('Khai xong, chưa chứng minh') : missing('Chưa hoàn thành'),
      ...(o.edit ? [btn(`Sửa ${code}`, { v: 'ghost', icon: 'pencil', iconOnly: true, act: 'sim', arg: `Mở form sửa ${code} (mô phỏng). Mã không sửa được sau khi tạo.` })] : [])] };
  }), { caption: 'Sổ use case, ba nguồn mỗi use case', min: '900px', stack: true });
}
function wfTable() {
  return table(['Workflow', 'Use case', 'Actor', { h: 'Phút', num: true }, 'Nhánh ngoại lệ', 'Demo HĐ 1.1'], S.d.workflows.map((w) => [`<span class="figures m">${w.code}</span> ${w.name}`, `<span class="figures xs">${w.ucs.join(', ')}</span>`, w.actor, w.minutes, w.exception ? 'Có' : missing('Không'), w.result === 'Không đạt' ? `<span class="danger">${w.result}</span>` : w.result]), { caption: 'Demo workflow' });
}
function wfChecks() {
  return `<ul class="list tight">${[['Đạt', '4–7 workflow', '5 workflow'], ['Đạt', 'Có ít nhất một nhánh ngoại lệ', 'WF-03, WF-05'], ['Đạt', 'Phủ mọi main actor', 'Hành khách, Tài xế, Quản trị'], ['Đạt', 'Tổng 12–18 phút', '14 phút']].map(([s, d, det]) => `<li style="display:grid;grid-template-columns:5rem minmax(0,1fr);gap:1rem"><span>${tag(s)}</span><span>${d}<span class="block xs muted">${det}</span></span></li>`).join('')}</ul>`;
}
function contribChart() {
  return dumbbell(S.d.contributions.map((c) => ({ label: c.name, name: c.name, a: c.declared, b: c.commit })),
    { max: 40, tol: 5, unit: '%', ticks: [0, 10, 20, 30, 40], aLabel: 'Nhóm khai', bLabel: 'commit_share đo được', label: 'Phần đóng góp nhóm khai so với commit_share' });
}
function contribTable(o = {}) {
  return (o.hideInd ? '' : contribChart() + `<p class="xs muted mt2">Đỏ là chênh quá dung sai C4 (≤ 5 điểm %).</p><div class="mt6"></div>`) + table(['Sinh viên', { h: 'Nhóm khai %', num: true }, { h: pillar('industry', 'commit_share'), hl: 'Industry · commit_share', num: true, w: '9rem' }, { h: 'Chênh', num: true }],
    [...S.d.contributions.map((c) => { const diff = Math.abs(c.declared - c.commit); return [np(c.name, c.role), o.edit ? `<input class="input num" value="${c.declared}" aria-label="% của ${c.name}">` : fig(c.declared), o.hideInd ? missing('ẩn') : fig(c.commit + '%'), o.hideInd ? '—' : diff > 5 ? `<span class="danger figures">${diff}</span>` : fig(diff)]; }), { cls: 'total', cells: ['Tổng', fig('100'), o.hideInd ? '' : fig('100%'), ''] }], { caption: 'Bảng đóng góp tuần 1–8', stack: false });
}

route('/sup/teams/:id/declarations', { scr: 'SCR-34', title: 'Use case & đóng góp', who: ['sup'], read: ['pm', 'cnc'], assign: true }, ({ params, q, ro }) => {
  const t = teamName(params.id);
  const tab = ui('decTab', q.tab || 'uc');
  return page({ title: t.code, scr: 'SCR-34', back: { href: '#/sup/teams', label: 'Nhóm hướng dẫn' }, desc: `${t.name} · xác nhận lời nhóm khai trước khi niêm phong.`,
    body: `${supTabs(params.id, 'dec')}${ro ? '<div class="mt4">' + readOnly('Bạn xem với quyền chỉ đọc; xác nhận là việc của GVHD.') + '</div>' : ''}
    <div class="mt6">${tabs([{ label: 'Sổ use case', act: 'ui', arg: 'decTab|uc', on: tab === 'uc', cnt: 21 }, { label: 'Demo workflow', act: 'ui', arg: 'decTab|wf', on: tab === 'wf', cnt: 5 }, { label: 'Bảng đóng góp', act: 'ui', arg: 'decTab|contrib', on: tab === 'contrib' }], 'Mục cần xác nhận')}</div>
    <div class="mt6">${tab === 'uc' ? section('Sổ use case', `${ro ? '' : `<div class="row between"><span class="xs muted">1 use case chờ xác nhận · sổ khoá khi niêm phong Hội đồng 1.1</span><div class="row">${btn('Xác nhận đã chọn', { act: 'sim', arg: 'Đã xác nhận 1 use case.' })}${confirmBox({ key: 'ucall', label: 'Xác nhận tất cả', consequence: 'Xác nhận trạng thái nhóm khai của mọi use case chưa bị bỏ. Use case đã bỏ được bỏ qua — với chúng, hãy đọc lý do bỏ.', act: 'sim', arg: 'Đã xác nhận 21 use case.' })}</div></div><div class="mt4"></div>`}${ucLedger({ confirm: !ro })}`, { aside: 'FR-REG-07' })
    : tab === 'wf' ? section('Demo workflow', `${wfTable()}<div class="grid mt6"><div class="c7"><p class="sub-h">Điều kiện chốt</p><div class="mt2">${wfChecks()}</div></div><div class="c5">${note('Danh sách đã chốt lúc 10:15 02/11/2026 khi quyết định Review 2 công bố. Sửa sau khi chốt phải kèm ghi chú.', 'lock')}<div class="mt4">${ro ? '' : btn('Chốt danh sách', { dis: true, title: 'Danh sách đã được chốt' })}</div></div></div>`, { aside: 'FR-REG-09' })
    : section('Bảng đóng góp tuần 1–8', `${contribTable()}<div class="row mt4">${ro ? '' : btn('Xác nhận bảng đóng góp', { act: 'sim', arg: 'Đã xác nhận bảng đóng góp.' })}<span class="xs muted">Đã xác nhận lúc 16:20 30/10/2026. Chênh lệch lớn nhất 13 điểm % (Cao Minh Trí) — vượt ngưỡng C4.</span></div>`, { aside: 'FR-OBS-02' })}</div>` });
});

route('/sup/teams/:id/internal', { scr: 'SCR-35', title: 'Internal & OGA', who: ['sup'], assign: true }, ({ params, q }) => {
  const t = teamName(params.id);
  const sc = ui('intSc', q.s === 'before' ? 'before' : 'sealed');
  const ro = sc === 'sealed';
  const ints = S.d.claims.filter((c) => c.int && !c.int.includes('dẫn xuất'));
  return page({ title: t.code, scr: 'SCR-35', back: { href: '#/sup/teams', label: 'Nhóm hướng dẫn' }, desc: `${t.name} · Hội đồng 1.1.`,
    actions: select(['Hội đồng 1.1', 'Review 2', 'Review 1'], 'Hội đồng 1.1', { aria: 'Mốc' }),
    body: `${supTabs(params.id, 'int')}<div class="row mt4">${scenario('intSc', [['before', 'Trước niêm phong'], ['sealed', 'Đã niêm phong 08:00 24/11']], q.s === 'before' ? 'before' : 'sealed')}</div>
    ${ro ? `<div class="mt4">${note('<span class="m">Đánh giá Internal đã khoá.</span> Bộ minh chứng niêm phong lúc 08:00 24/11/2026 — GVHD không sửa được đánh giá của mình sau thời điểm này (BR-40), vì bạn đã xem dashboard phân tích suốt kỳ.', 'lock')}</div>` : ''}
    <div class="grid mt6">
    ${section('Đánh giá Internal', table([{ h: 'Mã', w: '3.5rem' }, 'Nhận định', 'Giá trị', 'Ghi chú'], ints.map((c) => [fig(c.code), c.name, c.type === 'Level' ? radios('int-' + c.code, ['Đạt', 'Cần sửa', 'Không đạt'], c.int, { dis: ro, aria: c.code }) : `<input class="input" style="width:12rem" value="${c.int}" ${ro ? 'disabled' : ''} aria-label="${c.code}">`, `<input class="input" ${ro ? 'disabled' : ''} placeholder="Tuỳ chọn" aria-label="Ghi chú ${c.code}">`]), { caption: 'Đánh giá Internal' })
      + (ro ? '' : `<div class="row mt4">${btn('Lưu đánh giá', { act: 'sim', arg: 'Đã lưu đánh giá Internal. Sửa được tới khi niêm phong.' })}<span class="xs muted">Niêm phong dự kiến 08:00 24/11/2026.</span></div>`), { cls: 'c12', aside: `FR-OBS-01 · ${ints.length} nhận định có nguồn Internal` })}
    ${section('Điểm OGA', barRows(Object.entries(S.d.ogaScores).map(([n, v]) => { const a = v.slice(0, 6).reduce((x, y) => x + y, 0) / 6; return { label: n, name: n, v: a, disp: a.toFixed(1).replace('.', ','), tone: a < 5 ? 'bad' : 't1', tip: `${n}: OGA hiện tại ${a.toFixed(2).replace('.', ',')} · thấp nhất R${v.indexOf(Math.min(...v.slice(0, 6))) + 1} = ${String(Math.min(...v.slice(0, 6))).replace('.', ',')}` }; }),
      { max: 10, label: 'OGA hiện tại theo sinh viên', mark: { v: 5, label: 'Ngưỡng S1: OGA hiện tại ≥ 5', short: 'S1 ≥ 5' } }) + '<div class="mt6"></div>' + table(['Sinh viên', ...S.d.oga.map((o) => ({ h: o.code, num: true })), { h: 'Hiện tại', num: true }], Object.entries(S.d.ogaScores).map(([n, sc2]) => {
      const avg = sc2.slice(0, 6).reduce((a, b) => a + b, 0) / 6;
      return [n, ...sc2.map((v, i) => (i === 6 ? `<input class="input num" placeholder="—" aria-label="${n} R7">` : `<input class="input num" value="${String(v).replace('.', ',')}" ${ro ? 'disabled' : ''} aria-label="${n} R${i + 1}">`)), avg < 5 ? `<span class="danger figures">${avg.toFixed(1).replace('.', ',')}</span>` : fig(avg.toFixed(1).replace('.', ','))];
    }), { caption: 'Điểm OGA', stack: false, min: '760px' }) + `<div class="row mt4">${btn('Lưu OGA', { act: 'sim', arg: 'Đã lưu OGA. Điều kiện cá nhân được tính lại.' })}<span class="xs muted">R1–R6 khoá cùng niêm phong Hội đồng 1.1; R7 nhập được tới Hội đồng 1.2. Đổi OGA thì điều kiện A3, B5, S1 tính lại.</span></div>`, { cls: 'c12', aside: 'FR-OBS-03 · thang 10' })}
    </div>` });
});

function analytics(o = {}) {
  const weeks = S.d.commitsByWeek.map((_, i) => 'T' + (i + 1));
  return `<div class="grid">
    ${section('Commit theo tuần', colsChart(S.d.commitsByWeek, weeks, 'Số commit mỗi tuần, tuần 1 tới 12', { unit: 'commit', ref: true }) + `<p class="xs muted mt2">Tuần 12 đang chạy (cột nhạt). Snapshot lúc niêm phong: ${fig('a41c9e2')} · ${fig('357 commit')} · ${fig('58 PR')}.</p>`, { cls: 'c7', aside: 'FR-ANL-03' })}
    ${section('Pull request', colsChart(S.d.prsByWeek, weeks, 'Số PR mỗi tuần, tuần 1 tới 12', { unit: 'PR' }) + '<div class="mt4"></div>' + dl([['Đã merge', fig('51')], ['Đang mở', fig('4')], ['Đóng không merge', fig('3')], ['Thời gian review trung vị', fig('6,5 giờ')], ['PR không có review', fig('9 / 58')]]), { cls: 'c5' })}
    ${section('Đóng góp theo sinh viên', contribChart() + '<div class="mt6"></div>' + table(['Sinh viên', 'GitHub', { h: 'Commit', num: true }, 'commit_share', { h: 'Dòng thêm', num: true }], S.d.contributions.map((c) => [c.name, c.name === 'Cao Minh Trí' ? `<span class="danger">chưa khai</span>` : fig(S.d.users.find((u) => u.name === c.name)?.gh || '—'), Math.round(357 * c.commit / 100), hbar(c.commit, c.commit + '%', c.commit < 5), fig((c.commit * 412).toLocaleString('vi-VN'))]), { caption: 'Đóng góp theo sinh viên' }) + `<p class="xs muted mt2">Commit không khớp GitHub username nào được gom vào "chưa xác định" (12 commit). Đây là số đo, không phải đánh giá — con người quyết định.</p>`, { cls: 'c7' })}
    ${section('Cảnh báo sớm', `<ul class="list">${[['Cao Minh Trí: commit_share 3% so với khai 16%', 'phát hiện 22/11/2026 · trước Hội đồng 1.1'], ['Tuần 12 giảm 34% so với trung bình 3 tuần trước', 'phát hiện 23/11/2026'], ['4 PR mở quá 5 ngày', 'phát hiện 24/11/2026']].map(([t, m]) => `<li><span class="block">${t}</span><span class="block xs muted">${m}</span></li>`).join('')}</ul>${o.cfg ? `<div class="mt4">${btn('Chỉnh ngưỡng cảnh báo', { v: 'sm', act: 'sim', arg: 'Ngưỡng cảnh báo do PM cấu hình theo mốc (mô phỏng).' })}</div>` : ''}`, { cls: 'c5', aside: 'FR-ANL-04' })}
  </div>`;
}
route('/sup/teams/:id/analytics', { scr: 'SCR-36', title: 'Phân tích repository', who: ['sup', 'pm'], assign: true }, ({ params, p }) => {
  const t = teamName(params.id);
  return page({ title: t.code, scr: 'SCR-36', back: { href: '#/sup/teams', label: 'Nhóm hướng dẫn' }, desc: `${t.name} · github.com/campusride-fa26/campusride · đồng bộ lần cuối 09:30 24/11/2026.`,
    body: `${p === 'sup' ? supTabs(params.id, 'anl') : ''}<div class="mt6">${note('GVHD xem dashboard suốt kỳ có chủ ý (formative). Vì vậy đánh giá Internal của bạn khoá sớm, lúc niêm phong.', 'info')}</div><div class="mt6">${analytics({ cfg: true })}</div>` });
});

/* ---------------- hội đồng ---------------- */
route('/cnc/sessions', { scr: 'SCR-40', title: 'Buổi hội đồng', who: ['cnc'], assign: true }, () => page({
  title: 'Buổi hội đồng', scr: 'SCR-40', desc: 'Các buổi bạn được xếp. Hồ sơ minh chứng mở sau khi bộ minh chứng niêm phong; phần Industry che tới khi hội đồng khoá đánh giá.',
  body: section('Hội đồng 1.1', table([{ h: 'Giờ', w: '9rem' }, 'Nhóm', 'Phòng', 'Vai của bạn', 'Hội đồng', 'Trạng thái', { h: 'Mở', w: '12rem' }], S.d.sessions.filter((s) => s.myRole).map((s) => [`${fig(s.time)}<span class="meta figures">${s.date}</span>`, `<span class="figures m">${s.team}</span>`, fig(s.room), s.myRole, `<span class="xs">${s.council.join(' · ')}</span>`, s.status === 'Đang mở' ? tag('Đang mở', 'strong') : tag(s.status), `<div class="row">${btn('Hồ sơ', { href: `#/cnc/sessions/${s.id}/dossier`, v: 'sm' })}${btn('Vào buổi', { href: `#/cnc/sessions/${s.id}`, v: 'sm' })}</div>`]), { caption: 'Buổi hội đồng' }), { aside: '3 buổi' }),
}));

route('/cnc/sessions/:id/dossier', { scr: 'SCR-41', title: 'Hồ sơ minh chứng', who: ['cnc'], read: ['sup'], assign: true }, ({ params }) => {
  const locked = !!S.ui.locked;
  return page({ title: 'Hồ sơ FA26SE108', scr: 'SCR-41', back: { href: '#/cnc/sessions', label: 'Buổi hội đồng' }, desc: 'CampusRide · Hội đồng 1.1 · sinh tự động sau niêm phong 08:00 24/11/2026.',
    actions: btn('Vào buổi', { href: `#/cnc/sessions/${params.id}`, icon: 'gavel' }),
    body: `<div class="grid">
    ${section('Bộ minh chứng', `${dl([['Niêm phong', `${fig('08:00 24/11/2026')} · ${tag('Chưa đủ', 'alert')} thiếu Report6`], ['Commit được chấm', fig('a41c9e2 · main · 23:58 21/11/2026')], ['Snapshot phân tích', fig('357 commit · 58 PR')]])}
      <div class="mt6 row gap3" style="align-items:flex-end"><div style="width:12rem">${field('Lọc theo tag', select(['Mọi tag', ...S.d.documents.map((d) => d.tag)], 'Mọi tag'))}</div></div>
      <div class="mt4">${table(['Tag', 'Tài liệu', { h: 'Bản', num: true }, 'Nộp bởi', { h: 'Tải', sr: true }], S.d.documents.map((d) => [`<span class="figures m">${d.tag}</span>`, `${d.name}<span class="meta figures">${d.size}</span>`, d.ver, np(d.by, d.at), btn('Tải xuống', { v: 'sm', icon: 'download', act: 'sim', arg: `Đã tải ${d.name} (mô phỏng). Lượt tải được ghi lại.` })]), { caption: 'Tài liệu đã niêm phong' })}</div>`, { cls: 'c7', aside: 'FR-EVD-02, 03' })}
    <div class="c5 stack" style="--gap:3rem">
    ${section('Phạm vi', dl([['Baseline', fig('v1.2 · 16/10/2026')], ['Use case', fig('21 · 1 đã bỏ')], ['Demo workflow đã chốt', fig('5 · 14 phút')], ['Mục cần xử lý Review 1–2', fig('7 · 4 đã xác nhận')]]) + `<div class="mt3">${btn('Ma trận truy vết', { href: '#/team/traceability', v: 'sm' })}</div>`, { aside: 'FR-REG-10' })}
    ${section('Bằng chứng Industry', locked ? `${dl([['commit_share chênh lớn nhất', fig('13 điểm % · Cao Minh Trí')], ['Quy tắc tag niêm phong', 'thiếu Report6'], ['AI', '3 phát hiện chờ hội đồng']])}` : gate('FORBIDDEN_BEFORE_JUDGMENT_LOCK', 'Che tới khi hội đồng khoá đánh giá', 'Hội đồng ghi đánh giá ban đầu độc lập trước; bằng chứng analytics và AI hiện ra sau khi Chủ tịch khoá đánh giá ở buổi (BR-31).'), { aside: pillar('industry') })}
    </div></div>` });
});
