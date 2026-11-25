// Test của OBS. Module này là đường GHI DUY NHẤT của hai trụ nhận định ghi tay, nên thứ được test
// ở đây là các luật dễ hỏng mà không ai thấy ngay: payload gửi lên khi ô bị đánh "không có số
// liệu", nghĩa vụ ghi chú sau khi khoá, và việc enum của backend không được hiện nguyên văn.

import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import { fireEvent, render, screen, waitFor } from '@testing-library/react';
import { MemoryRouter } from 'react-router';
import { describe, expect, it, vi } from 'vitest';

import { apiRequest } from '@/lib/api-client';
import { useSession } from '@/stores/session';
import type { AuthSession } from '@/types/auth';

import type { ClaimObservationSlot, ManualJudgmentInput } from '../types';
import { ContributionsPanel, CouncilSessionsPanel, InternalAssessmentPanel } from './DashboardPanels';
import { JudgmentTable } from './JudgmentTable';

vi.mock('@/lib/api-client', async (orig) => ({
  ...(await orig<Record<string, unknown>>()),
  apiRequest: vi.fn(),
}));

const slot = (overrides: Partial<ClaimObservationSlot> = {}): ClaimObservationSlot => ({
  claimDefinitionId: 3,
  claimCode: 'C1a',
  title: 'Use case mức Medium',
  category: 'Scope',
  valueType: 'Number',
  scope: 'Team',
  comparator: null,
  threshold: null,
  inputHint: null,
  studentId: null,
  studentName: null,
  status: null,
  value: null,
  level: null,
  yesNo: null,
  number: null,
  note: null,
  evidenceRefs: null,
  recordedAt: null,
  recordedByUserId: null,
  confirmedAt: null,
  initialValue: null,
  rowVersion: 1,
  ...overrides,
});

function table(s: ClaimObservationSlot, props: { readOnly?: boolean; requireNote?: boolean } = {}) {
  const onSave = vi.fn<(input: ManualJudgmentInput) => void>();
  render(
    <JudgmentTable
      slots={[s]}
      readOnly={props.readOnly ?? false}
      requireNote={props.requireNote ?? false}
      saving={false}
      error={null}
      onSave={onSave}
    />,
  );
  return onSave;
}

describe('JudgmentTable', () => {
  it('đánh "không có số liệu" thì xoá giá trị đã nhập khỏi payload', () => {
    const onSave = table(slot());
    fireEvent.change(screen.getByLabelText('Giá trị'), { target: { value: '7' } });
    fireEvent.click(screen.getByLabelText('Không có số liệu'));
    fireEvent.click(screen.getByRole('button', { name: 'Lưu' }));
    // Nếu `number` vẫn là 7 thì backend nhận một quan sát Unavailable MANG theo giá trị cũ, và
    // thuật toán đối chiếu sẽ coi trụ này là có bằng chứng.
    expect(onSave).toHaveBeenCalledWith(
      expect.objectContaining({ unavailable: true, number: null, level: null, yesNo: null }),
    );
  });

  it('sau khi khoá, ô ghi chú tự nói là bắt buộc chứ không đợi lỗi từ server', () => {
    table(slot(), { requireNote: true });
    expect(screen.getByLabelText('Ghi chú (bắt buộc khi đổi)')).toBeInTheDocument();
  });

  it('trước khi khoá, ô ghi chú không đòi gì', () => {
    table(slot());
    expect(screen.getByLabelText('Ghi chú')).toBeInTheDocument();
  });

  it('hiện ngưỡng bằng ký hiệu toán học, không bằng tên enum của backend', () => {
    table(slot({ comparator: 'Gte', threshold: 1 }));
    expect(screen.getByText(/≥/)).toBeInTheDocument();
    expect(screen.queryByText(/Gte/)).not.toBeInTheDocument();
  });

  it('chỉ đọc thì không có đường lưu nào', () => {
    table(slot(), { readOnly: true });
    expect(screen.queryByRole('button', { name: 'Lưu' })).not.toBeInTheDocument();
    expect(screen.getByLabelText('Giá trị')).toBeDisabled();
  });
});

// ---- Panel dashboard ----

const privacyNotice = {
  currentVersion: 1,
  acknowledgedVersion: 1,
  acknowledgementRequired: false,
  researchConsent: false,
  upcoming: null,
};

const authSession = (): AuthSession => ({
  accessToken: 'access',
  tokenType: 'Bearer',
  expiresIn: 900,
  accessTokenExpiresAt: new Date(Date.now() + 900_000).toISOString(),
  refreshToken: 'refresh',
  refreshTokenExpiresAt: new Date(Date.now() + 86_400_000).toISOString(),
  user: { id: 1, email: 'gv@fpt.edu.vn', fullName: 'GV', roles: ['Lecturer'], isFirstSignIn: false },
  privacyNotice,
});

