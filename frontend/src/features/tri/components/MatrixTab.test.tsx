import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import { render, screen } from '@testing-library/react';
import { describe, expect, it, vi } from 'vitest';

import { apiRequest } from '@/lib/api-client';

import { MatrixTab } from './MatrixTab';

vi.mock('@/lib/api-client', async (orig) => ({
  ...(await orig<Record<string, unknown>>()),
  apiRequest: vi.fn(),
}));

const matrix = {
  industryMasked: false,
  rows: [
    {
      claimDefinitionId: 3,
      claimCode: 'C3',
      title: 'Đóng góp',
      studentId: null,
      studentName: null,
      valueType: 'YesNo',
      requiredSources: ['Internal', 'Industry'],
      result: { id: 1, status: 'Conflict', verdict: null, insufficientEvidence: false, rowVersion: 1 },
      cells: [
        {
          source: 'Internal',
          status: 'Recorded',
          yesNo: true,
          masked: false,
          provenance: { recordedByName: 'GVHD Lan', aiEvidenceLocations: [] },
        },
        {
          source: 'Industry',
          status: 'Recorded',
          yesNo: false,
          masked: false,
          provenance: {
            aiRationale: 'Không thấy test',
            aiEvidenceLocations: ['tests/', 'SDD §3'],
            commitSha: 'abc123',
          },
        },
      ],
    },
  ],
};

function renderMatrix(readOnly: boolean) {
  vi.mocked(apiRequest).mockReset().mockResolvedValue(matrix);
  render(
    <QueryClientProvider client={new QueryClient()}>
      <MatrixTab sessionId={7} readOnly={readOnly} />
    </QueryClientProvider>,
  );
}

describe('MatrixTab', () => {
  it('traces a cell to who recorded it, the AI rationale and the commit (NFR-14)', async () => {
    renderMatrix(false);
    // Bảng và danh sách thẻ cùng nằm trong DOM nên mỗi thứ xuất hiện hai lần.
    expect(await screen.findAllByText('GVHD Lan')).toHaveLength(2);
    expect(screen.getAllByText('Không thấy test')).toHaveLength(2);
    expect(screen.getAllByText('tests/ · SDD §3')).toHaveLength(2);
    expect(screen.getAllByText('abc123')).toHaveLength(2);
    expect(screen.getAllByRole('button', { name: 'Chốt xung đột C3' })).toHaveLength(2);
  });

  it('offers no conflict resolution when read-only (SCR-42 for the Program Manager)', async () => {
    renderMatrix(true);
    await screen.findAllByText('GVHD Lan');
    expect(screen.queryByRole('button', { name: 'Chốt xung đột C3' })).toBeNull();
  });
});
