import {
  ChevronsRight,
  LayoutDashboard,
  type LucideIcon,
  Menu,
  Milestone,
  PanelLeftClose,
  PanelLeftOpen,
  X,
} from 'lucide-react';
import { Dialog, Tooltip } from 'radix-ui';
import { type ReactNode, useEffect, useRef, useState } from 'react';
import { Link, NavLink, Outlet, useLocation, useMatches } from 'react-router';

import { readLastView, roleForView, VIEW } from '@/app/dashboard/role-view';
import { BrandLogo, BrandMark } from '@/components/common/BrandLogo';
import { SHEET_STATUS_LABEL, visibleGroups } from '@/constants/nav';
import { ROUTES } from '@/constants/routes';
import { MilestoneTimeline } from '@/features/acd/components/MilestoneTimeline';
import { useMe } from '@/features/auth/api/auth-api';
import { NotificationBell } from '@/features/rpt/components/NotificationBell';
import { useMediaQuery } from '@/hooks/useMediaQuery';
import { cn } from '@/lib/utils';
import { useSession } from '@/stores/session';
import type { AccountRole } from '@/types/auth';

import { UserMenu } from './UserMenu';

const COLLAPSED_KEY = 'triassess.sidebar-collapsed';
const TIMELINE_COLLAPSED_KEY = 'triassess.timeline-collapsed';

const itemBase =
  'relative flex min-h-10 items-center gap-3 rounded-full px-3.5 py-2.5 text-sm transition-colors';
// Mục đang mở: nền chọn + chữ đậm + một vạch mực ở mép trái. Trước đây là cả ô tô đặc màu hành
// động, nên mục đang đứng kêu to hơn mọi nút thật trên trang — và "đang ở đâu" không phải một
// hành động. Ba dấu hiệu cùng lúc (nền, đậm, vạch) nên không phụ thuộc riêng màu.
const itemActive = 'bg-accent text-accent-foreground font-semibold';
const itemIdle = 'text-muted-foreground hover:bg-accent/60 hover:text-foreground';

/**
 * Tooltip của thanh bên — chỉ gắn khi có nội dung (rail thu gọn, hoặc mô tả màn chưa dựng).
 * Bọc span vì Slot của Radix không gộp được `className` dạng hàm của NavLink; focus bên trong
 * vẫn nổi lên span nên tooltip mở được bằng bàn phím. `direct`: con có `className` chuỗi thì
 * làm trigger luôn, để `aria-describedby` nằm đúng trên phần tử nhận focus.
 */
function Tip({
  content,
  direct = false,
  children,
}: {
  content?: ReactNode;
  direct?: boolean;
  children: ReactNode;
}) {
  if (!content) return <>{children}</>;
  return (
    <Tooltip.Root>
      <Tooltip.Trigger asChild>
        {direct ? children : <span className="block">{children}</span>}
      </Tooltip.Trigger>
      <Tooltip.Portal>
        <Tooltip.Content side="right" sideOffset={8} className="tip">
          {content}
        </Tooltip.Content>
      </Tooltip.Portal>
    </Tooltip.Root>
  );
}

function NavItem({
  to,
  end,
  activeWhen,
  icon: Icon,
  label,
  collapsed,
  onNavigate,
}: {
  to: string;
  end?: boolean;
  activeWhen?: RegExp;
  icon: LucideIcon;
  label: string;
  collapsed: boolean;
  onNavigate?: () => void;
}) {
  const { pathname } = useLocation();
  const style = (active: boolean) =>
    cn(itemBase, active ? itemActive : itemIdle, collapsed && 'justify-center px-0');
  const body = (
    <>
      <Icon className="size-4 shrink-0" aria-hidden="true" />
      <span className={cn('truncate', collapsed && 'sr-only')}>{label}</span>
    </>
  );
  // NavLink tự gắn aria-current theo tiền tố; mục có `activeWhen` cần cả màu lẫn aria-current theo regex.
  const active = activeWhen?.test(pathname);
  return (
    <Tip content={collapsed && label}>
      {activeWhen ? (
        <Link
          to={to}
          onClick={onNavigate}
          aria-current={active ? 'page' : undefined}
          className={style(!!active)}
        >
          {body}
        </Link>
      ) : (
        <NavLink
          to={to}
          end={end}
          onClick={onNavigate}
          className={({ isActive }) => style(isActive)}
        >
          {body}
        </NavLink>
      )}
    </Tip>
  );
}

