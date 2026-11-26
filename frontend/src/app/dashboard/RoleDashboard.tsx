import { useIsFetching, useQueryClient } from '@tanstack/react-query';
import { Bell, RefreshCw } from 'lucide-react';
import { type ReactNode, useState } from 'react';
import { Link } from 'react-router';

import { Section } from '@/components/common/Section';
import { ROUTES } from '@/constants/routes';
import { useUnreadCount } from '@/features/rpt/api/rpt-api';
import { DashboardClock } from '@/hooks/useDashboardClock';
import { formatClock } from '@/lib/format';
import { cn } from '@/lib/utils';
import type { DashboardDef, PanelSpan, PlannedPanel } from '@/types/dashboard';

// Lớp tĩnh để Tailwind thấy được — không ghép chuỗi `xl:col-span-${n}`.
const SPAN: Record<PanelSpan, string> = {
  4: 'xl:col-span-4',
  5: 'xl:col-span-5',
  6: 'xl:col-span-6',
  7: 'xl:col-span-7',
  8: 'xl:col-span-8',
  12: 'xl:col-span-12',
};

const PRIORITY: Record<DashboardDef['role'], string[]> = {
  Admin: ['attention', 'notice'],
  ProgramManager: ['next', 'progress'],
  Lecturer: ['my-schedule', 'availability'],
  Student: ['todo', 'schedule'],
};

/**
 * Những gì sẽ có thêm trên bảng này, gói trong một câu nhạt ở cuối trang: người dùng biết bảng còn
 * lớn lên, mà không phải đọc qua một danh sách thứ chưa tồn tại. Mã FR và module chỉ hiện khi chạy
 * dev — đó là ngôn ngữ của nhóm làm sản phẩm, không phải của người dùng.
 */
function PlannedNote({ items }: { items: PlannedPanel[] }) {
  return (
    <div className="border-border text-muted-foreground border-t pt-4">
      <p className="max-w-[60ch] text-sm">
        Bảng này sẽ có thêm: {items.map((p) => p.title).join(' · ')}.
      </p>
      {import.meta.env.DEV && (
        <p className="figures mt-1 max-w-[72ch] text-xs">
          [dev] {items.map((p) => `${p.id}: ${p.module} ${p.functions.join(' ')}`).join(' · ')}
        </p>
      )}
    </div>
  );
}

/**
 * Một dashboard của SCR-03: ô chọn bảng (khi giữ nhiều role), tiêu đề, các panel trên lưới 12 cột,
 * rồi một câu về những gì sẽ có thêm. "Tải lại" làm mới các query đang hiện trên trang và dời mốc
 * thời gian chung của các panel.
 */
export function RoleDashboard({ def, switcher }: { def: DashboardDef; switcher?: ReactNode }) {
  const queryClient = useQueryClient();
  const unread = useUnreadCount();
  const ordered = PRIORITY[def.role];
  const priority = ordered.flatMap((id) => def.panels.filter((panel) => panel.id === id));
  const remaining = def.panels.filter((panel) => !ordered.includes(panel.id));
  const [clock, setClock] = useState(() => Date.now());
  const [refreshing, setRefreshing] = useState(false);
  const [announced, setAnnounced] = useState('');
  // Giờ của DỮ LIỆU, không phải giờ mở trang: query lấy từ cache có thể cũ hơn lúc bấm "Tải lại".
  const fetching = useIsFetching();
  const loadedAt = Math.max(
    0,
    ...queryClient
      .getQueryCache()
      .findAll({ type: 'active' })
      .map((q) => q.state.dataUpdatedAt),
  );

  const refresh = async () => {
    setRefreshing(true);
    setClock(Date.now());
    // Chỉ refetch query đang có panel hiện nó; query của màn khác chỉ bị đánh dấu cũ.
    await queryClient.invalidateQueries({ refetchType: 'active' });
    setRefreshing(false);
    setAnnounced(`Đã tải lại lúc ${formatClock(Date.now())}`);
  };

  return (
    <div
      className={cn(
        'mx-auto max-w-[1400px] px-4 pt-8 pb-16 sm:px-8 lg:px-10',
        def.role === 'Admin' && 'usr-workspace',
      )}
    >
      {switcher}
      <div className="border-border bg-muted/35 flex flex-wrap items-end justify-between gap-x-8 gap-y-4 rounded-xl border p-5 sm:p-7">
        <div className="min-w-0">
          <h1 tabIndex={-1} className="text-3xl font-semibold tracking-tight outline-none">
            {def.title}
          </h1>
          <p className="text-muted-foreground mt-1.5 max-w-[64ch] text-sm">{def.description}</p>
        </div>
        <div className="flex flex-wrap items-center gap-3">
          <Link
            to={ROUTES.notifications}
            className="border-border hover:bg-accent inline-flex min-h-9 items-center gap-2 rounded-md border px-3 text-sm font-medium"
          >
            <Bell className="size-4" aria-hidden="true" /> Thông báo
            {!!unread.data?.unread && (
              <span className="bg-primary text-primary-foreground rounded-full px-2 py-0.5 text-xs">
                {unread.data.unread} chưa đọc
              </span>
            )}
          </Link>
          <p className="figures text-muted-foreground text-sm">
            {fetching > 0 ? 'Đang tải…' : `Dữ liệu lúc ${formatClock(loadedAt || clock)}`}
          </p>
          <button
            type="button"
            onClick={() => void refresh()}
            disabled={refreshing}
            className="border-border hover:bg-accent inline-flex h-9 items-center gap-2 rounded-md border px-3 text-sm disabled:opacity-60"
          >
            <RefreshCw className={cn('size-4', refreshing && 'animate-spin')} aria-hidden="true" />
            Tải lại
            <span className="sr-only"> dữ liệu của bảng</span>
          </button>
          <span role="status" className="sr-only">
            {announced}
          </span>
        </div>
      </div>

      <DashboardClock.Provider value={clock}>
        <div className="mt-7 space-y-7">
          <div aria-labelledby="dashboard-priority">
            <h2 id="dashboard-priority" className="mb-3 text-lg font-semibold">
              Ưu tiên hôm nay
            </h2>
            <div className="grid grid-cols-1 items-start gap-4 xl:grid-cols-2">
              {priority.map(({ id, title, aside, Component }) => (
                <Section key={id} id={id} title={title} aside={aside} className="bg-muted/25">
                  <Component />
                </Section>
              ))}
            </div>
          </div>
          <div aria-labelledby="dashboard-overview">
            <h2 id="dashboard-overview" className="mb-3 text-lg font-semibold">
              Theo dõi công việc
            </h2>
            <div className="grid grid-cols-1 items-start gap-4 xl:grid-cols-12">
              {remaining.map(({ id, title, aside, span, Component }) => (
                <Section key={id} id={id} title={title} aside={aside} className={SPAN[span]}>
                  <Component />
                </Section>
              ))}
              {def.planned.length > 0 && (
                <div className="xl:col-span-12">
                  <PlannedNote items={def.planned} />
                </div>
              )}
            </div>
          </div>
        </div>
      </DashboardClock.Provider>
    </div>
  );
}
