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

// Nhận định cá nhân: mỗi sinh viên một dòng, cùng claimDefinitionId.
const matrix = {
  rows: [11, 12].map((studentId) => ({
    claimDefinitionId: 3,
    claimCode: 'C3',
    title: 'Đóng góp',
    studentId,
  })),
};

describe('ActionItems', () => {
  it('edits a draft item without pinning the effective due date (FR-TRI-07)', async () => {
    vi.mocked(apiRequest)
      .mockReset()
      .mockImplementation(((config: { method: string }) =>
        Promise.resolve(config.method === 'GET' ? matrix : item)) as typeof apiRequest);
    render(
      <QueryClientProvider client={new QueryClient()}>
        <ActionItems
          sessionId={7}
          decision={{ id: 1, status: 'Draft', actionItems: [item] } as unknown as Decision}
        />
      </QueryClientProvider>,
    );
    fireEvent.click(screen.getByRole('button', { name: 'Sửa' }));
    fireEvent.change(screen.getByLabelText('Nội dung'), { target: { value: 'Bổ sung unit test' } });
    fireEvent.click(screen.getByRole('button', { name: 'Lưu' }));
    await waitFor(() =>
      expect(apiRequest).toHaveBeenCalledWith({
        method: 'PATCH',
        url: '/action-items/5',
        data: {
          title: 'Bổ sung unit test',
          priority: 'Mandatory',
          description: null,
          claimDefinitionId: 3,
        },
      }),
    );
  });

  it('links a new item to a claim, listed once per claim (FR-TRI-07)', async () => {
    vi.mocked(apiRequest)
      .mockReset()
      .mockImplementation(((config: { method: string }) =>
        Promise.resolve(config.method === 'GET' ? matrix : item)) as typeof apiRequest);
    render(
      <QueryClientProvider client={new QueryClient()}>
        <ActionItems
          sessionId={7}
          decision={{ id: 1, status: 'Draft', actionItems: [] } as unknown as Decision}
        />
      </QueryClientProvider>,
    );
    expect(await screen.findAllByRole('option', { name: 'C3 · Đóng góp' })).toHaveLength(1);
    fireEvent.change(screen.getByLabelText('Mục cần xử lý mới'), { target: { value: 'Sửa SDD' } });
    fireEvent.change(screen.getByLabelText('Nhận định liên quan (không bắt buộc)'), {
      target: { value: '3' },
    });
    fireEvent.click(screen.getByRole('button', { name: 'Thêm' }));
    await waitFor(() =>
      expect(apiRequest).toHaveBeenCalledWith({
        method: 'POST',
        url: '/decisions/1/action-items',
        data: { title: 'Sửa SDD', priority: 'Mandatory', claimDefinitionId: 3 },
      }),
    );
  });
});
