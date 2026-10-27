// API trả UTC; hiển thị theo UTC+7 (frontend README §4.2). Không tự cộng trừ giờ.
const TIME_ZONE = 'Asia/Ho_Chi_Minh';

const dateTime = new Intl.DateTimeFormat('vi-VN', {
  timeZone: TIME_ZONE,
  day: '2-digit',
  month: '2-digit',
  year: 'numeric',
  hour: '2-digit',
  minute: '2-digit',
  hour12: false,
});

const shortDateTime = new Intl.DateTimeFormat('vi-VN', {
  timeZone: TIME_ZONE,
  day: '2-digit',
  month: '2-digit',
  hour: '2-digit',
  minute: '2-digit',
  hour12: false,
});

const dateOnly = new Intl.DateTimeFormat('vi-VN', {
  timeZone: TIME_ZONE,
  day: '2-digit',
  month: '2-digit',
  year: 'numeric',
});

const time = new Intl.DateTimeFormat('vi-VN', {
  timeZone: TIME_ZONE,
  hour: '2-digit',
  minute: '2-digit',
  second: '2-digit',
  hour12: false,
});

type DateInput = string | number | Date;

/** `26/10/2026 18:40` */
export const formatDateTime = (value: DateInput) =>
  dateTime.format(new Date(value)).replace(',', '');
/** `26/10 18:40` */
export const formatShortDateTime = (value: DateInput) =>
  shortDateTime.format(new Date(value)).replace(',', '');
/** `26/10/2026` */
export const formatDate = (value: DateInput) => dateOnly.format(new Date(value));
/** `18:40:05` */
export const formatTime = (value: DateInput) => time.format(new Date(value));

export const formatCount = (value: number) => value.toLocaleString('vi-VN');

/** ISO (UTC) → giá trị ô `datetime-local` theo giờ Việt Nam: `2026-10-26T18:40`. */
export const toVnInput = (iso: string | null | undefined) =>
  iso ? new Date(Date.parse(iso) + 7 * 3_600_000).toISOString().slice(0, 16) : '';
/** Giá trị ô `datetime-local` (giờ Việt Nam) → ISO UTC; rỗng → `undefined`. */
export const fromVnInput = (value: string) =>
  value ? new Date(`${value}:00+07:00`).toISOString() : undefined;
