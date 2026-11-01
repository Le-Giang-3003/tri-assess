// Màn chung: SCR-01 đăng nhập, SCR-02 thông báo xử lý dữ liệu, SCR-03 bảng vận hành theo vai,
// SCR-04 tài khoản, SCR-05 thông báo, và Bản đồ FR (trang hướng dẫn của prototype).

/* ---------------- Bản đồ FR ---------------- */
// [mã, tên, [[nhãn màn, href, vai]...], ghi chú]
const FR = {
  'AUTH — Xác thực': [
    ['FR-AUTH-01', 'Đăng nhập Google OAuth', [['SCR-01', '#/login', 'pm']]],
    ['FR-AUTH-02', 'Cấp và xoay vòng token', [['SCR-01 phiên hết hạn', '#/login?ended=1', 'pm']], 'Cơ chế nền; chỉ thấy khi phiên hết hạn'],
    ['FR-AUTH-03', 'Tạo và đổi mật khẩu dự phòng', [['SCR-04', '#/account?focus=pw', 'sup']]],
    ['FR-AUTH-04', 'Đăng nhập bằng mật khẩu', [['SCR-01', '#/login?mode=password', 'pm']]],
    ['FR-AUTH-05', 'Đặt lại mật khẩu qua email', [['SCR-01 quên mật khẩu', '#/login?mode=forgot', 'pm']]],
    ['FR-AUTH-06', 'Đăng xuất', [['Menu người dùng', '#/', 'pm']], 'Mở menu ở đáy thanh bên'],
  ],
  'USR — Người dùng và hệ thống': [
    ['FR-USR-01', 'Quản lý người dùng và role tài khoản', [['SCR-10', '#/admin/users', 'admin'], ['SCR-11', '#/admin/users/13', 'admin']]],
    ['FR-USR-02', 'Quản lý cấu hình hệ thống', [['SCR-14', '#/admin/settings', 'admin']]],
    ['FR-USR-03', 'Tra cứu audit log', [['SCR-13', '#/admin/audit', 'admin']]],
    ['FR-USR-04', 'Khai GitHub username', [['SCR-04', '#/account', 'ldr'], ['SCR-11 gỡ', '#/admin/users/13', 'admin']]],
    ['FR-USR-05', 'Thông báo xử lý dữ liệu và ghi nhận xác nhận', [['SCR-02', '#/privacy-notice', 'mem'], ['SCR-14', '#/admin/settings', 'admin'], ['SCR-04 đồng ý nghiên cứu', '#/account', 'mem']]],
    ['FR-USR-06', 'Xuất báo cáo phân quyền', [['SCR-12', '#/admin/permission-report', 'admin']]],
  ],
  'ACD — Thiết lập học vụ': [
    ['FR-ACD-01', 'Quản lý kỳ học', [['SCR-15', '#/pm/terms', 'pm']]],
    ['FR-ACD-02', 'Import danh sách nhóm', [['SCR-20', '#/pm/imports', 'pm']]],
    ['FR-ACD-03', 'Tạo và sửa nhóm thủ công', [['SCR-21', '#/pm/teams', 'pm']]],
    ['FR-ACD-04', 'Cấu hình mốc đánh giá', [['SCR-23', '#/pm/milestones/4', 'pm']]],
    ['FR-ACD-05', 'Sửa mô tả đề tài', [['SCR-51', '#/team/declarations', 'ldr']]],
    ['FR-ACD-06', 'Import danh sách giảng viên', [['SCR-20', '#/pm/imports', 'admin']]],
    ['FR-ACD-07', 'Cấu hình các phần OGA', [['SCR-15', '#/pm/terms', 'pm']]],
    ['FR-ACD-08', 'Chuyển trạng thái mốc', [['SCR-23', '#/pm/milestones/4', 'pm']]],
    ['FR-ACD-09', 'Clone chuỗi mốc của kỳ trước', [['SCR-22', '#/pm/milestones', 'pm']]],
  ],
  'REG — Phạm vi và truy vết': [
    ['FR-REG-01', 'Nạp phiếu đăng ký v1.0', [['SCR-33', '#/sup/teams/FA26SE119/registration', 'pm']]],
    ['FR-REG-02', 'Tạo phiên bản phiếu và Record of Changes', [['SCR-50', '#/team/registration?s=before', 'ldr']]],
    ['FR-REG-03', 'Gửi phiên bản phiếu cho GVHD', [['SCR-50', '#/team/registration?s=before', 'ldr']]],
    ['FR-REG-04', 'Duyệt hoặc trả lại phiên bản phiếu', [['SCR-33', '#/sup/teams/FA26SE108/registration?s=before', 'sup']]],
    ['FR-REG-05', 'Chốt baseline', [['SCR-33', '#/sup/teams/FA26SE108/registration?s=before', 'sup']]],
    ['FR-REG-06', 'Quản lý sổ use case', [['SCR-51', '#/team/declarations', 'ldr']]],
    ['FR-REG-07', 'Xác nhận trạng thái use case', [['SCR-34', '#/sup/teams/FA26SE108/declarations', 'sup']]],
    ['FR-REG-08', 'Đăng ký demo workflow', [['SCR-51', '#/team/declarations?tab=wf', 'ldr']]],
    ['FR-REG-09', 'Chốt danh sách demo workflow', [['SCR-34', '#/sup/teams/FA26SE108/declarations?tab=wf', 'sup']]],
    ['FR-REG-10', 'Ma trận truy vết', [['SCR-55', '#/team/traceability', 'ldr'], ['SCR-32', '#/sup/teams', 'sup']]],
  ],
  'FWK — Khung đánh giá': [
    ['FR-FWK-01', 'Tạo khung và định nghĩa nhận định', [['SCR-18', '#/pm/frameworks/4', 'pm']]],
    ['FR-FWK-02', 'Khai nguồn bằng chứng của nhận định', [['SCR-18', '#/pm/frameworks/4', 'pm']]],
    ['FR-FWK-03', 'Neo nhận định vào tiêu chuẩn', [['SCR-18', '#/pm/frameworks/4', 'pm']]],
    ['FR-FWK-04', 'Publish khung đánh giá', [['SCR-17', '#/pm/frameworks', 'pm']]],
    ['FR-FWK-05', 'Tạo phiên bản khung mới', [['SCR-17', '#/pm/frameworks', 'pm']]],
    ['FR-FWK-06', 'Seed khung cho các mốc', [['SCR-17', '#/pm/frameworks', 'pm']], 'Seeder lúc deploy; màn chỉ hiện nguồn gốc'],
    ['FR-FWK-07', 'Lịch sử phiên bản tiêu chí', [['SCR-19', '#/frameworks/3/history', 'cnc']]],
  ],
  'SCH — Xếp lịch': [
    ['FR-SCH-01', 'Quản lý khuôn slot trong ngày', [['SCR-16', '#/admin/catalogs', 'admin']]],
    ['FR-SCH-02', 'Sinh slot cho ngày review', [['SCR-25', '#/pm/schedule', 'pm']]],
    ['FR-SCH-03', 'Giảng viên đăng ký lịch rảnh', [['SCR-30', '#/me/availability', 'sup']]],
    ['FR-SCH-04', 'Nhóm đăng ký lịch rảnh', [['SCR-52', '#/team/availability', 'ldr']]],
    ['FR-SCH-05', 'Chạy xếp lịch pha 1', [['SCR-25', '#/pm/schedule', 'pm']]],
    ['FR-SCH-06', 'So sánh và áp dụng lần chạy', [['SCR-25', '#/pm/schedule', 'pm']]],
    ['FR-SCH-07', 'Lập hội đồng và xếp lịch thủ công', [['SCR-26', '#/pm/schedule/board', 'pm']]],
    ['FR-SCH-08', 'Quản lý phòng', [['SCR-24', '#/pm/rooms', 'pm']]],
    ['FR-SCH-09', 'Gán phòng pha 2', [['SCR-25', '#/pm/schedule', 'pm']]],
    ['FR-SCH-10', 'Công bố lịch', [['SCR-25', '#/pm/schedule', 'pm']]],
    ['FR-SCH-11', 'Xem lịch của mình', [['SCR-31', '#/me/schedule', 'cnc'], ['SCR-40', '#/cnc/sessions', 'cnc']]],
    ['FR-SCH-12', 'Huỷ hoặc xếp lại lượt review', [['SCR-26', '#/pm/schedule/board', 'pm']]],
    ['FR-SCH-13', 'Thay thành viên hội đồng', [['SCR-26', '#/pm/schedule/board', 'pm']]],
  ],
  'EVD — Minh chứng': [
    ['FR-EVD-01', 'Tải tài liệu theo tag', [['SCR-53', '#/team/evidence?s=before', 'ldr']]],
    ['FR-EVD-02', 'Liệt kê và lọc tài liệu', [['SCR-53', '#/team/evidence', 'ldr'], ['SCR-41', '#/cnc/sessions/311/dossier', 'cnc']]],
    ['FR-EVD-03', 'Tải xuống tài liệu', [['SCR-41', '#/cnc/sessions/311/dossier', 'cnc']]],
    ['FR-EVD-04', 'Finalize bộ minh chứng', [['SCR-53', '#/team/evidence?s=before', 'ldr']]],
    ['FR-EVD-05', 'Niêm phong bộ minh chứng', [['SCR-53', '#/team/evidence', 'ldr']], 'Job nền mỗi 5 phút; màn hiện kết quả'],
    ['FR-EVD-06', 'Quản lý tag tài liệu', [['SCR-16', '#/admin/catalogs', 'admin']]],
    ['FR-EVD-07', 'Đăng ký repository GitHub', [['SCR-54', '#/team/repository', 'ldr']]],
    ['FR-EVD-08', 'Huỷ Finalize', [['SCR-53', '#/team/evidence?s=finalized', 'ldr']]],
  ],
  'OBS — Ghi nhận của các nguồn': [
    ['FR-OBS-01', 'Ghi đánh giá Internal', [['SCR-35', '#/sup/teams/FA26SE108/internal?s=before', 'sup']]],
    ['FR-OBS-02', 'Khai bảng đóng góp', [['SCR-51', '#/team/declarations?tab=contrib', 'ldr'], ['SCR-34 xác nhận', '#/sup/teams/FA26SE108/declarations?tab=contrib', 'sup']]],
    ['FR-OBS-03', 'Nhập điểm OGA', [['SCR-35', '#/sup/teams/FA26SE108/internal', 'sup']]],
    ['FR-OBS-04', 'Ghi đánh giá External', [['SCR-42', '#/cnc/sessions/311?tab=judg', 'cnc']]],
    ['FR-OBS-05', 'Ghi kết quả demo', [['SCR-42', '#/cnc/sessions/311?tab=demo', 'cnc']]],
    ['FR-OBS-06', 'Ghi lỗi phát hiện khi demo', [['SCR-42', '#/cnc/sessions/311?tab=defects', 'cnc']]],
    ['FR-OBS-07', 'Điểm danh', [['SCR-42', '#/cnc/sessions/311?tab=att', 'cnc']]],
    ['FR-OBS-08', 'Sinh hồ sơ minh chứng', [['SCR-41', '#/cnc/sessions/311/dossier', 'cnc']], 'Job nền sau niêm phong'],
    ['FR-OBS-09', 'Tính điều kiện cá nhân', [['SCR-32', '#/sup/teams', 'sup']], 'Job nền; cảnh báo trước buổi'],
    ['FR-OBS-10', 'Mở, khoá và đóng lượt review', [['SCR-42', '#/cnc/sessions/311', 'cnc']]],
    ['FR-OBS-11', 'Biên bản đồng thời nhiều người', [['SCR-42', '#/cnc/sessions/311?tab=min', 'cnc']]],
  ],
  'AI — AI Assessment Service': [
    ['FR-AI-01', 'Kích hoạt một lần chạy AI', [['SCR-42', '#/cnc/sessions/311?tab=matrix', 'cnc']]],
    ['FR-AI-02', 'Thực hiện các kiểm tra AI', [['SCR-42', '#/cnc/sessions/311?tab=matrix', 'cnc']], 'Chạy nền; màn hiện trạng thái run'],
    ['FR-AI-03', 'Báo phát hiện của AI', [['SCR-42', '#/cnc/sessions/311?tab=matrix', 'cnc']], 'Chỉ đọc được sau khi khoá đánh giá'],
    ['FR-AI-04', 'Xác nhận hoặc bác bỏ phát hiện', [['SCR-42', '#/cnc/sessions/311?tab=matrix', 'cnc']]],
    ['FR-AI-05', 'Bật và tắt AI theo kỳ', [['SCR-14', '#/admin/settings', 'admin']]],
  ],
  'ANL — Analytics Engine': [
    ['FR-ANL-01', 'Đồng bộ commit và pull request', [['SCR-54', '#/team/repository', 'ldr']], 'Job nền; màn hiện lần đồng bộ'],
    ['FR-ANL-02', 'Chụp snapshot lúc niêm phong', [['SCR-53', '#/team/evidence', 'ldr']], 'Job nền'],
    ['FR-ANL-03', 'Dashboard phân tích repository', [['SCR-36', '#/sup/teams/FA26SE108/analytics', 'sup'], ['SCR-56', '#/team/analytics', 'ldr']]],
    ['FR-ANL-04', 'Cảnh báo sớm trước mốc', [['SCR-36', '#/sup/teams/FA26SE108/analytics', 'sup'], ['SCR-03', '#/', 'sup']]],
  ],
  'TRI — Triangulation và quyết định': [
    ['FR-TRI-01', 'Dẫn xuất quan sát', [['SCR-42 ma trận', '#/cnc/sessions/311?tab=matrix', 'cnc']], 'Ô có chữ "dẫn xuất"'],
    ['FR-TRI-02', 'Tính kết quả nhận định (TRI-2)', [['SCR-42 ma trận', '#/cnc/sessions/311?tab=matrix', 'cnc']]],
    ['FR-TRI-03', 'Ma trận triangulation', [['SCR-42', '#/cnc/sessions/311?tab=matrix', 'cnc'], ['SCR-27', '#/pm/progress', 'pm']]],
    ['FR-TRI-04', 'Xử lý xung đột giữa các nguồn', [['SCR-42', '#/cnc/sessions/311?tab=matrix', 'cnc']]],
    ['FR-TRI-05', 'Tính kết luận gợi ý', [['SCR-42', '#/cnc/sessions/311?tab=decision', 'cnc']]],
    ['FR-TRI-06', 'Soạn quyết định mốc', [['SCR-42', '#/cnc/sessions/311?tab=decision', 'cnc']]],
    ['FR-TRI-07', 'Tạo mục cần xử lý', [['SCR-42', '#/cnc/sessions/311?tab=decision', 'cnc']]],
    ['FR-TRI-08', 'Duyệt quyết định', [['SCR-42', '#/cnc/sessions/311?tab=decision', 'cnc']]],
    ['FR-TRI-09', 'Công bố quyết định', [['SCR-42', '#/cnc/sessions/311?tab=decision', 'cnc']]],
    ['FR-TRI-10', 'Theo dõi hạn chỉnh sửa', [['SCR-27', '#/pm/progress', 'pm']]],
    ['FR-TRI-11', 'Phản hồi mục cần xử lý', [['SCR-58', '#/team/action-items', 'ldr']]],
    ['FR-TRI-12', 'Xác nhận phản hồi', [['SCR-58', '#/team/action-items', 'sup']]],
    ['FR-TRI-13', 'Chấm điểm và tổng hợp ở Hội đồng 1.2', [['SCR-42 tab Điểm', '#/cnc/sessions/311?tab=scores', 'cnc']]],
    ['FR-TRI-14', 'Chuyển hạng mục không đạt sang Hội đồng 2', [['SCR-29', '#/pm/carry-over', 'pm']]],
  ],
  'RPT — Báo cáo': [
    ['FR-RPT-01', 'Dashboard tiến độ mốc', [['SCR-27', '#/pm/progress', 'pm'], ['SCR-03', '#/', 'pm']]],
    ['FR-RPT-02', 'Xuất tổng hợp mốc', [['SCR-28', '#/pm/exports', 'pm']]],
    ['FR-RPT-03', 'Xem quyết định đã công bố', [['SCR-57', '#/team/results', 'mem']]],
    ['FR-RPT-04', 'Thông báo trong ứng dụng', [['SCR-05', '#/notifications', 'ldr']]],
    ['FR-RPT-05', 'Xuất bộ dữ liệu nghiên cứu ẩn danh', [['SCR-28', '#/pm/exports', 'pm']]],
  ],
};
const PERSONA_LABEL = (k) => window.DB.personas[k].label;

