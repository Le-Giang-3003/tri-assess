import { Bell } from 'lucide-react';
import { Link } from 'react-router';

import { ROUTES } from '@/constants/routes';

import { useUnreadCount } from '../api/rpt-api';

/** Chuông ở chân thanh bên: một con số từ endpoint riêng, không tải cả trang thông báo. */
export function NotificationBell() {
  const unread = useUnreadCount().data?.unread ?? 0;
  return (
    <Link
      to={ROUTES.notifications}
      aria-label={unread > 0 ? `Thông báo, ${unread} chưa đọc` : 'Thông báo'}
      className="hover:bg-muted relative inline-flex size-9 items-center justify-center rounded-md"
    >
      <Bell className="size-4" aria-hidden="true" />
      {unread > 0 && (
        <span className="figures bg-foreground text-background absolute -top-0.5 -right-0.5 min-w-4 rounded-full px-1 text-center text-[10px] leading-4">
          {unread > 99 ? '99+' : unread}
        </span>
      )}
    </Link>
  );
}
