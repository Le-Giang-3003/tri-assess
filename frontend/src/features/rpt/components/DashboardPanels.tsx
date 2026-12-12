import { Note, StatusTag } from '@/components/common/DataList';
import { Loaded } from '@/components/common/Page';
import { PanelLink } from '@/components/common/PanelLink';
import { ProblemNotice, RetryButton } from '@/components/common/ProblemNotice';
import { ROUTES } from '@/constants/routes';
import { OUTCOME_LABEL } from '@/features/tri/labels';
import { useWorkingRound } from '@/hooks/useMilestoneRounds';
import { formatCount, formatShortDateTime } from '@/lib/format';
import { statusTone } from '@/lib/status-tone';

import { useMyResults, useRoundProgress } from '../api/rpt-api';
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
    return (
      <ProblemNotice
        error={working.error}
        action={<RetryButton what="chuỗi mốc" onRetry={working.refetch} />}
      />
    );
  }
  if (working.isLoading) return <Note>Đang tải…</Note>;
  return working.targetRound ? (
    <Counts roundId={working.targetRound.id} />
  ) : (
    <Note>Kỳ chưa có mốc nào.</Note>
  );
}

/**
 * FR-RPT-03, FR-TRI-11 — kết luận đã công bố của nhóm và của chính sinh viên, kèm mục cần xử lý
 * còn phải trả lời. Mảng rỗng là câu trả lời HỢP LỆ (chưa mốc nào công bố), không phải lỗi.
 */
export function MyDecisionsPanel() {
  const query = useMyResults();
  return (
    <Loaded query={query} rows={4} messages={RPT_MESSAGES}>
      {(results) =>
        results.length === 0 ? (
          <Note>
            Chưa mốc nào công bố kết quả cho nhóm bạn. Kết quả hiện ở đây ngay khi hội đồng công bố.
          </Note>
        ) : (
          <div className="space-y-4">
            {/* Mốc mới nhất trước: kết quả vừa công bố là thứ sinh viên vào đây để xem. */}
            {[...results]
              .sort((a, b) => b.publishedAt.localeCompare(a.publishedAt))
              .map((r) => {
                const open = r.actionItems.filter((i) => i.status !== 'Verified');
                const mine = r.myOutcome?.effectiveOutcome ?? null;
                return (
                  <section key={r.roundId} className="space-y-1.5">
                    <p className="flex flex-wrap items-center gap-2 text-sm">
                      <span className="font-medium">{r.roundName}</span>
                      <StatusTag tone={statusTone(r.teamOutcome)}>
                        Nhóm: {r.teamOutcome ? OUTCOME_LABEL[r.teamOutcome] : 'không có kết luận'}
                      </StatusTag>
                      {mine && <StatusTag tone={statusTone(mine)}>Của bạn: {OUTCOME_LABEL[mine]}</StatusTag>}
                    </p>
                    {open.length > 0 && (
                      <p className="text-sm">
                        {formatCount(open.length)} mục cần xử lý chưa xong
                        {r.revisionDueAt && ` · hạn ${formatShortDateTime(r.revisionDueAt)}`}
                      </p>
                    )}
                  </section>
                );
              })}
            <PanelLink to={ROUTES.teamResults}>Mở Kết quả của tôi</PanelLink>
          </div>
        )
      }
    </Loaded>
  );
}
