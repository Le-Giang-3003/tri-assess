import { ChevronDown } from 'lucide-react';
import { DropdownMenu } from 'radix-ui';

import { SEASON_NAME, useSeason } from '../season/choice';
import { SeasonChoices, SeasonThumb } from './SeasonChoices';

/** Nút chọn mùa ở góc màn đăng nhập, cạnh nút đổi ngôn ngữ. */
export function SeasonMenu() {
  const season = useSeason();
  const name = SEASON_NAME[season];

  return (
    <DropdownMenu.Root>
      <DropdownMenu.Trigger
        className="login-season-trigger"
        aria-label={`Hiệu ứng theo mùa: ${name}`}
      >
        <SeasonThumb choice={season} className="w-9 rounded-sm" />
        <span className="login-wide">{name}</span>
        <ChevronDown className="size-3.5" aria-hidden="true" />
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
  );
}
