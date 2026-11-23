import { useNavigate, useParams } from 'react-router';

import { Select } from '@/components/common/Field';
import { ROUND_STATUS_LABEL } from '@/features/acd/labels';
import { useWorkingRound } from '@/hooks/useMilestoneRounds';

/**
 * Mốc đang xếp lịch của các màn PM (SCR-25, SCR-26): lấy từ URL, không có thì mốc đang
 * `Scheduling` / `SlotRegistration` của kỳ hiện hành. `picker` đổi mốc bằng cách đổi URL.
 */
export function useScheduleRound(basePath: (roundId: number) => string) {
  const params = useParams();
  const navigate = useNavigate();
  const working = useWorkingRound(['Scheduling', 'SlotRegistration']);
  const roundId = Number(params.roundId) || working.targetRound?.id || 0;
  const round = working.roundList.find((r) => r.id === roundId);
  const picker = (
    <label className="sch-picker flex w-full items-center gap-2 text-sm sm:w-auto">
      <span className="text-muted-foreground shrink-0 whitespace-nowrap">Mốc</span>
      <Select
        aria-label="Mốc"
        value={roundId || ''}
        onChange={(e) => void navigate(basePath(Number(e.target.value)))}
        className="w-full sm:w-auto sm:min-w-[14rem]"
        disabled={working.roundList.length === 0}
      >
        {working.roundList.length === 0 && <option value="">Chưa có mốc nào</option>}
        {working.roundList.map((r) => (
          <option key={r.id} value={r.id}>
            {r.sequence}. {r.name} · {ROUND_STATUS_LABEL[r.status]}
          </option>
        ))}
      </Select>
    </label>
  );
  return { working, roundId, round, picker };
}
