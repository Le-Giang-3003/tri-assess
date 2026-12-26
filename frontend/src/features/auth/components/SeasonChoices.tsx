import { Check } from 'lucide-react';
import { DropdownMenu } from 'radix-ui';
import type { CSSProperties } from 'react';

import { cn } from '@/lib/utils';

import { SEASON_OPTIONS, type SeasonChoice, useSeasonChoice } from '../season/choice';
import dark from '../season/season-dark.webp';
import light from '../season/season-light.webp';

/** Hình nhỏ của một lựa chọn: một ô trong dải ảnh, "Tắt" là khung trống có vài dòng kẻ. */
export function SeasonThumb({ choice, className }: { choice: SeasonChoice; className?: string }) {
  const frame = cn('border-border block aspect-[8/5] overflow-hidden rounded-md border', className);
  if (choice === 'off') {
    return (
      <span
        aria-hidden="true"
        className={cn(frame, 'bg-background flex flex-col justify-center gap-[9%]')}
      >
        <span className="bg-border ml-[16%] h-[7%] min-h-0.5 w-[38%] rounded-full" />
        <span className="bg-border ml-[16%] h-[7%] min-h-0.5 w-[68%] rounded-full" />
        <span className="bg-border ml-[16%] h-[7%] min-h-0.5 w-[54%] rounded-full" />
      </span>
    );
  }
  const cell = SEASON_OPTIONS.findIndex((o) => o.value === choice);
  return (
    <span
      aria-hidden="true"
      style={
        {
          '--light': `url("${light}")`,
          '--dark': `url("${dark}")`,
          backgroundPosition: `${cell * 25}% 0`,
        } as CSSProperties
      }
      className={cn(
        frame,
        'bg-(image:--light) bg-size-[500%_100%] bg-no-repeat dark:bg-(image:--dark)',
      )}
    />
  );
}

/** Sáu ô chọn mùa — đặt trong một `DropdownMenu.Content`; dùng ở menu tài khoản và màn đăng nhập. */
export function SeasonChoices() {
  const { choice, setChoice } = useSeasonChoice();
  return (
    <>
      <DropdownMenu.Label className="text-muted-foreground px-2 pt-1.5 pb-1 text-xs">
        Hiệu ứng theo mùa
      </DropdownMenu.Label>
      <DropdownMenu.RadioGroup
        value={choice}
        onValueChange={(value) => setChoice(value as SeasonChoice)}
        className="grid grid-cols-3"
      >
        {SEASON_OPTIONS.map(({ value, label }) => (
          <DropdownMenu.RadioItem
            key={value}
            value={value}
            className="group data-[highlighted]:bg-accent focus-visible:outline-ring cursor-pointer rounded-md px-1.5 pt-2 pb-1.5 text-center text-xs font-medium outline-none focus-visible:outline-2 focus-visible:-outline-offset-2 focus-visible:outline-solid"
          >
            <span className="relative mb-1.5 block">
              <SeasonThumb
                choice={value}
                className="group-data-[state=checked]:ring-primary group-data-[state=checked]:ring-offset-popover group-data-[state=checked]:ring-2 group-data-[state=checked]:ring-offset-2"
              />
              <DropdownMenu.ItemIndicator className="bg-primary text-primary-foreground ring-popover absolute top-1 right-1 grid size-4 place-items-center rounded-full ring-2">
                <Check className="size-2.5" strokeWidth={3.5} aria-hidden="true" />
              </DropdownMenu.ItemIndicator>
            </span>
            {label}
          </DropdownMenu.RadioItem>
        ))}
      </DropdownMenu.RadioGroup>
    </>
  );
}
