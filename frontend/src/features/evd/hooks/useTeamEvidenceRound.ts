import { useRounds } from '@/features/acd/api/acd-api';

/** Chọn mốc trong kỳ của nhóm và ưu tiên mốc đã mở nộp minh chứng. */
export function useTeamEvidenceRound(termId: number | undefined) {
  const rounds = useRounds(termId);
  const roundList = [...(rounds.data ?? [])].sort((a, b) => a.sequence - b.sequence);
  const targetRound =
    roundList.find((round) => round.status === 'Submission' || round.status === 'Reviewing') ??
    roundList.filter((round) => round.status === 'Closed').at(-1) ??
    roundList[0];

  return { rounds, roundList, targetRound };
}
