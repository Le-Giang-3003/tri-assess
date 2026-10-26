import { Check, Monitor, Moon, Sun } from 'lucide-react';
import { DropdownMenu } from 'radix-ui';

import { cn } from '@/lib/utils';
import { type ThemePreference, useTheme } from '@/stores/theme';

const OPTIONS: Array<{ value: ThemePreference; label: string; Icon: typeof Sun }> = [
  { value: 'system', label: 'Theo hệ thống', Icon: Monitor },
  { value: 'light', label: 'Sáng', Icon: Sun },
  { value: 'dark', label: 'Tối', Icon: Moon },
];

/**
 * Chọn giao diện sáng / tối / theo hệ thống. Nút luôn ghi chữ chế độ đang dùng;
 * `compact` chỉ ẩn chữ trên màn hẹp, tên vẫn có ở aria-label và tooltip.
 */
export function ThemeMenu({
  compact = false,
  className,
}: {
  compact?: boolean;
  className?: string;
}) {
  const { preference, setPreference } = useTheme();
  const current = OPTIONS.find((o) => o.value === preference) ?? OPTIONS[0]!;
  const name = `Giao diện: ${current.label}`;

  return (
    <DropdownMenu.Root>
      <DropdownMenu.Trigger
        aria-label={name}
        title={name}
        className={cn(
          'border-border hover:bg-accent data-[state=open]:bg-accent inline-flex h-9 items-center gap-2 rounded-md border px-2.5 text-sm',
          className,
        )}
      >
        <current.Icon className="size-4" aria-hidden="true" />
        <span className={cn(compact && 'sr-only md:not-sr-only')}>{current.label}</span>
      </DropdownMenu.Trigger>
      <DropdownMenu.Portal>
        <DropdownMenu.Content
          align="end"
          sideOffset={6}
          className="bg-popover text-popover-foreground border-border z-50 min-w-44 rounded-md border p-1 shadow-[0_8px_24px_-12px_rgb(20_26_35/0.35)]"
        >
          <DropdownMenu.Label className="text-muted-foreground px-2 py-1.5 text-xs">
            Giao diện
          </DropdownMenu.Label>
          <DropdownMenu.RadioGroup
            value={preference}
            onValueChange={(value) => setPreference(value as ThemePreference)}
          >
            {OPTIONS.map(({ value, label, Icon }) => (
              <DropdownMenu.RadioItem
                key={value}
                value={value}
                className="data-[highlighted]:bg-accent flex cursor-pointer items-center gap-2 rounded-sm px-2 py-1.5 text-sm outline-none"
              >
                <Icon className="size-4" aria-hidden="true" />
                <span className="flex-1">{label}</span>
                <DropdownMenu.ItemIndicator>
                  <Check className="size-4" aria-hidden="true" />
                </DropdownMenu.ItemIndicator>
              </DropdownMenu.RadioItem>
            ))}
          </DropdownMenu.RadioGroup>
        </DropdownMenu.Content>
      </DropdownMenu.Portal>
    </DropdownMenu.Root>
  );
}
