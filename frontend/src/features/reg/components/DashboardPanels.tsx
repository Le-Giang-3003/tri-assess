import type { ReactNode } from 'react';
import { Link } from 'react-router';

import { Missing, Note, Row, StatusTag } from '@/components/common/DataList';
import { Loaded, Skeleton } from '@/components/common/Page';
import { PanelLink } from '@/components/common/PanelLink';
import { PillarLabel } from '@/components/common/PillarLabel';
import { ProblemNotice, RetryButton } from '@/components/common/ProblemNotice';
import { ROUTES } from '@/constants/routes';
import { useTeam, useTerms } from '@/features/acd/api/acd-api';
import { useMe } from '@/features/auth/api/auth-api';
import { useDashboardClock } from '@/hooks/useDashboardClock';
import { formatCount, formatDateTime } from '@/lib/format';
import { cn } from '@/lib/utils';
import type { Me } from '@/types/auth';

import { pickMyTeam, useRegistrationVersions, useTraceability, useUseCases } from '../api/reg-api';
import { VERSION_STATUS_LABEL } from '../labels';
import type { RegistrationVersion, TraceabilitySummary } from '../types';
import { TeamTraceabilityLine } from './TeamTraceabilityLine';

// Panel REG của dashboard Giảng viên và Sinh viên (SCR-03). Nhóm lấy từ `assignments` của
// `/auth/me` — cùng nguồn backend dùng để chặn (NFR-05), nên thứ thấy ở đây là thứ mở được.
//
// Mọi query đi qua `Loaded` hoặc tự hiện lỗi kèm "Thử lại": một panel việc mà nuốt lỗi thì nói
// "không còn việc nào" đúng lúc nó không biết gì — đó là câu sai tệ nhất nó có thể nói.

/** Bản mới nhất và bản baseline của một nhóm. Bản `Draft` đã từng gửi là bản BỊ TRẢ LẠI (docs/api/reg.md). */
function versionState(list: RegistrationVersion[]) {
  const sorted = [...list].sort((a, b) => b.sequence - a.sequence);
  const latest = sorted[0];
  const baseline = sorted.find((v) => v.status === 'Baseline');
  const returned = !!latest && latest.status === 'Draft' && latest.submittedAt !== null;
  return { latest, baseline, returned };
}

type SupervisedTeam = Me['assignments']['supervisedTeams'][number];

/**
 * Nhóm GVHD đang hướng dẫn ở kỳ hiện tại — cùng luật với các màn PM: kỳ đang diễn ra nếu GVHD có
 * nhóm ở đó, không thì kỳ mới nhất. Kỳ cũ xem ở màn Nhóm hướng dẫn.
 */
function currentSupervisedTeams(me: Me, activeTermId: number | undefined): SupervisedTeam[] {
  const all = me.assignments.supervisedTeams;
  const term = all.some((t) => t.termId === activeTermId)
    ? activeTermId
    : Math.max(0, ...all.map((t) => t.termId));
  return all
    .filter((t) => t.termId === term)
    .sort((a, b) => a.projectCode.localeCompare(b.projectCode));
}

/** `/auth/me` qua `Loaded`, rồi nhóm hướng dẫn của kỳ mới nhất — hoặc câu "chưa được phân công". */
function WithSupervisedTeams({ children }: { children: (teams: SupervisedTeam[]) => ReactNode }) {
  const me = useMe();
  // Danh sách kỳ chỉ để chọn "kỳ hiện tại"; lỗi thì rơi về kỳ mới nhất, không chặn panel.
  const terms = useTerms();
  const activeTermId = terms.data?.find((t) => t.status === 'Active')?.id;
  return (
    <Loaded query={me} rows={4}>
      {(m) => {
        const teams = currentSupervisedTeams(m, activeTermId);
        return teams.length ? (
          children(teams)
        ) : (
          <Note>
            Bạn chưa được phân công hướng dẫn nhóm nào. Program Manager phân công ở màn Nhóm.
          </Note>
        );
      }}
    </Loaded>
  );
}

