import { useRounds, useTerms } from '@/features/acd/api/acd-api';

/**
 * Mốc đang làm việc của người dùng — không có endpoint "mốc hiện tại", nên suy từ kỳ và chuỗi mốc.
 * Dùng chung hook và kiểu của ACD (cùng query key, cùng cache) thay vì khai lại.
 *
 * - Kỳ: `status === 'Active'`; không có thì kỳ `id` lớn nhất.
 * - `matchedRound`: mốc đầu tiên theo `sequence` có `status` nằm trong `matchingStatuses`.
 * - `targetRound`: `matchedRound`, không có thì mốc chưa `Closed` đầu tiên, không có nữa thì mốc đầu.
 *   Chỉ `undefined` khi kỳ chưa có mốc nào — màn phải nói điều đó, không để query tắt mà quay mãi.
 */
export function useWorkingRound(matchingStatuses: string[]) {
  const terms = useTerms();
  const termList = terms.data ?? [];
  const activeTerm =
    termList.find((t) => t.status === 'Active') ?? [...termList].sort((a, b) => b.id - a.id)[0];

  const rounds = useRounds(activeTerm?.id);
  const roundList = [...(rounds.data ?? [])].sort((a, b) => a.sequence - b.sequence);

  const matchedRound = roundList.find((r) => matchingStatuses.includes(r.status));
  const targetRound = matchedRound ?? roundList.find((r) => r.status !== 'Closed') ?? roundList[0];

  return {
    terms,
    activeTerm,
    rounds,
    roundList,
    matchedRound,
    targetRound,
    // `terms.isLoading` đủ cho bước 1; bước 2 chỉ tải khi đã có kỳ.
    isLoading: terms.isLoading || (!!activeTerm && rounds.isLoading),
    error: terms.error ?? rounds.error,
    refetch: () => {
      void terms.refetch();
      if (activeTerm) void rounds.refetch();
    },
  };
}
