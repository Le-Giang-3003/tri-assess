import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import { renderHook } from '@testing-library/react';
import type { ReactNode } from 'react';
import { afterEach, describe, expect, it } from 'vitest';

import { authKeys } from '@/features/auth/api/auth-api';
import { useSession } from '@/stores/session';
import type { AuthSession, Me, SessionStatus } from '@/types/auth';

import { useTeamAccess } from './reg-api';

function me(councilRole: 'Chair' | 'Reviewer', teamId: number, status: SessionStatus): Me {
  // useTeamAccess chỉ đọc `roles` và `assignments`.
  return {
    roles: ['Lecturer'],
    assignments: {
      teams: [],
      supervisedTeams: [],
      councilMemberships: [
        {
          councilId: 1,
          roundId: 2,
          roundName: 'Review 2',
          milestoneType: 'DesignReview',
          outcomeMode: 'None',
          councilRole,
          sessions: [{ sessionId: 9, teamId, projectCode: 'P', status, judgmentLockedAt: null }],
        },
      ],
    },
  } as unknown as Me;
}

function access(data: Me, teamId: number) {
  useSession.setState({ session: { accessToken: 'a' } as AuthSession });
  const client = new QueryClient({
    defaultOptions: { queries: { retry: false, staleTime: Infinity } },
  });
  client.setQueryData(authKeys.me, data);
  const wrapper = ({ children }: { children: ReactNode }) => (
    <QueryClientProvider client={client}>{children}</QueryClientProvider>
  );
  return renderHook(() => useTeamAccess(teamId), { wrapper }).result.current;
}

// FR-REG-09 · docs/api/reg.md 1.2.0 — chỉ vai Reviewer, theo NHÓM, lượt đã huỷ không tính.
describe('useTeamAccess.isReviewer', () => {
  afterEach(() => useSession.setState({ session: null }));

  it('phản biện của nhóm, kể cả khi buổi đã đóng', () => {
    expect(access(me('Reviewer', 7, 'Completed'), 7).isReviewer).toBe(true);
  });

  it('không tính chủ tịch, nhóm khác, hay lượt đã huỷ', () => {
    expect(access(me('Chair', 7, 'Scheduled'), 7).isReviewer).toBe(false);
    expect(access(me('Reviewer', 8, 'Scheduled'), 7).isReviewer).toBe(false);
    expect(access(me('Reviewer', 7, 'Cancelled'), 7).isReviewer).toBe(false);
  });
});
