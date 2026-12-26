// Test của ANL. Luật quan trọng nhất của module này không phải con số mà là CÁCH NÓI: dữ liệu
// Industry bị che trước khi hội đồng khoá đánh giá là "chưa tới lúc", không phải lỗi; và một query
// thất bại không bao giờ được hiện thành câu "không có gì" — panel cảnh báo nói sai câu đó thì
// người đọc tin là nhóm ổn.

import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import { fireEvent, render, screen, waitFor } from '@testing-library/react';
import { MemoryRouter } from 'react-router';
import { describe, expect, it, vi } from 'vitest';

import { apiRequest } from '@/lib/api-client';
import { ApiError } from '@/lib/problem-details';
import { useSession } from '@/stores/session';
import type { ApiProblem } from '@/types/api';
import type { AuthSession } from '@/types/auth';

import { estimatedPercent } from '../estimated-percent';
import type { StudentContribution, TeamAnalytics } from '../types';
import { AnalyticsScreen } from './AnalyticsScreen';
import { StudentAnalyticsPanel } from './DashboardPanels';

vi.mock('@/lib/api-client', async (orig) => ({
  ...(await orig<Record<string, unknown>>()),
  apiRequest: vi.fn(),
}));

const problem = (overrides: Partial<ApiProblem>) =>
  new ApiError({
    type: 'about:blank',
    title: 'Chưa mở',
    status: 403,
    detail: null,
    instance: '',
    code: 'FORBIDDEN_BEFORE_JUDGMENT_LOCK',
    source: 'Authorization',
    traceId: '',
    errors: null,
    ...overrides,
  });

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
  user: { id: 1, email: 'sv@fpt.edu.vn', fullName: 'SV', roles: ['Student'], isFirstSignIn: false },
  privacyNotice,
});

const me = () => ({
  user: authSession().user,
  roles: ['Student'],
  student: { studentCode: 'SE182101', gitHubUsername: 'a-b-101', major: null, cohort: null },
  lecturer: null,
  privacyNotice,
  assignments: {
    teams: [{ teamId: 7, projectCode: 'FA26SE101', termId: 2, isLeader: true }],
    supervisedTeams: [],
    councilMemberships: [],
  },
});

const analytics = (overrides: Partial<TeamAnalytics> = {}): TeamAnalytics => ({
  teamId: 7,
  projectCode: 'FA26SE101',
  repositoryFullName: 'team/smartpark',
  lastSyncedAt: '2026-11-24T08:00:00Z',
  contributingCommitCount: 120,
  mergeCommitCount: 8,
  weeklyCommits: [],
  students: [],
  pullRequestReviewRatioPercent: 75,
  pullRequestCount: 20,
  qualityTrend: [],
  ...overrides,
});

const student = (overrides: Partial<StudentContribution> = {}): StudentContribution => ({
  studentId: 1,
  studentName: 'Trần Minh Khôi',
  studentCode: 'SE183001',
  gitHubUsername: null,
  declaredSharePercent: null,
  commitSharePercent: 0,
  deltaPercent: null,
  ownedPathCommitSharePercent: null,
  commitCount: 0,
  weeklyCommits: [],
  ...overrides,
});

const team = { id: 7, termId: 2, projectCode: 'FA26SE101' };

/** Trả đáp án theo URL: màn Analytics hỏi nhóm, chuỗi mốc, `/auth/me` và số liệu trong cùng một lần render. */
function routeBy(answers: Array<[string, unknown]>) {
  vi.mocked(apiRequest)
    .mockReset()
    .mockImplementation(((config: { url: string }) => {
      for (const [fragment, answer] of answers)
        if (config.url.includes(fragment))
          return answer instanceof Error ? Promise.reject(answer) : Promise.resolve(answer);
      return Promise.resolve([]);
    }) as never);
}

const client = () => new QueryClient({ defaultOptions: { queries: { retry: false } } });

function show(node: React.ReactNode) {
  useSession.setState({ session: authSession() });
  render(
    <QueryClientProvider client={client()}>
      <MemoryRouter>{node}</MemoryRouter>
    </QueryClientProvider>,
  );
}

