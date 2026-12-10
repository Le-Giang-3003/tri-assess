import { Check, Plus } from 'lucide-react';
import { useEffect, useRef, useState } from 'react';

import { formatDate, formatDateTime } from '@/lib/format';
import { cn } from '@/lib/utils';

import { type AvailabilitySlot as Slot, dayOf, timeOf, weekday } from '../availability-summary';

/**
 * Bảng chọn giờ rảnh (ngày × khung giờ): bấm hoặc giữ chuột kéo qua nhiều ô để tô, bấm đầu cột / đầu
 * hàng để chọn cả ngày / cả khung giờ.
 */
export function AvailabilityBoard({
  slots,
  selected,
  disabled,
  saved,
  onChange,
}: {
  slots: Slot[];
  selected: Set<number>;
  disabled: boolean;
  /** Vừa lưu xong: các ô đã chọn nảy lần lượt. */
  saved: boolean;
  onChange: (next: Set<number>) => void;
}) {
  const days = [...new Set(slots.map(dayOf))].sort();
  const times = [...new Set(slots.map(timeOf))].sort();
  // Đang kéo thì tô (true) hay xoá (false) — quyết định bởi ô bấm đầu tiên.
  const [painting, setPainting] = useState<boolean | null>(null);
  const pointer = useRef('');

  useEffect(() => {
    const stop = () => setPainting(null);
    window.addEventListener('pointerup', stop);
    return () => window.removeEventListener('pointerup', stop);
  }, []);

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
            {days.map((day) => (
              <th key={day} scope="col" className="min-w-28">
                <button
                  type="button"
                  disabled={disabled}
                  title="Chọn cả ngày"
                  className={head}
                  onClick={() => toggleGroup(slots.filter((s) => dayOf(s) === day))}
                >
                  <span className="block font-semibold">{weekday(day)}</span>
                  <span className="text-muted-foreground figures block text-xs font-normal">
                    {formatDate(`${day}T12:00:00+07:00`)}
                  </span>
                </button>
              </th>
            ))}
          </tr>
        </thead>
        <tbody>
          {times.map((time, row) => (
            <tr key={time}>
              <th scope="row" className="w-32">
                <button
                  type="button"
                  disabled={disabled}
                  title="Chọn khung giờ này ở mọi ngày"
                  className={cn(head, 'figures text-left whitespace-nowrap')}
                  onClick={() => toggleGroup(slots.filter((s) => timeOf(s) === time))}
                >
                  {time}
                </button>
              </th>
              {days.map((day, column) => {
                const slot = slots.find((s) => dayOf(s) === day && timeOf(s) === time);
                if (!slot) return <td key={day} />;
                const on = selected.has(slot.timeSlotId);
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
                        if (painting !== null && painting !== on) set([slot.timeSlotId], painting);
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
                          : 'border-muted-foreground/40 enabled:hover:border-primary enabled:hover:bg-primary/10 border-dashed',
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
  );
}
