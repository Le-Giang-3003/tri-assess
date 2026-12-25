import { Check, ChevronsUpDown, KeyRound, Languages, LogOut, UserRound } from 'lucide-react';
import { DropdownMenu, Tooltip } from 'radix-ui';
import { useRef } from 'react';
import { Link } from 'react-router';

import { ROLE_LABEL } from '@/constants/roles';
import { ROUTES } from '@/constants/routes';
import { THEME_OPTIONS } from '@/constants/theme-options';
import { useMe, useSignOut } from '@/features/auth/api/auth-api';
import { SeasonChoices } from '@/features/auth/components/SeasonChoices';
import { type Language, language, LANGUAGES, setLanguage } from '@/lib/i18n';
import { cn } from '@/lib/utils';
import { useSession } from '@/stores/session';
import { type ThemePreference, useTheme } from '@/stores/theme';

const itemClass =
  'data-[highlighted]:bg-accent flex cursor-pointer items-center gap-2.5 rounded-sm px-2 py-2 text-sm outline-none focus-visible:outline-solid focus-visible:outline-2 focus-visible:-outline-offset-2 focus-visible:outline-ring';

/** Chữ cái của tên gọi — tên tiếng Việt đứng cuối ("Trần Thị Mai" → "M"). */
function initial(fullName: string) {
  return fullName.trim().split(/\s+/).at(-1)?.charAt(0).toUpperCase() ?? '?';
}

/**
 * Thanh người dùng ở đáy thanh bên: bấm để mở menu tài khoản (SCR-04), đổi mật khẩu
 * (FR-AUTH-03), giao diện, mùa, ngôn ngữ và đăng xuất (FR-AUTH-06). `collapsed` = thanh bên đang thu gọn,
 * chỉ còn ô chữ cái; tên đầy đủ ở tooltip và trong menu.
 */