describe('AnalyticsScreen', () => {
  it('403 trước khi khoá đánh giá hiện như "chưa tới lúc", không như lỗi (BR-31)', async () => {
    routeBy([
      ['/auth/me', me()],
      ['/teams/7/analytics', problem({})],
      ['/teams/7', team],
    ]);
    show(<AnalyticsScreen teamId={7} />);
    expect(await screen.findByText(/mở cho hội đồng sau khi khoá đánh giá/)).toBeInTheDocument();
    // `role` là thứ phân biệt hai cách nói: status = chờ, alert = sai. Thành viên hội đồng đọc
    // màn này trước khi khoá, và một ô đỏ ở đây làm họ tưởng hệ thống hỏng.
    expect(screen.getByRole('status')).toBeInTheDocument();
    expect(screen.queryByRole('alert')).not.toBeInTheDocument();
  });

  it('lỗi thật thì vẫn là lỗi, có mã để báo lại', async () => {
    routeBy([
      ['/auth/me', me()],
      [
        '/teams/7/analytics',
        problem({ code: 'INTERNAL_ERROR', status: 500, source: 'Unexpected' }),
      ],
      ['/teams/7', team],
    ]);
    show(<AnalyticsScreen teamId={7} />);
    await waitFor(() => expect(screen.getByRole('alert')).toBeInTheDocument());
    // Mã nằm trong ô chi tiết của ProblemNotice, chỉ hiện khi người dùng mở nó ra.
    fireEvent.click(screen.getByRole('button', { name: 'Xem chi tiết lỗi' }));
    expect(await screen.findByText(/INTERNAL_ERROR/)).toBeInTheDocument();
  });

  it('commit không ghép được với ai thì nói rõ lý do, không để cả nhóm cùng 0%', async () => {
    routeBy([
      ['/auth/me', me()],
      [
        '/teams/7/analytics',
        analytics({
          contributingCommitCount: 292,
          students: [student(), student({ studentId: 2, studentName: 'Lê Hoàng Phúc' })],
        }),
      ],
      ['/teams/7', team],
    ]);
    show(<AnalyticsScreen teamId={7} />);
    expect(await screen.findByText('Chưa biết 292 commit là của ai')).toBeInTheDocument();
    expect(screen.getByText(/2\/2 sinh viên chưa khai GitHub username/)).toBeInTheDocument();
    expect(screen.getAllByText('Chưa khai GitHub username nên chưa tính được')).toHaveLength(2);
  });

  it('chênh lệch theo deltaPercent của API: khai trừ làm, nên số âm là làm nhiều hơn khai', async () => {
    routeBy([
      ['/auth/me', me()],
      [
        '/teams/7/analytics',
        analytics({
          students: [
            student({
              gitHubUsername: 'sv301',
              commitCount: 124,
              commitSharePercent: 42.4658,
              declaredSharePercent: 34,
              deltaPercent: -8.4658,
            }),
            student({
              studentId: 2,
              gitHubUsername: 'sv303',
              commitCount: 64,
              commitSharePercent: 21.9178,
              declaredSharePercent: 33,
              deltaPercent: 11.0822,
            }),
          ],
        }),
      ],
      ['/teams/7', team],
    ]);
    show(<AnalyticsScreen teamId={7} />);
    expect(await screen.findByText('Làm 42,5% (124 commit), khai 34%')).toBeInTheDocument();
    expect(screen.getByText('nhiều hơn phần đã khai 8,5 điểm %')).toBeInTheDocument();
    expect(screen.getByText('ít hơn phần đã khai 11,1 điểm %')).toBeInTheDocument();
  });

  it('mở màn là mốc hiện tại, hỏi số liệu đúng một lần kèm mốc đó, cảnh báo có đơn vị', async () => {
    routeBy([
      ['/auth/me', me()],
      ['/teams/7/analytics', analytics()],
      [
        '/teams/7/early-warnings',
        {
          evaluatedAgainstFrameworkCode: 'SE-COMMITTEE-1.1',
          warnings: [
            {
              key: 'commits_concentrated_in_last_weeks',
              value: 72.4138,
              threshold: 60,
              studentId: null,
              studentName: null,
            },
            {
              key: 'declared_share_gap',
              value: 6.0606,
              threshold: 0.05,
              studentId: 4,
              studentName: 'Ngô Phương Linh',
            },
          ],
        },
      ],
      ['/teams/7', team],
      [
        '/terms/2/rounds',
        [
          { id: 33, name: 'Council 1.1', status: 'Reviewing', sequence: 3 },
          { id: 32, name: 'Review 2', status: 'Closed', sequence: 2 },
        ],
      ],
    ]);
    show(<AnalyticsScreen teamId={7} />);
    expect(await screen.findByRole('combobox', { name: 'Mốc đang xem' })).toHaveDisplayValue(
      'Council 1.1 (mốc hiện tại)',
    );
    const warning = await screen.findByText('Commit dồn vào các tuần cuối');
    expect(warning.closest('li')).toHaveTextContent(
      'Commit dồn vào các tuần cuối: 72,4% (ngưỡng 60%)',
    );
    expect(screen.getByText(/Ngô Phương Linh: 6,1 điểm %/)).toHaveTextContent(
      '(ngưỡng 0,05 điểm %)',
    );
    const asked = vi.mocked(apiRequest).mock.calls.filter(([c]) => c.url === '/teams/7/analytics');
    expect(asked.map(([c]) => c.params as unknown)).toEqual([{ roundId: 33 }]);
  });

  it('phần trăm ước lượng chạy từ 1, chỉ tăng và không tự lên 100', () => {
    const steps = [0, 1_000, 3_000, 8_000, 60_000].map(estimatedPercent);
    expect(steps[0]).toBe(1);
    expect(steps.at(-1)).toBe(95);
    expect(steps).toEqual([...steps].sort((a, b) => a - b));
  });

  it('đang đồng bộ thì khoá nút và hiện vòng tròn %, xong mới lên 100% rồi ẩn', async () => {
    let finish: (value: unknown) => void = () => undefined;
    const supervisor = me();
    routeBy([
      [
        '/auth/me',
        {
          ...supervisor,
          roles: ['Lecturer'],
          assignments: { ...supervisor.assignments, teams: [], supervisedTeams: [{ teamId: 7 }] },
        },
      ],
      ['/repository/sync', new Promise((resolve) => (finish = resolve))],
      ['/teams/7/analytics', analytics()],
      ['/teams/7', team],
    ]);
    show(<AnalyticsScreen teamId={7} />);
    const button = await screen.findByRole('button', { name: 'Đồng bộ lại' });
    fireEvent.click(button);
    expect(await screen.findByText('Đang lấy dữ liệu từ GitHub…')).toBeInTheDocument();
    expect(button).toBeDisabled();
    const ring = screen.getByRole('progressbar');
    expect(Number(ring.getAttribute('aria-valuenow'))).toBeLessThan(100);

    finish({});
    await waitFor(() => expect(screen.getByRole('progressbar')).toHaveTextContent('100%'));
    await waitFor(() => expect(screen.queryByRole('progressbar')).not.toBeInTheDocument(), {
      timeout: 2_000,
    });
    expect(button).toBeEnabled();
  });

  it('đồng bộ lỗi thì vòng tròn ẩn ngay, không hiện 100%', async () => {
    routeBy([
      ['/auth/me', me()],
      ['/repository/sync', problem({ code: 'ANALYTICS_PROVIDER_UNAVAILABLE', status: 503 })],
      ['/teams/7/analytics', analytics()],
      ['/teams/7', team],
    ]);
    show(<AnalyticsScreen teamId={7} />);
    fireEvent.click(await screen.findByRole('button', { name: 'Đồng bộ lại' }));
    expect(await screen.findByText(/GitHub hiện không phản hồi/)).toBeInTheDocument();
    expect(screen.queryByRole('progressbar')).not.toBeInTheDocument();
  });

  it.each([
    ['leader', true, 'team/smartpark', true],
    ['thành viên thường', false, 'team/smartpark', false],
    ['leader chưa khai repository', true, null, false],
  ])('nút đồng bộ: %s', async (_, isLeader, repositoryFullName, isShown) => {
    const student = me();
    routeBy([
      [
        '/auth/me',
        {
          ...student,
          assignments: {
            ...student.assignments,
            teams: [{ ...student.assignments.teams[0], isLeader }],
          },
        },
      ],
      ['/teams/7/analytics', analytics({ repositoryFullName })],
      ['/teams/7', team],
    ]);
    show(<AnalyticsScreen teamId={7} />);
    await screen.findByRole('heading', { name: 'Mỗi bạn đóng góp bao nhiêu?' });
    const button = screen.queryByRole('button', { name: 'Đồng bộ lại' });
    if (isShown) expect(button).toBeEnabled();
    else expect(button).not.toBeInTheDocument();
  });

  it('đọc danh sách mốc hỏng thì báo lỗi, phần commit vẫn hiện', async () => {
    routeBy([
      ['/auth/me', me()],
      ['/teams/7/analytics', analytics()],
      ['/teams/7', team],
      ['/terms/2/rounds', problem({ code: 'INTERNAL_ERROR', status: 500, source: 'Unexpected' })],
    ]);
    show(<AnalyticsScreen teamId={7} />);
    expect(await screen.findByRole('list', { name: 'Số liệu chung của nhóm' })).toBeInTheDocument();
    expect(screen.getByRole('alert')).toBeInTheDocument();
  });
});