route('/map', { scr: null, title: 'Bản đồ FR' }, () => {
  const total = Object.values(FR).reduce((a, l) => a + l.length, 0);
  const q = ui('frq', '').trim().toLowerCase();
  const personas = Object.values(S.d.personas);
  const intro = `<div class="grid">
    ${section('Cách xem prototype', `<div class="stack" style="--gap:.75rem">
      <p class="measure">Prototype dựng lại đúng hệ thiết kế đang dùng ở frontend (DESIGN.md — "Hệ biển chỉ dẫn khuôn viên") với dữ liệu giả của kỳ Fall 2026, dừng ở giữa tuần Hội đồng 1.1. Mọi thao tác chạy trong trình duyệt; không có backend, tải lại trang là về dữ liệu ban đầu.</p>
      <ul class="list tight">
        <li><span class="m">Đổi vai</span> ở thanh trên cùng — mỗi vai thấy thanh bên, bảng vận hành và quyền khác nhau. Mở một màn không thuộc vai sẽ thấy đúng thông báo chặn (thiếu role, thiếu phân công, hoặc chưa khoá đánh giá).</li>
        <li><span class="m">Kịch bản mô phỏng</span> — khung nét đứt trên một số màn để xem trạng thái khác, ví dụ trước và sau niêm phong.</li>
        <li><span class="m">Màn quan trọng nhất</span> là phiên hội đồng ${btn('Mở SCR-42', { href: '#/cnc/sessions/311', persona: 'cnc', v: 'sm', icon: 'gavel' })} — bấm "Khoá đánh giá" để thấy bằng chứng Industry hiện ra.</li>
      </ul></div>`, { cls: 'c7', aside: `${total} FR · 44 màn` })}
    ${section('Sáu vai', `<ul class="list tight">${personas.map((p) => `<li class="row between"><span>${np(p.name, `${p.label} · ${p.assignment || p.roles.join(', ')}`)}</span>${btn('Xem với vai này', { href: '#/', persona: p.key, v: 'sm' })}</li>`).join('')}</ul>`, { cls: 'c5' })}
  </div>`;
  const groups = Object.entries(FR).map(([mod, list]) => {
    const rows = list.filter(([c, n]) => !q || (c + ' ' + n).toLowerCase().includes(q));
    if (!rows.length) return '';
    return section(mod, table([{ h: 'Mã', w: '7.5rem' }, 'Function', { h: 'Xem ở', w: '40%' }],
      rows.map(([c, n, links, nt]) => [`<span class="fr-code">${c}</span>`, `${n}${nt ? `<span class="meta">${nt}</span>` : ''}`,
        links.map(([l, h, p]) => `<a class="chip-link" href="${h}" data-persona="${p}">${l} <span class="muted">· ${PERSONA_LABEL(p)}</span></a>`).join('')]),
      { caption: mod }), { aside: `${list.length} function` });
  }).join('');
  return page({
    title: 'Bản đồ FR', desc: 'Mỗi function của SRS §3.2 dẫn tới đúng màn và đúng vai. Bấm một ô để chuyển vai và mở màn đó.',
    body: `${intro}<div class="mt6" style="max-width:24rem">${field('Lọc function', input({ inp: 'frq', value: ui('frq', ''), ph: 'Mã hoặc tên, ví dụ TRI-04' }), 'Gõ rồi bấm Lọc')}<div class="mt2">${btn('Lọc', { act: 'ui', arg: 'noop|1', icon: 'search' })}</div></div><div class="stack mt6" style="--gap:3rem">${groups || '<p class="empty">Không có function nào khớp.</p>'}</div>`,
  });
});

