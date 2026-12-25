import { CircleAlert, CircleCheck, type LucideIcon, X } from 'lucide-react';
import { type ReactNode, useState } from 'react';

import { cn } from '@/lib/utils';

/**
 * Khung báo kết quả một thao tác. Thanh dưới đáy cạn hết thì gọi `onClose`; rê chuột hoặc Tab vào khung thì
 * thanh dừng. Thời gian đọc nằm ở `.feedback-bar` (prototype.css) — animation là đồng hồ duy nhất.
 */
export function FeedbackBox({
  tone,
  icon: Icon = tone === 'success' ? CircleCheck : CircleAlert,
  onClose,
  children,
}: {
  tone: 'success' | 'error';
  icon?: LucideIcon;
  onClose: () => void;
  children: ReactNode;
}) {
  return (
    <div className={cn('feedback', tone)}>
      <Icon className="mt-0.5 size-4 shrink-0" aria-hidden="true" />
      <div className="min-w-0 break-words">{children}</div>
      <button
        type="button"
        onClick={onClose}
        aria-label="Đóng thông báo"
        className="-my-0.5 -mr-1 shrink-0 self-start rounded p-1 opacity-70 transition-opacity hover:opacity-100"
      >
        <X className="size-4" aria-hidden="true" />
      </button>
      <span className="feedback-bar" aria-hidden="true" onAnimationEnd={onClose} />
    </div>
  );
}

/**
 * Lưu xong: khung xanh tự tắt. Lần lưu sau gắn lại component (mutation về `pending`) nên hiện lại từ đầu.
 * Form gắn lại theo `key` trong khi mutation nằm ở cha thì truyền `onClose={save.reset}`, nếu không khung đã
 * đóng sẽ hiện lại ở lần gắn sau.
 */
export function ActionSuccess({
  children,
  className,
  onClose,
}: {
  children: ReactNode;
  className?: string;
  onClose?: () => void;
}) {
  const [closed, setClosed] = useState(false);
  if (closed) return null;
  return (
    <div role="status" className={className}>
      <FeedbackBox
        tone="success"
        onClose={() => {
          setClosed(true);
          onClose?.();
        }}
      >
        {children}
      </FeedbackBox>
    </div>
  );
}
