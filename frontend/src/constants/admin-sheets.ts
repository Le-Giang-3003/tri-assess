// Các màn của khu Admin (SRS §3.1.1, §3.1.3 cột ADM) và mức sẵn sàng hiện tại.
// Khi dựng xong một màn: đổi `status` thành 'ready' — rail và chỉ mục trên dashboard tự mở link.

import {
  FileUp,
  KeyRound,
  type LucideIcon,
  ScrollText,
  ShieldCheck,
  Tags,
  Users,
} from 'lucide-react';

/**
 * - `ready`: đã có màn hình.
 * - `api-only`: backend đã có endpoint, frontend chưa dựng màn.
 * - `planned`: backend chưa có (`docs/api/planned-endpoints.md`).
 */
export type SheetStatus = 'ready' | 'api-only' | 'planned';

export interface AdminSheet {
  screen: string;
  title: string;
  description: string;
  path: string;
  status: SheetStatus;
  /** Icon luôn đi kèm `title`, không bao giờ đứng một mình. */
  icon: LucideIcon;
}

export const ADMIN_SHEETS: AdminSheet[] = [
  {
    screen: 'SCR-10',
    title: 'Người dùng & role',
    description: 'Tra cứu, vô hiệu hoá, cấp Admin / Program Manager, gỡ GitHub username bị chiếm.',
    path: '/admin/users',
    icon: Users,
    status: 'api-only',
  },
  {
    screen: 'SCR-13',
    title: 'Audit log',
    description: 'Ai đổi gì, lúc nào — giá trị cũ và mới; mỗi lần tra tối đa 31 ngày.',
    path: '/admin/audit',
    icon: ScrollText,
    status: 'api-only',
  },
  {
    screen: 'SCR-14',
    title: 'Thông báo xử lý dữ liệu',
    description: 'Đăng phiên bản mới, rút bản chờ, xem ai chưa xác nhận.',
    path: '/admin/settings',
    icon: ShieldCheck,
    status: 'api-only',
  },
  {
    screen: 'SCR-20',
    title: 'Import giảng viên',
    description: 'Nạp danh sách giảng viên của kỳ từ file, xem kết quả từng lần import.',
    path: '/pm/imports',
    icon: FileUp,
    status: 'api-only',
  },
  {
    screen: 'SCR-12',
    title: 'Báo cáo phân quyền',
    description:
      'Ai giữ role và phân công nào; kiểm xung đột như GVHD ngồi hội đồng của nhóm mình.',
    path: '/admin/permission-report',
    icon: KeyRound,
    status: 'planned',
  },
  {
    screen: 'SCR-16',
    title: 'Tag tài liệu & khuôn slot',
    description: 'Danh mục tag minh chứng và khuôn giờ của slot hội đồng.',
    path: '/admin/catalogs',
    icon: Tags,
    status: 'planned',
  },
];

export const SHEET_STATUS_LABEL: Record<SheetStatus, string> = {
  ready: 'Mở',
  'api-only': 'Chưa có màn hình',
  planned: 'Chưa có API',
};
