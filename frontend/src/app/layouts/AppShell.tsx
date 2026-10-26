import { LayoutDashboard, LogOut, Menu, X } from 'lucide-react';
import { Dialog } from 'radix-ui';
import { useState } from 'react';
import { NavLink, Outlet, useLocation, useMatches } from 'react-router';

import { BrandLogo } from '@/components/common/BrandLogo';
import { NamePlate } from '@/components/common/NamePlate';
import { ThemeMenu } from '@/components/common/ThemeMenu';
import { ADMIN_SHEETS, SHEET_STATUS_LABEL } from '@/constants/admin-sheets';
import { ROLE_LABEL } from '@/constants/roles';
import { ROUTES } from '@/constants/routes';
import { useMe, useSignOut } from '@/features/auth/api/auth-api';
import { cn } from '@/lib/utils';
import { useSession } from '@/stores/session';
import type { AccountRole } from '@/types/auth';

const itemBase = 'flex items-center gap-3 rounded-md px-3 py-2 text-sm';
const itemActive = 'bg-accent text-foreground font-medium';
const itemIdle = 'text-muted-foreground hover:bg-accent hover:text-foreground';

/** Điều hướng chính: mỗi mục là icon + tên; màn chưa dựng ghi rõ trạng thái bằng chữ. */
function SideNav({ roles, onNavigate }: { roles: AccountRole[]; onNavigate?: () => void }) {
  return (
    <nav aria-label="Điều hướng chính" className="space-y-6 px-3">
      <NavLink
        to={ROUTES.home}
        end
        onClick={onNavigate}
        className={({ isActive }) => cn(itemBase, isActive ? itemActive : itemIdle)}
      >
        <LayoutDashboard className="size-4 shrink-0" aria-hidden="true" />
        Bảng vận hành
      </NavLink>

      {roles.includes('Admin') && (
        <div>
          <p className="text-muted-foreground px-3 pb-2 text-xs font-medium">Khu Admin</p>
          <ul className="space-y-0.5">
            {ADMIN_SHEETS.map(({ screen, title, path, status, icon: Icon }) =>
              status === 'ready' ? (
                <li key={screen}>
                  <NavLink
                    to={path}
                    onClick={onNavigate}
                    className={({ isActive }) => cn(itemBase, isActive ? itemActive : itemIdle)}
                  >
                    <Icon className="size-4 shrink-0" aria-hidden="true" />
                    {title}
                  </NavLink>
                </li>
              ) : (
                <li
                  key={screen}
                  aria-disabled="true"
                  className={cn(itemBase, 'text-subtle cursor-not-allowed items-start')}
                >
                  <Icon className="mt-0.5 size-4 shrink-0" aria-hidden="true" />
                  <span className="min-w-0">
                    <span className="block truncate">{title}</span>
                    <span className="block text-xs">{SHEET_STATUS_LABEL[status]}</span>
                  </span>
                </li>
              ),
            )}
          </ul>
        </div>
      )}
    </nav>
  );
}

/** Khung sau khi đăng nhập: header + điều hướng bên trái + nội dung. */
export function AppShell() {
  const session = useSession((s) => s.session);
  const me = useMe();
  const signOut = useSignOut();
  const [navOpen, setNavOpen] = useState(false);
  const location = useLocation();
  const matches = useMatches();
  const title = (matches.at(-1)?.handle as { title?: string } | undefined)?.title ?? 'TriAssess';

  const user = me.data?.user ?? session?.user;
  const roles = me.data?.roles ?? session?.user.roles ?? [];
  const roleText = roles.map((r) => ROLE_LABEL[r]).join(', ');

  return (
    <Dialog.Root open={navOpen} onOpenChange={setNavOpen}>
      <div className="flex min-h-svh flex-col">
        <a
          href="#main"
          className="bg-primary text-primary-foreground sr-only z-50 rounded-md px-3 py-2 focus:not-sr-only focus:fixed focus:top-2 focus:left-2"
        >
          Bỏ qua điều hướng
        </a>

        <header className="border-border bg-background/95 sticky top-0 z-30 border-b backdrop-blur-sm">
          <div className="flex h-16 items-center gap-3 px-4 sm:px-6">
            <Dialog.Trigger className="border-border hover:bg-accent inline-flex h-9 items-center gap-2 rounded-md border px-3 text-sm lg:hidden">
              <Menu className="size-4" aria-hidden="true" />
              Menu
            </Dialog.Trigger>
            <NavLink to={ROUTES.home} aria-label="TriAssess — Bảng vận hành" className="shrink-0">
              <BrandLogo className="h-7" />
            </NavLink>
            <span aria-hidden="true" className="bg-border hidden h-6 w-px sm:block" />
            <p className="text-muted-foreground hidden truncate text-sm sm:block">{title}</p>

            <div className="ml-auto flex items-center gap-2 sm:gap-3">
              {user && (
                <div className="hidden text-right md:block">
                  <NamePlate person={user} meta={roleText} />
                </div>
              )}
              <ThemeMenu compact className="hidden sm:inline-flex" />
              <button
                type="button"
                onClick={() => signOut.mutate()}
                disabled={signOut.isPending}
                className="border-border hover:bg-accent inline-flex h-9 items-center gap-2 rounded-md border px-3 text-sm disabled:opacity-60"
              >
                <LogOut className="size-4" aria-hidden="true" />
                Đăng xuất
              </button>
            </div>
          </div>
        </header>

        <div className="flex flex-1">
          <aside className="border-border bg-sidebar sticky top-16 hidden h-[calc(100svh-4rem)] w-64 shrink-0 overflow-y-auto border-r py-6 lg:block">
            <SideNav roles={roles} />
          </aside>

          {/* Radix Dialog lo phần bẫy focus, Esc để đóng và trả focus về nút mở. */}
          <Dialog.Portal>
            <Dialog.Overlay className="bg-foreground/30 fixed inset-0 z-40 lg:hidden" />
            <Dialog.Content
              aria-describedby={undefined}
              className="border-border bg-background fixed inset-y-0 left-0 z-50 flex w-[min(18rem,85vw)] flex-col gap-6 overflow-y-auto border-r py-4 lg:hidden"
            >
              <Dialog.Title className="sr-only">Điều hướng</Dialog.Title>
              <div className="flex items-start justify-between gap-3 px-6">
                {user && <NamePlate person={user} meta={roleText} />}
                <Dialog.Close
                  title="Đóng điều hướng"
                  className="border-border hover:bg-accent grid size-9 shrink-0 place-items-center rounded-md border"
                >
                  <X className="size-4" aria-hidden="true" />
                  <span className="sr-only">Đóng điều hướng</span>
                </Dialog.Close>
              </div>
              <SideNav roles={roles} onNavigate={() => setNavOpen(false)} />
              <div className="mt-auto px-6 sm:hidden">
                <ThemeMenu />
              </div>
            </Dialog.Content>
          </Dialog.Portal>

          <main id="main" key={location.pathname} className="min-w-0 flex-1">
            <Outlet />
          </main>
        </div>
      </div>
    </Dialog.Root>
  );
}
