import { render, screen } from '@testing-library/react';
import { MemoryRouter } from 'react-router';
import { describe, expect, it, vi } from 'vitest';

import { useRounds } from '@/features/acd/api/acd-api';

import { useSubmission } from '../api/evd-api';
import TeamEvidencePage from './TeamEvidencePage';

const idle = { mutate: vi.fn(), mutateAsync: vi.fn(), isPending: false, error: null };

vi.mock('@/features/acd/api/acd-api', () => ({
  useRounds: vi.fn((termId: number) => ({
    data:
      termId === 6
        ? [
            { id: 4, name: 'Review 1', sequence: 1, status: 'Closed' },
            { id: 5, name: 'Review 2', sequence: 2, status: 'Reviewing' },
            { id: 6, name: 'Council 1.1', sequence: 3, status: 'SlotRegistration' },
          ]
        : [],
    isLoading: false,
  })),
}));
vi.mock('@/hooks/useMyTeam', () => ({
  useMyTeam: () => ({ me: { isLoading: false }, team: { teamId: 9, termId: 6, isLeader: true } }),
}));
vi.mock('../api/evd-api', () => ({
  useSubmission: vi.fn(() => ({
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
  })),
  useArtifactTypes: () => ({ data: [] }),
  useUploadArtifact: () => idle,
  useFinalizeSubmission: () => idle,
  useUnfinalizeSubmission: () => idle,
  downloadArtifactFile: vi.fn(),
}));

describe('TeamEvidencePage', () => {
  it('mở minh chứng của mốc đang review trong kỳ của nhóm thay vì mốc đang đăng ký', () => {
    render(
      <MemoryRouter initialEntries={['/team/evidence']}>
        <TeamEvidencePage />
      </MemoryRouter>,
    );

    expect(useRounds).toHaveBeenCalledWith(6);
    expect(useSubmission).toHaveBeenCalledWith(5, 9);
    expect(screen.getByRole('combobox', { name: 'Mốc:' })).toHaveValue('5');
  });

  it('leader huỷ chốt được bộ đã chốt dù canUpload = false (FR-EVD-08)', () => {
    render(
      <MemoryRouter>
        <TeamEvidencePage />
      </MemoryRouter>,
    );

    expect(screen.getByRole('button', { name: 'Huỷ chốt' })).toBeInTheDocument();
  });
});
