import { LoaderCircle } from 'lucide-react';
import type { ComponentProps } from 'react';

import { cn } from '@/lib/utils';

import { FillButton } from './FillButton';

/**
 * Nút gửi file, tự thành thanh tiến trình trong lúc gửi. `sent` lấy từ `useUploadProgress`. Gửi đủ
 * byte chưa phải là xong: server còn xử lý, nên từ đó nút chỉ báo đang xử lý chứ không ghi 100%.
 */
export function UploadButton({
  pending,
  sent,
  disabled,
  className,
  children,
  ...props
}: Omit<ComponentProps<typeof FillButton>, 'fill' | 'fillMs'> & {
  pending: boolean;
  sent: number;
}) {
  const sending = sent < 1;
  return (
    <>
      <FillButton
        {...props}
        disabled={pending || disabled}
        fill={pending ? sent : 0}
        fillMs={pending ? 300 : 0}
        // Đang gửi thì không làm mờ như nút bị khoá: phần trăm phải đọc được.
        className={cn(pending && 'disabled:opacity-100', className)}
      >
        {pending ? (
          <>
            <LoaderCircle className="animate-spin" aria-hidden="true" />
            {sending ? (
              <>
                Đang gửi <span className="figures">{Math.floor(sent * 100)}%</span>
              </>
            ) : (
              'Đang xử lý…'
            )}
          </>
        ) : (
          children
        )}
      </FillButton>
      {/* Chỉ đọc lúc đổi giai đoạn, không đọc từng phần trăm. */}
      <span role="status" className="sr-only">
        {pending && (sending ? 'Đang gửi file' : 'Đã gửi xong, đang xử lý')}
      </span>
    </>
  );
}
