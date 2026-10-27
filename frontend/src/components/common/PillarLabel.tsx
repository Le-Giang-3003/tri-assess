import { cn } from '@/lib/utils';

export type Pillar = 'Internal' | 'External' | 'Industry';

const LINE: Record<Pillar, string> = {
  Internal: 'bg-internal',
  External: 'bg-external',
  Industry: 'bg-industry',
};

/**
 * Tên một trụ bằng chứng kèm vạch tuyến 6px màu trụ ngay trên (The Route Line Rule) — dùng làm
 * tiêu đề cột khi một bảng đặt ba nguồn cạnh nhau. `note` nói nguồn đó là ai.
 */
export function PillarLabel({
  pillar,
  note,
  className,
}: {
  pillar: Pillar;
  note?: string;
  className?: string;
}) {
  return (
    <span className={cn('block min-w-0', className)}>
      <span aria-hidden="true" className={cn('mb-1.5 block h-1.5 rounded-full', LINE[pillar])} />
      <span className="text-foreground block text-xs font-semibold">{pillar}</span>
      {note && <span className="text-muted-foreground block text-xs font-normal">{note}</span>}
    </span>
  );
}
