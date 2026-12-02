import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import { render, screen } from '@testing-library/react';
import { describe, expect, it, vi } from 'vitest';

import { apiRequest } from '@/lib/api-client';

import type { AiRun } from '../types';
import { AiPanel } from './AiPanel';

vi.mock('@/lib/api-client', async (orig) => ({
  ...(await orig<Record<string, unknown>>()),
  apiRequest: vi.fn(),
}));

const run = (status: AiRun['status'], error: string | null = null) =>
  ({
    id: 1,
    status,
    error,
    model: 'm',
    promptVersion: 'v1',
    startedAt: '2026-11-20T08:00:00Z',
    reused: false,
  }) as AiRun;

function show(r: AiRun, resultsVisible: boolean) {
  vi.mocked(apiRequest)
    .mockReset()
    .mockResolvedValue([r] as never);
  render(
    <QueryClientProvider client={new QueryClient()}>
      <AiPanel submissionId={9} resultsVisible={resultsVisible} />
    </QueryClientProvider>,
  );
}

describe('AiPanel', () => {
  it('shows a failed run as missing evidence, not as an error', async () => {
    show(run('Failed', 'repo trống'), true);
    expect(await screen.findByText(/Thiếu bằng chứng: repo trống/)).toBeInTheDocument();
  });

  it('does not fetch results for the council before judgment lock (BR-31)', async () => {
    show(run('Succeeded'), false);
    expect(await screen.findByText(/mở sau khi khoá đánh giá/)).toBeInTheDocument();
    const urls = vi.mocked(apiRequest).mock.calls.map(([c]) => (c as { url: string }).url);
    expect(urls.some((u) => u.includes('claim-results') || u.includes('findings'))).toBe(false);
  });

  it('distinguishes the advisory banner from the empty run state', async () => {
    vi.mocked(apiRequest)
      .mockReset()
      .mockResolvedValue([] as never);
    render(
      <QueryClientProvider client={new QueryClient()}>
        <AiPanel submissionId={9} resultsVisible={true} />
      </QueryClientProvider>,
    );
    expect(screen.getByRole('note')).toHaveTextContent(/AI chỉ tư vấn/);
    expect(await screen.findByText('Chưa có lần chạy AI nào.')).toBeInTheDocument();
  });
});
