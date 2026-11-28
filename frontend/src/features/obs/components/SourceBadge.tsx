import { cn } from '@/lib/utils';

import { SOURCE_LABEL } from '../labels';

export type ObsSource = 'Internal' | 'External' | 'Industry';

const STYLES: Record<ObsSource, { badge: string; dot: string }> = {
  Internal: {
    badge: 'border-source-internal/30 bg-source-internal-bg text-source-internal',
    dot: 'bg-source-internal',
  },
  External: {
    badge: 'border-source-external/30 bg-source-external-bg text-source-external',
    dot: 'bg-source-external',
  },
  Industry: {
    badge: 'border-source-industry/30 bg-source-industry-bg text-source-industry',
    dot: 'bg-source-industry',
  },
};

/**
 * Nhãn nguồn ba trụ tuân thủ DESIGN.md §4: luôn có tiền tố "Nguồn:" kèm cặp màu thích ứng,
 * không dùng màu nguồn làm dấu hiệu đạt/lỗi.
 */
export function SourceBadge({
  source,
  note,
  className,
}: {
  source: ObsSource;
  note?: string;
  className?: string;
}) {
  const s = STYLES[source];
  return (
    <span
      className={cn(
        'inline-flex items-center gap-1.5 rounded border px-2 py-0.5 text-xs font-medium',
        s.badge,
        className,
      )}
    >
      <span aria-hidden="true" className={cn('size-2 shrink-0 rounded-full', s.dot)} />
      <span>{SOURCE_LABEL[source]}</span>
      {note && <span className="opacity-80">({note})</span>}
    </span>
  );
}
