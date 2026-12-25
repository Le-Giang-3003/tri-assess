import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import { render } from '@testing-library/react';
import { MemoryRouter } from 'react-router';
import { expect, it } from 'vitest';

import { MilestoneTimeline } from './MilestoneTimeline';

it('đèn chỉ nháy ở mốc đang diễn ra, không ở mốc đã đóng hay còn nháp', () => {
  const client = new QueryClient({
    defaultOptions: { queries: { enabled: false, staleTime: Infinity } },
  });
  client.setQueryData(['acd', 'terms'], [{ id: 1, code: 'FA26', status: 'Active' }]);
  client.setQueryData(
    ['acd', 'rounds', 1],
    [
      { id: 4, sequence: 1, name: 'Review 1', status: 'Closed' },
      { id: 5, sequence: 2, name: 'Review 2', status: 'Submission' },
      { id: 6, sequence: 3, name: 'Council 1.1', status: 'Draft' },
    ],
  );
  render(
    <QueryClientProvider client={client}>
      <MemoryRouter>
        <MilestoneTimeline />
      </MemoryRouter>
    </QueryClientProvider>,
  );

  const lights = document.querySelectorAll('.signal-light');
  expect(lights).toHaveLength(1);
  expect(lights[0]?.closest('li')).toHaveTextContent('Review 2');
  expect(lights[0]?.closest('li')).toHaveAttribute('aria-current', 'step');
});
