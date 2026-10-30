import { PanelLink } from '@/components/common/PanelLink';
import { ROUTES } from '@/constants/routes';
import { useDashboardClock } from '@/hooks/useDashboardClock';
import { formatShortDateTime } from '@/lib/format';

import { AccountLedger } from './AccountLedger';
import { AuditLedger } from './AuditLedger';
import { NoticeStation } from './NoticeStation';

const AUDIT_WINDOW_MS = 7 * 24 * 60 * 60 * 1000;

// Panel của dashboard Admin (SCR-03). Chỉ đọc; thao tác nằm ở các màn của khu Admin.

/** FR-USR-01 · Tài khoản theo role. */
export function AccountsPanel() {
  return (
    <div className="space-y-4">
      <AccountLedger />
      <PanelLink to={ROUTES.adminUsers}>Mở Người dùng & role</PanelLink>
    </div>
  );
}

/** FR-USR-05 · Phiên bản thông báo hiện hành và ai còn bị chặn vì chưa xác nhận. */
export function PrivacyNoticePanel() {
  return (
    <div className="space-y-4">
      <NoticeStation />
      <PanelLink to={ROUTES.adminSettings}>Mở Thông báo xử lý dữ liệu</PanelLink>
    </div>
  );
}

/** FR-USR-03 · Thay đổi dữ liệu trong 7 ngày tính tới lần tải dashboard gần nhất. */
export function RecentActivityPanel() {
  const toAt = useDashboardClock();
  const fromAt = toAt - AUDIT_WINDOW_MS;
  return (
    <div className="space-y-4">
      <p className="figures text-muted-foreground text-xs">
        {formatShortDateTime(fromAt)} – {formatShortDateTime(toAt)}
      </p>
      <AuditLedger
        params={{
          fromAt: new Date(fromAt).toISOString(),
          toAt: new Date(toAt).toISOString(),
          page: 1,
          pageSize: 12,
        }}
        caption="Thay đổi dữ liệu trong 7 ngày gần nhất"
        empty="Không có thay đổi nào trong 7 ngày qua. Mọi thao tác ghi dữ liệu — import, cấp role, vô hiệu hoá — sẽ hiện ở đây kèm giá trị cũ và mới."
      />
      <PanelLink to={ROUTES.adminAudit}>Mở Audit log</PanelLink>
    </div>
  );
}
