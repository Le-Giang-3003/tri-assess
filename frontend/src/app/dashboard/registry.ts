// Sổ đăng ký dashboard theo role — SCR-03 Home dashboard ("nội dung theo role", SRS §3.1.1).
//
// ┌───────────────────────────────────────────────────────────────────────────────────────────┐
// │  GẮN MỘT MODULE MỚI VÀO DASHBOARD — ba bước, không sửa gì khác                           │
// └───────────────────────────────────────────────────────────────────────────────────────────┘
//
//  1. Viết panel trong CHÍNH module đó: `features/<mã>/components/DashboardPanels.tsx`.
//     Panel là component không nhận props, tự gọi hook API của module, tự lo ba trạng thái
//     (lỗi / đang tải / có dữ liệu — dùng `Loaded`), và kết thúc bằng `PanelLink` sang màn đầy đủ.
//     Panel cần khoảng thời gian ("7 ngày gần nhất") thì đọc `useDashboardClock()`, đừng gọi
//     `Date.now()` — nút "Tải lại" của trang dời mốc đó cho mọi panel cùng lúc.
//  2. Ở file này, tìm dòng `planned` của role cần nó, chuyển sang `panels`: giữ `id`, `title`,
//     `module`, `functions`; thêm `span` (cột trên lưới 12 từ xl) và `Component`. Bỏ `description`.
//     Chưa có dòng `planned` nào hợp thì thêm thẳng vào `panels`.
//  3. Chạy `npm test` — `registry.test.ts` kiểm id trùng và mỗi hàng của lưới đủ 12 cột.
//
// Một panel dùng cho nhiều role thì khai ở từng role — mỗi role một câu hỏi khác nhau, thứ tự
// và độ rộng cũng khác nhau. Phân quyền vẫn do server kiểm (NFR-05): panel chỉ nằm ở dashboard
// của role gọi được endpoint của nó, và panel theo phân công tự đọc `assignments` của `/auth/me`.

import {
  MilestoneChainPanel,
  RecentImportsPanel,
  TeamGapsPanel,
  WorkingTermPanel,
} from '@/features/acd/components/DashboardPanels';
import { StudentProfilePanel } from '@/features/auth/components/DashboardPanels';
import { FrameworkReadinessPanel } from '@/features/fwk/components/DashboardPanels';
import {
  MyRegistrationPanel,
  MyTeamPanel,
  MyTraceabilityPanel,
  SupervisedTeamsPanel,
  SupervisorTodoPanel,
} from '@/features/reg/components/DashboardPanels';
import {
  AccountsPanel,
  PrivacyNoticePanel,
  RecentActivityPanel,
} from '@/features/usr/components/DashboardPanels';
import type { AccountRole } from '@/types/auth';
import type { DashboardDef } from '@/types/dashboard';

/** Thứ tự bảng trong ô chọn khi một tài khoản giữ nhiều role. */
export const DASHBOARD_ORDER: AccountRole[] = ['Admin', 'ProgramManager', 'Lecturer', 'Student'];

