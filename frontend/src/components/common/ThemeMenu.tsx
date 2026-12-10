import { Check } from 'lucide-react';
import { DropdownMenu } from 'radix-ui';

import { THEME_OPTIONS as OPTIONS } from '@/constants/theme-options';
import { cn } from '@/lib/utils';
import { type ThemePreference, useTheme } from '@/stores/theme';

/** Chọn giao diện sáng / tối / theo hệ thống. Nút luôn ghi chữ chế độ đang dùng. */
export function ThemeMenu({ className }: { className?: string }) {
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
        <span>{current.label}</span>
      </DropdownMenu.Trigger>
      <DropdownMenu.Portal>
        <DropdownMenu.Content
          align="end"
          sideOffset={6}
          className="bg-popover text-popover-foreground border-border z-50 min-w-44 rounded-md border p-1 shadow-[0_8px_24px_-12px_rgb(20_26_35/0.35)] dark:shadow-none"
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
                className="data-[highlighted]:bg-accent focus-visible:outline-ring flex cursor-pointer items-center gap-2 rounded-sm px-2 py-1.5 text-sm outline-none focus-visible:outline-2 focus-visible:-outline-offset-2 focus-visible:outline-solid"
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
