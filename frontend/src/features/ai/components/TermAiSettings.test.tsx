import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import { render, screen } from '@testing-library/react';
import { describe, expect, it } from 'vitest';

import { TermAiSettingsPanel } from './TermAiSettings';

describe('AI settings without academic terms', () => {
  it('explains the prerequisite instead of leaving a disabled query loading forever', () => {
    const client = new QueryClient({
      defaultOptions: { queries: { retry: false, enabled: false } },
    });
    client.setQueryData(['acd', 'terms'], []);
    const { container } = render(
      <QueryClientProvider client={client}>
        <TermAiSettingsPanel />
      </QueryClientProvider>,
    );
    expect(screen.getByText(/Chưa có kỳ học nào/)).toBeInTheDocument();
    expect(container.querySelector('[aria-busy="true"]')).toBeNull();
  });
});
