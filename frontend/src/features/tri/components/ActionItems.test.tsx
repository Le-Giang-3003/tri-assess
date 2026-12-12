import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import { fireEvent, render, screen, waitFor } from '@testing-library/react';
import { describe, expect, it, vi } from 'vitest';

import { apiRequest } from '@/lib/api-client';

import type { ActionItem, Decision } from '../types';
import { ActionItems } from './ActionItems';

vi.mock('@/lib/api-client', async (orig) => ({
  ...(await orig<Record<string, unknown>>()),
  apiRequest: vi.fn(),
}));

const item = {
  id: 5,
  code: 'AI-01',
  priority: 'Mandatory',
  title: 'Bổ sung test',
  description: null,
  claimDefinitionId: 3,
  dueAt: '2026-12-01T00:00:00Z',
  status: 'Open',
  response: null,
  verificationNote: null,
} as ActionItem;

describe('ActionItems', () => {
  it('edits a draft item without pinning the effective due date (FR-TRI-07)', async () => {
    vi.mocked(apiRequest).mockReset().mockResolvedValue(item);
    render(
      <QueryClientProvider client={new QueryClient()}>
        <ActionItems
          decision={{ id: 1, status: 'Draft', actionItems: [item] } as unknown as Decision}
        />
      </QueryClientProvider>,
    );
    fireEvent.click(screen.getByRole('button', { name: 'Sửa' }));
    fireEvent.change(screen.getByLabelText('Nội dung'), { target: { value: 'Bổ sung unit test' } });
    fireEvent.click(screen.getByRole('button', { name: 'Lưu' }));
    await waitFor(() => expect(apiRequest).toHaveBeenCalled());
    const config = vi.mocked(apiRequest).mock.calls[0]?.[0] as {
      method: string;
      url: string;
      data: object;
    };
    expect(config).toMatchObject({ method: 'PATCH', url: '/action-items/5' });
    expect(config.data).toEqual({
      title: 'Bổ sung unit test',
      priority: 'Mandatory',
      description: null,
      claimDefinitionId: 3,
    });
  });
});
