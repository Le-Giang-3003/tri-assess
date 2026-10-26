import { cn } from '@/lib/utils';

/**
 * Bảng tên cố định của một người dùng — cùng một hình dạng ở mọi màn hình:
 * họ tên trên, email (và mã nếu có) dưới. `null` = hệ thống (job, seed).
 */
export function NamePlate({
  person,
  meta,
  className,
}: {
  person: { fullName: string; email: string } | null;
  meta?: string;
  className?: string;
}) {
  if (!person) {
    return (
      <span className={cn('text-muted-foreground block min-w-0 text-sm italic', className)}>
        Hệ thống
      </span>
    );
  }
  return (
    <span className={cn('block min-w-0', className)}>
      <span className="block truncate text-sm font-medium">{person.fullName}</span>
      <span className="text-muted-foreground block truncate text-xs">
        {person.email}
        {meta && <span className="figures"> · {meta}</span>}
      </span>
    </span>
  );
}
