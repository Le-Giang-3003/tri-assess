import { Link, Navigate, Outlet, useLocation } from 'react-router';

import { NamePlate } from '@/components/common/NamePlate';
import { Page } from '@/components/common/Page';
import { visibleGroups } from '@/constants/nav';
import { ROLE_LABEL } from '@/constants/roles';
import { ROUTES } from '@/constants/routes';
import { useMe, useSignOut } from '@/features/auth/api/auth-api';
import AdminDashboardPage from '@/features/usr/pages/AdminDashboardPage';
import PrivacyNoticePage from '@/features/usr/pages/PrivacyNoticePage';
import { useSession } from '@/stores/session';
import type { AccountRole } from '@/types/auth';

/** Trang chỉ dành cho người chưa đăng nhập. */
export function GuestOnly() {
  const signedIn = useSession((s) => s.session !== null);
  return signedIn ? <Navigate to={ROUTES.home} replace /> : <Outlet />;
}

/**
 * Cần phiên đăng nhập. Chưa xác nhận thông báo hiện hành thì mọi route đều về SCR-02 (BR-38) —
 * backend cũng chặn bằng `403 PRIVACY_NOTICE_REQUIRED`, router chỉ đi trước một bước.
 */
export function RequireSession() {
  const session = useSession((s) => s.session);
  const location = useLocation();
  if (!session) {
    return (
      <Navigate to={ROUTES.login} replace state={{ from: location.pathname + location.search }} />
    );
  }
  if (session.privacyNotice.acknowledgementRequired && location.pathname !== ROUTES.privacyNotice) {
    return <Navigate to={ROUTES.privacyNotice} replace />;
  }
  return <Outlet />;
}

export function PrivacyNoticeRoute() {
  const signOut = useSignOut();
  return <PrivacyNoticePage onSignOut={() => signOut.mutate()} />;
}

/**
 * Lớp 1 của phân quyền ở router: màn chỉ mở cho các role này (SRS §3.1.3). Người không đủ role thấy
 * vì sao — không bị đẩy về trang chủ trong im lặng (Product Principle 3). Server vẫn kiểm lại.
 */
export function RequireRole({ roles }: { roles: AccountRole[] }) {
  const session = useSession((s) => s.session);
  const me = useMe();
  const mine = me.data?.roles ?? session?.user.roles ?? [];
  if (mine.some((r) => roles.includes(r))) return <Outlet />;
  return (
    <Page
      title="Không có quyền mở màn này"
      description={`Màn này dành cho ${roles.map((r) => ROLE_LABEL[r]).join(' hoặc ')}. Tài khoản của bạn chưa giữ role đó — nếu cần, hãy báo Admin.`}
    >
      <Link to={ROUTES.home} className="text-sm underline underline-offset-2">
        Về trang chủ
      </Link>
    </Page>
  );
}

/** SCR-03 có nội dung theo role: Admin có bảng vận hành; role khác thấy lối vào các màn của mình. */
export function HomePage() {
  const session = useSession((s) => s.session);
  const me = useMe();
  const roles = me.data?.roles ?? session?.user.roles ?? [];
  if (roles.includes('Admin')) return <AdminDashboardPage />;
  const groups = visibleGroups(roles);
  return (
    <Page
      title="Trang chủ"
      description="Bảng tiến độ theo mốc (RPT-01) và lịch hội đồng (SCH-11) chưa có API. Trong lúc chờ, đây là lối vào các màn của bạn."
    >
      {session && <NamePlate person={session.user} />}
      <div className="mt-10 grid grid-cols-1 gap-x-10 gap-y-12 lg:grid-cols-2">
        {groups.map((group) => (
          <section key={group.label} aria-label={group.label}>
            <h2 className="border-foreground border-t-2 pt-3 text-xl font-semibold tracking-tight">
              {group.label}
            </h2>
            <ul className="divide-border border-border mt-4 divide-y border-y">
              {group.sheets.map(({ screen, title, description, path, status, icon: Icon }) => (
                <li key={screen} className="flex gap-3 py-3">
                  <Icon
                    className="text-muted-foreground mt-0.5 size-4 shrink-0"
                    aria-hidden="true"
                  />
                  <div className="min-w-0 text-sm">
                    {status === 'ready' ? (
                      <Link to={path} className="font-medium underline-offset-2 hover:underline">
                        {title}
                      </Link>
                    ) : (
                      <span className="text-subtle font-medium">{title} · chưa có API</span>
                    )}
                    <p className="text-muted-foreground">{description}</p>
                  </div>
                </li>
              ))}
            </ul>
          </section>
        ))}
      </div>
    </Page>
  );
}

export function NotFound() {
  return (
    <div className="px-4 pt-8 pb-16 sm:px-8 lg:px-10">
      <h1 className="text-3xl font-semibold tracking-tight">Không tìm thấy trang</h1>
      <p className="text-muted-foreground mt-2 text-sm">
        Đường dẫn này không có, hoặc màn hình chưa được dựng.
      </p>
      <Link to={ROUTES.home} className="mt-6 inline-block text-sm underline underline-offset-2">
        Về bảng vận hành
      </Link>
    </div>
  );
}
