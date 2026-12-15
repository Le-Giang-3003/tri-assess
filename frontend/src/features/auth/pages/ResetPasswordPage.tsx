import { zodResolver } from '@hookform/resolvers/zod';
import { CircleCheck, LoaderCircle } from 'lucide-react';
import { useForm } from 'react-hook-form';
import { Link, useSearchParams } from 'react-router';
import { z } from 'zod';

import { ProblemNotice } from '@/components/common/ProblemNotice';
import { Button } from '@/components/ui/button';
import { Label } from '@/components/ui/label';
import { ROUTES } from '@/constants/routes';

import { usePasswordPolicy, useResetPassword } from '../api/auth-api';
import { AuthLayout } from '../components/AuthLayout';
import { PasswordInput } from '../components/PasswordInput';
import { newPasswordField, passwordHint } from '../validation';

const makeSchema = (minLength?: number) =>
  z
    .object({
      newPassword: newPasswordField(minLength),
      confirm: z.string(),
    })
    .refine((v) => v.newPassword === v.confirm, {
      path: ['confirm'],
      message: 'Hai lần nhập không khớp.',
    });
type Values = z.infer<ReturnType<typeof makeSchema>>;

/** Route `/auth/reset-password?token=…` — FR-AUTH-05: đặt mật khẩu mới từ link trong email. */
export default function ResetPasswordPage() {
  const [params] = useSearchParams();
  const token = params.get('token');
  const reset = useResetPassword();
  const minLength = usePasswordPolicy().data?.minLength;
  const form = useForm<Values>({
    resolver: zodResolver(makeSchema(minLength)),
    defaultValues: { newPassword: '', confirm: '' },
  });
  const errors = form.formState.errors;
  const serverErrors = reset.error?.problem.errors?.newPassword;

  return (
    <AuthLayout>
      <div className="login-panel space-y-6">
        <div className="space-y-1.5">
          <h1 className="text-3xl font-semibold tracking-tight">Đặt lại mật khẩu</h1>
          <p className="text-muted-foreground text-sm">
            Mật khẩu dự phòng — chỉ dùng khi không đăng nhập được bằng Google.
          </p>
        </div>

        {reset.isSuccess ? (
          <div className="space-y-4">
            <div role="status" className="bg-muted flex gap-2.5 rounded-md px-3 py-3 text-sm">
              <CircleCheck className="mt-0.5 size-4 shrink-0" aria-hidden="true" />
              <p>Đã đặt mật khẩu mới. Mọi phiên đăng nhập cũ đã bị đăng xuất.</p>
            </div>
            <Link
              to={ROUTES.login}
              replace
              className="login-primary-button inline-flex items-center justify-center"
            >
              Đăng nhập
            </Link>
          </div>
        ) : !token ? (
          <div
            role="alert"
            className="border-destructive/40 space-y-2 rounded-md border px-3 py-3 text-sm"
          >
            <p>Liên kết thiếu mã đặt lại. Hãy mở đúng liên kết trong email.</p>
            <Link to={ROUTES.login} className="underline">
              Về trang đăng nhập
            </Link>
          </div>
        ) : (
          <form
            noValidate
            className="space-y-4"
            onSubmit={(e) =>
              void form.handleSubmit(({ newPassword }) => reset.mutate({ token, newPassword }))(e)
            }
          >
            <div className="space-y-1.5">
              <Label htmlFor="new-password">Mật khẩu mới</Label>
              <PasswordInput
                id="new-password"
                type="password"
                autoComplete="new-password"
                className="login-input"
                aria-invalid={!!errors.newPassword || !!serverErrors}
                aria-describedby={`new-password-hint${errors.newPassword || serverErrors ? ' new-password-error' : ''}`}
                {...form.register('newPassword')}
              />
              <p id="new-password-hint" className="text-muted-foreground text-xs">
                {passwordHint(minLength)}
              </p>
              {(errors.newPassword?.message ?? serverErrors?.[0]) && (
                <p className="text-destructive text-xs">
                  {errors.newPassword?.message ?? serverErrors?.[0]}
                </p>
              )}
            </div>
            <div className="space-y-1.5">
              <Label htmlFor="confirm-password">Nhập lại mật khẩu mới</Label>
              <PasswordInput
                id="confirm-password"
                type="password"
                autoComplete="new-password"
                className="login-input"
                aria-invalid={!!errors.confirm}
                aria-describedby={errors.confirm ? 'confirm-password-error' : undefined}
                {...form.register('confirm')}
              />
              {errors.confirm && (
                <p id="confirm-password-error" className="text-destructive text-xs">
                  {errors.confirm.message}
                </p>
              )}
            </div>
            {reset.error && reset.error.code !== 'VALIDATION_FAILED' && (
              <ProblemNotice
                error={reset.error}
                messages={{
                  // Cố ý không phân biệt sai / hết hạn / đã dùng (FR-AUTH-05).
                  RESET_TOKEN_INVALID:
                    'Liên kết không còn hiệu lực. Hãy xin liên kết mới ở trang đăng nhập.',
                }}
              />
            )}
            <Button
              type="submit"
              disabled={reset.isPending}
              className="login-primary-button"
              aria-busy={reset.isPending}
            >
              {reset.isPending && <LoaderCircle className="animate-spin" aria-hidden="true" />}
              Đặt mật khẩu mới
            </Button>
          </form>
        )}
        {!reset.isSuccess && (
          <Link to={`${ROUTES.login}?mode=forgot`} className="login-text-button inline-flex">
            Xin liên kết đặt lại mới
          </Link>
        )}
      </div>
    </AuthLayout>
  );
}
