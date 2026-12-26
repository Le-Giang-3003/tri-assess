import { ChevronDown, Moon, Sun } from 'lucide-react';
import { DropdownMenu } from 'radix-ui';

import { useTheme } from '@/stores/theme';

import { SEASON_OPTIONS, useSeason } from '../season/choice';
import { SeasonChoices, SeasonThumb } from './SeasonChoices';

/** Nút đổi nhanh nền sáng / tối ghép với nút chọn mùa, ở góc màn đăng nhập. */
export function SeasonMenu() {
  const season = useSeason();
  const name = SEASON_OPTIONS.find((o) => o.value === season)?.label;
  const setPreference = useTheme((s) => s.setPreference);
  // Đọc nền đang hiện chứ không đọc lựa chọn đã lưu: lựa chọn có thể là "theo hệ thống".
  const toggleTheme = () =>
    setPreference(document.documentElement.classList.contains('dark') ? 'light' : 'dark');

  return (
    <div role="group" aria-label="Giao diện" className="login-appearance">
      <button
        type="button"
        aria-label="Đổi nền sáng / tối"
        title="Đổi nền sáng / tối"
        onClick={toggleTheme}
      >
        <Sun className="size-4 dark:hidden" aria-hidden="true" />
        <Moon className="hidden size-4 dark:block" aria-hidden="true" />
      </button>
      <DropdownMenu.Root>
        <DropdownMenu.Trigger aria-label={`Hiệu ứng theo mùa: ${name}`}>
          <SeasonThumb choice={season} className="w-9 rounded-sm" />
          {season !== 'off' && <span className="login-wide">{name}</span>}
          <ChevronDown className="login-wide size-3.5" aria-hidden="true" />
        </DropdownMenu.Trigger>
        <DropdownMenu.Portal>
          <DropdownMenu.Content
            align="end"
            sideOffset={8}
            collisionPadding={16}
            className="bg-popover text-popover-foreground border-border z-50 max-h-(--radix-dropdown-menu-content-available-height) w-80 overflow-y-auto rounded-xl border p-2 shadow-[0_18px_40px_-18px_rgb(20_26_35/0.45)] max-[480px]:w-[calc(100vw-2rem)]"
          >
            <SeasonChoices />
          </DropdownMenu.Content>
        </DropdownMenu.Portal>
      </DropdownMenu.Root>
    </div>
  );
}
