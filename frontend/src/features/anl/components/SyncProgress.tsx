import { useEffect, useState } from 'react';

import { estimatedPercent } from '../estimated-percent';

/**
 * Vòng tròn % khi đang đồng bộ (FR-ANL-01). Backend chỉ trả lời một lần lúc xong nên số chạy theo
 * thời gian; 100% chỉ hiện khi `isDone`.
 */
export function SyncProgress({ isDone }: { isDone: boolean }) {
  const [estimate, setEstimate] = useState(1);
  const percent = isDone ? 100 : estimate;

  useEffect(() => {
    if (isDone) return;
    const startedAt = Date.now();
    const timer = setInterval(() => setEstimate(estimatedPercent(Date.now() - startedAt)), 100);
    return () => clearInterval(timer);
  }, [isDone]);

  return (
    <div
      role="progressbar"
      aria-label="Tiến độ đồng bộ (ước lượng)"
      aria-valuemin={0}
      aria-valuemax={100}
      aria-valuenow={percent}
      className="relative grid size-10 shrink-0 place-items-center"
    >
      <svg viewBox="0 0 40 40" aria-hidden="true" className="absolute inset-0 -rotate-90">
        <circle cx="20" cy="20" r="18" fill="none" strokeWidth="3" className="stroke-primary/20" />
        <circle
          cx="20"
          cy="20"
          r="18"
          fill="none"
          strokeWidth="3"
          strokeLinecap="round"
          pathLength={100}
          strokeDasharray={`${percent} 100`}
          className="stroke-primary motion-safe:transition-[stroke-dasharray]"
        />
      </svg>
      <span className="figures text-[0.6875rem] leading-none font-semibold">{percent}%</span>
    </div>
  );
}
