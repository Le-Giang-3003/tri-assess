import type { ReactNode } from 'react';

import { cn } from '@/lib/utils';

/** Nhãn trạng thái bằng chữ — trạng thái luôn đọc được, không dựa vào màu hay hoạ tiết. */
export function StatusBadge({ children, className }: { children: ReactNode; className?: string }) {
  return (
    <span
      className={cn(
        'border-border text-muted-foreground inline-flex items-center rounded-md border px-2 py-0.5 text-xs whitespace-nowrap',
        className,
      )}
    >
      {children}
    </span>
  );
}
