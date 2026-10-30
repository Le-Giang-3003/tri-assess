import { useQueryClient } from '@tanstack/react-query';
import { RefreshCw } from 'lucide-react';
import { type ReactNode, useState } from 'react';

import { StatusTag } from '@/components/common/DataList';
import { Section } from '@/components/common/Section';
import { DashboardClock } from '@/hooks/useDashboardClock';
import { formatTime } from '@/lib/format';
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

/**
 * Những gì sẽ có trên bảng này khi module khác hoàn thành. Một danh sách kẻ tóc, không phải các ô
 * rỗng giữa lưới: người xem biết bảng sẽ có gì, mà các panel thật vẫn đứng liền nhau.
 */
function PlannedList({ items }: { items: PlannedPanel[] }) {
  return (
    <ul className="divide-border border-border divide-y border-y">
      {items.map((p) => (
        <li
          key={p.id}
          className="grid gap-x-6 gap-y-1 py-2.5 text-sm md:grid-cols-[14rem_minmax(0,1fr)_auto] md:items-baseline"
        >
          <span className="text-subtle font-medium">{p.title}</span>
          <span className="text-muted-foreground">{p.description}</span>
          <span className="flex flex-wrap items-center gap-2 md:justify-end">
            <span className="figures text-muted-foreground text-xs">{p.functions.join(' · ')}</span>
            <StatusTag>chờ {p.module}</StatusTag>
          </span>
        </li>
      ))}
    </ul>
  );
}

/**
 * Một dashboard của SCR-03: tiêu đề, các panel đã gắn trên lưới 12 cột, rồi danh sách panel sẽ
 * gắn. "Tải lại" làm mới mọi query của trang và dời mốc thời gian chung của các panel.
 */
export function RoleDashboard({ def, switcher }: { def: DashboardDef; switcher?: ReactNode }) {
  const queryClient = useQueryClient();
  const [clock, setClock] = useState(() => Date.now());
  const [refreshing, setRefreshing] = useState(false);

  const refresh = async () => {
    setRefreshing(true);
    setClock(Date.now());
    await queryClient.invalidateQueries();
    setRefreshing(false);
  };

  return (
    <div className="mx-auto max-w-[1400px] px-4 pt-8 pb-16 sm:px-8 lg:px-10">
      <div className="flex flex-wrap items-end justify-between gap-x-8 gap-y-4">
        <div className="min-w-0">
          <h1 className="text-3xl font-semibold tracking-tight">{def.title}</h1>
          <p className="text-muted-foreground mt-1.5 max-w-[64ch] text-sm">{def.description}</p>
        </div>
        <div className="flex items-center gap-3">
          <p className="figures text-muted-foreground text-sm">Cập nhật lúc {formatTime(clock)}</p>
          <button
            type="button"
            onClick={() => void refresh()}
            disabled={refreshing}
            className="border-border hover:bg-accent inline-flex h-9 items-center gap-2 rounded-md border px-3 text-sm disabled:opacity-60"
          >
            <RefreshCw className={cn('size-4', refreshing && 'animate-spin')} aria-hidden="true" />
            Tải lại
          </button>
        </div>
      </div>

      {switcher}

      <DashboardClock.Provider value={clock}>
        <div className="mt-10 grid grid-cols-1 gap-x-10 gap-y-12 xl:grid-cols-12">
          {def.panels.map(({ id, title, aside, span, Component }) => (
            <Section key={id} id={id} title={title} aside={aside} className={SPAN[span]}>
              <Component />
            </Section>
          ))}
          {def.planned.length > 0 && (
            <Section
              id="planned"
              title="Sẽ gắn vào bảng này"
              aside={`${def.planned.length} mục chờ module khác`}
              className="xl:col-span-12"
            >
              <PlannedList items={def.planned} />
            </Section>
          )}
        </div>
      </DashboardClock.Provider>
    </div>
  );
}
