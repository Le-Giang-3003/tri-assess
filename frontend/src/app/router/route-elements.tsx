import { Link, Navigate, Outlet, useLocation } from 'react-router';

import { Page } from '@/components/common/Page';
import { ROLE_LABEL } from '@/constants/roles';
import { ROUTES } from '@/constants/routes';
import { useMe, useSignOut } from '@/features/auth/api/auth-api';
import { DashboardHub } from '@/features/usr/components/DashboardHub';
import PrivacyNoticePage from '@/features/usr/pages/PrivacyNoticePage';
import { useSession } from '@/stores/session';
import type { AccountRole } from '@/types/auth';

import { landingFor } from './landing';

/** Trang chỉ dành cho người chưa đăng nhập. */
export function GuestOnly() {
  const session = useSession((s) => s.session);
  const location = useLocation();

  if (session) {
    const from = (location.state as { from?: string } | null)?.from;
    const target = session.privacyNotice?.acknowledgementRequired
      ? ROUTES.privacyNotice
      : landingFor(from, session.user.roles);
    return <Navigate to={target} replace />;
  }

  return <Outlet />;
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

/** SCR-03: Bảng vận hành theo role (Student Leader/Member, GVHD, PM, Admin). */
export function HomePage() {
  return <DashboardHub />;
}

export function NotFound() {
  return (
    <div className="px-4 pt-8 pb-16 sm:px-8 lg:px-10">
      <h1 tabIndex={-1} className="text-3xl font-semibold tracking-tight outline-none">
        Không tìm thấy trang
      </h1>
      <p className="text-muted-foreground mt-2 text-sm">
        Đường dẫn này không có, hoặc màn hình chưa được dựng.
      </p>
      <Link to={ROUTES.home} className="mt-6 inline-block text-sm underline underline-offset-2">
        Về bảng vận hành
      </Link>
    </div>
  );
}
