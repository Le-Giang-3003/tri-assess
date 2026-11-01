import type { AuditLogItem } from './types';

// Đăng nhập và các cột tự cập nhật theo nó — thật, nhưng là nhiễu trên một bảng nhìn lướt.
const ROUTINE_FIELDS = new Set(['LastLoginAt', 'UpdatedAt', 'FailedLoginCount', 'LockoutEndAt']);

/** Dòng audit "thường lệ": đăng nhập / đăng xuất, hoặc cập nhật chỉ chạm các cột đi kèm đăng nhập. */
export function isRoutine(item: AuditLogItem): boolean {
  if (item.action === 'Login' || item.action === 'Logout') return true;
  if (item.action !== 'Update') return false;
  const fields = Object.keys({ ...item.oldValues, ...item.newValues });
  return fields.length > 0 && fields.every((f) => ROUTINE_FIELDS.has(f));
}
