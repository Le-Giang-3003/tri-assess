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

import type { TeamAnalytics } from '../types';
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
      ['/teams/7', { id: 7, termId: 2, projectCode: 'FA26SE101' }],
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
      ['/teams/7', { id: 7, termId: 2, projectCode: 'FA26SE101' }],
    ]);
    show(<AnalyticsScreen teamId={7} />);
    await waitFor(() => expect(screen.getByRole('alert')).toBeInTheDocument());
    // Mã nằm trong ô chi tiết của ProblemNotice, chỉ hiện khi người dùng mở nó ra.
    fireEvent.click(screen.getByRole('button', { name: 'Xem chi tiết lỗi' }));
    expect(await screen.findByText(/INTERNAL_ERROR/)).toBeInTheDocument();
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
