import type { ReactNode } from 'react';

import { Hint } from '@/components/common/Hint';
import { cn } from '@/lib/utils';

/**
 * Một khu nội dung, mở bằng vạch mực 2px và tiêu đề căn trái — như đầu một biển chỉ dẫn.
 * `aside` là ghi chú ngắn bên phải tiêu đề (khoảng thời gian, phạm vi dữ liệu).
 */
export function Section({
  id,
  title,
  aside,
  hint,
  children,
  className,
}: {
  id: string;
  title: string;
  aside?: ReactNode;
  /** Câu giải thích dài: thu thành dấu ⓘ cạnh tiêu đề thay vì chữ nhỏ. */
  hint?: ReactNode;
  children: ReactNode;
  className?: string;
}) {
  return (
    <section id={id} aria-labelledby={`${id}-title`} className={cn('section', className)}>
      <header>
        <h2 id={`${id}-title`}>
          {title}
          {hint && <Hint className="ml-2">{hint}</Hint>}
        </h2>
        {aside && <div className="aside">{aside}</div>}
      </header>
      <div className="body">{children}</div>
    </section>
  );
}
