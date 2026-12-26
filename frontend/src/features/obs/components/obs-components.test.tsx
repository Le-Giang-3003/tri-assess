// Test của OBS. Module này là đường GHI DUY NHẤT của hai trụ nhận định ghi tay, nên thứ được test
// ở đây là các luật dễ hỏng mà không ai thấy ngay: payload gửi lên khi ô bị đánh "không có số
// liệu", nghĩa vụ ghi chú sau khi khoá, và việc enum của backend không được hiện nguyên văn.

import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import { fireEvent, render, screen, waitFor } from '@testing-library/react';
import { MemoryRouter } from 'react-router';
import { describe, expect, it, vi } from 'vitest';

import { apiRequest } from '@/lib/api-client';
import { ApiError } from '@/lib/problem-details';
import { useSession } from '@/stores/session';
import type { AuthSession } from '@/types/auth';

import type { ClaimObservationSlot, ManualJudgmentInput } from '../types';
import { ContributionsSection } from './ContributionsSection';
import {
  ContributionsPanel,
  CouncilSessionsPanel,
  InternalAssessmentPanel,
  MyEligibilityPanel,
} from './DashboardPanels';
import { EligibilityTable } from './EligibilityTable';
import { OgaTable } from './InternalScreen';
import { JudgmentTable } from './JudgmentTable';
import { DemoTab, MinutesTab } from './SessionTabs';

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
  it('mỗi nhận định một hàng, mỗi sinh viên một cột', () => {
    render(
      <JudgmentTable
        slots={[
          slot({ studentId: 1, studentName: 'An' }),
          slot({ studentId: 2, studentName: 'Bình' }),
        ]}
        readOnly
        saving={false}
        error={null}
        onSave={vi.fn()}
      />,
    );
    expect(screen.getByRole('columnheader', { name: 'An' })).toBeInTheDocument();
    expect(screen.getByRole('columnheader', { name: 'Bình' })).toBeInTheDocument();
    // Một hàng tiêu đề + một hàng nhận định.
    expect(screen.getAllByRole('row')).toHaveLength(2);
  });

  it('đánh "không có số liệu" thì xoá giá trị đã nhập khỏi payload', () => {
    const onSave = table(slot());
    fireEvent.click(screen.getByRole('button', { name: 'Chỉnh sửa C1a' }));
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
    fireEvent.click(screen.getByRole('button', { name: 'Chỉnh sửa C1a' }));
    expect(screen.getByLabelText('Ghi chú (bắt buộc khi đổi)')).toBeInTheDocument();
  });

  it('trước khi khoá, ô ghi chú không đòi gì', () => {
    table(slot());
    fireEvent.click(screen.getByRole('button', { name: 'Chỉnh sửa C1a' }));
    expect(screen.getByLabelText('Ghi chú')).toBeInTheDocument();
  });

  it('hiện ngưỡng bằng ký hiệu toán học, không bằng tên enum của backend', () => {
    table(slot({ comparator: 'Gte', threshold: 1 }));
    expect(screen.getByText(/≥/)).toBeInTheDocument();
    expect(screen.queryByText(/Gte/)).not.toBeInTheDocument();
  });

  it('chỉ đọc thì không có đường lưu nào', () => {
    table(slot(), { readOnly: true });
    expect(screen.queryByRole('button', { name: /Chỉnh sửa/ })).not.toBeInTheDocument();
    expect(screen.queryByRole('button', { name: 'Lưu' })).not.toBeInTheDocument();
    expect(screen.queryByRole('spinbutton')).not.toBeInTheDocument();
  });

  it('popup chỉnh sửa chỉ có hai nút Huỷ và Lưu gọn theo design system', () => {
    table(slot());
    fireEvent.click(screen.getByRole('button', { name: 'Chỉnh sửa C1a' }));
    expect(screen.getByRole('button', { name: 'Huỷ' })).toBeInTheDocument();
    expect(screen.getByRole('button', { name: 'Lưu' })).toBeInTheDocument();
    expect(screen.queryByRole('button', { name: /Giữ vào nháp/ })).not.toBeInTheDocument();
    expect(screen.queryByRole('button', { name: /Lưu & tiếp/ })).not.toBeInTheDocument();
  });

  it('sau khi khoá, đổi giá trị mà không nhập ghi chú thì khoá nút lưu và nhắc lý do', () => {
    table(slot({ number: 5 }), { requireNote: true });
    fireEvent.click(screen.getByRole('button', { name: 'Chỉnh sửa C1a' }));
    fireEvent.change(screen.getByLabelText('Giá trị'), { target: { value: '6' } });
    expect(screen.getByText(/Đã khoá đánh giá: nhập ghi chú lý do/)).toBeInTheDocument();
    expect(screen.getByRole('button', { name: 'Lưu' })).toBeDisabled();
  });

  it('lọc nhanh các ô nhận định chưa ghi', () => {
    render(
      <JudgmentTable
        slots={[
          slot({
            claimDefinitionId: 1,
            claimCode: 'C1a',
            title: 'Đã chấm',
            status: 'Recorded',
            number: 4,
          }),
          slot({ claimDefinitionId: 2, claimCode: 'C1b', title: 'Chưa chấm', status: null }),
        ]}
        readOnly={false}
        saving={false}
        error={null}
        onSave={vi.fn()}
      />,
    );
    expect(screen.getByText(/Đã chấm/)).toBeInTheDocument();
    fireEvent.click(screen.getByRole('button', { name: 'Chưa ghi (1)' }));
    expect(screen.queryByText(/Đã chấm/)).not.toBeInTheDocument();
    expect(screen.getByText(/Chưa chấm/)).toBeInTheDocument();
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
  user: {
    id: 1,
    email: 'gv@fpt.edu.vn',
    fullName: 'GV',
    roles: ['Lecturer'],
    isFirstSignIn: false,
  },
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

  it('đưa lượt đang diễn ra lên trước và thu gọn các lượt đã đóng/huỷ vào khối mở rộng', async () => {
    useSession.setState({ session: authSession() });
    const base = me(null);
    vi.mocked(apiRequest)
      .mockReset()
      .mockResolvedValue({
        ...base,
        assignments: {
          ...base.assignments,
          councilMemberships: [
            {
              councilId: 3,
              roundId: 1,
              roundName: 'Review 1',
              milestoneType: 'ScopeReview',
              outcomeMode: 'None',
              councilRole: 'Reviewer',
              sessions: [
                {
                  sessionId: 1,
                  teamId: 5,
                  projectCode: 'FA26SE104',
                  status: 'Completed',
                  judgmentLockedAt: '2026-10-31T03:10:00Z',
                },
                {
                  sessionId: 2,
                  teamId: 6,
                  projectCode: 'FA26SE108',
                  status: 'Cancelled',
                  judgmentLockedAt: null,
                },
              ],
            },
            ...base.assignments.councilMemberships,
          ],
        },
      });
    render(
      <QueryClientProvider client={new QueryClient()}>
        <MemoryRouter>
          <CouncilSessionsPanel />
        </MemoryRouter>
      </QueryClientProvider>,
    );
    await screen.findByRole('link', { name: /FA26SE101/ });
    const summary = screen.getByText(/Các lượt đã đóng \/ đã huỷ \(2 lượt\)/);
    const details = summary.closest('details');
    expect(details?.open).toBe(false);
    expect(screen.getByRole('link', { name: /FA26SE104/ })).toBeInTheDocument();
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
      <QueryClientProvider
        client={new QueryClient({ defaultOptions: { queries: { retry: false } } })}
      >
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

describe('MyEligibilityPanel', () => {
  const rounds = [
    { id: 1, sequence: 1, name: 'Review 1', milestoneType: 'ScopeReview', status: 'Submission' },
    {
      id: 3,
      sequence: 3,
      name: 'Hội đồng 1.1',
      milestoneType: 'EligibilityCommittee',
      status: 'Draft',
    },
  ];

  it('hỏi đúng mốc xét điều kiện, và không gọi thiếu dữ liệu là chưa đạt', async () => {
    useSession.setState({ session: authSession() });
    vi.mocked(apiRequest)
      .mockReset()
      .mockImplementation((cfg) => {
        const url = cfg.url ?? '';
        if (url === '/auth/me')
          return Promise.resolve({
            ...me(null),
            assignments: {
              teams: [{ teamId: 7, termId: 5, projectCode: 'FA26SE101', isLeader: false }],
              supervisedTeams: [],
              councilMemberships: [],
            },
          });
        if (url.endsWith('/individual-eligibility'))
          return Promise.resolve([
            {
              studentId: 1,
              studentName: 'Nguyễn An',
              studentCode: 'SE180001',
              meetsOgaPartFloor: false,
              currentOga: 6.2,
              meetsOgaAverage: true,
              supervisorMeetingRate: null,
              meetsMeetingAttendance: null,
              isEligible: false,
              reasonCodes: ['oga_part_below_floor', 'insufficient_data'],
            },
          ]);
        return Promise.resolve(rounds);
      });
    render(
      <QueryClientProvider client={new QueryClient()}>
        <MemoryRouter>
          <MyEligibilityPanel />
        </MemoryRouter>
      </QueryClientProvider>,
    );

    expect(await screen.findByText('Chưa đạt')).toBeInTheDocument();
    expect(screen.getByText('Đạt')).toBeInTheDocument();
    expect(screen.getByText('OGA: 6.2')).toBeInTheDocument();
    expect(screen.getByText('Chưa đủ dữ liệu')).toBeInTheDocument();
    expect(screen.getByText(/Bạn vẫn dự buổi này/)).toBeInTheDocument();
    // Mốc đang mở là Review 1, nhưng Review 1 không xét điều kiện cá nhân.
    const urls = vi.mocked(apiRequest).mock.calls.map(([c]) => (c as { url: string }).url);
    expect(urls).toContain('/rounds/3/teams/7/individual-eligibility');
    expect(urls).not.toContain('/rounds/1/teams/7/individual-eligibility');
  });
});

describe('EligibilityTable', () => {
  it('phân biệt rõ Đạt, Chưa đạt và Chưa đủ dữ liệu cho A3, S1, S2', () => {
    render(
      <EligibilityTable
        list={[
          {
            studentId: 1,
            studentName: 'Nguyễn An',
            studentCode: 'SE180001',
            meetsOgaPartFloor: true,
            currentOga: 7.5,
            meetsOgaAverage: null,
            supervisorMeetingRate: 60,
            meetsMeetingAttendance: false,
            isEligible: false,
            reasonCodes: ['meeting_attendance_below_threshold'],
          },
        ]}
      />,
    );
    expect(screen.getByText('Đạt')).toBeInTheDocument();
    expect(screen.getByText('Chưa đủ dữ liệu')).toBeInTheDocument();
    expect(screen.getByText('Chưa đạt')).toBeInTheDocument();
    expect(screen.getByText('Có cảnh báo')).toBeInTheDocument();
  });
});

describe('SessionTabs enhancements', () => {
  it('tab Demo gửi được kết quả kiểm tra giao dịch cho use case được chọn', async () => {
    vi.mocked(apiRequest)
      .mockReset()
      .mockImplementation((cfg) => {
        const url = cfg.url ?? '';
        if (url.endsWith('/demo-results') && cfg.method === 'GET') {
          return Promise.resolve({
            reviewSessionId: 11,
            teamId: 7,
            demoBuildSha: null,
            sealedCommitSha: null,
            isCommitMismatch: null,
            transactionCheckUseCaseIds: [10],
            workflows: [],
            useCases: [
              {
                useCaseId: 10,
                code: 'UC-01',
                name: 'Đăng nhập',
                teamStatus: 'Completed',
                demoResult: 'Passed',
                demoTransactionsVerified: null,
                transactionCount: 4,
                isSelectedForTransactionCheck: true,
                isCompleted: true,
                isContradictedByDemo: false,
              },
            ],
          });
        }
        if (url.endsWith('/demo-issues')) {
          return Promise.resolve({
            reviewSessionId: 11,
            minorCount: 0,
            logicErrorCount: 0,
            showStopperCount: 0,
            items: [],
          });
        }
        return Promise.resolve({});
      });

    render(
      <QueryClientProvider
        client={new QueryClient({ defaultOptions: { queries: { retry: false } } })}
      >
        <DemoTab sessionId={11} />
      </QueryClientProvider>,
    );

    const txSelect = await screen.findByLabelText('Kiểm tra giao dịch UC-01');
    fireEvent.change(txSelect, { target: { value: 'true' } });
    fireEvent.click(screen.getByRole('button', { name: 'Lưu kết quả demo' }));

    await waitFor(() => {
      const putCall = vi
        .mocked(apiRequest)
        .mock.calls.find(
          ([c]) => c.method === 'PUT' && c.url === '/review-sessions/11/demo-results',
        );
      expect(putCall?.[0].data).toEqual({
        demoBuildSha: null,
        workflows: [],
        useCases: [
          {
            useCaseId: 10,
            demoResult: 'Passed',
            demoTransactionsVerified: true,
          },
        ],
      });
    });
  });

  it('tab Biên bản hiển thị đối chiếu khi gặp 409 MINUTE_ENTRY_CONFLICT', async () => {
    vi.mocked(apiRequest)
      .mockReset()
      .mockImplementation((cfg) => {
        const url = cfg.url ?? '';
        if (url.endsWith('/minutes') && cfg.method === 'GET') {
          return Promise.resolve({
            reviewSessionId: 11,
            isReadOnly: false,
            myCouncilRole: 'Reviewer',
            entries: [
              {
                id: 5,
                sequence: 1,
                authorUserId: 1,
                authorName: 'GV A',
                content: 'Bản cũ',
                createdAt: '2026-11-20T08:00:00Z',
                updatedAt: '2026-11-20T08:00:00Z',
                lastEditedByUserId: null,
                lastEditedByName: null,
                rowVersion: 1,
                canEdit: true,
              },
            ],
          });
        }
        if (url === '/minutes/5' && cfg.method === 'PATCH') {
          return Promise.reject(
            new ApiError({
              type: 'about:blank',
              title: 'Conflict',
              status: 409,
              detail: null,
              instance: '',
              code: 'MINUTE_ENTRY_CONFLICT',
              source: 'Conflict',
              traceId: 't1',
              errors: null,
              currentContent: 'Nội dung mới từ thư ký',
              currentRowVersion: 2,
            }),
          );
        }
        return Promise.resolve({});
      });

    render(
      <QueryClientProvider
        client={new QueryClient({ defaultOptions: { queries: { retry: false } } })}
      >
        <MinutesTab sessionId={11} />
      </QueryClientProvider>,
    );

    fireEvent.click(await screen.findByRole('button', { name: 'Sửa' }));
    fireEvent.change(screen.getByLabelText('Nội dung dòng biên bản'), {
      target: { value: 'Bản tôi đang gõ' },
    });
    fireEvent.click(screen.getByRole('button', { name: 'Lưu' }));

    expect(await screen.findByText(/Nội dung mới từ thư ký/)).toBeInTheDocument();
    expect(screen.getByRole('button', { name: 'Nạp bản máy chủ' })).toBeInTheDocument();
    expect(screen.getByRole('button', { name: 'Gửi đè bằng bản của tôi' })).toBeInTheDocument();
  });

  it('tab Demo lọc được danh sách use case mâu thuẫn lời khai', async () => {
    vi.mocked(apiRequest)
      .mockReset()
      .mockImplementation((cfg) => {
        const url = cfg.url ?? '';
        if (url.endsWith('/demo-results') && cfg.method === 'GET') {
          return Promise.resolve({
            reviewSessionId: 11,
            teamId: 7,
            demoBuildSha: null,
            sealedCommitSha: null,
            isCommitMismatch: null,
            transactionCheckUseCaseIds: [],
            workflows: [],
            useCases: [
              {
                useCaseId: 10,
                code: 'UC-01',
                name: 'Đăng nhập',
                teamStatus: 'Completed',
                demoResult: 'Passed',
                demoTransactionsVerified: null,
                transactionCount: 2,
                isSelectedForTransactionCheck: false,
                isCompleted: true,
                isContradictedByDemo: false,
              },
              {
                useCaseId: 11,
                code: 'UC-02',
                name: 'Thanh toán',
                teamStatus: 'Completed',
                demoResult: 'Failed',
                demoTransactionsVerified: null,
                transactionCount: 5,
                isSelectedForTransactionCheck: false,
                isCompleted: false,
                isContradictedByDemo: true,
              },
            ],
          });
        }
        return Promise.resolve({
          reviewSessionId: 11,
          minorCount: 0,
          logicErrorCount: 0,
          showStopperCount: 0,
          items: [],
        });
      });

    render(
      <QueryClientProvider
        client={new QueryClient({ defaultOptions: { queries: { retry: false } } })}
      >
        <DemoTab sessionId={11} />
      </QueryClientProvider>,
    );

    await screen.findByText(/UC-01/);
    fireEvent.click(screen.getByRole('button', { name: 'Mâu thuẫn (1)' }));
    expect(screen.queryByText(/UC-01/)).not.toBeInTheDocument();
    expect(screen.getByText(/UC-02/)).toBeInTheDocument();
  });

  it('ContributionsSection tự điền thành viên nhóm khi mốc chưa có bảng đóng góp', async () => {
    vi.mocked(apiRequest)
      .mockReset()
      .mockImplementation((cfg) => {
        const url = cfg.url ?? '';
        if (url.endsWith('/contributions')) {
          return Promise.resolve({
            roundId: 2,
            teamId: 7,
            totalSharePercent: 0,
            isConfirmed: false,
            supervisorConfirmedAt: null,
            rows: [],
          });
        }
        if (url === '/teams/7') {
          return Promise.resolve({
            id: 7,
            termId: 1,
            projectCode: 'FA26SE105',
            nameEn: 'StockWise',
            nameVi: null,
            description: null,
            status: 'Active',
            importBatchId: null,
            members: [
              {
                studentId: 101,
                studentCode: 'SE182121',
                fullName: 'Nguyễn Đức Kiên',
                email: 'kien@fpt.edu.vn',
                major: null,
                cohort: null,
                isLeader: true,
              },
              {
                studentId: 102,
                studentCode: 'SE182122',
                fullName: 'Võ Văn Lộc',
                email: 'loc@fpt.edu.vn',
                major: null,
                cohort: null,
                isLeader: false,
              },
            ],
            supervisors: [],
            createdAt: '2026-10-01T00:00:00Z',
          });
        }
        if (url.endsWith('/submission')) {
          return Promise.resolve({
            id: 20,
            teamId: 7,
            projectCode: 'FA26SE105',
            roundId: 2,
            roundName: 'Review 2',
            milestoneType: 'DesignReview',
            status: 'Draft',
            lockAt: null,
            canUpload: true,
            finalizedAt: null,
            finalizedByStudentId: null,
            sealedAt: null,
            isAutoFinalized: false,
            isIncomplete: false,
            commitSha: null,
            note: null,
            rowVersion: 1,
            requiredTags: [],
            missingRequiredTags: [],
            artifacts: [],
          });
        }
        return Promise.resolve({});
      });

    render(
      <QueryClientProvider
        client={new QueryClient({ defaultOptions: { queries: { retry: false } } })}
      >
        <ContributionsSection teamId={7} roundId={2} canEdit canConfirm={false} />
      </QueryClientProvider>,
    );

    expect(await screen.findByText(/Nguyễn Đức Kiên/)).toBeInTheDocument();
    expect(screen.getByText('Võ Văn Lộc')).toBeInTheDocument();
    expect(screen.getByText('Team Leader')).toBeInTheDocument();

    fireEvent.click(screen.getByRole('button', { name: 'Chỉnh sửa Nguyễn Đức Kiên' }));
    expect(await screen.findByDisplayValue('Team Leader')).toBeInTheDocument();
    fireEvent.change(screen.getByLabelText('Tỉ lệ đóng góp (%)'), { target: { value: '60' } });
    fireEvent.click(screen.getByRole('button', { name: 'Xong' }));

    expect(screen.getByText('Tổng phân bổ: 60% / 100%')).toBeInTheDocument();

    fireEvent.click(screen.getByRole('button', { name: 'Chỉnh sửa Võ Văn Lộc' }));
    const shareInput = await screen.findByLabelText('Tỉ lệ đóng góp (%)');
    expect(shareInput).toHaveAttribute('max', '40');
    fireEvent.change(shareInput, { target: { value: '50' } });
    expect(screen.getByText(/Tỉ lệ tối đa có thể nhập là 40%/)).toBeInTheDocument();
    expect(screen.getByRole('button', { name: 'Xong' })).toBeDisabled();

    fireEvent.click(screen.getByRole('button', { name: 'Dùng tối đa (40%)' }));
    fireEvent.change(screen.getByLabelText('Vai trò'), { target: { value: 'Backend' } });
    fireEvent.click(screen.getByRole('button', { name: 'Xong' }));
    expect(screen.getByText('Tổng phân bổ: 100% / 100%')).toBeInTheDocument();
  });

  it.each([
    { role: 'ProgramManager', calls: 0 },
    { role: 'Student', calls: 1 },
  ])('$role xem bảng đóng góp: gọi bộ minh chứng $calls lần (SCR-53)', async ({ role, calls }) => {
    useSession.setState({ session: authSession() });
    vi.mocked(apiRequest)
      .mockReset()
      .mockImplementation((c: { url?: string }) =>
        Promise.resolve(
          c.url?.endsWith('/contributions')
            ? { rows: [], totalSharePercent: 0, isConfirmed: false, supervisorConfirmedAt: null }
            : c.url === '/auth/me'
              ? {
                  roles: [role],
                  assignments: { teams: [], supervisedTeams: [], councilMemberships: [] },
                }
              : {},
        ),
      );
    render(
      <QueryClientProvider client={new QueryClient()}>
        <ContributionsSection teamId={7} roundId={2} canEdit={false} canConfirm={false} />
      </QueryClientProvider>,
    );

    expect(await screen.findByText(/Nhóm chưa khai bảng đóng góp/)).toBeInTheDocument();
    const urls = () => vi.mocked(apiRequest).mock.calls.map(([c]) => (c as { url: string }).url);
    // /teams/7 và /auth/me đi cùng lượt render: chờ me xong rồi mới đếm.
    await waitFor(() => expect(urls()).toContain('/auth/me'));
    await waitFor(() =>
      expect(urls().filter((u) => u.endsWith('/submission'))).toHaveLength(calls),
    );
  });

  it('OgaTable hiển thị header gọn R1..R7 và xem được tên đầy đủ khi mở chú thích', () => {
    vi.mocked(apiRequest).mockReset().mockResolvedValue({});
    render(
      <QueryClientProvider
        client={new QueryClient({ defaultOptions: { queries: { retry: false } } })}
      >
        <MemoryRouter>
          <OgaTable
            teamId={7}
            canEdit
            isPm={false}
            data={{
              teamId: 7,
              components: [
                {
                  reportNo: 1,
                  name: 'Project Introduction (Report 1)',
                  weightPercent: 4,
                  minPartScore: 2,
                },
                {
                  reportNo: 2,
                  name: 'Project Management Plan (Report 2)',
                  weightPercent: 8,
                  minPartScore: 2,
                },
              ],
              students: [
                {
                  studentId: 101,
                  studentName: 'Nguyễn Đức Kiên',
                  studentCode: 'SE182121',
                  parts: [
                    { reportNo: 1, score: null, isBelowMinimum: false, isLocked: false },
                    { reportNo: 2, score: null, isBelowMinimum: false, isLocked: true },
                  ],
                  currentOga: null,
                  partsBelowMinimum: [],
                },
              ],
              lock: {
                eligibilityCommitteeStartedAt: null,
                defenseCommitteeStartedAt: null,
                lockedReportNumbers: [2],
              },
            }}
          />
        </MemoryRouter>
      </QueryClientProvider>,
    );

    expect(screen.getByRole('columnheader', { name: /R1/ })).toBeInTheDocument();
    expect(screen.getByText('Tên đầy đủ các báo cáo (R1–R2)')).toBeInTheDocument();
    fireEvent.click(screen.getByText('Tên đầy đủ các báo cáo (R1–R2)'));
    expect(screen.getAllByText(/Project Introduction/).length).toBeGreaterThan(0);

    fireEvent.change(screen.getByLabelText('Điểm phần 1 của Nguyễn Đức Kiên'), {
      target: { value: '8.5' },
    });
    expect(screen.getByRole('button', { name: 'Lưu điểm OGA (1)' })).toBeInTheDocument();
  });
});