/**
 * Điều hướng chính: mỗi khu theo role (NAV_GROUPS), mỗi mục là icon + tên. Thu gọn thì chỉ còn
 * icon, tên ở tooltip và vẫn có cho trình đọc màn hình. Màn chưa dựng vẫn hiện, ghi rõ trạng thái bằng chữ.
 */
function SideNav({
  roles,
  collapsed = false,
  onNavigate,
}: {
  roles: AccountRole[];
  collapsed?: boolean;
  onNavigate?: () => void;
}) {
  const { pathname } = useLocation();
  const groups = visibleGroups(roles);
  const home = roles[0] ? `${ROUTES.home}?view=${VIEW[roles[0]]}` : ROUTES.home;
  // Người giữ nhiều role thấy nhiều khu một lúc; khu chứa trang đang mở được nói rõ bằng chữ đậm
  // và một câu cho trình đọc màn hình, để "tôi đang ở nhánh nào" không phải suy ra từ việc dò xem
  // mục sáng nằm ở đâu trong một danh sách dài.
  const currentGroup = groups.find((g) =>
    g.sections.some((s) =>
      s.sheets.some((sheet) =>
        sheet.activeWhen ? sheet.activeWhen.test(pathname) : pathname.startsWith(sheet.path),
      ),
    ),
  );
  return (
    <nav aria-label="Điều hướng chính" className={cn('space-y-6', collapsed ? 'px-2' : 'px-3')}>
      <NavItem
        to={home}
        end
        icon={LayoutDashboard}
        label="Trang chủ"
        collapsed={collapsed}
        onNavigate={onNavigate}
      />

      {groups.map((group) => (
        <div key={group.label}>
          {collapsed ? (
            <hr className="border-border mx-2 mb-3" />
          ) : (
            <p
              className={cn(
                'px-3 pb-2 text-sm font-semibold',
                group === currentGroup ? 'text-foreground' : 'text-muted-foreground',
              )}
            >
              {group.label}
              {group === currentGroup && <span className="sr-only"> — khu hiện tại</span>}
            </p>
          )}
          <div className={collapsed ? 'space-y-2' : 'space-y-3'}>
            {group.sections.map((section) => (
              <section key={section.label} aria-label={section.label}>
                {/* Nhóm một mục thì tiêu đề nhóm chỉ lặp lại tên mục — bỏ đi, trình đọc màn hình
                    vẫn có nó qua `aria-label`. */}
                {!collapsed && section.sheets.length > 1 && (
                  <p className="text-subtle px-3 pt-1 pb-1 text-xs" aria-hidden="true">
                    {section.label}
                  </p>
                )}
                <ul className="space-y-0.5">
                  {section.sheets.map(
                    ({ screen, title, description, path, activeWhen, status, icon: Icon }) => (
                      <li key={screen}>
                        {status === 'ready' ? (
                          <NavItem
                            to={path}
                            activeWhen={activeWhen}
                            icon={Icon}
                            label={title}
                            collapsed={collapsed}
                            onNavigate={onNavigate}
                          />
                        ) : (
                          <Tip
                            direct
                            content={
                              <>
                                <span className="block font-medium">
                                  {title} · {SHEET_STATUS_LABEL[status]}
                                </span>
                                <span className="block opacity-80">{description}</span>
                              </>
                            }
                          >
                            {/* Chưa mở được nhưng vẫn focus được để đọc tooltip bằng bàn phím. */}
                            <span
                              role="link"
                              tabIndex={0}
                              aria-disabled="true"
                              className={cn(
                                itemBase,
                                'text-subtle cursor-default items-start',
                                collapsed && 'justify-center px-0',
                              )}
                            >
                              <Icon className="mt-0.5 size-4 shrink-0" aria-hidden="true" />
                              <span className={cn('min-w-0', collapsed && 'sr-only')}>
                                <span className="block truncate">{title}</span>
                                <span className="block text-xs">{SHEET_STATUS_LABEL[status]}</span>
                              </span>
                            </span>
                          </Tip>
                        )}
                      </li>
                    ),
                  )}
                </ul>
              </section>
            ))}
          </div>
        </div>
      ))}
    </nav>
  );
}

