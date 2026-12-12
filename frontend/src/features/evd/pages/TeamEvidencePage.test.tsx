import { render, screen } from '@testing-library/react';
import { MemoryRouter } from 'react-router';
import { describe, expect, it, vi } from 'vitest';

import TeamEvidencePage from './TeamEvidencePage';

const idle = { mutate: vi.fn(), mutateAsync: vi.fn(), isPending: false, error: null };

vi.mock('@/hooks/useMilestoneRounds', () => ({
  useWorkingRound: () => ({ targetRound: { id: 5 }, roundList: [], isLoading: false }),
}));
vi.mock('@/hooks/useMyTeam', () => ({
  useMyTeam: () => ({ me: { isLoading: false }, team: { teamId: 9, isLeader: true } }),
}));
vi.mock('../api/evd-api', () => ({
  useSubmission: () => ({
    data: {
      id: 35,
      teamId: 9,
      projectCode: 'FA26SE121',
      roundId: 5,
      roundName: 'Review 2',
      status: 'Finalized',
      lockAt: '2999-01-01T00:00:00Z',
      // Backend trả false ngay khi rời Draft.
      canUpload: false,
      finalizedAt: '2026-11-19T00:00:00Z',
      sealedAt: null,
      requiredTags: [],
      missingRequiredTags: [],
      artifacts: [],
    },
    refetch: vi.fn(),
  }),
  useArtifactTypes: () => ({ data: [] }),
  useUploadArtifact: () => idle,
  useFinalizeSubmission: () => idle,
  useUnfinalizeSubmission: () => idle,
  downloadArtifactFile: vi.fn(),
}));

describe('TeamEvidencePage', () => {
  it('leader huỷ chốt được bộ đã chốt dù canUpload = false (FR-EVD-08)', () => {
    render(
      <MemoryRouter>
        <TeamEvidencePage />
      </MemoryRouter>,
    );

    expect(screen.getByRole('button', { name: 'Huỷ chốt' })).toBeInTheDocument();
  });
});
