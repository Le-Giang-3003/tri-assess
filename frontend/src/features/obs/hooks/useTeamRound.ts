import { useSearchParams } from 'react-router';

import { useRounds, useTeam } from '@/features/acd/api/acd-api';

/** Mốc đang xem, giữ trong `?round=` để chia sẻ link; mặc định mốc chưa đóng đầu tiên. */
export function useTeamRound(teamId: number) {
  const [params, setParams] = useSearchParams();
  const team = useTeam(teamId);
  const rounds = useRounds(team.data?.termId);
  const list = [...(rounds.data ?? [])].sort((a, b) => a.sequence - b.sequence);
  const fallback = list.find((r) => r.status !== 'Closed') ?? list[0];
  const roundId = Number(params.get('round')) || fallback?.id;
  return {
    list,
    roundId,
    isPending: rounds.isPending,
    /** Đọc nhóm hỏng thì `isPending` không bao giờ hết: màn nào cần chờ mốc phải nhìn cả field này. */
    error: team.error ?? rounds.error,
    setRound: (id: string) => setParams({ round: id }, { replace: true }),
  };
}
