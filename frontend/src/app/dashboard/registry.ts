// Sổ đăng ký dashboard theo role — SCR-03 Home dashboard ("nội dung theo role", SRS §3.1.1).
//
// ┌───────────────────────────────────────────────────────────────────────────────────────────┐
// │  GẮN MỘT MODULE MỚI VÀO DASHBOARD — ba bước, không sửa gì khác                           │
// └───────────────────────────────────────────────────────────────────────────────────────────┘
//
//  1. Viết panel trong CHÍNH module đó: `features/<mã>/components/DashboardPanels.tsx`.
//     Panel là component không nhận props, tự gọi hook API của module. MỌI query đi qua `Loaded`
//     (hoặc tự hiện `ProblemNotice` + "Thử lại"): panel không bao giờ biến một lỗi tải thành câu
//     "không có gì" — với panel việc, đó là câu sai tệ nhất. Panel có màn đầy đủ tương ứng thì kết
//     thúc bằng `PanelLink` sang màn đó.
//     Panel cần khoảng thời gian ("7 ngày gần nhất") thì đọc `useDashboardClock()`, đừng gọi
//     `Date.now()` — nút "Tải lại" của trang dời mốc đó cho mọi panel cùng lúc.
//  2. Ở file này, tìm dòng `planned` của role cần nó, chuyển sang `panels`: giữ `id`, `title`,
//     `module`, `functions`; thêm `span` (cột trên lưới 12 từ xl) và `Component`. Bỏ `description`.
//     Chưa có dòng `planned` nào hợp thì thêm thẳng vào `panels`.
//  3. Xếp panel vào một khu ở `panel-grid.ts` (`ZONES`) — ngữ cảnh / việc cần xử lý / theo dõi /
//     phụ. Không xếp thì nó rơi vào khu phụ, vẫn hiện nhưng không ai thấy nó đáng làm.
//  4. Chạy `npm test` — `registry.test.ts` kiểm id trùng, `panel-grid.test.ts` kiểm mỗi KHU
//     tròn 12 cột và không panel nào lọt ra ngoài.
//
// Một panel dùng cho nhiều role thì khai ở từng role — mỗi role một câu hỏi khác nhau, thứ tự
// và độ rộng cũng khác nhau. Phân quyền vẫn do server kiểm (NFR-05): panel chỉ nằm ở dashboard
// của role gọi được endpoint của nó, và panel theo phân công tự đọc `assignments` của `/auth/me`.

import { MilestoneChainPanel, PmNextStepsPanel } from '@/features/acd/components/DashboardPanels';
import {
  LecturerAnalyticsPanel,
  PmEarlyWarningsPanel,
  StudentAnalyticsPanel,
} from '@/features/anl/components/DashboardPanels';
import {
  AdminCatalogsPanel,
  StudentEvidencePanel,
} from '@/features/evd/components/DashboardPanels';
import { FrameworkReadinessPanel } from '@/features/fwk/components/DashboardPanels';
import {
  ContributionsPanel,
  CouncilSessionsPanel,
  InternalAssessmentPanel,
} from '@/features/obs/components/DashboardPanels';
import {
  MyRegistrationPanel,
  MyTeamPanel,
  MyTraceabilityPanel,
  StudentTodoPanel,
  SupervisedTeamsPanel,
} from '@/features/reg/components/DashboardPanels';
import { MyDecisionsPanel, RoundProgressPanel } from '@/features/rpt/components/DashboardPanels';
import {
  LecturerAvailabilityPanel,
  LecturerSchedulePanel,
  PmSchedulePanel,
  StudentSchedulePanel,
} from '@/features/sch/components/DashboardPanels';
import { CarryOverPanel } from '@/features/tri/components/DashboardPanels';
import {
  AccountsPanel,
  AdminAttentionPanel,
  PermissionConflictsPanel,
  PrivacyNoticePanel,
  RecentActivityPanel,
  SystemSettingsPanel,
} from '@/features/usr/components/DashboardPanels';
import type { AccountRole } from '@/types/auth';
import type { DashboardDef } from '@/types/dashboard';

/** Thứ tự bảng trong ô chọn khi một tài khoản giữ nhiều role. */
export const DASHBOARD_ORDER: AccountRole[] = ['Admin', 'ProgramManager', 'Lecturer', 'Student'];

