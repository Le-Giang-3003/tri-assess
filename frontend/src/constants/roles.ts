import type { AccountRole, CouncilRole } from '@/types/auth';

/** Nhãn hiển thị của role tài khoản (SRS §2.1.2). */
export const ROLE_LABEL: Record<AccountRole, string> = {
  Admin: 'Admin',
  ProgramManager: 'Program Manager',
  Lecturer: 'Giảng viên',
  Student: 'Sinh viên',
};

/** Vai trong hội đồng (SRS §2.1.3). */
export const COUNCIL_ROLE_LABEL: Record<CouncilRole, string> = {
  Chair: 'Chủ tịch',
  Reviewer: 'Phản biện',
  Secretary: 'Thư ký',
};