const me = (judgmentLockedAt: string | null) => ({
  user: authSession().user,
  roles: ['Lecturer'],
  student: null,
  lecturer: { lecturerCode: 'GV01', department: null },
  privacyNotice,
  assignments: {
    teams: [],
    supervisedTeams: [],
    councilMemberships: [
      {
        councilId: 4,
        roundId: 2,
        roundName: 'Review 2',
        milestoneType: 'DesignReview',
        outcomeMode: 'None',
        councilRole: 'Reviewer',
        sessions: [
          {
            sessionId: 11,
            teamId: 7,
            projectCode: 'FA26SE101',
            status: 'InProgress',
            judgmentLockedAt,
          },
        ],
      },
    ],
  },
});

function panel(judgmentLockedAt: string | null) {
  useSession.setState({ session: authSession() });
  vi.mocked(apiRequest).mockReset().mockResolvedValue(me(judgmentLockedAt));
  render(
    <QueryClientProvider client={new QueryClient()}>
      <MemoryRouter>
        <CouncilSessionsPanel />
      </MemoryRouter>
    </QueryClientProvider>,
  );
}

describe('CouncilSessionsPanel', () => {
  it('gọi một endpoint duy nhất: phân công đã nằm trong /auth/me', async () => {
    panel(null);
    await screen.findByRole('link', { name: /FA26SE101/ });
    const urls = vi.mocked(apiRequest).mock.calls.map(([c]) => (c as { url: string }).url);
    expect(new Set(urls)).toEqual(new Set(['/auth/me']));
  });

  it('lượt chưa khoá đánh giá được nói ra, vì đó là việc còn phải làm', async () => {
    panel(null);
    expect(await screen.findByText('chưa khoá đánh giá')).toBeInTheDocument();
  });

  it('lượt đã khoá hiện mốc thời gian thay cho lời nhắc', async () => {
    panel('2026-11-20T08:00:00Z');
    await screen.findByRole('link', { name: /FA26SE101/ });
    expect(screen.queryByText('chưa khoá đánh giá')).not.toBeInTheDocument();
    expect(screen.getByText(/khoá đánh giá/)).toBeInTheDocument();
  });

  it('chưa được phân công thì nói rõ ai xếp hội đồng, không để bảng trống', async () => {
    useSession.setState({ session: authSession() });
    vi.mocked(apiRequest)
      .mockReset()
      .mockResolvedValue({
        ...me(null),
        assignments: { teams: [], supervisedTeams: [], councilMemberships: [] },
      });
    render(
      <QueryClientProvider client={new QueryClient()}>
        <MemoryRouter>
          <CouncilSessionsPanel />
        </MemoryRouter>
      </QueryClientProvider>,
    );
    expect(await screen.findByText(/Program Manager xếp hội đồng/)).toBeInTheDocument();
  });

  it('lỗi tải phân công không bị biến thành câu "chưa được phân công"', async () => {
    useSession.setState({ session: authSession() });
    vi.mocked(apiRequest).mockReset().mockRejectedValue(new Error('mạng chết'));
    render(
      <QueryClientProvider client={new QueryClient({ defaultOptions: { queries: { retry: false } } })}>
        <MemoryRouter>
          <CouncilSessionsPanel />
        </MemoryRouter>
      </QueryClientProvider>,
    );
    await waitFor(() => expect(screen.getByRole('alert')).toBeInTheDocument());
    expect(screen.queryByText(/chưa được phân công/)).not.toBeInTheDocument();
  });
});

// Hai panel dưới đây hỏi `useRounds(termId)`, mà `termId` chỉ có khi người dùng CÓ nhóm. Query bị
// tắt đứng mãi ở `isPending`, nên nếu panel kiểm `isPending` trước khi kiểm "có nhóm không" thì nó
// quay vòng vĩnh viễn. Hai test này khoá đúng thứ tự đó.
describe('panel không có nhóm nào', () => {
  const renderPanel = (node: React.ReactNode, assignments: object) => {
    useSession.setState({ session: authSession() });
    vi.mocked(apiRequest)
      .mockReset()
      .mockResolvedValue({ ...me(null), assignments });
    render(
      <QueryClientProvider client={new QueryClient()}>
        <MemoryRouter>{node}</MemoryRouter>
      </QueryClientProvider>,
    );
  };

  it('GVHD chưa hướng dẫn nhóm nào thì nói ra, không quay vòng tải', async () => {
    renderPanel(<InternalAssessmentPanel />, {
      teams: [],
      supervisedTeams: [],
      councilMemberships: [],
    });
    expect(await screen.findByText(/chưa hướng dẫn nhóm nào/)).toBeInTheDocument();
  });

  it('sinh viên chưa thuộc nhóm nào thì nói ra, không quay vòng tải', async () => {
    renderPanel(<ContributionsPanel />, {
      teams: [],
      supervisedTeams: [],
      councilMemberships: [],
    });
    expect(await screen.findByText(/chưa thuộc nhóm nào/)).toBeInTheDocument();
  });
});
