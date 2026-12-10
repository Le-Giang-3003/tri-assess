import { Dialog } from 'radix-ui';
import type { ReactNode } from 'react';

import { Button } from '@/components/ui/button';

/** Ngăn kéo bên phải: mỗi bước xếp lịch mở đúng phần việc của nó, lịch vẫn còn phía sau. */
export function Drawer({
  open,
  title,
  onClose,
  children,
}: {
  open: boolean;
  title: ReactNode;
  onClose: () => void;
  children: ReactNode;
}) {
  return (
    <Dialog.Root open={open} onOpenChange={(v) => !v && onClose()}>
      <Dialog.Portal>
        <Dialog.Overlay className="bg-foreground/30 data-[state=open]:animate-in data-[state=open]:fade-in-0 fixed inset-0 z-40 duration-200" />
        <Dialog.Content
          aria-describedby={undefined}
          // Radix bắt Esc ở document trước `InlineConfirm`: đang hỏi xác nhận thì Esc chỉ gập câu hỏi.
          onEscapeKeyDown={(e) => {
            if ((e.target as Element).closest?.('.iconfirm')) e.preventDefault();
          }}
          className="sch-workspace border-border bg-surface-raised data-[state=open]:animate-in data-[state=open]:slide-in-from-right fixed inset-y-0 right-0 z-50 flex w-[min(40rem,100vw)] flex-col border-l shadow-xl duration-300 dark:shadow-none"
        >
          <div className="border-border flex items-center justify-between gap-3 border-b px-5 py-3">
            <Dialog.Title className="font-semibold">{title}</Dialog.Title>
            <Dialog.Close asChild>
              <Button type="button" variant="outline" size="sm">
                Đóng
              </Button>
            </Dialog.Close>
          </div>
          <div className="flex-1 space-y-5 overflow-y-auto p-5">{children}</div>
        </Dialog.Content>
      </Dialog.Portal>
    </Dialog.Root>
  );
}
