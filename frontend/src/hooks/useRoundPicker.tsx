import { useState } from 'react';
import { useSearchParams } from 'react-router';

import { Select } from '@/components/common/Field';
import { ROUND_STATUS_LABEL } from '@/features/acd/labels';
import { useWorkingRound } from '@/hooks/useMilestoneRounds';

/**
 * Chọn mốc cho màn của PM không có mốc trong URL (SCR-27, 29): mặc định mốc đang làm việc
 * theo `matchingStatuses`, người dùng đổi bằng ô chọn. `picker` là ô chọn đã dựng sẵn.
 */
export function useRoundPicker(
  matchingStatuses: string[],
  /** Mốc được chọn sẵn khi người dùng chưa chọn — ví dụ Council 2 ở màn chuyển hạng mục. */
  preferred?: (round: { milestoneType: string }) => boolean,
) {
  const working = useWorkingRound(matchingStatuses);
  // `?round=` cho link đi thẳng tới một mốc (nút "Xem tiến độ" ở Chuỗi mốc).
  const [params] = useSearchParams();
  const [picked, setPicked] = useState(() => Number(params.get('round')) || 0);
  const roundId =
    picked || (preferred && working.roundList.find(preferred)?.id) || working.targetRound?.id || 0;
  const round = working.roundList.find((r) => r.id === roundId);
  const picker = (
    <label className="flex w-full items-center gap-2 text-sm sm:w-auto">
      <span className="text-muted-foreground">Mốc</span>
      <Select
        value={roundId || ''}
        onChange={(e) => setPicked(Number(e.target.value))}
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
