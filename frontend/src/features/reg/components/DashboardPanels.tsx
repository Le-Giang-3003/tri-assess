import { Link } from 'react-router';

import { Missing, Note, Row, StatusTag } from '@/components/common/DataList';
import { Loaded, Skeleton } from '@/components/common/Page';
import { PanelLink } from '@/components/common/PanelLink';
import { ROUTES } from '@/constants/routes';
import { useTeam } from '@/features/acd/api/acd-api';
import { useMe } from '@/features/auth/api/auth-api';
import { formatCount, formatShortDateTime } from '@/lib/format';
import { cn } from '@/lib/utils';

import { useMyTeam, useRegistrationVersions, useTraceability, useUseCases } from '../api/reg-api';
import { VERSION_STATUS_LABEL } from '../labels';
import type { RegistrationVersion } from '../types';
import { TeamTraceabilityLine } from './TeamTraceabilityLine';

// Panel REG của dashboard Giảng viên và Sinh viên (SCR-03). Nhóm lấy từ `assignments` của
// `/auth/me` — cùng nguồn backend dùng để chặn (NFR-05), nên thứ thấy ở đây là thứ mở được.

/** Bản mới nhất và bản baseline của một nhóm. Bản `Draft` đã từng gửi là bản BỊ TRẢ LẠI (docs/api/reg.md). */
function versionState(list: RegistrationVersion[]) {
  const sorted = [...list].sort((a, b) => b.sequence - a.sequence);
  const latest = sorted[0];
  const baseline = sorted.find((v) => v.status === 'Baseline');
  const returned = !!latest && latest.status === 'Draft' && latest.submittedAt !== null;
  return { latest, baseline, returned };
}

/** Nhóm GVHD đang hướng dẫn ở kỳ mới nhất — kỳ cũ xem ở màn Nhóm hướng dẫn. */
function useCurrentSupervisedTeams() {
  const me = useMe();
  const all = me.data?.assignments.supervisedTeams ?? [];
  const term = Math.max(0, ...all.map((t) => t.termId));
  const teams = all
    .filter((t) => t.termId === term)
    .sort((a, b) => a.projectCode.localeCompare(b.projectCode));
  return { me, teams };
}

function NoSupervisedTeam() {
  return (
    <Note>Bạn chưa được phân công hướng dẫn nhóm nào. Program Manager phân công ở màn Nhóm.</Note>
  );
}

// ---- Giảng viên ----

interface Todo {
  key: string;
  text: string;
  to: string;
}

/** Việc GVHD còn nợ một nhóm: duyệt phiếu, xác nhận use case, chốt demo workflow. */
function TeamTodos({ teamId, code }: { teamId: number; code: string }) {
  const versions = useRegistrationVersions(teamId);
  const useCases = useUseCases(teamId, false);
  const matrix = useTraceability(teamId);

  if (versions.isPending || useCases.isPending || matrix.isPending) {
    return (
      <li className="py-2.5">
        <Skeleton rows={1} />
      </li>
    );
  }

  const todos: Todo[] = [];
  for (const v of versions.data ?? []) {
    if (v.status === 'Submitted') {
      todos.push({
        key: `v${v.id}`,
        text: `Duyệt phiếu v${v.versionLabel}`,
        to: ROUTES.supRegistration(teamId),
      });
    }
  }
  // Nhóm đổi trạng thái use case là xác nhận cũ bị xoá — GVHD phải xác nhận lại.
  const unconfirmed = (useCases.data ?? []).filter(
    (u) => u.teamStatus !== 'NotStarted' && u.supervisorConfirmedAt === null,
  ).length;
  if (unconfirmed > 0) {
    todos.push({
      key: 'uc',
      text: `Xác nhận ${formatCount(unconfirmed)} use case`,
      to: ROUTES.supDeclarations(teamId),
    });
  }
  const s = matrix.data?.summary;
  if (s && s.workflowCount > s.frozenWorkflowCount) {
    todos.push({
      key: 'wf',
      text: `Chốt ${formatCount(s.workflowCount - s.frozenWorkflowCount)} demo workflow`,
      to: ROUTES.supDeclarations(teamId),
    });
  }
  return todos.map((t) => (
    <li key={t.key} className="grid grid-cols-[6rem_minmax(0,1fr)] gap-x-3 py-2.5 text-sm">
      <span className="figures font-semibold">{code}</span>
      <Link to={t.to} className="underline-offset-2 hover:underline">
        {t.text}
      </Link>
    </li>
  ));
}

/** FR-REG-04, 07, 09 · Việc chờ GVHD ở các nhóm của kỳ mới nhất. */
export function SupervisorTodoPanel() {
  const { me, teams } = useCurrentSupervisedTeams();
  if (me.isPending) return <Skeleton rows={4} />;
  if (teams.length === 0) return <NoSupervisedTeam />;
  return (
    <div className="space-y-3">
      {/* Nhóm không còn việc thì không có dòng; cả danh sách rỗng thì hiện câu bên dưới. */}
      <ul className="divide-border border-border peer divide-y border-y empty:hidden">
        {teams.map((t) => (
          <TeamTodos key={t.teamId} teamId={t.teamId} code={t.projectCode} />
        ))}
      </ul>
      <p className="text-muted-foreground hidden text-sm peer-empty:block">
        Không còn việc nào chờ bạn: không có phiếu chờ duyệt, use case chờ xác nhận hay workflow
        chưa chốt.
      </p>
    </div>
  );
}

