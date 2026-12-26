// Panel ANL của dashboard Program Manager, Giảng viên và Sinh viên (SCR-03).
//
// Không có endpoint tổng hợp "cảnh báo của mọi nhóm": ngưỡng của FR-ANL-04 tra từ khung của chính
// mốc, nên phép tính là theo (nhóm, mốc). Vì vậy mỗi nhóm là một component con tự hỏi phần của
// mình, và panel LUÔN in một dòng cho mỗi nhóm — kể cả nhóm không có cảnh báo. Lọc bớt ở phía
// client sẽ biến một query lỗi thành câu "nhóm này ổn", đúng thứ panel cảnh báo không được nói.

import { Link } from 'react-router';

import { Note, StatusTag } from '@/components/common/DataList';
import { Loaded, Skeleton } from '@/components/common/Page';
import { PanelLink } from '@/components/common/PanelLink';
import { ProblemNotice, RetryButton } from '@/components/common/ProblemNotice';
import { ROUTES } from '@/constants/routes';
import { useTeams } from '@/features/acd/api/acd-api';
import { useWorkingRound } from '@/hooks/useMilestoneRounds';
import { useMyTeam, useSupervisedTeams } from '@/hooks/useMyTeam';
import { formatCount, formatShortDateTime } from '@/lib/format';

import { useEarlyWarnings, useTeamAnalytics } from '../api/anl-api';
import { ANL_MESSAGES, WARNING_LABEL } from '../labels';

/** Một dòng cảnh báo sớm của một nhóm. `to` là màn đầy đủ của role đang xem. */
function WarningLine({
  teamId,
  projectCode,
  roundId,
  to,
}: {
  teamId: number;
  projectCode: string;
  roundId: number | undefined;
  to: string;
}) {
  const query = useEarlyWarnings(teamId, roundId);
  if (query.error)
    return (
      <div className="flex items-center gap-2 text-sm">
        <span className="figures font-semibold">{projectCode}</span>
        <ProblemNotice
          error={query.error}
          messages={ANL_MESSAGES}
          action={
            <RetryButton
              what={`cảnh báo của ${projectCode}`}
              onRetry={() => void query.refetch()}
            />
          }
        />
      </div>
    );
  if (!query.data) return <Skeleton rows={1} />;

  const { warnings } = query.data;
  return (
    <p className="flex flex-wrap items-center gap-x-2 gap-y-1 text-sm">
      <Link to={to} className="figures font-semibold underline-offset-2 hover:underline">
        {projectCode}
        <span className="sr-only"> — mở phân tích repository</span>
      </Link>
      {warnings.length === 0 ? (
        <StatusTag tone="success">Không có cảnh báo</StatusTag>
      ) : (
        warnings.map((w) => (
          <StatusTag key={`${w.key}-${w.studentId ?? 'team'}`} tone="alert">
            {WARNING_LABEL[w.key]}
            {w.studentName && `: ${w.studentName}`}
          </StatusTag>
        ))
      )}
    </p>
  );
}

// ---- Program Manager ----

/** FR-ANL-04 — nhóm có dấu hiệu làm dồn hoặc đóng góp lệch, trước khi mốc chấm. */
export function PmEarlyWarningsPanel() {
  const working = useWorkingRound(['Reviewing', 'Scheduling']);
  // pageSize 100: một kỳ của chương trình có hàng chục nhóm, không hàng nghìn — một trang là đủ,
  // và phân trang ở panel sẽ che đúng những nhóm cần để ý.
  const teams = useTeams(working.activeTerm?.id, { page: 1, pageSize: 100, sort: 'projectCode' });

  if (working.error)
    return (
      <ProblemNotice
        error={working.error}
        action={<RetryButton what="chuỗi mốc" onRetry={working.refetch} />}
      />
    );
  if (working.isLoading) return <Skeleton rows={3} />;
  if (!working.targetRound) return <Note>Kỳ chưa có mốc nào.</Note>;

  return (
    <Loaded query={teams} rows={4} messages={ANL_MESSAGES}>
      {(page) => (
        <div className="space-y-3">
          <p className="text-muted-foreground text-sm">
            {working.targetRound!.name} · {formatCount(page.items.length)} nhóm
          </p>
          {page.items.length === 0 ? (
            <Note>Kỳ chưa có nhóm nào.</Note>
          ) : (
            <ul className="record-scroll space-y-2" aria-label="Cảnh báo theo nhóm" tabIndex={0}>
              {page.items.map((t) => (
                <li key={t.id}>
                  <WarningLine
                    teamId={t.id}
                    projectCode={t.projectCode}
                    roundId={working.targetRound!.id}
                    to={ROUTES.pmTeam(t.id)}
                  />
                </li>
              ))}
            </ul>
          )}
          <PanelLink to={ROUTES.pmProgress}>Mở Tiến độ mốc</PanelLink>
        </div>
      )}
    </Loaded>
  );
}

// ---- Giảng viên ----

