import { formatDateTime } from '@/lib/format';
import { locale } from '@/lib/i18n';

import { AUDIT_FIELD_LABEL, AUDIT_VALUE_LABEL } from './labels';
import type { AuditLogItem } from './types';

// Chỉ cần nhận ra chuỗi bắt đầu bằng ngày-giờ ISO; `Date.parse` lo phần còn lại.
const ISO_DATE_TIME = /^\d{4}-\d{2}-\d{2}T\d{2}:\d{2}/;

// Interceptor ghi tên property (PascalCase), audit ghi tay ghi camelCase — tra nhãn theo một dạng.
export const pascal = (field: string) => field.charAt(0).toUpperCase() + field.slice(1);
export const fieldLabel = (field: string) => AUDIT_FIELD_LABEL[pascal(field)] ?? field;

/** Cột text chứa JSON (vd. `Parameters`) được mở ra để hiện như mọi giá trị khác, không in thô. */
export function unwrapJson(value: unknown): unknown {
  if (typeof value !== 'string' || !/^\s*[[{]/.test(value)) return value;
  try {
    return JSON.parse(value);
  } catch {
    return value;
  }
}

/**
 * Giá trị bất kỳ thành chữ đọc được; trống là `null`. Object thành "Nhãn: giá trị, …", mảng nối
 * bằng "; ", thời điểm theo giờ Việt Nam, giá trị enum có nhãn thì dùng nhãn.
 */
export function readable(input: unknown, field = ''): string | null {
  const value = unwrapJson(input);
  if (value === null || value === undefined || value === '') return null;
  if (typeof value === 'boolean') return value ? 'Có' : 'Không';
  if (typeof value === 'number') {
    if (!field.endsWith('Id')) return value.toLocaleString(locale);
    // Khoá ngoại âm là id tạm của EF bị ghi trước khi lưu (lỗi phía backend) — không trỏ tới đâu.
    return value < 0 ? '(chưa có id)' : `#${value}`;
  }
  if (typeof value === 'string') {
    if (ISO_DATE_TIME.test(value) && !Number.isNaN(Date.parse(value))) return formatDateTime(value);
    return AUDIT_VALUE_LABEL[pascal(field)]?.[value] ?? value;
  }
  if (Array.isArray(value)) {
    const items = value.map((v) => readable(v, field)).filter((v) => v !== null);
    return items.length ? items.join('; ') : null;
  }
  const parts = Object.entries(value as Record<string, unknown>).flatMap(([k, v]) => {
    const text = readable(v, k);
    return text === null ? [] : [`${fieldLabel(k)}: ${text}`];
  });
  return parts.length ? parts.join(', ') : null;
}

/** Các trường có trong bản ghi; `Id` đã ở cột Đối tượng nên không nhắc lại. */
export const changedFields = (item: Pick<AuditLogItem, 'oldValues' | 'newValues'>) =>
  Object.keys({ ...item.oldValues, ...item.newValues }).filter((f) => pascal(f) !== 'Id');
