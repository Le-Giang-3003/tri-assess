import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import { fireEvent, render, screen, within } from '@testing-library/react';
import { createMemoryRouter, RouterProvider } from 'react-router';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';

import { routes } from '@/app/router';
import { useSession } from '@/stores/session';
import type { AccountRole, AuthSession } from '@/types/auth';

import type {
  Claim,
  Framework,
  FrameworkDiff,
  FrameworkHistory,
  FrameworkUsage,
  PublishPreflight,
  ScoreComponentSet,
} from '../types';

function session(roles: AccountRole[]): AuthSession {
  return {
    accessToken: 'a',
    tokenType: 'Bearer',
    expiresIn: 900,
    accessTokenExpiresAt: new Date(Date.now() + 15 * 60_000).toISOString(),
    refreshToken: 'r',
    refreshTokenExpiresAt: new Date(Date.now() + 86_400_000).toISOString(),
    user: { id: 7, email: 'pm@fpt.edu.vn', fullName: 'Điều phối', roles, isFirstSignIn: false },
    privacyNotice: {
      currentVersion: 1,
      acknowledgedVersion: 1,
      acknowledgementRequired: false,
      researchConsent: false,
      upcoming: null,
    },
  };
}

const claimA1: Claim = {
  id: 11,
  code: 'A1',
  category: 'Criterion',
  title: 'Mỗi sinh viên làm đúng phần mình khai',
  description: null,
  guidanceForTeams: null,
  valueType: 'Level',
  scope: 'Individual',
  comparator: null,
  threshold: null,
  tolerance: 0,
  isCritical: true,
  consequenceScope: 'Team',
  ceilingOnNotMet: null,
  ceilingOnNeedsRevision: 'PassWithRevisions',
  ceilingOnFail: 'Redo',
  sortOrder: 1,
  sources: [
    {
      source: 'Internal',
      isRequired: true,
      origin: 'Manual',
      checkKey: null,
      passThreshold: null,
      failThreshold: null,
      inputHint: null,
    },
    {
      source: 'Industry',
      isRequired: false,
      origin: 'Derived',
      checkKey: 'owned_path_commit_share',
      passThreshold: 0.6,
      failThreshold: 0.3,
      inputHint: null,
    },
  ],
  standardRefs: [{ id: 1, standard: 'ISO/IEC 25010:2023', reference: '5.1', note: null }],
};

const claimC4: Claim = {
  ...claimA1,
  id: 12,
  code: 'C4',
  category: 'Condition',
  title: 'Tỉ lệ commit của từng sinh viên',
  valueType: 'Number',
  comparator: 'Gte',
  threshold: null,
  isCritical: false,
  ceilingOnNeedsRevision: null,
  ceilingOnFail: null,
  ceilingOnNotMet: 'Redo',
  sources: [],
  standardRefs: [],
};

const framework: Framework = {
  id: 4,
  code: 'SE-COMMITTEE-1.1',
  version: 1,
  milestoneType: 'EligibilityCommittee',
  name: 'Hội đồng 1.1 — Xét điều kiện bảo vệ',
  sourceDocument: 'Syllabus SEP490 ID 14085',
  supersedesFrameworkId: null,
  passScoreThreshold: null,
  status: 'Draft',
  publishedAt: null,
  publishedByUserId: null,
  publishedByName: null,
  createdByUserId: 7,
  createdAt: '2026-10-26T08:15:00Z',
  isEditable: true,
  allowsClaimCeilings: true,
  allowsScoreComponents: false,
  claims: [claimA1, claimC4],
  scoreComponents: [],
  usedByRoundCount: 0,
};

const preflight: PublishPreflight = {
  frameworkId: 4,
  code: framework.code,
  version: 1,
  milestoneType: 'EligibilityCommittee',
  status: 'Draft',
  canPublish: false,
  blockers: [
    {
      key: 'CLAIM_MISSING_THRESHOLD',
      claimCode: 'C4',
      message: 'Nhận định kiểu Number phải có ngưỡng.',
    },
    { key: 'CLAIM_WITHOUT_SOURCE', claimCode: 'C4', message: 'Nhận định chưa có nguồn nào.' },
  ],
};

