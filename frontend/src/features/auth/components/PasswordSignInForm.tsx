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
        <Label htmlFor="email" className="text-xs font-semibold text-slate-700">
          Tài khoản quản trị
        </Label>
        <div className="relative">
          <Mail className="pointer-events-none absolute left-3.5 top-1/2 size-4 -translate-y-1/2 text-slate-400" aria-hidden="true" />
          <Input
            id="email"
            type="email"
            placeholder="admin@fpt.edu.vn"
            autoComplete="username"
            className="h-11 rounded-xl border border-slate-200 bg-white pl-10 pr-3.5 text-sm font-medium text-slate-900 focus-visible:border-[#FA6400] focus-visible:ring-1 focus-visible:ring-[#FA6400]"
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
        <Label htmlFor="password" className="text-xs font-semibold text-slate-700">
          Mật khẩu
        </Label>
        <div className="relative">
          <Lock className="pointer-events-none absolute left-3.5 top-1/2 size-4 -translate-y-1/2 text-slate-400" aria-hidden="true" />
          <Input
            id="password"
            type={showPassword ? 'text' : 'password'}
            placeholder="••••••••••••"
            autoComplete="current-password"
            className="h-11 rounded-xl border border-slate-200 bg-white pl-10 pr-10 text-sm text-slate-900 focus-visible:border-[#FA6400] focus-visible:ring-1 focus-visible:ring-[#FA6400]"
            aria-invalid={!!form.formState.errors.password}
            aria-describedby={form.formState.errors.password ? 'password-error' : undefined}
            {...form.register('password')}
          />
          <button
            type="button"
            onClick={() => setShowPassword(!showPassword)}
            className="absolute top-1/2 right-3 -translate-y-1/2 p-1 text-slate-400 hover:text-slate-700"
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
          className="h-10 min-w-[130px] rounded-full border-2 border-[#FA6400] bg-white px-5 text-sm font-bold text-[#FA6400] shadow-xs transition-colors hover:bg-orange-50 disabled:opacity-50 cursor-pointer inline-flex items-center gap-1.5"
        >
          {signIn.isPending && <LoaderCircle className="size-4 animate-spin text-[#FA6400]" aria-hidden="true" />}
          <span>Đăng nhập</span>
          <ArrowRight className="size-4 text-[#FA6400]" aria-hidden="true" />
        </Button>

        <button
          type="button"
          onClick={onForgot}
          className="text-xs font-semibold text-blue-600 underline underline-offset-2 transition-colors hover:text-blue-700 cursor-pointer"
        >
          Quên mật khẩu?
        </button>
      </div>
    </form>
  );
}