/* ---------------- SCR-01 đăng nhập ---------------- */
const PILLARS = [
  ['internal', 'Nhóm tự khai tiến độ và đóng góp, giảng viên hướng dẫn xác nhận.'],
  ['external', 'Hội đồng quan sát trực tiếp trong buổi đánh giá.'],
  ['industry', 'Analytics Engine, quy tắc hệ thống và AI đọc minh chứng.'],
];
function triangle() {
  const st = [['internal', 40, 70, 40, 40, 'middle'], ['external', 320, 70, 320, 40, 'middle'], ['industry', 180, 290, 198, 296, 'start']];
  return `<svg viewBox="0 0 360 330" style="width:100%;max-width:17rem;height:auto;overflow:visible" role="img" aria-label="Ba trụ bằng chứng cùng chụm về một nhận định">
    <path d="M40 70 L320 70 L180 290 Z" fill="none" stroke="var(--subtle)" stroke-width="1" stroke-dasharray="2 5"/>
    ${st.map(([p, x, y], i) => `<line x1="${x}" y1="${y}" x2="180" y2="150" stroke="var(--${p})" stroke-width="2" stroke-linecap="round" pathLength="1" class="survey-ray" style="animation-delay:${i * 120}ms"/>`).join('')}
    <g stroke="var(--foreground)" stroke-width="1.75"><line x1="173" y1="150" x2="187" y2="150"/><line x1="180" y1="143" x2="180" y2="157"/></g>
    <line x1="190" y1="158" x2="246" y2="194" stroke="var(--foreground)" stroke-width="1"/>
    <text x="250" y="204" fill="var(--foreground)" font-size="18" font-weight="600">Nhận định</text>
    ${st.map(([p, x, y, lx, ly, a]) => `<g transform="translate(${x} ${y})"><path d="M0 -11 L9.5 5.5 L-9.5 5.5 Z" fill="var(--background)" stroke="var(--${p})" stroke-width="2" stroke-linejoin="round"/><circle r="2.2" fill="var(--${p})"/></g><text x="${lx}" y="${ly}" text-anchor="${a}" fill="var(--foreground)" font-size="18" font-weight="600">${PILLAR_NAME[p]}</text>`).join('')}
  </svg>`;
}
function authLayout(inner) {
  const themes = [['system', 'monitor', 'Theo hệ thống'], ['light', 'sun', 'Sáng'], ['dark', 'moon', 'Tối']];
  const cur = themes.find((t) => t[0] === S.theme);
  return `<div class="auth">
    <aside class="auth-aside">
      <span class="lg-only">${brandLogo(36)}</span>
      <div class="stack" style="--gap:2.5rem">
        <div class="stack" style="--gap:1.25rem"><p class="display">Đánh giá đồ án tốt nghiệp từ ba nguồn bằng chứng.</p>
        <p class="lead">Mỗi nhận định được đối chiếu giữa nhóm, hội đồng và dữ liệu phân tích. TriAssess cho thấy chỗ các nguồn đồng thuận và chỗ chúng lệch nhau — con người ra quyết định.</p></div>
        <div class="tri-row">${triangle()}<ul class="stack" style="--gap:1.25rem">${PILLARS.map(([p, t], i) => `<li><span class="line-draw bg-${p}" style="display:block;height:6px;border-radius:9999px;animation-delay:${i * 120}ms" aria-hidden="true"></span><p class="b mt3">${PILLAR_NAME[p]}</p><p class="muted mt1" style="line-height:1.6">${t}</p></li>`).join('')}</ul></div>
      </div>
      <p class="muted">Nền tảng đánh giá đồ án tốt nghiệp · Chương trình Kỹ thuật phần mềm</p>
    </aside>
    <div class="auth-main">
      <div class="row between">${brandLogo(32)}${btn(cur[2], { icon: cur[1], act: 'theme-cycle', title: 'Đổi giao diện: Theo hệ thống → Sáng → Tối' })}</div>
      <div class="center"><div class="box">${inner}</div></div>
      <p class="muted box" style="line-height:1.6">Không có đăng ký tự do — tài khoản đến từ danh sách import của chương trình. Chưa được cấp quyền thì liên hệ Program Manager.</p>
    </div></div>`;
}
ACT['theme-cycle'] = () => { const order = ['system', 'light', 'dark']; ACT.theme(order[(order.indexOf(S.theme) + 1) % 3]); };

