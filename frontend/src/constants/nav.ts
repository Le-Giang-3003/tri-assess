// Các màn theo khu của thanh bên (SRS §3.1.1, §3.1.3) và mức sẵn sàng hiện tại. Trong mỗi khu, mục
// chia nhóm theo thứ tự làm việc thật: thiết lập trước, vận hành sau, kiểm tra cuối.
// Khi dựng xong một màn: đổi `status` thành 'ready' — thanh bên tự mở link.

import {
  CalendarCheck,
  CalendarClock,
  CalendarRange,
  ChartColumn,
  ClipboardList,
  DoorClosed,
  FileCheck,
  FileStack,
  FileUp,
  FolderGit2,
  KeyRound,
  Landmark,
  ListChecks,
  type LucideIcon,
  Milestone,
  ScrollText,
  ShieldCheck,
  SlidersHorizontal,
  Tags,
  Users,
  UsersRound,
  Waypoints,
} from 'lucide-react';

import type { AccountRole } from '@/types/auth';

import { AUDIT_MAX_RANGE_DAYS } from './limits';
import { ROUTES } from './routes';

/**
 * - `ready`: đã có màn hình.
 * - `api-only`: backend đã có endpoint, frontend chưa dựng màn.
 * - `planned`: backend chưa có (`docs/api/planned-endpoints.md`).
 */
export type SheetStatus = 'ready' | 'api-only' | 'planned';

export interface NavSheet {
  screen: string;
  title: string;
  description: string;
  path: string;
  /** Khi hai mục có đường dẫn lồng nhau, regex này quyết định mục nào sáng (mặc định: tiền tố của `path`). */
  activeWhen?: RegExp;
  status: SheetStatus;
  /** Icon luôn đi kèm `title`, không bao giờ đứng một mình. */
  icon: LucideIcon;
}

export interface NavSection {
  label: string;
  sheets: NavSheet[];
}

export interface NavGroup {
  label: string;
  /** Khu hiện khi người dùng giữ một trong các role này (lớp 1); phân công do từng màn kiểm. */
  roles: AccountRole[];
  sections: NavSection[];
}

