// Khu Program Manager: kỳ & OGA, khung đánh giá, lịch sử tiêu chí, nhóm, chuỗi mốc, cấu hình mốc,
// phòng, lượt xếp lịch, bảng lịch, tiến độ, xuất dữ liệu, chuyển sang Hội đồng 2.

// Phân bố 6 nhóm theo từng chặng của mốc — cùng dữ liệu với bảng tiến độ bên dưới.
function progressChart() {
  const g = (label, n, tone, teams) => ({ label, n, tone, disp: `${n} nhóm · ${teams}` });
  const row = (label, parts) => ({ label, name: label, parts, disp: '6 nhóm', legend: true });
  return barRows([
    row('Slot Hội đồng 1.2', [g('Đủ 3 slot', 3, 't1', '101, 104, 112'), g('Chưa đủ', 3, 't3', '108, 115, 119')]),
    row('Minh chứng', [g('Đã niêm phong', 4, 't1', '101, 104, 108, 112'), g('Đã finalize', 1, 't2', '115'), g('Chưa nộp', 1, 'bad', '119')]),
    row('Buổi', [g('Đã họp', 2, 't1', '104, 112'), g('Đang họp', 1, 't2', '108'), g('Đã xếp', 3, 't3', '101, 115, 119')]),
    row('Quyết định', [g('Đã công bố', 1, 't1', '104'), g('Chờ duyệt', 1, 't2', '112'), g('Đang soạn', 1, 't3', '108'), g('Chưa có', 3, 't0', '101, 115, 119')]),
  ], { max: 6, label: 'Phân bố 6 nhóm theo chặng của Hội đồng 1.1' });
}
function progressTable() {
  const open108 = S.ui.locked ? claimCounts().Conflict : null; // chỉ biết sau khi hội đồng khoá đánh giá
  const rows = [
    ['FA26SE101', '3/3', 'Đã niêm phong', 'Đã xếp · 10:30 24/11', missing('Chưa có'), missing('—'), 0],
    ['FA26SE104', '3/3', 'Đã niêm phong', 'Đã họp 23/11', tag('Đã công bố', 'strong') + '<span class="meta">Đạt có chỉnh sửa</span>', '<span class="figures">01/12 · còn 7 ngày</span>', 0],
    ['FA26SE108', '1/3', `Đã niêm phong <span class="meta danger">thiếu Report6</span>`, 'Đang họp · P.502', missing('Đang soạn'), missing('—'), open108],
    ['FA26SE112', '3/3', 'Đã niêm phong', 'Đã họp 23/11', tag('Chờ duyệt'), missing('—'), 0],
    ['FA26SE115', '2/3', 'Đã finalize', 'Đã xếp · 13:00 25/11', missing('Chưa có'), missing('—'), 0],
    ['FA26SE119', '0/3', `<span class="danger">Chưa nộp</span>`, 'Đã xếp · 08:30 26/11', missing('Chưa có'), missing('—'), 0],
  ];
  return table(['Nhóm', { h: 'Slot HĐ 1.2', num: true }, 'Minh chứng HĐ 1.1', 'Buổi', 'Quyết định', 'Hạn chỉnh sửa', { h: 'Xung đột mở', num: true }],
    rows.map((r) => [`<span class="figures m">${r[0]}</span>`, ...r.slice(1, 6), r[6] === null ? missing('chưa khoá') : r[6] ? `<span class="danger figures">${r[6]}</span>` : fig('0')]), { caption: 'Tiến độ theo nhóm' });
}

route('/pm/terms', { scr: 'SCR-15', title: 'Kỳ học & OGA', who: ['pm'] }, () => {
  const total = S.d.oga.reduce((a, o) => a + o.weight, 0);
  return page({ title: 'Kỳ học & OGA', scr: 'SCR-15', desc: 'Kỳ, hạn chốt baseline và các phần điểm OGA. Đổi OGA sau khi GVHD đã nhập điểm thì không xoá được phần đã có điểm.', body: `<div class="grid">
    ${section('Kỳ học', table(['Mã', 'Tên', 'Thời gian', 'Hạn chốt baseline', { h: 'Nhóm', num: true }, 'Trạng thái'], S.d.terms.map((t) => [`<span class="figures m">${t.code}</span>`, t.name, fig(`${t.start} – ${t.end}`), t.baseline === 'Chưa đặt' ? missing('Chưa đặt') : fig(t.baseline), t.teams, t.status === 'Đang diễn ra' ? tag(t.status, 'strong') : tag(t.status)]), { caption: 'Kỳ học' }), { cls: 'c7', aside: '3 kỳ' })}
    ${section('Tạo kỳ', `<form data-sub="term" class="cols2">${field('Mã kỳ', input({ name: 'code', value: 'SP27', req: true }))}${field('Tên', input({ name: 'name', value: 'Spring 2027' }))}${field('Bắt đầu', input({ type: 'date', value: '2027-01-04' }))}${field('Kết thúc', input({ type: 'date', value: '2027-04-24' }))}${field('Hạn chốt baseline (giờ Việt Nam)', input({ type: 'datetime-local' }), 'Để trống thì nhóm chưa chốt baseline được', 'span2')}<div>${btn('Lưu kỳ', { type: 'submit' })}</div></form>`, { cls: 'c5' })}
    ${section('Phần điểm OGA · Fall 2026', `${table([{ h: 'Mã', w: '3.5rem' }, 'Phần', 'Nhập được tới', { h: 'Trọng số %', num: true }], [...S.d.oga.map((o) => [fig(o.code), o.name, o.until, `<input class="input num" value="${o.weight}" aria-label="Trọng số ${o.code}">`]), { cls: 'total', cells: ['', 'Tổng', '', total === 100 ? fig('100') : `<span class="danger">${total}</span>`] }], { caption: 'Phần điểm OGA', stack: false })}
      <div class="row mt4">${btn('Lưu OGA', { act: 'sim', arg: 'Đã lưu bảy phần OGA của Fall 2026.' })}<span class="xs muted">Tổng trọng số phải bằng 100. Điểm dưới 2/10 ở bất kỳ phần nào là chặn A3 ở Hội đồng 1.1.</span></div>`, { cls: 'c12', aside: 'FR-ACD-07' })}
    </div>` });
});
SUB['term'] = () => done('Đã tạo kỳ Spring 2027 ở trạng thái Sắp tới.');

