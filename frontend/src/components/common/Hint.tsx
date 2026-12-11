import { Info, type LucideIcon } from 'lucide-react';
import { Tooltip } from 'radix-ui';
import { type ReactNode, useState } from 'react';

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
  icon: Icon = Info,
  tone = 'neutral',
  ariaLabel,
}: {
  children: ReactNode;
  /** Chữ ngắn đứng cạnh dấu ⓘ khi nó đứng một mình; để trống thì chỉ còn dấu. */
  label?: string;
  className?: string;
  icon?: LucideIcon;
  tone?: 'neutral' | 'warning' | 'error';
  ariaLabel?: string;
}) {
  const [open, setOpen] = useState(false);
  return (
    <Tooltip.Provider delayDuration={150}>
      <Tooltip.Root open={open} onOpenChange={setOpen}>
        <Tooltip.Trigger asChild>
          <button
            type="button"
            aria-label={ariaLabel ?? label ?? 'Ghi chú'}
            aria-expanded={open}
            onClick={() => setOpen((value) => !value)}
            className={cn(
              'text-muted-foreground hover:text-foreground focus-visible:ring-ring inline-flex shrink-0 items-center justify-center gap-1.5 rounded-full align-middle focus-visible:ring-2 focus-visible:outline-none',
              label ? 'h-5 text-xs' : 'size-4',
              tone === 'warning' && 'text-amber-600 hover:text-amber-700 dark:text-amber-300',
              tone === 'error' && 'text-destructive hover:text-destructive',
              className,
            )}
          >
            <Icon className="size-3.5" aria-hidden="true" />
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