route('/login', { scr: 'SCR-01', title: 'Đăng nhập', bare: true }, ({ q }) => {
  if (q.mode && S.ui._loginQ !== location.hash) { S.ui.loginMode = q.mode; S.ui._loginQ = location.hash; }
  const mode = ui('loginMode', 'closed');
  const ended = q.ended ? 'Phiên làm việc đã hết hạn sau 7 ngày không hoạt động. Đăng nhập lại để tiếp tục — refresh token cũ đã bị thu hồi.' : ui('ended', null);
  let body;
  if (mode === 'forgot') {
    body = `<div class="stack"><div><h1 class="page-head" style="display:block"><span style="font-size:1.875rem;font-weight:600;letter-spacing:-.025em">Quên mật khẩu</span></h1><p class="muted mt2">Nhập email trường. Nếu tài khoản có mật khẩu dự phòng, liên kết đặt lại có hiệu lực 30 phút sẽ được gửi tới email đó.</p></div>
      ${ui('forgotSent') ? note('Nếu email có trong hệ thống, liên kết đã được gửi. Kiểm tra cả thư mục Spam. <a class="link" href="#/login" data-act="ui" data-arg="loginMode|reset">Mở liên kết trong email (mô phỏng)</a>', 'mail') : `<form data-sub="forgot" class="stack" style="--gap:.75rem">${field('Email', input({ type: 'email', name: 'email', cls: 'lg', ph: 'ten@fe.edu.vn', req: true }))}${btn('Gửi liên kết đặt lại', { type: 'submit', v: 'primary block' })}</form>`}
      <button type="button" class="link muted" data-act="ui" data-arg="loginMode|password">Quay lại đăng nhập</button></div>`;
  } else if (mode === 'reset') {
    body = `<div class="stack"><div><h1 style="font-size:1.875rem;font-weight:600;letter-spacing:-.025em">Đặt mật khẩu mới</h1><p class="muted mt2">Liên kết dùng một lần. Đặt xong, mọi phiên đang mở của tài khoản bị đăng xuất.</p></div>
      <form data-sub="reset" class="stack" style="--gap:.75rem">${field('Mật khẩu mới', input({ type: 'password', name: 'pw', cls: 'lg', req: true }), 'Ít nhất 10 ký tự, có chữ và số')}${field('Nhập lại', input({ type: 'password', name: 'pw2', cls: 'lg', req: true }))}${btn('Đặt mật khẩu', { type: 'submit', v: 'primary block' })}</form></div>`;
  } else {
    body = `<div class="stack" style="--gap:1.5rem">
      <div><h1 style="font-size:1.875rem;line-height:2.25rem;font-weight:600;letter-spacing:-.025em">Đăng nhập</h1><p class="muted mt2">Dùng tài khoản Google của trường.</p></div>
      ${ended ? `<div role="status">${note(ended)}</div>` : ''}
      <button type="button" class="btn-google" data-act="login">${`<span class="g">${GOOGLE_G}</span>`}Đăng nhập với Google${ic('arrow-right', 'arr')}</button>
      <div style="border-top:1px solid var(--border);padding-top:1rem">
        <button type="button" class="disclose" aria-expanded="${mode === 'password'}" data-act="ui" data-arg="loginMode|${mode === 'password' ? 'closed' : 'password'}">Dùng mật khẩu dự phòng${ic('chevron-down')}</button>
        ${mode === 'password' ? `<form data-sub="pwlogin" class="stack mt4" style="--gap:.75rem">
          ${field('Email', input({ type: 'email', name: 'email', cls: 'lg', value: P().email }))}
          ${field('Mật khẩu', input({ type: 'password', name: 'pw', cls: 'lg ' + (ui('pwErr') ? 'bad' : '') }), null)}
          ${ui('pwErr') ? `<p class="xs danger">Email hoặc mật khẩu không đúng. Còn 3 lần thử trước khi tài khoản bị tạm khoá 15 phút.</p>` : ''}
          <div class="row between">${btn('Đăng nhập', { type: 'submit' })}<button type="button" class="link muted" data-act="ui" data-arg="loginMode|forgot">Quên mật khẩu</button></div>
          <p class="xs muted">Gõ sai mật khẩu bất kỳ để xem thông báo lỗi; để trống để đăng nhập.</p></form>` : ''}
      </div></div>`;
  }
  return authLayout(body);
});
ACT['login'] = () => { S.ui.ended = null; go(S.ui.privacyAck ? '/' : '/privacy-notice'); };
SUB['pwlogin'] = (f) => { if (f.get('pw')) { S.ui.pwErr = true; render(); } else { S.ui.pwErr = false; ACT.login(); } };
SUB['forgot'] = () => { S.ui.forgotSent = true; render(); };
SUB['reset'] = () => { S.ui.loginMode = 'closed'; S.ui.forgotSent = false; S.ui.ended = 'Đã đặt mật khẩu mới. Đăng nhập lại bằng mật khẩu đó hoặc bằng Google.'; render(); };

