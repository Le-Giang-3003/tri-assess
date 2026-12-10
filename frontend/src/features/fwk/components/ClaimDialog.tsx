import { Dialog } from 'radix-ui';
import type { ReactNode } from 'react';

/**
 * Popup xem / soạn một nhận định. Esc và bấm ra ngoài gọi `onClose` — trang đổi URL, nên blocker
 * "chưa lưu" vẫn chặn được; câu hỏi của nó phải được truyền vào trong `children` mới bấm được.
 */
export function ClaimDialog({
  title,
  onClose,
  children,
}: {
  title: ReactNode;
  onClose: () => void;
  children: ReactNode;
}) {
  return (
    <Dialog.Root open onOpenChange={(v) => !v && onClose()}>
      <Dialog.Portal>
        <Dialog.Overlay className="bg-foreground/40 data-[state=open]:animate-in data-[state=open]:fade-in-0 fixed inset-0 z-40 duration-200" />
        <Dialog.Content
          aria-describedby={undefined}
          // Radix bắt Esc ở document trước `InlineConfirm`: đang hỏi xác nhận thì Esc chỉ gập câu hỏi.
          onEscapeKeyDown={(e) => {
            if ((e.target as Element).closest?.('.iconfirm')) e.preventDefault();
          }}
          className="fwk-workspace border-border bg-surface-raised fixed top-1/2 left-1/2 z-50 flex max-h-[90svh] w-[min(56rem,calc(100vw-1.5rem))] -translate-x-1/2 -translate-y-1/2 flex-col rounded-xl border shadow-xl dark:shadow-none data-[state=open]:animate-in data-[state=open]:fade-in-0 data-[state=open]:zoom-in-95 duration-200"
        >
          <Dialog.Title className="border-border border-b px-5 py-4 text-base font-semibold">
            {title}
          </Dialog.Title>
          <div className="space-y-4 overflow-y-auto p-5">{children}</div>
        </Dialog.Content>
      </Dialog.Portal>
    </Dialog.Root>
  );
}
