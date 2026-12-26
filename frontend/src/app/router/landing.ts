import { isValidElement } from 'react';
import { matchRoutes, type RouteObject } from 'react-router';

import { ROUTES } from '@/constants/routes';
import type { AccountRole } from '@/types/auth';

let known: RouteObject[] = [];

/** `router/index.tsx` gọi một lần. Đăng ký thay vì import ngược để không tạo vòng import với `route-elements`. */
export const registerRoutes = (routes: RouteObject[]) => {
  known = routes;
};

/** `state` mà route guard gửi kèm khi đẩy người dùng ra /login. */
export interface LoginState {
  /** Trang đang mở hoặc định mở. */
  from?: string;
  /** Có khi người dùng tự bấm Đăng xuất. */
  signedOutAt?: number;
}

/** Lỡ tay bấm Đăng xuất rồi vào lại trong khoảng này thì vẫn quay về trang đang mở. */
const SIGN_OUT_GRACE_MS = 10_000;

/**
 * Trang đích sau đăng nhập. Tự đăng xuất quá `SIGN_OUT_GRACE_MS` thì về trang chủ. Còn lại `from` chỉ được
 * giữ khi role của phiên MỚI mở được nó. `from` có thể là của một role khác (đổi tài khoản, phiên hết hạn rồi vào lại
 * bằng role khác) — giữ nguyên thì người dùng đáp thẳng xuống "Không có quyền mở màn này".
 */
export function landingFor(state: LoginState | null, roles: readonly AccountRole[]): string {
  const { from, signedOutAt } = state ?? {};
  if (!from) return ROUTES.home;
  if (signedOutAt && Date.now() - signedOutAt > SIGN_OUT_GRACE_MS) return ROUTES.home;
  const matches = matchRoutes(known, from.split(/[?#]/)[0]!) ?? [];
  const allowed = matches.every(({ route }) => {
    const props = isValidElement(route.element)
      ? (route.element.props as { roles?: AccountRole[] })
      : undefined;
    return !props?.roles || props.roles.some((r) => roles.includes(r));
  });
  return allowed ? from : ROUTES.home;
}