/* ---------------- SCR-02 thông báo xử lý dữ liệu (màn chặn) ---------------- */
route('/privacy-notice', { scr: 'SCR-02', title: 'Thông báo xử lý dữ liệu', bare: true }, () => {
  const v = S.d.privacy.current;
  return `<div class="page narrow" style="max-width:820px">
    <div class="row between">${brandLogo(28)}<a class="link muted" href="#/login" data-act="logout">Đăng xuất</a></div>
    <div class="page-head mt6"><div><h1>Thông báo xử lý dữ liệu<span class="scr figures">SCR-02</span></h1>
    <p class="desc">Phiên bản ${fig('v' + v.version)} có hiệu lực từ ${fig(v.effective)}. Bạn cần đọc và xác nhận trước khi dùng TriAssess — chưa xác nhận thì mọi trang khác đều bị chặn.</p></div></div>
    <div class="page-body grid">
      <div class="c8">${section('Nội dung', `<div class="notice-doc">
        <p>TriAssess do chương trình Kỹ thuật phần mềm vận hành để hỗ trợ đánh giá đồ án SEP490. Thông báo này nói rõ dữ liệu nào được thu thập, dùng vào việc gì và ai được xem.</p>
        <h3>Dữ liệu được xử lý</h3><ul><li>Họ tên, email trường, role và phân công trong kỳ.</li><li>Tài liệu nhóm nộp, lịch sử commit và pull request của repository đã đăng ký.</li><li>Đánh giá của GVHD và hội đồng, kết quả kiểm tra tự động và AI.</li></ul>
        <h3>Ai được xem</h3><p>Mỗi người chỉ thấy dữ liệu của nhóm và lượt review mình được phân công. Bằng chứng công cụ được che với hội đồng tới khi hội đồng khoá đánh giá ban đầu.</p>
        <h3>AI không ra quyết định</h3><p>Kết quả AI và Analytics chỉ là một nguồn bằng chứng. Mọi kết luận do con người chọn và ký.</p>
        <h3>Nghiên cứu</h3><p>Dữ liệu ẩn danh có thể được dùng cho nghiên cứu về đánh giá đồ án nếu bạn đồng ý. Đồng ý là tuỳ chọn, đổi được bất kỳ lúc nào ở Tài khoản của tôi, và không ảnh hưởng tới kết quả của bạn.</p></div>`, { aside: 'v2 · thay v1 ngày 20/11/2026' })}</div>
      <div class="c4">${section('Xác nhận', `<div class="stack" style="--gap:.75rem">
        ${check('Tôi đồng ý cho dùng dữ liệu ẩn danh của mình cho nghiên cứu', { chg: 'consent', on: !!ui('consent') })}
        <p class="xs muted">Không bắt buộc. Bỏ trống vẫn dùng hệ thống bình thường.</p>
        ${btn('Tôi đã đọc và xác nhận', { v: 'primary block', act: 'ack', icon: 'check' })}
        <p class="xs muted">Lần xác nhận được ghi lại kèm thời điểm và phiên bản. Khi thông báo lên phiên bản mới, màn này hiện lại.</p></div>`)}</div>
    </div></div>`;
});
CHG['consent'] = (v) => { S.ui.consent = v; };
ACT['ack'] = () => { S.ui.privacyAck = true; S.flash = 'Đã xác nhận thông báo xử lý dữ liệu v2.'; go('/'); };

