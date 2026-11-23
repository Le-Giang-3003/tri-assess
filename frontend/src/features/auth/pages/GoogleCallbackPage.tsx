import { LoaderCircle } from 'lucide-react';
import { useEffect, useRef, useState } from 'react';
import { Link, useSearchParams } from 'react-router';

import { BrandMark } from '@/components/common/BrandLogo';
import { ProblemNotice } from '@/components/common/ProblemNotice';
import { ROUTES } from '@/constants/routes';
import type { ApiError } from '@/lib/problem-details';
import { useSession } from '@/stores/session';

import { completeGoogleSignIn } from '../api/auth-api';
import { AuthLayout } from '../components/AuthLayout';
import { useLandAfterSignIn } from '../hooks/useLandAfterSignIn';

type Outcome =
  | { kind: 'pending' }
  | { kind: 'cancelled' }
  | { kind: 'state-mismatch' }
  | { kind: 'error'; error: ApiError };

/** Route `/auth/callback` — FR-AUTH-01 bước 2: đổi `code` của Google lấy phiên. */
export default function GoogleCallbackPage() {
  const [params] = useSearchParams();
  const land = useLandAfterSignIn();
  const code = params.get('code');
  const state = params.get('state');
  const cancelled = Boolean(params.get('error')) || !code || !state;
  const [outcome, setOutcome] = useState<Outcome>({ kind: cancelled ? 'cancelled' : 'pending' });
  // `code` chỉ đổi được một lần; StrictMode chạy effect hai lần ở dev.
  const started = useRef(false);

  useEffect(() => {
    if (started.current || cancelled || !code || !state) return;
    started.current = true;

    completeGoogleSignIn(code, state)
      .then((session) => {
        if (!session) return setOutcome({ kind: 'state-mismatch' });
        useSession.getState().setSession(session);
        land();
      })
      .catch((error: ApiError) => setOutcome({ kind: 'error', error }));
  }, [cancelled, code, state, land]);

  if (outcome.kind === 'pending') {
    return (
      <div className="dark:bg-canvas relative flex min-h-svh w-full flex-col items-center justify-center overflow-hidden bg-[#FFF8F3] px-4 font-sans">
        <div
          className="pointer-events-none absolute size-[500px] rounded-full bg-[#FED7AA]/35 blur-[120px] dark:bg-[#7C2D12]/40"
          aria-hidden="true"
        />
        <div className="relative z-10 flex flex-col items-center text-center space-y-4">
          <div className="flex size-14 items-center justify-center rounded-2xl bg-white shadow-lg shadow-orange-500/25 dark:bg-[#111827]">
            <BrandMark className="size-8" />
          </div>
          <div className="space-y-1.5">
            <h1 className="dark:text-foreground flex items-center justify-center gap-2 text-xl font-bold tracking-tight text-[#0F172A]">
              <LoaderCircle className="size-5 animate-spin text-[#FA6400]" aria-hidden="true" />
              Đang hoàn tất đăng nhập
            </h1>
            <p className="dark:text-muted-foreground text-xs font-medium text-slate-500 sm:text-sm">
              Đang đồng bộ phiên làm việc của bạn với TriAssess…
            </p>
          </div>
        </div>
      </div>
    );
  }

  return (
    <AuthLayout>
      <div className="dark:border-border dark:bg-surface w-full max-w-[450px] space-y-6 rounded-[32px] border border-white bg-white p-8 shadow-2xl shadow-orange-950/8 sm:p-10">
        <h1 className="dark:text-foreground text-2xl font-bold tracking-tight text-[#0F172A]">Chưa đăng nhập được</h1>
        {outcome.kind === 'cancelled' && (
          <p className="dark:text-muted-foreground text-sm font-medium text-slate-600">
            Google không trả về mã đăng nhập — có thể bạn đã huỷ ở bước chọn tài khoản.
          </p>
        )}
        {outcome.kind === 'state-mismatch' && (
          <p className="dark:text-muted-foreground text-sm font-medium text-slate-600">
            Phiên đăng nhập này không khớp với lần bấm "Đăng nhập bằng Google" gần nhất (hoặc đã
            được dùng). Hãy bắt đầu lại từ trang đăng nhập.
          </p>
        )}
        {outcome.kind === 'error' && (
          <ProblemNotice
            error={outcome.error}
            messages={{
              INVALID_STATE: 'Liên kết đăng nhập đã hết hạn (quá 10 phút) hoặc đã được dùng.',
              GOOGLE_EXCHANGE_FAILED:
                'Google từ chối yêu cầu, hoặc email Google của bạn chưa được xác minh.',
              ACCOUNT_NOT_PROVISIONED:
                'Tài khoản chưa được cấp quyền. Email này chưa có trong danh sách import — hãy liên hệ Program Manager.',
              ACCOUNT_INACTIVE:
                'Tài khoản đã bị vô hiệu hoá. Liên hệ Admin nếu đây là nhầm lẫn.',
            }}
          />
        )}
        <Link
          to={ROUTES.login}
          replace
          className="bg-[#FA6400] text-white hover:bg-[#EA580C] inline-flex h-11 w-full items-center justify-center rounded-xl text-sm font-bold shadow-md shadow-orange-500/20 transition-colors"
        >
          Về trang đăng nhập
        </Link>
      </div>
    </AuthLayout>
  );
}
