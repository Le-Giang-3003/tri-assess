import { Check, Plus } from 'lucide-react';
import { useEffect, useRef, useState } from 'react';
import { Link } from 'react-router';

import { ROUTES } from '@/constants/routes';
import { formatDate, formatDateTime } from '@/lib/format';
import { cn } from '@/lib/utils';

import {
  type AvailabilitySlot as Slot,
  dayOf,
  mondayOf,
  shiftDay,
  timeOf,
  weekdayShort,
} from '../availability-summary';

const DAYS_PER_WEEK = 7;

/** "30/11" — đủ để nhận ra ngày dưới tên thứ, không chiếm chỗ của ô. */
const shortDate = (day: string) => formatDate(`${day}T12:00:00+07:00`).slice(0, 5);

/**
 * Bảng chọn giờ rảnh (slot × ngày trong tuần): bấm hoặc giữ chuột kéo qua nhiều ô để tô, bấm đầu
 * cột / đầu hàng để chọn cả ngày / cả khung giờ.
 *
 * Lật theo TUẦN chứ không cuộn ngang hết các ngày: một mốc có thể trải vài tuần, và cột luôn neo
 * T2 → CN nên người dùng đọc nó như một tờ lịch, giống lưới lịch review (`ScheduleGrid` chế độ
 * `weekly`).
 */
