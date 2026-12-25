import { formatClock, formatShortDateTime, toVnInput } from '@/lib/format';

import type { LecturerAvailability } from './types';

export type AvailabilitySlot = LecturerAvailability['slots'][number];

export const dayOf = (s: AvailabilitySlot) => toVnInput(s.startAt).slice(0, 10);
export const timeOf = (s: AvailabilitySlot) =>
  `${formatClock(s.startAt)} – ${formatClock(s.endAt)}`;
const WEEKDAYS = ['Chủ nhật', 'Thứ 2', 'Thứ 3', 'Thứ 4', 'Thứ 5', 'Thứ 6', 'Thứ 7'];
export const weekday = (day: string) => WEEKDAYS[new Date(day).getUTCDay()]!;

/** Dạng ngắn cho đầu cột lưới tuần: T2 … T7, CN. */
const WEEKDAYS_SHORT = ['CN', 'T2', 'T3', 'T4', 'T5', 'T6', 'T7'];
export const weekdayShort = (day: string) => WEEKDAYS_SHORT[new Date(day).getUTCDay()]!;

const DAY_MS = 86_400_000;

/** Ngày cách `day` đúng `count` ngày, vẫn ở dạng yyyy-MM-dd. */
export const shiftDay = (day: string, count: number) =>
  new Date(Date.parse(day) + count * DAY_MS).toISOString().slice(0, 10);

/** Thứ Hai của tuần chứa `day` — cột T2 của lưới luôn phải là thứ Hai. */
export const mondayOf = (day: string) => shiftDay(day, -((new Date(day).getUTCDay() + 6) % 7));

const isMorning = (s: AvailabilitySlot) => formatClock(s.startAt) < '12:00';

/** Nói lại lựa chọn hiện tại, mỗi ngày một dòng: "cả ngày Thứ 5 (28/01)". */
export function describeAvailability(slots: AvailabilitySlot[], selected: Set<number>) {
  const parts = [...new Set(slots.map(dayOf))].sort().flatMap((day) => {
    const all = slots.filter((s) => dayOf(s) === day);
    const on = all.filter((s) => selected.has(s.timeSlotId));
    if (on.length === 0) return [];
    const name = `${weekday(day)} (${day.slice(8, 10)}/${day.slice(5, 7)})`;
    const half = [true, false].find((morning) => {
      const group = all.filter((s) => isMorning(s) === morning);
      return group.length === on.length && group.every((s) => selected.has(s.timeSlotId));
    });
    if (on.length === all.length) return [`cả ngày ${name}`];
    if (half !== undefined) return [`buổi ${half ? 'sáng' : 'chiều'} ${name}`];
    return [`${on.length} slot ${name}`];
  });
  return parts;
}

/** "còn 5 ngày" / "còn 3 giờ" / "đã hết hạn". */
export function timeLeft(deadline: string, now: number) {
  const hours = Math.floor((Date.parse(deadline) - now) / 3_600_000);
  if (hours < 0) return 'đã hết hạn';
  if (hours >= 24) return `còn ${Math.floor(hours / 24)} ngày`;
  return hours > 0 ? `còn ${hours} giờ` : `hạn ${formatShortDateTime(deadline)}`;
}
