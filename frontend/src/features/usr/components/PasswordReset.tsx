import { Check, Copy } from 'lucide-react';
import { useState } from 'react';
import { Link } from 'react-router';

import { InlineConfirm } from '@/components/common/InlineConfirm';
import { ProblemNotice } from '@/components/common/ProblemNotice';
import { Button } from '@/components/ui/button';
import { ROUTES } from '@/constants/routes';
import { useSession } from '@/stores/session';

import { useResetUserPassword } from '../api/usr-api';
import type { UserDetail } from '../types';

/** Mật khẩu vừa cấp — ở lại màn hình tới khi rời trang, vì máy chủ không trả lại lần hai. */
function NewPassword({ value }: { value: string }) {
  const [copied, setCopied] = useState(false);
  return (
    <div role="status" className="border-border space-y-2 rounded-md border px-3 py-3 text-sm">
      <p>Mật khẩu mới, chỉ hiện một lần:</p>
      <div className="flex flex-wrap items-center gap-2">
        <code className="bg-muted rounded px-2 py-1 text-base font-semibold break-all select-all">
          {value}
        </code>
        <Button
          type="button"
          variant="outline"
          onClick={() =>
            // Trình duyệt chặn clipboard thì mật khẩu vẫn nằm đó để bôi đen chép tay.
            void navigator.clipboard?.writeText(value).then(
              () => setCopied(true),
              () => undefined,
            )
          }
        >
          {copied ? <Check aria-hidden="true" /> : <Copy aria-hidden="true" />}
          {copied ? 'Đã chép' : 'Chép'}
        </Button>
      </div>
      <p className="text-muted-foreground">
        Gửi riêng cho người dùng và nhắc họ đổi lại ở trang Tài khoản của tôi.
      </p>
    </div>
  );
}

/** SCR-11 · Admin cấp lại mật khẩu cho người dùng quên mật khẩu — FR-USR-01. */
export function PasswordReset({ user }: { user: UserDetail }) {
  const reset = useResetUserPassword(user.id);
  const isSelf = useSession((s) => s.session?.user.id === user.id);

  if (isSelf) {
    return (
      <p className="text-muted-foreground text-sm">
        Đây là tài khoản của bạn. Đổi mật khẩu ở{' '}
        <Link to={ROUTES.account} className="underline underline-offset-2 hover:no-underline">
          Tài khoản của tôi
        </Link>
        .
      </p>
    );
  }
  return (
    <div className="space-y-4">
      <InlineConfirm
        variant="outline"
        label="Cấp lại mật khẩu"
        confirmLabel="Cấp mật khẩu mới"
        consequence={`Hệ thống tạo mật khẩu mới cho ${user.fullName}. Mật khẩu cũ hết dùng được và người này bị đăng xuất khỏi mọi phiên. Hãy chắc chắn đúng là họ yêu cầu.`}
        pending={reset.isPending}
        onConfirm={() => reset.mutateAsync()}
      />
      {reset.error && <ProblemNotice flash error={reset.error} />}
      {reset.data && (
        <NewPassword key={reset.data.temporaryPassword} value={reset.data.temporaryPassword} />
      )}
    </div>
  );
}
