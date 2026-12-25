import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import { fireEvent, render, screen, waitFor } from '@testing-library/react';
import { MemoryRouter } from 'react-router';
import { describe, expect, it, vi } from 'vitest';

import { useMe } from '@/features/auth/api/auth-api';
import { apiDownload, apiRequest } from '@/lib/api-client';

import type { MyResult } from '../types';
import { MyResultsPage } from './MyResultsPage';

vi.mock('@/lib/api-client', async (orig) => ({
  ...(await orig<Record<string, unknown>>()),
  apiRequest: vi.fn(),
  apiDownload: vi.fn().mockResolvedValue(undefined),
}));
vi.mock('@/features/auth/api/auth-api', async (orig) => ({
  ...(await orig<Record<string, unknown>>()),
  useMe: vi.fn(),
}));

const result = {
  decisionId: 41,
  outcomeMode: 'ClaimCeiling',
  roundId: 1,
  roundName: 'Review 1',
  teamId: 7,
  projectCode: 'P07',
  frameworkCode: 'SE-REVIEW-1',
  frameworkVersion: 1,
  teamOutcome: null,
  teamOutcomeNote: null,
  myOutcome: null,
  revisionDueAt: null,
  followUpResult: null,
  publishedAt: '2026-11-20T00:00:00Z',
  claimResults: [],
  scoreComponents: [],
  myTotalScore: null,
  actionItems: [
    {
      id: 5,
      code: 'AI-01',
      priority: 'Mandatory',
      status: 'Open',
      title: 'Bổ sung test',
      dueAt: null,
    },
  ],
} as unknown as MyResult;

function renderAs(isLeader: boolean) {
  vi.mocked(useMe).mockReturnValue({
    data: { assignments: { teams: [{ teamId: 7, projectCode: 'P07', termId: 1, isLeader }] } },
  } as unknown as ReturnType<typeof useMe>);
  vi.mocked(apiRequest).mockReset().mockResolvedValue([result]);
  render(
    <QueryClientProvider client={new QueryClient()}>
      <MemoryRouter>
        <MyResultsPage />
      </MemoryRouter>
    </QueryClientProvider>,
  );
}

describe('MyResultsPage', () => {
  it('lets the team leader respond to an open action item (BR-05)', async () => {
    renderAs(true);
    expect(await screen.findByText('Bổ sung test')).toBeTruthy();
    expect(screen.getByRole('button', { name: 'Gửi phản hồi' })).toBeTruthy();
  });

  it('shows a member the item but no response form (BR-05)', async () => {
    renderAs(false);
    expect(await screen.findByText('Bổ sung test')).toBeTruthy();
    expect(screen.queryByRole('button', { name: 'Gửi phản hồi' })).toBeNull();
  });

  it('downloads the minutes; no score sheet when the milestone has no score matrix', async () => {
    renderAs(false);
    fireEvent.click(await screen.findByRole('button', { name: 'Tải biên bản (Word)' }));
    await waitFor(() =>
      expect(apiDownload).toHaveBeenCalledWith(
        '/decisions/41/minutes-document/file',
        'bien-ban-41.docx',
      ),
    );
    expect(screen.queryByRole('button', { name: 'Tải phiếu điểm (Excel)' })).toBeNull();
  });
});
