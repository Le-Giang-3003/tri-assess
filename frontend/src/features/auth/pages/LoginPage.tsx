import { Info } from 'lucide-react';
import { useState } from 'react';

import { ProblemNotice } from '@/components/common/ProblemNotice';
import type { ApiError } from '@/lib/problem-details';
import { useSession } from '@/stores/session';

import { startGoogleSignIn } from '../api/auth-api';
import { AuthLayout } from '../components/AuthLayout';
import { ForgotPasswordForm } from '../components/ForgotPasswordForm';
import { GoogleSignInButton } from '../components/GoogleSignInButton';
import { PasswordSignInForm } from '../components/PasswordSignInForm';
import { useLandAfterSignIn } from '../hooks/useLandAfterSignIn';

/**
 * SCR-01 · Đăng nhập hệ thống TriAssess
 * Áp dụng chuẩn thiết kế Figma:
 * - Panel phải: Thẻ trắng 500px viền 0.8px solid #000000, bo góc 14px, đổ bóng nhẹ.
 * - Tiêu đề 24px "Đăng nhập Hệ thống" + phụ đề 14px "Dành cho Sinh viên, Giảng viên, Hội đồng và Quản trị viên."
 * - Nút Google Workspace màu cam #FB923C cao 52px bo góc 10px.
 * - Vạch ngăn cách "HOẶC ĐĂNG NHẬP KHẨN CẤP".
 * - Form đăng nhập khẩn cấp tài khoản quản trị.
 * - Cam kết quy chế TriAssess ở chân thẻ.
 */
export default function LoginPage() {
  const land = useLandAfterSignIn();
  const [endedReason] = useState(() => useSession.getState().consumeEndedReason());
  const [googlePending, setGooglePending] = useState(false);
  const [googleError, setGoogleError] = useState<ApiError | null>(null);
  const [mode, setMode] = useState<'password' | 'forgot'>('password');

  const signInWithGoogle = async () => {
    setGoogleError(null);
    setGooglePending(true);
    try {
      await startGoogleSignIn();
    } catch (error) {
      setGoogleError(error as ApiError);
      setGooglePending(false);
    }
  };

  return (
    <AuthLayout>
      <div className="figma-card w-full max-w-[500px] p-7 sm:p-9 space-y-6">
        {/* Tiêu đề thẻ đăng nhập theo thông số Figma */}
        <div className="space-y-1.5">
          <h2 className="text-2xl font-semibold leading-8 tracking-tight text-black">
            Đăng nhập Hệ thống
          </h2>
          <p className="text-sm font-normal leading-6 text-black">
            Dành cho Sinh viên, Giảng viên, Hội đồng và Quản trị viên.
          </p>
        </div>

        {endedReason && (
          <div role="status" className="note" aria-live="polite">
            <Info className="lucide shrink-0" aria-hidden="true" />
            <p className="text-sm">{endedReason}</p>
          </div>
        )}

        {mode === 'forgot' ? (
          <ForgotPasswordForm onBack={() => setMode('password')} />
        ) : (
          <div className="space-y-5">
            {/* Nút đăng nhập Google Workspace (52px, nền cam #FB923C) */}
            <div className="space-y-2">
              <GoogleSignInButton pending={googlePending} onClick={() => void signInWithGoogle()} />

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

            {/* Vạch ngăn cách "HOẶC ĐĂNG NHẬP KHẨN CẤP" */}
            <div className="relative flex items-center justify-center py-1">
              <div className="w-full border-t border-black/20" />
              <span className="bg-white px-3 text-[10px] font-normal uppercase tracking-[1px] text-black whitespace-nowrap">
                Đăng nhập
              </span>
              <div className="w-full border-t border-black/20" />
            </div>

            {/* Form tài khoản quản trị / khẩn cấp */}
            <PasswordSignInForm
              onSignedIn={land}
              onForgot={() => setMode('forgot')}
            />

            {/* Điều khoản TriAssess chân thẻ */}
            <p className="pt-2 text-center text-[11px] font-normal leading-4 text-black">
              Bằng việc tiếp tục, bạn đồng ý với quy chế sử dụng TriAssess.
            </p>
          </div>
        )}
      </div>
    </AuthLayout>
  );
}
