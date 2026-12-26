import { CircleAlert, Clock, KeyRound, type LucideIcon, ShieldX } from 'lucide-react';
import { type ReactNode, useState } from 'react';

import { ApiError, toApiError } from '@/lib/problem-details';
import { cn } from '@/lib/utils';

import { FeedbackBox } from './ActionFeedback';
import { Hint } from './Hint';

/** Thông điệp riêng cho mã lỗi dùng chung — mỗi mã 403 nói một điều khác (README §4.3). */
const COMMON_MESSAGES: Record<string, string> = {
  FORBIDDEN_ROLE: 'Tài khoản của bạn không có vai trò được dùng chức năng này.',
  FORBIDDEN_ASSIGNMENT: 'Bạn không được phân công cho nhóm hoặc lượt này.',
  FORBIDDEN_BEFORE_JUDGMENT_LOCK: 'Nội dung này đang được che và sẽ mở khi hội đồng khoá đánh giá.',
  RATE_LIMITED: 'Bạn thao tác quá nhanh. Đợi một lát rồi thử lại.',
  NETWORK_ERROR: 'Không kết nối được máy chủ. Kiểm tra kết nối mạng rồi thử lại.',
};

/** Ba mã 403 có ba hình và ba bước tiếp theo khác nhau — người dùng phải hiểu vì sao bị chặn (Principle 3). */
const FORBIDDEN: Record<string, { icon: LucideIcon; next?: string }> = {
  FORBIDDEN_ROLE: { icon: ShieldX, next: 'Cần quyền này? Liên hệ Admin để được cấp vai trò.' },
  FORBIDDEN_ASSIGNMENT: {
    icon: KeyRound,
    next: 'Phân công do Program Manager quản lý — liên hệ PM nếu bạn nghĩ đây là nhầm lẫn.',
  },
};

/** Mã không phải lỗi mà là "chưa tới lúc": hiện như ghi chú trung tính, không đỏ, không mã/trace. */
const WAITING_CODES = ['FORBIDDEN_BEFORE_JUDGMENT_LOCK'];

/**
 * Một lỗi API hiển thị trong dòng: thông điệp người dùng đọc được, kèm mã và traceId CHỈ khi lỗi
 * đến từ phía hệ thống (5xx) — lúc đó không có việc gì người dùng tự làm được ngoài báo lại.
 * `waiting` liệt kê thêm mã mà ở chỗ gọi nghĩa là "chưa mở" (ví dụ `NOT_FOUND` của bộ minh chứng
 * trước khi PM công bố lịch) — hiện trung tính thay vì như lỗi.
 * `flash` cho lỗi của một THAO TÁC (lưu, thêm, xoá…): khung đỏ nói rõ lý do, hết thanh thì thu về dấu đỏ.
 * ĐỪNG đặt cho lỗi đọc dữ liệu — chỗ đó giữ dấu đỏ kèm "Thử lại".
 */
export function ProblemNotice({
  error,
  messages,
  waiting,
  flash,
  action,
  className,
}: {
  error: unknown;
  messages?: Record<string, ReactNode>;
  waiting?: string[];
  flash?: boolean;
  action?: ReactNode;
  className?: string;
}) {
  // Nhớ LỖI đã đóng chứ không nhớ cờ: lỗi mới đến cùng chỗ thì khung mở lại.
  const [closedError, setClosedError] = useState<unknown>(null);
  const apiError = error instanceof ApiError ? error : toApiError(error);
  const { code, title, detail, traceId, status } = apiError.problem;
  const message = messages?.[code] ?? COMMON_MESSAGES[code] ?? detail ?? title;

  if (WAITING_CODES.includes(code) || waiting?.includes(code)) {
    return (
      <div role="status" className={cn('inline-flex items-center gap-2', className)}>
        <span className="sr-only">{message}</span>
        <Hint icon={Clock} ariaLabel="Thông báo trạng thái">
          {message}
        </Hint>
      </div>
    );
  }

  const forbidden = FORBIDDEN[code];
  const Icon = forbidden?.icon ?? CircleAlert;
  const body = (
    <div className="space-y-1">
      <p>{message}</p>
      {forbidden?.next && <p>{forbidden.next}</p>}
      {(status >= 500 || code === 'INTERNAL_ERROR') && (
        <p className="figures break-all">
          {code}
          {traceId && <> · trace {traceId}</>}
        </p>
      )}
    </div>
  );

  if (flash && closedError !== error) {
    return (
      <div role="alert" className={cn('flex flex-wrap items-center gap-2', className)}>
        <FeedbackBox tone="error" icon={Icon} onClose={() => setClosedError(error)}>
          {body}
        </FeedbackBox>
        {action}
      </div>
    );
  }

  return (
    // Khung đã đọc lỗi này rồi, thu gọn mà còn `alert` thì trình đọc màn hình đọc lại lần nữa.
    <div
      role={flash ? undefined : 'alert'}
      className={cn('inline-flex items-center gap-2', className)}
    >
      <span className="sr-only">{message}</span>
      <Hint icon={Icon} tone="error" ariaLabel="Xem chi tiết lỗi">
        {body}
      </Hint>
      {action}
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
