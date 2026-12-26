import { render, screen } from '@testing-library/react';
import { MemoryRouter, Route, Routes } from 'react-router';
import { beforeEach, expect, it, vi } from 'vitest';

import { SupervisorTeamPage } from './TeamScreenPage';

const access = vi.hoisted(() => ({
  ready: true,
  isPm: false,
  isSupervisor: false,
  isReviewer: false,
}));

vi.mock('../api/reg-api', () => ({ useTeamAccess: () => access, useMyTeam: vi.fn() }));
vi.mock('@/features/acd/api/acd-api', () => ({ useTeam: () => ({ data: { projectCode: 'P1' } }) }));
vi.mock('@/features/obs/components/InternalScreen', () => ({
  InternalScreen: () => <p>màn Internal</p>,
}));
vi.mock('@/features/evd/components/TeamEvidenceScreen', () => ({
  TeamEvidenceScreen: () => <p>màn Minh chứng</p>,
}));
vi.mock('../components/RegistrationScreen', () => ({
  RegistrationScreen: () => <p>màn Phiếu</p>,
}));

beforeEach(() => Object.assign(access, { isPm: false, isSupervisor: false }));

const VIEWERS = [
  { name: 'PM', isPm: true, isSupervisor: false, sees: false },
  { name: 'GVHD', isPm: false, isSupervisor: true, sees: true },
  { name: 'PM kiêm GVHD của nhóm', isPm: true, isSupervisor: true, sees: true },
];
const SCREENS = [
  { path: 'internal', tab: 'Đánh giá Internal', content: 'màn Internal' },
  { path: 'evidence', tab: 'Minh chứng', content: 'màn Minh chứng' },
] as const;

it.each(SCREENS.flatMap((s) => VIEWERS.map((v) => ({ ...s, ...v }))))(
  '$name mở $tab → $sees',
  ({ path, tab, content, isPm, isSupervisor, sees }) => {
    Object.assign(access, { isPm, isSupervisor });

    render(
      <MemoryRouter initialEntries={[`/sup/teams/1/${path}`]}>
        <Routes>
          <Route
            path={`/sup/teams/:teamId/${path}`}
            element={<SupervisorTeamPage screen={path} />}
          />
          <Route
            path="/sup/teams/:teamId/registration"
            element={<SupervisorTeamPage screen="registration" />}
          />
        </Routes>
      </MemoryRouter>,
    );

    expect(screen.queryAllByRole('link', { name: tab })).toHaveLength(sees ? 1 : 0);
    expect(screen.getByText(sees ? content : 'màn Phiếu')).toBeInTheDocument();
    expect(screen.getByRole('link', { name: 'Phân tích' })).toBeInTheDocument();
  },
);
