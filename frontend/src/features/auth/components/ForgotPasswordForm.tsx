import { zodResolver } from '@hookform/resolvers/zod';
import { ArrowLeft, LoaderCircle, MailCheck } from 'lucide-react';
import { useForm } from 'react-hook-form';
import { z } from 'zod';

import { ProblemNotice } from '@/components/common/ProblemNotice';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import { Label } from '@/components/ui/label';

import { useForgotPassword } from '../api/auth-api';

const schema = z.object({ email: z.email('Nhập đúng định dạng email.') });
type Values = z.infer<typeof schema>;

/** FR-AUTH-05 — xin link đặt lại mật khẩu. Server luôn trả cùng một thông điệp. */
export function ForgotPasswordForm({ onBack }: { onBack: () => void }) {
  const forgot = useForgotPassword();
  const form = useForm<Values>({ resolver: zodResolver(schema), defaultValues: { email: '' } });

  return (
    <div className="space-y-4">
      <button
        type="button"
        onClick={onBack}
        className="login-text-button inline-flex items-center gap-1.5"
      >
        <ArrowLeft className="size-4" aria-hidden="true" />
        Quay lại đăng nhập
      </button>

      {forgot.isSuccess ? (
        <div role="status" className="bg-muted flex gap-2.5 rounded-md px-3 py-3 text-sm">
          <MailCheck className="mt-0.5 size-4 shrink-0" aria-hidden="true" />
          {/* Hiện đúng message của server — không cho biết email có tồn tại hay không. */}
          <p>
            {forgot.data.message} Liên kết chỉ có hiệu lực trong thời gian ngắn và chỉ dùng được một
            lần.
          </p>
        </div>
      ) : (
        <form
          noValidate
          className="space-y-4"
          onSubmit={(e) => void form.handleSubmit(({ email }) => forgot.mutate(email))(e)}
        >
          <p className="text-muted-foreground text-sm">
            Chỉ dùng được khi tài khoản đã đặt mật khẩu dự phòng. Tài khoản chỉ đăng nhập bằng
            Google thì không cần đặt lại.
          </p>
          <div className="space-y-1.5">
            <Label htmlFor="forgot-email">Email</Label>
            <Input
              id="forgot-email"
              type="email"
              autoComplete="username"
              className="login-input"
              spellCheck={false}
              aria-invalid={!!form.formState.errors.email}
              aria-describedby={form.formState.errors.email ? 'forgot-email-error' : undefined}
              {...form.register('email')}
            />
            {form.formState.errors.email && (
              <p id="forgot-email-error" className="text-destructive text-xs">
                {form.formState.errors.email.message}
              </p>
            )}
          </div>
          {forgot.error && <ProblemNotice flash error={forgot.error} />}
          <Button
            type="submit"
            disabled={forgot.isPending}
            aria-busy={forgot.isPending}
            className="login-primary-button"
          >
            {forgot.isPending && <LoaderCircle className="animate-spin" aria-hidden="true" />}
            Gửi liên kết đặt lại
          </Button>
        </form>
      )}
      <p className="text-muted-foreground text-sm">
        Không nhận được email? Liên hệ Admin để được cấp lại mật khẩu.
      </p>
    </div>
  );
}
