import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import { render, screen } from '@testing-library/react';
import { createMemoryRouter, RouterProvider } from 'react-router';
import { afterEach, describe, expect, it } from 'vitest';

import { useSession } from '@/stores/session';
import type { AuthSession } from '@/types/auth';

import { routes } from './index';

function session(overrides: Partial<AuthSession['privacyNotice']> = {}): AuthSession {
  return {
    accessToken: 'access',
    tokenType: 'Bearer',
    expiresIn: 900,
    accessTokenExpiresAt: new Date(Date.now() + 15 * 60_000).toISOString(),
    refreshToken: 'refresh',
    refreshTokenExpiresAt: new Date(Date.now() + 7 * 86_400_000).toISOString(),
    user: {
      id: 1,
      email: 'admin@fpt.edu.vn',
      fullName: 'Quản trị',
      roles: ['Admin'],
      isFirstSignIn: false,
    },
    privacyNotice: {
      currentVersion: 1,
      acknowledgedVersion: 1,
      acknowledgementRequired: false,
      researchConsent: false,
      upcoming: null,
      ...overrides,
    },
  };
}

function renderAt(path: string) {
  const router = createMemoryRouter(routes, { initialEntries: [path] });
  const client = new QueryClient({ defaultOptions: { queries: { retry: false, enabled: false } } });
  render(
    <QueryClientProvider client={client}>
      <RouterProvider router={router} />
    </QueryClientProvider>,
  );
  return router;
}

describe('route guard', () => {
  afterEach(() => useSession.setState({ session: null, endedReason: null }));

  it('chưa đăng nhập thì mọi route về SCR-01 và nhớ trang định mở', () => {
    const router = renderAt('/');
    expect(screen.getByRole('heading', { name: 'Đăng nhập' })).toBeInTheDocument();
    expect(router.state.location.pathname).toBe('/login');
    expect(router.state.location.state).toEqual({ from: '/' });
  });

  it('chưa xác nhận thông báo hiện hành thì bị đưa về màn chặn SCR-02 (BR-38)', () => {
    useSession.setState({ session: session({ acknowledgementRequired: true }) });
    const router = renderAt('/');
    expect(router.state.location.pathname).toBe('/privacy-notice');
    expect(screen.getByRole('heading', { name: /thông báo.*xử lý dữ liệu/i })).toBeInTheDocument();
  });

  it('Admin đã xác nhận thì vào bảng vận hành', () => {
    useSession.setState({ session: session() });
    renderAt('/');
    expect(screen.getByRole('heading', { level: 1, name: /bảng vận hành/i })).toBeInTheDocument();
  });

  it('đã đăng nhập thì không quay lại trang đăng nhập', () => {
    useSession.setState({ session: session() });
    const router = renderAt('/login');
    expect(router.state.location.pathname).toBe('/');
  });
});
