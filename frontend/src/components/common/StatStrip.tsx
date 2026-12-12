import { cn } from '@/lib/utils';

export interface Stat {
  label: string;
  value: string;
  /** Có `onClick` thì ô là nút lọc; `active` là ô đang được chọn. */
  onClick?: () => void;
  active?: boolean;
}

/** Dải số tổng ở đầu trang: nhìn là biết có bao nhiêu việc, bấm để lọc danh sách bên dưới. */
export function StatStrip({ items, label }: { items: Stat[]; label: string }) {
  return (
    <ul aria-label={label} className="stagger flex flex-wrap gap-3">
      {items.map((s) => {
        const body = (
          <>
            <span className="figures block text-2xl font-semibold">{s.value}</span>
            <span className="text-muted-foreground block text-xs">{s.label}</span>
          </>
        );
        const box = cn(
          'border-border block min-w-32 rounded-xl border-2 px-4 py-2 text-left',
          s.active && 'border-primary bg-primary/10',
        );
        return (
          <li key={s.label}>
            {s.onClick ? (
              <button
                type="button"
                aria-pressed={!!s.active}
                onClick={s.onClick}
                className={cn(box, 'lift hover:border-primary')}
              >
                {body}
              </button>
            ) : (
              <div className={box}>{body}</div>
            )}
          </li>
        );
      })}
    </ul>
  );
}
