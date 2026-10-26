import { Link, Navigate, Outlet, useLocation } from 'react-router';

import { NamePlate } from '@/components/common/NamePlate';
import { SheetFrame } from '@/components/common/SheetFrame';
import { ROUTES } from '@/constants/routes';
import { useSignOut } from '@/features/auth/api/auth-api';
import AdminDashboardPage from '@/features/usr/pages/AdminDashboardPage';
import PrivacyNoticePage from '@/features/usr/pages/PrivacyNoticePage';
import { useSession } from '@/stores/session';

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

/** SCR-03 có nội dung theo role; hiện mới dựng phần của Admin. */
export function HomePage() {
  const session = useSession((s) => s.session);
  if (session?.user.roles.includes('Admin')) return <AdminDashboardPage />;
  return (
    <SheetFrame className="min-h-full" innerClassName="px-5 py-8 sm:px-8">
      <h1 className="text-2xl font-semibold tracking-tight">Trang chủ</h1>
      {session && <NamePlate person={session.user} className="mt-4" />}
      <p className="text-muted-foreground mt-6 max-w-[60ch] text-sm">
        Trang chủ cho vai trò của bạn chưa được dựng. Hiện mới có bảng vận hành của Admin.
      </p>
    </SheetFrame>
  );
}

export function NotFound() {
  return (
    <SheetFrame className="min-h-full" innerClassName="px-5 py-8 sm:px-8">
      <h1 className="text-2xl font-semibold tracking-tight">Không tìm thấy trang</h1>
      <p className="text-muted-foreground mt-2 text-sm">
        Đường dẫn này không có, hoặc màn hình chưa được dựng.
      </p>
      <Link to={ROUTES.home} className="mt-6 inline-block text-sm underline">
        Về bảng vận hành
      </Link>
    </SheetFrame>
  );
}