function renderAt(path: string, seed: (client: QueryClient) => void, roles: AccountRole[]) {
  useSession.setState({ session: session(roles) });
  const client = new QueryClient({
    defaultOptions: { queries: { retry: false, enabled: false, staleTime: Infinity } },
  });
  seed(client);
  render(
    <QueryClientProvider client={client}>
      <RouterProvider router={createMemoryRouter(routes, { initialEntries: [path] })} />
    </QueryClientProvider>,
  );
}

afterEach(() => useSession.setState({ session: null, endedReason: null }));

describe('SCR-18 · màn soạn khung', () => {
  // Màn rộng: bảng nhận định (dưới 640px là danh sách hai tầng).
  beforeEach(() => {
    vi.spyOn(window, 'matchMedia').mockImplementation(
      (query: string) =>
        ({
          matches: query.includes('min-width'),
          media: query,
          onchange: null,
          addEventListener: () => undefined,
          removeEventListener: () => undefined,
          addListener: () => undefined,
          removeListener: () => undefined,
          dispatchEvent: () => false,
        }) as MediaQueryList,
    );
  });
  afterEach(() => vi.restoreAllMocks());

  const seed = (fw: Framework) => (c: QueryClient) => {
    c.setQueryData(['fwk', 'framework', fw.id], fw);
    c.setQueryData(['fwk', 'claims', fw.id], fw.claims);
    c.setQueryData(['fwk', 'preflight', fw.id], preflight);
  };

  it('khung Nháp: bảng nhận định, ngưỡng chưa chốt, danh sách chặn publish', () => {
    renderAt('/pm/frameworks/4', seed(framework), ['ProgramManager']);
    expect(screen.getByRole('heading', { level: 1 })).toHaveTextContent('SE-COMMITTEE-1.1 v1');
    expect(screen.getByText('chưa chốt')).toBeInTheDocument();
    expect(screen.getByText('owned_path_commit_share')).toBeInTheDocument();
    // "Đánh giá ở" và "Trần áp lên" là hai cột riêng.
    expect(screen.getByRole('columnheader', { name: 'Đánh giá ở' })).toBeInTheDocument();
    expect(screen.getByRole('columnheader', { name: 'Trần áp lên' })).toBeInTheDocument();
    expect(screen.getByText(/Còn/)).toHaveTextContent('Còn 2 việc');
    expect(screen.getByRole('button', { name: /Publish SE-COMMITTEE-1.1 v1/ })).toBeDisabled();
    expect(screen.getByRole('button', { name: 'Thêm nhận định' })).toBeInTheDocument();
  });

  it('mở nhận định từ URL thì hiện form với ba trụ cố định', () => {
    renderAt('/pm/frameworks/4?claim=A1', seed(framework), ['ProgramManager']);
    expect(screen.getByRole('heading', { name: 'Định nghĩa của A1' })).toBeInTheDocument();
    expect(screen.getByRole('button', { name: 'Lưu nguồn' })).toBeInTheDocument();
    // Level: có hai ô trần theo mức, không có ô ngưỡng.
    expect(screen.getByLabelText('Khi Cần sửa')).toBeInTheDocument();
    expect(screen.queryByLabelText('Ngưỡng')).not.toBeInTheDocument();
  });

  it('sửa mà chưa lưu: Đóng hỏi trước (Esc huỷ, focus về nút), đổi nhận định thì bị chặn', () => {
    renderAt('/pm/frameworks/4?claim=A1', seed(framework), ['ProgramManager']);
    fireEvent.change(screen.getByLabelText('Nội dung nhận định'), {
      target: { value: 'Nội dung đã đổi' },
    });
    expect(screen.getByText('Chưa lưu')).toBeInTheDocument();

    fireEvent.click(screen.getByRole('button', { name: 'Đóng' }));
    const consequence = screen.getByText(/Còn định nghĩa chưa lưu/);
    expect(consequence).toHaveFocus();
    fireEvent.keyDown(consequence, { key: 'Escape' });
    expect(screen.getByRole('button', { name: 'Đóng' })).toHaveFocus();

    fireEvent.click(screen.getByRole('button', { name: 'Sửa C4' }));
    expect(screen.getByText(/Đi tiếp sẽ bỏ các thay đổi đó/)).toHaveFocus();
    fireEvent.click(screen.getByRole('button', { name: 'Ở lại sửa tiếp' }));
    expect(screen.getByLabelText('Nội dung nhận định')).toHaveValue('Nội dung đã đổi');
  });

  it('nội dung nhận định toàn khoảng trắng bị chặn tại chỗ; chưa sửa gì thì chưa cho lưu', () => {
    renderAt('/pm/frameworks/4?claim=A1', seed(framework), ['ProgramManager']);
    expect(screen.getByRole('button', { name: 'Lưu định nghĩa' })).toBeDisabled();
    expect(screen.getByRole('button', { name: 'Lưu nguồn' })).toBeDisabled();
    fireEvent.change(screen.getByLabelText('Nội dung nhận định'), { target: { value: '   ' } });
    fireEvent.click(screen.getByRole('button', { name: 'Lưu định nghĩa' }));
    expect(screen.getByText('Nhập nội dung nhận định.')).toBeInTheDocument();
  });

  it('khung đã publish thì chỉ đọc và mời tạo phiên bản mới (BR-21)', () => {
    const published: Framework = {
      ...framework,
      status: 'Published',
      isEditable: false,
      publishedAt: '2026-10-27T02:00:00Z',
      publishedByName: 'Điều phối',
    };
    renderAt('/pm/frameworks/4', seed(published), ['ProgramManager']);
    expect(screen.getByText(/khung chỉ đọc/)).toBeInTheDocument();
    expect(screen.getByRole('button', { name: 'Tạo phiên bản mới' })).toBeInTheDocument();
    expect(screen.queryByRole('button', { name: 'Thêm nhận định' })).not.toBeInTheDocument();
    expect(screen.queryByRole('button', { name: /^Publish/ })).not.toBeInTheDocument();
  });

  it('khung Hội đồng bảo vệ có ma trận điểm, không có cột mức trần', () => {
    const defense: Framework = {
      ...framework,
      id: 9,
      code: 'SE-DEFENSE-1.2',
      milestoneType: 'DefenseCommittee',
      allowsClaimCeilings: false,
      allowsScoreComponents: true,
      claims: [],
    };
    const set: ScoreComponentSet = {
      frameworkId: 9,
      components: [
        {
          id: 1,
          code: 'PRESENT',
          name: 'Trình bày',
          description: null,
          maxScore: 10,
          weightPercent: 60,
          scoreScope: 'Team',
          passFloor: null,
          displayOrder: 1,
        },
      ],
      totalWeightPercent: 60,
      passScoreThreshold: null,
      isEditable: true,
    };
    renderAt(
      '/pm/frameworks/9',
      (c) => {
        seed(defense)(c);
        c.setQueryData(['fwk', 'score-components', 9], set);
      },
      ['ProgramManager'],
    );
    const scores = screen.getByRole('region', { name: 'Ma trận điểm' });
    expect(within(scores).getByText('60 / 100')).toBeInTheDocument();
    expect(within(scores).getByRole('button', { name: 'Lưu ma trận điểm' })).toBeDisabled();
    expect(screen.queryByRole('columnheader', { name: 'Mức trần' })).not.toBeInTheDocument();
  });
});