export function UserMenu({
  collapsed = false,
  onNavigate,
}: {
  collapsed?: boolean;
  onNavigate?: () => void;
}) {
  const session = useSession((s) => s.session);
  const me = useMe();
  const signOut = useSignOut();
  const { preference, setPreference } = useTheme();
  // Link #password: đừng trả focus về nút mở — trang đích tự đặt focus vào ô nhập (SCR-04).
  // Link khác không có đích focus nên để Radix trả focus về nút mở như thường.
  const navigating = useRef(false);
  const go = (focusesTarget = false) => {
    navigating.current = focusesTarget;
    onNavigate?.();
  };

  const user = me.data?.user ?? session?.user;
  const roles = me.data?.roles ?? session?.user.roles ?? [];
  const roleText = roles.length ? roles.map((r) => ROLE_LABEL[r]).join(', ') : 'Chưa có role';
  if (!user) return null;
  const hasPassword = me.data?.user.hasPassword;

  const trigger = (
    <DropdownMenu.Trigger
      className={cn(
        'hover:bg-accent data-[state=open]:bg-accent flex w-full items-center gap-3 rounded-md p-2 text-left',
        collapsed && 'justify-center',
      )}
    >
      <span
        aria-hidden="true"
        className="bg-foreground text-background grid size-8 shrink-0 place-items-center rounded-md text-sm font-semibold"
      >
        {initial(user.fullName)}
      </span>
      <span className={cn('min-w-0 flex-1', collapsed && 'sr-only')}>
        <span className="block truncate text-sm font-medium">{user.fullName}</span>
        <span className="text-muted-foreground block truncate text-xs">{roleText}</span>
      </span>
      {!collapsed && (
        <ChevronsUpDown className="text-muted-foreground size-4 shrink-0" aria-hidden="true" />
      )}
    </DropdownMenu.Trigger>
  );

  return (
    <DropdownMenu.Root>
      {collapsed ? (
        <Tooltip.Root>
          <Tooltip.Trigger asChild>{trigger}</Tooltip.Trigger>
          <Tooltip.Portal>
            <Tooltip.Content side="right" sideOffset={8} className="tip">
              {user.fullName} · {roleText}
            </Tooltip.Content>
          </Tooltip.Portal>
        </Tooltip.Root>
      ) : (
        trigger
      )}

      <DropdownMenu.Portal>
        <DropdownMenu.Content
          side={collapsed ? 'right' : 'top'}
          align={collapsed ? 'end' : 'start'}
          sideOffset={8}
          collisionPadding={8}
          onCloseAutoFocus={(e) => {
            if (navigating.current) e.preventDefault();
            navigating.current = false;
          }}
          className="bg-popover text-popover-foreground border-border z-50 max-h-(--radix-dropdown-menu-content-available-height) w-[max(var(--radix-dropdown-menu-trigger-width),16rem)] overflow-y-auto rounded-md border p-1 shadow-[0_8px_24px_-12px_rgb(20_26_35/0.35)] dark:shadow-none"
        >
          <div className="px-2 pt-2 pb-2.5">
            <p className="truncate text-sm font-medium">{user.fullName}</p>
            <p className="text-muted-foreground truncate text-xs">{user.email}</p>
            <p className="text-muted-foreground mt-1 text-xs">{roleText}</p>
          </div>
          <DropdownMenu.Separator className="bg-border -mx-1 my-1 h-px" />

          <DropdownMenu.Item asChild className={itemClass}>
            <Link to={ROUTES.account} onClick={() => go()}>
              <UserRound className="size-4" aria-hidden="true" />
              Tài khoản của tôi
            </Link>
          </DropdownMenu.Item>
          <DropdownMenu.Item asChild className={itemClass}>
            <Link to={`${ROUTES.account}#password`} onClick={() => go(true)}>
              <KeyRound className="size-4" aria-hidden="true" />
              {hasPassword === false ? 'Đặt mật khẩu dự phòng' : 'Đổi mật khẩu'}
            </Link>
          </DropdownMenu.Item>

          <DropdownMenu.Separator className="bg-border -mx-1 my-1 h-px" />
          <DropdownMenu.Label className="text-muted-foreground px-2 pt-1.5 pb-1 text-xs">
            Giao diện
          </DropdownMenu.Label>
          <DropdownMenu.RadioGroup
            value={preference}
            onValueChange={(value) => setPreference(value as ThemePreference)}
          >
            {THEME_OPTIONS.map(({ value, label, Icon }) => (
              <DropdownMenu.RadioItem key={value} value={value} className={itemClass}>
                <Icon className="size-4" aria-hidden="true" />
                <span className="flex-1">{label}</span>
                <DropdownMenu.ItemIndicator>
                  <Check className="size-4" aria-hidden="true" />
                </DropdownMenu.ItemIndicator>
              </DropdownMenu.RadioItem>
            ))}
          </DropdownMenu.RadioGroup>

          <DropdownMenu.Separator className="bg-border -mx-1 my-1 h-px" />
          <SeasonChoices />

          <DropdownMenu.Separator className="bg-border -mx-1 my-1 h-px" />
          <DropdownMenu.Label className="text-muted-foreground px-2 pt-1.5 pb-1 text-xs">
            Ngôn ngữ
          </DropdownMenu.Label>
          <DropdownMenu.RadioGroup
            value={language}
            onValueChange={(value) => setLanguage(value as Language)}
          >
            {LANGUAGES.map(({ value, label }) => (
              <DropdownMenu.RadioItem key={value} value={value} className={itemClass}>
                <Languages className="size-4" aria-hidden="true" />
                <span lang={value} className="flex-1">
                  {label}
                </span>
                <DropdownMenu.ItemIndicator>
                  <Check className="size-4" aria-hidden="true" />
                </DropdownMenu.ItemIndicator>
              </DropdownMenu.RadioItem>
            ))}
          </DropdownMenu.RadioGroup>

          <DropdownMenu.Separator className="bg-border -mx-1 my-1 h-px" />
          <DropdownMenu.Item
            className={itemClass}
            disabled={signOut.isPending}
            onSelect={() => signOut.mutate()}
          >
            <LogOut className="size-4" aria-hidden="true" />
            Đăng xuất
          </DropdownMenu.Item>
        </DropdownMenu.Content>
      </DropdownMenu.Portal>
    </DropdownMenu.Root>
  );
}
