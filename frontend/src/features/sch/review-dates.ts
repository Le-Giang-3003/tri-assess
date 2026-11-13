/** Số ngày tối đa một lần thêm khoảng — chặn gõ nhầm năm thành hàng trăm slot. */
export const MAX_RANGE_DAYS = 31;

/** `2026-11-05` → `05/11/2026`. Cắt chuỗi, không qua `Date`, nên không lệch múi giờ. */
export const viDate = (iso: string) => iso.split('-').reverse().join('/');

/** Các ngày `YYYY-MM-DD` từ `from` đến `to` (gồm hai đầu); `to` rỗng hoặc trước `from` thì chỉ trả `from`. */
export function rangeDays(from: string, to: string): string[] {
  const out = [from];
  const end = to ? Date.parse(to) : NaN;
  for (
    let t = Date.parse(from) + 86_400_000;
    t <= end && out.length < MAX_RANGE_DAYS;
    t += 86_400_000
  ) {
    out.push(new Date(t).toISOString().slice(0, 10));
  }
  return out;
}
