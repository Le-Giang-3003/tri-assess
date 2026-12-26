import type { ReactNode } from 'react';
import { Navigate, useParams } from 'react-router';

import { Loaded, Page } from '@/components/common/Page';
import { ROUTES } from '@/constants/routes';
import { useTeam } from '@/features/acd/api/acd-api';
import { AnalyticsScreen } from '@/features/anl/components/AnalyticsScreen';
import { TeamEvidenceScreen } from '@/features/evd/components/TeamEvidenceScreen';
import { InternalScreen } from '@/features/obs/components/InternalScreen';

import { useMyTeam, useTeamAccess } from '../api/reg-api';
import { DeclarationsScreen } from '../components/DeclarationsScreen';
import { RegistrationScreen } from '../components/RegistrationScreen';
import { TeamTabs } from '../components/TeamTabs';
import { TraceabilityScreen } from '../components/TraceabilityScreen';
import { TEAM_SCREEN_TITLE, type TeamScreen } from '../labels';

const DESCRIPTION: Record<TeamScreen, string> = {
  registration:
    'Phạm vi đã đăng ký qua từng phiên bản phiếu. Baseline là bản cuối — mọi đánh giá đối chiếu với nó.',
  declarations: 'Nhóm khai, GVHD xác nhận, hội đồng demo kiểm — ba nguồn đặt cạnh nhau, không gộp.',
  traceability:
    'Mỗi tính năng của phiếu được chứng minh bằng use case nào, và use case đó được demo bằng workflow nào.',
  evidence:
    'Tài liệu nhóm nộp cho từng mốc, kể cả bản nháp. Chỉ đọc — nhóm trưởng tải lên và chốt; hệ thống niêm phong tại hạn nộp.',
  internal:
    'Trụ Internal của GVHD: nhận định ghi tay, điểm OGA và điều kiện cá nhân. Đóng lại khi bộ minh chứng niêm phong.',
  analytics:
    'Đóng góp thực tế theo commit GitHub, đặt cạnh tỉ lệ nhóm đã khai. Số liệu là dấu hiệu để hỏi, không phải điểm.',
};

function Screen({ screen, teamId }: { screen: TeamScreen; teamId: number }) {
  if (screen === 'registration') return <RegistrationScreen teamId={teamId} />;
  if (screen === 'declarations') return <DeclarationsScreen teamId={teamId} />;
  if (screen === 'evidence') return <TeamEvidenceScreen teamId={teamId} />;
  if (screen === 'internal') return <InternalScreen teamId={teamId} />;
  if (screen === 'analytics') return <AnalyticsScreen teamId={teamId} />;
  return <TraceabilityScreen teamId={teamId} />;
}

function Frame({
  screen,
  code,
  back,
  tabs,
  children,
}: {
  screen: TeamScreen;
  code?: string;
  back?: { to: string; label: string };
  tabs: Partial<Record<TeamScreen, string>>;
  children: ReactNode;
}) {
  return (
    <Page
      className="reg-workspace"
      title={code ? `${TEAM_SCREEN_TITLE[screen]} · ${code}` : TEAM_SCREEN_TITLE[screen]}
      back={back}
    >
      <TeamTabs paths={tabs} hint={DESCRIPTION[screen]} />
      {children}
    </Page>
  );
}

/** Màn GVHD không cấp cho PM: SCR-53 (minh chứng) và SCR-35 (Internal, OGA). PM không gắn với nhóm nào. */
const SUPERVISOR_ONLY: TeamScreen[] = ['evidence', 'internal'];

/** SCR-33, SCR-34, SCR-53 (👁), SCR-55 (👁) và SCR-35, SCR-36 của GVHD — `/sup/teams/:teamId/*`. PM mở cùng đường này từ màn Nhóm. */
export function SupervisorTeamPage({ screen }: { screen: TeamScreen }) {
  const teamId = Number(useParams().teamId);
  const team = useTeam(teamId);
  const access = useTeamAccess(teamId);
  const back =
    access.isPm && !access.isSupervisor
      ? { to: ROUTES.pmTeam(teamId), label: 'Chi tiết nhóm' }
      : { to: ROUTES.supTeams, label: 'Nhóm hướng dẫn' };
  const allTabs: Partial<Record<TeamScreen, string>> = {
    registration: ROUTES.supRegistration(teamId),
    declarations: ROUTES.supDeclarations(teamId),
    traceability: ROUTES.supTraceability(teamId),
    ...(access.isSupervisor && {
      evidence: ROUTES.supEvidence(teamId),
      internal: ROUTES.supInternal(teamId),
    }),
    analytics: ROUTES.supAnalytics(teamId),
  };
  // Lớp 2 của NFR-05 ở phía giao diện: router chỉ biết account role. GVHD và PM thấy khu này; phản
  // biện chỉ có demo workflow (FR-REG-09); chủ tịch/thư ký/người khác không có việc ở đây —
  // backend vẫn chặn từng endpoint, đây là để họ không rơi vào khung GVHD.
  const full = access.isSupervisor || access.isPm;
  if (access.ready && !full) {
    if (!access.isReviewer) return <Navigate to={ROUTES.cncSessions} replace />;
    if (screen !== 'declarations') return <Navigate to={ROUTES.supDeclarations(teamId)} replace />;
  }
  if (access.ready && SUPERVISOR_ONLY.includes(screen) && !access.isSupervisor)
    return <Navigate to={ROUTES.supRegistration(teamId)} replace />;
  const tabs = full ? allTabs : { declarations: allTabs.declarations };
  return (
    <Frame screen={screen} code={team.data?.projectCode} back={back} tabs={tabs}>
      <Loaded query={team} rows={6}>
        {() => <Screen key={teamId} screen={screen} teamId={teamId} />}
      </Loaded>
    </Frame>
  );
}

const MY_TABS = {
  registration: ROUTES.teamRegistration,
  declarations: ROUTES.teamDeclarations,
  traceability: ROUTES.teamTraceability,
  analytics: ROUTES.teamAnalytics,
};

/** SCR-50, SCR-51, SCR-55, SCR-56 của sinh viên — nhóm lấy từ `/auth/me`. */
export function MyTeamPage({ screen }: { screen: TeamScreen }) {
  const { me, team } = useMyTeam();
  return (
    <Frame screen={screen} code={team?.projectCode} tabs={MY_TABS}>
      <Loaded query={me} rows={6}>
        {() =>
          team ? (
            <Screen key={team.teamId} screen={screen} teamId={team.teamId} />
          ) : (
            <p className="text-muted-foreground border-border border-t py-6 text-sm">
              Bạn chưa thuộc nhóm nào. Program Manager xếp nhóm khi import danh sách của kỳ.
            </p>
          )
        }
      </Loaded>
    </Frame>
  );
}
