import { Note } from '@/components/common/DataList';
import { Loaded } from '@/components/common/Page';
import { PanelLink } from '@/components/common/PanelLink';
import { ProblemNotice, RetryButton } from '@/components/common/ProblemNotice';
import { ROUTES } from '@/constants/routes';
import { useWorkingRound } from '@/hooks/useMilestoneRounds';
import { formatCount } from '@/lib/format';

import { useRoundProgress } from '../api/rpt-api';
import { RPT_MESSAGES } from '../labels';

function Figure({ label, value, alert }: { label: string; value: number; alert?: boolean }) {
  return (
    <div>
      <dt className="text-muted-foreground text-sm">{label}</dt>
      <dd className={`figures text-xl ${alert && value > 0 ? 'font-semibold' : ''}`}>
        {formatCount(value)}
      </dd>
    </div>
  );
}

function Counts({ roundId }: { roundId: number }) {
  const query = useRoundProgress(roundId);
  return (
    <Loaded query={query} rows={3} messages={RPT_MESSAGES}>
      {(p) => (
        <div className="space-y-4">
          <p className="text-sm">
            {p.roundName} · {formatCount(p.totalTeams)} nhóm
          </p>
          <dl className="grid grid-cols-2 gap-4 sm:grid-cols-4">
            <Figure label="Chưa xếp lượt" value={p.slots.teamsUnscheduled} alert />
            <Figure label="Bộ đã niêm phong" value={p.submissions.sealed} />
            <Figure label="Xung đột chờ chốt" value={p.conflicts.conflict} alert />
            <Figure label="Quyết định đã công bố" value={p.decisions.published} />
          </dl>
          <PanelLink to={ROUTES.pmProgress}>Xem tiến độ đầy đủ</PanelLink>
        </div>
      )}
    </Loaded>
  );
}

/** FR-RPT-01 — số liệu chính của mốc đang làm việc cho Program Manager (SCR-03). */
export function RoundProgressPanel() {
  const working = useWorkingRound(['Reviewing', 'Scheduling']);
  if (working.error) {
    return <ProblemNotice error={working.error} action={<RetryButton what="chuỗi mốc" onRetry={working.refetch} />} />;
  }
  if (working.isLoading) return <Note>Đang tải…</Note>;
  return working.targetRound ? (
    <Counts roundId={working.targetRound.id} />
  ) : (
    <Note>Kỳ chưa có mốc nào.</Note>
  );
}
