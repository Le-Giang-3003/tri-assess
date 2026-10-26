import type { ReactNode } from 'react';

import { cn } from '@/lib/utils';

const COLUMNS = 'ABCDEFGHJKLM'.split('');
const ROWS = ['1', '2', '3', '4', '5', '6', '7', '8'];

/**
 * Khung neatline của một tờ đo: viền kép, vạch lưới và nhãn ô lưới ở mép (A–M, 1–8).
 * Nhãn ô lưới chỉ là hệ toạ độ đọc bằng mắt; trình đọc màn hình bỏ qua.
 */
export function SheetFrame({
  children,
  className,
  innerClassName,
}: {
  children: ReactNode;
  className?: string;
  innerClassName?: string;
}) {
  return (
    <div className={cn('bg-background relative flex flex-col p-3 sm:p-5', className)}>
      <div aria-hidden="true" className="pointer-events-none absolute inset-0 hidden sm:block">
        <div className="absolute inset-x-5 top-0 flex h-5 items-center justify-around">
          {COLUMNS.map((c) => (
            <span key={c} className="figures text-subtle text-[10px] leading-none">
              {c}
            </span>
          ))}
        </div>
        <div className="absolute inset-x-5 bottom-0 flex h-5 items-center justify-around">
          {COLUMNS.map((c) => (
            <span key={c} className="figures text-subtle text-[10px] leading-none">
              {c}
            </span>
          ))}
        </div>
        <div className="absolute inset-y-5 left-0 flex w-5 flex-col items-center justify-around">
          {ROWS.map((r) => (
            <span key={r} className="figures text-subtle text-[10px] leading-none">
              {r}
            </span>
          ))}
        </div>
        <div className="absolute inset-y-5 right-0 flex w-5 flex-col items-center justify-around">
          {ROWS.map((r) => (
            <span key={r} className="figures text-subtle text-[10px] leading-none">
              {r}
            </span>
          ))}
        </div>
      </div>
      {/* Viền kép: nét mảnh ngoài + nét đậm trong, như neatline của tờ bản đồ. */}
      <div className="border-rule flex flex-1 flex-col border p-[3px]">
        <div className={cn('border-foreground/80 relative flex-1 border-[1.5px]', innerClassName)}>
          {children}
        </div>
      </div>
    </div>
  );
}
