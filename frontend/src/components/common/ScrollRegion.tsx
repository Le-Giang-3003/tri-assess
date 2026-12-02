import type { ReactNode } from 'react';

import { cn } from '@/lib/utils';

/** Giữ danh sách dài trong panel; bàn phím có thể focus rồi cuộn vùng này. */
export function ScrollRegion({
  label,
  className,
  children,
}: {
  label: string;
  className?: string;
  children: ReactNode;
}) {
  return (
    <div
      role="region"
      aria-label={label}
      tabIndex={0}
      className={cn('record-scroll border-border min-h-0 border-y', className)}
    >
      {children}
    </div>
  );
}
