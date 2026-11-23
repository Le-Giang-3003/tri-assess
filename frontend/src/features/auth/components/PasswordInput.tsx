import { Eye, EyeOff } from 'lucide-react';
import { type ComponentProps, forwardRef, useState } from 'react';

import { Input } from '@/components/ui/input';
import { cn } from '@/lib/utils';

/** Password-manager compatible field with an independently operable visibility control. */
export const PasswordInput = forwardRef<HTMLInputElement, ComponentProps<typeof Input>>(
  function PasswordInput({ className, disabled, ...props }, ref) {
    const [visible, setVisible] = useState(false);
    return (
      <div className="relative">
        <Input
          {...props}
          ref={ref}
          type={visible ? 'text' : 'password'}
          disabled={disabled}
          className={cn('h-12 pr-12', className)}
        />
        <button
          type="button"
          className="text-muted-foreground hover:bg-muted hover:text-foreground absolute top-1/2 right-0.5 flex size-11 -translate-y-1/2 items-center justify-center rounded-md"
          disabled={disabled}
          aria-controls={props.id}
          aria-label={`${visible ? 'Ẩn' : 'Hiện'} ${props.id === 'confirm-password' ? 'mật khẩu nhập lại' : props.id === 'current-password' ? 'mật khẩu hiện tại' : 'mật khẩu mới'}`}
          aria-pressed={visible}
          onClick={() => setVisible((value) => !value)}
        >
          {visible ? (
            <EyeOff className="size-4" aria-hidden="true" />
          ) : (
            <Eye className="size-4" aria-hidden="true" />
          )}
        </button>
      </div>
    );
  },
);
