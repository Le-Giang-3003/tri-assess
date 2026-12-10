import { type LucideIcon, X } from 'lucide-react';
import { type ReactNode, useState } from 'react';

import { cn } from '@/lib/utils';

/** Giá trị trống vẫn hiện thành chữ — người xem biết là "không có", không phải "chưa tải". */
export function Missing({ children = 'Chưa có' }: { children?: ReactNode }) {
  return <span className="text-muted-foreground">{children}</span>;
}

/** Một dòng nhãn → giá trị của danh sách thuộc tính kẻ tóc. Đặt trong `<dl className="border-t">`. */
export function Row({ label, children }: { label: ReactNode; children: ReactNode }) {
  return (
    <div className="border-border grid grid-cols-1 gap-x-6 gap-y-0.5 border-b py-2.5 sm:grid-cols-[11rem_1fr]">
      <dt className="text-muted-foreground text-sm font-medium">{label}</dt>
      <dd className="min-w-0 text-sm break-words">{children}</dd>
    </div>
  );
}

/** Trạng thái tài khoản. */
export function ActiveTag({ active }: { active: boolean }) {
  return (
    <StatusTag tone={active ? 'success' : 'alert'}>
      {active ? 'Đang hoạt động' : 'Đã vô hiệu hoá'}
    </StatusTag>
  );
}

/**
 * Nhãn trạng thái: chữ luôn nói rõ nghĩa, màu chỉ phụ hoạ — `success` xong/đang bật, `info` đang
 * chạy hoặc vai, `warning` chờ người làm, `alert` lỗi hoặc mâu thuẫn, `neutral` còn lại.
 */
export function StatusTag({
  children,
  tone = 'neutral',
  className,
}: {
  children: ReactNode;
  tone?: 'neutral' | 'strong' | 'alert' | 'success' | 'info' | 'warning';
  className?: string;
}) {
  return (
    <span
      className={cn('tag', tone !== 'neutral' && tone, className)}
    >
      {children}
    </span>
  );
}

/**
 * Ghi chú trong dòng trên nền nước cam ấm (thông tin, không phải lỗi).
 * `dismissible` cho ghi chú đọc một lần là xong (biểu ngữ đầu trang): người xem tắt đi để lấy lại
 * chỗ. ĐỪNG đặt cho ghi chú trạng thái rỗng ("chưa có dữ liệu") — tắt nó chỉ còn khoảng trắng.
 */
export function Note({
  icon: Icon,
  children,
  className,
  dismissible,
}: {
  icon?: LucideIcon;
  children: ReactNode;
  className?: string;
  dismissible?: boolean;
}) {
  const [closed, setClosed] = useState(false);
  if (closed) return null;
  return (
    <div className={cn('note', className)}>
      {Icon && <Icon className="lucide" aria-hidden="true" />}
      <div className="min-w-0">{children}</div>
      {dismissible && (
        /* Mờ/rõ chứ không đổi màu chữ: `.note svg.lucide` ghim color nên mọi class text-* đều thua. */
        <button
          type="button"
          onClick={() => setClosed(true)}
          aria-label="Đóng thông báo"
          className="-my-0.5 -mr-1 ml-auto shrink-0 self-start rounded p-1 opacity-60 transition-opacity hover:opacity-100"
        >
          <X className="lucide" aria-hidden="true" />
        </button>
      )}
    </div>
  );
}
