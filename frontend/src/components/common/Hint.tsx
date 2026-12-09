import { Info } from 'lucide-react';
import { Tooltip } from 'radix-ui';
import type { ReactNode } from 'react';

import { cn } from '@/lib/utils';

/**
 * Ghi chú giải thích thu gọn thành một dấu ⓘ: rê chuột hoặc Tab tới thì hiện. Dùng thay cho dòng chữ nhỏ
 * dưới tiêu đề / ô nhập. Nội dung KHÔNG nằm trong DOM khi đóng — ô nhập cần `aria-describedby` thì
 * vẫn phải có bản chữ ẩn (xem `Field`).
 */
export function Hint({
  children,
  label,
  className,
}: {
  children: ReactNode;
  /** Chữ ngắn đứng cạnh dấu ⓘ khi nó đứng một mình; để trống thì chỉ còn dấu. */
  label?: string;
  className?: string;
}) {
  return (
    <Tooltip.Provider delayDuration={150}>
      <Tooltip.Root>
        <Tooltip.Trigger asChild>
          <button
            type="button"
            aria-label={label ?? 'Ghi chú'}
            className={cn(
              'text-muted-foreground hover:text-foreground focus-visible:ring-ring inline-flex shrink-0 items-center justify-center gap-1.5 rounded-full align-middle focus-visible:ring-2 focus-visible:outline-none',
              label ? 'h-5 text-xs' : 'size-4',
              className,
            )}
          >
            <Info className="size-3.5" aria-hidden="true" />
            {label}
          </button>
        </Tooltip.Trigger>
        <Tooltip.Portal>
          <Tooltip.Content
            side="top"
            sideOffset={6}
            collisionPadding={12}
            className="bg-popover text-popover-foreground border-border z-50 max-w-72 rounded-lg border px-3 py-2 text-xs leading-relaxed font-normal shadow-md dark:shadow-none"
          >
            {children}
          </Tooltip.Content>
        </Tooltip.Portal>
      </Tooltip.Root>
    </Tooltip.Provider>
  );
}
