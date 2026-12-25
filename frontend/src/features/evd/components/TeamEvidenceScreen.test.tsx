import { render, screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { MemoryRouter } from 'react-router';
import { afterEach, describe, expect, it, vi } from 'vitest';

import { useSession } from '@/stores/session';
import type { AccountRole, AuthSession } from '@/types/auth';

import type { Submission } from '../types';
import { TeamEvidenceScreen } from './TeamEvidenceScreen';

const rounds = [
  { id: 4, termId: 1, sequence: 1, name: 'Review 1', status: 'Closed' },
  { id: 5, termId: 1, sequence: 2, name: 'Review 2', status: 'Submission' },
];

const draft = (roundId: number): Submission => ({
  id: 30 + roundId,
  teamId: 9,
  projectCode: 'FA26SE121',
  roundId,
  roundName: `Mốc ${roundId}`,
  milestoneType: 'DesignReview',
  status: 'Draft',
  lockAt: '2026-11-20T17:00:00Z',
  canUpload: false,
  finalizedAt: null,
  finalizedByStudentId: null,
  sealedAt: null,
  isAutoFinalized: false,
  isIncomplete: false,
  commitSha: null,
  note: null,
  rowVersion: 1,
  requiredTags: ['SRS'],
  missingRequiredTags: ['SRS'],
  artifacts: [],
});

/** Mốc 4 đã đóng nên bộ của nó đã niêm phong. */
const submissionOf = (roundId: number): Submission =>
  roundId === 4
    ? { ...draft(4), status: 'Sealed', sealedAt: '2026-11-20T17:00:00Z' }
    : draft(roundId);

const asked: Array<number | undefined> = [];

// Thứ cần kiểm là màn chọn đúng mốc và không có đường ghi nào — không phải mạng.
vi.mock('@/features/acd/api/acd-api', () => ({
  useTeam: () => ({ data: { id: 9, termId: 1 } }),
  useRounds: () => ({ data: rounds }),
}));
vi.mock('../api/evd-api', () => ({
  useSubmission: (roundId: number | undefined) => {
    asked.push(roundId);
    return { data: roundId ? submissionOf(roundId) : undefined, refetch: vi.fn() };
  },
  downloadArtifactFile: vi.fn(),
}));
vi.mock('@/features/ai/components/AiPanel', () => ({ AiPanel: () => <p>Kết quả AI</p> }));

afterEach(() => useSession.setState({ session: null }));

describe('TeamEvidenceScreen', () => {
  it('mặc định mở mốc đang nhận minh chứng, chỉ đọc, nói rõ chưa niêm phong', () => {
    render(
      <MemoryRouter>
        <TeamEvidenceScreen teamId={9} />
      </MemoryRouter>,
    );

    expect(asked.at(-1)).toBe(5);
    expect(screen.getByText(/Chưa niêm phong/)).toBeInTheDocument();
    expect(screen.getByText(/Còn thiếu tag bắt buộc/)).toBeInTheDocument();
    expect(screen.queryByRole('button', { name: /Chốt|Thêm tài liệu|Huỷ chốt/ })).toBeNull();
  });

  it('đổi mốc thì tải bộ minh chứng của mốc đó', async () => {
    const user = userEvent.setup();
    render(
      <MemoryRouter>
        <TeamEvidenceScreen teamId={9} />
      </MemoryRouter>,
    );

    await user.selectOptions(screen.getByLabelText('Mốc'), '4');
    expect(asked.at(-1)).toBe(4);
  });

  it('bộ đã niêm phong: GVHD thấy AI tư vấn ngay dưới tài liệu, PM không thấy', () => {
    const show = (role: AccountRole) => {
      useSession.setState({ session: { user: { roles: [role] } } as unknown as AuthSession });
      return render(
        <MemoryRouter initialEntries={['/?round=4']}>
          <TeamEvidenceScreen teamId={9} />
        </MemoryRouter>,
      );
    };

    const lecturer = show('Lecturer');
    expect(screen.getByText('Kết quả AI')).toBeInTheDocument();
    expect(document.getElementById('artifacts')?.nextElementSibling?.id).toBe('ai');
    lecturer.unmount();

    show('ProgramManager');
    expect(document.getElementById('artifacts')).toBeInTheDocument();
    expect(screen.queryByText('Kết quả AI')).toBeNull();
  });
});