/**
 * Khung sau khi đăng nhập: thanh bên (thu/phóng bằng tay nắm ở mép, người dùng ở đáy) + nội dung.
 * Dưới lg thanh bên thành ngăn kéo mở từ nút Menu.
 */
export function AppShell() {
  const session = useSession((s) => s.session);
  const me = useMe();
  const [navOpen, setNavOpen] = useState(false);
  const wide = useMediaQuery('(min-width: 1024px)');
  const [collapsed, setCollapsed] = useState(() => localStorage.getItem(COLLAPSED_KEY) === '1');
  const location = useLocation();
  const { pathname, hash } = location;
  const matches = useMatches();
  const title = (matches.at(-1)?.handle as { title?: string } | undefined)?.title ?? 'TriAssess';
  const roles = me.data?.roles ?? session?.user.roles ?? [];
  const roleFromPath: AccountRole | undefined = pathname.startsWith('/admin/')
    ? 'Admin'
    : pathname.startsWith('/pm/')
      ? 'ProgramManager'
      : pathname.startsWith('/sup/') || pathname.startsWith('/cnc/')
        ? 'Lecturer'
        : pathname.startsWith('/team/')
          ? 'Student'
          : undefined;
  const activeRole =
    (roleFromPath && roles.includes(roleFromPath) ? roleFromPath : undefined) ??
    roleForView(
      roles,
      (pathname === '/' ? new URLSearchParams(location.search).get('view') : null) ??
        readLastView(),
    );
  const navRoles = activeRole ? [activeRole] : [];
  const home = activeRole ? `${ROUTES.home}?view=${VIEW[activeRole]}` : ROUTES.home;
  const mainRef = useRef<HTMLElement>(null);
  const firstRender = useRef(true);

  useEffect(() => {
    document.title = title === 'TriAssess' ? title : `${title} · TriAssess`;
  }, [title]);

  // Đổi trang thì đưa focus vào tiêu đề mới để trình đọc màn hình báo trang đã đổi; lần tải đầu thì
  // để yên cho link "Bỏ qua điều hướng". Chỉ nhận `h1` CÓ tabindex: `focus()` lên một h1 thường
  // không làm gì cả, nên không có nhánh dự phòng thì focus ở lại thanh bên mà không ai thấy lỗi.
  // Đích có neo (`/account#password`) thì trang tự đặt focus vào ô nhập — đừng giành lại.
  useEffect(() => {
    if (firstRender.current) {
      firstRender.current = false;
      return;
    }
    if (hash) return;
    (mainRef.current?.querySelector<HTMLElement>('h1[tabindex]') ?? mainRef.current)?.focus();
  }, [pathname, hash]);

  // Ngăn kéo điều hướng chỉ có dưới lg: nở ra tới lg mà vẫn mở thì Radix giữ bẫy focus và khoá cuộn
  // trên một tấm đã bị `lg:hidden` làm cho vô hình — trang trông như treo. Gập ngay trong lúc vẽ
  // (không phải trong effect) nên không có lượt vẽ nào ở trạng thái sai.
  if (wide && navOpen) setNavOpen(false);

  const toggleCollapsed = () => {
    setCollapsed(!collapsed);
    localStorage.setItem(COLLAPSED_KEY, collapsed ? '0' : '1');
  };
  const [timelineCollapsed, setTimelineCollapsed] = useState(
    () => localStorage.getItem(TIMELINE_COLLAPSED_KEY) === '1',
  );
  const toggleTimeline = () => {
    setTimelineCollapsed(!timelineCollapsed);
    localStorage.setItem(TIMELINE_COLLAPSED_KEY, timelineCollapsed ? '0' : '1');
  };
  const ToggleIcon = collapsed ? PanelLeftOpen : PanelLeftClose;
  const toggleLabel = collapsed ? 'Mở rộng thanh bên' : 'Thu gọn thanh bên';
  // Chỉ là icon: khuôn nút có viền, nền không thêm thông tin gì cho một thao tác đã có tooltip.
  const toggleButton = (
    <Tip direct content={toggleLabel}>
      <button
        type="button"
        onClick={toggleCollapsed}
        aria-label={toggleLabel}
        aria-expanded={!collapsed}
        className="text-muted-foreground hover:text-foreground focus-visible:ring-ring rounded-md p-1 focus-visible:ring-2 focus-visible:outline-none"
      >
        <ToggleIcon className="size-4" aria-hidden="true" />
      </button>
    </Tip>
  );

  return (
    <Tooltip.Provider delayDuration={200}>
      <Dialog.Root open={navOpen} onOpenChange={setNavOpen}>
        <a
          href="#main"
          className="bg-primary text-primary-foreground sr-only z-50 rounded-md px-3 py-2 focus:not-sr-only focus:fixed focus:top-2 focus:left-2"
        >
          Bỏ qua điều hướng
        </a>

        <div className="app-shell flex min-h-svh flex-col">
          <div className="flex min-h-svh flex-1">
            <aside
              className={cn(
                // Bubble: khối nổi bo tròn, cách mép màn hình; kính mờ chỉ khi trình duyệt hỗ trợ, nền đặc là mặc định.
                'border-border bg-sidebar supports-[backdrop-filter]:bg-sidebar/85 sticky top-3 z-20 m-3 mr-0 hidden h-[calc(100svh-1.5rem)] shrink-0 flex-col rounded-3xl border shadow-sm transition-[width] duration-200 ease-out supports-[backdrop-filter]:backdrop-blur-xl lg:flex',
                collapsed ? 'w-16' : 'w-64',
              )}
            >
              <div
                className={cn(
                  'flex h-16 shrink-0 items-center',
                  collapsed ? 'justify-center' : 'justify-between pr-4 pl-6',
                )}
              >
                <NavLink to={home} aria-label="TriAssess — Trang chủ">
                  {collapsed ? <BrandMark className="size-7" /> : <BrandLogo className="h-7" />}
                </NavLink>
                {!collapsed && toggleButton}
              </div>
              {collapsed && <div className="flex justify-center pb-2">{toggleButton}</div>}

              <div className="flex-1 overflow-y-auto py-4">
                <SideNav roles={navRoles} collapsed={collapsed} />
              </div>

              <div className={cn('border-border border-t py-3', collapsed ? 'px-2' : 'px-3')}>
                {/* Chuông nằm cùng hàng với tên; thanh thu gọn quá hẹp nên xếp trên avatar. */}
                <div className={cn('flex items-center gap-1', collapsed && 'flex-col-reverse')}>
                  <div className={cn('min-w-0', collapsed ? 'w-full' : 'flex-1')}>
                    <UserMenu collapsed={collapsed} />
                  </div>
                  <NotificationBell />
                </div>
              </div>
            </aside>

            <div className="flex min-w-0 flex-1 flex-col">
              <header className="border-border bg-background/95 sticky top-0 z-30 flex h-14 items-center gap-3 border-b px-4 backdrop-blur-sm sm:px-6 lg:hidden">
                <Dialog.Trigger className="border-border hover:bg-accent inline-flex h-9 items-center gap-2 rounded-md border px-3 text-sm">
                  <Menu className="size-4" aria-hidden="true" />
                  Menu
                </Dialog.Trigger>
                <NavLink to={home} aria-label="TriAssess — Trang chủ" className="shrink-0">
                  <BrandLogo className="h-6" />
                </NavLink>
                <span aria-hidden="true" className="bg-border hidden h-5 w-px sm:block" />
                <p className="text-muted-foreground hidden truncate text-sm sm:block">{title}</p>
              </header>

              <main
                id="main"
                ref={mainRef}
                key={pathname}
                tabIndex={-1}
                className="border-border bg-surface min-w-0 flex-1 outline-none lg:m-3 lg:rounded-3xl lg:border lg:shadow-sm"
              >
                <Outlet />
              </main>
            </div>

            {/* Cột phải: thẻ mốc thời gian của kỳ. Chỉ cao bằng nội dung (kỳ một mốc thì thẻ ngắn, không
                để một cột trống), dính đầu màn hình khi cuộn, thu gọn được thành một nút. Từ xl mới đủ
                chỗ; dưới đó nằm trong ngăn kéo Menu. */}
            <aside
              aria-label="Mốc thời gian của kỳ"
              className={cn(
                'hidden shrink-0 transition-[width] duration-200 ease-out xl:block',
                timelineCollapsed ? 'w-14' : 'w-64',
              )}
            >
              <div className="sticky top-4 max-h-[calc(100svh-2rem)] overflow-y-auto p-3">
                {timelineCollapsed ? (
                  <Tip direct content="Mở mốc thời gian">
                    <button
                      type="button"
                      onClick={toggleTimeline}
                      aria-label="Mở mốc thời gian của kỳ"
                      aria-expanded={false}
                      className="text-muted-foreground hover:text-foreground focus-visible:ring-ring rounded-md p-1 focus-visible:ring-2 focus-visible:outline-none"
                    >
                      <Milestone className="size-4" aria-hidden="true" />
                    </button>
                  </Tip>
                ) : (
                  <div className="border-border bg-surface rounded-3xl border p-4 shadow-sm">
                    <MilestoneTimeline
                      action={
                        <button
                          type="button"
                          onClick={toggleTimeline}
                          aria-label="Thu gọn mốc thời gian"
                          aria-expanded
                          className="text-muted-foreground hover:text-foreground focus-visible:ring-ring rounded-md p-1 focus-visible:ring-2 focus-visible:outline-none"
                        >
                          <ChevronsRight className="size-3.5" aria-hidden="true" />
                        </button>
                      }
                    />
                  </div>
                )}
              </div>
            </aside>
          </div>
        </div>

        {/* Radix Dialog lo phần bẫy focus, Esc để đóng và trả focus về nút mở. */}
        <Dialog.Portal>
          <Dialog.Overlay className="bg-foreground/30 data-[state=closed]:animate-out data-[state=closed]:fade-out-0 data-[state=open]:animate-in data-[state=open]:fade-in-0 fixed inset-0 z-40 duration-200 lg:hidden" />
          <Dialog.Content
            aria-describedby={undefined}
            className="border-border bg-sidebar data-[state=closed]:animate-out data-[state=closed]:slide-out-to-left data-[state=open]:animate-in data-[state=open]:slide-in-from-left fixed inset-y-0 left-0 z-50 flex w-[min(18rem,85vw)] flex-col border-r duration-300 ease-[cubic-bezier(0.16,1,0.3,1)] lg:hidden"
          >
            <Dialog.Title className="sr-only">Điều hướng</Dialog.Title>
            <div className="flex h-14 shrink-0 items-center justify-between gap-3 pr-3 pl-6">
              <BrandLogo className="h-6" />
              <Dialog.Close className="border-border hover:bg-accent inline-flex h-9 items-center gap-2 rounded-md border px-3 text-sm">
                <X className="size-4" aria-hidden="true" />
                Đóng
              </Dialog.Close>
            </div>
            <div className="flex-1 overflow-y-auto py-4">
              <SideNav roles={navRoles} onNavigate={() => setNavOpen(false)} />
              <div className="border-border mx-3 mt-6 border-t px-3 pt-4">
                <MilestoneTimeline onNavigate={() => setNavOpen(false)} />
              </div>
            </div>
            <div className="border-border border-t px-3 py-3">
              <div className="flex items-center gap-1">
                <div className="min-w-0 flex-1">
                  <UserMenu onNavigate={() => setNavOpen(false)} />
                </div>
                <div className="flex" onClick={() => setNavOpen(false)}>
                  <NotificationBell />
                </div>
              </div>
            </div>
          </Dialog.Content>
        </Dialog.Portal>
      </Dialog.Root>
    </Tooltip.Provider>
  );
}