// ---- Giảng viên ----

interface Todo {
  key: string;
  text: string;
  to: string;
}

/** Việc GVHD còn nợ một nhóm: nạp phiếu gốc, duyệt phiếu, xác nhận use case, chốt demo workflow. */
function teamTodos(
  teamId: number,
  versions: RegistrationVersion[],
  unconfirmedUseCases: number,
  s: TraceabilitySummary,
): Todo[] {
  const todos: Todo[] = [];
  if (versions.length === 0) {
    todos.push({ key: 'v1', text: 'Nạp phiếu v1.0', to: ROUTES.supRegistration(teamId) });
  }
  for (const v of versions) {
    if (v.status === 'Submitted') {
      todos.push({
        key: `v${v.id}`,
        text: `Duyệt phiếu v${v.versionLabel}`,
        to: ROUTES.supRegistration(teamId),
      });
    }
  }
  if (unconfirmedUseCases > 0) {
    todos.push({
      key: 'uc',
      text: `Xác nhận ${formatCount(unconfirmedUseCases)} use case`,
      to: ROUTES.supDeclarations(teamId),
    });
  }
  if (s.workflowCount > s.frozenWorkflowCount) {
    todos.push({
      key: 'wf',
      text: `Chốt ${formatCount(s.workflowCount - s.frozenWorkflowCount)} demo workflow`,
      to: ROUTES.supDeclarations(teamId),
    });
  }
  return todos;
}

/** Việc chờ GVHD ở một nhóm, ngay dưới trạng thái của nhóm đó. Nhóm không còn việc thì không có gì. */
function TeamTodoList({ teamId, code }: { teamId: number; code: string }) {
  const versions = useRegistrationVersions(teamId);
  const useCases = useUseCases(teamId, false);
  const matrix = useTraceability(teamId);
  const queries = [versions, useCases, matrix];

  const failed = queries.find((q) => q.error)?.error;
  if (failed) {
    return (
      <ProblemNotice
        error={failed}
        action={
          <RetryButton
            what={`việc của nhóm ${code}`}
            onRetry={() => queries.forEach((q) => void q.refetch())}
          />
        }
      />
    );
  }
  if (!versions.data || !useCases.data || !matrix.data) return <Skeleton rows={1} />;

  // Nhóm đổi trạng thái use case là xác nhận cũ bị xoá — GVHD phải xác nhận lại.
  const unconfirmed = useCases.data.filter(
    (u) => u.teamStatus !== 'NotStarted' && u.supervisorConfirmedAt === null,
  ).length;
  const todos = teamTodos(teamId, versions.data, unconfirmed, matrix.data.summary);
  if (todos.length === 0) {
    return <p className="text-muted-foreground text-sm">Không còn việc nào chờ bạn ở nhóm này.</p>;
  }
  return (
    <ul aria-label={`Việc chờ bạn ở nhóm ${code}`} className="space-y-1.5 text-sm">
      {todos.map((t) => (
        <li key={t.key}>
          <Link
            to={t.to}
            className="inline-block py-0.5 font-medium underline underline-offset-2 hover:no-underline"
          >
            {t.text}
            <span className="sr-only"> — nhóm {code}</span>
          </Link>
        </li>
      ))}
    </ul>
  );
}

