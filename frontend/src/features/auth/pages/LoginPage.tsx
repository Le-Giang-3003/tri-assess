import './login.css';

import { ChevronDown, Info } from 'lucide-react';
import { useState } from 'react';
import { useSearchParams } from 'react-router';

import { ProblemNotice } from '@/components/common/ProblemNotice';
import type { ApiError } from '@/lib/problem-details';
import { useSession } from '@/stores/session';

import { startGoogleSignIn } from '../api/auth-api';
import { AuthLayout } from '../components/AuthLayout';
import { ForgotPasswordForm } from '../components/ForgotPasswordForm';
import { GoogleSignInButton } from '../components/GoogleSignInButton';
import { PasswordSignInForm } from '../components/PasswordSignInForm';
import { SeasonalEffect } from '../components/SeasonalEffect';
import { useLandAfterSignIn } from '../hooks/useLandAfterSignIn';

/** SCR-01 · Login presentation; authentication and landing rules stay in existing hooks. */
export default function LoginPage() {
  const land = useLandAfterSignIn();
  const [endedReason] = useState(() => useSession.getState().consumeEndedReason());
  const [googlePending, setGooglePending] = useState(false);
  const [googleError, setGoogleError] = useState<ApiError | null>(null);
  const [params] = useSearchParams();
  const [mode, setMode] = useState<'password' | 'forgot'>(
    params.get('mode') === 'forgot' ? 'forgot' : 'password',
  );
  // Mặc định chỉ hiện Google; form mật khẩu là đường dự phòng nên thu vào phần sổ xuống.
  const [showPassword, setShowPassword] = useState(false);

  const signInWithGoogle = async () => {
    setGoogleError(null);
    setGooglePending(true);
    try {
      await startGoogleSignIn();
    } catch (error) {
      setGoogleError(error as ApiError);
      setGooglePending(false);
      // Thông báo lỗi bảo dùng mật khẩu "bên dưới" — nên mở sẵn form đó.
      setShowPassword(true);
    }
  };

  return (
    <AuthLayout backdrop={<SeasonalEffect />}>
      <div className="login-panel">
        <div className="login-panel-heading">
          <h1>{mode === 'forgot' ? 'Quên mật khẩu?' : 'Đăng nhập'}</h1>
          {mode === 'forgot' && <p>Khôi phục quyền truy cập tài khoản của bạn.</p>}
        </div>

        {endedReason && (
          <div role="status" className="note" aria-live="polite">
            <Info className="lucide shrink-0" aria-hidden="true" />
            <p className="text-sm">{endedReason}</p>
          </div>
        )}

        {mode === 'forgot' ? (
          <ForgotPasswordForm
            onBack={() => {
              setMode('password');
              setShowPassword(true);
            }}
          />
        ) : (
          <div className="login-options">
            <div className="space-y-2">
              <GoogleSignInButton pending={googlePending} onClick={() => void signInWithGoogle()} />
              <p className="login-google-hint">Sử dụng tài khoản Google Workspace của bạn.</p>

              {googleError && (
                <ProblemNotice
                  error={googleError}
                  messages={{
                    REDIRECT_URI_NOT_ALLOWED:
                      'Địa chỉ quay về của trang này chưa được backend cho phép. Hãy dùng tài khoản khẩn cấp bên dưới.',
                    UNAUTHORIZED:
                      'Chưa cấu hình Google Client ID trên môi trường local. Hãy dùng mật khẩu dự phòng bên dưới.',
                  }}
                />
              )}
            </div>

            {/* Form tài khoản quản trị / khẩn cấp */}
            <details
              className="login-more"
              open={showPassword}
              onToggle={(e) => setShowPassword(e.currentTarget.open)}
            >
              <summary className="login-divider">
                <span className="login-more-label">
                  Chọn đăng nhập bằng phương thức khác
                  <ChevronDown className="login-more-chevron" aria-hidden="true" />
                </span>
              </summary>
              <div className="login-more-body">
                <PasswordSignInForm onSignedIn={land} onForgot={() => setMode('forgot')} />
              </div>
            </details>

            <p className="login-privacy">
              Tìm hiểu cách TriAssess xử lý dữ liệu trong{' '}
              <a href="/privacy-notice">thông báo quyền riêng tư</a>.
            </p>
          </div>
        )}
      </div>
    </AuthLayout>
  );
}
