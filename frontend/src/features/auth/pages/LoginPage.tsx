import { ChevronDown, Info } from 'lucide-react';
import { useCallback, useEffect, useRef, useState } from 'react';

import { ProblemNotice } from '@/components/common/ProblemNotice';
import type { ApiError } from '@/lib/problem-details';
import { cn } from '@/lib/utils';
import { useSession } from '@/stores/session';

import { startGoogleSignIn } from '../api/auth-api';
import { AuthSheet } from '../components/AuthSheet';
import { ForgotPasswordForm } from '../components/ForgotPasswordForm';
import { GoogleSignInButton } from '../components/GoogleSignInButton';
import { PasswordSignInForm } from '../components/PasswordSignInForm';
import { useLandAfterSignIn } from '../hooks/useLandAfterSignIn';

/** Sai số khép hiện bao lâu trên sơ đồ sau một lần đăng nhập lỗi. */
const MISCLOSURE_MS = 1600;

/**
 * SCR-01 · Đăng nhập — FR-AUTH-01 (Google, đường chính), FR-AUTH-04 (mật khẩu dự phòng),
 * FR-AUTH-05 (quên mật khẩu).
 */
export default function LoginPage() {
  const land = useLandAfterSignIn();
  const [endedReason] = useState(() => useSession.getState().consumeEndedReason());
  const [googlePending, setGooglePending] = useState(false);
  const [googleError, setGoogleError] = useState<ApiError | null>(null);
  const [mode, setMode] = useState<'closed' | 'password' | 'forgot'>('closed');
  const [misclosed, setMisclosed] = useState(false);
  const timer = useRef<number | undefined>(undefined);

  const showMisclosure = useCallback(() => {
    window.clearTimeout(timer.current);
    setMisclosed(true);
    timer.current = window.setTimeout(() => setMisclosed(false), MISCLOSURE_MS);
  }, []);
  useEffect(() => () => window.clearTimeout(timer.current), []);

  const signInWithGoogle = async () => {
    setGoogleError(null);
    setGooglePending(true);
    try {
      await startGoogleSignIn();
    } catch (error) {
      setGoogleError(error as ApiError);
      setGooglePending(false);
      showMisclosure();
    }
  };

  return (
    <AuthSheet misclosed={misclosed}>
      <div className="mx-auto w-full max-w-sm space-y-6">
        <div className="space-y-1.5">
          <h1 className="text-2xl font-semibold tracking-tight">Đăng nhập</h1>
          <p className="text-muted-foreground text-sm">Dùng tài khoản Google của trường.</p>
        </div>

        {endedReason && (
          <div
            role="status"
            className="border-rule bg-muted flex gap-2.5 border px-3 py-2.5 text-sm"
          >
            <Info className="mt-0.5 size-4 shrink-0" aria-hidden="true" />
            <p>{endedReason}</p>
          </div>
        )}

        {mode === 'forgot' ? (
          <ForgotPasswordForm onBack={() => setMode('password')} />
        ) : (
          <>
            <GoogleSignInButton pending={googlePending} onClick={() => void signInWithGoogle()} />
            {googleError && (
              <ProblemNotice
                error={googleError}
                messages={{
                  REDIRECT_URI_NOT_ALLOWED:
                    'Địa chỉ quay về của trang này chưa được backend cho phép. Đây là lỗi cấu hình — báo nhóm phát triển.',
                }}
              />
            )}

            <div className="border-rule border-t pt-4">
              <button
                type="button"
                aria-expanded={mode === 'password'}
                aria-controls="password-sign-in"
                onClick={() => setMode(mode === 'password' ? 'closed' : 'password')}
                className="text-muted-foreground hover:text-foreground flex w-full items-center justify-between py-1 text-sm font-medium"
              >
                Dùng mật khẩu dự phòng
                <ChevronDown
                  className={cn(
                    'size-4 transition-transform duration-200',
                    mode === 'password' && 'rotate-180',
                  )}
                  aria-hidden="true"
                />
              </button>
              {mode === 'password' && (
                <div id="password-sign-in" className="pt-4">
                  <PasswordSignInForm
                    onSignedIn={land}
                    onFailed={showMisclosure}
                    onForgot={() => setMode('forgot')}
                  />
                </div>
              )}
            </div>
          </>
        )}
      </div>
    </AuthSheet>
  );
}
