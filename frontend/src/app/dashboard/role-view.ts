import type { AccountRole } from '@/types/auth';

export const DASHBOARD_ORDER: AccountRole[] = ['Admin', 'ProgramManager', 'Lecturer', 'Student'];

export const VIEW: Record<AccountRole, string> = {
  Admin: 'admin',
  ProgramManager: 'pm',
  Lecturer: 'lecturer',
  Student: 'student',
};

const LAST_VIEW_KEY = 'triassess.home.view';

export function readLastView(): string | null {
  try {
    return localStorage.getItem(LAST_VIEW_KEY);
  } catch {
    return null;
  }
}

export function rememberView(view: string) {
  try {
    localStorage.setItem(LAST_VIEW_KEY, view);
  } catch {
    // Trình duyệt chặn lưu trữ: lần sau mở bảng đầu tiên.
  }
}

export function roleForView(roles: AccountRole[], view: string | null): AccountRole | undefined {
  const held = DASHBOARD_ORDER.filter((role) => roles.includes(role));
  return held.find((role) => VIEW[role] === view) ?? held[0];
}
