import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import { act, render, screen, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { createMemoryRouter, RouterProvider } from 'react-router';
import { afterEach, beforeEach, describe, expect, it } from 'vitest';

import { useSession } from '@/stores/session';
import type { AuthSession } from '@/types/auth';

import { AppShell } from './AppShell';

const session: AuthSession = {
  accessToken: 'access',
  tokenType: 'Bearer',
  expiresIn: 900,
  accessTokenExpiresAt: '2099-01-01T00:00:00Z',
  refreshToken: 'refresh',
  refreshTokenExpiresAt: '2099-01-02T00:00:00Z',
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
  },
};

/** matchMedia điều khiển được: hàm trả về `setWide(true)` giả lập cửa sổ nở qua mốc lg. */
function fakeMatchMedia() {
  const listeners = new Set<EventListener>();
  let matches = false;
  const fake = (query: string) => ({
    matches,
    media: query,
    onchange: null,
    addEventListener: (_type: string, fn: EventListener) => void listeners.add(fn),
    removeEventListener: (_type: string, fn: EventListener) => void listeners.delete(fn),
    addListener: () => undefined,
    removeListener: () => undefined,
    dispatchEvent: () => false,
  });
  window.matchMedia = fake;
  return (value: boolean) => {
    matches = value;
    act(() => listeners.forEach((fn) => fn(new Event('change'))));
  };
}

function renderShell(initialPath = '/') {
  const router = createMemoryRouter(
    [
      {
        element: <AppShell />,
        children: [
          { path: '/', element: <h1>Trang</h1> },
          { path: '/admin/users', element: <h1>Người dùng</h1> },
          { path: '/pm/terms', element: <h1>Kỳ học</h1> },
        ],
      },
    ],
    { initialEntries: [initialPath] },
  );
  const client = new QueryClient({ defaultOptions: { queries: { retry: false, enabled: false } } });
  render(
    <QueryClientProvider client={client}>
      <RouterProvider router={router} />
    </QueryClientProvider>,
  );
}

describe('AppShell', () => {
  // jsdom environment riêng cho từng file test nên không cần trả lại matchMedia gốc.
  let setWide: (value: boolean) => void;

  beforeEach(() => {
    setWide = fakeMatchMedia();
    localStorage.clear();
    useSession.setState({ session: structuredClone(session), endedReason: null });
  });
  afterEach(() => useSession.setState({ session: null, endedReason: null }));

  it('nở qua mốc lg thì gập ngăn kéo điều hướng, không để lại bẫy focus trên tấm đã ẩn', async () => {
    const user = userEvent.setup();
    renderShell();

    await user.click(screen.getByRole('button', { name: 'Menu' }));
    expect(screen.getByRole('dialog', { name: 'Điều hướng' })).toBeInTheDocument();

    setWide(true);
    expect(screen.queryByRole('dialog', { name: 'Điều hướng' })).not.toBeInTheDocument();
  });

  it.each([
    ['/admin/users', 'Admin', 'Program Manager'],
    ['/pm/terms', 'Program Manager', 'Admin'],
    ['/?view=admin', 'Admin', 'Program Manager'],
    ['/?view=pm', 'Program Manager', 'Admin'],
  ])('tài khoản nhiều role ở %s chỉ thấy menu %s', (path, shown, hidden) => {
    const multiRoleSession = structuredClone(session);
    multiRoleSession.user.roles = ['Admin', 'ProgramManager'];
    useSession.setState({ session: multiRoleSession });
    renderShell(path);

    const nav = screen.getByRole('navigation', { name: 'Điều hướng chính' });
    expect(within(nav).getByText(shown)).toBeInTheDocument();
    expect(within(nav).queryByText(hidden)).not.toBeInTheDocument();
  });

  it('từ màn Admin về trang chủ vẫn giữ menu Admin khi bảng xem trước là PM', async () => {
    const multiRoleSession = structuredClone(session);
    multiRoleSession.user.roles = ['Admin', 'ProgramManager'];
    useSession.setState({ session: multiRoleSession });
    localStorage.setItem('triassess.home.view', 'pm');
    renderShell('/admin/users');

    const nav = screen.getByRole('navigation', { name: 'Điều hướng chính' });
    await userEvent.setup().click(within(nav).getByRole('link', { name: 'Trang chủ' }));
    expect(within(nav).getByText('Admin')).toBeInTheDocument();
    expect(within(nav).queryByText('Program Manager')).not.toBeInTheDocument();
  });

  it('chọn mùa trong menu tài khoản đổi hiệu ứng của trang, chọn Tắt thì gỡ hẳn', async () => {
    const user = userEvent.setup();
    renderShell();
    const effect = () => document.querySelector('.app-shell > [data-season]');
    const choose = async (label: string) => {
      await user.click(screen.getByRole('button', { name: /Quản trị/ }));
      await user.click(screen.getByRole('menuitemradio', { name: label }));
    };

    await choose('Thu');
    expect(effect()).toHaveAttribute('data-season', 'autumn');
    await choose('Tắt');
    expect(effect()).toBeNull();
    await choose('Theo lịch');
    expect(effect()).not.toBeNull();
  });
});
