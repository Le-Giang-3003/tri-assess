import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import { act, render, screen } from '@testing-library/react';
import { createMemoryRouter, matchRoutes, RouterProvider } from 'react-router';
import { afterEach, describe, expect, it, vi } from 'vitest';

import { useSession } from '@/stores/session';
import type { AccountRole, AuthSession } from '@/types/auth';

import { routes } from './index';

describe('routes retained from develop after merge', () => {
  it.each([
    '/notifications',
    '/pm/progress',
    '/pm/carry-over',
    '/pm/sessions/5/matrix',
    '/pm/research-export',
    '/cnc/sessions/5/dossier',
    '/cnc/sessions/5',
    '/sup/teams/5/internal',
    '/sup/teams/5/analytics',
    '/team/results',
    '/team/analytics',
  ])('%s resolves to a screen rather than the wildcard', (path) => {
    const matches = matchRoutes(routes, path);
    expect(matches?.at(-1)?.route.path).not.toBe('*');
    expect(matches?.at(-1)?.route.element).toBeTruthy();
  });
});

function session(
  overrides: Partial<AuthSession['privacyNotice']> = {},
  roles: AccountRole[] = ['Admin'],
): AuthSession {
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
      roles,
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
  afterEach(() => {
    vi.restoreAllMocks();
    useSession.setState({ session: null, endedReason: null, signedOutAt: undefined });
  });

  it.each([
    ['trong 10 giây thì quay lại trang đang mở', 9_900, '/pm/terms/5'],
    ['sau 10 giây thì về trang chủ', 10_100, '/'],
  ])('tự đăng xuất rồi đăng nhập lại %s', (_, elapsed, landing) => {
    const now = Date.now();
    const clock = vi.spyOn(Date, 'now').mockReturnValue(now);
    useSession.setState({ session: session({}, ['ProgramManager']) });
    const router = renderAt('/pm/terms/5');
    act(() => useSession.getState().signOut());
    expect(router.state.location.pathname).toBe('/login');
    clock.mockReturnValue(now + elapsed);
    act(() => useSession.getState().setSession(session({}, ['ProgramManager'])));
    expect(router.state.location.pathname).toBe(landing);
  });

  it('phiên hết hạn giữa chừng thì đăng nhập lại vẫn quay về trang đang làm', () => {
    useSession.setState({ session: session({}, ['ProgramManager']) });
    const router = renderAt('/pm/terms/5');
    act(() => useSession.getState().clearSession('Phiên đăng nhập đã hết hạn.'));
    expect(router.state.location.pathname).toBe('/login');
    act(() => useSession.getState().setSession(session({}, ['ProgramManager'])));
    expect(router.state.location.pathname).toBe('/pm/terms/5');
  });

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

  it('PM mở thẳng một kỳ theo id (GET /terms/{id})', () => {
    useSession.setState({ session: session({}, ['ProgramManager']) });
    renderAt('/pm/terms/5');
    expect(screen.getByRole('heading', { level: 1, name: 'Kỳ học' })).toBeInTheDocument();
  });

  it('SCR-01 mở ra chỉ có Google; form mật khẩu nằm trong phần sổ xuống', () => {
    renderAt('/login');
    const more = screen.getByText('Hoặc dùng mật khẩu').closest('details')!;
    expect(more).not.toHaveAttribute('open');
    act(() => screen.getByText('Hoặc dùng mật khẩu').click());
    expect(more).toHaveAttribute('open');
  });

  it('đã đăng nhập thì không quay lại trang đăng nhập', () => {
    useSession.setState({ session: session() });
    const router = renderAt('/login');
    expect(router.state.location.pathname).toBe('/');
  });
});

describe('phân quyền màn FWK (SRS §3.1.3)', () => {
  afterEach(() => useSession.setState({ session: null, endedReason: null }));
  const denied = () => screen.queryByRole('heading', { name: 'Không có quyền mở màn này' });

  it('giảng viên mở được Lịch sử tiêu chí (SCR-19, chỉ đọc)', () => {
    useSession.setState({ session: session({}, ['Lecturer']) });
    renderAt('/frameworks/1/history');
    expect(denied()).not.toBeInTheDocument();
    expect(screen.getByRole('heading', { level: 1, name: 'Lịch sử tiêu chí' })).toBeInTheDocument();
  });

  it('giảng viên không mở được danh sách khung (SCR-17 chỉ của PM)', () => {
    useSession.setState({ session: session({}, ['Lecturer']) });
    renderAt('/pm/frameworks');
    expect(denied()).toBeInTheDocument();
  });

  it('sinh viên không mở được Lịch sử tiêu chí', () => {
    useSession.setState({ session: session({}, ['Student']) });
    renderAt('/frameworks/1/history');
    expect(denied()).toBeInTheDocument();
  });

  it('Program Manager mở được danh sách và màn soạn khung', () => {
    useSession.setState({ session: session({}, ['ProgramManager']) });
    renderAt('/pm/frameworks');
    expect(screen.getByRole('heading', { level: 1, name: 'Khung đánh giá' })).toBeInTheDocument();
  });
});