export const NAV_GROUPS: NavGroup[] = [
  {
    label: 'Admin',
    roles: ['Admin'],
    sections: [
      {
        label: 'Tài khoản & quyền',
        sheets: [
          {
            screen: 'SCR-10',
            title: 'Người dùng & role',
            description:
              'Tra cứu, vô hiệu hoá, cấp Admin / Program Manager, gỡ GitHub username bị chiếm.',
            path: ROUTES.adminUsers,
            icon: Users,
            status: 'ready',
          },
          {
            screen: 'SCR-20',
            title: 'Import giảng viên',
            description: 'Nạp danh sách giảng viên của kỳ từ file, xem kết quả từng lần import.',
            path: ROUTES.pmImports,
            icon: FileUp,
            status: 'ready',
          },
          {
            screen: 'SCR-12',
            title: 'Báo cáo phân quyền',
            description:
              'Ai giữ role và phân công nào; kiểm xung đột như GVHD ngồi hội đồng của nhóm mình.',
            path: ROUTES.adminPermissionReport,
            icon: KeyRound,
            status: 'ready',
          },
        ],
      },
      {
        label: 'Cấu hình',
        sheets: [
          {
            screen: 'SCR-16',
            title: 'Tag tài liệu & khuôn slot',
            description: 'Danh mục tag minh chứng và khuôn giờ của slot hội đồng.',
            path: '/admin/catalogs',
            icon: Tags,
            status: 'ready',
          },
          {
            screen: 'SCR-14',
            title: 'Cài đặt hệ thống',
            description: 'Thông báo xử lý dữ liệu, công tắc AI theo kỳ và các khoá cấu hình hệ thống.',
            path: ROUTES.adminSettings,
            icon: ShieldCheck,
            status: 'ready',
          },
        ],
      },
      {
        label: 'Giám sát',
        sheets: [
          {
            screen: 'SCR-13',
            title: 'Audit log',
            description: `Ai đổi gì, lúc nào — giá trị cũ và mới; mỗi lần tra tối đa ${AUDIT_MAX_RANGE_DAYS} ngày.`,
            path: ROUTES.adminAudit,
            icon: ScrollText,
            status: 'ready',
          },
        ],
      },
    ],
  },
  {
    label: 'Program Manager',
    roles: ['ProgramManager'],
    sections: [
      {
        label: 'Thiết lập kỳ',
        sheets: [
          {
            screen: 'SCR-15',
            title: 'Kỳ học & OGA',
            description: 'Tạo kỳ, hạn chốt baseline, bảy phần điểm OGA của kỳ.',
            path: ROUTES.pmTerms,
            icon: Landmark,
            status: 'ready',
          },
          {
            screen: 'SCR-20',
            title: 'Import',
            description:
              'Nạp giảng viên, rồi nhóm và sinh viên của kỳ; xem lỗi theo từng dòng file.',
            path: ROUTES.pmImports,
            icon: FileUp,
            status: 'ready',
          },
          {
            screen: 'SCR-21',
            title: 'Nhóm',
            description:
              'Danh sách nhóm của kỳ, thành viên, GVHD; nhóm thiếu leader hay thiếu GVHD.',
            path: ROUTES.pmTeams,
            icon: UsersRound,
            status: 'ready',
          },
          {
            screen: 'SCR-22',
            title: 'Chuỗi mốc',
            description: 'Các mốc của kỳ, cấu hình, vòng đời; clone chuỗi mốc từ kỳ trước.',
            path: ROUTES.pmMilestones,
            icon: Milestone,
            status: 'ready',
          },
        ],
      },
      {
        label: 'Đánh giá',
        sheets: [
          {
            screen: 'SCR-17',
            title: 'Khung đánh giá',
            description: 'Nhận định, nguồn, chuẩn tham chiếu và thành phần điểm của từng loại mốc.',
            path: ROUTES.pmFrameworks,
            icon: ListChecks,
            status: 'ready',
          },
        ],
      },
      {
        label: 'Theo dõi & báo cáo',
        sheets: [
          {
            screen: 'SCR-27',
            title: 'Tiến độ mốc',
            description: 'Lịch, minh chứng, nhận định, quyết định và kết luận của một mốc; xuất tổng hợp.',
            path: ROUTES.pmProgress,
            icon: ChartColumn,
            status: 'ready',
          },
          {
            screen: 'SCR-29',
            title: 'Chuyển sang Council 2',
            description: 'Chọn hạng mục chưa đạt cần chuyển sang Council 2.',
            path: ROUTES.pmCarryOver,
            icon: Waypoints,
            status: 'ready',
          },
          {
            screen: 'SCR-28',
            title: 'Dữ liệu nghiên cứu',
            description: 'Xuất bộ dữ liệu ẩn danh của người đã đồng ý nghiên cứu.',
            path: ROUTES.pmResearchExport,
            icon: FileUp,
            status: 'ready',
          },
        ],
      },
      {
        label: 'Xếp lịch review',
        sheets: [
          {
            screen: 'SCR-24',
            title: 'Phòng hội đồng',
            description: 'Danh mục phòng họp và địa điểm tổ chức review.',
            path: '/pm/rooms',
            icon: DoorClosed,
            status: 'ready',
          },
          {
            screen: 'SCR-25',
            title: 'Lượt xếp lịch',
            description: 'Sinh slot, chạy thuật toán xếp nhóm pha 1 và gán phòng pha 2.',
            path: '/pm/schedule',
            activeWhen: /^\/pm\/schedule(\/\d+)?\/?$/,
            icon: SlidersHorizontal,
            status: 'ready',
          },
          {
            screen: 'SCR-26',
            title: 'Bảng xếp lịch',
            description: 'Xem bảng lịch, điều chỉnh thủ công, thay người và công bố.',
            path: '/pm/schedule/board',
            activeWhen: /^\/pm\/schedule(\/\d+)?\/board\/?$/,
            icon: CalendarRange,
            status: 'ready',
          },
        ],
      },
    ],
  },
  {
    label: 'Giảng viên',
    roles: ['Lecturer'],
    sections: [
      {
        label: 'Hướng dẫn',
        sheets: [
          {
            screen: 'SCR-32',
            title: 'Nhóm hướng dẫn',
            description:
              'Nhóm bạn là GVHD: phiếu đăng ký, use case, demo workflow, ma trận truy vết.',
            path: ROUTES.supTeams,
            icon: UsersRound,
            status: 'ready',
          },
        ],
      },
      {
        label: 'Lịch review',
        sheets: [
          {
            screen: 'SCR-30',
            title: 'Lịch rảnh',
            description: 'Khai các slot bạn rảnh ở mốc đang mở đăng ký, không giới hạn số slot.',
            path: '/me/availability',
            icon: CalendarCheck,
            status: 'ready',
          },
          {
            screen: 'SCR-31',
            title: 'Lịch của tôi',
            description: 'Các buổi hội đồng bạn được xếp, giờ, phòng, vai trò.',
            path: ROUTES.meSchedule,
            icon: CalendarClock,
            status: 'ready',
          },
        ],
      },
    ],
  },
  {
    label: 'Nhóm của tôi',
    roles: ['Student'],
    sections: [
      {
        label: 'Hồ sơ đề tài',
        sheets: [
          {
            screen: 'SCR-50',
            title: 'Phiếu đăng ký',
            description: 'Các phiên bản phiếu, Record of Changes, gửi GVHD duyệt.',
            path: ROUTES.teamRegistration,
            icon: FileStack,
            status: 'ready',
          },
          {
            screen: 'SCR-51',
            title: 'Use case & demo',
            description: 'Mô tả đề tài, sổ use case, demo workflow và điều kiện chốt.',
            path: ROUTES.teamDeclarations,
            icon: ClipboardList,
            status: 'ready',
          },
          {
            screen: 'SCR-55',
            title: 'Ma trận truy vết',
            description: 'Tính năng → use case → workflow → kết quả demo; xuất Excel.',
            path: ROUTES.teamTraceability,
            icon: Waypoints,
            status: 'ready',
          },
        ],
      },
      {
        label: 'Mã nguồn & minh chứng',
        sheets: [
          {
            screen: 'SCR-54',
            title: 'Repository GitHub',
            description: 'Đăng ký và quản lý repository mã nguồn của nhóm.',
            path: ROUTES.teamRepository,
            icon: FolderGit2,
            status: 'ready',
          },
          {
            screen: 'SCR-53',
            title: 'Minh chứng',
            description: 'Nộp tài liệu theo tag bắt buộc của mốc, niêm phong.',
            path: '/team/evidence',
            icon: FileCheck,
            status: 'ready',
          },
          {
            screen: 'SCR-56',
            title: 'Phân tích đóng góp',
            description: 'Commit theo tuần và theo người, đặt cạnh tỉ lệ nhóm đã khai.',
            path: ROUTES.teamAnalytics,
            icon: ChartColumn,
            status: 'ready',
          },
          {
            screen: 'SCR-57',
            title: 'Kết quả của tôi',
            description: 'Kết luận đã công bố, nhận định, điểm của bạn và mục cần xử lý.',
            path: ROUTES.teamResults,
            icon: ClipboardList,
            status: 'ready',
          },
        ],
      },
      {
        label: 'Lịch review',
        sheets: [
          {
            screen: 'SCR-52',
            title: 'Lịch rảnh nhóm',
            description: 'Đăng ký các slot rảnh của nhóm cho mốc bảo vệ.',
            path: '/team/availability',
            icon: CalendarCheck,
            status: 'ready',
          },
        ],
      },
    ],
  },
];

export const SHEET_STATUS_LABEL: Record<SheetStatus, string> = {
  ready: 'Mở',
  'api-only': 'Chưa có màn hình',
  planned: 'Sắp có',
};

/** Các khu người dùng thấy; một màn chung hai khu (SCR-20) chỉ hiện ở khu đầu tiên. */
export function visibleGroups(roles: AccountRole[]): NavGroup[] {
  const seen = new Set<string>();
  return NAV_GROUPS.filter((g) => g.roles.some((r) => roles.includes(r)))
    .map((g) => ({
      ...g,
      sections: g.sections
        .map((sec) => ({
          ...sec,
          sheets: sec.sheets.filter((s) => {
            if (seen.has(s.path)) return false;
            seen.add(s.path);
            return true;
          }),
        }))
        .filter((sec) => sec.sheets.length > 0),
    }))
    .filter((g) => g.sections.length > 0);
}
