import { type ReactNode, useState } from 'react';

import { Select } from '@/components/common/Field';
import { formatClock, formatDate, toVnInput } from '@/lib/format';

type TimeRange = { startAt: string; endAt: string };
const DAYS_PER_PAGE = 7;

export function ScheduleGrid<T extends TimeRange>({
  items,
  label,
  render,
}: {
  items: readonly T[];
  label: string;
  render: (item: T) => ReactNode;
}) {
  const [offset, setOffset] = useState(0);
  const [mobileDay, setMobileDay] = useState('');
  const days = new Map<string, Map<string, T[]>>();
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
  const page = Math.min(offset, Math.floor((dates.length - 1) / DAYS_PER_PAGE));
  const visible = dates.slice(page * DAYS_PER_PAGE, (page + 1) * DAYS_PER_PAGE);
  const times = [...new Set(visible.flatMap((date) => [...days.get(date)!.keys()]))].sort();
  const dateLabel = (date: string) => formatDate(`${date}T12:00:00+07:00`);

  return (
    <div className="space-y-3">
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
              {entries.map(render)}
            </div>
          ))}
      </div>
      <div className="hidden space-y-2 md:block">
        {dates.length > DAYS_PER_PAGE && (
          <div className="flex flex-wrap items-center gap-3 text-sm">
            <button
              type="button"
              className="rounded border px-3 py-1 disabled:opacity-50"
              disabled={!page}
              onClick={() => setOffset(page - 1)}
            >
              Trước
            </button>
            <span>
              {dateLabel(visible[0] ?? firstDay)} – {dateLabel(visible.at(-1) ?? firstDay)}
            </span>
            <button
              type="button"
              className="rounded border px-3 py-1 disabled:opacity-50"
              disabled={(page + 1) * DAYS_PER_PAGE >= dates.length}
              onClick={() => setOffset(page + 1)}
            >
              Sau
            </button>
          </div>
        )}
        <div className="border-border overflow-x-auto rounded-lg border">
          <table aria-label={label} className="w-full border-collapse text-sm">
            <thead className="bg-muted">
              <tr>
                <th scope="col" className="p-3 text-left whitespace-nowrap">
                  Khung giờ
                </th>
                {visible.map((date) => (
                  <th
                    key={date}
                    scope="col"
                    className="border-border min-w-32 border-l p-3 text-left"
                  >
                    {dateLabel(date)}
                  </th>
                ))}
              </tr>
            </thead>
            <tbody>
              {times.map((time) => (
                <tr key={time} className="border-border border-t align-top">
                  <th
                    scope="row"
                    className="figures bg-muted/40 p-3 text-left font-medium whitespace-nowrap"
                  >
                    {time}
                  </th>
                  {visible.map((date) => (
                    <td key={date} className="border-border space-y-1.5 border-l p-2">
                      {days.get(date)?.get(time)?.map(render) ?? (
                        <span className="text-muted-foreground">—</span>
                      )}
                    </td>
                  ))}
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      </div>
    </div>
  );
}