describe('trang chủ theo role (SCR-03)', () => {
  afterEach(() => useSession.setState({ session: null, endedReason: null }));
  const h1 = () => screen.getByRole('heading', { level: 1 });

  it.each([
    [['ProgramManager'], 'Bảng điều phối'],
    [['Lecturer'], 'Bảng giảng viên'],
    [['Student'], 'Bảng của nhóm'],
  ] as const)('%s thấy đúng bảng của mình', (roles, title) => {
    useSession.setState({ session: session({}, [...roles]) });
    renderAt('/');
    expect(h1()).toHaveTextContent(title);
    expect(screen.queryByRole('navigation', { name: 'Bảng theo role' })).not.toBeInTheDocument();
  });

  it('giữ nhiều role thì có tab chọn bảng, bảng đang xem theo ?view=', () => {
    useSession.setState({ session: session({}, ['Lecturer', 'ProgramManager']) });
    renderAt('/?view=lecturer');
    expect(h1()).toHaveTextContent('Bảng giảng viên');
    const tabs = screen.getByRole('navigation', { name: 'Bảng theo role' });
    expect(tabs).toHaveTextContent('Program Manager');
    expect(screen.getByRole('link', { name: 'Giảng viên' })).toHaveAttribute(
      'aria-current',
      'page',
    );
  });

  // Trước đây bảng PM còn hai panel `planned` nên test này kiểm câu "sẽ có thêm" CÓ hiện. Giờ cả
  // bốn bảng đã gắn đủ panel, nên thứ phải kiểm là câu đó KHÔNG hiện — `PlannedNote` vẫn còn trong
  // `RoleDashboard` cho panel tương lai, chỉ là chưa có gì để nói.
  it.each(['Admin', 'ProgramManager', 'Lecturer', 'Student'] as const)(
    '%s: mọi panel đã có module nên không còn câu "sẽ có thêm"',
    (role) => {
      useSession.setState({ session: session({}, [role]) });
      renderAt('/');
      expect(screen.queryByText(/Bảng này sẽ có thêm/)).not.toBeInTheDocument();
      expect(
        screen.queryByRole('heading', { name: 'Sẽ gắn vào bảng này' }),
      ).not.toBeInTheDocument();
    },
  );
});

describe('trang đích sau đăng nhập', () => {
  afterEach(() => useSession.setState({ session: null, endedReason: null }));

  const landAt = (from: string, roles: AccountRole[]) => {
    useSession.setState({ session: session({}, roles) });
    const router = createMemoryRouter(routes, {
      initialEntries: [{ pathname: '/login', state: { from } }],
    });
    const client = new QueryClient({
      defaultOptions: { queries: { retry: false, enabled: false } },
    });
    render(
      <QueryClientProvider client={client}>
        <RouterProvider router={router} />
      </QueryClientProvider>,
    );
    return router.state.location.pathname;
  };

  it('giữ trang cũ khi role mới mở được nó', () => {
    expect(landAt('/team/registration', ['Student'])).toBe('/team/registration');
  });

  it('về trang chủ khi trang cũ là của role khác, không đáp xuống "Không có quyền"', () => {
    expect(landAt('/team/registration', ['Lecturer'])).toBe('/');
    expect(
      screen.queryByRole('heading', { name: 'Không có quyền mở màn này' }),
    ).not.toBeInTheDocument();
  });

  it('một trong nhiều role mở được là đủ', () => {
    expect(landAt('/pm/frameworks', ['Lecturer', 'ProgramManager'])).toBe('/pm/frameworks');
  });
});

describe('focus khi đổi trang (DESIGN.md §13)', () => {
  afterEach(() => useSession.setState({ session: null, endedReason: null }));

  it('đưa focus vào tiêu đề của trang mới, kể cả trang không dùng <Page>', async () => {
    useSession.setState({ session: session({}, ['Admin']) });
    const router = renderAt('/');

    await act(() => router.navigate('/account'));
    expect(document.activeElement).toBe(
      screen.getByRole('heading', { level: 1, name: 'Tài khoản của tôi' }),
    );

    await act(() => router.navigate('/'));
    expect(document.activeElement).toBe(
      screen.getByRole('heading', { level: 1, name: 'Bảng vận hành' }),
    );
  });

  it('đích có neo thì để trang tự đặt focus, không giành về tiêu đề', async () => {
    useSession.setState({ session: session({}, ['Admin']) });
    const router = renderAt('/');

    await act(() => router.navigate('/account#password'));
    expect(document.activeElement).not.toBe(
      screen.getByRole('heading', { level: 1, name: 'Tài khoản của tôi' }),
    );
  });
});
