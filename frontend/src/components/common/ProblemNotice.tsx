import { CircleAlert } from 'lucide-react';
import type { ReactNode } from 'react';

import { ApiError, toApiError } from '@/lib/problem-details';
import { cn } from '@/lib/utils';

/** Thông điệp riêng cho mã lỗi dùng chung — mỗi mã 403 nói một điều khác (README §4.3). */
const COMMON_MESSAGES: Record<string, string> = {
  FORBIDDEN_ROLE: 'Bạn không có quyền truy cập chức năng này.',
  FORBIDDEN_ASSIGNMENT: 'Bạn không được phân công cho nhóm/lượt này.',
  FORBIDDEN_BEFORE_JUDGMENT_LOCK: 'Nội dung này mở sau khi hội đồng khoá đánh giá.',
  RATE_LIMITED: 'Bạn thao tác quá nhanh. Đợi một lát rồi thử lại.',
  NETWORK_ERROR: 'Không kết nối được máy chủ. Kiểm tra kết nối mạng rồi thử lại.',
};

/** Một lỗi API hiển thị trong dòng: thông điệp, mã, và traceId để báo backend. */
export function ProblemNotice({
  error,
  messages,
  action,
  className,
}: {
  error: unknown;
  messages?: Record<string, ReactNode>;
  action?: ReactNode;
  className?: string;
}) {
  const apiError = error instanceof ApiError ? error : toApiError(error);
  const { code, title, detail, traceId } = apiError.problem;
  const message = messages?.[code] ?? COMMON_MESSAGES[code] ?? detail ?? title;
  return (
    <div
      role="alert"
      className={cn(
        'border-destructive/40 flex gap-2.5 rounded-md border px-3 py-2.5 text-sm',
        className,
      )}
    >
      <CircleAlert className="text-destructive mt-0.5 size-4 shrink-0" aria-hidden="true" />
      <div className="min-w-0 space-y-1">
        <p className="text-foreground">{message}</p>
        <p className="figures text-muted-foreground text-xs">
          {code}
          {traceId && (
            <>
              {' · '}
              <span className="whitespace-nowrap">trace {traceId}</span>
            </>
          )}
        </p>
        {action}
      </div>
    </div>
  );
}

/** Hành động kèm theo một lỗi đọc dữ liệu. */
export function RetryButton({ onRetry, what }: { onRetry: () => void; what?: string }) {
  return (
    <button
      type="button"
      onClick={onRetry}
      className="text-sm underline underline-offset-2 hover:no-underline"
    >
      Thử lại
      {/* Nhiều nút "Thử lại" trên một trang: trình đọc màn hình cần biết nút nào thử lại cái gì. */}
      {what && <span className="sr-only"> — {what}</span>}
    </button>
  );
}
