import { useEffect, useRef } from 'react';

import { cn } from '@/lib/utils';

/**
 * Ô tích tổng cho danh sách tích chọn nhiều: tích khi đã chọn hết, gạch ngang khi chọn một phần,
 * bấm một lần để chọn tất cả (hoặc bỏ tất cả nếu đã chọn hết). `total` là số mục CHỌN ĐƯỢC (mục khoá
 * hay bị ẩn không tính), `selected` là số mục đang chọn trong số đó.
 */
export function SelectAllCheckbox({
  total,
  selected,
  onSelectAll,
  onClear,
  className,
}: {
  total: number;
  selected: number;
  onSelectAll: () => void;
  onClear: () => void;
  className?: string;
}) {
  const ref = useRef<HTMLInputElement>(null);
  const all = total > 0 && selected >= total;
  const some = selected > 0 && !all;
  const label = all ? 'Bỏ chọn tất cả' : 'Chọn tất cả';

  // `indeterminate` chỉ đặt được bằng thuộc tính DOM, không có attribute HTML.
  useEffect(() => {
    if (ref.current) ref.current.indeterminate = some;
  }, [some]);

  return (
    <input
      ref={ref}
      type="checkbox"
      checked={all}
      disabled={total === 0}
      onChange={() => (all ? onClear() : onSelectAll())}
      aria-label={label}
      title={label}
      className={cn('accent-foreground size-4', className)}
    />
  );
}
