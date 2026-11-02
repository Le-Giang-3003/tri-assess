import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import { act, renderHook, waitFor } from '@testing-library/react';
import type { ReactNode } from 'react';
import { beforeEach, describe, expect, it, vi } from 'vitest';

import type * as apiClient from '@/lib/api-client';
import { apiRequest } from '@/lib/api-client';
import { useSession } from '@/stores/session';
import type { AuthSession } from '@/types/auth';

import { useAcknowledgePrivacyNotice, useCurrentPrivacyNotice } from './usr-api';

vi.mock('@/lib/api-client', async (importOriginal) => ({
  ...(await importOriginal<typeof apiClient>()),
  apiRequest: vi.fn(),
}));

const pending = {
  version: 1,
  contentMarkdown: '# Thông báo',
  acknowledgedVersion: null,
  acknowledgementRequired: true,
  researchConsent: false,
  upcoming: null,
};

function sessionRequiringNotice(): AuthSession {
  return {
    accessToken: 'a',
    tokenType: 'Bearer',
    expiresIn: 900,
    accessTokenExpiresAt: new Date(Date.now() + 900_000).toISOString(),
    refreshToken: 'r',
    refreshTokenExpiresAt: new Date(Date.now() + 86_400_000).toISOString(),
    user: { id: 1, email: 's@fpt.edu.vn', fullName: 'SV', roles: ['Student'], isFirstSignIn: true },
    privacyNotice: {
      currentVersion: 1,
      acknowledgedVersion: null,
      acknowledgementRequired: true,
      researchConsent: false,
      upcoming: null,
    },
  };
}

// FR-USR-05 / BR-38 · Hồi quy: xác nhận xong phải mở được màn chặn ngay, không đợi F5.
describe('useAcknowledgePrivacyNotice', () => {
  beforeEach(() => {
    vi.mocked(apiRequest).mockReset();
    useSession.getState().setSession(sessionRequiringNotice());
  });

  it('đọc lại /current tươi (bỏ qua cache 30s) rồi hạ cờ acknowledgementRequired', async () => {
    let acknowledged = false;
    vi.mocked(apiRequest).mockImplementation((config) => {
      if (config.url === '/privacy-notice/acknowledge') {
        acknowledged = true;
        return Promise.resolve({ version: 1 });
      }
      if (config.url === '/privacy-notice/current') {
        return Promise.resolve(
          acknowledged
            ? { ...pending, acknowledgedVersion: 1, acknowledgementRequired: false }
            : pending,
        );
      }
      return Promise.resolve({});
    });

    // Giống thật: staleTime 30s như lib/query-client.ts, và màn SCR-02 đã nạp /current trước đó.
    const client = new QueryClient({ defaultOptions: { queries: { staleTime: 30_000 } } });
    const wrapper = ({ children }: { children: ReactNode }) => (
      <QueryClientProvider client={client}>{children}</QueryClientProvider>
    );

    const { result } = renderHook(
      () => ({ notice: useCurrentPrivacyNotice(), ack: useAcknowledgePrivacyNotice() }),
      { wrapper },
    );
    await waitFor(() => expect(result.current.notice.data?.acknowledgementRequired).toBe(true));

    await act(async () => {
      await result.current.ack.mutateAsync({ version: 1, researchConsent: false });
    });

    expect(useSession.getState().session?.privacyNotice.acknowledgementRequired).toBe(false);
  });
});