function RegistrationLine({ teamId }: { teamId: number }) {
  const versions = useRegistrationVersions(teamId);
  if (versions.error) {
    return (
      <span className="text-muted-foreground text-xs">
        Không đọc được phiếu ·{' '}
        <RetryButton what="phiếu của nhóm" onRetry={() => void versions.refetch()} />
      </span>
    );
  }
  if (!versions.data) return <span className="text-muted-foreground text-xs">Đang tải…</span>;
  // Baseline đã có ở dòng truy vết bên dưới — không nhắc lại ở đây.
  const { latest, returned } = versionState(versions.data);
  if (!latest) {
    return (
      <span className="text-xs">
        <Missing>Chưa có phiếu — bạn nạp bản 1.0 từ phiếu nhóm đã nộp</Missing>
      </span>
    );
  }
  return (
    <span className="flex flex-wrap items-center gap-x-2 gap-y-1 text-xs">
      <span className="figures">Phiếu v{latest.versionLabel}</span>
      {latest.status === 'Submitted' ? (
        <StatusTag tone="warning">Chờ bạn duyệt</StatusTag>
      ) : (
        // Cùng chữ với bảng sinh viên; tông trung tính vì với GVHD đây là việc đã làm, không phải lỗi.
        <StatusTag>{returned ? 'Bị trả lại' : VERSION_STATUS_LABEL[latest.status]}</StatusTag>
      )}
    </span>
  );
}

/**
 * FR-REG-01, 04, 07, 09, 10 · Các nhóm GVHD hướng dẫn ở kỳ hiện tại: trạng thái phiếu, độ phủ truy
 * vết, rồi việc chờ bạn ở nhóm đó — một nguồn duy nhất, không tách thành hai khu nói cùng một điều.
 */
export function SupervisedTeamsPanel() {
  return (
    <WithSupervisedTeams>
      {(teams) => (
        <div className="space-y-4">
          <ul
            className="record-scroll divide-border border-border divide-y border-y"
            aria-label="Nhóm phụ trách"
            tabIndex={0}
          >
            {teams.map((t) => (
              <li key={t.teamId} className="space-y-1.5 py-3">
                <p className="flex flex-wrap items-center gap-2 text-sm">
                  <Link
                    to={ROUTES.supRegistration(t.teamId)}
                    className="figures font-semibold underline-offset-2 hover:underline"
                  >
                    {t.projectCode}
                    <span className="sr-only"> — mở phiếu đăng ký</span>
                  </Link>
                  <StatusTag>{t.isPrimary ? 'GVHD chính' : 'GVHD phụ'}</StatusTag>
                </p>
                <RegistrationLine teamId={t.teamId} />
                <p>
                  <TeamTraceabilityLine teamId={t.teamId} />
                </p>
                <div className="pt-1.5">
                  <TeamTodoList teamId={t.teamId} code={t.projectCode} />
                </div>
              </li>
            ))}
          </ul>
          <PanelLink to={ROUTES.supTeams}>Mở Nhóm hướng dẫn</PanelLink>
        </div>
      )}
    </WithSupervisedTeams>
  );
}

// ---- Sinh viên ----

type MyTeam = Me['assignments']['teams'][number];

/** `/auth/me` qua `Loaded`, rồi nhóm của kỳ mới nhất — hoặc câu "chưa thuộc nhóm nào". */
function WithMyTeam({ children }: { children: (team: MyTeam, me: Me) => ReactNode }) {
  const me = useMe();
  return (
    <Loaded query={me} rows={4}>
      {(m) => {
        const team = pickMyTeam(m.assignments.teams);
        return team ? (
          children(team, m)
        ) : (
          <Note>
            Bạn chưa thuộc nhóm nào. Program Manager xếp nhóm khi import danh sách của kỳ.
          </Note>
        );
      }}
    </Loaded>
  );
}

const DAY_MS = 86_400_000;

