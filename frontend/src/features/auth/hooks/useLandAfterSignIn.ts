import { useCallback } from 'react';
import { useLocation, useNavigate } from 'react-router';

import { landingFor } from '@/app/router/landing';
import { ROUTES } from '@/constants/routes';
import { useSession } from '@/stores/session';

/**
 * Sau khi có phiên: chưa xác nhận thông báo hiện hành thì vào màn chặn SCR-02 (BR-38),
 * nếu không thì quay về trang người dùng định mở (route guard ghi ở `state.from`).
 */
export function useLandAfterSignIn() {
  const navigate = useNavigate();
  const location = useLocation();
  const from = (location.state as { from?: string } | null)?.from;

  return useCallback(() => {
    const session = useSession.getState().session;
    if (!session) return;
    const target = session.privacyNotice.acknowledgementRequired
      ? ROUTES.privacyNotice
      : landingFor(from, session.user.roles);
    if (window.location.pathname !== target) {
      void navigate(target, { replace: true });
    }
  }, [from, navigate]);
}
