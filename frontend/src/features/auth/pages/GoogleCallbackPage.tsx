import { LoaderCircle } from 'lucide-react';
import { useEffect, useRef, useState } from 'react';
import { Link, useSearchParams } from 'react-router';

import { ProblemNotice } from '@/components/common/ProblemNotice';
import { Button } from '@/components/ui/button';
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
      <AuthLayout>
        <div className="login-panel" role="status" aria-live="polite" aria-busy="true">
          <div className="login-panel-heading">
            <LoaderCircle className="mb-4 size-6 animate-spin" aria-hidden="true" />
            <h1>Đang hoàn tất đăng nhập</h1>
            <p>Vui lòng chờ trong khi TriAssess xác thực tài khoản Google của bạn.</p>
          </div>
        </div>
      </AuthLayout>
    );
  }

  return (
    <AuthLayout>
      <div className="login-panel space-y-5">
        <div className="login-panel-heading">
          <h1>Chưa đăng nhập được</h1>
        </div>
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
              ACCOUNT_INACTIVE: 'Tài khoản đã bị vô hiệu hoá. Liên hệ Admin nếu đây là nhầm lẫn.',
            }}
          />
        )}
        <Button asChild className="login-primary-button">
          <Link to={ROUTES.login} replace>
            Về trang đăng nhập
          </Link>
        </Button>
      </div>
    </AuthLayout>
  );
}
