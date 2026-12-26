import { type CSSProperties, type ReactNode, useState } from 'react';

import { Select } from '@/components/common/Field';
import { formatClock, formatDate, toVnInput } from '@/lib/format';
import { cn } from '@/lib/utils';

type TimeRange = { startAt: string; endAt: string };
const DAYS_PER_PAGE = 7;
const DAY_MS = 86_400_000;

function shiftDay(date: string, count: number) {
  return new Date(Date.parse(date) + count * DAY_MS).toISOString().slice(0, 10);
}

function monday(date: string) {
  const day = new Date(date).getUTCDay();
  return shiftDay(date, -((day + 6) % 7));
}

function weekday(date: string) {
  const day = new Date(date).getUTCDay();
  return day === 0 ? 'CN' : 'T' + (day + 1);
}

export function ScheduleGrid<T extends TimeRange>({
  items,
  label,
  render,
  weekly = false,
  timeSlots = [],
}: {
  items: readonly T[];
  label: string;
  render: (item: T) => ReactNode;
  weekly?: boolean;
  timeSlots?: readonly (TimeRange & { slotNumber: number })[];
}) {
  const [offset, setOffset] = useState(0);
  const [mobileDay, setMobileDay] = useState('');
  const days = new Map<string, Map<string, T[]>>();
  const slotNumbers = new Map<string, number>();
  for (const slot of timeSlots) {
    const day = toVnInput(slot.startAt).slice(0, 10);
    const time = `${formatClock(slot.startAt)} – ${formatClock(slot.endAt)}`;
    const slots = days.get(day) ?? new Map<string, T[]>();
    slots.set(time, []);
    days.set(day, slots);
    slotNumbers.set(time, slot.slotNumber);
  }
  for (const item of items) {
    const day = toVnInput(item.startAt).slice(0, 10);
    const time = `${formatClock(item.startAt)} – ${formatClock(item.endAt)}`;
    const slots = days.get(day) ?? new Map<string, T[]>();
    const matches = slots.get(time) ?? [];
    matches.push(item);
    slots.set(time, matches);
    days.set(day, slots);
  }
  const dates = [...days.keys()].sort();
  const firstDay = dates[0];
  if (!firstDay) return null;
  const day = dates.includes(mobileDay) ? mobileDay : firstDay;
  const weeks = [...new Set(dates.map(monday))];
  const pageCount = weekly ? weeks.length : Math.ceil(dates.length / DAYS_PER_PAGE);
  const page = Math.min(offset, pageCount - 1);
  const week = weeks[page] ?? monday(firstDay);
  const visible = weekly
    ? Array.from({ length: DAYS_PER_PAGE }, (_, index) => shiftDay(week, index)).filter(
        (date) => weekday(date) !== 'CN' || days.has(date),
      )
    : dates.slice(page * DAYS_PER_PAGE, (page + 1) * DAYS_PER_PAGE);
  const times = [...new Set(visible.flatMap((date) => [...(days.get(date)?.keys() ?? [])]))].sort();
  const dateLabel = (date: string) => formatDate(`${date}T12:00:00+07:00`);

  return (
    <div
      className={cn(
        'space-y-3',
        weekly && 'border-border bg-surface text-foreground rounded-xl border p-3 sm:p-4',
      )}
    >
      <div className="space-y-3 md:hidden">
        <Select
          aria-label="Ngày xem lịch"
          value={day}
          onChange={(e) => setMobileDay(e.target.value)}
        >
          {dates.map((date) => (
            <option key={date} value={date}>
              {dateLabel(date)}
            </option>
          ))}
        </Select>
        {[...days.get(day)!.entries()]
          .sort(([a], [b]) => a.localeCompare(b))
          .map(([time, entries]) => (
            <div key={time} className="border-border space-y-2 rounded-md border p-3">
              <p className="figures text-sm font-semibold">{time}</p>
              {entries.length === 0 && <p className="text-muted-foreground text-xs">Trống</p>}
              {entries.map(render)}
            </div>
          ))}
      </div>
      <div className="hidden space-y-2 md:block">
        {(weekly || pageCount > 1) && (
          <div className="flex flex-wrap items-center gap-3 text-sm">
            <button
              type="button"
              className="disabled:bg-surface-subtle disabled:border-border disabled:text-text-disabled rounded border px-3 py-1"
              disabled={!page}
              onClick={() => setOffset(page - 1)}
            >
              Trước
            </button>
            <span className={weekly ? 'text-muted-foreground' : undefined}>
              {weekly && <strong className="text-foreground mr-2">Tuần {page + 1}</strong>}
              {dateLabel(visible[0] ?? firstDay).slice(0, weekly ? 5 : undefined)} –{' '}
              {dateLabel(visible.at(-1) ?? firstDay).slice(0, weekly ? 5 : undefined)}
            </span>
            <button
              type="button"
              className="disabled:bg-surface-subtle disabled:border-border disabled:text-text-disabled rounded border px-3 py-1"
              disabled={page + 1 >= pageCount}
              onClick={() => setOffset(page + 1)}
            >
              Sau
            </button>
          </div>
        )}
        {/* Cố ý KHÔNG dùng `.ledger`: đây là lưới lịch (slot × ngày), không phải danh sách dòng —
            ô là một khoảng thời gian, không phải một bản ghi, và chế độ tuần còn giãn ô bằng
            `border-spacing`. Kiểu sổ cái sẽ xoá đúng thứ làm nó đọc được như một tờ lịch. */}
        <div
          className={cn('record-scroll', !weekly && 'border-border rounded-lg border')}
          role="region"
          aria-label={label}
          tabIndex={0}
        >
          <table
            aria-label={label}
            className={cn(
              'mesh w-full text-sm',
              weekly
                ? 'table-fixed border-separate border-spacing-x-1 border-spacing-y-2'
                : 'border-collapse',
            )}
          >
            <thead className={weekly ? undefined : 'bg-muted'}>
              <tr>
                <th
                  scope="col"
                  className={cn(
                    'text-left whitespace-nowrap',
                    weekly ? 'text-muted-foreground w-28' : 'p-3',
                  )}
                >
                  {weekly ? 'Slot' : 'Khung giờ'}
                </th>
                {visible.map((date) => (
                  <th
                    key={date}
                    scope="col"
                    className={
                      weekly ? 'text-center' : 'border-border min-w-32 border-l p-3 text-left'
                    }
                  >
                    {weekly ? (
                      <>
                        <span className="block">{weekday(date)}</span>
                        <span className="text-muted-foreground text-xs font-normal">
                          {dateLabel(date).slice(0, 5)}
                        </span>
                      </>
                    ) : (
                      dateLabel(date)
                    )}
                  </th>
                ))}
              </tr>
            </thead>
            {/* `key` đổi theo trang để sóng ô chạy lại khi lật tuần. */}
            <tbody key={page}>
              {times.map((time, index) => (
                <tr
                  key={time}
                  className={weekly ? 'align-top' : 'border-border border-t align-top'}
                >
                  <th
                    scope="row"
                    className={
                      weekly
                        ? 'figures py-1 text-left'
                        : 'figures bg-muted/40 p-3 text-left font-medium whitespace-nowrap'
                    }
                  >
                    {weekly && (
                      <span className="block">Slot {slotNumbers.get(time) ?? index + 1}</span>
                    )}
                    <span
                      className={weekly ? 'text-muted-foreground text-xs font-normal' : undefined}
                    >
                      {time}
                    </span>
                  </th>
                  {visible.map((date, column) => {
                    const entries = days.get(date)?.get(time);
                    return (
                      <td
                        key={date}
                        style={{ '--d': index + column } as CSSProperties}
                        className={weekly ? 'space-y-1' : 'border-border space-y-1.5 border-l p-2'}
                      >
                        {entries?.length ? (
                          entries.map(render)
                        ) : weekly ? (
                          <div className="border-border bg-surface-subtle/40 h-16 rounded-lg border">
                            <span className="sr-only">Trống</span>
                          </div>
                        ) : (
                          <span className="text-muted-foreground">—</span>
                        )}
                      </td>
                    );
                  })}
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      </div>
    </div>
  );
}