/* ---------------- khung đánh giá ---------------- */
const FWS = [
  { id: 1, code: 'SE-REVIEW-1', v: 1, type: 'Review phạm vi', status: 'Published', claims: 12, used: 'Review 1 · FA26', at: '10:00 01/09/2026' },
  { id: 2, code: 'SE-REVIEW-2', v: 1, type: 'Review thiết kế', status: 'Published', claims: 13, used: 'Review 2 · FA26', at: '10:00 01/09/2026' },
  { id: 3, code: 'SE-COMMITTEE-1.1', v: 1, type: 'Hội đồng xét điều kiện', status: 'Published', claims: 25, used: 'Hội đồng 1.1 · FA26, SU26', at: '10:00 01/09/2026' },
  { id: 4, code: 'SE-COMMITTEE-1.1', v: 2, type: 'Hội đồng xét điều kiện', status: 'Draft', claims: 25, used: null, at: null },
  { id: 5, code: 'SE-DEFENSE-1.2', v: 1, type: 'Hội đồng bảo vệ', status: 'Draft', claims: 0, comps: 4, used: null, at: null },
];
route('/pm/frameworks', { scr: 'SCR-17', title: 'Khung đánh giá', who: ['pm'] }, () => page({
  title: 'Khung đánh giá', scr: 'SCR-17', desc: 'Mỗi loại mốc dùng một khung: danh sách nhận định, nguồn bằng chứng, ngưỡng và mức trần. Khung đã Published là chỉ đọc — muốn sửa thì tạo phiên bản mới.',
  actions: btn('Tạo khung mới', { icon: 'plus', act: 'sim', arg: 'Đã tạo khung nháp mới (mô phỏng).' }),
  body: `${note('Ba khung đầu được nạp bởi seeder lúc deploy (FR-FWK-06) ở trạng thái Nháp; PM đã rà và publish ngày 01/09/2026. Khung SE-DEFENSE-1.2 chờ GVHD chốt bộ thành phần điểm (SRS §5.3 #3).', 'database')}
    <div class="mt6">${section('Khung', table(['Khung', 'Loại mốc', { h: 'Nhận định', num: true }, 'Trạng thái', 'Đang dùng ở', { h: 'Thao tác', w: '22rem' }], FWS.map((f) => [
      `<a class="plain figures m" href="#/pm/frameworks/${f.id}">${f.code} v${f.v}</a>`, f.type, f.comps ? `${f.comps} t.phần điểm` : f.claims,
      f.status === 'Published' ? tag('Published', 'strong') + `<span class="meta figures">${f.at}</span>` : tag('Nháp'), f.used || missing('Chưa mốc nào'),
      `<div class="row">${btn('Mở', { href: `#/pm/frameworks/${f.id}`, v: 'sm' })}${f.status === 'Published' ? btn('Tạo phiên bản mới', { v: 'sm', act: 'sim', arg: `Đã tạo ${f.code} v${f.v + 1} ở Nháp, chép nguyên nhận định của v${f.v}.` }) + btn('Lịch sử', { href: `#/frameworks/${f.id}/history`, v: 'sm' }) : confirmBox({ key: 'pub' + f.id, label: 'Publish', dis: f.id === 5, title: f.id === 5 ? 'Khung chưa có thành phần điểm nào được chốt' : null, consequence: `Kiểm trước khi publish: ${f.claims} nhận định đều có ít nhất một nguồn, mọi CheckKey có trong danh mục, tổng trọng số = 100. Sau khi publish khung chỉ đọc vĩnh viễn.`, act: 'sim', arg: `Đã publish ${f.code} v${f.v}. Mốc có thể chọn khung này.` })}</div>`]), { caption: 'Khung đánh giá' }), { aside: '5 khung' })}</div>`,
}));

route('/pm/frameworks/:id', { scr: 'SCR-18', title: 'Sửa khung', who: ['pm'] }, ({ params }) => {
  const f = FWS.find((x) => x.id === +params.id) || FWS[3];
  const ro = f.status === 'Published';
  const defense = f.id === 5;
  const sel = ui('fclaim', 'B1');
  const c = S.d.claims.find((x) => x.code === sel) || S.d.claims[3];
  const body = defense ? section('Thành phần điểm', `${table(['Mã', 'Tên', { h: 'Điểm tối đa', num: true }, { h: 'Trọng số %', num: true }, 'Phạm vi', { h: 'Điểm sàn', num: true }], [
      ['P1', 'Trình bày', '10', '20', 'Nhóm', '4'], ['P2', 'Demo sản phẩm', '10', '35', 'Nhóm', '5'], ['P3', 'Hỏi đáp', '10', '30', 'Cá nhân', '4'], ['P4', 'Chất lượng tài liệu', '10', '15', 'Nhóm', '—'],
      { cls: 'total', cells: ['', 'Tổng', '', '100', '', ''] }].map((r) => (Array.isArray(r) ? r.map((x, i) => (i === 0 ? fig(x) : x)) : r)), { caption: 'Thành phần điểm' })}
      <div class="cols3 mt4">${field('Ngưỡng điểm tổng để Đạt', input({ value: '5,0', cls: 'figures' }))}</div>
      <div class="mt4">${note('Bộ thành phần trên là đề xuất của nhóm phát triển — chờ GVHD chốt (SRS §5.3 #3). Đổi là sửa dữ liệu, không deploy lại.')}</div>`, { aside: 'Hội đồng 1.2 · ma trận điểm' })
    : `<div class="grid">
    ${section('Nhận định', table([{ h: 'Mã', w: '3.5rem' }, 'Nhận định', 'Kiểu', 'Mức trần', 'Nguồn'], S.d.claims.map((x) => ({ cls: 'clickable ' + (x.code === sel ? 'sel' : ''), attrs: ` data-act="ui" data-arg="fclaim|${x.code}" tabindex="0"`, cells: [`<span class="figures m">${x.code}</span>`, `${x.name}${x.critical ? '<span class="meta">trọng yếu</span>' : ''}`, x.type, `<span class="xs">${x.ceiling}</span>`, `<span class="xs muted">${[x.int && 'Int', x.ext && 'Ext', x.ind && 'Ind'].filter(Boolean).join(' · ')}</span>`] })), { caption: 'Nhận định của khung' }), { cls: 'c7', aside: `${S.d.claims.length} nhận định` })}
    <div class="c5 stack" style="--gap:3rem">
    ${section(`${c.code} · định nghĩa`, `<fieldset ${ro ? 'disabled' : ''} class="stack" style="--gap:.75rem">${field('Nhận định', input({ value: c.name }))}
      <div class="cols2">${field('Kiểu giá trị', select(['Level', 'YesNo', 'Number'], c.type))}${field('Phạm vi đánh giá', select(['Nhóm', 'Cá nhân → Nhóm', 'Cá nhân → SV'], c.scope))}
      ${field('Toán tử & ngưỡng', input({ value: c.code === 'B1' ? '≥ 75%' : c.code === 'C4' ? 'chênh ≤ 5 điểm %' : '= Đạt' }))}${field('Dung sai giữa nguồn', input({ value: c.tol || '0' }))}
      ${field('Mức trần khi không đạt', select(['PassWithRevisions', 'RetakeDefense2', 'Redo'], c.ceiling.includes('Redo') ? 'Redo' : c.ceiling.includes('Retake') ? 'RetakeDefense2' : 'PassWithRevisions'))}${field('Trọng yếu', select(['Không', 'Có'], c.critical ? 'Có' : 'Không'))}</div></fieldset>`, { aside: 'FR-FWK-01' })}
    ${section('Nguồn bằng chứng', table(['Trụ', 'Cách lấy', 'Bắt buộc'], [
      [pillar('internal'), c.int ? (c.int.includes('dẫn xuất') ? `Dẫn xuất · ${fig('oga.min_component')}` : 'GVHD ghi tay') : missing('Không dùng'), c.int ? 'Có' : '—'],
      [pillar('external'), c.ext ? 'Hội đồng ghi tay' : missing('Không dùng'), c.ext ? 'Có' : '—'],
      [pillar('industry'), c.ind ? fig(c.ind.startsWith('AI') ? 'ai.usecase_implemented' : c.ind.startsWith('Quy tắc') ? 'rule.sealed_has_tags' : 'metric.commit_share') : missing('Không dùng'), c.ind ? 'Không' : '—'],
    ], { caption: 'Nguồn bằng chứng', stack: false }) + (ro ? '' : `<div class="mt3">${btn('Thêm nguồn', { v: 'sm', icon: 'plus', act: 'sim', arg: 'Đã thêm nguồn (mô phỏng).' })}</div>`), { aside: 'FR-FWK-02' })}
    ${section('Chuẩn tham chiếu', `<ul class="list tight"><li>${fig('ISO/IEC/IEEE 29148:2018')} §5.2.5 — yêu cầu kiểm chứng được</li><li>${fig('SWEBOK v4')} ch.1 — Software Requirements</li><li>${fig('Syllabus SEP490')} §6 — điều kiện bảo vệ</li></ul>${ro ? '' : `<div class="mt3">${btn('Neo thêm chuẩn', { v: 'sm', icon: 'plus', act: 'sim', arg: 'Đã neo chuẩn (mô phỏng).' })}</div>`}`, { aside: 'FR-FWK-03' })}
    </div></div>`;
  return page({ title: `${f.code} v${f.v}`, scr: 'SCR-18', back: { href: '#/pm/frameworks', label: 'Khung đánh giá' }, desc: `${f.type} · ${f.status === 'Published' ? 'Published — chỉ đọc' : 'Nháp — sửa được'}`,
    actions: ro ? btn('Lịch sử tiêu chí', { href: `#/frameworks/${f.id}/history`, icon: 'history' }) : `${btn('Lưu', { act: 'sim', arg: 'Đã lưu khung nháp.' })}`,
    body: (ro ? readOnly('Khung đã Published. Dùng "Tạo phiên bản mới" ở danh sách khung để sửa — kết quả cũ vẫn giải thích được bằng bản này.') + '<div class="mt6"></div>' : '') + body });
});

