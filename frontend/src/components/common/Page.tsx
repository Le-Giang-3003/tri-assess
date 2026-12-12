import type { UseQueryResult } from '@tanstack/react-query';
import { ChevronLeft } from 'lucide-react';
import type { ReactNode } from 'react';
import { Link } from 'react-router';

import { cn } from '@/lib/utils';

import { ProblemNotice, RetryButton } from './ProblemNotice';

/**
 * Khung một màn sau đăng nhập: tiêu đề trang, một câu nói màn này để làm gì, hành động bên phải.
 * `back` là đường về màn cha (danh sách → chi tiết), luôn có chữ.
 */
export function Page({
  title,
  description,
  actions,
  back,
  width = 'wide',
  className,
  children,
}: {
  title: ReactNode;
  description?: ReactNode;
  actions?: ReactNode;
  back?: { to: string; label: string };
  width?: 'wide' | 'narrow';
  className?: string;
  children: ReactNode;
}) {
  return (
    <div
      className={cn(
        'mx-auto px-4 pt-8 pb-16 sm:px-8 lg:px-10',
        width === 'wide' ? 'max-w-[1400px]' : 'max-w-[1100px]',
        className,
      )}
    >
      {back && (
        <Link
          to={back.to}
          className="text-muted-foreground hover:text-foreground mb-3 -ml-1 inline-flex items-center gap-1 text-sm"
        >
          <ChevronLeft className="size-4" aria-hidden="true" />
          {back.label}
        </Link>
      )}
      <div className="page-heading flex flex-wrap items-end justify-between gap-x-8 gap-y-4">
        <div className="min-w-0">
          <h1
            tabIndex={-1}
            className="text-heading text-3xl font-bold tracking-tight text-balance outline-none"
          >
            {title}
          </h1>
          {description && (
            <p className="text-muted-foreground mt-2 max-w-[64ch] text-base">{description}</p>
          )}
        </div>
        {actions && <div className="flex flex-wrap items-center gap-2">{actions}</div>}
      </div>
      <div className="page-body mt-10">{children}</div>
    </div>
  );
}

/** Khung skeleton: vài thanh nước xám nhạt nhấp nháy. */
export function Skeleton({ rows = 4, className }: { rows?: number; className?: string }) {
  return (
    <div className={cn('space-y-3', className)} aria-busy="true">
      {Array.from({ length: rows }, (_, i) => (
        <span key={i} className="bg-muted block h-3 w-full animate-pulse rounded" />
      ))}
    </div>
  );
}

/**
 * Ba trạng thái của một query trong cùng một hình: lỗi (kèm "Thử lại"), đang tải, có dữ liệu.
 * `messages` đổi thông điệp theo mã lỗi riêng của endpoint.
 */
export function Loaded<T>({
  query,
  rows,
  messages,
  waiting,
  children,
}: {
  query: Pick<UseQueryResult<T>, 'data' | 'error' | 'refetch'>;
  rows?: number;
  messages?: Record<string, ReactNode>;
  /** Mã lỗi mà ở đây nghĩa là "chưa mở" — xem `ProblemNotice`. */
  waiting?: string[];
  children: (data: T) => ReactNode;
}) {
  if (query.error) {
    return (
      <ProblemNotice
        error={query.error}
        messages={messages}
        waiting={waiting}
        action={<RetryButton onRetry={() => void query.refetch()} />}
      />
    );
  }
  if (query.data === undefined) return <Skeleton rows={rows} />;
  return <>{children(query.data)}</>;
}