describe('SCR-19 · lịch sử tiêu chí', () => {
  const history: FrameworkHistory = {
    code: 'SE-COMMITTEE-1.1',
    versions: [
      {
        id: 4,
        version: 1,
        milestoneType: 'EligibilityCommittee',
        name: framework.name,
        status: 'Published',
        supersedesFrameworkId: null,
        publishedAt: '2026-10-27T02:00:00Z',
        publishedByUserId: 7,
        publishedByName: 'Điều phối',
        claimCount: 25,
        usedByRoundCount: 1,
        createdAt: '2026-10-26T08:15:00Z',
      },
      {
        id: 9,
        version: 2,
        milestoneType: 'EligibilityCommittee',
        name: framework.name,
        status: 'Draft',
        supersedesFrameworkId: 4,
        publishedAt: null,
        publishedByUserId: null,
        publishedByName: null,
        claimCount: 26,
        usedByRoundCount: 0,
        createdAt: '2026-10-28T08:15:00Z',
      },
    ],
  };
  const diff: FrameworkDiff = {
    code: history.code,
    from: { id: 4, version: 1, status: 'Published', publishedAt: '2026-10-27T02:00:00Z' },
    to: { id: 9, version: 2, status: 'Draft', publishedAt: null },
    addedClaims: [{ code: 'C6', title: 'Nhận định mới', valueType: 'YesNo', scope: 'Team' }],
    removedClaims: [],
    changedClaims: [
      {
        code: 'B1',
        title: 'Hoàn thành ít nhất 75% use case',
        changes: [
          { field: 'threshold', from: '0.75', to: '0.8' },
          { field: 'sources.Industry.checkKey', from: 'commit_share', to: null },
        ],
      },
    ],
    frameworkChanges: [],
  };
  const usages: FrameworkUsage = {
    frameworkId: 9,
    code: history.code,
    version: 2,
    rounds: [],
    decisions: [
      {
        decisionId: 31,
        roundId: 5,
        teamId: 7,
        teamProjectCode: 'FA26SE121',
        frameworkVersion: 2,
        publishedAt: '2026-11-20T03:00:00Z',
      },
    ],
    decisionsNotAvailableYet: false,
  };
  const seed = (c: QueryClient) => {
    c.setQueryData(['fwk', 'framework', 9], { ...framework, id: 9, version: 2 });
    c.setQueryData(['fwk', 'history', history.code], history);
    c.setQueryData(['fwk', 'diff', 9, 4], diff);
    c.setQueryData(['fwk', 'usages', 9], usages);
  };

  it('giảng viên xem chuỗi phiên bản, so sánh, và quyết định đã công bố', () => {
    renderAt('/frameworks/9/history', seed, ['Lecturer']);
    expect(screen.getByRole('heading', { level: 1 })).toHaveTextContent(
      'Lịch sử tiêu chí · SE-COMMITTEE-1.1',
    );
    expect(screen.getByText('đang xem')).toBeInTheDocument();
    expect(screen.getByText('Ngưỡng')).toBeInTheDocument();
    expect(screen.getByText('Nguồn Industry · Khoá đo')).toBeInTheDocument();
    expect(screen.getByText('FA26SE121')).toBeInTheDocument();
    expect(screen.queryByText(/Chưa có quyết định nào/)).not.toBeInTheDocument();
    // Giảng viên không có lối sang màn soạn của PM.
    expect(screen.queryByRole('link', { name: /màn soạn/ })).not.toBeInTheDocument();
  });
});

describe('SCR-18 · dưới 640px', () => {
  it('bảng nhận định thành danh sách hai tầng, vẫn mở được form', () => {
    renderAt(
      '/pm/frameworks/4?claim=C4',
      (c) => {
        c.setQueryData(['fwk', 'framework', 4], framework);
        c.setQueryData(['fwk', 'claims', 4], framework.claims);
        c.setQueryData(['fwk', 'preflight', 4], preflight);
      },
      ['ProgramManager'],
    );
    expect(screen.queryByRole('table')).not.toBeInTheDocument();
    expect(screen.getByText('chưa có nguồn')).toBeInTheDocument();
    expect(screen.getByRole('heading', { name: 'Định nghĩa của C4' })).toBeInTheDocument();
    expect(screen.getByLabelText('Ngưỡng')).toBeInTheDocument();
  });
});
