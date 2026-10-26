import type { ReactNode } from 'react';

import { cn } from '@/lib/utils';

/**
 * Một ô inset của tờ đo: khung kẻ mảnh, tiêu đề đặt trên nét khung (không phải thẻ nổi).
 * `aside` là phần ghi chú bên phải tiêu đề — thường là guide words của khoảng dữ liệu.
 */
export function Inset({
  title,
  aside,
  children,
  className,
  id,
}: {
  title: string;
  aside?: ReactNode;
  children: ReactNode;
  className?: string;
  id?: string;
}) {
  const headingId = id ? `${id}-title` : undefined;
  return (
    <section
      aria-labelledby={headingId}
      className={cn('border-rule relative min-w-0 border', className)}
    >
      <header className="-mt-[0.7rem] flex flex-wrap items-baseline justify-between gap-x-4 gap-y-1 px-3">
        <h2
          id={headingId}
          className="bg-background px-1.5 text-[0.95rem] leading-tight font-semibold tracking-tight"
        >
          {title}
        </h2>
        {aside && (
          <div className="figures bg-background text-muted-foreground px-1.5 text-xs">{aside}</div>
        )}
      </header>
      <div className="px-4 pt-3 pb-4">{children}</div>
    </section>
  );
}