export function AvailabilityBoard({
  slots,
  selected,
  disabled,
  saved,
  onChange,
  sessions,
}: {
  slots: Slot[];
  selected: Set<number>;
  disabled: boolean;
  /** Vừa lưu xong: các ô đã chọn nảy lần lượt. */
  saved: boolean;
  onChange: (next: Set<number>) => void;
  /** Phiên được phân công, khoá theo giờ bắt đầu: ô trùng giờ hiện phiên thay cho ô chọn. */
  sessions?: Map<number, { id: number; label: string; title: string; done: boolean }>;
}) {
  // Đang kéo thì tô (true) hay xoá (false) — quyết định bởi ô bấm đầu tiên.
  const [painting, setPainting] = useState<boolean | null>(null);
  const [week, setWeek] = useState(0);
  const pointer = useRef('');

  useEffect(() => {
    const stop = () => setPainting(null);
    window.addEventListener('pointerup', stop);
    return () => window.removeEventListener('pointerup', stop);
  }, []);

  const weeks = [...new Set(slots.map((s) => mondayOf(dayOf(s))))].sort();
  if (weeks.length === 0) return null;

  const page = Math.min(week, weeks.length - 1);
  const days = Array.from({ length: DAYS_PER_WEEK }, (_, index) => shiftDay(weeks[page]!, index));
  const times = [...new Set(slots.filter((s) => days.includes(dayOf(s))).map(timeOf))].sort();
  // Cùng một khung giờ mang cùng số slot ở mọi ngày — đó là cách FR-SCH-02 sinh slot.
  const slotNumberOf = new Map(slots.map((s) => [timeOf(s), s.slotNumber]));

  const set = (ids: number[], on: boolean) => {
    const next = new Set(selected);
    for (const id of ids) {
      if (on) next.add(id);
      else next.delete(id);
    }
    onChange(next);
  };
  const toggleGroup = (group: Slot[]) =>
    set(
      group.map((s) => s.timeSlotId),
      !group.every((s) => selected.has(s.timeSlotId)),
    );
  const head =
    'enabled:hover:border-primary w-full rounded-lg border border-transparent px-2 py-1.5 text-sm';

  return (
    <div className="space-y-3">
      <div className="flex flex-wrap items-center gap-3 text-sm">
        <button
          type="button"
          className="disabled:bg-surface-subtle disabled:border-border disabled:text-text-disabled rounded border px-3 py-1"
          disabled={!page}
          onClick={() => setWeek(page - 1)}
        >
          Trước
        </button>
        <span className="text-muted-foreground figures">
          <strong className="text-foreground mr-2">Tuần {page + 1}</strong>
          {shortDate(days[0]!)} – {shortDate(days.at(-1)!)}
        </span>
        <button
          type="button"
          className="disabled:bg-surface-subtle disabled:border-border disabled:text-text-disabled rounded border px-3 py-1"
          disabled={page + 1 >= weeks.length}
          onClick={() => setWeek(page + 1)}
        >
          Sau
        </button>
      </div>

      <div
        className="record-scroll overflow-x-auto"
        role="region"
        aria-label="Lịch rảnh"
        tabIndex={0}
      >
        <table className="w-full border-separate border-spacing-2 select-none">
          <thead>
            <tr>
              <td />
              {days.map((day) => {
                const daySlots = slots.filter((s) => dayOf(s) === day);
                return (
                  <th key={day} scope="col" className="min-w-28">
                    <button
                      type="button"
                      disabled={disabled || daySlots.length === 0}
                      title="Chọn cả ngày"
                      aria-label={`Chọn cả ngày ${shortDate(day)}`}
                      className={head}
                      onClick={() => toggleGroup(daySlots)}
                    >
                      <span className="block font-semibold">{weekdayShort(day)}</span>
                      <span className="text-muted-foreground figures block text-xs font-normal">
                        {shortDate(day)}
                      </span>
                    </button>
                  </th>
                );
              })}
            </tr>
          </thead>
          {/* `key` đổi theo tuần để sóng ô chạy lại khi lật trang. */}
          <tbody key={page}>
            {times.map((time, row) => (
              <tr key={time}>
                <th scope="row" className="w-32">
                  <button
                    type="button"
                    disabled={disabled}
                    title="Chọn khung giờ này ở mọi ngày"
                    // Không để nhãn bắt đầu bằng "Slot N": ô chọn giờ đã mang tên đó, hai thứ
                    // trùng tên thì người dùng bàn phím không phân biệt được hàng với ô.
                    aria-label={`Chọn khung giờ ${time} ở mọi ngày`}
                    className={cn(head, 'text-left')}
                    onClick={() => toggleGroup(slots.filter((s) => timeOf(s) === time))}
                  >
                    <span className="block font-semibold">
                      Slot {slotNumberOf.get(time) ?? row + 1}
                    </span>
                    <span className="text-muted-foreground figures block text-xs font-normal whitespace-nowrap">
                      {time}
                    </span>
                  </button>
                </th>
                {days.map((day, column) => {
                  const slot = slots.find((s) => dayOf(s) === day && timeOf(s) === time);
                  if (!slot) return <td key={day} />;
                  const on = selected.has(slot.timeSlotId);
                  const session = sessions?.get(Date.parse(slot.startAt));
                  if (session)
                    return (
                      <td key={day}>
                        <Link
                          to={ROUTES.cncSession(session.id)}
                          title={session.title}
                          className={cn(
                            'flex h-14 w-full items-center justify-center rounded-xl border-2 px-1 text-center text-xs font-medium',
                            session.done
                              ? 'bg-muted text-muted-foreground border-transparent'
                              : 'border-primary bg-primary text-primary-foreground',
                          )}
                        >
                          {session.label}
                        </Link>
                      </td>
                    );
                  return (
                    <td key={day}>
                      <button
                        type="button"
                        aria-pressed={on}
                        aria-label={`Slot ${slot.slotNumber}, ${formatDateTime(slot.startAt)}`}
                        disabled={disabled}
                        onPointerDown={(e) => {
                          pointer.current = e.pointerType;
                          // Màu loang ra từ đúng điểm bấm.
                          const box = e.currentTarget.getBoundingClientRect();
                          e.currentTarget.style.setProperty('--x', `${e.clientX - box.left}px`);
                          e.currentTarget.style.setProperty('--y', `${e.clientY - box.top}px`);
                          if (e.pointerType !== 'mouse' || e.button !== 0) return;
                          setPainting(!on);
                          set([slot.timeSlotId], !on);
                        }}
                        onPointerEnter={() => {
                          if (painting !== null && painting !== on) {
                            set([slot.timeSlotId], painting);
                          }
                        }}
                        // Chuột đã tô ở pointerdown; click chỉ còn cho bàn phím (detail 0) và cảm ứng.
                        onClick={(e) => {
                          if (e.detail === 0 || pointer.current !== 'mouse') {
                            set([slot.timeSlotId], !on);
                          }
                        }}
                        style={{ animationDelay: `${(row + column) * 35}ms` }}
                        className={cn(
                          'animate-in fade-in-0 zoom-in-90 fill-mode-backwards group flex h-14 w-full items-center justify-center gap-1.5 rounded-xl border-2 text-sm font-medium transition-[background-color,border-color,scale] duration-150 enabled:active:scale-95',
                          on
                            ? 'avail-on border-primary bg-primary text-primary-foreground'
                            : 'border-muted-foreground/40 enabled:hover:border-primary enabled:hover:bg-primary/10 disabled:bg-muted/60 border-dashed disabled:border-transparent',
                          on && saved && 'avail-saved',
                        )}
                      >
                        {on ? (
                          <>
                            <Check className="animate-in zoom-in-50 size-4" aria-hidden="true" />
                            Rảnh
                          </>
                        ) : (
                          <Plus
                            aria-hidden="true"
                            className="text-muted-foreground size-4 opacity-0 group-enabled:group-hover:opacity-100"
                          />
                        )}
                      </button>
                    </td>
                  );
                })}
              </tr>
            ))}
          </tbody>
        </table>
      </div>
    </div>
  );
}