export const DASHBOARDS: Record<AccountRole, DashboardDef> = {
  Admin: {
    role: 'Admin',
    label: 'Admin',
    title: 'Bảng vận hành',
    description:
      'Tình trạng tài khoản, thông báo xử lý dữ liệu và thay đổi gần đây của nền tảng. Chỉ đọc; thao tác nằm ở các màn của khu Admin.',
    panels: [
      {
        id: 'attention',
        title: 'Cần để ý',
        module: 'USR',
        functions: ['FR-USR-01', 'FR-USR-05'],
        span: 12,
        Component: AdminAttentionPanel,
      },
      {
        id: 'accounts',
        title: 'Tài khoản theo role',
        module: 'USR',
        functions: ['FR-USR-01'],
        span: 7,
        Component: AccountsPanel,
      },
      {
        id: 'notice',
        title: 'Thông báo xử lý dữ liệu',
        aside: 'phiên bản hiện hành',
        module: 'USR',
        functions: ['FR-USR-05'],
        span: 5,
        Component: PrivacyNoticePanel,
      },
      {
        id: 'audit',
        title: 'Thay đổi gần đây',
        aside: '7 ngày, bỏ đăng nhập',
        module: 'USR',
        functions: ['FR-USR-03'],
        span: 12,
        Component: RecentActivityPanel,
      },
      {
        id: 'catalogs',
        title: 'Tag tài liệu & khuôn slot',
        module: 'EVD',
        functions: ['FR-EVD-06', 'FR-SCH-01'],
        span: 12,
        Component: AdminCatalogsPanel,
      },
      {
        id: 'permission-report',
        title: 'Xung đột phân quyền',
        module: 'USR',
        functions: ['FR-USR-06'],
        span: 7,
        Component: PermissionConflictsPanel,
      },
      {
        id: 'settings',
        title: 'Cấu hình hệ thống & AI',
        module: 'USR',
        functions: ['FR-USR-02', 'FR-AI-05'],
        span: 5,
        Component: SystemSettingsPanel,
      },
    ],
    planned: [],
  },

  ProgramManager: {
    role: 'ProgramManager',
    label: 'Program Manager',
    title: 'Bảng điều phối',
    description:
      'Kỳ đang làm việc: chuỗi mốc tới đâu, khung đánh giá đã sẵn sàng chưa, nhóm nào còn thiếu người.',
    panels: [
      {
        id: 'next',
        title: 'Việc tiếp theo',
        module: 'ACD',
        functions: ['FR-ACD-01', 'FR-ACD-03', 'FR-ACD-04', 'FR-ACD-08'],
        span: 12,
        Component: PmNextStepsPanel,
      },
      {
        id: 'chain',
        title: 'Chuỗi mốc',
        module: 'ACD',
        functions: ['FR-ACD-04', 'FR-ACD-08'],
        span: 12,
        Component: MilestoneChainPanel,
      },
      {
        id: 'frameworks',
        title: 'Khung đánh giá theo loại mốc',
        module: 'FWK',
        functions: ['FR-FWK-01', 'FR-FWK-04'],
        span: 5,
        Component: FrameworkReadinessPanel,
      },
      {
        id: 'schedule',
        title: 'Xếp lịch hội đồng',
        module: 'SCH',
        functions: ['FR-SCH-05', 'FR-SCH-06', 'FR-SCH-10'],
        span: 7,
        Component: PmSchedulePanel,
      },
      {
        id: 'progress',
        title: 'Tiến độ mốc',
        module: 'RPT',
        functions: ['FR-RPT-01'],
        span: 7,
        Component: RoundProgressPanel,
      },
      {
        id: 'early-warnings',
        title: 'Cảnh báo sớm',
        aside: 'theo mốc đang làm việc',
        module: 'ANL',
        functions: ['FR-ANL-04'],
        span: 5,
        Component: PmEarlyWarningsPanel,
      },
      {
        // `FR-RPT-02` của dòng `planned` cũ đã bỏ: file tổng hợp mốc nằm ở màn Tiến độ mốc, panel
        // này không hiện dữ liệu nào của nó, và `functions` chỉ được nêu thứ panel thật sự hiện.
        id: 'carry-over',
        title: 'Chuyển sang Council 2',
        module: 'TRI',
        functions: ['FR-TRI-14'],
        span: 12,
        Component: CarryOverPanel,
      },
    ],
    planned: [],
  },

  Lecturer: {
    role: 'Lecturer',
    label: 'Giảng viên',
    title: 'Bảng giảng viên',
    description:
      'Việc đang chờ bạn ở các nhóm bạn hướng dẫn trong kỳ hiện tại: phiếu cần duyệt, use case cần xác nhận, workflow cần chốt.',
    panels: [
      {
        id: 'supervised',
        title: 'Nhóm hướng dẫn',
        aside: 'kỳ hiện tại',
        module: 'REG',
        functions: ['FR-REG-01', 'FR-REG-04', 'FR-REG-07', 'FR-REG-09', 'FR-REG-10'],
        span: 12,
        Component: SupervisedTeamsPanel,
      },
      {
        id: 'internal-assessment',
        title: 'Đánh giá Internal',
        aside: 'mốc chưa đóng của kỳ',
        module: 'OBS',
        functions: ['FR-OBS-01', 'FR-OBS-03'],
        span: 7,
        Component: InternalAssessmentPanel,
      },
      {
        id: 'analytics',
        title: 'Phân tích repository',
        // Panel chỉ hiện cảnh báo sớm (FR-ANL-04); số liệu đóng góp đầy đủ nằm ở màn nó dẫn tới.
        aside: 'cảnh báo sớm',
        module: 'ANL',
        functions: ['FR-ANL-04'],
        span: 12,
        Component: LecturerAnalyticsPanel,
      },
      {
        id: 'councils',
        title: 'Lượt chấm được phân công',
        module: 'OBS',
        functions: ['FR-OBS-04', 'FR-OBS-10'],
        span: 7,
        Component: CouncilSessionsPanel,
      },
      {
        id: 'availability',
        title: 'Lịch rảnh',
        module: 'SCH',
        functions: ['FR-SCH-03'],
        span: 5,
        Component: LecturerAvailabilityPanel,
      },
      {
        id: 'my-schedule',
        title: 'Lịch của tôi',
        module: 'SCH',
        functions: ['FR-SCH-11'],
        span: 5,
        Component: LecturerSchedulePanel,
      },
    ],
    planned: [],
  },

  Student: {
    role: 'Student',
    label: 'Sinh viên',
    title: 'Bảng của nhóm',
    description:
      'Việc bạn cần làm, rồi nhóm đang ở đâu: phiếu đăng ký, thành viên, độ phủ truy vết.',
    panels: [
      {
        id: 'todo',
        title: 'Việc của bạn',
        module: 'REG',
        functions: ['FR-USR-04', 'FR-REG-02', 'FR-REG-03', 'FR-REG-05', 'FR-REG-06'],
        span: 5,
        Component: StudentTodoPanel,
      },
      {
        id: 'evidence',
        title: 'Minh chứng',
        module: 'EVD',
        functions: ['FR-EVD-01', 'FR-EVD-04', 'FR-EVD-07'],
        span: 7,
        Component: StudentEvidencePanel,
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
        id: 'schedule',
        title: 'Lịch bảo vệ',
        module: 'SCH',
        functions: ['FR-SCH-04', 'FR-SCH-11'],
        span: 5,
        Component: StudentSchedulePanel,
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
        id: 'team',
        title: 'Nhóm',
        module: 'ACD',
        functions: ['FR-ACD-03', 'FR-ACD-05'],
        span: 7,
        Component: MyTeamPanel,
      },
      {
        id: 'decisions',
        title: 'Quyết định đã công bố',
        module: 'RPT',
        functions: ['FR-RPT-03', 'FR-TRI-11'],
        span: 12,
        Component: MyDecisionsPanel,
      },
      {
        id: 'contribution',
        title: 'Bảng đóng góp',
        aside: 'mốc chưa đóng của kỳ',
        module: 'OBS',
        functions: ['FR-OBS-02'],
        span: 5,
        Component: ContributionsPanel,
      },
      {
        id: 'analytics',
        title: 'Phân tích repository',
        module: 'ANL',
        functions: ['FR-ANL-03'],
        span: 7,
        Component: StudentAnalyticsPanel,
      },
    ],
    planned: [],
  },
};
