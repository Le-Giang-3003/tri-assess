import { ArrowRight, LoaderCircle } from 'lucide-react';

import { cn } from '@/lib/utils';

/** Chữ G nhiều màu theo đúng kích thước chuẩn 16x16, căn giữa chính xác tuyệt đối. */
function GoogleG() {
  return (
    <svg
      width="16"
      height="16"
      viewBox="0 0 48 48"
      className="shrink-0"
      style={{ width: '16px', height: '16px', minWidth: '16px', minHeight: '16px', display: 'block' }}
      aria-hidden="true"
    >
      <path
        fill="#EA4335"
        d="M24 9.5c3.54 0 6.71 1.22 9.21 3.6l6.85-6.85C35.9 2.38 30.47 0 24 0 14.62 0 6.51 5.38 2.56 13.22l7.98 6.19C12.43 13.72 17.74 9.5 24 9.5z"
      />
      <path
        fill="#4285F4"
        d="M46.98 24.55c0-1.57-.15-3.09-.38-4.55H24v9.02h12.94c-.58 2.96-2.26 5.48-4.78 7.18l7.73 6c4.51-4.18 7.09-10.36 7.09-17.65z"
      />
      <path
        fill="#FBBC05"
        d="M10.53 28.59c-.48-1.45-.76-2.99-.76-4.59s.27-3.14.76-4.59l-7.98-6.19C.92 16.46 0 20.12 0 24c0 3.88.92 7.54 2.56 10.78l7.97-6.19z"
      />
      <path
        fill="#34A853"
        d="M24 48c6.48 0 11.93-2.13 15.89-5.81l-7.73-6c-2.15 1.45-4.92 2.3-8.16 2.3-6.26 0-11.57-4.22-13.47-9.91l-7.98 6.19C6.51 42.62 14.62 48 24 48z"
      />
    </svg>
  );
}

/** Hành động chính của SCR-01 (BR-15: Google là đường đăng nhập chính). */
export function GoogleSignInButton({
  pending,
  onClick,
  className,
}: {
  pending: boolean;
  onClick: () => void;
  className?: string;
}) {
  return (
    <button
      type="button"
      onClick={onClick}
      disabled={pending}
      aria-busy={pending}
      style={{ height: '52px' }}
      className={cn(
        'group figma-btn-google flex w-full items-center justify-between px-4 text-white shadow-xs transition-all active:translate-y-px disabled:cursor-progress disabled:opacity-70 cursor-pointer',
        className,
      )}
    >
      <div className="flex items-center gap-3 min-w-0">
        <span
          className="flex shrink-0 items-center justify-center rounded-[4px] bg-white shadow-xs"
          style={{ width: '24px', height: '24px', minWidth: '24px', minHeight: '24px' }}
        >
          {pending ? (
            <LoaderCircle
              className="animate-spin text-[#FB923C]"
              style={{ width: '14px', height: '14px' }}
              aria-hidden="true"
            />
          ) : (
            <GoogleG />
          )}
        </span>
        <span className="text-sm font-bold tracking-tight text-white truncate">
          {pending ? 'Đang chuyển sang Google…' : 'Đăng nhập bằng Google Workspace'}
        </span>
      </div>
      <ArrowRight
        className="text-white transition-transform group-hover:translate-x-1 shrink-0"
        style={{ width: '16px', height: '16px' }}
        aria-hidden="true"
      />
    </button>
  );
}
