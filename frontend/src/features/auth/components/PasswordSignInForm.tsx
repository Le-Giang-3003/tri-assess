import { zodResolver } from '@hookform/resolvers/zod';
import { ArrowRight, Eye, EyeOff, LoaderCircle, Lock, Mail } from 'lucide-react';
import { useEffect, useState } from 'react';
import { useForm } from 'react-hook-form';
import { z } from 'zod';

import { ProblemNotice } from '@/components/common/ProblemNotice';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import { Label } from '@/components/ui/label';
import { formatTime } from '@/lib/format';

import { usePasswordSignIn } from '../api/auth-api';

const schema = z.object({
  email: z.string().email('Nhập đúng định dạng email trường.'),
  password: z.string().min(1, 'Nhập mật khẩu.'),
});
type Values = z.infer<typeof schema>;

/** Đếm ngược tới `lockoutEndAt` của `423 ACCOUNT_LOCKED`; trả số giây còn lại. */
function useSecondsUntil(until: string | null): number {
  const [now, setNow] = useState(() => Date.now());
  useEffect(() => {
    if (!until) return;
    const timer = window.setInterval(() => setNow(Date.now()), 1000);
    return () => window.clearInterval(timer);
  }, [until]);
  return until ? Math.max(0, Math.ceil((Date.parse(until) - now) / 1000)) : 0;
}

/** FR-AUTH-04 — đăng nhập bằng mật khẩu dự phòng. */
export function PasswordSignInForm({
  onSignedIn,
  onForgot,
  initialEmail,
  initialPassword,
}: {
  onSignedIn: () => void;
  onForgot: () => void;
  initialEmail?: string;
  initialPassword?: string;
}) {
  const signIn = usePasswordSignIn();
  const [showPassword, setShowPassword] = useState(false);
  const form = useForm<Values>({
    resolver: zodResolver(schema),
    defaultValues: { email: initialEmail ?? '', password: initialPassword ?? '' },
  });

  useEffect(() => {
    if (initialEmail !== undefined) form.setValue('email', initialEmail, { shouldValidate: true });
    if (initialPassword !== undefined)
      form.setValue('password', initialPassword, { shouldValidate: true });
  }, [initialEmail, initialPassword, form]);

  const lockoutEndAt =
    signIn.error?.code === 'ACCOUNT_LOCKED' ? (signIn.error.problem.lockoutEndAt as string) : null;
  const lockedSeconds = useSecondsUntil(lockoutEndAt);
  const locked = lockedSeconds > 0;

  const submit = form.handleSubmit((values) =>
    signIn.mutate(values, {
      onSuccess: onSignedIn,
      onError: () => form.resetField('password'),
    }),
  );

  return (
    <form onSubmit={(e) => void submit(e)} noValidate className="space-y-4">
      <div className="space-y-1.5">
        <Label htmlFor="email" className="login-label">
          Tài khoản
        </Label>
        <div className="relative">
          <Mail
            className="login-field-icon pointer-events-none absolute top-1/2 left-3.5 size-4 -translate-y-1/2"
            aria-hidden="true"
          />
          <Input
            id="email"
            type="email"
            placeholder="admin@fpt.edu.vn"
            autoComplete="username"
            className="login-input pr-3.5 pl-10"
            spellCheck={false}
            aria-invalid={!!form.formState.errors.email}
            aria-describedby={form.formState.errors.email ? 'email-error' : undefined}
            {...form.register('email')}
          />
        </div>
        {form.formState.errors.email && (
          <p id="email-error" className="text-destructive text-xs">
            {form.formState.errors.email.message}
          </p>
        )}
      </div>

      <div className="space-y-1.5">
        <Label htmlFor="password" className="login-label">
          Mật khẩu
        </Label>
        <div className="relative">
          <Lock
            className="login-field-icon pointer-events-none absolute top-1/2 left-3.5 size-4 -translate-y-1/2"
            aria-hidden="true"
          />
          <Input
            id="password"
            type={showPassword ? 'text' : 'password'}
            placeholder="••••••••••••"
            autoComplete="current-password"
            className="login-input pr-12 pl-10"
            aria-invalid={!!form.formState.errors.password}
            aria-describedby={form.formState.errors.password ? 'password-error' : undefined}
            {...form.register('password')}
          />
          <button
            type="button"
            onClick={() => setShowPassword(!showPassword)}
            className="login-password-toggle"
            aria-pressed={showPassword}
            aria-label={showPassword ? 'Ẩn mật khẩu' : 'Hiện mật khẩu'}
          >
            {showPassword ? (
              <EyeOff className="size-4" aria-hidden="true" />
            ) : (
              <Eye className="size-4" aria-hidden="true" />
            )}
          </button>
        </div>
        {form.formState.errors.password && (
          <p id="password-error" className="text-destructive text-xs">
            {form.formState.errors.password.message}
          </p>
        )}
      </div>

      {signIn.error && (
        <ProblemNotice
          error={signIn.error}
          messages={{
            // Server KHÔNG trả số lần thử còn lại và cũng không nói tài khoản có tồn tại hay không
            // (docs/api/auth.md: "không tự đoán thêm"). Thời gian khoá chỉ biết qua `lockoutEndAt`
            // của 423, nên ở đây không nêu con số nào — chỉ nhắc đúng ngưỡng 5 lần đã ghi trong hợp đồng.
            INVALID_CREDENTIALS:
              'Email hoặc mật khẩu không đúng. Sai 5 lần liên tiếp thì tài khoản bị tạm khoá.',
            ACCOUNT_LOCKED: locked
              ? `Sai mật khẩu quá 5 lần. Tài khoản tạm khoá tới ${formatTime(lockoutEndAt!)} — còn ${Math.floor(lockedSeconds / 60)}:${String(lockedSeconds % 60).padStart(2, '0')}.`
              : 'Đã hết thời gian khoá tạm. Bạn có thể đăng nhập lại.',
          }}
        />
      )}

      <div className="login-password-actions">
        <Button
          type="submit"
          disabled={signIn.isPending || locked}
          className="login-secondary-button"
          aria-busy={signIn.isPending}
        >
          {signIn.isPending && <LoaderCircle className="size-4 animate-spin" aria-hidden="true" />}
          <span>{signIn.isPending ? 'Đang đăng nhập…' : 'Đăng nhập'}</span>
          <ArrowRight className="size-4" aria-hidden="true" />
        </Button>

        <button type="button" onClick={onForgot} className="login-text-button">
          Quên mật khẩu?
        </button>
      </div>
    </form>
  );
}
