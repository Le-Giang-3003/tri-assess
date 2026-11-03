import { LoaderCircle } from 'lucide-react';
import { useEffect, useRef, useState } from 'react';
import { Link, useSearchParams } from 'react-router';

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
      <div className="relative flex min-h-svh w-full flex-col items-center justify-center overflow-hidden bg-[#FFF8F3] px-4 font-sans">
        <div
          className="pointer-events-none absolute size-[500px] rounded-full bg-[#FED7AA]/35 blur-[120px]"
          aria-hidden="true"
        />
        <div className="relative z-10 flex flex-col items-center text-center space-y-4">
          <div className="flex size-14 items-center justify-center rounded-2xl bg-[#FA6400] shadow-lg shadow-orange-500/25">
            <svg viewBox="0 0 48 48" className="size-8 text-white" aria-hidden="true">
              <path d="M22.24 4.33 L2.00 40.55 L22.24 28.48 Z" fill="#FFFFFF" />
              <path d="M3.64 43.67 L44.36 43.67 L24.00 31.53 Z" fill="#FFFFFF" opacity="0.85" />
              <path d="M46.00 40.55 L25.76 4.33 L25.76 28.48 Z" fill="#FFFFFF" opacity="0.95" />
            </svg>
          </div>
          <div className="space-y-1.5">
            <h2 className="text-xl font-bold tracking-tight text-[#0F172A] flex items-center justify-center gap-2">
              <LoaderCircle className="size-5 animate-spin text-[#FA6400]" aria-hidden="true" />
              Đang hoàn tất đăng nhập
            </h2>
            <p className="text-xs sm:text-sm font-medium text-slate-500">
              Đang đồng bộ phiên làm việc của bạn với TriAssess…
            </p>
          </div>
        </div>
      </div>
    );
  }

  return (
    <AuthLayout>
      <div className="w-full max-w-[450px] rounded-[32px] border border-white bg-white p-8 sm:p-10 shadow-2xl shadow-orange-950/8 space-y-6">
        <h1 className="text-2xl font-bold tracking-tight text-[#0F172A]">Chưa đăng nhập được</h1>
        {outcome.kind === 'cancelled' && (
          <p className="text-sm font-medium text-slate-600">
            Google không trả về mã đăng nhập — có thể bạn đã huỷ ở bước chọn tài khoản.
          </p>
        )}
        {outcome.kind === 'state-mismatch' && (
          <p className="text-sm font-medium text-slate-600">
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