/** Việc của chính sinh viên này — leader và thành viên có việc khác nhau với phiếu và use case. */
function StudentTodos({ team, me }: { team: MyTeam; me: Me }) {
  const versions = useRegistrationVersions(team.teamId);
  const matrix = useTraceability(team.teamId);
  // Kỳ chỉ để lấy hạn baseline; đọc lỗi thì bỏ dòng hạn, không chặn các việc còn lại.
  const terms = useTerms();
  const now = useDashboardClock();

  const failed = versions.error ?? matrix.error;
  if (failed) {
    return (
      <ProblemNotice
        error={failed}
        action={
          <RetryButton
            what="việc của bạn"
            onRetry={() => [versions, matrix].forEach((q) => void q.refetch())}
          />
        }
      />
    );
  }
  if (!versions.data || !matrix.data || terms.isPending) return <Skeleton rows={2} />;

  const todos: Array<Todo & { why?: string }> = [];
  if (me.student && !me.student.gitHubUsername) {
    todos.push({
      key: 'github',
      text: 'Khai GitHub username',
      why: 'Chưa khai thì commit của bạn không được tính vào phân tích đóng góp của nhóm.',
      to: ROUTES.account,
    });
  }
  const { latest, baseline, returned } = versionState(versions.data);
  if (team.isLeader && latest?.status === 'Draft') {
    todos.push(
      returned
        ? {
            key: 'returned',
            text: `Sửa phiếu v${latest.versionLabel} theo nhận xét rồi gửi lại`,
            why: latest.returnComment ?? undefined,
            to: ROUTES.teamRegistration,
          }
        : {
            key: 'draft',
            text: `Hoàn thiện phiếu v${latest.versionLabel} rồi gửi GVHD`,
            to: ROUTES.teamRegistration,
          },
    );
  }
  const gap = matrix.data.summary.featuresWithoutUseCase;
  if (team.isLeader && gap > 0) {
    todos.push({
      key: 'usecases',
      text: `Gắn use case cho ${formatCount(gap)} tính năng chưa có use case nào`,
      why: 'Tính năng không có use case thì không chứng minh được ở buổi demo.',
      to: ROUTES.teamDeclarations,
    });
  }
  const deadline = terms.data?.find((t) => t.id === team.termId)?.baselineDeadline;
  if (deadline && !baseline) {
    const days = Math.ceil((Date.parse(deadline) - now) / DAY_MS);
    todos.push({
      key: 'deadline',
      text:
        days >= 0
          ? `Hạn chốt baseline ${formatDateTime(deadline)} — còn ${formatCount(days)} ngày`
          : `Đã quá hạn chốt baseline (${formatDateTime(deadline)})`,
      why: team.isLeader
        ? 'Hoàn thiện phiếu để GVHD chốt baseline trước hạn — mọi đánh giá sau đó đối chiếu với bản này.'
        : 'Leader hoàn thiện phiếu để GVHD chốt baseline trước hạn.',
      to: ROUTES.teamRegistration,
    });
  }
  if (todos.length === 0) {
    return <p className="text-muted-foreground text-sm">Bạn không có việc nào cần làm lúc này.</p>;
  }
  return (
    <ul
      className="record-scroll divide-border border-border divide-y border-y"
      aria-label="Việc chờ xử lý"
      tabIndex={0}
    >
      {todos.map((t) => (
        <li key={t.key} className="space-y-0.5 py-2.5 text-sm">
          <Link to={t.to} className="font-medium underline underline-offset-2 hover:no-underline">
            {t.text}
          </Link>
          {t.why && <p className="text-muted-foreground max-w-[60ch] text-xs">{t.why}</p>}
        </li>
      ))}
    </ul>
  );
}

/** FR-USR-04, FR-REG-02, 03, 05, 06 · Việc của bạn: GitHub username, phiếu, use case còn thiếu, hạn baseline. */
export function StudentTodoPanel() {
  return <WithMyTeam>{(team, me) => <StudentTodos team={team} me={me} />}</WithMyTeam>;
}

