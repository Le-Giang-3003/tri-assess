// Dữ liệu giả của prototype — mọi tên, email, mã đều hư cấu (PRODUCT.md: không dùng dữ liệu thật).
// Thời điểm mô phỏng: 09:40 thứ Ba 24/11/2026, giữa tuần Hội đồng 1.1 của kỳ Fall 2026.

window.DB = {
  now: '09:40 24/11/2026',

  personas: {
    admin: { key: 'admin', label: 'Admin', name: 'Trần Minh Quân', email: 'quantm@fe.edu.vn', roles: ['Admin'], hasPassword: true },
    pm: { key: 'pm', label: 'Program Manager', name: 'Nguyễn Thu Hà', email: 'hant@fe.edu.vn', roles: ['Program Manager', 'Lecturer'], hasPassword: true },
    sup: { key: 'sup', label: 'GVHD', name: 'Lê Văn Phúc', email: 'phuclv@fe.edu.vn', roles: ['Lecturer'], assignment: 'GVHD của 3 nhóm', hasPassword: false },
    cnc: { key: 'cnc', label: 'Hội đồng', name: 'Phạm Thị Lan', email: 'lanpt@fe.edu.vn', roles: ['Lecturer'], assignment: 'Chủ tịch HĐ 1.1 · phòng P.502', hasPassword: true },
    ldr: { key: 'ldr', label: 'Leader', name: 'Đỗ Gia Huy', email: 'huydgse180123@fpt.edu.vn', roles: ['Student'], assignment: 'Leader FA26SE108', hasPassword: false },
    mem: { key: 'mem', label: 'Member', name: 'Võ Ngọc Anh', email: 'anhvnse180456@fpt.edu.vn', roles: ['Student'], assignment: 'Member FA26SE108', hasPassword: false },
  },

  terms: [
    { code: 'SP27', name: 'Spring 2027', status: 'Sắp tới', start: '04/01/2027', end: '24/04/2027', baseline: 'Chưa đặt', teams: 0 },
    { code: 'FA26', name: 'Fall 2026', status: 'Đang diễn ra', start: '07/09/2026', end: '20/12/2026', baseline: '23:59 18/10/2026', teams: 6 },
    { code: 'SU26', name: 'Summer 2026', status: 'Đã đóng', start: '04/05/2026', end: '22/08/2026', baseline: '23:59 14/06/2026', teams: 9 },
  ],

  oga: [
    { code: 'R1', name: 'Report 1 — Giới thiệu dự án', weight: 10, until: 'Hội đồng 1.1' },
    { code: 'R2', name: 'Report 2 — Kế hoạch quản lý dự án', weight: 10, until: 'Hội đồng 1.1' },
    { code: 'R3', name: 'Report 3 — Đặc tả yêu cầu', weight: 15, until: 'Hội đồng 1.1' },
    { code: 'R4', name: 'Report 4 — Thiết kế phần mềm', weight: 15, until: 'Hội đồng 1.1' },
    { code: 'R5', name: 'Report 5 — Hiện thực', weight: 20, until: 'Hội đồng 1.1' },
    { code: 'R6', name: 'Report 6 — Kiểm thử', weight: 15, until: 'Hội đồng 1.1' },
    { code: 'R7', name: 'Report 7 — Hướng dẫn và triển khai', weight: 15, until: 'Hội đồng 1.2' },
  ],

  lecturers: [
    { id: 'L01', name: 'Lê Văn Phúc', email: 'phuclv@fe.edu.vn' },
    { id: 'L02', name: 'Phạm Thị Lan', email: 'lanpt@fe.edu.vn' },
    { id: 'L03', name: 'Hoàng Đức Minh', email: 'minhhd@fe.edu.vn' },
    { id: 'L04', name: 'Bùi Thanh Tâm', email: 'tambt@fe.edu.vn' },
    { id: 'L05', name: 'Ngô Quốc Bảo', email: 'baonq@fe.edu.vn' },
    { id: 'L06', name: 'Đặng Thị Mai', email: 'maidt@fe.edu.vn' },
    { id: 'L07', name: 'Trịnh Hữu Nghĩa', email: 'nghiath@fe.edu.vn' },
    { id: 'L08', name: 'Vũ Khánh Linh', email: 'linhvk@fe.edu.vn' },
    { id: 'L09', name: 'Nguyễn Thu Hà', email: 'hant@fe.edu.vn' },
  ],

  teams: [
    { code: 'FA26SE101', name: 'GreenCart — Sàn thương mại nông sản sạch', sup: ['Hoàng Đức Minh'], status: 'Đang hoạt động',
      members: [['Trần Bảo Ngọc', 'L'], ['Lý Minh Khoa'], ['Phan Thảo Vy'], ['Đinh Quang Vinh'], ['Mai Hoàng Long']] },
    { code: 'FA26SE104', name: 'MediQueue — Đặt lịch và xếp hàng khám bệnh', sup: ['Bùi Thanh Tâm'], status: 'Đang hoạt động',
      members: [['Hồ Thanh Bình', 'L'], ['Kiều Mỹ Duyên'], ['Tạ Quang Huy'], ['Lương Gia Bảo']] },
    { code: 'FA26SE108', name: 'CampusRide — Đi chung xe cho sinh viên', sup: ['Lê Văn Phúc'], status: 'Đang hoạt động',
      members: [['Đỗ Gia Huy', 'L'], ['Võ Ngọc Anh'], ['Nguyễn Hải Đăng'], ['Lâm Tú Uyên'], ['Cao Minh Trí']] },
    { code: 'FA26SE112', name: 'LabBook — Quản lý phòng thí nghiệm', sup: ['Lê Văn Phúc'], status: 'Đang hoạt động',
      members: [['Phùng Khánh An', 'L'], ['Đoàn Minh Thư'], ['Quách Bảo Lâm'], ['Hà Phương Nam']] },
    { code: 'FA26SE115', name: 'FinPocket — Quản lý chi tiêu cá nhân', sup: ['Lê Văn Phúc', 'Đặng Thị Mai'], status: 'Đang hoạt động',
      members: [['Châu Nhật Minh', 'L'], ['Tôn Nữ Hạ Vy'], ['Âu Đức Thắng'], ['Giang Thùy Linh'], ['Mạc Văn Toàn']] },
    { code: 'FA26SE119', name: 'StudyHub — Nhóm học tập trực tuyến', sup: [], status: 'Đang hoạt động',
      members: [['Lại Thế Anh'], ['Ninh Hồng Nhung'], ['Triệu Minh Đức'], ['Viên Thảo My']] },
  ],

  milestones: [
    { id: 1, seq: 1, name: 'Review 1', type: 'Review phạm vi', mode: 'Không ra kết quả', fw: 'SE-REVIEW-1 v1', status: 'Đã đóng', dates: '05–09/10/2026', policy: 'Tự do', roles: '2 Phản biện' },
    { id: 2, seq: 2, name: 'Review 2', type: 'Review thiết kế', mode: 'Không ra kết quả', fw: 'SE-REVIEW-2 v1', status: 'Đã đóng', dates: '26–30/10/2026', policy: 'Giữ ít nhất một phản biện cũ', roles: '2 Phản biện' },
    { id: 3, seq: 3, name: 'Hội đồng 1.1', type: 'Hội đồng xét điều kiện', mode: 'Trần nhận định', fw: 'SE-COMMITTEE-1.1 v1', status: 'Đang đánh giá', dates: '23–27/11/2026', policy: 'Toàn bộ phản biện mới', roles: 'Chủ tịch · Phản biện · Thư ký' },
    { id: 4, seq: 4, name: 'Hội đồng 1.2', type: 'Hội đồng bảo vệ', mode: 'Ma trận điểm', fw: 'SE-DEFENSE-1.2 v1', status: 'Đăng ký slot', dates: '07–11/12/2026', policy: 'Tự do', roles: 'Chủ tịch · Phản biện · Thư ký' },
    { id: 5, seq: 5, name: 'Hội đồng 2', type: 'Bảo vệ lần 2', mode: 'Ma trận điểm', fw: null, source: 'Hội đồng 1.1', status: 'Nháp', dates: '14–18/12/2026', policy: 'Giữ ít nhất một phản biện cũ', roles: 'Chủ tịch · Phản biện · Thư ký' },
  ],
  roundStatuses: ['Nháp', 'Đăng ký slot', 'Xếp lịch', 'Nộp minh chứng', 'Đang đánh giá', 'Đã đóng'],

  users: [
    { id: 1, name: 'Trần Minh Quân', email: 'quantm@fe.edu.vn', roles: ['Admin'], status: 'Hoạt động', last: '08:12 24/11/2026', gh: null },
    { id: 2, name: 'Nguyễn Thu Hà', email: 'hant@fe.edu.vn', roles: ['Program Manager', 'Lecturer'], status: 'Hoạt động', last: '09:05 24/11/2026', gh: null },
    { id: 3, name: 'Lê Văn Phúc', email: 'phuclv@fe.edu.vn', roles: ['Lecturer'], status: 'Hoạt động', last: '07:58 24/11/2026', gh: 'phuclv-fpt' },
    { id: 4, name: 'Phạm Thị Lan', email: 'lanpt@fe.edu.vn', roles: ['Lecturer'], status: 'Hoạt động', last: '09:31 24/11/2026', gh: null },
    { id: 5, name: 'Hoàng Đức Minh', email: 'minhhd@fe.edu.vn', roles: ['Lecturer'], status: 'Hoạt động', last: '16:40 23/11/2026', gh: null },
    { id: 6, name: 'Ngô Quốc Bảo', email: 'baonq@fe.edu.vn', roles: ['Lecturer'], status: 'Hoạt động', last: '09:28 24/11/2026', gh: null },
    { id: 7, name: 'Trịnh Hữu Nghĩa', email: 'nghiath@fe.edu.vn', roles: ['Lecturer'], status: 'Vô hiệu hoá', last: '10:02 02/09/2026', gh: null },
    { id: 8, name: 'Vũ Khánh Linh', email: 'linhvk@fe.edu.vn', roles: ['Lecturer'], status: 'Hoạt động', last: null, gh: null },
    { id: 9, name: 'Đỗ Gia Huy', email: 'huydgse180123@fpt.edu.vn', roles: ['Student'], status: 'Hoạt động', last: '21:14 23/11/2026', gh: 'giahuy-do' },
    { id: 10, name: 'Võ Ngọc Anh', email: 'anhvnse180456@fpt.edu.vn', roles: ['Student'], status: 'Hoạt động', last: '22:03 23/11/2026', gh: 'ngocanh-vo' },
    { id: 11, name: 'Nguyễn Hải Đăng', email: 'dangnhse180789@fpt.edu.vn', roles: ['Student'], status: 'Hoạt động', last: '19:47 23/11/2026', gh: 'haidang-dev' },
    { id: 12, name: 'Lâm Tú Uyên', email: 'uyenltse181012@fpt.edu.vn', roles: ['Student'], status: 'Hoạt động', last: '20:30 23/11/2026', gh: 'tuuyen-lam' },
    { id: 13, name: 'Cao Minh Trí', email: 'tricmse181345@fpt.edu.vn', roles: ['Student'], status: 'Hoạt động', last: '11:15 20/11/2026', gh: null },
    { id: 14, name: 'Trần Bảo Ngọc', email: 'ngoctbse180222@fpt.edu.vn', roles: ['Student'], status: 'Hoạt động', last: '08:50 24/11/2026', gh: 'baongoc-t' },
  ],

  audit: [
    { at: '09:31 24/11/2026', who: 'Phạm Thị Lan', meta: 'lanpt@fe.edu.vn · 10.10.4.21', action: 'Mở lượt review', entity: 'ReviewSessions #311', old: 'Scheduled', new: 'Open' },
    { at: '09:05 24/11/2026', who: 'Nguyễn Thu Hà', meta: 'hant@fe.edu.vn · 10.10.4.8', action: 'Cập nhật', entity: 'AssessmentRounds #4', old: 'RequiredTeamSlots: 2', new: 'RequiredTeamSlots: 3' },
    { at: '08:00 24/11/2026', who: null, meta: '—', action: 'Niêm phong', entity: 'Submissions #108-3', old: 'Finalized', new: 'Sealed · IsIncomplete' },
    { at: '17:42 23/11/2026', who: 'Bùi Thanh Tâm', meta: 'tambt@fe.edu.vn · 10.10.4.33', action: 'Công bố quyết định', entity: 'MilestoneDecisions #104-3', old: 'Approved', new: 'Published' },
    { at: '16:10 23/11/2026', who: 'Trần Minh Quân', meta: 'quantm@fe.edu.vn · 10.10.4.2', action: 'Gỡ GitHub username', entity: 'Users #13', old: 'minhtri-cao', new: '(trống)' },
    { at: '14:22 23/11/2026', who: 'Trần Minh Quân', meta: 'quantm@fe.edu.vn · 10.10.4.2', action: 'Cấp role', entity: 'Users #2', old: 'Lecturer', new: 'Lecturer, ProgramManager' },
    { at: '11:03 22/11/2026', who: 'Lê Văn Phúc', meta: 'phuclv@fe.edu.vn · 10.10.4.17', action: 'Xác nhận use case', entity: 'UseCases ×18', old: 'chưa xác nhận', new: 'đã xác nhận' },
    { at: '23:58 21/11/2026', who: 'Đỗ Gia Huy', meta: 'huydgse180123@fpt.edu.vn · 113.161.8.40', action: 'Finalize', entity: 'Submissions #108-3', old: 'Draft', new: 'Finalized' },
    { at: '09:00 20/11/2026', who: 'Trần Minh Quân', meta: 'quantm@fe.edu.vn · 10.10.4.2', action: 'Đăng phiên bản', entity: 'PrivacyNoticeVersions #2', old: '—', new: 'v2 hiệu lực' },
    { at: '15:35 19/11/2026', who: 'Trần Minh Quân', meta: 'quantm@fe.edu.vn · 10.10.4.2', action: 'Vô hiệu hoá', entity: 'Users #7', old: 'Active', new: 'Inactive · nghỉ hưu' },
  ],

  notifications: [
    { id: 1, unread: true, at: '09:31 24/11/2026', title: 'Lượt review FA26SE108 đã mở', body: 'Chủ tịch Phạm Thị Lan mở lượt Hội đồng 1.1 tại P.502.', link: '#/cnc/sessions/311' },
    { id: 2, unread: true, at: '08:00 24/11/2026', title: 'Bộ minh chứng Hội đồng 1.1 đã niêm phong — thiếu tài liệu', body: 'Thiếu tag Report6. Bộ minh chứng được ghi là chưa đủ (IsIncomplete); hội đồng vẫn họp theo lịch.', link: '#/team/evidence' },
    { id: 3, unread: true, at: '17:00 23/11/2026', title: 'Mở đăng ký slot Hội đồng 1.2', body: 'Hạn đăng ký 23:59 28/11/2026. Mỗi nhóm chọn ít nhất 3 slot.', link: '#/team/availability' },
    { id: 4, unread: false, at: '10:15 02/11/2026', title: 'Quyết định Review 2 đã công bố', body: 'Biên bản và 4 mục cần xử lý. Danh sách demo workflow đã được chốt.', link: '#/team/results' },
    { id: 5, unread: false, at: '16:20 30/10/2026', title: 'GVHD xác nhận bảng đóng góp tuần 1–8', body: 'Lê Văn Phúc đã xác nhận.', link: '#/team/declarations' },
  ],

  features: [
    { code: 'F-01', title: 'Đăng ký và xác thực bằng email trường', pri: 'Must' },
    { code: 'F-02', title: 'Đăng chuyến đi', pri: 'Must' },
    { code: 'F-03', title: 'Tìm và ghép chuyến', pri: 'Must' },
    { code: 'F-04', title: 'Đặt chỗ và xác nhận', pri: 'Must' },
    { code: 'F-05', title: 'Thanh toán chia phí', pri: 'Should' },
    { code: 'F-06', title: 'Đánh giá và báo cáo người dùng', pri: 'Should' },
    { code: 'F-07', title: 'Theo dõi chuyến theo thời gian thực', pri: 'Nice' },
    { code: 'F-08', title: 'Quản trị và kiểm duyệt', pri: 'Must' },
  ],

  // Sổ use case của FA26SE108: [mã, tên, tính năng, transaction, nhóm khai, GVHD xác nhận, demo, AI đọc code]
  useCases: [
    ['UC-01', 'Đăng ký tài khoản bằng email trường', 'F-01', 4, 'Đã xong', true, 'Đạt', 'Thấy trong code'],
    ['UC-02', 'Đăng nhập và quên mật khẩu', 'F-01', 3, 'Đã xong', true, 'Đạt', 'Thấy trong code'],
    ['UC-03', 'Đăng chuyến đi mới', 'F-02', 5, 'Đã xong', true, 'Đạt', 'Thấy trong code'],
    ['UC-04', 'Sửa hoặc huỷ chuyến', 'F-02', 4, 'Đã xong', true, 'Đạt', 'Thấy trong code'],
    ['UC-05', 'Tìm chuyến theo tuyến và giờ', 'F-03', 4, 'Đã xong', true, 'Đạt', 'Thấy trong code'],
    ['UC-06', 'Gợi ý chuyến phù hợp', 'F-03', 6, 'Đã xong', true, 'Không đạt', 'Thấy trong code'],
    ['UC-07', 'Gửi yêu cầu đặt chỗ', 'F-04', 5, 'Đã xong', true, 'Đạt', 'Thấy trong code'],
    ['UC-08', 'Tài xế duyệt yêu cầu', 'F-04', 4, 'Đã xong', true, 'Đạt', 'Thấy trong code'],
    ['UC-09', 'Chia phí chuyến đi', 'F-05', 5, 'Đã xong', true, 'Đạt', 'Thấy trong code'],
    ['UC-10', 'Thanh toán qua ví điện tử', 'F-05', 7, 'Đang làm', false, 'Chưa demo', 'Không thấy'],
    ['UC-11', 'Đánh giá sau chuyến', 'F-06', 3, 'Đã xong', true, 'Đạt', 'Thấy trong code'],
    ['UC-12', 'Báo cáo người dùng vi phạm', 'F-06', 4, 'Đã xong', true, 'Chưa demo', 'Thấy trong code'],
    ['UC-13', 'Theo dõi vị trí chuyến', 'F-07', 6, 'Đã bỏ', false, 'Chưa demo', 'Chưa đọc', 'Bỏ theo mục cần xử lý AI-R1-03: vượt khả năng 5 người trong 10 tuần'],
    ['UC-14', 'Duyệt tài khoản tài xế', 'F-08', 4, 'Đã xong', true, 'Đạt', 'Thấy trong code'],
    ['UC-15', 'Xử lý báo cáo vi phạm', 'F-08', 5, 'Đã xong', true, 'Đạt', 'Thấy trong code'],
    ['UC-16', 'Thống kê chuyến theo tuần', 'F-08', 3, 'Đã xong', false, 'Đạt', 'Thấy trong code'],
    ['UC-17', 'Quản lý hồ sơ cá nhân', 'F-01', 3, 'Đã xong', true, 'Đạt', 'Thấy trong code'],
    ['UC-18', 'Nhắn tin trong chuyến', null, 4, 'Đã xong', true, 'Đạt', 'Thấy trong code'],
    ['UC-19', 'Lịch sử chuyến đi', 'F-02', 3, 'Đã xong', true, 'Đạt', 'Thấy trong code'],
    ['UC-20', 'Thông báo đẩy', 'F-04', 3, 'Đã xong', true, 'Đạt', 'Không thấy'],
    ['UC-21', 'Xác minh sinh viên bằng thẻ', 'F-01', 5, 'Đã xong', true, 'Đạt', 'Thấy trong code'],
    ['UC-22', 'Khoá tài khoản vi phạm', 'F-08', 3, 'Đã xong', true, 'Đạt', 'Thấy trong code'],
  ],

  workflows: [
    { code: 'WF-01', name: 'Sinh viên mới đăng ký, xác minh và đặt chuyến đầu tiên', ucs: ['UC-01', 'UC-21', 'UC-05', 'UC-07'], minutes: 4, exception: false, actor: 'Hành khách', result: 'Đạt' },
    { code: 'WF-02', name: 'Tài xế đăng chuyến, duyệt yêu cầu, hoàn tất chuyến', ucs: ['UC-03', 'UC-08', 'UC-11'], minutes: 3, exception: false, actor: 'Tài xế', result: 'Đạt' },
    { code: 'WF-03', name: 'Gợi ý chuyến khi không có chuyến trùng tuyến', ucs: ['UC-05', 'UC-06'], minutes: 2, exception: true, actor: 'Hành khách', result: 'Không đạt' },
    { code: 'WF-04', name: 'Chia phí và đánh giá sau chuyến', ucs: ['UC-09', 'UC-11'], minutes: 2, exception: false, actor: 'Hành khách', result: 'Đạt' },
    { code: 'WF-05', name: 'Quản trị xử lý báo cáo vi phạm và khoá tài khoản', ucs: ['UC-12', 'UC-15', 'UC-22'], minutes: 3, exception: true, actor: 'Quản trị', result: 'Chưa demo' },
  ],

  // Bảng đóng góp tuần 1–8 (%), nhóm khai — cột cuối là commit_share của Analytics Engine
  contributions: [
    { name: 'Đỗ Gia Huy', role: 'Leader', declared: 24, commit: 31 },
    { name: 'Võ Ngọc Anh', role: 'Member', declared: 20, commit: 22 },
    { name: 'Nguyễn Hải Đăng', role: 'Member', declared: 22, commit: 29 },
    { name: 'Lâm Tú Uyên', role: 'Member', declared: 18, commit: 15 },
    { name: 'Cao Minh Trí', role: 'Member', declared: 16, commit: 3 },
  ],

  ogaScores: {
    'Đỗ Gia Huy': [8, 8.5, 8, 7.5, 8, 7, null],
    'Võ Ngọc Anh': [8, 8, 7.5, 7.5, 7, 7, null],
    'Nguyễn Hải Đăng': [7.5, 8, 8, 8, 8.5, 7.5, null],
    'Lâm Tú Uyên': [7, 7.5, 7, 7, 6.5, 6.5, null],
    'Cao Minh Trí': [6, 5.5, 5, 5, 4.5, 5, null],
  },

  // Ma trận Hội đồng 1.1 của FA26SE108.
  // v: Level Đạt/Cần sửa/Không đạt · YesNo Có/Không · Number; ind ẩn tới khi khoá (BR-31)
  claims: [
    { code: 'A1', name: 'Tự làm, từng người chứng minh được phần mình', group: 'Bắt buộc', type: 'Level', scope: 'Cá nhân → Nhóm', ceiling: 'Redo', int: 'Đạt', ext: 'Đạt', ind: 'AI: không thấy bất thường', status: 'Consistent', verdict: 'Đạt' },
    { code: 'A2', name: 'Demo được ít nhất một use case trọn vẹn', group: 'Bắt buộc', type: 'YesNo', scope: 'Nhóm', ceiling: 'Redo', int: null, ext: 'Có', ind: null, status: 'SingleSource', verdict: 'Đạt' },
    { code: 'A3', name: 'Không phần OGA nào dưới 2/10', group: 'Bắt buộc', type: 'YesNo', scope: 'Cá nhân → SV', ceiling: 'Redo (SV)', int: 'Có · dẫn xuất OGA', ext: null, ind: null, status: 'SingleSource', verdict: 'Đạt' },
    { code: 'B1', name: 'Hoàn thành ≥ 75% use case đăng ký ở Report 3', group: 'Phạm vi', type: 'Number', scope: 'Nhóm', ceiling: 'RetakeDefense2', int: '90%', ext: '71%', ind: 'AI: 86%', status: 'Conflict', verdict: null, tol: '±5 điểm %' },
    { code: 'B2', name: '≥ 20 use case cỡ trung bình đã hoàn thành', group: 'Phạm vi', type: 'Number', scope: 'Nhóm', ceiling: 'RetakeDefense2', int: '20', ext: '20', ind: 'AI: 20', status: 'Consistent', verdict: 'Đạt', tol: '±1' },
    { code: 'B3', name: 'Không quá 3 lỗi logic nghiêm trọng', group: 'Phạm vi', type: 'Number', scope: 'Nhóm', ceiling: 'RetakeDefense2', int: null, ext: '1', ind: null, status: 'SingleSource', verdict: 'Đạt' },
    { code: 'B4', name: 'Không quá 1 lỗi show-stopper', group: 'Phạm vi', type: 'Number', scope: 'Nhóm', ceiling: 'RetakeDefense2', int: null, ext: '0', ind: null, status: 'SingleSource', verdict: 'Đạt' },
    { code: 'B5', name: 'Không phải cả nhóm có OGA hiện tại dưới 5', group: 'Phạm vi', type: 'YesNo', scope: 'Nhóm', ceiling: 'RetakeDefense2', int: 'Có · dẫn xuất OGA', ext: null, ind: null, status: 'SingleSource', verdict: 'Đạt' },
    { code: 'C1a', name: 'Đủ Report 1–6', group: 'Hồ sơ', type: 'YesNo', scope: 'Nhóm', ceiling: 'PassWithRevisions', int: null, ext: 'Có', ind: 'Quy tắc: thiếu Report6', status: 'Conflict', verdict: null },
    { code: 'C1b', name: 'Report viết bằng tiếng Anh', group: 'Hồ sơ', type: 'YesNo', scope: 'Nhóm', ceiling: 'PassWithRevisions', int: null, ext: 'Có', ind: 'AI: Có', status: 'Consistent', verdict: 'Đạt' },
    { code: 'C2', name: 'Cài được trên máy sạch theo tài liệu', group: 'Hồ sơ', type: 'YesNo', scope: 'Nhóm', ceiling: 'PassWithRevisions', int: null, ext: 'Có', ind: null, status: 'SingleSource', verdict: 'Đạt' },
    { code: 'C3', name: 'Có slide và kịch bản demo nộp trước', group: 'Hồ sơ', type: 'YesNo', scope: 'Nhóm', ceiling: 'PassWithRevisions', int: null, ext: 'Có', ind: 'Quy tắc: Có', status: 'Consistent', verdict: 'Đạt' },
    { code: 'C4', name: 'Có bảng phân công và minh chứng đóng góp', group: 'Hồ sơ', type: 'Number', scope: 'Nhóm', ceiling: 'PassWithRevisions', int: 'chênh 8%', ext: null, ind: 'commit_share: chênh 13%', status: 'Conflict', verdict: null, tol: '≤ 5 điểm %' },
    { code: 'C5', name: 'Đủ 4–5 thành viên và tất cả có mặt', group: 'Hồ sơ', type: 'YesNo', scope: 'Nhóm', ceiling: 'PassWithRevisions', int: null, ext: 'Có · điểm danh 5/5', ind: null, status: 'SingleSource', verdict: 'Đạt' },
    { code: 'S1', name: 'OGA hiện tại của sinh viên ≥ 5', group: 'Cá nhân', type: 'YesNo', scope: 'Cá nhân → SV', ceiling: 'Redo (SV)', int: '5/5 SV · dẫn xuất', ext: null, ind: null, status: 'SingleSource', verdict: 'Đạt' },
    { code: 'S2', name: 'Dự ≥ 80% số buổi họp với GVHD', group: 'Cá nhân', type: 'Number', scope: 'Cá nhân → SV', ceiling: 'Redo (SV)', int: '4/5 SV · Cao Minh Trí 72%', ext: null, ind: null, status: 'SingleSource', verdict: 'Không đạt · 1 SV' },
    { code: 'TC1', name: 'Giới thiệu đồ án, phát biểu bài toán', group: 'Tiêu chí', type: 'Level', scope: 'Nhóm', ceiling: 'PWR / Retake', int: 'Đạt', ext: 'Đạt', ind: null, status: 'Consistent', verdict: 'Đạt' },
    { code: 'TC2', name: 'Kế hoạch và quản trị dự án', group: 'Tiêu chí', type: 'Level', scope: 'Nhóm', ceiling: 'PWR / Retake', int: 'Đạt', ext: 'Đạt', ind: 'Analytics: đều qua 11 tuần', status: 'Consistent', verdict: 'Đạt' },
    { code: 'TC3', name: 'Đặc tả yêu cầu khớp sản phẩm', group: 'Tiêu chí', type: 'Level', scope: 'Nhóm', ceiling: 'Retake', critical: true, int: 'Đạt', ext: 'Đạt', ind: 'AI: Đạt', status: 'Consistent', verdict: 'Đạt' },
    { code: 'TC4', name: 'Thiết kế (SDD) khớp mã nguồn', group: 'Tiêu chí', type: 'Level', scope: 'Nhóm', ceiling: 'PWR / Retake', int: 'Đạt', ext: 'Cần sửa', ind: 'AI: Cần sửa', status: 'Conflict', verdict: null },
    { code: 'TC5', name: 'Kiểm thử', group: 'Tiêu chí', type: 'Level', scope: 'Nhóm', ceiling: 'PWR / Retake', int: 'Đạt', ext: 'Đạt', ind: null, status: 'Consistent', verdict: 'Đạt' },
    { code: 'TC6', name: 'Tài liệu hướng dẫn sử dụng và cài đặt', group: 'Tiêu chí', type: 'Level', scope: 'Nhóm', ceiling: 'PWR / Retake', int: 'Đạt', ext: 'Đạt', ind: null, status: 'Consistent', verdict: 'Đạt' },
    { code: 'TC7', name: 'Hiện thực và demo sản phẩm', group: 'Tiêu chí', type: 'Level', scope: 'Nhóm', ceiling: 'Retake', critical: true, int: 'Đạt', ext: 'Đạt', ind: null, status: 'Consistent', verdict: 'Đạt' },
    { code: 'TC8', name: 'Kỹ năng thuyết trình', group: 'Tiêu chí', type: 'Level', scope: 'Nhóm', ceiling: 'PWR / Retake', int: null, ext: 'Đạt', ind: null, status: 'SingleSource', verdict: 'Đạt' },
    { code: 'TC9', name: 'Hỏi đáp và trách nhiệm cá nhân', group: 'Tiêu chí', type: 'Level', scope: 'Cá nhân → Nhóm', ceiling: 'Retake', critical: true, int: null, ext: 'Đạt · 5/5 SV', ind: null, status: 'SingleSource', verdict: 'Đạt' },
  ],

  aiFindings: [
    { id: 'AI-1', check: 'usecase.implemented_in_code', claim: 'B1', text: 'UC-10 "Thanh toán qua ví điện tử": không tìm thấy controller hay service tương ứng trong commit đã niêm phong a41c9e2.', conf: 'cao', state: 'Chờ hội đồng' },
    { id: 'AI-2', check: 'design.matches_code', claim: 'TC4', text: 'SDD mô tả 4 service (Trip, Booking, Payment, Notification); mã nguồn gộp Booking vào Trip, không có tầng Payment riêng.', conf: 'trung bình', state: 'Chờ hội đồng' },
    { id: 'AI-3', check: 'report.language_english', claim: 'C1b', text: 'Report 1–5 viết bằng tiếng Anh; 2 đoạn trong Report 4 §3.2 bằng tiếng Việt.', conf: 'cao', state: 'Chờ hội đồng' },
  ],

  defects: [
    { id: 'D-1', sev: 'Lỗi logic nghiêm trọng', uc: 'UC-06', text: 'Gợi ý trả chuyến đã khởi hành khi lọc theo giờ.', by: 'Ngô Quốc Bảo', at: '09:52' },
    { id: 'D-2', sev: 'Lỗi nhỏ', uc: 'UC-11', text: 'Ô đánh giá cho phép 0 sao, trái với Report 3.', by: 'Vũ Khánh Linh', at: '09:55' },
  ],

  minutes: [
    { at: '09:34', by: 'Vũ Khánh Linh', role: 'Thư ký', kind: 'Ghi chú', text: 'Nhóm trình bày 12 phút, đủ năm thành viên. Leader giới thiệu phạm vi và 3 thay đổi sau Review 2.' },
    { at: '09:41', by: 'Ngô Quốc Bảo', role: 'Phản biện', kind: 'Câu hỏi', text: 'Vì sao UC-10 vẫn "Đang làm" khi Report 3 xếp F-05 là Should? Nhóm trả lời: phụ thuộc sandbox của ví, chưa được cấp.' },
    { at: '09:47', by: 'Phạm Thị Lan', role: 'Chủ tịch', kind: 'Mục cần xử lý', text: 'Bổ sung Report 6 (kiểm thử) vào bộ minh chứng trước khi công bố quyết định.' },
  ],

  actionItems: [
    { code: 'AI-R1-01', round: 'Review 1', text: 'Viết lại NFR hiệu năng dưới dạng ngưỡng đo được (p95, số người dùng đồng thời).', status: 'Đã xác nhận', resp: 'NFR-01…05 đã viết lại trong Report 3 v1.2 §4.', by: 'Đỗ Gia Huy', verify: 'Lê Văn Phúc' },
    { code: 'AI-R1-02', round: 'Review 1', text: 'Bổ sung mục Out of scope trong phiếu đăng ký.', status: 'Đã xác nhận', resp: 'Phiếu v1.1 thêm §2.4, Record of Changes dòng A-3.', by: 'Đỗ Gia Huy', verify: 'Lê Văn Phúc' },
    { code: 'AI-R1-03', round: 'Review 1', text: 'Thu hẹp F-07 (theo dõi thời gian thực) hoặc chứng minh khả thi với 5 người.', status: 'Đã xác nhận', resp: 'Bỏ UC-13, F-07 hạ xuống Nice. Ghi ở phiếu v1.2 dòng D-1.', by: 'Đỗ Gia Huy', verify: 'Ngô Quốc Bảo' },
    { code: 'AI-R2-01', round: 'Review 2', text: 'State Machine Diagram còn thiếu cho Booking.', status: 'Đã phản hồi', resp: 'Đã bổ sung Report 4 §5.3, file nguồn docs/uml/booking-state.puml.', by: 'Lâm Tú Uyên', verify: null },
    { code: 'AI-R2-02', round: 'Review 2', text: 'Activity Diagram của luồng thanh toán chưa có swimlane cho ví điện tử.', status: 'Đã phản hồi', resp: 'Thêm swimlane "Payment Gateway" (Report 4 §6.2).', by: 'Nguyễn Hải Đăng', verify: null },
    { code: 'AI-R2-03', round: 'Review 2', text: 'Bảng đóng góp tuần 6–8 lệch với lịch sử commit của Cao Minh Trí.', status: 'Mở', resp: null, by: null, verify: null },
    { code: 'AI-R2-04', round: 'Review 2', text: 'Bổ sung AI Usage Declaration vào Report 2.', status: 'Bị bác', resp: 'Đã thêm.', by: 'Võ Ngọc Anh', verify: 'Lê Văn Phúc', reject: 'Mục khai còn chung chung, chưa nêu công cụ và phần việc cụ thể.' },
  ],

  documents: [
    { tag: 'Report1', name: 'CampusRide_Report1_v1.3.pdf', size: '1,2 MB', by: 'Đỗ Gia Huy', at: '20:11 18/11/2026', ver: 3 },
    { tag: 'Report2', name: 'CampusRide_Report2_v1.2.pdf', size: '0,9 MB', by: 'Đỗ Gia Huy', at: '20:12 18/11/2026', ver: 2 },
    { tag: 'Report3', name: 'CampusRide_Report3_SRS_v1.4.pdf', size: '3,4 MB', by: 'Võ Ngọc Anh', at: '21:40 19/11/2026', ver: 4 },
    { tag: 'Report4', name: 'CampusRide_Report4_SDD_v1.3.pdf', size: '5,1 MB', by: 'Lâm Tú Uyên', at: '22:05 20/11/2026', ver: 3 },
    { tag: 'Report5', name: 'CampusRide_Report5_Impl_v1.0.pdf', size: '2,2 MB', by: 'Nguyễn Hải Đăng', at: '23:30 21/11/2026', ver: 1 },
    { tag: 'Slide', name: 'CampusRide_Council11_Slide.pdf', size: '6,8 MB', by: 'Đỗ Gia Huy', at: '23:41 21/11/2026', ver: 2 },
    { tag: 'DemoScript', name: 'CampusRide_DemoScript.pdf', size: '0,4 MB', by: 'Đỗ Gia Huy', at: '23:44 21/11/2026', ver: 1 },
  ],

  tags: [
    { code: 'Report1', name: 'Report 1 — Giới thiệu dự án', active: true, used: 'Review 1, Hội đồng 1.1' },
    { code: 'Report2', name: 'Report 2 — Kế hoạch quản lý dự án', active: true, used: 'Review 1, Hội đồng 1.1' },
    { code: 'Report3', name: 'Report 3 — Đặc tả yêu cầu', active: true, used: 'Review 2, Hội đồng 1.1' },
    { code: 'Report4', name: 'Report 4 — Thiết kế phần mềm', active: true, used: 'Review 2, Hội đồng 1.1' },
    { code: 'Report5', name: 'Report 5 — Hiện thực', active: true, used: 'Hội đồng 1.1' },
    { code: 'Report6', name: 'Report 6 — Kiểm thử', active: true, used: 'Hội đồng 1.1' },
    { code: 'Report7', name: 'Report 7 — Hướng dẫn và triển khai', active: true, used: null },
    { code: 'Slide', name: 'Slide trình bày', active: true, used: 'Hội đồng 1.1, Hội đồng 1.2' },
    { code: 'DemoScript', name: 'Kịch bản demo', active: true, used: 'Hội đồng 1.1' },
    { code: 'Poster', name: 'Poster dự án', active: false, used: null },
  ],

  slotTemplate: [
    { code: 'S1', from: '07:30', to: '08:15' }, { code: 'S2', from: '08:30', to: '09:15' },
    { code: 'S3', from: '09:30', to: '10:15' }, { code: 'S4', from: '10:30', to: '11:15' },
    { code: 'S5', from: '13:00', to: '13:45' }, { code: 'S6', from: '14:00', to: '14:45' },
    { code: 'S7', from: '15:00', to: '15:45' }, { code: 'S8', from: '16:00', to: '16:45' },
  ],
  reviewDays: ['Thứ Hai 07/12', 'Thứ Ba 08/12', 'Thứ Tư 09/12', 'Thứ Năm 10/12', 'Thứ Sáu 11/12'],

  rooms: [
    { code: 'P.502', building: 'Alpha', capacity: 30, projector: true, active: true },
    { code: 'P.503', building: 'Alpha', capacity: 30, projector: true, active: true },
    { code: 'P.601', building: 'Alpha', capacity: 40, projector: true, active: true },
    { code: 'G.204', building: 'Gamma', capacity: 24, projector: true, active: true },
    { code: 'G.205', building: 'Gamma', capacity: 24, projector: false, active: false },
  ],

  sessions: [
    { id: 309, round: 'Hội đồng 1.1', date: '23/11/2026', time: '14:00–14:45', room: 'P.503', team: 'FA26SE104', council: ['Ngô Quốc Bảo', 'Vũ Khánh Linh', 'Hoàng Đức Minh'], myRole: null, status: 'Đã đóng' },
    { id: 310, round: 'Hội đồng 1.1', date: '23/11/2026', time: '15:00–15:45', room: 'P.503', team: 'FA26SE112', council: ['Ngô Quốc Bảo', 'Vũ Khánh Linh', 'Hoàng Đức Minh'], myRole: null, status: 'Đã đóng' },
    { id: 311, round: 'Hội đồng 1.1', date: '24/11/2026', time: '09:30–10:15', room: 'P.502', team: 'FA26SE108', council: ['Phạm Thị Lan', 'Ngô Quốc Bảo', 'Vũ Khánh Linh'], myRole: 'Chủ tịch', status: 'Đang mở' },
    { id: 312, round: 'Hội đồng 1.1', date: '24/11/2026', time: '10:30–11:15', room: 'P.502', team: 'FA26SE101', council: ['Phạm Thị Lan', 'Ngô Quốc Bảo', 'Vũ Khánh Linh'], myRole: 'Chủ tịch', status: 'Đã xếp' },
    { id: 313, round: 'Hội đồng 1.1', date: '25/11/2026', time: '13:00–13:45', room: 'P.601', team: 'FA26SE115', council: ['Phạm Thị Lan', 'Bùi Thanh Tâm', 'Đặng Thị Mai'], myRole: 'Phản biện', status: 'Đã xếp' },
    { id: 314, round: 'Hội đồng 1.1', date: '26/11/2026', time: '08:30–09:15', room: 'G.204', team: 'FA26SE119', council: ['Hoàng Đức Minh', 'Lê Văn Phúc', 'Bùi Thanh Tâm'], myRole: null, status: 'Đã xếp' },
  ],

  scheduleRuns: [
    { id: 3, at: '08:40 24/11/2026', placed: '6/6', unplaced: 0, maxLoad: 3, avgLoad: '1,9', policy: 0, prefs: '92%', applied: false },
    { id: 2, at: '08:31 24/11/2026', placed: '6/6', unplaced: 0, maxLoad: 4, avgLoad: '1,9', policy: 1, prefs: '88%', applied: false },
    { id: 1, at: '17:05 23/11/2026', placed: '5/6', unplaced: 1, maxLoad: 3, avgLoad: '1,7', policy: 0, prefs: '90%', applied: false },
  ],

  privacy: {
    current: { version: 2, effective: '09:00 20/11/2026', confirmed: 41, total: 47 },
    draft: { version: 3, created: '10:20 23/11/2026' },
    unconfirmed: [
      ['Vũ Khánh Linh', 'linhvk@fe.edu.vn · Lecturer', 'chưa đăng nhập lần nào'],
      ['Cao Minh Trí', 'tricmse181345@fpt.edu.vn · Student', 'đăng nhập lần cuối 11:15 20/11/2026'],
      ['Viên Thảo My', 'myvtse181777@fpt.edu.vn · Student', 'đăng nhập lần cuối 18:02 19/11/2026'],
      ['Lại Thế Anh', 'anhltse181801@fpt.edu.vn · Student', 'đăng nhập lần cuối 17:44 19/11/2026'],
      ['Mạc Văn Toàn', 'toanmvse181920@fpt.edu.vn · Student', 'đăng nhập lần cuối 08:20 18/11/2026'],
      ['Trịnh Hữu Nghĩa', 'nghiath@fe.edu.vn · Lecturer', 'tài khoản đã vô hiệu hoá'],
    ],
  },

  commitsByWeek: [6, 14, 22, 18, 31, 27, 35, 42, 38, 51, 44, 29],
  prsByWeek: [0, 1, 3, 2, 5, 4, 6, 8, 7, 9, 8, 5],
};
