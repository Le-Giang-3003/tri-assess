import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import { act, cleanup, fireEvent, render, screen, waitFor } from '@testing-library/react';
import { createMemoryRouter, RouterProvider } from 'react-router';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';

import { RequireSession } from '@/app/router/route-elements';
import { ApiError } from '@/lib/problem-details';
import { useSession } from '@/stores/session';
import type { AuthSession } from '@/types/auth';

import { usrKeys } from '../api/usr-api';
import type { CurrentPrivacyNotice } from '../types';
import PrivacyNoticePage from './PrivacyNoticePage';

const { request } = vi.hoisted(() => ({ request: vi.fn() }));
vi.mock('@/lib/api-client', () => ({
  apiRequest: request,
  publicRequest: vi.fn(),
  apiPaged: vi.fn(),
  apiWithPagination: vi.fn(),
}));

const notice: CurrentPrivacyNotice = {
  version: 1,
  effectiveAt: '2026-11-02T00:00:00Z',
  contentMarkdown: '## Test notice\n\nRead before continuing.',
  acknowledgedVersion: null,
  acknowledgementRequired: true,
  researchConsent: false,
  upcoming: null,
};

const session: AuthSession = {
  accessToken: 'test-access',
  tokenType: 'Bearer',
  expiresIn: 900,
  accessTokenExpiresAt: '2099-01-01T00:00:00Z',
  refreshToken: 'test-refresh',
  refreshTokenExpiresAt: '2099-01-02T00:00:00Z',
  user: {
    id: 1,
    email: 'test@example.test',
    fullName: 'Test user',
    roles: ['Admin'],
    isFirstSignIn: false,
  },
  privacyNotice: {
    currentVersion: 1,
    acknowledgedVersion: null,
    acknowledgementRequired: true,
    researchConsent: false,
    upcoming: null,
  },
};

function renderNotice() {
  const client = new QueryClient({
    defaultOptions: { queries: { staleTime: Infinity, retry: false } },
  });
  // Reproduce the recently loaded notice still being fresh when acknowledgement completes.
  client.setQueryData(usrKeys.noticeCurrent, notice);
  const router = createMemoryRouter(
    [
      {
        element: <RequireSession />,
        children: [
          { path: '/privacy-notice', element: <PrivacyNoticePage onSignOut={vi.fn()} /> },
          { path: '/', element: <h1>Dashboard test destination</h1> },
        ],
      },
    ],
    { initialEntries: ['/privacy-notice'] },
  );
  render(
    <QueryClientProvider client={client}>
      <RouterProvider router={router} />
    </QueryClientProvider>,
  );
  return { client, router };
}

describe('privacy acknowledgement navigation', () => {
  beforeEach(() => {
    request.mockReset();
    useSession.setState({ session: structuredClone(session), endedReason: null });
  });
  afterEach(() => {
    cleanup();
    useSession.setState({ session: null, endedReason: null });
  });

  it.each([false, true])(
    'refreshes cached notice and reaches home with researchConsent=%s',
    async (researchConsent) => {
      request.mockImplementation(({ method, url }) => {
        if (method === 'POST' && url === '/privacy-notice/acknowledge')
          return Promise.resolve({
            version: 1,
            acknowledgedAt: '2026-11-02T01:00:00Z',
            researchConsent,
          });
        if (method === 'GET' && url === '/privacy-notice/current')
          return Promise.resolve({
            ...notice,
            acknowledgedVersion: 1,
            acknowledgementRequired: false,
            researchConsent,
          });
        return Promise.reject(new Error('Unexpected request'));
      });
      const { router, client } = renderNotice();
      fireEvent.click(screen.getByLabelText(/Tôi đã đọc và đồng ý thông báo xử lý dữ liệu/));
      if (researchConsent) fireEvent.click(screen.getByLabelText(/nghiên cứu/i));
      fireEvent.click(screen.getByRole('button', { name: /Xác nhận và tiếp tục/ }));
      await screen.findByRole('heading', { name: 'Dashboard test destination' });
      expect(router.state.location.pathname).toBe('/');
      expect(request).toHaveBeenCalledWith({
        method: 'POST',
        url: '/privacy-notice/acknowledge',
        data: { version: 1, researchConsent },
      });
      expect(request).toHaveBeenCalledWith({ method: 'GET', url: '/privacy-notice/current' });
      expect(useSession.getState().session?.privacyNotice).toMatchObject({
        acknowledgedVersion: 1,
        acknowledgementRequired: false,
        researchConsent,
      });
      expect(client.getQueryData(usrKeys.noticeCurrent)).toMatchObject({
        acknowledgementRequired: false,
      });
      client.clear();
    },
  );

  it('requires fresh agreement when the displayed notice version changes', async () => {
    const { client } = renderNotice();
    const button = screen.getByRole('button', { name: /Xác nhận và tiếp tục/ });
    expect(button).toBeDisabled();
    fireEvent.click(screen.getByLabelText(/Tôi đã đọc và đồng ý thông báo xử lý dữ liệu/));
    expect(button).toBeEnabled();
    act(() => {
      client.setQueryData(usrKeys.noticeCurrent, { ...notice, version: 2 });
    });
    const { router, client } = renderNotice();
    fireEvent.click(screen.getByLabelText(/Tôi đã đọc và đồng ý/));
    if (researchConsent) fireEvent.click(screen.getByLabelText(/nghiên cứu/i));
    fireEvent.click(screen.getByRole('button', { name: /Xác nhận và tiếp tục/ }));
    await screen.findByRole('heading', { name: 'Dashboard test destination' });
    expect(router.state.location.pathname).toBe('/');
    expect(request).toHaveBeenCalledWith({ method: 'POST', url: '/privacy-notice/acknowledge', data: { version: 1, researchConsent } });
    expect(request).toHaveBeenCalledWith({ method: 'GET', url: '/privacy-notice/current' });
    expect(useSession.getState().session?.privacyNotice).toMatchObject({ acknowledgedVersion: 1, acknowledgementRequired: false, researchConsent });
    expect(client.getQueryData(usrKeys.noticeCurrent)).toMatchObject({ acknowledgementRequired: false });
    client.clear();
  });

  it('keeps the gate when the acknowledgement request fails', async () => {
    request.mockImplementation(({ method }) => {
      if (method === 'GET') return Promise.resolve(notice);
      return Promise.reject(
        new ApiError({
          type: 'about:blank',
          title: 'Test server rejected acknowledgement',
          status: 400,
          code: 'NOTICE_VERSION_MISMATCH',
          detail: null,
          instance: '',
          source: 'BusinessRule',
          traceId: '',
          errors: null,
        }),
      );
    });
    const { router, client } = renderNotice();
    fireEvent.click(screen.getByLabelText(/Tôi đã đọc và đồng ý thông báo xử lý dữ liệu/));
    fireEvent.click(screen.getByRole('button', { name: /Xác nhận và tiếp tục/ }));
    await waitFor(() => expect(screen.getByRole('alert')).toBeInTheDocument());
    expect(router.state.location.pathname).toBe('/privacy-notice');
    expect(useSession.getState().session?.privacyNotice.acknowledgementRequired).toBe(true);
    client.clear();
  });
});