/* ---------------- SCR-03 bảng vận hành ---------------- */
function todo(items) {
  return `<ul class="list">${items.map(([t, meta, href, cta, tone]) => `<li class="row between" style="flex-wrap:nowrap;align-items:flex-start"><span style="min-width:0"><span class="block ${tone === 'alert' ? 'danger m' : ''}">${t}</span><span class="block xs muted">${meta}</span></span>${href ? btn(cta || 'Mở', { href, v: 'sm' }) : ''}</li>`).join('')}</ul>`;
}
function sessionsList(list, link) {
  if (!list.length) return '<p class="empty">Không có buổi nào sắp tới.</p>';
  return table([{ h: 'Giờ', w: '9rem' }, 'Nhóm', 'Phòng', 'Vai của bạn', { h: 'Trạng thái', w: '8rem' }, { h: 'Mở', sr: true, w: '5rem' }],
    list.map((s) => [`${fig(s.time)}<span class="meta figures">${s.date}</span>`, `<span class="figures m">${s.team}</span><span class="meta">${s.round}</span>`, fig(s.room), s.myRole || missing('—'), s.status === 'Đang mở' ? tag('Đang mở', 'strong') : tag(s.status), link ? btn('Mở', { href: `#/cnc/sessions/${s.id}`, v: 'sm' }) : '']), { caption: 'Buổi hội đồng' });
}
route('/', { scr: 'SCR-03', title: 'Bảng vận hành' }, ({ p }) => {
  const d = S.d;
  const head = (desc) => ({ title: 'Bảng vận hành', scr: 'SCR-03', desc, actions: `<p class="figures muted">Cập nhật lúc ${d.now}</p>${btn('Tải lại', { icon: 'refresh-cw', act: 'sim', arg: 'Đã tải lại dữ liệu.' })}` });
  if (p === 'admin') {
    const roles = [['Admin', 1], ['Program Manager', 1], ['Lecturer', 9], ['Student', 28]];
    const pv = d.privacy.current;
    return page({ ...head('Tình trạng tài khoản, thông báo xử lý dữ liệu và thay đổi gần đây của nền tảng.'), body: `<div class="grid">
      ${section('Tài khoản', table(['Role', { h: 'Hoạt động', num: true }, { h: 'Vô hiệu hoá', num: true }, { h: 'Chưa đăng nhập', num: true }], [...roles.map(([r, n]) => [r, n, r === 'Lecturer' ? 1 : 0, r === 'Lecturer' ? 1 : r === 'Student' ? 2 : 0]), { cls: 'total', cells: ['Tổng', 39, 1, 3] }], { caption: 'Tài khoản theo role' }), { cls: 'c7', aside: 'theo role' })}
      ${section('Thông báo xử lý dữ liệu', `<p class="b" style="font-size:1.25rem">${pv.total - pv.confirmed} người đang bị chặn</p><p class="muted mt1">chưa xác nhận v${pv.version}, hiệu lực ${pv.effective}</p><div class="mt4">${ratio([{ pct: (pv.confirmed / pv.total) * 100, label: `${pv.confirmed} đã xác nhận` }, { pct: ((pv.total - pv.confirmed) / pv.total) * 100, cls: 'bad', label: 'đang bị chặn' }])}</div><p class="xs muted figures mt2">${pv.confirmed}/${pv.total} đã xác nhận · bản nháp v${d.privacy.draft.version} chờ đăng</p><div class="mt4">${btn('Xem ai chưa xác nhận', { href: '#/admin/settings', v: 'sm' })}</div>`, { cls: 'c5', aside: 'chưa xác nhận thì bị chặn' })}
      ${section('Hoạt động 7 ngày gần nhất', `<div style="max-width:40rem">${colsChart([14, 22, 9, 3, 2, 31, 18], ['18/11', '19/11', '20/11', '21/11', '22/11', '23/11', '24/11'], 'Số sự kiện audit mỗi ngày', { unit: 'sự kiện' })}<p class="xs muted mt2">Cao nhất 23/11: import sinh viên và niêm phong minh chứng Hội đồng 1.1. Cột nhạt là hôm nay, đang chạy.</p></div><div class="mt6">${auditTable(d.audit.slice(0, 6))}</div>`, { cls: 'c12', aside: '18/11 – 24/11/2026' })}</div>` });
  }
  if (p === 'pm') {
    const m = d.milestones[2];
    return page({ ...head('Mốc đang chạy, việc cần bạn xử lý và tiến độ từng nhóm của kỳ Fall 2026.'), body: `<div class="grid">
      ${section('Hội đồng 1.1 · Đang đánh giá', `${ladder(d.roundStatuses, 4)}<p class="muted mt4">${m.dates} · khung ${fig(m.fw)} · ${m.roles}</p>`, { cls: 'c12', aside: 'mốc 3 / 5' })}
      ${section('Cần xử lý', todo([
        ['Nhóm FA26SE119 chưa có GVHD', 'Không xếp được buổi mà không có GVHD (BR-02 cần biết ai phải tránh)', '#/pm/teams', 'Gán GVHD', 'alert'],
        ['Hội đồng 1.2: 4/6 nhóm đã đăng ký đủ slot', 'Hạn 23:59 28/11/2026 · giảng viên 7/9 đã khai lịch rảnh', '#/pm/progress'],
        ['Lượt xếp lịch #3 chưa áp dụng', 'Hội đồng 1.2 · 6/6 nhóm xếp được, 0 vi phạm chính sách phản biện', '#/pm/schedule', 'So sánh'],
        ['FA26SE104 hạn chỉnh sửa còn 7 ngày', 'Quyết định Hội đồng 1.1: Đạt có chỉnh sửa · hạn 23:59 01/12/2026', '#/pm/progress'],
      ]), { cls: 'c7' })}
      ${section('Hôm nay', sessionsList(d.sessions.filter((s) => s.date === '24/11/2026').map((s) => ({ ...s, myRole: null })), false), { cls: 'c5', aside: '24/11/2026' })}
      ${section('Tiến độ Hội đồng 1.1', progressChart() + '<div class="mt6"></div>' + progressTable(), { cls: 'c12', aside: '6 nhóm' })}</div>` });
  }
  if (p === 'sup') {
    return page({ ...head('Việc của bạn với ba nhóm hướng dẫn và các buổi được xếp.'), body: `<div class="grid">
      ${section('Cần xử lý', todo([
        ['Cao Minh Trí (FA26SE108) không đủ điều kiện cá nhân', 'S2: dự 72% buổi họp (cần ≥ 80%) · tính lúc 08:00 24/11 · buổi hội đồng 09:30 hôm nay', '#/sup/teams', 'Xem', 'alert'],
        ['2 phản hồi mục cần xử lý chờ xác nhận', 'FA26SE108 · Review 2: AI-R2-01, AI-R2-02', '#/team/action-items', 'Xác nhận'],
        ['Cảnh báo sớm: FA26SE112 không có commit 9 ngày', 'Analytics Engine · trước Hội đồng 1.2', '#/sup/teams/FA26SE112/analytics'],
        ['4 use case của FA26SE115 chờ xác nhận', 'Sổ use case khoá khi niêm phong Hội đồng 1.1 — 25/11', '#/sup/teams/FA26SE115/declarations', 'Xác nhận'],
        ['Khai lịch rảnh Hội đồng 1.2', 'Bạn chưa khai · hạn 23:59 28/11/2026', '#/me/availability', 'Khai'],
      ]), { cls: 'c7' })}
      ${section('Buổi sắp tới', sessionsList(d.sessions.filter((s) => s.id === 314).map((s) => ({ ...s, myRole: 'Phản biện' })), false), { cls: 'c5' })}
      ${section('Nhóm hướng dẫn', supTeamsTable(), { cls: 'c12', aside: '3 nhóm · Fall 2026' })}</div>` });
  }
  if (p === 'cnc') {
    return page({ ...head('Các buổi hội đồng của bạn và việc cần làm trước buổi.'), body: `<div class="grid">
      ${section('Hôm nay', sessionsList(d.sessions.filter((s) => s.myRole && s.date === '24/11/2026'), true), { cls: 'c12', aside: '24/11/2026 · P.502' })}
      ${section('Trước buổi', todo([
        ['Đọc hồ sơ minh chứng FA26SE108', 'Bộ minh chứng đã niêm phong lúc 08:00 · thiếu Report6 · phần Industry còn che', '#/cnc/sessions/311/dossier', 'Mở hồ sơ'],
        ['Đọc hồ sơ minh chứng FA26SE101', 'Niêm phong lúc 09:00', '#/cnc/sessions/312/dossier', 'Mở hồ sơ'],
        ['Khai lịch rảnh Hội đồng 1.2', 'Đã khai 6 slot · hạn 23:59 28/11/2026', '#/me/availability', 'Sửa'],
      ]), { cls: 'c7' })}
      ${section('Sắp tới', sessionsList(d.sessions.filter((s) => s.myRole && s.date !== '24/11/2026'), true), { cls: 'c5' })}</div>` });
  }
  // sinh viên
  const ldr = p === 'ldr';
  return page({ ...head('FA26SE108 · CampusRide — tình trạng của nhóm ở mốc hiện tại.'), body: `<div class="grid">
    ${section('Hội đồng 1.1 · buổi của nhóm hôm nay', `${dl([['Giờ', fig('09:30–10:15 · 24/11/2026')], ['Phòng', fig('P.502')], ['Hội đồng', 'Phạm Thị Lan (Chủ tịch) · Ngô Quốc Bảo · Vũ Khánh Linh'], ['Bộ minh chứng', `${tag('Đã niêm phong', 'strong')} ${tag('Thiếu Report6', 'alert')}`], ['Commit được chấm', fig('a41c9e2 · 23:58 21/11/2026')]])}`, { cls: 'c7' })}
    ${section(ldr ? 'Việc của Leader' : 'Việc của nhóm', todo([
      ['Đăng ký slot Hội đồng 1.2', 'Đã chọn 1/3 slot bắt buộc · hạn 23:59 28/11/2026', '#/team/availability', ldr ? 'Đăng ký' : 'Xem'],
      ['Phản hồi mục cần xử lý AI-R2-03', 'Bảng đóng góp tuần 6–8 lệch lịch sử commit', '#/team/action-items', ldr ? 'Phản hồi' : 'Xem'],
      ['Mục AI-R2-04 bị bác', 'GVHD: mục khai còn chung chung', '#/team/action-items', 'Xem', 'alert'],
    ]), { cls: 'c5' })}
    ${section('Điều kiện cá nhân', table(['Sinh viên', 'OGA hiện tại', 'Dự họp GVHD', 'Điều kiện'], S.d.teams[2].members.map(([n]) => {
      const o = S.d.ogaScores[n]; const avg = (o.slice(0, 6).reduce((a, b) => a + b, 0) / 6).toFixed(1).replace('.', ',');
      const bad = n === 'Cao Minh Trí';
      return { cls: !ldr && n !== P().name ? 'dim' : '', cells: [n + (n === P().name ? ' <span class="xs muted">(bạn)</span>' : ''), fig(avg), fig(bad ? '72%' : '92%'), bad ? tag('Không đạt S2', 'alert') : tag('Đạt')] };
    }), { caption: 'Điều kiện cá nhân' }) + `<p class="xs muted mt2">Tính lại mỗi khi OGA hoặc điểm danh đổi. ${ldr ? '' : 'Bạn thấy đủ danh sách vì cùng nhóm; điểm chi tiết chỉ hiện của chính bạn.'}</p>`, { cls: 'c12' })}</div>` });
});

