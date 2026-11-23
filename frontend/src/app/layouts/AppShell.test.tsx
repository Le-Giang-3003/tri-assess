import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import { act, render, screen } from '@testing-library/react';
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

function renderShell() {
  const router = createMemoryRouter(
    [{ element: <AppShell />, children: [{ path: '/', element: <h1>Trang</h1> }] }],
    { initialEntries: ['/'] },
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
});
