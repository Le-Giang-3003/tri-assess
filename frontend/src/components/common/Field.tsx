import { type ComponentProps, forwardRef, type ReactNode, useId } from 'react';

import { Hint } from '@/components/common/Hint';
import { Label } from '@/components/ui/label';
import { cn } from '@/lib/utils';

// Cùng hình với Input của shadcn (viền ô nhập, bo 0.375rem) để select / textarea gốc không lạc giọng.
const control =
  'border-input w-full min-w-0 rounded-lg border bg-transparent px-2.5 text-sm outline-none disabled:cursor-not-allowed disabled:opacity-60 aria-invalid:border-destructive dark:bg-input/30';

export const Select = forwardRef<HTMLSelectElement, ComponentProps<'select'>>(function Select(
  { className, ...props },
  ref,
) {
  // Danh sách option do trình duyệt vẽ, nền trong suốt của ô chọn không áp được lên nó: chữ sáng của chế độ
  // tối rơi vào nền trắng nên bạc màu. Đặt nền và chữ riêng cho từng option từ token của popover.
  return (
    <select
      ref={ref}
      className={cn(
        control,
        '[&_option]:bg-popover [&_option]:text-popover-foreground h-9 pr-8',
        className,
      )}
      {...props}
    />
  );
});

export const Textarea = forwardRef<HTMLTextAreaElement, ComponentProps<'textarea'>>(
  function Textarea({ className, rows = 3, ...props }, ref) {
    return <textarea ref={ref} rows={rows} className={cn(control, 'py-2', className)} {...props} />;
  },
);

/**
 * Nhãn + ô nhập + gợi ý + lỗi, nối bằng `aria-describedby`. `children` nhận `id` và các thuộc tính
 * aria để gắn vào đúng ô nhập (Input, Select, Textarea).
 */
export function Field({
  label,
  hint,
  error,
  className,
  children,
}: {
  label: ReactNode;
  hint?: ReactNode;
  error?: string;
  className?: string;
  children: (props: {
    id: string;
    'aria-invalid': boolean;
    'aria-describedby'?: string;
  }) => ReactNode;
}) {
  const id = useId();
  const describedBy =
    [hint && `${id}-hint`, error && `${id}-error`].filter(Boolean).join(' ') || undefined;
  return (
    <div className={cn('min-w-0 space-y-1.5', className)}>
      <div className="flex items-center gap-1.5">
        <Label htmlFor={id}>{label}</Label>
        {hint && (
          <>
            <Hint>{hint}</Hint>
            {/* Không đặt sau ô nhập: `space-y` sẽ chừa 6px dưới ô, nút cùng hàng bị tụt xuống. */}
            <span id={`${id}-hint`} className="sr-only">
              {hint}
            </span>
          </>
        )}
      </div>
      {children({ id, 'aria-invalid': !!error, 'aria-describedby': describedBy })}
      {error && (
        <p id={`${id}-error`} className="text-destructive text-xs">
          {error}
        </p>
      )}
    </div>
  );
}

/** Ô đánh dấu có chữ — mực đặc khi chọn, cùng kiểu với lựa chọn nghiên cứu ở SCR-04. */
export function Checkbox({
  label,
  className,
  ...props
}: Omit<ComponentProps<'input'>, 'type'> & { label: ReactNode }) {
  return (
    <label className={cn('flex cursor-pointer items-start gap-2.5 text-sm', className)}>
      <input type="checkbox" className="accent-foreground mt-0.5 size-4 shrink-0" {...props} />
      <span>{label}</span>
    </label>
  );
}
