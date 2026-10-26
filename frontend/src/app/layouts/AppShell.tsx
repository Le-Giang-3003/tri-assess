import { LayoutGrid, LogOut, Map as MapIcon, X } from 'lucide-react';
import { Dialog } from 'radix-ui';
import { useState } from 'react';
import { NavLink, Outlet, useLocation, useMatches } from 'react-router';

import { BrandLogo } from '@/components/common/BrandLogo';
import { NamePlate } from '@/components/common/NamePlate';
import { ThemeToggle } from '@/components/common/ThemeToggle';
import { ADMIN_SHEETS, SHEET_STATUS_LABEL } from '@/constants/admin-sheets';
import { ROLE_LABEL } from '@/constants/roles';
import { ROUTES } from '@/constants/routes';
import { useMe, useSignOut } from '@/features/auth/api/auth-api';
import { cn } from '@/lib/utils';
import { useSession } from '@/stores/session';
import type { AccountRole } from '@/types/auth';

/** Rail điều hướng — "sơ đồ phân mảnh tờ": tờ đang mở đậm, tờ chưa dựng gạch chéo. */
function SheetIndex({ roles, onNavigate }: { roles: AccountRole[]; onNavigate?: () => void }) {
  const itemBase = 'flex items-center justify-between gap-2 px-3 py-2.5 text-sm';
  // Sơ đồ phân mảnh: mỗi tờ một ô kẻ, tờ đang mở tô đặc mực.
  const openSheet = 'bg-foreground text-background font-semibold hover:bg-foreground';
  return (
    <nav aria-label="Điều hướng" className="space-y-6">
      <ul className="border-rule mx-3 border">
        <li>
          <NavLink
            to={ROUTES.home}
            end
            onClick={onNavigate}
            className={({ isActive }) => cn(itemBase, 'hover:bg-accent', isActive && openSheet)}
          >
            <span className="flex items-center gap-2">
              <LayoutGrid className="size-4" aria-hidden="true" />
              Bảng vận hành
            </span>
          </NavLink>
        </li>
      </ul>

      {roles.includes('Admin') && (
        <div>
          <p className="text-muted-foreground px-3 pb-2 text-xs font-semibold">Khu Admin</p>
          <ul className="border-rule divide-rule mx-3 divide-y border">
            {ADMIN_SHEETS.map((sheet) =>
              sheet.status === 'ready' ? (
                <li key={sheet.screen}>
                  <NavLink
                    to={sheet.path}
                    onClick={onNavigate}
                    className={({ isActive }) =>
                      cn(itemBase, 'hover:bg-accent', isActive && openSheet)
                    }
                  >
                    {sheet.title}
                  </NavLink>
                </li>
              ) : (
                <li
                  key={sheet.screen}
                  aria-disabled="true"
                  title={`${sheet.title} — ${SHEET_STATUS_LABEL[sheet.status]}`}
                  className={cn(itemBase, 'text-muted-foreground cursor-not-allowed')}
                >
                  <span className="truncate">{sheet.title}</span>
                  <span
                    aria-hidden="true"
                    className={cn(
                      'border-rule text-subtle h-3 w-5 shrink-0 border',
                      sheet.status === 'planned' ? 'hatch-dense' : 'hatch',
                    )}
                  />
                  <span className="sr-only">({SHEET_STATUS_LABEL[sheet.status]})</span>
                </li>
              ),
            )}
          </ul>
          <div className="text-muted-foreground mt-3 space-y-1.5 px-3 text-[11px]">
            <p className="flex items-center gap-2">
              <span aria-hidden="true" className="hatch border-rule text-subtle h-2.5 w-4 border" />
              Có API, chưa có màn hình
            </p>
            <p className="flex items-center gap-2">
              <span
                aria-hidden="true"
                className="hatch-dense border-rule text-subtle h-2.5 w-4 border"
              />
              Chưa có API
            </p>
          </div>
        </div>
      )}
    </nav>
  );
}

