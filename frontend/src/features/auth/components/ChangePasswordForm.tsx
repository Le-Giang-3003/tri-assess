import { zodResolver } from '@hookform/resolvers/zod';
import { CircleCheck, LoaderCircle } from 'lucide-react';
import { type ComponentProps, forwardRef } from 'react';
import { useForm } from 'react-hook-form';
import { z } from 'zod';

import { ProblemNotice } from '@/components/common/ProblemNotice';
import { Button } from '@/components/ui/button';
import { Label } from '@/components/ui/label';

import { type useChangePassword, usePasswordPolicy } from '../api/auth-api';
import { newPasswordField, passwordHint } from '../validation';
import { PasswordInput } from './PasswordInput';

const makeSchema = (hasPassword: boolean, minLength?: number) =>
  z
    .object({
      currentPassword: z.string(),
      newPassword: newPasswordField(minLength),
      confirm: z.string(),
    })
    .superRefine((v, ctx) => {
      if (hasPassword && !v.currentPassword) {
        ctx.addIssue({
          code: 'custom',
          path: ['currentPassword'],
          message: 'Nhập mật khẩu hiện tại.',
        });
      }
      if (hasPassword && v.currentPassword === v.newPassword) {
        ctx.addIssue({
          code: 'custom',
          path: ['newPassword'],
          message: 'Mật khẩu mới phải khác mật khẩu hiện tại.',
        });
      }
      if (v.newPassword !== v.confirm) {
        ctx.addIssue({ code: 'custom', path: ['confirm'], message: 'Hai lần nhập không khớp.' });
      }
    });
type Values = z.infer<ReturnType<typeof makeSchema>>;

// Ba mã này hiện ngay dưới ô nhập, không thành thông báo lỗi chung.
// Hai mã đầu chỉ có ô để gắn khi đang hiện ô mật khẩu hiện tại.
const CURRENT_CODES = ['INVALID_CREDENTIALS', 'CURRENT_PASSWORD_REQUIRED'];

// forwardRef để `register()` gắn được ref vào ô nhập (React 18).
const Field = forwardRef<
  HTMLInputElement,
  { id: string; label: string; hint?: string; error?: string } & ComponentProps<'input'>
>(function Field({ id, label, hint, error, ...input }, ref) {
  return (
    <div className="space-y-1.5">
      <Label htmlFor={id}>{label}</Label>
      <PasswordInput
        ref={ref}
        id={id}
        type="password"
        className="h-12"
        aria-invalid={!!error}
        aria-describedby={
          [hint && `${id}-hint`, error && `${id}-error`].filter(Boolean).join(' ') || undefined
        }
        {...input}
      />
      {hint && (
        <p id={`${id}-hint`} className="text-muted-foreground text-xs">
          {hint}
        </p>
      )}
      {error && (
        <p id={`${id}-error`} className="text-destructive text-xs">
          {error}
        </p>
      )}
    </div>
  );
});

/**
 * FR-AUTH-03 · Đặt (lần đầu) hoặc đổi mật khẩu dự phòng. Remount theo `hasPassword`
 * (đặt `key`) để schema đổi theo: lần đầu không cần mật khẩu hiện tại. `change` do trang giữ
 * để thông báo thành công không mất khi form remount sau lần đặt đầu tiên.
 */
export function ChangePasswordForm({
  hasPassword,
  change,
}: {
  hasPassword: boolean;
  change: ReturnType<typeof useChangePassword>;
}) {
  const minLength = usePasswordPolicy().data?.minLength;
  const form = useForm<Values>({
    resolver: zodResolver(makeSchema(hasPassword, minLength)),
    defaultValues: { currentPassword: '', newPassword: '', confirm: '' },
  });
  const errors = form.formState.errors;
  const code = change.error?.code;

  const submit = form.handleSubmit(({ currentPassword, newPassword }) =>
    change.mutate(
      { newPassword, ...(hasPassword && { currentPassword }) },
      { onSuccess: () => form.reset() },
    ),
  );

  return (
    <form noValidate onSubmit={(e) => void submit(e)} className="max-w-md space-y-4">
      {hasPassword && (
        <Field
          id="current-password"
          label="Mật khẩu hiện tại"
          autoComplete="current-password"
          error={
            errors.currentPassword?.message ??
            (code === 'INVALID_CREDENTIALS'
              ? 'Mật khẩu hiện tại không đúng.'
              : code === 'CURRENT_PASSWORD_REQUIRED'
                ? 'Nhập mật khẩu hiện tại.'
                : undefined)
          }
          {...form.register('currentPassword')}
        />
      )}
      <Field
        id="new-password"
        label="Mật khẩu mới"
        autoComplete="new-password"
        hint={passwordHint(minLength)}
        error={errors.newPassword?.message ?? change.error?.problem.errors?.newPassword?.[0]}
        {...form.register('newPassword')}
      />
      <Field
        id="confirm-password"
        label="Nhập lại mật khẩu mới"
        autoComplete="new-password"
        error={errors.confirm?.message}
        {...form.register('confirm')}
      />

      {change.error &&
        change.error.code !== 'VALIDATION_FAILED' &&
        !(hasPassword && CURRENT_CODES.includes(change.error.code)) && (
          <ProblemNotice error={change.error} />
        )}
      {change.isSuccess && (
        <p role="status" className="bg-muted flex gap-2.5 rounded-md px-3 py-2.5 text-sm">
          <CircleCheck className="mt-0.5 size-4 shrink-0" aria-hidden="true" />
          Đã lưu mật khẩu dự phòng. Các phiên đăng nhập khác đã bị đăng xuất; phiên này giữ nguyên.
        </p>
      )}

      <Button type="submit" disabled={change.isPending} className="h-10 px-4 font-medium">
        {change.isPending && <LoaderCircle className="animate-spin" aria-hidden="true" />}
        {hasPassword ? 'Đổi mật khẩu' : 'Đặt mật khẩu dự phòng'}
      </Button>
    </form>
  );
}