function RegistrationLine({ teamId }: { teamId: number }) {
  const versions = useRegistrationVersions(teamId);
  if (versions.isPending) return <span className="text-muted-foreground text-xs">Đang tải…</span>;
  if (!versions.data)
    return <span className="text-muted-foreground text-xs">Không đọc được phiếu</span>;
  // Baseline đã có ở dòng truy vết bên dưới — không nhắc lại ở đây.
  const { latest, returned } = versionState(versions.data);
  if (!latest) {
    return (
      <span className="text-xs">
        <Missing>Chưa có phiếu nào — GVHD nạp bản 1.0 từ phiếu nhóm đã nộp</Missing>
      </span>
    );
  }
  return (
    <span className="flex flex-wrap items-center gap-x-2 gap-y-1 text-xs">
      <span className="figures">Phiếu v{latest.versionLabel}</span>
      {latest.status === 'Submitted' ? (
        <StatusTag tone="strong">Chờ bạn duyệt</StatusTag>
      ) : (
        <StatusTag>{returned ? 'Đã trả lại' : VERSION_STATUS_LABEL[latest.status]}</StatusTag>
      )}
    </span>
  );
}

/** FR-REG-01…10 · Các nhóm GVHD hướng dẫn ở kỳ mới nhất: phiếu và độ phủ truy vết. */
export function SupervisedTeamsPanel() {
  const { me, teams } = useCurrentSupervisedTeams();
  if (me.isPending) return <Skeleton rows={4} />;
  if (teams.length === 0) return <NoSupervisedTeam />;
  return (
    <div className="space-y-4">
      <ul className="divide-border border-border divide-y border-y">
        {teams.map((t) => (
          <li key={t.teamId} className="space-y-1.5 py-3">
            <p className="flex flex-wrap items-center gap-2 text-sm">
              <Link
                to={ROUTES.supRegistration(t.teamId)}
                className="figures font-semibold underline-offset-2 hover:underline"
              >
                {t.projectCode}
              </Link>
              <StatusTag>{t.isPrimary ? 'GVHD chính' : 'GVHD phụ'}</StatusTag>
            </p>
            <RegistrationLine teamId={t.teamId} />
            <p>
              <TeamTraceabilityLine teamId={t.teamId} />
            </p>
          </li>
        ))}
      </ul>
      <PanelLink to={ROUTES.supTeams}>Mở Nhóm hướng dẫn</PanelLink>
    </div>
  );
}

// ---- Sinh viên ----

function NoTeam() {
  return (
    <Note>Bạn chưa thuộc nhóm nào. Program Manager xếp nhóm khi import danh sách của kỳ.</Note>
  );
}

function TeamCard({ teamId, email }: { teamId: number; email: string | undefined }) {
  const team = useTeam(teamId);
  return (
    <Loaded query={team} rows={5}>
      {(t) => (
        <div className="space-y-4">
          <div>
            <p className="text-sm">
              <span className="figures font-semibold">{t.projectCode}</span> · {t.nameEn}
            </p>
            {t.nameVi && <p className="text-muted-foreground text-sm">{t.nameVi}</p>}
          </div>
          <dl className="border-border border-t">
            <Row label="Thành viên">
              <ul className="space-y-0.5">
                {t.members.map((m) => (
                  <li key={m.studentId} className="flex flex-wrap items-center gap-x-2">
                    <span className={cn(m.email === email && 'font-medium')}>{m.fullName}</span>
                    <span className="figures text-muted-foreground text-xs">{m.studentCode}</span>
                    {m.isLeader && <StatusTag>Leader</StatusTag>}
                    {m.email === email && (
                      <span className="text-muted-foreground text-xs">bạn</span>
                    )}
                  </li>
                ))}
              </ul>
            </Row>
            <Row label="GVHD">
              {t.supervisors.length ? (
                <ul className="space-y-0.5">
                  {t.supervisors.map((s) => (
                    <li key={s.lecturerId}>
                      {s.fullName}
                      {s.isPrimary && (
                        <span className="text-muted-foreground text-xs"> · chính</span>
                      )}
                    </li>
                  ))}
                </ul>
              ) : (
                <Missing>Chưa có GVHD</Missing>
              )}
            </Row>
          </dl>
        </div>
      )}
    </Loaded>
  );
}

/** FR-ACD-03, 05 · Nhóm của sinh viên: đề tài, thành viên, GVHD. */
export function MyTeamPanel() {
  const { me, team } = useMyTeam();
  if (me.isPending) return <Skeleton rows={5} />;
  if (!team) return <NoTeam />;
  return (
    <div className="space-y-4">
      <TeamCard teamId={team.teamId} email={me.data?.user.email} />
      <PanelLink to={ROUTES.teamDeclarations}>Mở Use case & demo</PanelLink>
    </div>
  );
}

