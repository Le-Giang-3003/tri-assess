const DAY = 86_400_000;
const WEEK = 7 * DAY;

export interface WeekCount {
  isoWeek: number;
  /** Thứ Hai đầu tuần, `2026-09-07`. Thiếu khi backend đang chạy là bản cũ. */
  weekStart?: string;
  commitCount: number;
}

/** Chủ nhật của tuần bắt đầu từ `weekStart`. */
export const weekEnd = (weekStart: string) => new Date(Date.parse(weekStart) + WEEK - DAY);

/** Số tuần từ tuần đầu tới tuần cuối có commit, tính cả tuần trống ở giữa. */
export function weekSpan(weeks: WeekCount[]) {
  const from = weeks[0]?.weekStart;
  const to = weeks.at(-1)?.weekStart;
  return from && to ? Math.round((Date.parse(to) - Date.parse(from)) / WEEK) + 1 : weeks.length;
}

/**
 * Chèn các tuần trống ở giữa với 0 commit. API chỉ trả tuần có commit, nên vẽ thẳng thì nhóm nghỉ ba
 * tuần vẫn trông như làm liên tục.
 */
export function fillWeeks(weeks: WeekCount[]): WeekCount[] {
  const from = weeks[0]?.weekStart;
  const span = weekSpan(weeks);
  // shortcut: quá 2 năm thì để nguyên (commit ghi sai ngày sinh ra hàng nghìn tuần trống), gộp
  // khoảng trống thành một đoạn khi có nhóm thật sự làm lâu như vậy.
  if (!from || span > 104) return weeks;

  const byStart = new Map(weeks.map((w) => [w.weekStart, w]));
  return Array.from({ length: span }, (_, i) => {
    const weekStart = new Date(Date.parse(from) + i * WEEK).toISOString().slice(0, 10);
    return byStart.get(weekStart) ?? { isoWeek: 0, weekStart, commitCount: 0 };
  });
}
