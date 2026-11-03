import { isValidElement } from 'react';
import { matchRoutes, type RouteObject } from 'react-router';

import { ROUTES } from '@/constants/routes';
import type { AccountRole } from '@/types/auth';

let known: RouteObject[] = [];

/** `router/index.tsx` gọi một lần. Đăng ký thay vì import ngược để không tạo vòng import với `route-elements`. */
export const registerRoutes = (routes: RouteObject[]) => {
  known = routes;
};

/**
 * Trang đích sau đăng nhập: `from` (trang người dùng định mở trước khi bị đẩy ra /login) chỉ được giữ khi
 * role của phiên MỚI mở được nó. `from` có thể là của một role khác (đổi tài khoản, phiên hết hạn rồi vào lại
 * bằng role khác) — giữ nguyên thì người dùng đáp thẳng xuống "Không có quyền mở màn này".
 */
export function landingFor(from: string | undefined, roles: readonly AccountRole[]): string {
  if (!from) return ROUTES.home;
  const matches = matchRoutes(known, from.split(/[?#]/)[0]!) ?? [];
  const allowed = matches.every(({ route }) => {
    const props = isValidElement(route.element)
      ? (route.element.props as { roles?: AccountRole[] })
      : undefined;
    return !props?.roles || props.roles.some((r) => roles.includes(r));
  });
  return allowed ? from : ROUTES.home;
}