/** Bước tiếp theo của phiếu, nói theo vai của người xem trong nhóm. */
function nextStep(v: RegistrationVersion, returned: boolean, isLeader: boolean): string {
  if (returned) {
    return isLeader
      ? 'GVHD đã trả lại bản này. Sửa theo nhận xét rồi gửi lại.'
      : 'GVHD đã trả lại bản này; leader sửa và gửi lại.';
  }
  switch (v.status) {
    case 'Draft':
      return isLeader ? 'Bản nháp — hoàn thiện rồi gửi GVHD duyệt.' : 'Leader đang soạn bản này.';
    case 'Submitted':
      return 'Đang chờ GVHD duyệt.';
    case 'Approved':
      return 'GVHD đã duyệt. Bản baseline do GVHD chốt trước hạn của kỳ.';
    case 'Baseline':
      return 'Đây là baseline — mọi đánh giá đối chiếu với bản này.';
  }
}

function RegistrationOfTeam({ teamId, isLeader }: { teamId: number; isLeader: boolean }) {
  const versions = useRegistrationVersions(teamId);
  return (
    <Loaded query={versions} rows={4}>
      {(list) => {
        const { latest, baseline, returned } = versionState(list);
        if (!latest) {
          return (
            <Note>
              Nhóm chưa có phiếu nào. Bản 1.0 do GVHD hoặc Program Manager nạp từ phiếu đã nộp.
            </Note>
          );
        }
        return (
          <div className="space-y-4">
            <dl className="border-border border-t">
              <Row label="Bản mới nhất">
                <span className="flex flex-wrap items-center gap-2">
                  <span className="figures">v{latest.versionLabel}</span>
                  <StatusTag tone={returned ? 'alert' : 'neutral'}>
                    {returned ? 'Bị trả lại' : VERSION_STATUS_LABEL[latest.status]}
                  </StatusTag>
                </span>
              </Row>
              <Row label="Baseline">
                {baseline?.baselineAt ? (
                  <span className="figures">
                    v{baseline.versionLabel} · {formatShortDateTime(baseline.baselineAt)}
                  </span>
                ) : (
                  <Missing>Chưa có</Missing>
                )}
              </Row>
              {returned && latest.returnComment && (
                <Row label="Nhận xét của GVHD">{latest.returnComment}</Row>
              )}
            </dl>
            <p className="text-sm">{nextStep(latest, returned, isLeader)}</p>
          </div>
        );
      }}
    </Loaded>
  );
}

/** FR-REG-01…05 · Phiếu đăng ký của nhóm: bản mới nhất, baseline, việc tiếp theo. */
export function MyRegistrationPanel() {
  const { me, team } = useMyTeam();
  if (me.isPending) return <Skeleton rows={4} />;
  if (!team) return <NoTeam />;
  return (
    <div className="space-y-4">
      <RegistrationOfTeam teamId={team.teamId} isLeader={team.isLeader} />
      <PanelLink to={ROUTES.teamRegistration}>Mở Phiếu đăng ký</PanelLink>
    </div>
  );
}

function TraceabilityOfTeam({ teamId }: { teamId: number }) {
  const matrix = useTraceability(teamId);
  return (
    <Loaded query={matrix} rows={5}>
      {(m) => {
        const s = m.summary;
        const rows: Array<[string, number, number?]> = [
          ['Tính năng trong phạm vi', s.inScopeFeatureCount],
          ['Chưa có use case', s.featuresWithoutUseCase],
          ['Chưa có use case hoàn thành', s.featuresWithoutCompletedUseCase],
          ['Use case hoàn thành', s.completedUseCaseCount, s.useCaseCount],
          ['Khai xong, chưa chứng minh', s.claimedButNotVerifiedCount],
          ['Demo workflow đã chốt', s.frozenWorkflowCount, s.workflowCount],
        ];
        return (
          <table className="w-full text-sm">
            <caption className="sr-only">Độ phủ truy vết của nhóm</caption>
            <tbody>
              {rows.map(([label, value, of]) => (
                <tr key={label} className="border-border border-b">
                  <th scope="row" className="text-muted-foreground py-2 pr-3 text-left font-normal">
                    {label}
                  </th>
                  <td className="figures py-2 text-right">
                    {formatCount(value)}
                    {of !== undefined && (
                      <span className="text-muted-foreground"> / {formatCount(of)}</span>
                    )}
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        );
      }}
    </Loaded>
  );
}

/** FR-REG-10 · Độ phủ truy vết: tính năng → use case → workflow. */
export function MyTraceabilityPanel() {
  const { me, team } = useMyTeam();
  if (me.isPending) return <Skeleton rows={5} />;
  if (!team) return <NoTeam />;
  return (
    <div className="space-y-4">
      <TraceabilityOfTeam teamId={team.teamId} />
      <PanelLink to={ROUTES.teamTraceability}>Mở Ma trận truy vết</PanelLink>
    </div>
  );
}
