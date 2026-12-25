import type { ComponentProps } from 'react';

import { Button } from '@/components/ui/button';
import { cn } from '@/lib/utils';

/**
 * Nút có lớp màu dâng từ trái sang theo `fill` (0–1), nằm dưới chữ. `fillMs` là thời gian đi tới mức
 * mới. Lớp màu chỉ phụ hoạ: chữ trên nút phải tự nói đang có gì xảy ra.
 */
export function FillButton({
  fill,
  fillMs = 180,
  className,
  children,
  ...props
}: Omit<ComponentProps<typeof Button>, 'asChild'> & { fill: number; fillMs?: number }) {
  return (
    <Button className={cn('relative isolate overflow-hidden', className)} {...props}>
      <span
        aria-hidden="true"
        className="absolute inset-0 -z-10 origin-left bg-current/15 transition-transform ease-linear group-data-[variant=create]/button:bg-black/20 group-data-[variant=default]/button:bg-black/20"
        style={{ transform: `scaleX(${fill})`, transitionDuration: `${fillMs}ms` }}
      />
      {children}
    </Button>
  );
}