/* ---------------- SCR-04 tài khoản ---------------- */
route('/account', { scr: 'SCR-04', title: 'Tài khoản của tôi' }, ({ q }) => {
  const p = P();
  const student = ['ldr', 'mem'].includes(S.persona);
  const gh = ui('gh-' + S.persona, student ? (S.persona === 'ldr' ? 'giahuy-do' : 'ngocanh-vo') : '');
  return page({ title: 'Tài khoản của tôi', scr: 'SCR-04', narrow: true, desc: 'Thông tin tài khoản, mật khẩu dự phòng, GitHub username và lựa chọn dữ liệu nghiên cứu.', body: `<div class="grid">
    ${section('Hồ sơ', dl([['Họ tên', p.name], ['Email', p.email], ['Role', p.roles.join(' · ')], ['Phân công', p.assignment || missing('Không có phân công trong kỳ')], ['Đăng nhập bằng', 'Google · mật khẩu dự phòng ' + (p.hasPassword ? 'đã đặt' : 'chưa đặt')], ['Thông báo xử lý dữ liệu', `Đã xác nhận ${fig('v2')} lúc ${fig('08:12 21/11/2026')}`]]) + `<p class="xs muted mt2">Họ tên, email và role đến từ danh sách import — sửa ở màn của Admin, không sửa ở đây.</p>`, { cls: 'c7' })}
    <div class="c5 stack" style="--gap:3rem">
    ${section(p.hasPassword ? 'Đổi mật khẩu' : 'Đặt mật khẩu dự phòng', `<form data-sub="pw" class="stack" style="--gap:.75rem">
      ${!p.hasPassword ? note('Mật khẩu dự phòng dùng khi Google không đăng nhập được. Bạn vẫn đăng nhập Google bình thường.') : field('Mật khẩu hiện tại', `<input class="input" type="password" name="cur" ${q.focus === 'pw' ? 'autofocus' : ''} required>`)}
      ${field('Mật khẩu mới', input({ type: 'password', name: 'pw', req: true }), 'Ít nhất 10 ký tự, có chữ và số')}
      ${field('Nhập lại mật khẩu mới', input({ type: 'password', name: 'pw2', req: true }))}
      <div>${btn(p.hasPassword ? 'Đổi mật khẩu' : 'Đặt mật khẩu', { type: 'submit' })}</div></form>`, { aside: 'FR-AUTH-03' })}
    ${section('GitHub username', `<form data-sub="gh" class="stack" style="--gap:.75rem">${field('Username', input({ name: 'gh', value: gh, ph: 'ví dụ giahuy-do', inp: 'gh-' + S.persona }), 'Dùng để khớp commit với bạn trong phân tích repository. Bỏ trống để gỡ.')}
      ${student ? '' : `<p class="xs muted">Giảng viên khai nếu muốn xem đóng góp của chính mình — không bắt buộc.</p>`}
      <div>${btn('Lưu username', { type: 'submit' })}</div></form>`, { aside: 'FR-USR-04' })}
    ${section('Dữ liệu nghiên cứu', `${check('Đồng ý cho dùng dữ liệu ẩn danh của tôi cho nghiên cứu', { chg: 'consent2', on: ui('consent2', true) })}<p class="xs muted mt2">Đổi lúc nào cũng được. Lần xuất dữ liệu sau chỉ gồm người đang đồng ý; bản đã xuất không thu hồi được.</p>`, { aside: 'FR-USR-05' })}
    </div></div>` });
});
SUB['pw'] = () => { S.d.personas[S.persona].hasPassword = true; done('Đã lưu mật khẩu dự phòng. Các phiên khác của bạn đã bị đăng xuất.'); };
SUB['gh'] = (f) => done(f.get('gh') ? `Đã lưu GitHub username ${esc(f.get('gh'))}. Lần đồng bộ sau sẽ khớp commit theo tên này.` : 'Đã gỡ GitHub username.');
CHG['consent2'] = (v) => { S.ui.consent2 = v; done(v ? 'Đã ghi nhận đồng ý nghiên cứu.' : 'Đã rút đồng ý nghiên cứu. Lần xuất sau không gồm dữ liệu của bạn.'); };

