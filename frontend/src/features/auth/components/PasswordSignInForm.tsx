import { zodResolver } from '@hookform/resolvers/zod';
import { Eye, EyeOff, LoaderCircle } from 'lucide-react';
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
    if (initialPassword !== undefined) form.setValue('password', initialPassword, { shouldValidate: true });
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
        <Label htmlFor="email" className="text-xs font-semibold text-black">
          Tài khoản quản trị
        </Label>
        <Input
          id="email"
          type="email"
          placeholder="admin@fpt.edu.vn"
          autoComplete="username"
          className="figma-input px-3.5 text-sm font-medium focus-visible:ring-1 focus-visible:ring-black"
          aria-invalid={!!form.formState.errors.email}
          aria-describedby={form.formState.errors.email ? 'email-error' : undefined}
          {...form.register('email')}
        />
        {form.formState.errors.email && (
          <p id="email-error" className="text-destructive text-xs">
            {form.formState.errors.email.message}
          </p>
        )}
      </div>

      <div className="space-y-1.5">
        <Label htmlFor="password" className="text-xs font-semibold text-black">
          Mật khẩu
        </Label>
        <div className="relative">
          <Input
            id="password"
            type={showPassword ? 'text' : 'password'}
            placeholder="••••••••••••"
            autoComplete="current-password"
            className="figma-input pr-10 pl-3.5 text-sm focus-visible:ring-1 focus-visible:ring-black"
            aria-invalid={!!form.formState.errors.password}
            aria-describedby={form.formState.errors.password ? 'password-error' : undefined}
            {...form.register('password')}
          />
          <button
            type="button"
            onClick={() => setShowPassword(!showPassword)}
            className="absolute top-1/2 right-2.5 -translate-y-1/2 p-1 text-neutral-500 hover:text-black"
            aria-label={showPassword ? 'Ẩn mật khẩu' : 'Hiện mật khẩu'}
          >
            {showPassword ? <EyeOff className="size-4" /> : <Eye className="size-4" />}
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
            INVALID_CREDENTIALS: 'Email hoặc mật khẩu không đúng. Còn 3 lần thử trước khi tạm khóa 15 phút.',
            ACCOUNT_LOCKED: locked
              ? `Sai mật khẩu quá 5 lần. Tài khoản tạm khoá tới ${formatTime(lockoutEndAt!)} — còn ${Math.floor(lockedSeconds / 60)}:${String(lockedSeconds % 60).padStart(2, '0')}.`
              : 'Đã hết thời gian khoá tạm. Bạn có thể đăng nhập lại.',
          }}
        />
      )}

      {/* Hàng nút Đăng nhập và link Quên mật khẩu nằm cùng một hàng */}
      <div className="flex items-center justify-between pt-1">
        <Button
          type="submit"
          disabled={signIn.isPending || locked}
          className="figma-btn-outline min-w-[140px] px-6 shadow-none cursor-pointer"
        >
          {signIn.isPending && <LoaderCircle className="mr-2 size-4 animate-spin text-black" aria-hidden="true" />}
          Đăng nhập
        </Button>

        <button
          type="button"
          onClick={onForgot}
          className="text-xs text-neutral-600 underline underline-offset-2 transition-colors hover:text-black cursor-pointer"
        >
          Quên mật khẩu?
        </button>
      </div>
    </form>
  );
}
