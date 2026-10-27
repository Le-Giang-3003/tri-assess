// Khu Admin: SCR-10 người dùng, SCR-11 chi tiết, SCR-12 báo cáo phân quyền, SCR-13 audit log,
// SCR-14 cấu hình & thông báo, SCR-16 tag & khuôn slot, SCR-20 import (dùng chung với PM).

function auditTable(rows) {
  return table([{ h: 'Lúc', w: '9.5rem' }, { h: 'Ai', w: '15rem' }, 'Thao tác', 'Đối tượng', 'Giá trị cũ → mới'],
    rows.map((a) => [fig(a.at), a.who ? np(a.who, a.meta) : np(null, 'tác vụ nền · không có IP', true), a.action, fig(a.entity), `<span class="muted">${esc(a.old)}</span> → ${esc(a.new)}`]),
    { caption: 'Audit log' });
}

route('/admin/users', { scr: 'SCR-10', title: 'Người dùng & role', who: ['admin'] }, () => {
  const q = ui('uq', '').toLowerCase(), r = ui('ur', 'all'), st = ui('us', 'all');
  const list = S.d.users.filter((u) => (!q || (u.name + u.email).toLowerCase().includes(q)) && (r === 'all' || u.roles.includes(r)) && (st === 'all' || u.status === st));
  return page({ title: 'Người dùng & role', scr: 'SCR-10', desc: 'Tài khoản đến từ import, không có đăng ký tự do. Ở đây chỉ cấp hoặc gỡ role Admin, Program Manager và vô hiệu hoá tài khoản.',
    actions: btn('Import giảng viên', { href: '#/pm/imports', icon: 'file-up' }),
    body: section('Tài khoản', `<form data-sub="ufilter" class="row gap3" style="align-items:flex-end">
        <div style="flex:1;min-width:14rem">${field('Tìm', input({ name: 'q', value: ui('uq', ''), ph: 'Tên hoặc email' }))}</div>
        <div style="width:11rem">${field('Role', select([['all', 'Mọi role'], 'Admin', 'Program Manager', 'Lecturer', 'Student'], r, { name: 'r' }))}</div>
        <div style="width:11rem">${field('Trạng thái', select([['all', 'Mọi trạng thái'], 'Hoạt động', 'Vô hiệu hoá'], st, { name: 's' }))}</div>
        ${btn('Lọc', { type: 'submit', icon: 'search' })}</form>
      <div class="mt4">${list.length ? table(['Người dùng', 'Role', { h: 'Trạng thái', w: '8rem' }, { h: 'Đăng nhập gần nhất', w: '11rem' }, 'GitHub', { h: 'Mở', sr: true, w: '4rem' }],
        list.map((u) => ({ cls: u.status !== 'Hoạt động' ? 'dim' : '', cells: [np(u.name, u.email), u.roles.join(' · '), u.status === 'Hoạt động' ? tag('Hoạt động') : tag('Vô hiệu hoá', 'alert'), u.last ? fig(u.last) : missing('Chưa đăng nhập lần nào'), u.gh ? fig(u.gh) : missing(), btn('Mở', { href: `#/admin/users/${u.id}`, v: 'sm' })] })), { caption: 'Danh sách người dùng' }) : '<p class="empty">Không có tài khoản nào khớp bộ lọc.</p>'}</div>
      <p class="xs muted figures mt3">Hiển thị ${list.length} / ${S.d.users.length} · trang 1 / 1</p>`, { aside: `${S.d.users.length} tài khoản` }) });
});
SUB['ufilter'] = (f) => { S.ui.uq = f.get('q'); S.ui.ur = f.get('r'); S.ui.us = f.get('s'); render(); };

route('/admin/users/:id', { scr: 'SCR-11', title: 'Chi tiết người dùng', who: ['admin'] }, ({ params }) => {
  const u = S.d.users.find((x) => x.id === +params.id) || S.d.users[12];
  const inactive = u.status !== 'Hoạt động';
  const student = u.roles.includes('Student');
  return page({ title: u.name, scr: 'SCR-11', back: { href: '#/admin/users', label: 'Người dùng & role' }, desc: `${u.email} · ${u.roles.join(' · ')}`, body: `<div class="grid">
    ${section('Tài khoản', dl([['Trạng thái', inactive ? tag('Vô hiệu hoá', 'alert') : tag('Hoạt động')], ['Đăng nhập gần nhất', u.last ? fig(u.last) : missing('Chưa đăng nhập lần nào')], ['Mật khẩu dự phòng', u.id === 1 ? 'Đã đặt' : missing('Chưa đặt')], ['GitHub username', u.gh ? fig(u.gh) : missing('Chưa khai')], ['Thông báo xử lý dữ liệu', u.id === 13 ? tag('Chưa xác nhận v2', 'alert') : 'Đã xác nhận v2'], ['Đồng ý nghiên cứu', u.id === 13 ? 'Không' : 'Có']]), { cls: 'c7' })}
    <div class="c5 stack" style="--gap:3rem">
    ${section('Role tài khoản', `<form data-sub="roles" class="stack" style="--gap:.5rem">${['Admin', 'Program Manager'].map((r) => check(r, { name: r, on: u.roles.includes(r), dis: inactive })).join('')}
      <p class="xs muted">Lecturer và Student đến từ import, không cấp ở đây. Bạn không gỡ được role Admin của chính mình.</p>${inactive ? '' : `<div>${btn('Lưu role', { type: 'submit' })}</div>`}</form>`)}
    ${section('Vô hiệu hoá', inactive ? note('Tài khoản đã vô hiệu hoá lúc 15:35 19/11/2026 · lý do: nghỉ hưu.') + `<div class="mt3">${btn('Kích hoạt lại', { act: 'sim', arg: 'Đã kích hoạt lại tài khoản.' })}</div>` : confirmBox({ key: 'deact', label: 'Vô hiệu hoá tài khoản', icon: 'user-x', consequence: `${u.name} bị đăng xuất ngay và không đăng nhập được nữa. ${student ? 'Sinh viên vẫn ở trong nhóm — dữ liệu không bị xoá.' : 'Phân công hiện có được giữ để PM thay người.'}`, reason: true, act: 'sim', arg: 'Đã vô hiệu hoá tài khoản và thu hồi mọi phiên.' }))}
    ${section('GitHub username', u.gh || u.id === 13 ? `${dl([['Hiện tại', u.gh ? fig(u.gh) : missing('(trống) — đã gỡ 16:10 23/11/2026')]])}<div class="mt3">${u.gh ? confirmBox({ key: 'gh', label: 'Gỡ username bị chiếm', icon: 'unlink', consequence: 'Gỡ khi username này thuộc người khác. Commit đã đồng bộ giữ nguyên; lần đồng bộ sau không khớp với sinh viên này nữa. Sinh viên nhận thông báo.', reason: true, act: 'sim', arg: 'Đã gỡ GitHub username.' }) : ''}</div>` : '<p class="muted">Chưa khai.</p>', { aside: 'FR-USR-04' })}
    </div>
    ${section('Phân công trong kỳ', table(['Phân công', 'Nhóm / lượt', 'Từ'], student ? [['Thành viên', fig('FA26SE108'), fig('07/09/2026')]] : u.id === 3 ? [['GVHD chính', fig('FA26SE108, FA26SE112'), fig('07/09/2026')], ['GVHD chính', fig('FA26SE115'), fig('07/09/2026')], ['Phản biện', fig('Hội đồng 1.1 · #314'), fig('20/11/2026')]] : [['—', missing('Không có'), '—']], { caption: 'Phân công' }), { cls: 'c7' })}
    ${section('Thay đổi gần đây', `<ul class="list tight">${S.d.audit.filter((a) => a.entity.includes('#' + u.id) || a.who === u.name).slice(0, 4).map((a) => `<li><span class="block">${a.action} · ${fig(a.entity)}</span><span class="block xs muted figures">${a.at}</span></li>`).join('') || '<li class="muted">Không có.</li>'}</ul>`, { cls: 'c5' })}
    </div>` });
});
SUB['roles'] = () => done('Đã lưu role. Người dùng thấy khu mới ở lần tải trang kế tiếp.');

route('/admin/permission-report', { scr: 'SCR-12', title: 'Báo cáo phân quyền', who: ['admin'] }, () => {
  const checks = [
    ['GVHD ngồi hội đồng của chính nhóm mình (BR-02)', 'Đạt', '0 trường hợp trong 6 buổi đã xếp'],
    ['Review 2 giữ ít nhất một phản biện của Review 1 (BR-12)', 'Đạt', '6/6 nhóm'],
    ['Hội đồng 1.1 toàn bộ phản biện mới', 'Đạt', '6/6 nhóm'],
    ['Tài khoản vô hiệu hoá còn phân công đang chạy', 'Chưa đạt', 'Trịnh Hữu Nghĩa còn là phản biện dự kiến của Hội đồng 2'],
    ['Nhóm không có GVHD', 'Chưa đạt', 'FA26SE119'],
  ];
  return page({ title: 'Báo cáo phân quyền', scr: 'SCR-12', desc: 'Ai giữ role và phân công nào trong kỳ, và các kiểm tra xung đột trước khi chốt phân quyền.',
    actions: `${select(['Fall 2026', 'Summer 2026'], 'Fall 2026', { aria: 'Kỳ' })}${btn('Xuất Excel', { icon: 'file-spreadsheet', act: 'sim', arg: 'Đã tạo file permission-report-FA26.xlsx (mô phỏng).' })}`,
    body: `<div class="grid">
      ${section('Kiểm tra xung đột', table([{ h: 'Kết quả', w: '7rem' }, 'Kiểm tra', 'Chi tiết'], checks.map(([c, s, d]) => [s === 'Đạt' ? tag('Đạt') : tag('Chưa đạt', 'alert'), c, d]), { caption: 'Kiểm tra xung đột' }), { cls: 'c12', aside: 'tính lúc 09:40 24/11/2026' })}
      ${section('Role và phân công', table(['Người', 'Role tài khoản', 'GVHD', 'Hội đồng', 'Leader / Member'], [
        [np('Nguyễn Thu Hà', 'hant@fe.edu.vn'), 'Program Manager · Lecturer', missing('—'), missing('—'), missing('—')],
        [np('Lê Văn Phúc', 'phuclv@fe.edu.vn'), 'Lecturer', fig('FA26SE108, 112, 115'), fig('#314 Phản biện'), missing('—')],
        [np('Phạm Thị Lan', 'lanpt@fe.edu.vn'), 'Lecturer', missing('—'), fig('#311, #312 Chủ tịch · #313 Phản biện'), missing('—')],
        [np('Ngô Quốc Bảo', 'baonq@fe.edu.vn'), 'Lecturer', missing('—'), fig('#309–#312 Phản biện'), missing('—')],
        [np('Trịnh Hữu Nghĩa', 'nghiath@fe.edu.vn · vô hiệu hoá'), 'Lecturer', missing('—'), `<span class="danger">Hội đồng 2 · dự kiến</span>`, missing('—')],
        [np('Đỗ Gia Huy', 'huydgse180123@fpt.edu.vn'), 'Student', missing('—'), missing('—'), fig('Leader FA26SE108')],
      ], { caption: 'Role và phân công' }), { cls: 'c12', aside: '47 tài khoản · hiện 6' })}</div>` });
});

route('/admin/audit', { scr: 'SCR-13', title: 'Audit log', who: ['admin'] }, () => page({
  title: 'Audit log', scr: 'SCR-13', desc: 'Mọi thay đổi dữ liệu: ai, lúc nào, từ đâu, giá trị cũ và mới. Mỗi lần tra tối đa 31 ngày.',
  body: section('Thay đổi', `<form data-sub="sim-audit" class="cols3" style="align-items:end">
      ${field('Từ', input({ type: 'datetime-local', value: '2026-11-17T00:00' }))}${field('Đến', input({ type: 'datetime-local', value: '2026-11-24T23:59' }), 'Tối đa 31 ngày')}
      ${field('Người thực hiện', select(['Mọi người', 'Trần Minh Quân', 'Nguyễn Thu Hà', 'Hệ thống'], 'Mọi người'))}
      ${field('Bảng', select(['Mọi bảng', 'Users', 'AssessmentRounds', 'Submissions', 'MilestoneDecisions', 'ReviewSessions'], 'Mọi bảng'))}
      ${field('Thao tác', select(['Mọi thao tác', 'Tạo', 'Cập nhật', 'Xoá'], 'Mọi thao tác'))}
      <div>${btn('Tra cứu', { type: 'submit', icon: 'search' })}</div></form>
    <div class="mt6">${auditTable(S.d.audit)}</div><p class="xs muted figures mt3">${S.d.audit.length} dòng · trang 1 / 1</p>`, { aside: '17/11 – 24/11/2026' }),
}));
SUB['sim-audit'] = () => done('Đã tra cứu lại (mô phỏng: dữ liệu không đổi).');

route('/admin/settings', { scr: 'SCR-14', title: 'Cấu hình & thông báo', who: ['admin'] }, () => {
  const pv = S.d.privacy;
  const ai = ui('aiOn', true);
  return page({ title: 'Cấu hình & thông báo', scr: 'SCR-14', desc: 'Thông báo xử lý dữ liệu, công tắc AI theo kỳ và khoá cấu hình hệ thống.', body: `<div class="grid">
    ${section('Thông báo xử lý dữ liệu', `<p class="b" style="font-size:1.25rem">${pv.current.total - pv.current.confirmed} người đang bị chặn</p><p class="muted mt1">chưa xác nhận v${pv.current.version}</p>
      <div class="mt4">${ratio([{ pct: (pv.current.confirmed / pv.current.total) * 100, label: 'đã xác nhận' }, { pct: 100 - (pv.current.confirmed / pv.current.total) * 100, cls: 'bad', label: 'đang bị chặn' }])}</div>
      <p class="xs muted figures mt2">${pv.current.confirmed}/${pv.current.total} đã xác nhận</p>
      <div class="mt6">${table(['Người chưa xác nhận', 'Tình trạng'], pv.unconfirmed.map(([n, m, s]) => [np(n, m), `<span class="muted">${s}</span>`]), { caption: 'Người chưa xác nhận' })}</div>`, { cls: 'c5', aside: 'chưa xác nhận thì bị chặn' })}
    ${section('Phiên bản', `${table([{ h: 'Bản', w: '4rem' }, 'Trạng thái', 'Hiệu lực', 'Xác nhận'], [[fig('v3'), tag('Nháp'), missing('Chưa đăng'), missing('—')], [fig('v2'), tag('Hiện hành', 'strong'), fig(pv.current.effective), fig('41/47')], [fig('v1'), tag('Đã thay'), fig('08:00 01/09/2026'), fig('46/46')]], { caption: 'Phiên bản thông báo' })}
      <div class="mt6 stack" style="--gap:.75rem"><p class="sub-h">Soạn bản nháp v3</p>
      ${field('Nội dung (Markdown)', textarea({ rows: 6, value: '## Dữ liệu được xử lý\n- Họ tên, email trường, role và phân công.\n- Tài liệu, commit, pull request của repository đã đăng ký.\n\n## Thời hạn lưu\nAudit log lưu 5 năm sau khi kỳ đóng.' }), 'Đăng bản mới thì mọi người phải xác nhận lại — chưa xác nhận là bị chặn.')}
      <div class="row">${btn('Lưu nháp', { act: 'sim', arg: 'Đã lưu bản nháp v3.' })}${confirmBox({ key: 'pubnotice', label: 'Đăng v3', v: 'primary', consequence: 'v3 thay v2 ngay. 47 người phải xác nhận lại trước khi dùng tiếp — người đang trong phiên hội đồng cũng bị chặn ở lần gọi kế tiếp. Nên đăng ngoài giờ hội đồng.', act: 'sim', arg: 'Đã đăng v3 (mô phỏng). Mọi người sẽ thấy màn chặn ở lần tải trang tới.' })}${btn('Rút bản nháp', { v: 'ghost', act: 'sim', arg: 'Đã rút bản nháp v3.' })}</div></div>`, { cls: 'c7' })}
    ${section('AI theo kỳ', `${dl([['Kỳ', 'Fall 2026'], ['Trạng thái', ai ? tag('Đang bật', 'strong') : tag('Đang tắt')], ['Mô hình', fig('claude-sonnet-5-5')], ['Ngân sách token mỗi lượt', fig('120.000')], ['Đã dùng kỳ này', fig('1.284.300 token · 14 lượt')]])}
      <div class="mt4">${confirmBox({ key: 'ai', label: ai ? 'Tắt AI cho Fall 2026' : 'Bật AI cho Fall 2026', icon: 'sparkles', consequence: ai ? 'Lượt review mới không chạy AI. Nhận định có nguồn AI sẽ hiện "Insufficient evidence" thay vì chờ — hội đồng vẫn quyết được bằng hai trụ còn lại.' : 'Lượt review mở từ bây giờ được chạy AI sau khi hội đồng khoá đánh giá.', act: 'aiToggle' })}</div>`, { cls: 'c5', aside: 'FR-AI-05' })}
    ${section('Cấu hình hệ thống', table(['Khoá', 'Giá trị', 'Bắt buộc', 'Sửa lần cuối', { h: 'Sửa', sr: true }], [
      [fig('ai.enabled'), fig(String(ai)), 'Có', fig('09:00 01/09/2026'), btn('Sửa', { v: 'sm', act: 'sim', arg: 'Mở ô sửa (mô phỏng).' })],
      [fig('ai.model'), fig('claude-sonnet-5-5'), 'Có', fig('09:00 01/09/2026'), btn('Sửa', { v: 'sm', act: 'sim', arg: 'Mở ô sửa (mô phỏng).' })],
      [fig('ai.round_token_budget'), fig('120000'), 'Có', fig('14:20 15/10/2026'), btn('Sửa', { v: 'sm', act: 'sim', arg: 'Mở ô sửa (mô phỏng).' })],
      [fig('auth.lockout_minutes'), fig('15'), 'Có', fig('09:00 01/09/2026'), btn('Sửa', { v: 'sm', act: 'sim', arg: 'Mở ô sửa (mô phỏng).' })],
      [fig('evidence.seal_job_minutes'), fig('5'), 'Có', fig('09:00 01/09/2026'), btn('Sửa', { v: 'sm', act: 'sim', arg: 'Mở ô sửa (mô phỏng).' })],
    ], { caption: 'Cấu hình hệ thống' }) + `<p class="xs muted mt2">Không có ngưỡng nào hard-code trong code — mọi con số vận hành sống ở đây hoặc trong khung đánh giá.</p>`, { cls: 'c7', aside: 'FR-USR-02' })}
    </div>` });
});
ACT['aiToggle'] = () => { S.ui.aiOn = !ui('aiOn', true); done(S.ui.aiOn ? 'Đã bật AI cho Fall 2026.' : 'Đã tắt AI cho Fall 2026.'); };

route('/admin/catalogs', { scr: 'SCR-16', title: 'Tag tài liệu & khuôn slot', who: ['admin'] }, () => page({
  title: 'Tag tài liệu & khuôn slot', scr: 'SCR-16', desc: 'Danh mục dùng chung cho mọi kỳ: tag minh chứng mà mốc chọn làm bắt buộc, và khuôn giờ để sinh slot hội đồng.', body: `<div class="grid">
  ${section('Tag tài liệu', table([{ h: 'Mã', w: '7rem' }, 'Tên', 'Bắt buộc ở mốc', { h: 'Trạng thái', w: '8rem' }, { h: 'Sửa', sr: true, w: '7rem' }],
    S.d.tags.map((t) => ({ cls: t.active ? '' : 'dim', cells: [`<span class="figures m">${t.code}</span>`, t.name, t.used || missing('Chưa mốc nào dùng'), t.active ? tag('Hoạt động') : tag('Vô hiệu hoá'), t.used && t.active ? `<span class="xs muted">đang dùng, không tắt được</span>` : btn(t.active ? 'Vô hiệu hoá' : 'Kích hoạt', { v: 'sm', act: 'sim', arg: `Đã ${t.active ? 'vô hiệu hoá' : 'kích hoạt'} tag ${t.code}.` })] })), { caption: 'Tag tài liệu' })
    + `<form data-sub="tag" class="row gap3 mt4" style="align-items:flex-end"><div style="width:9rem">${field('Mã', input({ name: 'code', ph: 'Report8', req: true }))}</div><div style="flex:1;min-width:12rem">${field('Tên', input({ name: 'name', req: true }))}</div>${btn('Thêm tag', { type: 'submit', icon: 'plus' })}</form>`, { cls: 'c7', aside: `${S.d.tags.length} tag` })}
  ${section('Khuôn slot trong ngày', table([{ h: 'Slot', w: '4rem' }, 'Bắt đầu', 'Kết thúc', { h: 'Phút', num: true }], S.d.slotTemplate.map((s) => [fig(s.code), fig(s.from), fig(s.to), '45']), { caption: 'Khuôn slot' })
    + `<p class="xs muted mt2">Khuôn "Mặc định 8 slot" · PM sinh slot cho từng ngày review từ khuôn này. Sửa khuôn không đổi slot đã sinh.</p><div class="row mt4">${btn('Thêm slot', { icon: 'plus', act: 'sim', arg: 'Đã thêm slot S9 16:45–17:30 (mô phỏng).' })}${btn('Tạo khuôn mới', { act: 'sim', arg: 'Đã tạo khuôn mới (mô phỏng).' })}</div>`, { cls: 'c5', aside: 'FR-SCH-01' })}
  </div>` }));
SUB['tag'] = (f) => { S.d.tags.push({ code: esc(f.get('code')), name: esc(f.get('name')), active: true, used: null }); done(`Đã thêm tag ${esc(f.get('code'))}.`); };

route('/pm/imports', { scr: 'SCR-20', title: 'Import', who: ['pm', 'admin'] }, ({ p }) => {
  const admin = p === 'admin';
  const history = [
    ['#18', 'Nhóm & sinh viên', 'FA26_teams_v3.xlsx', 'Nguyễn Thu Hà', '14:02 10/09/2026', tag('Xong'), '30 / 30', '0'],
    ['#17', 'Nhóm & sinh viên', 'FA26_teams_v2.xlsx', 'Nguyễn Thu Hà', '13:40 10/09/2026', tag('Không xử lý được', 'alert'), '0 / 31', '3'],
    ['#16', 'Giảng viên', 'FA26_lecturers.xlsx', 'Trần Minh Quân', '09:15 05/09/2026', tag('Xong'), '9 / 9', '0'],
  ];
  return page({ title: admin ? 'Import giảng viên' : 'Import', scr: 'SCR-20', desc: admin ? 'Admin chỉ nạp danh sách giảng viên. Nhóm và sinh viên do Program Manager nạp.' : 'Nạp giảng viên trước, rồi nhóm và sinh viên. Cả file được kiểm trước khi ghi — một dòng lỗi thì không dòng nào được ghi.', body: `<div class="grid">
    ${section('Giảng viên', `<form data-sub="imp" class="stack" style="--gap:.75rem">${field('File Excel', `<input class="input" type="file" accept=".xlsx" style="padding-top:.375rem">`, 'Cột: Mã GV, Họ tên, Email trường. Tải file mẫu ở dưới.')}<div class="row">${btn('Kiểm và import', { type: 'submit', icon: 'upload' })}<a class="link muted" href="#/pm/imports">Tải file mẫu</a></div></form>`, { cls: admin ? 'c12' : 'c6', aside: 'FR-ACD-06' })}
    ${admin ? '' : section('Nhóm & sinh viên', `<form data-sub="imp" class="stack" style="--gap:.75rem">${field('Kỳ', select(['Fall 2026'], 'Fall 2026'))}${field('File Excel', `<input class="input" type="file" accept=".xlsx" style="padding-top:.375rem">`, 'Cột: Mã đề tài, Tên đề tài, MSSV, Họ tên, Email, Leader (x), Email GVHD')}<div class="row">${btn('Kiểm và import', { type: 'submit', icon: 'upload' })}<a class="link muted" href="#/pm/imports">Tải file mẫu</a></div></form>`, { cls: 'c6', aside: 'FR-ACD-02' })}
    ${section('Lần import #17 — lỗi theo dòng', admin ? '<p class="muted">Không có lần import lỗi nào của giảng viên.</p>' : `${problem('File có 3 dòng lỗi nên không dòng nào được ghi. Sửa file rồi import lại.', 'IMPORT_VALIDATION_FAILED')}<div class="mt4">${table([{ h: 'Dòng', num: true, w: '4rem' }, 'Cột', 'Mã lỗi', 'Giải thích'], [['12', 'Email GVHD', fig('LECTURER_NOT_FOUND'), 'tuanpa@fe.edu.vn chưa có trong danh sách giảng viên — import giảng viên trước.'], ['19', 'MSSV', fig('STUDENT_DUPLICATE'), 'SE180456 đã có ở dòng 7 (FA26SE108).'], ['27', 'Leader', fig('TEAM_LEADER_REQUIRED'), 'Nhóm FA26SE119 không có dòng nào đánh dấu Leader.']], { caption: 'Lỗi theo dòng' })}</div>`, { cls: 'c12' })}
    ${section('Lịch sử import', table([{ h: 'Lần', w: '3.5rem' }, 'Loại', 'File', 'Người nạp', 'Lúc', 'Kết quả', { h: 'Dòng ghi', num: true }, { h: 'Lỗi', num: true }], history.filter((h) => !admin || h[1] === 'Giảng viên').map((h) => h.map((c, i) => (i === 0 || i === 4 ? fig(c) : c))), { caption: 'Lịch sử import' }), { cls: 'c12' })}
    </div>` });
});
SUB['imp'] = () => done('Đã kiểm file: 0 lỗi. Import xong (mô phỏng).');