/* ---------------- SCR-05 thông báo ---------------- */
route('/notifications', { scr: 'SCR-05', title: 'Thông báo' }, () => {
  const f = ui('nf', 'all');
  const list = S.d.notifications.filter((n) => f === 'all' || n.unread);
  const unread = S.d.notifications.filter((n) => n.unread).length;
  return page({ title: 'Thông báo', scr: 'SCR-05', narrow: true, desc: 'Thông báo trong ứng dụng. Thông báo quan trọng cũng được gửi qua email trường.',
    actions: btn('Đánh dấu đã đọc hết', { icon: 'check-check', act: 'readall', dis: !unread }),
    body: section('Hộp thông báo', `<div class="row between">${tabs([{ label: 'Tất cả', act: 'ui', arg: 'nf|all', on: f === 'all', cnt: S.d.notifications.length }, { label: 'Chưa đọc', act: 'ui', arg: 'nf|unread', on: f === 'unread', cnt: unread }], 'Lọc thông báo')}</div>
      ${list.length ? `<ul class="list mt4">${list.map((n) => `<li class="row between" style="flex-wrap:nowrap;align-items:flex-start;gap:1rem"><span style="min-width:0"><span class="block ${n.unread ? 'b' : ''}">${n.unread ? '<span class="sr-only">Chưa đọc: </span>' : ''}${n.title}</span><span class="block muted mt1">${n.body}</span><span class="block xs muted figures mt1">${n.at}${n.unread ? ' · chưa đọc' : ''}</span></span>${btn('Mở', { href: n.link, v: 'sm' })}</li>`).join('')}</ul>` : '<p class="empty mt4">Không có thông báo chưa đọc.</p>'}`, { aside: `${unread} chưa đọc` }) });
});
ACT['readall'] = () => { S.d.notifications.forEach((n) => (n.unread = false)); done('Đã đánh dấu đọc hết.'); };
