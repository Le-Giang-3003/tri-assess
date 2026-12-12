// Panel TRI của dashboard Program Manager (SCR-03).
//
// Mốc hỏi dữ liệu KHÔNG phải mốc đang làm việc mà là mốc `SecondDefense` của kỳ: chỉ Council 2
// nhận hạng mục chuyển tiếp, và gọi hai endpoint này ở mốc khác trả 409
// `ROUND_NOT_SECOND_DEFENSE` — một panel đứng đỏ suốt kỳ chỉ vì hỏi sai mốc thì tệ hơn là không có.

import { Note, StatusTag } from '@/components/common/DataList';
import { Skeleton } from '@/components/common/Page';
import { PanelLink } from '@/components/common/PanelLink';
import { ProblemNotice, RetryButton } from '@/components/common/ProblemNotice';
import { ROUTES } from '@/constants/routes';
import { useWorkingRound } from '@/hooks/useMilestoneRounds';
import { formatCount } from '@/lib/format';

import { useCarryOverCandidates, useCarryOvers } from '../api/tri-api';
import { CARRY_REASON_LABEL, CARRY_STATUS_LABEL, TRI_MESSAGES } from '../labels';

function Lists({ roundId }: { roundId: number }) {
  const candidates = useCarryOverCandidates(roundId);
  const transferred = useCarryOvers(roundId);

  const failed = candidates.error ?? transferred.error;
  if (failed)
    return (
      <ProblemNotice
        error={failed}
        messages={TRI_MESSAGES}
        action={
          <RetryButton
            what="hạng mục chuyển tiếp"
            onRetry={() => [candidates, transferred].forEach((q) => void q.refetch())}
          />
        }
      />
    );
  if (!candidates.data || !transferred.data) return <Skeleton rows={3} />;

  // Hạng mục đã chuyển không còn là việc; đếm riêng để con số "chờ chuyển" không bị cộng gộp.
  const waiting = candidates.data.filter((c) => !c.alreadyTransferred);

  return (
    <div className="space-y-3">
      <dl className="grid grid-cols-2 gap-4">
        <div>
          <dt className="text-muted-foreground text-sm">Chờ chuyển</dt>
          <dd className={`figures text-xl ${waiting.length > 0 ? 'font-semibold' : ''}`}>
            {formatCount(waiting.length)}
          </dd>
        </div>
        <div>
          <dt className="text-muted-foreground text-sm">Đã chuyển</dt>
          <dd className="figures text-xl">{formatCount(transferred.data.length)}</dd>
        </div>
      </dl>
      {waiting.length === 0 ? (
        <Note>Không có hạng mục nào chờ chuyển sang Council 2.</Note>
      ) : (
        <ul
          className="record-scroll divide-border border-border divide-y border-y text-sm"
          aria-label="Các phiên hội đồng"
          tabIndex={0}
        >
          {waiting.slice(0, 5).map((c) => (
            <li
              key={`${c.sourceDecisionId}|${c.studentId ?? ''}|${c.itemCode}`}
              className="flex flex-wrap items-center gap-2 py-2"
            >
              <span className="figures font-semibold">{c.teamCode}</span>
              {c.studentName && <span>{c.studentName}</span>}
              <span className="figures">{c.itemCode}</span>
              <StatusTag>{CARRY_REASON_LABEL[c.reason]}</StatusTag>
            </li>
          ))}
        </ul>
      )}
      {waiting.length > 5 && (
        <p className="text-muted-foreground text-sm">
          và {formatCount(waiting.length - 5)} hạng mục nữa.
        </p>
      )}
      {transferred.data.length > 0 && (
        <p className="text-muted-foreground text-sm">
          Đã chuyển:{' '}
          {Object.entries(
            transferred.data.reduce<Record<string, number>>((acc, c) => {
              acc[c.status] = (acc[c.status] ?? 0) + 1;
              return acc;
            }, {}),
          )
            .map(
              ([status, n]) =>
                `${CARRY_STATUS_LABEL[status as keyof typeof CARRY_STATUS_LABEL]} ${n}`,
            )
            .join(' · ')}
        </p>
      )}
      <PanelLink to={ROUTES.pmCarryOver}>Mở Chuyển sang Council 2</PanelLink>
    </div>
  );
}

/** FR-TRI-14 — hạng mục không đạt chờ chuyển sang lần bảo vệ thứ hai. */
export function CarryOverPanel() {
  const working = useWorkingRound(['Scheduling', 'SlotRegistration']);
  const secondDefense = working.roundList.find((r) => r.milestoneType === 'SecondDefense');

  if (working.error)
    return (
      <ProblemNotice
        error={working.error}
        action={<RetryButton what="chuỗi mốc" onRetry={working.refetch} />}
      />
    );
  if (working.isLoading) return <Skeleton rows={3} />;
  if (!secondDefense) return <Note>Kỳ chưa có mốc Council 2, nên chưa có gì để chuyển tiếp.</Note>;

  return <Lists roundId={secondDefense.id} />;
}
