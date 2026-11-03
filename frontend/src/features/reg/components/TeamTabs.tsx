import { NavLink } from 'react-router';

import { cn } from '@/lib/utils';

import { TEAM_SCREEN_TITLE, type TeamScreen } from '../labels';

/** Ba màn của cùng một nhóm, chuyển qua lại không phải quay về danh sách. */
export function TeamTabs({ paths }: { paths: Record<TeamScreen, string> }) {
  return (
    <nav
      aria-label="Màn của nhóm"
      className="border-border -mt-4 mb-10 flex gap-6 overflow-x-auto overflow-y-hidden border-b text-sm"
    >
      {(Object.keys(TEAM_SCREEN_TITLE) as TeamScreen[]).map((s) => (
        <NavLink
          key={s}
          to={paths[s]}
          className={({ isActive }) =>
            cn(
              '-mb-px border-b-2 py-2 whitespace-nowrap transition-colors',
              isActive
                ? 'border-primary text-primary font-semibold'
                : 'text-muted-foreground hover:text-foreground border-transparent',
            )
          }
        >
          {TEAM_SCREEN_TITLE[s]}
        </NavLink>
      ))}
    </nav>
  );
}
