import { LoaderCircle } from 'lucide-react';
import { type ReactNode, useEffect, useId, useRef, useState } from 'react';

import { Button } from '@/components/ui/button';
import { cn } from '@/lib/utils';

import { HoldButton } from './HoldButton';
import { UploadButton } from './UploadButton';

/**
 * Hành động khó đảo ngược, xác nhận ngay trong dòng thay vì hộp thoại: bấm lần đầu mở ra câu nói
 * rõ hậu quả cùng nút xác nhận; Huỷ hoặc xong việc thì gập lại. `children` (nếu có) là phần nhập
 * thêm — lý do, nhận xét — và `canConfirm` khoá nút xác nhận tới khi phần đó hợp lệ.
 * `hold` cho thao tác một chiều: phải giữ nút xác nhận; `confirmLabel` khi đó viết "Giữ để …".
 */
export function InlineConfirm({
  label,
  confirmLabel,
  consequence,
  pending,
  disabled,
  canConfirm = true,
  hold,
  sent,
  onConfirm,
  children,
  variant = 'default',
  className,
}: {
  label: ReactNode;
  confirmLabel: ReactNode;
  consequence: ReactNode;
  pending?: boolean;
  disabled?: boolean;
  canConfirm?: boolean;
  hold?: boolean;
  /** Thao tác gửi file: phần đã gửi, lấy từ `useUploadProgress`. */
  sent?: number;
  onConfirm: () => Promise<unknown> | void;
  children?: ReactNode;
  variant?: 'outline' | 'default' | 'create' | 'destructive';
  className?: string;
}) {
  const [open, setOpen] = useState(false);
  const triggerId = useId();
  const consequenceRef = useRef<HTMLParagraphElement>(null);
  const returnFocus = useRef(false);

  // Nút mở bị gỡ khi khung mở, nên phải tự dời focus: vào câu hậu quả khi mở, về nút khi gập lại.
  useEffect(() => {
    if (open) consequenceRef.current?.focus();
    else if (returnFocus.current) document.getElementById(triggerId)?.focus();
    returnFocus.current = false;
  }, [open, triggerId]);

  const close = () => {
    returnFocus.current = true;
    setOpen(false);
  };

  if (!open) {
    return (
      <Button
        id={triggerId}
        type="button"
        variant={variant}
        disabled={disabled}
        onClick={() => setOpen(true)}
        // Giữ Enter ở nút xác nhận thì khung gập và focus về đây khi phím còn đè: đừng mở lại.
        onKeyDown={(e) => e.repeat && e.preventDefault()}
        className={cn('h-9 px-3', className)}
      >
        {label}
      </Button>
    );
  }

  // Lỗi đã hiện qua trạng thái mutation; giữ khung mở để người dùng thử lại.
  const confirm = () => void Promise.resolve(onConfirm()).then(close, () => undefined);
  const confirmProps = {
    variant: variant === 'create' || variant === 'destructive' ? variant : ('default' as const),
    disabled: pending || !canConfirm,
    children: (
      <>
        {pending && <LoaderCircle className="animate-spin" aria-hidden="true" />}
        {confirmLabel}
      </>
    ),
  };

  return (
    <div
      role="group"
      onKeyDown={(e) => {
        if (e.key === 'Escape' && !pending) {
          e.stopPropagation();
          close();
        }
      }}
      className="iconfirm border-border w-full space-y-3 rounded-md border px-3 py-3"
    >
      <p ref={consequenceRef} tabIndex={-1} className="max-w-[64ch] text-sm outline-none">
        {consequence}
      </p>
      {children}
      <div className="flex flex-wrap gap-2">
        {hold ? (
          <HoldButton {...confirmProps} onConfirm={confirm} />
        ) : sent !== undefined ? (
          <UploadButton
            {...confirmProps}
            type="button"
            pending={!!pending}
            sent={sent}
            onClick={confirm}
          />
        ) : (
          <Button {...confirmProps} type="button" onClick={confirm} />
        )}
        <Button type="button" variant="outline" disabled={pending} onClick={close}>
          Huỷ
        </Button>
      </div>
    </div>
  );
}