function TeamCard({ teamId, email }: { teamId: number; email: string }) {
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
  return (
    <WithMyTeam>{(team, me) => <TeamCard teamId={team.teamId} email={me.user.email} />}</WithMyTeam>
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
                  <StatusTag tone={returned ? 'alert' : latest.status === 'Baseline' ? 'success' : 'info'}>
                    {returned ? 'Bị trả lại' : VERSION_STATUS_LABEL[latest.status]}
                  </StatusTag>
                </span>
              </Row>
              <Row label="Baseline">
                {baseline?.baselineAt ? (
                  <span className="figures">
                    v{baseline.versionLabel} · {formatDateTime(baseline.baselineAt)}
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
  return (
    <WithMyTeam>
      {(team) => (
        <div className="space-y-4">
          <RegistrationOfTeam teamId={team.teamId} isLeader={team.isLeader} />
          <PanelLink to={ROUTES.teamRegistration}>Mở Phiếu đăng ký</PanelLink>
        </div>
      )}
    </WithMyTeam>
  );
}

/** Câu tiếp theo của bảng truy vết — chỗ hổng lớn nhất trước. */
function traceabilityNext(s: TraceabilitySummary): string {
  if (s.inScopeFeatureCount === 0) return 'Phiếu chưa có tính năng nào trong phạm vi.';
  if (s.featuresWithoutUseCase > 0) {
    return `Gắn use case cho ${formatCount(s.featuresWithoutUseCase)} tính năng chưa có use case nào.`;
  }
  if (s.featuresWithoutCompletedUseCase > 0) {
    return `${formatCount(s.featuresWithoutCompletedUseCase)} tính năng chưa có use case nào hoàn thành.`;
  }
  if (s.workflowCount > s.frozenWorkflowCount) return 'Chờ GVHD chốt danh sách demo workflow.';
  return 'Mọi tính năng trong phạm vi đã có use case hoàn thành.';
}

function TraceabilityOfTeam({ teamId }: { teamId: number }) {
  const matrix = useTraceability(teamId);
  return (
    <Loaded query={matrix} rows={4}>
      {({ summary: s }) => (
        <div className="space-y-4">
          {/* Ba tầng của ma trận, mỗi tầng một dòng: con số chính bên trái, chỗ hổng bên dưới. */}
          <dl className="border-border border-t">
            <Row label="Tính năng trong phạm vi">
              <span className="figures font-medium">{formatCount(s.inScopeFeatureCount)}</span>
              <span className="text-muted-foreground block text-xs">
                <span className="figures">{formatCount(s.featuresWithoutUseCase)}</span> chưa có use
                case nào ·{' '}
                <span className="figures">{formatCount(s.featuresWithoutCompletedUseCase)}</span>{' '}
                chưa có use case hoàn thành
              </span>
            </Row>
            <Row label="Use case">
              <span className="figures font-medium">{formatCount(s.useCaseCount)}</span>
              {/* Hai trụ đặt cạnh nhau, không gộp: "hoàn thành" là kết luận của server khi demo
                  đạt (External), còn nhóm tự khai xong mà chưa demo là lời của trụ Internal. */}
              <span className="mt-2 grid grid-cols-2 gap-x-4">
                <span>
                  <PillarLabel pillar="Internal" note="nhóm khai xong, chưa demo" />
                  <span className="figures mt-1 block">
                    {formatCount(s.claimedButNotVerifiedCount)}
                  </span>
                </span>
                <span>
                  <PillarLabel pillar="External" note="demo đạt — hoàn thành" />
                  <span className="figures mt-1 block">{formatCount(s.completedUseCaseCount)}</span>
                </span>
              </span>
            </Row>
            <Row label="Demo workflow">
              <span className="figures font-medium">{formatCount(s.workflowCount)}</span>
              <span className="text-muted-foreground block text-xs">
                <span className="figures">
                  {formatCount(s.frozenWorkflowCount)}/{formatCount(s.workflowCount)}
                </span>{' '}
                đã chốt
              </span>
            </Row>
          </dl>
          <p className="text-sm">{traceabilityNext(s)}</p>
        </div>
      )}
    </Loaded>
  );
}

/** FR-REG-10 · Độ phủ truy vết: tính năng → use case → workflow. */
export function MyTraceabilityPanel() {
  return (
    <WithMyTeam>
      {(team) => (
        <div className="space-y-4">
          <TraceabilityOfTeam teamId={team.teamId} />
          <PanelLink to={ROUTES.teamTraceability}>Mở Ma trận truy vết</PanelLink>
        </div>
      )}
    </WithMyTeam>
  );
}
