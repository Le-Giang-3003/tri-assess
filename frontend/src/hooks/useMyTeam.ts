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

/**
 * Nhóm GVHD hướng dẫn ở KỲ MỚI NHẤT, từ `assignments.supervisedTeams` của `/auth/me` — cùng luật
 * một-kỳ như {@link pickMyTeam}, nên panel của hai role không bao giờ nói về hai kỳ khác nhau.
 * Kỳ cũ xem ở màn Nhóm hướng dẫn.
 */
export function useSupervisedTeams() {
  const me = useMe();
  const all = me.data?.assignments.supervisedTeams ?? [];
  const termId = Math.max(0, ...all.map((t) => t.termId));
  return {
    me,
    termId: termId || undefined,
    teams: all
      .filter((t) => t.termId === termId)
      .sort((a, b) => a.projectCode.localeCompare(b.projectCode)),
  };
}
