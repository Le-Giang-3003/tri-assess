import { LoaderCircle } from 'lucide-react';
import { type ReactNode, useState } from 'react';

import { Button } from '@/components/ui/button';
import { cn } from '@/lib/utils';

/**
 * Hành động khó đảo ngược, xác nhận ngay trong dòng thay vì hộp thoại: bấm lần đầu mở ra câu nói
 * rõ hậu quả cùng nút xác nhận; Huỷ hoặc xong việc thì gập lại. `children` (nếu có) là phần nhập
 * thêm — lý do, nhận xét — và `canConfirm` khoá nút xác nhận tới khi phần đó hợp lệ.
 */
export function InlineConfirm({
  label,
  confirmLabel,
  consequence,
  pending,
  disabled,
  canConfirm = true,
  onConfirm,
  children,
  variant = 'outline',
  className,
}: {
  label: ReactNode;
  confirmLabel: ReactNode;
  consequence: ReactNode;
  pending?: boolean;
  disabled?: boolean;
  canConfirm?: boolean;
  onConfirm: () => Promise<unknown> | void;
  children?: ReactNode;
  variant?: 'outline' | 'default';
  className?: string;
}) {
  const [open, setOpen] = useState(false);

  if (!open) {
    return (
      <Button
        type="button"
        variant={variant}
        disabled={disabled}
        onClick={() => setOpen(true)}
        className={cn('h-9 px-3', className)}
      >
        {label}
      </Button>
    );
  }

  return (
    <div role="group" className="border-border w-full space-y-3 rounded-md border px-3 py-3">
      <p className="max-w-[64ch] text-sm">{consequence}</p>
      {children}
      <div className="flex flex-wrap gap-2">
        <Button
          type="button"
          disabled={pending || !canConfirm}
          onClick={() => {
            // Lỗi đã hiện qua trạng thái mutation; giữ khung mở để người dùng thử lại.
            void Promise.resolve(onConfirm()).then(
              () => setOpen(false),
              () => undefined,
            );
          }}
          className="h-9 px-3"
        >
          {pending && <LoaderCircle className="animate-spin" aria-hidden="true" />}
          {confirmLabel}
        </Button>
        <Button
          type="button"
          variant="outline"
          disabled={pending}
          onClick={() => setOpen(false)}
          className="h-9 px-3"
        >
          Huỷ
        </Button>
      </div>
    </div>
  );
}
