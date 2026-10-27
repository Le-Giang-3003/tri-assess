import type { ReactNode } from 'react';

import { cn } from '@/lib/utils';

/**
 * Một khu nội dung, mở bằng vạch mực 2px và tiêu đề căn trái — như đầu một biển chỉ dẫn.
 * `aside` là ghi chú ngắn bên phải tiêu đề (khoảng thời gian, phạm vi dữ liệu).
 */
export function Section({
  id,
  title,
  aside,
  children,
  className,
}: {
  id: string;
  title: string;
  aside?: ReactNode;
  children: ReactNode;
  className?: string;
}) {
  return (
    <section id={id} aria-labelledby={`${id}-title`} className={cn('min-w-0', className)}>
      <header className="border-foreground flex flex-wrap items-baseline justify-between gap-x-4 gap-y-1 border-t-2 pt-3">
        <h2 id={`${id}-title`} className="text-xl font-semibold tracking-tight">
          {title}
        </h2>
        {aside && <div className="figures text-muted-foreground text-xs">{aside}</div>}
      </header>
      <div className="pt-4">{children}</div>
    </section>
  );
}
