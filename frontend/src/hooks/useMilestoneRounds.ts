import { useQuery } from '@tanstack/react-query';

import { apiRequest } from '@/lib/api-client';

export interface TermSummary {
  id: number;
  code: string;
  name: string;
  status: 'Draft' | 'Active' | 'Closed';
  startDate: string;
  endDate: string;
}

export interface RoundSummary {
  id: number;
  termId: number;
  sequence: number;
  name: string;
  milestoneType: string;
  outcomeMode: string;
  status: 'Draft' | 'SlotRegistration' | 'Scheduling' | 'Submission' | 'Reviewing' | 'Closed';
}

export function useTermsSummary() {
  return useQuery({
    queryKey: ['acd', 'terms'],
    queryFn: () => apiRequest<TermSummary[]>({ method: 'GET', url: '/terms' }),
  });
}

export function useRoundsSummary(termId: number | undefined) {
  return useQuery({
    queryKey: ['acd', 'rounds', termId],
    queryFn: () => apiRequest<RoundSummary[]>({ method: 'GET', url: `/terms/${termId}/rounds` }),
    enabled: !!termId,
  });
}

/**
 * Chọn mốc theo luật plan §4.B:
 * - Kỳ: GET /terms -> kỳ status === 'Active', không có thì kỳ id lớn nhất.
 * - Mốc: GET /terms/{id}/rounds -> mốc đầu tiên theo sequence có status khớp việc đang hỏi.
 */
export function useWorkingRound(matchingStatuses: string[]) {
  const terms = useTermsSummary();
  const termList = terms.data ?? [];
  const activeTerm =
    termList.find((t) => t.status === 'Active') ??
    [...termList].sort((a, b) => b.id - a.id)[0];

  const rounds = useRoundsSummary(activeTerm?.id);
  const roundList = rounds.data ?? [];
  const matchingRounds = [...roundList]
    .filter((r) => matchingStatuses.includes(r.status))
    .sort((a, b) => a.sequence - b.sequence);

  const matchedRound = matchingRounds[0];

  return {
    terms,
    activeTerm,
    rounds,
    roundList,
    matchedRound,
    isLoading: terms.isLoading || (!!activeTerm && rounds.isLoading),
    error: terms.error ?? rounds.error,
    refetch: () => {
      void terms.refetch();
      if (activeTerm) void rounds.refetch();
    },
  };
}
