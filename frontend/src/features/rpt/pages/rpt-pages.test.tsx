import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import { render, screen } from '@testing-library/react';
import { MemoryRouter } from 'react-router';
import { describe, expect, it, vi } from 'vitest';

import { MyResultsPage } from './MyResultsPage';

vi.mock('@/lib/api-client', async (orig) => ({
  ...(await orig<Record<string, unknown>>()),
  apiRequest: vi.fn().mockResolvedValue([]),
}));

describe('MyResultsPage', () => {
  it('shows the empty state, not an error, when nothing is published (BR-23)', async () => {
    render(
      <QueryClientProvider client={new QueryClient()}>
        <MemoryRouter>
          <MyResultsPage />
        </MemoryRouter>
      </QueryClientProvider>,
    );
    expect(await screen.findByText(/Chưa có kết quả nào được công bố/)).toBeInTheDocument();
  });
});
