import { NavLink, useLocation } from 'react-router';

import { ROUTES } from '@/constants/routes';
import { cn } from '@/lib/utils';

export function PersonalScheduleNav() {
  const { pathname } = useLocation();
  return (
    <nav aria-label="Chế độ lịch" className="border-border mb-5 flex flex-wrap gap-1 border-b pb-2">
      {(
        [
          [ROUTES.meSchedule, 'Lịch đã phân công'],
          ['/me/availability', 'Đăng ký lịch rảnh'],
        ] as const
      ).map(([to, label]) => (
        <NavLink
          key={to}
          to={to}
          className={({ isActive }) =>
            cn(
              'hover:bg-accent rounded-md px-3 py-2 text-sm font-medium',
              isActive || (to === ROUTES.meSchedule && pathname === ROUTES.cncSessions)
                ? 'bg-primary text-primary-foreground hover:bg-primary'
                : 'text-muted-foreground',
            )
          }
        >
          {label}
        </NavLink>
      ))}
    </nav>
  );
}