export const DASHBOARDS: Record<AccountRole, DashboardDef> = {
  Admin: {
    role: 'Admin',
    label: 'Vận hành',
    title: 'Bảng vận hành',
    description:
      'Tình trạng tài khoản, thông báo xử lý dữ liệu và thay đổi gần đây của nền tảng. Chỉ đọc; thao tác nằm ở các màn của khu Admin.',
    panels: [
      {
        id: 'accounts',
        title: 'Tài khoản',
        aside: 'theo role',
        module: 'USR',
        functions: ['FR-USR-01'],
        span: 7,
        Component: AccountsPanel,
      },
      {
        id: 'notice',
        title: 'Thông báo xử lý dữ liệu',
        aside: 'chưa xác nhận thì bị chặn',
        module: 'USR',
        functions: ['FR-USR-05'],
        span: 5,
        Component: PrivacyNoticePanel,
      },
      {
        id: 'audit',
        title: 'Hoạt động 7 ngày gần nhất',
        module: 'USR',
        functions: ['FR-USR-03'],
        span: 12,
        Component: RecentActivityPanel,
      },
    ],
    planned: [
      {
        id: 'permission-report',
        title: 'Báo cáo phân quyền',
        module: 'USR',
        functions: ['FR-USR-06'],
        description:
          'Ai giữ role và phân công nào; xung đột như GVHD ngồi hội đồng của chính nhóm mình.',
      },
      {
        id: 'catalogs',
        title: 'Tag tài liệu & khuôn slot',
        module: 'EVD',
        functions: ['FR-EVD-06', 'FR-SCH-01'],
        description: 'Tag minh chứng đang dùng và khuôn giờ slot hội đồng trong ngày.',
      },
      {
        id: 'settings',
        title: 'Cấu hình hệ thống & AI',
        module: 'USR',
        functions: ['FR-USR-02', 'FR-AI-05'],
        description: 'Các khoá cấu hình, kỳ nào đang bật đánh giá bằng AI và ngân sách token.',
      },
    ],
  },

  ProgramManager: {
    role: 'ProgramManager',
    label: 'Điều phối',
    title: 'Bảng điều phối',
    description:
      'Kỳ đang làm việc: chuỗi mốc tới đâu, khung đánh giá đã sẵn sàng chưa, nhóm nào còn thiếu người.',
    panels: [
      {
        id: 'term',
        title: 'Kỳ đang làm việc',
        module: 'ACD',
        functions: ['FR-ACD-01'],
        span: 5,
        Component: WorkingTermPanel,
      },
      {
        id: 'chain',
        title: 'Chuỗi mốc',
        aside: 'vòng đời từng mốc',
        module: 'ACD',
        functions: ['FR-ACD-04', 'FR-ACD-08'],
        span: 7,
        Component: MilestoneChainPanel,
      },
      {
        id: 'frameworks',
        title: 'Khung đánh giá',
        aside: 'theo loại mốc',
        module: 'FWK',
        functions: ['FR-FWK-01', 'FR-FWK-04'],
        span: 6,
        Component: FrameworkReadinessPanel,
      },
      {
        id: 'team-gaps',
        title: 'Nhóm còn thiếu người',
        module: 'ACD',
        functions: ['FR-ACD-03'],
        span: 6,
        Component: TeamGapsPanel,
      },
      {
        id: 'imports',
        title: 'Import gần đây',
        aside: '5 lần gần nhất',
        module: 'ACD',
        functions: ['FR-ACD-02', 'FR-ACD-06'],
        span: 12,
        Component: RecentImportsPanel,
      },
    ],
    planned: [
      {
        id: 'progress',
        title: 'Tiến độ mốc',
        module: 'RPT',
        functions: ['FR-RPT-01'],
        description:
          'Theo từng mốc: slot đã xếp, bộ minh chứng đã niêm phong, quan sát, xung đột, quyết định, kết luận.',
      },
      {
        id: 'schedule',
        title: 'Xếp lịch hội đồng',
        module: 'SCH',
        functions: ['FR-SCH-05', 'FR-SCH-06', 'FR-SCH-10'],
        description: 'Lần chạy xếp lịch gần nhất, xung đột còn lại và lịch đã công bố chưa.',
      },
      {
        id: 'early-warnings',
        title: 'Cảnh báo sớm',
        module: 'ANL',
        functions: ['FR-ANL-04'],
        description: 'Nhóm có dấu hiệu làm dồn hoặc đóng góp lệch trước mốc.',
      },
      {
        id: 'carry-over',
        title: 'Chuyển sang Council 2',
        module: 'TRI',
        functions: ['FR-TRI-14', 'FR-RPT-02'],
        description: 'Hạng mục không đạt chờ chuyển sang lần bảo vệ thứ hai, và file tổng hợp mốc.',
      },
    ],
  },

  Lecturer: {
    role: 'Lecturer',
    label: 'Giảng viên',
    title: 'Bảng giảng viên',
    description:
      'Việc đang chờ bạn ở các nhóm bạn hướng dẫn trong kỳ mới nhất. Lịch rảnh và hội đồng sẽ hiện ở đây khi module xếp lịch hoàn thành.',
    panels: [
      {
        id: 'todo',
        title: 'Việc chờ bạn',
        aside: 'nhóm hướng dẫn',
        module: 'REG',
        functions: ['FR-REG-04', 'FR-REG-07', 'FR-REG-09'],
        span: 5,
        Component: SupervisorTodoPanel,
      },
      {
        id: 'supervised',
        title: 'Nhóm hướng dẫn',
        aside: 'kỳ mới nhất',
        module: 'REG',
        functions: ['FR-REG-01', 'FR-REG-10'],
        span: 7,
        Component: SupervisedTeamsPanel,
      },
    ],
    planned: [
      {
        id: 'availability',
        title: 'Lịch rảnh',
        module: 'SCH',
        functions: ['FR-SCH-03'],
        description: 'Mốc nào đang mở đăng ký lịch rảnh và bạn đã đăng ký bao nhiêu slot.',
      },
      {
        id: 'my-schedule',
        title: 'Lịch của tôi',
        module: 'SCH',
        functions: ['FR-SCH-11'],
        description: 'Các buổi hội đồng sắp tới: giờ, phòng, vai của bạn.',
      },
      {
        id: 'councils',
        title: 'Lượt chấm được phân công',
        module: 'OBS',
        functions: ['FR-OBS-04', 'FR-OBS-10'],
        description: 'Lượt review bạn ngồi hội đồng, lượt nào chưa khoá đánh giá.',
      },
      {
        id: 'internal-assessment',
        title: 'Đánh giá Internal',
        module: 'OBS',
        functions: ['FR-OBS-01', 'FR-OBS-03'],
        description:
          'Nhóm hướng dẫn nào còn chưa ghi đánh giá Internal hoặc điểm OGA trước niêm phong.',
      },
      {
        id: 'analytics',
        title: 'Phân tích repository',
        module: 'ANL',
        functions: ['FR-ANL-03', 'FR-ANL-04'],
        description: 'Đóng góp theo tuần và cảnh báo sớm của các nhóm bạn hướng dẫn.',
      },
    ],
  },

  Student: {
    role: 'Student',
    label: 'Nhóm của tôi',
    title: 'Bảng của nhóm',
    description:
      'Nhóm của bạn đang ở đâu: phiếu đăng ký, độ phủ truy vết, và những gì bạn cần khai cho chính mình.',
    panels: [
      {
        id: 'team',
        title: 'Nhóm',
        module: 'ACD',
        functions: ['FR-ACD-03', 'FR-ACD-05'],
        span: 7,
        Component: MyTeamPanel,
      },
      {
        id: 'registration',
        title: 'Phiếu đăng ký',
        module: 'REG',
        functions: ['FR-REG-02', 'FR-REG-03', 'FR-REG-05'],
        span: 5,
        Component: MyRegistrationPanel,
      },
      {
        id: 'traceability',
        title: 'Truy vết',
        aside: 'tính năng → use case → workflow',
        module: 'REG',
        functions: ['FR-REG-10'],
        span: 7,
        Component: MyTraceabilityPanel,
      },
      {
        id: 'profile',
        title: 'Hồ sơ của bạn',
        module: 'USR',
        functions: ['FR-USR-04', 'FR-USR-05'],
        span: 5,
        Component: StudentProfilePanel,
      },
    ],
    planned: [
      {
        id: 'evidence',
        title: 'Minh chứng',
        module: 'EVD',
        functions: ['FR-EVD-01', 'FR-EVD-04', 'FR-EVD-07'],
        description: 'Tag bắt buộc của mốc đã nộp đủ chưa, hạn niêm phong, repository đã đăng ký.',
      },
      {
        id: 'schedule',
        title: 'Lịch bảo vệ',
        module: 'SCH',
        functions: ['FR-SCH-04', 'FR-SCH-11'],
        description: 'Lịch rảnh nhóm đã đăng ký và buổi hội đồng của nhóm: giờ, phòng.',
      },
      {
        id: 'contribution',
        title: 'Bảng đóng góp',
        module: 'OBS',
        functions: ['FR-OBS-02'],
        description: 'Ai phụ trách phần nào — khai trước mốc, GVHD xác nhận.',
      },
      {
        id: 'decisions',
        title: 'Quyết định đã công bố',
        module: 'RPT',
        functions: ['FR-RPT-03', 'FR-TRI-11'],
        description: 'Kết luận của nhóm và của chính bạn, mục cần xử lý và hạn phản hồi.',
      },
      {
        id: 'analytics',
        title: 'Phân tích repository',
        module: 'ANL',
        functions: ['FR-ANL-03'],
        description: 'Commit theo tuần của từng thành viên và tỉ lệ PR có review.',
      },
    ],
  },
};
