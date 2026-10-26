import { zodResolver } from '@hookform/resolvers/zod';
import { LoaderCircle } from 'lucide-react';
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
  email: z.email('Nhập đúng định dạng email.'),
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
  onFailed,
  onForgot,
}: {
  onSignedIn: () => void;
  onFailed: () => void;
  onForgot: () => void;
}) {
  const signIn = usePasswordSignIn();
  const form = useForm<Values>({
    resolver: zodResolver(schema),
    defaultValues: { email: '', password: '' },
  });
  const lockoutEndAt =
    signIn.error?.code === 'ACCOUNT_LOCKED' ? (signIn.error.problem.lockoutEndAt as string) : null;
  const lockedSeconds = useSecondsUntil(lockoutEndAt);
  const locked = lockedSeconds > 0;

  const submit = form.handleSubmit((values) =>
    signIn.mutate(values, {
      onSuccess: onSignedIn,
      onError: () => {
        form.resetField('password');
        onFailed();
      },
    }),
  );

  return (
    <form onSubmit={(e) => void submit(e)} noValidate className="space-y-4">
      <div className="space-y-1.5">
        <Label htmlFor="email">Email</Label>
        <Input
          id="email"
          type="email"
          autoComplete="username"
          className="bg-card h-10 rounded-none"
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
        <div className="flex items-baseline justify-between">
          <Label htmlFor="password">Mật khẩu</Label>
          <button
            type="button"
            onClick={onForgot}
            className="text-muted-foreground decoration-rule hover:text-foreground hover:decoration-foreground text-xs underline"
          >
            Quên mật khẩu?
          </button>
        </div>
        <Input
          id="password"
          type="password"
          autoComplete="current-password"
          className="bg-card h-10 rounded-none"
          aria-invalid={!!form.formState.errors.password}
          aria-describedby={form.formState.errors.password ? 'password-error' : undefined}
          {...form.register('password')}
        />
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
            // FR-AUTH-04: cố ý không phân biệt sai email hay sai mật khẩu.
            INVALID_CREDENTIALS: 'Email hoặc mật khẩu không đúng.',
            ACCOUNT_LOCKED: locked
              ? `Sai mật khẩu quá 5 lần. Tài khoản tạm khoá tới ${formatTime(lockoutEndAt!)} — còn ${Math.floor(lockedSeconds / 60)}:${String(lockedSeconds % 60).padStart(2, '0')}.`
              : 'Đã hết thời gian khoá tạm. Bạn có thể đăng nhập lại.',
          }}
        />
      )}

      <Button
        type="submit"
        variant="outline"
        disabled={signIn.isPending || locked}
        className="border-foreground/70 h-10 w-full rounded-none bg-transparent font-medium"
      >
        {signIn.isPending && <LoaderCircle className="animate-spin" aria-hidden="true" />}
        Đăng nhập bằng mật khẩu
      </Button>
    </form>
  );
}
