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
  tone,
  children,
  className,
}: {
  id: string;
  title: string;
  aside?: ReactNode;
  /** Câu giải thích dài: thu thành dấu ⓘ cạnh tiêu đề thay vì chữ nhỏ. */
  hint?: ReactNode;
  /**
   * Sức nặng thị giác của khu — mặc định là khu dữ liệu thường. `action`: việc đang chờ người
   * dùng làm, vạch mở khu lấy màu hành động và viền đậm hơn. `quiet`: thông tin phụ, bỏ card đi
   * để nó không tranh chỗ với hai mức trên. Khác biệt không nằm ở riêng màu: card, viền và cỡ
   * tiêu đề cũng đổi theo.
   */
  tone?: 'action' | 'quiet';
  children: ReactNode;
  className?: string;
}) {
  return (
    <section
      id={id}
      aria-labelledby={`${id}-title`}
      className={cn('section', tone && `tone-${tone}`, className)}
    >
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
