import { LoaderCircle } from 'lucide-react';
import { useEffect, useRef, useState } from 'react';
import { Link, useSearchParams } from 'react-router';

import { ProblemNotice } from '@/components/common/ProblemNotice';
import { ROUTES } from '@/constants/routes';
import type { ApiError } from '@/lib/problem-details';
import { useSession } from '@/stores/session';

import { completeGoogleSignIn } from '../api/auth-api';
import { AuthSheet } from '../components/AuthSheet';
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

  return (
    <AuthSheet misclosed={outcome.kind !== 'pending'}>
      <div className="mx-auto w-full max-w-sm space-y-6">
        {outcome.kind === 'pending' ? (
          <div role="status" className="space-y-1.5">
            <h1 className="flex items-center gap-2.5 text-2xl font-semibold tracking-tight">
              <LoaderCircle className="size-5 animate-spin" aria-hidden="true" />
              Đang đăng nhập
            </h1>
            <p className="text-muted-foreground text-sm">
              Đang xác minh tài khoản Google với TriAssess…
            </p>
          </div>
        ) : (
          <>
            <h1 className="text-2xl font-semibold tracking-tight">Chưa đăng nhập được</h1>
            {outcome.kind === 'cancelled' && (
              <p className="text-muted-foreground text-sm">
                Google không trả về mã đăng nhập — có thể bạn đã huỷ ở bước chọn tài khoản.
              </p>
            )}
            {outcome.kind === 'state-mismatch' && (
              <p className="text-muted-foreground text-sm">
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
              className="bg-primary text-primary-foreground hover:bg-primary/90 inline-flex h-10 w-full items-center justify-center text-sm font-medium"
            >
              Về trang đăng nhập
            </Link>
          </>
        )}
      </div>
    </AuthSheet>
  );
}
