import { NavLink } from 'react-router';

import { Hint } from '@/components/common/Hint';
import { cn } from '@/lib/utils';

import { TEAM_SCREEN_TITLE, type TeamScreen } from '../labels';

/** Các màn của cùng một nhóm, chuyển qua lại không phải quay về danh sách. Chỉ hiện màn có đường dẫn. */
export function TeamTabs({
  paths,
  hint,
}: {
  paths: Partial<Record<TeamScreen, string>>;
  /** Màn đang mở để làm gì — thu vào dấu ⓘ ở cuối hàng tab. */
  hint: string;
}) {
  return (
    <nav
      aria-label="Màn của nhóm"
      className="reg-team-tabs border-border mb-6 flex flex-wrap gap-x-6 gap-y-1 border-b text-sm"
    >
      {(Object.entries(paths) as [TeamScreen, string][]).map(([s, to]) => (
        <NavLink
          key={s}
          to={to}
          className={({ isActive }) =>
            cn(
              '-mb-px border-b-2 py-3 whitespace-nowrap transition-colors',
              isActive
                ? 'border-primary text-primary font-semibold'
                : 'text-muted-foreground hover:text-foreground border-transparent',
            )
          }
        >
          {TEAM_SCREEN_TITLE[s]}
        </NavLink>
      ))}
      <Hint label="Màn này để làm gì" className="ml-auto self-center">
        {hint}
      </Hint>
    </nav>
  );
}
