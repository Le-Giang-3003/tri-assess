import type { LucideIcon } from 'lucide-react';
import type { ReactNode } from 'react';

import { cn } from '@/lib/utils';

/** Giá trị trống vẫn hiện thành chữ — người xem biết là "không có", không phải "chưa tải". */
export function Missing({ children = 'Chưa có' }: { children?: ReactNode }) {
  return <span className="text-muted-foreground">{children}</span>;
}

/** Một dòng nhãn → giá trị của danh sách thuộc tính kẻ tóc. Đặt trong `<dl className="border-t">`. */
export function Row({ label, children }: { label: ReactNode; children: ReactNode }) {
  return (
    <div className="border-border grid grid-cols-1 gap-x-6 gap-y-0.5 border-b py-2.5 sm:grid-cols-[11rem_1fr]">
      <dt className="text-muted-foreground text-sm">{label}</dt>
      <dd className="min-w-0 text-sm break-words">{children}</dd>
    </div>
  );
}

/**
 * Nhãn trạng thái: chữ trung tính trong khung kẻ tóc (DESIGN.md — trạng thái luôn là chữ, không mã
 * hoá bằng màu). `tone="strong"` cho trạng thái người xem cần chú ý (mực đặc); `"alert"` chỉ cho
 * lỗi hoặc mâu thuẫn (The Red Means Wrong Rule).
 */
export function StatusTag({
  children,
  tone = 'neutral',
  className,
}: {
  children: ReactNode;
  tone?: 'neutral' | 'strong' | 'alert';
  className?: string;
}) {
  return (
    <span
      className={cn(
        'tag',
        tone === 'strong' && 'strong',
        tone === 'alert' && 'alert',
        className,
      )}
    >
      {children}
    </span>
  );
}

/** Ghi chú trong dòng trên nền nước cam ấm (thông tin, không phải lỗi). */
export function Note({
  icon: Icon,
  children,
  className,
}: {
  icon?: LucideIcon;
  children: ReactNode;
  className?: string;
}) {
  return (
    <div className={cn('note', className)}>
      {Icon && <Icon className="lucide" aria-hidden="true" />}
      <div className="min-w-0">{children}</div>
    </div>
  );
}
