import { useMe } from '@/features/auth/api/auth-api';

/** Nhóm của kỳ mới nhất trong `assignments.teams` (termId lớn nhất). */
export function pickMyTeam<T extends { termId: number }>(teams: T[]): T | undefined {
  return [...teams].sort((a, b) => b.termId - a.termId)[0];
}

/**
 * Nhóm của sinh viên đang đăng nhập, từ `assignments.teams` của `/auth/me`.
 */
export function useMyTeam() {
  const me = useMe();
  return { me, team: pickMyTeam(me.data?.assignments.teams ?? []) };
}
