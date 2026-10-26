import { Monitor, Moon, Sun } from 'lucide-react';

import { cn } from '@/lib/utils';
import { type ThemePreference, useTheme } from '@/stores/theme';

const OPTIONS: Array<{ value: ThemePreference; label: string; Icon: typeof Sun }> = [
  { value: 'system', label: 'Theo hệ thống', Icon: Monitor },
  { value: 'light', label: 'Sáng', Icon: Sun },
  { value: 'dark', label: 'Tối', Icon: Moon },
];

/** Chọn sáng / tối / theo hệ thống — nhóm nút bật/tắt. */
export function ThemeToggle({ className }: { className?: string }) {
  const { preference, setPreference } = useTheme();
  return (
    <div
      role="group"
      aria-label="Giao diện"
      className={cn('border-rule bg-background inline-flex border p-0.5', className)}
    >
      {OPTIONS.map(({ value, label, Icon }) => (
        <button
          key={value}
          type="button"
          aria-pressed={preference === value}
          title={label}
          onClick={() => setPreference(value)}
          className={cn(
            'text-muted-foreground hover:text-foreground grid size-7 place-items-center transition-colors',
            preference === value && 'bg-foreground text-background hover:text-background',
          )}
        >
          <Icon className="size-3.5" aria-hidden="true" />
          <span className="sr-only">{label}</span>
        </button>
      ))}
    </div>
  );
}
