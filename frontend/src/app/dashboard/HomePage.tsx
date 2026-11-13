import { useEffect } from 'react';
import { Link, useSearchParams } from 'react-router';

import { Page } from '@/components/common/Page';
import { ROUTES } from '@/constants/routes';
import { useMe } from '@/features/auth/api/auth-api';
import { cn } from '@/lib/utils';
import { useSession } from '@/stores/session';
import type { AccountRole } from '@/types/auth';

import { DASHBOARD_ORDER, DASHBOARDS } from './registry';
import { RoleDashboard } from './RoleDashboard';

/** Giá trị `?view=` của từng role — ngắn, đọc được trên URL. */
const VIEW: Record<AccountRole, string> = {
  Admin: 'admin',
  ProgramManager: 'pm',
  Lecturer: 'lecturer',
  Student: 'student',
};

const LAST_VIEW_KEY = 'triassess.home.view';

/** Bảng xem lần trước — tiện riêng của từng trình duyệt; đọc hỏng thì coi như chưa có. */
function readLastView(): string | null {
  try {
    return localStorage.getItem(LAST_VIEW_KEY);
  } catch {
    return null;
  }
}

function rememberView(view: string) {
  try {
    localStorage.setItem(LAST_VIEW_KEY, view);
  } catch {
    // Trình duyệt chặn lưu trữ: lần sau mở bảng đầu tiên, không sao.
  }
}

/** Hàng tab chữ khi tài khoản giữ nhiều role — nằm TRÊN tiêu đề vì nó đổi cả tiêu đề. */
function RoleSwitcher({ roles, active }: { roles: AccountRole[]; active: AccountRole }) {
  return (
    <nav
      aria-label="Bảng theo role"
      className="border-border mb-8 flex gap-6 overflow-x-auto overflow-y-hidden border-b text-sm"
    >
      {roles.map((r) => (
        <Link
          key={r}
          to={`${ROUTES.home}?view=${VIEW[r]}`}
          aria-current={r === active ? 'page' : undefined}
          className={cn(
            '-mb-px border-b-2 py-2 whitespace-nowrap',
            r === active
              ? 'border-foreground font-medium'
              : 'text-muted-foreground hover:text-foreground border-transparent',
          )}
        >
          {DASHBOARDS[r].label}
        </Link>
      ))}
    </nav>
  );
}

/**
 * SCR-03 · Trang chủ có nội dung theo role. Tài khoản giữ nhiều role (ví dụ Giảng viên kiêm
 * Program Manager) chọn bảng bằng tab; bảng đang xem nằm trên URL để F5 và chia sẻ link vẫn đúng.
 */
export function HomePage() {
  const session = useSession((s) => s.session);
  const me = useMe();
  const held = me.data?.roles ?? session?.user.roles ?? [];
  const roles = DASHBOARD_ORDER.filter((r) => held.includes(r));
  const [params] = useSearchParams();
  // Thứ tự: ?view trên URL → bảng xem lần trước → bảng đầu tiên theo thứ tự role.
  const wanted = params.get('view') ?? readLastView();
  const active = roles.find((r) => VIEW[r] === wanted) ?? roles[0];
  // Ghi nhớ sau khi render, không trong lúc render: render phải không có tác dụng phụ.
  useEffect(() => {
    if (active && roles.length > 1) rememberView(VIEW[active]);
  }, [active, roles.length]);

  if (!active) {
    return (
      <Page
        title="Trang chủ"
        description="Tài khoản của bạn chưa giữ role nào nên chưa có bảng nào để hiện. Hãy báo Admin."
      >
        <Link to={ROUTES.account} className="text-sm underline underline-offset-2">
          Mở Tài khoản của tôi
        </Link>
      </Page>
    );
  }

  return (
    <RoleDashboard
      key={active}
      def={DASHBOARDS[active]}
      switcher={roles.length > 1 ? <RoleSwitcher roles={roles} active={active} /> : undefined}
    />
  );
}