/** Khung sau khi đăng nhập: thanh đầu tờ + rail điều hướng + tờ nội dung. */
export function AppShell() {
  const session = useSession((s) => s.session);
  const me = useMe();
  const signOut = useSignOut();
  const [railOpen, setRailOpen] = useState(false);
  const location = useLocation();
  const matches = useMatches();
  const title = (matches.at(-1)?.handle as { title?: string } | undefined)?.title ?? 'TriAssess';

  const user = me.data?.user ?? session?.user;
  const roles = me.data?.roles ?? session?.user.roles ?? [];

  return (
    <Dialog.Root open={railOpen} onOpenChange={setRailOpen}>
      <div className="flex min-h-svh flex-col">
        <a
          href="#main"
          className="bg-primary text-primary-foreground sr-only z-50 px-3 py-2 focus:not-sr-only focus:fixed focus:top-2 focus:left-2"
        >
          Bỏ qua điều hướng
        </a>

        <header className="border-rule bg-film/95 sticky top-0 z-30 border-b backdrop-blur-sm">
          <div className="flex h-14 items-center gap-3 px-3 sm:px-5">
            <Dialog.Trigger className="border-rule grid size-9 place-items-center border lg:hidden">
              <MapIcon className="size-4" aria-hidden="true" />
              <span className="sr-only">Mở điều hướng</span>
            </Dialog.Trigger>
            <NavLink to={ROUTES.home} aria-label="TriAssess — Bảng vận hành" className="shrink-0">
              <BrandLogo className="h-6" />
            </NavLink>
            <span aria-hidden="true" className="bg-rule hidden h-6 w-px sm:block" />
            <p className="text-muted-foreground hidden truncate text-sm sm:block">{title}</p>

            <div className="ml-auto flex items-center gap-3">
              {user && (
                <div className="hidden text-right md:block">
                  <NamePlate person={user} meta={roles.map((r) => ROLE_LABEL[r]).join(', ')} />
                </div>
              )}
              <ThemeToggle className="hidden sm:inline-flex" />
              <button
                type="button"
                onClick={() => signOut.mutate()}
                disabled={signOut.isPending}
                className="border-rule hover:bg-accent inline-flex h-9 items-center gap-2 border px-3 text-sm disabled:opacity-60"
              >
                <LogOut className="size-4" aria-hidden="true" />
                <span className="hidden sm:inline">Đăng xuất</span>
                <span className="sr-only sm:hidden">Đăng xuất</span>
              </button>
            </div>
          </div>
        </header>

        <div className="flex flex-1">
          <aside
            id="sheet-index"
            className="border-rule bg-background sticky top-14 hidden h-[calc(100svh-3.5rem)] w-60 shrink-0 overflow-y-auto border-r py-5 lg:block"
          >
            <SheetIndex roles={roles} />
          </aside>

          {/* Radix Dialog lo phần bẫy focus, Esc để đóng và trả focus về nút mở. */}
          <Dialog.Portal>
            <Dialog.Overlay className="bg-foreground/30 fixed inset-0 z-40 lg:hidden" />
            <Dialog.Content
              aria-describedby={undefined}
              className="border-rule bg-background fixed inset-y-0 left-0 z-50 w-[min(18rem,85vw)] overflow-y-auto border-r py-4 lg:hidden"
            >
              <Dialog.Title className="sr-only">Điều hướng</Dialog.Title>
              <div className="mb-4 flex items-center justify-between px-3">
                {user && (
                  <NamePlate person={user} meta={roles.map((r) => ROLE_LABEL[r]).join(', ')} />
                )}
                <Dialog.Close className="border-rule grid size-9 shrink-0 place-items-center border">
                  <X className="size-4" aria-hidden="true" />
                  <span className="sr-only">Đóng</span>
                </Dialog.Close>
              </div>
              <SheetIndex roles={roles} onNavigate={() => setRailOpen(false)} />
              <div className="mt-6 px-3 sm:hidden">
                <ThemeToggle />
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