route('/frameworks/:id/history', { scr: 'SCR-19', title: 'Lịch sử tiêu chí', who: ['pm', 'sup', 'cnc'] }, () => page({
  title: 'Lịch sử tiêu chí', scr: 'SCR-19', desc: 'SE-COMMITTEE-1.1 qua các phiên bản: nhận định nào đổi, đổi gì, và quyết định nào đã dùng bản nào.', back: S.persona === 'pm' ? { href: '#/pm/frameworks', label: 'Khung đánh giá' } : null,
  body: `<div class="grid">
    ${section('Phiên bản', `<ol class="list">${[['v2', 'Nháp', 'chưa publish · tạo 10:12 20/11/2026', 'Chưa quyết định nào'], ['v1', 'Published', '10:00 01/09/2026', '14 quyết định · SU26 (9), FA26 (5)']].map(([v, s, at, used]) => `<li class="row between"><span>${np(`SE-COMMITTEE-1.1 ${v}`, at)}</span><span class="row">${s === 'Published' ? tag(s, 'strong') : tag(s)}<span class="xs muted">${used}</span></span></li>`).join('')}</ol>`, { cls: 'c5' })}
    ${section('Khác nhau giữa v1 và v2', table([{ h: 'Mã', w: '3.5rem' }, 'Thay đổi', 'v1', 'v2'], [
      [fig('A1'), 'Mức trần', 'Redo', 'RetakeDefense2'], [fig('A2'), 'Mức trần', 'Redo', 'RetakeDefense2'],
      [fig('C4'), 'Ngưỡng', 'chênh ≤ 5 điểm %', 'chênh ≤ 10 điểm %'], [fig('C1a'), 'CheckKey nguồn Industry', fig('rule.sealed_has_tags'), fig('rule.sealed_has_required_tags')],
    ], { caption: 'Khác biệt giữa hai phiên bản' }) + `<p class="xs muted mt2">v2 theo syllabus SEP490 cho A1/A2 (SRS §5.3 #2). Quyết định đã công bố giữ nguyên v1.</p>`, { cls: 'c7' })}
    ${section('Quyết định đã dùng v1 ở Fall 2026', table(['Nhóm', 'Mốc', 'Kết luận', 'Công bố'], [[fig('FA26SE104'), 'Hội đồng 1.1', 'Đạt có chỉnh sửa', fig('17:42 23/11/2026')], [fig('FA26SE112'), 'Hội đồng 1.1', missing('Chờ duyệt'), missing('—')]], { caption: 'Quyết định dùng v1' }), { cls: 'c12' })}
    </div>`,
}));

/* ---------------- nhóm ---------------- */
route('/pm/teams', { scr: 'SCR-21', title: 'Nhóm', who: ['pm'] }, () => page({
  title: 'Nhóm', scr: 'SCR-21', desc: 'Nhóm của kỳ Fall 2026, thành viên và GVHD. Thành phần nhóm khoá khi một mốc rời trạng thái Nháp.',
  actions: `${select(['Fall 2026', 'Summer 2026'], 'Fall 2026', { aria: 'Kỳ' })}${btn('Tạo nhóm', { icon: 'plus', act: 'toggle', arg: 'newTeam' })}`,
  body: `${ui('newTeam') ? section('Tạo nhóm thủ công', `<form data-sub="team" class="cols3">${field('Mã đề tài', input({ name: 'code', ph: 'FA26SE122', req: true }))}${field('Tên đề tài', input({ name: 'name', req: true }), null, 'span2')}${field('Leader', select(['Chọn sinh viên đã import', 'Lại Thế Anh', 'Ninh Hồng Nhung']), 'Đúng một leader')}${field('Thành viên', input({ ph: 'MSSV, cách nhau dấu phẩy' }), '4–5 người cả leader')}${field('GVHD chính', select(['Chọn giảng viên', ...S.d.lecturers.map((l) => l.name)]), 'Tối đa 2 GVHD')}<div class="row">${btn('Tạo nhóm', { type: 'submit' })}${btn('Huỷ', { act: 'toggle', arg: 'newTeam' })}</div></form>`) + '<div class="mt6"></div>' : ''}
    ${problem('Thành phần nhóm đã khoá: Review 1 rời trạng thái Nháp lúc 08:00 21/09/2026. Chỉ gán được GVHD còn thiếu.', 'TEAM_COMPOSITION_LOCKED')}
    <div class="mt6">${section('Nhóm', table(['Mã', 'Đề tài', 'Leader', { h: 'SV', num: true }, 'GVHD', 'Trạng thái', { h: 'Xem', sr: true }], S.d.teams.map((t) => [
      `<span class="figures m">${t.code}</span>`, t.name, t.members.find((m) => m[1])?.[0] || `<span class="danger">Chưa có leader</span>`, t.members.length,
      t.sup.length ? t.sup.join(', ') : tag('Chưa có GVHD', 'alert'), tag(t.status),
      t.sup.length ? btn('Phiếu', { href: `#/sup/teams/${t.code}/registration`, v: 'sm' }) : btn('Gán GVHD', { v: 'sm', act: 'sim', arg: `Đã gán GVHD cho ${t.code} (mô phỏng).` })]), { caption: 'Nhóm của kỳ' }), { aside: '6 nhóm · 27 sinh viên' })}</div>`,
}));
SUB['team'] = () => { S.ui.newTeam = false; done('Đã tạo nhóm (mô phỏng).'); };

/* ---------------- chuỗi mốc ---------------- */
route('/pm/milestones', { scr: 'SCR-22', title: 'Chuỗi mốc', who: ['pm'] }, () => page({
  title: 'Chuỗi mốc', scr: 'SCR-22', desc: 'Năm mốc của Fall 2026 theo thứ tự. Cùng một quy trình cho mọi mốc; khác nhau ở khung, vai hội đồng, tài liệu bắt buộc và cách ra kết quả.',
  actions: btn('Thêm mốc', { icon: 'plus', act: 'sim', arg: 'Đã thêm mốc nháp (mô phỏng).' }),
  body: `<div class="grid">
    ${section('Fall 2026', table([{ h: '#', num: true, w: '2.5rem' }, 'Mốc', 'Loại · cách ra kết quả', 'Khung', 'Ngày', 'Trạng thái', { h: 'Mở', sr: true }], S.d.milestones.map((m) => [
      m.seq, `<a class="plain m" href="#/pm/milestones/${m.id}">${m.name}</a>`, `${m.type}<span class="meta">${m.mode}</span>`, m.fw ? fig(m.fw) : `<span class="muted">dùng khung của mốc nguồn (${m.source})</span>`, fig(m.dates),
      m.status === 'Đang đánh giá' ? tag(m.status, 'strong') : tag(m.status), btn('Cấu hình', { href: `#/pm/milestones/${m.id}`, v: 'sm' })]), { caption: 'Chuỗi mốc' }), { cls: 'c12', aside: '5 mốc' })}
    ${section('Clone chuỗi mốc từ kỳ trước', `<div class="stack" style="--gap:.75rem"><div class="cols2">${field('Từ kỳ', select(['Fall 2026', 'Summer 2026'], 'Fall 2026'))}${field('Sang kỳ', select(['Spring 2027'], 'Spring 2027'), 'Kỳ đích chưa có mốc nào')}</div>
      <p class="muted">Sẽ chép 5 mốc kèm khung, vai hội đồng, chính sách phản biện, tài liệu bắt buộc và các hạn tương đối. Không chép slot, lịch, minh chứng hay quyết định.</p>
      ${confirmBox({ key: 'clone', label: 'Clone sang Spring 2027', icon: 'copy', consequence: 'Tạo 5 mốc ở trạng thái Nháp cho Spring 2027. Ngày cụ thể để trống — bạn đặt lại ở từng mốc.', act: 'sim', arg: 'Đã clone 5 mốc sang Spring 2027 ở trạng thái Nháp.' })}</div>`, { cls: 'c7', aside: 'FR-ACD-09' })}
    ${section('Kết quả mốc trước nuôi mốc sau', `<ul class="list tight"><li>Review 1 → Review 2: mục cần xử lý, ít nhất một phản biện cũ</li><li>Review 2 → Hội đồng 1.1: danh sách demo workflow đã chốt</li><li>Hội đồng 1.1 → 1.2: nhóm Đạt hoặc Đạt có chỉnh sửa đã hoàn thành</li><li>Hội đồng 1.1, 1.2 → Hội đồng 2: hạng mục không đạt kèm phiên bản khung</li></ul>`, { cls: 'c5' })}
    </div>`,
}));

route('/pm/milestones/:id', { scr: 'SCR-23', title: 'Cấu hình mốc', who: ['pm'] }, ({ params }) => {
  const m = S.d.milestones.find((x) => x.id === +params.id) || S.d.milestones[3];
  const at = S.d.roundStatuses.indexOf(ui('mstat' + m.id, m.status));
  const locked = at > 1;
  const next = S.d.roundStatuses[at + 1];
  const checks = m.id === 4 ? [['Đạt', 'Khung SE-DEFENSE-1.2 v1 đã Published', 'Khung đang ở Nháp', 'Chưa đạt'], ['Đạt', 'Mọi nhóm đã đăng ký đủ 3 slot', '4/6 nhóm đủ', 'Chưa đạt'], ['Đạt', 'Đã qua hạn đăng ký slot', 'Hạn 23:59 28/11/2026', 'Chưa đạt'], ['Chưa kiểm được', 'Giảng viên đã khai lịch rảnh', 'chờ FR-SCH-03, không chặn bước chuyển', 'Chưa kiểm được']] :
    [['Đạt', 'Mọi lượt review đã đóng', '4/6 đã đóng', 'Chưa đạt'], ['Đạt', 'Mọi quyết định đã công bố', '1/6', 'Chưa đạt'], ['Đạt', 'Không còn xung đột mở ở nhận định bắt buộc', '3 xung đột ở FA26SE108', 'Chưa đạt']];
  return page({ title: m.name, scr: 'SCR-23', back: { href: '#/pm/milestones', label: 'Chuỗi mốc' }, desc: `${m.type} · ${m.mode} · thứ tự ${fig(m.seq)} · ${m.fw ? fig(m.fw) : '<span class="muted">không dùng khung riêng</span>'}`, body: `<div class="grid">
    ${section('Vòng đời', `${ladder(S.d.roundStatuses, at)}
      ${at < 5 ? `<div class="stack mt6" style="--gap:.75rem"><p class="m">Chuyển sang ${next}<span class="muted" style="font-weight:400"> — còn điều kiện chưa đạt</span></p>
      <ul class="list tight">${checks.map(([, d, det, s]) => `<li style="display:grid;grid-template-columns:8rem minmax(0,1fr);gap:1rem"><span>${s === 'Chưa đạt' ? tag(s, 'alert') : tag(s)}</span><span>${d}<span class="block xs muted">${det}</span></span></li>`).join('')}</ul>
      <div class="row">${btn(`Chuyển sang ${next}`, { v: 'primary', dis: true, title: 'Còn điều kiện chưa đạt' })}${at > 0 ? confirmBox({ key: 'rollback', label: 'Quay lui về Nháp', consequence: 'Mốc về Nháp để sửa cấu hình. Slot đã đăng ký được giữ. Lý do được ghi vào audit log.', reason: true, reasonLabel: 'Lý do quay lui', act: 'rollback', arg: m.id }) : ''}</div>
      <p class="xs muted">Mỗi lần chỉ đi một bước. Điều kiện "Chưa kiểm được" được ghi lại khi chuyển nhưng không chặn.</p></div>` : note('Mốc đã đóng — chỉ đọc. Đây là trạng thái cuối.', 'lock')}`, { cls: 'c12', aside: S.d.roundStatuses[at] })}
    ${section('Cấu hình', `${locked ? note('Mốc đã qua giai đoạn đăng ký slot — cấu hình chỉ đọc.', 'lock') + '<div class="mt4"></div>' : ''}<fieldset ${locked ? 'disabled' : ''} class="cols2">
      ${field('Tên mốc', input({ value: m.name }))}${field('Thứ tự', input({ type: 'number', value: m.seq, cls: 'figures' }))}
      ${field('Cách ra kết quả', select(['Không ra kết quả', 'Trần nhận định', 'Ma trận điểm'], m.mode))}${field('Chính sách phản biện', select(['Tự do', 'Giữ ít nhất một phản biện cũ', 'Toàn bộ phản biện mới'], m.policy))}
      ${m.fw ? field('Khung đánh giá', select([m.fw, 'SE-COMMITTEE-1.1 v2 (Nháp)'], m.fw), 'Chỉ chọn được khung Published cùng loại mốc') : field('Mốc nguồn', select(['Hội đồng 1.1', 'Hội đồng 1.2'], m.source), 'Mốc bảo vệ lần 2 dùng khung của quyết định nguồn')}
      ${field('Hạn đăng ký slot (giờ Việt Nam)', input({ type: 'datetime-local', value: '2026-11-28T23:59' }), 'Xoá trống để gỡ hạn')}
      ${field('Số slot mỗi nhóm phải đăng ký', input({ type: 'number', value: 3, cls: 'figures' }))}${field('Số nhóm mỗi slot hội đồng', input({ type: 'number', value: 1, cls: 'figures' }))}
      ${field('Tối đa buổi mỗi giảng viên', input({ type: 'number', value: 4, cls: 'figures' }), 'Để trống = không giới hạn')}${field('Chốt minh chứng trước buổi (giờ)', input({ type: 'number', value: 12, cls: 'figures' }))}
      ${field('Công bố quyết định trong (giờ)', input({ type: 'number', value: 48, cls: 'figures' }))}</fieldset>
      ${locked ? '' : `<div class="mt4">${btn('Lưu cấu hình', { act: 'sim', arg: 'Đã lưu cấu hình mốc.' })}</div>`}`, { cls: 'c7', aside: 'FR-ACD-04' })}
    <div class="c5 stack" style="--gap:3rem">
    ${section('Thành phần hội đồng', `<fieldset ${locked ? 'disabled' : ''} class="cols3">${field('Chủ tịch', input({ type: 'number', value: m.id <= 2 ? 0 : 1, cls: 'figures' }))}${field('Phản biện', input({ type: 'number', value: m.id <= 2 ? 2 : 1, cls: 'figures' }))}${field('Thư ký', input({ type: 'number', value: m.id <= 2 ? 0 : 1, cls: 'figures' }))}</fieldset><p class="xs muted mt2">Để 0 nếu hội đồng không có vai đó. Thành phần chính thức chờ GVHD chốt (SRS §5.3 #1).</p>${locked ? '' : `<div class="mt3">${btn('Lưu thành phần hội đồng', { act: 'sim', arg: 'Đã lưu thành phần hội đồng.' })}</div>`}`)}
    ${section('Tài liệu bắt buộc', `<fieldset ${locked ? 'disabled' : ''} class="cols2">${S.d.tags.filter((t) => t.active).map((t) => check(`<span class="figures m">${t.code}</span>`, { on: m.id === 3 ? !['Report7'].includes(t.code) : m.id === 4 ? t.code === 'Slide' : false })).join('')}</fieldset><p class="xs muted mt2">Thiếu tag bắt buộc lúc niêm phong thì bộ minh chứng bị ghi "chưa đủ" — vẫn được xếp lịch và họp.</p>${locked ? '' : `<div class="mt3">${btn('Lưu tài liệu bắt buộc', { act: 'sim', arg: 'Đã lưu tài liệu bắt buộc.' })}</div>`}`, { aside: 'tag minh chứng' })}
    </div></div>` });
});
ACT['rollback'] = (id) => { S.ui['mstat' + id] = 'Nháp'; done('Đã quay mốc về Nháp. Lý do đã ghi vào audit log.'); };

/* ---------------- phòng & xếp lịch ---------------- */
route('/pm/rooms', { scr: 'SCR-24', title: 'Phòng', who: ['pm'] }, () => page({
  title: 'Phòng', scr: 'SCR-24', desc: 'Phòng dùng cho buổi hội đồng. Phòng tắt không được gán ở pha 2; buổi đã gán giữ nguyên.',
  body: `<div class="grid">${section('Phòng', table(['Phòng', 'Toà', { h: 'Sức chứa', num: true }, 'Máy chiếu', 'Trạng thái', { h: 'Sửa', sr: true }], S.d.rooms.map((r) => ({ cls: r.active ? '' : 'dim', cells: [`<span class="figures m">${r.code}</span>`, r.building, r.capacity, r.projector ? 'Có' : missing('Không'), r.active ? tag('Dùng được') : tag('Tạm tắt'), btn(r.active ? 'Tắt' : 'Bật', { v: 'sm', act: 'sim', arg: `Đã ${r.active ? 'tắt' : 'bật'} phòng ${r.code}.` })] })), { caption: 'Phòng' }), { cls: 'c7', aside: '5 phòng' })}
  ${section('Thêm phòng', `<form data-sub="room" class="cols2">${field('Mã phòng', input({ name: 'code', req: true, ph: 'P.602' }))}${field('Toà', input({ name: 'b', value: 'Alpha' }))}${field('Sức chứa', input({ type: 'number', name: 'cap', value: 30, cls: 'figures' }))}<div style="align-self:end">${check('Có máy chiếu', { on: true })}</div><div>${btn('Thêm phòng', { type: 'submit', icon: 'plus' })}</div></form>`, { cls: 'c5' })}</div>`,
}));
SUB['room'] = (f) => { S.d.rooms.push({ code: esc(f.get('code')), building: esc(f.get('b')), capacity: +f.get('cap'), projector: true, active: true }); done(`Đã thêm phòng ${esc(f.get('code'))}.`); };

route('/pm/schedule', { scr: 'SCR-25', title: 'Lượt xếp lịch', who: ['pm'] }, () => {
  const step = ui('schStep', 3);
  const [a, b] = [S.d.scheduleRuns[0], S.d.scheduleRuns[1]];
  const steps = ['Sinh slot', 'Thu lịch rảnh', 'Xếp pha 1', 'Gán phòng pha 2', 'Công bố'];
  return page({ title: 'Lượt xếp lịch', scr: 'SCR-25', desc: 'Hội đồng 1.2 · 07–11/12/2026. Xếp hội đồng và giờ trước (pha 1), rồi gán phòng (pha 2), rồi công bố cho mọi người.',
    actions: select(['Hội đồng 1.2', 'Hội đồng 1.1 (đã công bố)'], 'Hội đồng 1.2', { aria: 'Mốc' }),
    body: `<div class="grid">
      ${section('Các bước', ladder(steps, step - 1, 'Các bước xếp lịch'), { cls: 'c12' })}
      ${section('Slot', `${dl([['Khuôn', 'Mặc định 8 slot · 45 phút'], ['Ngày', S.d.reviewDays.join(' · ')], ['Đã sinh', fig('40 slot · 17:00 23/11/2026')]])}<div class="row mt4">${btn('Sinh lại slot', { icon: 'refresh-cw', act: 'sim', arg: 'Đã sinh lại 40 slot từ khuôn. Lịch rảnh đã khai được giữ theo giờ.' })}</div>`, { cls: 'c6', aside: 'FR-SCH-02' })}
      ${section('Lịch rảnh đã thu', `<div class="stack" style="--gap:.75rem"><div><p class="row between"><span>Giảng viên</span><span class="figures">7 / 9</span></p>${hbar(78, '78%')}</div><div><p class="row between"><span>Nhóm đủ 3 slot</span><span class="figures">4 / 6</span></p>${hbar(67, '67%')}</div><p class="xs muted">Chưa khai: Lê Văn Phúc, Vũ Khánh Linh · FA26SE108 (1/3), FA26SE119 (0/3). Xếp lịch vẫn chạy được — người chưa khai coi như rảnh mọi slot.</p></div>`, { cls: 'c6', aside: 'FR-SCH-03, 04' })}
      ${section('Lần chạy pha 1', `${table(['Lần', 'Lúc', { h: 'Nhóm xếp được', num: true }, { h: 'Tải tối đa / GV', num: true }, { h: 'Vi phạm chính sách', num: true }, { h: 'Khớp lịch rảnh', num: true }, { h: 'So sánh', sr: true }], S.d.scheduleRuns.map((r) => [fig('#' + r.id), fig(r.at), r.unplaced ? `<span class="danger">${r.placed}</span>` : r.placed, r.maxLoad, r.policy ? `<span class="danger">${r.policy}</span>` : '0', r.prefs, check('so sánh', { on: r.id !== 1 })]), { caption: 'Các lần chạy' })}
        <div class="row mt4">${btn('Chạy pha 1', { icon: 'play', act: 'sim', arg: 'Đã chạy lần #4 (mô phỏng): 6/6 nhóm, tải tối đa 3.' })}<span class="xs muted">Mỗi lần chạy là một bản nháp, không ảnh hưởng ai cho tới khi áp dụng.</span></div>`, { cls: 'c12', aside: 'FR-SCH-05' })}
      ${section('So sánh #3 và #2', `${table(['Chỉ số', '#3', '#2'], [['Nhóm xếp được', a.placed, b.placed], ['Tải tối đa mỗi giảng viên', fig(a.maxLoad), `<span class="danger figures">${b.maxLoad}</span>`], ['Vi phạm "giữ ít nhất một phản biện cũ"', fig(a.policy), `<span class="danger figures">${b.policy} · FA26SE112</span>`], ['Khớp lịch rảnh', a.prefs, b.prefs], ['Buổi khác nhau', '—', fig('3')]], { caption: 'So sánh hai lần chạy', stack: false })}
        <div class="row mt4">${confirmBox({ key: 'apply', label: 'Áp dụng lần #3', consequence: 'Lần #3 thành lịch nháp chính thức của Hội đồng 1.2; các lần khác giữ để tham khảo. Chưa ai thấy lịch cho tới khi công bố.', act: 'schApply' })}</div>`, { cls: 'c7', aside: 'FR-SCH-06' })}
      ${section('Gán phòng & công bố', `<div class="stack" style="--gap:.75rem">${step >= 4 ? note('Lần #3 đã áp dụng. Gán phòng tự động theo sức chứa và máy chiếu, rồi sửa tay ở bảng lịch nếu cần.', 'circle-check') : '<p class="muted">Áp dụng một lần chạy trước khi gán phòng.</p>'}
        <div class="row">${btn('Gán phòng pha 2', { icon: 'door-open', dis: step < 4, act: 'schRooms' })}${btn('Mở bảng lịch', { href: '#/pm/schedule/board', icon: 'calendar-range' })}</div>
        ${confirmBox({ key: 'publish', label: 'Công bố lịch', v: 'primary', dis: step < 5, title: step < 5 ? 'Cần gán phòng trước' : null, consequence: 'Giảng viên và sinh viên thấy lịch và nhận thông báo + email. Đổi sau công bố phải huỷ hoặc xếp lại từng lượt, mỗi lần đều báo người liên quan.', act: 'sim', arg: 'Đã công bố lịch Hội đồng 1.2. 33 người nhận thông báo.' })}</div>`, { cls: 'c5', aside: 'FR-SCH-09, 10' })}
    </div>` });
});
ACT['schApply'] = () => { S.ui.schStep = 4; done('Đã áp dụng lần #3 làm lịch nháp chính thức.'); };
ACT['schRooms'] = () => { S.ui.schStep = 5; done('Đã gán phòng cho 6 buổi: 4 ở P.502–P.601, 2 ở G.204.'); };

route('/pm/schedule/board', { scr: 'SCR-26', title: 'Bảng lịch', who: ['pm'] }, () => {
  const sel = ui('cell', 'd1s3');
  const cells = { d0s2: ['FA26SE101', 'P.502', 'Lan · Bảo · Linh'], d0s6: ['FA26SE104', 'P.503', 'Minh · Tâm · Mai'], d1s3: ['FA26SE108', 'P.502', 'Lan · Bảo · Linh'], d2s5: ['FA26SE112', 'P.601', 'Nghĩa · Tâm · Hà', true], d3s1: ['FA26SE115', 'G.204', 'Minh · Lan · Bảo'], d4s4: [null] };
  const days = S.d.reviewDays;
  const c = cells[sel];
  return page({ title: 'Bảng lịch', scr: 'SCR-26', back: { href: '#/pm/schedule', label: 'Lượt xếp lịch' }, desc: 'Hội đồng 1.2 · lịch nháp từ lần #3. Chọn một ô để sửa tay, huỷ, xếp lại hoặc thay thành viên hội đồng.', body: `<div class="grid">
    ${section('Tuần 07–11/12', `<div class="tbl-wrap"><table class="slotgrid"><thead><tr><th>Slot</th>${days.map((d) => `<th>${d}</th>`).join('')}</tr></thead><tbody>${S.d.slotTemplate.map((s, si) => `<tr><th class="figures">${s.from}</th>${days.map((_, di) => {
      const k = `d${di}s${si}`, v = cells[k];
      if (v && v[0]) return `<td><button type="button" class="slot ${sel === k ? 'sel' : ''} ${v[3] ? 'warn' : ''}" aria-pressed="false" data-act="ui" data-arg="cell|${k}"><span class="figures m">${v[0]}</span><span class="muted">${v[1]} · ${v[2]}</span>${v[3] ? '<span class="danger">thành viên vô hiệu hoá</span>' : ''}</button></td>`;
      return `<td><button type="button" class="slot ${sel === k ? 'sel' : ''}" data-act="ui" data-arg="cell|${k}"><span class="muted">trống</span></button></td>`;
    }).join('')}</tr>`).join('')}</tbody></table></div>`, { cls: 'c8', aside: '6 buổi · 5 ngày' })}
    <div class="c4">${section(c && c[0] ? `Buổi ${c[0]}` : 'Ô trống', c && c[0] ? `<div class="stack" style="--gap:1rem">${dl([['Phòng', fig(c[1])], ['Hội đồng', c[2]]])}
      ${c[3] ? problem('Trịnh Hữu Nghĩa đã bị vô hiệu hoá — buổi này cần thay Chủ tịch.', 'COUNCIL_MEMBER_INACTIVE') : ''}
      <div><p class="sub-h">Thay thành viên hội đồng</p><div class="stack mt2" style="--gap:.5rem">${field('Vai', select(['Chủ tịch', 'Phản biện', 'Thư ký'], 'Chủ tịch'))}${field('Người thay', select(['Hoàng Đức Minh — rảnh, 2 buổi', 'Bùi Thanh Tâm — rảnh, 3 buổi', ['x', 'Lê Văn Phúc — GVHD của nhóm (BR-02)', true]], 'Hoàng Đức Minh — rảnh, 2 buổi'), 'Chỉ hiện người rảnh và không phải GVHD của nhóm')}${btn('Thay thành viên', { act: 'sim', arg: 'Đã thay thành viên. Người cũ và người mới nhận thông báo.' })}</div></div>
      <div><p class="sub-h">Huỷ hoặc xếp lại</p><div class="row mt2">${btn('Xếp lại sang ô khác', { act: 'sim', arg: 'Chọn ô đích trên bảng (mô phỏng).' })}${confirmBox({ key: 'cancel', label: 'Huỷ lượt', consequence: 'Lượt bị huỷ, nhóm và hội đồng nhận thông báo. Nhóm cần được xếp lại trước khi mốc chuyển sang Nộp minh chứng.', reason: true, act: 'sim', arg: 'Đã huỷ lượt và báo người liên quan.' })}</div></div></div>`
      : `<div class="stack" style="--gap:.75rem"><p class="muted">Lập hội đồng và xếp tay một nhóm vào ô này.</p>${field('Nhóm', select(['FA26SE119 — chưa có buổi'], 'FA26SE119 — chưa có buổi'))}${field('Phòng', select(['G.204', 'P.503'], 'G.204'))}${field('Chủ tịch', select(['Phạm Thị Lan', 'Ngô Quốc Bảo'], 'Phạm Thị Lan'))}${field('Phản biện', select(['Bùi Thanh Tâm', 'Hoàng Đức Minh'], 'Bùi Thanh Tâm'))}${field('Thư ký', select(['Vũ Khánh Linh', 'Đặng Thị Mai'], 'Vũ Khánh Linh'))}${btn('Xếp vào ô này', { act: 'sim', arg: 'Đã xếp FA26SE119 vào ô đã chọn.' })}</div>`, { aside: 'FR-SCH-07, 12, 13' })}</div>
    </div>` });
});

/* ---------------- tiến độ, xuất, chuyển ---------------- */
function claimStatusPm() {
  const c8 = S.ui.locked ? claimCounts() : null;
  const data = [['FA26SE104', { Consistent: 13, SingleSource: 9, Conflict: 0, Resolved: 3 }], ['FA26SE112', { Consistent: 12, SingleSource: 11, Conflict: 0, Resolved: 2 }], ['FA26SE108', c8], ['FA26SE101', null]];
  const wait = (code) => [{ label: 'Chờ khoá đánh giá', n: 25, tone: 't0', disp: code === 'FA26SE108' ? 'đang họp, chưa khoá' : 'chưa tới buổi' }];
  const keys = [...claimParts({}).map((p) => ({ label: p.label, tone: p.tone })), { label: 'Chờ khoá đánh giá', tone: 't0' }];
  return `${legend(keys, { counts: false })}
    <div class="mt4">${barRows(data.map(([code, c]) => ({ label: fig(code), name: code, parts: c ? claimParts(c) : wait(code), disp: c ? (c.Conflict ? `<span class="danger">${c.Conflict} xung đột</span>` : 'hết xung đột') : 'chờ' })), { max: 25, label: 'Trạng thái 25 nhận định theo nhóm' })}</div>
    <div class="mt6">${table(['Nhóm', { h: 'Đồng thuận', num: true }, { h: 'Một nguồn', num: true }, { h: 'Xung đột', num: true }, { h: 'Đã xử lý', num: true }, { h: 'Chờ', num: true }],
      data.map(([code, c]) => [fig(code), ...(c ? [c.Consistent, c.SingleSource, c.Conflict ? `<span class="danger">${c.Conflict}</span>` : 0, c.Resolved, 0] : ['—', '—', '—', '—', 25])]), { caption: 'Ma trận theo nhóm' })}</div>
    <p class="xs muted mt2">Dòng FA26SE108 cập nhật ngay khi hội đồng khoá đánh giá và chốt xung đột — đổi vai sang Hội đồng để thử. PM chỉ xem; xử lý xung đột là việc của hội đồng.</p>`;
}

route('/pm/progress', { scr: 'SCR-27', title: 'Tiến độ mốc', who: ['pm'] }, () => page({
  title: 'Tiến độ mốc', scr: 'SCR-27', desc: 'Hội đồng 1.1 · từng nhóm đi tới đâu trong quy trình, xung đột còn mở và hạn chỉnh sửa sau quyết định.',
  actions: select(['Hội đồng 1.1', 'Review 2', 'Review 1'], 'Hội đồng 1.1', { aria: 'Mốc' }),
  body: `<div class="grid">
    ${section('Theo nhóm', progressChart() + '<div class="mt6"></div>' + progressTable(), { cls: 'c12', aside: 'FR-RPT-01' })}
    ${section('Trạng thái nhận định', claimStatusPm(), { cls: 'c7', aside: 'FR-TRI-03' })}
    ${section('Hạn chỉnh sửa', table(['Nhóm', 'Kết luận', 'Hạn', 'Tình trạng'], [[fig('FA26SE104'), 'Đạt có chỉnh sửa', fig('23:59 01/12/2026'), `2/3 mục đã xác nhận<span class="meta">còn 7 ngày</span>`]], { caption: 'Hạn chỉnh sửa' }) + `<p class="xs muted mt2">Quá hạn mà chưa đủ mục được xác nhận thì kết luận chuyển thành Redo và nhóm không vào Hội đồng 1.2.</p>`, { cls: 'c5', aside: 'FR-TRI-10' })}
    ${section('Cảnh báo sớm từ Analytics', `<ul class="list tight"><li>${fig('FA26SE112')} không có commit 9 ngày</li><li>${fig('FA26SE108')} Cao Minh Trí: commit_share 3% so với khai 16%</li><li>${fig('FA26SE119')} chưa đăng ký repository</li></ul>`, { cls: 'c12', aside: 'FR-ANL-03, 04' })}
    </div>`,
}));

route('/pm/exports', { scr: 'SCR-28', title: 'Xuất dữ liệu', who: ['pm'] }, () => page({
  title: 'Xuất dữ liệu', scr: 'SCR-28', desc: 'Bảng tổng hợp mốc cho Phòng Đào tạo, và bộ dữ liệu nghiên cứu ẩn danh.',
  body: `<div class="grid">
    ${section('Tổng hợp mốc', `<form data-sub="exp" class="stack" style="--gap:.75rem">${field('Mốc', select(['Hội đồng 1.1', 'Review 2', 'Review 1'], 'Hội đồng 1.1'))}${field('Định dạng', radios('fmt', ['Excel', 'PDF'], 'Excel'))}${check('Gồm kết luận từng sinh viên')}${check('Gồm phiên bản khung đã dùng', { on: true })}<p class="xs muted">Chỉ gồm quyết định đã công bố: 1/6 nhóm.</p><div>${btn('Xuất tổng hợp', { type: 'submit', icon: 'download' })}</div></form>`, { cls: 'c6', aside: 'FR-RPT-02' })}
    ${section('Dữ liệu nghiên cứu ẩn danh', `<div class="stack" style="--gap:.75rem">${dl([['Người đồng ý', fig('39 / 47')], ['Gồm', 'Giá trị ban đầu và giá trị cuối của mọi phán định, nguồn, trạng thái TRI-2'], ['Ẩn danh', 'Mã băm thay tên, email, MSSV; bỏ nội dung biên bản']])}${note('Phục vụ RQ2: sau khi thấy bằng chứng analytics và AI, bao nhiêu phán định đổi và đổi theo hướng nào.', 'flask-conical')}${confirmBox({ key: 'research', label: 'Xuất bộ dữ liệu', icon: 'download', consequence: 'Tạo file CSV ẩn danh chỉ gồm 39 người đang đồng ý. Lần xuất được ghi audit log; file đã tải không thu hồi được.', act: 'sim', arg: 'Đã tạo research-FA26-20261124.csv (mô phỏng).' })}</div>`, { cls: 'c6', aside: 'FR-RPT-05' })}
    ${section('Lịch sử xuất', table(['Lúc', 'Loại', 'Người xuất', 'File'], [[fig('17:50 23/11/2026'), 'Tổng hợp mốc', 'Nguyễn Thu Hà', fig('summary-HD11-FA26.xlsx')], [fig('10:00 03/11/2026'), 'Tổng hợp mốc', 'Nguyễn Thu Hà', fig('summary-R2-FA26.pdf')]], { caption: 'Lịch sử xuất' }), { cls: 'c12' })}
    </div>`,
}));
SUB['exp'] = () => done('Đã tạo summary-HD11-FA26.xlsx (mô phỏng).');

route('/pm/carry-over', { scr: 'SCR-29', title: 'Chuyển sang Hội đồng 2', who: ['pm'] }, () => page({
  title: 'Chuyển sang Hội đồng 2', scr: 'SCR-29', desc: 'Hạng mục không đạt của Hội đồng 1.1 và 1.2 được chuyển sang Hội đồng 2 kèm chuỗi minh chứng và đúng phiên bản khung đã dùng.',
  body: `${note('Hội đồng 2 hiện trỏ một mốc nguồn trong khi nhận hạng mục từ hai mốc — đang chờ chốt (SRS §5.3 #23). Prototype hiện cả hai nguồn.', 'info')}
  <div class="mt6">${section('Hạng mục có thể chuyển', table([{ h: 'Chọn', sr: true, w: '2rem' }, 'Nhóm / sinh viên', 'Mốc nguồn', 'Nhận định', 'Khung đã dùng', 'Kết luận nguồn'], [
    [`<input type="checkbox" class="check" checked aria-label="Chọn">`, np('FA26SE112', 'cả nhóm'), 'Hội đồng 1.1', `${fig('TC7')} Hiện thực và demo`, fig('SE-COMMITTEE-1.1 v1'), 'RetakeDefense2'],
    [`<input type="checkbox" class="check" checked aria-label="Chọn">`, np('Âu Đức Thắng', 'FA26SE115 · cá nhân'), 'Hội đồng 1.1', `${fig('TC9')} Hỏi đáp và trách nhiệm cá nhân`, fig('SE-COMMITTEE-1.1 v1'), 'RetakeDefense2'],
    [`<input type="checkbox" class="check" aria-label="Chọn" disabled>`, np('FA26SE108', 'chờ quyết định'), 'Hội đồng 1.1', missing('Quyết định chưa công bố'), '—', '—'],
  ], { caption: 'Hạng mục có thể chuyển' }) + `<div class="row mt4">${confirmBox({ key: 'carry', label: 'Chuyển 2 hạng mục sang Hội đồng 2', v: 'primary', consequence: 'Tạo 2 hạng mục ở Hội đồng 2. Hội đồng 2 chấm theo đúng tiêu chí của khung nguồn, không theo khung mới. Không hoàn tác được sau khi Hội đồng 2 rời Nháp.', act: 'sim', arg: 'Đã chuyển 2 hạng mục sang Hội đồng 2.' })}</div>`, { aside: 'FR-TRI-14' })}</div>`,
}));
