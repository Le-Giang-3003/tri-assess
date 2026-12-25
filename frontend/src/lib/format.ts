import { locale } from './i18n';

// API trả UTC; hiển thị theo UTC+7 (frontend README §4.2). Không tự cộng trừ giờ.
const TIME_ZONE = 'Asia/Ho_Chi_Minh';

// Ghép từng phần thay vì dùng chuỗi `format()` của locale: `vi-VN` đặt giờ trước ngày và dùng
// gạch ngang (`18:40 26-10`), lại khác nhau giữa các bản ICU — mọi màn phải ra cùng một kiểu.
const parts = new Intl.DateTimeFormat('en-GB', {
  timeZone: TIME_ZONE,
  day: '2-digit',
  month: '2-digit',
  year: 'numeric',
  hour: '2-digit',
  minute: '2-digit',
  second: '2-digit',
  hourCycle: 'h23',
});

type DateInput = string | number | Date;

function pieces(value: DateInput) {
  const p: Record<string, string> = {};
  for (const { type, value: v } of parts.formatToParts(new Date(value))) p[type] = v;
  return p as Record<'day' | 'month' | 'year' | 'hour' | 'minute' | 'second', string>;
}

/** `26/10/2026 18:40` */
export const formatDateTime = (value: DateInput) => {
  const p = pieces(value);
  return `${p.day}/${p.month}/${p.year} ${p.hour}:${p.minute}`;
};
/** `26/10 18:40` — trong năm hiện hành, khi năm không cần nói. */
export const formatShortDateTime = (value: DateInput) => {
  const p = pieces(value);
  return `${p.day}/${p.month} ${p.hour}:${p.minute}`;
};
/** `26/10/2026` */
export const formatDate = (value: DateInput) => {
  const p = pieces(value);
  return `${p.day}/${p.month}/${p.year}`;
};
/** `18:40:05` */
export const formatTime = (value: DateInput) => {
  const p = pieces(value);
  return `${p.hour}:${p.minute}:${p.second}`;
};
/** `18:40` */
export const formatClock = (value: DateInput) => {
  const p = pieces(value);
  return `${p.hour}:${p.minute}`;
};

export const formatCount = (value: number) => value.toLocaleString(locale);
/** `42,5` — tối đa một chữ số lẻ, cho tỉ lệ và số trung bình. */
export const formatDecimal = (value: number) =>
  value.toLocaleString(locale, { maximumFractionDigits: 1 });

/** ISO (UTC) → giá trị ô `datetime-local` theo giờ Việt Nam: `2026-10-26T18:40`. */
export const toVnInput = (iso: string | null | undefined) =>
  iso ? new Date(Date.parse(iso) + 7 * 3_600_000).toISOString().slice(0, 16) : '';
/** Giá trị ô `datetime-local` (giờ Việt Nam) → ISO UTC; rỗng → `undefined`. */
export const fromVnInput = (value: string) =>
  value ? new Date(`${value}:00+07:00`).toISOString() : undefined;
