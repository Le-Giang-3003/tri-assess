import type { AccountRole } from '@/types/auth';

/** Nhãn hiển thị của role tài khoản (SRS §2.1.2). */
export const ROLE_LABEL: Record<AccountRole, string> = {
  Admin: 'Admin',
  ProgramManager: 'Program Manager',
  Lecturer: 'Giảng viên',
  Student: 'Sinh viên',
};