/** FR-ANL-03, FR-ANL-04 — đóng góp và cảnh báo sớm của các nhóm bạn hướng dẫn. */
export function LecturerAnalyticsPanel() {
  const { me, termId, teams } = useSupervisedTeams();
  const working = useWorkingRound(['Reviewing', 'Scheduling']);
  // Mốc lấy từ chuỗi mốc của kỳ đang hoạt động; nhóm hướng dẫn của kỳ khác thì không có ngưỡng nào
  // để so, nên panel nói ra thay vì hỏi một mốc không thuộc kỳ đó.
  const roundId = working.activeTerm?.id === termId ? working.targetRound?.id : undefined;

  const failed = me.error ?? working.error;
  if (failed)
    return (
      <ProblemNotice
        error={failed}
        action={
          <RetryButton
            what="nhóm hướng dẫn và chuỗi mốc"
            onRetry={() => {
              void me.refetch();
              working.refetch();
            }}
          />
        }
      />
    );
  if (!me.data || working.isLoading) return <Skeleton rows={3} />;
  if (teams.length === 0) return <Note>Bạn chưa hướng dẫn nhóm nào trong kỳ này.</Note>;
  // Câu này chỉ đúng khi đọc chuỗi mốc THÀNH CÔNG mà không có mốc nào — lỗi đã bị bắt ở trên.
  if (!roundId) return <Note>Kỳ đang hoạt động chưa có mốc nào để so ngưỡng cảnh báo.</Note>;

  return (
    <div className="space-y-3">
      <ul className="record-scroll space-y-2" aria-label="Nhóm cần theo dõi" tabIndex={0}>
        {teams.map((t) => (
          <li key={t.teamId}>
            <WarningLine
              teamId={t.teamId}
              projectCode={t.projectCode}
              roundId={roundId}
              to={ROUTES.supAnalytics(t.teamId)}
            />
          </li>
        ))}
      </ul>
      <PanelLink to={ROUTES.supTeams}>Mở Nhóm hướng dẫn</PanelLink>
    </div>
  );
}

// ---- Sinh viên ----

/** FR-ANL-03 — commit theo tuần của từng thành viên và tỉ lệ PR có review của nhóm. */
export function StudentAnalyticsPanel() {
  const { me, team } = useMyTeam();
  const analytics = useTeamAnalytics(team?.teamId);

  if (me.error)
    return (
      <ProblemNotice
        error={me.error}
        action={<RetryButton what="nhóm của bạn" onRetry={() => void me.refetch()} />}
      />
    );
  if (!me.data) return <Skeleton rows={3} />;
  if (!team) return <Note>Bạn chưa thuộc nhóm nào.</Note>;

  return (
    <Loaded query={analytics} rows={4} messages={ANL_MESSAGES}>
      {(a) => (
        <div className="space-y-3">
          <p className="flex flex-wrap items-center gap-x-2 gap-y-1 text-sm">
            <span className="figures font-semibold">{a.projectCode}</span>
            {a.repositoryFullName ? (
              <span className="figures text-muted-foreground">{a.repositoryFullName}</span>
            ) : (
              <StatusTag tone="warning">Chưa khai repository</StatusTag>
            )}
            {a.lastSyncedAt && (
              <span className="text-muted-foreground">
                đồng bộ {formatShortDateTime(a.lastSyncedAt)}
              </span>
            )}
          </p>
          <dl className="grid grid-cols-2 gap-4 sm:grid-cols-3">
            <div>
              <dt className="text-muted-foreground text-sm">Commit tính vào đóng góp</dt>
              <dd className="figures text-xl">{formatCount(a.contributingCommitCount)}</dd>
            </div>
            <div>
              <dt className="text-muted-foreground text-sm">Pull request</dt>
              <dd className="figures text-xl">{formatCount(a.pullRequestCount)}</dd>
            </div>
            <div>
              <dt className="text-muted-foreground text-sm">PR có review</dt>
              <dd className="figures text-xl">
                {a.pullRequestReviewRatioPercent === null
                  ? '—'
                  : `${a.pullRequestReviewRatioPercent}%`}
              </dd>
            </div>
          </dl>
          {a.students.length > 0 && (
            <ul
              className="record-scroll divide-border border-border divide-y border-y text-sm"
              aria-label="Đóng góp theo sinh viên"
              tabIndex={0}
            >
              {a.students.map((s) => (
                <li key={s.studentId} className="flex flex-wrap items-baseline gap-x-2 py-2">
                  <span className="font-medium">{s.studentName}</span>
                  {!s.gitHubUsername && (
                    // Không khai username thì commit của người này không vào số nào — đây là lý do
                    // tỉ lệ trông lệch, nên nói ngay cạnh tên.
                    <StatusTag tone="warning">chưa khai GitHub</StatusTag>
                  )}
                  <span className="figures ml-auto">
                    {s.commitSharePercent === null ? '—' : `${s.commitSharePercent}%`}
                  </span>
                </li>
              ))}
            </ul>
          )}
          <PanelLink to={ROUTES.teamAnalytics}>Mở Phân tích đóng góp</PanelLink>
        </div>
      )}
    </Loaded>
  );
}
