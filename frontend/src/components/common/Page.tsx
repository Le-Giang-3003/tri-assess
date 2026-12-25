import type { UseQueryResult } from '@tanstack/react-query';
import { ChevronLeft } from 'lucide-react';
import { type MutableRefObject, type ReactNode, useLayoutEffect, useRef } from 'react';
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

/** Khung chờ vừa rời trang, và những gì đứng cạnh nó trước khi nội dung tới. */
interface Slot {
  skeleton: HTMLElement;
  width: number;
  parent: Element;
  before: Element[];
}

/** Khung chờ của `Loaded`: ghi lại chỗ đứng ngay trước khi React gỡ nó khỏi trang. */
function LeavingSkeleton({ rows, slot }: { rows?: number; slot: MutableRefObject<Slot | null> }) {
  const ref = useRef<HTMLDivElement>(null);
  useLayoutEffect(() => {
    const skeleton = ref.current!;
    return () => {
      const parent = skeleton.parentElement!;
      const before = [...parent.children];
      slot.current = { skeleton, width: skeleton.offsetWidth, parent, before };
    };
  }, [slot]);
  return (
    <div ref={ref}>
      <Skeleton rows={rows} />
    </div>
  );
}

/**
 * Khung chờ mờ đi ngay tại chỗ trong lúc nội dung hiện lên. Thao tác thẳng trên DOM thay vì bọc thêm
 * một thẻ: nhiều màn đặt nội dung của `Loaded` làm con trực tiếp của grid, flex hay `space-y`.
 */
function handOff({ skeleton, width, parent, before }: Slot) {
  const arrived = [...parent.children].filter(
    (el) => !before.includes(el) && !el.classList.contains('handoff-out'),
  );
  if (!arrived[0]) return;
  arrived.forEach((el) => el.classList.add('handoff-in'));

  skeleton.classList.add('handoff-out');
  skeleton.style.width = `${width}px`;
  parent.insertBefore(skeleton, arrived[0]);
  window.setTimeout(() => skeleton.remove(), 240);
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
  const loading = !query.error && query.data === undefined;
  const slot = useRef<Slot | null>(null);
  useLayoutEffect(() => {
    if (loading || !slot.current) return;
    handOff(slot.current);
    slot.current = null;
  }, [loading]);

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
  if (query.data === undefined) return <LeavingSkeleton rows={rows} slot={slot} />;
  return <>{children(query.data)}</>;
}
