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
        'inline-flex items-center rounded-md border px-2 py-0.5 text-xs font-medium whitespace-nowrap',
        tone === 'neutral' && 'border-border text-muted-foreground',
        tone === 'strong' && 'border-foreground bg-foreground text-background',
        tone === 'alert' && 'border-destructive/50 text-destructive',
        className,
      )}
    >
      {children}
    </span>
  );
}

/** Ghi chú trong dòng trên nền nước xám nhạt (thông tin, không phải lỗi). */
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
    <div className={cn('bg-muted flex gap-2.5 rounded-md px-3 py-2.5 text-sm', className)}>
      {Icon && <Icon className="mt-0.5 size-4 shrink-0" aria-hidden="true" />}
      <div className="min-w-0">{children}</div>
    </div>
  );
}