describe('StudentAnalyticsPanel', () => {
  it('thành viên chưa khai GitHub được đánh dấu ngay cạnh tên', async () => {
    routeBy([
      ['/auth/me', me()],
      [
        '/teams/7/analytics',
        analytics({
          students: [
            {
              studentId: 1,
              studentName: 'Hoàng Quốc Long',
              studentCode: 'SE182101',
              gitHubUsername: null,
              declaredSharePercent: 25,
              commitSharePercent: null,
              deltaPercent: null,
              ownedPathCommitSharePercent: null,
              commitCount: 0,
              weeklyCommits: [],
            },
          ],
        }),
      ],
    ]);
    show(<StudentAnalyticsPanel />);
    // Không khai username là LÝ DO tỉ lệ trông lệch; thiếu dấu này thì nhóm đi tranh luận về
    // một con số sai mà không ai biết vì sao.
    expect(await screen.findByText('chưa khai GitHub')).toBeInTheDocument();
  });

  it('nhóm chưa khai repository nói rõ, không hiện số 0 như thể đã đo', async () => {
    routeBy([
      ['/auth/me', me()],
      ['/teams/7/analytics', analytics({ repositoryFullName: null, lastSyncedAt: null })],
    ]);
    show(<StudentAnalyticsPanel />);
    expect(await screen.findByText('Chưa khai repository')).toBeInTheDocument();
  });

  it('lỗi tải số liệu không bị biến thành câu "chưa khai repository"', async () => {
    routeBy([
      ['/auth/me', me()],
      [
        '/teams/7/analytics',
        problem({ code: 'INTERNAL_ERROR', status: 500, source: 'Unexpected' }),
      ],
    ]);
    show(<StudentAnalyticsPanel />);
    await waitFor(() => expect(screen.getByRole('alert')).toBeInTheDocument());
    expect(screen.queryByText('Chưa khai repository')).not.toBeInTheDocument();
  });

  it('chưa thuộc nhóm nào thì nói thẳng, không quay vòng tải', async () => {
    routeBy([
      [
        '/auth/me',
        { ...me(), assignments: { teams: [], supervisedTeams: [], councilMemberships: [] } },
      ],
    ]);
    show(<StudentAnalyticsPanel />);
    expect(await screen.findByText(/chưa thuộc nhóm nào/)).toBeInTheDocument();
  });
});
